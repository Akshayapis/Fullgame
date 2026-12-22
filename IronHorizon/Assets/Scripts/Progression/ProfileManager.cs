using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Progression
{
    /// <summary>Loads, mutates and persists the local player profile; evaluates missions and achievements.</summary>
    public class ProfileManager : MonoSingleton<ProfileManager>
    {
        public PlayerProfile Data { get; private set; }
        public event Action OnProfileChanged;

        protected override bool PersistAcrossScenes { get { return true; } }

        protected override void Awake()
        {
            base.Awake();
            Data = SaveSystem.Load<PlayerProfile>();
            if (string.IsNullOrEmpty(Data.playerId))
                Data.playerId = "IH-" + System.Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            EnsureMissionEntries();
            ResetDailyMissionsIfNeeded();
            Save();
        }

        public void Save()
        {
            SaveSystem.Save(Data);
            if (OnProfileChanged != null) OnProfileChanged();
        }

        public void ResetProfile()
        {
            SaveSystem.DeleteSave();
            Data = new PlayerProfile();
            Data.playerId = "IH-" + System.Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
            EnsureMissionEntries();
            Save();
        }

        public void SetDisplayName(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            Data.displayName = name.Substring(0, Mathf.Min(20, name.Length));
            Save();
        }

        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            Data.xp += amount;
            while (Data.xp >= PlayerProfile.XpRequiredForLevel(Data.level))
            {
                Data.xp -= PlayerProfile.XpRequiredForLevel(Data.level);
                Data.level++;
                Data.diamonds += 10 + Data.level * 2;
                Debug.Log("[Profile] Level up -> " + Data.level);
            }
            Save();
        }

        public void AddCurrency(Currency currency, int amount)
        {
            if (amount == 0) return;
            if (currency == Currency.Coins) Data.coins = Mathf.Max(0, Data.coins + amount);
            else Data.diamonds = Mathf.Max(0, Data.diamonds + amount);
            Save();
        }

        public bool CanAfford(Currency currency, int price)
        {
            return currency == Currency.Coins ? Data.coins >= price : Data.diamonds >= price;
        }

        public bool PurchaseCosmetic(string cosmeticId)
        {
            CosmeticItem item = Catalog.GetCosmetic(cosmeticId);
            if (item == null || Data.IsUnlocked(cosmeticId)) return false;
            if (!CanAfford(item.currency, item.price)) return false;
            AddCurrency(item.currency, -item.price);
            Data.Unlock(cosmeticId);
            EquipCosmetic(item.category, cosmeticId);
            Save();
            return true;
        }

        public bool PurchaseBundle(string bundleId)
        {
            StoreBundle bundle = Catalog.GetBundle(bundleId);
            if (bundle == null || !CanAfford(bundle.currency, bundle.price)) return false;
            AddCurrency(bundle.currency, -bundle.price);
            if (bundle.coins > 0) AddCurrency(Currency.Coins, bundle.coins);
            if (bundle.diamonds > 0) AddCurrency(Currency.Diamonds, bundle.diamonds);
            if (bundle.xpBoost > 0) AddXp(bundle.xpBoost);
            if (!string.IsNullOrEmpty(bundle.cosmeticId)) Data.Unlock(bundle.cosmeticId);
            Save();
            return true;
        }

        public void EquipCosmetic(CosmeticCategory category, string cosmeticId)
        {
            CosmeticItem item = Catalog.GetCosmetic(cosmeticId);
            if (item == null || !Data.IsUnlocked(cosmeticId) || item.category != category) return;
            switch (category)
            {
                case CosmeticCategory.CharacterSkin: Data.equippedCharacterSkin = cosmeticId; break;
                case CosmeticCategory.Outfit: Data.equippedOutfit = cosmeticId; break;
                case CosmeticCategory.WeaponSkin: Data.equippedWeaponSkin = cosmeticId; break;
                case CosmeticCategory.Emote: Data.equippedEmote = cosmeticId; break;
            }
            Save();
        }

        public bool ClaimDailyReward()
        {
            DateTime now = DateTime.UtcNow;
            DateTime last = new DateTime(Data.dailyRewardClaimedUtcTicks, DateTimeKind.Utc);
            if ((now - last).TotalHours < 20f) return false;
            Data.dailyRewardClaimedUtcTicks = now.Ticks;
            AddCurrency(Currency.Coins, 300);
            AddCurrency(Currency.Diamonds, 5);
            AddXp(50);
            Save();
            return true;
        }

        public bool CanClaimDailyReward()
        {
            DateTime last = new DateTime(Data.dailyRewardClaimedUtcTicks, DateTimeKind.Utc);
            return (DateTime.UtcNow - last).TotalHours >= 20f;
        }

        public void RecordMatch(MatchRecord record)
        {
            Data.matches++;
            Data.kills += record.kills;
            Data.totalDamage += record.damage;
            Data.totalSurvivalSeconds += record.survivalSeconds;
            if (record.booyah)
            {
                Data.wins++;
                Data.winStreak++;
            }
            else Data.winStreak = 0;
            if (record.placement <= 10) Data.top10++;
            if (!record.booyah) Data.deaths++;

            List<MatchRecord> history = new List<MatchRecord>(Data.matchHistory ?? new MatchRecord[0]);
            history.Insert(0, record);
            if (history.Count > 30) history.RemoveRange(30, history.Count - 30);
            Data.matchHistory = history.ToArray();

            IncrementMetric("matches", 1);
            IncrementMetric("kills", record.kills);
            IncrementMetric("wins", record.booyah ? 1 : 0);
            IncrementMetric("top10", record.placement <= 10 ? 1 : 0);
            IncrementMetric("damage", Mathf.RoundToInt(record.damage));
            IncrementMetric("survival", Mathf.RoundToInt(record.survivalSeconds));
            EvaluateAchievements();
            Save();
        }

        public void IncrementMetric(string metric, int amount)
        {
            if (amount <= 0) return;
            EnsureMissionEntries();
            for (int i = 0; i < Data.missionProgress.Length; i++)
            {
                MissionProgress p = Data.missionProgress[i];
                MissionDef def = FindMissionDef(p.id);
                if (def != null && def.metric == metric)
                    p.progress = Mathf.Min(def.target, p.progress + amount);
            }
        }

        public bool ClaimMission(string missionId)
        {
            EnsureMissionEntries();
            MissionDef def = FindMissionDef(missionId);
            if (def == null) return false;
            MissionProgress p = FindProgress(missionId);
            if (p == null || p.claimed || p.progress < def.target) return false;
            p.claimed = true;
            AddCurrency(Currency.Coins, def.coinReward);
            AddCurrency(Currency.Diamonds, def.diamondReward);
            AddXp(def.xpReward);
            Save();
            return true;
        }

        public bool ClaimAchievement(string achievementId)
        {
            List<string> claimed = new List<string>(Data.claimedAchievements ?? new string[0]);
            if (claimed.Contains(achievementId)) return false;
            AchievementDef def = FindAchievementDef(achievementId);
            if (def == null || GetLifetimeMetric(def.metric) < def.target) return false;
            claimed.Add(achievementId);
            Data.claimedAchievements = claimed.ToArray();
            AddCurrency(Currency.Coins, def.coinReward);
            AddCurrency(Currency.Diamonds, def.diamondReward);
            Save();
            return true;
        }

        public int GetLifetimeMetric(string metric)
        {
            switch (metric)
            {
                case "matches": return Data.matches;
                case "kills": return Data.kills;
                case "wins": return Data.wins;
                case "damage": return Mathf.RoundToInt(Data.totalDamage);
                case "loot": return Data.lootCollected;
                case "survival": return Mathf.RoundToInt(Data.totalSurvivalSeconds);
                default: return 0;
            }
        }

        public MissionProgress FindProgress(string id)
        {
            for (int i = 0; i < Data.missionProgress.Length; i++)
                if (Data.missionProgress[i].id == id) return Data.missionProgress[i];
            return null;
        }

        private void EvaluateAchievements()
        {
            for (int i = 0; i < Catalog.Achievements.Length; i++)
            {
                AchievementDef a = Catalog.Achievements[i];
                List<string> claimed = new List<string>(Data.claimedAchievements ?? new string[0]);
                if (!claimed.Contains(a.id) && GetLifetimeMetric(a.metric) >= a.target)
                    Debug.Log("[Achievement] Unlocked: " + a.title + " (claim in Profile)");
            }
        }

        private void EnsureMissionEntries()
        {
            List<MissionProgress> list = new List<MissionProgress>(Data.missionProgress ?? new MissionProgress[0]);
            for (int i = 0; i < Catalog.Missions.Length; i++)
            {
                bool found = false;
                for (int j = 0; j < list.Count; j++)
                    if (list[j].id == Catalog.Missions[i].id) { found = true; break; }
                if (!found) list.Add(new MissionProgress { id = Catalog.Missions[i].id, progress = 0, claimed = false });
            }
            Data.missionProgress = list.ToArray();
        }

        private void ResetDailyMissionsIfNeeded()
        {
            long today = DateTime.UtcNow.Date.Ticks;
            List<MissionProgress> list = new List<MissionProgress>(Data.missionProgress ?? new MissionProgress[0]);
            for (int i = 0; i < list.Count; i++)
            {
                MissionDef def = FindMissionDef(list[i].id);
                if (def != null && def.daily && list[i].resetUtcTicks != today)
                {
                    list[i].progress = 0;
                    list[i].claimed = false;
                    list[i].resetUtcTicks = today;
                }
            }
            Data.missionProgress = list.ToArray();
        }

        private static MissionDef FindMissionDef(string id)
        {
            for (int i = 0; i < Catalog.Missions.Length; i++)
                if (Catalog.Missions[i].id == id) return Catalog.Missions[i];
            return null;
        }

        private static AchievementDef FindAchievementDef(string id)
        {
            for (int i = 0; i < Catalog.Achievements.Length; i++)
                if (Catalog.Achievements[i].id == id) return Catalog.Achievements[i];
            return null;
        }
    }
}
