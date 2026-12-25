using UnityEngine;

namespace Dustline.Enemies
{
    public enum BossKind { Foreman, Dynamo, Compactor, Reaper, Switchman, Poacher, Powderman, Bullnuss, Paulingo, Dschungelmungel, Warlord, Captain, Lampman, Lineman, Weatherman, Announcer }

    // The clips of the bosses (tools/blender/boss_anim.py). In BossClips a clip is called like the boss and the move:
    // Foreman_Slam.
    public enum BossMove
    {
        None,
        // endless
        Idle, Aim, Walk, Link,
        // the attacks
        Slam, Tap, Shift, Arc, Burst, Warn, Run, Stun, Magnet, Crane,
        Sweep, Throw, Catch, Dive, Leap, Harvest,
        Back, Points, Turn, Signal,
        Snipe, Snare, Butt, Whistle, Vanish,
        Roll, Drill, Clear, Horn, Fuse, Brace,
        Spin, Pound, Shell, Bell, Grab,
        Fan, HoldUp, Crate,
        Swing, Drum, Whip, King, Slip,
        // shared
        Roar, Rage, Shot, Hit, Death
    }

    // What the game has to know about a move.
    public readonly struct BossMoveInfo
    {
        // seconds from the start: the blow lands, the clip is over
        public readonly float Contact, Length;
        public readonly float FadeIn, FadeOut;
        // a move only starts over one of the same or a lower rank
        public readonly int Rank;
        // runs (or holds its last pose) until it is stopped
        public readonly bool Loop;
        // broken off with the attack it belongs to
        public readonly bool Attack;
        // the legs belong to it even while he moves
        public readonly bool WholeBody;

        public BossMoveInfo(float contact, float length, int rank, bool attack = false, bool loop = false, bool wholeBody = false, float fadeIn = 0.1f, float fadeOut = 0.15f)
        {
            Contact = contact;
            Length = length;
            Rank = rank;
            Attack = attack;
            Loop = loop;
            WholeBody = wholeBody;
            FadeIn = fadeIn;
            FadeOut = fadeOut;
        }
    }

    // The times of all moves. The contact of an attack is the warning time of its script: the blow is seen in the very
    // frame it hurts (BossMoveTests holds the two together).
    public static class BossMoves
    {
        public const int Count = (int)BossMove.Death + 1;

        // Way of one cycle (two steps) in metres of the model: CYCLES in boss_anim.py. Times the scale of the figure.
        public static float Cycle(BossKind boss, bool charging = false) =>
            charging ? boss == BossKind.Dschungelmungel ? 1.6667f : 2.4681f : boss == BossKind.Foreman ? 1.06f : boss == BossKind.Dynamo ? 1.1304f : boss == BossKind.Reaper || Moves(boss) == BossKind.Switchman ? 1f : Moves(boss) == BossKind.Poacher ? 0.8704f : boss == BossKind.Powderman || boss == BossKind.Bullnuss || boss == BossKind.Paulingo || boss == BossKind.Dschungelmungel ? 1f : 0.9259f;

        public static bool IsBase(BossMove move) => move >= BossMove.Idle && move <= BossMove.Link;

        // The first two bosses fight with the ordinary figure and have no clips of their own.
        public static bool HasClips(BossKind boss) => boss != BossKind.Warlord && boss != BossKind.Captain;

        public static bool HasBase(BossKind boss, BossMove move) => HasClips(boss) && IsBase(move) && (move != BossMove.Link || boss == BossKind.Dynamo);

        // Whose clips he moves with: the Lampman has the build and the hands of the Compactor, the lamp where the door is. The
        // Lineman holds his long gun like the Poacher, the Weatherman his umbrella like that door,
        // the Announcer his microphone stand like the lever of the Switchman.
        static BossKind Moves(BossKind boss) => boss == BossKind.Lampman || boss == BossKind.Weatherman ? BossKind.Compactor : boss == BossKind.Lineman ? BossKind.Poacher : boss == BossKind.Announcer ? BossKind.Switchman : boss;

