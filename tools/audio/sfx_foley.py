"""Bullet impacts, footsteps, movement, body, loot, containers and the soft UI sounds."""
import numpy as np

import params as P
from dsp import (SR, ad_env, biquad_peak, bp, click, exp_env, grains, hp, lp, mix, modal, noise, pad_to, place, rng,
                 saturate, shelf_low, silence, sine_sweep, space, stick_slip, sweep_bp_noise)


def _j(r, v, a):
    return v * (1 + r.uniform(-a, a))


# ---------- bullet impacts ----------

def impact(kind, seed):
    r = rng(seed)
    if kind == "concrete":
        L = 0.45
        tr = click(seed, 0.002, 1500, 14000) * 1.3
        chip = bp(noise(L, seed + 1), 1200, 7000) * ad_env(L, 0.0005, 0.012)
        dust = bp(noise(L, seed + 2), 600, 4000) * ad_env(L, 0.01, 0.07) * 0.18
        bits = grains(L, 120, seed + 3, 2000, 7000, 0.0006, 0.003, lambda t: np.exp(-t / 0.12), 0.6) * 0.35
        th = sine_sweep(L, 260, 120, 0.005) * exp_env(L, 0.012) * 0.3
        return space(mix(tr, chip, dust, bits, th), "outdoor", 0.15, seed + 9, 0.3)
    if kind == "metal":
        L = 0.7
        base = r.uniform(1700, 2600)
        ratios = [1.0, 1.58, 2.37, 3.11, 4.47]
        modes = [(base * k * r.uniform(0.98, 1.02), r.uniform(0.08, 0.25) / (1 + 0.3 * i), 1.0 / (1 + i * 0.6))
                 for i, k in enumerate(ratios)]
        ping = modal(L, modes, seed + 1, strike=0.0003)
        tr = click(seed, 0.0015, 2000, 15000) * 1.2
        return space(mix(tr, ping * 0.6), "outdoor", 0.12, seed + 9, 0.3)
    if kind == "wood":
        L = 0.4
        tr = click(seed, 0.002, 800, 9000) * 0.9
        thunk = modal(L, [(_j(r, 420, 0.1), 0.03, 1.0), (_j(r, 760, 0.1), 0.02, 0.6), (_j(r, 1350, 0.1), 0.012, 0.4)], seed + 1, 0.0005)
        body = lp(noise(L, seed + 2), 2500) * exp_env(L, 0.012) * 0.6
        splinter = grains(L, 160, seed + 3, 1500, 6000, 0.0005, 0.002, lambda t: np.exp(-t / 0.05), 0.3) * 0.4
        return space(mix(tr, thunk * 0.7, body, splinter), "outdoor", 0.12, seed + 9, 0.3)
    if kind == "dirt":
        L = 0.45
        th = saturate(sine_sweep(L, 180, 70, 0.01) * exp_env(L, 0.03, 0.001) * 1.4, 2) * 0.6
        thud = lp(noise(L, seed + 1), 900) * exp_env(L, 0.02) * 0.9
        spray = bp(noise(L, seed + 2), 500, 3500) * ad_env(L, 0.008, 0.08) * 0.25
        clods = grains(L, 140, seed + 3, 500, 2500, 0.001, 0.005, lambda t: 0 if t < 0.04 else np.exp(-(t - 0.04) / 0.12), 0.3) * 0.35
        return mix(th, thud, spray, clods)
    if kind == "grass":
        L = 0.4
        th = sine_sweep(L, 160, 70, 0.01) * exp_env(L, 0.025, 0.001) * 0.5
        thud = lp(noise(L, seed + 1), 700) * exp_env(L, 0.02) * 0.7
        swish = bp(noise(L, seed + 2), 1500, 7000) * ad_env(L, 0.01, 0.06) * 0.25
        blades = grains(L, 200, seed + 3, 2500, 8000, 0.0004, 0.0015, lambda t: np.exp(-t / 0.07), 0.2) * 0.3
        return mix(th, thud, swish, blades)
    if kind == "glass":
        L = 0.9
        tr = click(seed, 0.0015, 2500, 16000) * 1.0
        crack = hp(noise(L, seed + 1), 3000) * exp_env(L, 0.006) * 0.6
        out = pad_to(mix(tr, crack), L)
        # shards: many tiny high glass resonators falling over half a second
        for i in range(int(r.integers(14, 22))):
            f = r.uniform(3200, 9500)
            shard = modal(0.2, [(f, r.uniform(0.02, 0.07), 1.0), (f * r.uniform(1.4, 2.2), 0.02, 0.4)], seed + 10 + i, 0.0002)
            place(out, shard * r.uniform(0.1, 0.4) * np.exp(-i / 14), r.uniform(0.0, 0.08) + (i / 22) ** 1.6 * 0.45)
        return space(out, "outdoor", 0.1, seed + 9, 0.3)
    if kind == "flesh":
        # a hit marker that feels solid but is not gory: dull punch + fabric slap + a tiny tick for clarity
        L = 0.3
        punch = saturate(sine_sweep(L, 240, 110, 0.006) * exp_env(L, 0.016, 0.001) * 1.2, 1.5) * 0.7
        body = lp(noise(L, seed + 1), 1300) * ad_env(L, 0.0008, 0.02) * 1.0
        slap = bp(noise(L, seed + 2), 900, 3500) * ad_env(L, 0.0005, 0.008) * 0.45
        tick = modal(0.05, [(_j(r, 2600, 0.03), 0.006, 1.0)], seed + 3) * 0.18
        return mix(punch, biquad_peak(body, 300, 1.0, 4), slap, tick)
    raise ValueError(kind)


