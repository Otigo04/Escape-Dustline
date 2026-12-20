using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RoadMeshTests
    {
        [Test]
        public void Strip_HasTwoVerticesPerPoint_AndTwoTrianglesPerSegment()
        {
            RoadMesh.Strip(new[] { Vector2.zero, new Vector2(0f, 10f), new Vector2(0f, 20f) }, 4f, out Vector3[] v, out int[] t);
            Assert.AreEqual(6, v.Length);
            Assert.AreEqual(12, t.Length);
        }

        [Test]
        public void Strip_OnAStraightRoad_EdgesAreHalfTheWidthOut()
        {
            RoadMesh.Strip(new[] { Vector2.zero, new Vector2(0f, 10f) }, 4f, out Vector3[] v, out _);
            Assert.AreEqual(2f, Mathf.Abs(v[0].x), 0.001f);
            Assert.AreEqual(2f, Mathf.Abs(v[1].x), 0.001f);
            Assert.AreEqual(-v[0].x, v[1].x, 0.001f);
            Assert.AreEqual(0f, v[0].y, 0.001f);
        }

        [Test]
        public void Strip_AtACorner_KeepsTheFullWidthOnBothLegs()
        {
            RoadMesh.Strip(new[] { Vector2.zero, new Vector2(10f, 0f), new Vector2(10f, 10f) }, 4f, out Vector3[] v, out _);
            // the inner corner vertex sits 2 m from both legs
            Vector3 inner = v[2].z > 0f ? v[2] : v[3];
            Assert.AreEqual(2f, inner.z, 0.001f);
            Assert.AreEqual(8f, inner.x, 0.001f);
        }

        [Test]
        public void Strip_FacesUp()
        {
            RoadMesh.Strip(new[] { Vector2.zero, new Vector2(0f, 10f) }, 4f, out Vector3[] v, out int[] t);
            Vector3 normal = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
            Assert.Greater(normal.y, 0f);
        }
    }
}
