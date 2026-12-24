using System.Linq;
using System.Reflection;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Profile;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Combat pressure (docs/next-session.md): enemies lead a moving player, armor is capped at 60 %, the tank's plate, the
    // bomber's chain, the new types and tiers, and the balance bounds behind them.
    public class CombatPressureTests
    {
        const string EnemyFolder = "Assets/_Project/ScriptableObjects/Enemies";
        const string WeaponFolder = "Assets/_Project/ScriptableObjects/Weapons";
        const float PlayerSpeed = 4f * Dustline.World.Pace.Walk;
        const float HitRadius = 0.55f;   // bullet radius 0.15 + player body

        static EnemyDefinition Def(string name) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/{name}.asset");
        static WeaponDefinition Gun(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"{WeaponFolder}/{name}.asset");
        static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab");

        // ----- aim -----

        [Test]
        public void Lead_StandingOrNoLead_AimsAtThePlayer()
        {
            var target = new Vector3(5f, 0f, 3f);
            Assert.AreEqual(target, EnemyAim.LeadPoint(Vector3.zero, target, Vector3.zero, 18f, 1f));
            Assert.AreEqual(target, EnemyAim.LeadPoint(Vector3.zero, target, new Vector3(4f, 0f, 0f), 18f, 0f));
        }

        [Test]
        public void FullLead_HitsAPlayerRunningStraight()
        {
            Vector3 origin = Vector3.zero, target = new Vector3(0f, 0f, 8f), velocity = new Vector3(PlayerSpeed, 0f, 0f);
            const float speed = 18f;
            Vector3 aim = EnemyAim.LeadPoint(origin, target, velocity, speed, 1f);
            float flight = (aim - origin).magnitude / speed;
            Vector3 player = target + velocity * flight;
            Assert.Less(Vector3.Distance(aim, player), 0.05f);

            // with a lock 0.25 s before the shot the lead covers that time too
            Vector3 locked = EnemyAim.LeadPoint(origin, target, velocity, speed, 1f, 0.25f);
            float lockedFlight = (locked - origin).magnitude / speed + 0.25f;
            Assert.Less(Vector3.Distance(locked, target + velocity * lockedFlight), 0.05f);
        }

        [Test]
        public void ASideStepAfterTheShot_StillBeatsTheLead()
        {
            // rifleman: 12 m, 24 m/s, the player turns round the moment the bullet leaves
            Vector3 origin = Vector3.zero, target = new Vector3(0f, 0f, 12f), velocity = new Vector3(PlayerSpeed, 0f, 0f);
            float speed = Gun("Weapon_RiflemanRifle").ProjectileSpeed;
            Vector3 aim = EnemyAim.LeadPoint(origin, target, velocity, speed, Def("Enemy_Rifleman").AimLead);
            float flight = (aim - origin).magnitude / speed;
            Vector3 player = target - velocity * flight;
            Assert.Greater(Vector3.Distance(aim, player), HitRadius * 3f);
        }

        [Test]
        public void RollLead_UsesTheNoise_AndNeverGoesNegative()
        {
            Assert.AreEqual(0.6f, EnemyAim.RollLead(0.6f, 0.3f, () => 0f), 1e-5f);
            Assert.AreEqual(0.78f, EnemyAim.RollLead(0.6f, 0.3f, () => 1f), 1e-5f);
            Assert.AreEqual(0f, EnemyAim.RollLead(0.6f, 0.3f, () => -10f));
            Assert.AreEqual(0f, EnemyAim.RollLead(0f, 0.3f, () => 1f));
        }

        // ----- armor -----

        [Test]
        public void Armor_StacksMultiplicatively_AndIsCappedAtSixtyPercent()
        {
            Assert.AreEqual(0.6f, Equipment.ArmorCap, 1e-5f);
            // Warlord Plate + Riot Helmet + Heavy Boots: 62 % -> 60 %
            Assert.AreEqual(0.6f, Equipment.Stack(0.42f, 0.22f, 0.16f), 1e-4f);
            Assert.AreEqual(1f - 0.75f * 0.88f, Equipment.Stack(0.25f, 0.12f), 1e-4f);
            Assert.AreEqual(0f, Equipment.Stack(), 1e-5f);
        }

        // ----- damage: plate, pierce, blast -----

        [Test]
        public void TankPlate_StopsTheFront_ButNotTheBackOrARail()
        {
            Assert.AreEqual(TankPlate.FrontFactor, TankPlate.FactorFor(Vector3.forward, Vector3.forward, DamageFlags.None), 1e-5f);
            Assert.AreEqual(TankPlate.BackFactor, TankPlate.FactorFor(Vector3.forward, Vector3.back, DamageFlags.None), 1e-5f);
            Assert.AreEqual(1f, TankPlate.FactorFor(Vector3.forward, Vector3.right, DamageFlags.None), 1e-5f);
            Assert.AreEqual(1f, TankPlate.FactorFor(Vector3.forward, Vector3.forward, DamageFlags.Piercing), 1e-5f);
            Assert.AreEqual(1f, TankPlate.FactorFor(Vector3.forward, Vector3.forward, DamageFlags.Explosive), 1e-5f);
        }

        [Test]
        public void Health_AppliesThePlate_PerHit()
        {
            var tank = new GameObject("Tank");
            try
            {
                var health = tank.AddComponent<Health>();
                health.Configure(Team.Enemy, 300f);
                tank.AddComponent<TankPlate>();
                var front = new GameObject("Front");
                front.transform.position = new Vector3(0f, 0f, 5f);
                health.TakeDamage(new DamageInfo(100f, Team.Player, Vector3.zero, front));
                Assert.AreEqual(265f, health.Current, 0.01f);
                health.TakeDamage(new DamageInfo(100f, Team.Player, Vector3.zero, front, DamageFlags.Piercing));
                Assert.AreEqual(165f, health.Current, 0.01f);
                Object.DestroyImmediate(front);
            }
            finally
            {
                Object.DestroyImmediate(tank);
            }
        }

        static ExplosiveVest Bomber(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            go.AddComponent<Health>().Configure(Team.Enemy, 45f);
            var vest = go.AddComponent<ExplosiveVest>();
            // EditMode calls no Awake / OnEnable
            typeof(ExplosiveVest).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(vest, null);
            typeof(ExplosiveVest).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(vest, null);
            return vest;
        }

        [Test]
        public void Bombers_GoOffInAChain_AndHurtThePlayer()
        {
            ExplosiveVest a = Bomber("A", Vector3.zero), b = Bomber("B", new Vector3(2.5f, 0f, 0f)), c = Bomber("C", new Vector3(5f, 0f, 0f));
            var player = new GameObject("Player");
            player.transform.position = new Vector3(1f, 0f, 1f);
            var body = player.AddComponent<Health>();
            body.Configure(Team.Player, 100f);
            var all = new[] { a.GetComponent<Health>(), b.GetComponent<Health>(), c.GetComponent<Health>(), body };
            try
            {
                a.Detonate(all);
                Assert.IsTrue(a.Detonated);
                Assert.IsTrue(a.GetComponent<Health>().IsDead, "the bomber dies in its own blast");
                Assert.IsTrue(b.GetComponent<Health>().IsDead, "2.5 m away: the blast hits the vest three times as hard");
                Assert.IsTrue(b.IsLit && !b.Detonated, "the shot vest goes off a moment later");
                Assert.IsFalse(c.GetComponent<Health>().IsDead, "5 m: outside the first blast");
                float hurt = 100f - body.Current;
                Assert.AreEqual(ExplosiveVest.DamageAt(Mathf.Sqrt(2f), a.Damage, a.Radius), hurt, 0.01f);

                b.Detonate(all);
                Assert.IsTrue(c.GetComponent<Health>().IsDead, "the chain goes on");
            }
            finally
            {
                foreach (Health h in all)
                    Object.DestroyImmediate(h.gameObject);
            }
        }

        // ----- types and tiers -----

        [Test]
        public void NewTypes_HaveTheirOwnBehaviourAndParts()
        {
            EnemyDefinition tank = Def("Enemy_Tank"), bomber = Def("Enemy_Bomber"), stormer = Def("Enemy_Stormer"), marksman = Def("Enemy_Marksman");
            Assert.AreEqual(EnemyRole.Tank, tank.Role);
            Assert.GreaterOrEqual(tank.MaxHealth, 300f);
            Assert.Less(tank.MoveSpeed, PlayerSpeed);
            Assert.LessOrEqual(tank.TurnSpeed, 90f, "slow to turn: walk round it");
            Assert.IsNotNull(Prefab(EnemyRoster.Tank).GetComponent<TankPlate>());

            Assert.AreEqual(EnemyRole.Bomber, bomber.Role);
            Assert.IsNull(bomber.Weapon);
            Assert.Greater(bomber.MoveSpeed, PlayerSpeed, "runs the player down: shoot it or dodge");
            Assert.IsNotNull(Prefab(EnemyRoster.Bomber).GetComponent<ExplosiveVest>());

            Assert.AreEqual(EnemyRole.Stormer, stormer.Role);
            Assert.Greater(stormer.MoveSpeed, PlayerSpeed);
            Assert.LessOrEqual(stormer.PreferredMaxDistance, 4f);
            Assert.Greater(stormer.Weapon.Pellets, 1);

            Assert.AreEqual(EnemyRole.Marksman, marksman.Role);
            Assert.IsTrue(marksman.AimLine);
            Assert.Greater(marksman.AimLockSeconds, 0f);
            Assert.GreaterOrEqual(marksman.WindupSeconds, 1f, "a long, readable telegraph");
            Assert.GreaterOrEqual(marksman.Weapon.Range, Def("Enemy_Rifleman").Weapon.Range);

            foreach (string prefab in EnemyRoster.Regular.Concat(EnemyRoster.Bosses))
                Assert.IsNotNull(Prefab(prefab), prefab);
            var content = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            Assert.IsNotNull(content);
            Assert.IsNotNull(content.Prefab(EnemyRoster.Tank));
            Assert.IsNotNull(content.LootFor(EnemyTier.Veteran));
            Assert.IsNotNull(content.LootFor(EnemyTier.Champion));
        }

        [Test]
        public void Tiers_GetStrongerAndBigger_ButStayReadable()
        {
            EnemyTiers.Stats s = EnemyTiers.For(EnemyTier.Standard), v = EnemyTiers.For(EnemyTier.Veteran), c = EnemyTiers.For(EnemyTier.Champion);
            Assert.AreEqual(1f, s.Health);
            Assert.Less(s.Health, v.Health);
            Assert.Less(v.Health, c.Health);
            Assert.Less(c.DamageTaken, v.DamageTaken);
            Assert.LessOrEqual(c.Scale, 1.25f);
            Assert.Greater(c.BonusMax, 0);
            Assert.AreEqual(0f, EnemyTiers.ChampionChance(0f));
            Assert.Greater(EnemyTiers.VeteranChance(1f), EnemyTiers.VeteranChance(0f));
            Assert.AreEqual(0f, EnemyTiers.Escalation(3f));
            Assert.AreEqual(0.5f, EnemyTiers.Escalation(60f), 1e-5f);
        }

        [Test]
        public void Roster_NoTanksAtTheEntrance_SomeInTheBossQuarter()
        {
            var random = new System.Random(7);
            var easy = Enumerable.Range(0, 500).Select(_ => EnemyRoster.Pick(0f, random)).ToList();
            Assert.IsFalse(easy.Any(p => p.prefab == EnemyRoster.Tank || p.prefab == EnemyRoster.Marksman));
            Assert.IsFalse(easy.Any(p => p.tier == EnemyTier.Champion));
            var hard = Enumerable.Range(0, 500).Select(_ => EnemyRoster.Pick(1f, random)).ToList();
            Assert.IsTrue(hard.Any(p => p.prefab == EnemyRoster.Tank));
            Assert.IsTrue(hard.Any(p => p.tier == EnemyTier.Champion));
            Assert.IsFalse(hard.Any(p => EnemyRoster.Bosses.Contains(p.prefab)));
        }

        // ----- balance bounds (numbers in docs/next-session.md) -----

        // one enemy firing without pause, every bullet hitting (as BalanceTests)
        static float EnemyDps(EnemyDefinition enemy)
        {
            WeaponDefinition gun = enemy.Weapon;
            if (gun == null)
                return 0f;
            float cycle = gun.FireInterval + enemy.WindupSeconds + gun.BurstCount * gun.BurstInterval;
            return gun.Damage * gun.Pellets * gun.BurstCount / cycle;
        }

        [Test]
        public void TheRailGun_NoLongerOneShotsRaiders_ButStaysPremium()
        {
            WeaponDefinition rail = Gun("Weapon_RailGun"), ar = Gun("Weapon_AssaultRifle");
            foreach (string type in new[] { "Enemy_Raider", "Enemy_Rifleman", "Enemy_Shotgunner", "Enemy_Tank", "Enemy_Stormer", "Enemy_Marksman" })
                Assert.Less(rail.Damage, Def(type).MaxHealth, type + " must take two rail shots with standard cells");

            Assert.GreaterOrEqual(rail.Pierce, 2, "goes through bodies and the tank's plate");
            float railDps = rail.Damage / rail.FireInterval, arDps = ar.Damage / ar.FireInterval;
            Assert.GreaterOrEqual(railDps, 0.75f * arDps, $"rail {railDps:F0} vs AR {arDps:F0} DPS on one target");
            Assert.Greater(railDps * (1 + rail.Pierce), arDps * 2f, "against a line of enemies it is the best gun");
        }

        [Test]
        public void StandingStill_IsPunished_ButArmorStillBuysTime()
        {
            // a raider against a standing player: every shot hits now and before; 10..25 s without armor
            float raider = 100f / EnemyDps(Def("Enemy_Raider"));
            Assert.That(raider, Is.InRange(10f, 25f), $"{raider:F1} s");

            // the capped late armor gives x2.5 at most (was x5 at 80 %)
            float capped = raider / (1f - Equipment.Stack(0.42f, 0.22f, 0.16f));
            Assert.LessOrEqual(capped, raider * 2.5f + 0.01f);
            Assert.Less(capped, 45f, $"{capped:F1} s at 60 %");
        }

        [Test]
        public void EnemyBullets_AreFastEnoughToLead_ButStayDodgeable()
        {
            Assert.Less(Def("Enemy_Ranged").Weapon.ProjectileSpeed, 16f, "scavengers stay slow (learning curve)");
            Assert.AreEqual(0f, Def("Enemy_Ranged").AimLead, "and do not lead");
            foreach (string type in new[] { "Enemy_Raider", "Enemy_Rifleman", "Enemy_Shotgunner", "Enemy_Captain", "Enemy_Tank", "Enemy_Stormer", "Enemy_Marksman" })
            {
                EnemyDefinition enemy = Def(type);
                Assert.Greater(enemy.AimLead, 0f, type);
                Assert.That(enemy.Weapon.ProjectileSpeed, Is.InRange(15f, 34f), type);
                // the telegraph (windup) plus the flight over the preferred distance leaves time to step aside
                float warning = enemy.WindupSeconds + enemy.PreferredMinDistance / enemy.Weapon.ProjectileSpeed;
                Assert.GreaterOrEqual(warning, 0.3f, type);
            }
        }

        [Test]
        public void NewTypes_KillAStandingPlayer_InFairTime()
        {
            foreach (string type in new[] { "Enemy_Tank", "Enemy_Stormer", "Enemy_Marksman" })
            {
                float seconds = 100f / EnemyDps(Def(type));
                Assert.That(seconds, Is.InRange(7f, 30f), $"{type}: {seconds:F1} s");
            }

            // a bomber at the player's feet takes less than half the health
            var vest = Prefab(EnemyRoster.Bomber).GetComponent<ExplosiveVest>();
            Assert.Less(vest.Damage, 50f);
            Assert.GreaterOrEqual(vest.FuseSeconds, 0.8f, "time to dodge out of the ring");
        }
    }
}
