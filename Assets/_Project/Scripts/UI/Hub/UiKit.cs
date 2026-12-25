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

        // Button labels that get an icon automatically (Resources/Icons/<name>.png). Without the file the button is text only.
        static readonly (string label, string icon)[] ButtonIcons =
        {
            ("buy", "act_buy"), ("sell all valuables", "act_sell_all"), ("sell", "act_sell"), ("take off", "act_unequip"),
            ("equip", "act_equip"), ("sort", "act_sort"), ("drop", "act_drop"), ("pick up", "act_pickup"), ("barter", "act_barter"), ("craft", "act_craft"), ("place", "act_place"), ("rotate", "act_rotate"),
            ("store", "act_store"), ("deselect", "act_deselect"), ("done", "act_done"), ("shop", "ui_shop"), ("deploy", "act_deploy"),
            ("claim", "act_claim"), ("save name", "act_rename"), ("reset", "act_reset"), ("x", "ui_close"),
            ("learn", "ui_learn"), ("all", "tab_all"), ("materials", "tab_materials"), ("valuables", "tab_valuables"), ("gear", "tab_armor"), ("supplies", "tab_consumables"),
            ("hair", "tab_hair"), ("hat", "tab_hat"), ("top", "tab_top"), ("pants", "tab_pants"), ("backpack", "tab_backpack"), ("skin", "tab_skin"),
        };

        static string ButtonIconFor(string text)
        {
            string t = text.Trim().ToLowerInvariant();
            foreach (var (label, icon) in ButtonIcons)
                if (t == label || (label.Length > 3 && t.StartsWith(label)) || (label == "buy" && t.StartsWith("buy ")))
                    return icon;
            return null;
        }

        public static Button Btn(string text, Action onClick, params string[] classes)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            foreach (string c in classes)
                if (!string.IsNullOrEmpty(c))
                    b.AddToClassList(c);

            // "plain" buttons stay without a picture, so a row of tabs looks the same
            string iconName = b.ClassListContains("plain") ? null : ButtonIconFor(text);
            Sprite sprite = iconName != null ? Resources.Load<Sprite>("Icons/" + iconName) : null;
            if (sprite != null)
            {
                // a Button draws its own text, so with an icon the text moves into a child label next to it
                b.text = "";
                b.Add(Icon(sprite, "btn-icon"));
                // the close button shows the painted X alone
                if (iconName != "ui_close")
                    b.Add(Text(text, "btn-label"));
                b.AddToClassList("has-icon");
            }

            return b;
        }

        // A red dot on the corner of a button. A Button only measures its own text while it has no children, so the text
        // moves into a child label first; without that the button shrinks to a stub.
        public static VisualElement AddDot(Button button, string className)
        {
            if (!string.IsNullOrEmpty(button.text))
            {
                string text = button.text;
                button.text = "";
                button.Add(Text(text, "btn-label"));
                button.AddToClassList("has-icon");
            }

            VisualElement dot = Div("dot-badge", className);
            dot.pickingMode = PickingMode.Ignore;
            button.Add(dot);
            return dot;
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

        // Old names keep working until a newer icon with the canonical name exists.
        static readonly System.Collections.Generic.Dictionary<string, string> IconFallbacks = new System.Collections.Generic.Dictionary<string, string>
        {
            { "ui_storage", "ui_crate" }, { "act_search", "ui_crate" }, { "ui_look", "ui_person" }, { "ui_build", "ui_hammer" }, { "ui_settings", "ui_gear" },
        };

        public static Sprite UiIcon(string name)
        {
            Sprite sprite = Resources.Load<Sprite>("Icons/" + name);
            if (sprite == null && IconFallbacks.TryGetValue(name, out string fallback))
                sprite = Resources.Load<Sprite>("Icons/" + fallback);
            return sprite;
        }

        static readonly string[] Bosses =
        {
            "warlord", "captain", "reaper", "foreman", "dynamo", "compactor", "switchman", "powderman", "dschungelmungel", "bullnuss", "poacher", "lampman", "paulingo",
            "lineman", "weatherman", "announcer"
        };

        // The face of a boss. Takes the name of its asset (Enemy_Foreman) as well as the target of a quest (the_foreman).
        public static string BossIcon(string id)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (string boss in Bosses)
                    if (id.IndexOf(boss, StringComparison.OrdinalIgnoreCase) >= 0)
                        return "boss_" + boss;
            return "quest_boss";
        }

        // An item icon, or a gray tile with the item's first letter if it has none.
        public static VisualElement ItemIcon(ItemDefinition item, params string[] classes)
        {
            VisualElement e = Icon(item != null ? item.Icon : null, classes);
            return e;
        }

        static readonly System.Collections.Generic.Dictionary<Sprite, Rect> artRects = new System.Collections.Generic.Dictionary<Sprite, Rect>();

        // The part of a sprite that is really painted, 0 to 1 from the top left, taken from its outline mesh.
        public static Rect ArtRect(Sprite sprite)
        {
            if (sprite == null)
                return new Rect(0f, 0f, 1f, 1f);
            if (artRects.TryGetValue(sprite, out Rect known))
                return known;

            Bounds all = sprite.bounds;
            Vector2 min = all.max, max = all.min;
            foreach (Vector2 v in sprite.vertices)
            {
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }

            var art = max.x > min.x && max.y > min.y
                ? new Rect((min.x - all.min.x) / all.size.x, (all.max.y - max.y) / all.size.y, (max.x - min.x) / all.size.x, (max.y - min.y) / all.size.y)
                : new Rect(0f, 0f, 1f, 1f);
            artRects[sprite] = art;
            return art;
        }

        // The painted frame of an item's rarity behind a card or slot.
        public static void Frame(VisualElement e, Rarity rarity)
        {
            e.AddToClassList("frame");
            e.AddToClassList("frame-" + (rarity > Rarity.Legendary ? Rarity.Legendary : rarity).ToString().ToLowerInvariant());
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

        // Off while a window rebuilds itself, so it does not blink every time something changes.
        public static bool Animate { get; set; } = true;

        // Staggered pop-in for the children of a list.
        public static void PopChildren(VisualElement parent, long stepMs = 35)
        {
            if (!Animate)
                return;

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
