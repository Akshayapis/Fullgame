using System;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.World
{
    /// <summary>Multi-phase shrinking safe zone with blue wall visuals and escalating zone damage.</summary>
    public class SafeZone : MonoBehaviour
    {
        public event Action<int> OnPhaseChanged;
        public event Action OnShrinkStarted;

        private static readonly int[] WaitSeconds = { 45, 40, 35, 30, 25, 20, 15, 12 };
        private static readonly int[] ShrinkSeconds = { 65, 60, 55, 50, 45, 40, 32, 25 };
        private static readonly float[] RadiusFractions = { 1f, 0.70f, 0.50f, 0.35f, 0.23f, 0.14f, 0.08f, 0.025f };
        private static readonly float[] DamagePerSec = { 1f, 2f, 4f, 7f, 11f, 18f, 28f, 42f };

        private float _mapHalfSize;
        private Vector2 _center;
        private Vector2 _nextCenter;
        private float _radius;
        private float _nextRadius;
        private int _phase;
        private float _timer;
        private bool _shrinking;
        private GameObject _wallOuter;
        private GameObject _wallInner;
        private Material _wallMat;

        public Vector2 Center { get { return _center; } }
        public Vector2 NextCenter { get { return _nextCenter; } }
        public float Radius { get { return _radius; } }
        public float NextRadius { get { return _nextRadius; } }
        public int Phase { get { return _phase; } }
        public bool IsShrinking { get { return _shrinking; } }
        public float Timer { get { return _timer; } }
        public float PhaseDuration { get { return _shrinking ? ShrinkSeconds[Mathf.Min(_phase, 7)] : WaitSeconds[Mathf.Min(_phase, 7)]; } }
        public float DamageRate { get { return DamagePerSec[Mathf.Min(_phase, 7)]; } }
        public int TotalPhases { get { return WaitSeconds.Length; } }

        public void Initialize(float mapHalfSize, bool practiceMode)
        {
            _mapHalfSize = mapHalfSize;
            _center = Vector2.zero;
            _nextCenter = Vector2.zero;
            _radius = mapHalfSize * 0.96f;
            _phase = 0;
            _timer = practiceMode ? 600f : WaitSeconds[0];
            _shrinking = false;
            PickNextCenter();
            BuildWalls();
            if (OnPhaseChanged != null) OnPhaseChanged(_phase);
        }

        private void BuildWalls()
        {
            Shader shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            if (shader == null) shader = Shader.Find("Standard");
            _wallMat = new Material(shader);
            _wallMat.color = new Color(0.16f, 0.45f, 0.95f, 0.20f);

            _wallOuter = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _wallOuter.name = "SafeZoneWallOuter";
            _wallOuter.transform.SetParent(transform, false);
            UnityEngine.Object.Destroy(_wallOuter.GetComponent<Collider>());
            _wallOuter.GetComponent<Renderer>().sharedMaterial = _wallMat;

            _wallInner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _wallInner.name = "SafeZoneWallInner";
            _wallInner.transform.SetParent(transform, false);
            UnityEngine.Object.Destroy(_wallInner.GetComponent<Collider>());
            _wallInner.GetComponent<Renderer>().sharedMaterial = _wallMat;
            _wallInner.transform.localScale = new Vector3(-1f, 1f, -1f);

            UpdateWallVisual();
        }

        private void Update()
        {
            if (_mapHalfSize <= 0f) return;
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                if (!_shrinking)
                {
                    _shrinking = true;
                    _timer = ShrinkSeconds[Mathf.Min(_phase, 7)];
                    if (OnShrinkStarted != null) OnShrinkStarted();
                }
                else
                {
                    _phase = Mathf.Min(_phase + 1, TotalPhases - 1);
                    _shrinking = false;
                    _center = _nextCenter;
                    _radius = _nextRadius;
                    _timer = WaitSeconds[Mathf.Min(_phase, 7)];
                    PickNextCenter();
                    if (OnPhaseChanged != null) OnPhaseChanged(_phase);
                }
            }

            if (_shrinking)
            {
                float duration = ShrinkSeconds[Mathf.Min(_phase, 7)];
                float t = Mathf.Clamp01(1f - _timer / Mathf.Max(0.01f, duration));
                Vector2 c = Vector2.Lerp(_center, _nextCenter, t);
                float r = Mathf.Lerp(_radius, _nextRadius, t);
                SetWall(c, r);
            }
            else UpdateWallVisual();
        }

        private void PickNextCenter()
        {
            int next = Mathf.Min(_phase + 1, TotalPhases - 1);
            _nextRadius = _mapHalfSize * RadiusFractions[next];
            Vector2 randomOffset = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, (_radius - _nextRadius) * 0.55f);
            _nextCenter = _center + randomOffset;
            float limit = _mapHalfSize - _nextRadius - 8f;
            _nextCenter.x = Mathf.Clamp(_nextCenter.x, -Mathf.Max(0f, limit), Mathf.Max(0f, limit));
            _nextCenter.y = Mathf.Clamp(_nextCenter.y, -Mathf.Max(0f, limit), Mathf.Max(0f, limit));
        }

        private void UpdateWallVisual()
        {
            SetWall(_center, _radius);
        }

        private void SetWall(Vector2 center, float radius)
        {
            if (_wallOuter == null) return;
            float height = 180f;
            float y = 40f;
            _wallOuter.transform.position = new Vector3(center.x, y, center.y);
            _wallOuter.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            _wallInner.transform.position = _wallOuter.transform.position;
            _wallInner.transform.localScale = new Vector3(-radius * 2f, height * 0.5f, -radius * 2f);
        }

        public bool IsOutside(Vector3 position)
        {
            float dx = position.x - _center.x;
            float dz = position.z - _center.y;
            return dx * dx + dz * dz > _radius * _radius;
        }

        public Vector3 DirectionToSafeZone(Vector3 position)
        {
            Vector2 dir = _center - new Vector2(position.x, position.z);
            if (dir.sqrMagnitude < 0.01f) return Vector3.zero;
            dir.Normalize();
            return new Vector3(dir.x, 0f, dir.y);
        }
    }
}
