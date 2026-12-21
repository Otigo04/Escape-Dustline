"""The ten decorations of the build shop. The camp and the raids share four of them: the destructible props
(Editor/DestructiblesBuilder.cs) point at the materials Mat_Red/Mat_MetalDark (barrel), Mat_Wood/Mat_WoodDark (crate,
fence) and Mat_Sand (sandbags) by name, so those keep name and color here.
"""
from camp.common import *  # noqa: F401,F403
from camp.common import m, ms
import props


def _p(key):
    props.palette()
    return props.P[key]


def crate_():
    r = lp.empty("crate")
    wood, dark = _p("wood"), _p("wood_d")
    s = 0.84
    box("Prop_Box", (s - 0.05, s - 0.05, s - 0.05), (0, s / 2, 0), dark, r, bevel=0.0)
    e = s / 2 - 0.045
    for i in range(4):
        w = (s - 0.06) / 4
        u = -s / 2 + 0.03 + (i + 0.5) * w
        for q in (-1, 1):
            box("Deco_Plank", (s - 0.1, w - 0.018, 0.035), (0, 0.03 + (i + 0.5) * w, q * (s / 2 - 0.02)), wood if i % 2 else m("wood_l"), r, bevel=0.006)
            box("Deco_Plank", (0.035, w - 0.018, s - 0.1), (q * (s / 2 - 0.02), 0.03 + (i + 0.5) * w, 0), m("wood_l") if i % 3 == 0 else wood, r, bevel=0.006)
        box("Deco_Lid", (w - 0.016, 0.035, s - 0.02), (u, s - 0.015, 0), (wood, m("wood_l"), wood, m("wood_g"))[i], r, bevel=0.006)
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_Edge", (0.09, s, 0.09), (sx * e, s / 2, sz * e), dark, r, bevel=0.012)
    for q in (-1, 1):
        box("Deco_Brace", (0.98, 0.08, 0.03), (0, s / 2, q * (s / 2 + 0.008)), dark, r, bevel=0.0, rot=(0, 0, 38 * q))
        box("Deco_Brace", (0.03, 0.08, 0.98), (q * (s / 2 + 0.008), s / 2, 0), dark, r, bevel=0.0, rot=(38, 0, 0))
        box("Deco_LidBar", (s, 0.04, 0.09), (0, s + 0.012, q * 0.24), dark, r, bevel=0.008)
    box("Deco_Stamp", (0.2, 0.16, 0.012), (-0.18, 0.24, -(s / 2 + 0.012)), m("red"), r, bevel=0.0, rot=(0, 0, 5))
    return r


def barrel_():
    r = lp.empty("barrel")
    red, dark = _p("red"), _p("metal_d")
    h, rad = 0.95, 0.38
    cyl("Prop_Barrel", rad, h - 0.04, (0, h / 2, 0), red, r, verts=14, bevel=0.035)
    for y in (0.05, 0.33, 0.62, h - 0.05):
        cyl("Deco_Ring", rad + 0.022, 0.055, (0, y, 0), dark, r, verts=14, bevel=0.008)
    cyl("Deco_Lid", rad - 0.05, 0.02, (0, h - 0.015, 0), m("rust_d"), r, verts=14)
    cyl("Deco_Bung", 0.055, 0.05, (0.17, h + 0.01, 0.08), m("steel_l"), r, verts=7)
    cyl("Deco_Bung", 0.035, 0.04, (-0.18, h + 0.005, -0.08), m("steel_l"), r, verts=6)
    # warning label toward the camera, rust running down
    for yaw in (45,):
        g = grp("Label", r, (0, 0.475, 0), rot_y=yaw)
        box("Deco_Label", (0.3, 0.24, 0.04), (0, 0, -rad + 0.004), m("yellow"), g, bevel=0.0)
        prism("Deco_LabelMark", [(0.012, 0.085), (0.012, -0.075), (-0.012, -0.075), (-0.012, 0.085)], (0.1, 0.012, -0.075, 0.085), (0, 0, -rad - 0.022), m("black"), g)
    for a, y, w, hh in ((100, 0.17, 0.16, 0.18), (10, 0.78, 0.13, 0.2), (-60, 0.2, 0.2, 0.12)):
        g = grp("Rust", r, (0, y, 0), rot_y=a)
        box("Deco_Rust", (w, hh, 0.03), (0, 0, -rad + 0.004), m("rust"), g, bevel=0.0)
    return r


