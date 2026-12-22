using IronHorizon.Core;

namespace IronHorizon.Combat
{
    [System.Serializable]
    public class WeaponDefinition
    {
        public WeaponId id;
        public string displayName;
        public WeaponCategory category;
        public AmmoType ammoType;
        public float damage;
        public float fireRate;       // rounds per second
        public int magazineSize;
        public int startingReserve;
        public float reloadTime;
        public float spreadDegrees;  // hip-fire spread
        public float adsSpreadDegrees;
        public float recoilVertical;
        public float recoilHorizontal;
        public float range;
        public int pellets;
        public float adsFov;
        public SoundId fireSound;
        public float moveSpeedMultiplier;
        public bool automatic;
        public int rarityTier;       // 1 common .. 4 legendary
    }

    /// <summary>Balanced weapon roster shared by players and AI combatants.</summary>
    public static class WeaponDatabase
    {
        public static readonly WeaponDefinition[] All = new WeaponDefinition[]
        {
            new WeaponDefinition { id=WeaponId.VanguardAR, displayName="Vanguard AR", category=WeaponCategory.AssaultRifle, ammoType=AmmoType.Light,
                damage=26f, fireRate=9f, magazineSize=30, startingReserve=120, reloadTime=2.0f, spreadDegrees=1.8f, adsSpreadDegrees=0.55f,
                recoilVertical=0.75f, recoilHorizontal=0.28f, range=160f, pellets=1, adsFov=48f, fireSound=SoundId.GunAR, moveSpeedMultiplier=1f, automatic=true, rarityTier=2 },
            new WeaponDefinition { id=WeaponId.RaiderAR, displayName="Raider AR", category=WeaponCategory.AssaultRifle, ammoType=AmmoType.Heavy,
                damage=33f, fireRate=7.5f, magazineSize=30, startingReserve=120, reloadTime=2.3f, spreadDegrees=2.3f, adsSpreadDegrees=0.8f,
                recoilVertical=1.15f, recoilHorizontal=0.42f, range=155f, pellets=1, adsFov=48f, fireSound=SoundId.GunAR, moveSpeedMultiplier=0.96f, automatic=true, rarityTier=3 },
            new WeaponDefinition { id=WeaponId.SpectreSMG, displayName="Spectre SMG", category=WeaponCategory.SubmachineGun, ammoType=AmmoType.Pistol,
                damage=19f, fireRate=13f, magazineSize=32, startingReserve=160, reloadTime=1.5f, spreadDegrees=2.6f, adsSpreadDegrees=1.1f,
                recoilVertical=0.48f, recoilHorizontal=0.32f, range=85f, pellets=1, adsFov=52f, fireSound=SoundId.GunSMG, moveSpeedMultiplier=1.08f, automatic=true, rarityTier=2 },
            new WeaponDefinition { id=WeaponId.ViperSMG, displayName="Viper SMG", category=WeaponCategory.SubmachineGun, ammoType=AmmoType.Pistol,
                damage=16f, fireRate=15f, magazineSize=25, startingReserve=150, reloadTime=1.35f, spreadDegrees=3.1f, adsSpreadDegrees=1.4f,
                recoilVertical=0.4f, recoilHorizontal=0.36f, range=70f, pellets=1, adsFov=54f, fireSound=SoundId.GunSMG, moveSpeedMultiplier=1.1f, automatic=true, rarityTier=1 },
            new WeaponDefinition { id=WeaponId.LongbowSniper, displayName="Longbow .50", category=WeaponCategory.SniperRifle, ammoType=AmmoType.Magnum,
                damage=105f, fireRate=0.75f, magazineSize=5, startingReserve=30, reloadTime=3.1f, spreadDegrees=3.8f, adsSpreadDegrees=0.08f,
                recoilVertical=3.2f, recoilHorizontal=0.5f, range=320f, pellets=1, adsFov=22f, fireSound=SoundId.GunSniper, moveSpeedMultiplier=0.86f, automatic=false, rarityTier=4 },
            new WeaponDefinition { id=WeaponId.FalconSniper, displayName="Falcon 98", category=WeaponCategory.SniperRifle, ammoType=AmmoType.Magnum,
                damage=82f, fireRate=1.0f, magazineSize=5, startingReserve=35, reloadTime=2.7f, spreadDegrees=3.4f, adsSpreadDegrees=0.12f,
                recoilVertical=2.5f, recoilHorizontal=0.4f, range=280f, pellets=1, adsFov=26f, fireSound=SoundId.GunSniper, moveSpeedMultiplier=0.9f, automatic=false, rarityTier=3 },
            new WeaponDefinition { id=WeaponId.BreacherShotgun, displayName="Breacher 12G", category=WeaponCategory.Shotgun, ammoType=AmmoType.Shell,
                damage=16f, fireRate=1.35f, magazineSize=6, startingReserve=36, reloadTime=2.4f, spreadDegrees=7.5f, adsSpreadDegrees=5.2f,
                recoilVertical=2.4f, recoilHorizontal=0.7f, range=38f, pellets=8, adsFov=56f, fireSound=SoundId.GunShotgun, moveSpeedMultiplier=0.95f, automatic=false, rarityTier=2 },
            new WeaponDefinition { id=WeaponId.MarksmanDMR, displayName="Marksman DMR", category=WeaponCategory.Marksman, ammoType=AmmoType.Heavy,
                damage=48f, fireRate=3.2f, magazineSize=20, startingReserve=100, reloadTime=2.2f, spreadDegrees=1.5f, adsSpreadDegrees=0.25f,
                recoilVertical=1.5f, recoilHorizontal=0.3f, range=220f, pellets=1, adsFov=34f, fireSound=SoundId.GunAR, moveSpeedMultiplier=0.95f, automatic=false, rarityTier=3 },
            new WeaponDefinition { id=WeaponId.HavocLMG, displayName="Havoc LMG", category=WeaponCategory.LightMachineGun, ammoType=AmmoType.Light,
                damage=29f, fireRate=10f, magazineSize=75, startingReserve=225, reloadTime=4.2f, spreadDegrees=2.8f, adsSpreadDegrees=1.2f,
                recoilVertical=0.9f, recoilHorizontal=0.45f, range=145f, pellets=1, adsFov=46f, fireSound=SoundId.GunAR, moveSpeedMultiplier=0.82f, automatic=true, rarityTier=4 },
            new WeaponDefinition { id=WeaponId.SidearmP18, displayName="P18 Sidearm", category=WeaponCategory.Pistol, ammoType=AmmoType.Pistol,
                damage=22f, fireRate=5.5f, magazineSize=15, startingReserve=75, reloadTime=1.3f, spreadDegrees=2.0f, adsSpreadDegrees=0.9f,
                recoilVertical=0.6f, recoilHorizontal=0.22f, range=70f, pellets=1, adsFov=58f, fireSound=SoundId.GunPistol, moveSpeedMultiplier=1.12f, automatic=false, rarityTier=1 }
        };

        public static WeaponDefinition Get(WeaponId id)
        {
            return All[(int)id];
        }

        public static WeaponId RandomWeapon(System.Random rng, int maxTier = 4)
        {
            List<WeaponDefinition> candidates = new List<WeaponDefinition>();
            for (int i = 0; i < All.Length; i++)
                if (All[i].rarityTier <= maxTier) candidates.Add(All[i]);
            return candidates[rng.Next(candidates.Count)].id;
        }
    }
}
