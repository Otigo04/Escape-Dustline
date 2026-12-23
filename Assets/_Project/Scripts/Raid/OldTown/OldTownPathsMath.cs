using UnityEngine;

namespace Dustline.Raid
{
    // The rules of the ways of Old Tungelheim as plain functions: who jumps, how he flies, where he lands. No scene.
    public static class OldTownPathsMath
    {
        // ---------- the edge ----------

        // the mark is 1.2 m before the edge of the roof; how far before and behind it somebody counts as "at the edge"
        const float Before = 0.35f, Behind = 1.4f;
        const float Level = 0.7f;
        // the stick has to point across the edge, not along it (cosine, 40 degrees)
        const float Straight = 0.76f;
        const float Pushed = 0.5f;

        public static Vector3 Way(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            way.y = 0f;
            return way.normalized;
        }

        // Does somebody with his feet here, who walks this way, want to go from From to To? halfWidth: of the gap or the steps.
        public static bool Wants(Vector3 feet, Vector3 move, Vector3 from, Vector3 to, float halfWidth)
        {
            move.y = 0f;
            if (Mathf.Abs(feet.y - from.y) > Level || move.sqrMagnitude < Pushed * Pushed)
                return false;
            Vector3 way = Way(from, to);
            if (Vector3.Dot(move.normalized, way) < Straight)
                return false;
            float along = Vector3.Dot(feet - from, way);
            return along > -Before && along < Behind && Mathf.Abs(Aside(feet, from, way)) <= halfWidth;
        }

        // how far to the right of the way
        public static float Aside(Vector3 feet, Vector3 from, Vector3 way) => (feet.x - from.x) * way.z - (feet.z - from.z) * way.x;

        // From a place on a roof this way to the edge of the house, flat. 0 when there is no house.
        public static float EdgeAhead(Vector3 at, Vector3 way)
        {
            OldTownPlan.House? house = OldTownPlan.HouseAt(at.x, at.z);
            if (house == null)
                return 0f;
            Rect area = house.Value.Area;
            float x = Mathf.Abs(way.x) < 0.001f ? float.MaxValue : ((way.x > 0f ? area.xMax : area.xMin) - at.x) / way.x;
            float z = Mathf.Abs(way.z) < 0.001f ? float.MaxValue : ((way.z > 0f ? area.yMax : area.yMin) - at.z) / way.z;
            return Mathf.Min(x, z);
        }

        // ---------- landing ----------

        // The places to come down at, the best one first: where he comes straight across, the mark, further in, beside it.
        public const int Spots = 6;
        const float KeepAside = 0.7f;

        public static Vector3 Spot(int i, float aside, Vector3 way, Vector3 to)
        {
            var right = new Vector3(way.z, 0f, -way.x);
            switch (i)
            {
                case 0: return to + right * Mathf.Clamp(aside, -KeepAside, KeepAside);
                case 1: return to;
                case 2: return to + way * 0.8f;
                case 3: return to + way * 1.6f;
                case 4: return to + way * 0.6f + right * 1.1f;
                default: return to + way * 0.6f - right * 1.1f;
            }
        }

        // ---------- the jump across an alley ----------

        public const float JumpSeconds = 0.55f;
        // clears the railing (0.9 m) on both sides
        public const float JumpHeight = 1.7f;

        // u from 0 to 1. Always over the line between both ends, so never below the lower roof.
        public static Vector3 Jump(Vector3 from, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            Vector3 at = Vector3.Lerp(from, to, u);
            at.y += JumpHeight * 4f * u * (1f - u);
            return at;
        }

        // ---------- the drop onto an awning ----------

        public const float DropSeconds = 0.7f, AwningHeight = 2.85f;
        // the edge of the roof before the mark, and the middle of the cloth behind the wall (Town_Awning)
        public const float ToEdge = 1.2f, ClothOut = 1.37f;
        // the moment he hits the cloth
        public const float BounceAt = 0.6f;
        // up and over the railing first, then down
        const float DropHop = 3.7f, BounceHop = 0.9f;

        public static Vector3 AwningOf(Vector3 from, Vector3 to)
        {
            Vector3 at = from + Way(from, to) * (ToEdge + ClothOut);
            at.y = to.y + AwningHeight;
            return at;
        }

        public static Vector3 Drop(Vector3 from, Vector3 cloth, Vector3 to, float u)
        {
            u = Mathf.Clamp01(u);
            bool falls = u < BounceAt;
            float part = falls ? u / BounceAt : (u - BounceAt) / (1f - BounceAt);
            Vector3 at = falls ? Vector3.Lerp(from, cloth, part) : Vector3.Lerp(cloth, to, part);
            at.y += (falls ? DropHop : BounceHop) * 4f * part * (1f - part);
            return at;
        }

