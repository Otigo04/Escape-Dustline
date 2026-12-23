using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The models of Old Tungelheim that the game puts up while it runs (Resources/OldTown/OldTownContent.asset, filled by
    // OldTownContentBuilder). Looked up by the name of the model file. What is missing is replaced by plain shapes.
    public sealed class OldTownContent : ScriptableObject
    {
        public const string ResourcePath = "OldTown/OldTownContent";

        // Light_Window, Light_Head; doors to -x
        public const string Tram = "Town_Tram";
        // Anim_Wheel_*
        public const string Float = "Town_Float";
        // Anim_Leaf, Light_Dial
        public const string HourDoor = "Town_HourDoor";
        public const string ZipPost = "Town_ZipPost", JumpMark = "Town_JumpMark", Awning = "Town_Awning", StationStair = "Town_StationStair";

        // every model the mechanics and events ask for
        public static readonly string[] Needed = { Tram, Float, HourDoor, ZipPost, JumpMark, Awning, StationStair };

        public GameObject[] prefabs = new GameObject[0];

        public static OldTownContent Load() => Resources.Load<OldTownContent>(ResourcePath);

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

    // Puts up the models of OldTownContent. What is not special to this town comes from QuarryModels.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OldTownModels
    {
        public static readonly Color Brass = new Color(0.788f, 0.592f, 0.243f), Red = new Color(1f, 0.29f, 0.18f), Window = new Color(1f, 0.773f, 0.42f);
        public static readonly Color TramRed = new Color(0.62f, 0.17f, 0.13f), Cream = new Color(0.886f, 0.824f, 0.69f), Iron = new Color(0.27f, 0.29f, 0.3f);

        static OldTownContent content;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => content = null;

        // A copy without colliders to bump into, or null. solid: it keeps them.
        public static Transform Make(string model, Transform parent, Vector3 at, float yaw, bool solid = false)
        {
            if (content == null)
                content = OldTownContent.Load();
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

        // The models look to -z: the turn with which one looks this way.
        public static float YawTo(Vector3 way) => Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg;

        // Does this part belong to a piece whose name starts like this?
        public static bool Under(Transform t, string prefix)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith(prefix, System.StringComparison.Ordinal))
                    return true;
            return false;
        }
    }

    // The sounds the events ask for, and what is played until they are recorded.
    public static class OldTownSounds
    {
        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { "town_power_on", "power_up" }, { "town_power_off", "power_down" }, { "shutter_roll", "gate_roll" },
            { "tram_bell", "crossing_bell" }, { "tram_run", "wagon_roll" }, { "tram_brake", "train_brake" },
            { "opera_music", "market_music" }, { "curtain_run", "ropeway_dock" }, { "stage_lift", "turntable_turn" },
            { "float_organ", "market_music" }, { "float_roll", "wagon_roll" }, { "float_crash", "truck_crash" },
            { "hand_creak", "crane_groan" }, { "hand_impact", "press_slam" }, { "gear_drop", "casing_concrete" }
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
