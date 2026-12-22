using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Audio;
using IronHorizon.Combat;
using IronHorizon.Core;
using IronHorizon.Player;
using IronHorizon.Progression;
using IronHorizon.UI;
using IronHorizon.AI;

namespace IronHorizon.World
{
    public class KillFeedEntry
    {
        public string Killer;
        public string Victim;
        public string Weapon;
        public float Timestamp;
    }

    public class MatchResultData
    {
        public int Placement;
        public int Kills;
        public float Damage;
        public float SurvivalSeconds;
        public bool Booyah;
        public GameMode Mode;
        public MapId Map;
        public int AliveAtEnd;
        public RewardSubmission Rewards;
    }

    /// <summary>Central battle royale orchestrator: 50 combatants, drops, deaths, zone, kill feed and Booyah.</summary>
    public class MatchManager : MonoSingleton<MatchManager>
    {
        public GameMode Mode = GameMode.OfflineBattleRoyale;
        public MapId CurrentMap = MapId.Greenland;
        public WorldContext World { get; private set; }
        public SafeZone Zone { get; private set; }
        public LootSpawner Loot { get; private set; }
        public AirplaneDrop Plane { get; private set; }
        public PlayerController Player { get; private set; }
        public List<BotController> Bots { get; private set; } = new List<BotController>();
        public Vehicle[] Vehicles { get; private set; } = new Vehicle[0];
        public PlayerCamera PlayerCamera { get; private set; }
        public TouchInput TouchControls { get; private set; }
        public BattleHUD HUD { get; private set; }
        public int AliveCount { get; private set; }
        public int TotalCombatants { get; private set; }
        public MatchPhase Phase { get; private set; } = MatchPhase.Loading;
        public MatchResultData Result { get; private set; }
        public List<KillFeedEntry> KillFeed { get; private set; } = new List<KillFeedEntry>();
        public float MatchTime { get; private set; }
        public int PlayerKills { get { return _playerKillCount; } }
        public bool IsPaused { get; private set; }

        public event Action<KillFeedEntry> OnKillFeed;
        public event Action<int> OnAliveChanged;
        public event Action<MatchResultData> OnMatchEnded;

        private float _playerZoneTimer;
        private float _botZoneTimer;
        private float _respawnTimer;
        private int _playerKillCount;
        private System.Random _rng;
        private GameObject _combatantsRoot;

        public static MatchManager Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("MatchManager");
            return go.AddComponent<MatchManager>();
        }

        public void StartMatch(GameMode mode, MapId mapId)
        {
            Mode = mode;
            CurrentMap = mapId;
            _rng = new System.Random((int)(DateTime.UtcNow.Ticks & 0x7fffffff));
            CombatEffects.Ensure();
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.PlayMusic();

            PerformanceMonitor perf = ServiceLocator.Get<PerformanceMonitor>();
            QualityTier quality = perf != null ? perf.CurrentTier : QualityTier.Medium;
            MapDefinition map = MapDatabase.Get(mapId);
            World = WorldBuilder.Build(map, quality);

            Zone = PrefabFactory.Instantiate("SafeZone", Vector3.zero, Quaternion.identity, transform).GetOrAdd<SafeZone>();
            Zone.Initialize(map.HalfSize, mode == GameMode.Practice);

            Loot = gameObject.AddComponent<LootSpawner>();
            Loot.Populate(World, Mathf.RoundToInt(map.lootCount * (quality == QualityTier.Low ? 0.65f : 1f)), _rng);

            _combatantsRoot = new GameObject("Combatants");
            Vehicles = VehicleSpawner.SpawnAll(World, _combatantsRoot.transform, map.vehicleCount, _rng);

            Plane = PrefabFactory.Instantiate("Airplane", Vector3.zero, Quaternion.identity, transform).GetOrAdd<AirplaneDrop>();
            Plane.StartFlight(map, _rng);
            Plane.OnPlanePassed += () =>
            {
                if (Player != null && Player.Drop == DropState.InPlane)
                    Player.SkipToFreefall();
            };

            PlayerCamera = PlayerCamera.Ensure(transform);
            TouchControls = TouchInput.Ensure(transform);
            GameObject playerGo = PrefabFactory.Instantiate("Combatant", Vector3.zero, Quaternion.identity, _combatantsRoot.transform);
            playerGo.name = "Player";
            Player = playerGo.GetOrAdd<PlayerController>();
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile != null) PlayerCamera.Sensitivity = profile.Data.sensitivity;
            Player.Initialize(World, Loot, Vehicles, Plane, PlayerCamera, TouchControls);
            Player.Health.OnDeath += info => HandleDeath(Player.Health, info);
            Player.OnShotFired += (pos, id) => NotifyShotFired(pos, id);

