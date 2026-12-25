using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The storey rule (Storeys) and what hangs on it, each once switched off (flat maps, as before) and once on.
    public class StoreysTests
    {
        // far from anything an open scene may hold
        static readonly Vector3 Away = new Vector3(5000f, 0f, 5000f);
        static readonly Vector3 Up = Vector3.up * Storeys.Height;
        static readonly Vector3 Middle = Vector3.up * Storeys.CentreHeight;

        readonly List<GameObject> made = new List<GameObject>();
        bool on;

        [SetUp]
        public void SetUp() => NoiseBus.Clear();

        [TearDown]
        public void TearDown()
        {
            if (on)
                Storeys.Unregister();
            on = false;
            NoiseBus.Clear();
            foreach (GameObject go in made)
                if (go != null)
                    Object.DestroyImmediate(go);
            made.Clear();
        }

        void SwitchOn()
        {
            Storeys.Register();
            on = true;
        }

        GameObject Make(Vector3 at)
        {
            var go = new GameObject("Storey test");
            go.transform.position = at;
            made.Add(go);
            return go;
        }

        Health Body(Vector3 feet)
        {
            var h = Make(feet + Middle).AddComponent<Health>();
            h.Configure(Team.Enemy, 100f);
            return h;
        }

        [Test]
        public void Off_EveryHeightIsTheSameFloor()
        {
            Assert.IsFalse(Storeys.Active);
            foreach (float y in new[] { -5f, 0f, 2.2f, 4f, 8f, 100f })
            {
                Assert.IsTrue(Storeys.Same(0f, y));
                Assert.AreEqual(0f, Storeys.FeetOf(new Vector3(1f, y, 1f), 1.4f));
                Assert.AreEqual(0.35f, Storeys.GroundAt(new Vector3(0f, y, 0f), 0.35f));
            }

            Assert.AreEqual(-1f, Storeys.GroundPull(new Vector3(4f, 0f, 0f)));
            var direction = new Vector3(0.123f, 0f, 0.987f);
            Vector3 same = Storeys.Tilt(direction, Vector3.zero, new Vector3(5f, 1.5f, 5f));
            Assert.IsTrue(same.x == direction.x && same.y == direction.y && same.z == direction.z);
        }

        [Test]
        public void On_TheBorderIsAtTwoPointTwo()
        {
            SwitchOn();
            Assert.IsTrue(Storeys.Same(0f, 2.19f));
            Assert.IsFalse(Storeys.Same(0f, 2.21f));
            Assert.IsTrue(Storeys.Same(4f, 2f), "halfway up a stair counts for the top");
            Assert.IsTrue(Storeys.Same(0f, 2f), "and for the bottom");
            Assert.IsFalse(Storeys.Same(0f, 4f));
        }

        [Test]
        public void On_FeetAndFloors()
        {
            SwitchOn();
            Assert.AreEqual(4f, Storeys.FeetOf(new Vector3(0f, 5.1f, 0f)), 1e-4f);
            Assert.AreEqual(4f, Storeys.FeetOf(new Vector3(0f, 5.595f, 0f), 1.45f), 1e-4f);
            Assert.AreEqual(0, Storeys.FloorOf(-0.2f));
            Assert.AreEqual(0, Storeys.FloorOf(1.1f));
            Assert.AreEqual(1, Storeys.FloorOf(4f));
            Assert.AreEqual(2, Storeys.FloorOf(9.1f));
            Assert.AreEqual(2, Storeys.FloorOf(40f));
        }

        [Test]
        public void On_AShotLeansOnlyOnAStair()
        {
            SwitchOn();
            var flat = Vector3.forward;
            Assert.AreEqual(flat, Storeys.Tilt(flat, Vector3.zero, new Vector3(0f, 0.2f, 5f)), "level");
            Assert.AreEqual(flat, Storeys.Tilt(flat, Vector3.zero, new Vector3(0f, 4f, 5f)), "another storey");
            Vector3 up = Storeys.Tilt(flat, Vector3.zero, new Vector3(0f, 2f, 4f));
            Assert.AreEqual(0.5f, up.y / up.z, 1e-4f);
            Assert.AreEqual(1f, up.magnitude, 1e-4f);
            Assert.Less(Storeys.Tilt(flat, Vector3.up * 2f, new Vector3(0f, 0f, 4f)).y, 0f);
        }

        [Test]
        public void ARollAndAWalkStickToTheStair()
        {
            SwitchOn();
            // the stair falls 4 m on 7 m
            foreach (float speed in new[] { 2f, 4f, 6f, 9f })
                Assert.Less(Storeys.GroundPull(new Vector3(speed, 0f, 0f)), -speed * 4f / 7f);
        }

        [Test]
        public void Grenade_RingAndBlastLieOnTheFloor()
        {
            Assert.AreEqual(0.07f, Grenade.RingHeight(Away + Middle));
            Assert.AreEqual(0.3f, Grenade.BlastHeight(Away + Middle));
            Assert.AreEqual(0.07f, Grenade.RingHeight(Away + Up + Middle));
            SwitchOn();
            Assert.AreEqual(0.07f, Grenade.RingHeight(Away + Middle), 1e-4f);
            Assert.AreEqual(0.3f, Grenade.BlastHeight(Away + Middle), 1e-4f);
            Assert.AreEqual(4.07f, Grenade.RingHeight(Away + Up + Middle), 1e-4f);
            Assert.AreEqual(4.3f, Grenade.BlastHeight(Away + Up + Middle), 1e-4f);
        }

        [Test]
        public void GroundAt_FindsTheFloorBelow_AndTheHallBelowAGallery()
        {
            SwitchOn();
            GameObject floor = Make(Away + Vector3.down * 0.5f), deck = Make(Away + Up + Vector3.down * 0.15f);
            floor.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
            deck.AddComponent<BoxCollider>().size = new Vector3(4f, 0.3f, 4f);
            Physics.SyncTransforms();
            Assert.AreEqual(4f, Storeys.GroundAt(Away + Up + Middle, 0f), 0.01f);
            Assert.AreEqual(4f, Storeys.GroundAt(Away + Up, 0f), 0.01f);
            Assert.AreEqual(0f, Storeys.GroundAt(Away + Middle, 0f), 0.01f);
            Assert.AreEqual(0f, Storeys.GroundAt(Away + Up + Middle + Vector3.right * 6f, 0f), 0.01f);
        }

        [Test]
        public void Blast_StaysOnItsStorey()
        {
            var victims = new List<Health> { Body(Away + Vector3.right), Body(Away + Up + Vector3.right) };
            Assert.AreEqual(2, Blast.Hurt(Away, 20f, 4f, null, victims, null), "flat: height does not count");
            SwitchOn();
            Assert.AreEqual(1, Blast.Hurt(Away, 20f, 4f, null, victims, null));
            Assert.AreEqual(60f, victims[0].Current, 20f);
            Assert.Less(victims[0].Current, victims[1].Current);
            Assert.AreEqual(1, Blast.Hurt(Away + Up + Middle, 20f, 4f, null, victims, null));
        }

        [Test]
        public void Props_BreakOnlyOnTheStoreyOfTheBlast()
        {
            var props = new List<Destructible>();
            foreach (Vector3 at in new[] { Away, Away + Up })
            {
                var prop = Make(at).AddComponent<Destructible>();
                prop.Configure(DestructibleKind.Wood, 1000f, null, Color.red, 0f);
                props.Add(prop);
            }

            Assert.AreEqual(2, Destructible.BlastAll(Away, 20f, 4f, null, props));
            SwitchOn();
            Assert.AreEqual(1, Destructible.BlastAll(Away, 20f, 4f, null, props));
        }

        [Test]
        public void Noise_CarriesHalfAsFarThroughAFloor()
        {
            NoiseBus.Emit(Away + Up + Middle, 20f, 10f);
            Assert.IsTrue(NoiseBus.Heard(Away + Middle + Vector3.right * 15f, 9f, out _));
            SwitchOn();
            Assert.IsFalse(NoiseBus.Heard(Away + Middle + Vector3.right * 15f, 9f, out _));
            Assert.IsTrue(NoiseBus.Heard(Away + Middle + Vector3.right * 9f, 9f, out _));
            Assert.IsTrue(NoiseBus.Heard(Away + Up + Middle + Vector3.right * 15f, 9f, out _));
        }

        [Test]
        public void Container_IsOutOfReachFromAnotherStorey()
        {
            var container = Make(Away + Up).AddComponent<LootContainer>();
            Assert.AreEqual(1f, container.DistanceFrom(Away + Middle + Vector3.right), 1e-3f);
            SwitchOn();
            Assert.IsTrue(float.IsPositiveInfinity(container.DistanceFrom(Away + Middle + Vector3.right)));
            Assert.AreEqual(1f, container.DistanceFrom(Away + Up + Middle + Vector3.right), 1e-3f);
        }

        [Test]
        public void QuestPlace_CountsOnItsStoreyOnly()
        {
            var any = new QuestPlace();
            var gallery = new QuestPlace { floor = 1 };
            Assert.AreEqual(-1, any.floor);
            Assert.AreEqual(-1, JsonUtility.FromJson<QuestPlace>("{\"id\":\"a\",\"x\":3}").floor);
            Assert.AreEqual(0f, any.Height);
            Assert.AreEqual(4f, gallery.Height);
            Assert.IsTrue(gallery.OnFloor(0f), "flat maps do not ask");
            SwitchOn();
            Assert.IsTrue(any.OnFloor(8f));
            Assert.IsFalse(gallery.OnFloor(0f));
            Assert.IsTrue(gallery.OnFloor(4f));
        }

        [Test]
        public void Mind_IsNotThereYetOneStoreyBelow()
        {
            EnemyMind Alerted()
            {
                var mind = new EnemyMind(Away, SquadRoutine.Guard, null);
                mind.Alarm(Away + Up);
                Assert.IsFalse(mind.IsIdle);
                return mind;
            }

            EnemyMind flat = Alerted();
            flat.Tick(new MindSense { Time = 1f, Position = Away + Middle });
            Assert.AreEqual(MindState.Search, flat.State);
            SwitchOn();
            EnemyMind below = Alerted();
            below.Tick(new MindSense { Time = 1f, Position = Away + Middle, Feet = 0f });
            Assert.AreEqual(MindState.Alerted, below.State);
            below.Tick(new MindSense { Time = 2f, Position = Away + Up + Middle, Feet = 4f });
            Assert.AreEqual(MindState.Search, below.State);
        }

        [Test]
        public void Path_ACornerAboveIsNotReachedFromBelow()
        {
            var corners = new[] { Vector3.zero, new Vector3(0.3f, 4f, 0f), new Vector3(0f, 4f, 9f) };
            int index = 1;
            PathSteering.Steer(Vector3.zero, corners, ref index, 0.6f, corners[2]);
            Assert.AreEqual(2, index);
            SwitchOn();
            index = 1;
            PathSteering.Steer(Vector3.zero, corners, ref index, 0.6f, corners[2], 0f);
            Assert.AreEqual(1, index);
            PathSteering.Steer(Vector3.zero, corners, ref index, 0.6f, corners[2], 4f);
            Assert.AreEqual(2, index);
        }

        [Test]
        public void AMapMayHaveMoreFloors_AndTheNextOneDoesNot()
        {
            Storeys.Register(4);
            try
            {
                Assert.AreEqual(4, Storeys.FloorOf(16.2f));
                Assert.AreEqual(4, Storeys.FloorOf(40f));
            }
            finally
            {
                Storeys.Unregister();
            }
            while (Storeys.Active)
                Storeys.Unregister();
            Assert.AreEqual(2, Storeys.FloorOf(40f));
        }
    }
}
