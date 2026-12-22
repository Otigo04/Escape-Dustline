using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Powderman's broad body instead of the ordinary one, the ear cups on his head, the powder barrel on his back and
    // what his left hand holds. The body (tools/blender/powderman/make_powderman.py) has one pivot per bone,
    // "Pivot_LegL"; the boots stay.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class PowdermanOutfit : MonoBehaviour
    {
        public enum Held { Nothing, Stick, Keg, Horn, Muffs }

        [SerializeField] GameObject body;
        [SerializeField] GameObject muffs;
        [SerializeField] GameObject barrel;
        [SerializeField] GameObject stick;
        [SerializeField] GameObject keg;
        [SerializeField] GameObject horn;

        // Places from the bone, in metres of the model (BARREL_AT and BUNG in make_powderman.py)
        static readonly Vector3 BarrelAt = new Vector3(0f, 0.07f, -0.375f), BungAt = new Vector3(0f, 0.29f, 0f);
        // what his palm lies on, seen from the middle of the thing (HANDS in render_boss_anim.py)
        static readonly Vector3 KegUnder = new Vector3(0f, -0.275f, 0f), MuffsUnder = new Vector3(0f, -0.3f, 0f);
        // Powderman_Death: here his hand has the ear cups
        const float MuffsOff = 1.25f;
        static readonly Color Spark = new Color(1f, 0.62f, 0.2f);

        // Character.fbx stands with bent limbs before the first frame; the body is built for hanging ones. Turn of each
        // bone in that stand, in the space of the figure (STAND in render_boss_anim.py).
        static readonly Dictionary<string, Quaternion> Stand = new Dictionary<string, Quaternion>
        {
            { "Pelvis", new Quaternion(-0.00004f, -0.00698f, 0.00558f, 0.99996f) },
            { "Spine", new Quaternion(0.00886f, -0.00277f, 0.00212f, 0.99995f) },
            { "Chest", new Quaternion(0.00836f, 0.00002f, 0.00214f, 0.99996f) },
            { "Head", new Quaternion(-0.00008f, 0.01042f, 0.00223f, 0.99994f) },
            { "ArmL", new Quaternion(0.03487f, -0.00072f, -0.04172f, 0.99852f) },
            { "ElbowL", new Quaternion(-0.08754f, 0.00439f, -0.0415f, 0.99529f) },
            { "HandL", new Quaternion(-0.08754f, 0.00439f, -0.0415f, 0.99529f) },
            { "ArmR", new Quaternion(0.03487f, 0.00087f, 0.046f, 0.99833f) },
            { "ElbowR", new Quaternion(-0.08752f, -0.00476f, 0.04576f, 0.9951f) },
            { "HandR", new Quaternion(-0.08752f, -0.00476f, 0.04576f, 0.9951f) },
            { "LegL", new Quaternion(-0.14495f, -0.07716f, -0.01454f, 0.98632f) },
            { "KneeL", new Quaternion(0.12706f, -0.07822f, 0.00686f, 0.98878f) },
            { "LegR", new Quaternion(-0.10367f, 0.07599f, 0.0273f, 0.99133f) },
            { "KneeR", new Quaternion(0.14391f, 0.08037f, 0.00773f, 0.98629f) }
        };

        // grip of the left hand from the wrist, as in BossAnimator
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);
        const string Pivot = "Pivot_";

        readonly Transform[] held = new Transform[5];
        CharacterVisual visual;
        Transform worn, back, bung;
        Light glow;
        float diedAt = float.PositiveInfinity;
        bool lit;

        public Vector3 LeftHand => visual != null && visual.HandL != null ? visual.HandL.position : transform.position + Vector3.up * (0.6f * transform.lossyScale.y);
        // where the fuse goes into the barrel
        public Vector3 Bung => bung != null ? bung.position : transform.position - transform.forward * 0.6f + Vector3.up;

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            if (body != null)
                Dress();
            worn = Worn("Muffs", muffs, visual.Head, "Head", Vector3.zero);
            back = Worn("Barrel", barrel, visual.Chest, "Chest", BarrelAt);
            if (back != null)
                Fuse();
            InHand(Held.Stick, stick);
            InHand(Held.Keg, keg);
            InHand(Held.Horn, horn);
            InHand(Held.Muffs, muffs);
            GetComponent<HitFlash>()?.Refresh();
        }

        void Dress()
        {
            Transform figure = visual.transform;
            // under the bones only: the bones themselves have no mesh
            foreach (MeshRenderer part in figure.GetComponentsInChildren<MeshRenderer>(true))
                if (!part.transform.IsChildOf(visual.HandHold) && !part.name.StartsWith("Boot") && !part.name.StartsWith("Toecap"))
                    part.gameObject.SetActive(false);

            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in figure.GetComponentsInChildren<Transform>(true))
                if (Stand.ContainsKey(t.name) && !bones.ContainsKey(t.name))
                    bones[t.name] = t;

            Transform model = Instantiate(body, figure).transform;
            var renderers = new List<Renderer>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(Pivot) || !bones.TryGetValue(t.name.Substring(Pivot.Length), out Transform bone))
                    continue;
                Quaternion rest = Quaternion.Inverse(figure.rotation) * t.rotation;
                t.SetParent(bone, true);
                t.SetPositionAndRotation(bone.position, figure.rotation * Stand[bone.name] * rest);
                renderers.AddRange(t.GetComponentsInChildren<Renderer>(true));
            }
            Destroy(model.gameObject);
            CharacterBake.Bake(figure, renderers, null);
            // takes the hidden parts out of the one mesh of the figure
            visual.SetExtras();
        }

        Transform Holder(string label, GameObject model)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(visual.transform, false);
            GameObject copy = Instantiate(model, holder);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>())
                Destroy(c);
            CharacterBake.Bake(holder, new List<Renderer>(copy.GetComponentsInChildren<Renderer>(true)), null);
            return holder;
        }

        Transform Worn(string label, GameObject model, Transform bone, string stand, Vector3 at)
        {
            if (model == null)
                return null;
            Transform figure = visual.transform, holder = Holder(label, model);
            Quaternion turn = figure.rotation * Stand[stand];
            holder.SetPositionAndRotation(bone.position + turn * (at * figure.lossyScale.x), turn);
            holder.SetParent(bone, true);
            return holder;
        }

        void InHand(Held what, GameObject model)
        {
            if (model == null)
                return;
            Transform holder = Holder(what.ToString(), model);
            visual.HoldLeft(holder, PalmL + (what == Held.Keg ? KegUnder : what == Held.Muffs ? MuffsUnder : Vector3.zero), what == Held.Horn ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity);
            holder.gameObject.SetActive(false);
            held[(int)what] = holder;
        }

        void Fuse()
        {
            bung = new GameObject("Bung").transform;
            bung.SetParent(back, false);
            bung.localPosition = BungAt;
            glow = bung.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Spark;
            glow.range = 5f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
        }

        // One thing at a time in his left hand.
        public void Hold(Held what)
        {
            for (int i = 0; i < held.Length; i++)
                if (held[i] != null && held[i].gameObject.activeSelf != (i == (int)what))
                    held[i].gameObject.SetActive(i == (int)what);
        }

        public void Light(bool on)
        {
            lit = on;
            if (glow != null)
                glow.enabled = on;
        }

        // Off his back after it went up, and a new one on it.
        public void Barrel(bool on)
        {
            if (back != null)
                back.gameObject.SetActive(on);
        }

        public void Die() => diedAt = Time.time;

        void LateUpdate()
        {
            if (lit && glow != null)
                glow.intensity = 4f + 2.5f * Mathf.PerlinNoise(Time.time * 14f, 0f);
            if (Time.time - diedAt < MuffsOff || worn == null || !worn.gameObject.activeSelf)
                return;
            worn.gameObject.SetActive(false);
            Hold(Held.Muffs);
        }
    }
}
