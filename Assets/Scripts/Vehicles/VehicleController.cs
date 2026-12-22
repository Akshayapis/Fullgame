using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    public struct DriveInput
    {
        public float Throttle;   // -1..1
        public float Steer;      // -1..1
        public bool Handbrake;
    }

    /// <summary>
    /// Arcade vehicle: throttle/steer physics on a ground-raycast chassis,
    /// spinning/steering wheels, engine audio, vehicle damage + explosion,
    /// run-over damage, and enter/exit for both the player and AI drivers.
    /// </summary>
    public class VehicleController : MonoBehaviour
    {
        public VehicleKind Kind;
        public float Hp = 420f;
        public float MaxHp = 420f;
        public bool Destroyed;
        public bool EngineRunning;
        public Combatant Driver;
        public DriveInput Input;
        public float Speed;          // m/s (+ forward)
        public float MaxSpeed = 28f;
        public float Acceleration = 13f;
        public float TurnRate = 1.9f;

        private Transform[] frontWheelPivots;
        private Transform[] wheelSpinners;
        private Transform driverSeat;
        private AudioSource engineAudio;
        private float wheelSpin;
        private float smokeTimer;
        private readonly List<Material> ownMaterials = new List<Material>();
        private bool exploded;

        public float SpeedNorm => MaxSpeed > 0f ? Mathf.Abs(Speed) / MaxSpeed : 0f;
        public bool Occupied => Driver != null;

        public static VehicleController Spawn(VehicleKind kind, Vector3 pos, float rotY, Transform parent)
        {
            var go = new GameObject("Vehicle_" + kind);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, rotY, 0);
            var v = go.AddComponent<VehicleController>();
            v.Kind = kind;
            v.BuildModel(kind);
            return v;
        }

        private Material OwnMat(Color c, float metallic = 0.15f, float smooth = 0.45f)
        {
            var m = new Material(Shader.Find("Standard"));
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            ownMaterials.Add(m);
            return m;
        }

        private void BuildModel(VehicleKind kind)
        {
            float bodyY = 0.85f;
            Color paint = kind == VehicleKind.Truck ? new Color(0.75f, 0.72f, 0.68f)
                : kind == VehicleKind.Sedan ? new Color(0.55f, 0.12f, 0.12f)
                : kind == VehicleKind.Buggy ? new Color(0.9f, 0.55f, 0.06f)
                : new Color(0.85f, 0.42f, 0.06f);
            var matPaint = OwnMat(paint, 0.35f, 0.35f);
            var matDark = OwnMat(new Color(0.08f, 0.08f, 0.09f), 0.3f, 0.6f);
            var matGlass = OwnMat(new Color(0.1f, 0.2f, 0.3f), 0.8f, 0.15f);
            var matTyre = OwnMat(new Color(0.05f, 0.05f, 0.05f), 0f, 0.9f);
            var matHub = OwnMat(new Color(0.6f, 0.6f, 0.62f), 0.7f, 0.3f);
            var matLight = OwnMat(new Color(1f, 0.9f, 0.6f), 0.2f, 0.2f);
            matLight.EnableKeyword("_EMISSION");
            matLight.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.5f) * 0.8f);

            float len, wid;
            var wheels = new List<Transform>();
            var frontPivots = new List<Transform>();
            float wheelR, wheelbase, trackHalf;

            switch (kind)
            {
                case VehicleKind.Buggy:
                    len = 3.4f; wid = 1.75f; wheelR = 0.42f; wheelbase = 2.3f; trackHalf = 0.82f;
                    MaxSpeed = 33f; Acceleration = 17f; TurnRate = 2.4f;
                    Dyn.Box(gameObject, matPaint, new Vector3(0, 0.75f, 0), new Vector3(1.6f, 0.5f, 3.2f), "BuggyBody");
                    Dyn.Box(gameObject, matDark, new Vector3(0, 1.05f, -0.3f), new Vector3(1.5f, 0.25f, 1.4f), "Seats");
                    // roll cage
                    foreach (float sx in new float[] { -1f, 1f })
                    {
                        var bar = Dyn.Box(gameObject, matDark, new Vector3(sx * 0.72f, 1.45f, -0.2f), new Vector3(0.08f, 1.1f, 0.08f), "CagePost");
                        bar.transform.localRotation = Quaternion.Euler(-18f, 0, 0);
                    }
                    Dyn.Box(gameObject, matDark, new Vector3(0, 1.95f, -0.45f), new Vector3(1.5f, 0.08f, 0.08f), "CageTop");
                    Dyn.Box(gameObject, matPaint, new Vector3(0, 0.95f, 1.55f), new Vector3(1.4f, 0.35f, 0.5f), "Hood");
                    driverSeat = Seat(-0.42f, 1.05f, -0.35f);
                    break;
                case VehicleKind.Truck:
                    len = 6.6f; wid = 2.25f; wheelR = 0.52f; wheelbase = 4.2f; trackHalf = 1.0f;
                    MaxSpeed = 21f; Acceleration = 9f; TurnRate = 1.3f;
                    Dyn.Box(gameObject, matPaint, new Vector3(0, 1.25f, 1.9f), new Vector3(2.1f, 1.5f, 2.4f), "Cab");
                    Dyn.Box(gameObject, matGlass, new Vector3(0, 1.55f, 3.05f), new Vector3(1.9f, 0.7f, 0.1f), "Windshield");
                    Dyn.Box(gameObject, OwnMat(new Color(0.65f, 0.63f, 0.58f), 0.2f, 0.6f), new Vector3(0, 1.7f, -1.7f), new Vector3(2.2f, 2.2f, 3.6f), "Cargo");
                    driverSeat = Seat(-0.55f, 1.35f, 2.1f);
                    break;
                case VehicleKind.Sedan:
                    len = 4.5f; wid = 1.85f; wheelR = 0.36f; wheelbase = 2.9f; trackHalf = 0.85f;
                    MaxSpeed = 36f; Acceleration = 15f; TurnRate = 2.0f;
                    Dyn.Box(gameObject, matPaint, new Vector3(0, bodyY, 0), new Vector3(1.8f, 0.62f, 4.4f), "SedanBody");
                    Dyn.Box(gameObject, matGlass, new Vector3(0, 1.45f, -0.15f), new Vector3(1.62f, 0.55f, 2.1f), "Cabin");
                    Dyn.Box(gameObject, matPaint, new Vector3(0, 1.78f, -0.15f), new Vector3(1.66f, 0.1f, 2.2f), "Roof");
                    driverSeat = Seat(-0.45f, 1.12f, 0.35f);
                    break;
                default: // Jeep
                    len = 4.3f; wid = 1.95f; wheelR = 0.44f; wheelbase = 2.8f; trackHalf = 0.92f;
                    MaxSpeed = 29f; Acceleration = 14f; TurnRate = 2.1f;
                    Dyn.Box(gameObject, matPaint, new Vector3(0, bodyY, 0), new Vector3(1.85f, 0.7f, 4.2f), "JeepBody");
                    Dyn.Box(gameObject, matDark, new Vector3(0, 1.8f, -0.55f), new Vector3(1.8f, 0.1f, 2.0f), "SoftTop");
                    foreach (float sx in new float[] { -1f, 1f })
                        Dyn.Box(gameObject, matDark, new Vector3(sx * 0.86f, 1.45f, -0.4f), new Vector3(0.08f, 0.9f, 0.08f), "TopPost");
                    Dyn.Box(gameObject, matDark, new Vector3(0, 1.15f, 2.12f), new Vector3(1.5f, 0.6f, 0.08f), "Grille");
                    // spare wheel at back
                    var spare = Dyn.Mesh(gameObject, matTyre, MeshLib.Cylinder, new Vector3(0, 1.15f, -2.22f), new Vector3(0.85f, 0.3f, 0.85f), "SpareWheel");
                    spare.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                    driverSeat = Seat(-0.48f, 1.18f, 0.55f);
                    break;
            }

            // headlights / taillights
            foreach (float sx in new float[] { -1f, 1f })
            {
                Dyn.Box(gameObject, matLight, new Vector3(sx * wid * 0.32f, bodyY + 0.1f, len / 2f + 0.02f), new Vector3(0.34f, 0.18f, 0.06f), "Headlight");
                Dyn.Box(gameObject, OwnMat(new Color(0.8f, 0.08f, 0.08f), 0.2f, 0.3f), new Vector3(sx * wid * 0.32f, bodyY + 0.1f, -len / 2f - 0.02f), new Vector3(0.34f, 0.16f, 0.06f), "Taillight");
            }
            // bumpers
            Dyn.Box(gameObject, matDark, new Vector3(0, bodyY - 0.25f, len / 2f + 0.14f), new Vector3(wid - 0.2f, 0.22f, 0.24f), "FrontBumper");
            Dyn.Box(gameObject, matDark, new Vector3(0, bodyY - 0.25f, -len / 2f - 0.14f), new Vector3(wid - 0.2f, 0.22f, 0.24f), "RearBumper");

            // wheels
            var wheelPos = new Vector3[]
            {
                new Vector3(-trackHalf, wheelR, wheelbase / 2f), new Vector3(trackHalf, wheelR, wheelbase / 2f),
                new Vector3(-trackHalf, wheelR, -wheelbase / 2f), new Vector3(trackHalf, wheelR, -wheelbase / 2f),
            };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("WheelPivot" + i);
                pivot.transform.SetParent(gameObject);
                pivot.transform.localPosition = wheelPos[i];
                var spin = new GameObject("WheelSpin");
                spin.transform.SetParent(pivot);
                var tyre = Dyn.Mesh(spin, matTyre, MeshLib.Cylinder, Vector3.zero, new Vector3(wheelR * 2f, 0.3f, wheelR * 2f), "Tyre");
                tyre.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var hub = Dyn.Mesh(spin, matHub, MeshLib.Cylinder, Vector3.zero, new Vector3(wheelR * 1.1f, 0.34f, wheelR * 1.1f), "Hub");
                hub.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                wheels.Add(spin.transform);
                if (i < 2) frontPivots.Add(pivot.transform);
            }
            wheelSpinners = wheels.ToArray();
            frontWheelPivots = frontPivots.ToArray();

            // chassis collider + layer
            var bc = gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(wid, 1.3f, len);
            bc.center = new Vector3(0, 0.95f, 0);
            gameObject.layer = Layers.Vehicle;
            foreach (Transform ch in transform) if (ch.gameObject.layer == 0) ch.gameObject.layer = Layers.Vehicle;
            driverSeat.gameObject.layer = Layers.Vehicle;
        }

        private Transform Seat(float x, float y, float z)
        {
            var s = new GameObject("DriverSeat");
            s.transform.SetParent(gameObject);
            s.transform.localPosition = new Vector3(x, y, z);
            return s.transform;
        }

        public Transform DriverSeat => driverSeat;

        public bool TryEnter(Combatant actor)
        {
            if (Driver != null || Destroyed || actor == null || !actor.Alive) return false;
            Driver = actor;
            actor.InVehicle = this;
            EngineRunning = true;
            var cc = actor.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            if (driverSeat != null)
            {
                actor.transform.SetParent(driverSeat);
                actor.transform.localPosition = Vector3.zero;
                actor.transform.localRotation = Quaternion.identity;
            }
            actor.IsCrouching = true; // seated pose
            StartEngineAudio();
            return true;
        }

        public void ExitVehicle()
        {
            if (Driver == null) return;
            var actor = Driver;
            Driver = null;
            EngineRunning = false;
            Speed = 0f;
            Input = default(DriveInput);
            StopEngineAudio();
            actor.InVehicle = null;
            actor.IsCrouching = false;
            actor.transform.SetParent(null);
            Vector3 side = transform.position + transform.right * 2.4f;
            float gy = GroundYAt(side);
            actor.transform.position = new Vector3(side.x, gy + 0.1f, side.z);
            actor.transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + 90f, 0);
            var cc = actor.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
        }

        private float GroundYAt(Vector3 pos)
        {
            if (Physics.Raycast(pos + Vector3.up * 4f, Vector3.down, out var hit, 12f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return pos.y;
        }

        private void StartEngineAudio()
        {
            if (engineAudio == null && AudioManager.Instance != null)
            {
                engineAudio = AudioManager.Instance.CreateLoopSource("Engine_" + Kind, Sfx.EngineLoop, true, 0.4f);
                engineAudio.transform.SetParent(transform);
                engineAudio.transform.localPosition = Vector3.zero;
            }
            if (engineAudio != null && !engineAudio.isPlaying) engineAudio.Play();
        }

        private void StopEngineAudio()
        {
            if (engineAudio != null) engineAudio.Stop();
        }

        public void TakeDamage(float amount, Combatant attacker)
        {
            if (Destroyed || amount <= 0f) return;
            Hp -= amount;
            if (Hp <= 0f)
            {
                Hp = 0f;
                Explode(attacker);
            }
        }

        private void Explode(Combatant attacker)
        {
            if (exploded) return;
            exploded = true;
            Destroyed = true;
            Effects.Explosion(transform.position + Vector3.up);
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayAt(Sfx.Explosion, transform.position, 1.2f, 0.9f, 340f);
            // char materials
            foreach (var m in ownMaterials) { m.color = new Color(0.08f, 0.07f, 0.07f); }
            transform.rotation *= Quaternion.Euler(2f, 0, 3f);
            if (MatchManager.ActiveCombatants != null)
            {
                foreach (var c in MatchManager.ActiveCombatants)
                {
                    if (c == null || !c.Alive) continue;
                    float d = Vector3.Distance(c.transform.position, transform.position);
                    if (d < 14f)
                    {
                        c.TakeDamage(Mathf.Lerp(120f, 15f, d / 14f), attacker, false, transform.position, "Explosion");
                    }
                }
            }
            if (Driver != null) ExitVehicle();
            Speed = 0f;
            StopEngineAudio();
        }

        private void Update()
        {
            AnimateWheels();

            if (Destroyed) return;

            // damage smoke
            if (Hp < MaxHp * 0.35f)
            {
                smokeTimer -= Time.deltaTime;
                if (smokeTimer <= 0f)
                {
                    smokeTimer = 0.14f;
                    Effects.Impact(transform.position + Vector3.up * 1.8f + transform.forward * 1.2f,
                        new Color(0.25f, 0.24f, 0.24f));
                }
            }

            if (Driver == null)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, 10f * Time.deltaTime);
                if (Mathf.Abs(Speed) > 0.05f) MoveChassis(Time.deltaTime);
                return;
            }

            float dt = Time.deltaTime;
            float throttle = Mathf.Clamp(Input.Throttle, -1f, 1f);
            float steer = Mathf.Clamp(Input.Steer, -1f, 1f);

            // engine
            if (throttle > 0f) Speed += Acceleration * throttle * dt;
            else if (throttle < 0f)
            {
                if (Speed > 0.5f) Speed += Acceleration * 1.6f * throttle * dt; // braking
                else Speed += Acceleration * 0.55f * throttle * dt;             // reverse
            }
            // drag / rolling resistance / handbrake
            Speed -= Speed * 0.35f * dt;
            if (Input.Handbrake) Speed = Mathf.MoveTowards(Speed, 0f, 22f * dt);
            Speed = Mathf.Clamp(Speed, -MaxSpeed * 0.38f, MaxSpeed);

            // steering (turn rate rises with speed, falls at very high speed)
            float speedFactor = Mathf.Clamp01(Mathf.Abs(Speed) / 6f) * (1f - SpeedNorm * 0.35f);
            float yaw = steer * TurnRate * speedFactor * dt * Mathf.Sign(Speed >= 0f ? 1f : -1f);
            if (Mathf.Abs(Speed) > 0.1f)
                transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + yaw * Mathf.Rad2Deg, 0);

            // crash check ahead
            if (Mathf.Abs(Speed) > 7f)
            {
                Vector3 probe = transform.position + Vector3.up * 0.9f + transform.forward * Mathf.Sign(Speed) * 3.2f;
                if (Physics.Raycast(probe - transform.forward * 1.6f, transform.forward * Mathf.Sign(Speed), out var hit, 2.2f,
                        Layers.Mask(Layers.Building, Layers.Prop, Layers.Tree), QueryTriggerInteraction.Ignore))
                {
                    TakeDamage(Mathf.Abs(Speed) * 2.2f, Driver);
                    Speed *= 0.25f;
                    Effects.Impact(hit.point, new Color(0.8f, 0.7f, 0.5f));
                }
            }

            MoveChassis(dt);
            RunOverCheck();

            if (engineAudio != null && engineAudio.isPlaying)
            {
                engineAudio.pitch = 0.65f + SpeedNorm * 1.35f + Mathf.Abs(throttle) * 0.35f;
                engineAudio.volume = 0.28f + Mathf.Abs(throttle) * 0.4f;
            }
        }

        private void MoveChassis(float dt)
        {
            Vector3 fwd = transform.forward;
            Vector3 newPos = transform.position + fwd * (Speed * dt);
            // ground snap + align to slope
            Vector3 from = newPos + Vector3.up * 3f;
            if (Physics.Raycast(from, Vector3.down, out var hit, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                newPos.y = hit.point.y + 0.12f;
                // tilt toward ground normal (partial)
                Vector3 desiredUp = Vector3.Lerp(Vector3.up, hit.normal, 0.55f).normalized;
                Vector3 flatFwd = Vector3.ProjectOnPlane(fwd, desiredUp).normalized;
                if (flatFwd.sqrMagnitude > 0.01f)
                {
                    var targetRot = Quaternion.LookRotation(flatFwd, desiredUp);
                    float yawNow = transform.eulerAngles.y;
                    var yawOnly = Quaternion.Euler(0, yawNow, 0);
                    transform.rotation = Quaternion.Slerp(yawOnly, targetRot, Mathf.Clamp01(Time.deltaTime * 5f));
                    // re-apply pure yaw next frames via euler read: keep yaw by projecting
                }
            }
            transform.position = newPos;
        }

        private void RunOverCheck()
        {
            if (Mathf.Abs(Speed) < 6f || MatchManager.ActiveCombatants == null) return;
            foreach (var c in MatchManager.ActiveCombatants)
            {
                if (c == null || !c.Alive || c == Driver || c.InVehicle != null) continue;
                Vector3 local = transform.InverseTransformPoint(c.transform.position);
                if (Mathf.Abs(local.x) < 1.5f && local.z > 0f && local.z < 3.6f && Mathf.Abs(Speed) > 6f)
                {
                    c.TakeDamage(65f, Driver, false, c.transform.position, "Vehicle");
                    c.ExternalVelocity += transform.forward * 9f + Vector3.up * 4f;
                }
            }
        }

        private void AnimateWheels()
        {
            if (wheelSpinners == null) return;
            wheelSpin += Speed * Time.deltaTime * 2.2f;
            foreach (var w in wheelSpinners)
            {
                if (w != null) w.localRotation = Quaternion.Euler(wheelSpin, 0, 0);
            }
            float steerVis = Driver != null ? Mathf.Clamp(Input.Steer, -1f, 1f) : 0f;
            if (frontWheelPivots != null)
            {
                foreach (var p in frontWheelPivots)
                    if (p != null) p.localRotation = Quaternion.Euler(0, steerVis * 32f, 0);
            }
        }

        private void OnDestroy()
        {
            StopEngineAudio();
        }
    }
}
