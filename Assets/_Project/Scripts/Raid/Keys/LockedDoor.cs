using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Loot;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // A locked door: shut it stops people, bullets, sight and the path finding. The player turns his key (DoorInteraction), the
    // leaf swings into the room and stays open for this raid. A room with two doors is unlocked as a whole: the other one then
    // opens for whoever comes near. Built by KeyDirector into an opening it has measured; the object stands in the middle of the
    // opening on the floor, +z leads into the room.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LockedDoor : MonoBehaviour
    {
        static readonly List<LockedDoor> active = new List<LockedDoor>();
        public static IReadOnlyList<LockedDoor> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active.Clear();

        const float Post = 0.1f, Thick = 0.09f, LockHeight = 1.05f, CheckSeconds = 0.15f;
        // a wider opening gets two leaves
        const float OneLeaf = 1.9f;

        static readonly Color Wood = new Color(0.36f, 0.24f, 0.15f), WoodDark = new Color(0.25f, 0.17f, 0.11f);
        static readonly Color Brass = new Color(0.78f, 0.6f, 0.26f), Green = new Color(0.3f, 0.95f, 0.4f);

        public LockedRoom Room { get; private set; }
        public Vector3 Place => transform.position;
        public bool IsLocked { get; private set; } = true;
        // on its way or open
        public bool IsOpen { get; private set; }

        Action unlocked;
        BoxCollider body;
        NavMeshObstacle hole;
        readonly List<(Transform hinge, float angle)> leaves = new List<(Transform, float)>();
        Transform key, handle;
        Renderer red, green;
        float swing, nextCheck;

        public void Build(LockedRoom room, float width, float height, Action onUnlocked)
        {
            Room = room;
            unlocked = onUnlocked;

            body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, height * 0.5f, 0f);
            body.size = new Vector3(width, height, 0.24f);
            hole = QuarryModels.Block(transform, body.center, new Vector3(width + 0.3f, height, 0.5f));

            bool steel = room.Rarity >= Rarity.Rare;
            Color plate = steel ? HazardParts.Steel : Wood, dark = steel ? HazardParts.Dark : WoodDark;
            foreach (float side in new[] { -1f, 1f })
                HazardParts.Box(transform, "Post", new Vector3(side * (width - Post) * 0.5f, height * 0.5f, 0f), new Vector3(Post, height, 0.3f), dark);
            HazardParts.Box(transform, "Lintel", new Vector3(0f, height - Post * 0.5f, 0f), new Vector3(width, Post, 0.3f), dark);

            int count = width > OneLeaf ? 2 : 1;
            float inside = width - Post * 2f, wide = inside / count, tall = height - Post;
            for (int i = 0; i < count; i++)
            {
                // hinged left, the second one right
                float to = i == 0 ? 1f : -1f;
                Transform hinge = Empty("Hinge", transform, new Vector3(-to * inside * 0.5f, 0f, 0f));
                leaves.Add((hinge, -to * LockRules.SwingAngle));
                HazardParts.Box(hinge, "Leaf", new Vector3(to * wide * 0.5f, tall * 0.5f, 0f), new Vector3(wide - 0.02f, tall - 0.03f, Thick), plate);
                foreach (float y in new[] { 0.35f, tall - 0.4f })
                    HazardParts.Box(hinge, "Band", new Vector3(to * wide * 0.5f, y, 0f), new Vector3(wide - 0.06f, 0.14f, Thick + 0.03f), dark);
                if (i == 0)
                    Lock(hinge, wide - 0.14f);
            }

            // over the door, so it shows from far away whether somebody was here
            red = HazardParts.Box(transform, "Lamp Red", new Vector3(0f, height - 0.05f, -0.18f), new Vector3(0.26f, 0.07f, 0.06f), HazardParts.Red, true);
            green = HazardParts.Box(transform, "Lamp Green", new Vector3(0f, height - 0.05f, -0.18f), new Vector3(0.26f, 0.07f, 0.06f), Green, true);
            green.enabled = false;
        }

        // Plate, handle and the key that only shows while it turns.
        void Lock(Transform leaf, float x)
        {
            HazardParts.Box(leaf, "Lock", new Vector3(x, LockHeight, 0f), new Vector3(0.14f, 0.32f, Thick + 0.05f), Brass);
            handle = Empty("Handle", leaf, new Vector3(x, LockHeight + 0.08f, -Thick * 0.5f - 0.05f));
            HazardParts.Box(handle, "Grip", new Vector3(-0.09f, 0f, 0f), new Vector3(0.22f, 0.04f, 0.04f), Brass);
            key = Empty("Key", leaf, new Vector3(x, LockHeight - 0.08f, -Thick * 0.5f - 0.03f));
            HazardParts.Box(key, "Stem", new Vector3(0f, 0f, -0.06f), new Vector3(0.025f, 0.025f, 0.12f), Brass);
            HazardParts.Box(key, "Head", new Vector3(0f, 0f, -0.15f), new Vector3(0.11f, 0.04f, 0.07f), Brass);
            key.gameObject.SetActive(false);
        }

        static Transform Empty(string name, Transform parent, Vector3 at)
        {
            Transform made = new GameObject(name).transform;
            made.SetParent(parent, false);
            made.localPosition = at;
            return made;
        }

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        // ----- the key -----

        // 0 to 1: the key goes in and turns, at the end the handle goes down. 0 again: broken off.
        public void Turn(float progress)
        {
            if (key == null)
                return;
            bool shown = progress > 0f && IsLocked;
            if (key.gameObject.activeSelf != shown)
                key.gameObject.SetActive(shown);
            key.localRotation = Quaternion.Euler(0f, 0f, -180f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.75f, progress)));
            handle.localRotation = Quaternion.Euler(0f, 0f, 38f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f, 1f, progress)));
        }

        // The key was turned: the whole room is open now, this door swings.
        public void Unlock()
        {
            if (!IsLocked)
                return;
            NoiseBus.Emit(Place, LockRules.Noise);
            unlocked?.Invoke();
            Open();
        }

        // Called for every door of the room.
        public void Release()
        {
            IsLocked = false;
            if (key != null)
                key.gameObject.SetActive(false);
            red.enabled = false;
            green.enabled = true;
            hole.enabled = false;
        }

        void Open()
        {
            if (IsOpen)
                return;
            IsOpen = true;
            // free from the first moment on; the open leaf stands at the wall and holds nobody up
            body.enabled = false;
            Audio.Sfx.Play("door_open", Place + Vector3.up);
        }

        void Update()
        {
            if (IsLocked)
                return;
            if (!IsOpen)
            {
                if (Time.time < nextCheck)
                    return;
                nextCheck = Time.time + CheckSeconds;
                if (SomebodyNear())
                    Open();
                return;
            }
            if (swing >= 1f)
                return;
            swing = Mathf.MoveTowards(swing, 1f, Time.deltaTime / LockRules.SwingSeconds);
            // fast at first, slower at the end
            float eased = 1f - (1f - swing) * (1f - swing);
            for (int i = 0; i < leaves.Count; i++)
                leaves[i].hinge.localRotation = Quaternion.Euler(0f, leaves[i].angle * eased, 0f);
        }

        bool SomebodyNear()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null || all[i].IsDead)
                    continue;
                Vector3 feet = all[i].transform.position;
                feet.y = QuarryModels.Feet(all[i]);
                if (LockRules.Near(Place, feet, SwingDoorMath.OpenAt))
                    return true;
            }
            return false;
        }
    }
}
