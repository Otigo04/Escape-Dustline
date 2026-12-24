using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    public enum HazardPhase { Idle, Warn, Hot }

    // The numbers of one kind of hazard.
    public readonly struct HazardSpec
    {
        public readonly float PerSecond;   // damage per second while hot (0: pushes, or hits once per beat)
        public readonly float Blow;        // damage of a single hit (steam, press, train)
        public readonly float Warn, On, Period;
        public readonly bool Permanent;    // runs by itself: enemies take only a quarter
        public readonly bool Triggered;    // cold until something calls HazardZone.Trigger

        public HazardSpec(float perSecond, float blow, float warn, float on, float period, bool permanent, bool triggered)
        {
            PerSecond = perSecond;
            Blow = blow;
            Warn = warn;
            On = on;
            Period = period;
            Permanent = permanent;
            Triggered = triggered;
        }
    }

    // The rules of the Industrial Zone's hazards and events without a scene: beats, damage, doors, the train's way.
    public static class HazardMath
    {
        public const float Tick = 0.25f;
        public const float EnemyShare = 0.25f;
        public const float HeatGrace = 1.5f;
        public const float GasThickAfter = 3f;
        public const float GasThickFactor = 1.6f;
        public const float BeltSpeed = 1.6f * Dustline.World.Pace.Walk;
        public const float ExitDelay = 20f;
        // the period of a hazard that never stops
        const float Always = 0f;

        public static HazardSpec For(IndustrialLayout.HazardKind kind)
        {
            switch (kind)
            {
                case IndustrialLayout.HazardKind.SlagChannel: return new HazardSpec(14f, 0f, 2f, 8f, 0f, false, true);
                case IndustrialLayout.HazardKind.FurnaceHeat: return new HazardSpec(4f, 0f, 0f, 1f, Always, true, false);
                case IndustrialLayout.HazardKind.CastingLine: return new HazardSpec(10f, 0f, 1.5f, 5f, 18f, true, false);
                case IndustrialLayout.HazardKind.Transformer: return new HazardSpec(18f, 0f, 0.7f, 1.2f, 4f, true, false);
                case IndustrialLayout.HazardKind.Steam: return new HazardSpec(0f, 22f, 1f, 0.8f, 6f, true, false);
                case IndustrialLayout.HazardKind.Gas: return new HazardSpec(5f, 0f, 0f, 1f, Always, true, false);
                case IndustrialLayout.HazardKind.Press: return new HazardSpec(0f, 80f, 1.5f, 0.35f, 9f, false, true);
                case IndustrialLayout.HazardKind.Train: return new HazardSpec(0f, 120f, 5f, 11f, 0f, false, true);
                case IndustrialLayout.HazardKind.Fire: return new HazardSpec(10f, 0f, 0f, 1f, Always, true, false);
                default: return new HazardSpec(0f, 0f, 0f, 0f, 0f, true, false);
            }
        }

        // Each period starts with the warning, then it is hot, then quiet. A period of 0 never stops.
        public static HazardPhase Phase(float time, float warn, float on, float period)
        {
            if (on <= 0f)
                return HazardPhase.Idle;
            if (period <= 0f)
                return HazardPhase.Hot;
            float t = Mathf.Repeat(time, period);
            return t < warn ? HazardPhase.Warn : t < warn + on ? HazardPhase.Hot : HazardPhase.Idle;
        }

        public static bool Hot(float time, float warn, float on, float period) => Phase(time, warn, on, period) == HazardPhase.Hot;

        // The damage of one tick. Enemies take a quarter in zones that never stop, so squads do not wipe themselves out.
        public static float Damage(float perSecond, float tick, Team victim, bool permanent) =>
            perSecond * tick * (permanent && victim == Team.Enemy ? EnemyShare : 1f);

        // Full ticks since the last call, the same number at every frame rate.
        public static int Ticks(ref float clock, float dt)
        {
            clock += dt;
            int ticks = Mathf.FloorToInt(clock / Tick + 0.0001f);
            clock = Mathf.Max(0f, clock - ticks * Tick);
            return ticks;
        }

        // How much of the damage reaches somebody who has been inside for this long.
        public static float Exposure(IndustrialLayout.HazardKind kind, float inside)
        {
            if (kind == IndustrialLayout.HazardKind.FurnaceHeat)
                return inside >= HeatGrace ? 1f : 0f;
            if (kind == IndustrialLayout.HazardKind.Gas)
                return inside >= GasThickAfter ? GasThickFactor : 1f;
            return 1f;
        }

        public static bool Inside(Rect area, float radius, Vector3 point)
        {
            if (radius <= 0f)
                return point.x >= area.xMin && point.x <= area.xMax && point.z >= area.yMin && point.z <= area.yMax;
            float dx = point.x - area.center.x, dz = point.z - area.center.y;
            return dx * dx + dz * dz <= radius * radius;
        }

        // Flat distance to the edge of a zone, 0 inside.
        public static float Distance(Rect area, float radius, Vector3 point)
        {
            if (radius > 0f)
            {
                float cx = point.x - area.center.x, cz = point.z - area.center.y;
                return Mathf.Max(0f, Mathf.Sqrt(cx * cx + cz * cz) - radius);
            }
            float dx = Mathf.Max(0f, Mathf.Max(area.xMin - point.x, point.x - area.xMax));
            float dz = Mathf.Max(0f, Mathf.Max(area.yMin - point.z, point.z - area.yMax));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // The vault: the Foreman's death or a power failure opens it, and whoever is inside always gets out.
        public static bool VaultOpen(bool foremanDown, bool powered, bool playerInside) => foremanDown || !powered || playerInside;

        // An event that is due while the player stands at an exit, or while another one runs, comes 20 s later.
        public static float StartAt(float planned, float now, bool busy) => busy && now >= planned ? now + ExitDelay : planned;

        // How far the train still is from its stop (length: the whole way). It comes in fast and brakes evenly.
        public static float TrainWayLeft(float time, float seconds, float length)
        {
            float left = 1f - Mathf.Clamp01(time / seconds);
            return length * left * left;
        }

        // The gas cloud of the leak: from 4 to 12 m in 20 s.
        public static float LeakRadius(float time) => Mathf.Lerp(4f, 12f, Mathf.Clamp01(time / 20f));
    }
}
