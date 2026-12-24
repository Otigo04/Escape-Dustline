using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class AnimalGaitTests
    {
        [Test]
        public void LegsAcross_GoTogether_TheOthersTheOtherWay()
        {
            for (float phase = 0f; phase < 1f; phase += 0.13f)
            {
                float a = AnimalGait.Swing(0, phase, 25f);
                Assert.AreEqual(a, AnimalGait.Swing(3, phase, 25f), 0.001f);
                Assert.AreEqual(-a, AnimalGait.Swing(1, phase, 25f), 0.001f);
                Assert.AreEqual(-a, AnimalGait.Swing(2, phase, 25f), 0.001f);
            }
        }

        [Test]
        public void ShortLegs_TakeMoreSteps() =>
            Assert.Greater(AnimalGait.StepsPerMeter(0.13f, 24f), AnimalGait.StepsPerMeter(0.44f, 24f) * 2f);

        // it comes to its goal from any side, never turns faster than allowed and does not circle around it
        [Test]
        public void Walk_BendsToTheGoal_AndArrives()
        {
            foreach (float start in new[] { 0f, 90f, 180f, 271f })
                foreach (float distance in new[] { 0.4f, 1.5f, 6f })
                {
                    Vector3 at = Vector3.zero, goal = new Vector3(0f, 0f, distance);
                    float yaw = start, speed = 0f, turned = 0f;
                    const float dt = 1f / 30f;
                    int step = 0;
                    for (; step < 900 && (goal - at).magnitude > 0.1f; step++)
                    {
                        float before = yaw;
                        AnimalGait.Walk(ref at, ref yaw, ref speed, goal, 1.5f, 200f, dt);
                        turned = Mathf.Max(turned, Mathf.Abs(Mathf.DeltaAngle(before, yaw)));
                    }
                    Assert.Less(step * dt, 4f + distance, $"from {start}, {distance} m");
                    Assert.LessOrEqual(turned, 200f * dt + 0.01f);
                }
        }
    }
}
