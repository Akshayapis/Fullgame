namespace IronHorizon.Core
{
    public enum GameMode
    {
        OfflineBattleRoyale = 0,
        Practice = 1,
        OnlineBattleRoyale = 2
    }

    public enum MapId
    {
        Greenland = 0,
        DesertStorm = 1,
        Snowfall = 2
    }

    public enum MatchPhase
    {
        Loading = 0,
        Plane = 1,
        Freefall = 2,
        Parachute = 3,
        Ground = 4,
        ZoneShrinking = 5,
        Finished = 6
    }

    public enum DropState
    {
        InPlane = 0,
        Freefall = 1,
        Parachute = 2,
        Grounded = 3
    }

    public enum WeaponCategory
    {
        AssaultRifle = 0,
        SubmachineGun = 1,
        SniperRifle = 2,
        Shotgun = 3,
        Marksman = 4,
        LightMachineGun = 5,
        Pistol = 6
    }

    public enum WeaponId
    {
        VanguardAR = 0,
        RaiderAR = 1,
        SpectreSMG = 2,
        ViperSMG = 3,
        LongbowSniper = 4,
        FalconSniper = 5,
        BreacherShotgun = 6,
        MarksmanDMR = 7,
        HavocLMG = 8,
        SidearmP18 = 9
    }

    public enum AmmoType
    {
        Light = 0,
        Heavy = 1,
        Shell = 2,
        Magnum = 3,
        Pistol = 4
    }

    public enum AttachmentType
    {
        RedDot = 0,
        Scope4x = 1,
        Scope8x = 2,
        Suppressor = 3,
        ExtendedMag = 4,
        VerticalGrip = 5,
        LaserSight = 6
    }

    public enum LootType
    {
        Weapon = 0,
        Ammo = 1,
        Medkit = 2,
        Bandage = 3,
        EnergyDrink = 4,
        Vest = 5,
        Helmet = 6,
        Backpack = 7,
        Attachment = 8,
        Grenade = 9
    }

    public enum ArmorLevel
    {
        None = 0,
        Level1 = 1,
        Level2 = 2,
        Level3 = 3
    }

    public enum GrenadeType
    {
        Frag = 0,
        Smoke = 1
    }

    public enum BotState
    {
        Drop = 0,
        Loot = 1,
        Explore = 2,
        Engage = 3,
        TakeCover = 4,
        Heal = 5,
        Rotate = 6,
        Drive = 7,
        Dead = 8
    }

    public enum Currency
    {
        Coins = 0,
        Diamonds = 1
    }

    public enum CosmeticCategory
    {
        CharacterSkin = 0,
        Outfit = 1,
        WeaponSkin = 2,
        Emote = 3
    }

    public enum EmoteId
    {
        None = 0,
        Wave = 1,
        VictoryDance = 2,
        Salute = 3,
        Taunt = 4,
        Booyah = 5
    }

    public enum QualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public enum VehicleType
    {
        Buggy = 0,
        Jeep = 1,
        Sedan = 2,
        Motorcycle = 3
    }

    public enum SoundId
    {
        GunAR = 0,
        GunSMG = 1,
        GunSniper = 2,
        GunShotgun = 3,
        GunPistol = 4,
        GunSuppressed = 5,
        Reload = 6,
        Footstep = 7,
        Explosion = 8,
        HitMarker = 9,
        Pickup = 10,
        UIClick = 11,
        VehicleEngine = 12,
        Parachute = 13,
        Wind = 14,
        ZoneWarning = 15,
        Booyah = 16,
        Music = 17
    }
}
