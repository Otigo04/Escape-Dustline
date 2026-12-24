"""Checkpoint Zero: more houses for the village on the other side (plan: docs/superpowers/specs/2026-12-23-checkpoint-zero-fuller.md).

Same rules as places.py, whose helpers are used here: the camera looks from (-x, -z), Wall_S, Wall_W and Roof go while the player is
inside, floors lie at 2 cm. Doors and windows are given in the axes of the model (x for south and north, z for west and east).
"""
import math
import random
import sys

from mathutils import Vector

from checkpoint.kit import *  # noqa: F401,F403
from home import Home
from checkpoint import kit as _k

_was = set(_k.PROPS)
from checkpoint import places as _p  # noqa: E402

for _n in [q for q in _k.PROPS if q not in _was]:        # the helpers of places.py, not its models
    del _k.PROPS[_n]
    _k.NOTES.pop(_n, None)
globals().update({k: v for k, v in vars(_p).items() if not k.startswith("_") and callable(v) and getattr(v, "__module__", "") == _p.__name__})

STROKES.update({"Q": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (.6, .5, 1.15, -.15)), ":": ((.5, .3, .5, .5), (.5, 1.0, .5, 1.2))})

_make = bev._obj


def _lines(*a, **k):
    """Fault reports name the line of this file."""
    o, f = _make(*a, **k), sys._getframe(1)
    while f is not None and f.f_globals.get("__name__") != __name__:
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _lines


# ================================================================ helpers

def place(name, size, budget, merge=(), **k):
    """building() of places.py with fewer colours: merge = "from>to from>to", close shades that one draw call can share."""
    pairs = dict(q.split(">") for q in merge.split()) if merge else {}

    def deco(fn):
        def run(r):
            fn(r)
            swap = {m(a).name: m(d) for a, d in pairs.items()}
            for o in meshes(r):
                for i, mt in enumerate(o.data.materials):
                    if mt.name in swap:
                        o.data.materials[i] = swap[mt.name]
        building(name, size, budget, **k)(run)
        return fn
    return deco


def house(r, ws, ww, X, Z, H, T, key, win=None, doors=None, trim="white", panes=("glass", "sky"), dkey="wood_d", base="concrete_l", cut=1.0, at=(0, 0), only="SWNE", bars=1):
    """Four walls with their windows, doors, plinth and collision. win: {side: [(middle, width, y0, y1)]}, doors: {side: [(middle, width, height)]}.
    Returns the outer faces {side: Wall}, for signs and flower boxes, and local(side, middle)."""
    ax, az = at
    loc = lambda nm, q: {"S": q - ax, "W": az - q, "N": ax - q, "E": q - az}[nm]
    inn, out, res = sides(r, X, Z, at), sides(r, X + T / 2, Z + T / 2, at), {}
    for i, nm in enumerate("SWNE"):
        w, f, up = inn[i], out[i], {"S": ws, "W": ww}.get(nm)
        res[nm] = f
        if nm not in only:
            continue
        L = X + T / 2 if nm in "SN" else Z - T / 2
        D = [(loc(nm, q), wd, h) for q, wd, h in (doors or {}).get(nm, [])]
        W_ = [(loc(nm, q), wd, y0, y1) for q, wd, y0, y1 in (win or {}).get(nm, [])]
        w.solid(up, -L, L, H, T, key, [(a - wd / 2, a + wd / 2, 0, h) for a, wd, h in D] + [(a - wd / 2, a + wd / 2, y0, y1) for a, wd, y0, y1 in W_], cut if up else None, tones=(0, 1, 2))
        for k, (a, wd, y0, y1) in enumerate(W_):
            glaze(w.on(up) if up else w, a, y0, y1, wd, trim, panes[(k + i) % len(panes)], bars if wd > 1 else 0, 0, .1, T + .1, sill=False)
        for a, wd, h in D:
            doorway(w, w.on(up) if up else w, a, wd, h, dkey, T + .25, .18, cut if up else None)
        for a0, a1 in _p._gaps(-L, L, [(a - wd / 2 - .16, a + wd / 2 + .16) for a, wd, h in D]):
            f.box((a0 + a1) / 2, .17, a1 - a0 + (.1 if nm in "SN" else -.14), .34, .13, base, .02)
        wallcol(r, "z" if nm in "SN" else "x", {"S": az - Z, "N": az + Z, "W": ax - X, "E": ax + X}[nm], (ax if nm in "SN" else az) - L, (ax if nm in "SN" else az) + L,
                min(H, 3.4), [(q, wd) for q, wd, h in (doors or {}).get(nm, [])], T, "Wall" if nm in "SN" else "Side")
    return res, loc


def turned(r, at, yaw=0.0, rot=None):
    """Placed and turned group for a few parts."""
    return bev.grp("Put", r, at, rot_y=yaw, rot=rot)


def box_table(r, x, z, w, d, h=.8, top="wood_l", leg="wood", solid=True):
    bx(r, (w, .09, d), (x, h - .045, z), top)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(r, (.1, h - .08, .1), (x + e * (w / 2 - .1), (h - .08) / 2, z + q * (d / 2 - .1)), leg)
    if solid:
        col(r, "Table", (w, .95, d), (x, .475, z))


def seat(r, x, z, yaw, key, h=.45):
    """Plain chair, its back away from where yaw looks (0 = looks to +z)."""
    g = turned(r, (x, 0, z), yaw)
    bx(g, (.44, .07, .44), (0, h, 0), key)
    bx(g, (.44, .5, .07), (0, h + .27, -.2), key)
    for e in (-1, 1):
        bx(g, (.06, h, .4), (e * .18, h / 2, 0), key)


def rack(r, w, a, W_, H, D, rows, key="wood", back="wood_d"):
    """Shelf in front of a wall that looks inwards."""
    w.box(a, H / 2, W_ - .06, H - .04, .06, back, .05)
    for e in (-1, 1):
        w.box(a + e * (W_ / 2 - .04), H / 2, .08, H, D, key, D / 2 + .02)
    ys = [.12 + (H - .2) * i / rows for i in range(rows + 1)]
    for y in ys:
        w.box(a, y, W_ - .1, .06, D - .04, key, D / 2 + .02)
    return ys


def bouquet(r, x, y, z, R, seed, keys, leaf_="grass", n=5):
    """A bunch: leaves as a cone that opens upwards, heads on it."""
    g = random.Random(seed)
    c(r, R * .35, R * 1.2, (x, y + R * .6, z), leaf_, 5, r2=R * .9)
    for i in range(n):
        t, q = 2 * math.pi * i / max(1, n - 1), R * .62 if i else 0
        w = R * g.uniform(.62, .78)
        bx(r, (w, w * .8, w), (x + math.cos(t) * q, y + R * (1.35 if i else 1.55), z + math.sin(t) * q), keys[(i + seed) % len(keys)], rot_y=g.uniform(0, 90))


def gable(r, w, H, RY, half, over, key, t=.3, base=.12):
    """Triangle on top of a wall: H = eaves, RY = ridge."""
    y = lambda a: H + (RY - H) * (1 - abs(a) / over)
    w.slab(t, [([(-half, H - base), (half, H - base), (half, y(half)), (0, RY), (-half, y(half))], 0, 0, 0)], key)


def pavement(R, step, inside, pick):
    """Square tiles whose four corners pass inside(x, z)."""
    out, n = [], int(R / step) + 2
    for i in range(-n, n):
        for j in range(-n, n):
            q = rect(i * step, (i + 1) * step, j * step, (j + 1) * step)
            if all(inside(x, z) for x, z in q):
                out.append((q, pick(i, j)))
    return out


# ================================================================ the fair

@place("Place_FerrisWheel", (14, 15, 6), 5000, spins=(("Anim_Wheel", "z"),))
def ferriswheel(r):
    """It has turned every day since the opening. The only passenger so far is a bear."""
    fl, lit = group(r, "Floor"), group(r, "Light_Lamp")
    HY, R, D = 8.3, 5.95, .88
    ins = lambda x, z: abs(x) < 6.9 and abs(z) < 2.9 and abs(x) + abs(z) < 8.75
    flat(fl, [([(x, z) for x, _, z in octo(6.98, 2.98, 1.1, 0, 1)], "cream")])
    flat(fl, pavement(7, .7, ins, lambda i, j: ("blossom", "white", "white")[(i + 2 * j) % 3]), .034)
    # ---- the wheel
    p = pivot(r, "Anim_Wheel", (0, HY, 0))
    KEYS = ("coral", "hazard", "mint", "sky", "coral", "blossom", "mint", "hazard")
    for e in (-1, 1):
        hoop(p, R + .14, .1, (0, 0, e * D), "white", 24, 4, "z")
        hoop(p, R * .52, .07, (0, 0, e * D), "white", 16, 3, "z")
        for i in range(8):
            a = 2 * math.pi * i / 8
            s(p, (math.cos(a) * .4, math.sin(a) * .4, e * D), (math.cos(a) * (R + .1), math.sin(a) * (R + .1), e * D), .13, KEYS[i], .09)
            a += math.pi / 8
            s(p, (math.cos(a) * R * .52, math.sin(a) * R * .52, e * D), (math.cos(a - math.pi / 8) * R, math.sin(a - math.pi / 8) * R, e * (D + .04)), .055, "white")
            s(p, (math.cos(a) * R * .52, math.sin(a) * R * .52, e * D), (math.cos(a + math.pi / 8) * R, math.sin(a + math.pi / 8) * R, e * (D - .04)), .055, "white")
        # a flower around the hub
        w = Wall(p, (-1, e * (D + .05)), (1, e * (D + .05))) if e < 0 else Wall(p, (1, e * (D + .05)), (-1, e * (D + .05)))
        for i in range(8):
            a = 2 * math.pi * (i + .5) / 8
            P = [(q * math.cos(a) - v * math.sin(a), q * math.sin(a) + v * math.cos(a)) for q, v in ((.3, -.12), (.95, -.36), (1.4, -.2), (1.4, .2), (.95, .36), (.3, .12))]
            w.plate(P, -.02 - .012 * (i % 2), .05 + .012 * (i % 2), ("coral", "blossom")[i % 2])
        c(p, .46, .2, (0, 0, e * (D + .08)), "hazard", 10, "z")
    for i in range(8):
        a = 2 * math.pi * (i + .5) / 8
        s(p, (math.cos(a) * (R + .14), math.sin(a) * (R + .14), -D), (math.cos(a) * (R + .14), math.sin(a) * (R + .14), D), .08, "white")
    for i in range(16):
        a = 2 * math.pi * (i + .5) / 16
        bx(p, (.17, .17, .12), (math.cos(a) * (R + .14), math.sin(a) * (R + .14), -D - .12), "glow_window", rot=(0, 0, math.degrees(a)))
    axle(c(r, .17, 3.7, (0, HY, 0), "steel_d", 8, "z"))
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(p, (math.cos(a) * R, math.sin(a) * R, -D - .02), (math.cos(a) * R, math.sin(a) * R, D + .02), .09, "steel_d")
        q = pivot(p, f"Anim_Cabin_{i}", (math.cos(a) * R, math.sin(a) * R, 0))
        k = KEYS[i]
        bx(q, (.2, .2, 1.0), (0, 0, 0), "white")
        rev(q, [(-.62, .7), (-.52, .7), (-.02, .1)], (0, 0, 0), k + " white", 8, lambda j, n: n % 2 if j else 1)
        rev(q, [(-1.72, .4), (-1.62, .54), (-1.02, .68), (-.96, .68), (-.96, .6), (-1.4, .52)], (0, 0, 0), k + " white wood", 8, lambda j, n: 2 if j > 3 else (1 if j == 2 or j == 1 and n % 2 else 0))
        for t in range(4):
            v = math.pi / 4 + t * math.pi / 2
            s(q, (math.cos(v) * .62, -1.0, math.sin(v) * .62), (math.cos(v) * .62, -.56, math.sin(v) * .62), .07, "white")
        bx(q, (.3, .16, .9), (.28 if i != 5 else .3, -1.3, 0), "wood")
        if i == 5:                                                      # the passenger
            bx(q, (.3, .4, .3), (0, -1.14, -.1), "wood")
            bx(q, (.28, .26, .26), (0, -.82, -.1), "wood")
            for e in (-1, 1):
                bx(q, (.1, .12, .06), (e * .13, -.68, -.1), "wood")
            bx(q, (.12, .1, .06), (0, -.86, -.24), "cream")
    # ---- legs, feet, braces
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (q * 3.5, .1, e * 1.62), (q * .1, HY, e * 1.5), .3, "white", .24)
            b(r, (.9, .3, .7), (q * 3.5, .15, e * 1.62), "concrete_l", 0)
        s(r, (-2.45, 2.62, e * 1.6), (2.45, 2.62, e * 1.6), .16, "coral", .2)
        c(r, .36, .34, (0, HY, e * 1.55), "coral", 8, "z")
    # ---- fence around the pit, the motor, a banner
    for e in (-1, 1):
        for x0, x1 in ((-4.75, -1.0), (1.0, 4.75)):
            for y in (.4, .85):
                s(r, (x0, y, e * 2.2), (x1, y, e * 2.2), .07, "white", .1)
        for i in range(10):
            x = (-4.75 + i * .75) if i < 5 else (1.75 + (i - 5) * .75)
            bx(r, (.16, 1.02, .07), (x, .51, e * 2.2), ("white", "white", "coral")[i % 3])
        for y in (.4, .85):
            s(r, (e * 4.75, y, -2.2), (e * 4.75, y, 2.2), .07, "white", .1)
        for i in range(5):
            bx(r, (.07, 1.02, .16), (e * 4.75, .51, -1.5 + i * .75), ("white", "coral")[i % 2])
        for i in range(2):                                              # the gate hangs open, nobody has to ask
            bx(r, (.1, 1.2, .1), ((-1.0, 1.0)[i], .6, e * 2.2), "coral")
    b(r, (1.2, .62, .8), (2.4, .33, .0), "mint", 0)
    c(r, .3, .3, (2.4, .66, -.38), "steel_d", 8, "z")
    w = Wall(r, (-4.7, -2.26), (4.7, -2.26))
    for a, t_ in ((-2.88, "A SEAT"), (2.88, "IS FREE")):
        w.box(a, .64, 3.3, .56, .1, "sky", .01)
        w.text(t_, a, .46, .23, "white", .075, .28, 1.75)
    # ---- ticket booth: striped tin roof, a window, one roll of tickets, full
    bw = sides(r, .62, .62, (-5.95, -1.0))
    b(r, (1.24, 1.0, 1.24), (-5.95, .5, -1.0), "coral", 0)
    b(r, (1.34, .1, 1.34), (-5.95, 1.04, -1.0), "white", 0)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(r, (.12, 1.1, .12), (-5.95 + e * .55, 1.6, -1.0 + q * .55), "white")
    b(r, (1.0, 1.02, 1.0), (-5.95, 1.58, -1.0), "sky", 0)
    stack(r, [rct(.68, .68, 2.12, 2, 2, (-5.95, -1.0)), rct(.95, .95, 2.14, 2, 2, (-5.95, -1.0)), rct(.95, .95, 2.26, 2, 2, (-5.95, -1.0)), rct(.12, .12, 2.95, 2, 2, (-5.95, -1.0))],
          "white hazard", lambda k, i: i % 2 if k > 0 else 0)
    ball(r, (-5.95, 3.02, -1.0), .13, "coral", 6)
    c(lit, .1, .16, (-5.95, 2.06, -1.72), "glow_window", 6)
    for w in bw[:2]:
        w.text("FREE", 0, .4, .2, "white", .014, .28, 1.55)
    # ---- balloons that nobody took home
    c(r, .16, .3, (6.0, .15, -1.1), "hazard", 6)
    for i, (x, y, z) in enumerate(((5.6, 2.5, -1.2), (6.3, 2.65, -.9), (6.05, 3.05, -1.3), (5.75, 2.95, -.7), (6.45, 3.15, -1.3))):
        s(r, (6.0, .25, -1.1), (x, y - .2, z), .03, "white")
        rev(r, [(-.34, .03), (-.12, .22), (.12, .27), (.3, .16), (.36, 0)], (x, y, z), KEYS[i + 1], 5)
    # ---- collision: everything the cabins sweep below 3 m
    col(r, "Wheel", (9.6, 3, 4.5), (0, 1.5, 0))
    col(r, "Booth", (1.5, 2.4, 1.5), (-5.95, 1.2, -1.0))
    col(r, "Balloons", (.5, 1, .5), (6.0, .5, -1.1))
    NOTES["Place_FerrisWheel"] = ("Anim_Wheel turns around z, pivot at the hub (0, 8.3, 0). Anim_Cabin_0..7 are its children with the pivot at the hanging point (radius 5.95, 45 degrees apart, 0 at +x): "
                                  "turn them back by the angle of the wheel. Cabins clear the ground by 0.6 m. Not walkable inside the fence (9.6 x 4.5 m), a paved strip runs around it.")


