using UnityEngine;

namespace Dustline.CameraRig
{
    // The OcclusionFader leaves everything below it alone: something the player rides in must not vanish around him.
    [DisallowMultipleComponent]
    public class StaysSolid : MonoBehaviour
    {
    }
}
