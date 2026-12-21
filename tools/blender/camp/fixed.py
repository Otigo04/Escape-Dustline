"""What stands in every camp from the start: the player's tent, the signpost and the raid gate. The builder's house is
scenery behind the fence (environment.py) and gives the builders their icon.
"""
from camp.common import *  # noqa: F401,F403
from camp.common import m, ms


def home_tent():
    """The player's home: a patched canvas tent on a plank floor, a sleeping place behind the open front."""
    r = lp.empty("HomeTent")
    g0 = grp("Ground", r, (0, 0, 0.1))
    deck(g0, 3.8, 3.6, 0.1, 8, seed=7)
    w, h, y0, zf, zb = 1.52, 2.12, 0.1, -0.9, 1.8  # half width, ridge height, floor, front, back
    knee = 0.62                                     # height of the upright side wall

    def side(s):
        def fn(u, v):
            z = zf + (zb - zf) * u
            sag = 0.05 * math.sin(math.pi * u * 2) ** 2
            if v < 0.68:
                t = v / 0.68
                return (s * (0.02 + (w - 0.02) * t), y0 + h - (h - knee) * t - 0.1 * math.sin(math.pi * t) - sag * t, z)
            t = (v - 0.68) / 0.32
            return (s * (w + 0.06 * t), y0 + knee * (1 - t), z)
        return fn
    for s in (-1, 1):
        sheet("Prop_Canvas", side(s), 6, 6, ms("canvas", "canvas_d", "canvas_l", "olive"), r,
              tone=lambda i, j, s=s: 3 if (i, j) in ((1, 2), (4, 3)) else (1 if j >= 4 else (2 if (i + (s > 0)) % 3 == 0 else 0)), t=0.035)
        # seams
        for z in (-0.45, 0.45, 1.35):
            seg("Deco_Seam", (s * 0.05, y0 + h + 0.0, z), (s * (w - 0.02), y0 + knee + 0.04, z), 0.05, 0.02, m("canvas_d"), r)
    prism("Prop_Back", [(0.015, 0.0), (0.015, h - 0.03), (-0.015, h - 0.03), (-0.015, 0.0)], (w, 0.02, knee, h), (0, y0, zb), m("canvas_d"), r)
    # patches sewn on, stitches
    for s, y, z, a in ((-1, 1.5, 0.15, 8), (-1, 1.05, 1.1, -12), (1, 1.4, 0.7, 5)):
        g = grp("Patch", r, (s * (0.02 + (w - 0.02) * (h + y0 - y) / (h - knee) + 0.0), y + 0.0, z), rot=(0, 0, -s * 44))
        box("Deco_Patch", (0.42, 0.02, 0.4), (0, 0.02, 0), m("red" if a > 5 else "blue"), g, bevel=0.0, rot_y=a)
        for q in (-1, 1):
            box("Deco_Stitch", (0.3, 0.024, 0.02), (0, 0.022, q * 0.15), m("cream"), g, bevel=0.0, rot_y=a)
    # frame
    for z in (zf - 0.04, zb + 0.02):
        box("Prop_Pole", (0.09, h + 0.18, 0.09), (0, y0 + (h + 0.18) / 2, z), ms("wood_x", "wood_d"), r, bevel=0.012, tone=top_light)
    seg("Deco_Ridge", (0, y0 + h + 0.06, zf - 0.22), (0, y0 + h + 0.06, zb + 0.2), 0.09, 0.09, m("wood_d"), r, bevel=0.012)
    # rolled up front flaps
    for s in (-1, 1):
        seg("Deco_FlapRoll", (s * 0.12, y0 + h - 0.12, zf - 0.03), (s * (w - 0.02), y0 + knee + 0.02, zf - 0.03), 0.15, 0.13, m("red"), r, bevel=0.03)
        seg("Deco_FlapRoll", (s * (w - 0.01), y0 + knee + 0.06, zf - 0.03), (s * w, y0 + 0.02, zf - 0.03), 0.14, 0.12, m("red_d"), r, bevel=0.03)
        for t in (0.35, 0.75):
            x, y = 0.12 + (w - 0.14) * t, y0 + h - 0.12 - (h - knee - 0.14) * t
            box("Deco_FlapTie", (0.05, 0.2, 0.17), (s * x, y, zf - 0.03), m("cream"), r, bevel=0.0, rot=(0, 0, s * 40))
        seg("Deco_Rope", (s * 1.2, y0 + 1.05, zf), (s * 1.8, 0.14, zf - 0.55), 0.022, 0.022, m("canvas_l"), r)
        box("Prop_Peg", (0.07, 0.24, 0.07), (s * 1.8, 0.2, zf - 0.56), m("wood_l"), r, bevel=0.012, rot=(12, 0, -s * 14))
        seg("Deco_Rope", (s * (w - 0.1), y0 + knee + 0.1, 0.9), (s * 1.86, 0.12, 0.95), 0.022, 0.022, m("canvas_l"), r)
    # inside: bed, rug, chest, all visible through the open front
    box("Deco_Rug", (1.7, 0.025, 1.2), (0.05, 0.115, -0.35), m("red_d"), r, bevel=0.0)
    box("Deco_Rug", (1.45, 0.025, 0.95), (0.05, 0.122, -0.35), m("sand_d"), r, bevel=0.0)
    box("Deco_Rug", (0.5, 0.025, 0.5), (0.05, 0.13, -0.35), m("red"), r, bevel=0.0, rot_y=45)
    box("Deco_Bed", (0.72, 0.24, 1.5), (0.8, 0.22, 0.75), ms("wood_x", "wood_d"), r, bevel=0.015, tone=top_light)
    box("Deco_Mattress", (0.68, 0.14, 1.44), (0.8, 0.4, 0.75), ms("cream_d", "cream"), r, bevel=0.04, tone=top_light)
    box("Deco_Blanket", (0.72, 0.1, 0.9), (0.8, 0.46, 0.5), ms("blue_d", "blue"), r, bevel=0.035, tone=top_light)
    box("Deco_Trunk", (0.62, 0.36, 0.42), (-0.9, 0.28, 0.4), ms("wood_d", "leather"), r, bevel=0.03, tone=top_light)
    lantern(r, -0.9, 0.46, 0.4, 1.0)
    # flag with a star at the ridge
    cyl("Prop_FlagPole", 0.032, 0.8, (0, y0 + h + 0.42, zf - 0.06), m("wood_n"), r, verts=6)
    blob("Deco_FlagKnob", (0.05, 0.05, 0.05), (0, y0 + h + 0.84, zf - 0.06), m("Gold"), r, subdiv=1, jit=0.0)
    pennant(r, 0.02, y0 + h + 0.42, zf - 0.06, "red", "red_d", 0.66, 0.36, yaw=20)
    # in front of the tent
    cyl("Deco_Bedroll", 0.16, 0.8, (1.3, 0.26, -1.32), ms("olive_d", "olive"), r, verts=9, rot=(0, 12, 90), tone=lambda f: f.index % 2)
    for x in (1.08, 1.52):
        cyl("Deco_BedrollBand", 0.168, 0.05, (x, 0.26, -1.32 - (x - 1.3) * 0.21), m("leather"), r, verts=9, rot=(0, 12, 90))
    crate(r, -1.5, 0.1, -1.28, 0.5, -10, h=0.46)
    lantern(r, -1.5, 0.58, -1.28, 1.15)
    for i, (x, z) in enumerate(((-1.05, -1.42), (-0.93, -1.36))):
        box("Deco_Boot", (0.1, 0.09, 0.24), (x, 0.15, z), m("leather"), r, bevel=0.02, rot_y=8 + i * 9)
        box("Deco_Boot", (0.095, 0.17, 0.1), (x + 0.01, 0.25, z + 0.07), m("leather"), r, bevel=0.015, rot_y=8 + i * 9)
    weeds(r, [(-1.88, 1.8), (1.88, 1.2), (-1.9, -0.6), (1.9, -1.68)], seed=9)
    interact(r, 0, 0.1, -1.9)
    return r


