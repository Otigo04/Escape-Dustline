"""Signal Mountain: the places. Buildings one walks into are cutaways: on the two sides the camera looks at, the wall above CUT
belongs to Deco_Roof, which the game fades out. The rooms are empty here, the dressing furnishes them.
"""
from signalkit.kit import *  # noqa: F401,F403
from signalkit.radio import light

CUT = 1.05


# ================================================================ shells

def wall(r, top, ax, d, sg, a0, a1, H, t, out, inn, holes=(), cut=False, ends=True, base=None, y00=0.0, solid=True):
    """Wall from single faces. ax: axis of its normal, d: its outer face, sg: which way that looks. holes = (middle, width, y0,
    y1), a door has y0 = 0. base: colour of the lowest half metre."""
    aa = sorted({a0, a1} | {q for h in holes for q in (h[0] - h[1] / 2, h[0] + h[1] / 2)})
    yy = sorted({y00, H} | {q for h in holes for q in (h[2], h[3])} | ({CUT} if cut else set()) | ({.5} if base else set()))
    full = lambda i, j: 0 <= i < len(aa) - 1 and 0 <= j < len(yy) - 1 and not any(abs((aa[i] + aa[i + 1]) / 2 - h[0]) < h[1] / 2 and h[2] < (yy[j] + yy[j + 1]) / 2 < h[3] for h in holes)
    P = (lambda a, y, q: (a, y, d - sg * q)) if ax == "z" else (lambda a, y, q: (d - sg * q, y, a))
    N = (lambda n, a=0, y=0: (a, y, n)) if ax == "z" else (lambda n, a=0, y=0: (n, y, a))
    low, high = [], []
    for i in range(len(aa) - 1):
        for j in range(len(yy) - 1):
            if not full(i, j):
                continue
            a, e, y0, y1 = aa[i], aa[i + 1], yy[j], yy[j + 1]
            to = high if cut and y0 >= CUT - .001 else low
            to.append(([P(a, y0, 0), P(e, y0, 0), P(e, y1, 0), P(a, y1, 0)], base if base and y1 <= .5 else out, N(sg)))
            to.append(([P(a, y0, t), P(e, y0, t), P(e, y1, t), P(a, y1, t)], inn, N(-sg)))
            if not full(i - 1, j) and (ends or i > 0):
                to.append(([P(a, y0, 0), P(a, y1, 0), P(a, y1, t), P(a, y0, t)], out, N(0, -1)))
            if not full(i + 1, j) and (ends or i < len(aa) - 2):
                to.append(([P(e, y0, 0), P(e, y1, 0), P(e, y1, t), P(e, y0, t)], out, N(0, 1)))
            if not full(i, j + 1) or (cut and abs(y1 - CUT) < .001):
                to.append(([P(a, y1, 0), P(e, y1, 0), P(e, y1, t), P(a, y1, t)], "stone_h", (0, 1, 0)))
            if not full(i, j - 1) and j > 0:
                to.append(([P(a, y0, 0), P(e, y0, 0), P(e, y0, t), P(a, y0, t)], out, (0, -1, 0)))
    skin(r, low)
    if high:
        skin(top, high)
    if solid:
        doors = sorted((h[0] - h[1] / 2, h[0] + h[1] / 2) for h in holes if h[2] <= y00)
        q = a0
        for lo, hi in doors + [(a1, a1)]:
            if lo - q > .05:
                mid, w = (q + lo) / 2, lo - q
                col(r, "Wall", (w, H, t) if ax == "z" else (t, H, w), (mid, H / 2, d - sg * t / 2) if ax == "z" else (d - sg * t / 2, H / 2, mid))
            q = hi


def pane(r, ax, d, sg, t, hole, frame="white", bars=2, rows=1, glass="glass"):
    """Window in the hole of a wall: glass, frame and bars."""
    a, w, y0, y1 = hole
    at = (lambda x, y, q: (x, y, d - sg * q)) if ax == "z" else (lambda x, y, q: (d - sg * q, y, x))
    size = (lambda x, y, q: (x, y, q)) if ax == "z" else (lambda x, y, q: (q, y, x))
    held(bx(r, size(w + .04, y1 - y0 + .04, .05), at(a, (y0 + y1) / 2, t * .55), glass))
    for y in (y0, y1):
        held(bx(r, size(w + .3, .13, .2), at(a, y, .02), frame))
    for e in (-1, 1):
        held(bx(r, size(.13, y1 - y0 - .13, .18), at(a + e * w / 2, (y0 + y1) / 2, .02), frame))
    for i in range(1, bars):
        held(bx(r, size(.07, y1 - y0 - .1, .1), at(a - w / 2 + w * i / bars, (y0 + y1) / 2, t * .5), frame))
    for i in range(1, rows):
        held(bx(r, size(w - .1, .06, .09), at(a, y0 + (y1 - y0) * i / rows, t * .5), frame))


def doorway(r, ax, d, sg, t, a, w, h, key="wood_d", step=True):
    at = (lambda x, y, q: (x, y, d - sg * q)) if ax == "z" else (lambda x, y, q: (d - sg * q, y, x))
    size = (lambda x, y, q: (x, y, q)) if ax == "z" else (lambda x, y, q: (q, y, x))
    for e in (-1, 1):
        held(bx(r, size(.2, h, t + .14), at(a + e * (w / 2 + .02), h / 2, t / 2), key))
    held(bx(r, size(w + .5, .22, t + .2), at(a, h + .06, t / 2), key))
    if step:
        held(bx(r, size(w + .5, .09, .8), at(a, .02, -.32), "stone_l"))


