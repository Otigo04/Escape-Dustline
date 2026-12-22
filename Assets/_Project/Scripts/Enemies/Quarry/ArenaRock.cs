using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // One of the rocks on the Powderman's yard (Quarry_ArenaRock with State_0..2: whole, cracked, rubble). It keeps his big
    // blast off whoever stands behind it, until he blows it up. Enough on the root of the model: it finds the rest itself.
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ArenaRock : MonoBehaviour
    {
        public const int Whole = 0, Cracked = 1, Rubble = 2;
        static readonly Color Stone = new Color(0.8f, 0.75f, 0.62f);
        static readonly List<ArenaRock> standing = new List<ArenaRock>();

        // half the width that surely covers a body
        [SerializeField, Min(0.3f)] float halfWidth = 1.15f;
        [SerializeField] Vector3 size = new Vector3(3f, 2.4f, 2f);

        readonly GameObject[] states = new GameObject[3];
        NavMeshObstacle obstacle;

        public static IReadOnlyList<ArenaRock> Standing => standing;

        public int State { get; private set; }
        public bool Stands => State < Rubble;
        public float HalfWidth => halfWidth;
        // on the floor, in the middle of it
        public Vector3 Ground => transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => standing.Clear();

        void Awake()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < states.Length; i++)
                    if (states[i] == null && t.name.StartsWith("State_" + i))
                        states[i] = t.gameObject;
            // free ground once it is gone
            if (!TryGetComponent(out obstacle))
            {
                obstacle = gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = size;
                obstacle.center = Vector3.up * (size.y * 0.5f);
                obstacle.carving = true;
            }
            Show();
        }

        void OnEnable()
        {
            if (Stands)
                standing.Add(this);
        }

        void OnDisable() => standing.Remove(this);

        // The blast went against it: it holds, but one can see it.
        public void Crack()
        {
            if (State != Whole)
                return;
            State = Cracked;
            Show();
            CombatFx.Splinters(transform.position + Vector3.up * (size.y * 0.6f), DestructibleKind.Sandbag, Stone);
        }

        // Gone for this raid.
        public void Shatter()
        {
            if (!Stands)
                return;
            State = Rubble;
            standing.Remove(this);
            Show();
            foreach (Collider c in GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            if (obstacle != null)
                obstacle.enabled = false;
            CombatFx.Shatter(transform.position, DestructibleKind.Sandbag, Stone, 2.4f);
        }

        void Show()
        {
            // a model without states only stands or is gone
            if (states[Whole] == null && states[Rubble] == null)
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
