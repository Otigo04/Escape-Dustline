using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.Raid
{
    // What grows and lies on Signal Mountain, from a seed: rubble at the foot of every face, groves of pines that get thinner
    // the higher one climbs, heath in cushions, flowers on the meadow, dead trees and needles of rock at the top. Nothing on a
    // way, on a ramp, in a building or on the squares of the three bosses. Same seed, same mountain.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SignalDressing
    {
        public const int Seed = 2512;

        static List<PropSpot> cache;

        public static IReadOnlyList<PropSpot> Generate() => cache ??= Make();

        public static float Hash(Vector3 p) => Hash(Mathf.RoundToInt(p.x * 10f), Mathf.RoundToInt(p.z * 10f));

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + Seed);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // smooth 0..1, features about size meters wide
        public static float Noise(Vector2 p, float size)
        {
            p = p / size + new Vector2(200f, 200f);
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            float u = p.x - x, v = p.y - y;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Hash(x, y), Hash(x + 1, y), u), Mathf.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
        }

        // no two of one size
        public static float Scale(PropSpot s)
        {
            float roll = Hash(s.Position);
            return s.Piece == "Pine" ? Mathf.Lerp(0.75f, 1.3f, roll) : Mathf.Lerp(0.8f, 1.2f, roll);
        }

        public static bool IsLow(string piece) => piece == "Grass" || piece == "Flowers" || piece == "Heath";

        static readonly SignalZone[] Squares = { SignalZone.WestDish, SignalZone.WeatherGarden, SignalZone.Studio };

        // Is there room for something of this radius? room: how far from a way.
        public static bool Free(Vector2 p, float radius, float room, bool low)
        {
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) + radius > SignalPlan.Half - 0.5f)
                return false;
            float border = SignalGround.ToBorder(p);
            if (border > -SignalGround.FaceDepth - radius * 0.6f && border < radius + 0.4f)
                return false;
            if (SignalLayout.OnPier(p, radius + (low ? 0.2f : 0.8f)))
                return false;
            // nothing tall below the bridge
            if (!low && SignalLayout.ToBridge(p) < SignalLayout.BridgeWidth * 0.5f + radius + 0.4f)
                return false;
            if (SignalLayout.LakeShare(p.x, p.y) < 1f + (radius + 0.4f) / SignalLayout.LakeRadius.y)
                return false;
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
            {
                Rect below = SignalGround.Below(r);
                // the ways to and from it stay free too
                float along = low ? 1f : 4f;
                var grown = r.AlongX ? new Rect(below.x - along, below.y - radius - 0.4f, below.width + along * 2f, below.height + radius * 2f + 0.8f)
                    : new Rect(below.x - radius - 0.4f, below.y - along, below.width + radius * 2f + 0.8f, below.height + along * 2f);
                if (grown.Contains(p))
                    return false;
            }
            foreach (SignalLayout.Building b in SignalLayout.Buildings)
                if (b.Covers(radius + (low ? 0f : 0.8f)).Contains(p))
                    return false;
            foreach (SuburbsLayout.Road road in SignalLayout.Roads)
                if (road.DistanceTo(p) < road.HalfWidth + radius * 0.8f + room)
                    return false;
            // heath and grass keep off what was laid, everything else off the worn ground too
            if (SignalLayout.Yards.Any(y => (y.Paved || !low) && y.Share(p) < 1f + radius / Mathf.Min(y.Radius.x, y.Radius.y)))
                return false;
            if (!low)
                foreach (SignalZone square in Squares)
                {
                    SignalPlan.Place place = SignalPlan.Of(square);
                    if (Vector2.Distance(place.Center, p) < place.Radius + radius)
                        return false;
                }
            return Vector2.Distance(p, new Vector2(SignalLayout.PlayerStart.x, SignalLayout.PlayerStart.z)) > 4f + radius;
        }

        // A stain in the ground: bare rock, dry or dark grass.
        public readonly struct Patch
        {
            public readonly int Kind;
            public readonly Vector3 Center;
            public readonly Vector2 Radius;

            public Patch(int kind, Vector3 center, Vector2 radius)
            {
                Kind = kind;
                Center = center;
                Radius = radius;
            }
        }

        public const int Bare = 0, Dry = 1, Dark = 2;

        // Every patch lies whole on one level and beside the ways. The higher, the more rock.
        public static List<Patch> Patches()
        {
            var random = new System.Random(Seed + 1);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var list = new List<Patch>();
            const float H = SignalPlan.Half;
            for (int i = 0; i < 5200; i++)
            {
                var at = new Vector2(Next(-H, H), Next(-H, H));
                var radius = new Vector2(Next(1.6f, 5.6f), Next(1.4f, 3.8f));
                int level = SignalPlan.LevelAt(at.x, at.y);
                float stone = Noise(at + new Vector2(35f, 120f), 14f) + level * 0.045f, tone = Noise(at + new Vector2(150f, 15f), 17f);
                int kind = stone > 0.68f ? Bare : tone > 0.6f ? Dark : tone < 0.4f ? Dry : -1;
                if (kind < 0 || kind == Bare && Next(0f, 1f) > 0.5f)
                    continue;
                bool whole = SignalLayout.LakeShare(at.x, at.y) > 1.6f && !SignalLayout.Yards.Any(y => y.Share(at) < 0.9f) && !SignalLayout.Buildings.Any(b => b.Enterable && b.Covers(0f).Contains(at));
                float ground = SignalPlan.GroundAt(at.x, at.y);
                for (int k = 0; k < 12 && whole; k++)
                {
                    Vector2 p = at + new Vector2(Mathf.Cos(k * Mathf.PI / 6f) * radius.x, Mathf.Sin(k * Mathf.PI / 6f) * radius.y) * 1.25f;
                    whole = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < H && Mathf.Abs(SignalPlan.GroundAt(p.x, p.y) - ground) < 0.01f;
                }
                if (whole && !SignalLayout.Roads.Any(r => r.DistanceTo(at) < r.HalfWidth))
                    list.Add(new Patch(kind, new Vector3(at.x, ground, at.y), radius));
            }
            return list;
        }

        static List<PropSpot> Make()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            const float H = SignalPlan.Half, Cell = 6f;
            var spots = new List<PropSpot>();
            var taken = new Dictionary<(int, int), List<(Vector2 at, float radius)>>();
            void Take(Vector2 p, float radius)
            {
                var key = (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));
                if (!taken.TryGetValue(key, out var list))
                    taken[key] = list = new List<(Vector2, float)>();
                list.Add((p, radius));
            }
            bool Crowded(Vector2 p, float radius)
            {
                int x = Mathf.FloorToInt(p.x / Cell), z = Mathf.FloorToInt(p.y / Cell);
                for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k++)
                        if (taken.TryGetValue((x + i, z + k), out var list) && list.Any(o => Vector2.Distance(o.at, p) < o.radius + radius))
                            return true;
                return false;
            }
            bool Put(string piece, Vector2 p, float room, float gap)
            {
                // the needles are as tall as a house and lean
                float radius = SignalKit.Radius(piece) * (piece == "Pine" ? 0.55f : 0.95f);
                if (Crowded(p, radius + gap + (piece == "Needle" ? 1.2f : 0f)) || !Free(p, radius, room, IsLow(piece)))
                    return false;
                spots.Add(new PropSpot(piece, SignalLayout.On(p.x, p.y), Next(0f, 360f)));
                Take(p, radius);
                return true;
            }

            // large things count as several circles, long ones are not round
            foreach (SignalLayout.Spot s in SignalLayout.Props)
            {
                Vector3 size = SignalKit.Sizes[s.Piece] * s.Scale;
                if (s.Piece == "Bridge" || s.Piece == "BridgeHead")
                    continue;
                float thin = Mathf.Max(Mathf.Min(size.x, size.z) * 0.5f, 0.3f), half = Mathf.Max(size.x, size.z) * 0.5f;
                float turn = (s.Yaw + (size.x >= size.z ? 90f : 0f)) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
                for (float d = -half + thin; d <= half - thin + 0.01f; d += Mathf.Max(thin, 0.5f))
                    Take(new Vector2(s.X, s.Z) + way * d, thin + 0.3f);
            }

            // rubble at the foot of the faces
            foreach (Vector2[] line in SignalPlan.Edges)
                for (int i = 1; i < line.Length; i++)
                {
                    Vector2 way = (line[i] - line[i - 1]).normalized, down = new Vector2(way.y, -way.x);
                    for (float d = 0.5f; d < Vector2.Distance(line[i - 1], line[i]); d += Next(0.8f, 1.8f))
                    {
                        Vector2 foot = line[i - 1] + way * d;
                        float roll = Next(0f, 1f);
                        string piece = roll < 0.3f ? "Rock_A" : roll < 0.42f ? "Rock_B" : roll < 0.46f ? "Rock_C" : roll < 0.75f ? "Grass" : "Heath";
                        Put(piece, foot + down * (SignalGround.FaceDepth + SignalKit.Radius(piece) + Next(0.05f, 1.2f)), 0f, 0f);
                    }
                }

            // the woods end below the ridge
            float[] woods = { 0.5f, 0.56f, 0.62f, 0.74f, 0.86f };
            for (int i = 0; i < 9000; i++)
            {
                var p = new Vector2(Next(-H, H), Next(-H, H));
                int level = SignalPlan.LevelAt(p.x, p.y);
                if (Noise(p, 19f) > woods[level])
                    Put(level >= 3 && Next(0f, 1f) < 0.35f ? "PineDead" : "Pine", p, 0.8f, 0.45f);
            }

            for (int i = 0; i < 420; i++)
            {
                var p = new Vector2(Next(-H, H), Next(-H, H));
                float roll = Next(0f, 1f);
                Put(roll < 0.12f && SignalPlan.LevelAt(p.x, p.y) > 0 ? "Needle" : roll < 0.35f ? "Rock_C" : roll < 0.65f ? "Rock_B" : "Rock_A", p, 0.8f, 0.6f);
            }

            for (int i = 0; i < 9000; i++)
            {
                var p = new Vector2(Next(-H, H), Next(-H, H));
                float heath = Noise(p + new Vector2(70f, 30f), 11f), green = Noise(p + new Vector2(10f, 90f), 8f);
                if (heath > 0.66f)
                    Put("Heath", p, 0.3f, 0.05f);
                else if (green > 0.52f)
                    Put(green > 0.74f && SignalPlan.LevelAt(p.x, p.y) < 3 ? "Flowers" : "Grass", p, 0.2f, 0.25f);
            }
            return spots;
        }
    }
}
