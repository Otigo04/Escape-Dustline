using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    // The scene after "Dustline/Build Tutorial": bushes along the walls, no rock to walk through.
    public class TutorialSurroundingsTests
    {
        [Test]
        public void Tutorial_HasAnEdgeToSeeAndSolidRocks()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Raid_Tutorial.unity");
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            GameObject around = roots.FirstOrDefault(g => g.name == "Tutorial Surroundings");
            Assert.IsNotNull(around, "run Dustline/Build Tutorial");
            Assert.Greater(around.GetComponentsInChildren<MeshRenderer>().Length, 3, "the bushes along the walls");
            Physics.SyncTransforms();
            foreach (MeshRenderer rock in roots.First(g => g.name == "Raid Environment").GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Raid_Rock")))
            {
                Bounds b = rock.bounds;
                if (b.max.y < 0.24f || Mathf.Max(Mathf.Abs(b.center.x), Mathf.Abs(b.center.z)) > MapBorders.TutorialHalf)
                    continue;
                Assert.IsTrue(Physics.CheckSphere(new Vector3(b.center.x, b.max.y * 0.5f, b.center.z), 0.1f), rock.name + " can be walked through");
            }
        }

        // the seat at the fire and the logs in the grass were air
        [Test]
        public void Tutorial_WoodIsSolid_AndEveryStepCanBeReached()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Raid_Tutorial.unity");
            TutorialSolids.Build(scene);
            foreach (TutorialSolids.Solid solid in TutorialSolids.All)
                foreach (float along in new[] { -0.4f, 0f, 0.4f })
                {
                    Vector3 at = new Vector3(solid.At.x, 0.5f, solid.At.y) + Quaternion.Euler(0f, solid.Yaw, 0f) * Vector3.right * (along * solid.Length);
                    Assert.IsTrue(Physics.CheckSphere(at, 0.05f), $"{solid.Name} at {solid.At} can be walked through");
                }

            // the whole way with the body of the player: from the start to the crates, the raider and the exit
            GameObject[] roots = scene.GetRootGameObjects();
            var body = roots.Select(g => g.GetComponentInChildren<CharacterController>()).First(c => c != null && c.GetComponent<Player.PlayerController>() != null);
            Vector3 start = body.transform.position;
            body.enabled = false;
            const float Step = 0.25f;
            var seen = new HashSet<Vector2Int>();
            var next = new Queue<Vector2Int>();
            Vector3 Place(Vector2Int c) => new Vector3(c.x * Step, 0f, c.y * Step);
            bool Free(Vector2Int c) => !Physics.CheckCapsule(Place(c) + Vector3.up * 0.48f, Place(c) + Vector3.up * 1.7f, 0.38f, ~0, QueryTriggerInteraction.Ignore);
            var first = new Vector2Int(Mathf.RoundToInt(start.x / Step), Mathf.RoundToInt(start.z / Step));
            Assert.IsTrue(Free(first), "the start is blocked");
            seen.Add(first);
            next.Enqueue(first);
            while (next.Count > 0)
            {
                Vector2Int c = next.Dequeue();
                foreach (Vector2Int way in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (Mathf.Abs(c.x + way.x) * Step < 20f && Mathf.Abs(c.y + way.y) * Step < 20f && !seen.Contains(c + way) && Free(c + way))
                    {
                        seen.Add(c + way);
                        next.Enqueue(c + way);
                    }
            }
            foreach (Transform goal in roots.SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith("Tutorial Ruin Crate") || t.name.StartsWith("Tutorial Post") || t.name == "Tutorial Raider" || t.name == "Extraction Zone"))
                Assert.IsTrue(seen.Any(c => Vector2.Distance(new Vector2(c.x, c.y) * Step, new Vector2(goal.position.x, goal.position.z)) < 1.4f), goal.name + " cannot be reached");
        }
    }
}
