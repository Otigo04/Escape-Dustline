using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.Raid
{
    // Walks the baked NavMesh of Rust Harbor: from the first start to every other one, every storey of the freighter, the
    // lighthouse and Boxtown, exits, squads, waypoints, containers, quest places, marksmen, guns, nets and landings, each on its
    // own storey. The casino is an island: everything there is reached from its landing, and from nowhere else. Nobody walks on
    // water. Unity's path search gives up after a number of steps, so a place also counts as reached from any place that was
    // reached. Empty = all right, otherwise one line per problem.
    public static class HarborNavCheck
    {
        const float Snap = 2f, SameFloor = 0.6f;

        public static string Run()
        {
            var report = new StringBuilder();
            var open = new List<(string label, Vector3 at)>();
            var island = new List<(string label, Vector3 at)>();
            void Find(string label, Vector3 point, float snap = Snap)
            {
                string where = $"{label} at {point.x:0.#},{point.z:0.#} level {Layout.LevelOf(point)}";
                if (OnFloor(point, snap, out Vector3 found))
                    (HarborPlan.Barge.Contains(Layout.Flat(point)) ? island : open).Add((where, found));
                else
                    report.AppendLine(where + ": not on the NavMesh of its level");
            }

            if (!OnFloor(Layout.PlayerStart, Snap, out Vector3 first))
                return "the start is not on the NavMesh (not baked?)\n";
            foreach (Vector2 start in Layout.PlayerStarts)
                Find("player start", Layout.At(start.x, start.y), 0.6f);
            foreach (ValeriaLayout.Exit e in Layout.Exits)
                Find("exit " + e.Id, e.Position, 1f);
            foreach (string id in Layout.Storeyed)
            {
                Layout.Landmark m = Layout.FindLandmark(id);
                int storeys = System.Array.Find(Layout.Buildings, b => System.Array.IndexOf(b.Marks, id) >= 0).Storeys;
                for (int level = 0; level < storeys; level++)
                    Find("inside " + id, m.Center + Vector3.up * (level * World.Storeys.Height), 3.5f);
            }
            foreach (Rect deck in Layout.BoxDecks)
                Find("a walk of Boxtown", Layout.At(deck.center.x, deck.center.y, Layout.DeckLevel), 1.5f);
            foreach (Layout.Prop bridge in Layout.BoxBridges)
                Find("a bridge of Boxtown", bridge.Position, 1.2f);
            foreach (Layout.Boardwalk walk in Layout.Boardwalks)
                Find("the boardwalk " + walk.Id, Layout.At(walk.Area.center.x, walk.Area.center.y), 1.5f);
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
                Find("marksman " + s.Id, s.Position, 1f);
            foreach (HarborPlan.Landing l in HarborPlan.Landings)
                Find("landing " + l.Id, l.Land, 1f);
            foreach (var (at, _) in HarborPlan.Harpoons)
                Find("harpoon", at);
            foreach (var (at, _) in HarborPlan.WaterCannons)
                Find("water cannon", at);
            foreach (Vector3 at in HarborPlan.FishNets)
                Find("fish net", at, 1.5f);
            foreach (Vector3 at in Layout.BloomSpots)
                Find("blossom", at, 1.5f);
            Find("the lamp switch", HarborPlan.LampSwitch, 1.5f);
            Find("the safe", Layout.SafeSpot.at);
            Find("the strong room", Layout.VaultSpot.Inside(0f, 1.5f), 1.2f);
            Find("the gangway of the liner", Layout.LinerGangway, 1f);
            Find("the grove of the boss", HarborPlan.BossHome);
            foreach (Vector2 p in Layout.QuayRing)
                Find("the ring around the basin", Layout.At(p.x, p.y), 0.8f);
            foreach (Layout.Landmark m in Layout.Landmarks)
                if (Layout.IsHouse(m))
                    Find("inside " + m.Id, new Vector3(m.Center.x, 0f, m.Center.z), 4f);

            foreach ((string label, Vector3 _) in Walk(first, open))
                report.AppendLine(label + ": cannot be reached");
            Vector3 landing = System.Array.Find(HarborPlan.Landings, l => l.Id == "barge").Land;
            if (OnFloor(landing, 1f, out Vector3 aboard))
            {
                foreach ((string label, Vector3 _) in Walk(aboard, island))
                    report.AppendLine(label + ": cannot be reached from the landing of the casino");
                if (Joined(first, aboard, float.MaxValue))
                    report.AppendLine("one can walk to the casino");
            }

            // stretch by stretch: no way round hides a shut one
            for (int i = 1; i < Layout.QuayRing.Length; i++)
            {
                Vector2 a = Layout.QuayRing[i - 1], b = Layout.QuayRing[i];
                if (!Joined(Layout.At(a.x, a.y), Layout.At(b.x, b.y), 1.3f))
                    report.AppendLine($"the ring around the basin is shut between {a} and {b}");
            }
            foreach (Vector3 water in new[] { new Vector3(4f, 0f, -4f), new Vector3(-54f, 0f, -8f), new Vector3(-90f, 0f, -14f), new Vector3(-72f, 0f, 28f), new Vector3(-86f, 0f, 53f) })
                if (NavMesh.SamplePosition(water, out _, 2f, NavMesh.AllAreas))
                    report.AppendLine($"one can walk on the water at {water.x:0.#},{water.z:0.#}");
            return report.ToString();
        }

        // straight on, not some way round
        static bool Joined(Vector3 from, Vector3 to, float detour)
        {
            var path = new NavMeshPath();
            if (!OnFloor(from, 2f, out Vector3 a) || !OnFloor(to, 2f, out Vector3 b) || !NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                return false;
            float length = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                length += (path.corners[i] - path.corners[i - 1]).magnitude;
            return detour == float.MaxValue || length < (b - a).magnitude * detour + 4f;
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
            if (hit && Mathf.Abs(at.position.y - point.y) < SameFloor)
                return true;
            // the top of a thing that stands there may be nearer than the floor around it (the lamp of the lighthouse)
            for (int i = 0; i < 8 && snap > 1f; i++)
            {
                Vector3 beside = point + Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * Mathf.Min(snap, 3f);
                if (!NavMesh.SamplePosition(beside, out at, 0.5f, NavMesh.AllAreas) || Mathf.Abs(at.position.y - point.y) >= SameFloor)
                    continue;
                found = at.position;
                return true;
            }
            return false;
        }
    }
}
