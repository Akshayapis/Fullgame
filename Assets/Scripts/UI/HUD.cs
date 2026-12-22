using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Voidstrike
{
    /// <summary>Graphics tiers + auto-detection for low-end Android phones.</summary>
    public static class QualityManager
    {
        public static int CurrentLevel { get; private set; } = -1;

        public static void Apply(int level)
        {
            int max = Mathf.Max(0, QualitySettings.names.Length - 1);
            level = Mathf.Clamp(level, 0, Mathf.Max(0, max));
            CurrentLevel = level;
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = 0;
            switch (level)
            {
                case 0: // Low (1-2 GB RAM devices)
                    Application.targetFrameRate = 30;
                    QualitySettings.shadowDistance = 60f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.particleRaycastBudget = 64;
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    break;
                case 1: // Medium
                    Application.targetFrameRate = 45;
                    QualitySettings.shadowDistance = 130f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.particleRaycastBudget = 128;
                    QualitySettings.lodBias = 1f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    break;
                case 2: // High
                    Application.targetFrameRate = 60;
                    QualitySettings.shadowDistance = 220f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.pixelLightCount = 3;
                    QualitySettings.particleRaycastBudget = 256;
                    QualitySettings.lodBias = 1.4f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    break;
                default: // Ultra
                    Application.targetFrameRate = 60;
                    QualitySettings.shadowDistance = 320f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.particleRaycastBudget = 512;
                    QualitySettings.lodBias = 1.8f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    break;
            }
            PlayerPrefs.SetInt("vs_quality", level);
            PlayerPrefs.Save();
        }

        public static int AutoDetect()
        {
            long memMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            int vram = SystemInfo.graphicsMemorySize;
            if (memMb <= 2048 || cores <= 4 || vram <= 512) return 0;
            if (memMb <= 3072 || cores <= 6) return 1;
            if (memMb <= 6144) return 2;
            return 3;
        }

        public static void ApplySavedOrAuto()
        {
            if (PlayerPrefs.HasKey("vs_quality")) Apply(PlayerPrefs.GetInt("vs_quality"));
            else Apply(AutoDetect());
        }
    }

    /// <summary>
    /// In-match HUD mirroring the reference layout: alive/kills top-left,
    /// zone timer + minimap top-right, level/coin progress, kill feed,
    /// crosshair + hitmarker + damage direction, scope overlay, health/armor
    /// bars, big ammo counter with weapon slots, grenade/medkit buttons,
    /// vehicle speed, drop-phase prompts, pause menu and results screen.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private MatchManager match;
        private PlayerController player;
        private TouchControls touch;
        private Minimap minimap;

        // widgets
        private Text aliveText, killsText, zoneTimerText, zoneTimerRed, levelText, coinsText, headingText,
            ammoText, weaponNameText, hpText, grenadeText, medkitText, bannerText, altitudeText, speedText,
            fpsText, compassText;
        private Image hpFill, armorFill, reloadFill, planeProgressFill, healFill;
        private GameObject crosshair, hitmarker, scopeOverlayGo, damageIndicator, healBarGo, pausePanel, resultsPanel,
            vehiclePanelHud, dropPanel;
        private Image vignette;
        private Text[] killfeedTexts = new Text[5];
        private float[] killfeedAges = new float[5];
        private readonly Queue<string> killfeedQueue = new Queue<string>();
        private float hitmarkerT = -99f;
        private float damageFlashT = -99f;
        private Vector3 damageFromPos;
        private float healTotalCapture;
        private bool wasHealing;
        private float bannerT = -99f;
        private string bannerMsg = "";

        private GameObject pauseGo;
        private GameObject resultsGo;
        private Text resultTitle, resultStats, resultRewards;
        private float fpsAcc, fpsShow;
        private int fpsFrames;

        public void Bind(MatchManager mm, PlayerController pc, TouchControls tc, Minimap mini)
        {
            match = mm;
            player = pc;
            touch = tc;
            minimap = mini;

            match.AliveKillsChanged += (alive, kills) =>
            {
                UIFactory.SetText(aliveText, "Enemies Alive : " + alive);
                UIFactory.SetText(killsText, "Kills : " + kills);
            };
            match.KillFeed += (killer, victim, weapon, head) =>
            {
                string line = (killer.Length > 0 ? killer : "ZONE") + "  >  " + victim +
                              (head ? "  [HEADSHOT]" : "") + (weapon.Length > 0 ? "  (" + weapon + ")" : "");
                EnqueueKillfeed(line);
            };
            match.PickupToast += msg => ShowBanner(msg, 1.4f, true);
            match.Banner += msg => ShowBanner(msg, 2.4f, false);
            match.MatchEnded += result => ShowResults(result);

            if (player != null && player.Self != null)
            {
                player.Self.Damaged += (victim, amount, head, fromPos) =>
                {
                    damageFlashT = Time.time;
                    damageFromPos = fromPos;
                };
            }
            if (player != null && player.Self != null && player.Self.Weapons != null)
            {
                player.Self.Weapons.HitConfirmed += (head, killed) => { hitmarkerT = Time.time; };
                player.Self.Weapons.DryFired += () => ShowBanner("NO AMMO - R TO RELOAD", 1.2f, true);
            }
            if (player != null && player.Self != null && player.Self.Weapons != null)
            {
                player.Self.Weapons.WeaponChanged += RefreshWeaponPanel;
            }
            RefreshWeaponPanel();
        }

        public void Build(RectTransform root)
        {
            // ---------- top-left: alive / kills
            var tl = UIFactory.Panel(root, "TopLeft", new Color(0.04f, 0.07f, 0.12f, 0.72f),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -36), new Vector2(470, 54));
            aliveText = UIFactory.Text(tl.transform, "Alive", "Enemies Alive : 50", 24, UIColors.TextMain,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(115, 0), new Vector2(230, 46));
            killsText = UIFactory.Text(tl.transform, "Kills", "Kills : 0", 24, UIColors.TextMain,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0.5f, 0.5f), new Vector2(1, 0.5f), new Vector2(105, 0), new Vector2(210, 46));
            fpsText = UIFactory.Text(root, "Fps", "", 16, new Color(1, 1, 1, 0.55f),
                TextAnchor.MiddleLeft, FontStyle.Normal, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -86), new Vector2(160, 26));

            // ---------- top-center: zone timer + heading
            var tc = UIFactory.Panel(root, "TopCenter", new Color(0.04f, 0.07f, 0.12f, 0.65f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(430, 54));
            zoneTimerText = UIFactory.Text(tc.transform, "Zone", "ZONE 0:00", 24, UIColors.TextMain,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.62f, 0.5f), new Vector2(80, 0), new Vector2(250, 46));
            headingText = UIFactory.Text(tc.transform, "Heading", "N", 24, UIColors.Accent2,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.62f, 0.5f), new Vector2(1, 0.5f), new Vector2(60, 0), new Vector2(120, 46));
            compassText = UIFactory.Text(tc.transform, "Compass", "", 16, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, -2), new Vector2(400, 0) * 0 + new Vector2(400, 18));

            // ---------- top-right: minimap (created by MatchScene) sits here; level/coins bar under
            var tr = UIFactory.Panel(root, "TopRightBar", new Color(0.04f, 0.07f, 0.12f, 0.72f),
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-250, -36), new Vector2(470, 54));
            var coinIcon = UIFactory.Image(tr.transform, "CoinIcon", UIColors.Gold, UIFactory.CircleSprite,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(26, 26));
            levelText = UIFactory.Text(tr.transform, "Level", "LEVEL 1", 22, UIColors.TextMain,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.55f, 0.5f), new Vector2(115, 0), new Vector2(230, 46));
            coinsText = UIFactory.Text(tr.transform, "Coins", "350", 22, UIColors.Gold,
                TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(0.55f, 0.5f), new Vector2(1, 0.5f), new Vector2(-60, 0), new Vector2(190, 46));

            // red zone countdown under minimap (like reference)
            zoneTimerRed = UIFactory.Text(root, "ZoneRed", "", 26, UIColors.Danger,
                TextAnchor.MiddleRight, FontStyle.Bold, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-110, -272), new Vector2(180, 34));

            // ---------- killfeed
            for (int i = 0; i < 5; i++)
            {
                killfeedTexts[i] = UIFactory.Text(root, "Killfeed" + i, "", 19, i == 0 ? UIColors.Accent2 : UIColors.TextMain,
                    TextAnchor.UpperCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(0, -96 - i * 30), new Vector2(620, 28));
                killfeedAges[i] = 99f;
            }

            // ---------- banner (centre)
            bannerText = UIFactory.Text(root, "Banner", "", 44, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f),
                Vector2.zero, new Vector2(1100, 80));
            bannerText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);

            // ---------- crosshair
            crosshair = new GameObject("Crosshair", typeof(RectTransform));
            crosshair.transform.SetParent(root, false);
            crosshair.GetComponent<RectTransform>().anchorMin = crosshair.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
            crosshair.GetComponent<RectTransform>().sizeDelta = new Vector2(90, 90);
            var chColor = new Color(1, 1, 1, 0.95f);
            var lineN = UIFactory.Image(crosshair.transform, "N", chColor, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 18), new Vector2(3, 14));
            var lineS = UIFactory.Image(crosshair.transform, "S", chColor, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -18), new Vector2(3, 14));
            var lineE = UIFactory.Image(crosshair.transform, "E", chColor, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(14, 3));
            var lineW = UIFactory.Image(crosshair.transform, "W", chColor, null, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18, 0), new Vector2(14, 3));
            UIFactory.Image(crosshair.transform, "Dot", chColor, UIFactory.CircleSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5, 5));
            _ = lineN; _ = lineS; _ = lineE; _ = lineW;

            // hitmarker X
            hitmarker = new GameObject("Hitmarker", typeof(RectTransform));
            hitmarker.transform.SetParent(root, false);
            var hmRect = hitmarker.GetComponent<RectTransform>();
            hmRect.anchorMin = hmRect.anchorMax = new Vector2(0.5f, 0.5f);
            hmRect.sizeDelta = new Vector2(60, 60);
            for (int i = 0; i < 4; i++)
            {
                float ang = 45f + i * 90f;
                var rad = ang * Mathf.Deg2Rad;
                var seg = UIFactory.Image(hitmarker.transform, "Seg" + i, new Color(1, 0.3f, 0.2f, 1f), null,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(Mathf.Cos(rad) * 16f, Mathf.Sin(rad) * 16f), new Vector2(16, 3));
                seg.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
            }
            hitmarker.SetActive(false);

            // damage direction indicator (red wedge on a ring around crosshair)
            damageIndicator = UIFactory.Image(root, "DamageDir", new Color(1, 0.15f, 0.1f, 0.95f), UIFactory.CircleSprite,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(26, 12)).gameObject;
            damageIndicator.SetActive(false);

            // ---------- scope overlay
            scopeOverlayGo = UIFactory.Image(root, "ScopeOverlay", Color.white, UIFactory.ScopeOverlaySprite,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            scopeOverlayGo.GetComponent<Image>().raycastTarget = false;
            scopeOverlayGo.GetComponent<Image>().preserveAspect = true;
            scopeOverlayGo.SetActive(false);

            // ---------- damage vignette (full screen, generated radial)
            vignette = UIFactory.Image(root, "Vignette", new Color(0.85f, 0.05f, 0.03f, 0f), VignetteTexture(),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            vignette.raycastTarget = false;

            // ---------- bottom-centre: health + armour
            var hpPanel = UIFactory.Panel(root, "HealthPanel", new Color(0.04f, 0.06f, 0.1f, 0.55f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-40, 58), new Vector2(520, 52));
            var armorBg = UIFactory.Image(hpPanel.transform, "ArmorBg", new Color(0.1f, 0.2f, 0.35f, 0.9f), null,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -8), new Vector2(-16, 8));
            armorFill = UIFactory.Image(armorBg.transform, "ArmorFill", new Color(0.3f, 0.65f, 1f, 1f), null,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(10, 8));
            armorFill.rectTransform.anchorMax = new Vector2(1, 0.5f);
            armorFill.rectTransform.pivot = new Vector2(0, 0.5f);
            var hpBg = UIFactory.Image(hpPanel.transform, "HpBg", new Color(0.16f, 0.16f, 0.18f, 0.95f), null,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 10), new Vector2(-16, 16));
            hpFill = UIFactory.Image(hpBg.transform, "HpFill", Color.white, null,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(10, 16));
            hpFill.rectTransform.anchorMax = new Vector2(1, 0.5f);
            hpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            hpText = UIFactory.Text(hpPanel.transform, "HpNum", "200", 20, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(90, 18));

            // ---------- bottom-right-ish: weapon panel (name/ammo/slots/grenade/heal)
            var wp = UIFactory.Panel(root, "WeaponPanel", new Color(0.04f, 0.07f, 0.12f, 0.62f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(430, 66), new Vector2(380, 128));
            weaponNameText = UIFactory.Text(wp.transform, "WepName", "KNIFE", 19, UIColors.TextMain,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -18), new Vector2(360, 26));
            ammoText = UIFactory.Text(wp.transform, "Ammo", "—", 42, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(220, 52));
            reloadFill = UIFactory.Image(wp.transform, "ReloadFill", UIColors.Accent2, null,
                new Vector2(0.1f, 0.42f), new Vector2(0.1f, 0.42f), new Vector2(0, 0), new Vector2(10, 7));
            reloadFill.rectTransform.anchorMax = new Vector2(0.9f, 0.42f);
            reloadFill.rectTransform.pivot = new Vector2(0, 0.5f);
            reloadFill.gameObject.SetActive(false);

            // slot buttons (built once; labels refreshed)
            BuildSlotButton(wp.transform, 0, new Vector2(0.06f, 0.05f));
            BuildSlotButton(wp.transform, 1, new Vector2(0.38f, 0.05f));
            BuildSlotButton(wp.transform, -1, new Vector2(0.7f, 0.05f));

            grenadeText = UIFactory.Text(wp.transform, "GrenadeBtn", "FRAG x0", 17, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.86f, 0.66f), new Vector2(0.86f, 0.66f), Vector2.zero, new Vector2(104, 36));
            medkitText = UIFactory.Text(wp.transform, "MedkitBtn", "HEAL x0", 17, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.14f, 0.66f), new Vector2(0.14f, 0.66f), Vector2.zero, new Vector2(104, 36));

            // ---------- heal cast bar (centre-bottom above health)
            healBarGo = UIFactory.Panel(root, "HealBar", new Color(0.05f, 0.2f, 0.08f, 0.75f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-40, 140), new Vector2(300, 34));
            UIFactory.Text(healBarGo.transform, "HealLabel", "HEALING...", 17, Color.white,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(0.4f, 0.5f), new Vector2(52, 0), new Vector2(104, 30));
            healFill = UIFactory.Image(healBarGo.transform, "HealFill", UIColors.Good, null,
                new Vector2(0.42f, 0.5f), new Vector2(0.42f, 0.5f), new Vector2(60, 0), new Vector2(10, 14));
            healFill.rectTransform.anchorMax = new Vector2(0.97f, 0.5f);
            healFill.rectTransform.pivot = new Vector2(0, 0.5f);
            healBarGo.SetActive(false);

            // ---------- zone outside warning (blinks while outside)
            zw.gameObject.SetActive(false);
            zoneWarnTextRef = zw;
            zoneWarnTextObj = zw.gameObject;

            // ---------- drop-phase panel (plane progress / altitude)
            dropPanel = UIFactory.Panel(root, "DropPanel", new Color(0.04f, 0.07f, 0.12f, 0.6f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-40, 170), new Vector2(440, 64));
            altitudeText = UIFactory.Text(dropPanel.transform, "Alt", "", 24, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(420, 40));
            planeProgressFill = UIFactory.Image(dropPanel.transform, "PlaneProg", UIColors.Accent2, null,
                new Vector2(0.05f, 0.08f), new Vector2(0.05f, 0.08f), Vector2.zero, new Vector2(10, 8));
            planeProgressFill.rectTransform.anchorMax = new Vector2(0.95f, 0.08f);
            planeProgressFill.rectTransform.pivot = new Vector2(0, 0.5f);
            dropPanel.SetActive(false);

            // ---------- vehicle speed panel
            vehiclePanelHud = UIFactory.Panel(root, "VehicleHud", new Color(0.04f, 0.07f, 0.12f, 0.62f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-40, 170), new Vector2(300, 64));
            speedText = UIFactory.Text(vehiclePanelHud.transform, "Speed", "0 km/h", 30, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(280, 44));
            vehiclePanelHud.SetActive(false);

            BuildPausePanel(root);
            BuildResultsPanel(root);

            // phase banner for pickup toasts uses same banner text - nothing extra
            RefreshWeaponPanel();
        }

        private Text zoneWarnTextRef;
        private GameObject zoneWarnTextObj;
        private readonly List<Button> slotButtons = new List<Button>();
        private readonly List<Text> slotLabels = new List<Text>();

        private void BuildSlotButton(Transform parent, int slotIndex, Vector2 anchor)
        {
            var abs = anchor;
            var btn = UIFactory.Button(parent, "Slot" + slotIndex, "—", 14, new Color(0.08f, 0.11f, 0.17f, 0.9f), Color.white,
                abs, abs, new Vector2(48, 22), new Vector2(96, 44), () =>
                {
                    if (player != null && player.Self != null && player.Self.Weapons != null)
                        player.Self.Weapons.SwitchTo(slotIndex);
                });
            slotButtons.Add(btn);
            slotLabels.Add(btn.GetComponentInChildren<Text>());
        }

        private Sprite VignetteTexture()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x - s / 2f) / (s / 2f);
                float dy = (y - s / 2f) / (s / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((d - 0.55f) * 1.6f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private void BuildPausePanel(RectTransform root)
        {
            pauseGo = new GameObject("PausePanel", typeof(RectTransform));
            pauseGo.transform.SetParent(root, false);
            var rt = pauseGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = pauseGo.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.78f);
            var cx = new GameObject("PauseCard", typeof(RectTransform));
            cx.transform.SetParent(pauseGo.transform, false);
            var crt = cx.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(520, 560);
            var cardImg = cx.AddComponent<Image>();
            cardImg.sprite = UIFactory.RoundedSprite;
            cardImg.color = UIColors.PanelMid;
            UIFactory.Text(cx.transform, "Title", "PAUSED", 40, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -44), new Vector2(400, 54));
            UIFactory.Button(cx.transform, "Resume", "RESUME", 26, UIColors.Accent, Color.white,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(360, 64),
                () => SetPaused(false));
            UIFactory.Text(cx.transform, "SensLabel", "LOOK SENSITIVITY", 19, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -222), new Vector2(400, 30));
            var sliderGo = new GameObject("SensSlider", typeof(RectTransform));
            sliderGo.transform.SetParent(cx.transform, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1);
            srt.anchoredPosition = new Vector2(0, -262);
            srt.sizeDelta = new Vector2(360, 28);
            var sbg = sliderGo.AddComponent<Image>();
            sbg.color = new Color(0.1f, 0.13f, 0.2f, 1f);
            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0.4f; slider.maxValue = 2.2f;
            slider.value = PlayerPrefs.GetFloat("vs_sens", 1f);
            var fillGo = new GameObject("Fill", typeof(RectTransform));
            fillGo.transform.SetParent(sliderGo.transform, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0, 0.5f); frt.anchorMax = new Vector2(0, 0.5f);
            frt.sizeDelta = new Vector2(10, 14);
            var fimg = fillGo.AddComponent<Image>();
            fimg.color = UIColors.Accent;
            slider.fillRect = frt;
            var handleGo = new GameObject("Handle", typeof(RectTransform));
            handleGo.transform.SetParent(sliderGo.transform, false);
            var hrt = handleGo.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(30, 30);
            var himg = handleGo.AddComponent<Image>();
            himg.sprite = UIFactory.CircleSprite; himg.color = Color.white;
            slider.handleRect = hrt;
            slider.onValueChanged.AddListener(v =>
            {
                PlayerPrefs.SetFloat("vs_sens", v);
                PlayerPrefs.Save();
                if (player != null && player.Quality != null) player.Quality.Sensitivity = v;
            });
            UIFactory.Text(cx.transform, "QLabel", "GRAPHICS QUALITY", 19, UIColors.TextDim,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -318), new Vector2(400, 30));
            string[] qnames = { "LOW", "MED", "HIGH", "ULTRA" };
            for (int i = 0; i < 4; i++)
            {
                int lvl = i;
                UIFactory.Button(cx.transform, "Q" + i, qnames[i], 19, i == QualityManager.CurrentLevel ? UIColors.Accent : UIColors.PanelLight, Color.white,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-168 + i * 112, -362), new Vector2(100, 50),
                    () => QualityManager.Apply(lvl));
            }
            UIFactory.Button(cx.transform, "QuitLobby", "QUIT TO LOBBY", 24, UIColors.Danger, Color.white,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -462), new Vector2(360, 62),
                () =>
                {
                    if (match != null) match.AbandonMatch();
                    if (match != null) match.SetPaused(false);
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby");
                });
            pauseGo.SetActive(false);
        }

        private void BuildResultsPanel(RectTransform root)
        {
            resultsGo = new GameObject("ResultsPanel", typeof(RectTransform));
            resultsGo.transform.SetParent(root, false);
            var rt = resultsGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = resultsGo.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);
            var cx = new GameObject("ResultsCard", typeof(RectTransform));
            cx.transform.SetParent(resultsGo.transform, false);
            var crt = cx.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(680, 620);
            var cardImg = cx.AddComponent<Image>();
            cardImg.sprite = UIFactory.RoundedSprite;
            cardImg.color = UIColors.PanelMid;
            resultTitle = UIFactory.Text(cx.transform, "ResultTitle", "BOOYAH!", 56, UIColors.Accent2,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(600, 70));
            resultStats = UIFactory.Text(cx.transform, "ResultStats", "", 25, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(600, 170));
            resultRewards = UIFactory.Text(cx.transform, "ResultRewards", "", 23, UIColors.Gold,
                TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(600, 160));
            UIFactory.Button(cx.transform, "Again", "PLAY AGAIN", 26, UIColors.Accent, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 52), new Vector2(300, 68),
                () => UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name));
            UIFactory.Button(cx.transform, "ToLobby", "LOBBY", 26, UIColors.PanelLight, Color.white,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(170, 52), new Vector2(300, 68),
                () => UnityEngine.SceneManagement.SceneManager.LoadScene("Lobby"));
            resultsGo.SetActive(false);
        }

        public void SetPaused(bool paused)
        {
            if (pauseGo != null) pauseGo.SetActive(paused);
            if (match != null) match.SetPaused(paused);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UiClick, 0.6f);
        }

        public bool IsPausedVisible => pauseGo != null && pauseGo.activeSelf;

        public void ShowBannerPublic(string msg, float seconds) { ShowBanner(msg, seconds, false); }

        private void ShowResults(MatchResultData r)
        {
            if (resultsGo == null) return;
            resultsGo.SetActive(true);
            if (player != null) player.ControlsLocked = true;
            bool won = r.won;
            resultTitle.text = won ? "BOOYAH!" : "#" + r.placement + "  PLACED";
            resultTitle.color = won ? UIColors.Accent2 : Color.white;
            resultStats.text =
                "Kills: " + r.kills + "      Damage: " + r.damage + "\n" +
                "Placement: #" + r.placement + " / " + r.totalPlayers + "\n" +
                "Map: " + MapThemes.Name((MapId)r.map) + (won ? "\nWINNER WINNER!" : "");
            string rewards = "REWARDS\n+" + r.coinsEarned + " Coins    +" + r.xpEarned + " XP";
            rewards += "\nLevel " + ProfileService.Profile.level + "  (" + ProfileService.Profile.xp + " XP to next)";
            if (match != null && match.NewAchievements != null)
            {
                foreach (var a in match.NewAchievements)
                    rewards += "\nACHIEVEMENT: " + a.title + " (+" + a.rewardCoins + " coins)";
            }
            resultRewards.text = rewards;
            if (won && AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Booyah, 1f);
        }

        // ------------------------------------------------------------------ dynamic bits
        private void EnqueueKillfeed(string line)
        {
            killfeedQueue.Enqueue(line);
            // shift older entries down
            for (int i = killfeedTexts.Length - 1; i > 0; i--)
            {
                killfeedTexts[i].text = killfeedTexts[i - 1].text;
                killfeedAges[i] = killfeedAges[i - 1];
                var c = killfeedTexts[i].color; c.a = killfeedTexts[i - 1].color.a; killfeedTexts[i].color = c;
            }
            killfeedTexts[0].text = line;
            killfeedAges[0] = 0f;
            killfeedTexts[0].color = new Color(UIColors.Accent2.r, UIColors.Accent2.g, UIColors.Accent2.b, 1f);
        }

        private void ShowBanner(string msg, float seconds, bool small)
        {
            bannerMsg = msg;
            bannerT = Time.time + seconds;
            if (bannerText != null)
            {
                bannerText.text = msg;
                bannerText.fontSize = small ? 30 : 46;
                bannerText.color = small ? UIColors.Gold : Color.white;
                bannerText.gameObject.SetActive(true);
            }
        }

        private void RefreshWeaponPanel()
        {
            if (player == null || player.Self == null || player.Self.Weapons == null) return;
            var w = player.Self.Weapons.Current;
            var inv = player.Self.Inv;
            if (w == null) return;
            UIFactory.SetText(weaponNameText, w.Def.name.ToUpper());
            UIFactory.SetText(ammoText, w.Def.IsMelee ? "MELEE" : w.AmmoInMag + " / " + w.Reserve);
            UIFactory.SetText(grenadeText, "FRAG x" + inv.Grenades);
            UIFactory.SetText(medkitText, "HEAL x" + (inv.Medkits + inv.Bandages));
            // slots
            for (int i = 0; i < slotLabels.Count; i++)
            {
                int slot = i == 0 ? 0 : i == 1 ? 1 : -1;
                string label = "—";
                bool active = inv.CurrentIndex == slot;
                if (slot >= 0 && slot < inv.Weapons.Count) label = inv.Weapons[slot].Def.name;
                else if (slot < 0) label = "Knife";
                slotLabels[i].text = (active ? ">> " : "") + ShortName(label);
                var img = slotButtons[i].targetGraphic as Image;
                if (img != null) img.color = active ? new Color(0.85f, 0.45f, 0.1f, 0.95f) : new Color(0.08f, 0.11f, 0.17f, 0.9f);
            }
        }

        private static string ShortName(string s)
        {
            if (s.Length <= 12) return s;
            return s.Substring(0, 11) + ".";
        }

        private static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int m = Mathf.FloorToInt(seconds / 60f);
            int s = Mathf.FloorToInt(seconds % 60f);
            return m.ToString("00") + ":" + s.ToString("00");
        }

        private static string HeadingName(float yawDeg)
        {
            float y = ((yawDeg % 360f) + 360f) % 360f;
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return names[Mathf.RoundToInt(y / 45f) % 8];
        }

        public void Refresh(float dt)
        {
            if (player == null || player.Self == null) return;
            var cb = player.Self;

            // fps (updates 2x/sec)
            fpsAcc += dt; fpsFrames++;
            if (fpsAcc >= 0.5f)
            {
                fpsShow = fpsFrames / fpsAcc;
                fpsAcc = 0f; fpsFrames = 0;
                UIFactory.SetText(fpsText, Mathf.RoundToInt(fpsShow) + " FPS");
            }

            // pause toggle from touch
            if (touch != null && touch.PausePressedEdge)
            {
                SetPaused(!IsPausedVisible);
            }

            // profile chips
            var prof = ProfileService.Profile;
            if (prof != null)
            {
                UIFactory.SetText(levelText, "LEVEL " + prof.level + "  " + prof.xp + "/" + prof.XpToNext);
                UIFactory.SetText(coinsText, "" + prof.coins);
            }

            // zone timers
            if (match != null && match.Zone != null && match.ZoneActive)
            {
                var z = match.Zone;
                if (z.Shrinking)
                {
                    UIFactory.SetText(zoneTimerText, "SHRINKING " + FormatTime(z.PhaseTimer));
                    UIFactory.SetText(zoneTimerRed, FormatTime(z.PhaseTimer));
                }
                else if (z.Phase < 6)
                {
                    UIFactory.SetText(zoneTimerText, "ZONE " + FormatTime(z.PhaseTimer));
                    UIFactory.SetText(zoneTimerRed, FormatTime(z.PhaseTimer));
                }
                else
                {
                    UIFactory.SetText(zoneTimerText, "FINAL ZONE");
                    UIFactory.SetText(zoneTimerRed, "");
                }
                zoneTimerRed.color = z.Shrinking ? UIColors.Danger : UIColors.Accent2;
            }
            else
            {
                UIFactory.SetText(zoneTimerText, match != null && match.Mode == GameMode.Practice ? "PRACTICE" : "LAND TO PLAY");
                UIFactory.SetText(zoneTimerRed, "");
            }

            // outside-zone warning (blinking)
            // zoneWarnTextRef assigned in Build
            bool outside = match != null && match.ZoneActive && cb.Landed && match.Zone.IsOutside(cb.transform.position, 0f);
            if (zoneWarnTextRef != null)
            {
                bool show = outside && Mathf.Sin(Time.time * 7f) > -0.2f;
                if (zoneWarnTextRef.gameObject.activeSelf != show) zoneWarnTextRef.gameObject.SetActive(show);
            }

            // heading / compass
            float yaw = 0f;
            if (player.Cam != null) yaw = player.Cam.Yaw;
            else yaw = cb.transform.eulerAngles.y;
            UIFactory.SetText(headingText, HeadingName(yaw));
            UIFactory.SetText(compassText,
                HeadingName(yaw - 90f) + "  .  " + HeadingName(yaw - 45f) + "  .  " + HeadingName(yaw) + "  .  " + HeadingName(yaw + 45f) + "  .  " + HeadingName(yaw + 90f));

            // health / armour
            float hp01 = cb.Hp01;
            if (hpFill != null)
            {
                hpFill.rectTransform.anchorMax = new Vector2(hp01, 0.5f);
                hpFill.color = hp01 > 0.5f ? Color.white : hp01 > 0.25f ? new Color(1f, 0.7f, 0.2f) : UIColors.Danger;
            }
            if (armorFill != null)
            {
                armorFill.rectTransform.anchorMax = new Vector2(cb.Armor01, 0.5f);
                armorFill.gameObject.SetActive(cb.Inv != null && cb.Inv.ArmorLevel > 0);
            }
            UIFactory.SetText(hpText, "" + Mathf.CeilToInt(cb.Hp));

            // reload bar
            var wc = cb.Weapons;
            if (wc != null && reloadFill != null)
            {
                bool reloading = wc.IsReloading;
                reloadFill.gameObject.SetActive(reloading);
                if (reloading) reloadFill.rectTransform.anchorMax = new Vector2(0.1f + 0.8f * wc.ReloadProgress01, 0.42f);
            }
            if (wc != null)
            {
                var w = wc.Current;
                if (w != null && !w.Def.IsMelee)
                    UIFactory.SetText(ammoText, w.AmmoInMag + " / " + w.Reserve);
                UIFactory.SetText(grenadeText, "FRAG x" + cb.Inv.Grenades);
                UIFactory.SetText(medkitText, "HEAL x" + (cb.Inv.Medkits + cb.Inv.Bandages));
            }

            // heal cast bar
            if (cb.IsHealing)
            {
                if (!wasHealing) healTotalCapture = Mathf.Max(0.1f, cb.HealTimer);
                wasHealing = true;
                healBarGo.SetActive(true);
                if (healFill != null)
                {
                    float hp01 = 1f - Mathf.Clamp01(cb.HealTimer / healTotalCapture);
                    healFill.rectTransform.anchorMax = new Vector2(0.42f + 0.55f * hp01, 0.5f);
                }
            }
            else
            {
                wasHealing = false;
                healBarGo.SetActive(false);
            }

            // crosshair spread + scope + aim visuals
            var cur = wc != null ? wc.Current : null;
            float spreadPx = 16f;
            if (cur != null && !cur.Def.IsMelee)
            {
                float sp = player.Aiming ? cur.Def.spreadADS : cur.Def.spreadHip;
                spreadPx = 10f + sp * 320f * cur.SpreadMultiplier + player.SpeedNorm * 7f;
            }
            if (crosshair != null)
            {
                crosshair.SetActive(cb.Alive && player.Phase == DropPhase.Landed && cb.InVehicle == null && cur != null && !cur.Def.IsMelee);
                crosshair.transform.localScale = Vector3.one * Mathf.Clamp(spreadPx / 18f, 0.6f, 2.2f);
            }
            bool scoped = player.Aiming && cur != null && cur.EffectiveZoom >= 2.8f;
            if (scopeOverlayGo != null && scopeOverlayGo.activeSelf != scoped) scopeOverlayGo.SetActive(scoped);
            if (touch != null) touch.SetAimVisual(player.Aiming);
            _ = spreadPx;

            // hitmarker
            if (hitmarker != null)
            {
                float age = Time.time - hitmarkerT;
                bool show = age < 0.22f;
                if (hitmarker.activeSelf != show) hitmarker.SetActive(show);
                if (show)
                {
                    float s = 1f - age / 0.22f;
                    hitmarker.transform.localScale = Vector3.one * (0.8f + (1f - s) * 0.5f);
                }
            }

            // damage vignette + direction
            if (vignette != null)
            {
                float age = Time.time - damageFlashT;
                float flash = age < 1.2f ? Mathf.Clamp01(1f - age / 1.2f) * 0.55f : 0f;
                float lowHp = cb.Hp01 < 0.3f && cb.Alive ? 0.28f + Mathf.Sin(Time.time * 5f) * 0.08f : 0f;
                var c = vignette.color;
                c.a = Mathf.Max(flash, lowHp);
                vignette.color = c;
            }
            if (damageIndicator != null)
            {
                float age = Time.time - damageFlashT;
                bool show = age < 1.1f && cb.Alive;
                damageIndicator.SetActive(show);
                if (show && player.Cam != null)
                {
                    Vector3 toSrc = damageFromPos - cb.transform.position;
                    float worldYaw = Mathf.Atan2(toSrc.x, toSrc.z) * Mathf.Rad2Deg;
                    float rel = Mathf.DeltaAngle(player.Cam.Yaw, worldYaw);
                    var rad = (-rel + 90f) * Mathf.Deg2Rad;
                    // position on ring around centre; wedge points outward
                    damageIndicator.transform.localPosition = new Vector3(Mathf.Cos(rad) * 130f, -Mathf.Sin(rad) * 130f + 0f, 0);
                    damageIndicator.transform.localRotation = Quaternion.Euler(0, 0, -rel + 90f);
                    var img = damageIndicator.GetComponent<Image>();
                    if (img != null) { var cc2 = img.color; cc2.a = Mathf.Clamp01(1f - age / 1.1f); img.color = cc2; }
                }
            }

            // killfeed ageing
            for (int i = 0; i < killfeedTexts.Length; i++)
            {
                killfeedAges[i] += dt;
                if (killfeedAges[i] > 5f && killfeedTexts[i].text.Length > 0) killfeedTexts[i].text = "";
                var c = killfeedTexts[i].color;
                float targetA = killfeedAges[i] < 3.5f ? 1f : Mathf.Clamp01(1f - (killfeedAges[i] - 3.5f) / 1.5f);
                if (!Mathf.Approximately(c.a, targetA)) { c.a = targetA; killfeedTexts[i].color = c; }
            }
            while (killfeedQueue.Count > 0) killfeedQueue.Dequeue();

            // banner
            if (bannerText != null && bannerText.gameObject.activeSelf && Time.time > bannerT)
                bannerText.gameObject.SetActive(false);

            // drop-phase panel
            if (dropPanel != null)
            {
                bool dropping = player.Phase != DropPhase.Landed;
                dropPanel.SetActive(dropping);
                if (dropping)
                {
                    if (player.Phase == DropPhase.RidingPlane)
                    {
                        UIFactory.SetText(altitudeText, "INBOUND - TAP JUMP!");
                        if (planeProgressFill != null && match != null && match.Plane != null)
                            planeProgressFill.rectTransform.anchorMax = new Vector2(0.05f + 0.9f * match.Plane.Progress01, 0.08f);
                    }
                    else
                    {
                        float alt = cb.transform.position.y - player.GroundY(cb.transform.position);
                        UIFactory.SetText(altitudeText, "ALT " + Mathf.Max(0, Mathf.RoundToInt(alt)) + "m" +
                            (player.Phase == DropPhase.Freefall ? "  -  OPEN PARACHUTE!" : ""));
                    }
                }
            }

            // vehicle HUD
            if (vehiclePanelHud != null)
            {
                bool driving = cb.InVehicle != null;
                vehiclePanelHud.SetActive(driving);
                if (driving)
                    UIFactory.SetText(speedText, Mathf.RoundToInt(Mathf.Abs(cb.InVehicle.Speed) * 3.6f) + " km/h   HP " + Mathf.CeilToInt(cb.InVehicle.Hp));
            }

            // minimap
            if (minimap != null && match != null)
            {
                minimap.UpdateMinimap(cb, match.Zone, match.RecentShots, match.Vehicles, yaw);
            }
        }
    }
}
