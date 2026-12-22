using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The wolves without a scene: who attacks and who threatens, that every bite is announced, fear of fire, flight and the
    // choice of prey. Field moves the animals the way Wolf does, only without walls.
    public class WolfTests
    {
        const float Step = 1f / 30f;

        sealed class Field
        {
            public readonly WolfPackMind Mind;
            public readonly WolfSense[] Wolves;
            public readonly List<WolfPrey> Prey = new List<WolfPrey>();
            public readonly List<Vector3> Fires = new List<Vector3>();
            public float Now = 10f;

            public Field(int count, bool hunts = false, bool hounds = false, float from = 9f, int seed = 5)
            {
                Mind = new WolfPackMind(count, new Vector3(0f, 0f, from), hunts, hounds, seed);
                Wolves = new WolfSense[count];
                for (int i = 0; i < count; i++)
                    Wolves[i] = new WolfSense { Alive = true, ClearWay = true, Position = new Vector3(i * 1.5f - count * 0.7f, 0f, from) };
            }

            public void Add(int id, Vector3 at, bool player = true) => Prey.Add(new WolfPrey { Id = id, Position = at, IsPlayer = player });

            public void Run(float seconds, System.Action each = null)
            {
                for (float end = Now + seconds; Now < end; Now += Step)
                {
                    Mind.Tick(Now, Wolves, Prey, Fires, false, default);
                    for (int i = 0; i < Wolves.Length; i++)
                    {
                        WolfOrder order = Mind.OrderOf(i);
                        if (Wolves[i].Alive && order.Moves)
                            Wolves[i].Position = Vector3.MoveTowards(Wolves[i].Position, order.Goal, order.Speed * Step);
                    }
                    each?.Invoke();
                }
            }

            public int In(WolfState state)
            {
                int n = 0;
                for (int i = 0; i < Wolves.Length; i++)
                    if (Wolves[i].Alive && Mind.OrderOf(i).State == state)
                        n++;
                return n;
            }
        }

        // ----- pack -----

        [Test]
        public void OneOrTwoAttack_TheOthersThreaten([Values(2, 3, 4, 5)] int count)
        {
            var field = new Field(count);
            field.Add(1, Vector3.zero);
            int most = 0, circling = 0, ticks = 0;
            field.Run(40f, () =>
            {
                most = Mathf.Max(most, field.Mind.Attacking);
                circling += field.In(WolfState.Circle);
                ticks++;
            });
            Assert.AreEqual(PackMood.Hunt, field.Mind.Mood);
            Assert.LessOrEqual(most, WolfRules.Attackers(count));
            Assert.Greater(most, 0, "nobody attacks");
            if (count >= 4)
                Assert.Greater(circling / (float)ticks, 1f, "most of the time somebody circles");
        }

        [Test]
        public void EveryWolfGetsItsTurn()
        {
            var field = new Field(5);
            field.Add(1, Vector3.zero);
            var leapt = new HashSet<int>();
            field.Run(60f, () =>
            {
                for (int i = 0; i < 5; i++)
                    if (field.Mind.OrderOf(i).State == WolfState.Leap)
                        leapt.Add(i);
            });
            Assert.AreEqual(5, leapt.Count);
        }

        [Test]
        public void EveryLeap_IsAnnouncedByDucking()
        {
            var field = new Field(5);
            field.Add(1, Vector3.zero);
            var before = new WolfOrder[5];
            int leaps = 0;
            field.Run(60f, () =>
            {
                for (int i = 0; i < 5; i++)
                {
                    WolfOrder order = field.Mind.OrderOf(i);
                    if (order.State == WolfState.Leap && before[i].State != WolfState.Leap)
                    {
                        leaps++;
                        Assert.AreEqual(WolfState.Crouch, before[i].State);
                        Assert.GreaterOrEqual(order.Since - before[i].Since, WolfRules.CrouchSeconds - 0.001f);
                    }
                    before[i] = order;
                }
            });
            Assert.Greater(leaps, 8);
        }

        [Test]
        public void TheCircle_SurroundsThePrey()
        {
            var field = new Field(4);
            field.Add(1, Vector3.zero);
            bool around = false;
            field.Run(12f, () =>
            {
                bool n = false, s = false, e = false, w = false;
                foreach (WolfSense wolf in field.Wolves)
                {
                    n |= wolf.Position.z > 1f;
                    s |= wolf.Position.z < -1f;
                    e |= wolf.Position.x > 1f;
                    w |= wolf.Position.x < -1f;
                }
                around |= n && s && e && w;
            });
            Assert.IsTrue(around);
        }

        [Test]
        public void AHeldWolf_LosesItsAttack()
        {
            var field = new Field(2);
            field.Add(1, Vector3.zero);
            int ducking = -1;
            for (int n = 0; n < 1000 && ducking < 0; n++)
            {
                field.Run(Step);
                for (int i = 0; i < 2; i++)
                    if (field.Mind.OrderOf(i).State == WolfState.Crouch)
                        ducking = i;
            }
            Assert.GreaterOrEqual(ducking, 0);
            field.Wolves[ducking].Held = true;
            field.Run(1f, () => Assert.AreEqual(WolfState.Recover, field.Mind.OrderOf(ducking).State));
        }

        [Test]
        public void NoMoreThanTen([Values(0, 3, 8, 10, 12)] int alive) =>
            Assert.LessOrEqual(alive + WolfRules.Room(alive, 6), Mathf.Max(alive, WolfRules.MostAlive));

        // ----- the bite -----

        static bool Bitten(Vector3 wolf, WolfPrey prey, Vector3 speedAfter)
        {
            Vector3 goal = WolfRules.LeapGoal(wolf, prey);
            for (float t = 0f; t < WolfRules.AimLock + WolfRules.LeapSeconds; t += 0.01f)
            {
                float progress = (t - WolfRules.AimLock) / WolfRules.LeapSeconds;
                if (progress > 0f && WolfRules.Bites(Vector3.Lerp(wolf, goal, progress), prey.Position + speedAfter * t, progress))
                    return true;
            }
            return false;
        }

        [Test]
        public void WhoStandsStill_IsBitten([Values(2.5f, 3.5f, 4.6f)] float distance) =>
            Assert.IsTrue(Bitten(new Vector3(0f, 0f, distance), new WolfPrey(), Vector3.zero));

        [Test]
        public void WhoStepsAside_GetsAway([Values(3.5f, 4.6f)] float distance)
        {
            // standing until the wolf has made up its mind, then sideways at walking speed (4 m/s)
            Assert.IsFalse(Bitten(new Vector3(0f, 0f, distance), new WolfPrey(), new Vector3(4f, 0f, 0f)));
            // or running and turning round
            Assert.IsFalse(Bitten(new Vector3(0f, 0f, distance), new WolfPrey { Velocity = new Vector3(4f, 0f, 0f) }, new Vector3(-4f, 0f, 0f)));
        }

        // ----- fire -----

        [Test]
        public void WolvesKeepAwayFromFire_AndDoNotAttackThere()
        {
            var field = new Field(5, true);
            field.Add(1, new Vector3(1f, 0f, 1f));
            field.Fires.Add(Vector3.zero);
            field.Run(30f, () =>
            {
                Assert.AreEqual(0, field.Mind.Attacking);
                foreach (WolfSense wolf in field.Wolves)
                    Assert.GreaterOrEqual(WolfRules.Flat(wolf.Position, Vector3.zero), WolfRules.FireDistance - 0.15f);
            });
            Assert.AreEqual(PackMood.Hunt, field.Mind.Mood);
        }

        [Test]
        public void HoundsDoNotCareAboutFire()
        {
            var field = new Field(2, false, true);
            field.Add(1, Vector3.zero);
            field.Fires.Add(Vector3.zero);
            int attacks = 0;
            field.Run(10f, () => attacks = Mathf.Max(attacks, field.Mind.Attacking));
            Assert.Greater(attacks, 0);
        }

        [Test]
        public void APackLosesInterest_InSomebodyByTheFire_UntilItIsShotAt()
        {
            var field = new Field(4);
            field.Add(1, Vector3.zero);
            field.Fires.Add(Vector3.zero);
            field.Run(WolfPackMind.FirePatience + 1f);
            Assert.AreEqual(PackMood.Roam, field.Mind.Mood);
            field.Mind.Provoke();
            field.Run(0.2f);
            Assert.AreEqual(PackMood.Hunt, field.Mind.Mood);
        }

        [Test]
        public void TheWayLeadsAroundAFire()
        {
            var fires = new List<Vector3> { Vector3.zero };
            Vector3 at = new Vector3(0.5f, 0f, -14f), goal = new Vector3(0f, 0f, 14f);
            for (int i = 0; i < 400 && WolfRules.Flat(at, goal) > 0.5f; i++)
            {
                at = Vector3.MoveTowards(at, WolfRules.AroundFire(at, goal, fires), 0.2f);
                Assert.GreaterOrEqual(WolfRules.Flat(at, Vector3.zero), WolfRules.FireDistance - 0.15f);
            }
            Assert.LessOrEqual(WolfRules.Flat(at, goal), 0.5f);
        }

        // ----- flight -----

        [TestCase(4, 1, false)]
        [TestCase(4, 2, true)]
        [TestCase(5, 2, false)]
        [TestCase(5, 3, true)]
        [TestCase(1, 0, false)]
        public void HalfDead_TheRestRuns(int total, int dead, bool flees)
        {
            Assert.AreEqual(flees, WolfRules.Flees(total, dead, false));
            Assert.IsFalse(WolfRules.Flees(total, dead, true), "hounds never run");
        }

        [Test]
        public void Fleeing_GetsFurtherAway_AndStaysOnTheMap([Values(0f, 60f, -75f)] float x, [Values(0f, 75f)] float z)
        {
            var field = new Field(4);
            var player = new Vector3(x, 0f, z);
            for (int i = 0; i < 4; i++)
                field.Wolves[i].Position = player + new Vector3(i * 2f - 3f, 0f, 4f);
            field.Add(1, player);
            field.Run(1f);
            field.Wolves[0].Alive = field.Wolves[1].Alive = false;
            field.Run(5f);
            Assert.AreEqual(PackMood.Flee, field.Mind.Mood);
            Assert.AreEqual(2, field.Mind.Alive);
            Assert.AreEqual(0, field.Mind.Attacking);
            for (int i = 2; i < 4; i++)
            {
                Vector3 p = field.Wolves[i].Position;
                Assert.Greater(WolfRules.Flat(p, player), 18f);
                Assert.Less(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), ForestPlan.Half);
            }
        }

        // ----- prey -----

        [Test]
        public void TheClosestPreyIsChosen_RaiderOrPlayer()
        {
            var prey = new List<WolfPrey>
            {
                new WolfPrey { Id = 1, Position = new Vector3(10f, 0f, 0f), IsPlayer = true }, new WolfPrey { Id = 2, Position = new Vector3(-6f, 0f, 0f) }
            };
            Assert.AreEqual(1, WolfRules.Choose(Vector3.zero, prey, WolfPackMind.NoPrey, null), "the raider is closer");
            Assert.AreEqual(0, WolfRules.Choose(new Vector3(6f, 0f, 0f), prey, WolfPackMind.NoPrey, null), "the player is closer");
            Assert.AreEqual(-1, WolfRules.Choose(Vector3.zero, new List<WolfPrey>(), WolfPackMind.NoPrey, null));
        }

        [Test]
        public void ThePackStaysWithItsPrey_UnlessAnotherIsMuchCloser()
        {
            var prey = new List<WolfPrey> { new WolfPrey { Id = 1, Position = new Vector3(8f, 0f, 0f) }, new WolfPrey { Id = 2, Position = new Vector3(-6f, 0f, 0f) } };
            Assert.AreEqual(0, WolfRules.Choose(Vector3.zero, prey, 1, null));
            prey[1] = new WolfPrey { Id = 2, Position = new Vector3(-3f, 0f, 0f) };
            Assert.AreEqual(1, WolfRules.Choose(Vector3.zero, prey, 1, null));
        }

        [Test]
        public void PreyByAFire_IsLeftForAnother()
        {
            var fires = new List<Vector3> { new Vector3(5f, 0f, 0f) };
            var prey = new List<WolfPrey> { new WolfPrey { Id = 1, Position = new Vector3(5f, 0f, 1f) }, new WolfPrey { Id = 2, Position = new Vector3(-9f, 0f, 0f) } };
            Assert.AreEqual(1, WolfRules.Choose(Vector3.zero, prey, WolfPackMind.NoPrey, fires));
            Assert.AreEqual(0, WolfRules.Choose(Vector3.zero, prey, WolfPackMind.NoPrey, null));
        }

        [Test]
        public void AShot_CallsThePack()
        {
            var field = new Field(4, false, false, 60f);
            field.Run(2f);
            Assert.AreEqual(PackMood.Roam, field.Mind.Mood);
            field.Mind.Hear(new Vector3(0f, 0f, 30f));
            field.Run(0.5f);
            Assert.AreEqual(PackMood.Alert, field.Mind.Mood);
            Assert.AreEqual(1, field.In(WolfState.Howl));
            field.Run(12f);
            Assert.Less(WolfRules.Flat(field.Wolves[0].Position, new Vector3(0f, 0f, 30f)), 4f);
        }

        // ----- sides and kills -----

        [Test]
        public void WolvesAndRaidersHurtEachOther_WolvesNotAmongThemselves()
        {
            foreach (Faction side in new[] { Faction.Raider, Faction.Scavenger })
            {
                Assert.IsTrue(Factions.CanHurt(Team.Enemy, Wolf.Wild, Team.Enemy, side));
                Assert.IsTrue(Factions.CanHurt(Team.Enemy, side, Team.Enemy, Wolf.Wild));
            }
            Assert.IsFalse(Factions.CanHurt(Team.Enemy, Wolf.Wild, Team.Enemy, Wolf.Wild));
            Assert.IsTrue(Factions.CanHurt(Team.Enemy, Wolf.Wild, Team.Player, Faction.None));
            Assert.AreEqual(1f, WolfRules.RaiderBite * Factions.DamageFactor(Team.Enemy, Team.Enemy), 0.001f, "a bite counts in full");
        }

        [Test]
        public void ABite_IsNotThePlayersKill()
        {
            Assert.IsFalse(KillCredit.Decide(KillCredit.SourceKind.Other, Team.Enemy, false));
            // the wolf may be gone when it is counted
            Assert.IsFalse(KillCredit.Decide(KillCredit.SourceKind.None, Team.Enemy, false));
            Assert.IsNull(typeof(Wolf).GetMethod("SetTier"), "a wolf is no RangedEnemy");
            Assert.IsFalse(typeof(Dustline.Enemies.RangedEnemy).IsAssignableFrom(typeof(Wolf)));
        }

        // ----- the moves -----

        [Test]
        public void TheGaits_AlwaysAddUp()
        {
            for (float speed = 0f; speed < 9f; speed += 0.1f)
            {
                Vector4 g = WolfVisual.Gaits(speed);
                Assert.AreEqual(1f, g.x + g.y + g.z + g.w, 0.001f, $"at {speed} m/s");
                Assert.GreaterOrEqual(Mathf.Min(Mathf.Min(g.x, g.y), Mathf.Min(g.z, g.w)), 0f);
            }
            Assert.AreEqual(1f, WolfVisual.Gaits(0f).x);
            Assert.AreEqual(1f, WolfVisual.Gaits(WolfRules.RunSpeed).w);
        }

        // After Dustline > Build Wolves; ignored before.
        [Test]
        public void TheContent_IsComplete()
        {
            WolfContent content = WolfContent.Load();
            Assume.That(content != null, "WolfContent is not built yet");
            foreach (WolfKind kind in System.Enum.GetValues(typeof(WolfKind)))
            {
                Wolf wolf = content.Prefab(kind);
                Assert.IsNotNull(wolf, kind.ToString());
                Assert.AreEqual(kind, wolf.Kind);
                Assert.IsNotNull(wolf.Visual);
            }
            Assert.IsNotNull(content.corpse);
            Assert.IsNotNull(content.alphaCorpse);
        }
    }
}
