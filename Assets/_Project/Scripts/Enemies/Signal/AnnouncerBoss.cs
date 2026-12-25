using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Announcer of the studio: reads out what is about to happen, and then it happens. Left side: that half is hit. Stand
    // still: only who moves is hit. Take cover: a wave from his feet. Behind armoured glass while he speaks, open in between.
    // At half his health the light goes out and three loudspeakers speak: the one that does not hiss and blinks in time is he.
    // What and when: AnnouncerPlan.
    public sealed class AnnouncerBoss : BossBase, IDamageModifier, IInvulnerable
    {
        [SerializeField, Min(0f)] float sideDamage = 34f;
        [SerializeField, Min(0f)] float stillDamage = 30f;
        [SerializeField, Min(0f)] float waveDamage = 40f;
        [SerializeField, Min(0f)] float dropDamage = 24f;

        static readonly Color OnAir = new Color(1f, 0.32f, 0.26f), Quiet = new Color(0.95f, 0.92f, 0.82f), Pane = new Color(0.6f, 0.86f, 1f, 0.2f);
        const float GlassWide = 2.2f, GlassHigh = 3f, GlassSpeed = 5f, DarkSpeed = 2.5f, Darkest = 0.8f, HeadRoom = 0.86f;

        readonly AnnouncerPlan plan = new AnnouncerPlan(n => Random.Range(0, n));
        readonly BossDrops drops = new BossDrops(4, OnAir, AnnouncerMath.DropRadius, AnnouncerMath.DropWarn);
        readonly SignalTarget[] speakers = new SignalTarget[AnnouncerArena.Speakers];

        AnnouncerOutfit outfit;
        BossFlight flight;
        Transform world, glass;
        GroundMark side, ring, safe, frame;
        RaidManager raid;
        System.Func<SkyState, SkyState> sky, innerSky;
        AnnouncerAttack attack, began;
        Vector3 line, lastSeen;
        float start, nextDrop, nextHiss, nextBeat, wrongFor, dark, shut;
        int real, news;
        bool struck, corrected, corrects, right, swung, hidden, lineman, weatherman, wasLeashed;

        public override BossKind Kind => BossKind.Announcer;
        protected override float[] PhaseAt => AnnouncerPlan.Phases;
        protected override float Rest => 0f;

        public bool IsInvulnerable => hidden;
        public bool IsHidden => hidden;
        public AnnouncerAttack Attack => attack;
        public SignalTarget RealSpeaker => attack == AnnouncerAttack.DeadAir ? speakers[real] : null;
        public IReadOnlyList<SignalTarget> Speakers => speakers;
        public float DamageFactor(in DamageInfo info) => AnnouncerMath.FactorOf(attack);

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out outfit);
            flight = new BossFlight(Self, Lift);
            Self.Relentless = true;
        }

        protected override void Start()
        {
            base.Start();
            world = new GameObject("Announcer World").transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(world.gameObject, gameObject.scene);
            bool arena = gameObject.scene.name == SignalPlan.SceneName && BossMath.FlatDistance(Home, AnnouncerArena.Home) < 6f;
            Vector3 centre = arena ? AnnouncerArena.Home : Home;
            centre.y = AbilityFx.GroundUnder(transform).y;
            for (int i = 0; i < speakers.Length; i++)
            {
                Vector3 at = AnnouncerArena.Speaker(centre, i, arena ? AnnouncerArena.SpeakerRing : 9f);
                speakers[i] = SignalTarget.Create<SignalTarget>("Voice " + (i + 1), world, at, Quaternion.LookRotation(centre - at), 1.3f, AnnouncerMath.SpeakerHealth, OnAir);
                speakers[i].Broken += OnSpeakerBroken;
            }
            glass = EnemyAccents.Part(world, "Armoured Glass", PrimitiveType.Cylinder, Vector3.zero, Vector3.one, Pane);
            glass.GetComponent<Renderer>().sharedMaterial = AbilityFx.Clear(Pane);
            glass.gameObject.SetActive(false);
            raid = RaidManager.Instance;
            if (raid != null)
                raid.EnemyDefeated += OnDefeated;
        }

        void OnDefeated(RangedEnemy enemy)
        {
            if (enemy == null || !enemy.TryGetComponent(out BossBase boss))
                return;
            lineman |= boss.Kind == BossKind.Lineman;
            weatherman |= boss.Kind == BossKind.Weatherman;
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            if (MayAttack)
                Begin(plan.Next(Time.time), target);
            if (!Busy)
                return false;
            float age = Time.time - start;
            if (AnnouncerMath.Glass(attack))
                Correct(age, target);
            switch (attack)
            {
                case AnnouncerAttack.Side: Side(age, dt); break;
                case AnnouncerAttack.Still: Still(target, age, dt); break;
                case AnnouncerAttack.Cover: Cover(target, age, dt); break;
                case AnnouncerAttack.DeadAir: DeadAir(target, age); break;
                default:
                    Hold(attack == AnnouncerAttack.News ? target.transform.position : transform.position, attack == AnnouncerAttack.News ? 1f : 0f, dt);
                    if (age >= AnnouncerMath.Busy(attack, false))
                        Through();
                    break;
            }
            return true;
        }

        void Begin(AnnouncerAttack next, Health target)
        {
            if (next == AnnouncerAttack.None)
                return;
            attack = began = next;
            start = Time.time;
            struck = corrected = swung = false;
            corrects = AnnouncerMath.Glass(next) && plan.Corrects();
            line = DirectionTo(target.transform.position);
            float warn = AnnouncerMath.Warn(next, corrects);
            switch (next)
            {
                case AnnouncerAttack.Side:
                    right = Random.value < 0.5f;
                    Announce(Said(SideName()), OnAir, warn, target);
                    Show(BossMove.Points);
                    break;
                case AnnouncerAttack.Still:
                    wrongFor = 0f;
                    Announce("Stand still.", Quiet, warn, target);
                    Show(BossMove.Signal);
                    break;
                case AnnouncerAttack.Cover:
                    Announce("Take cover.", AbilityFx.Danger, warn, target);
                    Show(BossMove.Signal);
                    break;
                case AnnouncerAttack.DeadAir:
                    Announce("Dead air.", Quiet, 0.3f, target);
                    GoesOffAir();
                    break;
                case AnnouncerAttack.News:
                    string[] lines = AnnouncerMath.Bulletin(raid != null ? raid.Kills : 0, SignalDirector.Current != null ? SignalDirector.Current.State.Off : 0, lineman, weatherman);
                    Announce(lines[news++ % lines.Length], Quiet, 0.3f, target);
                    break;
                default:
                    Announce("We will be right back.", Quiet, 0.3f, target);
                    break;
            }
            if (AnnouncerMath.Glass(next))
                Sound("charge_beep", right && next == AnnouncerAttack.Side ? 1.2f : 0.9f, 0.7f);
        }

        void Announce(string words, Color color, float warn, Health target)
        {
            AttackStarts("", color, warn);
            Say(words, color, target);
        }

        // His words are the fight, so they must be read: over his head, or over the listener when that is out of the picture.
        void Say(string words, Color color, Health target)
        {
            Camera eye = Camera.main;
            if (eye != null)
            {
                Vector3 at = eye.WorldToViewportPoint(transform.position + Vector3.up * (Self.HeadHeight + 0.6f));
                if (at.x < 0.12f || at.x > 0.88f || at.y < 0.1f || at.y > HeadRoom)
                {
                    BarkBubbles.Show(target.transform, 1.5f, words, color, true);
                    return;
                }
            }
            BarkBubbles.Show(transform, Self.HeadHeight, words, color, true);
        }

        // One in four is wrong: he says so, and there is time for the other thing.
        void Correct(float age, Health target)
        {
            if (!corrects || corrected || age < AnnouncerMath.CorrectAt)
                return;
            corrected = true;
            if (attack == AnnouncerAttack.Side)
                right = !right;
            wrongFor = 0f;
            string words = attack == AnnouncerAttack.Side ? SideName() : attack == AnnouncerAttack.Still ? "keep moving" : "come closer";
            Say("Correction: " + words + ".", AbilityFx.Current, target);
            Sound("charge_beep", 1.6f);
        }

        string SideName()
        {
            Vector3 hit = AnnouncerMath.SideOf(line, right);
            Transform eye = Camera.main != null ? Camera.main.transform : null;
            if (eye == null)
                return AnnouncerMath.SideName(hit.x, hit.z);
            Vector3 up = eye.forward + eye.up;
            up.y = 0f;
            return AnnouncerMath.SideName(Vector3.Dot(hit, eye.right), Vector3.Dot(hit, up.normalized));
        }

        static string Said(string words) => char.ToUpperInvariant(words[0]) + words.Substring(1) + ".";

        void Through()
        {
            plan.Done(began, Time.time);
            AttackEnds();
        }

        protected override void PhaseStarted(int phase) => plan.PhaseStarts(phase);

        // The swing of the stand ends in the blow.
        void Swing(BossMove move, float before, float left)
        {
            if (swung || left > before)
                return;
            swung = true;
            Show(move, before - left);
        }

        // ----- the three announcements -----

        void Side(float age, float dt)
        {
            float warn = AnnouncerMath.Warn(attack, corrects);
            Vector3 ground = AbilityFx.GroundUnder(transform), hit = AnnouncerMath.SideOf(line, right);
            Hold(transform.position + line, age < warn ? 1f : 0f, dt);
            side ??= Keep(GroundMark.Sector(OnAir, 180f));
            if (age < warn)
            {
                side.ShowSector(ground, hit, AnnouncerMath.SideReach, age / warn);
                Swing(BossMove.Sweep, 1f, warn - age);
                return;
            }
            if (!struck)
            {
                struck = true;
                side.Hide();
                Hits(ground, sideDamage, at => AnnouncerMath.SideHits(ground, hit, at), false);
                for (float r = 3f; r < AnnouncerMath.SideReach; r += 3.5f)
                    for (int a = -60; a <= 60; a += 40)
                        CombatFx.SmokePuff(ground + Quaternion.Euler(0f, a, 0f) * hit * r + Vector3.up * 0.5f, 0.9f);
                CombatFx.Shake(0.4f, 0.2f);
                Sound("explosion_far", 1.5f);
            }
            if (age >= warn + AnnouncerMath.EndSeconds)
                Through();
        }

        void Still(Health target, float age, float dt)
        {
            float warn = AnnouncerMath.Warn(attack, corrects), end = warn + AnnouncerMath.StillSeconds;
            Hold(target.transform.position, 0.6f, dt);
            Vector3 at = target.transform.position, feet = AbilityFx.GroundUnder(target.transform);
            Vector3 moved = at - lastSeen;
            lastSeen = at;
            moved.y = 0f;
            frame ??= Keep(GroundMark.Disc(Quiet));
            if (age < end)
                frame.ShowDisc(feet, 1.3f, age < warn ? age / warn : 1f);
            if (age < warn || dt <= 0f)
                return;
            if (age < end)
            {
                bool moves = moved.magnitude / dt > AnnouncerMath.StillSpeed;
                if (moves != corrects)
                    wrongFor += dt;
                if (struck || wrongFor < AnnouncerMath.StillGrace)
                    return;
                struck = true;
                Vector3 sky = at + Vector3.up * 9f;
                for (int i = 0; i < 3; i++)
                    CombatFx.Arc(sky, at, OnAir);
                AbilityFx.Hurt(target, AbilityFx.GroundUnder(transform), stillDamage, gameObject, Self.Faction);
                Sfx.Play("electric_zap", at, 1f, 0.8f);
                CombatFx.Shake(0.3f, 0.12f);
                return;
            }
            frame.Hide();
            if (age >= end + AnnouncerMath.EndSeconds)
                Through();
        }

        void Cover(Health target, float age, float dt)
        {
            float warn = AnnouncerMath.Warn(attack, corrects);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            Hold(target.transform.position, age < warn ? 0.6f : 0f, dt);
            ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
            safe ??= Keep(GroundMark.Disc(AbilityFx.Gas));
            if (age < warn)
            {
                ring.ShowDisc(ground, corrected ? AnnouncerMath.RingFar : AnnouncerMath.CoverReach, age / warn);
                if (corrected)
                    safe.ShowDisc(ground + Vector3.up * 0.04f, AnnouncerMath.RingNear, 1f);
                Swing(BossMove.Turn, 0.8f, warn - age);
                return;
            }
            if (!struck)
            {
                struck = true;
                ring.Hide();
                safe.Hide();
                bool shifted = corrected;
                Hits(ground, waveDamage, at => AnnouncerMath.WaveHits(BossMath.FlatDistance(ground, at), shifted), true);
                CombatFx.Shock(ground, shifted ? AnnouncerMath.RingFar : AnnouncerMath.CoverReach);
                CombatFx.Shake(0.5f, 0.25f);
                CombatFx.PlaySound(FxSynth.Sound.Explosion, ground, 0.8f, 0.8f);
            }
            if (age >= warn + AnnouncerMath.EndSeconds)
                Through();
        }

        // Everybody it reaches. covered: a wall in between saves him.
        void Hits(Vector3 ground, float damage, System.Func<Vector3, bool> reaches, bool covered)
        {
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim == Body || !reaches(victim.transform.position))
                    continue;
                float far = BossMath.FlatDistance(ground, victim.transform.position) - 0.6f;
                if (covered && far > 0f && AbilityFx.FreeWay(ground + Vector3.up, DirectionTo(victim.transform.position), far, 0.05f) < far)
                    continue;
                AbilityFx.Hurt(victim, ground, damage, gameObject, Self.Faction, 9f);
            }
        }

        // ----- dead air -----

        void GoesOffAir()
        {
            real = Random.Range(0, speakers.Length);
            nextDrop = Time.time + AnnouncerMath.DropFirst;
            nextHiss = nextBeat = Time.time + 0.5f;
            Hide(true);
            flight.TakeOff();
            CombatFx.SmokePuff(transform.position, 1.6f);
            for (int i = 0; i < speakers.Length; i++)
            {
                speakers[i].Beat = Mathf.PI * 2f / AnnouncerMath.DeadBeat;
                speakers[i].Charge();
            }
            Sound("steam_hiss", 0.5f);
        }

        void DeadAir(Health target, float age)
        {
            // he sits in the real one
            flight.Fly(flight.Middle(speakers[real].Ground), 0f);
            float now = Time.time;
            if (now >= nextBeat)
            {
                nextBeat = now + AnnouncerMath.DeadBeat;
                if (speakers[real].Charged)
                    Sfx.Play("charge_beep", speakers[real].Ground + Vector3.up, 0.5f, 0.7f);
            }
            if (now >= nextHiss)
            {
                nextHiss = now + AnnouncerMath.DeadHiss * Random.Range(0.6f, 1.2f);
                for (int i = 0; i < speakers.Length; i++)
                {
                    if (i == real || !speakers[i].Charged)
                        continue;
                    // out of time, crackling, and one sees it without sound too
                    speakers[i].Beat = Random.Range(9f, 30f);
                    Vector3 mouth = speakers[i].Ground + Vector3.up * 2.4f;
                    CombatFx.Arc(mouth, mouth + new Vector3(Random.Range(-0.8f, 0.8f), 0.6f, Random.Range(-0.8f, 0.8f)), Quiet);
                    Sfx.Play("steam_hiss", mouth, 0.5f, Random.Range(1.4f, 1.9f));
                }
            }
            if (now >= nextDrop && age < AnnouncerMath.DeadSeconds - AnnouncerMath.DropWarn)
            {
                nextDrop = now + AnnouncerMath.DropEvery;
                drops.Call(AbilityFx.GroundUnder(target.transform));
            }
            if (age < AnnouncerMath.DeadSeconds)
                return;
            OnTheAirAgain();
            AbilityFx.Shout(Self, "And we are back.", Quiet);
            Through();
        }

        void Dropped(Vector3 at)
        {
            CombatFx.Shock(at, AnnouncerMath.DropRadius);
            AbilityFx.HurtCircle(at, AnnouncerMath.DropRadius, dropDamage, gameObject, Self.Faction, 5f);
            Sfx.Play("explosion_far", at, 0.8f, 1.8f);
        }

        void OnSpeakerBroken(SignalTarget broke)
        {
            if (attack != AnnouncerAttack.DeadAir)
                return;
            Vector3 at = broke.Ground;
            CombatFx.Shatter(at + Vector3.up * 1.4f, DestructibleKind.Wood, new Color(0.4f, 0.43f, 0.46f), 1.2f);
            if (broke != speakers[real])
            {
                BarkBubbles.Show(broke.transform, 2.4f, "Wrong voice.", OnAir, true);
                nextDrop = Mathf.Min(nextDrop, Time.time + 0.3f);
                return;
            }
            OnTheAirAgain();
            attack = AnnouncerAttack.Open;
            start = Time.time;
            Show(BossMove.Stun);
            AbilityFx.Shout(Self, "We apologise for the... interruption.", AbilityFx.Current);
            CombatFx.Shake(0.4f, 0.2f);
        }

        void OnTheAirAgain()
        {
            foreach (SignalTarget speaker in speakers)
                if (speaker != null)
                    speaker.Quiet();
            flight?.Land();
            Hide(false);
        }

        void Hide(bool hide)
        {
            if (hidden == hide)
                return;
            hidden = hide;
            outfit?.Hide(hide);
        }

        // ----- glass and light -----

        void Glass(float dt)
        {
            bool closed = AnnouncerMath.Glass(attack) && !Body.IsDead;
            shut = Mathf.MoveTowards(shut, closed ? 1f : 0f, dt * GlassSpeed);
            if (glass.gameObject.activeSelf != shut > 0f)
                glass.gameObject.SetActive(shut > 0f);
            if (shut <= 0f)
                return;
            float high = GlassHigh * shut;
            // a cylinder is two metres high
            glass.position = AbilityFx.GroundUnder(transform) + Vector3.up * (high * 0.5f);
            glass.localScale = new Vector3(GlassWide, high * 0.5f, GlassWide);
        }

        void Light(float dt)
        {
            float goal = attack == AnnouncerAttack.DeadAir ? Darkest : 0f;
            if (Mathf.Approximately(dark, goal))
                return;
            dark = Mathf.MoveTowards(dark, goal, dt * DarkSpeed);
            Dim();
        }

        void Dim()
        {
            if (sky == null && dark > 0f)
            {
                innerSky = MapSky.Modifier;
                MapSky.Modifier = sky = Darker;
            }
            else if (sky != null && dark <= 0f)
            {
                if (MapSky.Modifier == sky)
                    MapSky.Modifier = innerSky;
                sky = null;
            }
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.Refresh();
        }

        SkyState Darker(SkyState s)
        {
            if (innerSky != null)
                s = innerSky(s);
            float left = 1f - dark;
            s.SunIntensity *= left;
            s.AmbientSky *= left;
            s.AmbientEquator *= left;
            s.AmbientGround *= left;
            return s;
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            Glass(Time.deltaTime);
            Light(Time.deltaTime);
            if (Body.IsDead)
                return;
            drops.Tick(Dropped);
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            if (Busy)
                Break();
            drops.Clear();
            plan.Reset();
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            OnTheAirAgain();
            attack = began = AnnouncerAttack.None;
        }

        protected override void Dead()
        {
            drops.Clear();
            AbilityFx.Shout(Self, "This was... the news.", Quiet);
        }

        protected override void OnDestroy()
        {
            if (raid != null)
                raid.EnemyDefeated -= OnDefeated;
            drops.Destroy();
            if (dark > 0f)
            {
                dark = 0f;
                Dim();
            }
            if (world != null)
                Destroy(world.gameObject);
            base.OnDestroy();
        }

        void Sound(string id, float pitch, float volume = 1f) => Sfx.Play(id, transform.position, volume, pitch);
    }
}
