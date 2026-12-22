using IronHorizon.Core;
using UnityEngine;

namespace IronHorizon.World
{
    /// <summary>Placed in each battle scene; launches the match with the selected mode and map.</summary>
    public class BattleSceneEntry : MonoBehaviour
    {
        private void Start()
        {
            // Ensure the correct map is used when a battle scene is opened directly in the Editor.
            MatchSession.Map = MapIdForScene(gameObject.scene.name, MatchSession.Map);
            MatchManager manager = MatchManager.Ensure();
            manager.StartMatch(MatchSession.Mode, MatchSession.Map);
            if (MatchSession.Mode == GameMode.OnlineBattleRoyale && !string.IsNullOrEmpty(MatchSession.MatchId))
                Debug.Log("[Online] Connected to authoritative match " + MatchSession.MatchId);
        }

        private static MapId MapIdForScene(string sceneName, MapId fallback)
        {
            if (sceneName == GameConstants.SceneDesertStorm) return MapId.DesertStorm;
            if (sceneName == GameConstants.SceneSnowfall) return MapId.Snowfall;
            if (sceneName == GameConstants.SceneGreenland) return MapId.Greenland;
            return fallback;
        }
    }
}
