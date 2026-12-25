using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.Trading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Can every bundled quest be done when it is offered? Maps open by level, goods have to drop on an open map or be sold
    // by a trader, and no reward is worth more than the work.
    public class QuestContentTests
    {
        QuestPack pack;
        ItemCatalog items;
        // item id -> lowest player level at which it can be found or bought
        Dictionary<string, int> obtainable;

        [OneTimeSetUp]
        public void Load()
        {
            var packs = new List<QuestPack>();
            var errors = new List<string>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Resources/Quests", "*.json"))
                packs.Add(QuestPack.Parse(File.ReadAllText(file), errors));
            Assert.IsEmpty(errors);
            pack = QuestPack.Merge(packs);
            Assert.AreEqual(packs.Sum(p => p.quests.Count), pack.quests.Count, "a quest id comes twice");
            items = Resources.Load<ItemCatalog>("ItemCatalog");
            obtainable = Obtainable();
        }

        internal static List<(string kind, Vector2 at)> FieldsContainers() => ContainersOf("HarvestLayout");

        internal static List<(string kind, Vector2 at)> DepotContainers() => ContainersOf("DepotLayout");

        internal static List<(string kind, Vector2 at)> ForestContainers() => ContainersOf("ForestLayout");

        internal static List<(string kind, Vector2 at)> QuarryContainers() => ContainersOf("QuarryLayout");

        internal static List<(string kind, Vector2 at)> OldTownContainers() => ContainersOf("OldTownLayout");

        internal static List<(string kind, Vector2 at)> CheckpointContainers() => ContainersOf("CheckpointLayout");

        internal static List<(string kind, Vector2 at)> HarborContainers() => ContainersOf("HarborLayout");

        internal static List<(string kind, Vector2 at)> MineContainers() => ContainersOf("MineLayout");

        // Kind and place of the containers of a map that are there in every raid. Read by name, so the quests do not care
        // how the layout writes them down (Model or Kind, X and Z or At).
        static List<(string kind, Vector2 at)> ContainersOf(string layout)
        {
            var list = new List<(string, Vector2)>();
            Type type = typeof(RaidMaps).Assembly.GetType("Dustline.Raid." + layout);
            Assert.IsNotNull(type, layout);
            var spots = (type.GetField("Containers")?.GetValue(null) ?? type.GetProperty("Containers")?.GetValue(null)) as System.Collections.IEnumerable;
            Assert.IsNotNull(spots, layout + ".Containers");
            foreach (object spot in spots)
            {
                object Get(string name) => spot.GetType().GetField(name)?.GetValue(spot);
                if (!string.IsNullOrEmpty(Get("Variant") as string))
                    continue;
                Vector2 at = Get("At") is Vector2 v ? v : new Vector2((float)Get("X"), (float)Get("Z"));
                list.Add(((Get("Model") ?? Get("Kind")) as string, at));
            }
            return list;
        }

        static RaidMap Map(string id) => Array.Find(RaidMaps.All, m => m.Id == id);

        static IEnumerable<QuestObjective> All(QuestDef q) => q.objectives.Concat(q.choices.SelectMany(c => c.objectives));

        // The player level a trader rank asks for.
        static int LevelOfRank(string trader, int rank)
        {
            TraderRank data = Resources.Load<HubConfig>("HubConfig").StockFor(trader).Ranks[rank - 1];
            return data.minLevel > 0 ? data.minLevel : TraderLevelGates.For(trader, rank);
        }

        // The lowest level at which the quest can be offered: its own, the rank of its trader, the quests before it.
        int OfferedAt(QuestDef q)
        {
            int level = Math.Max(1, q.level);
            if (!q.IsStory)
                level = Math.Max(level, LevelOfRank(q.giver, q.Rank));
            foreach (string before in q.after)
                level = Math.Max(level, OfferedAt(pack.Find(before)));
            return level;
        }

        Dictionary<string, int> Obtainable()
        {
            var levels = new Dictionary<string, int>();
            void Add(ItemDefinition item, int level)
            {
                if (item != null && (!levels.TryGetValue(item.Id, out int had) || level < had))
                    levels[item.Id] = level;
            }

            void Drops(string map, IEnumerable<string> kinds)
            {
                foreach (string kind in kinds.Distinct())
                {
                    var box = AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"Assets/_Project/ScriptableObjects/Containers/Container_{kind}.asset");
                    Assert.IsNotNull(box, $"{map}: container {kind}");
                    if (box.Table != null)
                        foreach (LootEntry e in box.Table.Entries)
                            if (e.weight > 0f)
                                Add(e.item, Map(map).UnlockLevel);
                    foreach (LootEntry e in box.Guaranteed)
                        Add(e.item, Map(map).UnlockLevel);
                }
            }

            Drops("valeria", ValeriaLayout.Containers.Where(c => c.Variant == null).Select(c => c.Model));
            Drops("suburbs", SuburbsLayout.Containers.Where(c => c.Variant == null).Select(c => c.Model));
            Drops("fields", FieldsContainers().Select(c => c.kind));
            Drops("depot", DepotContainers().Select(c => c.kind));
            Drops("forest", ForestContainers().Select(c => c.kind));
            Drops("quarry", QuarryContainers().Select(c => c.kind));
            Drops("oldtown", OldTownContainers().Select(c => c.kind));
            Drops("checkpoint", CheckpointContainers().Select(c => c.kind));
            Drops("harbor", HarborContainers().Select(c => c.kind));
            Drops("mine", MineContainers().Select(c => c.kind));
            Drops("industrial", IndustrialLayout.Containers.Where(c => string.IsNullOrEmpty(c.Variant)).Select(c => c.Kind));

            var config = Resources.Load<HubConfig>("HubConfig");
            foreach (Dealer dealer in Dealers.All)
                foreach (TradeOffer offer in config.StockFor(dealer.StockId).Offers())
                    Add(offer.Item, LevelOfRank(dealer.StockId, Math.Max(1, offer.RequiredLevel)));
            return levels;
        }

        [Test]
        public void NoQuestIsOffered_BeforeItsMapIsOpen_AndOnlyPlayableMapsAreUsed()
        {
            foreach (QuestDef q in pack.quests)
            {
                foreach (string id in q.maps)
                {
                    RaidMap map = Map(id);
                    Assert.IsNotNull(map, $"{q.id}: map {id}");
                    Assert.IsTrue(map.Available, $"{q.id}: {id} has no scene yet");
                    // in the quest itself, so it also holds for saves with a high trader rank
                    Assert.GreaterOrEqual(Math.Max(1, q.level), map.UnlockLevel, $"{q.id}: {id} opens at level {map.UnlockLevel}");
                }

                foreach (QuestObjective o in All(q))
                {
                    foreach (string id in o.maps)
                        Assert.IsTrue(Map(id) != null && Map(id).Available, $"{q.id}: {id} has no scene yet");
                    // any one of the maps is enough
                    if (o.maps.Count > 0)
                        Assert.GreaterOrEqual(OfferedAt(q), o.maps.Min(id => Map(id).UnlockLevel), $"{q.id}: no map of {o.kind} is open");
                    foreach (string id in o.places.Append(o.place).Where(p => !string.IsNullOrEmpty(p)))
                        Assert.GreaterOrEqual(OfferedAt(q), Map(pack.Place(id).map).UnlockLevel, $"{q.id}: place {id}");
                }
            }
        }

        [Test]
        public void EveryAskedItem_CanBeFoundOrBought_WhenTheQuestIsOffered()
        {
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q))
                {
                    var asked = o.cond.Select(QuestKinds.ConditionItem).Where(id => id != null).ToList();
                    bool goods = o.kind == QuestKinds.HandIn || o.kind == QuestKinds.Use || o.kind == QuestKinds.Place || o.kind == QuestKinds.Deliver;
                    if (goods && !q.issue.Exists(give => give.item == o.item))
                        asked.Add(o.item);
                    foreach (string id in asked)
                    {
                        Assert.IsTrue(items.TryGet(id, out _), $"{q.id}: {id} is not in the game");
                        Assert.IsTrue(obtainable.TryGetValue(id, out int level), $"{q.id}: {id} neither drops nor is sold");
                        Assert.LessOrEqual(level, OfferedAt(q), $"{q.id}: {id} comes at level {level}, the quest at {OfferedAt(q)}");
                    }
                }
        }

        [Test]
        public void Conditions_NameTheRightKindOfItem_AndGearFitsTogether()
        {
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q))
                {
                    var slots = new HashSet<EquipSlot>();
                    foreach (string c in o.cond.Where(c => QuestKinds.ConditionItem(c) != null))
                    {
                        Assert.IsTrue(items.TryGet(QuestKinds.ConditionItem(c), out ItemDefinition item), $"{q.id}: {c}");
                        if (c.StartsWith(QuestKinds.Weapon, StringComparison.Ordinal))
                            Assert.AreEqual(EquipSlot.Weapon, item.EquipSlot, $"{q.id}: {c}");
                        else if (c.StartsWith(QuestKinds.Wear, StringComparison.Ordinal))
                        {
                            Assert.IsTrue(item.IsEquipment && item.EquipSlot != EquipSlot.Weapon, $"{q.id}: {c}");
                            Assert.IsTrue(slots.Add(item.EquipSlot), $"{q.id}: two pieces for one slot");
                        }
                        else
                            Assert.IsTrue(item.HasEffect, $"{q.id}: {c} has no effect to wait for");
                    }

                    if (o.kind == QuestKinds.Use && items.TryGet(o.item, out ItemDefinition used))
                        Assert.IsTrue(used.HealAmount > 0 || used.HasEffect, $"{q.id}: {o.item} cannot be used");
                }
        }

        [Test]
        public void SearchedContainers_StandOnTheirMaps()
        {
            var kinds = new Dictionary<string, List<string>>
            {
                { "valeria", ValeriaLayout.Containers.Select(c => c.Model).ToList() },
                { "suburbs", SuburbsLayout.Containers.Select(c => c.Model).ToList() },
                { "fields", FieldsContainers().Select(c => c.kind).ToList() },
                { "depot", DepotContainers().Select(c => c.kind).ToList() },
                { "forest", ForestContainers().Select(c => c.kind).ToList() },
                { "quarry", QuarryContainers().Select(c => c.kind).ToList() },
                { "oldtown", OldTownContainers().Select(c => c.kind).ToList() },
                { "checkpoint", CheckpointContainers().Select(c => c.kind).ToList() },
                { "harbor", HarborContainers().Select(c => c.kind).ToList() },
                { "mine", MineContainers().Select(c => c.kind).ToList() },
                { "industrial", IndustrialLayout.Containers.Select(c => c.Kind).ToList() }
            };
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Search && o.container != "" && o.container != "body"))
                    foreach (string map in o.maps.Count > 0 ? o.maps : new List<string> { "valeria" })
                        Assert.IsTrue(kinds[map].Contains(o.container), $"{q.id}: no {o.container} on {map}");
        }

        // A rough count of the raids an objective takes.
        static float Raids(QuestObjective o)
        {
            switch (o.kind)
            {
                // the storm blows for less than a minute, once per raid
                case QuestKinds.Kill when o.cond.Contains(QuestKinds.Storm): return o.count / 2f;
                case QuestKinds.Kill: return o.count / (o.target == "elite" ? 4f : o.target == "raider" ? 7f : 9f) * (o.cond.Count > 0 ? 1.5f : 1f);
                case QuestKinds.Boss: return 1.5f * o.count;
                case QuestKinds.Streak:
                case QuestKinds.Raids:
                case QuestKinds.Extract: return o.count;
                case QuestKinds.Fetch:
                case QuestKinds.Visit:
                case QuestKinds.Place: return 0.5f;
                // one falcon cache per raid, the hour doors open one after the other
                case QuestKinds.Search when o.places.Count > 0: return o.count;
                case QuestKinds.Search: return o.count / (string.IsNullOrEmpty(o.container) ? 8f : 2.5f);
                case QuestKinds.Use:
                case QuestKinds.Heal: return o.count / 4f;
                default: return 0f;
            }
        }

        // What a good raid brings home (economy spec 13).
        static int Income(string map) => map == "industrial" ? 1500 : map == "checkpoint" ? 1200 : map == "mine" ? 1100 : map == "forest" ? 1000 : map == "oldtown" ? 900 : map == "harbor" ? 850 : map == "quarry" ? 800 : map == "suburbs" || map == "fields" || map == "depot" ? 650 : 250;

        [Test]
        public void NoReward_IsWorthMoreThanTheWork()
        {
            int Sell(string id) => items.TryGet(id, out ItemDefinition item) ? item.SellValue : 0;
            foreach (QuestDef q in pack.quests)
            {
                // finales may be generous; the vault is the loot of the whole main story
                if (q.final || q.id == "Q-MAIN-5-01")
                    continue;
                List<QuestObjective> all = All(q).ToList();
                float raids = all.Sum(Raids);
                int goods = all.Where(o => o.kind == QuestKinds.HandIn).Sum(o => Sell(o.item) * o.count);
                if (raids <= 0f && goods <= 0)
                    continue;

                var maps = all.SelectMany(o => o.maps.Count > 0 || string.IsNullOrEmpty(o.place) ? o.maps : new List<string> { pack.Place(o.place).map }).ToList();
                if (maps.Count == 0)
                    maps = new List<string> { "valeria", "suburbs", "fields", "industrial", "depot", "forest", "quarry", "oldtown", "checkpoint", "harbor", "mine" };
                int income = maps.Where(m => Map(m).UnlockLevel <= OfferedAt(q)).Max(Income);
                int paid = q.reward.coins + (q.choices.Count > 0 ? q.choices.Max(c => c.reward.coins) : 0) + q.reward.items.Sum(i => Sell(i.item) * i.count);
                float worth = goods * 1.5f + (raids > 0f ? Mathf.Max(1f, raids) * income : 0f);
                Assert.LessOrEqual(paid, worth, $"{q.id}: pays {paid} for work worth {worth:0}");
            }
        }

        [Test]
        public void HarvestFields_FillsTheGapBeforeTheIndustrialZone()
        {
            List<QuestDef> fields = pack.quests.Where(q => q.maps.Contains("fields")).ToList();
            Assert.AreEqual(20 + 5 + 3, fields.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(fields.Exists(q => q.giver == giver && OfferedAt(q) < 10), $"{giver} has nothing there before level 10");
            foreach (QuestDef q in fields)
            {
                CollectionAssert.AreEqual(new[] { "fields" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 24, q.id);
                // the storm and the crop are only there
                foreach (QuestObjective o in All(q).Where(o => string.IsNullOrEmpty(o.place) && (o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract)))
                    CollectionAssert.AreEqual(new[] { "fields" }, o.maps, q.id);
            }
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q).Where(o => o.cond.Contains(QuestKinds.InWheat) || o.cond.Contains(QuestKinds.Storm) || o.cond.Contains(QuestKinds.RingStands)))
                    Assert.Contains("fields", q.maps, q.id);
        }

        [Test]
        public void Depot_GivesEveryTraderWork_AndUsesItsTrains()
        {
            List<QuestDef> depot = pack.quests.Where(q => q.maps.Contains("depot")).ToList();
            Assert.AreEqual(20 + 5 + 3, depot.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(depot.Exists(q => q.giver == giver && OfferedAt(q) < 14), $"{giver} has nothing there before level 14");
            foreach (QuestDef q in depot)
            {
                CollectionAssert.AreEqual(new[] { "depot" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 24, q.id);
                foreach (QuestObjective o in All(q).Where(o => string.IsNullOrEmpty(o.place) && (o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract)))
                    CollectionAssert.AreEqual(new[] { "depot" }, o.maps, q.id);
            }

            // the trains are only there, and the quests make use of both ways to ride one
            int Asking(string cond) => pack.quests.Count(q => All(q).Any(o => o.cond.Contains(cond)));
            Assert.GreaterOrEqual(Asking(QuestKinds.OnTrain), 3);
            Assert.GreaterOrEqual(Asking(QuestKinds.The415), 3);
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q).Where(o => o.cond.Contains(QuestKinds.OnTrain) || o.cond.Contains(QuestKinds.The415)))
                    Assert.Contains("depot", q.maps, q.id);
        }

        [Test]
        public void Forest_GivesEveryTraderWork_AndUsesItsWaysToTravel()
        {
            List<QuestDef> forest = pack.quests.Where(q => q.maps.Contains("forest")).ToList();
            Assert.AreEqual(20 + 5 + 3, forest.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(forest.Exists(q => q.giver == giver && OfferedAt(q) == 18), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in forest)
            {
                CollectionAssert.AreEqual(new[] { "forest" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 28, q.id);
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids || o.kind == QuestKinds.Streak ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract))
                    CollectionAssert.AreEqual(new[] { "forest" }, o.maps, q.id);
            }

            // the sled and the gondola are only there
            int Asking(string cond) => pack.quests.Count(q => All(q).Any(o => o.cond.Contains(cond)));
            Assert.GreaterOrEqual(Asking(QuestKinds.OnSled), 1);
            Assert.GreaterOrEqual(Asking(QuestKinds.LastGondola), 2);
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in All(q).Where(o => o.cond.Contains(QuestKinds.OnSled) || o.cond.Contains(QuestKinds.LastGondola)))
                    Assert.Contains("forest", q.maps, q.id);
        }

        [Test]
        public void Quarry_GivesEveryTraderWork_AndUsesWhatOnlyItHas()
        {
            List<QuestDef> quarry = pack.quests.Where(q => q.maps.Contains("quarry")).ToList();
            Assert.AreEqual(24 + 3, quarry.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(quarry.Exists(q => q.giver == giver && OfferedAt(q) == 14), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in quarry)
            {
                CollectionAssert.AreEqual(new[] { "quarry" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 28, q.id);
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids || o.kind == QuestKinds.Streak ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract))
                    CollectionAssert.AreEqual(new[] { "quarry" }, o.maps, q.id);
            }
            Assert.GreaterOrEqual(quarry.Count(q => !string.IsNullOrEmpty(q.reward.title)), 4, "titles");

            // the ropeway and the blasts are only there
            bool Blasting(QuestObjective o) => o.cond.Exists(c => QuestKinds.BlastsOf(c) > 0);
            Assert.GreaterOrEqual(quarry.Count(q => All(q).Any(o => o.cond.Contains(QuestKinds.OnRopeway))), 2);
            Assert.GreaterOrEqual(quarry.Count(q => All(q).Any(Blasting)), 4);
            foreach (QuestDef q in pack.quests.Where(q => All(q).Any(o => o.cond.Contains(QuestKinds.OnRopeway) || Blasting(o))))
                Assert.Contains("quarry", q.maps, q.id);
        }

        [Test]
        public void QuarryPlaces_FitTheSharedPlan()
        {
            // a place with a storey lies on that storey of the ground
            foreach (QuestPlace p in pack.places.Where(p => p.map == "quarry"))
            {
                Assert.GreaterOrEqual(p.floor, 0, p.id);
                Assert.AreEqual(p.floor, QuarryPlan.LevelAt(p.x, p.z), p.id);
                Assert.Less(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), QuarryPlan.Half, p.id);
            }

            QuestPlace yard = pack.Place("k_magazine");
            Assert.LessOrEqual(Vector2.Distance(new Vector2(yard.x, yard.z), new Vector2(QuarryPlan.BossHome.x, QuarryPlan.BossHome.z)) + yard.r, QuarryPlan.ArenaRadius);
            Assert.IsTrue(QuarryPlan.Vein.Contains(new Vector2(pack.Place("k_vein").x, pack.Place("k_vein").z)), "only a blast opens the way there");
            Assert.IsTrue(pack.Place("k_jaws").Contains(QuarryLayout.CrusherJaws.x, QuarryLayout.CrusherJaws.z));
            Assert.IsTrue(pack.Place("k_jaws").Contains(QuarryPlan.BeltTo.x, QuarryPlan.BeltTo.z));
            foreach (var (place, exit) in new[] { ("k_exit_truck", QuarryLayout.TruckExit), ("k_exit_rim", QuarryLayout.RimExit) })
            {
                Vector3 at = Array.Find(QuarryLayout.Exits, e => e.Id == exit).Position;
                Assert.IsTrue(pack.Place(place).Contains(at.x, at.z), place);
            }
            // two boulders of the terrace roll through the foot of the north wall
            QuestPlace wall = pack.Place("k_north_wall");
            Assert.GreaterOrEqual(QuarryLayout.LooseRocks.Count(r => wall.Contains(r.Impact.x, r.Impact.z) && wall.Contains(r.Landing.x, r.Landing.z)), 2);
        }

        [Test]
        public void EveryFalconCache_CountsForTheFalconQuests()
        {
            List<QuestObjective> hunts = pack.quests.Where(q => q.maps.Contains("quarry")).SelectMany(All).Where(o => o.kind == QuestKinds.Search && o.places.Count > 0).ToList();
            Assert.AreEqual(2, hunts.Count);
            foreach (QuestObjective o in hunts)
                foreach (Vector3 cache in QuarryLayout.FalconCaches)
                    Assert.IsTrue(o.places.Exists(id => pack.Place(id).Contains(cache.x, cache.z)), cache.ToString());
        }

        // The ride is long enough for the quest that asks for it (7 m/s, see the design).
        [Test]
        public void TheRopeway_StaysLongEnoughInItsPlace()
        {
            QuestDef ride = pack.quests.Find(q => q.id == "Q-SD-12-02");
            QuestObjective o = ride.objectives.Find(v => v.kind == QuestKinds.Visit);
            QuestPlace place = pack.Place(o.place);
            float meters = 0f;
            for (int leg = 1; leg < QuarryPlan.Ropeway.Length; leg++)
            {
                Vector3 a = QuarryPlan.Ropeway[leg - 1], b = QuarryPlan.Ropeway[leg];
                const int Steps = 100;
                for (int i = 0; i < Steps; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / Steps);
                    if (place.Contains(p.x, p.z) && World.Storeys.FloorOf(p.y) == place.floor)
                        meters += (b - a).magnitude / Steps;
                }
            }
            Assert.Greater(meters / 7f, o.hold + 1f);
        }

        [Test]
        public void OldTown_GivesEveryTraderWork_AndUsesWhatOnlyItHas()
        {
            List<QuestDef> town = pack.quests.Where(q => q.maps.Contains("oldtown")).ToList();
            Assert.AreEqual(24 + 3, town.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(town.Exists(q => q.giver == giver && OfferedAt(q) == 17), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in town)
            {
                CollectionAssert.AreEqual(new[] { "oldtown" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 28, q.id);
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids || o.kind == QuestKinds.Streak ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract))
                {
                    CollectionAssert.AreEqual(new[] { "oldtown" }, o.maps, q.id);
                    // 24 to 28 enemies, and none come later
                    if (o.kind == QuestKinds.Kill)
                        Assert.LessOrEqual(o.count, 10, q.id);
                    Assert.LessOrEqual(o.min_kills, 8, q.id);
                }
            }
            Assert.GreaterOrEqual(town.Count(q => !string.IsNullOrEmpty(q.reward.title)), 4, "titles");
            Assert.LessOrEqual(town.Count(q => All(q).All(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Boss || o.kind == QuestKinds.Streak)), town.Count / 3, "more to do than to shoot");

            // the roofs, the clock and the last tram are only there
            bool Bells(QuestObjective o) => o.cond.Contains(QuestKinds.BellRings) || o.cond.Exists(c => QuestKinds.BellsOf(c) > 0);
            Assert.GreaterOrEqual(town.Count(q => All(q).Any(o => o.cond.Contains(QuestKinds.OnRoof))), 2);
            Assert.GreaterOrEqual(town.Count(q => All(q).Any(Bells)), 4);
            Assert.GreaterOrEqual(town.Count(q => All(q).Any(o => o.cond.Contains(QuestKinds.RodeTram))), 1);
            foreach (QuestDef q in pack.quests.Where(q => All(q).Any(o => o.cond.Contains(QuestKinds.OnRoof) || o.cond.Contains(QuestKinds.RodeTram) || Bells(o))))
                Assert.Contains("oldtown", q.maps, q.id);
        }

        [Test]
        public void OldTownPlaces_FitTheSharedPlan()
        {
            foreach (OldTownLayout.QuestSpot spot in OldTownLayout.QuestPlaces)
            {
                QuestPlace p = pack.Place(spot.Id);
                Assert.IsNotNull(p, spot.Id);
                Assert.AreEqual("oldtown", p.map, spot.Id);
                Assert.AreEqual(spot.Flat, new Vector2(p.x, p.z), spot.Id);
                Assert.AreEqual(spot.Floor, p.floor, spot.Id);
                // a rectangle has no radius: the spot only says how far around its middle one looks for ground
                if (p.w <= 0f)
                    Assert.AreEqual(spot.Radius, p.r, spot.Id);
                // upstairs and on the roofs there is only something to stand on inside a house
                if (p.floor > 0)
                    Assert.IsNotNull(OldTownPlan.HouseAt(p.x, p.z), spot.Id);
            }
            foreach (QuestPlace p in pack.places.Where(p => p.map == "oldtown"))
                Assert.GreaterOrEqual(p.floor, 0, p.id);

            foreach (var (place, exit) in new[] { ("t_exit_gate", OldTownLayout.GateExit), ("t_exit_line", OldTownLayout.TramExit), ("t_exit_rope", OldTownLayout.RopeExit) })
            {
                var spot = Array.Find(OldTownLayout.Exits, e => e.Id == exit);
                Assert.IsTrue(pack.Place(place).Contains(spot.Position.x, spot.Position.z), place);
                Assert.AreEqual(OldTownLayout.ExitLevel(spot), pack.Place(place).floor, place);
            }

            QuestPlace tunnel = pack.Place("t_tunnel");
            Assert.AreEqual(OldTownPlan.Tunnel, new Rect(tunnel.x - tunnel.w / 2f, tunnel.z - tunnel.d / 2f, tunnel.w, tunnel.d));
            QuestPlace theatre = pack.Place("t_theatre");
            Assert.AreEqual(OldTownPlan.Theatre, new Rect(theatre.x - theatre.w / 2f, theatre.z - theatre.d / 2f, theatre.w, theatre.d));
            QuestPlace linden = pack.Place("t_linden");
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
                Assert.AreEqual(h.Area.center.x < 0f, linden.Contains(h.Area.center.x, h.Area.center.y), h.Id);
            QuestPlace hall = pack.Place("t_hall");
            Assert.IsTrue(OldTownPlan.Arena.Contains(new Vector2(hall.x - hall.r, hall.z - hall.r)) && OldTownPlan.Arena.Contains(new Vector2(hall.x + hall.r, hall.z + hall.r)));
        }

        [Test]
        public void EveryHourDoor_CountsForItsQuest()
        {
            List<QuestObjective> hunts = pack.quests.Where(q => q.maps.Contains("oldtown")).SelectMany(All).Where(o => o.kind == QuestKinds.Search && o.places.Count > 0).ToList();
            Assert.AreEqual(1, hunts.Count);
            Assert.AreEqual(OldTownPlan.HourDoors.Length, OldTownLayout.HourVaults.Length);
            foreach (OldTownLayout.Vault vault in OldTownLayout.HourVaults)
                Assert.IsTrue(hunts[0].places.Exists(id => pack.Place(id).Contains(vault.Loot.x, vault.Loot.z)), vault.Id);
        }

        // The clock strikes often enough for every quest that waits for it, and the rope of Q-WD-14-04 comes down in time.
        [Test]
        public void TheTownClock_StrikesInTimeForItsQuests()
        {
            const float RaidSeconds = 22f * 60f;
            float At(int stroke) => OldTownPlan.FirstBell + (stroke - 1) * OldTownPlan.BellEvery;
            Assert.LessOrEqual(At(QuestKinds.MostBells), RaidSeconds);
            foreach (QuestDef q in pack.quests.Where(q => q.maps.Contains("oldtown")))
                foreach (QuestObjective o in All(q))
                {
                    foreach (string c in o.cond.Where(c => QuestKinds.BellsOf(c) > 0))
                        Assert.LessOrEqual(At(QuestKinds.BellsOf(c)), RaidSeconds * 0.6f, q.id);
                    if (o.kind == QuestKinds.Visit && o.cond.Contains(QuestKinds.BellRings))
                        Assert.LessOrEqual(o.hold, OldTownPlan.BellSeconds - 3f, q.id);
                    if (o.kind == QuestKinds.Extract && o.place == "t_exit_rope" && q.raid_minutes > 0)
                        Assert.GreaterOrEqual(q.raid_minutes * 60f, At(2) + 180f, q.id);
                }
        }

        [Test]
        public void Checkpoint_GivesEveryTraderWork_AndUsesWhatOnlyItHas()
        {
            List<QuestDef> border = pack.quests.Where(q => q.maps.Contains("checkpoint")).ToList();
            Assert.AreEqual(26 + 3, border.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(border.Exists(q => q.giver == giver && OfferedAt(q) == 22), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in border)
            {
                CollectionAssert.AreEqual(new[] { "checkpoint" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 28, q.id);
                Assert.IsTrue(WaitsFor(q, "Q-MAIN-4-03"), $"{q.id} is offered while the map is closed");
                Assert.IsTrue(All(q).Where(o => o.kind == QuestKinds.Boss).All(o => o.target == "paulingo"), q.id);
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Raids || o.kind == QuestKinds.Streak ||
                                                               o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract))
                {
                    CollectionAssert.AreEqual(new[] { "checkpoint" }, o.maps, q.id);
                    // 20 to 28 enemies, and none come later
                    if (o.kind == QuestKinds.Kill)
                        Assert.LessOrEqual(o.count, q.one_raid ? 6 : 8, q.id);
                    Assert.LessOrEqual(o.min_kills, 8, q.id);
                }
            }
            Assert.GreaterOrEqual(border.Count(q => !string.IsNullOrEmpty(q.reward.title)), 4, "titles");
            Assert.LessOrEqual(border.Count(q => All(q).All(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Boss || o.kind == QuestKinds.Streak)), border.Count / 3, "more to do than to shoot");

            // Paulingo is a detour: the act can be finished without a win over him
            foreach (string id in new[] { "Q-MAIN-12-07", "Q-WD-15-06" })
                Assert.IsTrue(border.Find(q => q.id == id).objectives.Exists(o => o.kind == QuestKinds.Boss), id);
            Assert.IsFalse(WaitsFor(border.Find(q => q.id == "Q-MAIN-12-06"), "Q-MAIN-12-07"));
            Assert.IsFalse(All(border.Find(q => q.id == "Q-MAIN-12-06")).Any(o => o.kind == QuestKinds.Boss));

            // the stamp, the belt, the alarm, the line and the guns are only there, and every one of them has its quest
            foreach (string cond in new[] { QuestKinds.Visa, QuestKinds.RodeBelt, QuestKinds.Alarm, QuestKinds.NoAlarm, QuestKinds.CrossedLine, QuestKinds.WallGun })
            {
                List<QuestDef> uses = pack.quests.Where(q => All(q).Any(o => o.cond.Contains(cond))).ToList();
                Assert.IsNotEmpty(uses, cond);
                foreach (QuestDef q in uses)
                    Assert.Contains("checkpoint", q.maps, q.id);
            }
        }

        bool WaitsFor(QuestDef q, string id) => q.after.Exists(a => a == id || WaitsFor(pack.quests.Find(other => other.id == a), id));

        [Test]
        public void CheckpointPlaces_FitTheSharedPlan()
        {
            foreach (CheckpointLayout.QuestSpot spot in CheckpointLayout.QuestPlaces)
            {
                QuestPlace p = pack.Place(spot.Id);
                Assert.IsNotNull(p, spot.Id);
                Assert.AreEqual("checkpoint", p.map, spot.Id);
                Assert.AreEqual(spot.Flat, new Vector2(p.x, p.z), spot.Id);
                Assert.AreEqual(spot.Floor, p.floor, spot.Id);
                Assert.AreEqual(spot.Radius, p.r, spot.Id);
            }
            foreach (QuestPlace p in pack.places.Where(p => p.map == "checkpoint"))
            {
                Assert.IsTrue(CheckpointPlan.InMap(p.x, p.z), p.id);
                Assert.GreaterOrEqual(p.floor, 0, p.id);
                // the plaza belongs to Paulingo
                Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(CheckpointPlan.BossHome.x, CheckpointPlan.BossHome.z)), CheckpointPlan.ArenaRadius + p.r, p.id);
            }

            foreach (var (place, exit) in new[] { ("c_exit_boat", CheckpointLayout.RiverBoat), ("c_exit_border", CheckpointLayout.BorderHouse) })
            {
                var spot = Array.Find(CheckpointLayout.Exits, e => e.Id == exit);
                Assert.IsTrue(pack.Place(place).Contains(spot.Position.x, spot.Position.z), place);
            }

            Rect Area(string id)
            {
                QuestPlace p = pack.Place(id);
                return new Rect(p.x - p.w / 2f, p.z - p.d / 2f, p.w, p.d);
            }
            Assert.AreEqual(CheckpointPlan.Strip, Area("c_strip"));
            Assert.AreEqual(CheckpointPlan.Wall, Area("c_wall"));
            Assert.AreEqual(CheckpointPlan.ImpoundYard, Area("c_yard"));
            Assert.IsTrue(CheckpointLayout.FindLandmark("guest_house").Area.Contains(new Vector2(pack.Place("c_guest").x, pack.Place("c_guest").z)));
            QuestPlace line = pack.Place("c_line");
            Assert.IsTrue(line.Contains(CheckpointPlan.ZeroLineX, line.z), "one stands on the line itself");
        }

        [Test]
        public void Harbor_GivesEveryTraderWork_AndUsesWhatOnlyItHas()
        {
            List<QuestDef> harbor = pack.quests.Where(q => q.maps.Contains("harbor")).ToList();
            Assert.AreEqual(28, harbor.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(harbor.Exists(q => q.giver == giver && OfferedAt(q) == 15), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in harbor)
            {
                CollectionAssert.AreEqual(new[] { "harbor" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 28, q.id);
                Assert.IsTrue(All(q).Where(o => o.kind == QuestKinds.Boss).All(o => o.target == "the_dschungelmungel"), q.id);
                foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract))
                {
                    CollectionAssert.AreEqual(new[] { "harbor" }, o.maps, q.id);
                    // 18 to 26 enemies, and none come later
                    if (o.kind == QuestKinds.Kill)
                        Assert.LessOrEqual(o.count, q.one_raid ? 6 : 8, q.id);
                }
            }
            Assert.GreaterOrEqual(harbor.Count(q => !string.IsNullOrEmpty(q.reward.title)), 4, "titles");
            Assert.LessOrEqual(harbor.Count(q => All(q).All(o => o.kind == QuestKinds.Kill || o.kind == QuestKinds.Boss)), harbor.Count / 3, "more to do than to shoot");

            // The Dschungelmungel is a detour: the act can be finished without a win over him
            Assert.IsFalse(WaitsFor(harbor.Find(q => q.id == "Q-MAIN-13-06"), "Q-MAIN-13-07"));
            Assert.IsFalse(All(harbor.Find(q => q.id == "Q-MAIN-13-06")).Any(o => o.kind == QuestKinds.Boss));

            // all of it is only there, and everything has its quest
            foreach (string cond in new[] { QuestKinds.OnBoat, QuestKinds.Harpoon, QuestKinds.Drowned, QuestKinds.FishNet, QuestKinds.TankBurst, QuestKinds.LampLit }
                         .Concat(HarborPlan.Landings.Select(l => QuestKinds.Landed + l.Id)))
            {
                List<QuestDef> uses = pack.quests.Where(q => All(q).Any(o => o.cond.Contains(cond))).ToList();
                Assert.IsNotEmpty(uses, cond);
                foreach (QuestDef q in uses)
                    Assert.Contains("harbor", q.maps, q.id);
            }
        }

        [Test]
        public void HarborPlaces_FitTheSharedPlan()
        {
            foreach (HarborLayout.QuestSpot spot in HarborLayout.QuestPlaces)
            {
                QuestPlace p = pack.Place(spot.Id);
                Assert.IsNotNull(p, spot.Id);
                Assert.AreEqual("harbor", p.map, spot.Id);
                Assert.AreEqual(spot.Flat, new Vector2(p.x, p.z), spot.Id);
                Assert.AreEqual(spot.Floor, p.floor, spot.Id);
                Assert.AreEqual(spot.Radius, p.r, spot.Id);
            }
            foreach (QuestPlace p in pack.places.Where(p => p.map == "harbor"))
            {
                Assert.IsTrue(HarborPlan.InMap(p.x, p.z), p.id);
                Assert.GreaterOrEqual(p.floor, 0, p.id);
                // the grove belongs to The Dschungelmungel
                Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(HarborPlan.BossHome.x, HarborPlan.BossHome.z)), HarborPlan.ArenaRadius + p.r, p.id);
            }
            foreach (var (place, exit) in new[] { ("b_exit_pilot", HarborLayout.PilotBoat), ("b_exit_sub", HarborLayout.NightSub) })
            {
                var spot = Array.Find(HarborLayout.Exits, e => e.Id == exit);
                Assert.IsTrue(pack.Place(place).Contains(spot.Position.x, spot.Position.z), place);
            }

            foreach (var (id, area) in new[] { ("b_village", HarborPlan.StiltVillage), ("b_boxes", HarborPlan.Boxtown), ("b_barge", HarborPlan.Barge), ("b_cannery", HarborPlan.FishFactory), ("b_basin", HarborPlan.Basin) })
            {
                QuestPlace p = pack.Place(id);
                Assert.AreEqual(area, new Rect(p.x - p.w / 2f, p.z - p.d / 2f, p.w, p.d), id);
            }
            Assert.IsTrue(pack.Place("b_lamp").Contains(HarborPlan.LampSwitch.x, HarborPlan.LampSwitch.z));
        }

        [Test]
        public void Mine_GivesEveryTraderWork_AndTheLampmanIsADetour()
        {
            List<QuestDef> mine = pack.quests.Where(q => q.maps.Contains("mine")).ToList();
            Assert.AreEqual(12, mine.Count);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(mine.Exists(q => q.giver == giver && OfferedAt(q) == 20), $"{giver} has nothing there when the map opens");
            foreach (QuestDef q in mine)
            {
                CollectionAssert.AreEqual(new[] { "mine" }, q.maps, q.id);
                Assert.AreEqual(0, q.reward.crystals, q.id);
                Assert.LessOrEqual(OfferedAt(q), 26, q.id);
                foreach (QuestObjective o in All(q))
                {
                    if (o.kind == QuestKinds.Boss)
                        Assert.AreEqual("the_lampman", o.target, q.id);
                    if (o.kind == QuestKinds.Kill || o.kind == QuestKinds.Search || o.kind == QuestKinds.Extract || o.kind == QuestKinds.Fetch)
                        CollectionAssert.AreEqual(new[] { "mine" }, o.maps, q.id);
                    // 20 to 26 enemies, and none come later
                    if (o.kind == QuestKinds.Kill)
                        Assert.LessOrEqual(o.count, q.one_raid ? 6 : 8, q.id);
                    // it is always night down there, so asking for it would only confuse
                    Assert.IsFalse(o.cond.Contains("night") || o.cond.Contains("day"), q.id);
                }
            }
            QuestDef last = mine.Find(q => q.id == "Q-MAIN-14-04");
            Assert.IsFalse(WaitsFor(last, "Q-MAIN-14-05"));
            Assert.IsFalse(All(last).Any(o => o.kind == QuestKinds.Boss));
        }

        [Test]
        public void MinePlaces_AreOpenGround_InTheirChamber()
        {
            var zones = new Dictionary<string, MineZone>
            {
                { "m_lamp", MineZone.LampRoom }, { "m_grotto", MineZone.CrystalGrotto }, { "m_adit", MineZone.CrystalGrotto }, { "m_lake", MineZone.BlackLake },
                { "m_chapel", MineZone.Chapel }, { "m_bones", MineZone.BoneGallery }, { "m_mill", MineZone.OreMill }, { "m_hall", MineZone.LiftHall },
                { "m_exit_lift", MineZone.LiftHall }, { "m_exit_adit", MineZone.CrystalGrotto }
            };
            List<QuestPlace> places = pack.places.Where(p => p.map == "mine").ToList();
            CollectionAssert.AreEquivalent(zones.Keys, places.Select(p => p.id));
            foreach (QuestPlace p in places)
            {
                Assert.AreEqual(0, p.floor, p.id);
                Assert.IsTrue(MinePlan.IsOpen(p.x, p.z, 1f), p.id);
                MinePlan.Chamber c = MinePlan.Of(zones[p.id]);
                Assert.Less(new Vector2((p.x - c.Center.x) / c.Radius.x, (p.z - c.Center.y) / c.Radius.y).magnitude, 1f, p.id);
                // the Great Dark belongs to the Lampman
                Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(MinePlan.BossHome.x, MinePlan.BossHome.z)), MinePlan.ArenaRadius + p.r, p.id);
            }

            Dictionary<string, Vector3> exits = MineTestLayout.Exits();
            foreach (var (place, exit) in new[] { ("m_exit_lift", "mine_lift"), ("m_exit_adit", "mine_adit") })
                Assert.IsTrue(pack.Place(place).Contains(exits[exit].x, exits[exit].z), $"{place} misses {exit} at {exits[exit]}");
        }

        // Feedback 0.6.1: after three hours the player had the best guns and far too much money. Good gear comes late, a quest
        // hands out a few magazines and not a crate, and the coins are a help and no income.
        [Test]
        public void Rewards_AreAHelp_GoodGearComesLate()
        {
            int coins = 0;
            foreach (QuestDef q in pack.quests)
            {
                coins += q.reward.coins + (q.choices.Count > 0 ? q.choices.Max(c => c.reward.coins) : 0);
                Assert.LessOrEqual(q.reward.coins, 1200, q.id);
                foreach (QuestItemCount r in q.reward.items.Concat(q.choices.SelectMany(c => c.reward.items)))
                {
                    if (!items.TryGet(r.item, out ItemDefinition item))
                        continue;
                    if (item.Category == ItemCategory.Ammo)
                        Assert.LessOrEqual(r.count, r.item.EndsWith("ap") || r.item.EndsWith("hp") ? 30 : 40, $"{q.id}: {r.count} {r.item}");
                    if (!item.IsEquipment || item.Rarity < Rarity.Epic)
                        continue;
                    Assert.GreaterOrEqual(OfferedAt(q), item.Rarity == Rarity.Epic ? 14 : 26, $"{q.id}: {r.item} is {item.Rarity}");
                }
            }
            Assert.LessOrEqual(coins, 150000);
        }

        // Orhan's wish: on every map a few quests that are worth it for the reward alone (230 = the cheapest epic gun,
        // found gear sells for less since the feedback on 0.6.1). On the first map a rare gun: nothing epic before level 14.
        [Test]
        public void EveryMap_HasQuestsWithAPrize([Values("valeria", "suburbs", "fields", "industrial", "depot", "forest", "quarry", "oldtown", "checkpoint", "harbor", "mine")] string map)
        {
            int Prize(QuestDef q) => q.reward.items.Select(i => items.TryGet(i.item, out ItemDefinition item) ? item.SellValue : 0).DefaultIfEmpty(0).Max();
            List<string> prizes = pack.quests.Where(q => q.maps.Count == 1 && q.maps[0] == map && Prize(q) >= (map == "valeria" ? 100 : 230)).Select(q => q.id).ToList();
            Assert.GreaterOrEqual(prizes.Count, map == "valeria" || map == "suburbs" ? 1 : 2, string.Join(", ", prizes));
        }

        [Test]
        public void TheLastRound_BringsALetterToEveryMap()
        {
            List<QuestDef> round = pack.quests.Where(q => q.issue.Exists(i => i.item == "q_letter")).ToList();
            CollectionAssert.AreEquivalent(new[] { "valeria", "suburbs", "fields", "industrial", "depot", "forest" }, round.SelectMany(q => q.maps));
            foreach (QuestDef q in round)
                Assert.IsTrue(q.objectives.Exists(o => o.kind == QuestKinds.Place && o.item == "q_letter"), q.id);
        }

        [Test]
        public void ForestPlaces_FitTheSharedPlan()
        {
            QuestPlace lodge = pack.Place("f_lodge");
            Assert.LessOrEqual(Vector2.Distance(new Vector2(lodge.x, lodge.z), new Vector2(ForestPlan.BossHome.x, ForestPlan.BossHome.z)) + lodge.r, ForestPlan.ArenaRadius);
            Assert.IsTrue(pack.Place("f_market_tree").Contains(ForestPlan.MarketTree.x, ForestPlan.MarketTree.z));
            Assert.IsTrue(pack.Place("f_gondola").Contains(ForestPlan.GondolaStop.x, ForestPlan.GondolaStop.z), "the cabin stops inside the place");
            Assert.IsTrue(pack.Place("f_sled_start").Contains(ForestPlan.SledRun[0].x, ForestPlan.SledRun[0].y));
            // the whole lake with its shore: who fishes at the boathouse counts too
            QuestPlace lake = pack.Place("f_lake");
            foreach (int side in new[] { -1, 1 })
            {
                Assert.IsTrue(lake.Contains(ForestPlan.LakeCenter.x + side * ForestPlan.LakeRadius.x, ForestPlan.LakeCenter.y));
                Assert.IsTrue(lake.Contains(ForestPlan.LakeCenter.x, ForestPlan.LakeCenter.y + side * ForestPlan.LakeRadius.y));
            }
        }

        [Test]
        public void PlacesWithAContainerToSearch_HaveOne()
        {
            foreach (string map in new[] { "fields", "depot", "forest", "quarry", "oldtown", "checkpoint", "harbor", "mine" })
            {
                List<(string kind, Vector2 at)> containers = map == "fields" ? FieldsContainers() : map == "depot" ? DepotContainers() : map == "forest" ? ForestContainers() : map == "quarry" ? QuarryContainers() : map == "oldtown" ? OldTownContainers() : map == "harbor" ? HarborContainers() : map == "mine" ? MineContainers() : CheckpointContainers();
                foreach (QuestDef q in pack.quests.Where(q => q.maps.Contains(map)))
                    foreach (QuestObjective o in All(q).Where(o => o.kind == QuestKinds.Search && !string.IsNullOrEmpty(o.place)))
                        Assert.IsTrue(containers.Exists(c => pack.Place(o.place).Contains(c.at.x, c.at.y)), $"{q.id}: no container in {o.place}");
            }
        }

        [Test]
        public void AfterTheLastMap_ThereAreQuestsForALongTime()
        {
            List<QuestDef> late = pack.quests.Where(q => OfferedAt(q) >= 20).ToList();
            Assert.GreaterOrEqual(late.Count, 20);
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(late.Exists(q => q.giver == giver), giver);
            Assert.GreaterOrEqual(late.Max(OfferedAt), 35);
        }
    }
}
