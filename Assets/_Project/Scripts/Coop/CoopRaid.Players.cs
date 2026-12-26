using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.World;
using UnityEngine;

namespace Dustline.Coop
{
    // Who is there, where they walk, what they shoot, and what happens when somebody goes down.
    public sealed partial class CoopRaid
    {
        // on the ground: this long, this near, this long to help, back with this much
        public const float DownSeconds = 30f, HelpWithin = 1.9f, HelpSeconds = 4f, HelpShare = 0.3f;
        const float SafeAfterHelp = 2f;

        [Serializable]
        sealed class LookOut
        {
            public string name = "";
            public float health = 100f;
            public Appearance look = new Appearance();
            public List<SavedEquip> gear = new List<SavedEquip>();
        }

        readonly Dictionary<int, CoopFriend> friends = new Dictionary<int, CoopFriend>();
        // through with this raid, one way or the other
        readonly HashSet<int> outside = new HashSet<int>();
        PlayerWeapon weapon;
        PlayerController walker;
        DodgeAbility dodge;
        float downUntil, helped;
        bool lookChanged;

        public IReadOnlyDictionary<int, CoopFriend> Friends => friends;
        public int FriendsInside => friends.Count;
        public bool IsDown { get; private set; }
        public float DownLeft => IsDown ? Mathf.Max(0f, downUntil - Time.time) : 0f;
        // whom the player helps up right now, and how far that is
        public CoopFriend Helping { get; private set; }
        public float HelpProgress => helped / HelpSeconds;

        void StartPlayers()
        {
            Health me = manager.Player;
            weapon = me.GetComponent<PlayerWeapon>();
            walker = me.GetComponent<PlayerController>();
            dodge = me.GetComponent<DodgeAbility>();
            weapon.Shot += OnShot;
            Grenade.Thrown += OnThrown;
            manager.Gear.Changed += OnGear;
        }

        void StopPlayers()
        {
            if (weapon != null)
                weapon.Shot -= OnShot;
            Grenade.Thrown -= OnThrown;
            if (manager != null)
                manager.Gear.Changed -= OnGear;
        }

        void OnGear() => lookChanged = true;

        void SendLook(int to)
        {
            GameState state = GameSession.Current;
            var look = new LookOut { name = state.Profile.Name, health = manager.Player.Max, look = state.Wardrobe.Look };
            foreach (KeyValuePair<EquipSlot, ItemDefinition> piece in manager.Gear.All)
                if (piece.Value != null)
                    look.gear.Add(new SavedEquip { slot = piece.Key.ToString(), itemId = piece.Value.Id, wear = manager.Gear.WearOf(piece.Key) });
            Send(to, CoopKind.Look, w.Clear().Text(JsonUtility.ToJson(look)));
        }

        CoopFriend FriendOf(int slot)
        {
            if (friends.TryGetValue(slot, out CoopFriend friend))
                return friend;
            if (outside.Contains(slot))
                return null;
            try
            {
                friend = CoopFriend.Create(slot, manager.Player, manager.Player.transform.position, TimingOf(slot));
            }
            catch (Exception e)
            {
                // once, not again with every message
                outside.Add(slot);
                Debug.LogException(e);
                return null;
            }
            friend.Name = CoopSession.Roster?.Seat(slot)?.Shown ?? "";
            // their own device decides what hurts them; the host tells about what only happens here
            friend.Body.Elsewhere = info => OnFriendHurt(friend, info);
            friends[slot] = friend;
            manager.Players.Add(friend.Player);
            return friend;
        }

        // Out of the raid, or the line is gone for good.
        void Gone(int slot)
        {
            outside.Add(slot);
            inside.Remove(slot);
            if (!friends.TryGetValue(slot, out CoopFriend friend))
                return;
            friends.Remove(slot);
            manager.Players.Remove(friend.Player);
            FreeCrates(slot);
            if (friend != null)
                Destroy(friend.gameObject);
        }

        void TickPlayers()
        {
            Health me = manager.Player;
            if (me == null || manager.State != RaidState.Running)
                return;
            if (lookChanged)
            {
                lookChanged = false;
                SendLook(CoopOp.Others);
            }
            Help(me);
            if (IsDown && (Time.time >= downUntil || !AnybodyUp()))
                BleedOut();
        }

