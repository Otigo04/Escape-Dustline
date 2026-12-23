"""The jingle of the Otigo Games intro: five letters land, two eyes pop open, one of them gets suspicious.

Original synthesis, no samples. Needs only numpy. The times are those of IntroMotion in StudioIntro.cs.
Run: python3 tools/audio/studio_intro.py
"""
import wave
from pathlib import Path
import numpy as np

SR = 44100
OUT = Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/Intro/studio_intro.wav"
rng = np.random.default_rng(7)
buf = np.zeros(int(3.3 * SR))


def t(sec):
    return np.arange(int(sec * SR)) / SR


def put(sig, at, gain):
    i = int(at * SR)
    n = min(len(sig), len(buf) - i)
    buf[i:i + n] += gain * sig[:n]


def sweep(freq):
    return np.sin(2 * np.pi * np.cumsum(freq) / SR)


def band(sig, low, high):
    f = np.fft.rfftfreq(len(sig), 1 / SR)
    return np.fft.irfft(np.fft.rfft(sig) / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4), len(sig))


def knock(note):
    """a wooden bar with weight: a note, a thud below it, a click"""
    x = t(0.5)
    bar = np.sin(2 * np.pi * note * x) * np.exp(-x * 11) + 0.35 * np.sin(2 * np.pi * note * 3.93 * x) * np.exp(-x * 34)
    thud = sweep(55 + 110 * np.exp(-x * 38)) * np.exp(-x * 16)
    click = band(rng.normal(size=len(x)), 1500, 7000) * np.exp(-x * 190)
    return 0.62 * bar + 0.85 * thud + 0.5 * click


def pop(low, high):
    x = t(0.13)
    return sweep(low + (high - low) * np.minimum(1, x / 0.055) ** 1.6) * np.minimum(1, x / 0.003) * np.exp(-x * 30)


def swish(sec):
    x = t(sec)
    return band(rng.normal(size=len(x)), 900, 4200) * np.sin(np.pi * x / sec) ** 2


for at, note in zip((0.28, 0.40, 0.52, 0.64, 0.76), (261.6, 329.6, 392.0, 440.0, 523.3)):
    put(knock(note), at, 0.55)
put(pop(330, 980), 1.10, 0.6)
put(pop(410, 1240), 1.18, 0.6)
put(swish(0.16), 1.42, 0.22)
put(swish(0.20), 1.72, 0.26)
# the lid comes down: a short slide with a wobble, "hmmm"
x = t(0.42)
slide = 330 * 2 ** (-0.75 * np.minimum(1, x / 0.34)) * (1 + 0.018 * np.sin(2 * np.pi * 7.5 * x))
put((sweep(slide) + 0.45 * sweep(2 * slide) + 0.22 * sweep(3 * slide)) * np.minimum(1, x / 0.02) * np.minimum(1, (0.42 - x) / 0.09), 2.02, 0.26)
# the last word: two low notes together
for note in (130.8, 196.0, 261.6):
    put(knock(note), 2.42, 0.36)

# a small room
r = t(0.5)
room = band(rng.normal(size=len(r)), 300, 5000) * np.exp(-r * 13)
room /= np.sqrt((room ** 2).sum())
n = len(buf) + len(room)
wet = np.fft.irfft(np.fft.rfft(buf, n) * np.fft.rfft(room, n), n)[:len(buf)]
out = np.tanh(1.25 * (buf + 0.16 * wet))
out *= np.minimum(1, (len(out) - np.arange(len(out))) / (0.25 * SR))
out *= 0.8 / np.abs(out).max()

OUT.parent.mkdir(parents=True, exist_ok=True)
with wave.open(str(OUT), "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes((out * 32767).astype("<i2").tobytes())
print(OUT.name, "%.2f s" % (len(out) / SR), "rms %.3f" % np.sqrt((out ** 2).mean()))
