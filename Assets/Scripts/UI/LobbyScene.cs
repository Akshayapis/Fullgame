using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Voidstrike
{
    /// <summary>
    /// 3D main lobby: animated character on a podium with a parked jeep,
    /// sunset island backdrop, profile card, START, map/mode selector,
    /// Inventory, Booyah Store, missions/profile, settings, emotes and the
    /// bottom quick-action bar (Name / Rate Us / Policy / Games / Setting / Quit).
    /// </summary>
    public class LobbyScene : MonoBehaviour
    {
        private GameObject charRoot;
        private CharacterModel charModel;
        private float lobbyYaw = 14f;
        private float lobbyPitch = 3f;
        private Vector2 lookDragAccum;
        private Camera cam;
        private MapTheme currentTheme;
        private Material groundMat;
        private Material skyMat;
        private GameObject envRoot;

        // header widgets
        private Text nameText, levelText, coinsText, diamondsText, mapDescText, modeText, toastText;
        private Image xpFill;
        private GameObject dailyBtnGo;
        private string newWeaponsLine = "";
        private float weaponsCycleAt;

        // panels
        private GameObject storePanel, inventoryPanel, profilePanel, settingsPanel, namePanel, policyPanel;
        private string storeTab = "diamonds";
        private string invTab = "skins";
        private Transform storeContent, invContent, profileContent;
        private InputField nameInput;

        private const int TabDiamonds = 0, TabCoins = 1, TabSkins = 2, TabOutfits = 3, TabEmotes = 4;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            if (ProfileService.Profile == null) ProfileService.Load();
            QualityManager.ApplySavedOrAuto();
            BootScene.EnsureAudioManager();
        }

        private void Start()
        {
            BuildEnvironment(Session.Map);
            BuildCharacter();
            BuildUI();
            RefreshHeader();
            ProfileService.ProfileChanged += RefreshHeader;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(Sfx.LobbyLoop, 0.85f);
        }

        private void OnDestroy()
        {
            ProfileService.ProfileChanged -= RefreshHeader;
        }

        // ---------------------------------------------------------------- 3D lobby
        private void BuildEnvironment(MapId map)
        {
            currentTheme = MapThemes.Get(map);
            var theme = currentTheme;

            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera));
                go.tag = "MainCamera";
                cam = go.GetComponent<Camera>();
            }
            cam.fieldOfView = 55f;
            cam.farClipPlane = 800f;

            // sky
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                skyMat = new Material(skyShader);
                skyMat.SetColor("_SkyColor", theme.SkyTop);
                skyMat.SetColor("_GroundColor", theme.SkyBottom * 0.65f);
                skyMat.SetColor("_SunColor", theme.SunColor);
                skyMat.SetFloat("_SunSize", 0.09f);
                skyMat.SetFloat("_AtmosphereThickness", 0.85f);
                skyMat.SetFloat("_Exposure", 1.1f);
                RenderSettings.skybox = skyMat;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = theme.FogColor;
            RenderSettings.fogFarClipPlane = 260f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(theme.SkyBottom, Color.white, 0.45f) * theme.AmbientIntensity;

            var sunGo = GameObject.Find("Sun");
            if (sunGo == null)
            {
                sunGo = new GameObject("Sun");
                sunGo.transform.rotation = Quaternion.Euler(38f, -128f, 0f);
                var l = sunGo.AddComponent<Light>();
                l.type = LightType.Directional;
                l.shadows = LightShadows.Soft;
                l.shadowDistance = 120f;
            }
            else sunGo.transform.rotation = Quaternion.Euler(38f, -128f, 0f);
            var sun = sunGo.GetComponent<Light>();
            sun.color = theme.SunColor;
            sun.intensity = theme.SunIntensity;

            if (envRoot != null) Destroy(envRoot);
            var env = new GameObject("LobbyEnv");
            envRoot = env;
            // ground platform
            groundMat = MatLib.Solid(theme.Id == MapId.Snowfall ? new Color(0.8f, 0.85f, 0.92f)
                : theme.Id == MapId.DesertStorm ? new Color(0.72f, 0.6f, 0.42f)
                : new Color(0.42f, 0.5f, 0.44f), 0f, 0.55f);
            var ground = new GameObject("Ground");
            ground.transform.SetParent(env.transform);
            var gmf = ground.AddComponent<MeshFilter>(); gmf.sharedMesh = MeshLib.Cylinder;
            var gmr = ground.AddComponent<MeshRenderer>(); gmr.material = groundMat;
            ground.transform.localScale = new Vector3(46f, 0.4f, 46f);
            ground.transform.position = new Vector3(0, -0.2f, 0);
            // outer terrain disc (grass/sand/snow tinted plain)
            var outer = new GameObject("OuterGround");
            outer.transform.SetParent(env.transform);
            var omf = outer.AddComponent<MeshFilter>(); omf.sharedMesh = MeshLib.Cylinder;
            var omr = outer.AddComponent<MeshRenderer>();
            omr.material = MatLib.Textured(theme.GroundTexture, 0f, 0.2f);
            outer.transform.localScale = new Vector3(600f, 0.4f, 600f);
            outer.transform.position = new Vector3(0, -0.45f, 0);
            // podium
            var podium = new GameObject("Podium");
            podium.transform.SetParent(env.transform);
            var pmf = podium.AddComponent<MeshFilter>(); pmf.sharedMesh = MeshLib.Cylinder;
            var pmr = podium.AddComponent<MeshRenderer>();
            pmr.material = MatLib.Solid(new Color(0.16f, 0.18f, 0.22f), 0.3f, 0.35f);
            podium.transform.localScale = new Vector3(3.4f, 0.35f, 3.4f);
            podium.transform.position = new Vector3(0, 0.17f, 0);
            var ring = new GameObject("PodiumRing");
            ring.transform.SetParent(env.transform);
            var rmf = ring.AddComponent<MeshFilter>(); rmf.sharedMesh = MeshLib.Cylinder;
            var rmr = ring.AddComponent<MeshRenderer>();
            rmr.material = MatLib.Unlit(new Color(1f, 0.5f, 0.1f));
            ring.transform.localScale = new Vector3(3.7f, 0.06f, 3.7f);
            ring.transform.position = new Vector3(0, 0.36f, 0);

            // parked jeep (static display, no physics needed: strip collider after spawn)
            var jeep = VehicleController.Spawn(VehicleKind.Jeep, new Vector3(-4.4f, 0.05f, -1.4f), 38f, env.transform);
            var jc = jeep.GetComponent<Collider>();
            if (jc != null) Destroy(jc);
            jeep.DrawDistanceCulledOff();
            // spare truck silhouette right-back
            var truck = VehicleController.Spawn(VehicleKind.Truck, new Vector3(9f, 0.05f, -9f), -115f, env.transform);
            var tc = truck.GetComponent<Collider>();
            if (tc != null) Destroy(tc);

            // crates + barrels cluster
            var matWood = MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.5f);
            Dyn.Box(env, matWood, new Vector3(3.6f, 0.65f, -2.2f), new Vector3(1.3f, 1.3f, 1.3f), "Crate");
            Dyn.Box(env, matWood, new Vector3(3.5f, 1.9f, -2.1f), new Vector3(1.1f, 1.1f, 1.1f), "Crate2");
            Dyn.Box(env, matWood, new Vector3(4.8f, 0.65f, -1.2f), new Vector3(1.3f, 1.3f, 1.3f), "Crate3");
            var matRust = MatLib.Textured(ProceduralTextures.RustMetal(), 0.5f, 0.4f);
            Dyn.Mesh(env, matRust, MeshLib.Cylinder, new Vector3(-3.4f, 0.5f, 2.6f), new Vector3(0.75f, 1f, 0.75f), "Barrel");
            Dyn.Mesh(env, MatLib.Solid(new Color(0.15f, 0.35f, 0.7f), 0.4f, 0.4f), MeshLib.Cylinder, new Vector3(-2.6f, 0.5f, 3f), new Vector3(0.75f, 1f, 0.75f), "Barrel2");

            // distant port crane + containers silhouettes
            var dark = MatLib.Solid(new Color(0.16f, 0.2f, 0.26f), 0.3f, 0.5f);
            Dyn.Box(env, dark, new Vector3(-16f, 6f, -26f), new Vector3(1.4f, 12f, 1.4f), "CraneLeg");
            Dyn.Box(env, dark, new Vector3(-9f, 6f, -26f), new Vector3(1.4f, 12f, 1.4f), "CraneLeg2");
            Dyn.Box(env, dark, new Vector3(-12.5f, 12.4f, -26f), new Vector3(18f, 1.2f, 1.6f), "CraneBeam");
            var contCols = new[] { new Color(0.15f, 0.4f, 0.75f), new Color(0.9f, 0.5f, 0.08f), new Color(0.7f, 0.18f, 0.12f) };
            for (int i = 0; i < 3; i++)
                Dyn.Box(env, MatLib.Textured(ProceduralTextures.Corrugated(contCols[i]), 0.4f, 0.4f),
                    new Vector3(-19f + i * 13f, 1.3f, -30f), new Vector3(12f, 2.6f, 2.6f), "FarContainer");
            // low hills (cones) around
            var hillMat = MatLib.Solid(theme.Id == MapId.Snowfall ? new Color(0.78f, 0.84f, 0.92f) : new Color(0.3f, 0.42f, 0.26f), 0f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 55f * Mathf.Deg2Rad + 0.4f;
                var hp = new Vector3(Mathf.Cos(a) * 90f, 0, Mathf.Sin(a) * 90f - 30f);
                Dyn.Mesh(env, hillMat, MeshLib.Cone, hp, new Vector3(60f, 22f + i * 2f, 60f), "Hill");
            }
            // trees near lobby
            var matTrunk = MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.7f);
            var matLeaf = MatLib.Solid(treeColor(theme), 0f, 0.8f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.95f + 0.7f;
                var tp = new Vector3(Mathf.Cos(a) * (13f + i), 0, Mathf.Sin(a) * (11f + i) - 4f);
                if (Mathf.Abs(tp.x) < 6f && tp.z > -4f) continue;
                Dyn.Mesh(env, matTrunk, MeshLib.Cylinder, tp + Vector3.up * 1.6f, new Vector3(0.55f, 3.2f, 0.55f), "LobbyTrunk");
                Dyn.Mesh(env, matLeaf, MeshLib.Cone, tp + Vector3.up * 5.2f, new Vector3(4.2f, 5.5f, 4.2f), "LobbyTree");
            }
        }

        private static Color treeColor(MapTheme theme)
        {
            if (theme.Id == MapId.DesertStorm) return new Color(0.35f, 0.45f, 0.2f);
            if (theme.Id == MapId.Snowfall) return new Color(0.14f, 0.3f, 0.2f);
            return new Color(0.14f, 0.4f, 0.15f);
        }

        private void BuildCharacter()
        {
            if (charRoot != null) Destroy(charRoot);
            charRoot = new GameObject("LobbyCharacter");
            charRoot.transform.position = new Vector3(0, 0.35f, 0);
            charRoot.transform.rotation = Quaternion.Euler(0, 0f, 0); // faces +Z (camera)
            var outfit = Configs.Outfit(ProfileService.Profile.equippedOutfit);
            charModel = CharacterModel.Build(charRoot, outfit, 7);
            var skin = Configs.WeaponSkin(ProfileService.Profile.equippedWeaponSkin);
            var view = WeaponModels.Build(Configs.Weapon("vk416"), skin);
            charModel.SetWeaponView(view);
            charModel.SetBackpackLevel(2);
        }

        // ---------------------------------------------------------------- UI
        private void BuildUI()
        {
            var canvasGo = UIFactory.MakeCanvas("LobbyCanvas");
            var root = canvasGo.GetComponent<RectTransform>();

            // drag-to-orbit surface (behind panels)
            var lookZone = UIFactory.Image(root, "LobbyLook", new Color(0, 0, 0, 0), null,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            lookZone.rectTransform.offsetMin = Vector2.zero;
            lookZone.rectTransform.offsetMax = Vector2.zero;
            var drag = lookZone.gameObject.AddComponent<LobbyDrag>();
            drag.Owner = this;

            // title (top centre)
            UIFactory.Text(root, "Title", "VOIDSTRIKE ROYALE", 34, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(0, -40), new Vector2(640, 48));
            // override shadow for readability
            var titleGo = root.Find("Title");
            if (titleGo != null) titleGo.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.75f);

            // ---- profile card (top-left)
            var pc = UIFactory.Panel(root, "ProfileCard", new Color(0.04f, 0.07f, 0.12f, 0.85f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(190, -52), new Vector2(360, 88));
            var avatarBg = UIFactory.Image(pc.transform, "AvatarBg", UIColors.PanelLight, UIFactory.RoundedSprite,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(72, 72));
            var avTxt = UIFactory.Text(avatarBg.transform, "Av", "V", 34, UIColors.Accent2,
                TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            nameText = UIFactory.Text(pc.transform, "Name", "Player", 24, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.72f), new Vector2(1, 0.72f), new Vector2(40, 0), new Vector2(250, 30));
            levelText = UIFactory.Text(pc.transform, "Level", "LV. 1", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.38f), new Vector2(1, 0.38f), new Vector2(40, 0), new Vector2(250, 26));
            var xpBg = UIFactory.Image(pc.transform, "XpBg", new Color(0, 0, 0, 0.5f), null,
                new Vector2(0, 0.14f), new Vector2(1, 0.14f), new Vector2(40, 0), new Vector2(300, 9));
            xpFill = UIFactory.Image(xpBg.transform, "XpFill", UIColors.Accent2, null,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 9));
            xpFill.rectTransform.anchorMax = new Vector2(1, 0.5f);
            xpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            _ = avTxt;

            // ---- currencies (top-right)
            var coinPill = UIFactory.Panel(root, "CoinPill", new Color(0.04f, 0.07f, 0.12f, 0.85f),
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-330, -52), new Vector2(190, 56));
            UIFactory.Image(coinPill.transform, "CoinIcon", UIColors.Gold, UIFactory.CircleSprite,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(28, 28));
            coinsText = UIFactory.Text(coinPill.transform, "Coins", "350", 24, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.7f, 0.5f), new Vector2(62, 0), new Vector2(120, 40));
            UIFactory.Button(coinPill.transform, "AddCoins", "+", 30, UIColors.Accent, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(42, 42),
                () => OpenStoreTab("coins"));

            var diaPill = UIFactory.Panel(root, "DiaPill", new Color(0.04f, 0.07f, 0.12f, 0.85f),
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-120, -52), new Vector2(190, 56));
            var diaIcon = UIFactory.Image(diaPill.transform, "DiaIcon", new Color(0.35f, 0.85f, 1f, 1f), UIFactory.CircleSprite,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(26, 26));
            diaIcon.rectTransform.rotation = Quaternion.Euler(0, 0, 45f);
            diaIcon.rectTransform.sizeDelta = new Vector2(20, 20);
            diamondsText = UIFactory.Text(diaPill.transform, "Diamonds", "10", 24, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.7f, 0.5f), new Vector2(62, 0), new Vector2(120, 40));
            UIFactory.Button(diaPill.transform, "AddDia", "+", 30, UIColors.Accent, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, 0), new Vector2(42, 42),
                () => OpenStoreTab("diamonds"));

            // daily reward button (conditional)
            dailyBtnGo = UIFactory.Button(root, "DailyBtn", "DAILY +200", 20, UIColors.Gold, new Color(0.15f, 0.1f, 0.02f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(190, -128), new Vector2(220, 52),
                () =>
                {
                    if (ProfileService.ClaimDaily()) Toast("Daily reward claimed! +200 coins, +5 diamonds");
                    else Toast("Daily reward already claimed");
                    RefreshHeader();
                }).gameObject;

            // ---- right side action buttons
            UIFactory.Button(root, "BtnStore", "BOOYAH STORE", 24, UIColors.Accent, Color.white,
                new Vector2(1, 0.72f), new Vector2(1, 0.72f), new Vector2(-118, 0), new Vector2(210, 72),
                () => OpenStoreTab("diamonds"), UIFactory.GradientOrange);
            UIFactory.Button(root, "BtnInventorySide", "INVENTORY", 22, UIColors.PanelMid, Color.white,
                new Vector2(1, 0.72f), new Vector2(1, 0.72f), new Vector2(-118, -88), new Vector2(210, 64),
                () => OpenInventoryTab("skins"));
            UIFactory.Button(root, "BtnProfileSide", "PROFILE", 22, UIColors.PanelMid, Color.white,
                new Vector2(1, 0.72f), new Vector2(1, 0.72f), new Vector2(-118, -168), new Vector2(210, 64),
                () => { profilePanel.SetActive(true); RefreshProfilePanel(); ClickSnd(); });
            UIFactory.Button(root, "BtnEmoteSide", "EMOTE", 22, UIColors.PanelMid, Color.white,
                new Vector2(1, 0.72f), new Vector2(1, 0.72f), new Vector2(-118, -248), new Vector2(210, 64),
                () =>
                {
                    if (charModel != null) charModel.PlayEmote(ProfileService.Profile.equippedEmote, 3f);
                    ClickSnd();
                });

            // ---- map + mode selector (left-centre card)
            var mapCard = UIFactory.Panel(root, "MapCard", new Color(0.04f, 0.07f, 0.12f, 0.82f),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(170, 40), new Vector2(320, 300));
            UIFactory.Text(mapCard.transform, "MapTitle", "SELECT MAP", 20, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(280, 28));
            string[] mapNames = { "GREENLAND", "DESERT STORM", "SNOWFALL" };
            for (int i = 0; i < 3; i++)
            {
                int mi = i;
                UIFactory.Button(mapCard.transform, "Map" + i, mapNames[i], 21,
                    (int)Session.Map == i ? UIColors.Accent : UIColors.PanelLight, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -76 - i * 56), new Vector2(280, 48),
                    () =>
                    {
                        Session.Map = (MapId)mi;
                        BuildEnvironment(Session.Map);
                        BuildCharacter();
                        RefreshMapCard(mapCard);
                        ClickSnd();
                    });
            }
            mapDescText = UIFactory.Text(mapCard.transform, "MapDesc", "", 16, UIColors.TextMain,
                TextAnchor.UpperCenter, FontStyle.Normal, new Vector2(0.06f, 0), new Vector2(0.94f, 0.42f), Vector2.zero, Vector2.zero);
            mapDescText.rectTransform.offsetMin = new Vector2(10, 86);
            mapDescText.rectTransform.offsetMax = new Vector2(-10, -196);
            // mode toggle row inside card bottom
            UIFactory.Button(mapCard.transform, "ModeBR", "BATTLE ROYALE", 18, UIColors.Accent, Color.white,
                new Vector2(0.25f, 0), new Vector2(0.25f, 0), Vector2.zero, new Vector2(146, 44),
                () => { Session.Mode = GameMode.BattleRoyale; RefreshMapCard(mapCard); ClickSnd(); });
            UIFactory.Button(mapCard.transform, "ModePrac", "PRACTICE", 18, UIColors.PanelLight, Color.white,
                new Vector2(0.75f, 0), new Vector2(0.75f, 0), Vector2.zero, new Vector2(146, 44),
                () => { Session.Mode = GameMode.Practice; RefreshMapCard(mapCard); ClickSnd(); });
            modeText = UIFactory.Text(mapCard.transform, "ModeNote", "50 fighters - offline", 15, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(280, 22));
            RefreshMapCard(mapCard);

            // ---- NEW WEAPONS banner (right-centre)
            var nw = UIFactory.Panel(root, "NewWeapons", new Color(0.04f, 0.07f, 0.12f, 0.7f),
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-160, 150), new Vector2(300, 96));
            UIFactory.Text(nw.transform, "NwTitle", "NEW WEAPONS", 24, UIColors.Accent2,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(280, 32));
            var nwLine = UIFactory.Text(nw.transform, "NwLine", "LR-98 Bolt Sniper", 20, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.38f), new Vector2(0.5f, 0.38f), Vector2.zero, new Vector2(280, 30));
            nwLine.name = "NewWeaponsLine";
            UIFactory.Button(nw.transform, "NwBtn", "VIEW IN STORE", 15, UIColors.PanelLight, Color.white,
                new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), Vector2.zero, new Vector2(170, 30),
                () => OpenStoreTab("skins"));

            // ---- inventory card (bottom-left)
            UIFactory.Button(root, "BtnInventory", "INVENTORY", 20, UIColors.PanelMid, Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(86, 128), new Vector2(150, 150),
                () => OpenInventoryTab("outfits"));

            // ---- START (bottom-right, big flaming)
            var startBtn = UIFactory.Button(root, "BtnStart", "START", 40, Color.white, Color.white,
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(-170, 120), new Vector2(310, 104),
                StartMatch, UIFactory.GradientOrange);
            var st = startBtn.GetComponentInChildren<Text>();
            if (st != null) { st.fontSize = 42; st.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.6f); }

            // ---- bottom quick-action bar (like reference lobby)
            var bar = UIFactory.Panel(root, "BottomBar", new Color(0.03f, 0.05f, 0.09f, 0.85f),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 30), new Vector2(0, 60));
            bar.rectTransform.offsetMin = new Vector2(0, 0);
            bar.rectTransform.offsetMax = new Vector2(0, 60);
            string[][] items =
            {
                new[]{"NAME", "name"}, new[]{"RATE US", "rate"}, new[]{"POLICY", "policy"},
                new[]{"GAMES", "games"}, new[]{"SETTING", "settings"}, new[]{"Quit", "quit"},
            };
            for (int i = 0; i < items.Length; i++)
            {
                string act = items[i][1];
                float fx0 = i / 6f, fx1 = (i + 1) / 6f;
                UIFactory.Button(bar.transform, "Bar_" + act, items[i][0], 20, new Color(0.08f, 0.11f, 0.17f, 0.9f), Color.white,
                    new Vector2(fx0, 0), new Vector2(fx1, 0), Vector2.zero, new Vector2(-10, -10),
                    () => BottomAction(act));
            }
            // fix bar button offsets (anchors stretch): shrink each by margin via offsets
            foreach (Transform ch in bar.transform)
            {
                var rt = ch as RectTransform;
                if (rt != null) { rt.offsetMin = new Vector2(4, 6); rt.offsetMax = new Vector2(-4, -6); }
            }

            // ---- toast
            toastText = UIFactory.Text(root, "Toast", "", 24, UIColors.Gold,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.24f), new Vector2(0.5f, 0.24f), Vector2.zero, new Vector2(900, 40));
            toastText.gameObject.SetActive(false);

            BuildStorePanel(root);
            BuildInventoryPanel(root);
            BuildProfilePanel(root);
            BuildSettingsPanel(root);
            BuildNamePanel(root);
            BuildPolicyPanel(root);
            RefreshHeader();
        }

        private void RefreshMapCard(GameObject mapCard)
        {
            if (mapCard == null) return;
            var theme = MapThemes.Get(Session.Map);
            if (mapDescText != null) mapDescText.text = theme.Description + "\n50 fighters - offline bots";
            foreach (Transform ch in mapCard.transform)
            {
                if (ch.name.StartsWith("Map") && ch.name.Length == 4)
                {
                    int idx = ch.name[3] - '0';
                    var img = ch.GetComponent<Image>();
                    if (img != null) img.color = idx == (int)Session.Map ? UIColors.Accent : UIColors.PanelLight;
                }
                if (ch.name == "ModeBR")
                {
                    var img = ch.GetComponent<Image>();
                    if (img != null) img.color = Session.Mode == GameMode.BattleRoyale ? UIColors.Accent : UIColors.PanelLight;
                }
                if (ch.name == "ModePrac")
                {
                    var img = ch.GetComponent<Image>();
                    if (img != null) img.color = Session.Mode == GameMode.Practice ? UIColors.Accent : UIColors.PanelLight;
                }
            }
            if (modeText != null)
                modeText.text = Session.Mode == GameMode.BattleRoyale ? "50 fighters - last one standing wins" : "10 bots - endless respawn practice";
        }

        private void StartMatch()
        {
            ClickSnd();
            Toast(Session.Mode == GameMode.BattleRoyale ? "Dropping into " + MapThemes.Name(Session.Map) + "..." : "Practice match starting...");
            var sceneName = Session.Mode == GameMode.Practice && false ? "Practice"
                : Session.Map == MapId.Greenland ? "Map_Greenland"
                : Session.Map == MapId.DesertStorm ? "Map_DesertStorm" : "Map_Snowfall";
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }

        private void BottomAction(string act)
        {
            ClickSnd();
            switch (act)
            {
                case "name": namePanel.SetActive(true); break;
                case "rate":
                    Application.OpenURL("https://play.google.com/store/apps/details?id=com.voidstrike.royale");
                    break;
                case "policy": policyPanel.SetActive(true); break;
                case "games":
                    Toast("More Voidstrike games coming soon!");
                    break;
                case "settings": settingsPanel.SetActive(true); RefreshSettingsPanel(); break;
                case "quit":
#if UNITY_EDITOR
                    Toast("Quit works in the Android build");
#else
                    Application.Quit();
#endif
                    break;
            }
        }

        // ---------------------------------------------------------------- panels: common
        private GameObject MakePanelSkeleton(RectTransform root, string name, string title, out Transform content, float topInset = 120f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.82f);
            var card = new GameObject("Card", typeof(RectTransform));
            card.transform.SetParent(go.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(1080, 700);
            var cimg = card.AddComponent<Image>();
            cimg.sprite = UIFactory.RoundedSprite;
            cimg.color = UIColors.PanelMid;
            UIFactory.Text(card.transform, "Title", title, 36, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-120, -42), new Vector2(700, 50));
            UIFactory.Button(card.transform, "Close", "X", 26, UIColors.Danger, Color.white,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-46, -42), new Vector2(64, 56),
                () => { go.SetActive(false); ClickSnd(); });
            // scrollable viewport (rows can exceed the card height on Profile)
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(card.transform, false);
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(30, 24);
            vpRt.offsetMax = new Vector2(-30, -topInset);
            vpRt.gameObject.AddComponent<RectMask2D>();
            var vpImg = vpRt.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.12f);
            var inner = new GameObject("ContentInner", typeof(RectTransform));
            inner.transform.SetParent(viewport.transform, false);
            var inRt = inner.GetComponent<RectTransform>();
            inRt.anchorMin = new Vector2(0, 1); inRt.anchorMax = new Vector2(1, 1);
            inRt.pivot = new Vector2(0.5f, 1);
            inRt.offsetMin = new Vector2(0, -1600);
            inRt.offsetMax = new Vector2(0, 0);
            inRt.anchoredPosition = Vector2.zero;
            content = inner.transform;
            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.content = inRt;
            scroll.viewport = vpRt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 28f;
            go.SetActive(false);
            return go;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        private void Toast(string msg)
        {
            if (toastText == null) return;
            toastText.text = msg;
            toastText.gameObject.SetActive(true);
            toastText.color = new Color(UIColors.Gold.r, UIColors.Gold.g, UIColors.Gold.b, 1f);
            CancelInvoke(nameof(HideToast));
            Invoke(nameof(HideToast), 2.4f);
        }

        private void HideToast()
        {
            if (toastText != null) toastText.gameObject.SetActive(false);
        }

        private void ClickSnd()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UiClick, 0.5f);
        }

        // ---------------------------------------------------------------- store
        private string[] storeTabs = { "DIAMONDS", "COINS", "WEAPON SKINS", "OUTFITS", "EMOTES" };

        private void BuildStorePanel(RectTransform root)
        {
            storePanel = MakePanelSkeleton(root, "StorePanel", "BOOYAH STORE", out storeContent, 175f);
            // tabs row inside card (above content)
            var card = storeContent.parent;
            for (int i = 0; i < storeTabs.Length; i++)
            {
                int ti = i;
                string tabId = TabId(i);
                var btn = UIFactory.Button(card, "StoreTab" + i, storeTabs[i], 17, UIColors.PanelLight, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-400 + i * 200, -108), new Vector2(188, 48),
                    () => RefreshStoreTab(tabId), UIFactory.RoundedSprite);
                _ = btn;
            }
        }

        private static string TabId(int i)
        {
            switch (i) { case 0: return "diamonds"; case 1: return "coins"; case 2: return "skins"; case 3: return "outfits"; default: return "emotes"; }
        }

        private void OpenStoreTab(string tab)
        {
            storePanel.SetActive(true);
            inventoryPanel.SetActive(false);
            profilePanel.SetActive(false);
            RefreshStoreTab(tab);
            ClickSnd();
        }

        private void RefreshStoreTab(string tab)
        {
            storeTab = tab;
            ClearChildren(storeContent);
            // tab highlight
            var card = storeContent.parent;
            for (int i = 0; i < storeTabs.Length; i++)
            {
                var t = card.Find("StoreTab" + i);
                if (t == null) continue;
                var img = t.GetComponent<Image>();
                if (img != null) img.color = TabId(i) == tab ? UIColors.Accent : UIColors.PanelLight;
            }
            var prof = ProfileService.Profile;
            int row = 0;
            if (tab == "diamonds")
            {
                foreach (var pack in Configs.DiamondPacks)
                {
                    string label = pack.tag + "  -  " + pack.diamonds + " Diamonds";
                    AddShopRow(storeContent, row++, label, "$" + pack.priceUsd.ToString("0.00"), "BUY", UIColors.Accent, () =>
                    {
                        StoreBilling.BuyDiamondPack(pack, (ok, msg) =>
                        {
                            Toast(msg);
                            RefreshHeader();
                            if (storePanel.activeSelf) RefreshStoreTab(storeTab);
                        });
                        _ = prof;
                    });
                }
                AddShopNote(storeContent, row, "Payments run through Google Play Billing in production builds (test purchases grant instantly in dev).");
            }
            else if (tab == "coins")
            {
                foreach (var pack in Configs.CoinPacks)
                {
                    string cost = pack.diamondCost == 0 ? "FREE" : pack.diamondCost + " diamonds";
                    AddShopRow(storeContent, row++, pack.coins + " Coins", cost, "EXCHANGE", UIColors.Accent, () =>
                    {
                        if (pack.diamondCost == 0)
                        {
                            Economy.GrantCoins(pack.coins, "store_free:" + pack.id);
                            Toast("+" + pack.coins + " Coins");
                        }
                        else if (Economy.SpendDiamonds(pack.diamondCost))
                        {
                            Economy.GrantCoins(pack.coins, "store_exchange:" + pack.id);
                            Toast("+" + pack.coins + " Coins");
                        }
                        else Toast("Not enough diamonds");
                        RefreshHeader();
                        if (storePanel.activeSelf) RefreshStoreTab(storeTab);
                    });
                }
                AddShopNote(storeContent, row, "Earn coins in matches: kills, damage, placement and the Booyah win all pay out.");
            }
            else if (tab == "skins")
            {
                foreach (var s in Configs.WeaponSkins)
                {
                    bool owned = Cosmetics.OwnsWeaponSkin(s.id);
                    bool equipped = prof.equippedWeaponSkin == s.id;
                    string price = s.price == 0 ? "FREE" : s.price + (s.currency == 1 ? " dia" : " coins");
                    AddShopRow(storeContent, row++, s.name + " (weapon skin)", owned ? (equipped ? "EQUIPPED" : "OWNED") : price,
                        owned ? (equipped ? "ON" : "EQUIP") : "BUY",
                        equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned)
                            {
                                if (Cosmetics.BuyWeaponSkin(s.id)) { Toast("Bought " + s.name); BuildCharacter(); }
                                else Toast("Not enough currency");
                            }
                            else { Cosmetics.EquipWeaponSkin(s.id); BuildCharacter(); Toast(s.name + " equipped"); }
                            RefreshHeader();
                            RefreshStoreTab(storeTab);
                        }, s.Color);
                }
            }
            else if (tab == "outfits")
            {
                foreach (var o in Configs.Outfits)
                {
                    bool owned = Cosmetics.OwnsOutfit(o.id);
                    bool equipped = prof.equippedOutfit == o.id;
                    string price = o.price == 0 ? "FREE" : o.price + (o.currency == 1 ? " dia" : " coins");
                    AddShopRow(storeContent, row++, o.name + " (outfit)", owned ? (equipped ? "EQUIPPED" : "OWNED") : price,
                        owned ? (equipped ? "ON" : "EQUIP") : "BUY",
                        equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned)
                            {
                                if (Cosmetics.BuyOutfit(o.id)) { Toast("Bought " + o.name); BuildCharacter(); }
                                else Toast("Not enough currency");
                            }
                            else { Cosmetics.EquipOutfit(o.id); BuildCharacter(); Toast(o.name + " equipped"); }
                            RefreshHeader();
                            RefreshStoreTab(storeTab);
                        }, o.Shirt);
                }
            }
            else // emotes
            {
                foreach (var e in Configs.Emotes)
                {
                    bool owned = Cosmetics.OwnsEmote(e.id);
                    bool equipped = prof.equippedEmote == e.id;
                    string price = e.price == 0 ? "FREE" : e.price + (e.currency == 1 ? " dia" : " coins");
                    AddShopRow(storeContent, row++, e.name + " (emote)", owned ? (equipped ? "EQUIPPED" : "OWNED") : price,
                        owned ? (equipped ? "ON" : "PLAY") : "BUY",
                        equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned)
                            {
                                if (Cosmetics.BuyEmote(e.id)) Toast("Bought " + e.name);
                                else Toast("Not enough currency");
                            }
                            else
                            {
                                Cosmetics.EquipEmote(e.id);
                                if (charModel != null) charModel.PlayEmote(e.id, 3f);
                                Toast(e.name);
                            }
                            RefreshHeader();
                            RefreshStoreTab(storeTab);
                        });
                }
            }
        }

        private void AddShopRow(Transform parent, int row, string label, string price, string btnLabel, Color btnColor, Action onClick, Color? swatch = null)
        {
            var y = -50 - row * 86;
            var rowGo = UIFactory.Panel(parent, "Row" + row, new Color(0.06f, 0.09f, 0.15f, 0.9f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(-16, 72));
            rowGo.rectTransform.offsetMin = new Vector2(8, y - 36);
            rowGo.rectTransform.offsetMax = new Vector2(-8, y + 36);
            if (swatch.HasValue)
            {
                var sw = UIFactory.Image(rowGo.transform, "Swatch", swatch.Value, UIFactory.RoundedSprite,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(64, 52));
                sw.raycastTarget = false;
            }
            float tx = swatch.HasValue ? 70f : 18f;
            UIFactory.Text(rowGo.transform, "Label", label, 22, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.55f, 0.5f), new Vector2(tx + 120, 0), new Vector2(460, 44));
            UIFactory.Text(rowGo.transform, "Price", price, 20, UIColors.Gold,
                TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(0.55f, 0.5f), new Vector2(0.78f, 0.5f), new Vector2(60, 0), new Vector2(200, 40));
            UIFactory.Button(rowGo.transform, "Buy", btnLabel, 20, btnColor, Color.white,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-86, 0), new Vector2(150, 50), onClick);
        }

        private void AddShopNote(Transform parent, int row, string text)
        {
            var y = -60 - row * 86;
            var t = UIFactory.Text(parent, "Note", text, 17, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, y), new Vector2(900, 40));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        // ---------------------------------------------------------------- inventory panel
        private void BuildInventoryPanel(RectTransform root)
        {
            inventoryPanel = MakePanelSkeleton(root, "InventoryPanel", "INVENTORY", out invContent, 175f);
            var card = invContent.parent;
            string[] tabs = { "WEAPON SKINS", "OUTFITS", "EMOTES" };
            string[] ids = { "skins", "outfits", "emotes" };
            for (int i = 0; i < tabs.Length; i++)
            {
                string id = ids[i];
                UIFactory.Button(card, "InvTab" + i, tabs[i], 18, UIColors.PanelLight, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-210 + i * 210, -108), new Vector2(196, 48),
                    () => RefreshInventoryTab(id));
            }
        }

        private void OpenInventoryTab(string tab)
        {
            inventoryPanel.SetActive(true);
            storePanel.SetActive(false);
            profilePanel.SetActive(false);
            RefreshInventoryTab(tab);
            ClickSnd();
        }

        private void RefreshInventoryTab(string tab)
        {
            invTab = tab;
            ClearChildren(invContent);
            var card = invContent.parent;
            var ids = new[] { "skins", "outfits", "emotes" };
            for (int i = 0; i < 3; i++)
            {
                var t = card.Find("InvTab" + i);
                if (t == null) continue;
                var img = t.GetComponent<Image>();
                if (img != null) img.color = ids[i] == tab ? UIColors.Accent : UIColors.PanelLight;
            }
            var prof = ProfileService.Profile;
            int row = 0;
            if (tab == "skins")
            {
                foreach (var s in Configs.WeaponSkins)
                {
                    bool owned = Cosmetics.OwnsWeaponSkin(s.id);
                    bool equipped = prof.equippedWeaponSkin == s.id;
                    AddShopRow(invContent, row++, s.name, owned ? (equipped ? "EQUIPPED" : "Tap to equip") : "Locked - visit store",
                        owned ? (equipped ? "ON" : "EQUIP") : "STORE", equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned) OpenStoreTab("skins");
                            else { Cosmetics.EquipWeaponSkin(s.id); BuildCharacter(); Toast(s.name + " equipped"); RefreshInventoryTab(invTab); }
                        }, s.Color);
                }
            }
            else if (tab == "outfits")
            {
                foreach (var o in Configs.Outfits)
                {
                    bool owned = Cosmetics.OwnsOutfit(o.id);
                    bool equipped = prof.equippedOutfit == o.id;
                    AddShopRow(invContent, row++, o.name, owned ? (equipped ? "EQUIPPED" : "Tap to equip") : "Locked - visit store",
                        owned ? (equipped ? "ON" : "EQUIP") : "STORE", equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned) OpenStoreTab("outfits");
                            else { Cosmetics.EquipOutfit(o.id); BuildCharacter(); Toast(o.name + " equipped"); RefreshInventoryTab(invTab); }
                        }, o.Shirt);
                }
            }
            else
            {
                foreach (var e in Configs.Emotes)
                {
                    bool owned = Cosmetics.OwnsEmote(e.id);
                    bool equipped = prof.equippedEmote == e.id;
                    AddShopRow(invContent, row++, e.name, owned ? (equipped ? "EQUIPPED" : "Tap to equip + preview") : "Locked - visit store",
                        owned ? (equipped ? "ON" : "EQUIP") : "STORE", equipped ? UIColors.Good : UIColors.Accent,
                        () =>
                        {
                            if (!owned) OpenStoreTab("emotes");
                            else
                            {
                                Cosmetics.EquipEmote(e.id);
                                if (charModel != null) charModel.PlayEmote(e.id, 3f);
                                RefreshInventoryTab(invTab);
                            }
                        });
                }
            }
        }

        // ---------------------------------------------------------------- profile panel
        private void BuildProfilePanel(RectTransform root)
        {
            profilePanel = MakePanelSkeleton(root, "ProfilePanel", "PROFILE", out profileContent);
        }

        private void RefreshProfilePanel()
        {
            ClearChildren(profileContent);
            var p = ProfileService.Profile;
            float wr = p.matches > 0 ? (float)p.wins / p.matches * 100f : 0f;
            string stats =
                "Level " + p.level + "   (" + p.xp + "/" + p.XpToNext + " XP)\n" +
                "Matches: " + p.matches + "    Wins: " + p.wins + "    Win rate: " + wr.ToString("0") + "%\n" +
                "Kills: " + p.killsTotal + "    Headshots: " + p.headshotsTotal + "    Damage: " + p.damageTotal + "\n" +
                "Coins: " + p.coins + "    Diamonds: " + p.diamonds + "    Missions done: " + p.missionsCompleted;
            var st = UIFactory.Text(profileContent, "Stats", stats, 21, Color.white,
                TextAnchor.UpperLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -30), new Vector2(980, 110));
            st.rectTransform.offsetMin = new Vector2(10, -140);
            st.rectTransform.offsetMax = new Vector2(-10, -10);

            int row = 0;
            UIFactory.Text(profileContent, "MH", "DAILY MISSIONS", 22, UIColors.Accent2,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -168), new Vector2(600, 30));
            foreach (var m in p.missions)
            {
                string label = m.title + " - " + m.description + "  (" + m.progress + "/" + m.goal + ")";
                string btn = m.claimed ? "CLAIMED" : m.Done ? "CLAIM" : "…";
                var captured = m;
                AddShopRow(profileContent, row++, label, "+" + m.rewardCoins + "c / +" + m.rewardXp + "xp",
                    btn, m.Done && !m.claimed ? UIColors.Good : UIColors.PanelLight,
                    () =>
                    {
                        if (ProfileService.ClaimMission(captured)) { Toast("Mission reward claimed!"); RefreshHeader(); RefreshProfilePanel(); }
                    });
            }

            UIFactory.Text(profileContent, "AH", "ACHIEVEMENTS", 22, UIColors.Accent2,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -168 - row * 86), new Vector2(600, 30));
            row++;
            foreach (var a in ProfileService.Achievements)
            {
                bool un = p.unlockedAchievements.Contains(a.id);
                AddShopRow(profileContent, row++, (un ? "[DONE] " : "") + a.title + " - " + a.description,
                    "+" + a.rewardCoins + "c", un ? "DONE" : "LOCKED", un ? UIColors.Good : UIColors.PanelLight, () => { });
            }

            UIFactory.Text(profileContent, "HH", "MATCH HISTORY", 22, UIColors.Accent2,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -168 - row * 86), new Vector2(600, 30));
            row++;
            if (p.history.Count == 0)
                AddShopNote(profileContent, row++, "No matches yet - tap START and get that Booyah!");
            foreach (var h in p.history)
            {
                if (row > 14) break;
                string label = h.date + "  " + MapThemes.Name((MapId)h.map) + "  #" + h.placement + "  K:" + h.kills + "  DMG:" + h.damage;
                AddShopRow(profileContent, row++, label, (h.won ? "BOOYAH " : "") + "+" + h.coinsEarned + "c",
                    h.won ? "WIN" : "—", h.won ? UIColors.Gold : UIColors.PanelLight, () => { });
            }
        }

        // ---------------------------------------------------------------- settings panel
        private Text serverStatusText;
        private Slider sensSliderRef, musicSliderRef, sfxSliderRef;

        private void BuildSettingsPanel(RectTransform root)
        {
            settingsPanel = MakePanelSkeleton(root, "SettingsPanel", "SETTINGS", out var content);
            var card = content.parent;
            int y = 0;
            UIFactory.Text(card, "SensT", "LOOK SENSITIVITY", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(60, -150 - y), new Vector2(280, 30));
            sensSliderRef = MakeSlider(card, new Vector2(360, -150 - y), PlayerPrefs.GetFloat("vs_sens", 1f), 0.4f, 2.4f,
                v => { PlayerPrefs.SetFloat("vs_sens", v); PlayerPrefs.Save(); });
            y += 56;
            UIFactory.Text(card, "MusicT", "MUSIC VOLUME", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(60, -150 - y), new Vector2(280, 30));
            musicSliderRef = MakeSlider(card, new Vector2(360, -150 - y), PlayerPrefs.GetFloat("vs_vol_music", 0.6f), 0f, 1f,
                v => { if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(AudioManager.Instance.MasterVolume, v, AudioManager.Instance.SfxVolume); });
            y += 56;
            UIFactory.Text(card, "SfxT", "SOUND FX VOLUME", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(60, -150 - y), new Vector2(280, 30));
            sfxSliderRef = MakeSlider(card, new Vector2(360, -150 - y), PlayerPrefs.GetFloat("vs_vol_sfx", 1f), 0f, 1f,
                v => { if (AudioManager.Instance != null) AudioManager.Instance.SetVolumes(AudioManager.Instance.MasterVolume, AudioManager.Instance.MusicVolume, v); });
            y += 70;
            UIFactory.Text(card, "QT", "GRAPHICS QUALITY", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(60, -150 - y), new Vector2(320, 30));
            string[] qnames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            for (int i = 0; i < 4; i++)
            {
                int lvl = i;
                UIFactory.Button(card, "QBtn" + i, qnames[i], 18, UIColors.PanelLight, Color.white,
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(400 + i * 150, -150 - y), new Vector2(136, 48),
                    () => { QualityManager.Apply(lvl); Toast("Graphics: " + qnames[lvl] + " (applies next match)"); RefreshSettingsPanel(); });
            }
            y += 64;
            UIFactory.Button(card, "AutoQ", "AUTO-DETECT QUALITY", 18, UIColors.PanelMid, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -150 - y), new Vector2(280, 48),
                () => { int lvl = QualityManager.AutoDetect(); QualityManager.Apply(lvl); Toast("Auto quality: tier " + lvl); RefreshSettingsPanel(); });
            y += 74;
            UIFactory.Text(card, "InvT", "INVERT LOOK (Y)", 19, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.4f, 1), new Vector2(60, -150 - y), new Vector2(320, 30));
            UIFactory.Button(card, "InvBtn", PlayerPrefs.GetInt("vs_invert_y", 0) == 1 ? "ON" : "OFF", 18,
                PlayerPrefs.GetInt("vs_invert_y", 0) == 1 ? UIColors.Accent : UIColors.PanelLight, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(400, -150 - y), new Vector2(136, 48),
                () =>
                {
                    int nv = PlayerPrefs.GetInt("vs_invert_y", 0) == 1 ? 0 : 1;
                    PlayerPrefs.SetInt("vs_invert_y", nv);
                    PlayerPrefs.Save();
                    RefreshSettingsPanel();
                });
            y += 80;
            serverStatusText = UIFactory.Text(card, "ServerStatus", "", 17, UIColors.TextDim,
                TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -150 - y), new Vector2(900, 60));
            serverStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            y += 76;
            UIFactory.Text(card, "ResetT", "RESET PROFILE (deletes progress)", 19, UIColors.Danger,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(60, -150 - y), new Vector2(480, 30));
            UIFactory.Button(card, "ResetBtn", "RESET", 18, UIColors.Danger, Color.white,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(560, -150 - y), new Vector2(160, 48),
                () =>
                {
                    PlayerPrefs.DeleteKey("vs_player_name");
                    try { System.IO.File.Delete(System.IO.Path.Combine(Application.persistentDataPath, "voidstrike_profile.dat")); } catch { }
                    Toast("Profile reset - restart the game");
                });
        }

        private Slider MakeSlider(Transform parent, Vector2 anchoredPos, float value, float min, float max, Action<float> onChange)
        {
            var go = new GameObject("Slider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(420, 30);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.11f, 0.18f, 1f);
            var slider = go.AddComponent<Slider>();
            slider.minValue = min; slider.maxValue = max; slider.value = value;
            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(go.transform, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0, 0.5f); frt.anchorMax = new Vector2(0, 0.5f);
            frt.sizeDelta = new Vector2(10, 16);
            var fimg = fillGo.AddComponent<Image>();
            fimg.color = UIColors.Accent;
            slider.fillRect = frt;
            var handleGo = new GameObject("Handle", typeof(RectTransform));
            handleGo.transform.SetParent(go.transform, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(34, 34);
            var himg = handleGo.AddComponent<Image>();
            himg.sprite = UIFactory.CircleSprite; himg.color = Color.white;
            slider.handleRect = hrt;
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
        }

        private void RefreshSettingsPanel()
        {
            if (sensSliderRef != null) sensSliderRef.value = PlayerPrefs.GetFloat("vs_sens", 1f);
            if (musicSliderRef != null) musicSliderRef.value = PlayerPrefs.GetFloat("vs_vol_music", 0.6f);
            if (sfxSliderRef != null) sfxSliderRef.value = PlayerPrefs.GetFloat("vs_vol_sfx", 1f);
            if (serverStatusText != null)
            {
                serverStatusText.text = Economy.OnlineConfigured
                    ? "Online reward service: " + Economy.ServerUrl + " (rewards server-validated)"
                    : "Offline mode: rewards validated on-device and queued.\nSet a server URL (PlayerPrefs vs_server_url) to enable authoritative online rewards - see Docs/ONLINE_SERVER.md.";
            }
            var card = settingsPanel != null ? settingsPanel.transform.Find("Card") : null;
            if (card != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var b = card.Find("QBtn" + i);
                    if (b == null) continue;
                    var img = b.GetComponent<Image>();
                    if (img != null) img.color = i == QualityManager.CurrentLevel ? UIColors.Accent : UIColors.PanelLight;
                }
                var inv = card.Find("InvBtn");
                if (inv != null)
                {
                    var img = inv.GetComponent<Image>();
                    var on = PlayerPrefs.GetInt("vs_invert_y", 0) == 1;
                    if (img != null) img.color = on ? UIColors.Accent : UIColors.PanelLight;
                    var t = inv.GetComponentInChildren<Text>();
                    if (t != null) t.text = on ? "ON" : "OFF";
                }
            }
        }

        // ---------------------------------------------------------------- name + policy panels
        private void BuildNamePanel(RectTransform root)
        {
            namePanel = MakePanelSkeleton(root, "NamePanel", "PLAYER NAME", out var content);
            var card = content.parent;
            UIFactory.Text(card, "Hint", "Choose your battleground name:", 20, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(600, 34));
            var inputGo = new GameObject("NameInput", typeof(RectTransform));
            inputGo.transform.SetParent(card, false);
            var irt = inputGo.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.56f);
            irt.sizeDelta = new Vector2(520, 64);
            var ibg = inputGo.AddComponent<Image>();
            ibg.color = new Color(0.05f, 0.07f, 0.12f, 1f);
            ibg.sprite = UIFactory.RoundedSprite;
            nameInput = inputGo.AddComponent<InputField>();
            nameInput.targetGraphic = ibg;
            nameInput.textComponent = UIFactory.Text(inputGo.transform, "Text", "", 26, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            nameInput.textComponent.rectTransform.offsetMin = new Vector2(16, 6);
            nameInput.textComponent.rectTransform.offsetMax = new Vector2(-16, -6);
            nameInput.characterLimit = 16;
            UIFactory.Button(card, "SaveName", "SAVE", 24, UIColors.Accent, Color.white,
                new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(240, 60),
                () =>
                {
                    string n = nameInput.text != null ? nameInput.text.Trim() : "";
                    if (n.Length > 0)
                    {
                        ProfileService.Profile.playerName = n;
                        ProfileService.NotifyChanged();
                        Toast("Name saved: " + n);
                    }
                    namePanel.SetActive(false);
                });
        }

        private void BuildPolicyPanel(RectTransform root)
        {
            policyPanel = MakePanelSkeleton(root, "PolicyPanel", "PRIVACY POLICY", out var content);
            var t = UIFactory.Text(content, "PolicyText",
                "VOIDSTRIKE ROYALE - PRIVACY POLICY\n\n" +
                "This game is played fully offline by default. Your profile, currencies, cosmetics and match history are stored only on your device (app data) and are never sent anywhere unless you configure an online reward/matchmaking server in Settings.\n\n" +
                "No account is required. No personal data is collected. Analytics are disabled by default.\n\n" +
                "Purchases (when enabled) are processed by Google Play Billing; payment details never touch our servers - only signed purchase receipts are verified.\n\n" +
                "If online play is enabled in a future build, match events needed for anti-cheat and reward validation (placement, kills, damage) are sent to the game server. Voice chat, if added, is processed in memory and not stored.\n\n" +
                "Questions: support@voidstrike.example",
                19, UIColors.TextMain, TextAnchor.UpperLeft, FontStyle.Normal,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            t.rectTransform.offsetMin = new Vector2(16, 10);
            t.rectTransform.offsetMax = new Vector2(-16, -10);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        // ---------------------------------------------------------------- header refresh
        private void RefreshHeader()
        {
            var p = ProfileService.Profile;
            if (p == null) return;
            if (nameText != null) nameText.text = p.playerName;
            if (levelText != null) levelText.text = "LV. " + p.level + "  -  " + p.xp + "/" + p.XpToNext + " XP";
            if (xpFill != null) xpFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(p.XpProgress), 0.5f);
            if (coinsText != null) coinsText.text = "" + p.coins;
            if (diamondsText != null) diamondsText.text = "" + p.diamonds;
            if (dailyBtnGo != null) dailyBtnGo.SetActive(ProfileService.CanClaimDaily());
            // avatar letter follows outfit
            var root = transform;
            _ = root;
        }

        // ---------------------------------------------------------------- per-frame
        private void Update()
        {
            float dt = Time.deltaTime;
            // character idle / emote
            if (charModel != null)
            {
                charModel.Animate(dt, 0f, false, 0f, false, false, false, false, -1f);
            }
            // slow podium turntable
            if (charRoot != null && storePanel != null && !storePanel.activeSelf && !inventoryPanel.activeSelf && (profilePanel == null || !profilePanel.activeSelf))
            {
                // gentle turntable sway (drag controls the camera orbit)
                charRoot.transform.rotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.4f) * 16f, 0);
            }
            // camera orbit from drag
            lobbyYaw += lookDragAccum.x * dt * 30f;
            lobbyPitch += lookDragAccum.y * dt * 20f;
            lookDragAccum = Vector2.zero;
            lobbyYaw = Mathf.Clamp(lobbyYaw, -38f, 38f);
            lobbyPitch = Mathf.Clamp(lobbyPitch, -6f, 22f);
            if (cam != null)
            {
                float yawRad = lobbyYaw * Mathf.Deg2Rad;
                float dist = 8.2f;
                Vector3 target = new Vector3(0, 1.35f, 0);
                Vector3 pos = target + new Vector3(Mathf.Sin(yawRad) * dist * Mathf.Cos(lobbyPitch * Mathf.Deg2Rad),
                    1.4f + Mathf.Sin(lobbyPitch * Mathf.Deg2Rad) * dist, Mathf.Cos(yawRad) * dist * Mathf.Cos(lobbyPitch * Mathf.Deg2Rad));
                cam.transform.position = pos;
                cam.transform.LookAt(target);
            }
            // NEW WEAPONS rotation
            if (Time.time > weaponsCycleAt)
            {
                weaponsCycleAt = Time.time + 3.5f;
                var names = new[] { "LR-98 Bolt Sniper", "MG-7 Machine Gun", "Longbow DMR", "S9 Scatter Shotgun", "24K Gold skin", "Neon Viper skin" };
                int idx = Mathf.FloorToInt(Time.time / 3.5f) % names.Length;
                newWeaponsLine = names[idx];
                var lbl = GameObject.Find("NewWeaponsLine");
                if (lbl != null)
                {
                    var t = lbl.GetComponent<Text>();
                    if (t != null) t.text = newWeaponsLine;
                }
            }
        }

        public void AddLookDrag(Vector2 delta)
        {
            lookDragAccum += delta;
        }

        private class LobbyDrag : MonoBehaviour, IDragHandler, IPointerDownHandler
        {
            public LobbyScene Owner;
            public void OnDrag(PointerEventData e) { if (Owner != null) Owner.AddLookDrag(e.delta); }
            public void OnPointerDown(PointerEventData e) { }
        }
    }

    /// <summary>Helper kept tiny: vehicles in the lobby should never be culled by distance checks.</summary>
    public static class VehicleLobbyExt
    {
        public static void DrawDistanceCulledOff(this VehicleController v) { /* no-op: lobby vehicles always visible */ }
    }
}
