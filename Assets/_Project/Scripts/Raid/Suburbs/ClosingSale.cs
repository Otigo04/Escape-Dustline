using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Raid
{
    // The store room behind the supermarket: a shutter that is down all raid and opens once, for sixty seconds. What is not
    // sold by then stays in there for good.
    public sealed class ClosingSale : PlaceEvent
    {
        public const float Seconds = 60f, RollSeconds = 2.5f, Noise = 16f;
        public const float Width = 2.4f, Depth = 1.6f, Height = 2.3f, Wall = 0.12f;
        // the strongholds and camps of this raid stand by then
        const float BuildAfter = 1.5f, SpeakEvery = 14f, PlayerAway = 9f;
        static readonly string[] calls = { "EVERYTHING MUST GO", "ONE CRATE PER CUSTOMER", "NO REFUNDS. NO STAFF", "LAST CHANCE" };
        static readonly Color sheet = new Color(0.42f, 0.45f, 0.47f), sign = new Color(0.86f, 0.68f, 0.2f);
        static readonly Collider[] hits = new Collider[8];

        Transform room, shutter;
        BoxCollider gate;
        LootContainer box;
        float t, wait, nextCall, nextPush;
        int call;
        bool used, taken, closing;

        public ClosingSale(PlaceDirector director) : base(director) { }

        public override Vector3 Place => SuburbsEventPlan.Store;
        public override Vector3 Beside => SuburbsEventPlan.Store + new Vector3(-2.2f, 0f, -1.4f);
        public override bool Possible => !taken;
        public override string Hud => Line("CLOSING SALE ", Seconds - t);
        public override bool HudAlarm => Seconds - t < 10f;

        public override bool Begin(Health player)
        {
            if (used || room == null || Flat(player.transform.position, SuburbsEventPlan.Store) < 2f)
                return false;
            box = on.Crate(room.TransformPoint(new Vector3(0f, 0f, -0.05f)), room.eulerAngles.y);
            if (box == null)
                return false;
            used = Running = true;
            t = 0f;
            nextCall = 4f;
            nextPush = 0f;
            closing = false;
            gate.enabled = false;
            Audio.Sfx.Play("gate_roll", SuburbsEventPlan.Store + Vector3.up);
            Audio.Sfx.PlayFlat("shift_whistle", 0.35f, 1.3f);
            NoiseBus.Emit(SuburbsEventPlan.Store, Noise);
            return true;
        }

        void Build()
        {
            var half = new Vector3(Depth * 0.5f, 0.8f, Width * 0.5f);
            taken = Physics.OverlapBoxNonAlloc(SuburbsEventPlan.Store + Vector3.up * 1.2f, half, hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore) > 0;
            if (taken)
                return;
            // its front (z) looks west, where the camera sees it
            room = QuarryModels.Empty("Store Room", on.transform, SuburbsEventPlan.Store, 270f);
            Side("Back", new Vector3(0f, Height * 0.5f, -Depth * 0.5f), new Vector3(Width, Height, Wall));
            Side("Left", new Vector3(-Width * 0.5f, Height * 0.5f, 0f), new Vector3(Wall, Height, Depth));
            Side("Right", new Vector3(Width * 0.5f, Height * 0.5f, 0f), new Vector3(Wall, Height, Depth));
            HazardParts.Box(room, "Roof", new Vector3(0f, Height, 0f), new Vector3(Width + 0.2f, Wall, Depth + 0.2f), HazardParts.Steel);
            HazardParts.Box(room, "Sign", new Vector3(0f, Height + 0.32f, Depth * 0.5f), new Vector3(1.9f, 0.5f, 0.08f), sign);
            shutter = HazardParts.Box(room, "Shutter", Vector3.zero, new Vector3(Width - Wall, Height, 0.07f), sheet).transform;
            gate = room.gameObject.AddComponent<BoxCollider>();
            gate.center = new Vector3(0f, Height * 0.5f, Depth * 0.5f);
            gate.size = new Vector3(Width, Height, 0.12f);
            QuarryModels.Block(room, new Vector3(0f, Height * 0.5f, 0f), new Vector3(Width, Height, Depth));
            Roll(0f);
        }

        void Side(string name, Vector3 at, Vector3 size) => HazardParts.Box(room, name, at, size, HazardParts.Steel).gameObject.AddComponent<BoxCollider>();

        // 0 down, 1 rolled up under the roof
        void Roll(float open)
        {
            float left = Mathf.Lerp(Height, 0.18f, open);
            shutter.localScale = new Vector3(Width - Wall, left, 0.07f);
            shutter.localPosition = new Vector3(0f, Height - left * 0.5f, Depth * 0.5f);
        }

        public static float OpenAt(float t) => Mathf.Clamp01(t / RollSeconds) * Mathf.Clamp01((Seconds - t) / RollSeconds);

        public override void Tick(float dt, Health player)
        {
            if (room == null && !taken)
            {
                wait += dt;
                // not before his eyes
                if (wait >= BuildAfter && Flat(player.transform.position, SuburbsEventPlan.Store) > PlayerAway)
                    Build();
                return;
            }
            if (!Running)
                return;
            t += dt;
            Roll(OpenAt(t));
            if (!closing && t >= Seconds - RollSeconds)
            {
                closing = true;
                Audio.Sfx.Play("gate_roll", SuburbsEventPlan.Store + Vector3.up);
            }
            if (t >= nextCall && t < Seconds - 4f)
            {
                nextCall = t + SpeakEvery;
                BarkBubbles.Show(room, Height + 0.9f, calls[call++ % calls.Length], QuarryModels.Amber, false);
                Audio.Sfx.Play("gondola_bell", SuburbsEventPlan.Store, 0.7f, 1.4f);
            }
            if (t < Seconds)
                return;
            // nobody is locked in: he is pushed out first, and only then it shuts
            if (Inside(room.InverseTransformPoint(player.transform.position)))
            {
                if (t >= nextPush)
                {
                    nextPush = t + 0.3f;
                    KnockbackReceiver.Throw(player.gameObject, room.forward * 8f);
                }
                return;
            }
            Shut();
            Running = false;
        }

        // in the room or under the shutter, as the room sees it
        public static bool Inside(Vector3 at) => Mathf.Abs(at.x) < Width * 0.5f + 0.1f && at.z > -Depth * 0.5f && at.z < Depth * 0.5f + 0.5f;

        void Shut()
        {
            Roll(0f);
            gate.enabled = true;
            // behind the shutter nobody sees it go
            if (box != null)
                Object.Destroy(box.gameObject);
        }
    }
}
