"""What the camp remembers: the trophy wall beside the fire, and the four places that Mara's question at the end of the
main story leaves behind (infirmary, smithy, watchtower, caravan rest). Pieces of Camp_Dressing, see dressing.py.

The wall has every trophy twice: "Trophy_<item id>" and the chalk outline "Empty_<item id>". The game shows one of the
two (Scripts/Hub/TrophyWall.cs, which also has the order of the hooks). Trophies are larger and simpler than the items:
the wall is seen from the camp camera.
"""
from camp.common import *  # noqa: F401,F403
from camp.common import m, ms

# the camera looks down 50 degrees: rows closer than this cover each other
COLS, STEP_X, STEP_Y, TOP = 5, 0.44, 0.67, 2.22
FRONT = -0.075  # the face of the boards


def ring(g, x, y, z, r, w, key, n=10, name="Deco_Ring"):
    pts = [(x + math.cos(2 * math.pi * i / n) * r, y + math.sin(2 * math.pi * i / n) * r, z) for i in range(n + 1)]
    for a, b in zip(pts, pts[1:]):
        seg(name, a, b, w, w, m(key), g)


def crown(g):
    cyl("Deco_Band", 0.15, 0.1, (0, -0.08, -0.12), ms("rust_d", "rust"), g, verts=10, tone=lambda f: f.index % 2)
    for i in range(8):
        a = 2 * math.pi * i / 8
        prism("Deco_Tooth", [(-0.01, 0), (0.01, 0), (0.005, 0.15 if i % 2 else 0.2)], 0.045, (math.cos(a) * 0.14, -0.04, -0.12 + math.sin(a) * 0.14), ms("steel_l", "steel"), g, rot_y=90 - math.degrees(a), tone=lambda f: f.index % 2)


def signet(g):
    ring(g, 0, -0.03, -0.07, 0.11, 0.05, "Silver")
    box("Deco_Seal", (0.17, 0.12, 0.09), (0, 0.1, -0.07), ms("steel_l", "Silver"), g, bevel=0.02, tone=top_light)
    box("Deco_Tower", (0.07, 0.07, 0.02), (0, 0.1, -0.12), m("steel_d"), g, bevel=0.0)


def key(g):
    ring(g, 0, 0.1, -0.05, 0.08, 0.045, "rust")
    for i in range(6):
        a = math.pi * i / 3
        box("Deco_Cog", (0.045, 0.045, 0.045), (math.cos(a) * 0.115, 0.1 + math.sin(a) * 0.115, -0.05), m("rust_d"), g, bevel=0.0, rot=(0, 0, math.degrees(a)))
    box("Deco_Shaft", (0.05, 0.26, 0.05), (0, -0.09, -0.05), m("rust"), g, bevel=0.0)
    for y in (-0.13, -0.2):
        box("Deco_Bit", (0.1, 0.035, 0.045), (0.06, y, -0.05), m("rust_l"), g, bevel=0.0)


def core(g):
    for y in (-0.13, 0.13):
        cyl("Deco_Cap", 0.13, 0.06, (0, y, -0.13), ms("steel_d", "yellow"), g, verts=8, tone=lambda f: 1 if f.normal.y > 0.7 else 0)
    for i in range(3):
        cyl("Deco_Coil", 0.1, 0.05, (0, -0.07 + i * 0.07, -0.13), m("orange"), g, verts=8)
    cyl("Deco_Glow", 0.085, 0.2, (0, 0, -0.13), m("water"), g, verts=8)
    ring(g, 0, 0.2, -0.13, 0.04, 0.025, "steel_l", 6)


def plate(g):
    box("Deco_Door", (0.36, 0.34, 0.05), (0, 0, -0.03), ms("blue_d", "blue"), g, bevel=0.02, rot=(0, 0, 4), tone=top_light)
    for i in range(5):
        box("Deco_Stripe", (0.06, 0.05, 0.02), (-0.13 + i * 0.065, 0.11, -0.06), m("yellow" if i % 2 else "black"), g, bevel=0.0)
    for y in (0.055, -0.09):
        for i in range(4):
            box("Deco_Tooth", (0.05, 0.05, 0.03), (-0.1 + i * 0.066, y, -0.07), m("steel_l"), g, bevel=0.0)
    cyl("Deco_Bolt", 0.055, 0.06, (0, -0.02, -0.08), m("rust_l"), g, verts=6, rot=(90, 0, 0))


