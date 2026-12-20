using System.Collections.Generic;
using Dustline.Profile;

namespace Dustline.Characters
{
    // Dresses a raider from the gang's wardrobe, so no two of them look the same: head, hair, clothes, skin and the
    // odd vest, scarf, hood, tape, beard or glasses. The type's signature extras stay (the rifleman's hood ...), its hat
    // half of the time. The same seed always gives the same raider.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaiderLooks
    {
        public static readonly string[] Hats = { "", "hat_beanie", "hat_cap", "hat_helmet", "hat_cowboy", "hat_goggles" };
        public static readonly string[] Hairs = { "", "hair_buzz", "hair_short", "hair_long", "hair_mohawk" };
        public static readonly string[] Tops = { "top_black", "top_green", "top_basic", "top_red", "top_blue" };
        public static readonly string[] Pants = { "pants_camo", "pants_black", "pants_brown", "pants_basic" };
        public static readonly string[] Extras = { "Extra_Vest", "Extra_Scarf", "Extra_Hood", "Extra_Tape", "Extra_Beard", "Extra_Glasses" };
        static readonly float[] ExtraChance = { 0.6f, 0.4f, 0.15f, 0.25f, 0.3f, 0.15f };

        public static void Pick(int seed, Appearance signature, string[] signatureExtras, out Appearance look, out string[] extras)
        {
            var random = new System.Random(seed);
            T One<T>(T[] options) => options[random.Next(options.Length)];

            look = signature != null ? signature.Copy() : new Appearance();
            look.hat = random.NextDouble() < 0.5 && !string.IsNullOrEmpty(look.hat) ? look.hat : One(Hats);
            look.hair = One(Hairs);
            look.top = One(Tops);
            look.pants = One(Pants);
            look.skinTone = random.Next(CharacterPalette.SkinTones.Length);
            look.hairColor = random.Next(CharacterPalette.HairColors.Length);
            look.backpack = "";

            var worn = new List<string>(signatureExtras ?? new string[0]);
            for (int i = 0; i < Extras.Length; i++)
                if (!worn.Contains(Extras[i]) && random.NextDouble() < ExtraChance[i])
                    worn.Add(Extras[i]);

            // a hood leaves no room for a hat or hair
            if (worn.Contains("Extra_Hood"))
            {
                look.hat = "";
                look.hair = "";
            }

            extras = worn.ToArray();
        }

        // a seed from where the raider stands, so each placed raider keeps its look from raid to raid
        public static int SeedFor(UnityEngine.Vector3 position) =>
            UnityEngine.Mathf.RoundToInt(position.x * 7f) * 73856093 ^ UnityEngine.Mathf.RoundToInt(position.z * 7f) * 19349663;
    }
}
