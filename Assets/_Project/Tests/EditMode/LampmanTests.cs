using System.Collections.Generic;
using System.Reflection;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Lampman without a scene: a round has quiet times to shoot him in, every warning can be walked or dodged out of,
    // rocks stop his light, and in Eternal Death there is always a stone in reach.
    public class LampmanTests
    {
        const float Walk = LampmanMath.PlayerWalk, Body = 0.45f, React = 0.35f;
        const float DodgeSpeed = 6f, DodgeSafe = 0.3f;
        const float Step = 0.05f;

        static List<(float at, LampmanAttack attack)> Fight(float seconds, float distance, bool clear = true, int seed = 7)
        {
            var plan = new LampmanPlan(seed);
            var done = new List<(float, LampmanAttack)>();
            for (float now = 0f; now < seconds; now += Step)
            {
                LampmanAttack next = plan.Next(now, distance, clear);
                if (next == LampmanAttack.None)
                    continue;
                done.Add((now, next));
                now += LampmanMath.Busy(next);
                plan.Done(next, now);
            }
            return done;
        }

        // ----- the round -----

        [Test]
        public void Gun_ShootsAtTheHeightOfAPerson()
        {
            Assert.That(LampmanMath.GunHeight, Is.InRange(0.8f, 1.7f), "level bullets of a giant pass over the player");
        }

        // From the barrel at his right side, high over the ground, down to the body of the player in the shown direction.
        [Test]
        public void Gun_ShootsFromTheBarrel_AtTheBody([Values(1.5f, 3f, 6f, 9f, 12f)] float distance)
        {
            var feet = new Vector3(4f, 2f, -3f);
            Vector3 way = Vector3.forward, barrel = feet + new Vector3(0.8f, 2.1f, 1.6f);
            (Vector3 from, Vector3 to) = LampmanMath.GunShot(barrel, feet, way, distance);
            Assert.AreEqual(barrel.x, from.x, 1e-4f, "not out of his belly");
            Assert.AreEqual(barrel.y, from.y, 1e-4f);
            Assert.Less(from.z, feet.z + distance, "nobody stands behind the barrel");
            float t = (feet.z + distance - from.z) / to.z;
            Vector3 there = from + to * t;
            Assert.AreEqual(feet.x, there.x, 0.01f);
            Assert.AreEqual(feet.y + LampmanMath.GunHeight, there.y, 0.01f);
        }

        [Test]
        public void HeBeginsWithTheGun_AndEverythingComes([Values(0, 1, 2, 3, 4, 5)] int seed)
        {
            var fight = Fight(90f, 8f, seed: seed);
            Assert.AreEqual(LampmanAttack.Guns, fight[0].attack);
            foreach (LampmanAttack kind in new[] { LampmanAttack.Reload, LampmanAttack.Beam, LampmanAttack.Sweep, LampmanAttack.Barrage, LampmanAttack.Cool })
                Assert.IsTrue(fight.Exists(a => a.attack == kind), $"{kind} never comes");
            for (int i = 1; i < fight.Count; i++)
                Assert.AreNotEqual(fight[i - 1].attack, fight[i].attack, "twice the same");
        }

        [Test]
        public void QuietTimes_ComeOften_AndAreLongEnoughToShoot([Values(6f, 10f)] float distance, [Values(true, false)] bool clear)
        {
            float last = 0f, quiet = 0f;
            foreach (var a in Fight(120f, distance, clear))
            {
                if (!LampmanPlan.IsQuiet(a.attack))
                    continue;
                Assert.LessOrEqual(a.at - last, 19f, $"no rest before {a.at:0} s");
                last = a.at + LampmanMath.Busy(a.attack);
                quiet += LampmanMath.Busy(a.attack);
                Assert.GreaterOrEqual(LampmanMath.Busy(a.attack), 2.5f);
                Assert.That(LampmanMath.FactorOf(a.attack), Is.InRange(1f, 1.3f));
            }
            Assert.GreaterOrEqual(quiet, 18f);
            Assert.AreEqual(1f, LampmanMath.FactorOf(LampmanAttack.Beam));
        }

        [Test]
        public void BehindARock_TheRoundGoesOn_WithoutTheGun()
        {
            var fight = Fight(60f, 9f, false);
            Assert.IsFalse(fight.Exists(a => a.attack == LampmanAttack.Guns || a.attack == LampmanAttack.Reload));
            Assert.IsTrue(fight.Exists(a => a.attack == LampmanAttack.Barrage));
            float free = 0f;
            foreach (var a in fight)
            {
                Assert.LessOrEqual(a.at - free, 3.2f);
                free = a.at + LampmanMath.Busy(a.attack);
            }
        }

        [Test]
        public void SomebodyClose_GetsTheBox_ButNotInTheQuietTimes()
        {
            Assert.IsTrue(Fight(30f, 2f).Exists(a => a.attack == LampmanAttack.Slam));
            Assert.IsFalse(Fight(60f, 5f).Exists(a => a.attack == LampmanAttack.Slam));
        }

        [Test]
        public void SameSeed_SameFight_AndResetBeginsWithTheGun()
        {
            CollectionAssert.AreEqual(Fight(60f, 8f, seed: 3), Fight(60f, 8f, seed: 3));
            var plan = new LampmanPlan(1);
            plan.Next(0f, 8f, true);
            plan.Done(plan.Next(1f, 8f, true), 5f);
            Assert.AreEqual(LampmanAttack.Reload, plan.Next(6f, 8f, true));
            plan.Reset();
            Assert.AreEqual(LampmanAttack.None, plan.Next(7f, 8f, true));
            Assert.AreEqual(LampmanAttack.Guns, plan.Next(8f, 8f, true));
        }

        [Test]
        public void EternalDeath_ComesAtHalf_Once()
        {
            var gate = new PhaseGate();
            Assert.IsFalse(gate.Advance(0.51f, LampmanPlan.Phases));
            Assert.IsTrue(gate.Advance(0.5f, LampmanPlan.Phases));
            Assert.IsFalse(gate.Advance(0.9f, LampmanPlan.Phases));
            Assert.IsFalse(gate.Advance(0.1f, LampmanPlan.Phases));
        }

        // ----- the warnings are enough -----

        [Test]
        public void Shells_AndTheBox_CanBeWalkedOutOf()
        {
            Assert.LessOrEqual(LampmanMath.ShellRadius + Body, (LampmanMath.ShellWarn - React) * Walk);
            // from where he uses it
            Assert.LessOrEqual(LampmanMath.SlamRadius + Body - 1.4f, (LampmanMath.SlamWarn - React) * Walk);
            // the ones round him leave the way out of his own ring open
            Assert.GreaterOrEqual(LampmanMath.ShellNear, LampmanMath.ShellRadius * 2f + 2f * Body - 0.2f);
        }

        [Test]
        public void TheBeam_LiesStillLongEnoughToWalkOutOfIt()
        {
            Assert.LessOrEqual(LampmanMath.BeamHalf + Body, (LampmanMath.BeamLock - React) * Walk);
            Assert.Less(LampmanMath.BeamLock, LampmanMath.BeamAgain);
        }

        [Test]
        public void TheGun_CanBeSteppedOutOf([Values(3f, 6f, 9f, 12f)] float distance)
        {
            // half the cone where the bullets really go, and the time until the first is there; a roll counts
            float half = Mathf.Tan(LampmanMath.GunCone * 0.42f * Mathf.Deg2Rad) * distance + Body;
            Assert.LessOrEqual(half, (LampmanMath.GunLock + distance / 19f - 0.2f) * DodgeSpeed);
        }

        // The slow beam against somebody who sees it start and walks away from it, or rolls through it.
        [Test]
        public void TheSweep_IsOutwalkedClose_AndRolledThroughFarOff([Values(3f, 5f, 7f, 10f, 14f)] float distance)
        {
            float perSecond = LampmanMath.SweepTurn * Mathf.Deg2Rad * distance;
            // rolled through: from edge to edge while nothing hurts
            bool roll = (LampmanMath.BeamHalf * 2f + 0.3f) / (DodgeSpeed + perSecond) <= DodgeSafe;
            bool walked = true;
            float angle = 0f;
            for (float t = -LampmanMath.SweepWarn; t < LampmanMath.SweepSeconds; t += Step)
            {
                if (t > -LampmanMath.SweepWarn + React)
                    angle = Mathf.Min(120f, angle + Walk / distance * Mathf.Rad2Deg * Step);
                float off = Mathf.DeltaAngle(LampmanMath.SweepAngle(Mathf.Max(0f, t)), angle) * Mathf.Deg2Rad * distance;
                if (t >= 0f && off < LampmanMath.BeamHalf + 0.1f)
                    walked = false;
            }
            Assert.IsTrue(roll, "rolled through");
            Assert.IsTrue(walked, "walked away from");
        }

        // ----- Eternal Death -----

        static IEnumerable<List<Vector3>> LeftOver()
        {
            Vector3[] all = MinePlan.EternalStones;
            for (int a = 0; a < all.Length; a++)
                for (int b = a; b < all.Length; b++)
                {
                    var left = new List<Vector3>(all);
                    left.Remove(all[a]);
                    left.Remove(all[b]);
                    yield return left;
                }
            yield return new List<Vector3>(all);
        }

        // The real shortest way of every point of the arena to a place behind a stone, round stones and boss.
        [Test]
        public void FromEveryPoint_AStoneIsInReach_WhicheverAreGone()
        {
            const float Cell = 0.5f;
            const int Half = 42;
            Vector3 home = MinePlan.BossHome;
            MinePlan.Chamber hall = MinePlan.Of(MineZone.GreatDark);
            Vector3 At(int x, int z) => new Vector3(hall.Center.x + (x - Half) * Cell, 0f, hall.Center.y + (z - Half) * Cell);
            foreach (List<Vector3> stones in LeftOver())
            {
                const int Side = Half * 2 + 1;
                var way = new float[Side, Side];
                var free = new bool[Side, Side];
                var queue = new Queue<(int, int)>();
                for (int x = 0; x < Side; x++)
                    for (int z = 0; z < Side; z++)
                    {
                        Vector3 p = At(x, z);
                        way[x, z] = float.PositiveInfinity;
                        free[x, z] = BossMath.FlatDistance(p, At(Half, Half)) <= hall.Radius.x - 1.2f && BossMath.FlatDistance(p, home) > 1.4f
                                     && stones.TrueForAll(s => BossMath.FlatDistance(p, s) > MinePlan.StoneRadius + Body);
                        if (!free[x, z] || !stones.Exists(s => LampmanMath.Covered(home, p, s, MinePlan.StoneRadius, LampmanMath.ShadowMargin)))
                            continue;
                        way[x, z] = 0f;
                        queue.Enqueue((x, z));
                    }
                Assert.Greater(queue.Count, 0);
                while (queue.Count > 0)
                {
                    (int x, int z) = queue.Dequeue();
                    for (int i = -2; i <= 2; i++)
                        for (int k = -2; k <= 2; k++)
                        {
                            int nx = x + i, nz = z + k;
                            if (nx < 0 || nz < 0 || nx >= Side || nz >= Side || !free[nx, nz])
                                continue;
                            float next = way[x, z] + Mathf.Sqrt(i * i + k * k) * Cell;
                            if (next >= way[nx, nz] - 1e-3f)
                                continue;
                            way[nx, nz] = next;
                            queue.Enqueue((nx, nz));
                        }
                }
                for (int x = 0; x < Side; x++)
                    for (int z = 0; z < Side; z++)
                    {
                        if (!free[x, z])
                            continue;
                        float pause = LampmanMath.Pause(LampmanMath.WayToCover(At(x, z), home, stones, MinePlan.StoneRadius));
                        float time = pause + LampmanMath.AimSeconds - LampmanMath.React;
                        Assert.LessOrEqual(way[x, z] / Walk, time + 0.05f, $"{stones.Count} stones, from {At(x, z)}: {way[x, z]:0.0} m");
                    }
            }
        }

        [Test]
        public void ThePause_IsShort_ForWhoeverStandsBesideAStone()
        {
            var stones = new List<Vector3>(MinePlan.EternalStones);
            Vector3 home = MinePlan.BossHome, behind = stones[0] + (stones[0] - home).normalized * 2f;
            Assert.AreEqual(LampmanMath.ShortestPause, LampmanMath.Pause(LampmanMath.WayToCover(behind, home, stones, MinePlan.StoneRadius)));
            Assert.LessOrEqual(LampmanMath.Pause(1000f), LampmanMath.LongestPause);
            Assert.AreEqual(5, LampmanMath.Count(0f));
            Assert.AreEqual(1, LampmanMath.Count(4.99f));
        }

        [Test]
        public void BehindAStoneIsSafe_BesideItIsNot()
        {
            const float r = MinePlan.StoneRadius;
            foreach (Vector3 stone in MinePlan.EternalStones)
            {
                Vector3 home = MinePlan.BossHome, away = (stone - home).normalized, side = Vector3.Cross(Vector3.up, away);
                Assert.IsTrue(LampmanMath.Covered(home, stone + away * (r + Body), stone, r));
                Assert.IsTrue(LampmanMath.Covered(home, stone + away * (r + Body) + side * 0.8f, stone, r));
                Assert.IsFalse(LampmanMath.Covered(home, stone + side * (r + Body), stone, r), "beside it");
                Assert.IsFalse(LampmanMath.Covered(home, stone - away * (r + Body), stone, r), "in front of it");
                Assert.IsFalse(LampmanMath.Covered(home, home - away * 6f, stone, r), "on the other side of him");
            }
        }

        // Longer than a roll keeps anybody safe, and no second one in it.
        [Test]
        public void NobodyRollsThroughIt() => Assert.Greater(LampmanMath.DeathStands, DodgeSafe + 0.3f);

        [Test]
        public void TheStones_StandApart_AndInTheHall()
        {
            Vector3[] all = MinePlan.EternalStones;
            Assert.GreaterOrEqual(all.Length, LampmanMath.DeathShots * 2);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.GreaterOrEqual(MinePlan.Depth(all[i].x, all[i].z), MinePlan.StoneRadius + 2f * Body);
                for (int k = 0; k < i; k++)
                    Assert.Greater(Vector3.Distance(all[i], all[k]), MinePlan.StoneRadius * 2f + 2f);
            }
        }

        // Real colliders: a rock of the arena stops the light, and a stone comes, goes and leaves nothing.
        [Test]
        public void ARockStopsTheLight_SinksAndComesBack()
        {
            var at = new Vector3(500f, 0f, 500f);
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            try
            {
                rock.transform.position = at;
                rock.transform.localScale = new Vector3(4f, 3.2f, 4f);
                Physics.SyncTransforms();
                float Free() => AbilityFx.FreeWay(at + new Vector3(0f, 1.1f, -10f), Vector3.forward, 26f, 0.12f);
                Assert.That(Free(), Is.InRange(7f, 8.5f), "the light goes through the rock");
                LampmanStone great = LampmanStone.Of(rock, MinePlan.ArenaRockRadius, MinePlan.ArenaRockHeight);
                great.Set(false);
                Physics.SyncTransforms();
                Assert.AreEqual(26f, Free(), 0.01f);
                Assert.IsFalse(rock.GetComponent<Renderer>().enabled);
                great.Set(true);
                Physics.SyncTransforms();
                Assert.That(Free(), Is.InRange(7f, 8.5f));
                Assert.AreEqual(at, rock.transform.position);
                Assert.IsTrue(rock.GetComponent<Renderer>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(rock);
            }
        }

        // The rocks of the arena carry a box for colliding that nobody may see: it showed as a grey block once they came back.
        [Test]
        public void TheBoxOfARock_StaysUnseen_WhenItComesBack()
        {
            var rock = new GameObject("Arena Rock");
            GameObject look = GameObject.CreatePrimitive(PrimitiveType.Sphere), box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                look.transform.SetParent(rock.transform, false);
                box.transform.SetParent(rock.transform, false);
                box.name = "COL_Rock";
                box.GetComponent<Renderer>().enabled = false;
                LampmanStone great = LampmanStone.Of(rock, MinePlan.ArenaRockRadius, MinePlan.ArenaRockHeight);
                great.Set(false);
                Assert.IsFalse(box.GetComponent<Collider>().enabled);
                great.Set(true);
                Assert.IsTrue(look.GetComponent<Renderer>().enabled);
                Assert.IsTrue(box.GetComponent<Collider>().enabled);
                Assert.IsFalse(box.GetComponent<Renderer>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(rock);
            }
        }

        // In the middle of the second aim he is gone: light, rocks and stones are as before.
        [Test]
        public void WhenItStops_EverythingIsAsBefore()
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            MineGloom.Reset();
            var go = new GameObject("Lampman");
            var rock = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            GameObject risen = null;
            try
            {
                // Awake does not run here: only what the stop touches is there
                var boss = go.AddComponent<LampmanBoss>();
                object Of(string field) => typeof(LampmanBoss).GetField(field, Hidden).GetValue(boss);
                LampmanStone great = LampmanStone.Of(rock, MinePlan.ArenaRockRadius, MinePlan.ArenaRockHeight);
                great.Set(false);
                ((List<LampmanStone>)Of("rocks")).Add(great);
                LampmanStone stone = LampmanStone.Create(null, Vector3.right * 9f, MinePlan.StoneRadius, MinePlan.StoneHeight, 0f);
                stone.Set(true);
                ((List<LampmanStone>)Of("stones")).Add(stone);
                risen = GameObject.Find("Eternal Stone");
                FieldInfo death = typeof(LampmanBoss).GetField("death", Hidden);
                death.SetValue(boss, System.Enum.Parse(death.FieldType, "Aim"));
                MineGloom.Ask("lampman", LampmanMath.Gloom);
                Assert.IsTrue(boss.IsInvulnerable);

                typeof(LampmanBoss).GetMethod("StopEternal", Hidden).Invoke(boss, new object[] { true });
                Assert.AreEqual(0f, MineGloom.Wanted);
                Assert.IsTrue(great.Stands);
                Assert.IsTrue(rock.GetComponent<Renderer>().enabled && rock.GetComponent<Collider>().enabled);
                Assert.IsFalse(stone.Exists);
                Assert.IsFalse(boss.IsInvulnerable);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rock);
                if (risen != null)
                    Object.DestroyImmediate(risen);
                MineGloom.Reset();
            }
        }

        [Test]
        public void HeHasGuardsAndMen()
        {
            Assert.AreEqual(3, BossGuards.Of(BossKind.Lampman).Length);
            CollectionAssert.Contains(BossGuards.On(MinePlan.MapId), BossKind.Lampman);
        }
    }
}