# ================================================================ bakery

PRETZEL = [(-.8, -.72, -.26), (-.42, -.3, -.24), (0, .02, -.16), (.24, .34, 0), (.5, .74, 0), (.9, .96, 0), (1.3, .74, 0), (1.44, .22, 0), (1.26, -.38, 0), (.74, -.86, 0), (0, -1.05, 0)]


def pretzel(r, k, key="rust_l"):
    """Faces -z, middle at the origin."""
    left = [(-x, y, z if j > 2 else -z * (1 if j < 2 else 1.0)) for j, (x, y, z) in enumerate(PRETZEL)]
    left[0], left[1], left[2] = (.8, -.72, -.26), (.42, -.3, -.12), (0, .02, .2)
    P = PRETZEL + left[::-1][1:]
    n = len(P)
    rad = [(.1, .15, .19, .19, .2, .22, .24, .25, .27, .3, .33)[min(i, n - 1 - i)] for i in range(n)]
    ttube(r, [tuple(q * k for q in v) for v in P], [q * k for q in rad], key, 7)
    skin(r, [([(x0 * k, y0 * k, z0 * k), (x1 * k, y1 * k, z0 * k), (x2 * k, y2 * k, z0 * k), (x3 * k, y3 * k, z0 * k)], "cream", (0, 0, -1))      # the split in the thick part
             for x0, y0, x1, y1, x2, y2, x3, y3, z0 in ((-.6, -.92, 0, -1.12, 0, -.98, -.5, -.82, -.345), (0, -1.12, .6, -.92, .5, -.82, 0, -.98, -.345))])
    g = random.Random(4)
    for i in range(3, n - 3):                                           # salt
        x, y, z = P[i]
        for q in range(2):
            t = g.uniform(.05, .14) * (1 if q else -1)
            bx(r, (.11 * k, .11 * k, .09 * k), ((x + t) * k, (y + g.uniform(-.13, .13)) * k + .02, (z - rad[i] * .93) * k), "white", rot=(0, 0, g.uniform(0, 80)))


def loaf(r, x, y, z, L=.5, key="wood", yaw=0.0, h=.2):
    b(r, (L, h, L * .5), (x, y + h / 2 - .01, z), key, 0, taper=.72, rot_y=yaw)


