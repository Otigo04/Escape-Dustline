"""Gun shots, energy weapons, explosions and weapon handling."""
import numpy as np

import params as P
from dsp import (SR, ad_env, biquad_peak, bp, click, exp_env, fade, grains, hp, lp, mix, modal, n_wave, noise,
                 pad_to, place, rng, saturate, shelf_low, silence, sine_sweep, space, stick_slip, sweep_bp_noise,
                 sweep_lp)


def _jit(r, v, amount):
    return v * (1 + r.uniform(-amount, amount))


# ---------- gunpowder shots ----------

def gun_dry(kind, seed):
    """Dry (no room) shot: transient + body + thump + crack + mechanism."""
    p = P.SHOTS[kind]
    r = rng(seed)
    length = p["length"]

    # 1) transient: 1-3 ms broadband snap of the muzzle blast front
    tr = click(seed + 1, length=r.uniform(0.0012, 0.0025), lo=1200, hi=15000) * 1.4 * p["transient"]

    # 2) body: noise burst, fast exponential decay, brightness glides down, barrel/chamber formants
    tau = _jit(r, p["body_tau"], 0.12)
    body = noise(length, seed + 2) * ad_env(length, 0.0006, tau)
    # a slower second stage of the blast (gas venting) a few ms later
    body += noise(length, seed + 3) * ad_env(length, 0.004, tau * 2.6) * 0.22
    f0, f1 = p["body_lp"]
    body = sweep_lp(body, _jit(r, f0, 0.1), _jit(r, f1, 0.1), tau * 1.5)
    for f, q, g in p["formants"]:
        body = biquad_peak(body, _jit(r, f, 0.05), q, g)
    body = hp(body, 70)

    # 3) low thump: falling sine, saturated so phones (no sub bass) still hear its harmonics
    fs, fe, sw, dec, amt = p["thump"]
    th = sine_sweep(length, _jit(r, fs, 0.06), _jit(r, fe, 0.05), sw) * exp_env(length, _jit(r, dec, 0.1), 0.0015)
    th = saturate(th * 1.3, 1.6) * amt
    # the low end of a real blast is a broadband pressure pulse, not a tone: low-passed noise punch
    th = th + lp(noise(length, seed + 7), 300) * ad_env(length, 0.0008, dec * 0.6) * amt * 0.9

    # 4) supersonic crack (rifles): an N-wave right at the start
    parts = [tr, body * 0.9, th]
    if p["crack"] > 0:
        nw = n_wave(r.uniform(0.00035, 0.0006), seed) * p["crack"] * 1.2
        parts.append(nw)

    dry = mix(*[pad_to(x, length) for x in parts])

    # 5) mechanism: the action cycles (slide / bolt carrier) a few ms after the shot
    delay, mech_amt = p["mech"]
    if mech_amt > 0:
        clack = mix(modal(0.05, [(_jit(r, 2900, 0.08), 0.006, 1.0), (_jit(r, 4700, 0.08), 0.004, 0.6),
                                 (_jit(r, 1700, 0.1), 0.008, 0.5)], seed + 5),
                    click(seed + 6, 0.0015, 2000, 9000) * 0.8)
        place(dry, clack * mech_amt * 0.5, delay * (1 + r.uniform(-0.1, 0.1)))
    return dry


def gun_shot(kind, seed, indoor=False):
    dry = gun_dry(kind, seed)
    out = space(dry, "indoor" if indoor else "outdoor", P.SHOTS[kind]["tail"], seed + 11)
    return fade(out, 0.0003, 0.04)


# ---------- energy weapons ----------

