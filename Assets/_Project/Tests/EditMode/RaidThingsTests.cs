using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaidThingsTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made)
                Object.DestroyImmediate(go);
            made.Clear();
        }

        // The same small world, built once more like another device would load it.
        List<Component> World(float lastX = 3f)
        {
            var root = new GameObject("Map");
            made.Add(root);
            var list = new List<Component>();
            foreach (float x in new[] { 1f, 2f, lastX })
            {
                var crate = new GameObject("Crate");
                crate.transform.SetParent(root.transform, false);
                crate.transform.localPosition = new Vector3(x, 0f, 0f);
                list.Add(crate.AddComponent<BoxCollider>());
            }
            return list;
        }

        [Test]
        public void TwoDevices_GiveTheSameNumbers_InAnyOrder()
        {
            List<Component> here = World(), there = World();
            var a = new RaidThings(here);
            var b = new RaidThings(Enumerable.Reverse(there));
            Assert.AreEqual(3, a.Count);
            Assert.AreEqual(0, a.Twins);
            Assert.AreEqual(a.Checksum, b.Checksum);
            for (int i = 0; i < here.Count; i++)
            {
                Assert.AreEqual(a.NumberOf(here[i]), b.NumberOf(there[i]));
                Assert.AreSame(there[i], b.Of(a.NumberOf(here[i])));
            }
        }

        [Test]
        public void AnotherWorld_IsNoticed()
        {
            Assert.AreNotEqual(new RaidThings(World()).Checksum, new RaidThings(World(3.01f)).Checksum);
            Assert.AreNotEqual(new RaidThings(World()).Checksum, new RaidThings(World().Take(2)).Checksum);
            Assert.AreEqual(1, new RaidThings(World(2f)).Twins);
        }

        [Test]
        public void WhatCameLater_HasNoNumber()
        {
            List<Component> world = World();
            var things = new RaidThings(world.Take(2));
            Assert.AreEqual(-1, things.NumberOf(world[2]));
            Assert.AreEqual(-1, things.NumberOf(null));
            Assert.IsNull(things.Of(-1));
            Assert.IsNull(things.Of(2));
            int number = things.NumberOf(world[0]);
            Object.DestroyImmediate(world[0].gameObject);
            Assert.IsNull(things.Of(number), "gone is gone, the others keep their numbers");
        }
    }
}
