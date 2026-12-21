"""The four camp buildings (4 x 4 m) with ten levels each. Level 1 is the plain hut, every level adds something that can
be seen from the camp camera; levels 4, 7 and 10 change the silhouette (roof, height, gold).

  Storage      wooden rack shed: tarp, then tin roof, then a loaded roof deck
  WeaponForge  round brick kiln with a glowing mouth, later a lean-to, a steel chimney and a crane
  ArmorForge   blue tin arch with a shield, later an annexe roof, vents and an emblem
  Container    steel cargo box as a strong room, later plated, with a guard deck on top
"""
from camp.common import *  # noqa: F401,F403
from camp.common import m, ms


def _gold_star(r, x, y, z, rad=0.16, rot=(90, 0, 0), name="Deco_Star"):
    g = grp("Star", r, (x, y, z), rot=rot)
    for i in range(5):
        a = math.radians(i * 72 + 90)
        box(name, (rad * 1.1, 0.03, rad * 0.42), (math.cos(a) * rad * 0.5, 0, math.sin(a) * rad * 0.5), m("Gold"), g, bevel=0.0, rot_y=-math.degrees(a))
    return g


# ================================================================ storage

def storage():
    r = lp.empty("Storage")
    deck(r, 3.9, 3.9, 0.1, 9, seed=2)
    weeds(r, [(-1.9, 1.85), (1.88, -1.86), (-1.9, -0.4)], seed=2)
    # rack frame: back posts high, middle posts low
    for x in (-1.78, 1.78):
        post(r, x, 1.75, 2.6, 0.14, 0.08)
        post(r, x, -0.05, 1.95, 0.14, 0.08)
        brace(r, (x, 1.45, 0.02), (x, 2.08, 0.62))
    box("Deco_RoofBeam", (3.9, 0.12, 0.12), (0, 2.62, 1.75), m("wood_d"), r, bevel=0.015)
    box("Deco_RoofBeam", (3.9, 0.12, 0.12), (0, 1.98, -0.05), m("wood_d"), r, bevel=0.015)
    boards_wall(r, "Wall_Back", -1.75, 1.75, 0.1, 1.5, at=1.78, seed=4, ragged=0.25)
    # level 1 to 3: a patched tarp
    u = until(r, 4)

    def cloth(a, b):
        s = 0.13 * math.sin(math.pi * b) + 0.03 * math.sin(a * 11) * math.sin(math.pi * b)
        return (-1.98 + 3.96 * a, 2.76 - 0.68 * b - s, 1.98 - 2.25 * b)
    sheet("Deco_RoofTarp", cloth, 10, 4, ms("green", "green_d", "green_l"), u, tone=lambda i, j: (0, 0, 1, 0, 2)[(i * 3 + j * 2) % 5], t=0.04)
    box("Deco_RoofPatch", (0.62, 0.02, 0.5), (0.75, 2.42, 0.75), m("canvas"), u, bevel=0.0, rot=(-17, 8, 0))
    box("Deco_RoofPatch", (0.4, 0.02, 0.42), (-1.1, 2.3, 0.35), m("olive"), u, bevel=0.0, rot=(-17, -14, 0))
    for x in (-1.6, 0.1, 1.7):
        seg("Deco_RoofRope", (x, 2.08, -0.28), (x + 0.05, 1.72, -0.12), 0.02, 0.02, m("canvas_l"), u)
    # what is stored from the first day on
    crate(r, -1.22, 0.1, 1.2, 0.85, 3, mark="red")
    crate(r, -1.2, 0.95, 1.22, 0.62, -12, ("wood_l", "wood_n", "wood_d"))
    crate(r, -0.42, 0.1, 1.25, 0.62, 6, ("wood_d", "wood", "wood_x"))
    pallet(r, 0.95, 0.1, 1.1, 1.2, 0.95)
    for i, (x, z, k) in enumerate(((0.68, 1.12, 0), (1.18, 1.05, 1), (0.92, 1.18, 2))):
        sack(r, x, 0.22 + (0.3 if k == 2 else 0), z, 0.5, i * 40, seed=i + 2)
    barrel(r, 1.5, 0.1, -0.7, 0.3, 0.82, "green", "green_d")
    barrel(r, 1.42, 0.1, -1.4, 0.27, 0.7, "yellow", "yellow_d", yaw=40)
    # the big chest, front left
    g = grp("Chest", r, (-1.05, 0.1, -0.7), rot_y=-6)
    box("Prop_Chest", (1.12, 0.48, 0.66), (0, 0.26, 0), ms("wood_d", "wood", "wood_l"), g, bevel=0.02, tone=three)
    prism("Deco_ChestLid", [(-0.33, 0.0), (-0.3, 0.14), (-0.14, 0.24), (0.14, 0.24), (0.3, 0.14), (0.33, 0.0)], 0.565, (0, 0.5, 0), ms("wood", "wood_l"), g, bevel=0.01, tone=top_light)
    for x in (-0.4, 0.4):
        prism("Deco_ChestBand", [(-0.345, -0.46), (-0.345, 0.0), (-0.31, 0.155), (-0.14, 0.258), (0.14, 0.258), (0.31, 0.155), (0.345, 0.0), (0.345, -0.46)], 0.05, (x, 0.5, 0), m("Gold_d"), g)
    box("Deco_ChestLock", (0.16, 0.18, 0.05), (0, 0.48, -0.34), m("Gold"), g, bevel=0.015)

    # ---- levels
    l2 = level(r, 2)  # a real shelf instead of loose goods
    shelf(l2, 0.35, 0.1, 1.55, 1.25, 1.9, 0.36, 4, seed=21)
    crate(l2, -1.5, 0.1, -1.5, 0.56, 7, ("wood_l", "wood_n", "wood_d"), mark="blue", h=0.5)
    sack(l2, -1.5, 0.6, -1.5, 0.42, 30, seed=11)
    l3 = level(r, 3)
    sack(l3, -0.45, 0.72, 1.22, 0.42, 15, seed=5)
    lantern(l3, 1.78, 1.52, -0.22, 1.2, hook=0.12)
    jerry(l3, 0.72, 0.1, -0.55, 25, "red", "red_d")
    jerry(l3, 0.98, 0.1, -0.32, -10, "blue", "blue_d")
    l4 = level(r, 4)  # tin roof with gutters and a boarded side
    tin_roof("Deco_RoofTin", -2.0, 2.0, 2.0, 2.84, -0.32, 2.12, l4, n=24, seed=3, patches=2)
    box("Deco_RoofEdge", (4.04, 0.1, 0.06), (0, 2.1, -0.33), m("wood_d"), l4, bevel=0.0)
    boards_wall(l4, "Wall_Side", 0.1, 1.7, 0.1, 1.75, axis="z", at=1.82, seed=9, ragged=0.2, rails=False)
    l5 = level(r, 5)
    crate(l5, 0.38, 0.1, -1.35, 0.6, 14, ("olive_d", "olive", "wood_x"), mark="yellow", h=0.44)
    crate(l5, 0.4, 0.54, -1.33, 0.48, -9, ("olive_d", "olive", "wood_x"), mark="yellow", h=0.34)
    l6 = level(r, 6)  # steel lockers against the back wall
    for i, k in enumerate(("blue", "steel", "blue")):
        x = -1.55 + i * 0.44
        box("Prop_Locker", (0.42, 1.75, 0.34), (x, 0.98, 1.58), ms(k + "_d", k), l6, bevel=0.02, tone=top_light)
        for q in range(3):
            box("Deco_LockerSlit", (0.22, 0.025, 0.012), (x, 1.62 + q * 0.06, 1.404), m("black"), l6, bevel=0.0)
        box("Deco_LockerGrip", (0.03, 0.14, 0.03), (x + 0.13, 1.1, 1.4), m("steel_l"), l6, bevel=0.0)
    l7 = level(r, 7)  # loading deck on the roof
    g = grp("RoofDeck", l7, (0, 0, 0))
    box("Deco_RoofDeck", (3.3, 0.08, 1.35), (0, 2.98, 1.1), ms("wood_d", "wood_l"), g, bevel=0.0, tone=top_light)
    for x in (-1.6, 1.6):
        for z in (0.46, 1.74):
            box("Deco_RoofDeckPost", (0.08, 0.66, 0.08), (x, 3.05, z), m("wood_d"), g, bevel=0.0)
    for x in (-1.6, 1.6):
        box("Deco_RoofRail", (0.05, 0.06, 1.3), (x, 3.32, 1.1), m("wood"), g, bevel=0.0)
    box("Deco_RoofRail", (3.2, 0.06, 0.05), (0, 3.32, 1.74), m("wood"), g, bevel=0.0)
    for x, z, s, a, k in ((-1.1, 1.2, 0.6, 5, "wood"), (-0.45, 1.05, 0.48, -12, "wood_l"), (1.05, 1.2, 0.56, 9, "olive")):
        box("Deco_RoofCrate", (s, s * 0.8, s), (x, 3.02 + s * 0.4, z), ms("wood_d", k), g, bevel=0.02, tone=top_light, rot_y=a)
        box("Deco_RoofCrateBand", (s + 0.02, 0.07, s + 0.02), (x, 3.02 + s * 0.4, z), m("wood_x"), g, bevel=0.0, rot_y=a)
    cyl("Deco_RoofBarrel", 0.21, 0.55, (0.35, 3.3, 1.2), ms("rust_d", "rust"), g, verts=9, bevel=0.02, tone=top_light)
    l8 = level(r, 8)  # hand truck, ladder to the deck
    for x in (-1.98, -1.62):
        seg("Deco_LadderRail", (x, 0.1, -0.52), (x, 3.0, 0.3), 0.05, 0.05, m("wood_n"), l8)
    for i in range(8):
        t = (i + 0.6) / 8
        box("Deco_LadderRung", (0.36, 0.035, 0.05), (-1.8, 0.1 + 2.9 * t, -0.52 + 0.82 * t), m("wood_l"), l8, bevel=0.0)
    box("Prop_Truck", (0.42, 0.04, 0.3), (0.95, 0.2, -1.02), m("steel"), l8, bevel=0.0)
    for sx in (-1, 1):
        seg("Deco_TruckBar", (0.95 + sx * 0.18, 0.2, -0.88), (0.95 + sx * 0.18, 1.2, -0.62), 0.04, 0.04, m("red"), l8)
        cyl("Deco_TruckWheel", 0.13, 0.06, (0.95 + sx * 0.25, 0.23, -0.82), m("tire"), l8, verts=9, rot=(0, 0, 90))
    seg("Deco_TruckBar", (0.77, 1.18, -0.62), (1.13, 1.18, -0.62), 0.04, 0.04, m("red"), l8)
    crate(l8, 0.95, 0.22, -1.05, 0.36, 0, ("wood_l", "wood_n", "wood_d"))
    l9 = level(r, 9)  # flood lights and pennants
    for x, a in ((-1.6, 25), (1.6, -25)):
        flood(l9, x, 3.58, 0.42, a, 1.5, name="Deco_RoofFlood")
    bunting(l9, (-1.95, 2.2, -0.5), (1.95, 2.2, -0.5), n=9, sag=0.14, s=0.26, name="Deco_RoofBunting")
    l10 = level(r, 10)  # sign with gold and a flag
    sign(l10, 0, 3.72, 1.5, 1.9, 0.5, "green", "green_d", icon=lambda g: (_gold_star(g, -0.68, 0, -0.07, 0.17), [box("Deco_RoofIcon", (w, 0.08, 0.02), (0.05 + d, 0, -0.06), m("Gold"), g, bevel=0.0) for w, d in ((0.5, -0.05), (0.26, 0.42))]), name="Deco_RoofSign", frame="Gold_d")
    cyl("Deco_RoofPole", 0.035, 1.5, (1.62, 3.95, 1.74), m("wood_n"), l10, verts=6)
    blob("Deco_RoofKnob", (0.07, 0.07, 0.07), (1.62, 4.72, 1.74), m("Gold"), l10, subdiv=1, jit=0.0)
    pennant(l10, 1.62, 4.18, 1.74, "green", "Gold_d", 0.8, 0.46, yaw=35, name="Deco_RoofFlag")
    for x in (-1.78, 1.78):
        box("Deco_GoldBand", (0.18, 0.1, 0.18), (x, 1.55, -0.05), m("Gold"), l10, bevel=0.015)
    interact(r, -0.3, 0.08, -1.3)
    return r


