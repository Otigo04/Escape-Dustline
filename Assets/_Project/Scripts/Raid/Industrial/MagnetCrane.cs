using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The magnet crane of the scrapyard: a boom that turns on the fixed crane, a cable and the magnet. In the event it
    // swings a crate out for eight seconds over a marked spot and lets go, loud enough for everybody within 40 m. It also
    // turns when the Compactor throws his cubes.
    public sealed class MagnetCrane : MonoBehaviour
    {
        public static readonly Vector3 Place = new Vector3(-60f, 0f, 86f);
        public static readonly Vector3 DropPoint = new Vector3(-50f, 0f, 92f);
        public const float SwingSeconds = 8f;
        public const float NoiseRadius = 40f;
        const float BoomHeight = 7.6f, HookHeight = 4.2f, MarkRadius = 1.4f;

        Transform boom, hook, cable;
        LineRenderer mark;
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        Transform load;
        Vector3 target;
        System.Action done;
        float yaw, fromYaw, toYaw;
        float reach = 8f, fromReach, toReach;
        float swingStart, swingSeconds;
        float fall;
        float loadHeight;
        bool swinging, falling;

        public bool Busy => swinging && load != null || falling;

        void Start() => Build();

        void OnEnable() => CompactorBoss.CubeThrown += OnCube;

        void OnDisable() => CompactorBoss.CubeThrown -= OnCube;

        void Build()
        {
            if (boom != null)
                return;
            block = new MaterialPropertyBlock();
            boom = new GameObject("Crane Boom").transform;
            boom.SetParent(transform, false);
            boom.localPosition = new Vector3(0f, BoomHeight, 0f);
            HazardParts.Box(boom, "Beam", new Vector3(0f, 0f, 5.2f), new Vector3(0.6f, 0.55f, 13.6f), HazardParts.Yellow);
            HazardParts.Box(boom, "Rail", new Vector3(0f, 0.42f, 5.2f), new Vector3(0.2f, 0.3f, 13.2f), HazardParts.Dark);
            HazardParts.Box(boom, "Counterweight", new Vector3(0f, -0.2f, -2.2f), new Vector3(1.5f, 1.1f, 1.3f), HazardParts.Dark);
            cable = HazardParts.Box(boom, "Cable", Vector3.zero, Vector3.one, HazardParts.Dark).transform;

            hook = new GameObject("Hook").transform;
            hook.SetParent(boom, false);
            Transform model = HazardParts.InScene("Magnet_Hook", transform.position, 25f);
            if (model != null)
            {
                HazardParts.DropColliders(model);
                model.SetParent(hook, true);
                model.localPosition = Vector3.zero;
            }
            else
            {
                HazardParts.Box(hook, "Magnet", new Vector3(0f, 0.25f, 0f), new Vector3(1.6f, 0.5f, 1.6f), HazardParts.Steel);
                HazardParts.Box(hook, "Rim", new Vector3(0f, 0.04f, 0f), new Vector3(1.7f, 0.12f, 1.7f), HazardParts.Red);
                HazardParts.Box(hook, "Yoke", new Vector3(0f, 0.75f, 0f), new Vector3(0.4f, 0.6f, 0.4f), HazardParts.Dark);
            }

            FxAssets fx = FxAssets.Load();
            if (fx != null)
            {
                mark = HazardParts.Line(transform, "Drop Mark", fx.solid, 0.12f);
                mark.loop = true;
                mark.positionCount = 32;
                mark.enabled = false;
            }
            yaw = 200f;
            PlaceBoom(0f);
        }

        // Swings the load to the spot and drops it. onLanded runs when it lies on the ground.
        public bool Drop(Transform newLoad, Vector3 at, System.Action onLanded)
        {
            if (Busy)
                return false;
            Build();
            load = newLoad;
            target = at;
            done = onLanded;
            if (load != null)
            {
                load.SetParent(hook, true);
                load.localPosition = Vector3.down * 0.75f;
                load.localRotation = Quaternion.identity;
            }
            Swing(at, SwingSeconds);
            // a crate hangs, an empty magnet still marks the spot
            falling = false;
            if (mark != null)
            {
                mark.enabled = true;
                for (int i = 0; i < mark.positionCount; i++)
                {
                    float a = i * Mathf.PI * 2f / mark.positionCount;
                    mark.SetPosition(i, at + new Vector3(Mathf.Cos(a) * MarkRadius, 0.07f, Mathf.Sin(a) * MarkRadius));
                }
            }
            Audio.Sfx.Play("crane_groan", transform.position);
            return true;
        }

        void OnCube(Vector3 at)
        {
            if (boom != null && !Busy)
                Swing(at, 1.2f);
        }

        void Swing(Vector3 at, float seconds)
        {
            Vector3 d = at - transform.position;
            fromYaw = yaw;
            toYaw = yaw + Mathf.DeltaAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            fromReach = reach;
            toReach = Mathf.Clamp(new Vector2(d.x, d.z).magnitude, 3f, 11.8f);
            swingStart = Time.time;
            swingSeconds = seconds;
            swinging = true;
        }

        void Update()
        {
            if (swinging)
            {
                float k = Mathf.Clamp01((Time.time - swingStart) / swingSeconds);
                float eased = Mathf.SmoothStep(0f, 1f, k);
                yaw = Mathf.Lerp(fromYaw, toYaw, eased);
                reach = Mathf.Lerp(fromReach, toReach, eased);
                PlaceBoom(Mathf.Sin(k * Mathf.PI * 5f) * 0.35f * (1f - k));
                if (mark != null && mark.enabled)
                    Blink(k);
                if (k >= 1f)
                {
                    swinging = false;
                    if (done != null)
                        Release();
                }
            }
            else if (falling)
                Fall();
        }

        void Blink(float k)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(5f, 22f, k));
            block.SetColor(BaseColor, Color.Lerp(HazardParts.Yellow, new Color(1f, 0.25f, 0.08f), pulse));
            mark.SetPropertyBlock(block);
            mark.widthMultiplier = 0.1f + 0.1f * pulse;
        }

        void Release()
        {
            falling = true;
            fall = 0f;
            loadHeight = load != null ? load.position.y : HookHeight;
            if (load != null)
                load.SetParent(transform, true);
        }

        void Fall()
        {
            fall += Physics.gravity.y * Time.deltaTime;
            loadHeight = Mathf.Max(target.y, loadHeight + fall * Time.deltaTime);
            if (load != null)
                load.position = new Vector3(target.x, loadHeight, target.z);
            if (loadHeight > target.y)
                return;

            falling = false;
            if (mark != null)
                mark.enabled = false;
            // nobody ends up inside the crate: whoever stands there is shoved aside, unhurt
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !HazardMath.Inside(new Rect(target.x - 1.3f, target.z - 1.3f, 2.6f, 2.6f), 1.3f, body.transform.position))
                    continue;
                Vector3 away = body.transform.position - target;
                away.y = 0f;
                KnockbackReceiver.Throw(body.gameObject, (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back) * 9f);
            }
            CombatFx.DodgeStarted(target + Vector3.up * 0.1f, Vector3.forward);
            CombatFx.Shake(0.4f);
            Audio.Sfx.Play("crate_drop", target);
            NoiseBus.Emit(target, NoiseRadius);

            load = null;
            System.Action landed = done;
            done = null;
            landed?.Invoke();
        }

        void PlaceBoom(float sway)
        {
            boom.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float drop = BoomHeight - HookHeight;
            hook.localPosition = new Vector3(sway, -drop, reach);
            cable.localPosition = new Vector3(sway * 0.5f, -drop * 0.5f + 0.4f, reach);
            cable.localScale = new Vector3(0.09f, drop - 0.8f, 0.09f);
        }
    }
}