def energy_dry(kind, seed):
    p = P.ENERGY[kind]
    r = rng(seed)
    length = p["length"]
    t = np.arange(int(length * SR)) / SR

    # a falling FM chirp: carrier glides down, modulator at an inharmonic ratio gives a buzzy, plasma-like edge
    f_start, f_end, tau = p["chirp"]
    f_start, f_end = _jit(r, f_start, 0.06), _jit(r, f_end, 0.06)
    fc = f_end + (f_start - f_end) * np.exp(-t / tau)
    idx = p["fm_index"] * np.exp(-t / (tau * 2))
    ph_c = 2 * np.pi * np.cumsum(fc) / SR
    ph_m = 2 * np.pi * np.cumsum(fc * p["fm_ratio"]) / SR
    chirp = np.sin(ph_c + idx * np.sin(ph_m)) * ad_env(length, 0.001, tau * 1.5)
    chirp = lp(chirp, 7000)

    # crackle: discharge sparks, noise gated by random micro bursts
    cr = grains(length, 900, seed + 2, 1800, 9000, 0.0003, 0.0015, amp_curve=lambda x: np.exp(-x / 0.06), tonal=0.2)
    cr += noise(length, seed + 3) * exp_env(length, 0.012, 0.0004) * 0.6
    cr = hp(cr, 1200) * p["crackle"]

    fs, fe, sw, dec, amt = p["thump"]
    th = saturate(sine_sweep(length, fs, fe, sw) * exp_env(length, dec, 0.002) * 1.5, 2.0) * amt

    ring = modal(length, [(_jit(r, f, 0.03), tau_r, a) for f, tau_r, a in p["ring"]], seed + 4, strike=0.002)

    # air: a soft filtered rush that follows the bolt
    air = lp(noise(length, seed + 5), 2500) * ad_env(length, 0.003, 0.06) * 0.25

    return mix(chirp * 0.55, cr, th, ring, air)


def energy_shot(kind, seed):
    out = space(energy_dry(kind, seed), "outdoor", P.ENERGY[kind]["tail"], seed + 11)
    return fade(out, 0.0003, 0.04)


# ---------- distant versions ----------

def far_version(dry, seed):
    """Distant fire: highs eaten by the air, a little delay, more of the landscape answering."""
    x = lp(dry, P.FAR["lp"], 2)
    x = lp(x, P.FAR["lp"] * 1.6, 1)
    x = biquad_peak(x, 180, 0.8, 3)
    out = space(x, "far", P.FAR["wet"], seed + 21, 1.1)
    out = np.concatenate([np.zeros(int(P.FAR["delay"] * SR)), out])
    return fade(out, 0.002, 0.08)


# ---------- explosions ----------

def explosion_dry(seed):
    r = rng(seed)
    L = 2.2
    # initial crack
    tr = click(seed + 1, 0.003, 800, 12000) * 1.2
    # boom: very low falling sine, saturated
    boom = sine_sweep(L, _jit(r, 120, 0.05), _jit(r, 42, 0.05), 0.05) * ad_env(L, 0.004, _jit(r, 0.16, 0.1))
    boom = saturate(boom * 1.8, 2.0) * 0.8
    # broadband blast with a closing low-pass
    blast = noise(L, seed + 2) * ad_env(L, 0.002, 0.22)
    blast = sweep_lp(blast, 7000, 350, 0.12)
    blast = biquad_peak(blast, 300, 0.9, 5)
    # rumble: brown noise slow decay
    tail_fade = np.clip((L - np.arange(int(L * SR)) / SR) / 0.6, 0, 1)
    rumble = lp(noise(L, seed + 3, "brown"), 220) * ad_env(L, 0.02, 0.45) * 1.6 * tail_fade
    # debris: dirt and small stones raining back down, sparser over time
    deb = grains(L, 260, seed + 4, 700, 6000, 0.001, 0.006,
                 amp_curve=lambda t: 0.0 if t < 0.15 else np.exp(-(t - 0.15) / 0.5), tonal=0.4)
    deb = hp(deb, 400) * 0.4
    grit = hp(noise(L, seed + 5), 1500) * ad_env(L, 0.08, 0.35) * 0.05
    return mix(tr, boom, blast * 0.8, rumble * 0.5, deb, grit)


def explosion(seed):
    return fade(space(explosion_dry(seed), "outdoor", 0.3, seed + 9, 0.8), 0.0003, 0.15)


def explosion_far(seed):
    return far_version(explosion_dry(seed), seed)


# ---------- handling ----------

def _metal_clack(seed, base=2400, length=0.08, damp=1.0):
    r = rng(seed)
    modes = [(_jit(r, base, 0.1), 0.012 * damp, 1.0), (_jit(r, base * 1.73, 0.1), 0.008 * damp, 0.7),
             (_jit(r, base * 2.61, 0.1), 0.005 * damp, 0.5), (_jit(r, base * 0.52, 0.1), 0.015 * damp, 0.4)]
    return mix(modal(length, modes, seed), click(seed + 1, 0.0015, 1500, 10000) * 0.9)


