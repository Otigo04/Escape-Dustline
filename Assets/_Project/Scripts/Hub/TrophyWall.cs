using System.Collections.Generic;

namespace Dustline.Hub
{
    // The wall beside the camp fire: one hook for every boss trophy, in the order of the maps. A trophy hangs there from the
    // moment it was brought home for the first time; it stays even if the item itself is sold (the wall has a copy).
    // The model is the piece "TrophyWall" of the camp dressing (tools/blender/camp/memories.py), with "Trophy_<id>" and the
    // chalk outline "Empty_<id>" for each hook.
    public static class TrophyWall
    {
        public const string Piece = "TrophyWall";
        public const string Full = "Trophy_", Empty = "Empty_";

        public readonly struct Hook
        {
            public readonly string Item, Boss, Map;

            public Hook(string item, string boss, string map)
            {
                Item = item;
                Boss = boss;
                Map = map;
            }
        }

        public static readonly Hook[] Hooks =
        {
            new Hook("warlord_crown", "Scrap Warlord", "valeria"),
            new Hook("captain_signet", "Block Captain", "suburbs"),
            new Hook("reaper_sickle", "The Reaper", "fields"),
            new Hook("foreman_key", "The Foreman", "industrial"),
            new Hook("dynamo_core", "The Dynamo", "industrial"),
            new Hook("compactor_plate", "The Compactor", "industrial"),
            new Hook("signal_lantern", "The Switchman", "depot"),
            new Hook("powderman_plunger", "The Powderman", "quarry"),
            new Hook("mungel_mask", "The Dschungelmungel", "harbor"),
            new Hook("bullnuss_helmet", "The Bullnuss", "oldtown"),
            new Hook("poacher_whistle", "The Poacher", "forest"),
            new Hook("lampman_lantern", "The Mori", "mine"),
            new Hook("paulingo_mask", "Paulingo", "checkpoint")
        };

        public static bool Has(string item)
        {
            foreach (Hook hook in Hooks)
                if (hook.Item == item)
                    return true;
            return false;
        }

        // Is this part of the model shown? Everything that is neither a trophy nor an outline always is.
        public static bool Shows(string part, IReadOnlyCollection<string> home)
        {
            bool full = part.StartsWith(Full, System.StringComparison.Ordinal);
            if (!full && !part.StartsWith(Empty, System.StringComparison.Ordinal))
                return true;
            string item = part.Substring(full ? Full.Length : Empty.Length);
            bool hangs = false;
            if (home != null)
                foreach (string id in home)
                    hangs |= id == item;
            return hangs == full;
        }
    }
}
