using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine.SceneManagement;

namespace Dustline.Tests
{
    public class RaidDiceTests
    {
        static Scene Here => SceneManager.GetActiveScene();

        [Test]
        public void SameSeed_GivesTheSameRaid()
        {
            RaidDice.Begin(Here, 77);
            int camps = RaidDice.Of(Here, "camps").Next(), crate = RaidDice.Of(Here, "loot").Next(), next = RaidDice.Of(Here, "loot").Next();
            RaidDice.Begin(Here, 77);
            // the other way round: one strand does not disturb the other
            Assert.AreEqual(crate, RaidDice.Of(Here, "loot").Next());
            Assert.AreEqual(next, RaidDice.Of(Here, "loot").Next());
            Assert.AreEqual(camps, RaidDice.Of(Here, "camps").Next());
            Assert.AreNotEqual(crate, next);
        }

        [Test]
        public void Mix_IsTheSameOnEveryDevice_AndSpreads()
        {
            var seen = new HashSet<int>();
            for (int seed = 1; seed <= 100; seed++)
                for (int number = 0; number < 100; number++)
                    seen.Add(RaidDice.Mix(seed, "loot", number));
            Assert.Greater(seen.Count, 9990);
            Assert.AreEqual(1809925267, RaidDice.Mix(77, "loot", 3), "worked out by hand, not by this device");
            Assert.AreNotEqual(RaidDice.Mix(1, "keys", 0), RaidDice.Mix(1, "loot", 0));
        }

        [Test]
        public void Strands_AreFair_AcrossRaids()
        {
            // the first roll of neighbouring seeds, as a raid takes it: every tenth of the range about equally often
            var tenths = new int[10];
            for (int seed = 1; seed <= 10000; seed++)
                tenths[(int)(new System.Random(RaidDice.Mix(seed, "keys", 0)).NextDouble() * 10)]++;
            foreach (int n in tenths)
                Assert.That(n, Is.InRange(850, 1150));
        }
    }
}
