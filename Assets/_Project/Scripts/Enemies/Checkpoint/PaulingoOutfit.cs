using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // Puts a model with one pivot per bone ("Pivot_LegL", tools/blender/paulingo/make_paulingo.py) on the ordinary figure.
    static class PaulingoDress
    {
        // Character.fbx stands with bent limbs before the first frame; the clothes are built for hanging ones. Turn of each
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
            { "KneeR", new Quaternion(0.14391f, 0.08037f, 0.00773f, 0.98629f) },
            { "FootL", new Quaternion(0f, -0.07846f, 0f, 0.99692f) },
            { "ToeL", new Quaternion(0f, -0.07846f, 0f, 0.99692f) },
            { "FootR", new Quaternion(0f, 0.07846f, 0f, 0.99692f) },
            { "ToeR", new Quaternion(0f, 0.07846f, 0f, 0.99692f) }
        };

        const string Pivot = "Pivot_";

        public static Quaternion Turn(string bone) => Stand[bone];

        // The bones of the figure, after everything of the ordinary one is hidden: he has his own shoes too.
        public static Dictionary<string, Transform> Undress(CharacterVisual visual)
        {
            Transform figure = visual.transform;
            foreach (MeshRenderer part in figure.GetComponentsInChildren<MeshRenderer>(true))
                if (visual.HandHold == null || !part.transform.IsChildOf(visual.HandHold))
                    part.gameObject.SetActive(false);
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in figure.GetComponentsInChildren<Transform>(true))
                if (Stand.ContainsKey(t.name) && !bones.ContainsKey(t.name))
                    bones[t.name] = t;
            return bones;
        }

        // One draw call per model, to switch. Null without a model.
        public static Renderer Wear(CharacterVisual visual, Dictionary<string, Transform> bones, GameObject model)
        {
            if (model == null)
                return null;
            Transform figure = visual.transform, copy = Object.Instantiate(model, figure).transform;
            var renderers = new List<Renderer>();
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith(Pivot) || !bones.TryGetValue(t.name.Substring(Pivot.Length), out Transform bone))
                    continue;
                Quaternion rest = Quaternion.Inverse(figure.rotation) * t.rotation;
                t.SetParent(bone, true);
                t.SetPositionAndRotation(bone.position, figure.rotation * Stand[bone.name] * rest);
                renderers.AddRange(t.GetComponentsInChildren<Renderer>(true));
            }
            Object.Destroy(copy.gameObject);
            return CharacterBake.Bake(figure, renderers, null);
        }
    }

    // Paulingo in black: hoodie, balaclava, the hood that falls, the sleeves that burn, the sack on his back, and what he
    // has in his hands at which moment of his moves. Under the mask there is an ordinary face.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class PaulingoOutfit : MonoBehaviour
    {
        public enum Thing { None, Bottle, Sack, Canister, Shotgun, Crate, Smoke }

        [SerializeField] GameObject body;
        [SerializeField] GameObject mask;
        [SerializeField] GameObject face;
        [SerializeField] GameObject hoodUp;
        [SerializeField] GameObject hoodDown;
        [SerializeField] GameObject burnt;
        [SerializeField] GameObject sack;
        [SerializeField] GameObject bottle;
        [SerializeField] GameObject sackHeld;
        [SerializeField] GameObject canister;
        [SerializeField] GameObject shotgun;
        [SerializeField] GameObject crate;
        [SerializeField] GameObject smoke;

        // grip of the left hand from the wrist, as in BossAnimator
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);
        // the crate from the right hand, the mask from the left one (RIGHT, MASK in render_boss_anim.py), before the turn of
        // whatever is held like a gun
        static readonly Vector3 CrateAt = new Vector3(-0.264f, -0.03f, 0f), MaskAt = new Vector3(0.12f, -1.22f, 0f);
        static readonly Quaternion LikeAGun = Quaternion.Euler(90f, 0f, 0f);
        // Paulingo_Death: here his hand has the mask. Paulingo_Rage: here the bottle bursts and the phase is seen
        const float MaskOff = 1.42f, PhaseSeen = 0.36f;

        readonly struct Holds
        {
            public readonly BossMove Move;
            public readonly Thing What;
            public readonly float From, To;

            public Holds(BossMove move, Thing what, float from, float to)
            {
                Move = move;
                What = what;
                From = from;
                To = to;
            }
        }

        // what the right hand has when (X_HANDS in boss_anim.py); in all other moves the bottle
        static readonly Holds[] Table =
        {
            new Holds(BossMove.Throw, Thing.Bottle, 0f, 0.75f), new Holds(BossMove.Throw, Thing.Bottle, 1.12f, 9f),
            new Holds(BossMove.Fan, Thing.Bottle, 0f, 0.9f), new Holds(BossMove.Fan, Thing.Bottle, 1.32f, 9f),
            new Holds(BossMove.Fuse, Thing.Bottle, 0f, 0.5f), new Holds(BossMove.Fuse, Thing.Bottle, 0.86f, 9f),
            new Holds(BossMove.Vanish, Thing.Smoke, 0f, 0.5f), new Holds(BossMove.Sweep, Thing.Sack, 0f, 9f),
            new Holds(BossMove.HoldUp, Thing.Shotgun, 0.2f, 2.25f), new Holds(BossMove.Burst, Thing.Bottle, 0f, 0.9f),
            new Holds(BossMove.Crate, Thing.Crate, 0.12f, 0.9f), new Holds(BossMove.Run, Thing.Canister, 0f, 99f),
            new Holds(BossMove.Stun, Thing.Bottle, 3.62f, 9f), new Holds(BossMove.Rage, Thing.Bottle, 0f, 0.36f), new Holds(BossMove.Rage, Thing.Bottle, 1.22f, 9f)
        };

        // the left hand has something else to do until then (X_LEFT)
        static float LeftFrom(BossMove move) => move switch
        {
            BossMove.Whistle or BossMove.Signal or BossMove.Burst => 99f,
            BossMove.Fuse => 0.86f,
            BossMove.Rage => 1.22f,
            _ => 0f
        };

        readonly Dictionary<Thing, GameObject> right = new Dictionary<Thing, GameObject>();
        CharacterVisual visual;
        Renderer maskOn, faceOn, hoodOver, hoodBack, burntOn;
        GameObject back, second, maskHeld;
        Renderer[] parts;
        BossMove move;
        float started, phaseAt, diedAt = float.PositiveInfinity;
        int phase, shownPhase = -1;

        public bool Hidden { get; private set; }
        // he runs in flames: nothing in his hands
        public bool EmptyHanded { get; set; }

        public Vector3 RightHand => visual != null && visual.HandHold != null ? visual.HandHold.position : transform.position + transform.forward * 0.5f + transform.right * 0.5f;
        public Vector3 Chest => visual != null && visual.Chest != null ? visual.Chest.position : transform.position;
        // where the bottle is that he throws
        public Vector3 BottleAt => RightHand + Vector3.up * (0.12f * transform.lossyScale.y);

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
                maskOn = PaulingoDress.Wear(visual, bones, mask);
                faceOn = PaulingoDress.Wear(visual, bones, face);
                hoodOver = PaulingoDress.Wear(visual, bones, hoodUp);
                hoodBack = PaulingoDress.Wear(visual, bones, hoodDown);
                burntOn = PaulingoDress.Wear(visual, bones, burnt);
                // takes the hidden parts out of the one mesh of the figure
                visual.SetExtras();
            }
            if (sack != null)
            {
                Transform worn = Holder("Sack", sack);
                worn.SetPositionAndRotation(visual.Chest.position, visual.transform.rotation * PaulingoDress.Turn("Chest"));
                worn.SetParent(visual.Chest, true);
                back = worn.gameObject;
            }
            if (visual.HandHold != null && visual.HandHold.childCount > 0)
            {
                // the bottle is there already as his weapon: everything else is held the same way
                Transform gun = visual.HandHold.GetChild(visual.HandHold.childCount - 1);
                Quaternion turn = bottle != null ? gun.localRotation * Quaternion.Inverse(bottle.transform.localRotation) : gun.localRotation;
                right[Thing.Bottle] = gun.gameObject;
                foreach ((Thing thing, GameObject model) in new[] { (Thing.Sack, sackHeld), (Thing.Canister, canister), (Thing.Shotgun, shotgun), (Thing.Crate, crate), (Thing.Smoke, smoke) })
                {
                    if (model == null)
                        continue;
                    Transform held = Holder(thing.ToString(), model);
                    held.SetParent(visual.HandHold, false);
                    held.localRotation = turn;
                    held.localPosition = thing == Thing.Crate ? turn * CrateAt : Vector3.zero;
                    held.localScale = gun.localScale;
                    right[thing] = held.gameObject;
                }
            }
            if (visual.HandL != null)
            {
                second = InLeft("Second Bottle", bottle, Vector3.zero);
                maskHeld = InLeft("Mask In Hand", mask, MaskAt);
            }
            Look();
            GetComponent<HitFlash>()?.Refresh();
        }

        GameObject InLeft(string label, GameObject model, Vector3 at)
        {
            if (model == null)
                return null;
            Transform held = Holder(label, model);
            visual.HoldLeft(held, PalmL + LikeAGun * at, LikeAGun);
            held.gameObject.SetActive(false);
            return held.gameObject;
        }

        Transform Holder(string label, GameObject model)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(visual.transform, false);
            PaulingoFire.Model(model, holder);
            return holder;
        }

        // ----- what the boss says -----

        // Together with the clip: the hands know what they hold.
        public void Play(BossMove next, float age = 0f)
        {
            move = next;
            started = Time.time - age;
        }

        // The clip was broken off.
        public void Stop() => move = BossMove.None;

        // now: without the pause until the bottle of the change of phase bursts.
        public void Phase(int next, bool now = false)
        {
            phase = next;
            phaseAt = now ? 0f : Time.time + PhaseSeen;
        }

        public void Hide(bool hide)
        {
            if (visual == null || Hidden == hide)
                return;
            Hidden = hide;
            if (hide)
                parts = visual.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer part in parts)
                if (part != null)
                    part.forceRenderingOff = hide;
        }

        public void Die()
        {
            Hide(false);
            diedAt = Time.time;
        }

        // ----- always -----

        void LateUpdate()
        {
            if (visual != null)
                Look();
        }

        void Look()
        {
            float now = Time.time, age = now - started;
            bool dead = now >= diedAt, bare = now >= diedAt + MaskOff;
            if (move != BossMove.None && (!BossMoves.TryGet(BossKind.Paulingo, move, out BossMoveInfo info) || !info.Loop && age >= info.Length))
                move = BossMove.None;

            Thing holds = dead ? Thing.None : Right(age);
            foreach (KeyValuePair<Thing, GameObject> pair in right)
                Switch(pair.Value, pair.Key == holds);

            if (now >= phaseAt)
                shownPhase = Mathf.Max(phase, 0);
            int seen = Mathf.Max(0, shownPhase);
            Switch(maskOn, !bare);
            Switch(faceOn, bare);
            Switch(hoodOver, seen == 0);
            Switch(hoodBack, seen > 0);
            Switch(burntOn, seen > 1 && !dead);
            Switch(back, seen < 2 && holds != Thing.Sack);
            Switch(second, seen > 0 && holds == Thing.Bottle && (move == BossMove.None || age >= LeftFrom(move)));
            Switch(maskHeld, bare);
        }

        Thing Right(float age)
        {
            if (EmptyHanded)
                return Thing.None;
            if (move != BossMove.None)
            {
                bool named = false;
                foreach (Holds h in Table)
                {
                    if (h.Move != move)
                        continue;
                    named = true;
                    if (age >= h.From && age < h.To)
                        return h.What;
                }
                if (named)
                    return Thing.None;
            }
            return Thing.Bottle;
        }

        static void Switch(GameObject thing, bool on)
        {
            if (thing != null && thing.activeSelf != on)
                thing.SetActive(on);
        }

        static void Switch(Renderer part, bool on)
        {
            if (part != null && part.enabled != on)
                part.enabled = on;
        }
    }
}
