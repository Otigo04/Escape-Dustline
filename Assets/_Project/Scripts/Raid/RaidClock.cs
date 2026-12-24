using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Calm: nothing happens. LastCall: the clock ran out, a dust storm closes in, every exit opens. Overtime: after the last
    // call the storm takes health (StormToll). Nobody comes because of the clock; the few who walk in on hard maps are RaidArrivals.
    // Only with RaidClockSettings.Reinforcements, which no map uses: from 60 % of the time a squad walks in now and then and
    // the patrols look for the player (Reinforcements), and in overtime heavy squads hunt him instead of the storm.
    public enum RaidPhase { Calm, Reinforcements, LastCall, Overtime }

    [System.Serializable]
    public sealed class RaidClockSettings
    {
        public float Minutes = 12f;
        // false: no wave ever, and nobody is alerted or sent after the player. The numbers of the waves below only count with it.
        public bool Reinforcements;
        // share of the time when reinforcements start
        public float ReinforceAt = 0.6f;
        // warning this many seconds before the time runs out
        public float WarnBefore = 120f;
        public float WaveEvery = 90f;
        public int WaveSize = 2;
        // the storm: last call lasts this long, then overtime
        public float LastCallSeconds = 60f;
        public float OvertimeEvery = 30f;
        public int OvertimeWaveSize = 3;
        // never more reinforcements alive at once than this
        public int MaxAlive = 8;

        public float Duration => Minutes * 60f;

        public RaidClockSettings Copy() => (RaidClockSettings)MemberwiseClone();
    }

    public enum RaidClockEventKind { Phase, Warning, Wave }

    public readonly struct RaidClockEvent
    {
        public readonly RaidClockEventKind Kind;
        public readonly RaidPhase Phase;
        public readonly int Count;

        public RaidClockEvent(RaidClockEventKind kind, RaidPhase phase, int count)
        {
            Kind = kind;
            Phase = phase;
            Count = count;
        }

        public override string ToString() => $"{Kind} {Phase} {Count}";
    }

    // The clock of one raid, as a pure class: Advance moves it on and tells what happens (phase changes, the warning,
    // waves of reinforcements). RaidEscalation drives it with the game time and does the spawning.
    public sealed class RaidClock
    {
        readonly RaidClockSettings settings;
        float nextWave = float.PositiveInfinity;
        bool warned;

        public RaidClock(RaidClockSettings clockSettings)
        {
            settings = clockSettings ?? new RaidClockSettings();
        }

        public RaidClockSettings Settings => settings;
        public float Elapsed { get; private set; }
        public RaidPhase Phase { get; private set; } = RaidPhase.Calm;
        public float Duration => settings.Duration;
        // seconds until the storm (0 once it is there)
        public float Remaining => Mathf.Max(0f, Duration - Elapsed);
        // seconds of the last call left (0 in overtime)
        public float LastCallRemaining => Mathf.Max(0f, Duration + settings.LastCallSeconds - Elapsed);
        public float Overtime => Mathf.Max(0f, Elapsed - Duration - settings.LastCallSeconds);
        // the storm opens every exit
        public bool ExitsForced => Phase >= RaidPhase.LastCall;

        public float ReinforceTime => Duration * Mathf.Clamp01(settings.ReinforceAt);
        public float OvertimeTime => Duration + settings.LastCallSeconds;

        public List<RaidClockEvent> Advance(float seconds)
        {
            var events = new List<RaidClockEvent>();
            Elapsed += Mathf.Max(0f, seconds);

            if (!warned && settings.WarnBefore > 0f && Elapsed >= Duration - settings.WarnBefore && Elapsed < Duration)
            {
                warned = true;
                events.Add(new RaidClockEvent(RaidClockEventKind.Warning, Phase, Mathf.CeilToInt(Remaining)));
            }

            RaidPhase target = PhaseAt(Elapsed);
            while (Phase < target)
            {
                Phase++;
                if (Phase == RaidPhase.Reinforcements && !settings.Reinforcements)
                    continue;
                events.Add(new RaidClockEvent(RaidClockEventKind.Phase, Phase, 0));
                if (!settings.Reinforcements)
                    continue;
                if (Phase == RaidPhase.Reinforcements)
                {
                    events.Add(new RaidClockEvent(RaidClockEventKind.Wave, Phase, settings.WaveSize));
                    nextWave = ReinforceTime + settings.WaveEvery;
                }
                else if (Phase == RaidPhase.Overtime)
                {
                    events.Add(new RaidClockEvent(RaidClockEventKind.Wave, Phase, settings.OvertimeWaveSize));
                    nextWave = OvertimeTime + settings.OvertimeEvery;
                }
            }

            // waves due since the last call of Advance (more than one if a frame was very long)
            while (Phase >= RaidPhase.Reinforcements && Elapsed >= nextWave)
            {
                bool overtime = Phase == RaidPhase.Overtime;
                events.Add(new RaidClockEvent(RaidClockEventKind.Wave, Phase, overtime ? settings.OvertimeWaveSize : settings.WaveSize));
                nextWave += Mathf.Max(1f, overtime ? settings.OvertimeEvery : settings.WaveEvery);
            }

            return events;
        }

        public RaidPhase PhaseAt(float elapsed)
        {
            if (elapsed >= OvertimeTime)
                return RaidPhase.Overtime;
            if (elapsed >= Duration)
                return RaidPhase.LastCall;
            return settings.Reinforcements && elapsed >= ReinforceTime ? RaidPhase.Reinforcements : RaidPhase.Calm;
        }

        // How many of a wave may come, with alive reinforcements still about.
        public int Allowed(int wanted, int alive) => !settings.Reinforcements ? 0 : Mathf.Clamp(settings.MaxAlive - alive, 0, Mathf.Max(0, wanted));

        // the storm takes health from here on (StormToll)
        public bool StormHurts => !settings.Reinforcements && Phase == RaidPhase.Overtime;

        // The HUD line: "11:42" counting down, then "STORM 0:42", then "+1:10".
        public string Display()
        {
            if (Phase == RaidPhase.Overtime)
                return "+" + ExitRules.Clock(Overtime);
            if (Phase == RaidPhase.LastCall)
                return "STORM " + ExitRules.Clock(LastCallRemaining);
            return ExitRules.Clock(Remaining);
        }
    }
}
