using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every exit, squad post, waypoint, container and reinforcement spot
    // of Valeria. Empty when all are reachable, otherwise one line per problem.
    public static class ValeriaNavCheck
    {
        const float Snap = 3f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(ValeriaLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                Check(report, start.position, "exit " + e.Id, e.Position, Snap);
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
            {
                Check(report, start.position, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Check(report, start.position, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            foreach (Vector2 spot in ValeriaLayout.ReinforcementSpots)
                Check(report, start.position, $"reinforcements at {spot.x},{spot.y}", new Vector3(spot.x, 0f, spot.y), 8f);

            return report.ToString();
        }

        // walking length along the NavMesh, -1 without a path
        public static float PathLength(Vector3 from, Vector3 to)
        {
            if (!NavMesh.SamplePosition(from, out NavMeshHit a, Snap, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out NavMeshHit b, Snap, NavMesh.AllAreas))
                return -1f;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return -1f;
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return length;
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
