using System;
using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;
using IronHorizon.World;

namespace IronHorizon.Player
{
    /// <summary>Human player: plane drop, freefall/parachute, movement, aiming, shooting, looting and driving.</summary>
    public class PlayerController : MonoBehaviour, IDriver
    {
        public event Action<Vector3, string> OnShotFired;
        public event Action<LootItem> OnNearbyLootChanged;

        public HealthComponent Health { get; private set; }
        public CharacterRig Rig { get; private set; }
        public Firearm Weapon { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public PlayerCamera CameraRig { get; private set; }
        public TouchInput Controls { get; private set; }
        public DropState Drop { get; private set; } = DropState.InPlane;
        public bool IsAiming { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsProne { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool InVehicle { get { return _vehicle != null; } }
        public Vehicle CurrentVehicle { get { return _vehicle; } }
        public LootItem NearbyLoot { get; private set; }
        public Vehicle NearbyVehicle { get; private set; }
        public float DistanceTraveled { get; private set; }
        public float DamageDealt { get; private set; }
        public string DriverId { get { return "PLAYER"; } }
        public Transform DriverTransform { get { return transform; } }

        private CharacterController _cc;
        private WorldContext _world;
        private LootSpawner _loot;
        private Vehicle[] _vehicles;
        private AirplaneDrop _plane;
        private Vehicle _vehicle;
        private float _verticalVelocity;
        private float _airStartY;
        private bool _wasGrounded = true;
        private bool _wasFiring;
        private float _footstepTimer;
        private float _fallHeight;
        private AudioManager _audio;

        public void Initialize(WorldContext world, LootSpawner loot, Vehicle[] vehicles,
                               AirplaneDrop plane, PlayerCamera cameraRig, TouchInput controls)
        {
            _world = world;
            _loot = loot;
            _vehicles = vehicles;
            _plane = plane;
            CameraRig = cameraRig;
            Controls = controls;
            _audio = ServiceLocator.Get<AudioManager>();

            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            string skin = profile != null ? profile.Data.equippedCharacterSkin : "skin_recon";
            string outfit = profile != null ? profile.Data.equippedOutfit : "outfit_ranger";
            string wpnSkin = profile != null ? profile.Data.equippedWeaponSkin : "wpn_matte";

            gameObject.layer = GameConstants.LayerPlayer;
            Health = gameObject.AddComponent<HealthComponent>();
            Health.Initialize(DriverId, profile != null ? profile.Data.displayName : "Survivor");

            _cc = gameObject.AddComponent<CharacterController>();
            _cc.height = GameConstants.PlayerHeight;
            _cc.radius = GameConstants.PlayerRadius;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.stepOffset = 0.55f;
            _cc.slopeLimit = 52f;
            _cc.enableOverlapRecovery = true;

            Inventory = new PlayerInventory();
            Rig = CharacterRig.Create(transform, true, skin, outfit, wpnSkin);
            Rig.ApplyCosmetics(skin, outfit, wpnSkin);
            Rig.SetGear(Inventory.Vest, Inventory.Helmet, Inventory.BackpackLevel);

            Weapon = gameObject.AddComponent<Firearm>();
            Weapon.ownerId = DriverId;
            Weapon.ownerName = Health.DisplayName;
            Weapon.isPlayer = true;
            Weapon.fireOrigin = CameraRig != null ? CameraRig.Camera.transform : transform;
            Weapon.muzzle = Rig.WeaponProp;
            Weapon.Equip(Inventory.ActiveWeapon);
            Weapon.OnShotFired += () =>
            {
                if (Rig != null) Rig.TriggerRecoil();
                if (CameraRig != null)
                {
                    Vector3 rec = Weapon.ConsumeRecoil();
                    CameraRig.HandleLook(new Vector2(rec.x * 6f, -rec.y * 6f));
                    CameraRig.AddShake(0.22f);
                }
                Vector3 pos = transform.position;
                if (OnShotFired != null) OnShotFired(pos, DriverId);
                Inventory.SyncReserveFromActive();
            };
            Weapon.OnDealtDamage += info => DamageDealt += info.amount;
            Inventory.OnWeaponEquipped += slot => { if (Weapon != null) Weapon.Equip(Inventory.Slots[slot]); };
            Inventory.OnChanged += () =>
            {
                if (Rig != null) Rig.SetGear(Inventory.Vest, Inventory.Helmet, Inventory.BackpackLevel);
            };

            if (_plane != null)
            {
                Drop = DropState.InPlane;
                transform.position = _plane.Position;
            }
            else
            {
                Drop = DropState.Grounded;
                transform.position = new Vector3(0f, _world.SurfaceHeight(0f, 0f) + 1f, 0f);
            }
            CameraRig.SetYaw(transform.eulerAngles.y);
        }

        private void Update()
        {
            if (Health != null && !Health.IsAlive) return;
            if (Controls == null || _world == null) return;

            Vector2 look = Controls.ConsumeLookDelta();
            if (CameraRig != null && !InVehicle && Drop != DropState.InPlane)
                CameraRig.HandleLook(look);

            switch (Drop)
            {
                case DropState.InPlane: UpdateInPlane(); break;
                case DropState.Freefall: UpdateFreefall(); break;
                case DropState.Parachute: UpdateParachute(); break;
                case DropState.Grounded:
                    if (InVehicle) UpdateVehicle();
                    else UpdateGround();
                    break;
            }

            if (CameraRig != null)
                CameraRig.UpdateCamera(transform, Drop, IsAiming, InVehicle,
                                       Inventory.ActiveWeapon != null ? Inventory.ActiveWeapon.AdsFov() : 55f,
                                       68f, _plane, Time.deltaTime);

            Controls.ClearFrameInputs();
        }

        public void SkipToFreefall()
        {
            if (Drop != DropState.InPlane) return;
            Drop = DropState.Freefall;
            transform.position = _plane != null ? _plane.GetJumpPoint((UnityEngine.Random.value - 0.5f) * 10f) : transform.position;
            transform.rotation = Quaternion.identity;
            _verticalVelocity = -3f;
            _fallHeight = transform.position.y;
            if (_audio != null) _audio.SetAmbience(SoundId.Wind);
        }

        public void RespawnAt(Vector3 position)
        {
            transform.position = position;
            _cc.enabled = true;
            Drop = DropState.Grounded;
            _verticalVelocity = 0f;
            _wasGrounded = true;
            if (Rig != null) { Rig.SetParachute(false); Rig.SetWeaponVisible(true); }
            if (Weapon != null && Weapon.Current != null && Weapon.Current.ammoInMag <= 0)
                Weapon.StartReload();
        }

        private void UpdateInPlane()
        {
            if (_plane != null)
            {
                transform.position = _plane.GetJumpPoint();
                transform.rotation = _plane.transform.rotation;
            }
            if (Rig != null)
                Rig.Animate(0f, false, false, false, false, false, false, Time.deltaTime);

            if ((Controls.JumpPressed || Controls.UsePressed) && _plane != null &&
                _plane.Progress > 0.06f && _plane.Progress < 0.88f)
            {
                Drop = DropState.Freefall;
                Vector3 jump = _plane.GetJumpPoint((UnityEngine.Random.value - 0.5f) * 12f);
                transform.position = jump;
                transform.rotation = Quaternion.identity;
                _verticalVelocity = -3f;
                _fallHeight = jump.y;
                CameraRig.SetYaw(_plane.transform.eulerAngles.y);
                if (_audio != null) _audio.SetAmbience(SoundId.Wind);
            }
        }

        private void UpdateFreefall()
        {
            _verticalVelocity = Mathf.Min(GameConstants.TerminalVelocity, _verticalVelocity + GameConstants.Gravity * Time.deltaTime);
            Vector2 move = Controls.MoveInput;
            Vector3 fwd = CameraRig.GetAimDirection();
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 horiz = (fwd * move.y + right * move.x) * 13f;
            transform.position += (horiz + Vector3.up * _verticalVelocity) * Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(horiz.sqrMagnitude > 0.1f ? horiz.normalized : fwd), 360f * Time.deltaTime);
            ClampToWorld();

            float groundY = _world.SurfaceHeight(transform.position.x, transform.position.z);
            if (Controls.JumpPressed || (transform.position.y - groundY) <= GameConstants.ParachuteOpenAltitude)
            {
                Drop = DropState.Parachute;
                _verticalVelocity = -GameConstants.ParachuteDescentSpeed;
                if (Rig != null) Rig.SetParachute(true);
                if (_audio != null) _audio.SetAmbience(SoundId.Parachute);
            }
            if (Rig != null) Rig.Animate(7f, false, false, false, true, false, false, Time.deltaTime);
        }

        private void UpdateParachute()
        {
            Vector2 move = Controls.MoveInput;
            Vector3 fwd = CameraRig.GetAimDirection();
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 horiz = (fwd * move.y + right * move.x) * 10f;
            _verticalVelocity = -GameConstants.ParachuteDescentSpeed;
            transform.position += (horiz + Vector3.up * _verticalVelocity) * Time.deltaTime;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(fwd), 180f * Time.deltaTime);
            ClampToWorld();

            float groundY = _world.SurfaceHeight(transform.position.x, transform.position.z);
            if (transform.position.y - groundY <= 1.6f || Controls.JumpPressed)
            {
                Land(0f);
            }
            if (Rig != null) Rig.Animate(3f, false, false, false, false, true, false, Time.deltaTime);
        }

        private void Land(float impactSpeed)
        {
            Drop = DropState.Grounded;
            _verticalVelocity = 0f;
            _wasGrounded = true;
            _airStartY = transform.position.y;
            if (Rig != null) Rig.SetParachute(false);
            if (_audio != null) _audio.StopAmbience();
            if (impactSpeed > GameConstants.MaxSafeFallSpeed)
                Health.ApplyDamage(new DamageInfo((impactSpeed - GameConstants.MaxSafeFallSpeed) * 5.5f,
                                                  DamageCause.Fall, "WORLD", "Fall"));
        }

        private void UpdateGround()
        {
            Vector2 move = Controls.MoveInput;
            IsCrouching = false;
            IsProne = false;
            if (Controls.CrouchPressed) IsCrouching = !IsCrouching;
            if (Controls.PronePressed) { IsProne = !IsProne; IsCrouching = false; }
            IsSprinting = Controls.IsSprinting && move.y > 0.3f && !IsAiming && !IsCrouching && !IsProne;
            IsAiming = Controls.IsAiming && Weapon != null && !Weapon.IsReloading;

            float speed = IsProne ? GameConstants.ProneSpeed :
                          IsCrouching ? GameConstants.CrouchSpeed :
                          IsSprinting ? GameConstants.SprintSpeed : GameConstants.WalkSpeed;
            if (IsAiming) speed *= 0.62f;
            if (Inventory.ActiveWeapon != null) speed *= Inventory.ActiveWeapon.Definition.moveSpeedMultiplier;

            Vector3 fwd = CameraRig.GetAimDirection();
            fwd.y = 0f;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 desired = (fwd * move.y + right * move.x);
            float inputMag = Mathf.Clamp01(desired.magnitude);
            if (inputMag > 0.01f) desired.Normalize();

            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd), Mathf.Clamp01(Time.deltaTime * 16f));

