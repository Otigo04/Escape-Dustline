using System;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // Old Gertrude, the plant at the edge of the grove. Eats everything that comes too close: the ring on the ground is always
    // there while she is hungry. The player is chewed for a second and spat out again. The Dschungelmungel, when he runs into
    // her, stays for four seconds, his legs look out of her, and he flies back across the clearing.
    public sealed class MungelGertrude : MonoBehaviour
    {
        const float Idle = -4f, Yawn = -38f, Wide = -58f, Shut = 2f, Turn = 60f;

        MungelArena arena;
        GameObject boss;
        GroundMark ring;
        Transform look, top, legL, legR;
        Health near, chewed;
        float nearSince, chewUntil, satedUntil, mouth = Idle, swallowed = float.PositiveInfinity;
        bool full;
        Quaternion topRest, legRestL, legRestR;

        public bool Hungry => Time.time >= satedUntil && chewed == null && !full && !Tame;
        // He is dead: she is only a flower now.
        public bool Tame { get; private set; }
        public Vector3 Ground => transform.position;

        public static MungelGertrude Create(GameObject model, MungelArena arena, GameObject boss)
        {
            var go = new GameObject("Old Gertrude");
            Vector3 way = arena.Centre - arena.Gertrude;
            way.y = 0f;
            go.transform.SetPositionAndRotation(arena.Gertrude, Quaternion.LookRotation(way));
            var made = go.AddComponent<MungelGertrude>();
            made.arena = arena;
            made.boss = boss;
            made.Build(model);
            return made;
        }

        void Build(GameObject model)
        {
            look = new GameObject("Look").transform;
            look.SetParent(transform, false);
            if (model != null)
                PaulingoFire.Model(model, look);
            else
                EnemyAccents.Part(look, "Stand In", PrimitiveType.Capsule, Vector3.up * 1.5f, new Vector3(1.6f, 1.5f, 1.6f), AbilityFx.Gas);
            foreach (Transform t in look.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Anim_Top")
                    topRest = Rest(top = t);
                else if (t.name == "Anim_LegL")
                    legRestL = Rest(legL = t);
                else if (t.name == "Anim_LegR")
                    legRestR = Rest(legR = t);
            }
            Legs(0f);

            var stem = gameObject.AddComponent<CapsuleCollider>();
            stem.center = Vector3.up * 1.4f;
            stem.height = 2.8f;
            stem.radius = MungelMath.StemRadius;
            var block = gameObject.AddComponent<NavMeshObstacle>();
            block.shape = NavMeshObstacleShape.Capsule;
            block.center = Vector3.up;
            block.height = 2f;
            block.radius = MungelMath.BiteRadius;
            block.carving = true;
            ring = GroundMark.Disc(AbilityFx.Danger);
        }

        // As it is turned in the plant, whatever the axes of the file: negative round x is up for her jaw.
        Quaternion Rest(Transform part) => Quaternion.Inverse(look.rotation) * part.rotation;

        // The legs of the model look out from the start: without anybody in her they are folded away.
        void Legs(float size)
        {
            if (legL != null)
                legL.localScale = Vector3.one * Mathf.Max(0.001f, size);
            if (legR != null)
                legR.localScale = Vector3.one * Mathf.Max(0.001f, size);
        }

        // She has him.
        public void Swallow()
        {
            full = true;
            swallowed = Time.time;
            mouth = Shut;
            Legs(1f);
            CombatFx.Shake(0.6f, 0.3f);
            CombatFx.Rustle(transform.position + Vector3.up * 2f);
            PaulingoFire.Sound("gertrude_snap", "trap_snap", transform.position, 0.7f);
        }

        public void SpitOut()
        {
            if (!full)
                return;
            full = false;
            satedUntil = Time.time + MungelMath.SatedLong;
            mouth = Wide;
            Legs(0f);
            CombatFx.Shake(0.5f, 0.3f);
            CombatFx.Splinters(transform.position + transform.forward * 1.4f + Vector3.up * 2f, DestructibleKind.Sandbag, new Color(0.75f, 0.9f, 0.4f));
            PaulingoFire.Sound("gertrude_spit", "steam_chuff", transform.position, 0.8f);
        }

        // The fight begins anew: hungry again, nobody in her.
        public void Refresh()
        {
            Release();
            full = false;
            satedUntil = 0f;
            Legs(0f);
        }

        public void Calm()
        {
            Refresh();
            Tame = true;
            ring.Hide();
        }

        void Release()
        {
            if (chewed != null && chewed.TryGetComponent(out MungelHold hold) && hold.Now == MungelHold.Mode.Chewed)
                hold.LetGo();
            chewed = near = null;
        }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime, goal = Idle + 3f * Mathf.Sin(now * 1.7f);
            if (full)
            {
                // he kicks, she enjoys it
                goal = Shut - 7f * Mathf.Abs(Mathf.Sin((now - swallowed) * 5f));
                float kick = (now - swallowed) * 13f;
                if (legL != null)
                    legL.rotation = look.rotation * Quaternion.Euler(32f * Mathf.Sin(kick), 0f, 0f) * legRestL;
                if (legR != null)
                    legR.rotation = look.rotation * Quaternion.Euler(-32f * Mathf.Sin(kick), 0f, 0f) * legRestR;
            }
            else if (chewed != null)
            {
                goal = Shut - 12f * Mathf.Abs(Mathf.Sin(now * 9f));
                if (now >= chewUntil || chewed.IsDead)
                    SpitPlayer();
            }
            else if (Hungry)
            {
                goal = Watch(now, goal);
            }
            else if (!Tame && now > satedUntil - MungelMath.SatedLong + 1f)
            {
                // burps from time to time
                goal = Mathf.Repeat(now, 7f) < 0.3f ? -16f : 0f;
            }
            if (Hungry)
                ring.ShowDisc(new Vector3(transform.position.x, arena.Centre.y, transform.position.z), MungelMath.BiteRadius, near != null ? Mathf.Clamp01((now - nearSince) / MungelMath.BiteWarn) : 0f);
            else
                ring.Hide();
            mouth = Mathf.MoveTowards(mouth, goal, (goal > mouth && near == null ? 600f : 260f) * dt);
            if (top != null)
                top.rotation = look.rotation * Quaternion.Euler(mouth, 0f, 0f) * topRest;
            // sways, and her head goes after whoever is near
            Quaternion still = Quaternion.Euler(1.2f * Mathf.Sin(now * 1.1f), 0f, 1.5f * Mathf.Sin(now * 0.8f));
            if (near != null || chewed != null)
            {
                Vector3 to = (near != null ? near : chewed).transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    still = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(to) * still;
            }
            look.localRotation = Quaternion.RotateTowards(look.localRotation, still, Turn * 5f * dt);
        }

        // Who is in the ring? He has a moment to get out, then she snaps.
        float Watch(float now, float goal)
        {
            Health found = null;
            for (int i = 0; i < Health.Active.Count; i++)
            {
                Health who = Health.Active[i];
                if (who.gameObject != boss && who.Team == Team.Player && !who.IsDead && Reaches(who))
                    found = who;
            }
            if (found == null || found != near)
                nearSince = now;
            near = found;
            if (near == null)
                return goal;
            if (now - nearSince < MungelMath.BiteWarn)
                return Yawn;
            Health bitten = near;
            near = null;
            // a roll gets out of it
            if (bitten.IsInvulnerable || !AbilityFx.Hurt(bitten, new Vector3(transform.position.x, arena.Centre.y, transform.position.z), MungelMath.BiteDamage, boss != null ? boss : gameObject, Faction.None))
            {
                nearSince = now;
                return Shut;
            }
            mouth = Shut;
            CombatFx.Shake(0.45f, 0.2f);
            PaulingoFire.Sound("gertrude_snap", "trap_snap", transform.position, 0.8f);
            satedUntil = now + MungelMath.ChewPlayer + MungelMath.SatedShort;
            if (!bitten.IsDead && MungelHold.Chew(bitten, MungelMath.ChewPlayer + 0.3f) != null)
            {
                chewed = bitten;
                chewUntil = now + MungelMath.ChewPlayer;
            }
            return Shut;
        }

        bool Reaches(Health who) => BossMath.FlatDistance(who.transform.position, transform.position) <= MungelMath.BiteRadius && Mathf.Abs(who.transform.position.y - transform.position.y) < 2.5f;

        void SpitPlayer()
        {
            Health who = chewed;
            chewed = null;
            mouth = Wide;
            if (who == null || who.IsDead)
                return;
            Vector3 to = MungelMath.SpitSpot(arena, MungelMath.BiteRadius + MungelMath.SpitPlayer);
            MungelHold.Spit(who, to, MungelMath.SpitSeconds, MungelMath.SpitHigh);
            PaulingoFire.Sound("gertrude_spit", "steam_chuff", transform.position);
            CombatFx.Shake(0.3f, 0.2f);
        }

        void OnDisable() => Release();

        void OnDestroy() => ring?.Destroy();
    }
}
