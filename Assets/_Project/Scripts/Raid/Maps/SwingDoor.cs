using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // The rules of a house door, without Unity objects.
    public static class SwingDoorMath
    {
        // opens for whoever comes this near, and waits this long before it falls shut again
        public const float OpenAt = 2.3f, StayOpen = 2.5f, SwingSeconds = 0.32f;

        // Some doors of a street always stand open, the same ones in every raid.
        public static bool StandsOpen(Vector3 place) =>
            (Mathf.RoundToInt(place.x * 7f) * 31 + Mathf.RoundToInt(place.z * 7f) * 17 & 0x7fffffff) % 3 == 0;

        public static bool Near(Vector3 door, Vector3 someone)
        {
            float x = door.x - someone.x, z = door.z - someone.z;
            return x * x + z * z < OpenAt * OpenAt && Mathf.Abs(door.y - someone.y) < 2.5f;
        }

        // Does somebody stand where the leaf is (a: hinge, b: its free edge)? Then it must not become solid.
        public static bool InTheWay(Vector3 a, Vector3 b, Vector3 someone, float room)
        {
            var way = new Vector2(b.x - a.x, b.z - a.z);
            var to = new Vector2(someone.x - a.x, someone.z - a.z);
            float along = way.sqrMagnitude < 1e-5f ? 0f : Mathf.Clamp01(Vector2.Dot(to, way) / way.sqrMagnitude);
            return (to - way * along).sqrMagnitude < room * room;
        }
    }

    // A door of a house that can be walked into: shut it blocks way, bullets and sight, it swings open for the player and
    // for enemies, and an open leaf is solid too. The NavMesh does not know it (it always opens), so no room is lost. The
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
        Quaternion open;
        Vector3 opening;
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
            turn = Mathf.MoveTowards(turn, target, Time.deltaTime / SwingDoorMath.SwingSeconds);
            Turn();
            // while it swings nobody is pushed or caught by it
            body.enabled = false;
        }

        void Turn() => transform.localRotation = open * Quaternion.AngleAxis(shutAngle * (1f - Mathf.SmoothStep(0f, 1f, turn)), Vector3.up);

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
                    if (now)
                        Audio.Sfx.Play("crate_open", opening, 0.35f, 0.8f);
                }
            }

            if (!body.enabled && turn == (wanted ? 1f : 0f))
                body.enabled = !Blocked(at);
        }

        bool SomebodyNear(Vector3 playerAt)
        {
            if (SwingDoorMath.Near(opening, playerAt))
                return true;
            IReadOnlyList<RangedEnemy> enemies = RangedEnemy.Active;
            for (int i = 0; i < enemies.Count; i++)
                if (enemies[i] != null && SwingDoorMath.Near(opening, enemies[i].transform.position))
                    return true;
            return false;
        }

        bool Blocked(Vector3 playerAt)
        {
            Vector3 hinge = transform.position, edge = body.transform.TransformPoint(body.center);
            edge = hinge + (edge - hinge) * 2f;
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