def whiz(seed):
    """A bullet passing close: band-limited rush with a doppler fall and a faint whistle."""
    r = rng(seed)
    L = 0.3
    x = sweep_bp_noise(L, r.uniform(3500, 4500), r.uniform(900, 1300), 3.0, seed, 1.0)
    t = np.arange(len(x)) / SR
    env = np.exp(-0.5 * ((t - 0.08) / 0.035) ** 2) + 0.25 * np.exp(-np.clip(t - 0.08, 0, None) / 0.06) * (t > 0.08)
    f = 3000 * np.exp(-t / 0.08) + 1100
    whistle = np.sin(2 * np.pi * np.cumsum(f) / SR) * env * 0.08
    return x * env + whistle


# ---------- footsteps ----------

def _contact(seed, surface, strength, length):
    """One contact of the foot (heel or toe): soft shoe thud + what the surface does."""
    p = P.SURFACES[surface]
    r = rng(seed)
    f, tau, amt = p["thud"]
    thud = sine_sweep(length, _j(r, f * 1.6, 0.1), _j(r, f, 0.08), 0.006) * exp_env(length, _j(r, tau, 0.15), 0.002)
    thud = saturate(thud * 1.3, 1.8) * amt
    shoe = lp(noise(length, seed + 1), 1800) * ad_env(length, 0.0015, 0.012) * 0.45  # rubber sole
    tex = surface_texture(surface, seed + 2, length) * 1.8
    return mix(thud, shoe, tex) * strength


