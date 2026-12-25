using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // What is this small picture? A tap on a needed item (trader, forge, buildings, storage cases) opens this card: the item in
    // large, how many there are and where it is found.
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

            var buttons = UiKit.Div("popup-buttons");
            var close = UiKit.Btn("Close", () => ctx.Host.HidePopup(), "plain");
            close.name = "info-close";
            buttons.Add(close);
            card.Add(buttons);
            ctx.Host.ShowPopup(card);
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
