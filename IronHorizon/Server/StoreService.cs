using System.Text.Json;
using IronHorizon.Server.Models;

namespace IronHorizon.Server;

/// <summary>Server-authoritative Booyah Store catalog, currency ledger and purchase validation.</summary>
public class StoreService
{
    private readonly RewardValidator _validator;
    private readonly Dictionary<string, (Currency currency, int price, int coins, int diamonds, int xp, string cosmetic)> _catalog = new()
    {
        ["bundle_daily"] = (Currency.Coins, 500, 750, 0, 100, ""),
        ["bundle_diamond_120"] = (Currency.Coins, 3000, 0, 120, 0, ""),
        ["bundle_diamond_560"] = (Currency.Coins, 12000, 0, 560, 0, ""),
        ["bundle_champion"] = (Currency.Diamonds, 150, 1500, 0, 200, "wpn_amber"),
        ["bundle_frost"] = (Currency.Diamonds, 220, 0, 0, 0, "skin_arctic"),
        ["bundle_booyah"] = (Currency.Diamonds, 1200, 5000, 0, 500, "skin_gold"),
        ["skin_desert"] = (Currency.Coins, 1200, 0, 0, 0, "skin_desert"),
        ["skin_arctic"] = (Currency.Diamonds, 220, 0, 0, 0, "skin_arctic"),
        ["skin_shadow"] = (Currency.Diamonds, 520, 0, 0, 0, "skin_shadow"),
        ["skin_gold"] = (Currency.Diamonds, 1200, 0, 0, 0, "skin_gold"),
        ["outfit_urban"] = (Currency.Coins, 900, 0, 0, 0, "outfit_urban"),
        ["outfit_hazard"] = (Currency.Diamonds, 180, 0, 0, 0, "outfit_hazard"),
        ["wpn_amber"] = (Currency.Coins, 1000, 0, 0, 0, "wpn_amber"),
        ["wpn_glacier"] = (Currency.Diamonds, 160, 0, 0, 0, "wpn_glacier"),
        ["wpn_crimson"] = (Currency.Diamonds, 420, 0, 0, 0, "wpn_crimson"),
        ["emote_salute"] = (Currency.Coins, 600, 0, 0, 0, "emote_salute"),
        ["emote_victory"] = (Currency.Diamonds, 140, 0, 0, 0, "emote_victory"),
        ["emote_booyah"] = (Currency.Diamonds, 360, 0, 0, 0, "emote_booyah")
    };

    public StoreService(RewardValidator validator) { _validator = validator; }

    public (bool ok, string error, PlayerLedger ledger) Purchase(StorePurchaseRequest req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.playerId) || string.IsNullOrWhiteSpace(req.itemId))
            return (false, "invalid request", null);
        if (!_catalog.TryGetValue(req.itemId, out var item))
            return (false, "unknown item", null);
        if (item.currency != req.currency || item.price != req.price)
            return (false, "price mismatch", null);

        string expected = _validator.Sign($"{req.playerId}|{req.itemId}|{(int)req.currency}|{req.price}|{req.nonce}");
        if (string.IsNullOrEmpty(req.signature) || req.signature.Length != expected.Length ||
            !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(req.signature), System.Text.Encoding.UTF8.GetBytes(expected)))
            return (false, "invalid signature", null);

        PlayerLedger ledger = _validator.GetLedger(req.playerId);
        lock (ledger)
        {
            if (!ledger.usedNonces.Add(req.nonce))
                return (false, "replay detected", ledger);
            int balance = req.currency == Currency.Coins ? ledger.coins : ledger.diamonds;
            if (balance < req.price)
                return (false, "insufficient funds", ledger);
            if (req.currency == Currency.Coins) ledger.coins -= req.price;
            else ledger.diamonds -= req.price;
            ledger.coins += item.coins;
            ledger.diamonds += item.diamonds;
            ledger.xp += item.xp;
            if (!string.IsNullOrEmpty(item.cosmetic)) ledger.unlockedCosmetics.Add(item.cosmetic);
        }
        return (true, "purchased", ledger);
    }
}
