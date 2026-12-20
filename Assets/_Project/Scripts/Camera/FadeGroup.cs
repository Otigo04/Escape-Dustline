using UnityEngine;

namespace Dustline.CameraRig
{
    // Marks the root of one set piece for the OcclusionFader: everything below it fades together, nothing above it.
    // Without a mark the fader takes the child of the scene root, which is right for hand-built scenes but far too big
    // for generated ones that keep hundreds of pieces under one parent.
    [DisallowMultipleComponent]
    public class FadeGroup : MonoBehaviour
    {
    }
}
