using UnityEngine;
using IronHorizon.Audio;
using IronHorizon.Network;
using IronHorizon.Progression;
using IronHorizon.UI;

namespace IronHorizon.Core
{
    /// <summary>Entry point placed in Boot.unity. Initializes persistent services and shows the splash screen.</summary>
    public class GameBootstrap : MonoSingleton<GameBootstrap>
    {
        [SerializeField] private float splashDuration = 1.8f;
        private bool _started;

        protected override bool PersistAcrossScenes { get { return true; } }

        protected override void Awake()
        {
            base.Awake();
            Screen.orientation = ScreenOrientation.SensorLandscape;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;

            GameObject services = new GameObject("CoreServices");
            services.transform.SetParent(transform, false);

            services.AddComponent<SceneLoader>();
            ServiceLocator.Register(services.AddComponent<AudioManager>());
            ServiceLocator.Register(services.AddComponent<ProfileManager>());
            ServiceLocator.Register(services.AddComponent<RewardService>());
            ServiceLocator.Register(services.AddComponent<MatchmakingClient>());
            ServiceLocator.Register(services.AddComponent<PerformanceMonitor>());

            SplashScreenUI.Show(services.transform);
        }

        private void Start()
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile != null)
            {
                PerformanceMonitor monitor = ServiceLocator.Get<PerformanceMonitor>();
                if (monitor != null) monitor.Configure(profile.Data.graphicsQuality, profile.Data.autoQuality);
            }
            _started = true;
        }

        private void Update()
        {
            if (!_started || SceneLoader.HasInstance && SceneLoader.Instance.IsLoading) return;
            splashDuration -= Time.deltaTime;
            if (splashDuration <= 0f)
            {
                _started = false;
                SceneLoader.Instance.Load(GameConstants.SceneLobby, "ENTERING LOBBY...");
            }
        }
    }
}
