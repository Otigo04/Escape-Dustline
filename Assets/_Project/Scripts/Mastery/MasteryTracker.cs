using System;
using Dustline.Combat;
using Dustline.Loot;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Mastery
{
    // Weapon mastery of the running game: the raid reports kills here, screens and the player's model listen.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MasteryTracker
    {
        // the weapon and the level it reached
        public static event Action<ItemDefinition, int> LevelUp;
        // a weapon got another skin
        public static event Action SkinChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            LevelUp = null;
            SkinChanged = null;
        }

        public static void RaiseSkinChanged() => SkinChanged?.Invoke();

        // A kill by the player. weapon: what the killing blow came from, null for grenades and barrels.
        public static void Killed(WeaponDefinition weapon)
        {
            // only while the game runs: an edit mode test of the raid must not load the player's save
            if (weapon == null || !Application.isPlaying)
                return;
            ItemDefinition item = ItemOf(weapon);
            int level = WeaponMastery.AddKills(GameSession.Current, item);
            if (level > 0)
                LevelUp?.Invoke(item, level);
        }

        // The item that gives this weapon, null for the weapons of enemies.
        public static ItemDefinition ItemOf(WeaponDefinition weapon)
        {
            var items = Resources.Load<ItemCatalog>("ItemCatalog");
            if (items == null || weapon == null)
                return null;
            foreach (ItemDefinition item in items.Items)
                if (item != null && item.Weapon == weapon)
                    return item;
            return null;
        }
    }
}
