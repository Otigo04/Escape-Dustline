"""Signal Mountain: what people left lying around. The camp of the pilgrims, the pass road, the rooms of the houses."""
from signalkit.kit import *  # noqa: F401,F403
from signalkit.radio import light


def wheel(r, x, z, R=.48, w=.3):
    axle(c(r, R, w, (x, R, z), "tire rubber", 12, "x"))
    c(r, R * .55, w + .04, (x, R, z), "steel_l", 8, "x")


def sit(r, x, z, yaw, key="red", key_d="red_d"):
    """Theatre seat."""
    p = grp("set", r, (x, 0, z), rot_y=yaw)
    b(p, (.5, .1, .46), (0, .44, 0), key, bevel=0)
    b(p, (.5, .6, .09), (0, .76, .24), key, bevel=0, rot=(8, 0, 0))
    for e in (-1, 1):
        bx(p, (.05, .6, .44), (e * .285, .3, .04), key_d)


# ================================================================ pass road

@prop("Signal_Van_Tipped", (5.86, 2.25, 3.66), 1500, centre=False)
def van_tipped(r):
    """Outside broadcast van on its side, the dish on its roof lies in the road."""
    p = grp("set", r, (0, 1.12, -.1), rot=(0, 0, 0))
    b(p, (4.3, 2.2, 2.3), (-.7, 0, .1), "cream_d cream cream_l", bevel=.1)
    b(p, (1.6, 1.9, 1.5), (2.15, -.12, .5), "cream_d cream cream_l", bevel=.1)
    bx(p, (4.34, .02, .4), (-.7, 1.1, .5), "red")
    bx(p, (4.34, .02, .16), (-.7, 1.1, .02), "navy")
    bx(p, (.05, 1.4, .8), (2.96, -.1, .2), "glass_d")
    bx(p, (.9, .05, .7), (2.2, .84, .3), "glass")
    for x in (-2.0, 1.9):
        for y in (-.7, .62):
            c(p, .46, .32, (x, y, 1.32), "tire rubber", 12, "z")
            c(p, .26, .36, (x, y, 1.33), "steel_l", 8, "z")
    bx(p, (4.6, .3, .1), (-.4, 0, 1.26), "iron_d")
    q = grp("set", p, (-1.4, -.1, -1.35), rot=(-70, 25, 0))
    held(rev(q, [(0, 0), (.08, .45), (.36, .95), (.33, .99), (0, .4)], (0, 0, 0), "white cream_l white_d", 12))
    text(r, "RADIO HALDENMARK", (-.7, 2.235, -.55), (0, 1, 0), .17, "red_d", up=(0, 0, 1))
    for x, z in ((1.2, -1.5), (2.6, -1.3), (.4, -1.65)):
        held(b(r, (.34, .02, .24), (x, .02, z), "paper", bevel=0, rot_y=x * 40))
    col(r, "Van", (6.0, 2.2, 2.6), (0, 1.1, .1))


@prop("Signal_Truck", (2.52, 2.92, 7.3), 1700, centre=False)
def truck(r):
    """Transmitter lorry with a folded mast on its bed."""
    for x in (-1.05, 1.05):
        for z in (-2.4, 1.3, 2.4):
            wheel(r, x, z, .52, .36)
    b(r, (1.7, .3, 6.8), (0, .85, 0), "iron_d", bevel=0)
    b(r, (2.4, 1.0, 1.7), (0, 1.5, -2.5), "teal_d teal teal_l", bevel=.08)
    b(r, (2.3, .95, 1.4), (0, 2.45, -2.3), "teal_d teal teal_l", bevel=.1)
    bx(r, (2.0, .62, .05), (0, 2.48, -3.02), "glass_d")
    for e in (-1, 1):
        bx(r, (.05, .55, .8), (e * 1.16, 2.48, -2.3), "glass_d")
        c(r, .16, .08, (e * .85, 1.35, -3.38), "cream_l", 8, "z")
    b(r, (2.5, .3, .3), (0, .85, -3.4), ST, bevel=0)
    b(r, (2.5, .2, 4.8), (0, 1.12, 1.0), "wood_d wood wood_l", bevel=0)
    for e in (-1, 1):
        bx(r, (.08, .5, 4.8), (e * 1.22, 1.45, 1.0), "teal")
    b(r, (1.9, 1.3, 1.6), (0, 1.85, -.5), "steel_d steel steel_l", bevel=0)
    p = grp("set", r, (0, 1.75, 2.2), rot=(90, 0, 0))
    lattice(p, -1.9, 1.5, .8, .6, 3, .1, .06, ("red", "white", "red"))
    held(bx(r, (1.4, .5, .3), (0, 1.4, 2.6), "wood_d"))
    col(r, "Truck", (2.7, 2.6, 7), (0, 1.3, 0))


