using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Nothing is searched or picked up through a wall, and nothing the player stands in front of is ever held back.
    public class ReachLineTests
    {
        // far away from the map, so nothing of an open scene stands in between
        static readonly Vector3 Place = new Vector3(3000f, 0f, 3300f);
        // the middle of a player whose feet are on the ground, 1.6 m in front of the thing
        static readonly Vector3 Player = Place + new Vector3(-1.6f, 1.1f, 0f);

        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made)
                if (go != null)
                    Object.DestroyImmediate(go);
            made.Clear();
        }

        GameObject Box(string name, Vector3 at, Vector3 size, float yaw = 0f)
        {
            var go = new GameObject(name);
            made.Add(go);
            go.transform.SetPositionAndRotation(Place + at, Quaternion.Euler(0f, yaw, 0f));
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * size.y * 0.5f;
            Physics.SyncTransforms();
            return go;
        }

        GameObject Crate(float height = 0.7f, float yaw = 0f)
        {
            GameObject crate = Box("Crate", Vector3.zero, new Vector3(0.8f, height, 1f), yaw);
            crate.AddComponent<LootContainer>();
            return crate;
        }

        static bool Free(GameObject thing, Vector3 player) =>
            ReachLine.Free(player, thing.transform, thing.GetComponent<Collider>(), thing.transform.position.y);

        static readonly Vector3 WallSize = new Vector3(0.25f, 3f, 6f);

        [Test]
        public void AWall_HoldsBack([Values(0f, 30f, 45f, 90f)] float yaw)
        {
            GameObject crate = Crate(yaw: yaw);
            Assert.IsTrue(Free(crate, Player));
            Box("Wall", new Vector3(-0.85f, 0f, 0f), WallSize);
            Assert.IsFalse(Free(crate, Player));
            // from the other side it is as near as before
            Assert.IsTrue(Free(crate, Place + new Vector3(1.6f, 1.1f, 0f)));
        }

        [Test]
        public void ACrateAgainstTheWall_OrALittleInIt_IsReachedFromItsOwnSideOnly([Values(-0.525f, -0.45f)] float wall)
        {
            GameObject crate = Crate();
            Box("Wall", new Vector3(wall, 0f, 0f), WallSize);
            Assert.IsTrue(Free(crate, Place + new Vector3(1.4f, 1.1f, 0f)));
            Assert.IsTrue(Free(crate, Place + new Vector3(0.1f, 1.1f, 1.4f)), "along the wall");
            Assert.IsFalse(Free(crate, Player));
        }

        [Test]
        public void TheOwnCollider_EvenATallOne_IsNoWall()
        {
            Assert.IsTrue(Free(Crate(2.1f), Player));
        }

        [Test]
        public void ADeskAroundIt_AnotherCrate_ABody_AndWhatBreaks_AreNoWalls()
        {
            GameObject crate = Crate();
            Box("Shelf", Vector3.zero, new Vector3(1.4f, 2f, 1.6f));
            Assert.IsTrue(Free(crate, Player), "furniture around it");
            Box("Locker", new Vector3(-0.9f, 0f, 0f), new Vector3(0.2f, 2f, 3f)).AddComponent<LootContainer>();
            Assert.IsTrue(Free(crate, Player), "another container");
            Box("Body", new Vector3(-0.9f, 0f, 0f), new Vector3(0.3f, 2f, 3f)).AddComponent<Health>();
            Assert.IsTrue(Free(crate, Player), "a body");
            Box("Glass", new Vector3(-0.9f, 0f, 0f), new Vector3(0.1f, 3f, 3f)).AddComponent<Destructible>();
            Assert.IsTrue(Free(crate, Player), "what breaks");
        }

        [Test]
        public void ItReachesOverACounter_AndPastAPost()
        {
            GameObject crate = Crate();
            Box("Counter", new Vector3(-0.8f, 0f, 0f), new Vector3(0.3f, 1.1f, 6f));
            Box("Post", new Vector3(-0.8f, 0f, 0f), new Vector3(0.15f, 3f, 0.15f));
            Assert.IsTrue(Free(crate, Player));
        }

        [Test]
        public void ABodyOrAPickup_LiesBehindAWallToo()
        {
            var body = new GameObject("Body");
            made.Add(body);
            body.transform.position = Place;
            Assert.IsTrue(ReachLine.Free(Player, body.transform, null, 0f));
            Box("Wall", new Vector3(-0.3f, 0f, 0f), WallSize);
            Assert.IsFalse(ReachLine.Free(Player, body.transform, null, 0f));
            // at a slant along the wall the side of the body must not count as in front of it
            Assert.IsFalse(ReachLine.Free(Place + new Vector3(-0.8f, 1.1f, 1.2f), body.transform, null, 0f));
        }

        // Without a NavMesh there is no place to stand at all: the line proves nothing, so the thing stays within reach.
        [Test]
        public void WithoutAnOpenSide_ItStaysReachable()
        {
            GameObject crate = Crate();
            Box("Wall", new Vector3(-0.85f, 0f, 0f), WallSize);
            Assert.IsFalse(ReachLine.HasOpenSide(crate.transform, crate.GetComponent<Collider>(), 0f, 0f));
            Assert.IsTrue(crate.GetComponent<LootContainer>().ReachableFrom(Player));
        }
    }
}