def surface_texture(surface, seed, L):
    r = rng(seed)
    if surface == "grass":
        swish = bp(noise(L, seed), 1100, 4800) * ad_env(L, 0.012, 0.045) * 0.35
        blades = grains(L, 450, seed + 1, 1800, 6000, 0.0003, 0.0012, lambda t: np.exp(-t / 0.05), 0.15) * 0.45
        return mix(swish, blades)
    if surface == "dirt":
        crunch = bp(noise(L, seed), 350, 2500) * ad_env(L, 0.003, 0.025) * 0.55
        grit = grains(L, 380, seed + 1, 800, 4000, 0.0005, 0.002, lambda t: np.exp(-t / 0.04), 0.3) * 0.45
        return mix(crunch, grit)
    if surface == "gravel":
        stones = grains(L, 1100, seed + 1, 1400, 6000, 0.0006, 0.003, lambda t: np.exp(-t / 0.06), 0.65) * 0.7
        roll = bp(noise(L, seed), 700, 3500) * ad_env(L, 0.004, 0.04) * 0.3
        return mix(stones, roll)
    if surface == "concrete":
        tap = bp(noise(L, seed), 900, 4500) * ad_env(L, 0.0004, 0.007) * 0.8
        scuff = hp(noise(L, seed + 1), 3500) * ad_env(L, 0.01, 0.025) * 0.12
        grit = grains(L, 150, seed + 2, 3000, 9000, 0.0003, 0.001, lambda t: np.exp(-t / 0.03), 0.2) * 0.2
        return space(mix(tap, scuff, grit), "indoor", 0.08, seed + 3, 0.12)[: int(L * SR)]
    if surface == "wood":
        boards = modal(L, [(_j(r, 190, 0.1), 0.045, 1.0), (_j(r, 430, 0.1), 0.03, 0.6), (_j(r, 880, 0.1), 0.015, 0.35)], seed, 0.001)
        knock = bp(noise(L, seed + 1), 500, 3000) * ad_env(L, 0.0006, 0.006) * 0.5
        out = mix(boards * 0.45, knock)
        if r.uniform() < 0.25:  # now and then a board answers with a faint creak
            cr = stick_slip(0.12, 220, 160, seed + 2, 0.2)
            cr = bp(np.convolve(cr, np.exp(-np.arange(60) / 12.0))[: len(cr)], 500, 2000) * 0.15
            place(out, cr, 0.03)
        return out
    if surface == "metal":
        base = r.uniform(300, 420)
        plate = modal(L, [(base, 0.09, 1.0), (base * 2.31, 0.06, 0.6), (base * 3.93, 0.04, 0.4), (base * 5.7, 0.025, 0.3)], seed, 0.0008)
        return mix(plate * 0.35, bp(noise(L, seed + 1), 1500, 6000) * ad_env(L, 0.0005, 0.005) * 0.4)
    if surface == "sand":
        squish = lp(noise(L, seed), 2200) * ad_env(L, 0.012, 0.05) * 0.5
        grains_ = grains(L, 600, seed + 1, 1500, 5000, 0.0002, 0.0008, lambda t: np.exp(-t / 0.05), 0.1) * 0.25
        return mix(squish, grains_)
    raise ValueError(surface)


def footstep(surface, run, seed):
    p = P.SURFACES[surface]
    r = rng(seed)
    L = p["length"]
    gap = r.uniform(*(P.STEP["run_gap"] if run else P.STEP["walk_gap"]))
    out = silence(L + 0.05)
    place(out, _contact(seed, surface, 1.0, L), 0.0)
    place(out, _contact(seed + 50, surface, r.uniform(0.35, 0.55) if not run else r.uniform(0.2, 0.35), L * 0.8), gap)
    if run:
        out = shelf_low(out, 300, -1.5)  # running: brighter, more scuff
    if p["bright"]:
        out = shelf_low(out, 1200, -p["bright"])
    return lp(out, 8500)  # soft soles: nothing above ~9 kHz


# ---------- movement / body ----------

def cloth(seed, L=0.3):
    r = rng(seed)
    x = bp(noise(L, seed), 700, 5500)
    t = np.arange(len(x)) / SR
    mod = 0.55 + 0.45 * np.abs(np.sin(2 * np.pi * r.uniform(7, 13) * t + r.uniform(0, 3)))
    return x * mod * np.sin(np.pi * np.clip(t / L, 0, 1)) ** 1.5


def gear_rattle(seed, L=0.3, density=40):
    return grains(L, density, seed, 1500, 5000, 0.002, 0.008, None, 0.8) * 0.35


def dodge_roll(seed):
    r = rng(seed)
    L = 0.65
    out = silence(L)
    place(out, cloth(seed, 0.45) * 0.8, 0.0)
    place(out, sweep_bp_noise(0.35, 400, 1600, 2.0, seed + 1, 1.0) * np.sin(np.linspace(0, np.pi, int(0.35 * SR))) * 0.5, 0.0)
    shoulder = mix(lp(noise(0.12, seed + 2), 600) * exp_env(0.12, 0.02), sine_sweep(0.12, 140, 70, 0.01) * exp_env(0.12, 0.03) * 0.6)
    place(out, shoulder * 0.9, r.uniform(0.2, 0.26))
    place(out, gear_rattle(seed + 3, 0.3, 50), 0.18)
    scrape = bp(noise(0.2, seed + 4), 800, 4000) * ad_env(0.2, 0.03, 0.06) * 0.3
    place(out, scrape, 0.3)
    return out


