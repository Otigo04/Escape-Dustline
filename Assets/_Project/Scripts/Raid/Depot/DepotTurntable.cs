using System.Collections.Generic;
using System.Text;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The turntable in the roundhouse, the tool of the Switchman: it turns and takes along whoever stands on it, a stall
    // sends a wagon across the arena, and a board over it shows which stalls come next. Stalls count from 0, people read
    // them from 1. Null outside of Tungelheim Depot.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DepotTurntable : MonoBehaviour
    {
        public const float RollSpeed = 16f, RollDamage = 60f;
        // it starts behind the gate and breaks on the far side, before its nose is in the gate of the stall across
        const float RollFrom = DepotPlan.ArenaRadius + 9f, RollTo = -16f;
        const float RollHalfWidth = 1.3f, RollHalfLength = 3f;
        const int RollsMost = 3;
        const float DoorDegrees = 100f, DoorSeconds = 0.5f;
        static readonly Color Gate = new Color(1f, 0.35f, 0.1f);

        sealed class Stall
        {
            public Transform Left, Right;
            public Quaternion LeftShut, RightShut;
            public Renderer[] Lamps;
            // where its number is painted on
            public Transform NumberAt;
            public float Open;
            public bool Wanted;
        }

        sealed class Roll
        {
            public int Stall = -1;
            public float Warn, WarnLeft, Way;
            public DepotCar Car;
            public WarnMark Mark;
            public readonly List<Health> Hit = new List<Health>(4);
        }

        static DepotTurntable current;
        public static DepotTurntable Current => current;

        readonly Stall[] stalls = new Stall[DepotPlan.Stalls];
        readonly Roll[] rolls = new Roll[RollsMost];
        Transform bridge;
        Quaternion bridgeRest;
        // the cab and the winch on the bridge
        readonly List<Collider> solid = new List<Collider>();
        DepotStock stock;
        HazardZone striker;
        TextMesh sign;
        GameObject signBox;
        float speed, spinUntil, nextSound;

        // degrees the bridge has turned, clockwise from above
        public float Angle { get; private set; }
        // the stalls on the board as people read them, "3 - 7 - 1", empty = none
        internal string StallLine { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        internal static DepotTurntable Create(Transform parent, DepotStock stock, HazardZone striker)
        {
            var go = new GameObject("Turntable (runtime)");
            go.transform.SetParent(parent, false);
            go.transform.position = DepotPlan.Turntable;
            var table = go.AddComponent<DepotTurntable>();
            table.stock = stock;
            table.striker = striker;
            table.Assemble();
            current = table;
            return table;
        }

        void OnDestroy()
        {
            foreach (Roll roll in rolls)
                roll?.Mark.Destroy();
            if (current == this)
                current = null;
        }

        void Assemble()
        {
            foreach (Transform model in DepotParts.All("Depot_Turntable"))
                bridge = bridge != null ? bridge : HazardParts.Find(model, "Anim_Bridge");
            if (bridge != null)
            {
                bridgeRest = bridge.rotation;
                foreach (Collider c in bridge.GetComponentsInChildren<Collider>(true))
                    // others cannot be asked for their nearest point
                    if (!(c is MeshCollider mesh) || mesh.convex)
                        solid.Add(c);
            }
            for (int i = 0; i < rolls.Length; i++)
                rolls[i] = new Roll { Mark = WarnMark.Lane(AbilityFx.Danger) };

            List<Transform> models = DepotParts.All("Depot_Roundhouse_Stall");
            for (int i = 0; i < stalls.Length; i++)
            {
                Vector3 mouth = DepotPlan.StallMouth(i), into = DepotPlan.StallDirection(i);
                var stall = stalls[i] = new Stall { Lamps = new Renderer[0] };
                Transform lampAt = null;
                foreach (Transform model in models)
                {
                    // the origin of a stall is the middle of its gate
                    if ((model.position - mouth).sqrMagnitude > 9f)
                        continue;
                    stall.Left = HazardParts.Find(model, "Anim_Door_L");
                    stall.Right = HazardParts.Find(model, "Anim_Door_R");
                    stall.NumberAt = HazardParts.Find(model, "Number");
                    lampAt = HazardParts.Find(model, "Light_Gate");
                    if (lampAt != null)
                        stall.Lamps = lampAt.GetComponentsInChildren<Renderer>(true);
                }
                if (stall.Left != null)
                    stall.LeftShut = stall.Left.rotation;
                if (stall.Right != null)
                    stall.RightShut = stall.Right.rotation;
                if (stall.Lamps.Length == 0)
                {
                    Renderer lamp = HazardParts.Box(transform, "Gate Lamp", Vector3.zero, new Vector3(1.6f, 0.35f, 0.3f), Gate, true);
                    lamp.transform.SetPositionAndRotation(lampAt != null ? lampAt.position : mouth + Vector3.up * 5.3f - into * 0.5f, Quaternion.LookRotation(into));
                    stall.Lamps = new[] { lamp };
                }
                Light(stall, false);
            }
        }

        static void Light(Stall stall, bool on)
        {
            foreach (Renderer lamp in stall.Lamps)
                if (lamp != null && lamp.enabled != on)
                    lamp.enabled = on;
        }

        // ---------- what the boss may do ----------

        // Turns the bridge for a while (positive = clockwise from above). A new call takes the place of the last.
        public void Spin(float degreesPerSecond, float seconds)
        {
            speed = degreesPerSecond;
            spinUntil = Time.time + seconds;
            nextSound = 0f;
        }

        // The gate glows and a lane on the ground shows the way, then a wagon races out of the stall across the arena.
        // False when this stall is busy, or three wagons are on their way already.
        public bool Launch(int stall, float warnSeconds)
        {
            if (stall < 0 || stall >= stalls.Length)
                return false;
            Roll free = null;
            foreach (Roll roll in rolls)
            {
                if (roll.Stall == stall)
                    return false;
                if (roll.Stall < 0)
                    free = roll;
            }
            if (free == null)
                return false;
            free.Stall = stall;
            free.Warn = free.WarnLeft = Mathf.Max(0.3f, warnSeconds);
            free.Way = RollFrom;
            free.Hit.Clear();
            Audio.Sfx.Play("furnace_bell", DepotPlan.StallMouth(stall), 1f, 0.8f);
            return true;
        }

        // The board over the arena, in the order in which they come. Null or empty takes it down.
        public void ShowStalls(int[] order)
        {
            bool any = order != null && order.Length > 0;
            if (any)
            {
                var line = new StringBuilder();
                foreach (int stall in order)
                    line.Append(line.Length > 0 ? " - " : "").Append(stall + 1);
                StallLine = line.ToString();
                BuildSign();
                sign.text = StallLine;
                Audio.Sfx.Play("press_lever", DepotPlan.Turntable, 0.7f, 1.6f);
            }
            else
                StallLine = "";
            if (signBox != null)
                signBox.SetActive(any);
        }

        void BuildSign()
        {
            if (signBox != null)
                return;
            signBox = new GameObject("Stall Board");
            signBox.transform.SetParent(transform, false);
            Quaternion facing = DepotParts.Facing;
            // over the far edge of the table, so it hides nobody in the arena
            Vector3 at = DepotPlan.Turntable + new Vector3(7f, 7.5f, 7f);
            Renderer back = HazardParts.Box(signBox.transform, "Back", Vector3.zero, new Vector3(5.6f, 1.7f, 0.1f), HazardParts.Dark);
            back.transform.SetPositionAndRotation(at, facing);
            sign = DepotParts.Text(signBox.transform, "Stalls", at - facing * Vector3.forward * 0.1f, facing, 1f, new Color(1f, 0.86f, 0.5f));
            for (int i = 0; i < stalls.Length; i++)
            {
                Transform painted = stalls[i].NumberAt;
                Vector3 number = (painted != null ? painted.position : DepotPlan.StallMouth(i) + Vector3.up * 6.2f) - DepotPlan.StallDirection(i) * 0.4f;
                DepotParts.Text(signBox.transform, "Number", number, facing, 0.9f, new Color(1f, 0.86f, 0.5f)).text = (i + 1).ToString();
            }
        }

        // ---------- every frame ----------

        // Called by the DepotDirector before anybody moves himself. True when somebody was moved.
        internal bool Tick(float dt, Health player)
        {
            bool moved = false;
            if (Time.time < spinUntil && speed != 0f)
            {
                float turn = speed * dt;
                Angle = Mathf.Repeat(Angle + turn, 360f);
                if (bridge != null)
                    bridge.rotation = Quaternion.AngleAxis(Angle, Vector3.up) * bridgeRest;
                moved = CarryAround(turn);
                if (solid.Count > 0)
                {
                    Physics.SyncTransforms();
                    moved |= PushOff();
                }
                if (Time.time >= nextSound)
                {
                    nextSound = Time.time + 1.6f;
                    Audio.Sfx.Play("crane_groan", DepotPlan.Turntable, 0.6f, 0.8f);
                }
            }

            foreach (Stall stall in stalls)
                stall.Wanted = false;
            foreach (Roll roll in rolls)
                if (roll.Stall >= 0)
                    moved |= TickRoll(roll, dt, player);
            foreach (Stall stall in stalls)
                TickDoor(stall, dt);
            return moved;
        }

        static bool CarryAround(float turn)
        {
            Quaternion q = Quaternion.AngleAxis(turn, Vector3.up);
            bool moved = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || !OnTable(body.transform.position))
                    continue;
                Transform t = body.transform;
                Vector3 p = t.position;
                Vector3 to = Around(p, q);
                t.SetPositionAndRotation(to, q * t.rotation);
                moved = true;
            }
            var pickups = LootPickup.Active;
            for (int i = 0; i < pickups.Count; i++)
                if (pickups[i] != null && OnTable(pickups[i].transform.position))
                    pickups[i].transform.position = Around(pickups[i].transform.position, q);
            var containers = LootContainer.Active;
            for (int i = 0; i < containers.Count; i++)
                if (containers[i] != null && containers[i].IsCorpse && OnTable(containers[i].transform.position))
                    containers[i].transform.position = Around(containers[i].transform.position, q);
            return moved;
        }

        // Whoever stands on the table turns with the cab. Whoever stands at the rim is pushed outwards before it catches him.
        bool PushOff()
        {
            bool moved = false;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || OnTable(body.transform.position))
                    continue;
                Vector3 p = body.transform.position, d = p - DepotPlan.Turntable;
                d.y = 0f;
                if (d.magnitude > DepotPlan.TurntableRadius + 1.2f || p.y > 3f)
                    continue;
                foreach (Collider c in solid)
                {
                    Vector3 gap = c.ClosestPoint(p) - p;
                    gap.y = 0f;
                    if (gap.sqrMagnitude > 0.6f * 0.6f)
                        continue;
                    Vector3 to = DepotPlan.Turntable + d.normalized * (DepotPlan.TurntableRadius + 1.3f);
                    to.y = p.y;
                    DepotParts.Move(body.transform, to);
                    moved = true;
                    break;
                }
            }
            return moved;
        }

        static bool OnTable(Vector3 p)
        {
            Vector3 d = p - DepotPlan.Turntable;
            return d.x * d.x + d.z * d.z < DepotPlan.TurntableRadius * DepotPlan.TurntableRadius && p.y < 3f;
        }

        static Vector3 Around(Vector3 p, Quaternion q)
        {
            Vector3 d = p - DepotPlan.Turntable;
            d.y = 0f;
            Vector3 to = DepotPlan.Turntable + q * d;
            to.y = p.y;
            return to;
        }

        bool TickRoll(Roll roll, float dt, Health player)
        {
            Stall stall = stalls[roll.Stall];
            Vector3 into = DepotPlan.StallDirection(roll.Stall);
            if (roll.WarnLeft > 0f)
            {
                roll.WarnLeft -= dt;
                Light(stall, Mathf.Repeat(Time.time, 0.3f) < 0.2f);
                stall.Wanted = roll.WarnLeft < DoorSeconds;
                roll.Mark.ShowLane(DepotPlan.StallMouth(roll.Stall), -into, RollHalfWidth * 2f, DepotPlan.ArenaRadius - RollTo, 1f - roll.WarnLeft / roll.Warn);
                if (roll.WarnLeft > 0f)
                    return false;
                roll.Car = stock.Take(DepotContent.Rolling);
                roll.Car.Root.SetPositionAndRotation(DepotPlan.Turntable + into * roll.Way + Vector3.up * DepotPlan.RailTop, Quaternion.LookRotation(-into));
                roll.Car.Root.gameObject.SetActive(true);
                Audio.Sfx.Play("train_horn", DepotPlan.StallMouth(roll.Stall), 0.8f, 1.3f);
                return false;
            }

            stall.Wanted = roll.Way > DepotPlan.ArenaRadius - RollHalfLength;
            Light(stall, stall.Wanted);
            float before = roll.Way;
            roll.Way -= RollSpeed * dt;
            Vector3 at = DepotPlan.Turntable + into * roll.Way + Vector3.up * DepotPlan.RailTop;
            roll.Car.MoveTo(at, 0f);
            bool moved = HitWith(roll, into, before, player);
            if (roll.Way > RollTo)
                return moved;

            CombatFx.Explosion(at + Vector3.up, 2.5f);
            Audio.Sfx.Play("press_slam", at);
            if (AbilityFx.OnScreen(at))
                CombatFx.Shake(0.4f);
            roll.Mark.Hide();
            stock.Return(roll.Car);
            roll.Car = null;
            roll.Stall = -1;
            return moved;
        }

        // Everybody once. Bosses stand their own trains.
        bool HitWith(Roll roll, Vector3 into, float before, Health player)
        {
            bool moved = false;
            var across = new Vector3(into.z, 0f, -into.x);
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || !body.TryGetComponent(out CharacterController _))
                    continue;
                Vector3 d = body.transform.position - DepotPlan.Turntable;
                float along = Vector3.Dot(d, into), off = Vector3.Dot(d, across);
                if (along > before + RollHalfLength || along < roll.Way - RollHalfLength - 0.3f || Mathf.Abs(off) > RollHalfWidth + 0.45f || d.y > 3f)
                    continue;
                if (body.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss)
                    continue;
                float side = off < 0f ? -1f : 1f;
                Vector3 p = body.transform.position + across * (side * (RollHalfWidth + 0.75f) - off);
                // the gates stay shut for bodies, so nobody is pushed in behind one
                Vector3 flat = p - DepotPlan.Turntable;
                flat.y = 0f;
                if (flat.magnitude > DepotPlan.ArenaRadius - 1f)
                    p -= flat.normalized * (flat.magnitude - DepotPlan.ArenaRadius + 1f);
                DepotParts.Move(body.transform, p);
                moved = true;
                if (roll.Hit.Contains(body))
                    continue;
                roll.Hit.Add(body);
                if (striker.Strike(body, RollDamage))
                {
                    KnockbackReceiver.Throw(body.gameObject, across * (side * 9f));
                    if (body == player)
                        CombatFx.Shake(0.7f);
                }
            }
            return moved;
        }

        static void TickDoor(Stall stall, float dt)
        {
            float target = stall.Wanted ? 1f : 0f;
            if (Mathf.Approximately(stall.Open, target))
                return;
            stall.Open = Mathf.MoveTowards(stall.Open, target, dt / DoorSeconds);
            if (stall.Left != null)
                stall.Left.rotation = Quaternion.AngleAxis(DoorDegrees * stall.Open, Vector3.up) * stall.LeftShut;
            if (stall.Right != null)
                stall.Right.rotation = Quaternion.AngleAxis(-DoorDegrees * stall.Open, Vector3.up) * stall.RightShut;
        }
    }
}
