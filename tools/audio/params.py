"""All knobs for Dustline's sound effects in one place.

Change a value, run `python tools/audio/build_all.py`, Unity re-imports the WAVs and rebuilds the sound library.

LEVELS: the peak (dBFS) every file of a group is normalized to. This is the loudness plan:
shots are the loudest thing in the game and still sit at -14 dBFS, so there is plenty of headroom and
nothing ever feels loud, even with several sounds at once. Runtime volumes (AudioService) only scale down.
"""

# ---------- loudness plan (peak dBFS after normalization) ----------
LEVELS = {
    "shot": -14.0,        # player / close gun shots
    "shot_far": -22.0,    # distant gunfire (enemies far away)
    "explosion": -14.0,
    "explosion_far": -22.0,
    "impact": -20.0,      # bullet hits (world)
    "impact_flesh": -19.0,
    "whiz": -24.0,
    "handling": -24.0,    # reload parts, swap, pin, dry fire
    "casing": -30.0,
    "footstep_walk": -30.0,
    "footstep_run": -27.0,
    "movement": -26.0,    # dodge roll, jump, land, cloth
    "body": -22.0,        # player hurt thud, body fall
    "loot": -28.0,        # rummage, pickup
    "container": -24.0,   # crate lid, door creak
    "ui": -28.0,          # taps, chimes
    "heartbeat": -26.0,
}

# Groups whose files are matched by loudness (max momentary LUFS) instead of peak, so a peaky concrete step is not
# quieter to the ear than a soft grass step. The peak may then rise at most PEAK_HEADROOM_DB above LEVELS.
LUFS_TARGET = {
    "footstep_walk": -50.0,
    "footstep_run": -48.0,
    "impact": -41.0,
}
PEAK_HEADROOM_DB = 3.0

# Per variation the peak is lowered by a random amount up to this (dB), so variations differ slightly in level too.
LEVEL_SPREAD_DB = 1.0

VARIATIONS = {
    "shot": 5,
    "shot_far": 4,
    "impact": 5,
    "footstep": 8,
    "casing": 4,
    "default": 4,
}

# ---------- gun shots ----------
# body_tau: decay of the noise body (s). body_lp: start/end of the gliding low-pass (Hz).
# formants: (freq Hz, Q, gain dB) resonances of chamber/barrel. thump: (start Hz, end Hz, sweep tau, decay tau, amount).
# crack: supersonic N-wave amount (rifles). mech: (delay s, amount) action/bolt clack after the shot.
# tail: room reflections (outdoor IR) wet amount. length: clip length (s).
SHOTS = {
    "pistol":   dict(body_tau=0.022, body_lp=(9000, 1400), formants=[(950, 1.6, 7), (2600, 2.5, 4)],
                     thump=(210, 78, 0.012, 0.022, 0.41), crack=0.0, mech=(0.035, 0.30), tail=0.22, length=0.55,
                     transient=0.8),
    "revolver": dict(body_tau=0.034, body_lp=(8000, 1000), formants=[(720, 1.4, 8), (2200, 2.2, 4)],
                     thump=(180, 62, 0.014, 0.035, 0.64), crack=0.15, mech=(0.0, 0.0), tail=0.28, length=0.8,
                     transient=0.9),
    "smg":      dict(body_tau=0.016, body_lp=(9500, 1700), formants=[(1150, 1.8, 6), (3100, 2.6, 4)],
                     thump=(230, 90, 0.01, 0.016, 0.34), crack=0.0, mech=(0.022, 0.22), tail=0.18, length=0.42,
                     transient=0.7),
    "rifle":    dict(body_tau=0.03, body_lp=(11000, 1200), formants=[(820, 1.5, 7), (2400, 2.4, 5)],
                     thump=(190, 66, 0.012, 0.030, 0.52), crack=0.55, mech=(0.03, 0.25), tail=0.26, length=0.7,
                     transient=0.85),
    "lmg":      dict(body_tau=0.034, body_lp=(10000, 1000), formants=[(700, 1.4, 8), (2100, 2.2, 5)],
                     thump=(175, 58, 0.013, 0.035, 0.64), crack=0.5, mech=(0.028, 0.28), tail=0.28, length=0.6,
                     transient=0.85),
    "shotgun":  dict(body_tau=0.05, body_lp=(7000, 700), formants=[(560, 1.2, 9), (1700, 2.0, 4)],
                     thump=(160, 50, 0.016, 0.045, 0.75), crack=0.0, mech=(0.0, 0.0), tail=0.32, length=0.95,
                     transient=0.8),
    "sawedoff": dict(body_tau=0.06, body_lp=(7500, 650), formants=[(480, 1.1, 10), (1500, 1.8, 5)],
                     thump=(150, 46, 0.018, 0.050, 0.83), crack=0.0, mech=(0.0, 0.0), tail=0.34, length=1.0,
                     transient=0.9),
    "sniper":   dict(body_tau=0.045, body_lp=(12000, 900), formants=[(640, 1.3, 8), (2000, 2.2, 5)],
                     thump=(170, 52, 0.015, 0.050, 0.75), crack=0.9, mech=(0.0, 0.0), tail=0.36, length=1.15,
                     transient=1.0),
}

ENERGY = {
    "energy":  dict(chirp=(3400, 420, 0.03), fm_ratio=1.41, fm_index=3.0, crackle=0.35, thump=(140, 70, 0.01, 0.025, 0.30),
                    ring=[(1870, 0.05, 0.12), (2930, 0.035, 0.08)], tail=0.2, length=0.6),
    "railgun": dict(chirp=(5200, 260, 0.06), fm_ratio=2.76, fm_index=4.5, crackle=0.6, thump=(160, 48, 0.015, 0.060, 0.75),
                    ring=[(2210, 0.35, 0.22), (3480, 0.25, 0.15), (5120, 0.18, 0.1)], tail=0.3, length=1.2),
}

# Distant version: low-pass (air absorbs highs), delay before the sound, far IR wet amount.
FAR = dict(lp=1700, delay=0.012, wet=0.55)

# ---------- footsteps ----------
# heel/toe: gap between heel strike and toe roll (s). thud: (Hz, decay tau, amount).
# texture: what the surface adds (see sfx_foley.surface_texture). bright: high-shelf tilt (dB).
SURFACES = {
    "grass":    dict(thud=(119, 0.013, 0.17), texture="grass", bright=0, length=0.32),
    "dirt":     dict(thud=(133, 0.010, 0.21), texture="dirt", bright=0, length=0.26),
    "gravel":   dict(thud=(140, 0.009, 0.16), texture="gravel", bright=2, length=0.3),
    "concrete": dict(thud=(154, 0.007, 0.19), texture="concrete", bright=2, length=0.24),
    "wood":     dict(thud=(182, 0.015, 0.24), texture="wood", bright=0, length=0.3),
    "metal":    dict(thud=(168, 0.010, 0.16), texture="metal", bright=1, length=0.42),
    "sand":     dict(thud=(112, 0.015, 0.14), texture="sand", bright=-3, length=0.34),
}
STEP = dict(walk_gap=(0.055, 0.085), run_gap=(0.028, 0.045), run_gain_db=2.5)

# ---------- impacts ----------
IMPACTS = ["concrete", "metal", "wood", "dirt", "grass", "glass", "flesh"]
