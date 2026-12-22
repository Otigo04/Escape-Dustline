using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Reaper's own thin body instead of the ordinary one, his sickles, and how he vanishes. Of the ordinary figure
    // only the boots stay. The body (tools/blender/reaper/make_reaper.py) has one pivot per bone, "Pivot_LegL".
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class ReaperOutfit : MonoBehaviour
    {
        [SerializeField] GameObject body;
        [SerializeField] GameObject sickle;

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

        CharacterVisual visual;
        Transform beltLeft, beltRight, inHand;
        Renderer[] hiddenParts;
        float floor;
        bool built;

        public bool Hidden { get; private set; }

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            built = true;
            floor = visual.transform.localPosition.y;
            if (body != null)
                Dress();
            if (sickle != null)
            {
                beltLeft = Belt(1f, 0.19f);
                beltRight = Belt(-1f, 0.172f);
                inHand = Sickle("Sickle", visual.transform);
                visual.HoldLeft(inHand, PalmL, Quaternion.Euler(90f, 0f, 0f));
                inHand.gameObject.SetActive(false);
            }
            GetComponent<HitFlash>()?.Refresh();
        }

        void Dress()
        {
            Transform figure = visual.transform;
            // under the bones only: the bones themselves have no mesh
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

        // What IndustrialGear has hung on already, if it was first: the hat and the glow of the eyes.
        bool IsGear(Transform part)
        {
            for (Transform t = part; t != null && t != visual.transform; t = t.parent)
                if (t.name == "Hat" || t.name.StartsWith("Glow "))
                    return true;
            return false;
        }

        Transform Sickle(string label, Transform parent)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(parent, false);
            GameObject model = Instantiate(sickle, holder);
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
            CharacterBake.Bake(holder, new List<Renderer>(model.GetComponentsInChildren<Renderer>(true)), null);
            return holder;
        }

        // Two sickles crossed on his back: the same places as in render_boss_anim.py.
        Transform Belt(float side, float depth)
        {
            Transform figure = visual.transform;
            Transform t = Sickle(side > 0f ? "Belt Sickle L" : "Belt Sickle R", figure);
            Quaternion turn = figure.rotation * Stand["Chest"];
            t.rotation = turn * Quaternion.LookRotation(new Vector3(0.64f * side, 0.77f, 0f), new Vector3(-0.77f * side, 0.64f, 0f));
            t.position = visual.Chest.position + turn * (new Vector3(-0.03f * side, -0.145f, -depth) * figure.lossyScale.x);
            t.SetParent(visual.Chest, true);
            return t;
        }

        // thrown: how many sickles are away from the belt; hand: the next one is in his left hand.
        public void Sickles(int thrown, bool hand)
        {
            Set(beltLeft, thrown < 1);
            Set(beltRight, thrown < 2);
            Set(inHand, hand);
        }

        static void Set(Transform t, bool on)
        {
            if (t != null && t.gameObject.activeSelf != on)
                t.gameObject.SetActive(on);
        }

        // Out of sight, but there: he moves on under the wheat.
        public void Hide(bool hide)
        {
            if (Hidden == hide || !built)
                return;
            Hidden = hide;
            if (hide)
                hiddenParts = visual.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in hiddenParts)
                if (r != null)
                    r.forceRenderingOff = hide;
        }

        // Metres above the ground, for the leap. Only the figure rises.
        public void Lift(float metres)
        {
            if (!built)
                return;
            Vector3 p = visual.transform.localPosition;
            p.y = floor + metres / Mathf.Max(0.01f, transform.lossyScale.y);
            visual.transform.localPosition = p;
        }
    }
}
