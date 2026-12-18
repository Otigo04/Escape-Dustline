using Dustline.Loot;
using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The contents of an opened container. The items show up one after another (a "?" slot with a filling bar is the one that
    // is coming next), then the player taps an item to take it. The game keeps running while this window is open.
    public class ContainerWindow : HubWindow
    {
        readonly LootContainer container;
        readonly PlayerInventory player;
        readonly PlayerSkills skills;
        int lastRevealed = -1;

        public ContainerWindow(LootContainer container, PlayerInventory player, PlayerSkills skills)
        {
            this.container = container;
            this.player = player;
            this.skills = skills;
        }

        public LootContainer Container => container;

        public override string Title => container.Definition != null ? container.Definition.DisplayName : "Container";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;
        public override bool PausesGame => false;

        public override void OnOpen()
        {
            container.Loot.Revealed += OnRevealed;
            container.Loot.Changed += Refresh;
            player.Inventory.Changed += Refresh;
            skills.Changed += Refresh;
        }

        public override void OnClose()
        {
            container.Loot.Revealed -= OnRevealed;
            container.Loot.Changed -= Refresh;
            player.Inventory.Changed -= Refresh;
            skills.Changed -= Refresh;
        }

        void OnRevealed(int index) => lastRevealed = index;

        void Refresh() => Ctx?.Host?.Rebuild();

        public override void Build(VisualElement body)
        {
            ContainerLoot loot = container.Loot;

            var header = UiKit.Div("ct-header");
            header.Add(BuildSkill());
            int left = loot.AvailableCount;
            string status = loot.FullyRevealed
                ? (loot.IsEmpty ? "Empty" : $"{left} {UiKit.Plural(left, "item", "items")} left")
                : "Searching...";
            header.Add(UiKit.Text(status, "ct-status"));
            body.Add(header);

            if (!string.IsNullOrEmpty(container.Definition?.Description))
                body.Add(UiKit.Text(container.Definition.Description, "ct-desc"));

            var grid = UiKit.Div("ct-grid");
            for (int i = 0; i < loot.Slots.Count; i++)
                grid.Add(BuildSlot(loot, i));
            body.Add(grid);

            var buttons = UiKit.Div("ct-buttons");
            var all = UiKit.Btn("Take all", TakeAll, "btn-accent");
            all.SetEnabled(left > 0);
            buttons.Add(all);
            body.Add(buttons);
            body.Add(WindowParts.Hint(loot.IsEmpty ? "Nothing left in here." : "Items show up one by one. A higher Searching level makes it faster."));
        }

        VisualElement BuildSkill()
        {
            var box = UiKit.Div("ct-skill");
            var row = UiKit.Div("ct-skill-row");
            row.Add(UiKit.Text("Searching", "ct-skill-name"));
            row.Add(UiKit.Text(skills.SearchingMaxed ? $"Lv {skills.SearchingLevel} MAX" : $"Lv {skills.SearchingLevel}", "ct-skill-level"));
            box.Add(row);
            var track = UiKit.Div("bar-track");
            var fill = UiKit.Div("bar-fill", "xp");
            fill.style.width = Length.Percent(skills.SearchingProgress * 100f);
            track.Add(fill);
            box.Add(track);
            return box;
        }

        VisualElement BuildSlot(ContainerLoot loot, int index)
        {
            ContainerLoot.Slot data = loot.Slots[index];
            var slot = UiKit.Div("inv-slot");

            if (data.Taken)
            {
                slot.AddToClassList("empty");
                return slot;
            }

            if (!data.Revealed)
            {
                slot.AddToClassList("empty");
                slot.AddToClassList("ct-hidden");
                slot.Add(UiKit.Text("?", "ct-mark"));

                bool next = !loot.FullyRevealed && IndexOfNext(loot) == index;
                if (next)
                {
                    slot.AddToClassList("ct-next");
                    var fill = UiKit.Div("ct-progress");
                    fill.pickingMode = PickingMode.Ignore;
                    slot.Add(fill);
                    float seconds = Mathf.Max(0.05f, container.Definition.RevealSeconds * skills.RevealTimeMultiplier);
                    fill.schedule.Execute(() => fill.style.height = Length.Percent(Mathf.Clamp01(loot.Progress / seconds) * 100f)).Every(30);
                }

                return slot;
            }

            ItemStack stack = data.Stack;
            var rarity = UiKit.Div("inv-rarity");
            rarity.style.backgroundColor = RarityColors.Get(stack.Item.Rarity);
            slot.Add(rarity);
            slot.Add(UiKit.ItemIcon(stack.Item, "inv-icon"));
            if (stack.Count > 1)
                slot.Add(UiKit.Text("x" + stack.Count, "inv-count"));
            slot.Add(UiKit.Text(stack.Item.DisplayName, "ct-name"));

            if (index == lastRevealed)
            {
                // the newest item pops in
                slot.AddToClassList("ct-fresh");
                slot.schedule.Execute(() => slot.RemoveFromClassList("ct-fresh")).StartingIn(40);
                lastRevealed = -1;
            }

            int captured = index;
            slot.RegisterCallback<ClickEvent>(e => Take(captured));
            return slot;
        }

        static int IndexOfNext(ContainerLoot loot)
        {
            for (int i = 0; i < loot.Slots.Count; i++)
                if (!loot.Slots[i].Revealed)
                    return i;
            return -1;
        }

        void Take(int index)
        {
            ContainerLoot.Slot slot = container.Loot.Slots[index];
            string name = slot.Stack.Item != null ? slot.Stack.Item.DisplayName : "item";
            if (container.Loot.Take(index, player.Inventory))
                Ctx.Toast("Took " + name);
            else
                Ctx.Toast("Backpack is full");
        }

        void TakeAll()
        {
            int before = container.Loot.AvailableCount;
            container.Loot.TakeAll(player.Inventory);
            if (container.Loot.AvailableCount > 0 && container.Loot.AvailableCount == before)
                Ctx.Toast("Backpack is full");
            else if (container.Loot.AvailableCount > 0)
                Ctx.Toast("Took what fits");
        }
    }
}
