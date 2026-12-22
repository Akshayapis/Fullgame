using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Network;

namespace IronHorizon.Progression
{
    /// <summary>Computes match rewards, credits them locally for offline play and reconciles with server validation.</summary>
    public class RewardService : MonoSingleton<RewardService>
    {
        public event Action<RewardSubmission> OnRewardGranted;

        protected override bool PersistAcrossScenes { get { return true; } }

        public RewardSubmission AwardMatch(int placement, int kills, float damage, float survivalSeconds,
                                           GameMode mode, MapId mapId, bool simulated)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null) return null;

            int coins = 60 + Mathf.RoundToInt(kills * 45f + damage * 0.18f);
            int xp = 80 + Mathf.RoundToInt(kills * 35f + damage * 0.12f + survivalSeconds * 0.35f);
            int diamonds = 0;

            if (placement == 1)
            {
                coins += 900;
                xp += 600;
                diamonds += 25;
            }
            else if (placement <= 3)
            {
                coins += 450;
                xp += 300;
                diamonds += 10;
            }
            else if (placement <= 10)
            {
                coins += 200;
                xp += 150;
                diamonds += 4;
            }

            if (mode == GameMode.Practice)
            {
                coins = Mathf.RoundToInt(coins * 0.5f);
                xp = Mathf.RoundToInt(xp * 0.5f);
                diamonds = 0;
            }
            if (simulated)
            {
                coins = Mathf.RoundToInt(coins * 0.25f);
                xp = Mathf.RoundToInt(xp * 0.25f);
                diamonds = 0;
            }

            RewardSubmission submission = new RewardSubmission
            {
                matchId = Guid.NewGuid().ToString("N"),
                playerId = profile.Data.playerId,
                placement = placement,
                kills = kills,
                damage = damage,
                survivalSeconds = survivalSeconds,
                mode = (int)mode,
                mapId = (int)mapId,
                nonce = Guid.NewGuid().ToString("N"),
                timestampUtcTicks = DateTime.UtcNow.Ticks,
                coinsEarned = coins,
                diamondsEarned = diamonds,
                xpEarned = xp,
                serverValidated = false
            };

            // Credit immediately so offline players always progress; server validation reconciles deltas.
            profile.AddCurrency(Currency.Coins, coins);
            profile.AddCurrency(Currency.Diamonds, diamonds);
            profile.AddXp(xp);

            MatchRecord record = new MatchRecord
            {
                matchId = submission.matchId,
                timestampUtcTicks = submission.timestampUtcTicks,
                mapId = (int)mapId,
                mode = (int)mode,
                placement = placement,
                kills = kills,
                damage = damage,
                survivalSeconds = survivalSeconds,
                booyah = placement == 1,
                coinsEarned = coins,
                diamondsEarned = diamonds,
                xpEarned = xp,
                serverValidated = false
            };
            profile.RecordMatch(record);

            AddPending(submission);
            TryValidate(submission);
            if (OnRewardGranted != null) OnRewardGranted(submission);
            return submission;
        }

        public void TryFlushPending()
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null || profile.Data.pendingRewards == null) return;
            RewardSubmission[] copy = profile.Data.pendingRewards;
            for (int i = 0; i < copy.Length; i++) TryValidate(copy[i]);
        }

        private void TryValidate(RewardSubmission submission)
        {
            ServerRewardClient client = ServiceLocator.Get<ServerRewardClient>();
            if (client == null || !client.IsOnline) return;
            client.ValidateReward(submission, receipt =>
            {
                ProfileManager profile = ServiceLocator.Get<ProfileManager>();
                if (profile == null) return;
                // Reconcile difference instead of double-crediting.
                int dCoins = receipt.coinsEarned - submission.coinsEarned;
                int dDiamonds = receipt.diamondsEarned - submission.diamondsEarned;
                int dXp = receipt.xpEarned - submission.xpEarned;
                profile.AddCurrency(Currency.Coins, dCoins);
                profile.AddCurrency(Currency.Diamonds, dDiamonds);
                profile.AddXp(dXp);
                submission.coinsEarned = receipt.coinsEarned;
                submission.diamondsEarned = receipt.diamondsEarned;
                submission.xpEarned = receipt.xpEarned;
                submission.serverValidated = true;
                UpdateHistoryValidation(submission.matchId, receipt.coinsEarned, receipt.diamondsEarned, receipt.xpEarned);
                RemovePending(submission.matchId);
                profile.Save();
                Debug.Log("[Rewards] Server validated receipt " + receipt.receiptId);
            }, error =>
            {
                Debug.Log("[Rewards] Validation deferred: " + error);
            });
        }

        private void UpdateHistoryValidation(string matchId, int coins, int diamonds, int xp)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null || profile.Data.matchHistory == null) return;
            for (int i = 0; i < profile.Data.matchHistory.Length; i++)
            {
                MatchRecord r = profile.Data.matchHistory[i];
                if (r.matchId == matchId)
                {
                    r.coinsEarned = coins;
                    r.diamondsEarned = diamonds;
                    r.xpEarned = xp;
                    r.serverValidated = true;
                    break;
                }
            }
        }

        private void AddPending(RewardSubmission submission)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null) return;
            List<RewardSubmission> list = new List<RewardSubmission>(profile.Data.pendingRewards ?? new RewardSubmission[0]);
            list.Add(submission);
            if (list.Count > 20) list.RemoveRange(0, list.Count - 20);
            profile.Data.pendingRewards = list.ToArray();
            profile.Save();
        }

        private void RemovePending(string matchId)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null) return;
            List<RewardSubmission> list = new List<RewardSubmission>();
            RewardSubmission[] current = profile.Data.pendingRewards ?? new RewardSubmission[0];
            for (int i = 0; i < current.Length; i++)
                if (current[i].matchId != matchId) list.Add(current[i]);
            profile.Data.pendingRewards = list.ToArray();
        }
    }
}