def signpost():
    """The way out: a crossbar with a skull-marked warning board and three arrow boards."""
    r = lp.empty("Signpost")
    for sx in (-1, 1):
        box("Prop_Post", (0.15, 2.45, 0.15), (sx * 0.75, 1.22, 0), ms("wood_x", "wood_d"), r, bevel=0.02, tone=top_light)
        box("Deco_PostBand", (0.18, 0.06, 0.18), (sx * 0.75, 2.2, 0), m("steel_d"), r, bevel=0.0)
        cyl("Deco_PostTop", 0.13, 0.1, (sx * 0.75, 2.49, 0), m("wood_d"), r, verts=4, r2=0.02, rot_y=45)
    box("Prop_Board", (1.86, 0.56, 0.07), (0, 1.88, -0.06), m("wood_d"), r, bevel=0.015)
    for i in range(3):
        box("Deco_Plank", (1.78 - 0.04 * (i % 2), 0.165, 0.03), (0.01 * i, 1.7 + i * 0.18, -0.105), m(("wood_l", "wood_n", "wood")[i]), r, bevel=0.008)
    # painted arrow pointing out to the raids
    box("Deco_Arrow", (0.85, 0.14, 0.02), (-0.12, 1.88, -0.128), m("red"), r, bevel=0.0)
    for s in (-1, 1):
        box("Deco_Arrow", (0.42, 0.13, 0.02), (0.36, 1.88 + s * 0.11, -0.13), m("red"), r, bevel=0.0, rot=(0, 0, -s * 42))
    box("Deco_Stripe", (1.86, 0.1, 0.085), (0, 2.22, -0.06), m("red_d"), r, bevel=0.01)
    for i in range(4):
        box("Deco_StripeMark", (0.2, 0.105, 0.09), (-0.68 + i * 0.46, 2.22, -0.06), m("cream"), r, bevel=0.0)
    # hanging warning sign: skull and bones made of simple pieces
    for sx in (-1, 1):
        box("Deco_Chain", (0.02, 0.2, 0.02), (sx * 0.3, 1.52, -0.06), m("steel_l"), r, bevel=0.0)
    box("Deco_Warn", (0.82, 0.42, 0.045), (0, 1.22, -0.06), m("yellow"), r, bevel=0.012)
    box("Deco_WarnRim", (0.72, 0.32, 0.012), (0, 1.22, -0.086), m("black"), r, bevel=0.0)
    box("Deco_Skull", (0.2, 0.16, 0.012), (0, 1.25, -0.095), m("cream"), r, bevel=0.0)
    box("Deco_Skull", (0.11, 0.08, 0.012), (0, 1.14, -0.095), m("cream"), r, bevel=0.0)
    for sx in (-1, 1):
        box("Deco_SkullEye", (0.05, 0.05, 0.012), (sx * 0.05, 1.25, -0.102), m("black"), r, bevel=0.0)
    lantern(r, 0.75, 1.55, -0.16, 1.2, hook=0.1)
    # stones and a small sandbag at the feet
    for i, (x, z, s) in enumerate(((-0.92, -0.16, 0.17), (-0.6, 0.16, 0.13), (0.95, 0.12, 0.15), (0.6, -0.18, 0.1))):
        blob("Deco_Stone", (s * 1.2, s * 0.8, s), (x, s * 0.45, z), ms("stone_d", "stone", "stone_l"), r, seed=i, subdiv=1, squash_below=-s * 0.3)
    weeds(r, [(-0.82, 0.12), (0.82, -0.08), (1.02, 0.0)], seed=5, h=0.24)
    interact(r, 0, 0.05, -0.9)
    return r


