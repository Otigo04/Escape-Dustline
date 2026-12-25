using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum MineZone { LampRoom, CartYard, CrystalGrotto, LiftHall, BlackLake, Chapel, BoneGallery, PowderStore, OreMill, GreatDark }

    // What happens once per raid, see MineEventPlan.
    public enum MineEvent { CaveIn, GhostTrain, CrystalSong, LampsOut }

    // The numbers of Hollow Mine that the layout, the mechanics, the boss and the models share (contract, see
    // docs/superpowers/specs/2026-12-25-hollow-mine-design.md). Everything else about the map is in MineLayout.
    // Meters, centered on (0, 0), +z is north, the camera looks from (-x, -z). One level at height 0, all of it underground:
    // chambers and tunnels cut out of solid rock. Whatever is not open is rock.
    public static class MinePlan
    {
        public const string MapId = "mine";
        public const string SceneName = Core.SceneNames.RaidMine;
        public const float Half = 72f;

        // An ellipse of open ground.
        public readonly struct Chamber
        {
            public readonly MineZone Zone;
            public readonly Vector2 Center, Radius;

            public Chamber(MineZone zone, float x, float z, float rx, float rz)
            {
                Zone = zone;
                Center = new Vector2(x, z);
                Radius = new Vector2(rx, rz);
            }
        }

        // An open way with round ends along its points.
        public readonly struct Tunnel
        {
            public readonly string Id;
            public readonly float Width;
            public readonly Vector2[] Points;

            public Tunnel(string id, float width, params Vector2[] points)
            {
                Id = id;
                Width = width;
                Points = points;
            }
        }

        public static readonly Chamber[] Chambers =
        {
            new Chamber(MineZone.LampRoom, -56f, -48f, 11f, 10f),
            new Chamber(MineZone.CartYard, -4f, -44f, 17f, 11f),
            new Chamber(MineZone.CrystalGrotto, 52f, -48f, 14f, 14f),
            new Chamber(MineZone.LiftHall, 0f, 2f, 14f, 13f),
            new Chamber(MineZone.BlackLake, -50f, 0f, 16f, 18f),
            new Chamber(MineZone.Chapel, 50f, -6f, 12f, 11f),
            new Chamber(MineZone.BoneGallery, -14f, 40f, 15f, 10f),
            new Chamber(MineZone.PowderStore, 6f, 63f, 6f, 5f),
            new Chamber(MineZone.OreMill, -52f, 50f, 13f, 12f),
            new Chamber(MineZone.GreatDark, 44f, 44f, 22f, 22f),
        };

        public static readonly Tunnel[] Tunnels =
        {
            new Tunnel("lamp_yard", 6f, new Vector2(-56f, -48f), new Vector2(-34f, -54f), new Vector2(-4f, -44f)),
            new Tunnel("yard_grotto", 6f, new Vector2(-4f, -44f), new Vector2(26f, -56f), new Vector2(52f, -48f)),
            new Tunnel("lamp_lake", 5f, new Vector2(-56f, -48f), new Vector2(-62f, -26f), new Vector2(-50f, 0f)),
            // the main haulage way: rails run through it from the yard to the lift
            new Tunnel("yard_lift", 7f, new Vector2(-4f, -44f), new Vector2(-10f, -22f), new Vector2(0f, 2f)),
            new Tunnel("lake_lift", 5f, new Vector2(-50f, 0f), new Vector2(-24f, -6f), new Vector2(0f, 2f)),
            new Tunnel("lift_chapel", 6f, new Vector2(0f, 2f), new Vector2(26f, -6f), new Vector2(50f, -6f)),
            new Tunnel("grotto_chapel", 5f, new Vector2(52f, -48f), new Vector2(62f, -28f), new Vector2(50f, -6f)),
            new Tunnel("lake_mill", 5f, new Vector2(-50f, 0f), new Vector2(-60f, 26f), new Vector2(-52f, 50f)),
            new Tunnel("mill_bones", 6f, new Vector2(-52f, 50f), new Vector2(-34f, 46f), new Vector2(-14f, 40f)),
            new Tunnel("lift_bones", 6f, new Vector2(0f, 2f), new Vector2(-8f, 22f), new Vector2(-14f, 40f)),
            new Tunnel("bones_powder", 4f, new Vector2(-14f, 40f), new Vector2(-4f, 56f), new Vector2(6f, 63f)),
            // the two ways to the arena
            new Tunnel("lift_dark", 7f, new Vector2(0f, 2f), new Vector2(16f, 24f), new Vector2(44f, 44f)),
            new Tunnel("chapel_dark", 6f, new Vector2(50f, -6f), new Vector2(56f, 12f), new Vector2(44f, 44f)),
        };

        // Black water in the lake chamber, an ellipse; nobody walks in it.
        public static readonly Vector2 LakeCenter = new Vector2(-54f, 3f), LakeRadius = new Vector2(8f, 9f);

        // The lift cage stands against the northern wall of its hall. The exit zone lies in front of it.
        public static readonly Vector3 Lift = new Vector3(2f, 0f, 11f);

        // The rails of the ghost train, from one blind end to the other.
        public static readonly Vector2[] Rails =
        {
            new Vector2(-36f, -54f), new Vector2(-4f, -44f), new Vector2(-10f, -22f), new Vector2(-3f, -4f)
        };

        // ----- the arena of the Lampman -----

        public static readonly Vector3 BossHome = new Vector3(44f, 0f, 46f);
        public const float ArenaRadius = 21f;
        public const float BossLeash = 30f;

        // One great rock in each corner, cover for the whole fight (MineArenaRock). They sink while Eternal Death lasts.
        public const float ArenaRockRadius = 2f, ArenaRockHeight = 3.2f;
        public static readonly Vector3[] ArenaRocks =
        {
            new Vector3(33f, 0f, 33f), new Vector3(55f, 0f, 33f), new Vector3(33f, 0f, 55f), new Vector3(55f, 0f, 55f)
        };

        // Where the stones of Eternal Death break out of the ground. No tall dressing within 2.5 m of any of these.
        public const float StoneRadius = 1.3f, StoneHeight = 2.8f;
        public static readonly Vector3[] EternalStones =
        {
            new Vector3(44f, 0f, 32f), new Vector3(56f, 0f, 41f), new Vector3(52f, 0f, 56f), new Vector3(37f, 0f, 57f), new Vector3(30f, 0f, 44f), new Vector3(35f, 0f, 38f)
        };

        // ----- open ground -----

        // How deep a point lies in the open, in meters: above 0 open ground, 0 the foot of the wall, below 0 rock.
        public static float Depth(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.NegativeInfinity;
            foreach (Chamber c in Chambers)
            {
                var d = new Vector2((x - c.Center.x) / c.Radius.x, (z - c.Center.y) / c.Radius.y);
                float share = d.magnitude;
                // exact on the rim and near enough elsewhere
                float slope = share < 1e-4f ? 0f : new Vector2(d.x / c.Radius.x, d.y / c.Radius.y).magnitude / share;
                float depth = share < 1e-4f ? Mathf.Min(c.Radius.x, c.Radius.y) : (1f - share) / slope;
                best = Mathf.Max(best, Mathf.Min(depth, Mathf.Min(c.Radius.x, c.Radius.y)));
            }

            foreach (Tunnel t in Tunnels)
                for (int i = 1; i < t.Points.Length; i++)
                    best = Mathf.Max(best, t.Width * 0.5f - Distance(p, t.Points[i - 1], t.Points[i]));
            return best;
        }

        public static bool IsOpen(float x, float z, float room = 0f) => Depth(x, z) >= room && !InLake(x, z, room);

        public static bool InLake(float x, float z, float room = 0f)
        {
            float dx = (x - LakeCenter.x) / (LakeRadius.x + room), dz = (z - LakeCenter.y) / (LakeRadius.y + room);
            return dx * dx + dz * dz < 1f;
        }

        public static Chamber Of(MineZone zone)
        {
            foreach (Chamber c in Chambers)
                if (c.Zone == zone)
                    return c;
            throw new KeyNotFoundException(zone.ToString());
        }

        static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            float t = way.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
            return Vector2.Distance(p, a + way * t);
        }
    }
}
