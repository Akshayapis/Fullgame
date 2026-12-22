using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IronHorizon.Server.Models;

namespace IronHorizon.Server;

/// <summary>HMAC-verified, authoritative match reward issuance with replay protection.</summary>
public class RewardValidator
{
    private readonly byte[] _key;
    private readonly AuthoritativeMatchServer _matches;
    private readonly ConcurrentDictionary<string, PlayerLedger> _ledgers = new();
    private readonly ConcurrentDictionary<string, RewardReceipt> _receipts = new();
    private readonly object _lock = new();

    public RewardValidator(string signingKey, AuthoritativeMatchServer matches)
    {
        _key = Encoding.UTF8.GetBytes(signingKey);
        _matches = matches;
    }

    public string Sign(string data)
    {
        using HMACSHA256 hmac = new(_key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }

    private static bool SecureEquals(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length != b.Length) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
    }

    public PlayerLedger GetLedger(string playerId)
    {
        return _ledgers.GetOrAdd(playerId, id => new PlayerLedger { playerId = id });
    }

    public (bool ok, string error, RewardReceipt receipt) Validate(RewardRequestBody body)
    {
        RewardSubmission r = body?.result;
        if (r == null || string.IsNullOrWhiteSpace(r.matchId) || string.IsNullOrWhiteSpace(r.playerId) ||
            string.IsNullOrWhiteSpace(r.nonce))
            return (false, "missing fields", null);

        string canonical = JsonSerializer.Serialize(r) + "|" + r.nonce;
        if (!SecureEquals(body.signature, Sign(canonical)))
            return (false, "invalid signature", null);

        DateTime submitted = new DateTime(r.timestampUtcTicks, DateTimeKind.Utc);
        if (Math.Abs((DateTime.UtcNow - submitted).TotalHours) > 24)
            return (false, "stale submission", null);

        lock (_lock)
        {
            if (_receipts.ContainsKey(r.nonce))
                return (true, "idempotent replay", _receipts[r.nonce]);
        }

        if (r.placement < 1 || r.placement > 50 || r.kills < 0 || r.kills > 50 ||
            r.damage < 0 || r.damage > 20000f || r.survivalSeconds < 0 || r.survivalSeconds > 7200f)
            return (false, "out-of-bounds claim", null);

        var auth = _matches.GetPlayerResult(r.matchId, r.playerId);
        bool authoritativeMatch = auth.HasValue;
        if (authoritativeMatch.Value)
        {
            var (placement, kills, damage, survival, booyah) = auth.Value;
            if (r.kills > kills + 2 || r.damage > damage + 250f || r.survivalSeconds > survival + 20f)
                return (false, "claim exceeds authoritative simulation", null);
            if ((r.placement == 1) != booyah)
                return (false, "placement mismatch", null);
            r.placement = placement;
            r.kills = kills;
            r.damage = damage;
            r.survivalSeconds = survival;
        }
        else
        {
            // Offline match receipts are allowed as local-progression sync, with reduced caps.
            r.damage = Math.Min(r.damage, 12000f);
            r.survivalSeconds = Math.Min(r.survivalSeconds, 2400f);
        }

        int coins = 60 + (int)(r.kills * 45 + r.damage * 0.18f);
        int xp = 80 + (int)(r.kills * 35 + r.damage * 0.12f + r.survivalSeconds * 0.35f);
        int diamonds = 0;
        if (r.placement == 1) { coins += 900; xp += 600; diamonds += 25; }
        else if (r.placement <= 3) { coins += 450; xp += 300; diamonds += 10; }
        else if (r.placement <= 10) { coins += 200; xp += 150; diamonds += 4; }
        if (r.mode == 1) { coins /= 2; xp /= 2; diamonds = 0; }
        if (!authoritativeMatch) { coins /= 4; xp /= 4; diamonds = 0; }

        RewardReceipt receipt = new()
        {
            receiptId = Guid.NewGuid().ToString("N"),
            matchId = r.matchId,
            playerId = r.playerId,
            coinsEarned = coins,
            diamondsEarned = diamonds,
            xpEarned = xp,
            validated = true
        };
        receipt.signature = Sign($"{receipt.receiptId}|{receipt.matchId}|{receipt.playerId}|{coins}|{diamonds}|{xp}");

        lock (_lock)
        {
            PlayerLedger ledger = GetLedger(r.playerId);
            if (!ledger.usedNonces.Add(r.nonce))
                return (true, "nonce already used", _receipts.GetValueOrDefault(r.nonce));
            ledger.coins += coins;
            ledger.diamonds += diamonds;
            ledger.xp += xp;
            while (ledger.xp >= 500 + (ledger.level - 1) * 220)
            {
                ledger.xp -= 500 + (ledger.level - 1) * 220;
                ledger.level++;
                ledger.diamonds += 10 + ledger.level * 2;
            }
            _receipts[r.nonce] = receipt;
        }
        return (true, "validated", receipt);
    }
}