def shell_house(r, X, Z, H, t, out, inn, front=(), back=(), left=(), right=(), base=None, frame="white", bars=2, rows=1, trim="wood_d", glass="glass"):
    """Four walls of a house, X and Z half sizes to the outer faces. Returns the group of its roof."""
    top = group(r, "Deco_Roof")
    for ax, d, sg, holes, cut, a in (("z", -Z, -1, front, True, X), ("z", Z, 1, back, False, X), ("x", -X, -1, left, True, Z - t), ("x", X, 1, right, False, Z - t)):
        wall(r, top, ax, d, sg, -a, a, H, t, out, inn, holes, cut, ax == "z", base)
        for h in holes:
            if h[2] <= 0:
                doorway(top if False else r, ax, d, sg, t, h[0], h[1], h[3], trim)
            else:
                pane(top if cut else r, ax, d, sg, t, h, frame, bars, rows, glass)
    return top


def boards(r, x0, x1, z0, z1, w, keys, seed=1, along="x"):
    """Floor boards."""
    g = random.Random(seed)
    fl = group(r, "Floor")
    polys = []
    lo, hi = (z0, z1) if along == "x" else (x0, x1)
    n = max(1, round((hi - lo) / w))
    for i in range(n):
        a, e = lo + (hi - lo) * i / n, lo + (hi - lo) * (i + 1) / n
        cut = (x0, x1) if along == "x" else (z0, z1)
        q = cut[0] + (cut[1] - cut[0]) * g.uniform(.25, .75)
        for u, v in ((cut[0], q), (q, cut[1])):
            polys.append((rect(u, v, a, e) if along == "x" else rect(a, e, u, v), g.choice(keys)))
    flat(fl, polys, .02)


def tiles(r, x0, x1, z0, z1, nx, nz, a, e):
    fl = group(r, "Floor")
    flat(fl, [(rect(x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, z0 + (z1 - z0) * j / nz, z0 + (z1 - z0) * (j + 1) / nz), a if (i + j) % 2 else e) for i in range(nx) for j in range(nz)], .02)


def gable_roof(top, X, Z, H, R, key, wallkey, rib="", n=9, over=.55, t=.2):
    """Ridge along x."""
    k = (R - H) / Z
    zo, yo = Z + over, H - over * k
    for e in (-1, 1):
        prism(top, [(e * zo, yo), (e * zo, yo + t), (0, R + t), (0, R)], X + over, (0, 0, 0), key)
        if rib:
            for i in range(n):
                x = -(X + over) + (2 * (X + over)) * (i + .5) / n
                held(s(top, (x, yo + t, e * zo), (x, R + t, 0), .09, rib))
        skin(top, [([(e * X, H, -Z), (e * X, H, Z), (e * X, R, 0)], wallkey, (e, 0, 0))])
    held(bx(top, (2 * (X + over) + .1, .16, .34), (0, R + t + .02, 0), rib or key))


def flat_roof(top, X, Z, H, key="concrete", edge="concrete_l", h=.45):
    bx(top, (2 * X - .3, .2, 2 * Z - .3), (0, H + .02, 0), key)
    for e in (-1, 1):
        held(bx(top, (2 * X + .3, h, .36), (0, H + h / 2 - .1, e * (Z - .04)), edge))
        held(bx(top, (.36, h - .012, 2 * Z - .4), (e * (X - .04), H + h / 2 - .1, 0), edge))


def lampe(top, at, key="iron", glow="lamp"):
    """Lamp over a door."""
    held(s(top, at, (at[0], at[1] + .1, at[2] - .4), .06, key))
    held(rev(top, [(0, .2), (.12, .16), (.2, .05)], (at[0], at[1] - .02, at[2] - .42), key, 8))


# ================================================================ staff village

def house(r, wall_, base, roof, rib, trim, seed):
    X, Z, H, t = 4.0, 3.2, 2.9, .26
    top = shell_house(r, X, Z, H, t, wall_, "cream", front=[(-1.9, 1.7, 1.1, 2.2), (1.3, 1.5, 0, 2.3)], back=[(-1.6, 1.4, 1.2, 2.2), (1.9, 1.4, 1.2, 2.2)],
                      left=[(0, 1.9, 1.1, 2.2)], right=[(.9, 1.3, 1.2, 2.2)], base=base, trim=trim)
    boards(r, -X + t, X - t, -Z + t, Z - t, .5, ("wood", "wood_l", "wood", "wood_m"), seed)
    gable_roof(top, X, Z, H, 4.9, roof, wall_, rib)
    b(top, (.7, 1.5, .7), (2.2, 4.75, 1.1), "stone_d stone stone_l", bevel=0)
    held(bx(top, (.9, .14, .9), (2.2, 5.5, 1.1), "stone_d"))
    lampe(top, (1.3, 2.62, -Z))
    # aerial of the house, everybody listened
    held(s(top, (-3.1, 4.2, .6), (-3.1, 6.1, .6), .06, "steel_d"))
    for i in range(3):
        held(s(top, (-3.1 - .5 + i * .08, 5.95 - i * .28, .6), (-3.1 + .5 - i * .08, 5.95 - i * .28, .6), .04, "steel_l"))
    # flower box and bench line
    for x in (-1.9,):
        held(b(r, (1.7, .22, .3), (x, .88, -Z - .16), "wood_d wood wood_l", bevel=0))
        for i in range(6):
            held(ball(r, (x - .7 + i * .28, 1.02, -Z - .17), .13, ("grass_d", "flower", "red_l", "grass_d", "flower_w", "red_l")[i], 5))


@prop("Signal_House_A", (9.2, 6.1, 7.69), 1700, centre=False)
def house_a(r):
    house(r, "cream_l", "stone_d", "red_d", "red", "wood_d", 3)


