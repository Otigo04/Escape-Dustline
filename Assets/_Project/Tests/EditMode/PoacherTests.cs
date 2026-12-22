using System.Collections.Generic;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The decisions of the Poacher without a scene: every blow is announced long enough to walk out of it, the dark never
    // lasts too long, a hit there tears him out, and whoever leaves finds him as at the start.
    public class PoacherTests
    {
        // speed of the player, half the width of a body, and the time to see a warning
        const float Walk = 4f, Body = 0.45f, React = 0.35f;
        const float Step = 0.05f;

        static List<(float at, PoacherAttack attack)> Fight(int phase, float seconds, float distance, bool clear = true, bool hounds = false, PoacherPlan plan = null, float from = 0f)
        {
            plan ??= new PoacherPlan();
            var done = new List<(float, PoacherAttack)>();
            for (float now = from; now < from + seconds; now += Step)
            {
                PoacherAttack next = plan.Next(now, phase, distance, clear, hounds);
                if (next == PoacherAttack.None)
                    continue;
                done.Add((now, next));
                now += 1.5f;
                plan.Done(next, now, phase);
            }
            return done;
        }

        [Test]
        public void Phases_BeginAt65And30()
        {
            Assert.AreEqual(0, BossMath.PhaseFor(0.66f, PoacherPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.65f, PoacherPlan.Phases));
            Assert.AreEqual(1, BossMath.PhaseFor(0.31f, PoacherPlan.Phases));
            Assert.AreEqual(2, BossMath.PhaseFor(0.3f, PoacherPlan.Phases));
        }

        [Test]
        public void HoundsAndLights_WaitForTheirPhase([Values(2f, 8f, 20f)] float distance)
        {
            Assert.IsFalse(Fight(0, 90f, distance).Exists(a => a.attack == PoacherAttack.Hounds || a.attack == PoacherAttack.LightsOut));
            Assert.IsFalse(Fight(1, 90f, distance).Exists(a => a.attack == PoacherAttack.LightsOut));
            Assert.AreEqual(PoacherAttack.Hounds, Fight(1, 90f, distance)[0].attack);
            Assert.AreEqual(PoacherAttack.LightsOut, Fight(2, 90f, distance)[0].attack);
        }

        [Test]
        public void Hounds_ComeOnlyWhenTheLastOnesAreGone()
        {
            Assert.IsFalse(Fight(1, 90f, 8f, hounds: true).Exists(a => a.attack == PoacherAttack.Hounds));
            float last = float.NegativeInfinity;
            foreach ((float at, PoacherAttack attack) in Fight(1, 120f, 8f))
            {
                if (attack != PoacherAttack.Hounds)
                    continue;
                Assert.GreaterOrEqual(at - last, PoacherPlan.HoundsEvery);
                last = at;
            }
        }

        [Test]
        public void Close_HeUsesTheButt() => Assert.IsTrue(Fight(0, 30f, 2f).TrueForAll(a => a.attack == PoacherAttack.Butt));

        [Test]
        public void BehindCover_OnlyTrapsReachThePlayer()
        {
            var fight = Fight(0, 60f, 8f, clear: false);
            Assert.Greater(fight.Count, 2);
            Assert.IsTrue(fight.TrueForAll(a => a.attack == PoacherAttack.Snare));
        }

        [Test]
        public void NeverThreeShotsInARow_WhereTrapsReach([Values(0, 1, 2)] int phase)
        {
            int shots = 0;
            foreach ((float _, PoacherAttack attack) in Fight(phase, 120f, 8f))
            {
                shots = attack == PoacherAttack.Shot ? shots + 1 : attack == PoacherAttack.Snare ? 0 : shots;
                Assert.LessOrEqual(shots, 2);
            }
        }

        [Test]
        public void Reset_BeginsLikeTheFirstTime([Values(0, 1, 2)] int phase)
        {
            var plan = new PoacherPlan();
            var first = Fight(phase, 40f, 8f, plan: plan);
            plan.Reset();
            var again = Fight(phase, 40f, 8f, plan: plan, from: 100f);
            Assert.AreEqual(first.Count, again.Count, 1);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(first[i].attack, again[i].attack);
        }

        // ----- the warnings -----

        [Test]
        public void Shot_LeavesTimeToStepOut_AfterTheLineLiesStill() =>
            Assert.LessOrEqual(PoacherMath.ShotHalf / Walk + React, PoacherMath.ShotLock);

        [Test]
        public void Butt_CanBeOutrun() =>
            // whoever stands where it begins walks out of it backwards
            Assert.LessOrEqual((PoacherMath.ButtRange - PoacherPlan.ButtReach) / Walk + React, PoacherMath.ButtWarn);

        [Test]
        public void HiddenButt_CanBeOutrun() =>
            Assert.LessOrEqual((PoacherMath.ButtRange - PoacherHunt.ButtFrom * 0.85f) / Walk + React, PoacherMath.ButtWarn);

        [Test]
        public void Snare_CanBeLeft() => Assert.LessOrEqual((PoacherSnare.Radius + Body) / Walk + React, PoacherMath.SnareWarn);

        [Test]
        public void Snares_LeaveAWayBetweenThem()
        {
            Vector3 second = PoacherMath.Beside(new Vector3(3f, 0f, 8f), Vector3.zero, 1f);
            Assert.AreEqual(PoacherMath.SnareApart, BossMath.FlatDistance(second, new Vector3(3f, 0f, 8f)), 0.01f);
            Assert.Greater(PoacherMath.SnareApart, 2f * (PoacherSnare.Radius + Body));
        }

        // ----- lights out -----

        // Runs one hunt to its end. distance: where the player stands, seen from him.
        static List<(float at, HuntEvent what)> Hunt(PoacherHunt hunt, float distance, bool clear, bool onScreen, bool buttFirst, out float longest)
        {
            var events = new List<(float, HuntEvent)>();
            float hidden = longest = 0f;
            hunt.Begin(0f, buttFirst);
            for (float now = 0f; now < 60f; now += Step)
            {
                HuntEvent what = hunt.Tick(now, distance, clear, onScreen);
                if (what != HuntEvent.None)
                    events.Add((now, what));
                hidden = hunt.Hidden ? hidden + Step : 0f;
                longest = Mathf.Max(longest, hidden);
                if (what == HuntEvent.Over)
                    break;
            }
            return events;
        }

        [Test]
        public void Dark_NeverLastsLongerThanEightSeconds([Values(1f, 2.5f, 8f, 30f)] float distance, [Values(true, false)] bool clear, [Values(true, false)] bool onScreen, [Values(true, false)] bool buttFirst)
        {
            var hunt = new PoacherHunt();
            var events = Hunt(hunt, distance, clear, onScreen, buttFirst, out float longest);
            Assert.LessOrEqual(PoacherHunt.MostHidden, 8f);
            Assert.LessOrEqual(longest, PoacherHunt.MostHidden + 3f * Step);
            Assert.AreEqual(HuntEvent.Over, events[events.Count - 1].what, "it has to end by itself");
            Assert.AreEqual(HuntStep.Off, hunt.Step);
            Assert.AreEqual(PoacherHunt.Strikes, hunt.Done);
        }

        [Test]
        public void EveryStrike_IsAnnounced([Values(2f, 8f)] float distance, [Values(true, false)] bool buttFirst)
        {
            var hunt = new PoacherHunt();
            var events = Hunt(hunt, distance, true, true, buttFirst, out _);
            int strikes = 0;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].what != HuntEvent.Strike)
                    continue;
                strikes++;
                Assert.AreEqual(HuntEvent.Announce, events[i - 1].what);
                Assert.GreaterOrEqual(events[i].at - events[i - 1].at, PoacherMath.ButtWarn - 0.001f);
            }
            Assert.AreEqual(PoacherHunt.Strikes, strikes);
        }

        [Test]
        public void OutsideThePicture_NothingIsAnnounced([Values(2f, 8f)] float distance)
        {
            var events = Hunt(new PoacherHunt(), distance, true, false, true, out _);
            Assert.IsFalse(events.Exists(e => e.what == HuntEvent.Announce || e.what == HuntEvent.Strike));
        }

        [Test]
        public void AHit_TearsHimOutOnlyWhileHeIsHidden()
        {
            var hunt = new PoacherHunt();
            Assert.IsFalse(hunt.CanBeTornOut(0f));
            hunt.Begin(0f, false);
            Assert.IsFalse(hunt.CanBeTornOut(1f), "he is still there to see");
            Assert.AreEqual(HuntEvent.Vanished, hunt.Tick(1.5f, 8f, true, true));
            Assert.IsFalse(hunt.CanBeTornOut(1.6f), "a bullet from before does not count");
            Assert.IsTrue(hunt.CanBeTornOut(2f));
            Assert.AreEqual(HuntEvent.Announce, hunt.Tick(3.5f, 8f, true, true));
            Assert.IsTrue(hunt.CanBeTornOut(3.6f), "also in the middle of his warning");
            hunt.Stop();
            Assert.AreEqual(HuntStep.Off, hunt.Step);
            Assert.IsFalse(hunt.CanBeTornOut(4f));
            Assert.AreEqual(HuntEvent.None, hunt.Tick(9f, 8f, true, true), "a stopped hunt does not strike");
        }

        [Test]
        public void HiddenWay_StaysAroundHome([Values(1f, -1f)] float side)
        {
            var home = new Vector3(56f, 0f, 58f);
            for (int i = 0; i < 36; i++)
            {
                Vector3 player = home + Quaternion.Euler(0f, i * 10f, 0f) * Vector3.forward * 30f;
                Assert.LessOrEqual(BossMath.FlatDistance(home, PoacherMath.Stalk(home, player, 7f, side, home, 25f)), 25.01f);
            }
        }

        [Test]
        public void Stalk_GoesRoundThePlayer()
        {
            Vector3 goal = PoacherMath.Stalk(new Vector3(8f, 0f, 0f), Vector3.zero, 7f, 1f, Vector3.zero, 25f);
            Assert.AreEqual(7f, goal.magnitude, 0.01f);
            Assert.AreEqual(50f, Vector3.Angle(Vector3.right, goal), 0.1f);
        }

        // ----- lamps -----

        [Test]
        public void Lamps_ComeBack_ButOnlyThoseThatBurned()
        {
            var burning = new GameObject("Light_Window_Test", typeof(MeshRenderer));
            var broken = new GameObject("Light_Broken_Test", typeof(MeshRenderer));
            var lampObject = new GameObject("Point Test", typeof(Light));
            // far from anything that may be open in the editor
            var home = new Vector3(5000f, 0f, 5000f);
            try
            {
                burning.transform.position = broken.transform.position = lampObject.transform.position = home;
                broken.GetComponent<Renderer>().forceRenderingOff = true;
                var light = lampObject.GetComponent<Light>();
                light.type = LightType.Point;
                var lamps = new PoacherLamps();
                lamps.Dim(home, 10f, 1f);
                Assert.IsTrue(lamps.Dark);
                Assert.IsTrue(burning.GetComponent<Renderer>().forceRenderingOff);
                Assert.IsFalse(light.enabled);
                lamps.Restore();
                Assert.IsFalse(lamps.Dark);
                Assert.IsFalse(burning.GetComponent<Renderer>().forceRenderingOff);
                Assert.IsTrue(broken.GetComponent<Renderer>().forceRenderingOff);
                Assert.IsTrue(light.enabled);
            }
            finally
            {
                Object.DestroyImmediate(burning);
                Object.DestroyImmediate(broken);
                Object.DestroyImmediate(lampObject);
            }
        }
    }
}
