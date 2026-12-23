using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Raid
{
    // The beat of the town clock, from the seconds of the raid alone.
    public static class BellTimes
    {
        public static int Strikes(float seconds) =>
            seconds < OldTownPlan.FirstBell ? 0 : 1 + Mathf.FloorToInt((seconds - OldTownPlan.FirstBell) / OldTownPlan.BellEvery);

        // since the last stroke, infinite before the first one
        public static float Since(float seconds) =>
            seconds < OldTownPlan.FirstBell ? float.PositiveInfinity : Mathf.Repeat(seconds - OldTownPlan.FirstBell, OldTownPlan.BellEvery);

        public static float NextIn(float seconds) =>
            seconds < OldTownPlan.FirstBell ? OldTownPlan.FirstBell - seconds : OldTownPlan.BellEvery - Since(seconds);

        public static bool Ringing(float seconds) => Since(seconds) < OldTownPlan.BellSeconds;

        // The hands, in degrees after twelve: the long one points up at every stroke, the short one goes on by an hour.
        // It is a little before four when the raid begins.
        const float StartHour = 3f;

        public static float Minute(float seconds)
        {
            float every = seconds < OldTownPlan.FirstBell ? OldTownPlan.FirstBell : OldTownPlan.BellEvery;
            return 360f * (1f - NextIn(seconds) / every);
        }

        public static float Hour(float seconds) => Mathf.Repeat((StartHour + Strikes(seconds) + Minute(seconds) / 360f) * 30f, 360f);
    }

    // The clock of the town hall. When it strikes, nobody hears a shot for a while (NoiseBus.Mute), the pigeons fly up and
    // the next hour door opens. It never calls anybody. Lives with OldTownPaths, so only on this map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class TownClock : MonoBehaviour
    {
        const float ChimeEvery = 2.3f;

        static TownClock current;
        // null on every other map
        public static TownClock Current => current;

        // how often it has struck in this raid
        public int Strikes { get; private set; }
        // drowns every noise right now
        public bool Ringing { get; private set; }
        // until the next stroke
        public float NextIn { get; private set; } = OldTownPlan.FirstBell;
        // since the last one, infinite before the first
        public float Since { get; private set; } = float.PositiveInfinity;
        // of the silence that is left
        public float RingLeft => Ringing ? OldTownPlan.BellSeconds - Since : 0f;
        // with the number of the stroke, from 1 on
        public event System.Action<int> Struck;

        readonly List<Transform> minutes = new List<Transform>(), hours = new List<Transform>();
        readonly List<Quaternion> minuteRest = new List<Quaternion>(), hourRest = new List<Quaternion>();
        Transform tower;
        // the clock runs ahead of the raid (StrikeNow)
        float ahead, nextChime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        void Awake() => current = this;

        void OnDestroy()
        {
            if (current == this)
                current = null;
        }

        void Start()
        {
            var found = new List<Transform>();
            ForestModels.InScene("Town_ClockTower", OldTownPlan.ClockTower, 12f, found);
            if (found.Count == 0)
                return;
            tower = found[0];
            QuarryModels.Parts(tower, "Anim_HandMinute", minutes);
            QuarryModels.Parts(tower, "Anim_HandHour", hours);
            foreach (Transform hand in minutes)
                minuteRest.Add(hand.localRotation);
            foreach (Transform hand in hours)
                hourRest.Add(hand.localRotation);
        }

        // Strikes at once (cheats, tests). The strokes after it come in the usual distance.
        public void StrikeNow() => ahead += NextIn;

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || manager.State != RaidState.Running || manager.TutorialRun)
            {
                Ringing = false;
                return;
            }
            Set(RaidEscalation.Elapsed + ahead);
            if (Ringing && Time.time >= nextChime)
                Chime(manager.Player);
        }

        void Set(float seconds)
        {
            int before = Strikes;
            Since = BellTimes.Since(seconds);
            NextIn = BellTimes.NextIn(seconds);
            Ringing = BellTimes.Ringing(seconds);
            Strikes = Mathf.Max(before, BellTimes.Strikes(seconds));
            Turn(minutes, minuteRest, BellTimes.Minute(seconds));
            Turn(hours, hourRest, BellTimes.Hour(seconds));
            if (Strikes == before)
                return;
            // a cheat may skip some of them: those are counted, but not heard
            if (Ringing)
            {
                NoiseBus.Mute(OldTownPlan.BellSeconds - Since);
                nextChime = 0f;
            }
            for (int i = before + 1; i <= Strikes; i++)
                Struck?.Invoke(i);
        }

        void Chime(Health player)
        {
            nextChime = Time.time + ChimeEvery;
            // everywhere in the town, and through the ground
            bool below = player != null && OldTownPlan.InTunnel(player.transform.position);
            OldTownPathSounds.PlayFlat(OldTownPathSounds.Bell, below ? 0.35f : 1f, 0.55f);
            if (!below)
                CombatFx.Shake(0.12f);
        }

        // Clockwise for whoever looks at the face: the plain name is the southern one, the others end in _W, _N and _E.
        static Vector3 Axis(string hand) =>
            hand.EndsWith("_W") ? Vector3.left : hand.EndsWith("_N") ? Vector3.forward : hand.EndsWith("_E") ? Vector3.right : Vector3.back;

        // A hand that has fallen off (FallingHand) no longer belongs to the tower.
        void Turn(List<Transform> hands, List<Quaternion> rest, float degrees)
        {
            for (int i = 0; i < hands.Count; i++)
                if (hands[i] != null && hands[i].IsChildOf(tower))
                    hands[i].localRotation = rest[i] * Quaternion.AngleAxis(degrees, Axis(hands[i].name));
        }
    }
}
