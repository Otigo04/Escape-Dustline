using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Dschungelmungel in shirt, apron and moss, and what the jungle makes of him from phase to phase. Under the mask there
    // is a tired cook. Also moves the figure up and down: what can be hit stays on the ground.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class MungelOutfit : MonoBehaviour
    {
        [SerializeField] GameObject body;
        [SerializeField] GameObject head;
        [SerializeField] GameObject mask;
        [SerializeField] GameObject maskCracked;
        [SerializeField] GameObject buds;
        [SerializeField] GameObject vines;
        [SerializeField] GameObject bloom;

        // grip of the left hand from the wrist, as in BossAnimator; the mask from there (MASK in render_boss_anim.py)
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f), MaskAt = new Vector3(0.12f, -1.22f, 0f);
        static readonly Quaternion LikeAGun = Quaternion.Euler(90f, 0f, 0f);
        // Dschungelmungel_Death: here his hand has the mask. Dschungelmungel_Rage: here he comes up again and it is seen
        const float MaskOff = 1.42f, PhaseSeen = 0.62f, NutFrom = 0.16f, Grows = 0.5f;

        readonly Dictionary<Transform, Vector3> sizes = new Dictionary<Transform, Vector3>();
        CharacterVisual visual;
        Renderer maskOn, maskSplit, budsOn, vinesOn, bloomOn;
        GameObject nut, maskHeld;
        Renderer[] parts;
        Transform figure;
        float floor, started, phaseAt, diedAt = float.PositiveInfinity;
        BossMove move;
        int phase;

        public bool Hidden { get; private set; }
        public Transform Chest => visual != null ? visual.Chest : null;
        public Vector3 RightHand => visual != null && visual.HandHold != null ? visual.HandHold.position : transform.position + transform.forward * 0.5f + transform.right * 0.5f;

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            figure = visual.transform;
            floor = figure.localPosition.y;
            if (body != null)
            {
                Dictionary<string, Transform> bones = PaulingoDress.Undress(visual);
                PaulingoDress.Wear(visual, bones, body);
                PaulingoDress.Wear(visual, bones, head);
                maskOn = PaulingoDress.Wear(visual, bones, mask);
                maskSplit = PaulingoDress.Wear(visual, bones, maskCracked);
                budsOn = PaulingoDress.Wear(visual, bones, buds);
                vinesOn = PaulingoDress.Wear(visual, bones, vines);
                bloomOn = PaulingoDress.Wear(visual, bones, bloom);
                // takes the hidden parts out of the one mesh of the figure
                visual.SetExtras();
            }
            if (visual.HandHold != null && visual.HandHold.childCount > 0)
                nut = visual.HandHold.GetChild(visual.HandHold.childCount - 1).gameObject;
            if (visual.HandL != null && maskCracked != null)
            {
                Transform held = new GameObject("Mask In Hand").transform;
                held.SetParent(visual.transform, false);
                PaulingoFire.Model(maskCracked, held);
                visual.HoldLeft(held, PalmL + LikeAGun * MaskAt, LikeAGun);
                maskHeld = held.gameObject;
                maskHeld.SetActive(false);
            }
            Look();
            GetComponent<HitFlash>()?.Refresh();
        }

        public void Play(BossMove next, float age = 0f)
        {
            move = next;
            started = Time.time - age;
        }

        public void Stop() => move = BossMove.None;

        public void Phase(int next)
        {
            phase = next;
            phaseAt = Time.time + PhaseSeen;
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

        // Metres over the ground, only for the eye.
        public void Lift(float metres)
        {
            if (figure == null)
                return;
            Vector3 p = figure.localPosition;
            p.y = floor + metres / Mathf.Max(0.01f, transform.lossyScale.y);
            figure.localPosition = p;
        }

        public void Die()
        {
            Hide(false);
            diedAt = Time.time;
        }

        void LateUpdate()
        {
            if (visual != null)
                Look();
        }

        void Look()
        {
            float now = Time.time, age = now - started;
            bool bare = now >= diedAt + MaskOff;
            int seen = now >= phaseAt ? phase : Mathf.Max(0, phase - 1);
            Switch(maskOn, !bare && seen < 2);
            Switch(maskSplit, !bare && seen >= 2);
            Switch(budsOn, seen == 0);
            Switch(vinesOn, seen >= 1);
            Switch(bloomOn, seen >= 2);
            // it shoots out of him, a little too far at first
            if (seen > 0 && now < phaseAt + Grows + 0.2f)
            {
                float t = Mathf.Clamp01((now - phaseAt) / Grows);
                Grow(seen >= 2 ? bloomOn : vinesOn, Mathf.Max(0.01f, t < 1f ? 1f - (1f - t) * (1f - t) * (1f - 3f * t) : 1f));
            }
            Switch(nut, now < diedAt && move == BossMove.Throw && age >= NutFrom && age < MungelMath.NutsWarn);
            Switch(maskHeld, bare);
        }

        // The clothes are skinned: their parts are the bones.
        void Grow(Renderer grown, float size)
        {
            if (grown is not SkinnedMeshRenderer skin)
                return;
            foreach (Transform part in skin.bones)
            {
                if (!sizes.TryGetValue(part, out Vector3 whole))
                    sizes[part] = whole = part.localScale;
                part.localScale = whole * size;
            }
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
