using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class EnemyMindTests
    {
        static readonly Vector3 Post = new Vector3(10f, 0f, 10f);

        static MindSense At(float time, Vector3 position) => new MindSense { Time = time, Position = position };

        static MindSense Seeing(float time, Vector3 position, Vector3 player) =>
            new MindSense { Time = time, Position = position, SeesPlayer = true, PlayerPosition = player };

        [Test]
        public void AGuard_StandsAtItsPost_UntilItSeesThePlayer()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            mind.Tick(At(0f, Post));
            Assert.AreEqual(MindState.Routine, mind.State);
            Assert.IsFalse(mind.HasDestination);

            mind.Tick(Seeing(1f, Post, new Vector3(20f, 0f, 10f)));
            Assert.AreEqual(MindState.Engaged, mind.State);
            Assert.AreEqual(new Vector3(20f, 0f, 10f), mind.LastKnown);
        }

        [Test]
        public void AHit_StartsTheFight_EvenWithoutSeeingAnyone()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Camp, null);
            var sense = At(0f, Post);
            sense.WasHit = true;
            sense.PlayerPosition = new Vector3(0f, 0f, 0f);
            mind.Tick(sense);
            Assert.AreEqual(MindState.Engaged, mind.State);
        }

        [Test]
        public void ALostPlayer_IsSearchedFor_ThenTheEnemyGoesBack()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            var player = new Vector3(18f, 0f, 10f);
            mind.Tick(Seeing(0f, Post, player));

            // still chasing right after losing sight
            mind.Tick(At(EnemyMind.LoseAfter - 0.1f, Post));
            Assert.AreEqual(MindState.Engaged, mind.State);

            mind.Tick(At(EnemyMind.LoseAfter + 0.1f, Post));
            Assert.AreEqual(MindState.Search, mind.State);
            Assert.IsTrue(mind.HasDestination);
            Assert.AreEqual(player, mind.Destination);

            // search time is over
            mind.Tick(At(EnemyMind.LoseAfter + 0.2f + EnemyMind.SearchSeconds, player));
            Assert.AreEqual(MindState.Return, mind.State);
            Assert.AreEqual(Post, mind.Destination);

            // back at the post
            mind.Tick(At(30f, Post));
            Assert.AreEqual(MindState.Routine, mind.State);
        }

        [Test]
        public void AnAlarm_SendsTheEnemyToTheSpot_ThenItSearchesThere()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            var spot = new Vector3(30f, 0f, 30f);
            mind.Alarm(spot);
            mind.Tick(At(0f, Post));
            Assert.AreEqual(MindState.Alerted, mind.State);
            Assert.AreEqual(spot, mind.Destination);

            mind.Tick(At(5f, spot + new Vector3(0.5f, 0f, 0f)));
            Assert.AreEqual(MindState.Search, mind.State);
        }

        [Test]
        public void AnAlarm_DoesNotPullAFighterAway()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            mind.Tick(Seeing(0f, Post, new Vector3(15f, 0f, 10f)));
            mind.Alarm(new Vector3(-30f, 0f, -30f));
            mind.Tick(Seeing(0.5f, Post, new Vector3(15f, 0f, 10f)));
            Assert.AreEqual(MindState.Engaged, mind.State);
        }

        [Test]
        public void APatrol_WalksItsWaypoints_InALoop_WithAPauseAtEach()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(10f, 0f, 0f);
            var mind = new EnemyMind(a, SquadRoutine.Patrol, new[] { a, b });

            mind.Tick(At(0f, a));
            Assert.AreEqual(MindState.Routine, mind.State);
            // waits at the first point
            Assert.IsFalse(mind.HasDestination);

            mind.Tick(At(EnemyMind.PatrolPause + 0.1f, a));
            Assert.AreEqual(b, mind.Destination);

            mind.Tick(At(10f, b));
            Assert.IsFalse(mind.HasDestination, "pauses at b");
            mind.Tick(At(10f + EnemyMind.PatrolPause + 0.1f, b));
            Assert.AreEqual(a, mind.Destination, "and turns back to a");
        }

        [Test]
        public void APatrol_ReturnsToTheNearestWaypoint()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(20f, 0f, 0f);
            var mind = new EnemyMind(a, SquadRoutine.Patrol, new[] { a, b });
            mind.Tick(Seeing(0f, new Vector3(18f, 0f, 3f), new Vector3(25f, 0f, 3f)));
            mind.Tick(At(EnemyMind.LoseAfter + 0.1f, new Vector3(18f, 0f, 3f)));
            mind.Tick(At(EnemyMind.LoseAfter + 0.2f + EnemyMind.SearchSeconds, new Vector3(19f, 0f, 2f)));
            Assert.AreEqual(MindState.Return, mind.State);
            Assert.AreEqual(b, mind.Destination);
        }
    
        [Test]
        public void ABlockedWay_CountsAsArrived_SoNobodyHangsForever()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            mind.Alarm(new Vector3(30f, 0f, 30f));
            mind.Tick(At(0f, Post));
            Assert.AreEqual(MindState.Alerted, mind.State);

            var stuck = At(3f, new Vector3(25f, 0f, 25f));
            stuck.Blocked = true;
            mind.Tick(stuck);
            Assert.AreEqual(MindState.Search, mind.State);

            mind.Tick(At(3f + EnemyMind.SearchSeconds + 0.1f, new Vector3(25f, 0f, 25f)));
            Assert.AreEqual(MindState.Return, mind.State);
            var blockedHome = At(20f, new Vector3(15f, 0f, 15f));
            blockedHome.Blocked = true;
            mind.Tick(blockedHome);
            Assert.AreEqual(MindState.Routine, mind.State);

            // and stays there instead of pushing on towards the old post
            mind.Tick(At(21f, new Vector3(15f, 0f, 15f)));
            Assert.IsFalse(mind.HasDestination);
        }

        [Test]
        public void AnAlarmSpot_IsReachedFromALittleFurtherAway_ThanAPost()
        {
            var mind = new EnemyMind(Post, SquadRoutine.Guard, null);
            mind.Alarm(new Vector3(30f, 0f, 30f));
            mind.Tick(At(0f, Post));
            mind.Tick(At(5f, new Vector3(28.4f, 0f, 30f)));
            Assert.AreEqual(MindState.Search, mind.State);
        }
    }
}