# ================================================================ weapon forge

def weapon_forge():
    r = lp.empty("WeaponForge")
    # round floor of flagstones
    cyl("Floor", 1.95, 0.08, (0, 0.04, 0), m("stone_d"), r, verts=14)
    rng = random.Random(3)
    for ring_, n, rad in ((0, 1, 0.0), (1, 7, 0.72), (2, 13, 1.45)):
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (ring_ % 2)) / n
            s = (0.6 if ring_ else 0.62) * rng.uniform(0.92, 1.06)
            cyl("Floor_Stone", s * 0.55, 0.04, (math.cos(a) * rad, 0.09, math.sin(a) * rad), m(rng.choice(("stone", "stone_l", "stone", "stone_d"))), r, verts=6, r2=s * 0.5, rot_y=rng.uniform(0, 60))
    kx, kz = 0.75, 0.75
    # kiln: courses of brick, iron bands
    courses = [(0.1, 0.97), (0.38, 0.95), (0.66, 0.92), (0.94, 0.88), (1.22, 0.83), (1.5, 0.74)]
    for i, (y, rad) in enumerate(courses):
        nr = courses[i + 1][1] if i + 1 < len(courses) else 0.56
        cyl("Prop_Kiln", rad, 0.27, (kx, y + 0.135, kz), ms("brick_d", "brick", "brick_l"), r, verts=12, r2=nr + 0.015, rot_y=15 * (i % 2),
            tone=lambda f, i=i: 1 if abs(f.normal.y) > 0.7 else (0, 1, 1, 2, 1, 0)[(f.index * 5 + i * 2) % 6])
    for y, rad in ((0.36, 0.985), (1.2, 0.885)):
        cyl("Deco_KilnBand", rad, 0.09, (kx, y, kz), m("steel_d"), r, verts=12)
    # mouth toward the camera corner, arch of stones around the fire
    g = grp("Mouth", r, (kx, 0, kz), rot_y=45)
    box("Prop_Hearth", (0.86, 0.34, 0.5), (0, 0.27, -0.95), ms("stone_d", "stone", "stone_l"), g, bevel=0.025, tone=three)
    box("Deco_MouthDark", (0.56, 0.5, 0.16), (0, 0.7, -0.86), m("black"), g, bevel=0.06)
    box("Deco_Ember", (0.5, 0.08, 0.34), (0, 0.47, -0.98), m("Glow_hot"), g, bevel=0.02)
    for i, (x, h) in enumerate(((-0.14, 0.2), (0.03, 0.3), (0.17, 0.17))):
        cyl("Deco_Flame", 0.08, h, (x, 0.5 + h / 2, -0.93), m("Glow"), g, verts=5, r2=0.0)
    for i in range(7):
        a = math.radians(180 * i / 6)
        box("Deco_ArchStone", (0.18, 0.17, 0.2), (math.cos(a) * 0.37, 0.68 + math.sin(a) * 0.32, -0.93), m(("stone", "stone_l", "stone_d")[i % 3]), g, bevel=0.02, rot=(0, 0, math.degrees(a)))
    # chimney
    u = until(r, 7)
    for i, (y, rad) in enumerate(((1.77, 0.5), (2.1, 0.46), (2.43, 0.43), (2.76, 0.4), (3.09, 0.37))):
        cyl("Prop_Stack", rad, 0.33, (kx, y + 0.165, kz), ms("brick_d", "brick", "brick_l"), r, verts=10, r2=rad - 0.02, rot_y=18 * (i % 2),
            tone=lambda f, i=i: 1 if abs(f.normal.y) > 0.7 else (1, 0, 1, 2, 1)[(f.index * 3 + i) % 5])
    cyl("Deco_StackBand", 0.44, 0.08, (kx, 2.45, kz), m("steel_d"), r, verts=10)
    cyl("Deco_StackRim", 0.45, 0.16, (kx, 3.48, kz), ms("brick_d", "brick"), u, verts=10, tone=top_light)
    cyl("Deco_StackEmber", 0.27, 0.05, (kx, 3.56, kz), m("Glow_hot"), u, verts=9)
    # anvil on a stump
    g = grp("Anvil", r, (-0.65, 0.1, -0.55), rot_y=-25)
    cyl("Prop_Stump", 0.29, 0.46, (0, 0.23, 0), ms("wood_x", "wood_d", "wood_n"), g, verts=9, r2=0.26, bevel=0.02, tone=three)
    cyl("Deco_StumpBand", 0.295, 0.05, (0, 0.32, 0), m("steel_d"), g, verts=9)
    box("Prop_AnvilFoot", (0.36, 0.09, 0.26), (0, 0.5, 0), m("steel_d"), g, bevel=0.02)
    box("Deco_AnvilNeck", (0.2, 0.12, 0.17), (0, 0.59, 0), m("steel_d"), g, bevel=0.02)
    box("Prop_AnvilTop", (0.5, 0.15, 0.23), (0.04, 0.72, 0), ms("steel", "steel", "steel_l"), g, bevel=0.02, tone=three)
    cyl("Deco_AnvilHorn", 0.085, 0.3, (-0.33, 0.73, 0), m("steel_l"), g, verts=7, r2=0.015, rot=(0, 0, 90))
    box("Deco_HotIron", (0.4, 0.03, 0.05), (0.08, 0.81, 0.02), m("Glow_hot"), g, bevel=0.0, rot_y=18)
    hammer(g, 0.2, 0.84, -0.06, rot=(90, 60, 0), s=1.0)
    # water barrel, coal heap, gun rack
    barrel(r, -1.3, 0.1, 0.65, 0.31, 0.7, "blue", "blue_d", open_="water")
    blob("Prop_Coal", (0.42, 0.26, 0.36), (-0.45, 0.2, 1.4), ms("black", "soot", "steel_d"), r, seed=5, subdiv=2, jit=0.2, squash_below=-0.08)
    g = grp("Rack", r, (1.52, 0.1, -0.85), rot_y=-90)
    for sx in (-1, 1):
        box("Prop_RackPost", (0.09, 1.45, 0.09), (sx * 0.62, 0.72, 0), m("wood_d"), g, bevel=0.012)
        box("Deco_RackFoot", (0.1, 0.08, 0.4), (sx * 0.62, 0.04, 0), m("wood_d"), g, bevel=0.0)
    for y in (0.5, 0.95, 1.38):
        box("Deco_RackBar", (1.26, 0.08, 0.06), (0, y, 0.02), m("wood_l"), g, bevel=0.0)
    rifle(g, -0.02, 1.2, 0.1, rot=(0, 0, 3), s=0.95, wood="wood_l")
    rifle(g, -0.02, 0.76, 0.1, rot=(0, 0, 3), s=0.95, wood="olive", scope=True)

    # ---- levels
    l2 = level(r, 2)  # bellows beside the kiln
    g = grp("Bellows", l2, (-0.42, 0.1, 0.62), rot_y=12)
    prism("Prop_Bellows", [(-0.22, 0.28), (0.3, 0.2), (0.3, 0.5), (-0.22, 0.42)], (0.2, 0.2, 0, 1), (0, 0, 0), ms("leather", "wood_n"), g, bevel=0.01, rot_y=90, tone=top_light)
    for i in range(3):
        box("Deco_BellowsFold", (0.025, 0.26, 0.43), (-0.2 + i * 0.16, 0.35, 0), m("wood_x"), g, bevel=0.0)
    seg("Deco_BellowsPipe", (0.22, 0.35, 0), (0.55, 0.42, 0), 0.07, 0.07, m("steel_d"), g)
    for sx in (-1, 1):
        box("Deco_BellowsLeg", (0.06, 0.24, 0.3), (sx * 0.18, 0.12, 0), m("wood_d"), g, bevel=0.0)
    l3 = level(r, 3)  # tools on a board
    g = grp("Tools", l3, (-1.66, 0.1, -0.12), rot_y=90)
    box("Prop_ToolPost", (0.08, 1.35, 0.08), (-0.4, 0.68, 0), m("wood_d"), g, bevel=0.01)
    box("Prop_ToolPost", (0.08, 1.35, 0.08), (0.4, 0.68, 0), m("wood_d"), g, bevel=0.01)
    box("Deco_ToolBoard", (0.95, 0.5, 0.05), (0, 1.12, 0), ms("wood_x", "wood_l"), g, bevel=0.01, tone=top_light)
    for i in range(3):
        hammer(g, -0.3 + i * 0.28, 1.08, -0.06, rot=(0, 0, 180 + i * 4), s=0.9)
        hammer(g, -0.3 + i * 0.28, 1.08, 0.06, rot=(0, 0, 180 - i * 4), s=0.9)
    l4 = level(r, 4)  # lean-to roof over the anvil
    for x, z, h in ((-1.6, -1.05, 2.3), (0.15, -1.05, 2.3), (-1.6, 0.95, 2.85)):
        post(l4, x, z, h, 0.12, 0.08, name="Prop_Post")
    tin_roof("Deco_RoofTin", -1.82, 0.3, 1.2, 2.98, -0.1, 2.68, l4, n=15, seed=6, patches=1)
    box("Deco_RoofBeam", (2.1, 0.1, 0.1), (-0.75, 2.62, -0.1), m("wood_d"), l4, bevel=0.0)
    for x in (-1.6, 0.15):
        seg("Deco_RoofSide", (x, 2.3, -1.05), (x, 2.95, 1.2), 0.1, 0.1, m("wood_d"), l4)
    l5 = level(r, 5)  # wheelbarrow of ore
    g = grp("Barrow", l5, (0.55, 0.1, -1.28), rot_y=70)
    prism("Prop_Barrow", [(-0.36, 0.3), (0.34, 0.24), (0.46, 0.56), (-0.44, 0.52)], 0.24, (0, 0, 0), ms("red_d", "red"), g, bevel=0.01, tone=top_light)
    blob("Deco_Ore", (0.3, 0.16, 0.2), (0, 0.54, 0.02), ms("rust_d", "rust", "stone_l"), g, seed=3, subdiv=1, jit=0.2)
    cyl("Deco_BarrowWheel", 0.16, 0.07, (0, 0.16, 0.56), m("tire"), g, verts=10, rot=(0, 0, 90))
    for sx in (-1, 1):
        seg("Deco_BarrowGrip", (sx * 0.2, 0.3, 0.5), (sx * 0.24, 0.46, -0.85), 0.045, 0.045, m("wood_n"), g)
        box("Deco_BarrowLeg", (0.04, 0.3, 0.04), (sx * 0.2, 0.15, -0.3), m("steel_d"), g, bevel=0.0)
    l6 = level(r, 6)  # finished guns on the rack, ammunition
    crate(l6, 1.42, 0.1, -0.02, 0.5, -8, ("olive_d", "olive", "wood_x"), mark="yellow", h=0.36)
    crate(l6, 1.42, 0.46, -0.02, 0.4, 10, ("rust_d", "rust", "wood_x"), h=0.26)
    rifle(l6, 1.45, 1.66, -0.85, rot=(0, 90, 0), s=1.1, wood="wood_n", scope=True)
    for z in (-1.15, -0.55):
        box("Deco_GunFork", (0.06, 0.2, 0.05), (1.5, 1.6, z), m("steel_d"), l6, bevel=0.0)
    l7 = level(r, 7)  # steel chimney with a cap
    cyl("Deco_RoofFlue", 0.32, 0.95, (kx, 3.86, kz), ms("steel_d", "steel"), l7, verts=10, tone=lambda f: f.index % 2)
    for y in (3.44, 3.9, 4.3):
        cyl("Deco_RoofFlueRing", 0.36, 0.08, (kx, y, kz), m("steel_d"), l7, verts=10)
    for a in range(3):
        box("Deco_RoofCapLeg", (0.04, 0.2, 0.04), (kx + 0.24 * math.cos(a * 2.1), 4.42, kz + 0.24 * math.sin(a * 2.1)), m("steel_d"), l7, bevel=0.0)
    cyl("Deco_RoofCap", 0.46, 0.16, (kx, 4.58, kz), ms("rust_d", "rust"), l7, verts=10, r2=0.06, tone=lambda f: f.index % 2)
    cyl("Deco_RoofGlow", 0.26, 0.04, (kx, 4.35, kz), m("Glow_hot"), l7, verts=9)
    l8 = level(r, 8)  # grindstone
    g = grp("Grinder", l8, (-1.05, 0.1, -1.35), rot_y=30)
    for sx in (-1, 1):
        box("Prop_GrindLeg", (0.07, 0.62, 0.36), (sx * 0.17, 0.31, 0), m("wood_d"), g, bevel=0.01)
    cyl("Deco_Grindstone", 0.29, 0.14, (0, 0.62, 0), ms("stone_d", "stone_l"), g, verts=12, rot=(0, 0, 90), tone=lambda f: f.index % 2)
    cyl("Deco_GrindAxle", 0.035, 0.56, (0, 0.62, 0), m("steel_l"), g, verts=6, rot=(0, 0, 90))
    seg("Deco_GrindCrank", (0.29, 0.62, 0), (0.29, 0.82, 0.08), 0.035, 0.035, m("steel_l"), g)
    l9 = level(r, 9)  # chain hoist and lamps at the lean-to
    seg("Deco_RoofCrane", (-1.75, 2.52, -0.62), (0.32, 2.52, -0.62), 0.09, 0.12, m("yellow"), l9)
    for i in range(6):
        box("Deco_Chain", (0.05, 0.07, 0.025), (-0.62, 2.4 - i * 0.1, -0.62), m("steel_l"), l9, bevel=0.0, rot_y=90 * (i % 2))
    box("Deco_Hook", (0.14, 0.1, 0.08), (-0.62, 1.8, -0.62), m("yellow_d"), l9, bevel=0.02)
    lantern(l9, -1.6, 1.85, -1.18, 1.2, hook=0.25)
    lantern(l9, 0.15, 1.85, -1.18, 1.2, hook=0.25)
    l10 = level(r, 10)  # crossed guns in gold, golden bands
    g = grp("Emblem", l10, (-0.75, 3.12, -0.02), rot=(14, 0, 0))
    cyl("Deco_RoofEmblem", 0.5, 0.06, (0, 0.2, 0), ms("red_d", "red"), g, verts=12, rot=(90, 0, 0))
    cyl("Deco_RoofEmblemRim", 0.55, 0.04, (0, 0.2, 0.025), m("Gold"), g, verts=12, rot=(90, 0, 0))
    rifle(g, 0.02, 0.2, -0.07, rot=(0, 0, 38), s=0.78, wood="Gold", metal="Gold", name="Deco_RoofEmblemGun")
    rifle(g, -0.02, 0.2, -0.1, rot=(0, 180, 38), s=0.78, wood="Gold", metal="Gold", name="Deco_RoofEmblemGun")
    for y, rad in ((0.65, 0.965), (0.93, 0.94), (2.1, 0.5), (3.1, 0.42)):
        cyl("Deco_GoldBand", rad, 0.07, (kx, y, kz), m("Gold"), l10, verts=12 if rad > 0.6 else 10)
    pennant(l10, kx + 0.05, 4.72, kz, "red", "Gold_d", 0.8, 0.42, yaw=35, name="Deco_RoofFlag")
    cyl("Deco_RoofPole", 0.03, 0.7, (kx, 4.88, kz), m("steel_l"), l10, verts=6)
    interact(r, -0.5, 0.1, -1.45)
    return r


