using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IronHorizon.Core
{
    /// <summary>Cross-scene loader with a full-screen fade and loading indicator.</summary>
    public class SceneLoader : MonoSingleton<SceneLoader>
    {
        private Canvas _fadeCanvas;
        private Image _fadeImage;
        private Text _label;
        private bool _busy;

        protected override bool PersistAcrossScenes { get { return true; } }

        public bool IsLoading { get { return _busy; } }

        protected override void Awake()
        {
            base.Awake();
            BuildOverlay();
        }

        private void BuildOverlay()
        {
            GameObject canvasGo = new GameObject("SceneFadeCanvas");
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject bg = new GameObject("Fade");
            bg.transform.SetParent(canvasGo.transform, false);
            _fadeImage = bg.AddComponent<Image>();
            _fadeImage.color = new Color(0.03f, 0.05f, 0.09f, 0f);
            RectTransform rt = _fadeImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject labelGo = new GameObject("LoadingLabel");
            labelGo.transform.SetParent(canvasGo.transform, false);
            _label = labelGo.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 36;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.color = new Color(0.96f, 0.78f, 0.42f);
            _label.text = string.Empty;
            RectTransform lrt = _label.rectTransform;
            lrt.anchorMin = new Vector2(0.25f, 0.42f);
            lrt.anchorMax = new Vector2(0.75f, 0.58f);
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            _label.gameObject.SetActive(false);
            _fadeCanvas = canvas;
            _fadeCanvas.gameObject.SetActive(false);
        }

        public void Load(string sceneName, string message = "DEPLOYING...")
        {
            if (_busy) return;
            StartCoroutine(LoadRoutine(sceneName, message));
        }

        private IEnumerator LoadRoutine(string sceneName, string message)
        {
            _busy = true;
            _fadeCanvas.gameObject.SetActive(true);
            _label.text = message;
            _label.gameObject.SetActive(true);

            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                _fadeImage.color = new Color(0.03f, 0.05f, 0.09f, Mathf.Clamp01(t / 0.3f));
                yield return null;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                _label.text = message + " " + Mathf.RoundToInt(op.progress / 0.9f * 100) + "%";
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.15f);
            op.allowSceneActivation = true;
            while (!op.isDone) yield return null;

            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                _fadeImage.color = new Color(0.03f, 0.05f, 0.09f, 1f - Mathf.Clamp01(t / 0.5f));
                yield return null;
            }
            _label.gameObject.SetActive(false);
            _fadeCanvas.gameObject.SetActive(false);
            _busy = false;
        }
    }
}
