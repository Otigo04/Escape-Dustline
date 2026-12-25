using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum MineGlow { Lamp, Crystal, Violet, Fungus, Flame, Day }

    // A small thing of the mine with a scale of its own per axis: frames are drawn out to the width of their tunnel, rails to
    // the length of their stretch.
    public readonly struct MineSpot
    {
        public readonly string Piece;
        public readonly Vector3 Position, Scale;
        public readonly float Yaw;

        public MineSpot(string piece, Vector3 position, float yaw, Vector3 scale)
        {
            Piece = piece;
            Position = position;
            Yaw = yaw;
            Scale = scale;
        }
    }

    public readonly struct MineLight
    {
        public readonly MineGlow Kind;
        public readonly Vector3 At;

        public MineLight(MineGlow kind, Vector3 at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What makes the tunnels a mine: rails, frames, lamps, and along the walls what grew, fell or was left there. The same every
    // time. Everything solid keeps to the walls, the middle of every way and the whole arena stay free.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MineDressing
    {
        public const int Seed = 4141;
        const float FrameEvery = 7f, LampEvery = 10f;
        // how much of a way stays free in its middle
        const float FreeWay = 1.45f;

        static List<MineSpot> spots;
        static List<MineLight> lights;

        public static List<MineSpot> Generate()
        {
            if (spots == null)
                Make();
            return spots;
        }

        // Where light comes from: every lamp, the crystals, the fungi, the candles, the daylight in the adit.
        public static List<MineLight> Lights()
        {
            if (lights == null)
                Make();
            return lights;
        }

        static void Make()
        {
            var made = new List<MineSpot>();
            lights = new List<MineLight>();
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            Rails(made);
            Frames(made);
            Lamps(made);
            Walls(made, Next);
            Ground(made, Next);
            foreach (ValeriaLayout.Prop p in MineLayout.Props)
                Glow(p.Piece, p.Position, p.Yaw, p.Piece == "Mine_CrystalMid" || p.Piece == "Mine_CrystalBig" && p.X > 50f);
            // cold daylight falls in from outside
            lights.Add(new MineLight(MineGlow.Day, new Vector3(63.6f, 1.9f, -48f)));
            spots = made;
        }

        static void Glow(string piece, Vector3 at, float yaw, bool violet)
        {
            switch (piece)
            {
                case "Mine_LampPost": lights.Add(new MineLight(MineGlow.Lamp, Turned(at, MineKit.PostLight, yaw))); break;
                case "Mine_LampFloor": lights.Add(new MineLight(MineGlow.Lamp, at + Vector3.up * 0.7f)); break;
                case "Mine_LampShelf": lights.Add(new MineLight(MineGlow.Lamp, Turned(at, new Vector3(0f, 1.6f, -0.9f), yaw))); break;
                case "Mine_CrystalBig": lights.Add(new MineLight(violet ? MineGlow.Violet : MineGlow.Crystal, at + Vector3.up * 1.9f)); break;
                case "Mine_CrystalMid": lights.Add(new MineLight(MineGlow.Violet, at + Vector3.up * 1.4f)); break;
                case "Mine_Mushrooms": lights.Add(new MineLight(MineGlow.Fungus, at + Vector3.up * 0.8f)); break;
                case "Mine_Candles": lights.Add(new MineLight(MineGlow.Flame, at + Vector3.up * 0.9f)); break;
            }
        }

        static Vector3 Turned(Vector3 at, Vector3 off, float yaw)
        {
            Vector2 flat = MineLayout.Turn(new Vector2(off.x, off.z), yaw);
            return at + new Vector3(flat.x, off.y, flat.y);
        }

        static float Yaw(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        // ----- rails -----

        static void Rails(List<MineSpot> made)
        {
            // along the soft bends the ghost train takes
            int count = Mathf.RoundToInt(GhostCourse.Length / 4f);
            float length = GhostCourse.Length / count;
            for (int i = 0; i < count; i++)
            {
                Vector2 from = MineLayout.Flat(GhostCourse.Point(i * length)), way = MineLayout.Flat(GhostCourse.Point((i + 1) * length)) - from;
                made.Add(new MineSpot("Mine_Rail_4", MineLayout.On(from + way * 0.5f), Yaw(way), new Vector3(1f, 1f, way.magnitude / 4f)));
            }
        }

        public static float ToRails(Vector2 p) => GhostCourse.Beside(p.x, p.y);

        // ----- the tunnels -----

        // Every stretch of a tunnel that has rock on both sides, a point per step: where, which way, and the tunnel.
        public static IEnumerable<(Vector2 at, Vector2 way, MinePlan.Tunnel tunnel)> Along(float step)
        {
            foreach (MinePlan.Tunnel t in MinePlan.Tunnels)
            {
                float next = step * 0.5f, gone = 0f;
                for (int i = 1; i < t.Points.Length; i++)
                {
                    Vector2 way = t.Points[i] - t.Points[i - 1];
                    float length = way.magnitude;
                    way /= length;
                    for (; next < gone + length; next += step)
                    {
                        Vector2 at = t.Points[i - 1] + way * (next - gone);
                        if (InRock(at, way, t.Width))
                            yield return (at, way, t);
                    }
                    gone += length;
                }
            }
        }

        static bool InRock(Vector2 at, Vector2 way, float width)
        {
            var side = new Vector2(way.y, -way.x);
            if (Mathf.Abs(MinePlan.Depth(at.x, at.y) - width * 0.5f) > 0.2f)
                return false;
            foreach (float s in new[] { -1f, 1f })
                foreach (float ahead in new[] { -0.6f, 0.6f })
                {
                    Vector2 p = at + side * s * (width * 0.5f + 0.7f) + way * ahead;
                    if (MinePlan.Depth(p.x, p.y) > -0.25f)
                        return false;
                }
            return true;
        }

        static void Frames(List<MineSpot> made)
        {
            int number = 0;
            foreach (var (at, way, tunnel) in Along(FrameEvery))
            {
                // the door of the powder store is a frame of its own, and every frame has two posts
                Vector2 post = new Vector2(way.y, -way.x) * (tunnel.Width * 0.5f + 0.05f);
                if (Taken(at, 0.8f, false) || Kept(at + post, 0.3f) || Kept(at - post, 0.3f))
                    continue;
                // every ninth has given way
                string piece = ++number % 9 == 0 ? "Mine_FrameBroken" : "Mine_Frame";
                made.Add(new MineSpot(piece, MineLayout.On(at), Yaw(way) + (number % 2) * 180f, new Vector3((tunnel.Width + 0.4f) / 6f, 1f, 1f)));
            }
        }

        static void Lamps(List<MineSpot> made)
        {
            void Post(Vector2 at, Vector2 to)
            {
                float yaw = Yaw(-to);
                made.Add(new MineSpot("Mine_LampPost", MineLayout.On(at), yaw, Vector3.one));
                Glow("Mine_LampPost", MineLayout.On(at), yaw, false);
            }

            // on one side of a tunnel, then on the other, between two frames
            int number = 0;
            foreach (var (at, way, tunnel) in Along(LampEvery))
            {
                Vector2 side = new Vector2(way.y, -way.x) * (number++ % 2 == 0 ? 1f : -1f);
                foreach (float along in new[] { 0f, 1.3f, -1.3f, 2.6f, -2.6f })
                {
                    Vector2 p = at + way * along + side * (tunnel.Width * 0.5f - 0.35f);
                    if (Near(p, 0.5f) || made.Exists(s => s.Piece != "Mine_Rail_4" && Vector2.Distance(MineLayout.Flat(s.Position), p) < (s.Piece.StartsWith("Mine_Frame") ? tunnel.Width * 0.5f + 0.3f : 6f)))
                        continue;
                    Post(p, -side);
                    break;
                }
            }

            // around the chambers, close to the wall and off the mouths of the tunnels; in the arena outside of its circle
            foreach (MinePlan.Chamber c in MinePlan.Chambers)
            {
                bool arena = c.Zone == MineZone.GreatDark;
                float round = Mathf.PI * (c.Radius.x + c.Radius.y);
                int count = Mathf.Max(3, Mathf.RoundToInt(round / (arena ? 13f : 10.5f)));
                for (int i = 0; i < count; i++)
                    for (int k = 0; k < 5; k++)
                    {
                        float a = (i + (k + 1) / 2 * (k % 2 == 0 ? -0.13f : 0.13f)) / count * Mathf.PI * 2f + 0.35f, inside = arena ? 0.45f : 0.7f;
                        var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Vector2 p = c.Center + new Vector2(way.x * (c.Radius.x - inside), way.y * (c.Radius.y - inside));
                        float depth = MinePlan.Depth(p.x, p.y);
                        if (depth > inside + 0.35f || depth < 0.2f || MinePlan.InLake(p.x, p.y, 0.6f) || Near(p, 0.45f) || lights.Exists(l => l.Kind == MineGlow.Lamp && Vector2.Distance(MineLayout.Flat(l.At), p) < 5.5f))
                            continue;
                        Post(p, (c.Center - p).normalized);
                        break;
                    }
            }
        }

        // ----- along the walls -----

        // Something the layout put there, or somebody who needs the place, within radius of p.
        public static bool Near(Vector2 p, float radius, bool people = true) => Kept(p, radius) || Taken(p, radius, people);

        static bool Taken(Vector2 p, float radius, bool people)
        {
            foreach (DepotCheck.Box b in Standing())
                if (b.Distance(p) < radius)
                    return true;
            if (!people)
                return false;
            foreach (Vector2 start in MineLayout.PlayerStarts)
                if (Vector2.Distance(p, start) < 1.8f + radius)
                    return true;
            foreach (ValeriaLayout.Exit e in MineLayout.Exits)
                if (Vector2.Distance(p, MineLayout.Flat(e.Position)) < 2.4f + radius)
                    return true;
            foreach (MineLayout.Squad s in MineLayout.Squads)
            {
                if (Vector2.Distance(p, MineLayout.Flat(s.Position)) < 0.9f + radius)
                    return true;
                foreach (Vector3 w in s.Waypoints)
                    if (Vector2.Distance(p, MineLayout.Flat(w)) < 0.8f + radius)
                        return true;
            }
            return false;
        }

        // Places others need free: the locked rooms, where the roof comes down, the rare crystal, the crate the train loses.
        public static bool Kept(Vector2 p, float radius)
        {
            bool At(Vector3 place, float room) => Vector2.Distance(p, MineLayout.Flat(place)) < room + radius;
            if (At(MineLayout.PowderDoor, 2.2f) || At(GhostCourse.Drop(), 1.2f))
                return true;
            foreach (Vector2 hut in MineLayout.Huts)
                if (Vector2.Distance(p, hut) < MineLayout.HutRoom + radius)
                    return true;
            foreach (Vector3 place in MineLayout.Rare)
                if (At(place, 1.7f))
                    return true;
            foreach (CaveSpots.Spot spot in CaveSpots.All)
            {
                if (At(spot.Crate, 1f))
                    return true;
                foreach (Vector3 circle in spot.Circles)
                    if (At(circle, 0.8f))
                        return true;
            }
            return false;
        }

        static List<DepotCheck.Box> standing;

        // the props of the layout, flat ones too, and the containers with room to open them
        static List<DepotCheck.Box> Standing()
        {
            if (standing != null)
                return standing;
            var list = new List<DepotCheck.Box>();
            foreach (ValeriaLayout.Prop p in MineLayout.Props)
            {
                Vector3 size = MineKit.Info(p.Piece).Size;
                list.Add(new DepotCheck.Box(p.Piece, new Vector2(p.X, p.Z), size.x, size.z, p.Yaw, size.y));
            }
            foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
            {
                Vector2 size = ForestDressing.Crate(c.Model);
                list.Add(new DepotCheck.Box(c.Model, c.At, size.x + 0.8f, size.y + 0.8f, c.Yaw, 0.8f));
            }
            return standing = list;
        }

        public static bool InArena(Vector2 p, float room) => Vector2.Distance(p, MinePlan.Of(MineZone.GreatDark).Center) < MinePlan.ArenaRadius + room;

        // what lies along the walls of a zone, the first ones more often
        static string[] Growth(MineZone zone)
        {
            switch (zone)
            {
                case MineZone.CrystalGrotto: return new[] { "CrystalSmall", "CrystalSmall", "CrystalMid", "RockSmall", "Stalagmites", "RockMid" };
                case MineZone.BlackLake: return new[] { "Mushrooms", "Mushrooms", "Stalagmites", "RockSmall", "RockMid", "RockBig" };
                case MineZone.BoneGallery: return new[] { "Bones", "Stalagmites", "RockSmall", "RockMid", "Bones", "RockSmall" };
                case MineZone.CartYard:
                case MineZone.OreMill: return new[] { "RockSmall", "RockMid", "Tools", "RockSmall", "Post", "Crates" };
                case MineZone.LampRoom: return new[] { "Crates", "RockSmall", "Tools", "RockSmall", "Post" };
                case MineZone.Chapel: return new[] { "Candles", "RockSmall", "Stalagmites", "Candles", "RockMid" };
                case MineZone.PowderStore: return new[] { "RockSmall", "Post" };
                default: return new[] { "RockSmall", "RockMid", "Stalagmites", "RockSmall", "RockBig" };
            }
        }

        static void Walls(List<MineSpot> made, System.Func<float, float, float> next)
        {
            var taken = new List<(Vector2 at, float radius)>();
            foreach (MineSpot s in made)
                if (s.Piece == "Mine_LampPost")
                    taken.Add((MineLayout.Flat(s.Position), 0.6f));
                else if (s.Piece.StartsWith("Mine_Frame"))
                {
                    Vector2 out_ = MineLayout.Turn(new Vector2(2.75f * s.Scale.x, 0f), s.Yaw);
                    taken.Add((MineLayout.Flat(s.Position) + out_, 0.4f));
                    taken.Add((MineLayout.Flat(s.Position) - out_, 0.4f));
                }

            bool Try(string kind, Vector2 p, float scale, bool tunnel)
            {
                string piece = "Mine_" + kind;
                SuburbsKit.Piece info = MineKit.Info(piece);
                float radius = info.Radius * scale, depth = MinePlan.Depth(p.x, p.y);
                bool solid = info.Solid;
                // stones may lean into the rock a little, nothing sticks out into the way
                if (depth < radius * (solid ? 0.62f : 0.5f) || MinePlan.InLake(p.x, p.y, radius) || ToRails(p) < 1.3f + radius || InArena(p, radius) || Near(p, radius + (solid ? 0.35f : 0.1f)))
                    return false;
                if (tunnel && solid && radius > 0.8f || taken.Exists(t => Vector2.Distance(t.at, p) < t.radius + radius + (solid ? 0.1f : 0f)))
                    return false;
                float yaw = next(0f, 360f);
                if (kind == "Tools" || kind == "Post" || kind == "Crates")
                    yaw = Yaw(-Inwards(p));
                taken.Add((p, radius));
                made.Add(new MineSpot(piece, MineLayout.On(p), yaw, Vector3.one * scale));
                return true;
            }

            int light = 0;
            foreach (MinePlan.Chamber c in MinePlan.Chambers)
            {
                if (c.Zone == MineZone.GreatDark)
                    continue;
                string[] growth = Growth(c.Zone);
                float round = Mathf.PI * (c.Radius.x + c.Radius.y);
                for (float d = 0f; d < round; d += next(0.9f, 1.9f))
                {
                    float a = d / round * Mathf.PI * 2f;
                    string kind = growth[Mathf.Min(growth.Length - 1, (int)(next(0f, 1f) * growth.Length))];
                    SuburbsKit.Piece info = MineKit.Info("Mine_" + kind);
                    float scale = kind.StartsWith("Rock") || kind.StartsWith("Stal") || kind.StartsWith("Cryst") || kind == "Mushrooms" ? next(0.75f, 1.15f) : 1f, inside = info.Radius * scale * next(0.75f, 1.1f) + 0.05f;
                    Vector2 p = c.Center + new Vector2(Mathf.Cos(a) * (c.Radius.x - inside), Mathf.Sin(a) * (c.Radius.y - inside));
                    // the mouths of the tunnels
                    if (MinePlan.Depth(p.x, p.y) > inside + 0.4f || !Try(kind, p, scale, false))
                        continue;
                    // the fungi of the lake light its shore, small crystals only glow
                    if (kind == "Mushrooms" && light++ % 2 == 0 || kind == "CrystalMid")
                        Glow("Mine_" + kind, MineLayout.On(p), 0f, true);
                }
            }

            foreach (var (at, way, tunnel) in Along(1.7f))
            {
                var side = new Vector2(way.y, -way.x);
                foreach (float s in new[] { -1f, 1f })
                {
                    float roll = next(0f, 1f);
                    // the tunnels of the lake are damp
                    bool damp = tunnel.Id.StartsWith("lake") || tunnel.Id == "lamp_lake" || tunnel.Id == "grotto_chapel";
                    string kind = roll < 0.42f ? "RockSmall" : roll < 0.56f ? "RockMid" : roll < 0.68f ? damp ? "Mushrooms" : "RockSmall" : roll < 0.72f ? "Bones" : null;
                    if (kind == null)
                        continue;
                    float scale = next(0.7f, 1f), radius = MineKit.Info("Mine_" + kind).Radius * scale;
                    // the middle stays free
                    if (MineKit.Info("Mine_" + kind).Solid && tunnel.Width * 0.5f - radius * 1.7f < FreeWay)
                        continue;
                    if (Try(kind, at + side * s * (tunnel.Width * 0.5f - radius * next(0.7f, 0.9f)), scale, true) && kind == "Mushrooms" && light++ % 2 == 0)
                        Glow("Mine_Mushrooms", MineLayout.On(at + side * s * (tunnel.Width * 0.5f - 0.6f)), 0f, false);
                }
            }
        }

        // Flat things on open ground: pebbles, bones and boards. One walks over them.
        static void Ground(List<MineSpot> made, System.Func<float, float, float> next)
        {
            for (int i = 0; i < 900; i++)
            {
                var p = new Vector2(next(-70f, 70f), next(-68f, 70f));
                if (MinePlan.Depth(p.x, p.y) < 0.5f || MinePlan.InLake(p.x, p.y, 0.4f) || ToRails(p) < 1.1f || Near(p, 0.4f, false))
                    continue;
                bool arena = InArena(p, 0f);
                float roll = next(0f, 1f);
                if (roll < 0.09f && !arena && MinePlan.Depth(p.x, p.y) > 2.2f && ToRails(p) > 2.4f)
                    made.Add(new MineSpot("Mine_Planks_4", MineLayout.On(p), next(0f, 180f), new Vector3(0.8f, 1f, 0.7f)));
                else if (roll < 0.13f && !arena)
                    made.Add(new MineSpot("Mine_Bones", MineLayout.On(p), next(0f, 360f), Vector3.one * 0.7f));
                else
                    made.Add(new MineSpot("Mine_RockSmall", MineLayout.On(p), next(0f, 360f), Vector3.one * next(0.18f, 0.42f)));
            }
        }

        // Where something of the raid may stand (LifePlan): open, dry, off the rails, not before the boss and not where others are.
        public static bool Fits(Vector2 p, float radius) =>
            MinePlan.IsOpen(p.x, p.y, radius + 0.4f) && ToRails(p) > 1.4f + radius && !InArena(p, radius) && !Near(p, radius);

        // the way from a wall into the open
        public static Vector2 Inwards(Vector2 p)
        {
            const float Step = 0.3f;
            var way = new Vector2(MinePlan.Depth(p.x + Step, p.y) - MinePlan.Depth(p.x - Step, p.y), MinePlan.Depth(p.x, p.y + Step) - MinePlan.Depth(p.x, p.y - Step));
            return way.sqrMagnitude < 1e-6f ? Vector2.up : way.normalized;
        }
    }
}
