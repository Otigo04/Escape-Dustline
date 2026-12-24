using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Dustline.Loot
{
    // What a worn piece or a stim changes besides armor and health. Every number is a share (0.08 = 8 %), only Dodge is in
    // seconds. Positive is always good for the player: quieter, steadier, faster. Adding them up: GearEffects.
    [Serializable]
    public struct GearModifiers
    {
        // The names are saved in the item assets: only append.
        public float MoveSpeed, Reload, Spread, Noise, Search, Healing, Dodge, Damage, Armor, Range, View;

        public const int Count = 11;

        // The most all gear and stims together can change, per field: the worst and the best.
        static readonly float[] Lowest = { -0.25f, -0.3f, -0.5f, -0.5f, -0.5f, -0.5f, -1f, -0.25f, 0f, -0.3f, 0f };
        static readonly float[] Highest = { 0.25f, 0.3f, 0.5f, 0.6f, 0.5f, 0.5f, 0.75f, 0.25f, 0.5f, 0.45f, 0.5f };

        public float this[int field]
        {
            get
            {
                switch (field)
                {
                    case 0: return MoveSpeed;
                    case 1: return Reload;
                    case 2: return Spread;
                    case 3: return Noise;
                    case 4: return Search;
                    case 5: return Healing;
                    case 6: return Dodge;
                    case 7: return Damage;
                    case 8: return Armor;
                    case 9: return Range;
                    case 10: return View;
                    default: throw new ArgumentOutOfRangeException(nameof(field));
                }
            }
            set
            {
                switch (field)
                {
                    case 0: MoveSpeed = value; break;
                    case 1: Reload = value; break;
                    case 2: Spread = value; break;
                    case 3: Noise = value; break;
                    case 4: Search = value; break;
                    case 5: Healing = value; break;
                    case 6: Dodge = value; break;
                    case 7: Damage = value; break;
                    case 8: Armor = value; break;
                    case 9: Range = value; break;
                    case 10: View = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(field));
                }
            }
        }

        public bool IsNone
        {
            get
            {
                for (int i = 0; i < Count; i++)
                    if (this[i] != 0f)
                        return false;
                return true;
            }
        }

        public static GearModifiers operator +(GearModifiers a, GearModifiers b)
        {
            for (int i = 0; i < Count; i++)
                a[i] += b[i];
            return a;
        }

        public GearModifiers Capped
        {
            get
            {
                GearModifiers capped = this;
                for (int i = 0; i < Count; i++)
                    capped[i] = Mathf.Clamp(capped[i], Lowest[i], Highest[i]);
                return capped;
            }
        }

        // ----- Text -----

        // One line per change, as the player reads it: "+8% move speed", "-15% reload time".
        public List<string> Lines()
        {
            var lines = new List<string>();
            for (int i = 0; i < Count; i++)
                if (this[i] != 0f)
                    lines.Add(Line(i, this[i]));
            return lines;
        }

        // All of it in one line, empty if there is nothing.
        public string Text => string.Join("  |  ", Lines());

        // The strongest gain in one word, for places without room.
        public string ShortText
        {
            get
            {
                int best = -1;
                for (int i = 0; i < Count; i++)
                    if (this[i] > 0f && (best < 0 || this[i] > this[best]))
                        best = i;
                return best < 0 ? string.Empty : Words[best];
            }
        }

        static readonly string[] Words = { "Speed", "Reload", "Aim", "Quiet", "Search", "Healing", "Dodge", "Damage", "Armor", "Range", "View" };

        static string Line(int field, float value)
        {
            switch (field)
            {
                case 0: return Percent(value) + " move speed";
                case 1: return Percent(-value) + " reload time";
                case 2: return Percent(-value) + " spread";
                case 3: return Percent(-value) + " shot noise";
                case 4: return Percent(-value) + " search time";
                case 5: return Percent(value) + " healing";
                case 6: return (-value).ToString("+0.##;-0.##", CultureInfo.InvariantCulture) + "s dodge cooldown";
                case 7: return Percent(value) + " damage";
                case 8: return Percent(-value) + " damage taken";
                case 9: return Percent(value) + " weapon range";
                default: return Percent(value) + " view when zoomed out";
            }
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f).ToString("+0;-0", CultureInfo.InvariantCulture) + "%";
    }
}