@prop("Signal_Barrier", (5.48, 1.3, 0.5), 300, centre=False)
def barrier(r):
    foot_(r, .5, .3, .5, (-2.2, 0, 0))
    b(r, (.34, 1.05, .34), (-2.2, .72, 0), "mustard_d mustard mustard_l", bevel=0)
    for i in range(6):
        c(r, .075, .82, (-2.0 + .4 + i * .8, 1.05, -.0), "red" if i % 2 == 0 else "white", 8, "x")
    s(r, (2.35, 0, 0), (2.35, 1.05, 0), .1, "steel")
    b(r, (.5, .4, .3), (-2.42, 1.1, 0), "iron_d iron iron_l", bevel=0)
    held(bx(r, (.7, .5, .04), (.4, .78, -.02), "white"))
    text(r, "STOP", (.4, .78, -.05), (0, 0, -1), .1, "red")
    col(r, "Barrier", (5, 1.1, .4), (0, .55, 0))


@prop("Signal_GuardRail", (4, 0.8, 0.22), 120)
def guard_rail(r):
    for x in (-1.6, 0, 1.6):
        s(r, (x, 0, .06), (x, .8, .06), .12, "steel_d")
    prism(r, [(-.1, .45), (-.04, .52), (-.1, .6), (-.04, .7), (-.1, .8), (.0, .8), (.03, .62), (.0, .45)], 2.0, (0, 0, 0), "steel_l")
    col(r, "Rail", (4, .85, .3), (0, .42, 0))


@prop("Signal_Fence", (4, 2.1, 0.15), 250)
def fence(r):
    """Snow fence of slats and wire."""
    for x in (-1.95, 0, 1.95):
        s(r, (x, 0, 0), (x, 2.1, 0), .1, "wood_d")
    for y in (.45, 1.1, 1.75):
        held(s(r, (-2, y, -.06), (2, y, -.06), .03, "steel"))
    g = random.Random(4)
    for i in range(15):
        if i in (6,):
            continue
        h = g.uniform(1.55, 1.85)
        held(bx(r, (.09, h, .03), (-1.84 + i * .263, .15 + h / 2, -.09), g.choice(("wood", "wood_l", "wood_m")), rot=(0, 0, g.uniform(-3, 3))))
    col(r, "Fence", (4, 2.0, .25), (0, 1.0, 0))


@prop("Signal_Signpost", (1.92, 2.8, 0.4), 260, centre=False)
def signpost(r):
    c(r, .08, 2.8, (0, 1.4, 0), "wood_d", 6)
    for i, (w, y, sg, t, k) in enumerate((("SUMMIT", 2.5, 1, 2, "red"), ("LAKE", 2.1, -1, -4, "teal"), ("VALLEY", 1.7, 1, -2, "mustard"))):
        p = grp("set", r, (sg * .34, y, -.09), rot=(0, 0, t))
        prismz(p, [(-.6 * sg, -.15), (.4 * sg, -.15), (.62 * sg, 0), (.4 * sg, .15), (-.6 * sg, .15)], -.03, .03, k)
        text(p, w, (-.08 * sg, 0, -.032), (0, 0, -1), .085, "cream_l")
    rock(r, (.1, 0, -.1), (.5, .25, .4), 601, 5)
    col(r, "Post", (.3, 2.6, .3), (0, 1.3, 0))


@prop("Signal_ConcreteBlock", (2.2, 1.35, 1.01), 120)
def concrete_block(r):
    """Cover. In front of the west dish these save from its beam."""
    b(r, (2.2, .5, 1.0), (0, .25, 0), CO, bevel=.05)
    prism(r, [(-.36, .5), (.36, .5), (.2, 1.35), (-.2, 1.35)], 1.02, (0, 0, 0), "concrete")
    for i in range(4):
        art(r, (-.75 + i * .5, .25, -.5), (0, 0, -1), [[(-.16, -.2), (.06, -.2), (.2, .2), (-.02, .2)]], "red" if i % 2 else "white")
    col(r, "Block", (2.2, 1.35, .8), (0, .67, 0))


