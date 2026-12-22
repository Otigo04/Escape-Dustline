using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum PackMood { Roam, Alert, Hunt, Flee }

    public enum WolfState { Roam, Howl, Run, Circle, Stalk, Crouch, Leap, Recover, Flee }

    // What is known about one wolf this frame. Filled by WolfPack.
    public struct WolfSense
    {
        public Vector3 Position;
        public bool Alive;
        // thrown, stunned or held by a trap
        public bool Held;
        // nothing solid between it and the prey
        public bool ClearWay;
    }

    // What one wolf does. Read by Wolf.
    public struct WolfOrder
    {
        public WolfState State;
        // when this state began
        public float Since;
        public bool Moves;
        public Vector3 Goal;
        public float Speed;
        // keeps its head on something; standing it turns there
        public bool Looks;
        public Vector3 Look;
    }

    // The decisions of a pack, as plain C#: it roams in single file, runs to a noise, circles its prey while one or two of
    // them attack, keeps away from fires and runs when half of it is dead. An attack is always stalk, duck, leap, recover.
    public sealed class WolfPackMind
    {
        public const float HowlSeconds = 1.8f;
        // closer than this nobody takes the time to howl
        const float HowlFrom = 9f;
        const float SearchSeconds = 12f;
        const float LostAfter = 4f;
        // the prey sits by a fire this long: the pack loses interest for a while (not when it hunts the player)
        public const float FirePatience = 18f;
        public const float FireSulk = 25f;
        const float RoamRadius = 20f;
        const float StalkMost = 1.6f;
        // how fast the circle turns, radians per second
        const float TurnSpeed = 0.42f;
        const float Edge = ForestPlan.Half - 8f;
        public const int NoPrey = int.MinValue;

        readonly int total;
        readonly bool hunts, hounds;
        readonly System.Random random;
        readonly WolfOrder[] orders;
        readonly float[] angle, ready;
        readonly bool[] aimed;
        readonly Vector3[] leapGoal;
        readonly int[] ring;

        IReadOnlyList<Vector3> path;
        readonly Vector3 home;
        Vector3 goal, prowl, heardAt, danger;
        Vector3 heading = Vector3.forward;
        int leg = -1, ringCount, preyId = NoPrey;
        bool heard, resting, howled;
        float restUntil, searchUntil, lastSeen, nextAttack, nextTurn, turn, spin = 1f, byFireSince = -1f, sulkUntil = float.NegativeInfinity, lastTick = -1f;

        public PackMood Mood { get; private set; } = PackMood.Roam;
        public int Alive { get; private set; }
        public int PreyId => preyId;
        // the first one alive
        public int Leader { get; private set; }
        public WolfOrder OrderOf(int wolf) => orders[wolf];

        public WolfPackMind(int count, Vector3 home, bool hunts, bool hounds, int seed)
        {
            total = Alive = count;
            this.home = goal = prowl = home;
            this.hunts = hunts;
            this.hounds = hounds;
            random = new System.Random(seed);
            orders = new WolfOrder[count];
            angle = new float[count];
            ready = new float[count];
            aimed = new bool[count];
            leapGoal = new Vector3[count];
            ring = new int[count];
        }

        // The round the pack walks while nothing happens. Without one it strays around its home.
        public void Walk(IReadOnlyList<Vector3> waypoints)
        {
            path = waypoints != null && waypoints.Count > 0 ? waypoints : null;
            leg = -1;
            resting = false;
        }

        // A shot or an explosion.
        public void Hear(Vector3 at)
        {
            heard = true;
            heardAt = at;
        }

        // Somebody hurt one of them: no more sulking.
        public void Provoke() => sulkUntil = float.NegativeInfinity;

        // How many are in the middle of an attack.
        public int Attacking
        {
            get
            {
                int n = 0;
                for (int i = 0; i < total; i++)
                    if (orders[i].State == WolfState.Stalk || orders[i].State == WolfState.Crouch || orders[i].State == WolfState.Leap)
                        n++;
                return n;
            }
        }

        // prey: everything the pack notices right now. trail: where the tracks of a lost prey lead on.
        public void Tick(float now, WolfSense[] wolves, IReadOnlyList<WolfPrey> prey, IReadOnlyList<Vector3> fires, bool hasTrail, Vector3 trail)
        {
            if (hounds)
                fires = null;
            turn += lastTick < 0f ? 0f : spin * TurnSpeed * (now - lastTick);
            lastTick = now;
            Vector3 middle = Count(wolves, now);
            if (Alive == 0)
                return;

            int target = now < sulkUntil ? -1 : WolfRules.Choose(middle, prey, preyId, fires);
            if (target >= 0)
                danger = prey[target].Position;

            if (Mood == PackMood.Flee || WolfRules.Flees(total, total - Alive, hounds))
            {
                Mood = PackMood.Flee;
                Flee(now, wolves, fires);
                return;
            }

            if (target >= 0)
            {
                heard = false;
                lastSeen = now;
                if (Mood != PackMood.Hunt)
                    BeginHunt(now, wolves, prey[target]);
                if (preyId != prey[target].Id)
                {
                    preyId = prey[target].Id;
                    ringCount = 0;
                }
                Hunt(now, wolves, prey[target], fires);
                return;
            }

            if (Mood == PackMood.Hunt && !EndHunt(now, wolves, fires))
                return;

            if (heard && now >= sulkUntil)
            {
                if (Mood == PackMood.Roam)
                    Howl(now, wolves);
                Mood = PackMood.Alert;
                goal = heardAt;
                searchUntil = now + SearchSeconds + WolfRules.Flat(middle, goal) / WolfRules.TrotSpeed;
            }
            heard = false;

            if (Mood == PackMood.Alert && now < searchUntil)
            {
                // on a fresh trail it does not give up
                if (hasTrail)
                {
                    goal = trail;
                    searchUntil = Mathf.Max(searchUntil, now + 4f);
                }
                Search(now, wolves, fires, goal, WolfRules.TrotSpeed * 1.2f);
                return;
            }
            if (Mood == PackMood.Alert)
                StartRoaming();
            Roam(now, wolves, fires);
        }

        Vector3 Count(WolfSense[] wolves, float now)
        {
            Vector3 sum = Vector3.zero;
            Alive = 0;
            Leader = -1;
            for (int i = 0; i < total; i++)
            {
                if (!wolves[i].Alive)
                {
                    // a dead one does not count as attacking
                    Set(i, WolfState.Recover, now);
                    orders[i].Moves = false;
                    continue;
                }
                if (Leader < 0)
                    Leader = i;
                Alive++;
                sum += wolves[i].Position;
            }
            return Alive > 0 ? sum / Alive : sum;
        }

        void Flee(float now, WolfSense[] wolves, IReadOnlyList<Vector3> fires)
        {
            heard = false;
            for (int i = 0; i < total; i++)
                if (wolves[i].Alive)
                    Go(i, WolfState.Flee, now, WolfRules.AroundFire(wolves[i].Position, WolfRules.FleeGoal(wolves[i].Position, danger, Edge), fires), WolfRules.RunSpeed);
        }

        // ----- nothing to hunt -----

        void StartRoaming()
        {
            Mood = PackMood.Roam;
            howled = resting = false;
            leg = -1;
        }

        void Roam(float now, WolfSense[] wolves, IReadOnlyList<Vector3> fires)
        {
            if (leg < 0)
                NextLeg(fires);
            if (!resting && WolfRules.Flat(wolves[Leader].Position, prowl) < 1.6f)
            {
                resting = true;
                restUntil = now + Range(3f, 7f);
            }
            else if (resting && now >= restUntil)
            {
                resting = false;
                NextLeg(fires);
            }
            Follow(now, wolves, fires, prowl, WolfRules.WalkSpeed, WolfState.Roam, resting);
        }

        void NextLeg(IReadOnlyList<Vector3> fires)
        {
            leg++;
            if (path != null)
            {
                prowl = WolfRules.OutOfFire(path[leg % path.Count], fires);
                return;
            }
            float a = Range(0f, Mathf.PI * 2f), far = Range(6f, RoamRadius);
            prowl = WolfRules.OutOfFire(home + new Vector3(Mathf.Sin(a) * far, 0f, Mathf.Cos(a) * far), fires);
        }

        void Search(float now, WolfSense[] wolves, IReadOnlyList<Vector3> fires, Vector3 at, float speed)
        {
            at = WolfRules.OutOfFire(at, fires);
            Follow(now, wolves, fires, at, speed, WolfState.Run, WolfRules.Flat(wolves[Leader].Position, at) < 2f);
        }

        // The leader goes to a place, the others behind him in single file, as wolves do in the snow.
        void Follow(float now, WolfSense[] wolves, IReadOnlyList<Vector3> fires, Vector3 at, float speed, WolfState state, bool rests)
        {
            Vector3 lead = wolves[Leader].Position;
            Vector3 way = at - lead;
            way.y = 0f;
            if (!rests && way.sqrMagnitude > 1f)
                heading = way.normalized;
            var side = new Vector3(heading.z, 0f, -heading.x);
            int place = 0;
            for (int i = 0; i < total; i++)
            {
                if (!wolves[i].Alive)
                    continue;
                if (i == Leader)
                {
                    if (Howling(i, now))
                        continue;
                    if (rests)
                        Stand(i, state, now);
                    else
                        Go(i, state, now, WolfRules.AroundFire(lead, at, fires), speed);
                    continue;
                }
                place++;
                // resting they stand about, walking they keep in line
                float wide = (place % 2 == 0 ? 1f : -1f) * (rests ? 1.8f : 0.4f);
                Vector3 spot = lead - heading * ((rests ? 1.2f : 1.9f) * place) + side * wide;
                float far = WolfRules.Flat(wolves[i].Position, spot);
                if (rests && far < 1f)
                    Stand(i, state, now);
                else
                    Go(i, state, now, WolfRules.AroundFire(wolves[i].Position, spot, fires), far > 6f ? WolfRules.RunSpeed : speed * Mathf.Lerp(0.85f, 1.5f, far / 4f));
            }
        }

        // ----- the hunt -----

        void BeginHunt(float now, WolfSense[] wolves, in WolfPrey prey)
        {
            Mood = PackMood.Hunt;
            ringCount = 0;
            byFireSince = -1f;
            nextAttack = now + 1.2f;
            if (!howled && WolfRules.Flat(wolves[Leader].Position, prey.Position) > HowlFrom)
                Howl(now, wolves);
        }

        // The prey is out of sight. False: still running to where it was.
        bool EndHunt(float now, WolfSense[] wolves, IReadOnlyList<Vector3> fires)
        {
            bool sulks = now < sulkUntil;
            if (!sulks && now - lastSeen < LostAfter)
            {
                Search(now, wolves, fires, danger, WolfRules.RunSpeed);
                return false;
            }
            preyId = NoPrey;
            if (sulks)
            {
                StartRoaming();
                return true;
            }
            Mood = PackMood.Alert;
            goal = danger;
            searchUntil = now + SearchSeconds;
            return true;
        }

        void Howl(float now, WolfSense[] wolves)
        {
            howled = true;
            // a dog that was whistled for does not howl
            if (hounds || wolves[Leader].Held)
                return;
            Set(Leader, WolfState.Howl, now);
            orders[Leader].Moves = false;
            orders[Leader].Looks = false;
        }

        bool Howling(int i, float now) => orders[i].State == WolfState.Howl && now - orders[i].Since < HowlSeconds;

        void Hunt(float now, WolfSense[] wolves, in WolfPrey prey, IReadOnlyList<Vector3> fires)
        {
            bool safe = WolfRules.NearFire(prey.Position, fires);
            if (!safe)
                byFireSince = -1f;
            else if (byFireSince < 0f)
                byFireSince = now;
            else if (!hunts && now - byFireSince > FirePatience)
                sulkUntil = now + FireSulk;

            if (now >= nextTurn)
            {
                nextTurn = now + Range(3.5f, 6.5f);
                spin = random.NextDouble() < 0.5 ? -1f : 1f;
            }
            if (ringCount != Alive)
                PlaceRing(wolves, prey.Position);

            for (int i = 0; i < total; i++)
            {
                if (!wolves[i].Alive)
                    continue;
                if (wolves[i].Held)
                {
                    // whatever it was about to do is over
                    Set(i, WolfState.Recover, now);
                    orders[i].Since = now;
                    orders[i].Moves = false;
                    ready[i] = Mathf.Max(ready[i], now + 1f);
                }
                else if (!Howling(i, now))
                    Step(i, now, wolves[i], prey, fires, safe);
            }

            if (!safe && now >= nextAttack && Attacking < WolfRules.Attackers(Alive))
                PickAttacker(now, wolves, prey, fires);
        }

        // One wolf of the hunt: the steps of its attack, else its place in the circle.
        void Step(int i, float now, in WolfSense wolf, in WolfPrey prey, IReadOnlyList<Vector3> fires, bool safe)
        {
            float distance = WolfRules.Flat(wolf.Position, prey.Position);
            float since = now - orders[i].Since;
            switch (orders[i].State)
            {
                case WolfState.Stalk:
                    if (safe || since > StalkMost || distance > WolfRules.RingRadius + 3f)
                        break;
                    if (distance <= WolfRules.LeapFrom && wolf.ClearWay)
                    {
                        Set(i, WolfState.Crouch, now);
                        aimed[i] = false;
                        StandLooking(i, prey.Position);
                        return;
                    }
                    Go(i, WolfState.Stalk, now, prey.Position, WolfRules.StalkSpeed);
                    LookAt(i, prey.Position);
                    return;

                case WolfState.Crouch:
                    if (!aimed[i])
                    {
                        // a prey that got away or reached a fire is let go before the leap
                        if (safe || distance > WolfRules.LeapMost + 1f)
                            break;
                        StandLooking(i, prey.Position);
                        if (since >= WolfRules.CrouchSeconds - WolfRules.AimLock)
                        {
                            aimed[i] = true;
                            leapGoal[i] = WolfRules.LeapGoal(wolf.Position, prey);
                            StandLooking(i, leapGoal[i]);
                        }
                    }
                    if (since >= WolfRules.CrouchSeconds)
                        Go(i, WolfState.Leap, now, leapGoal[i], WolfRules.Flat(wolf.Position, leapGoal[i]) / WolfRules.LeapSeconds);
                    return;

                case WolfState.Leap:
                    if (since < WolfRules.LeapSeconds)
                        return;
                    Set(i, WolfState.Recover, now);
                    ready[i] = now + WolfRules.RecoverSeconds + Range(1.5f, 3f);
                    StandLooking(i, prey.Position);
                    return;

                case WolfState.Recover:
                    if (since >= WolfRules.RecoverSeconds)
                        break;
                    StandLooking(i, prey.Position);
                    return;
            }

            float a = angle[i] + turn;
            // never quite the same circle
            float radius = WolfRules.RingRadius + 0.7f * Mathf.Sin(now * 1.3f + i * 2.1f);
            Vector3 spot = WolfRules.OutOfFire(prey.Position + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius), fires);
            float left = WolfRules.Flat(wolf.Position, spot);
            bool far = distance > WolfRules.RingRadius + 4f;
            Go(i, far ? WolfState.Run : WolfState.Circle, now, WolfRules.AroundFire(wolf.Position, spot, fires),
                far || left > 3.5f ? WolfRules.RunSpeed : Mathf.Lerp(WolfRules.WalkSpeed, WolfRules.TrotSpeed, left / 1.6f));
            LookAt(i, prey.Position);
        }

        // Places at equal distances around the prey, in the order in which the wolves already stand around it.
        void PlaceRing(WolfSense[] wolves, Vector3 prey)
        {
            ringCount = 0;
            for (int i = 0; i < total; i++)
            {
                if (!wolves[i].Alive)
                    continue;
                angle[i] = Mathf.Atan2(wolves[i].Position.x - prey.x, wolves[i].Position.z - prey.z);
                int at = ringCount++;
                while (at > 0 && angle[ring[at - 1]] > angle[i])
                {
                    ring[at] = ring[at - 1];
                    at--;
                }
                ring[at] = i;
            }
            float first = angle[ring[0]] - turn;
            for (int k = 0; k < ringCount; k++)
                angle[ring[k]] = first + k * Mathf.PI * 2f / ringCount;
        }

        void PickAttacker(float now, WolfSense[] wolves, in WolfPrey prey, IReadOnlyList<Vector3> fires)
        {
            int best = -1;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < total; i++)
            {
                if (!wolves[i].Alive || wolves[i].Held || orders[i].State != WolfState.Circle || now < ready[i] || !wolves[i].ClearWay
                    || WolfRules.NearFire(wolves[i].Position, fires))
                    continue;
                float distance = WolfRules.Flat(wolves[i].Position, prey.Position);
                if (distance > WolfRules.RingRadius + 2f)
                    continue;
                // not always the same one
                float score = distance + Range(0f, 2f);
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = i;
            }
            if (best < 0)
                return;
            Go(best, WolfState.Stalk, now, prey.Position, WolfRules.StalkSpeed);
            LookAt(best, prey.Position);
            nextAttack = now + Range(0.9f, 1.7f);
        }

        // ----- orders -----

        void Set(int i, WolfState state, float now)
        {
            if (orders[i].State == state)
                return;
            orders[i].State = state;
            orders[i].Since = now;
        }

        void Go(int i, WolfState state, float now, Vector3 to, float speed)
        {
            Set(i, state, now);
            orders[i].Moves = true;
            orders[i].Goal = to;
            orders[i].Speed = speed;
            orders[i].Looks = false;
        }

        void Stand(int i, WolfState state, float now)
        {
            Set(i, state, now);
            orders[i].Moves = false;
            orders[i].Looks = false;
        }

        void StandLooking(int i, Vector3 at)
        {
            orders[i].Moves = false;
            LookAt(i, at);
        }

        void LookAt(int i, Vector3 at)
        {
            orders[i].Looks = true;
            orders[i].Look = at;
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
