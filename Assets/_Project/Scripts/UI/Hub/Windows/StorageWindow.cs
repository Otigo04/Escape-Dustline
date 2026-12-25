using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The storage, as a grid like the backpack (Tarkov style): the backpack and what is worn on the left, the storage on the
    // right, folded to the width of the screen (StorageFold). Items sit where you put them. Works on the real grids, so every move is saved.
    // Tabs above the storage switch to the storage cases (StorageCaseView, docs/storage-cases.md).
    public sealed class StorageWindow : InventoryWindow
    {
        readonly GameState state;
        readonly StorageCaseView cases;
        // the case on the right side, null = the storage itself
        StorageCase shown;
        // the page with the next size of a case that is bought already
        bool upgrading;

        public StorageWindow(HubContext ctx) : base("Storage", ctx.State.Backpack, ctx.State.Storage, "Storage")
        {
            state = ctx.State;
            cases = new StorageCaseView(ctx);
            Pauses = false;
            OtherScrolls = true;
            TakeAllLabel = null;
            PutAllLabel = "Store loot";
            // the line also holds the key ring and the case button, without pictures all of them fit over the grid
            PlainOtherButtons = true;
            CanSortOther = true;
            MoveToOtherLabel = "Store";
            MoveToMineLabel = "Take";
            Gear = state.Equipment;
            Equip = entry => RaidGear.Equip(state.Equipment, state.Backpack, state.Storage, entry);
            TakeOff = slot => RaidGear.TakeOff(state.Equipment, state.Backpack, state.Storage, slot);
            Safe = state.SafeBox;
        }

        // ----- Storage cases -----

        // A case that is not bought yet has no grid to use: items keep going into the storage behind its page.
        void Show(StorageCase box)
        {
            shown = box;
            upgrading = false;
            ShowOther(box != null && box.Owned ? box.Grid : state.Storage);
        }

        protected override string StashName => shown == null ? "stash" : "stash-" + shown.Definition.Id;
        protected override float OtherTabsHeight => StorageCaseView.TabsHeight;
        protected override VisualElement OtherTabs() => cases.Tabs(Show);
        protected override void PaintOtherTabs() => cases.Paint(shown);
        protected override string OtherRefuses => shown != null ? $"Only {shown.Definition.Goods} go in here" : base.OtherRefuses;

        protected override void AddOtherButtons(VisualElement head)
        {
            if (shown == null)
            {
                int keys = state.Keys.Keys.Count;
                if (keys > 0)
                {
                    Button ring = UiKit.Btn($"Keys {keys}", () => Ctx.Host.Open(new KeyRingWindow()), "btn-small", "plain");
                    ring.name = "key-ring";
                    ring.text = "";
                    ring.Add(UiKit.Icon(UiKit.UiIcon("ui_keyring"), "btn-icon"));
                    ring.Add(UiKit.Text(keys.ToString(), "btn-label"));
                    ring.AddToClassList("has-icon");
                    head.Add(ring);
                }

                bool any = false;
                foreach (StorageCase box in state.Cases)
                    any |= box.Owned;
                if (!any)
                    return;

                Button sort = UiKit.Btn("To cases", SortIntoCases, "btn-small", "btn-accent", "plain");
                sort.name = "sort-into-cases";
                head.Add(sort);
            }
            else if (shown.Owned && shown.Next != null)
            {
                Button bigger = UiKit.Btn("Upgrade", () => ShowUpgrade(true), "btn-small", "btn-accent");
                bigger.name = "upgrade-case";
                head.Add(bigger);
            }
        }

        protected override VisualElement OtherInstead()
        {
            if (shown == null || (shown.Owned && !upgrading))
                return null;
            return cases.Offer(shown, Buy, shown.Owned ? () => ShowUpgrade(false) : (System.Action)null);
        }

        void ShowUpgrade(bool on)
        {
            upgrading = on;
            Ctx.Host.Rebuild();
        }

        void Buy()
        {
            bool first = !shown.Owned;
            CaseResult result = state.BuyCase(shown.Definition.Id);
            if (result != CaseResult.Ok)
            {
                Ctx.Toast(GameState.Describe(result));
                return;
            }

            Ctx.Toast(first ? $"{shown.Definition.Name} bought. Tap To cases to fill it" : $"{shown.Definition.Name} is bigger now");
            // after the first one the storage is shown, that is where the sort button is
            Show(first ? null : shown);
        }

        void SortIntoCases()
        {
            var full = new List<StorageCase>();
            int moved = state.SortIntoCases(out int left, full);
            Ctx.Toast(SortMessage(moved, left, full));
            Moved?.Invoke();
            Ctx.Host.Rebuild();
        }

        // What the button did. A full case is named, so it is clear why something stays behind.
        public static string SortMessage(int moved, int left, IReadOnlyList<StorageCase> full)
        {
            string done = moved > 0 ? $"Moved {moved} {UiKit.Plural(moved, "piece", "pieces")} into your cases" : "";
            if (left <= 0)
                return moved > 0 ? done : "Everything is in its case already";
            string names = full.Count == 1 ? full[0].Definition.Name + " is full" : "Your cases are full";
            return moved > 0 ? $"{done}. {names}" : names;
        }

        // "Store loot" puts everything where it belongs, whatever tab is open.
        protected override void PutAway(GridInventory.Entry entry) => state.StoreFrom(state.Backpack, entry);

        protected override GridInventory ExtraTarget(ItemDefinition item, out string label)
        {
            if (Other != state.Storage)
            {
                label = "To storage";
                return state.Storage;
            }

            label = "To case";
            return state.CaseFor(item)?.Grid;
        }

        // ----- Blueprints -----

        protected override bool HasDot(ItemDefinition item) => item.Category == ItemCategory.Blueprint && Blueprints.Check(state, item) == LearnResult.Ok;

        protected override void AddItemButtons(VisualElement buttons, GridInventory grid, GridInventory.Entry entry)
        {
            LearnResult check = Blueprints.Check(state, entry.Item);
            if (check == LearnResult.NotABlueprint)
                return;
            if (check == LearnResult.AlreadyKnown)
            {
                buttons.Add(UiKit.Text("Already learned. The Scrap Dealer buys it", "gv-detail-sub"));
                return;
            }

            Button learn = UiKit.Btn("Learn", () => Learn(grid, entry), "btn-small", "btn-primary");
            learn.name = "learn-" + entry.Item.Id;
            learn.SetEnabled(check == LearnResult.Ok);
            buttons.Add(learn);
            if (check == LearnResult.ForgeLevel)
                buttons.Add(UiKit.Text($"Needs {Blueprints.Requirement(Blueprints.Of(entry.Item))}", "gv-detail-sub", "broken"));
        }

        void Learn(GridInventory grid, GridInventory.Entry entry)
        {
            var blueprint = Blueprints.Of(entry.Item);
            if (Blueprints.Learn(state, grid, entry) != LearnResult.Ok)
                return;
            Audio.Sfx.PlayFlat("crate_reveal", 0.9f, 1.1f);
            string name = blueprint.Item.Name.Replace("Blueprint: ", "");
            Ctx.Toast($"Learned: {name}. Make it at the {Blueprints.ForgeName(blueprint.Workshop)}");
            Moved?.Invoke();
            Ctx.Host.Rebuild();
        }

        // Several stacks of one item become one row.
        public static List<ItemStack> Group(List<ItemStack> stacks)
        {
            var rows = new List<ItemStack>();
            var indexOf = new Dictionary<ItemDefinition, int>();
            foreach (ItemStack stack in stacks)
            {
                if (indexOf.TryGetValue(stack.Item, out int index))
                {
                    ItemStack e = rows[index];
                    e.Count += stack.Count;
                    rows[index] = e;
                }
                else
                {
                    indexOf[stack.Item] = rows.Count;
                    rows.Add(new ItemStack(stack.Item, stack.Count));
                }
            }

            return rows;
        }

        // The painted outline (Resources/Icons) of an empty slot: every one of them blue and dashed, never the icon of an item.
        public static string SlotIconName(EquipSlot slot)
        {
            switch (slot)
            {
                case EquipSlot.Weapon: return "slot_weapon";
                case EquipSlot.Optic: return "slot_optic";
                case EquipSlot.Muzzle: return "slot_muzzle";
                case EquipSlot.Head: return "slot_head";
                case EquipSlot.Body: return "slot_body";
                case EquipSlot.Backpack: return "slot_backpack";
                default: return "slot_feet";
            }
        }
    }
}
