using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Coop
{
    // Crates, bodies, doors, props and what lies on the ground.
    // A crate belongs to one player as long as they look into it, so nothing can be taken twice. The host keeps the content.
    public sealed partial class CoopRaid
    {
        const int ScatteredFrom = 10000, BodyFrom = 20000, DropFrom = 100000;
        const float ThingEvery = 0.1f, AnswerWithin = 3f;

        sealed class Lying
        {
            public LootPickup Pickup;
            public ItemDefinition Item;
            public int Count;
        }

        // crate -> seat of who looks into it (host)
        readonly Dictionary<int, int> taken = new Dictionary<int, int>();
        readonly Dictionary<int, Lying> lying = new Dictionary<int, Lying>();
        readonly Dictionary<LootPickup, int> lyingNumbers = new Dictionary<LootPickup, int>();
        // gone, for somebody who comes back (host)
        readonly HashSet<int> goneItems = new HashSet<int>();
        readonly HashSet<LockedDoor> openDoors = new HashSet<LockedDoor>();
        readonly List<LockedDoor> doors = new List<LockedDoor>();
        readonly Dictionary<int, Destructible> props = new Dictionary<int, Destructible>();
        readonly Dictionary<Destructible, int> propNumbers = new Dictionary<Destructible, int>();
        readonly HashSet<int> brokenProps = new HashSet<int>();
        DestructibleScatter scatter;
        // a guest waits for the host: which crate, what then
        int asked = -1;
        float askedUntil;
        Action answered;
        Action<string> refused;
        int nextDrop;
        float nextThings;

        RaidThings CountThings()
        {
            var found = new List<Component>();
            foreach (LootContainer crate in FindObjectsByType<LootContainer>())
                if (!crate.IsCorpse)
                    found.Add(crate);
            found.AddRange(FindObjectsByType<LockedDoor>());
            foreach (Destructible prop in FindObjectsByType<Destructible>())
                if (prop.GetComponentInParent<DestructibleScatter>() == null)
                    found.Add(prop);
            foreach (LootPickup pickup in FindObjectsByType<LootPickup>())
                if (Shared(pickup))
                    found.Add(pickup);
            return new RaidThings(found);
        }

        // Quest items are for one player only.
        static bool Shared(LootPickup pickup) => pickup != null && pickup.Item != null && pickup.Item.Category != ItemCategory.Quest;

        void SettleThings()
        {
            for (int i = 0; i < things.Count; i++)
                switch (things.Of(i))
                {
                    case LockedDoor door:
                        doors.Add(door);
                        break;
                    case Destructible prop:
                        KnowProp(i, prop);
                        break;
                    case LootPickup pickup:
                        Know(i, pickup);
                        break;
                }
            scatter = FindAnyObjectByType<DestructibleScatter>();
            if (!Host)
            {
                Destructible.Elsewhere = OnPropHit;
                return;
            }
            if (scatter == null)
                return;
            int next = ScatteredFrom;
            foreach (Destructible prop in scatter.GetComponentsInChildren<Destructible>())
                KnowProp(next++, prop);
        }

        void KnowProp(int number, Destructible prop)
        {
            props[number] = prop;
            propNumbers[prop] = number;
            if (Host)
                prop.Broken += OnBroken;
        }

        Destructible PropOf(int number) => props.TryGetValue(number, out Destructible prop) && prop != null ? prop : null;

        void StopThings()
        {
            Destructible.Elsewhere = null;
            foreach (Destructible prop in props.Values)
                if (prop != null)
                    prop.Broken -= OnBroken;
        }

        void SendThings(int to)
        {
            foreach (KeyValuePair<int, Destructible> one in props)
                if (one.Key >= ScatteredFrom && one.Value != null && !one.Value.IsBroken)
                {
                    Transform root = one.Value.transform;
                    while (root.parent != scatter.transform)
                        root = root.parent;
                    Send(to, CoopKind.Prop, w.Clear().Short(one.Key).Text(root.name).Place(root.position).Angle(root.eulerAngles.y));
                }
            foreach (int number in brokenProps)
                Send(to, CoopKind.PropDown, w.Clear().Short(number));
            foreach (LockedDoor door in openDoors)
                Send(to, CoopKind.DoorOpen, w.Clear().Short(things.NumberOf(door)));
            foreach (LootContainer crate in LootContainer.Active)
                if (crate.IsOpened && KeyOf(crate) is int key && key >= 0)
                    Send(to, CoopKind.Opened, w.Clear().Int(key).Bool(!crate.HasLootLeft));
            foreach (int id in goneItems)
                Send(to, CoopKind.ItemGone, w.Clear().Int(id));
            foreach (KeyValuePair<int, Lying> one in lying)
                if (one.Key >= DropFrom && one.Value.Pickup != null)
                    SendItem(to, one.Key, one.Value.Pickup);
        }

        void TickThings()
        {
            if (asked >= 0 && Time.realtimeSinceStartup > askedUntil)
                Refuse("No answer from the host");
            if (Time.time < nextThings)
                return;
            nextThings = Time.time + ThingEvery;
            foreach (LockedDoor door in doors)
                if (door != null && !door.IsLocked && openDoors.Add(door))
                    All(CoopKind.DoorOpen, w.Clear().Short(things.NumberOf(door)));
            WatchGround();
        }

        bool HearThings(int from, CoopKind kind, CoopReader r)
        {
            switch (kind)
            {
                case CoopKind.DoorOpen:
                    if (things.Of(r.UShort()) is LockedDoor door && openDoors.Add(door))
                        door.Unlock();
                    return true;
                case CoopKind.PropHit:
                    if (Host && PropOf(r.UShort()) is Destructible hit && friends.TryGetValue(from, out CoopFriend friend))
                    {
                        float amount = r.Float();
                        Vector3 at = r.Place();
                        hit.TakeDamage(new DamageInfo(Mathf.Min(amount, 10000f), Team.Player, at, friend.gameObject, (DamageFlags)r.Byte()));
                    }
                    return true;
                case CoopKind.PropDown:
                    if (from == 0 && PropOf(r.UShort()) is Destructible broken)
                        broken.Break();
                    return true;
                case CoopKind.Prop:
                    int number = r.UShort();
                    string prefab = r.Text();
                    Vector3 stands = r.Place();
                    if (from == 0 && scatter != null && !props.ContainsKey(number) && scatter.PlaceAsTold(prefab, stands, r.Angle()) is Destructible placed)
                        KnowProp(number, placed);
                    return true;

                case CoopKind.Ask:
                    if (Host)
                        OnAsked(from, r.Int());
                    return true;
                case CoopKind.Open:
                    if (Host)
                        OnOpen(from, r.Int(), r.Float());
                    return true;
                case CoopKind.Done:
                    if (Host)
                        OnDone(from, r);
                    return true;
                case CoopKind.Grant:
                    if (from == 0)
                        OnGranted(r);
                    return true;
                case CoopKind.Refuse:
                    if (from == 0 && r.Int() == asked)
                        Refuse("A friend is looking into it");
                    return true;
                case CoopKind.Opened:
                    if (from == 0 && CrateOf(r.Int()) is LootContainer opened)
                        opened.ShowOpened(r.Bool());
                    return true;

                case CoopKind.Item:
                    HearItem(r);
                    return true;
                case CoopKind.ItemCount:
                    int which = r.Int(), left = r.Int();
                    if (lying.TryGetValue(which, out Lying some) && some.Pickup != null && left > 0)
                    {
                        some.Count = left;
                        some.Pickup.Told(left);
                    }
                    return true;
                case CoopKind.ItemGone:
                    HearGone(from, r.Int());
                    return true;
                case CoopKind.ItemUndo:
                    if (from == 0)
                        GiveBack(r);
                    return true;
            }
            return false;
        }

        // ----- props -----

        void OnBroken(Destructible prop)
        {
            int number = propNumbers[prop];
            if (brokenProps.Add(number))
                All(CoopKind.PropDown, w.Clear().Short(number));
        }

        // Guest: the host decides when something breaks. Hits that are not the player's own happen over there as well.
        bool OnPropHit(Destructible prop, DamageInfo info)
        {
            if (!propNumbers.TryGetValue(prop, out int number))
                return false;
            if (KillCredit.Killer(info) == manager.Player)
                Send(0, CoopKind.PropHit, w.Clear().Short(number).Float(info.Amount).Place(info.HitPoint).Byte((int)info.Flags));
            return true;
        }

        // ----- crates and bodies -----

        // -1: only this device has it
        int KeyOf(LootContainer crate)
        {
            if (!crate.IsCorpse)
                return things.NumberOf(crate);
            int id = crate.TryGetComponent(out RangedEnemy body) ? NumberOf(body) : CoopCatalog.None;
            return id == CoopCatalog.None ? -1 : BodyFrom + id;
        }

        LootContainer CrateOf(int key)
        {
            if (key < BodyFrom)
                return things.Of(key) as LootContainer;
            RangedEnemy body = EnemyOf(key - BodyFrom);
            return body != null ? body.GetComponent<LootContainer>() : null;
        }

        // The player wants to look into it. go: they may.
        public void Ask(LootContainer crate, Action go, Action<string> toast)
        {
            int key = settled ? KeyOf(crate) : -1;
            if (key < 0 || !CoopSession.InGroup)
            {
                go();
                return;
            }
            if (Host)
            {
                if (taken.TryGetValue(key, out int other) && other != Me)
                {
                    toast("A friend is looking into it");
                    return;
                }
                taken[key] = Me;
                go();
                return;
            }
            Wait(key, go, toast);
            Send(0, CoopKind.Ask, w.Clear().Int(key));
        }

        void Wait(int key, Action then, Action<string> otherwise)
        {
            asked = key;
            askedUntil = Time.realtimeSinceStartup + AnswerWithin;
            answered = then;
            refused = otherwise;
        }

        void Refuse(string why)
        {
            asked = -1;
            refused?.Invoke(why);
            answered = null;
            refused = null;
        }

        // Searched to the end: the host rolls what is in it.
        public void Open(LootContainer crate, float extraChance, Action done)
        {
            int key = KeyOf(crate);
            if (Host || key < 0 || !CoopSession.InGroup)
            {
                crate.Open(null, extraChance);
                if (Host && key >= 0)
                    TellOpened(key, crate, -1);
                done();
                return;
            }
            Wait(key, done, Say);
            Send(0, CoopKind.Open, w.Clear().Int(key).Float(extraChance));
        }

        // The window is closed, or the search was given up.
        public void Done(LootContainer crate)
        {
            int key = crate != null && settled ? KeyOf(crate) : -1;
            if (key < 0)
                return;
            if (Host)
            {
                taken.Remove(key);
                if (crate.IsOpened)
                    TellOpened(key, crate, -1);
                return;
            }
            bool full = crate.IsOpened && crate.Loot != null;
            w.Clear().Int(key).Bool(full);
            if (full)
                Content(crate);
            Send(0, CoopKind.Done, w);
        }

        void OnAsked(int from, int key)
        {
            LootContainer crate = CrateOf(key);
            if (crate == null || taken.TryGetValue(key, out int other) && other != from)
            {
                Send(from, CoopKind.Refuse, w.Clear().Int(key));
                return;
            }
            taken[key] = from;
            Grant(from, key, crate);
        }

        void OnOpen(int from, int key, float extraChance)
        {
            LootContainer crate = CrateOf(key);
            if (crate == null || !taken.TryGetValue(key, out int who) || who != from)
            {
                Send(from, CoopKind.Refuse, w.Clear().Int(key));
                return;
            }
            crate.Open(null, Mathf.Clamp01(extraChance));
            Grant(from, key, crate);
            TellOpened(key, crate, from);
        }

        void OnDone(int from, CoopReader r)
        {
            int key = r.Int();
            LootContainer crate = CrateOf(key);
            if (!taken.TryGetValue(key, out int who) || who != from)
                return;
            taken.Remove(key);
            if (!r.Bool() || crate == null)
                return;
            Refill(crate, Read(r));
            TellOpened(key, crate, from);
        }

        void FreeCrates(int slot)
        {
            foreach (int key in new List<int>(taken.Keys))
                if (taken[key] == slot)
                    taken.Remove(key);
        }

        void Grant(int to, int key, LootContainer crate)
        {
            bool full = crate.IsOpened;
            w.Clear().Int(key).Bool(full);
            if (full)
                Content(crate);
            Send(to, CoopKind.Grant, w);
        }

        // To everybody but the one who has just told.
        void TellOpened(int key, LootContainer crate, int except)
        {
            foreach (int slot in inside)
                if (slot != Me && slot != except)
                    Send(slot, CoopKind.Opened, w.Clear().Int(key).Bool(!crate.HasLootLeft));
        }

        void OnGranted(CoopReader r)
        {
            int key = r.Int();
            LootContainer crate = CrateOf(key);
            bool full = r.Bool();
            if (key != asked || crate == null)
            {
                // too late, the player has given up
                Send(0, CoopKind.Done, w.Clear().Int(key).Bool(false));
                return;
            }
            if (full)
            {
                List<ItemStack> content = Read(r);
                // nobody was in it since: what was found already does not have to be found again
                if (crate.Loot == null || Print(content) != Print(Stacks(crate)))
                    Refill(crate, content);
            }
            Action go = answered;
            asked = -1;
            answered = null;
            refused = null;
            go?.Invoke();
        }

        // Quest items never go over the line: what this player still has in there stays.
        static void Refill(LootContainer crate, List<ItemStack> content)
        {
            if (crate.Loot != null)
                foreach (GridInventory.Entry e in crate.Loot.Grid.Entries)
                    if (e.Item.Category == ItemCategory.Quest)
                        content.Insert(0, e.Stack);
            crate.Fill(content);
        }

        static List<ItemStack> Stacks(LootContainer crate)
        {
            var stacks = new List<ItemStack>();
            if (crate.Loot != null)
                foreach (GridInventory.Entry e in crate.Loot.Grid.Entries)
                    if (e.Item.Category != ItemCategory.Quest)
                        stacks.Add(e.Stack);
            return stacks;
        }

        static string Print(List<ItemStack> stacks)
        {
            var words = new List<string>();
            foreach (ItemStack s in stacks)
                words.Add($"{s.Item.Id} {s.Count} {s.Wear:0.000}");
            words.Sort(StringComparer.Ordinal);
            return string.Join("|", words);
        }

        void Content(LootContainer crate)
        {
            List<ItemStack> stacks = Stacks(crate);
            w.Short(stacks.Count);
            foreach (ItemStack s in stacks)
                w.Text(s.Item.Id).Int(s.Count).Float(s.Wear);
        }

        List<ItemStack> Read(CoopReader r)
        {
            var stacks = new List<ItemStack>();
            for (int n = r.UShort(); n > 0; n--)
            {
                string id = r.Text();
                int count = r.Int();
                float wear = r.Float();
                if (count > 0 && catalog.Items.TryGet(id, out ItemDefinition item))
                    stacks.Add(new ItemStack(item, count, wear));
            }
            return stacks;
        }

        // ----- on the ground -----

        void Know(int id, LootPickup pickup)
        {
            lying[id] = new Lying { Pickup = pickup, Item = pickup.Item, Count = pickup.Count };
            lyingNumbers[pickup] = id;
        }

        // What was dropped or picked up here since the last look.
        void WatchGround()
        {
            foreach (LootPickup pickup in LootPickup.Active)
                if (Shared(pickup) && !lyingNumbers.ContainsKey(pickup))
                {
                    int id = (Me + 1) * DropFrom + nextDrop++;
                    Know(id, pickup);
                    SendItem(CoopOp.Others, id, pickup);
                }
            List<int> gone = null;
            foreach (KeyValuePair<int, Lying> one in lying)
            {
                LootPickup pickup = one.Value.Pickup;
                if (pickup == null || !pickup.isActiveAndEnabled)
                    (gone ??= new List<int>()).Add(one.Key);
                else if (pickup.Count != one.Value.Count)
                {
                    one.Value.Count = pickup.Count;
                    All(CoopKind.ItemCount, w.Clear().Int(one.Key).Int(pickup.Count));
                }
            }
            if (gone == null)
                return;
            foreach (int id in gone)
            {
                Forget(id);
                All(CoopKind.ItemGone, w.Clear().Int(id));
            }
        }

        void Forget(int id)
        {
            if (lying.TryGetValue(id, out Lying one))
                lyingNumbers.Remove(one.Pickup);
            // what is gone stays known: two who grab at the same moment (host)
            if (one != null)
                lost[id] = one;
            lying.Remove(id);
            goneItems.Add(id);
        }

        readonly Dictionary<int, Lying> lost = new Dictionary<int, Lying>();

        void SendItem(int to, int id, LootPickup pickup) => Send(to, CoopKind.Item,
            w.Clear().Int(id).Text(pickup.Item.Id).Int(pickup.Count).Float(pickup.Wear).Place(pickup.transform.position));

        void HearItem(CoopReader r)
        {
            int id = r.Int();
            string item = r.Text();
            int count = r.Int();
            float wear = r.Float();
            Vector3 at = r.Place();
            if (lying.ContainsKey(id) || lost.ContainsKey(id) || count <= 0 || !catalog.Items.TryGet(item, out ItemDefinition what))
                return;
            LootPickup made = LootPickup.SpawnDropped(what, count, at, 0.5f);
            made.transform.position = at;
            made.Wear = wear;
            Know(id, made);
        }

        void HearGone(int from, int id)
        {
            if (lying.TryGetValue(id, out Lying one))
            {
                Forget(id);
                if (one.Pickup != null)
                {
                    one.Pickup.gameObject.SetActive(false);
                    Destroy(one.Pickup.gameObject);
                }
            }
            // somebody was faster: it can only be in one backpack
            else if (Host && lost.TryGetValue(id, out Lying late))
                Send(from, CoopKind.ItemUndo, w.Clear().Text(late.Item.Id).Int(late.Count));
        }

        void GiveBack(CoopReader r)
        {
            string id = r.Text();
            int count = r.Int();
            if (!catalog.Items.TryGet(id, out ItemDefinition item))
                return;
            GridInventory pack = manager.PlayerInventory.Inventory;
            foreach (GridInventory.Entry e in new List<GridInventory.Entry>(pack.Entries))
                if (count > 0 && e.Item == item)
                    count -= pack.TakeFrom(e, Mathf.Min(count, e.Count));
            Say($"A friend was faster: {item.DisplayName}");
        }
    }
}
