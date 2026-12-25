using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // The collision of the wood and iron that lies about in the tutorial. Its set pieces are one mesh each and only stop the
    // player where tools/blender/make_raid_props.py gives them a COL_ box: the seat at the campfire, the fallen logs and some
    // smaller things never got one, so he walked right through. Put in when the scene loads, the scene needs no new build.
    // The places are measured in Raid_Props.fbx.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TutorialSolids
    {
        public readonly struct Solid
        {
            public readonly string Name;
            public readonly Vector2 At;
            // its long side runs along +x of the yaw
            public readonly float Yaw, Length, Width, Height;

            public Solid(string name, float x, float z, float yaw, float length, float width, float height)
            {
                Name = name;
                At = new Vector2(x, z);
                Yaw = yaw;
                Length = length;
                Width = width;
                Height = height;
            }
        }

        // The logs are knee high. The boxes stand higher, so that the round foot of the player never climbs one (his step is
        // 0.3 m), and stay below the line of the shots (1.1 m).
        const float Low = 0.8f;

        public static readonly Solid[] All =
        {
            // the camp
            new Solid("Seat", -17.17f, 6.07f, 34f, 1.6f, 0.48f, Low),
            new Solid("Fire", -16.27f, 7.14f, 0f, 0.9f, 0.9f, Low),
            new Solid("Fire", -16.27f, 7.14f, 45f, 0.9f, 0.9f, Low),
            // logs in the grass
            new Solid("Log", 1.58f, -2.74f, -45f, 1.92f, 0.4f, Low),
            new Solid("Log", 1.22f, -16.93f, -11.9f, 2.27f, 0.4f, Low),
            new Solid("Log", 7f, -4.43f, 14.6f, 2.42f, 0.4f, Low),
            new Solid("Log", -0.24f, -1.99f, 3.7f, 2.16f, 0.4f, Low),
            new Solid("Log", -10.84f, -16.51f, -28.7f, 1.95f, 0.4f, Low),
            new Solid("Log", -7.33f, -16.02f, 80.4f, 2.25f, 0.4f, Low),
            new Solid("Log", -10.2f, -16.88f, -87.7f, 1.63f, 0.4f, Low),
            // the ruin: the shelf, and the beam that leans in the corner (its low half and its high half)
            new Solid("Shelf", 8.15f, -13.54f, -8f, 0.4f, 1.2f, 1.2f),
            new Solid("Beam", 6.17f, -12.31f, -34f, 1.4f, 0.22f, 1.2f),
            new Solid("Beam", 7.34f, -11.52f, -34f, 1.4f, 0.22f, 2.1f),
            // the lost wheels of the wrecks
            new Solid("Wheel", -4.19f, -14.21f, 0f, 0.62f, 0.62f, Low),
            new Solid("Wheel", 14.81f, 8.42f, 0f, 0.62f, 0.62f, Low),
            // the signs
            new Solid("Sign", -13f, -17.5f, 0f, 0.16f, 0.16f, 1.9f),
            new Solid("Sign", -6f, -4.5f, 0f, 0.16f, 0.16f, 1.9f),
            new Solid("Sign", 12.5f, 15.5f, 0f, 0.16f, 0.16f, 1.9f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Core.SceneNames.RaidTutorial)
                Build(scene);
        }

        const string RootName = "Tutorial Solids";

        public static GameObject Build(Scene scene)
        {
            foreach (GameObject there in scene.GetRootGameObjects())
                if (there.name == RootName)
                    return there;
            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            foreach (Solid solid in All)
            {
                var box = new GameObject("COL_" + solid.Name);
                box.transform.SetParent(root.transform, false);
                box.transform.SetPositionAndRotation(new Vector3(solid.At.x, solid.Height * 0.5f, solid.At.y), Quaternion.Euler(0f, solid.Yaw, 0f));
                box.AddComponent<BoxCollider>().size = new Vector3(solid.Length, solid.Height, solid.Width);
            }
            Physics.SyncTransforms();
            return root;
        }
    }
}
