using System.Collections.Generic;
using IronHorizon.Core;
using UnityEngine;

namespace IronHorizon.Progression
{
    public enum Rarity { Common, Rare, Epic, Legendary, Mythic }

    [System.Serializable]
    public class CosmeticItem
    {
        public string id;
        public string displayName;
        public string description;
        public CosmeticCategory category;
        public Rarity rarity;
        public Currency currency;
        public int price;
        public Color primaryColor;
        public Color secondaryColor;
        public string unlockRequirement; // level or achievement id, empty = store/unlocked by default

        public CosmeticItem(string id, string name, string desc, CosmeticCategory cat, Rarity rar,
                            Currency cur, int price, Color primary, Color secondary, string req = "")
        {
            this.id = id;
            displayName = name;
            description = desc;
            category = cat;
            rarity = rar;
            currency = cur;
            this.price = price;
            primaryColor = primary;
            secondaryColor = secondary;
            unlockRequirement = req;
        }
    }

    [System.Serializable]
    public class StoreBundle
    {
        public string id;
        public string displayName;
        public string subtitle;
        public Currency currency;
        public int price;
        public int coins;
        public int diamonds;
        public int xpBoost;
        public string cosmeticId;
    }

    [System.Serializable]
    public class MissionDef
    {
        public string id;
        public string title;
        public string description;
        public string metric; // matches, kills, wins, survival, damage, headshots, loot
        public int target;
        public int coinReward;
        public int xpReward;
        public int diamondReward;
        public bool daily;
    }

    [System.Serializable]
    public class AchievementDef
    {
        public string id;
        public string title;
        public string description;
        public string metric;
        public int target;
        public int coinReward;
        public int diamondReward;
    }

