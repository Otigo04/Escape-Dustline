using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Mail;
using Dustline.Mastery;
using Dustline.Profile;
using Dustline.Save;
using Dustline.Store;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What is in the bundles, how it reaches the player, the Founder skin, and the pages of the Camp Shop.
    public class StoreBundleTests
    {
        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");
        static CosmeticCatalog Cosmetics => Resources.Load<CosmeticCatalog>("CosmeticCatalog");
        static StoreBundle Founder => StoreBundles.Founder;

        static GameState NewGame() => GameState.CreateNew(null, Items, Cosmetics);

        static GameState Reloaded(GameState state) =>
            GameState.FromSaveData(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state.ToSaveData())), Items, null, null, Cosmetics);

        static ItemDefinition Item(string id)
        {
            Assert.IsTrue(Items.TryGet(id, out ItemDefinition item), id);
            return item;
        }

        [Test]
        public void Contents_ExistInTheGame()
        {
            foreach (StoreBundle bundle in StoreBundles.All)
            {
                foreach (BundlePart part in bundle.Items)
                {
                    Item(part.Id);
                    Assert.Greater(part.Count, 0, part.Id);
                }
                foreach (BundlePart crate in bundle.Crates)
                    Assert.IsNotNull(Crates.Get(crate.Id), crate.Id);
                foreach (string id in bundle.Outfit)
                {
                    Assert.IsTrue(Cosmetics.TryGet(id, out CosmeticDefinition piece), id);
                    Assert.IsTrue(piece.StoreOnly, id);
                    Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + id), id);
                }
                if (bundle.Skin != null)
                    Assert.IsTrue(WeaponSkins.IsBought(WeaponSkins.Find(bundle.Skin)));
                Assert.IsNotNull(Resources.Load<Sprite>("Icons/" + bundle.Icon), bundle.Icon);
                Assert.AreEqual(bundle.HasPermanent, bundle.OneTime, $"{bundle.Name}: only one-time offers can be restored");
            }
        }

        // Legendary gear comes from crates and the late maps.
        [Test]
        public void Gear_IsEpicAtMostInTheFounderBundle_AndRareInTheOthers()
        {
            foreach (StoreBundle bundle in StoreBundles.All)
                foreach (BundlePart part in bundle.Items)
                    if (Item(part.Id).IsEquipment)
                        Assert.LessOrEqual((int)Item(part.Id).Rarity, (int)(bundle == Founder ? Rarity.Epic : Rarity.Rare), $"{bundle.Name}: {part.Id}");
        }

        [Test]
        public void Founder_HasAnEpicKit_WithRoundsForItsWeapons()
        {
            ItemDefinition[] kit = Founder.Items.Select(p => Item(p.Id)).ToArray();
            foreach (EquipSlot slot in new[] { EquipSlot.Weapon, EquipSlot.Head, EquipSlot.Body, EquipSlot.Backpack })
                Assert.IsTrue(kit.Any(i => i.EquipSlot == slot && i.Rarity == Rarity.Epic), slot.ToString());
            foreach (ItemDefinition weapon in kit.Where(i => i.Weapon != null))
                Assert.IsTrue(kit.Any(i => i.Category == ItemCategory.Ammo && i.AmmoType == weapon.Weapon.AmmoType), weapon.Id);
        }

        [Test]
        public void EveryLetter_FitsIntoAnEmptyStorage()
        {
            foreach (StoreBundle bundle in StoreBundles.All)
                foreach (BundleParcel parcel in bundle.Parcels)
                {
                    var rewards = new Pass.GameStateRewards(NewGame());
                    Assert.IsTrue(rewards.CanFit(parcel.Items.Select(p => new Pass.PassReward { kind = "ITEM", id = p.Id, count = p.Count })), parcel.Subject);
                }
        }

        [Test]
        public void Founder_IsHandedOutOnce_AndSurvivesTheSave()
        {
            GameState state = NewGame();
            int crystals = state.Wallet.Crystals;
            StoreGoods.Book(state, "t1", Founder);
            StoreGoods.Book(state, "t1", Founder);
            StoreGoods.Book(state, "t2", Founder);

            state = Reloaded(state);
            Assert.AreEqual(crystals + Founder.Crystals, state.Wallet.Crystals);
            Assert.AreEqual(1, state.StoreSave.purchases.Count);
            Assert.AreEqual(Founder.Parcels.Length, state.MailSave.inbox.Count);
            Assert.AreEqual(Founder.Crates[0].Count, state.StoreSave.Crates(Founder.Crates[0].Id));
            Assert.AreEqual(1, state.QuestsSave.titles.Count(t => t == "Founder"));
            foreach (string id in Founder.Outfit)
            {
                Cosmetics.TryGet(id, out CosmeticDefinition piece);
                Assert.IsTrue(state.Wardrobe.Owns(piece), id);
            }
            Assert.IsTrue(state.StoreSave.OwnsSkin(StoreBundles.FounderSkin));
        }

        [Test]
        public void Founder_Restored_BringsBackOnlyThePermanentThings()
        {
            GameState state = NewGame();
            int crystals = state.Wallet.Crystals;
            StoreGoods.Book(state, "t1", Founder, true);
            Assert.IsTrue(state.StoreSave.OwnsSkin(StoreBundles.FounderSkin));
            Assert.IsTrue(state.Wardrobe.OwnedIds.Contains("founder_hat"));
            Assert.AreEqual(crystals, state.Wallet.Crystals);
            Assert.AreEqual(0, state.MailSave.inbox.Count);
            Assert.AreEqual(0, state.StoreSave.crates.Count);
        }

        [Test]
        public void OtherBundles_CanBeBoughtAgain()
        {
            StoreBundle starter = StoreBundles.All.First(b => !b.Limited);
            GameState state = NewGame();
            StoreGoods.Book(state, "t1", starter);
            StoreGoods.Book(state, "t2", starter);
            Assert.AreEqual(2 * starter.Parcels.Length, state.MailSave.inbox.Count);
        }

        [Test]
        public void FullStorage_LosesNothing()
        {
            GameState state = NewGame();
            ItemDefinition scrap = Item("scrap");
            state.StoreItem(scrap, 100000);
            StoreGoods.Book(state, "t1", Founder);
            Mailbox box = new Mailbox(state.MailSave, new Pass.GameStateRewards(state, Items, Cosmetics), () => 4000000000L);
            MailMessage letter = box.Letters.Find(m => m.attachments.Exists(a => a.id == "battle_rifle"));
            Assert.AreEqual(MailResult.StorageFull, box.Claim(letter.id));
            Assert.AreEqual(MailResult.GiftWaiting, box.Delete(letter.id));

            state.TakeOwned(scrap, 100000);
            Assert.AreEqual(MailResult.Ok, box.Claim(letter.id));
            Assert.AreEqual(1, state.Owned.Count(Item("battle_rifle")));
        }

        // Better than the crystal pack for its price, but only because nobody can buy it twice.
        [Test]
        public void StarterBundle_Gives350CrystalsOnce_LessThanTheSmallestPack()
        {
            StoreBundle starter = System.Array.Find(StoreBundles.All, b => b.Name == "Starter Bundle");
            Assert.AreEqual(350, starter.Crystals);
            Assert.IsTrue(starter.OncePerSave);
            Assert.Less(starter.Crystals, CrystalPacks.All[0].CrystalTotal);
        }

        // Decided by Orhan (24.12.2026): the crystals of the pack for the same price, the supplies come on top.
        [Test]
        public void RaiderSupply_GivesAsManyCrystalsAsThePackForItsPrice()
        {
            StoreBundle raider = System.Array.Find(StoreBundles.All, b => b.Name == "Raider Supply");
            Assert.AreEqual(500, raider.Crystals);
            Assert.IsTrue(raider.OncePerSave, "else nobody would buy the pack");
            Assert.AreEqual(CrystalPacks.All[0].CrystalTotal, raider.Crystals);
        }

        [Test]
        public void PaidCrate_IsUsedBeforeCrystals()
        {
            GameState state = NewGame();
            state.Wallet.TrySpend(Currency.Crystals, state.Wallet.Crystals);
            CrateType crate = Crates.Get("outfit");
            Assert.IsFalse(Crates.CanOpen(crate, state));
            state.StoreSave.AddCrates("outfit", 1);
            Assert.IsNotNull(Crates.Open(crate, state, Items, Cosmetics, new System.Random(1)));
            Assert.IsNull(Crates.Open(crate, state, Items, Cosmetics, new System.Random(1)));
        }

        // With a full storage nothing of a paid crate shrinks into a few coins.
        [Test]
        public void Crate_WithoutRoom_SendsItsItemsByMail()
        {
            GameState state = NewGame();
            state.StoreItem(Item("scrap"), 100000);
            state.Wallet.Add(Currency.Crystals, 100000);
            CrateType crate = Crates.Get("armory");
            List<CrateReward> rewards = Crates.Open(crate, state, Items, Cosmetics, new System.Random(3));
            var sent = state.MailSave.inbox.SelectMany(m => m.attachments).ToList();
            foreach (CrateReward reward in rewards.Where(r => r.Drop.Kind == CrateRewardKind.Item))
                Assert.IsTrue(sent.Exists(a => a.id == reward.Drop.Id && a.count <= reward.Count), reward.Drop.Id);
            Assert.AreEqual(rewards.Count, sent.Count);
        }

        [Test]
        public void StoreOutfit_IsNeitherFreeNorForSale()
        {
            GameState state = NewGame();
            state.Wallet.Add(Currency.Coins, 100000);
            Cosmetics.TryGet("founder_jacket", out CosmeticDefinition jacket);
            Assert.IsFalse(state.Wardrobe.Owns(jacket));
            Assert.AreEqual(WardrobeResult.Unknown, state.Wardrobe.Buy(jacket, state.Wallet));
        }

        [Test]
        public void ShownOdds_AreTheOnesThatAreDrawn()
        {
            const int draws = 40000;
            foreach (CrateType crate in Crates.All)
            {
                var random = new System.Random(7);
                var counts = new Dictionary<CrateDrop, int>();
                for (int i = 0; i < draws; i++)
                {
                    CrateDrop drop = Crates.Pick(crate, random, crate.Guaranteed).Drop;
                    counts[drop] = counts.TryGetValue(drop, out int n) ? n + 1 : 1;
                }
                var odds = CrateOdds.PerReward(crate, crate.Guaranteed);
                Assert.AreEqual(1f, odds.Sum(o => o.chance), 0.001f, crate.Id);
                foreach (var (drop, chance) in odds)
                    Assert.AreEqual(chance, (counts.TryGetValue(drop, out int n) ? n : 0) / (float)draws, 0.015f, $"{crate.Id} {drop.Id}");
            }
        }

        // ----- the skin -----

        [Test]
        public void FounderSkin_NeedsThePurchase_NotMastery_AndFitsEveryWeapon()
        {
            GameState state = NewGame();
            WeaponSkin skin = WeaponSkins.Find(StoreBundles.FounderSkin);
            ItemDefinition pistol = Item("scrap_pistol");
            Assert.IsFalse(WeaponMastery.Wear(state, pistol, skin));
            Assert.IsFalse(WeaponMastery.WearOnAll(state, skin));

            StoreGoods.Book(state, "t1", Founder);
            Assert.IsNull(WeaponMastery.SkinOf(state, pistol), "bought does not mean worn");
            Assert.IsTrue(WeaponMastery.WearOnAll(state, skin));
            state = Reloaded(state);
            foreach (ItemDefinition weapon in Items.Items)
                if (weapon != null && weapon.Weapon != null)
                    Assert.AreSame(skin, WeaponMastery.SkinOf(state, weapon), weapon.Id);
        }

        [Test]
        public void FounderSkin_OnAll_StillLeavesAChoicePerWeapon()
        {
            GameState state = NewGame();
            StoreGoods.Book(state, "t1", Founder);
            WeaponSkin skin = WeaponSkins.Find(StoreBundles.FounderSkin);
            ItemDefinition pistol = Item("scrap_pistol"), smg = Item("rattler_smg");
            WeaponMastery.Wear(state, pistol, null);
            WeaponMastery.WearOnAll(state, skin);
            Assert.AreSame(skin, WeaponMastery.SkinOf(state, pistol), "on all replaces older choices");
            Assert.IsTrue(WeaponMastery.OnAll(state, skin));

            WeaponMastery.Wear(state, pistol, null);
            Assert.IsNull(WeaponMastery.SkinOf(state, pistol));
            Assert.AreSame(skin, WeaponMastery.SkinOf(state, smg));
            Assert.IsFalse(WeaponMastery.OnAll(state, skin));

            WeaponMastery.WearOnAll(state, null);
            Assert.IsNull(WeaponMastery.SkinOf(state, smg));
        }

        [Test]
        public void FounderSkin_WithoutThePurchase_IsNotShown()
        {
            GameState state = NewGame();
            state.MasterySave.everySkin = StoreBundles.FounderSkin;
            Assert.IsNull(WeaponMastery.SkinOf(state, Item("scrap_pistol")));
        }

        // ----- save -----

        [Test]
        public void OldSave_LoadsWithoutPurchases()
        {
            SaveData old = NewGame().ToSaveData();
            old.store = null;
            Assert.AreEqual(0, GameState.FromSaveData(old, Items, null, null, Cosmetics).StoreSave.purchases.Count);
            old.store = new SavedStore { purchases = null, skins = null, crates = null };
            Assert.AreEqual(0, GameState.FromSaveData(old, Items, null, null, Cosmetics).StoreSave.Crates("outfit"));
        }

        [Test]
        public void SaveNow_IsOnlyTrue_WhenTheFileIsWritten()
        {
            string folder = Path.Combine(Path.GetTempPath(), "dustline-store-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                GameState state = NewGame();
                GameSession.Use(state);
                Assert.IsFalse(GameSession.SaveNow(), "no save file");

                var disk = new SaveService(folder);
                GameSession.Use(state, disk);
                StoreGoods.Book(state, "t1", CrystalPacks.All[0]);
                GameSession.Hold(true);
                Assert.IsFalse(GameSession.SaveNow(), "during a raid");
                GameSession.Hold(false);
                Assert.IsTrue(GameSession.SaveNow());
                SaveData written = disk.Load(out _);
                Assert.AreEqual(state.Wallet.Crystals, written.crystals);
                Assert.IsTrue(written.store.Knows("t1"));
            }
            finally
            {
                GameSession.Reset();
                Directory.Delete(folder, true);
            }
        }

        // ----- the window -----

        [Test]
        public void CampShop_HasThreeCategories_WithTheirPages()
        {
            CollectionAssert.AreEqual(new[] { "Build", "Shop", "Trading" }, Enum.GetNames(typeof(ShopCategory)));
            CollectionAssert.AreEqual(new[] { ShopTab.Buildings, ShopTab.Defense, ShopTab.Decorations }, ShopWindow.PagesOf(ShopCategory.Build));
            CollectionAssert.AreEqual(new[] { ShopTab.Bundles, ShopTab.Crystals, ShopTab.Crates }, ShopWindow.PagesOf(ShopCategory.Shop));
            CollectionAssert.AreEqual(new[] { ShopTab.Trading }, ShopWindow.PagesOf(ShopCategory.Trading));
        }
    }
}
