using System;
using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;
using IronHorizon.Player;
using IronHorizon.Progression;
using IronHorizon.World;

namespace IronHorizon.AI
{
    /// <summary>Autonomous bot combatant: drop, loot, explore, engage, cover, heal, rotate and drive.</summary>
    public class BotController : MonoBehaviour, IDriver
    {
        public string BotId { get; private set; }
        public string BotName { get; private set; }
        public HealthComponent Health { get; private set; }
        public Firearm Weapon { get; private set; }
        public CharacterRig Rig { get; private set; }
        public BotState State { get; private set; } = BotState.Drop;
        public DropState Drop { get; private set; } = DropState.InPlane;
        public int Kills { get; set; }
        public float DamageDealt { get; set; }
        public int SkillTier { get; set; } = 1;
        public event Action<Vector3, string> OnShotFired;
        public string DriverId { get { return BotId; } }
        public Transform DriverTransform { get { return transform; } }

        private CharacterController _cc;
        private WorldContext _world;
        private NavigationGrid _nav;
        private LootSpawner _loot;
        private SafeZone _zone;
        private AirplaneDrop _plane;
        private Vehicle[] _vehicles;
        private List<BotController> _bots;
        private PlayerController _player;
        private Vehicle _vehicle;
        private WeaponInstance _weapon;
        private int _medkits = 1;
        private float _dropThreshold;
        private float _verticalVelocity;
        private float _fallHeight;
        private float _perceptionTimer;
        private float _lastPerceptionTime;
        private float _stateTimer;
        private float _fireCooldown;
        private float _healTimer;
        private float _strafeSign = 1f;
        private int _index;
        private Vector3 _destination;
        private Vector3 _investigatePoint;
        private Vector3 _lastKnownEnemy;
        private List<Vector3> _path = new List<Vector3>();
        private int _pathIndex;
        private IDamageable _target;
        private Vector3 _targetVelocity;
        private Vector3 _lastTargetPos;
        private float _targetMemory;
        private HealthComponent _lastAttacker;
        private float _lastDamagedTime;
        private bool _dying;
        private float _deathTimer;
        private System.Random _rng;

        public static readonly string[] Names =
        {
            "Viper", "Ghost", "Kestrel", "Nomad", "Rook", "Falcon", "Cobra", "Titan", "Wraith", "Blaze",
            "Frost", "Hawk", "Ranger", "Reaper", "Echo", "Storm", "Wolf", "Shade", "Sable", "Ace",
            "Jinx", "Maverick", "Spartan", "Hunter", "Onyx", "Sierra", "Nova", "Atlas", "Zephyr", "Kraken",
            "Raven", "Dagger", "Bishop", "Apache", "Grit", "Cipher", "Vortex", "Saber", "Prism", "Comet",
            "Vanguard", "Phoenix", "Bulwark", "Striker", "Sentinel", "Outlaw", "Lynx", "Mako", "Banshee", "Orion"
        };