        // How deep the cloth hangs through at this moment, 0 to 1.
        public static float Sag(float u) => Mathf.Clamp01(1f - Mathf.Abs(u - BounceAt) / 0.14f);

        // ---------- the two maps ----------

        // Where a mark belongs on the minimap of somebody who is in the town or in the tunnel: at its place when it is in the
        // same world, else (through) at the stair that leads to it on the shortest way. False: not to be shown.
        public static bool Mark(Vector3 mark, Vector3 player, bool through, out Vector3 at)
        {
            at = mark;
            bool below = OldTownPlan.InTunnel(player);
            if (below == OldTownPlan.InTunnel(mark))
                return true;
            if (!through)
                return false;
            float best = float.MaxValue;
            foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
            {
                Vector3 here = below ? stair.Below : stair.Town, there = below ? stair.Town : stair.Below;
                float way = Flat(here - player) + Flat(there - mark);
                if (way >= best)
                    continue;
                best = way;
                at = here;
            }
            return true;
        }

        static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
    }

    // A slide along a cable: starts and stops softly, hangs through in the middle, and lifts the feet over the railings.
    public sealed class ZipMotion
    {
        public const float Speed = 9f, Hands = 2.3f;
        const float StartSeconds = 0.7f, StopSeconds = 0.4f;
        // the cable begins 2.65 m over the roof (Town_ZipPost)
        const float Lift = 0.35f, LiftWithin = 0.5f, Through = 0.8f;
        // he pulls his legs up over the railing
        const float OverRail = 1.05f, VaultHalf = 1.15f;
        // meters along the cable to the railing at its start and at its end, negative = there is none
        readonly float railFrom, railTo;
        // how much higher than the cable lets him hang there
        readonly float vaultFrom, vaultTo;

        public readonly Vector3 From, To;
        public readonly float Length, Seconds;

        public ZipMotion(Vector3 from, Vector3 to)
        {
            From = from;
            To = to;
            Length = (to - from).magnitude;
            Seconds = Length / Speed + (StartSeconds + StopSeconds) * 0.5f;
            Vector3 way = OldTownPathsMath.Way(from, to);
            // the cable goes down as well: longer than it is flat
            float slope = Length / new Vector2(to.x - from.x, to.z - from.z).magnitude;
            railFrom = OldTownPathsMath.EdgeAhead(from, way) * slope;
            railTo = to.y > 1f ? Length - OldTownPathsMath.EdgeAhead(to, -way) * slope : -10f;
            vaultFrom = Mathf.Max(0f, from.y + OverRail - Hanging(railFrom));
            vaultTo = to.y > 1f ? Mathf.Max(0f, to.y + OverRail - Hanging(railTo)) : 0f;
        }

        // meters after t seconds
        public float Along(float t)
        {
            t = Mathf.Clamp(t, 0f, Seconds);
            if (t < StartSeconds)
                return Speed * t * t / (2f * StartSeconds);
            float left = Seconds - t;
            if (left < StopSeconds)
                return Length - Speed * left * left / (2f * StopSeconds);
            return Speed * (t - StartSeconds * 0.5f);
        }

        // where the feet are
        public Vector3 Feet(float along)
        {
            along = Mathf.Clamp(along, 0f, Length);
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Min(along, Length - along) / LiftWithin);
            float over = Mathf.Max(vaultFrom * Over(along - railFrom), vaultTo * Over(along - railTo));
            return Cable(along) + Vector3.up * (Lift * lift - Hands - Lift + over);
        }

        // height of the feet of somebody who just hangs there
        float Hanging(float along) => Cable(along).y - Hands;

        static float Over(float fromEdge) => Mathf.Abs(fromEdge) >= VaultHalf ? 0f : Mathf.Pow(Mathf.Cos(fromEdge / VaultHalf * Mathf.PI * 0.5f), 2f);

        // the cable above him, for its picture
        public Vector3 Cable(float along)
        {
            float x = Mathf.Clamp01(along / Length);
            return Vector3.Lerp(From, To, x) + Vector3.up * (Hands + Lift - Through * 4f * x * (1f - x));
        }
    }

    // Keeps a way shut until whoever just used it has let go of the stick or turned: nobody runs up and down a stair for ever.
    public struct WayLatch
    {
        bool shut;
        float held;

        public void Shut()
        {
            shut = true;
            held = 0f;
        }

        // True once somebody has wanted it for this long.
        public bool Tick(float dt, bool wants, float seconds)
        {
            if (!wants)
            {
                shut = false;
                held = 0f;
                return false;
            }
            if (shut)
                return false;
            held += dt;
            return held >= seconds;
        }
    }
}
