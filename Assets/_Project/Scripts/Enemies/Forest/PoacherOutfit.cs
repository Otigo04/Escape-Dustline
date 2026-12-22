using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Poacher's furs, pack and snowshoes instead of the ordinary body, the lamp on his pack, and the bear trap that is
    // in his left hand for a throw. Hides him in the dark: only his eyes can be shown on their own. The body
    // (tools/blender/poacher/make_poacher.py) has one pivot per bone, "Pivot_LegL"; the boots stay.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class PoacherOutfit : MonoBehaviour
    {
        public const string Hat = "Hat", EyeL = "Glow L", EyeR = "Glow R";
        // the glass of Acc_PoacherLamp
        const string Glass = "glow_lamp";
        static readonly Color LampLight = new Color(1f, 0.71f, 0.35f);
        const float DeathLight = 1.9f;
        const string Pivot = "Pivot_";

        [SerializeField] GameObject body;
        [SerializeField] GameObject lamp;
        [SerializeField] GameObject trap;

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
            { "ToeL", new Quaternion(0f, -0.07846f, 0f, 0.99692f) },
            { "LegR", new Quaternion(-0.10367f, 0.07599f, 0.0273f, 0.99133f) },
            { "KneeR", new Quaternion(0.14391f, 0.08037f, 0.00773f, 0.98629f) },
            { "ToeR", new Quaternion(0f, 0.07846f, 0f, 0.99692f) }
        };

        // grip of the left hand from the wrist, as in BossAnimator
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);
        // the hook on the frame of his pack, from the chest (LAMP in render_boss_anim.py)
        static readonly Vector3 Hook = new Vector3(-0.236f, 0.286f, -0.268f);

        CharacterVisual visual;
        Transform held, hung;
        Renderer glass;
        Light glow;
        Renderer[] parts = new Renderer[0];
        Renderer[] eyes = new Renderer[0];
        bool lampOut;
        float diedAt = float.PositiveInfinity;

        public bool Hidden { get; private set; }
        public GameObject Trap => trap;

        public Vector3 Mouth => visual != null ? visual.Head.position + transform.forward * (0.3f * transform.lossyScale.x) : transform.position + Vector3.up * (0.9f * transform.lossyScale.y);
        public Vector3 Muzzle => visual != null && visual.Muzzle != null ? visual.Muzzle.position : transform.position + transform.forward;

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            if (body != null)
                Dress();
            if (trap != null)
            {
                held = Holder("Trap", visual.transform, trap);
                visual.HoldLeft(held, PalmL, Quaternion.identity);
                held.gameObject.SetActive(false);
            }
            if (lamp != null)
                HangLamp();
            GetComponent<HitFlash>()?.Refresh();
        }

        void Dress()
        {
            Transform figure = visual.transform;
            foreach (MeshRenderer part in figure.GetComponentsInChildren<MeshRenderer>(true))
                if (!part.transform.IsChildOf(visual.HandHold) && !part.name.StartsWith("Boot") && !part.name.StartsWith("Toecap") && !IsGear(part.transform))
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

        // What IndustrialGear has hung on already, if it was first.
        bool IsGear(Transform part)
        {
            for (Transform t = part; t != null && t != visual.transform; t = t.parent)
                if (t.name == Hat || t.name.StartsWith("Glow "))
                    return true;
            return false;
        }

        Transform Holder(string label, Transform parent, GameObject model)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(parent, false);
            GameObject copy = Instantiate(model, holder);
            foreach (Collider c in copy.GetComponentsInChildren<Collider>())
                Destroy(c);
            var plain = new List<Renderer>();
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith(Glass))
                    glass = r;
                else
                    plain.Add(r);
            CharacterBake.Bake(holder, plain, null);
            return holder;
        }

        void HangLamp()
        {
            Transform figure = visual.transform;
            hung = Holder("Lamp", figure, lamp);
            hung.position = visual.Chest.position + figure.rotation * Stand["Chest"] * (Hook * figure.lossyScale.x);
            hung.SetParent(visual.Chest, true);
            if (glass == null)
                return;
            glass.sharedMaterial = EnemyAccents.MaterialFor(LampLight);
            glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glass.receiveShadows = false;
            glow = new GameObject("Light").AddComponent<Light>();
            glow.transform.SetParent(hung, false);
            glow.transform.position = glass.bounds.center;
            glow.type = LightType.Point;
            glow.color = LampLight;
            glow.range = 6f;
            glow.intensity = 4f;
            glow.shadows = LightShadows.None;
        }

        public void HoldTrap(bool on)
        {
            if (held != null && held.gameObject.activeSelf != on)
                held.gameObject.SetActive(on);
        }

        public void LampOut(bool dark) => lampOut = dark;

        // Out of sight, but there: whatever hits him still hits him.
        public void Hide(bool hide)
        {
            if (visual == null || Hidden == hide)
                return;
            Hidden = hide;
            if (hide)
            {
                parts = visual.GetComponentsInChildren<Renderer>(true);
                var found = new List<Renderer>(2);
                foreach (string name in new[] { EyeL, EyeR })
                {
                    Transform eye = TryGetComponent(out IndustrialGear gear) ? gear.Find(name) : null;
                    if (eye != null)
                        found.AddRange(eye.GetComponentsInChildren<Renderer>(true));
                }
                eyes = found.ToArray();
            }
            Draw(parts, !hide);
        }

        // Two lights in the dark: he aims.
        public void ShowEyes() => Draw(eyes, true);

        static void Draw(Renderer[] renderers, bool on)
        {
            foreach (Renderer r in renderers)
                if (r != null)
                    r.forceRenderingOff = !on;
        }

        // He is dead: his lamp burns a little longer than he does.
        public void Die() => diedAt = Time.time;

        // After the animation: the lamp hangs straight down, whatever the back does.
        void LateUpdate()
        {
            if (hung == null || glass == null)
                return;
            hung.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Quaternion.Euler(4f * Mathf.Sin(Time.time * 2.3f), 0f, 5f * Mathf.Sin(Time.time * 1.7f));
            bool burns = !lampOut && !Hidden && Time.time - diedAt < DeathLight;
            if (glow.enabled == burns)
                return;
            glow.enabled = burns;
            glass.enabled = burns;
        }
    }
}
