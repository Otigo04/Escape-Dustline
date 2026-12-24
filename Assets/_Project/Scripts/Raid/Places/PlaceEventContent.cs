using UnityEngine;

namespace Dustline.Raid
{
    // The models the events of the first two maps put up (Resources/Life/PlaceEventContent.asset). What is missing is
    // replaced by plain shapes.
    public sealed class PlaceEventContent : ScriptableObject
    {
        public const string ResourcePath = "Life/PlaceEventContent";

        public GameObject hayCart, van, handCart;

        public static PlaceEventContent Load() => Resources.Load<PlaceEventContent>(ResourcePath);
    }
}
