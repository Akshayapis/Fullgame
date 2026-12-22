using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.Network
{
    [Serializable]
    public class MatchTicket
    {
        public string ticketId;
        public string matchId;
        public bool ready;
        public int playersInQueue;
        public int requiredPlayers;
        public string assignedRegion;
        public string serverEndpoint;
    }

    [Serializable]
    private class JoinRequest
    {
        public string playerId;
        public string displayName;
        public int mapId;
        public string region;
        public string clientVersion;
    }

    /// <summary>Matchmaking queue client with graceful offline fallback.</summary>
    public class MatchmakingClient : MonoSingleton<MatchmakingClient>
    {
        private string _serverUrl = NetworkConfig.DefaultServerUrl;
        private string _region = "Asia";
        private bool _cancelled;
        public bool IsOnline { get { return !string.IsNullOrEmpty(_serverUrl); } }
        public string ServerUrl { get { return _serverUrl; } set { _serverUrl = value != null ? value.TrimEnd('/') : ""; } }

        protected override bool PersistAcrossScenes { get { return true; } }

        protected override void Awake()
        {
            base.Awake();
            ServiceLocator.Register<ServerRewardClient>(gameObject.AddComponent<ServerRewardClient>());
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile != null) _region = profile.Data.region;
            if (IsOnline) ServiceLocator.Register<AuthoritativeClient>(gameObject.AddComponent<AuthoritativeClient>());
        }

        public void JoinQueue(MapId map, Action<MatchTicket> onUpdate, Action<string> onError)
        {
            if (!IsOnline) { if (onError != null) onError("offline"); return; }
            _cancelled = false;
            StartCoroutine(QueueRoutine(map, onUpdate, onError));
        }

        private IEnumerator QueueRoutine(MapId map, Action<MatchTicket> onUpdate, Action<string> onError)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            JoinRequest reqData = new JoinRequest
            {
                playerId = profile != null ? profile.Data.playerId : "UNKNOWN",
                displayName = profile != null ? profile.Data.displayName : "Survivor",
                mapId = (int)map,
                region = _region,
                clientVersion = GameConstants.ProtocolVersion
            };
            string json = JsonUtility.ToJson(reqData);
            MatchTicket ticket = null;

            using (UnityWebRequest req = new UnityWebRequest(_serverUrl + NetworkConfig.MatchmakingPath, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = NetworkConfig.HttpTimeoutSeconds;
                yield return req.SendWebRequest();
                if (IsError(req))
                {
                    if (onError != null) onError(req.error);
                    yield break;
                }
                try { ticket = JsonUtility.FromJson<MatchTicket>(req.downloadHandler.text); }
                catch (Exception e) { if (onError != null) onError(e.Message); yield break; }
            }

            if (ticket == null || string.IsNullOrEmpty(ticket.ticketId))
            {
                if (onError != null) onError("invalid ticket");
                yield break;
            }

            float started = Time.time;
            while (Time.time - started < 90f && !_cancelled)
            {
                yield return new WaitForSeconds(2f);
                string url = _serverUrl + NetworkConfig.MatchmakingPollPath.Replace("{0}", ticket.ticketId);
                using (UnityWebRequest req = UnityWebRequest.Get(url))
                {
                    req.timeout = NetworkConfig.HttpTimeoutSeconds;
                    yield return req.SendWebRequest();
                    if (!IsError(req))
                    {
                        try { ticket = JsonUtility.FromJson<MatchTicket>(req.downloadHandler.text); }
                        catch (Exception) { /* retry */ }
                    }
                }
                if (ticket != null)
                {
                    if (onUpdate != null) onUpdate(ticket);
                    if (ticket.ready) yield break;
                }
            }
            if (_cancelled && !string.IsNullOrEmpty(ticket.ticketId))
                StartCoroutine(CancelTicket(ticket.ticketId));
        }

        private IEnumerator CancelTicket(string ticketId)
        {
            using (UnityWebRequest req = new UnityWebRequest(_serverUrl + NetworkConfig.MatchmakingCancelPath, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"ticketId\":\"" + ticketId + "\"}"));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                yield return req.SendWebRequest();
            }
        }

        public void CancelQueue() { _cancelled = true; }

        internal static bool IsError(UnityWebRequest req)
        {
#if UNITY_2020_1_OR_NEWER
            return req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.ProtocolError;
#else
            return req.isNetworkError || req.isHttpError;
#endif
        }
    }
}