        // Right before the line sends, so the place is not old already when it leaves.
        void TellPlace()
        {
            Health me = manager.Player;
            if (!settled || me == null || manager.State != RaidState.Running)
                return;
            CoopFriend.Doing now = 0;
            if (weapon.IsAiming)
                now |= CoopFriend.Doing.Aims;
            if (dodge.IsDodging)
                now |= CoopFriend.Doing.Dodges;
            if (weapon.IsReloading)
                now |= CoopFriend.Doing.Reloads;
            if (IsDown)
                now |= CoopFriend.Doing.Down;
            if (me.TryGetComponent(out Characters.PlayerAvatar avatar) && avatar.Visual != null && avatar.Visual.IsSearching)
                now |= CoopFriend.Doing.Searches;
            All(CoopKind.Player, w.Clear().Place(me.transform.position).Angle(me.transform.eulerAngles.y).Byte((int)now).Share(me.Fraction)
                .Short(CoopTiming.Stamp(Time.unscaledTime)));
        }

        bool HearPlayers(int from, CoopKind kind, CoopReader r)
        {
            switch (kind)
            {
                case CoopKind.Look:
                    var look = JsonUtility.FromJson<LookOut>(r.Text());
                    CoopFriend dressed = FriendOf(from);
                    if (dressed == null || look == null)
                        return true;
                    foreach (EquipSlot slot in Enum.GetValues(typeof(EquipSlot)))
                        if (slot != EquipSlot.None)
                            dressed.Gear.Set(slot, null);
                    foreach (SavedEquip piece in look.gear)
                        if (Enum.TryParse(piece.slot, out EquipSlot slot) && catalog.Items.TryGet(piece.itemId, out ItemDefinition item))
                            dressed.Gear.Set(slot, item, piece.wear);
                    if (!Mathf.Approximately(dressed.Body.Max, look.health) && !dressed.Body.IsDead)
                        dressed.Body.Configure(Team.Player, Mathf.Clamp(look.health, 1f, 10000f));
                    dressed.Look(look.look);
                    return true;

                case CoopKind.Player:
                    CoopFriend walks = FriendOf(from);
                    if (walks == null)
                        return true;
                    Vector3 place = r.Place();
                    float yaw = r.Angle();
                    var doing = (CoopFriend.Doing)r.Byte();
                    float health = r.Share();
                    walks.Path.Put(Moment(from, r), place, yaw);
                    walks.Told(doing, health);
                    return true;

                case CoopKind.Shot:
                    CoopFriend shoots = FriendOf(from);
                    WeaponDefinition gun = catalog.Weapon(r.UShort());
                    Vector3 muzzle = r.Place(), way = r.Unit();
                    float scatter = r.Float();
                    var round = (AmmoTier)r.Byte();
                    float noise = r.Float();
                    if (shoots != null && gun != null)
                        ShowShot(shoots, gun, muzzle, way, scatter, round, noise);
                    return true;

                case CoopKind.Throw:
                    HearThrow(from, r);
                    return true;

                case CoopKind.Raise:
                    if (IsDown)
                        StandUp(from);
                    return true;

                case CoopKind.Hurt:
                    float amount = r.Float();
                    Vector3 at = r.Place();
                    // only the host tells about traps and blows
                    if (from == 0 && amount > 0f && manager.Player != null)
                        manager.Player.TakeDamage(new DamageInfo(Mathf.Min(amount, 10000f), Team.Enemy, at));
                    return true;

                case CoopKind.Out:
                    bool made = r.Bool();
                    if (friends.TryGetValue(from, out CoopFriend leaves))
                        Say(made ? $"{leaves.Name} got out" : $"{leaves.Name} is dead");
                    Gone(from);
                    return true;
            }
            return false;
        }

        // ----- shots and grenades -----

        void OnShot(Vector3 origin, Vector3 aimed, float scatter, AmmoTier round, float noise) => All(CoopKind.Shot,
            w.Clear().Short(catalog.Of(weapon.Weapon)).Place(origin).Unit(aimed).Float(scatter).Byte((int)round).Float(noise));

        // Without damage: whether it hits is decided where it was fired.
        static void ShowShot(CoopFriend friend, WeaponDefinition gun, Vector3 origin, Vector3 aimed, float scatter, AmmoTier round, float noise)
        {
            for (int i = 0; i < Mathf.Min(gun.Pellets, 20); i++)
            {
                float turn = UnityEngine.Random.Range(-scatter, scatter) * 0.5f;
                Projectile.Spawn(gun, Team.Player, origin, Quaternion.AngleAxis(turn, Vector3.up) * aimed, friend.gameObject, 0f, round: round);
            }
            CombatFx.Muzzle(origin, aimed, Team.Player, gun, friend.Gear.Suppression > 0f);
            friend.Visual.Recoil();
            // the squads of the host hear it
            if (Host)
                NoiseBus.Emit(friend.transform.position, noise);
        }

