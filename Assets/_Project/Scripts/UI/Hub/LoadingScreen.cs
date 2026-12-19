using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The short wait between camp and raid: name of the game, a bar and one tip. Stays alive across the scene change.
    public class LoadingScreen : MonoBehaviour
    {
        const float FadeSeconds = 0.18f;
        const float MinimumSeconds = 0.7f;

        static readonly string[] Tips =
        {
            "What you carry out is yours. What you leave behind is gone.",
            "Follow the green smoke to extract.",
            "A dodge at the right moment is worth more than armor.",
            "Your forges keep working while you are away.",
            "Pack rounds before you leave the camp.",
        };

        static LoadingScreen running;

        // Loads a scene behind the loading screen. Without its panel (tests) the scene just loads.
        public static void Load(string scene)
        {
            if (running != null)
                return;

            var panel = Resources.Load<PanelSettings>("UI/LoadingPanel");
            if (panel == null || !Application.isPlaying)
            {
                SceneManager.LoadScene(scene);
                return;
            }

            var go = new GameObject("Loading Screen");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            running = go.AddComponent<LoadingScreen>();
            go.SetActive(true);
            running.StartCoroutine(running.Run(document.rootVisualElement, scene));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => running = null;

        IEnumerator Run(VisualElement root, string scene)
        {
            var styles = Resources.Load<StyleSheet>("UI/Loading");
            if (styles != null)
                root.styleSheets.Add(styles);

            var page = UiKit.Div("loading");
            var title = UiKit.Text("ESCAPE DUSTLINE", "loading-title");
            var track = UiKit.Div("loading-track");
            var fill = UiKit.Div("loading-fill");
            track.Add(fill);
            var tip = UiKit.Text(Tips[Random.Range(0, Tips.Length)], "loading-tip");
            page.Add(title);
            page.Add(track);
            page.Add(tip);
            root.Add(page);

            page.style.opacity = 0f;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                page.style.opacity = t / FadeSeconds;
                yield return null;
            }
            page.style.opacity = 1f;

            float start = Time.unscaledTime;
            AsyncOperation load = SceneManager.LoadSceneAsync(scene);
            float shown = 0f;
            while (!load.isDone || Time.unscaledTime - start < MinimumSeconds)
            {
                float real = load.isDone ? 1f : load.progress / 0.9f;
                float wanted = Mathf.Min(real, (Time.unscaledTime - start) / MinimumSeconds);
                shown = Mathf.Max(shown, wanted);
                fill.style.width = Length.Percent(shown * 100f);
                yield return null;
            }

            fill.style.width = Length.Percent(100f);
            for (float t = FadeSeconds; t > 0f; t -= Time.unscaledDeltaTime)
            {
                page.style.opacity = t / FadeSeconds;
                yield return null;
            }

            running = null;
            Destroy(gameObject);
        }
    }
}
