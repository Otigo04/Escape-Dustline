using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;

namespace Dustline.Raid
{
    // Everything a raid keeps for one player. Alone there is exactly one, the player of this device (RaidPlayers.Local).
    // In co-op the others have one too, but only their own device works with their gear, their shots and what hurts them.
    public sealed class RaidPlayer
    {
        readonly Func<Equipment> startGear;
        readonly Func<GridInventory> startSafe;
        Equipment gear;
        GridInventory safe;

        // startGear, startSafe: copies, asked for once, at the first look
        public RaidPlayer(Health body, PlayerInventory inventory, Func<Equipment> startGear, Func<GridInventory> startSafe)
        {
            Body = body;
            Inventory = inventory;
            this.startGear = startGear;
            this.startSafe = startSafe;
        }

        public Health Body { get; internal set; }
        public PlayerInventory Inventory { get; internal set; }
        public bool Alive => Body != null && !Body.IsDead;

        // What the player wears in this raid: a copy of the saved equipment. The save is not touched while the raid runs,
        // because a new backpack would push the packed items into storage and so duplicate them. Extraction writes it back.
        public Equipment Gear => gear ??= startGear();
        // False: nobody looked at it, so nothing can have changed.
        public bool GearUsed => gear != null;

        // The safe container in this raid: a copy of the saved one, written back when the raid ends, on death as on
        // extraction (T5). A raid left without an end leaves the saved one as it was, so nothing is doubled.
        public GridInventory Safe => safe ??= startSafe();
        public bool SafeUsed => safe != null;

        // The food and stims working in this raid. They end with it.
        public ActiveBuffs Buffs { get; } = new ActiveBuffs();

        public int Kills { get; private set; }
        public int BossKills { get; private set; }
        // by the weapon that made them
        public Dictionary<WeaponDefinition, int> WeaponKills { get; } = new Dictionary<WeaponDefinition, int>();

        public void CountKill(EnemyRank rank, WeaponDefinition used)
        {
            Kills++;
            if (rank == EnemyRank.Boss)
                BossKills++;
            if (used != null)
                WeaponKills[used] = WeaponKills.TryGetValue(used, out int n) ? n + 1 : 1;
        }
    }
}