        void OnThrown(GrenadeDefinition grenade, Team team, Vector3 from, Vector3 to, GameObject source, Faction faction)
        {
            if (team == Team.Enemy && !Host)
                return;
            int enemy = source != null && source.TryGetComponent(out Enemies.RangedEnemy thrower) ? NumberOf(thrower) : CoopCatalog.None;
            All(CoopKind.Throw, w.Clear().Short(catalog.Of(grenade)).Bool(team == Team.Enemy).Place(from).Place(to).Byte((int)faction).Short(enemy));
        }

        void HearThrow(int from, CoopReader r)
        {
            GrenadeDefinition grenade = catalog.Grenade(r.UShort());
            bool enemy = r.Bool();
            Vector3 hand = r.Place(), to = r.Place();
            var faction = (Faction)r.Byte();
            int thrower = r.UShort();
            if (grenade == null || enemy && from != 0)
                return;
            GameObject source = enemy ? EnemyOf(thrower)?.gameObject : friends.TryGetValue(from, out CoopFriend friend) ? friend.gameObject : null;
            Grenade.ThrowAsTold(grenade, enemy ? Team.Enemy : Team.Player, hand, to, source, faction);
            Audio.Sfx.GrenadeThrow(hand);
        }

        // Bullets, grenades, barrels and vests go off on every device. What is left happens on the host only.
        void OnFriendHurt(CoopFriend friend, DamageInfo info)
        {
            if (!Host || info.Has(DamageFlags.Shown) || info.Source != null && info.Source.TryGetComponent(out IKillCreditRelay _))
                return;
            Send(friend.Slot, CoopKind.Hurt, w.Clear().Float(info.Amount).Place(info.HitPoint));
        }

        // ----- on the ground -----

        bool AnybodyUp()
        {
            foreach (CoopFriend friend in friends.Values)
                if (friend != null && !friend.Down)
                    return true;
            return false;
        }

        // Asked when the health of the player is gone. False: that was it.
        internal bool GoesDown()
        {
            if (!Running || IsDown || !AnybodyUp())
                return false;
            IsDown = true;
            downUntil = Time.time + DownSeconds;
            Freeze(true);
            return true;
        }

        public void GiveUp()
        {
            if (IsDown)
                BleedOut();
        }

        void BleedOut()
        {
            IsDown = false;
            manager.EndRaid(RaidState.Died);
        }

        void StandUp(int helper)
        {
            IsDown = false;
            Health me = manager.Player;
            me.Rise(HelpShare);
            Freeze(false);
            if (me.TryGetComponent(out InvulnerabilityFlag flag))
                flag.Grant(SafeAfterHelp);
            if (friends.TryGetValue(helper, out CoopFriend friend))
                Say($"{friend.Name} helped you up");
        }

        // Who stands next to the player on the ground, null for nobody.
        public CoopFriend Helper()
        {
            foreach (CoopFriend friend in friends.Values)
                if (friend != null && !friend.Down && Storeys.SameFeet(manager.Player.transform, friend.transform) && Beside(friend, manager.Player))
                    return friend;
            return null;
        }

        static bool Beside(CoopFriend friend, Health me)
        {
            Vector3 way = friend.transform.position - me.transform.position;
            way.y = 0f;
            return way.sqrMagnitude <= HelpWithin * HelpWithin;
        }

        // Whoever stands still next to a friend on the ground helps them up.
        void Help(Health me)
        {
            CoopFriend near = null;
            if (!me.IsDead && !weapon.IsAiming && !dodge.IsDodging && walker.MoveDirection.sqrMagnitude < 0.01f)
                foreach (CoopFriend friend in friends.Values)
                {
                    if (friend == null || !friend.Down || !Storeys.SameFeet(me.transform, friend.transform))
                        continue;
                    if (Beside(friend, me))
                        near = friend;
                }
            if (near != Helping)
                helped = 0f;
            Helping = near;
            if (near == null)
                return;
            helped += Time.deltaTime;
            if (helped < HelpSeconds)
                return;
            helped = 0f;
            Send(near.Slot, CoopKind.Raise);
        }
    }
}
