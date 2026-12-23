using Dustline.Combat;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The clock of the town hall: when it strikes, what it drowns, which door it opens.
    public class TownClockTests
    {
        const float First = OldTownPlan.FirstBell, Every = OldTownPlan.BellEvery;

        [SetUp]
        [TearDown]
        public void Quiet() => NoiseBus.Clear();

        [Test]
        public void Strikes_CountUpFromTheFirstBell()
        {
            Assert.AreEqual(0, BellTimes.Strikes(0f));
            Assert.AreEqual(0, BellTimes.Strikes(First - 0.1f));
            Assert.AreEqual(1, BellTimes.Strikes(First));
            Assert.AreEqual(1, BellTimes.Strikes(First + Every - 0.1f));
            Assert.AreEqual(3, BellTimes.Strikes(First + 2f * Every + 0.1f));
        }

        [Test]
        public void NextIn_RunsDownToEveryStroke()
        {
            Assert.AreEqual(First, BellTimes.NextIn(0f), 0.01f);
            Assert.AreEqual(1f, BellTimes.NextIn(First - 1f), 0.01f);
            Assert.AreEqual(Every - 5f, BellTimes.NextIn(First + 5f), 0.01f);
            Assert.AreEqual(1f, BellTimes.NextIn(First + Every - 1f), 0.01f);
        }

        [Test]
        public void Rings_OnlyAfterAStroke()
        {
            Assert.IsFalse(BellTimes.Ringing(0f));
            Assert.IsFalse(BellTimes.Ringing(First - 0.1f));
            Assert.IsTrue(BellTimes.Ringing(First + 0.1f));
            Assert.IsTrue(BellTimes.Ringing(First + OldTownPlan.BellSeconds - 0.1f));
            Assert.IsFalse(BellTimes.Ringing(First + OldTownPlan.BellSeconds + 0.1f));
        }

        [Test]
        public void Hands_MeetTheHourAtTheStroke()
        {
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, BellTimes.Minute(First - 0.01f)), 1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, BellTimes.Minute(First + 0.01f)), 1f);
            Assert.AreEqual(30f, Mathf.DeltaAngle(BellTimes.Hour(First), BellTimes.Hour(First + Every)), 0.1f);
        }

        [Test]
        public void WhileItRings_NoShotIsHeard()
        {
            NoiseBus.MuteAround(Vector3.zero, float.PositiveInfinity, OldTownPlan.BellSeconds, 100f);
            NoiseBus.Emit(Vector3.one, 60f, 105f);
            Assert.IsFalse(NoiseBus.Heard(Vector3.zero, 90f, out _));
            NoiseBus.Emit(Vector3.one, 60f, 100f + OldTownPlan.BellSeconds + 0.1f);
            Assert.IsTrue(NoiseBus.Heard(Vector3.zero, 90f, out _));
        }

        [Test]
        public void MuteAround_DrownsOnlyItsPlace()
        {
            NoiseBus.MuteAround(Vector3.zero, 10f, 5f, 100f);
            Assert.IsTrue(NoiseBus.IsMuted(new Vector3(6f, 4f, 6f), 101f));
            Assert.IsFalse(NoiseBus.IsMuted(new Vector3(12f, 0f, 0f), 101f));
            Assert.IsFalse(NoiseBus.IsMuted(Vector3.zero, 106f));
        }

        [Test]
        public void Doors_OpenOneAfterTheOther()
        {
            for (int stroke = 1; stroke <= 6; stroke++)
                for (int door = 0; door < HourDoorRules.Doors; door++)
                    Assert.AreEqual((stroke - 1) % HourDoorRules.Doors == door, HourDoorRules.Left(door, stroke, 1f) > 0f);
            Assert.AreEqual(0f, HourDoorRules.Left(0, 0, float.PositiveInfinity));
            Assert.AreEqual(0f, HourDoorRules.Left(0, 1, OldTownPlan.HourDoorSeconds + 0.1f));
        }

        [Test]
        public void OpensIn_KnowsTheStrokeOfEveryDoor()
        {
            Assert.AreEqual(20f, HourDoorRules.OpensIn(0, 0, float.PositiveInfinity, 20f), 0.01f);
            Assert.AreEqual(20f + Every, HourDoorRules.OpensIn(1, 0, float.PositiveInfinity, 20f), 0.01f);
            Assert.AreEqual(0f, HourDoorRules.OpensIn(0, 1, 5f, Every - 5f), 0.01f);
            // it has just shut: once round
            Assert.AreEqual(100f + (HourDoorRules.Doors - 1) * Every, HourDoorRules.OpensIn(0, 1, Every - 100f, 100f), 0.01f);
        }

        [Test]
        public void NobodyIsLockedIn_AndNobodyIsCrushed()
        {
            Assert.IsTrue(HourDoorRules.Open(false, false, true, false), "from inside it always opens");
            Assert.IsTrue(HourDoorRules.Open(false, true, false, true), "not while somebody stands in it");
            Assert.IsFalse(HourDoorRules.Open(false, false, false, true), "standing before it does not open it");
            Assert.IsFalse(HourDoorRules.Open(false, true, false, false));
        }

        [Test]
        public void EveryHourDoor_HasItsRoomInTheTown()
        {
            Assert.AreEqual(HourDoorRules.Doors, OldTownLayout.HourVaults.Length);
            foreach (OldTownLayout.Vault vault in OldTownLayout.HourVaults)
                Assert.IsFalse(OldTownPlan.InTunnel(vault.Door), vault.Id);
        }
    }
}
