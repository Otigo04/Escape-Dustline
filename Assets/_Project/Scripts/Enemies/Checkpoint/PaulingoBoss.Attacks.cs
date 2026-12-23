using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The ten attacks of Paulingo, and the things he does them with.
    public sealed partial class PaulingoBoss
    {
        const float ThrowEnds = 1.3f, FuseLongest = 4f, FuseEnds = 1f, StuckAfter = 0.2f, SackShove = 9f, ChargeShove = 9f, ChargeReach = 0.9f, ChargeLongest = 2f;
        const float ShotShove = 5f, RingCall = 0.42f, RingEnds = 1.25f, BurnRest = 1.2f, RainRest = 1.2f, LineEndReach = 1.4f, MeansHim = 3.5f, FlameEvery = 0.07f;

        readonly List<PaulingoHydrant> hydrants = new List<PaulingoHydrant>();
        readonly List<Vector3> path = new List<Vector3>(PaulingoLine.Longest);
        PaulingoFire fire;
        GetawayCar car;
        PaulingoLitter litter;
        PaulingoShots shots;
        Transform halo;
        GroundMark lane, cone, half;
        Health watched;

        Vector3 last;
        float stuck, nextFlame, side = 1f;
        int count, along;
        bool lit, struckLine, seen, locked, burning, struckAny;

        void MakeTools()
        {
            fire = PaulingoFire.Create(bottleModel, transform.lossyScale.x, gameObject, arena);
            car = GetawayCar.Create(carModel, fire, arena);
            litter = PaulingoLitter.Create();
            shots = new PaulingoShots(transform, ShotAt);
            lane = Keep(GroundMark.Lane(AbilityFx.Danger));
            cone = Keep(GroundMark.Sector(AbilityFx.Danger, PaulingoMath.HoldDegrees));
            half = Keep(GroundMark.Sector(AbilityFx.Danger, PaulingoMath.SackDegrees));
            halo = EnemyAccents.Part(fire.transform, "Glow", PrimitiveType.Sphere, Vector3.zero, Vector3.one, AbilityFx.Heat);
            Color warm = AbilityFx.Heat;
            warm.a = 0.45f;
            halo.GetComponent<Renderer>().sharedMaterial = AbilityFx.Clear(warm);
            halo.gameObject.SetActive(false);
            if (!arena.IsPlaza)
                return;
            float level = AbilityFx.GroundUnder(transform).y;
            foreach (Vector3 spot in CheckpointPlan.Hydrants)
            {
                var ground = new Vector3(spot.x, level + 1f, spot.z);
                ground.y = Storeys.GroundAt(ground, level);
                hydrants.Add(PaulingoHydrant.Create(hydrantModel, capModel, ground, arena.Centre, fire));
            }
        }

        void TickTools()
        {
            if (fire == null)
                return;
            fire.Power = Power;
            Health target = Self.Target;
            if (target != null && target.Team == Team.Player)
            {
                watched = target;
                shots.Watch(target);
            }
            fire.For(Self.Faction, watched);
            shots.Tick();

            bool glows = Glows;
            if (halo.gameObject.activeSelf != glows)
                halo.gameObject.SetActive(glows);
            if (glows)
            {
                halo.position = Bottle;
                halo.localScale = Vector3.one * (0.62f + 0.14f * Mathf.Sin(Time.time * 26f));
            }
            // the fire he runs into may come from far down the line
            if (attack == PaulingoAttack.Fuse && struckLine && OnBurningEnd())
                Backfire("My own petrol?!");
            if (Time.time < nextFlame)
                return;
            nextFlame = Time.time + FlameEvery;
            if (glows)
                CombatFx.Flame(Bottle + Vector3.up * 0.15f, 0.7f);
            bool hidden = outfit != null && outfit.Hidden;
            if (!hidden && (burning || Phase >= 2 && !IsStunned))
            {
                Vector3 at = AbilityFx.GroundUnder(transform) + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.1f, burning ? 2.2f : 0.7f), Random.Range(-0.45f, 0.45f));
                CombatFx.Flame(at, burning ? 1.2f : 0.7f);
                fire.Ember(at + Vector3.up * 0.4f);
            }
        }

        // What belongs to the attack that ends now. What is under way (bottles, fires, the car, the ring) goes on.
        void PutAway()
        {
            Unhide();
            if (outfit != null)
                outfit.EmptyHanded = false;
            burning = false;
            struckLine = false;
            // petrol nobody lit runs off
            if (fire != null && !fire.Petrol.Lit)
                fire.Petrol.Clear();
        }

        // Nothing of his is left on the plaza.
        void Clean()
        {
            fire?.Clear();
            car?.Stop();
            Dismiss();
            if (halo != null)
                halo.gameObject.SetActive(false);
            foreach (PaulingoHydrant hydrant in hydrants)
                if (hydrant != null)
                    hydrant.Fill();
        }

        void DestroyTools()
        {
            shots?.Release();
            Dismiss();
            foreach (PaulingoHydrant hydrant in hydrants)
                if (hydrant != null)
                    Destroy(hydrant.gameObject);
            if (car != null)
                Destroy(car.gameObject);
            if (litter != null)
                Destroy(litter.gameObject);
            if (fire != null)
                Destroy(fire.gameObject);
        }

        // ----- what the player shoots at -----

        Vector3 Bottle => outfit != null ? outfit.BottleAt : HandPosition;
        // wound up and still in his hand
        bool Glows => step == Step.Warn && (attack == PaulingoAttack.Molotov || attack == PaulingoAttack.Round) && Time.time - start > 0.12f;

        // Where this shot ends if it was meant for one of his things.
        Vector3? ShotAt(Vector3 muzzle, Vector3 aim, float range)
        {
            if (Body.IsDead || Leashed || !Fighting)
                return null;
            Vector3 body = transform.position - muzzle;
            body.y = 0f;
            float toBody = Vector3.Angle(aim, body);

            if (Glows)
            {
                Vector3 bottle = Bottle, to = bottle - muzzle;
                to.y = 0f;
                if (to.magnitude <= range && PaulingoMath.MeansBottle(Vector3.Angle(aim, to), toBody) && PaulingoShots.Sees(muzzle, bottle, transform))
                {
                    PaulingoFire.Sound("paulingo_bottle", "impact_glass", bottle);
                    fire.Burn(AbilityFx.GroundUnder(transform), 1.2f, 2f);
                    Backfire("My eyebrows!");
                    return bottle;
                }
            }
            int flying = fire.Shot(muzzle, aim, range, toBody);
            if (flying >= 0)
            {
                Vector3 at = fire.BottleAt(flying);
                fire.Burst(flying);
                return at;
            }
            // behind him, not at him
            if (attack == PaulingoAttack.Fuse && step != Step.Warn && !struckLine && fire.Petrol.Count > 2 && toBody > MeansHim)
            {
                float metre = PaulingoMath.Crossing(muzzle, aim, range, fire.Petrol.Points, PaulingoMath.LineStep);
                if (metre >= 0f)
                {
                    struckLine = true;
                    fire.Petrol.Ignite(metre, Time.time, PaulingoMath.LineBurns);
                    PaulingoFire.Sound("paulingo_line", "gas_leak", transform.position, 1.2f);
                    return fire.Petrol.Points[Mathf.Clamp(Mathf.RoundToInt(metre / PaulingoMath.LineStep), 0, fire.Petrol.Count - 1)];
                }
            }
            PaulingoHydrant best = null;
            float least = PaulingoMath.HydrantCone;
            foreach (PaulingoHydrant hydrant in hydrants)
            {
                if (hydrant == null || !hydrant.IsReady)
                    continue;
                Vector3 to = hydrant.Aim - muzzle;
                to.y = 0f;
                float angle = Vector3.Angle(aim, to);
                if (angle > least || angle > toBody || to.magnitude > range || !PaulingoShots.Sees(muzzle, hydrant.Aim, hydrant.transform))
                    continue;
                least = angle;
                best = hydrant;
            }
            if (best == null || !best.Open())
                return null;
            return best.Aim;
        }

        bool OnBurningEnd()
        {
            PaulingoLine line = fire.Petrol;
            return line.Count > 0 && line.ReachedEnd(Time.time) && BossMath.FlatDistance(line.Points[line.Count - 1], transform.position) < LineEndReach;
        }

        bool Soaked()
        {
            foreach (PaulingoHydrant hydrant in hydrants)
                if (hydrant != null && hydrant.Runs && BossMath.FlatDistance(hydrant.Ground, transform.position) <= PaulingoMath.WaterRadius)
                    return true;
            return false;
        }

        // ----- begin -----

        void Begin(PaulingoAttack next, Health target)
        {
            if (next == PaulingoAttack.None)
                return;
            attack = next;
            Go(Step.Warn);
            fired = lit = struckLine = seen = locked = struckAny = false;
            count = along = 0;
            stuck = rest = 0f;
            struck.Clear();
            direction = DirectionTo(target.transform.position);
            // he does not lose sight of somebody in the middle of it
            Self.KeepsTrack = true;
            switch (next)
            {
                case PaulingoAttack.Molotov:
                    AttackStarts("HAVE A DRINK!", AbilityFx.Heat, PaulingoMath.ThrowWarn);
                    Play(BossMove.Throw);
                    break;
                case PaulingoAttack.Round:
                    AttackStarts("THIS ROUND'S ON ME!", AbilityFx.Heat, PaulingoMath.FanWarn);
                    Play(BossMove.Fan);
                    break;
                case PaulingoAttack.Crew:
                    AttackStarts("BOYS! LIGHT IT UP!", AbilityFx.Order, PaulingoMath.WhistleCall);
                    Play(BossMove.Whistle);
                    break;
                case PaulingoAttack.Fuse:
                    AttackStarts("CATCH ME IF YOU CAN!", AbilityFx.Heat, PaulingoMath.FuseWarn);
                    Play(BossMove.Run);
                    break;
                case PaulingoAttack.SmokeSack:
                    AttackStarts("NOW YOU SEE ME...", AbilityFx.Order, PaulingoMath.SmokeBurst);
                    Play(BossMove.Vanish);
                    break;
                case PaulingoAttack.HoldUp:
                    AttackStarts("HANDS UP!", AbilityFx.Danger, PaulingoMath.HoldWarn);
                    Play(BossMove.HoldUp);
                    break;
                case PaulingoAttack.Getaway:
                    AttackStarts("WHERE'S MY RIDE?", AbilityFx.Danger, PaulingoMath.SignalCall);
                    Play(BossMove.Signal);
                    break;
                case PaulingoAttack.Ring:
                    AttackStarts("NOBODY LEAVES!", AbilityFx.Danger, RingCall);
                    Play(BossMove.Roar);
                    break;
                case PaulingoAttack.BurningMan:
                    AttackStarts("NOW I'M WARM!", AbilityFx.Danger, PaulingoMath.BurnWarn);
                    Play(BossMove.Burst);
                    break;
                case PaulingoAttack.LastCall:
                    AttackStarts("LAST CALL!", AbilityFx.Danger, PaulingoMath.CrateWarn);
                    Play(BossMove.Crate);
                    break;
            }
        }

        void Attack(Health target, float age, float dt)
        {
            switch (attack)
            {
                case PaulingoAttack.Molotov: Molotov(target, age, dt); break;
                case PaulingoAttack.Round: Round(target, age, dt); break;
                case PaulingoAttack.Crew: Whistle(target, age, dt); break;
                case PaulingoAttack.Fuse: Fuse(target, age, dt); break;
                case PaulingoAttack.SmokeSack: SmokeAndSack(target, age, dt); break;
                case PaulingoAttack.HoldUp: HoldUp(target, age, dt); break;
                case PaulingoAttack.Getaway: Getaway(target, age, dt); break;
                case PaulingoAttack.Ring: Ring(target, age, dt); break;
                case PaulingoAttack.BurningMan: BurningMan(target, age, dt); break;
                case PaulingoAttack.LastCall: LastCall(target, age, dt); break;
            }
        }

        void ThrowSound() => PaulingoFire.Sound("paulingo_throw", "grenade_throw", transform.position, 0.9f);

        // ----- bottles -----

        void Molotov(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (step == Step.Follow)
            {
                // the next one is out of his belt already
                if (count < PaulingoPlan.Molotovs(Phase) && age >= PaulingoMath.ThrowAgain - PaulingoMath.ThrowWarn)
                {
                    Go(Step.Warn);
                    Flash?.Flash(AbilityFx.Heat, PaulingoMath.ThrowWarn);
                    Play(BossMove.Throw);
                }
                else if (age >= ThrowEnds - PaulingoMath.ThrowWarn)
                {
                    End();
                }
                return;
            }
            if (age < PaulingoMath.ThrowWarn)
                return;
            fire.Throw(Bottle, AbilityFx.GroundUnder(target.transform), PaulingoMath.Flight, PaulingoMath.PoolRadius, bottleDamage * Power, PaulingoMath.PoolSeconds);
            ThrowSound();
            fired = true;
            count++;
            Go(Step.Follow);
        }

        void Round(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (step == Step.Follow)
            {
                if (age >= PaulingoMath.FanLength - PaulingoMath.FanWarn - 0.1f)
                    End();
                return;
            }
            if (age < PaulingoMath.FanWarn)
                return;
            Vector3 ground = AbilityFx.GroundUnder(target.transform), aimed = runner.Straight(ground, PaulingoMath.Flight);
            aimed.y = ground.y;
            int bottles = PaulingoPlan.RoundBottles(Phase);
            for (int i = 0; i < bottles; i++)
                fire.Throw(Bottle, PaulingoMath.FanSpot(i, bottles, transform.position, aimed), PaulingoMath.Flight, PaulingoMath.FanRadius, roundDamage * Power, PaulingoMath.PoolSeconds);
            ThrowSound();
            fired = true;
            Go(Step.Follow);
        }

        // ----- the crew -----

        void Whistle(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.6f, dt);
            if (!fired && age >= PaulingoMath.WhistleCall)
            {
                fired = true;
                PaulingoFire.Sound("paulingo_whistle", "shift_whistle", transform.position, 1.3f);
                for (int i = 0; i < PaulingoCrew.PerCall; i++)
                    SendIn(PaulingoMath.CrewSpot(i, arena, target.transform.position, Random.value));
            }
            if (age >= PaulingoMath.WhistleLength - 0.1f)
                End();
        }

        // ----- the wet line -----

        void Fuse(Health target, float age, float dt)
        {
            switch (step)
            {
                case Step.Warn:
                    Hold(target.transform.position, 1f, dt);
                    if (age < PaulingoMath.FuseWarn)
                        return;
                    fired = true;
                    side = runner.Turn < 0f ? 1f : runner.Turn > 0f ? -1f : -side;
                    Vector3 ground = AbilityFx.GroundUnder(transform);
                    PaulingoMath.FusePath(ground, target.transform.position, side, arena, path);
                    fire.Petrol.Clear();
                    fire.Petrol.Add(ground);
                    last = transform.position;
                    Go(Step.Run);
                    PaulingoFire.Sound("paulingo_petrol", "gas_leak", transform.position, 0.8f);
                    return;

                case Step.Run:
                    Vector3 at = transform.position;
                    while (along < path.Count && BossMath.FlatDistance(at, path[along]) < 0.8f)
                        along++;
                    Vector3 wet = fire.Petrol.Points[fire.Petrol.Count - 1];
                    bool room = true;
                    while (room && BossMath.FlatDistance(wet, at) >= PaulingoMath.LineStep)
                    {
                        wet = Vector3.MoveTowards(wet, new Vector3(at.x, wet.y, at.z), PaulingoMath.LineStep);
                        room = fire.Petrol.Add(wet);
                    }
                    float speed = PaulingoMath.FuseSpeed * PaulingoPlan.Tempo(Missing);
                    if (along >= path.Count || !room || Stuck(speed, dt) || age > FuseLongest)
                    {
                        Go(Step.Follow);
                        Play(BossMove.Fuse);
                        return;
                    }
                    Rush(DirectionTo(path[along]), speed, dt);
                    return;

                default:
                    Hold(target.transform.position, 0.5f, dt);
                    if (!lit && age >= PaulingoMath.FuseLight)
                    {
                        lit = true;
                        // it shines first, then it goes up from his end
                        if (!struckLine)
                            fire.Petrol.Ignite((fire.Petrol.Count - 1) * PaulingoMath.LineStep, Time.time + PaulingoMath.FuseShine, PaulingoMath.LineBurns);
                    }
                    if (age >= FuseEnds)
                        End();
                    return;
            }
        }

        void Rush(Vector3 way, float speed, float dt)
        {
            Self.AbilityFace(way, dt * 4f);
            Self.AbilityMove(way * (speed / Mathf.Max(0.1f, Self.MovePace)));
        }

        // Did he hardly get on for a moment? Something is in his way.
        bool Stuck(float speed, float dt)
        {
            float moved = BossMath.FlatDistance(transform.position, last);
            stuck = Time.time - start > 0.1f && moved < speed * dt * 0.3f ? stuck + dt : 0f;
            last = transform.position;
            return stuck >= StuckAfter;
        }

        // ----- smoke and sack -----

        void Unhide()
        {
            if (outfit != null && outfit.Hidden)
            {
                outfit.Hide(false);
                fire?.Smoke(AbilityFx.GroundUnder(transform), 12, 0.6f);
            }
            Bar(true);
        }

        void Bar(bool on)
        {
            if (!TryGetComponent(out EnemyHealthBar bar) || bar.enabled == on)
                return;
            bar.enabled = on;
            Canvas canvas = bar.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
                canvas.enabled = on;
        }

        void SmokeAndSack(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform), player = target.transform.position;
            switch (step)
            {
                case Step.Warn:
                    Hold(player, 1f, dt);
                    if (age < PaulingoMath.SmokeBurst)
                        return;
                    fired = true;
                    seen = false;
                    fire.Smoke(ground, 24, 1f);
                    PaulingoFire.Sound("paulingo_smoke", "steam_burst", transform.position, 0.7f);
                    outfit?.Hide(true);
                    Bar(false);
                    side = Random.value < 0.5f ? 1f : -1f;
                    litter.Begin(ground);
                    last = transform.position;
                    Go(Step.Run);
                    return;

                case Step.Run:
                    if (seen)
                    {
                        // a bullet found him: the trick is over
                        AbilityFx.Shout(Self, "Ow! How did you...", AbilityFx.Current);
                        rest = 1f;
                        End();
                        return;
                    }
                    Vector3 goal = PaulingoMath.SmokeSpot(last, player, arena, side);
                    litter.Step(ground);
                    if (age < PaulingoMath.SmokeLongest && BossMath.FlatDistance(goal, transform.position) > 0.6f)
                    {
                        Walk(goal, PaulingoMath.SmokeSpeed, dt);
                        return;
                    }
                    Unhide();
                    direction = DirectionTo(player);
                    transform.rotation = Quaternion.LookRotation(direction);
                    Flash?.Flash(AbilityFx.Danger, PaulingoMath.SackWarn);
                    AbilityFx.Shout(Self, "...NOW YOU DON'T!", AbilityFx.Danger);
                    Go(Step.Follow);
                    Play(BossMove.Sweep);
                    return;

                default:
                    if (!struckAny && age < PaulingoMath.SackWarn - PaulingoMath.SackLock)
                        direction = DirectionTo(player);
                    Hold(transform.position + direction, 2f, dt);
                    if (!struckAny)
                        half.ShowSector(ground, direction, PaulingoMath.SackReach, age / PaulingoMath.SackWarn);
                    if (!struckAny && age >= PaulingoMath.SackWarn)
                    {
                        struckAny = true;
                        half.Hide();
                        Swing(ground);
                    }
                    if (age >= PaulingoMath.SackLength - 0.1f)
                        End();
                    return;
            }
        }

        void Swing(Vector3 ground)
        {
            bool hit = false;
            foreach (Health victim in Others(gameObject))
                if (BossMath.InSector(ground, direction, victim.transform.position, PaulingoMath.SackReach, PaulingoMath.SackDegrees))
                    hit |= Strike(victim, ground, sackDamage, BlastMath.ThrowDirection(ground, victim.transform.position, direction), SackShove);
            PaulingoFire.Sound("paulingo_sack", hit ? "sled_hit" : "loot_rummage", transform.position);
            CombatFx.Shake(hit ? 0.5f : 0.15f, hit ? 0.25f : 0.05f);
            if (!hit)
                litter.Spill(ground, direction);
        }

        // ----- hands up -----

        void HoldUp(Health target, float age, float dt)
        {
            float shot = count == 0 ? PaulingoMath.HoldWarn : PaulingoMath.HoldSecond;
            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (count < 2)
            {
                if (age < shot - PaulingoMath.HoldLock)
                    direction = DirectionTo(target.transform.position);
                float from = count == 0 ? 0f : PaulingoMath.HoldWarn;
                cone.ShowSector(ground, direction, PaulingoMath.HoldReach, Mathf.InverseLerp(from, shot, age));
            }
            Hold(transform.position + direction, 2f, dt);
            if (count < 2 && age >= shot)
            {
                count++;
                fired = true;
                Discharge(ground);
                if (count == 1)
                    direction = DirectionTo(target.transform.position);
                else
                    cone.Hide();
            }
            if (age >= PaulingoMath.HoldLength - 0.1f)
                End();
        }

        void Discharge(Vector3 ground)
        {
            Vector3 muzzle = Bottle + direction * 0.7f;
            for (int i = 0; i < 4; i++)
                CombatFx.Flame(muzzle + direction * (i * 0.35f), 0.9f);
            CombatFx.Shake(0.4f, 0.2f);
            PaulingoFire.Sound("paulingo_shotgun", "shot_sawedoff", transform.position);
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (!BossMath.InSector(ground, direction, at, PaulingoMath.HoldReach, PaulingoMath.HoldDegrees))
                    continue;
                float far = BossMath.FlatDistance(ground, at);
                Vector3 way = DirectionTo(at);
                // lead does not go through walls
                if (AbilityFx.FreeWay(ground + Vector3.up * 1.1f, way, far, 0.05f) < far - 0.4f)
                    continue;
                Strike(victim, ground, shotDamage * PaulingoMath.HoldShare(far), way, ShotShove);
            }
        }

        // ----- the car -----

        void Getaway(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.6f, dt);
            if (!fired && age >= PaulingoMath.SignalCall)
            {
                fired = true;
                car.Call(AbilityFx.GroundUnder(transform).y, carDamage * Power, gameObject, Self.Faction, SendIn);
            }
            if (age >= PaulingoMath.SignalLength - 0.1f)
                End();
        }

        // ----- ring of fire -----

        void Ring(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.6f, dt);
            if (!fired && age >= RingCall)
            {
                fired = true;
                // one of the gaps begins not far from the player
                fire.StartRing(PaulingoMath.Bearing(arena.Centre, target.transform.position) + (Random.value < 0.5f ? 40f : -40f));
                PaulingoFire.Sound("paulingo_ring", "field_fire", arena.Centre, 0.8f);
            }
            if (age >= RingEnds)
                End();
        }

        // ----- burning man -----

        void BurningMan(Health target, float age, float dt)
        {
            if (burning && Soaked())
            {
                burning = false;
                CombatFx.Shake(0.3f, 0.1f);
                PaulingoFire.Sound("paulingo_hiss", "steam_hiss", transform.position);
                fire.Smoke(AbilityFx.GroundUnder(transform), 14, 0.7f);
                Stagger(PaulingoMath.SoakedSeconds, "Psssh... that was my last match.", AbilityFx.Current);
                return;
            }
            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (!burning)
            {
                Hold(target.transform.position, 1f, dt);
                if (age < PaulingoMath.BurnWarn)
                    return;
                burning = true;
                fired = true;
                if (outfit != null)
                    outfit.EmptyHanded = true;
                CombatFx.FireBurst(ground, 1.8f);
                fire.Steps.Clear();
                PaulingoFire.Sound("paulingo_burns", "field_fire", transform.position, 1.2f);
                Aim(target);
                return;
            }
            switch (step)
            {
                case Step.Warn:
                    if (age < PaulingoMath.ChargeWarn - PaulingoMath.ChargeLock)
                        direction = DirectionTo(target.transform.position);
                    Hold(transform.position + direction, 3f, dt);
                    float far = ChargeWay(ground);
                    lane.ShowLane(ground, direction, PaulingoMath.ChargeHalf * 2f, far + ChargeReach, age / PaulingoMath.ChargeWarn);
                    if (age < PaulingoMath.ChargeWarn)
                        return;
                    path.Clear();
                    path.Add(ground);
                    path.Add(ground + direction * far);
                    last = transform.position;
                    stuck = 0f;
                    struck.Clear();
                    Go(Step.Run);
                    Play(BossMove.Run);
                    return;

                case Step.Run:
                    float gone = BossMath.FlatDistance(ground, path[0]), whole = BossMath.FlatDistance(path[1], path[0]);
                    lane.ShowLane(path[0], direction, PaulingoMath.ChargeHalf * 2f, whole + ChargeReach, 1f);
                    Trample(ground);
                    float speed = PaulingoMath.ChargeSpeed * PaulingoPlan.Tempo(Missing);
                    if (gone < whole - 0.1f && age < ChargeLongest && !Stuck(speed, dt))
                    {
                        Rush(direction, Mathf.Min(speed, (whole - gone) / Mathf.Max(dt, 0.0001f)), dt);
                        return;
                    }
                    lane.Hide();
                    count++;
                    if (count >= PaulingoMath.Charges)
                    {
                        rest = BurnRest;
                        AttackEnds();
                        return;
                    }
                    Aim(target);
                    return;
            }
        }

        void Aim(Health target)
        {
            Go(Step.Warn);
            direction = DirectionTo(target.transform.position);
            Flash?.Flash(AbilityFx.Danger, PaulingoMath.ChargeWarn);
            // he does not run on the spot: the flames shoot up once more
            if (count > 0)
                Play(BossMove.Burst, PaulingoMath.BurnWarn - 0.05f);
        }

        // Over the player and beyond, but not off the plaza and into nothing solid.
        float ChargeWay(Vector3 ground)
        {
            float far = arena.Inside(ground, 1f) ? Mathf.Min(PaulingoMath.ChargeFar, arena.ToEdge(ground, direction, 1f)) : PaulingoMath.ChargeFar * 0.5f;
            return Mathf.Max(0.2f, Mathf.Min(far, AbilityFx.FreeWay(ground + Vector3.up * 1.2f, direction, far, 0.6f) - 0.2f));
        }

        void Trample(Vector3 ground)
        {
            PaulingoLine steps = fire.Steps;
            Vector3 foot = steps.Count > 0 ? steps.Points[steps.Count - 1] : ground;
            if (steps.Count == 0 && steps.Add(ground))
                steps.Light(0, Time.time, PaulingoMath.StepsBurn);
            while (BossMath.FlatDistance(foot, ground) >= PaulingoMath.LineStep)
            {
                foot = Vector3.MoveTowards(foot, new Vector3(ground.x, foot.y, ground.z), PaulingoMath.LineStep);
                if (!steps.Add(foot))
                    break;
                steps.Light(steps.Count - 1, Time.time, PaulingoMath.StepsBurn);
            }
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (struck.Contains(victim) || BullnussMath.ToSegment(at, ground, ground + direction * ChargeReach) > PaulingoMath.ChargeHalf)
                    continue;
                float hand = Vector3.Dot(at - transform.position, PowdermanMath.Turned(direction, 90f)) < 0f ? -1f : 1f;
                if (!Strike(victim, ground, chargeDamage, PowdermanMath.Turned(direction, 75f * hand), ChargeShove))
                    continue;
                struck.Add(victim);
                CombatFx.Shake(0.5f, 0.2f);
            }
        }

        // ----- last call -----

        void LastCall(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.8f, dt);
            if (!fired && age >= PaulingoMath.CrateWarn)
            {
                fired = true;
                rest = RainRest;
                Vector3 hands = transform.position + Vector3.up * 1.6f, ground = AbilityFx.GroundUnder(target.transform), way = DirectionTo(ground);
                for (int i = 0; i < PaulingoMath.RainBottles; i++)
                    fire.Throw(hands, PaulingoMath.RainSpot(i, ground, way), PaulingoMath.RainAt(i), PaulingoMath.RainRadius, rainDamage * Power, 0f, 1f, 2.4f);
                CombatFx.Splinters(hands + Vector3.up, DestructibleKind.Wood, new Color(0.6f, 0.42f, 0.24f));
                PaulingoFire.Sound("paulingo_crate", "crate_open", transform.position, 0.8f);
                ThrowSound();
            }
            if (age >= PaulingoMath.CrateLength - 0.1f)
                End();
        }
    }
}
