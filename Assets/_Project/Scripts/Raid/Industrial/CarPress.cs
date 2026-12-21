using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The car press. Stands still until the player steps on the lever plate next to it for a moment; then it slams down
    // four times, each blow announced by the horn and a blinking frame, and stops again. Made for luring enemies in: what
    // it kills counts as the player's.
    [RequireComponent(typeof(HazardZone))]
    public sealed class CarPress : MonoBehaviour
    {
        public const int Strokes = 4;
        const float HoldSeconds = 0.7f;
        const float LeverRadius = 1.1f;
        const float Rest = 3f, Down = 0.35f;

        // the model of the plate; without it a plain slab
        [SerializeField] Transform plate;

        HazardZone zone;
        LineRenderer lever;
        Transform handle;
        Vector3 leverAt;
        float held;
        int strokesLeft;
        float nextStroke;
        float height = Rest;
        float holdDown;
        bool stepped;
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        readonly List<Health> hit = new List<Health>(8);

        public bool Running => strokesLeft > 0;
        public Vector3 Lever => leverAt;

        public void Setup(IndustrialLayout.Hazard data) => GetComponent<HazardZone>().Setup(data);

        void Start()
        {
            zone = GetComponent<HazardZone>();
            zone.PhaseChanged += OnPhase;
            Rect area = zone.Area;
            // in the corner by the lane, outside the plate
            leverAt = new Vector3(area.xMax + 1.1f, zone.GroundY, area.yMin - 1f);

            if (plate == null)
                plate = HazardParts.InScene("Press_Plate", transform.position, 12f);
            if (plate != null)
            {
                HazardParts.DropColliders(plate);
                plate.SetParent(transform, true);
            }
            else
            {
                plate = new GameObject("Press_Plate").transform;
                plate.SetParent(transform, false);
                HazardParts.Box(plate, "Slab", new Vector3(0f, 0.3f, 0f), new Vector3(area.width - 0.4f, 0.6f, area.height - 0.2f), HazardParts.Steel);
                HazardParts.Box(plate, "Edge", new Vector3(0f, 0.12f, -area.height * 0.5f + 0.08f), new Vector3(area.width - 0.4f, 0.22f, 0.06f), HazardParts.Yellow);
            }

            var post = new GameObject("Press Lever").transform;
            post.SetParent(transform, false);
            post.position = leverAt + new Vector3(0.75f, 0f, 0f);
            HazardParts.Box(post, "Box", new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 0.4f), HazardParts.Yellow);
            handle = HazardParts.Box(post, "Handle", new Vector3(0f, 1.15f, 0f), new Vector3(0.09f, 0.6f, 0.09f), HazardParts.Red).transform;

            FxAssets fx = FxAssets.Load();
            block = new MaterialPropertyBlock();
            if (fx != null)
            {
                lever = HazardParts.Line(transform, "Lever Ring", fx.solid, 0.1f);
                lever.loop = true;
                lever.positionCount = 28;
                for (int i = 0; i < 28; i++)
                {
                    float a = i * Mathf.PI * 2f / 28f;
                    lever.SetPosition(i, leverAt + new Vector3(Mathf.Cos(a) * LeverRadius, 0.06f, Mathf.Sin(a) * LeverRadius));
                }
            }
            PlacePlate();
        }

        void OnDestroy()
        {
            if (zone != null)
                zone.PhaseChanged -= OnPhase;
        }

        // Starts the press as if somebody had pulled the lever.
        public void Pull(bool byPlayer)
        {
            if (Running)
                return;
            zone.CreditsPlayer = byPlayer;
            strokesLeft = Strokes;
            nextStroke = Time.time;
            Audio.Sfx.Play("press_lever", leverAt);
            BarkBubbles.Show(transform, 2.2f, "PRESS RUNNING", HazardParts.Yellow, true);
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running)
                return;

            TickLever(manager.Player);
            if (Running && Time.time >= nextStroke && zone.Phase == HazardPhase.Idle)
            {
                strokesLeft--;
                nextStroke = Time.time + zone.Spec.Period;
                zone.Trigger(zone.Spec.Warn, zone.Spec.On);
            }
            if (zone.Hot)
                Crush();

            // down in a blink, a moment on the ground, slowly up again
            if (zone.Hot)
                holdDown = Time.time + 0.45f;
            float target = Time.time < holdDown ? Down : Rest;
            if (!Mathf.Approximately(height, target))
            {
                height = Mathf.MoveTowards(height, target, Time.deltaTime * (target < height ? 30f : 1.7f));
                PlacePlate();
            }
        }

        void TickLever(Health player)
        {
            if (player == null || player.IsDead || !zone.Near)
            {
                held = 0f;
                return;
            }

            Vector3 d = player.transform.position - leverAt;
            d.y = 0f;
            bool on = d.sqrMagnitude < LeverRadius * LeverRadius && World.Storeys.Same(zone.GroundY + 1.1f, player.transform.position.y);
            // one pull per visit: step off before the next one
            if (!on)
                stepped = false;
            held = on && !stepped && !Running ? held + Time.deltaTime : 0f;
            if (held >= HoldSeconds)
            {
                held = 0f;
                stepped = true;
                Pull(true);
            }

            float pull = Mathf.Clamp01(held / HoldSeconds);
            handle.localRotation = Quaternion.Euler(0f, 0f, Running ? -55f : Mathf.Lerp(25f, -55f, pull));
            if (lever != null)
            {
                block.SetColor(BaseColor, Running ? HazardParts.Red : Color.Lerp(HazardParts.Yellow, Color.white, pull));
                lever.SetPropertyBlock(block);
                lever.widthMultiplier = 0.08f + 0.14f * pull;
            }
        }

        void OnPhase(HazardPhase phase)
        {
            hit.Clear();
            if (phase != HazardPhase.Hot)
                return;
            NoiseBus.Emit(transform.position, NoiseBus.Explosion);
            if (!zone.Near)
                return;
            CombatFx.Shake(0.35f);
            CombatFx.DodgeStarted(transform.position, Vector3.forward);
        }

        void Crush()
        {
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || hit.Contains(body) || !zone.Contains(body.transform.position))
                    continue;
                if (!zone.Strike(body, zone.Spec.Blow))
                    continue;
                hit.Add(body);
                // out at the open side, not under the plate
                KnockbackReceiver.Throw(body.gameObject, Vector3.back * 12f);
            }
        }

        void PlacePlate() => plate.position = new Vector3(zone.Area.center.x, zone.GroundY + height, zone.Area.center.y);
    }
}
