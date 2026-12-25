using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // The rules of a house door, without Unity objects.
    public static class SwingDoorMath
    {
        // opens for whoever comes this near, and waits this long before it falls shut again
        // (the leaf comes towards a player in the room: for him it opens earlier, so it is out of his way when he gets there)
        public const float OpenAt = 2.3f, OpenInsideAt = 3.1f, StayOpen = 2.5f, SwingSeconds = 0.32f;

        // Some doors of a street always stand open, the same ones in every raid.
        public static bool StandsOpen(Vector3 place) =>
            (Mathf.RoundToInt(place.x * 7f) * 31 + Mathf.RoundToInt(place.z * 7f) * 17 & 0x7fffffff) % 3 == 0;

        public static bool Near(Vector3 door, Vector3 someone, float within = OpenAt)
        {
            float x = door.x - someone.x, z = door.z - someone.z;
            return x * x + z * z < within * within && Mathf.Abs(door.y - someone.y) < 2.5f;
        }

        // Does somebody stand where the leaf is (a: hinge, b: its free edge)? Then it must not become solid.
        public static bool InTheWay(Vector3 a, Vector3 b, Vector3 someone, float room)
        {
            var way = new Vector2(b.x - a.x, b.z - a.z);
            var to = new Vector2(someone.x - a.x, someone.z - a.z);
            float along = way.sqrMagnitude < 1e-5f ? 0f : Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude);
            return (to - way * along).sqrMagnitude < room * room;
        }

        // How far somebody has to give way for the next step of a leaf, and where to. It turns around the hinge from now to
        // next (its free edge); room is what his body needs beside it. 0: he stands clear, or behind the leaf, which goes away
        // from him. Never more than the step itself needs.
        public static float GiveWay(Vector3 hinge, Vector3 now, Vector3 next, Vector3 someone, float room, out Vector3 way)
        {
            way = Vector3.zero;
            var from = new Vector2(now.x - hinge.x, now.z - hinge.z);
            var to = new Vector2(next.x - hinge.x, next.z - hinge.z);
            var at = new Vector2(someone.x - hinge.x, someone.z - hinge.z);
            float turn = from.x * to.y - from.y * to.x, length = to.magnitude;
            if (Mathf.Abs(turn) < 1e-6f || length < 1e-3f)
                return 0f;
            // across the leaf, to the side it moves to
            float side = Mathf.Sign(turn);
            if (Vector2.Dot(at, new Vector2(-from.y, from.x) * side) < 0f)
                return 0f;
            Vector2 along = to / length, ahead = new Vector2(-along.y, along.x) * side;
            float beyond = Vector2.Dot(at, along), off = Vector2.Dot(at, ahead);
            if (beyond <= 0f || off >= room)
                return 0f;
            if (beyond > length)
            {
                // past the free edge: around the corner
                Vector2 corner = at - to;
                float far = corner.magnitude;
                if (far >= room)
                    return 0f;
                if (far > 0.05f)
                    ahead = corner / far;
                way = new Vector3(ahead.x, 0f, ahead.y);
                return room - far;
            }
            way = new Vector3(ahead.x, 0f, ahead.y);
            return room - off;
        }
    }

    // Keeps a swinging leaf solid without catching anybody: who stands in its way is nudged aside with his own
    // CharacterController, so no wall lets him through, and the leaf waits until he is out of the way. If he cannot get away
    // it gives up after a moment and is air until it stands still.
    public sealed class DoorSweep
    {
        const float PushSpeed = 5f, Patience = 0.5f;
        // a full step is often too much at once: then half of it, or a quarter
        public const int Tries = 3;
        // half the leaf, the skin of the body and a finger
        const float Beside = 0.12f, Level = 1.8f;

        float held;

        public bool GaveUp { get; private set; }

        public void Reset()
        {
            held = 0f;
            GaveUp = false;
        }

        // Nobody got out of the way in this frame. True: enough waited.
        public bool Wait(float dt)
        {
            held += dt;
            GaveUp |= held > Patience;
            return GaveUp;
        }

        // May the leaf go from now to next (its free edge)? The first try of a frame nudges, the shorter ones only look (dt 0).
        // people: everybody alive, unless a test says who.
        public bool Clear(Vector3 hinge, Vector3 now, Vector3 next, float dt, IReadOnlyList<Health> people = null)
        {
            if (GaveUp)
                return true;
            bool clear = true;
            float reach = (next - hinge).magnitude + 1.5f;
            IReadOnlyList<Health> all = people ?? Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Health someone = all[i];
                if (someone == null || someone.IsDead)
                    continue;
                Transform body = someone.transform;
                Vector3 at = body.position;
                if ((at.x - hinge.x) * (at.x - hinge.x) + (at.z - hinge.z) * (at.z - hinge.z) > reach * reach || !someone.TryGetComponent(out CharacterController controller) || !controller.enabled
                    || Mathf.Abs(at.y - World.Storeys.CentreHeight * body.lossyScale.y - hinge.y) > Level)
                    continue;
                float room = controller.radius * body.lossyScale.x + Beside;
                float need = SwingDoorMath.GiveWay(hinge, now, next, at, room, out Vector3 way);
                if (need <= 0f)
                    continue;
                // a bit down, so he stays on the ground
                if (dt > 0f)
                    controller.Move(way * Mathf.Min(need + 0.01f, PushSpeed * dt) + Vector3.down * 0.02f);
                clear &= SwingDoorMath.GiveWay(hinge, now, next, body.position, room, out Vector3 _) <= 0.01f;
            }
            return clear;
        }
    }

    // A door of a house that can be walked into: shut it blocks way, bullets and sight, it swings open for the player and
    // for enemies, and an open leaf is solid too, also on its way (DoorSweep). The NavMesh does not know it (it always opens), so no room is lost. The
    // leaf hangs below as a child; this object is the hinge, it stands upright and is built open, into the room.
    // Set up by the map builder (SwingDoorBuilder).
    public sealed class SwingDoor : MonoBehaviour
    {
        const float CheckSeconds = 0.12f;
        // further away than this from the player nobody sees or hears it
        const float Range = 45f;
        const float Body = 0.5f;

        [SerializeField] float shutAngle = 90f;
        // the middle of the opening, in the space of the building
        [SerializeField] Vector3 middle;
        [SerializeField] BoxCollider body;

        static Transform player;
        readonly DoorSweep sweep = new DoorSweep();
        Quaternion open;
        Vector3 opening;
        // from the hinge to the free edge, as the leaf itself sees it
        Vector3 arm;
        bool stays, wanted = true;
        float turn = 1f, nextCheck, lastNear;

        public bool IsOpen => wanted;

        public void Setup(float angleWhenShut, Vector3 middleOfOpening, BoxCollider leaf)
        {
            shutAngle = angleWhenShut;
            middle = middleOfOpening;
            body = leaf;
        }

        void Awake()
        {
            open = transform.localRotation;
            opening = transform.parent != null ? transform.parent.TransformPoint(middle) : transform.position;
            stays = SwingDoorMath.StandsOpen(opening);
            arm = Quaternion.Inverse(transform.rotation) * (Edge() - transform.position);
            if (stays)
                return;
            wanted = false;
            turn = 0f;
            Turn();
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckSeconds;
                Check();
            }

            float target = wanted ? 1f : 0f;
            if (turn == target)
                return;
            float dt = Time.deltaTime, step = dt / SwingDoorMath.SwingSeconds, next = turn;
            bool clear = false;
            for (int i = 0; i < DoorSweep.Tries && !clear; i++, step *= 0.5f)
            {
                next = Mathf.MoveTowards(turn, target, step);
                clear = sweep.Clear(transform.position, EdgeAt(turn), EdgeAt(next), i == 0 ? dt : 0f);
            }
            if (!clear && !sweep.Wait(dt))
                return;
            turn = next;
            Turn();
            if (sweep.GaveUp)
                body.enabled = false;
            else if (!body.enabled && player != null)
                body.enabled = !Blocked(player.position);
            if (turn == target)
                sweep.Reset();
        }

        void Turn() => transform.localRotation = At(turn);

        Quaternion At(float t) => open * Quaternion.AngleAxis(shutAngle * (1f - Mathf.SmoothStep(0f, 1f, t)), Vector3.up);

        Vector3 EdgeAt(float t) => transform.position + (transform.parent != null ? transform.parent.rotation : Quaternion.identity) * At(t) * arm;

        Vector3 Edge()
        {
            Vector3 hinge = transform.position;
            return hinge + (body.transform.TransformPoint(body.center) - hinge) * 2f;
        }

        void Check()
        {
            if (player == null)
            {
                var controller = FindAnyObjectByType<Player.PlayerController>();
                if (controller == null)
                    return;
                player = controller.transform;
            }

            Vector3 at = player.position;
            if ((at - opening).sqrMagnitude > Range * Range)
                return;

            if (!stays)
            {
                if (SomebodyNear(at))
                    lastNear = Time.time;
                bool now = Time.time - lastNear < SwingDoorMath.StayOpen && lastNear > 0f;
                if (now != wanted)
                {
                    wanted = now;
                    sweep.Reset();
                    if (now)
                        Audio.Sfx.Play("crate_open", opening, 0.35f, 0.8f);
                }
            }

            if (!body.enabled && turn == (wanted ? 1f : 0f))
                body.enabled = !Blocked(at);
        }

        bool SomebodyNear(Vector3 playerAt)
        {
            if (SwingDoorMath.Near(opening, playerAt, Inside(playerAt) ? SwingDoorMath.OpenInsideAt : SwingDoorMath.OpenAt))
                return true;
            IReadOnlyList<RangedEnemy> enemies = RangedEnemy.Active;
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null && SwingDoorMath.Near(opening, enemies[i].transform.position))
                    return true;
            return false;
        }

        // on the side the leaf swings to
        bool Inside(Vector3 someone)
        {
            Vector3 into = EdgeAt(1f) - transform.position;
            return into.x * (someone.x - opening.x) + into.z * (someone.z - opening.z) > 0f;
        }

        bool Blocked(Vector3 playerAt)
        {
            Vector3 hinge = transform.position, edge = Edge();
            if (SwingDoorMath.InTheWay(hinge, edge, playerAt, Body))
                return true;
            IReadOnlyList<RangedEnemy> enemies = RangedEnemy.Active;
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null && SwingDoorMath.InTheWay(hinge, edge, enemies[i].transform.position, Body))
                    return true;
            return false;
        }
    }
}