            int botCount = mode == GameMode.Practice ? 24 : GameConstants.TotalCombatants - 1;
            for (int i = 0; i < botCount; i++)
            {
                GameObject botGo = PrefabFactory.Instantiate("Combatant", Vector3.zero, Quaternion.identity, _combatantsRoot.transform);
                botGo.name = "Bot_" + i;
                BotController bot = botGo.GetOrAdd<BotController>();
                bot.Initialize(i, World, Loot, Zone, Plane, Vehicles, Bots, Player, _rng);
                bot.Health.OnDeath += info => HandleDeath(bot.Health, info);
                bot.OnShotFired += (pos, id) => NotifyShotFired(pos, id);
                Bots.Add(bot);
            }

            TotalCombatants = botCount + 1;
            AliveCount = TotalCombatants;
            _playerKillCount = 0;
            Phase = MatchPhase.Plane;

            HUD = BattleHUD.Ensure(transform);
            HUD.Initialize(this);
            if (Mode == GameMode.OnlineBattleRoyale)
            {
                AuthoritativeClient auth = ServiceLocator.Get<AuthoritativeClient>();
                if (auth != null && auth.IsConnected)
                {
                    OnlineBridge bridge = OnlineBridge.Ensure(transform);
                    bridge.Initialize(this);
                }
            }
            if (OnAliveChanged != null) OnAliveChanged(AliveCount);
        }

        private void Update()
        {
            if (IsPaused || Result != null || World == null) return;
            MatchTime += Time.deltaTime;

            if (Player != null)
            {
                if (Player.Drop == DropState.Freefall) Phase = MatchPhase.Freefall;
                else if (Player.Drop == DropState.Parachute) Phase = MatchPhase.Parachute;
                else if (Player.Drop == DropState.Grounded)
                {
                    Phase = Zone.IsShrinking ? MatchPhase.ZoneShrinking : MatchPhase.Ground;
                    if (Mode != GameMode.Practice && Zone.IsOutside(Player.transform.position))
                    {
                        _playerZoneTimer -= Time.deltaTime;
                        if (_playerZoneTimer <= 0f)
                        {
                            _playerZoneTimer = 0.5f;
                            Player.Health.ApplyDamage(new DamageInfo(Zone.DamageRate * 0.5f,
                                                                    DamageCause.Zone, "ZONE", "Blue Zone"));
                        }
                    }
                }

                if (Mode == GameMode.Practice && !Player.Health.IsAlive)
                {
                    _respawnTimer += Time.deltaTime;
                    if (_respawnTimer > 3f)
                    {
                        _respawnTimer = 0f;
                        RespawnPlayer();
                    }
                }
            }

            if (Mode != GameMode.Practice && Zone != null)
            {
                _botZoneTimer -= Time.deltaTime;
                if (_botZoneTimer <= 0f)
                {
                    _botZoneTimer = 0.5f;
                    for (int i = 0; i < Bots.Count; i++)
                    {
                        BotController b = Bots[i];
                        if (b != null && b.Health.IsAlive && Zone.IsOutside(b.transform.position))
                            b.Health.ApplyDamage(new DamageInfo(Zone.DamageRate * 0.5f,
                                                                DamageCause.Zone, "ZONE", "Blue Zone"));
                    }
                }
            }
        }

        private void RespawnPlayer()
        {
            if (Player == null || World == null) return;
            Player.Health.RestoreFull();
            Vector2 c = Zone != null ? Zone.Center : Vector2.zero;
            float r = Zone != null ? Mathf.Max(10f, Zone.Radius * 0.5f) : 30f;
            Vector3 p = BotBrain.SamplePointInCircle(c, r);
            p.y = World.SurfaceHeight(p.x, p.z) + 1.2f;
            Player.RespawnAt(p);
            HUD.ShowBanner("PRACTICE RESPAWN");
        }

        private void HandleDeath(HealthComponent victim, DamageInfo info)
        {
            if (victim == null || Result != null) return;
            AliveCount = Mathf.Max(0, AliveCount - 1);
            if (OnAliveChanged != null) OnAliveChanged(AliveCount);

            if (info != null && info.attackerId == "PLAYER") _playerKillCount++;

            string killerName = info == null || string.IsNullOrEmpty(info.attackerName) ? "Blue Zone" : info.attackerName;
            KillFeedEntry entry = new KillFeedEntry
            {
                Killer = killerName,
                Victim = victim.DisplayName,
                Weapon = info == null ? "ZONE" : (info.cause == DamageCause.Zone ? "ZONE" : info.cause.ToString().ToUpperInvariant()),
                Timestamp = Time.time
            };
            KillFeed.Insert(0, entry);
            if (KillFeed.Count > 6) KillFeed.RemoveRange(6, KillFeed.Count - 6);
            if (OnKillFeed != null) OnKillFeed(entry);

            bool playerDied = victim.EntityId == "PLAYER";
            if (playerDied && Mode != GameMode.Practice)
                FinishMatch(Mathf.Max(1, AliveCount + 1));
            else if (AliveCount <= 1 && Player != null && Player.Health.IsAlive && Mode != GameMode.Practice)
                FinishMatch(1);
        }

        private void FinishMatch(int placement)
        {
            Result = new MatchResultData
            {
                Placement = placement,
                Kills = _playerKillCount,
                Damage = Player != null ? Player.DamageDealt : 0f,
                SurvivalSeconds = MatchTime,
                Booyah = placement == 1,
                Mode = Mode,
                Map = CurrentMap,
                AliveAtEnd = AliveCount
            };

            RewardService rewards = ServiceLocator.Get<RewardService>();
            if (rewards != null)
                Result.Rewards = rewards.AwardMatch(Result.Placement, Result.Kills, Result.Damage,
                                                    Result.SurvivalSeconds, Mode, CurrentMap, false);

            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null)
            {
                audio.StopMusic();
                audio.StopAmbience();
                audio.SetEngine(0f, false);
                if (Result.Booyah) audio.Play2D(SoundId.Booyah, 0.9f);
            }
            if (Result.Booyah && Player != null && Player.Rig != null)
                Player.Rig.PlayEmote(EmoteId.Booyah, 8f);

            Phase = MatchPhase.Finished;
            if (HUD != null) HUD.ShowResults(Result);
            if (OnMatchEnded != null) OnMatchEnded(Result);
        }

        public void NotifyShotFired(Vector3 position, string shooterId)
        {
            for (int i = 0; i < Bots.Count; i++)
                if (Bots[i] != null && Bots[i].Health.IsAlive)
                    Bots[i].NotifyGunshot(position);
            if (HUD != null) HUD.AddGunshotPing(new Vector2(position.x, position.z));
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            if (HUD != null) HUD.SetPauseVisible(paused);
        }

        public void QuitToLobby()
        {
            Time.timeScale = 1f;
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) { audio.StopMusic(); audio.StopAmbience(); audio.SetEngine(0f, false); }
            SceneLoader.Instance.Load(GameConstants.SceneLobby, "RETURNING TO LOBBY...");
        }
    }
}
