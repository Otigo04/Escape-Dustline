using System;

namespace Dustline.Profile
{
    // The code behind the name of a player: # and six characters, e.g. #K7M2XP. Names may exist twice, codes never: the server
    // draws them and makes sure of it. Without vowels, so no code spells a word, and without 0, 1 and L, which look like
    // others. That leaves 28 characters and 481 million codes. Plain C#.
    public static class PlayerCode
    {
        public const string Alphabet = "BCDFGHJKMNPQRSTVWXYZ23456789";
        public const int Length = 6;

        // What a player typed or pasted as a proper code (" k7m2xp" -> "#K7M2XP"), or null if it is none.
        public static string Clean(string typed)
        {
            if (typed == null)
                return null;

            // also "# K7M 2XP", as people write it down
            string code = typed.Replace(" ", "").Trim().ToUpperInvariant();
            if (code.StartsWith("#", StringComparison.Ordinal))
                code = code.Substring(1);
            if (code.Length != Length)
                return null;
            foreach (char c in code)
                if (Alphabet.IndexOf(c) < 0)
                    return null;
            return "#" + code;
        }
    }
}
