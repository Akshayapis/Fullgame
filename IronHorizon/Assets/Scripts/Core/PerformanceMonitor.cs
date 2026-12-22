using UnityEngine;

namespace IronHorizon.Core
{
    /// <summary>Adaptive quality controller targeting stable framerate on low-end Android devices.</summary>
    public class PerformanceMonitor : MonoSingleton<PerformanceMonitor>
    {
        private float _avgFps = 60f;
        private float _checkTimer;
        private int _downshifts;
        private bool _autoQuality = true;
        public bool ShowFps { get; set; }
        public float AverageFps { get { return _avgFps; } }
        public QualityTier CurrentTier { get; private set; }

        protected override bool PersistAcrossScenes { get { return true; } }

        protected override void Awake()
        {
            base.Awake();
            DetermineInitialTier();
        }

        public void Configure(QualityTier tier, bool auto)
        {
            _autoQuality = auto;
            ApplyTier(tier);
        }

        private void DetermineInitialTier()
        {
            int cores = SystemInfo.processorCount;
            int memory = SystemInfo.systemMemorySize;
            QualityTier tier;
            if (cores <= 4 || memory <= 2048) tier = QualityTier.Low;
            else if (cores <= 6 || memory <= 4096) tier = QualityTier.Medium;
            else tier = QualityTier.High;
            ApplyTier(tier);
        }

        public void ApplyTier(QualityTier tier)
        {
            CurrentTier = tier;
            int level = (int)tier;
            QualitySettings.SetQualityLevel(Mathf.Clamp(level, 0, QualitySettings.names.Length - 1), true);
            Application.targetFrameRate = tier == QualityTier.Low ? 30 : 60;
            ConfigureShadows(tier);
        }

        private static void ConfigureShadows(QualityTier tier)
        {
            QualitySettings.pixelLightCount = tier == QualityTier.Low ? 0 : (tier == QualityTier.Medium ? 1 : 2);
            QualitySettings.shadows = tier == QualityTier.Low ? ShadowQuality.Disabled : ShadowQuality.All;
            QualitySettings.shadowDistance = tier == QualityTier.Low ? 0f : (tier == QualityTier.Medium ? 55f : 95f);
        }

        private void Update()
        {
            float fps = 1f / Mathf.Max(0.0001f, Time.deltaTime);
            _avgFps = Mathf.Lerp(_avgFps, fps, Time.deltaTime * 0.5f);
            _checkTimer += Time.deltaTime;
            if (_checkTimer > 6f && _autoQuality)
            {
                _checkTimer = 0f;
                if (_avgFps < 24f && _downshifts < 2 && CurrentTier > QualityTier.Low)
                {
                    _downshifts++;
                    ApplyTier(CurrentTier - 1);
                    Debug.Log("[Performance] Downshifted quality to " + CurrentTier + " (" + _avgFps.ToString("F1") + " fps)");
                }
            }
        }

        private void OnGUI()
        {
            if (!ShowFps) return;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Box(new Rect(8, 8, 130, 24), GUIContent.none);
            GUI.color = Color.green;
            GUI.Label(new Rect(14, 10, 120, 20), "FPS " + _avgFps.ToString("F0") + " | " + CurrentTier);
        }
    }
}
