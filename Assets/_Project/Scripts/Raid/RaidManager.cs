using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Core;
using Dustline.Loot;
using Dustline.Player;
using Dustline.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // Owns the state of one raid. The raid ends when the player extracts or dies.
    // Extraction secures the raid inventory in storage, death loses it (GDD).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class RaidManager : MonoBehaviour
    {
        [SerializeField] Health player;
        [SerializeField] PlayerInventory playerInventory;

        public static RaidManager Instance { get; private set; }

        public RaidState State { get; private set; } = RaidState.Running;
        public RaidResult Result { get; private set; }
        public Health Player => player;
        public PlayerInventory PlayerInventory => playerInventory;

        public int Kills { get; private set; }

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
            // count the enemies the player brings down
            foreach (Dustline.Enemies.RangedEnemy enemy in FindObjectsByType<Dustline.Enemies.RangedEnemy>())
            {
                if (enemy.TryGetComponent(out Health health))
                    health.Died += OnEnemyDied;
            }
        }

        void OnEnemyDied(Health source) => Kills++;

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

            List<ItemStack> items = playerInventory != null ? playerInventory.Inventory.TakeAll() : new List<ItemStack>();
            int notStored = outcome == RaidState.Extracted ? GameSession.Current.DepositToStorage(items) : 0;

            int xp = RaidRewards.Xp(outcome, Kills, items);
            GameSession.Current.Profile.AddXp(xp);
            Result = new RaidResult(outcome, items, notStored, Kills, xp);
            FreezePlayer();
            Ended?.Invoke(Result);

            // The raid result is the biggest change of progress, so save right away.
            GameSession.Flush();
        }

        public void ReturnToBase() => SceneManager.LoadScene(SceneNames.Base);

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
