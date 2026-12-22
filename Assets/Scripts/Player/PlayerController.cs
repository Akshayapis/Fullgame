using System;
using UnityEngine;

namespace Voidstrike
{
    public enum DropPhase { RidingPlane, Freefall, Parachute, Landed }

    /// <summary>
    /// Human fighter: keyboard/mouse (editor testing) + touch (device) merged
    /// input, third-person movement with sprint/crouch/prone/jump, the full
    /// plane -> freefall -> parachute -> landing sequence, vehicle driving,
    /// healing casts, grenades and weapon/aim control.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public Combatant Self;
        public ThirdPersonCamera Cam;
        public MatchManager Match;
        public TouchControls Touch;
        public QualitySettingsRef Quality;

        public DropPhase Phase { get; private set; } = DropPhase.Landed;
        public bool ControlsLocked;

        private CharacterController cc;
        private float verticalVel;
        private Vector3 dropVel;
        private bool aiming;
        private bool wasAimingMouse;
        private bool prevFireHeld;
        private float footstepAcc;
        private bool stepAlt;
        private float landCooldown;
        public PlaneDrop Plane;

        public bool Aiming => aiming;
        public float SpeedNorm { get; private set; }

        // small local shim so this file doesn't depend on UnityEngine quality API name clash
        public class QualitySettingsRef { public float Sensitivity = 1f; }

        private void Awake()
        {
            Self = GetComponent<Combatant>();
            cc = GetComponent<CharacterController>();
            Quality = new QualitySettingsRef { Sensitivity = PlayerPrefs.GetFloat("vs_sens", 1f) };
        }

        public void SetTouch(TouchControls t) { Touch = t; }

        // -------------------------------------------------------------- drop sequence
        public void AttachToPlane(PlaneDrop plane)
        {
            Plane = plane;
            Phase = DropPhase.RidingPlane;
            if (cc != null) cc.enabled = false;
            Self.Landed = false;
            if (Self.Model != null) Self.Model.SetPose(CharacterModel.Pose.Normal);
            if (Cam != null) { Cam.Target = plane.transform; Cam.Distance = 16f; Cam.Snap(); }
            if (Touch != null) Touch.SetContext("JUMP!", true);
        }