@place("Place_Bakery", (12, 8, 10), 5000, "brass>hazard canvas>cream iron>wood_d")
def bakery(r):
    """The roof is the colour of crust and the oven has never gone out. Every loaf of the day is given to the pigeons at six."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Oven")
    g = random.Random(8)
    X, Z, H, T = 5.2, 4.1, 3.2, .3
    flat(fl, tiles(-X, X, -Z, Z, 13, 10, lambda i, j: "wood_l" if (i + j) % 2 else "cream") + [(rect(1.3, 3.5, -4.85, -Z), "concrete_l"), (rect(-5.9, -X, .4, 2.4), "concrete_l")])
    f, loc = house(r, ws, ww, X, Z, H, T, "cream hazard white", dict(S=[(-2.2, 4.4, 1.12, 2.5)], W=[(-1.9, 1.8, 1.2, 2.4)], N=[(-3.4, 1.4, 1.9, 2.7), (-.6, 1.4, 1.9, 2.7)], E=[(-1.9, 1.8, 1.2, 2.4)]),
                   dict(S=[(2.4, 2.0, 2.5)], W=[(1.4, 1.8, 2.4)]), dkey="wood_d", bars=2)
    for nm, up in (("S", ws), ("W", ww)):                              # white corner boards and a line of tiles
        w = f[nm].on(up)
        w.box(0, 2.98, 2 * w.L / 2 + .04, .16, .1, "white", .03)
    # ---- awning with the only advertisement
    n, z0, z1 = 10, -Z - .15, -Z - .82
    A = [([(-4.7 + 5.0 * i / n, 2.92, z0), (-4.7 + 5.0 * (i + 1) / n, 2.92, z0), (-4.7 + 5.0 * (i + 1) / n, 2.5, z1), (-4.7 + 5.0 * i / n, 2.5, z1)], "white" if i % 2 else "coral") for i in range(n)]
    skin(ws, [(P, k, (0, 1, -.5)) for P, k in A])
    skin(ws, [([(x, y - .03, z) for x, y, z in P], "cream", (0, -1, .5)) for P, k in A[:1]] + [([(-4.7, 2.89, z0), (.3, 2.89, z0), (.3, 2.47, z1), (-4.7, 2.47, z1)], "cream", (0, -1, .5))][1:])
    w = Wall(ws, (-4.7, z1), (.3, z1))
    w.box(0, 2.33, 5.0, .4, .05, "coral", .02)
    w.text("STILL WARM", 0, 2.19, .2, "white", .06, .28, 1.6)
    for e in (-4.66, .26):
        s(ws, (e, 2.2, z0 + .04), (e, 2.3, z1), .05, "white")
    # ---- a roof like a loaf: baked courses, the crown scored three times
    def crust(t, o):
        q = math.sin(t * math.pi / 2)
        k = math.cos(t * math.pi / 2) ** .8
        return rct(2.9 + 3.0 * k + o, 1.9 + 3.05 * k + o, H - .03 + 1.75 * q, 6, 5)
    stack(top, [rct(5.6, 4.6, H - .06, 1, 1), rct(5.6, 4.6, H + .02, 1, 1)], "wood_d")
    skin(top, [([(x, H + 1.744, z) for x, z in rect(-2.88, 2.88, -1.88, 1.88)], "wood", (0, 1, 0))])
    courses(top, dict(n=5, f=crust), "wood_d wood wood_l wood_l wood rust_l", 21, 0, .07)
    skin(top, [([(x - .16, H + 1.758, -1.5), (x + .16, H + 1.758, -1.5), (x + .5, H + 1.758, 1.5), (x + .18, H + 1.758, 1.5)], "canvas", (0, 1, 0)) for x in (-1.9, 1.5)])
    q = turned(top, (-.35, 6.38, .1), rot=(12, 38, 0))
    pretzel(q, 1.28)
    b(top, (2.4, .2, 1.1), (-.35, H + 1.78, .1), "wood_d", 0, rot_y=38)
    for e in (-1, 1):
        s(q, (e * .85, -1.6, .1), (e * .85, -1.05, .1), .12, "wood_d")
        s(q, (e * .6, -1.7, .75), (e * .95, .1, .2), .08, "wood_d")
    # chimney over the oven
    b(top, (1.0, 2.5, 1.0), (3.75, 4.9, 2.7), "coral_d", 0)
    b(top, (1.2, .18, 1.2), (3.75, 6.1, 2.7), "white", 0)
    c(top, .26, .4, (3.75, 6.35, 2.7), "coral", 7, r2=.2)
    # ---- inside: the oven
    b(r, (2.5, 1.5, 2.1), (3.75, .75, 2.85), "coral_d coral_d coral", 0)
    stack(r, [rct(1.25, 1.05, 1.5, 1, 1, (3.75, 2.85)), rct(1.05, .85, 2.0, 1, 1, (3.75, 2.85)), rct(.6, .55, 2.35, 1, 1, (3.75, 2.85))], "coral white coral", lambda k, i: 0)
    b(r, (.8, .8, .8), (3.75, 2.6, 2.85), "coral_d", 0)
    w = Wall(r, (2.5, 1.8), (5.0, 1.8))
    w.poly(arch(0, .72, 1.0, 1.2, 0, 6), .02, "iron")
    w.on(lit).poly(arch(0, .76, 1.0, 1.2, -.12, 6), .034, "glow_amber")
    w.band(arch(0, .72, 1.0, 1.2, 0, 6), arch(0, .72, 1.0, 1.2, .16, 6), -.03, .08, "white")
    w.box(0, .66, 1.7, .1, .4, "concrete_l", .1)
    w.many([(rc(-.9 + .45 * (i % 5), .16 + .22 * (i // 5), .38, .16), "coral") for i in range(10) if i != 7], .014)
    col(r, "Oven", (2.5, 2.4, 2.1), (3.75, 1.2, 2.85))
    s(r, (2.3, .02, 2.6), (2.16, 2.2, 3.7), .06, "wood_l")             # peel against the wall
    b(r, (.36, .5, .05), (2.17, 2.3, 3.74), "wood_l", 0)
    # the shop in front, the bakehouse behind it
    h = Home(globals(), r, "cream white cream", "wood_d")
    h.wall("z", -.5, -X + T / 2, X - T / 2, [(2.3, 1.7)])
    # counter in the shop window, wares on it
    b(r, (3.8, .84, .7), (-2.4, .43, -1.75), "sky", 0)
    b(r, (4.0, .1, .86), (-2.4, .9, -1.75), "white", 0)
    Wall(r, (-4.3, -2.1), (-.5, -2.1)).many([(rc(-1.42 + .95 * i, .44, .7, .5), "white") for i in range(4)], .014)
    col(r, "Counter", (4.0, 1, .86), (-2.4, .5, -1.75))
    for i in range(7):
        loaf(r, -4.1 + i * .42, .95, -1.75 + (.16 if i % 2 else -.14), .44, ("wood", "wood_l", "rust_l")[i % 3], g.uniform(-30, 30), .2)
    rev(r, [(.95, .3), (1.0, .3), (1.04, .06), (1.2, .05), (1.24, .26), (1.36, .24), (1.38, 0)], (-.85, 0, -1.75), "white blossom", 10, lambda k, i: 1 if k in (3, 4, 5) else 0)
    bx(r, (.1, .1, .1), (-.85, 1.42, -1.75), "coral")
    # shelves of bread along the far wall
    inN = Wall(r, (-X, Z - T / 2), (X, Z - T / 2))
    ys = rack(r, inN, -1.5, 5.6, 1.8, .5, 3)
    for j, y in enumerate(ys[:-1]):
        for i in range(9 - j):
            x = -4.05 + i * .62 + j * .2
            loaf(r, x, y + .03, Z - T / 2 - .27, (.5, .42, .56)[(i + j) % 3], ("wood_l", "rust_l", "wood")[(i * 2 + j) % 3], g.uniform(-8, 8), .24 if j else .28)
    col(r, "Shelf", (5.6, 1.8, .6), (-1.5, .9, 3.66))
    # dough on the table, flour everywhere
    box_table(r, -1.6, 1.5, 2.2, 1.0)
    for i in range(3):
        b(r, (.4, .16, .4), (-2.3 + i * .6, .87, 1.45 + .12 * (i % 2)), "white", 0, taper=.7, rot_y=i * 25)
    c(r, .07, .62, (-.8, .87, 1.75), "wood", 6, "x")
    flat(fl, [(blot(-1.0, .5, .6, 3), "white"), (blot(.9, 1.6, .4, 5), "white")], .034)
    for i, (x, z) in enumerate(((4.6, .9), (4.62, .25), (4.05, .6))):
        b(r, (.5, .72 - .1 * (i % 2), .46), (x, .36 - .05 * (i % 2), z), "canvas white cream", .05, taper=.8, rot_y=i * 17)
    col(r, "Sacks", (1.1, .8, 1.2), (4.45, .4, .55))
    # baskets with baguettes at the door
    for x in (4.2,):
        c(r, .28, .55, (x, .28, -4.62), "wood_l", 7, r2=.34)
        for i in range(4):
            s(r, (x + .1 * math.cos(i * 1.6), .3, -4.62 + .1 * math.sin(i * 1.6)), (x + .24 * math.cos(i * 1.6), 1.1 + .1 * (i % 2), -4.62 + .24 * math.sin(i * 1.6)), .11, "rust_l")
    NOTES["Place_Bakery"] = "Entrances: south x 2.4 (2.0 m), west z 1.4 (1.8 m). Free spots for boxes (x, z, yaw): (4.3, -2.9, 0), (-4.3, -3.0, 90), (0.9, 2.7, 180). Counter, table, oven, shelf are built in; a wall at z -0.5 with a door at x 2.3 (1.7 m) parts shop and bakehouse. Smoke may rise from (3.75, 6.6, 2.7)."


# ================================================================ cinema

@place("Place_Cinema", (14, 9, 12), 5000)
def cinema(r):
    """One film, one house, twenty-four reserved seats."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Screen")
    X, Z, H, T, AZ = 6.4, 4.95, 3.9, .3, .6
    ZS, ZN = AZ - Z, AZ + Z
    flat(fl, planks(-X, X, ZS, ZN, 5, ("wood_d", "leather", "wood_d"), .8, "x") + [(rect(-2.4, 2.4, -5.9, ZS), "cream"), (rect(-7.0, -X, -3.6, -1.6), "cream")])
    flat(fl, [(rect(-.72, .72, ZS, 4.38), "poppy"), (rect(-6.2, -.72, -3.3, -2.1), "poppy")], .034)
    flat(fl, [(rect(-1.1 + .75 * i, -.55 + .75 * i, -5.7, -5.2), "poppy") for i in range(3)], .034)
    f, loc = house(r, ws, ww, X, Z, H, T, "cream petrol_l petrol", None, dict(S=[(0, 2.6, 2.6)], W=[(-2.6, 1.8, 2.4)]), dkey="hazard", base="petrol", at=(0, AZ))
    # ---- stepped front with fins
    S = f["S"].on(ws)
    y = H - .1
    for a, w_, h, o in ((0, 13.7, 4.6, 0), (0, 10.6, 5.5, .06), (0, 7.4, 6.6, .12)):
        S.plate([(-w_ / 2, y), (w_ / 2, y), (w_ / 2, h), (-w_ / 2, h)], -.34 - o, .02 + o, "petrol_l")
        S.box(0, h + .06, w_ + .16, .14, .6 + 2 * o, "cream", -.15)
    for e in (-1, 1):
        for i, a in enumerate((2.1, 2.7, 3.3)):
            S.plate([(e * a - .1, 4.1), (e * a + .1, 4.1), (e * a + .1, 6.3 - .3 * i), (e * a - .1, 6.3 - .3 * i)], .1, .26, "cream")
        S.poly([(e * 4.4 - .5, 4.2), (e * 4.4 + .5, 4.2), (e * 4.4 + .5, 5.3), (e * 4.4 - .5, 5.3)], .078, "petrol")
        # posters: tonight HOME, tomorrow HOME
        a = e * 4.35
        S.box(a, 2.05, 1.7, 2.0, .1, "hazard", .04)
        S.poly(rc(a, 2.05, 1.5, 1.8), .104, "sky" if e < 0 else "poppy")
        S.disc(a + .3, 2.55, .22, .116, "hazard", 8)
        S.many([([(a - .75, 1.15), (a + .75, 1.15), (a + .75, 1.5), (a, 1.66), (a - .75, 1.45)], "petrol")], .116)
        S.many([(rc(a - .1, 1.8, .6, .44), "cream"), ([(a - .5, 2.02), (a + .3, 2.02), (a - .1, 2.38)], "poppy" if e < 0 else "petrol")], .128)
        S.quad(a - .1, 1.72, .16, .28, .14, "hazard")
    # tower with the name from top to bottom
    S.plate([(-1.1, 4.0), (1.1, 4.0), (1.1, 8.5), (-1.1, 8.5)], -.5, .7, "poppy")
    S.plate([(-.8, 8.44), (.8, 8.44), (.5, 8.95), (-.5, 8.95)], -.4, .6, "cream")
    S.box(0, 8.5, 2.4, .14, 1.36, "cream", .1)
    for i, ch in enumerate("CINEMA"):
        S.text(ch, 0, 7.66 - i * .7, .33, "cream", .72, .26)
    for e in (-1, 1):
        for i in range(8):
            S.box(e * .9, 4.35 + i * .55, .14, .14, .1, "glow_window", .74)
    # marquee
    C_ = [(-3.1, 0), (-2.3, 1.22), (2.3, 1.22), (3.1, 0)]
    zf = S.at(0, 0, 0)[2]
    extr(ws, [(x, zf - o) for x, o in C_], 2.86, 4.02, "white")
    for y0, y1 in ((2.76, 2.9), (3.98, 4.12)):
        extr(ws, [(x * 1.03, zf - o * 1.05) for x, o in C_], y0, y1, "poppy")
    M = Wall(ws, (-2.3, zf - 1.22), (2.3, zf - 1.22))
    M.text("NOW SHOWING", 0, 3.6, .17, "petrol", .014, .28, 1.75)
    M.text("HOME", 0, 2.98, .32, "poppy", .014, .3, 1.75)
    for p0, p1 in (((-3.1, zf), (-2.3, zf - 1.22)), ((2.3, zf - 1.22), (3.1, zf))):
        q = Wall(ws, p0, p1)
        q.text("HOME", 0, 3.2, .22, "poppy", .014, .28, 1.45)
    for i in range(11):
        M.box(-2.2 + .44 * i, 4.05, .12, .1, .1, "glow_window", .1)
    # ---- barrel roof
    n, HB, RB = 8, H - .02, 1.75
    G = [[(-math.cos(math.pi * i / n) * 6.75, HB + math.sin(math.pi * i / n) * RB, ZS + .2 + (ZN + .1 - ZS) * j / 6) for j in range(7)] for i in range(n + 1)]
    shell(top, G, lambda i, j: .16, "petrol_l petrol cream", lambda p, i, j: {"top": (i + j) % 2 if (i * 3 + j) % 5 == 0 else 0, "low": 2, "rim": 1}[p])
    N = f["N"].on(top)
    N.slab(.28, [([(-6.6, H - .1)] + [(-math.cos(math.pi * i / n) * 6.6, HB + math.sin(math.pi * i / n) * (RB - .1)) for i in range(n + 1)] + [(6.6, H - .1)], 0, 0, 0)], "cream")
    for j in (1, 3, 5):
        z = ZS + .2 + (ZN + .1 - ZS) * j / 6
        tube(top, [(-math.cos(math.pi * i / n) * 6.76, HB + .03 + math.sin(math.pi * i / n) * RB, z) for i in range(n + 1)], .09, "cream", 4)
    b(top, (1.4, .7, 1.4), (2.4, 5.7, 2.4), "cream", 0)
    b(top, (1.6, .12, 1.6), (2.4, 6.08, 2.4), "petrol", 0)
    # ---- the hall: stage, picture, curtain
    b(r, (12.4, .38, 1.0), (0, .19, ZN - .65), "wood", 0)
    I = Wall(r, (-X, ZN - T / 2), (X, ZN - T / 2))
    I.box(0, 2.15, 7.4, 3.0, .12, "petrol", .06)
    I.on(lit).quad(0, 2.15, 7.0, 2.6, .134, "glow_white")
    I.many([([(-3.5, .85), (3.5, .85), (3.5, 1.5), (1.2, 1.9), (-.8, 1.7), (-3.5, 1.35)], "mint")], .15)
    I.many([(rc(.6, 2.15, 1.5, 1.0), "cream"), ([(-.4, 2.6), (1.6, 2.6), (.6, 3.3)], "poppy"), ([(.45, .85), (1.0, .85), (.72, 1.66), (.52, 1.66)], "cream")], .164)
    I.many([(rc(.6, 1.98, .34, .66), "hazard"), (rc(.1, 2.25, .3, .3), "sky"), (rc(1.1, 2.25, .3, .3), "sky")], .178)
    I.disc(-2.2, 2.75, .34, .15, "hazard", 9)
    for e in (-1, 1):
        for i in range(4):
            I.box(e * (3.85 + i * .5), 2.0, .48, 3.3, .3 + .16 * (i % 2), ("poppy", "poppy_d")[i % 2], .3)
    I.box(0, 3.78, 11.8, .3, .7, "poppy_d", .34)
    I.box(0, 3.62, 11.8, .1, .74, "hazard", .34)
    # ---- the seats, a card on each
    for z in (-1.55, .55, 2.65):
        for e in (-1, 1):
            bx(r, (3.36, .3, .4), (e * 2.7, .16, z), "petrol")
            for i in range(4):
                x = e * (1.44 + .84 * i)
                bx(r, (.74, .16, .56), (x, .38, z + .06), "poppy")
                bx(r, (.74, .66, .14), (x, .74, z - .26), "poppy")
                if (i, e, z) != (1, -1, .55):
                    skin(r, [([(x - .16, .476, z - .04), (x + .16, .476, z - .04), (x + .16, .476, z + .16), (x - .16, .476, z + .16)], "white", (0, 1, 0))])
            for q in (1.0, 4.4):
                bx(r, (.1, .72, .6), (e * q, .36, z), "hazard")
            col(r, "Seats", (3.5, 1.1, .7), (e * 2.7, .55, z))
    c(r, .11, .24, (-2.28, .57, .6), "white", 6, r2=.15)                  # somebody was here
    c(r, .13, .08, (-2.28, .71, .6), "hazard", 6)
    # popcorn cart
    b(r, (1.3, .8, .8), (5.2, .62, -3.6), "poppy", 0)
    b(r, (1.1, .7, .64), (5.2, 1.36, -3.6), "sky", 0)
    b(r, (1.0, .3, .56), (5.2, 1.16, -3.6), "hazard", 0)
    b(r, (1.4, .12, .9), (5.2, 1.76, -3.6), "poppy", 0)
    for e in (-1, 1):
        c(r, .3, .08, (5.2 + e * .42, .3, -4.04), "hazard", 8, "z")
    col(r, "Cart", (1.4, 1.8, 1.0), (5.2, .9, -3.6))
    col(r, "Stage", (12.6, .9, 1.0), (0, .45, ZN - .65))
    NOTES["Place_Cinema"] = "Entrances: south x 0 (2.6 m), west z -2.6 (1.8 m). Middle aisle 1.9 m, side aisles 1.8 m, 1.4 m between the rows. Free spots for boxes (x, z, yaw): (2.9, -3.6, 0), (-3.2, -3.7, 0), (5.6, 3.6, 180). Light_Screen glows, it stays on."


# ================================================================ fire station

def cat(r, x, y, z, yaw=0.0, key="iron"):
    """Asleep, rolled up."""
    q = turned(r, (x, y, z), yaw)
    b(q, (.5, .2, .36), (0, .1, 0), key, 0, taper=.7)
    b(q, (.2, .17, .2), (.2, .16, -.14), key, 0)
    for e in (-1, 1):
        bx(q, (.05, .08, .05), (.2 + e * .06, .27, -.14), key)
    s(q, (-.2, .06, .1), (.1, .05, -.24), .07, key)


def engine(r, x, z):
    """Fire engine from before the wall, its nose to -z. 6 m long."""
    q = turned(r, (x, 0, z))
    bx(q, (1.7, .22, 5.8), (0, .56, .1), "iron")
    for zz in (-1.9, 1.7):
        for e in (-1, 1):
            c(q, .48, .32, (e * .86, .48, zz), "rubber", 10, "x")
            c(q, .26, .36, (e * .86, .48, zz), "white", 8, "x")
            b(q, (.44, .14, 1.24), (e * .9, 1.0, zz), "poppy", 0)
    b(q, (1.16, .74, 1.5), (0, 1.03, -2.1), "poppy", .06)                 # bonnet
    b(q, (.96, .7, .1), (0, 1.02, -2.87), "steel_l", 0)
    bx(q, (1.9, .2, .14), (0, .56, -2.86), "steel_l")
    for e in (-1, 1):
        c(q, .16, .16, (e * .72, 1.24, -2.72), "brass", 8, "z")
        c(q, .13, .18, (e * .72, 1.24, -2.73), "white", 8, "z")
    b(q, (1.9, .84, 1.4), (0, 1.08, -.72), "poppy", 0)                   # open cab: windscreen, bench, wheel
    b(q, (1.8, .62, .07), (0, 1.8, -1.36), "sky", 0, rot=(12, 0, 0))
    bx(q, (1.9, .08, .1), (0, 2.12, -1.3), "white")
    b(q, (1.7, .5, .2), (0, 1.7, -.1), "leather", 0)
    hoop(q, .2, .03, (-.45, 1.68, -.95), "iron", 8, 3, "z")
    b(q, (2.0, 1.1, 2.9), (0, 1.22, 1.5), "poppy", 0)                    # body with shutters
    bx(q, (2.06, .12, 2.96), (0, 1.8, 1.5), "white")
    for e in (-1, 1):
        w = Wall(q, (-1.0, 2.9), (-1.0, .1)) if e < 0 else Wall(q, (1.0, .1), (1.0, 2.9))
        for i in range(3):
            w.quad(-.92 + .92 * i, 1.24, .76, .78, .014, "steel_l")
        w.quad(0, .78, 2.7, .1, .014, "brass")
    for e in (-1, 1):                                                   # ladder on top
        s(q, (e * .32, 2.14, -1.5), (e * .32, 2.14, 3.05), .09, "wood_l", .12)
    for i in range(9):
        s(q, (-.32, 2.14, -1.2 + i * .5), (.32, 2.14, -1.2 + i * .5), .06, "wood_l")
    for zz in (.4, 2.6):
        bx(q, (.9, .24, .1), (0, 1.97, zz), "iron")
    c(q, .36, .5, (0, 1.3, 3.05), "canvas", 10, "x")                     # hose reel
    c(q, .1, .7, (0, 1.3, 3.05), "brass", 6, "x")
    rev(q, [(0, .17), (.08, .12), (.2, .09), (.24, 0)], (.66, 2.16, -1.0), "brass", 7)
    s(q, (.66, 1.4, -1.0), (.66, 2.2, -1.0), .05, "brass")
    col(r, "Engine", (2.2, 2.2, 6.2), (x, 1.1, z + .1))
    cat(r, x + .05, 1.39, z - 2.1, 30)


