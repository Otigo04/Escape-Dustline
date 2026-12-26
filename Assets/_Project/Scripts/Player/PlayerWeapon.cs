using System;
using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.Player
{
    // Twin-stick weapon: you aim and shoot yourself (Orhan, 2026-12-17, replaces the auto-aim from the GDD).
    // Right stick: pushing it aims, and as long as it is pushed the weapon fires. Gamepad right stick and the
    // on-screen right stick (ExternalAim) behave the same. On PC the mouse aims and the left button fires.
    // The weapon comes from the equipment in the save. The serialized weapon is the fallback (tests, empty save).
    // Ammunition: the magazine is filled from the backpack, without rounds there the weapon clicks empty.
    // Grenades are thrown from the backpack as well (G key or the HUD button).
    [RequireComponent(typeof(Health))]
    public class PlayerWeapon : MonoBehaviour
    {
        // how long the aim line is while the stick aims (only a hint, not the weapon's range)
        const float AimLineLength = 5f;
        // Distance (m) ahead on the aim line that the shot converges on. The gun sits beside the body, so without this the bullet
        // would fly parallel to the aim line and miss what the aim line points at.
        const float AimConvergence = 9f;
        const float GrenadeCooldown = 1f;

        [SerializeField] WeaponDefinition weapon;
        [SerializeField] float muzzleHeight = 0.3f;
        [SerializeField] float muzzleForward = 0.6f;
        [SerializeField] float aimTurnSpeed = 1080f;
        [SerializeField] Material aimLineMaterial;

        Health health;
        DodgeAbility dodge;
        PlayerAvatar avatar;
        PlayerInventory inventory;
        GameState state;
        InputAction aim;
        Camera viewCamera;
        Transform aimLine;
        static readonly bool ShowAimLine = false;
        float nextFireTime;
        readonly BurstFire burst = new BurstFire();
        float nextThrowTime;
        float nextDryClick;
        Vector3 aimDirection = Vector3.forward;
        readonly TwinStickAim stickAim = new TwinStickAim();
        // this frame: the aim comes from a stick (not the mouse), and the stick is pushed far enough to fire
        bool stickAiming;
        bool firing;
        readonly System.Collections.Generic.List<Vector3> assistTargets = new System.Collections.Generic.List<Vector3>();

        readonly LoadedRounds rounds = new LoadedRounds();
        bool firstLoadDone;
        float reloadStart, reloadEnd;

        public WeaponDefinition Weapon => weapon;

        // True while the player pushes the aim stick or holds the mouse button.
        public bool IsAiming { get; private set; }

        // World direction of the aim on the ground plane. Keeps the last value when not aiming.
        public Vector3 AimDirection => aimDirection;

        // The on-screen aim stick: x right, y forward (away from the camera).
        public Vector2 ExternalAim { get; set; }

        // True if a screen position is on the HUD, then a mouse click there does not shoot.
        public Func<Vector2, bool> PointerBlocked { get; set; }

        // True while a window is open.
        public bool Holstered { get; set; }

        public bool UsesAmmo => weapon != null && weapon.AmmoType != AmmoType.None && inventory != null;
        public int Magazine => rounds.Count;
        public int Reserve => UsesAmmo ? inventory.Inventory.CountAmmo(weapon.AmmoType) : 0;
        public bool IsReloading => reloadEnd > 0f;
        public float ReloadProgress => IsReloading ? Mathf.InverseLerp(reloadStart, reloadEnd, Time.time) : 0f;

        // What the player picked to throw; lives as long as this raid.
        public GrenadeSelection Grenades { get; } = new GrenadeSelection();
        public int GrenadeCount => inventory != null ? GrenadeSelection.CountOf(inventory.Inventory) : 0;
        public ItemDefinition CurrentGrenade => inventory != null ? Grenades.Current(inventory.Inventory)?.Item : null;
        public int GrenadesOf(ItemDefinition item) => inventory != null ? GrenadeSelection.CountOf(inventory.Inventory, item) : 0;
        public void ListGrenades(List<HealSelection.Kind> kinds) => GrenadeSelection.List(inventory.Inventory, kinds);

        public event Action Fired;
        // The shot itself: muzzle, direction, scatter in degrees, round, how far it is heard (co-op).
        public event Action<Vector3, Vector3, float, AmmoTier, float> Shot;
        public event Action OutOfAmmo;

        void Awake()
        {
            health = GetComponent<Health>();
            dodge = GetComponent<DodgeAbility>();
            avatar = GetComponent<PlayerAvatar>();
            inventory = GetComponent<PlayerInventory>();

            aim = new InputAction("Aim", InputActionType.Value);
            aim.AddBinding("<Gamepad>/rightStick");

            aimDirection = transform.forward;
            CreateAimLine();
        }

        void Start()
        {
            // Equipped weapon wins over the scene's fallback.
            state = GameSession.Current;
            Equipment worn = RaidManager.Worn;
            WeaponDefinition equipped = worn?.Weapon;
            if (equipped != null)
                weapon = equipped;

            if (!TryGetComponent(out ThermalView _))
                gameObject.AddComponent<ThermalView>();

            // Armor lowers the damage the player takes.
            if (worn != null)
                health.DamageTakenMultiplier = GearEffects.DamageTaken(worn, RaidManager.Instance != null ? RaidManager.Instance.Buffs : null);
        }

        void OnEnable() => aim.Enable();

        void OnDisable()
        {
            aim.Disable();
            IsAiming = false;
            burst.Cancel();
            if (aimLine != null)
                aimLine.gameObject.SetActive(false);
        }

        void OnDestroy() => aim.Dispose();

        void Update()
        {
            if (weapon == null || health.IsDead)
            {
                IsAiming = false;
                burst.Cancel();
                UpdateAimLine();
                return;
            }

            // all Start calls are done by now (the raid has packed the backpack): the raid starts with a full magazine
            if (!firstLoadDone)
            {
                firstLoadDone = true;
                FillMagazine();
            }

            IsAiming = TryReadAim(out Vector3 direction);
            if (IsAiming)
            {
                aimDirection = direction;
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, aimTurnSpeed * Time.deltaTime);
            }

            UpdateAimLine();
            UpdateReload();

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (!Holstered && ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame)))
                Reload();
            if (!Holstered && ((keyboard != null && keyboard.gKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)))
                ThrowGrenade();

            // a burst ends early when the aim, the magazine or the moment is gone
            if (!IsAiming || IsReloading || (UsesAmmo && rounds.Count <= 0) || (dodge != null && dodge.IsDodging))
                burst.Cancel();

            // the rest of a burst comes by itself, also when the stick is no longer pushed far enough to fire
            bool inBurst = burst.Active;
            if (inBurst && !burst.Next(Time.time))
                return;

            if (!inBurst && (!IsAiming || !firing || (dodge != null && dodge.IsDodging)))
                return;

            if (!inBurst && (Time.time < nextFireTime || IsReloading))
                return;

            if (UsesAmmo && rounds.Count <= 0)
            {
                if (!Reload() && Time.time >= nextDryClick)
                {
                    nextDryClick = Time.time + 0.6f;
                    CombatFx.PlaySound(FxSynth.Sound.DryFire, transform.position, 0.8f);
                    OutOfAmmo?.Invoke();
                }

                return;
            }

            // the touch stick gets a small pull towards an enemy near the line; the body turns to where the shot goes
            if (ExternalAim.sqrMagnitude > 0.0001f)
                direction = Assisted(direction);
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            if (!inBurst)
                burst.Begin(weapon.BurstCount, weapon.BurstInterval, Time.time);
            Fire(direction);
            if (inBurst)
                return;
            nextFireTime = Time.time + weapon.FireInterval * (state != null ? state.Tree.FireIntervalMultiplier : 1f);
        }

        bool TryReadAim(out Vector3 direction)
        {
            direction = default;
            stickAiming = false;
            firing = false;
            if (Holstered)
            {
                stickAim.Release();
                return false;
            }

            if (viewCamera == null)
            {
                viewCamera = Camera.main;
                if (viewCamera == null)
                    return false;
            }

            // Stick first. The vector is turned the same way as the movement stick: "up" is away from the camera.
            Vector2 stick = ExternalAim.sqrMagnitude > 0.0001f ? ExternalAim : aim.ReadValue<Vector2>();
            // A light push aims, a far push fires; the direction is smoothed (TwinStickAim).
            Vector3 forward = Vector3.ProjectOnPlane(viewCamera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (stickAim.Update(Mathf.Min(1f, stick.magnitude), forward * stick.y + right * stick.x, Time.deltaTime))
            {
                direction = stickAim.Direction;
                stickAiming = true;
                firing = stickAim.Firing;
                return true;
            }

            // Mouse, for the editor and PC.
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                Vector2 pointer = mouse.position.ReadValue();
                if (PointerBlocked != null && PointerBlocked(pointer))
                    return false;

                Ray ray = viewCamera.ScreenPointToRay(pointer);
                var ground = new Plane(Vector3.up, new Vector3(0f, transform.position.y + muzzleHeight, 0f));
                if (ground.Raycast(ray, out float enter))
                {
                    Vector3 toPoint = ray.GetPoint(enter) - transform.position;
                    toPoint.y = 0f;
                    if (toPoint.sqrMagnitude > 0.04f)
                    {
                        direction = toPoint.normalized;
                        firing = true;
                        return true;
                    }
                }
            }

            return false;
        }

        // Enemies in range that the shot can reach (nothing solid in between) pull the aim a little (AimAssist).
        Vector3 Assisted(Vector3 direction)
        {
            if (weapon == null)
                return direction;

            assistTargets.Clear();
            foreach (Health other in Health.Active)
            {
                if (other == null || other.IsDead || other.IsInvulnerable || other.Team == health.Team || !Storeys.SameFeet(transform, other.transform))
                    continue;
                if (SmokeCloud.Blocks(transform.position, other.transform.position))
                    continue;
                if (!AimAssist.Reaches(transform, other.transform, muzzleHeight))
                    continue;
                assistTargets.Add(other.transform.position);
            }

            return AimAssist.Adjust(transform.position, direction, assistTargets, Reach);
        }

        // ----- Ammunition -----

        // Starts a reload. False if there is nothing to do or no ammunition.
        public bool Reload()
        {
            if (!UsesAmmo || IsReloading || health.IsDead || rounds.Count >= weapon.MagazineSize || Reserve <= 0)
                return false;

            float multiplier = state != null ? state.ReloadTimeMultiplier : 1f;
            reloadStart = Time.time;
            reloadEnd = Time.time + (Dustline.Cheats.CheatFlags.NoReload ? 0f : weapon.ReloadSeconds * multiplier);
            Dustline.Audio.Sfx.Reload(weapon, reloadEnd - reloadStart, transform);
            return true;
        }

        void UpdateReload()
        {
            if (!IsReloading || Time.time < reloadEnd)
                return;

            reloadEnd = 0f;
            int before = rounds.Count;
            FillMagazine();
            // topping up after every shot is no practice
            if ((rounds.Count - before) * 2 >= weapon.MagazineSize)
                state?.Skills.AddXp(Skill.Reloading, PlayerSkills.XpForReload);
        }

        void FillMagazine()
        {
            if (!UsesAmmo)
                return;

            // the best kind ends up on top and is fired first
            List<ItemStack> taken = inventory.Inventory.TakeAmmo(weapon.AmmoType, weapon.MagazineSize - rounds.Count, ArmorAhead());
            for (int i = taken.Count - 1; i >= 0; i--)
                rounds.Load(taken[i].Item, taken[i].Count);
        }

        // What the nearest enemy wears: a reload picks the rounds for him. Light when nobody is near.
        ArmorClass ArmorAhead()
        {
            var armor = ArmorClass.Light;
            float nearest = Reach * Reach;
            foreach (Health other in Health.Active)
            {
                if (other == null || other.IsDead || other.Team == health.Team)
                    continue;
                float distance = (other.transform.position - transform.position).sqrMagnitude;
                if (distance >= nearest)
                    continue;
                nearest = distance;
                armor = other.Armor;
            }
            return armor;
        }

        // Empties the magazine at the end of a raid. The rounds go back to the owner.
        public List<ItemStack> Unload()
        {
            reloadEnd = 0f;
            return rounds.TakeAll();
        }

        // Changes the weapon in the middle of a raid. Returns the rounds that were in the magazine, the new weapon
        // loads from the backpack on the next frame.
        public List<ItemStack> ChangeWeapon(WeaponDefinition next)
        {
            List<ItemStack> unloaded = Unload();
            weapon = next;
            burst.Cancel();
            Dustline.Audio.Sfx.WeaponSwap(transform.position);
            firstLoadDone = false;
            nextFireTime = 0f;
            return unloaded;
        }

        // On a stair the shot leans towards the enemy the aim points at. Unchanged on flat maps.
        Vector3 Leaned(Vector3 shot)
        {
            if (!Storeys.Active)
                return shot;

            Vector3 from = transform.position, best = default;
            from.y = Storeys.Feet(transform);
            float bestDistance = Reach;
            foreach (Health other in Health.Active)
            {
                if (other == null || other.IsDead || other.Team == health.Team || !Storeys.SameFeet(transform, other.transform))
                    continue;
                Vector3 to = other.transform.position;
                to.y = Storeys.Feet(other.transform);
                Vector3 flat = new Vector3(to.x - from.x, 0f, to.z - from.z);
                if (flat.magnitude >= bestDistance || Vector3.Angle(shot, flat) > AimAssist.MaxAngle)
                    continue;
                bestDistance = flat.magnitude;
                best = to;
            }

            return bestDistance < Reach ? Storeys.Tilt(shot, from, best) : shot;
        }

        void Fire(Vector3 direction)
        {
            Vector3 origin = Projectile.ClearMuzzle(transform.position, transform.position + Vector3.up * muzzleHeight + direction * muzzleForward);
            Vector3 aimed = direction;

            // the real muzzle of the weapon in the hand, if the model has one
            Transform muzzle = avatar != null && avatar.Visual != null ? avatar.Visual.Muzzle : null;
            if (muzzle != null)
            {
                origin = Projectile.ClearMuzzle(transform.position, muzzle.position);
                Vector3 toAimPoint = transform.position + direction * AimConvergence - origin;
                toAimPoint.y = 0f;
                if (toAimPoint.sqrMagnitude > 0.01f)
                    aimed = toAimPoint.normalized;
            }

            aimed = Leaned(aimed);
            float spreadDegrees = weapon.SpreadDegrees * (state != null ? state.SpreadMultiplier : 1f);
            ItemDefinition round = rounds.Next;
            float damage = (round != null ? round.AmmoDamage : 1f) * (state != null ? state.Tree.DamageMultiplier : 1f) * GearEffects.Damage;
            Vector3 shot = aimed;
            hitCounted = false;
            for (int i = 0; i < weapon.Pellets; i++)
            {
                float spread = UnityEngine.Random.Range(-spreadDegrees, spreadDegrees) * 0.5f;
                shot = Quaternion.AngleAxis(spread, Vector3.up) * aimed;
                Projectile projectile = Projectile.Spawn(weapon, health.Team, origin, shot, gameObject, damage, rangeScale: GearEffects.WeaponRange,
                    round: round != null ? round.AmmoTier : AmmoTier.Plain);
                if (projectile != null)
                    projectile.HitTarget += OnHit;
            }

            Equipment gear = GearEffects.Worn;
            float suppression = gear != null ? gear.Suppression : 0f;
            CombatFx.Muzzle(origin, weapon.Pellets > 1 ? aimed : shot, health.Team, weapon, suppression > 0f);
            // a shot is heard by the squads around
            float noise = GearEffects.ShotNoise(weapon.NoiseScale, (state != null ? state.Tree.NoiseMultiplier : 1f) * GearEffects.Noise, suppression);
            NoiseBus.Emit(transform.position, noise);
            Shot?.Invoke(origin, aimed, spreadDegrees, round != null ? round.AmmoTier : AmmoTier.Plain, noise);

            if (UsesAmmo && !Dustline.Cheats.CheatFlags.InfiniteAmmo)
                rounds.Spend();
            if (state != null)
                state.Stats.shotsFired++;
            Fired?.Invoke();

            if (UsesAmmo && rounds.Count <= 0)
                Reload();
        }

        // the range of the weapon with the scope on it
        float Reach => weapon.Range * GearEffects.WeaponRange;

        bool hitCounted;

        void OnHit(Health target)
        {
            if (state == null)
                return;

            // a shot with several pellets counts as one hit
            if (!hitCounted)
                state.Stats.shotsHit++;
            if (target.IsDead || !hitCounted)
                state.Skills.AddXp(Skill.Marksmanship, target.IsDead ? PlayerSkills.XpForKill : PlayerSkills.XpForHit);
            hitCounted = true;
        }

        // ----- Grenades -----

        public void ThrowGrenade()
        {
            if (inventory == null || health.IsDead || Time.time < nextThrowTime || (dodge != null && dodge.IsDodging))
                return;

            GridInventory.Entry entry = Grenades.Current(inventory.Inventory);
            if (entry == null)
                return;

            GrenadeDefinition grenade = entry.Item.Grenade;
            float range = grenade.ThrowRange * (state != null ? state.Skills.ThrowRangeMultiplier : 1f);
            Vector3 to = ThrowTarget(range);
            Vector3 toward = to - transform.position;
            toward.y = 0f;
            if (toward.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(toward, Vector3.up);

            Grenade thrown = Grenade.Throw(grenade, health.Team, HandPosition, to, gameObject);
            if (thrown != null)
                thrown.Hit += OnGrenadeHit;
            if (!Dustline.Cheats.CheatFlags.InfiniteGrenades)
                inventory.Inventory.TakeFrom(entry, 1);
            nextThrowTime = Time.time + GrenadeCooldown;
            Dustline.Audio.Sfx.GrenadeThrow(transform.position);

            if (state != null)
            {
                state.Stats.grenadesThrown++;
                state.Skills.AddXp(Skill.Throwing, PlayerSkills.XpForThrow);
            }
        }

        Vector3 HandPosition => transform.position + Vector3.up * 0.7f;

        // While aiming the grenade goes where the aim points, otherwise at the nearest enemy in range who is not behind a wall.
        Vector3 ThrowTarget(float range)
        {
            Vector3 position = transform.position;
            if (!IsAiming)
            {
                Health best = null;
                float bestDistance = range;
                foreach (Health other in Health.Active)
                {
                    if (other.Team == health.Team || other.IsDead || !Storeys.SameFeet(transform, other.transform)
                        || SmokeCloud.Blocks(transform.position, other.transform.position))
                        continue;

                    float d = Vector3.Distance(other.transform.position, position);
                    if (d < bestDistance && Grenade.FliesFree(HandPosition, other.transform.position, out _))
                    {
                        bestDistance = d;
                        best = other;
                    }
                }

                if (best != null)
                    return best.transform.position;
            }

            Vector3 direction = IsAiming ? aimDirection : transform.forward;
            return position + direction * (range * 0.75f);
        }

        void OnGrenadeHit(Health target)
        {
            state?.Skills.AddXp(Skill.Throwing, target.IsDead ? PlayerSkills.XpForGrenadeKill : PlayerSkills.XpForGrenadeHit);
        }

        // A thin bar from the player towards the aim, as long as the weapon's range.
        void CreateAimLine()
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "Aim Line";
            Destroy(bar.GetComponent<Collider>());
            aimLine = bar.transform;
            aimLine.SetParent(transform, false);

            var renderer = bar.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (aimLineMaterial != null)
                renderer.sharedMaterial = aimLineMaterial;

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(1f, 0.9f, 0.5f));
            renderer.SetPropertyBlock(block);
            bar.SetActive(false);
        }

        void UpdateAimLine()
        {
            if (aimLine == null)
                return;

            // owner: the permanent yellow line is gone (ShowAimLine). A short thin hint stays while the stick aims,
            // so a thumb sees where it points before the first shot.
            bool show = IsAiming && weapon != null && (ShowAimLine || stickAiming);
            aimLine.gameObject.SetActive(show);
            if (!show)
                return;

            float length = ShowAimLine ? Reach : Mathf.Min(Reach, AimLineLength);
            aimLine.position = transform.position + Vector3.up * 0.05f + aimDirection * (muzzleForward + length * 0.5f);
            aimLine.rotation = Quaternion.LookRotation(aimDirection, Vector3.up);
            aimLine.localScale = new Vector3((ShowAimLine ? 0.05f : 0.035f) / Mathf.Max(0.01f, transform.lossyScale.x), 0.02f, length / Mathf.Max(0.01f, transform.lossyScale.z));
        }
    }
}