        public void Initialize(int index, WorldContext world, LootSpawner loot, SafeZone zone,
                               AirplaneDrop plane, Vehicle[] vehicles, List<BotController> bots,
                               PlayerController player, System.Random rng)
        {
            _index = index;
            _rng = rng;
            _world = world;
            _nav = world.Navigation;
            _loot = loot;
            _zone = zone;
            _plane = plane;
            _vehicles = vehicles;
            _bots = bots;
            _player = player;
            BotId = "BOT-" + index.ToString("00");
            BotName = Names[index % Names.Length] + "_" + (index + 10);
            SkillTier = 1 + (index % 3);
            _dropThreshold = 0.08f + (float)index / 50f * 0.72f + (float)(rng.NextDouble() - 0.5) * 0.05f;

            gameObject.layer = GameConstants.LayerBot;
            Health = gameObject.AddComponent<HealthComponent>();
            Health.Initialize(BotId, BotName);
            Health.OnDamaged += (info, amount) =>
            {
                _lastDamagedTime = Time.time;
                if (!string.IsNullOrEmpty(info.attackerId))
                {
                    HealthComponent attacker = FindCombatant(info.attackerId);
                    if (attacker != null) _lastAttacker = attacker;
                }
                if (info.amount > 12f && State != BotState.Engage && State != BotState.TakeCover && State != BotState.Drop)
                    SetState(BotState.TakeCover, 2.5f);
            };
            Health.OnDeath += info =>
            {
                if (_dying) return;
                _dying = true;
                _deathTimer = 3.5f;
                State = BotState.Dead;
                if (_vehicle != null) _vehicle.Exit(new Vector3(2.2f, 0, 0));
                _cc.enabled = false;
                if (_loot != null) _loot.SpawnDeathDrop(transform.position, _weapon, Health.Vest, Health.Helmet, _rng);
                if (_lastAttacker != null)
                {
                    BotController killerBot = _lastAttacker.GetComponent<BotController>();
                    if (killerBot != null) killerBot.Kills++;
                }
            };

            _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = GameConstants.PlayerHeight;
            _cc.radius = GameConstants.PlayerRadius;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.stepOffset = 0.55f;
            _cc.slopeLimit = 52f;

            string skinId = Catalog.Cosmetics[(index * 3) % 5].id;
            string outfitId = Catalog.Cosmetics[5 + (index % 3)].id;
            Rig = CharacterRig.Create(transform, false, skinId, outfitId, "wpn_matte");
            Rig.SetGear(Health.Vest, Health.Helmet, 0);

            Weapon = gameObject.AddComponent<Firearm>();
            Weapon.ownerId = BotId;
            Weapon.ownerName = BotName;
            Weapon.isPlayer = false;
            Weapon.aiAccuracyMultiplier = 2.6f - SkillTier * 0.35f;
            Weapon.fireOrigin = transform;
            Weapon.muzzle = Rig.WeaponProp;
            Weapon.OnShotFired += () =>
            {
                if (Rig != null) Rig.TriggerRecoil();
                if (OnShotFired != null) OnShotFired(transform.position, BotId);
            };
            Weapon.OnDealtDamage += info => DamageDealt += info.amount;
            _weapon = new WeaponInstance(WeaponDatabase.RandomWeapon(rng, 2));
            Weapon.Equip(_weapon);

            _perceptionTimer = (float)(rng.NextDouble() * 0.3f);
            _stateTimer = 1f;
            if (_plane != null) transform.position = _plane.GetJumpPoint((float)(rng.NextDouble() - 0.5) * 15f);
        }

        private void Update()
        {
            if (_dying)
            {
                _deathTimer -= Time.deltaTime;
                transform.Rotate(0f, 0f, 90f * Time.deltaTime);
                if (_deathTimer <= 0f) gameObject.SetActive(false);
                return;
            }
            if (Health == null || !Health.IsAlive || _world == null) return;
            if (State == BotState.Drop) { UpdateDrop(); return; }

            _stateTimer -= Time.deltaTime;
            _perceptionTimer -= Time.deltaTime;
            if (_perceptionTimer <= 0f)
            {
                _perceptionTimer = 0.28f + _index * 0.004f;
                UpdatePerception();
            }

            if (_zone != null && _zone.IsOutside(transform.position))
            {
                SetState(BotState.Rotate, 4f);
                _destination = BotBrain.SamplePointInCircle(_zone.Center, Mathf.Max(4f, _zone.Radius * 0.75f));
            }

            switch (State)
            {
                case BotState.Engage: UpdateEngage(); break;
                case BotState.TakeCover: UpdateTakeCover(); break;
                case BotState.Heal: UpdateHeal(); break;
                case BotState.Rotate: UpdateMoveTo(_destination, 7.5f); break;
                case BotState.Loot: UpdateLoot(); break;
                case BotState.Drive: UpdateDrive(); break;
                default: UpdateExplore(); break;
            }

            if (_vehicle == null)
            {
                _verticalVelocity = Mathf.Clamp(_verticalVelocity - GameConstants.Gravity * Time.deltaTime, -GameConstants.TerminalVelocity, 10f);
                _cc.Move(new Vector3(0f, _verticalVelocity * Time.deltaTime, 0f));
                if (_cc.isGrounded) _verticalVelocity = -1f;
                transform.position = Utilities.ClampToMap(transform.position, _world.Map.HalfSize - 6f);
            }
            Rig.Animate(_vehicle != null ? 0f : CurrentMoveSpeed(), State == BotState.Engage, false, false,
                        false, false, _vehicle != null, Time.deltaTime);
        }

