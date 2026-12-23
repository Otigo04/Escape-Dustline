using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // One of the crew: small, masked, a box of matches in the pocket. Comes over the edge of the plaza when Paulingo
    // whistles, keeps away and throws small bottles, and runs as soon as the fight is over. Only Paulingo brings them, and
    // never more than PaulingoCrew allows.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class Matchstick : EnemyAbility
    {
        [SerializeField] GameObject body;
        [SerializeField, Min(0f)] float throwDamage = 10f;

        public const float HopSeconds = 0.7f, Windup = 0.6f, Flight = 0.95f, ThrowEvery = 3.6f, PoolRadius = 1.5f, PoolSeconds = 3.5f;
        const float Near = 6.5f, Far = 9.5f, Margin = 1.5f, HopIn = 2.2f, HopHigh = 1.4f, ArmUp = 165f, Swing = 0.18f, EmptyHand = 0.9f, FleeSpeed = 6.5f, FleeLongest = 3f;

        CharacterVisual visual;
        CharacterController hull;
        PaulingoFire fire;
        PaulingoArena arena;
        GroundMark mark;
        Transform arm;
        GameObject bottle;
        Vector3 figureAt, hopWay;
        float born, nextThrow, windup, thrownAt = float.NegativeInfinity, side, fledAt, hopOut;
        bool joined, winding, flees;

        public bool Alive => !Body.IsDead && !flees;

        // Right after he was made.
        public void Join(PaulingoFire hisFire, in PaulingoArena place, Faction faction)
        {
            fire = hisFire;
            arena = place;
            joined = true;
            born = Time.time;
            nextThrow = born + HopSeconds + Random.Range(0.6f, 1.6f);
            side = Random.value < 0.5f ? -1f : 1f;
            Self.SetFaction(faction);
            hopWay = transform.position - arena.Centre;
            hopWay.y = 0f;
            hopWay = hopWay.sqrMagnitude > 0.01f ? hopWay.normalized : Vector3.forward;
        }

        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            mark = Keep(GroundMark.Disc(AbilityFx.Heat));
            TryGetComponent(out hull);
            if (visual == null)
                return;
            figureAt = visual.transform.localPosition;
            if (body != null)
            {
                Dictionary<string, Transform> bones = PaulingoDress.Undress(visual);
                PaulingoDress.Wear(visual, bones, body);
                visual.SetExtras();
                bones.TryGetValue("ArmR", out arm);
            }
            if (visual.HandHold != null && visual.HandHold.childCount > 0)
                bottle = visual.HandHold.GetChild(visual.HandHold.childCount - 1).gameObject;
            GetComponent<HitFlash>()?.Refresh();
        }

        // The fight is over: off, the way he came.
        public void Flee()
        {
            if (flees || Body.IsDead)
                return;
            Break();
            flees = true;
            fledAt = Time.time;
            hopOut = 0f;
            Self.enabled = false;
        }

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            if (!joined)
                return false;
            float now = Time.time;
            if (now - born < HopSeconds)
            {
                Hold(target.transform.position, 1f, dt);
                return true;
            }
            if (Busy)
            {
                Throw(target, now, dt);
                return true;
            }
            if (now >= nextThrow && AbilityFx.OnScreen(transform.position) && arena.Inside(target.transform.position, -PaulingoFire.Beyond))
            {
                Busy = winding = true;
                windup = now;
                Flash?.Flash(AbilityFx.Heat, Windup);
                Hold(target.transform.position, 1f, dt);
                return true;
            }
            Walk(target, distance, dt);
            return true;
        }

        void Walk(Health target, float distance, float dt)
        {
            Vector3 to = DirectionTo(target.transform.position);
            Vector3 way = distance < Near ? -to : distance > Far ? to : PowdermanMath.Turned(to, 90f * side) * 0.5f;
            Vector3 at = transform.position;
            if (!arena.Inside(at, Margin) || arena.ToEdge(at, way, Margin) < 0.6f)
            {
                // along the edge, never over it
                side = -side;
                way = Vector3.Lerp(PowdermanMath.Turned(to, 90f * side), (arena.Centre - at).normalized, 0.6f);
                way.y = 0f;
            }
            Self.AbilityFace(to, dt);
            Self.AbilityMove(Vector3.ClampMagnitude(way, 1f) * Self.Definition.MoveSpeed);
        }

        void Throw(Health target, float now, float dt)
        {
            Hold(target.transform.position, 1.5f, dt);
            Vector3 ground = AbilityFx.GroundUnder(target.transform);
            mark.ShowDisc(ground, PoolRadius, 0f);
            if (now - windup < Windup)
                return;
            fire.Throw(HandPosition + Vector3.up * 0.5f, ground, Flight, PoolRadius, throwDamage, PoolSeconds, 0.8f);
            PaulingoFire.Sound("paulingo_throw", "grenade_throw", transform.position, 1.25f, 0.6f);
            thrownAt = now;
            nextThrow = now + ThrowEvery * Random.Range(0.85f, 1.25f);
            Break();
        }

        protected override void Interrupt()
        {
            if (winding && Time.time - thrownAt > 0.01f)
                nextThrow = Mathf.Max(nextThrow, Time.time + 1f);
            winding = false;
        }

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            if (joined && fire == null)
                Flee();
            if (flees)
                Run(Time.deltaTime);
            else if (joined && visual != null)
                Hop(Mathf.Clamp01((Time.time - born) / HopSeconds));
        }

        // Only the figure: over the bollards at the edge.
        void Hop(float t)
        {
            Vector3 off = hopWay * (HopIn * (1f - t)) + Vector3.up * (4f * HopHigh * t * (1f - t));
            visual.transform.localPosition = figureAt + transform.InverseTransformVector(off);
        }

        void Run(float dt)
        {
            Vector3 way = transform.position - arena.Centre;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 720f * dt);
            if (hopOut <= 0f && (arena.ToEdge(transform.position, way, 1f) <= 0.1f || Time.time - fledAt > FleeLongest))
                hopOut = Time.time;
            if (hopOut > 0f)
            {
                float t = (Time.time - hopOut) / HopSeconds;
                hopWay = way;
                if (visual != null)
                    Hop(1f - Mathf.Clamp01(t));
                if (t >= 1f)
                    Destroy(gameObject);
                return;
            }
            if (hull != null && hull.enabled)
                hull.Move((way * FleeSpeed + Vector3.down * 4f) * dt);
        }

        // The arm goes up with the bottle and comes down with the throw, over whatever the figure does.
        void LateUpdate()
        {
            float now = Time.time, gone = now - thrownAt;
            if (bottle != null && bottle.activeSelf != (gone > EmptyHand && !flees))
                bottle.SetActive(!bottle.activeSelf);
            if (arm == null || Body.IsDead)
                return;
            float up = winding ? Mathf.SmoothStep(0f, 1f, (now - windup) / (Windup * 0.6f)) : gone < Swing ? 1f - gone / Swing : 0f;
            if (up > 0f)
                arm.rotation = Quaternion.AngleAxis(-ArmUp * up, transform.right) * arm.rotation;
        }
    }
}
