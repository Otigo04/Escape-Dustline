using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every other start, exit, squad post, waypoint, container, quest place and
    // reinforcement spot of Tungelheim Depot. Empty when all are reachable, otherwise one line per problem.
    public static class DepotNavCheck
    {
        const float Snap = 2f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(DepotLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            // a path from one start to the other holds both ways, so every start reaches everything below
            foreach (Vector2 spawn in DepotLayout.PlayerStarts)
                Check(report, start.position, $"player start {spawn.x},{spawn.y}", DepotLayout.On(spawn), 0.6f);
            foreach (ValeriaLayout.Exit e in DepotLayout.Exits)
                Check(report, start.position, "exit " + e.Id, DepotLayout.On(new Vector2(e.Position.x, e.Position.z)), Snap);
            foreach (HarvestLayout.Place place in DepotLayout.QuestPlaces)
                Check(report, start.position, "quest place " + place.Id, DepotLayout.On(place.At), Snap);
            foreach (DepotLayout.Squad s in DepotLayout.Squads)
            {
                Check(report, start.position, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Check(report, start.position, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (DepotLayout.ContainerSpot c in DepotLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            // into every carriage, not only up to its door
            foreach (DepotLayout.Structure s in DepotLayout.Structures)
                if (s.Floor > 0f)
                    for (int i = 0; i < s.Doors.Length; i++)
                    {
                        Vector3 inside = s.Door(i) - s.Front(i) * 0.9f;
                        Check(report, start.position, $"{s.Id} behind door {i}", new Vector3(inside.x, s.Floor, inside.z), 0.6f);
                    }
            foreach (Vector2 spot in DepotLayout.ReinforcementSpots)
                Check(report, start.position, $"reinforcements at {spot.x},{spot.y}", DepotLayout.On(spot), 8f);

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
