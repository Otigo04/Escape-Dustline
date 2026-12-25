using UnityEngine;

namespace Dustline.Enemies
{
    // The light out of his box: a thin line while he aims, a thick one with a white core and a glow at the end when it burns.
    public sealed class LampmanBeam
    {
        static readonly Color Red = new Color(1f, 0.231f, 0.141f), Core = new Color(1f, 0.9f, 0.76f);

        readonly LineRenderer thin, wide, core;
        readonly Light glow;

        public LampmanBeam(Transform owner)
        {
            thin = AbilityFx.Line("Lamp Aim", owner, Red, 0.05f, 2);
            wide = AbilityFx.Line("Lamp Beam", owner, Red, 1f, 2);
            core = AbilityFx.Line("Lamp Core", owner, Core, 0.4f, 2);
            var go = new GameObject("Lamp Glow");
            go.transform.SetParent(owner, false);
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Red;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
        }

        // share: how near the shot is, 0 to 1
        public void Aim(Vector3 from, Vector3 to, float share)
        {
            Off();
            // flickers faster the nearer it comes
            thin.widthMultiplier = Mathf.Lerp(0.05f, 0.2f, share) * (0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.Lerp(10f, 50f, share)));
            Put(thin, from, to);
            Shine(from, 5f, 1.5f + 3f * share);
        }

        public void Burn(Vector3 from, Vector3 to, float width)
        {
            Off();
            float beat = 0.9f + 0.1f * Mathf.Sin(Time.time * 70f);
            wide.widthMultiplier = width * beat;
            core.widthMultiplier = width * 0.4f * beat;
            Put(wide, from, to);
            Put(core, from, to);
            Shine(Vector3.Lerp(from, to, 0.9f), 9f, 7f);
        }

        public void Off()
        {
            if (thin == null)
                return;
            thin.enabled = wide.enabled = core.enabled = glow.enabled = false;
        }

        static void Put(LineRenderer line, Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
        }

        void Shine(Vector3 at, float range, float strength)
        {
            glow.transform.position = at;
            glow.range = range;
            glow.intensity = strength;
            glow.enabled = true;
        }
    }
}
