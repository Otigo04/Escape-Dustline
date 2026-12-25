using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Two players in one raid, without a network.
    public class RaidPlayersTests
    {
        readonly List<Object> made = new List<Object>();
        RaidManager manager;
        Health me, friend;
        RaidPlayer other;

        [SetUp]
        public void SetUp()
        {
            GameSession.Use(GameState.CreateNew());
            me = Body("Me", Vector3.zero);
            friend = Body("Friend", new Vector3(20f, 0f, 0f));
            manager = Make("Raid Manager").AddComponent<RaidManager>();
            manager.Configure(me, me.gameObject.AddComponent<PlayerInventory>());
            other = new RaidPlayer(friend, friend.gameObject.AddComponent<PlayerInventory>(), () => new Dustline.Profile.Equipment(), () => new GridInventory(2, 2));
            manager.Players.Add(other);
        }

        [TearDown]
        public void TearDown()
        {
            // edit mode: OnDisable does not run either
            ((List<Health>)Health.Active).RemoveAll(h => h == null || made.Contains(h));
            foreach (Object o in made)
                if (o != null)
                    Object.DestroyImmediate(o);
            made.Clear();
            SetInstance(null);
            GameSession.Reset();
        }

        // edit mode: Awake does not run
        static void SetInstance(RaidManager to) => typeof(RaidManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { to });

        GameObject Make(string name)
        {
            var go = new GameObject(name);
            made.Add(go);
            return go;
        }

        Health Body(string name, Vector3 at, Team team = Team.Player)
        {
            GameObject go = Make(name);
            go.transform.position = at;
            var health = go.AddComponent<Health>();
            health.Configure(team, 100f);
            // edit mode: OnEnable does not run by itself
            if (!((List<Health>)Health.Active).Contains(health))
                ((List<Health>)Health.Active).Add(health);
            made.Add(health);
            return health;
        }

        static DamageInfo Shot(GameObject by, float amount = 1000f) => new DamageInfo(amount, Team.Player, Vector3.zero, by);

        [Test]
        public void EachPlayer_HasOwnThings()
        {
            Assert.AreSame(manager.Player, manager.Players.Local.Body);
            Assert.AreSame(manager.Gear, manager.Players.Local.Gear);
            Assert.AreNotSame(manager.Gear, other.Gear);
            Assert.AreNotSame(manager.Safe, other.Safe);
            Assert.AreNotSame(manager.Buffs, other.Buffs);
            Assert.AreSame(other, manager.Players.Of(friend));
            manager.Players.Remove(manager.Players.Local);
            Assert.AreEqual(2, manager.Players.All.Count, "the own player stays");
            manager.Players.Remove(other);
            Assert.AreEqual(1, manager.Players.All.Count);
        }

        [Test]
        public void Nearest_IsWhoeverLives()
        {
            Vector3 atFriend = new Vector3(15f, 0f, 0f);
            Assert.AreSame(friend, RaidPlayers.NearestBody(atFriend));
            Assert.AreSame(me, RaidPlayers.NearestBody(Vector3.left));
            friend.TakeDamage(new DamageInfo(1000f, Team.Enemy));
            Assert.AreSame(me, RaidPlayers.NearestBody(atFriend));
            Assert.AreEqual(RaidState.Running, manager.State, "the raid goes on for the one who is left");
        }

        [Test]
        public void Screen_IsTheOneOfWhoeverLooks()
        {
            SetInstance(manager);
            var camera = Make("Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.aspect = 2f;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 30f, 0f), Quaternion.Euler(90f, 0f, 0f));
            Vector3 byFriend = new Vector3(22f, 0f, 1f), nowhere = new Vector3(-22f, 0f, 1f);
            // the friend stands at 20: next to them is on their picture, not on the own one
            Assert.IsTrue(RangedEnemy.IsOnScreen(camera, byFriend));
            Assert.IsFalse(RangedEnemy.IsOnScreen(camera, nowhere));
            Assert.IsTrue(RangedEnemy.IsOnScreen(camera, Vector3.right));
            Vector3 moved = manager.Players.InLocalPicture(byFriend, friend);
            Assert.AreEqual(2f, moved.x, 0.001f);
            Assert.AreEqual(byFriend, manager.Players.InLocalPicture(byFriend, me));
            friend.TakeDamage(new DamageInfo(1000f, Team.Enemy));
            Assert.IsFalse(RangedEnemy.IsOnScreen(camera, byFriend), "a dead friend sees nothing");
        }

        [Test]
        public void Feud_KeepsAwayFromEverybody()
        {
            var squads = new List<FeudPlanner.Squad>
            {
                new FeudPlanner.Squad { Faction = Faction.Raider, Position = new Vector3(60f, 0f, 0f), Alive = 4, Idle = true },
                new FeudPlanner.Squad { Faction = Faction.Scavenger, Position = new Vector3(60f, 0f, 40f), Alive = 3, Idle = true }
            };
            Assert.IsTrue(FeudPlanner.Pick(squads, new[] { Vector3.zero }, out _, out _));
            Assert.IsFalse(FeudPlanner.Pick(squads, new[] { Vector3.zero, new Vector3(62f, 0f, 38f) }, out _, out _));
        }

        [Test]
        public void Killer_IsWhoShot()
        {
            Assert.AreSame(friend, KillCredit.Killer(Shot(friend.gameObject)));
            Assert.AreSame(me, KillCredit.Killer(Shot(me.gameObject)));
            Health enemy = Body("Enemy", Vector3.zero, Team.Enemy);
            Assert.IsNull(KillCredit.Killer(new DamageInfo(1f, Team.Enemy, Vector3.zero, enemy.gameObject)));
            // no source: nobody is known, the kill still counts for the team
            Assert.IsNull(KillCredit.Killer(Shot(null)));
            Assert.IsTrue(KillCredit.IsPlayerKill(Shot(null)));
        }

        [Test]
        public void Kill_CountsForTheOneWhoShot()
        {
            int mine = 0;
            manager.EnemyDefeated += _ => mine++;
            int before = GameSession.Current.Stats.Kills;
            manager.Defeated(null, Shot(friend.gameObject));
            Assert.AreEqual(1, other.Kills);
            Assert.AreEqual(0, manager.Kills);
            Assert.AreEqual(0, mine);
            Assert.AreEqual(before, GameSession.Current.Stats.Kills, "not in the own statistics");
            manager.Defeated(null, Shot(me.gameObject));
            Assert.AreEqual(1, manager.Kills);
            Assert.AreEqual(1, other.Kills);
            Assert.AreEqual(1, mine);
            Assert.AreEqual(before + 1, GameSession.Current.Stats.Kills);
            // without a source it is the own one, as before
            manager.Defeated(null, Shot(null));
            Assert.AreEqual(2, manager.Kills);
        }
    }
}
