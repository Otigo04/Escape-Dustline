using System;
using System.Linq;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // The enemies and bosses of the Industrial Zone (docs/superpowers/plans/2026-12-21-industrial-map.md, section 6): the
    // old maps keep their enemies, the shield, the phases, the leash, the fuse boxes and the charge.
    public class IndustrialEnemyTests
    {
        // EnemyRoster.Pick(seed % 11 / 10, new Random(seed)) for seeds 0 to 199, written down before the Industrial Zone
        // came: 'A' + index in Regular * 3 + tier.
        const string OldPicks =
            "GAJDSESGWHVEJDAHAJENDPAGAQDSFTGVKJDBGAJBMDQEGBJDSESGUHVDJDAHAJCNDPAGAQDSDTGVLJDSGAJBMDREGAJDPESDSHVDJDAIAJAN" +
            "EPAGAPDSDTHVLJDSHAJBKDPEDAKDPFTDSHWDKDAGBJANEPBGAPEPDUHSGJDSHAJAKAMEDAKDPDTDSIWDJDVGBJAOEPAG";

        static char Code((string prefab, EnemyTier tier) pick) => (char)('A' + Array.IndexOf(EnemyRoster.Regular, pick.prefab) * 3 + (int)pick.tier);

        // The bot at the Foreman hit the Loader with 70 of 306 rounds: he stood behind the casting line and shot over it.
        [Test]
        public void ABigEnemy_ShootsOnlyOverWhatThePlayerCanShootOver()
        {
            const float castingLine = 1.1f, player = 1.08f;
            foreach (string name in new[] { EnemyRoster.Loader, EnemyRoster.Tank })
            {
                float scale = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab").transform.localScale.y;
                Vector3 middle = Vector3.up * (player * scale);
                Assert.Greater(middle.y, castingLine, name + " looks over it");
                Assert.Less(EnemyAim.ShotFrom(middle, scale).y, castingLine, name);
                Assert.Greater(EnemyAim.ShotFrom(middle, scale).y, 0.9f, name + ": low things stay no obstacle");
            }
            Assert.AreEqual(Vector3.up * player, EnemyAim.ShotFrom(Vector3.up * player, 1f), "the ordinary ones as before");
        }

        [Test]
        public void OldMaps_KeepTheirEnemies()
        {
            Assert.AreEqual(200, OldPicks.Length);
            for (int seed = 0; seed < OldPicks.Length; seed++)
            {
                float difficulty = seed % 11 / 10f;
                Assert.AreEqual(OldPicks[seed], Code(EnemyRoster.Pick(difficulty, new System.Random(seed))), $"seed {seed}");
                Assert.AreEqual(OldPicks[seed], Code(EnemyRoster.Pick("valeria", difficulty, new System.Random(seed))), $"valeria, seed {seed}");
                Assert.AreEqual(OldPicks[seed], Code(EnemyRoster.Pick("suburbs", difficulty, new System.Random(seed))), $"suburbs, seed {seed}");
            }
        }

        [Test]
        public void IndustrialZone_BringsItsOwnTypes_NeverABoss()
        {
            var random = new System.Random(5);
            var easy = Enumerable.Range(0, 1000).Select(_ => EnemyRoster.Pick(EnemyRoster.IndustrialMap, 0.25f, random).prefab).ToList();
            var hard = Enumerable.Range(0, 2000).Select(_ => EnemyRoster.Pick(EnemyRoster.IndustrialMap, 0.9f, random).prefab).ToList();
            Assert.IsTrue(easy.Contains(EnemyRoster.Riveter));
            foreach (string late in new[] { EnemyRoster.Welder, EnemyRoster.Loader, EnemyRoster.Overseer, EnemyRoster.Engineer })
                Assert.IsFalse(easy.Contains(late), late + " at the gate");
            foreach (string type in EnemyRoster.Industrial)
                Assert.IsTrue(hard.Contains(type), type);
            Assert.IsFalse(hard.Any(p => EnemyRoster.IndustrialBosses.Contains(p) || EnemyRoster.Bosses.Contains(p)));
            Assert.IsFalse(hard.Contains(EnemyRoster.Scavenger), "has no look of its own");
        }

        [Test]
        public void Reinforcements_UseTheMixOfTheMap()
        {
            var random = new System.Random(3);
            var old = Enumerable.Range(0, 500).Select(_ => RaidEscalation.PickReinforcement(0.8f, random).prefab);
            Assert.IsFalse(old.Any(p => EnemyRoster.Industrial.Contains(p)));
            var here = Enumerable.Range(0, 500).Select(_ => RaidEscalation.PickReinforcement(EnemyRoster.IndustrialMap, 0.8f, random).prefab);
            Assert.IsTrue(here.Any(p => EnemyRoster.Industrial.Contains(p)));
        }

        // ----- shield -----

        static Vector3 At(float degrees) => new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad)) * 5f;

        [Test]
        public void Shield_HoldsInFront_AndOpensAtTheSide()
        {
            Vector3 forward = Vector3.forward;
            Assert.AreEqual(0.5f, ShieldPlate.FactorFor(forward, At(0f), DamageFlags.None));
            foreach (float side in new[] { 1f, -1f })
            {
                Assert.AreEqual(0.5f, ShieldPlate.FactorFor(forward, At(54f * side), DamageFlags.None));
                Assert.AreEqual(1f, ShieldPlate.FactorFor(forward, At(56f * side), DamageFlags.None));
            }
            Assert.AreEqual(1.3f, ShieldPlate.FactorFor(forward, At(180f), DamageFlags.None));
            Assert.AreEqual(1f, ShieldPlate.FactorFor(forward, At(0f), DamageFlags.Explosive), "a grenade gets past it");
            Assert.AreEqual(1f, ShieldPlate.FactorFor(forward, At(0f), DamageFlags.Piercing));
        }

        // ----- bosses -----

        [Test]
        public void Phases_StartOnceEach_AlsoAfterABigHitOrHealing()
        {
            float[] at = { 0.6f, 0.3f };
            var gate = new PhaseGate();
            Assert.IsFalse(gate.Advance(1f, at));
            Assert.IsFalse(gate.Advance(0.61f, at));
            Assert.IsTrue(gate.Advance(0.6f, at));
            Assert.AreEqual(1, gate.Phase);
            Assert.IsFalse(gate.Advance(0.5f, at), "only once");
            Assert.IsFalse(gate.Advance(1f, at), "healed: no way back");
            Assert.IsFalse(gate.Advance(0.55f, at), "and not a second time");
            Assert.AreEqual(1, gate.Phase);

            var hit = new PhaseGate();
            Assert.IsTrue(hit.Advance(0.1f, at));
            Assert.IsTrue(hit.Advance(0.1f, at));
            Assert.IsFalse(hit.Advance(0.1f, at));
            Assert.AreEqual(2, hit.Phase);
        }

        [Test]
        public void Dynamo_TakesLittle_WhileABoxLives()
        {
            Assert.AreEqual(0.5f, BossMath.ShieldedBy(3));
            Assert.AreEqual(0.5f, BossMath.ShieldedBy(1));
            Assert.AreEqual(1f, BossMath.ShieldedBy(0));
        }

        [Test]
        public void Dynamo_FanHasGapsToStandIn()
        {
            // five bullets over 40 degrees: 10 degrees apart, at 7 m more than the body and the bullet are wide
            Vector3 a = BossMath.Fan(Vector3.forward, 1, 5, 40f), b = BossMath.Fan(Vector3.forward, 2, 5, 40f);
            Assert.AreEqual(1f, a.magnitude, 1e-4f);
            Assert.Greater(Vector3.Distance(a, b) * 7f, 1.2f);
            Assert.AreEqual(0f, Vector3.Distance(b, Vector3.forward), 1e-4f, "the middle one is straight");
            Assert.Greater(BossMath.Fan(Vector3.forward, 4, 5, 40f).x, 0f);
        }

        [Test]
        public void Leash_LetsGoOutside_AndDoesNotDither()
        {
            Vector3 home = new Vector3(10f, 4f, 10f);
            Assert.IsFalse(BossMath.OutOfLeash(home, home + Vector3.right * 35f, 36f, false));
            Assert.IsTrue(BossMath.OutOfLeash(home, home + Vector3.right * 37f, 36f, false));
            Assert.IsTrue(BossMath.OutOfLeash(home, home + Vector3.right * 35f, 36f, true), "a step back in is not enough");
            Assert.IsFalse(BossMath.OutOfLeash(home, home + Vector3.right * 31f, 36f, true));
            Assert.AreEqual(40f, BossMath.Healing(1000f, 1f), 1e-3f, "4 % per second");
        }

        static void Run(ChargeState charge, float seconds, bool wall = false)
        {
            for (float t = 0f; t < seconds - 0.001f; t += 0.02f)
                charge.Tick(0.02f, wall);
        }

        [Test]
        public void Charge_IntoAWall_StunsForTwoAndAHalfSeconds()
        {
            var charge = new ChargeState(0.9f, 9f, BossMath.StunSeconds);
            charge.Begin(14f);
            Run(charge, 0.8f, wall: true);
            Assert.AreEqual(ChargeStep.Warn, charge.Step, "a wall next to him does not count before he runs");
            Run(charge, 0.2f);
            Assert.AreEqual(ChargeStep.Run, charge.Step);
            Assert.AreEqual(9f, charge.Tick(0.02f, false));
            Assert.AreEqual(0f, charge.Tick(0.02f, true));
            Assert.AreEqual(ChargeStep.Stunned, charge.Step);
            Run(charge, 2.4f);
            Assert.AreEqual(ChargeStep.Stunned, charge.Step);
            Run(charge, 0.2f);
            Assert.AreEqual(ChargeStep.Idle, charge.Step);
        }

        [Test]
        public void Charge_WithoutAWall_RunsItsLengthAndEnds()
        {
            var charge = new ChargeState(0.9f, 9f, BossMath.StunSeconds);
            charge.Begin(14f);
            float way = 0f;
            for (int i = 0; i < 500 && charge.Step != ChargeStep.Idle; i++)
                way += charge.Tick(0.02f, false) * 0.02f;
            Assert.AreEqual(14f, way, 0.3f);
        }

        [Test]
        public void Lane_And_Cone()
        {
            Assert.IsTrue(BossMath.InLane(Vector3.zero, Vector3.forward, new Vector3(0.7f, 1f, 3f), 4f, 0.8f));
            Assert.IsFalse(BossMath.InLane(Vector3.zero, Vector3.forward, new Vector3(1f, 0f, 3f), 4f, 0.8f), "one step aside is enough");
            Assert.IsFalse(BossMath.InLane(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f), 4f, 0.8f));
            Assert.IsTrue(BossMath.InSector(Vector3.zero, Vector3.forward, At(16f), 5.1f, 35f));
            Assert.IsFalse(BossMath.InSector(Vector3.zero, Vector3.forward, At(19f), 5.1f, 35f));
            Assert.IsFalse(BossMath.InSector(Vector3.zero, Vector3.forward, At(0f), 4.9f, 35f));
        }

        // ----- content (after Dustline > Build Industrial Enemies) -----

        static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab");

        [Test]
        public void Content_EveryTypeIsReady()
        {
            if (Prefab(EnemyRoster.Compactor) == null)
                Assert.Ignore("Run Dustline > Build Industrial Enemies first.");
            var content = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            foreach (string name in EnemyRoster.Industrial.Concat(EnemyRoster.IndustrialBosses))
            {
                GameObject prefab = Prefab(name);
                Assert.IsNotNull(prefab, name);
                Assert.IsNotNull(content.Prefab(name), name + " is not in EnemyContent");
                EnemyDefinition d = prefab.GetComponent<RangedEnemy>().Definition;
                Assert.IsNotNull(d, name);
                Assert.IsTrue(d.Weapon != null || prefab.GetComponent<IEnemyAbility>() != null, name + " can do nothing");
                Assert.LessOrEqual(prefab.GetComponents<IEnemyAbility>().Length, 1, name);
                Assert.AreEqual(EnemyRoster.IndustrialBosses.Contains(name), d.Rank == EnemyRank.Boss, name);
                if (d.Weapon != null)
                    Assert.GreaterOrEqual(d.WindupSeconds + d.PreferredMinDistance / d.Weapon.ProjectileSpeed, 0.3f, name + ": time to step aside");
            }
            Assert.AreEqual("The Foreman", Prefab(EnemyRoster.Foreman).GetComponent<RangedEnemy>().Definition.DisplayName, "the quests find the boss by name");
            Assert.IsNull(Prefab(EnemyRoster.Drone).GetComponent<Dustline.Characters.EnemyAvatar>());
        }
    }
}
