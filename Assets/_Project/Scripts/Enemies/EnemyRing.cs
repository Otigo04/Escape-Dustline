using System.Collections.Generic;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // Who comes from where: everybody fighting the player gets an own direction around him, so a group closes in from all
    // sides instead of queueing in one file. Some of them push: they come closer than they like for a few seconds, then
    // others take over. RangedEnemy reads its Slot.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyRing
    {
        public struct Slot
        {
            // direction from the player, degrees
            public float Angle;
            public bool Push;
        }

        const float EverySeconds = 0.5f;
        public const float PushSeconds = 3.5f;
        public const float Reach = 28f;
        const float MaxGap = 55f;

        static readonly Dictionary<RangedEnemy, Slot> slots = new Dictionary<RangedEnemy, Slot>();
        static readonly List<RangedEnemy> around = new List<RangedEnemy>();
        static readonly List<float> angles = new List<float>();
        static readonly List<bool> held = new List<bool>();
        static float next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            slots.Clear();
            around.Clear();
            next = 0f;
        }

        public static bool Find(RangedEnemy enemy, out Slot slot)
        {
            if (Time.time >= next || Time.time < next - EverySeconds * 2f)
            {
                next = Time.time + EverySeconds;
                Assign(Time.time);
            }
            return slots.TryGetValue(enemy, out slot);
        }

        static void Assign(float time)
        {
            slots.Clear();
            around.Clear();
            angles.Clear();
            held.Clear();
            foreach (RangedEnemy enemy in RangedEnemy.Active)
            {
                if (!enemy.IsEngaged || !enemy.TargetIsPlayer || enemy.Target == null || enemy.Health.IsDead || enemy.Definition == null)
                    continue;
                Vector3 from = enemy.transform.position - enemy.Target.transform.position;
                from.y = 0f;
                if (from.sqrMagnitude > Reach * Reach || !Storeys.SameFeet(enemy.transform, enemy.Target.transform))
                    continue;
                around.Add(enemy);
                angles.Add(Mathf.Atan2(from.x, from.z) * Mathf.Rad2Deg);
                // a boss walks his own way, the others arrange themselves around him
                held.Add(enemy.Definition.Rank == EnemyRank.Boss);
            }

            Spread(angles, held, Mathf.Min(MaxGap, 330f / Mathf.Max(1, around.Count)));
            int pushers = Pushers(around.Count);
            int turn = Mathf.FloorToInt(time / PushSeconds);
            for (int i = 0; i < around.Count; i++)
                slots[around[i]] = new Slot { Angle = angles[i], Push = held[i] || (i + turn) % around.Count < pushers };
        }

        // Of this many, how many push at a time: a lone enemy half of the time is no use to anybody, so never; else every third.
        public static int Pushers(int count) => count < 2 ? 0 : (count + 2) / 3;

        // Moves the directions apart until each has `gap` degrees to the next one. Each goes as little as possible and nobody
        // changes places; the held ones stay where they are.
        public static void Spread(List<float> directions, List<bool> held, float gap)
        {
            int count = directions.Count;
            if (count < 2)
                return;
            var order = new int[count];
            for (int i = 0; i < count; i++)
            {
                order[i] = i;
                directions[i] = Mathf.Repeat(directions[i], 360f);
            }
            System.Array.Sort(order, (a, b) => directions[a] != directions[b] ? directions[a].CompareTo(directions[b]) : a.CompareTo(b));
            for (int round = 0; round < 24; round++)
            {
                bool moved = false;
                for (int k = 0; k < count; k++)
                {
                    int a = order[k], b = order[(k + 1) % count];
                    float apart = directions[b] - directions[a] + (k == count - 1 ? 360f : 0f);
                    float missing = gap - apart;
                    if (missing <= 0.5f || (held[a] && held[b]))
                        continue;
                    moved = true;
                    directions[a] -= held[a] ? 0f : held[b] ? missing : missing * 0.5f;
                    directions[b] += held[b] ? 0f : held[a] ? missing : missing * 0.5f;
                }
                if (!moved)
                    break;
            }
        }
    }

    // Steps over free ground: no strafing into walls, no backing into corners. Without a NavMesh every step is free.
    public static class EnemySteps
    {
        static readonly float[] turns = { 0f, 45f, -45f, 80f, -80f, 110f, -110f };

        // The first direction near the wanted one with `far` metres of free floor ahead, zero in a dead end.
        public static Vector3 Free(Vector3 from, float feet, Vector3 wanted, float far = 1.1f)
        {
            wanted.y = 0f;
            if (wanted.sqrMagnitude < 0.0001f)
                return Vector3.zero;
            wanted.Normalize();
            if (!Storeys.Sample(from, feet, 1.5f, out Vector3 at))
                return wanted;
            foreach (float turn in turns)
            {
                Vector3 way = Quaternion.AngleAxis(turn, Vector3.up) * wanted;
                if (!NavMesh.Raycast(at, at + way * far, out _, NavMesh.AllAreas))
                    return way;
            }
            return Vector3.zero;
        }

        public static bool IsFree(Vector3 from, float feet, Vector3 way, float far = 1.1f) =>
            !Storeys.Sample(from, feet, 1.5f, out Vector3 at) || !NavMesh.Raycast(at, at + way.normalized * far, out _, NavMesh.AllAreas);

        // How fast a body slides away from one it stands in, m/s: nothing at arm's length, more the deeper.
        public static float Push(float distance, float room) => distance >= room ? 0f : Mathf.Min(3f, (room - distance) / room * 5f);
    }
}
