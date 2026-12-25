using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Lineman without a scene: every warning can be walked out of, the concrete is always in reach before the beam of
    // the dish comes round, and his round has times to shoot him in.
    public class LinemanTests
    {
        const float Walk = LinemanMath.PlayerWalk, Body = 0.45f, React = 0.35f, Slow = 0.6f, Step = 0.05f;

        static List<LinemanAttack> Fight(float seconds, float distance, bool clear, bool dish, bool shotDown)
        {
            var plan = new LinemanPlan();
            if (dish)
                plan.WakeDish();
            var done = new List<LinemanAttack>();
            for (float now = 0f; now < seconds; now += Step)
            {
                LinemanAttack next = plan.Next(now, distance, clear);
                if (next == LinemanAttack.None)
                    continue;
                if (next == LinemanAttack.Wires && shotDown)
                {
                    now += 4f;
                    next = LinemanAttack.Open;
                }
                done.Add(next);
                now += LinemanMath.Busy(next);
                plan.Done(next, now);
            }
            return done;
        }

        [Test]
        public void HisRound_IsAlwaysTheSame()
        {
            CollectionAssert.AreEqual(new[] { LinemanAttack.Bolt, LinemanAttack.Cables, LinemanAttack.Bolt, LinemanAttack.Rest, LinemanAttack.Wires, LinemanAttack.Bolt },
                Fight(60f, 8f, true, false, false).Take(6));
            CollectionAssert.AreEqual(new[] { LinemanAttack.Bolt, LinemanAttack.Cables, LinemanAttack.Bolt, LinemanAttack.Rest, LinemanAttack.Open, LinemanAttack.Bolt },
                Fight(60f, 8f, true, false, true).Take(6));
        }

        [Test]
        public void TheDish_ComesAtOnce_ThenOnceInEveryRound()
        {
            List<LinemanAttack> fight = Fight(150f, 8f, true, true, false);
            Assert.AreEqual(LinemanAttack.Dish, fight[0]);
            Assert.AreEqual(LinemanAttack.Rest, fight[1]);
            for (int i = 1; i < fight.Count; i++)
                Assert.AreNotEqual(fight[i - 1], fight[i], "twice the same");
            Assert.GreaterOrEqual(fight.Count(a => a == LinemanAttack.Dish), 3);
        }

        [Test]
        public void BehindCover_TheRoundGoesOn()
        {
            List<LinemanAttack> fight = Fight(80f, 9f, false, false, false);
            Assert.IsFalse(fight.Contains(LinemanAttack.Bolt));
            Assert.IsTrue(fight.Contains(LinemanAttack.Cables) && fight.Contains(LinemanAttack.Wires));
            Assert.IsTrue(Fight(40f, 2f, true, false, false).Contains(LinemanAttack.Butt));
        }

        [Test]
        public void EveryWarning_CanBeWalkedOutOf()
        {
            Assert.LessOrEqual(LinemanMath.BoltHalf + Body, (LinemanMath.BoltLock - React) * Walk);
            Assert.Less(LinemanMath.BoltLock, LinemanMath.BoltAgain);
            Assert.LessOrEqual(LinemanMath.CableHalf + Body, (LinemanMath.CableGlow - React) * Walk);
            Assert.LessOrEqual(LinemanMath.DropRadius + Body, (LinemanMath.DropWarn - React) * Walk);
            // from where he uses it
            Assert.LessOrEqual(LinemanMath.ButtRadius + Body - 1.4f, (LinemanMath.ButtWarn - React) * Walk);
        }

        [Test]
        public void TheCables_LeaveRoomToStand()
        {
            // two metres before him there is no room, five metres before him there is
            float gap = 2f * 5f * Mathf.Sin(LinemanMath.CableDegrees * 0.5f * Mathf.Deg2Rad) - 2f * LinemanMath.CableHalf;
            Assert.Greater(gap, 2f * Body + 0.5f);
            Assert.Less(LinemanMath.CableDegrees * (LinemanMath.Cables - 1), 180f, "never all around");
        }

        [Test]
        public void TheConcrete_IsInReach_BeforeTheBeamComes([Values(-1f, 1f)] float side)
        {
            for (float r = 3f; r <= 22f; r += 1f)
                for (float a = 0f; a < 360f; a += 5f)
                {
                    Vector3 player = LinemanArena.Centre + LinemanMath.Turned(Vector3.forward, a) * r;
                    bool saved = false;
                    for (int i = 0; i < LinemanArena.Plinths && !saved; i++)
                    {
                        Vector3 plinth = LinemanArena.Plinth(i), outward = (plinth - LinemanArena.Centre).normalized, safe = plinth + outward * 1.3f;
                        // around the concrete, and around the block of the dish if it lies between
                        float way = BossMath.FlatDistance(player, safe) + 2f + (Vector3.Dot(player - LinemanArena.Centre, outward) < 0f ? 3f : 0f);
                        float turn = Mathf.Repeat((LinemanMath.Bearing(LinemanArena.Centre, plinth) - (a + 180f)) * side, 360f);
                        saved = Slow + way / Walk < LinemanMath.DishWarn + Mathf.Max(0f, turn - 8f) / LinemanMath.DishTurn;
                    }
                    Assert.IsTrue(saved, $"nowhere to go from {a}°, {r} m");
                }
        }

        [Test]
        public void BehindTheConcrete_ThereIsShadowForABody()
        {
            float behind = LinemanArena.PlinthRing + 1.3f;
            float shadow = LinemanArena.PlinthHalf * behind / LinemanArena.PlinthRing;
            Assert.Greater(shadow, Body + 0.3f);
        }

        [Test]
        public void TheSquare_IsTheOneOfTheMap()
        {
            var centre = new Vector2(LinemanArena.X, LinemanArena.Z);
            Assert.AreEqual(centre, SignalPlan.Of(SignalZone.WestDish).Center);
            Assert.AreEqual(LinemanArena.Centre.y, SignalPlan.GroundAt(centre.x, centre.y));
            Assert.AreEqual(LinemanArena.Home.y, SignalPlan.GroundAt(LinemanArena.Home.x, LinemanArena.Home.z));
            bool Placed(string piece, Vector3 at) => SignalLayout.Props.Any(p => p.Piece == piece && Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(at.x, at.z)) < 0.1f);
            for (int i = 0; i < LinemanArena.Masts; i++)
                Assert.IsTrue(Placed("LinePylon", LinemanArena.Mast(i)), $"mast {i}");
            for (int i = 0; i < LinemanArena.Plinths; i++)
                Assert.IsTrue(Placed("ConcreteTall", LinemanArena.Plinth(i)), $"concrete {i}");
        }

        [Test]
        public void HisRopes_RunFreeOfTheDish_AndHeShowsBothMasts()
        {
            for (int i = 0; i < LinemanArena.Masts; i++)
            {
                Vector3 a = LinemanArena.Mast(i), b = LinemanArena.Mast((i + 1) % LinemanArena.Masts);
                Assert.AreEqual(LinemanMath.FromMast, BossMath.FlatDistance(a, LinemanMath.OnRope(a, b, 0f)), 0.01f);
                Assert.AreEqual(LinemanMath.FromMast, BossMath.FlatDistance(b, LinemanMath.OnRope(a, b, 1f)), 0.01f);
                for (float t = 0f; t <= 1f; t += 0.05f)
                    Assert.Greater(BossMath.FlatDistance(LinemanArena.Centre, LinemanMath.OnRope(a, b, t)), 8f);
                Assert.Greater(LinemanMath.WireSeconds, LinemanMath.RopeSeconds(a, b) * 2f, "time to find and shoot a mast");
            }
        }

        [Test]
        public void HeClimbsTheNearestMast_ButNotTheOneBesideThePlayer()
        {
            var masts = new[] { LinemanArena.Mast(0), LinemanArena.Mast(1), LinemanArena.Mast(2) };
            Assert.AreEqual(1, LinemanMath.FirstMast(masts, masts[1] + Vector3.left * 5f, LinemanArena.Centre));
            Assert.AreNotEqual(1, LinemanMath.FirstMast(masts, LinemanArena.Centre, masts[1]));
        }
    }
}
