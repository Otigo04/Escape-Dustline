#!/usr/bin/env python3
"""Draws the top view of Kestrel Quarry from the numbers of QuarryLayout: quarry_plan.py layout.json plan.png.
layout.json is written by tools/quarry_plan.sh. The three levels have their own colour, higher is lighter."""
import json, math, os, sys
from PIL import Image, ImageDraw, ImageFont

d = json.load(open(sys.argv[1], encoding="utf-8"))
out = sys.argv[2]
S, H = 12, 102
W = int(2 * H * S)
im = Image.new("RGB", (W, W), (196, 186, 150))
g = ImageDraw.Draw(im)
X = lambda x, z: ((x + H) * S, (H - z) * S)


def box(x, z, hx, hz, yaw, fill, outline=None, w=1):
    a = math.radians(yaw)
    c, s = math.cos(a), math.sin(a)
    g.polygon([X(x + lx * c + lz * s, z + lz * c - lx * s) for lx, lz in ((-hx, -hz), (hx, -hz), (hx, hz), (-hx, hz))], fill=fill, outline=outline, width=w)


def oval(x, z, rx, rz, fill, outline=None, w=1):
    g.ellipse([X(x - rx, z + rz), X(x + rx, z - rz)], fill=fill, outline=outline, width=w)


def line(pts, fill, w):
    g.line([X(*q) for q in pts], fill=fill, width=max(1, int(w * S)), joint="curve")
    for q in (pts[0], pts[-1]):
        oval(q[0], q[1], w / 2, w / 2, fill)


FONT = next(f for f in ("C:/Windows/Fonts/segoeui.ttf", "/System/Library/Fonts/Helvetica.ttc") if os.path.exists(f))
font = lambda s: ImageFont.truetype(FONT, s)


def text(p, t, s=20, f=(255, 255, 255)):
    g.text(p, t, font=font(s), fill=f, anchor="mm", stroke_width=3, stroke_fill=(40, 32, 22))


def rect(x1, z1, x2, z2, fill):
    g.rectangle([X(x1, z2), X(x2, z1)], fill=fill)


PIT, TERRACE, RIM = (190, 170, 132), (210, 192, 154), (228, 214, 180)
rect(-88, -88, 88, 88, PIT)
rect(-88, 20, 88, 88, TERRACE)
rect(24, -30, 88, 88, TERRACE)
rect(-88, 46, 88, 88, RIM)
rect(50, -30, 88, 88, RIM)
rect(4, 46, 18, 58, TERRACE)
for p, r in d["yards"]:
    oval(*p, *r, (200, 180, 140))
