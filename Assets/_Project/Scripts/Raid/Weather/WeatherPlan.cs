using System;
using Dustline.Core;

namespace Dustline.Raid
{
    // The numbers are written into the save: only ever add at the end.
    public enum WeatherKind
    {
        Sunny,
        Cloudy,
        Drizzle,
        Rain,
        Storm,
        Fog
    }

    // In the save: what hangs over the region and for how many more raids. left 0 = an older file, it starts with sun.
    [Serializable]
    public class SavedWeather
    {
        public int kind;
        public int left;
    }

    // One weather for the whole region, on every map at once. It stays for some raids, then turns into something that can
    // follow: sun clouds over before it rains, a storm rains itself out, fog is rare and gone after one raid.
    public static class WeatherPlan
    {
        public const int Kinds = 6;

        // the shortest and longest stay in raids
        public static (int from, int to) Stay(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Sunny: return (2, 4);
                case WeatherKind.Cloudy: return (1, 3);
                case WeatherKind.Drizzle: return (1, 2);
                case WeatherKind.Rain: return (1, 3);
                case WeatherKind.Storm: return (1, 2);
                default: return (1, 1);
            }
        }

        // How likely each kind follows, in the order of WeatherKind. Never itself, never fog out of a blue sky.
        static readonly int[][] Next =
        {
            new[] { 0, 55, 30, 15, 0, 0 },
            new[] { 34, 0, 24, 22, 10, 10 },
            new[] { 22, 30, 0, 32, 8, 8 },
            new[] { 14, 34, 22, 0, 30, 0 },
            new[] { 22, 30, 24, 24, 0, 0 },
            new[] { 55, 45, 0, 0, 0, 0 }
        };

        public static int Chance(WeatherKind from, WeatherKind to) => Next[(int)from][(int)to];

        public static SavedWeather Start() => new SavedWeather { kind = (int)WeatherKind.Sunny, left = 2 };

        // What a file holds, put right: an older one has none, a newer game may know more kinds.
        public static SavedWeather Read(SavedWeather saved) =>
            saved == null || saved.left <= 0 || saved.kind < 0 || saved.kind >= Kinds ? Start() : new SavedWeather { kind = saved.kind, left = Math.Min(saved.left, 9) };