def sickle(g):
    pts = [(-0.02 + 0.15 * math.cos(math.radians(a)), 0.03 + 0.15 * math.sin(math.radians(a))) for a in range(-60, 190, 28)]
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        w = 0.065 * (1 - i / 11)
        seg("Deco_Blade", (*a, -0.04), (*b, -0.04), 0.025, w, m("steel_l" if i % 2 else "Silver"), g)
    seg("Deco_Grip", (0.055, -0.1, -0.04), (0.0, -0.24, -0.04), 0.055, 0.055, m("red_d"), g)


def signal(g):
    cyl("Deco_Base", 0.1, 0.05, (0, -0.16, -0.12), m("black"), g, verts=8)
    cyl("Deco_Body", 0.095, 0.24, (0, -0.02, -0.12), ms("Gold", "red"), g, verts=8, tone=lambda f: 0 if abs(f.normal.y) > 0.7 or f.index % 4 == 0 else 1)
    cyl("Deco_Lid", 0.1, 0.09, (0, 0.14, -0.12), m("Gold"), g, verts=8, r2=0.04)
    ring(g, 0, 0.2, -0.12, 0.05, 0.022, "leather", 6)


def whistle(g):
    cyl("Deco_Drum", 0.1, 0.1, (-0.04, 0, -0.07), ms("Gold", "Gold_d"), g, verts=9, rot=(90, 0, 0), tone=lambda f: f.index % 2)
    box("Deco_Mouth", (0.18, 0.065, 0.09), (0.09, 0.055, -0.07), m("Gold"), g, bevel=0.012)
    box("Deco_Slot", (0.05, 0.02, 0.092), (0.03, 0.09, -0.07), m("black"), g, bevel=0.0)
    ring(g, -0.02, 0.0, -0.02, 0.17, 0.02, "leather", 9)


def plunger(g):
    box("Deco_Box", (0.24, 0.2, 0.18), (0, -0.09, -0.12), ms("wood_d", "red"), g, bevel=0.012, tone=lambda f: 1 if f.normal.z < -0.7 else 0)
    box("Deco_Label", (0.1, 0.09, 0.012), (0, -0.09, -0.215), m("paper"), g, bevel=0.0)
    box("Deco_Rod", (0.035, 0.18, 0.035), (0, 0.08, -0.12), m("steel_l"), g, bevel=0.0)
    box("Deco_Bar", (0.26, 0.05, 0.05), (0, 0.18, -0.12), ms("leather", "Gold"), g, bevel=0.01, tone=lambda f: 1 if abs(f.normal.x) > 0.7 else 0)


def bull(g):
    blob("Deco_Dome", (0.13, 0.12, 0.12), (0, -0.01, -0.12), ms("yellow_d", "orange"), g, seed=3, subdiv=1)
    box("Deco_Nose", (0.09, 0.15, 0.09), (0, -0.1, -0.2), ms("yellow_d", "Gold"), g, bevel=0.015, tone=top_light)
    ring(g, 0, -0.2, -0.25, 0.035, 0.018, "Gold", 6)
    seg("Deco_Horn", (0.1, 0.03, -0.12), (0.2, 0.08, -0.12), 0.06, 0.06, m("cream"), g)
    seg("Deco_Horn", (0.19, 0.07, -0.12), (0.22, 0.21, -0.12), 0.04, 0.04, m("cream_d"), g)
    cyl("Deco_Stub", 0.035, 0.08, (-0.14, 0.03, -0.12), m("cream"), g, verts=6, rot=(0, 0, 80))


def wool(g):
    loft("Deco_Wool", [(-0.16, 0.12, 0, 0), (-0.02, 0.13, 0, 0), (0.1, 0.115, 0, 0), (0.17, 0.05, 0, 0)], (0, 0, -0.12), ms("black", "soot"), g, sides=9, tone=lambda f: f.index % 2)
    for s in (-1, 1):
        box("Deco_Eye", (0.075, 0.045, 0.03), (s * 0.05, 0.03, -0.235), m("cream"), g, bevel=0.0)
        box("Deco_Hole", (0.04, 0.022, 0.03), (s * 0.05, 0.03, -0.242), m("black"), g, bevel=0.0)
    box("Deco_Mouth", (0.08, 0.025, 0.03), (0, -0.07, -0.235), m("red"), g, bevel=0.0)


