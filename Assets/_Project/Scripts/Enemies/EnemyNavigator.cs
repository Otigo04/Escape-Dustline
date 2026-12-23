using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // The pure part of path following: which way to walk, given the corners of a path.
    public static class PathSteering
    {
        const float CornerHeight = 1.2f;

        // corners[0] is the start of the path, so following begins at index 1. Corners closer than `reach` are skipped.
        // Flat and normalized. Without a corner left it points straight at the goal.
        // On a map with storeys a corner also has to be reached in height (feet), so a stair is not cut short.
        public static Vector3 Steer(Vector3 from, Vector3[] corners, ref int index, float reach, Vector3 goal, float feet = 0f)
        {
            while (corners != null && index < corners.Length)
            {
                Vector3 to = corners[index] - from;
                to.y = 0f;
                if (to.sqrMagnitude > reach * reach || (Storeys.Active && Mathf.Abs(corners[index].y - feet) > CornerHeight))
                    return to.normalized;
                index++;
            }

            Vector3 straight = goal - from;
            straight.y = 0f;
            return straight.sqrMagnitude > 1e-6f ? straight.normalized : Vector3.zero;
        }
    }

    // Lets an enemy walk around walls: asks the NavMesh for a path now and then and hands out the direction to the next
    // corner. It does not move anything itself (the enemy has a CharacterController, so no NavMeshAgent). Without a
    // baked NavMesh, as in Valeria, or without a path, it points straight at the goal and HasPath stays false.
    public sealed class EnemyNavigator
    {
        const float RepathSeconds = 0.4f;
        const float CornerReach = 0.6f;
        const float EndReach = 0.8f;
        const float SnapDistance = 3f;
        const float GoalMovedSqr = 4f;

        // created on first use: Unity forbids NavMeshPath in a MonoBehaviour field initializer, where enemies keep this
        NavMeshPath path;
        Vector3[] corners = new Vector3[0];
        int next = 1;
        float nextRepath;
        Vector3 pathGoal;

        public bool HasPath { get; private set; }

        bool onMesh;
        float nextProbe = float.NegativeInfinity;

        // Has this map a NavMesh (and so walls that count)? HasPath does not tell: it is false for a guard that has not walked
        // yet and for a goal nobody can reach.
        public bool OnMesh(Vector3 from, float time)
        {
            if (onMesh || time < nextProbe)
                return onMesh;
            nextProbe = time + 1f;
            onMesh = Storeys.Sample(from, Storeys.FeetOf(from), SnapDistance, out _);
            return onMesh;
        }

        // Stands where the way ends: there is none, or it stops short of a goal that cannot be reached (a spot in a wall).
        public bool AtEnd(Vector3 from)
        {
            if (!onMesh)
                return false;
            if (!HasPath)
                return true;
            if (next < corners.Length - 1)
                return false;
            Vector3 left = corners[corners.Length - 1] - from;
            if (Storeys.Active && Mathf.Abs(corners[corners.Length - 1].y - Storeys.FeetOf(from)) > 1.2f)
                return false;
            left.y = 0f;
            return left.sqrMagnitude < EndReach * EndReach;
        }

        public Vector3 Direction(Vector3 from, Vector3 goal, float time)
        {
            if (time >= nextRepath || (goal - pathGoal).sqrMagnitude > GoalMovedSqr)
            {
                Repath(from, goal);
                nextRepath = time + RepathSeconds;
            }

            return PathSteering.Steer(from, corners, ref next, CornerReach, goal, Storeys.FeetOf(from));
        }

        void Repath(Vector3 from, Vector3 goal)
        {
            pathGoal = goal;
            HasPath = false;
            corners = new Vector3[0];
            next = 1;

            if (!Storeys.Sample(from, Storeys.FeetOf(from), SnapDistance, out Vector3 a))
                return;
            onMesh = true;
            // the goal is a character's middle or a spot on the ground, both nearest to their own storey
            if (!Storeys.Sample(goal, goal.y, SnapDistance, out Vector3 b))
                return;
            path ??= new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status == NavMeshPathStatus.PathInvalid)
                return;

            corners = path.corners;
            HasPath = corners.Length > 1;
        }
    }
}