        private void UpdateDrop()
        {
            if (_plane == null)
            {
                Drop = DropState.Grounded;
                State = BotState.Loot;
                return;
            }
            if (Drop == DropState.InPlane)
            {
                transform.position = _plane.GetJumpPoint((float)(_rng.NextDouble() - 0.5) * 12f);
                if (_plane.Progress >= _dropThreshold)
                {
                    Drop = DropState.Freefall;
                    _verticalVelocity = -3f;
                    _fallHeight = transform.position.y;
                }
                return;
            }
            if (Drop == DropState.Freefall)
            {
                _verticalVelocity = Mathf.Min(GameConstants.TerminalVelocity, _verticalVelocity + GameConstants.Gravity * Time.deltaTime);
                transform.position += Vector3.up * _verticalVelocity * Time.deltaTime;
                Rig.Animate(7f, false, false, false, true, false, false, Time.deltaTime);
                float groundY = _world.SurfaceHeight(transform.position.x, transform.position.z);
                if (transform.position.y - groundY < GameConstants.ParachuteOpenAltitude)
                {
                    Drop = DropState.Parachute;
                    Rig.SetParachute(true);
                }
                return;
            }
            if (Drop == DropState.Parachute)
            {
                transform.position += Vector3.up * -GameConstants.ParachuteDescentSpeed * Time.deltaTime;
                Rig.Animate(3f, false, false, false, false, true, false, Time.deltaTime);
                float groundY = _world.SurfaceHeight(transform.position.x, transform.position.z);
                if (transform.position.y - groundY < 1.5f)
                {
                    Drop = DropState.Grounded;
                    State = BotState.Loot;
                    _stateTimer = 4f;
                    Rig.SetParachute(false);
                    PickNewDestination();
                }
            }
        }

        private void UpdatePerception()
        {
            Vector3 eye = transform.position + Vector3.up * 1.5f;
            IDamageable best = null;
            float bestDist = 115f;

            if (_player != null && _player.Health != null && _player.Health.IsAlive &&
                _player.Drop == DropState.Grounded)
            {
                float d = Vector3.Distance(eye, _player.transform.position);
                if (d < bestDist && BotBrain.HasLineOfSight(eye, _player.transform.position + Vector3.up * 1.3f))
                {
                    best = _player.Health;
                    bestDist = d;
                }
            }

            if (_bots != null)
            {
                for (int i = 0; i < _bots.Count; i++)
                {
                    BotController other = _bots[i];
                    if (other == null || other == this || other._dying || other.Drop != DropState.Grounded ||
                        !other.Health.IsAlive) continue;
                    float d = Vector3.Distance(eye, other.transform.position);
                    if (d < bestDist && BotBrain.HasLineOfSight(eye, other.transform.position + Vector3.up * 1.3f))
                    {
                        best = other.Health;
                        bestDist = d;
                    }
                }
            }

            if (best != null)
            {
                _target = best;
                float elapsed = Mathf.Max(0.05f, Time.time - _lastPerceptionTime);
                _targetVelocity = (best.WorldPosition - _lastTargetPos) / elapsed;
                _lastTargetPos = best.WorldPosition;
                _lastPerceptionTime = Time.time;
                _lastKnownEnemy = best.WorldPosition;
                _targetMemory = 4f;
                if (State != BotState.TakeCover)
                    SetState(BotState.Engage, 2.5f);
            }
            else
            {
                _targetMemory -= 0.28f;
                if (_targetMemory <= 0f) _target = null;
                if (State == BotState.Engage && _target == null) SetState(BotState.Explore, 0f);
            }
        }

