using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Combat
{
    /// <summary>Pooled visual effects: tracers, impacts, muzzle flash and explosions.</summary>
    public class CombatEffects : MonoBehaviour
    {
        public static CombatEffects Instance { get; private set; }
        private ObjectPool<EffectItem> _tracers;
        private ObjectPool<EffectItem> _sparks;
        private ObjectPool<EffectItem> _blasts;
        private Transform _poolRoot;

        public static CombatEffects Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = PrefabFactory.Instantiate("BattleEffects", Vector3.zero, Quaternion.identity);
            return go.GetOrAdd<CombatEffects>();
        }

        private void Awake()
        {
            Instance = this;
            _poolRoot = new GameObject("EffectPool").transform;
            _poolRoot.SetParent(transform, false);
            _tracers = CreatePool("Tracer", PrimitiveType.Cube, 24, "Particles/Additive");
            _sparks = CreatePool("Spark", PrimitiveType.Sphere, 32, "Legacy Shaders/Transparent/Diffuse");
            _blasts = CreatePool("Blast", PrimitiveType.Sphere, 10, "Particles/Additive");
        }

        private ObjectPool<EffectItem> CreatePool(string name, PrimitiveType type, int prewarm, string shaderName)
        {
            GameObject prefab = GameObject.CreatePrimitive(type);
            prefab.name = "FX_" + name;
            Object.Destroy(prefab.GetComponent<Collider>());
            EffectItem item = prefab.AddComponent<EffectItem>();
            Shader shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("Standard");
            item.MaterialShader = shader;
            Object.Destroy(prefab);
            return new ObjectPool<EffectItem>(item, _poolRoot, prewarm);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SpawnTracer(Vector3 from, Vector3 to, Color color)
        {
            if (_tracers == null) return;
            Vector3 delta = to - from;
            float len = delta.magnitude;
            if (len < 0.1f) return;
            EffectItem fx = _tracers.Acquire((from + to) * 0.5f, Quaternion.LookRotation(delta.normalized));
            fx.SetPool(_tracers);
            fx.transform.localScale = new Vector3(0.035f, 0.035f, len);
            fx.Configure(0.075f, color, false, false, Vector3.zero, false);
        }

        public void SpawnImpact(Vector3 point, Vector3 normal, bool blood)
        {
            if (_sparks == null) return;
            EffectItem fx = _sparks.Acquire(point + normal * 0.05f, Quaternion.identity);
            fx.SetPool(_sparks);
            fx.transform.localScale = Vector3.one * (blood ? 0.16f : 0.12f);
            fx.Configure(0.28f, blood ? new Color(0.7f, 0.08f, 0.08f, 0.9f) : new Color(1f, 0.78f, 0.32f, 0.95f),
                         true, true, normal * 3f + Random.insideUnitSphere * 1.5f, false);
        }

        public void SpawnExplosion(Vector3 point, float radius)
        {
            if (_blasts == null) return;
            EffectItem fx = _blasts.Acquire(point, Quaternion.identity);
            fx.SetPool(_blasts);
            fx.transform.localScale = Vector3.one * 0.6f;
            fx.Configure(0.45f, new Color(1f, 0.45f, 0.12f, 0.85f), true, false, Vector3.zero, true, radius * 0.9f);
            for (int i = 0; i < 8; i++)
            {
                EffectItem spark = _sparks.Acquire(point, Quaternion.identity);
                spark.SetPool(_sparks);
                spark.transform.localScale = Vector3.one * 0.22f;
                spark.Configure(0.55f, new Color(1f, 0.65f, 0.20f, 1f), true, true,
                                Random.insideUnitSphere * 9f + Vector3.up * 4f, false);
            }
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play(SoundId.Explosion, point, 1f);
        }

        public void SpawnMuzzleFlash(Vector3 point, Quaternion rotation)
        {
            if (_sparks == null) return;
            EffectItem fx = _sparks.Acquire(point, rotation);
            fx.SetPool(_sparks);
            fx.transform.localScale = new Vector3(0.22f, 0.22f, 0.42f);
            fx.Configure(0.055f, new Color(1f, 0.86f, 0.35f, 1f), false, false, Vector3.zero, false);
        }
    }

    /// <summary>Single pooled effect instance with fade and optional expansion/gravity.</summary>
    public class EffectItem : MonoBehaviour
    {
        public Shader MaterialShader;
        private float _life;
        private float _maxLife;
        private Color _color;
        private bool _fade;
        private bool _gravity;
        private bool _expand;
        private float _targetScale;
        private Vector3 _velocity;
        private Material _material;
        private ObjectPool<EffectItem> _owner;
        private Renderer _renderer;

        public void SetPool(ObjectPool<EffectItem> pool) { _owner = pool; }

        public void Configure(float life, Color color, bool fade, bool gravity, Vector3 velocity,
                              bool expand, float targetScale = 1f)
        {
            _life = _maxLife = life;
            _color = color;
            _fade = fade;
            _gravity = gravity;
            _velocity = velocity;
            _expand = expand;
            _targetScale = targetScale;
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_material == null)
            {
                Shader shader = MaterialShader != null ? MaterialShader : Shader.Find("Legacy Shaders/Transparent/Diffuse");
                if (shader == null) shader = Shader.Find("Standard");
                _material = new Material(shader);
            }
            _material.color = color;
            _renderer.sharedMaterial = _material;
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                if (_owner != null) _owner.Release(this);
                else gameObject.SetActive(false);
                return;
            }
            float t = 1f - _life / Mathf.Max(0.001f, _maxLife);
            if (_fade) _material.color = new Color(_color.r, _color.g, _color.b, _color.a * (1f - t));
            if (_gravity)
            {
                _velocity.y -= 12f * Time.deltaTime;
                transform.position += _velocity * Time.deltaTime;
            }
            if (_expand)
            {
                float s = Mathf.Lerp(0.6f, _targetScale, t);
                transform.localScale = Vector3.one * s;
            }
        }
    }
}
