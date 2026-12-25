"""The dressing pieces of the camp: fire place with seats, workshop corner, supplies, laundry, wood pile, target range,
water point, map table, lamps. One FBX (Resources/Camp/Camp_Dressing.fbx) with every piece once, an empty "Piece_*" at
yaw 0, laid out in rows like in a shop.

Where the pieces stand, how often, and to which quarter of the camp they belong is written in Scripts/Hub/CampQuarters.cs,
with the size of every piece (the numbers this file prints with run.py --only Camp_Dressing). The game takes a piece away
while something is built on it. A new piece: model it here, export, enter it there.
"""
import re

from camp.common import *  # noqa: F401,F403
from camp.common import m, ms
from camp import deco, memories
from kit2 import life, stories

_n = [0]


def piece(r, name):
    """A new piece on the next place of the row (6 m apart, 6 in a row)."""
    i = _n[0]
    _n[0] += 1
    return grp("Piece_" + name, r, (i % 6 * 6.0, 0, i // 6 * 6.0))


def adopt(g, fn, *args, scale=1.0):
    """Puts a prop of the raid kit under the group: its parts are only looked at, so they are all Deco_."""
    try:
        src = fn(*args)
        if src is None:
            raise TypeError
        kids = list(src.children)
    except TypeError:
        src = lp.empty("Tmp")
        fn(src)
        kids = list(src.children)
    inner = grp("Kit", g)
    inner.scale = (scale,) * 3
    for k in kids:
        k.parent = inner
    bpy.data.objects.remove(src, do_unlink=True)
    for o in list(inner.children_recursive):
        if o.name.startswith("COL_"):
            bpy.data.objects.remove(o, do_unlink=True)
        elif o.type == 'MESH' and not o.name.startswith("Deco_"):
            o.name = "Deco_" + re.sub(r"^(Prop|Floor|Wall)_?", "", o.name)
    return inner


def fire_place(r):
    g = piece(r, "Fire")
    cyl("Deco_Ash", 0.62, 0.04, (0, 0.02, 0), m("soot"), g, verts=11)
    rng = random.Random(8)
    for i in range(12):
        a = 2 * math.pi * i / 12
        s = rng.uniform(0.13, 0.18)
        blob("Deco_Stone", (s * 1.15, s, s), (math.cos(a) * 0.68, s * 0.6, math.sin(a) * 0.68), ms("stone_d", "stone", "stone_l"), g, seed=i, subdiv=1, squash_below=-s * 0.4)
    for i in range(6):
        p = grp("Log", g, (0, 0.14, 0), rot=(0, i * 60 + 8, 0))
        cyl("Deco_Log", 0.07, 0.62, (0.24, 0.06, 0), ms("wood_x", "wood", "soot"), p, verts=6, rot=(0, 0, 66), tone=lambda f: f.index % 2)
    cyl("Deco_Embers", 0.3, 0.06, (0, 0.06, 0), m("Glow_hot"), g, verts=8)
    for sx in (-1, 1):  # spit with a pot
        seg("Deco_Fork", (sx * 0.78, 0, 0.1), (sx * 0.74, 0.95, 0.1), 0.06, 0.06, m("wood_d"), g)
        seg("Deco_Fork", (sx * 0.74, 0.84, 0.1), (sx * 0.62, 1.06, 0.1), 0.045, 0.045, m("wood_d"), g)
    seg("Deco_Spit", (-0.95, 0.96, 0.1), (0.95, 0.96, 0.1), 0.045, 0.045, m("steel_d"), g)
    loft("Deco_Pot", [(0.0, 0.13, 0, 0), (0.08, 0.2, 0, 0), (0.24, 0.2, 0, 0), (0.28, 0.17, 0, 0)], (0.05, 0.5, 0.1), ms("steel_d", "steel"), g, sides=8, tone=lambda f: f.index % 2)
    cyl("Deco_Stew", 0.165, 0.02, (0.05, 0.785, 0.1), m("rust"), g, verts=8)
    # seats: two logs, two stumps, a crate, an old couch with its back to the tent
    for i, ln in enumerate((1.5, 1.7)):
        g = piece(r, "SeatLog" + "AB"[i])
        cyl("Deco_Trunk", 0.23, ln, (0, 0.3, 0), ms("wood_d", "wood_x", "wood_n"), g, verts=8, rot=(0, 0, 90), tone=lambda f: 2 if abs(f.normal.y) > 0.8 else f.index % 2)
        for s in (-1, 1):
            box("Deco_Chock", (0.16, 0.14, 0.5), (s * ln * 0.3, 0.07, 0), m("wood_x"), g, bevel=0.015)
        box("Deco_SeatCut", (ln * 0.9, 0.05, 0.3), (0, 0.51, 0), m("wood_n"), g, bevel=0.012)
        if i == 0:
            sheet("Deco_Blanket", lambda u, v: (-0.5 + 0.55 * u, 0.55 if v < 0.6 else 0.55 - (v - 0.6) * 0.9, 0.17 - 0.44 * min(v, 0.9)), 4, 4, ms("blue", "cream", "blue_d"), g, tone=lambda a, b: (0, 1, 2, 1)[a], t=0.0)
        else:
            cyl("Deco_Mug", 0.05, 0.1, (0.45, 0.58, 0), m("red"), g, verts=7)
    g = piece(r, "Stump")
    cyl("Deco_Stump", 0.25, 0.44, (0, 0.22, 0), ms("wood_d", "wood_x", "wood_n"), g, verts=9, r2=0.22, bevel=0.015, tone=lambda f: 2 if f.normal.y > 0.8 else f.index % 2)
    cyl("Deco_Rings", 0.12, 0.012, (0.02, 0.445, 0), m("wood_l"), g, verts=9)
    g = piece(r, "Couch")
    adopt(g, life.Couch_Outdoor, scale=0.95)
    # string of lights on two poles over the place
    g = piece(r, "Lights")
    for px, pz in ((-2.5, 1.9), (2.6, 2.1)):
        box("Deco_PoleFoot", (0.3, 0.16, 0.3), (px, 0.08, pz), ms("stone_d", "stone"), g, bevel=0.03, tone=top_light)
        box("Deco_Pole", (0.09, 2.7, 0.09), (px, 1.35, pz), m("wood_d"), g, bevel=0.012)
    n = 9
    pts = [(-2.5 + 5.1 * i / n, 2.62 - 0.55 * math.sin(math.pi * i / n), 1.9 + 0.2 * i / n) for i in range(n + 1)]
    for a, b in zip(pts, pts[1:]):
        seg("Deco_Wire", a, b, 0.02, 0.02, m("black"), g)
    for i, p in enumerate(pts[1:-1]):
        blob("Deco_Bulb", (0.065, 0.085, 0.065), (p[0], p[1] - 0.1, p[2]), m("Glow" if i % 3 else "Glow_hot"), g, subdiv=1, jit=0.0)


def workshop(r):
    g = piece(r, "WorkshopRoof")
    for px in (-1.9, 1.75):
        for pz, h in ((-1.3, 2.15), (1.5, 2.75)):
            box("Deco_Post", (0.13, h, 0.13), (px, h / 2, pz), ms("wood_x", "wood_d"), g, bevel=0.015, tone=top_light)
    for px in (-1.9, 1.75):
        seg("Deco_Beam", (px, 2.72, 1.65), (px, 2.1, -1.5), 0.09, 0.11, m("wood_d"), g)
    tin_roof("Deco_RoofTin", -2.15, 2.0, 1.75, 2.85, -1.65, 2.2, g, n=14, seed=21, patches=2)
    boards = ("wood", "wood_g", "wood_l", "wood")
    for i in range(12):
        box("Deco_Wall", (0.27, 1.35 + 0.08 * (i * 7 % 3), 0.05), (-1.72 + i * 0.3, 0.8, 1.52), m(boards[i % 4]), g, bevel=0.0)
    for i in range(8):  # license plates and tools on the wall
        box("Deco_Plate", (0.26, 0.14, 0.02), (-1.5 + (i % 4) * 0.36, 1.0 + (i // 4) * 0.2, 1.485), m(("cream", "yellow", "blue_l", "red")[i * 3 % 4]), g, bevel=0.0, rot=(0, 0, i * 5 % 9 - 4))
    hammer(g, 0.4, 1.15, 1.46, rot=(0, 0, 10), s=1.2)
    gear(g, 0.95, 1.15, 1.46, 0.2, 0.05, "steel_l")
    gear(g, 1.3, 0.95, 1.46, 0.14, 0.05, "rust")
    lantern(g, -0.1, 1.95, -0.2, 1.3, hook=0.35)
    g = piece(r, "Workbench")
    adopt(g, stories.Workbench)
    g = piece(r, "Engine")  # an engine on a pallet, half taken apart
    pallet(g, 0, 0, 0, 1.0, 0.8)
    box("Deco_Block", (0.62, 0.4, 0.42), (0, 0.36, 0), ms("steel_d", "steel"), g, bevel=0.03, tone=top_light)
    for s in (-1, 1):
        box("Deco_Head", (0.6, 0.14, 0.16), (0, 0.62, s * 0.14), m("rust_d"), g, bevel=0.015, rot=(s * 24, 0, 0))
        for i in range(3):
            cyl("Deco_Pipe", 0.035, 0.18, (-0.2 + i * 0.2, 0.68, s * 0.24), m("steel_l"), g, verts=6, rot=(s * 40, 0, 0))
    wheel(g, -0.37, 0.4, 0, 0.17, 0.05, rot=(0, 90, 0), name="Deco_Pulley")
    g = piece(r, "Tires")
    for i in range(3):
        wheel(g, 0.02 * i, 0.1 + i * 0.19, -0.02 * i, 0.36 - 0.015 * i, 0.18, name="Deco_Tire")
    wheel(g, 0.52, 0.34, 0.1, 0.34, 0.17, rot=(68, 70, 0), name="Deco_Tire")
    g = piece(r, "SawHorse")
    for s in (-1, 1):
        for a in (-1, 1):
            seg("Deco_Leg", (s * 0.55, 0.62, 0), (s * 0.55, 0, a * 0.26), 0.06, 0.06, m("wood_d"), g)
        box("Deco_Top", (0.09, 0.09, 0.44), (s * 0.55, 0.65, 0), m("wood"), g, bevel=0.0)
    for i in range(3):
        box("Deco_Plank", (1.8, 0.05, 0.17), (0.06 * i, 0.72, -0.18 + i * 0.18), m(("wood_n", "wood_l", "wood_n")[i]), g, bevel=0.0, rot_y=2 - i * 2)
    box("Deco_SawBlade", (0.5, 0.012, 0.13), (0.1, 0.755, 0.02), m("Silver"), g, bevel=0.0, rot_y=24)
    box("Deco_SawGrip", (0.12, 0.035, 0.13), (-0.16, 0.76, 0.14), m("red"), g, bevel=0.0, rot_y=24)


def supplies(r):
    g = piece(r, "TarpStack")
    pallet(g, 0, 0, 0, 1.9, 1.5)
    for i, (cx, cz) in enumerate(((-0.5, -0.33), (0.45, -0.33), (-0.5, 0.4), (0.45, 0.4))):
        crate(g, cx, 0.12, cz, 0.82, i * 3 - 4, h=0.62, name="Deco_Crate")
    crate(g, -0.05, 0.76, 0.1, 0.78, 8, h=0.55, name="Deco_Crate")
    # a tarp pulled over the back half, tied down

    def tarp(u, v):
        px, pz = -0.98 + 1.96 * u, 0.98 - 1.25 * v
        lift = 1.42 - 0.62 * abs(2 * u - 1) ** 1.6
        hang = 0.72 * max(0.0, 1 - v * 3.2) + 0.1 * math.sin(u * 9) * v
        return (px, lift - hang, pz)
    sheet("Deco_Tarp", tarp, 7, 6, ms("green_d", "green", "olive"), g, tone=lambda i, j: (i * 2 + j) % 3, t=0.0)
    seg("Deco_Rope", (-0.99, 0.7, 0.1), (0.99, 0.72, 0.02), 0.03, 0.03, m("canvas_l"), g)
    g = piece(r, "Barrels")
    barrel(g, 0.1, 0, 0.25, 0.3, 0.86, "blue", "blue_d", name="Deco_Barrel")
    barrel(g, 0.38, 0, -0.35, 0.3, 0.86, "red", "red_d", yaw=40, name="Deco_Barrel")
    barrel(g, -0.42, 0, -0.15, 0.3, 0.86, "green", "green_d", yaw=80, name="Deco_Barrel")
    g = piece(r, "Sacks")
    pallet(g, 0, 0, 0, 1.3, 0.9)
    for i, (sx, sy, sz) in enumerate(((-0.36, 0.12, 0.02), (0.05, 0.12, -0.05), (0.42, 0.12, 0.05), (-0.14, 0.42, 0.0), (0.26, 0.42, 0.02))):
        sack(g, sx, sy, sz, 0.42, i * 35, seed=i + 2)
    g = piece(r, "Cart")  # a hand cart that just came in
    box("Deco_Bed", (1.0, 0.08, 1.5), (0, 0.56, 0), ms("wood_x", "wood"), g, bevel=0.012, tone=top_light)
    for s in (-1, 1):
        box("Deco_Side", (0.06, 0.32, 1.5), (s * 0.5, 0.74, 0), m("wood_l" if s > 0 else "wood"), g, bevel=0.01, rot=(0, 0, -s * 8))
        wheel(g, s * 0.6, 0.38, 0.1, 0.38, 0.1, rot=(0, 90, 0), name="Deco_Wheel")
        seg("Deco_Shaft", (s * 0.36, 0.55, -0.7), (s * 0.3, 0.16, -1.65), 0.06, 0.06, m("wood_d"), g)
    seg("Deco_Grip", (-0.36, 0.18, -1.6), (0.36, 0.18, -1.6), 0.05, 0.05, m("wood_n"), g)
    crate(g, -0.12, 0.6, 0.32, 0.62, 5, h=0.45, name="Deco_Crate")
    sack(g, 0.16, 0.6, -0.36, 0.44, 20, seed=9)
    jerry(g, -0.3, 0.6, -0.4, 15)


def yard(r):
    # laundry between two posts
    g = piece(r, "Laundry")
    adopt(g, life.Clothesline_Colorful, scale=0.95)
    g = piece(r, "Washtub")
    cyl("Deco_Tub", 0.36, 0.34, (0, 0.17, 0), ms("steel", "tin", "tin_l"), g, verts=10, r2=0.44, tone=lambda f: 2 if f.normal.y > 0.7 else f.index % 2)
    cyl("Deco_Water", 0.38, 0.02, (0, 0.335, 0), m("water"), g, verts=10)
    box("Deco_Board", (0.3, 0.56, 0.04), (0.1, 0.4, 0.1), ms("wood_l", "wood_n"), g, bevel=0.01, rot=(-28, 0, 0), tone=lambda f: f.index % 2)
    # wood pile and chopping block
    g = piece(r, "WoodPile")
    for row, n in enumerate((8, 7, 6, 4)):
        for i in range(n):
            cyl("Deco_Log", 0.135, 0.8, (-0.98 + row * 0.13 + i * 0.27, 0.15 + row * 0.235, 0.03 * ((i * 3 + row) % 3 - 1)), ms("wood_d", "wood_x", "wood_n"), g, verts=7, rot=(90, 0, 0),
                tone=lambda f: 2 if abs(f.normal.y) > 0.8 else f.index % 2)
    for s in (-1, 1):
        box("Deco_Stake", (0.09, 1.15, 0.09), (s * 1.17, 0.57, 0), m("wood_d"), g, bevel=0.012)
    g = piece(r, "ChopBlock")
    cyl("Deco_Stump", 0.31, 0.46, (0, 0.23, 0), ms("wood_d", "wood_x", "wood_n"), g, verts=9, r2=0.28, bevel=0.02, tone=lambda f: 2 if f.normal.y > 0.8 else f.index % 2)
    seg("Deco_AxeShaft", (0.02, 0.5, 0.0), (0.42, 0.98, 0.05), 0.045, 0.045, m("wood_n"), g)
    box("Deco_AxeHead", (0.09, 0.2, 0.06), (0.04, 0.5, 0), ms("steel_l", "red"), g, bevel=0.012, rot=(0, 0, 40), tone=lambda f: 1 if f.center.y > 0.04 else 0)
    for i, (x, z, a) in enumerate(((0.55, -0.3, 20), (-0.52, 0.25, 70), (-0.35, -0.5, 130), (0.62, 0.3, 100))):
        prism("Deco_Split", [(-0.09, 0), (0.09, 0), (0, 0.13)], 0.2, (x, 0, z), ms("wood_n", "wood_d"), g, rot_y=a, tone=lambda f: 1 if f.normal.y < -0.3 else 0)
    # target range: two dummies, a painted disc, straw bales
    g = piece(r, "DummyRed")
    dummy(g, 0, 0, 0, "red", "red_d", yaw=0, head="sand", name="Deco_Dummy")
    g = piece(r, "DummyBlue")
    dummy(g, 0, 0, 0, "blue", "blue_d", yaw=-10, head="sand", plate="steel", name="Deco_Dummy")
    g = piece(r, "Target")
    for s in (-1, 1):
        seg("Deco_Leg", (s * 0.42, 0, -0.12), (s * 0.12, 1.75, 0.08), 0.07, 0.07, m("wood_d"), g)
    seg("Deco_Leg", (0, 0, 0.6), (0, 1.65, 0.1), 0.07, 0.07, m("wood_d"), g)
    for i, (rad, k) in enumerate(((0.52, "straw"), (0.42, "cream"), (0.3, "red"), (0.17, "cream"), (0.08, "red"))):
        cyl("Deco_Disc", rad, 0.1 + i * 0.012, (0, 1.12, -0.07), m(k), g, verts=12, rot=(84, 0, 0))
    for i, (x, y, a) in enumerate(((0.12, 1.22, 8), (-0.2, 0.98, -6))):
        seg("Deco_Arrow", (x, y, -0.12), (x + 0.03, y + 0.05, -0.62), 0.022, 0.022, m("wood_n"), g)
        box("Deco_Fletch", (0.07, 0.07, 0.1), (x + 0.03, y + 0.05, -0.6), m("yellow"), g, bevel=0.0)
    g = piece(r, "Bale")
    box("Deco_Bale", (1.05, 0.5, 0.6), (0, 0.25, 0), ms("sand_d", "straw", "sand_l"), g, bevel=0.05, tone=three)
    for s in (-1, 1):
        box("Deco_Twine", (0.03, 0.52, 0.62), (s * 0.27, 0.25, 0), m("red_d"), g, bevel=0.0)
    # map table
    g = piece(r, "MapTable")
    for sx in (-1, 1):
        cyl("Deco_Reel", 0.12, 0.62, (0, 0.36, 0), m("wood_d"), g, verts=8) if sx > 0 else None
    for y in (0.05, 0.72):
        cyl("Deco_ReelDisc", 0.66, 0.08, (0, y, 0), ms("wood_d", "wood", "wood_l"), g, verts=14, bevel=0.012, tone=three)
    box("Deco_Map", (0.72, 0.012, 0.5), (0.02, 0.77, 0.02), m("paper"), g, bevel=0.0, rot_y=14)
    for i, (x, z, a, k) in enumerate(((-0.12, 0.05, 20, "green_l"), (0.14, -0.04, -30, "sand_d"), (0.05, 0.12, 60, "blue_l"))):
        box("Deco_MapInk", (0.2, 0.014, 0.1), (x, 0.772, z), m(k), g, bevel=0.0, rot_y=a)
    box("Deco_MapRoute", (0.4, 0.016, 0.02), (0.02, 0.774, 0.0), m("red"), g, bevel=0.0, rot_y=-24)
    lantern(g, -0.36, 0.76, 0.26, 0.95)
    cyl("Deco_Mug", 0.05, 0.1, (0.4, 0.81, 0.24), m("blue"), g, verts=7)
    for i in range(2):
        g = piece(r, "Stool" + "AB"[i])
        crate(g, 0, 0, 0, 0.46, 0, h=0.42, lid=True, name="Deco_Stool")
        box("Deco_Cushion", (0.4, 0.07, 0.4), (0, 0.45, 0), m("green" if i else "red"), g, bevel=0.025)
    # water point
    g = piece(r, "Pump")
    box("Deco_Slab", (0.9, 0.12, 0.8), (0, 0.06, 0.1), ms("stone_d", "stone", "stone_l"), g, bevel=0.03, tone=three)
    cyl("Deco_Pump", 0.1, 0.95, (0, 0.55, 0.2), ms("green_d", "green"), g, verts=8, tone=lambda f: f.index % 2)
    cyl("Deco_PumpTop", 0.13, 0.12, (0, 1.06, 0.2), m("green_d"), g, verts=8, r2=0.05)
    seg("Deco_Spout", (0, 0.82, 0.16), (0, 0.76, -0.22), 0.08, 0.08, m("green_d"), g)
    seg("Deco_Handle", (0.02, 0.98, 0.26), (0.5, 1.2, 0.42), 0.045, 0.045, m("rust"), g)
    cyl("Deco_Bucket", 0.14, 0.26, (0, 0.25, -0.2), m("steel_l"), g, verts=8, r2=0.17)
    g = piece(r, "Trough")
    prism("Deco_Trough", [(-0.34, 0.5), (0.34, 0.5), (0.24, 0.08), (-0.24, 0.08)], 0.75, (0, 0, 0), ms("wood_d", "wood"), g, bevel=0.015, tone=top_light)
    box("Deco_Water", (1.36, 0.02, 0.54), (0, 0.505, 0), m("water"), g, bevel=0.0)
    for s in (-1, 1):
        box("Deco_Foot", (0.12, 0.12, 0.66), (s * 0.55, 0.06, 0), m("wood_x"), g, bevel=0.0)
        box("Deco_Rim", (1.54, 0.07, 0.08), (0, 0.51, s * 0.32), m("wood_l"), g, bevel=0.01)


def gate_guard(r):
    # sandbags beside the way out, a notice board
    g = piece(r, "GateBags")
    for row, xs in enumerate(((-0.62, 0.0, 0.62), (-0.3, 0.32), (0.02,))):
        for k, bx in enumerate(xs):
            box("Deco_Bag", (0.6, 0.23, 0.38), (bx, 0.115 + row * 0.205, 0.02 * k), m(("sand", "sand_d", "sand_l")[(row + k) % 3]), g, bevel=0.07, rot_y=(k * 7 + row * 5) % 11 - 5)
    g = piece(r, "Notice")
    for s in (-1, 1):
        box("Deco_Post", (0.1, 1.75, 0.1), (s * 0.62, 0.87, 0), ms("wood_x", "wood_d"), g, bevel=0.012, tone=top_light)
    for i in range(4):
        box("Deco_Board", (1.3, 0.2, 0.05), (0, 0.82 + i * 0.215, -0.01), m(("wood", "wood_l", "wood_g", "wood")[i]), g, bevel=0.008)
    box("Deco_RoofNotice", (1.55, 0.06, 0.4), (0, 1.82, -0.05), ms("rust_d", "rust"), g, bevel=0.012, rot=(-10, 0, 0), tone=top_light)
    for i, (x, y, w, h, k, a) in enumerate(((-0.4, 1.3, 0.28, 0.36, "paper", 4), (-0.02, 1.36, 0.3, 0.24, "yellow", -5), (0.38, 1.28, 0.26, 0.38, "paper", 2), (-0.12, 0.98, 0.3, 0.22, "paper", -3), (0.3, 0.92, 0.22, 0.2, "red", 6))):
        box("Deco_Paper", (w, h, 0.012), (x, y, -0.045), m(k), g, bevel=0.0, rot=(0, 0, a))
        box("Deco_Ink", (w * 0.6, 0.03, 0.014), (x, y + h * 0.2, -0.047), m("black"), g, bevel=0.0, rot=(0, 0, a))
        box("Deco_Ink", (w * 0.7, 0.02, 0.014), (x, y - h * 0.05, -0.047), m("steel"), g, bevel=0.0, rot=(0, 0, a))


def lamp(r):
    adopt(piece(r, "Lamp"), deco.lamp_)


def new_pieces(r):
    # goods laid out for sale: a low table with a cloth, baskets of fruit, tins and a roll of cloth
    g = piece(r, "GoodsTable")
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_Leg", (0.09, 0.62, 0.09), (sx * 0.88, 0.31, sz * 0.36), m("wood_x"), g, bevel=0.0)
    box("Deco_Board", (2.05, 0.07, 0.95), (0, 0.65, 0), ms("wood", "wood_l"), g, bevel=0.012, tone=top_light)
    box("Deco_Cloth", (1.1, 0.02, 0.98), (-0.36, 0.695, 0), ms("red_d", "red"), g, bevel=0.0, tone=top_light)
    box("Deco_ClothFront", (1.1, 0.3, 0.02), (-0.36, 0.55, -0.49), m("red"), g, bevel=0.0)
    for i in range(3):
        box("Deco_ClothStripe", (0.12, 0.302, 0.024), (-0.72 + i * 0.36, 0.55, -0.49), m("cream"), g, bevel=0.0)
    rng = random.Random(4)
    for bx, bz, key in ((-0.68, 0.08, "orange"), (-0.2, -0.06, "leaf_l")):
        cyl("Deco_Basket", 0.17, 0.15, (bx, 0.78, bz), ms("wood_n", "straw"), g, verts=8, r2=0.22, tone=lambda f: f.index % 2)
        for k in range(6):
            a = k * 1.05
            blob("Deco_Fruit", (0.07, 0.065, 0.07), (bx + math.cos(a) * 0.1 * (k > 0), 0.89 + (k == 0) * 0.05, bz + math.sin(a) * 0.1 * (k > 0)), m(key), g, subdiv=1, seed=k + rng.randrange(9))
    for i, key in enumerate(("steel_l", "yellow", "blue_l", "steel_l")):
        cyl("Deco_Tin", 0.075, 0.17, (0.36 + (i % 2) * 0.2, 0.775, -0.24 + (i // 2) * 0.22), ms("steel_l", key), g, verts=8, tone=lambda f: 0 if abs(f.normal.y) > 0.8 else 1)
    cyl("Deco_Roll", 0.09, 0.8, (0.82, 0.78, 0.0), ms("blue", "blue_d", "blue_l"), g, verts=8, rot=(90, 0, 0), tone=lambda f: 2 if abs(f.normal.z) > 0.8 else f.index % 2)
    crate(g, 0.45, 0, 0.05, 0.5, 6, h=0.4, name="Deco_Crate")

    # an oil drum full of glowing coal, the fire of the workyard
    g = piece(r, "Brazier")
    for i in range(3):
        a = i * 2.094 + 0.4
        blob("Deco_Stone", (0.15, 0.1, 0.13), (math.cos(a) * 0.3, 0.07, math.sin(a) * 0.3), ms("stone_d", "stone"), g, seed=i, subdiv=1)
    cyl("Deco_Drum", 0.33, 0.62, (0, 0.45, 0), ms("rust_d", "rust", "steel_d"), g, verts=10, bevel=0.02, tone=lambda f: 2 if f.normal.y > 0.8 else f.index % 2)
    for y in (0.3, 0.6):
        cyl("Deco_Hoop", 0.345, 0.04, (0, y, 0), m("rust_d"), g, verts=10)
    for i in range(5):  # air holes with the glow behind them
        a = -math.pi / 2 + (i - 2) * 0.55
        box("Deco_Hole", (0.09, 0.09, 0.03), (math.cos(a) * 0.325, 0.44, math.sin(a) * 0.325), m("Glow_hot"), g, bevel=0.0, rot_y=90 - math.degrees(a))
    cyl("Deco_Embers", 0.28, 0.05, (0, 0.76, 0), m("Glow_hot"), g, verts=9)
    for i in range(6):
        a = i * 1.05
        blob("Deco_Coal", (0.09, 0.07, 0.09), (math.cos(a) * 0.17, 0.79, math.sin(a) * 0.17), ms("soot", "black"), g, seed=i, subdiv=1)

    # ammunition and rations packed for the next raid
    g = piece(r, "AmmoCrates")
    pallet(g, 0, 0, 0, 1.25, 0.95)
    for i, (cx, cy, cz, yaw) in enumerate(((-0.28, 0.12, 0.18, 3), (0.32, 0.12, 0.2, -4), (0.0, 0.42, 0.2, 5))):
        box("Deco_Box", (0.56, 0.29, 0.36), (cx, cy + 0.145, cz), ms("olive_d", "olive"), g, bevel=0.015, rot_y=yaw, tone=top_light)
        box("Deco_Band", (0.06, 0.3, 0.37), (cx - 0.16, cy + 0.146, cz), m("steel_d"), g, bevel=0.0, rot_y=yaw)
        box("Deco_Mark", (0.16, 0.07, 0.012), (cx + 0.08, cy + 0.16, cz - 0.186), m("yellow"), g, bevel=0.0, rot_y=yaw)
    helmet(g, -0.32, 0.12, -0.27)
    jerry(g, 0.3, 0.12, -0.26, 12, key="green", dark="green_d")


def camp_dressing():
    _n[0] = 0
    r = lp.empty("Camp_Dressing")
    for f in (fire_place, workshop, supplies, yard, gate_guard, lamp, new_pieces):
        f(r)
    memories.trophy_wall(piece, r)
    memories.story_places(piece, r)
    return r


MODELS = {"Camp_Dressing": ("../../Resources/Camp", camp_dressing, None)}
