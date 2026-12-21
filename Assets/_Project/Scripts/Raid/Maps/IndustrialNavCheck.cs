using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of the Industrial Zone from the player start to every exit, container, squad post, waypoint,
    // quest place, story and reinforcement spot, each on its own floor. Unity's path search gives up after a number of
    // steps and the zone is large, so the far corner has no path straight from the start: a place also counts as reached
    // when it has one from a place that was reached before.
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

            var open = new List<(string label, Vector3 at, bool vault)>();
            foreach (IndustrialLayout.Exit e in IndustrialLayout.Exits)
                Add(lines, open, "exit " + e.Id, e.At, 0, Snap);
            foreach (IndustrialLayout.Container c in IndustrialLayout.Containers)
                Add(lines, open, "container " + c.Kind, c.At, c.Floor, Snap);
            foreach (IndustrialLayout.Squad s in IndustrialLayout.Squads)
            {
                Add(lines, open, "squad " + s.Id, s.At, s.Floor, Snap);
                for (int i = 0; i < s.Way.Length; i++)
                    Add(lines, open, $"squad {s.Id} waypoint {i}", s.Way[i], s.Floor, Snap);
            }
            foreach (IndustrialLayout.QuestSpot q in IndustrialLayout.QuestSpots)
                Add(lines, open, "quest place " + q.Id, q.At, q.Floor, Snap);
            foreach (IndustrialLayout.Story s in IndustrialLayout.Stories)
                Add(lines, open, "story " + s.Id, s.At, s.Floor, Snap);
            foreach (Vector2 spot in IndustrialLayout.ReinforcementSpots)
                Add(lines, open, "reinforcements", spot, 0, Snap);

            var reached = new List<Vector3> { start };
            var path = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    if (!NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        continue;
                    if (open[k].vault)
                        lines.AppendLine(open[k].label + ": the vault is open");
                    reached.Add(open[k].at);
                    open.RemoveAt(k);
                }

            // the vault stays shut until the power fails or the Foreman falls (VaultDoor)
            foreach ((string label, Vector3 _, bool _) in open.Where(o => !o.vault))
                lines.AppendLine(label + ": no path from the start");
            report = lines.ToString();
            return report.Length == 0;
        }

        // The locked room on the ground floor of the Foreman's tower.
        static readonly Rect Vault = Rect.MinMaxRect(86.4f, 84.4f, 92.6f, 90f);

        static void Add(StringBuilder lines, List<(string, Vector3, bool)> open, string label, Vector2 at, int floor, float snap)
        {
            label = $"{label} at {at.x}, {at.y} floor {floor}";
            if (OnFloor(IndustrialLayout.World(at, floor), snap, out Vector3 to))
                open.Add((label, to, floor == 0 && Vault.Contains(at)));
            else
                lines.AppendLine(label + ": not on the NavMesh of its floor");
        }

        static bool OnFloor(Vector3 point, float snap, out Vector3 found)
        {
            bool hit = NavMesh.SamplePosition(point, out NavMeshHit at, snap, NavMesh.AllAreas);
            found = at.position;
            return hit && Mathf.Abs(at.position.y - point.y) < SameFloor;
        }
    }
}