def lamp_man(g):
    box("Deco_Glow", (0.17, 0.22, 0.17), (0, -0.05, -0.12), m("Glow"), g, bevel=0.0)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_Edge", (0.035, 0.25, 0.035), (sx * 0.085, -0.05, -0.12 + sz * 0.085), m("black"), g, bevel=0.0)
    box("Deco_Bar", (0.19, 0.025, 0.19), (0, -0.05, -0.12), m("black"), g, bevel=0.0)
    box("Deco_Foot", (0.22, 0.04, 0.22), (0, -0.18, -0.12), m("soot"), g, bevel=0.0)
    cyl("Deco_Lid", 0.15, 0.09, (0, 0.11, -0.12), m("soot"), g, verts=4, r2=0.04, rot_y=45)
    ring(g, 0, 0.19, -0.12, 0.045, 0.022, "Silver", 6)


def mungel(g):
    blob("Deco_Face", (0.12, 0.12, 0.09), (0, -0.05, -0.1), ms("wood", "wood_n"), g, seed=5, subdiv=1)
    box("Deco_Snout", (0.09, 0.07, 0.08), (0, -0.09, -0.19), ms("wood_n", "cream"), g, bevel=0.015, tone=top_light)
    for s in (-1, 1):
        box("Deco_Eye", (0.05, 0.035, 0.02), (s * 0.055, -0.01, -0.19), m("yellow"), g, bevel=0.0)
        box("Deco_Paint", (0.09, 0.018, 0.02), (s * 0.055, 0.025, -0.185), m("red"), g, bevel=0.0, rot=(0, 0, s * 18))
    for i in range(5):
        a = math.radians(30 + i * 30)
        seg("Deco_Leaf", (math.cos(a) * 0.07, 0.03 + math.sin(a) * 0.05, -0.07), (math.cos(a) * 0.17, 0.03 + math.sin(a) * 0.19, -0.05), 0.02, 0.06, m("leaf_l" if i % 2 else "leaf"), g)


# In the order of the maps, like TrophyWall.Hooks.
TROPHIES = (("warlord_crown", crown), ("captain_signet", signet), ("reaper_sickle", sickle), ("foreman_key", key), ("dynamo_core", core),
            ("compactor_plate", plate), ("signal_lantern", signal), ("powderman_plunger", plunger), ("mungel_mask", mungel), ("bullnuss_helmet", bull),
            ("poacher_whistle", whistle), ("lampman_lantern", lamp_man), ("paulingo_mask", wool))


def trophy_wall(piece, r):
    g = piece(r, "TrophyWall")
    for s in (-1, 1):
        box("Deco_Post", (0.12, 2.7, 0.12), (s * 1.12, 1.35, 0.02), ms("wood_x", "wood_d"), g, bevel=0.012, tone=top_light)
        blob("Deco_Stone", (0.15, 0.09, 0.14), (s * 1.12, 0.05, -0.02), ms("stone_d", "stone"), g, seed=s + 4, subdiv=1)
    boards = ("wood_d", "wood", "wood_d", "wood_x", "wood_d", "wood", "wood_x", "wood_d", "wood", "wood_d")
    for i, k in enumerate(boards):
        box("Deco_Board", (2.2 + (i * 5 % 3) * 0.03, 0.205, 0.05), (0, 0.5 + i * 0.212, -0.03), m(k), g, bevel=0.0)
    box("Deco_Cap", (2.5, 0.07, 0.3), (0, 2.74, 0.0), ms("rust_d", "rust"), g, bevel=0.012, rot=(-12, 0, 0), tone=top_light)
    for i, (name, build) in enumerate(TROPHIES):
        row, col = divmod(i, COLS)
        count = min(COLS, len(TROPHIES) - row * COLS)
        x, y = (col - (count - 1) / 2) * STEP_X, TOP - row * STEP_Y
        e = grp("Empty_" + name, g, (x, y, FRONT))
        box("Deco_Nail", (0.035, 0.035, 0.05), (0, 0.17, 0), m("steel_l"), e, bevel=0.0)
        ring(e, 0, -0.02, 0.012, 0.13, 0.02, "cream_d", 9, "Deco_Chalk")
        t = grp("Trophy_" + name, g, (x, y, FRONT))
        box("Deco_Backing", (0.37, 0.42, 0.02), (0, 0, 0.005), m("wood_n"), t, bevel=0.0)
        build(t)


