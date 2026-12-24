using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Mastery
{
    // A coat of paint: Main for the metal, Accent for grips, stocks and colored parts.
    public sealed class WeaponSkin
    {
        public readonly string Id;
        public readonly string Name;
        public readonly Color Main;
        public readonly Color Accent;
        // 0 to 1: how much a painted part shines; 0 keeps the shine of the weapon
        public readonly float Shine;

        public WeaponSkin(string id, string name, Color main, Color accent, float shine = 0f)
        {
            Id = id;
            Name = name;
            Main = main;
            Accent = accent;
            Shine = shine;
        }
    }

    // The skins, and how one goes on a weapon model. The models are made of parts in plain colors, so a skin only swaps
    // the colors: no textures, and it works for every weapon.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class WeaponSkins
    {
        public enum Part { Main, Accent, Keep }

        // opened by the mastery of a weapon (WeaponMastery.Steps)
        public static readonly WeaponSkin[] All =
        {
            new WeaponSkin("sandstorm", "Sandstorm", new Color(0.80f, 0.65f, 0.42f), new Color(0.40f, 0.27f, 0.16f)),
            new WeaponSkin("frostbite", "Frostbite", new Color(0.80f, 0.90f, 0.97f), new Color(0.22f, 0.50f, 0.78f)),
            new WeaponSkin("crimson", "Crimson", new Color(0.70f, 0.12f, 0.14f), new Color(0.15f, 0.13f, 0.15f)),
            new WeaponSkin("gold", "Gold", new Color(1.00f, 0.69f, 0.20f), new Color(0.98f, 0.93f, 0.80f))
        };

        public const string GlacierSkin = "glacier";

        // Bought once, for every weapon there is and will be: with a bundle (Store.StoreBundles) or the premium season pass.
        public static readonly WeaponSkin[] Bought =
        {
            new WeaponSkin(Store.StoreBundles.FounderSkin, "Founder", new Color(0.15f, 0.17f, 0.23f), new Color(1.00f, 0.47f, 0.10f), 0.65f),
            new WeaponSkin(GlacierSkin, "Glacier", new Color(0.12f, 0.42f, 0.52f), new Color(0.62f, 0.95f, 1.00f), 0.7f)
        };

        public static bool IsBought(WeaponSkin skin) => skin != null && System.Array.IndexOf(Bought, skin) >= 0;

        // painted copies of the weapon materials, made once
        static readonly Dictionary<(string skin, Material source), Material> painted = new Dictionary<(string, Material), Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() => painted.Clear();

        public static WeaponSkin Find(string id)
        {
            foreach (WeaponSkin skin in All)
                if (skin.Id == id)
                    return skin;
            foreach (WeaponSkin skin in Bought)
                if (skin.Id == id)
                    return skin;
            return null;
        }

        // Which part of a weapon a material is. Glowing parts, glass, rubber and black stay: they show what it shoots.
        public static Part PartOf(string material)
        {
            foreach (string keep in new[] { "Glow", "Glass", "Black", "black", "Rubber", "rubber" })
                if (material.Contains(keep))
                    return Part.Keep;
            foreach (string metal in new[] { "Metal", "Silver", "steel", "Sci" })
                if (material.Contains(metal))
                    return Part.Main;
            return Part.Accent;
        }

        // Dark parts stay darker than bright ones, so the shape of the weapon still reads.
        public static Color Paint(WeaponSkin skin, Part part, Color original)
        {
            if (part == Part.Keep)
                return original;
            float shade = Mathf.Lerp(0.62f, 1f, Mathf.InverseLerp(0.15f, 0.7f, original.grayscale));
            Color color = (part == Part.Main ? skin.Main : skin.Accent) * shade;
            color.r = Mathf.Clamp01(color.r);
            color.g = Mathf.Clamp01(color.g);
            color.b = Mathf.Clamp01(color.b);
            color.a = original.a;
            return color;
        }

        // Paints an instance of a weapon model. The shared materials of the project are never changed.
        public static void Apply(GameObject weapon, WeaponSkin skin)
        {
            if (weapon == null || skin == null)
                return;
            foreach (Renderer renderer in weapon.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = Painted(materials[i], skin);
                renderer.sharedMaterials = materials;
            }
        }

        static Material Painted(Material source, WeaponSkin skin)
        {
            if (source == null || !source.HasProperty("_BaseColor"))
                return source;
            Part part = PartOf(source.name);
            if (part == Part.Keep)
                return source;
            if (painted.TryGetValue((skin.Id, source), out Material copy) && copy != null)
                return copy;
            copy = new Material(source) { name = source.name + " " + skin.Id, hideFlags = HideFlags.DontSave };
            copy.SetColor("_BaseColor", Paint(skin, part, source.GetColor("_BaseColor")));
            if (skin.Shine > 0f && copy.HasProperty("_Smoothness"))
                copy.SetFloat("_Smoothness", skin.Shine);
            painted[(skin.Id, source)] = copy;
            return copy;
        }
    }
}
