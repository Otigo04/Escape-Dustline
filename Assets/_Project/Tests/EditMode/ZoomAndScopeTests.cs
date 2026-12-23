using System.Linq;
using Dustline.CameraRig;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Zooming with two fingers, and the scopes that let the player see and shoot farther.
    public class ZoomAndScopeTests
    {
        static readonly string[] Ids = { "scope_reddot", "scope_2x", "scope_4x" };

        static ItemDefinition Item(string id) =>
            AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset").Items.First(i => i != null && i.Id == id);

        [Test]
        public void TwoThumbsOnTheSticks_AreNoPinch()
        {
            const float Width = 2400f;
            Assert.IsTrue(PinchZoom.IsPinch(new Vector2(1000f, 500f), new Vector2(1500f, 700f), 0.1, Width));
            Assert.IsFalse(PinchZoom.IsPinch(new Vector2(300f, 300f), new Vector2(2100f, 300f), 0.0, Width), "too far apart");
            Assert.IsFalse(PinchZoom.IsPinch(new Vector2(1000f, 500f), new Vector2(1500f, 700f), 2.0, Width), "one finger was down long before");
        }

        [Test]
        public void RaidView_IsWiderWithAScope_AndFallsBackWithoutIt()
        {
            Assert.AreEqual(RaidView.Closest, RaidView.Clamp(1f, 0f));
            Assert.AreEqual(RaidView.Farthest, RaidView.Clamp(50f, 0f));
            Assert.Greater(RaidView.Clamp(50f, 0.3f), RaidView.Farthest);
            Assert.AreEqual(RaidView.Normal, RaidView.Clamp(RaidView.Normal, 0f));
            Assert.AreEqual(0f, RaidView.StepBack(RaidView.Normal));
        }

        [Test]
        public void Scopes_AreWornNextToTheWeapon_AndGrowWithTheirPrice()
        {
            ItemDefinition[] scopes = Ids.Select(Item).ToArray();
            foreach (ItemDefinition scope in scopes)
            {
                Assert.AreEqual(EquipSlot.Optic, scope.EquipSlot, scope.Id);
                Assert.IsNotNull(scope.Icon, scope.Id);
                Assert.IsNotNull(scope.WorldModel, scope.Id);
                Assert.Greater(scope.BuyPrice, scope.SellValue, scope.Id);
            }
            for (int i = 1; i < scopes.Length; i++)
            {
                Assert.Greater(scopes[i].Modifiers.Range, scopes[i - 1].Modifiers.Range);
                Assert.Greater(scopes[i].Modifiers.View, scopes[i - 1].Modifiers.View);
                Assert.Greater(scopes[i].BuyPrice, scopes[i - 1].BuyPrice);
            }

            var worn = new Equipment();
            worn.Set(EquipSlot.Optic, scopes[2]);
            Assert.AreEqual(0.35f, GearEffects.Total(worn).Range, 0.001f);
            Assert.AreEqual(0f, worn.DamageReduction);
        }

        [Test]
        public void Scope_CanBeTakenOffInTheRaid()
        {
            var worn = new Equipment();
            worn.Set(EquipSlot.Optic, Item("scope_2x"));
            var pack = new GridInventory(4, 4);
            Assert.AreEqual(RaidGearResult.Ok, RaidGear.TakeOff(worn, pack, new GridInventory(1, 1), EquipSlot.Optic));
            Assert.IsNull(worn.Get(EquipSlot.Optic));
            Assert.AreEqual(1, pack.Entries.Count);
        }

        [Test]
        public void Settings_KeepTheZoom_InsideItsLimits()
        {
            var settings = new GameSettings { raidView = 99f, campView = -4f };
            settings.Clamp();
            Assert.AreEqual(RaidView.Limit(0.5f), settings.raidView);
            Assert.AreEqual(0f, settings.campView);
            var old = JsonUtility.FromJson<GameSettings>("{\"stickSize\":1.0}");
            Assert.AreEqual(RaidView.Normal, old.raidView, "old saves start with the normal view");
        }
    }
}
