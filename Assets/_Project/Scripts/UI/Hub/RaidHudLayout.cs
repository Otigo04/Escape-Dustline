using UnityEngine;

namespace Dustline.UI
{
    // Where the touch controls of the raid HUD sit, in panel units from the edges of the safe area. In one place, so a test
    // can check that nothing overlaps on the usual screen shapes.
    public static class RaidHudLayout
    {
        // right hand: offsets from the right and the bottom edge
        public const float DodgeSize = 156f, DodgeRight = 380f, DodgeBottom = 24f;
        public const float GrenadeSize = 136f, GrenadeRight = 392f, GrenadeBottom = 210f;
        public const float ReloadSize = 124f, ReloadRight = 180f, ReloadBottom = 370f;
        public const float FlashlightSize = 112f, FlashlightRight = 322f, FlashlightBottom = 382f;

        // The ammunition: in the bottom row left of the dodge button, where no thumb rests.
        public const float AmmoWidth = 300f, AmmoHeight = 106f, AmmoRight = 556f, AmmoBottom = 24f;

        // The world prompt (SEARCH, OPEN): left of the grenade button and above the ammunition, where the right thumb gets
        // to without letting go of the phone. A fixed size, so a long name never pushes it over something else.
        public const float PromptWidth = 330f, PromptHeight = 116f, PromptRight = 548f, PromptBottom = 164f;
        // the extraction bar in the middle (.hud-extract), and where it goes while the prompt shows
        public const float ExtractBottom = 190f, ExtractAbovePrompt = PromptBottom + PromptHeight + 12f;

        // The button of a quest action (QuestInteraction) sits at the same spot. While SEARCH or a door shows there it moves one
        // row up, so both can be pressed. The extraction bar then goes over it, and over the bar of a running action.
        // Small and dark (Orhan: "viel zu gross, sollen dezenter sein"): it shows as long as one stands in the place.
        public const float ActionWidth = 270f, ActionHeight = 74f;
        public const float ActionLifted = PromptBottom + PromptHeight + 10f;
        public const float ExtractAboveSoleAction = PromptBottom + ActionHeight + 30f, ExtractAboveAction = ActionLifted + ActionHeight + 10f;

        // left hand: offsets from the left and the bottom edge, right of the move stick
        public const float HealSize = 124f, HealLeft = 400f, HealBottom = 36f;
        // The chip with the chosen item sticks out of the button's lower right corner.
        public const float ChipSize = 76f, ChipOut = 26f, ChipDown = 12f;

        // What the last food or stim still does, right of the health bar and below the boss bar: up to three in a row.
        // From the top edge.
        public const float BuffLeft = 572f, BuffTop = 64f, BuffWidth = 360f, BuffHeight = 54f;

        // The tracked items under the backpack button, right of the small map: up to GameState.MaxTracked rows. From the right
        // and the top edge.
        public const float TrackedRight = 0f, TrackedTop = 138f, TrackedWidth = 142f, TrackedRow = 44f, TrackedGap = 4f;

        // The choice grows upwards from the heal button, the next column starts after four entries.
        public const int FlyoutRows = 4;
        public const float EntryWidth = 144f, EntryHeight = 88f, EntryGap = 8f, FlyoutGap = 12f;

        // The grenade choice stands left of the grenade button, clear of its chip.
        public const float GrenadeFlyoutRight = GrenadeRight + GrenadeSize + FlyoutGap;

        // Place of an entry inside the fly-out (y down, as in the panel). The first one lies right above the button.
        public static Rect Entry(int index, int count)
        {
            int row = index % FlyoutRows, column = index / FlyoutRows;
            float height = FlyoutSize(count).y;
            return new Rect(column * (EntryWidth + EntryGap), height - (row + 1) * EntryHeight - row * EntryGap, EntryWidth, EntryHeight);
        }

        public static Vector2 FlyoutSize(int count)
        {
            if (count <= 0)
                return Vector2.zero;

            int rows = Mathf.Min(count, FlyoutRows), columns = (count - 1) / FlyoutRows + 1;
            return new Vector2(columns * EntryWidth + (columns - 1) * EntryGap, rows * EntryHeight + (rows - 1) * EntryGap);
        }
    }
}
