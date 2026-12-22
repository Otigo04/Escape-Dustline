using UnityEngine;

namespace Dustline.Raid
{
    // What Harvest Fields shows that is not in its scene: the crop, the dust and the machines of the events
    // (Resources/HarvestContent.asset, built by Dustline > Build Harvest Content). What is missing is replaced by plain
    // shapes made in code.
    public sealed class HarvestContent : ScriptableObject
    {
        public const string ResourcePath = "HarvestContent";

        public Mesh wheat;
        public Mesh corn;
        public Mesh sunflower;
        public Mesh stubble;
        // with GPU instancing switched on, or the phone build leaves that variant out
        public Material crop;
        public Material dust;
        public GameObject combine;
        public GameObject cropDuster;

        public static HarvestContent Load() => Resources.Load<HarvestContent>(ResourcePath);

        // null without the asset
        public Mesh MeshOf(Crop kind) => kind == Crop.Corn ? corn : kind == Crop.Sunflower ? sunflower : wheat;
    }
}
