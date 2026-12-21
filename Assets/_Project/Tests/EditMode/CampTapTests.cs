using Dustline.Hub;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Tests
{
    // Phone test 21.12. (camp): a tap on the stick side is a tap into the world (Mara), a drag walks; tapping a place walks
    // there; hints have touch areas a thumb can hit.
    public class CampTapTests
    {
        [Test]
        public void QuickStillPressIsATap()
        {
            var tap = new TapGesture();
            tap.Begin(new Vector2(100f, 100f), 10f);
            tap.Move(new Vector2(110f, 104f));
            Assert.IsTrue(tap.CouldBeTap(10.1f));
            Assert.IsTrue(tap.End(new Vector2(112f, 106f), 10.2f));
            Assert.IsFalse(tap.Active);
        }

        [Test]
        public void DragOrLongPressIsNoTap()
        {
            var drag = new TapGesture();
            drag.Begin(Vector2.zero, 0f);
            drag.Move(new Vector2(40f, 0f));
            // back to the start does not make it a tap again
            Assert.IsFalse(drag.End(Vector2.zero, 0.1f));

            var hold = new TapGesture();
            hold.Begin(Vector2.zero, 0f);
            Assert.IsTrue(hold.CouldBeTap(TapGesture.MaxSeconds - 0.01f));
            Assert.IsFalse(hold.CouldBeTap(TapGesture.MaxSeconds + 0.01f));
            Assert.IsFalse(hold.End(Vector2.zero, 0.4f));

            var cancelled = new TapGesture();
            cancelled.Begin(Vector2.zero, 0f);
            cancelled.Cancel();
            Assert.IsFalse(cancelled.CouldBeTap(0.05f));
            Assert.IsFalse(cancelled.End(Vector2.zero, 0.05f));
        }

        [Test]
        public void SlopIsInTheCallersUnits()
        {
            var tap = new TapGesture(5f);
            tap.Begin(Vector2.zero, 0f);
            Assert.IsFalse(tap.End(new Vector2(6f, 0f), 0.1f));
            Assert.AreEqual(24f, TapGesture.DefaultSlop);
        }

        [Test]
        public void WalkInputFollowsTheCamera()
        {
            // camera looking north: east is stick right
            Vector2 east = HubWalkTo.InputToward(Vector3.zero, new Vector3(5f, 0f, 0f), Vector3.forward);
            Assert.AreEqual(1f, east.x, 1e-4f);
            Assert.AreEqual(0f, east.y, 1e-4f);

            // the camp camera looks down at an angle, turned 45 degrees: straight ahead on screen is stick up
            Vector3 iso = Quaternion.Euler(50f, 45f, 0f) * Vector3.forward;
            Vector3 ahead = Vector3.ProjectOnPlane(iso, Vector3.up).normalized * 7f;
            Vector2 up = HubWalkTo.InputToward(Vector3.zero, ahead + Vector3.up * 3f, iso);
            Assert.AreEqual(0f, up.x, 1e-4f);
            Assert.AreEqual(1f, up.y, 1e-4f);
            Assert.AreEqual(1f, up.magnitude, 1e-4f);

            Assert.AreEqual(Vector2.zero, HubWalkTo.InputToward(Vector3.zero, Vector3.up, Vector3.forward));
        }

        [Test]
        public void WalkArrivesOrGivesUpWhenStuck()
        {
            var go = new GameObject("tap target");
            try
            {
                HubInteractable target = HubInteractable.Attach(go, HubPlace.Elder, null);
                var walk = new HubWalkTo();
                Assert.AreEqual(HubWalkTo.Step.Idle, walk.Tick(Vector3.zero, Vector3.forward, 0.1f, out _));

                var goal = new Vector3(0f, 0f, 10f);
                walk.Begin(target, goal, Vector3.zero);
                Assert.IsTrue(walk.Active);
                Assert.AreEqual(HubWalkTo.Step.Walking, walk.Tick(Vector3.zero, Vector3.forward, 0.1f, out Vector2 input));
                Assert.AreEqual(1f, input.y, 1e-4f);

                // getting closer keeps it going
                for (float z = 0.5f; z < 8f; z += 0.5f)
                    Assert.AreEqual(HubWalkTo.Step.Walking, walk.Tick(new Vector3(0f, 0f, z), Vector3.forward, 0.1f, out _));
                Assert.AreEqual(HubWalkTo.Step.Arrived, walk.Tick(new Vector3(0f, 0f, 10f - HubWalkTo.ArriveDistance + 0.05f), Vector3.forward, 0.1f, out _));

                // a wall: no progress for a while
                walk.Begin(target, goal, Vector3.zero);
                HubWalkTo.Step step = HubWalkTo.Step.Walking;
                float t = 0f;
                while (step == HubWalkTo.Step.Walking && t < 5f)
                {
                    step = walk.Tick(new Vector3(0.05f, 0f, 0.05f), Vector3.forward, 0.1f, out _);
                    t += 0.1f;
                }
                Assert.AreEqual(HubWalkTo.Step.Stuck, step);
                Assert.LessOrEqual(t, HubWalkTo.StuckSeconds + 0.15f);

                walk.Cancel();
                Assert.IsFalse(walk.Active);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TapNearACharacterCounts()
        {
            // the body is a short line on screen from the feet to the head
            Vector2 feet = new Vector2(500f, 300f), head = new Vector2(500f, 380f);
            Assert.AreEqual(0f, HubController.DistanceToSegment(new Vector2(500f, 340f), feet, head), 1e-4f);
            Assert.AreEqual(30f, HubController.DistanceToSegment(new Vector2(530f, 340f), feet, head), 1e-4f);
            Assert.AreEqual(20f, HubController.DistanceToSegment(new Vector2(500f, 400f), feet, head), 1e-4f);
            Assert.AreEqual(5f, HubController.DistanceToSegment(new Vector2(503f, 296f), feet, feet), 1e-4f);
        }

        [Test]
        public void HintsGetThumbSizedTouchAreas()
        {
            // the goal pill is 58 high: with its padding at least 120
            Assert.GreaterOrEqual(58f + 2f * HubScreen.GoalHitPadding, HitArea.MinSize);
            Assert.AreEqual(31f, HitArea.PadFor(300f, 58f), 1e-4f);
            Assert.AreEqual(24f, HitArea.PadFor(300f, 100f), 1e-4f);

            Button pill = HubScreen.NextGoalLine(() => { }, HubScreen.GoalHitPadding);
            Assert.IsInstanceOf<PaddedButton>(pill);
            // a press just outside the drawn shape still belongs to it (the click is decided with ContainsPoint)
            var shape = new Rect(0f, 0f, 90f, 58f);
            float pad = HubScreen.GoalHitPadding;
            Assert.IsTrue(PaddedButton.Contains(shape, pad, new Vector2(-pad + 2f, -10f)));
            Assert.IsTrue(PaddedButton.Contains(shape, pad, new Vector2(45f, 58f + pad - 2f)));
            Assert.IsFalse(PaddedButton.Contains(shape, pad, new Vector2(-pad - 2f, 0f)));
            Assert.IsFalse(PaddedButton.Contains(shape, pad, new Vector2(45f, 58f + pad + 2f)));
            Assert.IsNotNull(pill.Q(className: "hit-pad"));

            // the raid result keeps its plain pill
            Assert.IsNotInstanceOf<PaddedButton>(HubScreen.NextGoalLine(() => { }));
        }

        [Test]
        public void SolidBannerTouchAreaGoesBeyondTheCard()
        {
            var banner = new GuideBanner { Solid = true };
            banner.Show("Open the Shop", null, () => { });
            VisualElement pad = banner.Q(className: "hit-pad");
            Assert.IsNotNull(pad);
            Assert.AreEqual(PickingMode.Position, pad.pickingMode);
            Assert.AreEqual(0, banner.IndexOf(pad), "the pad lies under face and text");
            Assert.AreEqual(-GuideBanner.HitPadding, pad.style.left.value.value, 1e-4f);

            var raid = new GuideBanner();
            raid.Show("Move with the left stick");
            Assert.AreEqual(PickingMode.Ignore, raid.Q(className: "hit-pad").pickingMode);
        }

        [Test]
        public void CampStickHoldsBackPressesThatMayBeTaps()
        {
            var stick = new VirtualJoystick { TapsWorld = true };
            Assert.IsFalse(stick.IsHeld);
            Assert.IsFalse(stick.IsSteering);
            Assert.AreEqual(Vector2.zero, stick.Value);
            // the raid sticks answer at once
            Assert.IsFalse(new VirtualJoystick().TapsWorld);
        }
    }
}
