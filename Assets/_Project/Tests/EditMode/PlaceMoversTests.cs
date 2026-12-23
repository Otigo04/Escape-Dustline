using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    public class PlaceMoversTests
    {
        [Test]
        public void EveryMovingPart_IsInItsModel()
        {
            foreach (PlaceMovers.Motion m in PlaceMovers.Motions)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointKit.PathOf(m.Model));
                Assert.IsNotNull(model, m.Model);
                Assert.IsTrue(model.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith(m.Part)), m.Model + " " + m.Part);
            }
        }

        [Test]
        public void FerrisWheel_HasItsCabinsOnTheWheel()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointKit.PathOf("Place_FerrisWheel"));
            Transform wheel = model.GetComponentsInChildren<Transform>(true).First(t => t.name == "Anim_Wheel");
            Assert.AreEqual(8, wheel.Cast<Transform>().Count(t => t.name.StartsWith("Anim_Cabin")));
        }

        [Test]
        public void Swing_StaysWithinWhatTheModelAllows()
        {
            PlaceMovers.Motion swing = PlaceMovers.Motions.First(m => m.SwingSeconds > 0f);
            for (float t = 0f; t < 10f; t += 0.1f)
                Assert.That(Mathf.Abs(swing.Angle(t)), Is.LessThanOrEqualTo(28f));
        }
    }
}
