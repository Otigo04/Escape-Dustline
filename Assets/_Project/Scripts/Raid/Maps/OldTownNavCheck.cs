using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of Old Tungelheim: from the first start to every other one, both floors and the roof of every
    // house, exits, squads, waypoints, containers, quest places, marksmen, vaults and stairs, each on its own storey. The
    // tunnel is an island: it is walked from the foot of its stairs. A leap over an alley carries on where the NavMesh ends;
    // a roof that is only reached that way is fine. Unity's path search gives up after
    // a number of steps, so a place also counts as reached from any place that was reached. Empty = all right, otherwise one
    // line per problem.
    public static class OldTownNavCheck
    {
        const float Snap = 2f, SameFloor = 0.6f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            void Find(string label, Vector3 point, float snap = Snap)
            {
                if (OnFloor(point, snap, out Vector3 found))
                    open.Add(($"{label} at {point.x:0.#},{point.z:0.#} level {Layout.LevelOf(point)}", found));
                else
                    report.AppendLine($"{label} at {point.x:0.#},{point.z:0.#} level {Layout.LevelOf(point)}: not on the NavMesh of its level");
            }

            if (!OnFloor(Layout.PlayerStart, Snap, out Vector3 first))
                return "the start is not on the NavMesh (not baked?)\n";
            var reached = new List<Vector3> { first };
            if (OnFloor(OldTownPlan.Stairs[0].Below, Snap, out Vector3 below))
                reached.Add(below);
            else
                report.AppendLine("the foot of the stair " + OldTownPlan.Stairs[0].Id + " is not on the NavMesh");

            foreach (Vector2 start in Layout.PlayerStarts)
                Find("player start", Layout.At(start.x, start.y), 0.6f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Find("exit " + e.Id, Layout.ExitPosition(e), 1f);
            foreach (OldTownPlan.House h in OldTownPlan.Houses)
            {
                Vector2 c = h.Area.center;
                Find("south door of " + h.Id, Layout.SouthDoor(h), 0.8f);
                Find("north door of " + h.Id, Layout.NorthDoor(h), 0.8f);
                Find("the shop of " + h.Id, Layout.At(c.x, h.Area.yMin + 2f), 1.5f);
                Find("the back room of " + h.Id, Layout.At(c.x, h.Area.yMax - 1.6f), 1.5f);
                Find("the flat of " + h.Id, Layout.At(c.x, h.Area.yMin + 4f, 1), 2.5f);
                Find("the roof of " + h.Id, Layout.At(c.x, h.Area.yMin + 4f, 2), 2.5f);
            }
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                Find("quest place " + q.Id, q.Position, Mathf.Max(Snap, q.Radius));
            foreach (Layout.Squad s in Layout.Squads)
            {
                Find("squad " + s.Id, s.Position);
                foreach (Vector3 w in s.Waypoints)
                    Find("waypoint of squad " + s.Id, w);
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                Find("container " + c.Model, c.Position);
            foreach (Layout.Sniper s in Layout.Snipers)
                Find("marksman on " + s.House, s.Position, 1f);
            foreach (Layout.Vault v in Layout.Vaults())
                Find("the vault " + v.Id, v.Inside(0f, 0.8f), 0.8f);
            foreach (OldTownPlan.TunnelStair s in OldTownPlan.Stairs)
            {
                Find("the stair " + s.Id, s.Town, 0.8f);
                Find("the foot of the stair " + s.Id, s.Below, 0.8f);
            }
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                Find("the way " + link.Id + " from", link.From, 0.8f);
                Find("the way " + link.Id + " to", link.To, 0.8f);
            }
            Find("the boss", OldTownPlan.BossHome);
            foreach (Vector3 p in Layout.FloatCourse)
                Find("the way of the float", p, 1f);

            foreach ((string label, Vector3 _) in Walk(reached, open, true))
                report.AppendLine(label + ": cannot be reached");
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
                if (link.Kind == OldTownPlan.LinkKind.Bridge && !Joined(link.From, link.To))
                    report.AppendLine($"nobody can walk over the bridge {link.Id}");
            return report.ToString();
        }

        // the bridge itself, not some way round
        static bool Joined(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            if (!OnFloor(from, 0.8f, out Vector3 a) || !OnFloor(to, 0.8f, out Vector3 b) || !NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += (path.corners[i] - path.corners[i - 1]).magnitude;
            return length < (b - a).magnitude * 1.3f + 1f;
        }

        // What is left without a path. leaps: over the alleys too.
        static List<(string label, Vector3 at)> Walk(List<Vector3> from, List<(string label, Vector3 at)> places, bool leaps)
        {
            var open = new List<(string label, Vector3 at)>(places);
            var reached = new List<Vector3>(from);
            var path = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
            {
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    if (!NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        continue;
                    reached.Add(open[k].at);
                    open.RemoveAt(k);
                }
                if (!leaps)
                    continue;
                foreach (OldTownPlan.Link link in OldTownPlan.Links)
                    if (link.Kind == OldTownPlan.LinkKind.Jump)
                    {
                        if (Near(reached[i], link.From))
                            Land(link.To);
                        else if (Near(reached[i], link.To))
                            Land(link.From);
                    }
            }
            return open;

            void Land(Vector3 at)
            {
                if (OnFloor(at, 0.8f, out Vector3 found) && !reached.Exists(r => (r - found).sqrMagnitude < 0.01f))
                    reached.Add(found);
            }
        }

        static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1.2f;

        static bool OnFloor(Vector3 point, float snap, out Vector3 found)
        {
            bool hit = NavMesh.SamplePosition(point, out NavMeshHit at, snap, NavMesh.AllAreas);
            found = at.position;
            return hit && Mathf.Abs(at.position.y - point.y) < SameFloor;
        }
    }
}
