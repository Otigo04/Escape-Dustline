using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The key ring: every key the player owns, what it opens and how often it still turns. Opened from the storage.
    public sealed class KeyRingWindow : HubWindow
    {
        public override string Title => "Key ring";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            KeyRing ring = Ctx.State.Keys;
            body.Add(WindowParts.Hint("Keys you bring home hang here. They take no space, are with you in every raid and are not lost when you die."));
            var list = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Enable(list);
            DragScroll.Keep(list, "key-ring");
            list.AddToClassList("trade-list");
            body.Add(list);
            int shown = 0;
            // in the order of the maps
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                int uses = ring.UsesLeft(room.Key);
                if (uses <= 0 || Ctx.Items == null || !Ctx.Items.TryGet(room.Key, out ItemDefinition item))
                    continue;
                shown++;
                list.Add(WindowParts.ItemRow(item, $"{RaidMaps.Get(room.Map).Name}: {room.Place}",
                    UiKit.Text($"{uses} {UiKit.Plural(uses, "use", "uses")}", "row-name")));
            }
            if (shown == 0)
                list.Add(WindowParts.Hint("No keys yet. Raiders and crates of a map carry the keys to its locked rooms, the Scrap Dealer sells the simple ones."));
        }
    }
}