@prop("Signal_House_B", (9.2, 6.1, 7.69), 1700, centre=False)
def house_b(r):
    house(r, "teal_l", "stone_d", "navy", "navy_l", "white", 5)


@prop("Signal_House_C", (9.2, 6.1, 7.69), 1700, centre=False)
def house_c(r):
    house(r, "mustard_l", "stone_d", "wood_d", "wood", "wood_d", 8)


@prop("Signal_School", (12.32, 7.55, 8.29), 2300, centre=False)
def school(r):
    """School for three children. Its bell still hangs."""
    X, Z, H, t = 5.5, 3.5, 3.1, .28
    top = shell_house(r, X, Z, H, t, "white", "teal_l", front=[(-3.6, 1.8, 1.1, 2.5), (0, 1.8, 0, 2.4), (3.6, 1.8, 1.1, 2.5)], back=[(-3.2, 1.8, 1.2, 2.4), (0, 1.8, 1.2, 2.4), (3.2, 1.8, 1.2, 2.4)],
                      left=[(0, 2.2, 1.1, 2.4)], right=[(-1.6, 1.4, 0, 2.3)], base="stone_d", bars=3, rows=2)
    boards(r, -X + t, X - t, -Z + t, Z - t, .5, ("wood_l", "wood", "wood_m"), 12)
    gable_roof(top, X, Z, H, 5.0, "red_d", "white", "red", 11)
    for x in (-.55, .55):
        for z in (-.55, .55):
            held(bx(top, (.14, 1.5, .14), (x, 5.8, z), "white"))
    b(top, (1.5, .5, 1.5), (0, 5.0, 0), "white_d white white", bevel=0)
    held(rev(top, [(0, 1.05), (.12, 1.05), (1.05, 0)], (0, 6.5, 0), "red_d red", 4, tone=lambda j, i: i % 2, rot=(0, 45, 0)))
    held(rev(top, [(0, .3), (.1, .27), (.35, .15), (.42, 0)], (0, 5.75, 0), "copper_d copper_l copper", 8))
    text(top, "SCHOOL", (0, 2.78, -Z - .02), (0, 0, -1), .2, "red_d")


# ================================================================ the big houses

@prop("Signal_Museum", (14.92, 7.77, 10.29), 2600, centre=False)
def museum(r):
    """Radio museum, one walks through it: door in front, door on the right."""
    X, Z, H, t = 6.8, 4.5, 3.4, .32
    top = shell_house(r, X, Z, H, t, "navy_l", "cream", front=[(-4.6, 2.2, 1.1, 2.7), (-1.0, 2.2, 0, 2.6), (3.4, 3.4, 1.1, 2.7)], back=[(-3.5, 2.0, 1.3, 2.6), (3.5, 2.0, 1.3, 2.6)],
                      left=[(0, 3.0, 1.1, 2.7)], right=[(1.4, 1.8, 0, 2.5)], base="stone", bars=3, frame="cream_l", trim="cream_d")
    tiles(r, -X + t, X - t, -Z + t, Z - t, 10, 7, "cream_d", "teal_d")
    gable_roof(top, X, Z, H, 5.5, "copper_d", "navy_l", "copper", 12)
    # on the roof the largest radio of the country
    b(top, (4.4, 2.0, .7), (-1.0, 4.9, -3.0), "wood_d wood wood_l", bevel=.06)
    held(rev(top, [(0, .78), (.06, .78), (.07, 0)], (-2.1, 4.9, -3.33), "cloth_g cream_d", 14, rot=(-90, 0, 0)))
    bx(top, (1.7, .5, .06), (.15, 5.25, -3.37), "cream_l")
    held(s(top, (.35, 5.05, -3.43), (.35, 5.46, -3.43), .05, "red"))
    for x in (-.35, .15, .65):
        held(c(top, .17, .14, (x, 4.5, -3.4), "black", 10, "z"))
    for x in (-2.6, .6):
        held(s(top, (x, 3.4, -3.0), (x, 4.1, -3.0), .2, "iron_d"))
    held(s(top, (1.0, 5.9, -3.0), (2.5, 7.75, -2.7), .05, "steel_l"))
    held(bx(top, (4.2, .75, .12), (3.7, 3.35, -Z - .12), "wood_d"))
    text(top, "RADIO", (3.7, 3.35, -Z - .19), (0, 0, -1), .34, "cream_l")


@prop("Signal_Archive", (16.87, 6.15, 11.66), 2400, centre=False)
def archive(r):
    """Tape archive: thick concrete, hardly a window. Everything that was ever said is kept here."""
    X, Z, H, t = 8.0, 5.4, 4.0, .5
    top = shell_house(r, X, Z, H, t, "concrete", "stone_l", front=[(-3.2, 2.4, 0, 2.6), (3.6, 3.0, 2.8, 3.3)], left=[(1.0, 3.6, 2.8, 3.3)], right=[(-2.4, 2.0, 0, 2.5)], back=[(0, 6.0, 2.9, 3.4)], base="concrete_d", bars=5, frame="iron", trim="red_d", glass="glass_d")
    tiles(r, -X + t, X - t, -Z + t, Z - t, 12, 8, "stone", "stone_l")
    flat_roof(top, X, Z, H, "concrete_d")
    for i, x in enumerate((-5.6, -1.9, 1.8, 5.5)):       # pilasters
        held(bx(top, (.5, H - CUT, .3), (x + (.35 if i == 0 else 0), (H + CUT) / 2, -Z - .1), "concrete_l"))
        held(bx(r, (.5, CUT, .3), (x + (.35 if i == 0 else 0), CUT / 2, -Z - .1), "concrete_l"))
    # a reel on the roof as its sign
    p = grp("set", top, (3.6, 5.0, -3.6))
    c(p, 1.15, .1, (0, 0, -.22), "steel_l", 16, "z")
    c(p, 1.15, .1, (0, 0, .22), "steel", 16, "z")
    c(p, .85, .36, (0, 0, 0), "tape", 14, "z")
    for i in range(3):
        a = TAU * i / 3 + .5
        held(c(p, .24, .02, (math.cos(a) * .62, math.sin(a) * .62, -.285), "tape", 8, "z"))
    held(c(p, .2, .1, (0, 0, -.27), "red", 8, "z"))
    for x, z in ((-4.5, 1.5), (0, 2.2)):
        b(top, (1.8, .8, 1.4), (x, H + .5, z), "steel_d steel steel_l", bevel=0)
        held(c(top, .5, .08, (x, H + .92, z), "iron_d", 10))
    text(top, "ARCHIVE", (3.2, 2.15, -Z - .02), (0, 0, -1), .28, "red_d")


