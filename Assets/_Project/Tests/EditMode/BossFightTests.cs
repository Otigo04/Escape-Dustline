using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Dustline.Tests
{
    // Bosses are a fight (feedback 0.6.1): the Warlord and the Captain have attacks of their own, nobody stands alone, and
    // the enemies of the later maps keep up with the armor of the player.
    public class BossFightTests
    {
        static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab");
        static readonly BossKind[] All = (BossKind[])System.Enum.GetValues(typeof(BossKind));

        // Runs a plan for a while at one distance and counts what it does.
        static Dictionary<WarlordMove, int> Warlord(int phase, float distance, bool clear, float seconds, bool calls = false, bool furious = false)
        {
            var plan = new WarlordPlan { Calls = calls, Furious = furious };
            var count = new Dictionary<WarlordMove, int>();
            for (float now = 100f; now < 100f + seconds; now += 0.5f)
            {
                WarlordMove move = plan.Next(now, phase, distance, clear);
                if (move == WarlordMove.None)
                    continue;
                plan.Done(move, now, phase);
                count[move] = count.TryGetValue(move, out int n) ? n + 1 : 1;
            }
            return count;
        }

        [Test]
        public void Warlord_ChargesAndThrows_FromAfar_AndKicksUpClose()
        {
            Dictionary<WarlordMove, int> far = Warlord(0, 8f, true, 40f);
            Assert.That(far[WarlordMove.Charge], Is.InRange(4, 6));
            Assert.That(far[WarlordMove.Volley], Is.InRange(3, 5));
            Assert.IsFalse(far.ContainsKey(WarlordMove.Kick));
            Assert.IsFalse(far.ContainsKey(WarlordMove.Rally), "nothing of the second phase");
            Dictionary<WarlordMove, int> near = Warlord(0, 2f, true, 40f);
            Assert.Greater(near[WarlordMove.Kick], 8);
            Assert.IsFalse(near.ContainsKey(WarlordMove.Charge), "no charge without a way to step aside");
            Assert.IsEmpty(Warlord(0, 8f, false, 40f), "nothing through a wall");
        }

        [Test]
        public void Warlord_SecondPhase_IsFaster_AndCallsOnceOrGetsFurious()
        {
            Dictionary<WarlordMove, int> calm = Warlord(0, 8f, true, 60f), alone = Warlord(1, 8f, true, 60f), furious = Warlord(1, 8f, true, 60f, furious: true);
            Assert.AreEqual(1, Warlord(1, 8f, true, 60f, calls: true)[WarlordMove.Rally]);
            Assert.IsFalse(alone.ContainsKey(WarlordMove.Rally), "no call where nobody comes");
            Assert.IsFalse(furious.ContainsKey(WarlordMove.Rally));
            Assert.Greater(alone[WarlordMove.Charge], calm[WarlordMove.Charge]);
            Assert.Greater(furious[WarlordMove.Charge], alone[WarlordMove.Charge]);
            Assert.Greater(furious[WarlordMove.Volley], alone[WarlordMove.Volley]);
        }

        [Test]
        public void Warlord_CanBeDodgedByANewcomer()
        {
            // walking at 4 m/s out of the lane, the ring and the middle of the grenades, with half a second to notice
            const float walk = 4f, notice = 0.5f, body = 0.35f;
            Assert.Greater((WarlordPlan.ChargeWarn - notice) * walk, WarlordPlan.ChargeWidth * 0.5f + body);
            // the kick reaches 0.6 m farther than where it starts
            Assert.Greater((WarlordPlan.KickWarn - 0.4f) * walk, WarlordPlan.KickRadius - WarlordPlan.KickReach + body);
            // between two grenades of the volley nobody is hit by both at full strength
            var grenade = Prefab(EnemyRoster.Warlord).GetComponent<RangedEnemy>().Definition.Grenade;
            Assert.Greater(WarlordPlan.VolleyApart, grenade.Radius);
        }

        [Test]
        public void Volley_LandsAlongTheWayOfTheRunner()
        {
            Vector3 player = new Vector3(3f, 0f, 9f), run = new Vector3(4f, 0f, 0f);
            Assert.AreEqual(player, WarlordPlan.Spot(player, run, Vector3.forward, 0));
            Assert.AreEqual(player + Vector3.right * WarlordPlan.VolleyApart, WarlordPlan.Spot(player, run, Vector3.forward, 1));
            Assert.AreEqual(player - Vector3.right * WarlordPlan.VolleyApart, WarlordPlan.Spot(player, run, Vector3.forward, 2));
            // a standing player gets them across the line
            Assert.AreEqual(0f, Vector3.Dot(WarlordPlan.Spot(player, Vector3.zero, Vector3.forward, 1) - player, Vector3.forward), 1e-4f);
        }

        [Test]
        public void Captain_UsesEverything_AndDashesOnlyUnderFire()
        {
            CaptainMove[] Run(int phase, bool clear, bool underFire, bool calls = false, bool furious = false)
            {
                var plan = new CaptainPlan { Calls = calls, Furious = furious };
                var list = new List<CaptainMove>();
                for (float now = 50f; now < 90f; now += 0.5f)
                {
                    CaptainMove move = plan.Next(now, phase, 8f, clear, underFire);
                    if (move == CaptainMove.None)
                        continue;
                    plan.Done(move, now, phase);
                    list.Add(move);
                }
                return list.ToArray();
            }
            CaptainMove[] calm = Run(0, true, false);
            Assert.Greater(calm.Count(m => m == CaptainMove.Fan), 4);
            Assert.Greater(calm.Count(m => m == CaptainMove.Mortar), 2);
            Assert.IsFalse(calm.Contains(CaptainMove.Dash));
            Assert.Greater(Run(0, true, true).Count(m => m == CaptainMove.Dash), 5, "whoever just keeps shooting has to aim again");
            Assert.IsTrue(Run(0, false, false).All(m => m == CaptainMove.Mortar), "behind cover only the mortar reaches");
            Assert.AreEqual(1, Run(1, true, false, calls: true).Count(m => m == CaptainMove.Rally));
            Assert.IsFalse(Run(1, true, false).Contains(CaptainMove.Rally), "no call where nobody comes");
            Assert.Greater(Run(1, true, false, furious: true).Count(m => m == CaptainMove.Mortar), Run(1, true, false).Count(m => m == CaptainMove.Mortar));
            Assert.Greater(Run(2, true, false).Length, calm.Length);
        }

        [Test]
        public void Captain_LeavesGapsAndTime()
        {
            // walking on is enough to leave a shell's ring, and the gaps of the volley fit a body at 8 m
            Assert.Greater((CaptainPlan.ShellWarn - 0.4f) * 4f, CaptainPlan.ShellRadius + 0.35f);
            for (int phase = 0; phase < 3; phase++)
                Assert.Greater(8f * CaptainPlan.HalfGap(CaptainPlan.Bullets(phase)) * 2f * Mathf.Deg2Rad, 0.85f, $"phase {phase}");
        }

        [Test]
        public void WarlordAndCaptain_HaveTheirFight_OnThePrefab()
        {
            Assert.IsNotNull(Prefab(EnemyRoster.Warlord).GetComponent<WarlordBoss>(), "run Dustline > Build Combat Content");
            Assert.IsNotNull(Prefab(EnemyRoster.Captain).GetComponent<CaptainBoss>(), "run Dustline > Build Combat Content");
            foreach (BossKind kind in new[] { BossKind.Warlord, BossKind.Captain })
                for (int i = 0; i < BossMoves.Count; i++)
                    Assert.IsNull(BossMoves.Clip(kind, (BossMove)i), "they have no clips");
        }

        // ----- guards -----

        [Test]
        public void EveryBoss_HasGuards_AndEveryMapRoomForThem()
        {
            var content = Resources.Load<EnemyContent>("Enemies/EnemyContent");
            foreach (BossKind boss in All)
            {
                Assert.That(BossGuards.Of(boss).Length, Is.InRange(2, 3), boss.ToString());
                foreach (string prefab in BossGuards.Of(boss).Concat(BossGuards.Reserve(boss, Rated((RaidDifficulty)3))))
                    Assert.IsNotNull(content.Prefab(prefab), prefab);
                Assert.AreEqual(1, RaidMaps.All.Count(m => BossGuards.On(m.Id).Contains(boss)), boss + " belongs to one map");
            }
            foreach (RaidMap map in RaidMaps.All.Where(m => m.EnemiesMax > 0))
                Assert.LessOrEqual(BossGuards.Extra(map), map.EnemiesMax - map.EnemiesMin, map.Id + ": the raid still reaches its least number");
        }

        // ----- men who come during the fight -----

        static RaidMap Rated(RaidDifficulty difficulty) => new RaidMap { Id = "somewhere", Difficulty = difficulty };

        [Test]
        public void EveryBoss_CallsMen_FromHardOn_AndNobodyBelow()
        {
            // the number behind Hard is the next rating, whatever its name
            RaidDifficulty above = RaidDifficulty.Hard + 1;
            foreach (BossKind boss in All)
            {
                Assert.IsEmpty(BossGuards.Reserve(boss, Rated(RaidDifficulty.Easy)), boss.ToString());
                Assert.IsEmpty(BossGuards.Reserve(boss, Rated(RaidDifficulty.Medium)), boss.ToString());
                Assert.AreEqual(2, BossGuards.Reserve(boss, Rated(RaidDifficulty.Hard)).Length, boss.ToString());
                Assert.AreEqual(3, BossGuards.Reserve(boss, Rated(above)).Length, boss.ToString());
                Assert.IsEmpty(BossGuards.Reserve(boss, null), "a scene that is no map");
                // one more guard from the start where nobody comes later
                Assert.AreEqual(BossGuards.Of(boss).Length + 1, BossGuards.AtStart(boss, Rated(RaidDifficulty.Medium)).Length, boss.ToString());
                Assert.AreEqual(BossGuards.Of(boss).Length, BossGuards.AtStart(boss, Rated(RaidDifficulty.Hard)).Length, boss.ToString());
            }
        }

        [Test]
        public void TheMaps_FollowTheirRating()
        {
            foreach (RaidMap map in RaidMaps.All)
                Assert.AreEqual(map.Difficulty != RaidDifficulty.Easy && map.Difficulty != RaidDifficulty.Medium, BossGuards.CallsHelp(map), map.Id);
            Assert.IsFalse(BossGuards.CallsHelp(RaidMaps.Get("valeria")), "the first boss of the game fights without");
            foreach (string id in new[] { "oldtown", "checkpoint", "harbor" })
                Assert.IsTrue(BossGuards.CallsHelp(RaidMaps.Get(id)), id);
        }

        [Test]
        public void Beginners_MeetTheWarlordAlone_ThenWithOneRaider()
        {
            RaidMap valeria = RaidMaps.Get("valeria");
            Assert.IsEmpty(BossGuards.For(BossKind.Warlord, valeria, 1));
            Assert.IsEmpty(BossGuards.For(BossKind.Warlord, valeria, BeginnerValeria.LastFirstLevel));
            Assert.AreEqual(1, BossGuards.For(BossKind.Warlord, valeria, BeginnerValeria.LastFirstLevel + 1).Length);
            Assert.AreEqual(BossGuards.AtStart(BossKind.Warlord, valeria).Length, BossGuards.For(BossKind.Warlord, valeria, BeginnerValeria.LastEasyLevel + 1).Length);
            RaidMap suburbs = RaidMaps.Get("suburbs");
            Assert.AreEqual(BossGuards.AtStart(BossKind.Captain, suburbs).Length, BossGuards.For(BossKind.Captain, suburbs, 1).Length);
        }

        [Test]
        public void Posts_AreRoundTheBoss()
        {
            for (int tries = 0; tries < 16; tries++)
                Assert.That(BossGuards.Offset(1, 3, tries).magnitude, Is.InRange(BossGuards.Nearest - 0.01f, BossGuards.Farthest + 0.01f));
            Assert.Greater(Vector3.Angle(BossGuards.Offset(0, 3, 0), BossGuards.Offset(1, 3, 0)), 90f);
        }

        // ----- how dangerous a map is -----

        [Test]
        public void Threat_GrowsWithTheMaps_AndIsNeutralElsewhere()
        {
            Assert.AreEqual(1f, RaidThreat.For(null, 20).Damage);
            Assert.AreEqual(1f, RaidThreat.For("valeria", 1).Damage, "the very first raids stay as they were");
            Assert.AreEqual(1f, RaidThreat.For("valeria", 1).Pace);
            Assert.AreEqual(1f, RaidThreat.For("valeria", 1).Boss);
            Assert.Greater(RaidThreat.For("valeria", 5).Damage, 1f);
            float before = 0f;
            foreach (RaidMap map in RaidMaps.All.Where(m => m.EnemiesMax > 0).OrderBy(m => m.UnlockLevel))
            {
                RaidThreat.Level level = RaidThreat.For(map.Id, 60);
                Assert.Greater(level.Damage, before, map.Id);
                Assert.Greater(level.Boss, 1f, map.Id);
                Assert.LessOrEqual(level.Windup, 1f, map.Id);
                before = level.Damage;
            }
        }

        [Test]
        public void Threat_CountsForEnemiesAgainstThePlayer_AndNeverKillsAtOnce()
        {
            // as at the start of the game: the editor keeps the factor of the last map that was played
            typeof(RaidThreat).GetMethod("Hook", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            Assert.AreEqual(20f, RaidThreat.Raise(10f, 2f, 100f), 1e-4f);
            Assert.AreEqual(70f, RaidThreat.Raise(60f, 2f, 100f), 1e-4f, "one blow takes 70 % at most because of the map");
            Assert.AreEqual(85f, RaidThreat.Raise(85f, 2f, 100f), 1e-4f, "what was more before stays");
            var bullet = new DamageInfo(10f, Team.Enemy, Vector3.zero, null, DamageFlags.None, Faction.Raider);
            Assert.AreEqual(10f, RaidThreat.Raise(bullet, Team.Player, 10f, 100f), "neutral outside a raid");
            Assert.AreEqual(0.3f, RaidThreat.Windup(0.3f, EnemyRank.Raider));
        }
    }
}