def jump(seed):
    out = silence(0.35)
    place(out, cloth(seed, 0.25) * 0.7, 0.0)
    place(out, bp(noise(0.08, seed + 1), 500, 3000) * ad_env(0.08, 0.003, 0.02) * 0.6, 0.0)
    return out


def land(seed):
    out = silence(0.4)
    th = mix(saturate(sine_sweep(0.3, 160, 65, 0.01) * exp_env(0.3, 0.04) * 1.5, 2), lp(noise(0.3, seed), 700) * exp_env(0.3, 0.025))
    place(out, th, 0.0)
    place(out, gear_rattle(seed + 1, 0.2, 40), 0.01)
    place(out, cloth(seed + 2, 0.15) * 0.4, 0.0)
    return out


def player_hurt(seed):
    """Taking a hit: a body thud and a short breath pushed out (unvoiced, no scream)."""
    r = rng(seed)
    L = 0.5
    thud = mix(saturate(sine_sweep(L, 170, 75, 0.008) * exp_env(L, 0.05) * 1.6, 2.2), lp(noise(L, seed), 800) * exp_env(L, 0.025) * 0.8)
    breath = noise(0.25, seed + 1)
    breath = biquad_peak(bp(breath, 300, 3500), r.uniform(550, 700), 2.0, 8)
    breath = biquad_peak(breath, r.uniform(1100, 1300), 2.5, 6)
    breath *= ad_env(0.25, 0.015, 0.06) * 0.35
    out = pad_to(thud, L)
    place(out, breath, r.uniform(0.03, 0.05))
    place(out, gear_rattle(seed + 2, 0.15, 30) * 0.6, 0.0)
    return out


def body_fall(seed):
    r = rng(seed)
    L = 0.8
    out = silence(L)
    first = mix(saturate(sine_sweep(0.4, 150, 60, 0.01) * exp_env(0.4, 0.06) * 1.6, 2), lp(noise(0.4, seed), 700) * exp_env(0.4, 0.04))
    place(out, first, 0.0)
    place(out, first * 0.45, r.uniform(0.12, 0.18))  # second part of the body comes down
    place(out, gear_rattle(seed + 1, 0.4, 60), 0.02)
    place(out, cloth(seed + 2, 0.3) * 0.4, 0.0)
    return out


# ---------- loot / containers ----------

def rummage(seed):
    r = rng(seed)
    L = 0.7
    out = silence(L)
    t = 0.0
    while t < L - 0.12:
        d = r.uniform(0.05, 0.14)
        burst = cloth(seed + int(t * 1000), d) * r.uniform(0.4, 1.0)
        crinkle = grains(d, 600, seed + 7 + int(t * 1000), 2500, 8000, 0.0002, 0.0008, None, 0.1) * r.uniform(0.0, 0.5)
        place(out, mix(burst, crinkle), t)
        if r.uniform() < 0.3:
            place(out, modal(0.1, [(r.uniform(1500, 3500), 0.02, 1.0)], seed + int(t * 999)) * 0.15, t + d * 0.5)
        t += d * r.uniform(0.6, 1.1)
    return out


def pickup(seed):
    r = rng(seed)
    out = silence(0.35)
    place(out, cloth(seed, 0.2) * 0.7, 0.0)
    place(out, modal(0.2, [(r.uniform(1400, 2200), 0.03, 1.0), (r.uniform(3000, 4200), 0.02, 0.5)], seed + 1) * 0.35, 0.09)
    place(out, lp(noise(0.05, seed + 2), 1500) * exp_env(0.05, 0.008) * 0.5, 0.09)
    return out


def creak(seed, L, f0, f1, res=(450, 900, 1600)):
    r = rng(seed)
    pulses = stick_slip(L, f0, f1, seed, 0.18)
    ir = np.exp(-np.arange(200) / 40.0) * np.sin(np.arange(200) * 2 * np.pi * res[0] / SR)
    x = np.convolve(pulses, ir)[: len(pulses)]
    for f in res:
        x = biquad_peak(x, f * r.uniform(0.95, 1.05), 4.0, 9)
    t = np.arange(len(x)) / SR
    return bp(x, 200, 5000) * np.sin(np.pi * np.clip(t / L, 0, 1)) ** 0.7


