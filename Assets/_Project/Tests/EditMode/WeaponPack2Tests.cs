using System.Collections.Generic;
using System.Linq;
using Dustline.Audio;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Mastery;
using Dustline.Trading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // The twelve ordinary guns (Dustline > Build Weapon Pack 2) and burst fire in the player's hands.
    public class WeaponPack2Tests
    {
        const string Root = "Assets/_Project/ScriptableObjects";

        static readonly string[] Ids =
        {
            "pipe_smg", "service_pistol", "scrap_crossbow", "lever_rifle", "machine_pistol", "pump_shotgun", "burst_carbine", "drumbeat_smg",
            "breacher", "battle_rifle", "harvester_lmg", "longshot"
        };

        static ItemDefinition Item(string id)
        {
            ItemDefinition item = Resources.Load<ItemCatalog>("ItemCatalog").Items.FirstOrDefault(i => i != null && i.Id == id);
            Assert.IsNotNull(item, $"{id} (run Dustline > Build Weapon Pack 2)");
            return item;
        }

        // ----- burst fire -----

        [TestCase(120)]
        [TestCase(30)]
        public void Burst_FiresTheRestInStep_ThenStops(int fps)
        {
            var burst = new BurstFire();
            burst.Begin(3, 0.07f, 0f);
            var shots = new List<float>();
            for (int i = 1; i <= fps; i++)
                if (burst.Next(i / (float)fps))
                    shots.Add(i / (float)fps);
            Assert.AreEqual(2, shots.Count, "the first round is the trigger pull itself");
            Assert.AreEqual(0.07f, shots[0], 1f / fps + 0.001f);
            Assert.AreEqual(0.14f, shots[1], 1f / fps + 0.001f);
            Assert.IsFalse(burst.Active);
        }

        [Test]
        public void Burst_SingleShotsHaveNone_AndCancelEndsIt()
        {
            var burst = new BurstFire();
            Assert.IsFalse(burst.Next(5f));
            burst.Begin(1, 0.07f, 0f);
            Assert.IsFalse(burst.Active);
            burst.Begin(3, 0.07f, 0f);
            Assert.IsTrue(burst.Active);
            burst.Cancel();
            Assert.IsFalse(burst.Next(5f));
        }

        [Test]
        public void OnlyTheBurstCarbine_FiresBursts_AndTheyEndBeforeTheNextPull()
        {
            foreach (string id in Ids)
            {
                WeaponDefinition gun = Item(id).Weapon;
                Assert.AreEqual(id == "burst_carbine" ? 3 : 1, gun.BurstCount, id);
                Assert.Less((gun.BurstCount - 1) * gun.BurstInterval, gun.FireInterval * 0.5f, id);
            }
        }

        // ----- the assets -----

        [Test]
        public void EveryGun_HasIconModelMuzzleAndBullet()
        {
            foreach (string id in Ids)
            {
                ItemDefinition item = Item(id);
                Assert.AreEqual(EquipSlot.Weapon, item.EquipSlot, id);
                Assert.IsNotNull(item.Icon, id);
                Assert.IsNotNull(item.Weapon, id);
                Assert.IsNotNull(item.Weapon.ProjectilePrefab, id);
                Assert.AreNotEqual(AmmoType.None, item.Weapon.AmmoType, id);
                Assert.IsNotNull(item.WorldModel, id);

                Transform muzzle = item.WorldModel.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "MuzzlePoint");
                Assert.IsNotNull(muzzle, id);
                Assert.That(Vector3.Distance(muzzle.position, item.WorldModel.transform.position), Is.InRange(0.2f, 1.1f), id);
                int triangles = item.WorldModel.GetComponentsInChildren<MeshFilter>(true).Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(s => (int)f.sharedMesh.GetIndexCount(s) / 3));
                Assert.That(triangles, Is.InRange(200, 2500), id);
            }
        }

        [Test]
        public void EveryGun_HasMetalAndColor_SoSkinsShow()
        {
            foreach (string id in Ids)
            {
                var parts = Item(id).WorldModel.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                    .Select(m => WeaponSkins.PartOf(m.name)).ToList();
                CollectionAssert.Contains(parts, WeaponSkins.Part.Main, id);
                CollectionAssert.Contains(parts, WeaponSkins.Part.Accent, id);
            }
        }

        [Test]
        public void OnlyTheTwoPistols_AreHeldInOneHand()
        {
            foreach (string id in Ids)
                Assert.AreEqual(id != "service_pistol" && id != "machine_pistol", GearLooks.TwoHanded(Item(id)), id);
        }

        [TestCase("service_pistol", "pistol")]
        [TestCase("machine_pistol", "smg")]
        [TestCase("pipe_smg", "smg")]
        [TestCase("drumbeat_smg", "smg")]
        [TestCase("pump_shotgun", "shotgun")]
        [TestCase("breacher", "shotgun")]
        [TestCase("burst_carbine", "rifle")]
        [TestCase("lever_rifle", "rifle")]
        [TestCase("battle_rifle", "rifle")]
        [TestCase("harvester_lmg", "lmg")]
        [TestCase("longshot", "sniper")]
        public void EveryGun_SoundsRight(string id, string kind) => Assert.AreEqual(kind, WeaponSound.ShotKind(Item(id).Weapon));

        [Test]
        public void OnlyTheCrossbow_IsSilent()
        {
            foreach (ItemDefinition item in Resources.Load<ItemCatalog>("ItemCatalog").Items)
                if (item != null && item.Weapon != null)
                    Assert.AreEqual(item.Id == "scrap_crossbow", item.Weapon.IsSilent, item.Id);
        }

        // ----- balance -----

        // Damage per second over whole magazines, reloads included, every pellet a hit.
        static float Sustained(WeaponDefinition gun)
        {
            float pulls = Mathf.Ceil(gun.MagazineSize / (float)gun.BurstCount);
            return gun.Damage * gun.Pellets * gun.MagazineSize / (pulls * gun.FireInterval + gun.ReloadSeconds);
        }

        [Test]
        public void Damage_FitsTheRarity()
        {
            var bands = new Dictionary<Rarity, (float low, float high)>
            {
                { Rarity.Common, (10f, 30f) }, { Rarity.Uncommon, (22f, 45f) }, { Rarity.Rare, (35f, 60f) }, { Rarity.Epic, (50f, 95f) },
                { Rarity.Legendary, (45f, 110f) }
            };
            foreach (string id in Ids)
            {
                ItemDefinition item = Item(id);
                var band = bands[item.Rarity];
                Assert.That(Sustained(item.Weapon), Is.InRange(band.low, band.high), id);
            }
        }

        [Test]
        public void EveryPrice_LeavesNoProfitFromReselling()
        {
            foreach (string id in Ids)
            {
                Assert.Greater(Item(id).BuyPrice, 0, id);
                Assert.IsTrue(EconomyChecks.MarkupOk(Item(id)), id);
            }
        }

        // ----- where they come from -----

        [Test]
        public void EveryGun_HasOneRecipe_CheaperThanTheDealer()
        {
            var recipes = Resources.Load<RecipeCatalog>("RecipeCatalog").Recipes;
            foreach (string id in Ids)
            {
                CraftingRecipe recipe = recipes.Single(r => r != null && r.Output != null && r.Output.Id == id);
                Assert.IsTrue(EconomyChecks.RecipeOk(recipe), id);
                Assert.Less(EconomyChecks.GoodsValue(recipe.Ingredients, recipe.CoinCost), Item(id).BuyPrice, id);
            }
        }

        [Test]
        public void EveryGun_CanBeFoundInARaid()
        {
            var tables = AssetDatabase.FindAssets("t:LootTable", new[] { Root })
                .Select(g => AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            foreach (string id in Ids)
                Assert.IsTrue(tables.Any(t => t.Entries.Any(e => e.item != null && e.item.Id == id && e.weight > 0f)), id);
        }

        [Test]
        public void TheWeaponDealer_SellsEveryGunOnce()
        {
            var stock = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_WeaponDealer.asset");
            foreach (string id in Ids)
                Assert.AreEqual(1, stock.Items.Count(i => i != null && i.Id == id), id);
        }
    }
}
