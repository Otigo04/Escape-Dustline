using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every other start, exit, squad post, waypoint, container, quest place,
    // falcon cache and reinforcement spot of Kestrel Quarry. Empty when all are reachable, otherwise one line per problem.
    // First with the buried ramps, as they are baked; then by the haul road alone, without a path over a buried ramp or into
    // the gorge: everything but the gorge must still be reached. Every place has to be found on its own level. Unity's path
    // search gives up after a number of steps, so a place also counts as reached when it has a path from one that was reached.
    public static class QuarryNavCheck
    {
        const float Snap = 2f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            if (!NavMesh.SamplePosition(QuarryLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            // a path from one start to the other holds both ways, so every start reaches everything below
            foreach (Vector2 spawn in QuarryLayout.PlayerStarts)
                Find(report, open, $"player start {spawn.x},{spawn.y}", QuarryLayout.On(spawn), 0.6f);
            foreach (var e in QuarryLayout.Exits)
                Find(report, open, "exit " + e.Id, QuarryLayout.ExitPosition(e), Snap);
            foreach (var place in QuarryLayout.QuestPlaces)
                Find(report, open, "quest place " + place.Id, QuarryLayout.On(place.At), Mathf.Max(Snap, place.Radius));
            foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
            {
                Find(report, open, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Find(report, open, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                Find(report, open, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    Find(report, open, $"{s.Id} behind door {i}", s.Door(i) - s.Front(i) * 1.2f, 0.8f);
            foreach (Vector3 cache in QuarryLayout.FalconCaches)
                Find(report, open, $"falcon cache at {cache.x},{cache.z}", cache, 1f);
            foreach (Vector3 camp in QuarryLayout.FalconCamps)
                Find(report, open, $"falcon camp at {camp.x},{camp.z}", camp, 1f);
            foreach (QuarryLayout.BlastBoxSpot box in QuarryLayout.BlastBoxes)
                Find(report, open, "the box of " + box.Site, box.Position, 1.2f);
            Find(report, open, "the lever of the crusher", QuarryLayout.CrusherLever, 1.2f);
            Find(report, open, "the start of the ropeway", QuarryPlan.Ropeway[0], 1f);
            Find(report, open, "the end of the ropeway", QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1], 1f);
            foreach (Vector2 spot in QuarryLayout.ReinforcementSpots)
                Find(report, open, $"reinforcements at {spot.x},{spot.y}", QuarryLayout.On(spot), 3f);

            foreach ((string label, Vector3 _) in Walk(start.position, open, false))
                report.AppendLine(label + ": no complete path from the start");
            foreach ((string label, Vector3 at) in Walk(start.position, open, true))
                if (!QuarryPlan.Vein.Contains(new Vector2(at.x, at.z)))
                    report.AppendLine(label + ": cannot be reached by the haul road alone");
            return report.ToString();
        }

        // What is left without a path. haulOnly: paths over what is still buried do not count.
        static List<(string label, Vector3 at)> Walk(Vector3 start, List<(string label, Vector3 at)> places, bool haulOnly)
        {
            var open = new List<(string label, Vector3 at)>(places);
            // the shortest way may lead over a buried ramp although the haul road gets there too, so it goes along that road
            if (haulOnly)
                foreach (Vector3 p in QuarryLayout.HaulRoad)
                    if (NavMesh.SamplePosition(p, out NavMeshHit on, 1f, NavMesh.AllAreas))
                        open.Add(($"the haul road at {p.x},{p.z}", on.position));
            var reached = new List<Vector3> { start };
            var walk = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    if (!NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, walk) || walk.status != NavMeshPathStatus.PathComplete || haulOnly && Buried(walk.corners))
                        continue;
                    reached.Add(open[k].at);
                    open.RemoveAt(k);
                }
            return open;
        }

        static bool Buried(Vector3[] corners)
        {
            for (int i = 1; i < corners.Length; i++)
            {
                float length = (corners[i] - corners[i - 1]).magnitude;
                for (float d = 0f; d <= length; d += 1f)
                {
                    Vector3 p = Vector3.MoveTowards(corners[i - 1], corners[i], d);
                    if (QuarryPlan.Vein.Contains(new Vector2(p.x, p.z)))
                        return true;
                    foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
                    {
                        bool alongX = Mathf.Abs(r.To.x - r.From.x) > 1f;
                        float along = alongX ? p.x - r.From.x : p.z - r.From.z, across = alongX ? p.z - r.From.z : p.x - r.From.x;
                        if (r.Buried && along > 4f && along < 15f && Mathf.Abs(across) < r.Width * 0.5f)
                            return true;
                    }
                }
            }
            return false;
        }

        static void Find(StringBuilder report, List<(string, Vector3)> open, string label, Vector3 point, float snap)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit to, snap, NavMesh.AllAreas) && Mathf.Abs(to.position.y - point.y) < 1f)
                open.Add((label, to.position));
            else
                report.AppendLine(label + ": not on the NavMesh of its level");
        }
    }
}