@prop("Signal_ConcreteTall", (2.6, 2.79, 1.5), 200)
def concrete_tall(r):
    b(r, (2.6, .4, 1.5), (0, .2, 0), CO, bevel=.05)
    b(r, (2.1, 2.2, .9), (0, 1.5, 0), CO, bevel=.08)
    art(r, (0, 1.6, -.45), (0, 0, -1), [[(-.9, -.1), (.9, -.1), (.9, .18), (-.9, .18)]], "red")
    for e in (-1, 1):
        hoop(r, .14, .035, (e * .6, 2.62, 0), "rust", 8, 4, "z")
    col(r, "Block", (2.3, 2.6, 1.1), (0, 1.3, 0))


@prop("Signal_Sandbags", (2.66, 0.98, 0.69), 500)
def sandbags(r):
    g = random.Random(9)
    for j, n in enumerate((4, 3, 4)):
        for i in range(n):
            w = 2.6 / 4
            b(r, (w * 1.06, .34, .62 - j * .06), (-1.3 + w * (i + (.5 if n == 4 else 1.0)), .17 + j * .32, g.uniform(-.05, .05)), g.choice(("canvas", "canvas", "cream_d")), bevel=.07, rot_y=g.uniform(-5, 5))
    col(r, "Bags", (2.6, 1, .7), (0, .5, 0))


@prop("Signal_Crate", (1.14, 0.88, 0.85), 420)
def crate_(r):
    crate(r, (0, 0, 0), (1.1, .84, .85), 0, 3)
    col(r, "Crate", (1.1, .85, .85), (0, .42, 0))


@prop("Signal_CrateStack", (2.24, 1.6, 1.15), 1300, centre=False)
def crate_stack(r):
    crate(r, (-.5, 0, .1), (1.05, .8, 1.0), 4, 5)
    crate(r, (.62, 0, .0), (.95, .74, .9), -8, 6)
    crate(r, (-.1, .83, .06), (.95, .7, .85), 14, 7)
    col(r, "Crates", (2.1, 1.5, 1.2), (0, .75, .05))


# ================================================================ pilgrim camp

def tent(r, key, W=2.4, L=3.2, H=1.9, seed=1):
    n = 6
    f = []
    for e in (-1, 1):
        for i in range(n):
            z0, z1 = -L / 2 + L * i / n, -L / 2 + L * (i + 1) / n
            sag = lambda z: .12 * math.sin(math.pi * (z + L / 2) / L)
            f.append(([(e * W / 2, .02, z0), (e * W / 2, .02, z1), (0, H - sag(z1), z1), (0, H - sag(z0), z0)], key if i % 2 else key + "_x", (e, .6, 0)))
    f.append(([(-W / 2, .02, L / 2 - .02), (W / 2, .02, L / 2 - .02), (0, H, L / 2 - .02)], key + "_x", (0, 0, 1)))
    f.append(([(-W / 2, .02, -L / 2 + .02), (-.3, .02, -L / 2 + .02), (0, H - .1, -L / 2 + .02)], key, (0, 0, -1)))
    f.append(([(W / 2, .02, -L / 2 + .02), (.75, .02, -L / 2 - .1), (.1, H - .1, -L / 2 + .02)], key + "_x", (0, 0, -1)))
    f.append(([(-.5, .03, -L / 2 + .1), (.95, .03, -L / 2 + .1), (.05, H - .2, -L / 2 + .1)], "black", (0, 0, -1)))
    return f


def colours(f, a, e):
    return [(p, a if k.endswith("_x") else k if k == "black" else e, n) for p, k, n in f]


@prop("Signal_Tent_A", (3.22, 2.1, 3.86), 260, centre=False)
def tent_a(r):
    held(skin(r, colours(tent(r, "t"), "cloth_b", "cloth_w")))
    for z in (-1.6, 1.6):
        s(r, (0, 0, z), (0, 2.1, z), .07, "wood_d")
        for e in (-1, 1):
            held(s(r, (0, 1.95, z), (e * 1.6, .02, z * 1.2), .02, "rope"))
    col(r, "Tent", (2.2, 1.6, 3.2), (0, .8, 0))


@prop("Signal_Tent_B", (3.22, 2.1, 3.86), 260, centre=False)
def tent_b(r):
    held(skin(r, colours(tent(r, "t"), "cloth_r", "cloth_g")))
    for z in (-1.6, 1.6):
        s(r, (0, 0, z), (0, 2.1, z), .07, "wood_d")
        for e in (-1, 1):
            held(s(r, (0, 1.95, z), (e * 1.6, .02, z * 1.2), .02, "rope"))
    col(r, "Tent", (2.2, 1.6, 3.2), (0, .8, 0))


