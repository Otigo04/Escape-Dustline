using UnityEngine;

namespace Dustline.BaseBuilding
{
    // One of the four GDD buildings. Exists once, starts at its default cell, can be moved but not removed.
    [CreateAssetMenu(menuName = "Dustline/Base/Building", fileName = "Building")]
    public class BuildingDefinition : PlaceableDefinition
    {
        [SerializeField] int defaultX;
        [SerializeField] int defaultZ;
        [SerializeField, Range(0, 3)] int defaultRotation;

        // What it costs to build it.
        [SerializeField, Min(0)] int coinCost;
        [SerializeField, TextArea] string purpose = "";

        public override int CoinCost => Mathf.Max(0, coinCost);
        public string Purpose => purpose;

        public int DefaultX => defaultX;
        public int DefaultZ => defaultZ;
        public int DefaultRotation => defaultRotation;

        public override PlaceableKind Kind => PlaceableKind.Building;

        public static BuildingDefinition CreateRuntime(string id, string displayName, int width, int depth, int defaultX, int defaultZ)
        {
            var definition = CreateInstance<BuildingDefinition>();
            definition.Setup(id, displayName, width, depth, Color.gray, 1f);
            definition.defaultX = defaultX;
            definition.defaultZ = defaultZ;
            return definition;
        }
    }
}
