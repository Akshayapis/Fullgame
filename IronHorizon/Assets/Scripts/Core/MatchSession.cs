namespace IronHorizon.Core
{
    /// <summary>Static handoff between Lobby menu and the selected battle scene.</summary>
    public static class MatchSession
    {
        public static GameMode Mode = GameMode.OfflineBattleRoyale;
        public static MapId Map = MapId.Greenland;
        public static bool OnlineMatchmaking = false;
        public static string MatchId = "";

        public static void StartBattle()
        {
            SceneLoader.Instance.Load(World.MapDatabase.SceneFor(Map), "DEPLOYING TO " + World.MapDatabase.Get(Map).displayName);
        }
    }
}
