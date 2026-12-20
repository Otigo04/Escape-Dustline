using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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
            // the bomber has no gun: its blast is a one-off (CombatBalanceTests)
            if (gun == null)
                return 0f;
            float cycle = gun.FireInterval + enemy.WindupSeconds + gun.BurstCount * gun.BurstInterval;
            return gun.Damage * gun.Pellets * gun.BurstCount / cycle;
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

        // every suburbs squad: at least 5 s for a standing player with 100 health, the boss squad at least 3 s
        [Test]
        public void EverySuburbsSquad_LeavesTimeToReact()
        {
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
            {
                float dps = 0f;
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{member.Prefab}.prefab");
                    dps += member.Count * DamagePerSecond(prefab.GetComponent<RangedEnemy>().Definition);
                }

                float seconds = 100f / dps;
                Assert.GreaterOrEqual(seconds, squad.Boss ? 3f : 5f, $"{squad.Id}: {seconds:F1} s");
            }
        }
    }
}
