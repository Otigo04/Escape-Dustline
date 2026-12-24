using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dustline.Loot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.EditorTools
{
    // Dustline > Audit Container Reach: which containers have no place next to them from which nothing stands in between
    // (ReachLine). The game keeps those within reach as before, also through a wall, so each of them is worth a look.
    // Writes Logs/map-audit/reach.txt, changes nothing.
    public static class ReachAudit
    {
        const string Folder = "Logs/map-audit";

        [MenuItem("Dustline/Audit Container Reach")]
        static void All()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var text = new StringBuilder();
            foreach (string path in Directory.GetFiles("Assets/_Project/Scenes", "Raid*.unity").OrderBy(p => p))
                Run(path.Replace('\\', '/'), text);
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/reach.txt", text.ToString());
            Debug.Log(text.ToString());
        }

        static void Run(string path, StringBuilder text)
        {
            EditorSceneManager.OpenScene(path);
            Physics.SyncTransforms();
            LootContainer[] all = Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude);
            // without a NavMesh there is no place to stand, every container would be listed
            if (NavMesh.CalculateTriangulation().vertices.Length == 0)
            {
                text.AppendLine($"{Path.GetFileNameWithoutExtension(path)}: {all.Length} containers, not checked: the NavMesh is only built when the raid starts");
                return;
            }

            var closed = new List<string>();
            foreach (LootContainer c in all)
            {
                Vector3 p = c.transform.position;
                float feet = NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas) ? hit.position.y : p.y;
                if (!ReachLine.HasOpenSide(c.transform, c.GetComponentInChildren<Collider>(), c.GroundHeight, feet))
                    closed.Add($"  NO OPEN SIDE  {c.name}  ({p.x:0.0}, {p.y:0.0}, {p.z:0.0})");
            }
            text.AppendLine($"{Path.GetFileNameWithoutExtension(path)}: {all.Length} containers, {closed.Count} without an open side");
            foreach (string line in closed)
                text.AppendLine(line);
        }
    }
}
