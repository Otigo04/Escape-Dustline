using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The round place Paulingo fights on.
    public readonly struct PaulingoArena
    {
        const float HomeOf = 4f, OpenField = 15f;
        // a shove slides speed / Brake metres (KnockbackReceiver)
        public const float Brake = 6.5f, ShoveMargin = 0.8f;

        public readonly Vector3 Centre;
        public readonly float Radius;
        // the plaza at the border: with the road for the car and the hydrants
        public readonly bool IsPlaza;

        public PaulingoArena(Vector3 home)
        {
            Centre = home;
            IsPlaza = BossMath.FlatDistance(home, CheckpointPlan.BossHome) < HomeOf;
            if (IsPlaza)
                Centre = new Vector3(CheckpointPlan.BossHome.x, home.y, CheckpointPlan.BossHome.z);
            Radius = IsPlaza ? CheckpointPlan.ArenaRadius : OpenField;
        }

        public bool Inside(Vector3 at, float margin = 0f) => BossMath.FlatDistance(at, Centre) <= Radius - margin;

        public Vector3 Clamp(Vector3 at, float margin)
        {
            Vector3 off = at - Centre;
            off.y = 0f;
            off = Vector3.ClampMagnitude(off, Mathf.Max(0f, Radius - margin));
            return new Vector3(Centre.x + off.x, at.y, Centre.z + off.z);
        }

        // Metres from here to the edge, less the margin. From outside there is no way at all.
        public float ToEdge(Vector3 from, Vector3 way, float margin)
        {
            Vector3 off = from - Centre;
            off.y = way.y = 0f;
            float r = Radius - margin;
            if (way.sqrMagnitude < 0.0001f || off.sqrMagnitude >= r * r)
                return 0f;
            way.Normalize();
            float along = Vector3.Dot(off, way);
            return Mathf.Max(0f, -along + Mathf.Sqrt(along * along + r * r - off.sqrMagnitude));
        }

        // This much of a shove still ends on the plaza.
        public float Shove(Vector3 at, Vector3 way, float speed) => Mathf.Min(speed, ToEdge(at, way, ShoveMargin) * Brake);
    }

    // Times, ways and shapes of Paulingo's attacks. Flat, on the ground, seconds from the start of the attack. Nothing in
    // here knows a scene. The contact times are those of his clips (BossMoves).
    public static class PaulingoMath
    {
        public const float StunSeconds = 3f, SoakedSeconds = 4f, StunClip = 4f, StunFactor = 1.5f, DazeBreath = 1.32f;

        // The clip of the daze is as long as the longest one: the shorter one leaves out a beat in the middle, which all
        // look alike.
        public static float DazeClip(float age, float seconds) => age < DazeBreath ? age : age + StunClip - seconds;

        // ----- bottles -----

        // held out to the side and glowing, thrown, down
        public const float ThrowWarn = 0.75f, ThrowLength = 1.4f, Flight = 0.9f, ThrowAgain = 1.05f, ArcHeight = 2.8f;
        public const float PoolRadius = 2.5f, PoolSeconds = 6f;

        public static Vector3 Arc(Vector3 from, Vector3 to, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += 4f * ArcHeight * t * (1f - t);
            return p;
        }

        public const float FanWarn = 0.9f, FanLength = 1.6f, FanRadius = 1.9f, FanStep = 5.4f, FanNear = 6.5f;

        // Where bottle i of so many comes down. aimed: where the player will be. The middle one is for him, the others lie
        // beside him on a bow round the thrower with a gap in between that a body fits through.
        public static Vector3 FanSpot(int i, int count, Vector3 thrower, Vector3 aimed)
        {
            Vector3 way = aimed - thrower;
            way.y = 0f;
            float far = way.magnitude;
            int off = i - count / 2;
            if (off == 0)
                return aimed;
            way = far > 0.01f ? way / far : Vector3.forward;
            float bow = Mathf.Max(FanNear, far);
            float turn = 2f * Mathf.Rad2Deg * Mathf.Asin(Mathf.Clamp01(FanStep * 0.5f / bow)) * off;
            Vector3 spot = thrower + PowdermanMath.Turned(way, turn) * bow;
            spot.y = aimed.y;
            return spot;
        }

        // ----- the aim -----

        const float BottleCone = 8f, DeadOn = 2f;
        public const float HydrantCone = 7f, LineBeside = 6f, FlyingFrom = 0.4f;

        // Is the bottle meant and not the man? Angles between the aim and the two of them. The aim only has to be nearer to
        // the bottle than to him: a thumb is not a rifle rest.
        public static bool MeansBottle(float toBottle, float toBody) => toBottle <= DeadOn && toBottle < toBody || toBottle <= BottleCone && toBottle < toBody - 1f;

        // Where a level aim crosses a line on the ground: metres along the line, or -1.
        public static float Crossing(Vector3 from, Vector3 aim, float range, IReadOnlyList<Vector3> line, float every)
        {
            float best = float.MaxValue, at = -1f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector3 a = line[i] - from, b = line[i + 1] - from, step = b - a;
                float cross = aim.x * step.z - aim.z * step.x;
                if (Mathf.Abs(cross) < 0.0001f)
                    continue;
                float far = (a.x * step.z - a.z * step.x) / cross, along = (a.x * aim.z - a.z * aim.x) / cross;
                if (far < 0.5f || far > range || far >= best || along < 0f || along > 1f)
                    continue;
                best = far;
                at = (i + along) * every;
            }
            return at;
        }

        // ----- whistle -----

        public const float WhistleCall = 0.7f, WhistleLength = 1.5f;
        const float CrewIn = 1.6f, CrewAside = 38f;

        // Over the edge of the plaza, on the far side from the player.
        public static Vector3 CrewSpot(int i, in PaulingoArena arena, Vector3 player, float random01)
        {
            Vector3 away = arena.Centre - player;
            away.y = 0f;
            away = away.sqrMagnitude > 1f ? away.normalized : PowdermanMath.Turned(Vector3.forward, random01 * 360f);
            float turn = CrewAside * (i % 2 == 0 ? 1f : -1f) + Mathf.Lerp(-18f, 18f, random01);
            return arena.Centre + PowdermanMath.Turned(away, turn) * (arena.Radius - CrewIn);
        }

        // ----- the wet line -----

        public const float FuseWarn = 0.5f, FuseLight = 0.5f, FuseLength = 1.1f, FuseShine = 1.2f;
        public const float FuseDegrees = 240f, FuseNear = 4.5f, FuseFar = 6.5f, FuseSpeed = 9.5f, LineStep = 0.5f, LineHalf = 0.7f;
        // the fire runs along it, and stays this long in every place
        public const float FireRuns = 16f, LineBurns = 1.6f;

        // The way he runs, a point every LineStep: round the player, but never all the way. Inside the plaza.
        public static void FusePath(Vector3 from, Vector3 player, float side, in PaulingoArena arena, List<Vector3> into)
        {
            into.Clear();
            Vector3 off = from - player;
            off.y = 0f;
            float start = off.magnitude, r = Mathf.Clamp(start, FuseNear, FuseFar);
            Vector3 centre = arena.Clamp(player, r + 1f);
            off = from - centre;
            off.y = 0f;
            start = off.magnitude;
            Vector3 way = start > 0.1f ? off / start : Vector3.forward;
            Vector3 last = from;
            into.Add(from);
            for (float turned = 1f; turned <= FuseDegrees; turned += 1f)
            {
                // onto the circle within the first sixth of it
                float radius = Mathf.Lerp(start, r, turned / 40f);
                Vector3 at = arena.Clamp(centre + PowdermanMath.Turned(way, turned * side) * radius, 0.8f);
                at.y = from.y;
                while (BossMath.FlatDistance(last, at) >= LineStep)
                {
                    last = Vector3.MoveTowards(last, at, LineStep);
                    into.Add(last);
                }
            }
        }

        // ----- smoke and sack -----

        public const float SmokeBurst = 0.5f, SmokeLength = 0.9f, SmokeLongest = 1.9f, SmokeSpeed = 8f, SmokeBeside = 2.1f;
        public const float SackWarn = 0.8f, SackLength = 1.6f, SackLock = 0.35f, SackReach = 3f, SackDegrees = 180f;

        // Where he comes out of the smoke: beside the player, on the side that has more room.
        public static Vector3 SmokeSpot(Vector3 boss, Vector3 player, in PaulingoArena arena, float side)
        {
            Vector3 way = player - boss;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            Vector3 aside = PowdermanMath.Turned(way, 90f * side);
            if (arena.ToEdge(player, aside, 1f) < SmokeBeside)
                aside = -aside;
            return arena.Clamp(player + aside * SmokeBeside, 1f);
        }

        // ----- hands up -----

        public const float HoldWarn = 1f, HoldSecond = 1.7f, HoldLength = 2.4f, HoldLock = 0.5f, HoldReach = 9f, HoldDegrees = 30f, HoldFull = 6f;

        // Lead spreads: from the middle of the cone on it takes less.
        public static float HoldShare(float metres) => metres <= HoldFull ? 1f : Mathf.Lerp(1f, 0.5f, Mathf.InverseLerp(HoldFull, HoldReach, metres));

        // ----- the car -----

        public const float SignalCall = 0.6f, SignalLength = 1.4f, CarWarn = 1.6f, CarSpeed = 26f, CarHalf = 1.9f, CarFront = 2.3f, CarBurns = 2.6f;
        // out of the trees in the east, off the quay in the west
        const float CarFrom = 146f, QuayAt = 67.5f, WaterAt = 60f;

        // seconds: since he called. It reaches the plaza no earlier than the lane has been shown for.
        public static float CarX(float seconds)
        {
            float edge = CheckpointPlan.BossHome.x + CheckpointPlan.ArenaRadius;
            return edge - CarSpeed * (seconds - CarWarn);
        }

        public static bool CarSeen(float seconds) => CarX(seconds) <= CarFrom;
        public static bool CarGone(float seconds) => CarX(seconds) <= WaterAt;

        // 0 on the road, below it once it is over the quay.
        public static float CarDrop(float x)
        {
            float past = Mathf.Max(0f, QuayAt - x) / CarSpeed;
            return -16f * past * past;
        }

        public static Vector3 CarAt(float seconds, float level)
        {
            float x = CarX(seconds);
            return new Vector3(x, level + CarDrop(x), CheckpointPlan.GetawayLane.center.y);
        }

        public static bool CarHits(Vector3 car, Vector3 point) => Mathf.Abs(point.z - car.z) <= CarHalf && Mathf.Abs(point.x - car.x) <= CarFront;

        // ----- ring of fire -----

        public const float RingWarn = 1.2f, RingCloses = 9f, RingEnd = 4.2f, RingEdge = 1f, RingHalf = 0.55f, RingGapHalf = 18f, RingAgain = 0.8f;
        const float RingWander = 34f;

        public static float RingRadius(in PaulingoArena arena, float age) =>
            Mathf.Lerp(arena.Radius - RingEdge, RingEnd, Mathf.Clamp01((age - RingWarn) / RingCloses));

        public static bool RingOver(float age) => age >= RingWarn + RingCloses;

        // Two ways out, opposite each other. They walk to and fro, slower than a player.
        public static float RingGap(int i, float age, float start) => start + 180f * i + RingWander * Mathf.Sin(age * 0.55f + i * 1.3f);

        public static bool InGap(float degrees, float age, float start) =>
            Mathf.Abs(Mathf.DeltaAngle(degrees, RingGap(0, age, start))) <= RingGapHalf || Mathf.Abs(Mathf.DeltaAngle(degrees, RingGap(1, age, start))) <= RingGapHalf;

        public static float Bearing(Vector3 centre, Vector3 at) => Mathf.Atan2(at.x - centre.x, at.z - centre.z) * Mathf.Rad2Deg;

        public static bool RingHits(in PaulingoArena arena, float age, float start, Vector3 at)
        {
            if (age < RingWarn || RingOver(age))
                return false;
            float far = BossMath.FlatDistance(arena.Centre, at);
            return Mathf.Abs(far - RingRadius(arena, age)) <= RingHalf && !InGap(Bearing(arena.Centre, at), age, start);
        }

        // ----- burning man -----

        public const float BurnWarn = 0.9f, BurnLength = 1.5f, ChargeWarn = 0.65f, ChargeLock = 0.3f, ChargeSpeed = 11f, ChargeFar = 12f, ChargeHalf = 1.2f, StepsBurn = 3f;
        public const int Charges = 3;

        // ----- last call -----

        public const float CrateWarn = 0.9f, CrateLength = 1.6f, RainFirst = 1.6f, RainEvery = 0.5f, RainStep = 2.9f, RainRow = 5.4f, RainRadius = 1.6f;
        public const int RainRows = 3, RainInRow = 4, RainBottles = RainRows * RainInRow;

        // Three rows across the way to the player, the middle one on him; the lanes between them stay free.
        public static Vector3 RainSpot(int i, Vector3 player, Vector3 way)
        {
            int row = i / RainInRow, place = i % RainInRow;
            Vector3 aside = PowdermanMath.Turned(way, 90f);
            return player + way * ((row - 1) * RainRow) + aside * ((place - (row == 1 ? 1f : (RainInRow - 1) * 0.5f)) * RainStep);
        }

        // Seconds after the throw. The row on the player comes last: he sees the other two first.
        public static float RainAt(int i)
        {
            int row = i / RainInRow;
            return RainFirst + RainEvery * (row == 1 ? 2 : row == 0 ? 0 : 1);
        }

        // ----- hydrants -----

        public const float WaterSeconds = 6f, WaterPause = 25f, WaterRadius = 6f;
    }
}
