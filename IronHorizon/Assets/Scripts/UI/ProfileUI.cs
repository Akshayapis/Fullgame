using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.UI
{
    /// <summary>Player profile, XP/level, stats, missions, achievements and match history.</summary>
    public class ProfileUI
    {
        public GameObject Panel { get; private set; }
        private Transform _content;
        private int _tab; // 0 overview, 1 missions, 2 achievements, 3 history
        private MainMenuUI _menu;

        public static ProfileUI Ensure(Transform parent)
        {
            GameObject go = UIRoot.CenteredPanel(parent, "ProfilePanel", new Vector2(1580, 840));
            ProfileUI ui = new ProfileUI();
            ui.Panel = go;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            Transform t = Panel.transform;
            UIRoot.Label(t, "Title", "PROFILE & MISSIONS", new Vector2(0, 365), new Vector2(700, 56), 36, UIRoot.Gold, FontStyle: FontStyle.Bold);
            UIRoot.Button(t, "Close", "X", new Vector2(740, 365), new Vector2(58, 58),
                          () => { Panel.SetActive(false); FindMenu().CloseModals(); }, UIRoot.Danger, 28);
            string[] tabs = { "OVERVIEW", "MISSIONS", "ACHIEVEMENTS", "MATCH HISTORY" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                UIRoot.Button(t, "Tab" + i, tabs[i], new Vector2(-555 + i * 370, 290), new Vector2(340, 56),
                              () => { _tab = idx; Refresh(); }, UIRoot.PanelColor, 20);
            }
            _content = new GameObject("ProfileContent").transform;
            _content.SetParent(t, false);
            RectTransform rt = _content.gameObject.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.03f, 0.06f);
            rt.anchorMax = new Vector2(0.97f, 0.80f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private MainMenuUI FindMenu()
        {
            if (_menu == null) _menu = Object.FindObjectOfType<MainMenuUI>();
            return _menu;
        }

        public void Refresh()
        {
            if (Panel == null || !Panel.activeSelf) return;
            UIRoot.ClearChildren(_content);
            ProfileManager mgr = ServiceLocator.Get<ProfileManager>();
            if (mgr == null) return;
            PlayerProfile p = mgr.Data;

            if (_tab == 0)
            {
                UIRoot.Label(_content, "Name", p.displayName.ToUpperInvariant() + "   •   LVL " + p.level,
                             new Vector2(0, 270), new Vector2(1200, 56), 34, UIRoot.Gold, FontStyle: FontStyle.Bold);
                UIRoot.Label(_content, "ID", "ID: " + p.playerId + "   |   REGION: " + p.region,
                             new Vector2(0, 220), new Vector2(1200, 34), 18, new Color(0.7f, 0.78f, 0.88f));
                string[] stats =
                {
                    "MATCHES\n" + p.matches, "BOOYAH WINS\n" + p.wins, "ELIMINATIONS\n" + p.kills,
                    "WIN STREAK\n" + p.winStreak, "TOP 10\n" + p.top10,
                    "TOTAL DAMAGE\n" + Mathf.RoundToInt(p.totalDamage),
                    "SURVIVAL TIME\n" + Utilities.FormatTime(p.totalSurvivalSeconds),
                    "LOOT COLLECTED\n" + p.lootCollected
                };
                for (int i = 0; i < stats.Length; i++)
                {
                    int col = i % 4, row = i / 4;
                    GameObject card = UIRoot.ImageBox(_content, "Stat_" + i,
                        new Vector2(-540 + col * 360, 110 - row * 185), new Vector2(330, 155),
                        new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                    UIRoot.Label(card.transform, "Val", stats[i], Vector2.zero, new Vector2(310, 130), 27, UIRoot.TextColor, FontStyle: FontStyle.Bold);
                }
            }
            else if (_tab == 1)
            {
                for (int i = 0; i < Catalog.Missions.Length; i++)
                {
                    MissionDef def = Catalog.Missions[i];
                    MissionProgress prog = mgr.FindProgress(def.id);
                    int cur = prog != null ? prog.progress : 0;
                    bool claimed = prog != null && prog.claimed;
                    bool ready = cur >= def.target && !claimed;
                    Vector2 pos = new Vector2(0, 260 - i * 110);
                    GameObject row = UIRoot.ImageBox(_content, "Mission_" + def.id, pos, new Vector2(1400, 94),
                                                     new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                    UIRoot.Label(row.transform, "Title", (def.daily ? "[DAILY] " : "[WEEKLY] ") + def.title + " — " + def.description,
                                 new Vector2(-270, 14), new Vector2(800, 36), 21, UIRoot.TextColor, TextAnchor.MiddleLeft);
                    UIRoot.Label(row.transform, "Reward", "+" + def.coinReward + " Coins  +" + def.diamondReward + " Gems  +" + def.xpReward + " XP",
                                 new Vector2(-270, -22), new Vector2(800, 30), 16, UIRoot.Gold, TextAnchor.MiddleLeft);
                    UIRoot.Label(row.transform, "Prog", cur + "/" + def.target, new Vector2(470, 0), new Vector2(160, 40), 22, UIRoot.Accent);
                    UIRoot.Button(row.transform, "Claim", claimed ? "CLAIMED" : ready ? "CLAIM" : "IN PROGRESS",
                                  new Vector2(620, 0), new Vector2(180, 56),
                                  () => { if (mgr.ClaimMission(def.id)) Refresh(); },
                                  ready ? UIRoot.Success : UIRoot.PanelColor, 18);
                }
            }
            else if (_tab == 2)
            {
                System.Collections.Generic.List<string> claimed = new System.Collections.Generic.List<string>(p.claimedAchievements ?? new string[0]);
                for (int i = 0; i < Catalog.Achievements.Length; i++)
                {
                    AchievementDef a = Catalog.Achievements[i];
                    int cur = mgr.GetLifetimeMetric(a.metric);
                    bool done = cur >= a.target;
                    bool isClaimed = claimed.Contains(a.id);
                    Vector2 pos = new Vector2(0, 250 - i * 110);
                    GameObject row = UIRoot.ImageBox(_content, "Ach_" + a.id, pos, new Vector2(1400, 94),
                                                     new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                    UIRoot.Label(row.transform, "Title", a.title + " — " + a.description,
                                 new Vector2(-270, 14), new Vector2(820, 36), 21, UIRoot.Gold, TextAnchor.MiddleLeft);
                    UIRoot.Label(row.transform, "Reward", "+" + a.coinReward + " Coins  +" + a.diamondReward + " Gems",
                                 new Vector2(-270, -22), new Vector2(820, 30), 16, UIRoot.TextColor, TextAnchor.MiddleLeft);
                    UIRoot.Label(row.transform, "Prog", cur + "/" + a.target, new Vector2(470, 0), new Vector2(160, 40), 20, UIRoot.Accent);
                    UIRoot.Button(row.transform, "Claim", isClaimed ? "CLAIMED" : done ? "CLAIM" : "LOCKED",
                                  new Vector2(620, 0), new Vector2(180, 56),
                                  () => { if (mgr.ClaimAchievement(a.id)) Refresh(); },
                                  done && !isClaimed ? UIRoot.Success : UIRoot.PanelColor, 18);
                }
            }
            else
            {
                MatchRecord[] history = p.matchHistory ?? new MatchRecord[0];
                if (history.Length == 0)
                    UIRoot.Label(_content, "Empty", "NO MATCHES PLAYED YET — DROP IN AND EARN YOUR FIRST BOOYAH!",
                                 Vector2.zero, new Vector2(1200, 60), 24, UIRoot.Gold);
                for (int i = 0; i < history.Length; i++)
                {
                    MatchRecord r = history[i];
                    Vector2 pos = new Vector2(0, 285 - i * 78);
                    GameObject row = UIRoot.ImageBox(_content, "Match_" + i, pos, new Vector2(1400, 66),
                                                     new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                    string rank = r.booyah ? "BOOYAH #1" : "#" + r.placement;
                    string line = rank + "   |   " + MapDatabase.Get((MapId)r.mapId).displayName +
                                  "   |   " + r.kills + " KILLS   |   " + Mathf.RoundToInt(r.damage) + " DMG   |   " +
                                  Utilities.FormatTime(r.survivalSeconds) + "   |   +" + r.coinsEarned + " COINS" +
                                  (r.serverValidated ? "   [VERIFIED]" : "   [OFFLINE]");
                    UIRoot.Label(row.transform, "Line", line, Vector2.zero, new Vector2(1360, 50), 19,
                                 r.booyah ? UIRoot.Gold : UIRoot.TextColor, TextAnchor.MiddleLeft);
                }
            }
        }
    }
}