        // A raid is over.
        public static SavedWeather After(SavedWeather now, Random random)
        {
            now = Read(now);
            if (now.left > 1)
                return new SavedWeather { kind = now.kind, left = now.left - 1 };
            int[] chances = Next[now.kind];
            int roll = random.Next(100), next = 0;
            while (next < Kinds - 1 && roll >= chances[next])
                roll -= chances[next++];
            (int from, int to) = Stay((WeatherKind)next);
            return new SavedWeather { kind = next, left = random.Next(from, to + 1) };
        }
    }

    // The weather as one map has it.
    public static class WeatherOf
    {
        // no sky down there
        public static bool Underground(string scene) => scene == SceneNames.RaidMine;
        // up in the cold forest the rain comes down as snow
        public static bool Snows(string scene) => scene == SceneNames.RaidForest;

        static bool Wet(WeatherKind kind) => kind == WeatherKind.Drizzle || kind == WeatherKind.Rain || kind == WeatherKind.Storm;

        public static string Name(WeatherKind kind, string scene)
        {
            if (Underground(scene))
                return "Underground";
            if (Snows(scene) && Wet(kind))
                return kind == WeatherKind.Storm ? "Blizzard" : kind == WeatherKind.Rain ? "Snow" : "Light snow";
            return kind.ToString();
        }

        // Resources/Icons, drawn by tools/ui_weather_icons.py
        public static string Icon(WeatherKind kind, string scene)
        {
            if (Underground(scene))
                return "weather_none";
            if (Snows(scene) && Wet(kind))
                return kind == WeatherKind.Storm ? "weather_blizzard" : "weather_snow";
            return "weather_" + kind.ToString().ToLowerInvariant();
        }
    }

    // What a kind does, blended while one turns into the other.
    public struct WeatherLook
    {
        // metres: beyond it nobody makes out anybody. The haze on the screen is drawn from the same number.
        public const float FogSight = 8f;
        // no haze at all
        public const float Clear = 60f;

        // 0..1: how far the light goes over to the grey one, and how much of the sun is left in it
        public float Grey, Sun, Shade;
        // how dark it looks to lamps: they go on in a storm
        public float Lamps;
        // drops that fall per second, rings they make on the ground per second, how hard the wind drives them
        public float Drops, Rings, Wind;
        // 0..1: the haze over the picture, and from where on nobody sees
        public float Haze, Sight;
        // factor on how far enemies notice the player
        public float Notice;

        public static WeatherLook Of(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Cloudy:
                    return new WeatherLook { Grey = 0.7f, Sun = 0.68f, Shade = 0.4f, Wind = 1f, Sight = Clear, Notice = 1f };
                case WeatherKind.Drizzle:
                    return new WeatherLook { Grey = 0.8f, Sun = 0.6f, Shade = 0.3f, Drops = 150f, Rings = 8f, Wind = 1f, Sight = Clear, Notice = 1f };
                case WeatherKind.Rain:
                    return new WeatherLook { Grey = 0.95f, Sun = 0.46f, Shade = 0.2f, Drops = 520f, Rings = 30f, Wind = 2f, Sight = Clear, Notice = 0.94f };
                case WeatherKind.Storm:
                    return new WeatherLook { Grey = 1f, Sun = 0.3f, Shade = 0.12f, Lamps = 0.6f, Drops = 960f, Rings = 50f, Wind = 5f, Sight = Clear, Notice = 0.86f };
                case WeatherKind.Fog:
                    return new WeatherLook { Grey = 0.9f, Sun = 0.55f, Shade = 0.12f, Wind = 0.6f, Haze = 0.95f, Sight = FogSight, Notice = 1f };
                default:
                    return new WeatherLook { Sun = 1f, Shade = 1f, Wind = 1f, Sight = Clear, Notice = 1f };
            }
        }

        // On a map where it snows a storm is a blizzard: dense driven snow and a thin veil. The veil stays under what would
        // blind the enemies (WeatherDirector.Sight), the player still sees them through it.
        public static WeatherLook Of(WeatherKind kind, bool snows)
        {
            WeatherLook look = Of(kind);
            if (snows && kind == WeatherKind.Storm)
            {
                look.Drops = 2600f;
                look.Wind = 9f;
                look.Haze = 0.28f;
                look.Sight = 9f;
            }
            return look;
        }

        public static WeatherLook Lerp(WeatherLook a, WeatherLook b, float t)
        {
            float Mix(float x, float y) => x + (y - x) * t;
            return new WeatherLook
            {
                Grey = Mix(a.Grey, b.Grey), Sun = Mix(a.Sun, b.Sun), Shade = Mix(a.Shade, b.Shade), Lamps = Mix(a.Lamps, b.Lamps),
                Drops = Mix(a.Drops, b.Drops), Rings = Mix(a.Rings, b.Rings), Wind = Mix(a.Wind, b.Wind),
                Haze = Mix(a.Haze, b.Haze), Sight = Mix(a.Sight, b.Sight), Notice = Mix(a.Notice, b.Notice)
            };
        }

        // The light of the hour under this sky. By night there is little left to take away.
        public SkyState Tint(SkyState s)
        {
            float day = 1f - 0.75f * UnityEngine.Mathf.Clamp01(s.Darkness);
            SkyState grey = s;
            float light = UnityEngine.Mathf.Lerp(1f, Sun, day);
            grey.SunColor = UnityEngine.Color.Lerp(s.SunColor, new UnityEngine.Color(0.8f, 0.87f, 0.95f), 0.8f * day);
            grey.SunIntensity = s.SunIntensity * light;
            grey.ShadowStrength = s.ShadowStrength * Shade;
            // the sky gives a part back, or the shadows would go black
            float air = UnityEngine.Mathf.Lerp(1f, 0.72f + 0.42f * Sun, day);
            grey.AmbientSky = s.AmbientSky * new UnityEngine.Color(0.94f * air, 0.98f * air, 1.08f * air);
            grey.AmbientEquator = s.AmbientEquator * new UnityEngine.Color(0.96f * air, 1f * air, 1.08f * air);
            grey.Darkness = UnityEngine.Mathf.Max(s.Darkness, Lamps);
            return SkyState.Lerp(s, grey, Grey);
        }
    }
}
