using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IronHorizon.Core;

namespace IronHorizon.UI
{
    /// <summary>UGUI construction helpers for a crisp, responsive landscape mobile interface.</summary>
    public static class UIRoot
    {
        public static readonly Color Background = new Color(0.04f, 0.07f, 0.12f, 0.92f);
        public static readonly Color PanelColor = new Color(0.08f, 0.12f, 0.19f, 0.94f);
        public static readonly Color Gold = new Color(0.96f, 0.68f, 0.24f);
        public static readonly Color Accent = new Color(0.24f, 0.58f, 0.92f);
        public static readonly Color TextColor = new Color(0.94f, 0.96f, 0.99f);
        public static readonly Color Danger = new Color(0.86f, 0.24f, 0.18f);
        public static readonly Color Success = new Color(0.22f, 0.76f, 0.36f);

        public static Canvas CreateCanvas(string name, int order = 10)
        {
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
                                       Color? color = null, Vector2? offset = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color ?? PanelColor;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offset ?? Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        public static GameObject CenteredPanel(Transform parent, string name, Vector2 size, Color? color = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color ?? PanelColor;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return go;
        }

        public static Image ImageBox(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return img;
        }

        public static Text Label(Transform parent, string name, string content, Vector2 anchoredPos, Vector2 size,
                                 int fontSize = 24, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter,
                                 FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = UIFonts.Default;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color ?? TextColor;
            txt.alignment = align;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rt = txt.rectTransform;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            return txt;
        }

        public static Button Button(Transform parent, string label, Vector2 anchoredPos, Vector2 size,
                                    Action onClick, Color? color = null, int fontSize = 26)
        {
            GameObject go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color ?? new Color(0.16f, 0.22f, 0.31f, 0.95f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.highlightedColor = (color ?? Color.white) * 1.25f;
            cb.pressedColor = (color ?? Color.white) * 0.75f;
            btn.colors = cb;
            RectTransform rt = img.rectTransform;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Text txt = Label(go.transform, "Text", label, Vector2.zero, size, fontSize,
                             new Color(1f, 0.97f, 0.90f), TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.raycastTarget = false;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size,
                                    Action onClick, Color? color = null, int fontSize = 26)
        {
            Button btn = Button(parent, label, anchoredPos, size, onClick, color, fontSize);
            if (btn != null) btn.gameObject.name = "Btn_" + name;
            return btn;
        }

        public static Slider Slider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, float value,
                                    Action<float> onChange)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Slider s = go.AddComponent<Slider>();
            RectTransform rt = s.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        public static Sprite SpriteFromTexture(Texture2D tex)
        {
            if (tex == null) return null;
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
