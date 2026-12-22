"""Draws the camp from above: painted ground, paths, quarters, dressing and buildings, with names.

python tools/textures/camp_plan.py <camp.json> <plan.png> [ground.png]

camp.json is a dump of the game's own data and logic (CampQuarters, CampDressingPlan, CampPaths): quarters, pieces,
things, doors, lines. ground.png is the ground alone without names.
"""
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import ground

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, "..", "..", "Assets", "_Project", "Resources")
PX, METERS = 48, 32
N = PX * METERS
NAMES = {"trader_post": "Trader Post", "weapon_dealer": "Weapon Dealer", "armor_dealer": "Armor Dealer", "scrap_dealer": "Scrap Dealer", "tailor_tent": "Tailor",
         "storage": "Storage", "weapon_forge": "Weapon Forge", "armor_forge": "Armor Forge", "container": "Locker"}
QUARTER = {"storage": "workyard", "weapon_forge": "workyard", "armor_forge": "workyard", "container": "departure"}


def font(size):
    return ImageFont.truetype(os.path.join(RES, "UI", "BebasNeue-Regular.ttf"), size)


def at(x, z):
    return x * PX, (METERS - z) * PX


def paint_ground(camp):
    out = np.asarray(Image.open(os.path.join(RES, "Textures", "BaseGround_Flat.png")).convert("RGB").resize((N, N), Image.LANCZOS), float).copy()
    col, row = np.meshgrid(np.arange(N), np.arange(N))
    X, Z = (col + 0.5) / PX, METERS - (row + 0.5) / PX
    inside = np.full((N, N), -9.0)
    for i, line in enumerate(camp["lines"]):
        half = 1.05 if i < camp["main"] else 0.62
        for (ax, az), (bx, bz) in list(zip(line, line[1:])) or [(line[0], line[0])]:
            t = np.clip(((X - ax) * (bx - ax) + (Z - az) * (bz - az)) / max(1e-6, (bx - ax) ** 2 + (bz - az) ** 2), 0, 1)
            inside = np.maximum(inside, half - np.hypot(X - ax - t * (bx - ax), Z - az - t * (bz - az)))
    for x, z in camp["doors"]:
        inside = np.maximum(inside, 1.05 - np.hypot(X - x - 0.5, Z - z - 0.5))
    rng = np.random.default_rng(3)
    inside += (np.asarray(Image.fromarray((rng.random((90, 90)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC), float) / 255 - 0.5) * 0.5
    n = 12 * PX
    earth = np.asarray(Image.open(os.path.join(ground.OUT, "dirt.png")).convert("RGB").resize((n, n)), float)[row % n, col % n]
    out[inside > -0.27] = (earth * 0.95)[inside > -0.27]
    out[inside > 0] = np.clip(earth * 1.25, 0, 255)[inside > 0]
    img = Image.fromarray(out.astype(np.uint8))
    atlas = Image.open(os.path.join(RES, "Camp", "CampQuarters.png"))
    s = atlas.size[0]
    for q in camp["quarters"]:
        x0, z0, x1, z1 = q["ground"]
        u0, v0, u1, v1 = q["uv"]
        patch = atlas.crop((round(u0 * s), round((1 - v1) * s), round(u1 * s), round((1 - v0) * s))).resize((round((x1 - x0) * PX), round((z1 - z0) * PX)), Image.LANCZOS)
        left, top = at(q["anchor"][0] + x0, q["anchor"][1] + z1)
        img.paste(patch, (round(left), round(top)), patch)
    return img


def text(d, x, y, words, size, fill=(255, 255, 255)):
    d.text((x, y), words, font=font(size), anchor="mm", fill=fill, stroke_width=3, stroke_fill=(30, 26, 22))


def draw(camp, img):
    d = ImageDraw.Draw(img, "RGBA")
    colors = {q["key"]: tuple(int(c * 255) for c in q["color"]) for q in camp["quarters"]}
    for p in sorted(camp["pieces"], key=lambda p: p["roof"]):
        if not p["vis"]:
            continue
        a, (x, z), (x0, z0, x1, z1) = np.radians(p["yaw"]), p["at"], p["size"]
        corners = [at(x + u * np.cos(a) + v * np.sin(a), z - u * np.sin(a) + v * np.cos(a)) for u, v in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))]
        d.polygon(corners, fill=colors[p["q"]] + (170 if p["solid"] else 60,), outline=(25, 20, 16))
        cx, cy = at((p["area"][0] + p["area"][2]) / 2, (p["area"][1] + p["area"][3]) / 2)
        d.text((cx, cy), p["m"], font=font(14), anchor="mm", fill="white", stroke_width=2, stroke_fill=(25, 20, 16))
    for t in camp["things"]:
        x0, z0, x1, z1 = t["rect"]
        (left, top), (right, bottom) = at(x0, z1), at(x1, z0)
        mx, my, fixed = (left + right) / 2, (top + bottom) / 2, not t["id"]
        fill = (96, 84, 70) if fixed else colors[QUARTER.get(t["id"], "market")]
        d.rounded_rectangle((left, top, right, bottom), 10, fill=fill + (235,), outline=(25, 20, 16), width=3)
        door = [(mx - 24, bottom - 7, mx + 24, bottom), (left, my - 24, left + 7, my + 24), (mx - 24, top, mx + 24, top + 7), (right - 7, my - 24, right, my + 24)][t["rot"]]
        d.rectangle(door, fill=(250, 226, 150))
        text(d, mx, my, ("Gate" if z0 > 25 else "Home") if fixed else NAMES.get(t["id"], t["id"]), 30)
    for q in camp["quarters"]:
        x0, z0, x1, z1 = q["ground"]
        x, y = at(q["anchor"][0] + (x0 + x1) / 2, q["anchor"][1] + z0 + 0.9)
        text(d, x, y, q["name"].upper(), 46, colors[q["key"]])
    return img


if __name__ == "__main__":
    data = json.load(open(sys.argv[1]))
    picture = paint_ground(data)
    if len(sys.argv) > 3:
        picture.save(sys.argv[3])
    draw(data, picture).save(sys.argv[2])
