using System;
using System.Collections.Generic;
using UnityEngine;

namespace IronHorizon.Core
{
    public static class Utilities
    {
        private static readonly Dictionary<string, Texture2D> TextureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        public static System.Random SeededRandom(int seed)
        {
            return new System.Random(seed);
        }

        public static float SmoothNoise2D(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iz = Mathf.FloorToInt(z);
            float fx = x - ix;
            float fz = z - iz;
            fx = fx * fx * (3f - 2f * fx);
            fz = fz * fz * (3f - 2f * fz);

            float a = Hash2D(ix, iz, seed);
            float b = Hash2D(ix + 1, iz, seed);
            float c = Hash2D(ix, iz + 1, seed);
            float d = Hash2D(ix + 1, iz + 1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
        }

        private static float Hash2D(int x, int z, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + z * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        public static Texture2D GetTexture(string name)
        {
            Texture2D tex;
            if (TextureCache.TryGetValue(name, out tex) && tex != null) return tex;
            tex = Resources.Load<Texture2D>("Textures/" + name);
            if (tex == null)
            {
                tex = new Texture2D(4, 4);
                Color[] pixels = new Color[16];
                for (int i = 0; i < 16; i++) pixels[i] = Color.magenta;
                tex.SetPixels(pixels);
                tex.Apply();
            }
            else
            {
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Bilinear;
            }
            TextureCache[name] = tex;
            return tex;
        }

        public static Material GetMaterial(string textureName, Color tint, float tiling = 1f, bool transparent = false, bool additive = false)
        {
            string key = textureName + "|" + tint.r.ToString("F2") + tint.g.ToString("F2") + tint.b.ToString("F2") +
                         "|" + tiling.ToString("F2") + "|" + transparent + "|" + additive;
            Material mat;
            if (MaterialCache.TryGetValue(key, out mat) && mat != null) return mat;

            Shader shader;
            if (additive) shader = Shader.Find("Particles/Additive");
            else if (transparent) shader = Shader.Find("Legacy Shaders/Transparent/Diffuse");
            else shader = Shader.Find("Legacy Shaders/Diffuse");
            if (shader == null) shader = Shader.Find("Standard");

            mat = new Material(shader);
            mat.color = tint;
            Texture2D tex = GetTexture(textureName);
            if (tex != null)
            {
                mat.mainTexture = tex;
                mat.mainTextureScale = new Vector2(tiling, tiling);
            }
            MaterialCache[key] = mat;
            return mat;
        }

        public static Material GetSolidMaterial(Color color, bool transparent = false)
        {
            return GetMaterial(string.Empty, color, 1f, transparent, false);
        }

        public static GameObject CreatePrimitive(PrimitiveType type, string name, Material material, Vector3 position, Quaternion rotation, Vector3 scale, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            if (parent != null) go.transform.SetParent(parent, false);
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.sharedMaterial = null;
            if (material != null)
            {
                Renderer r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = material;
            }
            return go;
        }

        public static GameObject CreateBox(string name, Material mat, Vector3 center, Vector3 size, Transform parent = null, bool collider = true)
        {
            GameObject go = CreatePrimitive(PrimitiveType.Cube, name, mat, center, Quaternion.identity, size, parent);
            if (!collider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.Destroy(c);
            }
            return go;
        }

        public static float AngleDifference(float a, float b)
        {
            float d = (b - a + 180f) % 360f;
            if (d < 0f) d += 360f;
            return d - 180f;
        }

        public static Vector3 ClampToMap(Vector3 position, float halfSize)
        {
            position.x = Mathf.Clamp(position.x, -halfSize + 4f, halfSize - 4f);
            position.z = Mathf.Clamp(position.z, -halfSize + 4f, halfSize - 4f);
            return position;
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int m = s / 60;
            s %= 60;
            return m.ToString("00") + ":" + s.ToString("00");
        }

        public static string ColorHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", (int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255));
        }
    }

    /// <summary>Instantiates a real Unity prefab from Resources/Prefabs, falling back to an empty GameObject.</summary>
    public static class PrefabFactory
    {
        public static GameObject Instantiate(string prefabName, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            GameObject prefab = Resources.Load<GameObject>("Prefabs/" + prefabName);
            GameObject go;
            if (prefab != null)
            {
                go = Object.Instantiate(prefab, position, rotation);
                if (parent != null) go.transform.SetParent(parent, false);
            }
            else
            {
                go = new GameObject(prefabName);
                go.transform.SetPositionAndRotation(position, rotation);
                if (parent != null) go.transform.SetParent(parent, false);
            }
            return go;
        }
    }

    public static class ComponentExtensions
    {
        public static T GetOrAdd<T>(this GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }

    /// <summary>Monotonic timer for simple profiling and cooldowns.</summary>
    public class Cooldown
    {
        private float _nextTime;
        public Cooldown(float duration = 0f) { _nextTime = 0f; Duration = duration; }
        public float Duration { get; set; }
        public bool Ready { get { return Time.time >= _nextTime; } }
        public float Remaining { get { return Mathf.Max(0f, _nextTime - Time.time); } }
        public void Trigger() { _nextTime = Time.time + Duration; }
        public void Trigger(float duration) { Duration = duration; _nextTime = Time.time + duration; }
        public void Reset() { _nextTime = 0f; }
    }
}
