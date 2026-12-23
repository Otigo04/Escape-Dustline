using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // A desk that stamps the exit visa: stand before it for two seconds. One of the three is enough for the Border House.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VisaDesk : MonoBehaviour
    {
        const float HoldSeconds = 2f, HoldRadius = 1.35f, Before = 1.45f, StampLift = 0.35f, StampSeconds = 0.09f;

        static readonly List<VisaDesk> all = new List<VisaDesk>();

        // Has the player an exit visa in this raid?
        public static bool Granted { get; private set; }
        public static event Action GrantedChanged;
        public static IReadOnlyList<VisaDesk> All => all;

        HoldSpot spot;
        Transform stamp;
        Vector3 stampRest;
        float stamped = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            all.Clear();
            Granted = false;
            GrantedChanged = null;
        }

        // A new raid begins without one.
        public static void Forget()
        {
            if (!Granted)
                return;
            Granted = false;
            GrantedChanged?.Invoke();
        }

        // As if somebody had stamped it.
        public static void Grant()
        {
            if (Granted)
                return;
            Granted = true;
            GrantedChanged?.Invoke();
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        public static VisaDesk Create(Transform parent, Vector3 at, RoofThings things)
        {
            Transform root = QuarryModels.Empty("Visa Desk", parent, at);
            var made = root.gameObject.AddComponent<VisaDesk>();
            made.Build(at, things);
            return made;
        }

        void Build(Vector3 at, RoofThings things)
        {
            Transform model = CheckpointModels.Make(CheckpointContent.VisaDesk, transform, at, 0f);
            stamp = model != null ? HazardParts.Find(model, "Anim_Stamp") : null;
            if (model == null)
            {
                HazardParts.Box(transform, "Desk", new Vector3(0f, 0.45f, 0f), new Vector3(1.7f, 0.9f, 0.75f), CheckpointModels.Petrol);
                HazardParts.Box(transform, "Paper", new Vector3(0f, 0.91f, -0.1f), new Vector3(0.45f, 0.02f, 0.3f), Color.white);
                stamp = QuarryModels.Empty("Anim_Stamp", transform, at + new Vector3(0f, 1.15f, -0.1f));
                HazardParts.Box(stamp, "Handle", new Vector3(0f, 0.08f, 0f), new Vector3(0.09f, 0.2f, 0.09f), QuarryModels.Rust);
                HazardParts.Box(stamp, "Foot", new Vector3(0f, -0.04f, 0f), new Vector3(0.24f, 0.07f, 0.16f), HazardParts.Dark);
            }
            if (stamp != null)
                stampRest = stamp.localPosition;
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.42f, -0.1f);
            box.size = new Vector3(2.3f, 0.85f, 0.95f);
            QuarryModels.Block(transform, box.center, box.size);
            // where one stands: before it, or wherever the furniture leaves room
            Vector3 front = at + Vector3.back * Before;
            if (QuarryModels.Stand(front, 1.2f, out Vector3 free))
                front = free;
            front.y = at.y;
            spot = new HoldSpot(transform, front, HoldRadius, HoldSeconds, "STAMP YOUR VISA");
            things.Add(transform);
        }

        public void Tick(float dt, Health player)
        {
            if (spot.Tick(dt, player, !Granted))
                Stamp();
            if (stamp == null)
                return;
            if (stamped >= 0f)
                stamped = stamped + dt > StampSeconds ? -1f : stamped + dt;
            // rises while he waits, then comes down hard
            float fallen = stamped / StampSeconds, y = StampLift * (stamped >= 0f ? 1f - fallen * fallen : spot.Progress);
            stamp.localPosition = stampRest + Vector3.up * y;
        }

        void Stamp()
        {
            stamped = 0f;
            Vector3 at = transform.position + Vector3.up;
            BorderSounds.Play(BorderSounds.Stamp, at, 0.9f, 1.5f);
            CombatFx.Shake(0.35f, 0.02f);
            CombatFx.HitStop(0.05f);
            CombatFx.LootRevealed(at, CheckpointModels.Green, 3);
            Grant();
            BarkBubbles.Show(transform, 2.1f, "APPROVED", CheckpointModels.Green, true);
            RaidEscalation.Announce("EXIT VISA GRANTED. THE BORDER HOUSE IS OPEN FOR YOU");
        }
    }
}
