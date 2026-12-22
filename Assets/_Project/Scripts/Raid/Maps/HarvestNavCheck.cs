using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every other start, exit, squad post, waypoint, container, quest place and
    // reinforcement spot of Harvest Fields. Empty when all are reachable, otherwise one line per problem.
    public static class HarvestNavCheck
    {
        const float Snap = 2f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(HarvestLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            // a path from one start to the other holds both ways, so every start reaches everything below
            foreach (Vector2 spawn in HarvestLayout.PlayerStarts)
                Check(report, start.position, $"player start {spawn.x},{spawn.y}", new Vector3(spawn.x, 0f, spawn.y), 0.6f);
            foreach (ValeriaLayout.Exit e in HarvestLayout.Exits)
                Check(report, start.position, "exit " + e.Id, e.Position, Snap);
            foreach (HarvestLayout.Place place in HarvestLayout.QuestPlaces)
                Check(report, start.position, "quest place " + place.Id, new Vector3(place.At.x, 0f, place.At.y), Snap);
            foreach (HarvestLayout.Squad s in HarvestLayout.Squads)
            {
                Check(report, start.position, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Check(report, start.position, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (HarvestLayout.ContainerSpot c in HarvestLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            foreach (Vector2 spot in HarvestLayout.ReinforcementSpots)
                Check(report, start.position, $"reinforcements at {spot.x},{spot.y}", new Vector3(spot.x, 0f, spot.y), 8f);

            return report.ToString();
        }

        static void Check(StringBuilder report, Vector3 from, string label, Vector3 point, float snap)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit to, snap, NavMesh.AllAreas))
            {
                report.AppendLine(label + ": not on the NavMesh");
                return;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                report.AppendLine(label + ": no complete path from the start");
        }
    }
}
