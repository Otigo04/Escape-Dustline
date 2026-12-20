using Dustline.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Dustline.Enemies
{
    // A small bar above the enemy that faces the camera. Hidden until the enemy has taken damage.
    [RequireComponent(typeof(Health))]
    public class EnemyHealthBar : MonoBehaviour
    {
        const float PixelWidth = 100f;
        const float PixelHeight = 12f;

        [SerializeField] float height = 1.6f;
        [SerializeField, Min(0.1f)] float width = 1.2f;

        Health health;
        GameObject root;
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

            // Face the camera and stay at a fixed height, no matter how the enemy turns.
            root.transform.SetPositionAndRotation(transform.position + Vector3.up * height, cameraTransform.rotation);
        }

        void Build()
        {
            root = new GameObject("Health Bar");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.up * height;

            var canvas = root.AddComponent<Canvas>();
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