oval(-46, -28, 24, 16, (110, 200, 196))
oval(-46, -28, 24 * .86, 16 * .86, (50, 160, 166))
for n, a, b, w, buried in d["ramps"]:
    box((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (w if a[0] == b[0] else 16) / 2, (w if a[1] == b[1] else 16) / 2, 0, (214, 176, 120) if not buried else (176, 146, 110), (120, 90, 50), 2)
for n, k, w, p in d["roads"]:
    line(p, (172, 148, 108) if k == "Street" else (184, 160, 120), w)
line(d["haul"], (196, 120, 60), .3)
for b in d["lanes"]:
    box(*b[1:6], (240, 200, 120), (200, 120, 40), 1)
for p, r in d["heaps"]:
    oval(*p, r, r, (170, 160, 146), (90, 80, 70), 2)
for m, p, hx, hz, yaw in d["walls"] + d["behind"]:
    box(*p, hx, hz, yaw, (150, 120, 84) if "Berm" in m else (110, 88, 64) if "Corner" not in m and "End" not in m else (90, 60, 50), (60, 46, 34))
for b in d["rubble"]:
    box(*b[1:6], (150, 130, 110), (80, 60, 50), 1)

COLORS = {"Rock": (134, 118, 98), "Block": (236, 226, 204), "Grass": (178, 176, 84), "Bush": (110, 134, 70), "Reeds": (120, 160, 80), "Fence": (90, 90, 96), "HaulTruck": (236, 176, 40), "BucketWheel": (200, 120, 50),
          "Excavator": (236, 160, 40), "DrillRig": (210, 110, 60), "Trailer": (120, 160, 190), "Keg": (190, 50, 50), "Dynamite": (190, 50, 50), "Kestrel": (240, 234, 220), "Parasol": (230, 90, 90), "Barrier": (230, 230, 230)}


def color(n):
    return next((c for k, c in COLORS.items() if k in n), (130, 110, 90))


pines = []
for n, p, hx, hz, yaw in d["dressing"] + d["outside"]:
    if "Pine" in n:
        pines.append((p, hx))
    else:
        box(*p, max(hx, .25), max(hz, .2), yaw, color(n), (70, 60, 40) if "Rock" in n else None)
for n, p, hx, hz, yaw, v in d["props"]:
    box(*p, hx, hz, yaw, color(n), (230, 60, 230) if v else (50, 40, 30), 2)
for n, p, hx, hz, doors in d["structures"]:
    box(*p, hx, hz, 0, (206, 176, 136), (90, 50, 36), 4)
for b in d["solids"]:
    if b[0].startswith("wall of"):
        box(*b[1:6], (90, 50, 36))
    elif b[0].split(" ")[0] in ("Quarry_ArenaRock", "Quarry_Siren", "Quarry_CableMast"):
        box(*b[1:6], (170, 70, 60), (40, 20, 20), 2)
    elif b[0].startswith("side of"):
        box(*b[1:6], (110, 88, 64))
over = Image.new("RGBA", im.size, (0, 0, 0, 0))
o = ImageDraw.Draw(over)
for p, r in pines:
    o.ellipse([X(p[0] - r, p[1] + r), X(p[0] + r, p[1] - r)], fill=(70, 104, 62, 210), outline=(36, 56, 34, 255))
for n, p, r in d["quests"]:
    o.ellipse([X(p[0] - r, p[1] + r), X(p[0] + r, p[1] - r)], outline=(40, 120, 220, 220), width=3)
for p in d["blasts"]:
    o.ellipse([X(p[0] - 9, p[1] + 9), X(p[0] + 9, p[1] - 9)], outline=(220, 40, 40, 200), width=4)
for p in d["camps"]:
    o.ellipse([X(p[0] - 3, p[1] + 3), X(p[0] + 3, p[1] - 3)], outline=(150, 70, 200, 255), width=3)
o.ellipse([X(68 - 17, 66 + 17), X(68 + 17, 66 - 17)], outline=(160, 30, 30, 220), width=5)
o.line([X(*q) for q in d["ropeway"]], fill=(40, 40, 60, 220), width=4)
im.paste(over, (0, 0), over)
g = ImageDraw.Draw(im)
for p in d["charges"]:
    oval(*p, .5, .5, (255, 80, 40), (80, 0, 0), 1)
for p in d["seats"]:
    oval(*p, .35, .35, (255, 255, 255), (0, 0, 0), 1)
for p in d["caches"]:
    oval(*p, .8, .8, (200, 120, 240), (60, 0, 90), 2)
for p in d["rocks"]:
    oval(*p, .9, .9, (250, 150, 60), (90, 40, 0), 2)
for p in d["boxes"]:
    box(*p, .6, .6, 45, (230, 30, 30), (255, 255, 255), 2)
for n, p, v in d["containers"]:
    box(*p, .5, .5, 45, (255, 120, 255) if v else (255, 230, 60), (0, 0, 0))
for n, p, boss, way in d["squads"]:
    if len(way) > 1:
        g.line([X(*q) for q in way + way[:1]], fill=(230, 70, 50), width=2)
    r = 1.4 if boss else .8
    oval(*p, r, r, (230, 30, 30), (255, 255, 255), 2)
for p in d["reinforcements"]:
    text(X(*p), "R", 20, (255, 160, 120))
for n, p in d["exits"]:
    oval(*p, 2, 2, None, (30, 160, 70), 6)
    text(X(p[0], p[1] + 3), n, 22, (150, 255, 170))
for i, p in enumerate(d["starts"]):
    oval(*p, 1.4, 1.4, (60, 140, 255), (255, 255, 255), 2)
    text(X(p[0], p[1] + 2.6), "S%d" % (i + 1), 22, (180, 210, 255))
for t, x, z in (("Weigh Station", -66, -84), ("Turquoise Lake", -46, -28), ("Pit Floor", -26, 0), ("Garage", 4, -55), ("Crusher Plant", 60, -30.8), ("Drill Field", -20, 43), ("Statue Yard", 40, -8), ("Cable Station", -66, 70), ("Canteen", -10, 74), ("Magazine", 68, 66)):
    text(X(x, z), t, 28, (255, 240, 200))
for v in range(-80, 81, 20):
    text(X(v, -94), str(v), 20)
    text(X(-96, v), str(v), 20)
g.rectangle([X(-88, 88), X(88, -88)], outline=(60, 40, 20), width=3)
im.resize((W * 5 // 6, W * 5 // 6), Image.LANCZOS).save(out)
