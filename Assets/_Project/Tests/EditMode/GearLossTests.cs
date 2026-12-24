using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    // A death can cost worn gear (GearLoss, GameState.LoseGear).
    public class GearLossTests
    {
        readonly List<Object> created = new List<Object>();
        ItemCatalog items;
        ItemDefinition pistol, rifle, rounds;
        string directory;

        [SetUp]
        public void SetUp()
        {
            var gun = ScriptableObject.CreateInstance<WeaponDefinition>();
            created.Add(gun);
            pistol = Piece("Scrap Pistol", EquipSlot.Weapon, GameState.StartWeaponId, gun);
            rifle = Piece("Rifle", EquipSlot.Weapon, "rifle", gun);
            rounds = ItemDefinition.CreateRuntime("Rounds", ItemCategory.Ammo, Rarity.Common, 60, "ammo_pistol", ammoType: AmmoType.Pistol);
            created.Add(rounds);
            items = ItemCatalog.CreateRuntime(pistol, rifle, rounds, Piece("Scope", EquipSlot.Optic), Piece("Can", EquipSlot.Muzzle),
                Piece("Helmet", EquipSlot.Head), Piece("Vest", EquipSlot.Body), Piece("Boots", EquipSlot.Feet), Piece("Pack", EquipSlot.Backpack));
            created.Add(items);
            directory = Path.Combine(Path.GetTempPath(), "dustline-gear-loss-" + Guid.NewGuid());
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Reset();
            foreach (Object o in created)
                if (o != null)
                    Object.DestroyImmediate(o);
            created.Clear();
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        ItemDefinition Piece(string name, EquipSlot slot, string id = null, WeaponDefinition gun = null)
        {
            ItemDefinition item = ItemDefinition.CreateRuntime(name, ItemCategory.Equipment, Rarity.Common, 1, id ?? name, 10, 30, slot, gun,
                carrySize: slot == EquipSlot.Backpack ? new Vector2Int(8, 5) : default);
            created.Add(item);
            return item;
        }

        // Everything on, past the tutorial, at this level.
        GameState Dressed(int level = 10)
        {
            var state = new GameState(0, 0);
            state.FinishTutorial();
            while (state.Profile.Level < level)
                state.Profile.AddXp(state.Profile.XpToNext);
            foreach (ItemDefinition item in items.Items)
                if (item.IsEquipment && item != pistol)
                    state.Equipment.Set(item.EquipSlot, item);
            return state;
        }

        // A seed with which these slots are lost or kept in the next death.
        internal static int Seed(GameState state, EquipSlot lose = EquipSlot.None, EquipSlot keep = EquipSlot.None)
        {
            for (int seed = 1; seed < 100000; seed++)
            {
                List<EquipSlot> lost = GearLoss.Roll(state.Equipment, state.Profile.Level, new System.Random(seed));
                if ((lose == EquipSlot.None || lost.Contains(lose)) && (keep == EquipSlot.None || !lost.Contains(keep)))
                    return seed;
            }
            throw new InvalidOperationException("no such seed");
        }

        // ----- the roll -----

        [Test]
        public void OnePiece_IsLostAboutAsOftenAsItSays()
        {
            var worn = new Equipment();
            worn.Set(EquipSlot.Weapon, rifle);
            var random = new System.Random(5);
            int lost = 0;
            for (int i = 0; i < 20000; i++)
                lost += GearLoss.Roll(worn, 10, random).Count;
            Assert.AreEqual(GearLoss.Chance, lost / 20000f, 0.015f);
        }

        [TestCase(1, GearLoss.MaxPiecesBeginner)]
        [TestCase(GearLoss.BeginnerBelowLevel - 1, GearLoss.MaxPiecesBeginner)]
        [TestCase(GearLoss.BeginnerBelowLevel, GearLoss.MaxPieces)]
        [TestCase(40, GearLoss.MaxPieces)]
        public void NeverMoreThanTheCap_SometimesNothing_AndEverySlotAlike(int level, int cap)
        {
            Equipment worn = Dressed().Equipment;
            var random = new System.Random(9);
            var hits = new Dictionary<EquipSlot, int>();
            int most = 0, nothing = 0;
            for (int i = 0; i < 20000; i++)
            {
                List<EquipSlot> lost = GearLoss.Roll(worn, level, random);
                most = Mathf.Max(most, lost.Count);
                nothing += lost.Count == 0 ? 1 : 0;
                foreach (EquipSlot slot in lost)
                    hits[slot] = hits.TryGetValue(slot, out int n) ? n + 1 : 1;
            }

            Assert.AreEqual(cap, most);
            Assert.Greater(nothing, 0);
            Assert.AreEqual(GearLoss.Slots.Length, hits.Count);
            int least = int.MaxValue, highest = 0;
            foreach (int n in hits.Values)
            {
                least = Mathf.Min(least, n);
                highest = Mathf.Max(highest, n);
            }
            Assert.Less(highest, least * 1.15f, "the cap does not favour a slot");
        }

        [Test]
        public void SameSeed_SameResult()
        {
            Equipment worn = Dressed().Equipment;
            for (int seed = 1; seed < 50; seed++)
                CollectionAssert.AreEqual(GearLoss.Roll(worn, 10, new System.Random(seed)), GearLoss.Roll(worn, 10, new System.Random(seed)));
        }

        // ----- what it does to the player's things -----

        [Test]
        public void LostPiecesAreGone_TheOthersStay_AndTheReportSaysSo()
        {
            GameState state = Dressed();
            state.RaidSeed = Seed(state, lose: EquipSlot.Head);
            GearLossReport report = state.LoseGear(items);

            Assert.IsNull(state.Equipment.Get(EquipSlot.Head));
            Assert.AreEqual(GearLoss.Slots.Length, report.Lost.Count + report.Kept.Count);
            StringAssert.Contains("Helmet", report.LostNames());
            foreach (ItemStack stack in report.Lost)
                Assert.AreEqual(0, state.CountOwned(stack.Item) + state.Backpack.CountOf(stack.Item), stack.Item.DisplayName);
        }

        [Test]
        public void ALostWeapon_LeavesItsAttachmentsInTheStorage()
        {
            GameState state = Dressed();
            state.StoreItem(rifle, 1);
            state.RaidSeed = Seed(state, lose: EquipSlot.Weapon, keep: EquipSlot.Muzzle);
            ItemDefinition can = state.Equipment.Get(EquipSlot.Muzzle);
            state.Equipment.SetWear(EquipSlot.Muzzle, 0.4f);
            GearLossReport report = state.LoseGear(items);

            Assert.IsNull(state.Equipment.WeaponItem);
            Assert.IsNull(state.Equipment.Get(EquipSlot.Muzzle));
            Assert.AreEqual(1, state.CountOwned(can));
            Assert.AreEqual(0.4f, state.Storage.Find(i => i == can).Wear, 1e-4f);
            Assert.IsNull(report.Lent, "there is a rifle in the storage");
        }

        [Test]
        public void ALostBackpack_LeavesThePockets()
        {
            GameState state = Dressed();
            Assert.AreEqual(8, state.Backpack.Width);
            state.RaidSeed = Seed(state, lose: EquipSlot.Backpack);
            state.LoseGear(items);
            Assert.AreEqual(Loadout.Pockets, new Vector2Int(state.Backpack.Width, state.Backpack.Height));

            GameState copy = GameState.FromSaveData(state.ToSaveData(), items);
            Assert.IsNull(copy.Equipment.Get(EquipSlot.Backpack));
            Assert.AreEqual(Loadout.Pockets, new Vector2Int(copy.Backpack.Width, copy.Backpack.Height));
        }

        // ----- never without a weapon -----

        [Test]
        public void WithoutAnyWeapon_TheCampLendsAPistolWithRounds_ThatSellsForNothing()
        {
            GameState state = Dressed();
            state.RaidSeed = Seed(state, lose: EquipSlot.Weapon);
            GearLossReport report = state.LoseGear(items);

            Assert.AreSame(pistol, report.Lent);
            Assert.AreSame(pistol, state.Equipment.WeaponItem);
            Assert.Greater(state.Backpack.CountOf(rounds), 0);

            // the lent one is worth nothing, one the player found is paid
            state.Equipment.Unequip(EquipSlot.Weapon, state.Storage);
            Assert.AreEqual(0, state.SalePrice(pistol, 1));
            state.StoreItem(pistol, 1);
            Assert.AreEqual(10, state.SalePrice(pistol, 2));
            Assert.AreEqual(10, state.SellFromStorage(pistol, 1));
            Assert.AreEqual(0, state.SellFromStorage(pistol, 1), "also after the other one was sold");
            Assert.AreEqual(0, state.LentPistols);
        }

        [Test]
        public void ABrokenWeapon_IsNoWeapon_AndIsNotThrownAway()
        {
            GameState state = Dressed();
            state.Equipment.SetWear(EquipSlot.Weapon, 1f);
            state.RaidSeed = Seed(state, keep: EquipSlot.Weapon);
            state.LoseGear(items);

            Assert.AreSame(pistol, state.Equipment.WeaponItem);
            Assert.AreEqual(1, state.CountOwned(rifle), "waits for its repair");
        }

        [Test]
        public void TheLastStartPistol_DoesNotRoll()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var state = new GameState(0, 0) { RaidSeed = seed };
                state.Equipment.Set(EquipSlot.Weapon, pistol);
                GearLossReport report = state.LoseGear(items);
                Assert.AreEqual(0, report.Lost.Count);
                Assert.IsNull(report.Lent);
            }
        }

        [Test]
        public void LoadingAgain_GivesNoSecondPistol()
        {
            var state = new GameState(0, 0);
            GameState next = GameState.FromSaveData(state.ToSaveData(), items);
            Assert.AreSame(pistol, next.Equipment.WeaponItem, "an old file without a weapon is healed");
            next.Equipment.Unequip(EquipSlot.Weapon, next.Storage);
            next = GameState.FromSaveData(next.ToSaveData(), items);
            Assert.IsNull(next.Equipment.WeaponItem);
            Assert.AreEqual(1, next.CountOwned(pistol));
            Assert.AreEqual(1, next.LentPistols);
        }

        // ----- tutorial, app closed in a raid, saving -----

        RaidManager Raid(GameState state)
        {
            GameSession.Use(state, new SaveService(directory));
            var player = new GameObject("Player");
            created.Add(player);
            var health = player.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            var managerObject = new GameObject("Raid Manager");
            created.Add(managerObject);
            var manager = managerObject.AddComponent<RaidManager>();
            manager.Configure(health, player.AddComponent<PlayerInventory>());
            return manager;
        }

        [Test]
        public void TheTutorial_CostsNothing([Values] bool done)
        {
            var state = new GameState(0, 0);
            state.Equipment.Set(EquipSlot.Head, items.TryGet("Helmet", out ItemDefinition helmet) ? helmet : null);
            state.RaidSeed = Seed(state, lose: EquipSlot.Head);
            if (done)
                state.FinishTutorial();
            RaidManager manager = Raid(state);
            manager.TutorialRun = done;
            manager.EndRaid(RaidState.Died);

            Assert.AreSame(helmet, state.Equipment.Get(EquipSlot.Head));
            Assert.IsNull(manager.Result.Gear);
        }

        [Test]
        public void DyingAndClosingTheApp_CostTheSame_AndNothingRollsAgain()
        {
            GameState state = Dressed();
            RaidManager manager = Raid(state);
            manager.BeginRaidSave();
            SaveData onDisk = new SaveService(directory).Load(out _);

            GameState closed = GameState.FromSaveData(onDisk, items), again = GameState.FromSaveData(onDisk, items);
            Assert.IsTrue(closed.ResolveAbandonedRaid(items));
            Assert.IsTrue(again.ResolveAbandonedRaid(items));
            manager.EndRaid(RaidState.Died);

            foreach (EquipSlot slot in GearLoss.Slots)
            {
                if (slot == EquipSlot.Weapon)
                    continue;   // the raid takes the lent pistol from the real catalog
                Assert.AreSame(state.Equipment.Get(slot), closed.Equipment.Get(slot), slot.ToString());
                Assert.AreSame(closed.Equipment.Get(slot), again.Equipment.Get(slot), slot.ToString());
            }
            Assert.AreEqual(manager.Result.Gear.LostNames(), closed.AbandonedLoss.LostNames());

            // paid once
            int left = 0;
            foreach (var _ in closed.Equipment.All)
                left++;
            GameState later = GameState.FromSaveData(closed.ToSaveData(), items);
            Assert.IsFalse(later.ResolveAbandonedRaid(items));
            int now = 0;
            foreach (var _ in later.Equipment.All)
                now++;
            Assert.AreEqual(left, now);
        }

        [Test]
        public void AFileFromBefore_InTheMiddleOfARaid_AlwaysGivesTheSame()
        {
            GameState state = Dressed();
            state.MarkRaidStarted();
            SaveData old = state.ToSaveData();
            old.raidSeed = 0;
            GameState a = GameState.FromSaveData(old, items), b = GameState.FromSaveData(old, items);
            a.ResolveAbandonedRaid(items);
            b.ResolveAbandonedRaid(items);
            Assert.AreEqual(a.AbandonedLoss.LostNames(), b.AbandonedLoss.LostNames());
        }

        [Test]
        public void TheSeed_StaysForTheRaid_AndEndsWithIt()
        {
            var state = new GameState(0, 0);
            state.MarkRaidStarted();
            int seed = state.RaidSeed;
            Assert.AreNotEqual(0, seed);
            state.MarkRaidStarted();
            Assert.AreEqual(seed, state.RaidSeed);
            Assert.AreEqual(seed, GameState.FromSaveData(state.ToSaveData(), items).RaidSeed);
            state.MarkRaidEnded();
            Assert.AreEqual(0, state.RaidSeed);
        }

        // ----- what the player sees -----

        [Test]
        public void TheResult_ShowsWhatWasLost_AndWhatCameBack()
        {
            var report = new GearLossReport { Lent = pistol };
            report.Lost.Add(new ItemStack(rifle, 1));
            items.TryGet("Vest", out ItemDefinition vest);
            report.Kept.Add(new ItemStack(vest, 1));
            var result = new RaidResult(RaidState.Died, new List<ItemStack>(), 0) { Gear = report };
            var show = new RaidResultShow(result, "T", "S", () => { });

            Assert.AreEqual("Rifle", show.Q<Label>(className: "result-gear-name").text);
            Assert.AreEqual("LOST", show.Q<Label>(className: "result-gear-tag").text);
            Assert.AreEqual(1, show.Query(className: "result-gear-kept").ToList().Count);
            Assert.IsTrue(show.Query<Label>(className: "result-gear-caption").ToList().Exists(l => l.text.Contains("Scrap Pistol")));
        }

        [Test]
        public void TheHint_FollowsTheCap()
        {
            StringAssert.Contains(GearLoss.MaxPiecesBeginner.ToString(), GearLoss.Hint(1));
            StringAssert.Contains(GearLoss.MaxPieces.ToString(), GearLoss.Hint(GearLoss.BeginnerBelowLevel));
        }
    }
}
