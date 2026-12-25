using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using Dustline.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Layout = Dustline.Raid.SignalLayout;

namespace Dustline.EditorTools
{
    // The big houses of Signal Mountain: a model with the groups L0, L1, L2 and Roof (tools/blender/signalkit/storeys.py) becomes
    // one StoreyBuilding, and the squads of the layout are put on their floors.
    public static partial class SignalBuilder
    {
        // boxes one walks on
        static readonly string[] Walked = { "COL_Ramp", "COL_Deck" };
        const string EnemyFolder = "Assets/_Project/Prefabs/Enemies";

        static string Plain(string name) => name.Split('.')[0].Replace("GRP_", "");

        // Per storey one mesh for each outer wall, each partition, each flight and for everything else. The storeys are counted on
        // the whole map: a house on the second level of the ground has L1 to L3.
        static void MakeStoreys(GameObject model, Layout.Building b, Transform root)
        {
            int ground = Storeys.FloorOf(b.Position.y);
            Transform house = Group(root, b.Id);
            house.position = b.Position;
            var levels = new Transform[b.Storeys + 1];
            var parts = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>[b.Storeys + 1];
            for (int i = 0; i <= b.Storeys; i++)
            {
                levels[i] = Group(house, i == b.Storeys ? "Roof" : "L" + (ground + i));
                parts[i] = new SortedDictionary<string, Dictionary<Material, List<CombineInstance>>>(System.StringComparer.Ordinal);
            }

            // the storey and the part a piece of the model belongs to
            (int level, string part) Of(Transform t, float height)
            {
                string part = null;
                for (; t != null && t != model.transform; t = t.parent)
                {
                    string name = Plain(t.name);
                    int floor = name == "Roof" ? b.Storeys : StoreyBuilding.FloorNumber(name);
                    if (floor >= 0)
                        return (Mathf.Min(floor, b.Storeys), part ?? (name == "Roof" ? "Roof" : "Rooms"));
                    if (StoreyBuilding.WallNumber(name) >= 0 || name.StartsWith("Inner") || name.StartsWith("Stair"))
                        part = name;
                }
                // lamps leave their group when they are exported, their height tells
                return (Mathf.Clamp(Mathf.FloorToInt((height - b.Position.y) / Storeys.Height), 0, b.Storeys), "Rooms");
            }

            var rooms = new List<Renderer>();
            foreach (MeshRenderer r in model.GetComponentsInChildren<MeshRenderer>(true).ToArray())
            {
                if (r.name.StartsWith("COL_") || !r.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null)
                    continue;
                var (level, part) = Of(r.transform, r.bounds.center.y);
                if (DepotFold.Glows(r.transform, model.transform))
                {
                    r.transform.SetParent(levels[level], true);
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    if (part == "Rooms" || part.StartsWith("Inner"))
                        rooms.Add(r);
                    continue;
                }
                if (!parts[level].TryGetValue(part, out var byMaterial))
                    parts[level][part] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                DepotFold.Collect(byMaterial, r, filter.sharedMesh, house.worldToLocalMatrix * r.localToWorldMatrix);
            }
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true).ToArray())
            {
                c.transform.SetParent(levels[Of(c.transform, c.bounds.center.y).level], true);
                // nothing to draw is left on them: a storey that comes back switches on every renderer it has
                if (c.TryGetComponent(out MeshRenderer drawn))
                    DepotFold.Drop(drawn);
                if (Walked.Any(c.name.StartsWith) && c.TryGetComponent(out NavMeshModifier shut))
                    Object.DestroyImmediate(shut);
            }
            Object.DestroyImmediate(model);

            for (int i = 0; i <= b.Storeys; i++)
                foreach (var part in parts[i])
                {
                    GameObject go = DepotFold.Add(levels[i], $"{b.Id} {levels[i].name} {part.Key}", part.Key, part.Value, StorePiece, true);
                    if (i == b.Storeys || part.Key.StartsWith("Wall_"))
                        continue;
                    // seen from inside only
                    var r = go.GetComponent<MeshRenderer>();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    rooms.Add(r);
                }
            // the roof counts as the storey above the last one
            house.gameObject.AddComponent<StoreyBuilding>().Setup(b.Walls, ground + b.Storeys, false);
            house.gameObject.AddComponent<OldTownInteriors>().Setup(b.Walls, rooms.ToArray(), new Renderer[0], new Renderer[0]);
        }

        // ----- guards -----

        static void PlaceSquads(Scene scene)
        {
            var group = new GameObject("Enemies");
            SceneManager.MoveGameObjectToScene(group, scene);
            foreach (Layout.Squad squad in Layout.Squads)
            {
                var taken = new List<Vector3>();
                var members = new List<Enemies.RangedEnemy>();
                foreach (SuburbsLayout.Member member in squad.Members)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{member.Prefab}.prefab");
                    if (prefab == null)
                    {
                        notes.Add($"no enemy {member.Prefab} for {squad.Id}");
                        continue;
                    }
                    for (int i = 0; i < member.Count; i++)
                    {
                        var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                        enemy.transform.SetParent(group.transform, false);
                        enemy.name = $"{squad.Id}_{member.Prefab}_{taken.Count}";
                        // the root of an enemy is the middle of its body
                        enemy.transform.SetPositionAndRotation(FreeSpot(squad, taken) + Vector3.up * (Storeys.CentreHeight * prefab.transform.localScale.y), Quaternion.Euler(0f, 210f, 0f));
                        members.Add(enemy.GetComponent<Enemies.RangedEnemy>());
                    }
                }
                var brain = new GameObject("Squad " + squad.Id);
                brain.transform.SetParent(group.transform, false);
                brain.transform.position = squad.Position;
                brain.AddComponent<Enemies.SquadBrain>().Setup(squad.Routine, squad.Waypoints, members.ToArray());
            }
        }

        // The nearest place around the post on the NavMesh of its floor, in sight of it and away from the others.
        static Vector3 FreeSpot(Layout.Squad squad, List<Vector3> taken)
        {
            bool OnFloor(Vector3 at, float within, out Vector3 found)
            {
                bool hit = NavMesh.SamplePosition(at, out NavMeshHit near, within, NavMesh.AllAreas) && Mathf.Abs(near.position.y - at.y) < 0.6f;
                found = near.position;
                return hit;
            }

            Vector3 home = OnFloor(squad.Position, 2.5f, out Vector3 post) ? post : squad.Position;
            for (int ring = 0; ring < 4; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 8); i++)
                {
                    Vector3 at = home + Quaternion.Euler(0f, i * 45f + ring * 20f, 0f) * Vector3.right * (ring * 1.6f);
                    if (!OnFloor(at, 0.5f, out Vector3 found) || taken.Any(t => (t - found).sqrMagnitude < 2.2f) || NavMesh.Raycast(home, found, out _, NavMesh.AllAreas))
                        continue;
                    found.y = squad.Position.y;
                    taken.Add(found);
                    return found;
                }
            notes.Add($"no room for an enemy of {squad.Id}");
            taken.Add(squad.Position);
            return squad.Position;
        }
    }
}
