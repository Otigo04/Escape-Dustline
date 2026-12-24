using Dustline.Combat;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Loot
{
    // Can the player reach a container, a body or a pickup, or does a wall stand in between? The line runs at chest height,
    // so a counter, sandbags or a fence are no wall, and it tries the middle and both sides, so a post is none either.
    // Never walls: the thing itself, other containers, bodies, what a shot breaks, and furniture the thing stands in.
    public static class ReachLine
    {
        // height of the line over the feet: lower things are reached over
        public const float OverCover = 1.4f;
        const float EyeLift = OverCover - Storeys.CentreHeight;
        // the line ends this share of the way from the edge to the middle, so an edge that pokes through a wall does not count
        const float Inwards = 0.35f;
        // how far to the sides of the middle it looks
        const float Side = 0.6f, BodySide = 0.35f;
        // a step or a truck bed is no other level
        const float Level = 0.6f;
        // where the player could stand: distance from the edge, how close the NavMesh has to come
        const float StandOff = 0.55f, StandWithin = 0.45f;
        const int Directions = 12;

        static readonly RaycastHit[] hits = new RaycastHit[24];

        // player: the middle of the player (transform.position). own: its collider, null for a body or a pickup.
        public static bool Free(Vector3 player, Transform thing, Collider own, float ground)
        {
            float feet = player.y - Storeys.CentreHeight;
            if (FreeAt(player, thing, own, player.y + EyeLift))
                return true;
            // it stands higher or lower: along a stair the line leans with it
            return Storeys.Active && Mathf.Abs(ground - feet) > Level && FreeAt(player, thing, own, ground + OverCover);
        }

        static bool FreeAt(Vector3 player, Transform thing, Collider own, float height)
        {
            Vector3 eye = player + Vector3.up * EyeLift;
            Vector3 middle = own != null ? own.bounds.center : thing.position;
            Vector3 way = middle - player;
            way.y = 0f;
            // he stands on it
            if (way.sqrMagnitude < 0.04f)
                return true;

            Vector3 side = Vector3.Cross(Vector3.up, way.normalized);
            if (own == null)
            {
                Vector3 at = new Vector3(middle.x, height, middle.z);
                // the sides only count if no wall lies between them and the middle
                return Open(eye, at, thing, middle)
                    || Open(eye, at + side * BodySide, thing, middle) && Open(at + side * BodySide, at, thing, middle)
                    || Open(eye, at - side * BodySide, thing, middle) && Open(at - side * BodySide, at, thing, middle);
            }

            Vector3 near = Edge(own, middle, new Vector3(player.x, middle.y, player.z));
            return Open(eye, At(near, height), thing, middle)
                || Open(eye, At(Edge(own, middle, near + side * Side), height), thing, middle)
                || Open(eye, At(Edge(own, middle, near - side * Side), height), thing, middle);
        }

        static Vector3 Edge(Collider own, Vector3 middle, Vector3 from) => Vector3.Lerp(own.ClosestPoint(from), middle, Inwards);

        static Vector3 At(Vector3 p, float height) => new Vector3(p.x, height, p.z);

        static bool Open(Vector3 from, Vector3 to, Transform thing, Vector3 middle)
        {
            Vector3 way = to - from;
            int count = Physics.RaycastNonAlloc(from, way.normalized, hits, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (IsWall(hits[i].collider, thing, middle))
                    return false;
            return true;
        }

        static bool IsWall(Collider c, Transform thing, Vector3 middle) =>
            !c.transform.IsChildOf(thing) && !Holds(c, middle) && c.GetComponentInParent<LootContainer>() == null
            && c.GetComponentInParent<Health>() == null && c.GetComponentInParent<Destructible>() == null;

        // A desk or a shelf around the thing. Only boxes: a mesh cannot tell what is inside it.
        static bool Holds(Collider c, Vector3 point)
        {
            if (!(c is BoxCollider box))
                return false;
            Vector3 p = box.transform.InverseTransformPoint(point) - box.center;
            return Mathf.Abs(p.x) <= box.size.x * 0.5f && Mathf.Abs(p.y) <= box.size.y * 0.5f && Mathf.Abs(p.z) <= box.size.z * 0.5f;
        }

        // Is there a place next to it to stand on from which the line is free? Without one the line proves nothing (a crate
        // deep in a wreck, a body on a moving tram), and the thing stays within reach as before.
        public static bool HasOpenSide(Transform thing, Collider own, float ground, float feet)
        {
            Vector3 middle = own != null ? own.bounds.center : thing.position;
            for (int i = 0; i < Directions; i++)
            {
                float a = i * Mathf.PI * 2f / Directions;
                var direction = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 edge = own != null ? own.ClosestPoint(middle + direction * 6f) : middle;
                Vector3 stand = new Vector3(edge.x, feet, edge.z) + direction * StandOff;
                if (NavMesh.SamplePosition(stand, out NavMeshHit hit, StandWithin, NavMesh.AllAreas)
                    && Free(hit.position + Vector3.up * Storeys.CentreHeight, thing, own, ground))
                    return true;
            }
            return false;
        }

        // The answer for one thing, with the search for an open side remembered: it only runs when a line is blocked, and
        // again when the thing was moved or some seconds passed (a door opened, a wall fell).
        public struct Memory
        {
            const float Seconds = 4f, Moved = 0.5f;
            Vector3 at;
            float until;
            bool openSide;

            public bool Reaches(Vector3 player, Transform thing, Collider own, float ground)
            {
                if (Free(player, thing, own, ground))
                    return true;
                if (Time.time >= until || (thing.position - at).sqrMagnitude > Moved * Moved)
                {
                    at = thing.position;
                    until = Time.time + Seconds;
                    openSide = HasOpenSide(thing, own, ground, player.y - Storeys.CentreHeight);
                }
                return !openSide;
            }
        }
    }
}
