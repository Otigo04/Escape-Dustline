"""The five market stalls (4 x 3 m): quartermaster, weapon, armor and scrap dealer, tailor.

The trader stands at (0, 0.3) between counter and back wall, the tailor at (0.65, 0.1): that spot and the front of the
counter stay free. The roof only covers the back half, so the camera sees the trader's head.
"""
from camp.common import *  # noqa: F401,F403
from camp.common import m, ms

W, D = 4.0, 3.0


def _frame(r, seed, roof, wall=None, side="wood"):
    deck(r, W, D, 0.1, 7, seed=seed)
    boards_wall(r, "Wall_Back", -W / 2 + 0.1, W / 2 - 0.1, 0.1, 2.35, at=1.38, mats=wall, seed=seed + 1)
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.1)
        boards_wall(r, "Wall_Side", 0.12, 1.3, 0.1, 1.15, axis="z", at=x, seed=seed + 5 + sx, rails=False, ragged=0.14)
        post(r, x, 0.05, 2.62, 0.13, 0.08)
        post(r, x, 1.4, 2.95, 0.14, 0.08)
        brace(r, (x, 2.1, 0.08), (x, 2.72, 0.75))
    box("Deco_RoofBeam", (W + 0.36, 0.11, 0.11), (0, 2.96, 1.5), m("wood_d"), r, bevel=0.015)
    box("Deco_RoofBeam", (W + 0.36, 0.1, 0.1), (0, 2.66, 0.05), m("wood_d"), r, bevel=0.015)
    roof(r)
    weeds(r, [(-1.93, -1.42), (1.95, 1.43), (-1.94, 0.6), (1.9, -1.3)], seed=seed)


def _counter(r, seed, cloth=None, w=3.4):
    """Counter at z -0.95 with a plank front, an apron cloth and a worn top."""
    rng = random.Random(seed)
    box("Prop_Counter", (w - 0.08, 0.94, 0.68), (0, 0.57, -0.95), m("wood_x"), r, bevel=0.0)
    n = 11
    for i in range(n):
        x = -w / 2 + (i + 0.5) * w / n
        box("Deco_Front", (w / n - 0.025, 0.86 - rng.uniform(0, 0.04), 0.05), (x, 0.55, -1.31), m(rng.choice(("wood", "wood", "wood_l", "wood_g"))), r, bevel=0.0)
    for sx in (-1, 1):
        for i in range(3):
            box("Deco_Front", (0.05, 0.86, 0.2), (sx * (w / 2 - 0.02), 0.55, -1.17 + i * 0.225), m(("wood", "wood_l", "wood_g")[i]), r, bevel=0.0)
        box("Deco_CounterPost", (0.11, 0.98, 0.11), (sx * (w / 2 - 0.03), 0.57, -1.3), m("wood_d"), r, bevel=0.012)
    for i in range(3):
        box("Deco_CounterTop", (w + 0.16 - 0.05 * (i % 2), 0.06, 0.29), (0.015 * (i - 1), 1.08, -1.25 + i * 0.3), m(("wood_l", "wood_n", "wood_l")[i]), r, bevel=0.012)
    if cloth:
        x0, x1 = cloth[2], cloth[3]
        k = max(4, round((x1 - x0) / 0.22))

        def fn(u, v):
            return (x0 + (x1 - x0) * u, 1.12 - v * (0.42 + 0.05 * math.cos(u * k * math.pi)), -1.40 - 0.02 * v)
        sheet("Deco_Cloth", fn, k, 2, ms(cloth[0], cloth[1]), r, tone=lambda i, j: j, t=0.0)
        box("Deco_ClothTop", (x1 - x0, 0.02, 0.86), ((x0 + x1) / 2, 1.118, -0.97), m(cloth[0]), r, bevel=0.0)


def _price(r, x, y=0.62, key="paper", w=0.34):
    box("Deco_Price", (w, 0.2, 0.025), (x, y, -1.36), m(key), r, bevel=0.0, rot=(0, 0, 4))
    box("Deco_PriceLine", (w * 0.6, 0.03, 0.01), (x, y + 0.03, -1.378), m("black"), r, bevel=0.0, rot=(0, 0, 4))
    box("Deco_PriceLine", (w * 0.4, 0.03, 0.01), (x - 0.03, y - 0.04, -1.378), m("red"), r, bevel=0.0, rot=(0, 0, 4))


def _on_roof(r, x, z, yaw=0.0):
    """Pivot on the roof slope for the big shape that tells the stalls apart from afar; leans toward the camera."""
    return grp("RoofPiece", r, (x, 2.83 + (z + 0.2) * 0.18, z), rot=(24, yaw, 0))


def _lanterns(r, xs=(-1.25, 1.25)):
    for x in xs:
        lantern(r, x, 2.12, 0.02, 1.15, hook=0.2)


