using UnityEngine;

namespace Dustline.Fx
{
    // The materials of the combat effects (Resources/Fx/FxAssets.asset). Built by Dustline > Build Combat FX Assets, which also
    // paints the textures. Without the asset the effects are simply skipped.
    public class FxAssets : ScriptableObject
    {
        public Material glow;     // additive soft dot: flashes, telegraph, light halos
        public Material star;     // additive four-point star: muzzle flash
        public Material spark;    // additive small streak: sparks
        public Material smoke;    // alpha-blended puff: smoke and dust
        public Material ring;     // additive thin ring: shock waves
        public Material beam;     // additive line: tracers
        public Material solid;    // opaque, tinted by the particle color: shell casings and debris

        public static FxAssets Load() => Resources.Load<FxAssets>("Fx/FxAssets");
    }
}
