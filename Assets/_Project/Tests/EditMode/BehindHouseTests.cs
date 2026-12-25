using Dustline.CameraRig;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Who is drawn over a house because it hides him from the camera (OcclusionFader.People). The camera looks down at 50
    // degrees towards north east, so it stands in the south west.
    public class BehindHouseTests
    {
        static readonly Vector3 ToCamera = -(Quaternion.Euler(50f, 45f, 0f) * Vector3.forward);

        static bool Before(Vector3 point, float yaw = 0f, float ground = 0f) =>
            OcclusionFader.StandsBefore(new Vector3(10f, ground, -4f), yaw, new Vector2(8f, 6f), ground, ground + 5f, new Vector3(10f, ground, -4f) + point, ToCamera);

        [Test]
        public void TheHouse_CoversWhoStandsBehindIt_NotWhoStandsBeforeIt()
        {
            foreach (float ground in new[] { 0f, 8f })
                foreach (float yaw in new[] { 0f, 90f, 30f })
                {
                    Assert.IsTrue(Before(new Vector3(3.8f, 1.1f, 3.8f), yaw, ground), $"north east, yaw {yaw}, ground {ground}");
                    Assert.IsFalse(Before(new Vector3(-6f, 1.1f, -6f), yaw, ground), $"south west, yaw {yaw}, ground {ground}");
                    Assert.IsFalse(Before(new Vector3(9f, 1.1f, 9f), yaw, ground), $"far behind, he is seen over the roof, yaw {yaw}, ground {ground}");
                }
        }

        [Test]
        public void TheFigure_IsPutOnAndTakenOff_WithoutATrace()
        {
            var go = new GameObject("body");
            var own = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var shader = Resources.Load<Shader>("Fx/Behind");
            Assert.IsNotNull(shader, "it has to be in the build");
            var extra = new Material(shader);
            try
            {
                var body = go.AddComponent<SkinnedMeshRenderer>();
                body.sharedMaterials = new[] { own };
                OcclusionFader.AddLast(body, extra);
                CollectionAssert.AreEqual(new[] { own, extra }, body.sharedMaterials);
                OcclusionFader.TakeOff(body, extra);
                CollectionAssert.AreEqual(new[] { own }, body.sharedMaterials);
                OcclusionFader.TakeOff(body, extra);
                CollectionAssert.AreEqual(new[] { own }, body.sharedMaterials);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(own);
                Object.DestroyImmediate(extra);
            }
        }
    }
}