def radio_(r, at, k=1.0, key="wood", yaw=0, lit=True):
    """Little receiver."""
    p = grp("set", r, at, rot_y=yaw)
    b(p, (.42 * k, .28 * k, .16 * k), (0, .14 * k, 0), f"{key}_d {key} {key}_l", bevel=0)
    held(c(p, .09 * k, .02, (-.1 * k, .14 * k, -.085 * k), "cream_d", 8, "z"))
    held(bx(p, (.16 * k, .07 * k, .02), (.1 * k, .19 * k, -.085 * k), "glow_amber" if lit else "cream_l"))
    held(s(p, (.16 * k, .27 * k, 0), (.3 * k, .62 * k, 0), .014 * k, "steel_l"))
    return p


@prop("Signal_RadioShrine", (2.4, 2.2, 1.69), 1500, centre=False)
def radio_shrine(r):
    """Radios piled up like an altar, candles in front. They followed the voice."""
    for i, (w, h, d) in enumerate(((2.4, .45, 1.3), (1.8, .4, .95), (1.2, .35, .65))):
        b(r, (w, h, d), (0, sum((.45, .4, .35)[:i]) + h / 2, .25 + i * .15), "stone_d stone stone_l", bevel=0)
    for x, y, z, k, key, yaw in ((-.85, .45, -.12, 1.0, "wood", 8), (-.3, .45, -.18, .8, "red", -10), (.35, .45, -.15, 1.1, "teal", 6), (.9, .45, -.1, .8, "navy", -14), (-.5, .85, .1, 1.1, "teal", -6), (.15, .85, .08, .9, "wood", 12), (.62, .85, .1, .8, "red", 4), (0, 1.2, .5, 1.6, "wood", 0)):
        radio_(r, (x, y, z), k, key, yaw)
    g = group(r, "Light_Candles")
    for i in range(7):
        x = -1.1 + i * .37
        h = (.16, .24, .12, .2, .14, .26, .18)[i]
        held(c(r, .05, h, (x, h / 2, -.62 - .12 * (i % 2)), "wax", 6))
        held(rev(g, [(0, 0), (.03, .022), (.1, 0)], (x, h, -.62 - .12 * (i % 2)), "lamp", 5))
    col(r, "Shrine", (2.4, 1.6, 1.4), (0, .8, .25))


@prop("Signal_RadioLine", (6.3, 2.9, 0.5), 900, centre=False)
def radio_line(r):
    """Radios on a string between two poles, turning in the wind."""
    for e in (-1, 1):
        s(r, (e * 2.95, 0, 0), (e * 3.0, 2.9, 0), .12, "wood_d")
        rock(r, (e * 2.9, 0, 0), (.5, .25, .5), 610 + e, 5)
        col(r, "Pole", (.25, 2.6, .25), (e * 2.95, 1.3, 0))
    pt = lambda t: (-3 + 6 * t, 2.75 - 1.6 * t * (1 - t), 0)
    held(tube(r, [pt(i / 8) for i in range(9)], .022, "rope", 4))
    for i, (t, k, key) in enumerate(((.12, .8, "red"), (.27, 1.0, "wood"), (.42, .8, "teal"), (.58, 1.1, "navy"), (.74, .8, "wood"), (.88, .9, "teal"))):
        x, y, _ = pt(t)
        q = (.3, .55, .36, .7, .4, .5)[i]
        held(s(r, (x, y, 0), (x, y - q, 0), .018, "rope"))
        radio_(r, (x, y - q - .28 * k, 0), k, key, (i * 47) % 60 - 30, i % 2 == 0)
    for o in r.children_recursive:
        if o.type == 'MESH':
            o["held"] = True


@prop("Signal_Flags", (8.1, 3.5, 0.32), 420, centre=False)
def flags(r):
    for e in (-1, 1):
        s(r, (e * 4, 0, 0), (e * 4, 3.5, 0), .1, "wood_d")
    pt = lambda t: (-4 + 8 * t, 3.4 - 2.6 * t * (1 - t), 0)
    held(tube(r, [pt(i / 8) for i in range(9)], .02, "rope", 4))
    g = random.Random(2)
    for i in range(13):
        x, y, _ = pt((i + .7) / 14)
        q = g.uniform(-.18, .18)
        w = .42
        held(skin(r, [([(x - w / 2, y, 0), (x + w / 2, y, 0), (x + w / 2, y - .5, q), (x - w / 2, y - .5, q)], ("cloth_r", "cloth_w", "cloth_b", "cloth_g")[i % 4], (0, 0, n_)) for n_ in (-1, 1)]))


