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
    // grenades) packed; death loses everything in the backpack. Worn gear stays.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class RaidManager : MonoBehaviour
    {
        [SerializeField] Health player;
        [SerializeField] PlayerInventory playerInventory;

        // Given at the start of a raid if there is no round for the weapon at all, so nobody is stuck.
        const int EmergencyRounds = 30;
        const int BossXp = 60;


        public static RaidManager Instance { get; private set; }

        public RaidState State { get; private set; } = RaidState.Running;
        public RaidResult Result { get; private set; }
        public Health Player => player;
        public PlayerInventory PlayerInventory => playerInventory;

        public int Kills { get; private set; }
        int bossKills;

        // The tutorial raid: extracting gives exactly one level and a starting reward.
        public bool TutorialRun { get; set; }
        public const int TutorialCoins = 150;
        public const int TutorialCrystals = 30;

        public event Action<RaidResult> Ended;

        // For code and tests that build the manager at runtime.
        public void Configure(Health playerHealth, PlayerInventory inventory)
        {
            player = playerHealth;
            playerInventory = inventory;
        }

        void Awake() => Instance = this;

        void Start()
        {
            PackBackpack();
            // nothing is written while the raid runs: closing the game in the middle leaves the save as before the raid
            GameSession.Hold(true);

            // count the enemies the player brings down
            foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                Register(enemy);
        }

        // For enemies that appear later in the raid.
        public void Register(RangedEnemy enemy)
        {
            if (enemy != null && enemy.TryGetComponent(out Health health))
                health.Died += _ => OnEnemyDied(enemy);
        }

        void OnDestroy() => GameSession.Hold(false);

        void PackBackpack()
        {
            if (playerInventory == null)
                return;

            GameState state = GameSession.Current;
            playerInventory.Inventory.CopyFrom(state.Backpack);

            WeaponDefinition weapon = state.Equipment.Weapon;
            if (weapon == null && player != null && player.TryGetComponent(out PlayerWeapon carried))
                weapon = carried.Weapon;
            if (weapon == null || weapon.AmmoType == AmmoType.None || playerInventory.Inventory.CountAmmo(weapon.AmmoType) > 0)
                return;

            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (items == null)
                return;

            foreach (ItemDefinition item in items.Items)
            {
                if (item != null && item.AmmoType == weapon.AmmoType)
                {
                    playerInventory.Inventory.Add(item, EmergencyRounds);
                    break;
                }
            }
        }

        void OnEnemyDied(RangedEnemy enemy)
        {
            Kills++;
            PlayerStats stats = GameSession.Current.Stats;
            EnemyRank rank = enemy != null && enemy.Definition != null ? enemy.Definition.Rank : EnemyRank.Scavenger;
            if (rank == EnemyRank.Boss)
            {
                stats.bossKills++;
                bossKills++;
            }
            else if (rank == EnemyRank.Raider)
                stats.raiderKills++;
            else
                stats.scavengerKills++;
        }

        void OnEnable()
        {
            Instance = this;
            if (player != null)
                player.Died += OnPlayerDied;
        }

        void OnDisable()
        {
            if (player != null)
                player.Died -= OnPlayerDied;
            if (Instance == this)
                Instance = null;
        }

        public void Extract() => EndRaid(RaidState.Extracted);

        // Ends the raid once. Later calls are ignored.
        public void EndRaid(RaidState outcome)
        {
            if (State != RaidState.Running || outcome == RaidState.Running)
                return;

            State = outcome;

            GameState state = GameSession.Current;
            bool extracted = outcome == RaidState.Extracted;
            GridInventory carried = playerInventory != null ? playerInventory.Inventory : null;

            // the rounds in the magazine count as carried
            ItemStack rounds = player != null && player.TryGetComponent(out PlayerWeapon weapon) ? weapon.Unload() : default;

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
                    kept.RemoveEntry(e);
                }

                items = carried.TakeAll();
            }

            int notStored = 0;
            if (extracted)
            {
                foreach (ItemStack stack in loot)
                {
                    state.Stats.lootValue += stack.Item.SellValue * stack.Count;
                    int left = state.Storage.Add(stack.Item, stack.Count);
                    // a full storage keeps the rest packed
                    if (left > 0)
                        notStored += left - kept.Add(stack.Item, left);
                }

                if (!rounds.IsEmpty)
                {
                    int left = kept.Add(rounds.Item, rounds.Count);
                    if (left > 0)
                        state.Storage.Add(rounds.Item, left);
                }

                state.Stats.extractions++;
            }
            else
            {
                kept.TakeAll();
                state.Stats.deaths++;
            }

            state.Backpack.CopyFrom(kept);
            state.Stats.raids++;

            int xp = RaidRewards.Xp(outcome, Kills, loot) + bossKills * BossXp;
            if (TutorialRun && extracted && !state.TutorialDone)
            {
                xp = state.Profile.XpToNext - state.Profile.Xp;
                state.Wallet.Add(Dustline.Economy.Currency.Coins, TutorialCoins);
                state.Wallet.Add(Dustline.Economy.Currency.Crystals, TutorialCrystals);
                state.FinishTutorial();
            }

            state.Profile.AddXp(xp);
            state.NotifyStatsChanged();
            Result = new RaidResult(outcome, items, notStored, Kills, xp);
            FreezePlayer();
            Ended?.Invoke(Result);

            // The raid result is the biggest change of progress, so save right away.
            GameSession.Hold(false);
            GameSession.Flush();
        }

        public void ReturnToBase() => Dustline.UI.LoadingScreen.Load(SceneNames.Base);

        void OnPlayerDied(Health source) => EndRaid(RaidState.Died);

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