def _plastic_thock(seed, base=900, length=0.06):
    r = rng(seed)
    body = lp(noise(length, seed), 3500) * exp_env(length, 0.006)
    res = modal(length, [(_jit(r, base, 0.08), 0.01, 0.6), (_jit(r, base * 2.3, 0.1), 0.006, 0.3)], seed + 2)
    return mix(body * 0.8, res)


def _cloth(seed, length=0.25, lo=600, hi=5000, attack=0.05, tau=0.08):
    x = bp(noise(length, seed), lo, hi) * ad_env(length, attack, tau)
    return x * (0.6 + 0.4 * np.abs(np.sin(np.arange(len(x)) / SR * 2 * np.pi * rng(seed).uniform(9, 16))))


def mag_out(seed):
    # magazine release click, then the mag slides out of the well (friction)
    out = silence(0.3)
    place(out, _metal_clack(seed, 3100, 0.05), 0.0, 0.8)
    slide = bp(noise(0.14, seed + 3), 1500, 6000) * ad_env(0.14, 0.02, 0.05) * 0.35
    place(out, slide, 0.03)
    place(out, _plastic_thock(seed + 4, 700), 0.13, 0.5)
    return out


def mag_in(seed):
    out = silence(0.25)
    slide = bp(noise(0.08, seed + 3), 1200, 5000) * ad_env(0.08, 0.03, 0.03) * 0.3
    place(out, slide, 0.0)
    place(out, _metal_clack(seed, 2200, 0.08), 0.07, 1.0)  # seated: firm click
    place(out, _plastic_thock(seed + 4, 520), 0.072, 0.7)
    return out


def slide_rack(seed):
    # pistol slide back (scrape) and forward (snap)
    out = silence(0.3)
    place(out, bp(noise(0.06, seed), 2000, 8000) * ad_env(0.06, 0.005, 0.02) * 0.5, 0.0)
    place(out, _metal_clack(seed + 1, 2700, 0.06), 0.05, 0.7)
    place(out, _metal_clack(seed + 2, 1900, 0.09), 0.12, 1.0)
    return out


def bolt_charge(seed):
    # rifle charging handle: pull (spring scrape), release (heavy forward slam)
    out = silence(0.36)
    pull = bp(noise(0.1, seed), 1500, 7000) * ad_env(0.1, 0.03, 0.03) * 0.45
    pull += stick_slip_res(seed + 3, 0.1) * 0.25
    place(out, pull, 0.0)
    place(out, _metal_clack(seed + 1, 2300, 0.06), 0.09, 0.6)
    slam = mix(_metal_clack(seed + 2, 1500, 0.12, 1.4), lp(noise(0.05, seed + 4), 900) * exp_env(0.05, 0.008) * 0.8)
    place(out, slam, 0.17, 1.0)
    return out


def stick_slip_res(seed, length):
    s = stick_slip(length, 900, 600, seed, 0.3)
    return bp(np.convolve(s, np.exp(-np.arange(40) / 8.0))[: len(s)], 1500, 5000)


def shell_insert(seed):
    # a shotgun shell pushed into the tube: plastic/brass rub, then a click of the follower
    out = silence(0.2)
    place(out, bp(noise(0.06, seed), 900, 4000) * ad_env(0.06, 0.02, 0.02) * 0.5, 0.0)
    place(out, _plastic_thock(seed + 1, 1100, 0.05), 0.045, 0.8)
    place(out, _metal_clack(seed + 2, 3300, 0.04, 0.7), 0.05, 0.5)
    return out


def pump(seed):
    out = silence(0.4)
    place(out, mix(bp(noise(0.08, seed), 800, 5000) * ad_env(0.08, 0.01, 0.03) * 0.6, _metal_clack(seed + 1, 1600, 0.08)), 0.0)
    place(out, mix(bp(noise(0.06, seed + 2), 800, 5000) * ad_env(0.06, 0.01, 0.02) * 0.5, _metal_clack(seed + 3, 1300, 0.1, 1.3)), 0.16)
    return out


def cell_out(seed):
    # energy cell unlatch: soft hiss of pressure, plastic release
    out = silence(0.3)
    place(out, _plastic_thock(seed, 1300), 0.0, 0.8)
    hiss = bp(noise(0.2, seed + 1), 1500, 5000) * ad_env(0.2, 0.005, 0.05) * 0.2
    place(out, hiss, 0.01)
    return out