@place("Place_FireStation", (14, 9, 11), 5000, "coral>coral_d iron>rubber leather>wood canvas>cream steel>concrete_l steel_l>concrete_l brass>hazard")
def firestation(r):
    """There has never been a fire here. The brass is polished, the cat has got used to the warm bonnet."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    X, Z, H, T, AZ = 6.6, 4.8, 3.6, .3, .3
    ZS, ZN, XM = AZ - Z, AZ + Z, 2.4
    flat(fl, tiles(-X, XM, ZS, ZN, 7, 7, lambda i, j: ("concrete_l", "white")[(i + j) % 2]) + planks(XM, X, ZS, ZN, 2, ("wood_l", "wood"), .8, "z")
         + [(rect(-4.6, .4, -5.4, ZS), "concrete_l"), (rect(3.4, 5.4, -5.1, ZS), "concrete_l"), (rect(-6.98, -X, 1.9, 3.9), "concrete_l")])
    flat(fl, [(rect(-2.1 + e * 1.5 - .07, -2.1 + e * 1.5 + .07, -5.3, 3.6), "hazard") for e in (-1, 1)], .034)
    f, loc = house(r, ws, ww, X, Z, H, T, "white coral_d cream", dict(W=[(-2.6, 1.7, 1.3, 2.7), (.0, 1.7, 1.3, 2.7)], N=[(-4.2, 1.6, 1.8, 2.8), (4.4, 1.6, 1.6, 2.7)], E=[(-2.4, 1.6, 1.2, 2.5), (.6, 1.6, 1.2, 2.5)]),
                   dict(S=[(-2.1, 4.2, 3.2), (4.4, 1.8, 2.4)], W=[(2.9, 1.8, 2.4)]), dkey="white", at=(0, AZ))
    for nm, up in (("S", ws), ("W", ww)):                               # corner stones, bricks that show
        w = f[nm].on(up)
        L = w.L / 2
        for e in (-1, 1):
            for i in range(5):
                w.box(e * (L - (.2 if i % 2 else .28)), 1.24 + i * .5, .4 if i % 2 else .56, .4, .08, "white", .02)
    wb = f["W"].on(ww)
    wb.many([(rc(loc("W", 3.9) + 1.0 * i - .4, 3.15 + .16 * (i % 2), .4, .13), "coral") for i in range(8)], .014)
    # ---- gate leaves, folded back against the wall
    S = f["S"]
    for a, w_ in ((-5.35, 1.9), (1.15, 1.9)):
        for y0, y1, q in ((.06, .97, S), (1.06, 3.1, S.on(ws))):
            q.box(a, (y0 + y1) / 2, w_, y1 - y0, .1, "poppy", .04)
            for e in (-1, 1):
                q.box(a + e * (w_ / 2 - .06), (y0 + y1) / 2, .12, y1 - y0, .06, "white", .1)
        S.on(ws).many([(rc(a + e * .4, 2.3, .6, .9), "sky") for e in (-1, 1)], .104)
    # ---- stepped gable with the name
    G = S.on(ws)
    G.slab(.34, [([(-6.75, H - .1), (2.55, H - .1), (2.55, 4.5), (1.7, 4.5), (1.7, 5.2), (.75, 5.2), (.75, 5.9), (-.2, 5.9), (-.2, 6.5), (-4.0, 6.5), (-4.0, 5.9), (-4.95, 5.9), (-4.95, 5.2), (-5.9, 5.2), (-5.9, 4.5), (-6.75, 4.5)], 0, 0, 0)], "coral_d")
    for a, w_, y in ((-2.1, 3.96, 6.5), (-4.5, .98, 5.9), (.28, .98, 5.9), (-5.45, .98, 5.2), (1.25, .98, 5.2), (-6.35, .96, 4.5), (2.15, .96, 4.5)):
        G.box(a, y + .06, w_, .14, .5, "white")
    G.box(-2.1, 3.62, 9.4, .14, .42, "white")
    G.text("FIRE", -2.1, 4.9, .66, "white", .185, .28, 1.6)
    G.box(-2.1, 4.22, 5.0, .62, .1, "white", .18)
    G.text("FIRES SO FAR: 0", -2.1, 4.08, .18, "poppy", .244, .28, 1.65)
    # ---- roofs: slate over the hall, a terrace over the watch room
    R_ = ("roof", "roof_d", "roof", "roof", "roof_d")
    for e in (-1, 1):
        a, d_ = (-7.0, -2.1) if e < 0 else (2.7, -2.1)
        A, B_ = ((a, H, ZN + .3), (a, H, ZS + .16)) if e < 0 else ((a, H, ZS + .16), (a, H, ZN + .3))
        slope(top, A, B_, (d_, 5.9, B_[2]), (d_, 5.9, A[2]), 6, 7, R_, 11 + e, .07, "roof_d", .15)
        s(top, (a, H - .02, ZS + .16), (a, H - .02, ZN + .3), .14, "white", .2)
    s(top, (-2.1, 5.94, ZS + .16), (-2.1, 5.94, ZN + .3), .2, "white", .16)
    N = f["N"].on(top)
    N.slab(.3, [([(-2.6, H - .1), (6.75, H - .1), (6.75, H), (2.1, 5.78), (-2.6, H)], 0, 0, 0)], "coral_d")
    b(top, (4.3, .16, 10.1), (4.72, H + .08, AZ - .02), "white", 0)
    b(top, (4.0, .1, 9.6), (4.74, H + .18, AZ), "concrete_l", 0)
    for x0, z0, x1, z1 in ((2.75, ZS - .05, 6.75, ZS - .05), (6.72, ZS - .05, 6.72, 2.2)):
        for y in (.5, .95):
            s(top, (x0, H + y, z0), (x1, H + y, z1), .06, "white", .08)
        for i in range(5):
            bx(top, (.08, 1.0, .08), (x0 + (x1 - x0) * i / 4, H + .5, z0 + (z1 - z0) * i / 4), "white")
    for x, z, k in ((3.6, -2.6, "hazard"), (5.0, -2.6, "sky")):         # deck chairs of the watch
        q = turned(top, (x, H + .2, z), 30)
        b(q, (.6, .06, .9), (0, .34, 0), k, 0, rot=(-14, 0, 0))
        b(q, (.6, .06, .9), (0, .7, .62), k, 0, rot=(-58, 0, 0))
        for e in (-1, 1):
            s(q, (e * .3, .0, -.3), (e * .3, .8, .7), .06, "wood_l")
            s(q, (e * .3, .0, .6), (e * .3, .5, -.3), .06, "wood_l")
    # ---- hose tower
    TX, TZ = 5.2, 3.6
    b(top, (2.5, 4.4, 2.5), (TX, 5.6, TZ), "coral_d", 0)
    for y in (4.6, 7.75):
        b(top, (2.7, .16, 2.7), (TX, y, TZ), "white", 0)
    ts = sides(top, 1.25, 1.25, (TX, TZ))
    for w in ts[:2]:
        w.poly(arch(0, 5.2, 6.7, 1.1, 0, 6), .02, "roof_d")
        w.band(arch(0, 5.2, 6.7, 1.1, 0, 6), arch(0, 5.2, 6.7, 1.1, .14, 6), -.03, .1, "white")
        w.box(0, 6.95, 1.08, .1, .24, "wood_l", .08)
        for i, h in enumerate((1.7, 2.3, 1.4)):                         # hoses hung up to dry, for form's sake
            w.box(-.3 + i * .3, 6.95 - h / 2, .15, h, .06, ("canvas", "white", "canvas")[i], .1 + .02 * i)
            w.box(-.3 + i * .3, 6.95 - h, .12, .12, .1, "brass", .1 + .02 * i)
    stack(top, [rct(1.6, 1.6, 7.8, 3, 3, (TX, TZ)), rct(1.6, 1.6, 7.9, 3, 3, (TX, TZ)), rct(.9, .9, 8.4, 3, 3, (TX, TZ)), rct(.05, .05, 8.95, 3, 3, (TX, TZ))], "roof roof_d white", lambda k, i: 2 if k < 1 else (i + k) % 2)
    # ---- the hall
    engine(r, -2.1, .1)
    I = Wall(r, (-X, ZN - T / 2), (X, ZN - T / 2))
    I.box(-3.6, 1.75, 3.6, .14, .12, "wood_l", .05)
    for i in range(5):                                                  # five coats, five helmets
        a = -5.0 + i * .7
        I.plate([(a - .12, 1.7), (a + .12, 1.7), (a + .27, .75), (a - .27, .75)], .02, .2, "hazard" if i != 3 else "roof")
        I.box(a, 1.02, .5, .08, .22, "white", .11)
        c(r, .17, .14, (a, 1.93, ZN - T / 2 - .16), "poppy", 7, r2=.09)
        c(r, .23, .04, (a, 1.86, ZN - T / 2 - .2), "poppy", 7)
        for e in (-1, 1):
            I.box(a + e * .1, .16, .14, .3, .28, "rubber", .2)
    c(r, .06, 3.5, (1.3, 1.75, 3.9), "brass", 7)
    c(r, .62, .1, (1.3, .05, 3.9), "poppy", 10)
    c(r, .3, .12, (1.3, .06, 3.9), "white", 8)
    col(r, "Pole", (.3, 3, .3), (1.3, 1.5, 3.9))
    # ---- the watch room
    inn = group(r, "Inner_1")
    w = Wall(inn, (XM, ZN - T / 2), (XM, ZS + T / 2))
    a_ = lambda z: AZ - z
    w.solid(None, -w.L / 2, w.L / 2, 2.8, .2, "cream white white", [(a_(.2) - 1.0, a_(.2) + 1.0, 0, 2.3)], tones=(0, 1, 2))
    doorway(w, w, a_(.2), 2.0, 2.3, "poppy", .34, .16, None)
    for z, L in ((-2.7, 3.2), (3.15, 3.4)):
        w.box(a_(z), .5, L, .1, .26, "poppy")
    wallcol(r, "x", XM, ZS, ZN, 2.8, [(.2, 2.0)], .2, "Inner")
    h = Home(globals(), r, "cream white white", "poppy", 2.7)
    h.wall("z", 1.75, XM + .1, X - T / 2, [(3.45, 1.6)])
    h.kitchen(6.1, -2.55, 90, 1.5, "white", "wood_l", "iron", "steel_l")
    b(r, (1.0, .5, 2.1), (5.85, .27, 3.7), "wood wood white", 0)          # bed, made
    b(r, (1.04, .14, 1.4), (5.85, .55, 3.35), "sky", 0)
    b(r, (.7, .16, .4), (5.85, .58, 4.45), "white", 0)
    col(r, "Bed", (1.0, .7, 2.1), (5.85, .35, 3.7))
    box_table(r, 5.95, -.7, .9, 1.8, .8, "wood_l", "wood")
    seat(r, 5.1, -.7, 90, "wood")
    b(r, (.34, .16, .3), (5.95, .87, -1.1), "poppy", 0, taper=.7)          # the telephone under its glass
    b(r, (.44, .4, .44), (5.95, 1.0, -.2), "white", 0)
    b(r, (.3, .1, .4), (5.9, .85, -.7), "poppy", 0)
    # lamp over the gate
    s(ws, (-2.1, 3.42, S.at(0, 0)[2]), (-2.1, 3.42, S.at(0, 0, .5)[2]), .06, "iron")
    c(ws, .13, .2, (-2.1, 3.34, S.at(0, 0, .5)[2]), "glow_red", 7)
    NOTES["Place_FireStation"] = ("Entrances: gate south x -2.1 (4.2 m), south x 4.4 (1.8 m), west z 2.9 (1.8 m), inner door x 2.4 z 0.2 (2.0 m), from there to the bunk room z > 1.8 a door at x 3.45 (1.6 m). Around the engine 3.2 m left, 3.3 m right, 1.6 m behind. "
                                  "Free spots for boxes (x, z, yaw): (-5.6, -3.4, 90), (1.5, -3.5, 270), (3.3, 4.2, 180).")


# ================================================================ three houses in a row

@place("Place_RowHouses", (18, 9, 9), 5000, "petrol>petrol_l wood_l>wood grass_d>grass grass_l>grass poppy>coral concrete_l>cream")
def rowhouses(r):
    """Three houses for three families. On every door the same word: YOURS."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    cut = 1.0

    def door(lo, hi, a, key, o=0.0):
        """Closed front door, cut like the wall it is in."""
        lo.box(a, (cut + .1) / 2, 1.24, cut - .1, .1, "white", .02 + o)
        lo.box(a, (cut + .06) / 2, 1.0, cut - .06, .12, key, .04 + o)
        hi.box(a, 1.76, 1.24, 1.4, .1, "white", .02 + o)
        hi.box(a, 1.68, 1.0, 1.24, .12, key, .04 + o)
        hi.poly(rc(a, 1.86, .6, .5), .114 + o, "glass")
        hi.box(a + .36, 1.15, .08, .08, .1, "hazard", .12 + o)

    def plate_(w, a, y, o=.0):
        w.box(a, y, 1.3, .3, .06, "white", .02 + o)
        w.text("YOURS", a, y - .1, .13, "petrol", .064 + o, .28, 1.55)
    # ---- ground: three front gardens' worth of paving
    flat(fl, planks(-2.7, 2.7, -3.6, 3.6, 4, ("wood_l", "wood"), .72, "z")
         + tiles(-8.9, 8.9, -4.45, -3.9, 18, 1, lambda i, j: ("white", "concrete_l")[i % 2]) + [(rect(.55, 2.25, 3.9, 4.45), "concrete_l")])
    flat(fl, [(rect(-.3, 2.5, -1.95, .75), "coral")], .034)
    flat(fl, [(rect(-.1, 2.3, -1.75, .55), "white")], .046)
    # ---- left house, sky blue with a stepped gable. It stands between the camera and its neighbour, so it is cut like a wall
    x0, hx, z0, z1 = -5.97, 2.93, -3.7, 3.8
    zc, hz = (z0 + z1) / 2, (z1 - z0) / 2
    b(r, (2 * hx, cut, 2 * hz), (x0, cut / 2, zc), "sky", 0)
    flat(r, planks(x0 - hx + .2, x0 + hx - .2, z0 + .2, z1 - .2, 8, ("cream", "white"), .8), cut + .014)          # its attic floor, seen while one is next door
    b(ww, (2 * hx, 5.5 - cut - .034, 2 * hz), (x0, (5.5 + cut + .034) / 2, zc), "sky", 0)
    S, S0 = Wall(ww, (x0 - hx, z0), (x0 + hx, z0)), Wall(r, (x0 - hx, z0), (x0 + hx, z0))
    W, W0 = Wall(ww, (x0 - hx, z1), (x0 - hx, z0)), Wall(r, (x0 - hx, z1), (x0 - hx, z0))
    P = [(-2.95, 5.3), (2.95, 5.3), (2.95, 6.0), (2.2, 6.0), (2.2, 6.8), (1.45, 6.8), (1.45, 7.6), (.75, 7.6), (.75, 8.3), (-.75, 8.3), (-.75, 7.6), (-1.45, 7.6), (-1.45, 6.8), (-2.2, 6.8), (-2.2, 6.0), (-2.95, 6.0)]
    S.slab(.36, [(P, 0, 0, 0)], "sky")
    Wall(ww, (x0 + hx, z1), (x0 - hx, z1)).slab(.36, [(P, 0, 0, 0)], "sky")
    for a, w_, y in ((0, 1.56, 8.3), (-1.1, .72, 7.6), (1.1, .72, 7.6), (-1.82, .76, 6.8), (1.82, .76, 6.8), (-2.57, .78, 6.0), (2.57, .78, 6.0)):
        S.box(a, y + .05, w_, .12, .5, "white")
    for e in (-1, 1):
        A, B_ = ((x0 - 3.0, 5.42, z1 - .1), (x0 - 3.0, 5.42, z0 + .1)) if e < 0 else ((x0 + 2.95, 5.42, z0 + .1), (x0 + 2.95, 5.42, z1 - .1))
        slope(ww, A, B_, (x0, 7.9, B_[2]), (x0, 7.9, A[2]), 6, 6, ("coral", "coral_d", "coral", "blossom"), 31 + e, .07, "coral_d", .12)
    door(S0, S, 1.6, "coral")
    plate_(S, 1.6, 2.72)
    for a, y, w_ in ((-1.0, 1.35, 1.7), (-1.5, 3.7, 1.0), (.3, 3.7, 1.0), (1.8, 3.7, .9), (0, 6.1, 1.0)):
        sash(S, a, y, y + 1.25, w_, "white", "glass", 1)
    for z in (-1.9, .6, 2.6):
        for y in (1.35, 3.7):
            sash(W, zc - z, y, y + 1.2, 1.0, "white", "glass", 1)
        flowerbox(W, zc - z, 3.52, 1.2, int(z * 3) + 9, .16, "white")
    flowerbox(S, -1.0, 1.18, 1.8, 5, .16, "white")
    S0.box(-.1, .17, 5.76, .34, .1, "white", .04)
    W0.box(0, .17, 7.3, .34, .1, "white", .04)
    # ---- right house, pink and small, with a steep roof and a round window
    x0, hx, z0, z1 = 5.93, 2.92, -3.5, 3.7
    zc, hz = (z0 + z1) / 2, (z1 - z0) / 2
    b(r, (2 * hx, 3.9, 2 * hz), (x0, 1.95, zc), "blossom", 0)
    S = Wall(r, (x0 - hx, z0), (x0 + hx, z0))
    gable(r, S, 3.9, 7.7, 2.92, 3.15, "blossom", .32)
    gable(r, Wall(r, (x0 + hx, z1), (x0 - hx, z1)), 3.9, 7.7, 2.92, 3.15, "blossom", .32)
    for e in (-1, 1):
        A, B_ = ((x0 - 2.94, 3.98, z1 + .2), (x0 - 2.94, 3.98, z0 - .22)) if e < 0 else ((x0 + 2.98, 3.98, z0 - .22), (x0 + 2.98, 3.98, z1 + .2))
        slope(r, A, B_, (x0, 7.8, B_[2]), (x0, 7.8, A[2]), 7, 6, ("petrol_l", "roof", "petrol_l", "sky"), 41 + e, .07, "roof", .1)
        s(r, (x0 + e * 2.96, 3.92, z0 - .22), (x0, 7.8, z0 - .22), .1, "white", .26)
    s(r, (x0, 7.86, z0 - .24), (x0, 7.86, z1 + .22), .16, "white", .12)
    door(S, S, -1.5, "petrol_l")
    plate_(S, -1.5, 2.72)
    sash(S, 1.1, 1.3, 2.6, 1.7, "white", "glass", 1)
    flowerbox(S, 1.1, 1.13, 1.8, 7, .16, "white")
    for a in (-1.0, 1.0):
        sash(S, a, 4.0, 5.1, .9, "white", "glass", 1, .16)
    S.disc(0, 6.2, .42, .175, "glass", 10)
    ot = lambda R: [(math.cos(math.pi * i / 5) * R, 6.2 + math.sin(math.pi * i / 5) * R) for i in range(10)]
    S.band(ot(.42), ot(.54), .12, .24, "white", True)
    S.box(.7, .17, 3.0, .34, .1, "white", .04)
    b(r, (.8, 1.6, .8), (x0 + 1.5, 7.0, 1.4), "blossom white white", 0)
    b(r, (.96, .14, .96), (x0 + 1.5, 7.85, 1.4), "white", 0)
    # ---- the middle one, yellow, open
    X, Z, H, T = 2.82, 3.75, 3.0, .3
    f, loc = house(r, ws, ww, X, Z, H, T, "cream hazard white", dict(S=[(1.1, 1.8, 1.2, 2.4)], N=[(-1.3, 1.4, 1.3, 2.4)]), dict(S=[(-1.3, 1.7, 2.4)], N=[(1.4, 1.7, 2.3)]), dkey="white", base="white")
    S = f["S"].on(ws)
    plate_(S, -1.3, 2.76)
    flowerbox(f["S"].on(ws), 1.1, 1.14, 1.9, 3, .18, "white")
    b(top, (5.93, 2.9, 7.76), (0, 4.47, 0), "hazard", 0)
    b(top, (6.1, .16, 8.0), (0, 3.04, 0), "white", 0)
    F = Wall(top, (-2.95, -3.88), (2.95, -3.88))
    P = [(-2.95, 5.7)] + [(-2.95 + .9 * (1 - math.cos(math.pi / 2 * i / 3)), 5.9 + 1.0 * math.sin(math.pi / 2 * i / 3)) for i in range(4)] + [(-1.5, 6.9), (-1.2, 7.6), (-.8, 8.1), (0, 8.35)]
    P += [(-a, y) for a, y in P[::-1][1:]]
    F.slab(.34, [(P, 0, 0, 0)], "hazard")
    F.band([(a * .93, y - .12) for a, y in P[1:-1]], [(a, y + .06) for a, y in P[1:-1]], .1, .26, "white")
    for a in (-1.7, 0, 1.7):
        sash(F, a, 3.8, 5.1, .96, "white", "glass", 1)
    sash(F, 0, 6.1, 7.1, .9, "white", "glass", 1, .16)
    ball(top, (0, 8.52, -3.88), .22, "white", 7)
    for e in (-1, 1):
        A, B_ = ((-3.0, 5.86, 4.0), (-3.0, 5.86, -3.8)) if e < 0 else ((3.0, 5.86, -3.8), (3.0, 5.86, 4.0))
        slope(top, A, B_, (0, 7.7, B_[2]), (0, 7.7, A[2]), 5, 6, ("wood", "coral_d", "wood", "coral"), 51 + e, .07, "coral_d", .12)
    gable(top, Wall(top, (2.95, 3.9), (-2.95, 3.9)), 5.9, 7.6, 2.95, 3.05, "hazard", .3)
    b(top, (.8, 1.5, .8), (-1.5, 7.3, 1.9), "white", 0)
    b(top, (.96, .14, .96), (-1.5, 8.05, 1.9), "coral", 0)
    # ---- the table is laid, with a cake
    x, z = 1.2, -.55
    c(r, .75, .08, (x, .78, z), "white", 10)
    c(r, .1, .76, (x, .38, z), "wood", 6)
    c(r, .4, .06, (x, .05, z), "wood", 8)
    col(r, "Table", (1.3, .9, 1.3), (x, .45, z))
    for i, k in enumerate(("sky", "blossom", "coral", "sky")):
        a = math.pi / 2 * i + .4
        px, pz = x + math.cos(a) * 1.0, z + math.sin(a) * 1.0
        seat(r, px, pz, math.degrees(math.atan2(x - px, z - pz)), k)
        c(r, .15, .03, (x + math.cos(a) * .52, .83, z + math.sin(a) * .52), "sky", 7)
    c(r, .22, .2, (x, .91, z), "blossom", 9)
    c(r, .23, .05, (x, 1.02, z), "white", 9)
    for i in range(3):
        bx(r, (.04, .16, .04), (x + .1 * math.cos(i * 2.1), 1.1, z + .1 * math.sin(i * 2.1)), "coral")
    h = Home(globals(), r, "cream white cream", "white", 2.5)
    h.wall("z", .95, -X + T / 2, X - T / 2, [(-.7, 1.6)])
    flat(fl, tiles(-2.66, 2.66, 1.04, 3.58, 6, 3, lambda i, j: "white" if (i + j) % 2 else "sky"), .034)
    # stove, bed, coat hooks at two heights
    b(r, (1.0, .9, .7), (-2.1, .46, 3.15), "sky sky white", 0)
    Wall(r, (-2.6, 2.8), (-1.6, 2.8)).many([(rc(0, .42, .7, .4), "petrol"), (rc(0, .76, .7, .1), "white")], .014)
    s(r, (-2.1, .9, 3.3), (-2.1, 2.95, 3.3), .2, "petrol")
    c(r, .16, .2, (-2.3, 1.0, 3.05), "coral", 7)
    col(r, "Stove", (1.0, 1, .7), (-2.1, .5, 3.15))
    I = Wall(r, (X - T / 2, Z), (X - T / 2, -Z))
    I.box(1.9, 1.5, 1.7, .1, .08, "wood", .03)
    for i, (k, h) in enumerate((("petrol", .9), ("coral", .8), ("sky", .5))):
        I.box(1.4 + i * .5, 1.47 - h / 2, .34, h, .14, k, .08)
    b(r, (.9, .42, 1.9), (-2.15, .23, -.2), "wood", 0)
    b(r, (.94, .16, 1.3), (-2.15, .5, -.45), "blossom", 0)
    b(r, (.7, .16, .36), (-2.15, .52, .5), "white", 0)
    col(r, "Bed", (.95, .7, 1.9), (-2.15, .35, -.2))
    col(r, "HouseL", (5.86, 6, 7.5), (-5.93, 3, .05))
    col(r, "HouseR", (5.86, 6, 7.2), (5.93, 3, .1))
    for x_ in (-8.4, 8.3):
        b(r, (.7, .46, .5), (x_, .23, -4.15), "white", 0)
        for i in range(3):
            bx(r, (.26, .3, .4), (x_ - .22 + i * .22, .56, -4.15), ("grass", "blossom", "grass")[i], rot_y=i * 20)
    NOTES["Place_RowHouses"] = ("Only the middle house (x -2.7..2.7, z -3.6..3.6) can be entered, parlour in front and kitchen behind z 0.95 (door x -0.7, 1.6 m): south x -1.3 (1.7 m), north x 1.4 (1.7 m). Free spots for boxes (x, z, yaw): (1.9, -2.7, 0), (-0.6, 3.0, 180). "
                                "The left house is part of Wall_W above 1 m, otherwise it would hide the room.")


