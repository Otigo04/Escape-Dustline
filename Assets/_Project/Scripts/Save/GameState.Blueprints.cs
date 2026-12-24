using System.Collections.Generic;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;

namespace Dustline.Save
{
    // Learned blueprints (Crafting.Blueprints has the rules).
    public partial class GameState
    {
        public const int BlueprintsVersion = 1;
        readonly HashSet<string> blueprints = new HashSet<string>();

        public IReadOnlyCollection<string> KnownBlueprints => blueprints;

        public bool KnowsBlueprint(string id) => blueprints.Contains(id);

        public void AddBlueprint(string id)
        {
            if (!string.IsNullOrEmpty(id) && blueprints.Add(id))
                RaiseChanged();
        }

        // Runs last, when everything the player owns is there. A file from before there were blueprints knows what it could
        // already make: the forge had the level, or the thing was found, bought or made before.
        void RestoreBlueprints(SaveData data)
        {
            if (data.blueprints != null)
                foreach (string id in data.blueprints)
                    if (!string.IsNullOrEmpty(id))
                        blueprints.Add(id);
            if (data.blueprintsVersion >= BlueprintsVersion)
                return;

            foreach (BlueprintPlan.Blueprint plan in BlueprintPlan.All)
                if (plan.LevelBefore > 0 && (Buildings.Level(CraftingService.BuildingId(plan.Workshop)) >= plan.LevelBefore || HasAnywhere(plan.Output)))
                    blueprints.Add(plan.Item.Id);
        }

        bool HasAnywhere(string itemId)
        {
            foreach (ItemStack stack in Owned.Snapshot())
                if (stack.Item.Id == itemId)
                    return true;
            foreach (GridInventory grid in new[] { Backpack, SafeBox })
                foreach (GridInventory.Entry entry in grid.Entries)
                    if (entry.Item.Id == itemId)
                        return true;
            foreach (KeyValuePair<EquipSlot, ItemDefinition> worn in Equipment.All)
                if (worn.Value.Id == itemId)
                    return true;
            foreach (CraftJob job in craftJobs)
                if (job.Item.Id == itemId)
                    return true;
            return false;
        }
    }
}
