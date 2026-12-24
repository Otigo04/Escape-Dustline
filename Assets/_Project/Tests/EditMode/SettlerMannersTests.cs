using Dustline.Hub;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SettlerMannersTests
    {
        [Test]
        public void Settler_StopsBeforeThePlayer_ButMayWalkAway()
        {
            Vector2 player = Vector2.zero;
            Assert.IsTrue(SettlerManners.Blocks(new Vector2(0.82f, 0f), new Vector2(0.78f, 0f), player, SettlerManners.FromPlayer));
            Assert.IsFalse(SettlerManners.Blocks(new Vector2(0.4f, 0f), new Vector2(0.45f, 0f), player, SettlerManners.FromPlayer), "out of an overlap");
            Assert.IsFalse(SettlerManners.Blocks(new Vector2(2f, 0f), new Vector2(1.9f, 0f), player, SettlerManners.FromPlayer));
        }

        [Test]
        public void Settler_StepsAside_OnlyWhenHeIsWalkedAgainst()
        {
            Vector2 settler = new Vector2(0f, 0.8f), player = Vector2.zero;
            Assert.IsTrue(SettlerManners.Pushed(settler, player, Vector2.up));
            Assert.IsFalse(SettlerManners.Pushed(settler, player, Vector2.zero), "he only stands there");
            Assert.IsFalse(SettlerManners.Pushed(settler, player, Vector2.down), "he walks away");
            Assert.IsFalse(SettlerManners.Pushed(new Vector2(0f, 2f), player, Vector2.up), "too far");
        }

        // A player walks north for four seconds, a settler stands in his line, with and without a wall beside him.
        [Test]
        public void Player_IsNeverHeldUpBySettlers()
        {
            foreach (float offset in new[] { 0f, 0.2f, -0.3f })
                foreach (float wall in new[] { 100f, 0.6f })
                {
                    Vector2 player = Vector2.zero, settler = new Vector2(offset, 3f), target = settler;
                    float pushed = 0f;
                    bool body = true;
                    const float Tick = 1f / 30f;
                    for (float t = 0f; t < 4f; t += Tick)
                    {
                        Vector2 next = player + Vector2.up * 4f * Tick;
                        // what the CharacterController does: he does not enter a body
                        if (!body || !SettlerManners.Blocks(player, next, settler, 0.68f))
                            player = next;
                        pushed = SettlerManners.Pushed(settler, player, Vector2.up) ? pushed + Tick : 0f;
                        if (pushed >= SettlerManners.Patience)
                        {
                            pushed = 0f;
                            if (!SettlerManners.Aside(settler, player, Vector2.up, p => Mathf.Abs(p.x) < wall && wall > 1f, out target))
                                body = false;
                        }
                        settler = Vector2.MoveTowards(settler, target, 1.3f * Tick);
                    }
                    Assert.Greater(player.y, 7f, $"settler {offset} beside the line, wall at {wall}");
                }
        }

        [Test]
        public void FreeSpot_FindsRoomNextToAnOccupiedOne()
        {
            var spot = new Vector2(20f, 16f);
            Assert.AreEqual(spot, SettlerManners.FreeSpot(spot, p => true));
            Vector2 found = SettlerManners.FreeSpot(spot, p => Vector2.Distance(p, spot) > 0.8f);
            Assert.That(Vector2.Distance(found, spot), Is.InRange(0.8f, 1.9f));
        }
    }
}
