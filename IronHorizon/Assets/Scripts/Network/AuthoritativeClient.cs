using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using IronHorizon.Core;

namespace IronHorizon.Network
{
    [Serializable]
    public class PlayerCommand
    {
        public string matchId;
        public string playerId;
        public int seq;
        public float x, y, z, yaw;
        public float aimX, aimY, aimZ;
        public byte buttons; // 1 fire, 2 aim, 4 crouch, 8 jump, 16 reload
        public long clientTimestampMs;
    }

    [Serializable]
    public class RemotePlayer
    {
        public string id;
        public string name;
        public float x, y, z, yaw;
        public float health;
        public int kills;
        public bool alive;
        public int weaponId;
    }

    [Serializable]
    public class MatchSnapshot
    {
        public string matchId;
        public int tick;
        public long serverTimeMs;
        public int aliveCount;
        public float zoneX, zoneZ, zoneRadius;
        public RemotePlayer[] players;
        public string[] events;
    }

    /// <summary>20Hz authoritative command uploader with 10Hz snapshot polling and client reconciliation.</summary>
    public class AuthoritativeClient : MonoSingleton<AuthoritativeClient>
    {
        public event Action<MatchSnapshot> OnSnapshot;
        public MatchSnapshot LastSnapshot { get; private set; }
        public Vector3 ReconciliationDelta { get; private set; }
        public bool IsConnected { get { return _connected; } }
        public int Sequence { get { return _seq; } }

        private string _serverUrl = "";
        private string _matchId = "";
        private string _playerId = "";
        private bool _connected;
        private bool _commandInFlight;
        private int _seq;
        private Coroutine _snapshotLoop;

        public void Connect(string matchId, string playerId, string endpoint)
        {
            _matchId = matchId;
            _playerId = playerId;
            _serverUrl = string.IsNullOrEmpty(endpoint) ? NetworkConfig.DefaultServerUrl : endpoint.TrimEnd('/');
            if (string.IsNullOrEmpty(_serverUrl))
            {
                _connected = false;
                return;
            }
            _connected = true;
            _seq = 0;
            if (_snapshotLoop != null) StopCoroutine(_snapshotLoop);
            _snapshotLoop = StartCoroutine(SnapshotLoop());
        }

        public void Disconnect()
        {
            _connected = false;
            if (_snapshotLoop != null) { StopCoroutine(_snapshotLoop); _snapshotLoop = null; }
            LastSnapshot = null;
        }

        public void SendCommand(Vector3 position, float yaw, Vector3 aimPoint, byte buttons)
        {
            if (!_connected || _commandInFlight) return;
            StartCoroutine(PostCommand(position, yaw, aimPoint, buttons));
        }

        private IEnumerator PostCommand(Vector3 position, float yaw, Vector3 aimPoint, byte buttons)
        {
            _commandInFlight = true;
            PlayerCommand cmd = new PlayerCommand
            {
                matchId = _matchId,
                playerId = _playerId,
                seq = ++_seq,
                x = position.x, y = position.y, z = position.z,
                yaw = yaw,
                aimX = aimPoint.x, aimY = aimPoint.y, aimZ = aimPoint.z,
                buttons = buttons,
                clientTimestampMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
            string url = _serverUrl + "/api/match/command";
            using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(cmd)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 2;
                yield return req.SendWebRequest();
                if (!MatchmakingClient.IsError(req))
                {
                    try
                    {
                        CommandAck ack = JsonUtility.FromJson<CommandAck>(req.downloadHandler.text);
                        if (ack != null && ack.authoritative)
                            ReconciliationDelta = new Vector3(ack.x, ack.y, ack.z) - position;
                    }
                    catch (Exception) { }
                }
            }
            _commandInFlight = false;
        }

        [Serializable]
        private class CommandAck { public bool authoritative; public float x, y, z; }

        private IEnumerator SnapshotLoop()
        {
            while (_connected)
            {
                yield return new WaitForSeconds(0.1f); // 10Hz state stream
                string url = _serverUrl + "/api/match/state?matchId=" + Uri.EscapeDataString(_matchId);
                using (UnityWebRequest req = UnityWebRequest.Get(url))
                {
                    req.timeout = 3;
                    yield return req.SendWebRequest();
                    if (!_connected) yield break;
                    if (!MatchmakingClient.IsError(req))
                    {
                        try
                        {
                            MatchSnapshot snap = JsonUtility.FromJson<MatchSnapshot>(req.downloadHandler.text);
                            if (snap != null && snap.matchId == _matchId)
                            {
                                LastSnapshot = snap;
                                if (OnSnapshot != null) OnSnapshot(snap);
                            }
                        }
                        catch (Exception) { }
                    }
                }
            }
        }
    }
}
