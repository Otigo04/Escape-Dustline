using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;

namespace Dustline.Tests
{
    // The control panel for loot (Resources/LootControl.asset). Its values belong to Orhan: only the machinery is checked here.
    public class LootControlTests
    {
        static System.Collections.Generic.IEnumerable<ContainerDefinition> Containers() =>
            AssetDatabase.FindAssets("t:ContainerDefinition", new[] { "Assets/_Project/ScriptableObjects/Containers" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ContainerDefinition>);

        static ContainerDefinition Box(string name) => Containers().Single(c => c.name == "Container_" + name);

        [Test]
        public void TheFile_KnowsEveryContainer_AndEveryOneHasATab()
        {
            Assert.IsNotNull(LootControl.Current);
            foreach (ContainerDefinition box in Containers())
            {
                Assert.IsNotNull(LootControl.Current.Of(box), $"{box.name}: open Dustline > Loot Control once");
                Assert.IsTrue(System.Enum.GetValues(typeof(LootGroup)).Cast<LootGroup>().Any(g => LootControl.Belongs(box, g)), box.name);
            }
        }

        [Test]
        public void StartValues_ChangeNothing()
        {
            var odds = new LootOdds(new LootTuning(), new LootTuning());
            foreach (LootGroup group in new[] { LootGroup.Crates, LootGroup.Event, LootGroup.Bosses })
            {
                ContainerDefinition box = Box(group == LootGroup.Bosses ? "CorpseCaptain" : "WeaponCase");
                LootPreview with = LootPreview.Of(box, group, LootLevels.Get(3), odds, 200), without = LootPreview.Of(box, group, LootLevels.Get(3), null, 200);
                Assert.AreEqual(without.Worth, with.Worth, group.ToString());
                Assert.AreEqual(without.Things, with.Things, group.ToString());
            }
        }

        [Test]
        public void EveryKnob_DoesWhatItSays()
        {
            ContainerDefinition box = Box("WeaponCase");
            LootPreview Roll(LootTuning tuning, int level = 5) => LootPreview.Of(box, LootGroup.Crates, LootLevels.Get(level), new LootOdds(tuning, null), 600);
            LootPreview plain = Roll(new LootTuning());
            Assert.Greater(Roll(new LootTuning { more = 1f }).Things, plain.Things + 0.3f);
            Assert.Greater(Roll(new LootTuning { fill = 1.5f }).Things, plain.Things);
            Assert.Greater(Roll(new LootTuning { luck = 2f }).Rarities[(int)Rarity.Epic] + Roll(new LootTuning { luck = 2f }).Rarities[(int)Rarity.Rare],
                plain.Rarities[(int)Rarity.Epic] + plain.Rarities[(int)Rarity.Rare]);
            Assert.AreEqual(0f, Roll(new LootTuning { rare = 0f }).Rarities[(int)Rarity.Rare]);
        }

        [Test]
        public void NoKnob_BringsWhatTheMapDoesNotHave()
        {
            var wild = new LootOdds(new LootTuning { more = 2f, fill = 3f, luck = 3f, epic = 5f, legendary = 5f }, null);
            LootPreview first = LootPreview.Of(Box("WeaponCase"), LootGroup.Event, LootLevels.Get(1), wild, 400);
            Assert.AreEqual(0f, first.Rarities[(int)Rarity.Epic]);
            Assert.AreEqual(0f, first.Rarities[(int)Rarity.Legendary]);
        }

        // Epics alone would all turn into scrap on the first maps.
        [Test]
        public void EventCrates_HoldSomethingRareNowAndThen_OnEveryMap()
        {
            foreach (LootLevel level in LootLevels.All)
            {
                ContainerDefinition box = Box("SupplyCrate");
                LootPreview crate = LootPreview.Of(box, LootGroup.Event, level, LootControl.OddsFor(box, LootSource.Crate, true), 600);
                float good = crate.Rarities[(int)Rarity.Rare] + crate.Rarities[(int)Rarity.Epic] + crate.Rarities[(int)Rarity.Legendary];
                Assert.Greater(good, 0.08f, "level " + level.Number);
            }
        }

        [Test]
        public void EverythingSearched_HasItsGroup()
        {
            Assert.AreEqual(LootGroup.Event, LootControl.GroupOf(LootSource.Crate, true));
            Assert.AreEqual(LootGroup.Crates, LootControl.GroupOf(LootSource.Crate, false));
            Assert.AreEqual(LootGroup.Bosses, LootControl.GroupOf(LootSource.Boss, false));
            Assert.AreEqual(LootGroup.Locked, LootControl.GroupOf(LootSource.Locked, true));
        }

        [Test]
        public void ACalledCrate_IsOnTheMapOnlyWhenThereIsOne() => Assert.IsFalse(SupplyPlane.CalledAt(0, out _));
    }
}
