using Dustline.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class HealthTests
    {
        GameObject go;
        Health health;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Health Test");
            health = go.AddComponent<Health>();
            health.Configure(Team.Enemy, 100f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
        }

        static DamageInfo FromPlayer(float amount) => new DamageInfo(amount, Team.Player);

        [Test]
        public void Configure_FillsHealthAndSetsTeam()
        {
            Assert.AreEqual(100f, health.Current);
            Assert.AreEqual(100f, health.Max);
            Assert.AreEqual(Team.Enemy, health.Team);
            Assert.IsFalse(health.IsDead);
        }

        [Test]
        public void TakeDamage_ReducesCurrentAndReportsApplied()
        {
            bool applied = health.TakeDamage(FromPlayer(30f));

            Assert.IsTrue(applied);
            Assert.AreEqual(70f, health.Current);
            Assert.AreEqual(0.7f, health.Fraction, 0.0001f);
        }

        [Test]
        public void DamageTakenMultiplier_ScalesDamage_AndIsClamped()
        {
            health.DamageTakenMultiplier = 0.5f;
            health.TakeDamage(FromPlayer(30f));
            Assert.AreEqual(85f, health.Current, 0.0001f);

            health.DamageTakenMultiplier = 5f;
            Assert.AreEqual(1f, health.DamageTakenMultiplier);
            health.DamageTakenMultiplier = -1f;
            Assert.AreEqual(0f, health.DamageTakenMultiplier);
        }

        [Test]
        public void TakeDamage_SameTeam_IsIgnored()
        {
            bool applied = health.TakeDamage(new DamageInfo(30f, Team.Enemy));

            Assert.IsFalse(applied);
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void TakeDamage_ZeroOrNegative_IsIgnored()
        {
            Assert.IsFalse(health.TakeDamage(FromPlayer(0f)));
            Assert.IsFalse(health.TakeDamage(FromPlayer(-5f)));
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void TakeDamage_Lethal_FiresDiedOnceAndClampsAtZero()
        {
            int died = 0;
            health.Died += _ => died++;

            health.TakeDamage(FromPlayer(250f));
            bool secondHit = health.TakeDamage(FromPlayer(10f));

            Assert.IsTrue(health.IsDead);
            Assert.AreEqual(0f, health.Current);
            Assert.AreEqual(1, died);
            Assert.IsFalse(secondHit);
        }

        [Test]
        public void TakeDamage_FiresDamagedAndChanged()
        {
            int damaged = 0;
            int changed = 0;
            float reported = 0f;
            health.Damaged += (_, info) =>
            {
                damaged++;
                reported = info.Amount;
            };
            health.Changed += _ => changed++;

            health.TakeDamage(FromPlayer(12f));

            Assert.AreEqual(1, damaged);
            Assert.AreEqual(1, changed);
            Assert.AreEqual(12f, reported);
        }

        [Test]
        public void TakeDamage_WhileInvulnerable_IsIgnored()
        {
            var flag = go.AddComponent<InvulnerabilityFlag>();
            flag.Locked = true;

            Assert.IsTrue(health.IsInvulnerable);
            Assert.IsFalse(health.TakeDamage(FromPlayer(30f)));
            Assert.AreEqual(100f, health.Current);

            flag.Locked = false;
            Assert.IsFalse(health.IsInvulnerable);
            Assert.IsTrue(health.TakeDamage(FromPlayer(30f)));
            Assert.AreEqual(70f, health.Current);
        }

        [Test]
        public void TakeDamage_DuringTimedGrant_IsIgnored()
        {
            var flag = go.AddComponent<InvulnerabilityFlag>();
            flag.Grant(60f);

            Assert.IsFalse(health.TakeDamage(FromPlayer(30f)));
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void IsInvulnerable_ChecksEverySource_NotOnlyTheFirst()
        {
            var first = go.AddComponent<InvulnerabilityFlag>();
            var second = go.AddComponent<InvulnerabilityFlag>();
            first.Locked = false;
            second.Locked = true;

            Assert.IsTrue(health.IsInvulnerable);
            Assert.IsFalse(health.TakeDamage(FromPlayer(30f)));

            second.Locked = false;
            Assert.IsFalse(health.IsInvulnerable);
        }

        [Test]
        public void Heal_ClampsToMaxAndReturnsHealedAmount()
        {
            health.TakeDamage(FromPlayer(30f));

            float healed = health.Heal(50f);

            Assert.AreEqual(30f, healed);
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void Heal_WhenDead_DoesNothing()
        {
            health.TakeDamage(FromPlayer(500f));

            Assert.AreEqual(0f, health.Heal(50f));
            Assert.AreEqual(0f, health.Current);
        }

        [Test]
        public void Configure_AfterDeath_Revives()
        {
            health.TakeDamage(FromPlayer(500f));

            health.Configure(Team.Enemy, 60f);

            Assert.IsFalse(health.IsDead);
            Assert.AreEqual(60f, health.Current);
        }

        [Test]
        public void DefaultsWithoutConfigure_UseSerializedMax()
        {
            var other = new GameObject("Unconfigured");
            var h = other.AddComponent<Health>();

            Assert.AreEqual(100f, h.Current);

            Object.DestroyImmediate(other);
        }
    }
}
