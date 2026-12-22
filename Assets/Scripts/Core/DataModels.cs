using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    // ------------------------------------------------------------------ enums
    public enum WeaponKind { Rifle = 0, Shotgun = 1, Sniper = 2, SMG = 3, Pistol = 4, LMG = 5, DMR = 6, Melee = 7 }

    public enum MapId { Greenland = 0, DesertStorm = 1, Snowfall = 2 }

    public enum GameMode { BattleRoyale = 0, Practice = 1 }

    public enum BotSkill { Rookie = 0, Skilled = 1, Pro = 2 }

    public enum ItemKind
    {
        WeaponRifle, WeaponSMG, WeaponShotgun, WeaponSniper, WeaponDMR, WeaponLMG, WeaponPistol,
        Ammo, Medkit, Bandage, Grenade,
        ArmorLv2, ArmorLv3, HelmetLv2, HelmetLv3,
        BackpackLv2, BackpackLv3,
        Scope2x, Scope4x, Grip, ExtendedMag, Stock,
        Coin
    }

    /// <summary>Layer indices shared by code + TagManager.asset (keep in sync).</summary>
    public static class Layers
    {
        public const int Player = 8;
        public const int Enemy = 9;
        public const int Vehicle = 10;
        public const int Loot = 11;
        public const int Ground = 12;
        public const int Building = 13;
        public const int Tree = 14;
        public const int Prop = 15;

        public static int Mask(params int[] layers)
        {
            int m = 0;
            foreach (int l in layers) m |= (1 << l);
            return m;
        }

        public static int CombatMask => Mask(Player, Enemy, Vehicle, Building, Prop, Ground, Tree);
        public static int WorldMask => Mask(Ground, Building, Tree, Prop, Vehicle);
    }

    /// <summary>Runtime session hand-off between scenes (lobby -> match).</summary>
    public static class Session
    {
        public static MapId Map = MapId.Greenland;
        public static GameMode Mode = GameMode.BattleRoyale;
        public static bool HeadphonesRecommended = true;
    }

    // ------------------------------------------------------------------ data
    [Serializable]
    public class WeaponDef
    {
        public string id;
        public string name;
        public int kind;             // WeaponKind
        public bool auto;
        public float damage;
        public float headshotMult;
        public float roundsPerMinute;
        public int magSize;
        public int reserveStart;
        public float reloadTime;     // seconds
        public float spreadHip;      // radians-ish cone
        public float spreadADS;
        public float recoil;         // multiplier
        public float range;          // metres
        public int pellets;
        public float zoom;           // ADS zoom multiplier
        public int price;            // coins in store (0 = loot only / starter)

        public WeaponKind Kind => (WeaponKind)kind;
        public float FireInterval => roundsPerMinute > 0f ? 60f / roundsPerMinute : 0.5f;
        public bool IsMelee => Kind == WeaponKind.Melee;
    }

    [Serializable]
    public class WeaponSkinDef
    {
        public string id; public string name; public int price; public int currency; // 0 coins, 1 diamonds
        public float colorR, colorG, colorB, metallic;
        public Color Color => new Color(colorR, colorG, colorB);
    }

    [Serializable]
    public class OutfitDef
    {
        public string id; public string name; public int price; public int currency;
        public float shirtR, shirtG, shirtB, pantsR, pantsG, pantsB;
        public int mask; // 0 none, 1 kitsune fox, 2 ghost visor, 3 cyclone helmet
        public Color Shirt => new Color(shirtR, shirtG, shirtB);
        public Color Pants => new Color(pantsR, pantsG, pantsB);
    }

    [Serializable]
    public class EmoteDef { public string id; public string name; public int price; public int currency; }

    [Serializable]
    public class DiamondPackDef { public string id; public int diamonds; public float priceUsd; public string tag; }

    [Serializable]
    public class CoinPackDef { public string id; public int coins; public int diamondCost; }

    [Serializable]
    public class MatchResultData
    {
        public string date;
        public int map;          // MapId
        public int placement;    // 1 = winner
        public int totalPlayers;
        public int kills;
        public int damage;
        public int coinsEarned;
        public int xpEarned;
        public bool won;
    }

    [Serializable]
    public class MissionState
    {
        public string id;
        public string title;
        public string description;
        public int goal;
        public int progress;
        public int rewardCoins;
        public int rewardXp;
        public bool claimed;
        public bool Done => progress >= goal;
    }

    [Serializable]
    public class AchievementDef
    {
        public string id; public string title; public string description; public int rewardCoins;
    }
}
