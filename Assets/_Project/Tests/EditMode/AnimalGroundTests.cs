using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // "hund und tiere gehen in props einfach rein": what an animal walks around although the scene has no collider for it.
    public class AnimalGroundTests
    {
        [Test]
        public void APiece_BlocksItsTurnedRectangle_AndTheWidthOfTheBody()
        {
            var ground = new AnimalGround();
            // 4 m along x, turned by a quarter: now along z
            ground.Add(new Vector2(10f, 10f), new Vector2(4f, 0.4f), 90f);
            Assert.IsTrue(ground.Blocked(new Vector3(10f, 0f, 11.9f), 0.05f));
            Assert.IsFalse(ground.Blocked(new Vector3(11.9f, 0f, 10f), 0.05f));
            Assert.IsTrue(ground.Blocked(new Vector3(10.4f, 0f, 10f), 0.3f), "the body is wider than its middle");
            Assert.IsFalse(ground.Blocked(new Vector3(10.6f, 0f, 10f), 0.3f));
            Assert.IsFalse(new AnimalGround().Blocked(Vector3.zero, Vector3.one, 0.3f));
        }

        [Test]
        public void AWay_ThroughAPieceIsBlocked_AndAroundItIsNot()
        {
            var ground = new AnimalGround();
            ground.Add(Vector2.zero, new Vector2(0.4f, 0.4f), 30f);
            Assert.IsTrue(ground.Blocked(new Vector3(-9f, 0f, 0f), new Vector3(9f, 0f, 0f), 0.12f), "even something small in the middle of a long way");
            Assert.IsFalse(ground.Blocked(new Vector3(-9f, 0f, 1f), new Vector3(9f, 0f, 1f), 0.32f));
        }

        [Test]
        public void WhatIsSolid_OrOnlyGrass_IsNotListed()
        {
            foreach (string piece in new[] { "Mailbox", "Bicycle", "VegBed", "Gnome", "Bush", "Clothesline" })
                Assert.IsTrue(AnimalGround.InTheWay(SuburbsKit.Props[piece]), piece);
            foreach (string piece in new[] { "Grass_Tuft", "Flower_Patch", "Crop_Row", "Graffiti_Tag", "StringLights" })
                Assert.IsFalse(AnimalGround.InTheWay(SuburbsKit.Props[piece]), piece);
            Assert.IsFalse(AnimalGround.InTheWay(SuburbsKit.Props["Car_Van"]), "the physics know it");
        }

        // The two maps with animals in their scene: the small things are known, and every animal finds room beside its place.
        [Test]
        public void TheAnimalsOfTheVillages_HaveRoom()
        {
            foreach (var (id, spots) in new[] { ("valeria", ValeriaDressing.Life()), ("suburbs", SuburbsDressing.Life()) })
            {
                AnimalGround ground = AnimalGround.Of(id);
                Assert.Greater(ground.Count, 100, id);
                foreach (LifeSpot spot in spots)
                {
                    IEnumerable<Vector3> around = Enumerable.Range(0, 24).Select(i => spot.Position + new Vector3(Mathf.Cos(i), 0f, Mathf.Sin(i)) * (0.1f * i));
                    Assert.IsTrue(around.Any(p => !ground.Blocked(p, 0.32f)), $"{id}: {spot.Kind} at {spot.Position}");
                }
            }
        }
    }
}
