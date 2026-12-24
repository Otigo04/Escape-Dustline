using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Loot;
using Dustline.Profile;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Worn armor has to be seen on the character: every item needs a look, and the model needs the parts for it.
    public class GearLooksTests
    {
        static ItemCatalog Catalog => Resources.Load<ItemCatalog>("ItemCatalog");

        static GameObject Model => Resources.Load<Dustline.Hub.HubConfig>("HubConfig").CharacterModel;

        static List<string> PartsOf(string look)
        {
            var found = new List<string>();
            foreach (Transform t in Model.GetComponentsInChildren<Transform>(true))
                if (GearLooks.BelongsTo(t.name, look))
                    found.Add(t.name);
            return found;
        }

        [Test]
        public void EveryArmorItemAndBackpack_HasALookInTheModel()
        {
            int count = 0;
            foreach (ItemDefinition item in Catalog.Items)
            {
                // a scope or suppressor sits on the weapon, not on the body
                if (item == null || !item.IsEquipment || item.EquipSlot == EquipSlot.Weapon || WeaponFit.IsAttachment(item.EquipSlot))
                    continue;

                string look = GearLooks.For(item);
                Assert.IsFalse(string.IsNullOrEmpty(look), item.Id + " shows nothing");
                Assert.IsNotEmpty(PartsOf(look), $"{item.Id}: the model has no '{look}'");
                count++;
            }

            Assert.GreaterOrEqual(count, 12);
        }

        [Test]
        public void UnknownArmor_GetsTheLookOfItsClass()
        {
            string Look(EquipSlot slot, float armor) => GearLooks.For(ItemDefinition.CreateRuntime("New", ItemCategory.Material, Rarity.Rare, 1,
                id: "new_armor", equipSlot: slot, damageReduction: armor));

            Assert.AreEqual("Gear_Vest_Scrap", Look(EquipSlot.Body, 0.1f));
            Assert.AreEqual("Gear_Vest_Police", Look(EquipSlot.Body, 0.18f));
            Assert.AreEqual("Gear_Vest_Heavy", Look(EquipSlot.Body, 0.5f));
            Assert.AreEqual("Gear_Helm_Riot", Look(EquipSlot.Head, 0.3f));
            Assert.AreEqual("Gear_Boots_Heavy", Look(EquipSlot.Feet, 0.2f));
            Assert.IsNull(GearLooks.For(null));
        }

        [Test]
        public void BelongsTo_TakesPiecesOnOtherBones_ButNotOtherLooks()
        {
            Assert.IsTrue(GearLooks.BelongsTo("Gear_Vest_Heavy", "Gear_Vest_Heavy"));
            Assert.IsTrue(GearLooks.BelongsTo("Gear_Vest_Heavy__ShoulderL", "Gear_Vest_Heavy"));
            Assert.IsFalse(GearLooks.BelongsTo("Gear_Vest_HeavyB", "Gear_Vest_Heavy"));
            Assert.IsFalse(GearLooks.BelongsTo("Gear_Vest_Plate", null));
        }

        [Test]
        public void Character_ShowsWhatIsWorn_AndTakesItOffAgain()
        {
            var owner = new GameObject("Owner");
            try
            {
                CharacterVisual visual = CharacterVisual.Create(Model, owner.transform);
                bool Shown(string part)
                {
                    foreach (Transform t in owner.GetComponentsInChildren<Transform>(false))
                        if (t.name == part)
                            return true;
                    return false;
                }

                ItemDefinition Item(string id)
                {
                    Assert.IsTrue(Catalog.TryGet(id, out ItemDefinition item), id);
                    return item;
                }

                var worn = new Equipment();
                visual.SetGear(worn);
                visual.Apply(new Appearance(), null);
                Assert.IsTrue(Shown("BootL"));
                Assert.IsFalse(Shown("Gear_Vest_Heavy"));

                worn.Set(EquipSlot.Body, Item("warlord_plate"));
                worn.Set(EquipSlot.Head, Item("riot_helmet"));
                worn.Set(EquipSlot.Feet, Item("heavy_boots"));
                visual.SetGear(worn);
                visual.Apply(new Appearance(), null);
                foreach (string part in new[] { "Gear_Vest_Heavy", "Gear_Vest_Heavy__ShoulderL", "Gear_Vest_Heavy__ShoulderR", "Gear_Helm_Riot", "Gear_Boots_Heavy__FootL" })
                    Assert.IsTrue(Shown(part), part);
                Assert.IsFalse(Shown("BootL"), "the boot under the boot");
                Assert.IsFalse(Shown("ShoulderR"));

                // broken: one shoulder plate is gone, the shoulder below is back
                worn.SetWear(EquipSlot.Body, 1f);
                visual.SetGear(worn);
                visual.Apply(new Appearance(), null);
                Assert.IsTrue(Shown("Gear_Vest_Heavy"));
                Assert.IsFalse(Shown("Gear_Vest_Heavy__ShoulderR"));
                Assert.IsTrue(Shown("ShoulderR"));

                visual.SetGear(new Equipment());
                visual.Apply(new Appearance(), null);
                Assert.IsFalse(Shown("Gear_Vest_Heavy"));
                Assert.IsFalse(Shown("Gear_Helm_Riot"));
                Assert.IsTrue(Shown("BootL"));
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void LongGuns_NeedBothHands_PistolsDoNot()
        {
            foreach (string id in new[] { "dustline_ar", "hunting_rifle", "rattler_smg", "sawed_off", "grinder_lmg" })
                Assert.IsTrue(Catalog.TryGet(id, out ItemDefinition item) && GearLooks.TwoHanded(item), id);
            foreach (string id in new[] { "scrap_pistol", "dust_revolver", "hand_cannon", "arc_pistol" })
                Assert.IsTrue(Catalog.TryGet(id, out ItemDefinition item) && !GearLooks.TwoHanded(item), id);
        }
    }
}
