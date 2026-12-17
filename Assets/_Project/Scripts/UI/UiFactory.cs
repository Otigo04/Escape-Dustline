using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Dustline.UI
{
    // Small helpers to build uGUI in code, matching the existing UI (legacy Text, 1920x1080 reference).
    public static class UiFactory
    {
        public static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.1f, 0.85f);
        public static readonly Color TextColor = new Color(0.93f, 0.93f, 0.9f, 1f);

        static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // Touch and mouse input need an event system with the Input System module.
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color, bool blocksInput = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blocksInput;
            return image.rectTransform;
        }

        public static Text CreateLabel(Transform parent, string name, string text, int fontSize, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var label = go.AddComponent<Text>();
            label.font = DefaultFont;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = color;
            label.text = text;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        public static Button CreateButton(Transform parent, string name, string caption, Vector2 size, UnityAction onClick)
        {
            RectTransform rect = CreatePanel(parent, name, new Color(0.2f, 0.45f, 0.3f, 1f), true);
            rect.sizeDelta = size;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            button.onClick.AddListener(onClick);

            Text label = CreateLabel(rect, "Label", caption, 44, TextAnchor.MiddleCenter, Color.white);
            Stretch(label.rectTransform, 0f);
            return button;
        }

        // Background plus a fill that grows from the left. Returns the fill, set fill.anchorMax.x to the fraction.
        public static RectTransform CreateBar(Transform parent, string name, Vector2 size, Color background, Color fillColor, out RectTransform fill)
        {
            RectTransform root = CreatePanel(parent, name, background);
            root.sizeDelta = size;

            fill = CreatePanel(root, "Fill", fillColor);
            Stretch(fill, 0f);
            return root;
        }

        public static void Stretch(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        // Places a rect relative to one anchor point of its parent (corner, edge or center).
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 anchoredPosition)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
        }
    }
}
