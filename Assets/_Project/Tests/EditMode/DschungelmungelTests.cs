using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The rules of the fight with The Dschungelmungel: what comes next, that the parrot only lies with words, and that there
    // is always a way out of whatever he does to the ground.
    public class DschungelmungelTests
    {
        // a brisk walk of the player, metres a second, and half his width
        const float Walk = 4.2f, BodyHalf = 0.4f;

        static readonly MungelArena Arena = new MungelArena(HarborPlan.BossHome);
        static Vector3 Middle => Arena.Centre;

        static MungelSight Sight(float distance = 6f, bool rains = false, bool peels = false) =>
            new MungelSight { Distance = distance, Missing = 0.5f, Rains = rains, Peels = peels, HasLianas = true };

        static List<MungelAttack> Run(int seed, int phase, MungelSight sight, float seconds = 240f)
        {
            var plan = new DschungelmungelPlan(seed);
            var all = new List<MungelAttack>();
            for (float now = 0f; now < seconds; now += 0.1f)
            {
                MungelAttack next = plan.Next(now, phase, sight);
                if (next == MungelAttack.None)
                    continue;
                all.Add(next);
                now += 2f;
                plan.Done(next, now, phase, 0.5f);
            }
            return all;
        }

        static Vector3 Way(float degrees) => PowdermanMath.Turned(Vector3.forward, degrees);

        // Points all over the clearing.
        static IEnumerable<Vector3> Places(float margin)
        {
            for (float x = -21f; x <= 21f; x += 3f)
                for (float z = -21f; z <= 21f; z += 3f)
                    if (Arena.Inside(Middle + new Vector3(x, 0f, z), margin))
                        yield return Middle + new Vector3(x, 0f, z);
        }

        // ----- the plan -----

        [Test]
        public void Plan_NeverRepeats_AndNeverTwoBigOnes()
        {
            for (int seed = 0; seed < 20; seed++)
                for (int phase = 0; phase < 3; phase++)
                {
                    List<MungelAttack> all = Run(seed, phase, Sight());
                    Assert.Greater(all.Count, 30);
                    Assert.AreEqual(MungelAttack.Coconuts, all[0]);
                    for (int i = 0; i < all.Count; i++)
                    {
                        Assert.IsTrue(DschungelmungelPlan.Knows(all[i], phase), $"{all[i]} in phase {phase}");
                        if (i == 0)
                            continue;
                        Assert.AreNotEqual(all[i - 1], all[i]);
                        Assert.IsFalse(DschungelmungelPlan.IsBig(all[i - 1]) && DschungelmungelPlan.IsBig(all[i]), $"{all[i - 1]}, {all[i]}");
                    }
                }
        }

        [Test]
        public void Plan_UsesEveryAttackOfThePhase()
        {
            for (int phase = 0; phase < 3; phase++)
            {
                var seen = new HashSet<MungelAttack>();
                for (int seed = 0; seed < 10; seed++)
                    seen.UnionWith(Run(seed, phase, Sight()));
                for (MungelAttack attack = MungelAttack.Coconuts; attack <= MungelAttack.King; attack++)
                    Assert.AreEqual(DschungelmungelPlan.Knows(attack, phase), seen.Contains(attack), $"{attack} in phase {phase}");
            }
        }

        [Test]
        public void Plan_KingOnlyOnce_UntilTheFightBeginsAnew()
        {
            for (int seed = 0; seed < 20; seed++)
                Assert.AreEqual(1, Run(seed, 2, Sight()).FindAll(a => a == MungelAttack.King).Count);
            var plan = new DschungelmungelPlan(1);
            plan.Next(0f, 2, Sight());
            plan.Done(MungelAttack.King, 1f, 2, 0.8f);
            plan.Reset();
            var seen = new List<MungelAttack>();
            for (float now = 100f; now < 160f; now += 0.5f)
            {
                MungelAttack next = plan.Next(now, 2, Sight());
                seen.Add(next);
                plan.Done(next, now, 2, 0.8f);
            }
            Assert.Contains(MungelAttack.King, seen);
        }

        [Test]
        public void Plan_InTheRain_OnlyWhatLeavesTheIslands()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                List<MungelAttack> all = Run(seed, 2, Sight(rains: true));
                Assert.Greater(all.Count, 10);
                foreach (MungelAttack attack in all)
                    Assert.IsTrue(attack == MungelAttack.Coconuts || attack == MungelAttack.Stampede, attack.ToString());
            }
        }

        [Test]
        public void Plan_NeverStandsStill([Values(1.5f, 4f, 9f, 16f, 25f)] float distance)
        {
            for (int phase = 0; phase < 3; phase++)
                Assert.Greater(Run(3, phase, Sight(distance)).Count, 20);
        }

        // ----- the parrot -----

        [Test]
        public void Parrot_LiesOnlyInTheLastPhase_AndNeverTwiceInARow()
        {
            var tongue = new ParrotTongue(5);
            for (int i = 0; i < 400; i++)
            {
                var attack = (MungelAttack)(1 + i % (int)MungelAttack.King);
                Assert.AreEqual(ParrotTongue.Truth(attack), tongue.Say(attack, i % 2));
                Assert.IsFalse(tongue.Lied);
            }
            int lies = 0;
            bool before = false;
            for (int i = 0; i < 1000; i++)
            {
                var attack = (MungelAttack)(1 + i % (int)MungelAttack.King);
                string said = tongue.Say(attack, 2);
                bool lied = said != ParrotTongue.Truth(attack);
                Assert.AreEqual(lied, tongue.Lied);
                Assert.IsNotEmpty(said);
                Assert.IsFalse(lied && before, "two lies in a row");
                Assert.IsFalse(lied && attack == MungelAttack.King);
                before = lied;
                lies += lied ? 1 : 0;
            }
            Assert.That(lies, Is.InRange(100, 400));
        }

        // ----- fair warnings and ways out -----

        [Test]
        public void EveryWarning_IsLongEnough()
        {
            foreach (float warn in new[] { MungelMath.NutFlight, MungelMath.LaneWarn, MungelMath.SwingWarn, MungelMath.DrumWarn, MungelMath.RootsWarn, MungelMath.WhipWarn, MungelMath.RainWarn, MungelMath.VineWarn, MungelMath.KingSink })
                Assert.GreaterOrEqual(warn, 0.9f);
            Assert.GreaterOrEqual(MungelMath.JumpWarn, 0.8f);
            // once the lane lies still there is time to step out of it
            Assert.GreaterOrEqual(MungelMath.LaneLock, (MungelMath.ChargeHalf + BodyHalf) / 6f);
            Assert.GreaterOrEqual((MungelMath.SwingGo - MungelMath.SwingAims) * Walk, MungelMath.SwingHalf);
        }

        [Test]
        public void Nuts_LeaveRoomBetweenTheRings()
        {
            for (int phase = 0; phase < 3; phase++)
            {
                int n = DschungelmungelPlan.Nuts(phase);
                Assert.That(n, Is.InRange(3, 5));
                for (int a = 0; a < n; a++)
                    for (int b = a + 1; b < n; b++)
                        Assert.GreaterOrEqual(BossMath.FlatDistance(MungelMath.NutSpot(a, n, Middle, 13f), MungelMath.NutSpot(b, n, Middle, 13f)), 2f * MungelMath.NutRadius + 2f * BodyHalf);
            }
            // out of the one on his own feet
            Assert.LessOrEqual(MungelMath.NutRadius / Walk, MungelMath.NutFlight);
        }

        [Test]
        public void Whip_TheFreeQuarterIsInReach()
        {
            foreach (float side in new[] { -1f, 1f })
                for (float distance = 1f; distance <= MungelMath.WhipReach; distance += 1f)
                {
                    Vector3 way = MungelMath.WhipWay(Vector3.forward, side), at = Vector3.forward * distance;
                    Assert.IsTrue(BossMath.InSector(Vector3.zero, way, at, MungelMath.WhipReach, MungelMath.WhipDegrees));
                    float least = float.MaxValue;
                    for (float x = -11f; x <= 11f; x += 0.25f)
                        for (float z = -11f; z <= 11f; z += 0.25f)
                        {
                            var free = new Vector3(x, 0f, z);
                            if (!BossMath.InSector(Vector3.zero, way, free, MungelMath.WhipReach, MungelMath.WhipDegrees))
                                least = Mathf.Min(least, Vector3.Distance(at, free));
                        }
                    // a roll helps with the last metre
                    Assert.LessOrEqual(least, MungelMath.WhipWarn * Walk + 1f, $"from {distance} m");
                }
        }

        [Test]
        public void Drums_OneCanWalkFromGapToGap([Values(4f, 8f, 12f)] float distance)
        {
            var random = new System.Random(7);
            for (int run = 0; run < 200; run++)
            {
                var steps = new float[MungelMath.Beats];
                for (int i = 0; i < steps.Length; i++)
                    steps[i] = (float)random.NextDouble() * 2f - 1f;
                float at = 0f;
                for (int wave = 0; wave < MungelMath.Beats; wave++)
                {
                    float gap = MungelMath.Gap(wave, 0f, steps), off = Mathf.DeltaAngle(at, gap), edge = MungelMath.GapHalf - 2f;
                    float moves = Mathf.Max(0f, Mathf.Abs(off) - edge) * Mathf.Sign(off);
                    float seconds = wave == 0 ? MungelMath.DrumWarn : MungelMath.DrumEvery;
                    Assert.LessOrEqual(Mathf.Abs(moves) * Mathf.Deg2Rad * distance, seconds * Walk + 1.6f, $"wave {wave}");
                    at += moves;
                    float r = distance + 0.05f;
                    Assert.IsFalse(MungelMath.RingHits(Vector3.zero, Way(at) * distance, r - 0.1f, r, gap));
                    Assert.IsTrue(MungelMath.RingHits(Vector3.zero, Way(gap + 180f) * distance, r - 0.1f, r, gap));
                }
            }
        }

        [Test]
        public void Fruits_StayOutOfTheGapAndOnTheClearing()
        {
            foreach (Vector3 boss in Places(3f))
                for (int i = 0; i < MungelMath.Fruits; i++)
                    foreach (float random in new[] { 0f, 0.5f, 1f })
                        Assert.IsTrue(Arena.Inside(MungelMath.FruitSpot(i, Arena, boss, 40f, random), 2f));
        }

        // Nobody is walled in: from every free place in and around the hedge a way leads to the edge of the clearing.
        [Test]
        public void Roots_NeverCloseAnybodyIn()
        {
            const float Cell = 0.4f;
            var spots = new List<Vector3>();
            for (float turn = 0f; turn < 360f; turn += 30f)
                foreach (Vector3 boss in new[] { Middle, Middle + new Vector3(12f, 0f, 0f), Middle + new Vector3(-8f, 0f, 14f), Middle + new Vector3(5f, 0f, -16f) })
                {
                    MungelMath.Roots(boss, Way(turn), Arena, spots);
                    int n = Mathf.CeilToInt(2f * Arena.Radius / Cell);
                    var blocked = new bool[n, n];
                    var reached = new bool[n, n];
                    var open = new Queue<(int, int)>();
                    for (int x = 0; x < n; x++)
                        for (int z = 0; z < n; z++)
                        {
                            Vector3 at = Middle + new Vector3((x + 0.5f) * Cell - Arena.Radius, 0f, (z + 0.5f) * Cell - Arena.Radius);
                            foreach (Vector3 root in spots)
                                blocked[x, z] |= InPiece(at, root, boss, BodyHalf);
                            if (!Arena.Inside(at))
                                blocked[x, z] = true;
                            else if (!Arena.Inside(at, 1f) && !blocked[x, z])
                            {
                                reached[x, z] = true;
                                open.Enqueue((x, z));
                            }
                        }
                    while (open.Count > 0)
                    {
                        (int x, int z) = open.Dequeue();
                        foreach ((int dx, int dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int a = x + dx, b = z + dz;
                            if (a < 0 || b < 0 || a >= n || b >= n || blocked[a, b] || reached[a, b])
                                continue;
                            reached[a, b] = true;
                            open.Enqueue((a, b));
                        }
                    }
                    int lost = 0;
                    for (int x = 0; x < n; x++)
                        for (int z = 0; z < n; z++)
                            if (!blocked[x, z] && !reached[x, z])
                                lost++;
                    // corners too small to stand in do not count
                    Assert.Less(lost, 6, $"boss at {boss}, turned {turn}");
                }
        }

        // The box of a piece lies along its row (MungelRoots).
        static bool InPiece(Vector3 at, Vector3 root, Vector3 boss, float body)
        {
            Vector3 along = (root - boss).normalized, off = at - root;
            float x = Mathf.Abs(Vector3.Dot(off, along)), z = Mathf.Abs(off.x * along.z - off.z * along.x);
            return x < 0.65f + body && z < 0.225f + body;
        }

        [Test]
        public void Peels_NeverUnderThePlayer_NorWhereTheySlideHimIntoGertrude()
        {
            foreach (Vector3 boss in Places(1f))
                for (int i = 0; i < MungelMath.Peels; i++)
                {
                    Vector3 at = MungelMath.PeelSpot(i, boss, 20f), player = boss + Vector3.forward * 6f;
                    if (!MungelMath.PeelFits(at, player, Arena))
                        continue;
                    Assert.Greater(BossMath.FlatDistance(at, player), MungelMath.PeelRadius + BodyHalf);
                    Assert.GreaterOrEqual(BossMath.FlatDistance(at, Arena.Gertrude), MungelMath.BiteRadius + MungelMath.SlideFar - 0.01f);
                }
        }

        [Test]
        public void Rain_LeavesIslands()
        {
            Assert.GreaterOrEqual(MungelMath.StreamEvery - 2f * MungelMath.StreamHalf, 3f);
            foreach (float shift in new[] { -1f, 0f, 0.6f, 1f })
                foreach (Vector3 at in Places(1f))
                {
                    if (!MungelMath.InStream(at, Arena, shift))
                        continue;
                    // out of the middle of a stream while it is announced
                    bool dry = false;
                    foreach (float aside in new[] { -MungelMath.StreamHalf - 0.1f, MungelMath.StreamHalf + 0.1f })
                        foreach (float further in new[] { 0f, aside })
                            dry |= !MungelMath.InStream(at + new Vector3(0f, 0f, aside + further * 0.01f), Arena, shift);
                    Assert.IsTrue(dry, $"{at}, shift {shift}");
                }
            // one can walk against it
            Assert.Less(MungelMath.StreamPush, Walk);
        }

        // The arms turn slowly enough that somebody who walks along with a lane is never hit.
        [Test]
        public void King_TheLanesStayOpen([Values(5f, 9f, 14f)] float distance)
        {
            for (float age = 0f; age < MungelMath.KingSeconds; age += 0.05f)
            {
                // the balls that are at this distance now left some time ago
                float left = age - (distance - MungelMath.SeedFrom) / MungelMath.SeedSpeed;
                Vector3 at = Way(MungelMath.ArmAt(0, Mathf.Max(0f, left), 0f) + 180f / MungelMath.Arms) * distance;
                for (int volley = 0; volley < MungelMath.SeedVolleys; volley++)
                    for (int arm = 0; arm < MungelMath.Arms; arm++)
                        if (MungelMath.Seed(arm, volley, age, 0f, Arena.Radius, out Vector3 off))
                            Assert.Greater(Vector3.Distance(at, off), MungelMath.SeedHit + BodyHalf, $"age {age}");
            }
            Assert.Less(MungelMath.SeedTurn * Mathf.Deg2Rad * distance, Walk);
        }

        // The mesh of the balls has room for all that fly at once (MungelThrone.Most).
        [Test]
        public void King_NeverMoreBallsThanTheMeshHolds()
        {
            int most = 0;
            for (float age = 0f; age < MungelMath.KingSeconds; age += 0.05f)
            {
                int flying = 0;
                for (int volley = 0; volley < MungelMath.SeedVolleys; volley++)
                    for (int arm = 0; arm < MungelMath.Arms; arm++)
                        flying += MungelMath.Seed(arm, volley, age, 0f, Arena.Radius, out _) ? 1 : 0;
                most = Mathf.Max(most, flying);
            }
            Assert.That(most, Is.InRange(20, 64));
        }

        // ----- where things are -----

        [Test]
        public void Swing_AlwaysHasATree_AndStaysOnTheClearing()
        {
            foreach (Vector3 player in Places(1f))
            {
                int post = MungelMath.Post(HarborPlan.LianaPosts, Arena, Middle, player);
                Assert.GreaterOrEqual(post, 0, $"player at {player}");
                Vector3 from = Arena.Clamp(HarborPlan.LianaPosts[post], MungelMath.SwingIn), way = player - from;
                way.y = 0f;
                way.Normalize();
                Assert.GreaterOrEqual(Vector3.Distance(from, player), 4.9f);
                Vector3 lands = from + way * MungelMath.SwingReach(Arena, from, way);
                Assert.IsTrue(Arena.Inside(lands, 1f));
                Assert.IsTrue(Arena.ClearOfGertrude(lands, 0.5f), $"lands in Gertrude, player at {player}");
            }
        }

        [Test]
        public void Swing_BeginsAndEndsWhereItShould()
        {
            Assert.AreEqual(0f, MungelMath.SwingWay(0f), 0.001f);
            Assert.AreEqual(1f, MungelMath.SwingWay(1f), 0.001f);
            Assert.AreEqual(MungelMath.HangHeight(MungelMath.SwingHangs), MungelMath.SwingHeight(0f), 0.001f);
            Assert.AreEqual(0f, MungelMath.SwingHeight(1f), 0.001f);
            Assert.Less(MungelMath.SwingHeight(0.5f), 0.5f);
        }

        [Test]
        public void Bushes_StandApart_OnTheClearing_AndHisEyesNeverBlink()
        {
            foreach (Vector3 player in Places(0.5f))
                for (float turn = 0f; turn < 90f; turn += 30f)
                    for (int i = 0; i < MungelMath.Bushes; i++)
                    {
                        Vector3 at = MungelMath.BushSpot(i, player, turn, Arena);
                        Assert.IsTrue(Arena.Inside(at, 1f));
                        Assert.IsTrue(Arena.ClearOfGertrude(at, -0.5f), $"{at}");
                        for (int k = 0; k < i; k++)
                            Assert.Greater(BossMath.FlatDistance(at, MungelMath.BushSpot(k, player, turn, Arena)), 2.5f);
                    }
            for (int i = 0; i < MungelMath.Bushes; i++)
            {
                bool blinks = false;
                for (float age = 0f; age < MungelMath.BushSeconds; age += 0.02f)
                {
                    Assert.IsTrue(MungelMath.EyesOpen(i, i, age));
                    blinks |= !MungelMath.EyesOpen(i, (i + 1) % MungelMath.Bushes, age);
                }
                Assert.IsTrue(blinks);
            }
        }

        [Test]
        public void Gertrude_StandsInTheGrove_AndSpitsInside()
        {
            Assert.IsTrue(Arena.IsGrove);
            Assert.IsTrue(Arena.Inside(Arena.Gertrude, 1f));
            foreach (float far in new[] { MungelMath.SpitFar, MungelMath.BiteRadius + MungelMath.SpitPlayer })
            {
                Vector3 at = MungelMath.SpitSpot(Arena, far);
                Assert.IsTrue(Arena.Inside(at, 2f));
                Assert.IsTrue(Arena.ClearOfGertrude(at, 2f));
            }
            // he runs at the player who stands behind or beside her: she gets him
            Vector3 from = Arena.Gertrude + new Vector3(-9f, 0f, 0f);
            Assert.GreaterOrEqual(MungelMath.Meets(from, Vector3.right, MungelMath.ChargeFar, Arena.Gertrude, MungelMath.SwallowReach), 0f);
            Assert.Less(MungelMath.Meets(from, Vector3.forward, MungelMath.ChargeFar, Arena.Gertrude, MungelMath.SwallowReach), 0f);
            Assert.Less(MungelMath.Meets(from, Vector3.left, MungelMath.ChargeFar, Arena.Gertrude, MungelMath.SwallowReach), 0f);
        }

        [Test]
        public void Shove_NeverGoesOverTheEdge()
        {
            foreach (Vector3 at in Places(1f))
                for (float turn = 0f; turn < 360f; turn += 45f)
                    Assert.IsTrue(Arena.Inside(at + Way(turn) * (Arena.Shove(at, Way(turn), 12f) / MungelArena.Brake), 0.5f));
        }

        [Test]
        public void OpenField_WorksWithoutTheGrove()
        {
            var field = new MungelArena(new Vector3(500f, 0f, 500f));
            Assert.IsFalse(field.IsGrove);
            Assert.IsTrue(field.ClearOfGertrude(field.Centre, 5f));
        }

        // ----- lying there -----

        [Test]
        public void Daze_IsUpAgainWhenItEnds()
        {
            foreach ((bool slipped, float seconds) in new[] { (true, MungelMath.SlipRest), (true, MungelMath.LianaRest), (true, MungelMath.BushRest), (true, MungelMath.KingRest), (false, MungelMath.NutRest), (false, MungelMath.SpitRest) })
            {
                Assert.AreEqual(0.5f, MungelMath.DazeClip(slipped, 0.5f, seconds), 0.001f);
                float end = MungelMath.DazeClip(slipped, seconds, seconds);
                Assert.AreEqual(slipped ? MungelMath.SlipClip : MungelMath.StunClip, end, 0.05f, $"{slipped}, {seconds} s");
                float jump = MungelMath.DazeClip(slipped, MungelMath.DazeSkipsAt(slipped), seconds) - MungelMath.DazeSkipsAt(slipped);
                float rounds = jump / (slipped ? 0.5f : 1.2f);
                Assert.AreEqual(Mathf.Round(rounds), rounds, 0.01f, "skips whole rounds of the clip");
            }
        }

        [Test]
        public void Hug_CannotHoldAnybodyForGood()
        {
            Assert.LessOrEqual(MungelMath.HugLongest, 2.5f);
            Assert.AreEqual(3, MungelMath.HugStruggles);
            Assert.LessOrEqual(MungelMath.ChewPlayer, 1f);
        }
    }
}
