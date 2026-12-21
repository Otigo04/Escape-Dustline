using UnityEngine;

namespace Dustline.Raid
{
    // Everything under this object belongs to one variant of the map (RaidVariety): RaidVariants removes it at raid
    // start when the variant is not rolled.
    public class RaidVariantMark : MonoBehaviour
    {
        [SerializeField] string variant;

        public string Variant
        {
            get => variant;
            set => variant = value;
        }
    }
}
