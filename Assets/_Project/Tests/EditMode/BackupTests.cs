using System;
using System.IO;
using Dustline.Core;
using Dustline.Save;
using NUnit.Framework;

namespace Dustline.Tests
{
    // The daily copies of the save file and the watch for crashes.
    public class BackupTests
    {
        string folder;
        DateTime day;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "dustline-backup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            day = new DateTime(2026, 12, 25, 10, 0, 0);
        }

        [TearDown]
        public void TearDown() => Directory.Delete(folder, true);

        SaveService Service() => new SaveService(folder, () => day);

        static SaveData Data(string name) => new SaveData { version = SaveData.CurrentVersion, trophiesHome = { name } };

        [Test]
        public void FirstWriteOfADay_KeepsTheFileFromBefore()
        {
            SaveService service = Service();
            service.Write(Data("a"));
            Assert.AreEqual(0, service.DailyCopies().Count, "nothing to keep yet");
            service.Write(Data("b"));
            service.Write(Data("c"));
            Assert.AreEqual(1, service.DailyCopies().Count);
            StringAssert.Contains("\"a\"", File.ReadAllText(service.DailyCopies()[0]));
        }

        [Test]
        public void OnlyTheLastDaysStay()
        {
            SaveService service = Service();
            service.Write(Data("a"));
            for (int i = 0; i < SaveService.DaysKept + 3; i++, day = day.AddDays(1))
                service.Write(Data("day" + i));
            Assert.AreEqual(SaveService.DaysKept, service.DailyCopies().Count);
            StringAssert.Contains("2027-01-01", service.DailyCopies()[0]);
        }

        [Test]
        public void WhenEverythingElseIsBroken_TheNewestDailyCopyLoads()
        {
            SaveService service = Service();
            service.Write(Data("a"));
            service.Write(Data("b"));
            day = day.AddDays(1);
            service.Write(Data("c"));
            File.WriteAllText(service.MainPath, "broken");
            File.WriteAllText(Path.Combine(folder, SaveService.BackupFileName), "broken");
            SaveData loaded = service.Load(out string warning);
            CollectionAssert.Contains(loaded.trophiesHome, "b");
            StringAssert.Contains("save_2026-12-26", warning);
        }

        [Test]
        public void CrashWatch_TellsACrashFromANormalEnd()
        {
            var watch = new CrashWatch(folder);
            Assert.IsNull(watch.TakeLast());
            watch.Running("map: harbor");
            Assert.AreEqual("map: harbor", new CrashWatch(folder).TakeLast());
            Assert.IsNull(watch.TakeLast(), "reported once");
            watch.Running("map: mine");
            watch.Left();
            Assert.IsNull(watch.TakeLast());
        }
    }
}
