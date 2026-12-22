#!/usr/bin/env python3
"""The four winter textures of Blackpine Forest: forest_ground.py [name ...] -> Assets/_Project/Art/Textures/Ground/<name>.png
Same size and same tools as tools/textures/ground.py (1024 px, 12 m, no seams)."""
import math, os, sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "textures"))
sys.dont_write_bytecode = True
from ground import N, OUT, PX, blob, crack, image, noise, poly, ramp


def sparkle(d, rng, base, count, light, dark):
    for _ in range(count):
        x, y = rng.uniform(0, N, 2)
        here = base[int(y) % N, int(x) % N]
        poly(d, blob(rng, x, y, rng.uniform(1.6, 3.6), rng.uniform(1.4, 3), 0, 5), here * (light if rng.random() < .6 else dark))


def snow(seed):
    """Wind has drawn it into long soft waves; blue in the hollows."""
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 3.4), noise(rng, .9, 2)
    x = np.arange(N) / N * math.tau
    wave = np.sin(x[None, :] * 7 + x[:, None] * 5 + big * 5) * .5 + .5
    base = ramp(big * .5 + mid * .24 + wave * .26, [(186, 203, 226), (212, 224, 240), (232, 239, 248), (244, 248, 253)])
    img = image(base)
    sparkle(ImageDraw.Draw(img), rng, base, 5200, 1.05, .955)
    return img


def packed(seed):
    """Trodden and frozen again: lumps, scuffs, a little dirt. No footprints, those are made in the game."""
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 2.2), noise(rng, .45, 2)
    base = ramp(big * .5 + mid * .5, [(170, 180, 198), (194, 204, 219), (214, 222, 233), (230, 235, 243)])
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(2600):
        px, py = rng.uniform(0, N, 2)
        here = base[int(py) % N, int(px) % N]
        r = PX * rng.uniform(.03, .1)
        turn = rng.uniform(0, math.tau)
        shape = blob(rng, 0, 0, r, r * rng.uniform(.5, .9), turn)
        poly(d, [(a + px + r * .2, b + py + r * .25) for a, b in shape], here * .9)
        poly(d, [(a + px, b + py) for a, b in shape], here * rng.uniform(1.01, 1.07))
    for _ in range(900):
        px, py = rng.uniform(0, N, 2)
        poly(d, blob(rng, px, py, rng.uniform(2, 5), rng.uniform(2, 4), 0, 5), [c * rng.uniform(.8, 1.1) for c in (128, 118, 110)])
    return img


def needles(seed):
    """Below a tree: thin snow, brown needles, a few cones."""
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 1.5), noise(rng, .4, 2)
    base = ramp(big * .6 + mid * .4, [(138, 128, 124), (164, 160, 164), (194, 198, 210), (218, 226, 238)])
    img = image(base)
    d = ImageDraw.Draw(img)
    tones = [(104, 78, 58), (124, 92, 64), (84, 74, 60), (78, 92, 76)]
    for _ in range(9000):
        px, py = rng.uniform(0, N, 2)
        if big[int(py) % N, int(px) % N] > rng.uniform(.35, 1.1):
            continue
        a, length, w = rng.uniform(0, math.tau), PX * rng.uniform(.05, .12), 2.2
        c, s = math.cos(a), math.sin(a)
        poly(d, [(px - s * w, py + c * w), (px + s * w, py - c * w), (px + c * length, py + s * length)], tones[rng.integers(0, 4)])
    for _ in range(70):
        px, py = rng.uniform(0, N, 2)
        turn = rng.uniform(0, math.tau)
        poly(d, blob(rng, px + 3, py + 4, 13, 8, turn), (74, 62, 56))
        poly(d, blob(rng, px, py, 12, 7, turn), (122, 88, 62))
    return img


def ice(seed):
    """Grey blue, white cracks through all of it, patches of snow the wind left."""
    rng = np.random.default_rng(seed)
    big, mid = noise(rng, 3.8), noise(rng, 1.0, 2)
    base = ramp(big * .7 + mid * .3, [(108, 146, 170), (128, 165, 187), (150, 184, 203), (178, 205, 219)])
    img = image(base)
    d = ImageDraw.Draw(img)
    for _ in range(34):
        px, py = rng.uniform(0, N, 2)
        turn = rng.uniform(0, math.tau)
        crack(d, rng, px, py, turn, PX * rng.uniform(1.4, 3.6), 4.6, (206, 226, 236))
        crack(d, rng, px, py, turn + rng.uniform(1.6, 2.6), PX * rng.uniform(.6, 1.6), 3.4, (196, 218, 230))
    for _ in range(46):
        px, py = rng.uniform(0, N, 2)
        r = PX * rng.uniform(.14, .5)
        poly(d, blob(rng, px, py, r, r * rng.uniform(.25, .5), .7, 9, .25), (222, 234, 243))
    for _ in range(500):
        px, py = rng.uniform(0, N, 2)
        r = rng.uniform(3, 8)
        poly(d, blob(rng, px, py, r, r, 0, 7), (186, 212, 225))
    return img


TEXTURES = {"snow": lambda: snow(71), "snow_packed": lambda: packed(72), "snow_needles": lambda: needles(73), "ice": lambda: ice(74)}

if __name__ == "__main__":
    for name in sys.argv[1:] or TEXTURES:
        TEXTURES[name]().resize((1024, 1024), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))
        print(name)
