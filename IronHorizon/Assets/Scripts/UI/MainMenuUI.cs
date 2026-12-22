using System;
using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Audio;
using IronHorizon.Core;
using IronHorizon.Network;
using IronHorizon.Progression;
using IronHorizon.World;

namespace IronHorizon.UI
{
    /// <summary>Main lobby menu: profile bar, mode & map selection, START, store, loadout, missions and settings.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public Canvas Root { get; private set; }
        private Text _levelText, _xpText, _coinsText, _diamondsText, _mapDesc, _modeDesc;
        private Image _xpFill, _logoImg;
        private Button[] _mapButtons;
        private Button[] _modeButtons;
        private StoreUI _store;
        private InventoryUI _inventory;
        private ProfileUI _profile;
        private SettingsUI _settings;
        private GameObject _modalBackdrop;
        private LobbyManager _lobby;
        private ProfileManager _profileManager;
        private MatchmakingClient _matchmaking;
        private bool _matchmakingBusy;

        public static MainMenuUI Ensure(Transform parent)
        {
            GameObject go = new GameObject("MainMenuUI");
            go.transform.SetParent(parent, false);
            return go.AddComponent<MainMenuUI>();
        }

        public void Initialize(LobbyManager lobby)
        {
            _lobby = lobby;
            _profileManager = ServiceLocator.Get<ProfileManager>();
            _matchmaking = ServiceLocator.Get<MatchmakingClient>();
            Root = UIRoot.CreateCanvas("MainMenuCanvas", 10);
            Transform root = Root.transform;
            BuildTopBar(root);
            BuildLeftPanel(root);
            BuildRightButtons(root);
            BuildModals(root);
            RefreshProfile();
            SelectMode(GameMode.OfflineBattleRoyale);
            SelectMap(MapId.Greenland);
            if (_profileManager != null) _profileManager.OnProfileChanged += RefreshProfile;

            RewardService rewards = ServiceLocator.Get<RewardService>();
            if (rewards != null && _matchmaking != null && _matchmaking.IsOnline) rewards.TryFlushPending();
        }