@prop("Signal_RelayHall", (23.44, 10.95, 15.66), 4500, centre=False)
def relay_hall(r):
    """Transmitter 3 stands in here. High windows between piers, insulators and a small mast on the roof."""
    X, Z, H, t = 11.0, 7.4, 5.6, .45
    win = lambda xs: [(x, 2.0, 1.3, 4.5) for x in xs]
    top = shell_house(r, X, Z, H, t, "cream", "teal_l", front=win((-9.0, -5.4, 5.4, 9.0)) + [(0, 3.4, 0, 3.4)], back=win((-8.4, -4.2, 0, 4.2, 8.4)), left=win((-4.6, 4.6)) + [(0, 2.6, 0, 3.0)], right=win((-4.6,)) + [(3.4, 2.6, 0, 3.0)],
                      base="stone_d", bars=3, rows=4, frame="steel_d", trim="teal_d")
    tiles(r, -X + t, X - t, -Z + t, Z - t, 14, 10, "stone_d", "stone")
    flat_roof(top, X, Z, H, "concrete_d", "cream_d", .6)
    for x in (-10.75, -7.2, -3.4, 3.4, 7.2, 10.75):
        held(bx(top, (.6, H - CUT + .1, .4), (x, (H + CUT) / 2, -Z - .12), "cream_d"))
        held(bx(r, (.6, CUT, .4), (x, CUT / 2, -Z - .12), "cream_d"))
    for z in (-7.1, -2.4, 2.4, 7.1):
        held(bx(top, (.4, H - CUT + .1, .6), (-X - .12, (H + CUT) / 2, z), "cream_d"))
        held(bx(r, (.4, CUT, .6), (-X - .12, CUT / 2, z), "cream_d"))
    # skylight of glass along the middle
    for e in (-1, 1):
        prism(top, [(e * 1.7, H + .1), (e * 1.7, H + .5), (0, H + 1.5), (0, H + 1.38)], 7.0, (0, 0, .4), "glass" if e < 0 else "glass_d")
    for i in range(8):
        x = -7 + 2 * i
        for e in (-1, 1):
            held(s(top, (x, H + .52, .4 + e * 1.7), (x, H + 1.52, .4), .12, "steel_d"))
    # insulators in a row, wires between them
    for x in (-8, -5, 5, 8):
        insulator(top, (x, H + .1, -4.8), 1.3, .3, "ceramic ceramic_l", 8, 4)
    for a, e in ((-8, -5), (5, 8)):
        held(tube(top, [(a, H + 1.4, -4.8), ((a + e) / 2, H + 1.15, -4.8), (e, H + 1.4, -4.8)], .04, "black", 4))
    lattice(top, H + .1, 10.9, 1.3, .5, 4, .13, .07, ("red", "white"), at=(8.6, 5.0))
    held(bx(top, (6.4, 1.0, .2), (0, 4.65, -Z - .22), "teal_d"))
    text(top, "RELAY 3", (0, 4.65, -Z - .33), (0, 0, -1), .46, "cream_l")
    NOTES["Signal_RelayHall"] = "Doors: front 3.4 at x 0, left 2.6 at z 0, right 2.6 at z 3.4."


