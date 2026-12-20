"""DSP building blocks for Dustline's sound effects.

Everything here is original synthesis: noise, filters, resonators, envelopes, synthetic
impulse responses. No samples are used, so there are no licensing questions.
All signals are float64 numpy arrays at SR (44.1 kHz, mono) unless stated otherwise.
"""
import numpy as np
from scipy import signal

SR = 44100


# ---------- basics ----------

def seconds(n):
    return np.arange(int(n * SR)) / SR


def rng(seed):
    return np.random.default_rng(seed)


def silence(sec):
    return np.zeros(int(sec * SR))


def place(buf, sig, at_sec, gain=1.0):
    """Mixes sig into buf starting at at_sec (grows nothing: clipped to buf length)."""
    i = int(at_sec * SR)
    if i >= len(buf) or i < 0:
        return buf
    n = min(len(sig), len(buf) - i)
    buf[i:i + n] += sig[:n] * gain
    return buf


def pad_to(sig, sec):
    n = int(sec * SR)
    if len(sig) >= n:
        return sig[:n]
    return np.concatenate([sig, np.zeros(n - len(sig))])


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


# ---------- envelopes ----------

def exp_env(n_sec, tau, attack=0.0005):
    """Fast attack, exponential decay with time constant tau (s)."""
    t = seconds(n_sec)
    a = np.clip(t / max(attack, 1e-5), 0, 1) if attack > 0 else 1.0
    return a * np.exp(-t / tau)


def ad_env(n_sec, attack, decay_tau, hold=0.0):
    t = seconds(n_sec)
    att = np.clip(t / max(attack, 1e-5), 0, 1)
    att = att * att * (3 - 2 * att)  # smoothstep attack: no click
    dec = np.where(t < attack + hold, 1.0, np.exp(-(t - attack - hold) / decay_tau))
    return att * dec


def bell_env(n_sec, peak_at, width):
    t = seconds(n_sec)
    return np.exp(-0.5 * ((t - peak_at) / width) ** 2)


def fade(sig, fade_in=0.0008, fade_out=0.01):
    """Raised-cosine fades so nothing ever clicks."""
    sig = sig.copy()
    ni, no = int(fade_in * SR), int(fade_out * SR)
    if ni > 0:
        sig[:ni] *= 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, ni))
    if no > 0 and no < len(sig):
        sig[-no:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, no))
    return sig


# ---------- filters ----------

def _sos(kind, freq, order=2):
    nyq = SR / 2
    if isinstance(freq, (tuple, list)):
        f = [min(max(x, 10), nyq * 0.98) / nyq for x in freq]
        return signal.butter(order, f, btype=kind, output="sos")
    return signal.butter(order, min(max(freq, 10), nyq * 0.98) / nyq, btype=kind, output="sos")


def lp(x, f, order=2):
    return signal.sosfilt(_sos("lowpass", f, order), x)


def hp(x, f, order=2):
    return signal.sosfilt(_sos("highpass", f, order), x)


def bp(x, lo, hi, order=2):
    return signal.sosfilt(_sos("bandpass", (lo, hi), order), x)


def biquad_peak(x, f, q, gain_db):
    """RBJ peaking EQ: resonances/formants (barrel, chamber, body)."""
    a = 10 ** (gain_db / 40)
    w = 2 * np.pi * f / SR
    alpha = np.sin(w) / (2 * q)
    b = [1 + alpha * a, -2 * np.cos(w), 1 - alpha * a]
    den = [1 + alpha / a, -2 * np.cos(w), 1 - alpha / a]
    return signal.lfilter(b, den, x)


def shelf_low(x, f, gain_db, s=1.0):
    a = 10 ** (gain_db / 40)
    w = 2 * np.pi * f / SR
    alpha = np.sin(w) / 2 * np.sqrt((a + 1 / a) * (1 / s - 1) + 2)
    cw = np.cos(w)
    b = [a * ((a + 1) - (a - 1) * cw + 2 * np.sqrt(a) * alpha), 2 * a * ((a - 1) - (a + 1) * cw),
         a * ((a + 1) - (a - 1) * cw - 2 * np.sqrt(a) * alpha)]
    den = [(a + 1) + (a - 1) * cw + 2 * np.sqrt(a) * alpha, -2 * ((a - 1) + (a + 1) * cw),
           (a + 1) + (a - 1) * cw - 2 * np.sqrt(a) * alpha]
    return signal.lfilter(b, den, x)


