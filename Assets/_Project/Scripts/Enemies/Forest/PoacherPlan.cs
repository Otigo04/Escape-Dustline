using UnityEngine;

namespace Dustline.Enemies
{
    public enum PoacherAttack { None, Shot, Snare, Butt, Hounds, LightsOut }

    // What the Poacher does next, as plain C#. From far he shoots, against cover he throws his traps, close he strikes with
    // the butt of the rifle. From 65 % on he whistles for his dogs, from 30 % on the lights go out.
    public sealed class PoacherPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        public const float ButtReach = 3f;
        public const float ShotMin = 3f, ShotMax = 30f;
        public const float SnareMin = 4f, SnareMax = 14f;
        public const float ButtEvery = 2.4f, SnareEvery = 10f, HoundsEvery = 30f, LightsEvery = 25f;
        // the time to run from one cover to the next, shorter in the later phases
        static readonly float[] ShotEvery = { 4.5f, 4f, 3.6f };
        // after every attack at least this long nothing new begins
        public const float Breather = 0.8f;
        const int SameShot = 2;

        float nextAny, nextShot, nextSnare, nextButt, nextHounds, nextLights;
        int shots;
        bool begun;

        public PoacherAttack Last { get; private set; }

        // The player left and may come back: the fight begins like the first time.
        public void Reset()
        {
            begun = false;
            shots = 0;
            Last = PoacherAttack.None;
        }

        void Begin(float now)
        {
            begun = true;
            nextAny = now + Breather;
            nextShot = now + 1f;
            nextSnare = now + 4f;
            nextButt = nextHounds = nextLights = now;
        }

        public bool ButtReady(float now) => begun && now >= nextButt;

        // Call it in every frame in which he is free. hounds: his dogs are still alive. The attack counts from Done on.
        public PoacherAttack Next(float now, int phase, float distance, bool clearShot, bool hounds)
        {
            if (!begun)
                Begin(now);
            if (now < nextAny)
                return PoacherAttack.None;
            if (phase >= 2 && now >= nextLights)
                return PoacherAttack.LightsOut;
            if (phase >= 1 && !hounds && now >= nextHounds)
                return PoacherAttack.Hounds;
            if (distance <= ButtReach && now >= nextButt)
                return PoacherAttack.Butt;
            // needs no free line: it drives the player out from behind his cover
            bool snareReaches = distance >= SnareMin && distance <= SnareMax;
            bool tired = shots >= SameShot && snareReaches;
            if (snareReaches && Last != PoacherAttack.Snare && (now >= nextSnare || tired))
                return PoacherAttack.Snare;
            if (clearShot && distance >= ShotMin && distance <= ShotMax && now >= nextShot)
                return PoacherAttack.Shot;
            return snareReaches && now >= nextSnare ? PoacherAttack.Snare : PoacherAttack.None;
        }

