using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Bullnuss' broad body instead of the ordinary one, the bull helmet, the two iron walnut shells on his shoulders
    // that fold together in front of him, and the nut in his right hand. The body
    // (tools/blender/bullnuss/make_bullnuss.py) has one pivot per bone, "Pivot_LegL"; the boots stay.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class BullnussOutfit : MonoBehaviour
    {
        [SerializeField] GameObject body;
        [SerializeField] GameObject helmet;
        [SerializeField] GameObject shellL;
        [SerializeField] GameObject shellR;

        // The right shell, in metres of the model: on the shoulder from the chest bone, and closed in front of him from the
        // middle between his feet (WORN_AT, SHUT_AT in render_boss_anim.py). The left one is its mirror image.
        static readonly Vector3 WornAt = new Vector3(0.3f, 0.115f, -0.02f), ShutAt = new Vector3(0.006f, 0.66f, 0.2f);
        static readonly Quaternion WornTurn = new Quaternion(0.50953f, 0.45946f, 0.45877f, 0.56463f);
        // WithArm: how much a shell goes along when he lifts the arm
        const float WornSize = 0.52f, ShutSeconds = 0.22f, WithArm = 0.45f;
        // his left hand has it by the horn that is left: the helmet from the palm (HELD in render_boss_anim.py)
        static readonly Vector3 HelmetUnder = new Vector3(0.326f, -0.305f, -0.03f);
        // Bullnuss_Death: here his hand has the helmet
        const float HelmetOff = 1.45f;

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
        // the shoulder joint from the chest bone while the arms hang down (HEADS in make_reaper.py)
        static readonly Vector3 ArmFromChest = new Vector3(0.31f, 0.1f, 0f);
        const string Pivot = "Pivot_";

        // A shell: where it sits on the chest, and how big it is there.
        sealed class Shell
        {
            public Transform Model, Arm;
            // from the shoulder joint while the arms hang down, and what turns chest and arm from there to where they are
            public Vector3 FromArm;
            public Quaternion Turn, ChestRest, ArmRest;
            public float Side;
        }

        readonly Shell[] shells = new Shell[2];
        CharacterVisual visual;
        Transform worn, held;
        float shut, floor, diedAt = float.PositiveInfinity;
        bool closing, floorKnown;

        public Vector3 RightHand => visual != null && visual.HandHold != null ? visual.HandHold.position : transform.position + transform.forward * 0.5f;

        // Where a shell sits now, for the splinters that fly off it. side: -1 left, 1 right.
        public Vector3 Shoulder(float side)
        {
            foreach (Shell shell in shells)
                if (shell != null && shell.Side == side)
                    return shell.Model.position;
            return transform.position + transform.right * (side * 0.5f) + Vector3.up * 0.8f;
        }

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            if (body != null)
                Dress();
            Transform figure = visual.transform;
            if (helmet != null)
            {
                worn = Holder("Helmet", helmet);
                Quaternion turn = figure.rotation * Stand["Head"];
                worn.SetPositionAndRotation(visual.Head.position, turn);
                worn.SetParent(visual.Head, true);
                held = Holder("Helmet In Hand", helmet);
                visual.HoldLeft(held, PalmL + HelmetUnder, Quaternion.identity);
                held.gameObject.SetActive(false);
            }
            shells[0] = Wear(shellL, -1f);
            shells[1] = Wear(shellR, 1f);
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

        Shell Wear(GameObject model, float side)
        {
            if (model == null)
                return null;
            Transform figure = visual.transform, chest = visual.Chest;
            string bone = side < 0f ? "ArmL" : "ArmR";
            var shell = new Shell { Model = Holder("Shell", model), Side = side, Arm = chest };
            foreach (Transform t in figure.GetComponentsInChildren<Transform>(true))
                if (t.name == bone)
                    shell.Arm = t;
            // the bones stand in Stand now: these take it out of them
            shell.ChestRest = Quaternion.Inverse(figure.rotation * Stand["Chest"]) * chest.rotation;
            shell.ArmRest = shell.Arm == chest ? shell.ChestRest : Quaternion.Inverse(figure.rotation * Stand[bone]) * shell.Arm.rotation;
            shell.FromArm = Mirrored(WornAt, side) - (shell.Arm == chest ? Vector3.zero : Mirrored(ArmFromChest, side));
            shell.Turn = new Quaternion(WornTurn.x, WornTurn.y * side, WornTurn.z * side, WornTurn.w);
            Place(shell, 0f);
            return shell;
        }

        static Vector3 Mirrored(Vector3 v, float side) => new Vector3(v.x * side, v.y, v.z);

        // k: 0 on the shoulder, 1 closed in front of him.
        void Place(Shell shell, float k)
        {
            Transform figure = visual.transform;
            Quaternion chest = visual.Chest.rotation * Quaternion.Inverse(shell.ChestRest), arm = shell.Arm.rotation * Quaternion.Inverse(shell.ArmRest);
            Quaternion along = Quaternion.Slerp(chest, arm, WithArm);
            float size = figure.lossyScale.x;
            Vector3 on = shell.Arm.position + along * shell.FromArm * size, front = figure.position + figure.rotation * Mirrored(ShutAt, shell.Side) * size;
            Vector3 at = Vector3.Lerp(on, front, k);
            // round his arm, not through it
            at += (figure.right * (shell.Side * 0.22f) + figure.forward * 0.1f) * (size * Mathf.Sin(k * Mathf.PI));
            shell.Model.SetPositionAndRotation(at, Quaternion.Slerp(along * shell.Turn, figure.rotation, k));
            shell.Model.localScale = Vector3.one * Mathf.Lerp(WornSize, 1f, k);
        }

        // Both shells together in front of him, or back on his shoulders.
        public void Shut(bool on) => closing = on;

        // One of them is off for good. side: -1 left, 1 right.
        public void LoseShell(float side)
        {
            closing = false;
            foreach (Shell shell in shells)
                if (shell != null && shell.Side == side)
                    shell.Model.gameObject.SetActive(false);
        }

        // The nut is out: his hand is empty.
        public void Nut(bool inHand)
        {
            if (visual != null && visual.HandHold != null && visual.HandHold.gameObject.activeSelf != inHand)
                visual.HandHold.gameObject.SetActive(inHand);
        }

        // Only the figure goes up; what can be hit stays where the shadow says.
        public void Lift(float metres)
        {
            if (visual == null)
                return;
            Transform figure = visual.transform;
            if (!floorKnown)
            {
                floorKnown = true;
                floor = figure.localPosition.y;
            }
            Vector3 p = figure.localPosition;
            p.y = floor + metres / Mathf.Max(0.01f, transform.lossyScale.y);
            figure.localPosition = p;
        }

        public void Die() => diedAt = Time.time;

        void LateUpdate()
        {
            if (visual == null)
                return;
            shut = Mathf.MoveTowards(shut, closing ? 1f : 0f, Time.deltaTime / ShutSeconds);
            foreach (Shell shell in shells)
                if (shell != null)
                    Place(shell, Mathf.SmoothStep(0f, 1f, shut));
            if (Time.time - diedAt < HelmetOff || worn == null || !worn.gameObject.activeSelf)
                return;
            worn.gameObject.SetActive(false);
            held.gameObject.SetActive(true);
        }
    }
}
