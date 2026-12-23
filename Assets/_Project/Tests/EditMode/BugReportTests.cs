using System;
using System.Collections.Generic;
using System.IO;
using Dustline.Core;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class BugReportTests
    {
        static readonly DateTime Noon = new DateTime(2026, 12, 23, 12, 5, 9);

        [Test]
        public void Text_NamesTheMoment()
        {
            string text = BugReportText.Build(new BugReportInfo
            {
                Time = Noon, Note = " stuck\nin a wall ", Version = "0.6.2", Scene = "Raid_Quarry", Map = "Kestrel Quarry",
                Position = new Vector3(1.25f, 0f, -30.5f), RaidSeconds = 125.9f, Night = true, Hour = 22.5f,
                Quests = new List<string> { "a1", "b2" }, Fps = 59.6f, Graphics = "High", Width = 1920, Height = 1080,
                Log = new List<string> { "[12:00:00] Error: broken" }
            });

            StringAssert.Contains("What happened: stuck in a wall\n", text);
            StringAssert.Contains("Time: 2026-12-23 12:05:09\n", text);
            StringAssert.Contains("Map: Kestrel Quarry (Raid_Quarry)\n", text);
            StringAssert.Contains("z -30.5\n", text);
            StringAssert.Contains("Raid time: 02:05\n", text);
            StringAssert.Contains("Day or night: Night raid, 22:30\n", text);
            StringAssert.Contains("Active quests: a1, b2\n", text);
            StringAssert.Contains("FPS: 60\n", text);
            StringAssert.Contains("Resolution: 1920 x 1080\n", text);
            StringAssert.Contains("[12:00:00] Error: broken\n", text);
        }

        [Test]
        public void Text_InTheCamp_LeavesTheRaidOut()
        {
            string text = BugReportText.Build(new BugReportInfo { Time = Noon, Scene = "Base" });
            StringAssert.Contains("Map: Base\n", text);
            StringAssert.Contains("Active quests: none\n", text);
            StringAssert.DoesNotContain("Raid time", text);
            StringAssert.DoesNotContain("Day or night", text);
        }

        [TestCase(@"at C:\Users\Jane Doe\Game\a.cs:12", @"at ~\Game\a.cs:12")]
        [TestCase("at c:/users/jane/Game/a.cs", "at ~/Game/a.cs")]
        [TestCase("file:///Users/jane/a.txt", "file://~/a.txt")]
        [TestCase("file:///C:/Users/jane/a.txt", "file:///~/a.txt")]
        [TestCase("open '/home/jane' failed", "open '~' failed")]
        [TestCase(@"C:\\Users\\jane\\a", @"~\\a")]
        [TestCase("Assets/Users/List.cs", "Assets/Users/List.cs")]
        [TestCase("no path", "no path")]
        [TestCase(null, "")]
        public void Paths_LoseTheHomeFolder(string line, string clean) => Assert.AreEqual(clean, PathCleaner.Clean(line));

        [Test]
        public void Paths_LoseAHomeInAnUnusualPlace()
        {
            Assert.AreEqual("~/save.json", PathCleaner.Clean("D:/Profiles/jane/save.json", @"D:\Profiles\jane"));
            Assert.AreEqual("~/save.json", PathCleaner.Clean("/var/jane/save.json", "/var/jane"));
            Assert.AreEqual("D:/Profiles/janet/x", PathCleaner.Clean("D:/Profiles/janet/x", @"D:\Profiles\jane"));
        }

        [Test]
        public void Log_KeepsTheLastWarningsAndErrors()
        {
            var log = new LogTail(3);
            log.Add(LogType.Log, "chatter", null, Noon);
            for (int i = 1; i <= 5; i++)
                log.Add(LogType.Warning, "w" + i, null, Noon);
            List<string> lines = log.Lines();
            CollectionAssert.AreEqual(new[] { "[12:05:09] Warning: w3", "[12:05:09] Warning: w4", "[12:05:09] Warning: w5" }, lines);
        }

        [Test]
        public void Log_CountsTheSameMessage()
        {
            var log = new LogTail(3);
            log.Add(LogType.Error, "first", null, Noon);
            for (int i = 0; i < 100; i++)
                log.Add(LogType.Exception, "broken", "one\ntwo\nthree\nfour", Noon);
            List<string> lines = log.Lines();
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("[12:05:09] Exception x100: broken\n    one\n    two\n    three", lines[1]);
        }

        [Test]
        public void Log_IsClean()
        {
            var log = new LogTail();
            log.Add(LogType.Error, @"C:\Users\jane\x", @"at C:\Users\jane\y", Noon);
            StringAssert.DoesNotContain("jane", log.Lines()[0]);
        }

        [Test]
        public void TooOld_AreAllButTheNewest_AndOnlyReports()
        {
            var names = new List<string> { "keep me", "2026-01-01" };
            for (int day = 25; day >= 1; day--)
                names.Add($"2026-12-{day:00}_10-00-00");
            CollectionAssert.AreEqual(new[] { "2026-12-01_10-00-00", "2026-12-02_10-00-00", "2026-12-03_10-00-00", "2026-12-04_10-00-00", "2026-12-05_10-00-00" },
                BugReportStore.TooOld(names));
            CollectionAssert.IsEmpty(BugReportStore.TooOld(new[] { "2026-12-01_10-00-00" }));
        }

        [Test]
        public void Write_NeverOverwrites_AndPruneKeepsTheNewest()
        {
            string root = Path.Combine(Path.GetTempPath(), "dustline-reports-" + Guid.NewGuid().ToString("N"));
            try
            {
                string first = BugReportStore.Write(root, Noon, "one", new byte[] { 1 });
                string second = BugReportStore.Write(root, Noon, "two", null);
                Assert.AreNotEqual(first, second);
                Assert.AreEqual("one", File.ReadAllText(Path.Combine(first, BugReportStore.TextFile)));
                Assert.IsTrue(File.Exists(Path.Combine(first, BugReportStore.ShotFile)));
                Assert.IsFalse(File.Exists(Path.Combine(second, BugReportStore.ShotFile)));

                Directory.CreateDirectory(Path.Combine(root, "mine"));
                BugReportStore.Prune(root, 1);
                Assert.IsFalse(Directory.Exists(first));
                Assert.IsTrue(Directory.Exists(second));
                Assert.IsTrue(Directory.Exists(Path.Combine(root, "mine")));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }
    }
}
