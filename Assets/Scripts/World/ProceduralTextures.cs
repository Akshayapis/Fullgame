using System;
using System.Collections.Generic;
using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// All textures are generated on-device at startup (avoids shipping binary
    /// assets and keeps the repo 100% source). 128-256px canvases with noise,
    /// brick courses, window grids, corrugation, planks and rust stains.
    /// </summary>
    public static class ProceduralTextures
    {
        private static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        private static readonly System.Random rng = new System.Random(20251222);

        private static Texture2D Canvas(string key, int size, Func<int, int, Color> px)
        {
            if (cache.TryGetValue(key, out var t)) return t;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Trilinear;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, px(x, y));
            tex.Apply(false, false);
            cache[key] = tex;
            return tex;
        }

        private static float N(int x, int y) => (float)rng.NextDouble();

        private static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        public static Texture2D GroundGrass()
        {
            return Canvas("grass", 256, (x, y) =>
            {
                float n = N(x, y) * 0.25f + (Mathf.Sin(x * 0.11f) + Mathf.Cos(y * 0.09f)) * 0.05f;
                var c = Mix(new Color(0.22f, 0.42f, 0.14f), new Color(0.38f, 0.58f, 0.22f), n + 0.25f);
                if (N(x * 3, y * 3) > 0.985f) c = Mix(c, new Color(0.55f, 0.5f, 0.3f), 0.6f); // dirt flecks
                return c;
            });
        }

        public static Texture2D GroundSand()
        {
            return Canvas("sand", 256, (x, y) =>
            {
                float n = N(x, y) * 0.18f;
                var c = Mix(new Color(0.76f, 0.62f, 0.38f), new Color(0.88f, 0.74f, 0.5f), n + 0.3f);
                if (N(x * 5, y * 5) > 0.99f) c = Mix(c, new Color(0.6f, 0.48f, 0.3f), 0.5f);
                return c;
            });
        }

        public static Texture2D GroundSnow()
        {
            return Canvas("snow", 256, (x, y) =>
            {
                float n = N(x, y) * 0.1f;
                var c = Mix(new Color(0.82f, 0.88f, 0.95f), new Color(0.95f, 0.98f, 1f), n + 0.35f);
                if (N(x * 4, y * 4) > 0.992f) c = Mix(c, new Color(0.7f, 0.8f, 0.9f), 0.5f);
                return c;
            });
        }

        public static Texture2D Asphalt()
        {
            return Canvas("asphalt", 256, (x, y) =>
            {
                float n = N(x, y) * 0.12f;
                var c = Mix(new Color(0.13f, 0.13f, 0.14f), new Color(0.24f, 0.24f, 0.25f), n + 0.3f);
                return c;
            });
        }

        public static Texture2D Concrete()
        {
            return Canvas("concrete", 256, (x, y) =>
            {
                float n = N(x, y) * 0.14f;
                var c = Mix(new Color(0.55f, 0.55f, 0.53f), new Color(0.68f, 0.68f, 0.65f), n + 0.3f);
                // panel seams
                if (x % 64 == 0 || y % 64 == 0) c *= 0.82f;
                return c;
            });
        }

        public static Texture2D Brick(Color tint)
        {
            string key = "brick" + tint.GetHashCode();
            return Canvas(key, 256, (x, y) =>
            {
                int row = y / 16;
                int offset = (row % 2 == 0) ? 0 : 21;
                int col = (x + offset) / 42;
                float shade = 0.85f + N(x / 7, y / 7) * 0.3f;
                var c = tint * shade;
                if ((x + offset) % 42 < 2 || y % 16 < 2) c = Mix(c, new Color(0.62f, 0.58f, 0.52f), 0.7f); // mortar
                return c;
            });
        }

        /// <summary>Building facade: plaster + window grid (lit/unlit variation).</summary>
        public static Texture2D Facade(Color wall, int floors = 4, int bays = 5)
        {
            string key = "facade" + wall.GetHashCode() + "_" + floors + "_" + bays;
            return Canvas(key, 256, (x, y) =>
            {
                var c = wall * (0.9f + N(x / 9, y / 9) * 0.18f);
                int fw = 256 / bays, fh = 256 / floors;
                int lx = x % fw, ly = y % fh;
                bool inWin = lx > fw * 0.22f && lx < fw * 0.78f && ly > fh * 0.24f && ly < fh * 0.72f;
                if (inWin)
                {
                    float r = N(x / 31 + 7, y / 31);
                    c = r > 0.82f ? new Color(0.95f, 0.8f, 0.45f)      // lit window
                        : r > 0.35f ? new Color(0.16f, 0.26f, 0.36f)   // glass
                        : new Color(0.08f, 0.1f, 0.13f);               // dark
                    if (lx == fw / 2) c *= 0.6f;                        // mullion
                }
                if (y < 10) c *= 0.8f; // grime at base
                return c;
            });
        }

        public static Texture2D Corrugated(Color tint)
        {
            string key = "corr" + tint.GetHashCode();
            return Canvas(key, 256, (x, y) =>
            {
                float rib = 0.82f + 0.18f * Mathf.Abs(Mathf.Sin(x * 0.55f));
                var c = tint * rib * (0.88f + N(x / 13, y / 13) * 0.2f);
                if (y % 64 < 3) c *= 0.75f;
                return c;
            });
        }

        public static Texture2D RustMetal()
        {
            return Canvas("rust", 256, (x, y) =>
            {
                float n = N(x / 5, y / 5);
                var c = Mix(new Color(0.52f, 0.5f, 0.48f), new Color(0.5f, 0.28f, 0.16f), Mathf.Clamp01(n * 1.4f - 0.25f));
                if (N(x / 3, y / 17) > 0.965f) c = Mix(c, new Color(0.38f, 0.2f, 0.1f), 0.7f); // streaks
                return c;
            });
        }

        public static Texture2D Planks()
        {
            return Canvas("planks", 256, (x, y) =>
            {
                int row = y / 32;
                float shade = 0.8f + N(row * 31, 7) * 0.35f;
                var c = new Color(0.45f, 0.32f, 0.18f) * shade;
                if (y % 32 < 2) c *= 0.55f;
                if (x % 85 == row % 3) c *= 0.7f;
                return c;
            });
        }

        public static Texture2D RoofTiles(Color tint)
        {
            string key = "roof" + tint.GetHashCode();
            return Canvas(key, 256, (x, y) =>
            {
                float rib = 0.8f + 0.2f * Mathf.Abs(Mathf.Sin(y * 0.4f));
                var c = tint * rib * (0.9f + N(x / 11, y / 11) * 0.15f);
                if (x % 32 < 2) c *= 0.8f;
                return c;
            });
        }

        public static Texture2D CanvasTent(Color tint)
        {
            string key = "tent" + tint.GetHashCode();
            return Canvas(key, 128, (x, y) =>
            {
                var c = tint * (0.88f + N(x / 7, y / 7) * 0.22f);
                if (x % 32 < 2 || y % 32 < 2) c *= 0.8f; // seams
                return c;
            });
        }

        /// <summary>Red-cross medkit face.</summary>
        public static Texture2D MedkitFace()
        {
            return Canvas("medkit", 128, (x, y) =>
            {
                var c = new Color(0.92f, 0.92f, 0.92f);
                bool cross = (x > 52 && x < 76 && y > 26 && y < 102) || (y > 52 && y < 76 && x > 26 && x < 102);
                if (cross) c = new Color(0.85f, 0.12f, 0.12f);
                return c;
            });
        }
    }

    /// <summary>Cached Standard-shader materials (built-in RP = fastest on low-end Android).</summary>
    public static class MatLib
    {
        private static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        private static Shader stdShader;

        private static Shader Std
        {
            get
            {
                if (stdShader == null) stdShader = Shader.Find("Standard");
                return stdShader;
            }
        }

        public static Material Solid(Color color, float metallic = 0f, float smoothness = 0.35f)
        {
            string key = "s" + color.GetHashCode() + "_" + metallic + "_" + smoothness;
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Std);
            m.color = color;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            cache[key] = m;
            return m;
        }

        public static Material Textured(Texture2D tex, float metallic = 0f, float smoothness = 0.4f, float repeat = 1f)
        {
            string key = "t" + (tex != null ? tex.GetHashCode() : 0) + "_" + metallic + "_" + repeat;
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Std);
            if (tex != null)
            {
                m.mainTexture = tex;
                m.mainTextureScale = new Vector2(repeat, repeat);
            }
            m.color = Color.white;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            cache[key] = m;
            return m;
        }

        public static Material Transparent(Color color, float alpha)
        {
            string key = "a" + color.GetHashCode() + alpha;
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Std);
            var c = color; c.a = alpha;
            m.color = c;
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.renderQueue = 3000;
            cache[key] = m;
            return m;
        }

        /// <summary>Unlit material for tracers, muzzle flashes, markers.</summary>
        public static Material Unlit(Color color)
        {
            string key = "u" + color.GetHashCode();
            if (cache.TryGetValue(key, out var m)) return m;
            var sh = Shader.Find("Unlit/Color");
            m = new Material(sh != null ? sh : Std);
            m.color = color;
            m.renderQueue = 3100;
            cache[key] = m;
            return m;
        }
    }
}