# ================================================================ armor forge

def armor_forge():
    r = lp.empty("ArmorForge")
    box("Floor", (3.9, 0.07, 3.9), (0, 0.035, 0), m("stone_d"), r, bevel=0.0)
    rng = random.Random(6)
    for i in range(4):
        for j in range(4):
            box("Floor_Slab", (0.94, 0.045, 0.94), (-1.455 + i * 0.97, 0.078 + rng.uniform(-0.004, 0.004), -1.455 + j * 0.97), m(rng.choice(("stone", "stone_l", "stone", "steel"))), r, bevel=0.0)
    weeds(r, [(-1.9, -1.9), (1.9, 1.9), (1.92, -0.3)], seed=6)
    # the arch: corrugated segments in blue tones along a half circle, z from -0.45 to 1.85
    rad, n = 1.72, 11
    for i in range(n):
        a = math.pi * (i + 0.5) / n
        x, y = -math.cos(a) * rad, math.sin(a) * rad + 0.12
        length = math.pi * rad / n + 0.05
        tilt = 90 - math.degrees(a)
        side = i in (0, 1, n - 2, n - 1)
        nm = "Wall_Arch" if side else "Deco_RoofArch"
        for k in range(3):
            z0 = 1.85 - (k + 0.5) * 0.767
            key = ("blue", "blue_d", "blue", "blue_l", "blue")[(i * 2 + k * 3) % 5]
            box(nm, (length, 0.07, 0.757), (x, y, z0), m(key), r, bevel=0.0, rot=(0, 0, tilt))
        for z in (-0.45, 0.33, 1.1, 1.83):
            box("Deco_RoofRib" if not side else "Deco_Rib", (length + 0.01, 0.13, 0.09), (x, y, z), m("steel_d" if z > -0.4 else "yellow"), r, bevel=0.0, rot=(0, 0, tilt))
        if i % 2 == 0:
            box("Deco_RoofRivet" if not side else "Deco_Rivet", (0.05, 0.16, 0.05), (x, y, -0.45), m("steel_l"), r, bevel=0.0, rot=(0, 0, tilt))
    box("Deco_RoofRust", (0.42, 0.09, 0.5), (0.72, 1.7, 0.75), m("rust"), r, bevel=0.0, rot=(0, 0, -25))
    box("Deco_RoofRust", (0.3, 0.09, 0.34), (-1.12, 1.42, 1.35), m("rust_d"), r, bevel=0.0, rot=(0, 0, 42))
    # back wall, stepped
    for i in range(9):
        x = -1.44 + i * 0.36
        h = math.sqrt(max(0.0, 1.66 ** 2 - x * x))
        box("Wall_Back", (0.35, h, 0.08), (x, 0.1 + h / 2, 1.82), m(("steel", "steel_d", "steel")[i % 3]), r, bevel=0.0)
    # shield over the entrance
    g = grp("Crest", r, (0, 1.98, -0.55), rot=(8, 0, 0))
    prism("Deco_RoofShield", [(0.05, 0.42), (0.1, 0.12), (0.07, -0.2), (0.02, -0.42), (-0.05, -0.42), (-0.05, 0.42)], (0.08, 0.44, -0.42, 0.02), (0, 0, 0), m("Silver"), g, rot_y=180, bevel=0.02)
    box("Deco_RoofCross", (0.17, 0.66, 0.03), (0, 0.02, -0.11), m("blue_d"), g, bevel=0.0)
    box("Deco_RoofCross", (0.72, 0.16, 0.03), (0, 0.12, -0.115), m("blue_d"), g, bevel=0.0)
    cyl("Deco_RoofBoss", 0.12, 0.07, (0, 0.12, -0.14), m("Gold_d"), g, verts=8, rot=(90, 0, 0), r2=0.06)
    # workbench with plates, a dummy, barrel, crate
    dummy(r, 0.95, 0.1, 0.35, "olive", "olive_d", 15, plate="steel_l")
    g = grp("Bench", r, (-0.62, 0.1, 0.75))
    box("Prop_Bench", (1.3, 0.09, 0.68), (0, 0.8, 0), ms("wood_d", "wood_l"), g, bevel=0.012, tone=top_light)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_BenchLeg", (0.09, 0.78, 0.09), (sx * 0.55, 0.39, sz * 0.25), m("wood_d"), g, bevel=0.0)
    box("Deco_BenchShelf", (1.1, 0.05, 0.5), (0, 0.28, 0), m("wood"), g, bevel=0.0)
    for i in range(4):
        box("Deco_Plate", (0.4, 0.045, 0.32), (0.3, 0.87 + i * 0.05, 0), m("steel_l" if i % 2 else "steel"), g, bevel=0.012, rot_y=i * 9 - 10)
    helmet(g, -0.32, 0.85, 0.02, "steel_l", "steel_d", 1.0)
    hammer(g, -0.02, 0.87, -0.2, rot=(90, 40, 0))
    barrel(r, -1.45, 0.1, -1.3, 0.3, 0.75, "blue", "blue_d")
    crate(r, 1.42, 0.1, -1.35, 0.58, -10, mark="blue")

    # ---- levels
    l2 = level(r, 2)  # stack of steel sheets
    pallet(l2, 1.4, 0.1, -0.6, 0.8, 0.6)
    for i in range(5):
        box("Deco_Sheet", (0.7, 0.04, 0.5), (1.4 + (i % 2) * 0.03, 0.245 + i * 0.045, -0.6), m(("steel", "steel_l", "rust", "steel_l", "steel")[i]), l2, bevel=0.0, rot_y=i * 3 - 5)
    l3 = level(r, 3)  # shields leaning at the arch
    for i, (z, k, d, a) in enumerate(((-0.62, "red", "red_d", 14), (-1.02, "steel_l", "steel_d", 20))):
        g = grp("Lean", l3, (-1.62 + i * 0.16, 0.1, z), rot=(0, 90, a))
        prism("Deco_Shield", [(0.03, 0.8), (0.07, 0.45), (0.05, 0.15), (0.0, 0.0), (-0.04, 0.0), (-0.04, 0.8)], (0.08, 0.3, 0.0, 0.4), (0, 0, 0), m(k), g, bevel=0.01)
        cyl("Deco_ShieldBoss", 0.1, 0.06, (0, 0.48, 0.09), m("Gold_d" if i == 0 else d), g, verts=8, rot=(90, 0, 0))
        box("Deco_ShieldBand", (0.5, 0.07, 0.02), (0, 0.62, 0.07), m(d), g, bevel=0.0)
    l4 = level(r, 4)  # awning in front of the arch
    for x in (-1.72, 1.72):
        post(l4, x, -1.72, 2.0, 0.11, 0.08)
    awning(l4, -1.85, 1.85, -0.5, 2.42, -1.86, 2.0, ms("blue", "cream", "blue_d", "cream_d"), stripes=9, sag=0.07, fringe=0.16)
    l5 = level(r, 5)  # small furnace with glowing slit
    g = grp("Oven", l5, (0.25, 0.1, 1.35))
    box("Prop_Oven", (0.7, 0.85, 0.55), (0, 0.43, 0), ms("brick_d", "brick", "brick_l"), g, bevel=0.03, tone=three)
    box("Deco_OvenMouth", (0.42, 0.26, 0.04), (0, 0.42, -0.28), m("Glow_hot"), g, bevel=0.0)
    box("Deco_OvenLid", (0.5, 0.06, 0.05), (0, 0.58, -0.29), m("steel_d"), g, bevel=0.0)
    cyl("Deco_RoofPipe", 0.11, 1.55, (0.25, 2.18, 1.4), ms("steel_d", "steel"), l5, verts=8, tone=lambda f: f.index % 2)
    cyl("Deco_RoofPipeCap", 0.19, 0.1, (0.25, 3.0, 1.4), m("rust"), l5, verts=8, r2=0.05)
    l6 = level(r, 6)  # painted shields on the outside of the arch, a second dummy inside
    for i, (z, k, d) in enumerate(((1.45, "red", "red_d"), (0.72, "cream", "blue_d"), (0.0, "yellow", "yellow_d"))):
        a = math.pi * 2.75 / n
        g = grp("Shield", l6, (-math.cos(a) * (rad + 0.09), math.sin(a) * (rad + 0.09) + 0.12, z), rot=(0, 0, 90 - math.degrees(a)))
        cyl("Deco_RoundShield", 0.31, 0.07, (0, 0, 0), ms(d, k), g, verts=10, bevel=0.02, tone=lambda f: 1 if f.normal.y > 0.9 else 0)
        box("Deco_RoundShieldBar", (0.56, 0.03, 0.1), (0, 0.045, 0), m(d), g, bevel=0.0)
        cyl("Deco_RoundShieldBoss", 0.09, 0.07, (0, 0.07, 0), m("Silver"), g, verts=8, r2=0.04)
    dummy(l6, 0.42, 0.1, -0.12, "blue_d", "black", -10, head="blue", plate="steel_l")
    l7 = level(r, 7)  # roof ridge: turning vents and a cat walk
    box("Deco_RoofRidge", (0.5, 0.08, 2.2), (0, 1.94, 0.7), ms("steel_d", "steel_l"), l7, bevel=0.0, tone=top_light)
    for z in (0.15, 1.25):
        cyl("Deco_RoofVent", 0.13, 0.28, (0, 2.1, z), m("steel_d"), l7, verts=8)
        blob("Deco_RoofVentTop", (0.25, 0.2, 0.25), (0, 2.36, z), ms("steel_d", "steel", "Silver"), l7, subdiv=1, jit=0.0)
    for x in (-0.95, 0.95):
        box("Deco_RoofWindow", (0.5, 0.05, 0.62), (x, 1.62, 0.72), m("Glass"), l7, bevel=0.0, rot=(0, 0, -34 if x > 0 else 34))
        box("Deco_RoofWindowRim", (0.6, 0.04, 0.72), (x, 1.6, 0.72), m("steel_d"), l7, bevel=0.0, rot=(0, 0, -34 if x > 0 else 34))
    l8 = level(r, 8)  # gas bottles and welding mask
    for i, k in enumerate(("red", "yellow")):
        cyl("Prop_Bottle", 0.12, 0.85, (0.75 + i * 0.3, 0.53, -1.72), m(k), l8, verts=8, bevel=0.03)
        cyl("Deco_BottleCap", 0.05, 0.12, (0.75 + i * 0.3, 1.0, -1.72), m("Gold_d"), l8, verts=6)
    box("Deco_BottleBand", (0.58, 0.06, 0.3), (0.9, 0.65, -1.72), m("steel_d"), l8, bevel=0.0)
    for x in (-1.72, 1.72):
        lantern(l8, x, 1.56, -1.84, 1.15, hook=0.16)
    l9 = level(r, 9)  # flood lights on the arch, pennants
    for x, a in ((-1.05, 25), (1.05, -25)):
        flood(l9, x * 1.62, 2.3, -1.78, a, 1.35, name="Deco_RoofFlood")
    bunting(l9, (-1.72, 1.96, -1.93), (1.72, 1.96, -1.93), ("blue", "cream", "Gold", "red"), n=8, sag=0.2, s=0.27, name="Deco_RoofBunting")
    l10 = level(r, 10)  # winged golden emblem
    g = grp("Gold", l10, (0, 2.62, -0.45), rot=(10, 0, 0))
    box("Deco_RoofEmblemFoot", (0.7, 0.12, 0.2), (0, -0.2, 0.05), m("steel_d"), g, bevel=0.02)
    prism("Deco_RoofEmblem", [(0.05, 0.62), (0.1, 0.32), (0.06, 0.05), (0.0, -0.14), (-0.05, -0.14), (-0.05, 0.62)], (0.06, 0.32, -0.14, 0.3), (0, 0, 0), m("Gold"), g, rot_y=180, bevel=0.02)
    box("Deco_RoofEmblemBand", (0.1, 0.5, 0.03), (0, 0.28, -0.11), m("blue"), g, bevel=0.0)
    for sx in (-1, 1):
        for i in range(4):
            box("Deco_RoofWing", (0.62 - i * 0.1, 0.1, 0.05), (sx * (0.56 - i * 0.05), 0.5 - i * 0.13, 0.0), m("Gold" if i % 2 == 0 else "Gold_d"), g, bevel=0.0, rot=(0, 0, sx * (24 - i * 7)))
    for z in (-0.45, 1.83):
        for i in range(2, n - 2):
            a = math.pi * (i + 0.5) / n
            box("Deco_RoofGoldRib", (math.pi * rad / n + 0.04, 0.05, 0.13), (-math.cos(a) * (rad + 0.075), math.sin(a) * (rad + 0.075) + 0.12, z), m("Gold"), l10, bevel=0.0, rot=(0, 0, 90 - math.degrees(a)))
    interact(r, -0.3, 0.08, -1.2)
    return r


