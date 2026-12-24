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
        const int Stripes = 28;
        const float StripeGap = 52f;

        static readonly string[] Tips =
        {
            "What you carry out is yours. What you leave behind is gone.",
            "Follow the green smoke to extract.",
            "A dodge at the right moment is worth more than armor.",
            "Your forges keep working while you are away.",
            "Pack rounds before you leave the camp.",
            "Die out there and some of what you wear can stay out there. Keep a spare in the storage.",
        };

        static LoadingScreen running;
        public static bool Showing => running != null;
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

        // The picture stands still. Only the bar lives: its stripes run and the spark at the tip pulses.
        static void Animate(VisualElement stripes, VisualElement spark, float time)
        {
            stripes.style.translate = new Translate(time * 46f % StripeGap, 0f);
            float pulse = 0.8f + 0.2f * Mathf.Sin(time * 9f);
            spark.style.scale = new Scale(new Vector3(pulse, pulse, 1f));
        }

        static void PlaceArt(VisualElement art, Vector2 room)
        {
            if (!(room.x > 0f) || !(room.y > 0f) || Screen.width <= 0)
                return;
            float k = room.x / Screen.width;
            ScreenInsets i = ScreenInsets.Current();
            Rect at = LoadingLayout.Art(room, i.Top * k, Mathf.Max(i.Left, i.Right) * k);
            art.style.left = at.x;
            art.style.top = at.y;
            art.style.width = at.width;
            art.style.height = at.height;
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
            // the painted loading picture carries the logo
            var art = UiKit.Div("loading-art");
            var track = UiKit.Div("loading-track");
            var fill = UiKit.Div("loading-fill");
            var stripes = UiKit.Div("loading-stripes");
            for (int i = 0; i < Stripes; i++)
            {
                var stripe = UiKit.Div("loading-stripe");
                stripe.style.left = (i - 1) * StripeGap;
                stripes.Add(stripe);
            }

            fill.Add(stripes);
            fill.Add(UiKit.Div("loading-shine"));
            track.Add(fill);
            var spark = UiKit.Div("loading-spark");
            track.Add(spark);
            var percent = UiKit.Text("0%", "loading-percent");
            percent.pickingMode = PickingMode.Ignore;
            track.Add(percent);
            var tip = UiKit.Text(Tips[Random.Range(0, Tips.Length)], "loading-tip");
            var bottom = UiKit.Div("loading-bottom");
            bottom.Add(track);
            bottom.Add(tip);
            page.Add(art);
            page.Add(bottom);
            root.Add(page);
            page.RegisterCallback<GeometryChangedEvent>(e => PlaceArt(art, e.newRect.size));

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
                    spark.style.left = Length.Percent(shown * 100f);
                    percent.text = $"{Mathf.RoundToInt(shown * 100f)}%";
                    Animate(stripes, spark, time);
                    yield return null;
                }

                // the new scene has started by now and may want to go on
                scene = queued;
                queued = null;
            }

            percent.text = "100%";
            fill.style.width = Length.Percent(100f);
            spark.style.left = Length.Percent(100f);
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
