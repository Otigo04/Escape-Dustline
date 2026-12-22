using System;
using System.Collections.Generic;

namespace Dustline.Mastery
{
    // One weapon the player has fought with.
    [Serializable]
    public class SavedWeaponMastery
    {
        // item id of the weapon
        public string id;
        public int kills;
        // id of the skin it wears (WeaponSkins), empty: as it was made
        public string skin = string.Empty;
    }

    // The weapon mastery block of the save file. Plain fields for JsonUtility; older files lack it and start at zero.
    // Levels are not saved: they follow from the kills.
    [Serializable]
    public class SavedMastery
    {
        public List<SavedWeaponMastery> weapons = new List<SavedWeaponMastery>();

        public SavedWeaponMastery Find(string id)
        {
            foreach (SavedWeaponMastery w in weapons)
                if (w.id == id)
                    return w;
            return null;
        }

        public SavedWeaponMastery GetOrAdd(string id)
        {
            SavedWeaponMastery w = Find(id);
            if (w == null)
                weapons.Add(w = new SavedWeaponMastery { id = id });
            return w;
        }

        public void Heal()
        {
            weapons ??= new List<SavedWeaponMastery>();
            weapons.RemoveAll(w => w == null || string.IsNullOrEmpty(w.id));
            foreach (SavedWeaponMastery w in weapons)
            {
                w.kills = Math.Max(0, w.kills);
                w.skin ??= string.Empty;
            }
        }
    }
}
