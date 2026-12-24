using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum BarkKind
    {
        // the squad sees the player
        Spotted,
        // a noise or a squad mate's call
        Alerted,
        // lost sight, going to look
        Searching,
        Reloading,
        // the squad leader sends someone round
        Flank,
        // the one who goes round
        CoverMe,
        // the ones who stay and shoot
        Suppress,
        // a grenade is coming: always said, it is a warning
        Grenade,
        // a squad mate fell
        ManDown,
        Hurt,
        // the other faction is in sight (scavengers vs raiders)
        RivalRaiders,
        RivalScavengers,
        // a dead comrade was found (BodyWatch)
        Body
    }

    // When an enemy may shout: lively but never a wall of text. At most one line every GlobalGap seconds in the whole
    // raid, one per speaker every SpeakerGap, the same kind of line not more often than its own gap. A grenade warning
    // skips the global gap (it is the one line that must come). Plain C#, so it can be tested.
    public sealed class BarkLimiter
    {
        public const float GlobalGap = 1.3f;
        public const float SpeakerGap = 5f;
        public const float UrgentSpeakerGap = 1.5f;

        readonly float[] lastOfKind = new float[System.Enum.GetValues(typeof(BarkKind)).Length];
        float lastAny = float.NegativeInfinity;

        public BarkLimiter()
        {
            for (int i = 0; i < lastOfKind.Length; i++)
                lastOfKind[i] = float.NegativeInfinity;
        }

        public static bool IsUrgent(BarkKind kind) => kind == BarkKind.Grenade;

        // Seconds before the same kind of line may come again (from anyone).
        public static float KindGap(BarkKind kind)
        {
            switch (kind)
            {
                case BarkKind.Grenade: return 0f;
                case BarkKind.ManDown: return 2.5f;
                case BarkKind.Spotted: return 5f;
                case BarkKind.Reloading: return 6f;
                case BarkKind.Hurt: return 4f;
                case BarkKind.Flank:
                case BarkKind.CoverMe:
                case BarkKind.Suppress: return 3f;
                default: return 6f;
            }
        }

        // True if the line may be said now; then it is booked (speakerLast is the speaker's own time of its last line).
        public bool TryBark(ref float speakerLast, BarkKind kind, float now)
        {
            bool urgent = IsUrgent(kind);
            if (now - speakerLast < (urgent ? UrgentSpeakerGap : SpeakerGap))
                return false;
            if (!urgent && now - lastAny < GlobalGap)
                return false;
            if (now - lastOfKind[(int)kind] < KindGap(kind))
                return false;

            speakerLast = now;
            lastAny = now;
            lastOfKind[(int)kind] = now;
            return true;
        }
    }

    // Short shouted lines above an enemy's head (BarkBubbles), and an event for voice lines later (no audio assets yet).
    // Only enemies on the screen speak: a line nobody can read is noise.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Barks
    {
        static BarkLimiter limiter = new BarkLimiter();
        static int roll;

        // Hook for voice lines: what was said, by whom and where. Called after the text is shown.
        public static event System.Action<BarkKind, string, Vector3> Said;

        // Set by the raid: true while this one must not give himself away by a line.
        public static System.Func<RangedEnemy, bool> Hushed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            limiter = new BarkLimiter();
            Said = null;
            Hushed = null;
            roll = 0;
        }

        static readonly string[][] lines =
        {
            new[] { "There he is!", "Contact!", "Got eyes on him!", "Over there!" },
            new[] { "Heard something!", "What was that?", "Check it out!" },
            new[] { "Where'd he go?", "Lost him!", "Spread out, find him!" },
            new[] { "Reloading!", "Changing mag!", "Cover me, reloading!" },
            new[] { "Flank him!", "Go around!", "Take his side!" },
            new[] { "Cover me!", "Moving!", "Going around!" },
            new[] { "Keep him down!", "Suppressing!", "Pin him!" },
            new[] { "Grenade!", "Frag out!", "Fire in the hole!" },
            new[] { "Man down!", "We lost one!", "He's down!" },
            new[] { "I'm hit!", "Argh!", "Damn it!" },
            new[] { "Raiders!", "Raider scum!", "Raiders, shoot 'em!" },
            new[] { "Scavs!", "Clear out the scavs!", "Scav rats!" },
            new[] { "One of ours is dead!", "Body here!", "Who did this?", "Stay sharp!" }
        };

        // The line for a kind; pick cycles through the variants.
        public static string Line(BarkKind kind, int pick)
        {
            string[] set = lines[(int)kind];
            return set[(pick & 0x7fffffff) % set.Length];
        }

        public static Color ColorOf(BarkKind kind)
        {
            switch (kind)
            {
                case BarkKind.Grenade: return new Color(1f, 0.42f, 0.2f);
                case BarkKind.RivalRaiders:
                case BarkKind.RivalScavengers: return new Color(1f, 0.85f, 0.35f);
                case BarkKind.ManDown:
                case BarkKind.Body:
                case BarkKind.Hurt: return new Color(1f, 0.7f, 0.62f);
                default: return new Color(1f, 0.97f, 0.9f);
            }
        }

        // The rival line for an enemy of this faction that sees the other one.
        public static BarkKind RivalLine(Faction own) => own == Faction.Scavenger ? BarkKind.RivalRaiders : BarkKind.RivalScavengers;

        // Shouts if allowed. True if the line came.
        public static bool Say(RangedEnemy speaker, BarkKind kind)
        {
            if (speaker == null || speaker.Health == null || speaker.Health.IsDead || !Application.isPlaying)
                return false;
            Vector3 head = speaker.transform.position;
            // nobody shouts through a roof: it would show where he is (Raid.Houses)
            if (Hushed != null && Hushed(speaker))
                return false;
            if (!RangedEnemy.IsOnScreen(Camera.main, head, 0.02f))
                return false;

            float last = speaker.LastBark;
            if (!limiter.TryBark(ref last, kind, Time.time))
                return false;
            speaker.LastBark = last;

            string text = Line(kind, roll++);
            BarkBubbles.Show(speaker.transform, speaker.HeadHeight, text, ColorOf(kind), BarkLimiter.IsUrgent(kind));
            Said?.Invoke(kind, text, head);
            return true;
        }
    }
}
