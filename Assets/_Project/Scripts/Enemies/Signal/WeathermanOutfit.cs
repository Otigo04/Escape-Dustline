using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Weatherman (tools/blender/signalboss/weatherman.py): raincoat, sou'wester, the great umbrella in his left hand, whole
    // or only its ribs, and the balloon that is folded on his back until it carries him.
    public sealed class WeathermanOutfit : SignalOutfit
    {
        [SerializeField] GameObject umbrella;
        [SerializeField] GameObject ribs;
        [SerializeField] GameObject balloon;

        // EYE in weatherman.py; the balloon from the middle of the figure
        static readonly Vector3 EyeAt = new Vector3(0.05f, 0.118f, 0.158f), BalloonAt = new Vector3(0f, 1.25f, -0.2f);
        static readonly Color Lamp = new Color(1f, 0.86f, 0.42f);

        Transform whole, torn, blown;

        protected override void Dress(Dictionary<string, Transform> bones)
        {
            for (int side = -1; side <= 1; side += 2)
                Glow(bones, PrimitiveType.Sphere, new Vector3(EyeAt.x * side, EyeAt.y, EyeAt.z), new Vector3(0.052f, 0.052f, 0.02f), Lamp);
            whole = InLeft(umbrella, "Umbrella");
            torn = InLeft(ribs, "Umbrella Ribs");
            if (balloon != null)
            {
                blown = Copy(balloon, "Balloon", Visual.transform);
                blown.localPosition = BalloonAt;
            }
            Umbrella(true);
            Balloon(false);
        }

        public void Umbrella(bool good)
        {
            if (whole != null)
                whole.gameObject.SetActive(good);
            if (torn != null)
                torn.gameObject.SetActive(!good);
        }

        public void Balloon(bool up)
        {
            if (blown != null)
                blown.gameObject.SetActive(up);
        }
    }
}
