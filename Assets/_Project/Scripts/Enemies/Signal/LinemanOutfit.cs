using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Lineman (tools/blender/signalboss/lineman.py): climbing harness, cable drum, welding mask with a glowing slit.
    public sealed class LinemanOutfit : SignalOutfit
    {
        // SLIT in lineman.py
        static readonly Vector3 SlitAt = new Vector3(0f, 0.128f, 0.196f);

        protected override void Dress(Dictionary<string, Transform> bones) => Glow(bones, PrimitiveType.Cube, SlitAt, new Vector3(0.15f, 0.034f, 0.016f), AbilityFx.Current);
    }
}