@prop("Signal_Campfire", (1.64, 0.67, 1.62), 450)
def campfire(r):
    for i in range(9):
        a = TAU * i / 9
        rock(r, (math.cos(a) * .66, 0, math.sin(a) * .66), (.36, .26, .32), 620 + i, 5)
    for i in range(4):
        a = TAU * i / 4 + .3
        log(r, (math.cos(a) * .55, .04, math.sin(a) * .55), (-math.cos(a) * .1, .42, -math.sin(a) * .1), .07, "wood_d wood_l", 6)
    g = group(r, "Light_Fire")
    for i, (x, z, h, R) in enumerate(((0, 0, .62, .2), (.16, .08, .4, .13), (-.12, .12, .44, .13), (.02, -.17, .36, .12))):
        rev(g, [(0, 0), (.02, R), (h * .4, R * .8), (h, 0)], (x, .05, z), "glow_amber", 5)


@prop("Signal_Bench", (2.2, 0.96, 0.61), 160)
def bench(r):
    for e in (-1, 1):
        b(r, (.16, .45, .5), (e * .85, .22, -.02), "stone_d stone stone_l", bevel=0)
        s(r, (e * .85, .4, .2), (e * .85, .95, .3), .08, "iron")
    for i in range(3):
        bx(r, (2.2, .06, .15), (0, .47, -.2 + i * .17), ("wood", "wood_l", "wood_m")[i])
    for i in range(2):
        bx(r, (2.2, .15, .05), (0, .68 + i * .19, .22 + i * .035), ("wood_l", "wood")[i])
    col(r, "Bench", (2.2, .8, .6), (0, .4, 0))


@prop("Signal_Lamp", (1.01, 4.26, 0.57), 260, centre=False)
def lamp_(r):
    """Street lamp of the village."""
    c(r, .16, .5, (0, .25, 0), "teal_d", 8)
    c(r, .07, 3.9, (0, 2.1, 0), "teal_d teal", 8)
    tube(r, [(0, 4.0, 0), (-.15, 4.22, 0), (-.5, 4.22, 0)], .04, "teal", 5)
    rev(r, [(-.02, .3), (.1, .22), (.24, .06)], (-.55, 4.0, 0), "teal_d teal", 10)
    g = group(r, "Light_Lamp")
    rev(g, [(-.16, 0), (-.14, .1), (.02, .17), (.021, 0)], (-.55, 4.0, 0), "lamp", 8)
    col(r, "Pole", (.3, 3.5, .3), (0, 1.75, 0))


@prop("Signal_Laundry", (4.29, 2.05, 0.4), 260, centre=False)
def laundry(r):
    for e in (-1, 1):
        s(r, (e * 2.1, 0, 0), (e * 2.1, 2.05, 0), .09, "wood")
        s(r, (e * 2.1, 1.95, -.2), (e * 2.1, 1.95, .2), .06, "wood_d")
    held(s(r, (-2.1, 1.98, 0), (2.1, 1.98, 0), .02, "rope"))
    x = -1.8
    for i, (w, h, k) in enumerate(((.8, 1.2, "cloth_w"), (.45, .6, "cloth_r"), (.5, .7, "cloth_b"), (.95, 1.25, "cloth_w"), (.4, .55, "cloth_g"))):
        q = (.1, -.08, .12, -.1, .08)[i]
        held(skin(r, [([(x, 1.97, 0), (x + w, 1.97, 0), (x + w, 1.97 - h, q), (x, 1.97 - h, q)], k, (0, 0, n_)) for n_ in (-1, 1)]))
        x += w + .1


@prop("Signal_WindTurbine", (2.69, 8.5, 1.6), 420, centre=False)
def wind_turbine(r):
    foot_(r, 1.2, .4, 1.2)
    c(r, .16, 6.6, (0, 3.6, 0), "white white_d", 8, r2=.1)
    b(r, (.34, .34, .9), (0, 6.95, .05), "red_d red red_l", bevel=0)
    prism(r, [(.45, 6.95), (1.0, 7.3), (1.0, 6.7)], .03, (0, 0, 0), "red")
    t = pivot(r, "Anim_Spin", (0, 6.95, -.5))
    axle(c(t, .14, .22, (0, 0, .02), "steel_d", 8, "z"))
    for i in range(3):
        a = TAU * i / 3 + math.pi / 2
        d, n_ = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a))
        mesh(t, [(d[0] * .1 + n_[0] * .1, d[1] * .1 + n_[1] * .1, -.03), (d[0] * .1 - n_[0] * .1, d[1] * .1 - n_[1] * .1, .05), (d[0] * 1.55, d[1] * 1.55, 0), (d[0] * .45 + n_[0] * .17, d[1] * .45 + n_[1] * .17, -.03), (d[0] * .3, d[1] * .3, .1)],
             [[0, 3, 2, 1], [0, 4, 3], [3, 4, 2], [2, 4, 1], [1, 4, 0]], "white white_d", [0, 1, 1, 1, 1])
    col(r, "Pole", (.9, 4, .9), (0, 2, 0))


