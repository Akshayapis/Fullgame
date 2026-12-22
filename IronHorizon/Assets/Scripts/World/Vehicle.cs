using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Combat;

namespace IronHorizon.World
{
    public interface IDriver
    {
        string DriverId { get; }
        Transform DriverTransform { get; }
        void OnEnterVehicle(Vehicle vehicle);
        void OnExitVehicle();
        void GetVehicleInput(out float throttle, out float steer, out bool brake, out bool boost);
    }

    /// <summary>Driveable buggy, jeep, sedan and motorcycle with fuel, damage and AI autopilot support.</summary>
    public class Vehicle : MonoBehaviour, IDamageable
    {
        public VehicleType Type;
        public string VehicleId = "";
        public float MaxSpeed = 28f;
        public float Acceleration = 22f;
        public float TurnSpeed = 90f;
        public float MaxHealth = 350f;
        public float Health { get; private set; }
        public float Fuel { get; private set; }
        public float MaxFuel = 100f;
        public bool Occupied { get { return _driver != null; } }
        public IDriver Driver { get { return _driver; } }
        public bool IsAlive { get { return Health > 0f; } }
        public float CurrentHealth { get { return Health; } }
        public Vector3 WorldPosition { get { return transform.position; } }
        public string EntityId { get { return VehicleId; } }

        private IDriver _driver;
        private Rigidbody _rb;
        private Transform[] _wheels;
        private float _wheelSpin;
        private float _aiThrottle;
        private float _aiSteer;
        private bool _aiBrake;
        private AudioManager _audio;
        private bool _destroyed;

        public static Vehicle Create(VehicleType type, Vector3 position, float yaw, Transform parent)
        {
            GameObject go = new GameObject("Vehicle_" + type);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.SetParent(parent, false);
            go.layer = GameConstants.LayerVehicle;
            Vehicle v = go.AddComponent<Vehicle>();
            v.Type = type;
            v.VehicleId = "V-" + go.GetInstanceID();
            v.BuildModel();
            v.ConfigureStats();
            v.Health = v.MaxHealth;
            v.Fuel = v.MaxFuel;
            return v;
        }

        private void ConfigureStats()
        {
            switch (Type)
            {
                case VehicleType.Buggy: MaxSpeed = 30f; Acceleration = 26f; TurnSpeed = 115f; MaxHealth = 240f; break;
                case VehicleType.Jeep: MaxSpeed = 26f; Acceleration = 20f; TurnSpeed = 85f; MaxHealth = 380f; break;
                case VehicleType.Sedan: MaxSpeed = 34f; Acceleration = 24f; TurnSpeed = 95f; MaxHealth = 280f; break;
                default: MaxSpeed = 38f; Acceleration = 30f; TurnSpeed = 135f; MaxHealth = 160f; break;
            }
        }

        private void BuildModel()
        {
            bool bike = Type == VehicleType.Motorcycle;
            float w = bike ? 0.7f : (Type == VehicleType.Buggy ? 2.1f : 2.2f);
            float l = bike ? 2.4f : (Type == VehicleType.Jeep ? 4.5f : 4.2f);
            float bodyH = bike ? 0.6f : 0.85f;
            Color bodyColor = Type == VehicleType.Jeep ? new Color(0.30f, 0.36f, 0.26f)
                            : Type == VehicleType.Buggy ? new Color(0.68f, 0.44f, 0.16f)
                            : Type == VehicleType.Sedan ? new Color(0.24f, 0.34f, 0.48f)
                            : new Color(0.62f, 0.16f, 0.14f);
            Material bodyMat = Utilities.GetSolidMaterial(bodyColor);
            Material glassMat = Utilities.GetSolidMaterial(new Color(0.16f, 0.24f, 0.32f, 0.75f), true);
            Material tireMat = Utilities.GetSolidMaterial(new Color(0.10f, 0.11f, 0.12f));

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Chassis";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            body.transform.localScale = new Vector3(w, bodyH, l);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Object.Destroy(body.GetComponent<Collider>());

            if (!bike)
            {
                GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cabin.name = "Cabin";
                cabin.transform.SetParent(transform, false);
                cabin.transform.localPosition = new Vector3(0f, 1.55f, -0.25f);
                cabin.transform.localScale = new Vector3(w * 0.88f, 0.65f, l * 0.48f);
                cabin.GetComponent<Renderer>().sharedMaterial = glassMat;
                Object.Destroy(cabin.GetComponent<Collider>());
            }

            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.05f, 0f);
            col.size = new Vector3(w + 0.2f, 1.9f, l + 0.2f);

            int wheelCount = bike ? 2 : 4;
            _wheels = new Transform[wheelCount];
            float wheelR = bike ? 0.42f : 0.46f;
            for (int i = 0; i < wheelCount; i++)
            {
                GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.name = "Wheel_" + i;
                wheel.transform.SetParent(transform, false);
                float sx = bike ? 0f : (i % 2 == 0 ? -w * 0.52f : w * 0.52f);
                float sz = bike ? (i == 0 ? -l * 0.36f : l * 0.36f) : (i < 2 ? l * 0.34f : -l * 0.34f);
                wheel.transform.localPosition = new Vector3(sx, wheelR, sz);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                wheel.transform.localScale = new Vector3(wheelR * 2f, 0.28f, wheelR * 2f);
                wheel.GetComponent<Renderer>().sharedMaterial = tireMat;
                Object.Destroy(wheel.GetComponent<Collider>());
                _wheels[i] = wheel.transform;
            }

