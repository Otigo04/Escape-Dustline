using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The ice of the lake as a grid of floes, without anything to look at (LakeIce shows it). Thin floes take a load from
    // whoever stands still, runs, shoots or blows something up on them; two stages of cracks show it, then the floe gives
    // way after a last warning, is a hole for a while and freezes over again. Firm floes never break: a row of them leads
    // from the east shore to the seaplane in the middle (ForestLayout.FirmIce), another one, different in every raid, from
    // the west.
    public sealed class LakeIceGrid
    {
        public const float Cell = 3f;
        public const int Columns = 21, Rows = 15;
        public const int Count = Columns * Rows;

        public const float StandSeconds = 2.5f;
        public const float WarnSeconds = 0.8f;
        public const float FrozenAfter = 40f;
        // load per second or per hit; 1 breaks it
        public const float StandLoad = 0.4f, RunLoad = 0.3f, ShotLoad = 0.1f;
        public const float ShotGap = 0.12f;
        const float Recover = 0.06f, RecoverAfter = 2f;
        // around the seaplane, so it can be searched in peace
        const float PlaneReach = 6.1f;

        enum Floe : byte { None, Firm, Thin, Breaking, Hole }

        readonly Floe[] floes = new Floe[Count];
        readonly float[] load = new float[Count], dwell = new float[Count], rest = new float[Count], timer = new float[Count], lastShot = new float[Count];
        readonly bool[] pressed = new bool[Count];
        readonly int[] stages = new int[Count];
        float time;

        // floes that look different since the last Step, and those that gave way in it
        public readonly List<int> Changed = new List<int>(Count);
        public readonly List<int> Broke = new List<int>(16);

        public LakeIceGrid(int seed)
        {
            for (int i = 0; i < Count; i++)
            {
                Vector2 c = Center(i);
                floes[i] = ForestPlan.OnThinIce(c.x, c.y) ? Floe.Thin : Floe.None;
                lastShot[i] = float.NegativeInfinity;
                if ((c - ForestPlan.LakeCenter).magnitude < PlaneReach)
                    floes[i] = Floe.Firm;
            }
            for (int i = 1; i < ForestLayout.FirmIce.Length; i++)
                Row(ForestLayout.FirmIce[i - 1], ForestLayout.FirmIce[i]);
            Row(ForestLayout.FirmIce[ForestLayout.FirmIce.Length - 1], ForestPlan.LakeCenter);
            Lead(new System.Random(seed));
            foreach (ForestLayout.ContainerSpot spot in ForestLayout.Containers)
                MakeFirm(spot.X, spot.Z);
            foreach (ValeriaLayout.Prop prop in ForestLayout.Props)
                Under(prop);
        }

        // All floes a line touches, side by side: over a corner nobody has to go.
        void Row(Vector2 a, Vector2 b)
        {
            int last = -1;
            float length = (b - a).magnitude;
            for (float at = 0f; at <= length + 0.1f; at += 0.2f)
            {
                Vector2 p = Vector2.Lerp(a, b, at / length);
                int i = IndexAt(p.x, p.y);
                if (i < 0 || i == last)
                    continue;
                if (last >= 0 && i % Columns != last % Columns && i / Columns != last / Columns)
                    Firm(last / Columns * Columns + i % Columns);
                Firm(i);
                last = i;
            }
        }

        void Firm(int index)
        {
            if (index >= 0 && floes[index] != Floe.None)
                floes[index] = Floe.Firm;
        }

        // The floes a model of the map stands on.
        void Under(ValeriaLayout.Prop prop)
        {
            foreach (Rect box in ForestKit.Footprint(prop.Piece))
                for (float x = box.xMin; ; x = Mathf.Min(x + 1f, box.xMax))
                {
                    for (float z = box.yMin; ; z = Mathf.Min(z + 1f, box.yMax))
                    {
                        Vector2 at = ForestLayout.Turn(new Vector2(x, z), prop.Yaw);
                        MakeFirm(prop.X + at.x, prop.Z + at.y);
                        if (z >= box.yMax)
                            break;
                    }
                    if (x >= box.xMax)
                        break;
                }
        }

        // To the west shore, with a few bends, side by side and never over a corner.
        void Lead(System.Random random)
        {
            double angle = (0.6 + random.NextDouble() * 0.8) * Math.PI;
            float dx = Mathf.Abs((float)Math.Cos(angle)), dz = Mathf.Abs((float)Math.Sin(angle));
            int sx = Math.Cos(angle) < 0.0 ? -1 : 1, sz = Math.Sin(angle) < 0.0 ? -1 : 1;
            int x = Columns / 2, z = Rows / 2;
            while (x >= 0 && z >= 0 && x < Columns && z < Rows && floes[z * Columns + x] != Floe.None)
            {
                floes[z * Columns + x] = Floe.Firm;
                if (random.NextDouble() * (dx + dz) < dx)
                    x += sx;
                else
                    z += sz;
            }
        }

        // What stands on the ice (a tent, a crate) stands on a firm floe.
        public void MakeFirm(float x, float z) => Firm(IndexAt(x, z));

        public static Vector2 Center(int index) => ForestPlan.LakeCenter +
            new Vector2((index % Columns - Columns / 2) * Cell, (index / Columns - Rows / 2) * Cell);

        // -1 outside of the grid
        public static int IndexAt(float x, float z)
        {
            int cx = Mathf.FloorToInt((x - ForestPlan.LakeCenter.x) / Cell + 0.5f) + Columns / 2, cz = Mathf.FloorToInt((z - ForestPlan.LakeCenter.y) / Cell + 0.5f) + Rows / 2;
            return cx < 0 || cz < 0 || cx >= Columns || cz >= Rows ? -1 : cz * Columns + cx;
        }

        public bool IsFloe(int index) => index >= 0 && floes[index] != Floe.None;
        public bool IsFirm(int index) => index >= 0 && floes[index] == Floe.Firm;
        public bool IsHole(int index) => index >= 0 && floes[index] == Floe.Hole;
        // gives way in a moment
        public bool IsBreaking(int index) => index >= 0 && floes[index] == Floe.Breaking;
        public bool CanBreak(int index) => index >= 0 && floes[index] >= Floe.Thin;
        // 0..1 through the last warning
        public float Warned(int index) => IsBreaking(index) ? 1f - Mathf.Clamp01(timer[index] / WarnSeconds) : 0f;

        // 0 whole, 1 and 2 cracks, 3 open water
        public int Stage(int index)
        {
            if (floes[index] == Floe.Hole)
                return 3;
            if (floes[index] == Floe.Breaking)
                return 2;
            return floes[index] != Floe.Thin || load[index] < 0.3f ? 0 : load[index] < 0.65f ? 1 : 2;
        }

        // Somebody is on it for this long. Call for every body, before Step.
        public void Stand(float x, float z, bool running, float dt)
        {
            int i = IndexAt(x, z);
            if (i < 0 || floes[i] != Floe.Thin)
                return;
            pressed[i] = true;
            dwell[i] += dt;
            if (running)
                Add(i, RunLoad * dt);
            else if (dwell[i] > StandSeconds)
                Add(i, StandLoad * dt);
        }

        // Somebody shoots, standing here. A whole magazine at once counts by time, not by round.
        public void Shot(float x, float z)
        {
            int i = IndexAt(x, z);
            if (i < 0 || floes[i] != Floe.Thin || time - lastShot[i] < ShotGap)
                return;
            lastShot[i] = time;
            Add(i, ShotLoad);
        }

        // An explosion: everything thin around it gives way, a little further out it cracks.
        public void Blast(float x, float z, float radius)
        {
            for (int i = 0; i < Count; i++)
            {
                if (floes[i] != Floe.Thin)
                    continue;
                float far = (Center(i) - new Vector2(x, z)).magnitude;
                if (far < radius)
                    Add(i, 1f);
                else if (far < radius + Cell)
                    Add(i, 0.35f);
            }
        }

        void Add(int i, float amount)
        {
            rest[i] = 0f;
            load[i] += amount;
            if (load[i] < 1f)
                return;
            load[i] = 1f;
            floes[i] = Floe.Breaking;
            timer[i] = WarnSeconds;
        }

        public void Step(float dt)
        {
            time += dt;
            Changed.Clear();
            Broke.Clear();
            for (int i = 0; i < Count; i++)
            {
                switch (floes[i])
                {
                    case Floe.Thin:
                        if (!pressed[i])
                            dwell[i] = 0f;
                        rest[i] += dt;
                        if (load[i] > 0f && rest[i] > RecoverAfter)
                            load[i] = Mathf.Max(0f, load[i] - Recover * dt);
                        break;
                    case Floe.Breaking:
                        timer[i] -= dt;
                        if (timer[i] > 0f)
                            break;
                        floes[i] = Floe.Hole;
                        timer[i] = FrozenAfter;
                        Broke.Add(i);
                        break;
                    case Floe.Hole:
                        timer[i] -= dt;
                        if (timer[i] > 0f)
                            break;
                        floes[i] = Floe.Thin;
                        load[i] = dwell[i] = rest[i] = 0f;
                        break;
                }
                pressed[i] = false;
                int stage = Stage(i);
                if (stage == stages[i])
                    continue;
                stages[i] = stage;
                Changed.Add(i);
            }
        }

        // The nearest place that holds: a firm floe or the shore. room: is it free there? Asked for one place after the
        // other, the nearest first. Always finds one; the last way out is the shore, asked or not.
        public Vector2 NearestFirm(float x, float z, Func<Vector2, bool> room)
        {
            var from = new Vector2(x, z);
            float beyond = -1f;
            for (int tries = 0; tries < 40; tries++)
            {
                float best = float.PositiveInfinity;
                Vector2 at = default;
                for (int i = 0; i < Count; i++)
                    if (floes[i] == Floe.Firm)
                        Closer(Center(i), from, beyond, ref best, ref at);
                for (int a = 0; a < ShorePoints; a++)
                    Closer(Shore(a), from, beyond, ref best, ref at);
                if (float.IsPositiveInfinity(best))
                    break;
                if (room == null || room(at))
                    return at;
                beyond = best;
            }
            Vector2 way = from - ForestPlan.LakeCenter;
            if (way.sqrMagnitude < 0.01f)
                way = Vector2.right;
            float share = ForestPlan.LakeShare(ForestPlan.LakeCenter.x + way.x, ForestPlan.LakeCenter.y + way.y);
            return ForestPlan.LakeCenter + way * (ShoreShare / share);
        }

        const int ShorePoints = 48;
        // on the ice that always holds, past the last thin floe
        const float ShoreShare = 0.95f;

        static Vector2 Shore(int step)
        {
            float a = step * Mathf.PI * 2f / ShorePoints;
            return ForestPlan.LakeCenter + new Vector2(Mathf.Cos(a) * ForestPlan.LakeRadius.x, Mathf.Sin(a) * ForestPlan.LakeRadius.y) * ShoreShare;
        }

        static void Closer(Vector2 candidate, Vector2 from, float beyond, ref float best, ref Vector2 at)
        {
            float far = (candidate - from).magnitude;
            if (far <= beyond || far >= best)
                return;
            best = far;
            at = candidate;
        }
    }
}
