using System;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Small helpers to build UI Toolkit elements in code, and the shared animations.
    // Styles live in UI/Hub/HubScreen.uss. Texts are English (in-game labels).
    public static class UiKit
    {
        public static VisualElement Div(params string[] classes)
        {
            var e = new VisualElement();
            foreach (string c in classes)
                if (!string.IsNullOrEmpty(c))
                    e.AddToClassList(c);
            return e;
        }

        public static Label Text(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (string c in classes)
                if (!string.IsNullOrEmpty(c))
                    l.AddToClassList(c);
            return l;
        }

        public static Button Btn(string text, Action onClick, params string[] classes)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            foreach (string c in classes)
                if (!string.IsNullOrEmpty(c))
                    b.AddToClassList(c);
            return b;
        }

        public static VisualElement Icon(Sprite sprite, params string[] classes)
        {
            var e = Div(classes);
            e.AddToClassList("icon");
            e.pickingMode = PickingMode.Ignore;
            if (sprite != null)
                e.style.backgroundImage = new StyleBackground(sprite);
            return e;
        }

        public static Sprite UiIcon(string name) => Resources.Load<Sprite>("Icons/" + name);

        // An item icon, or a gray tile with the item's first letter if it has none.
        public static VisualElement ItemIcon(ItemDefinition item, params string[] classes)
        {
            VisualElement e = Icon(item != null ? item.Icon : null, classes);
            return e;
        }

        public static string Plural(int count, string one, string many) => count == 1 ? one : many;

        // ----- Animation -----

        // The element starts small and transparent and grows to its size ("pop"). Needs the "pop" class in USS.
        public static void PopIn(VisualElement e, long delayMs = 0)
        {
            e.AddToClassList("pop");
            e.schedule.Execute(() => e.RemoveFromClassList("pop")).StartingIn(30 + delayMs);
        }

        // A short scale bump, for a value that just changed.
        public static void Bump(VisualElement e)
        {
            e.AddToClassList("bump");
            e.schedule.Execute(() => e.RemoveFromClassList("bump")).StartingIn(140);
        }

        // Counts a label's number from one value to another.
        public static void CountTo(Label label, int from, int to, string format = "{0}", int durationMs = 450)
        {
            if (from == to)
            {
                label.text = string.Format(format, to);
                return;
            }

            long start = Time.frameCount;
            float t0 = Time.unscaledTime;
            IVisualElementScheduledItem item = null;
            item = label.schedule.Execute(() =>
            {
                float k = Mathf.Clamp01((Time.unscaledTime - t0) * 1000f / durationMs);
                k = 1f - (1f - k) * (1f - k);
                label.text = string.Format(format, Mathf.RoundToInt(Mathf.Lerp(from, to, k)));
                if (k >= 1f)
                    item.Pause();
            }).Every(16);
            Bump(label);
        }

        // Staggered pop-in for the children of a list.
        public static void PopChildren(VisualElement parent, long stepMs = 35)
        {
            long delay = 0;
            foreach (VisualElement child in parent.Children())
            {
                PopIn(child, delay);
                delay += stepMs;
                if (delay > 400)
                    delay = 400;
            }
        }
    }
}
