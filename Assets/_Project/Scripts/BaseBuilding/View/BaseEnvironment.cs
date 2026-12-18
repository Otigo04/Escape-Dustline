using UnityEngine;

namespace Dustline.BaseBuilding.View
{
    // Marks the modelled scenery around the base plot (Art/Models/Environment/Hub_Environment.fbx, tools/blender/make_hub_env.py).
    // While one exists in the scene, BaseWorld skips its flat dark ground and HubController skips its placeholder trees.
    public class BaseEnvironment : MonoBehaviour
    {
        public static bool Exists() => Object.FindObjectsByType<BaseEnvironment>().Length > 0;
    }
}
