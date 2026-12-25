using System;
using System.IO;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SaveServiceTests
    {
        string directory;
        SaveService service;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "dustline-tests-" + Guid.NewGuid());
            service = new SaveService(directory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        static SaveData DataWithCoins(int coins)
        {
            SaveData data = SaveData.CreateEmpty();
            data.coins = coins;
            return data;
        }

        string PathOf(string fileName) => Path.Combine(directory, fileName);

        [Test]
        public void Load_NothingThere_ReturnsNullWithoutWarning()
        {
            SaveData data = service.Load(out string warning);

            Assert.IsNull(data);
            Assert.IsNull(warning);
        }

        [Test]
        public void WriteThenLoad_KeepsAllValues()
        {
            SaveData data = DataWithCoins(123);
            data.crystals = 7;
            data.storage.Add(new SavedStack { itemId = "scrap", count = 12 });
            data.storage.Add(new SavedStack { itemId = "old_watch", count = 1 });

            service.Write(data);
            SaveData loaded = service.Load(out string warning);

            Assert.IsNull(warning);
            Assert.AreEqual(123, loaded.coins);
            Assert.AreEqual(7, loaded.crystals);
            Assert.AreEqual(2, loaded.storage.Count);
            Assert.AreEqual("scrap", loaded.storage[0].itemId);
            Assert.AreEqual(12, loaded.storage[0].count);
            Assert.AreEqual(SaveData.CurrentVersion, loaded.version);
        }

        [Test]
        public void Write_LeavesNoTempFileAndKeepsPreviousAsBackup()
        {
            service.Write(DataWithCoins(1));
            service.Write(DataWithCoins(2));

            Assert.IsFalse(File.Exists(PathOf(SaveService.TempFileName)));
            Assert.IsTrue(File.Exists(PathOf(SaveService.BackupFileName)));
            Assert.AreEqual(2, service.Load(out _).coins);
            Assert.AreEqual(1, JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(SaveService.BackupFileName))).coins);
        }

        [Test]
        public void Load_MainDamaged_RestoresBackupAndKeepsDamagedCopy()
        {
            service.Write(DataWithCoins(1));
            service.Write(DataWithCoins(2));
            File.WriteAllText(PathOf(SaveService.FileName), "{ this is not json");

            SaveData loaded = service.Load(out string warning);

            Assert.IsNotNull(loaded);
            Assert.AreEqual(1, loaded.coins);
            Assert.IsNotNull(warning);
            Assert.AreEqual("{ this is not json", File.ReadAllText(PathOf(SaveService.CorruptFileName)));
        }

        [Test]
        public void Load_EverythingDamaged_StartsNewButKeepsDamagedCopy()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), "garbage");
            File.WriteAllText(PathOf(SaveService.BackupFileName), "more garbage");

            SaveData loaded = service.Load(out string warning);

            Assert.IsNull(loaded);
            Assert.IsNotNull(warning);
            Assert.AreEqual("garbage", File.ReadAllText(PathOf(SaveService.CorruptFileName)));
        }

        [Test]
        public void Load_EmptyJsonObject_IsNotASave()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), "{}");

            Assert.IsNull(service.Load(out string warning));
            Assert.IsNotNull(warning);
        }

        [Test]
        public void Load_NewerVersion_IsRejectedInsteadOfGuessed()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), "{\"version\":99,\"coins\":5}");

            Assert.IsNull(service.Load(out string warning));
            StringAssert.Contains("newer", warning);
            Assert.IsTrue(service.NewerSave);
        }

        [Test]
        public void Load_NewerVersion_DoesNotFallBackToTheOlderBackup()
        {
            service.Write(DataWithCoins(1));
            service.Write(DataWithCoins(2));
            File.WriteAllText(PathOf(SaveService.FileName), Newer);

            Assert.IsNull(service.Load(out _));
            Assert.IsTrue(service.NewerSave);
        }

        [Test]
        public void Load_MainMissingAndBackupNewer_IsNewerToo()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.BackupFileName), Newer);

            Assert.IsNull(service.Load(out _));
            Assert.IsTrue(service.NewerSave);
        }

        [Test]
        public void Write_NeverOverwritesANewerSave()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), Newer);

            Assert.Throws<InvalidOperationException>(() => service.Write(DataWithCoins(3)));
            Assert.AreEqual(Newer, File.ReadAllText(PathOf(SaveService.FileName)));
        }

        [Test]
        public void Load_AfterTheUpdate_IsNoLongerNewer()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), Newer);
            service.Load(out _);
            File.WriteAllText(PathOf(SaveService.FileName), JsonUtility.ToJson(DataWithCoins(5)));

            Assert.AreEqual(5, service.Load(out _).coins);
            Assert.IsFalse(service.NewerSave);
        }

        const string Newer = "{\"version\":99,\"coins\":5}";

        [Test]
        public void Load_MainMissingButTempComplete_RestoresFromTemp()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.TempFileName), JsonUtility.ToJson(DataWithCoins(9)));

            SaveData loaded = service.Load(out string warning);

            Assert.AreEqual(9, loaded.coins);
            Assert.IsNotNull(warning);
        }

        [Test]
        public void Write_DamagedMainNeverOverwritesGoodBackup()
        {
            service.Write(DataWithCoins(1));
            service.Write(DataWithCoins(2));   // backup now holds 1
            File.WriteAllText(PathOf(SaveService.FileName), "damaged");

            service.Write(DataWithCoins(3));

            Assert.AreEqual(1, JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(SaveService.BackupFileName))).coins);
            Assert.AreEqual(3, service.Load(out _).coins);
        }

        [Test]
        public void Load_FileWithoutStorageList_GetsEmptyList()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(PathOf(SaveService.FileName), "{\"version\":1,\"coins\":4}");

            SaveData loaded = service.Load(out _);

            Assert.IsNotNull(loaded.storage);
            Assert.AreEqual(0, loaded.storage.Count);
            Assert.AreEqual(4, loaded.coins);
        }
    }
}
