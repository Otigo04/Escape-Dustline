using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of the Industrial Zone from the player start to every exit, container, squad post, waypoint,
    // quest place, story and reinforcement spot, each on its own floor.
    public static class IndustrialNavCheck
    {
        // a container or a story prop may stand on the point itself
        const float Snap = 2.5f;
        // how far the found point may be off in height: a floor is 4 m, half a stair must not count
        const float SameFloor = 0.6f;

        // True when everything is reachable; the report has one line per problem.
        public static bool Run(out string report)
        {
            var lines = new StringBuilder();
            if (!OnFloor(IndustrialLayout.PlayerStart, Snap, out Vector3 start))
            {
                report = "start is not on the NavMesh (not baked?)\n";
                return false;
            }

            foreach (IndustrialLayout.Exit e in IndustrialLayout.Exits)
                Check(lines, start, "exit " + e.Id, e.At, 0, Snap);
            foreach (IndustrialLayout.Container c in IndustrialLayout.Containers)
                Check(lines, start, "container " + c.Kind, c.At, c.Floor, Snap);
            foreach (IndustrialLayout.Squad s in IndustrialLayout.Squads)
            {
                Check(lines, start, "squad " + s.Id, s.At, s.Floor, Snap);
                for (int i = 0; i < s.Way.Length; i++)
                    Check(lines, start, $"squad {s.Id} waypoint {i}", s.Way[i], s.Floor, Snap);
            }
            foreach (IndustrialLayout.QuestSpot q in IndustrialLayout.QuestSpots)
                Check(lines, start, "quest place " + q.Id, q.At, q.Floor, Snap);
            foreach (IndustrialLayout.Story s in IndustrialLayout.Stories)
                Check(lines, start, "story " + s.Id, s.At, s.Floor, Snap);
            foreach (Vector2 spot in IndustrialLayout.ReinforcementSpots)
                Check(lines, start, "reinforcements", spot, 0, Snap);

            report = lines.ToString();
            return report.Length == 0;
        }

        static void Check(StringBuilder lines, Vector3 from, string label, Vector2 at, int floor, float snap)
        {
            label = $"{label} at {at.x}, {at.y} floor {floor}";
            if (!OnFloor(IndustrialLayout.World(at, floor), snap, out Vector3 to))
            {
                lines.AppendLine(label + ": not on the NavMesh of its floor");
                return;
            }

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                lines.AppendLine(label + ": no complete path from the start");
        }

        static bool OnFloor(Vector3 point, float snap, out Vector3 found)
        {
            bool hit = NavMesh.SamplePosition(point, out NavMeshHit at, snap, NavMesh.AllAreas);
            found = at.position;
            return hit && Mathf.Abs(at.position.y - point.y) < SameFloor;
        }
    }
}
