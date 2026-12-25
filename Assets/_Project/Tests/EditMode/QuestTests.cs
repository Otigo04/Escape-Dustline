using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Economy;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Quests;
using Dustline.Save;
using Dustline.Trading;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class QuestTests
    {
        const string Folder = "Assets/_Project/Resources/Quests";

        // ----- a world without Unity: storage, ranks, maps -----

        sealed class FakeWorld : IQuestWorld
        {
            public readonly Dictionary<string, int> Storage = new Dictionary<string, int>();
            public readonly Dictionary<string, int> Ranks = new Dictionary<string, int>();
            public readonly HashSet<string> Known = new HashSet<string>();
            public readonly HashSet<string> Maps = new HashSet<string> { "valeria", "suburbs" };
            public readonly List<string> HandIns = new List<string>();
            public int Coins, Crystals, Xp, Room = 999;
            public bool Tutorial, Camp;
            public int Level = 1;

            public int Stored(string id) => Storage.TryGetValue(id, out int n) ? n : 0;
            public int Owned(string id) => Stored(id);

            public bool Take(string id, int count)
            {
                if (count <= 0)
                    return true;
                if (Stored(id) < count)
                    return false;
                Storage[id] = Stored(id) - count;
                return true;
            }

            public int Give(string id, int count)
            {
                if (!ItemExists(id))
                    return count;
                int fits = Math.Min(count, Room);
                Room -= fits;
                Storage[id] = Stored(id) + fits;
                return count - fits;
            }

            public bool ItemExists(string id) => Known.Contains(id);
            public bool IsQuestItem(string id) => id.StartsWith("q_", StringComparison.Ordinal);
            public string ItemName(string id) => id;
            public int TraderRank(string id) => Ranks.TryGetValue(id, out int r) ? r : 0;
            public bool TraderBuilt(string id) => TraderRank(id) > 0;
            public bool MapAvailable(string id) => Maps.Contains(id);
            public bool TutorialDone => Tutorial;
            public bool CampDone => Camp;
            public int PlayerLevel => Level;

            public void Grant(int coins, int crystals, int xp)
            {
                Coins += coins;
                Crystals += crystals;
                Xp += xp;
            }

            public bool GiveCosmetic(string id) => false;
            public void HandedIn(string id, int count) => HandIns.Add(id + " x" + count);
        }

        FakeWorld world;
        List<string> emitted;

        [SetUp]
        public void SetUp()
        {
            world = new FakeWorld();
            world.Ranks["weapon_dealer"] = 1;
            foreach (string id in new[] { "cigarettes", "medkit", "q_crate", "q_tag", "ammo_pistol", "frag_grenade" })
                world.Known.Add(id);
            emitted = new List<string>();
        }

        QuestBook Book(QuestPack pack, SavedQuests save = null) => new QuestBook(pack, save ?? new SavedQuests(), world, null, emitted.Add);

        static QuestPack Pack(params QuestDef[] quests)
        {
            var pack = new QuestPack { id = "test" };
            pack.places.Add(new QuestPlace { id = "yard", map = "valeria", name = "the yard", x = 10, z = 10, r = 5 });
            pack.places.Add(new QuestPlace { id = "far", map = "industrial", name = "the far place", x = 0, z = 0, r = 5 });
            pack.quests.AddRange(quests);
            pack.Heal();
            return pack;
        }

        static QuestDef Quest(string id, params QuestObjective[] objectives) => new QuestDef
        {
            id = id, giver = "weapon_dealer", chapter = 1, name = id, objectives = objectives.ToList(), reward = new QuestReward { coins = 50, xp_tier = "M" }
        };

        static QuestObjective O(string kind, int count = 1) => new QuestObjective { kind = kind, count = count };

        static RaidReport Raid(bool extracted, string map = "valeria", bool night = false)
        {
            return new RaidReport { Map = map, Extracted = extracted, Night = night, Seconds = 300f };
        }

        static KillRecord Kill(bool raider = false, string weapon = "scrap_pistol", string cls = "pistol", float distance = 5f, float x = 0f, float z = 0f) =>
            new KillRecord { Raider = raider, WeaponId = weapon, WeaponClass = cls, Distance = distance, X = x, Z = z, Time = 10f };

        // ----- state machine -----

        [Test]
        public void Quest_OpensWithTheRankOfItsChapter_AndNeedsTheTraderBuilt()
        {
            QuestDef q = Quest("Q1", O("KILL", 3));
            q.chapter = 2;
            QuestBook book = Book(Pack(q));

            Assert.AreEqual(QuestStatus.Locked, book.Status(q));
            StringAssert.Contains("rank 2", book.LockReason(q));
            world.Ranks["weapon_dealer"] = 2;
            Assert.AreEqual(QuestStatus.Available, book.Status(q));
            world.Ranks.Remove("weapon_dealer");
            StringAssert.Contains("Build", book.LockReason(q));
        }

        [Test]
        public void Quest_AfterAnother_StaysLockedUntilThatIsDone()
        {
            QuestDef first = Quest("Q1", O("HANDIN"));
            first.objectives[0].item = "cigarettes";
            QuestDef second = Quest("Q2", O("KILL"));
            second.after.Add("Q1");
            QuestBook book = Book(Pack(first, second));

            Assert.AreEqual(QuestStatus.Locked, book.Status(second));
            world.Storage["cigarettes"] = 1;
            Assert.AreEqual(QuestResult.Ok, book.Accept("Q1"));
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));
            Assert.AreEqual(QuestStatus.Available, book.Status(second));
        }

        [Test]
        public void Kills_CountOnlyWhileActive_AndOnlyTheRightOnes()
        {
            QuestObjective o = O("KILL", 3);
            o.maps.Add("valeria");
            o.cond.Add("night");
            o.target = "raider";
            QuestDef q = Quest("Q1", o);
            QuestBook book = Book(Pack(q));

            RaidReport before = Raid(true, night: true);
            before.Kills.Add(Kill(raider: true));
            book.ApplyRaid(before);
            Assert.AreEqual(QuestStatus.Available, book.Status(q), "nothing counts before the quest is taken");

            book.Accept("Q1");
            RaidReport r = Raid(false, night: true);
            r.Kills.Add(Kill(raider: true));
            r.Kills.Add(Kill(raider: false));
            book.ApplyRaid(r);
            Assert.AreEqual(1, book.Progress(q, 0), "kills count even when the raid is lost, scavengers do not");

            RaidReport day = Raid(true, night: false);
            day.Kills.Add(Kill(raider: true));
            book.ApplyRaid(day);
            Assert.AreEqual(1, book.Progress(q, 0), "the night condition");

            RaidReport other = Raid(true, "suburbs", night: true);
            other.Kills.Add(Kill(raider: true));
            book.ApplyRaid(other);
            Assert.AreEqual(1, book.Progress(q, 0), "the map");

            RaidReport good = Raid(true, night: true);
            good.Kills.Add(Kill(raider: true));
            good.Kills.Add(Kill(raider: true));
            good.Kills.Add(Kill(raider: true));
            List<string> lines = book.ApplyRaid(good);
            Assert.AreEqual(3, book.Progress(q, 0), "capped at the count");
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
            Assert.IsTrue(lines.Exists(l => l.Contains("3/3")));
        }

        [Test]
        public void KillConditions_WeaponClassDistanceAndPlace()
        {
            QuestObjective o = O("KILL", 1);
            o.cond.Add("rifle");
            o.cond.Add("dist:15");
            o.place = "yard";
            QuestObjective w = O("KILL", 1);
            w.cond.Add("weapon:sawed_off");
            QuestDef q = Quest("Q1", o, w);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport r = Raid(true);
            r.Kills.Add(Kill(cls: "pistol", distance: 20f, x: 10f, z: 10f));
            r.Kills.Add(Kill(cls: "rifle", distance: 10f, x: 10f, z: 10f));
            r.Kills.Add(Kill(cls: "rifle", distance: 20f, x: 40f, z: 40f));
            r.Kills.Add(Kill(weapon: "dust_revolver"));
            book.ApplyRaid(r);
            Assert.AreEqual(0, book.Progress(q, 0));
            Assert.AreEqual(0, book.Progress(q, 1));

            RaidReport ok = Raid(true);
            ok.Kills.Add(Kill(cls: "rifle", distance: 20f, x: 11f, z: 9f));
            ok.Kills.Add(Kill(weapon: "sawed_off"));
            book.ApplyRaid(ok);
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
        }

        [Test]
        public void WornGearAndRunningEffects_CountForKillsAndRaids()
        {
            QuestObjective kill = O("KILL", 2);
            kill.cond.Add("wear:vest");
            kill.cond.Add("wear:helmet");
            QuestObjective high = O("KILL", 1);
            high.cond.Add("buff:stim");
            QuestObjective home = O("EXTRACT", 1);
            home.cond.Add("wear:vest");
            home.cond.Add("night");
            QuestObjective row = O("STREAK", 2);
            row.cond.Add("wear:vest");
            QuestDef q = Quest("Q1", kill, high, home, row);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport bare = Raid(true, night: true);
            KillRecord k = Kill();
            k.Worn = new[] { "vest" };
            bare.Kills.Add(k);
            bare.Kills.Add(Kill());
            book.ApplyRaid(bare);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport dressed = Raid(true, night: true);
            dressed.Worn = new[] { "vest", "helmet" };
            k.Worn = dressed.Worn;
            dressed.Kills.Add(k);
            k.Buffs = new[] { "stim" };
            dressed.Kills.Add(k);
            Assert.AreEqual(2, book.Preview(q, dressed.Copy())[0], "the copy for the HUD keeps the gear");
            book.ApplyRaid(dressed);
            Assert.AreEqual(2, book.Progress(q, 0));
            Assert.AreEqual(1, book.Progress(q, 1), "only the kill while the stim ran");
            Assert.AreEqual(1, book.Progress(q, 2));
            Assert.AreEqual(1, book.Progress(q, 3));
            book.ApplyRaid(Raid(true));
            Assert.AreEqual(1, book.Progress(q, 3), "without the vest a raid adds nothing, but breaks nothing");
        }

        [Test]
        public void VisitAndSearch_InGear_AndSuppliesUsedInRaids()
        {
            QuestObjective visit = O("VISIT");
            visit.place = "yard";
            visit.cond.Add("wear:shoes");
            QuestObjective search = O("SEARCH", 1);
            search.container = "WeaponCase";
            search.cond.Add("wear:mask");
            QuestObjective use = O("USE", 3);
            use.item = "medkit";
            QuestDef q = Quest("Q1", visit, search, use);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport r = Raid(true);
            r.Visited.Add(new SpotRecord { Place = "yard", Time = 5f });
            r.Opened.Add(new OpenRecord { Kind = "weapon_case", Time = 6f });
            r.Used["medkit"] = 1;
            r.Used["cigarettes"] = 5;
            book.ApplyRaid(r);
            Assert.AreEqual(0, book.Progress(q, 0));
            Assert.AreEqual(0, book.Progress(q, 1));
            Assert.AreEqual(1, book.Progress(q, 2));

            RaidReport dressed = Raid(true);
            dressed.Visited.Add(new SpotRecord { Place = "yard", Worn = new[] { "shoes" }, Time = 5f });
            dressed.Opened.Add(new OpenRecord { Kind = "weapon_case", Worn = new[] { "mask" }, Time = 6f });
            book.ApplyRaid(dressed);
            Assert.AreEqual(1, book.Progress(q, 0));
            Assert.AreEqual(1, book.Progress(q, 1), "the container's own id is weapon_case, the quest writes WeaponCase");

            RaidReport lost = Raid(false);
            lost.Used["medkit"] = 4;
            book.ApplyRaid(lost);
            Assert.AreEqual(3, book.Progress(q, 2), "used is used, and capped at the count");
        }

        [Test]
        public void HarvestFields_CropStormAndRing_CountAtTheRightMoment()
        {
            QuestObjective hidden = O("KILL", 2);
            hidden.cond.Add("in_wheat");
            QuestObjective dust = O("KILL");
            dust.cond.Add("storm");
            QuestObjective boss = O("BOSS");
            boss.target = "the_reaper";
            boss.cond.Add("ring_stands");
            QuestObjective sit = O("VISIT");
            sit.place = "yard";
            sit.cond.Add("in_wheat");
            sit.cond.Add("storm");
            QuestObjective open = O("SEARCH");
            open.cond.Add("storm");
            QuestDef q = Quest("Q1", hidden, dust, boss, sit, open);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport bare = Raid(true);
            bare.Kills.Add(Kill());
            bare.Kills.Add(new KillRecord { Boss = true, BossId = "the_reaper" });
            bare.Visited.Add(new SpotRecord { Place = "yard", InWheat = true });
            bare.Opened.Add(new OpenRecord { Kind = "suitcase" });
            book.ApplyRaid(bare);
            for (int i = 0; i < 5; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport good = Raid(true);
            KillRecord k = Kill();
            k.InWheat = true;
            good.Kills.Add(k);
            k.Storm = true;
            good.Kills.Add(k);
            good.Kills.Add(new KillRecord { Boss = true, BossId = "the_reaper", RingStands = true });
            good.Visited.Add(new SpotRecord { Place = "yard", InWheat = true, Storm = true });
            good.Opened.Add(new OpenRecord { Kind = "suitcase", Storm = true });
            book.ApplyRaid(good);
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
        }

        [Test]
        public void Depot_RidingATrain_AndLeavingWithThe415()
        {
            QuestObjective shoot = O("KILL");
            shoot.cond.Add("on_train");
            QuestObjective ride = O("VISIT");
            ride.place = "yard";
            ride.cond.Add("on_train");
            QuestObjective crate = O("SEARCH");
            crate.cond.Add("on_train");
            QuestObjective leave = O("EXTRACT", 2);
            leave.cond.Add("the_415");
            QuestDef q = Quest("Q1", shoot, ride, crate, leave);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport onFoot = Raid(true);
            onFoot.Kills.Add(Kill());
            onFoot.Visited.Add(new SpotRecord { Place = "yard" });
            onFoot.Opened.Add(new OpenRecord { Kind = "supply_crate" });
            book.ApplyRaid(onFoot);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport aboard = Raid(true);
            KillRecord k = Kill();
            k.OnTrain = true;
            aboard.Kills.Add(k);
            aboard.Visited.Add(new SpotRecord { Place = "yard", OnTrain = true });
            aboard.Opened.Add(new OpenRecord { Kind = "supply_crate", OnTrain = true });
            aboard.Left415 = true;
            Assert.AreEqual(1, book.Preview(q, aboard.Copy())[3], "the copy for the HUD keeps the train");
            book.ApplyRaid(aboard);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.Left415 = true;
            book.ApplyRaid(died);
            Assert.AreEqual(1, book.Progress(q, 3), "only the living arrive");
        }

        [Test]
        public void Forest_RidingTheSled_AndLeavingWithTheGondola()
        {
            QuestObjective shoot = O("KILL");
            shoot.cond.Add("on_sled");
            QuestObjective ride = O("VISIT");
            ride.place = "yard";
            ride.cond.Add("on_sled");
            QuestObjective leave = O("EXTRACT", 2);
            leave.cond.Add("last_gondola");
            QuestDef q = Quest("Q1", shoot, ride, leave);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport onFoot = Raid(true);
            onFoot.Kills.Add(Kill());
            onFoot.Visited.Add(new SpotRecord { Place = "yard" });
            // the way out of another map is not this one
            onFoot.Left415 = true;
            book.ApplyRaid(onFoot);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport aboard = Raid(true);
            KillRecord k = Kill();
            k.OnSled = true;
            aboard.Kills.Add(k);
            aboard.Visited.Add(new SpotRecord { Place = "yard", OnSled = true });
            aboard.LeftGondola = true;
            Assert.AreEqual(1, book.Preview(q, aboard.Copy())[2], "the copy for the HUD keeps the gondola");
            book.ApplyRaid(aboard);
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.LeftGondola = true;
            book.ApplyRaid(died);
            Assert.AreEqual(1, book.Progress(q, 2), "the dead do not ride");
        }

        [Test]
        public void Quarry_RidingTheRopeway_AndCountingTheOpenWays()
        {
            QuestObjective shoot = O("KILL");
            shoot.cond.Add("on_ropeway");
            QuestObjective ride = O("VISIT");
            ride.place = "yard";
            ride.cond.Add("on_ropeway");
            QuestObjective listen = O("VISIT");
            listen.place = "yard";
            listen.cond.Add("blasts:2");
            QuestObjective leave = O("EXTRACT", 2);
            leave.cond.Add("blasts:4");
            QuestDef q = Quest("Q1", shoot, ride, listen, leave);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport onFoot = Raid(true);
            onFoot.Kills.Add(Kill());
            onFoot.Visited.Add(new SpotRecord { Place = "yard", Blasts = 1 });
            onFoot.Blasts = 3;
            book.ApplyRaid(onFoot);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport aboard = Raid(true);
            KillRecord k = Kill();
            k.OnRopeway = true;
            aboard.Kills.Add(k);
            aboard.Visited.Add(new SpotRecord { Place = "yard", OnRopeway = true, Blasts = 3 });
            aboard.Blasts = 4;
            Assert.AreEqual(1, book.Preview(q, aboard.Copy())[3], "the copy for the HUD keeps the open ways");
            book.ApplyRaid(aboard);
            for (int i = 0; i < 4; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.Blasts = 4;
            book.ApplyRaid(died);
            Assert.AreEqual(1, book.Progress(q, 3), "only the living count their ways");
        }

        [Test]
        public void OldTown_RoofsStrokesAndTheLastTram_CountAtTheRightMoment()
        {
            QuestObjective shoot = O("KILL");
            shoot.cond.Add("on_roof");
            QuestObjective loud = O("KILL");
            loud.cond.Add("bell_rings");
            QuestObjective shout = O("VISIT");
            shout.place = "yard";
            shout.cond.Add("bell_rings");
            QuestObjective attic = O("SEARCH");
            attic.cond.Add("on_roof");
            QuestObjective late = O("EXTRACT", 2);
            late.cond.Add("bells:3");
            QuestObjective ride = O("EXTRACT", 2);
            ride.cond.Add("rode_tram");
            QuestDef q = Quest("Q1", shoot, loud, shout, attic, late, ride);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport quiet = Raid(true);
            quiet.Kills.Add(Kill());
            quiet.Visited.Add(new SpotRecord { Place = "yard", Bells = 2 });
            quiet.Opened.Add(new OpenRecord { Kind = "supply_crate" });
            quiet.Bells = 2;
            book.ApplyRaid(quiet);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport good = Raid(true);
            KillRecord k = Kill();
            k.OnRoof = true;
            good.Kills.Add(k);
            k.OnRoof = false;
            k.BellRings = true;
            good.Kills.Add(k);
            good.Visited.Add(new SpotRecord { Place = "yard", BellRings = true, Bells = 1 });
            good.Opened.Add(new OpenRecord { Kind = "supply_crate", OnRoof = true });
            good.Bells = 3;
            good.RodeTram = true;
            List<int> live = book.Preview(q, good.Copy());
            Assert.AreEqual(1, live[4], "the copy for the HUD keeps the strokes");
            Assert.AreEqual(1, live[5], "and the ride");
            book.ApplyRaid(good);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.Bells = 5;
            died.RodeTram = true;
            book.ApplyRaid(died);
            Assert.AreEqual(1, book.Progress(q, 4), "only the living heard it");
            Assert.AreEqual(1, book.Progress(q, 5));
        }

        [Test]
        public void Checkpoint_StampBeltAlarmLineAndGun_CountInTheirRaid()
        {
            QuestObjective seat = O("KILL");
            seat.cond.Add("wall_gun");
            QuestDef q = Quest("Q1", seat);
            foreach (string cond in new[] { "visa", "rode_belt", "alarm", "no_alarm", "crossed_line" })
            {
                QuestObjective way = O("EXTRACT", 3);
                way.cond.Add(cond);
                q.objectives.Add(way);
            }
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            // a raid on another map: nothing of it happened, and no alarm rang where there is none
            RaidReport quiet = Raid(true);
            quiet.Kills.Add(Kill());
            book.ApplyRaid(quiet);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport loud = Raid(true);
            KillRecord k = Kill();
            k.WallGun = true;
            loud.Kills.Add(k);
            loud.Visa = loud.RodeBelt = loud.Alarm = loud.CrossedLine = true;
            List<int> live = book.Preview(q, loud.Copy());
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 0, 1 }, live, "the copy for the HUD keeps all of it");
            book.ApplyRaid(loud);
            RaidReport calm = Raid(true);
            calm.NoAlarm = true;
            book.ApplyRaid(calm);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.Visa = died.RodeBelt = died.Alarm = died.CrossedLine = died.NoAlarm = true;
            book.ApplyRaid(died);
            for (int i = 1; i < 6; i++)
                Assert.AreEqual(1, book.Progress(q, i), "only who comes home crossed the border: " + i);
        }

        [Test]
        public void Harbor_BoatGunsWaterNetTankLampAndLandings_CountInTheirRaid()
        {
            QuestObjective With(string kind, int count, params string[] conds)
            {
                QuestObjective o = O(kind, count);
                o.cond.AddRange(conds);
                return o;
            }
            QuestDef q = Quest("Q1", With("KILL", 1, "on_boat"), With("KILL", 1, "harpoon"), With("KILL", 1, "drowned"), With("KILL", 1, "fish_net"),
                With("EXTRACT", 1, "tank_burst"), With("EXTRACT", 1, "lamp_lit"), With("EXTRACT", 1, "landed:market", "landed:barge"));
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport plain = Raid(true);
            plain.Kills.Add(Kill());
            plain.Landed.Add("market");
            book.ApplyRaid(plain);
            for (int i = 0; i < 7; i++)
                Assert.AreEqual(0, book.Progress(q, i), "objective " + i);

            RaidReport died = Raid(false);
            died.TankBurst = died.LampLit = true;
            died.Landed.AddRange(new[] { "market", "barge" });
            book.ApplyRaid(died);
            for (int i = 4; i < 7; i++)
                Assert.AreEqual(0, book.Progress(q, i), "only who comes home: " + i);

            RaidReport wet = Raid(true);
            for (int i = 0; i < 4; i++)
            {
                KillRecord k = Kill();
                k.OnBoat = i == 0;
                k.Harpoon = i == 1;
                k.Drowned = i == 2;
                k.FishNet = i == 3;
                wet.Kills.Add(k);
            }
            wet.TankBurst = wet.LampLit = true;
            wet.Landed.AddRange(new[] { "barge", "market" });
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1, 1, 1 }, book.Preview(q, wet.Copy()), "the copy for the HUD keeps all of it");
            book.ApplyRaid(wet);
            for (int i = 0; i < 7; i++)
                Assert.AreEqual(1, book.Progress(q, i), "objective " + i);
        }

        [Test]
        public void Harbor_AVisitInTheBoat_CountsOnlyThere()
        {
            QuestObjective sit = O("VISIT");
            sit.place = "yard";
            sit.cond.Add("on_boat");
            QuestDef q = Quest("Q1", sit);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            RaidReport ashore = Raid(true);
            ashore.Visited.Add(new SpotRecord { Place = "yard" });
            book.ApplyRaid(ashore);
            Assert.AreEqual(0, book.Progress(q, 0));
            RaidReport afloat = Raid(true);
            afloat.Visited.Add(new SpotRecord { Place = "yard", OnBoat = true });
            book.ApplyRaid(afloat);
            Assert.AreEqual(1, book.Progress(q, 0));
        }

        [Test]
        public void Validator_KnowsOnlyTheLandingsOfTheHarbor()
        {
            QuestObjective fine = O("EXTRACT");
            fine.cond.Add("landed:barge");
            Assert.IsEmpty(QuestPack.Validate(Pack(Quest("Q1", fine))));
            foreach (string wrong in new[] { "landed:", "landed:moon" })
            {
                QuestObjective o = O("EXTRACT");
                o.cond.Add(wrong);
                StringAssert.Contains("unknown condition", string.Join("\n", QuestPack.Validate(Pack(Quest("Q1", o)))), wrong);
            }
            foreach (string cond in new[] { "tank_burst", "lamp_lit", "landed:barge" })
            {
                Assert.IsTrue(QuestKinds.Heeds("EXTRACT", cond), cond);
                Assert.IsFalse(QuestKinds.Heeds("KILL", cond), cond);
            }
            foreach (string cond in new[] { "harpoon", "drowned", "fish_net" })
            {
                Assert.IsTrue(QuestKinds.Heeds("KILL", cond), cond);
                Assert.IsFalse(QuestKinds.Heeds("BOSS", cond), cond);
                Assert.IsFalse(QuestKinds.Heeds("EXTRACT", cond), cond);
            }
            Assert.IsTrue(QuestKinds.Heeds("VISIT", "on_boat"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "on_boat"));
        }

        [Test]
        public void Search_InAnyOfSeveralPlaces()
        {
            QuestObjective cache = O("SEARCH", 3);
            cache.places.Add("yard");
            cache.places.Add("nest");
            QuestDef q = Quest("Q1", cache);
            QuestPack pack = Pack(q);
            pack.places.Add(new QuestPlace { id = "nest", map = "valeria", x = -200f, z = 0f, r = 3f });
            QuestPlace yard = pack.Place("yard");
            QuestBook book = Book(pack);
            book.Accept("Q1");
            RaidReport r = Raid(true);
            r.Opened.Add(new OpenRecord { Kind = "supply_crate", X = yard.x, Z = yard.z });
            r.Opened.Add(new OpenRecord { Kind = "supply_crate", X = -199f, Z = 1f });
            r.Opened.Add(new OpenRecord { Kind = "supply_crate", X = -150f, Z = 0f });
            book.ApplyRaid(r);
            Assert.AreEqual(2, book.Progress(q, 0), "one in each place, the third lies nowhere near");
        }

        [Test]
        public void Extract_AtACertainExit()
        {
            QuestObjective home = O("EXTRACT");
            home.place = "yard";
            QuestDef q = Quest("Q1", home);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            book.ApplyRaid(Raid(true));
            Assert.AreEqual(0, book.Progress(q, 0), "left by another exit");
            RaidReport r = Raid(true);
            r.EndX = 12f;
            r.EndZ = 9f;
            Assert.AreEqual(1, book.Preview(q, r.Copy())[0], "the copy for the HUD keeps the spot");
            book.ApplyRaid(r);
            Assert.AreEqual(1, book.Progress(q, 0));
        }

        [Test]
        public void Visible_SortsByChapter_WhateverFileAQuestComesFrom()
        {
            QuestDef late = Quest("Late", O("KILL"));
            late.chapter = 3;
            late.rank = 1;
            QuestBook book = Book(Pack(late, Quest("First", O("KILL")), Quest("Second", O("KILL"))));
            CollectionAssert.AreEqual(new[] { "First", "Second", "Late" }, book.Visible("weapon_dealer").Select(q => q.id).ToArray());
        }

        [Test]
        public void Validator_FindsConditionsNobodyLooksAt()
        {
            QuestObjective heal = O("HEAL");
            heal.cond.Add("wear:cigarettes");
            QuestObjective kill = O("KILL");
            kill.cond.Add("wear:no_such_vest");
            string all = string.Join("\n", QuestPack.Validate(Pack(Quest("Q1", heal, kill)), new QuestChecks { ItemExists = id => id == "cigarettes" }));
            StringAssert.Contains("never looked at", all);
            StringAssert.Contains("no_such_vest", all);
            Assert.IsFalse(QuestKinds.Heeds("SEARCH", "in_wheat"), "no container stands in the crop for this");
            Assert.IsFalse(QuestKinds.Heeds("KILL", "ring_stands"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "storm"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "on_train"));
            Assert.IsFalse(QuestKinds.Heeds("KILL", "the_415"), "the 4:15 is a way out, nothing else");
            Assert.IsFalse(QuestKinds.Heeds("SEARCH", "on_sled"), "nobody opens a crate at that speed");
            Assert.IsFalse(QuestKinds.Heeds("KILL", "last_gondola"));
            Assert.IsFalse(QuestKinds.Heeds("SEARCH", "on_ropeway"));
            Assert.IsFalse(QuestKinds.Heeds("SEARCH", "blasts:2"));
            Assert.IsTrue(QuestKinds.Heeds("EXTRACT", "blasts:2"));
            Assert.IsTrue(QuestKinds.Heeds("SEARCH", "on_roof"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "on_roof"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "bell_rings"), "nobody can time that");
            Assert.IsTrue(QuestKinds.Heeds("EXTRACT", "bells:3"));
            Assert.IsFalse(QuestKinds.Heeds("KILL", "rode_tram"));
            foreach (string cond in new[] { "visa", "rode_belt", "alarm", "no_alarm", "crossed_line" })
            {
                Assert.IsTrue(QuestKinds.Heeds("EXTRACT", cond), cond);
                Assert.IsFalse(QuestKinds.Heeds("KILL", cond), cond);
                Assert.IsFalse(QuestKinds.Heeds("VISIT", cond), cond);
            }
            Assert.IsTrue(QuestKinds.Heeds("KILL", "wall_gun"));
            Assert.IsFalse(QuestKinds.Heeds("EXTRACT", "wall_gun"));
        }

        [Test]
        public void Validator_KnowsOnlyTheFourWaysOfTheQuarry()
        {
            QuestObjective fine = O("EXTRACT");
            fine.cond.Add("blasts:4");
            Assert.IsEmpty(QuestPack.Validate(Pack(Quest("Q1", fine))));
            foreach (string wrong in new[] { "blasts:0", "blasts:5", "blasts:all" })
            {
                QuestObjective o = O("EXTRACT");
                o.cond.Add(wrong);
                StringAssert.Contains("unknown condition", string.Join("\n", QuestPack.Validate(Pack(Quest("Q1", o)))), wrong);
            }
        }

        [Test]
        public void Validator_KnowsOnlyTheStrokesThatFitIntoARaid()
        {
            QuestObjective fine = O("EXTRACT");
            fine.cond.Add("bells:5");
            Assert.IsEmpty(QuestPack.Validate(Pack(Quest("Q1", fine))));
            foreach (string wrong in new[] { "bells:0", "bells:6", "bells:noon" })
            {
                QuestObjective o = O("EXTRACT");
                o.cond.Add(wrong);
                StringAssert.Contains("unknown condition", string.Join("\n", QuestPack.Validate(Pack(Quest("Q1", o)))), wrong);
            }
        }

        [Test]
        public void Texts_NameTheGearTheSupplyAndTheWeapon()
        {
            var o = new QuestObjective { kind = "KILL", count = 6, cond = new List<string> { "night", "wear:a", "wear:b", "buff:c" } };
            Assert.AreEqual("Defeat 6 enemies at night, on C, wearing A + B", QuestText.Objective(o, null, id => id.ToUpperInvariant()));
            var use = new QuestObjective { kind = "USE", item = "c", count = 2 };
            Assert.AreEqual("Use C 2 times in raids", QuestText.Objective(use, null, id => id.ToUpperInvariant()));
            var crop = new QuestObjective { kind = "KILL", count = 5, cond = new List<string> { "in_wheat", "storm" }, maps = new List<string> { "fields" } };
            Assert.AreEqual("Defeat 5 enemies in the Harvest Fields hidden in the crop, during the dust storm", QuestText.Objective(crop, null, null));
            var reaper = new QuestObjective { kind = "BOSS", target = "the_reaper", cond = new List<string> { "ring_stands" } };
            Assert.AreEqual("Defeat The Reaper before his wheat ring is gone", QuestText.Objective(reaper, null, null));
            var ride = new QuestObjective { kind = "KILL", count = 6, cond = new List<string> { "on_train" }, maps = new List<string> { "depot" } };
            Assert.AreEqual("Defeat 6 enemies in the Rail Depot while riding a moving train", QuestText.Objective(ride, null, null));
            var last = new QuestObjective { kind = "EXTRACT", count = 3, cond = new List<string> { "the_415" }, maps = new List<string> { "depot" } };
            Assert.AreEqual("Extract 3 times in the Rail Depot on the 4:15", QuestText.Objective(last, null, null));
            var boss = new QuestObjective { kind = "BOSS", target = "the_switchman", cond = new List<string> { "dist:12" } };
            Assert.AreEqual("Defeat The Switchman from 12+ m", QuestText.Objective(boss, null, null));
            var sled = new QuestObjective { kind = "KILL", count = 5, cond = new List<string> { "on_sled" }, maps = new List<string> { "forest" } };
            Assert.AreEqual("Defeat 5 enemies in Blackpine Forest while riding the sled", QuestText.Objective(sled, null, null));
            var cabin = new QuestObjective { kind = "EXTRACT", cond = new List<string> { "last_gondola" }, maps = new List<string> { "forest" } };
            Assert.AreEqual("Extract in Blackpine Forest with the gondola", QuestText.Objective(cabin, null, null));
            var poacher = new QuestObjective { kind = "BOSS", target = "the_poacher", cond = new List<string> { "night" } };
            Assert.AreEqual("Defeat The Poacher at night", QuestText.Objective(poacher, null, null));
            var bucket = new QuestObjective { kind = "KILL", count = 4, cond = new List<string> { "on_ropeway" }, maps = new List<string> { "quarry" } };
            Assert.AreEqual("Defeat 4 enemies in Kestrel Quarry while riding the ropeway", QuestText.Objective(bucket, null, null));
            var ways = new QuestObjective { kind = "EXTRACT", cond = new List<string> { "blasts:4" }, maps = new List<string> { "quarry" } };
            Assert.AreEqual("Extract in Kestrel Quarry with 4 ways blasted open", QuestText.Objective(ways, null, null));
            ways.cond[0] = "blasts:1";
            Assert.AreEqual("Extract in Kestrel Quarry with a way blasted open", QuestText.Objective(ways, null, null));
            var powderman = new QuestObjective { kind = "BOSS", target = "the_powderman", cond = new List<string> { "night" } };
            Assert.AreEqual("Defeat The Powderman at night", QuestText.Objective(powderman, null, null));
            var roof = new QuestObjective { kind = "KILL", count = 6, cond = new List<string> { "on_roof", "dist:20" }, maps = new List<string> { "oldtown" } };
            Assert.AreEqual("Defeat 6 enemies in Old Tungelheim from a roof, from 20+ m", QuestText.Objective(roof, null, null));
            var stroke = new QuestObjective { kind = "KILL", count = 5, cond = new List<string> { "bell_rings" }, maps = new List<string> { "oldtown" } };
            Assert.AreEqual("Defeat 5 enemies in Old Tungelheim while the clock strikes", QuestText.Objective(stroke, null, null));
            var hours = new QuestObjective { kind = "EXTRACT", cond = new List<string> { "bells:3" }, maps = new List<string> { "oldtown" } };
            Assert.AreEqual("Extract in Old Tungelheim after 3 strokes of the clock", QuestText.Objective(hours, null, null));
            hours.cond[0] = "bells:1";
            Assert.AreEqual("Extract in Old Tungelheim after the clock has struck", QuestText.Objective(hours, null, null));
            hours.cond[0] = "rode_tram";
            Assert.AreEqual("Extract in Old Tungelheim after a ride on the last tram", QuestText.Objective(hours, null, null));
            Assert.AreEqual("Defeat Paulingo", QuestText.Objective(new QuestObjective { kind = "BOSS", target = "paulingo" }, null, null));
            Assert.AreEqual("paulingo", QuestRaidDirector.BossId("Paulingo"));
            Assert.AreEqual("Defeat The Bullnuss", QuestText.Objective(new QuestObjective { kind = "BOSS", target = "the_bullnuss" }, null, null));
            var seat = new QuestObjective { kind = "KILL", count = 5, cond = new List<string> { "wall_gun" }, maps = new List<string> { "checkpoint" } };
            Assert.AreEqual("Defeat 5 enemies in Checkpoint Zero with a heavy gun on the wall", QuestText.Objective(seat, null, null));
            var border = new QuestObjective { kind = "EXTRACT", cond = new List<string> { "visa" }, maps = new List<string> { "checkpoint" } };
            foreach (var (cond, text) in new[] { ("visa", "with a stamped visa"), ("rode_belt", "after a ride on the luggage belt"), ("alarm", "after an alarm"),
                                                 ("no_alarm", "without an alarm"), ("crossed_line", "after crossing the white line") })
            {
                border.cond[0] = cond;
                Assert.AreEqual("Extract in Checkpoint Zero " + text, QuestText.Objective(border, null, null));
            }
            Assert.AreEqual("Defeat The Dschungelmungel", QuestText.Objective(new QuestObjective { kind = "BOSS", target = "the_dschungelmungel" }, null, null));
            Assert.AreEqual("the_dschungelmungel", QuestRaidDirector.BossId("The Dschungelmungel"));
            var wet = new QuestObjective { kind = "KILL", count = 5, cond = new List<string> { "on_boat" }, maps = new List<string> { "harbor" } };
            foreach (var (cond, text) in new[] { ("on_boat", "from a boat"), ("harpoon", "with a harpoon gun"), ("drowned", "by washing them into the harbor"), ("fish_net", "with a net full of fish") })
            {
                wet.cond[0] = cond;
                Assert.AreEqual("Defeat 5 enemies in Rust Harbor " + text, QuestText.Objective(wet, null, null));
            }
            var port = new QuestObjective { kind = "EXTRACT", cond = new List<string> { "lamp_lit" }, maps = new List<string> { "harbor" } };
            foreach (var (cond, text) in new[] { ("lamp_lit", "with the lighthouse lit"), ("tank_burst", "after breaking the great tank"), ("landed:market", "after landing the boat at the fish market") })
            {
                port.cond[0] = cond;
                Assert.AreEqual("Extract in Rust Harbor " + text, QuestText.Objective(port, null, null));
            }
            var raids = new QuestObjective { kind = "RAIDS", count = 4, min_kills = 8, target = "raider" };
            Assert.AreEqual("Extract 4 raids with 8+ raiders down each", QuestText.Objective(raids, null, null));
        }

        [Test]
        public void Fetch_CountsOnlyWhenBroughtOut_AndTheTurnInTakesTheItem()
        {
            QuestObjective o = O("FETCH");
            o.item = "q_crate";
            o.places.Add("yard");
            o.maps.Add("valeria");
            QuestDef q = Quest("Q1", o);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport died = Raid(false);
            died.Brought["q_crate"] = 1;
            book.ApplyRaid(died);
            Assert.AreEqual(QuestStatus.Active, book.Status(q));

            RaidReport home = Raid(true);
            home.Brought["q_crate"] = 1;
            world.Storage["q_crate"] = 1;
            book.ApplyRaid(home);
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));
            Assert.AreEqual(0, world.Stored("q_crate"), "the quest item goes to the trader");
            Assert.AreEqual(50, world.Coins);
            Assert.AreEqual(100, world.Xp, "XP tier M");
            CollectionAssert.Contains(emitted, "quest_done");
            Assert.AreEqual(QuestStatus.Done, book.Status(q));
        }

        [Test]
        public void HandIn_ReadsTheStorageLive_AndTakesTheGoodsOnTheTurnIn()
        {
            QuestObjective o = O("HANDIN", 2);
            o.item = "cigarettes";
            QuestDef q = Quest("Q1", o);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            world.Storage["cigarettes"] = 1;
            Assert.AreEqual(QuestStatus.Active, book.Status(q));
            Assert.AreEqual(QuestResult.NotDone, book.Claim("Q1"));
            world.Storage["cigarettes"] = 3;
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));
            Assert.AreEqual(1, world.Stored("cigarettes"));
            CollectionAssert.Contains(world.HandIns, "cigarettes x2", "the progress bus hears the hand-in");
        }

        [Test]
        public void Streak_GrowsWithGoodRaids_AndADeathBreaksIt()
        {
            QuestObjective o = O("STREAK", 3);
            o.maps.Add("suburbs");
            o.min_kills = 1;
            QuestDef q = Quest("Q1", o);
            QuestBook book = Book(Pack(q));
            world.Level = 4; // the suburbs are open
            book.Accept("Q1");

            RaidReport good = Raid(true, "suburbs");
            good.Kills.Add(Kill());
            book.ApplyRaid(good);
            book.ApplyRaid(good);
            Assert.AreEqual(2, book.Progress(q, 0));
            book.ApplyRaid(Raid(true, "suburbs"));
            Assert.AreEqual(2, book.Progress(q, 0), "a raid without a kill does not count, but does not break it");
            book.ApplyRaid(Raid(false, "valeria"));
            Assert.AreEqual(0, book.Progress(q, 0), "a death breaks the series");
        }

        [Test]
        public void OneRaid_WithATimeLimit_CountsAllOrNothing()
        {
            QuestObjective a = O("VISIT");
            a.place = "yard";
            QuestObjective b = O("SEARCH", 2);
            QuestDef q = Quest("Q1", a, b);
            q.one_raid = true;
            q.raid_minutes = 2;
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport half = Raid(true);
            half.Visited.Add(new SpotRecord { Place = "yard", Time = 30f });
            half.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 40f });
            book.ApplyRaid(half);
            Assert.AreEqual(0, book.Progress(q, 0), "one container short: nothing counts");

            RaidReport late = Raid(true);
            late.Visited.Add(new SpotRecord { Place = "yard", Time = 30f });
            late.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 40f });
            late.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 200f });
            book.ApplyRaid(late);
            Assert.AreEqual(QuestStatus.Active, book.Status(q), "the second container came after the time limit");

            RaidReport fast = Raid(true);
            fast.Visited.Add(new SpotRecord { Place = "yard", Time = 30f });
            fast.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 40f });
            fast.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 50f });
            book.ApplyRaid(fast);
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
        }

        [Test]
        public void Visit_NeedsTheExtraction_PlaceCountsAtOnce_SearchFiltersBodies()
        {
            QuestObjective visit = O("VISIT");
            visit.place = "yard";
            QuestObjective place = O("PLACE", 3);
            place.item = "frag_grenade";
            place.place = "yard";
            QuestObjective bodies = O("SEARCH", 1);
            bodies.container = "body";
            QuestDef q = Quest("Q1", visit, place, bodies);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");

            RaidReport r = Raid(false);
            r.Visited.Add(new SpotRecord { Place = "yard", Time = 5f });
            r.Placed.Add(new SpotRecord { Place = "yard", Quest = "Q1", Objective = 1, Count = 3, Time = 6f });
            r.Opened.Add(new OpenRecord { Kind = "Container_Toolbox", Time = 7f });
            book.ApplyRaid(r);
            Assert.AreEqual(0, book.Progress(q, 0), "died: the visit does not count");
            Assert.AreEqual(3, book.Progress(q, 1), "put down is put down");
            Assert.AreEqual(0, book.Progress(q, 2), "a crate is no body");
        }

        // Two quests at one place: three seconds for the one are not half a minute for the other.
        [Test]
        public void Visit_CountsOnlyForTheQuestThatWasHeld()
        {
            QuestObjective brief = O("VISIT"), longer = O("VISIT");
            brief.place = longer.place = "yard";
            brief.hold = 3f;
            longer.hold = 30f;
            QuestDef a = Quest("A", brief), b = Quest("B", longer);
            QuestBook book = Book(Pack(a, b));
            book.Accept("A");
            book.Accept("B");
            RaidReport raid = Raid(true);
            raid.Visited.Add(new SpotRecord { Place = "yard", Quest = "A", Objective = 0, Time = 20f });
            book.ApplyRaid(raid);
            Assert.AreEqual(QuestStatus.Ready, book.Status(a));
            Assert.AreEqual(QuestStatus.Active, book.Status(b));
        }

        [Test]
        public void TurnIn_KeepsThePlayersOwnGoods_AndThrowsAwayOnlyQuestItems()
        {
            QuestObjective goods = O("PLACE", 2), crate = O("PLACE");
            goods.place = crate.place = "yard";
            goods.item = "frag_grenade";
            crate.item = "q_crate";
            QuestDef q = Quest("Q1", goods, crate);
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            world.Storage["frag_grenade"] = 7;
            world.Storage["q_crate"] = 1;
            RaidReport raid = Raid(true);
            raid.Placed.Add(new SpotRecord { Place = "yard", Quest = "Q1", Objective = 0, Count = 2 });
            raid.Placed.Add(new SpotRecord { Place = "yard", Quest = "Q1", Objective = 1, Count = 1 });
            book.ApplyRaid(raid);
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));
            Assert.AreEqual(7, world.Stored("frag_grenade"), "the other grenades belong to the player");
            Assert.AreEqual(0, world.Stored("q_crate"), "a spare quest item is of no use to anybody");
        }

        [Test]
        public void CarriedIn_OnlyWhatIsFoundInTheRaidCounts()
        {
            var home = new CarriedIn();
            Assert.AreEqual(1, home.Found("q_tag", 1), "nothing brought along");
            home.Add("q_tag", 1);
            Assert.AreEqual(0, home.Found("q_tag", 1), "the piece from the last raid");
            Assert.AreEqual(2, home.Found("q_tag", 3));
            Assert.AreEqual(0, home.Found("q_tag", 0), "lost on the way");
            home.Placed("q_tag", 1);
            Assert.AreEqual(1, home.Found("q_tag", 1), "the old one lies at its place, this one is new");
        }

        [Test]
        public void ARaidTheAppWasClosedIn_BreaksTheSeries_AndNothingElse()
        {
            QuestDef series = Quest("S", O("STREAK", 3)), kills = Quest("K", O("KILL", 5));
            QuestBook book = Book(Pack(series, kills));
            book.Accept("S");
            book.Accept("K");
            RaidReport good = Raid(true);
            good.Kills.Add(Kill());
            book.ApplyRaid(good);
            Assert.AreEqual(1, book.Progress(series, 0));

            book.Save.raidLost = true;
            book.Refresh();
            Assert.AreEqual(0, book.Progress(series, 0));
            Assert.AreEqual(1, book.Progress(kills, 0));
            book.ApplyRaid(good);
            book.Refresh();
            Assert.AreEqual(1, book.Progress(series, 0), "it breaks once, not with every look");
        }

        [Test]
        public void Preview_OfAQuestForOneRaid_ShowsWhatIsDoneSoFar()
        {
            QuestDef q = Quest("Q1", O("KILL", 3), O("SEARCH", 2));
            q.one_raid = true;
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            RaidReport raid = Raid(true);
            raid.Kills.Add(Kill());
            raid.Kills.Add(Kill());
            CollectionAssert.AreEqual(new[] { 2, 0 }, book.Preview(q, raid));
            book.ApplyRaid(raid);
            Assert.AreEqual(0, book.Progress(q, 0), "all or nothing");
        }

        [Test]
        public void Choice_AddsItsObjectivesAndReward_AndSetsItsFlag()
        {
            var q = new QuestDef { id = "Q1", giver = "weapon_dealer", chapter = 1, name = "Pick", reward = new QuestReward { coins = 10 } };
            var a = new QuestChoice { id = "A", label = "Talk", reply = "Fine.", reward = new QuestReward { crystals = 2, flags = new List<string> { "FLAG_A" } } };
            var b = new QuestChoice { id = "B", label = "Fight", reward = new QuestReward { coins = 100 } };
            b.objectives.Add(new QuestObjective { kind = "KILL", count = 2 });
            q.choices.Add(a);
            q.choices.Add(b);
            q.turnin_if.Add(new QuestLine { flag = "FLAG_A", text = "You talked." });
            QuestBook book = Book(Pack(q));

            book.Accept("Q1");
            Assert.AreEqual(QuestStatus.Active, book.Status(q), "nothing is done before the choice");
            Assert.AreEqual(QuestResult.Ok, book.Choose("Q1", "B"));
            Assert.AreEqual(QuestStatus.Active, book.Status(q));
            Assert.AreEqual(QuestResult.NotActive, book.Choose("Q1", "A"), "one choice only");
            RaidReport r = Raid(true);
            r.Kills.Add(Kill());
            r.Kills.Add(Kill());
            book.ApplyRaid(r);
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));
            Assert.AreEqual(110, world.Coins);

            var save = new SavedQuests();
            QuestBook other = Book(Pack(q), save);
            other.Accept("Q1");
            Assert.AreEqual(QuestResult.Ok, other.Choose("Q1", "A"), "an option without objectives finishes the quest");
            Assert.AreEqual(QuestStatus.Done, other.Status(q));
            Assert.IsTrue(other.HasFlag("FLAG_A"));
            Assert.AreEqual("You talked.", other.TurnInText(q));
        }

        [Test]
        public void IssuedItems_ComeOnAccept_DeliveryGoesToTheOtherTrader_LostOnesComeAgain()
        {
            QuestObjective o = O("DELIVER");
            o.item = "q_crate";
            o.to = "scrap_dealer";
            QuestDef q = Quest("Q1", o);
            q.issue.Add(new QuestItemCount { item = "q_crate", count = 1 });
            QuestBook book = Book(Pack(q));

            world.Room = 0;
            Assert.AreEqual(QuestResult.StorageFull, book.Accept("Q1"));
            Assert.AreEqual(QuestStatus.Available, book.Status(q));
            world.Room = 10;
            Assert.AreEqual(QuestResult.Ok, book.Accept("Q1"));
            Assert.AreEqual(1, world.Stored("q_crate"));

            Assert.AreEqual("weapon_dealer", book.DeliverTo(q, o), "the scrap dealer is not built: the giver takes it");
            world.Ranks["scrap_dealer"] = 1;
            Assert.AreEqual("scrap_dealer", book.DeliverTo(q, o));
            Assert.AreEqual(1, book.DeliveriesTo("scrap_dealer").Count);

            world.Storage["q_crate"] = 0;
            Assert.AreEqual(1, book.MissingIssued(q, out string item));
            Assert.AreEqual("q_crate", item);
            Assert.AreEqual(QuestResult.Ok, book.Reissue("Q1"));
            Assert.AreEqual(QuestResult.Ok, book.Deliver("Q1", 0));
            Assert.AreEqual(0, world.Stored("q_crate"));
            Assert.AreEqual(0, book.MissingIssued(q, out _), "delivered counts as used");
            Assert.AreEqual(QuestStatus.Ready, book.Status(q));
        }

        [Test]
        public void HiddenQuests_MissingMap_SecretUntilDone_AutoStoryPaysItself()
        {
            QuestDef far = Quest("FAR", O("KILL"));
            far.maps.Add("industrial");
            QuestDef secret = Quest("SEC", O("HANDIN", 2));
            secret.secret = true;
            secret.objectives[0].item = "cigarettes";
            var story = new QuestDef { id = "STORY", giver = "mara", act = 1, name = "Arrive", auto = true };
            story.objectives.Add(new QuestObjective { kind = "STATE", item = "tutorial" });
            QuestBook book = Book(Pack(far, secret, story));

            Assert.AreEqual(QuestStatus.Hidden, book.Status(far), "[IND]: the map is not in the game");
            Assert.AreEqual(QuestResult.NotAvailable, book.Accept("FAR"));
            Assert.AreEqual(0, book.Visible("weapon_dealer").Count(x => x.id == "FAR"));

            book.Refresh();
            Assert.AreEqual(QuestStatus.Hidden, book.Status(secret), "taken quietly, not shown");
            world.Storage["cigarettes"] = 2;
            Assert.AreEqual(QuestStatus.Ready, book.Status(secret), "found: it shows up, ready");

            Assert.AreEqual(QuestStatus.Active, book.Status(story));
            world.Tutorial = true;
            book.Refresh();
            Assert.AreEqual(QuestStatus.Done, book.Status(story));

            world.Maps.Add("industrial");
            Assert.AreEqual(QuestStatus.Locked, book.Status(far), "no quest on a map that is still locked");
            world.Level = 10;
            Assert.AreEqual(QuestStatus.Available, book.Status(far), "opens the day the map exists");
        }

        [Test]
        public void RewardItems_ThatDoNotExistYet_AreKeptUntilTheyDo()
        {
            QuestDef q = Quest("Q1");
            q.reward.items.Add(new QuestItemCount { item = "bp_molotov", count = 1 });
            q.reward.items.Add(new QuestItemCount { item = "medkit", count = 2 });
            q.reward.title = "Runner";
            q.reward.deals.Add(new QuestDeal { trader = "weapon_dealer", item = "ammo_pistol" });
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            Assert.AreEqual(QuestResult.Ok, book.Claim("Q1"));

            Assert.AreEqual(2, world.Stored("medkit"));
            Assert.AreEqual(1, book.Save.owed.Count);
            Assert.AreEqual("bp_molotov", book.Save.owed[0].item);
            CollectionAssert.Contains(book.Save.titles, "Runner");
            Assert.IsTrue(book.DealOpen("weapon_dealer", "ammo_pistol"));

            world.Known.Add("bp_molotov");
            book.Refresh();
            Assert.AreEqual(1, world.Stored("bp_molotov"), "the later build has the item: it is paid");
            Assert.AreEqual(0, book.Save.owed.Count);
        }

        [Test]
        public void Tracking_KeepsAtMostTwo()
        {
            QuestDef a = Quest("A", O("KILL")), b = Quest("B", O("KILL")), c = Quest("C", O("KILL"));
            c.giver = QuestKinds.Mara; // a wave of three has a step of the main story
            QuestBook book = Book(Pack(a, b, c));
            book.Accept("A");
            book.Accept("B");
            book.Accept("C");
            CollectionAssert.AreEqual(new[] { "A", "B" }, book.Save.tracked, "the first two raid quests are tracked on accept");
            book.Track("C", true);
            CollectionAssert.AreEqual(new[] { "B", "C" }, book.Save.tracked);
            Assert.AreEqual(2, book.TrackedOrRunning().Count);
        }

        [Test]
        public void TheRaidHud_ShowsOnlyQuestsOfThisMap()
        {
            QuestObjective north = O("KILL"), south = O("KILL");
            north.maps.Add("north");
            south.maps.Add("south");
            QuestBook book = Book(Pack(Quest("A", north), Quest("B", south)));
            book.Accept("A");
            book.Accept("B");
            book.Track("B", false);
            CollectionAssert.AreEqual(new[] { "A" }, book.ShownOn("north").ConvertAll(q => q.id));
            CollectionAssert.AreEqual(new[] { "B" }, book.ShownOn("south").ConvertAll(q => q.id), "not tracked, but the only one here");
            Assert.IsEmpty(book.ShownOn("east"));
        }

        [Test]
        public void Preview_ShowsTheRaidSoFar_WithoutChangingTheSave()
        {
            QuestDef q = Quest("Q1", O("KILL", 5));
            QuestBook book = Book(Pack(q));
            book.Accept("Q1");
            RaidReport live = Raid(true);
            live.Kills.Add(Kill());
            live.Kills.Add(Kill());
            Assert.AreEqual(2, book.Preview(q, live)[0]);
            Assert.AreEqual(0, book.Progress(q, 0));
        }

        // ----- save -----

        [Test]
        public void Save_RoundTrip_KeepsQuests_AndOldFilesLoadWithout()
        {
            var state = new GameState(100, 5);
            state.QuestsSave.quests.Add(new SavedQuest { id = "Q-WD-01-01", counts = new List<int> { 3, 0 } });
            state.QuestsSave.quests.Add(new SavedQuest { id = "Q-QM-03-04", state = QuestState.Done, choice = "A" });
            state.QuestsSave.flags.Add("FLAG_QM_VERGEBEN");
            state.QuestsSave.tracked.Add("Q-WD-01-01");
            state.QuestsSave.owed.Add(new SavedOwed { item = "bp_molotov", count = 1 });

            string json = JsonUtility.ToJson(state.ToSaveData());
            GameState loaded = GameState.FromSaveData(JsonUtility.FromJson<SaveData>(json), null);
            SavedQuests q = loaded.QuestsSave;
            Assert.AreEqual(2, q.quests.Count);
            Assert.AreEqual(3, q.Find("Q-WD-01-01").Count(0));
            Assert.AreEqual(QuestState.Done, q.Find("Q-QM-03-04").state);
            Assert.AreEqual("A", q.Find("Q-QM-03-04").choice);
            CollectionAssert.Contains(q.flags, "FLAG_QM_VERGEBEN");
            CollectionAssert.Contains(q.tracked, "Q-WD-01-01");
            Assert.AreEqual(1, q.owed.Count);

            // a file from before the quests: no block at all
            var old = JsonUtility.FromJson<SaveData>("{\"version\":1,\"coins\":40}");
            GameState fromOld = GameState.FromSaveData(old, null);
            Assert.AreEqual(0, fromOld.QuestsSave.quests.Count);
            Assert.IsNotNull(fromOld.QuestsSave.flags);
        }

        // ----- validator -----

        [Test]
        public void Validator_FindsBrokenQuests()
        {
            QuestDef badItem = Quest("A", O("HANDIN"));
            badItem.objectives[0].item = "no_such_thing";
            QuestDef badPlace = Quest("B", O("VISIT"));
            badPlace.objectives[0].place = "nowhere";
            QuestDef loopA = Quest("C", O("KILL"));
            loopA.after.Add("D");
            QuestDef loopB = Quest("D", O("KILL"));
            loopB.after.Add("C");
            QuestDef rich = Quest("E", O("KILL"));
            rich.reward.crystals = 200;
            QuestDef kind = Quest("F", O("DANCE"));
            QuestDef flag = Quest("G", O("KILL"));
            flag.turnin_if.Add(new QuestLine { flag = "FLAG_NOBODY", text = "?" });

            List<string> errors = QuestPack.Validate(Pack(badItem, badPlace, loopA, loopB, rich, kind, flag), new QuestChecks { ItemExists = id => id == "cigarettes" });
            string all = string.Join("\n", errors);
            StringAssert.Contains("no_such_thing", all);
            StringAssert.Contains("nowhere", all);
            StringAssert.Contains("waits for itself", all);
            StringAssert.Contains("crystals from quests", all);
            StringAssert.Contains("DANCE", all);
            StringAssert.Contains("FLAG_NOBODY", all);
        }

        // ----- the bundled content -----

        static QuestPack Bundled(out List<string> errors)
        {
            errors = new List<string>();
            var packs = new List<QuestPack>();
            foreach (string file in Directory.GetFiles(Folder, "*.json"))
            {
                QuestPack p = QuestPack.Parse(File.ReadAllText(file), errors);
                Assert.IsNotNull(p, file + ": " + string.Join("; ", errors));
                packs.Add(p);
            }
            return QuestPack.Merge(packs);
        }

        static ItemCatalog Items => Resources.Load<ItemCatalog>("ItemCatalog");

        [Test]
        public void Bundled_PassesTheValidator_AgainstTheRealCatalogAndMaps()
        {
            QuestPack pack = Bundled(out _);
            List<string> errors = QuestPack.Validate(pack, QuestRuntime.Checks(Items));
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Bundled_HasTheQuestsOfTheMasterplan()
        {
            QuestPack pack = Bundled(out _);
            int Count(string prefix) => pack.quests.Count(q => q.id.StartsWith(prefix, StringComparison.Ordinal));
            Assert.AreEqual(18 + 10 + 3 + 4 + 3 + 5 + 4 + 4 + 4 + 8 + 5 + 2, Count("Q-QM-"));
            Assert.AreEqual(20 + 12 + 3 + 3 + 3 + 8 + 5 + 5 + 6 + 7 + 6 + 2, Count("Q-WD-"));
            Assert.AreEqual(17 + 13 + 4 + 4 + 4 + 7 + 5 + 5 + 5 + 7 + 5 + 2, Count("Q-AD-"));
            Assert.AreEqual(18 + 11 + 4 + 4 + 4 + 11 + 4 + 4 + 4 + 8 + 5 + 1, Count("Q-SD-"));
            Assert.AreEqual(14 + 6 + 6 + 5 + 6 + 6 + 6 + 7 + 7 + 5, Count("Q-MAIN-"));
            Assert.AreEqual(3, Count("Q-SEC-"));

            // the first quests of the Industrial Zone (masterplan 14.2, plus Q-SD-04-03 that follows Q-SD-04-02, and the boss jobs);
            // the later chapters are checked by QuestContentTests
            bool Later(QuestDef q) => q.IsStory ? q.act >= 6 : q.chapter >= (q.giver == "weapon_dealer" ? 6 : 5);
            var industrial = pack.quests.Where(q => q.maps.Contains("industrial") && !Later(q)).Select(q => q.id).ToList();
            CollectionAssert.AreEquivalent(new[]
            {
                "Q-WD-05-01", "Q-WD-05-02", "Q-WD-05-03", "Q-SD-04-02", "Q-SD-04-03",
                "Q-MAIN-4-01", "Q-MAIN-4-02", "Q-MAIN-4-03", "Q-MAIN-5-01", "Q-MAIN-5-02",
                "Q-IND-01", "Q-IND-02", "Q-IND-03"
            }, industrial);
            Assert.IsTrue(QuestRuntime.MapAvailable("industrial"), "the map is in the game, so these quests are open");
        }

        [Test]
        public void Bundled_EveryQuestItemIsUsed_AndPlacedOnAPlayableMapOrIssued()
        {
            QuestPack pack = Bundled(out _);
            var used = new HashSet<string>();
            foreach (QuestDef q in pack.quests)
            {
                foreach (QuestItemCount give in q.issue)
                    used.Add(give.item);
                foreach (QuestObjective o in q.objectives.Concat(q.choices.SelectMany(c => c.objectives)))
                    if (o.kind == QuestKinds.Fetch)
                    {
                        used.Add(o.item);
                        foreach (string id in o.places)
                            Assert.IsNotNull(pack.Place(id), $"{q.id}: place {id}");
                        Assert.GreaterOrEqual(o.places.Count, Math.Min(o.count, 4), $"{q.id}: one place per piece");
                    }
            }
            foreach (EconomyContent.Item item in EconomyContent.QuestItems)
                Assert.IsTrue(used.Contains(item.Id), $"quest item {item.Id} is used by no quest");
            Assert.AreEqual(18 + 3 + 3 + 3 + 3 + 1 + 3 + 3 + 3 + 3, EconomyContent.QuestItems.Length);
        }

        [Test]
        public void Bundled_QuestItemsAreInTheCatalog_WithoutPrice()
        {
            ItemCatalog items = Items;
            Assert.AreEqual(8, (int)ItemCategory.Quest, "new enum values go at the end");
            foreach (EconomyContent.Item data in EconomyContent.QuestItems)
            {
                Assert.IsTrue(items.TryGet(data.Id, out ItemDefinition item), $"{data.Id} missing: run Dustline > Build Quest Items");
                Assert.AreEqual(ItemCategory.Quest, item.Category);
                Assert.AreEqual(0, item.SellValue);
                Assert.AreEqual(0, item.BuyPrice);
                Assert.IsFalse(SafeBox.Allows(item), "quest items have to be carried out");
                foreach (Dealer dealer in Dealers.All)
                    Assert.IsFalse(Dealers.Accepts(dealer, item), $"{dealer.Name} must not buy {data.Id}");
            }
        }

        [Test]
        public void Bundled_FollowsTheEconomyRules()
        {
            QuestPack pack = Bundled(out _);
            ItemCatalog items = Items;
            var config = Resources.Load<HubConfig>("HubConfig");
            int crystals = 0;
            foreach (QuestDef q in pack.quests)
            {
                crystals += q.reward.crystals + (q.choices.Count > 0 ? q.choices.Max(c => c.reward.crystals) : 0);
                if (q.IsStory)
                    continue;

                TraderStock stock = config.StockFor(q.giver);
                Assert.IsNotNull(stock, q.giver);
                Assert.LessOrEqual(q.Rank, stock.Ranks.Length, $"{q.id}: the trader has no rank {q.Rank}");

                // hand-ins never ask for what the giver sells for coins (masterplan 4.4), finales excepted
                int handIn = 0;
                bool onlyHandIns = q.objectives.Count > 0 && q.choices.Count == 0;
                foreach (QuestObjective o in q.objectives)
                {
                    if (o.kind != QuestKinds.HandIn)
                    {
                        onlyHandIns = false;
                        continue;
                    }
                    Assert.IsTrue(items.TryGet(o.item, out ItemDefinition item), o.item);
                    handIn += item.SellValue * o.count;
                    if (!q.final)
                        Assert.IsFalse(stock.Items.Contains(item) && item.BuyPrice > 0, $"{q.id}: {stock.TraderName} sells {o.item} for coins");
                }

                // coins plus the worth of the reward items at most 1.5x the goods handed in (masterplan 14.1)
                if (onlyHandIns && !q.final)
                {
                    int paid = q.reward.coins;
                    foreach (QuestItemCount r in q.reward.items)
                        paid += (items.TryGet(r.item, out ItemDefinition it) ? it.SellValue : QuestRuntime.Planned(r.item)?.sell ?? 0) * r.count;
                    Assert.LessOrEqual(paid, handIn * 1.5f, $"{q.id}: pays {paid} for goods worth {handIn}");
                }
            }
            Assert.LessOrEqual(crystals, QuestPack.CrystalCap);
        }

        [Test]
        public void Bundled_PlacesLieOnTheirMaps()
        {
            QuestPack pack = Bundled(out _);
            foreach (QuestPlace p in pack.places)
            {
                // the tram tunnel lies apart from its town
                if (p.map == "oldtown" && Dustline.Raid.OldTownPlan.InTunnel(new Vector3(p.x, 0f, p.z)))
                {
                    Assert.IsTrue(Dustline.Raid.OldTownPlan.Tunnel.Contains(new Vector2(p.x, p.z)), p.id);
                    continue;
                }
                if (p.map == "checkpoint")
                {
                    Assert.IsTrue(Dustline.Raid.CheckpointPlan.InMap(p.x, p.z), p.id);
                    continue;
                }
                if (p.map == "mine")
                {
                    Assert.IsTrue(Dustline.Raid.MinePlan.IsOpen(p.x, p.z, 1f), p.id);
                    continue;
                }
                float half = p.map == "valeria" ? 56f : p.map == "suburbs" ? 80f
                    : p.map == "fields" ? Dustline.Raid.HarvestLayout.Half
                    : p.map == "depot" ? Dustline.Raid.DepotPlan.Half
                    : p.map == "forest" ? Dustline.Raid.ForestPlan.Half
                    : p.map == "oldtown" ? Dustline.Raid.OldTownPlan.Half : Dustline.Raid.IndustrialLayout.Half;
                Assert.LessOrEqual(Mathf.Abs(p.x), half, p.id);
                Assert.LessOrEqual(Mathf.Abs(p.z), half, p.id);
            }
            // a quest item should end up in a container: at least one closed container lies near each place it uses
            foreach (QuestDef q in pack.quests)
                foreach (QuestObjective o in q.objectives.Where(o => o.kind == QuestKinds.Fetch))
                    foreach (string id in o.places)
                    {
                        QuestPlace place = pack.Place(id);
                        IEnumerable<Vector2> spots = place.map == "valeria"
                            ? Dustline.Raid.ValeriaLayout.Containers.Select(c => new Vector2(c.X, c.Z))
                            : place.map == "suburbs"
                                ? Dustline.Raid.SuburbsLayout.Containers.Select(c => new Vector2(c.X, c.Z))
                                : place.map == "fields" ? QuestContentTests.FieldsContainers().Select(c => c.at)
                                : place.map == "depot" ? QuestContentTests.DepotContainers().Select(c => c.at)
                                : place.map == "forest" ? QuestContentTests.ForestContainers().Select(c => c.at)
                                : place.map == "quarry" ? QuestContentTests.QuarryContainers().Select(c => c.at)
                                : place.map == "mine" ? QuestContentTests.MineContainers().Select(c => c.at)
                                : place.map == "harbor" ? Dustline.Raid.HarborLayout.Containers.Where(c => c.Level == place.floor && c.Variant == null).Select(c => new Vector2(c.X, c.Z))
                                : place.map == "checkpoint" ? Dustline.Raid.CheckpointLayout.Containers.Where(c => c.Level == place.floor && c.Variant == null).Select(c => new Vector2(c.X, c.Z))
                                : place.map == "oldtown" ? Dustline.Raid.OldTownLayout.Containers.Where(c => c.Level == place.floor && c.Variant == null).Select(c => new Vector2(c.X, c.Z))
                                : Dustline.Raid.IndustrialLayout.Containers.Where(c => c.Floor == place.floor && string.IsNullOrEmpty(c.Variant)).Select(c => c.At);
                        Assert.IsTrue(spots.Any(s => Vector2.Distance(s, new Vector2(place.x, place.z)) < 9f),
                            $"{q.id}: no container near {id}");
                    }
        }

        [Test]
        public void NextGoal_PointsAtAFinishedQuestFirst()
        {
            QuestObjective o = O("HANDIN");
            o.item = "cigarettes";
            QuestDef q = Quest("Q1", o);
            QuestBook book = Book(Pack(q));
            var state = new GameState(0, 0);

            Progression.Goal fresh = Progression.NextGoal.Pick(state, null, null, null, _ => false, book);
            Assert.AreEqual(Progression.GoalTarget.Quests, fresh.Target);
            StringAssert.Contains("New quest", fresh.Text);
            Assert.AreEqual("Q1", fresh.Id, "the goal opens the journal at the quest");
            Assert.IsTrue(fresh.Fresh);
            book.MarkSeen(new[] { q });
            Assert.IsFalse(Progression.NextGoal.Pick(state, null, null, null, _ => false, book).Fresh, "looked at: no more NEW");

            book.Accept("Q1");
            world.Storage["cigarettes"] = 1;
            Progression.Goal ready = Progression.NextGoal.Pick(state, null, null, null, _ => false, book);
            StringAssert.Contains("Turn in", ready.Text);
            Assert.AreEqual("Q1", ready.Id);
            Assert.IsTrue(ready.Fresh);
        }

        // ----- journal -----

        [Test]
        public void Journal_NewQuestsCountUntilLookedAt_ReadyOnesUntilTurnedIn()
        {
            QuestObjective o = O("HANDIN");
            o.item = "cigarettes";
            QuestDef a = Quest("Q1", o);
            QuestDef b = Quest("Q2", O("KILL", 2));
            int saved = 0;
            var save = new SavedQuests();
            var book = new QuestBook(Pack(a, b), save, world, () => saved++);

            Assert.AreEqual(2, book.Waiting());
            Assert.IsTrue(book.IsNew(a));
            Assert.IsTrue(book.MarkSeen(new[] { a, b }));
            Assert.AreEqual(1, saved, "seen is kept in the save");
            Assert.IsFalse(book.MarkSeen(new[] { a, b }), "nothing new the second time");
            Assert.AreEqual(1, saved);
            Assert.AreEqual(0, book.Waiting());

            book.Accept("Q1");
            Assert.IsFalse(book.IsNew(a), "running quests are never new");
            world.Storage["cigarettes"] = 1;
            Assert.AreEqual(1, book.Waiting(), "a quest to turn in waits");
            book.Claim("Q1");
            Assert.AreEqual(0, book.Waiting());
        }

        [Test]
        public void Journal_ListsEveryGiver_TheMainStoryFirst()
        {
            QuestDef weapon = Quest("W1", O("KILL"));
            QuestDef quarter = Quest("QM1", O("KILL"));
            quarter.giver = "quartermaster";
            QuestDef story = Quest("M1", O("KILL"));
            story.giver = QuestKinds.Mara;
            story.chapter = 0;
            story.act = 1;
            world.Ranks["quartermaster"] = 1;
            QuestBook book = Book(Pack(weapon, quarter, story));

            CollectionAssert.AreEqual(new[] { "M1", "QM1", "W1" }, book.Journal(QuestStatus.Available).Select(q => q.id).ToArray());
            book.Accept("W1");
            CollectionAssert.AreEqual(new[] { "W1" }, book.Journal(QuestStatus.Active).Select(q => q.id).ToArray());
            CollectionAssert.AreEqual(new[] { "M1", "QM1" }, book.Journal(QuestStatus.Available).Select(q => q.id).ToArray());
        }

        [Test]
        public void Abandon_ResetsTheQuest_AndTakesBackWhatWasHandedOut()
        {
            QuestDef q = Quest("Q1", O("KILL", 3));
            q.issue.Add(new QuestItemCount { item = "q_crate", count = 1 });
            QuestBook book = Book(Pack(q));

            Assert.AreEqual(QuestResult.NotActive, book.Abandon("Q1"), "nothing to give up yet");
            book.Accept("Q1");
            Assert.AreEqual(1, world.Stored("q_crate"));
            book.ApplyRaid(new RaidReport { Map = "valeria", Extracted = true, Seconds = 300f, Kills = { Kill(), Kill() } });
            Assert.AreEqual(2, book.Progress(q, 0));
            book.Track("Q1", true);

            Assert.IsTrue(book.CanAbandon(q));
            Assert.AreEqual(QuestResult.Ok, book.Abandon("Q1"));
            Assert.AreEqual(QuestStatus.Available, book.Status(q));
            Assert.AreEqual(0, world.Stored("q_crate"), "the handed-out crate goes back");
            Assert.IsFalse(book.IsTracked("Q1"));

            book.Accept("Q1");
            Assert.AreEqual(0, book.Progress(q, 0), "taken again, it starts over");
            Assert.AreEqual(1, world.Stored("q_crate"), "and the crate comes once more, never twice");
        }

        [Test]
        public void Abandon_NotForTheMainStory_NorForAQuestReadyToTurnIn()
        {
            QuestDef story = Quest("M1", O("KILL"));
            story.giver = QuestKinds.Mara;
            story.act = 1;
            QuestObjective o = O("HANDIN");
            o.item = "cigarettes";
            QuestDef ready = Quest("Q1", o);
            QuestBook book = Book(Pack(story, ready));

            book.Accept("M1");
            Assert.IsFalse(book.CanAbandon(story));
            Assert.AreEqual(QuestResult.NotActive, book.Abandon("M1"));
            book.Accept("Q1");
            world.Storage["cigarettes"] = 1;
            Assert.AreEqual(QuestStatus.Ready, book.Status(ready));
            Assert.AreEqual(QuestResult.NotActive, book.Abandon("Q1"));
        }
    }
}
