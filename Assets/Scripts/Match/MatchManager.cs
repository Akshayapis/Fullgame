using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    public enum MatchPhase { Intro, Dropping, Battle, Ending, Finished }

    public struct ShotEvent { public Vector3 Pos; public float Time; }

    /// <summary>
    /// Owns a whole match: world generation, 49 bots + player, plane drop
    /// sequencing, loot/vehicle spawning, safe-zone pacing, kill feed, gunfire
    /// hearing, rewards (coins/XP/missions/achievements) and the Booyah finish.
    /// Practice mode: landed start, 10 bots that respawn, no zone pressure.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }
        public static List<Combatant> ActiveCombatants { get; private set; }

        public WorldData World { get; private set; }
        public SafeZone Zone { get; private set; }
        public bool ZoneActive => Zone != null && Zone.Active;
        public PlaneDrop Plane { get; private set; }
        public Combatant Player { get; private set; }
        public PlayerController PlayerCtrl { get; private set; }
        public MatchPhase Phase { get; private set; } = MatchPhase.Intro;
        public GameMode Mode { get; private set; }
        public MapId Map { get; private set; }
        public bool Paused { get; private set; }

        public int AliveCount { get; private set; }
        public int TotalFighters { get; private set; }
        public int PlayerPlacement { get; private set; }
        public List<VehicleController> Vehicles { get; private set; } = new List<VehicleController>();
        public List<LootPickup> Pickups { get; private set; } = new List<LootPickup>();
        public List<ShotEvent> RecentShots { get; private set; } = new List<ShotEvent>();
        public MatchResultData Result { get; private set; }
        public List<AchievementDef> NewAchievements { get; private set; } = new List<AchievementDef>();

        public event Action<int, int> AliveKillsChanged;                     // (alive, playerKills)
        public event Action<string, string, string, bool> KillFeed;          // (killer, victim, weapon, headshot)
        public event Action<string> PickupToast;
        public event Action<MatchResultData> MatchEnded;
        public event Action<string> Banner;                                  // centre banners: zone warnings etc

        private readonly List<EnemyAI> ais = new List<EnemyAI>();
        private readonly List<BotDrop> drops = new List<BotDrop>();
        private float matchTimer;
        private float zoneStartAt = 40f;
        private bool zoneStarted;
        private float scanTimer;
        private float endTimer = -1f;
        private bool resultsDelivered;
        private LootPickup nearestPickup;
        private VehicleController nearestVehicle;
        private bool playerDead;
        private int seed;

        private class BotDrop
        {
            public Combatant Cb;
            public EnemyAI Ai;
            public Vector3 Target;
            public float EjectProgress;
            public int Stage; // 0 ride, 1 fall, 2 chute, 3 landed
            public Vector3 Vel;
        }

        private static readonly string[] BotNames =
        {
            "ViperX", "ShadowFox", "RogueNine", "BlazeOps", "NightHawk", "GhostRider", "StormZ", "IronWolf",
            "NovaStrike", "CyberPunk99", "DeadShot", "SilentReaper", "VenomFang", "TitanPro", "ZeroCool", "DarkPhoenix",
            "SniperWolf", "RamboRaj", "HeadHunter", "LootLord", "ZoneRunner", "TurboTiger", "FrostByte", "CobraKai",
            "OmegaMax", "PixelPunk", "RageQuit", "StealthMode", "TankMaster", "UltraViolet", "WarMachine", "XenonX",
            "YetiSlayer", "ZombieJoe", "AlphaOmega", "ByteBandit", "CrimsonFox", "DeltaForce", "EchoOne", "FalconEye",
            "GrimReaper", "HunterX", "Inferno", "JetStream", "KillerBee", "LoneWolf", "MadMax99", "NitroNash",
            "OnyxKnight", "PhantomAce", "QuickDraw", "RaptorOne", "Sn1peR", "TurretFodder"
        };

        public void Setup(MapId map, GameMode mode)
        {
            Instance = this;
            Map = map;
            Mode = mode;
            seed = UnityEngine.Random.Range(1, int.MaxValue);
            var rng = new System.Random(seed);

            World = WorldGenerator.Generate(map, seed);
            ActiveCombatants = new List<Combatant>();

            // safe zone object
            var zoneGo = new GameObject("SafeZone");
            zoneGo.transform.SetParent(transform);
            Zone = zoneGo.AddComponent<SafeZone>();
            Zone.Init(World.PlayRadius);
            Zone.ShrinkStarted += () => { if (Banner != null) Banner.Invoke("SAFE ZONE SHRINKING!"); };
            Zone.PhaseWarning += () => { if (Banner != null) Banner.Invoke("ZONE SHRINKS SOON!"); };

            // loot pickups (contested pool)
            SpawnLootPickups(rng);
            // vehicles
            foreach (var vs in World.Vehicles)
                Vehicles.Add(VehicleController.Spawn(vs.Kind, vs.Pos + Vector3.up * 0.4f, vs.RotY, transform));

            var outfitPool = new List<OutfitDef>();
            outfitPool.Add(Configs.Outfit("default"));
            outfitPool.Add(Configs.Outfit("default"));
            outfitPool.Add(Configs.Outfit("fox"));
            outfitPool.Add(Configs.Outfit("ghost"));
            outfitPool.Add(Configs.Outfit("cyclone"));

            if (mode == GameMode.Practice)
            {
                SetupPractice(rng, outfitPool);
            }
            else
            {
                SetupBattleRoyale(rng, outfitPool);
            }

            TotalFighters = ActiveCombatants.Count;
            AliveCount = TotalFighters;
            Phase = mode == GameMode.Practice ? MatchPhase.Battle : MatchPhase.Dropping;
            matchTimer = 0f;
            NotifyAlive();
        }

        // ------------------------------------------------------------------ setup paths
        private void SetupBattleRoyale(System.Random rng, List<OutfitDef> outfitPool)
        {
            // plane route across the island
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            var perp = new Vector3(-dir.z, 0, dir.x);
            float offset = (float)rng.NextDouble() * 260f - 130f;
            Vector3 start = -dir * 700f + perp * offset + Vector3.up * 235f;
            Vector3 end = dir * 700f + perp * offset + Vector3.up * 235f;
            Plane = PlaneDrop.Spawn(start, end);
            Plane.StartEngineAudio();

            // player (seated in the plane until they jump)
            var pOutfit = Configs.Outfit(ProfileService.Profile.equippedOutfit);
            Player = ActorFactory.Create(ProfileService.Profile.playerName, true, Plane.SeatAnchor.position,
                Quaternion.identity, 0, pOutfit, 7, ProfileService.Profile.equippedWeaponSkin);
            ActiveCombatants.Add(Player);
            var pcc = Player.GetComponent<CharacterController>();
            if (pcc != null) pcc.enabled = false;
            Player.transform.SetParent(Plane.SeatAnchor);
            Player.transform.localPosition = Vector3.zero;
            Player.transform.localRotation = Quaternion.identity;
            PlayerCtrl = Player.gameObject.AddComponent<PlayerController>();
            PlayerCtrl.Match = this;
            PlayerCtrl.AttachToPlane(Plane);
            SubscribeCombatant(Player);

            // 49 bots
            for (int i = 0; i < 49; i++)
            {
                string name = BotNames[i % BotNames.Length] + (i >= BotNames.Length ? (i / BotNames.Length).ToString() : "");
                var outfit = outfitPool[rng.Next(outfitPool.Count)];
                float sx = (float)(rng.NextDouble() - 0.5) * 2.6f;
                float sz = (float)(rng.NextDouble() - 0.5) * 22f;
                var local = Plane.transform.TransformPoint(new Vector3(sx, -0.8f, sz));
                var bot = ActorFactory.Create(name, false, local, Quaternion.identity, i + 1, outfit,
                    rng.Next(int.MaxValue), RandomSkinId(rng));
                bot.transform.SetParent(Plane.transform);
                bot.transform.localPosition = new Vector3(sx, -0.8f, sz);
                bot.transform.localRotation = Quaternion.identity;
                var bcc = bot.GetComponent<CharacterController>();
                if (bcc != null) bcc.enabled = false;
                ActiveCombatants.Add(bot);
                SubscribeCombatant(bot);

                var ai = bot.gameObject.AddComponent<EnemyAI>();
                var skill = (BotSkill)(rng.Next(3) == 0 ? 0 : rng.Next(2) == 0 ? 1 : 2);
                Vector3 target = PickLandingTarget(rng);
                bool mayDrive = rng.NextDouble() < 0.14;
                ai.Init(bot, this, World, skill, target, mayDrive);
                ais.Add(ai);

                // eject when the plane passes (roughly) over the landing target
                float proj = ProjectOnRoute(target);
                float ejectAt = Mathf.Clamp01(proj + (float)(rng.NextDouble() - 0.5) * 0.12f);
                drops.Add(new BotDrop { Cb = bot, Ai = ai, Target = target, EjectProgress = ejectAt, Stage = 0 });
            }
        }

        private void SetupPractice(System.Random rng, List<OutfitDef> outfitPool)
        {
            // landed start near Neo Bay City edge with a starter rifle
            var spawnPos = new Vector3(60f, 0.2f, 40f);
            var pOutfit = Configs.Outfit(ProfileService.Profile.equippedOutfit);
            Player = ActorFactory.Create(ProfileService.Profile.playerName, true, spawnPos,
                Quaternion.Euler(0, 180f, 0), 0, pOutfit, 7, ProfileService.Profile.equippedWeaponSkin);
            ActiveCombatants.Add(Player);
            PlayerCtrl = Player.gameObject.AddComponent<PlayerController>();
            PlayerCtrl.Match = this;
            PlayerCtrl.SkipDrop();
            ActorFactory.GiveStarterGun(Player, "vk416");
            Player.Inv.Medkits += 3;
            Player.Inv.Bandages += 4;
            Player.Inv.Grenades += 2;
            Player.Inv.AddItem(ItemKind.ArmorLv3);
            Player.Inv.AddItem(ItemKind.HelmetLv2);
            SubscribeCombatant(Player);

            for (int i = 0; i < 9; i++)
            {
                var p = RandomGroundPoint(rng, 320f);
                string name = BotNames[i % BotNames.Length] + " [Bot]";
                var bot = ActorFactory.Create(name, false, p, Quaternion.identity, i + 1,
                    outfitPool[rng.Next(outfitPool.Count)], rng.Next(int.MaxValue), RandomSkinId(rng));
                ActiveCombatants.Add(bot);
                SubscribeCombatant(bot);
                ActorFactory.GiveStarterGun(bot, "vk416");
                bot.Inv.Medkits += 2;
                bot.Inv.AddItem(ItemKind.ArmorLv2);
                bot.Landed = true;
                var ai = bot.gameObject.AddComponent<EnemyAI>();
                var skill = (BotSkill)rng.Next(3);
                ai.Init(bot, this, World, skill, bot.transform.position, false);
                ai.OnLanded();
                ais.Add(ai);
                RespawnScheduler.Track(bot, this);
            }
            if (Banner != null) Banner.Invoke("PRACTICE MODE");
        }

        private string RandomSkinId(System.Random rng)
        {
            var skins = Configs.WeaponSkins;
            if (skins == null || skins.Count == 0) return "std";
            return skins[rng.Next(skins.Count)].id;
        }

        private Vector3 PickLandingTarget(System.Random rng)
        {
            // weighted POI choice so drops spread across the island
            var pois = World.Pois;
            if (pois.Count == 0) return Vector3.zero;
            POI chosen = pois[0];
            double roll = rng.NextDouble();
            if (roll < 0.30) chosen = FindPoi("Neo Bay City") ?? pois[0];
            else if (roll < 0.50) chosen = FindPoi("Container Port") ?? pois[rng.Next(pois.Count)];
            else if (roll < 0.64) chosen = FindPoi("Military Base") ?? pois[rng.Next(pois.Count)];
            else if (roll < 0.74) chosen = FindPoi("Warehouse District") ?? pois[rng.Next(pois.Count)];
            else if (roll < 0.84) chosen = FindPoi("Central School") ?? pois[rng.Next(pois.Count)];
            else chosen = pois[rng.Next(pois.Count)];
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = (float)rng.NextDouble() * chosen.Radius * 0.55f;
            return new Vector3(chosen.Center.x + Mathf.Cos(a) * r, 0, chosen.Center.z + Mathf.Sin(a) * r);
        }

        private POI FindPoi(string name)
        {
            foreach (var p in World.Pois) if (p.Name == name) return p;
            return null;
        }

        private float ProjectOnRoute(Vector3 worldPos)
        {
            if (Plane == null) return 0.5f;
            Vector3 axis = (Plane.EndPos - Plane.StartPos);
            float len = axis.magnitude;
            if (len < 0.01f) return 0.5f;
            axis.Normalize();
            float along = Vector3.Dot(worldPos - Plane.StartPos, axis);
            return Mathf.Clamp01(along / len);
        }

        private Vector3 RandomGroundPoint(System.Random rng, float radius)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = (float)rng.NextDouble() * radius;
            float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
            return new Vector3(x, WorldGenerator.GroundHeight(x, z) + 0.3f, z);
        }

        // ------------------------------------------------------------------ loot spawns
        private void SpawnLootPickups(System.Random rng)
        {
            var points = new List<Vector3>(World.LootPoints);
            // shuffle
            for (int i = points.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (points[i], points[j]) = (points[j], points[i]);
            }
            int count = Mode == GameMode.Practice ? 130 : 240;
            count = Mathf.Min(count, points.Count);
            for (int i = 0; i < count; i++)
            {
                var (kind, weaponId) = RandomLootKind(rng);
                var p = points[i];
                var pickup = LootPickup.Spawn(kind, weaponId, p, transform);
                Pickups.Add(pickup);
            }
        }

        private (ItemKind, string) RandomLootKind(System.Random rng)
        {
            double r = rng.NextDouble();
            if (r < 0.34)
            {
                // weapons
                var table = new[]
                {
                    (ItemKind.WeaponRifle, 0.34), (ItemKind.WeaponSMG, 0.18), (ItemKind.WeaponShotgun, 0.14),
                    (ItemKind.WeaponSniper, 0.08), (ItemKind.WeaponDMR, 0.10), (ItemKind.WeaponLMG, 0.08),
                    (ItemKind.WeaponPistol, 0.08),
                };
                double acc = 0; double pick = rng.NextDouble();
                foreach (var (k, w) in table)
                {
                    acc += w;
                    if (pick <= acc)
                    {
                        var def = Configs.WeaponByKind(KindOf(k), rng.Next(int.MaxValue));
                        return (k, def.id);
                    }
                }
                return (ItemKind.WeaponRifle, "vk416");
            }
            if (r < 0.48) return (ItemKind.Ammo, null);
            if (r < 0.58) return (rng.NextDouble() < 0.45 ? ItemKind.Medkit : ItemKind.Bandage, null);
            if (r < 0.65) return (ItemKind.Grenade, null);
            if (r < 0.73) return (rng.NextDouble() < 0.5 ? ItemKind.ArmorLv2 : ItemKind.ArmorLv3, null);
            if (r < 0.81) return (rng.NextDouble() < 0.5 ? ItemKind.HelmetLv2 : ItemKind.HelmetLv3, null);
            if (r < 0.88) return (rng.NextDouble() < 0.5 ? ItemKind.BackpackLv2 : ItemKind.BackpackLv3, null);
            if (r < 0.96)
            {
                var atts = new[] { ItemKind.Scope2x, ItemKind.Scope4x, ItemKind.Grip, ItemKind.ExtendedMag, ItemKind.Stock };
                return (atts[rng.Next(atts.Length)], null);
            }
            return (ItemKind.Coin, null);
        }

        private static WeaponKind KindOf(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.WeaponSMG: return WeaponKind.SMG;
                case ItemKind.WeaponShotgun: return WeaponKind.Shotgun;
                case ItemKind.WeaponSniper: return WeaponKind.Sniper;
                case ItemKind.WeaponDMR: return WeaponKind.DMR;
                case ItemKind.WeaponLMG: return WeaponKind.LMG;
                case ItemKind.WeaponPistol: return WeaponKind.Pistol;
                default: return WeaponKind.Rifle;
            }
        }

        public void SpawnDroppedWeapon(string weaponId, Vector3 pos)
        {
            var def = Configs.Weapon(weaponId);
            if (def == null) return;
            var pickup = LootPickup.Spawn(KindOfWeaponDef(def), weaponId, pos, transform);
            Pickups.Add(pickup);
        }

        private static ItemKind KindOfWeaponDef(WeaponDef def)
        {
            switch (def.Kind)
            {
                case WeaponKind.SMG: return ItemKind.WeaponSMG;
                case WeaponKind.Shotgun: return ItemKind.WeaponShotgun;
                case WeaponKind.Sniper: return ItemKind.WeaponSniper;
                case WeaponKind.DMR: return ItemKind.WeaponDMR;
                case WeaponKind.LMG: return ItemKind.WeaponLMG;
                case WeaponKind.Pistol: return ItemKind.WeaponPistol;
                default: return ItemKind.WeaponRifle;
            }
        }

        // ------------------------------------------------------------------ events wiring
        private void SubscribeCombatant(Combatant c)
        {
            c.Died += OnCombatantDied;
            c.Healed += healed =>
            {
                if (healed.IsPlayer && AudioManager.Instance != null)
                    AudioManager.Instance.Play(Sfx.Heal, 0.7f);
            };
            if (c.Weapons != null)
            {
                c.Weapons.Fired += () => OnGunFired(c);
                if (c.IsPlayer)
                {
                    c.Weapons.HitConfirmed += (head, killed) =>
                    {
                        if (AudioManager.Instance == null) return;
                        if (killed) AudioManager.Instance.Play(Sfx.KillConfirm, 0.9f);
                        else if (head) AudioManager.Instance.Play(Sfx.HeadshotTick, 0.9f);
                        else AudioManager.Instance.Play(Sfx.HitMarker, 0.8f);
                    };
                }
            }
        }

        private void OnGunFired(Combatant shooter)
        {
            if (shooter == null) return;
            RecentShots.Add(new ShotEvent { Pos = shooter.transform.position, Time = Time.time });
            // alert nearby bots (only bot shots alert other bots; player shots alert bots too)
            foreach (var ai in ais)
            {
                if (ai == null || ai.Self == null || ai.Self == shooter || !ai.Self.Alive) continue;
                float d = Vector3.Distance(ai.Self.transform.position, shooter.transform.position);
                if (d < 140f) ai.Alert(shooter.transform.position);
            }
        }

        private void OnCombatantDied(Combatant killer, Combatant victim, bool headshot, string weapon)
        {
            if (KillFeed != null)
                KillFeed.Invoke(killer != null ? killer.DisplayName : "ZONE", victim.DisplayName, weapon, headshot);

            AliveCount = CountAlive();
            NotifyAlive();

            // drop a loot pile where bots fall (not in practice - they respawn clean)
            if (Mode != GameMode.Practice && !victim.IsPlayer)
            {
                SpawnDeathLoot(victim);
            }

            if (victim.IsPlayer)
            {
                playerDead = true;
                PlayerPlacement = AliveCount + 1;
                if (Player != null) PlayerPlacement = Mathf.Max(1, AliveCount + 1);
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.PlayerDeath, 0.9f);
                Shake.AddTrauma(0.8f);
                if (PlayerCtrl != null) PlayerCtrl.ControlsLocked = true;
                endTimer = 3.2f;
                Phase = MatchPhase.Ending;
                if (Banner != null) Banner.Invoke("#" + PlayerPlacement + "  PLACED");
            }
            else if (Mode == GameMode.BattleRoyale && AliveCount <= 1 && Player != null && Player.Alive)
            {
                // BOOYAH!
                PlayerPlacement = 1;
                endTimer = 2.5f;
                Phase = MatchPhase.Ending;
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Booyah, 1f);
                if (Player.Model != null) Player.Model.PlayEmote(ProfileService.Profile.equippedEmote, 3.5f);
                if (Banner != null) Banner.Invoke("BOOYAH!");
            }
        }

        private void SpawnDeathLoot(Combatant victim)
        {
            var pos = victim.transform.position;
            var rng = new System.Random(victim.Id * 7919 + 13);
            var kinds = new[] { ItemKind.Medkit, ItemKind.Ammo, ItemKind.Coin };
            for (int i = 0; i < kinds.Length; i++)
            {
                var p = pos + new Vector3((float)(rng.NextDouble() - 0.5) * 2.4f, 0.3f, (float)(rng.NextDouble() - 0.5) * 2.4f);
                Pickups.Add(LootPickup.Spawn(kinds[i], null, p, transform));
            }
            var cur = victim.Weapons != null ? victim.Weapons.Current : null;
            if (cur != null && !cur.Def.IsMelee)
                Pickups.Add(LootPickup.Spawn(KindOfWeaponDef(cur.Def), cur.Def.id, pos + Vector3.up * 0.4f, transform));
        }

        private int CountAlive()
        {
            int n = 0;
            foreach (var c in ActiveCombatants) if (c != null && c.Alive) n++;
            return n;
        }

        private void NotifyAlive()
        {
            if (AliveKillsChanged != null)
                AliveKillsChanged.Invoke(AliveCount, Player != null ? Player.Kills : 0);
        }

        // ------------------------------------------------------------------ helpers for AI / HUD
        public VehicleController NearestFreeVehicle(Vector3 pos, float maxDist)
        {
            VehicleController best = null;
            float bd = maxDist;
            foreach (var v in Vehicles)
            {
                if (v == null || v.Occupied || v.Destroyed) continue;
                float d = Vector3.Distance(pos, v.transform.position);
                if (d < bd) { bd = d; best = v; }
            }
            return best;
        }

        public void ConsumePickupNear(Vector3 pos, float radius)
        {
            LootPickup best = null;
            float bd = radius;
            foreach (var p in Pickups)
            {
                if (p == null || p.Taken) continue;
                float d = Vector3.Distance(pos, p.transform.position);
                if (d < bd) { bd = d; best = p; }
            }
            if (best != null) best.SilentTake();
        }

        public void OnPlayerLanded()
        {
            if (Phase == MatchPhase.Dropping) Phase = MatchPhase.Battle;
            if (TouchBannerReady()) { /* HUD reads phase via events */ }
        }

        private bool TouchBannerReady() => true;

        // ------------------------------------------------------------------ interact (touch context button / E)
        public void OnInteractPressed()
        {
            if (Player == null || !Player.Alive) return;
            if (Player.InVehicle != null)
            {
                var v = Player.InVehicle;
                v.ExitVehicle();
                if (PlayerCtrl != null) PlayerCtrl.OnVehicleExited();
                return;
            }
            if (PlayerCtrl == null || PlayerCtrl.Phase != DropPhase.Landed) return;

            // pickup first if close
            if (nearestPickup != null && !nearestPickup.Taken)
            {
                string desc = nearestPickup.TryApplyTo(Player);
                if (desc != null)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Pickup, 0.8f);
                    if (PickupToast != null) PickupToast.Invoke(desc);
                    ProfileService.AddMissionProgress("pickups", 1);
                    return;
                }
            }
            if (nearestVehicle != null && !nearestVehicle.Occupied && !nearestVehicle.Destroyed)
            {
                if (nearestVehicle.TryEnter(Player))
                {
                    if (PlayerCtrl != null) PlayerCtrl.OnVehicleEntered(nearestVehicle);
                    if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.UiClick, 0.6f);
                }
            }
        }

        private void ScanInteract()
        {
            nearestPickup = null;
            nearestVehicle = null;
            if (Player == null || !Player.Alive || PlayerCtrl == null) return;

            if (Player.InVehicle != null)
            {
                PlayerCtrl.Touch?.SetContext("EXIT VEHICLE", true);
                return;
            }
            if (PlayerCtrl.Phase != DropPhase.Landed) return; // drop phases own the context button

            float bd = 3.4f;
            foreach (var p in Pickups)
            {
                if (p == null || p.Taken) continue;
                float d = Vector3.Distance(Player.transform.position, p.transform.position);
                if (d < bd) { bd = d; nearestPickup = p; }
            }
            if (nearestPickup != null)
            {
                PlayerCtrl.Touch?.SetContext("PICK UP\n" + nearestPickup.Label, true);
                return;
            }

            float vd = 4.2f;
            foreach (var v in Vehicles)
            {
                if (v == null || v.Occupied || v.Destroyed) continue;
                float d = Vector3.Distance(Player.transform.position, v.transform.position);
                if (d < vd) { vd = d; nearestVehicle = v; }
            }
            if (nearestVehicle != null)
            {
                PlayerCtrl.Touch?.SetContext("ENTER " + nearestVehicle.Kind.ToString().ToUpper(), true);
                return;
            }
            PlayerCtrl.Touch?.SetContext("", false);
        }

        public string CurrentInteractLabel { get; private set; }

        // ------------------------------------------------------------------ pause
        public void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (PlayerCtrl != null) PlayerCtrl.ControlsLocked = paused;
        }

        // ------------------------------------------------------------------ main loop
        private void Update()
        {
            float dt = Time.deltaTime;
            matchTimer += dt;

            // prune old shot events
            for (int i = RecentShots.Count - 1; i >= 0; i--)
                if (Time.time - RecentShots[i].Time > 5f) RecentShots.RemoveAt(i);

            if (Mode == GameMode.BattleRoyale)
            {
                UpdateDrops(dt);

                if (!zoneStarted && matchTimer > zoneStartAt)
                {
                    zoneStarted = true;
                    Zone.Begin();
                    if (Banner != null) Banner.Invoke("SAFE ZONE ACTIVE");
                }
                if (Zone != null) Zone.Tick(dt, ActiveCombatants);

                // player never jumped? eject them when the plane leaves
                if (Plane != null && PlayerCtrl != null && PlayerCtrl.Phase == DropPhase.RidingPlane && Plane.Progress01 > 0.97f)
                    PlayerCtrl.Eject();
            }
            else
            {
                // practice: bots managed by AI + respawn scheduler
                UpdatePracticeRespawns();
            }

            // bots think/move
            foreach (var ai in ais)
            {
                if (ai != null && ai.Self != null && ai.Self.Alive) ai.UpdateAI(dt);
            }

            // interact scan throttled
            scanTimer -= dt;
            if (scanTimer <= 0f)
            {
                scanTimer = 0.15f;
                ScanInteract();
            }

            if (endTimer > 0f)
            {
                endTimer -= dt;
                if (endTimer <= 0f) FinishMatch();
            }
        }

        private void UpdatePracticeRespawns()
        {
            // handled by RespawnScheduler coroutine-free timer list in this manager via Track calls
            RespawnScheduler.Tick(this);
        }

        private void UpdateDrops(float dt)
        {
            if (Plane == null) return;
            foreach (var d in drops)
            {
                if (d.Cb == null || !d.Cb.Alive) continue;
                if (d.Stage == 0)
                {
                    if (Plane.Progress01 >= d.EjectProgress)
                    {
                        d.Stage = 1;
                        d.Cb.transform.SetParent(null);
                        d.Vel = Plane.Velocity;
                        var cc = d.Cb.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;
                        if (d.Cb.Model != null) d.Cb.Model.SetPose(CharacterModel.Pose.Skydiving);
                    }
                    continue;
                }
                if (d.Stage == 3) continue;

                Vector3 pos = d.Cb.transform.position;
                float groundY = GroundYAt(pos);
                float alt = pos.y - groundY;
                Vector3 toTarget = d.Target - pos;
                toTarget.y = 0f;
                float xzDist = toTarget.magnitude;
                Vector3 desiredDir = xzDist > 0.01f ? toTarget.normalized : Vector3.zero;

                if (d.Stage == 1)
                {
                    // freefall: steer hard toward target
                    Vector3 desired = desiredDir * 16f;
                    d.Vel.x = Mathf.Lerp(d.Vel.x, desired.x, dt * 1.5f);
                    d.Vel.z = Mathf.Lerp(d.Vel.z, desired.z, dt * 1.5f);
                    d.Vel.y = Mathf.Lerp(d.Vel.y, -48f, dt * 1.6f);
                    if (alt < 125f || xzDist < 40f)
                    {
                        d.Stage = 2;
                        if (d.Cb.Model != null) d.Cb.Model.SetPose(CharacterModel.Pose.Parachuting);
                    }
                }
                else // chute
                {
                    Vector3 desired = desiredDir * 6.5f;
                    d.Vel.x = Mathf.Lerp(d.Vel.x, desired.x, dt * 1.8f);
                    d.Vel.z = Mathf.Lerp(d.Vel.z, desired.z, dt * 1.8f);
                    d.Vel.y = Mathf.Lerp(d.Vel.y, alt < 8f ? -2.8f : -6.8f, dt * 2.5f);
                }

                pos += d.Vel * dt;
                d.Cb.transform.position = pos;
                if (d.Vel.sqrMagnitude > 1f)
                {
                    float yaw = Mathf.Atan2(d.Vel.x, d.Vel.z) * Mathf.Rad2Deg;
                    d.Cb.transform.rotation = Quaternion.Euler(0, yaw, 0);
                }
                if (d.Cb.Model != null)
                    d.Cb.Model.Animate(dt, 0.4f, false, 0f, false, false, false, false, -1f);

                if (alt <= 0.6f || pos.y <= groundY + 0.2f)
                {
                    d.Stage = 3;
                    d.Cb.transform.position = new Vector3(pos.x, GroundYAt(pos) + 0.05f, pos.z);
                    var cc = d.Cb.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = true;
                    d.Cb.Landed = true;
                    if (d.Cb.Model != null) d.Cb.Model.SetPose(CharacterModel.Pose.Normal);
                    d.Ai.OnLanded();
                    if (Vector3.Distance(pos, d.Cb.transform.position) < 1f && AudioManager.Instance != null)
                    {
                        float dp = Vector3.Distance(pos, Player != null ? Player.transform.position : pos);
                        if (dp < 60f) AudioManager.Instance.PlayAt(Sfx.LandThud, pos, 0.4f);
                    }
                }
            }
        }

        public float GroundYAt(Vector3 pos)
        {
            if (Physics.Raycast(pos + Vector3.up * 3f, Vector3.down, out var hit, 600f,
                    Layers.Mask(Layers.Ground, Layers.Building, Layers.Prop), QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return WorldGenerator.GroundHeight(pos.x, pos.z);
        }

        // ------------------------------------------------------------------ finish & rewards
        private void FinishMatch()
        {
            if (resultsDelivered) return;
            resultsDelivered = true;
            Phase = MatchPhase.Finished;

            bool won = Player != null && Player.Alive;
            int placement = won ? 1 : Mathf.Max(2, PlayerPlacement);
            int kills = Player != null ? Player.Kills : 0;
            int damage = Player != null ? Player.DamageDealt : 0;
            int headshots = Player != null ? Player.HeadshotKills : 0;
            int matchCoins = Player != null && Player.Inv != null ? Player.Inv.MatchCoins : 0;

            int placementCoinBonus = placement == 1 ? 300 : placement <= 5 ? 180 : placement <= 10 ? 120 : placement <= 25 ? 60 : 20;
            int placementXpBonus = placement == 1 ? 150 : placement <= 5 ? 80 : placement <= 10 ? 50 : 15;
            int survivalMinutes = Mathf.FloorToInt(matchTimer / 60f);

            int coins = 40 + kills * 30 + damage / 8 + placementCoinBonus + survivalMinutes * 8 + matchCoins;
            int xp = 40 + kills * 25 + damage / 25 + placementXpBonus + survivalMinutes * 5;

            if (Mode == GameMode.Practice)
            {
                coins = 10 + kills * 15;
                xp = 15 + kills * 10;
            }

            Economy.GrantCoins(coins, "match:" + Map + ":" + placement);
            if (headshots > 0) ProfileService.AddMissionProgress("headshots", headshots);
            int levels = ProfileService.AddXp(xp);

            Result = new MatchResultData
            {
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                map = (int)Map,
                placement = placement,
                totalPlayers = TotalFighters,
                kills = kills,
                damage = damage,
                coinsEarned = coins,
                xpEarned = xp,
                won = won
            };
            ProfileService.RecordMatch(Result);
            NewAchievements = ProfileService.CheckAchievements();
            _ = levels;

            if (MatchEnded != null) MatchEnded.Invoke(Result);
            if (Banner != null) Banner.Invoke(won ? "BOOYAH! WINNER!" : "#" + placement + " PLACED");
        }

        /// <summary>Fired by the HUD pause menu "Quit to Lobby" (practice quit also ends cleanly).</summary>
        public void AbandonMatch()
        {
            if (resultsDelivered) return;
            if (Player != null && Player.Alive && Mode == GameMode.BattleRoyale)
            {
                PlayerPlacement = AliveCount;
                playerDead = true;
                FinishMatch();
            }
            resultsDelivered = true;
        }

        private void OnDestroy()
        {
            RespawnScheduler.Clear(this);
            if (Instance == this)
            {
                Instance = null;
                ActiveCombatants = null;
            }
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ practice respawns
        internal static class RespawnScheduler
        {
            private static readonly List<(Combatant bot, MatchManager mm, float at)> pending =
                new List<(Combatant, MatchManager, float)>();

            public static void Track(Combatant bot, MatchManager mm)
            {
                bot.Died += (killer, victim, hs, weapon) =>
                {
                    pending.Add((victim, mm, Time.time + 4f));
                };
            }

            public static void Tick(MatchManager mm)
            {
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var (bot, m, at) = pending[i];
                    if (m != mm) continue;
                    if (bot == null) { pending.RemoveAt(i); continue; }
                    if (Time.time >= at)
                    {
                        pending.RemoveAt(i);
                        RespawnBot(bot, mm);
                    }
                }
            }

            private static void RespawnBot(Combatant bot, MatchManager mm)
            {
                if (mm == null || mm.World == null) return;
                var rng = new System.Random(Environment.TickCount);
                var pts = mm.World.LootPoints;
                Vector3 p = pts.Count > 0 ? pts[rng.Next(pts.Count)] : Vector3.zero;
                // fresh AI (old one stopped at death)
                var oldAi = bot.GetComponent<EnemyAI>();
                if (oldAi != null) UnityEngine.Object.Destroy(oldAi);
                var ai = bot.gameObject.AddComponent<EnemyAI>();
                bot.Respawn(p + Vector3.up * 0.5f);
                bot.Landed = true;
                // refill starter gear softly
                if (bot.Inv.Weapons.Count == 0) ActorFactory.GiveStarterGun(bot, "vk416");
                foreach (var w in bot.Inv.Weapons) { w.Reserve = Mathf.Max(w.Reserve, 60); if (w.AmmoInMag <= 0) w.AmmoInMag = w.EffectiveMagSize; }
                if (bot.Inv.Medkits == 0) bot.Inv.Medkits = 1;
                ai.Init(bot, mm, mm.World, (BotSkill)rng.Next(3), p, false);
                ai.OnLanded();
                if (!mm.ais.Contains(ai)) mm.ais.Add(ai);
                mm.AliveCount = mm.CountAlive();
                mm.NotifyAlive();
            }

            public static void Clear(MatchManager mm)
            {
                pending.RemoveAll(x => x.m == mm);
            }
        }
    }
}
