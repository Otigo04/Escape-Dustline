using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Core;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Profile;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Owns the state of one raid. The raid ends when the player extracts or dies.
    // The player takes the packed backpack in. Extraction secures the loot in storage and keeps the supplies (ammo, meds,
    // grenades) packed; death loses everything in the backpack. Worn gear wears down
    // (GearWear), a death also costs some of it for good (GearLoss). The safe container keeps its content either way.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class RaidManager : MonoBehaviour
    {
        [SerializeField] Health player;
        [SerializeField] PlayerInventory playerInventory;

        // Given at the start of a raid if there is no round for the weapon at all, so nobody is stuck.
        const int EmergencyRounds = 30;


        public static RaidManager Instance { get; private set; }

        public RaidState State { get; private set; } = RaidState.Running;
        public RaidResult Result { get; private set; }
        public Health Player => player;
        public PlayerInventory PlayerInventory => playerInventory;

        // Everybody in this raid. What follows here without a name is always the player of this device.
        public RaidPlayers Players => players ??= new RaidPlayers(new RaidPlayer(player, playerInventory, CopyGear, () => GameSession.Current.SafeBox.Clone()));
        RaidPlayers players;
        RaidPlayer Me => Players.Local;

        static Equipment CopyGear()
        {
            var copy = new Equipment();
            copy.CopyFrom(GameSession.Current.Equipment);
            return copy;
        }

        public int Kills => Me.Kills;
        public Dictionary<WeaponDefinition, int> WeaponKills => Me.WeaponKills;

        // The tutorial raid: extracting gives exactly one level and a starting reward.
        public bool TutorialRun { get; set; }
        public const int TutorialCoins = 150;
        public const int TutorialCrystals = 30;

        public event Action<RaidResult> Ended;
        // Every enemy that goes down in this raid, for counting more than the numbers (quests: map, weapon, distance).
        // Only the player's own kills (KillCredit): an enemy shot by another faction, or a bomber that blew itself up, is not one.
        public event Action<RangedEnemy> EnemyDefeated;
        // Every enemy that dies, whoever killed it (the second argument: true if it was the player).
        public event Action<RangedEnemy, bool> EnemyDied;

        // Their own of each player, see RaidPlayer.
        public Equipment Gear => Me.Gear;
        public ActiveBuffs Buffs => Me.Buffs;
        public GridInventory Safe => Me.Safe;

        // The gear that counts right now: the raid's copy during a raid, the saved one everywhere else.
        public static Equipment Worn => Instance != null ? Instance.Gear : GameSession.Current?.Equipment;

        // For code and tests that build the manager at runtime.
        public void Configure(Health playerHealth, PlayerInventory inventory)
        {
            player = playerHealth;
            playerInventory = inventory;
            Me.Body = playerHealth;
            Me.Inventory = inventory;
        }

        void Awake() => Instance = this;

        void Start()
        {
            PackBackpack();
            // the skill tree (Toughness) adds a little max health, the raid starts at full health
            int bonusHealth = GameSession.Current != null ? GameSession.Current.Tree.BonusHealth : 0;
            if (player != null && bonusHealth > 0)
                player.Configure(player.Team, player.Max + bonusHealth);
            BeginRaidSave();

            // count the enemies the player brings down
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                Register(enemy);
        }

        // Nothing is written while the raid runs, except one mark right at the start: closing the game in the middle leaves
        // the save as before the raid plus that mark, and the next start counts the raid as a death
        // (GameState.ResolveAbandonedRaid). Not in the tutorial raid. The arena session has no save file, so it never writes.
        public void BeginRaidSave()
        {
            GameState state = GameSession.Current;
            if (state != null && state.TutorialDone && !TutorialRun)
            {
                state.MarkRaidStarted();
                GameSession.Flush();
            }
            GameSession.Hold(true);
        }

        // For enemies that appear later in the raid.
        public void Register(RangedEnemy enemy)
        {
            if (enemy != null && enemy.TryGetComponent(out Health health))
                health.Died += h => Defeated(enemy, h.LastDamage);
        }

        void Update() => Buffs.Tick(Time.time);

        void OnDestroy() => GameSession.Hold(false);

        void PackBackpack()
        {
            if (playerInventory == null)
                return;

            GameState state = GameSession.Current;
            playerInventory.Inventory.CopyFrom(state.Backpack);

            WeaponDefinition weapon = Gear.Weapon;
            if (weapon == null && player != null && player.TryGetComponent(out PlayerWeapon carried))
                weapon = carried.Weapon;
            if (weapon == null || weapon.AmmoType == AmmoType.None || playerInventory.Inventory.CountAmmo(weapon.AmmoType) > 0)
                return;

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (items == null)
                return;

            // the plain round for this weapon
            ItemDefinition plain = null;
            foreach (ItemDefinition item in items.Items)
                if (item != null && item.AmmoType == weapon.AmmoType && item.AmmoTier == AmmoTier.Plain)
                    plain = item;

            if (plain != null)
                playerInventory.Inventory.Add(plain, EmergencyRounds);
        }

        // An enemy went down by this blow.
        internal void Defeated(RangedEnemy enemy, in DamageInfo blow)
        {
            bool byPlayer = KillCredit.IsPlayerKill(blow);
            EnemyDied?.Invoke(enemy, byPlayer);
            // somebody else's kill: no kill, no XP, no quest progress; the body can still be looted
            if (!byPlayer)
                return;

            EnemyRank rank = enemy != null && enemy.Definition != null ? enemy.Definition.Rank : EnemyRank.Scavenger;
            RaidPlayer killer = Players.Of(KillCredit.Killer(blow)) ?? Me;
            killer.CountKill(rank, blow.Weapon);
            // XP, statistics and quests of a friend are the business of their device
            if (killer != Me)
                return;

            PlayerStats stats = GameSession.Current.Stats;
            if (rank == EnemyRank.Boss)
            {
                stats.bossKills++;
                Haptics.Play(Haptics.Moment.BossDown);
                if (WantedBoss.IsHunted(enemy.Definition))
                {
                    wantedDown = true;
                    RaidEscalation.Announce($"Wanted: {enemy.Definition.DisplayName} is down. Get out alive to collect");
                }
            }
            else if (rank == EnemyRank.Raider)
                stats.raiderKills++;
            else
                stats.scavengerKills++;
            if (enemy != null)
                Codex.CodexTracker.Defeated(enemy.Definition);
            if (blow.Weapon != null)
                Mastery.MasteryTracker.Killed(blow.Weapon);
            EnemyDefeated?.Invoke(enemy);
        }

        void OnEnable()
        {
            Instance = this;
            Buffs.Changed += ApplyArmor;
            if (player != null)
            {
                player.Died += OnPlayerDied;
                player.Damaged += OnPlayerDamaged;
            }
        }

        void OnDisable()
        {
            Buffs.Changed -= ApplyArmor;
            if (player != null)
            {
                player.Died -= OnPlayerDied;
                player.Damaged -= OnPlayerDamaged;
            }
            if (Instance == this)
                Instance = null;
        }

        public void Extract() => EndRaid(RaidState.Extracted);

        // Puts on a piece from the backpack or from the other side (ground, container). The old piece takes its place.
        public RaidGearResult EquipGear(GridInventory.Entry entry, GridInventory other)
        {
            if (State != RaidState.Running || playerInventory == null || entry == null)
                return RaidGearResult.NotEquipment;

            EquipSlot slot = entry.Item != null ? entry.Item.EquipSlot : EquipSlot.None;
            GridInventory pack = playerInventory.Inventory;
            RaidGearResult result = RaidGear.Equip(Gear, pack, other, entry);
            if (result == RaidGearResult.Ok)
                ApplyGear(slot, pack, other);
            return result;
        }

        public RaidGearResult TakeOffGear(EquipSlot slot, GridInventory other)
        {
            if (State != RaidState.Running || playerInventory == null)
                return RaidGearResult.NotRemovable;

            GridInventory pack = playerInventory.Inventory;
            RaidGearResult result = RaidGear.TakeOff(Gear, pack, other, slot);
            if (result == RaidGearResult.Ok)
                ApplyGear(slot, pack, other);
            return result;
        }

        void ApplyArmor()
        {
            if (player != null)
                player.DamageTakenMultiplier = GearEffects.DamageTaken(Gear, Buffs) * Contract.DamageTaken;
        }

        // The player object follows the gear: armor lowers the damage, a new weapon gives its rounds back and loads.
        void ApplyGear(EquipSlot slot, GridInventory pack, GridInventory other)
        {
            if (player == null)
                return;

            ApplyArmor();

            if (slot == EquipSlot.Weapon && player.TryGetComponent(out PlayerWeapon weapon))
            {
                // the loaded rounds go back into the backpack, else to the other side (the weapon left a place free there)
                foreach (ItemStack rounds in weapon.ChangeWeapon(Gear.Weapon))
                {
                    int left = pack.Add(rounds.Item, rounds.Count);
                    if (left > 0)
                        left = other.Add(rounds.Item, left);
                    // both sides are full: they lie on the ground
                    if (left > 0)
                        LootPickup.SpawnDropped(rounds.Item, left, player.transform.position);
                }
            }
        }

        // Ends the raid once. Later calls are ignored.
        public void EndRaid(RaidState outcome)
        {
            if (State != RaidState.Running || outcome == RaidState.Running)
                return;

            State = outcome;
            Buffs.Clear();

            GameState state = GameSession.Current;
            bool extracted = outcome == RaidState.Extracted;
            GridInventory carried = playerInventory != null ? playerInventory.Inventory : null;

            // the rounds in the magazine count as carried
            List<ItemStack> rounds = player != null && player.TryGetComponent(out PlayerWeapon weapon) ? weapon.Unload() : new List<ItemStack>();
            var roundsLeft = new List<ItemStack>();
            if (!extracted && carried != null && Coop.CoopSession.InRaid)
                Coop.CoopKeep.TrimGear(state, Coop.CoopKeep.Pool(carried.Snapshot(), Coop.CoopKeep.Worn(Gear)));

            int notStored = 0;
            var items = new List<ItemStack>();
            var loot = new List<ItemStack>();
            var kept = new GridInventory(state.Backpack.Width, state.Backpack.Height);
            if (carried != null)
            {
                kept.CopyFrom(carried);
                foreach (GridInventory.Entry e in new List<GridInventory.Entry>(kept.Entries))
                {
                    if (e.Item.IsSupply)
                        continue;

                    loot.Add(e.Stack);
                    // loot goes into the storage; what finds no room there stays on its place in the backpack, so nothing
                    // that was carried out is ever left behind
                    int left = extracted ? state.StoreItem(e.Stack) : 0;
                    notStored += left;
                    kept.TakeFrom(e, e.Count - left);
                }

                items = carried.TakeAll();
            }

            // loot put into the safe stays there, but still counts for this extraction (state.SafeBox is the content from before the raid)
            List<ItemStack> inSafe = extracted && Me.SafeUsed ? SafeBox.Gained(state.SafeBox, Safe) : new List<ItemStack>();
            if (extracted)
            {
                foreach (ItemStack stack in inSafe)
                    state.Stats.lootValue += stack.Item.SellValue * stack.Count;

                foreach (ItemStack stack in loot)
                    state.Stats.lootValue += stack.Item.SellValue * stack.Count;

                foreach (ItemStack stack in rounds)
                {
                    int left = kept.Add(stack.Item, stack.Count);
                    if (left > 0)
                        roundsLeft.Add(new ItemStack(stack.Item, left));
                }

                // The gear worn at the end is the saved gear now. Everything packed is in kept already and the size of the
                // backpack follows the gear, so the old content is cleared first (it would be put into storage a second time).
                if (Me.GearUsed)
                {
                    state.Backpack.TakeAll();
                    state.Equipment.CopyFrom(Gear);
                }

                if (!TutorialRun)
                    state.Equipment.ApplyWear(GearWear.PerExtraction);

                state.Stats.extractions++;
            }
            else
            {
                // what was put on in the raid is lost like all loot, the backpack has the size of the saved gear
                kept.TakeAll();
                kept.Resize(state.Backpack.Width, state.Backpack.Height);
                // the gear that was brought in wears down (GearWear), some of it is lost below
                if (!TutorialRun)
                    state.Equipment.ApplyWear(GearWear.PerDeath);
                state.Stats.deaths++;
            }

            state.Backpack.CopyFrom(kept);
            // after the backpack was emptied: a lost pack makes it smaller. Nothing goes in the tutorial or in the arena.
            GearLossReport gearLoss = null;
            if (!extracted && !TutorialRun && state.TutorialDone && !Cheats.ArenaSession.Active)
                gearLoss = state.LoseGear(Resources.Load<ItemCatalog>("ItemCatalog"));
            foreach (ItemStack stack in roundsLeft)
                state.KeepItem(stack);
            // the safe container keeps everything, whatever the outcome
            if (Me.SafeUsed)
                state.SafeBox.CopyFrom(Safe);
            if (extracted)
                foreach (ItemStack stack in loot)
                    state.BringTrophyHome(stack.Item.Id);
            foreach (GridInventory.Entry e in state.SafeBox.Entries)
                state.BringTrophyHome(e.Item.Id);
            // keys that came home in the safe container go on the key ring
            state.HangUpKeys();
            state.Stats.raids++;
            // the raid ended properly: no penalty on the next start (written by the flush below)
            state.MarkRaidEnded();
            if (!TutorialRun)
                Pass.Progress.RaidEnded(extracted, Kills, Me.BossKills, loot, RaidTimeChoice.Current == RaidTime.Night);

            int heat = TutorialRun ? 0 : Contract.Heat;
            int xp = state.XpGain(Contract.Xp(NightRaid.Xp(RaidRewards.Xp(outcome, Kills, extracted ? Concat(loot, inSafe) : loot, Me.BossKills, Economy.LootLevels.Current?.Xp ?? 1f), NightRaid.Active), heat));
            if (TutorialRun && extracted && !state.TutorialDone)
            {
                xp = state.Profile.XpToNext - state.Profile.Xp;
                state.Wallet.Add(Dustline.Economy.Currency.Coins, TutorialCoins);
                state.Wallet.Add(Dustline.Economy.Currency.Crystals, TutorialCrystals);
                state.FinishTutorial();
            }

            long lootValue = 0;
            if (extracted)
                foreach (ItemStack stack in Concat(loot, inSafe))
                    lootValue += (long)stack.Item.SellValue * stack.Count;
            int value = (int)Math.Min(lootValue, int.MaxValue);
            (bool lootRecord, bool killRecord) = TutorialRun ? (false, false) : RaidShowMath.UpdateRecords(state.Stats, extracted, value, Kills);
            Achievements.AchievementTracker.RaidEnded(this, extracted, value, Me.BossKills);
            int levelBefore = state.Profile.Level, xpBefore = state.Profile.Xp;

            state.Profile.AddXp(xp);
            state.NotifyStatsChanged();
            Result = new RaidResult(outcome, items, notStored, Kills, xp)
            {
                LootValue = value,
                LootRecord = lootRecord,
                KillRecord = killRecord,
                LevelBefore = levelBefore,
                XpBefore = xpBefore,
                Gear = gearLoss
            };
            if (extracted && !TutorialRun)
                PayContracts(state, heat);
            FreezePlayer();
            // The raid result is the biggest change of progress, so save right away, even if a listener fails: a raid that
            // is not written down counts as a death on the next start.
            try
            {
                Ended?.Invoke(Result);
            }
            finally
            {
                GameSession.Hold(false);
                GameSession.Flush();
            }
        }

        static List<ItemStack> Concat(List<ItemStack> a, List<ItemStack> b)
        {
            var all = new List<ItemStack>(a);
            all.AddRange(b);
            return all;
        }

        public void ReturnToBase()
        {
            if (Coop.CoopRaid.Current != null && !Coop.CoopRaid.Current.MayLeave())
                return;
            Coop.CoopSession.EndRaid();
            Dustline.UI.LoadingScreen.Load(SceneNames.Base);
        }

        // Co-op: nobody is left who runs this raid. It counts for nothing: the player goes home with what they brought and still have.
        public void BreakOff()
        {
            if (State != RaidState.Running)
                return;
            State = RaidState.BrokenOff;
            Buffs.Clear();
            GameState state = GameSession.Current;
            if (playerInventory != null)
            {
                List<ItemStack> rounds = player != null && player.TryGetComponent(out PlayerWeapon weapon) ? weapon.Unload() : new List<ItemStack>();
                Dictionary<ItemDefinition, int> pool = Coop.CoopKeep.Pool(playerInventory.Inventory.Snapshot(), rounds, Coop.CoopKeep.Worn(Gear), Safe.Snapshot());
                Coop.CoopKeep.Trim(state.Backpack, pool);
                Coop.CoopKeep.Trim(state.SafeBox, pool);
                Coop.CoopKeep.TrimGear(state, pool);
            }
            FreezePlayer();
            if (!TutorialRun)
                state.MarkRaidEnded();
            GameSession.Hold(false);
            GameSession.Flush();
        }

        bool wantedDown;

        // The first extraction with this much heat on the map, and the wanted boss of the week.
        void PayContracts(GameState state, int heat)
        {
            string map = RaidMaps.ForScene(gameObject.scene.name)?.Id;
            if (heat > 0 && Kills < Contract.KillsNeeded)
                Result.Notes.Add($"Heat {heat} not counted: it takes {Contract.KillsNeeded} kills");
            else if (heat > 0 && state.Contracts.Cleared(map, heat))
            {
                (int coins, int crystals) = Contract.FirstClear(heat);
                Pay(state, coins, crystals);
                string next = heat < Contract.MaxHeat ? $", heat {heat + 1} is open" : "";
                Result.Notes.Add($"Heat {heat} cleared: +{coins} coins, +{crystals} {(crystals == 1 ? "crystal" : "crystals")}{next}");
            }

            if (wantedDown && !state.Wanted.paid)
            {
                state.Wanted.paid = true;
                Pay(state, WantedBoss.Coins, WantedBoss.Crystals);
                Result.Notes.Add($"Wanted boss: +{WantedBoss.Coins} coins, +{WantedBoss.Crystals} crystals");
            }
        }

        static void Pay(GameState state, int coins, int crystals)
        {
            state.Wallet.Add(Economy.Currency.Coins, coins);
            state.Wallet.Add(Economy.Currency.Crystals, crystals);
        }

        void OnPlayerDied(Health source)
        {
            Haptics.Play(Haptics.Moment.Death);
            // with friends around he lies on the ground for a while and can be helped up
            if (Coop.CoopRaid.Current == null || !Coop.CoopRaid.Current.GoesDown())
                EndRaid(RaidState.Died);
        }

        void OnPlayerDamaged(Health source, DamageInfo info)
        {
            if (Haptics.IsHeavy(source.LastTaken, source.Max))
                Haptics.Play(Haptics.Moment.HeavyHit);
        }

        // Nothing may move, shoot or hurt the player while the result is shown.
        void FreezePlayer()
        {
            if (player == null)
                return;

            SetEnabled<PlayerController>(false);
            SetEnabled<DodgeAbility>(false);
            SetEnabled<PlayerWeapon>(false);

            if (player.TryGetComponent(out InvulnerabilityFlag flag))
                flag.Locked = true;
        }

        void SetEnabled<T>(bool value) where T : Behaviour
        {
            if (player.TryGetComponent(out T component))
                component.enabled = value;
        }
    }
}
