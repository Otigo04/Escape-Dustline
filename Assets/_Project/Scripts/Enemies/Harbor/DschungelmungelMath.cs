using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The round clearing The Dschungelmungel fights on.
    public readonly struct MungelArena
    {
        const float HomeOf = 4f, OpenField = 15f;
        // a shove slides speed / Brake metres (KnockbackReceiver)
        public const float Brake = 6.5f, ShoveMargin = 0.8f;

        public readonly Vector3 Centre;
        public readonly float Radius;
        // his grove: with Old Gertrude and the trees he swings from
        public readonly bool IsGrove;

        public MungelArena(Vector3 home)
        {
            Centre = home;
            IsGrove = BossMath.FlatDistance(home, HarborPlan.BossHome) < HomeOf;
            if (IsGrove)
                Centre = new Vector3(HarborPlan.BossHome.x, home.y, HarborPlan.BossHome.z);
            Radius = IsGrove ? HarborPlan.ArenaRadius : OpenField;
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
            if (way.sqrMagnitude < 0.0001f || off.sqrMagnitude > r * r + 0.01f)
                return 0f;
            way.Normalize();
            float along = Vector3.Dot(off, way);
            return Mathf.Max(0f, -along + Mathf.Sqrt(Mathf.Max(0f, along * along + r * r - off.sqrMagnitude)));
        }

        public float Shove(Vector3 at, Vector3 way, float speed) => Mathf.Min(speed, ToEdge(at, way, ShoveMargin) * Brake);

        public Vector3 Gertrude => new Vector3(HarborPlan.GertrudeAt.x, Centre.y, HarborPlan.GertrudeAt.z);

        // Free of her teeth, and of this much more.
        public bool ClearOfGertrude(Vector3 at, float margin) => !IsGrove || BossMath.FlatDistance(at, Gertrude) >= MungelMath.BiteRadius + margin;
    }

    // Times, ways and shapes of his attacks. Flat, on the ground, seconds from the start of the attack. Nothing in here knows a
    // scene. The contact times are those of his clips (BossMoves).
    public static class MungelMath
    {
        public const float DazeFactor = 1.5f;

        // ----- lying and sitting there -----

        public const float StunClip = 5f, SlipClip = 5f, SlipRest = 2.5f, LianaRest = 3f, BushRest = 3f, NutRest = 2.6f, SpitRest = 2.6f, KingRest = 5f;
        // from here on everything in the middle of the clip repeats: his legs every half second, his head every 1.2 seconds
        const float SlipLoop = 1f, StunLoop = 1.2f, SlipEvery = 0.5f, StunEvery = 1.2f, Up = 3.8f;

        // The clips are as long as the longest rest: a shorter one leaves out whole rounds of the middle, and is up again in time.
        public static float DazeClip(bool slipped, float age, float seconds)
        {
            float from = DazeSkipsAt(slipped), every = slipped ? SlipEvery : StunEvery, lacks = Mathf.Max(0f, (slipped ? SlipClip : StunClip) - seconds);
            float skip = Mathf.Min(Mathf.Ceil(lacks / every - 0.001f), Mathf.Floor((Up - from) / every + 0.001f)) * every;
            return age < from ? age : age + skip;
        }

        public static float DazeSkipsAt(bool slipped) => slipped ? SlipLoop : StunLoop;

        // ----- coconuts -----

        public const float NutsWarn = 0.7f, NutsLength = 1.5f, NutFlight = 1.1f, NutRadius = 1.7f, NutBeside = 4.6f, NutHigh = 3.4f, NutShotFrom = 0.3f, NutCone = 7f;

        public static Vector3 Arc(Vector3 from, Vector3 to, float high, float t)
        {
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, to, t);
            p.y += 4f * high * t * (1f - t);
            return p;
        }

        // The first one is for the player, the others come down evenly round him, a body fits between any two of them.
        public static Vector3 NutSpot(int i, int count, Vector3 player, float turn)
        {
            if (i == 0)
                return player;
            float every = 360f / Mathf.Max(1, count - 1);
            return player + PowdermanMath.Turned(Vector3.forward, turn + every * (i - 1)) * NutBeside;
        }

        // ----- stampede -----

        public const float PawWarn = 0.9f, LaneWarn = 1f, LaneLock = 0.35f, ChargeFar = 14f, ChargeHalf = 1.3f, ChargeSpeed = 13f, ChargeEdge = 1.4f;
        // how near his way has to pass Old Gertrude, and how near a peel
        public const float SwallowReach = 2.6f, PeelReach = 1.2f;

        // Metres along the charge until something on the way has him, or -1.
        public static float Meets(Vector3 from, Vector3 way, float far, Vector3 thing, float reach)
        {
            Vector3 off = thing - from;
            off.y = 0f;
            float along = Vector3.Dot(off, way), beside = Mathf.Abs(off.x * way.z - off.z * way.x);
            if (beside > reach)
                return -1f;
            float at = Mathf.Max(0f, along - Mathf.Sqrt(reach * reach - beside * beside));
            return along < -reach || at > far ? -1f : at;
        }

        // ----- liana -----

        // off the ground, on the liana, off he goes, down. The warning is the time he hangs there
        public const float SwingUp = 0.35f, SwingHangs = 1.05f, SwingAims = 1.55f, SwingGo = 2.25f, SwingLand = 3.25f, SwingLength = 4f;
        public const float SwingWarn = SwingGo - SwingHangs, SwingHalf = 1.5f, SwingRing = 3f, SwingFar = 24f, SwingLeast = 9f, SwingIn = 1.6f, LianaHigh = 9.5f;
        const float HangHigh = 3.4f, SwingLow = 0.3f;
        public const float LetGo = 0.86f;

        // Share of the way, and how high his feet are; t from 0 to 1 while he swings.
        public static float SwingWay(float t) => 0.5f - 0.5f * Mathf.Cos(Mathf.PI * Mathf.Clamp01(t));

        public static float SwingHeight(float t)
        {
            t = Mathf.Clamp01(t);
            float x = 2f * SwingWay(t) - 1f, high = SwingLow + (HangHigh - SwingLow) * x * x;
            if (t <= LetGo)
                return high;
            float fall = (t - LetGo) / (1f - LetGo);
            return high * (1f - fall * fall);
        }

        public static float HangHeight(float age) => HangHigh * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SwingUp, SwingHangs, age));

        // The tree he takes: near to him, not over the player's head, with enough room to swing. -1: none.
        public static int Post(IReadOnlyList<Vector3> posts, in MungelArena arena, Vector3 boss, Vector3 player)
        {
            int best = -1;
            float least = float.MaxValue;
            for (int i = 0; i < posts.Count; i++)
            {
                Vector3 from = arena.Clamp(posts[i], SwingIn), way = player - from;
                way.y = 0f;
                if (way.magnitude < 5f || arena.ToEdge(from, way, SwingIn) < SwingLeast)
                    continue;
                float far = BossMath.FlatDistance(boss, from);
                if (far >= least)
                    continue;
                least = far;
                best = i;
            }
            return best;
        }

        // He does not land in Old Gertrude.
        public static float SwingReach(in MungelArena arena, Vector3 from, Vector3 way)
        {
            float far = Mathf.Min(SwingFar, arena.ToEdge(from, way, SwingIn));
            while (far > 2f && !arena.ClearOfGertrude(from + way * far, 0.8f))
                far -= 0.5f;
            return far;
        }

        // ----- drums -----

        public const float DrumWarn = 0.9f, DrumEvery = 0.55f, DrumLength = 3.4f, RingSpeed = 8f, RingFrom = 1.2f, RingThick = 0.45f, GapHalf = 20f, GapStep = 19f, GapAside = 12f, RingFar = 24f;
        public const int Beats = 4;
        public const int Fruits = 3;
        public const float FruitFlight = 1.5f, FruitRadius = 1.5f, FruitAside = 50f, MangoSeconds = 8f, MangoHeals = 25f, MangoReach = 0.9f;

        public static float BeatAt(int i) => DrumWarn + DrumEvery * i;

        public static float RingRadius(float sinceBeat) => RingFrom + RingSpeed * sinceBeat;

        // Degrees of the middle of every gap. bearing: where the player stands; steps: -1 to 1 for each wave.
        public static float Gap(int wave, float bearing, IReadOnlyList<float> steps)
        {
            float at = bearing + GapAside * (steps[0] < 0f ? -1f : 1f);
            for (int i = 1; i <= wave; i++)
                at += GapStep * Mathf.Clamp(steps[i], -1f, 1f);
            return at;
        }

        // Does the ring pass him between these two moments? half: of a gap a body has to be in.
        public static bool RingHits(Vector3 centre, Vector3 at, float before, float now, float gap)
        {
            float far = BossMath.FlatDistance(centre, at);
            if (far < before - RingThick || far > now + RingThick)
                return false;
            return Mathf.Abs(Mathf.DeltaAngle(PaulingoMath.Bearing(centre, at), gap)) > GapHalf;
        }

        // Where a fruit comes down: never on the way to the gaps. The last one is the mango.
        public static Vector3 FruitSpot(int i, in MungelArena arena, Vector3 boss, float gap, float random01)
        {
            float side = i % 2 == 0 ? 1f : -1f, turn = gap + side * (FruitAside + 55f * (i / 2) + 25f * random01);
            Vector3 way = PowdermanMath.Turned(Vector3.forward, turn);
            return arena.Clamp(boss + way * Mathf.Lerp(5f, 9f, random01), 2.5f);
        }

        // ----- roots -----

        public const float RootsWarn = 0.9f, RootsLength = 1.7f, RowDegrees = 24f, RootStep = 1.4f, RootsFrom = 2f, RootsTo = 12f, RootRuns = 16f, RootStays = 5f, RootHigh = 0.75f, RootHit = 0.85f, RootEdge = 2.6f, RootSpare = 1.25f;
        public const int Rows = 3;
        // every fourth piece of a row is missing, in every row another one
        const int RootGap = 4;

        public static Vector3 RowWay(int row, Vector3 way) => PowdermanMath.Turned(way, (row - 1) * RowDegrees);

        // The pieces of the hedge: where they stand and how far from him, which is when they come.
        public static void Roots(Vector3 boss, Vector3 way, in MungelArena arena, List<Vector3> into)
        {
            into.Clear();
            for (int row = 0; row < Rows; row++)
            {
                Vector3 along = RowWay(row, way);
                int piece = 0;
                for (float far = RootsFrom; far <= RootsTo; far += RootStep, piece++)
                {
                    Vector3 at = boss + along * far;
                    // near him the rows stand close together: only the middle one begins there
                    if (piece % RootGap == (row == 1 ? 3 : 1) || row != 1 && far < 4.5f || !arena.Inside(at, RootEdge) || !arena.ClearOfGertrude(at, 0.8f))
                        continue;
                    into.Add(at);
                }
            }
        }

        // ----- peels -----

        public const float PeelsWarn = 0.8f, PeelsLength = 1.5f, PeelFlight = 0.7f, PeelSeconds = 14f, PeelRadius = 0.6f, SlideFar = 3f, SlideSeconds = 0.5f, PeelNear = 4.5f, PeelFar = 7.5f, PeelSpare = 1.6f;
        public const int Peels = 8;

        public static Vector3 PeelSpot(int i, Vector3 boss, float turn) => boss + PowdermanMath.Turned(Vector3.forward, turn + 45f * i) * (i % 2 == 0 ? PeelNear : PeelFar);

        // May it lie there? Not under his feet, not at her teeth, not over the edge.
        public static bool PeelFits(Vector3 at, Vector3 player, in MungelArena arena) =>
            arena.Inside(at, 1f) && arena.ClearOfGertrude(at, SlideFar) && BossMath.FlatDistance(at, player) >= PeelSpare;

        // ----- whip and hug -----

        public const float WhipWarn = 1.3f, WhipLength = 2.1f, WhipReach = 9f, WhipDegrees = 270f, WhipLock = 0.9f, SafeAside = 90f;
        public const float PullSeconds = 0.35f, HugAt = 1.35f, HugLongest = 2.2f, HugEvery = 0.6f, HugBreaks = 20f;
        public const int HugStruggles = 3;

        // Where the three quarters look, so that the free one is beside the player and not behind him. side: which.
        public static Vector3 WhipWay(Vector3 toPlayer, float side) => PowdermanMath.Turned(toPlayer, side * (SafeAside - 180f));

        // ----- bushes -----

        public const float VanishAt = 0.6f, VanishLength = 0.9f, BushSeconds = 2.3f, BushGrows = 0.4f, BushFrom = 6f, BushCone = 8f, JumpWarn = 0.8f, JumpRing = 2.6f, JumpEnds = 0.7f, BlinkEvery = 0.75f, BlinkSeconds = 0.2f;
        public const int Bushes = 4;

        // Four round the player, all on the clearing and none on top of another.
        public static Vector3 BushSpot(int i, Vector3 player, float turn, in MungelArena arena)
        {
            Vector3 middle = arena.Clamp(player, BushFrom + 1.6f);
            // none in Old Gertrude's reach: all of them move on towards the middle
            for (int tries = 0; tries < 30 && !arena.ClearOfGertrude(middle, BushFrom + 0.5f); tries++)
                middle = Vector3.MoveTowards(middle, arena.Centre, 0.5f);
            return middle + PowdermanMath.Turned(Vector3.forward, turn + 90f * i) * BushFrom;
        }

        // Three of them blink. His do not.
        public static bool EyesOpen(int i, int his, float age) => i == his || Mathf.Repeat(age + 0.31f * i, BlinkEvery) > BlinkSeconds;

        // ----- rain -----

        public const float RainCall = 0.42f, RainEnds = 1.2f, RainWarn = 1.4f, RainSeconds = 6f, StreamHalf = 1.9f, StreamEvery = 7f, StreamPush = 3f, StreamDrip = 0.5f, StreamDamage = 3f, StreamEdge = 1.8f;
        public const int Streams = 5;

        // z of the middle of a stream, from the middle of the clearing. shift: -1 to 1.
        public static float StreamAt(int i, float shift) => (i - Streams / 2) * StreamEvery + shift * 1.5f;

        // Half the length of a stream inside the clearing.
        public static float StreamHalfLength(float z, float radius) => Mathf.Sqrt(Mathf.Max(0f, radius * radius - z * z));

        public static bool InStream(Vector3 at, in MungelArena arena, float shift)
        {
            for (int i = 0; i < Streams; i++)
                if (Mathf.Abs(at.z - arena.Centre.z - StreamAt(i, shift)) < StreamHalf)
                    return arena.Inside(at);
            return false;
        }

        // ----- king of the jungle -----

        public const float KingHop = 0.8f, VineWarn = 1.2f, VineUp = 1.3f, VineRing = 3.6f, Seat = 7.4f * 0.92f, VineScale = 0.92f, KingSeconds = 10f, KingFall = 0.55f, KingSink = 1f, BulbAt = 3.4f, BulbHealth = 45f, KingLandRing = 4f;
        public const int Bulbs = 3;
        public const int Arms = 5;
        public const float SeedAim = 1f, SeedEvery = 0.45f, SeedSpeed = 4.4f, SeedTurn = 12f, SeedFrom = 2f, SeedHit = 0.55f;
        public static int SeedVolleys => Mathf.FloorToInt((KingSeconds - SeedAim) / SeedEvery);

        // Degrees of an arm after so many seconds: slowly round, and back from the middle on.
        public static float ArmAt(int arm, float age, float turn)
        {
            float half = KingSeconds * 0.5f, gone = age < half ? age : KingSeconds - age;
            return turn + arm * 360f / Arms + SeedTurn * gone;
        }

        // Where the ball of this arm and volley is, flat from the foot of the vine. False: it does not fly (yet).
        public static bool Seed(int arm, int volley, float age, float turn, float radius, out Vector3 off)
        {
            float born = SeedAim + volley * SeedEvery, far = SeedFrom + (age - born) * SeedSpeed;
            off = PowdermanMath.Turned(Vector3.forward, ArmAt(arm, born, turn)) * far;
            return age >= born && far <= radius;
        }

        // ----- old Gertrude -----

        // from her middle: her stem is in the way of the first metre and a half
        public const float BiteRadius = 3.2f, StemRadius = 0.95f, BiteWarn = 0.55f, BiteDamage = 18f, ChewPlayer = 1f, SatedShort = 7f, SatedLong = 30f, ChewBoss = 4f, SpitSeconds = 0.8f, SpitFar = 12f, SpitPlayer = 7f, SpitHigh = 3f, SpitDamage = 160f;

        // Where she spits to: over the middle of the clearing.
        public static Vector3 SpitSpot(in MungelArena arena, float far)
        {
            Vector3 way = arena.Centre - arena.Gertrude;
            way.y = 0f;
            return arena.Gertrude + way.normalized * far;
        }

        // ----- parrot -----

        public const float ParrotAgain = 25f, ParrotGone = 7f, ParrotRest = 1.5f;
    }
}
