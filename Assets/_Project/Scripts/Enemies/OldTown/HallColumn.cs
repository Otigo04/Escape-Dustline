using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // One of the columns of the burnt-out council hall (Town_HallColumn with State_0..2: whole, cracked, broken). The
    // Bullnuss runs into it, and only a stump is left for the rest of the raid. Enough on the root of the model: it finds the rest
    // itself.
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HallColumn : MonoBehaviour
    {
        public const int Whole = 0, Cracked = 1, Broken = 2;
        const float Thick = 1.6f, High = 6f, StumpHigh = 1.4f;
        static readonly Color Stone = new Color(0.78f, 0.72f, 0.62f);
        static readonly List<HallColumn> standing = new List<HallColumn>(), stumps = new List<HallColumn>();

        readonly GameObject[] states = new GameObject[3];
        NavMeshObstacle obstacle;

        public static IReadOnlyList<HallColumn> Standing => standing;
        // what is left of the others: in the way of the nut and the bull, but it dazes nobody while a column stands
        public static IReadOnlyList<HallColumn> Stumps => stumps;

        public int State { get; private set; }
        public bool Stands => State < Broken;
        // on the floor, in the middle of it
        public Vector3 Ground => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            standing.Clear();
            stumps.Clear();
        }

        void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < states.Length; i++)
                    if (states[i] == null && t.name.StartsWith("State_" + i))
                        states[i] = t.gameObject;
            if (!TryGetComponent(out obstacle))
            {
                obstacle = gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = new Vector3(Thick, High, Thick);
                obstacle.center = Vector3.up * (High * 0.5f);
                obstacle.carving = true;
            }
            Show();
        }

        void OnEnable()
        {
            (Stands ? standing : stumps).Add(this);
        }

        void OnDisable()
        {
            standing.Remove(this);
            stumps.Remove(this);
        }

        // Something heavy went against it: it holds, but one can see it.
        public void Crack()
        {
            if (!Stands)
                return;
            CombatFx.Splinters(transform.position + Vector3.up * 1.3f, DestructibleKind.Sandbag, Stone);
            if (State != Whole)
                return;
            State = Cracked;
            Show();
        }

        // Down to the stump, for this raid.
        public void Break()
        {
            if (!Stands)
                return;
            State = Broken;
            standing.Remove(this);
            stumps.Add(this);
            Show();
            Lower();
            CombatFx.Shatter(transform.position, DestructibleKind.Sandbag, Stone, 2.2f);
            CombatFx.Shatter(transform.position + Vector3.up * 1.6f, DestructibleKind.Sandbag, Stone, 1.8f);
            Sfx.Play("rubble_fall", transform.position);
        }

        // Whatever the collider of the column looks like: one box as high as the stump takes its place.
        void Lower()
        {
            var stump = new GameObject("Stump") { layer = gameObject.layer };
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
            {
                stump.layer = c.gameObject.layer;
                c.enabled = false;
            }
            stump.transform.SetParent(transform, false);
            var box = stump.AddComponent<BoxCollider>();
            box.size = new Vector3(Thick, StumpHigh, Thick);
            box.center = Vector3.up * (StumpHigh * 0.5f);
            obstacle.size = box.size;
            obstacle.center = box.center;
        }

        void Show()
        {
            // a model without states only stands or is gone
            if (states[Whole] == null && states[Broken] == null)
            {
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    r.enabled = Stands;
                return;
            }
            int shown = states[State] != null ? State : Stands ? Whole : -1;
            for (int i = 0; i < states.Length; i++)
                if (states[i] != null)
                    states[i].SetActive(i == shown);
        }
    }
}
