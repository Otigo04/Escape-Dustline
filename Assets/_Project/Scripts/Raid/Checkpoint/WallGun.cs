using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Raid
{
    // A heavy gun on the wall walk for the player: stand behind it for a moment and it is his. The right stick aims as ever,
    // the barrel follows within its arc and lowers itself to whoever stands down there. Too hot after 12 s. Walking away,
    // rolling, dying or another weapon ends it. Meanwhile PlayerWeapon carries a stand-in without bullets: aim, camera,
    // flash and recoil stay what they are, only the bullets come from here.
    public sealed class WallGun : MonoBehaviour
    {
        const float HoldSeconds = 0.7f, HoldRadius = 1.15f, Behind = 1.55f, Sits = 1.2f, HalfArc = 78f;
        const float Interval = 0.1f, Damage = 17f, Range = 44f, BulletSpeed = 52f, Spread = 7f;
        // the stand-in: how much it shakes and flashes
        const float Bang = 13f;
        const int BulletsPerShot = 2;
        // where it shoots when nobody is in the aim: the ground this far out
        const float PloughAt = 19f, LockCone = 7.5f;
        const float BarrelHeight = 1.16f, BarrelLength = 1.42f;
        const float LeaveAfter = 0.2f, Pushed = 0.5f, LetGo = 2.5f;
        // whoever is shot at ducks, but not for ever
        const float DuckWithin = 2.6f, DuckSeconds = 0.4f, DuckEvery = 1.3f;

        readonly GunHeat heat = new GunHeat();
        readonly Dictionary<RangedEnemy, float> ducked = new Dictionary<RangedEnemy, float>();
        float yaw, pushedFor, pitch;
        MountedGun model;
        Renderer[] ready;
        HoldSpot spot;
        ParticleSystem steam;
        WeaponDefinition standIn, bullet, own;
        Health gunner;
        PlayerWeapon weapon;
        PlayerController controller;
        DodgeAbility dodge;
        Vector3 seat, aim;

        public bool Manned => gunner != null;
        public GunHeat Heat => heat;

        public static WallGun Create(Transform parent, Vector3 at, float yaw, RoofThings things)
        {
            Transform root = QuarryModels.Empty("Wall Gun", parent, TurretRules.BehindTheParapet(at));
            var made = root.gameObject.AddComponent<WallGun>();
            made.Build(yaw, things);
            return made;
        }

        void Build(float facing, RoofThings things)
        {
            yaw = facing;
            aim = TurretRules.Facing(yaw);
            seat = transform.position - aim * Behind;
            Transform visual = QuarryModels.Empty("Visual", transform, transform.position);
            model = new MountedGun(CheckpointContent.Gun, visual, aim, new Vector3(0f, BarrelHeight, BarrelLength));
            ready = new Renderer[] { HazardParts.Box(visual, "Ready", new Vector3(0f, 0.55f, 0f) - aim * 0.46f, Vector3.one * 0.12f, CheckpointModels.Green, true) };
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.6f;
            box.size = new Vector3(1f, 1.2f, 1f);
            QuarryModels.Block(transform, box.center, box.size);
            spot = new HoldSpot(transform, seat, HoldRadius, HoldSeconds, "MAN THE GUN");
            steam = AbilityFx.Puffs("Steam", transform, false, new Color(0.9f, 0.9f, 0.9f, 0.4f), 0.7f, 1.4f, 7f, 14);
            steam.transform.position = transform.position + Vector3.up * BarrelHeight;
            things.Add(transform);
        }

        public void Tick(float dt, Health player, bool free, BorderShots shots)
        {
            bool cooling = !heat.Manned && heat.CoolLeft > 0f;
            bool tooHot = heat.Tick(dt);
            if (cooling && heat.CoolLeft <= 0f)
            {
                steam.Stop();
                BorderSounds.Play(BorderSounds.GunMount, transform.position, 0.6f);
            }
            QuarryModels.Switch(ready, heat.Ready);

            if (gunner == null)
            {
                if (spot.Tick(dt, player, heat.Ready && free))
                    Man(player, shots);
                pitch = Mathf.MoveTowards(pitch, heat.CoolLeft > 0f ? 25f : 4f, 60f * dt);
                model.Aim(dt, aim, pitch);
                return;
            }
            // the ring stays away while he sits there
            spot.Tick(dt, player, false);

            Vector3 off = gunner.transform.position - (seat + Vector3.up * (gunner.transform.position.y - seat.y));
            pushedFor = controller.MoveDirection.sqrMagnitude > Pushed * Pushed ? pushedFor + dt : 0f;
            if (tooHot || gunner.IsDead || pushedFor >= LeaveAfter || dodge != null && dodge.IsDodging || off.sqrMagnitude > LetGo * LetGo || weapon.Weapon != standIn)
            {
                Leave(shots, tooHot);
                return;
            }
            Vector3 wanted = weapon.IsAiming ? TurretRules.Clamp(yaw, weapon.AimDirection, HalfArc) : aim;
            aim = Vector3.RotateTowards(aim, wanted, 7f * dt, 0f);
            Target(out Vector3 at);
            Vector3 from = Muzzle;
            Vector3 to = at - from;
            pitch = Mathf.MoveTowards(pitch, Mathf.Atan2(-to.y, Mathf.Max(1f, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg, 120f * dt);
            model.Aim(dt, aim, pitch);
        }

        // After everybody moved: he stays behind it and looks along the barrel, whatever pushes him.
        public void Late()
        {
            if (gunner == null || gunner.IsDead || dodge != null && dodge.IsDodging)
                return;
            // he goes round with the gun, where its seat is
            Vector3 at = transform.position - aim * Sits + Vector3.up * (ForestBodies.Middle * gunner.transform.lossyScale.y + 0.02f);
            if ((gunner.transform.position - at).sqrMagnitude > LetGo * LetGo)
                return;
            ForestBodies.Move(gunner.transform, at);
            gunner.transform.rotation = Quaternion.LookRotation(aim);
        }

        void Man(Health player, BorderShots shots)
        {
            if (!player.TryGetComponent(out weapon) || !player.TryGetComponent(out controller))
                return;
            if (bullet == null)
            {
                WeaponDefinition with = BorderWeapons.WithBullet(player);
                if (with == null)
                    return;
                bullet = BorderWeapons.Make(with, "Wall LMG", Damage, Interval, Range, BulletSpeed, Spread);
                standIn = BorderWeapons.Make(null, "Wall LMG", Bang, Interval, Range, BulletSpeed, 0f);
            }
            if (!heat.Man())
                return;
            gunner = player;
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
                    LootPickup.SpawnDropped(rounds.Item, left, seat);
            }
            weapon.Fired += Fire;
            controller.Carried = true;
            shots.Off = true;
            BorderSounds.Play(BorderSounds.GunMount, transform.position);
            CombatFx.Shake(0.2f);
        }

        void Leave(BorderShots shots, bool tooHot)
        {
            heat.Leave();
            shots.Off = false;
            Let(true);
            steam.Play();
            BorderSounds.Play(BorderSounds.GunHot, transform.position, tooHot ? 1f : 0.5f);
            if (tooHot)
                BarkBubbles.Show(transform, 2.1f, "TOO HOT", CheckpointModels.Amber, true);
        }

        void Let(bool armed)
        {
            if (weapon != null)
            {
                weapon.Fired -= Fire;
                // unless he took another one out of the backpack meanwhile
                if (armed && weapon.Weapon == standIn)
                {
                    WeaponDefinition worn = RaidManager.Worn?.Weapon;
                    weapon.ChangeWeapon(worn != null ? worn : own);
                }
            }
            if (controller != null)
                controller.Carried = false;
            gunner = null;
        }

        // The raid is over: no more shots, he stands where he stands.
        public void Stop()
        {
            if (gunner != null)
                Let(false);
        }

        void OnDestroy()
        {
            Stop();
            if (standIn != null)
                Destroy(standIn);
            if (bullet != null)
                Destroy(bullet);
        }

        // ---------- shots ----------

        Vector3 Barrel => model.Muzzle;
        Vector3 Muzzle => TurretRules.PastTheEdge(transform.position + Vector3.up * (BarrelHeight + 0.25f), aim);

        // The enemy closest to the line of the barrel, else the ground out there.
        bool Target(out Vector3 at)
        {
            Vector3 from = Muzzle;
            at = from + aim * PloughAt;
            at.y = 0.1f;
            float best = LockCone;
            bool found = false;
            foreach (RangedEnemy enemy in RangedEnemy.Active)
            {
                if (enemy == null || enemy.Health == null || enemy.Health.IsDead)
                    continue;
                Vector3 to = enemy.transform.position - from, flat = new Vector3(to.x, 0f, to.z);
                float off = Vector3.Angle(aim, flat);
                if (off >= best || flat.sqrMagnitude > Range * Range || !BorderShots.InView(from, enemy.transform.position, enemy.transform))
                    continue;
                best = off;
                at = enemy.transform.position;
                found = true;
            }
            return found;
        }

        void Fire()
        {
            if (gunner == null || gunner.IsDead)
                return;
            bool sees = Target(out Vector3 at);
            Vector3 from = Muzzle, way = (at - from).normalized;
            float scale = GearEffects.Damage * (Save.GameSession.Current != null ? Save.GameSession.Current.Tree.DamageMultiplier : 1f);
            for (int i = 0; i < BulletsPerShot; i++)
            {
                Quaternion wide = Quaternion.AngleAxis(Random.Range(-0.5f, 0.5f) * Spread, Vector3.up);
                Vector3 shot = wide * way;
                if (!sees)
                    // ploughs up and down the strip
                    shot = (shot + Vector3.up * Random.Range(-0.05f, 0.07f)).normalized;
                Projectile made = Projectile.Spawn(bullet, gunner.Team, from, shot, gunner.gameObject, scale);
                if (made != null && i == 0)
                    made.HitTarget += Count;
            }
            model.Kick(0.09f);
            CombatFx.Flame(Barrel, 0.8f);
            CombatFx.Kick(-aim * 0.16f);
            Duck(at);
        }

        // PlayerWeapon counted the shot, so the hit counts too.
        static void Count(Health target)
        {
            if (Save.GameSession.Current != null)
                Save.GameSession.Current.Stats.shotsHit++;
        }

        // Whoever is close to where it hits ducks for a moment and does not shoot back.
        void Duck(Vector3 at)
        {
            foreach (RangedEnemy enemy in RangedEnemy.Active)
            {
                if (enemy == null || enemy.Health.IsDead || QuarryModels.IsBoss(enemy.Health))
                    continue;
                Vector3 d = enemy.transform.position - at;
                if (d.x * d.x + d.z * d.z > DuckWithin * DuckWithin || Mathf.Abs(d.y) > 3f || ducked.TryGetValue(enemy, out float until) && Time.time < until)
                    continue;
                ducked[enemy] = Time.time + DuckEvery;
                KnockbackReceiver.Stun(enemy.gameObject, DuckSeconds);
            }
        }

        // Did a bullet of this gun bring him down?
        public bool Killed(Health body) => bullet != null && body.LastDamage.Weapon == bullet;
    }
}
