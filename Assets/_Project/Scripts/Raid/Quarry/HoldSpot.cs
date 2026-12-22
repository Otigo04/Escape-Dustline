using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // A place where the player stands for a moment to work something (a blasting box, the lever of the crusher): a ring on
    // the ground that fills up. One go per visit: step off before the next one.
    public sealed class HoldSpot
    {
        const float RingWidth = 0.09f, HintWithin = 5f;
        const int Points = 28;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly Transform owner;
        readonly Vector3 ground;
        readonly float radius, seconds;
        readonly string hint;
        readonly LineRenderer ring;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        float held;
        bool stepped, hinted;

        public float Progress => Mathf.Clamp01(held / seconds);

        public HoldSpot(Transform owner, Vector3 ground, float radius, float seconds, string hint)
        {
            this.owner = owner;
            this.ground = ground;
            this.radius = radius;
            this.seconds = seconds;
            this.hint = hint;
            FxAssets fx = FxAssets.Load();
            if (fx == null || fx.solid == null)
                return;
            ring = HazardParts.Line(owner, "Hold Ring", fx.solid, RingWidth);
            ring.loop = true;
            ring.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, ground + new Vector3(Mathf.Cos(a) * radius, 0.07f, Mathf.Sin(a) * radius));
            }
        }

        // True in the moment it is done. usable: it would do something now.
        public bool Tick(float dt, Health player, bool usable)
        {
            Vector3 d = player.transform.position - ground;
            d.y = 0f;
            bool level = !player.IsDead && World.Storeys.Same(QuarryModels.Feet(player), ground.y);
            bool on = level && d.sqrMagnitude < radius * radius;
            if (level && usable && !hinted && d.sqrMagnitude < HintWithin * HintWithin)
            {
                hinted = true;
                BarkBubbles.Show(owner, 1.8f, hint, QuarryModels.Amber, true);
            }
            if (!on)
                stepped = false;
            bool works = on && usable && !stepped && (!player.TryGetComponent(out PlayerController controller) || controller.InputEnabled);
            // a short step aside does not lose all of it
            held = works ? held + dt : Mathf.MoveTowards(held, 0f, dt * 2f);
            bool done = works && held >= seconds;
            if (done)
            {
                held = 0f;
                stepped = true;
            }
            if (ring != null)
            {
                ring.enabled = usable;
                if (usable)
                {
                    block.SetColor(BaseColor, Color.Lerp(QuarryModels.Amber, Color.white, Progress));
                    ring.SetPropertyBlock(block);
                    ring.widthMultiplier = RingWidth + 0.14f * Progress;
                }
            }
            return done;
        }
    }
}