# ================================================================ container

def container():
    r = lp.empty("Container")
    W, D, H, t, z0 = 4.0, 4.0, 2.5, 0.16, 0.12
    dx, dw, dh = -0.9, 1.4, 2.05       # front door
    sz, sw = 0.6, 1.0                  # side door on the left wall
    top = z0 + H
    body = ("teal", "teal_d", "teal_l")
    COLORS.update(teal="#5F8C7C", teal_d="#456A5E", teal_l="#7BA896")
    box("Floor", (W, z0 - 0.02, D), (0, (z0 - 0.02) / 2, 0), m("steel_d"), r, bevel=0.0)
    for i in range(8):
        box("Floor_Board", (W - 0.3, 0.03, 0.44), (0, z0 - 0.012, -1.68 + i * 0.48), m(("wood", "wood_g", "wood_d", "wood_g")[i % 4]), r, bevel=0.0)

    def wall(name, a, b, y0, y1, at, axis, seed):
        """Corrugated steel: a flat plate plus upright ribs outside."""
        L, h = b - a, y1 - y0
        out = 1 if at > 0 else -1
        c = (a + b) / 2
        if axis == "x":
            box(name, (L, h, t), (c, y0 + h / 2, at), m(body[0]), r, bevel=0.0)
        else:
            box(name, (t, h, L), (at, y0 + h / 2, c), m(body[0]), r, bevel=0.0)
        n = max(1, round(L / 0.3))
        rng = random.Random(seed)
        for i in range(n):
            u = a + (i + 0.5) * L / n
            k = "rust" if rng.random() < 0.1 else body[1 if i % 2 else 2]
            sz_ = (L / n * 0.55, h - 0.02, 0.05)
            p = (u, y0 + h / 2, at + out * (t / 2 + 0.022))
            if axis != "x":
                sz_, p = (0.05, h - 0.02, L / n * 0.55), (at + out * (t / 2 + 0.022), y0 + h / 2, u)
            box("Deco_Corrugation", sz_, p, m(k), r, bevel=0.0)
    f, s = -D / 2 + t / 2 + 0.03, -W / 2 + t / 2 + 0.03
    wall("Wall_Back", -W / 2, W / 2, z0, top, -f, "x", 1)
    wall("Wall_Side", -D / 2 + 0.1, D / 2 - 0.1, z0, top, -s, "z", 2)
    wall("Wall_FrontR", dx + dw / 2, W / 2, z0, top, f, "x", 3)
    wall("Wall_FrontL", -W / 2, dx - dw / 2, z0, top, f, "x", 4)
    wall("Wall_Lintel", dx - dw / 2, dx + dw / 2, z0 + dh, top, f, "x", 5)
    wall("Wall_LeftA", sz + sw / 2, D / 2 - 0.1, z0, top, s, "z", 6)
    wall("Wall_LeftB", -D / 2 + 0.1, sz - sw / 2, z0, top, s, "z", 7)
    wall("Wall_Lintel2", sz - sw / 2, sz + sw / 2, z0 + dh, top, s, "z", 8)
    # corner castings and frame
    for x in (-1, 1):
        for z in (-1, 1):
            box("Deco_Corner", (0.2, H, 0.2), (x * (W / 2 - 0.08), z0 + H / 2, z * (D / 2 - 0.08)), m("teal_d"), r, bevel=0.02)
            for y in (0.1, top - 0.02):
                box("Deco_Casting", (0.25, 0.2, 0.25), (x * (W / 2 - 0.09), y + 0.02, z * (D / 2 - 0.09)), m("steel"), r, bevel=0.025)
    # door frames in warning yellow
    for x in (dx - dw / 2, dx + dw / 2):
        box("Deco_DoorPost", (0.13, dh, t + 0.12), (x, z0 + dh / 2, f), m("yellow"), r, bevel=0.012)
    box("Deco_DoorHead", (dw + 0.13, 0.13, t + 0.12), (dx, z0 + dh, f), m("yellow"), r, bevel=0.012)
    for i in range(5):
        box("Deco_DoorStripe", (0.12, 0.135, 0.02), (dx - 0.56 + i * 0.28, z0 + dh, f - t / 2 - 0.066), m("black"), r, bevel=0.0, rot=(0, 0, 25))
    for z in (sz - sw / 2, sz + sw / 2):
        box("Deco_DoorPost", (t + 0.12, dh, 0.13), (s, z0 + dh / 2, z), m("yellow"), r, bevel=0.012)
    box("Deco_DoorHead", (t + 0.12, 0.13, sw + 0.13), (s, z0 + dh, sz), m("yellow"), r, bevel=0.012)
    # opened door leaf with locking bars
    g = grp("Leaf", r, (dx - dw / 2 - 0.02, z0, f - 0.12), rot_y=17)
    box("Deco_DoorLeaf", (0.66, dh - 0.1, 0.06), (-0.33, dh / 2, 0), m("teal"), g, bevel=0.01)
    for x in (-0.48, -0.2):
        cyl("Deco_DoorBar", 0.022, dh - 0.16, (x, dh / 2, -0.06), m("steel_l"), g, verts=6)
        box("Deco_DoorGrip", (0.2, 0.05, 0.04), (x + 0.05, 0.95, -0.09), m("steel_l"), g, bevel=0.0)
    # stencilled number on the front
    for i, (w, x) in enumerate(((0.16, 0.45), (0.16, 0.68), (0.16, 0.91), (0.42, 1.36))):
        box("Deco_Stencil", (w, 0.2, 0.012), (x, 2.2, f - t / 2 - 0.055), m("cream"), r, bevel=0.0)
        box("Deco_Stencil", (w * 0.45, 0.07, 0.014), (x + 0.01 * i, 2.2, f - t / 2 - 0.058), m("teal_d"), r, bevel=0.0)
    box("Deco_Rust", (0.5, 0.28, 0.012), (1.5, 0.35, f - t / 2 - 0.055), m("rust"), r, bevel=0.0)
    box("Deco_Rust", (0.012, 0.4, 0.34), (s - t / 2 - 0.055, 0.45, -1.4), m("rust_d"), r, bevel=0.0)
    # roof: ribbed, with a patch and moss; fades when the player is inside
    box("Deco_Roof", (W - 0.1, 0.1, D - 0.1), (0, top + 0.05, 0), m("teal_d"), r, bevel=0.0)
    for i in range(12):
        box("Deco_RoofRib", (0.17, 0.05, D - 0.3), (-1.76 + i * 0.32, top + 0.12, 0), m(("teal", "teal", "teal_l", "teal")[i % 4]), r, bevel=0.0)
    for x in (-1, 1):
        box("Deco_RoofEdge", (0.12, 0.16, D), (x * (W / 2 - 0.05), top + 0.08, 0), ms("yellow_d", "yellow"), r, bevel=0.012, tone=top_light)
        box("Deco_RoofEdge", (W, 0.16, 0.12), (0, top + 0.08, x * (D / 2 - 0.05)), ms("yellow_d", "yellow"), r, bevel=0.012, tone=top_light)
    u3 = until(r, 7)
    box("Deco_RoofPatch", (0.9, 0.05, 0.7), (0.9, top + 0.15, 0.7), m("rust"), u3, bevel=0.0, rot_y=8)
    box("Deco_RoofPatch", (0.6, 0.05, 0.5), (-0.7, top + 0.15, -0.9), m("tin"), u3, bevel=0.0, rot_y=-6)
    # inside: lockers, safe, chest
    for i, k in enumerate(("blue", "steel", "blue", "steel")):
        x = -1.1 + i * 0.6
        box("Prop_Locker", (0.57, 1.8, 0.48), (x, z0 + 0.9, 1.52), ms(k + "_d", k), r, bevel=0.02, tone=top_light)
        for q in range(3):
            box("Deco_LockerSlit", (0.3, 0.03, 0.012), (x, z0 + 1.5 + q * 0.07, 1.274), m("black"), r, bevel=0.0)
        box("Deco_LockerGrip", (0.035, 0.18, 0.03), (x + 0.18, z0 + 0.95, 1.265), m("steel_l"), r, bevel=0.0)
    box("Prop_Safe", (0.8, 0.95, 0.75), (1.35, z0 + 0.475, 0.0), ms("black", "steel_d", "steel"), r, bevel=0.03, tone=three)
    cyl("Deco_SafeDial", 0.13, 0.05, (0.93, z0 + 0.58, 0.0), m("Silver"), r, verts=10, rot=(0, 0, 90))
    box("Deco_SafeGrip", (0.05, 0.26, 0.05), (0.92, z0 + 0.55, -0.22), m("Gold_d"), r, bevel=0.0)
    box("Prop_Chest", (0.8, 0.42, 0.5), (1.3, z0 + 0.21, -1.05), ms("wood_d", "wood", "wood_l"), r, bevel=0.02, tone=three)
    box("Deco_ChestBand", (0.1, 0.44, 0.53), (1.3, z0 + 0.215, -1.05), m("Gold_d"), r, bevel=0.0)

    # ---- levels
    y = top + 0.14
    l2 = level(r, 2)  # lamp over the door
    box("Deco_LampArm", (0.06, 0.06, 0.24), (dx, 2.45, -2.0), m("steel_d"), l2, bevel=0.0)
    cyl("Deco_LampHood", 0.19, 0.12, (dx, 2.42, -2.06), m("steel_d"), l2, verts=8, r2=0.06)
    cyl("Deco_LampBulb", 0.1, 0.08, (dx, 2.34, -2.06), m("Glow"), l2, verts=8)
    box("Deco_RoofBeaconFoot", (0.3, 0.12, 0.3), (-1.62, y + 0.06, -0.1), ms("steel_d", "steel_l"), l2, bevel=0.02, tone=top_light)
    cyl("Deco_RoofBeacon", 0.13, 0.24, (-1.62, y + 0.24, -0.1), m("Glow_hot"), l2, verts=8, r2=0.09)
    l3 = level(r, 3)  # cooling unit on the roof
    box("Deco_RoofUnit", (0.85, 0.5, 0.7), (1.25, y + 0.25, 1.2), ms("steel_d", "steel_l", "Silver"), l3, bevel=0.025, tone=three)
    cyl("Deco_RoofFan", 0.26, 0.03, (1.25, y + 0.515, 1.2), m("steel_d"), l3, verts=12)
    for a in (0, 60, 120):
        box("Deco_RoofFanBlade", (0.46, 0.02, 0.07), (1.25, y + 0.535, 1.2), m("steel_l"), l3, bevel=0.0, rot_y=a)
    for i in range(4):
        box("Deco_RoofSlit", (0.6, 0.04, 0.02), (1.25, y + 0.1 + i * 0.09, 0.84), m("black"), l3, bevel=0.0)
    seg("Deco_RoofPipe", (0.82, y + 0.12, 1.3), (-0.2, y + 0.06, 1.5), 0.09, 0.09, m("steel_d"), l3)
    l4 = level(r, 4)  # armor plates on the walls
    for i, (x, w, h, yy) in enumerate(((0.32, 0.62, 1.25, 0.85), (1.02, 0.7, 1.4, 0.92), (1.62, 0.44, 1.15, 0.78))):
        box("Deco_Armor", (w, h, 0.05), (x, z0 + yy, f - t / 2 - 0.085), ms("steel", "steel_l"), l4, bevel=0.012, tone=lambda q, i=i: i % 2)
        for a in (-1, 1):
            for b in (-1, 1):
                box("Deco_Bolt", (0.06, 0.06, 0.03), (x + a * (w / 2 - 0.07), z0 + yy + b * (h / 2 - 0.08), f - t / 2 - 0.12), m("Gold_d"), l4, bevel=0.0)
    for i, (z, w, h, yy) in enumerate(((-1.35, 0.8, 1.45, 0.95), (-0.5, 0.75, 1.2, 0.85), (1.5, 0.6, 1.35, 0.9))):
        box("Deco_Armor", (0.05, h, w), (s - t / 2 - 0.085, z0 + yy, z), ms("steel", "steel_l"), l4, bevel=0.012, tone=lambda q, i=i: (i + 1) % 2)
        for a in (-1, 1):
            for b in (-1, 1):
                box("Deco_Bolt", (0.03, 0.06, 0.06), (s - t / 2 - 0.12, z0 + yy + b * (h / 2 - 0.08), z + a * (w / 2 - 0.07)), m("Gold_d"), l4, bevel=0.0)
    l5 = level(r, 5)  # solar panels
    for i in range(2):
        g = grp("Solar", l5, (-1.25 + i * 1.02, y + 0.26, 1.25), rot=(-24, 0, 0))
        box("Deco_RoofSolar", (0.94, 0.05, 0.86), (0, 0, 0), m("Silver"), g, bevel=0.0)
        for a in range(3):
            for b in range(2):
                box("Deco_RoofCell", (0.27, 0.02, 0.38), (-0.3 + a * 0.3, 0.03, -0.2 + b * 0.4), m("blue_d" if (a + b) % 2 else "blue"), g, bevel=0.0)
        for q in (-1, 1):
            box("Deco_RoofSolarLeg", (0.05, 0.3, 0.05), (-1.25 + i * 1.02 + q * 0.36, y + 0.2, 1.58), m("steel_d"), l5, bevel=0.0)
    l6 = level(r, 6)  # radio mast and camera
    box("Deco_RoofMastFoot", (0.3, 0.1, 0.3), (1.7, y + 0.05, 0.4), m("steel_d"), l6, bevel=0.02)
    cyl("Deco_RoofMast", 0.035, 1.7, (1.7, y + 0.9, 0.4), m("steel_l"), l6, verts=6)
    for i, w in enumerate((0.7, 0.52, 0.34)):
        box("Deco_RoofAntenna", (w, 0.03, 0.03), (1.7, y + 1.15 + i * 0.22, 0.4), m("steel_l"), l6, bevel=0.0, rot_y=20)
    cyl("Deco_RoofBlink", 0.06, 0.09, (1.7, y + 1.8, 0.4), m("Glow_hot"), l6, verts=6)
    box("Deco_Camera", (0.13, 0.12, 0.26), (0.02, 2.42, -2.02), ms("cream_d", "cream"), l6, bevel=0.015, rot=(-18, -30, 0), tone=top_light)
    l7 = level(r, 7)  # guard deck with sandbags and rails on the front half
    for i in range(6):
        box("Deco_RoofDeck", (3.7, 0.05, 0.24), (0, y + 0.05, -1.72 + i * 0.27), m(("wood_l", "wood", "wood_g")[i % 3]), l7, bevel=0.0)
    for i in range(6):
        for row in range(2 if i % 5 else 3):
            box("Deco_RoofBag", (0.56, 0.19, 0.3), (-1.52 + i * 0.6 + (0.14 if row % 2 else 0), y + 0.17 + row * 0.17, -1.68), m(("sand", "sand_d", "sand_l")[(i + row) % 3]), l7, bevel=0.06, rot_y=(i * 37 % 9) - 4)
    for i in range(3):
        for row in range(2):
            box("Deco_RoofBag", (0.3, 0.19, 0.56), (-1.72, y + 0.17 + row * 0.17, -1.2 + i * 0.6 + (0.12 if row else 0)), m(("sand", "sand_l", "sand_d")[(i + row) % 3]), l7, bevel=0.06)
    l8 = level(r, 8)  # sunshade over the deck, ammunition
    for x, z, h in ((-0.2, -1.5, 1.35), (1.75, -1.5, 1.35), (-0.2, -0.25, 1.6), (1.75, -0.25, 1.6)):
        box("Deco_RoofPole", (0.06, h, 0.06), (x, y + 0.05 + h / 2, z), m("wood_d"), l8, bevel=0.0)
    sheet("Deco_RoofShade", lambda u, v: (-0.32 + 2.2 * u, y + 1.68 - 0.27 * v - 0.1 * math.sin(math.pi * u) * math.sin(math.pi * v), -0.12 - 1.52 * v), 6, 3, ms("olive", "olive_d", "sand_d"), l8, tone=lambda i, j: (0, 1, 0, 2, 1)[(i * 2 + j * 3) % 5], t=0.03)
    l9 = level(r, 9)  # flood lights
    for x, a in ((-1.85, 30), (1.85, -30)):
        box("Deco_RoofFloodPole", (0.06, 0.8, 0.06), (x, y + 0.4, -1.9), m("steel_d"), l9, bevel=0.0)
        flood(l9, x, y + 0.98, -1.9, a, 1.6, name="Deco_RoofFlood")
    l10 = level(r, 10)  # golden seal and flag
    g = grp("Seal", l10, (0.95, 1.12, f - t / 2 - 0.14))
    cyl("Deco_Seal", 0.42, 0.06, (0, 0, 0), m("Gold"), g, verts=14, rot=(90, 0, 0))
    cyl("Deco_Seal", 0.33, 0.07, (0, 0, -0.005), m("teal_d"), g, verts=14, rot=(90, 0, 0))
    _gold_star(g, 0, 0, -0.06, 0.24)
    for x in (dx - dw / 2, dx + dw / 2):
        box("Deco_GoldPost", (0.16, 0.16, t + 0.17), (x, z0 + dh, f), m("Gold"), l10, bevel=0.02)
        box("Deco_GoldPost", (0.16, 0.16, t + 0.17), (x, z0 + 0.12, f), m("Gold"), l10, bevel=0.02)
    cyl("Deco_RoofFlagPole", 0.035, 2.3, (-1.8, y + 1.15, 1.8), m("wood_n"), l10, verts=6)
    blob("Deco_RoofKnob", (0.07, 0.07, 0.07), (-1.8, y + 2.33, 1.8), m("Gold"), l10, subdiv=1, jit=0.0)
    pennant(l10, -1.78, y + 1.7, 1.8, "yellow", "Gold_d", 0.95, 0.52, yaw=35, name="Deco_RoofFlag")
    interact(r, -0.9, 0.12, -1.2)
    return r


MODELS = {
    "Storage": ("Buildings", storage, "bld_storage"), "WeaponForge": ("Buildings", weapon_forge, "bld_weapon_forge"),
    "ArmorForge": ("Buildings", armor_forge, "bld_armor_forge"), "Container": ("Buildings", container, "bld_container"),
}
