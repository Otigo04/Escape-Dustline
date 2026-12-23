using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Something a boat goes around: a box in the water, turned by Yaw. An event may move it, whatever floats in its way is
    // pushed aside (HarborBoats.AddObstacle). Center and Half are x and z.
    public sealed class BoatObstacle
    {
        public Vector2 Center, Half;
        public float Yaw;

        public BoatObstacle() { }

        public BoatObstacle(Vector2 center, Vector2 half, float yaw = 0f)
        {
            Center = center;
            Half = half;
            Yaw = yaw;
        }

        public static BoatObstacle Of(Rect area) => new BoatObstacle(area.center, area.size * 0.5f);
    }

    // Where a boat may be: the water of HarborPlan, seen as boxes of land around it. Round corners, so nothing catches.
    public sealed class BoatWaters
    {
        // the middle of the boat keeps this far from every edge, so neither bow nor stern goes into a wall
        public const float Margin = 2.5f;
        // how much of a box counts as touching, and how exact all of it is
        public const float Touch = 0.15f, Exact = 0.02f;
        const float Far = 1000f;
        const int Rounds = 10;

        readonly List<BoatObstacle> fixedOnes = new List<BoatObstacle>();
        readonly List<BoatObstacle> moving = new List<BoatObstacle>();

        public BoatWaters()
        {
            Rect basin = HarborPlan.Basin, mouth = HarborPlan.Mouth;
            fixedOnes.Add(BoatObstacle.Of(Rect.MinMaxRect(-Far, basin.yMax, Far, Far)));
            fixedOnes.Add(BoatObstacle.Of(Rect.MinMaxRect(basin.xMax, -Far, Far, Far)));
            fixedOnes.Add(BoatObstacle.Of(Rect.MinMaxRect(basin.xMin, -Far, Far, basin.yMin)));
            fixedOnes.Add(BoatObstacle.Of(Rect.MinMaxRect(-Far, -Far, Far, mouth.yMin)));
            fixedOnes.Add(BoatObstacle.Of(Rect.MinMaxRect(-Far, -Far, mouth.xMin, Far)));
            foreach (Rect r in HarborPlan.BoatObstacles)
                fixedOnes.Add(BoatObstacle.Of(r));
        }

        public void Add(BoatObstacle thing)
        {
            if (thing != null && !moving.Contains(thing))
                moving.Add(thing);
        }

        public void Remove(BoatObstacle thing) => moving.Remove(thing);

        public int Moving => moving.Count;

        // How far the point is outside of a box, and which way leads away from it. Negative inside.
        static float Away(BoatObstacle box, Vector2 p, out Vector2 normal)
        {
            float a = box.Yaw * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            Vector2 right = new Vector2(cos, -sin), forward = new Vector2(sin, cos), d = p - box.Center;
            var local = new Vector2(Vector2.Dot(d, right), Vector2.Dot(d, forward));
            var edge = new Vector2(Mathf.Clamp(local.x, -box.Half.x, box.Half.x), Mathf.Clamp(local.y, -box.Half.y, box.Half.y));
            Vector2 off = local - edge;
            float distance = off.magnitude;
            if (distance > 0.0001f)
                off /= distance;
            else
            {
                float x = box.Half.x - Mathf.Abs(local.x), y = box.Half.y - Mathf.Abs(local.y);
                off = x < y ? new Vector2(local.x < 0f ? -1f : 1f, 0f) : new Vector2(0f, local.y < 0f ? -1f : 1f);
                distance = -Mathf.Min(x, y);
            }
            normal = right * off.x + forward * off.y;
            return distance;
        }

        public bool Free(Vector2 p, float margin = Margin) => Free(fixedOnes, p, margin) && Free(moving, p, margin);

        static bool Free(List<BoatObstacle> boxes, Vector2 p, float margin)
        {
            foreach (BoatObstacle box in boxes)
                if (Away(box, p, out _) < margin - Exact)
                    return false;
            return true;
        }

        // Is the straight way between two points free?
        public bool Open(Vector2 from, Vector2 to, float margin = Margin)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((to - from).magnitude / 0.5f));
            for (int i = 0; i <= steps; i++)
                if (!Free(Vector2.Lerp(from, to, i / (float)steps), margin))
                    return false;
            return true;
        }

        // Pushes a point out of everything it is too close to. False: no room between two things.
        public bool Resolve(ref Vector2 p, float margin = Margin)
        {
            for (int i = 0; i < Rounds; i++)
                if (!Push(fixedOnes, ref p, margin) & !Push(moving, ref p, margin))
                    return true;
            return Free(p, margin);
        }

        static bool Push(List<BoatObstacle> boxes, ref Vector2 p, float margin)
        {
            bool any = false;
            foreach (BoatObstacle box in boxes)
            {
                float away = Away(box, p, out Vector2 normal);
                if (away >= margin - 0.001f)
                    continue;
                p += normal * (margin - away);
                any = true;
            }
            return any;
        }

        // Turns the wish of whoever steers along the edges he touches: he glides instead of pushing against them. Straight at
        // an edge, or into a corner, it stays as it is.
        public Vector2 Glide(Vector2 p, Vector2 steer, float margin = Margin)
        {
            float wish = steer.magnitude;
            if (wish < 0.001f)
                return steer;
            Vector2 along = steer;
            bool touches = false;
            // twice: the second edge of a corner may turn it back into the first
            for (int i = 0; i < 2; i++)
            {
                touches |= Along(fixedOnes, p, margin, ref along);
                touches |= Along(moving, p, margin, ref along);
            }
            return touches && along.magnitude > 0.2f * wish ? along.normalized * wish : steer;
        }

        static bool Along(List<BoatObstacle> boxes, Vector2 p, float margin, ref Vector2 way)
        {
            bool any = false;
            foreach (BoatObstacle box in boxes)
            {
                if (Away(box, p, out Vector2 normal) > margin + Touch)
                    continue;
                float into = Vector2.Dot(way, normal);
                if (into >= 0f)
                    continue;
                way -= normal * into;
                any = true;
            }
            return any;
        }

        // The nearest free point, for a boat that something has run over.
        public bool Nearest(Vector2 p, out Vector2 free, float margin = Margin)
        {
            free = p;
            if (Free(p, margin))
                return true;
            for (float r = 1f; r < 120f; r += 1f)
            {
                int around = Mathf.Max(8, Mathf.CeilToInt(r * 4f));
                for (int i = 0; i < around; i++)
                {
                    float a = i * Mathf.PI * 2f / around;
                    free = p + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                    if (Free(free, margin))
                        return true;
                }
            }
            free = p;
            return false;
        }
    }

    // How the boat drives: it turns towards the stick and pushes ahead, drifts a little in a bend, runs on when one lets go,
    // glides along whatever it touches. No scene, any frame rate.
    public sealed class BoatDrive
    {
        public const float Speed = 9f;
        const float Accelerate = 7.5f, Coast = 3f, Grip = 2.8f, Carry = 0.65f;
        const float TurnTime = 0.2f, TurnSpeed = 210f;
        const float Step = 0.02f, DeadZone = 0.08f;
        // gets out from under something with this
        const float EscapeSpeed = 6f;

        public Vector2 Position;
        public Vector2 Velocity { get; private set; }
        // 0 = north, 90 = east
        public float Yaw { get; private set; }
        // degrees per second, and how hard it hit something in the last tick (m/s)
        public float Turning => turning;
        public float Bump { get; private set; }
        public float Pace => Velocity.magnitude;
        public Vector2 Bow => Way(Yaw);

        float turning;

        public BoatDrive(Vector2 at, float yaw)
        {
            Position = at;
            Yaw = yaw;
        }

        public static Vector2 Way(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        public static float YawOf(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        // Somebody else moves it (mooring).
        public void Put(Vector2 at, float yaw)
        {
            Position = at;
            Yaw = Mathf.Repeat(yaw, 360f);
            Velocity = Vector2.zero;
            turning = 0f;
        }

        // steer: which way to go (x east, y north), up to 1 long.
        public void Tick(float dt, Vector2 steer, BoatWaters water)
        {
            Bump = 0f;
            steer = Vector2.ClampMagnitude(steer, 1f);
            if (steer.magnitude < DeadZone)
                steer = Vector2.zero;
            dt = Mathf.Min(dt, 0.25f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / Step - 0.001f));
            for (int i = 0; i < steps && dt > 0f; i++)
                Advance(dt / steps, steer, water);
        }

        void Advance(float dt, Vector2 steer, BoatWaters water)
        {
            steer = water.Glide(Position, steer);
            float push = steer.magnitude;
            if (push > 0f)
                Yaw = Mathf.Repeat(Mathf.SmoothDampAngle(Yaw, YawOf(steer), ref turning, TurnTime, TurnSpeed, dt), 360f);
            else
            {
                turning *= Mathf.Exp(-5f * dt);
                Yaw = Mathf.Repeat(Yaw + turning * dt, 360f);
            }

            Vector2 bow = Bow, side = new Vector2(bow.y, -bow.x);
            float ahead = Vector2.Dot(Velocity, bow), aside = Vector2.Dot(Velocity, side);
            // turns first, then goes
            float facing = push > 0f ? Vector2.Dot(bow, steer / push) : 0f;
            float wanted = push > 0f ? Speed * push * (facing > 0f ? Mathf.Lerp(0.4f, 1f, facing) : 0.25f) : 0f;
            float kept = aside * Mathf.Exp(-Grip * dt);
            // some of the drift becomes speed again
            if (ahead < wanted)
                ahead = Mathf.Min(wanted, ahead + (Mathf.Abs(aside) - Mathf.Abs(kept)) * Carry);
            ahead = Mathf.MoveTowards(ahead, wanted, (push > 0f ? Accelerate : Coast) * dt);
            Velocity = Vector2.ClampMagnitude(bow * ahead + side * kept, Speed);

            Vector2 before = Position, to = before + Velocity * dt, at = to;
            if (!water.Resolve(ref at))
            {
                Escape(dt, water);
                return;
            }
            Vector2 pushed = at - to;
            if (pushed.sqrMagnitude > 0.0000001f)
            {
                Vector2 normal = pushed.normalized;
                float into = -Vector2.Dot(Velocity, normal);
                if (into > 0f)
                {
                    Bump = Mathf.Max(Bump, into);
                    Velocity += normal * into;
                }
            }
            Position = at;
        }

        // Wedged in, or something came down on it: out the nearest way, through whatever is there.
        void Escape(float dt, BoatWaters water)
        {
            Velocity = Vector2.zero;
            if (water.Nearest(Position, out Vector2 free))
                Position = Vector2.MoveTowards(Position, free, EscapeSpeed * dt);
        }
    }

    // The way of a boat that comes by itself: around the casino and the freighter, whatever lies between.
    public static class BoatRoute
    {
        const float Cell = 2f;

        // The bends on the way and the end of it. A straight line when there is no way.
        public static List<Vector2> Find(BoatWaters water, Vector2 from, Vector2 to)
        {
            if (!water.Nearest(from, out Vector2 start))
                start = from;
            if (!water.Nearest(to, out Vector2 end))
                end = to;
            var route = new List<Vector2>();
            if (water.Open(start, end))
            {
                route.Add(end);
                return route;
            }
            Rect all = Rect.MinMaxRect(HarborPlan.Mouth.xMin, HarborPlan.Mouth.yMin, HarborPlan.Basin.xMax, HarborPlan.Basin.yMax);
            int w = Mathf.CeilToInt(all.width / Cell), h = Mathf.CeilToInt(all.height / Cell);
            Vector2 At(int i) => new Vector2(all.xMin + (i % w + 0.5f) * Cell, all.yMin + (i / w + 0.5f) * Cell);
            int Near(Vector2 p)
            {
                int best = -1;
                float bestSqr = float.MaxValue;
                for (int i = 0; i < w * h; i++)
                {
                    float sqr = (At(i) - p).sqrMagnitude;
                    if (sqr < bestSqr && water.Free(At(i)))
                    {
                        bestSqr = sqr;
                        best = i;
                    }
                }
                return best;
            }
            int first = Near(start), last = Near(end);
            if (first < 0 || last < 0)
            {
                route.Add(end);
                return route;
            }
            var cameFrom = new int[w * h];
            for (int i = 0; i < cameFrom.Length; i++)
                cameFrom[i] = -1;
            var queue = new Queue<int>();
            cameFrom[first] = first;
            queue.Enqueue(first);
            while (queue.Count > 0 && cameFrom[last] < 0)
            {
                int i = queue.Dequeue(), x = i % w, y = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0), n = ny * w + nx;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || cameFrom[n] >= 0 || !water.Free(At(n)))
                        continue;
                    cameFrom[n] = i;
                    queue.Enqueue(n);
                }
            }
            if (cameFrom[last] < 0)
            {
                route.Add(end);
                return route;
            }
            var cells = new List<Vector2> { end };
            for (int i = last; i != first; i = cameFrom[i])
                cells.Add(At(i));
            cells.Reverse();
            // only the bends that are needed
            Vector2 here = start;
            for (int i = 0; i < cells.Count;)
            {
                int far = i;
                for (int k = cells.Count - 1; k > i; k--)
                    if (water.Open(here, cells[k]))
                    {
                        far = k;
                        break;
                    }
                here = cells[far];
                route.Add(here);
                i = far + 1;
            }
            return route;
        }
    }

    // Steers a boat along its route. True from Tick: it is there, near enough to be moored.
    public sealed class BoatPilot
    {
        const float Bend = 2.5f, Arrived = 2.5f, SlowFrom = 8f;
        // whatever holds it up: after this it is simply moored
        const float Patience = 45f;

        readonly List<Vector2> route;
        int next;
        float time;

        public Vector2 Goal => route[route.Count - 1];

        public BoatPilot(BoatWaters water, Vector2 from, Vector2 to) => route = BoatRoute.Find(water, from, to);

        public bool Tick(float dt, BoatDrive boat, BoatWaters water)
        {
            time += dt;
            while (next < route.Count - 1 && ((route[next] - boat.Position).magnitude < Bend || water.Open(boat.Position, route[next + 1])))
                next++;
            Vector2 to = route[next] - boat.Position;
            bool last = next == route.Count - 1;
            float far = to.magnitude;
            if (last && far < Arrived || time > Patience)
                return true;
            boat.Tick(dt, to / Mathf.Max(0.01f, far) * (last ? Mathf.Clamp(far / SlowFrom, 0.3f, 1f) : 1f), water);
            return false;
        }
    }

    // When the boat puts its driver ashore: come near a landing and slow down. Right after he got in he has to leave first,
    // or push towards the land for a moment.
    public sealed class BoatMooring
    {
        public const float Within = 6f, Slow = 2.4f;
        const float Left = 7.5f, SlowSeconds = 0.3f, PushSeconds = 0.5f, PushWithin = 4f;

        int from;
        float slow, pushed;

        // from: the landing he sets off from, -1 = none
        public BoatMooring(int from) => this.from = from;

        // The landing whose sign shows now, -1 = none.
        public int Offered { get; private set; } = -1;

        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);

        public static int Near(Vector2 at, float within)
        {
            int best = -1;
            for (int i = 0; i < HarborPlan.Landings.Length; i++)
            {
                float far = (Flat(HarborPlan.Landings[i].Water) - at).magnitude;
                if (far > within)
                    continue;
                within = far;
                best = i;
            }
            return best;
        }

        // from the water to the land
        public static Vector2 Ashore(int landing) => (Flat(HarborPlan.Landings[landing].Land) - Flat(HarborPlan.Landings[landing].Water)).normalized;

        // The landing to moor at now, else -1.
        public int Tick(float dt, Vector2 at, float pace, Vector2 steer)
        {
            if (from >= 0 && (Flat(HarborPlan.Landings[from].Water) - at).magnitude > Left)
                from = -1;
            Offered = Near(at, Within);
            if (Offered < 0)
            {
                slow = pushed = 0f;
                return -1;
            }
            float towards = steer.magnitude < 0.1f ? 0f : Vector2.Dot(steer.normalized, Ashore(Offered));
            float far = (Flat(HarborPlan.Landings[Offered].Water) - at).magnitude;
            pushed = steer.magnitude > 0.5f && towards > 0.7f && pace < Slow && far < PushWithin ? pushed + dt : 0f;
            // who turns away or just sets off is slow too
            slow = Offered != from && pace < Slow && (steer.magnitude < 0.1f || towards > 0.25f) ? slow + dt : 0f;
            return slow >= SlowSeconds || pushed >= PushSeconds ? Offered : -1;
        }
    }

    // How an empty boat lies at a landing: along the edge, and aside when another one wants to come in.
    public static class BoatBerth
    {
        const float Aside = 6f;

        // the way along the edge that needs the smaller turn
        public static float Yaw(int landing, float yaw)
        {
            Vector2 ashore = BoatMooring.Ashore(landing);
            float along = BoatDrive.YawOf(new Vector2(ashore.y, -ashore.x));
            return Mathf.Abs(Mathf.DeltaAngle(yaw, along)) <= 90f ? along : along + 180f;
        }

        public static Vector2 Beside(int landing, BoatWaters water)
        {
            Vector2 at = BoatMooring.Flat(HarborPlan.Landings[landing].Water), ashore = BoatMooring.Ashore(landing), along = new Vector2(ashore.y, -ashore.x);
            foreach (float side in new[] { Aside, -Aside })
                if (water.Free(at + along * side))
                    return at + along * side;
            return at - ashore * Aside;
        }
    }
}
