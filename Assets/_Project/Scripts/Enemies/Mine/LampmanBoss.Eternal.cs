using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // Eternal Death, once, at half his health. It gets dark, the great rocks sink, stones with the tags of the missing break
    // out of the ground. He stands in the middle, nothing hurts him, and three times he looks at the player for five
    // seconds and then burns whatever he sees: only a stone in between helps, and it bursts. Then all is as before.
    // It runs in Update, not in the fight: he cannot see a player behind a stone, and it has to go on all the same.
    public sealed partial class LampmanBoss
    {
        const string GloomName = "lampman";
        const float WalkSpeed = 7f, Arrived = 0.5f, WalkLongest = 5f, Settle = 0.4f, StripFrom = 1.1f, StripLong = 3f;
        // in a place that is not his arena
        const int FewestStones = 3;
        static readonly float[] nearer = { 1f, 0.85f, 0.7f, 0.55f };
        static readonly float[] turns = { 0f, 15f, -15f, 30f, -30f };
        static readonly string[] calls = { "FORTY-ONE TAGS MISSING.", "I STILL SEE A LIGHT.", "LAST ONE FOR TODAY." };

        enum Death { None, Walk, Pause, Aim, Burn, Back }

        readonly List<LampmanStone> stones = new List<LampmanStone>();
        readonly List<LampmanStone> rocks = new List<LampmanStone>();
        readonly List<GroundMark> strips = new List<GroundMark>(), rings = new List<GroundMark>();
        readonly List<Vector3> open = new List<Vector3>();
        GroundMark sight;
        LampmanStone struck;
        Health prey;
        Death death;
        Vector3 middle, sees;
        float deathStart, pause, gloom, gloomGoal;
        int round, counted;
        bool due, risen;

        public bool InEternalDeath => death != Death.None && death != Death.Back;

        protected override void PhaseStarted(int phase) => due = true;

        void Turn(Death next)
        {
            death = next;
            deathStart = Time.time;
        }

        // True while it has him. Called in the fight, only here he may move.
        bool FightEternal(float dt)
        {
            if (due && death == Death.None)
            {
                if (Busy)
                    Break();
                BeginEternal();
            }
            if (!InEternalDeath)
                return false;
            if (death != Death.Walk)
            {
                Hold(prey != null ? prey.transform.position : transform.position + transform.forward, 2f, dt);
                return true;
            }
            Vector3 way = middle - transform.position;
            way.y = 0f;
            Self.AbilityFace(way, dt * 2f);
            Self.AbilityMove(way.magnitude > Arrived ? way.normalized * WalkSpeed : Vector3.zero);
            return true;
        }

        void BeginEternal()
        {
            prey = FindPrey();
            if (prey == null)
                return;
            due = false;
            DropAll();
            bool arena = gameObject.scene.name == MinePlan.SceneName && BossMath.FlatDistance(transform.position, MinePlan.BossHome) < MinePlan.BossLeash;
            middle = AbilityFx.GroundUnder(transform);
            if (arena)
                middle = new Vector3(MinePlan.BossHome.x, middle.y, MinePlan.BossHome.z);

            rocks.Clear();
            for (int i = 0; arena && i < MinePlan.ArenaRocks.Length; i++)
            {
                GameObject rock = GameObject.Find("Arena Rock " + i);
                if (rock != null)
                    rocks.Add(LampmanStone.Of(rock, MinePlan.ArenaRockRadius, MinePlan.ArenaRockHeight));
            }
            ClearStones();
            foreach (LampmanStone rock in rocks)
                rock.Sink(LampmanMath.SinkSeconds);
            // so that no ray meets a rock that is no longer there
            Physics.SyncTransforms();
            for (int i = 0; i < MinePlan.EternalStones.Length; i++)
            {
                Vector3 offset = MinePlan.EternalStones[i] - MinePlan.BossHome;
                offset.y = 0f;
                if (arena || FreeSpot(offset, out offset))
                    stones.Add(LampmanStone.Create(stone, middle + offset, MinePlan.StoneRadius, MinePlan.StoneHeight, 180f + Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg));
            }
            // nowhere to hide in this place: then there is nothing to hide from
            if (stones.Count < FewestStones)
            {
                ClearStones();
                foreach (LampmanStone rock in rocks)
                    rock.Set(true);
                rocks.Clear();
                plan.Reset();
                return;
            }

            round = 0;
            risen = false;
            gloomGoal = LampmanMath.Gloom;
            Self.KeepsTrack = true;
            Turn(Death.Walk);
            AbilityFx.Shout(Self, "LIGHTS OUT. ETERNAL DEATH.", AbilityFx.Danger);
            Sound("power_down", 0.8f);
            CombatFx.Shake(0.6f, 0.3f);
        }

        // A place as near to the plan as there is free ground here, with room behind it and apart from the others.
        bool FreeSpot(Vector3 offset, out Vector3 spot)
        {
            const float Room = MinePlan.StoneRadius + 1.4f;
            foreach (float share in nearer)
                foreach (float turn in turns)
                {
                    spot = LampmanMath.Turned(offset * share, turn);
                    float far = spot.magnitude, all = far + Room;
                    if (AbilityFx.FreeWay(middle + Vector3.up * 1.5f, spot / far, all, 0.6f) < all)
                        continue;
                    Vector3 at = middle + spot;
                    if (!Storeys.Sample(at + Vector3.up * 0.1f, middle.y, 0.6f, out Vector3 floor) || Mathf.Abs(floor.y - middle.y) > 0.6f)
                        continue;
                    bool apart = true;
                    foreach (LampmanStone other in stones)
                        apart &= BossMath.FlatDistance(other.Ground, at) > MinePlan.StoneRadius * 2f + 1.6f;
                    if (!apart)
                        continue;
                    spot.y = floor.y - middle.y;
                    return true;
                }
            spot = offset;
            return false;
        }

        static Health FindPrey()
        {
            IReadOnlyList<Health> all = Health.Active;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Team == Team.Player && !all[i].IsDead)
                    return all[i];
            return null;
        }

        void TickEternal(float dt)
        {
            foreach (LampmanStone s in stones)
                s.Tick(dt);
            foreach (LampmanStone r in rocks)
                r.Tick(dt);
            if (!Mathf.Approximately(gloom, gloomGoal))
            {
                gloom = Mathf.MoveTowards(gloom, gloomGoal, LampmanMath.Gloom / LampmanMath.GloomSeconds * dt);
                MineGloom.Ask(GloomName, gloom);
            }
            if (death == Death.None)
                return;
            float age = Time.time - deathStart;
            if (death == Death.Back)
            {
                if (age >= LampmanMath.SinkSeconds + 0.2f && gloom <= 0f)
                    StopEternal(true);
                return;
            }
            // over with him or gone: another time from the start
            if (prey == null || prey.IsDead || Leashed)
            {
                due = !(prey == null || prey.IsDead) || due;
                StopEternal(false);
                return;
            }

            Rising(age);
            switch (death)
            {
                case Death.Walk:
                    if (!risen || age < WalkLongest && BossMath.FlatDistance(transform.position, middle) > Arrived)
                        return;
                    if (BossMath.FlatDistance(transform.position, middle) > Arrived)
                        ToTheMiddle();
                    Next();
                    break;
                case Death.Pause:
                    Strips(age);
                    if (age < pause)
                        return;
                    counted = 0;
                    Turn(Death.Aim);
                    AbilityFx.Shout(Self, calls[Mathf.Min(round, calls.Length - 1)], AbilityFx.Danger);
                    Flash?.Flash(AbilityFx.Danger, LampmanMath.AimSeconds);
                    outfit?.Show(LampmanOutfit.Lamp.Red);
                    Show(BossMove.Warn);
                    break;
                case Death.Aim:
                    TakeAim(age);
                    break;
                case Death.Burn:
                    BurnDown(age);
                    break;
            }
        }

        // First the rings where they come, then the stones.
        void Rising(float age)
        {
            if (risen || death != Death.Walk)
                return;
            for (int i = 0; i < stones.Count; i++)
            {
                if (i >= rings.Count)
                    rings.Add(Keep(GroundMark.Disc(AbilityFx.Order)));
                rings[i].ShowDisc(stones[i].Ground, stones[i].Radius, age / LampmanMath.RiseWarn);
            }
            if (age < LampmanMath.RiseWarn)
                return;
            risen = true;
            foreach (GroundMark ring in rings)
                ring.Hide();
            foreach (LampmanStone s in stones)
                s.Rise(LampmanMath.RiseSeconds);
            CombatFx.Shake(0.7f, 0.3f);
            Sound("rubble_fall", 0.7f);
        }

        // Something held him up on the way: the stones are laid for the middle.
        void ToTheMiddle()
        {
            if (!TryGetComponent(out CharacterController body))
                return;
            CombatFx.SmokePuff(transform.position, 2f);
            body.enabled = false;
            transform.position = new Vector3(middle.x, middle.y + Storeys.CentreHeight * transform.lossyScale.y, middle.z);
            body.enabled = true;
            Physics.SyncTransforms();
            CombatFx.SmokePuff(transform.position, 2f);
        }

        // Long enough to get behind a stone from wherever the player is now.
        void Next()
        {
            open.Clear();
            foreach (LampmanStone s in stones)
                if (s.Stands)
                    open.Add(s.Ground);
            pause = Settle + LampmanMath.Pause(LampmanMath.WayToCover(prey.transform.position, middle, open, MinePlan.StoneRadius));
            Turn(Death.Pause);
        }

        void TakeAim(float age)
        {
            Strips(age);
            Look(out float free, out _);
            float share = Mathf.Clamp01(age / LampmanMath.AimSeconds);
            sight ??= Keep(GroundMark.Lane(AbilityFx.Danger));
            sight.ShowLane(AbilityFx.GroundUnder(transform), sees, Mathf.Lerp(0.25f, LampmanMath.DeathHalf * 2f, share), free, share);
            beam.Aim(Lens, End(sees, free), share);
            int count = LampmanMath.Count(age);
            if (count != counted)
            {
                counted = count;
                // over the player: the boss may be out of the picture
                BarkBubbles.Show(prey.transform, 1.6f, count.ToString(), count > 2 ? AbilityFx.Heat : AbilityFx.Danger, true);
                Sound("charge_beep", 1.5f - 0.15f * count);
            }
            if (age < LampmanMath.AimSeconds)
                return;
            struck = null;
            Turn(Death.Burn);
            Ignite(0.8f);
            BurnDown(0f);
        }

        // From the lamp to the player. True: something solid is in between. by: the stone, if it is one of his.
        bool Look(out float free, out LampmanStone by)
        {
            Vector3 eye = Eye, body = prey.transform.position;
            Vector3 way = body - eye;
            way.y = 0f;
            float far = way.magnitude;
            sees = far > 0.05f ? way / far : transform.forward;
            by = null;
            float nearest = float.PositiveInfinity;
            foreach (LampmanStone s in stones)
            {
                float at = BossMath.FlatDistance(eye, s.Ground);
                if (s.Stands && at < nearest && LampmanMath.Covered(eye, body, s.Ground, s.Radius))
                {
                    nearest = at;
                    by = s;
                }
            }
            free = AbilityFx.FreeWay(eye, sees, LampmanMath.BeamLength, 0.05f);
            if (by != null)
                free = Mathf.Min(free, nearest);
            return by != null || free < far - 0.3f;
        }

        // It stands longer than anybody can dodge, and follows him as long as it stands.
        void BurnDown(float age)
        {
            bool covered = Look(out float free, out LampmanStone by);
            if (by != null)
                struck = by;
            if (!covered)
            {
                Burn(prey, Eye, Mathf.Max(9999f, prey.Max * 100f));
                free = Mathf.Max(free, BossMath.FlatDistance(Eye, prey.transform.position));
            }
            beam.Burn(Lens, End(sees, free), LampmanMath.DeathHalf * 2.4f);
            sight?.Hide();
            // whoever of his own stands in it
            for (int i = Health.Active.Count - 1; i >= 0; i--)
                if (i < Health.Active.Count && Health.Active[i] is Health other && other != Body && other != prey && !other.IsDead
                    && BossMath.InLane(Eye, sees, other.transform.position, free, LampmanMath.DeathHalf))
                    Burn(other, Eye, Mathf.Max(9999f, other.Max * 100f));
            if (age < LampmanMath.DeathStands)
                return;

            beam.Off();
            outfit?.Show(LampmanOutfit.Lamp.Lit);
            Shows();
            if (struck != null)
            {
                struck.Shatter();
                Sound("rock_crack", 0.8f);
                CombatFx.Shake(0.5f, 0.25f);
            }
            HideStrips();
            if (prey == null || prey.IsDead)
            {
                StopEternal(false);
                return;
            }
            if (++round < LampmanMath.DeathShots)
                Next();
            else
                Over();
        }

        void Shows() => GetComponent<BossAnimator>()?.Finish();

        // The way it was: stones down, rocks up, light on, and from the first shots again.
        void Over()
        {
            foreach (LampmanStone s in stones)
                if (s.Stands)
                    s.Sink(LampmanMath.SinkSeconds);
            foreach (LampmanStone rock in rocks)
                rock.Rise(LampmanMath.SinkSeconds);
            gloomGoal = 0f;
            Self.KeepsTrack = false;
            Turn(Death.Back);
            plan.Reset();
            Sound("neon_on", 0.8f);
            AbilityFx.Shout(Self, "Still breathing? Then you do not count.", AbilityFx.Order);
            CallReserve(prey);
        }

        // Whatever happens, nothing of it stays: he dies, lets go, the player dies, the scene goes. atOnce: nobody ticks it on.
        void StopEternal(bool atOnce)
        {
            bool ran = death != Death.None;
            death = Death.None;
            // he may be dead and no longer tick: the light, the rocks and the stones do not wait for him
            gloom = gloomGoal = 0f;
            MineGloom.Ask(GloomName, 0f);
            foreach (LampmanStone rock in rocks)
                rock.Set(true);
            rocks.Clear();
            ClearStones();
            foreach (GroundMark ring in rings)
                ring.Hide();
            HideStrips();
            sight?.Hide();
            if (!ran)
                return;
            beam?.Off();
            if (Self != null)
                Self.KeepsTrack = false;
            if (atOnce || Body.IsDead)
                return;
            outfit?.Show(LampmanOutfit.Lamp.Lit);
            Shows();
            plan.Reset();
        }

        void ClearStones()
        {
            foreach (LampmanStone s in stones)
                s.Destroy();
            stones.Clear();
        }

        // Where one is safe, behind every stone that stands.
        void Strips(float age)
        {
            int n = 0;
            foreach (LampmanStone s in stones)
            {
                if (!s.Stands)
                    continue;
                if (n >= strips.Count)
                    strips.Add(Keep(GroundMark.Lane(AbilityFx.Current)));
                Vector3 away = s.Ground - middle;
                away.y = 0f;
                away.Normalize();
                strips[n++].ShowLane(s.Ground + away * StripFrom, away, (s.Radius - LampmanMath.ShadowMargin) * 2f, StripLong, 0.5f + 0.5f * Mathf.Sin(age * 6f));
            }
            for (; n < strips.Count; n++)
                strips[n].Hide();
        }

        void HideStrips()
        {
            foreach (GroundMark strip in strips)
                strip.Hide();
        }
    }
}
