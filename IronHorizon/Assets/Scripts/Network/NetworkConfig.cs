using UnityEngine;

namespace IronHorizon.Network
{
    public static class NetworkConfig
    {
        private static string _cachedUrl;
        private static bool _loaded;

        /// <summary>Reads server origin from Resources/NetworkConfig.txt (first line), or empty for offline-only.</summary>
        public static string DefaultServerUrl
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    TextAsset asset = Resources.Load<TextAsset>("NetworkConfig");
                    _cachedUrl = asset != null ? asset.text.Trim() : "";
                }
                return _cachedUrl;
            }
        }

        public const string MatchmakingPath = "/api/matchmaking/join";
        public const string MatchmakingPollPath = "/api/matchmaking/ticket/{0}";
        public const string MatchmakingCancelPath = "/api/matchmaking/cancel";
        public const string RewardValidatePath = "/api/rewards/validate";
        public const string StorePurchasePath = "/api/store/purchase";
        public const string SyncPath = "/api/profile/sync";
        public const string WebSocketPath = "/ws/match";
        public const int HttpTimeoutSeconds = 8;
    }
}
