using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.Network
{
    [Serializable]
    public class RewardReceipt
    {
        public string receiptId;
        public string matchId;
        public string playerId;
        public int coinsEarned;
        public int diamondsEarned;
        public int xpEarned;
        public bool validated;
        public string signature;
    }

    [Serializable]
    private class RewardRequestBody
    {
        public RewardSubmission result;
        public string signature;
    }

    /// <summary>Submits match results to the authoritative server for HMAC-verified reward issuance.</summary>
    public class ServerRewardClient : MonoBehaviour
    {
        private string _serverUrl = NetworkConfig.DefaultServerUrl;
        private string _signingKey = GameConstants.ServerSigningKey;

        public bool IsOnline { get { return !string.IsNullOrEmpty(_serverUrl); } }
        public string ServerUrl { get { return _serverUrl; } set { _serverUrl = value != null ? value.TrimEnd('/') : ""; } }
        public string SigningKey { get { return _signingKey; } set { _signingKey = value; } }

        public void ValidateReward(RewardSubmission submission, Action<RewardReceipt> onSuccess, Action<string> onError)
        {
            if (!IsOnline)
            {
                if (onError != null) onError("offline");
                return;
            }
            StartCoroutine(PostReward(submission, onSuccess, onError));
        }

        private IEnumerator PostReward(RewardSubmission submission, Action<RewardReceipt> onSuccess, Action<string> onError)
        {
            string payload = JsonUtility.ToJson(submission);
            string signature = Sign(payload + "|" + submission.nonce);
            RewardRequestBody body = new RewardRequestBody { result = submission, signature = signature };
            string json = JsonUtility.ToJson(body);
            string url = _serverUrl + NetworkConfig.RewardValidatePath;

            using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
            {
                byte[] raw = Encoding.UTF8.GetBytes(json);
                req.uploadHandler = new UploadHandlerRaw(raw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("X-IH-Client", GameConstants.ProtocolVersion);
                req.timeout = NetworkConfig.HttpTimeoutSeconds;
                yield return req.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
                bool failed = req.result == UnityWebRequest.Result.ConnectionError || req.result == UnityWebRequest.Result.ProtocolError;
#else
                bool failed = req.isNetworkError || req.isHttpError;
#endif
                if (failed)
                {
                    if (onError != null) onError(req.error);
                    yield break;
                }
                RewardReceipt receipt = null;
                try { receipt = JsonUtility.FromJson<RewardReceipt>(req.downloadHandler.text); }
                catch (Exception e) { if (onError != null) onError("bad receipt: " + e.Message); yield break; }

                if (receipt != null && receipt.validated && Verify(receipt))
                {
                    if (onSuccess != null) onSuccess(receipt);
                }
                else if (onError != null) onError("invalid or unverified receipt");
            }
        }

        public string Sign(string data)
        {
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_signingKey)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }

        private bool Verify(RewardReceipt receipt)
        {
            string expected = Sign(receipt.receiptId + "|" + receipt.matchId + "|" + receipt.playerId + "|" +
                                   receipt.coinsEarned + "|" + receipt.diamondsEarned + "|" + receipt.xpEarned);
            return string.Equals(expected, receipt.signature, StringComparison.OrdinalIgnoreCase);
        }
    }
}
