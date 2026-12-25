using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // How the bosses move: their own standing, walking, attacks, roar, rage, hits and death over the ordinary
    // figure (CharacterMoves), what they carry in the left hand, and the small effects that go with it. Only for the eye:
    // the boss scripts say what happens and when, this shows it. It has no Update of its own and runs with the avatar, so
    // a sleeping boss costs nothing.
    [RequireComponent(typeof(EnemyAvatar))]
    public sealed class BossAnimator : MonoBehaviour
    {
        const string ClipSet = "BossClips";
        // grip of the left hand from the wrist while the arm hangs down (PALM in tools/blender/char_anim.py, Unity's axes)
        static readonly Vector3 PalmL = new Vector3(-0.003f, -0.05f, 0.012f);
        // the handle of the car door is here, seen from its origin (turned round: the origin from the handle)
        static readonly Vector3 DoorFromPalm = new Vector3(0f, -0.68f, 0.09f) * DoorSize;
        // a little smaller than on the Loader's back, so there is something to see of the man behind it
        const float DoorSize = 0.8f;

        // steps shake and raise dust only this close to the player
        const float DustWithin = 14f, ShakeWithin = 7f;
        const float StepEvery = 0.24f, StepShakeEvery = 0.4f;
        // this share of his health in a short time makes him stagger, at most every few seconds
        const float HeavyHit = 0.035f, HitEvery = 3.5f, PainFade = 0.05f;
        const float SpasmSeconds = 1.3f;

        static readonly Color Dust = new Color(0.52f, 0.45f, 0.35f);
        static readonly Color Straw = new Color(0.82f, 0.66f, 0.3f);

        RangedEnemy self;
        Health body;
        BossBase boss;
        IndustrialGear gear;
        CharacterVisual visual;
        CharacterMoves moves;
        MovePlayer player;
        Transform core;
        Vector3 coreSize;

        // share of the body each kind of standing has, smoothed
        float ready, carried, walking;
        float walkPhase, runPhase, deathAge;
        int lastStep;
        float nextDust, nextShake;
        float pain, lastHealth, nextHit;
        bool roared;
        // effects of the running move that are out already
        BossMove effectMove;
        int effects;
        float nextArc, spasmUntil = float.NegativeInfinity;

        // the thrown off mask
        Transform thrown;
        Vector3 thrownSpeed, thrownSpin;
        float thrownFloor;

        public BossMove Current => player != null ? player.Current : BossMove.None;

        void Awake()
        {
            self = GetComponent<RangedEnemy>();
            body = GetComponent<Health>();
            boss = GetComponent<BossBase>();
        }

        // Start: the avatar makes the figure in its Awake.
        void Start()
        {
            visual = GetComponent<EnemyAvatar>().Visual;
            var set = Resources.Load<CharacterClipSet>(ClipSet);
            if (boss == null || visual == null || set == null)
            {
                Debug.LogError("Boss animation is missing: run Dustline > Build Boss Clips.", this);
                return;
            }

            var names = new string[BossMoves.Count];
            for (int i = 0; i < names.Length; i++)
                names[i] = BossMoves.Clip(boss.Kind, (BossMove)i);
            moves = visual.AddMoves(set, names);
            if (moves == null)
                return;
            player = new MovePlayer(boss.Kind);
            moves.BeforePose = Pose;
            moves.AfterPose = Effects;

            gear = GetComponent<IndustrialGear>();
            if (gear != null)
            {
                // the hammer lies in the hand like a gun, the door hangs upright from its handle
                Hold("Hammer", PalmL, Quaternion.Euler(90f, 0f, 0f));
                Transform door = gear.Find("Shield");
                if (door != null && door.childCount > 0)
                    door.GetChild(0).localScale *= DoorSize;
                if (TryGetComponent(out ShieldPlate shield))
                    shield.Animated = Hold("Shield", PalmL + DoorFromPalm, Quaternion.identity);
                core = gear.Find("Core");
                if (core != null)
                    coreSize = core.localScale;
            }

            lastHealth = body.Current;
            body.Damaged += OnDamaged;
            self.OnFired += OnFired;
        }

        void OnDestroy()
        {
            if (player == null)
                return;
            body.Damaged -= OnDamaged;
            self.OnFired -= OnFired;
        }

        bool Hold(string part, Vector3 origin, Quaternion turn)
        {
            Transform held = gear.Find(part);
            // a block that stands in for a missing model stays where it is
            if (held == null || held.childCount == 0)
                return false;
            // the model may sit off the origin of its holder: the origin of the model is what counts
            visual.HoldLeft(held, origin - turn * held.GetChild(0).localPosition, turn);
            return true;
        }

        // ----- what the boss scripts say -----

        public void Play(BossMove move, float age = 0f)
        {
            if (player == null || body.IsDead || !player.Play(move, Time.time, age))
                return;
            effectMove = move;
            effects = 0;
            if (move == BossMove.Run)
                runPhase = 0f;
            if (move == BossMove.Rage && boss.Kind == BossKind.Dynamo)
                spasmUntil = Time.time + SpasmSeconds;
        }

        public void Interrupt() => player?.Interrupt();

        public void Finish() => player?.Finish();

        // Tears a worn piece off: it flies away, falls and lies there for a while. False if there is none.
        public bool ThrowOff(string part)
        {
            Transform piece = moves != null && gear != null ? gear.Find(part) : null;
            if (piece == null || thrown != null)
                return false;
            thrown = piece;
            thrown.SetParent(null, true);
            thrownFloor = AbilityFx.GroundUnder(transform).y + 0.08f;
            thrownSpeed = transform.forward * 1.6f - transform.right * 2.6f + Vector3.up * 5.5f;
            thrownSpin = new Vector3(420f, 160f, 260f);
            GetComponent<HitFlash>()?.Refresh();
            Destroy(thrown.gameObject, 15f);
            return true;
        }

        void OnFired(Health target) => Play(BossMove.Shot);

        void OnDamaged(Health hurt, DamageInfo info)
        {
            pain += Mathf.Max(0f, lastHealth - hurt.Current) / Mathf.Max(1f, hurt.Max);
            lastHealth = hurt.Current;
            if (pain < HeavyHit || Time.time < nextHit || player.Current != BossMove.None)
                return;
            pain = 0f;
            nextHit = Time.time + HitEvery;
            Play(BossMove.Hit);
        }

        // ----- every frame, before the clips -----

        void Pose(float dt)
        {
            float now = Time.time;
            bool dead = body.IsDead;
            if (dead)
            {
                if (player.Current != BossMove.Death)
                    player.Play(BossMove.Death, now);
                // unscaled, like the ordinary death: the raid freezes time on the death screen
                dt = Mathf.Max(dt, Time.unscaledDeltaTime);
                deathAge += dt;
            }
            else
            {
                // healing (on the leash) is no pain
                lastHealth = Mathf.Max(lastHealth, body.Current);
                pain = Mathf.Max(0f, pain - PainFade * dt);
                // once, at the first sight of the player; if an attack cuts it short he tries again after that
                if (!roared && self.IsEngaged && self.TargetIsPlayer)
                {
                    if (player.Current == BossMove.None)
                        Play(BossMove.Roar);
                    roared = player.Current == BossMove.Roar && player.Age(BossMove.Roar, now) > 0.6f;
                }
            }

            player.Tick(now, dt);

            BossKind kind = boss.Kind;
            float scale = visual.transform.lossyScale.x;
            float moving = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.7f, visual.Speed));
            // feet that catch up with a turn on the spot take small steps
            float stepping = 0.45f * visual.StepWeight;
            walking = Mathf.MoveTowards(walking, Mathf.Max(moving, stepping), dt * 6f);
            ready = Mathf.MoveTowards(ready, self.IsEngaged && !dead ? 1f : 0f, dt * 4f);
            carried = Mathf.MoveTowards(carried, boss.Carried && !dead ? 1f : 0f, dt * 2.5f);

            float cycles = moving < stepping ? 0.9f : Mathf.Min(visual.Speed / (BossMoves.Cycle(kind) * scale), 2.6f);
            walkPhase = walking > 0f ? walkPhase + (visual.Backwards ? -cycles : cycles) * dt : 0f;
            // the first strides go into the ground before he is up to speed
            runPhase += Mathf.Max(visual.Speed, 3f) / (BossMoves.Cycle(kind, true) * scale) * dt;

            // the ordinary standing and walking ...
            float link = Mathf.SmoothStep(0f, 1f, carried), aim = Mathf.SmoothStep(0f, 1f, ready);
            float stand = (1f - walking) * (1f - link);
            for (int i = 0; i < BossMoves.Count; i++)
                moves.Upper[i] = moves.Lower[i] = 0f;
            Loop(BossMove.Idle, stand * (1f - aim), now);
            Loop(BossMove.Aim, stand * aim, now);
            Loop(BossMove.Link, link, now);
            Loop(BossMove.Walk, walking * (1f - link), 0f);
            moves.Times[(int)BossMove.Walk] = Mathf.Repeat(walkPhase, 1f) * moves.Lengths[(int)BossMove.Walk];

            // ... and the moves over it
            float all = 0f;
            for (int i = (int)BossMove.Slam; i < BossMoves.Count; i++)
                all += Share(i);
            if (all <= 0f)
                return;
            float fit = 1f / Mathf.Max(1f, all);
            float upper = 0f, lower = 0f;
            for (int i = (int)BossMove.Slam; i < BossMoves.Count; i++)
            {
                float share = Share(i) * fit;
                if (share <= 0f)
                    continue;
                var move = (BossMove)i;
                BossMoves.TryGet(kind, move, out BossMoveInfo info);
                // whoever walks again walks out of the end of a blow; and small moves do not take her out of the air
                float legs = info.WholeBody ? 1f : (1f - walking) * (move == BossMove.Burst || move == BossMove.Rage ? 1f : 1f - link);
                moves.Upper[i] = share;
                moves.Lower[i] = share * legs;
                upper += share;
                lower += share * legs;
                float age = move == BossMove.Death ? deathAge : player.Age(move, now);
                moves.Times[i] = move == BossMove.Run
                    ? Mathf.Repeat(runPhase, 1f) * moves.Lengths[i]
                    : Mathf.Clamp(age, 0f, moves.Lengths[i]);
            }

            for (int i = (int)BossMove.Idle; i <= (int)BossMove.Link; i++)
            {
                moves.Upper[i] *= 1f - upper;
                moves.Lower[i] *= 1f - lower;
            }
        }

        float Share(int move) => moves.Has(move) ? Mathf.SmoothStep(0f, 1f, player.Weight((BossMove)move)) : 0f;

        void Loop(BossMove move, float weight, float now)
        {
            int i = (int)move;
            if (!moves.Has(i))
                return;
            moves.Upper[i] = moves.Lower[i] = weight;
            moves.Times[i] = Mathf.Repeat(now, moves.Lengths[i]);
        }

        // ----- every frame, after the clips -----

        void Effects(float dt)
        {
            Fall(dt);
            if (body.IsDead)
            {
                if (core != null)
                    core.localScale = coreSize * Mathf.Max(0f, 1f - deathAge * 0.6f);
                return;
            }

            float now = Time.time;
            Steps(now);
            BossMove move = player.Current;
            float age = move != BossMove.None ? player.Age(move, now) : 0f;
            if (boss.Kind == BossKind.Dynamo)
                Crackle(now, move, age);
            if (move == BossMove.None || move != effectMove)
                return;
            if (move == BossMove.Rage)
                Rage(age);
            else if (move == BossMove.Warn)
                Scrape(age);
            else if (move == BossMove.Roar && Due(age, 0, 0.42f) && Near(DustWithin))
                CombatFx.Shake(0.12f);
        }

        // True once, when the running move gets to its effect number index.
        bool Due(float age, int index, float at)
        {
            if (effects != index || age < at)
                return false;
            effects++;
            return true;
        }

        bool Near(float distance) => self.TargetIsPlayer && self.Target != null && BossMath.FlatDistance(transform.position, self.Target.transform.position) < distance;

        Vector3 Foot(float side) => AbilityFx.GroundUnder(transform) + transform.right * (side * 0.22f * visual.transform.lossyScale.x) + Vector3.up * 0.08f;

        // Dust under every heavy step, and the ground trembles a little next to him.
        void Steps(float now)
        {
            bool run = player.Current == BossMove.Run;
            int step = Mathf.FloorToInt((run ? runPhase : walkPhase) * 2f);
            if (step == lastStep)
                return;
            lastStep = step;
            // the Reaper, the Switchman and the Poacher walk without a sound, only a run raises dust
            if ((boss.Kind == BossKind.Reaper || boss.Kind == BossKind.Switchman || boss.Kind == BossKind.Poacher) && !run)
                return;
            if (now < nextDust || visual.Speed < 0.5f || (!run && (carried > 0.5f || walking < 0.6f)) || !Near(DustWithin))
                return;
            nextDust = now + StepEvery;
            CombatFx.Splinters(Foot((step & 1) == 0 ? -1f : 1f), DestructibleKind.Sandbag, Dust);
            if (now < nextShake || !Near(run ? DustWithin : ShakeWithin))
                return;
            nextShake = now + StepShakeEvery;
            CombatFx.Shake(run ? 0.12f : 0.05f);
        }

        // The Compactor digs his foot in twice before he runs.
        void Scrape(float age)
        {
            if (Due(age, 0, 0.3f) || Due(age, 1, 0.64f))
                CombatFx.Splinters(Foot(1f) - transform.forward * 0.3f, DestructibleKind.Sandbag, Dust);
        }

        void Rage(float age)
        {
            Vector3 chest = visual.Chest.position;
            switch (boss.Kind)
            {
                case BossKind.Foreman:
                    // the furnace in him: fire out of both shoulders
                    if (!Due(age, 0, 0.36f))
                        return;
                    for (int i = 0; i < 10; i++)
                        CombatFx.Flame(chest + transform.right * ((i % 2 == 0 ? -0.45f : 0.45f) + Random.Range(-0.15f, 0.15f)) + Vector3.up * Random.Range(0.1f, 0.6f), 1.3f);
                    CombatFx.Shake(0.25f, 0.1f);
                    break;
                case BossKind.Dynamo:
                    // it all comes back up through her
                    if (!Due(age, 0, 1.02f))
                        return;
                    Vector3 ground = AbilityFx.GroundUnder(transform);
                    for (int i = 0; i < 6; i++)
                        CombatFx.Arc(chest, ground + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 2.4f, AbilityFx.Current);
                    break;
                case BossKind.Reaper:
                    // straw bursts out of the coat
                    if (!Due(age, 0, 0.36f))
                        return;
                    for (int i = 0; i < 4; i++)
                        CombatFx.Splinters(chest + Quaternion.Euler(0f, i * 90f, 0f) * transform.forward * 0.4f, DestructibleKind.Sandbag, Straw);
                    CombatFx.Shake(0.2f, 0.1f);
                    break;
                case BossKind.Switchman:
                    // the lever comes down on the rail: sparks around his feet
                    if (!Due(age, 0, 0.36f))
                        return;
                    Vector3 rail = AbilityFx.GroundUnder(transform) + Vector3.up * 0.1f;
                    for (int i = 0; i < 6; i++)
                        CombatFx.Arc(rail + transform.forward * 0.8f, rail + Quaternion.Euler(0f, i * 60f, 0f) * transform.forward * 1.8f, AbilityFx.Heat);
                    CombatFx.Shake(0.2f, 0.1f);
                    break;
                case BossKind.Poacher:
                    // the butt of the rifle goes into the ground
                    if (Due(age, 0, 0.36f))
                        CombatFx.Shake(0.15f, 0.05f);
                    break;
                case BossKind.Lineman:
                case BossKind.Announcer:
                    // the current jumps out of the drum on his back, out of his microphone
                    if (!Due(age, 0, 0.36f))
                        return;
                    for (int i = 0; i < 6; i++)
                        CombatFx.Arc(chest, AbilityFx.GroundUnder(transform) + Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward * 1.8f, AbilityFx.Current);
                    CombatFx.Shake(0.25f, 0.1f);
                    break;
                case BossKind.Powderman:
                    // the box into the rock, and the whole wall answers
                    if (!Due(age, 0, 0.36f))
                        return;
                    CombatFx.Splinters(AbilityFx.GroundUnder(transform) + transform.forward * 0.7f + Vector3.up * 0.1f, DestructibleKind.Sandbag, Dust);
                    CombatFx.Shake(0.3f, 0.1f);
                    break;
                case BossKind.Bullnuss:
                    // the nut goes into his own floor
                    if (!Due(age, 0, 0.36f))
                        return;
                    CombatFx.Splinters(AbilityFx.GroundUnder(transform) + transform.forward * 0.9f + Vector3.up * 0.1f, DestructibleKind.Sandbag, Dust);
                    CombatFx.Shake(0.35f, 0.12f);
                    break;
                case BossKind.Paulingo:
                    // a bottle smashed at his own feet
                    if (!Due(age, 0, 0.36f))
                        return;
                    CombatFx.FireBurst(AbilityFx.GroundUnder(transform), 1.4f);
                    CombatFx.Shake(0.3f, 0.12f);
                    break;
                case BossKind.Dschungelmungel:
                    // everything that grew in him breaks out
                    if (!Due(age, 0, 0.36f))
                        return;
                    CombatFx.Rustle(transform.position);
                    CombatFx.Shatter(transform.position + Vector3.up * 0.4f, DestructibleKind.Sandbag, new Color(0.35f, 0.62f, 0.26f), 1.2f);
                    CombatFx.Shake(0.4f, 0.15f);
                    break;
                case BossKind.Compactor:
                case BossKind.Lampman:
                case BossKind.Weatherman:
                    // three times the door (his lamp) into the ground
                    if (!Due(age, 0, 0.3f) && !Due(age, 1, 0.58f) && !Due(age, 2, 0.86f))
                        return;
                    CombatFx.Splinters(AbilityFx.GroundUnder(transform) + transform.forward * 0.8f + Vector3.up * 0.1f, DestructibleKind.Sandbag, Dust);
                    CombatFx.Shake(0.15f, 0.05f);
                    break;
            }
        }

        // The Dynamo: her core beats, sparks jump while she gathers current, and the short circuit shakes her even when
        // the next shot has already begun.
        void Crackle(float now, BossMove move, float age)
        {
            bool gathers = move == BossMove.Burst && age < 1.4f || move == BossMove.Arc && age < 0.6f || now < spasmUntil;
            if (core != null)
                core.localScale = coreSize * (1f + 0.12f * Mathf.Sin(now * (gathers ? 38f : 5f)) + (gathers ? 0.35f : 0f));
            if (now < spasmUntil)
            {
                float k = 5f * Mathf.Clamp01((spasmUntil - now) / 0.3f);
                visual.Chest.localRotation *= Quaternion.Euler(k * Mathf.Sin(now * 83f), k * Mathf.Sin(now * 71f + 2f), k * Mathf.Sin(now * 97f + 1f));
                visual.Head.localRotation *= Quaternion.Euler(k * Mathf.Sin(now * 113f), k * Mathf.Sin(now * 89f + 1f), 0f);
            }
            if (!gathers || now < nextArc)
                return;
            nextArc = now + 0.16f;
            // from hand to hand, in the short circuit into the ground
            Vector3 to = move == BossMove.Arc || move == BossMove.Burst && Random.value < 0.5f
                ? visual.HandHold.position
                : AbilityFx.GroundUnder(transform) + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * 1.3f;
            CombatFx.Arc(visual.HandL.position, to, AbilityFx.Current);
        }

        void Fall(float dt)
        {
            if (thrown == null || thrownSpeed == Vector3.zero)
                return;
            thrownSpeed += Physics.gravity * dt;
            Vector3 p = thrown.position + thrownSpeed * dt;
            thrown.Rotate(thrownSpin * dt, Space.Self);
            if (p.y <= thrownFloor && thrownSpeed.y < 0f)
            {
                p.y = thrownFloor;
                // one small hop, then it lies
                thrownSpeed = thrownSpeed.y < -3f ? new Vector3(thrownSpeed.x * 0.4f, -thrownSpeed.y * 0.3f, thrownSpeed.z * 0.4f) : Vector3.zero;
                thrownSpin *= 0.4f;
            }
            thrown.position = p;
        }
    }
}