def fence_():
    """2 m of plank fence along z, post on both ends, one board broken off."""
    r = lp.empty("fence")
    wood, dark = _p("wood"), _p("wood_d")
    for z in (-0.92, 0.92):
        box("Prop_Post", (0.13, 1.08, 0.13), (0.0, 0.54, z), dark, r, bevel=0.015)
        cyl("Deco_PostTop", 0.095, 0.08, (0.0, 1.11, z), dark, r, verts=4, r2=0.015, rot_y=45)
    for y in (0.32, 0.78):
        box("Prop_Rail", (0.055, 0.1, 1.98), (0.03, y, 0), dark, r, bevel=0.01)
    rng = random.Random(12)
    for i in range(8):
        z = -0.79 + i * 0.226
        h = (0.95, 1.0, 0.9, 0.98, 0.52, 0.96, 1.02, 0.93)[i]
        k = (wood, m("wood_l"), wood, m("wood_g"))[(i * 3) % 4]
        o = prism("Prop_Board", [(0.095, 0.0), (0.095, h - 0.07), (0.0, h), (-0.095, h - 0.07 - (0.12 if i == 4 else 0)), (-0.095, 0.0)], 0.018,
                  (-0.015, 0.05, z), k, r, rot=(rng.uniform(-2, 2), 0, 0))
        del o
        for y in (0.33, 0.79):
            if y < h:
                box("Deco_Nail", (0.02, 0.03, 0.03), (-0.036, y, z), m("steel_l"), r, bevel=0.0)
    weeds(r, [(0.0, -0.8), (0.0, 0.35)], seed=4, h=0.13)
    return r


def lamp_():
    r = lp.empty("lamp")
    box("Deco_Base", (0.33, 0.14, 0.33), (0, 0.07, 0), ms("stone_d", "stone", "stone_l"), r, bevel=0.03, tone=three)
    box("Prop_Pole", (0.12, 2.75, 0.12), (0, 1.4, 0), ms("wood_x", "wood_d"), r, bevel=0.02, tone=top_light)
    for y in (0.3, 2.35):
        box("Deco_Band", (0.15, 0.06, 0.15), (0, y, 0), m("steel_d"), r, bevel=0.0)
    box("Deco_Arm", (0.52, 0.08, 0.08), (-0.2, 2.66, 0), m("wood_d"), r, bevel=0.012)
    seg("Deco_Strut", (-0.03, 2.28, 0), (-0.34, 2.63, 0), 0.055, 0.055, m("wood_d"), r)
    box("Deco_Hook", (0.02, 0.12, 0.02), (-0.42, 2.57, 0), m("black"), r, bevel=0.0)
    g = grp("Lantern", r, (-0.42, 2.06, 0))
    cyl("Deco_Lamp", 0.16, 0.05, (0, 0.03, 0), m("steel_d"), g, verts=6)
    cyl("Deco_Lamp", 0.115, 0.3, (0, 0.2, 0), m("Glow"), g, verts=6, r2=0.135)
    for i in range(6):
        a = i * math.pi / 3
        box("Deco_Lamp", (0.02, 0.31, 0.02), (math.cos(a) * 0.135, 0.2, math.sin(a) * 0.135), m("steel_d"), g, bevel=0.0)
    cyl("Deco_Lamp", 0.178, 0.13, (0, 0.41, 0), ms("rust_d", "rust"), g, verts=6, r2=0.04, tone=lambda f: f.index % 2)
    # cable reel and a notice on the pole
    box("Deco_Notice", (0.2, 0.26, 0.015), (0.0, 1.45, -0.07), m("paper"), r, bevel=0.0, rot=(0, 0, 4))
    box("Deco_Notice", (0.12, 0.03, 0.017), (0.0, 1.5, -0.075), m("red"), r, bevel=0.0, rot=(0, 0, 4))
    weeds(r, [(0.09, -0.08)], seed=2, h=0.1)
    return r