@prop("Signal_ConcertHall", (21.44, 10.64, 18.06), 5200, centre=False)
def concert_hall(r):
    """The empty hall they broadcast from. Shells of concrete over the stage, a foyer of glass."""
    X, Z, H, t = 10.0, 8.6, 5.0, .4
    top = shell_house(r, X, Z, H, t, "concrete_l", "wood", front=[(-7.6, 2.6, 1.2, 4.2), (-4.0, 2.6, 1.2, 4.2), (0, 3.6, 0, 3.4), (4.0, 2.6, 1.2, 4.2), (7.6, 2.6, 1.2, 4.2)], back=(), left=[(-4.0, 2.4, 0, 3.0), (2.5, 3.4, 1.2, 3.6)], right=[(-4.0, 2.4, 0, 3.0)],
                      base="stone_d", bars=3, rows=2, frame="wood_d", trim="wood_d", glass="glass_l")
    boards(r, -X + t, X - t, -Z + t, 3.0, .6, ("wood", "wood_m", "wood"), 21)
    # the stage
    b(r, (17.6, .5, 4.6), (0, .25, 5.6), "wood_d wood wood_l", bevel=0)
    for i in range(3):
        held(bx(r, (2.2, .17, .32), (-6.8, .085 + .165 * i * .98, 2.62 + .3 * i), "wood_l"))
    flat(group(r, "Floor"), [(rect(-8.8, -8.8 + 17.6 * (i + 1) / 14, 3.32, 7.88) if i == 0 else rect(-8.8 + 17.6 * i / 14, -8.8 + 17.6 * (i + 1) / 14, 3.32, 7.88), ("wood_l", "wood_m")[i % 2]) for i in range(14)], .515)
    for x in (-8.7, -7.5, 7.5, 8.7):                     # curtains
        held(b(r, (1.1, 4.0, .35), (x, 2.5, 7.7), "red_d red red_l", bevel=0))
    col(r, "Stage", (17.6, .5, 4.6), (0, .25, 5.6))
    flat_roof(top, X, Z, H, "concrete_d", "concrete_l", .5)
    # three nested shells
    for i, (R, z0, z1) in enumerate(((5.6, 3.2, 7.6), (7.0, -.6, 3.2), (8.4, -4.4, -.6))):
        n = 10
        pts = [(math.cos(math.pi * j / n) * R, H + .1 + math.sin(math.pi * j / n) * R * .66) for j in range(n + 1)]
        f = []
        for j in range(n):
            (x0, y0), (x1, y1) = pts[j], pts[j + 1]
            m0 = math.pi * (j + .5) / n
            f.append(([(x0, y0, z0), (x1, y1, z0), (x1 * .94, H + (y1 - H) * .94, z1), (x0 * .94, H + (y0 - H) * .94, z1)], "concrete_l" if j % 2 else "cream_l", (math.cos(m0), math.sin(m0), 0)))
            f.append(([(x0, y0, z0), (x1, y1, z0), (x1 * .955, H + (y1 - H) * .95, z0), (x0 * .955, H + (y0 - H) * .95, z0)], "concrete_d", (0, 0, -1)))
        f.append(([(x * .955, H + (y - H) * .95, z0 + .25) for x, y in pts], "glass_d" if i < 2 else "teal_d", (0, 0, -1)))
        held(skin(top, f))
    text(top, "HALDENMARK HALL", (0, 4.6, -Z - .02), (0, 0, -1), .3, "red_d")
    NOTES["Signal_ConcertHall"] = "Stage 0.5 m high at z 3.3 to 7.9, steps at x -6.8. Doors: front 3.6, left and right 2.4 at z -4."


@prop("Signal_BalloonHall", (11.3, 8, 12.8), 1900, centre=False)
def balloon_hall(r):
    """Barrel of corrugated iron, open to the front and the left; the weather balloons are filled in here."""
    X, Z, t = 5.4, 6.0, .3
    top = group(r, "Deco_Roof")
    wall(r, top, "x", -X, -1, -Z, Z, 3.2, t, "white", "white_d", [(0, 3.4, 0, 2.9)], True, True, "red")
    wall(r, top, "x", X, 1, -Z, Z, 3.2, t, "white", "white_d", [(1, 3.0, 1.3, 2.6)], False, True, "red")
    wall(r, top, "z", Z, 1, -X + t, X - t, 3.2, t, "white", "white_d", (), False, False, "red")
    pane(r, "x", X, 1, t, (1, 3.0, 1.3, 2.6), "steel_d", 3)
    n = 10
    P = [(math.cos(math.pi * j / n) * (X + .25), 3.1 + math.sin(math.pi * j / n) * 4.9) for j in range(n + 1)]
    f = []
    for j in range(n):
        (x0, y0), (x1, y1) = P[j], P[j + 1]
        a = math.pi * (j + .5) / n
        for i in range(4):
            z0, z1 = -Z - .4 + (2 * Z + .8) * i / 4, -Z - .4 + (2 * Z + .8) * (i + 1) / 4
            f.append(([(x0, y0, z0), (x1, y1, z0), (x1, y1, z1), (x0, y0, z1)], ("white", "red") [(i % 2) if 2 < j < 7 else 0], (math.cos(a), math.sin(a), 0)))
        f.append(([(x0, y0, -Z - .4), (x1, y1, -Z - .4), (x1 * .95, y1 - .22, -Z - .4), (x0 * .95, y0 - .1, -Z - .4)], "steel_d", (0, 0, -1)))
    held(skin(top, f))
    held(skin(top, [([(x * .98, y, Z) for x, y in P], "white_d", (0, 0, 1)), ([(x * .98, y, Z - .1) for x, y in P], "steel_d", (0, 0, -1))]))
    for e in (-1, 1):
        held(bx(r, (.3, 3.2, .3), (e * (X - .12), 1.6, -Z), "steel_d"))
    tiles(r, -X + t, X - t, -Z, Z - t, 5, 6, "concrete", "concrete_d")
    NOTES["Signal_BalloonHall"] = "Open to the front, door 3.4 on the left at z 0."


