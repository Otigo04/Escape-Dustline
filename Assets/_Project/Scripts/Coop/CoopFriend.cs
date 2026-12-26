using Dustline.Characters;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Coop
{
    // The body of a friend in the raid: it walks, aims and falls as their device says. Enemies see it as a player.
    public sealed class CoopFriend : MonoBehaviour
    {
        [System.Flags]
        public enum Doing
        {
            Aims = 1,
            Dodges = 2,
            Reloads = 4,
            Down = 8,
            Searches = 16
        }

        const float RunSpeed = 4f, DodgeSeconds = 0.6f, ReloadSeconds = 2f;

        public int Slot { get; private set; }
        public string Name { get; set; } = "";
        public Health Body { get; private set; }
        public RaidPlayer Player { get; private set; }
        // a message every 50 ms, a bit more when the frames are long
        public CoopPath Path { get; } = new CoopPath(0.07f);
        public CharacterVisual Visual { get; private set; }
        public Equipment Gear { get; } = new Equipment();
        public Doing Now { get; private set; }
        public bool Down => (Now & Doing.Down) != 0;
        // seconds until nobody can help any more, only known to them; here it runs along
        public float DownSince { get; private set; }

        CoopTiming timing;
        float dodged = float.NegativeInfinity, reloads = float.NegativeInfinity;

        public static CoopFriend Create(int slot, Health like, Vector3 at, CoopTiming timing)
        {
            GameObject model = like.GetComponent<PlayerAvatar>().Model;
            if (model == null)
                throw new System.InvalidOperationException("no model for a friend");
            var go = new GameObject("Friend " + slot);
            // everything is in place before anything wakes up
            go.SetActive(false);
            go.layer = like.gameObject.layer;
            go.transform.position = at;
            go.transform.localScale = like.transform.localScale;

            var from = like.GetComponent<CharacterController>();
            var body = go.AddComponent<CharacterController>();
            body.height = from.height;
            body.radius = from.radius;
            body.center = from.center;
            body.skinWidth = from.skinWidth;

            var friend = go.AddComponent<CoopFriend>();
            friend.Slot = slot;
            friend.timing = timing;
            friend.Body = go.AddComponent<Health>();
            friend.Body.Configure(Team.Player, like.Max);
            friend.Player = new RaidPlayer(friend.Body, null, () => friend.Gear, () => new GridInventory(1, 1));
            go.SetActive(true);
            // friends slip past each other, nobody stands in a doorway for good
            Physics.IgnoreCollision(from, body);
            friend.Visual = CharacterVisual.Create(model, go.transform);
            friend.Body.Damaged += friend.OnDamaged;
            return friend;
        }

        void OnDamaged(Health body, DamageInfo info) => Visual.Flinch();

        public void Look(Appearance look)
        {
            ItemDefinition item = Gear.WeaponItem;
            Visual.SetWeapon(item != null ? item.WorldModel : null, GearLooks.TwoHanded(item), null, GearLooks.MuzzleModel(Gear));
            Visual.SetGear(Gear);
            Visual.Apply(look, Resources.Load<CosmeticCatalog>("CosmeticCatalog"));
        }

        public void Told(Doing now, float health)
        {
            Doing before = Now;
            Now = now;
            bool Begins(Doing what) => (now & what) != 0 && (before & what) == 0;
            if (Begins(Doing.Dodges))
                dodged = Time.time;
            if (Begins(Doing.Reloads))
                reloads = Time.time;
            Visual.SetSearching((now & Doing.Searches) != 0);
            if (Begins(Doing.Down))
            {
                DownSince = Time.time;
                Body.Fall(default);
            }
            else if (!Down && Body.IsDead)
                Body.Rise(health);
            else if (!Down)
                Body.Show(health);
        }

        void Update()
        {
            timing.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
            Path.Tick(timing.Shown, Time.unscaledDeltaTime);
            if (Path.Known)
                transform.SetPositionAndRotation(Path.Place, Quaternion.Euler(0f, Path.Yaw, 0f));

            Vector3 v = Path.Velocity;
            v.y = 0f;
            Visual.SetDead(Body.IsDead);
            float roll = (Time.time - dodged) / DodgeSeconds, reload = (Time.time - reloads) / ReloadSeconds;
            Visual.SetDodgeProgress(roll < 1f ? roll : -1f);
            Visual.SetReloadProgress((Now & Doing.Reloads) != 0 ? Mathf.Clamp01(reload) : -1f);
            Visual.Tick(Time.deltaTime, Mathf.Clamp01(v.magnitude / RunSpeed), (Now & Doing.Aims) != 0, Gear.WeaponItem != null);
        }
    }
}
