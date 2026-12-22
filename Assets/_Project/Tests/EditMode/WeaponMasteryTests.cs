using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Mastery;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class WeaponMasteryTests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");

        static ItemDefinition Weapon(string id)
        {
            foreach (ItemDefinition item in Items.Items)
                if (item != null && item.Id == id)
                    return item;
            return null;
        }

        static IEnumerable<ItemDefinition> Weapons()
        {
            foreach (ItemDefinition item in Items.Items)
                if (item != null && item.Weapon != null)
                    yield return item;
        }

        [TestCase(0, 0)]
        [TestCase(99, 0)]
        [TestCase(100, 1)]
        [TestCase(399, 1)]
        [TestCase(400, 2)]
        [TestCase(7499, 4)]
        [TestCase(7500, 5)]
        [TestCase(99999, 5)]
        public void Level_FollowsTheKills(int kills, int level) => Assert.AreEqual(level, WeaponMastery.LevelFor(kills));

        [Test]
        public void Kills_PayEveryLevelOnce()
        {
            GameState state = GameState.CreateNew();
            ItemDefinition pistol = Weapon("scrap_pistol");
            int start = state.Wallet.Get(Currency.Coins);
            var levels = new List<int>();
            for (int i = 0; i < 7600; i++)
            {
                int level = WeaponMastery.AddKills(state, pistol);
                if (level > 0)
                    levels.Add(level);
            }

            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, levels);
            Assert.AreEqual(start + 23000, state.Wallet.Get(Currency.Coins));
            Assert.AreEqual(1, state.QuestsSave.titles.FindAll(t => t == "Scrap Pistol Master").Count);
            Assert.AreEqual(0, WeaponMastery.Kills(state, Weapon("dust_revolver")), "every weapon counts for itself");
        }

        [Test]
        public void ManyKillsAtOnce_PayTheSkippedLevels()
        {
            GameState state = GameState.CreateNew();
            int start = state.Wallet.Get(Currency.Coins);
            Assert.AreEqual(3, WeaponMastery.AddKills(state, Weapon("rail_gun"), 1200));
            Assert.AreEqual(start + 3000, state.Wallet.Get(Currency.Coins));
        }

        [Test]
        public void Skin_OnlyWornOnceOpen()
        {
            GameState state = GameState.CreateNew();
            ItemDefinition pistol = Weapon("scrap_pistol");
            WeaponSkin sand = WeaponSkins.Find("sandstorm");
            WeaponMastery.AddKills(state, pistol, 399);
            Assert.IsFalse(WeaponMastery.Wear(state, pistol, sand));
            Assert.IsNull(WeaponMastery.SkinOf(state, pistol));

            WeaponMastery.AddKills(state, pistol);
            Assert.IsTrue(WeaponMastery.Wear(state, pistol, sand));
            Assert.AreSame(sand, WeaponMastery.SkinOf(state, pistol));
            Assert.IsNull(WeaponMastery.SkinOf(state, Weapon("dust_revolver")));

            Assert.IsTrue(WeaponMastery.Wear(state, pistol, null));
            Assert.IsNull(WeaponMastery.SkinOf(state, pistol));
        }

        [Test]
        public void EverySkin_IsOpenedByOneLevel()
        {
            foreach (WeaponSkin skin in WeaponSkins.All)
                Assert.Greater(WeaponMastery.LevelOf(skin.Id), 0, skin.Id);
            foreach (WeaponMastery.Step step in WeaponMastery.Steps)
                Assert.IsTrue(step.Skin == null || WeaponSkins.Find(step.Skin) != null, step.Skin);
        }

        [Test]
        public void Save_KeepsKillsAndSkin_AndOldFilesStartAtZero()
        {
            GameState state = GameState.CreateNew();
            ItemDefinition pistol = Weapon("scrap_pistol");
            WeaponMastery.AddKills(state, pistol, 1270);
            WeaponMastery.Wear(state, pistol, WeaponSkins.Find("frostbite"));

            GameState copy = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData())), Items);
            Assert.AreEqual(1270, WeaponMastery.Kills(copy, pistol));
            Assert.AreEqual("frostbite", WeaponMastery.SkinOf(copy, pistol).Id);

            SaveData old = GameState.CreateNew().ToSaveData();
            old.mastery = null;
            Assert.AreEqual(0, WeaponMastery.Kills(GameState.FromSaveData(old, Items), pistol));
            old.mastery = new SavedMastery { weapons = null };
            Assert.AreEqual(0, WeaponMastery.Kills(GameState.FromSaveData(old, Items), pistol));
        }

        [Test]
        public void EveryWeapon_LooksDifferentInEverySkin_AndTheProjectMaterialsStay()
        {
            foreach (ItemDefinition weapon in Weapons())
                foreach (WeaponSkin skin in WeaponSkins.All)
                {
                    GameObject model = Object.Instantiate(weapon.WorldModel);
                    try
                    {
                        WeaponSkins.Apply(model, skin);
                        Renderer[] before = weapon.WorldModel.GetComponentsInChildren<Renderer>(true);
                        Renderer[] after = model.GetComponentsInChildren<Renderer>(true);
                        int main = 0;
                        for (int r = 0; r < before.Length; r++)
                            for (int m = 0; m < before[r].sharedMaterials.Length; m++)
                            {
                                Material a = before[r].sharedMaterials[m], b = after[r].sharedMaterials[m];
                                WeaponSkins.Part part = WeaponSkins.PartOf(a.name);
                                Assert.AreEqual(part == WeaponSkins.Part.Keep, a == b, $"{weapon.Id} {a.name}");
                                if (part == WeaponSkins.Part.Main)
                                    main++;
                            }
                        Assert.Greater(main, 0, weapon.Id + " has metal to paint");
                    }
                    finally
                    {
                        Object.DestroyImmediate(model);
                    }
                }
        }

        [Test]
        public void EveryWeapon_IsFoundByItsDefinition()
        {
            foreach (ItemDefinition weapon in Weapons())
                Assert.AreSame(weapon, MasteryTracker.ItemOf(weapon.Weapon), weapon.Id);
            Assert.IsNull(MasteryTracker.ItemOf(null));
        }

        // A kill by the blast of a shell counts for the launcher, not only the direct hit.
        [Test]
        public void Shell_NamesTheWeapon()
        {
            var shooter = new GameObject("shooter");
            var victim = new GameObject("victim");
            victim.transform.position = new Vector3(500f, 0f, 501f);
            Projectile shot = null;
            try
            {
                var health = victim.AddComponent<Health>();
                typeof(Health).GetField("team", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(health, Team.Enemy);
                if (!Health.Active.Contains(health))
                    typeof(Health).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(health, null);
                Assume.That(Health.Active, Has.Member(health));

                WeaponDefinition launcher = Weapon("scrap_launcher").Weapon;
                shot = Projectile.Spawn(launcher, Team.Player, new Vector3(500f, 0f, 500f), Vector3.forward, shooter);
                typeof(Projectile).GetMethod("Detonate", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(shot, new object[] { null, new Vector3(500f, 0f, 500.5f) });
                Assert.AreSame(launcher, health.LastDamage.Weapon);
            }
            finally
            {
                if (shot != null)
                    Object.DestroyImmediate(shot.gameObject);
                Object.DestroyImmediate(victim);
                Object.DestroyImmediate(shooter);
            }
        }
    }
}
