using Dustline.Hub;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.BaseBuilding.View
{
    // Marks the modelled scenery around the base plot (Art/Models/Environment/Hub_Environment.fbx, tools/blender/make_hub_env.py).
    // While one exists in the scene, BaseWorld skips its flat dark ground and HubController skips its placeholder trees.
    // The scenery is purely visual and never changes, so at start it is merged into a few chunk meshes (draw calls).
    public class BaseEnvironment : MonoBehaviour
    {
        const float Chunk = 12f;

        public static bool Exists() => Object.FindObjectsByType<BaseEnvironment>().Length > 0;

        void Start()
        {
            // the huge ground meshes cannot be split into chunks: they stay, but they need no shadow of their own
            foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>(false))
            {
                Vector3 size = renderer.bounds.size;
                if ((size.x > Chunk * 1.5f || size.z > Chunk * 1.5f) && size.y < 2f)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            CampMerge.Merge(transform, transform, CampMerge.Options.Scenery(Chunk));
        }
    }
}
