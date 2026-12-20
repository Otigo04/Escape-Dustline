using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SquadAlarmTests
    {
        [SetUp]
        public void SetUp() => NoiseBus.Clear();

        [TearDown]
        public void TearDown() => NoiseBus.Clear();

        [Test]
        public void ANoise_IsHeardInsideItsRadius_NotOutside()
        {
            NoiseBus.Emit(new Vector3(0f, 0f, 0f), 10f, 5f);
            Assert.IsTrue(NoiseBus.Heard(new Vector3(6f, 0f, 6f), 4f, out Vector3 at));
            Assert.AreEqual(Vector3.zero, at);
            Assert.IsFalse(NoiseBus.Heard(new Vector3(8f, 0f, 8f), 4f, out _));
        }

        [Test]
        public void AnOldNoise_IsNotHeardAgain()
        {
            NoiseBus.Emit(Vector3.zero, 10f, 5f);
            Assert.IsFalse(NoiseBus.Heard(Vector3.zero, 5f, out _), "only noises after 'since' count");
        }

        [Test]
        public void ASquadMateInAFight_CallsTheOthers_ToWhereThePlayerIs()
        {
            var members = new List<SquadAlarm.Member>
            {
                new SquadAlarm.Member { State = MindState.Routine, Position = Vector3.zero },
                new SquadAlarm.Member { State = MindState.Engaged, Position = Vector3.one, LastKnown = new Vector3(20f, 0f, 5f) },
            };

            Assert.IsTrue(SquadAlarm.Decide(members, 0f, out Vector3 at));
            Assert.AreEqual(new Vector3(20f, 0f, 5f), at);
        }

        [Test]
        public void ANoiseNearAnyMember_AlarmsTheSquad_AndQuietMeansNothing()
        {
            var members = new List<SquadAlarm.Member>
            {
                new SquadAlarm.Member { State = MindState.Routine, Position = new Vector3(50f, 0f, 50f) },
                new SquadAlarm.Member { State = MindState.Routine, Position = new Vector3(0f, 0f, 0f) },
            };

            Assert.IsFalse(SquadAlarm.Decide(members, 0f, out _));
            NoiseBus.Emit(new Vector3(3f, 0f, 0f), NoiseBus.PlayerShot, 1f);
            Assert.IsTrue(SquadAlarm.Decide(members, 0.5f, out Vector3 at));
            Assert.AreEqual(new Vector3(3f, 0f, 0f), at);
        }
    }
}