    /// <summary>Static master catalog for cosmetics, Booyah Store bundles, missions and achievements.</summary>
    public static class Catalog
    {
        public static readonly CosmeticItem[] Cosmetics = new CosmeticItem[]
        {
            // Character skins
            new CosmeticItem("skin_recon", "Recon Operator", "Standard-issue field uniform", CosmeticCategory.CharacterSkin, Rarity.Common, Currency.Coins, 0, new Color(0.27f,0.34f,0.26f), new Color(0.18f,0.21f,0.17f)),
            new CosmeticItem("skin_desert", "Dune Striker", "Sand-adapted tactical gear", CosmeticCategory.CharacterSkin, Rarity.Rare, Currency.Coins, 1200, new Color(0.72f,0.58f,0.38f), new Color(0.35f,0.28f,0.20f)),
            new CosmeticItem("skin_arctic", "Frost Sentinel", "Insulated alpine suit", CosmeticCategory.CharacterSkin, Rarity.Epic, Currency.Diamonds, 220, new Color(0.80f,0.88f,0.94f), new Color(0.25f,0.36f,0.48f)),
            new CosmeticItem("skin_shadow", "Shadow Phantom", "Night-ops stealth composite", CosmeticCategory.CharacterSkin, Rarity.Legendary, Currency.Diamonds, 520, new Color(0.11f,0.12f,0.16f), new Color(0.85f,0.48f,0.14f)),
            new CosmeticItem("skin_gold", "Apex Vanguard", "Champion of the Iron Horizon", CosmeticCategory.CharacterSkin, Rarity.Mythic, Currency.Diamonds, 1200, new Color(0.92f,0.70f,0.22f), new Color(0.24f,0.22f,0.20f)),
            // Outfits / backpacks / helmets visual overrides
            new CosmeticItem("outfit_ranger", "Ranger Pack", "Field backpack & harness", CosmeticCategory.Outfit, Rarity.Common, Currency.Coins, 0, new Color(0.30f,0.33f,0.25f), new Color(0.16f,0.18f,0.14f)),
            new CosmeticItem("outfit_urban", "Urban Assault", "Dark city tactical rig", CosmeticCategory.Outfit, Rarity.Rare, Currency.Coins, 900, new Color(0.20f,0.23f,0.29f), new Color(0.72f,0.38f,0.14f)),
            new CosmeticItem("outfit_hazard", "Hazard Suit", "High-visibility rescue gear", CosmeticCategory.Outfit, Rarity.Epic, Currency.Diamonds, 180, new Color(0.92f,0.52f,0.12f), new Color(0.15f,0.16f,0.18f)),
            // Weapon skins
            new CosmeticItem("wpn_matte", "Matte Carbon", "Standard factory finish", CosmeticCategory.WeaponSkin, Rarity.Common, Currency.Coins, 0, new Color(0.19f,0.21f,0.23f), new Color(0.30f,0.32f,0.35f)),
            new CosmeticItem("wpn_amber", "Amber Forge", "Heat-treated bronze plating", CosmeticCategory.WeaponSkin, Rarity.Rare, Currency.Coins, 1000, new Color(0.68f,0.38f,0.14f), new Color(0.92f,0.68f,0.25f)),
            new CosmeticItem("wpn_glacier", "Glacier Edge", "Frost-blue cerakote", CosmeticCategory.WeaponSkin, Rarity.Epic, Currency.Diamonds, 160, new Color(0.42f,0.72f,0.88f), new Color(0.86f,0.95f,1f)),
            new CosmeticItem("wpn_crimson", "Crimson Vengeance", "Bloodline edition finish", CosmeticCategory.WeaponSkin, Rarity.Legendary, Currency.Diamonds, 420, new Color(0.62f,0.10f,0.12f), new Color(0.95f,0.35f,0.18f)),
            // Emotes
            new CosmeticItem("emote_none", "No Emote", "Default stance", CosmeticCategory.Emote, Rarity.Common, Currency.Coins, 0, new Color(0.5f,0.5f,0.5f), new Color(0.5f,0.5f,0.5f)),
            new CosmeticItem("emote_wave", "Friendly Wave", "Greet your squad", CosmeticCategory.Emote, Rarity.Common, Currency.Coins, 250, new Color(0.4f,0.7f,0.9f), new Color(0.2f,0.4f,0.6f)),
            new CosmeticItem("emote_salute", "Field Salute", "Respect on the battlefield", CosmeticCategory.Emote, Rarity.Rare, Currency.Coins, 600, new Color(0.8f,0.7f,0.4f), new Color(0.4f,0.3f,0.2f)),
            new CosmeticItem("emote_victory", "Victory Dance", "Celebrate the drop", CosmeticCategory.Emote, Rarity.Epic, Currency.Diamonds, 140, new Color(0.95f,0.55f,0.18f), new Color(0.6f,0.2f,0.1f)),
            new CosmeticItem("emote_booyah", "Booyah Roar", "Champion celebration", CosmeticCategory.Emote, Rarity.Legendary, Currency.Diamonds, 360, new Color(1f,0.82f,0.25f), new Color(0.9f,0.35f,0.05f))
        };

        public static readonly StoreBundle[] Bundles = new StoreBundle[]
        {
            new StoreBundle { id="bundle_daily", displayName="Daily Supply Crate", subtitle="Coins + XP boost", currency=Currency.Coins, price=500, coins=750, diamonds=0, xpBoost=100, cosmeticId="" },
            new StoreBundle { id="bundle_diamond_120", displayName="120 Diamonds", subtitle="Starter pack", currency=Currency.Coins, price=3000, coins=0, diamonds=120, xpBoost=0, cosmeticId="" },
            new StoreBundle { id="bundle_diamond_560", displayName="560 Diamonds", subtitle="Best value + 60 bonus", currency=Currency.Coins, price=12000, coins=0, diamonds=560, xpBoost=0, cosmeticId="" },
            new StoreBundle { id="bundle_champion", displayName="Champion Pass", subtitle="Amber Forge + 200 XP", currency=Currency.Diamonds, price=150, coins=1500, diamonds=0, xpBoost=200, cosmeticId="wpn_amber" },
            new StoreBundle { id="bundle_frost", displayName="Arctic Elite", subtitle="Frost Sentinel skin", currency=Currency.Diamonds, price=220, coins=0, diamonds=0, xpBoost=0, cosmeticId="skin_arctic" },
            new StoreBundle { id="bundle_booyah", displayName="Booyah Royale", subtitle="Apex Vanguard + Booyah Roar", currency=Currency.Diamonds, price=1200, coins=5000, diamonds=0, xpBoost=500, cosmeticId="skin_gold" }
        };

