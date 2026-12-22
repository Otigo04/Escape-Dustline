using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every other start, exit, squad post, waypoint, container, quest place and
    // reinforcement spot of Blackpine Forest. Empty when all are reachable, otherwise one line per problem. Unity's path search
    // gives up after a number of steps and the wood is large, so a place also counts as reached when it has a path from a place
    // that was reached before (as in IndustrialNavCheck).
    public static class ForestNavCheck
    {
        const float Snap = 2f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            if (!NavMesh.SamplePosition(ForestLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            // a path from one start to the other holds both ways, so every start reaches everything below
            foreach (Vector2 spawn in ForestLayout.PlayerStarts)
                Find(report, open, $"player start {spawn.x},{spawn.y}", ForestLayout.On(spawn), 0.6f);
            foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                Find(report, open, "exit " + e.Id, e.Position, Snap);
            foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                Find(report, open, "quest place " + place.Id, ForestLayout.On(place.At), Mathf.Max(Snap, place.Radius * 0.8f));
            foreach (ForestLayout.Squad s in ForestLayout.Squads)
            {
                Find(report, open, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Find(report, open, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                Find(report, open, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    Find(report, open, $"{s.Id} behind door {i}", s.Door(i) - s.Front(i) * 1.2f, 0.8f);
            foreach (Vector2[] path in ForestLayout.WolfPaths)
                foreach (Vector2 p in path)
                    Find(report, open, $"wolf path at {p.x},{p.y}", ForestLayout.On(p), 1f);
            foreach (Vector2 p in ForestLayout.FirmIce)
                Find(report, open, $"firm ice at {p.x},{p.y}", ForestLayout.On(p), 0.6f);
            foreach (Vector2 spot in ForestLayout.ReinforcementSpots)
                Find(report, open, $"reinforcements at {spot.x},{spot.y}", ForestLayout.On(spot), 8f);

            var reached = new List<Vector3> { start.position };
            var walk = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    if (!NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, walk) || walk.status != NavMeshPathStatus.PathComplete)
                        continue;
                    reached.Add(open[k].at);
                    open.RemoveAt(k);
                }
            foreach ((string label, Vector3 _) in open)
                report.AppendLine(label + ": no complete path from the start");
            return report.ToString();
        }

        static void Find(StringBuilder report, List<(string, Vector3)> open, string label, Vector3 point, float snap)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit to, snap, NavMesh.AllAreas))
                open.Add((label, to.position));
            else
                report.AppendLine(label + ": not on the NavMesh");
        }
    }
}