@prop("Signal_ValleyStation", (14.65, 7.92, 10.78), 3400, centre=False)
def valley_station(r):
    """Station of the cable car: waiting room on the left, on the right the bay with the great wheel."""
    X, Z, H, t = 3.6, 4.8, 3.4, .3
    q = grp("set", r, (-3.4, 0, 0))
    top = group(r, "Deco_Roof")
    x0, x1 = -7.0, .2
    for ax, d, sg, a0, a1, holes, cut in (("z", -Z, -1, x0, x1, [(-5.0, 2.2, 1.1, 2.6), (-1.9, 2.0, 0, 2.5)], True), ("z", Z, 1, x0, x1, [(-3.4, 3.4, 1.2, 2.5)], False),
                                         ("x", x0, -1, -Z + t, Z - t, [(0, 4.0, 1.1, 2.6)], True), ("x", x1, 1, -Z + t, Z - t, [(0, 2.2, 0, 2.5)], False)):
        wall(r, top, ax, d, sg, a0, a1, H, t, "mustard_l", "cream", holes, cut, ax == "z", "stone_d")
        for h in holes:
            doorway(r, ax, d, sg, t, h[0], h[1], h[3], "red_d", False) if h[2] <= 0 else pane(top if cut else r, ax, d, sg, t, h, "white", 3)
    tiles(r, x0 + t, x1 - t, -Z + t, Z - t, 7, 9, "cream_d", "red_d")
    # the platform of the bay and its roof on four posts
    b(r, (7.0, .16, 9.6), (3.75, .08, 0), CO, bevel=0)
    for i in range(7):
        held(bx(r, (.5, .02, .3), (.9 + i * .95, .17, -4.4), "mustard"))
    for x in (1.0, 6.9):
        for z in (-4.3, 4.3):
            s(r, (x, .1, z), (x, 6.3, z), .34, "steel_d")
            col(r, "Post", (.4, 4, .4), (x, 2, z))
    for z in (-4.3, 4.3):
        beam(top, (.4, 6.2, z), (7.4, 6.2, z), .34, .4, "steel_d steel steel_d")
    prism(top, [(-5.3, 6.4), (5.3, 7.6), (5.3, 7.85), (-5.3, 6.65)], 3.75, (3.75, 0, 0), "red_d")
    for i in range(8):
        held(s(top, (.3 + i * .99, 6.68, -5.3), (.3 + i * .99, 7.88, 5.3), .09, "red"))
    prism(top, [(-5.3, 3.3), (5.3, 4.4), (5.3, 4.65), (-5.3, 3.55)], 3.75, (-3.4, 0, 0), "red_d")
    for i in range(8):
        held(s(top, (-6.8 + i * .98, 3.58, -5.3), (-6.8 + i * .98, 4.68, 5.3), .09, "red"))
    skin(top, [([(x0, H, -Z), (x0, H, Z), (x0, 4.35, Z)], "mustard_l", (-1, 0, 0)), ([(x1, H, -Z), (x1, H, Z), (x1, 4.35, Z)], "mustard_l", (1, 0, 0)), ([(x0, H, Z), (x1, H, Z), (x1, 4.35, Z), (x0, 4.35, Z)], "mustard_l", (0, 0, 1))])
    # the wheel lies under the roof
    w = pivot(r, "Anim_Wheel", (3.95, 5.4, .6))
    axle(hoop(w, 2.0, .16, (0, 0, 0), "mustard", 18, 5))
    axle(c(w, .4, .5, (0, 0, 0), "steel_d", 10))
    for i in range(4):
        a = math.pi * i / 4
        axle(s(w, (-math.cos(a) * 2, 0, -math.sin(a) * 2), (math.cos(a) * 2, 0, math.sin(a) * 2), .13, "mustard_d"))
    s(r, (3.95, .1, .6), (3.95, 5.3, .6), .5, "steel_d")
    col(r, "Wheel", (.7, 5, .7), (3.95, 2.5, .6))
    for x in (1.95, 5.95):
        held(s(top, (x, 5.4, .6), (x, 5.9, -5.4), .07, "black"))
    text(top, "CABLE CAR", (-3.4, 3.05, -Z - .02), (0, 0, -1), .26, "red_d")
    # clock on the gable
    held(c(top, .5, .1, (-3.4, 4.0, -5.35), "steel_d", 14, "z"))
    held(c(top, .43, .12, (-3.4, 4.0, -5.36), "cream_l", 14, "z"))
    held(s(top, (-3.4, 4.0, -5.44), (-3.4, 4.32, -5.44), .05, "black"))
    held(s(top, (-3.4, 4.0, -5.44), (-3.18, 3.9, -5.44), .05, "black"))


@prop("Signal_Gondola", (2.44, 5.28, 3.36), 900, centre=False)
def gondola(r):
    """Cabin of the cable car, hangs from its cable at y 5.1."""
    b(r, (2.3, .95, 3.2), (0, .65, 0), "red_d red red_l", bevel=.08)
    b(r, (2.34, .16, 3.24), (0, 1.1, 0), "cream_d cream_l cream_l", bevel=0)
    bx(r, (2.1, .95, 3.0), (0, 1.62, 0), "glass")
    for x in (-1.08, 1.08):
        for z in (-1.52, -.5, .5, 1.52):
            bx(r, (.12, 1.05, .12), (x, 1.62, z), "red")
    for z in (-1.52, 1.52):
        bx(r, (.12, 1.05, .1), (0, 1.62, z), "red")
    b(r, (2.44, .22, 3.36), (0, 2.2, 0), "cream_d cream cream_l", bevel=.05)
    b(r, (2.0, .2, 2.8), (0, .12, 0), "iron_d", bevel=0)
    s(r, (0, 2.2, 0), (0, 4.9, 0), .2, "steel_d")
    s(r, (0, 2.3, -.9), (0, 3.6, 0), .1, "steel")
    s(r, (0, 2.3, .9), (0, 3.6, 0), .1, "steel")
    b(r, (.3, .3, 1.5), (0, 4.95, 0), ST, bevel=0)
    for z in (-.5, .5):
        c(r, .24, .16, (0, 5.05, z), "iron_d iron_l", 10, "x")
    text(r, "2", (-1.17, .66, 0), (-1, 0, 0), .3, "cream_l")
    col(r, "Cabin", (2.3, 2.3, 3.2), (0, 1.15, 0))


