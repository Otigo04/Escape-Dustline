using UnityEngine;

namespace Dustline.Enemies
{
    public enum WarlordMove { None, Kick, Charge, Volley, Rally }

    // What the Scrap Warlord does next, as plain C#. He is the first boss of the game: three moves, every one announced
    // for about a second and with one clear answer. Close to him: the kick, step back. Farther off: the charge, step
    // aside and let him run into something. In between three grenades, keep moving. Below half his health everything
    // comes faster, and he calls his men once, where bosses do that (Calls). Where not, he gets furious instead.
    public sealed class WarlordPlan
    {
        public const float KickWarn = 0.7f, ChargeWarn = 1f, VolleyWarn = 0.8f, RallyWarn = 1.2f;
        public const float KickReach = 2.4f, KickRadius = 3f;
        public const float ChargeSpeed = 8.5f, ChargeLength = 12f, ChargeWidth = 2f, ChargeStun = 2f;
        public const float ChargeNearest = 3.2f;
        public const float StunFactor = 1.5f;
        public const int VolleyCount = 3;
        // apart on the line the player runs along: standing still is hit, and so is running straight on
        public const float VolleyApart = 3.4f;
        // he shoots from in between; after that long without any of it he does something
        const float FirstAfter = 2.5f;

        static readonly float[] kickEvery = { 3.5f, 2.6f };
        static readonly float[] chargeEvery = { 8f, 5.5f };
        static readonly float[] volleyEvery = { 11f, 8f };

        float nextKick, nextCharge, nextVolley;
        bool begun, enraged;

        // Set when a phase begins: do men come to him on this map, and if not, does he make up for it himself?
        public bool Calls, Furious;
        const float FuriousEvery = 0.8f;

        public static float WeaponPace(int phase) => phase > 0 ? 1.3f : 1f;
        public static float WalkPace(int phase) => phase > 0 ? 1.25f : 1.05f;

        // clear: he sees the player and nothing solid stands in the way.
        public WarlordMove Next(float now, int phase, float distance, bool clear)
        {
            if (!begun)
            {
                begun = true;
                nextCharge = now + FirstAfter;
                nextVolley = now + FirstAfter * 2f;
            }
            if (phase > 0 && !enraged)
            {
                if (Calls)
                    return WarlordMove.Rally;
                enraged = true;
                if (Furious)
                {
                    nextCharge = Mathf.Min(nextCharge, now + 0.8f);
                    nextVolley = Mathf.Min(nextVolley, now + 1.6f);
                }
            }
            if (distance <= KickReach && now >= nextKick)
                return WarlordMove.Kick;
            if (!clear)
                return WarlordMove.None;
            if (now >= nextCharge && distance >= ChargeNearest && distance <= ChargeLength)
                return WarlordMove.Charge;
            if (now >= nextVolley && distance > KickReach)
                return WarlordMove.Volley;
            return WarlordMove.None;
        }

        public void Done(WarlordMove move, float now, int phase)
        {
            int p = Mathf.Clamp(phase, 0, 1);
            float pace = p > 0 && Furious ? FuriousEvery : 1f;
            switch (move)
            {
                case WarlordMove.Kick: nextKick = now + kickEvery[p]; break;
                case WarlordMove.Charge: nextCharge = now + chargeEvery[p] * pace; break;
                case WarlordMove.Volley: nextVolley = now + volleyEvery[p] * pace; break;
                case WarlordMove.Rally:
                    enraged = true;
                    // the men are his attack for a moment
                    nextCharge = Mathf.Max(nextCharge, now + 2f);
                    break;
            }
        }

        // Where grenade i of the volley goes: one at his feet, one where he is running to, one where he comes from.
        public static Vector3 Spot(Vector3 player, Vector3 velocity, Vector3 toward, int i)
        {
            velocity.y = 0f;
            Vector3 along = velocity.sqrMagnitude > 0.5f ? velocity.normalized : Vector3.Cross(Vector3.up, toward).normalized;
            return player + along * (i == 0 ? 0f : i == 1 ? VolleyApart : -VolleyApart);
        }
    }
}
