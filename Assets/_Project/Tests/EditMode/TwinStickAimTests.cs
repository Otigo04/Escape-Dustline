using Dustline.Player;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class TwinStickAimTests
    {
        static Vector3 Dir(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;

        [Test]
        public void LightPush_AimsWithoutFiring_FarPush_Fires()
        {
            var aim = new TwinStickAim();
            Assert.IsFalse(aim.Update(0.1f, Dir(0f), 0.016f));
            Assert.IsTrue(aim.Update(0.4f, Dir(0f), 0.016f));
            Assert.IsFalse(aim.Firing);
            aim.Update(0.8f, Dir(0f), 0.016f);
            Assert.IsTrue(aim.Firing);
        }

        [Test]
        public void Firing_HoldsWhileTheThumbSagsALittle()
        {
            var aim = new TwinStickAim();
            aim.Update(0.8f, Dir(0f), 0.016f);
            aim.Update(TwinStickAim.FireFrom - 0.05f, Dir(0f), 0.016f);
            Assert.IsTrue(aim.Firing);
            aim.Update(TwinStickAim.FireFrom - TwinStickAim.FireHysteresis - 0.05f, Dir(0f), 0.016f);
            Assert.IsFalse(aim.Firing);
        }

        [Test]
        public void FreshTouch_TakesTheThumbDirectionAtOnce()
        {
            var aim = new TwinStickAim();
            aim.Update(0.7f, Dir(90f), 0.016f);
            Assert.Less(Vector3.Angle(aim.Direction, Dir(90f)), 0.1f);
        }

        [Test]
        public void AThumbTwitch_MovesTheAimOnlyALittle()
        {
            var aim = new TwinStickAim();
            aim.Update(0.7f, Dir(0f), 0.016f);
            // one frame with the thumb 60 degrees off, then back
            aim.Update(0.7f, Dir(60f), 0.016f);
            Assert.Less(Vector3.Angle(aim.Direction, Dir(0f)), 25f);
            for (int i = 0; i < 5; i++)
                aim.Update(0.7f, Dir(0f), 0.016f);
            Assert.Less(Vector3.Angle(aim.Direction, Dir(0f)), 5f);
        }

        [Test]
        public void AHeldTurn_ArrivesWithinATenthOfASecond()
        {
            var aim = new TwinStickAim();
            aim.Update(0.7f, Dir(0f), 0.016f);
            for (int i = 0; i < 6; i++)
                aim.Update(0.7f, Dir(90f), 0.016f);
            Assert.Less(Vector3.Angle(aim.Direction, Dir(90f)), 15f);
        }

        [Test]
        public void Release_StopsAimingAndFiring()
        {
            var aim = new TwinStickAim();
            aim.Update(0.9f, Dir(0f), 0.016f);
            aim.Update(0f, Dir(0f), 0.016f);
            Assert.IsFalse(aim.Aiming);
            Assert.IsFalse(aim.Firing);
        }

        [Test]
        public void Assist_PullsToAnEnemyCloseToTheLine_OnlyWithinAngleAndRange()
        {
            Vector3 origin = Vector3.zero;
            Vector3 near = Dir(7f) * 8f;
            Vector3 aimed = AimAssist.Adjust(origin, Dir(0f), new[] { near }, 15f);
            Assert.Less(Vector3.Angle(aimed, near), 0.1f);

            Vector3 wide = Dir(25f) * 8f;
            Assert.Less(Vector3.Angle(AimAssist.Adjust(origin, Dir(0f), new[] { wide }, 15f), Dir(0f)), 0.1f);

            Vector3 far = Dir(3f) * 30f;
            Assert.Less(Vector3.Angle(AimAssist.Adjust(origin, Dir(0f), new[] { far }, 15f), Dir(0f)), 0.1f);
        }

        [Test]
        public void Assist_PicksTheEnemyNearestTheLine()
        {
            Vector3 a = Dir(8f) * 6f;
            Vector3 b = Dir(-3f) * 10f;
            Vector3 aimed = AimAssist.Adjust(Vector3.zero, Dir(0f), new[] { a, b }, 15f);
            Assert.Less(Vector3.Angle(aimed, b), 0.1f);
        }
    }
}
