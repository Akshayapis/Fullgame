using System.Collections;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Match scene entry point: shows a loading overlay, generates the world,
    /// spawns the match (50 fighters / practice bots), wires camera + touch +
    /// HUD + minimap, and drives the HUD refresh loop.
    /// </summary>
    public class MatchScene : MonoBehaviour
    {
        public bool forcePractice;
        public bool useForcedMap;
        public MapId forcedMap = MapId.Greenland;

        private HUD hud;
        private MatchManager match;
        private bool ready;

        private IEnumerator Start()
        {
            var canvasGo = UIFactory.MakeCanvas("GameCanvas");
            var root = canvasGo.GetComponent<RectTransform>();
            var loadingBg = UIFactory.Image(root, "LoadingBg", new Color(0.02f, 0.04f, 0.08f, 1f), null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var loading = UIFactory.Text(loadingBg.transform, "Loading", "LOADING BATTLEFIELD...", 40, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            yield return null;

            Configs.Load();
            if (ProfileService.Profile == null) ProfileService.Load();
            BootScene.EnsureAudioManager();
            QualityManager.ApplySavedOrAuto();

            var mmGo = new GameObject("MatchManager");
            match = mmGo.AddComponent<MatchManager>();
            var map = useForcedMap ? forcedMap : Session.Map;
            var mode = forcePractice ? GameMode.Practice : Session.Mode;
            match.Setup(map, mode);

            // camera wiring
            var camGo = Camera.main != null ? Camera.main.gameObject : GameObject.Find("Main Camera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
            }
            var camCtrl = camGo.GetComponent<ThirdPersonCamera>();
            if (camCtrl == null) camCtrl = camGo.AddComponent<ThirdPersonCamera>();
            var cam = camGo.GetComponent<Camera>();
            if (cam != null)
            {
                cam.fieldOfView = 62f;
                cam.nearClipPlane = 0.12f;
                cam.farClipPlane = 1600f;
                cam.allowMSAA = QualityManager.CurrentLevel >= 2;
            }

            var pc = match.PlayerCtrl;
            if (pc != null && match.Player != null)
            {
                pc.Cam = camCtrl;
                pc.Quality.Sensitivity = PlayerPrefs.GetFloat("vs_sens", 1f);
                if (match.Player.Weapons != null) match.Player.Weapons.ViewCamera = cam;
                if (mode == GameMode.Practice || pc.Phase != DropPhase.RidingPlane)
                {
                    camCtrl.Target = match.Player.transform;
                    camCtrl.Distance = 4.4f;
                }
                else if (match.Plane != null)
                {
                    camCtrl.Target = match.Plane.transform;
                    camCtrl.Distance = 16f;
                    camCtrl.Yaw = Mathf.Atan2(match.Plane.Velocity.x, match.Plane.Velocity.z) * Mathf.Rad2Deg;
                    camCtrl.Pitch = 6f;
                }
                camCtrl.Snap();
            }

            // ensure a directional light exists (WorldGenerator reuses/creates "Sun")
            if (GameObject.Find("Sun") == null)
            {
                var sunGo = new GameObject("Sun");
                sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                var light = sunGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.shadows = LightShadows.Soft;
            }

            // touch controls
            var touchGo = new GameObject("TouchControls");
            var touch = touchGo.AddComponent<TouchControls>();
            touch.BuildUI(root);
            if (pc != null) pc.SetTouch(touch);

            // minimap
            var miniGo = new GameObject("Minimap");
            miniGo.transform.SetParent(canvasGo.transform, false);
            var minimap = miniGo.AddComponent<Minimap>();
            minimap.Build(root, match.World.Theme, match.World.Pois, 230f);

            // HUD
            var hudGo = new GameObject("HUD");
            var hudComp = hudGo.AddComponent<HUD>();
            hudComp.Build(root);
            hudComp.Bind(match, pc, touch, minimap);
            hud = hudComp;

            // order: HUD canvas elements created after touch so buttons stay tappable-
            // TouchControls was built after loading text; HUD panels don't block fire button
            // because look zone is transparent and buttons are raycast targets on top layers.

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayMusic(mode == GameMode.Practice ? Sfx.LobbyLoop : Sfx.MusicLoop, mode == GameMode.Practice ? 0.6f : 0.4f);

            Destroy(loadingBg.gameObject);
            ready = true;
            if (mode == GameMode.Practice && match != null)
            {
                // Banner event fired during Setup before HUD bound; show again
                hudComp.ShowBannerPublic("PRACTICE MODE - bots respawn!", 2.5f);
            }
        }

        private void Update()
        {
            if (!ready) return;
            if (Input.GetKeyDown(KeyCode.Escape) && hud != null)
                hud.SetPaused(!hud.IsPausedVisible);
            if (hud != null) hud.Refresh(Time.deltaTime);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
