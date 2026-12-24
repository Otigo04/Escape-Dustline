using Dustline.Combat;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Enemies and their dead (Enemies/Bodies): who notices, once per squad, never through a wall, and what they do then.
    public class BodyWatchTests
    {
        static readonly Vector3 Eye = Vector3.zero;

        static BodyLedger.Body Look(BodyLedger ledger, object squad, BodyLedger.Line line = null, Faction side = Faction.Raider, float sight = 14f)
        {
            int lines = 2;
            return ledger.Look(squad, side, Eye, Vector3.forward, sight, line, ref lines);
        }

        [Test]
        public void Seen_InFrontAndNear_NotBehindOrFar()
        {
            Assert.IsTrue(BodyRules.InView(Eye, Vector3.forward, new Vector3(3f, 0f, 9f), 14f));
            Assert.IsFalse(BodyRules.InView(Eye, Vector3.forward, new Vector3(3f, 0f, 19f), 14f));
            Assert.IsFalse(BodyRules.InView(Eye, Vector3.forward, new Vector3(0f, 0f, -9f), 14f));
            Assert.IsTrue(BodyRules.InView(Eye, Vector3.forward, new Vector3(0f, 0f, -2f), 14f), "at his feet");
        }

        [Test]
        public void ABody_TellsASquadOnlyOnce_ButEverySquad()
        {
            var ledger = new BodyLedger();
            object a = new object(), b = new object();
            BodyLedger.Body body = ledger.Add(new Vector3(0f, 0f, 8f), Faction.Raider, null);
            Assert.AreSame(body, Look(ledger, a));
            Assert.IsNull(Look(ledger, a));
            Assert.AreSame(body, Look(ledger, b));
            Assert.IsNull(Look(ledger, b));
            BodyLedger.Body second = ledger.Add(new Vector3(1f, 0f, 8f), Faction.Raider, null);
            Assert.AreSame(second, Look(ledger, a), "another body is news");
        }

        [Test]
        public void AWall_HidesABody_UntilTheWayIsFree()
        {
            var ledger = new BodyLedger();
            object squad = new object();
            BodyLedger.Body body = ledger.Add(new Vector3(0f, 0f, 8f), Faction.Raider, null);
            Assert.IsNull(Look(ledger, squad, (eye, at) => false));
            Assert.IsFalse(ledger.Knows(squad, body));
            Assert.AreSame(body, Look(ledger, squad, (eye, at) => true));
        }

        [Test]
        public void TheOtherSide_DoesNotCare()
        {
            var ledger = new BodyLedger();
            ledger.Add(new Vector3(0f, 0f, 8f), Faction.Scavenger, null);
            Assert.IsNull(Look(ledger, new object()));
        }

        [Test]
        public void ALook_AsksForFewLines_AndTheListStaysShort()
        {
            var ledger = new BodyLedger();
            for (int i = 0; i < BodyLedger.Most * 2; i++)
                ledger.Add(new Vector3(0f, 0f, 5f), Faction.Raider, null);
            Assert.AreEqual(BodyLedger.Most, ledger.Count);
            int asked = 0;
            Look(ledger, new object(), (eye, at) => { asked++; return false; });
            Assert.AreEqual(2, asked);
        }

        [Test]
        public void TheSearch_GoesTowardsTheShot_NotOntoTheShooter()
        {
            var body = new Vector3(5f, 0f, 5f);
            foreach (float far in new[] { 8f, 30f })
            {
                Vector3 shooter = body + Vector3.right * far;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 at = BodyRules.Further(body, shooter, i, 3);
                    Assert.Greater(at.x, body.x + 3f);
                    Assert.LessOrEqual(Vector3.Distance(at, body), BodyRules.TowardsShot + 0.01f);
                    Assert.Greater(Vector3.Distance(at, shooter), 1.9f);
                }
            }
            Assert.Greater(Vector3.Distance(BodyRules.Further(body, null, 0, 2), BodyRules.Further(body, null, 1, 2)), BodyRules.AroundBody, "everybody another side");
        }

        // ----- what the mind makes of it -----

        static MindSense At(float time, Vector3 position, bool sees = false) => new MindSense { Time = time, Position = position, SeesPlayer = sees, PlayerPosition = new Vector3(50f, 0f, 0f) };

        [Test]
        public void Mind_GoesThere_LooksFurther_GoesHomeAndIsWary()
        {
            var mind = new EnemyMind(Vector3.zero, SquadRoutine.Guard, null);
            Vector3 body = new Vector3(0f, 0f, 10f), further = new Vector3(8f, 0f, 14f);
            mind.Tick(At(0f, Vector3.zero));
            mind.Investigate(body, further, 6f, 60f);
            Assert.IsFalse(mind.IsIdle, "does not fall asleep now");
            mind.Tick(At(1f, Vector3.zero));
            Assert.AreEqual(MindState.Alerted, mind.State);
            Assert.IsTrue(mind.Careful);
            Assert.AreEqual(body, mind.Destination);
            mind.Tick(At(5f, body));
            Assert.AreEqual(MindState.Search, mind.State);
            mind.Tick(At(10f, body));
            Assert.AreEqual(MindState.Search, mind.State);
            mind.Tick(At(11.1f, body));
            Assert.AreEqual(further, mind.Destination);
            Assert.IsTrue(mind.Careful);
            mind.Tick(At(15f, further));
            mind.Tick(At(21.1f, further));
            Assert.AreEqual(MindState.Return, mind.State);
            Assert.IsFalse(mind.Careful);
            Assert.IsTrue(mind.IsWary(30f));
            Assert.IsFalse(mind.IsWary(90f));
        }

        [Test]
        public void Mind_ThePlayerAndANoise_ComeFirst()
        {
            var mind = new EnemyMind(Vector3.zero, SquadRoutine.Guard, null);
            mind.Investigate(new Vector3(0f, 0f, 10f), null, 6f, 60f);
            mind.Tick(At(0f, Vector3.zero, sees: true));
            Assert.AreEqual(MindState.Engaged, mind.State);
            Assert.IsFalse(mind.Careful);
            Assert.IsFalse(mind.CanInvestigate);

            mind = new EnemyMind(Vector3.zero, SquadRoutine.Guard, null);
            mind.Investigate(new Vector3(0f, 0f, 10f), new Vector3(0f, 0f, 20f), 6f, 60f);
            mind.Tick(At(0f, Vector3.zero));
            var noise = new Vector3(20f, 0f, 0f);
            mind.Alarm(noise);
            mind.Tick(At(1f, Vector3.zero));
            Assert.AreEqual(noise, mind.Destination);
            Assert.IsFalse(mind.Careful);
            mind.Tick(At(2f, noise));
            mind.Tick(At(2f + EnemyMind.SearchSeconds + 0.1f, noise));
            Assert.AreEqual(MindState.Return, mind.State, "the second place is forgotten");
        }
    }
}
