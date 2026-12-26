using System;
using System.Collections.Generic;

namespace Dustline.Audio
{
    // Every sound the code asks for. A file "<id>_01.wav" (or .ogg, .mp3) in the folder of its category is enough to
    // hear it; a missing sound is simply silent. The shopping list with descriptions is
    // Icon Dump/Anforderungen/SOUND-LISTE.md, a test keeps both in step.
    public static class SoundIds
    {
        static readonly string[] Fixed =
        {
            "bullet_whiz", "explosion", "explosion_far", "dry_fire", "weapon_swap", "grenade_pin", "grenade_throw",
            "reload_mag_out", "reload_mag_in", "reload_slide", "reload_bolt", "reload_shell", "reload_pump",
            "reload_cell_out", "reload_cell_in", "casing_concrete", "casing_dirt", "casing_grass", "impact_flesh",
            "impact_glass", "player_hurt", "body_fall", "crate_open", "loot_reveal", "loot_rare", "loot_epic", "loot_legendary", "crate_reveal", "loot_rummage", "heartbeat",
            "kill_streak", "dodge_roll", "ui_tap", "door_locked", "key_unlock", "door_open", "sting_extracted", "fort_radio", StartSting.Id,
            "smoke_hiss", "flashbang_bang", "decoy_ring", "mine_arm", "charge_beep", "sticky_attach"
        };

        public static readonly string[] ShotKinds =
            { "pistol", "revolver", "smg", "rifle", "lmg", "shotgun", "sawedoff", "sniper", "energy", "railgun" };

        // guns that take a suppressor (Loot.WeaponFit)
        public static readonly string[] SuppressedKinds = { "pistol", "smg", "rifle", "sniper" };

        public static string Suppressed(string kind) => "shot_" + kind + "_suppressed";

        public static List<string> Effects()
        {
            var ids = new List<string>(Fixed);
            foreach (string kind in ShotKinds)
            {
                ids.Add("shot_" + kind);
                ids.Add("shot_" + kind + "_far");
            }

            foreach (string kind in SuppressedKinds)
                ids.Add(Suppressed(kind));

            foreach (Surface s in (Surface[])Enum.GetValues(typeof(Surface)))
                foreach (string id in new[] { FootstepTracker.StepId(s, false), FootstepTracker.StepId(s, true), Sfx.ImpactIdFor(s) })
                    if (!ids.Contains(id))
                        ids.Add(id);
            return ids;
        }

        public static List<string> Loops()
        {
            var ids = new List<string>();
            foreach (MusicMood mood in (MusicMood[])Enum.GetValues(typeof(MusicMood)))
                if (mood != MusicMood.None)
                    ids.Add(MusicDirector.TrackId(mood));
            ids.AddRange(MusicDirector.Ambiences);
            return ids;
        }
    }
}
