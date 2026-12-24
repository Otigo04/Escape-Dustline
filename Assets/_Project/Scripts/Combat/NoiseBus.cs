using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // Shots and explosions are noise. Enemies of a squad that hear one go and look (Enemies.SquadBrain). Noises are kept for two
    // seconds; a listener asks for the latest noise since its last check that reaches it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class NoiseBus
    {
        public const float PlayerShot = 22f;
        public const float EnemyShot = 14f;
        public const float Explosion = 28f;
        const float KeepSeconds = 2f;
        // through a floor a noise carries half as far
        const float OtherStorey = 0.5f;

        readonly struct Noise
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public readonly float Time;

            public Noise(Vector3 position, float radius, float time)
            {
                Position = position;
                Radius = radius;
                Time = time;
            }
        }

        static readonly List<Noise> noises = new List<Noise>();

        public static void Emit(Vector3 position, float radius) => Emit(position, radius, Time.time);

        // Something louder than everything: while it lasts, no noise counts at all (the town clock of Old Tungelheim), or none
        // from around a place (the music of its theatre). Noises from before are still heard.
        readonly struct Hush
        {
            public readonly Vector3 At;
            // flat, on every storey; infinite = everywhere
            public readonly float Radius, Until;

            public Hush(Vector3 at, float radius, float until)
            {
                At = at;
                Radius = radius;
                Until = until;
            }
        }

        static readonly List<Hush> hushes = new List<Hush>();
        // no noise crosses this line of z (the town and its tunnel); below every map = there is none
        static float splitZ = float.NegativeInfinity;

        public static void Mute(float seconds) => MuteAround(Vector3.zero, float.PositiveInfinity, seconds, Time.time);

        public static void MuteAround(Vector3 at, float radius, float seconds) => MuteAround(at, radius, seconds, Time.time);

        public static void MuteAround(Vector3 at, float radius, float seconds, float time)
        {
            hushes.RemoveAll(h => h.Until <= time);
            if (seconds > 0f)
                hushes.Add(new Hush(at, radius, time + seconds));
        }

        // Would a noise from here be drowned right now?
        public static bool IsMuted(Vector3 position, float time)
        {
            for (int i = 0; i < hushes.Count; i++)
            {
                Hush h = hushes[i];
                float dx = position.x - h.At.x, dz = position.z - h.At.z;
                if (time < h.Until && (float.IsPositiveInfinity(h.Radius) || dx * dx + dz * dz <= h.Radius * h.Radius))
                    return true;
            }
            return false;
        }

        public static void Split(float z) => splitZ = z;

        public static void Emit(Vector3 position, float radius, float time)
        {
            if (hushes.Count > 0 && IsMuted(position, time))
                return;
            noises.RemoveAll(n => n.Time < time - KeepSeconds);
            noises.Add(new Noise(position, radius, time));
        }

        // The latest noise after `since` that reaches the listener. hearing: a share of the distance, for ears behind walls.
        public static bool Heard(Vector3 listener, float since, out Vector3 position, float hearing = 1f)
        {
            for (int i = noises.Count - 1; i >= 0; i--)
            {
                Noise n = noises[i];
                if (n.Time <= since)
                    break;
                if (n.Position.z < splitZ != listener.z < splitZ)
                    continue;
                Vector3 d = n.Position - listener;
                d.y = 0f;
                float radius = hearing * (Storeys.Same(n.Position, listener) ? n.Radius : n.Radius * OtherStorey);
                if (d.sqrMagnitude <= radius * radius)
                {
                    position = n.Position;
                    return true;
                }
            }

            position = default;
            return false;
        }

        // Forgets the noises, whatever drowns them, and the line between town and tunnel.
        public static void Clear()
        {
            noises.Clear();
            hushes.Clear();
            splitZ = float.NegativeInfinity;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();
    }
}