        private void UpdateEngage()
        {
            if (_target == null || !_target.IsAlive || _vehicle != null)
            {
                SetState(BotState.Explore, 0f);
                return;
            }
            if (Health.CurrentHealth < 38f && _medkits > 0)
            {
                SetState(BotState.Heal, 2.5f);
                return;
            }
            if (Time.time - _lastDamagedTime < 1.2f && Health.CurrentHealth < 65f)
            {
                Vector3 cover = BotBrain.FindCover(transform.position, _target.WorldPosition, _world.Structures.CoverPoints);
                if (cover != Vector3.zero) { _destination = cover; SetState(BotState.TakeCover, 2.2f); return; }
            }

            Vector3 aimPos = BotBrain.LeadTarget(transform.position, _target.WorldPosition + Vector3.up * 1.25f,
                                                 _targetVelocity, 220f);
            Vector3 dir = (aimPos - transform.position).normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z)),
                                                          220f * Time.deltaTime);

            float dist = Vector3.Distance(transform.position, _target.WorldPosition);
            if (dist > 55f) MoveTowards(_target.WorldPosition, GameConstants.RunSpeed * 0.85f);
            else if (dist < 10f) MoveTowards(transform.position - dir * 8f, GameConstants.WalkSpeed);
            else
            {
                Vector3 strafe = Vector3.Cross(Vector3.up, dir).normalized * _strafeSign;
                MoveTowards(transform.position + strafe * 5f, GameConstants.CrouchSpeed * 1.4f);
                if (_stateTimer <= 0f) { _strafeSign *= -1f; _stateTimer = 1.4f; }
            }

            if (Weapon != null && Weapon.CanFire() && _fireCooldown <= 0f)
            {
                float error = (2.5f + dist * 0.03f) / SkillTier;
                Vector3 noisyAim = aimPos + new Vector3(
                    (float)(_rng.NextDouble() - 0.5) * error,
                    (float)(_rng.NextDouble() - 0.5) * error,
                    (float)(_rng.NextDouble() - 0.5) * error);
                if (Weapon.TryFire(noisyAim, dist > 28f, 0.72f + SkillTier * 0.08f))
                    _fireCooldown = 0.12f + (float)_rng.NextDouble() * 0.22f / SkillTier;
            }
            if (_fireCooldown > 0f) _fireCooldown -= Time.deltaTime;
        }

        private void UpdateTakeCover()
        {
            if (_destination != Vector3.zero)
                MoveTowards(_destination, GameConstants.SprintSpeed * 0.85f);
            if (_target != null && _target.IsAlive && _stateTimer < 1f && Weapon != null && Weapon.CanFire())
            {
                Vector3 aim = _target.WorldPosition + Vector3.up * 1.25f;
                transform.rotation = Quaternion.LookRotation(new Vector3((aim - transform.position).x, 0f, (aim - transform.position).z));
                Weapon.TryFire(aim, true, 0.7f);
            }
            if (_stateTimer <= 0f) SetState(_target != null ? BotState.Engage : BotState.Explore, 0f);
        }

        private void UpdateHeal()
        {
            _healTimer += Time.deltaTime;
            if (_healTimer >= 2.2f)
            {
                if (_medkits > 0) { _medkits--; Health.Heal(60f); }
                _healTimer = 0f;
                SetState(BotState.Explore, 0f);
            }
        }

        private void UpdateLoot()
        {
            if (_stateTimer <= 0f)
            {
                LootItem targetLoot = FindUsefulLoot();
                if (targetLoot != null)
                {
                    _destination = targetLoot.transform.position;
                    _stateTimer = 5f;
                }
                else { SetState(BotState.Explore, 0f); return; }
            }
            Vector3 prev = transform.position;
            MoveTowards(_destination, GameConstants.RunSpeed);
            if (Vector3.Distance(transform.position, _destination) < 2.1f)
            {
                CollectNearbyLoot();
                _stateTimer = 0f;
            }
            else if (Vector3.Distance(prev, transform.position) < 0.02f)
                _stateTimer = 0f;
        }

        private void UpdateExplore()
        {
            if (_stateTimer <= 0f)
            {
                PickNewDestination();
                _stateTimer = 8f + (float)_rng.NextDouble() * 5f;
            }
            float distToDest = Vector3.Distance(transform.position, _destination);
            if (_zone != null && distToDest > 90f && _zone.IsShrinking)
                SetState(BotState.Rotate, 5f);
            else if (distToDest > 110f && TryFindVehicle())
                return;
            else UpdateMoveTo(_destination, GameConstants.RunSpeed);

            CollectNearbyLoot();
        }

        private void UpdateMoveTo(Vector3 target, float speed)
        {
            Vector3 step = target;
            if (_path != null && _path.Count > 0 && _pathIndex < _path.Count)
            {
                Vector3 wp = _path[_pathIndex];
                if (Vector3.Distance(transform.position, wp) < 7f) _pathIndex++;
                else if (Vector3.Distance(wp, target) < 60f) step = wp;
            }
            MoveTowards(step, speed);
        }

        private void UpdateDrive()
        {
            if (_vehicle == null || !_vehicle.IsAlive || Vector3.Distance(transform.position, _destination) < 14f ||
                (_target != null && Vector3.Distance(transform.position, _target.WorldPosition) < 55f))
            {
                if (_vehicle != null) _vehicle.Exit(new Vector3(2.2f, 0, 0));
                SetState(BotState.Explore, 0f);
                return;
            }
            Vector3 toDest = (_destination - transform.position).normalized;
            Vector3 vFwd = _vehicle.transform.forward;
            float steer = Vector3.SignedAngle(vFwd, toDest, Vector3.up) / 45f;
            _vehicle.SetAIInput(1f, Mathf.Clamp(steer, -1f, 1f), false);
        }

        private bool TryFindVehicle()
        {
            if (_vehicles == null || _vehicle != null) return false;
            Vehicle best = null;
            float bestDist = 14f;
            for (int i = 0; i < _vehicles.Length; i++)
            {
                Vehicle v = _vehicles[i];
                if (v == null || !v.IsAlive || v.Occupied) continue;
                float d = Vector3.Distance(transform.position, v.transform.position);
                if (d < bestDist) { bestDist = d; best = v; }
            }
            if (best == null || !best.TryEnter(this)) return false;
            SetState(BotState.Drive, 12f);
            return true;
        }

        private void CollectNearbyLoot()
        {
            if (_loot == null) return;
            List<LootItem> items = _loot.Items;
            int start = _index % Mathf.Max(1, items.Count);
            for (int k = 0; k < Mathf.Min(24, items.Count); k++)
            {
                LootItem item = items[(start + k) % items.Count];
                if (item == null || item.Collected) continue;
                if (Vector3.Distance(transform.position, item.transform.position) > 2.3f) continue;
                if (!WantsLoot(item)) continue;
                bool ok = false;
                switch (item.Type)
                {
                    case LootType.Weapon:
                        if (BotBrain.IsWeaponUpgrade(_weapon, item.Weapon))
                        {
                            _weapon = item.Weapon;
                            Weapon.Equip(_weapon);
                            ok = true;
                        }
                        break;
                    case LootType.Ammo:
                        Weapon.RefillReserve(item.Ammo, item.Amount);
                        ok = true;
                        break;
                    case LootType.Medkit:
                    case LootType.Bandage:
                        _medkits++;
                        ok = true;
                        break;
                    case LootType.Vest:
                        if (item.Armor > Health.Vest) { Health.EquipVest(item.Armor); Rig.SetGear(Health.Vest, Health.Helmet, 0); ok = true; }
                        break;
                    case LootType.Helmet:
                        if (item.Armor > Health.Helmet) { Health.EquipHelmet(item.Armor); Rig.SetGear(Health.Vest, Health.Helmet, 0); ok = true; }
                        break;
                    case LootType.Attachment:
                        if (_weapon.CanAddAttachment(item.Attachment)) { _weapon.AddAttachment(item.Attachment); ok = true; }
                        break;
                    case LootType.Grenade: ok = true; break;
                    case LootType.Backpack: ok = true; break;
                    case LootType.EnergyDrink: ok = true; break;
                }
                if (ok)
                {
                    item.Collected = true;
                    UnityEngine.Object.Destroy(item.gameObject);
                }
            }
        }

        private bool WantsLoot(LootItem item)
        {
            if (item.Type == LootType.Weapon) return BotBrain.IsWeaponUpgrade(_weapon, item.Weapon);
            if (item.Type == LootType.Vest) return item.Armor > Health.Vest;
            if (item.Type == LootType.Helmet) return item.Armor > Health.Helmet;
            return true;
        }

        private LootItem FindUsefulLoot()
        {
            if (_loot == null) return null;
            LootItem best = null;
            float bestScore = float.MaxValue;
            List<LootItem> items = _loot.Items;
            int stride = Mathf.Max(1, items.Count / 45);
            for (int i = 0; i < items.Count; i += stride)
            {
                LootItem item = items[i];
                if (item == null || item.Collected || !WantsLoot(item)) continue;
                float d = Vector3.Distance(transform.position, item.transform.position);
                if (d > 48f) continue;
                float score = d * (item.Type == LootType.Weapon ? 0.55f : 1f);
                if (score < bestScore) { bestScore = score; best = item; }
            }
            return best;
        }

        private void PickNewDestination()
        {
            if (_zone != null && _zone.IsOutside(transform.position))
                _destination = BotBrain.SamplePointInCircle(_zone.Center, Mathf.Max(5f, _zone.Radius * 0.72f));
            else if (_world.Map.pois.Length > 0 && _rng.NextDouble() < 0.65)
            {
                POIDef poi = _world.Map.pois[_rng.Next(_world.Map.pois.Length)];
                float a = (float)(_rng.NextDouble() * Math.PI * 2);
                float r = (float)(_rng.NextDouble() * poi.radius * 0.85);
                _destination = new Vector3(poi.x + Mathf.Cos(a) * r, 0f, poi.z + Mathf.Sin(a) * r);
            }
            else if (_world.RoadWaypoints.Count > 0)
                _destination = _world.RoadWaypoints[_rng.Next(_world.RoadWaypoints.Count)];
            else
                _destination = BotBrain.SamplePointInCircle(_zone != null ? _zone.Center : Vector2.zero,
                                                            _zone != null ? Mathf.Max(20f, _zone.Radius * 0.8f) : 120f);

            if (_nav != null)
            {
                _path = _nav.FindPath(transform.position, _destination, 180);
                _pathIndex = 0;
            }
        }

        private void MoveTowards(Vector3 target, float speed)
        {
            if (_vehicle != null) return;
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.25f) return;
            dir.Normalize();
            // Simple obstacle avoidance
            RaycastHit hit;
            if (Physics.Raycast(transform.position + Vector3.up, dir, out hit, 2.2f, GameConstants.VisionMask))
            {
                Vector3 left = Vector3.Cross(Vector3.up, dir).normalized;
                dir = (dir - left * Mathf.Sign(Vector3.Dot(hit.normal, left)) * 0.9f).normalized;
            }
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 320f * Time.deltaTime);
            _cc.Move(dir * speed * Time.deltaTime);
        }

        private void SetState(BotState state, float duration)
        {
            State = state;
            _stateTimer = duration;
        }

        private float CurrentMoveSpeed()
        {
            return _vehicle != null ? _vehicle.GetComponent<Rigidbody>().velocity.magnitude :
                   (_cc != null ? _cc.velocity.magnitude : 0f);
        }

        public void NotifyGunshot(Vector3 position)
        {
            if (_dying || State == BotState.Drop || State == BotState.Engage) return;
            if (Vector3.Distance(transform.position, position) < 60f)
            {
                _investigatePoint = position;
                if (State == BotState.Explore || State == BotState.Loot)
                {
                    _destination = position;
                    _stateTimer = 6f;
                }
            }
        }

        private HealthComponent FindCombatant(string id)
        {
            if (_player != null && _player.Health != null && _player.Health.EntityId == id) return _player.Health;
            if (_bots != null)
                for (int i = 0; i < _bots.Count; i++)
                    if (_bots[i] != null && _bots[i].Health != null && _bots[i].Health.EntityId == id)
                        return _bots[i].Health;
            return null;
        }

        public void OnEnterVehicle(Vehicle vehicle) { _vehicle = vehicle; _cc.enabled = false; Rig.SetWeaponVisible(false); }
        public void OnExitVehicle() { _vehicle = null; _cc.enabled = true; Rig.SetWeaponVisible(true); }
        public void GetVehicleInput(out float throttle, out float steer, out bool brake, out bool boost)
        {
            throttle = 0f; steer = 0f; brake = false; boost = false; // AI drives through SetAIInput
        }
    }
}