def stall():
    r = lp.empty("QuartermasterStall")
    _frame(r, 3, lambda r: awning(r, -2.25, 2.25, 1.68, 3.06, -0.2, 2.72, ms("red", "cream", "red_d", "cream_d"), stripes=9))
    shelf(r, -0.72, 0.1, 1.08, 1.75, 1.85, 0.4, 3, seed=5)
    shelf(r, 1.05, 0.1, 1.08, 1.45, 1.45, 0.4, 3, seed=9)
    for i, (dx, k) in enumerate(((-0.45, "olive"), (0.05, "canvas"), (0.45, "blue_d"))):
        cyl("Deco_Bedroll", 0.11, 0.4, (1.05 + dx, 1.62, 1.08), m(k), r, verts=8, rot=(0, 0, 90))
    _counter(r, 4, ("red", "red_d", -1.72, -0.5))
    # goods on the counter: tins, bread crate, medicine, scales with weights
    for i, (x, z, k) in enumerate(((-1.5, -0.8, "cream"), (-1.32, -0.95, "rust_l"), (-1.52, -1.08, "blue_l"), (-1.36, -0.76, "olive"))):
        cyl("Deco_Tin", 0.075, 0.17, (x, 1.2, z), m(k), r, verts=8)
        cyl("Deco_TinLid", 0.078, 0.02, (x, 1.29, z), m("steel_l"), r, verts=8)
    crate(r, -0.78, 1.12, -0.92, 0.44, 8, h=0.2)
    for i in range(5):
        blob("Deco_Fruit", (0.07, 0.065, 0.07), (-0.92 + (i % 3) * 0.14, 1.36, -1.0 + (i // 3) * 0.15), ms("red_d", "red", "orange"), r, seed=i, subdiv=1, jit=0.04)
    box("Deco_MedBox", (0.36, 0.22, 0.26), (0.05, 1.22, -0.88), ms("cream_d", "cream", "cream"), r, bevel=0.02, tone=three)
    box("Deco_MedCross", (0.05, 0.13, 0.012), (0.05, 1.22, -1.015), m("red"), r, bevel=0.0)
    box("Deco_MedCross", (0.14, 0.045, 0.012), (0.05, 1.22, -1.018), m("red"), r, bevel=0.0)
    box("Deco_ScaleBase", (0.34, 0.06, 0.2), (0.72, 1.14, -0.92), m("steel_d"), r, bevel=0.01)
    box("Deco_ScalePost", (0.035, 0.3, 0.035), (0.72, 1.3, -0.92), m("Gold"), r, bevel=0.0)
    box("Deco_ScaleBar", (0.46, 0.025, 0.03), (0.72, 1.44, -0.92), m("Gold"), r, bevel=0.0, rot=(0, 0, 7))
    for sx in (-1, 1):
        cyl("Deco_ScalePan", 0.1, 0.025, (0.72 + sx * 0.21, 1.27 + sx * 0.03, -0.92), m("Gold_d"), r, verts=8)
    box("Deco_Ledger", (0.32, 0.04, 0.24), (1.28, 1.13, -1.02), m("paper"), r, bevel=0.0, rot_y=14)
    box("Deco_LedgerCover", (0.36, 0.02, 0.27), (1.28, 1.115, -1.02), m("leather"), r, bevel=0.0, rot_y=14)
    _price(r, 0.35)
    _price(r, 1.15, 0.55, "yellow", 0.28)
    # supplies on both sides
    crate(r, -1.5, 0.1, 0.42, 0.62, 6, mark="red")
    crate(r, -1.52, 0.72, 0.45, 0.44, -14, ("wood_l", "wood_n", "wood_d"))
    barrel(r, 1.62, 0.1, 0.35, 0.27, 0.75, "green", "green_d", open_="straw")
    sack(r, 1.2, 0.1, 0.62, 0.44, 20, seed=3)
    _lanterns(r)

    # on the roof: a bundle of supplies under a net
    g = _on_roof(r, 1.15, 0.72)
    box("Deco_RoofCrate", (0.72, 0.34, 0.5), (0, 0.19, 0), ms("wood_d", "wood", "wood_l"), g, bevel=0.015, tone=three)
    for sx in (-1, 0, 1):
        box("Deco_RoofCrateBand", (0.06, 0.36, 0.53), (sx * 0.31, 0.19, 0), m("wood_d"), g, bevel=0.0)
    cyl("Deco_RoofRoll", 0.14, 0.8, (0.02, 0.48, 0.02), m("olive"), g, verts=8, rot=(0, 0, 90))
    for sx in (-1, 1):
        cyl("Deco_RoofRollBand", 0.15, 0.05, (sx * 0.22, 0.48, 0.02), m("leather"), g, verts=8, rot=(0, 0, 90))
    box("Deco_RoofSack", (0.4, 0.26, 0.34), (-0.6, 0.14, 0.02), ms("canvas_d", "canvas", "canvas_l"), g, bevel=0.09, tone=three, rot_y=12)

    def box_icon(g):
        box("Deco_Icon", (0.24, 0.2, 0.02), (-0.72, 0, -0.055), m("cream"), g, bevel=0.0)
        box("Deco_Icon", (0.24, 0.035, 0.02), (-0.72, 0.02, -0.06), m("red_d"), g, bevel=0.0)
        for i, w in enumerate((0.5, 0.22, 0.3)):
            box("Deco_Icon", (w, 0.08, 0.02), (-0.25 + (0, 0.42, 0.74)[i], 0, -0.055), m("cream"), g, bevel=0.0)
    sign(r, 0, 3.42, 1.58, 2.3, 0.46, "red", "red_d", icon=box_icon, name="Deco_RoofSign")
    for sx in (-1, 1):
        box("Deco_RoofSignPost", (0.07, 0.6, 0.07), (sx * 0.9, 3.12, 1.67), m("wood_d"), r, bevel=0.0)
    interact(r, 0, 0.1, -2.2)
    return r


def weapon_dealer():
    r = lp.empty("WeaponDealer")

    def roof(r):
        tin_roof("Deco_RoofTin", -2.2, 2.2, 1.7, 3.08, -0.22, 2.74, r, ms("red_d", "steel_d", "red", "rust"), n=24, seed=8, patches=1)
        box("Deco_RoofEdge", (4.42, 0.13, 0.05), (0, 2.68, -0.22), m("black"), r, bevel=0.0)
        for i in range(9):
            box("Deco_RoofHazard", (0.2, 0.09, 0.02), (-1.95 + i * 0.49, 2.68, -0.252), m("yellow"), r, bevel=0.0, rot=(0, 0, 24))
        # camouflage net hanging off the right side
        sheet("Deco_RoofNet", lambda u, v: (2.2 + 0.1 * v, 2.86 - 0.9 * v - 0.12 * math.sin(u * 9), 1.5 - 1.5 * u), 7, 3, ms("olive", "olive_d", "green_d"), r, tone=lambda i, j: (i * 2 + j) % 3, t=0.0)
    _frame(r, 13, roof, wall=ms("wood_d", "wood", "wood_d", "steel_d"))
    # gun wall
    box("Deco_GunBoard", (3.3, 1.35, 0.04), (0, 1.6, 1.3), m("wood_x"), r, bevel=0.0)
    for i, (x, y, s, w, sc) in enumerate(((-1.0, 2.05, 0.95, "wood", False), (-1.0, 1.72, 1.05, "wood_l", True), (-1.0, 1.36, 0.9, "olive", False),
                                           (0.95, 2.02, 1.05, "wood", True), (0.95, 1.68, 0.85, "black", False))):
        rifle(r, x, y, 1.24, s=s, wood=w, scope=sc)
        for sx in (-0.3, 0.3):
            box("Deco_Peg", (0.03, 0.03, 0.1), (x + sx, y - 0.05, 1.26), m("steel_l"), r, bevel=0.0)
    for i in range(3):
        pistol(r, 0.6 + i * 0.38, 1.34, 1.24)
    # ammo shelf below
    box("Prop_AmmoRack", (3.2, 0.7, 0.34), (0, 0.45, 1.12), ms("wood_x", "wood", "wood_l"), r, bevel=0.015, tone=three)
    for i, k in enumerate(("olive", "olive_d", "yellow_d", "olive", "rust", "olive_d")):
        box("Deco_Ammo", (0.36, 0.2, 0.24), (-1.32 + i * 0.52, 0.9, 1.1), m(k), r, bevel=0.02)
        box("Deco_AmmoLatch", (0.06, 0.07, 0.02), (-1.32 + i * 0.52, 0.92, 0.97), m("steel_l"), r, bevel=0.0)
    _counter(r, 14, ("olive", "olive_d", -1.5, 0.35))
    rifle(r, -0.72, 1.17, -0.88, rot=(90, 8, 0), s=1.15, wood="wood_l", scope=True)
    pistol(r, -1.2, 1.16, -1.15, rot=(90, -20, 0), s=1.05)
    pistol(r, -0.1, 1.16, -1.12, rot=(90, 25, 0), s=1.05)
    for i in range(5):
        cyl("Deco_Shell", 0.022, 0.09, (-0.72 + i * 0.07, 1.165, -1.18), m("Gold"), r, verts=6)
    box("Deco_AmmoCase", (0.5, 0.26, 0.32), (0.78, 1.24, -0.92), ms("olive_d", "olive", "olive"), r, bevel=0.025, tone=three)
    box("Deco_CaseBand", (0.09, 0.27, 0.33), (0.78, 1.24, -0.92), m("yellow_d"), r, bevel=0.0)
    box("Deco_AmmoCase", (0.34, 0.2, 0.26), (1.3, 1.21, -0.98), ms("rust_d", "rust", "rust"), r, bevel=0.02, tone=three, rot_y=18)
    # target with holes on the counter front
    for i, (rad, k) in enumerate(((0.24, "cream"), (0.16, "red"), (0.08, "cream"))):
        cyl("Deco_Target", rad, 0.02, (1.15, 0.6, -1.35 - 0.008 * i), m(k), r, verts=12, rot=(90, 0, 0))
    for x, y in ((1.21, 0.66), (1.1, 0.52), (1.02, 0.63)):
        cyl("Deco_Hole", 0.018, 0.012, (x, y, -1.384), m("black"), r, verts=5, rot=(90, 0, 0))
    _price(r, 0.62)
    crate(r, -1.5, 0.1, 0.42, 0.6, 8, ("olive_d", "olive", "wood_x"), mark="yellow", h=0.42)
    crate(r, -1.52, 0.52, 0.42, 0.5, -10, ("olive_d", "olive", "wood_x"), h=0.36, mark="yellow")
    barrel(r, 1.6, 0.1, 0.4, 0.27, 0.75, "red", "red_d")
    _lanterns(r)

    # on the roof: a rifle cut from boards, two meters long
    g = _on_roof(r, 0.25, 0.62)
    box("Deco_RoofRack", (1.5, 0.08, 0.1), (0, 0.06, 0), m("steel_d"), g, bevel=0.0)
    rifle(g, -0.12, 0.42, -0.02, rot=(0, 0, 4), s=1.75, wood="wood_n", metal="black", scope=True, name="Deco_RoofGun")
    for sx in (-1, 1):
        box("Deco_RoofRack", (0.06, 0.34, 0.06), (sx * 0.42, 0.2, 0.05), m("steel_d"), g, bevel=0.0)

    def guns(g):
        rifle(g, 0.05, 0.02, -0.07, rot=(0, 0, 20), s=0.85, wood="cream", metal="cream")
        rifle(g, -0.05, 0.02, -0.09, rot=(0, 180, 20), s=0.85, wood="cream", metal="cream")
    sign(r, 0, 3.46, 1.58, 2.0, 0.55, "red", "red_d", icon=guns, name="Deco_RoofSign", frame="steel_d")
    for sx in (-1, 1):
        box("Deco_RoofSignPost", (0.07, 0.6, 0.07), (sx * 0.8, 3.12, 1.67), m("steel_d"), r, bevel=0.0)
    interact(r, 0, 0.1, -2.2)
    return r


def _shield(r, x, y, z, key, dark, s=1.0, boss="Gold", rot=0):
    g = grp("Shield", r, (x, y, z), rot=(0, 0, rot))
    prism("Deco_Shield", [(0.02, 0.3 * s), (0.05, 0.1 * s), (0.04, -0.16 * s), (0.0, -0.34 * s), (-0.03, -0.34 * s), (-0.03, 0.3 * s)], (0.05 * s, 0.24 * s, -0.34 * s, 0.0), (0, 0, 0), m(key), g, rot_y=180)
    box("Deco_ShieldBand", (0.09 * s, 0.5 * s, 0.02), (0, 0.02, -0.055), m(dark), g, bevel=0.0)
    box("Deco_ShieldBand", (0.42 * s, 0.09 * s, 0.02), (0, 0.1 * s, -0.057), m(dark), g, bevel=0.0)
    cyl("Deco_ShieldBoss", 0.07 * s, 0.05, (0, 0.1 * s, -0.07), m(boss), g, verts=8, rot=(90, 0, 0), r2=0.04 * s)


def armor_dealer():
    r = lp.empty("ArmorDealer")
    _frame(r, 23, lambda r: awning(r, -2.25, 2.25, 1.68, 3.06, -0.2, 2.72, ms("blue", "cream", "blue_d", "cream_d"), stripes=9))
    dummy(r, -1.42, 0.1, 1.0, "olive", "olive_d", 8, head="olive", plate="steel_l")
    dummy(r, -0.72, 0.1, 1.05, "blue_d", "black", -6, plate="steel")
    _shield(r, 0.25, 1.75, 1.28, "steel_l", "steel_d", 1.05)
    _shield(r, 0.92, 1.85, 1.28, "blue", "blue_d", 1.15, "Silver")
    _shield(r, 1.55, 1.72, 1.28, "rust_l", "rust_d", 1.0, "steel_l")
    # boot shelf
    box("Prop_BootShelf", (1.8, 0.62, 0.36), (0.95, 0.41, 1.12), ms("wood_x", "wood", "wood_l"), r, bevel=0.015, tone=three)
    for i in range(4):
        for k in (-1, 1):
            x = 0.24 + i * 0.44 + k * 0.075
            box("Deco_Boot", (0.11, 0.1, 0.26), (x, 0.79, 1.05), m(("leather", "black", "wood_d", "olive_d")[i]), r, bevel=0.02)
            box("Deco_BootShaft", (0.1, 0.18, 0.11), (x, 0.92, 1.13), m(("leather", "black", "wood_d", "olive_d")[i]), r, bevel=0.015)
    _counter(r, 24, ("blue", "blue_d", 0.35, 1.7))
    for i, (k, d) in enumerate((("olive", "olive_d"), ("yellow", "yellow_d"), ("steel_l", "steel"))):
        cyl("Deco_HelmetStand", 0.1, 0.1, (-1.4 + i * 0.52, 1.16, -0.9), m("wood_d"), r, verts=6, r2=0.07)
        helmet(r, -1.4 + i * 0.52, 1.2, -0.9, k, d, 1.1, yaw=10 * i)
    for i in range(4):
        box("Deco_Plate", (0.42, 0.045, 0.32), (0.72, 1.155 + i * 0.05, -0.92), m("steel_l" if i % 2 else "steel"), r, bevel=0.015, rot_y=i * 7 - 8)
    box("Deco_Gloves", (0.16, 0.05, 0.22), (1.25, 1.15, -0.85), m("leather"), r, bevel=0.02, rot_y=20)
    box("Deco_Gloves", (0.16, 0.05, 0.22), (1.42, 1.15, -1.02), m("leather"), r, bevel=0.02, rot_y=-12)
    _price(r, -0.9)
    _price(r, -0.25, 0.54, "yellow", 0.28)
    crate(r, -1.52, 0.1, 0.3, 0.55, 5, mark="blue")
    barrel(r, 1.62, 0.1, 0.42, 0.27, 0.72, "blue", "blue_d")
    # anvil-like fitting stump beside the counter end
    _lanterns(r)

    # on the roof: a big riveted shield
    g = _on_roof(r, 0.0, 0.62)
    prism("Deco_RoofShield", [(0.05, 0.72), (0.11, 0.42), (0.08, 0.12), (0.02, -0.02), (-0.05, -0.02), (-0.05, 0.72)], (0.1, 0.4, -0.02, 0.4), (0, 0.06, 0), m("Silver"), g, rot_y=180, bevel=0.02)
    box("Deco_RoofShieldBand", (0.15, 0.62, 0.03), (0, 0.42, -0.125), m("blue"), g, bevel=0.0)
    box("Deco_RoofShieldBand", (0.7, 0.15, 0.03), (0, 0.5, -0.13), m("blue"), g, bevel=0.0)
    cyl("Deco_RoofShieldBoss", 0.13, 0.08, (0, 0.5, -0.16), m("Gold"), g, verts=8, rot=(90, 0, 0), r2=0.07)

    def crest(g):
        _shield(g, 0, 0.02, -0.05, "cream", "blue_d", 0.85, "Gold")
        for sx in (-1, 1):
            for i, w in enumerate((0.34, 0.26)):
                box("Deco_Icon", (w, 0.055, 0.02), (sx * 0.6, 0.06 - i * 0.12, -0.055), m("cream"), g, bevel=0.0)
    sign(r, 0, 3.44, 1.58, 2.1, 0.5, "blue", "blue_d", icon=crest, name="Deco_RoofSign")
    for sx in (-1, 1):
        box("Deco_RoofSignPost", (0.07, 0.6, 0.07), (sx * 0.85, 3.12, 1.67), m("wood_d"), r, bevel=0.0)
    interact(r, 0, 0.1, -2.2)
    return r


def scrap_dealer():
    r = lp.empty("ScrapDealer")

    def roof(r):
        tin_roof("Deco_RoofTin", -2.2, 0.35, 1.7, 3.08, -0.2, 2.74, r, n=15, seed=2, patches=2)
        tin_roof("Deco_RoofTin", 0.25, 2.2, 1.7, 3.12, -0.12, 2.77, r, ms("green", "green_d", "tin_l", "rust"), n=12, seed=5, patches=1)
        box("Deco_RoofPatch", (0.8, 0.03, 0.6), (-0.9, 2.99, 0.8), m("rust_l"), r, bevel=0.0, rot=(-10.5, 7, 0))
        wheel(r, 1.45, 3.05, 0.95, 0.3, 0.16, rot=(-10, 0, 0), name="Deco_RoofTire")
        for x, z in ((-1.7, 1.2), (-0.1, 0.2)):
            box("Deco_RoofBrick", (0.22, 0.1, 0.12), (x, 2.93 + z * 0.09, z), m("brick"), r, bevel=0.01, rot_y=20)
    _frame(r, 33, roof, wall=ms("tin_d", "rust", "wood", "tin", "wood_d"))
    # things on the wall
    gear(r, -0.25, 1.85, 1.28, 0.3, 0.06, "rust", rot=(90, 0, 0), teeth=9)
    gear(r, 0.22, 1.55, 1.28, 0.2, 0.06, "steel_l", rot=(90, 0, 0))
    cyl("Deco_Hubcap", 0.22, 0.05, (0.75, 1.85, 1.3), m("Silver"), r, verts=10, rot=(90, 0, 0))
    cyl("Deco_Hubcap", 0.12, 0.07, (0.75, 1.85, 1.29), m("steel_d"), r, verts=8, rot=(90, 0, 0))
    box("Deco_Plate", (0.62, 0.2, 0.02), (1.4, 1.7, 1.3), m("yellow"), r, bevel=0.0, rot=(0, 0, -5))
    for i in range(4):
        box("Deco_PlateTxt", (0.08, 0.1, 0.012), (1.21 + i * 0.125, 1.716 - i * 0.011, 1.286), m("black"), r, bevel=0.0, rot=(0, 0, -5))
    # scrap heap back left
    rng = random.Random(4)
    box("Prop_Scrap", (1.1, 0.5, 0.75), (-1.32, 0.35, 0.92), m("rust_d"), r, bevel=0.08, rot_y=6)
    for i in range(15):
        k = rng.choice(("rust", "rust_l", "steel", "steel_l", "tin_d", "rust_d", "yellow_d", "blue_d"))
        s = (rng.uniform(0.16, 0.5), rng.uniform(0.05, 0.22), rng.uniform(0.14, 0.4))
        lay = i / 15
        box("Deco_Scrap", s, (-1.32 + rng.uniform(-0.5, 0.5) * (1 - lay * 0.6), 0.45 + lay * 0.62, 0.92 + rng.uniform(-0.35, 0.3) * (1 - lay * 0.5)), m(k), r, bevel=0.015,
            rot=(rng.uniform(-28, 28), rng.uniform(0, 90), rng.uniform(-28, 28)))
    cyl("Deco_Pipe", 0.05, 1.2, (-1.05, 0.95, 0.75), m("steel_l"), r, verts=7, rot=(0, 25, 62))
    cyl("Deco_Pipe", 0.035, 0.9, (-1.6, 1.05, 0.8), m("rust_l"), r, verts=6, rot=(20, 0, -20))
    # tires and engine on the right
    wheel(r, 1.5, 0.2, 0.95, 0.38, 0.2)
    wheel(r, 1.46, 0.4, 0.92, 0.36, 0.2)
    wheel(r, 1.52, 0.6, 0.96, 0.33, 0.19)
    barrel(r, 1.62, 0.1, 0.22, 0.25, 0.72, "rust", "rust_d", rust=False, open_="soot")
    for i, (dx, dz, a) in enumerate(((-0.06, 0.03, 12), (0.08, -0.04, -16), (0.0, 0.08, 4))):
        cyl("Deco_Rod", 0.02, 0.75, (1.62 + dx, 1.0, 0.22 + dz), m(("steel_l", "rust_l", "steel")[i]), r, verts=5, rot=(a * 0.6, 0, a))
    _counter(r, 34)
    # balance scale
    box("Deco_ScaleBase", (0.46, 0.06, 0.26), (-0.95, 1.14, -0.92), m("steel_d"), r, bevel=0.015)
    box("Deco_ScalePost", (0.05, 0.55, 0.05), (-0.95, 1.43, -0.92), m("steel"), r, bevel=0.0)
    box("Deco_ScaleBar", (0.86, 0.04, 0.04), (-0.95, 1.68, -0.92), m("Gold_d"), r, bevel=0.0, rot=(0, 0, 9))
    for sx in (-1, 1):
        y = 1.68 + sx * 0.065
        for dx in (-0.12, 0.12):
            seg("Deco_ScaleWire", (-0.95 + sx * 0.4, y, -0.92), (-0.95 + sx * 0.4 + dx, y - 0.32, -0.92), 0.012, 0.012, m("black"), r)
        cyl("Deco_ScalePan", 0.17, 0.035, (-0.95 + sx * 0.4, y - 0.34, -0.92), m("Gold"), r, verts=9)
    box("Deco_ScaleLoad", (0.15, 0.13, 0.13), (-1.35, 1.36, -0.92), m("rust"), r, bevel=0.02, rot_y=20)
    crate(r, 0.35, 1.11, -0.92, 0.5, -6, ("tin_d", "rust", "steel_d"), h=0.22)
    for i in range(7):
        k = ("steel_l", "rust_l", "Gold", "steel", "rust", "orange", "Silver")[i]
        if i % 2:
            gear(r, 0.2 + (i % 4) * 0.1, 1.36 + 0.02 * i, -1.04 + (i % 3) * 0.12, 0.09, 0.035, k, rot=(20 * i, 30, 14), teeth=6)
        else:
            box("Deco_Part", (0.13, 0.09, 0.1), (0.18 + (i // 2) * 0.12, 1.35, -0.88 - (i % 3) * 0.08), m(k), r, bevel=0.015, rot=(10, i * 25, 8))
    box("Deco_Battery", (0.28, 0.2, 0.18), (1.15, 1.21, -0.95), ms("black", "steel_d"), r, bevel=0.015, tone=top_light, rot_y=-12)
    for sx, k in ((-1, "red"), (1, "blue")):
        cyl("Deco_Pole", 0.022, 0.05, (1.15 + sx * 0.08, 1.33, -0.95), m(k), r, verts=6)
    _price(r, -0.3, 0.6, "yellow")
    wheel(r, 1.25, 0.52, -1.42, 0.3, 0.13, rot=(80, 0, 0), name="Deco_Tire")
    sack(r, -0.62, 0.1, 1.05, 0.42, 12, seed=8)
    _lanterns(r)

    def cog(g):
        gear(g, -0.75, 0, -0.07, 0.19, 0.03, "black", rot=(90, 0, 0), teeth=8)
        for i, w in enumerate((0.42, 0.26, 0.2)):
            box("Deco_Icon", (w, 0.1, 0.02), (-0.2 + (0, 0.42, 0.72)[i], 0, -0.055), m("black"), g, bevel=0.0)
    sign(r, -0.1, 3.44, 1.58, 2.1, 0.46, "yellow", "yellow_d", icon=cog, name="Deco_RoofSign", frame="rust_d")
    for sx in (-1, 1):
        box("Deco_RoofSignPost", (0.07, 0.6, 0.07), (-0.1 + sx * 0.85, 3.12, 1.67), m("rust_d"), r, bevel=0.0)
    interact(r, 0, 0.1, -2.2)
    return r


def _shirt(r, x, y, z, key, dark, s=1.0):
    """Shirt on a line, hanging from y."""
    box("Deco_Shirt", (0.36 * s, 0.46 * s, 0.03), (x, y - 0.25 * s, z), m(key), r, bevel=0.0, rot=(0, 0, 2))
    for sx in (-1, 1):
        box("Deco_ShirtArm", (0.17 * s, 0.15 * s, 0.028), (x + sx * 0.24 * s, y - 0.1 * s, z), m(key), r, bevel=0.0, rot=(0, 0, -sx * 28))
    box("Deco_ShirtHem", (0.36 * s, 0.05 * s, 0.034), (x, y - 0.46 * s, z), m(dark), r, bevel=0.0)
    box("Deco_Peg", (0.02, 0.07, 0.045), (x - 0.12, y, z), m("wood_l"), r, bevel=0.0)
    box("Deco_Peg", (0.02, 0.07, 0.045), (x + 0.12, y, z), m("wood_l"), r, bevel=0.0)


def tailor():
    r = lp.empty("TailorTent")

    def roof(r):
        awning(r, -2.25, 2.25, 1.68, 3.06, -0.2, 2.72, ms("purple", "cream", "purple_d", "cream_d"), stripes=9)
    _frame(r, 43, roof)
    # rug with border under the tailor
    box("Floor_Rug", (2.7, 0.02, 1.15), (0.1, 0.112, 0.2), m("purple_d"), r, bevel=0.0)
    box("Floor_Rug", (2.45, 0.02, 0.92), (0.1, 0.12, 0.2), m("sand_d"), r, bevel=0.0)
    for i in range(4):
        box("Floor_Rug", (0.26, 0.02, 0.26), (-0.8 + i * 0.6, 0.128, 0.2), m("purple" if i % 2 else "red_d"), r, bevel=0.0, rot_y=45)
    # curtains along the back wall, gathered in folds

    def fold(x0, x1, keys):
        n = 12
        sheet("Deco_Drape", lambda u, v: (x0 + (x1 - x0) * (0.5 + (u - 0.5) * (1 - 0.35 * math.sin(math.pi * v) * (v > 0.05))), 2.38 - 2.1 * v, 1.24 + 0.04 * math.cos(u * n * math.pi)), n, 4, ms(*keys), r, tone=lambda i, j: i % 2, t=0.0)
    fold(-1.85, -0.95, ("purple", "purple_d"))
    fold(1.1, 1.85, ("purple", "purple_d"))
    box("Deco_Rod", (3.8, 0.05, 0.05), (0, 2.4, 1.24), m("Gold_d"), r, bevel=0.0)
    # shelves with cloth bales between the curtains
    box("Prop_BaleShelf", (1.5, 1.95, 0.05), (0.05, 1.08, 1.27), m("wood_x"), r, bevel=0.0)
    keys = ("red", "yellow", "blue", "green", "cream", "orange", "blue_l", "purple", "red_d")
    for row in range(3):
        box("Deco_ShelfBoard", (1.55, 0.045, 0.4), (0.05, 0.4 + row * 0.58, 1.08), m("wood_l"), r, bevel=0.0)
        for i in range(4):
            k = keys[(row * 4 + i * 2) % len(keys)]
            cyl("Deco_Bale", 0.115, 0.4, (-0.5 + i * 0.37, 0.54 + row * 0.58, 1.05), m(k), r, verts=8, rot=(90, 0, 0))
            cyl("Deco_BaleCore", 0.035, 0.42, (-0.5 + i * 0.37, 0.54 + row * 0.58, 1.05), m("paper"), r, verts=6, rot=(90, 0, 0))
    dummy(r, -1.35, 0.1, 0.75, "red", "red_d", 14)
    dummy(r, 1.5, 0.1, 0.72, "green", "green_d", -14, head="canvas")
    # mirror
    # sewing table where the counter stands
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_TableLeg", (0.08, 0.8, 0.08), (0.0 + sx * 1.12, 0.5, -0.8 + sz * 0.28), m("wood_d"), r, bevel=0.012)
    box("Prop_Table", (2.5, 0.07, 0.8), (0, 0.92, -0.8), ms("wood_d", "wood_l"), r, bevel=0.015, tone=top_light)
    box("Deco_TableApron", (2.3, 0.1, 0.62), (0, 0.84, -0.8), m("wood"), r, bevel=0.0)
    # sewing machine with treadle wheel
    box("Deco_SewBase", (0.5, 0.05, 0.24), (-0.65, 0.98, -0.82), m("wood_d"), r, bevel=0.01)
    box("Deco_SewPost", (0.1, 0.26, 0.12), (-0.46, 1.13, -0.82), m("black"), r, bevel=0.02)
    box("Deco_SewArm", (0.4, 0.1, 0.1), (-0.62, 1.27, -0.82), m("black"), r, bevel=0.025)
    box("Deco_SewHead", (0.09, 0.2, 0.1), (-0.8, 1.2, -0.82), m("black"), r, bevel=0.015)
    box("Deco_SewTrim", (0.3, 0.025, 0.105), (-0.62, 1.27, -0.82), m("Gold"), r, bevel=0.0)
    cyl("Deco_SewWheel", 0.1, 0.035, (-0.39, 1.22, -0.82), m("Gold_d"), r, verts=10, rot=(0, 0, 90))
    sheet("Deco_SewCloth", lambda u, v: (-1.15 + 0.62 * u, 1.012 - (0.32 * max(0, v - 0.55) / 0.45), -0.75 - 0.5 * v), 4, 4, ms("yellow", "yellow_d"), r, tone=lambda i, j: j == 3, t=0.0)
    for i, k in enumerate(("red", "blue", "yellow", "green")):
        cyl("Deco_Spool", 0.04, 0.09, (0.08 + i * 0.11, 1.0, -0.62), m(k), r, verts=7)
        cyl("Deco_SpoolCap", 0.046, 0.016, (0.08 + i * 0.11, 1.05, -0.62), m("wood_l"), r, verts=7)
    for sx in (-1, 1):
        box("Deco_Scissors", (0.24, 0.015, 0.035), (0.3, 0.965, -0.98), m("Silver"), r, bevel=0.0, rot_y=sx * 14)
    for i, k in enumerate(("blue", "cream", "red")):
        box("Deco_Folded", (0.4, 0.07, 0.3), (0.85, 0.99 + i * 0.07, -0.8), m(k), r, bevel=0.02, rot_y=i * 5 - 4)
    # clothes line along the front
    for sx in (-1, 1):
        box("Prop_Pole", (0.08, 1.75, 0.08), (sx * 1.88, 0.95, -1.36), ms("wood_x", "wood_d"), r, bevel=0.012, tone=top_light)
        box("Deco_PoleArm", (0.3, 0.06, 0.06), (sx * 1.8, 1.8, -1.36), m("wood_d"), r, bevel=0.0)
    ys = [1.8, 1.72, 1.68, 1.72, 1.8]
    for i in range(4):
        seg("Deco_Line", (-1.85 + i * 0.925, ys[i], -1.36), (-0.925 + i * 0.925, ys[i + 1], -1.36), 0.018, 0.018, m("black"), r)
    _shirt(r, -1.45, 1.76, -1.36, "red", "red_d")
    _shirt(r, 1.42, 1.76, -1.36, "blue", "blue_d")
    box("Deco_Trousers", (0.3, 0.2, 0.03), (1.0 - 0.13, 1.6, -1.36), m("olive"), r, bevel=0.0)
    for sx in (-1, 1):
        box("Deco_Trousers", (0.13, 0.36, 0.028), (0.87 + sx * 0.083, 1.34, -1.36), m("olive"), r, bevel=0.0, rot=(0, 0, sx * 3))
    crate(r, -1.62, 0.1, 0.05, 0.5, 6, h=0.4)
    for i, k in enumerate(("red", "blue_l", "yellow")):
        cyl("Deco_Bolt", 0.07, 0.62, (-1.7 + i * 0.13, 0.68, 0.05 + (i % 2) * 0.1), m(k), r, verts=7, rot=(6 - i * 5, 0, 7 - i * 8))
    _lanterns(r, (-1.3, 1.3))

    # on the roof: a giant spool of thread with a needle
    g = _on_roof(r, 1.0, 0.7)
    for y in (0.05, 0.62):
        cyl("Deco_RoofSpool", 0.31, 0.08, (0, y, 0), ms("wood_d", "wood_n"), g, verts=10, bevel=0.015, tone=top_light)
    cyl("Deco_RoofThread", 0.24, 0.5, (0, 0.34, 0), m("red"), g, verts=10)
    for y in (0.2, 0.34, 0.48):
        cyl("Deco_RoofThreadLine", 0.25, 0.03, (0, y, 0), m("red_d"), g, verts=10)
    box("Deco_RoofNeedle", (0.035, 1.0, 0.035), (-0.42, 0.42, -0.02), m("Silver"), g, bevel=0.0, rot=(0, 0, -34))

    def needle(g):
        seg("Deco_Icon", (-0.9, -0.12, -0.06), (-0.5, 0.13, -0.06), 0.03, 0.02, m("cream"), g)
        pts = [(-0.5, 0.13), (-0.25, 0.0), (0.0, 0.1), (0.25, -0.05), (0.5, 0.08), (0.8, -0.03)]
        for a, b in zip(pts, pts[1:]):
            seg("Deco_Icon", (a[0], a[1], -0.06), (b[0], b[1], -0.06), 0.025, 0.02, m("yellow"), g)
    sign(r, 0, 3.44, 1.58, 2.2, 0.46, "purple", "purple_d", icon=needle, name="Deco_RoofSign")
    for sx in (-1, 1):
        box("Deco_RoofSignPost", (0.07, 0.6, 0.07), (sx * 0.9, 3.12, 1.67), m("wood_d"), r, bevel=0.0)
    interact(r, 0, 0.08, -2.0)
    return r


MODELS = {
    "stall": ("Hub", stall, "bld_trader_post"), "dealer_weapon": ("Hub", weapon_dealer, "bld_weapon_dealer"),
    "dealer_armor": ("Hub", armor_dealer, "bld_armor_dealer"), "dealer_scrap": ("Hub", scrap_dealer, "bld_scrap_dealer"),
    "tailor": ("Hub", tailor, "bld_tailor_tent"),
}
