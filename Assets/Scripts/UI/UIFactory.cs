using System;
using UnityEngine;
using UnityEngine.UI;

namespace Voidstrike
{
    public static class UIColors
    {
        public static readonly Color PanelDark = new Color(0.05f, 0.08f, 0.13f, 0.82f);
        public static readonly Color PanelMid = new Color(0.08f, 0.12f, 0.2f, 0.88f);
        public static readonly Color PanelLight = new Color(0.14f, 0.19f, 0.28f, 0.9f);
        public static readonly Color Accent = new Color(1f, 0.48f, 0.1f, 1f);
        public static readonly Color Accent2 = new Color(1f, 0.72f, 0.15f, 1f);
        public static readonly Color Danger = new Color(0.92f, 0.16f, 0.14f, 1f);
        public static readonly Color Good = new Color(0.25f, 0.85f, 0.35f, 1f);
        public static readonly Color TextMain = new Color(0.95f, 0.97f, 1f, 1f);
        public static readonly Color TextDim = new Color(0.68f, 0.75f, 0.85f, 1f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
    }

    /// <summary>Procedural UI sprites (rounded panels, circles, scope overlay, gradients)
    /// + one-call widget builders. Keeps every screen in code - no prefab assets needed.</summary>
    public static class UIFactory
    {
        private static Font font;
        public static Font UiFont
        {
            get
            {
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                    if (font == null)
                    {
                        try { font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica", "Roboto" }, 20); } catch { }
                    }
                }
                return font;
            }
        }

        private static Sprite rounded, circle, ring, scopeOverlay, gradientOrange, gradientPanel;
        public static Sprite RoundedSprite => rounded ?? (rounded = RoundedTex());
        public static Sprite CircleSprite => circle ?? (circle = CircleTex());
        public static Sprite RingSprite => ring ?? (ring = RingTex());
        public static Sprite ScopeOverlaySprite => scopeOverlay ?? (scopeOverlay = ScopeTex());
        public static Sprite GradientOrange => gradientOrange ?? (gradientOrange = GradientTex(new Color(1f, 0.62f, 0.08f), new Color(0.85f, 0.22f, 0.02f)));
        public static Sprite GradientPanel => gradientPanel ?? (gradientPanel = GradientTex(new Color(0.1f, 0.14f, 0.22f, 0.92f), new Color(0.04f, 0.06f, 0.1f, 0.92f)));

        private static Sprite RoundedTex()
        {
            const int s = 64, r = 14;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int dx = Mathf.Min(x, s - 1 - x), dy = Mathf.Min(y, s - 1 - y);
                float a = 1f;
                if (dx < r && dy < r)
                {
                    float d = Mathf.Sqrt((r - dx) * (r - dx) + (r - dy) * (r - dy));
                    a = Mathf.Clamp01(d - (r - 3) + 3f);
                    a = Mathf.Clamp01((r - d) + 1.5f);
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        }

        private static Sprite CircleTex()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f, dy = y - s / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / (s / 2f);
                float a = Mathf.Clamp01((1f - d) * 8f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite RingTex()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f, dy = y - s / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / (s / 2f);
                float a = (d > 0.9f && d < 0.985f) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite ScopeTex()
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x - s / 2f, dy = y - s / 2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = d < 205f ? 0f : 1f;
                var c = new Color(0, 0, 0, a);
                // crosshair lines inside the lens
                if (d < 205f && (Mathf.Abs(dx) < 1.2f || Mathf.Abs(dy) < 1.2f)) c = new Color(0, 0, 0, 0.85f);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite GradientTex(Color top, Color bottom)
        {
            const int w = 128, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                var c = Color.Lerp(bottom, top, t);
                // subtle flame scallops near top for the START button feel
                if (t > 0.75f)
                {
                    float wave = Mathf.Sin(0.22f * (y % 32));
                    c = Color.Lerp(c, new Color(1f, 0.85f, 0.3f, c.a), Mathf.Clamp01((t - 0.75f) * 3f) * 0.35f * (0.5f + 0.5f * wave));
                }
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
        }

        // ------------------------------------------------------------------ builders
        public static GameObject MakeCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                         Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(Transform parent, string name, Color color, Sprite sprite = null,
                                  Vector2 anchorMin = default, Vector2 anchorMax = default, Vector2 pos = default, Vector2 size = default, bool raycast = false)
        {
            var rt = Rect(parent, name, anchorMin == default && anchorMax == default ? new Vector2(0.5f, 0.5f) : anchorMin,
                anchorMin == default && anchorMax == default ? new Vector2(0.5f, 0.5f) : anchorMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.raycastTarget = raycast;
            if (sprite != null) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            return Image(parent, name, color, RoundedSprite, anchorMin, anchorMax, pos, size);
        }

        public static Text Text(Transform parent, string name, string content, int fontSize, Color color,
                                TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal,
                                Vector2 anchorMin = default, Vector2 anchorMax = default, Vector2 pos = default, Vector2 size = default)
        {
            var useMin = anchorMin == default ? new Vector2(0.5f, 0.5f) : anchorMin;
            var useMax = anchorMax == default ? useMin : anchorMax;
            var rt = Rect(parent, name, useMin, useMax, pos, size == default ? new Vector2(300, 50) : size);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = content ?? "";
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = alignment;
            t.font = UiFont;
            t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Button(Transform parent, string name, string label, int fontSize, Color bg, Color fg,
                                    Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Action onClick,
                                    Sprite sprite = null, bool bold = true)
        {
            var img = Panel(parent, name, bg, anchorMin, anchorMax, pos, size);
            img.sprite = sprite ?? RoundedSprite;
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cb.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            btn.colors = cb;
            var txt = Text(img.transform, "Label", label, fontSize, fg,
                TextAnchor.MiddleCenter, bold ? FontStyle.Bold : FontStyle.Normal,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            txt.rectTransform.offsetMin = new Vector2(6, 2);
            txt.rectTransform.offsetMax = new Vector2(-6, -2);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static void SetText(Text t, string content)
        {
            if (t != null && t.text != content) t.text = content;
        }

        public static void StretchText(Text t)
        {
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
        }
    }
}