def tent_():
    r = lp.empty("tent")
    box("Floor", (1.88, 0.05, 1.88), (0, 0.025, 0), m("canvas_d"), r, bevel=0.0)
    a, h = 0.93, 1.58

    def side(s):
        return lambda u, v: (s * a * v, 0.05 + (h - 0.03) * (1 - v) - 0.07 * math.sin(math.pi * v), -0.86 + 1.76 * u)
    for s in (-1, 1):
        sheet("Prop_Canvas", side(s), 4, 3, ms("blue", "blue_d", "canvas"), r, tone=lambda i, j, s=s: 2 if (i, j) == ((1, 1) if s < 0 else (2, 1)) else (1 if i % 2 else 0), t=0.03)
    prism("Prop_Back", [(0.012, 0.0), (0.012, h - 0.05), (-0.012, h - 0.05), (-0.012, 0.0)], (a - 0.02, 0.02, 0.0, h - 0.05), (0, 0.05, 0.84), m("blue_d"), r)
    prism("Deco_Inside", [(0.012, 0.0), (0.012, h - 0.22), (-0.012, h - 0.22), (-0.012, 0.0)], (a - 0.12, 0.02, 0.0, h - 0.22), (0, 0.05, -0.2), m("black"), r)
    for s in (-1, 1):  # open flaps
        sheet("Deco_Flap", lambda u, v, s=s: (s * (0.1 + 0.8 * v + 0.12 * u * (1 - v)), 0.05 + (h - 0.12) * (1 - v), -0.87 - 0.16 * u), 2, 3, ms("canvas", "canvas_d"), r, tone=lambda i, j: j % 2, t=0.0)
        seg("Deco_Rope", (s * 0.5, 0.85, -0.86), (s * 0.86, 0.04, -0.93), 0.018, 0.018, m("canvas_l"), r)
        box("Deco_Peg", (0.05, 0.14, 0.05), (s * 0.87, 0.06, -0.91), m("wood_l"), r, bevel=0.0)
    seg("Deco_Ridge", (0, h + 0.05, -0.93), (0, h + 0.05, 0.93), 0.06, 0.06, m("wood_d"), r)
    box("Prop_Pole", (0.06, h + 0.05, 0.06), (0, (h + 0.05) / 2, -0.85), m("wood_d"), r, bevel=0.0)
    box("Deco_Mat", (0.62, 0.09, 0.62), (0.22, 0.1, -0.5), ms("red_d", "red"), r, bevel=0.03, tone=top_light)
    box("Deco_Pillow", (0.34, 0.1, 0.2), (0.22, 0.18, -0.4), m("cream"), r, bevel=0.035)
    lantern(r, -0.5, 0.05, -0.68, 0.95)
    return r


def banner_():
    r = lp.empty("banner")
    cyl("Deco_Base", 0.23, 0.13, (0, 0.065, 0), ms("stone_d", "stone", "stone_l"), r, verts=8, bevel=0.025, tone=three)
    for i in range(3):
        a = i * 2.1 + 0.4
        blob("Deco_Stone", (0.11, 0.09, 0.1), (math.cos(a) * 0.12, 0.13, math.sin(a) * 0.12), ms("stone_d", "stone", "stone_l"), r, seed=i, subdiv=1, squash_below=-0.03)
    cyl("Prop_Pole", 0.05, 3.0, (0, 1.5, 0), ms("wood_x", "wood_d"), r, verts=7, r2=0.038, tone=lambda f: f.index % 2)
    for y in (0.6, 1.62, 2.94):
        cyl("Deco_Ring", 0.062, 0.05, (0, y, 0), m("Gold_d"), r, verts=7)
    blob("Deco_Top", (0.085, 0.1, 0.085), (0, 3.07, 0), ms("Gold_d", "Gold", "Gold"), r, subdiv=1, jit=0.0)
    box("Deco_Yard", (0.85, 0.05, 0.05), (-0.36, 2.87, 0), m("wood_d"), r, bevel=0.0)

    def cloth(u, v):
        cut = 0.2 * abs(2 * u - 1) if v > 0.99 else 0.0
        return (-0.05 - 0.72 * u, 2.84 - 1.35 * v + (0.2 - cut if v > 0.99 else 0) * 1.0, 0.05 * math.sin(v * 5 + u * 2) * v)
    sheet("Deco_Flag", cloth, 6, 5, ms("red", "red_d", "Gold"), r, tone=lambda i, j: 2 if i in (0, 5) else (1 if j % 2 else 0), t=0.0)
    for z in (-1, 1):  # emblem on both sides: a compass star
        for a in (0, 45, 90, 135):
            box("Deco_Emblem", (0.42 if a % 90 == 0 else 0.26, 0.07, 0.02), (-0.41, 2.3, 0.055 * z + 0.02), m("cream"), r, bevel=0.0, rot=(0, 0, a))
        cyl("Deco_EmblemDot", 0.07, 0.03, (-0.41, 2.3, 0.066 * z + 0.02), m("Gold"), r, verts=8, rot=(90, 0, 0))
    return r


