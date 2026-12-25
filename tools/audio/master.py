"""Turns raw recordings into game sounds: cut, denoise, tame, level, check.

Usage: python tools/audio/master.py RAW_DIR OUT_DIR [--only id,id]   (recipes: recipes.py)
Rules: no audible noise floor, no cut-off start or tail, never painfully loud or shrill.
A sound that breaks a rule after mastering is reported and not written.
"""
import fnmatch
import os
import subprocess
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from scipy import signal
from scipy.io import wavfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from analyze import loudness  # noqa: E402

SR = 44100

# folder: peak ceiling (dBFS), loudness ceiling (max momentary LUFS), low cut (Hz)
LEVELS = {
    "Sfx/Weapons": (-12.0, -28.0, 35), "Sfx/Impacts": (-17.0, -33.0, 60), "Sfx/Footsteps": (-24.0, -42.0, 70),
    "Sfx/Foley": (-18.0, -32.0, 45), "Sfx/UI": (-28.0, -48.0, 150), "Music": (-6.0, -20.0, 25), "Ambience": (-14.0, -34.0, 40),
}


# steps and hits must answer at once: everything this much quieter before the hit goes
SNAP = {"Sfx/Footsteps": 14, "Sfx/Impacts": 14, "Sfx/UI": 14}


def db(x):
    return 20 * np.log10(np.maximum(np.abs(x), 1e-9))


