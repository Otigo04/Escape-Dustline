using Dustline.Combat;
using Dustline.Enemies;
using NUnit.Framework;
using UnityEditor;

namespace Dustline.Tests
{
    // Rough numbers that keep a medium map fair on a phone: every shot assumed to hit, no dodging, no cover.
    public class BalanceTests
    {
        const string EnemyFolder = "Assets/_Project/ScriptableObjects/Enemies";

        // damage per second of one enemy firing without pause: a burst after the windup, then the fire interval
        static float DamagePerSecond(EnemyDefinition enemy)
        {
            WeaponDefinition gun = enemy.Weapon;
            float cycle = gun.FireInterval + enemy.WindupSeconds + gun.BurstCount * gun.BurstInterval;
            return gun.Damage * gun.BurstCount / cycle;
        }

        [Test]
        public void ThreeRaiders_NeedAtLeastFiveSeconds_ForAStandingPlayer()
        {
            var raider = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/Enemy_Raider.asset");
            float seconds = 100f / (3f * DamagePerSecond(raider));
            Assert.GreaterOrEqual(seconds, 5f, $"{seconds:F1} s");
        }

        [Test]
        public void TheCaptainAndHisGuards_NeedAtLeastThreeSeconds()
        {
            var raider = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/Enemy_Raider.asset");
            var captain = AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"{EnemyFolder}/Enemy_Captain.asset");
            float seconds = 100f / (2f * DamagePerSecond(raider) + DamagePerSecond(captain));
            Assert.GreaterOrEqual(seconds, 3f, $"{seconds:F1} s");
        }
    }
}