        // The name of the clip, null if this boss has no such move.
        public static string Clip(BossKind boss, BossMove move) =>
            HasBase(boss, move) || TryGet(boss, move, out _) ? Moves(boss) + "_" + move : null;

        public static bool TryGet(BossKind boss, BossMove move, out BossMoveInfo info)
        {
            info = default;
            if (!HasClips(boss))
                return false;
            boss = Moves(boss);
            bool foreman = boss == BossKind.Foreman, dynamo = boss == BossKind.Dynamo, compactor = boss == BossKind.Compactor, reaper = boss == BossKind.Reaper, switchman = boss == BossKind.Switchman, poacher = boss == BossKind.Poacher, powderman = boss == BossKind.Powderman, bullnuss = boss == BossKind.Bullnuss, paulingo = boss == BossKind.Paulingo, mungel = boss == BossKind.Dschungelmungel;
            switch (move)
            {
                case BossMove.Slam when foreman: info = new BossMoveInfo(0.9f, 1.8f, 4, attack: true); return true;
                case BossMove.Tap when foreman: info = new BossMoveInfo(0.8f, 1.6f, 4, attack: true); return true;
                case BossMove.Shift when foreman: info = new BossMoveInfo(1.4f, 1.95f, 4, attack: true); return true;
                case BossMove.Arc when dynamo: info = new BossMoveInfo(0.6f, 1.05f, 4, attack: true, fadeIn: 0.08f); return true;
                case BossMove.Burst when dynamo: info = new BossMoveInfo(1.4f, 2.2f, 4, attack: true); return true;
                case BossMove.Warn when compactor || bullnuss || mungel: info = new BossMoveInfo(0.9f, 0.9f, 4, attack: true, loop: true); return true;
                case BossMove.Run when compactor || reaper || switchman || powderman || bullnuss || paulingo || mungel: info = new BossMoveInfo(0f, 0.6f, 4, attack: true, loop: true, wholeBody: true, fadeOut: 0.2f); return true;
                // not an attack: a blast does not wake him up
                case BossMove.Stun when compactor: info = new BossMoveInfo(0.06f, 2.5f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                case BossMove.Stun when reaper: info = new BossMoveInfo(0.06f, 2f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                case BossMove.Magnet when compactor: info = new BossMoveInfo(0.8f, 3.2f, 4, attack: true); return true;
                // the crane works while he fights on: an attack of his own goes first
                case BossMove.Crane when compactor: info = new BossMoveInfo(1.3f, 1.8f, 3); return true;
                case BossMove.Sweep when reaper: info = new BossMoveInfo(1f, 1.75f, 4, attack: true); return true;
                case BossMove.Back when reaper: info = new BossMoveInfo(0.9f, 1.55f, 4, attack: true); return true;
                case BossMove.Throw when reaper: info = new BossMoveInfo(0.9f, 1.6f, 4, attack: true); return true;
                case BossMove.Catch when reaper: info = new BossMoveInfo(0.35f, 0.95f, 4, attack: true); return true;
                case BossMove.Dive when reaper: info = new BossMoveInfo(0.5f, 0.5f, 4, attack: true, loop: true, wholeBody: true, fadeIn: 0.06f); return true;
                case BossMove.Leap when reaper: info = new BossMoveInfo(1.1f, 2f, 4, attack: true, wholeBody: true, fadeIn: 0.05f, fadeOut: 0.2f); return true;
                // over whatever stands between him and the player (BossBase)
                case BossMove.Leap when switchman || poacher || powderman || bullnuss || paulingo || mungel: info = new BossMoveInfo(1.1f, 2f, 4, attack: true, wholeBody: true, fadeIn: 0.05f, fadeOut: 0.2f); return true;
                case BossMove.Harvest when reaper: info = new BossMoveInfo(1.4f, 2.1f, 4, attack: true); return true;
                case BossMove.Sweep when switchman: info = new BossMoveInfo(1f, 1.75f, 4, attack: true); return true;
                case BossMove.Back when switchman: info = new BossMoveInfo(0.9f, 1.55f, 4, attack: true); return true;
                case BossMove.Points when switchman: info = new BossMoveInfo(0.6f, 1.4f, 4, attack: true); return true;
                case BossMove.Throw when switchman: info = new BossMoveInfo(0.9f, 1.6f, 4, attack: true); return true;
                case BossMove.Turn when switchman: info = new BossMoveInfo(0.8f, 1.7f, 4, attack: true); return true;
                case BossMove.Signal when switchman: info = new BossMoveInfo(0.5f, 1.9f, 4, attack: true); return true;
                // out of breath: the time to hurt him
                case BossMove.Stun when switchman: info = new BossMoveInfo(0.46f, 4f, 4, wholeBody: true); return true;
                case BossMove.Snipe when poacher: info = new BossMoveInfo(1.2f, 2.4f, 4, attack: true); return true;
                case BossMove.Snare when poacher: info = new BossMoveInfo(0.55f, 1.5f, 4, attack: true); return true;
                case BossMove.Butt when poacher: info = new BossMoveInfo(0.9f, 1.7f, 4, attack: true); return true;
                case BossMove.Whistle when poacher: info = new BossMoveInfo(1f, 1.8f, 4, attack: true); return true;
                case BossMove.Vanish when poacher: info = new BossMoveInfo(1.4f, 1.7f, 4, attack: true, wholeBody: true); return true;
                // torn out of the dark: the time to hurt him
                case BossMove.Stun when poacher: info = new BossMoveInfo(0.5f, 4f, 4, wholeBody: true, fadeIn: 0.06f); return true;
                case BossMove.Throw when powderman: info = new BossMoveInfo(0.35f, 1.9f, 4, attack: true, fadeIn: 0.08f); return true;
                case BossMove.Roll when powderman: info = new BossMoveInfo(0.9f, 1.6f, 4, attack: true); return true;
                case BossMove.Drill when powderman: info = new BossMoveInfo(1f, 1.7f, 4, attack: true); return true;
                case BossMove.Slam when powderman: info = new BossMoveInfo(0.8f, 1.5f, 4, attack: true, fadeIn: 0.08f); return true;
                case BossMove.Clear when powderman: info = new BossMoveInfo(0.5f, 1.5f, 4, attack: true); return true;
                case BossMove.Horn when powderman: info = new BossMoveInfo(4f, 5f, 4, attack: true); return true;
                case BossMove.Fuse when powderman: info = new BossMoveInfo(0.7f, 1.2f, 4, attack: true); return true;
                // hands on his ears for the last second, then the push
                case BossMove.Brace when powderman: info = new BossMoveInfo(1.1f, 2f, 4, attack: true, wholeBody: true); return true;
                // his own barrel went up behind him: the time to hurt him
                case BossMove.Stun when powderman: info = new BossMoveInfo(0.5f, 4f, 4, wholeBody: true, fadeIn: 0.06f); return true;
                case BossMove.Throw when bullnuss: info = new BossMoveInfo(0.8f, 1.9f, 4, attack: true); return true;
                // the pull on the chain
                case BossMove.Catch when bullnuss: info = new BossMoveInfo(0.65f, 2f, 4, attack: true); return true;
                // the whirl begins at the contact and turns the boss himself, not the clip
                case BossMove.Spin when bullnuss: info = new BossMoveInfo(1.25f, 6f, 4, attack: true, wholeBody: true, fadeOut: 0.25f); return true;
                case BossMove.Pound when bullnuss: info = new BossMoveInfo(1.8f, 2.8f, 4, attack: true, wholeBody: true, fadeOut: 0.2f); return true;
                case BossMove.Shell when bullnuss: info = new BossMoveInfo(0.5f, 6f, 4, attack: true, fadeOut: 0.25f); return true;
                case BossMove.Bell when bullnuss: info = new BossMoveInfo(0.9f, 1.5f, 4, attack: true, wholeBody: true); return true;
                case BossMove.Grab when bullnuss: info = new BossMoveInfo(1f, 2.3f, 4, attack: true); return true;
                case BossMove.Burst when bullnuss: info = new BossMoveInfo(1f, 2.3f, 4, attack: true, wholeBody: true); return true;
                // dazed by his own hall: as long as the longest daze, the shorter ones skip a part (BullnussMath.DazeClip)
                case BossMove.Stun when bullnuss: info = new BossMoveInfo(0.06f, 5.25f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                case BossMove.Throw when paulingo: info = new BossMoveInfo(0.75f, 1.4f, 4, attack: true); return true;
                case BossMove.Fan when paulingo: info = new BossMoveInfo(0.9f, 1.6f, 4, attack: true); return true;
                case BossMove.Whistle when paulingo: info = new BossMoveInfo(0.7f, 1.5f, 4, attack: true); return true;
                // the lighter goes to the end of the wet line
                case BossMove.Fuse when paulingo: info = new BossMoveInfo(0.5f, 1.1f, 4, attack: true); return true;
                case BossMove.Vanish when paulingo: info = new BossMoveInfo(0.5f, 0.9f, 4, attack: true, wholeBody: true); return true;
                case BossMove.Sweep when paulingo: info = new BossMoveInfo(0.8f, 1.6f, 4, attack: true); return true;
                // the first shot; the second one follows at PaulingoMath.HoldSecond
                case BossMove.HoldUp when paulingo: info = new BossMoveInfo(1f, 2.4f, 4, attack: true); return true;
                case BossMove.Signal when paulingo: info = new BossMoveInfo(0.6f, 1.4f, 4, attack: true); return true;
                case BossMove.Burst when paulingo: info = new BossMoveInfo(0.9f, 1.5f, 4, attack: true, wholeBody: true); return true;
                case BossMove.Crate when paulingo: info = new BossMoveInfo(0.9f, 1.6f, 4, attack: true, wholeBody: true); return true;
                // burnt by his own bottle, or put out: the shorter daze skips a part (PaulingoMath.DazeClip)
                case BossMove.Stun when paulingo: info = new BossMoveInfo(0.06f, 4f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                case BossMove.Throw when mungel: info = new BossMoveInfo(0.7f, 1.5f, 4, attack: true); return true;
                // up the liana, across, and down: the landing
                case BossMove.Swing when mungel: info = new BossMoveInfo(3.25f, 4f, 4, attack: true, wholeBody: true, fadeOut: 0.2f); return true;
                // the first of four beats, the others follow every MungelMath.DrumEvery
                case BossMove.Drum when mungel: info = new BossMoveInfo(0.9f, 3.4f, 4, attack: true); return true;
                case BossMove.Pound when mungel: info = new BossMoveInfo(0.9f, 1.7f, 4, attack: true); return true;
                case BossMove.Spin when mungel: info = new BossMoveInfo(0.8f, 1.5f, 4, attack: true); return true;
                case BossMove.Whip when mungel: info = new BossMoveInfo(1.3f, 2.1f, 4, attack: true); return true;
                case BossMove.Grab when mungel: info = new BossMoveInfo(0.3f, 2.8f, 4, attack: true, fadeIn: 0.08f); return true;
                case BossMove.Vanish when mungel: info = new BossMoveInfo(0.6f, 0.9f, 4, attack: true, wholeBody: true); return true;
                // drums on top of the giant vine
                case BossMove.King when mungel: info = new BossMoveInfo(0f, 0.96f, 4, attack: true, loop: true, wholeBody: true, fadeOut: 0.2f); return true;
                // on his back, legs in the air: as long as the longest rest, the shorter ones skip a part (MungelMath.DazeClip)
                case BossMove.Slip when mungel: info = new BossMoveInfo(0.35f, 5f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                case BossMove.Stun when mungel: info = new BossMoveInfo(0.06f, 5f, 4, wholeBody: true, fadeIn: 0.05f); return true;
                // looks after his parrot
                case BossMove.Signal when mungel: info = new BossMoveInfo(0.24f, 1.6f, 4); return true;
                case BossMove.Shot when foreman: info = new BossMoveInfo(0f, 0.5f, 1, fadeIn: 0.03f); return true;
                case BossMove.Shot when compactor: info = new BossMoveInfo(0f, 0.7f, 1, fadeIn: 0.03f); return true;
                case BossMove.Roar: info = new BossMoveInfo(0.42f, 1.3f, 2); return true;
                case BossMove.Rage:
                    info = foreman || reaper || switchman || poacher || powderman || bullnuss || paulingo || mungel ? new BossMoveInfo(0.36f, 1.5f, 3) : dynamo ? new BossMoveInfo(1.02f, 1.6f, 3) : new BossMoveInfo(0.3f, 1.7f, 3);
                    return true;
                case BossMove.Hit: info = new BossMoveInfo(0.07f, 0.7f, 0, fadeIn: 0.05f); return true;
                case BossMove.Death: info = new BossMoveInfo(0f, foreman ? 2.4f : 2.5f, 5, wholeBody: true, fadeIn: 0.12f, fadeOut: 0f); return true;
                default: info = default; return false;
            }
        }
    }

    // Which move runs and how much of the body each one has. Only numbers, no Unity objects. Everything is counted from
    // the moment the attack began, so the picture cannot drift away from the damage, whatever the frame rate.
    public sealed class MovePlayer
    {
        readonly BossKind boss;
        readonly float[] weight = new float[BossMoves.Count];
        readonly float[] started = new float[BossMoves.Count];
        BossMoveInfo info;

        public MovePlayer(BossKind boss) => this.boss = boss;

        // None: nothing but standing and walking
        public BossMove Current { get; private set; }

        // 0 to 1, linear while it fades
        public float Weight(BossMove move) => weight[(int)move];

        public float Age(BossMove move, float now) => now - started[(int)move];

        // Starts a move, age seconds into it. False if this boss does not know it or something more important runs.
        public bool Play(BossMove move, float now, float age = 0f)
        {
            if (!BossMoves.TryGet(boss, move, out BossMoveInfo next) || (Current != BossMove.None && next.Rank < info.Rank))
                return false;
            Current = move;
            info = next;
            started[(int)move] = now - age;
            return true;
        }

        // The attack was broken off: whatever belongs to it fades at once.
        public void Interrupt()
        {
            if (info.Attack)
                Stop();
        }

        // The attack is through: its follow-through plays on, but nothing runs endlessly.
        public void Finish()
        {
            if (info.Loop)
                Stop();
        }

        void Stop()
        {
            Current = BossMove.None;
            info = default;
        }

        public void Tick(float now, float dt)
        {
            // the last pose of the death stays; everything else leaves during its own last moment
            if (Current != BossMove.None && Current != BossMove.Death && !info.Loop && Age(Current, now) >= info.Length - info.FadeOut)
                Stop();
            for (int i = 0; i < weight.Length; i++)
            {
                bool on = i == (int)Current && Current != BossMove.None;
                if (!on && weight[i] <= 0f)
                    continue;
                BossMoves.TryGet(boss, (BossMove)i, out BossMoveInfo m);
                float fade = on ? m.FadeIn : Mathf.Max(m.FadeOut, 0.12f);
                weight[i] = Mathf.MoveTowards(weight[i], on ? 1f : 0f, dt / Mathf.Max(fade, 0.01f));
            }
        }
    }
}
