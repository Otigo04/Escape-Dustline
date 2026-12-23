using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Kind = Dustline.Raid.CheckpointPlan.SectionKind;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of Checkpoint Zero: from the first start to every other one, every storey of every section of
    // the wall, both floors of The Eye, exits, squads, waypoints, containers, quest places, marksmen, the vault, lockers and
    // guns, each on its own storey. Then the five passages one by one, so that no way round hides a shut one, and the wall
    // walk from section to section. Unity's path search gives up after a number of steps, so a place also counts as reached
    // from any place that was reached. Empty = all right, otherwise one line per problem.
    public static class CheckpointNavCheck
    {
        const float Snap = 2f, SameFloor = 0.6f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            void Find(string label, Vector3 point, float snap = Snap)
            {
                if (OnFloor(point, snap, out Vector3 found))
                    open.Add(($"{label} at {point.x:0.#},{point.z:0.#} level {Layout.LevelOf(point)}", found));
                else
                    report.AppendLine($"{label} at {point.x:0.#},{point.z:0.#} level {Layout.LevelOf(point)}: not on the NavMesh of its level");
            }

            if (!OnFloor(Layout.PlayerStart, Snap, out Vector3 first))
                return "the start is not on the NavMesh (not baked?)\n";
            foreach (Vector2 start in Layout.PlayerStarts)
                Find("player start", Layout.At(start.x, start.y), 0.6f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Find("exit " + e.Id, e.Position, 1f);
            foreach (CheckpointPlan.Section s in CheckpointPlan.Sections)
            {
                for (int level = 0; level < 3; level++)
                    // the breach is torn open from the ground to the walk
                    if (level != 1 || s.Kind != Kind.Breach)
                        Find("the wall, " + s.Id, Layout.At(s.Area.center.x, s.Area.center.y, level), 3.5f);
            }
            for (int level = 0; level < 2; level++)
                Find("The Eye", Layout.At(CheckpointPlan.Eye.x, CheckpointPlan.Eye.z, level), 3.5f);
            foreach (Layout.QuestSpot q in Layout.QuestPlaces)
                Find("quest place " + q.Id, q.Position, Mathf.Max(Snap, q.Radius));
            foreach (Layout.Squad s in Layout.Squads)
            {
                Find("squad " + s.Id, s.Position);
                foreach (Vector3 w in s.Waypoints)
                    Find("waypoint of squad " + s.Id, w);
            }
            foreach (Layout.ContainerSpot c in Layout.Containers)
                Find("container " + c.Model, c.Position);
            foreach (Layout.Sniper s in Layout.Snipers)
                Find("marksman on " + s.Section, s.Position, 1f);
            foreach (Layout.Locker l in Layout.Lockers)
                Find("locker " + l.Id, Front(l), 1f);
            foreach ((Vector3 at, float yaw) in CheckpointPlan.MannedGuns)
                Find("gun", at, 2f);
            foreach (Vector3 desk in CheckpointPlan.VisaDesks)
                Find("visa desk", desk, 2.5f);
            Find("the vault", Layout.VaultSpot.Inside(0f, 1f), 0.8f);
            Find("the start of the cable", CheckpointPlan.EscapeLineFrom, 1.5f);
            Find("the end of the cable", CheckpointPlan.EscapeLineTo, 1f);
            Find("the raft in the west", CheckpointPlan.RaftWest, 1.2f);
            Find("the raft in the east", CheckpointPlan.RaftEast, 1.2f);
            Find("the end of the belt", Layout.BeltCourse[Layout.BeltCourse.Length - 1], 2f);
            Find("where the tank stops", Layout.TankCourse[Layout.TankCourse.Length - 1], 1.5f);
            Find("where the balloon lands", Layout.BalloonCourse[Layout.BalloonCourse.Length - 1], 1.5f);
            Find("the plaza of the boss", CheckpointPlan.BossHome);
            foreach (Layout.SafePath path in Layout.SafePaths)
                foreach (Vector2 p in path.Points)
                    Find("safe path " + path.Id, Layout.At(p.x, p.y), 1.5f);
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (Layout.IsHouse(m))
                    Find("inside " + m.Id, m.Center, 4f);

            foreach ((string label, Vector3 _) in Walk(first, open))
                report.AppendLine(label + ": cannot be reached");

            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
                if (!Joined(Layout.At(CheckpointPlan.WallWest - 1.6f, p.Z), Layout.At(CheckpointPlan.ApronEast + 1.6f, p.Z), 1.35f))
                    report.AppendLine($"the passage {p.Id} at z {p.Z:0.#} does not lead through the wall");
            for (int i = 1; i < CheckpointPlan.Sections.Length; i++)
            {
                CheckpointPlan.Section a = CheckpointPlan.Sections[i - 1], b = CheckpointPlan.Sections[i];
                if (!Joined(WalkOf(a), WalkOf(b), 1.8f))
                    report.AppendLine($"the wall walk is broken between {a.Id} and {b.Id}");
            }
            foreach (Vector3 water in new[] { new Vector3(58f, 0f, -40f), new Vector3(58f, 0f, 40f) })
                if (NavMesh.SamplePosition(water, out _, 3f, NavMesh.AllAreas))
                    report.AppendLine($"one can walk on the river at {water.x:0.#},{water.z:0.#}");
            foreach (Rect wire in Layout.Aprons())
                if (NavMesh.SamplePosition(new Vector3(wire.center.x, 0f, wire.center.y), out NavMeshHit wet, 1f, NavMesh.AllAreas) && wet.position.y < 1f)
                    report.AppendLine($"one can walk in the wire below the wall at z {wire.center.y:0.#}");
            return report.ToString();
        }

        static Vector3 WalkOf(CheckpointPlan.Section s) => Layout.At(s.Area.center.x, s.Area.center.y, 2);

        // before its door
        static Vector3 Front(Layout.Locker l)
        {
            Vector2 way = Layout.Turn(new Vector2(0f, -1f), l.Yaw);
            return l.Position + new Vector3(way.x, 0f, way.y);
        }

        // straight on, not some way round
        static bool Joined(Vector3 from, Vector3 to, float detour)
        {
            var path = new NavMeshPath();
            if (!OnFloor(from, 3f, out Vector3 a) || !OnFloor(to, 3f, out Vector3 b) || !NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += (path.corners[i] - path.corners[i - 1]).magnitude;
            return length < (b - a).magnitude * detour + 4f;
        }

        // what is left without a path
        static List<(string label, Vector3 at)> Walk(Vector3 from, List<(string label, Vector3 at)> places)
        {
            var open = new List<(string label, Vector3 at)>(places);
            var reached = new List<Vector3> { from };
            var path = new NavMeshPath();
            for (int i = 0; i < reached.Count && open.Count > 0; i++)
                for (int k = open.Count - 1; k >= 0; k--)
                {
                    if (!NavMesh.CalculatePath(reached[i], open[k].at, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        continue;
                    reached.Add(open[k].at);
                    open.RemoveAt(k);
                }
            return open;
        }

        static bool OnFloor(Vector3 point, float snap, out Vector3 found)
        {
            bool hit = NavMesh.SamplePosition(point, out NavMeshHit at, snap, NavMesh.AllAreas);
            found = at.position;
            return hit && Mathf.Abs(at.position.y - point.y) < SameFloor;
        }
    }
}
