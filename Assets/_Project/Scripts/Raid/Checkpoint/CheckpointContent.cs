using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Checkpoint Zero that the game puts up while it runs (Resources/Checkpoint/CheckpointContent.asset, filled
    // by CheckpointContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class CheckpointContent : ScriptableObject
    {
        public const string ResourcePath = "Checkpoint/CheckpointContent";

        // ----- the border (searchlights, alarm, ways) -----
        // Anim_Head, Light_Lamp
        public const string Searchlight = "Wall_Searchlight";
        // Anim_Yaw with Anim_Pitch
        public const string Turret = "Wall_Turret", Gun = "Wall_Gun";
        // Anim_Gate
        public const string Gate = "Wall_Gate";
        // Light_Blink
        public const string Mine = "Strip_Mine", MineSign = "Strip_MineSign";
        // BeltFlat: without the rail, for the crossing in the scanner
        public const string Belt = "Place_Belt_4", BeltFlat = "Place_Belt_4_Flat", BeltCurve = "Place_BeltCurve", BeltEnd = "Place_BeltEnd";
        public const string Raft = "Place_Raft", CableMast = "Place_CableMast";
        // Anim_Stamp
        public const string VisaDesk = "Desk_Visa";

        // ----- the events and the exit -----
        // Anim_Turret, Anim_Hatch
        public const string Tank = "Tank_Border";
        // what a car looks like once the tank was there
        public const string FlatCar = "Car_Flat";
        // Anim_Basket
        public const string Balloon = "Balloon_Patchwork";
        public const string RiverBoat = "Place_RiverBoat";
        // State_0 shut, State_1 burst
        public static readonly string[] Bags = { "Bag_A", "Bag_B", "Bag_C", "Bag_D", "Bag_E" };

        // every model the mechanics and events ask for, besides the cars of CheckpointLayout.CrushableCars
        public static readonly string[] Needed =
        {
            Searchlight, Turret, Gun, Gate, Mine, MineSign, Belt, BeltFlat, BeltCurve, BeltEnd, Raft, CableMast, VisaDesk,
            Tank, FlatCar, Balloon, RiverBoat, Bags[0], Bags[1], Bags[2], Bags[3], Bags[4]
        };

        public GameObject[] prefabs = new GameObject[0];

        public static CheckpointContent Load() => Resources.Load<CheckpointContent>(ResourcePath);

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

    // Puts up the models of CheckpointContent. The rest of the toolbox (Empty, Block, Stand, Near) is in QuarryModels.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointModels
    {
        // signal colors (tools/blender/checkpoint/kit.py has the same)
        public static readonly Color Red = new Color(1f, 0.29f, 0.18f), Green = new Color(0.36f, 0.95f, 0.45f), Amber = new Color(1f, 0.7f, 0.28f), Bolt = new Color(0.72f, 0.88f, 1f);
        public static readonly Color Concrete = new Color(0.72f, 0.72f, 0.69f), Steel = new Color(0.34f, 0.39f, 0.42f), Petrol = new Color(0.11f, 0.33f, 0.36f), Olive = new Color(0.32f, 0.36f, 0.24f);
        public static readonly Color Dust = new Color(0.66f, 0.63f, 0.57f, 0.6f);

        static CheckpointContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // A copy without colliders to bump into, or null. solid: it keeps them. The models look to -z (OldTownModels.YawTo).
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw, bool solid = false)
        {
            if (content == null)
                content = CheckpointContent.Load();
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

        // For what stands under a roof or lies flat: its shadow is not seen, but costs a draw call for every part.
        public static void NoShadow(Transform thing)
        {
            foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Shows one of the looks of a model (State_0, State_1). False when it has none.
        public static bool SetState(Transform model, int state)
        {
            bool any = false;
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("State_", System.StringComparison.Ordinal))
                    continue;
                any = true;
                t.gameObject.SetActive(t.name.StartsWith("State_" + state, System.StringComparison.Ordinal));
            }
            return any;
        }
    }

    // The sounds the events ask for, and what is played until they are recorded.
    public static class CheckpointSounds
    {
        public const string TankWake = "tank_wake", TankRun = "tank_run", TankCrush = "tank_crush", TankStop = "tank_stop", GateBreak = "gate_break";
        public const string BalloonBurner = "balloon_burner", BalloonDrop = "ballast_drop", BalloonLand = "balloon_land";
        public const string BorderVoice = "border_open_voice", BorderChime = "border_chime", VaultOpen = "border_vault";
        public const string BeltRage = "belt_overdrive", BagThrow = "bag_throw", BagBurst = "bag_burst";
        public const string RocketRise = "rocket_rise", RocketBurst = "rocket_burst", RocketFlat = "rocket_flat", ShedBlast = "shed_blast";
        public const string Thunder = "thunder_strike", ThunderFar = "thunder_far", WireHum = "wire_hum", LockPop = "lock_pop";
        public const string BoatRun = "river_boat_run";

        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { TankWake, "combine_start" }, { TankRun, "truck_engine" }, { TankCrush, "truck_crash" }, { TankStop, "combine_stop" }, { GateBreak, "derail_crash" },
            { BalloonBurner, "gas_leak" }, { BalloonDrop, "mail_drop" }, { BalloonLand, "crate_drop" },
            { BorderVoice, "shift_whistle" }, { BorderChime, "gondola_bell" }, { VaultOpen, "vault_door" },
            { BeltRage, "crusher_run" }, { BagThrow, "grenade_throw" }, { BagBurst, "impact_wood" },
            { RocketRise, "season_flare" }, { RocketBurst, "explosion_far" }, { RocketFlat, "season_flare" }, { ShedBlast, "quarry_blast" },
            { Thunder, "electric_zap" }, { ThunderFar, "explosion_far" }, { WireHum, "electric_crackle" }, { LockPop, "electric_zap" },
            { BoatRun, "truck_engine" }
        };

        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            Audio.AudioService service = Audio.AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Audio.Sfx.Play(Pick(id), at, volume, pitch);

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f) => Audio.Sfx.PlayFlat(Pick(id), volume, pitch);
    }
}