@prop("Signal_CablePylon", (5, 10.21, 2.8), 1150, centre=False)
def cable_pylon(r):
    for x in (-1, 1):
        for z in (-1, 1):
            foot_(r, .8, .5, .8, (x, 0, z))
    lattice(r, .4, 9.6, 2.1, 1.0, 5, .2, .1, ("steel", "steel_l"))
    beam(r, (-2.5, 9.6, 0), (2.5, 9.6, 0), .4, .4, "mustard_d mustard mustard_d")
    for e in (-1, 1):
        for z in (-.5, 0, .5):
            c(r, .24, .16, (e * 2.3, 9.98, z), "iron_d iron_l", 10, "x")
        b(r, (.1, .16, 1.4), (e * 2.42, 9.86, 0), "steel_d", bevel=0)
    col(r, "Pylon", (2.6, 6, 2.6), (0, 3, 0))


@prop("Signal_BunkerDoor", (13.38, 6.3, 5.05), 1500, centre=False)
def bunker_door(r):
    """Emergency studio in the rock: a round steel door in a concrete mouth, a lamp above it."""
    for i, (x, w, h, z) in enumerate(((-5.2, 2.6, 4.6, .6), (-3.8, 2.4, 6.0, 1.3), (5.2, 2.6, 5.2, .7), (3.8, 2.4, 6.3, 1.4), (0, 4.6, 6.2, 1.8), (-6.0, 1.4, 2.4, -.6), (6.0, 1.4, 1.9, -.5))):
        slab(r, (x, 0, z), (w, h, 2.8 if i < 5 else 1.4), 500 + i, 6)
    b(r, (6.4, 4.4, 2.0), (0, 2.2, -.3), CO, bevel=.12)
    b(r, (7.0, .5, 2.5), (0, 4.5, -.35), CO, bevel=.08)
    c(r, 1.85, .3, (0, 1.95, -1.32), "iron_d", 16, "z")
    p = pivot(r, "Anim_Door", (0, 1.95, -1.5))
    axle(c(p, 1.62, .36, (0, 0, 0), "teal_d teal", 16, "z"))
    hoop(p, .62, .07, (0, 0, -.3), "steel_l", 12, 4, "z")
    c(p, .16, .3, (0, 0, -.22), "steel_l", 8, "z")
    for i in range(3):
        a = math.pi * i / 3
        s(p, (-math.cos(a) * .62, -math.sin(a) * .62, -.3), (math.cos(a) * .62, math.sin(a) * .62, -.3), .07, "steel_l")
    for i in range(8):
        a = TAU * (i + .5) / 8
        c(p, .1, .12, (math.cos(a) * 1.36, math.sin(a) * 1.36, -.2), "steel_l", 6, "z")
    for e in (-1, 1):
        for i in range(3):
            q = e * (2.05 + i * .36)
            art(r, (q, 1.95, -1.3), (0, 0, -1), [[(-.12, -1.2), (.12, -1.2), (.12, 1.2), (-.12, 1.2)]], "mustard" if i % 2 == 0 else "black")
    g = group(r, "Light_Door")
    rev(g, [(0, 0), (.001, .16), (.2, .16), (.3, 0)], (2.72, 3.5, -1.28), "glow_red", 8, rot=(-90, 0, 0))
    text(r, "STUDIO 0", (0, 4.52, -1.61), (0, 0, -1), .26, "red_d")
    col(r, "Rock", (13, 6, 4), (0, 3, .8))


# ================================================================ the studio on the summit

@prop("Signal_StudioWall", (7.34, 3.2, 1.2), 700, centre=False)
def studio_wall(r):
    """Piece of the ring around the arena: sound panels in a steel frame, low enough to look over."""
    foot_(r, 7.2, .4, 1.2)
    b(r, (7.0, 2.6, .4), (0, 1.65, .1), "navy_d navy navy_l", bevel=0)
    for i in range(7):
        for j in range(3):
            if (i, j) in ((5, 2), (2, 0)):
                continue
            k = ("teal", "teal_d", "teal_l")[(i * 2 + j) % 3]
            held(rev(r, [(0, .56), (.16, .5), (.3, .12), (.301, 0)], (-3 + i * 1.0, .84 + j * .82, -.1 + .012 * ((i + j) % 2)), k, 4, rot=(-90, 0, 0)))
    for x in (-3.55, 3.55):
        b(r, (.24, 3.2, .7), (x, 1.6, .05), ST, bevel=0)
    b(r, (7.2, .16, .6), (0, 3.02, .1), ST, bevel=0)
    col(r, "Wall", (7.2, 3.2, .9), (0, 1.6, .05))