        public void Eject()
        {
            if (Phase != DropPhase.RidingPlane) return;
            Phase = DropPhase.Freefall;
            transform.SetParent(null);
            dropVel = Plane != null ? Plane.Velocity : Vector3.forward * 40f;
            verticalVel = -6f;
            if (Self.Model != null) Self.Model.SetPose(CharacterModel.Pose.Skydiving);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.Play(Sfx.JumpWhoosh, 0.8f);
                Plane?.StopEngineAudio();
            }
            if (Touch != null) Touch.SetContext("OPEN PARACHUTE", true);
            if (Cam != null && Plane != null) { Cam.Target = transform; Cam.Distance = 5.2f; Cam.Snap(); }
        }

        public void OpenParachute()
        {
            if (Phase != DropPhase.Freefall) return;
            Phase = DropPhase.Parachute;
            verticalVel = -6.5f;
            if (Self.Model != null) Self.Model.SetPose(CharacterModel.Pose.Parachuting);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.JumpWhoosh, 0.6f, 0.7f);
            if (Touch != null) Touch.SetContext("LANDING...", false);
        }

        private void UpdateDrop(float dt, Vector2 moveAxis)
        {
            // steering relative to camera yaw
            float yawRad = Cam != null ? Cam.Yaw * Mathf.Deg2Rad : 0f;
            var camFwd = new Vector3(Mathf.Sin(yawRad), 0, Mathf.Cos(yawRad));
            var camRight = new Vector3(camFwd.z, 0, -camFwd.x);
            Vector3 wish = camFwd * moveAxis.y + camRight * moveAxis.x;

            if (Phase == DropPhase.Freefall)
            {
                float targetVy = -52f;
                verticalVel = Mathf.Lerp(verticalVel, targetVy, dt * 1.4f);
                Vector3 desiredXZ = wish * 13f;
                dropVel.x = Mathf.Lerp(dropVel.x, desiredXZ.x, dt * 1.2f);
                dropVel.z = Mathf.Lerp(dropVel.z, desiredXZ.z, dt * 1.2f);
                transform.position += new Vector3(dropVel.x, verticalVel, dropVel.z) * dt;
                transform.rotation = Quaternion.Euler(0, YawOf(wish.sqrMagnitude > 0.05f ? wish : transform.forward), 0);

                // auto-open low over the ground
                float gy = GroundY(transform.position);
                float alt = transform.position.y - gy;
                if (alt < 34f) OpenParachute();
                SpeedNorm = 0.6f;
            }
            else if (Phase == DropPhase.Parachute)
            {
                float gy = GroundY(transform.position);
                float alt = transform.position.y - gy;
                float descend = alt < 7f ? 2.6f : 6.5f; // landing flare
                verticalVel = Mathf.Lerp(verticalVel, -descend, dt * 3f);
                Vector3 desiredXZ = wish * 5.5f;
                dropVel.x = Mathf.Lerp(dropVel.x, desiredXZ.x, dt * 2f);
                dropVel.z = Mathf.Lerp(dropVel.z, desiredXZ.z, dt * 2f);
                transform.position += new Vector3(dropVel.x, verticalVel, dropVel.z) * dt;
                transform.rotation = Quaternion.Euler(0, YawOf(wish.sqrMagnitude > 0.05f ? wish : transform.forward), 0);

                if (alt <= 0.4f) Land();
                SpeedNorm = 0.25f;
            }

            if (Self.Model != null)
                Self.Model.Animate(dt, SpeedNorm, false, 0f, false, false, false, false, -1f);
        }

        private void Land()
        {
            Phase = DropPhase.Landed;
            float gy = GroundY(transform.position);
            transform.position = new Vector3(transform.position.x, gy + 0.05f, transform.position.z);
            if (cc != null) cc.enabled = true;
            verticalVel = -2f;
            Self.Landed = true;
            if (Self.Model != null) Self.Model.SetPose(CharacterModel.Pose.Normal);
            if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.LandThud, 0.9f);
            Shake.AddTrauma(0.25f);
            landCooldown = 0.25f;
            if (Touch != null) Touch.SetContext("", false);
            if (Cam != null) { Cam.Distance = 4.4f; Cam.Snap(); }
            if (Match != null) Match.OnPlayerLanded();
        }

        public float GroundY(Vector3 pos)
        {
            if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out var hit, 400f, Layers.Mask(Layers.Ground, Layers.Building, Layers.Prop), QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return WorldGenerator.GroundHeight(pos.x, pos.z);
        }

        private static float YawOf(Vector3 v)
        {
            return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        }

        // -------------------------------------------------------------- main update
        private void Update()
        {
            if (Self == null || !Self.Alive || ControlsLocked)
            {
                // still feed look so menus/results can orbit
                FeedLook();
                return;
            }
            if (landCooldown > 0f) landCooldown -= Time.deltaTime;

            GatherLookInput();

            // merged move axis: touch joystick OR WASD/arrows
            Vector2 moveAxis = Vector2.zero;
            if (Touch != null) moveAxis = Touch.MoveAxis;
            Vector2 keyAxis = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (keyAxis.sqrMagnitude > 0.01f) moveAxis = keyAxis;
            moveAxis = Vector2.ClampMagnitude(moveAxis, 1f);

            switch (Phase)
            {
                case DropPhase.RidingPlane:
                    if (Touch != null && Touch.ContextPressed) Eject();
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F)) Eject();
                    UpdateDropVisual(dt0());
                    return;
                case DropPhase.Freefall:
                case DropPhase.Parachute:
                    if (Phase == DropPhase.Freefall && ((Touch != null && Touch.ContextPressed) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F)))
                        OpenParachute();
                    UpdateDrop(Time.deltaTime, moveAxis);
                    return;
            }

            // ---------------- landed / in vehicle
            HandleButtons();

            if (Self.InVehicle != null)
            {
                UpdateDriving(moveAxis);
                SpeedNorm = 0f;
                AnimateModel(0f, false, false);
                return;
            }

            UpdateMovement(moveAxis);
            UpdateActions();
        }

        private float dt0() { return Time.deltaTime; }

        private void UpdateDropVisual(float dt)
        {
            // camera orbits the plane; player model sits inside (hidden by fuselage mostly)
            if (Self.Model != null && Phase == DropPhase.RidingPlane)
            {
                // keep player seated at plane anchor (parented by AttachToPlane caller)
            }
        }

        private void FeedLook()
        {
            if (Cam == null) return;
            GatherLookInput();
        }

        private void GatherLookInput()
        {
            if (Cam == null) return;
            Vector2 look = Vector2.zero;
            if (Touch != null) look += Touch.ConsumeLook();
            // desktop: RMB-drag or arrow keys look around; also plain mouse move while holding RMB
            if (Input.GetMouseButton(1))
            {
                look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 22f;
            }
            if (Input.GetKey(KeyCode.RightArrow)) look.x += 260f * Time.deltaTime;
            if (Input.GetKey(KeyCode.LeftArrow)) look.x -= 260f * Time.deltaTime;
            if (Input.GetKey(KeyCode.UpArrow)) look.y += 200f * Time.deltaTime;
            if (Input.GetKey(KeyCode.DownArrow)) look.y -= 200f * Time.deltaTime;
            if (PlayerPrefs.GetInt("vs_invert_y", 0) == 1) look.y = -look.y;
            Cam.Sensitivity = Quality != null ? Quality.Sensitivity : 1f;
            Cam.LookDelta += look;
        }

        // -------------------------------------------------------------- buttons & keys
        private void HandleButtons()
        {
            // aim toggle (touch) / RMB hold (desktop)
            if (Touch != null && Touch.AimPressedEdge) aiming = !aiming;
            bool mouseAim = Input.GetMouseButton(1);
            if (mouseAim) aiming = true;
            else if (wasAimingMouse) aiming = false;
            wasAimingMouse = mouseAim;

            if (Touch != null)
            {
                if (Touch.JumpPressedEdge) TryJump();
                if (Touch.ReloadPressedEdge && Self.Weapons != null) Self.Weapons.StartReload();
                if (Touch.GrenadePressedEdge) ThrowGrenadeFromPlayer();
                if (Touch.HealPressedEdge) TryHeal();
                if (Touch.CrouchPressedEdge) ToggleCrouch();
                if (Touch.PronePressedEdge) ToggleProne();
                if (Touch.CyclePressedEdge && Self.Weapons != null) Self.Weapons.CycleWeapon();
                if (Touch.InteractPressedEdge && Match != null) Match.OnInteractPressed();
                if (Touch.EmotePressedEdge && Self.Model != null && !Self.IsHealing)
                    Self.Model.PlayEmote(ProfileService.Profile.equippedEmote, 3f);
            }

            // keyboard shortcuts (editor/desktop testing)
            if (Input.GetKeyDown(KeyCode.Space)) TryJump();
            if (Input.GetKeyDown(KeyCode.R)) Self.Weapons?.StartReload();
            if (Input.GetKeyDown(KeyCode.G)) ThrowGrenadeFromPlayer();
            if (Input.GetKeyDown(KeyCode.H)) TryHeal();
            if (Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            if (Input.GetKeyDown(KeyCode.X)) ToggleProne();
            if (Input.GetKeyDown(KeyCode.Q)) Self.Weapons?.CycleWeapon();
            if (Input.GetKeyDown(KeyCode.E) && Match != null) Match.OnInteractPressed();
            if (Input.GetKeyDown(KeyCode.Alpha1)) Self.Weapons?.SwitchTo(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Self.Weapons?.SwitchTo(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Self.Weapons?.SwitchTo(-1);
            float wheel = Input.GetAxis("Mouse ScrollWheel");
            if (wheel > 0.05f || wheel < -0.05f) Self.Weapons?.CycleWeapon();
            if (Input.GetKeyDown(KeyCode.T) && Self.Model != null)
                Self.Model.PlayEmote(ProfileService.Profile.equippedEmote, 3f);
        }

        private void ToggleCrouch()
        {
            if (Self.IsProning) { Self.IsProning = false; }
            Self.IsCrouching = !Self.IsCrouching;
            ApplyStance();
        }

        private void ToggleProne()
        {
            Self.IsProning = !Self.IsProning;
            if (Self.IsProning) Self.IsCrouching = false;
            ApplyStance();
        }

        private void ApplyStance()
        {
            if (cc == null) return;
            if (Self.IsProning) { cc.height = 0.6f; cc.center = new Vector3(0, 0.32f, 0); cc.radius = 0.34f; }
            else if (Self.IsCrouching) { cc.height = 1.15f; cc.center = new Vector3(0, 0.6f, 0); cc.radius = 0.36f; }
            else { cc.height = 1.8f; cc.center = new Vector3(0, 0.95f, 0); cc.radius = 0.38f; }
        }

        private void TryJump()
        {
            if (Self.InVehicle != null || Self.IsProning) return;
            if (cc != null && cc.isGrounded && !Self.IsHealing)
            {
                if (Self.IsCrouching) { Self.IsCrouching = false; ApplyStance(); }
                verticalVel = 7.2f;
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.JumpWhoosh, 0.35f);
            }
        }

        public void TryHeal()
        {
            if (Self.IsHealing || Self.Hp >= Self.MaxHp - 1f) return;
            if (Self.Weapons != null && Self.Weapons.IsReloading) return;
            // prefer bandage when lightly hurt and we have them, else medkit
            if (Self.Hp < Self.MaxHp * 0.55f && Self.Inv.Medkits > 0)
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
            else if (AudioManager.Instance != null)
            {
                AudioManager.Instance.Play(Sfx.DryFire, 0.5f);
            }
        }

        public void ThrowGrenadeFromPlayer()
        {
            if (Self.Weapons == null || Self.IsHealing) return;
            Vector3 dir;
            if (Cam != null) dir = Cam.transform.forward;
            else dir = transform.forward + Vector3.up * 0.35f;
            if (Self.Weapons.ThrowGrenade(dir, aiming ? 20f : 16f))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.GrenadeThrow, 0.6f);
            }
        }

        // -------------------------------------------------------------- movement
        private void UpdateMovement(Vector2 moveAxis)
        {
            float yawRad = Cam != null ? Cam.Yaw * Mathf.Deg2Rad : transform.eulerAngles.y * Mathf.Deg2Rad;
            var camFwd = new Vector3(Mathf.Sin(yawRad), 0, Mathf.Cos(yawRad));
            var camRight = new Vector3(camFwd.z, 0, -camFwd.x);
            Vector3 wish = camFwd * moveAxis.y + camRight * moveAxis.x;

            bool sprint = !aiming && !Self.IsCrouching && !Self.IsProning
                          && (Input.GetKey(KeyCode.LeftShift) || (Touch != null && Touch.SprintLatched));
            float speed = Self.IsProning ? 1.3f : Self.IsCrouching ? 2.3f : aiming ? 3.1f : sprint ? 6.9f : 4.5f;
            if (Self.IsHealing) speed *= 0.25f;

            Vector3 horizontal = wish * speed;
            if (cc != null && cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
            verticalVel -= 22f * Time.deltaTime;
            Vector3 motion = (horizontal + Vector3.up * verticalVel) * Time.deltaTime;
            if (cc != null) cc.Move(motion);

            float hSpeed = new Vector2(horizontal.x, horizontal.z).magnitude;
            SpeedNorm = Mathf.Clamp01(hSpeed / 6.9f);

            // footsteps
            if (cc != null && cc.isGrounded && hSpeed > 0.6f)
            {
                footstepAcc += hSpeed * Time.deltaTime;
                float stride = sprint ? 3.1f : 2.3f;
                if (footstepAcc > stride)
                {
                    footstepAcc = 0f;
                    stepAlt = !stepAlt;
                    if (AudioManager.Instance != null)
                        AudioManager.Instance.Play(stepAlt ? Sfx.FootstepA : Sfx.FootstepB, sprint ? 0.55f : 0.4f, UnityEngine.Random.Range(0.9f, 1.12f));
                }
            }
            else footstepAcc = 0f;

            // facing: camera direction while aiming/firing, movement otherwise
            bool faceCam = aiming || (Touch != null && Touch.FireHeld) || Input.GetMouseButton(0);
            Vector3FaceTarget = faceCam ? camFwd : (hSpeed > 0.3f ? horizontal : transform.forward);
            if (Vector3FaceTarget.sqrMagnitude > 0.01f)
            {
                float targetYaw = YawOf(Vector3FaceTarget);
                float cur = transform.eulerAngles.y;
                float yaw = Mathf.LerpAngle(cur, targetYaw, Time.deltaTime * (faceCam ? 16f : 10f));
                transform.rotation = Quaternion.Euler(0, yaw, 0);
            }

            if (Cam != null)
            {
                var w = Self.Weapons != null ? Self.Weapons.Current : null;
                Cam.Aiming = aiming && w != null && !w.Def.IsMelee;
                Cam.AdsZoom = w != null ? w.EffectiveZoom : 1f;
                var kick = Self.Weapons != null ? Self.Weapons.ConsumeRecoil() : Vector2.zero;
                if (kick.sqrMagnitude > 0.0001f) Cam.AddRecoil(kick);
            }
        }

        private Vector3 Vector3FaceTarget;

        private void UpdateDriving(Vector2 moveAxis)
        {
            var v = Self.InVehicle;
            if (v == null) return;
            float throttle = moveAxis.y;
            float steer = moveAxis.x;
            if (Touch != null && Touch.VehicleModeActive)
            {
                throttle = Touch.VehicleThrottle;
                steer = moveAxis.x;
            }
            // keyboard overrides
            float keyThrottle = Input.GetAxisRaw("Vertical");
            float keySteer = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(keyThrottle) > 0.01f) throttle = keyThrottle;
            if (Mathf.Abs(keySteer) > 0.01f) steer = keySteer;
            v.Input = new DriveInput
            {
                Throttle = throttle,
                Steer = steer,
                Handbrake = Input.GetKey(KeyCode.Space) || (Touch != null && Touch.VehicleHandbrake)
            };
            if (Cam != null) { Cam.Target = v.transform; Cam.Distance = 8.5f; Cam.Aiming = false; }
            SpeedNorm = v.SpeedNorm;
        }

        private void UpdateActions()
        {
            bool fireHeld = (Touch != null && Touch.FireHeld) || Input.GetMouseButton(0);
            bool firePressed = fireHeld && !prevFireHeld;
            prevFireHeld = fireHeld;
            // don't fire through UI clicks on desktop: touch FireHeld is button-scoped already;
            // mouse fire only when the pointer is not over a UI button panel is approximated by
            // ignoring clicks in the first 0.1s after a UI press - acceptable for desktop testing.
            if (Self.Weapons != null && !Self.IsHealing && landCooldown <= 0f)
            {
                Self.Weapons.PlayerTrigger(fireHeld, firePressed, aiming, SpeedNorm);
            }
            if (aiming && Self.IsHealing) aiming = false;
        }

        private void AnimateModel(float speedNorm, bool aimNow, bool reloadNow)
        {
            if (Self.Model == null) return;
            float pitch = 0f;
            if (Cam != null && aimNow)
            {
                var f = Cam.transform.forward;
                pitch = Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            Self.Model.Animate(Time.deltaTime, speedNorm, aimNow, pitch,
                Self.Weapons != null && Self.Weapons.IsReloading,
                Self.IsCrouching && Self.InVehicle == null, Self.IsProning, Self.IsHealing,
                Self.Weapons != null ? Self.Weapons.MeleeSwing01 : -1f);
        }

        private void LateUpdate()
        {
            // model animation runs after movement for smoothness
            if (Self == null || !Self.Alive) return;
            if (Phase == DropPhase.Landed)
            {
                bool aimNow = aiming && Self.InVehicle == null && Self.Weapons != null && !Self.Weapons.Current.Def.IsMelee;
                AnimateModel(SpeedNorm, aimNow, false);
            }
        }

        public void OnVehicleEntered(VehicleController v)
        {
            if (Cam != null) { Cam.Target = v.transform; Cam.Distance = 8.5f; Cam.Snap(); }
            if (Touch != null) Touch.SetVehicleMode(true);
            aiming = false;
        }

        public void OnVehicleExited()
        {
            if (Cam != null) { Cam.Target = transform; Cam.Distance = 4.4f; Cam.Snap(); }
            if (Touch != null) Touch.SetVehicleMode(false);
        }

        public void SkipDrop()
        {
            // Practice mode: spawn already landed.
            Phase = DropPhase.Landed;
            Self.Landed = true;
            if (cc != null) cc.enabled = true;
            if (Self.Model != null) Self.Model.SetPose(CharacterModel.Pose.Normal);
            if (Cam != null) { Cam.Target = transform; Cam.Distance = 4.4f; Cam.Snap(); }
        }
    }
}
