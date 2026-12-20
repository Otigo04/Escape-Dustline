"""Renders every Dustline sound effect into Assets/_Project/Audio/Sfx and writes the loudness report.

    python tools/audio/build_all.py                 # all sounds
    python tools/audio/build_all.py --only shot_    # just ids that start with shot_
    python tools/audio/build_all.py --spectro DIR   # also spectrogram PNGs (one per id)

File naming: <Folder>/<id>_<NN>.wav. Unity's SoundLibraryBuilder groups the files by id (the part before _NN),
the folder is the category. Deterministic: same params -> same files.
"""
import os
import sys

import numpy as np
from scipy.io import wavfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import params as P  # noqa: E402
import sfx_foley as F  # noqa: E402
import sfx_weapons as W  # noqa: E402
from analyze import measure, spectrogram_png  # noqa: E402
from dsp import SR, finish, rng  # noqa: E402

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Audio", "Sfx")
REPORT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "loudness_report.md")


def catalog():
    """(folder, id, level key, variations, generator(seed) -> signal)"""
    items = []
    V = P.VARIATIONS
    for kind in P.SHOTS:
        items.append(("Weapons", f"shot_{kind}", "shot", V["shot"], lambda s, k=kind: W.gun_shot(k, s)))
        items.append(("Weapons", f"shot_{kind}_far", "shot_far", V["shot_far"], lambda s, k=kind: W.far_version(W.gun_dry(k, s), s)))
    for kind in P.ENERGY:
        items.append(("Weapons", f"shot_{kind}", "shot", V["shot"], lambda s, k=kind: W.energy_shot(k, s)))
        items.append(("Weapons", f"shot_{kind}_far", "shot_far", V["shot_far"], lambda s, k=kind: W.far_version(W.energy_dry(k, s), s)))
    items += [
        ("Weapons", "explosion", "explosion", 3, W.explosion),
        ("Weapons", "explosion_far", "explosion_far", 3, W.explosion_far),
        ("Weapons", "reload_mag_out", "handling", 3, W.mag_out),
        ("Weapons", "reload_mag_in", "handling", 3, W.mag_in),
        ("Weapons", "reload_slide", "handling", 3, W.slide_rack),
        ("Weapons", "reload_bolt", "handling", 3, W.bolt_charge),
        ("Weapons", "reload_shell", "handling", 4, W.shell_insert),
        ("Weapons", "reload_pump", "handling", 2, W.pump),
        ("Weapons", "reload_cell_out", "handling", 2, W.cell_out),
        ("Weapons", "reload_cell_in", "handling", 2, W.cell_in),
        ("Weapons", "dry_fire", "handling", 3, W.dry_fire),
        ("Weapons", "weapon_swap", "handling", 3, W.weapon_swap),
        ("Weapons", "grenade_pin", "handling", 2, W.grenade_pin),
        ("Weapons", "grenade_throw", "movement", 3, W.throw_whoosh),
        ("Weapons", "grenade_bounce", "handling", 3, W.grenade_bounce),
        ("Weapons", "flashlight_click", "handling", 2, W.flashlight_click),
    ]
    for surface in ("concrete", "dirt", "grass"):
        items.append(("Weapons", f"casing_{surface}", "casing", V["casing"], lambda s, k=surface: W.casing(s, k)))
    for kind in P.IMPACTS:
        items.append(("Impacts", f"impact_{kind}", "impact_flesh" if kind == "flesh" else "impact", V["impact"],
                      lambda s, k=kind: F.impact(k, s)))
    items.append(("Impacts", "bullet_whiz", "whiz", 4, F.whiz))
    for surface in P.SURFACES:
        for run in (False, True):
            gait = "run" if run else "walk"
            items.append(("Footsteps", f"step_{surface}_{gait}", f"footstep_{gait}", V["footstep"],
                          lambda s, k=surface, r=run: F.footstep(k, r, s)))
    items += [
        ("Foley", "dodge_roll", "movement", 4, F.dodge_roll),
        ("Foley", "cloth", "movement", 4, lambda s: F.cloth(s, 0.3)),
        ("Foley", "jump", "movement", 3, F.jump),
        ("Foley", "land", "movement", 3, F.land),
        ("Foley", "player_hurt", "body", 4, F.player_hurt),
        ("Foley", "body_fall", "body", 3, F.body_fall),
        ("Foley", "loot_rummage", "loot", 4, F.rummage),
        ("Foley", "loot_pickup", "loot", 3, F.pickup),
        ("Foley", "crate_open", "container", 3, F.crate_open),
        ("Foley", "door_creak", "container", 2, F.door_creak),
        ("Foley", "heartbeat", "heartbeat", 1, F.heartbeat),
        ("UI", "ui_tap", "ui", 3, F.ui_tap),
        ("UI", "ui_confirm", "ui", 2, F.ui_confirm),
        ("UI", "loot_reveal", "ui", 2, F.reveal),
        ("UI", "kill_streak", "ui", 2, F.streak),
        ("UI", "extract_beep", "ui", 1, F.extract_beep),
    ]
    return items


