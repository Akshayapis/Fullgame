namespace IronHorizon.Core
{
    /// <summary>Global tuning constants shared by gameplay, UI and networking.</summary>
    public static class GameConstants
    {
        public const string ProductName = "Iron Horizon: Battle Royale";
        public const string StudioName = "Arina Studios";
        public const int TotalCombatants = 50;
        public const int MaxWeaponSlots = 3;

        public const string SceneBoot = "Boot";
        public const string SceneLobby = "Lobby";
        public const string SceneGreenland = "BattleGreenland";
        public const string SceneDesertStorm = "BattleDesertStorm";
        public const string SceneSnowfall = "BattleSnowfall";

        public const float PlayerHeight = 1.8f;
        public const float PlayerRadius = 0.38f;
        public const float WalkSpeed = 3.6f;
        public const float RunSpeed = 6.2f;
        public const float SprintSpeed = 8.0f;
        public const float CrouchSpeed = 2.2f;
        public const float ProneSpeed = 1.1f;
        public const float JumpVelocity = 7.2f;
        public const float Gravity = 22f;
        public const float TerminalVelocity = 55f;
        public const float ParachuteDescentSpeed = 6.5f;
        public const float ParachuteOpenAltitude = 95f;
        public const float PlaneAltitude = 220f;
        public const float PlaneSpeed = 62f;
        public const float MaxSafeFallSpeed = 24f;

        public const float MaxHealth = 100f;
        public const int MaxBackpackSlots = 5;
        public const float PickupRadius = 2.6f;

        public const int NetworkTickRate = 20;
        public const float NetworkTickInterval = 1f / NetworkTickRate;
        public const string ProtocolVersion = "1.0.0";

        // Physics layers (project layer indices, configured by BuildPipeline)
        public const int LayerDefault = 0;
        public const int LayerPlayer = 8;
        public const int LayerBot = 9;
        public const int LayerLoot = 10;
        public const int LayerVehicle = 11;
        public const int LayerWorld = 12;

        public static readonly int ShotMask = (1 << LayerDefault) | (1 << LayerWorld) |
                                              (1 << LayerPlayer) | (1 << LayerBot) | (1 << LayerVehicle);
        public static readonly int VisionMask = (1 << LayerDefault) | (1 << LayerWorld) |
                                                (1 << LayerPlayer) | (1 << LayerBot) | (1 << LayerVehicle);

        public const string SaveFileName = "ironhorizon_profile_v1.json";
        public const string ServerBaseUrl = "https://api.ironhorizon.gg";
        public const string ServerSigningKey = "replace-with-secret-on-server";
    }
}
