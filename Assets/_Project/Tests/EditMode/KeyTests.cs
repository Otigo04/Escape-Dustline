using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // The locked rooms and their keys: nothing one needs lies behind a lock, every lock has a key that can be found, and no key
    // gets lost on the way home or in a save.
    public class KeyTests
    {
        static readonly string[] Maps = { "valeria", "suburbs", "fields", "industrial", "depot", "quarry", "harbor", "oldtown", "forest", "mine", "checkpoint" };

        readonly List<Object> made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (Object o in made)
                Object.DestroyImmediate(o);
            made.Clear();
        }

        ItemDefinition Item(string id, ItemCategory category, Rarity rarity = Rarity.Common, int stack = 1)
        {
            var item = ItemDefinition.CreateRuntime(id, category, rarity, stack, id: id, sellValue: 5);
            made.Add(item);
            return item;
        }

        ItemDefinition Key(Rarity rarity = Rarity.Common, string id = "valeria_store_key") => Item(id, ItemCategory.Key, rarity);

        // ----- the plan -----

        [Test]
        public void EveryMap_HasTwoToFourLockedRooms_WithOneKeyEach([ValueSource(nameof(Maps))] string map)
        {
            Assert.That(KeyPlan.On(map).Count(), Is.InRange(2, 4));
        }

        [Test]
        public void Keys_AreUnique_AndSayWhatTheyOpen()
        {
            CollectionAssert.AllItemsAreUnique(KeyPlan.Rooms.Select(r => r.Key));
            CollectionAssert.AllItemsAreUnique(KeyPlan.Rooms.Select(r => r.KeyName));
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                // Signal Mountain has no exits yet, so it is not in Maps: SignalHouseTests looks at its rooms
                CollectionAssert.Contains(Maps.Append(SignalPlan.MapId), room.Map, room.Key);
                string text = KeyPlan.Description(room);
                StringAssert.Contains(RaidMaps.Get(room.Map).Name, text);
                StringAssert.Contains(room.Place, text);
                Assert.IsTrue(room.IsHut == (room.Huts != null && room.Huts.Length > 1), room.Key + ": a hut needs a second place to stand");
            }
        }

        [Test]
        public void EveryKey_CanBeFoundOnItsMap()
        {
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                Assert.Greater(KeyPlan.Chance(room.Rarity), 0f, room.Key);
                Assert.IsTrue((room.Dealer == null) == (room.Buy == 0), room.Key);
                if (room.Buy > 0)
                    Assert.GreaterOrEqual(room.Buy, room.Sell * PriceRules.MinBuyToSell, room.Key);
                Assert.IsNotEmpty(KeyPlan.Strongboxes(room), room.Key);
            }
            // better keys are rarer
            for (Rarity r = Rarity.Common; r < Rarity.Legendary; r++)
                Assert.Greater(KeyPlan.Chance(r), KeyPlan.Chance(r + 1));
        }

        [Test]
        public void Holder_NeedsABoss_ForTheBossToCarryIt()
        {
            var random = new System.Random(4);
            var seen = new HashSet<KeyHolder>();
            for (int i = 0; i < 400; i++)
            {
                Assert.AreNotEqual(KeyHolder.Boss, KeyPlan.Holder(Rarity.Epic, false, random));
                Assert.AreNotEqual(KeyHolder.Boss, KeyPlan.Holder(Rarity.Uncommon, true, random));
                seen.Add(KeyPlan.Holder(Rarity.Epic, true, random));
            }
            Assert.AreEqual(3, seen.Count);
        }

        // Every quest that gives a key gives one that exists.
        [Test]
        public void QuestRewards_NameRealKeys()
        {
            var given = new HashSet<string>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Resources/Quests", "quests.*.json"))
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(file), "\"item\": \"(\\w+_key|\\w+_keycard)\""))
                    given.Add(m.Groups[1].Value);
            foreach (string id in given)
                Assert.IsNotNull(KeyPlan.Of(id), id);
            foreach (LockedRoom room in KeyPlan.Rooms)
                Assert.AreEqual(given.Contains(room.Key), room.FromQuest, room.Key);
        }

        // ----- where the rooms are -----

        static IEnumerable<LockPlace> Places(string map) => KeyPlan.On(map).SelectMany(LockPlan.Of);

        [Test]
        public void EveryRoom_HasItsHouse_AndDoorsInItsWalls([ValueSource(nameof(Maps))] string map)
        {
            foreach (LockedRoom room in KeyPlan.On(map))
            {
                List<LockPlace> places = LockPlan.Of(room);
                Assert.IsNotEmpty(places, room.Key);
                foreach (LockPlace place in places)
                {
                    Assert.IsNotEmpty(place.Doors, room.Key);
                    foreach (RoomDoor door in place.Doors)
                    {
                        Vector2 way = HouseRooms.ToWorld(Vector2.up, door.Yaw);
                        var into = new Vector3(way.x, 0f, way.y);
                        Assert.IsTrue(place.Contains(door.Position + into * 1.4f), $"{room.Key}: one step through the door is the room");
                        Assert.IsFalse(place.Contains(door.Position - into * 1.4f), $"{room.Key}: one step back is outside");
                        Assert.That(door.Width, Is.InRange(1f, 4f), room.Key);
                    }
                }
            }
        }

        static Vector3 Flat(Vector2 p) => new Vector3(p.x, 0f, p.y);

        static (IEnumerable<Vector3> exits, IEnumerable<Vector2> starts, IEnumerable<Vector3> bosses) PointsOf(string map)
        {
            switch (map)
            {
                case "valeria": return (ValeriaLayout.Exits.Select(e => e.Position), ValeriaLayout.PlayerStarts, ValeriaLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "suburbs": return (SuburbsLayout.Extractions.Select(e => e.Position), SuburbsLayout.PlayerStarts, SuburbsLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "fields": return (HarvestLayout.Exits.Select(e => e.Position), HarvestLayout.PlayerStarts, HarvestLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "industrial": return (IndustrialLayout.Exits.Select(e => Flat(e.At)), IndustrialLayout.PlayerStarts, IndustrialLayout.Squads.Where(s => s.Boss).Select(s => Flat(s.At)));
                case "depot": return (DepotLayout.Exits.Select(e => e.Position), DepotLayout.PlayerStarts, DepotLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "quarry": return (QuarryLayout.Exits.Select(QuarryLayout.ExitPosition), QuarryLayout.PlayerStarts, QuarryLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "harbor": return (HarborLayout.Exits.Select(e => e.Position), HarborLayout.PlayerStarts, HarborLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "oldtown": return (OldTownLayout.Exits.Select(OldTownLayout.ExitPosition), OldTownLayout.PlayerStarts, OldTownLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "forest": return (ForestLayout.Exits.Select(e => e.Position), ForestLayout.PlayerStarts, ForestLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
                case "mine": return MineTestLayout.Points();
                default: return (CheckpointLayout.Exits.Select(e => e.Position), CheckpointLayout.PlayerStarts, CheckpointLayout.Squads.Where(s => s.Boss).Select(s => s.Position));
            }
        }

        [Test]
        public void NoExit_NoStart_AndNoBoss_LiesBehindALock([ValueSource(nameof(Maps))] string map)
        {
            var (exits, starts, bosses) = PointsOf(map);
            Assert.IsNotEmpty(exits);
            foreach (LockPlace place in Places(map))
            {
                foreach (Vector3 p in exits.Concat(starts.Select(Flat)).Concat(bosses))
                    Assert.IsFalse(place.Contains(new Vector3(p.x, place.Centre.y, p.z), 1f), $"{map}: {p} in the room at {place.Centre}");
            }
        }

        [Test]
        public void NoReinforcement_ArrivesBehindALock([ValueSource(nameof(Maps))] string map)
        {
            foreach (LockPlace place in Places(map))
                foreach (Vector2 spot in RaidMaps.Get(map).ReinforcementSpots)
                    Assert.IsFalse(place.Contains(new Vector3(spot.x, place.Centre.y, spot.y), 1f), $"{map}: {spot} in the room at {place.Centre}");
        }

        [System.Serializable]
        sealed class PlaceFile
        {
            public List<PlaceData> places = new List<PlaceData>();
        }

        [System.Serializable]
        sealed class PlaceData
        {
            public string id = "", map = "", name = "";
            public float x, z, r;
        }

        [Test]
        public void NoQuestPlace_LiesBehindALock([ValueSource(nameof(Maps))] string map)
        {
            var file = JsonUtility.FromJson<PlaceFile>(File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json"));
            Assert.Greater(file.places.Count, 100);
            foreach (LockPlace place in Places(map))
                foreach (PlaceData p in file.places)
                    // the quest for the chapel shed hands out its key, and the chapel itself is enough to do it
                    if (p.map == map && p.id != "v_chapel_shed")
                        Assert.IsFalse(place.Contains(new Vector3(p.x, place.Centre.y, p.z), 0.5f), $"{p.id} in the room at {place.Centre}");
        }

        // The Quartermaster gives the key for her depot, so what lies in the shed has to count for her quest.
        [Test]
        public void TheChapelShed_CountsForTheChapelDepot()
        {
            var file = JsonUtility.FromJson<PlaceFile>(File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json"));
            PlaceData shed = file.places.Find(p => p.id == "v_chapel_shed");
            Vector3 hut = KeyPlan.Rooms.First(r => r.Key == "valeria_chapel_key").Huts[0];
            Assert.Less(Vector2.Distance(new Vector2(shed.x, shed.z), new Vector2(hut.x, hut.z)), 1f);
        }

        // A hut is one of ours: it stands in the open, away from every camp the raiders may put up.
        [Test]
        public void Huts_StandAwayFromTheCamps()
        {
            foreach (LockedRoom room in KeyPlan.Rooms.Where(r => r.IsHut))
                foreach (LockPlace place in LockPlan.Of(room))
                    foreach (CampPlan.Site site in CampPlan.Sites(room.Map))
                    {
                        float away = Vector2.Distance(new Vector2(site.At.x, site.At.z), new Vector2(place.Centre.x, place.Centre.z));
                        Assert.Greater(away, CampKits.Of(site.Size).Reach + 2.8f, $"{room.Key} at {place.Centre} and the camp {site.Id}");
                    }
        }

        // The pump or the campfire once stood where the hut goes, and the room stayed open for the whole raid.
        [Test]
        public void NothingUseful_IsSetDown_WhereAHutGoes()
        {
            foreach (LockedRoom room in KeyPlan.Rooms.Where(r => r.IsHut))
                foreach (Vector3 spot in room.Huts)
                {
                    var at = new Vector2(spot.x, spot.z);
                    Assert.IsTrue(LockPlan.KeptForHut(room.Map, at, 1f), room.Key);
                    Assert.IsFalse(LifePlan.Fits(room.Map, at + Vector2.right * 3f, 1f), room.Key);
                    Assert.IsFalse(LockPlan.KeptForHut(room.Map, at + Vector2.right * 60f, 1f) && room.Huts.Length == 1, room.Key);
                }
        }

        // ----- the door -----

        [Test]
        public void Unlock_TakesTheRingFirst_ThenBackpack_ThenSafe()
        {
            ItemDefinition key = Key();
            var ring = new KeyRing();
            var bag = new GridInventory(4, 3);
            var safe = new GridInventory(2, 1);
            Assert.AreEqual(KeyPlace.None, LockRules.Find(key.Id, ring, bag, safe));
            Assert.IsFalse(LockRules.Unlock(key.Id, ring, bag, safe));

            safe.Add(key, 1);
            Assert.AreEqual(KeyPlace.Safe, LockRules.Find(key.Id, ring, bag, safe));
            bag.Add(key, 1);
            Assert.AreEqual(KeyPlace.Backpack, LockRules.Find(key.Id, ring, bag, safe));

            // the first use hangs it on the ring
            Assert.IsTrue(LockRules.Unlock(key.Id, ring, bag, safe));
            Assert.AreEqual(0, bag.CountOf(key));
            Assert.AreEqual(1, safe.CountOf(key));
            Assert.AreEqual(KeyRing.UsesOf(Rarity.Common) - 1, ring.UsesLeft(key.Id));
            Assert.AreEqual(KeyPlace.Ring, LockRules.Find(key.Id, ring, bag, safe));
            Assert.IsTrue(LockRules.Unlock(key.Id, ring, bag, safe));
            Assert.AreEqual(1, safe.CountOf(key), "the one in the safe stays");
        }

        [Test]
        public void OnlyItsOwnKey_OpensADoor()
        {
            var bag = new GridInventory(4, 3);
            bag.Add(Key(id: "valeria_barn_key"), 1);
            // same id by accident, but no key
            bag.Add(Item("valeria_store_key", ItemCategory.Material), 1);
            Assert.AreEqual(KeyPlace.None, LockRules.Find("valeria_store_key", new KeyRing(), bag, null));
        }

        [Test]
        public void Prompt_NamesTheKey()
        {
            LockedRoom room = KeyPlan.Of("suburbs_pharmacy_key");
            Assert.AreEqual("Locked", LockRules.Title(room, KeyPlace.None));
            Assert.AreEqual("Needs Pharmacy Key", LockRules.Action(room, KeyPlace.None));
            Assert.AreEqual("Unlock", LockRules.Action(room, KeyPlace.Ring));
        }

        [Test]
        public void Near_IsFlat_AndOnTheSameFloor()
        {
            Assert.IsTrue(LockRules.Near(Vector3.zero, new Vector3(1.2f, 0.3f, 1.2f), LockRules.HintWithin));
            Assert.IsFalse(LockRules.Near(Vector3.zero, new Vector3(2f, 0f, 1f), LockRules.HintWithin));
            Assert.IsFalse(LockRules.Near(Vector3.zero, new Vector3(0f, 4f, 1f), LockRules.HintWithin));
            Assert.Greater(LockRules.BreakOffBeyond, LockRules.HintWithin);
        }

        // ----- the key ring -----

        [Test]
        public void Ring_CountsUses_AndTheLastOneBreaksTheKey()
        {
            ItemDefinition key = Key(Rarity.Legendary);
            var ring = new KeyRing();
            int changed = 0;
            ring.Changed += () => changed++;
            ring.Add(key);
            ring.Add(key);
            int uses = KeyRing.UsesOf(Rarity.Legendary) * 2;
            Assert.AreEqual(uses, ring.UsesLeft(key.Id), "a second key adds its uses");
            for (int i = 0; i < uses; i++)
                Assert.IsTrue(ring.Use(key.Id));
            Assert.IsFalse(ring.Use(key.Id));
            Assert.IsFalse(ring.Has(key.Id));
            Assert.AreEqual(0, ring.Keys.Count);
            Assert.AreEqual(2 + uses, changed);

            ring.Add(Item("metal", ItemCategory.Material));
            Assert.AreEqual(0, ring.Keys.Count);
        }

        [Test]
        public void BroughtHome_AKeyHangsOnTheRing_EvenWithAFullStorage()
        {
            ItemDefinition key = Key(), junk = Item("junk", ItemCategory.Barter);
            var state = new GameState(0, 0);
            while (state.StoreItem(junk, 1) == 0) { }
            Assert.IsTrue(state.CanStore(key, 1));
            Assert.AreEqual(0, state.StoreItem(key, 1));
            Assert.AreEqual(0, state.Storage.CountOf(key));
            Assert.AreEqual(KeyRing.UsesOf(Rarity.Common), state.Keys.UsesLeft(key.Id));
        }

        [Test]
        public void SafeAndBackpack_GiveTheirKeysToTheRing()
        {
            ItemDefinition key = Key(Rarity.Rare), other = Key(id: "valeria_barn_key"), junk = Item("junk", ItemCategory.Barter);
            var state = new GameState(0, 0);
            state.SafeBox.Add(key, 1);
            state.Backpack.Add(other, 1);
            state.Backpack.Add(junk, 1);
            Assert.AreEqual(2, state.HangUpKeys());
            Assert.IsTrue(state.Keys.Has(key.Id) && state.Keys.Has(other.Id));
            Assert.AreEqual(0, state.SafeBox.UsedSlots);
            Assert.AreEqual(1, state.Backpack.CountOf(junk));
        }

        [Test]
        public void Save_KeepsTheRing_AlsoKeysItDoesNotKnow()
        {
            ItemDefinition key = Key(Rarity.Epic);
            var state = new GameState(0, 0);
            state.StoreItem(key, 1);
            state.Keys.Use(key.Id);
            SaveData data = state.ToSaveData();
            data.keyRing.Add(new SavedKey { id = "key_of_a_later_version", uses = 4 });
            data.keyRing.Add(new SavedKey { id = "", uses = 4 });

            SaveData read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            GameState loaded = GameState.FromSaveData(read, null);
            Assert.AreEqual(KeyRing.UsesOf(Rarity.Epic) - 1, loaded.Keys.UsesLeft(key.Id));
            Assert.AreEqual(4, loaded.Keys.UsesLeft("key_of_a_later_version"));
            Assert.AreEqual(2, loaded.ToSaveData().keyRing.Count);
        }

        [Test]
        public void OldSave_WithoutARing_Loads()
        {
            SaveData data = SaveData.CreateEmpty();
            data.keyRing = null;
            Assert.AreEqual(0, GameState.FromSaveData(data, null).Keys.Keys.Count);
        }

        // ----- loot -----

        [Test]
        public void Loot_NeverSwallowsAKey_AndALockedRoomGivesMore()
        {
            ItemDefinition key = Key(Rarity.Legendary), gun = Item("gun", ItemCategory.Equipment, Rarity.Rare), metal = Item("metal", ItemCategory.Material, stack: 50);
            var table = LootTable.CreateRuntime(new[] { new LootEntry { item = metal, weight = 1f, minCount = 1, maxCount = 2 } }, 1, 1);
            made.Add(table);
            int crate = 0, locked = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                foreach (LootSource source in new[] { LootSource.Crate, LootSource.Body, LootSource.Boss, LootSource.Locked })
                {
                    var rolled = new List<ItemStack> { new ItemStack(key, 1), new ItemStack(gun, 1) };
                    LootLevels.Apply(rolled, LootLevels.Get(3), source, 0, table, new System.Random(seed));
                    Assert.IsTrue(rolled.Any(s => s.Item == key), source.ToString());
                    int guns = rolled.Count(s => s.Item == gun);
                    if (source == LootSource.Crate)
                        crate += guns;
                    else if (source == LootSource.Locked)
                        locked += guns;
                }
            }
            Assert.Greater(locked, crate * 1.5f);
        }

        [Test]
        public void ALockedRoom_GivesNothingTheMapDoesNotHave()
        {
            ItemDefinition gun = Item("gun", ItemCategory.Equipment, Rarity.Legendary);
            for (int seed = 0; seed < 200; seed++)
            {
                var rolled = new List<ItemStack> { new ItemStack(gun, 1) };
                LootLevels.Apply(rolled, LootLevels.Get(1), LootSource.Locked, 0, null, new System.Random(seed));
                Assert.IsEmpty(rolled);
            }
        }

        // Every key is worth its use: one sure piece the crates of the map seldom have, and never better than the map may give.
        [Test]
        public void EveryLockedRoom_HoldsAPrizeThatFitsItsMap()
        {
            KeyContent content = KeyContent.Load();
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                RaidMap map = RaidMaps.Get(room.Map);
                LootLevel level = LootLevels.For(map);
                Rarity rarity = KeyPlan.Prize(room);
                Assert.GreaterOrEqual(rarity, Rarity.Rare, room.Key);
                Assert.IsTrue(level.Allows(rarity), room.Key);
                if (map.UnlockLevel < 14)
                    Assert.Less(rarity, Rarity.Epic, room.Key + ": no epic prize before level 14");
                else if (room.Rarity >= Rarity.Epic)
                    Assert.AreEqual(Rarity.Epic, rarity, room.Key);

                var seen = new HashSet<string>();
                for (int i = 0; i <= 200; i++)
                {
                    ItemDefinition prize = KeyPlan.PickPrize(room, content.tiers, i / 200f);
                    Assert.IsNotNull(prize, room.Key);
                    Assert.AreEqual(rarity, prize.Rarity, room.Key);
                    Assert.IsTrue(LootLevels.Graded(prize), prize.Id);
                    if (room.Rarity == Rarity.Common)
                        Assert.IsFalse(prize.IsEquipment, room.Key + ": " + prize.Id);
                    seen.Add(prize.Id);
                }
                Assert.Greater(seen.Count, 5, room.Key + " always holds the same");
            }
        }

        [Test]
        public void ARarerKey_NeverHasAWorsePrize([ValueSource(nameof(Maps))] string map)
        {
            foreach (LockedRoom a in KeyPlan.On(map))
                foreach (LockedRoom b in KeyPlan.On(map).Where(r => r.Rarity > a.Rarity))
                    Assert.GreaterOrEqual(KeyPlan.Prize(b), KeyPlan.Prize(a), b.Key);
        }

        // ----- what Dustline > Build Keys wrote -----

        [Test]
        public void EveryKey_IsBuilt_WithItsIcon()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/_Project/Resources/ItemCatalog.asset");
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                Assert.IsTrue(catalog.TryGet(room.Key, out ItemDefinition item), room.Key + " is missing, run Dustline > Build Keys");
                Assert.AreEqual(ItemCategory.Key, item.Category, room.Key);
                Assert.AreEqual(room.Rarity, item.Rarity, room.Key);
                Assert.IsNotNull(item.Icon, room.Key);
                Assert.AreEqual(room.Key, item.Icon.name.Replace("_0", ""), room.Key);
                Assert.AreEqual(KeyPlan.Description(room), item.Description, room.Key);
            }
        }

        [Test]
        public void Content_HasEveryStrongbox()
        {
            KeyContent content = KeyContent.Load();
            Assert.IsNotNull(content, "run Dustline > Build Keys");
            foreach (LockedRoom room in KeyPlan.Rooms)
            {
                Assert.IsNotNull(content.Tier(KeyPlan.Tier(room)), room.Key);
                foreach (string kind in KeyPlan.Strongboxes(room))
                    Assert.IsNotNull(content.Container(kind).GetComponent<LootContainer>(), kind);
            }
        }
    }
}
