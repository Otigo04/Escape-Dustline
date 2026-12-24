using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum WolfKind { Wolf, Alpha, Hound }

    // Something a pack can hunt.
    public struct WolfPrey
    {
        public int Id;
        public Vector3 Position;
        public Vector3 Velocity;
        public bool IsPlayer;
    }

    // The numbers of the wolves and their small rules, as plain C# so they can be tested. All distances are flat.
    public static class WolfRules
    {
        // all packs together, hounds included
        public const int MostAlive = 10;

        // half of the pack dead: the rest runs
        public const float FleeShare = 0.5f;
        // wolves keep this far from a burning campfire
        public const float FireDistance = 5f;
        const float FireMargin = 0.6f;

        public const float Sight = 16f;
        // a hunted prey is only lost beyond this
        public const float LoseSight = 26f;
        // the pack changes its prey only for one that is this much closer
        public const float Loyalty = 4f;
        // a prey beside a fire counts as this much further away
        const float FireShyness = 12f;

        public const float WalkSpeed = 1.5f * Dustline.World.Pace.Walk, TrotSpeed = 3.4f * Dustline.World.Pace.Walk,
            RunSpeed = 6.8f * Dustline.World.Pace.Walk, StalkSpeed = 1.5f * Dustline.World.Pace.Walk;

        public const float RingRadius = 5.2f;

        // The attack: ducks (the warning), leaps in a straight line, stands for a moment.
        public const float CrouchSeconds = 0.65f;
        // the direction is fixed this long before the leap
        public const float AimLock = 0.15f;
        public const float LeapSeconds = 0.5f;
        public const float LeapFrom = 4.6f, LeapMost = 5.6f, LeapLeast = 2f;
        public const float RecoverSeconds = 0.85f;
        // middle to middle; bodies touch at about 1 m
        public const float BiteReach = 1.25f;
        // the leap leads a running prey only in part: a change of direction or a dodge gets away
        const float Lead = 0.6f;

        // Enemies hurt each other at half damage (Factions). A bite is meant to count in full against raiders too.
        public const float RaiderBite = 2f;

        public static float Health(WolfKind kind) => kind == WolfKind.Alpha ? 80f : kind == WolfKind.Hound ? 60f : 45f;
        public static float Damage(WolfKind kind) => kind == WolfKind.Alpha ? 15f : 12f;

        public static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        // A single animal has no half, a hound obeys to the end.
        public static bool Flees(int total, int dead, bool hounds) => !hounds && total > 1 && dead >= total * FleeShare;

        // How many may attack at the same time, the others threaten.
        public static int Attackers(int alive) => alive >= 4 ? 2 : alive > 0 ? 1 : 0;

        // How many of a wish still fit under the limit.
        public static int Room(int alive, int wish) => Mathf.Clamp(MostAlive - alive, 0, Mathf.Max(0, wish));

        public static bool NearFire(Vector3 p, IReadOnlyList<Vector3> fires, float distance = FireDistance)
        {
            for (int i = 0; fires != null && i < fires.Count; i++)
                if (Flat(p, fires[i]) < distance)
                    return true;
            return false;
        }

        // The same place, or the nearest one outside the light of the fires.
        public static Vector3 OutOfFire(Vector3 p, IReadOnlyList<Vector3> fires)
        {
            // twice, because leaving one fire may lead into the next
            for (int round = 0; round < 2 && fires != null; round++)
            {
                for (int i = 0; i < fires.Count; i++)
                {
                    float distance = Flat(p, fires[i]);
                    if (distance >= FireDistance + FireMargin)
                        continue;
                    Vector3 away = distance > 0.05f ? new Vector3(p.x - fires[i].x, 0f, p.z - fires[i].z) / distance : Vector3.right;
                    p = new Vector3(fires[i].x, p.y, fires[i].z) + away * (FireDistance + FireMargin);
                }
            }
            return p;
        }

        // Where to run so that the way does not lead through a fire: the goal, or a point beside the fire.
        public static Vector3 AroundFire(Vector3 from, Vector3 goal, IReadOnlyList<Vector3> fires)
        {
            goal = OutOfFire(goal, fires);
            for (int i = 0; fires != null && i < fires.Count; i++)
            {
                Vector3 way = goal - from;
                way.y = 0f;
                float length = way.magnitude;
                if (length < 0.1f)
                    return goal;
                way /= length;
                Vector3 to = fires[i] - from;
                to.y = 0f;
                float along = to.x * way.x + to.z * way.z;
                // behind it, beyond the goal, or it stands inside already and just walks out
                if (along <= 0f || along >= length || to.magnitude < FireDistance)
                    continue;
                var side = new Vector3(way.z, 0f, -way.x);
                float off = to.x * side.x + to.z * side.z;
                if (Mathf.Abs(off) >= FireDistance)
                    continue;
                return new Vector3(fires[i].x, goal.y, fires[i].z) + side * ((off > 0f ? -1f : 1f) * (FireDistance + 1.5f));
            }
            return goal;
        }

        // The prey closest to the pack, -1 without one. It stays with the one it has unless another is clearly closer, and
        // prefers one that does not sit by a fire (fires null: does not care).
        public static int Choose(Vector3 from, IReadOnlyList<WolfPrey> prey, int currentId, IReadOnlyList<Vector3> fires)
        {
            int best = -1;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < prey.Count; i++)
            {
                float score = Flat(from, prey[i].Position);
                if (prey[i].Id == currentId)
                    score -= Loyalty;
                if (NearFire(prey[i].Position, fires))
                    score += FireShyness;
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        // Where a leap ends that starts now: a little behind the prey, so the bite falls into the flight.
        public static Vector3 LeapGoal(Vector3 from, in WolfPrey prey)
        {
            Vector3 aim = prey.Position + prey.Velocity * (Lead * (AimLock + LeapSeconds * 0.6f));
            Vector3 way = aim - from;
            way.y = 0f;
            float distance = way.magnitude;
            way = distance > 0.05f ? way / distance : Vector3.forward;
            return from + way * Mathf.Clamp(distance + 0.5f, LeapLeast, LeapMost);
        }

        // progress of the leap 0..1: the jaws are open between take-off and landing
        public static bool Bites(Vector3 wolf, Vector3 prey, float progress) => progress > 0.2f && progress < 0.95f && Flat(wolf, prey) <= BiteReach;

        // Away from the danger, inside the map. Tries eight directions, so nobody runs into the edge.
        public static Vector3 FleeGoal(Vector3 from, Vector3 danger, float half)
        {
            const float Far = 26f;
            Vector3 best = from;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                var p = new Vector3(Mathf.Clamp(from.x + Mathf.Sin(angle) * Far, -half, half), from.y, Mathf.Clamp(from.z + Mathf.Cos(angle) * Far, -half, half));
                // not past the danger
                float towards = (p.x - from.x) * (danger.x - from.x) + (p.z - from.z) * (danger.z - from.z);
                float score = Flat(p, danger) - (towards > 0f ? 30f : 0f);
                if (score <= bestScore)
                    continue;
                bestScore = score;
                best = p;
            }
            return best;
        }
    }
}