# ================================================================ rooms

@prop("Signal_Piano", (1.53, 1.87, 3), 420, centre=False)
def piano(r):
    """Grand piano on the stage."""
    out = [(-.75, -.95), (.75, -.95), (.75, .3), (.55, .75), (.15, 1.0), (-.35, 1.15), (-.75, 1.1)]
    extr(r, out, .62, .98, "black", None)
    for x, z in ((-.6, -.7), (.6, -.7), (-.35, .85)):
        c(r, .07, .64, (x, .32, z), "iron_d", 6)
    b(r, (1.46, .07, .3), (0, .77, -1.06), "cream_l", bevel=0)
    for i in range(10):
        held(bx(r, (.05, .04, .16), (-.62 + i * .137, .82, -1.02), "black"))
    b(r, (1.5, .14, .4), (0, .68, -1.06), "iron_d", bevel=0)
    p = grp("set", r, (-.75, .98, 0), rot=(0, 0, 38))
    held(skin(p, [([(0, .03 * n_, -.6), (1.4, .03 * n_, -.6), (1.4, .03 * n_, .3), (1.2, .03 * n_, .75), (.8, .03 * n_, 1.0), (0, .03 * n_, 1.1)], "iron_d" if n_ > 0 else "copper_d", (0, n_, 0)) for n_ in (-1, 1)]))
    s(r, (.6, .95, -.2), (.35, 1.8, -.2), .04, "copper")
    b(r, (.8, .1, .4), (0, .5, -1.65), "red_d red red_l", bevel=0)
    for x in (-.32, .32):
        bx(r, (.06, .46, .3), (x, .23, -1.65), "iron_d")
    col(r, "Piano", (1.6, 1.0, 2.2), (0, .5, 0))


@prop("Signal_SeatRow", (3.12, 1.06, 0.63), 420)
def seat_row(r):
    for i in range(5):
        if i != 3:
            sit(r, -1.24 + i * .62, 0, 0)
    held(b(r, (.5, .1, .46), (.64, .09, -.02), "red", bevel=0, rot=(6, 14, 0)))
    bx(r, (3.1, .05, .1), (0, .04, .2), "iron_d")
    col(r, "Seats", (3.1, .9, .6), (0, .45, .05))


@prop("Signal_MicStand", (0.56, 1.81, 0.65), 180, centre=False)
def mic_stand(r):
    for i in range(3):
        a = TAU * i / 3
        s(r, (0, .12, 0), (math.cos(a) * .36, .02, math.sin(a) * .36), .04, "iron_d")
    c(r, .025, 1.5, (0, .8, 0), "steel_l", 6)
    rev(r, [(0, 0), (.01, .08), (.2, .1), (.28, .06), (.29, 0)], (0, 1.52, 0), "steel_l black", 8, tone=lambda j, i: 1 if j == 1 else 0)


@prop("Signal_Bed", (1.3, 1.1, 2.26), 200)
def bed(r):
    b(r, (1.2, .3, 2.1), (0, .3, 0), "wood_d wood wood_l", bevel=0)
    b(r, (1.1, .2, 2.0), (0, .5, 0), "white", bevel=.04)
    b(r, (1.18, .12, 1.3), (0, .6, -.36), "cloth_b", bevel=.04)
    b(r, (.8, .14, .4), (0, .64, .72), "cream_l", bevel=.04)
    bx(r, (1.3, 1.1, .1), (0, .55, 1.08), "wood_d")
    bx(r, (1.3, .7, .1), (0, .35, -1.08), "wood_d")
    col(r, "Bed", (1.3, .7, 2.3), (0, .35, 0))


@prop("Signal_Table", (2.19, 1.04, 1.97), 480, centre=False)
def table(r):
    """Table that was left in the middle of a meal."""
    b(r, (1.6, .08, .95), (0, .76, 0), "wood_d wood wood_l", bevel=0)
    for x in (-.68, .68):
        for z in (-.36, .36):
            bx(r, (.09, .74, .09), (x, .37, z), "wood_d")
    for x, z, k in ((-.4, -.2, "white"), (.35, .2, "white"), (.45, -.22, "cream")):
        held(c(r, .14, .03, (x, .815, z), k, 10))
    held(c(r, .06, .12, (0, .86, -.1), "red", 7))
    held(c(r, .07, .24, (-.1, .92, .24), "teal", 7))
    for x, z, a in ((-.4, -.75, 180), (.45, .75, 5), (1.15, -.1, -80)):
        p = grp("set", r, (x, 0, z), rot_y=a)
        b(p, (.42, .06, .42), (0, .45, 0), "wood", bevel=0)
        b(p, (.42, .6, .05), (0, .72, .2), "wood_l", bevel=0)
        for u in (-.17, .17):
            for v in (-.17, .17):
                bx(p, (.05, .45, .05), (u, .22, v), "wood_d")
    col(r, "Table", (1.7, .8, 1.0), (0, .4, 0))


