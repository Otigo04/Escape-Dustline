using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // What a man alone in a jungle has: coconuts, his feet, a liana, his chest, roots, bananas and a vine.
    public sealed partial class DschungelmungelBoss
    {
        const float ChargeShove = 9f, SwingShove = 9f, StuckAfter = 0.25f, ChargeLongest = 2.2f, ChargeEnds = 0.35f, HugRest = 1f, DrumRest = 2.2f;

        MungelThings things;
        MungelGrove grove;
        MungelGertrude gertrude;
        MungelParrot parrot;
        MungelNuts nuts;
        MungelPeels peels;
        MungelRoots roots;
        MungelDrums drums;
        MungelMonsoon monsoon;
        MungelBushes bushes;
        MungelThrone throne;
        PaulingoShots shots;
        GroundMark lane, ring, whipMark;
        LineRenderer whip;
        MungelHold holding;
        Health held;
        readonly float[] gaps = new float[MungelMath.Beats], steps = new float[MungelMath.Beats];
        Vector3 from, to, last;
        float far, stuck, squeezed, nextSqueeze;
        int count, beat;
        // flies: he is meant to be up there. seated: the parrot knows his shoulder
        bool flies, seated;

        void MakeTools()
        {
            things = new MungelThings();
            grove = new MungelGrove(things, arena, postModel, blossomModelA, blossomModelB);
            if (arena.IsGrove)
                gertrude = MungelGertrude.Create(gertrudeModel, arena, gameObject);
            nuts = new MungelNuts(things, nutModel, goldModel, mangoModel, gameObject, () => transform.position + Vector3.up * (height + 0.4f), GoldenBack);
            peels = new MungelPeels(things, peelModel);
            roots = new MungelRoots(things, rootModel);
            drums = new MungelDrums(things);
            monsoon = new MungelMonsoon(things);
            bushes = new MungelBushes(things, bushModel);
            throne = new MungelThrone(things, vineModel, bulbModel);
            shots = new PaulingoShots(transform, ShotAt);
            lane = Keep(GroundMark.Lane(AbilityFx.Danger));
            ring = Keep(GroundMark.Disc(AbilityFx.Danger));
            whipMark = Keep(GroundMark.Sector(AbilityFx.Danger, MungelMath.WhipDegrees));
            whip = AbilityFx.Line("Whip", things.Root, new Color(0.4f, 0.66f, 0.24f), 0.14f, 12);
            whip.enabled = false;
            parrot = MungelParrot.Create(parrotModel, things.Root);
        }

        void TickTools(float dt)
        {
            if (!seated && outfit != null && outfit.Chest != null)
            {
                seated = true;
                parrot.SitOn(outfit.Chest, GetComponent<Characters.EnemyAvatar>().Visual.transform);
            }
            Vector3 watcher = Self.Target != null ? Self.Target.transform.position : transform.position;
            nuts.Tick(Self.Faction, dt);
            peels.Tick(gameObject, Self.Faction);
            roots.Tick(OnGround(transform.position), gameObject, Self.Faction, rootDamage * Power);
            drums.Tick(dt, watcher, gameObject, Self.Faction, drumDamage * Power);
            monsoon.Tick(dt, gameObject, Self.Faction, Power);
            bushes.Tick(watcher);
            shots.Tick();
        }

        // Everything that belongs to a running attack.
        void PutAway()
        {
            flies = false;
            roots?.HideWarning();
            drums?.Stop();
            bushes?.Wither();
            grove?.LetGo();
            if (whip != null)
                whip.enabled = false;
            LetGo();
            ShowHim();
            Dethrone();
        }

        void LetGo()
        {
            if (holding != null)
                holding.LetGo();
            holding = null;
            held = null;
        }

        // Nothing of the fight stays behind.
        void Clean()
        {
            ComeOut();
            nuts?.Clear();
            peels?.Clear();
            roots?.Clear();
            drums?.Clear();
            monsoon?.Clear();
            bushes?.Clear();
            grove?.HideLiana();
        }

        void DestroyTools()
        {
            shots?.Release();
            nuts?.Destroy();
            roots?.Destroy();
            drums?.Destroy();
            monsoon?.Destroy();
            throne?.Destroy();
            things?.Destroy();
            if (gertrude != null)
                Destroy(gertrude.gameObject);
        }

        // ----- shot at -----

        // One shot, one thing: what flies, the liana, the bushes, the parrot. The bulbs are bodies, any gun hits them.
        Vector3? ShotAt(Vector3 muzzle, Vector3 aim, float range)
        {
            if (Body.IsDead || Leashed || !Fighting)
                return null;
            Vector3 body = transform.position - muzzle;
            body.y = 0f;
            float toBody = Vector3.Angle(aim, body);

            Vector3? hit = nuts.Shot(muzzle, aim, range, hidden ? 180f : toBody);
            if (hit != null)
                return hit;
            if (attack == MungelAttack.Swing && flies && step != Step.Follow && Time.time - start >= MungelMath.SwingHangs)
            {
                hit = grove.Shot(muzzle, aim, range, toBody);
                if (hit != null)
                {
                    CutDown();
                    return hit;
                }
            }
            if (hidden && step == Step.Run)
            {
                int bush = bushes.Shot(muzzle, aim, range);
                if (bush < 0)
                    return null;
                Vector3 at = bushes.At(bush) + Vector3.up * 0.8f;
                if (bush == bushes.His)
                    foundOut = true;
                else
                    bushes.Break(bush);
                return at;
            }
            if (Away || !parrot.Sits || parrot.Offended)
                return null;
            Vector3 bird = parrot.At - muzzle;
            bird.y = 0f;
            if (bird.magnitude > range || !PaulingoMath.MeansBottle(Vector3.Angle(aim, bird), toBody) || !PaulingoShots.Sees(muzzle, parrot.At, transform))
                return null;
            Vector3 sat = parrot.At;
            if (!parrot.Shoo())
                return null;
            // he looks after him, unless he is already under way
            if (!IsStunned && !IsVaulting && (!Busy || step == Step.Warn && !fired))
            {
                if (Busy)
                    Break();
                looksUntil = Time.time + MungelMath.ParrotRest;
                Play(BossMove.Signal);
                AbilityFx.Shout(Self, "PEANUT! Come back!", AbilityFx.Current);
            }
            return sat;
        }

        // The golden nut is back.
        void GoldenBack()
        {
            if (Body.IsDead || Away)
                return;
            CombatFx.Shake(0.4f, 0.2f);
            Hit(goldenHit);
            if (!Body.IsDead && !IsStunned)
                Stagger(MungelMath.NutRest, false, "My own nut!");
        }

        void Hit(float damage) => Body.TakeDamage(new DamageInfo(damage, Team.Player, transform.position, Self.Target != null ? Self.Target.gameObject : null));

        // ----- the attacks -----

        void Begin(MungelAttack next, Health target)
        {
            if (next == MungelAttack.None)
                return;
            attack = next;
            fired = false;
            count = beat = 0;
            struck.Clear();
            Self.KeepsTrack = true;
            Go(Step.Warn);
            Vector3 player = OnGround(target.transform.position), here = OnGround(transform.position);
            direction = DirectionTo(player);
            bool speaks = parrot.Sits;
            if (speaks)
            {
                parrot.Speaks();
                PaulingoFire.Sound("peanut_call", "kestrel_call", transform.position, 1.6f, 0.6f);
            }
            float warn = MungelMath.DrumWarn;
            switch (next)
            {
                case MungelAttack.Coconuts:
                    warn = MungelMath.NutsWarn;
                    Play(BossMove.Throw);
                    break;
                case MungelAttack.Stampede:
                    warn = MungelMath.LaneWarn;
                    Play(BossMove.Warn);
                    PaulingoFire.Sound("mungel_stampede", "wolf_growl", transform.position, 0.7f);
                    break;
                case MungelAttack.Swing:
                    warn = MungelMath.SwingGo;
                    int post = MungelMath.Post(HarborPlan.LianaPosts, arena, here, player);
                    to = OnGround(arena.Clamp(HarborPlan.LianaPosts[Mathf.Max(0, post)], MungelMath.SwingIn));
                    Play(BossMove.Swing);
                    break;
                case MungelAttack.Drum:
                    for (int i = 0; i < steps.Length; i++)
                        steps[i] = Random.Range(-1f, 1f);
                    for (int i = 0; i < gaps.Length; i++)
                        gaps[i] = MungelMath.Gap(i, PaulingoMath.Bearing(here, player), steps);
                    drums.Begin(here, MungelMath.RingFar, Time.time + MungelMath.DrumWarn, gaps);
                    Play(BossMove.Drum);
                    break;
                case MungelAttack.Roots:
                    warn = MungelMath.RootsWarn;
                    Play(BossMove.Pound);
                    break;
                case MungelAttack.Peels:
                    warn = MungelMath.PeelsWarn;
                    Play(BossMove.Spin);
                    break;
                case MungelAttack.Whip:
                    warn = MungelMath.WhipWarn;
                    // lies still from the start: the free quarter is beside the player
                    direction = MungelMath.WhipWay(direction, Random.value < 0.5f ? -1f : 1f);
                    Play(BossMove.Whip);
                    break;
                case MungelAttack.Green:
                    warn = MungelMath.VanishAt;
                    Play(BossMove.Vanish);
                    break;
                case MungelAttack.Monsoon:
                    warn = MungelMath.RainCall;
                    Play(BossMove.Roar);
                    break;
                case MungelAttack.King:
                    warn = MungelMath.KingHop + MungelMath.VineWarn;
                    from = here;
                    flies = true;
                    // the hop is the second half of his jump
                    Play(BossMove.Leap, VaultMath.Land - MungelMath.KingHop);
                    break;
            }
            // without the parrot nobody says what it is; the ground still does
            AttackStarts(speaks ? tongue.Say(next, Phase) : Offended, AbilityFx.Danger, warn);
        }

        void Attack(Health target, float age, float dt)
        {
            switch (attack)
            {
                case MungelAttack.Coconuts: Coconuts(target, age, dt); break;
                case MungelAttack.Stampede: Stampede(target, age, dt); break;
                case MungelAttack.Swing: Swing(target, age, dt); break;
                case MungelAttack.Drum: Drum(target, age, dt); break;
                case MungelAttack.Roots: RootGarden(target, age, dt); break;
                case MungelAttack.Peels: BananaPeel(target, age, dt); break;
                case MungelAttack.Whip: VineWhip(target, age, dt); break;
                case MungelAttack.Green: GoneGreen(target, age, dt); break;
                case MungelAttack.Monsoon: RainySeason(target, age, dt); break;
                case MungelAttack.King: KingOfTheJungle(target, age, dt); break;
                default: End(); break;
            }
        }

        // ----- coconuts -----

        void Coconuts(Health target, float age, float dt)
        {
            Vector3 player = OnGround(target.transform.position);
            Hold(player, fired ? 0.4f : 2f, dt);
            if (!fired && age >= MungelMath.NutsWarn)
            {
                fired = true;
                int number = DschungelmungelPlan.Nuts(Phase), golden = Random.Range(0, number);
                float turn = Random.Range(0f, 360f);
                Vector3 hand = HandPosition + Vector3.up * 0.6f;
                for (int i = 0; i < number; i++)
                    nuts.Throw(hand, OnGround(arena.Clamp(MungelMath.NutSpot(i, number, player, turn), 0.5f)), MungelMath.NutFlight, MungelMath.NutRadius, nutDamage * Power, MungelMath.NutHigh, i == golden);
                PaulingoFire.Sound("mungel_throw", "grenade_throw", transform.position, 0.8f);
            }
            if (age >= MungelMath.NutsLength)
                End();
        }

        // ----- stampede -----

        void AimLane(Health target, Vector3 here)
        {
            direction = DirectionTo(target.transform.position);
            far = Mathf.Min(MungelMath.ChargeFar, arena.ToEdge(here, direction, MungelMath.ChargeEdge));
        }

        void Stampede(Health target, float age, float dt)
        {
            Vector3 here = OnGround(transform.position);
            if (step == Step.Warn)
            {
                if (age < MungelMath.LaneWarn - MungelMath.LaneLock || beat == 0)
                {
                    beat = 1;
                    AimLane(target, here);
                }
                Hold(transform.position + direction, 3f, dt);
                lane.ShowLane(here, direction, MungelMath.ChargeHalf * 2f, Mathf.Max(0.5f, far), age / MungelMath.LaneWarn);
                if (age < MungelMath.LaneWarn)
                    return;
                fired = true;
                from = last = here;
                stuck = 0f;
                struck.Clear();
                Go(Step.Run);
                Play(BossMove.Run);
                return;
            }
            if (step == Step.Follow)
            {
                Hold(target.transform.position, 0.5f, dt);
                if (age >= ChargeEnds)
                    End();
                return;
            }

            float speed = MungelMath.ChargeSpeed, left = far - BossMath.FlatDistance(from, here), pace = Mathf.Min(speed * dt, Mathf.Max(0f, left));
            lane.ShowLane(from, direction, MungelMath.ChargeHalf * 2f, Mathf.Max(0.5f, far), 1f);
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (struck.Contains(victim) || BullnussMath.ToSegment(at, last, here) > MungelMath.ChargeHalf || Blast.Shielded(here, victim))
                    continue;
                struck.Add(victim);
                Vector3 beside = Vector3.Cross(Vector3.up, direction);
                Strike(victim, here, chargeDamage, (direction * 0.5f + beside * (Vector3.Dot(at - here, beside) < 0f ? -1f : 1f)).normalized, ChargeShove);
            }
            if (gertrude != null && gertrude.Hungry && MungelMath.Meets(here, direction, pace, gertrude.Ground, MungelMath.SwallowReach) >= 0f)
            {
                IntoHerMouth();
                return;
            }
            if (peels.OnWay(here, direction, pace, out int peel) >= 0f)
            {
                peels.Take(peel);
                PaulingoFire.Sound("mungel_slip", "dodge_roll", here, 1.1f);
                CombatFx.Shake(0.4f, 0.2f);
                Stagger(MungelMath.SlipRest, true, "WAAAH!", direction * Mathf.Min(MungelMath.SlideFar, arena.ToEdge(here, direction, 1f)));
                return;
            }
            stuck = age > 0.1f && BossMath.FlatDistance(here, last) < speed * dt * 0.3f ? stuck + dt : 0f;
            last = here;
            if (left > 0.1f && age < ChargeLongest && stuck < StuckAfter)
            {
                Self.AbilityFace(direction, dt * 4f);
                Self.AbilityMove(direction * (Mathf.Min(speed, left / Mathf.Max(dt, 0.0001f)) / Mathf.Max(0.1f, Self.MovePace)));
                return;
            }
            lane.Hide();
            count++;
            if (count < DschungelmungelPlan.Charges(Phase))
            {
                // a new way, announced like the first one
                Go(Step.Warn);
                beat = 0;
                Play(BossMove.Warn);
                if (Flash != null)
                    Flash.Flash(AbilityFx.Danger, MungelMath.LaneWarn);
                return;
            }
            Go(Step.Follow);
        }

        // ----- liana -----

        // One clip from the ground to the ground: all three steps count from its start.
        void Swing(Health target, float age, float dt)
        {
            Vector3 player = OnGround(target.transform.position), here = OnGround(transform.position);
            if (step == Step.Warn)
            {
                // to the tree: the liana comes down to him
                if (age < MungelMath.SwingUp)
                {
                    from = here;
                    Hold(to, 3f, dt);
                    return;
                }
                if (!flies)
                    from = here;
                flies = true;
                if (age < MungelMath.SwingHangs)
                {
                    float gone = Mathf.InverseLerp(MungelMath.SwingUp, MungelMath.SwingHangs, age);
                    Self.AbilityFly(Vector3.Lerp(Stand(from), Stand(to), Mathf.SmoothStep(0f, 1f, gone)));
                    Self.AbilityFace(player - to, dt * 3f);
                    Lift(MungelMath.HangHeight(age));
                    return;
                }
                if (age < MungelMath.SwingAims || count == 0)
                {
                    count = 1;
                    direction = player - to;
                    direction.y = 0f;
                    direction = direction.sqrMagnitude > 0.01f ? direction.normalized : (arena.Centre - to).normalized;
                    far = MungelMath.SwingReach(arena, to, direction);
                }
                Self.AbilityFly(Stand(to));
                Self.AbilityFace(direction, dt * 3f);
                Lift(MungelMath.HangHeight(MungelMath.SwingHangs));
                grove.Hang(to + direction * (far * 0.5f) + Vector3.up * MungelMath.LianaHigh);
                grove.Draw(Hands, true);
                float share = Mathf.InverseLerp(MungelMath.SwingHangs, MungelMath.SwingGo, age);
                lane.ShowLane(to, direction, MungelMath.SwingHalf * 2f, far, share);
                ring.ShowDisc(to + direction * far, MungelMath.SwingRing, share);
                if (age < MungelMath.SwingGo)
                    return;
                fired = true;
                last = to;
                step = Step.Run;
                PaulingoFire.Sound("mungel_swing", "storm_gust", transform.position, 1.2f);
                return;
            }
            Vector3 lands = to + direction * far;
            if (step == Step.Run)
            {
                float t = (age - MungelMath.SwingGo) / (MungelMath.SwingLand - MungelMath.SwingGo);
                Vector3 now = to + direction * (far * MungelMath.SwingWay(t));
                Self.AbilityFly(Stand(now));
                Self.AbilityFace(direction, dt * 3f);
                Lift(MungelMath.SwingHeight(t));
                lane.ShowLane(to, direction, MungelMath.SwingHalf * 2f, far, 1f);
                ring.ShowDisc(lands, MungelMath.SwingRing, 1f);
                if (t < MungelMath.LetGo)
                    grove.Draw(Hands, true);
                else
                    grove.LetGo();
                foreach (Health victim in Others(gameObject))
                {
                    Vector3 at = victim.transform.position;
                    if (struck.Contains(victim) || BullnussMath.ToSegment(at, last, now) > MungelMath.SwingHalf || Blast.Shielded(now, victim))
                        continue;
                    struck.Add(victim);
                    Vector3 beside = Vector3.Cross(Vector3.up, direction);
                    Strike(victim, now, swingDamage, beside * (Vector3.Dot(at - now, beside) < 0f ? -1f : 1f), SwingShove);
                }
                last = now;
                if (t < 1f)
                    return;
                flies = false;
                Lift(0f);
                lane.Hide();
                ring.Hide();
                CombatFx.Shock(lands, MungelMath.SwingRing);
                CombatFx.Shake(0.6f, 0.3f);
                PaulingoFire.Sound("mungel_land", "crate_drop", lands, 0.6f);
                // whom the swing has hit already, the landing spares
                Circle(lands, MungelMath.SwingRing, landDamage, LandShove);
                step = Step.Follow;
                return;
            }
            Hold(player, 0.3f, dt);
            if (age >= MungelMath.SwingLength)
                End();
        }

        Vector3 Hands => transform.position + Vector3.up * (height + 0.95f * transform.lossyScale.y);

        // The liana is shot: he comes down where he is.
        void CutDown()
        {
            fired = true;
            grove.Cut();
            CombatFx.Shake(0.5f, 0.3f);
            PaulingoFire.Sound("mungel_liana_snaps", "trap_snap", transform.position, 1.2f);
            Stagger(MungelMath.LianaRest, true, "AAAAAAH!");
        }

        // ----- drums -----

        void Drum(Health target, float age, float dt)
        {
            Hold(target.transform.position, age < MungelMath.DrumWarn ? 1f : 0f, dt);
            while (beat < MungelMath.Beats && age >= MungelMath.BeatAt(beat))
            {
                fired = true;
                Vector3 here = OnGround(transform.position);
                CombatFx.Shock(here, 1.6f);
                CombatFx.Shake(0.35f, 0.15f);
                PaulingoFire.Sound("mungel_drum", "crate_drop", here, 0.5f + 0.04f * beat);
                if (beat == 0)
                    for (int i = 0; i < MungelMath.Fruits; i++)
                        nuts.Drop(OnGround(MungelMath.FruitSpot(i, arena, here, gaps[1], Random.value)), MungelMath.FruitFlight + 0.2f * i, fruitDamage * Power, i == MungelMath.Fruits - 1);
                beat++;
            }
            if (age < MungelMath.DrumLength)
                return;
            // the last rings are still under way
            rest = DrumRest;
            End();
        }

        // ----- roots -----

        void RootGarden(Health target, float age, float dt)
        {
            Vector3 here = OnGround(transform.position);
            if (!fired)
            {
                if (age < MungelMath.RootsWarn - 0.35f)
                    direction = DirectionTo(target.transform.position);
                Hold(transform.position + direction, 2f, dt);
                roots.Warn(here, direction, arena, age / MungelMath.RootsWarn);
                if (age < MungelMath.RootsWarn)
                    return;
                fired = true;
                roots.Come(here, direction, arena);
                CombatFx.Shake(0.45f, 0.25f);
                PaulingoFire.Sound("mungel_roots", "rubble_fall", here);
                return;
            }
            Hold(target.transform.position, 0.2f, dt);
            if (age >= MungelMath.RootsLength)
                End();
        }

        // ----- peels -----

        void BananaPeel(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.3f, dt);
            if (!fired && age >= MungelMath.PeelsWarn)
            {
                fired = true;
                Vector3 here = OnGround(transform.position), player = OnGround(target.transform.position);
                float turn = Random.Range(0f, 45f);
                for (int i = 0; i < MungelMath.Peels; i++)
                {
                    Vector3 at = MungelMath.PeelSpot(i, here, turn);
                    if (MungelMath.PeelFits(at, player, arena))
                        peels.Throw(i, transform.position + Vector3.up * 0.8f, at + Vector3.up * 0.03f);
                }
                PaulingoFire.Sound("mungel_peels", "grenade_throw", here, 1.2f);
            }
            if (age >= MungelMath.PeelsLength)
                End();
        }

        // ----- whip and hug -----

        void VineWhip(Health target, float age, float dt)
        {
            if (step == Step.Follow)
            {
                Hug(age, dt);
                return;
            }
            Vector3 here = OnGround(transform.position);
            Hold(transform.position + direction, held == null ? 1.5f : 0f, dt);
            if (!fired)
            {
                whipMark.ShowSector(here, direction, MungelMath.WhipReach, age / MungelMath.WhipWarn);
                if (age < MungelMath.WhipWarn)
                    return;
                fired = true;
                whipMark.Hide();
                PaulingoFire.Sound("mungel_whip", "trap_snap", here, 0.8f);
                CombatFx.Shake(0.35f, 0.2f);
                foreach (Health victim in Others(gameObject))
                {
                    Vector3 at = victim.transform.position;
                    if (!BossMath.InSector(here, direction, at, MungelMath.WhipReach, MungelMath.WhipDegrees) || Blast.Shielded(here, victim) || !AbilityFx.Hurt(victim, here, whipDamage * Power, gameObject, Self.Faction) || victim.IsDead || holding != null)
                        continue;
                    holding = MungelHold.Pull(victim, transform.position + DirectionTo(at) * MungelMath.HugAt, MungelMath.PullSeconds);
                    if (holding != null)
                        held = victim;
                }
                return;
            }
            float since = age - MungelMath.WhipWarn;
            WhipLine(since);
            if (held != null)
            {
                Self.AbilityFace(DirectionTo(held.transform.position), dt * 5f);
                if (since < MungelMath.PullSeconds)
                    return;
                whip.enabled = false;
                // something was in the way: he did not get here
                bool arrived = !held.IsDead && BossMath.FlatDistance(transform.position, held.transform.position) <= MungelMath.HugAt + 1.2f;
                holding = arrived ? MungelHold.Hug(held, MungelMath.HugLongest + 0.2f) : null;
                if (holding != null)
                {
                    squeezed = 0f;
                    nextSqueeze = MungelMath.HugEvery;
                    Go(Step.Follow);
                    Play(BossMove.Grab);
                    BarkBubbles.Show(held.transform, 2.3f, "ROLL, ROLL, ROLL!", AbilityFx.Order, true);
                    PaulingoFire.Sound("mungel_hug", "body_fall", transform.position, 0.8f);
                    return;
                }
                held = null;
            }
            if (age >= MungelMath.WhipLength)
                End();
        }

        // Runs round the three quarters, then back to him with whoever is on it.
        void WhipLine(float since)
        {
            const float Sweep = 0.28f;
            whip.enabled = since < Sweep || held != null;
            if (!whip.enabled)
                return;
            Vector3 hand = HandPosition, tip = held != null ? held.transform.position
                : OnGround(transform.position) + PowdermanMath.Turned(direction, MungelMath.WhipDegrees * (since / Sweep - 0.5f)) * MungelMath.WhipReach + Vector3.up * 0.5f;
            for (int i = 0; i < whip.positionCount; i++)
            {
                float t = i / (float)(whip.positionCount - 1);
                whip.SetPosition(i, Vector3.Lerp(hand, tip, t) + Vector3.up * (0.5f * Mathf.Sin(t * Mathf.PI) + 0.12f * Mathf.Sin(t * 14f + since * 30f)));
            }
        }

        // The hug: three struggles, or enough bullets in his belly, and he lets go.
        void Hug(float age, float dt)
        {
            bool gone = holding == null || held == null || held.IsDead || holding.Now != MungelHold.Mode.Hug;
            bool free = !gone && (holding.Struggles >= MungelMath.HugStruggles || squeezed >= MungelMath.HugBreaks);
            if (!gone && !free && age < MungelMath.HugLongest)
            {
                Hold(held.transform.position, 2f, dt);
                holding.Hold(transform.position + transform.forward * MungelMath.HugAt);
                if (age >= nextSqueeze)
                {
                    nextSqueeze += MungelMath.HugEvery;
                    AbilityFx.Hurt(held, transform.position, hugDamage * Power, gameObject, Self.Faction);
                }
                return;
            }
            Health victim = held;
            LetGo();
            if (victim != null && !victim.IsDead)
            {
                Vector3 way = DirectionTo(victim.transform.position);
                Push(victim, way, arena.Shove(victim.transform.position, way, 6f));
            }
            rest = HugRest;
            End();
            if (!free)
                return;
            Play(BossMove.Hit);
            AbilityFx.Shout(Self, "Nobody ever stays.", AbilityFx.Current);
        }
    }
}
