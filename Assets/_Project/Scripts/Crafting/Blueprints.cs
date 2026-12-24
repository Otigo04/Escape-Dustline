using System;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;
using Blueprint = Dustline.Economy.BlueprintPlan.Blueprint;

namespace Dustline.Crafting
{
    public enum LearnResult
    {
        Ok,
        NotABlueprint,
        AlreadyKnown,
        ForgeLevel
    }

    // Learning blueprints (BlueprintPlan): the item is used up, the recipe is open for good. Until the forge has the level a
    // blueprint asks for, it waits in the storage.
    public static class Blueprints
    {
        public static Blueprint Of(ItemDefinition item) => item != null ? Array.Find(BlueprintPlan.All, b => b.Item.Id == item.Id) : null;

        // The blueprint that opens the recipe of this item, null if everybody can make it.
        public static Blueprint For(ItemDefinition output) => output != null ? Array.Find(BlueprintPlan.All, b => b.Output == output.Id) : null;

        public static string ForgeName(Workshop workshop) => workshop == Workshop.WeaponForge ? "Weapon Forge" : "Armor Forge";

        // "Weapon Forge level 2"
        public static string Requirement(Blueprint blueprint) => $"{ForgeName(blueprint.Workshop)} level {blueprint.Level}";

        // False only for a recipe whose blueprint was not learned yet.
        public static bool Knows(GameState state, ItemDefinition output)
        {
            Blueprint blueprint = For(output);
            return blueprint == null || state.KnowsBlueprint(blueprint.Item.Id);
        }

        public static LearnResult Check(GameState state, ItemDefinition item)
        {
            Blueprint blueprint = Of(item);
            if (blueprint == null)
                return LearnResult.NotABlueprint;
            if (state.KnowsBlueprint(blueprint.Item.Id))
                return LearnResult.AlreadyKnown;
            return state.Buildings.Level(CraftingService.BuildingId(blueprint.Workshop)) < blueprint.Level ? LearnResult.ForgeLevel : LearnResult.Ok;
        }

        // Uses up one blueprint of this stack and opens its recipe.
        public static LearnResult Learn(GameState state, GridInventory grid, GridInventory.Entry entry)
        {
            if (grid == null || entry == null || !grid.Contains(entry))
                return LearnResult.NotABlueprint;
            ItemDefinition item = entry.Item;
            LearnResult check = Check(state, item);
            if (check != LearnResult.Ok)
                return check;

            // first the knowledge: whatever is saved in between, the blueprint is never gone without it
            state.AddBlueprint(item.Id);
            grid.TakeFrom(entry, 1);
            return LearnResult.Ok;
        }

        // Still worth keeping: "Sell everything" leaves it alone.
        public static bool WorthKeeping(GameState state, ItemDefinition item)
        {
            Blueprint blueprint = Of(item);
            return blueprint != null && !state.KnowsBlueprint(blueprint.Item.Id);
        }

        // One in the storage or its cases that can be learned right now, null if there is none. With a building only the ones
        // that ask for that forge.
        public static ItemDefinition Learnable(GameState state, string building = null)
        {
            foreach (ItemStack stack in state.Owned.Snapshot())
                if (stack.Item.Category == ItemCategory.Blueprint && Check(state, stack.Item) == LearnResult.Ok
                    && (building == null || CraftingService.BuildingId(Of(stack.Item).Workshop) == building))
                    return stack.Item;
            return null;
        }

        // Does one of them lie at home or in the backpack?
        public static bool Holds(GameState state, Blueprint blueprint)
        {
            foreach (ItemStack stack in state.Owned.Snapshot())
                if (stack.Item.Id == blueprint.Item.Id)
                    return true;
            foreach (GridInventory.Entry entry in state.Backpack.Entries)
                if (entry.Item.Id == blueprint.Item.Id)
                    return true;
            foreach (GridInventory.Entry entry in state.SafeBox.Entries)
                if (entry.Item.Id == blueprint.Item.Id)
                    return true;
            return false;
        }
    }
}
