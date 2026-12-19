using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The short wait between camp and raid: name of the game, a bar and one tip. Stays alive across the scene change.
    public class LoadingScreen : MonoBehaviour
    {
        const float FadeSeconds = 0.25f;
        const float Seconds = 3f;
        const int Dots = 3;

        static readonly string[] Tips =
        {
            "What you carry out is yours. What you leave behind is gone.",
            "Follow the green smoke to extract.",
            "A dodge at the right moment is worth more than armor.",
            "Your forges keep working while you are away.",
            "Pack rounds before you leave the camp.",
        };

        static LoadingScreen running;
        // asked for while a load was still on screen (the camp sends a new player straight on to the tutorial)
        static string queued;

        // Loads a scene behind the loading screen. Without its panel (tests) the scene just loads.
        public static void Load(string scene)
        {
            if (running != null)
            {
                queued = scene;
                return;
            }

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

        // The name settles in and keeps breathing, the dots hop one after the other.
        static void Animate(VisualElement title, VisualElement dots, float time)
        {
            float intro = Mathf.Clamp01(time / 0.5f);
            float breathe = 1f + 0.015f * Mathf.Sin(time * 2.4f);
            float size = Mathf.Lerp(0.9f, 1f, 1f - (1f - intro) * (1f - intro)) * breathe;
            title.style.scale = new Scale(new Vector3(size, size, 1f));

            for (int i = 0; i < dots.childCount; i++)
            {
                float hop = Mathf.Max(0f, Mathf.Sin(time * 6f - i * 0.9f));
                dots[i].style.translate = new Translate(0f, -16f * hop);
                dots[i].style.opacity = 0.35f + 0.65f * hop;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            running = null;
            queued = null;
        }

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
            var percent = UiKit.Text("0%", "loading-percent");
            var dots = UiKit.Div("loading-dots");
            for (int i = 0; i < Dots; i++)
                dots.Add(UiKit.Div("loading-dot"));
            page.Add(title);
            page.Add(track);
            page.Add(percent);
            page.Add(dots);
            page.Add(tip);
            root.Add(page);

            page.style.opacity = 0f;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                page.style.opacity = t / FadeSeconds;
                yield return null;
            }
            page.style.opacity = 1f;

            // three seconds in all, also when the new scene sends the player straight on to another one
            float start = Time.unscaledTime;
            float shown = 0f;
            while (scene != null)
            {
                AsyncOperation load = SceneManager.LoadSceneAsync(scene);
                while (!load.isDone || Time.unscaledTime - start < Seconds)
                {
                    float time = Time.unscaledTime - start;
                    float real = load.isDone ? 1f : load.progress / 0.9f;
                    float wanted = Mathf.Min(real, Mathf.SmoothStep(0f, 1f, time / Seconds));
                    shown = Mathf.Max(shown, wanted);
                    fill.style.width = Length.Percent(shown * 100f);
                    percent.text = $"{Mathf.RoundToInt(shown * 100f)}%";
                    Animate(title, dots, time);
                    yield return null;
                }

                // the new scene has started by now and may want to go on
                scene = queued;
                queued = null;
            }

            percent.text = "100%";
            fill.style.width = Length.Percent(100f);
            for (float t = FadeSeconds; t > 0f; t -= Time.unscaledDeltaTime)
            {
                page.style.opacity = t / FadeSeconds;
                yield return null;
            }

            running = null;
            string late = queued;
            queued = null;
            Destroy(gameObject);
            if (late != null)
                Load(late);
        }
    }
}