def cell_in(seed):
    # cell seated, then a gentle charge hum that rises (soft, not a beep: detuned partials through a filter)
    r = rng(seed)
    out = silence(0.6)
    place(out, _plastic_thock(seed, 800), 0.0, 0.9)
    place(out, _metal_clack(seed + 1, 2600, 0.04, 0.8), 0.005, 0.4)
    t = np.arange(int(0.45 * SR)) / SR
    f = 180 + 520 * (t / 0.45) ** 1.5
    ph = 2 * np.pi * np.cumsum(f) / SR
    hum = (np.sin(ph) + 0.5 * np.sin(2.01 * ph) + 0.25 * np.sin(3.98 * ph)) * np.sin(np.pi * t / 0.45) ** 2
    hum = lp(hum, 2500) * 0.18 + bp(noise(0.45, seed + 2), 2000, 6000) * np.sin(np.pi * t / 0.45) ** 2 * 0.04
    place(out, hum * r.uniform(0.9, 1.1), 0.08)
    return out


def dry_fire(seed):
    # hammer/striker falls on nothing: small, hollow click
    out = silence(0.12)
    place(out, _metal_clack(seed, 3600, 0.05, 0.6), 0.0, 0.9)
    place(out, _plastic_thock(seed + 1, 1400, 0.04), 0.002, 0.4)
    return out


def weapon_swap(seed):
    out = silence(0.45)
    place(out, _cloth(seed, 0.25, 500, 4000, 0.06, 0.06), 0.0, 0.6)
    place(out, _metal_clack(seed + 1, 1800, 0.08, 1.2), 0.2, 0.9)
    place(out, _plastic_thock(seed + 2, 650), 0.205, 0.6)
    return out


def casing(seed, surface):
    """Brass cylinder hitting the ground and bouncing. Hard ground rings, soft ground swallows it."""
    r = rng(seed)
    base = r.uniform(3300, 4200)
    modes = [(base, 0.05, 1.0), (base * 2.04, 0.03, 0.6), (base * 2.95, 0.02, 0.4), (base * 0.61, 0.06, 0.3)]
    damp = {"concrete": 1.0, "dirt": 0.18, "grass": 0.08}[surface]
    out = silence(0.5)
    t = 0.0
    amp = 1.0
    gap = r.uniform(0.07, 0.1)
    for i in range(4 if surface == "concrete" else 2):
        hit = modal(0.25, [(f * r.uniform(0.98, 1.02), tau * damp, a) for f, tau, a in modes], seed + i)
        hit = mix(hit, click(seed + 10 + i, 0.001, 2000, 12000) * 0.5)
        if surface != "concrete":
            hit = mix(hit, lp(noise(0.05, seed + 20 + i), 1500) * exp_env(0.05, 0.008) * 0.6)
        place(out, hit * amp, t)
        t += gap
        gap *= 0.6
        amp *= 0.5
    return out


def grenade_pin(seed):
    out = silence(0.5)
    place(out, modal(0.2, [(4200, 0.06, 1.0), (6100, 0.04, 0.5)], seed), 0.0, 0.5)  # ring pulled
    place(out, click(seed + 1, 0.002, 2000, 9000), 0.0, 0.6)
    place(out, modal(0.3, [(1900, 0.05, 0.8), (3700, 0.03, 0.4)], seed + 2), 0.18, 0.7)  # spoon flies off
    place(out, click(seed + 3, 0.002, 1500, 8000), 0.18, 0.7)
    return out


def throw_whoosh(seed):
    x = sweep_bp_noise(0.35, 500, 2200, 2.2, seed, 0.8)
    t = np.arange(len(x)) / SR
    return x * np.sin(np.pi * np.clip(t / 0.35, 0, 1)) ** 2


def grenade_bounce(seed):
    out = silence(0.3)
    place(out, lp(noise(0.06, seed), 1200) * exp_env(0.06, 0.01), 0.0, 0.9)
    place(out, _metal_clack(seed + 1, 1400, 0.15, 1.5), 0.0, 0.5)
    return out


def flashlight_click(seed):
    out = silence(0.15)
    place(out, _plastic_thock(seed, 2100, 0.03), 0.0, 0.8)
    place(out, _plastic_thock(seed + 1, 1700, 0.03), 0.07, 0.5)
    return out
