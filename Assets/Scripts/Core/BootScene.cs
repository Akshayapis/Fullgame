using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Voidstrike
{
    /// <summary>
    /// Splash/boot: shows the original VOIDSTRIKE ROYALE artwork, initializes
    /// configs/profile/procedural audio, applies the auto-detected graphics
    /// tier, then loads the lobby.
    /// </summary>
    public class BootScene : MonoBehaviour
    {
        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            QualityManager.ApplySavedOrAuto();
        }

        private IEnumerator Start()
        {
            var canvasGo = UIFactory.MakeCanvas("BootCanvas");
            var root = canvasGo.GetComponent<RectTransform>();
            var tex = Resources.Load<Texture2D>("Art/splash");
            if (tex != null)
            {
                var img = UIFactory.Image(root, "Splash", Color.white, Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)),
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                img.raycastTarget = false;
            }
            else
            {
                UIFactory.Image(root, "Bg", new Color(0.04f, 0.08f, 0.16f));
                UIFactory.Text(root, "Title", "VOIDSTRIKE ROYALE", 72, Color.white,
                    TextAnchor.MiddleCenter, FontStyle.Bold, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1100, 110));
            }
            var barBg = UIFactory.Panel(root, "LoadBg", new Color(0, 0, 0, 0.55f),
                new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(620, 26));
            var barFill = UIFactory.Image(barBg.transform, "LoadFill", UIColors.Accent, null,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(10, 18));
            barFill.rectTransform.anchorMax = new Vector2(1, 0.5f);
            barFill.rectTransform.pivot = new Vector2(0, 0.5f);
            var status = UIFactory.Text(root, "Status", "Loading...", 22, Color.white,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Vector2(0.5f, 0.09f), new Vector2(0.5f, 0.09f), Vector2.zero, new Vector2(700, 34));

            yield return null;
            SetBar(barFill, 0.2f); status.text = "Loading configs...";
            Configs.Load();
            yield return null;
            SetBar(barFill, 0.45f); status.text = "Loading profile...";
            ProfileService.Load();
            yield return null;
            SetBar(barFill, 0.7f); status.text = "Generating audio...";
            EnsureAudioManager();
            yield return null;
            SetBar(barFill, 1f); status.text = "Entering lobby...";
            yield return new WaitForSeconds(0.5f);

            var op = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Lobby");
            while (op != null && !op.isDone) yield return null;
        }

        private static void SetBar(Image fill, float t)
        {
            if (fill != null) fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t), 0.5f);
        }

        public static AudioManager EnsureAudioManager()
        {
            if (AudioManager.Instance != null) return AudioManager.Instance;
            var go = new GameObject("AudioManager");
            var am = go.AddComponent<AudioManager>();
            return am;
        }
    }
}
