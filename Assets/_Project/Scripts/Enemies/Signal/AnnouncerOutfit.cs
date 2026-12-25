using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Announcer (tools/blender/signalboss/announcer.py): suit, headphones with two red lamps, his papers in the left hand.
    // The microphone stand is the weapon of the avatar.
    public sealed class AnnouncerOutfit : SignalOutfit
    {
        [SerializeField] GameObject papers;

        // LAMP in announcer.py
        static readonly Vector3 LampAt = new Vector3(0.196f, 0.115f, 0.004f);
        static readonly Color OnAir = new Color(1f, 0.25f, 0.2f);

        protected override void Dress(Dictionary<string, Transform> bones)
        {
            for (int side = -1; side <= 1; side += 2)
                Glow(bones, PrimitiveType.Sphere, new Vector3(LampAt.x * side, LampAt.y, LampAt.z), new Vector3(0.02f, 0.05f, 0.05f), OnAir);
            InLeft(papers, "Papers");
        }
    }
}
