using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh from the player start to every other start, exit, squad post, waypoint, container, quest place and
    // reinforcement spot of Blackpine Forest. Empty when all are reachable, otherwise one line per problem.
    public static class ForestNavCheck
    {
        const float Snap = 2f;

        public static string Run()
        {
            var report = new StringBuilder();
            if (!NavMesh.SamplePosition(ForestLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            // a path from one start to the other holds both ways, so every start reaches everything below
            foreach (Vector2 spawn in ForestLayout.PlayerStarts)
                Check(report, start.position, $"player start {spawn.x},{spawn.y}", ForestLayout.On(spawn), 0.6f);
            foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                Check(report, start.position, "exit " + e.Id, e.Position, Snap);
            foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                Check(report, start.position, "quest place " + place.Id, ForestLayout.On(place.At), Snap);
            foreach (ForestLayout.Squad s in ForestLayout.Squads)
            {
                Check(report, start.position, "squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Check(report, start.position, $"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                Check(report, start.position, $"container {c.Model} at {c.X},{c.Z}", c.Position, Snap);
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    Check(report, start.position, $"{s.Id} behind door {i}", s.Door(i) - s.Front(i) * 1.2f, 0.8f);
            foreach (Vector2[] path in ForestLayout.WolfPaths)
                foreach (Vector2 p in path)
                    Check(report, start.position, $"wolf path at {p.x},{p.y}", ForestLayout.On(p), 1f);
            foreach (Vector2 p in ForestLayout.FirmIce)
                Check(report, start.position, $"firm ice at {p.x},{p.y}", ForestLayout.On(p), 0.6f);
            foreach (Vector2 spot in ForestLayout.ReinforcementSpots)
                Check(report, start.position, $"reinforcements at {spot.x},{spot.y}", ForestLayout.On(spot), 8f);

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
