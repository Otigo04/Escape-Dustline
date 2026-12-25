using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The way out. The player has to stand inside for a while (ExitRules.Hold), leaving resets the progress.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ExtractionZone : MonoBehaviour
    {
        [SerializeField, Min(0.5f)] float radius = 2.5f;
        [SerializeField] Transform visual;
        // how this exit works (ExitRules); set by the map builders, Always on the old maps
        [SerializeField] ExitRule rule = ExitRule.Always;
        [SerializeField, Min(0f)] float opensAfter;
        // the name on the minimap; empty = taken from the object name
        [SerializeField] string displayName = "";

        float heldFor;
        // raid time before which it stays shut, because the raid started close by (RaidSpawns)
        float heldBackUntil;
        float nextNoise;

        // Closed for now, for example until the tutorial is through.
        public bool Locked { get; set; }
        // The exit of the tutorial: a short hold.
        public bool Teaches { get; set; }

        public float Radius => radius;
        public ExitRule Rule => rule;
        public string DisplayName => displayName;
        // The skill tree (Escape artist) makes it a little shorter.
        public float HoldSeconds => Teaches ? ExitRules.TutorialHold : ExitRules.HoldSeconds(rule, RaidEscalation.ExitsForced,
            Save.GameSession.Current != null ? Save.GameSession.Current.Tree.ExtractionMultiplier : 1f);
        // Open now: not locked (tutorial) and past its time, or the storm opened every exit.
        public bool IsOpen => !Locked && ExitRules.IsOpen(rule, opensAfter, RaidEscalation.Elapsed, RaidEscalation.ExitsForced, heldBackUntil, Done);
        // "opens in 2:13", "call-in, loud", "train in 1:40", "leaves in 0:31", "1 blast to go", "1 bell to go", "needs exit visa",
        // "light the lighthouse" or empty
        public string Status => Locked ? "closed" : ExitRules.Status(rule, opensAfter, RaidEscalation.Elapsed, RaidEscalation.ExitsForced, heldBackUntil, Done);
        // what the rule counts: strikes of the clock in Old Tungelheim, ways blasted free in Kestrel Quarry, a visa at
        // Checkpoint Zero, the burning lamp in Rust Harbor, 0 on every other map
        int Done => rule == ExitRule.TwoBells ? TownClock.Current != null ? TownClock.Current.Strikes : 0
            : rule == ExitRule.Visa ? VisaDesk.Granted ? 1 : 0
            : rule == ExitRule.Lamp ? LighthouseLamp.Lit ? 1 : 0
            : QuarryBlasts.Current != null ? QuarryBlasts.Current.Opened : 0;

        public void Configure(ExitRule exitRule, float openAfterSeconds, string name)
        {
            rule = exitRule;
            opensAfter = openAfterSeconds;
            displayName = name ?? "";
        }

        public void HoldBack(float untilSeconds) => heldBackUntil = untilSeconds;

        public bool PlayerInside { get; private set; }

        // The player holds a loud exit right now: the enemies hear it (IsLoud), and so does he (ExitSiren, MusicPlayer).
        public bool IsSignalling { get; private set; }
        static ExtractionZone signalling;
        public static bool AnySignalling => signalling != null && signalling.isActiveAndEnabled && signalling.IsSignalling;
        Audio.ExitSiren siren;

        // 0 to 1, how far the extraction has come.
        public float Progress01 => Mathf.Clamp01(heldFor / HoldSeconds);

        void Awake() => ApplyVisualScale();

        void OnValidate() => ApplyVisualScale();

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running || manager.Player == null || manager.Player.IsDead || Locked)
            {
                PlayerInside = IsSignalling = false;
                heldFor = 0f;
                return;
            }

            Vector3 offset = manager.Player.transform.position - transform.position;
            offset.y = 0f;
            PlayerInside = offset.sqrMagnitude <= radius * radius && Storeys.Same(transform.position.y, Storeys.Feet(manager.Player.transform));

            if (!PlayerInside || !IsOpen)
            {
                IsSignalling = false;
                heldFor = 0f;
                return;
            }

            // a call-in is loud: whoever is near comes to have a look
            Signal(ExitRules.IsLoud(rule, RaidEscalation.ExitsForced));
            if (IsSignalling && Time.time >= nextNoise)
            {
                nextNoise = Time.time + ExitRules.CallInNoiseEvery;
                Combat.NoiseBus.Emit(transform.position, ExitRules.CallInNoiseRadius);
            }

            heldFor += Time.deltaTime;
            if (heldFor >= HoldSeconds)
            {
                heldFor = HoldSeconds;
                manager.Extract();
            }
        }

        void Signal(bool loud)
        {
            IsSignalling = loud;
            if (!loud)
                return;
            signalling = this;
            if (siren == null)
                siren = Audio.ExitSiren.On(this);
        }

        void ApplyVisualScale()
        {
            if (visual != null)
                visual.localScale = new Vector3(radius * 2f, visual.localScale.y, radius * 2f);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
