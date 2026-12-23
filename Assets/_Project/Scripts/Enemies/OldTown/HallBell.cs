using Dustline.Audio;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The great bell that fell through the roof of the hall (Town_FallenBell). The Bullnuss strikes it: it shakes on its
    // stones and rings. "Anim_Bell" is the part that moves; without it the whole model does.
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HallBell : MonoBehaviour
    {
        // more and it cuts into the floor
        const float Swing = 4f, Shakes = 2.6f, Fades = 1.6f;

        Transform bell;
        Quaternion rest;
        Vector3 axis;
        float struck = float.NegativeInfinity;

        public static HallBell Current { get; private set; }

        // on the floor, in the middle of it
        public Vector3 Ground => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (bell == null && t.name.StartsWith("Anim_Bell"))
                    bell = t;
            if (bell == null)
                bell = transform;
            rest = bell.localRotation;
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this)
                Current = null;
            bell.localRotation = rest;
        }

        // way: where the blow comes from and goes to.
        public void Ring(Vector3 way)
        {
            struck = Time.time;
            Vector3 across = Vector3.Cross(Vector3.up, way);
            axis = bell.parent != null ? bell.parent.InverseTransformDirection(across) : across;
            Sfx.Play("furnace_bell", transform.position, 1f, 0.55f);
            CombatFx.Shake(0.35f, 0.12f);
        }

        void Update()
        {
            float age = Time.time - struck;
            if (age > Fades * 3f)
                return;
            float fade = Mathf.Exp(-age / Fades * 2f);
            bell.localRotation = Quaternion.AngleAxis(Swing * fade * Mathf.Sin(age * Shakes * 2f * Mathf.PI), axis) * rest;
        }
    }
}
