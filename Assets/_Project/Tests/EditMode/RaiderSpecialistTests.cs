using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // The raiders' specialists (Enemies/Raiders): who comes when, and that every attack has its way out.
    public class RaiderSpecialistTests
    {
        static readonly string[] Everybody = EnemyRoster.Specialists.Append(EnemyRoster.CampChief).ToArray();

        // A scavenger placed in a house during the raid was a red capsule.
        [Test]
        public void EveryRaiderOfARaid_HasAFigure()
        {
            var content = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            foreach (string kind in new[] { EnemyRoster.Scavenger, EnemyRoster.Raider, EnemyRoster.Rifleman, EnemyRoster.Shotgunner, EnemyRoster.Tank, EnemyRoster.Bomber, EnemyRoster.Stormer, EnemyRoster.CampChief })
                Assert.IsNotNull(content.Prefab(kind).GetComponent<Dustline.Characters.EnemyAvatar>(), kind);
            foreach (string kind in EnemyRoster.Specialists)
                Assert.IsNotNull(content.Prefab(kind).GetComponent<Dustline.Characters.EnemyAvatar>(), kind);
        }

        [Test]
        public void SpecialistsComeOneByOne_TheWorstLast()
        {
            var random = new System.Random(4);
            HashSet<string> At(float difficulty) => new HashSet<string>(Enumerable.Range(0, 400).Select(_ => EnemyRoster.PickSpecialist(difficulty, new string[0], random)));
            CollectionAssert.AreEquivalent(new[] { EnemyRoster.Hornblower }, At(0f));
            CollectionAssert.AreEquivalent(new[] { EnemyRoster.Hornblower, EnemyRoster.Medic, EnemyRoster.Trapper }, At(0.3f));
            CollectionAssert.AreEquivalent(EnemyRoster.Specialists, At(0.9f));
        }

        [Test]
        public void AGroup_HasNoSpecialistTwice()
        {
            var random = new System.Random(8);
            for (int run = 0; run < 50; run++)
            {
                var group = new List<string>();
                for (string next = EnemyRoster.PickSpecialist(1f, group, random); next != null; next = EnemyRoster.PickSpecialist(1f, group, random))
                    group.Add(next);
                CollectionAssert.AreEquivalent(EnemyRoster.Specialists, group);
            }
        }

        [Test]
        public void TheyArePickedByNobodyElse()
        {
            string[] known = EnemyRoster.Regular.Concat(EnemyRoster.Bosses).Concat(EnemyRoster.Industrial).Concat(EnemyRoster.IndustrialBosses).ToArray();
            Assert.IsFalse(Everybody.Any(known.Contains));
            Assert.AreEqual(6, Everybody.Distinct().Count());
        }

        // ----- medic -----

        [Test]
        public void Medic_TakesTheWorst_InReach_WhoStillLives()
        {
            Assert.AreEqual(2, RaiderMath.PickPatient(new[] { 0.6f, 0.1f, 0.3f, 0f }, new[] { 2f, 30f, 9f, 1f }));
            Assert.AreEqual(-1, RaiderMath.PickPatient(new[] { 0.8f, 1f }, new[] { 2f, 2f }), "scratches");
            Assert.AreEqual(-1, RaiderMath.PickPatient(new float[0], new float[0]));
        }

        // ----- grenadier -----

        [Test]
        public void Shells_WalkOverThePlayer_AndLeaveTheSideFree()
        {
            var player = new Vector3(3f, 0f, 9f);
            Vector3 way = new Vector3(1f, 0f, 1f).normalized;
            Vector3[] spots = Enumerable.Range(0, RaiderMath.Shells).Select(i => RaiderMath.ShellSpot(player, way, i)).ToArray();
            Assert.AreEqual(0f, Vector3.Distance(spots[1], player), 1e-4f);
            Assert.Less(Vector3.Dot(spots[0] - player, way), 0f, "the first one falls short");
            Vector3 side = Vector3.Cross(Vector3.up, way);
            // a player at 5 m/s has more than a second and a half
            foreach (Vector3 spot in spots)
                Assert.Greater(Vector3.Distance(spot, player + side * 2.5f), RaiderMath.ShellRadius + 0.4f);
        }

        // ----- horn and alarm -----

        [Test]
        public void Calls_ReachTheNearestFreeSquads_AndNotMoreThanAllowed()
        {
            var squads = new List<RaiderMath.Hearer>
            {
                new RaiderMath.Hearer(new Vector3(30f, 0f, 0f), true), new RaiderMath.Hearer(new Vector3(10f, 0f, 0f), false),
                new RaiderMath.Hearer(new Vector3(0f, 0f, 20f), true), new RaiderMath.Hearer(new Vector3(0f, 0f, 70f), true)
            };
            CollectionAssert.AreEqual(new[] { 2, 0 }, RaiderMath.WhoComes(squads, Vector3.zero, 45f, 5));
            CollectionAssert.AreEqual(new[] { 2 }, RaiderMath.WhoComes(squads, Vector3.zero, 45f, 1));
            CollectionAssert.IsEmpty(RaiderMath.WhoComes(squads, Vector3.zero, 45f, 0));
        }

        // ----- machine gunner -----

        [Test]
        public void MachineGunner_WarnsFiresAndIsOpen()
        {
            var sweep = new SweepState(1f, 3f, 2.5f);
            Assert.AreEqual(SweepStep.Ready, sweep.Step);
            Assert.IsTrue(sweep.Begin());
            Assert.IsFalse(sweep.Begin(), "not twice");
            sweep.Tick(0.5f);
            Assert.AreEqual(0.5f, sweep.Progress, 1e-4f);
            sweep.Tick(0.6f);
            Assert.AreEqual(SweepStep.Fire, sweep.Step);
            sweep.Stop();
            Assert.AreEqual(SweepStep.Hot, sweep.Step, "out of sight does not cool a barrel");
            sweep.Tick(1f);
            sweep.Stop();
            sweep.Tick(1.6f);
            Assert.AreEqual(SweepStep.Ready, sweep.Step, "being stopped again does not make it longer");
            sweep.Begin();
            sweep.Stop();
            Assert.AreEqual(SweepStep.Ready, sweep.Step, "nothing was fired");
        }

        [Test]
        public void MachineGunner_CannotFollowSomebodyWhoWalksAcross()
        {
            // at ten metres, 5 m/s
            float needed = Mathf.Atan2(5f, 10f) * Mathf.Rad2Deg;
            Assert.Less(RaiderMath.SweepDegreesPerSecond, needed);
        }

        // ----- content (after Dustline > Build Raider Specialists) -----

        [Test]
        public void Content_EverySpecialistIsReady()
        {
            GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab");
            if (Prefab(EnemyRoster.CampChief) == null)
                Assert.Ignore("Run Dustline > Build Raider Specialists first.");
            var content = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            var names = new HashSet<string>();
            foreach (string name in Everybody)
            {
                GameObject prefab = Prefab(name);
                Assert.IsNotNull(prefab, name);
                Assert.IsNotNull(content.Prefab(name), name + " is not in EnemyContent");
                EnemyDefinition d = prefab.GetComponent<RangedEnemy>().Definition;
                Assert.AreEqual(EnemyRank.Raider, d.Rank, name);
                Assert.IsNotNull(d.Corpse, name);
                Assert.IsTrue(names.Add(d.DisplayName), d.DisplayName);
                Assert.AreEqual(1, prefab.GetComponents<IEnemyAbility>().Length, name);
                Assert.IsNotNull(prefab.GetComponent<IndustrialGear>(), name + " looks like everybody");
                if (d.Weapon != null)
                    Assert.GreaterOrEqual(d.WindupSeconds + d.PreferredMinDistance / d.Weapon.ProjectileSpeed, 0.3f, name + ": time to step aside");
                else
                    Assert.AreEqual(EnemyRoster.MachineGunner, name, "only his ability is his gun");
            }
        }
    }
}
