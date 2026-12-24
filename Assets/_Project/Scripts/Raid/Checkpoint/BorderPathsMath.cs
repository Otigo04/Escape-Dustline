using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The rules of the border of Checkpoint Zero as plain code: the alarm, the gate, the guns, the belt, the raft and the
    // escape line. No scene. Searchlights: SearchlightMath, mines: BorderMineMath.

    // A run over a distance that starts and stops softly.
    public readonly struct SoftRun
    {
        public readonly float Length, Speed, Up, Down, Seconds;

        // up, down: seconds until it is fast, and until it stands
        public SoftRun(float length, float speed, float up, float down)
        {
            Length = length;
            // too short to ever get that fast
            float most = 2f * length / Mathf.Max(0.0001f, up + down);
            Speed = Mathf.Min(speed, most);
            Up = up;
            Down = down;
            Seconds = length / Speed + (up + down) * 0.5f;
        }

        // meters after t seconds
        public float Along(float t)
        {
            t = Mathf.Clamp(t, 0f, Seconds);
            if (t < Up)
                return Speed * t * t / (2f * Up);
            float left = Seconds - t;
            if (left < Down)
                return Length - Speed * left * left / (2f * Down);
            return Speed * (t - Up * 0.5f);
        }
    }

    // ---------- the alarm ----------

    public enum AlarmPhase { Quiet, Ringing, Pause }

    // Rings for a while, then nothing sets it off for a while. Silenced: lights, alarm and guns are off, whatever happens.
    public sealed class AlarmClock
    {
        public AlarmPhase Phase { get; private set; }
        // seconds until the phase is over, 0 while it is quiet
        public float Left { get; private set; }
        public float SilentLeft { get; private set; }
        public bool Ringing => Phase == AlarmPhase.Ringing;
        public bool Silent => SilentLeft > 0f;
        public bool CanRaise => Phase == AlarmPhase.Quiet && !Silent;

        public bool Raise()
        {
            if (!CanRaise)
                return false;
            Phase = AlarmPhase.Ringing;
            Left = CheckpointPlan.AlarmSeconds;
            return true;
        }

        public void Silence(float seconds)
        {
            if (seconds <= 0f)
                return;
            SilentLeft = Mathf.Max(SilentLeft, seconds);
            if (!Ringing)
                return;
            Phase = AlarmPhase.Pause;
            Left = CheckpointPlan.AlarmPause;
        }

        public void Tick(float dt)
        {
            SilentLeft = Mathf.Max(0f, SilentLeft - dt);
            if (Phase == AlarmPhase.Quiet)
                return;
            Left -= dt;
            if (Left > 0f)
                return;
            bool rang = Ringing;
            Phase = rang ? AlarmPhase.Pause : AlarmPhase.Quiet;
            Left = rang ? CheckpointPlan.AlarmPause : 0f;
        }
    }

    // ---------- the gate ----------

    // Falls slowly and waits over the heads of whoever is below; only when nobody is left there it goes down and is solid.
    public sealed class GateMotion
    {
        public const float Height = 3.7f, HeadRoom = 2.3f, FallSeconds = 2.6f, RiseSeconds = 2f;
        // how far down it may come while somebody stands below
        public const float WaitsAt = 1f - HeadRoom / Height;

        // 0 up in the ceiling, 1 on the ground
        public float Down { get; private set; }
        // solid: nobody gets through
        public bool Blocks { get; private set; }
        public float Bottom => Height * (1f - Down);

        // occupied: somebody stands where it comes down. True in the moment it hits the ground.
        public bool Tick(float dt, bool wantsShut, bool occupied)
        {
            float before = Down;
            if (!wantsShut)
                Down = Mathf.Max(0f, Down - dt / RiseSeconds);
            else
            {
                float next = Mathf.Min(1f, Down + dt / FallSeconds);
                // not solid yet and somebody is below: no further than this
                if (!Blocks && occupied)
                    next = Mathf.Min(next, WaitsAt);
                Down = next;
            }
            Blocks = Down > WaitsAt + 0.0001f;
            return Down >= 1f && before < 1f;
        }
    }

    // ---------- the automatic guns ----------

    public static class TurretRules
    {
        public const float Range = 27f, HalfArc = 80f;
        // the barrel stands this far out over the edge of the wall when it fires
        const float Out = 0.5f;
        // the parapet is 0.5 m thick; so far from the outer side of the wall the foot of a gun has room
        const float FromTheEdge = 1.8f;

        public static Vector3 Facing(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        // Is it before the gun, not beside or behind it?
        public static bool InArc(Vector3 gun, float yaw, Vector3 target, float range = Range, float halfArc = HalfArc)
        {
            Vector3 to = target - gun;
            to.y = 0f;
            return to.sqrMagnitude > 0.25f && to.sqrMagnitude <= range * range && Vector3.Angle(Facing(yaw), to) <= halfArc;
        }

        // Turns a direction into the arc.
        public static Vector3 Clamp(float yaw, Vector3 direction, float halfArc)
        {
            direction.y = 0f;
            float off = Vector3.SignedAngle(Facing(yaw), direction, Vector3.up);
            return Facing(yaw + Mathf.Clamp(off, -halfArc, halfArc));
        }

        // Moves a gun in until it stands free behind the parapet.
        public static Vector3 BehindTheParapet(Vector3 gun)
        {
            gun.x = Mathf.Clamp(gun.x, CheckpointPlan.WallWest + FromTheEdge, CheckpointPlan.WallEast - FromTheEdge);
            return gun;
        }

        // Where a shot from the wall walk leaves the wall: past its parapet, so it does not hit its own wall.
        public static Vector3 PastTheEdge(Vector3 from, Vector3 direction)
        {
            direction.y = 0f;
            if (Mathf.Abs(direction.x) < 0.01f)
                return from;
            direction.Normalize();
            float edge = direction.x > 0f ? CheckpointPlan.WallEast + Out : CheckpointPlan.WallWest - Out;
            float way = (edge - from.x) / direction.x;
            return way > 0f ? from + direction * way : from;
        }
    }

    public enum TurretPhase { Sleep, Watch, Aim, Fire, Rest }

    // Sees somebody, aims at him with a line for everybody to see, stops following him, fires a few shots there, rests.
    public sealed class TurretCycle
    {
        public const float AimSeconds = 0.8f, FollowSeconds = 0.55f, ShotEvery = 0.11f, RestSeconds = 1.9f;
        public const int Salvo = 5;

        float left, nextShot;
        int shots;

        public TurretPhase Phase { get; private set; }
        // the aim still goes after the target; after that he can step out of the line
        public bool Follows => Phase == TurretPhase.Watch || Phase == TurretPhase.Aim && left > AimSeconds - FollowSeconds;
        public float AimShare => Phase == TurretPhase.Aim ? 1f - Mathf.Clamp01(left / AimSeconds) : Phase == TurretPhase.Fire ? 1f : 0f;

        // True when a shot leaves the barrel now.
        public bool Tick(float dt, bool awake, bool sees)
        {
            if (!awake)
            {
                Phase = TurretPhase.Sleep;
                return false;
            }
            switch (Phase)
            {
                case TurretPhase.Sleep:
                    Phase = TurretPhase.Rest;
                    left = RestSeconds;
                    return false;
                case TurretPhase.Watch:
                    if (sees)
                    {
                        Phase = TurretPhase.Aim;
                        left = AimSeconds;
                    }
                    return false;
                case TurretPhase.Aim:
                    if (Follows && !sees)
                    {
                        Phase = TurretPhase.Watch;
                        return false;
                    }
                    left -= dt;
                    if (left <= 0f)
                    {
                        Phase = TurretPhase.Fire;
                        shots = Salvo;
                        nextShot = 0f;
                    }
                    return false;
                case TurretPhase.Fire:
                    nextShot -= dt;
                    if (nextShot > 0f)
                        return false;
                    nextShot = ShotEvery;
                    if (--shots <= 0)
                    {
                        Phase = TurretPhase.Rest;
                        left = RestSeconds;
                    }
                    return true;
                default:
                    left -= dt;
                    if (left <= 0f)
                        Phase = TurretPhase.Watch;
                    return false;
            }
        }
    }

    // ---------- the guns for the player ----------

    // Fires for ManSeconds, then it has to cool down; whoever leaves early waits less.
    public sealed class GunHeat
    {
        public const float ManSeconds = 12f, CoolSeconds = 40f, LeastCool = 6f;

        public bool Manned { get; private set; }
        public float Used { get; private set; }
        public float CoolLeft { get; private set; }
        public bool Ready => !Manned && CoolLeft <= 0f;

        public bool Man()
        {
            if (!Ready)
                return false;
            Manned = true;
            Used = 0f;
            return true;
        }

        public void Leave()
        {
            if (!Manned)
                return;
            Manned = false;
            CoolLeft = Mathf.Max(LeastCool, CoolSeconds * Mathf.Clamp01(Used / ManSeconds));
        }

        // True in the moment it is too hot.
        public bool Tick(float dt)
        {
            if (!Manned)
            {
                CoolLeft = Mathf.Max(0f, CoolLeft - dt);
                return false;
            }
            Used += dt;
            if (Used < ManSeconds)
                return false;
            Leave();
            return true;
        }
    }

    // ---------- the luggage belt ----------

    public sealed class BeltPath
    {
        public const float Speed = 2.5f * Dustline.World.Pace.Walk, RageSpeed = 6f, Top = 0.35f;
        // the last meters, where it sets everybody down
        const float SlowFrom = 1.8f, SlowSpeed = 1.4f;
        const float Pull = 0.9f;

        readonly Vector3[] points;
        readonly float[] starts;
        public readonly float Length, Width;

        public IReadOnlyList<Vector3> Points => points;

        public BeltPath(Vector3[] points, float width)
        {
            this.points = points;
            Width = width;
            starts = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                starts[i] = starts[i - 1] + (points[i] - points[i - 1]).magnitude;
            Length = starts[points.Length - 1];
        }

        int Leg(float along)
        {
            int leg = 0;
            while (leg < points.Length - 2 && along >= starts[leg + 1])
                leg++;
            return leg;
        }

        public Vector3 At(float along)
        {
            along = Mathf.Clamp(along, 0f, Length);
            int leg = Leg(along);
            return Vector3.Lerp(points[leg], points[leg + 1], (along - starts[leg]) / (starts[leg + 1] - starts[leg]));
        }

        public Vector3 Way(float along)
        {
            int leg = Leg(Mathf.Clamp(along, 0f, Length));
            return (points[leg + 1] - points[leg]).normalized;
        }

        public static float SpeedAt(float along, float length, bool raging)
        {
            float full = raging ? RageSpeed : Speed;
            return Mathf.Lerp(full, SlowSpeed, Mathf.Clamp01((along - (length - SlowFrom)) / SlowFrom));
        }

        // The place on the course nearest to a point, and how far beside it the point is. False: not over the belt.
        public bool Nearest(Vector3 p, out float along, out Vector3 aside)
        {
            along = 0f;
            aside = default;
            float best = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 leg = points[i + 1] - points[i], to = p - points[i];
                to.y = 0f;
                float length = leg.magnitude, t = Mathf.Clamp(Vector3.Dot(to, leg) / length, 0f, length);
                Vector3 off = to - leg / length * t;
                // at a corner the next leg wins, so nobody waits there for ever
                if (off.sqrMagnitude > best + 0.0001f)
                    continue;
                best = off.sqrMagnitude;
                along = starts[i] + t;
                aside = off;
            }
            return best <= Width * Width * 0.25f;
        }

        // Is somebody with his feet here carried? He may stand on it or hop a little, not walk below or above it.
        public bool Carries(Vector3 body, float feet, out float along, out Vector3 aside) =>
            Nearest(body, out along, out aside) & Mathf.Abs(feet - Top) < 0.45f;

        // How far it moves him in this time. It draws him softly to its middle, so it takes him round its corners.
        public Vector3 Step(float along, Vector3 aside, bool raging, float dt)
        {
            Vector3 step = Way(along) * (SpeedAt(along, Length, raging) * dt);
            float off = aside.magnitude;
            return off < 0.35f ? step : step - aside / off * (Pull * dt);
        }
    }

    // In the middle of the scanner people walk over the belt, from one ramp to the other. It hardly takes them along while
    // they do; whoever stands or walks with it rides on.
    public static class BeltCrossing
    {
        public const float X = (CheckpointPlan.WallWest + CheckpointPlan.WallEast) * 0.5f;
        // the opening is 2.4 m wide, and a little for whoever comes in at its edge
        public const float Half = 1.6f, Push = 0.25f;
        const float Walks = 0.8f;

        // Does the crossing touch the piece of 4 m with its middle here?
        public static bool Near(float pieceX) => Mathf.Abs(pieceX - X) < 2f + Half;

        // How much of its push the belt gives to somebody here. own: how he moves by himself, in m/s.
        public static float Share(float x, Vector3 own)
        {
            float across = Mathf.Abs(own.z);
            return Mathf.Abs(x - X) <= Half && across > Walks && across > Mathf.Abs(own.x) ? Push : 1f;
        }
    }

    // Has somebody been carried through the scanner? In at one side of the wall and out at the other without getting off.
    public sealed class ScannerRide
    {
        const float Grace = 0.5f;
        bool came;
        float off;

        public bool Inside { get; private set; }
        public bool Ridden { get; private set; }

        // True in the moment he comes in.
        public bool Tick(float dt, bool onBelt, float x)
        {
            off = onBelt ? 0f : off + dt;
            if (off > Grace)
            {
                came = Inside = false;
                return false;
            }
            if (x < CheckpointPlan.WallWest)
                came = true;
            Ridden |= came && x > CheckpointPlan.WallEast;
            bool inside = came && x >= CheckpointPlan.WallWest && x <= CheckpointPlan.WallEast;
            bool entered = inside && !Inside;
            Inside = inside;
            return entered;
        }
    }

    // One model of the belt: where it stands and which way round. Turned: by 180 degrees.
    public readonly struct BeltPiece
    {
        // Flat: straight, without a rail
        public enum Shape { End, Straight, Flat, Curve }

        public readonly Shape Kind;
        public readonly float X, Z;
        public readonly bool Turned;

        public BeltPiece(Shape kind, float x, float z, bool turned)
        {
            Kind = kind;
            X = x;
            Z = z;
            Turned = turned;
        }
    }

    // How the models of the belt lie together (docs/devlog/checkpoint/kit_places.json). They fit in this order only: every
    // cover plate hides the slack of its neighbour. Only LuggageBelt puts them up, the scene has none.
    public static class BeltPieces
    {
        // the slats repeat after this: meters on a straight piece, degrees in a curve
        public const float Pattern = 1f, CurvePattern = 22.5f, CurveRadius = 1.5f;
        // under the cover plates at both ends the suitcases come and go
        public const float FirstBagX = -62.5f, LastBagX = -8.5f;

        public static List<BeltPiece> All()
        {
            var all = new List<BeltPiece> { new BeltPiece(BeltPiece.Shape.End, -62f, 27f, false) };
            for (float x = -58f; x <= -38f; x += 4f)
                all.Add(new BeltPiece(BeltPiece.Shape.Straight, x, 27f, false));
            all.Add(new BeltPiece(BeltPiece.Shape.Curve, -34f, 27f, false));
            all.Add(new BeltPiece(BeltPiece.Shape.Curve, -33f, 24f, true));
            for (float x = -29f; x <= -13f; x += 4f)
                all.Add(new BeltPiece(BeltCrossing.Near(x) ? BeltPiece.Shape.Flat : BeltPiece.Shape.Straight, x, 24f, false));
            all.Add(new BeltPiece(BeltPiece.Shape.End, -9f, 24f, true));
            return all;
        }

        // Where the slats of a piece are after so many meters, always from 0 up to its pattern. A turned piece runs down.
        public static float Slide(float travel, bool turned)
        {
            float s = Mathf.Repeat(travel, Pattern);
            return turned ? Pattern - s : s;
        }

        public static float Turn(float travel, bool turned)
        {
            float s = Mathf.Repeat(travel / CurveRadius * Mathf.Rad2Deg, CurvePattern);
            return turned ? CurvePattern - s : s;
        }
    }

    // ---------- the raft ----------

    public sealed class RaftCrossing
    {
        public const float Seconds = 6f;
        float time = Seconds;

        // the bank it lies at or goes to: false west, true east
        public bool East { get; private set; }
        public bool Moving => time < Seconds;
        // 0 west, 1 east
        public float Share
        {
            get
            {
                float s = Mathf.SmoothStep(0f, 1f, time / Seconds);
                return East ? s : 1f - s;
            }
        }

        public bool Go()
        {
            if (Moving)
                return false;
            East = !East;
            time = 0f;
            return true;
        }

        // True in the moment it arrives.
        public bool Tick(float dt)
        {
            if (!Moving)
                return false;
            time = Mathf.Min(Seconds, time + dt);
            return !Moving;
        }
    }

    // ---------- the escape line ----------

    // The cable from the wall walk to the village, from mast to mast. The Eye stands on the straight way, so it goes around
    // it over a third mast.
    public sealed class LineRun
    {
        public const float Speed = 11f;
        // where the cable lies on a mast (Point_Cable of Place_CableMast), and how far below it the feet of a rider hang
        public const float MastCable = 5.88f, Hang = 2.6f;
        // up to the cable before it goes; that far off the ground he is over the parapet as well
        public const float HopSeconds = 0.55f;
        // so high the feet are above the ground of a mast
        public const float Rise = MastCable - Hang;
        // lets himself down over the last meters
        const float DropWithin = 4.5f;
        // a mast stands this far outside the tower
        const float MastOut = 3f;
        const float Through = 0.5f, Rounded = 1.6f;

        // on the ground, and where the feet hang
        readonly Vector3[] points, hung;
        readonly float[] starts;
        readonly SoftRun run;
        public readonly float Length, Seconds;
        public Vector3 From => points[0];
        public Vector3 To => points[points.Length - 1];
        // the ground under every mast
        public IReadOnlyList<Vector3> Points => points;

        public LineRun(params Vector3[] points)
        {
            this.points = points;
            hung = new Vector3[points.Length];
            starts = new float[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                hung[i] = points[i] + Vector3.up * Rise;
                if (i > 0)
                    starts[i] = starts[i - 1] + (hung[i] - hung[i - 1]).magnitude;
            }
            Length = starts[points.Length - 1];
            run = new SoftRun(Length, Speed, 0.8f, 0.8f);
            Seconds = run.Seconds + HopSeconds;
        }

        // From one end to the other, bent around a round tower when that stands in the way. The mast goes to the side the
        // camera looks from (-x, -z), so the ride stays in the picture.
        public static LineRun Around(Vector3 from, Vector3 to, Vector3 tower, float radius)
        {
            Vector3 straight = to - from, toTower = tower - from;
            straight.y = toTower.y = 0f;
            float t = Mathf.Clamp01(Vector3.Dot(toTower, straight) / straight.sqrMagnitude);
            if ((toTower - straight * t).magnitude > radius + 1.5f)
                return new LineRun(from, to);
            Vector3 a = (from - tower), b = (to - tower);
            a.y = b.y = 0f;
            // half way between the two directions, on the side of the camera
            Vector3 half = (a.normalized + b.normalized);
            if (half.sqrMagnitude < 0.0001f)
                half = Vector3.Cross(Vector3.up, straight);
            half.Normalize();
            if (half.x + half.z > 0f)
                half = -half;
            return new LineRun(from, new Vector3(tower.x, 0f, tower.z) + half * (radius + MastOut), to);
        }

        // How far the cable hangs through between two masts, share 0..1.
        public static float Sag(float share) => Through * 4f * share * (1f - share);

        Vector3 Straight(float along)
        {
            along = Mathf.Clamp(along, 0f, Length);
            int leg = 0;
            while (leg < points.Length - 2 && along >= starts[leg + 1])
                leg++;
            float share = (along - starts[leg]) / (starts[leg + 1] - starts[leg]);
            return Vector3.Lerp(hung[leg], hung[leg + 1], share) + Vector3.down * Sag(share);
        }

        public float Along(float t) => run.Along(t - HopSeconds);

        // where the feet are after t seconds
        public Vector3 Feet(float t)
        {
            float along = Along(t);
            // around the mast in a bow
            Vector3 at = (Straight(along - Rounded) + Straight(along) + Straight(along + Rounded)) / 3f;
            at = Vector3.Lerp(Straight(along), at, Mathf.Clamp01(Mathf.Min(along, Length - along) / Rounded));
            // up from the wall, and down to the ground at the end
            at.y = Mathf.Lerp(From.y, at.y, Mathf.SmoothStep(0f, 1f, t / HopSeconds));
            at.y = Mathf.Lerp(To.y, at.y, Mathf.SmoothStep(0f, 1f, (Length - along) / DropWithin));
            return at;
        }
    }
}
