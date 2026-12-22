using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Switchman's long coat instead of the ordinary body, and his signal lantern: it hangs upright from the left hand
    // and swings, one of its two glasses burns. A second, dark one hangs at his belt for the moment after a throw. The
    // body (tools/blender/switchman/make_switchman.py) has one pivot per bone, "Pivot_LegL"; the boots stay.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class SwitchmanOutfit : MonoBehaviour
    {
        // parts of Acc_SignalLantern
        public const string Red = "glow_red", Green = "glow_green";
        public const string Cap = "Cap";
        public static readonly Color Stop = new Color(1f, 0.23f, 0.18f), Come = new Color(0.23f, 0.88f, 0.54f);

        // after the throw: the spare one is in his hand, then it burns
        const float TakeSeconds = 0.4f, LightSeconds = 0.55f;
        const float DeathLight = 1.7f;
        const float SpareScale = 0.8f, SpareBack = 7f;
        const float Stiff = 60f, Damping = 5f, Pull = 5f, MaxSwing = 32f;

        [SerializeField] GameObject body;
        [SerializeField] GameObject lantern;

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
        // the hook at the back of his belt, from the hip (SPARE in render_boss_anim.py)
        static readonly Vector3 Hook = new Vector3(-0.15f, 0.1f, -0.232f);
        const string Pivot = "Pivot_";

        CharacterVisual visual;
        Transform held, spare, pelvis;
        GameObject red, green;
        Light lamp;
        LanternSignal wanted = LanternSignal.Red, shown = LanternSignal.Off;
        float thrownAt = float.NegativeInfinity, diedAt = float.PositiveInfinity;
        Vector3 lastGrip, lastSpeed;
        Vector2 swing, swingSpeed;

        // Start: the avatar makes the figure in its Awake and moves it in the first Update.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            if (visual == null)
                return;
            if (body != null)
                Dress();
            if (lantern != null)
            {
                held = Lantern("Lantern", visual.transform, true);
                visual.HoldLeft(held, PalmL, Quaternion.identity);
                lastGrip = held.position;
                if (pelvis != null)
                {
                    Transform figure = visual.transform;
                    Quaternion turn = figure.rotation * Stand["Pelvis"];
                    spare = Lantern("Spare Lantern", figure, false);
                    spare.localScale = Vector3.one * SpareScale;
                    spare.SetPositionAndRotation(pelvis.position + turn * (Hook * figure.lossyScale.x), turn);
                    spare.SetParent(pelvis, true);
                }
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

            bones.TryGetValue("Pelvis", out pelvis);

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
                if (t.name == SwitchmanOutfit.Cap || t.name.StartsWith("Glow "))
                    return true;
            return false;
        }

        // burning: with its two glasses and the light; the spare one stays dark.
        Transform Lantern(string label, Transform parent, bool burning)
        {
            Transform holder = new GameObject(label).transform;
            holder.SetParent(parent, false);
            GameObject model = Instantiate(lantern, holder);
            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
            var plain = new List<Renderer>();
            Vector3 middle = holder.position;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                bool stop = r.name.StartsWith(Red);
                if (!stop && !r.name.StartsWith(Green))
                {
                    plain.Add(r);
                    continue;
                }
                r.gameObject.SetActive(false);
                if (!burning)
                    continue;
                middle = r.bounds.center;
                r.sharedMaterial = EnemyAccents.MaterialFor(stop ? Stop : Come);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (stop)
                    red = r.gameObject;
                else
                    green = r.gameObject;
            }
            CharacterBake.Bake(holder, plain, null);
            if (!burning)
                return holder;

            lamp = new GameObject("Light").AddComponent<Light>();
            lamp.transform.SetParent(holder, false);
            lamp.transform.position = middle;
            lamp.type = LightType.Point;
            lamp.range = 7f;
            lamp.intensity = 5f;
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
            return holder;
        }

        // The colour for his next attack. Off: out of breath, or nothing announced.
        public void Show(LanternSignal signal) => wanted = signal;

        // The lantern leaves his hand; a moment later he has the spare one.
        public void Throw() => thrownAt = Time.time;

        // He is dead: it burns a little longer than he does.
        public void Die() => diedAt = Time.time;

        // After the animation: the hand is where it will be drawn.
        void LateUpdate()
        {
            if (held == null)
                return;
            float now = Time.time, sinceThrow = now - thrownAt;
            bool away = sinceThrow < TakeSeconds;
            Set(held.gameObject, !away);
            // he puts a new one on the hook when the old one has burnt out
            if (spare != null)
                Set(spare.gameObject, sinceThrow < TakeSeconds || sinceThrow > SpareBack);

            LanternSignal signal = away || sinceThrow < LightSeconds || now - diedAt > DeathLight ? LanternSignal.Off : wanted;
            if (signal != shown)
            {
                shown = signal;
                Set(red, signal == LanternSignal.Red);
                Set(green, signal == LanternSignal.Green);
                if (lamp != null)
                {
                    lamp.enabled = signal != LanternSignal.Off;
                    lamp.color = signal == LanternSignal.Green ? Come : Stop;
                }
            }
            Swing(Time.deltaTime);
        }

        // A pendulum: the lantern stays behind when the hand starts and runs on when it stops.
        void Swing(float dt)
        {
            if (dt > 0f)
            {
                // long frames would make it jump
                float step = Mathf.Min(dt, 0.04f);
                Vector3 speed = Vector3.ClampMagnitude((held.position - lastGrip) / dt, 12f);
                Vector3 push = transform.InverseTransformDirection(speed - lastSpeed) / dt;
                lastGrip = held.position;
                lastSpeed = speed;
                var force = Vector2.ClampMagnitude(new Vector2(push.z, -push.x) * Pull, 500f);
                swingSpeed += (force - swing * Stiff - swingSpeed * Damping) * step;
                swing = Vector2.ClampMagnitude(swing + swingSpeed * step, MaxSwing);
            }
            held.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * Quaternion.Euler(swing.x, 0f, swing.y);
        }

        static void Set(GameObject part, bool on)
        {
            if (part != null && part.activeSelf != on)
                part.SetActive(on);
        }
    }
}
