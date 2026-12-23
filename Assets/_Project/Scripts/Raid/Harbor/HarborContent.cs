using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Rust Harbor that the game puts up while it runs (Resources/Harbor/HarborContent.asset, filled by
    // HarborContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class HarborContent : ScriptableObject
    {
        public const string ResourcePath = "Harbor/HarborContent";

        // ----- the machines of the harbor (boat, guns, nets, tank) -----
        // bow +z, floats at y = 0; Anim_Motor, Anim_Wheel
        public const string Skiff = "Ship_Skiff";
        // Anim_Yaw with Anim_Pitch
        public const string Harpoon = "Gun_Harpoon", WaterGun = "Gun_Water";
        // Anim_Net, Rope; the heap of fish that is left
        public const string Net = "Net_Fish", NetPile = "Net_Pile";
        public const string LifeRing = "Prop_LifeRing", Crates = "Prop_Crates_A", Barrels = "Prop_Barrels_A", Buoy = "Prop_Buoys_A";

        // ----- the events and the exits -----
        // Anim_Tail, Anim_Jaw, Anim_Fin_L, Anim_Fin_R
        public const string Whale = "Ship_Whale";
        // Light_Windows, Anim_Gangway
        public const string Liner = "Ship_GhostLiner";
        // Anim_Barrel_0..7
        public const string FireBarge = "Ship_FireBarge";
        // Anim_Hatch at the submarine
        public const string PilotBoat = "Ship_PilotBoat", NightSub = "Ship_NightSub";
        // Anim_Open
        public static readonly string[] Blooms = { "Wild_BloomA", "Wild_BloomB", "Wild_BloomC" };
        public const string Mango = "Wild_Fruit_Mango", Coconut = "Wild_Fruit_Coconut", GoldBanana = "Wild_Fruit_GoldBanana";
        public const string Tuna = "Prop_Tuna", Swordfish = "Prop_Swordfish";

        // ----- what moves for the picture alone (HarborMovers) -----
        public const string Gull = "Wild_Gull", Pelican = "Wild_Pelican", Parrot = "Wild_Parrot", ParrotSits = "Wild_Parrot_Sit";

        // every model the mechanics and events ask for
        public static readonly string[] Needed =
        {
            Skiff, Harpoon, WaterGun, Net, NetPile, LifeRing, Crates, Barrels, Buoy, Whale, Liner, FireBarge, PilotBoat, NightSub,
            Blooms[0], Blooms[1], Blooms[2], Mango, Coconut, GoldBanana, Tuna, Swordfish, Gull, Pelican, Parrot, ParrotSits
        };

        public GameObject[] prefabs = new GameObject[0];

        public static HarborContent Load() => Resources.Load<HarborContent>(ResourcePath);

        // null when it is not in the list
        public GameObject Get(string model)
        {
            foreach (GameObject prefab in prefabs)
                if (prefab != null && prefab.name == model)
                    return prefab;
            return null;
        }

        // The needed models the list does not have, for the builder and the tests.
        public List<string> Missing()
        {
            var missing = new List<string>();
            foreach (string model in Needed)
                if (Get(model) == null)
                    missing.Add(model);
            return missing;
        }
    }

    // Puts up the models of HarborContent. The rest of the toolbox (Empty, Block, Stand, Near) is in QuarryModels.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HarborModels
    {
        // the colors of tools/blender/harbor/kit.py
        public static readonly Color Rust = new Color(0.65f, 0.27f, 0.18f), Teal = new Color(0.18f, 0.55f, 0.54f), White = new Color(0.95f, 0.93f, 0.87f), Steel = new Color(0.5f, 0.55f, 0.57f);
        public static readonly Color Dark = new Color(0.2f, 0.22f, 0.23f), Wood = new Color(0.6f, 0.44f, 0.28f), Banana = new Color(0.94f, 0.79f, 0.24f), Leaf = new Color(0.3f, 0.55f, 0.24f), Fish = new Color(0.62f, 0.71f, 0.75f);
        public static readonly Color Whale = new Color(0.17f, 0.27f, 0.34f), Coral = new Color(0.88f, 0.47f, 0.37f), Coconut = new Color(0.42f, 0.27f, 0.17f), Mango = new Color(0.95f, 0.55f, 0.2f);
        // glowing
        public static readonly Color Amber = new Color(1f, 0.7f, 0.28f), Red = new Color(1f, 0.29f, 0.18f), Green = new Color(0.44f, 0.94f, 0.66f), Pink = new Color(1f, 0.35f, 0.66f), Neon = new Color(0.3f, 0.94f, 0.86f), Window = new Color(1f, 0.79f, 0.47f);
        public static readonly Color Spray = new Color(0.85f, 0.95f, 0.97f, 0.75f), Mist = new Color(0.8f, 0.86f, 0.88f, 0.5f);

        static HarborContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // A copy without colliders to bump into, or null. solid: it keeps them.
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw, bool solid = false)
        {
            if (content == null)
                content = HarborContent.Load();
            GameObject prefab = content != null ? content.Get(model) : null;
            if (prefab == null)
                return null;
            Transform made = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), parent).transform;
            made.name = model;
            foreach (Collider c in made.GetComponentsInChildren<Collider>(true))
                c.enabled &= solid;
            foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("COL_", System.StringComparison.Ordinal))
                    r.enabled = false;
                r.renderingLayerMask |= NightFill.FillLayer;
            }
            return made;
        }

        // A moving or switched part by its name, or null: a stand-in has none.
        public static Transform Part(Transform model, string name)
        {
            if (model == null)
                return null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(name, System.StringComparison.Ordinal))
                    return t;
            return null;
        }
    }

    // The sounds of the harbor's events, and what is played until they are recorded.
    public static class HarborSounds
    {
        public const string WhaleSong = "whale_song", WhaleBreach = "whale_breach", WhaleSlap = "whale_slap", WaveRun = "wave_run";
        public const string LinerBell = "liner_bell", LinerHorn = "liner_horn", LinerWaltz = "liner_waltz", Gangway = "liner_gangway";
        public const string SpoutRun = "spout_run", FishSlap = "fish_slap";
        public const string BargeFire = "barge_fire", BarrelBlast = "barrel_blast", BargeBlast = "barge_blast", FireHiss = "fire_hiss";
        public const string NeonOn = "neon_on", JukeboxSong = "jukebox_song", SafeOpen = "karaoke_safe";
        public const string BloomGrow = "bloom_grow", BloomOpen = "bloom_open", FruitSpit = "fruit_spit", FruitEat = "fruit_eat";
        public const string PilotBoat = "pilot_boat_run", SubRise = "sub_rise";

        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { WhaleSong, "shift_whistle" }, { WhaleBreach, "quarry_blast" }, { WhaleSlap, "explosion_far" }, { WaveRun, "gas_leak" },
            { LinerBell, "gondola_bell" }, { LinerHorn, "shift_whistle" }, { LinerWaltz, "border_chime" }, { Gangway, "crate_drop" },
            { SpoutRun, "gas_leak" }, { FishSlap, "mail_drop" },
            { BargeFire, "gas_leak" }, { BarrelBlast, "explosion_far" }, { BargeBlast, "quarry_blast" }, { FireHiss, "gas_leak" },
            { NeonOn, "electric_crackle" }, { JukeboxSong, "border_chime" }, { SafeOpen, "vault_door" },
            { BloomGrow, "impact_wood" }, { BloomOpen, "crate_drop" }, { FruitSpit, "grenade_throw" }, { FruitEat, "mail_drop" },
            { PilotBoat, "truck_engine" }, { SubRise, "gas_leak" }
        };

        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            Audio.AudioService service = Audio.AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        // the sound to play now: the recorded one, else its stand-in
        public static string Of(string id) => Pick(id);

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Audio.Sfx.Play(Pick(id), at, volume, pitch);

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f) => Audio.Sfx.PlayFlat(Pick(id), volume, pitch);
    }
}
