using System;
using System.Collections.Generic;
using IronHorizon.Core;
using UnityEngine;

namespace IronHorizon.Progression
{
    [Serializable]
    public class MissionProgress
    {
        public string id;
        public int progress;
        public bool claimed;
        public long resetUtcTicks;
    }

    [Serializable]
    public class MatchRecord
    {
        public string matchId;
        public long timestampUtcTicks;
        public int mapId;
        public int mode;
        public int placement;
        public int kills;
        public float damage;
        public float survivalSeconds;
        public bool booyah;
        public int coinsEarned;
        public int diamondsEarned;
        public int xpEarned;
        public bool serverValidated;
    }

    [Serializable]
    public class RewardSubmission
    {
        public string matchId;
        public string playerId;
        public int placement;
        public int kills;
        public float damage;
        public float survivalSeconds;
        public int mode;
        public int mapId;
        public string nonce;
        public long timestampUtcTicks;
        public int coinsEarned;
        public int diamondsEarned;
        public int xpEarned;
        public bool serverValidated;
    }

    /// <summary>Persistent player account, cosmetics, progression, missions, achievements and match history.</summary>
    [Serializable]
    public class PlayerProfile
    {
        public string playerId = "";
        public string displayName = "Survivor";
        public string region = "Asia";
        public int level = 1;
        public int xp = 0;
        public int coins = 1500;
        public int diamonds = 100;

        public int matches = 0;
        public int wins = 0;
        public int kills = 0;
        public int deaths = 0;
        public int top10 = 0;
        public int lootCollected = 0;
        public int winStreak = 0;
        public float totalDamage = 0f;
        public float totalSurvivalSeconds = 0f;

        public string[] unlockedCosmetics = new string[] { "skin_recon", "outfit_ranger", "wpn_matte", "emote_none", "emote_wave" };
        public string equippedCharacterSkin = "skin_recon";
        public string equippedOutfit = "outfit_ranger";
        public string equippedWeaponSkin = "wpn_matte";
        public string equippedEmote = "emote_wave";
        public string[] claimedAchievements = new string[0];

        public MissionProgress[] missionProgress = new MissionProgress[0];
        public MatchRecord[] matchHistory = new MatchRecord[0];
        public RewardSubmission[] pendingRewards = new RewardSubmission[0];

        public int graphicsQuality = 1; // (int)QualityTier.Medium
        public bool autoQuality = true;
        public bool showFps = false;
        public float sensitivity = 1.0f;
        public float masterVolume = 1.0f;
        public float musicVolume = 0.6f;
        public long dailyRewardClaimedUtcTicks = 0;

        public static int XpRequiredForLevel(int level)
        {
            return 500 + Mathf.Max(0, level - 1) * 220;
        }

        public List<string> UnlockedList()
        {
            return new List<string>(unlockedCosmetics ?? new string[0]);
        }

        public bool IsUnlocked(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (unlockedCosmetics == null) return false;
            for (int i = 0; i < unlockedCosmetics.Length; i++)
                if (unlockedCosmetics[i] == id) return true;
            return false;
        }

        public void Unlock(string id)
        {
            if (IsUnlocked(id)) return;
            List<string> list = UnlockedList();
            list.Add(id);
            unlockedCosmetics = list.ToArray();
        }
    }
}
