using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Lobby
{
    /// <summary>Builds the 3D main lobby: hangar, lighting, animated character, vehicles and holographic map display.</summary>
    public class LobbyManager : MonoBehaviour
    {
        public LobbyShowroom Showroom { get; private set; }
        public MainMenuUI Menu { get; private set; }
        private Transform _cameraPivot;
        private float _cameraPhase;

        private void Start()
        {
            BuildEnvironment();
            Showroom = new GameObject("Showroom").AddComponent<LobbyShowroom>();
            Showroom.transform.SetParent(transform, false);
            Showroom.Build(transform);
            Menu = MainMenuUI.Ensure(transform);
            Menu.Initialize(this);

            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null)
            {
                audio.PlayMusic();
                audio.SetAmbience(SoundId.Wind);
            }
        }

        private void BuildEnvironment()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
            RenderSettings.fogColor = new Color(0.10f, 0.15f, 0.24f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.40f, 0.52f);
            RenderSettings.skybox = null;

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.14f);
            cam.fieldOfView = 52f;
            _cameraPivot = cam.transform;
            _cameraPivot.position = new Vector3(0f, 3.6f, -13.5f);
            _cameraPivot.LookAt(new Vector3(0f, 1.8f, 0f));

            // Hangar floor
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "LobbyFloor";
            floor.transform.SetParent(transform, false);
            floor.transform.position = new Vector3(0f, -0.25f, -2f);
            floor.transform.localScale = new Vector3(42f, 0.5f, 34f);
            floor.GetComponent<Renderer>().sharedMaterial = Utilities.GetMaterial("concrete", new Color(0.42f, 0.46f, 0.52f), 6f);

            // Hangar walls & pillars
            Material wallMat = Utilities.GetMaterial("metal", new Color(0.18f, 0.22f, 0.28f), 3f);
            Material accentMat = Utilities.GetSolidMaterial(new Color(0.95f, 0.58f, 0.16f));
            Utilities.CreateBox("WallBack", wallMat, new Vector3(0, 7f, -16f), new Vector3(42f, 14f, 0.6f), transform);
            Utilities.CreateBox("WallLeft", wallMat, new Vector3(-20f, 7f, -2f), new Vector3(0.6f, 14f, 30f), transform);
            Utilities.CreateBox("WallRight", wallMat, new Vector3(20f, 7f, -2f), new Vector3(0.6f, 14f, 30f), transform);
            Utilities.CreateBox("CeilingBeam", wallMat, new Vector3(0, 13.5f, -4f), new Vector3(40f, 0.8f, 2f), transform);
            for (int i = -2; i <= 2; i++)
            {
                Utilities.CreateBox("Pillar_" + i, wallMat, new Vector3(i * 8f, 7f, -14f), new Vector3(1f, 14f, 1f), transform);
                Utilities.CreateBox("StripLight_" + i, accentMat, new Vector3(i * 8f, 11f, -13.3f), new Vector3(0.25f, 3.6f, 0.1f), transform, false);
            }

            // Lighting
            GameObject keyLightGo = new GameObject("KeyLight");
            keyLightGo.transform.SetParent(transform, false);
            keyLightGo.transform.rotation = Quaternion.Euler(50f, -25f, 0f);
            Light key = keyLightGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.88f, 0.70f);
            key.intensity = 1.2f;
            key.shadows = QualitySettings.shadows != ShadowQuality.Disabled ? LightShadows.Soft : LightShadows.None;

            GameObject rimGo = new GameObject("RimLight");
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.position = new Vector3(0f, 5f, -8f);
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.98f, 0.56f, 0.20f);
            rim.intensity = 2.2f;
            rim.range = 26f;

            GameObject fillGo = new GameObject("FillLight");
            fillGo.transform.SetParent(transform, false);
            fillGo.transform.position = new Vector3(-9f, 6f, 6f);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = new Color(0.32f, 0.62f, 1f);
            fill.intensity = 1.6f;
            fill.range = 24f;
        }

        private void Update()
        {
            if (_cameraPivot == null) return;
            _cameraPhase += Time.deltaTime * 0.18f;
            _cameraPivot.position = new Vector3(Mathf.Sin(_cameraPhase) * 1.6f, 3.55f + Mathf.Sin(_cameraPhase * 0.7f) * 0.15f, -13.2f);
            _cameraPivot.LookAt(new Vector3(0f, 1.75f, -0.5f));
        }

        private void OnDestroy()
        {
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) { audio.StopMusic(); audio.StopAmbience(); }
        }
    }
}
