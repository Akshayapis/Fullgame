using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Voidstrike.Editor
{
    /// <summary>
    /// Generates every game scene programmatically (the runtime builds all
    /// world content from code, so scenes only need the bootstrapper +
    /// camera + light). Run via menu Voidstrike/Build All Scenes or
    /// automatically by AndroidBuild before CI builds.
    /// </summary>
    public static class SceneBuilder
    {
        private const string SceneDir = "Assets/Scenes";

        [MenuItem("Voidstrike/Build All Scenes")]
        public static void BuildAllScenes()
        {
            Directory.CreateDirectory(SceneDir);
            CreateBootScene();
            CreateLobbyScene();
            CreateMatchScene("Map_Greenland", MapId.Greenland, false, false);
            CreateMatchScene("Map_DesertStorm", MapId.DesertStorm, true, false);
            CreateMatchScene("Map_Snowfall", MapId.Snowfall, true, false);
            CreateMatchScene("Practice", MapId.Greenland, false, true);
            UpdateBuildSettings();
            AssetDatabase.Refresh();
            Debug.Log("[Voidstrike] Scenes built: Boot, Lobby, Map_Greenland, Map_DesertStorm, Map_Snowfall, Practice");
        }

        private static GameObject MakeCamera(Vector3 pos, Vector3 lookAt)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.12f;
            cam.farClipPlane = 1600f;
            go.transform.position = pos;
            if (lookAt != Vector3.zero) go.transform.LookAt(lookAt);
            return go;
        }

        private static GameObject MakeSun()
        {
            var go = new GameObject("Sun");
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = LightShadows.Soft;
            l.shadowDistance = 260f;
            l.intensity = 1.15f;
            return go;
        }

        private static void CreateBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera(new Vector3(0, 1.5f, -10f), Vector3.zero);
            var audioGo = new GameObject("AudioManager");
            audioGo.AddComponent<AudioManager>();
            var boot = new GameObject("Bootstrapper");
            boot.AddComponent<BootScene>();
            EditorSceneManager.SaveScene(scene, SceneDir + "/Boot.unity");
        }

        private static void CreateLobbyScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera(new Vector3(0, 2.2f, 8.2f), new Vector3(0, 1.3f, 0));
            var sun = MakeSun();
            sun.transform.rotation = Quaternion.Euler(38f, -128f, 0f);
            var lobby = new GameObject("Bootstrapper");
            lobby.AddComponent<LobbyScene>();
            EditorSceneManager.SaveScene(scene, SceneDir + "/Lobby.unity");
        }

        private static void CreateMatchScene(string sceneName, MapId map, bool useForcedMap, bool practice)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MakeCamera(new Vector3(0, 120f, -220f), Vector3.zero);
            MakeSun();
            var boot = new GameObject("Bootstrapper");
            var ms = boot.AddComponent<MatchScene>();
            ms.forcedMap = map;
            ms.useForcedMap = useForcedMap;
            ms.forcePractice = practice;
            EditorSceneManager.SaveScene(scene, SceneDir + "/" + sceneName + ".unity");
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Boot.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Map_Greenland.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Map_DesertStorm.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Map_Snowfall.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Practice.unity", true),
            };
            EditorBuildSettings.scenes = scenes;
        }
    }
}