def sweep_lp(x, f_start, f_end, tau):
    """One-pole low-pass whose cutoff glides exponentially from f_start to f_end (brightness decays)."""
    t = np.arange(len(x)) / SR
    fc = f_end + (f_start - f_end) * np.exp(-t / tau)
    k = 1 - np.exp(-2 * np.pi * fc / SR)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc += (x[i] - acc) * k[i]
        y[i] = acc
    # two passes for a 12 dB/oct slope
    acc = 0.0
    for i in range(len(x)):
        acc += (y[i] - acc) * k[i]
        y[i] = acc
    return y


def sweep_bp_noise(n_sec, f_start, f_end, q, seed, curve=1.0):
    """Noise through a band-pass whose centre moves (whiz-by, whoosh). Implemented block-wise."""
    r = rng(seed)
    n = int(n_sec * SR)
    x = r.standard_normal(n)
    out = np.zeros(n)
    block = 256
    zi = None
    for s in range(0, n, block):
        k = s / max(n - 1, 1)
        f = f_start * (f_end / f_start) ** (k ** curve)
        bw = f / q
        sos = _sos("bandpass", (max(f - bw / 2, 20), f + bw / 2), 2)
        if zi is None:
            zi = np.zeros((sos.shape[0], 2))
        seg, zi = signal.sosfilt(sos, x[s:s + block], zi=zi)
        out[s:s + block] = seg
    return out


# ---------- sources ----------

def noise(n_sec, seed, color="white"):
    r = rng(seed)
    x = r.standard_normal(int(n_sec * SR))
    if color == "pink":
        # Voss-McCartney approximation via filtering
        b = [0.049922035, -0.095993537, 0.050612699, -0.004408786]
        a = [1, -2.494956002, 2.017265875, -0.522189400]
        x = signal.lfilter(b, a, x) * 4
    elif color == "brown":
        x = np.cumsum(x)
        x = hp(x, 20) / 30
    return x


def sine_sweep(n_sec, f_start, f_end, tau, phase=0.0):
    """Sine whose frequency falls exponentially from f_start to f_end (kick/thump)."""
    t = seconds(n_sec)
    f = f_end + (f_start - f_end) * np.exp(-t / tau)
    ph = 2 * np.pi * np.cumsum(f) / SR + phase
    return np.sin(ph)


def modal(n_sec, modes, seed=0, strike=None):
    """Sum of damped sinusoids: (freq, decay_tau, amp). Rigid bodies: metal, glass, brass, wood planks."""
    t = seconds(n_sec)
    r = rng(seed)
    out = np.zeros(len(t))
    for f, tau, amp in modes:
        out += amp * np.sin(2 * np.pi * f * t + r.uniform(0, 2 * np.pi)) * np.exp(-t / tau)
    if strike is not None:
        out *= np.clip(t / strike, 0, 1)
    return out


def click(seed, length=0.003, lo=1500, hi=12000):
    """A 1-3 ms broadband transient."""
    x = noise(length + 0.002, seed)
    x = bp(x, lo, hi, 2) * exp_env(length + 0.002, length / 3, attack=0.00005)
    return x


def grains(n_sec, density, seed, f_lo, f_hi, tau_lo=0.0008, tau_hi=0.004, amp_curve=None, tonal=0.5):
    """Granular crackle: many tiny resonant clicks (gravel, debris, grass blades, crumbs).
    density: grains per second (array-like function of t allowed through amp_curve)."""
    r = rng(seed)
    n = int(n_sec * SR)
    out = np.zeros(n)
    count = r.poisson(density * n_sec)
    for _ in range(count):
        t0 = r.uniform(0, n_sec)
        a = 1.0
        if amp_curve is not None:
            a = amp_curve(t0)
        if a <= 0.001:
            continue
        f = np.exp(r.uniform(np.log(f_lo), np.log(f_hi)))
        tau = r.uniform(tau_lo, tau_hi)
        ln = min(int(tau * 6 * SR), n)
        tt = np.arange(ln) / SR
        g = (tonal * np.sin(2 * np.pi * f * tt + r.uniform(0, 6.28)) + (1 - tonal) * r.standard_normal(ln)) * np.exp(-tt / tau)
        place(out, g * a * r.uniform(0.3, 1.0), t0)
    return out


