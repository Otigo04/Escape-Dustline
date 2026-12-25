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
        // the right eye from the head bone in the axes of the figure (EYE in make_lampman.py)
        static readonly Vector3 EyeAt = new Vector3(0.05f, 0.128f, 0.17f);
        static readonly Color Warm = new Color(1f, 0.706f, 0.353f), Hot = new Color(1f, 0.231f, 0.141f), Dim = new Color(0.36f, 0.2f, 0.1f);

        CharacterVisual visual;
        Transform lens;
        Light shine;
        ParticleSystem steam;
        // eyes and glass: the baked body cannot glow
        readonly List<Renderer> glows = new List<Renderer>();
        Lamp state;

        // where the beam comes out
        public Vector3 Lens => lens != null ? lens.position : transform.position + transform.forward * (0.45f * transform.lossyScale.z);

        // the tip of the machine gun in his right hand
        public Vector3 Muzzle => visual != null && visual.Muzzle != null ? visual.Muzzle.position : transform.position + transform.forward * (0.75f * transform.lossyScale.z);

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
                if (bones.TryGetValue("Head", out Transform head))
                    Eyes(head);
            }
            if (lamp != null)
                Carry();
            GetComponent<HitFlash>()?.Refresh();
            Show(state);
        }

        void Eyes(Transform head)
        {
            Transform figure = visual.transform;
            Quaternion stand = figure.rotation * PaulingoDress.Turn("Head");
            float size = figure.lossyScale.y;
            foreach (int side in new[] { -1, 1 })
            {
                Transform eye = EnemyAccents.Part(figure, side < 0 ? "Glow L" : "Glow R", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.05f, 0.05f, 0.022f), Warm, true);
                eye.SetPositionAndRotation(head.position + stand * new Vector3(side * EyeAt.x, EyeAt.y, EyeAt.z) * size, stand);
                eye.SetParent(head, true);
                glows.Add(eye.GetComponent<Renderer>());
            }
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
            glows.Add(EnemyAccents.Part(lens, "Glow Glass", PrimitiveType.Sphere, new Vector3(0f, 0.01f, 0f), new Vector3(0.17f, 0.17f, 0.018f), Warm, true).GetComponent<Renderer>());
            shine = lens.gameObject.AddComponent<Light>();
            shine.type = LightType.Point;
            shine.shadows = LightShadows.None;
            shine.range = 7f;
        }

        public void Show(Lamp next)
        {
            state = next;
            foreach (Renderer glow in glows)
                if (glow != null)
                    glow.sharedMaterial = EnemyAccents.MaterialFor(next == Lamp.Red ? Hot : next == Lamp.Dark ? Dim : Warm);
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
