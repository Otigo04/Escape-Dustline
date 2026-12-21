using System.Collections.Generic;
using System.Reflection;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Fights with more going on (docs/next-session.md): blasts, barrels and their chains, breaking cover, kill credit,
    // scavengers against raiders, barks, flanking, reloads, grenades for veterans, feuds and the scatter of pieces.
    public class FightChaosTests
    {
        readonly List<GameObject> made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in made)
                if (go != null)
                    Object.DestroyImmediate(go);
            made.Clear();
        }

        GameObject Make(string name, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            made.Add(go);
            return go;
        }

        Health Body(string name, Vector3 at, Team team, float hp = 100f, Faction faction = Faction.None)
        {
            var h = Make(name, at).AddComponent<Health>();
            h.Configure(team, hp);
            h.Faction = faction;
            return h;
        }

        (Destructible prop, ExplosiveProp barrel) Barrel(string name, Vector3 at)
        {
            GameObject go = Make(name, at);
            var prop = go.AddComponent<Destructible>();
            prop.Configure(DestructibleKind.Explosive, 30f, null, Color.red, 0f);
            var barrel = go.AddComponent<ExplosiveProp>();
            barrel.Configure(75f, 4.5f, 0.7f, true);
            return (prop, barrel);
        }

        // ----- blast numbers -----

        [Test]
        public void BlastFalloff_FullInTheMiddle_ThirdAtTheEdge_NothingOutside()
        {
            Assert.AreEqual(80f, BlastMath.DamageAt(0f, 80f, 4f), 1e-4f);
            Assert.AreEqual(80f * BlastMath.EdgeFactor, BlastMath.DamageAt(4f, 80f, 4f), 1e-4f);
            Assert.AreEqual(0f, BlastMath.DamageAt(4.01f, 80f, 4f));
            Assert.Greater(BlastMath.DamageAt(1f, 80f, 4f), BlastMath.DamageAt(3f, 80f, 4f));
            Assert.AreEqual(ExplosiveVest.DamageAt(2f, 45f, 3.5f), BlastMath.DamageAt(2f, 45f, 3.5f), 1e-5f, "the vest uses the same falloff");
        }

        [Test]
        public void Throw_IsShortAndFallsOff_AndPointsAway()
        {
            Assert.AreEqual(BlastMath.MaxThrow, BlastMath.ThrowSpeed(0f, 4f), 1e-4f);
            Assert.Greater(BlastMath.ThrowSpeed(1f, 4f), BlastMath.ThrowSpeed(4f, 4f));
            Assert.Greater(BlastMath.ThrowSpeed(4.5f, 4f), 0f, "a little beyond the damage radius");
            Assert.AreEqual(0f, BlastMath.ThrowSpeed(4f * BlastMath.KnockReach + 0.1f, 4f));
            Assert.LessOrEqual(BlastMath.MaxThrow, 14f, "no flying across the map");
            Vector3 dir = BlastMath.ThrowDirection(Vector3.zero, new Vector3(3f, 2f, 0f), Vector3.forward);
            Assert.AreEqual(Vector3.right, dir);
            Assert.AreEqual(Vector3.forward, BlastMath.ThrowDirection(Vector3.zero, Vector3.zero, Vector3.forward), "right in the middle: the fallback");
        }

        [Test]
        public void Shake_IsStrongerClose()
        {
            Assert.Greater(BlastMath.ShakeFor(1f, 4.5f), BlastMath.ShakeFor(20f, 4.5f));
            Assert.Greater(BlastMath.ShakeFor(60f, 4.5f), 0f, "a distant barrel still rumbles");
        }

        [Test]
        public void Blast_HurtsBothTeams_SparesExcept()
        {
            Health player = Body("Player", new Vector3(1f, 0f, 0f), Team.Player);
            Health enemy = Body("Enemy", new Vector3(-2f, 0f, 0f), Team.Enemy);
            Health far = Body("Far", new Vector3(10f, 0f, 0f), Team.Enemy);
            Health self = Body("Self", Vector3.zero, Team.Enemy);
            int hurt = Blast.Hurt(Vector3.zero, 60f, 4f, null, new[] { player, enemy, far, self }, self);
            Assert.AreEqual(2, hurt);
            Assert.Less(player.Current, 100f);
            Assert.Less(enemy.Current, 100f);
            Assert.AreEqual(100f, far.Current);
            Assert.AreEqual(100f, self.Current);
        }

        // ----- destructibles -----

        [Test]
        public void Cover_TakesBulletsAndBlastsByItsMaterial()
        {
            Assert.Less(Destructible.DamageFactor(DestructibleKind.Sandbag, false), 0.5f, "sandbags shrug off bullets");
            Assert.Greater(Destructible.DamageFactor(DestructibleKind.Sandbag, true), 1f, "a blast tears them open");
            Assert.Greater(Destructible.DamageFactor(DestructibleKind.Wood, true), Destructible.DamageFactor(DestructibleKind.Wood, false));
            Assert.GreaterOrEqual(Destructible.DamageFactor(DestructibleKind.Explosive, true), 2f, "barrels go off in a blast");
        }

        [Test]
        public void Crate_BreaksAfterEnoughHits_ThenTakesNoMore()
        {
            GameObject go = Make("Crate", Vector3.zero);
            go.AddComponent<BoxCollider>();
            var model = Make("Model", Vector3.zero).transform;
            model.SetParent(go.transform);
            var crate = go.AddComponent<Destructible>();
            crate.Configure(DestructibleKind.Wood, 50f, model, Color.gray, 0.2f);
            int broke = 0;
            crate.Broken += _ => broke++;

            Assert.IsTrue(crate.TakeDamage(new DamageInfo(30f, Team.Player)));
            Assert.IsFalse(crate.IsBroken);
            Assert.IsTrue(crate.TakeDamage(new DamageInfo(30f, Team.Enemy)), "anyone's bullets break cover");
            Assert.IsTrue(crate.IsBroken);
            Assert.AreEqual(1, broke);
            Assert.IsFalse(go.GetComponent<BoxCollider>().enabled, "no cover any more");
            Assert.Less(model.localScale.y, 0.5f, "a low heap is left");
            Assert.IsFalse(crate.TakeDamage(new DamageInfo(30f, Team.Player)));
        }

        [Test]
        public void BlastAll_HitsPropsInTheRadiusOnly()
        {
            var near = Make("Near", new Vector3(2f, 0f, 0f)).AddComponent<Destructible>();
            near.Configure(DestructibleKind.Wood, 40f, null, Color.gray, 0.2f);
            var far = Make("Far", new Vector3(9f, 0f, 0f)).AddComponent<Destructible>();
            far.Configure(DestructibleKind.Wood, 40f, null, Color.gray, 0.2f);
            Assert.AreEqual(1, Destructible.BlastAll(Vector3.zero, 60f, 4f, null, new[] { near, far }));
            Assert.IsTrue(near.IsBroken);
            Assert.IsFalse(far.IsBroken);
        }

        [Test]
        public void Barrels_ChainReact_AndKeepThePlayersCredit()
        {
            var (propA, a) = Barrel("A", Vector3.zero);
            var (propB, b) = Barrel("B", new Vector3(3f, 0f, 0f));
            var (propC, c) = Barrel("C", new Vector3(20f, 0f, 0f));
            GameObject player = Body("Player", new Vector3(-8f, 0f, 0f), Team.Player).gameObject;

            // the player shoots A
            propA.TakeDamage(new DamageInfo(40f, Team.Player, Vector3.zero, player));
            Assert.IsTrue(propA.IsBroken);
            a.Ignite(propA.LastDamage);
            Assert.IsTrue(a.IsLit && a.CreditsPlayer);
            Assert.AreEqual(0, a.Link);

            // A goes off: B (3 m) breaks, C (20 m) does not
            Destructible.BlastAll(Vector3.zero, a.Damage, a.Radius, a.gameObject, new[] { propA, propB, propC });
            Assert.IsTrue(propB.IsBroken);
            Assert.IsFalse(propC.IsBroken);
            b.Ignite(propB.LastDamage);
            Assert.IsTrue(b.CreditsPlayer, "the chain the player started is his");
            Assert.AreEqual(1, b.Link);
            Assert.Less(ExplosiveProp.FuseFor(true, b.ShotFuse, b.Link), b.ShotFuse, "a chain goes faster than a shot fuse");
            Assert.Greater(BlastMath.ChainDelayFor(2), BlastMath.ChainDelayFor(0), "a row of barrels ripples");
        }

        [Test]
        public void Barrel_SetOffByAnEnemy_GivesThePlayerNothing()
        {
            var (prop, barrel) = Barrel("A", Vector3.zero);
            GameObject enemy = Body("Enemy", new Vector3(5f, 0f, 0f), Team.Enemy).gameObject;
            prop.TakeDamage(new DamageInfo(40f, Team.Enemy, Vector3.zero, enemy, DamageFlags.None, Faction.Raider));
            barrel.Ignite(prop.LastDamage);
            Assert.IsFalse(barrel.CreditsPlayer);
        }

        // ----- kill credit -----

        [Test]
        public void KillCredit_Rules()
        {
            Assert.IsTrue(KillCredit.Decide(KillCredit.SourceKind.Player, Team.Player, false));
            Assert.IsFalse(KillCredit.Decide(KillCredit.SourceKind.Other, Team.Player, true), "a blast that counts as the player's side is not his");
            Assert.IsTrue(KillCredit.Decide(KillCredit.SourceKind.Relay, Team.Enemy, true));
            Assert.IsFalse(KillCredit.Decide(KillCredit.SourceKind.Relay, Team.Player, false));
            Assert.IsTrue(KillCredit.Decide(KillCredit.SourceKind.None, Team.Player, false), "old code without a source");
            Assert.IsFalse(KillCredit.Decide(KillCredit.SourceKind.None, Team.Enemy, false));
        }

        [Test]
        public void KillCredit_OnlyThePlayersOwnKills()
        {
            Health player = Body("Player", Vector3.zero, Team.Player);
            Health scav = Body("Scav", Vector3.one, Team.Enemy, 100f, Faction.Scavenger);
            Health raider = Body("Raider", Vector3.one * 2f, Team.Enemy, 10f, Faction.Raider);
            Health other = Body("Other", Vector3.one * 3f, Team.Enemy, 10f, Faction.Raider);

            raider.TakeDamage(new DamageInfo(50f, Team.Enemy, Vector3.zero, scav.gameObject, DamageFlags.None, Faction.Scavenger));
            Assert.IsTrue(raider.IsDead, "the scavenger shot the raider");
            Assert.IsFalse(KillCredit.IsPlayerKill(raider));

            other.TakeDamage(new DamageInfo(50f, Team.Player, Vector3.zero, player.gameObject));
            Assert.IsTrue(KillCredit.IsPlayerKill(other));
            Assert.AreEqual(player.gameObject, other.LastDamage.Source);
        }

        static ExplosiveVest Bomber(GameObject go)
        {
            go.AddComponent<Health>().Configure(Team.Enemy, 45f);
            var vest = go.AddComponent<ExplosiveVest>();
            typeof(ExplosiveVest).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(vest, null);
            typeof(ExplosiveVest).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(vest, null);
            return vest;
        }

        [Test]
        public void Bomber_ThatBlowsItselfUp_IsNoPlayerKill_OneThePlayerShotIs()
        {
            ExplosiveVest walked = Bomber(Make("Walked", Vector3.zero));
            walked.Detonate(new Health[0]);
            Assert.IsTrue(walked.GetComponent<Health>().IsDead);
            Assert.IsFalse(KillCredit.IsPlayerKill(walked.GetComponent<Health>()), "it reached the player and went off");

            Health player = Body("Player", new Vector3(20f, 0f, 0f), Team.Player);
            ExplosiveVest shot = Bomber(Make("Shot", new Vector3(40f, 0f, 0f)));
            shot.GetComponent<Health>().TakeDamage(new DamageInfo(100f, Team.Player, Vector3.zero, player.gameObject));
            shot.Detonate(new Health[0]);
            Assert.IsTrue(shot.CreditsPlayer, "the player brought it down: its blast is his");
            Assert.IsTrue(KillCredit.IsPlayerKill(shot.GetComponent<Health>()));
        }

        // ----- factions -----

        [Test]
        public void Factions_ScavengersAndRaidersHurtEachOther_AtHalfDamage()
        {
            Assert.IsTrue(Factions.Hostile(Faction.Scavenger, Faction.Raider));
            Assert.IsFalse(Factions.Hostile(Faction.Raider, Faction.Raider));
            Assert.IsFalse(Factions.Hostile(Faction.None, Faction.Raider));

            Health raider = Body("Raider", Vector3.zero, Team.Enemy, 100f, Faction.Raider);
            Assert.IsFalse(raider.TakeDamage(new DamageInfo(20f, Team.Enemy, default, null, DamageFlags.None, Faction.Raider)), "own side");
            Assert.IsFalse(raider.TakeDamage(new DamageInfo(20f, Team.Enemy)), "no faction: as before");
            Assert.IsTrue(raider.TakeDamage(new DamageInfo(20f, Team.Enemy, default, null, DamageFlags.None, Faction.Scavenger)));
            Assert.AreEqual(100f - 20f * Factions.InfightDamage, raider.Current, 1e-4f);
            Assert.IsTrue(raider.TakeDamage(new DamageInfo(20f, Team.Player)));
            Assert.AreEqual(70f, raider.Current, 1e-4f, "the player's bullets do full damage");
        }

        [Test]
        public void SquadFaction_IsTheMajority_DrawGoesToRaiders()
        {
            Assert.AreEqual(Faction.Scavenger, EnemyFactions.OfSquad(new[] { EnemyRank.Scavenger, EnemyRank.Scavenger, EnemyRank.Raider }));
            Assert.AreEqual(Faction.Raider, EnemyFactions.OfSquad(new[] { EnemyRank.Scavenger, EnemyRank.Raider }));
            Assert.AreEqual(Faction.Raider, EnemyFactions.OfSquad(new[] { EnemyRank.Boss, EnemyRank.Raider }));
            Assert.AreEqual(Faction.None, EnemyFactions.OfSquad(new EnemyRank[0]));
            Assert.AreEqual(Faction.Scavenger, EnemyFactions.FromRank(EnemyRank.Scavenger));
            Assert.AreEqual(Faction.Raider, EnemyFactions.FromRank(EnemyRank.Boss));
            Assert.IsFalse(EnemyFactions.ActiveIn("Raid_Tutorial"), "no infighting in the tutorial");
            Assert.IsTrue(EnemyFactions.ActiveIn(Dustline.Core.SceneNames.RaidSuburbs));
        }

        [Test]
        public void Feud_PicksHostileIdleSquads_AwayFromThePlayer()
        {
            var squads = new List<FeudPlanner.Squad>
            {
                new FeudPlanner.Squad { Faction = Faction.Scavenger, Position = new Vector3(60f, 0f, 0f), Alive = 3, Idle = true },
                new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(60f, 0f, 30f), Alive = 2, Idle = true },
                new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(5f, 0f, 5f), Alive = 4, Idle = true },
            };
            Assert.IsTrue(FeudPlanner.Pick(squads, Vector3.zero, out int attacker, out int defender));
            Assert.AreEqual(0, attacker, "the bigger squad attacks");
            Assert.AreEqual(1, defender, "the raiders next to the player are left out");

            squads[1] = new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(60f, 0f, 30f), Alive = 2, Idle = false };
            Assert.IsFalse(FeudPlanner.Pick(squads, Vector3.zero, out _, out _), "a busy squad is not sent anywhere");

            var same = new List<FeudPlanner.Squad>
            {
                new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(60f, 0f, 0f), Alive = 3, Idle = true },
                new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(60f, 0f, 30f), Alive = 2, Idle = true },
            };
            Assert.IsFalse(FeudPlanner.Pick(same, Vector3.zero, out _, out _));
        }

        // ----- barks -----

        [Test]
        public void Barks_AreRateLimited_ButGrenadeWarningsComeThrough()
        {
            var limiter = new BarkLimiter();
            float a = float.NegativeInfinity, b = float.NegativeInfinity;
            Assert.IsTrue(limiter.TryBark(ref a, BarkKind.Spotted, 10f));
            Assert.IsFalse(limiter.TryBark(ref b, BarkKind.Reloading, 10.5f), "global gap");
            Assert.IsTrue(limiter.TryBark(ref b, BarkKind.Reloading, 10f + BarkLimiter.GlobalGap));
            Assert.IsFalse(limiter.TryBark(ref a, BarkKind.Hurt, 13f), "speaker gap");
            Assert.IsTrue(limiter.TryBark(ref a, BarkKind.Grenade, 11.8f), "a grenade warning skips the global gap");
            float c = float.NegativeInfinity;
            Assert.IsFalse(limiter.TryBark(ref c, BarkKind.Spotted, 13f), "the same line from someone else is too soon");
            Assert.IsTrue(limiter.TryBark(ref c, BarkKind.Spotted, 10f + BarkLimiter.KindGap(BarkKind.Spotted) + 0.01f));
        }

        [Test]
        public void Barks_HaveLinesForEveryKind()
        {
            foreach (BarkKind kind in System.Enum.GetValues(typeof(BarkKind)))
                Assert.IsFalse(string.IsNullOrEmpty(Barks.Line(kind, 7)), kind.ToString());
            Assert.AreEqual("Grenade!", Barks.Line(BarkKind.Grenade, 0));
            Assert.AreEqual(BarkKind.RivalRaiders, Barks.RivalLine(Faction.Scavenger));
        }

        // ----- squad tactics -----

        [Test]
        public void Flank_SplitsTheSquad_AndGoesToThePlayersSide()
        {
            Assert.AreEqual(0, FlankPlanner.FlankerCount(1));
            Assert.AreEqual(1, FlankPlanner.FlankerCount(2));
            Assert.AreEqual(1, FlankPlanner.FlankerCount(3));
            Assert.AreEqual(2, FlankPlanner.FlankerCount(5));
            Assert.IsTrue(FlankPlanner.CanFlank(EnemyRole.Stormer, EnemyRank.Raider));
            Assert.IsFalse(FlankPlanner.CanFlank(EnemyRole.Tank, EnemyRank.Raider));
            Assert.IsFalse(FlankPlanner.CanFlank(EnemyRole.Gunner, EnemyRank.Boss));
            Assert.Greater(FlankPlanner.Suitability(EnemyRole.Stormer, 0.6f), FlankPlanner.Suitability(EnemyRole.Gunner, 0.5f));

            Vector3 player = Vector3.zero, squad = new Vector3(0f, 0f, 10f);
            Vector3 point = FlankPlanner.FlankPoint(player, squad, 1);
            Assert.AreEqual(FlankPlanner.FlankDistance, point.magnitude, 0.01f);
            Assert.Greater(Mathf.Abs(point.x), Mathf.Abs(point.z), "beside the player, not in front");
            Assert.Less(FlankPlanner.FlankPoint(player, squad, -1).x * point.x, 0f, "the two sides");
            Assert.AreEqual(1, FlankPlanner.PickSide(player, squad, new Vector3(5f, 0f, 8f)) * (point.x > 0 ? 1 : -1), "the side the flanker stands on");
        }

        [Test]
        public void Reloads_ComeAfterAFewVolleys()
        {
            Assert.AreEqual(6, EnemyReload.Volleys(12, 1));
            Assert.AreEqual(3, EnemyReload.Volleys(12, 4));
            Assert.AreEqual(2, EnemyReload.Volleys(12, 10));
            Assert.AreEqual(2, EnemyReload.Volleys(2, 1));
        }

        [Test]
        public void Grenades_OnlyForSomeTypesAndRanks()
        {
            Assert.IsTrue(EnemyGrenades.Carries(true, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Standard));
            Assert.IsFalse(EnemyGrenades.Carries(false, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Standard));
            Assert.IsTrue(EnemyGrenades.Carries(false, EnemyRank.Raider, EnemyRole.Gunner, EnemyTier.Veteran));
            Assert.IsFalse(EnemyGrenades.Carries(false, EnemyRank.Scavenger, EnemyRole.Gunner, EnemyTier.Champion), "scavengers never");
            Assert.IsFalse(EnemyGrenades.Carries(false, EnemyRank.Raider, EnemyRole.Marksman, EnemyTier.Champion));
        }

        // ----- scatter -----

        static ScatterRules.Spot Open(Vector3 p) => new ScatterRules.Spot { Position = p, ToCover = 2f, ToCamp = 30f, ToBuilding = 30f, OpenWidth = 10f };

        [Test]
        public void Scatter_KeepsStartExitsLootAndNarrowWaysFree()
        {
            var keep = new ScatterRules.Keepout
            {
                Start = Vector3.zero,
                Exits = new[] { new Vector3(50f, 0f, 0f) },
                Containers = new[] { new Vector3(0f, 0f, 30f) },
                Enemies = new[] { new Vector3(30f, 0f, 30f) },
                Blocked = new[] { new Vector4(-30f, 0f, 0f, 5f) }
            };
            var placed = new List<Vector3> { new Vector3(20f, 0f, -20f) };
            Assert.IsTrue(ScatterRules.Allowed(Open(new Vector3(20f, 0f, 10f)), keep, placed));
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(5f, 0f, 5f)), keep, placed), "player start");
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(48f, 0f, 2f)), keep, placed), "exit");
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(1f, 0f, 30f)), keep, placed), "container");
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(30f, 0f, 31f)), keep, placed), "enemy");
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(-28f, 0f, 1f)), keep, placed), "blocked by hand");
            Assert.IsFalse(ScatterRules.Allowed(Open(new Vector3(21f, 0f, -21f)), keep, placed), "too close to another piece");
            ScatterRules.Spot narrow = Open(new Vector3(20f, 0f, 10f));
            narrow.OpenWidth = 3f;
            Assert.IsFalse(ScatterRules.Allowed(narrow, keep, placed), "a narrow way stays open");
        }

        [Test]
        public void Scatter_PutsBarrelsByCamps_AndCratesByCover()
        {
            ScatterRules.Spot camp = Open(Vector3.zero);
            camp.ToCamp = 5f;
            camp.ToCover = 10f;
            ScatterRules.Spot wall = Open(Vector3.zero);
            wall.ToCamp = 40f;
            wall.ToCover = 1f;
            Assert.Greater(ScatterRules.Score(ScatterSpot.Camp, camp), ScatterRules.Score(ScatterSpot.Camp, wall));
            Assert.Greater(ScatterRules.Score(ScatterSpot.Cover, wall), ScatterRules.Score(ScatterSpot.Cover, Open(Vector3.zero)) * 0.99f);
            ScatterRules.Spot inside = wall;
            inside.ToCover = 0.3f;
            Assert.Less(ScatterRules.Score(ScatterSpot.Cover, inside), ScatterRules.Score(ScatterSpot.Cover, wall), "not inside the wall");
        }

        [Test]
        public void Scatter_WeightedPick_IsSeeded_AndSkipsZeroes()
        {
            var weights = new List<float> { 0f, 1f, 0f, 3f };
            var counts = new int[4];
            var random = new System.Random(5);
            for (int i = 0; i < 400; i++)
                counts[ScatterRules.PickWeighted(weights, random)]++;
            Assert.AreEqual(0, counts[0]);
            Assert.AreEqual(0, counts[2]);
            Assert.Greater(counts[3], counts[1]);
            Assert.AreEqual(-1, ScatterRules.PickWeighted(new List<float> { 0f, 0f }, random));
            Assert.AreEqual(ScatterRules.PickWeighted(weights, new System.Random(9)), ScatterRules.PickWeighted(weights, new System.Random(9)), "same seed, same spot");

            Vector3 a = Vector3.zero, b = new Vector3(4f, 0f, 0f), c = new Vector3(0f, 0f, 4f);
            for (int i = 0; i < 20; i++)
            {
                Vector3 p = ScatterRules.PointOnTriangle(a, b, c, random.NextDouble(), random.NextDouble());
                Assert.IsTrue(p.x >= -1e-4f && p.z >= -1e-4f && p.x + p.z <= 4f + 1e-4f);
            }
        }
    }
}
