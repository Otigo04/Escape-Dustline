using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Coop;
using Dustline.Loot;
using Dustline.Save;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.Tests
{
    // What goes over the line of a co-op raid, and what somebody brings home from one that broke off.
    public class CoopTests
    {
        // A line in memory: what one side sends, the test reads.
        sealed class FakeLine : ICoopLine
        {
            public readonly List<(int to, byte[] data)> Sent = new List<(int, byte[])>();
            public CoopRoster Roster { get; set; }
            public bool Closed { get; set; }
            public bool Up { get; set; } = true;
            public event Action<CoopRoster> RosterChanged;
            public event Action<int, int, byte[]> Received;
            public event Action<string> Ended;

            public void Send(int op, int to, byte[] data, int length) => Sent.Add((to, data.Take(length).ToArray()));
            public void Tick(float now) { }
            public void Leave() => Closed = true;
            public void Say(int from, byte[] data) => Received?.Invoke(from, CoopOp.Bundle, data);
            public void Seat(CoopRoster roster) { Roster = roster; RosterChanged?.Invoke(roster); }
            public void Over(string reason) { Closed = true; Ended?.Invoke(reason); }
        }

        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            CoopSession.Leave();
            foreach (Object o in created)
                Object.DestroyImmediate(o);
            created.Clear();
        }

        ItemDefinition Item(string id, EquipSlot slot = EquipSlot.None)
        {
            ItemDefinition item = slot == EquipSlot.None
                ? ItemDefinition.CreateRuntime(id, ItemCategory.Material, Rarity.Common, 20, id)
                : ItemDefinition.CreateRuntime(id, ItemCategory.Equipment, Rarity.Common, 1, id, equipSlot: slot);
            created.Add(item);
            return item;
        }

        [Test]
        public void Bytes_ComeOutAsTheyWentIn()
        {
            CoopWriter w = new CoopWriter().Clear().Byte(200).Bool(true).Short(40000).Int(-123456).Float(1.25f).Place(new Vector3(-54.3f, 1.08f, 60.7f))
                .Unit(new Vector3(0.6f, 0f, -0.8f)).Angle(-90f).Share(0.0001f).Text("Jäger ✓");
            var r = new CoopReader(w.Data, 0, w.Length);
            Assert.AreEqual(200, r.Byte());
            Assert.IsTrue(r.Bool());
            Assert.AreEqual(40000, r.UShort());
            Assert.AreEqual(-123456, r.Int());
            Assert.AreEqual(1.25f, r.Float());
            Assert.Less((r.Place() - new Vector3(-54.3f, 1.08f, 60.7f)).magnitude, 0.02f);
            Assert.Less((r.Unit() - new Vector3(0.6f, 0f, -0.8f)).magnitude, 0.001f);
            Assert.AreEqual(270f, r.Angle(), 0.01f);
            // a little life is never shown as none
            Assert.Greater(r.Share(), 0f);
            Assert.AreEqual("Jäger ✓", r.Text());
            Assert.AreEqual(0, r.Left);
            Assert.Throws<FormatException>(() => r.Byte());
        }

        [Test]
        public void Outbox_KeepsTheOrder_AndTheLimitsOfTheServer()
        {
            var line = new FakeLine();
            var box = new CoopOutbox();
            var w = new CoopWriter();
            for (int i = 0; i < 3000; i++)
                box.Add(i % 500 == 0 ? 1 : CoopOp.Others, CoopKind.Hit, w.Clear().Int(i).Text(new string('x', 90)));
            for (float t = 0f; t < 0.99f; t += 0.02f)
                box.Flush(line, t);
            Assert.LessOrEqual(line.Sent.Count, 45);
            for (float t = 1f; t < 12f; t += 0.02f)
                box.Flush(line, t);
            Assert.AreEqual(0, box.Waiting);
            Assert.LessOrEqual(line.Sent.Max(s => s.data.Length), 8000);

            int next = 0;
            foreach ((int _, byte[] data) in line.Sent)
                CoopOutbox.Read(data, (kind, r) =>
                {
                    Assert.AreEqual(CoopKind.Hit, kind);
                    Assert.AreEqual(next++, r.Int());
                });
            Assert.AreEqual(3000, next);
        }

        [Test]
        public void Outbox_WaitsForTheLine()
        {
            var line = new FakeLine { Up = false };
            var box = new CoopOutbox();
            box.Add(0, CoopKind.Done, null);
            box.Flush(line, 1f);
            Assert.AreEqual(0, line.Sent.Count);
            line.Up = true;
            box.Flush(line, 2f);
            Assert.AreEqual(1, line.Sent.Count);
        }

        static CoopRoster Two(int you) => new CoopRoster { you = you, players = { new CoopSeat { slot = 0, here = true }, new CoopSeat { slot = 1, here = true }, new CoopSeat { slot = 2, here = true } } };

        // Three devices, and a line that loses every tenth message and once all of them for four seconds.
        [Test]
        public void WhatHasHappened_ArrivesOnce_AndInOrder_OverABadLine()
        {
            var dice = new System.Random(7);
            var lines = new FakeLine[3];
            var boxes = new CoopOutbox[3];
            var inboxes = new CoopInbox[3];
            var got = new List<int>[3, 3];
            var w = new CoopWriter();
            for (int i = 0; i < 3; i++)
            {
                lines[i] = new FakeLine { Roster = Two(i) };
                boxes[i] = new CoopOutbox();
                inboxes[i] = new CoopInbox();
                for (int k = 0; k < 3; k++)
                    got[i, k] = new List<int>();
            }
            float now = 0f;
            for (int step = 0; now < 40f; step++, now += 0.05f)
            {
                if (now < 15f)
                {
                    // the host tells everybody, and one guest something of their own; the guests tell the host
                    boxes[0].Add(CoopOp.Others, CoopKind.ItemGone, w.Clear().Int(step));
                    boxes[0].Add(CoopOp.Others, CoopKind.EnemyMove, w.Clear().Int(step));
                    if (step % 4 == 0)
                        boxes[0].Add(1, CoopKind.Grant, w.Clear().Int(step));
                    boxes[1].Add(0, CoopKind.Hit, w.Clear().Int(step));
                    boxes[2].Add(CoopOp.Others, CoopKind.Hit, w.Clear().Int(step));
                }
                for (int i = 0; i < 3; i++)
                {
                    inboxes[i].Tick(boxes[i], now);
                    boxes[i].Flush(lines[i], now);
                }
                for (int from = 0; from < 3; from++)
                {
                    foreach ((int to, byte[] data) in lines[from].Sent)
                        for (int k = 0; k < 3; k++)
                        {
                            if (k == from || to != CoopOp.Others && to != k || now > 6f && now < 10f || dice.Next(10) == 0)
                                continue;
                            int at = k, sender = from;
                            foreach (byte[] ready in inboxes[k].Take(from, data))
                                CoopOutbox.Read(ready, (kind, r) =>
                                {
                                    if (kind == CoopKind.Ack)
                                        boxes[at].Arrived(sender, r.Bool(), r.Int(), r.Bool(), now);
                                    else if (kind != CoopKind.EnemyMove)
                                        got[at, sender].Add(kind == CoopKind.Grant ? -r.Int() : r.Int());
                                });
                        }
                    lines[from].Sent.Clear();
                }
            }
            int[] all = Enumerable.Range(0, got[0, 1].Count).ToArray();
            Assert.Greater(all.Length, 290);
            CollectionAssert.AreEqual(all, got[0, 1], "guest 1 to the host");
            CollectionAssert.AreEqual(all, got[0, 2], "guest 2 to the host");
            CollectionAssert.AreEqual(all, got[1, 2], "guest 2 to guest 1");
            CollectionAssert.AreEqual(all, got[2, 0], "the host to guest 2");
            CollectionAssert.AreEqual(all, got[1, 0].Where(n => n >= 0).Distinct(), "the host to guest 1");
            CollectionAssert.AreEqual(all.Where(n => n % 4 == 0 && n > 0), got[1, 0].Where(n => n < 0).Select(n => -n), "only for guest 1");
            Assert.AreEqual(0, boxes.Sum(b => b.Open), "kept for nothing");
        }

        [Test]
        public void AGoodLine_SendsNothingTwice()
        {
            var line = new FakeLine { Roster = Two(0) };
            CoopOutbox box = new CoopOutbox(), back = new CoopOutbox();
            var inbox = new CoopInbox();
            var other = new FakeLine { Roster = Two(1) };
            line.Roster.players.RemoveAt(2);
            for (float now = 0f; now < 10f; now += 0.05f)
            {
                box.Add(CoopOp.Others, CoopKind.Hit, null);
                box.Flush(line, now);
                foreach ((int _, byte[] data) in line.Sent)
                    Assert.AreEqual(1, inbox.Take(0, data).Count);
                line.Sent.Clear();
                inbox.Tick(back, now);
                back.Flush(other, now);
                foreach ((int _, byte[] data) in other.Sent)
                    CoopOutbox.Read(data, (kind, r) => box.Arrived(1, r.Bool(), r.Int(), r.Bool(), now));
                other.Sent.Clear();
            }
            Assert.AreEqual(0, box.SentAgain);
            Assert.Less(box.Open, 10);
        }

        [Test]
        public void WhoeverLeaves_IsNotWaitedFor()
        {
            var line = new FakeLine { Roster = Two(0) };
            var box = new CoopOutbox();
            box.Add(CoopOp.Others, CoopKind.Hit, null);
            box.Flush(line, 0f);
            Assert.AreEqual(1, box.Open);
            line.Roster.players.RemoveRange(1, 2);
            box.Flush(line, 1f);
            Assert.AreEqual(0, box.Open);
        }

        [Test]
        public void ARaid_DoesNotBegin_WithoutALine()
        {
            var line = new FakeLine { Up = false };
            CoopSession.Enter(line);
            line.Seat(Two(0));
            Assert.IsFalse(CoopSession.Begin(Array.Find(Dustline.Raid.RaidMaps.All, m => m.Id == CoopSession.FirstMap), Dustline.Raid.RaidTime.Day, GameState.CreateNew()));
            Assert.IsFalse(CoopSession.InRaid);
        }

        [Test]
        public void Houses_StandInTheSameOrder_HoweverTheyAreFound()
        {
            var found = new List<Dustline.Raid.Houses.House>();
            foreach ((float x, float z) in new[] { (12.5f, 3f), (-40.2f, 8f), (12.5f, -9.1f), (0f, 0f), (33f, 20f) })
                found.Add(new Dustline.Raid.Houses.House { Centre = new Vector3(x, 0f, z) });
            Vector3[] once = Dustline.Raid.Houses.InOrder(new List<Dustline.Raid.Houses.House>(found)).Select(h => h.Centre).ToArray();
            found.Reverse();
            CollectionAssert.AreEqual(once, Dustline.Raid.Houses.InOrder(found).Select(h => h.Centre).ToArray());
        }

        [Test]
        public void Path_WalksSmoothly_AndDoesNotRunAway()
        {
            var path = new CoopPath();
            // 5 m a second, ten messages a second
            float now = 0f, nextPut = 0f, most = 0f;
            Vector3 before = Vector3.zero;
            for (; now < 2f; now += 1f / 60f)
            {
                if (now >= nextPut)
                {
                    path.Put(now, new Vector3(now * 5f, 0f, 0f), 90f);
                    nextPut += 0.1f;
                }
                path.Tick(now, 1f / 60f);
                most = Mathf.Max(most, (path.Place - before).magnitude);
                before = path.Place;
            }
            Assert.Less(most, 0.2f, "it jumps");
            Assert.AreEqual((now - CoopPath.Delay) * 5f, path.Place.x, 0.3f);
            Vector3 last = path.Newest;
            for (; now < 5f; now += 1f / 60f)
                path.Tick(now, 1f / 60f);
            Assert.Less((path.Place - last).magnitude, 0.01f);
        }

        [Test]
        public void AGuest_StaysAGuest_WhenTheHostIsGone()
        {
            var line = new FakeLine();
            CoopSession.Enter(line);
            line.Seat(new CoopRoster { you = 1, players = { new CoopSeat { slot = 0 }, new CoopSeat { slot = 1 } } });
            Assert.IsFalse(CoopSession.IsHost);
            line.Over("HOST_LEFT");
            Assert.IsFalse(CoopSession.InGroup);
            Assert.IsFalse(CoopSession.IsHost);
        }

        [Test]
        public void ABrokenRaid_GivesBackOnlyWhatIsStillThere()
        {
            ItemDefinition scrap = Item("scrap"), helmet = Item("helmet", EquipSlot.Head), vest = Item("vest", EquipSlot.Body);
            GameState state = GameState.CreateNew();
            state.Backpack.Add(scrap, 10);
            state.Equipment.Set(EquipSlot.Head, helmet);
            state.Equipment.Set(EquipSlot.Body, vest);

            // four given to a friend and the vest as well; the helmet is in the backpack now
            Dictionary<ItemDefinition, int> pool = CoopKeep.Pool(new[] { new ItemStack(scrap, 6), new ItemStack(helmet, 1) });
            CoopKeep.Trim(state.Backpack, pool);
            CoopKeep.TrimGear(state, pool);
            Assert.AreEqual(6, state.Backpack.CountOf(scrap));
            Assert.AreSame(helmet, state.Equipment.Get(EquipSlot.Head));
            Assert.IsNull(state.Equipment.Get(EquipSlot.Body));

            // loot that was found does not come home from it
            CoopKeep.Trim(state.Backpack, CoopKeep.Pool(new[] { new ItemStack(scrap, 50) }));
            Assert.AreEqual(6, state.Backpack.CountOf(scrap));
        }
    }
}
