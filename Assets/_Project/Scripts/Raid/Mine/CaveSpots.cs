using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the roof can come down: places in the middle of the tunnels, away from the exits, the arena and the rails. All of
    // it follows from MinePlan, so it moves along when a tunnel does.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CaveSpots
    {
        public const float WarnSeconds = 6f, Radius = 1.9f, Stagger = 0.12f;
        public const float FromExit = 12f, FromArena = 8f;
        const int Circles = 7, FewestCircles = 5;
        const float Along = 2.4f, Apart = 14f, FromRails = 5f, FromChamber = 3f;
        // the crate stands this far before the wall
        const float CrateRoom = 1.3f;

        public sealed class Spot
        {
            public string Tunnel;
            public Vector3 Middle, Way;
            public Vector3[] Circles;
            // the foot of the wall where the ore shows, the way from there into the tunnel, and the crate before it
            public Vector3 Seam, Out, Crate;
        }

        public static readonly IReadOnlyList<Spot> All = Find();

        static List<Spot> Find()
        {
            var found = new List<Spot>();
            foreach (MinePlan.Tunnel tunnel in MinePlan.Tunnels)
                for (int i = 1; i < tunnel.Points.Length; i++)
                {
                    Vector2 a = tunnel.Points[i - 1], b = tunnel.Points[i], way = (b - a).normalized;
                    float length = Vector2.Distance(a, b);
                    for (float s = 2f; s < length; s += 1f)
                    {
                        Vector2 p = a + way * s;
                        if (Free(found, p) && Make(tunnel, p, way) is Spot spot)
                            found.Add(spot);
                    }
                }
            return found;
        }

        static bool Free(List<Spot> found, Vector2 p)
        {
            foreach (Spot spot in found)
                if (Vector2.Distance(p, new Vector2(spot.Middle.x, spot.Middle.z)) < Apart)
                    return false;
            return true;
        }

        static Spot Make(MinePlan.Tunnel tunnel, Vector2 p, Vector2 way)
        {
            // the narrow way to the powder store is left alone
            if (tunnel.Width < 5f || !InTunnel(p))
                return null;
            // ore on the wall the camera sees: it looks towards +x and +z
            var side = new Vector2(way.y, -way.x);
            if (side.x + side.y < 0f)
                side = -side;
            float wall = 0f;
            while (wall < 6f && MinePlan.Depth(p.x + side.x * wall, p.y + side.y * wall) > 0.3f)
                wall += 0.1f;
            if (wall >= 6f)
                return null;

            var circles = new List<Vector3>();
            float swing = tunnel.Width * 0.5f - 1.4f;
            for (int i = 0; i < Circles; i++)
            {
                Vector2 c = p + way * ((i - Circles / 2) * Along) + side * (i % 2 == 0 ? swing : -swing);
                if (MinePlan.IsOpen(c.x, c.y, 0.8f) && Allowed(c))
                    circles.Add(new Vector3(c.x, 0f, c.y));
            }
            if (circles.Count < FewestCircles)
                return null;
            Vector2 seam = p + side * wall, crate = p + side * (wall - CrateRoom);
            return new Spot
            {
                Tunnel = tunnel.Id, Middle = new Vector3(p.x, 0f, p.y), Way = new Vector3(way.x, 0f, way.y), Circles = circles.ToArray(),
                Seam = new Vector3(seam.x, 0f, seam.y), Out = new Vector3(-side.x, 0f, -side.y), Crate = new Vector3(crate.x, 0f, crate.y)
            };
        }

        static bool InTunnel(Vector2 p)
        {
            foreach (MinePlan.Chamber c in MinePlan.Chambers)
            {
                float dx = (p.x - c.Center.x) / (c.Radius.x + FromChamber), dz = (p.y - c.Center.y) / (c.Radius.y + FromChamber);
                if (dx * dx + dz * dz < 1f)
                    return false;
            }
            return Allowed(p);
        }

        static bool Allowed(Vector2 p) =>
            Vector2.Distance(p, new Vector2(MinePlan.BossHome.x, MinePlan.BossHome.z)) > MinePlan.ArenaRadius + FromArena
            && Vector2.Distance(p, new Vector2(MinePlan.Lift.x, MinePlan.Lift.z)) > FromExit && GhostCourse.Beside(p.x, p.y) > FromRails;

        // when the rock of circle i lands
        public static float At(int circle) => WarnSeconds + circle * Stagger;
    }
}