        // The attack is over, landed or broken off.
        public void Done(PoacherAttack attack, float now, int phase)
        {
            if (attack == PoacherAttack.None)
                return;
            Last = attack;
            nextAny = now + Breather;
            shots = attack == PoacherAttack.Shot ? shots + 1 : attack == PoacherAttack.Snare ? 0 : shots;
            switch (attack)
            {
                case PoacherAttack.Shot: nextShot = now + ShotEvery[Mathf.Clamp(phase, 0, 2)] - PoacherMath.ShotWarn; break;
                case PoacherAttack.Snare: nextSnare = now + SnareEvery; break;
                case PoacherAttack.Butt: nextButt = now + ButtEvery; break;
                case PoacherAttack.Hounds: nextHounds = now + HoundsEvery; break;
                case PoacherAttack.LightsOut: nextLights = now + LightsEvery; break;
            }
        }
    }

    public static class PoacherMath
    {
        // seconds from the announcement to the damage
        public const float ShotWarn = 1.2f, ButtWarn = 0.9f, SnareWarn = 1f, LightsWarn = 1.4f;
        // for this long before the damage the warning no longer follows the player
        public const float ShotLock = 0.5f, ButtLock = 0.4f;
        public const float ButtRange = 3.5f, ButtDegrees = 100f;
        public const float ShotHalf = 0.5f, ShotLength = 40f;
        // the two traps lie this far apart
        public const float SnareApart = 3.2f;

        public static float WarnOf(PoacherAttack attack) => attack == PoacherAttack.Butt ? ButtWarn : ShotWarn;

        // A point on the circle around the player, a piece further round than where he is now. side: 1 or -1. Never
        // farther from home than reach.
        public static Vector3 Stalk(Vector3 self, Vector3 player, float radius, float side, Vector3 home, float reach)
        {
            Vector3 from = self - player;
            from.y = 0f;
            from = from.sqrMagnitude > 0.01f ? from.normalized : Vector3.forward;
            Vector3 goal = player + Quaternion.Euler(0f, 50f * side, 0f) * from * radius;
            goal.y = self.y;
            return Within(goal, home, reach);
        }

        public static Vector3 Within(Vector3 point, Vector3 home, float reach)
        {
            Vector3 away = point - home;
            away.y = 0f;
            if (away.sqrMagnitude <= reach * reach)
                return point;
            Vector3 edge = home + away.normalized * reach;
            edge.y = point.y;
            return edge;
        }

        // The second trap: beside the first one, seen from the thrower.
        public static Vector3 Beside(Vector3 spot, Vector3 thrower, float side)
        {
            Vector3 way = spot - thrower;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            return spot + new Vector3(way.z, 0f, -way.x) * (SnareApart * side);
        }
    }

    public enum HuntStep { Off, Vanishing, Prowl, Warn, Shown }

    // GaveUp: he found no way to attack and shows himself without one.
    public enum HuntEvent { None, Vanished, Announce, Strike, GaveUp, Over }

    // Lights out, as plain C#: he vanishes and attacks three times out of the dark. Every attack is announced, after each
    // one he can be seen for a moment, and he is never out of sight for longer than MostHidden.
    public sealed class PoacherHunt
    {
        public const int Strikes = 3;
        public const float ProwlMin = 1.8f, ProwlMax = 5f, ShownSeconds = 1.4f;
        // from here on he takes whatever attack fits
        const float Impatient = 3.2f;
        // bullets that were in the air when he vanished do not count
        public const float Grace = 0.45f;
        public const float MostHidden = ProwlMax + PoacherMath.ShotWarn;
        public const float ButtFrom = 2.9f, ShotFrom = 4f, ShotTo = 14f;

        float since, hiddenSince;
        bool buttFirst;

        public HuntStep Step { get; private set; }
        // the attack he wants or announces
        public PoacherAttack Attack { get; private set; }
        public int Done { get; private set; }

        public bool Hidden => Step == HuntStep.Prowl || Step == HuntStep.Warn;
        public float Age(float now) => now - since;
        // a hit now tears him out of the dark
        public bool CanBeTornOut(float now) => Hidden && now - hiddenSince >= Grace;

        // The butt and the rifle take turns, so three attacks always hold both.
        PoacherAttack Wanted => Done % 2 == 0 == buttFirst ? PoacherAttack.Butt : PoacherAttack.Shot;

        public void Begin(float now, bool startWithButt)
        {
            buttFirst = startWithButt;
            Done = 0;
            Attack = PoacherAttack.None;
            Go(HuntStep.Vanishing, now);
        }

        public void Stop()
        {
            Step = HuntStep.Off;
            Attack = PoacherAttack.None;
        }

        void Go(HuntStep step, float now)
        {
            Step = step;
            since = now;
        }

        static bool Reaches(PoacherAttack attack, float distance, bool clearShot) =>
            attack == PoacherAttack.Butt ? distance <= ButtFrom : clearShot && distance >= ShotFrom && distance <= ShotTo;

        // One frame. onScreen: he stands where the player could see him; nothing is announced outside the picture.
        public HuntEvent Tick(float now, float distance, bool clearShot, bool onScreen)
        {
            float age = Age(now);
            switch (Step)
            {
                case HuntStep.Vanishing:
                    return age >= PoacherMath.LightsWarn ? Vanish(now) : HuntEvent.None;

                case HuntStep.Prowl:
                    if (age < ProwlMin)
                        return HuntEvent.None;
                    if (onScreen)
                    {
                        PoacherAttack other = Attack == PoacherAttack.Butt ? PoacherAttack.Shot : PoacherAttack.Butt;
                        if (Reaches(Attack, distance, clearShot))
                            return Announce(Attack, now);
                        if (age >= Impatient && Reaches(other, distance, clearShot))
                            return Announce(other, now);
                    }
                    if (age < ProwlMax)
                        return HuntEvent.None;
                    Done++;
                    Go(HuntStep.Shown, now);
                    return HuntEvent.GaveUp;

                case HuntStep.Warn:
                    if (age < PoacherMath.WarnOf(Attack))
                        return HuntEvent.None;
                    Done++;
                    Go(HuntStep.Shown, now);
                    return HuntEvent.Strike;

                case HuntStep.Shown:
                    if (age < ShownSeconds)
                        return HuntEvent.None;
                    if (Done < Strikes)
                        return Vanish(now);
                    Stop();
                    return HuntEvent.Over;

                default:
                    return HuntEvent.None;
            }
        }

        HuntEvent Vanish(float now)
        {
            Attack = Wanted;
            hiddenSince = now;
            Go(HuntStep.Prowl, now);
            return HuntEvent.Vanished;
        }

        HuntEvent Announce(PoacherAttack attack, float now)
        {
            Attack = attack;
            Go(HuntStep.Warn, now);
            return HuntEvent.Announce;
        }
    }
}
