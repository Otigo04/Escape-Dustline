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

        // Kind and place of the containers of a map that are there in every raid. Read by name, so the quests do not care
        // how the layout writes them down (Model or Kind, X and Z or At).
        static List<(string kind, Vector2 at)> ContainersOf(string layout)
        {
            var list = new List<(string, Vector2)>();
            Type type = typeof(RaidMaps).Assembly.GetType("Dustline.Raid." + layout);
            Assert.IsNotNull(type, layout);
            var spots = type.GetField("Containers")?.GetValue(null) as System.Collections.IEnumerable;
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
                case QuestKinds.Search: return o.count / (string.IsNullOrEmpty(o.container) ? 8f : 2.5f);
                case QuestKinds.Use:
                case QuestKinds.Heal: return o.count / 4f;
                default: return 0f;
            }
        }

        // What a good raid brings home (economy spec 13).
        static int Income(string map) => map == "industrial" ? 1500 : map == "forest" ? 1000 : map == "suburbs" || map == "fields" || map == "depot" ? 650 : 250;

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
                    maps = new List<string> { "valeria", "suburbs", "fields", "industrial", "depot", "forest" };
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
            Assert.AreEqual(20 + 5, fields.Count);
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
            Assert.AreEqual(20 + 5, depot.Count);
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
            Assert.AreEqual(20 + 5, forest.Count);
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

        // Orhan's wish: on every map a few quests that are worth it for the reward alone.
        [Test]
        public void EveryMap_HasQuestsWithAPrize([Values("valeria", "suburbs", "fields", "industrial", "depot", "forest")] string map)
        {
            int Prize(QuestDef q) => q.reward.items.Select(i => items.TryGet(i.item, out ItemDefinition item) ? item.SellValue : 0).DefaultIfEmpty(0).Max();
            List<string> prizes = pack.quests.Where(q => q.maps.Count == 1 && q.maps[0] == map && Prize(q) >= 600).Select(q => q.id).ToList();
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
            foreach (string map in new[] { "fields", "depot", "forest" })
            {
                List<(string kind, Vector2 at)> containers = map == "fields" ? FieldsContainers() : map == "depot" ? DepotContainers() : ForestContainers();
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