def raid_gate():
    """The camp's gate, 8 x 3 m: two watch towers on steel legs, sheet metal doors, sandbags."""
    r = lp.empty("RaidGate")
    W, D = 8.0, 3.0
    box("Floor", (W, 0.08, D), (0, 0.04, 0), m("stone_d"), r, bevel=0.0)
    rng = random.Random(3)
    for i in range(8):
        for j in range(3):
            box("Floor_Slab", (0.96, 0.05, 0.96), (-3.5 + i, 0.09 + rng.uniform(-0.004, 0.004), -1 + j), m(rng.choice(("stone", "stone_l", "stone", "stone_d"))), r, bevel=0.0)
    for sx in (-1, 1):
        x = sx * 3.1
        # tower: plank body below, open platform above
        box("Wall_Tower", (1.5, 3.4, 1.5), (x, 1.8, 0), m("wood_x"), r, bevel=0.0)
        for i in range(6):
            u = -0.65 + i * 0.26
            for q in (-1, 1):
                box("Deco_TowerBoard", (0.24, 3.3 - rng.uniform(0, 0.12), 0.06), (x + u, 1.75, q * 0.77), m(rng.choice(("wood", "wood_l", "wood_g", "wood_d"))), r, bevel=0.0)
                box("Deco_TowerBoard", (0.06, 3.3 - rng.uniform(0, 0.12), 0.24), (x + q * 0.77, 1.75, u), m(rng.choice(("wood", "wood_l", "wood_g", "wood_d"))), r, bevel=0.0)
        for a in (-1, 1):
            for b in (-1, 1):
                box("Deco_TowerPost", (0.17, 5.25, 0.17), (x + a * 0.78, 2.7, b * 0.78), ms("wood_x", "wood_d"), r, bevel=0.015, tone=top_light)
        for q in (0.55, 2.6):
            box("Deco_TowerBand", (1.75, 0.12, 1.75), (x, q, 0), m("steel_d"), r, bevel=0.0)
        for i in range(4):
            box("Deco_Hazard", (0.24, 0.3, 0.02), (x - 0.58 + i * 0.39, 1.1, -0.815), m("yellow" if i % 2 == 0 else "black"), r, bevel=0.0, rot=(0, 0, 18))
        box("Deco_Platform", (2.1, 0.12, 2.1), (x, 3.62, 0), ms("wood_x", "wood_l"), r, bevel=0.015, tone=top_light)
        # sandbag parapet
        for i in range(4):
            box("Deco_Bag", (0.5, 0.24, 0.32), (x - 0.75 + i * 0.5, 3.8, -0.88), m(("sand", "sand_d", "sand_l")[i % 3]), r, bevel=0.07, rot_y=i * 5 - 8)
            box("Deco_Bag", (0.32, 0.24, 0.5), (x - 0.88, 3.8, -0.6 + i * 0.45), m(("sand_d", "sand_l", "sand")[i % 3]), r, bevel=0.07)
            if i < 3:
                box("Deco_Bag", (0.5, 0.22, 0.3), (x - 0.5 + i * 0.5, 4.02, -0.88), m(("sand_l", "sand", "sand_d")[i % 3]), r, bevel=0.07, rot_y=5 - i * 6)
        for q in (-1, 1):
            box("Deco_Rail", (1.6, 0.08, 0.06), (x, 4.3, q * 0.8), m("wood"), r, bevel=0.0)
            box("Deco_Rail", (0.06, 0.08, 1.6), (x + q * 0.8, 4.3, 0), m("wood"), r, bevel=0.0)
        tin_roof("Deco_RoofTin", x - 1.1, x + 1.1, 1.15, 5.55, -1.2, 5.12, r, ms("rust_d", "rust", "tin", "tin_d"), n=12, seed=4 + sx, patches=1)
        flood(r, x, 4.75, -0.95, sx * -18, 1.3)
        lantern(r, x, 2.72, -0.95, 1.2, hook=0.2)
    # cross beam with the camp's name board
    box("Prop_Beam", (4.7, 0.34, 0.5), (0, 3.38, 0), ms("wood_x", "wood_d", "wood"), r, bevel=0.02, tone=three)

    def name(g):
        for i, w in enumerate((0.3, 0.3, 0.12, 0.3, 0.3, 0.3)):
            x = -1.05 + i * 0.42
            box("Deco_Letter", (w, 0.32, 0.02), (x, 0, -0.055), m("cream"), g, bevel=0.0)
            box("Deco_Letter", (w * 0.4, 0.12, 0.022), (x, 0.03 * (-1) ** i, -0.057), m("red_d"), g, bevel=0.0)
    sign(r, 0, 3.92, -0.12, 3.2, 0.6, "red", "red_d", icon=name)
    for sx in (-1, 1):
        box("Deco_SignPost", (0.1, 0.9, 0.1), (sx * 1.35, 3.85, 0.02), m("wood_d"), r, bevel=0.0)
        cyl("Deco_Spike", 0.05, 0.4, (sx * 1.9, 3.75, 0), m("steel_l"), r, verts=5, r2=0.0)
    # doors of sheet metal
    for sx in (-1, 1):
        box("Wall_Door", (2.22, 2.85, 0.12), (sx * 1.15, 1.6, 0.25), m("steel_d"), r, bevel=0.0)
        for i in range(7):
            k = rng.choice(("tin", "tin_d", "tin", "rust", "tin_l"))
            box("Deco_DoorSheet", (0.29, 2.75, 0.05), (sx * 1.15 - 0.93 + i * 0.31, 1.6, 0.17), m(k), r, bevel=0.0)
        for y in (0.35, 1.6, 2.88):
            box("Deco_DoorBar", (2.24, 0.14, 0.07), (sx * 1.15, y, 0.13), m("wood_d"), r, bevel=0.01)
        brace(r, (sx * 0.15, 0.4, 0.11), (sx * 2.15, 1.55, 0.11), 0.1)
        brace(r, (sx * 0.15, 2.8, 0.11), (sx * 2.15, 1.65, 0.11), 0.1)
        for i in range(3):
            wheel(r, sx * 2.05, 0.18 + i * 0.17, -1.05 + 0.03 * i, 0.32 - 0.02 * i, 0.17, name="Prop_Tire" if i == 0 else "Deco_Tire")
        barrel(r, sx * 3.45, 0.1, -1.12, 0.28, 0.78, "red" if sx > 0 else "blue", "red_d" if sx > 0 else "blue_d")
    box("Deco_Lock", (0.34, 0.3, 0.1), (0, 1.6, 0.08), ms("Gold_d", "Gold"), r, bevel=0.03, tone=top_light)
    crate(r, 2.75, 0.1, -1.1, 0.5, 12, ("olive_d", "olive", "wood_x"), mark="yellow", h=0.4)
    interact(r, 0, 0.12, -2.0)
    return r


