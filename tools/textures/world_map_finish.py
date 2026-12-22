"""Macht aus dem Blender-Bild der Weltkarte (tools/blender/make_world_map.py) das Bild fürs Spiel.

    python tools/textures/world_map_finish.py <raw.png> [<ziel.png>]

Wärmere, etwas mattere Farben wie auf altem Papier, ein feines Kartengitter, dunkle Ränder in der Farbe der Fenster
(rgb 39, 30, 24), nach rechts unter der Seitenleiste dunkler. Speichert mit gröberen
Farbstufen, damit die Datei unter 3 MB bleibt.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

PROJ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
UI = os.path.join(PROJ, "Assets", "_Project", "Resources", "UI")
EDGE = np.array([39, 30, 24], float) / 255


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def main():
    raw = Image.open(sys.argv[1]).convert("RGB")
    target = sys.argv[2] if len(sys.argv) > 2 else os.path.join(UI, "world_map.png")
    a = np.asarray(raw, float) / 255
    h, w = a.shape[:2]
    y, x = np.mgrid[0:h, 0:w]
    u, v = x / w, y / h

    # Papier: etwas entsättigt, warm getönt, Tiefen leicht angehoben
    grey = a.mean(axis=2, keepdims=True)
    a = grey + (a - grey) * 0.86
    a = a * np.array([1.03, 0.985, 0.90]) * 0.97 + np.array([0.022, 0.016, 0.008])
    rng = np.random.default_rng(3)
    blot = Image.fromarray((rng.random((h // 64 + 2, w // 64 + 2)) * 255).astype("uint8")).resize((w, h), Image.BICUBIC)
    a *= 0.965 + 0.07 * (np.asarray(blot, float) / 255)[..., None]

    # Kartengitter
    step = w // 12
    line = ((x % step) < 2) | ((y % step) < 2)
    a = np.where(line[..., None], a * 0.90 + np.array([0.10, 0.09, 0.07]) * 0.35, a)

    # Ränder dunkel, rechts am stärksten; oben links ein Schatten für den Titel
    near = np.minimum(np.minimum(u * 1.78, (1 - u) * 1.78), np.minimum(v, 1 - v))
    dark = 0.86 * (1 - smooth(0.0, 0.06, near))
    dark = np.maximum(dark, smooth(0.80, 1.0, u))
    corner = np.hypot(u / 0.42, v / 0.21)
    dark = np.maximum(dark, 0.72 * (1 - smooth(0.35, 1.0, corner)))
    a = a * (1 - dark[..., None]) + EDGE * dark[..., None]

    img = Image.fromarray((np.clip(a, 0, 1) * 255).round().astype("uint8")).filter(ImageFilter.UnsharpMask(1.2, 45, 2))
    # 64 bis 85 Stufen je Kanal statt 256: unsichtbar, aber die PNG wird deutlich kleiner
    b = np.asarray(img).astype(int)
    b = np.stack([np.clip((b[..., i] + q // 2) // q * q, 0, 255) for i, q in enumerate((3, 3, 4))], axis=2).astype("uint8")
    Image.fromarray(b).save(target, optimize=True)
    print(target, img.size, os.path.getsize(target) // 1024, "KB")


main()
