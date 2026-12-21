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

        public static void Emit(Vector3 position, float radius, float time)
        {
            noises.RemoveAll(n => n.Time < time - KeepSeconds);
            noises.Add(new Noise(position, radius, time));
        }

        // The latest noise after `since` that reaches the listener.
        public static bool Heard(Vector3 listener, float since, out Vector3 position)
        {
            for (int i = noises.Count - 1; i >= 0; i--)
            {
                Noise n = noises[i];
                if (n.Time <= since)
                    break;
                Vector3 d = n.Position - listener;
                d.y = 0f;
                float radius = Storeys.Same(n.Position, listener) ? n.Radius : n.Radius * OtherStorey;
                if (d.sqrMagnitude <= radius * radius)
                {
                    position = n.Position;
                    return true;
                }
            }

            position = default;
            return false;
        }

        public static void Clear() => noises.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => noises.Clear();
    }
}
