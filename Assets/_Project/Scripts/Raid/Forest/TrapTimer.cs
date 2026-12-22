using UnityEngine;

namespace Dustline.Raid
{
    public enum TrapState { Gone, Arming, Armed, Firing, Sprung }

    // One trap as plain numbers: armed, set off by a step, strikes a moment later, and then it is used up.
    public struct TrapTimer
    {
        // how long a thrown one lies there before it falls apart, and how long a used one of those can be seen
        public const float ThrownSeconds = 20f, UsedSeconds = 4f;

        public TrapState State;
        public float Left;
        // was thrown: does not stay
        public bool Thrown;

        public static TrapTimer Laid => new TrapTimer { State = TrapState.Armed, Left = float.PositiveInfinity };

        public static TrapTimer Toss(float warnSeconds) => new TrapTimer { State = TrapState.Arming, Left = Mathf.Max(0.3f, warnSeconds), Thrown = true };

        // Somebody steps on it. True: it goes off.
        public bool Trigger(ForestLayout.TrapKind kind)
        {
            if (State != TrapState.Armed)
                return false;
            State = TrapState.Firing;
            Left = TrapRules.Delay(kind);
            return true;
        }

        // Shot or blown up: it snaps shut on nothing.
        public bool Disarm()
        {
            if (State != TrapState.Armed && State != TrapState.Arming)
                return false;
            Use();
            return true;
        }

        void Use()
        {
            State = TrapState.Sprung;
            Left = Thrown ? UsedSeconds : float.PositiveInfinity;
        }

        // True in the moment it strikes.
        public bool Tick(float dt)
        {
            if (State == TrapState.Gone)
                return false;
            Left -= dt;
            if (Left > 0f)
                return false;
            switch (State)
            {
                case TrapState.Arming:
                    State = TrapState.Armed;
                    Left = ThrownSeconds;
                    return false;
                case TrapState.Firing:
                    Use();
                    return true;
                default:
                    State = TrapState.Gone;
                    return false;
            }
        }
    }

    // What the three kinds do, and where. p: the body seen from the trap, in the trap's own directions.
    public static class TrapRules
    {
        public const float BearDamage = 25f, BearHold = 1.5f, NetHold = 2.5f, LogDamage = 40f;

        // from the step to the strike: the net and the log can be outrun
        public static float Delay(ForestLayout.TrapKind kind) => kind == ForestLayout.TrapKind.Bear ? 0.12f : kind == ForestLayout.TrapKind.Net ? 0.35f : 0.45f;

        public static float Damage(ForestLayout.TrapKind kind) => kind == ForestLayout.TrapKind.Bear ? BearDamage : kind == ForestLayout.TrapKind.Log ? LogDamage : 0f;

        public static float Hold(ForestLayout.TrapKind kind) => kind == ForestLayout.TrapKind.Bear ? BearHold : kind == ForestLayout.TrapKind.Net ? NetHold : 0f;

        public static bool SetsOff(ForestLayout.TrapKind kind, Vector2 p)
        {
            switch (kind)
            {
                case ForestLayout.TrapKind.Bear: return p.sqrMagnitude < 0.6f * 0.6f;
                case ForestLayout.TrapKind.Net: return p.sqrMagnitude < 0.9f * 0.9f;
                default: return Mathf.Abs(p.x) < 1.5f && Mathf.Abs(p.y) < 0.6f;
            }
        }

        public static bool Strikes(ForestLayout.TrapKind kind, Vector2 p)
        {
            switch (kind)
            {
                case ForestLayout.TrapKind.Bear: return p.sqrMagnitude < 0.9f * 0.9f;
                case ForestLayout.TrapKind.Net: return Mathf.Abs(p.x) < 1.2f && Mathf.Abs(p.y) < 1.2f;
                default: return Mathf.Abs(p.x) < 1.95f && Mathf.Abs(p.y) < 1.7f;
            }
        }

        // Does a shot along this line hit it?
        public static bool Hit(Vector2 from, Vector2 way, float range, Vector2 trap)
        {
            float along = Vector2.Dot(trap - from, way);
            return along > 0f && along < range && (from + way * along - trap).sqrMagnitude < 0.5f * 0.5f;
        }

        // How far the log is out, in degrees, this long after it was let go. 65: pulled back.
        public static float LogAngle(float since) => since <= 0f ? 65f : 65f * Mathf.Exp(-since * 0.9f) * Mathf.Cos(since * 3.6f);
    }
}