def bench_():
    r = lp.empty("bench")
    for sx in (-1, 1):
        cyl("Prop_Leg", 0.17, 0.44, (sx * 0.66, 0.22, 0), ms("wood_x", "wood_d", "wood_n"), r, verts=8, bevel=0.015, tone=three)
        box("Deco_BackPost", (0.08, 0.62, 0.08), (sx * 0.74, 0.72, 0.22), m("wood_d"), r, bevel=0.01, rot=(8, 0, 0))
    for i, k in enumerate(("wood_l", "wood_n", "wood_l")):
        box("Prop_Seat" if i == 1 else "Deco_Seat", (1.88 - 0.05 * (i % 2), 0.07, 0.155), (0.01 * i, 0.475, -0.165 + i * 0.165), m(k), r, bevel=0.012)
    for i in range(2):
        box("Deco_Back", (1.86, 0.15, 0.04), (0, 0.72 + i * 0.2, 0.2 + i * 0.03), m("wood" if i else "wood_l"), r, bevel=0.01, rot=(8, 0, 1.2 * (i * 2 - 1)))
    # a blanket over one end, a mug
    sheet("Deco_Blanket", lambda u, v: (-0.86 + 0.46 * u, (0.53 if v < 0.72 else 0.53 - (v - 0.72) * 1.05), 0.12 - 0.42 * min(v, 0.95)), 4, 4, ms("red", "cream", "red_d"), r, tone=lambda i, j: (0, 1, 2, 1)[i], t=0.0)
    cyl("Deco_Mug", 0.045, 0.09, (0.5, 0.56, -0.05), m("blue_l"), r, verts=7)
    weeds(r, [(-0.84, 0.2), (0.85, -0.1)], seed=8, h=0.17)
    return r


def campfire_():
    """1 cell: ring of stones, logs, embers, kettle on a tripod. The runtime adds flames, smoke and light."""
    r = lp.empty("campfire")
    cyl("Deco_Ash", 0.37, 0.035, (0, 0.017, 0), m("soot"), r, verts=11)
    rng = random.Random(5)
    for i in range(10):
        a = 2 * math.pi * i / 10
        s = rng.uniform(0.09, 0.125)
        blob("Deco_Stone", (s * 1.15, s * 0.95, s), (math.cos(a) * 0.41, s * 0.62, math.sin(a) * 0.44), ms("stone_d", "stone", "stone_l"), r, seed=i, subdiv=1, squash_below=-s * 0.4)
    for i in range(5):
        a = i * 72 + 12
        g = grp("Log", r, (0, 0.12, 0), rot=(0, a, 0))
        cyl("Prop_Log" if i < 2 else "Deco_Log", 0.052, 0.36, (0.14, 0.05, 0), ms("wood_x", "wood", "soot"), g, verts=6, rot=(0, 0, 62), tone=lambda f: f.index % 2)
    cyl("Deco_Embers", 0.19, 0.05, (0, 0.05, 0), m("Glow_hot"), r, verts=8)
    for i, (x, z, h, k) in enumerate(((0.0, 0.0, 0.42, "Glow"), (-0.08, -0.05, 0.3, "Glow_hot"), (0.09, -0.03, 0.27, "Glow_hot"), (0.02, 0.09, 0.24, "Glow_hot"))):
        cyl("Deco_Flame", 0.075, h, (x, 0.08 + h / 2, z), m(k), r, verts=5, r2=0.0, rot=(rng.uniform(-9, 9), i * 20, rng.uniform(-9, 9)))
    for i in range(3):
        a = i * 2 * math.pi / 3 + 0.5
        seg("Deco_Tripod", (math.cos(a) * 0.43, 0.02, math.sin(a) * 0.43), (0, 1.02, 0), 0.03, 0.03, m("steel_d"), r)
    box("Deco_KettleWire", (0.015, 0.26, 0.015), (0, 0.9, 0), m("black"), r, bevel=0.0)
    loft("Deco_Kettle", [(0.0, 0.09, 0, 0), (0.05, 0.125, 0, 0), (0.12, 0.115, 0, 0), (0.17, 0.06, 0, 0)], (0, 0.6, 0), ms("steel_d", "steel"), r, sides=8, tone=lambda f: f.index % 2)
    return r