# ================================================================ sheep barn

def sheep(r, x, z, yaw, wool="white", face="iron", seed=1):
    """Lies and sleeps."""
    q = turned(r, (x, 0, z), yaw)
    bev.blob("p", (.42, .36, .62), (0, .36, 0), ms("cream white white" if wool == "white" else f"{wool} {wool} {wool}"), q, seed=seed, subdiv=1, jit=.16)
    b(q, (.26, .28, .34), (.08, .34, .68), face, 0, taper=.8, rot=(14, 20, 0))
    b(q, (.32, .18, .24), (.06, .56, .58), wool, 0, taper=.7)
    for e in (-1, 1):
        bx(q, (.16, .06, .1), (.07 + e * .2, .47, .6), face, rot=(0, 0, e * -20))
        bx(q, (.12, .1, .34), (e * .28, .05, .5), face)


def bale(r, x, y, z, yaw=0.0, L=1.0):
    q = turned(r, (x, y, z), yaw)
    b(q, (L, .48, .6), (0, .24, 0), "straw", 0)
    for e in (-1, 1):
        bx(q, (.05, .5, .62), (e * L * .28, .24, 0), "wood")


@place("Place_SheepBarn", (12, 7, 9), 5000)
def sheepbarn(r):
    """People who could not sleep on the first night were to count here. The black one has packed."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(15)
    X, Z, H, T, RY, EV = 5.3, 3.75, 2.75, .3, 6.55, 4.42
    flat(fl, planks(-X, X, -Z, Z, 9, ("wood", "wood_l", "wood"), .75) + [(rect(-3.7, -.9, -4.4, -Z), "concrete_l"), (rect(-5.95, -X, -.6, 1.4), "concrete_l")])
    flat(fl, [(rect(1.3, 5.15, .2, 3.6), "straw")] + [(blot(x, z, q, i), "straw") for i, (x, z, q) in enumerate(((-3.0, .9, .7), (-.2, -.4, .5), (2.8, -2.0, .6), (-1.6, -2.4, .45)))], .034)
    f, loc = house(r, ws, ww, X, Z, H, T, "cream sky_d wood_l", dict(S=[(2.45, 1.2, 1.25, 2.1), (4.25, 1.2, 1.25, 2.1)], W=[(-2.1, 1.1, 1.25, 2.1), (2.7, 1.0, 1.25, 2.1)], N=[(0, 1.2, 1.4, 2.1)], E=[(-1.8, 1.2, 1.25, 2.1), (2.0, 1.2, 1.25, 2.1)]),
                   dict(S=[(-2.3, 2.6, 2.4)], W=[(.4, 1.9, 2.3)]), dkey="white", panes=("glass",))
    for nm, up in (("S", ws), ("W", ww)):                               # boards: thin white battens
        w = f[nm]
        n = round(w.L / .9)
        holes = [(loc(nm, q), wd) for q, wd in (((-2.3, 3.0), (2.45, 1.3), (4.25, 1.3)) if nm == "S" else ((.4, 2.3), (-2.1, 1.2), (2.7, 1.1)))]
        for i in range(n + 1):
            a = -w.L / 2 + w.L * i / n
            if all(abs(a - q) > wd / 2 + .06 for q, wd in holes):
                w.box(a, .67, .09, .62, .05, "white", .02)
                w.on(up).box(a, 1.86, .09, 1.6, .05, "white", .02)
    # sliding door, pushed to the right
    S = f["S"]
    for y0, y1, q in ((.08, .97, S), (1.06, 2.34, S.on(ws))):
        q.box(.35, (y0 + y1) / 2, 2.2, y1 - y0, .1, "coral", .07)
        for a in (-.7, 1.4):
            q.box(a, (y0 + y1) / 2, .16, y1 - y0, .06, "white", .13)
    S.on(ws).bar(-.62, 1.12, 1.32, 2.28, .14, "white", .12, .05)
    S.on(ws).box(.35, 2.27, 2.2, .14, .06, "white", .142)
    S.on(ws).box(-.9, 2.52, 5.0, .1, .16, "iron", .12)
    # gables, a hatch full of hay in the west
    for nm, up in (("W", ww), ("E", top)):
        w = f[nm].on(up)
        gable(up, w, H - .22, RY - .42, 3.9, EV, "sky_d", .3, -.12)
        for i in range(9):
            a = -3.6 + .9 * i
            h = H - .3 + (RY - .5 - H) * (1 - abs(a) / EV)
            if h > H + .3 and abs(a) > .8:
                w.box(a, (H + h) / 2, .09, h - H, .05, "white", .16)
    w = f["W"].on(ww)
    w.quad(0, 4.1, 1.4, 1.5, .164, "wood")
    w.band(rc(0, 4.1, 1.4, 1.5), rc(0, 4.1, 1.66, 1.76), .1, .26, "white", True)
    for i in range(5):
        w.box(g.uniform(-.4, .4), 3.6 + i * .2, .7, .24, .3, "straw", .16 + .03 * i)
    s(ww, w.at(0, 5.35, -.1), w.at(0, 5.35, .55), .12, "white")
    s(ww, w.at(0, 5.3, .46), w.at(0, 4.9, .46), .04, "iron")
    # ---- thatch, thick, with a combed ridge
    TH = ("straw", "wood_l", "straw", "canvas")
    for e in (-1, 1):
        A, B_ = ((-5.9, H - .12, -EV), (5.9, H - .12, -EV)) if e < 0 else ((5.9, H - .12, EV), (-5.9, H - .12, EV))
        slope(top, A, B_, (B_[0] * .97, RY, 0), (A[0] * .97, RY, 0), 5, 9, TH, 61 + e, .16, "wood_l", .18)
        skin(top, [([(-5.86, H - .16, e * EV * .985), (5.86, H - .16, e * EV * .985), (5.7, RY - .2, 0), (-5.7, RY - .2, 0)], "wood", (0, -1, e * .6))])
        for q in (-1, 1):                                               # cut edges of the thatch
            skin(top, [([(q * 5.905, H - .16, e * EV), (q * 5.905, H + .06, e * EV), (q * 5.73, RY + .14, 0), (q * 5.7, RY - .24, 0)], "wood_l", (q, 0, 0))])
    n = 12
    skin(top, [([(-5.75 + 11.5 * i / n, RY + .16, 0), (-5.75 + 11.5 * (i + 1) / n, RY + .16, 0), (-5.75 + 11.5 * (i + 1) / n, RY - .3, e * .8), (-5.75 + 11.5 * (i + .5) / n, RY - .62, e * 1.14), (-5.75 + 11.5 * i / n, RY - .3, e * .8)],
                "canvas" if i % 2 else "straw", (0, 1, e)) for i in range(n) for e in (-1, 1)])
    # weather sheep
    s(top, (-3.6, RY, 0), (-3.6, 6.82, 0), .06, "iron")
    b(top, (.6, .3, .1), (-3.6, 6.9, 0), "white", 0)
    b(top, (.2, .2, .1), (-3.98, 6.98, 0), "iron", 0)
    # ---- pen with three sleepers
    for (x0, z0), (x1, z1) in (((1.2, .15), (3.4, .15)), ((4.9, .15), (5.1, .15)), ((1.2, .15), (1.2, 3.5))):
        for y in (.32, .62, .92):
            s(r, (x0, y, z0), (x1, y, z1), .05, "wood_l", .12)
    for x, z in ((1.2, .15), (3.4, .15), (4.9, .15), (1.2, 1.8), (1.2, 3.45)):
        bx(r, (.13, 1.08, .13), (x, .54, z), "wood_l")
    w = Wall(r, (1.4, .08), (3.2, .08))
    w.box(0, .72, 1.7, .4, .08, "white", -.02)
    w.text("COUNT US", 0, .6, .14, "sky_d", .034, .28, 1.45)
    sheep(r, 2.2, 1.2, 60, seed=1)
    sheep(r, 3.0, 2.7, 200, seed=2)
    sheep(r, 4.5, 2.4, 300, seed=3)
    col(r, "Pen", (2.2, 1, .2), (2.3, .5, .15))
    col(r, "Pen", (.2, 1, 3.4), (1.2, .5, 1.85))
    for x, z in ((2.2, 1.2), (3.0, 2.7), (4.5, 2.4)):
        col(r, "Sheep", (.9, .7, .9), (x, .35, z))
    sheep(r, 4.4, -.95, 250, "iron", "cream", seed=4)                    # and one that is ready to go
    col(r, "Sheep", (.9, .7, .9), (4.4, .35, -.95))
    b(r, (.62, .42, .22), (4.75, .23, -1.8), "coral", 0, rot_y=20)
    bx(r, (.16, .1, .06), (4.75, .48, -1.8), "wood", rot_y=20)
    # ---- hay loft in the far corner, stuffed below as well
    lx0, lx1, lz = -5.1, -1.5, 1.95
    for i in range(3):
        for j in range(2):
            bale(r, -4.6 + i * 1.04, .02 + j * .49, 3.2, 0)
    for i in range(2):
        bale(r, -4.55 + i * 1.06, .02, 2.52, 4 * i)
    b(r, (lx1 - lx0, .14, 1.7), ((lx0 + lx1) / 2, 2.2, lz + .82), "wood_l", 0)
    for x in (-4.98, -1.58):
        bx(r, (.16, 2.16, .16), (x, 1.08, lz + .08), "wood")
    for i, (x, z, y_) in enumerate(((-4.4, 3.1, 12), (-3.3, 3.05, -6), (-2.3, 3.0, 4), (-3.8, 2.4, 20))):
        bale(r, x, 2.27, z, y_)
    bale(r, -3.3, 2.75, 3.0, 8)
    for e in (-1, 1):
        s(r, (-2.0 + e * .24, .02, 1.45), (-2.0 + e * .24, 2.6, 1.98), .07, "wood")
    for i in range(6):
        s(r, (-2.24, .3 + i * .36, 1.51 + i * .074), (-1.76, .3 + i * .36, 1.51 + i * .074), .06, "wood")
    col(r, "Hay", (3.6, 2.2, 1.65), (-3.3, 1.1, 2.78))
    # shearing stool, trough
    c(r, .24, .08, (.2, .44, 2.9), "wood_l", 7)
    for i in range(3):
        s(r, (.2 + .1 * math.cos(i * 2.1), .42, 2.9 + .1 * math.sin(i * 2.1)), (.2 + .22 * math.cos(i * 2.1), .02, 2.9 + .22 * math.sin(i * 2.1)), .06, "wood_l")
    b(r, (1.5, .4, .5), (2.4, .22, -.35), "wood", 0)
    b(r, (1.34, .1, .36), (2.4, .4, -.35), "sky", 0)
    col(r, "Trough", (1.5, .6, .5), (2.4, .3, -.35))
    NOTES["Place_SheepBarn"] = ("Entrances: south x -2.3 (2.6 m), west z 0.4 (1.9 m). Gate of the pen x 4.15 z 0.15 (1.5 m, open). Free spots for boxes (x, z, yaw): (-4.5, -2.9, 0), (3.2, -2.9, 0), (0.2, 1.9, 180). "
                                "The loft (2.27 m) is not walkable. South wall right of the door stays free outside (sliding door).")


# ================================================================ market

@place("Place_Market", (14, 4, 10), 5000, "petrol>petrol_l poppy>coral steel_l>petrol_l brass>hazard")
def market(r):
    """Four stalls, no till. The price on every tag is a zero."""
    top, fl = group(r, "Roof"), group(r, "Floor")
    g = random.Random(44)
    pick = lambda i, j: "white" if i % 4 == 0 and j % 4 == 0 else ("cream", "concrete_l", "cream", "white")[(i * 3 + j * 5 + i * j) % 4]
    flat(fl, tiles(-6.95, 6.95, -4.95, 4.95, 14, 10, pick))
    flat(fl, [([(x, z - .5), (x + .5, z), (x, z + .5), (x - .5, z)], k) for x, z, k in ((0, 0, "coral"), (-2.4, 0, "mint"), (2.4, 0, "sky"), (0, -2.4, "hazard"), (0, 2.4, "blossom"))], .034)
    # ---- iron posts with brackets
    PX = (-6.72, -3.36, 0, 3.36, 6.72)
    for x in PX:
        for z in (-4.55, 4.55):
            if x == 0:
                continue
            b(r, (.4, .3, .4), (x, .15, z), "white", 0)
            c(r, .09, 2.6, (x, 1.45, z), "petrol_l", 7)
            col(r, "Post", (.35, 3, .35), (x, 1.5, z))
            for e in (-1, 1):
                if abs(x + e * .6) < 6.8:
                    s(top, (x, 2.05, z), (x + e * .62, 2.68, z), .07, "petrol_l")
    for z in (-4.55, 4.55):
        s(top, (-6.78, 2.76, z), (6.78, 2.76, z), .14, "petrol_l", .18)
    for x in PX:
        s(top, (x, 2.78, -4.85), (x, 2.78, 4.85), .13, "petrol_l", .14)
    # ---- four little roofs, each stall below its own colours
    CO = ("coral", "sky", "hazard", "mint")
    for i in range(4):
        x0 = PX[i]
        xm = x0 + 1.68
        n = 10
        G = [[(x0 + 1.68 * j, 2.84 + (.98 if j == 1 else 0), -4.9 + 9.8 * k / n) for j in range(3)] for k in range(n + 1)]
        shell(top, G, lambda a, d: .07, "white " + CO[i], lambda p, a, d: a % 2)["held"] = True
        for z, sg in ((-4.72, -1), (4.72, 1)):
            w = Wall(top, (x0, z), (x0 + 3.36, z)) if sg < 0 else Wall(top, (x0 + 3.36, z), (x0, z))
            w.plate([(-1.62, 2.8), (1.62, 2.8), (0, 3.74)], -.03, .03, "white")
            if sg > 0:
                continue
            if i == 0:                                                  # what it sells: apple, fish, cheese, pot
                w.disc(0, 3.14, .23, .044, "coral", 9)
                w.box(.05, 3.42, .06, .14, .03, "petrol_l", .04)
            elif i == 1:
                w.poly([(-.42, 3.14), (-.1, 2.98), (.2, 3.1), (.42, 2.96), (.42, 3.34), (.2, 3.2), (-.1, 3.32)], .044, "sky")
            elif i == 2:
                w.poly([(-.4, 2.96), (.4, 2.96), (.4, 3.14), (-.4, 3.32)], .044, "hazard")
                w.many([(rc(-.16, 3.1, .12, .1), "white"), (rc(.14, 3.04, .1, .08), "white")], .058)
            else:
                w.poly([(-.18, 2.94), (.18, 2.94), (.28, 3.14), (.14, 3.36), (-.14, 3.36), (-.28, 3.14)], .044, "mint")
                w.box(0, 3.4, .36, .06, .03, "petrol_l", .04)
        ball(top, (xm, 3.9, -4.8), .1, CO[i], 6)
        ball(top, (xm, 3.9, 4.8), .1, CO[i], 6)
    w = Wall(top, (-1.9, -4.62), (1.9, -4.62))
    w.box(0, 2.42, 3.3, .5, .07, "petrol_l", .02)
    w.text("TAKE TWO", 0, 2.27, .2, "white", .07, .28, 1.65)

    def stall(x, z, k):
        """Counter with a skirt and three tags; the goods come after."""
        b(r, (3.4, .8, 1.1), (x, .42, z), "white", 0)
        b(r, (3.6, .1, 1.3), (x, .85, z), "wood_l", 0)
        W_ = Wall(r, (x - 1.7, z - .55), (x + 1.7, z - .55)), Wall(r, (x - 1.7, z + .55), (x - 1.7, z - .55))
        for w_, n_ in zip(W_, (9, 3)):
            L = w_.L
            w_.many([(rc(-L / 2 + L * (i_ + .5) / n_, .42, L / n_, .74), k) for i_ in range(0, n_, 2)], .014)
            for a in ((-1.1, 0, 1.1) if n_ > 3 else ()):                # price: 0
                w_.box(a, .8, .34, .3, .05, "white", .1)
                w_.text("0", a, .69, .13, "petrol", .139, .3)
        col(r, "Stall", (3.6, 1.1, 1.3), (x, .55, z))
    PL = ((-4.2, -2.7), (4.2, -2.7), (-4.2, 2.7), (4.2, 2.7))
    for (x, z), k in zip(PL, CO):
        stall(x, z, k)
    # fruit in tilted crates
    x, z = PL[0]
    for i, k in enumerate(("poppy", "hazard", "grass", "coral")):
        q = turned(r, (x - 1.26 + .84 * i, 1.0, z), rot=(-14, 0, 0))
        b(q, (.76, .2, .9), (0, .02, 0), "wood", 0)
        for a in range(3):
            for d in range(3):
                b(q, (.2, .18, .2), (-.23 + a * .23, .18, -.28 + d * .28), k, 0, taper=.7, rot_y=g.uniform(0, 90))
    # fish on ice
    x, z = PL[1]
    b(r, (3.2, .16, 1.0), (x, .97, z), "sky", 0)
    b(r, (3.06, .06, .86), (x, 1.05, z), "white", 0)
    for i in range(6):
        q = turned(r, (x - 1.2 + i * .48, 1.07, z + .02), g.uniform(-14, 14))
        k = ("petrol_l", "coral", "steel_l")[i % 3]
        hexbox(q, [(-.1, 0, -.12), (0, 0, -.36), (.1, 0, -.12), (.03, 0, .22), (.12, 0, .36), (-.12, 0, .36), (-.03, 0, .22)], [(a * .7, .1, d) for a, d in ((-.1, -.12), (0, -.34), (.1, -.12), (.03, .22), (.12, .36), (-.12, .36), (-.03, .22))], k)
    # cheese, one has been tasted
    x, z = PL[2]
    for i, (dx, dz, h, R) in enumerate(((-1.2, .1, .26, .38), (-1.2, .12, .52, .32), (-.3, .2, .24, .34), (1.25, .1, .26, .36))):
        c(r, R, .28, (x + dx, .76 + h, z + dz), ("hazard", "coral", "hazard", "white")[i], 10)
    n = 9
    A = [(0, 0)] + [(math.cos(2 * math.pi * i / 12) * .36, math.sin(2 * math.pi * i / 12) * .36) for i in range(n + 1)]
    extr(r, [(x + .5 + a, z - .02 + d) for a, d in A], .89, 1.15, "hazard")
    b(r, (.16, .1, .1), (x + .74, .94, z - .3), "steel_l", 0, taper=.6)    # by whom, one can see
    s(r, (x + .66, .915, z - .3), (x + .46, .905, z - .42), .025, "steel_l")
    # jars of honey, two pots
    x, z = PL[3]
    for i in range(8):
        a, d = x - 1.4 + .4 * i, z + (.22 if i % 2 else -.2)
        c(r, .13, .26, (a, 1.02, d), ("brass", "coral", "hazard")[i % 3], 7)
        c(r, .14, .07, (a, 1.17, d), "white", 7)
    # pumpkins, bolts of cloth, a bench
    for i, (a, d, R) in enumerate(((-6.35, -1.3, .3), (-5.8, -1.45, .22))):
        rev(r, [(0, R * .6), (R * .5, R), (R * 1.1, R * .75), (R * 1.25, .05)], (a, .02, d), "coral wood_l", 8, lambda k, j: 1 if k > 2 else 0)
    c(r, .3, .5, (6.3, .27, 1.3), "wood", 8, r2=.36)
    for i in range(3):
        s(r, (6.3, .3, 1.3), (6.3 + .3 * math.cos(i * 2), 1.15, 1.3 + .3 * math.sin(i * 2)), .1, ("coral", "sky", "mint")[i])
    b(r, (1.0, .42, .5), (0, .24, -4.3), "wood_l", 0)                      # a chair for whoever gets tired of choosing
    b(r, (1.0, .5, .1), (0, .62, -4.08), "wood_l", 0)
    col(r, "Bench", (1.0, .8, .5), (0, .4, -4.3))
    NOTES["Place_Market"] = ("Open on all sides, posts at x +-6.72 and +-3.36, z +-4.55. Ways: 4 m along x at z 0, 4.8 m along z at x 0. Free spots for boxes (x, z, yaw): (0, 3.9, 180), (6.0, -0.9, 270), (-6.1, 1.0, 90). "
                             "Roof fades as a whole, there are no walls.")


# ================================================================ watermill

@place("Place_Watermill", (11, 8, 9), 5000, spins=(("Anim_Wheel", "x"),))
def watermill(r):
    """It grinds flour for a village without mouths. The miller has written on the door what he thinks is funny."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(3)
    X, Z, H, T, AX = 3.85, 3.6, 3.1, .34, 1.2
    x0, x1 = AX - X, AX + X
    # ---- floor, and the race below the wheel
    flat(fl, planks(x0, x1, -Z, Z, 6, ("wood_l", "wood", "wood_l"), .8) + [(rect(1.4, 3.6, -4.4, -Z), "concrete_l"), (rect(x1, 5.5, -.4, 1.6), "concrete_l")])
    flat(fl, [(rect(-5.35, -3.3, -4.4 + 1.1 * i, -3.3 + 1.1 * i), ("sky", "sky_d", "sky")[i % 3]) for i in range(8)])
    flat(fl, [(blot(-4.35 + .5 * math.sin(i * 2.4), -3.9 + .85 * i, .3, i, 7, .6), "white") for i in range(9) if i != 4], .034)
    for i in range(8):
        for x, w_ in ((-5.42, .2), (-3.2, .26)):
            b(r, (w_ - .012 * (i % 2), .24 + .05 * (i % 2), 1.08), (x, .12, -3.86 + 1.1 * i), ("concrete_l", "concrete")[(i + int(x)) % 2], 0)
    # ---- the wheel
    HX, HY, R = -4.32, 2.95, 2.5
    p = pivot(r, "Anim_Wheel", (HX, HY, 0))
    for e in (-1, 1):
        hoop(p, R, .11, (e * .44, 0, 0), "wood", 16, 4, "x")
        for i in range(8):
            a = math.pi / 4 * i
            s(p, (e * .44, math.cos(a) * .2, math.sin(a) * .2), (e * .44, math.cos(a) * R, math.sin(a) * R), .12, "wood_l", .14)
        c(p, .42, .16, (e * .46, 0, 0), "wood_d", 8, "x")
    for i in range(16):
        a = math.pi / 8 * (i + .5)
        bx(p, (.86, .52, .07), (0, math.cos(a) * (R + .02), math.sin(a) * (R + .02)), "wood_l" if i % 5 else "coral", rot=(math.degrees(a) + 14, 0, 0))
    axle(c(r, .13, 2.9, (-3.9, HY, 0), "iron", 8, "x"))
    for q in (-1, 1):                                                   # bearing on the river side
        s(r, (-5.28, .0, q * .75), (-5.28, HY + .1, q * .1), .16, "wood_d")
    b(r, (.22, .34, .5), (-5.28, HY, 0), "wood_d", 0)
    # launder: the water comes from behind
    for z in (3.25, 4.25):
        for q in (-1, 1):
            s(r, (HX + q * .62, .0, z), (HX + q * .42, 5.8, z), .14, "wood_d")
        s(r, (HX - .62, 3.0, z), (HX + .62, 3.0, z), .1, "wood_d")
    b(r, (.9, .08, 4.3), (HX, 5.82, 2.25), "wood_l", 0)
    for q in (-1, 1):
        b(r, (.08, .34, 4.3), (HX + q * .44, 6.0, 2.25), "wood_l", 0)
    b(r, (.84, .06, 4.24), (HX, 5.98, 2.24), "sky", 0)
    # ---- walls: river stone below, white above
    f, loc = house(r, ws, ww, X, Z, H, T, "concrete_l white white", dict(S=[(-.9, 1.4, 1.25, 2.3), (4.35, .9, 1.25, 2.3)], N=[(3.2, 1.5, 1.3, 2.3)], E=[(-2.0, 1.2, 1.25, 2.3)], W=[(-2.3, 1.0, 1.25, 2.2)]),
                   dict(S=[(2.5, 1.9, 2.35)], E=[(.6, 1.8, 2.3)]), dkey="wood_d", base="concrete", at=(AX, 0), panes=("glass",))
    for nm, up in (("S", ws), ("W", ww), ("N", None), ("E", None)):
        w = f[nm]
        holes = {"S": [(2.5, 2.5), (-.9, 1.7), (4.35, 1.2)], "E": [(.6, 2.4), (-2.0, 1.5)], "N": [(3.2, 1.8)], "W": [(-2.3, 1.3)]}[nm]
        hs = [(loc(nm, q) - wd / 2, loc(nm, q) + wd / 2, 0, 3) for q, wd in holes]
        w.stones(-w.L / 2 + .1, w.L / 2 - .1, .36, .96, 7 + ord(nm), .02, [h for h in hs if h[1] - h[0] > 2.2], .55, ("concrete", "concrete_l", "concrete"), .3, .55)
        for e in (-1, 1):
            q = w.on(up) if up else w
            for i in range(4):
                q.box(e * (w.L / 2 - (.18 if i % 2 else .28)), 1.24 + i * .46, .36 if i % 2 else .56, .38, .08, ("concrete", "concrete_l")[i % 2], .02)
    # ---- gambrel roof of slate, timber gables
    KY, KZ, RY = 5.7, 2.75, 7.35                                         # knee and ridge
    for w, up in ((f["W"].on(ww), ww), (f["E"].on(top), top)):
        w.slab(.3, [([(-3.77, H - .1), (3.77, H - .1), (3.77, H + .1), (KZ - .1, KY - .12), (0, RY - .16), (-KZ + .1, KY - .12), (-3.77, H + .1)], 0, 0, 0)], "white")
        for a, y0, y1 in ((-2.6, H, KY - .2), (0, H, RY - .3), (2.6, H, KY - .2)):
            w.box(a, (y0 + y1) / 2, .18, y1 - y0, .08, "wood_d", .15)
        for y, L in ((H + .06, 7.5), (KY - .3, 5.3)):
            w.box(0, y, L, .2, .1, "wood_d", .16)
        for e in (-1, 1):
            w.bar(e * 1.0, H + .1, e * 2.5, KY - .4, .16, "wood_d", .15, .08)
            sash(w, e * .75, 3.75, 4.75, .8, "wood_l", "glass", 1, .15)
    SL = ("petrol_l", "roof", "petrol_l", "sky_d")
    xe0, xe1 = -3.12, 5.48
    for e in (-1, 1):
        for (za, ya), (zb, yb), rows, sd in (((4.35, H - .1), (KZ, KY), 5, 71), ((KZ + .12, KY - .02), (0, RY), 4, 73)):
            A, B_ = ((xe0, ya, -za), (xe1, ya, -za)) if e < 0 else ((xe1, ya, za), (xe0, ya, za))
            slope(top, A, B_, (B_[0], yb, e * zb), (A[0], yb, e * zb), rows, 7, SL, sd + e, .07, "roof", .12)
        for x in (xe0, xe1):
            s(top, (x, H - .12, e * 4.35), (x, KY, e * KZ), .1, "white", .26)
            s(top, (x, KY - .02, e * (KZ + .06)), (x, RY, 0), .1, "white", .26)
    s(top, (xe0 - .02, RY + .06, 0), (xe1 + .02, RY + .06, 0), .18, "white", .14)
    b(top, (.7, 1.5, .7), (3.6, 7.15, 1.2), "concrete_l", 0)
    b(top, (.86, .12, .86), (3.6, 7.9, 1.2), "concrete", 0)
    # hoist beam over the door and the miller's joke
    S = f["S"].on(ws)
    S.box(-.95 - AX, 2.72, 3.5, .5, .1, "wood_l", .06)
    S.text("FLOUR POWER", -.95 - AX, 2.58, .19, "white", .124, .3, 1.55)
    # ---- inside: the stones
    mx, mz = -.95, 1.5
    c(r, 1.15, .7, (mx, .37, mz), "wood", 12)
    c(r, .95, .24, (mx, .82, mz), "concrete", 12)
    c(r, .92, .26, (mx, 1.07, mz), "concrete_l", 12)
    for i in range(6):
        a = math.pi / 3 * i
        skin(r, [([(mx + math.cos(a - .05) * .25, 1.21, mz + math.sin(a - .05) * .25), (mx + math.cos(a + .05) * .25, 1.21, mz + math.sin(a + .05) * .25),
                   (mx + math.cos(a + .25) * .84, 1.21, mz + math.sin(a + .25) * .84), (mx + math.cos(a + .17) * .84, 1.21, mz + math.sin(a + .17) * .84)], "concrete", (0, 1, 0))])
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (mx + e * .62, 1.15, mz + q * .62), (mx + e * .44, 1.78, mz + q * .44), .09, "wood_d")
    stack(r, [rct(.18, .18, 1.35, 1, 1, (mx, mz)), rct(.68, .68, 2.05, 1, 1, (mx, mz)), rct(.6, .6, 2.05, 1, 1, (mx, mz)), rct(.5, .5, 1.92, 1, 1, (mx, mz))], "wood_l cream", lambda k, i: 1 if k > 2 else 0)
    c(r, .16, 1.2, (-2.05, HY - .6, 0), "wood_d", 7)                      # shaft and cog from the wheel
    c(r, .75, .16, (-2.3, HY - .55, 0), "wood_l", 12, "x")
    s(r, (-2.7, HY - .55, 0), (-2.0, HY - .55, 0), .18, "iron")
    for i in range(12):
        a = math.pi / 6 * i
        bx(r, (.14, .16, .12), (-2.2, HY - .55 + math.cos(a) * .72, math.sin(a) * .72), "wood_d", rot=(math.degrees(a), 0, 0))
    b(r, (.3, 1.72, .5), (-2.05, .87, 0), "wood_d", 0)
    col(r, "Stones", (2.3, 1.4, 2.3), (mx, .7, mz))
    col(r, "Shaft", (.8, 2, .9), (-2.25, 1, 0))
    # chute and flour, sacks
    s(r, (mx + .9, .8, mz - .5), (mx + 1.5, .5, mz - .9), .26, "wood_l", .1)
    flat(fl, [(blot(.75, .45, .75, 8), "white"), (blot(2.4, -.8, .35, 5), "white"), (blot(1.6, 2.6, .4, 6), "white")], .034)
    b(r, (.6, .4, .5), (.75, .22, .5), "wood", 0)
    b(r, (.5, .16, .4), (.75, .42, .5), "white", 0, taper=.4)
    for i, (x, z, h) in enumerate(((4.55, 3.0, .85), (3.9, 3.05, .8), (4.5, 2.35, .8), (3.25, 3.1, .8))):
        b(r, (.54, h, .5), (x, h / 2, z), "cream white white", .05, taper=.76, rot_y=i * 13)
        b(r, (.2, .14, .18), (x, h + .04, z), "cream", 0)
    b(r, (.8, .34, .5), (4.2, .96, 3.0), "cream white white", .05, rot_y=8)
    col(r, "Sacks", (2.0, 1, .7), (3.95, .5, 3.05))
    col(r, "Sacks", (.6, .8, .6), (4.5, .4, 2.35))
    col(r, "Race", (2.4, 3, 8.8), (-4.32, 1.5, 0))
    NOTES["Place_Watermill"] = ("Entrances: south x 2.5 (1.9 m), east z 0.6 (1.8 m); the west side belongs to the river. Anim_Wheel turns around x, pivot at the hub (-4.32, 2.95, 0), radius 2.8. "
                                "Free spots for boxes (x, z, yaw): (-1.9, -2.8, 90), (0.4, -2.9, 0), (4.3, -2.8, 270). The race (x -5.5..-3.1) is blocked as a whole.")


