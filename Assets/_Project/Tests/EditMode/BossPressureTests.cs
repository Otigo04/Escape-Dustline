using Dustline.Enemies;
using Dustline.Fx;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Feedback 0.6.1: "you can simply keep shooting at the bosses and they cannot move from the spot". Fire must not nail
    // anybody down, a blast must not break off what a boss does, and shooting from outside his arena is no safe place.
    public class BossPressureTests
    {
        static float Drift(EnemyRank rank, EnemyRole role, EnemyTier tier, float damage, float interval) =>
            HitWeight.Drift(FxHost.HitShove(damage) * HitWeight.For(rank, role, tier).Bullet, interval, KnockbackReceiver.Damping);

        // assault rifle, SMG, battle rifle, scrap pistol
        [TestCase(15f, 0.14f), TestCase(7f, 0.11f), TestCase(25f, 0.25f), TestCase(10f, 0.45f)]
        public void NobodyIsNailedToTheSpot_ByOneGun(float damage, float interval)
        {
            Assert.Less(Drift(EnemyRank.Boss, EnemyRole.Gunner, EnemyTier.Standard, damage, interval), 0.2f, "a boss walks on");
            Assert.Less(Drift(EnemyRank.Raider, EnemyRole.Tank, EnemyTier.Standard, damage, interval), 0.6f, "a tank gives way a little");
            Assert.Less(Drift(EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Veteran, damage, interval), 0.8f);
            Assert.Less(Drift(EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Standard, damage, interval), 1.2f, "a raider walks 3.3");
        }

        [Test]
        public void ABlastThrowsRaiders_ButNoBoss()
        {
            Assert.AreEqual(0f, HitWeight.For(EnemyRank.Boss, EnemyRole.Gunner, EnemyTier.Champion).Blast);
            Assert.AreEqual(1f, HitWeight.For(EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Standard).Blast);
            Assert.AreEqual(1f, HitWeight.Of(null).Bullet, "the player and everything else: as before");
        }

        [Test]
        public void ShootingFromOutsideTheArena_BringsHim_AndHealsNothing()
        {
            Vector3 home = Vector3.zero, outside = Vector3.right * 40f;
            Assert.IsTrue(BossMath.OutOfLeash(home, outside, BossMath.Leash(30f, false), false));
            Assert.IsFalse(BossMath.OutOfLeash(home, outside, BossMath.Leash(30f, true), false));
            Assert.IsTrue(BossMath.Heals(true, false));
            Assert.IsFalse(BossMath.Heals(true, true));
            Assert.IsFalse(BossMath.Heals(false, false));
        }

        [Test]
        public void TheBossesOfTheIndustrialZone_JumpToo()
        {
            foreach (BossKind kind in new[] { BossKind.Foreman, BossKind.Dynamo, BossKind.Compactor })
                Assert.IsFalse(BossMoves.TryGet(kind, BossMove.Leap, out _), kind + " has his own leap now: VaultMove is not needed any more");
            // the clips they borrow
            Assert.IsTrue(BossMoves.TryGet(BossKind.Foreman, BossMove.Slam, out _));
            Assert.IsTrue(BossMoves.TryGet(BossKind.Dynamo, BossMove.Burst, out _));
            Assert.IsTrue(BossMoves.TryGet(BossKind.Compactor, BossMove.Warn, out _));
        }
    }
}
