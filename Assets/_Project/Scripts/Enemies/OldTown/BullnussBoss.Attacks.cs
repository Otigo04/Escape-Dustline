using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The nine attacks of The Bullnuss, and the things he does them with.
    public sealed partial class BullnussBoss
    {
        const float RushEnds = 0.7f, StuckAfter = 0.12f, RushLongest = 5f, RushReach = 1.1f;
        const float NutHigh = 0.55f, NutCast = 0.45f, NutEnds = 0.5f, CarouselEnds = 0.7f, CarouselAgain = 0.7f, CrackerEnds = 1f;
        const float ShellEnds = 0.45f, BellWalk = 6f, BellWalkSeconds = 3f, BellBeside = 2.9f, BellEnds = 0.6f, BellRest = 1.4f;
        const float DoormanEnds = 0.9f, FistBefore = 1.5f, ShotEnds = 0.7f, SplinterWide = 0.35f, SplinterHigh = 1f;

        readonly List<Vector3> pull = new List<Vector3>(3);
        readonly List<BullnussStone> stones = new List<BullnussStone>();
        readonly List<BullnussSplinter> splinters = new List<BullnussSplinter>();
        readonly List<GroundMark> fan = new List<GroundMark>();
        readonly float[] gaps = new float[BullnussMath.BellRings];
        readonly System.Random dice = new System.Random();
        readonly Dictionary<Health, float> sweptAt = new Dictionary<Health, float>();
        BullnussNut nut;
        BullnussRings rings;
        BullnussCracks cracks;
        BullnussBand whirl;
        BullnussShield shield;
        BullnussToss toss;
        GroundMark lane, home, ring, core, safe, cone;
        CharacterController hull;

        Vector3 from, last, nutAt, landing, bellAt;
        RushEnd rush;
        float warn, stuck, nutWay, nutGone, spun, nextBounce;
        int rushes, blows;
        bool ghost, flying, nutOut, shot;

        void MakeTools()
        {
            float scale = transform.lossyScale.x;
            nut = BullnussNut.Create(nutModel, scale);
            rings = new BullnussRings();
            cracks = new BullnussCracks();
            whirl = new BullnussBand("Carousel", AbilityFx.Danger, 0.4f);
            shield = BullnussShield.Create(Bounced);
            lane = Keep(GroundMark.Lane(AbilityFx.Danger));
            home = Keep(GroundMark.Lane(AbilityFx.Danger));
            ring = Keep(GroundMark.Disc(AbilityFx.Heat));
            core = Keep(GroundMark.Disc(AbilityFx.Danger));
            safe = Keep(GroundMark.Disc(AbilityFx.Current));
            cone = Keep(GroundMark.Sector(AbilityFx.Danger, BullnussMath.DoormanDegrees));
            TryGetComponent(out hull);
        }

        void TickTools()
        {
            rings?.Tick(Time.deltaTime, bellDamage, gameObject, Self.Faction);
            cracks?.Tick(crackDamage, gameObject, Self.Faction);
        }

        // What belongs to the attack that ends now. What is under way (rings, cracks, stones, splinters) runs on.
        void PutAway()
        {
            Ghost(false);
            TouchDown();
            whirl?.Hide();
            rings?.Quiet();
            shield?.Drop();
            outfit?.Shut(false);
            if (toss != null && step != Step.Follow)
                toss.LetGo();
            toss = null;
            nutOut = false;
            nut?.Hide();
            outfit?.Nut(true);
        }

        // Nothing of his is left lying about.
        void Clean()
        {
            rings?.Stop();
            cracks?.Stop();
            foreach (BullnussStone stone in stones)
                if (stone != null)
                    stone.Vanish();
            foreach (BullnussSplinter splinter in splinters)
                if (splinter != null)
                    splinter.Vanish();
        }

        void DestroyTools()
        {
            rings?.Destroy();
            cracks?.Destroy();
            whirl?.Destroy();
            if (toss != null)
                toss.LetGo();
            if (nut != null)
                Destroy(nut.gameObject);
            if (shield != null)
                Destroy(shield.gameObject);
            foreach (BullnussStone stone in stones)
                if (stone != null)
                    Destroy(stone.gameObject);
            foreach (BullnussSplinter splinter in splinters)
                if (splinter != null)
                    Destroy(splinter.gameObject);
        }

        void Begin(BullnussAttack next, Health target)
        {
            if (next == BullnussAttack.None)
                return;
            attack = next;
            Go(Step.Warn);
            fired = shot = false;
            rushes = blows = 0;
            rest = 0f;
            struck.Clear();
            direction = DirectionTo(target.transform.position);
            // he does not lose sight of somebody in the middle of it
            Self.KeepsTrack = true;
            switch (next)
            {
                case BullnussAttack.Rush:
                    AttackStarts("OUT OF MY DOORWAY!", AbilityFx.Danger, BullnussMath.RushWarn);
                    Scrape(BullnussMath.RushWarn);
                    break;
                case BullnussAttack.Stampede:
                    AttackStarts("THE FESTIVAL STARTS NOW!", AbilityFx.Danger, BullnussMath.RushWarn);
                    Scrape(BullnussMath.RushWarn);
                    DropStones(target);
                    break;
                case BullnussAttack.Nut:
                    AttackStarts("CATCH!", AbilityFx.Danger, BullnussMath.NutWarn);
                    Show(BossMove.Throw);
                    break;
                case BullnussAttack.Carousel:
                    AttackStarts("ROUND AND ROUND!", AbilityFx.Danger, BullnussMath.CarouselWarn);
                    Show(BossMove.Spin);
                    break;
                case BullnussAttack.Nutcracker:
                    AttackStarts("KNOCK KNOCK!", AbilityFx.Danger, BullnussMath.CrackerUp);
                    PlanLanding(target);
                    Show(BossMove.Pound);
                    break;
                case BullnussAttack.HardShell:
                    AttackStarts("TOUGH NUT!", AbilityFx.Current, BullnussMath.ShellClose);
                    outfit?.Shut(true);
                    Sound("bullnuss_shell", "vault_door", 1.4f, 0.8f);
                    Show(BossMove.Shell);
                    break;
                case BullnussAttack.Bell:
                    AttackStarts("LAST CALL, EVERYBODY OUT!", AbilityFx.Heat, 0.6f);
                    Go(Step.Walk);
                    break;
                case BullnussAttack.Doorman:
                    AttackStarts("NOT ON THE LIST.", AbilityFx.Danger, BullnussMath.DoormanWarn);
                    Show(BossMove.Grab);
                    break;
                case BullnussAttack.ShellShot:
                    AttackStarts("THAT'S IT. SHELLS OFF.", AbilityFx.Danger, BullnussMath.ShotWarn);
                    Show(BossMove.Burst);
                    break;
            }
        }

        void Attack(Health target, float age, float dt)
        {
            switch (attack)
            {
                case BullnussAttack.Rush:
                case BullnussAttack.Stampede: Rush(target, age, dt); break;
                case BullnussAttack.Nut: Nut(target, age, dt); break;
                case BullnussAttack.Carousel: Carousel(target, age, dt); break;
                case BullnussAttack.Nutcracker: Nutcracker(target, age, dt); break;
                case BullnussAttack.HardShell: HardShell(target, age, dt); break;
                case BullnussAttack.Bell: RingTheBell(target, age, dt); break;
                case BullnussAttack.Doorman: Doorman(target, age, dt); break;
                case BullnussAttack.ShellShot: ShellShot(target, age, dt); break;
            }
        }

        // ----- bull rush and stampede -----

        bool LastRush => attack == BullnussAttack.Stampede && rushes == BullnussMath.StampedeRushes - 1;

        void Scrape(float seconds)
        {
            warn = seconds;
            // a shorter warning leaves out the first scrape
            Show(BossMove.Warn, BullnussMath.RushWarn - seconds);
            Sound("bullnuss_snort", "wolf_growl", 0.6f);
        }

        void Rush(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            switch (step)
            {
                case Step.Warn:
                    if (age < warn - BullnussMath.RushLock)
                        direction = DirectionTo(target.transform.position);
                    Hold(transform.position + direction, 3f, dt);
                    SeeColumns();
                    float length = LastRush ? BullnussMath.RushEndless : BullnussMath.RushLength;
                    rush = BullnussMath.Rush(field, ground, direction, length, AbilityFx.FreeWay(ground + Vector3.up * 1.2f, direction, length, 0.6f), columnSpots);
                    lane.ShowLane(ground, direction, BullnussMath.RushHalf * 2f, rush.Metres + RushReach, age / warn);
                    if (age < warn)
                        return;
                    fired = true;
                    from = last = transform.position;
                    stuck = 0f;
                    struck.Clear();
                    Ghost(true);
                    Go(Step.Run);
                    Show(BossMove.Run);
                    Sound("bullnuss_rush", "stag_call", 0.6f);
                    return;

                case Step.Run:
                    lane.ShowLane(new Vector3(from.x, ground.y, from.z), direction, BullnussMath.RushHalf * 2f, rush.Metres + RushReach, 1f);
                    RunOver();
                    Vector3 gone = transform.position - from;
                    gone.y = 0f;
                    float along = Vector3.Dot(gone, direction), speed = attack == BullnussAttack.Stampede ? BullnussMath.StampedeSpeed : BullnussMath.RushSpeed;
                    bool blocked = Blocked(speed, dt);
                    if (along < rush.Metres - 0.05f && !blocked && age < RushLongest)
                    {
                        // back into his lane, whatever pushed him
                        Vector3 beside = Vector3.ClampMagnitude((direction * along - gone) * 5f, 3f);
                        float step2 = Mathf.Min(speed, (rush.Metres - along) / Mathf.Max(dt, 0.0001f));
                        Self.AbilityFace(direction, dt * 4f);
                        Self.AbilityMove((direction * step2 + beside) / Mathf.Max(0.1f, Self.MovePace));
                        return;
                    }
                    Crash(blocked);
                    return;

                default:
                    Hold(target.transform.position, 1f, dt);
                    if (age >= RushEnds)
                        AttackEnds();
                    return;
            }
        }

        // Did he hardly get on for a moment? Something low or new is in his way.
        bool Blocked(float speed, float dt)
        {
            float moved = BossMath.FlatDistance(transform.position, last);
            stuck = Time.time - start > 0.1f && moved < speed * dt * 0.3f ? stuck + dt : 0f;
            last = transform.position;
            return stuck >= StuckAfter;
        }

        void RunOver()
        {
            Vector3 ahead = transform.position + direction * RushReach;
            foreach (Health victim in Others(gameObject))
            {
                if (struck.Contains(victim) || BullnussMath.ToSegment(victim.transform.position, last, ahead) > BullnussMath.RushHalf)
                    continue;
                // thrown aside, not along with him
                Vector3 off = victim.transform.position - transform.position;
                float side = Vector3.Dot(off, PowdermanMath.Turned(direction, 90f)) < 0f ? -1f : 1f;
                if (!Strike(victim, transform.position - Vector3.up, rushDamage, PowdermanMath.Turned(direction, 60f * side), 11f))
                    continue;
                struck.Add(victim);
                CombatFx.Shake(0.4f, 0.15f);
            }
        }

        // The end of the way: a column, a wall, or only the breath.
        void Crash(bool blocked)
        {
            Ghost(false);
            lane.Hide();
            RushStop stop = blocked && rush.Stop == RushStop.Open ? RushStop.Wall : rush.Stop;
            int left = columns.Count;
            Vector3 front = transform.position + direction * RushReach;
            if (stop == RushStop.Column)
            {
                columns[rush.Column].Break();
                left--;
                Sound("bullnuss_column", "truck_crash", 0.9f);
                CombatFx.Shake(0.8f, 0.35f);
            }
            else if (stop == RushStop.Wall)
            {
                CombatFx.Splinters(front, DestructibleKind.Sandbag, new Color(0.72f, 0.66f, 0.56f));
                Sound("bullnuss_wall", "press_slam", 0.8f);
                CombatFx.Shake(0.55f, 0.25f);
            }

            bool over = LastRush;
            if (attack == BullnussAttack.Stampede && !over)
            {
                rushes++;
                Go(Step.Warn);
                Flash?.Flash(AbilityFx.Danger, BullnussMath.StampedeWarn);
                Scrape(BullnussMath.StampedeWarn);
                if (Self.Target != null)
                {
                    direction = DirectionTo(Self.Target.transform.position);
                    DropStones(Self.Target);
                }
                return;
            }
            float daze = BullnussMath.Daze(stop, left, over);
            if (daze > 0f)
                Stagger(daze, over ? "Is... is the parade over?" : stop == RushStop.Column ? "That one... was holding the roof." : "Who put a wall there...");
            else
                Go(Step.Follow);
        }

        // The run goes through people instead of stopping at them.
        void Ghost(bool on)
        {
            if (ghost == on || hull == null)
                return;
            ghost = on;
            foreach (Health body in Others(gameObject))
                if (body.TryGetComponent(out CharacterController other) && other.enabled)
                    Physics.IgnoreCollision(hull, other, on);
        }

        void DropStones(Health target)
        {
            // the other side is the way out
            float side = Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < BullnussMath.Stones; i++)
            {
                Vector3 at = BullnussMath.StoneSpot(i, target.transform.position, direction, side, Random.value);
                if (BullnussMath.Inside(field, at, 0.5f) && Floor(at, out Vector3 ground))
                    FreeStone().Drop(ground, stoneDamage, gameObject, Self.Faction);
            }
        }

        BullnussStone FreeStone()
        {
            foreach (BullnussStone stone in stones)
                if (stone != null && stone.Idle)
                    return stone;
            BullnussStone made = BullnussStone.Create(stoneModel, transform.lossyScale.x);
            stones.Add(made);
            return made;
        }

        // ----- the nut -----

        void Nut(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            Vector3 lift = Vector3.up * NutHigh;
            switch (step)
            {
                case Step.Warn:
                    if (age < BullnussMath.NutWarn - BullnussMath.NutLock)
                        direction = DirectionTo(target.transform.position);
                    Hold(transform.position + direction, 3f, dt);
                    nutWay = Mathf.Min(BullnussMath.NutLength, BullnussMath.ToEdge(field, ground, direction, 0.6f), AbilityFx.FreeWay(ground + Vector3.up, direction, BullnussMath.NutLength, NutCast));
                    lane.ShowLane(ground, direction, BullnussMath.NutHalf * 2f, nutWay + NutCast, age / BullnussMath.NutWarn);
                    if (age < BullnussMath.NutWarn)
                        return;
                    fired = nutOut = true;
                    outfit?.Nut(false);
                    from = nutAt = ground;
                    nutGone = 0f;
                    Go(Step.Run);
                    Sound("bullnuss_throw", "grenade_throw", 0.6f);
                    return;

                case Step.Run:
                    Hold(transform.position + direction, 1f, dt);
                    nutGone = Mathf.Min(nutWay, nutGone + BullnussMath.NutSpeed * dt);
                    MoveNut(from + direction * nutGone, nutDamage);
                    if (nutGone < nutWay)
                        return;
                    NutLands();
                    Go(Step.Wait);
                    Show(BossMove.Catch);
                    struck.Clear();
                    SeeColumns();
                    // the way home leads over where the player will be by then
                    float ahead = BullnussMath.PullWarn + BossMath.FlatDistance(nutAt, target.transform.position) / BullnussMath.PullSpeed;
                    Vector3 him = BullnussMath.Clamp(field, runner.Straight(target.transform.position, ahead * 0.6f), 0.5f);
                    him.y = ground.y;
                    BullnussMath.PullPath(nutAt, him, ground, solidSpots, pull);
                    return;

                case Step.Wait:
                    Hold(nutAt, 1.5f, dt);
                    nut.Show(HandAt, nutAt + lift);
                    ShowPull(age / BullnussMath.PullWarn);
                    if (age < BullnussMath.PullWarn)
                        return;
                    nutGone = 0f;
                    Go(Step.Back);
                    Sound("bullnuss_chain", "coupling_clank", 0.8f);
                    return;

                case Step.Back:
                    Hold(nutAt, 1f, dt);
                    ShowPull(1f);
                    nutGone += BullnussMath.PullSpeed * dt;
                    MoveNut(BullnussMath.Along(pull, nutGone), pullDamage);
                    if (nutGone < BullnussMath.Length(pull) - 1f)
                        return;
                    lane.Hide();
                    home.Hide();
                    nutOut = false;
                    nut.Hide();
                    outfit?.Nut(true);
                    Go(Step.Follow);
                    return;

                default:
                    Hold(target.transform.position, 1f, dt);
                    if (age >= NutEnds)
                        AttackEnds();
                    return;
            }

            void ShowPull(float filled)
            {
                Leg(lane, 0, filled);
                Leg(home, 1, filled);
            }
        }

        void Leg(GroundMark mark, int i, float filled)
        {
            if (i + 1 >= pull.Count)
            {
                mark.Hide();
                return;
            }
            Vector3 leg = pull[i + 1] - pull[i];
            leg.y = 0f;
            // the two lie on top of each other at the corner
            if (leg.magnitude > 0.1f)
                mark.ShowLane(pull[i] + Vector3.up * (0.03f * i), leg.normalized, BullnussMath.NutHalf * 2f, leg.magnitude, filled);
        }

        // Moves the nut over the floor and hurts whoever it runs over.
        void MoveNut(Vector3 to, float damage)
        {
            Vector3 way = to - nutAt;
            way.y = 0f;
            foreach (Health victim in Others(gameObject))
            {
                if (struck.Contains(victim) || BullnussMath.ToSegment(victim.transform.position, nutAt, to) > BullnussMath.NutHalf)
                    continue;
                if (Strike(victim, nutAt, damage, way.sqrMagnitude > 0.0001f ? way.normalized : direction, 8f))
                    struck.Add(victim);
            }
            nutAt = to;
            nut.Show(HandAt, to + Vector3.up * NutHigh, way.magnitude * 160f);
        }

        void NutLands()
        {
            lane.Hide();
            CombatFx.Splinters(nutAt + direction * NutCast + Vector3.up * 0.4f, DestructibleKind.Sandbag, new Color(0.7f, 0.65f, 0.58f));
            CombatFx.Shake(0.35f, 0.12f);
            Sound("bullnuss_nut", "sled_hit", 0.8f);
            foreach (HallColumn column in columns)
                if (BossMath.FlatDistance(column.Ground, nutAt) < 2f)
                    column.Crack();
        }

        // ----- carousel -----

        void Carousel(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            switch (step)
            {
                case Step.Warn:
                    Hold(target.transform.position, 1f, dt);
                    whirl.Show(ground, BullnussMath.CarouselInner, BullnussMath.CarouselOuter, field);
                    safe.ShowDisc(ground, BullnussMath.CarouselInner, age / BullnussMath.CarouselWarn);
                    if (age < BullnussMath.CarouselWarn)
                        return;
                    fired = nutOut = true;
                    spun = transform.eulerAngles.y;
                    sweptAt.Clear();
                    SeeColumns();
                    nutAt = ground + transform.forward * 2f;
                    outfit?.Nut(false);
                    Go(Step.Run);
                    Sound("bullnuss_chain", "coupling_clank", 0.8f);
                    return;

                case Step.Run:
                    Self.AbilityMove(Vector3.zero);
                    float chain = BullnussMath.Chain(age), next = spun + BullnussMath.CarouselTurn * dt;
                    whirl.Show(ground, BullnussMath.CarouselInner, chain + BullnussMath.CarouselNut, field);
                    safe.ShowDisc(ground, BullnussMath.CarouselInner, 0.5f + 0.5f * Mathf.Sin(age * 9f));
                    Sweep(ground, spun, next, chain);
                    // a new swish with every round
                    if (Mathf.FloorToInt(age * BullnussMath.CarouselTurn / 360f) > blows)
                    {
                        blows++;
                        CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 1f, 0.6f);
                    }
                    spun = next;
                    transform.rotation = Quaternion.Euler(0f, spun, 0f);
                    Vector3 out2 = transform.forward * Mathf.Min(chain, 2f + age * 30f), before = nutAt;
                    nutAt = ground + out2;
                    nut.Show(HandAt, nutAt + Vector3.up * (NutHigh * 1.8f));
                    foreach (HallColumn column in columns)
                        if (column.State == HallColumn.Whole && BullnussMath.ToSegment(column.Ground, before, nutAt) < 1.3f)
                        {
                            column.Crack();
                            CombatFx.Shake(0.2f, 0.05f);
                        }
                    if (age < BullnussMath.CarouselSeconds)
                        return;
                    whirl.Hide();
                    safe.Hide();
                    nutOut = false;
                    nut.Hide();
                    outfit?.Nut(true);
                    Go(Step.Follow);
                    return;

                default:
                    Hold(target.transform.position, 0.6f, dt);
                    if (age >= CarouselEnds)
                        AttackEnds();
                    return;
            }
        }

        void Sweep(Vector3 ground, float before, float now, float chain)
        {
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (sweptAt.TryGetValue(victim, out float when) && Time.time < when + CarouselAgain || !BullnussMath.CarouselHits(ground, before, now, chain, at))
                    continue;
                // along with the nut, a little outwards
                Vector3 away = BlastMath.ThrowDirection(ground, at, transform.forward);
                if (Strike(victim, ground, carouselDamage, PowdermanMath.Turned(away, 60f), 9f))
                    sweptAt[victim] = Time.time;
            }
        }

        // ----- nutcracker -----

        void PlanLanding(Health target)
        {
            SeeColumns();
            Vector3 wish = BullnussMath.Landing(field, runner.Round(target.transform.position, BullnussMath.CrackerLead), solidSpots);
            wish.y = Storeys.GroundAt(target.transform.position, Storeys.FeetOf(target.transform.position)) + 0.1f;
            Vector3 ground = AbilityFx.GroundUnder(transform);
            // nowhere to land there: he comes down where he is
            landing = Storeys.Sample(wish, Storeys.FeetOf(target.transform.position), 1.5f, out Vector3 floor) && Mathf.Abs(floor.y - ground.y) < 1.5f ? floor : ground;
        }

        void Nutcracker(Health target, float age, float dt)
        {
            if (step == Step.Follow)
            {
                Hold(target.transform.position, 0.5f, dt);
                if (age >= CrackerEnds)
                    AttackEnds();
                return;
            }

            Self.AbilityFace(landing - transform.position, dt * 2f);
            ring.ShowDisc(landing, BullnussMath.CrackerRadius, age / BullnussMath.CrackerWarn);
            core.ShowDisc(landing + Vector3.up * 0.03f, BullnussMath.CrackerCore, age / BullnussMath.CrackerWarn);
            if (age < BullnussMath.CrackerUp)
            {
                // whatever pushed him meanwhile, he takes off from where he is
                from = transform.position;
                Hold(landing, 0f, dt);
                return;
            }
            if (age < BullnussMath.CrackerWarn)
            {
                if (!flying)
                {
                    flying = true;
                    CombatFx.Shake(0.25f, 0.1f);
                    CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 1f, 0.5f);
                }
                float way = Mathf.InverseLerp(BullnussMath.CrackerUp, BullnussMath.CrackerWarn, age);
                Self.AbilityFly(Vector3.Lerp(from, Feet(landing), Mathf.SmoothStep(0f, 1f, way)));
                outfit?.Lift(BullnussMath.CrackerHeight * 4f * way * (1f - way));
                return;
            }

            fired = true;
            TouchDown();
            ring.Hide();
            core.Hide();
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                float share = BullnussMath.CrackerShare(BossMath.FlatDistance(at, landing));
                if (share > 0f)
                    Strike(victim, landing, crackerDamage * share, BlastMath.ThrowDirection(landing, at, transform.forward), 10f * share);
            }
            cracks.Go(landing, DirectionTo(target.transform.position), field, gameObject);
            CombatFx.Shatter(landing, DestructibleKind.Sandbag, new Color(0.72f, 0.66f, 0.56f), 3f);
            CombatFx.Shock(landing, BullnussMath.CrackerRadius);
            CombatFx.Shake(0.85f, 0.4f);
            Sound("bullnuss_land", "press_slam", 0.7f);
            Go(Step.Follow);
        }

        // His middle when he stands on this floor.
        Vector3 Feet(Vector3 floor) => floor + Vector3.up * (Storeys.CentreHeight * transform.lossyScale.y);

        // Where he comes down is free ground, a point on the way there may be inside a column.
        void TouchDown()
        {
            if (!flying)
                return;
            flying = false;
            Self.AbilityFly(Feet(landing));
            outfit?.Lift(0f);
        }

        // ----- hard shell -----

        void HardShell(Health target, float age, float dt)
        {
            switch (step)
            {
                case Step.Warn:
                    Hold(target.transform.position, 1f, dt);
                    if (age < BullnussMath.ShellClose)
                        return;
                    fired = true;
                    Go(Step.Run);
                    return;

                case Step.Run:
                    // slowly: whoever keeps walking round him gets to his back
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(DirectionTo(target.transform.position)), BullnussMath.ShellTurn * dt);
                    bool near = BossMath.FlatDistance(transform.position, target.transform.position) < 2f;
                    Self.AbilityMove(near ? Vector3.zero : transform.forward * BullnussMath.ShellCreep);
                    shield.Hold(AbilityFx.GroundUnder(transform), transform.forward);
                    if (age < BullnussMath.ShellSeconds)
                        return;
                    shield.Drop();
                    outfit?.Shut(false);
                    Go(Step.Follow);
                    return;

                default:
                    Hold(target.transform.position, 0.5f, dt);
                    if (age >= ShellEnds)
                        AttackEnds();
                    return;
            }
        }

        // A bullet hit the closed shells: it comes back, slower than it came.
        void Bounced(DamageInfo info)
        {
            if (!IsShut || info.SourceTeam != Team.Player || info.Source == null || info.Weapon == null || info.Weapon.ProjectilePrefab == null || Time.time < nextBounce)
                return;
            nextBounce = Time.time + BullnussMath.BounceEvery;
            Vector3 way = BullnussMath.Bounce(info.HitPoint - info.Source.transform.position, shield.transform.position, info.HitPoint);
            Projectile back = Instantiate(info.Weapon.ProjectilePrefab, info.HitPoint + way * 0.35f, Quaternion.LookRotation(way));
            back.Launch(Team.Enemy, Mathf.Min(BullnussMath.BounceMost, info.Amount * BullnussMath.BounceShare), way, BullnussMath.BounceSpeed, 20f, gameObject);
            Dustline.Audio.Sfx.Play("impact_metal", info.HitPoint);
        }

        // ----- the bell -----

        void RingTheBell(Health target, float age, float dt)
        {
            HallBell bell = Bell;
            if (step == Step.Walk)
            {
                Vector3 here = AbilityFx.GroundUnder(transform);
                if (bell != null && BossMath.FlatDistance(here, bell.Ground) > BellBeside + 0.3f && age < BellWalkSeconds)
                {
                    Vector3 beside = here - bell.Ground;
                    beside.y = 0f;
                    Walk(bell.Ground + beside.normalized * BellBeside, BellWalk, dt);
                    return;
                }
                // no bell, or not in reach: the nut on the floor rings, too
                bellAt = bell != null && age < BellWalkSeconds ? bell.Ground : here;
                bellAt.y = here.y;
                rings.Begin(bellAt, field);
                BullnussMath.Gaps(field, bellAt, BullnussMath.Bearing(bellAt, target.transform.position), dice, gaps);
                Go(Step.Warn);
                Show(BossMove.Bell);
                return;
            }

            bool his = bell == null || BossMath.FlatDistance(bellAt, bell.Ground) > 0.5f;
            Hold(his ? target.transform.position : bellAt, 2f, dt);
            if (step == Step.Follow)
            {
                if (age >= BellEnds)
                {
                    rest = BellRest;
                    AttackEnds();
                }
                return;
            }

            // the first blow after the warning, the others in time with it
            float blow = BullnussMath.BellWarn + blows * BullnussMath.BellGap;
            rings.Announce(gaps[blows], blows == 0 ? age / blow : 1f - (blow - age) / BullnussMath.BellGap);
            if (age < blow)
            {
                if (blows > 0 && !shot && age >= blow - BullnussMath.BellWarn)
                {
                    shot = true;
                    Show(BossMove.Bell);
                }
                return;
            }
            fired = true;
            shot = false;
            rings.Strike();
            if (!his)
                bell.Ring(DirectionTo(bellAt));
            else
                Dustline.Audio.Sfx.Play("furnace_bell", transform.position, 1f, 0.8f);
            CombatFx.Shake(0.3f, 0.1f);
            if (++blows >= BullnussMath.BellRings)
                Go(Step.Follow);
        }

        // ----- doorman -----

        void Doorman(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            switch (step)
            {
                case Step.Warn:
                    if (age < BullnussMath.DoormanWarn - BullnussMath.DoormanLock)
                        direction = DirectionTo(target.transform.position);
                    Hold(transform.position + direction, 2f, dt);
                    cone.ShowSector(ground, direction, BullnussMath.DoormanReach, age / BullnussMath.DoormanWarn);
                    if (age < BullnussMath.DoormanWarn)
                        return;
                    fired = true;
                    cone.Hide();
                    Seize(ground);
                    Go(toss != null ? Step.Run : Step.Follow);
                    return;

                case Step.Run:
                    Hold(transform.position + direction, 1f, dt);
                    toss.Hold(transform.position + direction * FistBefore, dt);
                    if (age < BullnussMath.DoormanHold)
                        return;
                    ThrowOut();
                    Go(Step.Follow);
                    return;

                default:
                    Hold(target.transform.position, 0.5f, dt);
                    if (age >= DoormanEnds)
                        AttackEnds();
                    return;
            }
        }

        void Seize(Vector3 ground)
        {
            CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 1f, 0.7f);
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (!BossMath.InSector(ground, direction, at, BullnussMath.DoormanReach, BullnussMath.DoormanDegrees) || !Storeys.SameFeet(transform, victim.transform))
                    continue;
                if (victim.Team == Team.Player && !victim.IsInvulnerable && toss == null)
                    toss = BullnussToss.Grab(victim);
                if (toss == null || toss.gameObject != victim.gameObject)
                    Strike(victim, ground, BullnussMath.NotTheLast(doormanDamage, victim.Current, 1f), direction, 9f);
            }
        }

        // Across the hall, and never the last of his life.
        void ThrowOut()
        {
            Health victim = toss.GetComponent<Health>();
            Vector3 at = victim.transform.position;
            Vector3 way = BullnussMath.Toss(field, at, direction, w => AbilityFx.FreeWay(at, w, BullnussMath.TossMost + BullnussMath.TossBody, 0.5f));
            toss.Throw(way, BullnussMath.TossSeconds, BullnussMath.TossHeight);
            var blow = new DamageInfo(doormanDamage, Team.Enemy, at, gameObject, DamageFlags.None, Self.Faction);
            float damage = BullnussMath.NotTheLast(doormanDamage, victim.Current, victim.DamageTakenMultiplier * victim.ModifierFactor(blow));
            AbilityFx.Hurt(victim, AbilityFx.GroundUnder(transform), damage, gameObject, Self.Faction);
            CombatFx.Shake(0.5f, 0.2f);
            Sound("bullnuss_throw", "grenade_throw", 0.5f);
            rest = BullnussMath.DoormanRest;
        }

        // ----- shell shot -----

        void ShellShot(Health target, float age, float dt)
        {
            if (step == Step.Follow)
            {
                Hold(target.transform.position, 0.5f, dt);
                if (age >= ShotEnds)
                    AttackEnds();
                return;
            }

            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (age < BullnussMath.ShotWarn * 0.5f)
                direction = DirectionTo(target.transform.position);
            Hold(transform.position + direction, 2f, dt);
            if (!shot)
                Fan(0, ground, age / BullnussMath.ShotWarn);
            Fan(1, ground, age / (BullnussMath.ShotWarn + BullnussMath.ShotSecond));
            if (!shot && age >= BullnussMath.ShotWarn)
            {
                shot = fired = true;
                Volley(0, ground);
            }
            if (age < BullnussMath.ShotWarn + BullnussMath.ShotSecond)
                return;
            Volley(1, ground);
            shells = false;
            Go(Step.Follow);
        }

        void Fan(int volley, Vector3 ground, float filled)
        {
            for (int i = 0; i < BullnussMath.Splinters; i++)
            {
                int n = volley * BullnussMath.Splinters + i;
                while (fan.Count <= n)
                    fan.Add(Keep(GroundMark.Lane(AbilityFx.Danger)));
                Vector3 way = BullnussMath.Splinter(direction, volley, i);
                fan[n].ShowLane(ground, way, SplinterWide, SplinterWay(ground, way), filled);
            }
        }

        static float SplinterWay(Vector3 ground, Vector3 way) => AbilityFx.FreeWay(ground + Vector3.up * SplinterHigh, way, BullnussMath.SplinterRange, 0.12f);

        void Volley(int volley, Vector3 ground)
        {
            for (int i = 0; i < BullnussMath.Splinters; i++)
            {
                Vector3 way = BullnussMath.Splinter(direction, volley, i);
                fan[volley * BullnussMath.Splinters + i].Hide();
                FreeSplinter().Launch(ground + Vector3.up * SplinterHigh + way * 0.5f, way, SplinterWay(ground, way), splinterDamage, gameObject, Self.Faction);
            }
            Vector3 shoulder = outfit != null ? outfit.Shoulder(volley == 0 ? -1f : 1f) : transform.position + Vector3.up;
            CombatFx.Shatter(shoulder, DestructibleKind.Wood, new Color(0.32f, 0.33f, 0.35f), 1.2f);
            CombatFx.Shake(0.45f, 0.18f);
            outfit?.LoseShell(volley == 0 ? -1f : 1f);
            Sound("bullnuss_shell_break", "impact_metal", 0.6f);
        }

        BullnussSplinter FreeSplinter()
        {
            foreach (BullnussSplinter splinter in splinters)
                if (splinter != null && splinter.Idle)
                    return splinter;
            BullnussSplinter made = BullnussSplinter.Create(splinterModel, transform.lossyScale.x);
            splinters.Add(made);
            return made;
        }
    }
}