# ================================================================ flower shop

@place("Place_FlowerShop", (7, 5, 6), 5000)
def flowershop(r):
    """A blossom one can walk into. Everybody who arrives gets a bunch; the bunches are tied new every morning."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    HX, HZ, K, H, T = 2.75, 2.3, .85, 2.6, .2
    ins = lambda x, z: abs(x) + abs(z) <= HX + HZ - K and abs(x) <= HX and abs(z) <= HZ
    C8 = [(q[0], q[2]) for q in octo(HX, HZ, K, 0, 1)]
    flat(fl, [([(x * 1.03, z * 1.03) for x, z in C8], "white"), (rect(-.95, .95, -2.95, -2.37), "white"), (rect(-3.35, -2.84, -.9, .9), "white")])
    flat(fl, pavement(3, .46, ins, lambda i, j: "mint" if (i + j) % 2 else "white"), .034)
    ups = [ws, ws, None, None, None, ww, ww, ww]
    D = {0: (0, 1.7, 2.2), 6: (0, 1.6, 2.2)}
    for i in range(8):
        w = Wall(r, C8[i], C8[(i + 1) % 8])
        up, L, cut, h = ups[i], w.L / 2, 1.0 + .012 * (i % 2), H + .012 * (i % 2)
        holes, wins = [], []
        if i in D:
            holes = [(-D[i][1] / 2, D[i][1] / 2, 0, D[i][2])]
        elif i in (2, 4):
            wins = [(-L + .25, -.15), (.15, L - .25)]
        else:
            wins = [(-L + .2, L - .2)]
        w.solid(up, -L - .03, L + .03, h, T, "mint mint white", holes + [(a, d, 1.1, 2.3) for a, d in wins], cut if up else None, tones=(0, 1, 2))
        for a, d in wins:
            glaze(w.on(up) if up else w, (a + d) / 2, 1.1, 2.3, d - a, "white", "glass", 0, 0, .09, .3, sill=False)
            if i in (1, 5, 7):
                flowerbox(w.on(up) if up else w, 0, 1.2 if up else .9, d - a, 30 + i, .22, "white")
        if holes:
            doorway(w, w.on(up) if up else w, 0, D[i][1], D[i][2], "white", .32, .14, cut if up else None)
        for a0, a1 in _p._gaps(-L, L, [holes[0][:2]] if holes else []):
            col(r, "Wall", (a1 - a0, 2.6, T), w.at((a0 + a1) / 2, 1.3), rot_y=w.yaw)
    # ---- the roof: a bowl, eight drooping petals, six that still stand, the yellow middle
    O = lambda k, y: octo(HX * k, HZ * k, K * k, y, 1)
    stack(top, [O(1.06, H - .02), O(1.06, H + .12), O(.7, 3.35), O(.3, 3.8)], "white blossom_d", lambda k, i: 1 if k in (1, 2, 3) else 0)

    def petal(a, prof, wd, key, lift_=0.0):
        """prof: [(radius, height, half width)]; radius in parts of the ellipse 3.45 x 2.95."""
        ca, sa = math.cos(a), math.sin(a)
        G = []
        for R, y, w_ in prof:
            row = []
            for q in (-1, -.5, 0, .5, 1):
                x, z = ca * R * 3.45 - sa * q * w_ * wd, sa * R * 2.95 + ca * q * w_ * wd
                row.append((x, y + lift_ - .14 * abs(q) ** 2 * (1 if R > .5 else .3), z))
            G.append(row)
        shell(top, G, lambda i, j: .07, key, lambda p, i, j: 1 if p == "low" else (2 if p == "rim" or i == 0 else (0 if j in (1, 2) or i < 3 else 2)))["held"] = True
    for i in range(8):
        petal(2 * math.pi * i / 8, [(.12, 4.0, .3), (.4, 3.9, .8), (.66, 3.58, 1.12), (.86, 3.17, .96), (.985, 2.82, .3)], 1.0, ("blossom blossom_d blossom_l", "blossom_l blossom_d blossom")[i % 2], .11 * (i % 2))
    for i in range(6):
        petal(2 * math.pi * (i + .5) / 6, [(.08, 4.1, .25), (.2, 4.27, .5), (.34, 4.5, .56), (.44, 4.66, .2)], 1.0, "blossom_l blossom blossom")
    rev(top, [(3.8, .72), (4.2, .74), (4.46, .5), (4.56, 0)], (0, 0, 0), "hazard", 9)
    for i in range(7):
        a = 2 * math.pi * i / 7
        s(top, (math.cos(a) * .4, 4.3, math.sin(a) * .4), (math.cos(a) * .6, 4.82, math.sin(a) * .6), .06, "hazard")
        b(top, (.17, .15, .17), (math.cos(a) * .6, 4.86, math.sin(a) * .6), "coral", 0, rot_y=i * 20)
    # ---- counter with ribbon, buckets in steps along the far walls
    b(r, (1.7, .8, .6), (1.35, .42, .55), "white", 0)
    b(r, (1.86, .1, .76), (1.35, .87, .55), "coral", 0)
    w = Wall(r, (.5, .25), (2.2, .25))
    w.text("ONE EACH", 0, .3, .13, "coral", .014, .28, 1.45)
    c(r, .1, .3, (1.95, 1.0, .55), "blossom_d", 7, "x")
    col(r, "Counter", (1.86, 1, .76), (1.35, .5, .55))
    KS = (("coral", "white", "coral"), ("hazard", "white", "hazard"), ("blossom", "blossom_l", "blossom_d"), ("sky", "white", "sky"), ("poppy", "poppy", "hazard"))
    for i in range(5):
        x = -1.45 + i * .72
        b(r, (.7, .3, .5), (x, .16, 1.88), "white", 0)
        c(r, .19, .34, (x, .47, 1.86), "sky", 7, r2=.23)
        bouquet(r, x, .56, 1.86, .3, i, KS[i])
    for i, x in enumerate((.95, 1.45)):
        bouquet(r, x, .9, .55, .22, i + 2, KS[(i * 2 + 1) % 5])
    col(r, "Step", (3.7, 1, .6), (0, .5, 1.88))
    for i, (x, z) in enumerate(((1.35, -2.72), (2.05, -2.5), (-1.35, -2.72), (-2.9, -1.35), (-2.9, 1.35))):
        c(r, .2, .36, (x, .19, z), "sky" if i % 2 else "white", 7, r2=.24)
        bouquet(r, x, .28, z, .3, i + 41, KS[i])
    NOTES["Place_FlowerShop"] = "Entrances: south x 0 (1.7 m), west z 0 (1.6 m). Free spots for boxes (x, z, yaw): (1.9, -1.0, 270), (-1.6, -1.3, 45). Small room, 5.3 x 4.4 m with cut corners."


# ================================================================ tree house

@place("Place_Treehouse", (7, 9, 7), 2500, "wood_d>wood iron>bark coral_d>coral", own_check=swing("Anim_Swing", "x", -28, 28))
def treehouse(r):
    """Built before the wall by somebody who was nine. The rule on the board still holds."""
    cr = group(r, "Crown")
    bev.loft("p", [(0, .8, 0, 0), (.45, .52, 0, 0), (1.6, .43, .04, .06), (3.0, .4, .1, .12), (4.4, .34, .16, .2), (5.8, .24, .1, .3), (7.0, .12, .0, .3)], (.3, 0, .5), ms("bark"), r, 8)
    for i, a in enumerate((.3, 1.7, 2.9, 4.1, 5.3)):
        s(r, (.3 + math.cos(a) * .3, .4, .5 + math.sin(a) * .3), (.3 + math.cos(a) * 1.15, -.04, .5 + math.sin(a) * 1.15), .3, "bark", .26)
    limbs = (((.4, 3.5, .6), (2.75, 4.55, -1.5), .26), ((.4, 4.2, .65), (2.5, 5.4, 1.9), .22), ((.4, 4.5, .7), (-1.5, 5.6, 2.2), .22), ((.45, 5.0, .7), (-1.9, 6.6, -.7), .18), ((2.0, 4.2, -.85), (3.0, 5.2, -.2), .14))
    for p0, p1, w_ in limbs:
        s(r, p0, p1, w_, "bark")
    KK = ("blossom_d blossom blossom_l", "coral_d blossom_d blossom", "blossom_d blossom blossom_l", "blossom blossom_l white")
    for i, (x, y, z, R, h) in enumerate(((2.05, 5.75, 1.75, 1.4, 1.0), (-1.45, 6.1, 1.95, 1.45, 1.05), (.4, 7.75, .8, 1.75, 1.2), (-1.85, 7.2, -.35, 1.15, .75), (2.15, 6.6, -.1, 1.2, .85), (.5, 5.6, 2.55, 1.05, .75), (2.75, 5.35, -.95, .72, .55), (-.3, 6.7, 2.2, 1.1, .8), (1.3, 7.3, 1.9, 1.0, .7))):
        bev.blob("p", (R, h, R), (x, y, z), ms(KK[i % 4]), cr, seed=90 + i, subdiv=2 if i < 5 else 1, jit=.17)["held"] = True
    # ---- the house, from doors and shutters of other houses
    PX, PZ, PY = -1.55, -1.45, 3.1
    b(r, (3.3, .16, 3.0), (PX, PY - .08, PZ), "wood_d wood wood_l", 0)
    for i in range(5):
        if i % 2 == 0:
            s(r, (PX - 1.29 + .65 * i, PY - .15, PZ - 1.48), (PX - 1.29 + .65 * i, PY - .15, PZ + 1.48), .1, "wood", .16)
    for x, z in ((-2.9, -2.5), (-.35, -2.6), (-2.6, -.2)):
        s(r, (.25, 1.5, .4), (x, PY - .18, z), .18, "bark")
    bw = sides(r, .95, .85, (-1.25, -1.0))
    n = 5
    CO = ("sky", "cream", "coral", "mint", "hazard")
    b(r, (1.86, 1.7, 1.66), (-1.25, PY + .84, -1.0), "wood_d", 0)
    for j, w in enumerate(bw):
        for i in range(n):
            a = -w.L / 2 + w.L * (i + .5) / n
            if (j == 0 and i == 2) or (j == 1 and i in (3, 4)):
                continue
            w.box(a, PY + .84 + .03 * (i % 2), w.L / n - .03, 1.66, .08, CO[(i * 2 + j) % 5])
    bw[0].box(0, PY + .35, .36, .7, .08, "cream")
    bw[0].poly(rc(0, PY + 1.05, .36, .7), .014, "glow_window")
    bw[1].poly([(.16, PY + .02), (.86, PY + .02), (.86, PY + 1.3), (.16, PY + 1.3)], .014, "iron")   # open door
    w = bw[0]
    for e in (-1, 1):                                                   # roof of two shutters
        A, B_ = ((-2.5, PY + 1.5, .1), (-2.5, PY + 1.5, -2.1)) if e < 0 else ((0.0, PY + 1.5, -2.1), (0.0, PY + 1.5, .1))
        hexbox(r, [A, B_, (-1.25, PY + 2.35, B_[2]), (-1.25, PY + 2.35, A[2])], [(q[0], q[1] + .12, q[2]) for q in (A, B_, (-1.25, PY + 2.35, B_[2]), (-1.25, PY + 2.35, A[2]))], "coral" if e < 0 else "sky")
    for z in (-1.86, -.14):
        prismz(r, [(-2.15, PY + 1.6), (-.35, PY + 1.6), (-1.25, PY + 2.34)], z - .04, z + .04, "cream")
    # railing, the board with the rule
    for x, z in ((-3.1, -2.85), (-1.55, -2.85), (0, -2.85), (-3.1, .0), (0.0, -1.9)):
        bx(r, (.1, .9, .1), (x, PY + .42, z), "wood")
    for y in (.45, .84):
        s(r, (-3.12, PY + y, -2.85), (.02, PY + y, -2.85), .06, "wood_l", .1)
        s(r, (0, PY + y, -2.86), (0, PY + y, -1.8), .06, "wood_l", .1)
    w = Wall(r, (-3.1, -2.95), (0, -2.95))
    w.box(0, PY + .36, 2.7, .46, .06, "cream", -.04)
    w.text("NO BORDERS", 0, PY + .22, .17, "coral_d", .004, .28, 1.5)
    # ladder, a bucket on a rope
    for e in (-1, 1):
        s(r, (-3.42, .02, -1.0 + e * .24), (-3.14, PY + .5, -1.0 + e * .24), .08, "wood")
    for i in range(8):
        y = .35 + i * .37
        s(r, (-3.42 + .078 * y, y, -1.26), (-3.42 + .078 * y, y, -.74), .06, "wood_l")
    # ---- the swing
    sx, sz = 2.0, -.86
    bar_ = lambda t: tuple(Vector((.4, 3.5, .6)).lerp(Vector((2.75, 4.55, -1.5)), t))
    q0, q1 = bar_(.55), bar_(.86)
    xm, zm, ym = (q0[0] + q1[0]) / 2, (q0[2] + q1[2]) / 2, 3.7
    axle(s(r, (xm - .5, ym, zm), (xm + .5, ym, zm), .1, "wood_d"))
    for e in (-1, 1):
        axle(s(r, (xm + e * .42, ym, zm), tuple(Vector(bar_(.705 + e * .13)) + Vector((0, .02, 0))), .06, "wood_d"))
    p = pivot(r, "Anim_Swing", (xm, ym, zm))
    for e in (-1, 1):
        s(p, (e * .33, .04, 0), (e * .33, -3.12, 0), .05, "cream")
    b(p, (.86, .07, .32), (0, -3.12, 0), "coral", 0)
    # petals on the ground, a forgotten ball
    g, P = random.Random(5), []
    for _ in range(44):
        a, d, k, w_ = g.uniform(0, 6.28), math.sqrt(g.uniform(.1, 1)) * 3.35, g.uniform(.07, .13), g.uniform(0, 6.28)
        P.append(([(math.cos(a) * d + math.cos(w_ + t) * k * f_, math.sin(a) * d + math.sin(w_ + t) * k * f_) for t, f_ in ((0, 1.1), (1.5, .6), (3.14, .9), (4.7, .6))], g.choice(("blossom", "blossom_l"))))
    flat(r, P, .03)
    ball(r, (-1.2, .22, -3.2), .23, "coral white", 8, lambda k, i: i % 2)
    col(r, "Trunk", (1.1, 3, 1.1), (.3, 1.5, .5))
    col(r, "Ladder", (.3, 2.5, .7), (-3.35, 1.25, -1.0))
    NOTES["Place_Treehouse"] = f"Trunk at (0.3, 0.5). Anim_Swing turns around x, pivot ({xm:.2f}, {ym}, {zm:.2f}), checked for +-28 degrees; keep a circle of 2 m around it free. Crown is a mesh of its own and starts at 4.7 m. The platform (3.1 m) is not walkable, one can pass below."
