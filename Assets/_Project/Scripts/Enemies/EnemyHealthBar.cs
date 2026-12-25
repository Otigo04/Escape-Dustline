using Dustline.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.Enemies
{
    // A small bar above the enemy that faces the camera. Hidden until the enemy has taken damage.
    [RequireComponent(typeof(Health))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class EnemyHealthBar : MonoBehaviour
    {
        const float PixelWidth = 100f;
        const float PixelHeight = 12f;

        [SerializeField] float height = 1.6f;
        [SerializeField, Min(0.1f)] float width = 1.2f;

        // Set by a map with cover to hide in (the crop of Harvest Fields): true while the bar must not give it away.
        public static System.Func<Health, bool> Concealed = Never;
        static bool Never(Health body) => false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Concealed = Never;

        // Meters above the middle of the body, for things that are taller than a person.
        public float Height { get => height; set => height = value; }

        // While he hides himself (fog, a loudspeaker) his bar must not give him away.
        public bool Hidden { get; set; }

        // Back to showing every bar.
        public static void ShowAll() => Concealed = Never;

        Health health;
        GameObject root;
        Canvas canvas;
        RectTransform fill;
        Transform cameraTransform;

        void Awake()
        {
            health = GetComponent<Health>();
            Build();
        }

        void OnEnable()
        {
            health.Changed += Refresh;
            health.Died += OnDied;
        }

        void OnDisable()
        {
            health.Changed -= Refresh;
            health.Died -= OnDied;
        }

        void LateUpdate()
        {
            if (!root.activeSelf)
                return;

            if (cameraTransform == null)
            {
                if (Camera.main == null)
                    return;
                cameraTransform = Camera.main.transform;
            }

            bool shown = !Hidden && !Concealed(health) && !World.Unseen.Is(gameObject);
            if (canvas.enabled != shown)
                canvas.enabled = shown;
            if (!shown)
                return;

            // Face the camera and stay at a fixed height, no matter how the enemy turns.
            root.transform.SetPositionAndRotation(transform.position + Vector3.up * height, cameraTransform.rotation);
        }

        void Build()
        {
            root = new GameObject("Health Bar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.up * height;

            canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(PixelWidth, PixelHeight);
            rect.localScale = Vector3.one * (width / PixelWidth);

            CreateImage("Background", root.transform, new Color(0f, 0f, 0f, 0.65f));
            fill = CreateImage("Fill", root.transform, new Color(0.85f, 0.2f, 0.2f, 1f));

            root.SetActive(false);
        }

        static RectTransform CreateImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        void Refresh(Health source)
        {
            if (source.IsDead || source.Current >= source.Max)
                return;

            if (!root.activeSelf)
                root.SetActive(true);

            fill.anchorMax = new Vector2(source.Fraction, 1f);
        }

        void OnDied(Health source) => root.SetActive(false);

        // The fill color: red for standard enemies, the tier color for veterans and champions (EnemyTiers).
        public void SetColor(Color color)
        {
            if (fill != null)
                fill.GetComponent<Image>().color = color;
        }
    }
}