@prop("Signal_Kitchen", (3, 2.25, 0.7), 480, centre=False)
def kitchen(r):
    b(r, (2.9, .85, .62), (0, .43, .05), "teal_d teal teal_l", bevel=0)
    b(r, (3.0, .07, .7), (0, .9, .03), "wood_d wood_l wood_l", bevel=0)
    for i in range(4):
        art(r, (-1.08 + i * .72, .42, -.26), (0, 0, -1), [[(-.3, -.32), (.3, -.32), (.3, .32), (-.3, .32)]], "teal_l")
    b(r, (.75, .92, .66), (.72, .46, .02), "white_d white white", bevel=0)
    for x in (.55, .9):
        held(c(r, .13, .03, (x, .945, .0), "iron_d", 8))
    held(c(r, .15, .2, (.55, 1.05, .0), "red", 9))
    bx(r, (.5, .04, .36), (-.7, .94, .02), "steel_d")
    held(tube(r, [(-.7, .93, .25), (-.7, 1.2, .25), (-.7, 1.2, .08)], .025, "steel_l", 5))
    b(r, (2.0, .6, .32), (-.4, 1.95, .2), "teal_d teal teal_l", bevel=0)
    col(r, "Kitchen", (3, 1, .75), (0, .5, 0))
    for o in r.children_recursive:
        if o.type == 'MESH' and o.location.z > 1.5:
            o["held"] = True


@prop("Signal_Sofa", (2.2, 0.97, 0.96), 200)
def sofa(r):
    b(r, (2.0, .4, .85), (0, .3, 0), "mustard_d mustard mustard_l", bevel=.05)
    b(r, (2.0, .65, .25), (0, .65, .36), "mustard_d mustard mustard_l", bevel=.05)
    for e in (-1, 1):
        b(r, (.24, .62, .95), (e * .98, .34, 0), "mustard_d mustard mustard_l", bevel=.05)
    b(r, (.4, .38, .14), (.5, .68, .16), "cloth_r", bevel=0, rot=(14, 0, 10))
    col(r, "Sofa", (2.2, .9, .95), (0, .45, 0))


@prop("Signal_SchoolDesk", (1.2, 0.76, 1.01), 300, centre=False)
def school_desk(r):
    b(r, (1.2, .06, .5), (0, .68, -.2), "wood_d wood_l wood_l", bevel=0, rot=(-6, 0, 0))
    for x in (-.5, .5):
        bx(r, (.06, .68, .4), (x, .34, -.2), "iron")
        bx(r, (.05, .4, .3), (x, .2, .4), "iron")
        held(bx(r, (.05, .06, .8), (x, .06, .1), "iron"))
    b(r, (1.2, .06, .32), (0, .42, .4), "wood", bevel=0)
    held(b(r, (.3, .03, .22), (-.25, .73, -.2), "red", bevel=0, rot=(-6, 12, 0)))
    col(r, "Desk", (1.2, .7, .9), (0, .35, .05))


@prop("Signal_Showcase", (1.62, 1.65, 0.83), 520, centre=False)
def showcase(r):
    """Glass case of the museum with an old set in it."""
    b(r, (1.6, .8, .8), (0, .4, 0), "wood_d wood wood_l", bevel=0)
    radio_(r, (-.35, .8, 0), 1.3, "wood", 0)
    held(insulator(r, (.42, .8, 0), .5, .13, "teal teal_l", 8, 3))
    for x in (-.76, .76):
        for z in (-.36, .36):
            bx(r, (.05, .8, .05), (x, 1.2, z), "copper")
    b(r, (1.62, .06, .82), (0, 1.62, 0), "copper_d copper copper_l", bevel=0)
    bx(r, (.7, .16, .02), (0, .55, -.41), "copper_l")
    col(r, "Case", (1.6, 1.6, .8), (0, .8, 0))


