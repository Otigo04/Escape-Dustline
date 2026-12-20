"""Objective checks for the generated sounds (we cannot listen, so we measure).

peak dBFS, RMS dBFS, loudness (ITU-R BS.1770 K-weighting: max momentary 400 ms and gated integrated),
spectral centroid, duration, DC offset, clipping, and optional spectrogram PNGs.
Usage: python tools/audio/analyze.py [folder] [--spectro OUTDIR]
"""
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile


def k_weight(x, sr):
    # BS.1770 stage 1: high shelf (+4 dB above ~1.7 kHz), stage 2: RLB high-pass (~38 Hz)
    f0, g, q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    k = np.tan(np.pi * f0 / sr)
    vh, vb = 10 ** (g / 20), 10 ** (g / 40) ** 2
    a0 = 1 + k / q + k * k
    b = [(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0]
    a = [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    y = signal.lfilter(b, a, x)
    f0, q = 38.13547087602444, 0.5003270373238773
    k = np.tan(np.pi * f0 / sr)
    a0 = 1 + k / q + k * k
    b = [1, -2, 1]
    a = [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0]
    return signal.lfilter(b, a, y)


def loudness(x, sr):
    """Returns (max momentary LUFS, integrated LUFS). Short clips are zero-padded to one 400 ms block."""
    y = k_weight(x, sr)
    block, hop = int(0.4 * sr), int(0.1 * sr)
    if len(y) < block:
        y = np.concatenate([y, np.zeros(block - len(y))])
    powers = np.array([np.mean(y[i:i + block] ** 2) for i in range(0, len(y) - block + 1, hop)])
    lufs = -0.691 + 10 * np.log10(powers + 1e-15)
    m_max = float(np.max(lufs))
    gated = powers[lufs > -70]
    if len(gated) == 0:
        return m_max, -99.0
    rel = -0.691 + 10 * np.log10(np.mean(gated)) - 10
    gated = powers[(lufs > -70) & (lufs > rel)]
    integ = -0.691 + 10 * np.log10(np.mean(gated) + 1e-15) if len(gated) else -99.0
    return m_max, float(integ)


def measure(x, sr):
    peak = float(np.max(np.abs(x)) + 1e-12)
    rms = float(np.sqrt(np.mean(x ** 2)) + 1e-12)
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    freqs = np.fft.rfftfreq(len(x), 1 / sr)
    centroid = float(np.sum(freqs * spec ** 2) / (np.sum(spec ** 2) + 1e-12))  # power weighted
    m_max, integ = loudness(x, sr)
    return {
        "peak_db": 20 * np.log10(peak),
        "rms_db": 20 * np.log10(rms),
        "lufs_m": m_max,
        "lufs_i": integ,
        "centroid": centroid,
        "dur": len(x) / sr,
        "dc": float(np.mean(x)),
        "clip": int(np.sum(np.abs(x) >= 0.999)),
    }


def read_wav(path):
    sr, data = wavfile.read(path)
    if data.dtype == np.int16:
        data = data.astype(np.float64) / 32768.0
    if data.ndim > 1:
        data = data.mean(axis=1)
    return sr, data


def spectrogram_png(x, sr, path, title):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    fig, (a1, a2) = plt.subplots(2, 1, figsize=(7, 4.2), sharex=True, gridspec_kw={"height_ratios": [1, 2]})
    t = np.arange(len(x)) / sr
    a1.plot(t, x, lw=0.5, color="#333")
    a1.set_ylim(-1, 1)
    a1.set_title(title, fontsize=9)
    f, tt, s = signal.spectrogram(x, sr, nperseg=1024, noverlap=960)
    db = 10 * np.log10(s + 1e-14)
    a2.pcolormesh(tt, f, db, shading="auto", vmin=db.max() - 80, vmax=db.max(), cmap="magma")
    a2.set_yscale("symlog", linthresh=200)
    a2.set_ylim(30, sr / 2)
    a2.set_xlabel("s")
    fig.tight_layout()
    fig.savefig(path, dpi=80)
    plt.close(fig)


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else os.path.join(
        os.path.dirname(__file__), "..", "..", "Assets", "_Project", "Audio", "Sfx")
    spectro = sys.argv[sys.argv.index("--spectro") + 1] if "--spectro" in sys.argv else None
    rows = []
    for root, _, files in os.walk(folder):
        for name in sorted(files):
            if name.endswith(".wav"):
                sr, x = read_wav(os.path.join(root, name))
                m = measure(x, sr)
                rows.append((name, m))
                if spectro:
                    os.makedirs(spectro, exist_ok=True)
                    spectrogram_png(x, sr, os.path.join(spectro, name.replace(".wav", ".png")), name)
    for name, m in rows:
        print(f"{name:32s} peak {m['peak_db']:6.1f}  rms {m['rms_db']:6.1f}  M {m['lufs_m']:6.1f}  "
              f"cent {m['centroid']:6.0f}  {m['dur']:.2f}s  clip {m['clip']}")


if __name__ == "__main__":
    main()