        private void BuildTopBar(Transform root)
        {
            UIRoot.Panel(root, "TopBar", new Vector2(0, 1), new Vector2(1, 1), UIRoot.Background, new Vector2(0, -108));
            Texture2D logoTex = Resources.Load<Texture2D>("UI/logo");
            _logoImg = UIRoot.ImageBox(root, "Logo", new Vector2(-720, -54), new Vector2(400, 92), Color.white);
            _logoImg.sprite = UIRoot.SpriteFromTexture(logoTex);
            _logoImg.preserveAspect = true;

            _levelText = UIRoot.Label(root, "Level", "LVL 1", new Vector2(-120, -38), new Vector2(180, 40), 28, UIRoot.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _xpText = UIRoot.Label(root, "XP", "0 / 500 XP", new Vector2(-120, -76), new Vector2(220, 26), 17, UIRoot.TextColor, TextAnchor.MiddleLeft);
            _xpFill = UIRoot.ImageBox(root, "XPTrack", new Vector2(-10, -76), new Vector2(180, 12), new Color(0.2f, 0.25f, 0.32f));
            Image fill = UIRoot.ImageBox(root, "XPFill", new Vector2(-10, -76), new Vector2(180, 12), UIRoot.Gold);
            fill.rectTransform.SetParent(_xpFill.rectTransform, false);
            fill.rectTransform.anchorMin = new Vector2(0, 0);
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.pivot = new Vector2(0, 0.5f);
            fill.rectTransform.sizeDelta = new Vector2(180, 12);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            _xpFill = fill;

            UIRoot.ImageBox(root, "CoinIcon", new Vector2(360, -54), new Vector2(36, 36), UIRoot.Gold);
            _coinsText = UIRoot.Label(root, "Coins", "0", new Vector2(475, -54), new Vector2(180, 40), 28, UIRoot.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIRoot.ImageBox(root, "DiamondIcon", new Vector2(620, -54), new Vector2(32, 44), new Color(0.36f, 0.78f, 1f));
            _diamondsText = UIRoot.Label(root, "Diamonds", "0", new Vector2(730, -54), new Vector2(180, 40), 28, UIRoot.TextColor, TextAnchor.MiddleLeft, FontStyle.Bold);

            UIRoot.Button(root, "DAILY GIFT", new Vector2(890, -54), new Vector2(180, 64), () =>
            {
                ProfileManager p = ServiceLocator.Get<ProfileManager>();
                if (p != null)
                {
                    bool ok = p.ClaimDailyReward();
                    ShowToast(ok ? "DAILY REWARD: +300 COINS, +5 DIAMONDS" : "DAILY GIFT ALREADY CLAIMED");
                }
            }, new Color(0.72f, 0.42f, 0.14f), 20);
        }

        private void BuildLeftPanel(Transform root)
        {
            GameObject panel = UIRoot.Panel(root, "DeploymentPanel", new Vector2(0.035f, 0.10f), new Vector2(0.43f, 0.86f));
            Transform p = panel.transform;
            UIRoot.Label(p, "ModeHeader", "SELECT MODE", new Vector2(0, 325), new Vector2(500, 40), 24, UIRoot.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);

            _modeButtons = new Button[3];
            string[] modes = { "BATTLE ROYALE", "PRACTICE", "ONLINE" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _modeButtons[i] = UIRoot.Button(p, modes[i], new Vector2(-280 + i * 280, 265), new Vector2(255, 62),
                    () => SelectMode((GameMode)idx), UIRoot.PanelColor, 21);
            }
            _modeDesc = UIRoot.Label(p, "ModeDesc", "", new Vector2(0, 205), new Vector2(680, 50), 18, UIRoot.TextColor);

            UIRoot.Label(p, "MapHeader", "SELECT MAP", new Vector2(0, 140), new Vector2(500, 40), 24, UIRoot.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _mapButtons = new Button[3];
            MapDefinition[] maps = MapDatabase.All();
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _mapButtons[i] = UIRoot.Button(p, maps[i].displayName, new Vector2(-280 + i * 280, 75), new Vector2(255, 70),
                    () => SelectMap((MapId)idx), UIRoot.PanelColor, 22);
            }
            _mapDesc = UIRoot.Label(p, "MapDesc", "", new Vector2(0, -20), new Vector2(680, 90), 19, UIRoot.TextColor);

            UIRoot.Button(p, "START", "START BATTLE", new Vector2(0, -155), new Vector2(560, 100), () =>
            {
                AudioManager audio = ServiceLocator.Get<AudioManager>();
                if (audio != null) audio.Play2D(SoundId.UIClick, 0.7f);
                if (MatchSession.Mode == GameMode.OnlineBattleRoyale) StartOnlineQueue();
                else MatchSession.StartBattle();
            }, new Color(0.94f, 0.56f, 0.12f), 38);

            UIRoot.Label(p, "Footer", "50 COMBATANTS  •  LAST ONE STANDING WINS BOOYAH",
                         new Vector2(0, -260), new Vector2(680, 44), 17, new Color(0.68f, 0.76f, 0.86f));
        }

        private void BuildRightButtons(Transform root)
        {
            string[] labels = { "LOADOUT", "BOOYAH STORE", "PROFILE & MISSIONS", "EMOTE", "SETTINGS" };
            Action[] actions =
            {
                () => ShowModal(_inventory.Panel),
                () => ShowModal(_store.Panel),
                () => ShowModal(_profile.Panel),
                () => { if (_lobby != null && _lobby.Showroom != null) _lobby.Showroom.PlayEmote(); },
                () => ShowModal(_settings.Panel)
            };
            for (int i = 0; i < labels.Length; i++)
                UIRoot.Button(root, labels[i], new Vector2(745, 250 - i * 112), new Vector2(330, 88),
                              actions[i], new Color(0.10f, 0.15f, 0.23f, 0.92f), 22);
        }

        private void BuildModals(Transform root)
        {
            _modalBackdrop = UIRoot.Panel(root, "ModalBackdrop", Vector2.zero, Vector2.one,
                                          new Color(0f, 0f, 0f, 0.65f));
            _modalBackdrop.SetActive(false);
            _store = StoreUI.Ensure(root);
            _inventory = InventoryUI.Ensure(root);
            _profile = ProfileUI.Ensure(root);
            _settings = SettingsUI.Ensure(root);
            _store.SetVisible(false);
            _inventory.SetVisible(false);
            _profile.SetVisible(false);
            _settings.SetVisible(false);
        }

        private void ShowModal(GameObject panel)
        {
            if (panel == null) return;
            _modalBackdrop.SetActive(true);
            panel.SetActive(true);
            if (panel == _store.Panel) _store.Refresh();
            else if (panel == _inventory.Panel) _inventory.Refresh();
            else if (panel == _profile.Panel) _profile.Refresh();
            else if (panel == _settings.Panel) _settings.Refresh();
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.UIClick, 0.5f);
        }

        public void CloseModals()
        {
            _modalBackdrop.SetActive(false);
            if (_store != null) _store.SetVisible(false);
            if (_inventory != null) _inventory.SetVisible(false);
            if (_profile != null) _profile.SetVisible(false);
            if (_settings != null) _settings.SetVisible(false);
        }

        private void SelectMode(GameMode mode)
        {
            MatchSession.Mode = mode;
            for (int i = 0; i < _modeButtons.Length; i++)
            {
                ColorBlock cb = _modeButtons[i].colors;
                cb.normalColor = (int)mode == i ? UIRoot.Gold : UIRoot.PanelColor;
                _modeButtons[i].colors = cb;
            }
            _modeDesc.text = mode == GameMode.OfflineBattleRoyale
                ? "Full 50-player offline match against intelligent AI. Shrinking zone, loot & Booyah."
                : mode == GameMode.Practice
                    ? "Relaxed training with 24 bots, instant respawns and no blue-zone damage."
                    : "Queue for an authoritative online match with real players (server required).";
        }

        private void SelectMap(MapId mapId)
        {
            MatchSession.Map = mapId;
            MapDefinition def = MapDatabase.Get(mapId);
            for (int i = 0; i < _mapButtons.Length; i++)
            {
                ColorBlock cb = _mapButtons[i].colors;
                cb.normalColor = (int)mapId == i ? UIRoot.Accent : UIRoot.PanelColor;
                _mapButtons[i].colors = cb;
            }
            _mapDesc.text = def.displayName + " — " + def.subtitle + "\n" + def.description +
                            "\nSize: " + def.size + "m  |  POIs: " + def.pois.Length;
        }

        private void StartOnlineQueue()
        {
            if (_matchmaking == null || !_matchmaking.IsOnline || _matchmakingBusy)
            {
                ShowToast("ONLINE SERVER NOT CONFIGURED — PLAY OFFLINE BATTLE ROYALE");
                return;
            }
            _matchmakingBusy = true;
            ShowToast("MATCHMAKING...");
            _matchmaking.JoinQueue(MatchSession.Map, ticket =>
            {
                _matchmakingBusy = false;
                MatchSession.MatchId = ticket.matchId;
                if (ticket.ready) MatchSession.StartBattle();
                else ShowToast("QUEUE: " + ticket.playersInQueue + " PLAYERS WAITING");
            }, error => { _matchmakingBusy = false; ShowToast("MATCHMAKING FAILED: " + error); });
        }

        public void RefreshProfile()
        {
            if (_profileManager == null || _profileManager.Data == null) return;
            PlayerProfile p = _profileManager.Data;
            _levelText.text = "LVL " + p.level + "  " + p.displayName;
            int needed = PlayerProfile.XpRequiredForLevel(p.level);
            _xpText.text = p.xp + " / " + needed + " XP";
            _xpFill.rectTransform.sizeDelta = new Vector2(180f * Mathf.Clamp01(p.xp / (float)needed), 12f);
            _coinsText.text = p.coins.ToString("N0");
            _diamondsText.text = p.diamonds.ToString("N0");
            if (_store != null) _store.Refresh();
            if (_inventory != null) _inventory.Refresh();
            if (_profile != null) _profile.Refresh();
            if (_settings != null) _settings.Refresh();
            if (_lobby != null && _lobby.Showroom != null) _lobby.Showroom.RefreshCosmetics();
        }

        private GameObject _toast;
        private float _toastUntil;

        public void ShowToast(string message)
        {
            if (Root == null) return;
            if (_toast != null) Destroy(_toast);
            _toast = UIRoot.Panel(Root.transform, "Toast", new Vector2(0.25f, 0.06f), new Vector2(0.75f, 0.13f),
                                  new Color(0.06f, 0.10f, 0.16f, 0.92f));
            UIRoot.Label(_toast.transform, "ToastText", message, Vector2.zero, new Vector2(900, 70), 24, UIRoot.Gold);
            _toastUntil = Time.unscaledTime + 3f;
        }

        private void Update()
        {
            if (_toast != null && Time.unscaledTime > _toastUntil)
            {
                Destroy(_toast);
                _toast = null;
            }
            if (Input.GetKeyDown(KeyCode.Escape)) CloseModals();
        }
    }
}
