using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // The insulator of one mast. Under current a band around the foot of the mast glows at the height of a shot; when it is
    // shot through, the insulator above bursts and he falls off his rope.
    public sealed class LinemanFuse : SignalTarget
    {
        Transform insulator;
        Renderer[] lamp = new Renderer[0];

        // mast: the placed pylon, or null where there is none (the test arena): then a plain pole is put up.
        public static LinemanFuse Create(Transform mast, Vector3 ground, Transform parent)
        {
            // a little wider than the mast, so the bullet meets it first
            LinemanFuse fuse = Create<LinemanFuse>("Mast Fuse", parent, ground, mast != null ? mast.rotation : Quaternion.identity, mast != null ? 2.7f : 0.9f, LinemanMath.FuseHealth, AbilityFx.Current);
            if (mast == null)
            {
                Transform pole = EnemyAccents.Part(parent, "Mast", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.35f, 3.6f, 0.35f), new Color(0.4f, 0.43f, 0.46f));
                pole.position = ground + Vector3.up * 3.6f;
                return fuse;
            }
            fuse.insulator = HazardParts.Find(mast, "Insulator");
            Transform light = HazardParts.Find(mast, "Light_Hit");
            if (light != null)
                fuse.lamp = light.GetComponentsInChildren<Renderer>(true);
            QuarryModels.Switch(fuse.lamp, false);
            return fuse;
        }

        // Under current again, with a new insulator.
        protected override void Switched(bool on)
        {
            QuarryModels.Switch(lamp, on);
            if (on && insulator != null)
                insulator.gameObject.SetActive(true);
        }

        protected override void Burst()
        {
            Vector3 top = insulator != null ? insulator.position : Ground + Vector3.up * 6.8f;
            if (insulator != null)
                insulator.gameObject.SetActive(false);
            CombatFx.Shatter(top, DestructibleKind.Wood, new Color(0.85f, 0.88f, 0.84f), 0.9f);
            CombatFx.Arc(top, Ground + Vector3.up, AbilityFx.Current);
            BorderSounds.Play(BorderSounds.LampBreak, Ground + Vector3.up * 2f);
            CombatFx.Shake(0.3f, 0.1f);
        }
    }
}