def n_wave(duration=0.0004, seed=0):
    """Supersonic crack: an N-shaped pressure wave (sharp rise, linear fall, sharp return)."""
    n = max(int(duration * SR), 4)
    w = np.linspace(1, -1, n)
    w = np.concatenate([[0], w, [0, 0]])
    return hp(w, 600, 1)


def stick_slip(n_sec, rate_start, rate_end, seed, jitter=0.25):
    """Pulse train with a drifting rate: friction creak (hinges, wood, leather)."""
    r = rng(seed)
    n = int(n_sec * SR)
    out = np.zeros(n)
    t = 0.0
    while t < n_sec:
        k = t / n_sec
        rate = rate_start + (rate_end - rate_start) * k
        rate *= 1 + r.uniform(-jitter, jitter)
        i = int(t * SR)
        if i < n:
            out[i] = r.uniform(0.5, 1.0)
        t += 1.0 / max(rate, 5)
    return out


# ---------- space ----------

def make_ir(kind, seed, length=None):
    """Synthetic sparse impulse response. 'outdoor': ground bounce + a few far, dark reflections + faint diffuse.
    'indoor': dense early reflections, short. 'far': long sparse slap-backs (distant shots)."""
    r = rng(seed)
    if kind == "outdoor":
        length = length or 0.45
        ir = np.zeros(int(length * SR))
        ir[0] = 1.0
        ir[int(r.uniform(0.002, 0.005) * SR)] += 0.45  # ground bounce
        for _ in range(7):
            ir[int(r.uniform(0.03, length * 0.85) * SR)] += r.uniform(0.04, 0.12)
        diff = r.standard_normal(len(ir)) * np.exp(-np.arange(len(ir)) / SR / 0.11) * 0.012
        diff[: int(0.015 * SR)] = 0
        ir += lp(diff, 2500)
    elif kind == "indoor":
        length = length or 0.3
        ir = np.zeros(int(length * SR))
        ir[0] = 1.0
        for _ in range(26):
            ti = r.uniform(0.002, 0.035)
            ir[int(ti * SR)] += r.uniform(0.08, 0.25) * np.exp(-ti / 0.03)
        diff = r.standard_normal(len(ir)) * np.exp(-np.arange(len(ir)) / SR / 0.06) * 0.03
        ir += lp(diff, 4000)
    else:  # far
        length = length or 1.1
        ir = np.zeros(int(length * SR))
        ir[0] = 1.0
        for _ in range(10):
            ti = r.uniform(0.08, length * 0.9)
            ir[int(ti * SR)] += r.uniform(0.08, 0.3) * np.exp(-ti / 0.6)
        diff = r.standard_normal(len(ir)) * np.exp(-np.arange(len(ir)) / SR / 0.3) * 0.02
        ir += lp(diff, 1200)
    return ir


def space(dry, kind, wet, seed, tail=None):
    ir = make_ir(kind, seed, tail)
    wet_sig = signal.fftconvolve(dry, ir)[: len(dry) + len(ir) - 1]
    wet_sig[: len(dry)] -= dry  # remove the direct path; it is mixed back dry
    out = np.zeros(len(wet_sig))
    out[: len(dry)] += dry
    return out + wet_sig * wet


# ---------- dynamics / colour ----------

def saturate(x, drive=2.0):
    """Soft tanh saturation: adds harmonics so low thumps are audible on phone speakers."""
    return np.tanh(x * drive) / np.tanh(drive)


def trim_tail(x, threshold_db=-70):
    """Cuts trailing near-silence (relative to peak) but keeps 5 ms."""
    peak = np.max(np.abs(x)) + 1e-12
    th = peak * 10 ** (threshold_db / 20)
    idx = np.where(np.abs(x) > th)[0]
    if len(idx) == 0:
        return x
    end = min(len(x), idx[-1] + int(0.005 * SR))
    return x[:end]


def remove_dc(x):
    return hp(x, 18, 2)


def normalize_peak(x, peak_db):
    p = np.max(np.abs(x)) + 1e-12
    return x * (10 ** (peak_db / 20) / p)


def finish(x, peak_db, fade_out=0.012):
    x = remove_dc(x)
    x = trim_tail(x)
    x = fade(x, 0.0006, min(fade_out, len(x) / SR / 4))
    return normalize_peak(x, peak_db)


def to_db(v):
    return 20 * np.log10(max(v, 1e-12))