            // Headlights
            GameObject light = GameObject.CreatePrimitive(PrimitiveType.Cube);
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0f, 1.0f, l * 0.5f);
            light.transform.localScale = new Vector3(w * 0.75f, 0.14f, 0.08f);
            light.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(1f, 0.94f, 0.72f));
            Object.Destroy(light.GetComponent<Collider>());

            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = bike ? 220f : 750f;
            _rb.drag = 0.65f;
            _rb.angularDrag = 2f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _audio = ServiceLocator.Get<AudioManager>();
        }

        public bool TryEnter(IDriver driver)
        {
            if (Occupied || _destroyed || driver == null) return false;
            if (Vector3.Distance(driver.DriverTransform.position, transform.position) > 6f) return false;
            _driver = driver;
            driver.OnEnterVehicle(this);
            return true;
        }

        public void Exit(Vector3 sideOffset)
        {
            if (_driver == null) return;
            IDriver old = _driver;
            _driver = null;
            old.OnExitVehicle();
            if (old.DriverTransform != null)
                old.DriverTransform.position = transform.position + transform.TransformDirection(sideOffset) + Vector3.up * 1.2f;
            if (_audio != null) _audio.SetEngine(0f, false);
        }

        public void SetAIInput(float throttle, float steer, bool brake)
        {
            _aiThrottle = throttle;
            _aiSteer = steer;
            _aiBrake = brake;
        }

        private void FixedUpdate()
        {
            if (_destroyed || _rb == null) return;
            float throttle = 0f, steer = 0f;
            bool brake = false, boost = false;

            if (_driver != null)
            {
                _driver.GetVehicleInput(out throttle, out steer, out brake, out boost);
                throttle *= Mathf.Clamp01(Fuel / 12f);
            }
            else
            {
                throttle = _aiThrottle;
                steer = _aiSteer;
                brake = _aiBrake;
            }

            float forwardSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            float topSpeed = MaxSpeed * (boost && Fuel > 5f ? 1.28f : 1f);

            if (brake) _rb.velocity = Vector3.Lerp(_rb.velocity, Vector3.zero, Time.fixedDeltaTime * 5f);
            else if (Mathf.Abs(throttle) > 0.05f && (Fuel > 0f || throttle < 0f))
            {
                if (throttle > 0f) Fuel = Mathf.Max(0f, Fuel - Time.fixedDeltaTime * (1.6f + throttle * 2.6f));
                Vector3 force = transform.forward * throttle * Acceleration * _rb.mass * 0.28f;
                if (forwardSpeed < topSpeed || throttle < 0f) _rb.AddForce(force, ForceMode.Force);
            }

            if (Mathf.Abs(steer) > 0.02f && forwardSpeed > 0.5f)
            {
                float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 10f);
                transform.Rotate(Vector3.up, steer * TurnSpeed * speedFactor * Time.fixedDeltaTime * (forwardSpeed < 0f ? -1f : 1f));
            }

            // Lateral friction so vehicles do not slide endlessly
            Vector3 lateral = transform.right * Vector3.Dot(_rb.velocity, transform.right);
            _rb.velocity -= lateral * Mathf.Min(1f, Time.fixedDeltaTime * 6f);
            _wheelSpin += forwardSpeed * Time.fixedDeltaTime * 2.2f;
        }

        private void Update()
        {
            if (_wheels != null)
            {
                for (int i = 0; i < _wheels.Length; i++)
                {
                    Quaternion steerQ = i < 2 ? Quaternion.Euler(0f, _aiSteer * 20f, 0f) : Quaternion.identity;
                    _wheels[i].localRotation = steerQ * Quaternion.Euler(0f, 0f, 90f + _wheelSpin * Mathf.Rad2Deg);
                }
            }
            if (_audio != null && _driver != null)
                _audio.SetEngine(Mathf.Clamp01(_rb.velocity.magnitude / MaxSpeed), true);
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (_destroyed || info == null) return;
            Health -= info.amount;
            if (Health <= 0f)
            {
                Health = 0f;
                _destroyed = true;
                CombatEffects fx = CombatEffects.Instance;
                if (fx != null) fx.SpawnExplosion(transform.position, 9f);
                if (Occupied)
                {
                    IDriver d = _driver;
                    Exit(new Vector3(2.2f, 0f, 0f));
                    HealthComponent hc = d.DriverTransform != null ? d.DriverTransform.GetComponentInParent<HealthComponent>() : null;
                    if (hc != null) hc.ApplyDamage(new DamageInfo(140f, DamageCause.Vehicle, info.attackerId, info.attackerName));
                }
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                if (_audio != null) _audio.SetEngine(0f, false);
                Destroy(gameObject, 3f);
            }
        }
    }

    public static class VehicleSpawner
    {
        public static Vehicle[] SpawnAll(WorldContext ctx, Transform parent, int maxVehicles, System.Random rng)
        {
            int count = Mathf.Min(maxVehicles, ctx.VehicleSpawns.Count);
            Vehicle[] vehicles = new Vehicle[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 pos = ctx.VehicleSpawns[i];
                float yaw = (float)(rng.NextDouble() * 360);
                VehicleType type = (VehicleType)(i % 4);
                vehicles[i] = Vehicle.Create(type, pos, yaw, parent);
            }
            return vehicles;
        }
    }
}
