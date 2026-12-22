using System.Collections.Generic;
using System.Linq;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // What gear changes besides armor (GearModifiers, GearEffects), the stims of a raid (ActiveBuffs), and the items that
    // bring them (Dustline > Build Gear and Supplies).
    public class GearModifierTests
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        readonly List<Object> created = new List<Object>();

        ItemDefinition Gear(string id, EquipSlot slot, GearModifiers mods, float armor = 0f)
        {
            ItemDefinition item = ItemDefinition.CreateRuntime(id, ItemCategory.Equipment, Rarity.Common, 1, id: id, buyPrice: 100,
                equipSlot: slot, damageReduction: armor, modifiers: mods);
            created.Add(item);
            return item;
        }

        ItemDefinition Stim(string id, float seconds, GearModifiers mods, int heal = 5)
        {
            ItemDefinition item = ItemDefinition.CreateRuntime(id, ItemCategory.Consumable, Rarity.Common, 5, id: id, healAmount: heal,
                modifiers: mods, effectSeconds: seconds);
            created.Add(item);
            return item;
        }

        static void Wear(Equipment worn, ItemDefinition item) => worn.Set(item.EquipSlot, item);

        [SetUp]
        public void SetUp() => GameSession.Use(GameState.CreateNew());

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in created)
                Object.DestroyImmediate(o);
            created.Clear();
            GameSession.Reset();
        }

        // ----- Text -----

        [Test]
        public void Text_NamesEveryChange_AsThePlayerReadsIt()
        {
            var mods = new GearModifiers { MoveSpeed = -0.08f, Reload = 0.15f, Noise = 0.2f, Healing = 0.25f, Dodge = 0.5f, Armor = 0.1f };
            CollectionAssert.AreEqual(
                new[] { "-8% move speed", "-15% reload time", "-20% shot noise", "+25% healing", "-0.5s dodge cooldown", "-10% damage taken" }, mods.Lines());
            Assert.AreEqual("", default(GearModifiers).Text);
            Assert.AreEqual("+12% move speed  |  45 s", Stim("soda", 45f, new GearModifiers { MoveSpeed = 0.12f }).EffectText);
        }

        [Test]
        public void EveryField_CountsAndHasItsOwnText()
        {
            var lines = new HashSet<string>();
            for (int i = 0; i < GearModifiers.Count; i++)
            {
                GearModifiers one = default;
                Assert.IsTrue(one.IsNone);
                one[i] = 0.1f;
                Assert.IsFalse(one.IsNone);
                Assert.AreEqual(0.2f, (one + one)[i], 1e-5f);
                lines.Add(one.Lines().Single().Substring(5));
            }
            Assert.AreEqual(GearModifiers.Count, lines.Count);
        }

        // ----- Worn gear -----

        [Test]
        public void WornGear_AddsUp_BrokenGearDoesNothing()
        {
            var worn = new Equipment();
            Wear(worn, Gear("shoes", EquipSlot.Feet, new GearModifiers { MoveSpeed = 0.07f }));
            Wear(worn, Gear("jacket", EquipSlot.Body, new GearModifiers { MoveSpeed = 0.06f, Noise = 0.1f }));
            Assert.AreEqual(0.13f, worn.Modifiers.MoveSpeed, 1e-5f);
            Assert.AreEqual(0.1f, worn.Modifiers.Noise, 1e-5f);

            worn.SetWear(EquipSlot.Body, 1f);
            Assert.IsTrue(worn.IsBroken(EquipSlot.Body));
            Assert.AreEqual(0.07f, worn.Modifiers.MoveSpeed, 1e-5f);
            Assert.AreEqual(0f, worn.Modifiers.Noise, 1e-5f);
        }

        [Test]
        public void Total_IsCapped_BothWays()
        {
            var worn = new Equipment();
            Wear(worn, Gear("rocket", EquipSlot.Feet, new GearModifiers { MoveSpeed = 0.9f, Reload = 0.9f, Dodge = 9f }));
            GearModifiers best = GearEffects.Total(worn);
            Assert.AreEqual(0.25f, best.MoveSpeed, 1e-5f);
            Assert.Less(best.Reload, 0.5f);
            Assert.Less(best.Dodge, 1f);

            Wear(worn, Gear("anvil", EquipSlot.Feet, new GearModifiers { MoveSpeed = -0.9f }));
            Assert.AreEqual(-0.25f, GearEffects.Total(worn).MoveSpeed, 1e-5f);
        }

        [Test]
        public void SavedGear_ReachesReloadSpreadAndSearch()
        {
            GameState state = GameSession.Current;
            float reload = state.ReloadTimeMultiplier, spread = state.SpreadMultiplier, search = state.SearchTimeMultiplier;
            Wear(state.Equipment, Gear("rig", EquipSlot.Body, new GearModifiers { Reload = 0.1f, Spread = 0.2f, Search = 0.15f }));
            Assert.AreEqual(reload * 0.9f, state.ReloadTimeMultiplier, 1e-4f);
            Assert.AreEqual(spread * 0.8f, state.SpreadMultiplier, 1e-4f);
            Assert.AreEqual(search * 0.85f, state.SearchTimeMultiplier, 1e-4f);
        }

        // ----- Stims -----

        [Test]
        public void Buff_RunsOut_AndTakingItAgainStartsAnew()
        {
            ItemDefinition soda = Stim("soda", 45f, new GearModifiers { MoveSpeed = 0.12f });
            var buffs = new ActiveBuffs();
            int changes = 0;
            buffs.Changed += () => changes++;

            Assert.IsTrue(buffs.Add(soda, 100f));
            Assert.IsTrue(buffs.Add(soda, 120f));
            Assert.AreEqual(1, buffs.Active.Count);
            Assert.AreEqual(0.12f, buffs.Sum.MoveSpeed, 1e-5f, "the same stim never counts twice");
            Assert.AreEqual(35f, buffs.Remaining(soda, 130f), 1e-3f);

            buffs.Tick(164f);
            Assert.IsTrue(buffs.IsActive(soda, 164f));
            buffs.Tick(165f);
            Assert.AreEqual(0, buffs.Active.Count);
            Assert.IsTrue(buffs.Sum.IsNone);
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void DifferentStims_OnlyTheStrongestCounts_LossesStay()
        {
            var buffs = new ActiveBuffs();
            buffs.Add(Stim("soda", 45f, new GearModifiers { MoveSpeed = 0.12f }), 0f);
            buffs.Add(Stim("shadow", 45f, new GearModifiers { MoveSpeed = 0.05f, Noise = 0.5f }), 0f);
            buffs.Add(Stim("iron", 30f, new GearModifiers { MoveSpeed = -0.05f, Armor = 0.25f }), 0f);
            Assert.AreEqual(0.07f, buffs.Sum.MoveSpeed, 1e-5f);
            Assert.AreEqual(0.5f, buffs.Sum.Noise, 1e-5f);

            buffs.Clear();
            Assert.IsTrue(buffs.Sum.IsNone);
        }

        [Test]
        public void PlainFood_StartsNothing()
        {
            var buffs = new ActiveBuffs();
            Assert.IsFalse(buffs.Add(Stim("beans", 0f, default, 12), 0f));
            Assert.IsFalse(buffs.Add(null, 0f));
            Assert.AreEqual(0, buffs.Active.Count);
        }

        [Test]
        public void ArmorStim_StacksLikeArmor_UpToTheSameCap()
        {
            var worn = new Equipment();
            Wear(worn, Gear("vest", EquipSlot.Body, default, armor: 0.2f));
            var buffs = new ActiveBuffs();
            Assert.AreEqual(0.8f, GearEffects.DamageTaken(worn, buffs), 1e-4f);
            buffs.Add(Stim("iron", 30f, new GearModifiers { Armor = 0.25f }), 0f);
            Assert.AreEqual(0.6f, GearEffects.DamageTaken(worn, buffs), 1e-4f);

            Wear(worn, Gear("plate", EquipSlot.Body, default, armor: 0.58f));
            Assert.AreEqual(1f - Equipment.ArmorCap, GearEffects.DamageTaken(worn, buffs), 1e-4f);
        }

        [Test]
        public void HealButton_LeavesStimsAlone_UntilNothingElseIsThere()
        {
            ItemDefinition stim = Stim("stim", 30f, new GearModifiers { Damage = 0.15f });
            ItemDefinition kit = Stim("kit", 0f, default, 70);
            var grid = new GridInventory(6, 6);
            grid.Add(stim, 1);
            grid.Add(kit, 1);
            Assert.AreSame(kit, new HealSelection().Current(grid, 5f).Item);

            grid.TakeFrom(grid.Find(i => i == kit), 1);
            Assert.AreSame(stim, new HealSelection().Current(grid, 5f).Item);
        }

        [Test]
        public void Consume_HealsWithTheMedicGear_AndUsesNothingAtFullHealth()
        {
            Wear(GameSession.Current.Equipment, Gear("medic", EquipSlot.Body, new GearModifiers { Healing = 0.25f }));
            var body = new GameObject("Player");
            created.Add(body);
            var health = body.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            ItemDefinition bandage = Stim("bandage", 0f, default, 20);

            Assert.IsFalse(PlayerHealer.Consume(health, bandage, out _));
            health.TakeDamage(new DamageInfo(50f, Team.Enemy));
            Assert.IsTrue(PlayerHealer.Consume(health, bandage, out float healed));
            Assert.AreEqual(25f, healed, 0.01f);
        }

        // ----- Looks -----

        [Test]
        public void Tint_ChangesTheMainColor_AndNothingElse()
        {
            Color own = new Color(0.5f, 0.25f, 0.75f), old = Color.gray;
            Assert.AreEqual(own, GearLooks.Tint("Mat_GearMain", old, own));
            Assert.AreEqual(own.r * GearLooks.DarkFactor, GearLooks.Tint("Mat_GearLeatherDark", old, own).r, 1e-4f);
            Assert.AreEqual(old, GearLooks.Tint("Mat_GearSole", old, own));
            Assert.AreEqual(old, GearLooks.Tint("Mat_Skin", old, own));
            Assert.AreEqual(old, GearLooks.Tint("Mat_GearMain", old, Color.white));
        }

        [Test]
        public void EveryLook_IsAPartOfTheCharacter()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Models/Character.fbx");
            var parts = new HashSet<string>(model.GetComponentsInChildren<Transform>(true).Select(t => t.name));
            foreach (EconomyContent.Wearable wear in EconomyContent.Wear)
                Assert.IsTrue(parts.Any(p => GearLooks.BelongsTo(p, wear.Look)), $"{wear.Item.Id}: {wear.Look}");
        }

        // ----- Content -----

        static ItemDefinition Built(string id)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            Assert.IsTrue(catalog.TryGet(id, out ItemDefinition item), id + ": run Dustline > Build Gear and Supplies");
            return item;
        }

        [Test]
        public void GearAndSupplies_AreBuiltWithTheirData()
        {
            foreach (EconomyContent.Wearable wear in EconomyContent.Wear)
            {
                ItemDefinition item = Built(wear.Item.Id);
                Assert.AreEqual(wear.Slot, item.EquipSlot, item.Id);
                Assert.AreEqual(wear.Armor, item.DamageReduction, 1e-4f, item.Id);
                Assert.AreEqual(wear.Look, item.WornModel, item.Id);
                Assert.AreEqual(wear.Mods.Text, item.Modifiers.Text, item.Id);
                Assert.IsFalse(item.HasEffect, item.Id);
                if (wear.Slot == EquipSlot.Backpack)
                    Assert.AreEqual(new Vector2Int(wear.CarryWidth, wear.CarryHeight), item.CarrySize, item.Id);
            }
            foreach (EconomyContent.Supply supply in EconomyContent.Supplies)
            {
                ItemDefinition item = Built(supply.Item.Id);
                Assert.AreEqual(supply.Heal, item.HealAmount, item.Id);
                Assert.Greater(item.HealAmount, 0, item.Id + ": else the heal button does not list it");
                Assert.AreEqual(supply.Seconds > 0f, item.HasEffect, item.Id);
                Assert.AreEqual(supply.Mods.Text, item.Modifiers.Text, item.Id);
            }
            foreach (var (id, mods) in EconomyContent.WearMods)
                Assert.AreEqual(mods.Text, Built(id).Modifiers.Text, id);
        }

        [Test]
        public void EveryNewItem_HasItsOwnIcon()
        {
            foreach (string id in EconomyContent.WearAndSupplies.Concat(EconomyContent.Items).Select(i => i.Id))
            {
                ItemDefinition item = Built(id);
                Assert.IsNotNull(item.Icon, id);
                if (AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/UI/Icons/{id}.png") != null)
                    Assert.AreEqual(id, item.Icon.name, id);
            }
            foreach (EconomyContent.Item data in EconomyContent.WearAndSupplies)
                Assert.AreEqual(data.Id, Built(data.Id).Icon.name);
        }

        [Test]
        public void EveryNewItem_CanBeFoundOrBought()
        {
            var sources = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:LootTable", new[] { Root }))
                foreach (LootEntry entry in AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(guid)).Entries)
                    if (entry.item != null && entry.weight > 0f)
                        sources.Add(entry.item.Id);
            foreach (string guid in AssetDatabase.FindAssets("t:TraderStock", new[] { Root }))
                foreach (ItemDefinition item in AssetDatabase.LoadAssetAtPath<TraderStock>(AssetDatabase.GUIDToAssetPath(guid)).Items)
                    if (item != null)
                        sources.Add(item.Id);
            foreach (var (_, trophy) in EconomyContent.Trophies)
                sources.Add(trophy);

            string[] lost = EconomyContent.WearAndSupplies.Concat(EconomyContent.Items).Select(i => i.Id).Where(id => !sources.Contains(id)).ToArray();
            Assert.IsEmpty(lost, string.Join(", ", lost));
        }

        [Test]
        public void Shelves_CarryTheirGoods()
        {
            foreach (var (stock, level, id) in EconomyContent.Shelves)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TraderStock>($"{Root}/Trading/Stock_{stock}.asset");
                Assert.IsTrue(asset.Items.Contains(Built(id)), $"{stock} {level}: {id}");
                Assert.Greater(Built(id).BuyPrice, 0, id);
            }
        }

        [Test]
        public void TheHeaviestSet_IsClearlySlow_TheLightestClearlyFast()
        {
            float Speed(params string[] ids)
            {
                var worn = new Equipment();
                foreach (string id in ids)
                    Wear(worn, Built(id));
                return 1f + GearEffects.Total(worn).MoveSpeed;
            }

            Assert.Less(Speed("juggernaut_helm", "juggernaut_suit", "juggernaut_boots"), 0.85f);
            Assert.Greater(Speed("windbreaker", "runner_boots"), 1.1f);
        }
    }
}