def crate_open(seed):
    r = rng(seed)
    out = silence(0.9)
    place(out, mix(click(seed, 0.002, 1500, 8000), modal(0.06, [(r.uniform(2400, 3000), 0.01, 1.0)], seed + 1) * 0.6), 0.0, 0.8)  # latch
    place(out, creak(seed + 2, 0.38, 110, 60) * 0.5, 0.05)
    lid = mix(lp(noise(0.25, seed + 3), 900) * exp_env(0.25, 0.03), modal(0.25, [(r.uniform(150, 220), 0.06, 0.8), (r.uniform(420, 520), 0.03, 0.4)], seed + 4))
    place(out, lid * 0.8, 0.45)
    return out


def door_creak(seed):
    out = silence(1.3)
    place(out, click(seed, 0.002, 1500, 8000) * 0.6, 0.0)
    place(out, creak(seed + 1, 1.0, 70, 35, (330, 700, 1250)) * 0.6, 0.05)
    return out


# ---------- soft tonal: chimes, UI, alarms ----------

def mallet(f, L, seed, bright=1.0):
    """Soft wooden-mallet bell (kalimba-ish): inharmonic partials, fast-decaying highs. Gentle, not a beep."""
    r = rng(seed)
    modes = [(f, 0.35, 1.0), (f * 2.76, 0.09, 0.25 * bright), (f * 5.4, 0.035, 0.1 * bright), (f * 0.5, 0.2, 0.08)]
    x = modal(L, [(a * r.uniform(0.998, 1.002), b, c) for a, b, c in modes], seed, strike=0.002)
    return mix(x, lp(noise(0.02, seed + 1), 2000) * exp_env(0.02, 0.003) * 0.15)


def ui_tap(seed):
    r = rng(seed)
    x = modal(0.06, [(r.uniform(1700, 1900), 0.008, 1.0), (r.uniform(3800, 4200), 0.004, 0.3)], seed, 0.0003)
    return mix(x, lp(noise(0.01, seed + 1), 3000) * exp_env(0.01, 0.0015) * 0.4)


def ui_confirm(seed):
    out = silence(0.5)
    place(out, mallet(659.3, 0.45, seed), 0.0)
    place(out, mallet(987.8, 0.4, seed + 1) * 0.7, 0.06)
    return out


def reveal(seed):
    out = silence(0.9)
    place(out, mallet(784.0, 0.8, seed), 0.0)
    place(out, mallet(1174.7, 0.7, seed + 1) * 0.55, 0.07)
    place(out, mallet(1568.0, 0.6, seed + 2) * 0.3, 0.14)
    return out


def streak(seed):
    out = silence(0.7)
    place(out, mallet(523.3, 0.5, seed), 0.0)
    place(out, mallet(784.0, 0.6, seed + 1) * 0.8, 0.09)
    return out


def extract_beep(seed):
    """A soft radio-ish double pip through a tiny speaker: band-limited, round, quiet."""
    out = silence(0.45)
    for i, at in enumerate((0.0, 0.16)):
        L = 0.1
        t = np.arange(int(L * SR)) / SR
        tone = (np.sin(2 * np.pi * 1320 * t) + 0.3 * np.sin(2 * np.pi * 2640 * t)) * np.sin(np.pi * t / L) ** 2
        place(out, bp(tone, 600, 3500), at, 1.0 if i == 0 else 0.8)
    return out


def heartbeat(seed):
    out = silence(0.6)
    for at, a in ((0.0, 1.0), (0.19, 0.7)):
        beat = mix(sine_sweep(0.25, 90, 52, 0.02) * ad_env(0.25, 0.006, 0.05),
                   lp(noise(0.25, seed + int(at * 100)), 300) * ad_env(0.25, 0.004, 0.03) * 0.5)
        place(out, saturate(beat * 1.4, 1.6) * a, at)
    return out
