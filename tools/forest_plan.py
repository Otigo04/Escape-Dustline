#!/usr/bin/env python3
"""Draws the top view of Blackpine Forest from the numbers of ForestLayout: forest_plan.py layout.json plan.png.
layout.json is written by a small console program around ForestLayout, ForestDressing and ForestCheck."""
import json, math, sys
from PIL import Image, ImageDraw, ImageFont

d = json.load(open(sys.argv[1]))
out = sys.argv[2]
S, H = 11, 98
W = int(2 * H * S)
im = Image.new("RGB", (W, W), (222, 230, 240))
g = ImageDraw.Draw(im)
X = lambda x, z: ((x + H) * S, (H - z) * S)


def box(x, z, hx, hz, yaw, fill, outline=None, w=1):
    a = math.radians(yaw)
    c, s = math.cos(a), math.sin(a)
    pts = [X(x + lx * c + lz * s, z + lz * c - lx * s) for lx, lz in ((-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz))]
    g.polygon(pts, fill=fill, outline=outline, width=w)


def oval(x, z, rx, rz, fill, outline=None, w=1):
    g.ellipse([X(x - rx, z + rz), X(x + rx, z - rz)], fill=fill, outline=outline, width=w)


def line(pts, fill, w):
    g.line([X(*q) for q in pts], fill=fill, width=max(1, int(w * S)), joint="curve")
    for q in (pts[0], pts[-1]):
        oval(q[0], q[1], w / 2, w / 2, fill)


font = lambda s: ImageFont.truetype("/System/Library/Fonts/Helvetica.ttc", s)


def text(p, t, s=20, f=(255, 255, 255)):
    g.text(p, t, font=font(s), fill=f, anchor="mm", stroke_width=3, stroke_fill=(20, 26, 36))


# ground
line(d["brook"][1], (186, 208, 224), d["brook"][0] + 1.4)
for n, x, z, rx, rz, packed in d["clearings"]:
    oval(x, z, rx, rz, (206, 214, 226) if packed else (212, 220, 230))
cx, cz, rx, rz, safe = d["lake"]
oval(cx, cz, rx + 1.4, rz + 1.4, (240, 246, 250))
oval(cx, cz, rx, rz, (166, 200, 220))
oval(cx, cz, rx * safe, rz * safe, (136, 178, 206))
line(d["brook"][1], (156, 192, 214), d["brook"][0])
for n, k, w, p in d["roads"]:
    line(p, (176, 180, 190) if k == "Street" else (190, 190, 196), w + 0.8)
for n, k, w, p in d["roads"]:
    line(p, (150, 150, 160) if k == "Street" else (172, 164, 158), w)
line(d["sled"][1], (120, 160, 210), d["sled"][0])
line(d["sled"][1], (168, 200, 236), d["sled"][0] - 1)

COLORS = {"Rock": (120, 124, 134), "Cliff": (96, 100, 112), "Drift": (244, 248, 252), "Bush": (96, 124, 104), "Stump": (120, 90, 64), "Reeds": (170, 150, 100), "Lantern": (255, 190, 90), "Fence": (130, 96, 66),
          "LogPile": (150, 104, 62), "Campfire": (255, 120, 40), "Stall": (170, 60, 60), "Snow": (170, 190, 220), "Stone": (90, 94, 120), "Fallen": (110, 82, 60)}


def color(n):
    return next((c for k, c in COLORS.items() if k in n), (150, 120, 90))


trees = []
for n, x, z, hx, hz, yaw, v in d["dressing"] + d["props"]:
    if n in d["trees"]:
        trees.append((n, x, z, hx))
        continue
    box(x, z, max(hx, .2), max(hz, .2), yaw, color(n), (230, 60, 230) if v else (40, 44, 54) if hx > .5 and "Drift" not in n else None, 2 if v else 1)
for n, x, z, hx, hz, yaw, enter in d["structures"]:
    box(x, z, hx, hz, yaw, (214, 190, 150) if enter else (124, 78, 58), (90, 50, 36), 4)
for n, x, z, hx, hz, yaw, v in d["solids"]:
    if n.startswith("wall of"):
        box(x, z, hx, hz, yaw, (90, 50, 36))
over = Image.new("RGBA", im.size, (0, 0, 0, 0))
o = ImageDraw.Draw(over)
for n, x, z, r in trees:
    f = (150, 150, 130) if "Birch" in n else (110, 104, 100) if "Dead" in n else (62, 100, 90) if n.endswith("D") else (40, 78, 72)
    o.ellipse([X(x - r, z + r), X(x + r, z - r)], fill=f + (215,), outline=(22, 44, 44, 255))
for n, x, z, r in d["places"]:
    o.ellipse([X(x - r, z + r), X(x + r, z - r)], outline=(40, 120, 220, 220), width=3)
for path in d["wolves"]:
    o.line([X(*q) for q in path + path[:1]], fill=(110, 60, 170, 200), width=3)
o.line([X(*q) for q in d["moon"]], fill=(150, 90, 220, 150), width=6)
im.paste(over, (0, 0), over)
g = ImageDraw.Draw(im)
for x, z in d["firm"]:
    oval(x, z, .7, .7, (255, 255, 255), (60, 90, 120), 2)
for n, x, z, r, yaw in d["traps"]:
    oval(x, z, r, r, None, (220, 30, 60), 4)
    text(X(x, z), n[0], 18, (255, 90, 110))
for n, x, z, v in d["containers"]:
    box(x, z, .5, .5, 45, (255, 120, 255) if v else (255, 210, 60), (0, 0, 0))
for n, x, z, boss, way in d["squads"]:
    if len(way) > 1:
        g.line([X(*q) for q in way + way[:1]], fill=(255, 90, 70), width=2)
    r = 1.4 if boss else .8
    oval(x, z, r, r, (230, 30, 30), (255, 255, 255), 2)
for x, z in d["stags"]:
    text(X(x, z), "stag", 18)
for n, x, z in d["exits"]:
    oval(x, z, 2, 2, None, (30, 200, 90), 6)
    text(X(x, z + 3), n, 22, (120, 255, 160))
for i, (x, z) in enumerate(d["starts"]):
    oval(x, z, 1.4, 1.4, (60, 140, 255), (255, 255, 255), 2)
    text(X(x, z + 2.6), "S%d" % (i + 1), 22, (160, 200, 255))
for t, x, z in (("Trailhead", -66, -84), ("Winter Market", 0, -28), ("Sawmill", 54, -67), ("Hunters Camp", 20, 26), ("Frozen Lake", -46, 33), ("Gondola Station", 69, 17.6), ("Deep Wood", -4, 80), ("Wolf Den", -60, 79), ("Lodge", 56, 74)):
    text(X(x, z), t, 30, (255, 236, 190))
g.rectangle([X(-88, 88), X(88, -88)], outline=(40, 60, 90), width=3)
im.resize((W * 3 // 4, W * 3 // 4), Image.LANCZOS).save(out)
