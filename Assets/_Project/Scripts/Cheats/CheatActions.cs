using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Combat;
using Dustline.Economy;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Raid;
using Dustline.Save;
using Dustline.Trading;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Cheats
{
    // What the buttons of the cheat menu do. Every method returns a short line for the menu's status bar.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheatActions
    {
        static readonly List<RangedEnemy> hunters = new List<RangedEnemy>();

        // ----- Player -----

        public static Health Player
        {
            get
            {
                if (RaidManager.Instance != null && RaidManager.Instance.Player != null)
                    return RaidManager.Instance.Player;
                PlayerController controller = Object.FindAnyObjectByType<PlayerController>();
                return controller != null ? controller.GetComponent<Health>() : null;
            }
        }

        public static bool InRaid => RaidManager.Instance != null && RaidManager.Instance.State == RaidState.Running;

        public static void EnsureGodComponent()
        {
            Health player = Player;
            if (player != null && !player.TryGetComponent(out CheatGodMode _))
                player.gameObject.AddComponent<CheatGodMode>();
        }

        public static string Heal()
        {
            Health player = Player;
            if (player == null)
                return "No player here.";
            player.Heal(player.Max);
            return "Healed.";
        }

        // Gives one stack of rounds for the weapon in hand if there are none, so infinite ammo has something to load.
        public static void EnsureAmmo()
        {
            Health player = Player;
            if (player == null || !player.TryGetComponent(out PlayerWeapon weapon) || weapon.Weapon == null)
                return;
            if (!weapon.UsesAmmo || weapon.Magazine > 0 || weapon.Reserve > 0)
                return;

            ItemDefinition ammo = LoadoutPresets.PickAmmo(Items, weapon.Weapon.AmmoType, AmmoTier.Plain);
            if (ammo != null && player.TryGetComponent(out PlayerInventory inventory))
                inventory.Inventory.Add(ammo, ammo.MaxStack);
            weapon.Reload();
        }

        public static void EnsureGrenade()
        {
            Health player = Player;
            if (player == null || !player.TryGetComponent(out PlayerWeapon weapon) || weapon.GrenadeCount > 0)
                return;
            if (Items != null && Items.TryGet("frag_grenade", out ItemDefinition frag) && player.TryGetComponent(out PlayerInventory inventory))
                inventory.Inventory.Add(frag, 1);
        }

        // ----- Items -----

        static ItemCatalog items;
        public static ItemCatalog Items => items != null ? items : items = Resources.Load<ItemCatalog>("ItemCatalog");

        // In a raid into the backpack, in the camp into storage.
        public static string Give(ItemDefinition item, int amount)
        {
            if (item == null)
                return "Pick an item first.";

            GridInventory target = Target(out string where);
            if (target == null)
                return "No game state yet.";

            int wanted = CheatGive.Clamp(item, amount);
            // in the camp the bought cases fill up first, like loot from a raid
            GameState state = GameSession.Current;
            int given = state != null && target == state.Storage
                ? wanted - state.StoreItem(item, wanted)
                : CheatGive.GiveInto(target, item, amount);
            return given < wanted
                ? $"+{given} {item.DisplayName} ({where} full, {wanted - given} did not fit)"
                : $"+{given} {item.DisplayName} into {where}";
        }

        // Puts the piece on right away. The old piece goes into the backpack (raid) or storage (camp).
        public static string Equip(ItemDefinition item)
        {
            if (item == null || !item.IsEquipment)
                return "Only weapons, armor and backpacks can be worn.";

            if (InRaid)
            {
                RaidManager raid = RaidManager.Instance;
                GridInventory pack = raid.PlayerInventory.Inventory;
                var spare = new GridInventory(12, 12);
                GridInventory.Entry entry = null;
                if (pack.Add(item, 1) == 0)
                    entry = FindLast(pack, item);
                if (entry == null)
                {
                    spare.Add(item, 1);
                    entry = FindLast(spare, item);
                }

                RaidGearResult result = raid.EquipGear(entry, spare);
                if (result == RaidGearResult.Ok && item.EquipSlot == EquipSlot.Weapon)
                    EnsureAmmo();
                return result == RaidGearResult.Ok ? $"Wearing {item.DisplayName}." : $"Could not equip: {result}.";
            }

            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";
            state.Storage.Add(item, 1);
            EquipResult equipped = state.Equipment.Equip(item, state.Storage);
            return equipped == EquipResult.Ok ? $"Wearing {item.DisplayName}." : Equipment.Describe(equipped);
        }

        static GridInventory.Entry FindLast(GridInventory grid, ItemDefinition item)
        {
            GridInventory.Entry found = null;
            foreach (GridInventory.Entry e in grid.Entries)
                if (e.Item == item)
                    found = e;
            return found;
        }

        static GridInventory Target(out string where)
        {
            if (InRaid && RaidManager.Instance.PlayerInventory != null)
            {
                where = "backpack";
                return RaidManager.Instance.PlayerInventory.Inventory;
            }

            where = "storage";
            return GameSession.Current?.Storage;
        }

        // ----- Progress -----

        public static string SetCurrency(Currency currency, int value)
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";

            value = Mathf.Clamp(value, 0, 99_999_999);
            int now = state.Wallet.Get(currency);
            if (value > now)
                state.Wallet.Add(currency, value - now);
            else
                state.Wallet.TrySpend(currency, now - value);
            return $"{currency}: {state.Wallet.Get(currency)}";
        }

        // Drops a test letter into the mailbox, the way a game master would send one later.
        // kind: "gift" (coins and crystals), "item" (a stack of the first catalog item), "news" (announcement, no gift),
        // "expiring" (a gift that is gone after two minutes).
        public static string SendMail(string kind)
        {
            if (GameSession.Current == null)
                return "No game state yet.";

            long now = Mail.GameMail.UnixSeconds(System.DateTime.UtcNow);
            var letter = new Mail.MailMessage
            {
                id = $"CHEAT-{kind}-{System.Guid.NewGuid():N}",
                from = "Game Master",
                subject = "Test letter",
                body = "A letter from the cheat menu.",
            };
            switch (kind)
            {
                case "gift":
                    letter.subject = "A gift from the camp";
                    letter.body = "Thank you for playing. Here is something for your next raid.";
                    letter.attachments.Add(new Pass.PassReward { kind = "COINS", id = "", count = 500 });
                    letter.attachments.Add(new Pass.PassReward { kind = "CRYSTALS", id = "", count = 25 });
                    break;
                case "item":
                    ItemDefinition first = null;
                    var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
                    if (catalog != null)
                        foreach (ItemDefinition item in catalog.Items)
                            if (item != null && item.Category != ItemCategory.Quest)
                            {
                                first = item;
                                break;
                            }
                    if (first == null)
                        return "No items in the catalog.";
                    letter.subject = "Supplies";
                    letter.body = $"The traders put together a package for you: {first.DisplayName}.";
                    letter.attachments.Add(new Pass.PassReward { kind = "ITEM", id = first.Id, count = 3 });
                    break;
                case "news":
                    letter.from = "Dustline Team";
                    letter.subject = "Server maintenance tonight";
                    letter.body = "The camp will be quiet for an hour tonight while we fix the radio mast. Nothing you own is lost.";
                    letter.announcement = true;
                    break;
                case "expiring":
                    letter.subject = "Quick, before it's gone";
                    letter.body = "This gift disappears in two minutes.";
                    letter.expiresUtc = now + 120;
                    letter.attachments.Add(new Pass.PassReward { kind = "CRYSTALS", id = "", count = 5 });
                    break;
            }
            return Mail.GameMail.Send(letter) ? $"Letter sent: {letter.subject}" : "The letter was not delivered.";
        }

        public static string AddXp(int amount)
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";
            state.Profile.AddXp(Mathf.Max(0, amount));
            return $"Level {state.Profile.Level}, {state.Profile.Xp} / {state.Profile.XpToNext} XP";
        }

        public static string SetLevel(int level)
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";
            int need = CheatGive.XpToReach(state.Profile, level);
            if (need > 0)
                state.Profile.AddXp(need);
            return need > 0 ? $"Level {state.Profile.Level}." : $"Already level {state.Profile.Level} (levels only go up).";
        }

        // The equipped weapon gets the kills its next mastery level needs.
        public static string RaiseMastery()
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";
            ItemDefinition weapon = state.Equipment.WeaponItem;
            if (weapon == null)
                return "No weapon equipped.";
            int kills = Mastery.WeaponMastery.Kills(state, weapon);
            int level = Mastery.WeaponMastery.AddKills(state, weapon, Mastery.WeaponMastery.NextAt(kills) - kills);
            return level > 0 ? $"{weapon.DisplayName}: mastery {level}." : $"{weapon.DisplayName} is mastered already.";
        }

        // Every trader at the top rank, every camp building at level 10.
        public static string UnlockAll()
        {
            GameState state = GameSession.Current;
            if (state == null)
                return "No game state yet.";

            int traders = 0;
            var config = Resources.Load<Dustline.Hub.HubConfig>("HubConfig");
            foreach (Dealer dealer in Dealers.All)
            {
                TraderStock stock = config != null ? config.StockFor(dealer.StockId) : null;
                if (stock != null && stock.Ranks != null)
                {
                    state.Trader(stock.Id).level = Mathf.Max(state.Trader(stock.Id).level, stock.Ranks.Length);
                    traders++;
                }
            }

            if (config != null && config.QuartermasterStock != null && config.QuartermasterStock.Ranks != null)
            {
                state.Trader(config.QuartermasterStock.Id).level = config.QuartermasterStock.Ranks.Length;
                traders++;
            }

            var buildings = new List<SavedBuilding>();
            foreach (string id in BuildingLevels.Upgradable)
                buildings.Add(new SavedBuilding { id = id, level = BuildingLevels.MaxLevel });
            state.Buildings.Restore(buildings, state.Buildings.Builders);
            state.Buildings.SetBuilders(state.Buildings.Builders);

            int maps = 0;
            foreach (Raid.RaidMap map in Raid.RaidMaps.All)
            {
                if (!map.Available)
                    continue;
                state.KeepMapOpen(map.Id);
                maps++;
            }

            state.NotifyStatsChanged();
            return $"{traders} traders at top rank, {buildings.Count} buildings at level {BuildingLevels.MaxLevel}, {maps} maps open.";
        }

        // ----- Enemies -----

        static CheatContent content;
        public static GameObject[] EnemyPrefabs
        {
            get
            {
                if (content == null)
                    content = CheatContent.Load();
                return content != null ? content.Enemies : new GameObject[0];
            }
        }

        public static string EnemyName(GameObject prefab)
        {
            if (prefab != null && prefab.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null)
                return enemy.Definition.DisplayName;
            return prefab != null ? prefab.name.Replace("Enemy_", "") : "?";
        }

        // Spawns count enemies distance metres in front of the player (in the aim direction), spread sideways.
        // squad: they share one SquadBrain and come as a group. hunt: they head for the player right away.
        public static List<RangedEnemy> SpawnInFront(GameObject prefab, int count, float distance, bool squad, bool hunt)
        {
            var spawned = new List<RangedEnemy>();
            Health player = Player;
            if (prefab == null || player == null)
                return spawned;

            Vector3 forward = player.transform.forward;
            if (player.TryGetComponent(out PlayerWeapon weapon) && weapon.AimDirection.sqrMagnitude > 0.01f)
                forward = weapon.AimDirection;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 center = player.transform.position + forward * distance;

            var points = new List<Vector3>();
            for (int i = 0; i < count; i++)
                points.Add(center + side * ((i - (count - 1) * 0.5f) * 1.6f));
            return Spawn(prefab, points, squad, hunt);
        }

        // Spawns one enemy at each point (snapped to the NavMesh or the ground).
        public static List<RangedEnemy> Spawn(GameObject prefab, List<Vector3> points, bool squad, bool hunt)
        {
            var spawned = new List<RangedEnemy>();
            if (prefab == null)
                return spawned;

            Health player = Player;
            foreach (Vector3 point in points)
            {
                Vector3 at = Ground(point);
                Quaternion look = player != null
                    ? Quaternion.LookRotation(Flat(player.transform.position - at), Vector3.up)
                    : Quaternion.identity;
                GameObject go = Object.Instantiate(prefab, at, look);
                go.name = prefab.name + " (Cheat)";
                if (!go.TryGetComponent(out RangedEnemy enemy))
                    continue;
                spawned.Add(enemy);
                RaidManager.Instance?.Register(enemy);
            }

            if (squad && spawned.Count > 0)
            {
                var brain = new GameObject("Squad (Cheat)").AddComponent<SquadBrain>();
                brain.transform.position = spawned[0].transform.position;
                brain.Setup(SquadRoutine.Guard, null, spawned.ToArray());
            }
            else
            {
                // alone: an own mind, so "hunt" can send them over
                foreach (RangedEnemy enemy in spawned)
                    enemy.JoinSquad(new EnemyMind(enemy.transform.position, SquadRoutine.Guard, null));
            }

            if (hunt)
                hunters.AddRange(spawned);
            return spawned;
        }

        // Sends every hunting enemy towards the player. Called a few times a second by the cheat menu.
        public static void TickHunters()
        {
            hunters.RemoveAll(e => e == null || e.Health == null || e.Health.IsDead);
            Health player = Player;
            if (player == null)
                return;
            foreach (RangedEnemy enemy in hunters)
                if (enemy.Mind != null && enemy.Mind.State != MindState.Engaged)
                    enemy.Mind.Alarm(player.transform.position);
        }

        public static string KillAll()
        {
            int n = 0;
            Health player = Player;
            foreach (Health h in new List<Health>(Health.Active))
            {
                if (h == null || h.IsDead || h.Team == Team.Player)
                    continue;
                if (h.TakeDamage(new DamageInfo(1e9f, Team.Player, h.transform.position, player != null ? player.gameObject : null)))
                    n++;
            }

            return $"{n} enemies down.";
        }

        // Removes loot lying on the ground and the bodies of dead enemies.
        public static string ClearLoot()
        {
            int n = 0;
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>())
            {
                Object.Destroy(pickup.gameObject);
                n++;
            }

            foreach (RangedEnemy enemy in Object.FindObjectsByType<RangedEnemy>(FindObjectsInactive.Include))
            {
                if (enemy.Health != null && enemy.Health.IsDead)
                {
                    Object.Destroy(enemy.gameObject);
                    n++;
                }
            }

            return $"{n} loot piles and bodies removed.";
        }

        public static int AliveEnemies()
        {
            int n = 0;
            foreach (Health h in Health.Active)
                if (h != null && !h.IsDead && h.Team != Team.Player)
                    n++;
            return n;
        }

        // ----- World -----

        public static string SetHour(float hour)
        {
            DayNightCycle cycle = DayNightCycle.Instance;
            if (cycle == null)
                return "Only in a raid.";
            cycle.SetHour(hour);
            return $"Clock {hour:0.0} h";
        }

        // The weather of the region, at once also in the running raid.
        public static string SetWeather(WeatherKind kind)
        {
            if (Save.GameSession.Current != null)
                Save.GameSession.Current.SetWeather(kind);
            if (WeatherDirector.Current != null)
                WeatherDirector.Current.Turn(kind);
            return $"Weather: {kind}";
        }

        public static string Flashlight(bool on)
        {
            PlayerFlashlight light = PlayerFlashlight.Instance;
            if (light == null)
                return "Only in a raid.";
            light.Set(on);
            return on ? "Flashlight on." : "Flashlight off.";
        }

        public static string Extract()
        {
            if (!InRaid)
                return "Only in a raid.";
            RaidManager.Instance.Extract();
            return "Extracted.";
        }

        public static string TeleportToExit()
        {
            Health player = Player;
            if (player == null)
                return "No player here.";
            ExtractionZone best = null;
            float bestDistance = float.MaxValue;
            foreach (ExtractionZone zone in Object.FindObjectsByType<ExtractionZone>())
            {
                float d = Vector3.Distance(zone.transform.position, player.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = zone;
                }
            }

            if (best == null)
                return "No exit on this map.";
            Teleport(best.transform.position);
            return "At the nearest exit.";
        }

        static Vector3? spawnPoint;
        static string spawnScene;

        // Remembers where the player started in this scene.
        public static void NoteSpawn()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Health player = Player;
            if (player != null && (spawnScene != scene || spawnPoint == null))
            {
                spawnScene = scene;
                spawnPoint = player.transform.position;
            }
        }

        public static string TeleportToSpawn()
        {
            if (spawnPoint == null || spawnScene != UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
                return "Start point unknown.";
            Teleport(spawnPoint.Value);
            return "Back at the start.";
        }

        public static void Teleport(Vector3 position)
        {
            Health player = Player;
            if (player == null)
                return;
            var controller = player.GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;
            // the pivot is not at the feet everywhere: with half the body in the ground the player falls through it
            float feet = controller != null ? (controller.height * 0.5f - controller.center.y) * player.transform.lossyScale.y : 0f;
            player.transform.position = Ground(position) + Vector3.up * (0.1f + feet);
            Physics.SyncTransforms();
            if (controller != null)
                controller.enabled = true;
        }

        public static Vector3 Ground(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                return hit.position;
            if (Physics.Raycast(point + Vector3.up * 20f, Vector3.down, out RaycastHit ground, 60f, ~0, QueryTriggerInteraction.Ignore))
                return ground.point;
            return point;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.001f ? v.normalized : Vector3.forward;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            hunters.Clear();
            spawnPoint = null;
            spawnScene = null;
            content = null;
            items = null;
        }
    }
}
