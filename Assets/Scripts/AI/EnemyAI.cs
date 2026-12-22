using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    public enum AIState { Dropping, Looting, Rotating, Combat, Healing, SeekingVehicle, Driving, Dead }

    /// <summary>
    /// Bot fighter brain. Thinks at ~7 Hz (staggered per bot), moves every frame:
    /// parachutes to an assigned landing zone, loots POIs and upgrades gear,
    /// rotates ahead of the safe zone, treats cover/heals when hurt, bursts fire
    /// with skill-based aim error and reaction time, reloads, and some bots
    /// drive vehicles toward the zone. Perception uses vision cones + LOS
    /// raycasts + hearing (MatchManager broadcasts gunshots).
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public Combatant Self;
        public AIState State { get; private set; } = AIState.Dropping;
        public BotSkill Skill;

        private MatchManager mm;
        private WorldData world;
        private CharacterController cc;
        private Vector3 velocity;
        private float verticalVel;
        private float thinkTimer;
        private Vector3 moveTarget;
        private bool hasMoveTarget;
        private float moveSpeed = 4.6f;

        private Combatant visibleTarget;
        private float targetSeenAt = -99f;
        private float lastVisibleAt = -99f;
        private Vector3 lastKnownPos;
        private float lastHeardAt = -99f;
        private Vector3 prevTargetPos;
        private Vector3 targetVel;

        private float burstShotsLeft;
        private float burstPauseUntil;
        private float strafeDir = 1f;
        private float strafeChangeAt;
        private Vector3 coverTarget;
        private bool hasCover;
        private float healEndBlock;
        private Vector3 stuckAnchor;
        private float stuckTimer;

        private VehicleController wantedVehicle;
        private Vector3 driveTarget;
        private bool wantDrive;

        private float viewDist = 85f;
        private float reactionTime = 0.55f;
        private float aimError = 0.05f;
        private float fireRateScale = 1f;

        public void Init(Combatant self, MatchManager manager, WorldData w, BotSkill skill, Vector3 landingTarget, bool mayDrive)
        {
            Self = self;
            mm = manager;
            world = w;
            Skill = skill;
            cc = GetComponent<CharacterController>();
            moveTarget = landingTarget;
            hasMoveTarget = true;
            wantDrive = mayDrive;
            thinkTimer = UnityEngine.Random.Range(0f, 0.15f);
            stuckTimer = Time.time;
            stuckAnchor = self.transform.position;

            switch (skill)
            {
                case BotSkill.Rookie:
                    viewDist = 62f; reactionTime = 0.95f; aimError = 0.085f; fireRateScale = 1.35f; moveSpeed = 4.2f;
                    break;
                case BotSkill.Skilled:
                    viewDist = 88f; reactionTime = 0.55f; aimError = 0.048f; fireRateScale = 1.05f; moveSpeed = 4.8f;
                    break;
                default:
                    viewDist = 115f; reactionTime = 0.32f; aimError = 0.027f; fireRateScale = 0.9f; moveSpeed = 5.3f;
                    break;
            }
            Self.Died += OnDied;
        }

        private void OnDied(Combatant killer, Combatant victim, bool hs, string weapon)
        {
            State = AIState.Dead;
            enabled = true; // animation death handled by model; stop thinking via State check
        }

        public void Alert(Vector3 shotPos)
        {
            lastKnownPos = shotPos;
            lastHeardAt = Time.time;
        }

        public void OnLanded()
        {
            if (State == AIState.Dead) return;
            State = AIState.Looting;
            PickNextLootTarget();
            if (wantDrive && mm != null)
            {
                var v = mm.NearestFreeVehicle(transform.position, 130f);
                if (v != null) { wantedVehicle = v; }
            }
        }

        // ---------------------------------------------------------------- main loop
        public void UpdateAI(float dt)
        {
            if (Self == null || !Self.Alive || State == AIState.Dead || !Self.Landed) return;
            if (Self.InVehicle != null)
            {
                UpdateDriving(dt);
                AnimateModel(dt, 0f, false);
                return;
            }

            thinkTimer -= dt;
            bool thinking = thinkTimer <= 0f;
            if (thinking)
            {
                thinkTimer = 0.15f;
                Think();
            }

            bool canSee = visibleTarget != null && visibleTarget.Alive && Time.time - lastVisibleAt < 0.35f;
            bool healing = Self.IsHealing;
            bool aiming = canSee && !healing;

            // ---- movement
            float speed = moveSpeed;
            if (State == AIState.Rotating) speed = 6.4f; // sprint to zone
            if (aiming) speed *= 0.55f;
            if (healing || IsReloadingPaused()) speed = 0f;
            bool arrived = true;
            if (speed > 0f && hasMoveTarget)
            {
                arrived = MoveToward(moveTarget, speed, dt, aiming ? visibleTarget.transform.position : (Vector3?)null);
                // stuck detection (e.g. target point inside a building we cannot reach)
                if (Time.time - stuckTimer > 2.5f)
                {
                    if (Vector3.Distance(transform.position, stuckAnchor) < 0.7f && !aiming)
                    {
                        if (State == AIState.Looting && mm != null) ApplyBotLoot(moveTarget);
                        PickNextLootTarget();
                    }
                    stuckAnchor = transform.position;
                    stuckTimer = Time.time;
                }
            }
            else
            {
                Decelerate(dt);
                if (aiming && visibleTarget != null) FaceToward(visibleTarget.transform.position + Vector3.up, dt);
            }

            // ---- combat firing (every frame, gated by weapon timing)
            if (canSee && !healing && State == AIState.Combat)
            {
                CombatFire(dt);
            }

            Self.IsCrouching = healing || (hasCover && canSee && Self.Hp < Self.MaxHp * 0.5f);
            AnimateModel(dt, velocity.magnitude / 6.8f, aiming);
        }

        private bool IsReloadingPaused() => Self.Weapons != null && Self.Weapons.IsReloading && State != AIState.Combat && !hasCover;

        private void AnimateModel(float dt, float speedNorm, bool aiming)
        {
            if (Self.Model == null || Self.InVehicle != null) return;
            float pitch = 0f;
            if (aiming && visibleTarget != null)
            {
                var from = transform.position + Vector3.up * 1.5f;
                var dir = visibleTarget.transform.position + Vector3.up * 1.2f - from;
                pitch = Mathf.Asin(Mathf.Clamp(dir.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            Self.Model.Animate(dt, Mathf.Clamp01(speedNorm), aiming, pitch,
                Self.Weapons != null && Self.Weapons.IsReloading,
                Self.IsCrouching, false, Self.IsHealing,
                Self.Weapons != null ? Self.Weapons.MeleeSwing01 : -1f);
        }

        // ---------------------------------------------------------------- thinking
        private void Think()
        {
            // track target velocity for leading shots
            if (visibleTarget != null)
            {
                var p = visibleTarget.transform.position;
                if (Time.time - lastVisibleAt < 0.4f)
                    targetVel = (p - prevTargetPos) / Mathf.Max(0.05f, 0.15f);
                prevTargetPos = p;
            }

            UpdatePerception();

            // zone pressure overrides looting
            bool outsideZone = mm != null && mm.Zone != null && mm.ZoneActive
                               && mm.Zone.IsOutside(transform.position, -8f);
            if (outsideZone && State != AIState.Driving)
            {
                State = AIState.Rotating;
                moveTarget = mm.Zone.PointInsideRadius(0.72f, transform.position);
                hasMoveTarget = true;
                return;
            }
            if (State == AIState.Rotating && !outsideZone) State = AIState.Looting;

            // ---- combat state
            if (visibleTarget != null)
            {
                if (State != AIState.Combat) { State = AIState.Combat; targetSeenAt = Time.time; }
                CombatThink();
                return;
            }

            // ---- no visible enemy
            if (State == AIState.Combat)
            {
                State = AIState.Looting;
                hasCover = false;
                if (Time.time - lastHeardAt < 3f) { moveTarget = lastKnownPos; hasMoveTarget = true; }
                else PickNextLootTarget();
            }

            // heal when hurt and safe-ish
            if (Self.Hp < Self.MaxHp * 0.45f && Self.Inv.HasAnyHeal && Time.time > healEndBlock)
            {
                TryStartHeal();
                if (Self.IsHealing) { State = AIState.Healing; return; }
            }
            if (State == AIState.Healing && !Self.IsHealing) State = AIState.Looting;

            // drive decision
            if (wantDrive && wantedVehicle != null && !wantedVehicle.Occupied && !wantedVehicle.Destroyed)
            {
                if (Vector3.Distance(transform.position, wantedVehicle.transform.position) < 3.4f)
                {
                    if (wantedVehicle.TryEnter(Self))
                    {
                        State = AIState.Driving;
                        driveTarget = mm != null && mm.Zone != null
                            ? mm.Zone.PointInsideRadius(0.55f, wantedVehicle.transform.position)
                            : transform.position + Vector3.forward * 100f;
                        return;
                    }
                }
                State = AIState.SeekingVehicle;
                moveTarget = wantedVehicle.transform.position;
                hasMoveTarget = true;
                return;
            }

            // looting / exploring
            if (State != AIState.Driving && State != AIState.Healing)
            {
                State = AIState.Looting;
                if (!hasMoveTarget || Vector3.Distance(transform.position, moveTarget) < 3f)
                    PickNextLootTarget();
                // "pick up" when arriving at a loot point
                if (hasMoveTarget && Vector3.Distance(transform.position, moveTarget) < 2.6f && mm != null)
                {
                    ApplyBotLoot(moveTarget);
                    PickNextLootTarget();
                }
            }
        }

        private void UpdatePerception()
        {
            Combatant best = null;
            float bestDist = viewDist + 30f;
            var list = MatchManager.ActiveCombatants;
            if (list != null)
            {
                foreach (var c in list)
                {
                    if (c == null || c == Self || !c.Alive || !c.Landed) continue;
                    if (c.InVehicle != null && c.InVehicle.Destroyed) continue;
                    float d = Vector3.Distance(transform.position, c.transform.position);
                    if (d > viewDist) continue;
                    // field of view (forgiving at close range / when recently damaged)
                    bool recentlyHurt = Time.time - Self.LastDamageTime < 3f;
                    if (!recentlyHurt && d > 14f)
                    {
                        Vector3 to = (c.transform.position - transform.position).normalized;
                        if (Vector3.Dot(transform.forward, to) < 0.05f) continue;
                    }
                    if (!HasLineOfSight(c.transform.position + Vector3.up * 1.2f)) continue;
                    if (d < bestDist) { bestDist = d; best = c; }
                }
            }
            if (best != null)
            {
                float now = Time.time;
                if (visibleTarget != best) { visibleTarget = best; targetSeenAt = now; prevTargetPos = best.transform.position; }
                lastVisibleAt = now;
                lastKnownPos = best.transform.position;
            }
            else if (visibleTarget != null && Time.time - lastVisibleAt > 0.6f)
            {
                visibleTarget = null;
            }
        }

        private bool HasLineOfSight(Vector3 targetPoint)
        {
            Vector3 from = transform.position + Vector3.up * 1.5f;
            Vector3 delta = targetPoint - from;
            float dist = delta.magnitude;
            if (Physics.Raycast(from, delta.normalized, out var hit, dist, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                return hit.distance >= dist - 0.6f;
            return true;
        }

        private void CombatThink()
        {
            // hurt -> find cover / heal after disengaging
            if (Self.Hp < Self.MaxHp * 0.42f && !hasCover && world != null)
            {
                Vector3? cover = FindCover(visibleTarget.transform.position);
                if (cover.HasValue)
                {
                    coverTarget = cover.Value;
                    hasCover = true;
                }
            }
            if (hasCover)
            {
                moveTarget = coverTarget;
                hasMoveTarget = true;
                if (Vector3.Distance(transform.position, coverTarget) < 1.6f)
                {
                    // peek-shoot from cover; heal if badly hurt and target not firing recently
                    if (Self.Hp < Self.MaxHp * 0.3f && Self.Inv.HasAnyHeal && Time.time - (visibleTarget != null ? visibleTarget.LastDamageTime : 0f) > 2f)
                    {
                        hasCover = false;
                        TryStartHeal();
                    }
                }
                return;
            }

            // strafe around the target, keeping a combat range band
            float dist = Vector3.Distance(transform.position, visibleTarget.transform.position);
            float ideal = CurrentWeaponRange() * 0.45f;
            ideal = Mathf.Clamp(ideal, 12f, 45f);
            Vector3 toTarget = (visibleTarget.transform.position - transform.position);
            toTarget.y = 0f;
            toTarget.Normalize();
            Vector3 strafe = Vector3.Cross(Vector3.up, toTarget) * strafeDir;
            Vector3 desired = transform.position;
            if (dist > ideal) desired += toTarget * 4f;
            else if (dist < ideal * 0.5f) desired -= toTarget * 3f;
            desired += strafe * 3.5f;
            moveTarget = desired;
            hasMoveTarget = true;
        }

        private float CurrentWeaponRange()
        {
            var w = Self.Weapons != null ? Self.Weapons.Current : null;
            return w != null ? w.Def.range : 60f;
        }

        private Vector3? FindCover(Vector3 threatPos)
        {
            if (world == null || world.CoverPoints == null) return null;
            Vector3 best = Vector3.zero;
            float bestScore = float.MaxValue;
            int checkedCount = 0;
            foreach (var cp in world.CoverPoints)
            {
                float d = Vector3.Distance(transform.position, cp);
                if (d > 45f || d < 2f) continue;
                checkedCount++;
                if (checkedCount > 24) break; // budget per think
                // cover must break LOS to the threat (test from just behind the point)
                Vector3 eye = cp + Vector3.up * 1.4f;
                Vector3 delta = (threatPos + Vector3.up * 1.2f) - eye;
                bool blocked = Physics.Raycast(eye, delta.normalized, delta.magnitude, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                float score = d + (blocked ? 0f : 60f);
                if (score < bestScore) { bestScore = score; best = cp; }
            }
            return bestScore < float.MaxValue ? best : (Vector3?)null;
        }

        private void CombatFire(float dt)
        {
            if (Time.time - targetSeenAt < reactionTime) return;
            if (Self.Weapons == null || Self.Weapons.Busy) return;
            var w = Self.Weapons.Current;
            if (w == null || w.Def.IsMelee)
            {
                // charge with the knife if very close
                float d = Vector3.Distance(transform.position, visibleTarget.transform.position);
                if (d < 3f) Self.Weapons.TryMelee();
                return;
            }

            // burst control
            if (burstShotsLeft <= 0f)
            {
                if (Time.time < burstPauseUntil) return;
                burstShotsLeft = w.Def.Kind == WeaponKind.Sniper || w.Def.Kind == WeaponKind.Shotgun || w.Def.Kind == WeaponKind.DMR
                    ? 1f : UnityEngine.Random.Range(3f, 7f);
            }

            // lead the target slightly + distance-scaled error
            float dist = Vector3.Distance(transform.position, visibleTarget.transform.position);
            float flightTime = dist / 600f;
            Vector3 aimPos = visibleTarget.transform.position + Vector3.up * 1.25f + targetVel * flightTime * 0.7f;
            float err = aimError * (1f + dist * 0.01f) * (visibleTarget.IsProning ? 1.3f : 1f);
            if (Self.Hp < Self.MaxHp * 0.35f) err *= 1.4f; // panicking

            if (Self.Weapons.BotFireAt(aimPos, err, fireRateScale))
            {
                burstShotsLeft -= 1f;
                if (burstShotsLeft <= 0f)
                {
                    burstPauseUntil = Time.time + UnityEngine.Random.Range(0.25f, 0.7f) / fireRateScale;
                    if (UnityEngine.Random.value < 0.3f) strafeDir *= -1f;
                }
            }

            if (Time.time > strafeChangeAt)
            {
                strafeChangeAt = Time.time + UnityEngine.Random.Range(1.2f, 2.4f);
                if (UnityEngine.Random.value < 0.45f) strafeDir *= -1f;
            }
        }

        private void TryStartHeal()
        {
            if (Self.IsHealing || Self.Hp >= Self.MaxHp) return;
            if (Self.Inv.Medkits > 0 && Self.Hp < Self.MaxHp * 0.75f)
            {
                Self.Inv.Medkits--;
                Self.StartHeal(3.2f, 200f);
            }
            else if (Self.Inv.Bandages > 0)
            {
                Self.Inv.Bandages--;
                Self.StartHeal(1.2f, 30f);
            }
            else if (Self.Inv.Medkits > 0)
            {
                Self.Inv.Medkits--;
                Self.StartHeal(3.2f, 200f);
            }
            healEndBlock = Time.time + 4f;
        }

        // ---------------------------------------------------------------- looting
        private readonly List<int> triedLoot = new List<int>();

        private void PickNextLootTarget()
        {
            if (world == null || world.LootPoints == null || world.LootPoints.Count == 0) return;
            // nearest loot points first (with a little randomness / zone bias)
            Vector3 bestP = Vector3.zero;
            float bestScore = float.MaxValue;
            for (int i = 0; i < world.LootPoints.Count; i++)
            {
                if (triedLoot.Contains(i)) continue;
                var p = world.LootPoints[i];
                float score = Vector3.Distance(transform.position, p)
                              + (mm != null && mm.Zone != null && mm.ZoneActive ? Vector3.Distance(p, mm.Zone.Center) * 0.15f : 0f)
                              + UnityEngine.Random.Range(0f, 18f);
                if (score < bestScore) { bestScore = score; bestP = p; }
            }
            if (bestScore == float.MaxValue)
            {
                // wander to a random POI
                if (world.Pois.Count > 0)
                {
                    var poi = world.Pois[UnityEngine.Random.Range(0, world.Pois.Count)];
                    bestP = poi.Center + new Vector3(UnityEngine.Random.Range(-poi.Radius, poi.Radius) * 0.5f, 0,
                                                     UnityEngine.Random.Range(-poi.Radius, poi.Radius) * 0.5f);
                }
                else bestP = transform.position;
            }
            moveTarget = bestP;
            hasMoveTarget = true;
        }

        private void ApplyBotLoot(Vector3 at)
        {
            // mark nearest world loot point as tried
            int nearestIdx = -1; float nd = 4f;
            for (int i = 0; i < world.LootPoints.Count; i++)
            {
                float d = Vector3.Distance(at, world.LootPoints[i]);
                if (d < nd) { nd = d; nearestIdx = i; }
            }
            if (nearestIdx >= 0 && !triedLoot.Contains(nearestIdx)) triedLoot.Add(nearestIdx);
            if (triedLoot.Count > 60) triedLoot.Clear();

            // consume a real pickup prop if one is here (player-visible loot thinning)
            if (mm != null) mm.ConsumePickupNear(at, 4f);

            float roll = UnityEngine.Random.value;
            var inv = Self.Inv;

            // weapon upgrade (weighted table) by score
            string[] gunTable = { "vk416", "vk416", "vk416", "longbow", "mg7", "viper", "viper", "s9", "lr98", "p9" };
            var def = Configs.Weapon(gunTable[UnityEngine.Random.Range(0, gunTable.Length)]);
            int newScore = WeaponScore(def);
            int curScore = 0;
            foreach (var w in inv.Weapons) curScore = Mathf.Max(curScore, WeaponScore(w.Def));
            if (inv.Weapons.Count == 0 || newScore >= curScore - 1 || UnityEngine.Random.value < 0.25f)
            {
                string rep;
                inv.AddWeapon(def, out rep);
                if (replacedCurrent(def)) Self.Weapons.RefreshModelWeapon();
            }
            else if (roll < 0.5f) inv.AddAmmo(60);
            else if (roll < 0.65f) inv.AddItem(ItemKind.Bandage);

            // gear progression
            if (Self.Inv.ArmorLevel == 0 && UnityEngine.Random.value < 0.4f) inv.AddItem(ItemKind.ArmorLv2);
            else if (Self.Inv.ArmorLevel == 2 && UnityEngine.Random.value < 0.3f) inv.AddItem(ItemKind.ArmorLv3);
            if (Self.Inv.HelmetLevel == 0 && UnityEngine.Random.value < 0.35f) inv.AddItem(ItemKind.HelmetLv2);
            else if (Self.Inv.HelmetLevel == 2 && UnityEngine.Random.value < 0.25f) inv.AddItem(ItemKind.HelmetLv3);
            if (Self.Inv.BackpackLevel == 1 && UnityEngine.Random.value < 0.3f) inv.AddItem(ItemKind.BackpackLv2);
            else if (Self.Inv.BackpackLevel == 2 && UnityEngine.Random.value < 0.2f) inv.AddItem(ItemKind.BackpackLv3);
            if (UnityEngine.Random.value < 0.3f) inv.AddItem(ItemKind.Grenade);
            if (UnityEngine.Random.value < 0.35f) inv.AddItem(UnityEngine.Random.value < 0.5f ? ItemKind.Medkit : ItemKind.Bandage);
            if (UnityEngine.Random.value < 0.4f) inv.AddItem(ItemKind.Ammo);
            if (UnityEngine.Random.value < 0.25f)
            {
                var att = new[] { ItemKind.Scope2x, ItemKind.Scope4x, ItemKind.Grip, ItemKind.ExtendedMag, ItemKind.Stock };
                inv.AddItem(att[UnityEngine.Random.Range(0, att.Length)]);
            }
            Self.Weapons.RefreshModelWeapon();
        }

        private bool replacedCurrent(WeaponDef def)
        {
            var cur = Self.Weapons != null ? Self.Weapons.Current : null;
            return cur != null && cur.Def != null && cur.Def.id == def.id;
        }

        private static int WeaponScore(WeaponDef def)
        {
            switch (def.Kind)
            {
                case WeaponKind.Sniper: return 9;
                case WeaponKind.DMR: return 8;
                case WeaponKind.Rifle: return 7;
                case WeaponKind.LMG: return 7;
                case WeaponKind.Shotgun: return 6;
                case WeaponKind.SMG: return 5;
                case WeaponKind.Pistol: return 3;
                default: return 1;
            }
        }

        // ---------------------------------------------------------------- movement
        private bool MoveToward(Vector3 target, float speed, float dt, Vector3? facePoint)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist < 1.1f) { Decelerate(dt); return true; }
            Vector3 dir = to.normalized;

            // obstacle avoidance: probe ahead, steer to the clearer side
            Vector3 probeFrom = transform.position + Vector3.up * 1.1f;
            if (Physics.Raycast(probeFrom, dir, 3.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                var left = Quaternion.Euler(0, 55f, 0) * dir;
                var right = Quaternion.Euler(0, -55f, 0) * dir;
                bool leftClear = !Physics.Raycast(probeFrom, left, 3f, Layers.WorldMask, QueryTriggerInteraction.Ignore);
                dir = leftClear ? left : right;
            }

            Vector3 desired = dir * speed;
            velocity.x = Mathf.Lerp(velocity.x, desired.x, dt * 6f);
            velocity.z = Mathf.Lerp(velocity.z, desired.z, dt * 6f);

            // gravity / ground
            if (cc != null && cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
            verticalVel -= 22f * dt;
            Vector3 motion = new Vector3(velocity.x, verticalVel, velocity.z) * dt;
            if (cc != null) cc.Move(motion);
            else transform.position += motion;

            if (facePoint.HasValue) FaceToward(facePoint.Value, dt);
            else if (velocity.magnitude > 0.4f)
            {
                var look = transform.position + new Vector3(velocity.x, 0, velocity.z);
                FaceToward(look, dt);
            }
            return dist < 2f;
        }

        private void Decelerate(float dt)
        {
            velocity.x = Mathf.Lerp(velocity.x, 0f, dt * 8f);
            velocity.z = Mathf.Lerp(velocity.z, 0f, dt * 8f);
            if (cc != null && cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
            verticalVel -= 22f * dt;
            if (cc != null) cc.Move(new Vector3(velocity.x, verticalVel, velocity.z) * dt);
        }

        private void FaceToward(Vector3 worldPoint, float dt)
        {
            Vector3 to = worldPoint - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.001f) return;
            float targetYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float cur = transform.eulerAngles.y;
            float yaw = Mathf.LerpAngle(cur, targetYaw, Mathf.Clamp01(dt * 8f));
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        // ---------------------------------------------------------------- driving
        private void UpdateDriving(float dt)
        {
            var v = Self.InVehicle;
            if (v == null) { State = AIState.Looting; return; }
            if (v.Destroyed) { State = AIState.Looting; return; }

            thinkTimer -= dt;
            if (thinkTimer <= 0f)
            {
                thinkTimer = 0.3f;
                // combat while driving: shoot at visible enemies is complex; instead
                // keep driving (matches genre behaviour of fleeing in BOTs) but
                // alert state when hurt -> drive faster / change destination.
                if (mm != null && mm.Zone != null && mm.ZoneActive)
                    driveTarget = mm.Zone.PointInsideRadius(0.6f, v.transform.position);
                else if (Vector3.Distance(v.transform.position, driveTarget) < 18f && world != null && world.Pois.Count > 0)
                {
                    var poi = world.Pois[UnityEngine.Random.Range(0, world.Pois.Count)];
                    driveTarget = poi.Center;
                }
                UpdatePerception();
                if (visibleTarget != null && Self.Hp < Self.MaxHp * 0.4f)
                {
                    // flee from the shooter
                    driveTarget = v.transform.position + (v.transform.position - visibleTarget.transform.position).normalized * 160f;
                }
            }

            Vector3 to = driveTarget - v.transform.position;
            to.y = 0f;
            float dist = to.magnitude;
            float desiredYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float yawDiff = Mathf.DeltaAngle(v.transform.eulerAngles.y, desiredYaw);
            float steer = Mathf.Clamp(yawDiff / 45f, -1f, 1f);
            float throttle = dist < 15f ? 0.25f : 0.85f;
            if (Mathf.Abs(yawDiff) > 120f) throttle = 0.3f;

            // obstacle ahead -> brake/reverse briefly
            Vector3 probe = v.transform.position + Vector3.up + v.transform.forward * 3f;
            if (Physics.Raycast(probe - v.transform.forward * 2f, v.transform.forward, 4f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                throttle = -0.6f;
                steer = UnityEngine.Random.value < 0.5f ? 1f : -1f;
            }

            v.Input = new DriveInput { Throttle = throttle, Steer = steer, Handbrake = false };

            if (dist < 9f && Mathf.Abs(v.Speed) < 2f)
            {
                v.ExitVehicle();
                State = AIState.Looting;
                PickNextLootTarget();
            }
        }
    }
}
