using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The moment an epic or better item turns up in a container: turning rays, the big icon and the name for about a
    // second. It never takes a touch and never stops the raid, the container window below stays usable.
    public class LootMoment : VisualElement
    {
        const float InSeconds = 0.14f;
        const float OutSeconds = 0.25f;

        readonly CrateGlow glow;
        readonly VisualElement card, icon;
        readonly Label rarityLabel, nameLabel;
        readonly Queue<ItemDefinition> waiting = new Queue<ItemDefinition>();

        float time, length, last;
        bool running;

        public static bool Worth(Rarity rarity) => rarity >= Rarity.Epic;

        // The rarer, the longer.
        public static float Seconds(Rarity rarity) => 1f + 0.35f * Mathf.Max(0, rarity - Rarity.Epic);

        public LootMoment()
        {
            AddToClassList("loot-moment");
            pickingMode = PickingMode.Ignore;
            style.display = DisplayStyle.None;

            glow = new CrateGlow();
            glow.AddToClassList("crate-glow");
            Add(glow);
            card = UiKit.Div("loot-moment-card");
            card.pickingMode = PickingMode.Ignore;
            rarityLabel = UiKit.Text("", "loot-moment-rarity");
            icon = UiKit.Icon(null, "loot-moment-icon");
            nameLabel = UiKit.Text("", "loot-moment-name");
            card.Add(rarityLabel);
            card.Add(icon);
            card.Add(nameLabel);
            Add(card);
        }

        public void Show(ItemDefinition item)
        {
            if (item == null)
                return;
            waiting.Enqueue(item);
            if (running)
                return;
            running = true;
            Next();
            last = Time.unscaledTime;
            schedule.Execute(Tick).Every(16).Until(() => !running);
        }

        // The window was closed or the raid is over.
        public void Stop()
        {
            waiting.Clear();
            running = false;
            style.display = DisplayStyle.None;
        }

        void Next()
        {
            ItemDefinition item = waiting.Dequeue();
            Color color = RarityColors.Get(item.Rarity);
            time = 0f;
            length = Seconds(item.Rarity);
            glow.Set(color, 0.7f + 0.15f * (item.Rarity - Rarity.Epic));
            icon.style.backgroundImage = new StyleBackground(item.Icon);
            rarityLabel.text = item.Rarity.ToString().ToUpperInvariant() + "!";
            rarityLabel.style.color = color;
            nameLabel.text = item.DisplayName;
            style.display = DisplayStyle.Flex;
            Apply();
            BringToFront();
        }

        void Tick()
        {
            if (!running)
                return;
            float now = Time.unscaledTime;
            float dt = Mathf.Min(0.05f, now - last);
            last = now;
            time += dt;
            glow.Spin(dt);
            Apply();
            if (time < length)
                return;
            if (waiting.Count > 0)
                Next();
            else
                Stop();
        }

        void Apply()
        {
            float grow = Mathf.Clamp01(time / InSeconds);
            // lands a little too big and settles
            float size = grow < 1f ? Mathf.Lerp(0.4f, 1.15f, grow) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((time - InSeconds) / 0.12f));
            card.style.scale = new Scale(new Vector2(size, size));
            style.opacity = Mathf.Min(grow, Mathf.Clamp01((length - time) / OutSeconds));
        }
    }
}
