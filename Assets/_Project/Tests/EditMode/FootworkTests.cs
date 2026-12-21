using Dustline.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Hips and feet while the body looks somewhere else, and the soft kick of recoil and hits.
    public class FootworkTests
    {
        const float Dt = 1f / 60f;

        static Footwork Walk(float yaw, Vector3 velocity, int frames = 60)
        {
            var feet = new Footwork();
            for (int i = 0; i < frames; i++)
                feet.Tick(Dt, yaw, velocity);
            return feet;
        }

        [Test]
        public void Forward_KeepsTheHipsStraight()
        {
            Footwork feet = Walk(0f, Vector3.forward * 4f);
            Assert.AreEqual(0f, feet.HipYaw, 0.1f);
            Assert.IsFalse(feet.Backwards);
        }

        [Test]
        public void Strafe_TurnsTheHipsToTheSide()
        {
            Assert.AreEqual(Footwork.MaxTwist, Walk(0f, Vector3.right * 4f).HipYaw, 0.5f);
            Assert.AreEqual(-Footwork.MaxTwist, Walk(0f, Vector3.left * 4f).HipYaw, 0.5f);
        }

        [Test]
        public void Backpedal_RunsTheGaitBackwards()
        {
            Footwork back = Walk(90f, Vector3.left * 4f);
            Assert.IsTrue(back.Backwards);
            Assert.AreEqual(0f, back.HipYaw, 0.1f);

            // back and to the right: the hips point to the front left, the steps go the other way
            Footwork diagonal = Walk(0f, new Vector3(1f, 0f, -1f) * 3f);
            Assert.IsTrue(diagonal.Backwards);
            Assert.AreEqual(-45f, diagonal.HipYaw, 0.5f);
        }

        [Test]
        public void Standing_KeepsTheFeetPlanted_UntilTheTwistIsTooBig()
        {
            Footwork feet = Walk(0f, Vector3.zero, 5);
            feet.Tick(Dt, 30f, Vector3.zero);
            Assert.AreEqual(-30f, feet.HipYaw, 0.01f);
            Assert.IsFalse(feet.Stepping);

            feet.Tick(Dt, 70f, Vector3.zero);
            Assert.IsTrue(feet.Stepping);
            for (int i = 0; i < 60; i++)
                feet.Tick(Dt, 70f, Vector3.zero);
            Assert.AreEqual(0f, feet.HipYaw, 0.6f);
            Assert.IsFalse(feet.Stepping);
        }

        [TestCase(1f / 120f)]
        [TestCase(1f / 30f)]
        public void Kick_RisesSoftly_PeaksAboutOne_AndSettles(float dt)
        {
            var kick = new Kick(26f);
            kick.Punch();
            Assert.AreEqual(0f, kick.Value);
            float peak = 0f;
            for (float t = 0f; t < 1f; t += dt)
            {
                kick.Step(dt);
                Assert.GreaterOrEqual(kick.Value, -0.01f, "no swinging past the middle");
                peak = Mathf.Max(peak, kick.Value);
            }

            Assert.That(peak, Is.InRange(0.7f, 1.25f));
            Assert.AreEqual(0f, kick.Value, 0.001f);
        }
    }
}
