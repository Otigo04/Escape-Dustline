using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.Trading;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The first 60 raids of a casual and a heavy player on the real quests: how many are open after every raid. The work of
    // a quest is an estimate in raids (the same one as in tools/quest_audit.py), the levels are those of
    // tools/economy/sim/real.js. "dotnet test" output or the test log shows the table.
    public class QuestPaceTests
    {
        sealed class World : IQuestWorld
        {
            public int Level = 1, Raids;
            // the stalls stand one after the other, a rank follows a level after the player could have it
            static readonly string[] Stalls = { "quartermaster", "weapon_dealer", "scrap_dealer", "armor_dealer" };

            public int TraderRank(string id)
            {
                if (Raids < Array.IndexOf(Stalls, id))
                    return 0;
                int rank = 1;
                while (rank < (id == "weapon_dealer" ? 5 : 4) && TraderLevelGates.For(id, rank + 1) < Level)
                    rank++;
                return rank;
            }

            public bool TraderBuilt(string id) => TraderRank(id) > 0;
            public int PlayerLevel => Level;
            public bool MapAvailable(string id) => RaidMaps.All.Any(m => m.Id == id && m.Available);
            public bool TutorialDone => true;
            public bool CampDone => true;
            public int Stored(string id) => 0;
            public int Owned(string id) => 0;
            public bool Take(string id, int count) => true;
            public int Give(string id, int count) => 0;
            public bool ItemExists(string id) => true;
            public bool IsQuestItem(string id) => false;
            public string ItemName(string id) => id;
            public void Grant(int coins, int crystals, int xp) { }
            public bool GiveCosmetic(string id) => false;
            public void HandedIn(string id, int count) { }
        }

        static readonly (int raid, float level)[] Levels = { (0, 1f), (5, 4f), (10, 5.4f), (20, 7.9f), (50, 13f), (100, 19.8f), (200, 27f) };

        static int LevelAfter(float raids)
        {
            for (int i = 1; i < Levels.Length; i++)
                if (raids <= Levels[i].raid)
                    return (int)(Levels[i - 1].level + (Levels[i].level - Levels[i - 1].level) * (raids - Levels[i - 1].raid) / (Levels[i].raid - Levels[i - 1].raid));
            return 27;
        }

        static float Work(QuestObjective o)
        {
            switch (o.kind)
            {
                case QuestKinds.Kill: return o.count / (o.target == "elite" ? 4f : o.target == "raider" ? 7f : 9f) * (o.cond.Count > 0 ? 1.5f : 1f);
                case QuestKinds.Search: return o.places.Count > 0 ? o.count : o.count / (string.IsNullOrEmpty(o.container) ? 8f : 2.5f);
                case QuestKinds.Boss: return 1.5f * o.count;
                case QuestKinds.Streak:
                case QuestKinds.Raids:
                case QuestKinds.Extract: return o.count;
                case QuestKinds.Heal:
                case QuestKinds.Use: return o.count / 4f;
                default: return 0.5f;
            }
        }

        static QuestPack Bundled() => QuestPack.Merge(Directory.GetFiles("Assets/_Project/Resources/Quests", "*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => QuestPack.Parse(File.ReadAllText(f), null)).ToList());

        [Test]
        public void SixtyRaids_AlwaysSomethingToDo_NeverTooMuch([Values("casual", "heavy")] string player)
        {
            bool heavy = player == "heavy";
            var world = new World();
            var book = new QuestBook(Bundled(), new SavedQuests(), world);
            var left = new Dictionary<string, float>();
            var counts = new List<int>();
            int done = 0, xp = 0, doneBy20 = 0, xpBy20 = 0;
            for (int raid = 0; raid <= 60; raid++)
            {
                world.Raids = raid;
                world.Level = LevelAfter(raid * (heavy ? 1.4f : 1f));
                book.Refresh();
                Settle();
                List<QuestDef> open = book.Journal(QuestStatus.Active).Concat(book.Journal(QuestStatus.Ready)).ToList();
                counts.Add(open.Count);
                int others = open.Count(q => q.objectives.Count == 0 || q.objectives.Exists(o => o.kind != QuestKinds.State));
                Assert.GreaterOrEqual(others, 1, $"nothing to do after {raid} raids");
                Assert.LessOrEqual(open.Count, QuestBook.MaxOpen, $"too much after {raid} raids");

                // off to the map with the most to do
                string map = open.Select(QuestLines.MapOf).Where(m => m.Length > 0).GroupBy(m => m).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "valeria";
                foreach (QuestDef q in open)
                    if (QuestLines.MapOf(q) == map || QuestLines.MapOf(q).Length == 0)
                        left[q.id] = Left(q) - (heavy ? 1f : 0.6f);
                Settle();
                if (raid == 19)
                    (doneBy20, xpBy20) = (done, xp);
            }
            Console.WriteLine($"{player}: open after raid 0..60 {string.Join(" ", counts)} | average {counts.Average():0.0}, min {counts.Min()}, max {counts.Max()} | " +
                              $"done after 20 raids {doneBy20} ({xpBy20} XP), after 60 {done} ({xp} XP)");

            float Left(QuestDef q)
            {
                if (!left.TryGetValue(q.id, out float work))
                    // tasks on one map go side by side in part
                    work = q.objectives.Count == 0 ? 0f : Math.Max(q.objectives.Max(Work), q.objectives.Sum(Work) * 0.7f);
                return left[q.id] = work;
            }

            // takes everything on offer and turns in what is done, until nothing moves
            void Settle()
            {
                for (int guard = 0; guard < 100; guard++)
                {
                    foreach (QuestDef q in book.Journal(QuestStatus.Available))
                        Assert.AreEqual(QuestResult.Ok, book.Accept(q.id));
                    SavedQuest finished = book.Save.quests.Find(s => s.state == QuestState.Active && book.Def(s.id) is QuestDef q && !q.secret && IsDone(q));
                    if (finished == null)
                        return;
                    finished.state = QuestState.Done;
                    done++;
                    xp += book.Def(finished.id).reward.Xp;
                }
            }

            bool IsDone(QuestDef q) => q.objectives.Count > 0 && q.objectives.TrueForAll(o => o.kind == QuestKinds.State)
                ? q.auto || QuestKinds.Givers.Count(g => g != QuestKinds.Mara && world.TraderRank(g) >= 2) >= 3
                : Left(q) <= 0.001f;
        }
    }
}
