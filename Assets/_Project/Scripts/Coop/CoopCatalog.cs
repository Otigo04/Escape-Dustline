using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Coop
{
    // Numbers for weapons, grenades and kinds of enemies, the same on every device with the same version of the game.
    public sealed class CoopCatalog
    {
        public const int None = 0xffff;

        readonly List<WeaponDefinition> weapons = new List<WeaponDefinition>();
        readonly List<GrenadeDefinition> grenades = new List<GrenadeDefinition>();
        readonly List<RangedEnemy> enemies = new List<RangedEnemy>();

        public ItemCatalog Items { get; }

        public CoopCatalog(ItemCatalog items, EnemyContent content)
        {
            Items = items;
            foreach (ItemDefinition item in items.Items)
            {
                if (item == null)
                    continue;
                Add(weapons, item.Weapon);
                Add(grenades, item.Grenade);
            }
            if (content != null)
                foreach (GameObject prefab in content.Prefabs)
                    if (prefab != null && prefab.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null)
                    {
                        enemies.Add(enemy);
                        Add(weapons, enemy.Definition.Weapon);
                        Add(grenades, enemy.Definition.Grenade);
                    }
            Add(grenades, EnemyGrenades.Flashbang());
            weapons.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            grenades.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            enemies.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        static void Add<T>(List<T> list, T thing) where T : UnityEngine.Object
        {
            if (thing != null && !list.Contains(thing))
                list.Add(thing);
        }

        static int NumberOf<T>(List<T> list, T thing) where T : class
        {
            int i = thing != null ? list.IndexOf(thing) : -1;
            return i < 0 ? None : i;
        }

        static T At<T>(List<T> list, int number) where T : class => number < list.Count ? list[number] : null;

        public int Of(WeaponDefinition weapon) => NumberOf(weapons, weapon);
        public int Of(GrenadeDefinition grenade) => NumberOf(grenades, grenade);
        public WeaponDefinition Weapon(int number) => At(weapons, number);
        public GrenadeDefinition Grenade(int number) => At(grenades, number);

        // the prefab an enemy is made of, by what it is
        public int Of(EnemyDefinition definition)
        {
            int i = enemies.FindIndex(e => e.Definition == definition);
            return i < 0 ? None : i;
        }

        public string Prefab(int number) => At(enemies, number)?.name;

        // An enemy both devices placed by themselves has the same key: what it is and where it came into the world.
        public static int KeyOf(RangedEnemy enemy)
        {
            unchecked
            {
                uint h = 2166136261;
                void Mix(int v) => h = (h ^ (uint)v) * 16777619;
                foreach (char c in enemy.Definition != null ? enemy.Definition.name : "")
                    Mix(c);
                Mix(BitConverter.SingleToInt32Bits(enemy.BornAt.x));
                Mix(BitConverter.SingleToInt32Bits(enemy.BornAt.z));
                return (int)h;
            }
        }
    }
}