            _verticalVelocity -= GameConstants.Gravity * Time.deltaTime;
            if (Controls.JumpPressed && _cc.isGrounded && !IsCrouching && !IsProne)
            {
                _verticalVelocity = GameConstants.JumpVelocity;
                _wasGrounded = false;
                _airStartY = transform.position.y;
            }
            Vector3 motion = desired * speed * inputMag + Vector3.up * _verticalVelocity;
            Vector3 before = transform.position;
            _cc.Move(motion * Time.deltaTime);
            DistanceTraveled += Vector3.Distance(before, transform.position);
            ClampToWorld();

            if (_cc.isGrounded && !_wasGrounded)
            {
                float fall = _airStartY - transform.position.y;
                if (fall > 11f)
                    Health.ApplyDamage(new DamageInfo((fall - 11f) * 6f, DamageCause.Fall, "WORLD", "Fall"));
                _wasGrounded = true;
            }
            if (!_cc.isGrounded && _wasGrounded)
            {
                _wasGrounded = false;
                _airStartY = transform.position.y;
            }
            _verticalVelocity = Mathf.Clamp(_verticalVelocity, -GameConstants.TerminalVelocity, 12f);

            // Footsteps
            if (_cc.isGrounded && inputMag > 0.15f)
            {
                _footstepTimer -= Time.deltaTime;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = IsSprinting ? 0.30f : 0.46f;
                    if (_audio != null) _audio.Play(SoundId.Footstep, transform.position, 0.35f);
                }
            }

