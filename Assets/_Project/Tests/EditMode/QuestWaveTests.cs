using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Quests;
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    // Every person tells stories quest by quest (Storyline), and there is always something to do but never more than a handful
    // (feedback 0.6.1: about 80 were open at once). Nobody ever gets stuck.
    public class QuestWaveTests
    {
        sealed class FakeWorld : IQuestWorld
        {
            public readonly Dictionary<string, int> Ranks = new Dictionary<string, int>();
            public readonly Dictionary<string, int> Storage = new Dictionary<string, int>();
            public int Level = 1;
            // what the storage does when something lands in it: the HUD wakes up and asks for the book
            public Action OnGive;

            public int Stored(string id) => Storage.TryGetValue(id, out int n) ? n : 0;
            public int Owned(string id) => Stored(id);
            public bool Take(string id, int count) => true;

            public int Give(string id, int count)
            {
                Storage[id] = Stored(id) + count;
                if (Stored(id) < 50)
                    OnGive?.Invoke();
                return 0;
            }

            public bool ItemExists(string id) => true;
            public bool IsQuestItem(string id) => false;
            public string ItemName(string id) => id;
            public int TraderRank(string id) => Ranks.TryGetValue(id, out int r) ? r : 0;
            public bool TraderBuilt(string id) => TraderRank(id) > 0;
            public bool MapAvailable(string id) => RaidMaps.All.Any(m => m.Id == id && m.Available);
            public bool TutorialDone => true;
            public bool CampDone => true;
            public int PlayerLevel => Level;
            public void Grant(int coins, int crystals, int xp) { }
            public bool GiveCosmetic(string id) => false;
            public void HandedIn(string id, int count) { }

            public FakeWorld RanksAt(int rank)
            {
                foreach (string giver in QuestKinds.Givers)
                    if (giver != QuestKinds.Mara)
                        Ranks[giver] = Math.Min(rank, TopRank(giver));
                return this;
            }

            public static int TopRank(string giver) => giver == "weapon_dealer" ? 5 : 4;
        }

        static QuestDef Quest(string id, string giver, params string[] after)
        {
            var q = new QuestDef { id = id, giver = giver, chapter = 1, act = 1, name = id };
            q.objectives.Add(new QuestObjective { kind = QuestKinds.Kill, count = 3 });
            q.after.AddRange(after);
            return q;
        }

        static QuestPack Pack(params QuestDef[] quests)
        {
            var pack = new QuestPack { id = "test" };
            pack.quests.AddRange(quests);
            pack.Heal();
            return pack;
        }

        static QuestPack Bundled()
        {
            var errors = new List<string>();
            var packs = new List<QuestPack>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Resources/Quests", "*.json").OrderBy(f => f, StringComparer.Ordinal))
                packs.Add(QuestPack.Parse(File.ReadAllText(file), errors));
            return QuestPack.Merge(packs);
        }

        static QuestPack WithLines(QuestPack pack, params string[][] lines)
        {
            foreach (string[] quests in lines)
                pack.lines.Add(new Storyline { id = "line_" + quests[0], giver = pack.Find(quests[0]).giver, name = quests[0], quests = quests.ToList() });
            pack.Link();
            Assert.IsEmpty(QuestPack.Validate(pack));
            return pack;
        }

        static List<string> Offers(QuestBook book) => book.Journal(QuestStatus.Available).Select(q => q.id).ToList();

        static int Open(QuestBook book) =>
            book.Journal(QuestStatus.Available).Count + book.Journal(QuestStatus.Active).Count + book.Journal(QuestStatus.Ready).Count;

        static void Finish(QuestBook book, string id)
        {
            if (book.Save.Find(id) == null)
                Assert.AreEqual(QuestResult.Ok, book.Accept(id), id);
            book.Save.Find(id).state = QuestState.Done;
        }

        // ----- small packs -----

        [Test]
        public void Start_TheStoryAndTwoTraders_NewOnesWhenOneIsLeft()
        {
            var world = new FakeWorld().RanksAt(1);
            QuestBook book = new QuestBook(Pack(
                Quest("M1", QuestKinds.Mara),
                Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer"),
                Quest("A1", "armor_dealer"), Quest("S1", "scrap_dealer"), Quest("Q1", "quartermaster")), new SavedQuests(), world);

            List<string> first = Offers(book);
            Assert.AreEqual(QuestBook.WaveSize, first.Count);
            Assert.AreEqual("M1", first[0], "the story leads");
            Assert.AreEqual(3, first.Select(id => book.Def(id).giver).Distinct().Count(), "three different people");

            List<string> teaser = book.Teaser().Select(q => q.id).ToList();
            CollectionAssert.IsNotEmpty(teaser);
            CollectionAssert.IsEmpty(teaser.Intersect(first));
            Finish(book, first[0]);
            CollectionAssert.AreEquivalent(first.Skip(1), Offers(book), "two are left: nothing new yet");
            Finish(book, first[1]);
            CollectionAssert.AreEquivalent(teaser.Append(first[2]), Offers(book), "what the teaser promised, and the one that is left stays");
        }

        [Test]
        public void Line_TheSamePersonGoesOnAtOnce()
        {
            QuestPack pack = WithLines(Pack(Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer"), Quest("W3", "weapon_dealer"),
                Quest("A1", "armor_dealer"), Quest("S1", "scrap_dealer")), new[] { "W1", "W2", "W3" });
            QuestBook book = new QuestBook(pack, new SavedQuests(), new FakeWorld().RanksAt(1));

            CollectionAssert.AreEquivalent(new[] { "W1", "A1", "S1" }, Offers(book));
            Assert.AreEqual("W2", book.NextStep(book.Def("W1")).id);
            Finish(book, "W1");
            CollectionAssert.AreEquivalent(new[] { "W2", "A1", "S1" }, Offers(book), "the next step, without waiting for the others");
            Finish(book, "W2");
            CollectionAssert.Contains(Offers(book), "W3");
            Assert.IsNull(book.NextStep(book.Def("W3")));
        }

        [Test]
        public void Line_AStepOpensTheLineOfSomebodyElse()
        {
            QuestPack pack = WithLines(Pack(Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer"), Quest("S1", "scrap_dealer", "W1"), Quest("S2", "scrap_dealer"),
                Quest("Q1", "quartermaster"), Quest("A1", "armor_dealer")), new[] { "W1", "W2" }, new[] { "S1", "S2" });
            QuestBook book = new QuestBook(pack, new SavedQuests(), new FakeWorld().RanksAt(1));

            CollectionAssert.DoesNotContain(Offers(book), "S1");
            CollectionAssert.AreEqual(new[] { "S1" }, book.Opens(book.Def("W1")).Select(l => l.quests[0]));
            Finish(book, "W1");
            CollectionAssert.IsSubsetOf(new[] { "W2", "S1" }, Offers(book));
        }

        [Test]
        public void Line_ThatNeedsALevel_SaysSoAndGoesOnByItself()
        {
            QuestPack pack = Pack(Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer"), Quest("A1", "armor_dealer"), Quest("S1", "scrap_dealer"));
            pack.Find("W2").level = 6;
            WithLines(pack, new[] { "W1", "W2" });
            var world = new FakeWorld().RanksAt(1);
            QuestBook book = new QuestBook(pack, new SavedQuests(), world);

            Finish(book, "W1");
            CollectionAssert.DoesNotContain(Offers(book), "W2");
            CollectionAssert.AreEqual(new[] { "W2" }, book.Paused().Select(q => q.id));
            Assert.AreEqual("Goes on: Level 6", book.PauseText(book.Def("W2")));
            world.Level = 6;
            CollectionAssert.Contains(Offers(book), "W2");
            CollectionAssert.IsEmpty(book.Paused());
        }

        [Test]
        public void Story_GoesOnBesideTheThreeStalls()
        {
            QuestDef camp = Quest("M1", QuestKinds.Mara);
            camp.objectives[0] = new QuestObjective { kind = QuestKinds.State, item = "built", count = 3 };
            QuestBook book = new QuestBook(Pack(camp, Quest("M2", QuestKinds.Mara), Quest("M3", QuestKinds.Mara), Quest("W1", "weapon_dealer"), Quest("A1", "armor_dealer")),
                new SavedQuests(), new FakeWorld().RanksAt(1));
            List<string> offers = Offers(book);
            CollectionAssert.IsSubsetOf(new[] { "M1", "M2" }, offers);
            CollectionAssert.DoesNotContain(offers, "M3");
            Assert.AreEqual(4, offers.Count, "two traders as well");
        }

        [Test]
        public void Caps_HoldForThePageAndForEveryPerson()
        {
            // every quest opens two more lines: without the caps this would explode
            var quests = new List<QuestDef>();
            for (int i = 0; i < 60; i++)
                quests.Add(i == 0 ? Quest("Q0", QuestKinds.Mara) : Quest("Q" + i, QuestKinds.Givers[i % QuestKinds.Givers.Length], "Q" + (i - 1) / 2));
            QuestBook book = new QuestBook(Pack(quests.ToArray()), new SavedQuests(), new FakeWorld().RanksAt(1));
            for (int done = 0; done < 60; done++)
            {
                List<string> open = Offers(book);
                CollectionAssert.IsNotEmpty(open, $"after {done}");
                Assert.LessOrEqual(open.Count, QuestBook.MaxOpen);
                Assert.LessOrEqual(open.GroupBy(id => book.Def(id).giver).Max(g => g.Count()), QuestBook.MaxPerGiver);
                Finish(book, open[done % open.Count]);
            }
            Assert.AreEqual(60, book.Journal(QuestStatus.Done).Count);
        }

        [Test]
        public void Open_StaysTheSame_WhenLevelsAndRanksRise()
        {
            QuestDef early = Quest("W0", "weapon_dealer");
            early.level = 2;
            var world = new FakeWorld().RanksAt(1);
            QuestBook book = new QuestBook(Pack(early, Quest("M1", QuestKinds.Mara), Quest("W1", "weapon_dealer"), Quest("A1", "armor_dealer")), new SavedQuests(), world);
            List<string> before = Offers(book);
            world.Level = 5;
            CollectionAssert.AreEqual(before, Offers(book));
        }

        [Test]
        public void Start_IsFilledUp_WhenAnotherTraderIsBuilt()
        {
            var world = new FakeWorld();
            world.Ranks["quartermaster"] = 1;
            QuestBook book = new QuestBook(Pack(Quest("Q1", "quartermaster"), Quest("W1", "weapon_dealer"), Quest("M1", QuestKinds.Mara)), new SavedQuests(), world);
            CollectionAssert.AreEqual(new[] { "M1", "Q1" }, Offers(book));
            world.Ranks["weapon_dealer"] = 1;
            CollectionAssert.AreEquivalent(new[] { "M1", "Q1", "W1" }, Offers(book));
        }

        [Test]
        public void OldSave_KeepsAllItsQuests_AndGetsNothingNewBeforeThereIsRoom()
        {
            var quests = new List<QuestDef>();
            for (int i = 0; i < 12; i++)
                quests.Add(Quest("W" + i, "weapon_dealer"));
            quests.Add(Quest("M1", QuestKinds.Mara));
            var save = new SavedQuests();
            for (int i = 0; i < 9; i++)
                save.quests.Add(new SavedQuest { id = "W" + i });
            save.quests.Add(new SavedQuest { id = "W9", state = QuestState.Done });
            QuestBook book = new QuestBook(Pack(quests.ToArray()), save, new FakeWorld().RanksAt(1));

            Assert.AreEqual(9, book.Journal(QuestStatus.Active).Count);
            Assert.AreEqual(1, book.Journal(QuestStatus.Done).Count);
            for (int i = 0; i < 9; i++)
            {
                if (book.RunningCount() >= QuestBook.MaxOpen)
                    CollectionAssert.IsEmpty(Offers(book));
                Assert.LessOrEqual(Open(book), Math.Max(QuestBook.MaxOpen, book.RunningCount()));
                Finish(book, "W" + i);
            }
            CollectionAssert.IsNotEmpty(Offers(book));
        }

        // 0.6.1 kept two lists and knew no lines: what was offered or taken there stays, also in the middle of a line.
        [Test]
        public void OldSave_WithWaves_KeepsOffersAndGoesOnInTheLines()
        {
            QuestPack pack = WithLines(Pack(Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer"), Quest("W3", "weapon_dealer"), Quest("W4", "weapon_dealer"),
                Quest("A1", "armor_dealer"), Quest("A2", "armor_dealer")), new[] { "W1", "W2", "W3", "W4" }, new[] { "A1", "A2" });
            var save = new SavedQuests { wave = { "W1", "W3" }, leftover = { "A2" } };
            save.quests.Add(new SavedQuest { id = "W3", counts = { 2 } });
            save.quests.Add(new SavedQuest { id = "W2", state = QuestState.Done });
            QuestBook book = new QuestBook(pack, save, new FakeWorld().RanksAt(1));

            CollectionAssert.AreEquivalent(new[] { "W1", "A2" }, Offers(book));
            Assert.AreEqual(QuestStatus.Active, book.Status("W3"));
            Assert.AreEqual(2, book.Progress(book.Def("W3"), 0));
            Assert.AreEqual(QuestStatus.Done, book.Status("W2"));

            Finish(book, "W3");
            CollectionAssert.DoesNotContain(Offers(book), "W4", "the line still has an open quest");
            Finish(book, "W1");
            CollectionAssert.Contains(Offers(book), "W4", "what is done already is not asked again");
            Finish(book, "A2");
            CollectionAssert.Contains(Offers(book), "A1");
        }

        // A quest an old save took that its line would not offer yet can be given up and taken again.
        [Test]
        public void OldSave_AnAbandonedQuestStaysOpen()
        {
            QuestPack pack = WithLines(Pack(Quest("W1", "weapon_dealer"), Quest("W2", "weapon_dealer")), new[] { "W1", "W2" });
            var save = new SavedQuests();
            save.quests.Add(new SavedQuest { id = "W2" });
            QuestBook book = new QuestBook(pack, save, new FakeWorld().RanksAt(1));
            Assert.AreEqual(QuestResult.Ok, book.Abandon("W2"));
            Assert.AreEqual(QuestStatus.Available, book.Status("W2"));
            Assert.AreEqual(QuestResult.Ok, book.Accept("W2"));
        }

        [Test]
        public void NoQuest_OnALockedMap()
        {
            QuestDef q = Quest("W1", "weapon_dealer");
            q.maps.Add("suburbs");
            var world = new FakeWorld().RanksAt(1);
            QuestBook book = new QuestBook(Pack(q), new SavedQuests(), world);
            int unlock = RaidMaps.All.First(m => m.Id == "suburbs").UnlockLevel;
            Assert.AreEqual(QuestStatus.Locked, book.Status(q));
            Assert.AreEqual($"Level {unlock}", book.LockReason(q));
            world.Level = unlock;
            Assert.AreEqual(QuestStatus.Available, book.Status(q));
        }

        // The 31 service pistols: every piece that landed in the storage woke the HUD, which asked for the book, which paid
        // the same reward again.
        [Test]
        public void Reward_ComesOnce_EvenIfTheStorageAsksForTheBook()
        {
            QuestDef q = Quest("W1", "weapon_dealer");
            q.reward.items.Add(new QuestItemCount { item = "service_pistol", count = 1 });
            var world = new FakeWorld().RanksAt(1);
            QuestBook book = new QuestBook(Pack(q), new SavedQuests(), world);
            world.OnGive = book.Refresh;
            book.Accept("W1");
            book.Save.Find("W1").counts = new List<int> { 3 };
            Assert.AreEqual(QuestResult.Ok, book.Claim("W1"));
            Assert.AreEqual(1, world.Stored("service_pistol"));
            Assert.AreEqual(0, book.Save.owed.Count);
        }

        // ----- the real quests, played to the end -----

        // Plays the whole pack: takes what is offered, finishes one, and so on. grow is asked when nothing is left to do.
        static List<QuestDef> PlayThrough(QuestPack pack, FakeWorld world, Func<bool> grow, Func<int, int> pick, Action afterEach = null, string skip = null)
        {
            QuestBook book = new QuestBook(pack, new SavedQuests(), world);
            var played = new List<QuestDef>();
            for (int guard = 0; guard < 5000; guard++)
            {
                book.Refresh();
                List<QuestDef> offers = book.Journal(QuestStatus.Available);
                Assert.LessOrEqual(Open(book), QuestBook.MaxOpen, $"after {played.Count} quests");
                foreach (QuestDef q in offers)
                {
                    foreach (string map in q.maps)
                    {
                        RaidMap raid = RaidMaps.All.First(m => m.Id == map);
                        Assert.LessOrEqual(raid.UnlockLevel, world.Level, $"{q.id} sends the player to {map}");
                        if (!string.IsNullOrEmpty(raid.UnlockQuest))
                            Assert.IsTrue(book.IsDone(raid.UnlockQuest), $"{q.id} before {map} is open");
                    }
                    Assert.AreEqual(QuestResult.Ok, book.Accept(q.id));
                }
                Assert.LessOrEqual(Open(book), QuestBook.MaxOpen, $"after {played.Count} quests");
                List<QuestDef> running = book.Save.quests.Where(s => s.state == QuestState.Active).Select(s => book.Def(s.id)).Where(q => !q.secret && q.id != skip).ToList();
                if (running.Count == 0)
                {
                    if (!grow())
                        break;
                    continue;
                }
                QuestDef done = running[pick(running.Count)];
                book.Save.Find(done.id).state = QuestState.Done;
                played.Add(done);
                afterEach?.Invoke();
            }
            return played;
        }

        static void AssertAll(QuestPack pack, List<QuestDef> played)
        {
            var missing = pack.quests.Where(q => !q.secret && !q.auto && !played.Contains(q)).Select(q => q.id).ToList();
            Assert.IsEmpty(missing, "never offered: " + string.Join(", ", missing));
        }

        static bool Raise(FakeWorld world)
        {
            if (world.Level >= 60)
                return false;
            world.Level++;
            foreach (string giver in QuestKinds.Givers)
                if (giver != QuestKinds.Mara)
                    for (int rank = 1; rank <= FakeWorld.TopRank(giver); rank++)
                        if (Dustline.Trading.TraderLevelGates.For(giver, rank) <= world.Level)
                            world.Ranks[giver] = rank;
            return true;
        }

        [Test]
        public void Bundled_ASlowPlayer_SeesEveryQuest()
        {
            QuestPack pack = Bundled();
            var world = new FakeWorld().RanksAt(1);
            AssertAll(pack, PlayThrough(pack, world, () => Raise(world), n => 0));
        }

        [Test]
        public void Bundled_AFastPlayer_SeesEveryQuest()
        {
            QuestPack pack = Bundled();
            var world = new FakeWorld { Level = 60 }.RanksAt(5);
            AssertAll(pack, PlayThrough(pack, world, () => false, n => n - 1));
        }

        // One hard quest is never finished: everything that does not need it comes all the same.
        [Test]
        public void Bundled_OneQuestIsNeverFinished_TheRestGoesOn([Values("Q-QM-01-01", "Q-WD-01-01", "Q-SD-01-02", "Q-MAIN-3-02")] string hard)
        {
            QuestPack pack = Bundled();
            Assert.IsNotNull(pack.Find(hard));
            var blocked = new HashSet<string> { hard };
            while (pack.quests.Count(q => !blocked.Contains(q.id) && q.after.Exists(blocked.Contains) && blocked.Add(q.id)) > 0) { }

            var world = new FakeWorld { Level = 60 }.RanksAt(5);
            List<QuestDef> played = PlayThrough(pack, world, () => false, n => 0, skip: hard);
            var missing = pack.quests.Where(q => !q.secret && !q.auto && !blocked.Contains(q.id) && !played.Contains(q)).Select(q => q.id).ToList();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        [Test]
        public void Bundled_AnyLevelsAndRanks_SeeEveryQuest([Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            QuestPack pack = Bundled();
            var random = new System.Random(seed);
            var world = new FakeWorld();
            void Something()
            {
                if (random.Next(3) == 0)
                    world.Level = Math.Min(60, world.Level + random.Next(1, 4));
                string giver = QuestKinds.Givers[random.Next(QuestKinds.Givers.Length)];
                if (giver != QuestKinds.Mara && random.Next(4) == 0)
                    world.Ranks[giver] = Math.Min(FakeWorld.TopRank(giver), world.TraderRank(giver) + 1);
            }
            bool Grow()
            {
                bool full = world.Level >= 60 && QuestKinds.Givers.All(g => g == QuestKinds.Mara || world.TraderRank(g) >= FakeWorld.TopRank(g));
                Something();
                return !full;
            }
            AssertAll(pack, PlayThrough(pack, world, Grow, n => random.Next(n), Something));
        }

        // ----- the lines of the real quests -----

        [Test]
        public void Bundled_EveryQuestStandsInOneLine_AndTheLinesFit()
        {
            QuestPack pack = Bundled();
            Assert.IsEmpty(QuestPack.Validate(pack));
            List<string> inLines = pack.lines.SelectMany(l => l.quests).ToList();
            CollectionAssert.AreEquivalent(pack.quests.Where(q => !q.secret).Select(q => q.id), inLines);
            foreach (Storyline line in pack.lines)
            {
                // the detour to a boss is a line of its own
                if (line.id != "mara_mungel" && line.id != "mara_paulingo" && line.id != "mara_lampman")
                    Assert.That(line.quests.Count, Is.InRange(3, 12), line.id);
                Assert.LessOrEqual(line.name.Length, 24, line.id + ": the name has to fit beside the dots");
            }
            Assert.AreEqual(pack.lines.Count, pack.lines.Select(l => l.name).Distinct().Count(), "two lines with one name");
        }

        // At the start of the game every trader has a story that waits for nobody else.
        [Test]
        public void Bundled_EveryPersonHasAStoryFromTheStart()
        {
            QuestPack pack = Bundled();
            foreach (string giver in QuestKinds.Givers)
                Assert.IsTrue(pack.lines.Exists(l => l.giver == giver && pack.Find(l.quests[0]) is QuestDef q && q.after.Count == 0 && q.level <= 1 && q.Rank == 1), giver);
        }

        [Test]
        public void EveryGiver_HasAPortrait()
        {
            foreach (string giver in QuestKinds.Givers.Concat(Bundled().quests.Select(q => q.giver)).Distinct())
                Assert.IsTrue(File.Exists("Assets/_Project/Resources/Portraits/" + Dustline.UI.Portraits.KeyFor(QuestKinds.GiverName(giver)) + ".png"), giver);
        }

        // ----- groups of the journal -----

        [Test]
        public void Groups_MapAndKind()
        {
            QuestDef q = Quest("W1", "weapon_dealer");
            Assert.AreEqual("", QuestLines.MapOf(q));
            Assert.AreEqual(QuestSort.Fight, QuestLines.SortOf(q));
            q.objectives[0].maps.Add("quarry");
            Assert.AreEqual("quarry", QuestLines.MapOf(q));
            q.objectives.Add(new QuestObjective { kind = QuestKinds.HandIn, item = "scrap", count = 1 });
            Assert.AreEqual(QuestSort.Fight | QuestSort.Bring, QuestLines.SortOf(q));
            Assert.Less(QuestLines.MapIndex("valeria"), QuestLines.MapIndex("suburbs"));
            Assert.Greater(QuestLines.MapIndex(""), QuestLines.MapIndex("checkpoint"));
        }
    }
}
