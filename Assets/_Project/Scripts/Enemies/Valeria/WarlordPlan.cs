using UnityEngine;

namespace Dustline.Enemies
{
    public enum WarlordMove { None, Kick, Charge, Volley, Rally }

    // What the Scrap Warlord does next, as plain C#. He is the first boss of the game: three moves, every one announced
    // for about a second and with one clear answer. Close to him: the kick, step back. Farther off: the charge, step
    // aside and let him run into something. In between three grenades, keep moving. Below half his health everything
    // comes faster, and he calls his men once, where bosses do that (Calls). Where not, he gets furious instead.
    // Walking backwards and shooting is no way out (feedback 0.7.0): he keeps up (WalkPace), the charge comes sooner, goes
    // where the player is running to and is long enough to get there. The answer stays the same: out of the lane, sideways.
    public sealed class WarlordPlan
    {
        public const float KickWarn = 0.75f, ChargeWarn = 1.1f, VolleyWarn = 0.8f, RallyWarn = 1.2f;
        public const float KickReach = 2.4f, KickRadius = 3f;
        public const float ChargeSpeed = 10f, ChargeLength = 17f, ChargeWidth = 2f, ChargeStun = 2f;
        // from farther off he would not reach somebody who walks away
        public const float ChargeNearest = 3.2f, ChargeFarthest = 9f;
        // the lane turns with the player for so long, then it lies still
        public const float ChargeFollow = 0.35f;
        public const float StunFactor = 1.5f;
        public const int VolleyCount = 3;
        // apart on the line the player runs along: standing still is hit, and so is running straight on
        public const float VolleyApart = 3.4f, VolleyFarthest = 6.5f;
        // he shoots from in between; after that long without any of it he does something
        const float FirstAfter = 2.5f;

        static readonly float[] kickEvery = { 3.5f, 2.6f };
        static readonly float[] chargeEvery = { 8f, 5.5f };
        static readonly float[] volleyEvery = { 11f, 8f };

        // Walking away counts from this speed on (m/s along the line between them), at this distance, and after so many
        // seconds the next charge comes so much sooner.
        const float AwaySpeed = 1.5f, AwayFrom = 4f, AwaySeconds = 1.2f, AwaySooner = 3f, RunsAtMost = 4f;
        float away;

        // Off the edge of the picture he may neither shoot nor attack, and up and down that is only 7 m. So he takes long strides
        // from here on, a little faster than the player walks (3.1 m/s). Beyond 10 m RangedEnemy hurries by itself.
        public const float StrideFrom = 6f, StrideTo = 10f;
        static readonly float[] stride = { 3.6f, 4f };

        float nextKick, nextCharge, nextVolley;
        bool begun, enraged;

        // Set when a phase begins: do men come to him on this map, and if not, does he make up for it himself?
        public bool Calls, Furious;
        const float FuriousEvery = 0.8f;

        public static float WeaponPace(int phase) => phase > 0 ? 1.3f : 1f;
        public static float WalkPace(int phase) => phase > 0 ? 1.25f : 1.05f;

        // The same with the distance: moveSpeed is his own (EnemyDefinition.MoveSpeed).
        public static float WalkPace(int phase, float distance, float moveSpeed) => distance > StrideFrom && distance <= StrideTo && moveSpeed > 0.01f
            ? Mathf.Max(WalkPace(phase), stride[phase > 0 ? 1 : 0] / moveSpeed) : WalkPace(phase);

        // Is the player walking away from him? toward: the direction from him to the player.
        public static bool Leaves(Vector3 velocity, Vector3 toward, float distance) =>
            distance >= AwayFrom && velocity.x * toward.x + velocity.z * toward.z >= AwaySpeed;

        // Every frame of the fight.
        public void Watch(bool leaves, float dt) => away = leaves ? away + dt : Mathf.Max(0f, away - 2f * dt);
        public bool Hunts => away >= AwaySeconds;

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
            if (now >= nextCharge - (Hunts ? AwaySooner : 0f) && distance >= ChargeNearest && distance <= ChargeFarthest)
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

        // Where the lane of the charge points: at the player, or at the place where he meets one who walks away.
        // left: seconds until he runs.
        public static Vector3 ChargeAt(Vector3 from, Vector3 player, Vector3 velocity, float left)
        {
            Vector3 toward = player - from;
            toward.y = 0f;
            float distance = toward.magnitude;
            // a roll is over before he gets there
            velocity = Vector3.ClampMagnitude(new Vector3(velocity.x, 0f, velocity.z), RunsAtMost);
            return distance > 0.01f && Leaves(velocity, toward / distance, distance) ? EnemyAim.LeadPoint(from, player, velocity, ChargeSpeed, 1f, left) : player;
        }

        // Where grenade i of the volley goes: one at his feet, one where he is when it goes off if he runs on, one where he
        // comes from. fuse: seconds from the throw to the blast.
        public static Vector3 Spot(Vector3 player, Vector3 velocity, Vector3 toward, int i, float fuse)
        {
            velocity.y = 0f;
            Vector3 along = velocity.sqrMagnitude > 0.5f ? velocity.normalized : Vector3.Cross(Vector3.up, toward).normalized;
            return player + along * (i == 0 ? 0f : i == 1 ? Mathf.Clamp(velocity.magnitude * fuse, VolleyApart, VolleyFarthest) : -VolleyApart);
        }
    }
}
