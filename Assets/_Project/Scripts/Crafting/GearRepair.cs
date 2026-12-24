using System.Collections.Generic;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;

namespace Dustline.Crafting
{
    public enum RepairResult
    {
        Ok,
        NothingToRepair,
        NotEnoughCoins
    }

    // Repairs worn gear in the forges (GearWear): the weapon forge repairs weapons and suppressors, the armor forge armor. Coins only, no
    // waiting. Covers the worn gear and the pieces lying in the backpack and the storage.
    public static class GearRepair
    {
        // One damaged piece: worn in a slot (Entry null) or lying in a grid.
        public sealed class Piece
        {
            public ItemDefinition Item;
            public float Wear;
            public EquipSlot WornIn = EquipSlot.None;
            public GridInventory Grid;
            public GridInventory.Entry Entry;

            public bool IsWorn => Entry == null;
            // what this camp pays (GameState.RepairCost)
            public int Cost;
        }

        public static bool Repairs(Workshop workshop, ItemDefinition item)
        {
            if (!GearWear.Wears(item))
                return false;
            bool gun = item.EquipSlot == EquipSlot.Weapon || item.EquipSlot == EquipSlot.Muzzle;
            return workshop == Workshop.WeaponForge ? gun : !gun;
        }

        // Everything this forge can repair: worn pieces first, then the backpack, then the storage.
        public static List<Piece> Damaged(GameState state, Workshop workshop)
        {
            var list = new List<Piece>();
            foreach (var pair in state.Equipment.All)
            {
                float wear = state.Equipment.WearOf(pair.Key);
                if (wear > 0f && Repairs(workshop, pair.Value))
                    list.Add(new Piece { Item = pair.Value, Wear = wear, WornIn = pair.Key, Cost = state.RepairCost(pair.Value, wear) });
            }

            AddFrom(state, state.Backpack, workshop, list);
            AddFrom(state, state.Storage, workshop, list);
            return list;
        }

        static void AddFrom(GameState state, GridInventory grid, Workshop workshop, List<Piece> list)
        {
            foreach (GridInventory.Entry e in grid.Entries)
                if (!e.Hidden && e.Wear > 0f && Repairs(workshop, e.Item))
                    list.Add(new Piece { Item = e.Item, Wear = e.Wear, Grid = grid, Entry = e, Cost = state.RepairCost(e.Item, e.Wear) });
        }

        public static RepairResult Repair(GameState state, Piece piece)
        {
            if (piece == null || piece.Item == null)
                return RepairResult.NothingToRepair;

            float wear = piece.IsWorn ? state.Equipment.WearOf(piece.WornIn) : piece.Entry.Wear;
            bool there = piece.IsWorn ? state.Equipment.Get(piece.WornIn) == piece.Item : piece.Grid != null && piece.Grid.Contains(piece.Entry);
            if (!there || wear <= 0f)
                return RepairResult.NothingToRepair;

            int cost = state.RepairCost(piece.Item, wear);
            if (!state.Wallet.TrySpend(Currency.Coins, cost))
                return RepairResult.NotEnoughCoins;

            if (piece.IsWorn)
                state.Equipment.SetWear(piece.WornIn, 0f);
            else
                piece.Entry.Wear = 0f;

            state.NotifyStatsChanged();
            return RepairResult.Ok;
        }

        public static string Describe(RepairResult result)
        {
            switch (result)
            {
                case RepairResult.NotEnoughCoins: return "Not enough coins";
                case RepairResult.NothingToRepair: return "Nothing to repair";
                default: return string.Empty;
            }
        }
    }
}
