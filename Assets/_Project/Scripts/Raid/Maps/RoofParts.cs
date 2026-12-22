using UnityEngine;

namespace Dustline.Raid
{
    // Goes and comes with the roof of a building: the hands of its clocks, the glow of its windows. BuildingCutaway only
    // knows the one roof it takes away while the player is inside.
    public sealed class RoofParts : MonoBehaviour
    {
        [SerializeField] Renderer roof;
        [SerializeField] Renderer[] parts = new Renderer[0];
        bool shown = true;

        public Renderer Roof => roof;
        public Renderer[] Parts => parts;

        public void Setup(Renderer roofRenderer, Renderer[] others)
        {
            roof = roofRenderer;
            parts = others;
        }

        // after the OcclusionFader
        void LateUpdate()
        {
            if (roof == null || roof.enabled == shown)
                return;
            shown = roof.enabled;
            foreach (Renderer part in parts)
                if (part != null)
                    part.enabled = shown;
        }
    }
}