@prop("Signal_BigRadio", (1.8, 2.05, 0.98), 620, centre=False)
def big_radio(r):
    """Cathedral radio, taller than a man. The riddle of the museum."""
    pts = [(-.8, .1), (.8, .1), (.8, 1.35)] + [(math.cos(math.pi * i / 8) * .8, 1.35 + math.sin(math.pi * i / 8) * .7) for i in range(1, 8)] + [(-.8, 1.35)]
    prismz(r, pts, -.32, .4, "wood")
    prismz(r, [(x * .82, .1 + (y - .1) * .9) for x, y in pts], -.37, -.3, "wood_d")
    held(c(r, .42, .04, (0, 1.28, -.39), "cloth_g", 14, "z"))
    for i in range(3):
        held(s(r, (-.42 + .28 * i + .14, .92, -.42), (-.42 + .28 * i + .14, 1.64, -.42), .05, "wood_l"))
    g = group(r, "Light_Dial")
    held(bx(g, (.8, .18, .03), (0, .68, -.39), "glow_amber"))
    for i, x in enumerate((-.4, 0, .4)):
        q = pivot(r, f"Knob_{i + 1}", (x, .38, -.42))
        held(c(q, .11, .12, (0, 0, 0), "cream_d cream_l", 8, "z"))
        held(bx(q, (.02, .09, .02), (0, .04, -.07), "red"))
    b(r, (1.8, .12, .9), (0, .06, .03), "wood_d", bevel=0)
    col(r, "Radio", (1.7, 2, .85), (0, 1, .02))


@prop("Signal_NoticeBoard", (2, 2.02, 0.4), 260, centre=False)
def notice_board(r):
    for x in (-.85, .85):
        s(r, (x, 0, 0), (x, 1.95, 0), .1, "wood_d")
    b(r, (1.9, 1.1, .08), (0, 1.3, -.02), "wood_d wood wood_l", bevel=0)
    prism(r, [(-.2, 1.86), (.2, 1.86), (0, 2.02)], 1.0, (0, 0, 0), "red_d")
    g = random.Random(3)
    for i in range(7):
        held(b(r, (g.uniform(.22, .34), g.uniform(.26, .36), .015), (-.66 + (i % 4) * .44, 1.55 - (i // 4) * .5, -.07 - .004 * i), ("paper", "cream_l", "cloth_g", "paper")[i % 4], bevel=0, rot=(0, 0, g.uniform(-9, 9))))
    col(r, "Board", (2, 1.9, .3), (0, .95, 0))


@prop("Signal_Jetty", (2.09, 0.8, 5.95), 420, centre=False)
def jetty(r):
    g = random.Random(6)
    for i in range(14):
        held(bx(r, (2.0 + g.uniform(-.1, .1), .08, .39), (0, .42, -2.75 + i * .425), g.choice(("wood", "wood_l", "wood_m")), rot_y=g.uniform(-2, 2)))
    for x in (-.85, .85):
        for z in (-2.7, 0, 2.7):
            c(r, .1, .8, (x, .4, z), "wood_d", 6)
        s(r, (x, .33, -2.8), (x, .33, 2.8), .12, "wood_d")


@prop("Signal_RowBoat", (1.44, 0.73, 3.25), 320, centre=False)
def row_boat(r):
    sec = [(-1.65, .1, .55), (-1.0, .55, .06), (0, .72, .0), (.9, .6, .04), (1.6, .38, .14)]
    f = []
    P = lambda z, w, y: [(-w, .62 + abs(z) * .05, z), (-w * .6, y, z), (w * .6, y, z), (w, .62 + abs(z) * .05, z)]
    for (z0, w0, y0), (z1, w1, y1) in zip(sec, sec[1:]):
        a, e = P(z0, w0, y0), P(z1, w1, y1)
        for i, look in ((0, (-1, -.3, 0)), (1, (0, -1, 0)), (2, (1, -.3, 0))):
            f.append(([a[i], a[i + 1], e[i + 1], e[i]], "red" if i != 1 else "red_d", look))
            f.append(([tuple(q * .97 if k == 0 else q + (.03 if k == 1 else 0) for k, q in enumerate(v)) for v in (a[i], a[i + 1], e[i + 1], e[i])], "wood_l", tuple(-q for q in look)))
    e = P(*sec[-1])
    f.append(([e[0], e[1], e[2], e[3]], "red_d", (0, 0, 1)))
    f.append(([e[0], e[1], e[2], e[3]], "wood_l", (0, 0, -1)))
    held(skin(r, f))
    for z in (-.5, .6):
        held(bx(r, (.98, .05, .26), (0, .47, z), "wood"))
    for x in (-.3, .25):
        held(s(r, (x, .56, -.9), (x + .05, .6, 1.0), .05, "wood_l"))
    col(r, "Boat", (1.3, .7, 3.2), (0, .35, 0))
