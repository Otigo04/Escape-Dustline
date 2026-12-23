using System.Collections.Generic;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    public class EnemyNavigatorTests
    {
        // far away from the map, so a NavMesh of an open scene never gets in the way
        static readonly Vector3 Arena = new Vector3(5000f, 0f, 5000f);

        NavMeshDataInstance instance;

        [TearDown]
        public void TearDown()
        {
            if (instance.valid)
                NavMesh.RemoveNavMeshData(instance);
        }

        [Test]
        public void Steer_WalksToTheNextCorner_AndSkipsReachedOnes()
        {
            var corners = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.2f, 0f, 0f), new Vector3(0f, 0f, 10f) };
            int index = 1;
            Vector3 dir = PathSteering.Steer(Vector3.zero, corners, ref index, 0.6f, new Vector3(0f, 0f, 10f));

            Assert.AreEqual(2, index, "the corner 0.2 m away counts as reached");
            Assert.AreEqual(1f, dir.z, 0.001f);
            Assert.AreEqual(0f, dir.y, 0.001f);
        }

        [Test]
        public void Steer_WithoutCorners_GoesStraightToTheGoal()
        {
            int index = 1;
            Vector3 dir = PathSteering.Steer(Vector3.zero, new Vector3[0], ref index, 0.6f, new Vector3(3f, 2f, 0f));
            Assert.AreEqual(1f, dir.x, 0.001f);
            Assert.AreEqual(0f, dir.y, 0.001f);
        }

        [Test]
        public void NoNavMesh_FallsBackToStraight()
        {
            var nav = new EnemyNavigator();
            Vector3 from = new Vector3(9000f, 1f, 9000f);
            Vector3 dir = nav.Direction(from, from + new Vector3(0f, 0f, 8f), 0f);

            Assert.IsFalse(nav.HasPath);
            Assert.AreEqual(1f, dir.z, 0.001f);
        }

        [Test]
        public void AWall_IsWalkedAround()
        {
            BuildArena();
            var nav = new EnemyNavigator();
            Vector3 from = Arena + new Vector3(-10f, 0f, 0f);
            Vector3 goal = Arena + new Vector3(10f, 0f, 0f);

            Vector3 dir = nav.Direction(from, goal, 0f);

            Assert.IsTrue(nav.HasPath);
            Assert.Greater(Mathf.Abs(dir.z), 0.3f, "the first leg leaves the straight line to get around the wall");
        }

        [Test]
        public void AGuardThatNeverWalked_KnowsThatTheMapHasWalls()
        {
            BuildArena();
            var nav = new EnemyNavigator();
            Assert.IsTrue(nav.OnMesh(Arena + new Vector3(-10f, 0f, 0f), 0f));
            Assert.IsFalse(nav.HasPath, "it has not walked yet");
            Assert.IsFalse(new EnemyNavigator().OnMesh(new Vector3(9000f, 1f, 9000f), 0f), "a map without a NavMesh");
        }

        [Test]
        public void AGoalInsideAWall_HasAnEndInFrontOfIt()
        {
            BuildArena();
            var nav = new EnemyNavigator();
            Vector3 goal = Arena + new Vector3(-0.3f, 0f, 0f), start = Arena + new Vector3(-10f, 0f, 0f), wall = Arena + new Vector3(-1.4f, 0f, 0f);
            nav.Direction(start, goal, 0f);
            Assert.IsFalse(nav.AtEnd(start), "still on the way");
            nav.Direction(wall, goal, 1f);
            Assert.IsTrue(nav.AtEnd(wall), "closer it does not get");
        }

        // a 40 x 40 m floor with a wall (not walkable) across the middle, 20 m long
        void BuildArena()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = new Vector3(40f, 0.1f, 40f), area = 0,
                    transform = Matrix4x4.TRS(Arena + new Vector3(0f, -0.05f, 0f), Quaternion.identity, Vector3.one)
                },
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box, size = new Vector3(1f, 3f, 20f), area = 1,
                    transform = Matrix4x4.TRS(Arena + new Vector3(0f, 1.5f, 0f), Quaternion.identity, Vector3.one)
                },
            };

            // the bounds are local to the data's position (Arena), the sources are in world space
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
                new Bounds(Vector3.zero, new Vector3(50f, 10f, 50f)), Arena, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
        }
    }
}
