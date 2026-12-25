using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum AnnouncerAttack { None, Side, Still, Cover, Rest, DeadAir, News, Open }

    // What the Announcer reads out next, as plain C#: three announcements in changing order, then he sorts his papers (the glass
    // is open). At half his health Dead Air, once; from then on faster, and one of every four announcements is corrected.
    // At 15 % the Final Bulletin: a piece of news before each of the three.
    public sealed class AnnouncerPlan
    {
        public static readonly float[] Phases = { 0.5f, 0.15f };
        public const float Breather = 0.9f, FastBreather = 0.5f;
        public const int Block = 4, News = 4;
        const float FirstAttack = 1f;

        static readonly AnnouncerAttack[][] programme =
        {
            new[] { AnnouncerAttack.Side, AnnouncerAttack.Still, AnnouncerAttack.Cover, AnnouncerAttack.Rest },
            new[] { AnnouncerAttack.Cover, AnnouncerAttack.Side, AnnouncerAttack.Still, AnnouncerAttack.Rest },
            new[] { AnnouncerAttack.Still, AnnouncerAttack.Cover, AnnouncerAttack.Side, AnnouncerAttack.Rest }
        };
        static readonly AnnouncerAttack[] bulletin =
        {
            AnnouncerAttack.News, AnnouncerAttack.Side, AnnouncerAttack.News, AnnouncerAttack.Still, AnnouncerAttack.News, AnnouncerAttack.Cover, AnnouncerAttack.News, AnnouncerAttack.Rest
        };

        readonly System.Func<int, int> roll;
        AnnouncerAttack[] now;
        float ready;
        int step, round, said, wrong;
        bool begun, fast, deadDue, finalDue;

        // roll(n): a number from 0 to n - 1
        public AnnouncerPlan(System.Func<int, int> dice) => roll = dice;

        // The player was away: he begins his programme again. What the health has set off stays.
        public void Reset() => begun = false;

        public void PhaseStarts(int phase)
        {
            fast = true;
            if (phase == 1)
                deadDue = true;
            else
                finalDue = true;
        }

        public bool Reading => now == bulletin;

        public AnnouncerAttack Next(float time)
        {
            if (!begun)
            {
                begun = true;
                ready = time + FirstAttack;
                now = programme[0];
                step = round = said = 0;
            }
            if (time < ready)
                return AnnouncerAttack.None;
            if (deadDue)
                return AnnouncerAttack.DeadAir;
            if (finalDue)
            {
                finalDue = false;
                now = bulletin;
                step = 0;
            }
            return now[step];
        }

        // Asked once for every announcement: does he correct himself?
        public bool Corrects()
        {
            if (!fast)
                return false;
            if (said % Block == 0)
                wrong = roll(Block);
            return said++ % Block == wrong;
        }

        // began: what it was when it began. Shot out of a loudspeaker (Open) Dead Air is over like any other.
        public void Done(AnnouncerAttack began, float time)
        {
            ready = time + (fast ? FastBreather : Breather);
            if (began == AnnouncerAttack.DeadAir)
            {
                deadDue = false;
                return;
            }
            if (now == null || began != now[step] || ++step < now.Length)
                return;
            step = 0;
            now = programme[++round % programme.Length];
        }
    }

    public static class AnnouncerMath
    {
        // left or right of the line between the two: whoever stands on it needs one step to the good side
        public const float SideWarn = 1.5f, SideReach = 17f, SideEdge = 0.25f;
        // then every movement hurts, for a moment
        public const float StillWarn = 1.2f, StillSeconds = 1.1f, StillSpeed = 0.7f, StillGrace = 0.2f;
        // a wave from his feet; corrected it leaves only the middle
        public const float CoverWarn = 3f, CoverReach = 8f, RingNear = 4f, RingFar = 10f;
        // the correction comes so long after the announcement, and leaves so much time
        public const float CorrectAt = 0.9f, SideAfter = 1.6f, StillAfter = 1.3f, CoverAfter = 2f;
        public const float EndSeconds = 0.4f, RestSeconds = 2.6f, NewsSeconds = 1.7f, OpenSeconds = 4f;
        public const float GlassFactor = 0.2f, RestFactor = 1.1f, OpenFactor = 1.35f;
        public const float DeadSeconds = 18f, DeadHiss = 0.9f, DeadBeat = 1f, SpeakerHealth = 90f;
        // his voice comes down on the player meanwhile
        public const float DropFirst = 2f, DropEvery = 1.7f, DropWarn = 1.1f, DropRadius = 1.6f;

        public const float PlayerWalk = 4f * Pace.Walk;

        public static float Warn(AnnouncerAttack attack, bool corrected)
        {
            switch (attack)
            {
                case AnnouncerAttack.Side: return corrected ? CorrectAt + SideAfter : SideWarn;
                case AnnouncerAttack.Still: return corrected ? CorrectAt + StillAfter : StillWarn;
                case AnnouncerAttack.Cover: return corrected ? CorrectAt + CoverAfter : CoverWarn;
                default: return 0f;
            }
        }

        public static float Busy(AnnouncerAttack attack, bool corrected)
        {
            switch (attack)
            {
                case AnnouncerAttack.Side:
                case AnnouncerAttack.Cover: return Warn(attack, corrected) + EndSeconds;
                case AnnouncerAttack.Still: return Warn(attack, corrected) + StillSeconds + EndSeconds;
                case AnnouncerAttack.Rest: return RestSeconds;
                case AnnouncerAttack.News: return NewsSeconds;
                case AnnouncerAttack.DeadAir: return DeadSeconds;
                case AnnouncerAttack.Open: return OpenSeconds;
                default: return 0f;
            }
        }

        // Behind the armoured glass while he announces, open in between.
        public static bool Glass(AnnouncerAttack attack) => attack == AnnouncerAttack.Side || attack == AnnouncerAttack.Still || attack == AnnouncerAttack.Cover;

        public static float FactorOf(AnnouncerAttack attack) =>
            Glass(attack) ? GlassFactor : attack == AnnouncerAttack.Open ? OpenFactor : attack == AnnouncerAttack.Rest || attack == AnnouncerAttack.News ? RestFactor : 1f;

        // The middle of the side that is hit. line: from him to the player when he announces it.
        public static Vector3 SideOf(Vector3 line, bool right) => right ? new Vector3(line.z, 0f, -line.x).normalized : new Vector3(-line.z, 0f, line.x).normalized;

        public static bool SideHits(Vector3 boss, Vector3 side, Vector3 at)
        {
            Vector3 to = at - boss;
            to.y = 0f;
            return Vector3.Dot(to, side) > -SideEdge && to.sqrMagnitude <= SideReach * SideReach;
        }

        public static bool WaveHits(float distance, bool corrected) => corrected ? distance > RingNear && distance <= RingFar : distance <= CoverReach;

        // The side by its name on the screen. x: to the right, y: up the screen.
        public static string SideName(float x, float y) => Mathf.Abs(x) >= Mathf.Abs(y) * 0.8f ? x < 0f ? "left side" : "right side" : y > 0f ? "far side" : "near side";

        // What he has to say about this raid.
        public static string[] Bulletin(int dead, int silenced, bool lineman, bool weatherman) => new[]
        {
            dead == 0 ? "Tonight on the mountain: nobody dead. Yet." : dead == 1 ? "Tonight on the mountain: one dead." : $"Tonight on the mountain: {dead} dead.",
            silenced >= 3 ? "All three transmitters silenced." : silenced == 0 ? "All transmitters in good order." : $"{silenced} of three transmitters silenced.",
            lineman && weatherman ? "The Lineman is off the wire. The forecast is cancelled." : lineman ? "The Lineman is off the wire." : weatherman ? "The forecast is cancelled. For good." : "My colleagues are well. Thank you.",
            "And one visitor. Still standing."
        };
    }

    // The studio (SignalLayout places the same pieces, AnnouncerTests compares them).
    public static class AnnouncerArena
    {
        public const float Leash = 30f, SpeakerRing = 17.4f, ModelRing = 19.4f, SpeakersFrom = 60f;
        public const int Speakers = 3;
        public static readonly Vector3 Home = new Vector3(86f, 16f, 87f);

        public static Vector3 Speaker(Vector3 centre, int i, float ring) => centre + LinemanMath.Turned(Vector3.forward, SpeakersFrom + i * 120f) * ring;
    }
}
