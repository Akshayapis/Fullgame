using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Loads editable JSON configs from Resources/Config (weapons.json, skins.json,
    /// store.json). Falls back to built-in defaults so the game always runs even if
    /// a config file is missing/corrupt - designers can tune without recompiling.
    /// </summary>
    public static class Configs
    {
        public static List<WeaponDef> Weapons = new List<WeaponDef>();
        public static List<WeaponSkinDef> WeaponSkins = new List<WeaponSkinDef>();
        public static List<OutfitDef> Outfits = new List<OutfitDef>();
        public static List<EmoteDef> Emotes = new List<EmoteDef>();
        public static List<DiamondPackDef> DiamondPacks = new List<DiamondPackDef>();
        public static List<CoinPackDef> CoinPacks = new List<CoinPackDef>();
        public static bool Loaded { get; private set; }

        [Serializable] private class WeaponList { public WeaponDef[] weapons; }
        [Serializable] private class SkinFile { public WeaponSkinDef[] weaponSkins; public OutfitDef[] outfits; public EmoteDef[] emotes; }
        [Serializable] private class StoreFile { public DiamondPackDef[] diamondPacks; public CoinPackDef[] coinPacks; }

        public static void Load()
        {
            if (Loaded) return;
            Loaded = true;
            try
            {
                var wt = Resources.Load<TextAsset>("Config/weapons");
                if (wt != null)
                {
                    var w = JsonUtility.FromJson<WeaponList>(wt.text);
                    if (w != null && w.weapons != null && w.weapons.Length > 0) Weapons = new List<WeaponDef>(w.weapons);
                }
            }
            catch (Exception e) { Debug.LogWarning("[Configs] weapons.json: " + e.Message); }

            try
            {
                var st = Resources.Load<TextAsset>("Config/skins");
                if (st != null)
                {
                    var s = JsonUtility.FromJson<SkinFile>(st.text);
                    if (s != null)
                    {
                        if (s.weaponSkins != null && s.weaponSkins.Length > 0) WeaponSkins = new List<WeaponSkinDef>(s.weaponSkins);
                        if (s.outfits != null && s.outfits.Length > 0) Outfits = new List<OutfitDef>(s.outfits);
                        if (s.emotes != null && s.emotes.Length > 0) Emotes = new List<EmoteDef>(s.emotes);
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Configs] skins.json: " + e.Message); }

            try
            {
                var t = Resources.Load<TextAsset>("Config/store");
                if (t != null)
                {
                    var s = JsonUtility.FromJson<StoreFile>(t.text);
                    if (s != null)
                    {
                        if (s.diamondPacks != null) DiamondPacks = new List<DiamondPackDef>(s.diamondPacks);
                        if (s.coinPacks != null) CoinPacks = new List<CoinPackDef>(s.coinPacks);
                    }
                }
            }
            catch (Exception e) { Debug.LogWarning("[Configs] store.json: " + e.Message); }

            if (Weapons.Count == 0) Weapons = Defaults.Weapons();
            if (WeaponSkins.Count == 0) WeaponSkins = Defaults.WeaponSkins();
            if (Outfits.Count == 0) Outfits = Defaults.Outfits();
            if (Emotes.Count == 0) Emotes = Defaults.Emotes();
            if (DiamondPacks.Count == 0) DiamondPacks = Defaults.DiamondPacks();
            if (CoinPacks.Count == 0) CoinPacks = Defaults.CoinPacks();
        }

        public static WeaponDef Weapon(string id)
        {
            Load();
            foreach (var w in Weapons) if (w.id == id) return w;
            return Weapons.Count > 0 ? Weapons[0] : null;
        }

        public static WeaponDef WeaponByKind(WeaponKind kind, int variantSeed = 0)
        {
            Load();
            var list = new List<WeaponDef>();
            foreach (var w in Weapons) if (w.kind == (int)kind) list.Add(w);
            if (list.Count == 0) return Weapons.Count > 0 ? Weapons[0] : null;
            return list[Mathf.Abs(variantSeed) % list.Count];
        }

        public static WeaponSkinDef WeaponSkin(string id)
        {
            Load();
            foreach (var s in WeaponSkins) if (s.id == id) return s;
            return WeaponSkins.Count > 0 ? WeaponSkins[0] : null;
        }

        public static OutfitDef Outfit(string id)
        {
            Load();
            foreach (var o in Outfits) if (o.id == id) return o;
            return Outfits.Count > 0 ? Outfits[0] : null;
        }

        public static EmoteDef Emote(string id)
        {
            Load();
            foreach (var e in Emotes) if (e.id == id) return e;
            return Emotes.Count > 0 ? Emotes[0] : null;
        }

        private static class Defaults
        {
            public static List<WeaponDef> Weapons() => new List<WeaponDef>
            {
                new WeaponDef{id="vk416",name="VK-416 Assault Rifle",kind=0,auto=true,damage=14,headshotMult=2f,roundsPerMinute=600,magSize=30,reserveStart=90,reloadTime=2.2f,spreadHip=0.035f,spreadADS=0.008f,recoil=1f,range=260,pellets=1,zoom=1f,price=0},
                new WeaponDef{id="viper",name="Viper SMG",kind=3,auto=true,damage=10,headshotMult=1.8f,roundsPerMinute=850,magSize=35,reserveStart=140,reloadTime=1.8f,spreadHip=0.05f,spreadADS=0.02f,recoil=0.8f,range=150,pellets=1,zoom=1f,price=0},
                new WeaponDef{id="s9",name="S9 Scatter Shotgun",kind=1,auto=false,damage=11,headshotMult=1.5f,roundsPerMinute=70,magSize=6,reserveStart=30,reloadTime=3f,spreadHip=0.09f,spreadADS=0.05f,recoil=3.2f,range=70,pellets=8,zoom=1f,price=600},
                new WeaponDef{id="lr98",name="LR-98 Bolt Sniper",kind=2,auto=false,damage=95,headshotMult=2.4f,roundsPerMinute=38,magSize=5,reserveStart=25,reloadTime=3.4f,spreadHip=0.12f,spreadADS=0.001f,recoil=4.5f,range=500,pellets=1,zoom=6f,price=900},
                new WeaponDef{id="longbow",name="Longbow DMR",kind=6,auto=false,damage=42,headshotMult=2f,roundsPerMinute=220,magSize=15,reserveStart=60,reloadTime=2.4f,spreadHip=0.06f,spreadADS=0.004f,recoil=2f,range=380,pellets=1,zoom=3f,price=750},
                new WeaponDef{id="mg7",name="MG-7 Machine Gun",kind=5,auto=true,damage=12,headshotMult=1.8f,roundsPerMinute=700,magSize=75,reserveStart=150,reloadTime=4.5f,spreadHip=0.055f,spreadADS=0.018f,recoil=1.3f,range=220,pellets=1,zoom=1f,price=1000},
                new WeaponDef{id="p9",name="P9 Sidearm",kind=4,auto=false,damage=16,headshotMult=1.9f,roundsPerMinute=280,magSize=12,reserveStart=48,reloadTime=1.4f,spreadHip=0.04f,spreadADS=0.015f,recoil=0.9f,range=120,pellets=1,zoom=1f,price=0},
                new WeaponDef{id="knife",name="Combat Knife",kind=7,auto=false,damage=55,headshotMult=1f,roundsPerMinute=90,magSize=999,reserveStart=0,reloadTime=0f,spreadHip=0,spreadADS=0,recoil=0,range=2.2f,pellets=1,zoom=1f,price=0},
            };

            public static List<WeaponSkinDef> WeaponSkins() => new List<WeaponSkinDef>
            {
                new WeaponSkinDef{id="std",name="Standard",price=0,currency=0,colorR=0.16f,colorG=0.17f,colorB=0.18f,metallic=0.4f},
                new WeaponSkinDef{id="gold",name="24K Gold",price=300,currency=1,colorR=0.95f,colorG=0.72f,colorB=0.18f,metallic=0.9f},
                new WeaponSkinDef{id="neon",name="Neon Viper",price=450,currency=1,colorR=0.62f,colorG=0.2f,colorB=0.95f,metallic=0.6f},
                new WeaponSkinDef{id="lava",name="Lava Strike",price=250,currency=0,colorR=0.85f,colorG=0.25f,colorB=0.05f,metallic=0.3f},
                new WeaponSkinDef{id="arctic",name="Arctic Camo",price=200,currency=0,colorR=0.85f,colorG=0.9f,colorB=0.95f,metallic=0.2f},
                new WeaponSkinDef{id="shadow",name="Shadow Ops",price=380,currency=1,colorR=0.05f,colorG=0.05f,colorB=0.08f,metallic=0.7f},
            };

            public static List<OutfitDef> Outfits() => new List<OutfitDef>
            {
                new OutfitDef{id="default",name="Street Fighter",price=0,currency=0,shirtR=0.12f,shirtG=0.13f,shirtB=0.16f,pantsR=0.18f,pantsG=0.18f,pantsB=0.2f,mask=0},
                new OutfitDef{id="fox",name="Kitsune Fox",price=499,currency=1,shirtR=0.95f,shirtG=0.72f,shirtB=0.06f,pantsR=0.85f,pantsG=0.2f,pantsB=0.05f,mask=1},
                new OutfitDef{id="ghost",name="Ghost Recon",price=700,currency=1,shirtR=0.3f,shirtG=0.38f,shirtB=0.3f,pantsR=0.22f,pantsG=0.28f,pantsB=0.22f,mask=2},
                new OutfitDef{id="cyclone",name="Cyclone Rider",price=600,currency=0,shirtR=0.95f,shirtG=0.45f,shirtB=0.05f,pantsR=0.1f,pantsG=0.1f,pantsB=0.14f,mask=3},
            };

            public static List<EmoteDef> Emotes() => new List<EmoteDef>
            {
                new EmoteDef{id="wave",name="Wave",price=0,currency=0},
                new EmoteDef{id="dance",name="Victory Dance",price=150,currency=0},
                new EmoteDef{id="hero",name="Hero Pose",price=299,currency=1},
                new EmoteDef{id="spray",name="Spray Paint",price=199,currency=0},
            };

            public static List<DiamondPackDef> DiamondPacks() => new List<DiamondPackDef>
            {
                new DiamondPackDef{id="d100",diamonds=100,priceUsd=0.99f,tag="Starter"},
                new DiamondPackDef{id="d310",diamonds=310,priceUsd=2.99f,tag="Popular"},
                new DiamondPackDef{id="d1060",diamonds=1060,priceUsd=9.99f,tag="Best value"},
                new DiamondPackDef{id="d2180",diamonds=2180,priceUsd=19.99f,tag="Whale pack"},
            };

            public static List<CoinPackDef> CoinPacks() => new List<CoinPackDef>
            {
                new CoinPackDef{id="c500",coins=500,diamondCost=0},
                new CoinPackDef{id="c2000",coins=2000,diamondCost=80},
                new CoinPackDef{id="c10000",coins=10000,diamondCost=350},
            };
        }
    }
}
