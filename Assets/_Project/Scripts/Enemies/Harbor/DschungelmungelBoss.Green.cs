using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // What the jungle does for him: bushes to hide in, the rain, the giant vine. And Old Gertrude, who knows no friends.
    public sealed partial class DschungelmungelBoss
    {
        const float SlamRest = 1.5f, KingBeat = 0.96f;

        // hidden: he sits in a bush. throned: he stands on the vine. foundOut: seen in the bush, falls out in this frame.
        // toppled: the vine is shot and falls
        bool hidden, throned, foundOut, toppled;

        // Not there for guns and eyes: neither the help with aiming nor the bar over his head gives him away.
        void Vanished(bool gone)
        {
            Body.enabled = !gone;
            if (!TryGetComponent(out EnemyHealthBar bar) || bar.enabled == !gone)
                return;
            bar.enabled = !gone;
            Canvas canvas = bar.GetComponentInChildren<Canvas>(true);
            if (canvas != null)
                canvas.enabled = !gone;
        }

        void HideHim()
        {
            hidden = true;
            foundOut = false;
            outfit?.Hide(true);
            parrot.gameObject.SetActive(false);
            Vanished(true);
        }

        void ShowHim()
        {
            if (!hidden)
                return;
            hidden = false;
            outfit?.Hide(false);
            parrot.gameObject.SetActive(true);
            Vanished(false);
        }

        // ----- gone green -----

        void GoneGreen(Health target, float age, float dt)
        {
            Vector3 player = OnGround(target.transform.position);
            switch (step)
            {
                case Step.Warn:
                    Hold(player, 0.5f, dt);
                    if (age < MungelMath.VanishAt)
                        return;
                    fired = true;
                    MungelBushes.Leaves(OnGround(transform.position));
                    PaulingoFire.Sound("mungel_vanish", "impact_grass", transform.position, 0.6f);
                    HideHim();
                    bushes.Grow(player, Random.Range(0f, 90f), arena, Random.Range(0, MungelMath.Bushes));
                    Self.AbilityFly(Stand(bushes.At(bushes.His)));
                    Go(Step.Run);
                    return;

                case Step.Run:
                    Self.AbilityFly(Stand(bushes.At(bushes.His)));
                    if (foundOut)
                    {
                        MungelBushes.Leaves(OnGround(transform.position));
                        // shows him again
                        Stagger(MungelMath.BushRest, true, "How did you...?");
                        return;
                    }
                    if (age < MungelMath.BushSeconds)
                        return;
                    // from here on the ring lies still
                    to = OnGround(arena.Clamp(player, 1f));
                    from = OnGround(transform.position);
                    MungelBushes.Leaves(from);
                    ShowHim();
                    bushes.Wither();
                    flies = true;
                    Play(BossMove.Leap, VaultMath.Land - MungelMath.JumpWarn);
                    if (Flash != null)
                        Flash.Flash(AbilityFx.Danger, MungelMath.JumpWarn);
                    PaulingoFire.Sound("mungel_pounce", "wolf_growl", transform.position, 0.9f);
                    Go(Step.Follow);
                    return;

                default:
                    if (flies)
                    {
                        float t = Mathf.Clamp01(age / MungelMath.JumpWarn), way = Mathf.InverseLerp(0.3f, 1f, t);
                        Self.AbilityFace(to - from, dt * 3f);
                        Self.AbilityFly(Vector3.Lerp(Stand(from), Stand(to), way));
                        Lift(3f * 4f * way * (1f - way));
                        ring.ShowDisc(to, MungelMath.JumpRing, t);
                        if (t < 1f)
                            return;
                        flies = false;
                        Lift(0f);
                        ring.Hide();
                        CombatFx.Shock(to, MungelMath.JumpRing);
                        CombatFx.Shake(0.5f, 0.25f);
                        PaulingoFire.Sound("mungel_land", "crate_drop", to, 0.7f);
                        Circle(to, MungelMath.JumpRing, jumpDamage, LandShove);
                        return;
                    }
                    Hold(player, 0.3f, dt);
                    if (age >= MungelMath.JumpWarn + MungelMath.JumpEnds)
                        End();
                    return;
            }
        }

        // ----- rainy season -----

        // He only calls it. It rains on while he fights.
        void RainySeason(Health target, float age, float dt)
        {
            Hold(target.transform.position, 0.5f, dt);
            if (!fired && age >= MungelMath.RainCall)
            {
                fired = true;
                monsoon.Begin(arena, Random.Range(-1f, 1f));
                PaulingoFire.Sound("mungel_monsoon", "storm_gust", transform.position, 0.8f);
            }
            if (age >= MungelMath.RainEnds)
                End();
        }

        // ----- king of the jungle -----

        void KingOfTheJungle(Health target, float age, float dt)
        {
            Vector3 middle = arena.Centre;
            if (step == Step.Warn)
            {
                if (age < MungelMath.KingHop)
                {
                    float t = age / MungelMath.KingHop;
                    Self.AbilityFace(middle - from, dt * 3f);
                    Self.AbilityFly(Vector3.Lerp(Stand(from), Stand(middle), t));
                    Lift(2.4f * 4f * t * (1f - t));
                }
                else
                {
                    if (count == 0)
                    {
                        count = 1;
                        flies = false;
                        Lift(0f);
                        Self.AbilityFly(Stand(middle));
                        CombatFx.Shake(0.4f, 0.2f);
                        Play(BossMove.King);
                    }
                    Hold(target.transform.position, 0.6f, dt);
                }
                float whole = MungelMath.KingHop + MungelMath.VineWarn;
                ring.ShowDisc(middle, MungelMath.VineRing, age / whole);
                if (age < whole)
                    return;
                fired = true;
                ring.Hide();
                // out of the earth under his feet
                Circle(middle, MungelMath.VineRing, vineDamage, LandShove);
                CombatFx.Shock(middle, MungelMath.VineRing);
                CombatFx.Shake(0.9f, 0.4f);
                PaulingoFire.Sound("mungel_vine_rises", "rubble_fall", middle, 0.7f);
                throne.Rise(middle, OnGround(target.transform.position), Random.value, GetComponent<Collider>());
                throned = flies = true;
                toppled = false;
                Vanished(true);
                Go(Step.Run);
                return;
            }
            Self.AbilityFly(Stand(middle));
            if (step == Step.Run)
            {
                Self.AbilityFace(DirectionTo(target.transform.position), dt * 0.4f);
                float up = Mathf.Clamp01(age / MungelMath.VineUp), eased = 1f - (1f - up) * (1f - up), stands = age - MungelMath.VineUp;
                throne.Grow(eased);
                Lift(MungelMath.Seat * eased);
                if (stands >= 0f)
                    throne.Spit(stands, arena.Radius, gameObject, Self.Faction, seedDamage * Power);
                if (stands >= beat * KingBeat)
                {
                    beat++;
                    PaulingoFire.Sound("mungel_drum", "crate_drop", middle, 0.6f, 0.7f);
                }
                toppled = throne.BulbsLeft == 0;
                if (!toppled && stands < MungelMath.KingSeconds)
                    return;
                throne.Hush();
                if (toppled)
                {
                    CombatFx.Shake(0.7f, 0.3f);
                    PaulingoFire.Sound("mungel_vine_falls", "trap_creak", middle, 0.7f);
                    AbilityFx.Shout(Self, "NOT THE BULBS!", AbilityFx.Current);
                }
                Go(Step.Follow);
                return;
            }
            // down: shot, he falls. Otherwise the vine sinks and he stamps, with a ring as always
            float gone = Mathf.Clamp01(age / (toppled ? MungelMath.KingFall : MungelMath.KingSink));
            throne.Grow(1f - gone);
            Lift(MungelMath.Seat * (1f - gone * gone));
            if (!toppled)
                ring.ShowDisc(middle, MungelMath.KingLandRing, gone);
            if (gone < 1f)
                return;
            ring.Hide();
            Lift(0f);
            flies = false;
            CombatFx.Shock(middle, MungelMath.KingLandRing);
            CombatFx.Shake(0.9f, 0.45f);
            PaulingoFire.Sound("mungel_land", "crate_drop", middle, 0.5f);
            Dethrone();
            if (!toppled)
            {
                Circle(middle, MungelMath.KingLandRing, vineDamage, LandShove);
                rest = SlamRest;
                End();
                return;
            }
            Hit(throneFall);
            if (!Body.IsDead)
                Stagger(MungelMath.KingRest, true, "Long live... ow.");
        }

        void Dethrone()
        {
            throne?.Clear();
            if (!throned)
                return;
            throned = false;
            Vanished(false);
        }

        // ----- into Old Gertrude -----

        void IntoHerMouth()
        {
            rest = 0f;
            End();
            mouth = Mouth.Chewed;
            mouthSince = Time.time;
            outfit?.Hide(true);
            // he does not want to be in there with him
            parrot.Fly(MungelMath.ChewBoss + MungelMath.SpitSeconds + 0.5f);
            Vanished(true);
            gertrude.Swallow();
            BarkBubbles.Show(gertrude.transform, 4f, "SHE ATE HIM! SHE ATE HIM!", AbilityFx.Current, true);
        }

        void TickMouth(float now)
        {
            if (mouth == Mouth.None)
                return;
            float age = now - mouthSince;
            if (mouth == Mouth.Chewed)
            {
                Self.AbilityFly(Stand(gertrude.Ground));
                if (age < MungelMath.ChewBoss)
                    return;
                mouth = Mouth.Flying;
                mouthSince = now;
                spitFrom = gertrude.Ground;
                spitTo = OnGround(MungelMath.SpitSpot(arena, MungelMath.SpitFar));
                flies = true;
                gertrude.SpitOut();
                outfit?.Hide(false);
                Play(BossMove.Slip, 0.35f);
                return;
            }
            float t = Mathf.Clamp01(age / MungelMath.SpitSeconds);
            Self.AbilityFly(Vector3.Lerp(Stand(spitFrom), Stand(spitTo), t));
            Lift(1.4f * (1f - t) + MungelMath.SpitHigh * 4f * t * (1f - t));
            if (t < 1f)
                return;
            ComeOut();
            CombatFx.Shock(spitTo, 2f);
            CombatFx.Shake(0.8f, 0.4f);
            PaulingoFire.Sound("mungel_land", "body_fall", spitTo, 0.7f);
            Hit(MungelMath.SpitDamage);
            if (!Body.IsDead)
                Stagger(MungelMath.SpitRest, false, "Bad... plant.");
        }

        // Whatever happens, he does not stay in there.
        void ComeOut()
        {
            if (mouth == Mouth.None)
                return;
            if (mouth == Mouth.Chewed)
            {
                spitTo = OnGround(MungelMath.SpitSpot(arena, MungelMath.SpitFar));
                gertrude.SpitOut();
            }
            mouth = Mouth.None;
            Self.AbilityFly(Stand(spitTo));
            flies = false;
            Lift(0f);
            outfit?.Hide(false);
            Vanished(false);
        }
    }
}