def builder_house():
    """The builders' hut: timber frame half finished, saw horses, planks, a crane arm. Scenery and icon."""
    r = lp.empty("BuilderHouse")
    deck(r, 4.6, 3.4, 0.12, 8, seed=31)
    boards_wall(r, "Wall_Back", -2.2, 2.2, 0.12, 2.2, at=1.6, seed=31, ragged=0.05)
    boards_wall(r, "Wall_Side", -0.3, 1.6, 0.12, 2.2, axis="z", at=2.2, seed=32, ragged=0.05)
    boards_wall(r, "Wall_Side", -0.3, 1.6, 0.12, 2.2, axis="z", at=-2.2, seed=33, ragged=0.05)
    boards_wall(r, "Wall_Front", -2.2, -0.55, 0.12, 2.2, at=-0.3, seed=34, ragged=0.05)
    boards_wall(r, "Wall_Front", 0.55, 2.2, 0.12, 0.95, at=-0.3, seed=35, ragged=0.05)
    boards_wall(r, "Wall_Front", 0.55, 2.2, 1.85, 0.48, at=-0.3, seed=36, ragged=0.03, rails=False)
    for x in (-2.2, 2.2, -0.55, 0.55):
        for z in ((-0.3, 1.6) if abs(x) > 1 else (-0.3,)):
            box("Deco_Post", (0.16, 2.35, 0.16), (x, 1.25, z), ms("wood_x", "wood_d"), r, bevel=0.015, tone=top_light)
    box("Deco_WindowSill", (1.7, 0.07, 0.3), (1.38, 1.1, -0.42), m("wood_n"), r, bevel=0.012)
    box("Deco_WindowDark", (1.6, 0.72, 0.03), (1.38, 1.47, -0.26), m("black"), r, bevel=0.0)
    box("Deco_WindowBar", (0.07, 0.74, 0.08), (1.38, 1.47, -0.3), m("wood_l"), r, bevel=0.0)
    box("Deco_DoorDark", (1.0, 2.0, 0.03), (0, 1.12, -0.24), m("black"), r, bevel=0.0)
    box("Deco_Door", (0.95, 1.95, 0.06), (-0.62, 1.12, -0.74), ms("yellow_d", "yellow"), r, bevel=0.012, rot_y=78, tone=lambda f: f.index % 2)
    # roof: left half shingled, right half open rafters with a tarp
    ridge, eave, zr, zf, zb = 3.35, 2.4, 0.65, -0.65, 1.95
    for s, z1 in ((0, zf), (1, zb)):
        def fn(u, v, z1=z1):
            return (-2.5 + 3.1 * u, ridge - (ridge - eave) * v, zr + (z1 - zr) * v)
        rng = random.Random(40 + s)
        sheet("Deco_RoofShingle", fn, 7, 5, ms("brick", "brick_d", "brick_l"), r, tone=lambda i, j: rng.choice((0, 0, 1, 2)), t=0.07)
        for i in range(5):
            x = 0.75 + i * 0.42
            seg("Deco_RoofRafter", (x, ridge, zr), (x, eave - 0.02, z1), 0.08, 0.1, m("wood_n" if i % 2 else "wood_l"), r)
        for v in (0.35, 0.72):
            y, z = ridge - (ridge - eave) * v + 0.07, zr + (z1 - zr) * v
            box("Deco_RoofLath", (2.0, 0.045, 0.09), (1.6, y, z), m("wood_l"), r, bevel=0.0)
    box("Deco_RoofRidge", (5.05, 0.13, 0.16), (0, ridge + 0.05, zr), m("wood_d"), r, bevel=0.015)
    sheet("Deco_RoofTarp", lambda u, v: (1.35 + 1.05 * u, ridge + 0.13 - (ridge - eave) * v * 0.92 + 0.02 * math.sin(u * 7), zr - (zr - zf) * v * 0.92), 4, 3, ms("blue", "blue_d", "blue_l"), r, tone=lambda i, j: (i + j) % 3, t=0.0)
    # chimney
    box("Deco_RoofChimney", (0.45, 1.1, 0.45), (-1.6, 3.35, 1.15), ms("brick_d", "brick_d", "brick"), r, bevel=0.02, tone=three)
    box("Deco_RoofChimneyRim", (0.55, 0.12, 0.55), (-1.6, 3.93, 1.15), m("stone"), r, bevel=0.02)
    # yard in front: saw horses with a plank, tools, buckets
    for sx in (-1, 1):
        for a in (-1, 1):
            seg("Deco_SawLeg", (1.35 + sx * 0.45, 0.72, -1.15), (1.35 + sx * 0.45, 0.12, -1.15 + a * 0.24), 0.06, 0.06, m("wood_d"), r)
        box("Deco_SawTop", (0.09, 0.09, 0.4), (1.35 + sx * 0.45, 0.76, -1.15), m("wood"), r, bevel=0.0)
    for i in range(3):
        box("Deco_Plank", (1.7, 0.045, 0.16), (1.35 + 0.05 * i, 0.83 + 0.03 * (i == 2), -1.3 + i * 0.17), m(("wood_n", "wood_l", "wood_n")[i]), r, bevel=0.0, rot_y=i * 2 - 2)
    box("Deco_Saw", (0.46, 0.012, 0.12), (1.2, 0.87, -1.18), m("Silver"), r, bevel=0.0, rot_y=28)
    box("Deco_SawGrip", (0.12, 0.03, 0.12), (0.93, 0.875, -1.04), m("red"), r, bevel=0.0, rot_y=28)
    for i in range(6):
        box("Deco_PlankPile", (1.5, 0.07, 0.17), (-1.35 + (i % 2) * 0.04, 0.16 + (i // 3) * 0.075, -1.4 + (i % 3) * 0.19), m(("wood_l", "wood_n", "wood")[i % 3]), r, bevel=0.0)
    for x, k in ((0.1, "steel"), (0.42, "blue")):
        cyl("Deco_Bucket", 0.12, 0.24, (x, 0.24, -1.4), m(k), r, verts=8, r2=0.15)
    # ladder against the open rafters and a pulley beam
    for x in (1.85, 2.2):
        seg("Deco_Ladder", (x, 0.12, -1.25), (x, 2.75, -0.62), 0.055, 0.055, m("wood_n"), r)
    for i in range(7):
        t = (i + 0.6) / 7.2
        box("Deco_Rung", (0.36, 0.04, 0.05), (2.025, 0.12 + 2.63 * t, -1.25 + 0.63 * t), m("wood_l"), r, bevel=0.0)

    def tools(g):
        hammer(g, -0.2, 0, -0.08, rot=(0, 0, 38), s=1.15, name="Deco_RoofTool")
        hammer(g, 0.2, 0, -0.1, rot=(0, 0, -38), s=1.15, name="Deco_RoofTool")
    sign(r, -1.4, 2.42, -0.72, 1.25, 0.52, "yellow", "yellow_d", icon=tools, name="Deco_RoofSign")
    lantern(r, -0.55, 1.8, -0.5, 1.1, hook=0.15)
    weeds(r, [(-2.25, -1.6), (2.28, 1.6), (-2.28, 0.6)], seed=11)
    return r


MODELS = {
    "home_tent": ("Hub", home_tent, None), "signpost": ("Hub", signpost, None), "raid_gate": ("Hub", raid_gate, None),
    "builder_house": ("Hub", builder_house, "bld_builder_house"),
}
