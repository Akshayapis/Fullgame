using UnityEngine;
using UnityEngine.UI;

namespace IronHorizon.UI
{
    /// <summary>Branded splash overlay using the generated splash.png art.</summary>
    public static class SplashScreenUI
    {
        public static void Show(Transform parent)
        {
            GameObject canvasGo = new GameObject("SplashCanvas");
            canvasGo.transform.SetParent(parent, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            GameObject imgGo = new GameObject("SplashArt");
            imgGo.transform.SetParent(canvasGo.transform, false);
            Image img = imgGo.AddComponent<Image>();
            Texture2D tex = Resources.Load<Texture2D>("UI/splash");
            if (tex != null)
            {
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                img.preserveAspect = true;
            }
            else img.color = new Color(0.05f, 0.08f, 0.14f);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject barGo = new GameObject("ProgressTrack");
            barGo.transform.SetParent(canvasGo.transform, false);
            Image track = barGo.AddComponent<Image>();
            track.color = new Color(1f, 1f, 1f, 0.16f);
            RectTransform trt = track.rectTransform;
            trt.anchorMin = new Vector2(0.35f, 0.09f);
            trt.anchorMax = new Vector2(0.65f, 0.105f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
        }
    }
}
