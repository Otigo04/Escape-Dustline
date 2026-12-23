using System.Collections.Generic;
using Dustline.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Walls stop blasts, grenades in flight and guns that reach through them. Cover does not stop a blast.
    public class WallsInFightsTests
    {
        // far away from the map, so nothing of an open scene stands in between
        static readonly Vector3 Place = new Vector3(3000f, 0f, 3000f);

        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made)
                if (go != null)
                    Object.DestroyImmediate(go);
            made.Clear();
        }

        GameObject Box(float x, float thick, float height, float wide)
        {
            var go = new GameObject("Wall");
            made.Add(go);
            go.transform.position = Place + new Vector3(x, height * 0.5f, 0f);
            go.AddComponent<BoxCollider>().size = new Vector3(thick, height, wide);
            Physics.SyncTransforms();
            return go;
        }

        Health Body(float x)
        {
            var go = new GameObject("Body");
            made.Add(go);
            go.transform.position = Place + new Vector3(x, 1.1f, 0f);
            var health = go.AddComponent<Health>();
            health.Configure(Team.Player, 100f);
            return health;
        }

        bool Hurts(Health body) => Blast.Hurt(Place, 60f, 5f, null, new[] { body }, null) == 1;

        [Test]
        public void ABlast_DoesNotGoThroughAWall()
        {
            Health body = Body(3f);
            Assert.IsTrue(Hurts(body), "nothing in between");
            Box(1.5f, 0.3f, 3f, 6f);
            Assert.IsFalse(Hurts(body));
        }

        [Test]
        public void ABlast_ReachesOverCover_AndAroundAPost()
        {
            Health body = Body(3f);
            Box(1.5f, 0.5f, 1.2f, 6f);
            Box(2f, 0.2f, 4f, 0.2f);
            Assert.IsTrue(Hurts(body));
        }

        [Test]
        public void WhatABlastBreaks_IsNoShelter()
        {
            Health body = Body(3f);
            Box(1.5f, 0.3f, 3f, 6f).AddComponent<Destructible>();
            Assert.IsTrue(Hurts(body));
        }

        [Test]
        public void AGrenade_FliesOverAFence_AndStopsBeforeAHouse()
        {
            Vector3 from = Place + new Vector3(0f, 1.8f, 0f), to = Place + new Vector3(8f, 1.1f, 0f);
            GameObject fence = Box(4f, 0.2f, 2f, 6f);
            Assert.IsTrue(Grenade.FliesFree(from, to, out Vector3 stop));
            Assert.AreEqual(to, stop);

            Object.DestroyImmediate(fence);
            Box(4f, 0.2f, 5f, 6f);
            Assert.IsFalse(Grenade.FliesFree(from, to, out stop));
            Assert.Less(stop.x, Place.x + 3.9f);
            Assert.Greater(stop.x, Place.x + 3f);
        }

        [Test]
        public void AShot_StartsBeforeTheWallTheGunReachesThrough()
        {
            Vector3 body = Place + Vector3.up * 1.1f, muzzle = Place + new Vector3(0.9f, 1.3f, 0f);
            Box(0.65f, 0.1f, 1.1f, 4f);
            Assert.AreEqual(muzzle, Projectile.ClearMuzzle(body, muzzle), "over low cover it shoots freely");
            Box(0.65f, 0.1f, 3f, 4f);
            Assert.Less(Projectile.ClearMuzzle(body, muzzle).x, Place.x + 0.5f);
        }
    }
}
