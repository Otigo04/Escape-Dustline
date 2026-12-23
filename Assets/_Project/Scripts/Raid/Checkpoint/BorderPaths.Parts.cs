using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using Dustline.Player;
using Dustline.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Dustline.Raid
{
    // Light one can see: additive materials and the meshes of a beam. No real lamps.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BorderLight
    {
        public static readonly Color Beam = new Color(0.92f, 0.96f, 1f), Caught = new Color(1f, 0.3f, 0.16f), Scan = new Color(0.37f, 0.88f, 1f);

        static readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => glows.Clear();

        // one shared material per color; the alpha of the color is how strong it is
        public static Material Glow(Color color)
        {
            if (glows.TryGetValue(color, out Material material) && material != null)
                return material;
            FxAssets assets = FxAssets.Load();
            if (assets == null || assets.glow == null)
                return AbilityFx.Clear(color);
            material = new Material(assets.glow) { name = "Border Light" };
            material.SetColor("_BaseColor", color);
            // a beam is seen from both sides
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            glows[color] = material;
            return material;
        }

        public static void Release()
        {
            foreach (Material m in glows.Values)
                if (m != null)
                    Object.Destroy(m);
            glows.Clear();
        }

        public static MeshRenderer Shape(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        // A tube of two rings, to be laid between them (Lay). from, to: how strong the light is at each.
        public static Mesh Tube(string name, int around, float from, float to)
        {
            var vertices = new Vector3[around * 2];
            var uv = new Vector2[around * 2];
            var colors = new Color[around * 2];
            var triangles = new int[around * 6];
            for (int i = 0; i < around; i++)
            {
                // the soft dot of the material at its middle: an even color
                uv[i * 2] = uv[i * 2 + 1] = new Vector2(0.5f, 0.5f);
                colors[i * 2] = new Color(1f, 1f, 1f, from);
                colors[i * 2 + 1] = new Color(1f, 1f, 1f, to);
                int n = (i + 1) % around * 2, t = i * 6;
                triangles[t] = i * 2; triangles[t + 1] = i * 2 + 1; triangles[t + 2] = n + 1;
                triangles[t + 3] = i * 2; triangles[t + 4] = n + 1; triangles[t + 5] = n;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, colors = colors, triangles = triangles };
            mesh.MarkDynamic();
            return mesh;
        }

        // Both rings lie flat.
        public static void Lay(Mesh tube, Vector3[] buffer, Vector3 from, float fromRadius, Vector3 to, float toRadius)
        {
            int around = buffer.Length / 2;
            for (int i = 0; i < around; i++)
            {
                float a = i * Mathf.PI * 2f / around;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                buffer[i * 2] = from + out_ * fromRadius;
                buffer[i * 2 + 1] = to + out_ * toRadius;
            }
            tube.vertices = buffer;
            tube.RecalculateBounds();
        }
    }

    // The sounds of the border. Until a recording is there, an older sound takes its place.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BorderSounds
    {
        public const string Siren = "border_siren", AllClear = "border_all_clear", GateFall = "border_gate_fall", GateHit = "border_gate_hit", GateRise = "border_gate_rise";
        public const string Spotted = "spotlight_on_you", LampBreak = "spotlight_break", TurretWake = "wall_turret_wake", TurretAim = "wall_turret_aim";
        public const string GunMount = "wall_gun_mount", GunHot = "wall_gun_overheat", MineClick = "mine_click", BeltRun = "luggage_belt", Scan = "xray_scan";
        public const string Raft = "rope_raft", RaftLands = "rope_raft_dock", Line = "escape_line", LineEnd = "escape_line_end", Stamp = "visa_stamp", Switch = "control_switch";

        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { Siren, "storm_siren" }, { AllClear, "power_down" }, { GateFall, "gate_roll" }, { GateHit, "press_slam" }, { GateRise, "gate_roll" },
            { Spotted, "electric_crackle" }, { LampBreak, "impact_glass" }, { TurretWake, "turntable_turn" }, { TurretAim, "press_lever" },
            { GunMount, "reload_bolt" }, { GunHot, "steam_burst" }, { MineClick, "trap_snap" }, { BeltRun, "wagon_roll" }, { Scan, "electric_zap" },
            { Raft, "ropeway_run" }, { RaftLands, "ropeway_dock" }, { Line, "ropeway_run" }, { LineEnd, "ropeway_dock" }, { Stamp, "press_slam" }, { Switch, "crusher_lever" }
        };

        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            Audio.AudioService service = Audio.AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Audio.Sfx.Play(Pick(id), at, volume, pitch);

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f) => Audio.Sfx.PlayFlat(Pick(id), volume, pitch);
    }

    // The bar over the head of the player that fills up while a searchlight has him.
    public sealed class SeenBar
    {
        const float Width = 1.7f, High = 0.24f, Over = 1.75f;
        static readonly Color Pale = new Color(1f, 0.93f, 0.55f), Hot = new Color(1f, 0.25f, 0.14f);

        readonly GameObject root;
        readonly RectTransform fill;
        readonly Image color;

        public SeenBar(Transform parent)
        {
            root = new GameObject("Seen Bar");
            root.transform.SetParent(parent, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5;
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(100f, 100f * High / Width);
            rect.localScale = Vector3.one * (Width / 100f);
            Bar("Back", new Color(0f, 0f, 0f, 0.75f), 0f);
            color = Bar("Fill", Pale, 2f);
            fill = color.rectTransform;
            root.SetActive(false);
        }

        Image Bar(string name, Color tint, float inset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var image = go.AddComponent<Image>();
            image.color = tint;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return image;
        }

        public void Show(Vector3 body, float share)
        {
            bool on = share > 0.01f;
            if (root.activeSelf != on)
                root.SetActive(on);
            Camera cam = Camera.main;
            if (!on || cam == null)
                return;
            root.transform.SetPositionAndRotation(body + Vector3.up * Over, cam.transform.rotation);
            fill.anchorMax = new Vector2(share, 1f);
            color.color = Color.Lerp(Pale, Hot, share);
        }
    }

    // Weapons that are bolted to the wall. Made from the bullet of the player's own weapon.
    public static class BorderWeapons
    {
        // Numbers of a runtime weapon; whatever a special weapon has besides a plain bullet is taken out.
        static string Numbers(string name, float damage, float interval, float range, float speed, float spread) => "{\"displayName\":\"" + name +
            "\",\"weaponClass\":2,\"damage\":" + N(damage) + ",\"fireInterval\":" + N(interval) + ",\"range\":" + N(range) + ",\"projectileSpeed\":" + N(speed) + ",\"spreadDegrees\":" + N(spread) +
            ",\"ammoType\":0,\"magazineSize\":100,\"pellets\":1,\"beamColor\":{\"r\":0,\"g\":0,\"b\":0,\"a\":0},\"burstCount\":1,\"pierce\":0,\"burnDamage\":0,\"burnSeconds\":0," +
            "\"chainTargets\":0,\"chainRange\":0,\"chainFactor\":0,\"blastRadius\":0,\"noiseScale\":1}";

        static string N(float value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // A weapon with this bullet, or (bullet null) one that only flashes, bangs and kicks. The caller destroys it.
        public static WeaponDefinition Make(WeaponDefinition bullet, string name, float damage, float interval, float range, float speed, float spread)
        {
            WeaponDefinition made = bullet != null ? Object.Instantiate(bullet) : ScriptableObject.CreateInstance<WeaponDefinition>();
            JsonUtility.FromJsonOverwrite(Numbers(name, damage, interval, range, speed, spread), made);
            made.name = name;
            return made;
        }

        // Any weapon that has a bullet: the player's own, else the first of the catalog.
        public static WeaponDefinition WithBullet(Health player)
        {
            if (player != null && player.TryGetComponent(out PlayerWeapon weapon) && weapon.Weapon != null && weapon.Weapon.ProjectilePrefab != null)
                return weapon.Weapon;
            var items = Resources.Load<Loot.ItemCatalog>("ItemCatalog");
            if (items != null)
                foreach (Loot.ItemDefinition item in items.Items)
                    if (item != null && item.Weapon != null && item.Weapon.ProjectilePrefab != null)
                        return item.Weapon;
            return null;
        }
    }

    // Something of the border one can shoot at although it is not on one's own level: a lamp or a gun on the wall, a mine.
    public interface IBorderTarget
    {
        bool CanBeShot { get; }
        // Lies on the ground: hit only when the aim really points at it.
        bool OnGround { get; }
        Vector3 Aim { get; }
        Transform Root { get; }
    }

    // The weapon shoots level, so lamps, guns and mines are out of its reach, and from the escape line everybody is. When
    // the aim points at one of them in plain view, and at no enemy before it, the same shot goes there as well.
    public sealed class BorderShots
    {
        // how far beside the aim it may be (degrees)
        const float Cone = 9f, MineCone = 4.5f, BodyCone = 12f;
        // no weapon is too short for the lamps, or nobody could put them out
        const float LeastRange = 27f;
        // an enemy this much nearer than the mine is meant himself
        const float BeforeMine = 2.5f;
        // nobody blows himself up by shooting at somebody
        const float MineFrom = 4.6f;

        readonly List<IBorderTarget> targets = new List<IBorderTarget>();
        Health player;
        PlayerWeapon weapon;

        // hangs on the escape line: enemies on any other level can be hit too
        public bool Hanging { get; set; }
        // sits at a gun of the wall, which has its own bullets
        public bool Off { get; set; }

        public void Add(IBorderTarget target) => targets.Add(target);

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

        void Fired()
        {
            WeaponDefinition gun = weapon != null ? weapon.Weapon : null;
            if (Off || gun == null || gun.ProjectilePrefab == null || player == null || player.IsDead)
                return;
            Vector3 aim = weapon.AimDirection;
            aim.y = 0f;
            aim.Normalize();
            Vector3 muzzle = player.transform.position + Vector3.up * 0.3f + aim * 0.6f;
            float range = gun.Range * GearEffects.WeaponRange;
            if (!Pick(aim, muzzle, range, out Vector3 at))
                return;
            float scale = GearEffects.Damage * (Save.GameSession.Current != null ? Save.GameSession.Current.Tree.DamageMultiplier : 1f);
            Vector3 way = (at - muzzle).normalized;
            float reach = Mathf.Max(1f, (at - muzzle).magnitude * 1.1f / gun.Range);
            for (int i = 0; i < gun.Pellets; i++)
                Projectile.Spawn(gun, player.Team, muzzle, Quaternion.AngleAxis(Random.Range(-0.5f, 0.5f) * Mathf.Min(6f, gun.SpreadDegrees), Vector3.up) * way, player.gameObject, scale, rangeScale: reach);
        }

        bool Pick(Vector3 aim, Vector3 muzzle, float range, out Vector3 at)
        {
            at = default;
            float feet = QuarryModels.Feet(player);
            // the nearest enemy in the aim
            float enemyAt = float.MaxValue;
            Health below = null;
            float belowAt = range;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team == player.Team || !Before(aim, muzzle, body.transform.position, BodyCone, out float far) || far > range)
                    continue;
                if (Storeys.SameFeet(player.transform, body.transform))
                {
                    if (far < enemyAt && InView(muzzle, body.transform.position, body.transform))
                        enemyAt = far;
                }
                else if (Hanging && far < belowAt && InView(muzzle, body.transform.position, body.transform))
                {
                    belowAt = far;
                    below = body;
                }
            }
            if (below != null && enemyAt == float.MaxValue)
            {
                at = below.transform.position;
                return true;
            }

            bool found = false;
            float best = float.MaxValue;
            foreach (IBorderTarget target in targets)
            {
                if (!target.CanBeShot)
                    continue;
                Vector3 aimed = target.Aim;
                bool ground = target.OnGround;
                if (!Before(aim, muzzle, aimed, ground ? MineCone : Cone, out float far) || far >= best)
                    continue;
                if (ground ? !Hanging && !Storeys.Same(feet, aimed.y) || far > range || far < MineFrom || enemyAt < far - BeforeMine
                    : Storeys.Same(feet + 1f, aimed.y) || far > Mathf.Max(range, LeastRange) || enemyAt < float.MaxValue)
                    continue;
                if (!InView(muzzle, aimed, target.Root))
                    continue;
                best = far;
                at = aimed;
                found = true;
            }
            return found;
        }

        static bool Before(Vector3 aim, Vector3 muzzle, Vector3 at, float cone, out float far)
        {
            Vector3 flat = at - muzzle;
            flat.y = 0f;
            far = flat.magnitude;
            return far > 0.5f && Vector3.Angle(aim, flat) <= cone;
        }

        public static bool InView(Vector3 from, Vector3 at, Transform root) =>
            !Physics.Linecast(from, at, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(root) || (hit.point - at).sqrMagnitude < 0.09f;
    }
}
