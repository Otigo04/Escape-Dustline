using System.Collections.Generic;
using System.Linq;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Crafting;
using Dustline.Economy;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Smoke, flash, decoy, mines, sights and suppressors: the rules, and that every item can be had.
    public class GadgetTests
    {
        // ---------- smoke ----------

        static readonly Vector3 Here = Vector3.zero, There = new Vector3(12f, 1f, 0f), Middle = new Vector3(6f, 0f, 0f);

        [Test]
        public void Smoke_InBetween_HidesBothWays()
        {
            Assert.IsTrue(SmokeSight.Hides(Here, There, Middle, 3.5f, SmokeSight.Near));
            Assert.IsTrue(SmokeSight.Hides(There, Here, Middle, 3.5f, SmokeSight.Near));
            Assert.AreEqual(7f, SmokeSight.Inside(Here, There, Middle, 3.5f), 0.01f);
        }

        [Test]
        public void Smoke_AsideOrBehind_HidesNothing()
        {
            Assert.IsFalse(SmokeSight.Hides(Here, There, new Vector3(6f, 0f, 4f), 3.5f, SmokeSight.Near));
            Assert.IsFalse(SmokeSight.Hides(Here, There, new Vector3(17f, 0f, 0f), 3.5f, SmokeSight.Near));
            Assert.IsFalse(SmokeSight.Hides(Here, There, new Vector3(-5f, 0f, 0f), 3.5f, SmokeSight.Near));
            Assert.IsFalse(SmokeSight.Hides(Here, There, new Vector3(6f, 0f, 3.48f), 3.5f, SmokeSight.Near), "only the thin edge");
        }

        [Test]
        public void Smoke_StandingInIt_HidesFromAfar_NotFromNextToYou()
        {
            Assert.IsTrue(SmokeSight.Hides(Here, There, There, 3.5f, SmokeSight.Near), "the player inside");
            Vector3 close = new Vector3(2f, 0f, 0f);
            Assert.IsFalse(SmokeSight.Hides(Here, close, Here, 3.5f, SmokeSight.Near));
            Vector3 four = new Vector3(4f, 0f, 0f);
            Assert.IsTrue(SmokeSight.Hides(Here, four, Here, 3.5f, SmokeSight.Near));
            Assert.IsFalse(SmokeSight.Hides(Here, four, Here, 3.5f, SmokeSight.BossNear), "a boss has better eyes");
        }

        [Test]
        public void Smoke_OpensQuickly_AndIsGoneAtTheEnd()
        {
            GadgetPlan.Throwable smoke = Plan("smoke_grenade");
            Assert.That(smoke.Effect, Is.InRange(10f, 12f));
            float r = smoke.Radius, life = smoke.Effect;
            Assert.AreEqual(r, SmokeSight.RadiusAt(1f, r, life), 0.01f);
            Assert.AreEqual(r, SmokeSight.RadiusAt(life * 0.5f, r, life), 0.01f);
            Assert.Less(SmokeSight.RadiusAt(life - 0.1f, r, life), r * 0.6f);
            Assert.AreEqual(0f, SmokeSight.RadiusAt(life, r, life));
            Assert.AreEqual(0f, SmokeSight.RadiusAt(-1f, r, life));
        }

        // ---------- flash ----------

        [Test]
        public void Boss_IsHeldShortly_AndNotTwiceInARow()
        {
            float free = 0f;
            float seconds = Plan("flashbang").Effect;
            float held = BossPoise.Hold(seconds, FlashStatus.BossFactor, 100f, ref free);
            Assert.That(held, Is.InRange(0.5f, 1.3f));
            // flash or current, one after the other: nothing until he has had his rest
            for (float t = 100f; t < 100f + held + BossPoise.ImmuneSeconds; t += 0.5f)
                Assert.AreEqual(0f, BossPoise.Hold(2.5f, StunStatus.BossFactor, t, ref free));
            Assert.Greater(BossPoise.Hold(2.5f, StunStatus.BossFactor, 100.1f + held + BossPoise.ImmuneSeconds, ref free), 0f);
            Assert.Less(held / (held + BossPoise.ImmuneSeconds), 0.12f, "share of a fight a boss can be held at most");
        }

        [Test]
        public void Glare_IsOneSoftFade_NeverAFlicker()
        {
            var glare = new GlareModel();
            Assert.IsTrue(glare.Trigger(10f, 1f, false));
            float last = 0f;
            int turns = 0;
            bool rising = true;
            for (float t = 10f; t < 16f; t += 0.02f)
            {
                // every other flashbang meanwhile changes nothing
                if (t < 10f + GlareModel.Pause)
                    Assert.IsFalse(glare.Trigger(t, 1f, false));
                float a = glare.Alpha(t);
                Assert.That(a, Is.InRange(0f, GlareModel.Peak + 0.001f));
                Assert.Less(Mathf.Abs(a - last), 0.16f, "a jump");
                if (a < last - 0.0001f && rising)
                {
                    rising = false;
                    turns++;
                }
                else if (a > last + 0.0001f && !rising)
                {
                    rising = true;
                    turns++;
                }
                last = a;
                if (t > 10f + GlareModel.RiseSeconds + GlareModel.HoldSeconds + GlareModel.FadeSeconds)
                    break;
            }
            Assert.AreEqual(1, turns, "up once, down once");
            Assert.AreEqual(0f, glare.Alpha(13f));
        }

        [Test]
        public void Glare_IsMuchWeaker_WithoutScreenShake_AndFromBehind()
        {
            var gentle = new GlareModel();
            gentle.Trigger(0f, 1f, true);
            Assert.AreEqual(GlareModel.GentlePeak, gentle.Alpha(GlareModel.RiseSeconds + 0.05f), 0.001f);
            Assert.LessOrEqual(GlareModel.GentlePeak, GlareModel.Peak * 0.5f);
            Assert.Greater(GlareModel.Strength(1f, 7f, 1f), GlareModel.Strength(1f, 7f, -1f) * 2f);
            Assert.Greater(GlareModel.Strength(1f, 7f, 1f), GlareModel.Strength(5f, 7f, 1f));
            Assert.AreEqual(0f, GlareModel.Strength(7f, 7f, 1f));
            Assert.IsFalse(new GlareModel().Trigger(0f, 0f, false));
        }

        [Test]
        public void EnemyFlashbangs_OnlyFromVeterans_OfHardMaps()
        {
            Assert.IsTrue(EnemyGrenades.CarriesFlash(RaidDifficulty.Hard, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Veteran));
            Assert.IsFalse(EnemyGrenades.CarriesFlash(RaidDifficulty.Medium, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Veteran));
            Assert.IsFalse(EnemyGrenades.CarriesFlash(null, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Veteran));
            Assert.IsFalse(EnemyGrenades.CarriesFlash(RaidDifficulty.Hard, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Standard));
            Assert.IsFalse(EnemyGrenades.CarriesFlash(RaidDifficulty.Hard, EnemyRank.Scavenger, EnemyRole.Gunner, EnemyTier.Champion));
            Assert.Greater(EnemyGrenades.FlashPause, GlareModel.Pause);
        }

        // ---------- noise and suppressors ----------

        [Test]
        public void NothingQuiet_CountsAsAnExplosion()
        {
            foreach (GadgetPlan.Throwable t in GadgetPlan.Throwables)
                Assert.Less(t.Noise, GadgetPlan.ExplosionNoise, t.Item.Id);
            Assert.Greater(Plan("noise_maker").Noise, 15f, "a lure nobody hears");
        }

        [Test]
        public void Suppressor_MakesShotsMuchQuieter_NeverSilent()
        {
            foreach (GadgetPlan.Attachment a in GadgetPlan.Attachments.Where(a => a.Slot == EquipSlot.Muzzle))
            {
                float loud = GearEffects.ShotNoise(1f, 1f, 0f), quiet = GearEffects.ShotNoise(1f, 1f, a.Suppression);
                Assert.AreEqual(NoiseBus.PlayerShot, loud);
                Assert.That(quiet, Is.InRange(NoiseBus.PlayerShot * 0.25f, NoiseBus.PlayerShot * 0.6f), a.Item.Id);
                Assert.AreEqual(GearEffects.QuietestShot, GearEffects.ShotNoise(1f, 0.3f, a.Suppression), 0.001f, "somebody next to it always hears it");
                Assert.Less(a.Mods.Damage, 0f, a.Item.Id + " costs something");
                Assert.GreaterOrEqual(a.WearRate, 1f);
            }
            // a gun that is quieter than that by itself does not get louder
            Assert.AreEqual(3.3f, GearEffects.ShotNoise(0.15f, 1f, 0.6f), 0.001f);
        }

        // ---------- what fits on what ----------

        static WeaponDefinition Gun(string asset)
        {
            var gun = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/ScriptableObjects/Weapons/Weapon_{asset}.asset");
            Assert.IsNotNull(gun, asset);
            return gun;
        }

        [TestCase("Pistol", GunKinds.Pistol)]
        [TestCase("ServicePistol", GunKinds.Pistol)]
        [TestCase("Revolver", GunKinds.Revolver)]
        [TestCase("HandCannon", GunKinds.Revolver)]
        [TestCase("Smg", GunKinds.Smg)]
        [TestCase("PipeSmg", GunKinds.Smg)]
        [TestCase("MachinePistol", GunKinds.Smg)]
        [TestCase("AssaultRifle", GunKinds.Rifle)]
        [TestCase("BattleRifle", GunKinds.Rifle)]
        [TestCase("BurstCarbine", GunKinds.Rifle)]
        [TestCase("HuntingRifle", GunKinds.Sniper)]
        [TestCase("Longshot", GunKinds.Sniper)]
        [TestCase("Grinder", GunKinds.Lmg)]
        [TestCase("HarvesterLmg", GunKinds.Lmg)]
        [TestCase("PumpShotgun", GunKinds.Shotgun)]
        [TestCase("SawedOff", GunKinds.Shotgun)]
        [TestCase("Breacher", GunKinds.Shotgun)]
        [TestCase("PlasmaRifle", GunKinds.Energy)]
        [TestCase("ArcPistol", GunKinds.Energy)]
        [TestCase("RailGun", GunKinds.Special)]
        [TestCase("ScrapLauncher", GunKinds.Special)]
        [TestCase("ScrapCrossbow", GunKinds.Special)]
        [TestCase("NailGun", GunKinds.Special)]
        [TestCase("DustTorch", GunKinds.Special)]
        public void EveryGun_HasItsKind(string asset, GunKinds kind) => Assert.AreEqual(kind, WeaponFit.KindOf(Gun(asset)));

        [Test]
        public void Suppressors_NeverGoOnShotgunsEnergyOrRevolvers_ScopesNeedALongGun()
        {
            const GunKinds never = GunKinds.Shotgun | GunKinds.Energy | GunKinds.Revolver | GunKinds.Lmg | GunKinds.Special;
            GunKinds covered = GunKinds.None;
            foreach (GadgetPlan.Attachment a in GadgetPlan.Attachments.Where(a => a.Slot == EquipSlot.Muzzle))
            {
                Assert.AreNotEqual(GunKinds.None, a.Fits, a.Item.Id);
                Assert.AreEqual(GunKinds.None, a.Fits & never, a.Item.Id);
                covered |= a.Fits;
                foreach (string kind in SoundIds.SuppressedKinds)
                    CollectionAssert.Contains(SoundIds.ShotKinds, kind);
            }
            Assert.AreEqual(GunKinds.Pistol | GunKinds.Smg | GunKinds.Rifle | GunKinds.Sniper, covered);
            Assert.AreEqual(GunKinds.Rifle | GunKinds.Sniper, Attachment("scope_6x").Fits);
        }

        static ItemDefinition Weapon(string id, string name, float damage, float interval, WeaponClass kind = WeaponClass.Rifle)
        {
            var gun = ScriptableObject.CreateInstance<WeaponDefinition>();
            JsonUtility.FromJsonOverwrite($"{{\"displayName\":\"{name}\",\"weaponClass\":{(int)kind},\"damage\":{damage.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"fireInterval\":{interval.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}", gun);
            return ItemDefinition.CreateRuntime(name, ItemCategory.Equipment, Rarity.Rare, 1, id, equipSlot: EquipSlot.Weapon, weapon: gun);
        }

        [Test]
        public void AnAttachmentThatDoesNotFit_StaysOn_AndDoesNothing()
        {
            var can = ItemDefinition.CreateAttachment("t_can", EquipSlot.Muzzle, GunKinds.Rifle, new GearModifiers { Damage = -0.07f }, 0.6f);
            var worn = new Equipment();
            worn.Set(EquipSlot.Weapon, Weapon("t_rifle", "Test Rifle", 15f, 0.2f));
            worn.Set(EquipSlot.Muzzle, can);
            Assert.AreEqual(0.6f, worn.Suppression);
            Assert.AreEqual(-0.07f, worn.Modifiers.Damage, 0.0001f);
            Assert.IsFalse(worn.IsMisfit(EquipSlot.Muzzle));

            worn.Set(EquipSlot.Weapon, Weapon("t_pistol", "Test Pistol", 10f, 0.45f, WeaponClass.Pistol));
            Assert.AreEqual(0f, worn.Suppression);
            Assert.AreEqual(0f, worn.Modifiers.Damage);
            Assert.IsTrue(worn.IsMisfit(EquipSlot.Muzzle));
            Assert.AreSame(can, worn.Get(EquipSlot.Muzzle), "nothing is lost");
        }

        [Test]
        public void Suppressor_WearsOut_AndIsMendedAtTheWeaponForge()
        {
            var can = ItemDefinition.CreateAttachment("t_can", EquipSlot.Muzzle, GunKinds.None, default, 0.5f, 4f);
            var worn = new Equipment();
            worn.Set(EquipSlot.Muzzle, can);
            worn.ApplyWear(GearWear.PerExtraction);
            Assert.AreEqual(4f * GearWear.PerExtraction, worn.WearOf(EquipSlot.Muzzle), 0.0001f);
            worn.SetWear(EquipSlot.Muzzle, 1f);
            Assert.AreEqual(0f, worn.Suppression, "broken: as loud as before");
            Assert.IsTrue(GearRepair.Repairs(Workshop.WeaponForge, can));
            Assert.IsFalse(GearRepair.Repairs(Workshop.ArmorForge, can));
            Assert.IsFalse(GearWear.Wears(EquipSlot.Optic), "sights do not wear");
        }

        // ---------- the new place and the save ----------

        [Test]
        public void SlotNumbers_AreWhatTheAssetsHave()
        {
            Assert.AreEqual(1, (int)EquipSlot.Weapon);
            Assert.AreEqual(5, (int)EquipSlot.Backpack);
            Assert.AreEqual(6, (int)EquipSlot.Optic);
            Assert.AreEqual(7, (int)EquipSlot.Muzzle);
        }

        [Test]
        public void Muzzle_SurvivesSavingAndLoading_OldSavesHaveItEmpty()
        {
            var can = ItemDefinition.CreateAttachment("t_can", EquipSlot.Muzzle, GunKinds.None, default, 0.5f);
            var sight = ItemDefinition.CreateAttachment("t_sight", EquipSlot.Optic, GunKinds.None);
            ItemCatalog catalog = ItemCatalog.CreateRuntime(can, sight);
            var state = new GameState(100, 0);
            state.Equipment.Set(EquipSlot.Optic, sight);
            state.Equipment.Set(EquipSlot.Muzzle, can, 0.25f);

            GameState loaded = GameState.FromSaveData(state.ToSaveData(), catalog);
            Assert.AreSame(can, loaded.Equipment.Get(EquipSlot.Muzzle));
            Assert.AreEqual(0.25f, loaded.Equipment.WearOf(EquipSlot.Muzzle), 0.001f);
            Assert.AreSame(sight, loaded.Equipment.Get(EquipSlot.Optic));

            // a save from before: no entry for the place
            state.Equipment.Set(EquipSlot.Muzzle, null);
            GameState old = GameState.FromSaveData(state.ToSaveData(), catalog);
            Assert.IsNull(old.Equipment.Get(EquipSlot.Muzzle));
            Assert.AreSame(sight, old.Equipment.Get(EquipSlot.Optic));
        }

        [Test]
        public void Muzzle_CanBePutOnAndTakenOffInTheRaid()
        {
            var can = ItemDefinition.CreateAttachment("t_can", EquipSlot.Muzzle, GunKinds.None, default, 0.5f);
            var worn = new Equipment();
            var pack = new GridInventory(4, 4);
            pack.Add(can, 1);
            Assert.AreEqual(RaidGearResult.Ok, RaidGear.Equip(worn, pack, new GridInventory(1, 1), pack.Entries[0]));
            Assert.AreSame(can, worn.Get(EquipSlot.Muzzle));
            Assert.AreEqual(RaidGearResult.Ok, RaidGear.TakeOff(worn, pack, new GridInventory(1, 1), EquipSlot.Muzzle));
            Assert.IsNull(worn.Get(EquipSlot.Muzzle));
            Assert.AreEqual(1, pack.Entries.Count);
        }

        [TestCase(105f, 775f)]
        [TestCase(105f, 760f)]
        [TestCase(88f, 760f)]
        [TestCase(105f, 1024f)]
        public void SevenPiecesOfGear_FitAboveEachOther(float cell, float height)
        {
            float size = InventoryWindow.GearSize(cell, height, InventoryWindow.HeadHeight);
            Assert.AreEqual(7, InventoryWindow.GearCount);
            Assert.GreaterOrEqual(size, 76f, "too small for a thumb");
            Assert.LessOrEqual(InventoryWindow.HeadHeight + 7f * (size + 6f) + 40f, height - 14f + 0.5f);
        }

        // ---------- the plan ----------

        static GadgetPlan.Throwable Plan(string id) => GadgetPlan.Throwables.Single(t => t.Item.Id == id);
        static GadgetPlan.Attachment Attachment(string id) => GadgetPlan.Attachments.Single(a => a.Item.Id == id);

        [Test]
        public void EveryItem_CanBeHad_AndIsPricedSensibly()
        {
            string[] ids = GadgetPlan.Items.Select(i => i.Id).ToArray();
            Assert.AreEqual(ids.Length, ids.Distinct().Count());
            foreach (EconomyContent.Item item in GadgetPlan.Items)
            {
                bool sold = GadgetPlan.Shelves.Any(s => s.item == item.Id);
                Assert.IsTrue(ForgeRecipes.All.Any(r => r.Output == item.Id), item.Id + " has no recipe");
                Assert.AreEqual(item.Buy > 0, sold, item.Id + ": on a shelf exactly when it has a price");
                Assert.IsTrue(item.Rarity > Rarity.Common || sold, item.Id + ": the loot tiers hold nothing common");
                if (item.Buy > 0)
                    Assert.GreaterOrEqual(item.Buy, item.Sell * 3, item.Id);
                Assert.IsNotEmpty(item.About);
                Assert.IsFalse(EconomyContent.Planned.Any(p => p.id == item.Id), item.Id + " is no longer planned");
            }
            foreach (var (table, id, percent) in GadgetPlan.Loot)
            {
                CollectionAssert.Contains(ids, id);
                Assert.That(percent, Is.InRange(1, 5), table);
            }
        }

        [Test]
        public void Recipes_CostMoreThanTheResultSellsFor_AndLessThanItsPrice()
        {
            var worth = new Dictionary<string, (int sell, int buy)> { { "scrap", (2, 6) }, { "cloth", (3, 9) }, { "metal", (5, 15) }, { "electronics", (12, 40) },
                { "nv_tube", (240, 240) }, { "optic_lens", (58, 58) } };
            foreach (EconomyContent.Item item in GadgetPlan.Items)
            {
                ForgeRecipes.Recipe recipe = ForgeRecipes.All.Single(r => r.Output == item.Id);
                int low = recipe.Coins + recipe.Parts.Sum(p => p.count * worth[p.id].sell);
                Assert.GreaterOrEqual(low, item.Sell * recipe.Count, item.Id + " makes money out of nothing");
                if (item.Buy > 0)
                    Assert.Less(low, item.Buy * recipe.Count, item.Id + ": nobody would make it");
                // like LootLevelTests.Forge_IsTheCheapWayToGoodGear, before the assets exist
                if (item.Buy > 0 && item.Category == ItemCategory.Equipment && item.Rarity >= Rarity.Rare)
                    Assert.LessOrEqual(recipe.Coins + recipe.Parts.Sum(p => p.count * worth[p.id].buy), item.Buy * 0.8f, item.Id);
            }
        }

        [Test]
        public void EveryThrowable_HasItsOwnLabelAndText()
        {
            var labels = new HashSet<string> { "Blast", "Fire", "Shock" };
            foreach (GadgetPlan.Throwable t in GadgetPlan.Throwables)
            {
                GrenadeDefinition g = GrenadeDefinition.CreateRuntime(t.Kind, t.Damage, t.Radius, t.Effect, t.Noise);
                Assert.IsTrue(g.IsSpecial, t.Item.Id);
                Assert.IsTrue(labels.Add(GrenadeSelection.LabelOf(g)), t.Item.Id);
                Assert.IsNotEmpty(WindowParts.GadgetText(g));
                Assert.GreaterOrEqual(t.Fuse, t.Flight, t.Item.Id);
            }
        }

        [Test]
        public void Assets_AreBuiltFromThePlan()
        {
            ItemCatalog catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            if (!catalog.TryGet("smoke_grenade", out ItemDefinition _))
                Assert.Ignore("run Dustline > Build Gadgets first");
            foreach (GadgetPlan.Throwable t in GadgetPlan.Throwables)
            {
                Assert.IsTrue(catalog.TryGet(t.Item.Id, out ItemDefinition item), t.Item.Id);
                Assert.IsNotNull(item.Icon, t.Item.Id);
                Assert.IsNotNull(item.WorldModel, t.Item.Id);
                Assert.AreEqual(t.Kind, item.Grenade.Kind, t.Item.Id);
                Assert.AreEqual(t.Radius, item.Grenade.Radius, 0.001f, t.Item.Id);
                Assert.AreEqual(t.Effect, item.Grenade.EffectSeconds, 0.001f, t.Item.Id);
            }
            foreach (GadgetPlan.Attachment a in GadgetPlan.Attachments)
            {
                Assert.IsTrue(catalog.TryGet(a.Item.Id, out ItemDefinition item), a.Item.Id);
                Assert.IsNotNull(item.Icon, a.Item.Id);
                Assert.AreEqual(a.Slot, item.EquipSlot, a.Item.Id);
                Assert.AreEqual(a.Fits, item.Fits, a.Item.Id);
                Assert.AreEqual(a.Suppression, item.Suppression, 0.001f, a.Item.Id);
                if (a.Slot == EquipSlot.Muzzle)
                    Assert.IsTrue(item.WorldModel.GetComponentsInChildren<Transform>(true).Any(x => x.name == "MuzzlePoint"), a.Item.Id);
            }
        }

        [Test]
        public void Thermal_ShowsNothingByDay()
        {
            Assert.AreEqual(0f, ThermalView.Strength(0f));
            Assert.AreEqual(1f, ThermalView.Strength(1f));
        }
    }
}
