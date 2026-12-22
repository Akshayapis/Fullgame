using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Voidstrike
{
    [Serializable]
    public class PlayerProfile
    {
        public string playerName = "Player";
        public int level = 1;
        public int xp = 0;
        public int coins = 350;
        public int diamonds = 10;
        public int matches = 0;
        public int wins = 0;
        public int killsTotal = 0;
        public int deathsTotal = 0;
        public int damageTotal = 0;
        public int headshotsTotal = 0;
        public int missionsCompleted = 0;

        public string equippedOutfit = "default";
        public string equippedEmote = "wave";
        public string equippedWeaponSkin = "std";

        public List<string> ownedOutfits = new List<string> { "default" };
        public List<string> ownedWeaponSkins = new List<string> { "std" };
        public List<string> ownedEmotes = new List<string> { "wave" };
        public List<string> unlockedAchievements = new List<string>();

        public List<MatchResultData> history = new List<MatchResultData>();
        public List<MissionState> missions = new List<MissionState>();
        public string missionsDate = "";
        public string lastDailyClaimDate = "";
        /// <summary>Reward claims awaiting server validation (online mode). See Docs/ONLINE_SERVER.md.</summary>
        public List<string> pendingRewardClaims = new List<string>();

        public int XpToNext => 100 + (level - 1) * 60;
        public float XpProgress => XpToNext <= 0 ? 0f : Mathf.Clamp01((float)xp / XpToNext);
    }

    /// <summary>
    /// Persistent player profile: XP/levels, currencies, cosmetics ownership,
    /// daily missions, achievements and match history. Stored as JSON in
    /// Application.persistentDataPath (light XOR obfuscation only - real
    /// anti-cheat validation happens server-side in online mode).
    /// </summary>
    public static class ProfileService
    {
        public static PlayerProfile Profile { get; private set; }
        public static event Action ProfileChanged;
        private const string FileName = "voidstrike_profile.dat";
        private const byte Key = 0x5A;

        public static void Load()
        {
            Configs.Load();
            if (Profile != null) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, FileName);
                if (File.Exists(path))
                {
                    byte[] raw = File.ReadAllBytes(path);
                    string json = Decode(raw);
                    Profile = JsonUtility.FromJson<PlayerProfile>(json);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Profile] load failed, new profile: " + e.Message); }
            if (Profile == null) Profile = new PlayerProfile();
            EnsureDefaults();
            EnsureDailyMissions();
            Save();
        }

        private static void EnsureDefaults()
        {
            if (string.IsNullOrEmpty(Profile.playerName)) Profile.playerName = "Player";
            if (Profile.ownedOutfits == null || Profile.ownedOutfits.Count == 0) Profile.ownedOutfits = new List<string> { "default" };
            if (Profile.ownedWeaponSkins == null || Profile.ownedWeaponSkins.Count == 0) Profile.ownedWeaponSkins = new List<string> { "std" };
            if (Profile.ownedEmotes == null || Profile.ownedEmotes.Count == 0) Profile.ownedEmotes = new List<string> { "wave" };
            if (Profile.history == null) Profile.history = new List<MatchResultData>();
            if (Profile.missions == null) Profile.missions = new List<MissionState>();
            if (Profile.unlockedAchievements == null) Profile.unlockedAchievements = new List<string>();
            if (Profile.pendingRewardClaims == null) Profile.pendingRewardClaims = new List<string>();
        }

        public static void Save()
        {
            if (Profile == null) return;
            try
            {
                string json = JsonUtility.ToJson(Profile);
                string path = Path.Combine(Application.persistentDataPath, FileName);
                File.WriteAllBytes(path, Encode(json));
            }
            catch (Exception e) { Debug.LogWarning("[Profile] save failed: " + e.Message); }
            PlayerPrefs.SetString("vs_player_name", Profile.playerName);
            PlayerPrefs.Save();
        }

        private static byte[] Encode(string s)
        {
            byte[] b = Encoding.UTF8.GetBytes(s);
            for (int i = 0; i < b.Length; i++) b[i] ^= Key;
            return Encoding.UTF8.GetBytes(Convert.ToBase64String(b));
        }

        private static string Decode(byte[] raw)
        {
            string s = Encoding.UTF8.GetString(raw);
            byte[] b;
            try { b = Convert.FromBase64String(s); }
            catch { b = raw; }
            for (int i = 0; i < b.Length; i++) b[i] ^= Key;
            return Encoding.UTF8.GetString(b);
        }

        public static void NotifyChanged()
        {
            Save();
            if (ProfileChanged != null) ProfileChanged.Invoke();
        }

        // ---------------------------------------------------------------- XP / level
        public static int AddXp(int amount)
        {
            if (amount <= 0) return 0;
            int gainedLevels = 0;
            Profile.xp += amount;
            while (Profile.xp >= Profile.XpToNext)
            {
                Profile.xp -= Profile.XpToNext;
                Profile.level++;
                gainedLevels++;
                Profile.coins += 100 * Profile.level; // level-up reward
            }
            NotifyChanged();
            return gainedLevels;
        }

        // ---------------------------------------------------------------- missions
        private static readonly string[][] MissionTemplates =
        {
            new[]{"kills3","Eliminator","Get 3 kills in matches","3","kills"},
            new[]{"dmg500","Damage Dealer","Deal 500 damage","500","damage"},
            new[]{"match3","Battle Tested","Play 3 matches","3","matches"},
            new[]{"top10","Survivor","Finish in top 10 once","1","top10"},
            new[]{"win1","Champion","Win 1 match (Booyah!)","1","wins"},
            new[]{"head5","Sharpshooter","Score 5 headshots","5","headshots"},
            new[]{"pick20","Loot Goblin","Pick up 20 items","20","pickups"},
            new[]{"survive5","Marathon","Play 5 matches","5","matches"},
        };

        public static void EnsureDailyMissions()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (Profile.missionsDate == today && Profile.missions != null && Profile.missions.Count > 0) return;
            Profile.missionsDate = today;
            Profile.missions = new List<MissionState>();
            int seed = DateTime.Now.DayOfYear;
            for (int i = 0; i < 3; i++)
            {
                string[] t = MissionTemplates[(seed + i * 3) % MissionTemplates.Length];
                int goal = int.Parse(t[3]);
                Profile.missions.Add(new MissionState
                {
                    id = t[0] + "_" + today,
                    title = t[1],
                    description = t[2],
                    goal = goal,
                    progress = 0,
                    rewardCoins = 120 + goal * 10,
                    rewardXp = 40 + goal * 5,
                    claimed = false
                });
            }
        }

        /// <param name="kind">kills / damage / matches / top10 / wins / headshots / pickups</param>
        public static void AddMissionProgress(string kind, int amount)
        {
            EnsureDailyMissions();
            foreach (var m in Profile.missions)
            {
                if (m.claimed) continue;
                bool hit = false;
                if (m.id.StartsWith("kills") && kind == "kills") hit = true;
                else if (m.id.StartsWith("dmg") && kind == "damage") hit = true;
                else if ((m.id.StartsWith("match") || m.id.StartsWith("survive")) && kind == "matches") hit = true;
                else if (m.id.StartsWith("top10") && kind == "top10") hit = true;
                else if (m.id.StartsWith("win") && kind == "wins") hit = true;
                else if (m.id.StartsWith("head") && kind == "headshots") hit = true;
                else if (m.id.StartsWith("pick") && kind == "pickups") hit = true;
                if (hit) m.progress = Mathf.Min(m.goal, m.progress + amount);
            }
        }

        public static bool ClaimMission(MissionState m)
        {
            if (m == null || !m.Done || m.claimed) return false;
            m.claimed = true;
            Profile.missionsCompleted++;
            Economy.GrantCoins(m.rewardCoins, "mission:" + m.id);
            AddXp(m.rewardXp);
            NotifyChanged();
            return true;
        }

        // ---------------------------------------------------------------- achievements
        public static List<AchievementDef> Achievements => new List<AchievementDef>
        {
            new AchievementDef{id="first_win",title="First Booyah",description="Win your first match",rewardCoins=500},
            new AchievementDef{id="kills100",title="Centurion",description="100 total kills",rewardCoins=1000},
            new AchievementDef{id="lvl10",title="Veteran",description="Reach level 10",rewardCoins=750},
            new AchievementDef{id="matches50",title="Grinder",description="Play 50 matches",rewardCoins=750},
            new AchievementDef{id="head50",title="Head Hunter",description="50 headshot kills",rewardCoins=1200},
            new AchievementDef{id="wins10",title="Champion",description="Win 10 matches",rewardCoins=2000},
        };

        /// <returns>newly unlocked achievements (rewards already granted)</returns>
        public static List<AchievementDef> CheckAchievements()
        {
            var fresh = new List<AchievementDef>();
            foreach (var a in Achievements)
            {
                if (Profile.unlockedAchievements.Contains(a.id)) continue;
                bool ok = false;
                switch (a.id)
                {
                    case "first_win": ok = Profile.wins >= 1; break;
                    case "kills100": ok = Profile.killsTotal >= 100; break;
                    case "lvl10": ok = Profile.level >= 10; break;
                    case "matches50": ok = Profile.matches >= 50; break;
                    case "head50": ok = Profile.headshotsTotal >= 50; break;
                    case "wins10": ok = Profile.wins >= 10; break;
                }
                if (ok)
                {
                    Profile.unlockedAchievements.Add(a.id);
                    Economy.GrantCoins(a.rewardCoins, "achievement:" + a.id);
                    fresh.Add(a);
                }
            }
            if (fresh.Count > 0) NotifyChanged();
            return fresh;
        }

        // ---------------------------------------------------------------- match record
        public static void RecordMatch(MatchResultData r)
        {
            Profile.matches++;
            if (r.won) Profile.wins++;
            Profile.killsTotal += r.kills;
            Profile.damageTotal += r.damage;
            if (r.placement > 10) Profile.deathsTotal++;
            Profile.history.Insert(0, r);
            while (Profile.history.Count > 30) Profile.history.RemoveAt(Profile.history.Count - 1);

            AddMissionProgress("matches", 1);
            AddMissionProgress("kills", r.kills);
            AddMissionProgress("damage", r.damage);
            if (r.placement <= 10) AddMissionProgress("top10", 1);
            if (r.won) AddMissionProgress("wins", 1);

            NotifyChanged();
            CheckAchievements();
        }

        // ---------------------------------------------------------------- daily reward
        public static bool CanClaimDaily()
        {
            return Profile.lastDailyClaimDate != DateTime.Now.ToString("yyyy-MM-dd");
        }

        public static bool ClaimDaily()
        {
            if (!CanClaimDaily()) return false;
            Profile.lastDailyClaimDate = DateTime.Now.ToString("yyyy-MM-dd");
            Economy.GrantCoins(200, "daily");
            Economy.GrantDiamonds(5, "daily");
            AddXp(30);
            NotifyChanged();
            return true;
        }
    }
}