def _bag(r, x, y, z, yaw, k, sand, w=0.62):
    mats = (sand, m("sand_l"), m("sand_d"))
    g = grp("Bag", r, (x, y, z), rot=(0, yaw, 0))
    box("Prop_Bag", (w, 0.24, 0.36), (0, 0.12, 0), mats[k] if k else sand, g, bevel=0.075)
    box("Deco_BagSeam", (0.035, 0.1, 0.27), (w / 2 - 0.015, 0.13, 0), m("sand_d"), g, bevel=0.0)


def sandbags_():
    r = lp.empty("sandbags")
    sand = lp.mat("Mat_Sand", "#C5AF82")
    for i, (x, a, k) in enumerate(((-0.65, 4, 0), (0.0, -3, 1), (0.65, 3, 0))):
        _bag(r, x, 0.0, 0.01 * i, a, k, sand)
    for x, a, k in ((-0.33, -4, 2), (0.34, 5, 0)):
        _bag(r, x, 0.215, 0.0, a, k, sand)
    # one bag has a tear and leaks
    patch("Deco_Leak", 0.1, (0.72, 0.0, -0.14), m("sand_l"), r, n=7, seed=2, h=0.025)
    box("Deco_Tear", (0.11, 0.05, 0.012), (0.62, 0.1, -0.185), m("sand_d"), r, bevel=0.0, rot=(0, 0, 20))
    return r


def tree_():
    """A young tree in half a barrel."""
    from kit2 import plants
    r = lp.empty("tree")
    cyl("Prop_Pot", 0.31, 0.42, (0, 0.21, 0), ms("wood_d", "wood", "wood_l"), r, verts=10, r2=0.39, bevel=0.015, tone=lambda f: 2 if f.normal.y > 0.7 else f.index % 2)
    for y, rad in ((0.1, 0.345), (0.32, 0.385)):
        cyl("Deco_Hoop", rad, 0.045, (0, y, 0), m("steel_d"), r, verts=10)
    cyl("Deco_Soil", 0.33, 0.04, (0, 0.415, 0), m("earth_d"), r, verts=10)
    loft("Prop_Trunk", [(0.0, 0.085, 0, 0), (0.45, 0.06, 0.03, 0.01), (0.9, 0.05, -0.01, 0.03), (1.35, 0.03, 0.02, 0.0)], (0, 0.4, 0), ms("wood_x", "wood_d"), r, sides=6, tone=lambda f: f.index % 2)
    seg("Deco_Branch", (0.0, 1.15, 0.0), (0.34, 1.5, -0.12), 0.04, 0.04, m("wood_d"), r)
    seg("Deco_Branch", (0.0, 1.25, 0.0), (-0.3, 1.6, 0.14), 0.04, 0.04, m("wood_d"), r)
    greens = plants.greens("leaf")
    clusters = (((0.02, 1.98, 0.02), (0.5, 0.42, 0.48)), ((0.34, 1.6, -0.14), (0.34, 0.28, 0.33)), ((-0.33, 1.68, 0.14), (0.36, 0.3, 0.34)), ((-0.05, 1.55, -0.28), (0.3, 0.24, 0.28)))
    for i, (c, rr) in enumerate(clusters):
        blob("Deco_Leaf", rr, c, greens, r, seed=20 + i, jit=0.13, subdiv=2)
    for i in range(6):
        a = i * 1.05
        blob("Deco_Fruit", (0.06, 0.065, 0.06), (math.cos(a) * 0.47, 1.62 + 0.2 * (i % 3), math.sin(a) * 0.42), m("red"), r, seed=i, subdiv=1, jit=0.0)
    for i in range(5):
        a = i * 1.26 + 0.3
        blob("Deco_Flower", (0.05, 0.04, 0.05), (math.cos(a) * 0.25, 0.47, math.sin(a) * 0.25), m(("yellow", "cream", "red")[i % 3]), r, seed=i, subdiv=1, jit=0.0)
    return r


MODELS = {
    "crate": ("Deco", crate_, "deco_crate"), "barrel": ("Deco", barrel_, "deco_barrel"), "fence": ("Deco", fence_, "deco_fence"),
    "lamp": ("Deco", lamp_, "deco_lamp"), "tent": ("Deco", tent_, "deco_tent"), "banner": ("Deco", banner_, "deco_banner"),
    "bench": ("Deco", bench_, "deco_bench"), "campfire": ("Deco", campfire_, "deco_campfire"), "sandbags": ("Deco", sandbags_, "deco_sandbags"),
    "tree": ("Deco", tree_, "deco_tree"),
}