@prop("Signal_StudioBooth", (7.4, 5.2, 7.4), 2000, centre=False)
def studio_booth(r):
    """Where he sits: an eight-sided booth of armoured glass, his desk, his microphone."""
    c(r, 3.7, .5, (0, .25, 0), CO, 16)
    c(r, 3.3, .3, (0, .62, 0), "navy_d navy", 16)
    n = 8
    pt = lambda i, R: (math.cos(TAU * (i + .5) / n) * R, math.sin(TAU * (i + .5) / n) * R)
    for i in range(n):
        x, z = pt(i, 3.0)
        s(r, (x, .7, z), (x, 4.3, z), .22, "steel_d")
        x1, z1 = pt(i + 1, 3.0)
        s(r, (x, .95, z), (x1, .95, z1), .3, "steel_d")
    gl = pivot(r, "Glass", (0, 0, 0))
    f = []
    for i in range(n):
        if i in (4, 5):                              # open to the camera's side a little lower
            hi = 2.1
        else:
            hi = 3.9
        (x, z), (x1, z1) = pt(i, 2.95), pt(i + 1, 2.95)
        a = TAU * (i + 1) / n
        for q, look in ((1.0, 1), (.985, -1)):
            f.append(([(x * q, 1.1, z * q), (x1 * q, 1.1, z1 * q), (x1 * q, hi, z1 * q), (x * q, hi, z * q)], "glass_l", (math.cos(a) * look, 0, math.sin(a) * look)))
    held(skin(gl, f))
    top = group(r, "Deco_Roof")
    c(top, 3.4, .3, (0, 4.4, 0), "red_d red", 16)
    c(top, 2.6, .24, (0, 4.66, 0), "steel_d steel", 16)
    for i in range(4):
        speaker(grp("set", top, (0, 4.95, 0), rot_y=45 + i * 90), (0, 0, -1.0), 0, 1.1)
    c(top, .5, .5, (0, 4.95, 0), "steel_d", 10)
    # desk, microphone, chair
    b(r, (2.2, .75, .8), (0, 1.12, -.7), "wood_d wood wood_l", bevel=0)
    s(r, (.3, 1.45, -.7), (.1, 2.0, -.95), .05, "steel_l")
    held(rev(r, [(0, 0), (.01, .13), (.3, .15), (.42, .08), (.43, 0)], (.1, 1.88, -.98), "steel_l black steel", 8, tone=lambda j, i: 1 if j == 1 else 0))
    for i in range(3):
        held(b(r, (.42, .03, .3), (-.7 + i * .2, 1.52 + i * .02, -.7), "paper", bevel=0, rot_y=i * 14))
    b(r, (.7, .12, .7), (0, 1.25, .5), "red_d red red_l", bevel=0)
    b(r, (.7, .9, .12), (0, 1.75, .82), "red_d red red_l", bevel=0)
    c(r, .08, .6, (0, .95, .5), "steel_d", 6)
    g = group(r, "Light_OnAir")
    for i in range(n):
        x, z = pt(i, 3.36)
        held(bx(g, (.24, .16, .24), (x, 4.62, z), "glow_red"))
    col(r, "Booth", (6.4, 4.4, 6.4), (0, 2.2, 0))
    NOTES["Signal_StudioBooth"] = "Pivot Glass is a mesh of its own (closed / open phases). Light_OnAir all around the roof."


@prop("Signal_Bridge", (2.72, 2.2, 8), 950, centre=False)
def bridge(r):
    """Eight metres of the wind bridge, walked on at y 1: the model stands one metre below the way. Pieces follow each other along z."""
    g = random.Random(5)
    for e in (-1, 1):                                # cables that go down to the rock
        for z in (-3.6, 3.6):
            s(r, (e * 1.0, 0, z), (e * 1.0, .9, z), .05, "steel_d")
    for i in range(16):
        held(bx(r, (2.4 + g.uniform(-.1, .1), .09, .43), (g.uniform(-.04, .04), .95, -3.75 + i * .5), g.choice(("wood", "wood_m", "wood_d", "wood_l")), rot_y=g.uniform(-2, 2)))
    for e in (-1, 1):
        held(s(r, (e * 1.0, .87, -4), (e * 1.0, .87, 4), .1, "iron_d"))
        held(tube(r, [(e * 1.32, 2.15, -4), (e * 1.32, 2.05, 0), (e * 1.32, 2.15, 4)], .045, "steel_l", 5))
        for i in range(5):
            z = -3.72 + i * 1.86
            held(s(r, (e * 1.1, .87, z), (e * 1.32, 2.12, z), .04, "steel"))
        for i in range(6):
            z = -3.4 + i * 1.3 + (.4 if e > 0 else 0)
            held(bx(r, (.02, .28, .2), (e * 1.352, 1.94, z), ("cloth_r", "cloth_w", "cloth_b", "cloth_g")[i % 4], rot=(g.uniform(-15, 15), 0, 0)))


@prop("Signal_BridgeHead", (4.95, 7.34, 6.06), 1700, centre=False)
def bridge_head(r):
    """Stone pier at an end of the wind bridge, z runs out over the ravine. The border of the upper level crosses it at z 0; its top
    lies 4 m above the foot, level with the upper ground, and the bridge begins at z 3.6."""
    g = random.Random(12)
    bx(r, (4.4, 3.9, 5.7), (0, 1.95, .7), "rock_d")
    for e in (-1, 1):                                # flanks and front of set stone, a parapet on top of the flanks
        for i in range(4):
            slab(r, (e * 2.08, 0, -1.45 + i * 1.45), (.8, 4.62 + g.uniform(-.12, .16), 1.6), 540 + i + 8 * e, 6, top=.9, tilt=.04)
        slab(r, (e * .95, 0, 3.3), (1.9, 3.86, .8), 560 + e, 6, top=.94, tilt=.03)
    for i in range(14):                              # planks from the path to the first board of the bridge
        held(bx(r, (3.2 + g.uniform(-.08, .08), .09, .39), (g.uniform(-.04, .04), 4.0, -1.72 + i * .41), g.choice(("wood", "wood_m", "wood_d", "wood_l")), rot_y=g.uniform(-1.5, 1.5)))
    for e in (-1, 1):                                # the gate
        s(r, (e * 1.85, 3.78, 2.9), (e * 1.75, 7.3, 2.9), .32, "wood_d")
        s(r, (e * 1.75, 7.0, 2.9), (e * 1.95, 4.5, -.4), .06, "steel_l")
        s(r, (e * 1.78, 6.15, 2.95), (e * 1.32, 6.15, 3.62), .05, "steel_l")
    beam(r, (-2.2, 7.2, 2.9), (2.2, 7.2, 2.9), .26, .28, "wood wood_l wood_d")
    held(bx(r, (1.6, .5, .08), (0, 6.75, 2.84), "wood_l"))
    text(r, "ONE BY ONE", (0, 6.75, 2.79), (0, 0, -1), .09, "red_d")
