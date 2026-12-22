using System;

namespace Voidstrike
{
    /// <summary>
    /// Online layer contracts. The shipped game runs entirely offline
    /// (<see cref="OfflineTransport"/>); production online play implements
    /// these interfaces (authoritative dedicated server + HTTPS services)
    /// without touching gameplay code. See Docs/ONLINE_SERVER.md.
    /// </summary>
    public interface IRewardValidator
    {
        /// <summary>Submit a queued reward claim for server validation. Returns false when offline (claim stays queued).</summary>
        bool SubmitClaim(string claim);
    }

    public interface IMatchmakingService
    {
        bool IsAvailable { get; }
        void Enqueue(string mode, string map, Action<bool, string> done);
        void Cancel();
    }

    public interface INetTransport
    {
        bool IsOnline { get; }
        /// <summary>Connect to an authoritative match session. Offline transport always returns false.</summary>
        bool ConnectToMatch(string sessionToken);
        void Disconnect();
    }

    /// <summary>Current shipping transport: everything is simulated locally with AI bots.</summary>
    public class OfflineTransport : INetTransport
    {
        public bool IsOnline => false;

        public bool ConnectToMatch(string sessionToken)
        {
            UnityEngine.Debug.Log("[Online] OfflineTransport: online sessions are not configured in this build (see Docs/ONLINE_SERVER.md).");
            return false;
        }

        public void Disconnect() { }
    }

    /// <summary>Offline matchmaking: instant local match against bots.</summary>
    public class OfflineMatchmaking : IMatchmakingService
    {
        public bool IsAvailable => false; // no remote queue off-line; matches start instantly via the lobby

        public void Enqueue(string mode, string map, Action<bool, string> done)
        {
            if (done != null) done(false, "Offline mode: use START for an instant bot match.");
        }

        public void Cancel() { }
    }

    public static class OnlineServices
    {
        public static INetTransport Transport = new OfflineTransport();
        public static IMatchmakingService Matchmaking = new OfflineMatchmaking();
    }
}