# ---------------------------------------------------------------- what the last question of the story leaves behind

def story_places(piece, r):
    # The Quartermaster's infirmary: an open white tent with a green cross, two cots, a cabinet
    g = piece(r, "Infirmary")
    box("Deco_Mat", (3.3, 0.05, 2.3), (0, 0.025, 0), ms("canvas_d", "canvas"), g, bevel=0.0, tone=top_light)
    for sx in (-1.6, 0, 1.6):
        box("Deco_Post", (0.08, 1.75, 0.08), (sx, 0.87, -1.05), m("wood_l"), g, bevel=0.0)
        box("Deco_Post", (0.08, 2.35, 0.08), (sx, 1.17, 1.05), m("wood_l"), g, bevel=0.0)
    box("Deco_BackCloth", (3.2, 1.9, 0.04), (0, 1.15, 1.1), ms("cream_d", "cream"), g, bevel=0.0, tone=top_light)
    for i in range(6):
        box("Deco_Canopy", (0.56, 0.05, 1.35), (-1.42 + i * 0.568, 2.12, 0.5), m("cream" if i % 2 else "canvas_l"), g, bevel=0.0, rot=(-14, 0, 0))
    for w, h in ((0.5, 0.16), (0.16, 0.5)):
        box("Deco_Cross", (w, 0.03, h), (0, 2.17, 0.5), m("green"), g, bevel=0.0, rot=(-14, 0, 0))
        box("Deco_CrossBack", (w, h, 0.03), (0, 1.35, 1.065), m("green"), g, bevel=0.0)
    for s in (-1, 1):
        for a in (-1, 1):
            box("Deco_CotLeg", (0.62, 0.24, 0.06), (s * 0.85, 0.17, -0.2 + a * 0.6), m("wood_d"), g, bevel=0.0)
        box("Deco_Cot", (0.72, 0.1, 1.6), (s * 0.85, 0.34, -0.2), m("canvas_l"), g, bevel=0.02)
        box("Deco_Blanket", (0.75, 0.06, 0.85), (s * 0.85, 0.41, -0.5), ms("green_d" if s > 0 else "blue_d", "green" if s > 0 else "blue"), g, bevel=0.012, tone=top_light)
        box("Deco_Pillow", (0.5, 0.1, 0.28), (s * 0.85, 0.43, 0.4), m("cream"), g, bevel=0.03)
    box("Deco_Cabinet", (0.5, 0.75, 0.36), (0, 0.4, 0.8), ms("cream_d", "cream"), g, bevel=0.012, tone=top_light)
    for i, k in enumerate(("red", "blue_l", "green_l")):
        cyl("Deco_Bottle", 0.05, 0.17, (-0.15 + i * 0.15, 0.86, 0.8), m(k), g, verts=6)
    lantern(g, 0, 1.55, -0.95, 1.0, hook=0.2)

    # The Weapon Dealer's smithy: forge with a glowing bed, anvil, racks, and his banner over it all
    g = piece(r, "Smithy")
    box("Deco_Slab", (3.0, 0.06, 2.3), (0, 0.03, 0), ms("stone_d", "stone"), g, bevel=0.0, tone=top_light)
    box("Deco_Hearth", (1.2, 0.75, 0.85), (-0.75, 0.42, 0.6), ms("brick_d", "brick"), g, bevel=0.03, tone=top_light)
    box("Deco_Bed", (0.85, 0.06, 0.5), (-0.75, 0.81, 0.55), m("Glow_hot"), g, bevel=0.0)
    for i in range(5):
        blob("Deco_Coal", (0.1, 0.07, 0.1), (-1.05 + i * 0.15, 0.85, 0.5 + 0.12 * (i % 2)), ms("soot", "black"), g, seed=i, subdiv=1)
    box("Deco_Chimney", (0.55, 1.5, 0.35), (-0.75, 1.5, 0.95), ms("brick_d", "brick", "brick_l"), g, bevel=0.02, taper=0.75, tone=three)
    cyl("Deco_Block", 0.26, 0.45, (0.45, 0.28, -0.35), ms("wood_d", "wood_x"), g, verts=9, tone=lambda f: f.index % 2)
    box("Deco_AnvilFoot", (0.26, 0.12, 0.2), (0.45, 0.56, -0.35), m("steel_d"), g, bevel=0.02)
    box("Deco_Anvil", (0.6, 0.15, 0.24), (0.45, 0.69, -0.35), ms("steel_d", "steel_l"), g, bevel=0.02, tone=top_light)
    prism("Deco_AnvilHorn", [(-0.1, 0.06), (0.1, 0.06), (0, -0.06)], 0.13, (0.86, 0.7, -0.35), m("steel"), g, rot_y=0)
    hammer(g, 0.4, 0.8, -0.33, rot=(0, 30, 84), s=1.3)
    for s in (0.35, 1.3):
        box("Deco_RackPost", (0.09, 1.3, 0.09), (s, 0.68, 0.85), m("wood_x"), g, bevel=0.0)
    for y in (0.65, 1.1):
        box("Deco_RackBar", (1.1, 0.07, 0.07), (0.83, y, 0.82), m("wood_d"), g, bevel=0.0)
        rifle(g, 0.83, y + 0.12, 0.74, s=0.9)
    for s in (-1, 1):
        box("Deco_BannerPole", (0.08, 2.9, 0.08), (0.83 + s * 0.5, 1.45, 1.05), m("wood_d"), g, bevel=0.0)
    box("Deco_BannerBar", (1.2, 0.08, 0.08), (0.83, 2.86, 1.05), m("wood_l"), g, bevel=0.0)
    box("Deco_Banner", (0.88, 1.05, 0.04), (0.83, 2.28, 1.0), ms("red", "red_d"), g, bevel=0.0, tone=lambda f: 1 if abs(f.normal.y) > 0.7 else 0)
    box("Deco_BannerStripe", (0.88, 0.1, 0.05), (0.83, 1.86, 0.995), m("Gold"), g, bevel=0.0)
    for a in (-38, 38):
        box("Deco_Emblem", (0.09, 0.62, 0.05), (0.83, 2.36, 0.985), m("cream"), g, bevel=0.0, rot=(0, 0, a))

    # The Armor Dealer's watchtower: a platform on four legs with sandbags, a bell and a lamp
    g = piece(r, "Watchtower")
    for sx in (-1, 1):
        for sz in (-1, 1):
            blob("Deco_Footing", (0.2, 0.12, 0.2), (sx * 0.95, 0.06, sz * 0.95), ms("stone_d", "stone"), g, seed=sx + 2 * sz + 5, subdiv=1)
            seg("Deco_Leg", (sx * 0.95, 0, sz * 0.95), (sx * 0.8, 2.5, sz * 0.8), 0.14, 0.14, m("wood_d"), g)
            box("Deco_RoofPost", (0.09, 1.35, 0.09), (sx * 0.78, 3.2, sz * 0.78), m("wood_x"), g, bevel=0.0)
    for s in (-1, 1):
        seg("Deco_Brace", (-0.92, 0.35, s * 0.92), (0.83, 2.2, s * 0.83), 0.07, 0.07, m("wood"), g)
        seg("Deco_Brace", (s * 0.92, 0.35, 0.92), (s * 0.83, 2.2, -0.83), 0.07, 0.07, m("wood"), g)
    for i in range(7):
        box("Deco_Floor", (0.28, 0.08, 2.0), (-0.87 + i * 0.29, 2.54, 0), m(("wood", "wood_l", "wood_g")[i % 3]), g, bevel=0.0)
    for i in range(3):
        for s in (-1, 1):
            box("Deco_Bag", (0.62, 0.22, 0.26), (-0.62 + i * 0.62, 2.7, s * 0.86), m(("sand", "sand_d", "sand_l")[i]), g, bevel=0.05)
            box("Deco_Bag", (0.26, 0.22, 0.62), (0.86 * s, 2.7, -0.62 + i * 0.62), m(("sand_d", "sand_l", "sand")[i]), g, bevel=0.05) if s > 0 or i != 1 else None
    for i in range(4):
        box("Deco_RoofTin", (0.6, 0.04, 2.3), (-0.87 + i * 0.58, 3.98 - 0.03 * i, 0), m(("rust", "tin_d", "rust_l", "tin")[i]), g, bevel=0.0, rot=(0, 0, -3))
    for s in (-1, 1):
        seg("Deco_LadderRail", (-1.25, 0, s * 0.2), (-0.98, 2.6, s * 0.2), 0.06, 0.06, m("wood_n"), g)
    for i in range(7):
        box("Deco_Rung", (0.05, 0.05, 0.42), (-1.21 + i * 0.037, 0.3 + i * 0.35, 0), m("wood_l"), g, bevel=0.0)
    cyl("Deco_Bell", 0.13, 0.18, (-0.3, 3.65, -0.7), ms("Gold_d", "Gold"), g, verts=8, r2=0.06, tone=lambda f: f.index % 2)
    flood(g, 0.45, 2.95, -0.85, 25)
    pennant(g, 0.8, 4.35, 0.78, "blue", "blue_d")
    box("Deco_FlagPole", (0.05, 0.75, 0.05), (0.8, 4.3, 0.78), m("wood_x"), g, bevel=0.0)

    # The Scrap Dealer's caravan rest: a covered wagon, a cold camp of its own, goods from far away
    g = piece(r, "Caravan")
    box("Deco_Bed", (1.3, 0.14, 2.1), (0.7, 0.68, 0.1), ms("wood_x", "wood"), g, bevel=0.012, tone=top_light)
    for s in (-1, 1):
        box("Deco_Side", (0.07, 0.4, 2.1), (0.7 + s * 0.65, 0.92, 0.1), m("purple_d" if s < 0 else "purple"), g, bevel=0.0)
        box("Deco_Trim", (0.09, 0.07, 2.14), (0.7 + s * 0.65, 1.13, 0.1), m("Gold"), g, bevel=0.0)
        for z in (-0.55, 0.75):
            wheel(g, 0.7 + s * 0.78, 0.44, z, 0.44, 0.1, rot=(0, 0, 90), name="Deco_Wheel")
    n = 7
    for i in range(n):  # the hooped cover
        a0, a1 = math.pi * i / n, math.pi * (i + 1) / n
        p0, p1 = (0.7 + 0.72 * math.cos(a0), 1.15 + 0.85 * math.sin(a0)), (0.7 + 0.72 * math.cos(a1), 1.15 + 0.85 * math.sin(a1))
        ln = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
        box("Deco_Cover", (ln * 1.06, 0.05, 1.9), ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, 0.1), m("canvas_l" if i % 2 else "orange"), g, bevel=0.0, rot=(0, 0, math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))))
    box("Deco_CoverBack", (1.0, 0.6, 0.04), (0.7, 1.4, 0.95), m("canvas_d"), g, bevel=0.0)
    seg("Deco_Shaft", (0.7, 0.62, -0.95), (0.7, 0.14, -1.7), 0.08, 0.08, m("wood_d"), g)
    box("Deco_Carpet", (1.3, 0.03, 1.5), (-0.95, 0.015, -0.2), ms("red_d", "red"), g, bevel=0.0, tone=top_light)
    for s in (-1, 1):
        box("Deco_CarpetHem", (1.32, 0.034, 0.1), (-0.95, 0.017, -0.2 + s * 0.6), m("Gold"), g, bevel=0.0)
    for x, z, k in ((-1.2, 0.05, "purple"), (-0.65, -0.45, "blue")):
        box("Deco_Pillow", (0.42, 0.14, 0.42), (x, 0.09, z), m(k), g, bevel=0.05, rot_y=20)
    crate(g, -1.15, 0, 0.95, 0.6, 8, h=0.45, name="Deco_Crate")
    sack(g, -0.5, 0, 0.95, 0.45, 30, seed=4)
    lantern(g, -0.85, 0.03, -0.1, 1.2)
    for s in (-1.6,):
        box("Deco_LinePole", (0.07, 2.0, 0.07), (s, 1.0, 1.15), m("wood_d"), g, bevel=0.0)
    bunting(g, (-1.6, 1.95, 1.15), (0.1, 1.9, 1.0), n=6)