def load(path, channels=1, cut=None):
    span = ["-ss", str(cut[0]), "-t", str(cut[1] - cut[0])] if cut else []
    r = subprocess.run(["ffmpeg", "-v", "error", *span, "-i", path, "-ac", str(channels), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    x = np.frombuffer(r.stdout, np.float32).astype(np.float64)
    if len(x) < 200:
        raise ValueError("unreadable: " + path)
    return x.reshape(-1, channels) if channels > 1 else x


def envelope(x, ms=5):
    n = max(int(SR * ms / 1000), 1)
    return np.sqrt(np.convolve(x * x, np.ones(n) / n, "same"))


def denoise(x, amount=20.0, steady=False):
    """Spectral gate against the quietest part of the recording. Smoothed in time and frequency, so it never warbles."""
    if len(x) < 4096 or amount <= 0:
        return x
    f, t, z = signal.stft(x, SR, nperseg=1024, noverlap=768)
    mag = np.abs(z)
    level = mag.sum(0)
    if steady:
        # never quiet (a howl in the wind): what every frequency holds even in its weakest moments is the noise
        floor = np.percentile(mag, 20, axis=1, keepdims=True) * 2.2 + 1e-9
    else:
        floor = mag[:, level <= np.percentile(level, 12)].mean(1, keepdims=True) * 1.6 + 1e-9
    # a sound without a quiet part has no profile to learn from
    if not steady and db(level.min() + 1e-9) > db(level.max() + 1e-9) - 22:
        return x
    gain = np.clip((mag - floor) / (mag + 1e-12), 0, 1)
    gain = signal.convolve2d(gain, np.ones((5, 5)) / 25, "same", "symm")
    low = 10 ** (-amount / 20)
    _, y = signal.istft(z * (low + (1 - low) * gain), SR, nperseg=1024, noverlap=768)
    y = y[:len(x)]
    return np.pad(y, (0, len(x) - len(y)))


def split(x, gap=0.18, threshold=-26):
    """The single hits of a recording with several."""
    e = db(envelope(x, 12))
    on = e > e.max() + threshold
    edges = np.flatnonzero(np.diff(np.r_[0, on.astype(int), 0]))
    parts = []
    for a, b in zip(edges[::2], edges[1::2]):
        if parts and a - parts[-1][1] < gap * SR:
            parts[-1][1] = b
        else:
            parts.append([a, b])
    out = []
    for i, (a, b) in enumerate(parts):
        end = parts[i + 1][0] - int(0.02 * SR) if i + 1 < len(parts) else len(x)
        out.append(x[max(a - int(0.03 * SR), 0):min(end, b + int(1.2 * SR))])
    return out


def trim(x, lead=0.004, max_len=None, snap=38):
    """Starts right before the first sound, ends when it has died away; whatever is still loud there is faded, not cut."""
    e = db(envelope(x, 4))
    top = e.max()
    start = max(int(np.argmax(e > top - snap)) - int(lead * SR), 0)
    loud = np.flatnonzero(e > top - 52)
    end = min(int(loud[-1]) + int(0.03 * SR), len(x))
    end = min(end, start + int(max_len * SR)) if max_len else end
    x = x[start:end]
    # what the sound still holds shortly before it stops (behind that a recording may already be cut)
    k = max(len(x) - int(0.045 * SR), 0)
    tail = e[start:end][k:k + int(0.02 * SR)].mean() - top
    # the louder the end still is, the longer the fade
    share = float(np.interp(tail, [-50, -30, -12], [0.12, 0.35, 0.6]))
    n = min(max(int(len(x) * share), int(0.05 * SR)), len(x) * 2 // 3)
    ni = min(int(0.002 * SR), len(x) // 8)
    x = x.copy()
    x[-n:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, n))) ** 1.5
    x[:ni] *= np.linspace(0, 1, ni)
    return x


def shrill(x):
    """dB of the 2.5 to 6 kHz band, where ears hurt first, against the rest."""
    band = signal.sosfilt(signal.butter(2, (2500, 6000), "bandpass", fs=SR, output="sos"), x)
    return 10 * np.log10((band ** 2).sum() / ((x ** 2).sum() + 1e-12) + 1e-12)


def shelf(x, f, gain):
    a, w = 10 ** (gain / 40), 2 * np.pi * f / SR
    al, c = np.sin(w) / 2 * np.sqrt(2), np.cos(w)
    r = 2 * np.sqrt(a) * al
    b = [a * ((a + 1) + (a - 1) * c + r), -2 * a * ((a - 1) + (a + 1) * c), a * ((a + 1) + (a - 1) * c - r)]
    d = [(a + 1) - (a - 1) * c + r, 2 * ((a - 1) - (a + 1) * c), (a + 1) - (a - 1) * c - r]
    return signal.lfilter(b, d, x, axis=0)


def tame(x, limit=-5.0):
    """Turns shrill sounds down where it hurts, at most 15 dB, and takes the hiss above 11 kHz off."""
    x = signal.sosfiltfilt(signal.butter(1, 13000, fs=SR, output="sos"), x)
    for _ in range(5):
        if shrill(x) <= limit:
            break
        x = shelf(x, 2600, -3)
    return x


def limit(x, ceiling, look=0.0015):
    """Soft peak limiter: rounds a needle peak instead of letting it set the level of the whole sound."""
    c = 10 ** (ceiling / 20)
    need = np.minimum(1, c / np.maximum(np.abs(x) if x.ndim == 1 else np.abs(x).max(1), 1e-9))
    n = int(look * SR) * 2 + 1
    from scipy.ndimage import minimum_filter1d
    g = minimum_filter1d(need, n)
    g = np.convolve(np.pad(g, n // 2, "edge"), np.hanning(n + 2)[1:-1] / np.hanning(n + 2)[1:-1].sum(), "valid")[:len(x)]
    return x * (g if x.ndim == 1 else g[:, None])


def level(x, peak, loud, squeeze=5.0):
    """Up to the loudness target, never above it; peaks may be rounded by up to `squeeze` dB."""
    mono = x if x.ndim == 1 else x.mean(1)
    m, whole = loudness(mono, SR)
    if len(mono) > 60 * SR:
        # music and long beds: the whole piece counts, not its loudest moment
        m = whole + 3
        x = shelf(x, 2600, -3) if shrill(mono) > -11 else x
    gain = min(loud - m, peak + squeeze - db(np.abs(x).max()))
    return limit(x * 10 ** (gain / 20), peak)


def pitch(x, semitones):
    if abs(semitones) < 0.01:
        return x
    k = 2 ** (semitones / 12)
    return signal.resample(x, max(int(len(x) / k), 16))


def distant(x, seed, cut=700, tail=0.9):
    """The same sound from far away: dull, a soft echo from hills and walls."""
    r = np.random.default_rng(seed)
    n = int(tail * SR)
    ir = r.standard_normal(n) * np.exp(-np.arange(n) / SR / (tail / 5))
    ir[:int(0.03 * SR)] = 0
    ir = signal.sosfilt(signal.butter(2, 900, fs=SR, output="sos"), ir)
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    dry = signal.sosfilt(signal.butter(2, cut, fs=SR, output="sos"), np.pad(x, (0, n)))
    wet = signal.fftconvolve(x, ir)[:len(dry)]
    return dry + 0.55 * np.pad(wet, (0, len(dry) - len(wet)))


ROOM = {"Sfx/Foley": 0.2, "Sfx/Impacts": 0.16, "Sfx/Footsteps": 0.1}


def aired(x, seed, tail=0.4, share=0.2):
    """A little open-air tail that glues a dry crack to its echo."""
    n = int(tail * SR)
    ir = np.random.default_rng(seed).standard_normal(n) * np.exp(-np.arange(n) / SR / (tail / 4))
    ir = signal.sosfilt(signal.butter(1, 1800, fs=SR, output="sos"), ir)
    ir /= np.sqrt((ir ** 2).sum()) + 1e-9
    x = np.pad(x, (0, n // 2))
    return x + share * signal.fftconvolve(x, ir)[:len(x)]


def seamless(x, cross=2.0):
    """A loop without a seam: the end melts into the start at equal power."""
    n = min(int(cross * SR), len(x) // 4)
    w = np.linspace(0, np.pi / 2, n)
    w = w if x.ndim == 1 else w[:, None]
    head = x[:n] * np.sin(w) + x[-n:] * np.cos(w)
    return np.concatenate([head, x[n:-n]])


def problems(x, r, loop):
    """What is wrong with a finished sound, empty when it is good."""
    mono = x if x.ndim == 1 else x.mean(1)
    peak, loud, _ = LEVELS[r["to"]]
    out = []
    e = db(envelope(mono, 5))
    if db(np.abs(x).max()) > peak + 0.3:
        out.append("too loud (peak)")
    m, whole = loudness(mono, SR)
    if (whole if len(mono) > 60 * SR else m) > loud + 1:
        out.append("too loud")
    if not loop:
        if e[-int(0.004 * SR):].mean() > e.max() - 36:
            out.append("cut-off end")
        heard = np.flatnonzero(e > e.max() - 50)[-1]
        if e[max(heard - int(0.025 * SR), 0):max(heard - int(0.01 * SR), 1)].mean() > e.max() - 24:
            out.append("cut-off end")
        if abs(mono[0]) > 0.05 * np.abs(mono).max():
            out.append("click at the start")
        if np.argmax(e > e.max() - 30) > 0.06 * SR and not r.get("slow"):
            out.append("late start")
    if shrill(mono) > -2.0 and not r.get("bright"):
        out.append("shrill")
    # steady hiss: a flat top spectrum that is there even in the quietest tenth of the sound
    if not loop and len(mono) > 0.6 * SR and not r.get("airy"):
        top = signal.sosfilt(signal.butter(4, 5000, "high", fs=SR, output="sos"), mono)
        h = envelope(top[:int(len(top) * 0.85)], 30)
        if db(np.percentile(h, 10)) > db(h.max()) - 18:
            out.append("hiss")
    return out


def find(raw, pattern):
    """Recordings whose path under raw contains the pattern (wildcards allowed), sorted."""
    global FILES
    if FILES is None:
        FILES = sorted(os.path.relpath(os.path.join(d, f), raw).replace("\\", "/") for d, _, fs in os.walk(raw) for f in fs
                       if f.lower().endswith((".wav", ".ogg", ".mp3", ".flac")) and not f.startswith("._"))
    hits = [os.path.join(raw, f) for f in FILES if fnmatch.fnmatch(f, "*" + pattern + "*") and "hoerprobe" not in f]
    if not hits:
        raise ValueError("no recording matches " + pattern)
    return hits


FILES = None


def layered(raw, layers):
    """One sound out of several: every layer has a start (or several), level, pitch, filters and fades."""
    out = np.zeros(int(SR * 76))
    end = 0
    for la in layers:
        x = load(find(raw, la["f"])[0], 1, la.get("cut") or ((0, la["loop"] + 1) if "loop" in la else None))
        x = pitch(denoise(x, la.get("denoise", 18)), la.get("pitch", 0))
        if "loop" in la:
            x = seamless(x, 0.4)
            x = np.tile(x, int(la["loop"] * SR / len(x)) + 1)[:int(la["loop"] * SR)]
        if "lp" in la:
            x = signal.sosfilt(signal.butter(2, la["lp"], fs=SR, output="sos"), x)
        if "hp" in la:
            x = signal.sosfilt(signal.butter(2, la["hp"], "high", fs=SR, output="sos"), x)
        x = x / (np.abs(x).max() + 1e-9) * 10 ** (la.get("db", 0) / 20)
        i, o = int(la.get("in", 0.003) * SR), int(la.get("out", 0.02) * SR)
        i, o = min(i, len(x) // 2), min(o, len(x) // 2)
        x[:i] *= np.sin(np.linspace(0, np.pi / 2, i)) ** 2
        x[-o:] *= np.cos(np.linspace(0, np.pi / 2, o)) ** 2
        at = la.get("at", 0)
        for a in at if isinstance(at, list) else [at]:
            s = int(a * SR)
            out[s:s + len(x)] += x[:len(out) - s]
            end = max(end, s + len(x))
    return out[:min(end, len(out))]


def build(job):
    ident, r, raw, out = job
    peak, loud, low = LEVELS[r["to"]]
    peak, loud = peak + r.get("gain", 0), loud + r.get("gain", 0)
    loop, stereo = r.get("loop", False), r["to"] in ("Music",) or r.get("stereo", False)
    takes, report = [], []
    for s in r["from"]:
        if isinstance(s, list):
            try:
                takes.append((layered(raw, s), {}))
            except Exception as e:
                report.append(f"{ident}: {e}")
            continue
        spec = s if isinstance(s, dict) else {"f": s}
        try:
            files = find(raw, spec["f"])
        except ValueError as e:
            report.append(f"{ident}: {e}")
            continue
        for path in files:
            x = load(path, 2 if stereo else 1, spec.get("cut"))
            if stereo:
                takes.append((x, spec))
                continue
            x = signal.sosfiltfilt(signal.butter(2, r.get("low", low), "high", fs=SR, output="sos"), x)
            x = denoise(x, r.get("denoise", 20), r.get("steady", False))
            parts = split(x, r.get("gap", 0.18)) if r.get("split") else [x]
            if "pick" in spec:
                parts = [parts[i] for i in spec["pick"] if i < len(parts)]
            takes += [(p, spec) for p in parts]
    if not takes:
        return report + [f"{ident}: NO SOURCE"]
    count = r.get("n", len(takes))
    folder = os.path.join(out, r["to"])
    os.makedirs(folder, exist_ok=True)
    good = 0
    for i in range(max(count * 3, len(takes))):
        if good >= count:
            break
        x, spec = takes[i % len(takes)]
        turn = i // len(takes)
        if turn and loop:
            break
        # a second round over the same takes is pitched a little, so no two files are the same
        shift = r.get("pitch", 0) + spec.get("pitch", 0) + (0 if turn == 0 else (0.9, -1.1)[turn % 2] * (1 + 0.25 * (i % 3)))
        if stereo or loop:
            y = pitch(x, shift) if shift and x.ndim == 1 else x
            if loop:
                y = seamless(y, r.get("cross", 2.0))
        else:
            y = pitch(x, shift)
            if r.get("lp"):
                y = signal.sosfilt(signal.butter(2, r["lp"], fs=SR, output="sos"), y)
            # dry one-shots get a breath of room: it closes the holes between two hits and lets the end ring out
            room = r.get("air", ROOM.get(r["to"], 0))
            if room and not loop:
                y = aired(y, 40 + i, tail=0.4 if "air" in r else 0.55, share=room)
            if r.get("far"):
                y = distant(y, 7 + i, r.get("cut", 700), r["far"])
            y = trim(tame(y, r.get("shrill", -5.0)), max_len=r.get("max"), snap=r.get("snap", SNAP.get(r["to"], 38)))
        y = level(y, peak, loud, r.get("squeeze", 5.0))
        bad = problems(y / 10 ** (r.get("gain", 0) / 20), r, loop)
        name = f"{ident}_{good + 1:02d}"
        if bad:
            report.append(f"{ident} take {i}: {', '.join(bad)}")
            continue
        good += 1
        path = os.path.join(folder, name + ".wav")
        r16 = np.random.default_rng(good).uniform(-0.5, 0.5, y.shape) / 32768
        wavfile.write(path, SR, np.int16(np.clip(y + r16 * (np.abs(y) > 0), -1, 1) * 32767))
        if stereo or loop and len(y) > 8 * SR:
            try:
                subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", path, "-c:a", "libvorbis", "-q:a", "5", path[:-3] + "ogg"], check=True)
            except subprocess.CalledProcessError:
                # an ffmpeg without libvorbis (Homebrew): pip install soundfile
                import soundfile
                x16, _ = soundfile.read(path)
                with soundfile.SoundFile(path[:-3] + "ogg", "w", SR, 1 if x16.ndim == 1 else x16.shape[1], format="OGG", subtype="VORBIS") as f:
                    for k in range(0, len(x16), SR):
                        f.write(x16[k:k + SR])
            os.remove(path)
    if good < count:
        report.append(f"{ident}: only {good} of {count}")
    return report


def main():
    from recipes import SOUNDS as recipes
    raw, out = sys.argv[1], sys.argv[2]
    only = sys.argv[sys.argv.index("--only") + 1].split(",") if "--only" in sys.argv else None
    jobs = [(k, v, raw, out) for k, v in recipes.items() if not only or k in only]
    lines = 0
    small = [j for j in jobs if j[1]["to"] != "Music"]
    with ProcessPoolExecutor(3) as pool:
        reports = list(pool.map(build, small, chunksize=4))
    for rep in reports + [build(j) for j in jobs if j[1]["to"] == "Music"]:
        for line in rep:
            print(line)
            lines += 1
    print(f"{len(jobs)} sounds, {lines} remarks")


if __name__ == "__main__":
    main()
