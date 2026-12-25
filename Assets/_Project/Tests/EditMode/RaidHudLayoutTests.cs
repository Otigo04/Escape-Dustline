using System.Collections.Generic;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The raid HUD on the usual phone shapes: the ammunition and the heal choice cover nothing else. And the ammo numbers.
    public class RaidHudLayoutTests
    {
        // Size of the safe area in panel units. BasePanelSettings: 1660 x 934, match 0.5; margins 36 / 24 (.safe-area).
        static Vector2 Safe(float width, float height, float notch)
        {
            float scale = Mathf.Sqrt(width / 1660f * (height / 934f));
            var room = new Vector2((width - notch) / scale - 72f, height / scale - 48f);
            // the HUD is enlarged as a whole, so less of its own units fit
            return room / HudFit.ScaleFor(room.x, room.y);
        }

        // y up from the bottom edge
        static Rect Right(Vector2 safe, float right, float bottom, float width, float height) =>
            new Rect(safe.x - right - width, bottom, width, height);

        static Dictionary<string, Rect> Fixed(Vector2 safe)
        {
            var parts = new Dictionary<string, Rect>
            {
                // rings of the sticks (VirtualJoystick: radius 130, 90 from the edges)
                ["move stick"] = new Rect(90f, 90f, 260f, 260f),
                ["aim stick"] = Right(safe, 90f, 90f, 260f, 260f),
                ["dodge"] = Right(safe, RaidHudLayout.DodgeRight, RaidHudLayout.DodgeBottom, RaidHudLayout.DodgeSize, RaidHudLayout.DodgeSize),
                ["grenade"] = Right(safe, RaidHudLayout.GrenadeRight, RaidHudLayout.GrenadeBottom, RaidHudLayout.GrenadeSize, RaidHudLayout.GrenadeSize),
                ["reload"] = Right(safe, RaidHudLayout.ReloadRight, RaidHudLayout.ReloadBottom, RaidHudLayout.ReloadSize, RaidHudLayout.ReloadSize),
                ["flashlight"] = Right(safe, RaidHudLayout.FlashlightRight, RaidHudLayout.FlashlightBottom, RaidHudLayout.FlashlightSize, RaidHudLayout.FlashlightSize),
                // .hud-hp, .bag-button, the small map
                ["health"] = new Rect(0f, safe.y - 108f, 560f, 108f),
                ["backpack"] = Right(safe, 0f, safe.y - 132f, 132f, 132f),
                ["minimap"] = Right(safe, 150f, safe.y - 180f, 180f, 180f),
                // as long as it can get
                ["tracked items"] = Right(safe, RaidHudLayout.TrackedRight, safe.y - RaidHudLayout.TrackedTop - Dustline.Save.GameState.MaxTracked * RaidHudLayout.TrackedRow,
                    RaidHudLayout.TrackedWidth, Dustline.Save.GameState.MaxTracked * RaidHudLayout.TrackedRow),
            };
            return parts;
        }

        [Test]
        public void AmmoAndHealChoice_CoverNothing(
            [Values(2400f, 2340f, 2346f, 1920f)] float width, [Values(0f, 100f, 200f)] float notch)
        {
            Vector2 safe = Safe(width, 1080f, notch);
            Rect ammo = Right(safe, RaidHudLayout.AmmoRight, RaidHudLayout.AmmoBottom, RaidHudLayout.AmmoWidth, RaidHudLayout.AmmoHeight);
            var heal = new Rect(RaidHudLayout.HealLeft, RaidHudLayout.HealBottom - RaidHudLayout.ChipDown,
                RaidHudLayout.HealSize + RaidHudLayout.ChipOut, RaidHudLayout.HealSize + RaidHudLayout.ChipDown);
            // more kinds than the game has
            Vector2 size = RaidHudLayout.FlyoutSize(10);
            var flyout = new Rect(RaidHudLayout.HealLeft, RaidHudLayout.HealBottom + RaidHudLayout.HealSize + RaidHudLayout.FlyoutGap, size.x, size.y);

            foreach (KeyValuePair<string, Rect> part in Fixed(safe))
            {
                Assert.IsFalse(ammo.Overlaps(part.Value), "ammo over " + part.Key);
                Assert.IsFalse(heal.Overlaps(part.Value), "heal over " + part.Key);
                Assert.IsFalse(flyout.Overlaps(part.Value), "choice over " + part.Key);
            }

            Assert.IsFalse(ammo.Overlaps(heal), "ammo over heal");
            Assert.IsFalse(ammo.Overlaps(flyout), "ammo over choice");
            Assert.IsFalse(heal.Overlaps(flyout), "heal over choice");
            // .hud-extract starts 190 above the edge in the middle of the screen
            Assert.Less(ammo.yMax, 190f);
        }

        static Rect Prompt(Vector2 safe) =>
            Right(safe, RaidHudLayout.PromptRight, RaidHudLayout.PromptBottom, RaidHudLayout.PromptWidth, RaidHudLayout.PromptHeight);

        // SEARCH and the like: under the right thumb, on nothing else. 21:9 and 4:3 as well.
        [Test]
        public void Prompt_CoversNothing_AndIsInReachOfTheThumb(
            [Values(2520f, 2400f, 2340f, 1920f, 1440f)] float width, [Values(0f, 100f, 200f)] float notch)
        {
            // tablets have no notch
            if (width < 1600f)
                notch = 0f;
            Vector2 safe = Safe(width, 1080f, notch);
            Rect prompt = Prompt(safe);
            foreach (KeyValuePair<string, Rect> part in Fixed(safe))
                Assert.IsFalse(prompt.Overlaps(part.Value), "prompt over " + part.Key);
            Rect ammo = Right(safe, RaidHudLayout.AmmoRight, RaidHudLayout.AmmoBottom, RaidHudLayout.AmmoWidth, RaidHudLayout.AmmoHeight);
            var heal = new Rect(RaidHudLayout.HealLeft, RaidHudLayout.HealBottom - RaidHudLayout.ChipDown,
                RaidHudLayout.HealSize + RaidHudLayout.ChipOut, RaidHudLayout.HealSize + RaidHudLayout.ChipDown);
            Rect chip = Right(safe, RaidHudLayout.GrenadeRight - RaidHudLayout.ChipOut, RaidHudLayout.GrenadeBottom - RaidHudLayout.ChipDown,
                RaidHudLayout.ChipSize, RaidHudLayout.ChipSize);
            Assert.IsFalse(prompt.Overlaps(ammo), "prompt over ammo");
            Assert.IsFalse(prompt.Overlaps(heal), "prompt over heal");
            Assert.IsFalse(prompt.Overlaps(chip), "prompt over the grenade chip");
            // the largest stick of the settings (150 %) still leaves it free
            Assert.IsFalse(prompt.Overlaps(Right(safe, 25f, 25f, 390f, 390f)), "prompt over a large aim stick");
            Assert.GreaterOrEqual(RaidHudLayout.ExtractAbovePrompt, prompt.yMax, "the extraction bar gives way");

            // from the middle of the aim stick to the near edge of the button
            var stick = new Vector2(safe.x - 220f, 220f);
            var near = new Vector2(Mathf.Clamp(stick.x, prompt.xMin, prompt.xMax), Mathf.Clamp(stick.y, prompt.yMin, prompt.yMax));
            Assert.Less(Vector2.Distance(stick, near), 340f, "too far for the thumb");
            Assert.Less(prompt.yMax, safe.y * 0.5f, "in the lower half");
        }

        // The button of a quest action one row up, while SEARCH or a door shows below it.
        [Test]
        public void LiftedActionButton_CoversNothing(
            [Values(2520f, 2400f, 2340f, 1920f, 1440f)] float width, [Values(0f, 100f, 200f)] float notch)
        {
            if (width < 1600f)
                notch = 0f;
            Vector2 safe = Safe(width, 1080f, notch);
            Rect lifted = Right(safe, RaidHudLayout.PromptRight, RaidHudLayout.ActionLifted, RaidHudLayout.ActionWidth, RaidHudLayout.ActionHeight);
            Assert.IsFalse(lifted.Overlaps(Prompt(safe)), "over SEARCH");
            foreach (KeyValuePair<string, Rect> part in Fixed(safe))
                Assert.IsFalse(lifted.Overlaps(part.Value), "over " + part.Key);
            Assert.GreaterOrEqual(RaidHudLayout.ExtractAboveAction, lifted.yMax, "the extraction bar gives way");
            Assert.GreaterOrEqual(RaidHudLayout.ExtractAboveSoleAction, RaidHudLayout.PromptBottom + RaidHudLayout.ActionHeight, "also over the button alone");
        }

        // The result of a raid: title, all three rows of loot and the buttons fit into the smallest room.
        [Test]
        public void Result_FitsWithItsButtons()
        {
            float middle = HudFit.MinHeight - RaidResultShow.HeadHeight - RaidResultShow.FootHeight - 2f * RaidResultShow.Gap;
            Assert.GreaterOrEqual(middle, RaidResultShow.Rows * (RaidResultShow.TileSize + RaidResultShow.TileGap));
            // the numbers next to the loot keep their room, on a square tablet too
            Assert.GreaterOrEqual(1290f - RaidResultShow.LootWidth - ScrollLook.Gutter - 32f, 560f);
        }

        // the smallest room the HUD is laid out for: nothing fixed lies on anything else
        [Test]
        public void FixedParts_CoverEachOtherNowhere_OnTheSmallestRoom()
        {
            var parts = new List<KeyValuePair<string, Rect>>(Fixed(new Vector2(HudFit.MinWidth, HudFit.MinHeight)));
            for (int i = 0; i < parts.Count; i++)
                for (int j = 0; j < i; j++)
                    Assert.IsFalse(parts[i].Value.Overlaps(parts[j].Value), parts[i].Key + " over " + parts[j].Key);
        }

        [Test]
        public void Scale_GrowsWithTheRoom_WithinItsLimits()
        {
            Assert.AreEqual(1f, HudFit.ScaleFor(1200f, 800f));
            Assert.AreEqual(HudFit.MaxScale, HudFit.ScaleFor(3000f, 2000f));
            // iPhone 17 Pro Max in landscape
            Assert.That(HudFit.ScaleFor(1584f, 776f), Is.InRange(1.1f, HudFit.MaxScale));
        }

        [Test]
        public void Buffs_CoverNothing([Values(2400f, 2340f, 2346f, 1920f)] float width, [Values(0f, 100f, 200f)] float notch)
        {
            Vector2 safe = Safe(width, 1080f, notch);
            var buffs = new Rect(RaidHudLayout.BuffLeft, safe.y - RaidHudLayout.BuffTop - RaidHudLayout.BuffHeight,
                RaidHudLayout.BuffWidth, RaidHudLayout.BuffHeight);
            foreach (KeyValuePair<string, Rect> part in Fixed(safe))
                Assert.IsFalse(buffs.Overlaps(part.Value), "buffs over " + part.Key);
            // .hud-boss: name and bar end above it
            Assert.GreaterOrEqual(RaidHudLayout.BuffTop, 58f);
        }

        [Test]
        public void GrenadeChoice_CoversNoOtherButton(
            [Values(2400f, 2340f, 2346f, 1920f)] float width, [Values(0f, 100f, 200f)] float notch)
        {
            Vector2 safe = Safe(width, 1080f, notch);
            Vector2 size = RaidHudLayout.FlyoutSize(3 + Dustline.Economy.GadgetPlan.Throwables.Length);
            Rect flyout = Right(safe, RaidHudLayout.GrenadeFlyoutRight, RaidHudLayout.GrenadeBottom, size.x, size.y);
            Rect chip = Right(safe, RaidHudLayout.GrenadeRight - RaidHudLayout.ChipOut, RaidHudLayout.GrenadeBottom - RaidHudLayout.ChipDown,
                RaidHudLayout.ChipSize, RaidHudLayout.ChipSize);
            foreach (KeyValuePair<string, Rect> part in Fixed(safe))
            {
                Assert.IsFalse(flyout.Overlaps(part.Value), "choice over " + part.Key);
                if (part.Key != "grenade")
                    Assert.IsFalse(chip.Overlaps(part.Value), "chip over " + part.Key);
            }

            Rect ammo = Right(safe, RaidHudLayout.AmmoRight, RaidHudLayout.AmmoBottom, RaidHudLayout.AmmoWidth, RaidHudLayout.AmmoHeight);
            Assert.IsFalse(flyout.Overlaps(ammo), "choice over ammo");
        }

        [Test]
        public void ChoiceEntries_StackUpwards_WithoutOverlap()
        {
            for (int count = 1; count <= 10; count++)
            {
                Vector2 size = RaidHudLayout.FlyoutSize(count);
                Assert.AreEqual(size.y, RaidHudLayout.Entry(0, count).yMax, 0.01f, "the first lies at the button");
                for (int i = 0; i < count; i++)
                {
                    Rect a = RaidHudLayout.Entry(i, count);
                    Assert.GreaterOrEqual(a.yMin, 0f);
                    Assert.LessOrEqual(a.xMax, size.x + 0.01f);
                    for (int j = 0; j < i; j++)
                        Assert.IsFalse(a.Overlaps(RaidHudLayout.Entry(j, count)));
                }
            }
        }

        [Test]
        public void AmmoState()
        {
            Assert.AreEqual(AmmoDisplay.State.Normal, AmmoDisplay.StateOf(12, 12, 0, false));
            Assert.AreEqual(AmmoDisplay.State.Low, AmmoDisplay.StateOf(3, 12, 40, false));
            Assert.AreEqual(AmmoDisplay.State.Normal, AmmoDisplay.StateOf(4, 12, 40, false));
            Assert.AreEqual(AmmoDisplay.State.Low, AmmoDisplay.StateOf(1, 2, 0, false));
            Assert.AreEqual(AmmoDisplay.State.Low, AmmoDisplay.StateOf(0, 12, 5, false));
            Assert.AreEqual(AmmoDisplay.State.Empty, AmmoDisplay.StateOf(0, 12, 0, false));
            Assert.AreEqual(AmmoDisplay.State.Reloading, AmmoDisplay.StateOf(0, 12, 5, true));
        }

        [Test]
        public void Cartridges_OnePerRound_OrSeveralForBigMagazines()
        {
            Assert.AreEqual(12, AmmoDisplay.PipCount(12));
            Assert.AreEqual(5, AmmoDisplay.PipsFull(5, 12));
            Assert.AreEqual(30, AmmoDisplay.PipCount(30));
            Assert.AreEqual(27, AmmoDisplay.PipCount(80));
            Assert.AreEqual(27, AmmoDisplay.PipsFull(80, 80));
            Assert.AreEqual(1, AmmoDisplay.PipsFull(1, 80), "the last round still shows");
            Assert.AreEqual(0, AmmoDisplay.PipsFull(0, 80));
        }
    }
}
