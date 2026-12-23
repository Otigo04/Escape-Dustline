using System;
using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum RushStop { Open, Column, Wall }

    // Where a rush ends: after so many metres, at this column (index) or at a wall.
    public readonly struct RushEnd
    {
        public readonly RushStop Stop;
        public readonly float Metres;
        public readonly int Column;

        public RushEnd(RushStop stop, float metres, int column = -1)
        {
            Stop = stop;
            Metres = metres;
            Column = column;
        }
    }

    // Times, ways and shapes of The Bullnuss' attacks. Flat, on the ground, seconds from the start of the attack. Nothing in
    // here knows a scene: what is solid comes in as a function.
    public static class BullnussMath
    {
        // ----- the hall -----

        const float HomeOf = 4f, OpenField = 15f;

        // The floor he fights on. Away from the town hall a square round his home.
        public static Rect Field(Vector3 home) =>
            BossMath.FlatDistance(home, OldTownPlan.BossHome) < HomeOf ? OldTownPlan.Arena : new Rect(home.x - OpenField, home.z - OpenField, 2f * OpenField, 2f * OpenField);

        public static bool Inside(Rect field, Vector3 at, float margin = 0f) =>
            at.x >= field.xMin + margin && at.x <= field.xMax - margin && at.z >= field.yMin + margin && at.z <= field.yMax - margin;

        public static Vector3 Clamp(Rect field, Vector3 at, float margin) =>
            new Vector3(Mathf.Clamp(at.x, field.xMin + margin, field.xMax - margin), at.y, Mathf.Clamp(at.z, field.yMin + margin, field.yMax - margin));

        // Metres from here to the edge of the field, less the margin. Whoever is outside already has no edge.
        public static float ToEdge(Rect field, Vector3 from, Vector3 way, float margin)
        {
            if (!Inside(field, from))
                return float.MaxValue;
            float x = way.x > 0.0001f ? (field.xMax - margin - from.x) / way.x : way.x < -0.0001f ? (field.xMin + margin - from.x) / way.x : float.MaxValue;
            float z = way.z > 0.0001f ? (field.yMax - margin - from.z) / way.z : way.z < -0.0001f ? (field.yMin + margin - from.z) / way.z : float.MaxValue;
            return Mathf.Max(0f, Mathf.Min(x, z));
        }

        // A shove slides speed / Brake metres (KnockbackReceiver). This much of it still ends inside.
        public const float Brake = 6.5f, ShoveMargin = 0.7f;

        public static float Shove(Rect field, Vector3 at, Vector3 way, float speed) => Mathf.Min(speed, ToEdge(field, at, way, ShoveMargin) * Brake);

        // ----- bull rush, stampede -----

        // he looks at the player until the last moment, then the lane lies still
        public const float RushWarn = 0.9f, RushLock = 0.45f, RushLength = 20f, RushSpeed = 13f, RushHalf = 1.2f, RushEndless = 60f;
        // so close to the middle of a column and he does not get past it
        public const float ColumnTouch = 1.5f, WallMargin = 1f, ColumnFuzz = 1.2f;
        public const float ColumnStun = 3.5f, WallStun = ColumnStun * 0.5f, LongStun = 5.25f, StunFactor = 1.5f;

        public const int StampedeRushes = 3;
        public const float StampedeWarn = 0.75f, StampedeSpeed = 14f;

        // free: how far nothing solid is in the way, columns included. length: RushEndless for the one that has to end somewhere.
        public static RushEnd Rush(Rect field, Vector3 from, Vector3 way, float length, float free, IReadOnlyList<Vector3> columns)
        {
            int hit = -1;
            float column = float.MaxValue;
            for (int i = 0; i < columns.Count; i++)
            {
                Vector3 to = columns[i] - from;
                to.y = 0f;
                float along = Vector3.Dot(to, way), side2 = to.sqrMagnitude - along * along;
                if (along <= 0f || side2 >= ColumnTouch * ColumnTouch)
                    continue;
                float at = Mathf.Max(0f, along - Mathf.Sqrt(ColumnTouch * ColumnTouch - side2));
                if (at >= column)
                    continue;
                column = at;
                hit = i;
            }
            float wall = Mathf.Min(free, ToEdge(field, from, way, WallMargin));
            // what the look ahead found may be the column itself
            if (hit >= 0 && column <= length && column <= wall + ColumnFuzz)
                return new RushEnd(RushStop.Column, column, hit);
            return wall <= length ? new RushEnd(RushStop.Wall, wall) : new RushEnd(RushStop.Open, length);
        }

        // How long he is dazed. A wall only counts when there is no column left, or at the end of the stampede.
        public static float Daze(RushStop stop, int columnsStanding, bool stampedeOver) =>
            stampedeOver ? LongStun : stop == RushStop.Column ? ColumnStun : stop == RushStop.Wall && columnsStanding == 0 ? WallStun : 0f;

        // The clip of the daze is as long as the longest one: the shorter ones leave out breaths in the middle, which all
        // look alike.
        public const float DazeBreath = 0.875f;

        public static float DazeClip(float age, float seconds) => age < DazeBreath ? age : age + LongStun - seconds;

        // stones from the tower: they fall on one side of the lane only, the other one is the way out
        public const int Stones = 2;
        public const float StoneWarn = 1.4f, StoneRadius = 1.7f, StoneAside = 3.6f, StoneAlong = 2.8f;

        public static Vector3 StoneSpot(int i, Vector3 player, Vector3 way, float side, float random01) =>
            player + PowdermanMath.Turned(way, 90f * side) * (StoneAside + i * 2.6f) + way * Mathf.Lerp(-StoneAlong, StoneAlong, random01);

        // ----- the nut -----

        public const float NutWarn = 0.8f, NutLock = 0.4f, NutLength = 14f, NutSpeed = 18f, NutHalf = 0.9f;
        public const float PullWarn = 0.65f, PullSpeed = 15f, PullBeyond = 1f;

        // Back to him by way of the player. If a column is in that way, straight home.
        public static void PullPath(Vector3 nut, Vector3 player, Vector3 hand, IReadOnlyList<Vector3> columns, List<Vector3> corners)
        {
            corners.Clear();
            corners.Add(nut);
            Vector3 way = player - nut;
            way.y = 0f;
            if (way.magnitude > 0.5f)
            {
                Vector3 through = player + way.normalized * PullBeyond;
                if (!Crosses(nut, through, columns) && !Crosses(through, hand, columns))
                    corners.Add(through);
            }
            corners.Add(hand);
        }

        const float ColumnHalf = 0.8f, NutBody = 0.45f;

        public static bool Crosses(Vector3 a, Vector3 b, IReadOnlyList<Vector3> columns)
        {
            for (int i = 0; i < columns.Count; i++)
                if (ToSegment(columns[i], a, b) < ColumnHalf + NutBody)
                    return true;
            return false;
        }

        // Flat distance of a point from a line between two points.
        public static float ToSegment(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 way = b - a, to = point - a;
            way.y = to.y = 0f;
            float length2 = way.sqrMagnitude;
            return length2 < 0.0001f ? to.magnitude : (to - way * Mathf.Clamp01(Vector3.Dot(to, way) / length2)).magnitude;
        }

        public static float Length(List<Vector3> corners)
        {
            float whole = 0f;
            for (int i = 1; i < corners.Count; i++)
                whole += BossMath.FlatDistance(corners[i - 1], corners[i]);
            return whole;
        }

        public static Vector3 Along(List<Vector3> corners, float metres)
        {
            for (int i = 1; i < corners.Count; i++)
            {
                float leg = BossMath.FlatDistance(corners[i - 1], corners[i]);
                if (metres <= leg && leg > 0.001f)
                    return Vector3.Lerp(corners[i - 1], corners[i], metres / leg);
                metres -= leg;
            }
            return corners[corners.Count - 1];
        }

        // ----- carousel -----

        public const float CarouselWarn = 1.25f, CarouselSeconds = 4f, CarouselTurn = 330f;
        public const float CarouselInner = 4f, CarouselOuter = 10f, CarouselNut = 1f;
        const float ChainShort = 6.5f, ChainLong = CarouselOuter - CarouselNut, ChainBreath = 2f;

        // How far out the nut flies at this second of the whirl: out and in again.
        public static float Chain(float age) => Mathf.Lerp(ChainShort, ChainLong, 0.5f - 0.5f * Mathf.Cos(age * 2f * Mathf.PI / ChainBreath));

        // Did the nut, going round to the right from one angle to the next, sweep over this point? Close to him everybody is
        // under the chain.
        public static bool CarouselHits(Vector3 centre, float fromDegrees, float toDegrees, float chain, Vector3 point)
        {
            float far = BossMath.FlatDistance(centre, point);
            if (far < CarouselInner || far > chain + CarouselNut)
                return false;
            float body = Mathf.Asin(Mathf.Min(1f, 0.4f / far)) * Mathf.Rad2Deg;
            float at = Mathf.Repeat(Bearing(centre, point) - (fromDegrees - body), 360f);
            return at <= toDegrees - fromDegrees + 2f * body;
        }

        // Degrees to the right of north.
        public static float Bearing(Vector3 from, Vector3 to) => PowdermanMath.SignedAngle(Vector3.forward, to - from);

        // ----- nutcracker -----

        // off the ground at Up, down again at the end of the warning; the shadow lies there from the start
        public const float CrackerWarn = 1.8f, CrackerUp = 0.5f, CrackerLead = 0.9f, CrackerHeight = 5.5f;
        public const float CrackerRadius = 5f, CrackerCore = 2.6f, CrackerEdge = 0.6f;
        public const int Cracks = 5;
        public const float CrackWarn = 0.65f, CrackSpeed = 11f, CrackLength = 11f, CrackHalf = 0.7f, CrackFirst = 1.4f;
        const float LandMargin = 1.6f, LandColumn = 2.3f;

        // Where he comes down: on the floor of the hall and beside a column, not in it.
        public static Vector3 Landing(Rect field, Vector3 wish, IReadOnlyList<Vector3> columns)
        {
            wish = Clamp(field, wish, LandMargin);
            for (int i = 0; i < columns.Count; i++)
            {
                Vector3 off = wish - columns[i];
                off.y = 0f;
                if (off.magnitude >= LandColumn)
                    continue;
                off = off.sqrMagnitude > 0.01f ? off.normalized : (new Vector3(field.center.x, 0f, field.center.y) - new Vector3(columns[i].x, 0f, columns[i].z)).normalized;
                wish = Clamp(field, new Vector3(columns[i].x, wish.y, columns[i].z) + (off.sqrMagnitude > 0.01f ? off : Vector3.forward) * LandColumn, LandMargin);
                // no room behind it: along the wall
                float deep = wish.z - columns[i].z, aside = wish.x - columns[i].x;
                if (deep * deep + aside * aside < LandColumn * LandColumn)
                    wish.x = columns[i].x + (aside < 0f ? -1f : 1f) * Mathf.Sqrt(Mathf.Max(0f, LandColumn * LandColumn - deep * deep));
            }
            return Clamp(field, wish, LandMargin);
        }

        // Share of the damage of the landing.
        public static float CrackerShare(float distance) => distance > CrackerRadius ? 0f : distance > CrackerCore ? CrackerEdge : 1f;

        // Five of them like a star, the first one at the player.
        public static Vector3 CrackWay(Vector3 toPlayer, int i) => PowdermanMath.Turned(toPlayer, i * 360f / Cracks);

        // How far a crack has run at this second after the landing.
        public static float CrackFront(float age) => Mathf.Clamp(CrackFirst + (age - CrackWarn) * CrackSpeed, 0f, CrackLength);

        // ----- hard shell -----

        public const float ShellClose = 0.5f, ShellSeconds = 5f, ShellTurn = 45f, ShellHalfAngle = 80f, ShellCreep = 1f;
        public const float BounceEvery = 0.09f, BounceSpeed = 11f, BounceShare = 0.35f, BounceMost = 9f;

        public static bool ShellStops(Vector3 forward, Vector3 toAttacker) =>
            new Vector2(toAttacker.x, toAttacker.z).sqrMagnitude > 0.0025f && Mathf.Abs(PowdermanMath.SignedAngle(forward, toAttacker)) <= ShellHalfAngle;

        // Off a round shell: straight back when it was hit in the middle, to the side when it was only grazed.
        public static Vector3 Bounce(Vector3 bullet, Vector3 centre, Vector3 hit)
        {
            Vector3 face = hit - centre;
            face.y = bullet.y = 0f;
            bullet.Normalize();
            if (face.sqrMagnitude < 0.0001f || Vector3.Dot(face, bullet) >= 0f)
                return -bullet;
            return Vector3.Reflect(bullet, face.normalized).normalized;
        }

        // ----- the bell -----

        public const int BellRings = 4;
        public const float BellWarn = 0.9f, BellGap = 1.7f, RingSpeed = 6f, RingReach = 40f, GapHalf = 30f, GapMin = 14f, GapMax = 24f;
        // the first gap is never farther from the player than this
        const float FirstGap = 20f;
        // so much floor has to lie in the gap: it never points at the near wall
        const float GapRoom = 13f;

        // The middles of the gaps of all rings, in degrees round the bell. Each one is near the one before, and they never
        // wander in one direction only: whoever aims for the middle of each gap gets through all of them on foot.
        public static void Gaps(Rect field, Vector3 bell, float player, System.Random random, float[] gaps)
        {
            float gap = player + Mathf.Lerp(-FirstGap, FirstGap, (float)random.NextDouble());
            bool right = random.Next(2) == 0;
            for (int i = 0; i < gaps.Length; i++)
            {
                gaps[i] = gap;
                if (i % 2 == 1 || i > 0 && random.Next(2) == 0)
                    right = !right;
                float step = (right ? 1f : -1f) * Mathf.Lerp(GapMin, GapMax, (float)random.NextDouble());
                if (Room(field, bell, gap + step) < GapRoom && Room(field, bell, gap - step) > Room(field, bell, gap + step))
                    right = !right;
                gap += right ? Mathf.Abs(step) : -Mathf.Abs(step);
            }
        }

        static float Room(Rect field, Vector3 bell, float degrees) => ToEdge(field, bell, PowdermanMath.Turned(Vector3.forward, degrees), 0f);

        public static bool InGap(Vector3 bell, float gap, Vector3 point) => Mathf.Abs(Mathf.DeltaAngle(Bearing(bell, point), gap)) <= GapHalf;

        // Did the ring run over this point between these two radii, and not with its gap?
        public static bool RingHits(Vector3 bell, float gap, float before, float now, Vector3 point)
        {
            float far = BossMath.FlatDistance(bell, point);
            return far > before && far <= now && !InGap(bell, gap, point);
        }

        // ----- doorman -----

        public const float DoormanWarn = 1f, DoormanLock = 0.5f, DoormanReach = 3.5f, DoormanDegrees = 100f, DoormanHold = 0.4f, DoormanRest = 2f;
        public const float TossSeconds = 0.9f, TossHeight = 2.4f, TossMost = 14f, TossLeast = 1.5f, TossGood = 9f, TossMargin = 1.4f, TossBody = 0.6f;
        static readonly float[] TossTurns = { 0f, 20f, -20f, 40f, -40f, 65f, -65f, 90f, -90f, 120f, -120f, 150f, -150f, 180f };

        // Where he throws somebody: across the hall, as straight ahead as it goes far enough. Never over the edge, never
        // through anything. free: metres without anything solid in this direction. Zero: nowhere.
        public static Vector3 Toss(Rect field, Vector3 from, Vector3 forward, Func<Vector3, float> free)
        {
            Vector3 best = Vector3.zero;
            float most = TossLeast;
            foreach (float turn in TossTurns)
            {
                Vector3 way = PowdermanMath.Turned(forward, turn);
                float far = Mathf.Min(TossMost, ToEdge(field, from, way, TossMargin), free(way) - TossBody);
                if (far <= most)
                    continue;
                most = far;
                best = way * far;
                if (far >= TossGood)
                    break;
            }
            return best;
        }

        // What to deal so that at least one point is left. factor: what armour and the like make of a hit.
        public static float NotTheLast(float damage, float left, float factor) => Mathf.Max(0f, Mathf.Min(damage, (left - 1f) / Mathf.Max(0.01f, factor)));

        // ----- shell shot -----

        public const int Splinters = 7;
        public const float ShotWarn = 1f, ShotSecond = 0.55f, ShotDegrees = 126f, SplinterSpeed = 10f, SplinterRange = 17f, SplinterRadius = 0.3f;

        // The second shoulder shoots into the gaps of the first.
        public static Vector3 Splinter(Vector3 forward, int volley, int i) =>
            BossMath.Fan(PowdermanMath.Turned(forward, volley * ShotDegrees / (Splinters - 1) * 0.5f), i, Splinters, ShotDegrees);
    }
}
