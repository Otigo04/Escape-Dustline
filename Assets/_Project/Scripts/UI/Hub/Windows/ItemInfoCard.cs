using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What is this small picture? A tap on a needed item (trader, forge, buildings, storage cases) opens this card: the item in
    // large, how many there are, where it is found, and a button to look for it in raids (GameState.Tracking).
    public static class ItemInfoCard
    {
        static LootSources sources;

        // Makes a chip with a needed item open its card.
        public static void Opens(VisualElement chip, HubContext ctx, ItemDefinition item, int need)
        {
            if (chip == null || item == null || ctx?.Host == null)
                return;
            chip.AddToClassList("info-chip");
            HitArea.Pad(chip, 6f);
            Audio.UiSounds.Taps(chip);
            chip.RegisterCallback<ClickEvent>(e =>
            {
                Show(ctx, item, need);
                e.StopPropagation();
            });
        }

        public static void Show(HubContext ctx, ItemDefinition item, int need)
        {
            var card = UiKit.Div("popup-card", "info-card");
            card.name = "item-info";

            var head = UiKit.Div("info-head");
            head.Add(UiKit.ItemIcon(item, "popup-icon"));
            var text = UiKit.Div("info-text");
            var name = UiKit.Text(item.DisplayName, "popup-name");
            name.style.color = RarityColors.Get(item.Rarity);
            text.Add(name);
            text.Add(UiKit.Text(item.Rarity.ToString(), "popup-sub"));
            text.Add(UiKit.Text(OwnedText(ctx.State, item, need), "popup-owned"));
            head.Add(text);
            card.Add(head);

            VisualElement ammo = WindowParts.AmmoLine(item, ctx);
            if (ammo != null)
                card.Add(ammo);
            if (!string.IsNullOrEmpty(item.Description))
                card.Add(UiKit.Text(item.Description, "popup-text"));
            if (sources == null)
                sources = LootSources.Load();
            card.Add(UiKit.Text(FoundText(sources, item), "popup-text", "info-found"));

            if (need > 0)
                card.Add(TrackedRow(ctx, item, need));

            var buttons = UiKit.Div("popup-buttons");
            if (need > 0)
                buttons.Add(TrackButton(ctx, item, need));
            var close = UiKit.Btn("Close", () => ctx.Host.HidePopup(), "plain");
            close.name = "info-close";
            buttons.Add(close);
            card.Add(buttons);
            ctx.Host.ShowPopup(card);
        }

        static Button TrackButton(HubContext ctx, ItemDefinition item, int need)
        {
            GameState state = ctx.State;
            bool on = state.IsTracked(item), enough = state.OwnedAnywhere(item) >= need;
            Button track = UiKit.Btn(on ? "Stop tracking" : enough ? "You have enough" : "Track", () =>
            {
                if (on)
                    state.Untrack(item);
                else if (state.Track(item, need) == TrackResult.Full)
                    ctx.Toast?.Invoke($"You already track {GameState.MaxTracked} items. Tap one of them to stop it");
                Show(ctx, item, need);
            }, on ? "btn-accent" : "btn-primary");
            track.name = "info-track";
            track.SetEnabled(on || !enough);
            return track;
        }

        // What is tracked already, each with its own card behind it, so one can be let go. A line of help while there is none.
        static VisualElement TrackedRow(HubContext ctx, ItemDefinition shown, int need)
        {
            var row = UiKit.Div("info-tracked");
            if (ctx.State.Tracked.Count == 0)
            {
                row.Add(UiKit.Text("Track it: it shows in your raids and is marked in crates", "popup-sub"));
                return row;
            }

            row.Add(UiKit.Text($"Tracked {ctx.State.Tracked.Count}/{GameState.MaxTracked}", "popup-sub"));
            foreach (GameState.TrackedItem tracked in ctx.State.Tracked)
            {
                var chip = UiKit.Div("info-tracked-item");
                chip.EnableInClassList("shown", tracked.Item == shown);
                chip.Add(UiKit.ItemIcon(tracked.Item, "info-tracked-icon"));
                if (tracked.Item != shown)
                    Opens(chip, ctx, tracked.Item, tracked.Need);
                row.Add(chip);
            }

            return row;
        }

        // "2 of 5 in your storage, 1 in your backpack": what is paid with lies in the storage and its cases.
        public static string OwnedText(GameState state, ItemDefinition item, int need)
        {
            int stored = state.CountOwned(item), carried = state.Backpack.CountOf(item) + state.SafeBox.CountOf(item);
            string text = need > 0 ? $"{stored} of {need} in your storage" : $"{stored} in your storage";
            return carried > 0 ? $"{text}, {carried} in your backpack" : text;
        }

        public static string FoundText(LootSources places, ItemDefinition item)
        {
            string where = places != null ? places.Where(item) : "";
            if (where.Length == 0)
                return "Not found in normal crates";
            RaidMap from = LootSources.FirstMap(item);
            return from != null ? $"Found in: {where}. From {from.Name} on" : $"Found in: {where}";
        }
    }
}
