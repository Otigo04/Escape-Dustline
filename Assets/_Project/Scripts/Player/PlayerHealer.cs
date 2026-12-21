using System;
using System.Collections.Generic;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Player
{
    // Quick heal in a raid: one tap takes the chosen healing item from the backpack (HealSelection), the character kneels for a
    // second to patch up, then the health comes back. A dodge breaks it off and nothing is used up.
    public class PlayerHealer : MonoBehaviour
    {
        public const float Seconds = 1f;

        public enum StartResult
        {
            Ok,
            Busy,
            FullHealth,
            NothingToUse
        }

        Health health;
        PlayerInventory inventory;
        PlayerController controller;
        PlayerAvatar avatar;
        DodgeAbility dodge;
        ItemDefinition item;
        float elapsed;
        float nextRustle;

        public bool IsHealing => item != null;
        public float Progress => item != null ? Mathf.Clamp01(elapsed / Seconds) : 0f;

        public event Action<float> Healed;

        public void Init(Health playerHealth, PlayerInventory playerInventory)
        {
            health = playerHealth;
            inventory = playerInventory;
            controller = GetComponent<PlayerController>();
            avatar = GetComponent<PlayerAvatar>();
            dodge = GetComponent<DodgeAbility>();
        }

        // What the player picked to heal with; lives as long as this raid.
        public HealSelection Selection { get; } = new HealSelection();

        // How many healing items are packed, of all kinds.
        public int Count => inventory != null ? HealSelection.CountOf(inventory.Inventory) : 0;

        public int CountOf(ItemDefinition kind) => inventory != null ? HealSelection.CountOf(inventory.Inventory, kind) : 0;

        // Every healing kind in the backpack, the weakest first.
        public void ListKinds(List<HealSelection.Kind> kinds) => HealSelection.List(inventory.Inventory, kinds);

        // What the next heal uses, null if nothing is left.
        public ItemDefinition CurrentItem => Current?.Item;

        // The missing health is measured in plain item points, so First aid counts when an item has to cover it.
        GridInventory.Entry Current => inventory != null && health != null
            ? Selection.Current(inventory.Inventory, (health.Max - health.Current) / HealMultiplier)
            : null;

        static float HealMultiplier => Save.GameSession.Current != null ? Save.GameSession.Current.Tree.HealMultiplier : 1f;

        // What an item heals with the skill tree (First aid).
        public static float HealAmountOf(ItemDefinition item) => item.HealAmount * HealMultiplier;

        public StartResult TryHeal()
        {
            if (health == null || health.IsDead || IsHealing || (dodge != null && dodge.IsDodging))
                return StartResult.Busy;
            if (health.Current >= health.Max - 0.5f)
                return StartResult.FullHealth;

            GridInventory.Entry entry = Current;
            if (entry == null)
                return StartResult.NothingToUse;

            item = entry.Item;
            elapsed = 0f;
            nextRustle = 0f;
            if (controller != null)
                controller.InputEnabled = false;
            if (avatar != null && avatar.Visual != null)
                avatar.Visual.SetSearching(true);
            return StartResult.Ok;
        }

        void Update()
        {
            if (item == null)
                return;

            if (health.IsDead || (dodge != null && dodge.IsDodging))
            {
                Stop();
                return;
            }

            elapsed += Time.deltaTime;
            if (Time.time >= nextRustle)
            {
                nextRustle = Time.time + 0.3f;
                CombatFx.Rustle(transform.position);
                CombatFx.Sparkle(transform.position + Vector3.up * 0.8f);
            }

            if (elapsed >= Seconds)
                Finish();
        }

        void Finish()
        {
            ItemDefinition used = item;
            Stop();

            // the backpack may have changed meanwhile
            GridInventory.Entry entry = null;
            foreach (GridInventory.Entry e in inventory.Inventory.Entries)
                if (e.Item == used && !e.Hidden)
                    entry = e;
            if (entry == null)
                return;

            float healed = health.Heal(HealAmountOf(used));
            if (healed <= 0f)
                return;

            inventory.Inventory.TakeFrom(entry, 1);
            CombatFx.LootRevealed(transform.position + Vector3.up, new Color(0.4f, 1f, 0.55f), 2);
            Healed?.Invoke(healed);
        }

        void Stop()
        {
            item = null;
            // a finished raid has switched the controls off, they stay off
            if (controller != null && controller.enabled)
                controller.InputEnabled = true;
            if (avatar != null && avatar.Visual != null)
                avatar.Visual.SetSearching(false);
        }
    }
}
