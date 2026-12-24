using UnityEngine;

namespace Dustline.Fx
{
    // The floating lines over enemies' heads (Enemies.Barks): a few pooled text meshes with a dark shadow, that pop in,
    // follow the speaker and fade. Never more than Count at once; a new line takes the oldest bubble.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BarkBubbles : MonoBehaviour
    {
        const int Count = 4;
        const float Life = 1.7f;
        const float CharacterSize = 0.03f;

        sealed class Bubble
        {
            public TextMesh text, shadow;
            public Transform root;
            public Transform follow;
            public float height, age;
            public Color color;
            public bool urgent;
        }

        static BarkBubbles instance;
        readonly Bubble[] bubbles = new Bubble[Count];
        int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static void Show(Transform speaker, float height, string line, Color color, bool urgent)
        {
            if (!Application.isPlaying || speaker == null)
                return;
            if (instance == null)
            {
                var go = new GameObject("Bark Bubbles");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<BarkBubbles>();
            }
            instance.Place(speaker, height, line, color, urgent);
        }

        void Awake()
        {
            Font font = Dustline.UI.GameFont.Legacy;
            for (int i = 0; i < Count; i++)
            {
                var root = new GameObject("Bark " + i).transform;
                root.SetParent(transform, false);
                var b = new Bubble { root = root };
                b.shadow = MakeText(root, "Shadow", font, new Vector3(0.035f, -0.035f, 0.03f));
                b.text = MakeText(root, "Text", font, Vector3.zero);
                root.gameObject.SetActive(false);
                bubbles[i] = b;
            }
        }

        static TextMesh MakeText(Transform parent, string objectName, Font font, Vector3 offset)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 96;
            text.characterSize = CharacterSize;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.fontStyle = FontStyle.Bold;
            if (font != null)
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return text;
        }

        void Place(Transform speaker, float height, string line, Color color, bool urgent)
        {
            // the same speaker reuses its bubble, so one enemy never has two lines stacked
            Bubble b = null;
            for (int i = 0; i < Count; i++)
                if (bubbles[i].follow == speaker && bubbles[i].root.gameObject.activeSelf)
                    b = bubbles[i];
            if (b == null)
            {
                b = bubbles[next];
                next = (next + 1) % Count;
            }

            b.follow = speaker;
            b.height = height;
            b.age = 0f;
            b.color = color;
            b.urgent = urgent;
            b.text.text = line;
            b.shadow.text = line;
            b.text.color = color;
            b.shadow.color = new Color(0f, 0f, 0f, 0.75f);
            b.root.gameObject.SetActive(true);
            Follow(b, Camera.main);
        }

        void Follow(Bubble b, Camera cam)
        {
            b.root.position = b.follow.position + Vector3.up * b.height;
            if (cam != null)
                b.root.rotation = cam.transform.rotation;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < Count; i++)
            {
                Bubble b = bubbles[i];
                if (!b.root.gameObject.activeSelf)
                    continue;

                b.age += dt;
                if (b.age >= Life || b.follow == null)
                {
                    b.root.gameObject.SetActive(false);
                    b.follow = null;
                    continue;
                }

                // whoever the player cannot see does not show where he stands by talking
                bool seen = !World.Unseen.Is(b.follow.gameObject);
                b.text.GetComponent<MeshRenderer>().enabled = seen;
                b.shadow.GetComponent<MeshRenderer>().enabled = seen;

                Follow(b, cam);
                // a pop, a slow rise, a fade over the last third; a grenade warning shakes a little
                float pop = b.age < 0.12f ? Mathf.Lerp(1.6f, 1f, b.age / 0.12f) : 1f;
                float scale = (b.urgent ? 1.25f : 1f) * pop;
                b.root.localScale = Vector3.one * scale;
                b.root.position += Vector3.up * (b.age * 0.25f);
                if (b.urgent && b.age < 0.6f)
                    b.root.position += b.root.right * (Mathf.Sin(b.age * 60f) * 0.03f);

                float k = b.age / Life;
                float alpha = k < 0.66f ? 1f : 1f - (k - 0.66f) / 0.34f;
                Color c = b.color;
                c.a = alpha;
                b.text.color = c;
                b.shadow.color = new Color(0f, 0f, 0f, 0.75f * alpha);
            }
        }
    }
}
