using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of Hollow Mine from the player start to every other start, exit, post, waypoint, container and
    // stone of the arena, and looks that nobody can walk on the lake or in the rock. Empty when all is well, otherwise one line
    // per problem. Unity's path search gives up after a number of steps, so a place also counts as reached from one that was.
    public static class MineNavCheck
    {
        const float Snap = 1.5f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            if (!NavMesh.SamplePosition(MineLayout.PlayerStart, out NavMeshHit start, Snap, NavMesh.AllAreas))
                return "start is not on the NavMesh (not baked?)\n";

            void Find(string label, Vector3 point, float snap)
            {
                if (NavMesh.SamplePosition(point, out NavMeshHit to, snap, NavMesh.AllAreas) && Mathf.Abs(to.position.y - point.y) < 0.5f)
                    open.Add((label, to.position));
                else
                    report.AppendLine(label + ": not on the NavMesh");
            }

            foreach (Vector2 spawn in MineLayout.PlayerStarts)
                Find($"player start {spawn.x},{spawn.y}", MineLayout.On(spawn), 0.6f);
            foreach (ValeriaLayout.Exit e in MineLayout.Exits)
                Find("exit " + e.Id, e.Position, 1f);
            foreach (MineLayout.Squad s in MineLayout.Squads)
            {
                Find("squad " + s.Id, s.Position, Snap);
                for (int i = 0; i < s.Waypoints.Length; i++)
                    Find($"squad {s.Id} waypoint {i}", s.Waypoints[i], Snap);
            }
            foreach (MineLayout.ContainerSpot c in MineLayout.Containers)
                Find($"container {c.Model} at {c.X},{c.Z}", c.Position, 2f);
            foreach (Vector3 s in MinePlan.EternalStones)
                Find($"eternal stone at {s.x},{s.z}", s, 0.5f);
            foreach (Vector2 rail in MinePlan.Rails)
                Find($"rails at {rail.x},{rail.y}", MineLayout.On(rail), 2f);

            if (NavMesh.SamplePosition(MineLayout.On(MinePlan.LakeCenter), out _, 4f, NavMesh.AllAreas))
                report.AppendLine("the lake can be walked on");
            for (float x = -MinePlan.Half; x <= MinePlan.Half; x += 3f)
                for (float z = -MinePlan.Half; z <= MinePlan.Half; z += 3f)
                    if (MinePlan.Depth(x, z) < -2f && NavMesh.SamplePosition(new Vector3(x, 0f, z), out _, 0.8f, NavMesh.AllAreas))
                        report.AppendLine($"NavMesh inside of the rock at {x},{z}");

            var reached = new List<Vector3> { start.position };
            var walk = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
                for (int k = open.Count - 1; k >= 0; k--)
                    if (NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, walk) && walk.status == NavMeshPathStatus.PathComplete)
                    {
                        reached.Add(open[k].at);
                        open.RemoveAt(k);
                    }
            foreach (var (label, _) in open)
                report.AppendLine(label + ": no complete path from the start");
            return report.ToString();
        }
    }
}
