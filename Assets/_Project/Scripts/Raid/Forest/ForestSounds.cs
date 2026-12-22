using System.Collections.Generic;
using Dustline.Audio;
using UnityEngine;

namespace Dustline.Raid
{
    // The sounds of the forest (SOUND-LISTE.md). Until a recording is there, an older sound takes its place.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestSounds
    {
        static readonly Dictionary<string, string> standIns = new Dictionary<string, string>
        {
            { "ice_crack", "electric_crackle" }, { "ice_break", "press_slam" }, { "ice_splash", "sprinkler" }, { "ice_freeze", "steam_hiss" },
            { "trap_snap", "press_lever" }, { "trap_net", "grenade_throw" }, { "trap_creak", "crane_groan" }, { "trap_log", "press_slam" },
            { "sled_ride", "storm_gust" }, { "sled_hit", "body_fall" }, { "gondola_bell", "furnace_bell" }, { "gondola_run", "crane_groan" },
            { "stag_call", "loot_reveal" }, { "whiteout_wind", "storm_gust" }, { "wolf_howl", "storm_siren" }, { "market_music", "loot_reveal" },
            { "market_lights", "power_up" }, { "season_flare", "grenade_throw" }, { "season_horn", "train_horn" }
        };

        // every name the code asks for, and what is played until it is recorded
        public static IReadOnlyDictionary<string, string> StandIns => standIns;

        static string Pick(string id)
        {
            AudioService service = AudioService.Instance;
            return service == null || service.Find(id) != null || !standIns.TryGetValue(id, out string other) ? id : other;
        }

        public static void Play(string id, Vector3 at, float volume = 1f, float pitch = 1f) => Sfx.Play(Pick(id), at, volume, pitch);

        public static void PlayFlat(string id, float volume = 1f, float pitch = 1f) => Sfx.PlayFlat(Pick(id), volume, pitch);
    }
}