def seed_of(name, i):
    return (sum(ord(c) * (k + 1) for k, c in enumerate(name)) * 7919 + i * 104729) % (2 ** 31)


def write_wav(path, x):
    data = np.clip(np.round(x * 32767), -32768, 32767).astype(np.int16)
    wavfile.write(path, SR, data)


def main():
    only = sys.argv[sys.argv.index("--only") + 1] if "--only" in sys.argv else None
    spectro = sys.argv[sys.argv.index("--spectro") + 1] if "--spectro" in sys.argv else None
    written = set()
    rows = []
    for folder, sid, level, count, gen in catalog():
        if only and not sid.startswith(only):
            continue
        os.makedirs(os.path.join(OUT, folder), exist_ok=True)
        stats = []
        for i in range(count):
            seed = seed_of(sid, i)
            spread = rng(seed + 999).uniform(0, P.LEVEL_SPREAD_DB)
            x = finish(gen(seed), P.LEVELS[level] - spread)
            if level in P.LUFS_TARGET:
                gain_db = P.LUFS_TARGET[level] - spread - measure(x, SR)["lufs_m"]
                current_peak = P.LEVELS[level] - spread
                wanted_peak = min(current_peak + gain_db, P.LEVELS[level] + P.PEAK_HEADROOM_DB)
                x = x * 10 ** ((wanted_peak - current_peak) / 20)
            path = os.path.join(OUT, folder, f"{sid}_{i + 1:02d}.wav")
            write_wav(path, x)
            written.add(os.path.normpath(path))
            stats.append(measure(x, SR))
            if spectro and i == 0:
                os.makedirs(spectro, exist_ok=True)
                spectrogram_png(x, SR, os.path.join(spectro, sid + ".png"), sid)
        rows.append((folder, sid, level, count, stats))
        m = stats[0]
        print(f"{sid:24s} x{count}  peak {max(s['peak_db'] for s in stats):6.1f}  M {np.mean([s['lufs_m'] for s in stats]):6.1f}"
              f"  cent {np.mean([s['centroid'] for s in stats]):6.0f}  {m['dur']:.2f}s")

    if not only:
        # remove files that the catalog no longer makes (and their .meta)
        for root, _, files in os.walk(OUT):
            for name in files:
                p = os.path.normpath(os.path.join(root, name))
                if name.endswith(".wav") and p not in written:
                    os.remove(p)
                    if os.path.exists(p + ".meta"):
                        os.remove(p + ".meta")
        write_report(rows)


def write_report(rows):
    lines = ["# Loudness report (generated by build_all.py, do not edit)", "",
             "Peak = loudest sample (dBFS), M = max momentary loudness (LUFS, 400 ms, BS.1770), "
             "Centroid = spectral centre (Hz, brightness).", "",
             "| Category | Id | n | Peak max | M avg | Centroid | Length |", "|---|---|---|---|---|---|---|"]
    for folder, sid, level, count, stats in rows:
        lines.append(f"| {folder} | {sid} | {count} | {max(s['peak_db'] for s in stats):.1f} | "
                     f"{np.mean([s['lufs_m'] for s in stats]):.1f} | {np.mean([s['centroid'] for s in stats]):.0f} | "
                     f"{np.mean([s['dur'] for s in stats]):.2f}s |")
    with open(REPORT, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
