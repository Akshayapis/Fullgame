using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Audio;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.UI
{
    /// <summary>Settings: graphics quality, sensitivity, audio volumes, FPS counter and profile reset.</summary>
    public class SettingsUI
    {
        public GameObject Panel { get; private set; }
        private MainMenuUI _menu;
        private Text _qualityLabel, _sensLabel, _volLabel, _musicLabel, _fpsLabel, _autoLabel;

        public static SettingsUI Ensure(Transform parent)
        {
            GameObject go = UIRoot.CenteredPanel(parent, "SettingsPanel", new Vector2(1080, 760));
            SettingsUI ui = new SettingsUI();
            ui.Panel = go;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            Transform t = Panel.transform;
            UIRoot.Label(t, "Title", "SETTINGS", new Vector2(0, 325), new Vector2(500, 56), 36, UIRoot.Gold, FontStyle: FontStyle.Bold);
            UIRoot.Button(t, "Close", "X", new Vector2(490, 325), new Vector2(58, 58),
                          () => { Panel.SetActive(false); FindMenu().CloseModals(); }, UIRoot.Danger, 28);

            UIRoot.Button(t, "Quality", "GRAPHICS: LOW", new Vector2(-220, 220), new Vector2(280, 62),
                          () => CycleQuality(), UIRoot.PanelColor, 20);
            _qualityLabel = UIRoot.Label(t, "QualityVal", "MEDIUM", new Vector2(180, 220), new Vector2(260, 50), 22, UIRoot.Accent);

            UIRoot.Button(t, "AutoQ", "AUTO QUALITY", new Vector2(-220, 140), new Vector2(280, 56),
                          () => ToggleAutoQuality(), UIRoot.PanelColor, 19);
            _autoLabel = UIRoot.Label(t, "AutoVal", "ON", new Vector2(180, 140), new Vector2(200, 50), 22, UIRoot.Accent);

            UIRoot.Button(t, "FPS", "SHOW FPS", new Vector2(-220, 65), new Vector2(280, 56),
                          () => ToggleFps(), UIRoot.PanelColor, 19);
            _fpsLabel = UIRoot.Label(t, "FpsVal", "OFF", new Vector2(180, 65), new Vector2(200, 50), 22, UIRoot.Accent);

            UIRoot.Label(t, "SensH", "LOOK SENSITIVITY", new Vector2(-120, -20), new Vector2(380, 34), 19, UIRoot.TextColor, TextAnchor.MiddleLeft);
            _sensLabel = UIRoot.Label(t, "SensV", "1.0", new Vector2(360, -20), new Vector2(100, 34), 20, UIRoot.Gold);
            UIRoot.Slider(t, "SensSlider", new Vector2(0, -62), new Vector2(780, 30), 1f, v =>
            {
                ProfileManager p = ServiceLocator.Get<ProfileManager>();
                if (p != null) { p.Data.sensitivity = Mathf.Clamp(v, 0.3f, 2.5f); p.Save(); }
                if (_sensLabel != null) _sensLabel.text = v.ToString("F1");
            });

            UIRoot.Label(t, "VolH", "MASTER VOLUME", new Vector2(-120, -135), new Vector2(380, 34), 19, UIRoot.TextColor, TextAnchor.MiddleLeft);
            _volLabel = UIRoot.Label(t, "VolV", "100%", new Vector2(360, -135), new Vector2(120, 34), 20, UIRoot.Gold);
            UIRoot.Slider(t, "VolSlider", new Vector2(0, -177), new Vector2(780, 30), 1f, v =>
            {
                ProfileManager p = ServiceLocator.Get<ProfileManager>();
                AudioManager a = ServiceLocator.Get<AudioManager>();
                if (p != null) { p.Data.masterVolume = v; p.Save(); if (a != null) a.ApplyProfileVolumes(v, p.Data.musicVolume); }
                if (_volLabel != null) _volLabel.text = Mathf.RoundToInt(v * 100) + "%";
            });

            UIRoot.Label(t, "MusicH", "MUSIC VOLUME", new Vector2(-120, -250), new Vector2(380, 34), 19, UIRoot.TextColor, TextAnchor.MiddleLeft);
            _musicLabel = UIRoot.Label(t, "MusicV", "60%", new Vector2(360, -250), new Vector2(120, 34), 20, UIRoot.Gold);
            UIRoot.Slider(t, "MusicSlider", new Vector2(0, -292), new Vector2(780, 30), 0.6f, v =>
            {
                ProfileManager p = ServiceLocator.Get<ProfileManager>();
                AudioManager a = ServiceLocator.Get<AudioManager>();
                if (p != null) { p.Data.musicVolume = v; p.Save(); if (a != null) a.ApplyProfileVolumes(p.Data.masterVolume, v); }
                if (_musicLabel != null) _musicLabel.text = Mathf.RoundToInt(v * 100) + "%";
            });

            UIRoot.Label(t, "Controls", "CONTROLS: LEFT STICK / WASD MOVE  •  RIGHT DRAG LOOK  •  FIRE / AIM / RELOAD\nE PICKUP  •  G GRENADE  •  DRIVE ENTER VEHICLE  •  1/2/3 WEAPONS  •  BAG INVENTORY",
                         new Vector2(0, -345), new Vector2(1000, 60), 14, new Color(0.70f, 0.78f, 0.88f));

            UIRoot.Button(t, "Reset", "RESET LOCAL PROFILE", new Vector2(0, -410), new Vector2(340, 48),
                          () => { ProfileManager p = ServiceLocator.Get<ProfileManager>(); if (p != null) { p.ResetProfile(); Refresh(); FindMenu().ShowToast("PROFILE RESET"); } },
                          new Color(0.55f, 0.16f, 0.14f), 17);
        }

        private MainMenuUI FindMenu()
        {
            if (_menu == null) _menu = Object.FindObjectOfType<MainMenuUI>();
            return _menu;
        }

        private void CycleQuality()
        {
            ProfileManager p = ServiceLocator.Get<ProfileManager>();
            PerformanceMonitor perf = ServiceLocator.Get<PerformanceMonitor>();
            if (p == null || perf == null) return;
            QualityTier next = (QualityTier)(((int)p.Data.graphicsQuality + 1) % 3);
            p.Data.graphicsQuality = (int)next;
            p.Save();
            perf.Configure(next, p.Data.autoQuality);
            Refresh();
        }

        private void ToggleAutoQuality()
        {
            ProfileManager p = ServiceLocator.Get<ProfileManager>();
            PerformanceMonitor perf = ServiceLocator.Get<PerformanceMonitor>();
            if (p == null || perf == null) return;
            p.Data.autoQuality = !p.Data.autoQuality;
            p.Save();
            perf.Configure((QualityTier)p.Data.graphicsQuality, p.Data.autoQuality);
            Refresh();
        }

        private void ToggleFps()
        {
            ProfileManager p = ServiceLocator.Get<ProfileManager>();
            PerformanceMonitor perf = ServiceLocator.Get<PerformanceMonitor>();
            if (p == null || perf == null) return;
            p.Data.showFps = !p.Data.showFps;
            p.Save();
            perf.ShowFps = p.Data.showFps;
            Refresh();
        }

        public void Refresh()
        {
            if (Panel == null || !Panel.activeSelf) return;
            ProfileManager p = ServiceLocator.Get<ProfileManager>();
            PerformanceMonitor perf = ServiceLocator.Get<PerformanceMonitor>();
            if (p == null) return;
            _qualityLabel.text = ((QualityTier)p.Data.graphicsQuality).ToString().ToUpperInvariant();
            _autoLabel.text = p.Data.autoQuality ? "ON" : "OFF";
            _fpsLabel.text = p.Data.showFps ? "ON" : "OFF";
            _sensLabel.text = p.Data.sensitivity.ToString("F1");
            _volLabel.text = Mathf.RoundToInt(p.Data.masterVolume * 100) + "%";
            _musicLabel.text = Mathf.RoundToInt(p.Data.musicVolume * 100) + "%";
            if (perf != null) perf.ShowFps = p.Data.showFps;
        }
    }
}
