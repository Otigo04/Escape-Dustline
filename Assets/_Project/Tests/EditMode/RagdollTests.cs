using Dustline.Characters;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // A limp body without a scene: it falls, stays together, stays out of floor and wall and comes to rest.
    public class RagdollTests
    {
        // flat ground at 0 and, if asked for, a wall that fills everything beyond x
        sealed class Room : RagdollSim.IWorld
        {
            public float Wall = float.PositiveInfinity, Floor;

            public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 at, out Vector3 normal)
            {
                float best = 1f;
                at = to;
                normal = Vector3.up;
                Vector3 way = to - from;
                bool hit = false;
                if (way.y < 0f && from.y - radius >= Floor && to.y - radius < Floor)
                {
                    best = (from.y - radius - Floor) / -way.y;
                    hit = true;
                }
                if (way.x > 0f && from.x + radius <= Wall && to.x + radius > Wall && (Wall - radius - from.x) / way.x < best)
                {
                    best = (Wall - radius - from.x) / way.x;
                    normal = Vector3.left;
                    hit = true;
                }
                if (hit)
                    at = from + way * best;
                return hit;
            }

            public bool Ground(Vector3 point, float above, out float y)
            {
                y = Floor;
                return true;
            }
        }

        static Vector3[] Standing(float size = 1.1f)
        {
            var p = new[]
            {
                new Vector3(0f, 0.59f, 0f), new Vector3(0f, 0.94f, 0f), new Vector3(0f, 1.135f, 0f),
                new Vector3(-0.31f, 0.9f, 0f), new Vector3(0.31f, 0.9f, 0f), new Vector3(-0.325f, 0.7f, 0f), new Vector3(0.325f, 0.7f, 0f),
                new Vector3(-0.335f, 0.53f, 0.01f), new Vector3(0.335f, 0.53f, 0.01f), new Vector3(-0.12f, 0.54f, 0f), new Vector3(0.12f, 0.54f, 0f),
                new Vector3(-0.12f, 0.3f, 0f), new Vector3(0.12f, 0.3f, 0f), new Vector3(-0.12f, 0.083f, 0f), new Vector3(0.12f, 0.083f, 0f)
            };
            for (int i = 0; i < p.Length; i++)
                p[i] *= size;
            return p;
        }

        static float Run(RagdollSim sim, float most = 8f)
        {
            float t = 0f;
            for (; t < most && !sim.Settled; t += 1f / 30f)
                sim.Tick(1f / 30f);
            return t;
        }

        static readonly Vector3[] Pushes =
        {
            new Vector3(2f, 0f, 0f), new Vector3(-2f, 0f, 0f), new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, -2f), new Vector3(4f, 0f, 3f), Vector3.zero
        };

        [Test]
        public void HeFalls_AndLiesStill([ValueSource(nameof(Pushes))] Vector3 push, [Values(1.1f, 2.1f)] float size)
        {
            var sim = new RagdollSim(Standing(size), size, new Room());
            sim.Hit(push, new Vector3(0f, 0.9f * size, 0f));
            Assert.Less(Run(sim), 6.5f, "no simulation without an end");
            Assert.IsTrue(sim.Settled);
            if (push != Vector3.zero)
                Assert.Less(sim.Points[RagdollSim.Neck].y, 0.5f * size, "he does not stay on his feet");
        }

        [Test]
        public void HeStaysTogether_AndAboveTheGround([ValueSource(nameof(Pushes))] Vector3 push)
        {
            Vector3[] start = Standing();
            var sim = new RagdollSim(start, 1.1f, new Room());
            sim.Hit(push * 2f, start[RagdollSim.Neck]);
            (int, int)[] limbs =
            {
                (RagdollSim.Pelvis, RagdollSim.Neck), (RagdollSim.ShoulderL, RagdollSim.ElbowL), (RagdollSim.ElbowR, RagdollSim.HandR),
                (RagdollSim.HipL, RagdollSim.KneeL), (RagdollSim.KneeR, RagdollSim.FootR), (RagdollSim.Neck, RagdollSim.Head)
            };
            for (int i = 0; i < 240 && !sim.Settled; i++)
            {
                sim.Tick(1f / 60f);
                foreach (Vector3 p in sim.Points)
                {
                    Assert.IsFalse(float.IsNaN(p.x + p.y + p.z));
                    Assert.Greater(p.y, 0f);
                }
            }
            foreach (var (a, b) in limbs)
            {
                float was = Vector3.Distance(start[a], start[b]);
                Assert.AreEqual(was, Vector3.Distance(sim.Points[a], sim.Points[b]), was * 0.2f, $"{a} to {b}");
            }
        }

        // Mori lay there as an empty coat: his legs had folded up into it.
        [Test]
        public void ABigBody_KeepsItsLegsOut([ValueSource(nameof(Pushes))] Vector3 push)
        {
            const float size = 2.09f;
            var sim = new RagdollSim(Standing(size), size, new Room(), 0.37f * size);
            sim.Hit(push * 0.4f + Vector3.forward * 0.3f, new Vector3(0f, size, 0f));
            Run(sim);
            Assert.IsTrue(sim.Settled);
            Assert.Greater(Vector3.Distance(sim.Points[RagdollSim.FootL], sim.Points[RagdollSim.Neck]), 0.66f * size);
            Assert.Greater(Vector3.Distance(sim.Points[RagdollSim.FootR], sim.Points[RagdollSim.Neck]), 0.66f * size);
        }

        [Test]
        public void AWall_StopsHim()
        {
            var sim = new RagdollSim(Standing(), 1.1f, new Room { Wall = 0.8f });
            sim.Throw(new Vector3(9f, 0f, 0f));
            Run(sim);
            foreach (Vector3 p in sim.Points)
                Assert.Less(p.x, 0.8f);
        }

        [Test]
        public void ABlast_ThrowsHim_ButNotAcrossTheMap()
        {
            var sim = new RagdollSim(Standing(), 1.1f, new Room());
            sim.Throw(new Vector3(9f, 0f, 0f));
            Run(sim);
            Assert.That(sim.Points[RagdollSim.Pelvis].x, Is.InRange(1.5f, 9f));
        }

        [Test]
        public void OverAnEdge_HeFallsToTheFloorBelow()
        {
            var sim = new RagdollSim(Standing(), 1.1f, new Room { Floor = -4f });
            Run(sim);
            Assert.That(sim.Points[RagdollSim.Pelvis].y, Is.InRange(-4f, -3.2f));
        }

        [Test]
        public void AShotgunKicksHarder_ABossHardlyMoves()
        {
            Assert.Greater(CharacterRagdoll.Kick(15f, true, 0.45f), CharacterRagdoll.Kick(15f, false, 0.45f) * 1.5f);
            Assert.Less(CharacterRagdoll.Kick(60f, false, 0.06f), CharacterRagdoll.Kick(60f, false, 0.45f) * 0.4f);
        }
    }
}
