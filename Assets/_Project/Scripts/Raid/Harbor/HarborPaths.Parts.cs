using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // Which device of the harbor hurts somebody right now: asked in the moment an enemy falls (quests).
    public enum HarborCause { None, Harpoon, Water, FishNet, Flood }

    // The sounds of the boats and devices. Until a recording is there, an older sound takes its place.
    public static class HarborPathSounds
    {
        public const string BoatStart = "boat_start", BoatEngine = "boat_engine", BoatBump = "boat_bump", BoatMoor = "boat_moor";
        public const string Splash = "splash_body", Harpoon = "harpoon_shot", HarpoonHit = "harpoon_hit", HarpoonLoad = "harpoon_load";
        public const string Spray = "water_cannon", SprayEnd = "water_cannon_end", GunMount = "harbor_gun_mount";
        public const string RopeCut = "net_rope_cut", FishFall = "fish_net_fall", FishFlop = "fish_flop";
        public const string GlassCrack = "tank_crack", GlassBurst = "tank_burst", Flood = "tank_flood";
        public const string LampOn = "lighthouse_on";

        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { BoatStart, "combine_start" }, { BoatEngine, "truck_engine" }, { BoatBump, "impact_wood" }, { BoatMoor, "ropeway_dock" },
            { Splash, "crate_drop" }, { Harpoon, "grenade_throw" }, { HarpoonHit, "trap_snap" }, { HarpoonLoad, "reload_bolt" },
            { Spray, "steam_burst" }, { SprayEnd, "power_down" }, { GunMount, "reload_bolt" },
            { RopeCut, "trap_snap" }, { FishFall, "trap_net" }, { FishFlop, "mail_drop" },
            { GlassCrack, "impact_glass" }, { GlassBurst, "impact_glass" }, { Flood, "gas_leak" },
            { LampOn, "crusher_lever" }
        };

        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            Audio.AudioService service = Audio.AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Audio.Sfx.Play(Pick(id), at, volume, pitch);
    }

    // What a device has left: shots or seconds of pressure. Used up it rests; left alone before that it fills up again.
    public sealed class DeviceCharge
    {
        public readonly float Full, Rest;

        public float Left { get; private set; }
        public float RestLeft { get; private set; }
        public bool Ready => RestLeft <= 0f && Left > 0f;
        public float Share => RestLeft > 0f ? 1f - RestLeft / Rest : Left / Full;

        public DeviceCharge(float full, float rest)
        {
            Full = Left = full;
            Rest = rest;
        }

        // True when that was the last of it.
        public bool Use(float amount)
        {
            if (!Ready)
                return false;
            Left = Mathf.Max(0f, Left - amount);
            if (Left > 0.0001f)
                return false;
            Left = 0f;
            RestLeft = Rest;
            return true;
        }

        // True in the moment it is ready again.
        public bool Tick(float dt, bool manned)
        {
            if (RestLeft > 0f)
            {
                RestLeft = Mathf.Max(0f, RestLeft - dt);
                if (RestLeft > 0f)
                    return false;
                Left = Full;
                return true;
            }
            if (!manned)
                Left = Mathf.Min(Full, Left + Full / Rest * dt);
            return false;
        }
    }

    // Who is hit by something that goes along a line.
    public static class LineHits
    {
        // The nearest point of the way from a to b, and how far the body is beside it (flat) and over it.
        public static bool Near(Vector3 a, Vector3 b, Vector3 body, float reach, float high, out Vector3 at)
        {
            var way = new Vector2(b.x - a.x, b.z - a.z);
            float u = way.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(new Vector2(body.x - a.x, body.z - a.z), way) / way.sqrMagnitude);
            at = Vector3.Lerp(a, b, u);
            return new Vector2(body.x - at.x, body.z - at.z).sqrMagnitude <= reach * reach && Mathf.Abs(body.y - at.y) <= high;
        }

        // From a gun on the deck of the freighter to where its shot leaves the ship, a little past the railing. The gun itself
        // when it stands on the ground.
        public static Vector3 PastTheRail(Vector3 gun, Vector3 aim)
        {
            Rect ship = HarborPlan.Freighter;
            if (gun.y < Storeys.Height * 0.5f || !ship.Contains(new Vector2(gun.x, gun.z)))
                return gun;
            aim.y = 0f;
            aim.Normalize();
            float x = Mathf.Abs(aim.x) < 0.001f ? float.MaxValue : ((aim.x > 0f ? ship.xMax : ship.xMin) - gun.x) / aim.x;
            float z = Mathf.Abs(aim.z) < 0.001f ? float.MaxValue : ((aim.z > 0f ? ship.yMax : ship.yMin) - gun.z) / aim.z;
            return gun + aim * (Mathf.Min(x, z) + 0.5f);
        }

        static readonly RaycastHit[] hits = new RaycastHit[32];

        // How far something flies before a wall stops it. Bodies do not, and what a blast breaks only when it is asked for.
        public static float FreeWay(Vector3 from, Vector3 direction, float distance, Transform own, List<Destructible> through = null)
        {
            int count = Physics.RaycastNonAlloc(from, direction, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float free = distance;
            for (int i = 0; i < count; i++)
                if (hits[i].distance < free && !hits[i].transform.IsChildOf(own) && hits[i].collider.GetComponentInParent<Health>() == null &&
                    (through == null || hits[i].collider.GetComponentInParent<Destructible>() == null))
                    free = hits[i].distance;
            if (through != null)
                for (int i = 0; i < count; i++)
                    if (hits[i].distance <= free && hits[i].collider.GetComponentInParent<Destructible>() is Destructible prop && !through.Contains(prop))
                        through.Add(prop);
            return free;
        }

        // Does a wall stand between two points? Bodies are none.
        public static bool Walled(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            if (way.sqrMagnitude < 0.0001f)
                return false;
            int count = Physics.RaycastNonAlloc(from, way.normalized, hits, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Health>() == null)
                    return true;
            return false;
        }
    }

    // A device the player mans like the guns of the wall (WallGun): stand behind it for a moment and it is his, the right
    // stick aims, the barrel follows. Walking away, rolling, dying, another weapon or an empty charge ends it. Meanwhile his
    // own weapon is changed for a stand-in without bullets, so aim, camera and recoil stay what they are.
    public abstract class HarborGun : MonoBehaviour
    {
        const float HoldSeconds = 0.7f, HoldRadius = 1.15f, Behind = 1.55f, Sits = 1.2f;
        const float LeaveAfter = 0.2f, Pushed = 0.5f, LetGo = 2.5f, TurnSpeed = 6f;
        protected const float BarrelHeight = 1.2f, BarrelLength = 1.3f, PloughAt = 15f;

        protected float Yaw { get; private set; }
        protected Vector3 Aim { get; private set; }
        protected Health Gunner { get; private set; }
        protected PlayerWeapon Weapon { get; private set; }
        protected GunMount Mount { get; private set; }

        PlayerController controller;
        DodgeAbility dodge;
        WeaponDefinition standIn, own;
        Renderer[] ready;
        HoldSpot spot;
        float pushedFor, pitch;

        public DeviceCharge Charge { get; private set; }
        public bool Manned => Gunner != null;

        protected abstract string Model { get; }
        protected abstract string Hint { get; }
        protected abstract float HalfArc { get; }
        protected abstract float Range { get; }
        protected abstract DeviceCharge MakeCharge();
        // The caller destroys it.
        protected abstract WeaponDefinition MakeStandIn();
        protected abstract void Fired();
        protected virtual void Works(float dt, Vector3 at) { }
        protected virtual void Rests() { }
        protected virtual float LockCone => 7f;

        internal void Build(float facing, RoofThings things)
        {
            Yaw = facing;
            Aim = TurretRules.Facing(facing);
            Charge = MakeCharge();
            Transform visual = QuarryModels.Empty("Visual", transform, transform.position);
            Mount = new GunMount(Model, visual, Aim, new Vector3(0f, BarrelHeight, BarrelLength));
            ready = new Renderer[] { HazardParts.Box(visual, "Ready", new Vector3(0f, 0.55f, 0f) - Aim * 0.46f, Vector3.one * 0.12f, HarborModels.Green, true) };
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.6f;
            box.size = new Vector3(1f, 1.2f, 1f);
            QuarryModels.Block(transform, box.center, box.size);
            spot = new HoldSpot(transform, transform.position - Aim * Behind, HoldRadius, HoldSeconds, Hint);
            things.Add(transform);
        }

        public void Tick(float dt, Health player, bool free)
        {
            if (Charge.Tick(dt, Manned))
                HarborPathSounds.Play(HarborPathSounds.GunMount, transform.position, 0.6f);
            QuarryModels.Switch(ready, Charge.Ready);
            if (Gunner == null)
            {
                if (spot.Tick(dt, player, Charge.Ready && free))
                    Man(player);
                pitch = Mathf.MoveTowards(pitch, Charge.RestLeft > 0f ? 20f : 3f, 60f * dt);
                Mount.Aim(dt, Aim, pitch);
                Rests();
                return;
            }
            spot.Tick(dt, player, false);
            Vector3 off = Gunner.transform.position - transform.position;
            off.y = 0f;
            pushedFor = controller.MoveDirection.sqrMagnitude > Pushed * Pushed ? pushedFor + dt : 0f;
            if (!Charge.Ready || Gunner.IsDead || pushedFor >= LeaveAfter || dodge != null && dodge.IsDodging ||
                off.sqrMagnitude > LetGo * LetGo || Weapon.Weapon != standIn)
            {
                Leave();
                return;
            }
            Vector3 wanted = Weapon.IsAiming ? TurretRules.Clamp(Yaw, Weapon.AimDirection, HalfArc) : Aim;
            Vector3 next = Vector3.RotateTowards(Aim, wanted, TurnSpeed * dt, 0f);
            // he goes round with it only where he has room
            if (ForestBodies.HasRoom(transform.position - next * Sits))
                Aim = next;
            Target(out Vector3 at);
            Vector3 to = at - Muzzle;
            pitch = Mathf.MoveTowards(pitch, Mathf.Clamp(Mathf.Atan2(-to.y, Mathf.Max(1f, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg, -10f, 40f), 120f * dt);
            Mount.Aim(dt, Aim, pitch);
            Works(dt, at);
        }

        // After everybody moved: he stays behind it and looks along the barrel, whatever pushes him.
        public void Late()
        {
            if (Gunner == null || Gunner.IsDead || dodge != null && dodge.IsDodging)
                return;
            Vector3 at = transform.position - Aim * Sits + Vector3.up * (ForestBodies.Middle * Gunner.transform.lossyScale.y + 0.02f);
            if ((Gunner.transform.position - at).sqrMagnitude > LetGo * LetGo)
                return;
            ForestBodies.Move(Gunner.transform, at);
            Gunner.transform.rotation = Quaternion.LookRotation(Aim);
        }

        void Man(Health player)
        {
            if (!player.TryGetComponent(out PlayerWeapon weapon) || !player.TryGetComponent(out controller))
                return;
            if (standIn == null)
                standIn = MakeStandIn();
            Gunner = player;
            Weapon = weapon;
            player.TryGetComponent(out dodge);
            pushedFor = 0f;
            own = weapon.Weapon;
            // the rounds in his magazine go back into the backpack, what does not fit lies at his feet
            ItemStack rounds = weapon.ChangeWeapon(standIn);
            if (!rounds.IsEmpty)
            {
                PlayerInventory pack = RaidManager.Instance != null ? RaidManager.Instance.PlayerInventory : null;
                int left = pack != null ? pack.Inventory.Add(rounds.Item, rounds.Count) : rounds.Count;
                if (left > 0)
                    LootPickup.SpawnDropped(rounds.Item, left, transform.position - Aim * Behind);
            }
            weapon.Fired += Fired;
            controller.Carried = true;
            HarborPathSounds.Play(HarborPathSounds.GunMount, transform.position);
            CombatFx.Shake(0.15f);
        }

        void Leave()
        {
            if (!Charge.Ready)
                BarkBubbles.Show(transform, 2.1f, "EMPTY", HarborModels.Amber, true);
            Rests();
            Let(true);
        }

        void Let(bool armed)
        {
            if (Weapon != null)
            {
                Weapon.Fired -= Fired;
                // unless he took another one out of the backpack meanwhile
                if (armed && Weapon.Weapon == standIn)
                {
                    WeaponDefinition worn = RaidManager.Worn?.Weapon;
                    Weapon.ChangeWeapon(worn != null ? worn : own);
                }
            }
            if (controller != null)
                controller.Carried = false;
            Gunner = null;
        }

        // The raid is over: no more shots, he stands where he stands.
        public void Stop()
        {
            Rests();
            if (Gunner != null)
                Let(false);
        }

        void OnDestroy()
        {
            if (Gunner != null)
                Let(false);
            if (standIn != null)
                Destroy(standIn);
        }

        // ---------- aim ----------

        // where the shot begins, on the storey of the gun
        protected Vector3 Pivot => transform.position + Vector3.up * (BarrelHeight + 0.2f);
        // where it goes down from: past the railing of the ship
        protected Vector3 Muzzle => LineHits.PastTheRail(Pivot, Aim);

        // The enemy closest to the line of the barrel, else the ground out there.
        protected bool Target(out Vector3 at)
        {
            Vector3 pivot = Pivot, from = Muzzle;
            at = from + Aim * PloughAt;
            bool high = transform.position.y > Storeys.Height * 0.5f;
            at.y = high ? 0.6f : pivot.y - 0.4f;
            float best = LockCone;
            bool found = false;
            foreach (RangedEnemy enemy in RangedEnemy.Active)
            {
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                    continue;
                Vector3 body = enemy.transform.position, flat = body - pivot;
                bool level = Storeys.Same(QuarryModels.Feet(enemy.Health), transform.position.y);
                flat.y = 0f;
                float off = Vector3.Angle(Aim, flat);
                if (off >= best || flat.sqrMagnitude > Range * Range || !high && !level || !BorderShots.InView(level ? pivot : from, body, enemy.transform))
                    continue;
                best = off;
                at = body;
                found = true;
            }
            return found;
        }

        // The way of a shot: straight on its own storey, or level to the railing and then down. legs: from, to, from, to.
        protected void Course(Vector3 at, List<Vector3> legs, List<Destructible> through)
        {
            legs.Clear();
            Vector3 pivot = Pivot, rail = Muzzle;
            bool below = !Storeys.Same(at.y, pivot.y);
            if (!below || (rail - pivot).sqrMagnitude < 0.01f)
            {
                Leg(pivot, (at - pivot).normalized, Range, legs, through);
                return;
            }
            Vector3 level = rail - pivot;
            float length = level.magnitude;
            if (Leg(pivot, level / length, length, legs, through) < length - 0.01f)
                return;
            Vector3 down = at - rail;
            Leg(rail, down.normalized, Mathf.Max(0.5f, Range - length), legs, through);
        }

        float Leg(Vector3 from, Vector3 way, float distance, List<Vector3> legs, List<Destructible> through)
        {
            float free = LineHits.FreeWay(from, way, distance, transform, through);
            legs.Add(from);
            legs.Add(from + way * free);
            return free;
        }
    }

    // The two guns: Anim_Yaw turns, Anim_Pitch in it tilts and jumps back with a shot. Finds out by itself which way the
    // barrel of the model points.
    public sealed class GunMount
    {
        const float MostKick = 0.35f, ComesBack = 1.4f;

        readonly Transform turning, tilting, muzzle;
        readonly Vector3 rest;
        readonly Quaternion turningRest, tiltingRest;
        float kick;

        public Vector3 Muzzle => muzzle.position;

        public GunMount(string name, Transform parent, Vector3 aim, Vector3 muzzleAt)
        {
            Transform model = HarborModels.Make(name, parent, parent.position, 0f);
            turning = HarborModels.Part(model, "Anim_Yaw");
            tilting = HarborModels.Part(turning, "Anim_Pitch");
            if (model == null)
            {
                HazardParts.Box(parent, "Foot", new Vector3(0f, 0.35f, 0f), new Vector3(0.8f, 0.7f, 0.8f), HarborModels.Dark);
                turning = QuarryModels.Empty("Anim_Yaw", parent, parent.position + Vector3.up * 0.7f);
                HazardParts.Box(turning, "Fork", new Vector3(0f, 0.18f, 0f), new Vector3(0.6f, 0.36f, 0.5f), HarborModels.Teal);
                tilting = QuarryModels.Empty("Anim_Pitch", turning, parent.position + Vector3.up * 1.15f);
                HazardParts.Box(tilting, "Barrel", new Vector3(0f, 0f, 0.4f), new Vector3(0.24f, 0.24f, 1.7f), HarborModels.Steel);
            }
            Quaternion turned = Quaternion.identity;
            if (tilting != null && Backwards(tilting))
                turned = Quaternion.Euler(0f, 180f, 0f);
            if (turning != null)
                turningRest = turned * turning.rotation;
            muzzle = HarborModels.Part(tilting, "Muzzle");
            if (tilting != null)
            {
                rest = tilting.localPosition;
                tiltingRest = turned * tilting.rotation;
            }
            if (muzzle == null)
            {
                // before the turn the model may look the other way
                Vector3 at = parent.position + turned * muzzleAt;
                muzzle = QuarryModels.Empty("Muzzle", tilting != null ? tilting : turning != null ? turning : parent, at);
            }
            Aim(0f, aim, 0f);
        }

        // Does most of the barrel lie on the -z side of its axle?
        static bool Backwards(Transform tilting)
        {
            Transform muzzle = HarborModels.Part(tilting, "Muzzle");
            if (muzzle != null)
                return muzzle.position.z < tilting.position.z;
            float front = 0f, back = 0f;
            foreach (Renderer r in tilting.GetComponentsInChildren<Renderer>(true))
            {
                front = Mathf.Max(front, r.bounds.max.z - tilting.position.z);
                back = Mathf.Max(back, tilting.position.z - r.bounds.min.z);
            }
            return back > front;
        }

        // aim: flat. down: how far the barrel looks down (degrees).
        public void Aim(float dt, Vector3 aim, float down)
        {
            kick = Mathf.MoveTowards(kick, 0f, ComesBack * dt);
            Quaternion yaw = Quaternion.LookRotation(aim), barrel = yaw * Quaternion.Euler(down, 0f, 0f);
            if (turning != null)
                turning.rotation = yaw * turningRest;
            if (tilting == null)
                return;
            tilting.localPosition = rest;
            tilting.rotation = barrel * tiltingRest;
            tilting.position -= barrel * Vector3.forward * kick;
        }

        public void Kick(float by) => kick = Mathf.Min(MostKick, kick + by);
    }

    // Something that hangs too high for a level shot: when the player aims at it, his shot goes there.
    public interface IHarborTarget
    {
        bool CanBeShot { get; }
        Vector3 Aim { get; }
        // where its rope is made fast, at the height of a man
        Vector3 Cleat { get; }
        Transform Root { get; }
        void Shot(float after);
    }

    public sealed class HarborShots
    {
        // how far beside the line of the shot it may hang (m), and not smaller than this seen from far (degrees)
        public const float Beside = 1.3f, Cone = 6f, LeastRange = 22f;
        // nobody drops a ton of fish on himself by accident
        public const float From = 3.4f, FromCleat = 1f;

        readonly List<IHarborTarget> targets = new List<IHarborTarget>();
        Health player;
        PlayerWeapon weapon;

        public void Add(IHarborTarget target) => targets.Add(target);

        public void Watch(Health who)
        {
            if (who == player)
                return;
            Release();
            player = who;
            if (player != null && player.TryGetComponent(out weapon))
                weapon.Fired += Fired;
        }

        public void Release()
        {
            if (weapon != null)
                weapon.Fired -= Fired;
            weapon = null;
            player = null;
        }

        // Does a shot from here this way mean the thing over there? Heights do not count.
        public static bool Meant(Vector3 from, Vector3 aim, Vector3 target, float range, float least = From)
        {
            Vector3 to = target - from;
            to.y = aim.y = 0f;
            float far = to.magnitude;
            if (far < least || far > range)
                return false;
            float off = Vector3.Angle(aim, to);
            return off < 60f && (off <= Cone || Mathf.Sin(off * Mathf.Deg2Rad) * far <= Beside);
        }

        void Fired()
        {
            WeaponDefinition gun = weapon != null ? weapon.Weapon : null;
            // the stand-in of a device has no bullets
            if (gun == null || gun.ProjectilePrefab == null || player == null || player.IsDead)
                return;
            Vector3 aim = weapon.AimDirection, muzzle = player.transform.position + Vector3.up * 0.3f;
            float range = Mathf.Max(LeastRange, gun.Range * GearEffects.WeaponRange);
            foreach (IHarborTarget target in targets)
            {
                if (!target.CanBeShot || !Storeys.Same(QuarryModels.Feet(player), target.Root.position.y))
                    continue;
                bool high = Meant(muzzle, aim, target.Aim, range) && BorderShots.InView(muzzle, target.Aim, target.Root);
                if (!high && !(Meant(muzzle, aim, target.Cleat, range, FromCleat) && BorderShots.InView(muzzle, target.Cleat, target.Root)))
                    continue;
                Vector3 to = (high ? target.Aim : target.Cleat) - muzzle;
                Projectile.Spawn(gun, player.Team, muzzle + to.normalized * 0.6f, to, player.gameObject, 0.1f, rangeScale: Mathf.Max(0.1f, to.magnitude / gun.Range / 1.5f));
                target.Shot(Mathf.Min(0.6f, to.magnitude / Mathf.Max(10f, gun.ProjectileSpeed)));
                return;
            }
        }
    }
}
