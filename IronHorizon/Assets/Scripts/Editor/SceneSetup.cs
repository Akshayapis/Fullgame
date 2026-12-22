using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IronHorizon.Core;
using IronHorizon.Lobby;
using IronHorizon.World;

namespace IronHorizon.EditorTools
{
    /// <summary>Generates all five Unity scenes with zero missing prefab or binary asset references.</summary>
    public static class SceneSetup
    {
        private static readonly string[] SceneNames =
        {
            GameConstants.SceneBoot, GameConstants.SceneLobby,
            GameConstants.SceneGreenland, GameConstants.SceneDesertStorm, GameConstants.SceneSnowfall
        };

        [MenuItem("IronHorizon/Setup/Generate All Scenes")]
        public static void CreateAllScenes()
        {
            Directory.CreateDirectory("Assets/Scenes");
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

            for (int i = 0; i < SceneNames.Length; i++)
            {
                string name = SceneNames[i];
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.35f, 0.40f, 0.50f);

                GameObject entry = new GameObject("SceneEntry");
                if (name == GameConstants.SceneBoot)
                {
                    GameBootstrap boot = entry.AddComponent<GameBootstrap>();
                    boot.name = "GameBootstrap";
                }
                else if (name == GameConstants.SceneLobby)
                {
                    entry.AddComponent<LobbyManager>();
                }
                else
                {
                    entry.AddComponent<BattleSceneEntry>();
                }

                string path = "Assets/Scenes/" + name + ".unity";
                EditorSceneManager.SaveScene(scene, path);
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
                Debug.Log("[IronHorizon] Created scene " + path);
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