        public static readonly MissionDef[] Missions = new MissionDef[]
        {
            new MissionDef { id="m_daily_drop", title="First Drop", description="Play 1 battle", metric="matches", target=1, coinReward=250, xpReward=100, diamondReward=5, daily=true },
            new MissionDef { id="m_daily_kills", title="Hot Drop", description="Get 3 eliminations", metric="kills", target=3, coinReward=400, xpReward=150, diamondReward=10, daily=true },
            new MissionDef { id="m_daily_top10", title="Survivor", description="Reach Top 10 once", metric="top10", target=1, coinReward=350, xpReward=120, diamondReward=8, daily=true },
            new MissionDef { id="m_weekly_booyah", title="Booyah!", description="Win 1 battle", metric="wins", target=1, coinReward=1500, xpReward=500, diamondReward=50, daily=false },
            new MissionDef { id="m_weekly_damage", title="Heavy Fire", description="Deal 2,500 damage", metric="damage", target=2500, coinReward=1200, xpReward=400, diamondReward=30, daily=false },
            new MissionDef { id="m_weekly_loot", title="Scavenger", description="Collect 25 loot items", metric="loot", target=25, coinReward=800, xpReward=300, diamondReward=20, daily=false }
        };

        public static readonly AchievementDef[] Achievements = new AchievementDef[]
        {
            new AchievementDef { id="a_first_blood", title="First Blood", description="Eliminate your first opponent", metric="kills", target=1, coinReward=300, diamondReward=10 },
            new AchievementDef { id="a_booyah", title="Champion", description="Win your first Booyah", metric="wins", target=1, coinReward=1500, diamondReward=60 },
            new AchievementDef { id="a_veteran", title="Veteran", description="Play 10 matches", metric="matches", target=10, coinReward=1000, diamondReward=40 },
            new AchievementDef { id="a_sharpshooter", title="Sharpshooter", description="Get 25 eliminations", metric="kills", target=25, coinReward=2000, diamondReward=80 },
            new AchievementDef { id="a_untouchable", title="Untouchable", description="Win 5 battles", metric="wins", target=5, coinReward=5000, diamondReward=200 },
            new AchievementDef { id="a_collector", title="Collector", description="Collect 100 loot items", metric="loot", target=100, coinReward=1500, diamondReward=50 }
        };

        public static CosmeticItem GetCosmetic(string id)
        {
            for (int i = 0; i < Cosmetics.Length; i++)
                if (Cosmetics[i].id == id) return Cosmetics[i];
            return null;
        }

        public static CosmeticItem[] GetByCategory(CosmeticCategory category)
        {
            List<CosmeticItem> list = new List<CosmeticItem>();
            for (int i = 0; i < Cosmetics.Length; i++)
                if (Cosmetics[i].category == category) list.Add(Cosmetics[i]);
            return list.ToArray();
        }

        public static StoreBundle GetBundle(string id)
        {
            for (int i = 0; i < Bundles.Length; i++)
                if (Bundles[i].id == id) return Bundles[i];
            return null;
        }

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return new Color(0.72f, 0.76f, 0.80f);
                case Rarity.Rare: return new Color(0.28f, 0.62f, 0.96f);
                case Rarity.Epic: return new Color(0.68f, 0.40f, 0.96f);
                case Rarity.Legendary: return new Color(0.98f, 0.62f, 0.16f);
                default: return new Color(0.98f, 0.30f, 0.38f);
            }
        }
    }
}
