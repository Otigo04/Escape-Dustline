using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Fire, lightning and shock, and the gear of the Industrial Zone (Dustline > Build Industrial Weapons).
    public class IndustrialWeaponTests
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        static readonly string[] NewWeapons = { "nail_gun", "dust_torch", "rivet_cannon", "storm_coil", "scrap_launcher" };

        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in made)
                Object.DestroyImmediate(go);
            made.Clear();
        }

        Health Body(float x, float z)
        {
            var go = new GameObject("Body");
            made.Add(go);
            go.transform.position = new Vector3(x, 1.1f, z);
            var health = go.AddComponent<Health>();
            health.Configure(Team.Enemy, 50f);
            return health;
        }

        static ItemCatalog Catalog => Resources.Load<ItemCatalog>("ItemCatalog");

        static ItemDefinition Item(string id)
        {
            ItemDefinition item = Catalog.Items.FirstOrDefault(i => i != null && i.Id == id);
            Assert.IsNotNull(item, $"{id} (run Dustline > Build Industrial Weapons)");
            return item;
        }

        // ----- fire -----

        [TestCase(20)]
        [TestCase(60)]
        [TestCase(7)]
        public void Burn_GivesTheSameDamageAtEveryFrameRate(int fps)
        {
            var burn = new Burn();
            Assert.IsTrue(burn.Ignite(6f, 2f));
            float total = 0f;
            for (int i = 0; i < fps * 3; i++)
                total += burn.Step(1f / fps);
            Assert.AreEqual(12f, total, 0.05f);
            Assert.IsFalse(burn.Burning);
        }

        [Test]
        public void Burn_TheStrongerFireWins_AndTheyNeverAddUp()
        {
            var burn = new Burn();
            burn.Ignite(6f, 2f);
            Assert.IsFalse(burn.Ignite(4f, 10f), "a weaker fire changes nothing");
            Assert.AreEqual(6f, burn.PerSecond);
            Assert.AreEqual(2f, burn.Left);
            Assert.IsTrue(burn.Ignite(10f, 1f));
            Assert.AreEqual(10f, burn.PerSecond);
            Assert.AreEqual(1f, burn.Left);
            burn.Ignite(10f, 3f);
            Assert.AreEqual(3f, burn.Left, "the same fire again only lasts longer");
        }

        [Test]
        public void FireproofHeadgear_KeepsTheWearerFromBurning_UntilItBreaks()
        {
            var worn = new Equipment();
            Assert.IsFalse(BurnStatus.IsFireProof(worn));

            ItemDefinition helmet = ItemDefinition.CreateRuntime("helmet", ItemCategory.Equipment, Rarity.Common, 1, "helmet", equipSlot: EquipSlot.Head);
            worn.Set(EquipSlot.Head, helmet);
            Assert.IsFalse(BurnStatus.IsFireProof(worn));

            var so = new SerializedObject(helmet);
            so.FindProperty("fireProof").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsTrue(BurnStatus.IsFireProof(worn));
            worn.SetWear(EquipSlot.Head, 1f);
            Assert.IsFalse(BurnStatus.IsFireProof(worn));
        }

        // ----- lightning -----

        [Test]
        public void Chain_TakesTheNearestOnes_NeverTheFirstAndNeverOneTwice()
        {
            Health first = Body(0f, 0f), near = Body(1f, 0f), next = Body(0f, 3f), far = Body(20f, 0f), third = Body(4f, 0f);
            var all = new List<Health> { far, first, third, next, near, near };
            var result = new List<Health>();

            Assert.AreEqual(2, ChainHit.Pick(first.transform.position, all, first, 2, 4.5f, result));
            CollectionAssert.AreEqual(new[] { near, next }, result);
            Assert.AreEqual(3, ChainHit.Pick(first.transform.position, all, first, 10, 4.5f, result));
            CollectionAssert.AllItemsAreUnique(result);
            CollectionAssert.DoesNotContain(result, far);
            Assert.AreEqual(0, ChainHit.Pick(first.transform.position, all, first, 0, 4.5f, result));
        }

        // ----- shock -----

        [Test]
        public void Stun_IsShorterForBosses()
        {
            Assert.AreEqual(2.5f, StunStatus.SecondsFor(EnemyRank.Raider, 2.5f));
            Assert.AreEqual(1f, StunStatus.SecondsFor(EnemyRank.Boss, 2.5f), 0.001f);
        }

        // ----- old content stays as it was -----

        [Test]
        public void EveryOtherWeapon_HasNoFireNoChainNoBlast()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { Root + "/Weapons" }))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (Catalog.Items.Any(i => i != null && i.Weapon == weapon && NewWeapons.Contains(i.Id)) || !IsOld(weapon.name))
                    continue;
                Assert.AreEqual(0f, weapon.BurnDamage, weapon.name);
                Assert.AreEqual(0, weapon.ChainTargets, weapon.name);
                Assert.AreEqual(0f, weapon.BlastRadius, weapon.name);
                Assert.AreEqual(1f, weapon.NoiseScale, weapon.name);
            }

            foreach (string old in new[] { "Grenade_Frag", "Grenade_Enemy" })
                Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GrenadeDefinition>($"{Root}/Combat/{old}.asset").IsSpecial, old);
        }

        static bool IsOld(string asset) => new[]
        {
            "Weapon_Pistol", "Weapon_Revolver", "Weapon_Smg", "Weapon_HuntingRifle", "Weapon_AssaultRifle", "Weapon_SawedOff", "Weapon_HandCannon",
            "Weapon_ArcPistol", "Weapon_RidgeCarbine", "Weapon_Grinder", "Weapon_TeslaScatter", "Weapon_PlasmaRifle", "Weapon_RailGun",
            "Weapon_EnemyRanged", "Weapon_RaiderSmg", "Weapon_WarlordSmg", "Weapon_CaptainRifle", "Weapon_RiflemanRifle", "Weapon_RaiderShotgun"
        }.Contains(asset);

        // ----- the content -----

        [Test]
        public void Gear_IdsAreUnique_AndNoLongerPlanned()
        {
            List<string> ids = EconomyContent.Items.Concat(EconomyContent.Gear).Concat(EconomyContent.QuestItems).Select(i => i.Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.IsSubsetOf(NewWeapons.Concat(new[] { "welding_mask", "fire_bottle", "shock_grenade" }), EconomyContent.Gear.Select(g => g.Id).ToList());
            foreach (EconomyContent.Item gear in EconomyContent.Gear)
                Assert.IsFalse(EconomyContent.Planned.Any(p => p.id == gear.Id), gear.Id);
        }

        [Test]
        public void Gear_IsInTheCatalogWithItsData()
        {
            foreach (EconomyContent.Item data in EconomyContent.Gear)
            {
                ItemDefinition item = Item(data.Id);
                Assert.AreEqual(data.Rarity, item.Rarity, data.Id);
                Assert.AreEqual(data.Sell, item.SellValue, data.Id);
                Assert.AreEqual(data.Buy, item.BuyPrice, data.Id);
                Assert.AreEqual(new Vector2Int(data.Width, data.Height), new Vector2Int(item.Width, item.Height), data.Id);
                Assert.IsNotNull(item.Icon, data.Id);
                Assert.IsNotNull(item.WorldModel, data.Id);
            }

            foreach (string id in NewWeapons)
                Assert.IsNotNull(Item(id).Weapon?.ProjectilePrefab, id);
            Assert.IsTrue(Item("welding_mask").FireProof);
            Assert.AreEqual(EquipSlot.Head, Item("welding_mask").EquipSlot);
        }

        [Test]
        public void TheNewThrowables_BurnAndStun()
        {
            GrenadeDefinition fire = Item("fire_bottle").Grenade, shock = Item("shock_grenade").Grenade;
            Assert.AreEqual(2.5f, fire.Radius);
            Assert.AreEqual(5f, fire.BurnSeconds);
            Assert.Greater(fire.BurnDamage, 0f);
            Assert.AreEqual(4f, shock.Radius);
            Assert.AreEqual(2.5f, shock.StunSeconds);
            Assert.IsTrue(fire.IsSpecial && shock.IsSpecial);
            float frag = Item("frag_grenade").Grenade.Damage;
            Assert.Less(shock.Damage, frag * 0.25f, "it stuns, it does not kill");
            Assert.Less(fire.Damage + fire.BurnDamage * (fire.BurnSeconds + BurnPatch.AfterSeconds), frag, "a frag still hits harder than the whole fire");
        }

        [Test]
        public void BossGear_ComesOnlyFromItsBoss_AtFivePercent()
        {
            foreach (var (boss, id) in new[] { ("Foreman", "rivet_cannon"), ("Foreman", "welding_mask"), ("Dynamo", "storm_coil"), ("Compactor", "scrap_launcher") })
            {
                var body = AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"{Root}/Containers/Container_Corpse{boss}.asset");
                Assert.IsNotNull(body, boss);
                Assert.AreEqual(0.05f, body.Guaranteed.Single(e => e.item.Id == id).weight, 0.0001f, id);
                Assert.AreEqual(0, Item(id).BuyPrice, id);
                foreach (string guid in AssetDatabase.FindAssets("t:LootTable", new[] { Root }))
                {
                    var table = AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(guid));
                    Assert.IsFalse(table.Entries.Any(e => e.item != null && e.item.Id == id), $"{table.name} holds {id}");
                }
            }
        }

        [Test]
        public void LootShares_GearKeepsItsPercent_WhenRunAgain()
        {
            ItemDefinition scrap = ItemDefinition.CreateRuntime("scrap", ItemCategory.Material, Rarity.Common, 10, "scrap", 2);
            ItemDefinition soap = ItemDefinition.CreateRuntime("soap", ItemCategory.Barter, Rarity.Common, 10, "soap", 4);
            ItemDefinition nailer = ItemDefinition.CreateRuntime("nailer", ItemCategory.Equipment, Rarity.Common, 1, "nailer", 18);
            var table = new[] { new LootEntry { item = scrap, weight = 80f, minCount = 1, maxCount = 3 }, new LootEntry { item = soap, weight = 40f, minCount = 1, maxCount = 1 } };
            var own = new HashSet<string> { "soap" };
            var gear = new HashSet<string> { "nailer" };
            var add = new List<(ItemDefinition, int)> { (nailer, 5) };

            LootEntry[] once = LootShares.WithGear(table, own, gear, add);
            LootEntry[] twice = LootShares.WithGear(once, own, gear, add);
            Assert.AreEqual(3, twice.Length);
            Assert.AreEqual(4f, twice.Single(e => e.item == nailer).weight, 0.001f, "5 % of the 80 ordinary weight");
        }
    }
}
