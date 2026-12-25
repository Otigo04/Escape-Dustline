using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Lampman's huge body instead of the ordinary one, and the great lamp over his left fist
    // (tools/blender/lampman/make_lampman.py, one pivot per bone). Eyes and lamp say how he feels: warm while he looks for
    // his people, red before he burns somebody, dark and steaming while it cools.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class LampmanOutfit : MonoBehaviour
    {
        public enum Lamp { Lit, Red, Dark }

        [SerializeField] GameObject body;
        [SerializeField] GameObject lamp;

        // grip of the left hand from the wrist, as in BossAnimator
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);
        // the glass from the grip, in metres of the model (LENS in make_lampman.py)
        static readonly Vector3 LensAt = new Vector3(0f, 0f, 0.215f);
        static readonly Color Warm = new Color(1f, 0.706f, 0.353f), Hot = new Color(1f, 0.231f, 0.141f);

        CharacterVisual visual;
        Transform lens;
        Light shine;
        ParticleSystem steam;
        Lamp state;

        // where the beam comes out
        public Vector3 Lens => lens != null ? lens.position : transform.position + transform.forward * (0.45f * transform.lossyScale.z);

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            if (body != null)
            {
                Dictionary<string, Transform> bones = PaulingoDress.Undress(visual);
                PaulingoDress.Wear(visual, bones, body);
                visual.SetExtras();
            }
            if (lamp != null)
                Carry();
            GetComponent<HitFlash>()?.Refresh();
            Show(state);
        }

        void Carry()
        {
            Transform holder = new GameObject("Great Lamp").transform;
            holder.SetParent(visual.transform, false);
            GameObject copy = Instantiate(lamp, holder);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>())
                Destroy(c);
            CharacterBake.Bake(holder, new List<Renderer>(copy.GetComponentsInChildren<Renderer>(true)), null);
            visual.HoldLeft(holder, PalmL, Quaternion.identity);
            lens = new GameObject("Lens").transform;
            lens.SetParent(holder, false);
            lens.localPosition = LensAt;
            shine = lens.gameObject.AddComponent<Light>();
            shine.type = LightType.Point;
            shine.shadows = LightShadows.None;
            shine.range = 7f;
        }

        public void Show(Lamp next)
        {
            state = next;
            if (shine != null)
            {
                shine.color = next == Lamp.Red ? Hot : Warm;
                shine.intensity = next == Lamp.Dark ? 0.15f : next == Lamp.Red ? 5f : 2.5f;
            }
        }

        // The quiet time: white steam out of the box that one sees from afar.
        public void Steam(bool on)
        {
            if (on && steam == null)
            {
                steam = AbilityFx.Puffs("Steam", lens != null ? lens : transform, false, new Color(0.92f, 0.92f, 0.9f, 0.55f), 1.1f, 1.3f, 11f, 18);
                steam.transform.rotation = Quaternion.LookRotation(Vector3.up);
                ParticleSystem.MainModule main = steam.main;
                main.startSpeed = 1.3f;
            }
            if (steam == null)
                return;
            if (on)
                steam.Play();
            else
                steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