            HandleCombat();
            HandlePickups();
            HandleVehicles();

            if (Rig != null)
                Rig.Animate(inputMag * speed, IsAiming, IsCrouching, IsProne, false, false, false, Time.deltaTime);
        }

        private void HandleCombat()
        {
            if (Controls.ReloadPressed && Weapon != null) Weapon.StartReload();

            if (Controls.WeaponSlotRequest >= 0 && Inventory.EquipWeapon(Controls.WeaponSlotRequest))
            {
                if (_audio != null) _audio.Play2D(SoundId.UIClick, 0.4f);
            }
            if (Controls.SwapPressed) Inventory.CycleWeapon();

            if (Weapon != null && Weapon.Current != null)
            {
                bool trigger = Weapon.Current.Definition.automatic ? Controls.IsFiring : (Controls.IsFiring && !_wasFiring);
                if (trigger)
                {
                    Vector3 origin = Weapon.fireOrigin != null ? Weapon.fireOrigin.position : transform.position + Vector3.up * 1.5f;
                    Vector3 aimPoint = CameraRig.GetAimPoint(origin, Weapon.Current.Definition.range);
                    Weapon.TryFire(aimPoint, IsAiming);
                }
                else if (Controls.IsFiring && Weapon.Current.ammoInMag <= 0) Weapon.StartReload();
            }
            _wasFiring = Controls.IsFiring;

            if (Controls.GrenadePressed)
            {
                GrenadeType g = Inventory.FragGrenades > 0 ? GrenadeType.Frag : GrenadeType.Smoke;
                Vector3 origin = transform.position + Vector3.up * 1.5f + CameraRig.GetAimDirection() * 0.6f;
                Inventory.ThrowGrenade(g, origin, CameraRig.GetAimDirection(), 22f, DriverId, Health.DisplayName);
            }
        }

        private void HandlePickups()
        {
            LootItem prev = NearbyLoot;
            NearbyLoot = _loot != null ? _loot.FindNearest(transform.position, GameConstants.PickupRadius, Inventory) : null;
            if (prev != NearbyLoot && OnNearbyLootChanged != null) OnNearbyLootChanged(NearbyLoot);

            if (Controls.UsePressed)
            {
                if (NearbyLoot != null && NearbyLoot.Collect(Inventory)) return;
                if (Health.CurrentHealth < Health.MaxHealth)
                {
                    if (Inventory.UseMedical(LootType.Medkit, Health)) return;
                    if (Inventory.UseMedical(LootType.Bandage, Health)) return;
                    Inventory.UseMedical(LootType.EnergyDrink, Health);
                }
            }
        }

        private void HandleVehicles()
        {
            Vehicle prev = NearbyVehicle;
            NearbyVehicle = null;
            float bestDist = 6.5f;
            if (_vehicles != null)
            {
                for (int i = 0; i < _vehicles.Length; i++)
                {
                    Vehicle v = _vehicles[i];
                    if (v == null || !v.IsAlive) continue;
                    float d = Vector3.Distance(transform.position, v.transform.position);
                    if (d < bestDist) { bestDist = d; NearbyVehicle = v; }
                }
            }
            if (Controls.VehiclePressed)
            {
                if (InVehicle) _vehicle.Exit(new Vector3(2.4f, 0f, 0f));
                else if (NearbyVehicle != null) NearbyVehicle.TryEnter(this);
            }
        }

        private void UpdateVehicle()
        {
            if (_vehicle == null || !_vehicle.IsAlive)
            {
                if (_vehicle != null) _vehicle.Exit(new Vector3(2.4f, 0f, 0f));
                return;
            }
            transform.position = _vehicle.transform.position;
            Rig.Animate(0f, false, false, false, false, false, true, Time.deltaTime);
            if (Controls.JumpPressed) _vehicle.Exit(new Vector3(2.4f, 0f, 0f));
            if (Controls.ReloadPressed) Weapon.StartReload();
        }

        private void ClampToWorld()
        {
            Vector3 p = Utilities.ClampToMap(transform.position, _world.Map.HalfSize - 6f);
            float minY = _world.Map.waterLevel - 0.4f;
            if (p.y < minY) { p.y = minY; _verticalVelocity = Mathf.Max(0f, _verticalVelocity); }
            transform.position = p;
        }

        public void OnEnterVehicle(Vehicle vehicle)
        {
            _vehicle = vehicle;
            _cc.enabled = false;
            Rig.SetWeaponVisible(false);
            if (CameraRig != null) CameraRig.SetYaw(vehicle.transform.eulerAngles.y);
        }

        public void OnExitVehicle()
        {
            _vehicle = null;
            _cc.enabled = true;
            _verticalVelocity = 0f;
            if (Rig != null) Rig.SetWeaponVisible(true);
        }

        public void GetVehicleInput(out float throttle, out float steer, out bool brake, out bool boost)
        {
            throttle = Controls.MoveInput.y;
            steer = Controls.MoveInput.x;
            brake = Controls.CrouchPressed;
            boost = Controls.IsSprinting;
        }
    }
}
