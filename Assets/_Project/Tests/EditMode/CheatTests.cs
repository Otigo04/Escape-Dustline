using System;
using System.IO;
using Dustline.Cheats;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    public class CheatTests
    {
        ItemDefinition rifle, plain, ap, pack, frag, scrap;
        WeaponDefinition rifleWeapon;
        ItemCatalog catalog;
        string directory;

        [SetUp]
        public void SetUp()
        {
            rifleWeapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            JsonUtility.FromJsonOverwrite("{\"ammoType\":2}", rifleWeapon);
            rifle = ItemDefinition.CreateRuntime("Rifle", ItemCategory.Equipment, Rarity.Rare, 1, "test_rifle", 100,
                equipSlot: EquipSlot.Weapon, weapon: rifleWeapon);
            plain = ItemDefinition.CreateRuntime("Rifle Rounds", ItemCategory.Ammo, Rarity.Common, 100, "ammo_test", 1, ammoType: AmmoType.Rifle);
            ap = ItemDefinition.CreateRuntime("Rifle AP", ItemCategory.Ammo, Rarity.Rare, 100, "ammo_test_ap", 2, ammoType: AmmoType.Rifle, ammoTier: AmmoTier.ArmorPiercing);
            pack = ItemDefinition.CreateRuntime("Big Pack", ItemCategory.Equipment, Rarity.Rare, 1, "test_pack", 50,
                equipSlot: EquipSlot.Backpack, carrySize: new Vector2Int(6, 7));
            frag = ItemDefinition.CreateRuntime("Frag", ItemCategory.Throwable, Rarity.Common, 5, "test_frag", 10);
            scrap = ItemDefinition.CreateRuntime("Scrap", ItemCategory.Material, Rarity.Common, 20, "scrap", 2);
            catalog = ItemCatalog.CreateRuntime(rifle, plain, ap, pack, frag, scrap);
            directory = Path.Combine(Path.GetTempPath(), "dustline-cheat-tests-" + Guid.NewGuid());
        }

        [TearDown]
        public void TearDown()
        {
            ArenaSession.Exit();
            GameSession.Reset();
            CheatFlags.ResetAll();
            foreach (Object o in new Object[] { catalog, rifle, plain, ap, pack, frag, scrap, rifleWeapon })
                Object.DestroyImmediate(o);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void Events_KnowEveryEventOfEveryMap_AndAreHarmlessOutsideARaid()
        {
            int industrial = Enum.GetValues(typeof(Dustline.Raid.IndustrialEvent)).Length, harvest = Enum.GetValues(typeof(Dustline.Raid.HarvestEvent)).Length;
            int quarry = Enum.GetValues(typeof(Dustline.Raid.QuarryEvent)).Length, onQuarry = 0;
            int oldTown = Enum.GetValues(typeof(Dustline.Raid.OldTownEvent)).Length, onOldTown = 0;
            int checkpoint = Enum.GetValues(typeof(Dustline.Raid.CheckpointEvent)).Length, onCheckpoint = 0;
            int harbor = Enum.GetValues(typeof(Dustline.Raid.HarborEvent)).Length, onHarbor = 0;
            int depot = Enum.GetValues(typeof(Dustline.Raid.DepotEvent)).Length, forest = Enum.GetValues(typeof(Dustline.Raid.ForestEvent)).Length;
            int valeria = Enum.GetValues(typeof(Dustline.Raid.ValeriaEvent)).Length, onValeria = 0;
            int suburbs = Enum.GetValues(typeof(Dustline.Raid.SuburbsEvent)).Length, onSuburbs = 0;
            int mine = Enum.GetValues(typeof(Dustline.Raid.MineEvent)).Length, onMine = 0;
            var names = new System.Collections.Generic.HashSet<string>();
            int onIndustrial = 0, onHarvest = 0, onDepot = 0, onForest = 0;
            foreach (CheatEvents.Entry entry in CheatEvents.All)
            {
                Assert.IsTrue(names.Add(entry.Name), entry.Name);
                Assert.IsNotEmpty(entry.Hint, entry.Name);
                Assert.IsNotEmpty(entry.Start(), entry.Name);
                Assert.IsFalse(entry.Running(), entry.Name);
                onIndustrial += entry.Map == Dustline.Raid.IndustrialDirector.MapId ? 1 : 0;
                onHarvest += entry.Map == Dustline.Raid.HarvestLayout.MapId ? 1 : 0;
                onDepot += entry.Map == Dustline.Raid.DepotPlan.MapId ? 1 : 0;
                onForest += entry.Map == Dustline.Raid.ForestPlan.MapId ? 1 : 0;
                onQuarry += entry.Map == Dustline.Raid.QuarryPlan.MapId ? 1 : 0;
                onOldTown += entry.Map == Dustline.Raid.OldTownPlan.MapId ? 1 : 0;
                onCheckpoint += entry.Map == Dustline.Raid.CheckpointPlan.MapId ? 1 : 0;
                onHarbor += entry.Map == Dustline.Raid.HarborPlan.MapId ? 1 : 0;
                onMine += entry.Map == Dustline.Raid.MinePlan.MapId ? 1 : 0;
                onValeria += entry.Map == Dustline.Raid.ValeriaEventPlan.MapId ? 1 : 0;
                onSuburbs += entry.Map == Dustline.Raid.SuburbsEventPlan.MapId ? 1 : 0;
            }
            Assert.AreEqual(industrial, onIndustrial);
            Assert.AreEqual(harvest, onHarvest);
            Assert.AreEqual(depot, onDepot);
            Assert.AreEqual(forest, onForest);
            // and the next blast
            Assert.AreEqual(quarry + 1, onQuarry);
            // and the next bell
            Assert.AreEqual(oldTown + 1, onOldTown);
            Assert.AreEqual(checkpoint, onCheckpoint);
            Assert.AreEqual(harbor, onHarbor);
            Assert.AreEqual(mine, onMine);
            Assert.AreEqual(valeria, onValeria);
            Assert.AreEqual(suburbs, onSuburbs);
        }

        [Test]
        public void Clamp_KeepsAmountBetweenOneAndMax_AndLimitsEquipment()
        {
            Assert.AreEqual(1, CheatGive.Clamp(scrap, 0));
            Assert.AreEqual(1, CheatGive.Clamp(scrap, -50));
            Assert.AreEqual(250, CheatGive.Clamp(scrap, 250));
            Assert.AreEqual(CheatGive.MaxAmount, CheatGive.Clamp(scrap, 1_000_000));
            Assert.AreEqual(20, CheatGive.Clamp(rifle, 999));
        }

        [Test]
        public void GiveInto_ReturnsWhatFit()
        {
            var grid = new GridInventory(2, 1);
            // two cells of 20 scrap each
            Assert.AreEqual(40, CheatGive.GiveInto(grid, scrap, 100));
            Assert.AreEqual(40, grid.CountOf(scrap));
            Assert.AreEqual(0, CheatGive.GiveInto(grid, scrap, 5));
            Assert.AreEqual(0, CheatGive.GiveInto(null, scrap, 5));
        }

        [Test]
        public void XpToReach_LandsExactlyOnTheLevel()
        {
            var profile = new PlayerProfile("Test", 0);
            profile.AddXp(100);
            int need = CheatGive.XpToReach(profile, 12);
            profile.AddXp(need);
            Assert.AreEqual(12, profile.Level);
            Assert.AreEqual(0, profile.Xp);
            Assert.AreEqual(0, CheatGive.XpToReach(profile, 5));
        }

        [Test]
        public void Filter_FindsByGroupAndSearch()
        {
            Assert.AreEqual("Weapons", CheatGive.GroupOf(rifle));
            Assert.AreEqual("Ammo", CheatGive.GroupOf(ap));
            Assert.AreEqual("Backpacks", CheatGive.GroupOf(pack));
            Assert.AreEqual("Grenades", CheatGive.GroupOf(frag));

            var ammo = CheatGive.Filter(catalog.Items, "Ammo", "");
            Assert.AreEqual(2, ammo.Count);
            var found = CheatGive.Filter(catalog.Items, "All", "ap");
            Assert.Contains(ap, found);
            Assert.IsFalse(found.Contains(rifle));
        }

        [Test]
        public void Preset_WearsGear_AndPacksTheRightRounds()
        {
            var state = new GameState(0, 0);
            state.Backpack.Add(scrap, 5);
            var preset = new LoadoutPreset
            {
                Name = "Test", Weapon = "test_rifle", Ammo = AmmoTier.ArmorPiercing, Rounds = 150,
                Gear = new[] { "test_pack" }, Supplies = new[] { ("test_frag", 3), ("does_not_exist", 1) }
            };

            var missing = LoadoutPresets.Apply(state, catalog, preset);

            Assert.AreSame(rifle, state.Equipment.WeaponItem);
            Assert.AreSame(pack, state.Equipment.Get(EquipSlot.Backpack));
            Assert.AreEqual(6, state.Backpack.Width);
            Assert.AreEqual(150, state.Backpack.CountOf(ap));
            Assert.AreEqual(0, state.Backpack.CountOf(plain));
            Assert.AreEqual(3, state.Backpack.CountOf(frag));
            Assert.AreEqual(0, state.Backpack.CountOf(scrap));
            CollectionAssert.AreEqual(new[] { "does_not_exist" }, missing);
        }

        [Test]
        public void PickAmmo_FallsBackToAnyRoundOfTheType()
        {
            Assert.AreSame(plain, LoadoutPresets.PickAmmo(catalog, AmmoType.Rifle, AmmoTier.Plain));
            Assert.AreSame(ap, LoadoutPresets.PickAmmo(catalog, AmmoType.Rifle, AmmoTier.ArmorPiercing));
            Assert.IsNotNull(LoadoutPresets.PickAmmo(catalog, AmmoType.Rifle, AmmoTier.HollowPoint));
            Assert.IsNull(LoadoutPresets.PickAmmo(catalog, AmmoType.Energy, AmmoTier.Plain));
        }

        [Test]
        public void EveryPreset_UsesItemsThatExist()
        {
            var real = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(real, "Resources/ItemCatalog is missing");
            foreach (LoadoutPreset preset in LoadoutPresets.All)
            {
                var state = new GameState(0, 0);
                var missing = LoadoutPresets.Apply(state, real, preset);
                CollectionAssert.IsEmpty(missing, $"{preset.Name}: {string.Join(", ", missing)}");
                Assert.IsNotNull(state.Equipment.Weapon, preset.Name);
                Assert.Greater(state.Backpack.UsedSlots, 0, preset.Name);
            }
        }

        [Test]
        public void Arena_NeverWritesTheRealSave()
        {
            var service = new SaveService(directory);
            var real = new GameState(500, 5);
            GameSession.Use(real, service);
            real.Wallet.Add(Currency.Coins, 1);

            GameState copy = ArenaSession.Enter(new ArenaConfig { Preset = "Pistol" }, catalog);
            // the pending change of the real game reached the disk before the switch
            string path = Path.Combine(directory, SaveService.FileName);
            Assert.IsTrue(File.Exists(path));
            string before = File.ReadAllText(path);

            Assert.IsTrue(ArenaSession.Active);
            Assert.AreNotSame(real, copy);
            Assert.AreSame(copy, GameSession.Current);
            Assert.IsTrue(copy.TutorialDone);

            copy.Wallet.Add(Currency.Coins, 99999);
            copy.Backpack.Add(scrap, 20);
            copy.Profile.AddXp(50000);
            GameSession.MarkDirty();
            GameSession.Flush();

            // a restart builds a fresh copy from the real game, not from the played one
            GameState again = ArenaSession.Enter(new ArenaConfig(), catalog);
            Assert.AreEqual(501, again.Wallet.Coins);

            ArenaSession.Exit();

            Assert.IsFalse(ArenaSession.Active);
            Assert.AreEqual(before, File.ReadAllText(path));
            Assert.AreEqual(501, real.Wallet.Coins);
            // only the one write from before the arena: no backup, no temp file
            CollectionAssert.AreEquivalent(new[] { path }, Directory.GetFiles(directory));
        }

        [Test]
        public void OneHitKill_OnlyForThePlayersHits()
        {
            var go = new GameObject("Enemy");
            var playerGo = new GameObject("Player");
            try
            {
                var enemy = go.AddComponent<Health>();
                enemy.Configure(Team.Enemy, 500f);
                var player = playerGo.AddComponent<Health>();
                player.Configure(Team.Player, 100f);

                CheatFlags.OneHitKill = true;
                enemy.TakeDamage(new DamageInfo(1f, Team.Player));
                player.TakeDamage(new DamageInfo(1f, Team.Enemy));

                Assert.IsTrue(enemy.IsDead);
                Assert.AreEqual(99f, player.Current, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void GodMode_MakesThePlayerUnhurtable()
        {
            var go = new GameObject("Player");
            try
            {
                var player = go.AddComponent<Health>();
                player.Configure(Team.Player, 100f);
                go.AddComponent<CheatGodMode>();

                CheatFlags.GodMode = true;
                Assert.IsFalse(player.TakeDamage(new DamageInfo(50f, Team.Enemy)));
                CheatFlags.GodMode = false;
                Assert.IsTrue(player.TakeDamage(new DamageInfo(50f, Team.Enemy)));
                Assert.AreEqual(50f, player.Current, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
