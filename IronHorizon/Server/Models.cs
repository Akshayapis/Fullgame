using System.Text.Json.Serialization;

namespace IronHorizon.Server.Models;

public class JoinMatchRequest
{
    public string playerId { get; set; }
    public string displayName { get; set; }
    public int mapId { get; set; }
    public string region { get; set; }
    public string clientVersion { get; set; }
}

public class MatchTicket
{
    public string ticketId { get; set; }
    public string matchId { get; set; }
    public bool ready { get; set; }
    public int playersInQueue { get; set; }
    public int requiredPlayers { get; set; }
    public string assignedRegion { get; set; }
    public string serverEndpoint { get; set; }
}

public class CancelTicketRequest
{
    public string ticketId { get; set; }
}

public class PlayerCommand
{
    public string matchId { get; set; }
    public string playerId { get; set; }
    public int seq { get; set; }
    public float x { get; set; }
    public float y { get; set; }
    public float z { get; set; }
    public float yaw { get; set; }
    public float aimX { get; set; }
    public float aimY { get; set; }
    public float aimZ { get; set; }
    public byte buttons { get; set; }
    public long clientTimestampMs { get; set; }
}

public class CommandAck
{
    public bool authoritative { get; set; }
    public float x { get; set; }
    public float y { get; set; }
    public float z { get; set; }
    public int seq { get; set; }
}

public class RemotePlayer
{
    public string id { get; set; }
    public string name { get; set; }
    public float x { get; set; }
    public float y { get; set; }
    public float z { get; set; }
    public float yaw { get; set; }
    public float health { get; set; }
    public int kills { get; set; }
    public bool alive { get; set; }
    public int weaponId { get; set; }
}

public class MatchSnapshot
{
    public string matchId { get; set; }
    public int tick { get; set; }
    public long serverTimeMs { get; set; }
    public int aliveCount { get; set; }
    public float zoneX { get; set; }
    public float zoneZ { get; set; }
    public float zoneRadius { get; set; }
    public RemotePlayer[] players { get; set; }
    public string[] events { get; set; }
}

public class RewardSubmission
{
    public string matchId { get; set; }
    public string playerId { get; set; }
    public int placement { get; set; }
    public int kills { get; set; }
    public float damage { get; set; }
    public float survivalSeconds { get; set; }
    public int mode { get; set; }
    public int mapId { get; set; }
    public string nonce { get; set; }
    public long timestampUtcTicks { get; set; }
    public int coinsEarned { get; set; }
    public int diamondsEarned { get; set; }
    public int xpEarned { get; set; }
    public bool serverValidated { get; set; }
}

public class RewardRequestBody
{
    public RewardSubmission result { get; set; }
    public string signature { get; set; }
}

public class RewardReceipt
{
    public string receiptId { get; set; }
    public string matchId { get; set; }
    public string playerId { get; set; }
    public int coinsEarned { get; set; }
    public int diamondsEarned { get; set; }
    public int xpEarned { get; set; }
    public bool validated { get; set; }
    public string signature { get; set; }
}

public class StorePurchaseRequest
{
    public string playerId { get; set; }
    public string itemId { get; set; }
    public Currency currency { get; set; }
    public int price { get; set; }
    public string nonce { get; set; }
    public string signature { get; set; }
}

public enum Currency { Coins = 0, Diamonds = 1 }

public class PlayerLedger
{
    public string playerId { get; set; }
    public int coins { get; set; } = 1500;
    public int diamonds { get; set; } = 100;
    public int xp { get; set; }
    public int level { get; set; } = 1;
    public List<string> unlockedCosmetics { get; set; } = new();
    public HashSet<string> usedNonces { get; set; } = new();
}
