using System;
using Dustline.Economy;
using Dustline.Loot;
using Dustline.Save;

namespace Dustline.Mastery
{
    // The rules of weapon mastery: kills with a weapon raise its level, a level pays coins and opens skins, the last one
    // gives a title. Looks and coins only: a mastered weapon is not stronger.
    public static class WeaponMastery
    {
        public readonly struct Step
        {
            public readonly int Kills;
            public readonly int Coins;
            // null: this level has no skin
            public readonly string Skin;

            public Step(int kills, int coins, string skin)
            {
                Kills = kills;
                Coins = coins;
                Skin = skin;
            }
        }

        // level 1 is Steps[0]. Meant for months: a good raid is 10 to 20 kills, so gold takes about 500 raids with one weapon
        public static readonly Step[] Steps =
        {
            new Step(100, 250, null),
            new Step(400, 750, "sandstorm"),
            new Step(1200, 2000, "frostbite"),
            new Step(3000, 5000, "crimson"),
            new Step(7500, 15000, "gold")
        };

        public static int MaxLevel => Steps.Length;

        public static int LevelFor(int kills)
        {
            int level = 0;
            while (level < Steps.Length && kills >= Steps[level].Kills)
                level++;
            return level;
        }

        // Kills the next level needs in total, 0 at the last level.
        public static int NextAt(int kills)
        {
            int level = LevelFor(kills);
            return level < Steps.Length ? Steps[level].Kills : 0;
        }

        // Way from the last level to the next, 0..1.
        public static float Progress(int kills)
        {
            int level = LevelFor(kills);
            if (level >= Steps.Length)
                return 1f;
            int from = level > 0 ? Steps[level - 1].Kills : 0;
            return (float)(kills - from) / (Steps[level].Kills - from);
        }

        public static string Title(ItemDefinition weapon) => weapon.DisplayName + " Master";

        // ----- on a save -----

        public static int Kills(GameState state, ItemDefinition weapon) =>
            weapon != null ? state.MasterySave.Find(weapon.Id)?.kills ?? 0 : 0;

        public static int Level(GameState state, ItemDefinition weapon) => LevelFor(Kills(state, weapon));

        // Counts kills and pays every level they reach. Returns the new level, 0 if it stayed the same.
        public static int AddKills(GameState state, ItemDefinition weapon, int count = 1)
        {
            if (state == null || weapon == null || weapon.Weapon == null || count <= 0)
                return 0;

            SavedWeaponMastery saved = state.MasterySave.GetOrAdd(weapon.Id);
            int before = LevelFor(saved.kills);
            saved.kills = (int)Math.Min(int.MaxValue, (long)saved.kills + count);
            int after = LevelFor(saved.kills);
            if (after == before)
                return 0;

            int coins = 0;
            for (int i = before; i < after; i++)
                coins += Steps[i].Coins;
            if (coins > 0)
                state.Wallet.Add(Currency.Coins, coins);
            // the same list the quest and codex titles are in
            if (after == MaxLevel && !state.QuestsSave.titles.Contains(Title(weapon)))
                state.QuestsSave.titles.Add(Title(weapon));
            state.NotifyStatsChanged();
            return after;
        }

        // The level that opens a skin, 0 if no level does.
        public static int LevelOf(string skin)
        {
            for (int i = 0; i < Steps.Length; i++)
                if (Steps[i].Skin != null && Steps[i].Skin == skin)
                    return i + 1;
            return 0;
        }

        // null: the look it was made with, always open
        public static bool Unlocked(GameState state, ItemDefinition weapon, WeaponSkin skin)
        {
            if (skin == null)
                return true;
            if (WeaponSkins.IsBought(skin))
                return state.StoreSave.OwnsSkin(skin.Id);
            int level = LevelOf(skin.Id);
            return level > 0 && Level(state, weapon) >= level;
        }

        // The skin a weapon wears, null for none.
        public static WeaponSkin SkinOf(GameState state, ItemDefinition weapon)
        {
            if (state == null || weapon == null)
                return null;
            SavedWeaponMastery saved = state.MasterySave.Find(weapon.Id);
            WeaponSkin own = WeaponSkins.Find(saved?.skin);
            if (own != null && Unlocked(state, weapon, own))
                return own;
            WeaponSkin every = saved != null && saved.standard ? null : WeaponSkins.Find(state.MasterySave.everySkin);
            return WeaponSkins.IsBought(every) && Unlocked(state, weapon, every) ? every : null;
        }

        // False if the skin is not open yet.
        public static bool Wear(GameState state, ItemDefinition weapon, WeaponSkin skin)
        {
            if (weapon == null || !Unlocked(state, weapon, skin))
                return false;
            string id = skin != null ? skin.Id : string.Empty;
            SavedWeaponMastery saved = state.MasterySave.GetOrAdd(weapon.Id);
            if (saved.skin == id && saved.standard == (skin == null))
                return true;
            saved.skin = id;
            saved.standard = skin == null;
            state.NotifyStatsChanged();
            MasteryTracker.RaiseSkinChanged();
            return true;
        }

        // A bought skin goes on every weapon, also on those found later; choices made for single weapons are replaced.
        // null takes it off everywhere. False if the skin is not owned.
        public static bool WearOnAll(GameState state, WeaponSkin skin)
        {
            if (skin != null && (!WeaponSkins.IsBought(skin) || !Unlocked(state, null, skin)))
                return false;
            string before = state.MasterySave.everySkin;
            state.MasterySave.everySkin = skin != null ? skin.Id : string.Empty;
            foreach (SavedWeaponMastery w in state.MasterySave.weapons)
                if (skin != null || w.skin == before)
                {
                    w.skin = string.Empty;
                    w.standard = false;
                }
            state.NotifyStatsChanged();
            MasteryTracker.RaiseSkinChanged();
            return true;
        }

        // True while the skin is on every weapon.
        public static bool OnAll(GameState state, WeaponSkin skin)
        {
            if (skin == null || state.MasterySave.everySkin != skin.Id)
                return false;
            foreach (SavedWeaponMastery w in state.MasterySave.weapons)
                if (w.standard || (!string.IsNullOrEmpty(w.skin) && w.skin != skin.Id))
                    return false;
            return true;
        }

        // What a level gives, for the player.
        public static string RewardText(int level)
        {
            Step step = Steps[level - 1];
            string text = step.Coins > 0 ? step.Coins + " coins" : string.Empty;
            WeaponSkin skin = WeaponSkins.Find(step.Skin);
            if (skin != null)
                text += (text.Length > 0 ? " + " : string.Empty) + skin.Name + " skin";
            if (level == MaxLevel)
                text += " + title";
            return text;
        }
    }
}
