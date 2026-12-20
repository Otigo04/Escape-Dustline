using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every extraction, squad post and container of the layout.
    // Returns an empty string when all of them are reachable, otherwise one line per problem.
    public static class SuburbsNavCheck
    {
        const float Snap = 3f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(SuburbsLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            foreach (SuburbsLayout.Extraction e in SuburbsLayout.Extractions)
                Check(report, start.position, "extraction " + e.Id, e.Position);
            foreach (SuburbsLayout.Squad s in SuburbsLayout.Squads)
            {
                Check(report, start.position, "squad " + s.Id, s.Position);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Check(report, start.position, $"squad {s.Id} waypoint {i}", s.Waypoints[i]);
            }
            foreach (SuburbsLayout.ContainerSpot c in SuburbsLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));

            return report.ToString();
        }

        static void Check(StringBuilder report, Vector3 from, string label, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out NavMeshHit to, Snap, NavMesh.AllAreas))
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
