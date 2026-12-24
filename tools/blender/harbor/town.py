"""Rust Harbor: the town (package P2, docs/superpowers/specs/2026-12-23-rust-harbor-design.md, section 6).

The game camera looks from (-x, -z) and 50 degrees down. A house that can be entered: its walls on -z and -x are low in Body, what is
above the cut is Wall_S and Wall_W, the far walls are Wall_N and Wall_E, partitions are Inner_*, the roof is Roof. Roof, Wall_S and Wall_W
go while the player is inside. The container houses of Boxtown and nothing else have storeys: L0, L1 (floor at exactly 4.0), Roof.
Neon and lamps are glowing materials in Light_* groups. Most helpers are those of the border kit (checkpoint/places.py, west2.py: Wall, Hull,
skin, flat, stack ...), here in the colours of the harbor.
Spots for loot boxes in the notes: (x, z, yaw), yaw 0 = the front of the box looks to -z, 90 = to -x, 180 = to +z, 270 = to +x.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

from harbor import kit as _K
from harvest import kit as _h
from checkpoint import places as _P
from checkpoint import west2 as _W
from checkpoint.west2 import *  # noqa: F401,F403
from checkpoint.west2 import _gaps, _soup
from kit2 import contract
from harbor.kit import *  # noqa: F401,F403
from home import Home

# the border kit has put its own palette into the shared helpers and registered its houses: back to the harbor
_h.C, _h.GLOW = _K.C, _K.GLOW
for _q in (_h, _h.Y, _P, _W):
    _q.m = _K.m
PROPS.clear()
NOTES.clear()
STROKES.update({  # letters in a 1 x 1.6 field
    "Q": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (.55, .5, 1.1, -.12)),
    "?": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (.5, .8, 1, .8), (.5, .45, .5, .8), (.5, 0, .5, .12)),
    "'": ((.5, 1.3, .5, 1.7),),
    "&": ((0, 0, 0, .8), (0, .8, .8, .8), (.2, .8, .2, 1.6), (.2, 1.6, .8, 1.6), (.8, .8, .8, 1.6), (0, 0, 1, 0), (1, 0, 1, .5)),
    "6": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "9": ((0, .8, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, .8, 1, .8), (0, 0, 1, 0)),
    ",": ((.5, .1, .35, -.25),),
    "+": ((.5, .4, .5, 1.2), (.1, .8, .9, .8)),
    "=": ((.1, .6, .9, .6), (.1, 1.0, .9, 1.0)),
})
_raw = _h._make


def _line(*a, **k):
    """Fault reports name the line of the model in this file."""
    o = _raw(*a, **k)
    f = sys._getframe(1)
    while f is not None and (f.f_globals.get("__name__") != __name__ or f.f_code.co_name in _OWN):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _line

# Stilt huts reach below the ground: nothing of them is cut off at 0, and their lowest point counts as the ground.
DEEP = set()
_cull = _h.cull_ground


def _cull_deep(r):
    if r.name.split(".")[0] not in DEEP:
        _cull(r)
    elif r.name.startswith("Town_Stilt"):               # undersides that lie on the floor boards: never seen, they would flicker
        bpy.context.view_layer.update()
        for o in _h.meshes(r):
            mw = r.matrix_world.inverted() @ o.matrix_world
            n3 = mw.to_3x3().inverted().transposed()
            bm = bmesh.new()
            bm.from_mesh(o.data)
            down = [f for f in bm.faces if (n3 @ f.normal).normalized().z < -.98 and all(-.005 < (mw @ v.co).z < .06 for v in f.verts)]
            if down and len(down) < len(bm.faces):
                bmesh.ops.delete(bm, geom=down, context='FACES_ONLY')
                bm.to_mesh(o.data)
            bm.free()


_measure = contract.measure


def _measure_high(r):
    """The walks of Boxtown are placed at 4.0: their ground lies 4 m below their origin, so the check looks for it there."""
    q = _measure(r)
    if r.name.split(".")[0].replace("shown_", "").startswith(("Town_BoxDeck", "Town_BoxBridge")):
        q["ground"] += 4.0
    return q


_h.cull_ground, contract.measure = _cull_deep, _measure_high


# ================================================================ helpers

class Shell(Hull):
    """Hull of west2.py whose far walls are groups of their own (Wall_N, Wall_E). Openings: S, N in world x, W, E in world z."""

    def __init__(self, r, x0, x1, z0, z1, H, T, key, S=(), W=(), N=(), E=(), cut=1.0, tones=(0, 1, 2), colh=None):
        self.r, self.T, self.H, self.cut = r, T, H, cut
        self.x0, self.x1, self.z0, self.z1 = x0, x1, z0, z1
        self.xc, self.zc = (x0 + x1) / 2, (z0 + z1) / 2
        self.g = {q: group(r, "Wall_" + q) for q in "SWNE"}
        self.w = {"S": Wall(r, (x0, z0), (x1, z0)), "W": Wall(r, (x0, z1), (x0, z0)), "N": Wall(self.g["N"], (x1, z1), (x0, z1)), "E": Wall(self.g["E"], (x1, z0), (x1, z1))}
        self.up = {"S": self.g["S"], "W": self.g["W"], "N": None, "E": None}
        self.open = {"S": S, "W": W, "N": N, "E": E}
        for q, w in self.w.items():
            L = w.L / 2 + (T / 2 if q in "SN" else -T / 2)
            holes = [tuple(sorted((self.a(q, h[0]), self.a(q, h[1])))) + tuple(h[2:4]) for h in self.open[q]]
            w.solid(self.up[q], -L, L, H, T, key, holes, cut if self.up[q] else None, tones=tones)
            doors = [((h[0] + h[1]) / 2, h[1] - h[0]) for h in self.open[q] if h[2] < .1]
            ax, d, a0, a1 = {"S": ("z", z0, x0 - T / 2, x1 + T / 2), "N": ("z", z1, x0 - T / 2, x1 + T / 2), "W": ("x", x0, z0, z1), "E": ("x", x1, z0, z1)}[q]
            wallcol(r, ax, d, a0, a1, colh or min(H, 3.2), doors, T, "Wall_" + q)

    def out(self, q, up=True):
        w = self.top(q)
        w = w.on(w.r if up or q in "NE" else self.r)
        w.c = self.w[q].c + self.w[q].n * (self.T / 2)
        return w

    def inn(self, q):
        """Inner face of the north or east wall, seen from inside: a = x - xc or zc - z."""
        t = self.T / 2
        return Wall(self.g[q], (self.x0, self.z1 - t), (self.x1, self.z1 - t)) if q == "N" else Wall(self.g[q], (self.x1 - t, self.z1), (self.x1 - t, self.z0))

    def doors(self, q):
        return [(min(self.a(q, h[0]), self.a(q, h[1])), max(self.a(q, h[0]), self.a(q, h[1]))) for h in self.open[q] if h[2] < .1]

    def runs(self, q, gap=.18):
        """Stretches of the outer face beside the doors, for plinths and cladding."""
        L = self.w[q].L / 2 + (self.T / 2 if q in "SN" else -self.T / 2)
        return _gaps(-L, L, [(a - gap, d + gap) for a, d in self.doors(q)])

    def plinth(self, h, d, key, sides="SWNE"):
        for i, q in enumerate(sides):
            w = self.out(q, False)
            for a0, a1 in self.runs(q):
                w.box((a0 + a1) / 2, h / 2 + .01, a1 - a0 + (.1 if q in "SN" else -.02), h, d, key, d / 2 - .03)

    def clad(self, q, y0, y1, step, wd, key, d=None, t=.014, seed=1, share=1.0):
        """Boards or ribs on an outer face, upright, left out at the openings. d: thick battens instead of painted ones."""
        g = random.Random(seed)
        L = self.w[q].L / 2 + (self.T / 2 if q in "SN" else -self.T / 2)
        holes = [(min(self.a(q, h[0]), self.a(q, h[1])) - .16, max(self.a(q, h[0]), self.a(q, h[1])) + .16, h[2] - .14, h[3] + .14) for h in self.open[q]]
        keys = key.split()
        lo, hi = [], []
        n = max(1, round(2 * L / step))
        for i in range(n):
            a = -L + 2 * L * (i + .5) / n
            if g.random() > share:
                continue
            k = g.choice(keys)
            for u, v in _gaps(y0, y1, [(h[2], h[3]) for h in holes if h[0] - wd / 2 < a < h[1] + wd / 2]):
                for p, e, dst in ((u, min(v, self.cut - .02), lo), (max(u, self.cut + .06), v, hi)) if self.up[q] else ((u, v, hi),):
                    if e - p > .12:
                        dst.append((rc(a, (p + e) / 2, wd, e - p), k))
        for dst, up in ((lo, False), (hi, True)):
            if dst and d:
                w = self.out(q, up)
                for pts, k in dst:
                    w.box((pts[0][0] + pts[1][0]) / 2, (pts[0][1] + pts[2][1]) / 2, wd, pts[2][1] - pts[0][1], d, k, d / 2 - .01)
            elif dst:
                self.out(q, up).many(dst, t)


def house(name, size, budget, swap=(), deep=False, **k):
    """swap = {colour: colour used instead}: keeps the number of materials (draw calls) low."""
    if deep:
        DEEP.add(name)

    def deco(fn):
        def run(r):
            fn(r)
            to = {m(a).name: m(d) for a, d in dict(swap).items()}
            for o in r.children_recursive:
                if o.type == 'MESH' and not o.name.startswith("COL_"):
                    for i, q in enumerate(o.data.materials):
                        if q.name in to:
                            o.data.materials[i] = to[q.name]
            _P.unstick(r)
        prop(name, size, budget, **k)(run)
        PROPS[name]["deep"] = deep
        return fn
    return deco


def gable(top, x0, x1, z0, z1, H, RY, keys, rows, cols, seed, over=.4, axis="x", T=.3, wall="wood", trim="wood_d", light=.12, ends=(1, 1), lip=.06):
    """Saddle roof over a block, ridge along axis; its two gable walls belong to it as well."""
    P = (lambda u, y, v: (u, y, v)) if axis == "x" else (lambda u, y, v: (v, y, u))
    if axis == "z":
        x0, x1, z0, z1 = z0, z1, x0, x1
    zc, hz = (z0 + z1) / 2, (z1 - z0) / 2
    k = (RY - H) / hz
    up = T / 2 * k + .05            # clear of the outer top edge of the walls
    ye = H - over * k + up
    for e in (-1, 1):
        ze = zc + e * (hz + over)
        slope(top, P(x0 - over, ye, ze), P(x1 + over, ye, ze), P(x1 + over, RY + up, zc), P(x0 - over, RY + up, zc), rows, cols, keys, seed + e, lip, None, light)
        for x in (x0 - over, x1 + over):
            s(top, P(x, ye - .08, ze), P(x, RY + up - .08, zc), .1, trim, .26)
    s(top, P(x0 - over - .06, RY + up + .04, zc), P(x1 + over + .06, RY + up + .04, zc), .2, trim, .14)
    for x, on_ in zip((x0, x1), ends):
        if on_:
            Wall(top, P(x, 0, z1)[::2], P(x, 0, z0)[::2]).slab(T, [([(-hz - T / 2, H - .02), (hz + T / 2, H - .02), (0, RY - .02)], 0, 0, 0)], wall)


def fish(r, at, L, key="fish fish_d", yaw=0.0, rot=None, h=.32, w=.2):
    """Low fish along x, nose to -x; h, w in lengths. Second colour: back and tail."""
    H, W_ = L * h / 2, L * w / 2
    V = [(-.5 * L, 0, 0), (-.14 * L, H, 0), (-.14 * L, -.02 * L, W_), (-.14 * L, -H, 0), (-.14 * L, -.02 * L, -W_), (.3 * L, .035 * L, 0), (.3 * L, -.035 * L, 0),
         (.27 * L, .04 * L, 0), (.27 * L, -.04 * L, 0), (.5 * L, .17 * L, .008), (.5 * L, .17 * L, -.008), (.5 * L, -.17 * L, .008), (.5 * L, -.17 * L, -.008)]
    F = [[0, 1, 2], [0, 2, 3], [0, 3, 4], [0, 4, 1], [1, 5, 2], [2, 5, 6], [2, 6, 3], [1, 4, 5], [4, 6, 5], [4, 3, 6], [7, 9, 11, 8], [7, 8, 12, 10], [9, 10, 12, 11], [7, 10, 9], [8, 11, 12]]
    k = len(key.split()) - 1
    return mesh(r, V, F, key, [k, 0, 0, k, k, 0, 0, k, 0, 0] + [k] * 5, at, rot or (0, yaw, 0))


def fishy(a, y, L, sg=1, h=.42):
    """Silhouette of a fish on a wall, nose to -a (sg 1)."""
    return [(a + sg * u * L, y + v * L) for u, v in ((-.5, 0), (-.3, h * .36), (-.05, h * .5), (.2, h * .24), (.3, .05), (.5, h * .44), (.44, 0), (.5, -h * .44), (.3, -.05), (.2, -h * .24), (-.05, -h * .5), (-.3, -h * .36))]


def neon(w, word, a, y, size, key, o=.1, sw=.17, gap=1.45):
    """Glowing letters that stand a hand off their wall; w belongs to a Light_ group."""
    letters(w, word, a, y, size, key, o, o + .06, sw, gap)


def wire(w, pts, wd, key, o=.12, loop=False):
    """Bent neon tube on a wall."""
    pts = list(pts)
    for p, q in zip(pts, pts[1:] + (pts[:1] if loop else [])):
        w.bar(p[0], p[1], q[0], q[1], wd, key, o, .06)


def table(r, x, z, w, d, key="wood", h=.76, yaw=0, leg="wood_d", y=0.0, one=False):
    p = spot(r, x, z, yaw, y)
    bx(p, (w, .07, d), (0, h - .035, 0), key)
    if one:
        c(p, .05, h - .06, (0, (h - .06) / 2, 0), leg, 6)
        c(p, .24, .05, (0, .035, 0), leg, 7)
    else:
        for ex in (-1, 1):
            for ez in (-1, 1):
                bx(p, (.07, h - .06, .07), (ex * (w / 2 - .08), (h - .06) / 2, ez * (d / 2 - .08)), leg)
    return p


def round_table(r, x, z, R, key="wood", h=.76, leg="iron", y=0.0, n=10):
    p = spot(r, x, z, 0, y)
    c(p, R, .06, (0, h - .03, 0), key, n)
    c(p, .05, h - .06, (0, (h - .06) / 2, 0), leg, 6)
    c(p, R * .55, .05, (0, .035, 0), leg, 7)
    return p


def stool(r, x, z, h=.5, seat="red", leg="steel_d", y=0.0, R=.19):
    c(r, R, .09, (x, y + h - .045, z), seat, 8)
    c(r, .04, h - .08, (x, y + (h - .08) / 2, z), leg, 5)
    c(r, R * .85, .04, (x, y + .03, z), leg, 7)


def bed(r, x, z, yaw, blanket="blue", frame="wood_d", w=1.0, L=2.0, y=0.0, pillow="white", messy=0, h=.42):
    """Head at +z, side to walk up to is free. Used footprint w x L."""
    p = spot(r, x, z, yaw, y)
    bx(p, (w, .16, L), (0, h - .16, 0), frame)
    for ez, hh in ((-1, h + .12), (1, h + .5)):
        bx(p, (w + .04, hh, .07), (0, hh / 2, ez * (L / 2 + .02)), frame)
    b(p, (w - .06, .16, L - .08), (0, h, 0), "white", 0)
    b(p, (w + .02, .1, L * .62), (0, h + .055, -L * .16), blanket, 0)
    if messy:
        b(p, (w * .6, .12, .4), (w * .14, h + .13, L * .06), blanket, 0, rot_y=messy)
    b(p, (w * .66, .13, .36), (0, h + .12, L * .34), pillow, 0, rot_y=messy)
    return p


def sofa(r, x, z, yaw, w, key="red_d red red", y=0.0, d=.8, cushions=()):
    p = spot(r, x, z, yaw, y)
    b(p, (w, .3, d), (0, .25, 0), key, 0)
    b(p, (w, .55, .24), (0, .62, d / 2 - .12), key, 0)
    for e in (-1, 1):
        b(p, (.2, .42, d + .02), (e * (w / 2 - .1), .43, 0), key, 0)
        for ez in (-1, 1):
            bx(p, (.07, .12, .07), (e * (w / 2 - .12), .06, ez * (d / 2 - .1)), "wood_d")
    n = max(1, round(w / .85))
    for i in range(n):
        q = (w - .4) / n
        b(p, (q - .03, .13, d - .28), (-w / 2 + .2 + q * (i + .5), .455, -.12), key.split()[-1], 0)
    for i, k in enumerate(cushions):
        b(p, (.34, .32, .12), (-w / 2 + .42 + i * .5, .66, .1), k, 0, rot=(-14, 0, 8 - 16 * (i % 2)))
    return p


def bottles(r, x0, x1, y, z, seed, keys=("green", "brass", "glass", "red", "teal"), step=.15, h=(.18, .3), along="x"):
    g = random.Random(seed)
    a = x0
    while a <= x1 + 1e-6:
        q = g.uniform(*h)
        if g.random() < .84:
            at = (a, y + q / 2, z) if along == "x" else (z, y + q / 2, a)
            bx(r, (.075, q, .075), at, g.choice(keys))
            bx(r, (.035, .09, .035), (at[0], y + q + .04, at[2]), "white" if g.random() < .3 else "wood_d")
        a += step


def rug(fl, pts, key, inner=None, y=.034, e=.16):
    flat(fl, [(pts, key)], y)
    if inner:
        cx, cz = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
        hx, hz = max(p[0] for p in pts) - cx, max(p[1] for p in pts) - cz
        flat(fl, [([(cx + (x - cx) * (1 - e / hx), cz + (z - cz) * (1 - e / hz)) for x, z in pts], inner)], y + .012)


def disc(x, z, R, n=12, sx=1.0, sz=1.0, a0=0.0):
    return [(x + math.cos(a0 + 2 * math.pi * i / n) * R * sx, z + math.sin(a0 + 2 * math.pi * i / n) * R * sz) for i in range(n)]


def picture(w, a, y, wd, ht, key, frame="wood_d", art=(), t=.014, tilt=0.0):
    """Framed picture; art = [(points from its middle, colour)]."""
    w.box(a, y, wd + .12, ht + .12, .06, frame, .01)
    w.quad(a, y, wd, ht, .04 + t, key)
    for i, (pts, k) in enumerate(art):
        w.poly([(a + p, y + q) for p, q in pts], .052 + t + .011 * i, k)


def lamp(r, lit, x, y, z, y1, shade="iron", glow="glow_window", R=.24):
    """Hanging lamp: cord from y1 down to y."""
    s(r, (x, y + .1, z), (x, y1, z), .03, "iron")
    rev(r, [(0, R), (.16, R * .4), (.2, .03)], (x, y, z), shade, 7)
    c(lit, R * .62, .05, (x, y - .02, z), glow, 7)


def rope_pts(R, turns, n, y0=0.0, dy=.05, at=(0, 0)):
    return [(at[0] + math.cos(2 * math.pi * i / n) * R, y0 + dy * i / n, at[1] + math.sin(2 * math.pi * i / n) * R) for i in range(int(turns * n) + 1)]


def coil(r, x, y, z, R=.26, key="rope", k=3):
    for i in range(k):
        hold(hoop(r, R - .02 * (i % 2), .05, (x, y + .05 + i * .085, z), key, 8, 4))


def buoy(r, at, R, key="buoy", key2="white", rot=None):
    hold(rev(r, [(-R * 1.3, 0), (-R * .8, R * .75), (0, R), (R * .8, R * .75), (R * 1.3, R * .12), (R * 1.6, 0)], at, key + " " + key2, 7, lambda k, i: 1 if k == 2 else 0, rot=rot))


def sign_group(r):
    """Light_Neon on a facade: it hangs below Roof_Sign, so it goes with the roof while the player is inside."""
    return pivot(pivot(r, "Roof_Sign"), "Light_Neon")


def on_roof(top, pts, y, key):
    """Painted on a flat roof."""
    return skin(top, [([(x, y, z) for x, z in pts], key, (0, 1, 0))])


def extr_x(r, pts, t, key):
    """Board standing in the plane x = const: outline (x, y, z), thickness t."""
    lo, hi = [(x - t / 2, y, z) for x, y, z in pts], [(x + t / 2, y, z) for x, y, z in pts]
    n = len(pts)
    mid = sum((Vector(p) for p in pts), Vector()) / n
    F = [(lo, key, (-1, 0, 0)), (hi, key, (1, 0, 0))]
    for i in range(n):
        a, d = Vector(pts[i]), Vector(pts[(i + 1) % n])
        out = Vector((0, (d - a).z, -(d - a).y))
        if out.dot((a + d) / 2 - mid) < 0:
            out = -out
        F.append(([lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]], key, tuple(out)))
    return skin(r, F)


def clothes(p, a, e, seed, keys=("white", "red", "sky", "banana", "pink", "teal_l"), n=6, drop=.2, w=.8):
    """Washing line between two points with shirts, trousers and socks."""
    g = random.Random(seed)
    L = sag(a, e, drop, 6)
    for u, v in zip(L, L[1:]):
        hold(s(p, u, v, .025, "white"))
    A, E = Vector(a), Vector(e)
    d = (E - A).normalized()
    nn = Vector((d.z, 0, -d.x))
    F = []
    for i in range(n):
        t = (i + .7) / (n + .4)
        o = A.lerp(E, t) - Vector((0, drop * 4 * t * (1 - t) + .01, 0))
        k, kind, h = g.choice(keys), g.randrange(3), g.uniform(.75, 1.05)
        P = lambda u, y: o + d * u * w - Vector((0, y, 0))
        if kind == 0:
            sh = [[(-.3, 0), (.3, 0), (.3, h), (-.3, h)], [(-.52, .02), (-.3, 0), (-.3, .22), (-.48, .26)], [(.3, 0), (.52, .02), (.48, .26), (.3, .22)]]
        elif kind == 1:
            sh = [[(-.3, 0), (.3, 0), (.3, .2), (-.3, .2)], [(-.3, .2), (-.02, .2), (-.08, h + .1), (-.32, h + .1)], [(.02, .2), (.3, .2), (.32, h + .1), (.08, h + .1)]]
        else:
            sh = [[(-.42, 0), (.42, 0), (.42, h * .8), (-.42, h * .8)]]
        for q in sh:
            for sg in (-1, 1):
                F.append(([tuple(P(u, y) + nn * sg * .008) for u, y in q], k, tuple(nn * sg)))
    skin(p, F)


_OWN = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | set(vars(Shell)) | set(vars(Hull)) | {"put", "<listcomp>", "<genexpr>", "<lambda>"}


# ================================================================ at the fish market

@house("Town_Smokehouse", (8, 7, 7), 5000, dict(wood_l="wood", concrete_l="concrete", steel="fish_d", fish="brass", rust_d="rust"))
def smokehouse(r):
    """Smoked since 1911. The owner has been gone for years, the fire has not. Somebody keeps turning the fish."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Embers")
    g = random.Random(3)
    X, Z0, Z1, H, T = 3.4, -2.75, 2.95, 2.8, .28
    flat(fl, tiles(-X, X, Z0, Z1, 7, 6, lambda i, j: g.choice(("concrete", "concrete_d", "concrete"))) + [(rect(-1.9, .1, -3.5, Z0), "concrete_d"), (rect(X, 3.95, -1.4, .6), "concrete_d")])
    flat(fl, [(blot(1.7, .4, .8, 4, 9), "char"), (blot(-1.6, .2, .5, 5, 8), "char")], .034)
    h = Shell(r, -X, X, Z0, Z1, H, T, "wood_d wood_d bark", S=[(-1.8, 0, 0, 2.2), (1.3, 2.5, 1.35, 2.1)], W=[(-.8, .8, 1.3, 2.0)], E=[(-1.3, .5, 0, 2.2)])
    for q in "SWNE":
        h.clad(q, .5, H - .02, .44, .36, "wood wood wood_d bark", seed=ord(q))
    h.plinth(.52, .12, "concrete_d rust rust")
    h.door("S", 0, "rust")
    h.door("E", 0, "rust")
    h.glass("S", 1, "teal", "glass", 1)
    h.glass("W", 0, "teal", "glass", 1)
    gable(top, -X, X, Z0, Z1, H, 4.75, ("teal_d", "teal", "rust", "teal_d", "rust_d"), 5, 6, 5, .36, "x", T, "wood")
    # louvre on the ridge that lets the smoke out, and the brick chimney at the back
    b(top, (1.9, .64, 1.0), (-1.2, 5.1, .1), "wood_d", 0)
    for i in range(3):
        for e in (-1, 1):
            hold(bx(top, (1.8, .06, .2), (-1.2, 4.93 + i * .17, .1 + e * .52), "wood", rot=(e * 34, 0, 0)))
    for e in (-1, 1):
        hexbox(top, [(-2.3, 5.2, .1 + e * .75), (-.1, 5.2, .1 + e * .75), (-.1, 5.66, .1), (-2.3, 5.66, .1)], [(-2.3, 5.28, .1 + e * .75), (-.1, 5.28, .1 + e * .75), (-.1, 5.74, .1), (-2.3, 5.74, .1)], "rust")
    b(top, (.95, 2.9, .95), (2.2, 5.2, 1.7), "rust rust coral_d", 0)
    for y in (5.0, 5.6, 6.2):
        b(top, (1.0, .1, 1.0), (2.2, y, 1.7), "concrete_d", 0)
    b(top, (1.2, .2, 1.2), (2.2, 6.66, 1.7), "concrete_d", 0)
    c(top, .26, .26, (2.2, 6.84, 1.7), "char", 7)
    # the wooden herring over the door, cooked golden
    f = Wall(top, (-X - T / 2, Z1), (-X - T / 2, Z0))
    f.plate(fishy(0, 3.36, 3.0, 1, .36), -.02, .14, "brass")
    f.poly(fishy(.05, 3.36, 1.9, 1, .16), .154, "hazard")
    f.disc(-1.1, 3.42, .08, .154, "char", 7)
    f = h.out("W")
    f.box(0, 2.42, 2.3, .42, .07, "cream", .02)
    f.text("SMOKED", 0, 2.28, .19, "red_d", .069, .26)
    # ---- the ovens: a brick front along the north wall with three iron doors
    b(r, (4.4, 1.5, .95), (.75, .76, 2.3), "rust rust coral_d", 0)
    b(r, (4.6, .12, 1.1), (.75, 1.56, 2.27), "concrete_d", 0)
    k = Wall(r, (-1.45, 1.825), (2.95, 1.825))
    for i in range(3):
        a = -1.4 + i * 1.4
        k.box(a, .85, 1.0, .95, .08, "iron", .03)
        Wall(lit, (-1.45, 1.825), (2.95, 1.825)).many([(rc(a - .26 + j * .26, .56, .15, .12), "glow_amber" if j != i else "glow_red") for j in range(3)], .084)
        k.box(a + .38, .9, .07, .3, .07, "brass", .1)
        for y in (.6, 1.12):
            k.box(a - .45, y, .16, .1, .05, "rust", .09)
    b(r, (1.1, .9, .8), (2.2, 2.02, 2.33), "rust rust rust", 0, taper=.85)
    col(r, "Oven", (4.5, 1.6, 1.0), (.75, .8, 2.3))
    # ---- two racks with golden fish; one can walk around them
    for x in (-1.95, 1.55):
        for zz in (-.95, .85):
            for e in (-1, 1):
                s(r, (x + e * .42, .02, zz), (x, 1.95, zz), .07, "wood_d")
        for y, dx in ((1.88, 0), (1.1, -.2), (1.1, .2)):
            s(r, (x + dx, y, -1.05), (x + dx, y, .95), .05, "iron")
        for j in range(6):
            zz = -.8 + j * .31
            hold(fish(r, (x, 1.62, zz), .5, "brass hazard_d" if j % 3 else "fish_d hazard_d", rot=(0, 90, 90), h=.34, w=.3))
            if j % 2 == 0:
                hold(fish(r, (x - .2, .84, zz + .1), .5, "brass hazard_d", rot=(0, 90, 90), h=.34, w=.3))
                hold(fish(r, (x + .2, .84, zz), .5, "brass hazard_d", rot=(0, 90, 90), h=.34, w=.3))
        col(r, "Rack", (.9, 1.9, 2.0), (x, .95, -.05))
    # firewood, bellows, a chair with a pipe on it: he is only out for a minute
    for i, (x, y) in enumerate(((-2.95, .14), (-2.65, .14), (-2.35, .14), (-2.8, .38), (-2.5, .38), (-2.65, .62))):
        hold(log(r, (x, y, 1.9), (x + .02, y, 2.72), .13, "wood_d wood_l", 6))
    col(r, "Wood", (.95, .8, .9), (-2.65, .4, 2.3))
    chair(r, 2.95, -2.2, 235, "wood", "red")
    col(r, "Chair", (.5, .9, .5), (2.95, .45, -2.2))
    ie = h.inn("E")
    picture(ie, h.zc + 2.1, 1.75, .7, .5, "cream", "wood_d", [(fishy(0, 0, .5), "teal")])
    NOTES["Town_Smokehouse"] = "Doors: south x -0.9 (1.8 m), east z -0.4 (1.8 m). Two fish racks at x -1.95 and 1.55 (z -1..0.95), ovens along the north wall. Boxes: (-0.25, 0.9, 0) in front of the ovens stays free; good: (-2.9, -1.95, 270), (0.2, -2.25, 180)."


@house("Town_NetLoft", (10, 8, 8), 5000, dict(wood_l="wood", concrete_l="concrete", steel="fish_d", rope_d="rope", glass_d="blue_d", sky="glass", red_d="red"))
def netloft(r):
    """Nets are mended here with songs. A song has as many verses as the hole has meshes; the big hole is still being sung about."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    X, Z0, Z1, H, T = 4.3, -3.1, 3.3, 3.0, .28
    flat(fl, planks(-X, X, Z0, Z1, 5, ("wood", "wood_d", "wood", "wood_l"), .64) + [(rect(-1.4, 1.4, -3.95, Z0), "concrete"), (rect(-4.95, -X, .1, 2.1), "concrete")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "blue_d blue cream", S=[(-1.2, 1.2, 0, 2.5), (-3.7, -2.1, 1.3, 2.3), (2.1, 3.7, 1.3, 2.3)], W=[(.2, 2.0, 0, 2.3), (-2.3, -.9, 1.3, 2.3)], E=[(-1.6, 1.4, 1.3, 2.4)])
    for q in "SWNE":                                                    # lapped boards
        for y in (.62, 1.24, 1.86, 2.48):
            for up in (False, True):
                if q in "NE" and not up or (y < 1) == up and q in "SW":
                    continue
                w = h.out(q, up)
                hol = [(min(h.a(q, o[0]), h.a(q, o[1])) - .14, max(h.a(q, o[0]), h.a(q, o[1])) + .14) for o in h.open[q] if o[2] - .1 < y < o[3] + .1]
                L = h.w[q].L / 2 + (T / 2 if q in "SN" else -T / 2)
                w.many([(rc((a0 + a1) / 2, y, a1 - a0, .07), "blue_d") for a0, a1 in _gaps(-L, L, hol)], .014)
    h.plinth(.34, .1, "concrete")
    h.door("S", 0, "cream")
    h.door("W", 0, "cream")
    for q, k in (("S", 1), ("S", 2), ("W", 1), ("E", 0)):
        h.glass(q, k, "cream", "glass", 1, 1)
    # a high gambrel roof across, its front gable with a loading door and a hoist
    prof = [(-X - .4, H - .1), (-3.35, 5.1), (0, 6.75), (3.35, 5.1), (X + .4, H - .1)]
    for i in range(4):
        (xa, ya), (xb, yb) = prof[i], prof[i + 1]
        lo, hi = ((xa, ya), (xb, yb)) if ya < yb else ((xb, yb), (xa, ya))
        slope(top, (lo[0], lo[1], -3.65), (lo[0], lo[1], 3.8), (hi[0], hi[1], 3.8), (hi[0], hi[1], -3.65), 4 if i in (0, 3) else 5, 5, ("red", "red_d", "red", "coral_d", "rust"), 20 + i, .06, "red_d", .1)
        for z in (-3.65, 3.8):
            s(top, (xa, ya - .1, z), (xb, yb - .1, z), .1, "cream", .24)
    s(top, (0, 6.8, -3.72), (0, 6.8, 3.86), .22, "cream", .16)
    gab = [(-X - T / 2, H - .02), (X + T / 2, H - .02), (3.3, 4.96), (0, 6.6), (-3.3, 4.96)]
    f = Wall(top, (-X, Z0), (X, Z0))
    f.slab(T, [(gab, 0, 0, 0)], "blue")
    Wall(top, (X, Z1), (-X, Z1)).slab(T, [(gab, 0, 0, 0)], "blue")
    f = Wall(top, (-X, Z0 - T / 2), (X, Z0 - T / 2))
    f.box(0, 4.35, 1.7, 1.9, .1, "cream", .0)
    f.box(0, 4.35, 1.44, 1.66, .08, "wood_d", .04)
    for e in (-1, 1):
        f.bar(e * .08, 3.6, e * .64, 5.1, .12, "wood", .1, .06)
    s(top, (0, 5.72, -2.9), (0, 5.72, -3.72), .18, "wood_d", .22)
    s(top, (0, 5.62, -3.62), (0, 4.4, -3.62), .04, "rope")
    hold(ball(top, (0, 5.52, -3.62), .15, "iron", 7))
    # crow's nest on the ridge
    rev(top, [(0, .5), (.55, .62), (.6, .62), (.6, .54), (.1, .44)], (0, 6.75, 1.4), "wood_d wood cream", 8, lambda k, i: 2 if k == 1 else i % 2)
    s(top, (0, 6.6, 1.4), (0, 7.86, 1.4), .09, "wood_d")
    for sg in (-1, 1):
        skin(top, [([(0 + sg * .01, 7.8, 1.4), (sg * .01, 7.45, 1.4), (sg * .01, 7.62, .7)], "red", (sg, 0, 0))])
    # the catch of the day hangs from the hoist: a net full of corks
    hold(rev(top, [(-.62, .12), (-.4, .34), (0, .4), (.35, .24), (.62, .05)], (0, 3.98, -3.66), "rope canvas", 8, lambda k, i: (k + i) % 2))
    for i in range(6):
        t = i * 1.05
        hold(ball(top, (math.cos(t) * .38, 3.86 + .14 * (i % 3), -3.66 + math.sin(t) * .32), .12, "buoy", 6))
    f = h.out("S")
    f.box(0, 2.83, 3.3, .36, .1, "cream", .1)
    f.text("NETS & KNOTS", 0, 2.71, .15, "blue_d", .164, .26, 1.42)
    # ---- inside: the net is stretched over two trestles, with a hole that somebody is still working on
    zt = .55
    for x in (-1.75, 1.75):
        for zz in (-.75, .75):
            for e in (-1, 1):
                s(r, (x + e * .3, .02, zt + zz), (x, .92, zt + zz), .08, "wood")
        s(r, (x, .9, zt - .95), (x, .9, zt + .95), .1, "wood_d")
    F = []
    for i in range(9):                                                  # knotted net: strips in both directions, the hole left open
        z = zt - .8 + i * .2
        for u, v in ((-2.0, -.1), (.75, 2.0)) if 3 <= i <= 6 else ((-2.0, 2.0),):
            F.append(([(u, .966, z - .02), (v, .966, z - .02), (v, .966, z + .02), (u, .966, z + .02)], "teal", (0, 1, 0)))
    for i in range(20):
        x = -1.95 + i * .205
        for u, v in ((-.8, -.25), (.42, .8)) if -.1 < x < .75 else ((-.8, .8),):
            F.append(([(x - .02, .978, zt + u), (x + .02, .978, zt + u), (x + .02, .978, zt + v), (x - .02, .978, zt + v)], "teal_d", (0, 1, 0)))
    skin(r, F)
    for x in (-1.98, 1.98):                                               # its ends hang down
        skin(r, [([(x, .97, zt - .8 + i * .2), (x, .97, zt - .76 + i * .2), (x * 1.04, .2, zt - .74 + i * .2), (x * 1.04, .2, zt - .78 + i * .2)], "teal", (-1 if x < 0 else 1, 0, 0)) for i in range(9)])
    col(r, "Net", (4.1, 1.0, 1.9), (0, .5, zt))
    stool(r, .3, -1.05, .5, "wood")
    # floats on the wall, spools, the shelf of the song books
    n = h.inn("N")
    for i in range(7):
        a = -3.4 + i * .62
        n.bar(a, 2.7, a, 2.25 - .16 * (i % 3), .03, "rope", .1)
        hold(ball(n.r, n.at(a, 2.1 - .16 * (i % 3), .16), .19, ("buoy", "white", "teal")[i % 3], 7))
    for i in range(3):
        for j in range(2 if i < 2 else 1):
            x = 1.7 + i * .85
            hold(c(r, .33, .1, (x, .07 + j * .68, 2.8), "wood_d", 9))
            hold(c(r, .24, .5, (x, .37 + j * .68, 2.8), ("rope", "red", "teal")[(i + j) % 3], 9))
            hold(c(r, .33, .1, (x, .66 + j * .68, 2.8), "wood_d", 9))
    col(r, "Spools", (2.6, 1.3, .8), (2.55, .65, 2.8))
    shelf(r, -2.6, 2.92, 2.6, 1.7, 0, "wood_d", 3, ("red", "blue", "cream", "teal"), 6)
    col(r, "Shelf", (2.6, 1.7, .5), (-2.6, .85, 2.9))
    for i in range(5):                                                    # a heap of nets in the corner, somebody sleeps on it
        hold(bev.blob("p", (.62 - .05 * i, .3, .5), (3.35 - .1 * (i % 2), .22 + .06 * i, -1.6 + .32 * i - .5), ms(("teal_d teal teal", "rope_d rope rope")[i % 2]), r, seed=i, subdiv=1, jit=.2, squash_below=-.6))
    b(r, (.5, .16, .36), (3.4, .64, -.75), "white", 0, rot_y=12)
    col(r, "Heap", (1.3, .7, 2.0), (3.4, .35, -1.45))
    for x in (-1.75, 1.75):                                                  # two lamps on poles at the trestles
        s(r, (x, .9, zt + .9), (x, 1.9, zt + .9), .05, "iron")
        s(r, (x, 1.88, zt + .92), (x * .72, 1.96, zt + .55), .05, "iron")
        rev(r, [(0, .2), (.16, .05)], (x * .72, 1.84, zt + .5), "red", 7)
        c(lit, .13, .04, (x * .72, 1.83, zt + .5), "glow_window", 7)
    NOTES["Town_NetLoft"] = "Doors: south x 0 (2.4 m), west z 1.1 (1.8 m). Net on trestles in the middle (x -2..2, z -0.4..1.5), aisles 1.3 m and more around it. Boxes: (-3.75, -2.35, 270), (1.7, -2.6, 180)."


# ================================================================ Anchor Street: three narrow shops

@house("Town_Tattoo", (8, 5.5, 8), 5000, dict(steel="iron", steel_d="iron", wood_l="wood", pink_d="violet_d", rust_d="red_d"))
def tattoo(r):
    """Every sailor got the same anchor. It was the only thing he could draw. Behind the curtain: forty years of practice, all anchors."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), sign_group(r)
    X, Z0, Z1, H, T = 3.7, -3.4, 3.7, 3.3, .28
    flat(fl, tiles(-X, X, Z0, Z1, 8, 8, lambda i, j: "white" if (i + j) % 2 else "black") + [(rect(-2.7, -.7, -3.98, Z0), "violet_d"), (rect(X, 3.96, 1.2, 3.0), "violet_d")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "black violet_d red_d", S=[(-2.6, -.8, 0, 2.4), (.1, 3.2, .95, 2.5)], E=[(1.2, 3.0, 0, 2.3)], W=[(-1.9, .1, 1.3, 2.3)], N=())
    h.plinth(.5, .1, "black")
    h.door("S", 0, "pink")
    h.door("E", 0, "pink")
    h.glass("S", 1, "black", "glass_d", 1)
    h.glass("W", 0, "black", "glass_d", 1)
    f = h.out("S")
    fb = h.out("S", False)
    for a0, a1 in h.runs("S", .3):                                      # tiles up to the window
        n = round((a1 - a0) / .3)
        fb.many([(rc(a0 + (a1 - a0) * (i + .5) / n, .74 - .15 + .27 * j, (a1 - a0) / n - .03, .24), "pink" if (i + j) % 3 == 0 else "violet") for i in range(n) for j in range(1) if n], .014)
    # a front that is higher than the house, stepped like a ship's stern, a swallow and an anchor
    P = [(-X - .16, H - .02), (X + .16, H - .02), (X + .16, 4.1), (2.5, 4.1), (2.5, 4.7), (1.5, 4.7), (1.5, 5.3), (-1.5, 5.3), (-1.5, 4.7), (-2.5, 4.7), (-2.5, 4.1), (-X - .16, 4.1)]
    Wall(top, (-X, Z0), (X, Z0)).slab(.34, [(P, 1, 0, 0)], "violet_d pink")
    q = Wall(top, (-X, Z0 - .17), (X, Z0 - .17))
    l_ = Wall(lit, (-X, Z0 - .17), (X, Z0 - .17))
    q.box(0, 3.42, 6.4, .8, .12, "black", .05)
    neon(l_, "TATTOO", 0, 3.18, .36, "glow_pink", .12, .2, 1.65)
    ring_ = [(math.cos(math.pi * i / 6) * .24, 4.96 + math.sin(math.pi * i / 6) * .2) for i in range(0, 13)]
    wire(l_, ring_[:-1], .06, "glow_teal", .06, True)
    wire(l_, [(0, 4.75), (0, 4.0)], .075, "glow_teal", .075)
    wire(l_, [(-.32, 4.6), (.32, 4.6)], .06, "glow_teal", .09)
    wire(l_, [(-.72, 4.38), (-.52, 4.1), (0, 3.98), (.52, 4.1), (.72, 4.38)], .07, "glow_teal", .09)
    for e in (-1, 1):
        wire(l_, [(e * 3.2, 3.95), (e * 2.0, 3.95), (e * 1.7, 4.36)], .05, "glow_pink", .02)
    # flat roof: tarred, a skylight, the ink stains of a pigeon
    b(top, (2 * X + .3, .16, Z1 - Z0 + .2), (0, H + .06, (Z0 + Z1) / 2 + .1), "asphalt", 0)
    for x, z, w_, d_ in ((-2.0, 1.4, 2.2, 1.7), (1.9, -1.4, 1.6, 2.1), (2.3, 2.4, 1.4, 1.2)):
        b(top, (w_, .04, d_), (x, H + .155, z), "asphalt_d", 0)
    for x0, x1, z0, z1 in ((-X - .15, X + .15, Z1 + .06, Z1 + .24), (-X - .15, -X + .06, Z0 + .2, Z1 + .2), (X - .06, X + .15, Z0 + .2, Z1 + .2)):
        b(top, (x1 - x0, .44, z1 - z0), ((x0 + x1) / 2, H + .2, (z0 + z1) / 2), "violet_d", 0)
    b(top, (1.3, .3, 1.1), (2.6, H + .28, 2.5), "black", 0)
    b(top, (1.1, .16, .9), (2.6, H + .46, 2.5), "glass", 0, taper=.86)
    c(top, .24, .8, (2.7, H + .5, .5), "iron", 7)
    rev(top, [(0, .4), (.2, .1)], (2.7, H + .9, .5), "iron", 7)
    yr = H + .19                                                          # the anchor once more, for the gulls; its head looks north east
    cx, cz, u, v = -.75, .35, Vector((.707, .707)), Vector((.707, -.707))
    A_ = lambda pts: [tuple(Vector((cx, cz)) + v * a + u * q) for a, q in pts]
    on_roof(top, A_([(-.17, -1.6), (.17, -1.6), (.17, 1.5), (-.17, 1.5)]), yr, "pink")
    on_roof(top, A_([(-.9, .85), (.9, .85), (.9, 1.12), (-.9, 1.12)]), yr + .012, "pink")
    on_roof(top, A_([(-1.7, -.5), (-1.3, -1.5), (0, -2.15), (1.3, -1.5), (1.7, -.5), (1.05, -.95), (0, -1.6), (-1.05, -.95)]), yr + .024, "pink")
    skin(top, [([(p[0], yr + .024, p[1]) for p in A_([(math.cos(q) * .5, 1.95 + math.sin(q) * .5), (math.cos(q + .7854) * .5, 1.95 + math.sin(q + .7854) * .5), (math.cos(q + .7854) * .24, 1.95 + math.sin(q + .7854) * .24), (math.cos(q) * .24, 1.95 + math.sin(q) * .24)])], "pink", (0, 1, 0)) for q in [i * .7854 for i in range(8)]])
    c(top, .05, 2.2, (-3.4, H + 1.1, -2.9), "iron", 5)                         # a mast with a bent aerial
    for i, w_ in enumerate((1.1, .8, .5)):
        s(top, (-3.4 - w_ / 2 * .5, H + 1.5 + i * .3, -2.9 - w_ / 2 * .85), (-3.4 + w_ / 2 * .5, H + 1.5 + i * .3, -2.9 + w_ / 2 * .85), .04, "iron")
    # ---- inside
    n, e_ = h.inn("N"), h.inn("E")
    # the wall of anchors: 21 sheets, all alike
    def anchor(w, a, y, S_, t, key):
        w.many([(rc(a, y, .09 * S_, .9 * S_), key), (rc(a, y + .26 * S_, .44 * S_, .08 * S_), key), ([(a - .42 * S_, y - .16 * S_), (a, y - .46 * S_), (a + .42 * S_, y - .16 * S_), (a + .3 * S_, y - .2 * S_), (a, y - .34 * S_), (a - .3 * S_, y - .2 * S_)], key)], t)
        w.disc(a, y + .52 * S_, .13 * S_, t, key, 7, .06 * S_)
    for i in range(7):
        for j in range(2):
            a = -2.9 + i * .72
            n.quad(a, 1.5 + j * .8, .56, .68, .014, ("cream", "paper", "white")[(i + 2 * j) % 3])
            anchor(n, a, 1.47 + j * .8, .42, .026, "red" if (i, j) == (4, 1) else "blue_d")
    # tattoo chair, light, trolley with ink
    p = spot(r, -.9, .5, 20)
    c(p, .36, .08, (0, .06, 0), "iron", 9)
    c(p, .09, .4, (0, .28, 0), "steel", 7)
    b(p, (.66, .16, .7), (0, .54, 0), "red_d red red", 0)
    b(p, (.62, .16, .95), (0, .92, .56), "red_d red red", 0, rot=(-52, 0, 0))
    b(p, (.54, .13, .6), (0, .4, -.6), "red_d red red", 0, rot=(-34, 0, 0))
    for e in (-1, 1):
        b(p, (.12, .1, .56), (e * .42, .78, .02), "black", 0)
        s(p, (e * .28, .56, .1), (e * .42, .76, .1), .06, "iron")
    col(r, "Chair", (.95, 1.1, 1.9), (-.9, .55, .5), 20)
    s(r, (-2.0, .02, 1.35), (-2.0, 1.95, 1.35), .06, "iron")
    c(r, .24, .05, (-2.0, .04, 1.35), "iron", 7)
    s(r, (-2.0, 1.92, 1.35), (-1.2, 2.1, .9), .05, "iron")
    rev(r, [(0, .22), (.16, .08)], (-1.2, 1.94, .9), "iron", 7)
    c(lit, .15, .04, (-1.2, 1.93, .9), "glow_white", 7)
    b(r, (.5, .7, .4), (-2.35, .37, .3), "iron red red", 0)
    for i in range(5):
        c(r, .045, .12, (-2.52 + i * .085, .77, .24 + .07 * (i % 2)), ("blue", "red", "teal", "violet", "pink")[i], 5)
    col(r, "Trolley", (.6, .9, .5), (-2.35, .45, .3))
    # counter along the window side stays low, waiting bench, curtain to the back
    b(r, (.6, .95, 1.9), (2.0, .48, -1.7), "violet_d violet black", 0)
    b(r, (.34, .26, .4), (2.0, 1.08, -2.2), "brass", 0)
    b(r, (.3, .06, .4), (2.0, .98, -1.4), "cream", 0, rot_y=15)
    col(r, "Counter", (.6, 1.0, 1.9), (2.0, .5, -1.7))
    b(r, (.5, .1, 2.0), (-3.2, .46, -1.7), "red", 0)
    for z in (-2.5, -.9):
        b(r, (.44, .42, .08), (-3.2, .22, z), "iron", 0)
    col(r, "Bench", (.55, .5, 2.0), (-3.2, .25, -1.7))
    for i in range(8):                                                   # curtain in front of the back door, half open
        z = .35 + i * .07
        b(r, (.08, 1.98, .09), (2.2 + .04 * (i % 2), 1.07, z), "teal" if i % 2 else "teal_d", 0)
    s(r, (2.22, 2.12, .26), (2.22, 2.12, 3.56), .06, "brass")
    s(r, (2.22, .02, .26), (2.22, 2.12, .26), .06, "brass")
    col(r, "Curtain", (.15, 2.0, .65), (2.22, 1.0, .6))
    chair(r, 3.2, -.1, 90, "wood", "red")
    b(r, (.42, .3, .42), (3.2, .64, -.1), "black", 0, rot_y=10)
    # the mirror and one framed photograph: all of them, arms bare
    e_.box(h.zc + 1.4, 1.65, 1.1, 1.3, .06, "brass", .01)
    e_.quad(h.zc + 1.4, 1.65, .96, 1.16, .054, "glass")
    e_.poly([(h.zc + 1.05, 1.25), (h.zc + 1.2, 1.25), (h.zc + 1.65, 2.1), (h.zc + 1.5, 2.1)], .066, "white")
    NOTES["Town_Tattoo"] = "Doors: south x -1.7 (1.8 m), east z 2.1 (1.8 m). Chair in the middle, counter at (2, -1.7), bench along the west wall. Boxes: (-2.95, 3.1, 0), (1.2, 3.1, 0)."


@house("Town_Pawn", (8, 6.4, 8), 5400, dict(steel="iron", steel_d="iron", wood_l="wood", concrete_l="concrete", rust_d="wood_d", red_d="red", glass_d="blue_d"))
def pawn(r):
    """THE LAST THING YOU OWN, fair prices. Accordions, one sextant, forty wedding rings. Nobody came back for the wooden leg either."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), sign_group(r)
    g = random.Random(8)
    X, Z0, Z1, H, T = 3.7, -3.4, 3.7, 3.2, .28
    flat(fl, planks(-X, X, Z0, Z1, 9, ("wood", "wood_d", "wood"), .6, "z") + [(rect(.7, 2.7, -3.98, Z0), "concrete"), (rect(-3.96, -X, .6, 2.4), "concrete")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "green green cream", S=[(.8, 2.6, 0, 2.4), (-3.2, .1, 1.05, 2.45)], W=[(.6, 2.4, 0, 2.3), (-2.4, -.6, 1.3, 2.3)], cut=1.0)
    rug(fl, [(-1.6, -1.0), (1.4, -1.0), (1.4, .7), (-1.6, .7)], "red", "brass")
    h.plinth(.6, .1, "wood_d")
    h.door("S", 0, "brass")
    h.door("W", 0, "wood_d")
    h.glass("S", 1, "wood_d", "glass", 2)
    h.glass("W", 1, "wood_d", "glass", 1)
    for q in "SW":                                                        # panelled front
        f = h.out(q, False)
        for a0, a1 in h.runs(q, .3):
            n = max(1, round((a1 - a0) / .8))
            for i in range(n):
                f.quad(a0 + (a1 - a0) * (i + .5) / n, .8, (a1 - a0) / n - .16, .2, .014, "brass" if i % 2 else "cream")
    # mansard of green slates with a dormer, and three golden balls on a bracket
    hx, hz, zc = X + .32, (Z1 - Z0) / 2 + .32, (Z0 + Z1) / 2
    R_ = lambda i, y: rct(hx - i, hz - i, y, 5, 5, (0, zc))
    rows, gg = [R_(0, H - .05), R_(0, H + .12)], random.Random(4)
    for k in range(4):
        rows += [R_(.05 + k * .24, H + .12 + k * .44), R_(.05 + (k + 1) * .24 - .05, H + .12 + (k + 1) * .44)]
    stack(top, rows, "teal_d teal green cream", lambda k, i: 3 if k < 1 else (0 if k % 2 or k > 9 else gg.choice((0, 1, 0, 2, 0))))
    b(top, (5.9, .14, 5.9), (0, H + 1.93, zc), "cream", 0)
    b(top, (5.6, .1, 5.6), (0, H + 1.98, zc), "asphalt", 0)
    b(top, (1.0, .9, .8), (1.9, H + 2.3, 2.2), "red red coral_d", 0)
    for e in (-.24, .24):
        c(top, .14, .36, (1.9 + e, H + 2.9, 2.2), "rust", 7)
    b(top, (1.5, 1.25, 1.3), (-1.5, H + .85, Z0 + .3), "cream", 0)
    # what no longer fitted into the shop: a bathtub, an upright piano, a rowing boat under a tarpaulin
    p = spot(top, -1.6, 1.6, 35, H + 2.03)
    hexbox(p, [(x * .7, .16, z * .7) for x, z in ((-.85, -.4), (.85, -.4), (.85, .4), (-.85, .4))], [(x, .72, z) for x, z in ((-.85, -.4), (.85, -.4), (.85, .4), (-.85, .4))], "cream")
    skin(p, [([(x * .88, .735, z * .8) for x, z in ((-.85, -.4), (.85, -.4), (.85, .4), (-.85, .4))], "teal", (0, 1, 0))])
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(p, (.1, .2, .1), (ex * .5, .1, ez * .2), "brass")
    p = spot(top, .5, -.1, 70, H + 2.03)
    b(p, (1.5, 1.2, .5), (0, .6, .1), "wood_d wood_d wood", 0)
    b(p, (1.4, .14, .4), (0, .68, -.3), "wood_d", 0)
    skin(p, [([(-.62 + i * .125, .764, -.46), (-.62 + i * .125 + .1, .764, -.46), (-.62 + i * .125 + .1, .764, -.2), (-.62 + i * .125, .764, -.2)], "cream", (0, 1, 0)) for i in range(10)])
    for e in (-1, 1):
        bx(p, (.1, .64, .1), (e * .62, .31, -.42), "wood_d")
    p = spot(top, -1.0, -1.1, -20, H + 2.03)
    prismz(p, [(-1.3, .02), (1.3, .02), (1.0, .42), (.0, .56), (-1.0, .42)], -.5, .5, "teal_d")
    skin(top, [([(x, H + 2.05, z) for x, z in rect(1.3, 2.6, -2.2, -.8)], "asphalt_d", (0, 1, 0)), ([(x, H + 2.05, z) for x, z in rect(-2.6, -1.3, 2.5, 3.0)], "asphalt_d", (0, 1, 0))])
    d_ = Wall(top, (-2.25, Z0 - .35), (-.75, Z0 - .35))
    sash(d_, 0, H + .45, H + 1.25, .9, "wood_d", "glow_window", 1)
    for e in (-1, 1):
        hexbox(top, [(-1.5, H + 1.98, Z0 - .5), (-1.5 + e * 1.0, H + 1.4, Z0 - .5), (-1.5 + e * 1.0, H + 1.4, Z0 + 1.2), (-1.5, H + 1.98, Z0 + 1.2)],
               [(-1.5, H + 2.08, Z0 - .5), (-1.5 + e * 1.0, H + 1.5, Z0 - .5), (-1.5 + e * 1.0, H + 1.5, Z0 + 1.2), (-1.5, H + 2.08, Z0 + 1.2)], "teal_d")
    # sign
    f = h.out("S")
    l_ = Wall(lit, (-X, Z0 - T / 2), (X, Z0 - T / 2))
    f.box(-.1, 2.86, 6.9, .62, .12, "black", .05)
    neon(l_, "PAWN", -1.5, 2.64, .29, "glow_amber", .12, .2, 1.6)
    wire(l_, [(.7, 2.72), (1.2, 2.72), (1.2, 3.0), (1.7, 3.0), (1.7, 2.72), (2.9, 2.72)], .05, "glow_teal", .12)
    s(top, (3.0, H + .75, Z0 + .1), (3.0, H + .75, Z0 - .5), .08, "iron")
    for x, y in ((2.68, H + .42), (3.32, H + .42), (3.0, H - .1)):
        s(top, (x, H + .75, Z0 - .44), (x, y + .2, Z0 - .44), .03, "iron")
        hold(ball(lit, (x, y, Z0 - .44), .23, "glow_amber", 9))
    s(top, (2.6, H + .75, Z0 - .44), (3.4, H + .75, Z0 - .44), .05, "iron")
    # ---- inside: a cage of brass bars over the counter, treasures behind it
    b(r, (4.6, 1.0, .6), (1.3, .51, 1.55), "wood_d wood wood_d", 0)
    k = Wall(r, (-1.0, 1.25), (3.6, 1.25))
    for i in range(5):
        k.box(-1.84 + i * .92, .54, .74, .62, .04, "green", .01)
    for i in range(16):
        x = -.85 + i * .29
        if not 4 < i < 9:
            s(r, (x, 1.0, 1.55), (x, 1.95, 1.55), .035, "brass")
    s(r, (-1.0, 1.96, 1.55), (3.56, 1.96, 1.55), .07, "brass")
    for x in (.42, 1.62):
        s(r, (x, 1.0, 1.55), (x, 1.96, 1.55), .06, "brass")
    col(r, "Counter", (4.6, 1.6, .6), (1.3, .8, 1.55))
    b(r, (.44, .34, .34), (2.5, 1.19, 1.42), "brass brass cream", 0)              # till, scales
    c(r, .03, .4, (-.4, 1.2, 1.4), "brass", 5)
    s(r, (-.66, 1.38, 1.4), (-.14, 1.32, 1.4), .03, "brass")
    for x, y in ((-.66, 1.2), (-.14, 1.14)):
        c(r, .11, .03, (x, y, 1.4), "brass", 7)
        s(r, (x, y, 1.4), (x, y + .18, 1.4), .014, "brass")
    shelf(r, 1.3, 3.38, 4.2, 2.3, 0, "wood_d", 5, ("brass", "red", "blue", "cream", "teal", "pink"), 12)
    col(r, "Shelf", (4.2, 2.3, .5), (1.4, 1.15, 3.38))
    n = h.inn("N")
    # clocks, all at a different time
    for i, (a, y, R) in enumerate(((-2.9, 2.3, .26), (-2.3, 1.75, .2), (-1.75, 2.35, .22), (-3.0, 1.6, .18), (-1.6, 1.7, .16))):
        n.disc(a, y, R + .05, .03, ("brass", "wood_d", "red")[i % 3], 10)
        n.disc(a, y, R, .042, "cream", 10)
        t = 1.3 * i
        n.poly([(a - .015, y), (a + .015, y), (a + math.sin(t) * R * .8 + .012, y + math.cos(t) * R * .8), (a + math.sin(t) * R * .8 - .012, y + math.cos(t) * R * .8)], .054, "black")
        n.poly([(a - .02, y), (a + .02, y), (a + math.sin(t * 2.2 + 2) * R * .5, y + math.cos(t * 2.2 + 2) * R * .5)], .065, "black")
    # grandfather clock, tuba, the diver's helmet, a wooden leg, a ship's wheel
    b(r, (.6, 2.1, .4), (-2.9, 1.06, 3.3), "wood wood_d wood_d", 0)
    q = Wall(r, (-3.2, 3.1), (-2.6, 3.1))
    q.disc(0, 1.75, .21, .014, "cream", 10)
    q.quad(0, .85, .34, .9, .014, "black")
    q.disc(0, .7, .1, .026, "brass", 8)
    col(r, "Clock", (.6, 2.1, .5), (-2.9, 1.05, 3.3))
    b(r, (.9, .8, .9), (-2.9, .41, -.95), "wood_d wood wood", 0)                      # helmet on a plinth
    hold(ball(r, (-2.9, 1.16, -.95), .36, "brass", 9))
    c(r, .36, .14, (-2.9, .87, -.95), "brass", 9)
    for a_, k_ in ((-90, 0), (180, 1)):
        t = math.radians(a_)
        d = Vector((math.cos(t), 0, math.sin(t)))
        p0 = Vector((-2.9, 1.18, -.95))
        s(r, tuple(p0 + d * .26), tuple(p0 + d * .39), .28, "wood_d")
        s(r, tuple(p0 + d * .3), tuple(p0 + d * .4), .2, "glass")
    col(r, "Diver", (.9, 1.5, .9), (-2.9, .75, -.95))
    e_ = h.inn("E")
    for i in range(8):
        t = math.pi * i / 4
        hold(e_.bar(1.2 + math.cos(t) * .1, 1.7 + math.sin(t) * .1, 1.2 + math.cos(t) * .72, 1.7 + math.sin(t) * .72, .06, "wood", .085))
    e_.band([(1.2 + math.cos(math.pi * i / 6) * .46, 1.7 + math.sin(math.pi * i / 6) * .46) for i in range(12)], [(1.2 + math.cos(math.pi * i / 6) * .57, 1.7 + math.sin(math.pi * i / 6) * .57) for i in range(12)], .02, .13, "wood_d", True)
    e_.disc(1.2, 1.7, .13, .14, "brass", 8)
    for i, (z, k_) in enumerate(((-2.7, "red"), (-2.0, "blue"), (-1.3, "teal"))):       # accordions on a bench
        b(r, (.3, .44, .16), (3.3, .72, z - .16), k_, 0)
        b(r, (.24, .4, .2), (3.3, .69, z), "cream", 0)
        b(r, (.3, .44, .16), (3.3, .72, z + .16), k_, 0)
    b(r, (.5, .5, 2.3), (3.35, .26, -2.0), "wood_d", 0)
    col(r, "Bench", (.55, 1.0, 2.3), (3.35, .5, -2.0))
    s(r, (-1.6, .02, 3.3), (-1.45, .8, 3.45), .1, "wood")
    c(r, .13, .22, (-1.44, .86, 3.46), "leather", 7)
    NOTES["Town_Pawn"] = "Doors: south x 1.7 (1.8 m), west z 1.5 (1.8 m). Counter with bars x -1..3.6 at z 1.55; behind it 1.2 m, open at its west end. Boxes: (2.95, 2.55, 0), (-2.6, -2.7, 180), (-0.6, -2.7, 180)."


def washer(r, lit, x, z, yaw=0, y=0.0, key="white", glow=None, open_=False):
    """Washing machine 0.8 x 1 x 0.7, its round door looks to -z."""
    p = spot(r, x, z, yaw, y)
    b(p, (.8, 1.0, .7), (0, .51, 0), key, 0)
    w = Wall(p, (-.4, -.35), (.4, -.35))
    w.quad(0, .9, .74, .13, .014, "steel")
    for a in (-.26, -.12):
        w.disc(a, .9, .04, .026, "red", 6)
    w.disc(0, .46, .27, .03, "steel", 12)
    if open_:
        w.disc(0, .46, .2, .042, "black", 12)
        w.on(p).box(.36, .46, .05, .46, .5, "steel", .25)
    else:
        w.disc(0, .46, .2, .042, "glass_d", 12)
        g = Wall(pivot_of(lit, p), (-.4, -.35), (.4, -.35)) if glow else None
        if g:
            g.disc(0, .46, .17, .054, glow, 10)
    return p


def pivot_of(lit, p):
    """A frame like p inside another group (for the glowing part of a thing)."""
    o = bev.grp("frame", lit)
    o.matrix_basis = p.matrix_basis
    return o


@house("Town_Laundry", (8, 5.6, 8), 5400, dict(steel_d="steel", iron="steel", concrete_l="white", red_d="red", teal_l="teal", wood_l="wood"))
def laundry(r):
    """Her drum still turns, power or not. There is one sock in it. Nobody dares to stop her."""
    top, fl, lit, room = group(r, "Roof"), group(r, "Floor"), sign_group(r), group(r, "Light_Room")
    X, Z0, Z1, H, T = 3.7, -3.35, 3.7, 3.2, .28
    flat(fl, tiles(-X, X, Z0, Z1, 10, 10, lambda i, j: "sky" if (i // 2 + j) % 3 == 0 else "white") + [(rect(-3.0, -1.2, -3.98, Z0), "sky_d"), (rect(-3.96, -X, 1.4, 3.2), "sky_d")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "sky sky white", S=[(-2.9, -1.3, 0, 2.4)], W=[(1.5, 3.1, 0, 2.3), (-2.4, .3, 1.2, 2.4)], E=[(-2.6, -.6, 1.4, 2.4)])
    h.plinth(.44, .1, "sky_d")
    h.door("S", 0, "white")
    h.door("W", 0, "white")
    h.glass("W", 1, "white", "glass", 2)
    h.glass("E", 0, "white", "glass", 1)
    # ---- the house front is a washing machine
    f0 = h.out("S", False)
    for a0, a1 in h.runs("S", .16):
        f0.box((a0 + a1) / 2, .72, a1 - a0, .52, .1, "white", .02)
    fr = [(-X - .2, H - .04), (X + .2, H - .04), (X + .2, 5.2), (X - .25, 5.62), (-X + .25, 5.62), (-X - .2, 5.2)]
    Wall(top, (-X, Z0), (X, Z0)).slab(.62, [(fr, 1, 0, 0)], "white cream")
    f = Wall(top, (-X, Z0 - .31), (X, Z0 - .31))
    l_ = Wall(lit, (-X, Z0 - .31), (X, Z0 - .31))
    f.quad(0, 5.16, 7.2, .5, .014, "sky_d")
    for i, a in enumerate((2.0, 2.6, 3.2)):
        f.disc(a, 5.16, .19, .09, ("red", "banana", "white")[i], 9)
    neon(l_, "LAUNDRY", -1.0, 5.0, .22, "glow_teal", .03, .19, 1.55)
    hs = h.top("S")
    hs.on(h.up["S"]).box(1.33, 2.1, 4.7, 2.08, .34, "white", .16)               # the body of the machine goes down to the cut
    g_ = Wall(top, (-X, Z0 - .34), (X, Z0 - .34))
    fs = Wall(h.up["S"], (-X, Z0 - .34), (X, Z0 - .34))
    cy, ca = 2.86, 1.05
    ci = lambda R, n=20: [(ca + math.cos(2 * math.pi * i / n) * R, cy + math.sin(2 * math.pi * i / n) * R) for i in range(n)]
    g_.poly(ci(1.32), .034, "glass_d")
    # water with a turn in it, one red sock
    g_.poly([(ca + math.cos(math.pi * (1.06 + .88 * i / 9)) * 1.3, cy + math.sin(math.pi * (1.06 + .88 * i / 9)) * 1.3) for i in range(10)] + [(ca + .5, cy + .02), (ca - .2, cy - .3)], .046, "teal")
    for i in range(3):
        g_.disc(ca + (.5, -.55, .1)[i], cy + (.35, .1, .62)[i], (.16, .12, .09)[i], .058, "white", 8)
    g_.poly([(ca - .2, cy - .2), (ca + .08, cy - .2), (ca + .1, cy - .62), (ca + .5, cy - .72), (ca + .5, cy - .96), (ca - .06, cy - .92)], .07, "red")
    g_.band(ci(1.3), ci(1.62), -.03, .2, "steel", True)
    wire(l_, ci(1.75), .07, "glow_teal", .16, True)
    g_.box(ca + 1.62, cy, .3, .6, .16, "steel", .16)
    # soap has come out at the top; washing lines across the roof
    b(top, (2 * X + .3, .16, Z1 - Z0 + .1), (0, H + .06, (Z0 + Z1) / 2 + .2), "sky_d", 0)
    on_roof(top, rect(-3.4, 3.4, Z0 + .6, Z1 - .1), H + .155, "concrete")
    for x0, x1, z0, z1 in ((-X - .15, X + .15, Z1 + .06, Z1 + .24), (-X - .15, -X + .06, Z0 + .3, Z1 + .2), (X - .06, X + .15, Z0 + .3, Z1 + .2)):
        b(top, (x1 - x0, .4, z1 - z0), ((x0 + x1) / 2, H + .2, (z0 + z1) / 2), "sky", 0)
    for i, (x, z, R) in enumerate(((.4, -2.3, .75), (1.3, -2.45, .6), (-.4, -2.45, .5), (.9, -1.7, .45), (2.0, -2.2, .4), (-.1, -1.75, .32), (1.7, -1.5, .22), (-1.0, -2.0, .24))):
        hold(ball(top, (x, H + .18 + R * .4, z), R, ("white", "sky")[i in (4, 5)], 8))
    for z in (-.9, 1.1, 3.0):
        for x in (-3.0, 3.0):
            s(top, (x, H + .1, z), (x, H + 1.75, z), .08, "wood")
        s(top, (-3.0, H + 1.7, z - .3), (-3.0, H + 1.7, z + .3), .06, "wood")
        s(top, (3.0, H + 1.7, z - .3), (3.0, H + 1.7, z + .3), .06, "wood")
        clothes(top, (-3.0, H + 1.72, z), (3.0, H + 1.72, z), int(z * 10) + 31, ("white", "red", "sky", "banana", "pink", "teal"), 6)
    c(top, .2, .7, (3.1, H + .5, -1.9), "steel", 7)
    # ---- inside: seven washers, three of them on top of each other, one still running
    for i in range(5):
        washer(r, room, -1.55 + i * .9, 3.2, 0, 0, "white", "glow_teal" if i == 2 else None, i == 0)
    col(r, "Washers", (4.5, 1.05, .75), (.25, .52, 3.2))
    b(r, (4.6, .08, .74), (.25, 1.06, 3.2), "sky_d", 0)
    for i, (x, k) in enumerate(((-1.6, "red"), (-.3, "banana"), (1.9, "teal"))):
        b(r, (.24, .32, .16), (x, 1.25, 3.25), k, 0, rot_y=10 * i)
    for i in range(2):
        for j in range(2):
            p = spot(r, 3.12, .55 + i * .96, 90, .02 + j * .98)
            hold(b(p, (.92, .95, .8), (0, .48, 0), "banana banana cream", 0))
            w = Wall(p, (-.46, -.4), (.46, -.4))
            w.disc(0, .42, .3, .03, "steel", 12)
            w.disc(0, .42, .23, .042, "glass_d", 12)
            w.quad(0, .84, .8, .12, .014, "white")
    col(r, "Dryers", (.85, 2, 1.95), (3.12, 1, 1.03))
    # folding table with two piles, trolley, bench with a book
    table(r, .3, .35, 2.6, .95, "white", .9, 0, "steel")
    for i in range(4):
        b(r, (.5 - .03 * i, .07, .4), (-.4, .94 + i * .068, .35), ("red", "white", "sky", "banana")[i], 0, rot_y=(-4, 3, 0, 6)[i])
    for i in range(3):
        b(r, (.46, .07, .4), (.7, .94 + i * .068, .4), ("pink", "white", "teal")[i], 0, rot_y=(5, -3, 2)[i])
    col(r, "Table", (2.6, 1.1, 1.0), (.3, .55, .35))
    p = spot(r, -2.7, -.6, 14)
    for ex in (-1, 1):
        for ez in (-1, 1):
            s(p, (ex * .32, .1, ez * .24), (ex * .4, .75, ez * .3), .04, "steel")
            c(p, .07, .05, (ex * .32, .07, ez * .24), "black", 6, "x")
    hexbox(p, [(x * .8, .3, z * .8) for x, z in ((-.42, -.32), (.42, -.32), (.42, .32), (-.42, .32))], [(x, .76, z) for x, z in ((-.42, -.32), (.42, -.32), (.42, .32), (-.42, .32))], "sky_d")
    hold(bev.blob("p", (.4, .2, .3), (0, .78, 0), ms("white white pink"), p, seed=3, subdiv=1, jit=.25))
    col(r, "Trolley", (.9, .95, .75), (-2.7, .48, -.6), 14)
    b(r, (3.0, .09, .5), (1.7, .46, -2.75), "wood", 0)
    for x in (.5, 2.9):
        b(r, (.08, .42, .42), (x, .22, -2.75), "steel", 0)
    b(r, (.26, .05, .34), (1.2, .52, -2.75), "red", 0, rot_y=20)
    col(r, "Bench", (3.0, .5, .5), (1.7, .25, -2.75))
    n = h.inn("N")
    n.box(.3, 2.2, 3.6, .62, .06, "sky_d", .01)
    n.text("NO DIVING", .3, 2.02, .23, "white", .054, .24)
    for i in range(3):                                                    # lost socks on a line, each of them alone
        a = -3.3 + i * .36
        n.poly([(a, 2.3), (a + .14, 2.3), (a + .14, 2.02), (a + .28, 1.94), (a + .26, 1.84), (a, 1.88)], .03 + .011 * i, ("red", "banana", "teal")[i])
    NOTES["Town_Laundry"] = "Doors: south x -2.1 (1.6 m), west z 2.3 (1.6 m). Folding table in the middle (x -1..1.6, z -0.15..0.85), washers along the north wall, dryers at the east wall. Boxes: (3.1, -1.5, 90), (-0.45, -2.85, 180)."


@house("Town_Karaoke", (13, 7.7, 11), 6500, dict(steel_d="iron", steel="iron", wood_l="wood", teal_l="teal", red_d="red", concrete_l="white", violet_d="blue_d"))
def karaoke(r):
    """The Drowned Note. The last song of the last night was ninety-nine verses long. The microphone is still warm."""
    top, fl, lit, room = group(r, "Roof"), group(r, "Floor"), sign_group(r), group(r, "Light_Stage")
    inn = group(r, "Inner_Back")
    g = random.Random(99)
    X, Z0, Z1, H, T = 6.1, -4.75, 5.15, 3.6, .3
    P = tiles(-X, X, Z0, Z1, 12, 10, lambda i, j: ("violet_d", "blue", "violet_d", "blue_d")[(i + 2 * j) % 4])
    flat(fl, P + [(rect(-1.4, 1.4, -5.4, Z0), "pink_d"), (rect(-6.4, -X, -1.0, 1.0), "pink_d"), (rect(X, 6.4, 2.4, 4.2), "pink_d")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "blue_d blue_d violet", S=[(-1.2, 1.2, 0, 2.5), (-5.0, -2.4, 1.3, 2.4), (2.6, 5.2, 1.3, 2.4)], W=[(-.9, .9, 0, 2.4)], E=[(2.5, 4.1, 0, 2.3)])
    h.plinth(.5, .12, "teal")
    h.door("S", 0, "pink", .24)
    h.door("W", 0, "pink")
    h.door("E", 0, "iron")
    for k in (1, 2):                                                       # round-cornered windows glow in the evening
        o = h.open["S"][k]
        h.glass("S", k, "pink", "violet", 2)
    # ---- the sea has risen up to the roof: waves in rows, foam on their crests
    nx, nz = 14, 9
    x_, z_ = lambda i: -X - .35 + (2 * X + .7) * i / nx, lambda j: Z0 - .35 + (Z1 - Z0 + .6) * j / nz
    hy = lambda i, j: H + .42 + .34 * math.sin(i * 1.18 + j * .55) + .16 * math.sin(j * 1.7 - i * .4)
    G = [[(x_(i), hy(i, j), z_(j)) for j in range(nz + 1)] for i in range(nx + 1)]
    shell(top, G, lambda i, j: G[i][j][1] - H + .1, "teal_d teal sky_d white teal_l",
          lambda p, i, j: 0 if p != "top" else (3 if math.sin(i * 1.18 + j * .55 + .6) > .93 else (1 if math.sin(i * 1.18 + j * .55 + .6) > -.1 else 2)))
    # a crest along the front that is about to break
    n = 26
    prof = [(-6.5, 3.5)] + [(-6.5 + 13 * i / n, 4.25 + .62 * abs(math.sin(i * math.pi / 5.2 + .3)) + .5 * math.exp(-((i - 20) / 4.0) ** 2)) for i in range(n + 1)] + [(6.5, 3.5)]
    fr = Wall(top, (-X, Z0 - .15), (X, Z0 - .15))
    fr.plate(prof, .1, .34, "teal")
    crest = prof[1:-1]
    fr.band([(a, y - .06) for a, y in crest], [(a, y + .2) for a, y in crest], .04, .42, "white")
    # the drowned note: a golden quaver up to its neck in water, a lifebelt thrown too late
    q = bev.grp("spot", top, (3.35, H + .5, .9), rot=(8, 38, -17))
    w = Wall(q, (-1, 0), (1, 0))
    w.box(.36, 1.65, .3, 3.5, .34, "banana", 0)
    w.plate([(.22, 3.4), (.22, 2.5), (1.0, 2.05), (1.5, 1.3), (1.75, 1.9), (1.25, 2.75), (.6, 3.2)], -.17, .17, "banana")
    hold(rev(q, [(-.32, 0), (-.2, .5), (.2, .5), (.32, 0)], (-.15, .1, 0), "banana banana_d", 10, lambda k, i: i % 2, rot=(90, 0, 24)))
    p_ = [(math.cos(2 * math.pi * i / 12) * .62 - 1.6, H + .92, math.sin(2 * math.pi * i / 12) * .62 + 1.4) for i in range(12)]
    for i in range(12):
        hold(s(top, p_[i], p_[(i + 1) % 12], .3, "red" if (i // 1) % 3 == 0 else "white", .24))
    # neon: name, microphone with sound waves
    f = h.out("S")
    l_ = Wall(lit, (-X, Z0 - T / 2), (X, Z0 - T / 2))
    f.box(0, 3.07, 9.4, .86, .14, "black", .06)
    neon(l_, "THE DROWNED NOTE", 0, 2.83, .32, "glow_pink", .15, .18, 1.62)
    m_ = Wall(top, (-5.6, Z0 - .5), (-3.6, Z0 - .5))
    ml = Wall(lit, (-5.6, Z0 - .5), (-3.6, Z0 - .5))
    m_.plate([(-.72, 4.1), (.72, 4.1), (.72, 7.6), (-.72, 7.6)], -.12, .06, "black")
    for e in (-.5, .5):
        s(top, (-4.6 + e, 3.7, Z0 - .4), (-4.6 + e, 5.6, Z0 - .4), .1, "iron")
    wire(ml, [(math.cos(math.pi * i / 5) * .38, 6.85 + math.sin(math.pi * i / 5) * .44) for i in range(10)], .08, "glow_teal", .1, True)
    for y in (6.7, 6.98):
        wire(ml, [(-.34, y), (.34, y)], .05, "glow_teal", .112)
    wire(ml, [(-.24, 6.4), (-.14, 5.0), (.14, 5.0), (.24, 6.4)], .08, "glow_pink", .1)
    wire(ml, [(0, 5.0), (0, 4.7), (.3, 4.5), (-.3, 4.3)], .06, "glow_pink", .1)
    # ---- stage in front of the north wall
    flat(fl, planks(-4.6, 1.4, 2.1, 4.98, 3, ("wood", "wood_d", "wood"), .48), .046)
    b(r, (6.1, .08, .12), (-1.6, .06, 2.05), "pink", 0)
    for i in range(9):
        hold(c(room, .07, .07, (-4.4 + i * .7, .125, 2.05), "glow_amber", 6))
    nw = h.inn("N")
    for i in range(20):                                                    # velvet
        a = -4.55 + i * .3
        nw.box(a, 1.72, .27, 3.2, .1, "red" if i % 2 else "red_d", .09 + .05 * (i % 2))
    nw.box(-1.7, 3.36, 6.3, .3, .3, "pink", .14)
    nl = Wall(room, (-X, Z1 - T / 2), (X, Z1 - T / 2))
    nw.box(-1.7, 2.35, 2.5, 1.2, .1, "black", .24)
    nl.quad(-1.7, 2.35, 2.3, 1.0, .305, "glow_scan")
    nw.text("LA LA LA", -1.7, 2.42, .2, "blue_d", .32, .24, 1.5)
    nw.text("LA", -1.7, 1.98, .2, "red", .32, .24, 1.5)
    c(r, .2, .05, (-1.6, .075, 3.2), "iron", 8)                                  # the microphone
    s(r, (-1.6, .06, 3.2), (-1.6, 1.42, 3.2), .05, "iron")
    s(r, (-1.6, 1.4, 3.2), (-1.68, 1.54, 3.02), .05, "iron")
    hold(ball(r, (-1.7, 1.58, 2.97), .09, "banana", 7))
    col(r, "Mic", (.3, 1.5, .3), (-1.6, .75, 3.2))
    for x in (-4.95, 1.05):
        b(r, (.75, 1.5, .6), (x if x < 0 else .95, .79, 4.45), "black", 0)
        w = Wall(r, (x - .4 if x < 0 else .55, 4.15), (x + .4 if x < 0 else 1.35, 4.15))
        w.disc(0, .5, .27, .014, "iron", 10)
        w.quad(0, .16, .5, .06, .014, "pink")
        w.disc(0, .5, .12, .026, "pink", 8)
        w.disc(0, 1.12, .17, .014, "iron", 9)
        w.disc(0, 1.12, .07, .026, "pink", 7)
        col(r, "Speaker", (.75, 1.5, .6), (x if x < 0 else .95, .75, 4.45))
    # ---- back room behind a partition: door 1.6 m from the stage side, the safe stands there
    iw = Wall(inn, (2.0, 1.55), (X - T / 2, 1.55))
    iw.solid(None, -iw.L / 2, iw.L / 2, H - .04, .18, "violet violet cream")
    il = Wall(inn, (2.0, Z1 - T / 2), (2.0, 1.55))
    zm = (Z1 - T / 2 + 1.55) / 2
    il.solid(None, -il.L / 2, il.L / 2 + .09, H - .02, .18, "violet violet cream", [(zm - 3.45, zm - 1.75, 0, 2.3)])
    doorway(il, il, zm - 2.6, 1.7, 2.3, "pink", .3, .14, None)
    wallcol(r, "z", 1.55, 2.0, X - T / 2, 3.2, (), .18, "Inner")
    wallcol(r, "x", 2.0, 1.55, Z1 - T / 2, 3.2, [(2.6, 1.7)], .18, "Inner")
    flat(fl, planks(2.1, 5.95, 1.64, 5.0, 4, ("wood_d", "wood"), .56), .046)
    e_ = h.inn("E")
    b(r, (1.1, .74, .62), (4.6, .4, 4.62), "wood_d wood wood_d", 0)                  # desk with cash and a glass
    b(r, (.4, .05, .3), (4.4, .79, 4.55), "cream", 0, rot_y=12)
    bottles(r, 4.75, 5.0, .77, 4.7, 5)
    col(r, "Desk", (1.1, .8, .65), (4.6, .4, 4.62))
    nw.box(4.3, 2.1, 1.1, .8, .05, "banana", .01)
    nw.text("IOU", 4.3, 1.92, .24, "red", .05, .24)
    # ---- bar along the east wall
    b(r, (.7, 1.08, 4.2), (4.5, .55, -1.75), "black black pink", 0)
    b(r, (.86, .1, 4.4), (4.45, 1.12, -1.75), "wood", 0)
    k = Wall(r, (4.15, .35), (4.15, -3.85))
    for i in range(5):
        k.quad(-1.68 + i * .84, .56, .66, .7, .014, "violet" if i % 2 else "blue")
    lw = Wall(room, (4.15, .35), (4.15, -3.85))
    lw.box(0, .1, 4.1, .06, .05, "glow_pink", .03)
    col(r, "Bar", (.8, 1.2, 4.4), (4.48, .6, -1.75))
    for i in range(4):
        stool(r, 3.72, -3.3 + i * 1.05, .74, "pink", "iron")
    e_.box(h.zc + 1.75, 2.0, 3.8, 1.5, .08, "black", .02)
    Wall(room, (X - T / 2, Z1), (X - T / 2, Z0)).quad(h.zc + 1.75, 2.0, 3.6, 1.3, .074, "glow_violet")
    for y in (1.36, 1.8, 2.24):
        e_.box(h.zc + 1.75, y, 3.7, .05, .26, "wood", .13)
        bottles(h.g["E"], -3.4, -.1, y + .02, X - T / 2 - .15, int(y * 100), step=.19, along="z")
    bottles(r, -2.4, -1.4, 1.16, 4.5, 77, step=.3, along="z")
    # tables with chairs, one of them fell over during the encore
    for x, z, ch in ((-4.2, -2.8, (40, 220)), (-3.3, .2, (120, 300)), (.6, -.5, (0, 200)), (1.6, -3.2, (70, 270))):
        round_table(r, x, z, .48, "wood", .76, "iron")
        c(r, .06, .13, (x + .12, .82, z + .1), "banana", 6)
        c(room, .05, .1, (x - .12, .81, z - .05), "glow_amber", 5)
        for a in ch:
            t = math.radians(a)
            q = chair(r, x - math.sin(t) * -.72, z + math.cos(t) * .72, 0 if a < 0 else -a, "iron", "pink", fell=(x, a) == (.6, 200))
            if (x, a) == (.6, 200):
                hold(q)
        col(r, "Table", (1.2, .9, 1.2), (x, .45, z))
    for i, (x, z) in enumerate(((-2.6, -1.5), (-.4, 1.2), (2.9, .4), (-5.1, 1.3))):       # confetti
        flat(fl, [([(x + dx + u, z + dz + v) for u, v in ((0, 0), (.13, .03), (.1, .13), (-.03, .1))], g.choice(("pink", "banana", "teal"))) for dz in (-.5, -.3, -.1, .1, .3, .5) for dx in (g.uniform(-.7, .7),)], .034)
    b(r, (.5, 1.6, 1.1), (-5.55, .82, -3.4), "black black pink", 0)                      # songbook machine
    w = Wall(r, (-5.3, -3.95), (-5.3, -2.85))
    w.quad(0, 1.1, .8, .5, .014, "teal")
    w.quad(0, .6, .8, .2, .014, "banana")
    col(r, "Machine", (.5, 1.6, 1.1), (-5.55, .8, -3.4))
    NOTES["Town_Karaoke"] = ("Doors: south x 0 (2.4 m), west z 0 (1.8 m), east z 3.3 (1.6 m) into the back room. Back room x 2.1..5.9, z 1.65..5, its inner door is on the stage side (x 2, z 2.6, 1.7 m). "
                             "Safe: (2.9, 4.4, 0). Stage x -4.6..1.4, z 2.1..5, flush with the floor. Boxes: (-5.4, 1.9, 270), (5.5, -4.0, 90) behind the bar.")


def porthole(w, a, y, R, pane="glass", trim="brass", t=.014, lit=None, n=10):
    """Round window on a wall; lit: group of its light."""
    w.disc(a, y, R, t, pane, n)
    if lit is not None:
        w.on(lit).disc(a, y, R - .03, t + .014, "glow_window", n)
    w.band([(a + math.cos(2 * math.pi * i / n) * R, y + math.sin(2 * math.pi * i / n) * R) for i in range(n)], [(a + math.cos(2 * math.pi * i / n) * (R + .1), y + math.sin(2 * math.pi * i / n) * (R + .1)) for i in range(n)], t - .03, t + .07, trim, True)


@house("Town_Hotel", (13.6, 10.8, 10.6), 6500, centre=False, swap=dict(steel_d="iron", steel="iron", wood_l="wood", concrete_l="white", red_d="red", teal_l="teal", coral_d="coral", cream="white", canvas="wood"))
def hotel(r):
    """Dry Land. Built like a liner, because sailors sleep badly in houses. The bell boy still rocks the building a little at night."""
    top, fl, lit, room = group(r, "Roof"), group(r, "Floor"), sign_group(r), group(r, "Light_Room")
    inn = group(r, "Inner_Rooms")
    X, Z0, Z1, H, T = 6.45, -4.3, 4.6, 3.5, .3
    zp = 1.15                                                             # partition of the two rooms
    P = tiles(-X, X, Z0, zp, 13, 5, lambda i, j: "white" if (i + j) % 2 else "coral") + planks(-X, X, zp, Z1, 6, ("wood", "wood_d", "wood"), .58)
    flat(fl, P + [(rect(-1.5, 1.5, -4.98, Z0), "teal_d"), (rect(X, 6.95, -2.2, -.2), "teal_d")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "white white teal", S=[(-1.2, 1.2, 0, 2.6), (-5.6, -2.6, 1.3, 2.6), (2.6, 5.6, 1.3, 2.6)], W=[(-3.2, -.6, 1.3, 2.6)], E=[(-2.0, -.4, 0, 2.3)], N=())
    h.plinth(.5, .12, "teal_d")
    h.door("S", 0, "brass", .22)
    h.door("E", 0, "teal_d")
    for q, k in (("S", 1), ("S", 2), ("W", 0)):
        h.glass(q, k, "teal_d", "glass", 2)
    for q in "SW":                                                         # the coral waterline
        for a0, a1 in h.runs(q, .2):
            h.out(q, False).quad((a0 + a1) / 2, .78, a1 - a0, .14, .014, "coral")

    # ---- upper decks: a liner's superstructure with a round bow to the west
    def deck(e, x1, n=6):
        """Outline: half round in the west."""
        hz, cz = (Z1 - Z0) / 2 + e, (Z0 + Z1) / 2
        R = hz
        cx = -X - T / 2 + (Z1 - Z0) / 2
        return [(cx - math.sin(math.pi * i / n) * R * .72 - (0 if 0 < i < n else 0), cz + math.cos(math.pi * i / n) * R) for i in range(n + 1)] + [(x1 + e, cz - hz), (x1 + e, cz + hz)]
    Y1, Y2, Y3 = H + .02, H + 3.0, H + 5.0
    extr(top, [(x, z) for x, z in rect(-X - .2, X + .2, Z0 - .2, Z1 + .2)], H - .04, H + .16, "teal")
    # first upper floor
    A = deck(-.15, X + .1)
    extr(top, A, Y1, Y2 - .1, "white")
    extr(top, deck(.3, X + .1), Y2 - .14, Y2 + .08, "teal")
    on_roof(top, deck(.12, X + .1), Y2 + .092, "wood")
    # terrace in front of the round bow
    for a, d in zip(A, A[1:]):
        w = Wall(top, a, d)
        L = w.L
        if w.n.z > .8:
            continue
        for k in range(max(1, round(L / 1.7))):
            aa = -L / 2 + L * (k + .5) / max(1, round(L / 1.7))
            sash(w, aa, Y1 + .95, Y1 + 2.05, .92, "teal_d", "glow_window" if (k + int(L * 7)) % 3 == 0 else "glass_d", 1)
        w.quad(0, Y1 + .55, L, .12, .014, "coral")
    # second upper floor, smaller; the captain's bridge of the night porter
    B = [(x * .82 + .5, (z - .15) * .74 + .5) for x, z in deck(-.15, X + .1)]
    extr(top, B, Y2, Y3 - .06, "white")
    extr(top, [(x * .82 + .5, (z - .15) * .74 + .5) for x, z in deck(.25, X + .1)], Y3 - .12, Y3 + .08, "teal")
    on_roof(top, [(x * .82 + .5, (z - .15) * .74 + .5) for x, z in deck(.05, X + .1)], Y3 + .092, "white")
    for a, d in zip(B, B[1:]):
        w = Wall(top, a, d)
        if w.n.z > .8:
            continue
        n = max(1, round(w.L / 1.5))
        for k in range(n):
            porthole(w, -w.L / 2 + w.L * (k + .5) / n, Y2 + 1.1, .34, "glow_window" if (k + int(w.L * 5)) % 2 else "glass_d", "brass")
    # railings on both decks
    for O, y, k in ((deck(.2, X + .1), Y2 + .08, 0), ([(x * .82 + .5, (z - .15) * .74 + .5) for x, z in deck(.1, X + .1)], Y3 + .08, 1)):
        pts = O + O[:1]
        for a, d in zip(pts, pts[1:]):
            L = math.hypot(d[0] - a[0], d[1] - a[1])
            for hh in (.45, .85):
                s(top, (a[0], y + hh, a[1]), (d[0], y + hh, d[1]), .05, "white")
            n = max(1, round(L / 1.5))
            for i in range(n):
                t = i / n
                s(top, (a[0] + (d[0] - a[0]) * t, y - .04, a[1] + (d[1] - a[1]) * t), (a[0] + (d[0] - a[0]) * t, y + .88, a[1] + (d[1] - a[1]) * t), .05, "white")
    # funnel, leaning back as if it made way
    fx = 2.0
    ry = lambda y, dx: [(fx + dx + math.cos(2 * math.pi * i / 12) * 1.15, y, .5 + math.sin(2 * math.pi * i / 12) * .85) for i in range(12)]
    stack(top, [ry(Y3 + .05, 0), ry(Y3 + .95, .16), ry(Y3 + 1.0, .17), ry(Y3 + 1.5, .26), ry(Y3 + 1.55, .27), ry(Y3 + 2.3, .4)], "coral white teal_d", lambda k, i: 1 if k == 2 else (2 if k < 0 or k > 4 else 0))
    hold(skin(top, [([(fx + .4 + math.cos(2 * math.pi * i / 12) * .95, Y3 + 2.32, .5 + math.sin(2 * math.pi * i / 12) * .68) for i in range(12)], "black", (0, 1, 0))]))
    for i, (x, z, yw) in enumerate(((-1.7, .2, 24), (-3.0, 1.1, -12), (-.6, 1.9, 200))):        # deck chairs
        p = spot(top, x, z, yw, Y3 + .1)
        for e in (-1, 1):
            s(p, (e * .28, .02, -.55), (e * .28, .75, .5), .05, "wood")
            s(p, (e * .28, .02, .4), (e * .28, .4, -.35), .05, "wood")
        skin(p, [([(-.26, .22, -.42), (.26, .22, -.42), (.26, .3, .05), (-.26, .3, .05)], ("coral", "teal", "banana")[i], (0, 1, -.2)), ([(-.26, .3, .05), (.26, .3, .05), (.26, .78, .5), (-.26, .78, .5)], ("coral", "teal", "banana")[i], (0, 1, -1))])
    # lifeboat, just in case dry land sinks
    p = spot(top, 4.9, -3.75, 90, Y2 + .1)
    L = 2.6
    hold(shell(top, [[(4.9 - L / 2 + L * i / 6, Y2 + .85 - .5 * math.sin(math.pi * j / 4) * (1 - abs(i - 3) / 3 * .5), -3.72 + (j - 2) * .28 * (1 - (abs(i - 3) / 3) ** 2 * .85)) for j in range(5)] for i in range(7)], lambda i, j: .06, "coral white white", lambda p_, i, j: 0))
    for x in (3.9, 5.9):
        b(top, (.12, .5, .9), (x, Y2 + .3, -3.72), "wood_d", 0)
    # sign: HOTEL on end, and the name over the door
    sg = Wall(top, (-5.0, Z0 - .62), (-4.0, Z0 - .62))
    sg.box(0, H + 2.55, 1.15, 5.5, .22, "teal_d", 0)
    sg.box(0, H + 5.36, 1.4, .22, .34, "coral", 0)
    for y in (H + .08, H + 2.95):
        s(top, (-4.5, y, Z0 - .6), (-4.5, y, Z0 + 1.3), .12, "iron")
    sl = Wall(lit, (-5.0, Z0 - .73), (-4.0, Z0 - .73))
    for i, ch in enumerate("HOTEL"):
        neon(sl, ch, 0, H + 4.35 - i * 1.02, .44, "glow_pink", -.01, .2)
    f = Wall(top, (-X, Z0 - .2), (X, Z0 - .2))
    f.box(0, H - .06, 3.4, .2, 1.3, "teal", .5)                                       # canopy
    f.box(0, H + .3, 3.2, .56, .12, "teal_d", 1.02)
    neon(Wall(lit, (-X, Z0 - .2), (X, Z0 - .2)), "DRY LAND", 0, H + .12, .24, "glow_teal", 1.07, .19, 1.5)
    for x, z in ((-6.0, -3.7), (-6.0, 4.0), (-6.1, -2.7), (-6.1, 3.0)):                 # boxwood on the lower deck
        b(top, (.6, .42, .6), (x, H + .36, z), "coral", 0)
        hold(bev.blob("p", (.42, .5, .42), (x, H + .8, z), ms("leaf_d leaf leaf"), top, seed=int(z * 10) + 90, subdiv=1, jit=.12))
    for e in (-1, 1):
        s(top, (e * 1.5, H, Z0 - .7), (e * 1.5, H + 1.3, Z0 + .02), .05, "iron")
    # ---- lobby
    b(r, (2.9, 1.08, .65), (4.2, .55, -.15), "wood_d wood coral", 0)                    # reception, its back to the partition
    b(r, (3.1, .09, .8), (4.2, 1.11, -.18), "wood_d", 0)
    k = Wall(r, (2.75, -.475), (5.65, -.475))
    for i in range(4):
        k.quad(-1.05 + i * .7, .55, .52, .66, .014, "teal")
    hold(rev(r, [(0, .1), (.05, .1), (.12, .05), (.14, .0)], (3.4, 1.16, -.3), "brass", 7))
    b(r, (.5, .06, .36), (4.4, 1.18, -.2), "white", 0, rot_y=8)
    b(r, (.3, .22, .24), (5.2, 1.26, -.1), "black", 0)
    col(r, "Reception", (3.1, 1.2, .8), (4.2, .6, -.18))
    iw = Wall(inn, (-X + T / 2, zp), (X - T / 2, zp))
    D = (-4.6, -.7, 1.6)                                                         # doors: room 1, the bathroom, room 2
    iw.solid(None, -iw.L / 2, iw.L / 2, H - .05, .18, "teal teal white", [(d - .8, d + .8, 0, 2.3) for d in D])
    for d in D:
        doorway(iw, iw, d, 1.6, 2.3, "wood_d", .3, .13, None)
    ff = iw.on(inn)
    ff.c = iw.c + iw.n * .09
    for i, d in enumerate(D):
        ff.box(d, 2.72, .5, .4, .05, "brass", .01)
        ff.text(("1", "0", "2")[i], d, 2.6, .16, "black", .04, .26)
    wallcol(r, "z", zp, -X, X, 3.2, [(d, 1.6) for d in D], .18, "Inner")
    ff.box(4.2, 1.95, 2.5, 1.1, .1, "wood_d", .04)                                        # keys: all there, but one
    for i in range(8):
        for j in range(3):
            if (i, j) != (5, 1):
                ff.quad(3.2 + i * .29, 1.62 + j * .32, .19, .2, .104, "wood")
                ff.quad(3.2 + i * .29, 1.62 + j * .32, .05, .14, .116, "brass")
    sofa(r, -5.75, -1.75, -90, 2.1, "coral coral coral", cushions=("teal", "banana"))
    col(r, "Sofa", (.85, .9, 2.1), (-5.75, .45, -1.75))
    round_table(r, -4.35, -1.75, .42, "wood", .5)
    b(r, (.34, .04, .26), (-4.35, .52, -1.7), "white", 0, rot_y=20)
    col(r, "Low", (.8, .5, .8), (-4.35, .25, -1.75))
    rug(fl, disc(-4.4, -1.75, 1.35, 14), "teal_d", "teal")
    rug(fl, rect(-1.0, 1.0, -4.0, .5), "red", "coral")
    p = spot(r, 2.0, -3.55, 0)                                               # luggage cart that waits for the ship
    b(p, (1.3, .1, .7), (0, .22, 0), "red", 0)
    for e in (-1, 1):
        s(p, (e * .6, .2, 0), (e * .6, 1.7, 0), .05, "brass")
        for q in (-1, 1):
            c(p, .1, .06, (e * .5, .1, q * .25), "black", 7, "x")
    s(p, (-.62, 1.7, 0), (.62, 1.7, 0), .05, "brass")
    b(p, (.6, .42, .46), (-.24, .48, 0), "wood wood_d wood", 0)
    b(p, (.46, .34, .4), (.36, .44, .05), "teal", 0, rot_y=8)
    b(p, (.42, .24, .36), (-.2, .81, 0), "coral", 0, rot_y=-10)
    col(r, "Cart", (1.4, 1.6, .8), (2.0, .8, -3.55))
    p = spot(r, 5.85, -3.7)                                                # palm in a tub, plastic
    c(p, .28, .4, (0, .22, 0), "brass", 8, r2=.34)
    for i in range(7):
        t = i * .9
        d = Vector((math.cos(t), 0, math.sin(t)))
        ttube(p, [tuple(d * .03 + Vector((0, .38 + .013 * i, 0))), tuple(d * .16 + Vector((0, 1.0 + .1 * (i % 3), 0))), tuple(d * .5 + Vector((0, 1.2, 0)))], [.03, .1, .01], "leaf", 4)
    col(r, "Palm", (.7, 1.4, .7), (5.85, .7, -3.7))
    for x in (-5.0, 5.0):
        c(room, .2, .06, (x * .98, 2.62, zp - .3), "glow_window", 8)
        s(r, (x * .98, 2.66, zp - .3), (x * .98, 2.66, zp), .06, "brass")
    # ---- two rooms: a tidy one, and one with a hammock because the bed stood still
    il = Wall(inn, (1.6, Z1 - T / 2), (1.6, zp + .09))
    x2 = -2.4
    il = Wall(inn, (x2, Z1 - T / 2), (x2, zp + .09))
    il.solid(None, -il.L / 2, il.L / 2, H - .06, .16, "teal white white")
    col(r, "Inner", (.16, 3.2, Z1 - zp - .2), (x2, 1.6, (Z1 + zp) / 2))
    bed(r, -5.65, 3.32, 0, "teal", "wood_d", 1.15, 2.0)
    col(r, "Bed", (1.2, .9, 2.15), (-5.65, .45, 3.32))
    b(r, (.44, .5, .4), (-4.75, .27, 4.2), "wood", 0)
    c(room, .11, .18, (-4.75, .6, 4.2), "glow_window", 7, r2=.07)
    b(r, (.95, 1.95, .5), (-3.4, .99, 4.12), "wood wood_d wood", 0)
    Wall(r, (-3.875, 3.87), (-2.925, 3.87)).many([(rc(-.22, 1.05, .4, 1.7), "wood_d"), (rc(.22, 1.05, .4, 1.7), "wood_d")], .014)
    col(r, "Wardrobe", (1.4, 1.95, .5), (-3.65, .97, 4.12))
    nw = h.inn("N")
    picture(nw, -5.65, 2.3, .9, .6, "sky", "brass", [([(-.45, -.3), (.45, -.3), (.45, -.08), (-.45, -.08)], "teal"), ([(-.2, -.1), (.2, -.1), (.13, -.18), (-.14, -.18)], "red")])
    # the bathroom between them: two zeros on the door, one fell off
    hm = Home(globals(), r, "teal white white", "wood_d", H - .1)
    hm.wall("x", .5, zp + .09, Z1 - T / 2)
    flat(fl, tiles(x2 + .08, .42, zp + .09, Z1 - T / 2, 6, 6, lambda i, j: "white" if (i + j) % 2 else "teal"), .034)
    hm.tub(-1.36, 4.04, 0, 1.8, "white", "sky", "brass")
    hm.toilet(.06, 3.0, 90, "white", "wood")
    hm.basin(-2.06, 2.5, 270, "white", "sky", "wood", "brass")
    # room 2: two sleeping places and a sea chart with every dry place marked
    bed(r, 5.6, 3.3, 0, "coral", "wood_d", 1.15, 2.0, messy=14)
    col(r, "Bed", (1.2, .9, 2.15), (5.6, .45, 3.3))
    for x in (.75, 3.35):
        s(r, (x, .02, 3.7), (x, 1.9, 3.7), .1, "wood_d")
        for e in (-1, 1):
            s(r, (x, .5, 3.7), (x, .06, 3.7 + e * .4), .07, "wood_d")
    n = 8
    hold(shell(r, [[(.8 + 2.5 * i / n, 1.55 - .95 * math.sin(math.pi * i / n) + .22 * abs(j - 1) * math.sin(math.pi * i / n), 3.7 + (j - 1) * .42 * math.sin(math.pi * i / n) ** .5) for j in range(3)] for i in range(n + 1)], lambda i, j: .03, "coral white", lambda p_, i, j: i % 2))
    hold(b(r, (.4, .12, .4), (1.7, .84, 3.7), "teal", 0, rot=(0, 0, -18)))
    col(r, "Hammock", (2.9, 1.2, .9), (2.05, .6, 3.7))
    nw.box(2.05, 2.35, 2.2, 1.2, .05, "wood_d", .01)
    nw.quad(2.05, 2.35, 2.04, 1.04, .05, "sky")
    nw.poly([(1.2, 2.0), (1.7, 2.1), (1.9, 2.5), (1.5, 2.75), (1.15, 2.5)], .062, "banana")
    nw.poly([(2.5, 2.2), (2.9, 2.1), (2.95, 2.6), (2.6, 2.7)], .062, "banana")
    nw.disc(2.15, 2.3, .07, .062, "red", 6)
    NOTES["Town_Hotel"] = ("Doors: south x 0 (2.4 m), east z -1.2 (1.6 m); doors in the partition at z 1.15 (1.6 m each): room 1 x -4.6, bathroom x -0.7, room 2 x 1.6. Room 1 x -6.3..-2.5, bathroom x -2.3..0.4, room 2 x 0.6..6.3. "
                           "Boxes: (-3.25, 1.85, 270), (4.0, 2.0, 180), (-2.4, -3.7, 180) lobby. Upper decks are not walkable, they belong to Roof.")


@house("Town_Diner", (14, 6.2, 8), 6000, centre=False, swap=dict(steel_d="steel", iron="steel", concrete_l="white", red_d="red", teal_l="teal", wood_l="wood", algae_d="algae", hull_d="red"))
def diner(r):
    """Keel Over. The boat capsized on its launching day, in front of the mayor. They put windows below it and sold him a sandwich."""
    top, fl, lit, room = group(r, "Roof"), group(r, "Floor"), sign_group(r), group(r, "Light_Room")
    g = random.Random(44)
    XE, XM, XW, Z, H, T = 5.9, -2.9, -6.1, 3.15, 2.5, .26
    O = [(XW, 0), (XM, -Z), (XE, -Z), (XE, Z), (XM, Z)]                     # a bow in the west
    inside = lambda x, z: abs(z) <= Z and x <= XE and (x >= XM or abs(z) <= Z * (x - XW) / (XM - XW))
    fl_ = []
    for i in range(12):
        for j in range(7):
            x0, z0 = -6 + i, -3.5 + j
            q = [(x, max(-Z, min(Z, z))) for x, z in rect(x0, min(XE, x0 + 1), z0, z0 + 1)]
            if all(inside(x, z) for x, z in q):
                fl_.append((q, "red" if (i + j) % 2 else "white"))
    flat(fl, fl_, .034)
    flat(fl, [([(x, z) for x, z in O], "white"), (rect(.2, 2.6, -3.9, -Z), "steel"), (rect(XE, 6.4, .4, 2.2), "steel")])
    ws, ww, wn, we = (group(r, "Wall_" + q) for q in "SWNE")
    cut = 1.0
    for i, (up, base) in enumerate(((ww, r), (ws, r), (None, we), (None, wn), (ww, r))):
        p, q = O[i], O[(i + 1) % 5]
        w = Wall(base, p, q)
        L = w.L / 2
        doors = {1: [(-.1 + 0.0, 2.0)], 2: [(1.3, 1.6)]}.get(i, [])
        if i == 1:
            doors = [(1.4 - (XM + XE) / 2, 2.0)]
        spans = _gaps(-L, L, [(a - d / 2, a + d / 2) for a, d in doors])
        wins = [(a0 + .3, a1 - .3, 1.12, 2.1) for a0, a1 in spans if a1 - a0 > 1.2]
        hh = H + .012 * i
        w.solid(up, -L - .06, L + .06, hh, T, "white teal white", [(a - d / 2, a + d / 2, 0, 2.2) for a, d in doors] + wins, cut + .012 * (i % 2) if up else None, tones=(0, 1, 2))
        for a0, a1, y0, y1 in wins:
            glaze(w.on(up) if up else w, (a0 + a1) / 2, y0, y1, a1 - a0, "steel", "glass", max(1, round((a1 - a0) / 1.1) - 1), 0, .1, .34, sill=False)
        for a, d in doors:
            doorway(w, w.on(up) if up else w, a, d, 2.2, "steel", .42, .16, cut + .012 * (i % 2) if up else None)
        f = w.on(base)
        f.c = w.c + w.n * (T / 2)
        for a0, a1 in _gaps(-L, L, [(a - d / 2 - .14, a + d / 2 + .14) for a, d in doors]):
            f.quad((a0 + a1) / 2, .78, a1 - a0 - .02, .12, .014, "red")
            f.quad((a0 + a1) / 2, .6, a1 - a0 - .02, .05, .014, "white")
            f.box((a0 + a1) / 2, .16, a1 - a0 - .02, .3, .1, "steel", .03)
        for a0, a1 in spans:
            pc = w.at((a0 + a1) / 2, 1.3)
            col(r, "Wall_" + ("W", "S", "E", "N", "W")[i], (a1 - a0, 2.6, T), pc, rot_y=w.yaw)
    # ---- the hull, keel up
    nx, ny = 13, 10
    x_ = lambda i: -6.85 + 13.35 * i / nx
    def half(x):
        t = max(0.0, min(1.0, (x + 6.85) / 5.4))
        e = max(0.0, (x - 4.0) / 2.5)
        return 3.9 * math.sin(t * math.pi / 2) ** .8 * (1 - .22 * e)
    def crown(x):
        t = max(0.0, min(1.0, (x + 6.85) / 4.0))
        return 1.7 + 1.35 * math.sin(t * math.pi / 2)
    G = []
    for i in range(nx + 1):
        x, row = x_(i), []
        for j in range(ny + 1):
            a = math.pi * j / ny
            row.append((x - (.35 * math.sin(a) if i == 0 else 0), 2.42 + abs(math.sin(a)) ** .72 * crown(x) - (.0), -math.cos(a) * max(half(x), .05) * (1 if j not in (0, ny) else 1.0)))
        G.append(row)
    tones = {}
    def tone(p, i, j):
        if p == "low":
            return 4
        k = min(j, ny - 1 - j)
        if p == "rim" or k == 0:
            return 1
        if k == 1:
            return 2
        return tones.setdefault((i, j), 3 if g.random() < .13 else (0 if g.random() < .8 else 5))
    HK = "hull white teal algae wood_d rust".split()
    F = []                                                                      # one skin, nobody sees it from below
    for i in range(nx):
        for j in range(ny):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            mid = sum((Vector(p) for p in q), Vector()) / 4
            look = (mid.x * .02 - (.4 if i < 4 else 0), mid.y - 2.0, mid.z)
            F += [([q[0], q[1], q[2]], HK[tone("top", i, j)], look), ([q[0], q[2], q[3]], HK[tone("top", i, j)], look)]
    hold(skin(top, F + [([(6.5, y, z) for _, y, z in G[-1]], "teal", (1, 0, 0))]))
    s(top, (-6.85, 2.3, 0), (-7.0, 4.15, 0), .16, "white", .2)                     # the stem
    for x0, x1 in ((-5.6, 5.9),):                                               # keel
        P = [(x, 2.42 + crown(x) + .0) for x in [x0 + (x1 - x0) * i / 6 for i in range(7)]]
        hold(prismz(top, [(x, y - .06) for x, y in P] + [(x, y + .26) for x, y in P[::-1]], -.12, .12, "hull_d"))
    # rudder and propeller in the air
    hold(prismz(top, [(5.4, 5.3), (6.3, 5.0), (6.5, 6.0), (5.9, 6.05)], -.07, .07, "hull_d"))
    s(top, (6.2, 4.1, 0), (6.75, 4.1, 0), .14, "steel")
    for i in range(3):
        t = i * 2.094 + .3
        q = bev.grp("spot", top, (6.62, 4.1, 0), rot=(math.degrees(t), 0, 0))
        hexbox(q, [(-.05, .06, -.1), (-.05, .62, -.26), (-.05, .7, .1), (-.05, .06, .1)], [(.05, .06, -.1), (.02, .62, -.26), (.09, .7, .1), (.05, .06, .1)], "banana")
    for i in range(26):                                                    # barnacles
        x, a = g.uniform(-4.5, 5.6), g.uniform(.5, 2.6)
        y = 2.42 + math.sin(a) ** .72 * crown(x)
        hold(cone(top, (x, y - .02, -math.cos(a) * half(x)), g.uniform(.07, .13), .12, "white", 5))
    # vent chimney, lifebelt, name
    c(top, .22, 1.4, (3.2, 5.4, 1.2), "steel", 8)
    rev(top, [(0, .22), (.05, .36), (.2, .1)], (3.2, 6.02, 1.2), "steel", 8)
    f = Wall(top, (XM, -Z - .72), (XE, -Z - .72))
    f.box(-1.0, 2.98, 5.4, .92, .14, "teal", 0)
    for a in (-3.2, 1.2):
        s(top, f.at(a, 3.0), f.at(a, 3.0, -.7), .1, "steel")
    neon(Wall(lit, (XM, -Z - .72), (XE, -Z - .72)), "KEEL OVER", -1.0, 2.7, .36, "glow_amber", .06, .2, 1.55)
    # ---- inside: counter with a bend, stools, kitchen behind
    b(r, (7.0, 1.0, .6), (.2, .51, .95), "white red white", 0)
    b(r, (7.3, .09, .78), (.2, 1.05, .9), "teal", 0)
    k = Wall(r, (-3.3, .65), (3.7, .65))
    for i in range(14):
        k.quad(-3.25 + i * .5, .5, .24, .8, .014, "white")
    col(r, "Counter", (7.3, 1.1, .78), (.2, .55, .9))
    for i in range(6):
        stool(r, -2.7 + i * 1.15, .05, .74, "red", "steel")
    b(r, (6.2, .95, .55), (.0, .49, 2.7), "steel steel white", 0)                        # range, hob, fridge
    for i in range(3):
        c(r, .17, .03, (-2.4 + i * .5, .98, 2.7), "black", 8)
    c(r, .17, .22, (-1.9, 1.1, 2.7), "red", 8)
    b(r, (1.2, .05, .45), (.3, .985, 2.7), "black", 0)
    for i in range(3):
        c(r, .1, .05, (-.05 + i * .32, 1.02, 2.68), "wood_d", 7)
    b(r, (.3, .3, .3), (1.6, 1.12, 2.7), "white", 0)
    b(r, (.8, 1.9, .66), (3.7, .97, 2.65), "teal", 0)
    w = Wall(r, (3.3, 2.32), (4.1, 2.32))
    w.quad(0, 1.5, .7, .04, .014, "white")
    w.box(.28, 1.1, .05, .5, .05, "steel", .03)
    col(r, "Kitchen", (7.3, 1.0, .6), (.5, .5, 2.7))
    # two booths on the camera side stay low, window seats
    for x in (-2.0, 4.65):
        table(r, x, -2.25, .8, 1.2, "white", .74, 0, "steel", one=True)
        c(r, .04, .16, (x + .1, .82, -2.4), "red", 6)
        c(r, .04, .16, (x + .1, .82, -2.24), "banana", 6)
        b(r, (.26, .03, .26), (x - .15, .755, -2.0), "teal", 0)
        for e in (-1, 1):
            b(r, (.5, .44, 1.3), (x + e * .78, .23, -2.25), "red", 0)
            b(r, (.16, .5, 1.3), (x + e * .98, .66, -2.25), "red", 0)
        col(r, "Booth", (2.15, .9, 1.3), (x, .45, -2.25))
    for x in (-2.0, .2, 2.4):
        c(room, .15, .05, (x, 1.98, .9), "glow_window", 8)
        rev(r, [(0, .24), (.18, .07)], (x, 2.0, .9), "teal", 8)
        s(r, (x, 2.16, .9), (x, 2.16, 3.1), .04, "steel")
    b(wn, (3.0, .8, .05), (-1.2, 2.02, Z - T / 2 - .04), "black", 0)
    w = Wall(wn, (-2.7, Z - T / 2 - .065), (.3, Z - T / 2 - .065))
    w.text("SOUP: YES", 0, 2.08, .15, "white", .014, .22)
    w.text("SPOONS: NO", 0, 1.74, .13, "banana", .014, .22)
    b(r, (.6, 1.1, .8), (-5.0, .56, 0), "red red white", 0)                     # the juke box in the bow
    c(r, .42, .6, (-5.0, 1.1, 0), "red", 12, "x")
    j = Wall(r, (-4.7, -.4), (-4.7, .4))
    j.quad(0, .5, .6, .5, .014, "white")
    j.many([(rc(-.2 + i * .1, .5, .05, .44), "teal") for i in range(5)], .026)
    Wall(room, (-4.7, -.4), (-4.7, .4)).disc(0, 1.12, .3, .014, "glow_pink", 12)
    j.disc(0, 1.12, .12, .028, "white", 8)
    col(r, "Jukebox", (.65, 1.6, .85), (-5.0, .8, 0))
    NOTES["Town_Diner"] = "Doors: south x 1.4 (2.0 m), east z 1.3 (1.6 m) to the kitchen side. Counter z 0.5..1.3 from x -3.45 to 3.85, passage behind it 1.13 m, open at both ends (1.3 m in the west). Boxes: (0.0, -2.6, 180), (5.15, 2.65, 0)."


def ship_model(p, L, hull="red", sail="cream", deck="wood", masts=2):
    """Votive ship, bow to -x, about 25 parts thick on a string."""
    H, W_ = L * .2, L * .13
    V = [(-.56 * L, H * 1.15, 0), (-.3 * L, H, W_), (.36 * L, H * 1.1, W_ * .9), (.44 * L, H * 1.3, 0), (.36 * L, H * 1.1, -W_ * .9), (-.3 * L, H, -W_), (-.3 * L, 0, 0), (.36 * L, 0, 0)]
    F = [[0, 1, 6], [0, 6, 5], [1, 2, 7, 6], [5, 6, 7, 4], [2, 3, 7], [3, 4, 7], [0, 5, 4, 3, 2, 1]]
    hold(mesh(p, V, F, hull + " " + deck, [0] * 6 + [1]))
    for i in range(masts):
        x = (-.18 + .34 * i) * L
        top = L * (.72 - .1 * i)
        hold(s(p, (x, H * .8, 0), (x, top, 0), .025, deck))
        for y0, y1, w in ((H * 1.7, L * .4, .3), (L * .43, top - .02, .22)):
            hold(hexbox(p, [(x - .03, y0, -w * L * .6), (x - .03, y1, -w * L * .45), (x - .03, y1, w * L * .45), (x - .03, y0, w * L * .6)],
                        [(x - .07, y0, -w * L * .6), (x - .1, y1, -w * L * .45), (x - .1, y1, w * L * .45), (x - .07, y0, w * L * .6)], sail))
    skin(p, [([(-.5 * L, H * 1.2, .004 * q), (-.2 * L, H * 1.1, .004 * q), (-.2 * L, L * .55, .004 * q)], sail, (0, 0, q)) for q in (-1, 1)])


@house("Town_Church", (10, 13, 14), 6800, centre=False, swap=dict(wood_l="wood", concrete_l="concrete", steel="iron", teal_l="mint", red_d="red", concrete_d="concrete", canvas="cream"))
def church(r):
    """The sailors' church, tarred like a boat and built by people who only knew how to build boats. Every ship on a string came home. One hook is empty."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Candles")
    lan = pivot(pivot(r, "Roof_Lamp"), "Light_Lantern")
    crown = group(r, "Crown_Ships")
    g = random.Random(7)
    X, Z0, Z1, H, T = 3.9, -4.4, 6.1, 3.4, .32
    zc = (Z0 + Z1) / 2
    P = planks(-X, X, Z0, Z1, 11, ("wood", "wood_d", "wood"), .6, "z")
    flat(fl, P + [(rect(-1.4, 1.4, -6.4, Z0), "concrete"), (rect(-4.6, -X, 1.9, 3.9), "concrete")])
    rug(fl, rect(-.75, .75, -4.2, 3.4), "blue", None)
    flat(fl, [([(x - .5, z), (x, z + .2), (x + .5, z), (x + .5, z + .12), (x, z + .32), (x - .5, z + .12)], "teal") for z in (-3.6, -2.6, -1.6, -.6, .4, 1.4, 2.4) for x in (0,)], .046)
    h = Shell(r, -X, X, Z0, Z1, H, T, "bark bark cream", S=[(-1.1, 1.1, 0, 2.6)], W=[(2.0, 3.8, 0, 2.3), (-3.2, -2.2, 1.3, 2.5), (-.6, .4, 1.3, 2.5)], E=[(-3.2, -2.2, 1.3, 2.5), (-.6, .4, 1.3, 2.5), (2.4, 3.4, 1.3, 2.5)], cut=1.0)
    for q in "SWNE":
        h.clad(q, .46, H, .5, .1, "wood_d", d=.07, seed=3)
    h.plinth(.44, .14, "concrete")
    h.door("S", 0, "red", .24)
    h.door("W", 0, "red")
    pane = ("glow_window", "sky", "coral", "banana")
    for q in "WE":
        for k, o in enumerate(h.open[q]):
            if o[2] > .1:
                h.glass(q, k, "cream", ("sky", "coral", "banana")[k % 3], 1, 1)
    # ---- roofs: skirt, nave, and above them the bell stage: three times the same boat, smaller each time
    XO, ZA, ZB = X + T / 2, Z0 - T / 2, Z1 + T / 2
    S1 = ("teal", "teal_d", "teal", "teal", "mint")
    for e in (-1, 1):
        slope(top, (e * 5.0, 2.72, ZA - .6), (e * 5.0, 2.72, ZB + .6), (e * 3.75, 3.86, ZB + .1), (e * 3.75, 3.86, ZA - .1), 3, 9, S1, 5 + e, .06, "teal_d", .1)
        slope(top, (e * 4.35, 4.0, ZA - .45), (e * 4.35, 4.0, ZB + .45), (0, 8.2, ZB + .45), (0, 8.2, ZA - .45), 8, 9, S1, 15 + e, .06, "teal_d", .1)
        for z in (ZA - .45, ZB + .45):
            s(top, (e * 4.38, 3.9, z), (0, 8.12, z), .12, "red", .3)
        for z in (ZA - .6, ZB + .6):
            s(top, (e * 5.0, 2.66, z), (e * 3.75, 3.8, z), .1, "red", .22)
    for w in (Wall(top, (-X, ZA + .12), (X, ZA + .12)), Wall(top, (X, ZB - .12), (-X, ZB - .12))):
        w.slab(.26, [([(-X, H - .02), (X, H - .02), (X, 4.3), (0, 7.98), (-X, 4.3)], 0, 0, 0)], "bark")
        for a in (-2.6, -1.3, 0, 1.3, 2.6):
            w.box(a, (H + 7.4 - abs(a) * .98) / 2, .1, 7.4 - abs(a) * .98 - H, .07, "wood_d", .15)
    for e in (-1, 1):                                                       # low walls between skirt and nave roof
        b(top, (.2, .5, ZB - ZA), (e * 3.72, 3.95, zc), "bark", 0)
    s(top, (0, 8.26, ZA - .5), (0, 8.26, ZB + .5), .2, "red", .2)
    for z, sg in ((ZA - .5, -1), (ZB + .5, 1)):                              # figureheads on the gables: two sea serpents
        hold(ttube(top, [(0, 8.1, z), (0, 8.6, z + sg * .3), (0, 9.0, z + sg * .34), (0, 9.24, z + sg * .62), (0, 9.14, z + sg * .95)], [.12, .15, .13, .15, .04], "red", 5))
        hold(cone(top, (0, 9.28, z + sg * .5), .07, .3, "banana", 4))
    # porch
    for e in (-1, 1):
        s(r, (e * 1.5, .02, -5.9), (e * 1.5, 1.0, -5.9), .2, "bark")
        s(top, (e * 1.5, 1.03, -5.9), (e * 1.5, 3.1, -5.9), .2, "bark")
        slope(top, (e * 1.95, 2.72, -6.45), (e * 1.95, 2.72, ZA), (0, 4.5, ZA), (0, 4.5, -6.45), 4, 3, S1, 30 + e, .06, "teal_d", .1)
        s(top, (e * 1.98, 2.64, -6.45), (0, 4.42, -6.45), .1, "red", .24)
        col(r, "Porch", (.3, 3, .3), (e * 1.5, 1.5, -5.9))
    s(top, (0, 4.54, -6.5), (0, 4.54, ZA), .16, "red", .14)
    pw = Wall(top, (-1.6, -6.1), (1.6, -6.1))
    hold(pw.slab(.1, [([(-1.5, 2.8), (1.5, 2.8), (0, 4.16)], 0, 0, 0)], "bark"))
    hold(pw.band([(math.cos(math.pi * i / 5) * .24, 3.3 + math.sin(math.pi * i / 5) * .24) for i in range(10)], [(math.cos(math.pi * i / 5) * .36, 3.3 + math.sin(math.pi * i / 5) * .36) for i in range(10)], .03, .14, "white", True))
    # ridge turret with the lantern: a small lighthouse
    ty = zc - 1.2
    b(top, (2.0, 2.1, 2.0), (0, 8.35, ty), "bark", 0)
    for e in (-1, 1):
        for w in (Wall(top, (-1.0, ty - 1.0), (1.0, ty - 1.0)), Wall(top, (-1.0, ty + 1.0), (-1.0, ty - 1.0))):
            w.poly([(e * .45 - .24, 8.5), (e * .45 + .24, 8.5), (e * .45 + .24, 9.0), (e * .45, 9.24), (e * .45 - .24, 9.0)], .014, "black")
    R4 = lambda q, y: rct(q, q, y, 2, 2, (0, ty))
    gg = random.Random(5)
    stack(top, [R4(1.45, 9.36), R4(1.45, 9.46), R4(1.0, 9.96), R4(1.04, 9.96), R4(.62, 10.5)], "teal teal_d mint red", lambda k, i: 3 if k <= 0 else gg.choice((0, 1, 2, 0)))
    c(top, .5, .18, (0, 10.56, ty), "red", 8)
    c(lan, .36, .9, (0, 11.08, ty), "glow_window", 8)
    for i in range(8):
        t = math.pi * (i + .5) / 4
        s(top, (math.cos(t) * .42, 10.6, ty + math.sin(t) * .42), (math.cos(t) * .42, 11.56, ty + math.sin(t) * .42), .05, "iron")
    rev(top, [(0, .62), (.1, .6), (.7, .06), (.76, 0)], (0, 11.5, ty), "red", 8)
    s(top, (0, 12.1, ty), (0, 12.95, ty), .05, "iron")
    for q in (-1, 1):                                                        # a fish turns in the wind
        skin(top, [([(0, y, ty + z) for z, y in fishy(0, 12.7, .95, 1, .5)], "banana", (q, 0, 0))][:1] if q > 0 else [([(-.012, y, ty + z) for z, y in fishy(0, 12.7, .95, 1, .5)], "banana", (-1, 0, 0))])
    # ---- inside. The pulpit is the bow of the boat that did not come home, it sticks out of the north wall
    V0, zb = [], Z1 - T / 2
    ribs = [(zb + .05, 1.35, .95), (zb - .8, 1.2, .9), (zb - 1.5, .75, .75), (zb - 2.05, .05, .25)]
    rows = []
    for z, w_, d in ribs:
        rows.append([(-w_, 2.2 + (zb - z) * .16, z), (-w_ * .82, 1.35 + (zb - z) * .13, z + .02), (-w_ * .34, .62 + (zb - z) * .24, z + .04), (w_ * .34, .62 + (zb - z) * .24, z + .04), (w_ * .82, 1.35 + (zb - z) * .13, z + .02), (w_, 2.2 + (zb - z) * .16, z)])
    F = []
    for a, d in zip(rows, rows[1:]):
        for i in range(5):
            q = [a[i], a[i + 1], d[i + 1], d[i]]
            mid = sum((Vector(p) for p in q), Vector()) / 4
            F.append((q, ("cream", "red", "red", "red", "cream")[i], tuple(mid - Vector((0, 2.0, mid.z + .3)))))
            F.append(([(p[0] * .96, p[1] + .02, p[2] + .03) for p in q], "wood_d", tuple(Vector((0, 2.0, mid.z + .3)) - mid)))
    skin(r, F)
    for a, d in zip(rows, rows[1:]):
        for i in (0, 5):
            s(r, a[i], d[i], .12, "wood", .1)
    s(r, (0, 2.2 + 2.05 * .16, zb - 2.0), (0, 3.0, zb - 2.7), .13, "wood")                        # bowsprit
    b(r, (.9, .06, .5), (0, 2.42, zb - 1.05), "wood_d", 0, rot=(20, 0, 0))                          # the book lies open
    b(r, (.62, .07, .4), (0, 2.5, zb - 1.07), "cream", 0, rot=(20, 0, 0))
    b(r, (1.9, .64, 1.0), (0, .33, zb - .55), "concrete", 0)
    col(r, "Pulpit", (2.5, 2.4, 1.6), (0, 1.2, zb - .8))
    for i in range(4):                                                       # steps up to it
        b(r, (.8, .34 * (i + 1), .36), (1.75, .17 * (i + 1) + .01, zb - 1.6 + i * .38), "wood_d wood wood", 0)
    for e in (-1, 1):
        b(r, (.09, 1.3, .09), (1.75 + e * .4, .65, zb - 1.77), "wood_d", 0)
    for y, a in ((.75, 5), (1.1, -6)):                                       # shut with two boards
        b(r, (1.0, .15, .05), (1.75, y, zb - 1.83), "wood", 0, rot=(0, 0, a))
    col(r, "Steps", (.85, 1.2, 1.7), (1.75, .6, zb - .95))
    # pews
    for j, z in enumerate((-3.3, -1.9, -.5, .9)):
        for e in (-1, 1):
            if j == 3 and e < 0:
                continue
            x = e * 2.32
            b(r, (2.6, .08, .44), (x, .45, z), "wood", 0)
            b(r, (2.6, .46, .07), (x, .74, z - .23), "wood_d", 0, rot=(-8, 0, 0))
            for q in (-1, 1):
                b(r, (.08, .92, .56), (x + q * 1.28, .47, z - .04), "wood_d", 0)
            if (j + (e > 0)) % 2:
                b(r, (.24, .06, .18), (x + .5, .52, z), "red", 0, rot_y=20)
            col(r, "Pew", (2.7, .9, .55), (x, .45, z))
    # candles in a sand box, one for everybody; the wall of names
    b(r, (.62, .74, 1.7), (3.35, .39, 3.0), "wood_d wood_d sand", 0)
    for i in range(12):
        x, z = 3.18 + .34 * (i % 2), 2.3 + .13 * i
        q = .1 + .05 * (i * 7 % 4)
        hold(c(r, .028, q, (x, .77 + q / 2, z), "cream", 5))
        if i % 3:
            hold(c(lit, .03, .1, (x, .81 + q, z), "glow_amber", 4, r2=.0))
    col(r, "Candles", (.65, .9, 1.7), (3.35, .45, 3.0))
    nw = h.inn("N")
    for e in (-1, 1):
        nw.box(e * 2.75, 1.95, 1.5, 1.7, .06, "blue", .01)
        nw.many([(rc(e * 2.75 + dx, 2.62 - .19 * k, .5 - .09 * ((k * 3 + (dx > 0)) % 4), .06), "cream") for k in range(8) for dx in (-.34, .34)], .054)
    # ---- the fleet on strings, hung from two tie beams
    for z in (-2.6, .2, 3.0):
        hold(s(crown, (-X + .1, 3.5, z), (X - .1, 3.5, z), .16, "wood_d"))
    for i, (x, z, L, k, yw) in enumerate(((-2.1, -2.6, 1.6, "red", 78), (2.2, -2.6, 1.4, "teal", 100), (0, .2, 2.1, "blue", 86), (-2.4, 3.0, 1.5, "banana", 74))):
        y = 2.3 - .1 * (i % 2)
        p = spot(crown, x, z, yw, y)
        ship_model(p, L, k, "cream", "white")
        hold(s(crown, (x, y + L * .6, z), (x, 3.5, z), .02, "cream"))
    hold(s(crown, (2.4, 3.45, 3.0), (2.4, 3.1, 3.0), .02, "cream"))                               # the empty hook
    hold(tube(crown, [(2.4, 3.1, 3.0), (2.46, 3.02, 3.0), (2.4, 2.95, 3.0), (2.33, 3.0, 3.0)], .018, "iron", 4))
    NOTES["Town_Church"] = ("Doors: south x 0 through a porch (2.2 m), west z 2.9 (1.8 m). Aisle 2 m wide, pews z -3.6..1.2, free floor z 1.4..3.8. Boxes: (-3.0, 5.2, 0), (3.1, 1.6, 0). "
                            "Crown_Ships: votive ships below tie beams, 2.4 m and more above the floor, should fade by themselves.")


@house("Town_PortOffice", (8.8, 11, 8.5), 6200, centre=False, swap=dict(wood_l="wood", concrete_l="white", steel_d="iron", steel="iron", glass_d="blue_d", red_d="red", rust_d="rust"))
def portoffice(r):
    """The clock runs seven minutes fast, so that no ship would ever be late. In the end one was early."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    clockl = pivot(pivot(r, "Roof_Clock"), "Light_Clock")
    X, Z0, Z1, H, T = 3.95, -3.7, 3.7, 3.4, .3
    flat(fl, planks(-X, X, Z0, Z1, 21, ("wood", "wood_d", "wood"), .6) + [(rect(-2.4, -.2, -4.4, Z0), "concrete"), (rect(X, 4.45, .5, 2.5), "concrete")])
    rug(fl, rect(-2.1, -.1, -2.75, -.35), "blue", "teal")
    h = Shell(r, -X, X, Z0, Z1, H, T, "rust rust cream", S=[(-2.2, -.4, 0, 2.5), (1.0, 3.2, 1.2, 2.5)], W=[(-2.6, -.8, 1.2, 2.5), (.8, 2.6, 1.2, 2.5)], E=[(.6, 2.4, 0, 2.3)])
    for q, seed in zip("SWNE", (3, 4, 5, 6)):                                     # bricks
        hol = [(min(h.a(q, o[0]), h.a(q, o[1])), max(h.a(q, o[0]), h.a(q, o[1])), o[2], o[3]) for o in h.open[q]]
        L = h.w[q].L / 2
        if h.up[q]:
            h.out(q, False).stones(-L, L, .5, .98, seed, .014, hol, .3, ("rust_d", "coral_d", "coral"), .24, .6)
        h.out(q).stones(-L, L, 1.08 if h.up[q] else .5, H - .1, seed + 9, .014, hol, .26, ("rust_d", "coral_d", "coral"), .24, .6)
    h.plinth(.44, .12, "white")
    h.door("S", 0, "white", .22)
    h.door("E", 0, "white")
    for q, k in (("S", 1), ("W", 0), ("W", 1)):
        h.glass(q, k, "white", "glass", 1, 1)
        o = h.open[q][k]
        h.out(q).box(h.a(q, (o[0] + o[1]) / 2), 2.7, o[1] - o[0] + .3, .24, .12, "white", .04)
    # corner stones
    for x in (-1, 1):
        for z in (-1, 1):
            for k in range(4):
                up = r if k == 0 and (x < 0 or z < 0) else top
                y = (.72, 1.4, 2.1, 2.8)[k]
                b(up, (.5 if k % 2 else .4, .42, .4 if k % 2 else .5), (x * (X - .02), y, z * (Z1 - .02)), "white", 0)
    # cornice and upper floor: the harbour master's glass bridge, wider at its top
    b(top, (2 * X + .7, .26, Z1 - Z0 + .7), (0, H + .1, 0), "white", 0)
    b(top, (2 * X - .2, .2, Z1 - Z0 - .2), (0, H + .3, 0), "concrete", 0)
    O = lambda e, y: octo(3.05 + e, 2.85 + e, 1.35, y, 1)
    stack(top, [O(0, H + .3), O(0, H + 1.1)], "blue", None, (False, False))
    for a, d in zip(O(0, 0), O(0, 0)[1:] + O(0, 0)[:1]):
        w = Wall(top, (a[0], a[2]), (d[0], d[2]))
        w.quad(0, H + .7, w.L - .16, .12, .014, "white")
        w.box(0, H + 1.12, w.L + .1, .12, .3, "white", .02)
    ga, gb = O(-.03, H + 1.16), O(.42, H + 2.5)
    F = []
    for i in range(8):
        j = (i + 1) % 8
        n = 3 if math.dist(ga[i], ga[j]) > 2.4 else 2
        lerp = lambda p, q, t: tuple(Vector(p).lerp(Vector(q), t))
        for k in range(n):
            q = [lerp(ga[i], ga[j], k / n), lerp(ga[i], ga[j], (k + 1) / n), lerp(gb[i], gb[j], (k + 1) / n), lerp(gb[i], gb[j], k / n)]
            mid = sum((Vector(p) for p in q), Vector()) / 4
            F.append((q, ("glass", "sky", "glow_window", "glass")[(i * 3 + k) % 4], (mid.x, 0, mid.z)))
            s(top, q[0], q[3], .09, "white")
    hold(skin(top, F))
    hold(stack(top, [O(.75, H + 2.46), O(.75, H + 2.66), O(.2, H + 2.95)], "white blue", lambda k, i: 1 if k == 1 or k > 1 else 0, (True, True)))
    for i in range(8):                                                       # gallery
        p, q = O(.55, 0)[i], O(.55, 0)[(i + 1) % 8]
        for hh in (.45, .85):
            s(top, (p[0], H + .4 + hh, p[2]), (q[0], H + .4 + hh, q[2]), .05, "white")
        s(top, (p[0], H + .1, p[2]), (p[0], H + 1.28, p[2]), .06, "white")
    # clock tower on the south western corner of the roof
    tx, tz = -1.2, -.9
    b(top, (2.0, 3.4, 2.0), (tx, H + 4.0, tz), "rust", 0)
    for y in (H + 2.98, H + 5.6):
        b(top, (2.3, .2, 2.3), (tx, y, tz), "white", 0)
    for w, wl in ((Wall(top, (tx - 1, tz - 1), (tx + 1, tz - 1)), Wall(clockl, (tx - 1, tz - 1), (tx + 1, tz - 1))), (Wall(top, (tx - 1, tz + 1), (tx - 1, tz - 1)), Wall(clockl, (tx - 1, tz + 1), (tx - 1, tz - 1)))):
        y = H + 4.3
        pt = lambda R, n=14: [(math.cos(2 * math.pi * i / n) * R, y + math.sin(2 * math.pi * i / n) * R) for i in range(n)]
        w.band(pt(.8), pt(.95), -.03, .14, "white", True)
        wl.disc(0, y, .82, .02, "glow_white", 14)
        w.many([([(math.sin(t) * .6 - math.cos(t) * .035, y + math.cos(t) * .6 + math.sin(t) * .035), (math.sin(t) * .6 + math.cos(t) * .035, y + math.cos(t) * .6 - math.sin(t) * .035), (math.sin(t) * .76 + math.cos(t) * .035, y + math.cos(t) * .76 - math.sin(t) * .035), (math.sin(t) * .76 - math.cos(t) * .035, y + math.cos(t) * .76 + math.sin(t) * .035)], "blue_d") for t in [math.pi * k / 6 for k in range(12)]], .034)
        for t, L, wd, o in ((math.radians(-28), .4, .1, .05), (math.radians(222), .62, .07, .062)):
            d, n_ = Vector((math.sin(t), math.cos(t))), Vector((math.cos(t), -math.sin(t)))
            w.poly([tuple(Vector((0, y)) + d * u + n_ * v) for u, v in ((-.12, -wd / 2), (L, -wd / 4), (L, wd / 4), (-.12, wd / 2))], o, "blue_d")
    stack(top, [rct(1.25, 1.25, H + 5.68, 1, 1, (tx, tz)), rct(.62, .62, H + 6.5, 1, 1, (tx, tz)), rct(.1, .1, H + 7.2, 1, 1, (tx, tz))], "teal teal_d", lambda k, i: i % 2)
    s(top, (tx, H + 7.1, tz), (tx, H + 7.6, tz), .06, "iron")
    # signal mast with flags on the eastern side: they spell WAIT
    mx, mz = 2.0, 1.4
    s(top, (mx, H + 2.8, mz), (mx, H + 7.4, mz), .12, "white")
    s(top, (mx - 1.1, H + 6.2, mz), (mx + 1.1, H + 6.2, mz), .08, "white")
    for i, k in enumerate((("white", "blue"), ("banana", "red"), ("banana", "blue"), ("red", "white"))):
        y = H + 5.95 - i * .62
        for q in (-1, 1):
            skin(top, [([(mx + .95, y, mz + .01 * q), (mx + .95, y - .5, mz + .01 * q), (mx + .55, y - .5, mz + .01 * q), (mx + .55, y, mz + .01 * q)], k[0], (0, 0, q)), ([(mx + .55, y, mz + .01 * q), (mx + .55, y - .5, mz + .01 * q), (mx + .15, y - .5, mz + .01 * q), (mx + .15, y, mz + .01 * q)], k[1], (0, 0, q))])
    s(top, (mx + .96, H + 6.2, mz), (mx + .96, H + 3.2, mz), .025, "iron")
    # sign
    f = h.out("S")
    f.box(0, 3.04, 5.2, .52, .1, "blue_d", .03)
    f.text("HARBOR MASTER", 0, 2.9, .19, "white", .096, .25, 1.45)
    # ---- inside
    # office in front, the archive with the chart behind it, in the east two steps from the desk: his bed and his stove
    hm = Home(globals(), r, "cream white cream", "white", 2.7)
    zi, xi = Z1 - T / 2, X - T / 2
    hm.wall("x", .3, -zi, zi, [(-1.6, 1.55)])
    hm.wall("z", .6, -xi, .22, [(-1.35, 1.55)])
    p = spot(r, -3.0, -.95, 90)
    b(p, (2.4, .74, 1.05), (0, .39, 0), "wood_d wood_d wood", 0)                             # desk with the big book
    b(p, (.8, .07, .55), (-.3, .8, -.05), "cream", 0, rot_y=6)
    b(p, (.03, .075, .56), (-.3, .805, -.05), "red", 0, rot_y=6)
    hold(rev(p, [(0, .1), (.04, .1), (.3, .03), (.34, .12), (.44, .02)], (.8, .76, .1), "brass", 7))
    q = spot(lit, -3.0, -.95, 90)
    c(q, .07, .05, (.8, 1.12, .1), "glow_window", 6)
    b(p, (.4, .2, .3), (-.95, .85, .2), "black", 0, rot_y=-14)
    col(r, "Desk", (1.05, .9, 2.4), (-3.0, .45, -.95))
    chair(r, -2.05, -.95, 90, "wood_d", "red")
    bed(r, .97, 2.44, 0, "blue", "wood_d", .95, 1.95)
    col(r, "Bed", (1.0, .9, 2.05), (.94, .45, 2.45))
    hm.kitchen(3.46, -.75, 90, 1.7, "teal", "wood", "iron", "steel")
    n = h.inn("N")
    n.box(-1.35, 2.0, 3.9, 1.9, .07, "wood_d", .01)                                          # the chart of the harbour
    n.quad(-1.35, 2.0, 3.7, 1.7, .06, "sky")
    n.poly([(-3.2, 2.5), (-2.4, 2.35), (-1.2, 2.45), (-.4, 2.3), (-.3, 1.7), (-1.0, 1.6), (-2.0, 1.55), (-3.2, 1.6), (-3.2, 1.15), (.5, 1.15), (.5, 2.85), (-3.2, 2.85)], .072, "sand")
    n.poly([(-2.6, 1.85), (-1.3, 1.85), (-1.15, 1.95), (-1.3, 2.05), (-2.6, 2.05)], .084, "red")
    n.poly([(-.25, 1.5), (.05, 1.5), (.05, 1.95), (-.1, 2.1), (-.25, 1.95)], .084, "banana")
    q = [(p[0] * .8, H + 2.985, p[2] * .8) for p in O(.2, 0)]                                # white ring and a gull's nest on the bridge
    skin(top, [([q[i], q[(i + 1) % 8], tuple(Vector(q[(i + 1) % 8]) * .93 + Vector((0, (H + 2.985) * .07, 0))), tuple(Vector(q[i]) * .93 + Vector((0, (H + 2.985) * .07, 0)))], "white", (0, 1, 0)) for i in range(8)])
    hold(rev(top, [(0, .4), (.18, .5), (.2, .36), (.08, .1)], (1.2, H + 2.94, -1.3), "wood_d wood", 9, lambda k, i: i % 2))
    for a in (0, 2.1, 4.2):
        hold(ball(top, (1.2 + math.cos(a) * .13, H + 3.12, -1.3 + math.sin(a) * .13), .1, "white", 6))
    shelf(r, 2.6, 3.36, 2.2, 2.4, 0, "wood_d", 5, ("blue", "red", "cream", "teal"), 8)
    col(r, "Shelf", (2.2, 2.4, .5), (2.6, 1.2, 3.35))
    for i in range(3):                                                         # filing cabinets
        b(r, (.62, 1.25, .6), (-3.45, .65, 2.85 - i * .66), "teal", 0)
        w = Wall(r, (-3.14, 2.55 - i * .66), (-3.14, 3.15 - i * .66))
        for y in (.3, .66, 1.02):
            w.quad(0, y, .48, .28, .014, "teal_d")
            w.quad(0, y + .05, .16, .04, .026, "white")
    col(r, "Files", (.65, 1.3, 2.0), (-3.45, .65, 2.2))
    c(r, .34, .72, (3.2, .38, -2.7), "iron", 9)                                             # stove, telescope
    c(r, .1, 2.6, (3.2, 2.0, -2.7), "iron", 7)
    Wall(lit, (3.2 - .3, -3.04), (3.2 + .3, -3.04)).quad(0, .4, .24, .16, .014, "glow_amber")
    col(r, "Stove", (.8, 1, .8), (3.2, .5, -2.7))
    for i in range(3):
        t = 2.1 * i
        s(r, (-3.1 + math.cos(t) * .4, .02, -2.9 + math.sin(t) * .4), (-3.1, 1.25, -2.9), .06, "wood")
    log(r, (-2.75, 1.2, -2.7), (-3.5, 1.5, -3.15), .1, "brass", 7, .06)
    col(r, "Telescope", (.8, 1.4, .8), (-3.1, .7, -2.9))
    NOTES["Town_PortOffice"] = "Doors: south x -1.3 (1.8 m), east z 1.5 (1.8 m). Office x -3.8..0.2, z -3.5..0.5; archive x -3.8..0.2, z 0.7..3.5 (door x -1.35); his room x 0.4..3.8 (door z -1.6, 1.55 m each). Boxes: (-2.2, 3.1, 0), (-0.55, 3.1, 0). The upper bridge belongs to Roof. Light_Clock: the two dials (south, west)."


def ice_table(r, x, z, L, yaw, seed, load="fish", D=1.15):
    """Steel table full of crushed ice with the catch in rows, front to -z."""
    p, g = spot(r, x, z, yaw), random.Random(seed)
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(p, (.08, .7, .08), (ex * (L / 2 - .15), .36, ez * (D / 2 - .14)), "steel_d")
    b(p, (L - .1, .06, D - .16), (0, .24, 0), "steel_d", 0)
    hexbox(p, rct(L / 2 - .06, D / 2 - .06, .66, 1, 1), rct(L / 2, D / 2, .9, 1, 1), "steel_l")
    skin(p, [([(x_, .912 + (.09 if z_ > 0 else 0), z_) for x_, z_ in rect(-L / 2 + .06, L / 2 - .06, -D / 2 + .06, D / 2 - .06)], "ice", (0, 1, 0))])
    n = max(2, round(L / .44))
    for i in range(n):
        a = -L / 2 + L * (i + .5) / n
        k = load if isinstance(load, str) else load[i * len(load) // n]
        if g.random() < .12:
            continue
        if k == "crab":
            for zz in (-.26, .2):
                hold(b(p, (.26, .1, .2), (a, .98 + (zz > 0) * .06, zz), "red", 0, rot_y=g.uniform(-30, 30)))
                for e in (-1, 1):
                    hold(b(p, (.1, .06, .1), (a + e * .19, .98 + (zz > 0) * .06, zz - .13), "coral", 0, rot_y=40 * e))
        elif k == "oyster":
            for q in range(5):
                hold(c(p, .1, .05, (a + g.uniform(-.2, .2), .97 + .04 * (q % 2), g.uniform(-.38, .38)), "concrete_l", 6))
        else:
            hold(fish(p, (a, 1.0, g.uniform(-.06, .06)), g.uniform(.86, 1.0), {"fish": "fish fish_d", "salmon": "salmon coral_d", "gold": "banana_d hazard_d", "mack": "teal_l teal_d"}[k], rot=(90, 90 + g.uniform(-9, 9), 0), h=.36, w=.17))
    col(r, "Table", (L, 1.0, D), (x, .5, z), yaw)
    return p


@house("Town_FishHall", (34, 9, 20), 9600, dict(concrete_l="concrete", steel_d="steel", steel_l="steel", wood_l="wood", rust_d="rust", hazard_d="banana_d", red_d="red", coral_d="coral", iron="steel", cream="white"))
def fishhall(r):
    """The roof is a wave that never breaks. Below it the fish was sold backwards: the clock counts down, and whoever shouts first pays most. It stopped at 4."""
    top, fl, lit, clock = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Hall"), group(r, "Light_Clock")
    g = random.Random(12)
    X, Z = 16.2, 9.2
    pal = ("concrete", "concrete_w", "concrete", "concrete_d")
    flat(fl, tiles(-X, X, -Z, Z, 14, 8, lambda i, j: pal[(i * 5 + j * 3) % 4] if (i + j) % 3 else "concrete"))
    # gutters with red grates, a painted fish on the floor, sold and shipped lanes
    flat(fl, [(rect(-15.6, 15.6, z - .16, z + .16), "teal_d") for z in (-6.6, 3.55)] + [([(x, z) for x, z in fishy(-9.5, -1.55, 5.2, 1, .4)], "teal"), (rect(4.6, 14.6, -5.9, -5.75), "banana"), (rect(4.6, 14.6, 2.75, 2.9), "banana"), (rect(4.6, 4.75, -5.75, 2.75), "banana")], .034)
    flat(fl, [(disc(-11.4, -1.4, .17, 8), "white")], .046)
    # ---- the roof: a wave that rises from the south and curls over in the north
    prof = [(-9.9, 4.15), (-8.2, 4.35), (-5.8, 4.75), (-3.2, 5.45), (-.6, 6.45), (2.0, 7.55), (4.4, 8.35), (6.6, 8.6), (8.4, 8.2), (9.5, 7.3), (9.9, 6.2)]
    nx = 17
    G = [[(-17 + 34 * i / nx, y + .16 * math.sin(i * .74) * (1 - abs(z) / 16), z) for z, y in prof] for i in range(nx + 1)]
    light = {(i, j) for i in range(2, nx, 4) for j in (3, 4, 5)}
    F = []
    for i in range(nx):
        for j in range(len(prof) - 1):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            k = "ice" if (i, j) in light else ("white" if j >= 8 else ("sky" if (i * 7 + j * 3) % 11 == 0 else ("teal_d", "teal", "teal", "teal_l")[(i + j // 2) % 2 + (1 if j > 4 else 0)]))
            F.append((q, k, (0, 1, .3 if j > 7 else 0)))
            F.append(([(x, y - .2, z) for x, y, z in q], "wood", (0, -1, 0)))
    for i in range(nx):                                                        # eaves
        for j, sg in ((0, -1), (len(prof) - 1, 1)):
            a, d = G[i][j], G[i + 1][j]
            F.append(([a, d, (d[0], d[1] - .34, d[2]), (a[0], a[1] - .34, a[2])], "white", (0, 0, sg)))
    for i, sg in ((0, -1), (nx, 1)):
        for j in range(len(prof) - 1):
            a, d = G[i][j], G[i][j + 1]
            F.append(([(a[0], a[1] + .05, a[2]), (d[0], d[1] + .05, d[2]), (d[0], d[1] - .36, d[2]), (a[0], a[1] - .36, a[2])], "white", (sg, 0, 0)))
    skin(top, F)
    for i in range(1, nx):                                                      # standing seams
        for a, d in zip(G[i][:9], G[i][1:9]):
            hold(s(top, (a[0], a[1] + .02, a[2]), (d[0], d[1] + .02, d[2]), .08, "teal_d", .1))
    # foam where the wave curls: lumps along its crest
    for i in range(24):
        x = -16.4 + i * 1.42
        hold(ball(top, (x, 6.55 + .35 * (i % 3), 9.45 + .08 * (i % 2)), .34 + .1 * (i % 3), "white", 6))
    # ---- ten columns with branches; the two rows stand 13 m apart
    for i, x in enumerate((-14.5, -7.25, 0, 7.25, 14.5)):
        for z in (-7.9, 7.6):
            yt = 4.1 if z < 0 else 8.0
            b(r, (.9, .5, .9), (x, .25, z), "concrete", 0)
            c(r, .2, 2.6, (x, 1.75, z), "rust", 8)
            c(r, .27, .16, (x, 3.0, z), "white", 8)
            col(r, "Pillar", (.9, 3, .9), (x, 1.5, z))
            c(top, .2, yt - 3.0, (x, (yt + 3.0) / 2, z), "rust", 8)
            for e in (-1, 1):
                s(top, (x, yt - 1.0, z), (x + e * 1.9, yt - .02, z), .16, "rust")
        s(top, (x, 4.2, -7.9), (x, 4.9, 7.6), .22, "rust", .3)
        s(top, (x, 6.9, 7.6), (x, 5.0, -2.2), .14, "rust", .18)
    s(top, (-16.4, 4.12, -7.9), (16.4, 4.12, -7.9), .24, "rust", .3)
    s(top, (-16.4, 7.95, 7.6), (16.4, 7.95, 7.6), .24, "rust", .3)
    # sign along the southern eave
    w = Wall(top, (-X, -10.02), (X, -10.02))
    w.box(-7.5, 4.72, 9.4, 1.0, .14, "red", .0)
    letters(w, "FISH MARKET", -7.5, 4.36, .46, "white", .05, .16, .24, 1.6)
    for a in (-11.5, -3.5):
        s(top, (a, 4.2, -9.9), (a, 5.1, -9.9), .12, "steel")
    w.plate(fishy(9.0, 4.95, 5.4, 1, .36), -.1, .12, "banana")
    w.poly(fishy(9.05, 4.95, 3.6, 1, .16), .134, "hazard")
    w.disc(7.0, 5.08, .14, .134, "black", 8)
    for a in (7.6, 10.4):
        s(top, (a, 4.1, -9.95), (a, 4.7, -9.95), .12, "steel")
    # ---- west half: three rows of ice tables, 1.7 m aisles
    loads = [("salmon", "fish"), ("mack", "crab"), ("fish", "gold"), ("oyster", "salmon"), ("crab", "mack"), ("gold", "fish")]
    for k, (x, z) in enumerate(((-11.7, -4.7), (-5.0, -4.7), (-11.7, 1.55), (-5.0, 1.55), (-11.7, 5.6), (-5.0, 5.6))):
        ice_table(r, x, z, 5.0, 0, k, loads[k])
        y = 2.5 if k > 3 else 0
        for e in (-1, 1):                                                        # striped awnings over the back row
            if k > 3:
                s(r, (x + e * 2.4, .9, z + .5), (x + e * 2.4, 2.3, z + .5), .06, "steel")
        if k > 3:
            n = 8
            hold(skin(r, [([(x - 2.6 + 5.2 * i / n, 2.32, z + .62), (x - 2.6 + 5.2 * (i + 1) / n, 2.32, z + .62), (x - 2.6 + 5.2 * (i + 1) / n, 2.02, z - .35), (x - 2.6 + 5.2 * i / n, 2.02, z - .35)], ("red", "teal")[k % 2] if i % 2 else "white", (0, 1, 0)) for i in range(n)]))
            for e in (-1, 1):
                s(r, (x + e * 2.4, 1.6, z + .5), (x + e * 2.4, 2.0, z - .3), .05, "steel")
    for x, z, k, yw in ((-8.35, -4.75, "teal", 10), (-8.4, 1.5, "banana", -14), (-14.95, 5.4, "red", 5)):     # stacks of boxes between them
        for i in range(3):
            q = spot(r, x, z, yw + 6 * i, .02 + i * .34)
            hold(b(q, (.8, .32, .55), (0, .16, 0), k, 0))
            hold(skin(q, [([(a, .331, d) for a, d in rect(-.34, .34, -.22, .22)], "ice", (0, 1, 0))]))
        col(r, "Boxes", (.95, 1.1, .75), (x, .55, z), yw)
    # price boards on poles
    for x, z, t, k in ((-14.6, -5.0, "EEL", "teal"), (-8.35, 6.2, "COD", "red")):
        s(r, (x, .02, z), (x, 2.0, z), .06, "steel")
        q = Wall(r, (x - .5, z - .05), (x + .5, z - .05))
        q.box(0, 1.8, 1.0, .5, .1, "white", .0)
        q.text(t, 0, 1.66, .18, k, .064, .26)
    # ---- east half: the auction. Tribune in four steps along the east side, the big clock on the north
    for i in range(4):
        h_ = .42 * (i + 1)
        x0 = 12.0 + i * .95
        b(r, (.95 if i == 3 else 1.1, h_, 8.4 - .04 * i), (x0 + (.475 if i == 3 else .55), h_ / 2, -1.5), "concrete_d", 0)
        b(r, (.5, .1, 8.2), (x0 + .55, h_ + .04, -1.5), "teal" if i % 2 else "wood", 0)
    for j, i, k in ((-4.6, 1, "red"), (-3.2, 2, "banana"), (-.4, 0, "teal"), (1.3, 2, "white"), (.2, 3, "red")):     # what the bidders left on their seats
        hold(b(r, (.36, .1, .44), (12.55 + i * .95, .42 * (i + 1) + .14, j), k, 0, rot_y=j * 40))
    s(r, (15.85, 1.68, -5.6), (15.85, 1.68, 2.6), .12, "steel")
    for j in range(5):
        s(r, (15.78, 1.6, -5.6 + j * 2.05), (15.78, 2.6, -5.6 + j * 2.05), .07, "steel")
    s(r, (15.78, 2.6, -5.6), (15.78, 2.6, 2.6), .07, "steel")
    col(r, "Tribune", (4.0, 1.7, 8.5), (13.95, .85, -1.5))
    b(r, (5.6, .36, 1.7), (8.2, .18, 5.9), "wood wood wood", 0)                             # podium
    for a in range(9):
        Wall(r, (5.4, 5.05), (11.0, 5.05)).quad(-2.6 + a * .65, .18, .08, .3, .014, "banana_d")
    col(r, "Podium", (5.6, 1.4, 1.8), (8.2, .7, 5.9))
    b(r, (1.1, 1.1, .6), (6.6, .9, 5.6), "teal", 0)
    b(r, (1.3, .08, .8), (6.6, 1.48, 5.58), "wood", 0, rot=(-14, 0, 0))
    b(r, (.36, .12, .12), (6.75, 1.56, 5.5), "red", 0, rot_y=20)                                  # the hammer
    s(r, (6.75, 1.57, 5.5), (6.5, 1.53, 5.4), .05, "red")
    for x in (7.7, 9.9):
        b(r, (.24, 2.4, .24), (x, 1.5, 6.4), "rust", 0)
    w = Wall(r, (6.4, 6.2), (11.2, 6.2))
    cl = Wall(clock, (6.4, 6.2), (11.2, 6.2))
    pt = lambda R, n=20: [(math.cos(2 * math.pi * i / n) * R, 3.5 + math.sin(2 * math.pi * i / n) * R) for i in range(n)]
    w.plate(pt(1.62), -.34, .0, "white")
    w.band(pt(1.45), pt(1.66), -.02, .16, "teal", True)
    w.disc(0, 3.5, 1.46, .014, "blue_d", 20)
    for i in range(20):                                                                          # lamps around the dial: 20 down to 1, four is still lit
        t = math.pi * 2 * i / 20
        (cl if i in (4, 5) else w).disc(math.sin(t) * 1.22, 3.5 + math.cos(t) * 1.22, .1, .03, "glow_red" if i in (4, 5) else "banana_d", 7)
    cl.text("4", 0, 3.16, .46, "glow_amber", .03, .26)
    w.text("SOLD", 0, 2.4, .2, "white", .03, .24)
    # scales with a hook, hoses, a hand cart that nobody picked up
    s(r, (5.4, .02, -3.2), (5.4, 2.4, -3.2), .12, "steel")
    b(r, (.9, .1, .7), (5.4, .07, -3.2), "steel", 0)
    s(r, (5.4, 2.36, -3.2), (6.1, 2.36, -3.2), .08, "steel")
    q = Wall(r, (5.8, -3.32), (6.4, -3.32))
    q.disc(0, 2.0, .24, .0, "white", 10)
    c(r, .27, .12, (6.1, 2.0, -3.25), "red", 10, "z")
    q.bar(0, 2.0, .1, 2.18, .03, "black", .02)
    s(r, (6.1, 1.76, -3.25), (6.1, 1.3, -3.25), .03, "steel")
    hold(fish(r, (6.1, .9, -3.25), .9, "teal_l teal_d", rot=(0, 0, 90)))
    col(r, "Scales", (1.2, 2.2, .7), (5.7, 1.1, -3.2))
    flat(fl, [(disc(8.6, -1.5, 1.9, 18), "red")], .034)
    flat(fl, [(disc(8.6, -1.5, 1.65, 18), "white")], .046)
    ground_text(fl, "BID", 8.6, -1.5, .72, "red", .058, (0, 1), .26)
    # a round basin with lobsters that are still thinking about it
    rev(r, [(0, 1.35), (.62, 1.35), (.7, 1.45), (.7, 1.2), (.5, 1.15)], (1.3, .02, -1.5), "teal_d white teal", 14, lambda k, i: 1 if k in (1, 2) else (2 if i % 2 else 0))
    skin(r, [([(x, .56, z) for x, z in disc(1.3, -1.5, 1.19, 14)], "sky", (0, 1, 0))])
    for i in range(5):
        t = i * 1.3
        q = spot(r, 1.3 + math.cos(t) * .65, -1.5 + math.sin(t) * .65, i * 70, .58)
        hold(b(q, (.16, .1, .4), (0, .05, 0), "red", 0))
        hold(b(q, (.24, .05, .14), (0, .05, .26), "red", 0))
        for e in (-1, 1):
            hold(b(q, (.1, .07, .22), (e * .15, .06, -.28), "coral", 0, rot_y=e * 20))
    col(r, "Basin", (2.6, .8, 2.6), (1.3, .4, -1.5))
    for i, (x, z) in enumerate(((-13.5, -8.0), (-1.4, -8.0), (4.2, -8.0), (10.9, -8.0), (-10.9, 7.8), (3.6, 7.8), (12.6, 7.8))):  # stalls between the columns
        if i in (1, 5):
            for q in range(4):
                a = q * 1.57 + i
                hold(rev(r, [(0, .3), (.66, .36), (.7, .36), (.7, .28), (.5, .26)], (x + math.cos(a) * .42, .02, z + math.sin(a) * .42), ("wood", "teal", "wood", "rust")[q], 9))
            col(r, "Barrels", (1.6, .75, 1.6), (x, .37, z))
        elif i in (0, 3, 6):
            b(r, (1.8, .9, .8), (x, .47, z), ("red", "teal", "banana")[i // 3], 0)
            b(r, (2.0, .08, 1.0), (x, .95, z), "wood", 0)
            for q in range(3):
                hold(c(r, .2, .12, (x - .55 + q * .55, 1.05, z), ("white", "steel", "wood")[q], 8))
            col(r, "Stall", (2.0, 1.1, 1.0), (x, .55, z))
    NOTES["Town_FishHall"] = ("Open on all four sides, no walls: ten columns at x -14.5, -7.25, 0, 7.25, 14.5 and z -7.9, 7.6 (Pillar 0.9 m). Everything above 3.1 m is Roof. Aisles: z -7.4..-5.3, z -4.1..0.95 (5 m, middle), z 2.2..5, x -2.4..5. "
                              "Tribune x 12..15.9, z -5.7..2.7, not walkable. Fish net hook: anywhere in the middle aisle. Boxes: (-1.9, 1.6, 270), (3.2, 5.9, 0), (10.9, 3.9, 0).")


@house("Town_SailLoft", (12, 7, 9), 5400, dict(wood_l="wood", concrete_l="concrete", red_d="red", steel_d="steel", cream="canvas", iron="steel", rope_d="rope"))
def sailloft(r):
    """The biggest sail ever cut lies on the floor. It was meant for the ship on the slip. Now somebody cuts shirts from it, one per winter."""
    top, fl, room = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    X, Z0, Z1, H, T = 5.6, -4.0, 4.0, 3.3, .28
    flat(fl, planks(-X, X, Z0, Z1, 31, ("wood", "wood_d", "wood"), .62) + [(rect(-3.4, -.8, -4.5, Z0), "concrete"), (rect(X, 6.0, -.4, 1.6), "concrete")])
    h = Shell(r, -X, X, Z0, Z1, H, T, "coral coral_d canvas".replace("coral_d", "coral"), S=[(-3.2, -1.0, 0, 2.6), (.6, 2.6, 1.2, 2.6), (3.2, 5.0, 1.2, 2.6)], W=[(-2.6, -.6, 1.2, 2.6), (.6, 2.6, 1.2, 2.6)], E=[(-.3, 1.5, 0, 2.3)])
    for q in "SWNE":
        h.clad(q, .44, H, .42, .06, "red", t=.014)
    h.plinth(.4, .12, "concrete")
    h.door("S", 0, "white", .2)
    h.door("E", 0, "white")
    for q, k in (("S", 1), ("S", 2), ("W", 0), ("W", 1)):
        h.glass(q, k, "white", "glass", 1, 1)
    # ---- the roof is a sail: canvas panels bellied over three spars, held with ropes at the eaves
    nx, nz = 9, 8
    xs = [-6.0 + 12.0 * i / nx for i in range(nx + 1)]
    ridge = lambda x: 5.6 + .5 * math.cos((x + 1.0) * .55)
    G = [[(x, H + .22 + (ridge(x) - H) * math.sin(math.pi * j / nz) ** .8 + .1 * abs(math.sin(i * math.pi / 3)), -4.5 + 9.0 * j / nz) for j in range(nz + 1)] for i, x in enumerate(xs)]
    F = []
    for i in range(nx):
        for j in range(nz):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            mid = sum((Vector(p) for p in q), Vector()) / 4
            F.append((q, "red" if i in (4,) else ("canvas", "white")[i % 2] if (i, j) not in ((2, 2), (7, 5)) else "sky", (0, 1, mid.z * .3)))
    hold(skin(top, F))
    for x_i, sg in ((0, -1), (nx, 1)):
        hold(skin(top, [([(xs[x_i] - sg * .4, y - .04, z) for _, y, z in G[x_i]], "wood", (sg, 0, 0))]))
        for a, d in zip(G[x_i], G[x_i][1:]):
            hold(s(top, a, d, .12, "rope"))
    for j in (0, nz):
        for i in range(nx + 1):
            hold(s(top, G[i][j], (G[i][j][0], H - .3, (4.2 if j else -4.2)), .035, "rope"))
        hold(s(top, G[0][j], G[nx][j], .1, "rope"))
    c(top, .1, 1.6, (-3.4, 6.0, 0), "wood", 7)
    skin(top, [([(-3.4, 6.7, .01 * q), (-3.4, 6.2, .01 * q), (-2.3, 6.4, .01 * q)], "red", (0, 0, q)) for q in (-1, 1)])
    f = h.out("S")
    f.box(h.a("S", 2.8), 2.98, 4.2, .5, .1, "white", .03)
    f.text("SAILS", h.a("S", 2.8), 2.84, .22, "red", .094, .25, 1.6)
    # ---- the sail on the floor, one corner cut out in the shape of a shirt
    flat(fl, [([(-4.7, -1.4), (3.4, -2.6), (4.4, -.2), (1.2, 2.2), (-4.2, 1.6)], "white")], .034)
    flat(fl, [([(-4.7 + a, z0), (-4.62 + a, z0), (-4.3 + a + .1, z1), (-4.38 + a + .1, z1)], "canvas") for a, z0, z1 in ((1.6, -1.55, 1.6), (3.3, -1.8, 1.8), (5.0, -2.05, 1.95), (6.7, -2.3, 1.4))], .046)
    fx, fz = 2.6, -.9
    flat(fl, [([(fx - .35, fz - .55), (fx + .35, fz - .55), (fx + .35, fz + .2), (fx + .6, fz + .05), (fx + .75, fz + .3), (fx + .35, fz + .6), (fx - .35, fz + .6), (fx - .75, fz + .3), (fx - .6, fz + .05), (fx - .35, fz + .2)], "wood_d")], .046)
    # sewing machine on a bench along the north wall, rolls of cloth, a dummy wearing one of the shirts
    table(r, -1.4, 3.35, 3.6, .8, "wood", .8)
    p = spot(r, -1.9, 3.3, 0, .8)
    b(p, (.9, .12, .36), (0, .03, 0), "black", 0)
    b(p, (.18, .4, .2), (.34, .28, 0), "black", 0)
    b(p, (.8, .16, .18), (0, .5, 0), "black", 0)
    b(p, (.12, .3, .14), (-.32, .32, 0), "black", 0)
    c(p, .15, .05, (.46, .44, 0), "banana", 9, "x")
    b(r, (1.2, .05, .6), (-.4, .82, 3.3), "red", 0, rot_y=6)
    chair(r, -1.9, 2.45, 180, "wood", "red")
    col(r, "Bench", (3.6, .9, .85), (-1.4, .45, 3.35))
    for i, (x, y) in enumerate(((1.35, .2), (1.75, .2), (2.15, .2), (2.55, .2), (1.55, .53), (1.95, .53), (2.35, .53), (1.75, .86), (2.15, .86))):
        k = ("white", "red", "sky", "canvas", "teal")[i % 5]
        hold(c(r, .19, 1.3, (x, y, 3.15), k, 8, "z"))
        hold(c(r, .06, 1.4, (x, y, 3.15), "wood_d", 6, "z"))
    col(r, "Rolls", (1.7, 1.1, 1.4), (1.95, .55, 3.15))
    p = spot(r, 4.6, 2.9, 30)
    c(p, .24, .05, (0, .04, 0), "wood_d", 8)
    c(p, .04, 1.0, (0, .5, 0), "wood_d", 6)
    hexbox(p, [(math.cos(i * 1.047) * .2, .95, math.sin(i * 1.047) * .15) for i in range(6)], [(math.cos(i * 1.047) * .28, 1.55, math.sin(i * 1.047) * .17) for i in range(6)], "white")
    for e in (-1, 1):
        s(p, (e * .22, 1.48, 0), (e * .46, 1.2, 0), .13, "white")
    b(p, (.12, .16, .1), (0, 1.6, 0), "wood", 0)
    b(p, (.3, .06, .06), (0, 1.3, -.15), "red", 0)
    col(r, "Dummy", (.7, 1.6, .6), (4.6, .8, 2.9))
    nw = h.inn("N")
    nw.box(3.4, 2.15, 2.6, 1.2, .06, "wood_d", .01)                                              # tools on a board
    for i in range(6):
        a = 2.4 + i * .4
        nw.bar(a, 1.75, a, 2.3 + .15 * (i % 2), .06, ("steel", "red", "banana")[i % 3], .07)
        nw.quad(a, 2.45 + .1 * (i % 2), .16, .14, .11, "steel")
    ew = h.inn("E")
    for i in range(4):                                                                           # coils of rope on pegs
        ew.disc(2.2 + (i % 2) * .8, 1.3 + (i // 2) * .85, .3, .03, "rope", 10, .16)
        ew.box(2.2 + (i % 2) * .8, 1.55 + (i // 2) * .85, .08, .08, .2, "wood_d", .1)
    b(r, (.9, .5, .7), (-4.9, .27, 3.1), "wood", 0)
    hold(bev.blob("p", (.55, .3, .4), (-4.9, .6, 3.1), ms("canvas white white"), r, seed=6, subdiv=1, jit=.2))
    col(r, "Chest", (1.0, .8, .8), (-4.9, .4, 3.1))
    for x in (-3.3, 3.0):
        c(room, .16, .05, (x, 2.5, 3.5), "glow_window", 8)
        s(r, (x, 2.55, 3.5), (x, 2.55, 3.9), .05, "steel")
    NOTES["Town_SailLoft"] = "Doors: south x -2.1 (2.2 m), east z 0.6 (1.8 m). The sail lies flat on the floor, no collision. Boxes: (4.7, -3.2, 180), (-4.9, -3.2, 270), (-4.9, 1.6, 270)"


@house("Town_PenguinYard", (12, 2.65, 9), 4200, centre=False, swap=dict(concrete_l="white", steel_d="steel", iron="steel", sky="teal_l", glass="ice"))
def penguinyard(r):
    """Feeding at three. They walked out in single file, over the wall, down the quay and into the sea. One of them looked back."""
    fl = group(r, "Floor")
    g = random.Random(17)
    X, Z = 5.75, 4.25
    # floor of ice slabs around the empty pool
    fl_ = tiles(-X, X, -Z, Z, 12, 9, lambda i, j: ("ice", "white", "ice", "sky")[(i * 3 + j * 5) % 4])
    pool = disc(-.6, -1.0, 2.75, 14, 1.15, .82)
    flat(fl, fl_)
    flat(fl, [(disc(-.6, -1.0, 3.0, 14, 1.14, .84), "white"), ], .034)
    flat(fl, [(pool, "teal")], .046)
    flat(fl, [(disc(-.5, -1.1, 2.0, 12, 1.15, .8), "teal_l"), (disc(.7, -1.6, .55, 9, 1.4, .8), "sky")], .058)
    for i, (x, z) in enumerate(((-2.3, -.5), (-1.6, -.2), (-.9, -.2), (-.2, -.5), (.5, -.9), (1.3, -1.0), (2.2, -.6), (3.1, .1), (3.9, .9), (4.7, 1.3), (5.4, 1.4))):   # single file
        for e in (-1, 1):
            flat(fl, [([(x + a * .7 + .1 * e, z + d * .7 + .14 * e) for a, d in ((-.13, -.04), (.1, -.1), (.02, 0), (.1, .1), (-.13, .04))], "blue_d")], .07)
    # low wall with a glass top on the visitors' side, painted waves; gate in the west and a breach in the east
    def rail(p, q, glass=True):
        w = Wall(r, p, q)
        w.box(0, .42, w.L, .84, .3, "white", 0)
        w.box(0, .9, w.L + .06, .12, .42, "blue_d", 0)
        n = max(1, round(w.L / .9))
        w.many([([(-w.L / 2 + w.L * (i + u) / n, .2 + v) for u, v in ((.05, 0), (.95, 0), (.75, .34), (.5, .2), (.25, .4))], "teal") for i in range(n)], .164)
        if glass:
            for i in range(n + 1):
                a = -w.L / 2 + w.L * i / n
                w.box(a, 1.22, .06, .56, .06, "steel", 0)
            w.box(0, 1.5, w.L, .06, .08, "steel", 0)
        m_ = tuple(w.c)
        col(r, "Wall", (w.L, 1.5 if glass else .95, .4), (m_[0], .75 if glass else .48, m_[2]), w.yaw)
    rail((-X, -Z), (-.4, -Z), False)
    rail((1.6, -Z), (X, -Z), False)
    rail((-X, Z), (-X, 1.0), True)
    rail((-X, -1.2), (-X, -Z), True)
    rail((X, Z), (-X, Z), True)
    rail((X, -Z), (X, -.2), True)
    rail((X, 2.4), (X, Z), True)
    for z in (1.1, -1.3):
        b(r, (.5, 2.0, .3), (-X, 1.0, z), "blue_d", 0)
    b(r, (.4, .5, 2.9), (-X, 2.2, -.1), "blue_d", 0)
    w = Wall(r, (-X - .2, 1.35), (-X - .2, -1.55))
    w.text("PENGUINS", 0, 2.09, .16, "white", .014, .25, 1.45)
    for x in (-.5, 1.7):
        b(r, (.34, 1.3, .5), (x, .66, -Z), "blue_d", 0)
        hold(ball(r, (x, 1.42, -Z), .2, "white", 7))
    # iceberg of concrete with the slide
    def crag(x, z, R, h, seed, y=0.0, n=8, k="white ice sky"):
        gg = random.Random(seed)
        rr = [[(x + math.cos(2 * math.pi * i / n) * R * q * gg.uniform(.84, 1.12), y + t * h, z + math.sin(2 * math.pi * i / n) * R * q * gg.uniform(.84, 1.12)) for i in range(n)] for t, q in ((0, 1), (.45, .84), (.96, .56))]
        return stack(r, rr, k, lambda a, i: (0 if a >= 2 else gg.choice((0, 1, 1, 2))))
    crag(3.6, 2.9, 1.55, 2.5, 1)
    crag(2.1, 3.3, 1.0, 1.5, 2)
    crag(4.75, 1.9 + 1.5, .8, 1.5, 3)
    crag(.7, 3.6, .7, .8, 4)
    col(r, "Crag", (3.2, 2.4, 1.9), (3.6, 1.2, 3.15))
    col(r, "Crag", (1.8, 1.4, 1.3), (1.3, .7, 3.45))
    pts = [(2.75, 2.42, 2.35), (1.95, 2.0, 1.75), (1.45, 1.3, 1.1), (1.05, .62, .55), (.6, .3, .1)]
    for a, d in zip(pts, pts[1:]):
        A, D = Vector(a), Vector(d)
        t = (D - A)
        sd = Vector((t.z, 0, -t.x)).normalized() * .42
        F = [([tuple(A - sd), tuple(A + sd), tuple(D + sd), tuple(D - sd)], "banana", (0, 1, 0)), ([tuple(p - Vector((0, .1, 0))) for p in (A - sd, A + sd, D + sd, D - sd)], "red", (0, -1, 0))]
        for q in (-1, 1):
            e0, e1 = A + sd * q, D + sd * q
            F += [([tuple(e0 - Vector((0, .1, 0))), tuple(e1 - Vector((0, .1, 0))), tuple(e1 + Vector((0, .2, 0))), tuple(e0 + Vector((0, .2, 0)))], "red", tuple(sd * q)),
                  ([tuple(e0 * 1), tuple(e1 * 1), tuple(e1 + Vector((0, .2, 0))), tuple(e0 + Vector((0, .2, 0)))], "red", tuple(-sd * q))]
        hold(skin(r, F))
    for a in pts[1:4]:
        s(r, (a[0], .03, a[2]), (a[0], a[1] - .08, a[2]), .12, "steel")
    col(r, "Slide", (.95, 1.8, 2.0), (1.6, .9, 1.35), -38)
    # keeper's things: bucket of herring, stool, the sign with the feeding time
    c(r, .24, .4, (-4.4, .24, 2.6), "steel", 9, r2=.3)
    for i in range(4):
        hold(fish(r, (-4.4 + .1 * (i - 1.5), .5, 2.6 + .05 * (i % 2)), .46, "fish fish_d", rot=(20 * (i - 1.5), 30 * i, 70)))
    stool(r, -4.4, 3.4, .5, "red", "steel")
    s(r, (-2.6, .02, 3.55), (-2.6, 1.5, 3.55), .08, "steel")
    q = Wall(r, (-3.4, 3.5), (-1.8, 3.5))
    q.box(0, 1.55, 1.6, .74, .06, "blue_d", .0)
    q.text("FEEDING", 0, 1.64, .13, "white", .044, .25)
    q.text("AT 3", 0, 1.3, .17, "banana", .044, .25)
    hold(ball(r, (-2.9, .34, -1.9), .3, "red", 8, lambda k, i: 0))
    NOTES["Town_PenguinYard"] = "Open yard without a roof. Entrances: west z -0.1 (2.0 m, gate), south x 0.6 (1.9 m), breach in the east z 1.1 (2.6 m). Pool is painted, no step. The iceberg with the slide fills the north east."


# ================================================================ the aquarium

@house("Town_Aquarium", (34.8, 11, 30.8), 22000, centre=False, swap=dict(concrete_l="white", steel_d="steel", wood_l="wood", red_d="red", cream="white", pink_d="pink", coral_d="red", iron="black", banana_d="brass"))
def aquarium(r):
    """The octopus on the roof was built to be seen from the sea. When the lights went out in the city, the jellyfish did not notice.
    Middle of the model = middle of HarborPlan.Aquarium (65, 67): the great tank is x -7..7, z 7..13, its pane stands at z 7."""
    top, fl = group(r, "Roof"), group(r, "Floor")
    G_ = {q: group(r, "Wall_" + q) for q in "SWNE"}
    jelly, tanks = group(r, "Light_Jelly"), group(r, "Light_Tanks")
    neon_ = sign_group(r)
    s0, s1 = pivot(r, "State_0"), pivot(r, "State_1")
    whale, tunnel = group(r, "Crown_Whale"), group(r, "Crown_Tunnel")
    g = random.Random(65)
    XH, ZH, RX, RZ, T, H = 16.0, 14.0, 8.4, 7.4, .4, 4.5
    n = 6

    def outline(e=0.0, k=1.0):
        """Round hall: straight in front of the doors and the tank, wide curves between. Starts at the south side, runs to the east."""
        out = []
        for cx, cz, a0 in ((XH - RX, -ZH + RZ, -90), (XH - RX, ZH - RZ, 0), (-XH + RX, ZH - RZ, 90), (-XH + RX, -ZH + RZ, 180)):
            for i in range(n + 1):
                t = math.radians(a0 + 90 * i / n)
                out.append(((cx + math.cos(t) * (RX + e)) * k, (cz + math.sin(t) * (RZ + e)) * k))
        return out
    O = outline()
    N = len(O)                                                                    # 28 corners
    ds, dw = 3.4, 2.8                                                              # doors: south x 0, west z 0

    # ---- floor: a maelstrom of tiles, its eye lies below the whale
    eye = Vector((0, -3.0))
    F, inner = [], outline(-T / 2)
    rings_ = [1, .84, .68, .53, .39, .26, .13]
    pt = lambda i, k: tuple(eye + (Vector(inner[i % N]) - eye) * k)
    KF = ("blue_d", "blue_d", "blue", "blue", "teal_d", "teal", "sky", "teal", "teal_d", "blue")
    for k, (u, v) in enumerate(zip(rings_, rings_[1:] + [0])):
        for i in range(N):
            c_ = KF[(i + int(k * 2.4)) % 10] if (i, k) not in ((N - 1, 0),) else "blue_d"
            F.append(([pt(i, u), pt(i + 1, u), pt(i + 1, v), pt(i, v)] if v else [pt(i, u), pt(i + 1, u), tuple(eye)], c_))
    flat(fl, F + [(rect(-ds / 2 - .3, ds / 2 + .3, -14.95, -13.8), "white"), (rect(-16.95, -15.8, -dw / 2 - .3, dw / 2 + .3), "white")])

    # ---- walls, segment by segment
    SHADES = ("blue_d", "blue", "teal_d", "teal", "teal_l", "ice")
    for i in range(N):
        p, q = O[i], O[(i + 1) % N]
        w0 = Wall(r, p, q)
        side = ("S" if w0.n.z < 0 else "N") if abs(w0.n.z) >= abs(w0.n.x) else ("W" if w0.n.x < 0 else "E")
        cam = side in "SW" or w0.n.x + w0.n.z < -.35
        if cam and side in "NE":
            side = "W" if side == "N" else "S"
        up, base = (G_[side], r) if side in "SW" else (None, G_[side])
        w = w0.on(base)
        L = w.L / 2
        door = ds if i == N - 1 else (dw if i == n * 3 + 2 else 0)
        hh, cut = H + .012 * (i % 2), 1.0 + .012 * (i % 2)
        w.solid(up, -L - .03, L + .03, hh, T, "white blue_d blue", [(-door / 2, door / 2, 0, 2.9)] if door else (), cut if up else None, tones=(0, 0, 2))
        f = Wall(base, p, q)
        f.c = w.c + w.n * (T / 2)
        fu = f.on(up) if up else f
        fu.c = f.c
        spans = _gaps(-L, L, [(-door / 2 - .3, door / 2 + .3)]) if door else [(-L, L)]
        m_ = max(1, round(2 * L / 1.1))
        ys = (.5, 1.0, 1.6, 2.2, 2.8, 3.4, 4.0)
        for j in range(6):                                                              # mosaic: the sea from its floor to the light
            y0, y1 = ys[j] + (.012 if j else 0), ys[j + 1]
            if j == 0:
                y1 = .97
            elif j == 1:
                y0 = 1.09
            polys = []
            for a0, a1 in (spans if j < 4 else [(-L, L)]):
                k_ = max(1, round((a1 - a0) / 1.1))
                for u in range(k_):
                    sh = max(0, min(5, j + g.choice((0, 0, 0, 1, -1))))
                    polys.append((rect(a0 + (a1 - a0) * u / k_, a0 + (a1 - a0) * (u + 1) / k_, y0, y1), SHADES[sh]))
            (f if j == 0 else fu).many(polys, .014)
        for a0, a1 in spans:
            f.box((a0 + a1) / 2, .24, a1 - a0 + .06, .46, .16, "white", .04)
        for a0, a1 in _gaps(-L, L, [(-door / 2, door / 2)]) if door else [(-L, L)]:
            col(r, "Wall_" + side, (a1 - a0, 3.4, T), w.at((a0 + a1) / 2, 1.7), w.yaw)
        if not door and i % 2 == 0 and i != n * 2 + 1:                                     # round windows, lit from inside
            c12 = lambda R: [(math.cos(2 * math.pi * k / 14) * R, 2.45 + math.sin(2 * math.pi * k / 14) * R) for k in range(14)]
            R_ = min(.95, L * .78)
            if up:
                fu.disc(0, 2.45, R_, .03, "black", 14)
                Wall(neon_, p, q).disc(0, 2.45, R_ - .04, T / 2 + .044, ("glow_jelly", "glow_teal")[i // 2 % 2], 14)
                fu.poly([(a, y) for a, y in fishy(-.05, 2.35, R_ * 1.25, 1 if i % 4 else -1, .5)], .058, "blue_d")
                fu.band(c12(R_), c12(R_ + .17), .0, .16, "white", True)
        elif not door and i % 2:                                                          # white fish swim round the house
            for q_, (a, y, S_) in enumerate(((-.35, 3.15, .9), (.4, 2.5, .62))):
                fu.poly(fishy(a, y, S_, 1, .5), .03, "white")
        if side in "NE":                                                                  # inside: small tanks let into the wall
            iw = Wall(base, q, p)
            iw.c = w.c - w.n * (T / 2)
            iw.quad(0, .35, 2 * L, .5, .014, "blue_d")
            iw.many([([(-L + 2 * L * (u + a) / 3, 3.75 + y) for a, y in ((0, 0), (.5, .26), (1, 0), (1, .5), (0, .5))], "teal_d") for u in range(3)], .014)
            if i not in (n * 2 + 1, n) and 2 * L > 1.6 and (side == "E" or i == n + 3):
                wd = 2 * L - .5
                iw.box(0, 2.0, wd + .2, 1.5, .14, "white", .03)
                Wall(tanks, tuple(Vector(iw.at(-L, 0)).xz), tuple(Vector(iw.at(L, 0)).xz)).quad(0, 2.0, wd, 1.3, .114, ("glow_teal", "glow_jelly")[i % 2])
                iw.poly([(-wd / 2, 1.35), (wd / 2, 1.35), (wd / 2, 1.55), (wd * .2, 1.7), (-wd * .1, 1.5), (-wd / 2, 1.62)], .126, "sand")
                for a, y, S_, k in ((-.3, 2.2, .6, "red"), (.35, 1.95, .42, "banana"), (.1, 2.42, .3, "blue_d")):
                    iw.poly(fishy(a * wd / 1.6, y, S_, -1 if i % 2 else 1, .6), .138, k)
                iw.poly([(-wd * .36, 1.5), (-wd * .3, 1.5), (-wd * .25, 2.0), (-wd * .32, 1.8), (-wd * .4, 2.15)], .15, "leaf_d")

    # ---- the roof: a low dome of teal and glass between white ribs
    yr = lambda k: 4.62 + 2.9 * (1 - k ** 2.1)                                         # k: 0 in the middle, 1 at the wall
    KS = [1.0, .86, .7, .52, .34, .16]
    ro = outline(.45)
    P = lambda i, k, o=0.0: (ro[i % N][0] * k, yr(k) + o, ro[i % N][1] * k)
    F = []
    for a in range(5):
        for i in range(N):
            u, v = KS[a], KS[a + 1]
            glass_ = i % 4 == 1 and 0 < a < 4
            k_ = ("ice" if a % 2 else "sky") if glass_ else ("teal", "teal_d", "teal", "teal_l", "teal_d")[(a + i // 2) % 5]
            F.append(([P(i, u), P(i + 1, u), P(i + 1, v), P(i, v)], k_, (0, 1, 0)))
    F.append(([P(i, KS[-1]) for i in range(N)], "white", (0, 1, 0)))
    dome = skin(top, F)
    hold(dome)
    for i in range(0, N, 2):
        for a in range(5):
            hold(s(top, P(i, KS[a], .03), P(i, KS[a + 1], .03), .17, "white", .16))
    e0, e1 = outline(.95), outline(.3)
    hold(stack(top, [[(x, 4.42, z) for x, z in e1], [(x, 4.5, z) for x, z in e0], [(x, 4.78, z) for x, z in e0], [(x, 4.8, z) for x, z in e1]], "white", None, (False, False)))
    for i in range(N):                                                                     # drops along the eaves
        a, d = Vector(e0[i]), Vector(e0[(i + 1) % N])
        m_ = max(1, round((d - a).length / 1.3))
        for u in range(m_):
            x, z = a.lerp(d, (u + .5) / m_)
            hold(ball(top, (x, 4.42, z), .15, ("coral", "white", "banana")[(i + u) % 3], 5))

    # ---- the octopus: her name is Oktavia
    OC = "coral red white"
    hold(rev(top, [(-.4, 2.3), (.45, 2.3), (1.0, 1.75), (1.7, 2.05), (2.5, 1.85), (3.1, 1.15), (3.4, 0)], (0, 7.5, 0), OC, 12, lambda k, i: 1 if (i * 5 + k * 7) % 9 == 0 else 0))
    for sg in (-1, 1):                                                                     # eyes to the south west
        d = Vector((-.707, 0, -.707)) + Vector((.707, 0, -.707)) * sg * .62
        d.normalize()
        q = Vector((0, 9.15, 0)) + d * 1.95
        hold(ball(top, tuple(q), .68, "white", 9))
        hold(ball(top, tuple(q + d * .42 + Vector((-.1, .14, -.1))), .38, "black", 7))
        hold(b(top, (1.1, .16, .46), tuple(q + Vector((0, .66, 0)) + d * .05), "red", 0, rot=(0, -math.degrees(math.atan2(d.z, d.x)) + 90, sg * 14)))

    def along(a, k, o):
        """Point on the dome: direction a, share k of the way to the eaves."""
        d = Vector((math.cos(a), math.sin(a)))
        best = 0
        for i in range(N):
            A, B = Vector(ro[i]), Vector(ro[(i + 1) % N])
            e = B - A
            den = d.x * e.y - d.y * e.x
            if abs(den) > 1e-9:
                t, u = (A.x * e.y - A.y * e.x) / den, (A.x * d.y - A.y * d.x) / den
                if t > 0 and -1e-6 <= u <= 1 + 1e-6:
                    best = max(best, t)
        return Vector((d.x * best * k, yr(min(k, 1.0)) + o - max(0, k - 1) * 14, d.y * best * k))
    for i in range(8):
        a0 = math.radians(22.5 + 45 * i)
        curl = 1 if i % 2 else -1
        reach = (1.06, .88, .98, .8)[i % 4]
        pts, rad = [], []
        m_ = 11
        for k in range(m_ + 1):
            t = k / m_
            R_ = .82 * (1 - t) ** .8 + .13
            aa = a0 + curl * (.34 * math.sin(t * 3.6) + (.5 * max(0, t - .72) / .28))
            kk = .1 + (reach - .1) * min(1, t * 1.12) - (.16 * max(0, t - .86) / .14)
            pts.append(tuple(along(aa, kk, R_ * .62)))
            rad.append(R_)
        hold(ttube(top, pts, rad, "coral", 6))
        for k in range(2, m_ - 1):                                                          # suckers and spots on top of the arm
            q, R_ = Vector(pts[k]), rad[k]
            hold(c(top, R_ * .4, .1, tuple(q + Vector((0, R_ * .86, 0))), "red" if k % 2 else "white", 6))

    # ---- entrances below scallop shells
    def shellgate(up, p, q, R, wd, h, name=None):
        w = Wall(up, p, q)
        nr = 9
        lo, hi = [], []
        for i in range(nr * 2 + 1):
            t = math.pi * i / (nr * 2)
            k = 1.0 if i % 2 else .93
            lo.append((-math.cos(t) * .5, h + .3 + math.sin(t) * .3))
            hi.append((-math.cos(t) * R * k, h + .35 + math.sin(t) * R * .82 * k))
        F = []
        for i in range(nr * 2):
            o = lambda j: 1.5 if j % 2 else 1.15
            for u, v, k_ in ((0, .45, "coral"), (.45, .8, "pink" if i % 4 < 2 else "coral"), (.8, 1.0, "white")):
                mixp = lambda j, t: (lo[j][0] + (hi[j][0] - lo[j][0]) * t, lo[j][1] + (hi[j][1] - lo[j][1]) * t)
                P4 = [w.at(*mixp(i, u), .5 + (o(i) - .5) * u), w.at(*mixp(i + 1, u), .5 + (o(i + 1) - .5) * u), w.at(*mixp(i + 1, v), .5 + (o(i + 1) - .5) * v), w.at(*mixp(i, v), .5 + (o(i) - .5) * v)]
                F.append((P4, k_, tuple(w.n)))
                F.append(([tuple(Vector(x) - w.n * .12) for x in P4], "coral", tuple(-w.n)))
            a, d = w.at(*hi[i], o(i)), w.at(*hi[i + 1], o(i + 1))
            F.append(([a, d, tuple(Vector(d) - w.n * .12), tuple(Vector(a) - w.n * .12)], "white", (0, 1, 0)))
        hold(skin(up, F))
        w.box(0, h + .22, wd + 1.5, .5, .9, "white", .3)
        for e in (-1, 1):
            hold(ball(up, w.at(e * (wd / 2 + .8), h + .5, .5), .42, "banana", 8))
        hold(ball(neon_, w.at(0, h + .85, 1.0), .42, "glow_white", 9))
        return w
    wS = shellgate(top, (-8, -ZH - T / 2), (8, -ZH - T / 2), 3.9, ds, 2.9)
    wW = shellgate(top, (-XH - T / 2, 7), (-XH - T / 2, -7), 2.7, dw, 2.9)
    for w, wd in ((wS, ds), (wW, dw)):
        for e in (-1, 1):
            for u, v, up in ((.02, .97, r), (1.06, 3.0, top)):
                P_ = [w.at(e * (wd / 2 + .22) + math.cos(2 * math.pi * i / 9) * .26, 0, .3 + math.sin(2 * math.pi * i / 9) * .26) for i in range(9)]
                stack(up, [[(x, u, z) for x, _, z in P_], [(x, v, z) for x, _, z in P_]], "coral", None, (True, True))
            q = w.at(e * (wd / 2 + .24), 1.5, .3)
            col(r, "Column", (.5, 3, .5), q)
    sg = Wall(top, (-8, -ZH - T / 2), (8, -ZH - T / 2))
    for e, word in ((-1, "AQUA"), (1, "RIUM")):                                                # the name stands on the eaves, the pearl between its halves
        for a in (-1.5, 0, 1.5):
            s(top, sg.at(e * 6.6 + a, 4.6, .3), sg.at(e * 6.6 + a, 6.5, .3), .1, "white")
        sg.box(e * 6.6, 5.0, 4.5, .12, .16, "white", .3)
        neon(Wall(neon_, (-8, -ZH - T / 2), (8, -ZH - T / 2)), word, e * 6.6, 5.1, .82, "glow_teal", .33, .2, 1.4)

    # ---- the great tank: x -7..7, z 7..13; its floor is level with the hall, so one can walk in once the pane is gone
    TX, T0, T1, TH = 7.0, 7.0, 13.0, 4.3
    for e in (-1, 1):
        b(r, (.34, TH, T1 - T0 + .1), (e * (TX + .02), TH / 2 + .02, (T0 + T1) / 2 + .1), "blue_d", 0)
        b(r, (.5, TH + .3, .5), (e * (TX + .06), TH / 2 + .16, T0), "white", 0)
        col(r, "Tank", (.4, 3.6, T1 - T0), (e * TX, 1.8, (T0 + T1) / 2))
    b(r, (2 * TX + .3, TH, .9), (0, TH / 2 + .02, T1 + .42), "blue_d", 0)
    col(r, "Tank", (2 * TX, 3.6, .8), (0, 1.8, T1 + .4))
    b(r, (2 * TX + .5, .32, .4), (0, TH + .16, T0), "white", 0)                                   # beam over the pane
    b(r, (2 * TX + .4, .14, .4), (0, TH + .08, T1 + .1), "white", 0)
    w = Wall(r, (-TX, T0 - .2), (TX, T0 - .2))
    w.text("THE GREAT BLUE", 0, TH + .05, .15, "blue_d", .014, .24, 1.6)
    flat(fl, [(rect(-6.86, 6.86, T0 - .1, T1), "sand")], .034)
    flat(fl, [(blot(x, z, R, i + 4, 9), "sand_d") for i, (x, z, R) in enumerate(((-3.6, 10.3, 1.0), (2.2, 9.0, .8), (4.6, 11.4, .9)))], .046)
    # reef along the back: stays in both looks; 4 m of sand in front of it stay free
    def rock(p, x, z, R, h, seed, key="blue_d teal_d violet"):
        gg = random.Random(seed)
        rr = [[(x + math.cos(2 * math.pi * i / 7) * R * q * gg.uniform(.8, 1.15), .03 + t * h, z + math.sin(2 * math.pi * i / 7) * R * .8 * q * gg.uniform(.8, 1.15)) for i in range(7)] for t, q in ((0, 1), (.5, .86), (1, .45))]
        return stack(p, rr, key, lambda a, i: 2 if a >= 2 else gg.choice((0, 0, 1)))
    for i, (x, R, h) in enumerate(((-6.0, .8, 1.5), (-4.7, .95, 2.3), (-3.2, .8, 1.2), (3.4, .85, 1.3), (4.9, 1.0, 2.6), (6.0, .8, 1.6))):
        rock(r, x, 12.25, R, h, i)
    def coral(p, x, y, z, S_, key, seed):
        gg = random.Random(seed)
        for k in range(5):
            a, L_ = gg.uniform(0, 6.28), S_ * gg.uniform(.6, 1.0)
            tip = (x + math.cos(a) * L_ * .45, y + L_, z + math.sin(a) * L_ * .3)
            hold(ttube(p, [(x, y, z), (x + math.cos(a) * L_ * .3, y + L_ * .5, z + math.sin(a) * L_ * .2), tip], [.09 * S_, .08 * S_, .1 * S_], key, 5))
    for x, y, z, S_, k in ((-5.4, 1.3, 11.8, 1.0, "coral"), (-3.4, .9, 11.6, .9, "pink"), (4.1, .9, 11.7, 1.1, "banana"), (5.7, 1.3, 11.8, .9, "coral"), (-6.3, .02, 10.7, .8, "pink"), (6.3, .02, 10.6, .9, "coral")):
        coral(r, x, y, z, S_, k, int(x * 10) + 200)
    # a drowned lighthouse and the chest of the last diver as decoration
    c(r, .5, 1.5, (0, .78, 12.3), "white", 9, r2=.36)
    c(r, .46, .32, (0, .9, 12.3), "red", 9, r2=.44)
    c(r, .3, .4, (0, 1.7, 12.3), "banana", 7)
    cone(r, (0, 1.88, 12.3), .46, .4, "red", 9)
    col(r, "Reef", (4.4, 2, 1.7), (-4.75, 1, 12.1))
    col(r, "Reef", (4.2, 2, 1.7), (4.85, 1, 12.1))
    col(r, "Reef", (1.0, 2, 1.0), (0, 1, 12.35))

    # State_0: the water, by its colours on the walls and the ground, and all that swims
    bk = Wall(s0, (-6.85, T1 - .03), (6.85, T1 - .03))
    LV = ((.03, .8, "blue"), (.8, 1.7, "teal_d"), (1.7, 2.6, "teal"), (2.6, 3.4, "sky"), (3.4, 3.95, "ice"))
    bk.many([(rect(-6.85, 6.85, y0, y1), k) for y0, y1, k in LV], .014)
    for e, w in ((-1, Wall(s0, (-6.85, T0 + .2), (-6.85, T1))), (1, Wall(s0, (6.85, T1), (6.85, T0 + .2)))):
        w = Wall(s0, (e * 6.85, T1), (e * 6.85, T0 + .22)) if e > 0 else Wall(s0, (-6.85, T0 + .22), (-6.85, T1))
        w.many([(rect(-w.L / 2, w.L / 2, y0, y1), k) for y0, y1, k in LV], .014)
    for a in (-4.8, -1.6, 2.1, 5.0):                                                             # light falls in
        bk.poly([(a, 3.95), (a + .7, 3.95), (a - .2, .8), (a - 1.5, .8)], .03, "sky")
        bk.poly([(a + .2, 3.95), (a + .5, 3.95), (a - .55, 1.5), (a - 1.0, 1.5)], .044, "ice")
    flat(s0, [(rect(-6.84, 6.84, T0 + .14, T1 - .04), "teal")], .06)
    net = []                                                                                       # its net on the ground
    gg = random.Random(9)
    grid = {(i, j): (-6.6 + i * 1.32 + gg.uniform(-.3, .3), 7.5 + j * 1.05 + gg.uniform(-.25, .25)) for i in range(11) for j in range(5)}
    for (i, j), a in grid.items():
        for d in ((i + 1, j), (i, j + 1)):
            if d in grid:
                A, D = Vector(a), Vector(grid[d])
                nn = (D - A).normalized().orthogonal() * .05
                net.append(([tuple(A - nn), tuple(D - nn), tuple(D + nn), tuple(A + nn)], "teal_l"))
    for q_, part in enumerate((net[::2], net[1::2])):
        flat(s0, part, .072 + .012 * q_)
    for e, z0, z1 in ((0, T0 + .12, T0 + .3), (0, T1 - .32, T1 - .05)):                            # water line
        hold(skin(s0, [([(-6.84, 3.96, z0), (6.84, 3.96, z0), (6.84, 3.96, z1), (-6.84, 3.96, z1)], "ice", (0, 1, 0))]))
    for e in (-1, 1):
        hold(skin(s0, [([(e * 6.84, 3.96, T0 + .3), (e * 6.6, 3.96, T0 + .3), (e * 6.6, 3.96, T1 - .32), (e * 6.84, 3.96, T1 - .32)], "ice", (0, 1, 0))]))
    swim = lambda x, y, z, L, k, yaw, **kw: hold(fish(s0, (x, y, z), L, k, yaw, **kw))
    swim(-2.2, 2.7, 9.4, 3.8, "ice sky", 16, h=.24, w=.26)                                          # the shark nobody fed
    for q, yy in ((-1, 2.6), (1, 2.6)):
        hold(skin(s0, [([(-2.5, yy, 9.45 + q * .2), (-1.7, yy - .06, 9.3 + q * .28), (-1.8, yy - .2, 9.3 + q * 1.1)], "ice", (0, 1, 0))]))
    hold(skin(s0, [([(-2.4 + .012 * q, 3.05, 9.43), (-1.4 + .012 * q, 3.05, 9.15), (-1.45 + .012 * q, 3.72, 9.16)], "ice", (q * .3, 0, q)) for q in (-1, 1)]))
    ray = [(-.0, 0, -.75), (.5, .02, -.5), (1.35, .26, .1), (.45, .02, .5), (0, .06, .7), (-.45, .02, .5), (-1.35, .26, .1), (-.5, .02, -.5)]      # manta
    q = bev.grp("ray", s0, (3.4, 2.3, 9.2), rot=(0, 205, 10))
    hold(skin(q, [([(0, .2, 0), ray[i], ray[(i + 1) % 8]], "violet" if i % 2 else "violet_d", (0, 1, 0)) for i in range(8)] + [([(0, -.08, 0), ray[i], ray[(i + 1) % 8]], "white", (0, -1, 0)) for i in range(8)]))
    hold(s(q, (0, .06, .65), (0, .1, 1.9), .05, "blue_d"))
    for i in range(16):                                                                              # the shoal
        t = i * .52
        swim(.6 + math.cos(t) * (1.0 + .2 * (i % 3)), 1.2 + .1 * i, 10.2 + math.sin(t) * (.8 + .15 * (i % 2)), .7, "banana banana" if i % 4 else "coral coral", -math.degrees(t) + 90, h=.5, w=.34)
    for x, y, z, L, k, yw in ((-5.4, 1.2, 8.6, .8, "red banana", 30), (-4.4, 3.1, 10.8, .7, "pink violet", 200), (5.6, 3.2, 10.6, .9, "banana blue_d", 160), (5.0, 1.0, 8.2, .6, "red white", 10), (-.8, .9, 8.0, .7, "white pink", 190)):
        swim(x, y, z, L * 1.3, k, yw, h=.6, w=.36)
    for i, (x, z, h_) in enumerate(((-6.4, 9.2, 2.6), (-6.1, 9.9, 3.2), (-1.9, 12.2, 3.0), (-1.4, 12.5, 2.4), (1.6, 12.4, 3.3), (2.1, 12.2, 2.5), (6.4, 9.0, 3.0), (6.2, 8.2, 2.1))):  # kelp
        pts = [(x + .16 * math.sin(k * 1.4 + i), .03 + h_ * k / 5, z + .1 * math.cos(k * 1.1 + i)) for k in range(6)]
        hold(ttube(s0, pts, [.05, .15, .1, .17, .1, .02], "leaf_d" if i % 2 else "leaf", 4))
    for i in range(14):
        hold(ball(s0, (g.uniform(-6, 6), g.uniform(.8, 3.8), g.uniform(7.7, 11)), g.uniform(.05, .11), "white", 5))
    # the pane: its edge, its light. One looks through it, there is no face in between
    pane = pivot(s0, "Anim_Glass", (0, 2.17, T0))
    pw = Wall(pane, (-6.8, 0), (6.8, 0))
    for y in (-2.1, 2.1):
        pw.box(0, y, 13.5, .1, .1, "ice", 0)
    for a in (-6.7, -2.25, 2.25, 6.7):
        pw.box(a, 0, .1, 4.2, .1, "ice", .004)
    pw.many([([(a, -2.0 + u), (a + wd, -2.0 + u), (a + wd + 1.7 * q, -2.0 + u + 2.3 * q), (a + 1.7 * q, -2.0 + u + 2.3 * q)], "white") for a, wd, u, q in ((-6.2, .3, .9, 1.2), (-5.6, .12, .7, 1.2), (-1.7, .34, .5, 1.3), (-1.1, .12, .7, .9), (2.7, .26, 1.0, 1.1), (3.2, .12, .6, 1.2))], .02)
    hold(pane)
    col(r, "Glass", (13.8, 3.8, .3), (0, 1.9, T0))

    # State_1: teeth of glass in the frame, a wet floor, what was left lying
    hw = Wall(s1, (-6.85, T0), (6.85, T0))
    gg = random.Random(31)
    for y0, sgn in ((4.28, -1),):
        a = -6.8
        while a < 6.6:
            wd = gg.uniform(.3, .8)
            hold(hw.plate([(a, y0), (min(6.8, a + wd), y0), (a + wd * gg.uniform(.2, .8), y0 - gg.uniform(.25, 1.0))], -.03, .03, "ice" if gg.random() < .6 else "sky"))
            a += wd
    for e in (-1, 1):
        y = .3
        while y < 4.0:
            h_ = gg.uniform(.4, .8)
            hold(hw.plate([(e * 6.84, y), (e * 6.84, min(4.2, y + h_)), (e * (6.84 - gg.uniform(.2, .75)), y + h_ * .5)], -.03, .03, "sky" if gg.random() < .5 else "ice"))
            y += h_
    for i in range(16):
        x, z, R_ = gg.uniform(-6, 6), gg.uniform(3.2, 7.6), gg.uniform(.12, .3)
        a = gg.uniform(0, 6.28)
        flat(s1, [([(x + math.cos(a + t) * R_ * q, z + math.sin(a + t) * R_ * q) for t, q in ((0, 1), (2, .8), (4.1, 1.1))], ("ice", "white", "sky")[i % 3])], .094)
    for i, (x, z, R_) in enumerate(((-3.0, 4.6, 1.7), (2.6, 5.2, 1.5), (-.2, 2.6, 1.0), (-4.2, 9.2, 1.0), (3.3, 9.8, 1.2), (5.4, 3.0, .8), (-7.6, 1.6, .9))):
        flat(s1, [(blot(x, z, R_, i + 50, 11), "teal_l")], .058)
        flat(s1, [(blot(x + .1, z + .1, R_ * .6, i + 70, 9), "sky")], .07)
    for i, (x, z, k) in enumerate(((-1.6, 8.4, "coral"), (4.8, 8.6, "red"), (-5.2, 5.6, "banana"), (1.2, 5.9, "coral"))):     # starfish
        flat(s1, [([(x + math.sin(math.pi * q / 5 + i) * (.3 if q % 2 == 0 else .12), z + math.cos(math.pi * q / 5 + i) * (.3 if q % 2 == 0 else .12)) for q in range(10)], k)], .106)
    for i, (x, z, a) in enumerate(((-6.2, 9.6, 20), (6.1, 8.7, 160), (1.9, 11.4, 80))):              # kelp has fallen over
        d = Vector((math.cos(math.radians(a)), 0, math.sin(math.radians(a))))
        hold(ttube(s1, [tuple(Vector((x, .1, z)) + d * .42 * k + Vector((0, 0, .1 * math.sin(k * 2)))) for k in range(5)], [.05, .13, .08, .13, .02], "leaf_d", 4))

    # ---- jellyfish in three columns of dark water
    def bell(x, y, z, R, key, seed):
        hold(rev(jelly, [(0, R * .8), (R * .28, R), (R * .72, R * .74), (R * .98, 0)], (x, y, z), key, 9))
        for k in range(5):
            t = k * 1.257 + seed
            pts = [(x + math.cos(t) * R * .55 + .07 * math.sin(q * 1.9 + k + seed), y + .02 - R * .62 * q, z + math.sin(t) * R * .55) for q in range(4)]
            hold(ttube(jelly, pts, [.045, .04, .03, .01], key, 3))
    for i, (x, z) in enumerate(((-10.0, 10.3), (-13.4, 6.6), (-9.8, 5.6))):
        R = 1.0
        c(r, R + .16, .62, (x, .33, z), "white", 14)
        c(r, R + .02, .12, (x, .66, z), "blue_d", 14)
        half = [(x + math.cos(math.radians(-50 + 190 * k / 9)) * R, z + math.sin(math.radians(-50 + 190 * k / 9)) * R) for k in range(10)]       # its far half is dark
        hold(skin(r, [([(a[0], .66, a[1]), (d[0], .66, d[1]), (d[0], 3.6, d[1]), (a[0], 3.6, a[1])], "blue_d" if k % 3 else "violet_d", (x - a[0], 0, z - a[1])) for k, (a, d) in enumerate(zip(half, half[1:]))]
                  + [([(a[0], .5, a[1]), (d[0], .5, d[1]), (d[0], 3.6, d[1]), (a[0], 3.6, a[1])], "blue_d", (a[0] - x, 0, a[1] - z)) for a, d in zip(half, half[1:])]))
        for k in range(4):
            t = math.radians(160 + 40 * k)
            s(r, (x + math.cos(t) * R, .6, z + math.sin(t) * R), (x + math.cos(t) * R, 3.62, z + math.sin(t) * R), .045, "ice")
        hold(rev(r, [(0, R + .12), (.2, R + .12), (.2, R - .22), (0, R - .22)], (x, 3.58, z), "white", 14, closed=True))
        col(r, "Jelly", (2.1, 3.6, 2.1), (x, 1.8, z))
        ks = (("glow_jelly", "glow_pink", "glow_jelly"), ("glow_violet", "glow_jelly", "glow_pink"), ("glow_pink", "glow_teal", "glow_violet"))[i]
        bell(x - .2, 2.85, z + .1, .42, ks[0], i)
        bell(x + .34, 1.95, z + .1, .3, ks[1], i + 2)
        bell(x - .3, 1.5, z - .3, .25, ks[2], i + 4)

    # ---- glass tunnel along the east side: hoops, water and fish on its far half; 2.3 m wide, 10 m long
    CX, TR, ZA, ZB = 11.0, 1.35, -5.6, 4.2
    ah = lambda t, R=TR: (CX + math.cos(t) * R, 1.35 + math.sin(t) * R)
    for k in range(8):
        z = ZA + (ZB - ZA) * k / 7
        pts = [(CX - TR, .05, z)] + [(*ah(math.pi - math.pi * q / 8), z) for q in range(9)] + [(CX + TR, .05, z)]
        for a, d in zip(pts, pts[1:]):
            hold(s(tunnel if a[1] > 1.3 or d[1] > 1.3 else r, a, d, .13, "white", .17))
    for t in (.62, 2.35, 1.571):
        x, y = ah(t)
        hold(s(tunnel, (x, y, ZA), (x, y, ZB), .07, "white"))
    F = []
    for k in range(7):
        z0, z1 = ZA + (ZB - ZA) * k / 7 + .07, ZA + (ZB - ZA) * (k + 1) / 7 - .07
        for q, kk in enumerate(("teal", "sky")):
            t0, t1 = .0 + q * .45, .45 + q * .45
            (x0, y0), (x1, y1) = ah(t0), ah(t1)
            F += [([(x0, y0, z0), (x0, y0, z1), (x1, y1, z1), (x1, y1, z0)], kk, (-1, -.4, 0)), ([(x0 + .02, y0, z0), (x0 + .02, y0, z1), (x1 + .02, y1 + .02, z1), (x1 + .02, y1 + .02, z0)], kk, (1, .4, 0))]
        F += [([(CX + TR, .05, z0), (CX + TR, .05, z1), (CX + TR, 1.34, z1), (CX + TR, 1.34, z0)], "teal_d", (-1, 0, 0))]
    hold(skin(tunnel, F))
    ew = Wall(r, (CX + TR - .01, ZB), (CX + TR - .01, ZA))
    for i in range(9):
        ew.poly(fishy(-4.2 + i * 1.05, .55 + .25 * (i % 3), .55 + .16 * (i % 2), 1 if i % 4 else -1, .55), .014, ("banana", "coral", "white", "pink")[i % 4])
    for e in (-1, 1):
        b(r, (.24, .34, ZB - ZA + .2), (CX + e * (TR + .06), .18, (ZA + ZB) / 2), "blue_d", 0)
        col(r, "Tunnel", (.24, 2.4, ZB - ZA + .2), (CX + e * (TR + .06), 1.2, (ZA + ZB) / 2))
    flat(fl, [(rect(CX - TR + .1, CX + TR - .1, ZA, ZB), "sky")], .034)
    flat(fl, [(blot(CX + dx, z, .42, k + 20, 7), "teal_l") for k, (dx, z) in enumerate(((-.4, -4.6), (.5, -3.2), (-.3, -1.7), (.4, -.2), (-.5, 1.2), (.3, 2.8)))], .046)
    # the pool behind the tunnel, open at the top
    pool = [(CX + TR + .3, ZA), (15.3, ZA), (15.62, -2.5), (15.62, 2.5), (15.3, ZB), (CX + TR + .3, ZB)]
    skin(r, [([(x, 1.0, z) for x, z in pool], "teal", (0, 1, 0))])
    for a, d in ((pool[0], pool[1]), (pool[4], pool[5])):
        w = Wall(r, a, d)
        w.box(0, .58, w.L, 1.14, .24, "white", 0)
        w.quad(0, .6, w.L - .4, .5, .134, "teal")
        w.poly(fishy(0, .6, 1.3, 1, .4), .146, "white")
    skin(r, [([(x + dx, 1.012, z + dz) for dx, dz in ((-.5, 0), (0, .07), (.5, 0), (0, -.07))], "ice", (0, 1, 0)) for x, z in ((13.6, -4), (14.4, -2.2), (13.5, -.6), (14.5, 1.0), (13.7, 2.8))])
    for x, z, k in ((13.7, -3.0, "coral"), (14.6, .1, "leaf"), (13.6, 1.8, "leaf")):                  # a turtle, two lily pads
        hold(rev(r, [(0, .42), (.1, .4), (.24, 0)], (x, 1.0, z), k, 8))
    hold(skin(r, [([(13.7 + a, 1.05, -3.0 + d) for a, d in q], "leaf", (0, 1, 0)) for q in ([(-.3, -.3), (-.6, -.5), (-.4, -.1)], [(.3, -.3), (.6, -.5), (.4, -.1)], [(-.12, .36), (.12, .36), (0, .7)])]))
    col(r, "Pool", (3.2, 1.2, ZB - ZA), (14.1, .6, (ZA + ZB) / 2))

    # ---- touch pool in the north east, info stands
    x, z = 11.2, 8.6
    rev(r, [(0, 1.5), (.62, 1.5), (.74, 1.62), (.74, 1.3), (.56, 1.24)], (x, .02, z), "blue_d white teal_d", 14, lambda k, i: 1 if k in (1, 2) else (2 if i % 2 else 0))
    skin(r, [([(a, .62, d) for a, d in disc(x, z, 1.29, 14)], "sky", (0, 1, 0))])
    for i in range(6):
        t = i * 1.05
        cx, cz = x + math.cos(t) * .75, z + math.sin(t) * .75
        hold(skin(r, [([(cx + math.sin(math.pi * q / 5 + i) * (.26 if q % 2 == 0 else .1), .635, cz + math.cos(math.pi * q / 5 + i) * (.26 if q % 2 == 0 else .1)) for q in range(10)], ("coral", "banana", "pink")[i % 3], (0, 1, 0))]))
    hold(rev(r, [(0, .3), (.14, .3), (.3, .16)], (x, .5, z), "teal_d", 7))
    col(r, "Touch", (2.7, .9, 2.7), (x, .45, z))

    # ---- the whale: seventeen metres of bone below the dome, on two posts
    WY = 3.5
    ZW = -3.2
    spine = lambda t: Vector((-6.2 + 13.4 * t, WY + .9 + .5 * math.sin(t * 3.0) - .8 * t * t, ZW + .55 * math.sin(t * 4.2)))
    hold(ttube(whale, [tuple(spine(k / 12)) for k in range(13)], [.2] * 8 + [.17, .14, .11, .09, .06], "bone", 6))
    for k in range(17):
        t = .03 + .055 * k
        q = spine(t)
        S_ = (1 - t * .7)
        hold(b(whale, (.2, .56 * S_, .46 * S_), tuple(q + Vector((0, .1, 0))), "bone", 0))
        hold(b(whale, (.1, .42 * S_, .09), tuple(q + Vector((0, .42 * S_, 0))), "bone", 0))
    for k in range(9):
        t = .06 + .058 * k
        q, S_ = spine(t), 1.0 - abs(k - 3) * .085
        for e in (-1, 1):
            hold(ttube(whale, [tuple(q + Vector((.0, .0, e * .1))), tuple(q + Vector((.1, -.25, e * .95 * S_))), tuple(q + Vector((.24, -1.05 * S_, e * 1.15 * S_))), tuple(q + Vector((.34, -1.8 * S_, e * .7 * S_)))], [.09, .09, .075, .03], "bone", 4))
    h0 = spine(0)                                                                                    # skull and jaws
    J = lambda x, y, z: tuple(h0 + Vector((x, y, z)))
    hold(hexbox(whale, [J(.3, -.45, -.62), J(-.9, -.4, -.8), J(-3.6, -.35, -.1), J(-3.6, -.35, .1), J(-.9, -.4, .8), J(.3, -.45, .62)], [J(.2, .5, -.42), J(-.7, .55, -.5), J(-3.5, -.12, -.06), J(-3.5, -.12, .06), J(-.7, .55, .5), J(.2, .5, .42)], "bone"))
    for e in (-1, 1):
        hold(ttube(whale, [J(.1, -.6, e * .7), J(-1.0, -1.05, e * 1.12), J(-2.4, -1.05, e * .8), J(-3.5, -.72, e * .1)], [.12, .15, .12, .07], "bone", 5))
        hold(ball(whale, J(-.55, .08, e * .74), .2, "black", 7))
        q = spine(.12)                                                                               # flippers
        hold(ttube(whale, [tuple(q + Vector((.1, -.9, e * 1.1))), tuple(q + Vector((.7, -1.3, e * 1.9))), tuple(q + Vector((1.6, -1.5, e * 2.6)))], [.14, .12, .05], "bone", 5))
        for k in range(3):
            hold(s(whale, tuple(q + Vector((.7, -1.3, e * 1.9))), tuple(q + Vector((1.5 + .16 * k, -1.52, e * (2.75 - .32 * k)))), .07, "bone"))
        q = spine(1.0)
        hold(ttube(whale, [tuple(q), tuple(q + Vector((.45, .05, e * .6))), tuple(q + Vector((1.0, .1, e * 1.25)))], [.09, .12, .02], "bone", 5))
    for t in (.1, .62):
        q = spine(t)
        s(r, (q.x, .02, q.z), (q.x, q.y - .1, q.z), .11, "steel")
        c(r, .45, .1, (q.x, .07, q.z), "white", 10)
        col(r, "Post", (.35, 3, .35), (q.x, 1.5, q.z))
    for t, e in ((.02, -1), (.3, 1), (.8, -1)):                                                          # cords to the dome go with it
        q = spine(t)
        hold(s(top, (q.x, q.y + .3, q.z), (q.x * .96, 6.6, q.z), .03, "steel"))
    # round bench below, with a plate
    bx_, bz = 1.6, -4.0
    hold(rev(r, [(.0, 1.45), (.44, 1.45), (.44, .85), (0, .85)], (bx_, .02, bz), "white coral", 14, lambda k, i: 1 if k == 1 else 0, closed=True))
    hexbox(r, [(bx_ + a, .02, bz + d) for a, d in rect(-.4, .4, -.4, .4)], [(bx_ + a, 1.0 + (.16 if d > 0 else 0), bz + d) for a, d in rect(-.36, .36, -.36, .36)], "blue_d blue_d brass")
    q = Wall(r, (bx_ - .4, bz - .41), (bx_ + .4, bz - .41))
    q.text("BERTA", 0, .58, .1, "white", .03, .24)
    col(r, "Bench", (2.5, .9, 2.5), (bx_, .45, bz))

    # ---- ticket office in a diver's helmet, west of the southern door
    x, z = -6.6, -9.6
    hold(rev(r, [(0, 1.2), (.9, 1.2), (.98, 1.32), (1.12, 1.32), (1.2, 1.06), (1.5, 1.2), (2.0, 1.2), (2.42, .92), (2.72, .4), (2.8, 0)], (x, .02, z), "brass banana red", 14, lambda k, i: 2 if k < 2 else (1 if (i + k) % 5 == 0 else 0)))
    for a, k_ in ((180, "glow_window"), (270, "glow_window"), (0, "")):
        t = math.radians(a)
        d = Vector((math.cos(t), 0, math.sin(t)))
        o = Vector((x, 1.78, z)) + d * 1.24
        nn = Vector((-d.z, 0, d.x))
        w = Wall(r, tuple((o - nn * .7).xz), tuple((o + nn * .7).xz))
        if w.n.dot(d) < 0:
            w = Wall(r, tuple((o + nn * .7).xz), tuple((o - nn * .7).xz))
        cc = lambda R: [(math.cos(2 * math.pi * i / 12) * R, 1.78 + math.sin(2 * math.pi * i / 12) * R) for i in range(12)]
        w.plate(cc(.5), -.3, .0, "brass")
        if k_:
            Wall(tanks, tuple(w.p0.xz), tuple(w.p1.xz)).disc(0, 1.78, .44, .014, k_, 12)
            for q in (-.15, .15):
                w.box(q, 1.78, .05, .84, .06, "brass", .03)
        w.band(cc(.44), cc(.6), -.02, .12, "banana", True)
        if a == 270:
            w.box(0, 1.02, 1.5, .08, .5, "wood", .15)
            w.box(0, .62, 1.3, .36, .3, "white", -.19)
            w.text("TICKETS", 0, .54, .1, "red", .124, .25)
    col(r, "Tickets", (2.5, 2.6, 2.5), (x, 1.3, z))

    # ---- souvenirs in the south east: plush octopuses, one of each colour is gone
    b(r, (2.6, .95, .75), (6.6, .5, -10.6), "coral coral white", 0)
    b(r, (2.8, .08, .95), (6.6, 1.0, -10.6), "white", 0)
    q = Wall(r, (5.3, -10.98), (7.9, -10.98))
    q.text("SOUVENIRS", 0, .44, .16, "white", .014, .24)
    b(r, (.44, .34, .36), (7.4, 1.2, -10.5), "blue_d", 0)
    c(r, .2, .34, (5.8, 1.2, -10.6), "ice", 9)
    for i in range(4):
        s(r, (5.8 + .05 * (i - 1.5), 1.15, -10.6), (5.8 + .16 * (i - 1.5), 1.6, -10.6 + .06 * (i % 2)), .035, ("red", "white", "banana", "pink")[i])
    col(r, "Counter", (2.8, 1.05, .95), (6.6, .52, -10.6))
    shelf(r, 13.35, -8.6, 3.2, 1.9, 90, "white", 3, (), 4, .6)
    col(r, "Shelf", (.6, 1.9, 3.2), (13.35, .95, -8.6))
    for j in range(3):
        for i in range(4):
            if (i, j) in ((2, 1), (0, 2)):
                continue
            y, zz = .19 + .8 * j * 1.0, -9.8 + .8 * i
            k_ = ("pink", "banana", "teal", "coral")[(i + j) % 4]
            hold(ball(r, (13.3, y + .27, zz), .2, k_, 7))
            for e in (-1, 0, 1):
                hold(b(r, (.26, .1, .1), (13.2, y + .06, zz + e * .15), k_, 0))
            for e in (-1, 1):
                hold(b(r, (.04, .07, .05), (13.11, y + .32, zz + e * .07), "black", 0))
    p = spot(r, 10.2, -8.6, 25)                                                                        # postcards: wish you were here
    c(p, .3, .06, (0, .05, 0), "steel", 8)
    c(p, .04, 1.8, (0, .9, 0), "steel", 6)
    for j in range(4):
        for e in range(4):
            t = e * 1.571
            hold(b(p, (.34, .26, .03), (math.sin(t) * .22, .6 + j * .34, -math.cos(t) * .22), ("sky", "coral", "banana", "teal")[(j + e) % 4], 0, rot=(0, -e * 90, 0)))
    col(r, "Cards", (.7, 1.9, .7), (10.2, .95, -8.6))
    for i, (dx, h_, k_) in enumerate(((-.5, 3.0, "coral"), (0, 3.4, "banana"), (.45, 2.8, "pink"))):       # fish balloons tied to the till
        s(r, (7.4, 1.35, -10.5), (7.4 + dx, h_ - .15, -10.3), .018, "white")
        hold(fish(r, (7.4 + dx, h_, -10.3), .95, k_ + " white", 30 + 40 * i, h=.6, w=.45))
    NOTES["Town_Aquarium"] = ("Middle = (65, 67) of the map. Doors: south x 0 (3.4 m), west z 0 (2.8 m). Great tank x -7..7, z 7..13, pane at z 7. State_0: water, fish, Anim_Glass (the pane: frame and reflections, pivot in its middle 2.17 m up); "
                              "State_1: teeth of glass, puddles. Collision of the pane is COL_Glass (13.8 x 3.8 x 0.3); without it the tank is walkable, level with the hall: x -6.7..6.7, z 7..11.2. Loot in the tank: (-2.5, 9.6), (2.2, 9.8), (0, 10.6). "
                              "Tunnel x 9.8..12.2, z -5.6..4.2. Crown_Whale and Crown_Tunnel stand over the player and should fade by themselves. Boxes: (13.0, 11.0, 0), (-13.6, -4.6, 270), (4.0, -12.4, 180), (8.9, 11.6, 0).")


# ================================================================ Boxtown: L0, L1 (floor at 4.0), Roof. Fronts to -z, the walk (BoxDeck) lies before the upper doors

class Box(Shell):
    """One storey of welded containers. Its walls are groups of their own below the storey, nothing of them is cut here: the game does it.
    self.r is a frame at the height of the floor, everything of the storey is built in it."""

    def __init__(self, L, f, x0, x1, H, key, frame, S=(), W=(), N=(), E=(), z0=-2.84, z1=2.84, rib=None):
        T = self.T = .2
        self.H, self.cut, y = H, 0, 4.0 * f
        self.r = bev.grp("set", L, (0, y, 0))
        self.x0, self.x1, self.z0, self.z1 = x0, x1, z0, z1
        self.xc, self.zc = (x0 + x1) / 2, (z0 + z1) / 2
        self.pv = {q: pivot(L, f"Wall_{q}_{f}") for q in "SWNE"}
        self.g = {q: bev.grp("set", p, (0, y, 0)) for q, p in self.pv.items()}
        self.w = {"S": Wall(self.g["S"], (x0, z0), (x1, z0)), "W": Wall(self.g["W"], (x0, z1), (x0, z0)), "N": Wall(self.g["N"], (x1, z1), (x0, z1)), "E": Wall(self.g["E"], (x1, z0), (x1, z1))}
        self.up = dict.fromkeys("SWNE")
        self.open = {"S": S, "W": W, "N": N, "E": E}
        for q, w in self.w.items():
            L_ = w.L / 2 + (T / 2 if q in "SN" else -T / 2)
            holes = [tuple(sorted((self.a(q, h[0]), self.a(q, h[1])))) + tuple(h[2:4]) for h in self.open[q]]
            w.solid(None, -L_, L_, H, T, key, holes, None, tones=(0, 1, 2))
            doors = [((h[0] + h[1]) / 2, h[1] - h[0]) for h in self.open[q] if h[2] < .1]
            ax, d, a0, a1 = {"S": ("z", z0, x0 - T / 2, x1 + T / 2), "N": ("z", z1, x0 - T / 2, x1 + T / 2), "W": ("x", x0, z0, z1), "E": ("x", x1, z0, z1)}[q]
            wallcol(self.r, ax, d, a0, a1, H, doors, T, "Wall_" + q)
            o = self.out(q)
            o.box(0, H - .11, 2 * L_ + (.1 if q in "SN" else -.02), .22, .1, frame, .012)
            for u, v in self.runs(q, .16):
                o.box((u + v) / 2, .13, v - u + (.08 if q in "SN" else -.02), .22, .09, frame, .01)
            for e in (-1, 1):
                if q in "SN":
                    o.box(e * (L_ - .07), H / 2, .22, H - .02, .24, frame, -.06)
            self.clad(q, .26, H - .24, .42, .2, rib or key.split()[0], .06)

    def out(self, q, up=True):
        w = self.w[q].on(self.g[q])
        w.c = self.w[q].c + self.w[q].n * (self.T / 2)
        return w

    def light(self, q, name="Light_Neon"):
        """Glowing part on a wall: it goes with the wall."""
        return bev.grp("set", pivot(self.pv[q], name), (0, self.r.location.z, 0))


def box_floor(L, polys):
    """Upper floor: slab 0.28 m, its upper side at exactly 4.0."""
    b(L, (11.96, .28, 5.96), (0, 3.845, -.01), "iron", 0)
    flat(L, polys, 4.0)
    col(L, "Floor", (11.96, .28, 5.96), (0, 3.86, -.01))


def box_roof(top, x0, x1, y, key, lip="iron", z0=-2.96, z1=2.96):
    b(top, (x1 - x0, .2, z1 - z0), ((x0 + x1) / 2, y + .1, (z0 + z1) / 2), lip, 0)
    flat(top, [(rect(x0 + .1, x1 - .1, z0 + .1, z1 - .1), key)], y + .212)


def guard(r, pts, y, key="white", post="iron", h=1.0, name="Rail", gap=1.4):
    """Railing with two bars and a kick board."""
    for a, d in zip(pts, pts[1:]):
        A, D = Vector((a[0], y, a[1])), Vector((d[0], y, d[1]))
        L = (D - A).length
        n = max(1, round(L / gap))
        for i in range(n + 1):
            q = A.lerp(D, i / n)
            s(r, tuple(q + Vector((0, -.05, 0))), tuple(q + Vector((0, h, 0))), .06, post)
        for hh, w in ((h, .09), (h * .55, .05)):
            s(r, tuple(A + Vector((0, hh, 0))), tuple(D + Vector((0, hh, 0))), w, key)
        s(r, tuple(A + Vector((0, .1, 0))), tuple(D + Vector((0, .1, 0))), .05, key, .16)
        col(r, name, (abs(a[0] - d[0]) + .1, h, abs(a[1] - d[1]) + .1), ((a[0] + d[0]) / 2, y + h / 2, (a[1] + d[1]) / 2))


def planter(r, x, y, z, L, D, seed, box="wood", k=("leaf_d", "leaf", "leaf_l"), fruit=("red", "banana"), h=.4):
    g = random.Random(seed)
    b(r, (L, .4, D), (x, y + .2, z), box, 0)
    b(r, (L - .12, .05, D - .12), (x, y + .4, z), "soil", 0)
    n = max(2, round(max(L, D) / .5))
    for i in range(n):
        t = (i + .5) / n - .5
        px, pz = x + (t * (L - .1) if L >= D else 0), z + (t * (D - .1) if D > L else 0)
        hold(bev.blob("p", (.42, g.uniform(.8, 1.3) * h, .42), (px, y + .42 + h * .4, pz), ms(" ".join(k)), r, seed=seed * 7 + i, subdiv=1, jit=.2))
        if fruit and i % 2 == 0:
            hold(ball(r, (px - .14, y + .5 + h * .5, pz - .14), .09, fruit[(i // 2) % len(fruit)], 5))


def box_house(r):
    return pivot(r, "L0"), pivot(r, "L1"), pivot(r, "Roof")


def sill0(L, x, w):
    flat(L, [(rect(x - w / 2, x + w / 2, -3.0, -2.72), "concrete")], .03)


BOX = dict(steel_d="iron", steel="iron", wood_l="wood", concrete_l="white", red_d="red", cream="white", teal_l="teal", rust_d="rust")


@house("Town_BoxA", (12, 8.6, 6), 8600, centre=False, swap=BOX)
def box_a(r):
    """The Okoro family. Nine people, two boxes, one hammock, and a list on the door saying whose turn it is."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "coral coral cream", "rust", S=[(-1.0, 1.0, 0, 2.5), (-4.8, -2.4, 1.1, 2.4), (2.4, 4.8, 1.1, 2.4)], W=[(-1.2, 1.2, 1.1, 2.4)])
    flat(L0, planks(-5.76, 5.76, -2.76, 2.76, 2, ("wood", "wood_d", "wood"), .55))
    sill0(L0, 0, 2.0)
    h.door("S", 0, "white", .16)
    for q, k in (("S", 1), ("S", 2), ("W", 0)):
        h.glass(q, k, "white", "glass", 1, 1)
    # kitchen in the east, one long table with nine different chairs in the west
    table(L0, -2.9, .1, 3.6, 1.0, "teal")
    for i, x in enumerate((-4.2, -3.3, -2.4, -1.5)):
        chair(L0, x, .95, 0, ("wood", "red", "white", "banana")[i], ("wood", "red", "white", "banana")[i])
        chair(L0, x, -.75, 180, ("banana", "teal", "wood", "coral")[i], ("banana", "teal", "wood", "coral")[i])
    for i, x in enumerate((-4.2, -3.3, -2.4, -1.5)):
        hold(c(L0, .15, .03, (x, .78, .25 if i % 2 else -.1), "white", 8))
    hold(c(L0, .24, .26, (-2.85, .9, .1), "red", 9))
    col(L0, "Table", (3.7, .8, 2.3), (-2.9, .4, .1))
    b(L0, (3.8, .86, .62), (3.7, .45, 2.4), "banana", 0)
    b(L0, (3.9, .07, .68), (3.7, .91, 2.38), "white", 0)
    n = h.inn("N")
    for i in range(5):
        n.quad(2.15 + .77 * i, 1.35, .72, .5, .014, "teal" if i % 2 else "white")
    n.box(3.7, 2.2, 3.4, .6, .34, "banana", .17)
    for x, k in ((2.6, "red"), (3.2, "iron")):
        c(L0, .17, .22, (x, 1.05, 2.36), k, 9)
    b(L0, (.75, 1.85, .7), (5.3, .95, 1.4), "white", 0)
    Wall(L0, (4.93, 1.75), (4.93, 1.05)).box(-.24, 1.1, .05, .5, .06, "iron", .02)
    col(L0, "Kitchen", (4.0, 1.0, .75), (3.7, .5, 2.4))
    col(L0, "Fridge", (.8, 1.9, .8), (5.3, .95, 1.4))
    sofa(L0, 4.0, -2.15, 180, 2.4, "blue", cushions=("banana", "coral"))
    col(L0, "Sofa", (2.4, .9, .85), (4.0, .45, -2.2))
    rug(L0, rect(1.6, 4.4, -1.4, .9), "red", "banana")
    picture(n, -2.9, 1.95, 1.5, .95, "sky", "white", [([(-.7, -.45), (.7, -.45), (.7, -.1), (-.7, -.1)], "leaf")] + [([(-.62 + i * .155 - .05, -.3), (-.62 + i * .155 + .05, -.3), (-.62 + i * .155, .02 + .05 * (i % 3))], ("red", "white", "banana")[i % 3]) for i in range(9)])
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Room")
    lamp(L0, lit0, -2.9, 2.3, .1, 3.76, "red")
    lamp(L0, lit0, 3.0, 2.5, .1, 3.76, "banana")
    # upstairs: three bunks and a crib; the east is an open terrace
    box_floor(L1, planks(-5.9, 2.9, -2.9, 2.9, 5, ("wood", "wood_d"), .55) + tiles(2.9, 5.9, -2.9, 2.9, 4, 8, lambda i, j: "white" if (i + j) % 2 else "teal"))
    u = Box(L1, 1, -5.84, 2.9, 2.7, "sky sky banana", "blue_d", S=[(-1.6, .2, 0, 2.2), (-4.9, -3.1, 1.0, 2.0)], W=[(-1.0, 1.0, 1.0, 2.0)], E=[(-.9, .9, 0, 2.2)])
    U = u.r
    u.door("S", 0, "white", .16)
    u.door("E", 0, "white", .16)
    u.glass("S", 1, "white", "glass", 1)
    u.glass("W", 0, "white", "glass", 1)
    for i, (x, k) in enumerate(((-5.1, "red"), (-3.5, "teal"), (-1.9, "banana"))):
        for y in (0, 1.15):
            hold(bed(U, x, 1.68, 0, k if y == 0 else "coral", "white", .95, 1.95, y, messy=(12 if (i + (y > 0)) % 2 else 0), h=.36))
        for ex in (-1, 1):
            s(U, (x + ex * .5, .02, .7), (x + ex * .5, 1.95, .7), .07, "white")
        for q in range(3):
            s(U, (x + .2, .5 + q * .35, .66), (x + .48, .5 + q * .35, .66), .05, "white")
        col(U, "Bunk", (1.1, 1.7, 2.1), (x, .85, 1.7))
    hold(b(U, (1.0, .1, .6), (1.9, .4, 2.3), "white", 0))                                       # the crib, with bars
    for i in range(6):
        for zz in (2.02, 2.58):
            hold(s(U, (1.43 + i * .188, .05, zz), (1.43 + i * .188, .95, zz), .04, "white"))
    for zz in (2.02, 2.58):
        hold(s(U, (1.4, .95, zz), (2.4, .95, zz), .06, "white"))
    hold(b(U, (.9, .1, .46), (1.9, .5, 2.3), "pink", 0))
    col(U, "Crib", (1.1, 1.0, .7), (1.9, .5, 2.3))
    b(U, (1.5, .9, .5), (-4.6, .45, -2.4), "coral", 0)
    for i in range(3):
        Wall(U, (-3.85, -2.15), (-5.35, -2.15)).box(0, .22 + .27 * i, .3, .05, .05, "white", .02)
    col(U, "Drawers", (1.5, .95, .55), (-4.6, .47, -2.42))
    rug(U, disc(-.7, -.6, 1.0, 12), "red", None)
    lamp(U, bev.grp("set", lit1, (0, 4, 0)), -1.4, 2.05, -.6, 2.78, "white")
    guard(L1, [(3.1, 2.86), (5.88, 2.86), (5.88, -2.86), (3.1, -2.86)], 4.0, "coral")
    planter(L1, 4.2, 4.0, 2.45, 2.4, .55, 3)
    planter(L1, 5.48, 4.0, -.3, .55, 2.2, 5, "teal")
    # hammock between the wall and a post
    s(L1, (4.95, 4.0, -2.4), (4.95, 5.7, -2.4), .1, "wood")
    H_ = [[(3.05 + 1.9 * i / 6, 5.3 - .62 * math.sin(math.pi * i / 6) + .1 * abs(j - 1), -2.4 + (j - 1) * .34 * math.sin(math.pi * (.12 + .76 * i / 6))) for j in range(3)] for i in range(7)]
    hold(cloth(L1, H_, "red banana", lambda i, j: i % 2, t=.03))
    # the roof: washing, a tank for rain, a dish that receives one channel
    box_roof(top, -5.96, 3.02, 6.7, "coral")
    for x in (-5.4, .6):
        s(top, (x, 6.9, -1.6), (x, 8.5, -1.6), .08, "wood")
        s(top, (x, 8.3, -2.1), (x, 8.3, -1.1), .06, "wood")
    clothes(top, (-5.4, 8.3, -2.05), (.6, 8.3, -2.05), 4, n=7, w=.95)
    clothes(top, (-5.4, 8.3, -1.15), (.6, 8.3, -1.15), 9, n=6, w=.95)
    c(top, .75, 1.3, (-4.7, 7.54, 1.6), "blue", 12)
    cone(top, (-4.7, 8.16, 1.6), .8, .37, "white", 12)
    planter(top, -1.5, 6.9, 2.1, 3.2, .7, 11, "teal", fruit=("red", "red"))
    hold(rev(top, [(0, .05), (.1, .4), (.24, .62)], (2.0, 7.6, 1.6), "white", 10, rot=(-40, 40, 0)))
    s(top, (2.0, 6.9, 1.6), (2.0, 7.65, 1.6), .08, "iron")
    NOTES["Town_BoxA"] = "Family. Doors: L0 south x 0 (2.0 m); L1 south x -0.7 (1.8 m), east to the terrace z 0 (1.8 m). No stair inside. Boxes: L0 (.9, 2.4, 0), (-5.1, 2.35, 0); L1 (.6, 2.4, 0), (3.7, 1.6, 90)."


@house("Town_BoxB", (12, 8.6, 6), 8600, centre=False, swap=BOX)
def box_b(r):
    """Mama Oyelaran's soup. The bowl on the roof can be seen from the ships. Order below, eat above, wash up yourself."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "red red cream", "wood_d", S=[(2.6, 4.6, 0, 2.5), (-5.0, 1.4, 1.15, 2.6)], W=[(-1.4, .4, 1.1, 2.4)], N=[(-4.4, -2.8, 0, 2.3)])
    flat(L0, tiles(-5.76, 5.76, -2.76, 2.76, 14, 7, lambda i, j: "white" if (i + j) % 2 else "red"))
    sill0(L0, 3.6, 2.0)
    flat(L0, [(rect(-4.4, -2.8, 2.72, 3.0), "concrete")], .03)
    h.door("S", 0, "banana", .16)
    h.door("N", 0, "wood_d", .14)
    h.glass("W", 0, "wood_d", "glass", 1)
    o = h.out("S")
    o.box(-1.8, 1.12, 6.7, .09, .62, "wood", .0)                                            # hatch: the counter runs through the wall
    for i in range(9):                                                                      # striped awning folded short below the walk
        o.quad(-4.86 + i * .765, 2.78, .765, .34, .08, "white" if i % 2 else "banana")
    for x in (-4.4, -2.2, 0):
        hold(rev(h.g["S"], [(0, .1), (.12, .19), (.13, .16)], (x, 1.17, -2.75), "white", 9))
    # stoves in a row, pots, the great kettle
    b(L0, (6.4, .84, .8), (-1.8, .44, -1.0), "iron steel iron", 0)
    for i, (x, R, hh, k) in enumerate(((-4.4, .34, .5, "steel"), (-3.4, .26, .3, "red"), (-2.3, .42, .62, "brass"), (-1.1, .27, .32, "teal"), (-.1, .32, .42, "steel"))):
        c(L0, R, hh, (x, .86 + hh / 2, -1.0), k, 10)
        c(L0, R * .86, .03, (x, .87 + hh, -1.0), ("banana", "coral", "banana", "leaf", "coral")[i], 10)
        if i % 2 == 0:
            hold(s(L0, (x + R * .3, .8 + hh, -1.0), (x + R * 1.1, 1.25 + hh, -.9), .04, "wood"))
    col(L0, "Stove", (6.4, 1.2, .85), (-1.8, .6, -1.0))
    n = h.inn("N")
    for y in (1.5, 2.1):
        n.box(1.2, y, 5.2, .06, .34, "wood", .17)
        bottles(L0, -1.2, 3.6, y + .03, 2.56, int(y * 10), ("red", "banana", "leaf", "white", "coral"), .27, (.16, .3))
    b(L0, (5.2, .86, .66), (1.2, .45, 2.36), "banana", 0)
    b(L0, (5.3, .06, .72), (1.2, .9, 2.34), "white", 0)
    for i in range(5):                                                                      # half cut greens on the board
        hold(b(L0, (.3, .09, .16), (-.7 + i * .8, .97, 2.3), ("leaf", "coral", "leaf_l", "red", "banana")[i], 0, rot_y=30 * i))
    col(L0, "Worktop", (5.3, 1.0, .75), (1.2, .5, 2.36))
    for i in range(3):
        hold(b(L0, (.7, .3, .5), (5.2, .17 + .31 * i, .9), ("wood", "teal", "wood")[i], 0, rot_y=8 * i - 8))
    col(L0, "Crates", (.9, 1.0, .7), (5.2, .5, .9))
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Room")
    for x in (-3.8, -.4, 3.4):
        lamp(L0, lit0, x, 2.5, .6, 3.76, "red")
    # dining room above, paper lanterns, low tables
    box_floor(L1, planks(-5.9, 5.9, -2.9, 2.9, 15, ("wood", "wood_d", "wood"), .5))
    u = Box(L1, 1, -4.4, 5.84, 2.6, "banana banana red", "red", S=[(-.9, .9, 0, 2.2), (-3.8, -1.8, .9, 2.0), (1.8, 4.9, .9, 2.0)], W=[(-.8, .8, 0, 2.1)])
    U = u.r
    u.door("S", 0, "red", .16)
    u.door("W", 0, "red", .16)
    u.glass("S", 1, "red", "glass", 1)
    u.glass("S", 2, "red", "glass", 2)
    for i, (x, z) in enumerate(((-2.8, 1.5), (-2.6, -1.6), (2.0, 1.5), (4.3, 1.4), (3.6, -1.5))):
        round_table(U, x, z, .56, "red" if i % 2 else "teal", .74, "wood_d")
        for q in range(3):
            a = q * 2.1 + i
            stool(U, x + math.cos(a) * .85, z + math.sin(a) * .8, .46, ("white", "teal", "red")[q], "wood_d")
        if i != 2:
            hold(rev(U, [(0, .1), (.13, .21), (.14, .17)], (x + .1, .745, z), "white", 9))
            hold(s(U, (x + .02, .87, z), (x + .32, .98, z + .1), .025, "wood"))
        col(U, "Table", (1.1, .8, 1.1), (x, .4, z))
    LU = bev.grp("set", lit1, (0, 4, 0))
    for i, (x, z) in enumerate(((-2.7, 0), (-.3, 1.4), (2.0, .1), (4.4, .1))):
        s(U, (x, 2.2, z), (x, 2.68, z), .025, "iron")
        hold(rev(LU, [(0, .1), (.1, .24), (.3, .24), (.4, .1)], (x, 1.82, z), "glow_red" if i % 2 else "glow_amber", 9))
    un = u.inn("N")
    for i, t in enumerate(("HOT 2", "HOTTER 3", "MAMA 5")):
        un.box(-2.6 + i * 2.6, 1.95, 1.9, .5, .05, "wood_d", .01)
        un.text(t, -2.6 + i * 2.6, 1.82, .17, "white", .044, .25)
    guard(L1, [(-4.6, 2.86), (-5.88, 2.86), (-5.88, -2.86), (-4.6, -2.86)], 4.0, "red")
    planter(L1, -5.5, 4.0, 2.2, .5, 1.0, 21, "teal", fruit=("red",))
    # the bowl: 4 m wide, noodles, an egg, chopsticks
    box_roof(top, -4.52, 5.96, 6.6, "wood")
    cx, cz = 1.6, .1
    hold(rev(top, [(0, .8), (.12, .9), (.5, 1.75), (.98, 2.15), (1.06, 2.15), (1.02, 1.95), (.86, 1.9)], (cx, 6.8, cz), "white red teal", 18, lambda k, i: 0 if k in (0, 1) else (1 if k == 2 else (2 if k == 3 else 0))))
    hold(skin(top, [([(x, 7.68, z) for x, z in disc(cx, cz, 1.9, 18)], "hazard", (0, 1, 0))]))
    g = random.Random(4)
    for i in range(11):                                                                     # noodles
        a, R = g.uniform(0, 6.28), g.uniform(.4, 1.2)
        x, z = cx + math.cos(a) * .5, cz + math.sin(a) * .5
        hold(ttube(top, [(x + math.cos(t * 1.1 + a) * R * .8, 7.7 + .06 * (i % 3), z + math.sin(t * 1.1 + a) * R * .7) for t in range(5)], [.075] * 5, "banana", 4))
    hold(rev(top, [(0, .5), (.12, .46), (.16, 0)], (cx - .9, 7.68, cz - .7), "white", 10))
    hold(ball(top, (cx - .9, 7.84, cz - .7), .22, "hazard", 8))
    for x, z, k in ((cx + .3, cz - 1.2, "leaf"), (cx + .7, cz - .9, "leaf"), (cx + 1.2, cz - .4, "red"), (cx - 1.2, cz + .3, "leaf")):
        hold(b(top, (.5, .08, .3), (x, 7.8, z), k, 0, rot=(10, x * 70, 8)))
    for q in (0, .3):
        hold(s(top, (cx - .2 + q, 7.7, cz + .5), (cx + 2.7 + q, 8.5, cz + 1.9 - q), .12, "wood_d"))
    c(top, .22, 1.5, (-3.4, 7.5, 1.6), "iron", 9)
    hold(cone(top, (-3.4, 8.3, 1.6), .36, .28, "iron", 9))
    sg = Wall(top, (-4.4, -2.6), (-.7, -2.6))
    sg.box(0, 7.3, 3.3, .95, .14, "red", 0)
    for e in (-1, 1):
        s(top, (-2.55 + e * 1.2, 6.8, -2.5), (-2.55 + e * 1.2, 7.4, -2.5), .1, "iron")
    neon(Wall(pivot(top, "Light_Neon"), (-4.4, -2.6), (-.7, -2.6)), "SOUP", 0, 7.03, .52, "glow_amber", .07, .22)
    NOTES["Town_BoxB"] = "Cook shop. Doors: L0 south x 3.6 (2.0 m), north x -3.6 (1.6 m); L1 south x 0 (1.8 m), west z 0 (1.6 m). Boxes: L0 (5.3, -2.2, 90), (-5.3, 1.6, 270); L1 (5.4, -.3, 90)."


@house("Town_BoxC", (12, 8.6, 6), 8600, centre=False, swap=BOX)
def box_c(r):
    """The school. Seven pupils and one rule on the board: whoever finds a book brings it here."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "teal teal white", "teal_d", S=[(-5.0, -3.0, 0, 2.5), (-1.6, 1.0, 1.0, 2.4), (2.2, 4.8, 1.0, 2.4)], W=[(-1.3, 1.3, 1.0, 2.4)])
    flat(L0, planks(-5.76, 5.76, -2.76, 2.76, 8, ("wood", "wood", "wood_d"), .55))
    sill0(L0, -4.0, 2.0)
    h.door("S", 0, "banana", .16)
    for q, k in (("S", 1), ("S", 2), ("W", 0)):
        h.glass(q, k, "banana", "glass", 2)
    # classroom looks to the board on the east wall
    e_ = h.inn("E")
    e_.box(0, 1.75, 3.8, 1.5, .07, "wood", .01)
    e_.quad(0, 1.75, 3.6, 1.32, .05, "teal_d")
    e_.text("BRING BOOKS", 0, 2.02, .22, "white", .064, .2, 1.5)
    e_.text("2 + 2 = FISH", -.2, 1.42, .18, "banana", .064, .2, 1.4)
    for i, x in enumerate((-2.0, -.2, 1.6)):
        for j, z in enumerate((-1.5, .1, 1.7)):
            if (i, j) == (0, 0):
                continue
            k = ("red", "banana", "white", "coral")[(i + j * 2) % 4]
            table(L0, x + .3, z, .55, .95, "wood", .66, leg="iron")
            chair(L0, x - .35, z, 270, k, k)
            if (i + j) % 2:
                hold(b(L0, (.3, .03, .4), (x + .3, .675, z), ("white", "sky")[i % 2], 0, rot_y=12))
            col(L0, "Desk", (1.2, .7, .95), (x, .35, z))
    table(L0, 4.3, 1.5, .8, 1.5, "wood_d")
    chair(L0, 5.0, 1.5, 90, "red", "red")
    hold(ball(L0, (4.3, 1.05, 1.95), .24, "sky", 9))
    c(L0, .14, .06, (4.3, .79, 1.95), "wood", 8)
    hold(b(L0, (.3, .2, .4), (4.3, .86, 1.2), "red", 0))
    col(L0, "Teacher", (1.6, .8, 1.5), (4.5, .4, 1.5))
    n = h.inn("N")
    for i in range(7):                                                                         # hand prints, one per pupil
        k = ("red", "banana", "coral", "sky", "leaf", "pink", "blue")[i]
        a = -3.6 + i * .8
        n.quad(a, 1.7, .3, .3, .014, k)
        for q in range(4):
            n.quad(a - .11 + q * .075, 1.92 + .03 * (q in (1, 2)), .05, .16, .014, k)
    n.many([([(-5.0 + i * .4, 2.9), (-4.62 + i * .4, 2.9), (-4.81 + i * .4, 2.6)], ("red", "banana", "teal", "white")[i % 4]) for i in range(24)], .014)
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Room")
    lamp(L0, lit0, -1.0, 2.5, .1, 3.76, "banana")
    lamp(L0, lit0, 3.0, 2.5, .1, 3.76, "banana")
    # library above
    box_floor(L1, tiles(-5.9, 5.9, -2.9, 2.9, 12, 6, lambda i, j: "blue" if (i + j) % 2 else "sky"))
    u = Box(L1, 1, -5.84, 5.84, 2.6, "white white coral", "teal_d", S=[(-.9, .9, 0, 2.2), (-4.8, -2.2, .9, 2.0), (2.2, 4.8, .9, 2.0)], W=[(-1.3, 1.3, .9, 2.0)], rib="mint")
    U = u.r
    u.door("S", 0, "red", .16)
    for q, k in (("S", 1), ("S", 2), ("W", 0)):
        u.glass(q, k, "red", "glass", 2)
    BK = ("red", "banana", "teal", "white", "coral", "blue")
    for i, x in enumerate((-4.6, -2.2, 2.2, 4.6)):
        shelf(U, x, 2.42, 2.2, 1.95, 0, "wood", 4, BK, 30 + i, .5)
        col(U, "Shelf", (2.2, 2.0, .6), (x, 1.0, 2.42))
    for i, (z, sd) in enumerate(((.9, 5),)):
        shelf(U, 5.45, z - .2, 2.0, 1.4, 90, "wood", 3, BK, 50 + i, .5)
        col(U, "Shelf", (.6, 1.4, 2.0), (5.45, .7, z - .2))
    rug(U, disc(-2.8, -.6, 1.3, 14), "red", None)
    rug(U, disc(-2.8, -.6, .9, 14), "banana", None, y=.046)
    for i, (x, z, k) in enumerate(((-3.6, -1.2, "teal"), (-2.0, -1.3, "coral"), (-3.4, .3, "white"), (-1.9, .1, "pink"))):   # reading cushions
        hold(rev(U, [(0, .3), (.14, .36), (.26, .22), (.28, 0)], (x, .02, z), k, 9))
    table(U, 2.6, -.6, 1.8, .9, "wood")
    for x in (2.1, 3.1):
        chair(U, x, -1.35, 180, "teal", "teal")
    for i in range(5):
        hold(b(U, (.3, .06, .22), (2.2, .79 + .06 * i, -.6), BK[i], 0, rot_y=i * 14))
    col(U, "Table", (1.9, .8, 1.0), (2.6, .4, -.6))
    lamp(U, bev.grp("set", lit1, (0, 4, 0)), 0, 2.05, .6, 2.68, "red")
    # roof: pencils at the corners, a bell, a playground nobody should fall from
    box_roof(top, -5.96, 5.96, 6.6, "mint", "teal_d")
    for i, (x, z) in enumerate(((-5.5, -2.5), (5.5, -2.5), (5.5, 2.5), (-5.5, 2.5))):
        k = ("red", "banana", "coral", "sky")[i]
        c(top, .24, 1.25, (x, 7.42, z), k, 6)
        hold(cone(top, (x, 8.04, z), .24, .46, "wood", 6))
        hold(cone(top, (x, 8.3, z), .1, .2, k, 6))
    for a, d in (((-5.5, -2.5), (5.5, -2.5)), ((5.5, -2.5), (5.5, 2.5)), ((5.5, 2.5), (-5.5, 2.5)), ((-5.5, 2.5), (-5.5, -2.5))):
        for y in (7.3, 7.7):
            s(top, (a[0], y, a[1]), (d[0], y, d[1]), .05, "white")
    for x in (-1, 1):
        s(top, (.0 + x * .55, 6.8, 1.0), (.0 + x * .4, 8.2, 1.0), .12, "wood")
    s(top, (-.6, 8.2, 1.0), (.6, 8.2, 1.0), .14, "wood")
    hold(rev(top, [(0, .34), (.08, .33), (.3, .2), (.42, .08), (.5, .05)], (0, 7.65, 1.0), "brass", 9))
    hop = [(-4.2, -1.3), (-3.5, -1.3), (-2.8, -1.65), (-2.8, -.95), (-2.1, -1.3), (-1.4, -1.65), (-1.4, -.95), (-.7, -1.3)]    # hopscotch
    flat(top, [(rect(x - .32, x + .32, z - .32, z + .32), ("red", "banana", "white", "coral")[i % 4]) for i, (x, z) in enumerate(hop)], 6.824)
    planter(top, 3.4, 6.8, 1.7, 2.6, .7, 41, "red", fruit=("banana",))
    sg = Wall(top, (1.2, -2.6), (5.0, -2.6))
    sg.box(0, 7.18, 3.7, .84, .1, "teal_d", 0)
    sg.text("SCHOOL", 0, 6.98, .28, "white", .064, .24, 1.6)
    NOTES["Town_BoxC"] = "School. Doors: L0 south x -4 (2.0 m); L1 south x 0 (1.8 m). Boxes: L0 (-5.1, 2.35, 0), (5.3, -2.2, 90); L1 (0, 2.4, 0), (-5.3, .2, 270)."


@house("Town_BoxD", (12, 7.75, 6), 8600, centre=False, swap=BOX)
def box_d(r):
    """Nikos cuts one style. Upstairs he sells hats to those who have seen it."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "white white mint", "blue", S=[(1.0, 3.0, 0, 2.5), (-5.0, -.4, .9, 2.5)], W=[(-1.4, 1.4, 1.0, 2.4)], rib="sky")
    flat(L0, tiles(-5.76, 5.76, -2.76, 2.76, 14, 7, lambda i, j: "white" if (i + j) % 2 else "blue"))
    sill0(L0, 2.0, 2.0)
    h.door("S", 0, "red", .16)
    h.glass("S", 1, "red", "glass", 3)
    h.glass("W", 0, "red", "glass", 1)
    n = h.inn("N")
    for i, x in enumerate((-4.2, -2.2, -.2)):                                              # three chairs before three mirrors
        n.disc(x, 1.75, .56, .03, "brass", 14)
        n.disc(x, 1.75, .48, .044, "sky", 14)
        n.poly([(x - .3, 1.55), (x - .15, 1.45), (x + .25, 1.98), (x + .1, 2.06)], .056, "white")
        n.box(x, .95, 1.5, .07, .36, "wood", .18)
        bottles(L0, x - .5, x + .5, .985, 2.56, i + 60, ("sky", "red", "banana", "white"), .2)
        p = spot(L0, x, 1.25, (0, 0, 150)[i])
        c(p, .3, .06, (0, .04, 0), "iron", 9)
        c(p, .08, .42, (0, .26, 0), "iron", 6)
        b(p, (.62, .14, .6), (0, .52, 0), "red", 0)
        hold(b(p, (.6, .72, .14), (0, .92, -.3), "red", 0, rot=(12, 0, 0)))
        hold(b(p, (.34, .2, .12), (0, 1.36, -.39), "red", 0))
        for e in (-1, 1):
            b(p, (.1, .07, .5), (e * .34, .74, -.02), "brass", 0)
            b(p, (.06, .2, .06), (e * .34, .62, .1), "iron", 0)
        b(p, (.44, .05, .22), (0, .2, .48), "iron", 0)
        s(p, (0, .5, .24), (0, .2, .46), .06, "iron")
        col(L0, "Chair", (.8, 1.3, 1.1), (x, .65, 1.25))
    hair = random.Random(8)
    flat(L0, [([(x + math.cos(t + q) * .16, z + math.sin(t + q) * .1) for q in (0, 1.6, 3.4)], ("wood_d", "banana", "red")[i % 3]) for i, (x, z, t) in enumerate((hair.uniform(-4.8, .4), hair.uniform(.1, .7), hair.uniform(0, 6)) for _ in range(16))], .036)
    for i, x in enumerate((-4.6, -3.7, -2.8, -1.9)):                                           # waiting below the window
        chair(L0, x, -2.35, 180, "wood", ("red", "sky")[i % 2])
    col(L0, "Wait", (3.4, .9, .6), (-3.25, .45, -2.35))
    b(L0, (1.0, 1.0, 1.7), (4.9, .52, .9), "blue white blue", 0)                                # till
    b(L0, (1.1, .07, 1.8), (4.9, 1.04, .9), "wood", 0)
    b(L0, (.4, .32, .42), (4.9, 1.22, 1.3), "brass", 0)
    col(L0, "Till", (1.1, 1.1, 1.8), (4.9, .55, .9))
    e_ = h.inn("E")
    for i in range(6):                                                                         # the one style, six times
        a, y = -1.4 + (i % 3) * 1.15, 1.35 + (i // 3) * 1.0
        e_.box(a, y, .84, .84, .05, "wood", .01)
        e_.quad(a, y, .74, .74, .04, ("banana", "sky", "coral")[i % 3])
        e_.disc(a, y - .05, .2, .052, ("wood", "wood_d")[i % 2], 9)
        e_.poly([(a - .22, y + .02), (a - .24, y + .2), (a, y + .32), (a + .24, y + .2), (a + .22, y + .02), (a, y + .12)], .064, "iron")
    o = h.out("S")                                                                              # barber's pole at the corner and by the door
    for x in (.45, 3.55):
        px = h.a("S", x)
        q = h.g["S"]
        at = o.at(px, 0, .02)
        for k in range(8):
            c(q, .13, .2, (at[0], .9 + k * .2, at[2]), ("red", "white", "blue", "white")[k % 4], 8)
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Room")
    for x in (-3.2, -1.2, 3.2):
        lamp(L0, lit0, x, 2.5, .3, 3.76, "red")
    # hats and mirrors above; a deep balcony in the west with a sun shade
    box_floor(L1, planks(-5.9, 5.9, -2.9, 2.9, 44, ("wood", "wood_d", "wood"), .6))
    u = Box(L1, 1, -2.6, 5.84, 2.6, "red red white", "white", S=[(-1.0, .8, 0, 2.2), (2.2, 4.8, .8, 2.0)], W=[(-1.0, .8, 0, 2.1)], rib="red_d")
    U = u.r
    u.door("S", 0, "white", .16)
    u.door("W", 0, "white", .16)
    u.glass("S", 1, "white", "glass", 2)

    def hat(p, at, k, k2, tall=.2, R=.27):
        hold(rev(p, [(0, R), (.03, R), (.035, R * .58), (tall, R * .5), (tall + .02, 0)], at, k, 9))
        hold(rev(p, [(0, R * .6), (.05, R * .59)], (at[0], at[1] + .04, at[2]), k2, 9))
    un = u.inn("N")
    HK = (("wood", "red"), ("white", "blue"), ("iron", "red"), ("banana", "red"), ("blue", "white"), ("coral", "white"))
    for j in range(2):
        un.box(1.0, 1.0 + j * .75, 5.0, .06, .5, "wood_d", .25)
        for i in range(6):
            if (i, j) != (4, 1):
                hat(U, (.0 + 1.62 - 3.2 + i * .82 + .2, 1.03 + j * .75, 2.48), *HK[(i + j * 2) % 6], tall=.16 + .08 * ((i + j) % 3))
    for i, (x, z) in enumerate(((3.0, .3), (4.6, -1.2), (4.8, 1.2))):                              # heads on stands
        c(U, .26, .05, (x, .03, z), "wood_d", 8)
        c(U, .05, 1.1, (x, .55, z), "wood_d", 6)
        hold(ball(U, (x, 1.24, z), .19, "wood", 8))
        hat(U, (x, 1.3, z), *HK[i * 2], tall=.26)
        col(U, "Stand", (.5, 1.5, .5), (x, .75, z))
    p = spot(U, -1.9, 1.9, 120)
    b(p, (.8, 1.9, .08), (0, .95, .05), "brass", 0)
    b(p, (.68, 1.7, .05), (0, .97, -.01), "sky", 0)
    col(U, "Mirror", (.6, 1.8, .7), (-1.95, .9, 1.9))
    rug(U, rect(.6, 2.4, -1.4, .9), "blue", "white")
    lamp(U, bev.grp("set", lit1, (0, 4, 0)), 1.4, 2.05, -.2, 2.68, "white")
    guard(L1, [(-2.8, 2.86), (-5.88, 2.86), (-5.88, -2.86), (-2.8, -2.86)], 4.0, "white")
    s(L1, (-4.4, 4.0, .6), (-4.4, 5.95, .6), .08, "wood")
    c(L1, .3, .12, (-4.4, 4.06, .6), "iron", 8)
    hold(rev(L1, [(0, 1.35), (.42, .5), (.6, 0)], (-4.4, 5.6, .6), "red white", 12, lambda k, i: i % 2))
    for z in (-.7, 1.8):
        stool(L1, -4.6, z, .45, "red", "wood_d", 4.0)
    # roof: scissors, long as a boat
    box_roof(top, -2.72, 5.96, 6.6, "sky", "white")
    for e, k in ((-1, "white"), (1, "sky")):
        a = math.radians(14 * e)
        R = lambda x, z: (1.8 + x * math.cos(a) - z * math.sin(a), -.0 + x * math.sin(a) + z * math.cos(a))
        y = 7.05 + .12 * (e > 0)
        pts = [R(-.5, -.16), R(3.6, 0.02 * e), R(-.5, .18), R(-1.3, .12), R(-1.3, -.12)]
        hold(extr(top, pts, y, y + .1, "white" if e < 0 else "steel_l"))
        cx, cz = R(-2.1, -.18 * e)
        hold(hoop(top, .72, .17, (cx, y + .05, cz), "red", 14, 6))
    hold(c(top, .2, .5, (1.8, 7.1, 0), "brass", 9))
    for x in (.2, 4.4):
        b(top, (.3, .32, 1.4), (x, 6.9, 0), "wood", 0)
    sg = Wall(top, (-2.4, -2.7), (3.0, -2.7))
    sg.box(0, 7.2, 4.9, .82, .12, "blue", 0)
    neon(Wall(pivot(top, "Light_Neon"), (-2.4, -2.7), (3.0, -2.7)), "ONE CUT", 0, 6.96, .44, "glow_red", .06, .2, 1.45)
    NOTES["Town_BoxD"] = "Barber. Doors: L0 south x 2 (2.0 m); L1 south x -0.1 (1.8 m), west to the balcony z -0.1 (1.8 m). Boxes: L0 (5.3, -2.2, 90), (2.4, 2.4, 0); L1 (5.4, -2.2, 90)."


@house("Town_BoxE", (12, 8.6, 6), 8600, centre=False, swap=BOX)
def box_e(r):
    """Workshop of the sisters Vega: they repair anything that floats, and argue about the rest. The propeller on the roof makes their light."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "rust rust concrete", "iron", S=[(-3.4, 1.4, 0, 2.9), (3.0, 4.8, 1.1, 2.4)], W=[(-1.2, 1.2, 1.1, 2.4)], E=[(-.9, .9, 0, 2.3)])
    flat(L0, tiles(-5.76, 5.76, -2.76, 2.76, 7, 3, lambda i, j: "concrete" if (i * 3 + j) % 4 else "concrete_d"))
    flat(L0, [(blot(-1.6, .2, .8, 3, 10), "iron"), (blot(.9, -1.3, .45, 7, 9), "iron")], .034)
    flat(L0, [(rect(-3.6, 1.6, -2.4, -2.25), "hazard"), (rect(-3.6, 1.6, 2.25, 2.4), "hazard")], .034)
    flat(L0, [(rect(-3.4, 1.4, -3.0, -2.72), "concrete"), (rect(2.72 + 3.0, 3.0 + 2.98, -.9, .9), "concrete")], .03)
    h.door("S", 0, "hazard", .18)
    h.door("E", 0, "hazard", .14)
    h.glass("S", 1, "hazard", "glass", 1, 1)
    h.glass("W", 0, "hazard", "glass", 1, 1)
    o = h.out("S")
    a0 = h.a("S", -3.4)
    for i in range(6):                                                                          # roller door, stuck at the top
        o.box(a0 + 2.4, 3.0 + .07 * i, 4.8, .06, .12 + .02 * (i % 2), "white", .07)
    # an outboard motor on a trestle, a boat engine on the chain hoist
    for e in (-1, 1):
        s(L0, (-4.6, .02, .3 + e * .5), (-4.6, 1.05, .3), .09, "wood")
    s(L0, (-5.1, 1.0, .3), (-4.1, 1.0, .3), .16, "wood")
    p = spot(L0, -4.6, .05, 0)
    b(p, (.42, .5, .62), (0, 1.32, 0), "red", 0)
    b(p, (.44, .1, .64), (0, 1.22, 0), "white", 0)
    b(p, (.16, .9, .26), (0, .7, 0), "iron", 0)
    hold(ttube(p, [(0, .32, -.32), (0, .32, .3)], [.05, .12], "iron", 7))
    for q in range(3):
        t = q * 2.09
        hold(b(p, (.14, .24, .04), (math.cos(t) * .15, .32 + math.sin(t) * .15, .32), "brass", 0, rot=(0, 0, math.degrees(t) - 90)))
    col(L0, "Motor", (1.1, 1.5, 1.2), (-4.6, .75, .2))
    s(L0, (-5.7, 3.45, 1.0), (5.7, 3.45, 1.0), .16, "hazard", .24)
    s(L0, (-1.0, 3.4, 1.0), (-1.0, 1.75, 1.0), .05, "iron")
    b(L0, (.3, .3, .3), (-1.0, 3.2, 1.0), "red", 0)
    hold(b(L0, (1.2, .55, .62), (-1.0, 1.05, 1.0), "teal", 0, rot=(0, 14, 4)))
    hold(b(L0, (.9, .3, .4), (-1.0, 1.45, 1.0), "iron", 0, rot=(0, 14, 4)))
    for i in range(4):
        hold(c(L0, .08, .2, (-1.35 + i * .24, 1.68, 1.0 - .06 * (i - 1.5)), "brass", 6))
    for e in (-1, 1):
        hold(s(L0, (-1.0 + e * .4, 1.4, 1.0), (-1.0, 1.85, 1.0), .04, "iron"))
    col(L0, "Engine", (1.3, 1.8, .8), (-1.0, .9, 1.0))
    # bench, tools, a rack of propellers
    b(L0, (4.2, .1, .75), (3.4, .9, 2.35), "wood", 0)
    for x in (1.5, 3.4, 5.3):
        b(L0, (.12, .86, .65), (x, .45, 2.35), "iron", 0)
    b(L0, (.4, .26, .26), (2.0, 1.06, 2.15), "blue", 0)
    hold(s(L0, (2.0, 1.06, 2.05), (2.0, 1.06, 1.7), .05, "iron"))
    b(L0, (.7, .3, .4), (4.6, 1.09, 2.4), "red", 0, rot_y=8)
    col(L0, "Bench", (4.2, 1.0, .8), (3.4, .5, 2.35))
    n = h.inn("N")
    n.box(3.4, 1.95, 4.0, 1.2, .05, "wood_d", .01)
    for i in range(10):
        a = 1.6 + i * .4
        n.bar(a, 1.6, a, 2.15 + .16 * (i % 3), .055, ("steel", "red", "banana", "teal")[i % 4], .055)
        n.quad(a, 2.2 + .16 * (i % 3), .17, .12, .09, "white" if i % 2 else "iron")
    for i, a in enumerate((-4.4, -2.9)):                                                          # propellers on the wall
        n.disc(a, 2.2, .16, .16, "brass", 8, .16)
        for q in range(3):
            t = q * 2.094 + i
            u_, v = math.cos(t), math.sin(t)
            R = lambda x, y: (a + u_ * x - v * y, 2.2 + v * x + u_ * y)
            n.poly([R(.08, -.1), R(.45, -.24), R(.7, -.12), R(.72, .1), R(.4, .2), R(.08, .1)], .03 + .02 * q, ("brass", "banana", "hazard")[q])
    for i, (x, z) in enumerate(((3.6, -2.2), (4.3, -2.3), (3.95, -1.7))):
        c(L0, .3, .85, (x, .45, z), ("blue", "red", "teal")[i], 10)
        c(L0, .31, .06, (x, .6, z), "white", 10)
    col(L0, "Drums", (1.4, .9, 1.2), (3.95, .45, -2.0))
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Room")
    for x in (-2.6, 2.8):
        lamp(L0, lit0, x, 2.6, -.4, 3.76, "hazard")
    # above: drawing room of the one, bed of the other, a chalk line between them
    box_floor(L1, planks(-5.9, 5.9, -2.9, 2.9, 71, ("wood_d", "wood"), .6))
    u = Box(L1, 1, -5.84, 3.4, 2.7, "hazard hazard white", "iron", S=[(-2.2, -.4, 0, 2.2), (.8, 2.8, .9, 2.0), (-5.0, -3.4, .9, 2.0)], W=[(-1.0, 1.0, .9, 2.0)], E=[(-.9, .9, 0, 2.2)])
    U = u.r
    u.door("S", 0, "iron", .16)
    u.door("E", 0, "iron", .14)
    u.glass("S", 1, "iron", "glass", 1)
    u.glass("S", 2, "iron", "glass", 1)
    u.glass("W", 0, "iron", "glass", 1)
    flat(U, [(rect(-1.35, -1.25, -2.7, 2.7), "white")], .03)
    bed(U, -4.9, 1.5, 0, "teal", "wood_d", 1.0, 2.0, messy=14)
    bed(U, 2.6, 1.7, 0, "red", "wood_d", 1.0, 2.0)
    col(U, "Bed", (1.1, .7, 2.1), (-4.9, .35, 1.5))
    col(U, "Bed", (1.1, .7, 2.1), (2.6, .35, 1.7))
    table(U, .3, 2.2, 2.0, 1.0, "wood")
    hold(b(U, (1.5, .02, .8), (.3, .78, 2.15), "blue", 0))
    un = u.inn("N")
    un.box(-1.2 + .3 + 2.4, 1.75, 1.9, .9, .05, "wood_d", .01)
    un.quad(1.5, 1.75, 1.76, .78, .04, "blue")
    un.poly([(.8, 1.7), (2.2, 1.7), (2.0, 1.5), (1.0, 1.5)], .052, "white")
    un.bar(1.5, 1.7, 1.5, 2.06, .04, "white", .05, .02)
    chair(U, .3, 1.3, 180, "wood", "red")
    col(U, "Table", (2.0, .8, 1.0), (.3, .4, 2.2))
    shelf(U, -2.7, 2.45, 1.6, 1.9, 0, "iron", 4, ("red", "teal", "white", "banana"), 81, .46)
    col(U, "Shelf", (1.6, 1.9, .55), (-2.7, .95, 2.42))
    lamp(U, bev.grp("set", lit1, (0, 4, 0)), -3.2, 2.05, -.4, 2.78, "iron")
    lamp(U, bev.grp("set", lit1, (0, 4, 0)), 1.0, 2.05, -.4, 2.78, "iron")
    guard(L1, [(3.6, 2.86), (5.88, 2.86), (5.88, -2.86), (3.6, -2.86)], 4.0, "hazard")
    for i in range(4):                                                                           # a tower of tyres
        hold(hoop(L1, .34, .13, (5.2 + .04 * (i % 2), 4.13 + .25 * i, 2.1), "iron", 10, 6))
    col(L1, "Tyres", (.95, 1.0, .95), (5.2, 4.5, 2.1))
    # roof: windmill of ship's propeller blades, a jib with a hook, solar plates
    box_roof(top, -5.96, 3.52, 6.7, "rust", "iron")
    s(top, (-3.6, 6.85, .8), (-3.6, 7.75, .8), .22, "white")
    hub = (-3.6, 7.72, .8)
    an = pivot(top, "Anim_Mill", hub)
    hold(c(an, .2, .3, (0, .06, 0), "red", 9))
    for i in range(4):
        t = i * 1.5708 + .4
        d = Vector((math.cos(t), 0, math.sin(t)))
        w_ = Vector((-d.z, 0, d.x))
        A = [d * .12 - w_ * .1, d * 1.0 - w_ * .34, d * 1.75 - w_ * .2, d * 1.8 + w_ * .12, d * .9 + w_ * .26, d * .12 + w_ * .1]
        top_ = [tuple(p_ + Vector((0, .1 + .09 * (1 if k < 3 else -1), 0))) for k, p_ in enumerate(A)]
        hold(hexbox(an, [(x, y_ - .05, z) for x, y_, z in top_], top_, "brass" if i % 2 else "white"))
    hold(an)
    for i in range(3):
        x = -.6 + i * 1.35
        p = spot(top, x, 1.2, 0, 6.95, (-28, 0, 0))
        b(p, (1.2, .07, 1.9), (0, .45, 0), "white", 0)
        skin(p, [([(a, .492, d) for a, d in rect(-.55 + .37 * u_, -.55 + .37 * u_ + .33, -.88 + .6 * v, -.88 + .6 * v + .54)], "blue", (0, 1, 0)) for u_ in range(3) for v in range(3)])
        s(top, (x, 6.88, 1.7), (x, 7.7, 1.9), .07, "iron")
    c(top, .16, 1.5, (2.7, 7.6, -1.9), "hazard", 8)
    s(top, (2.7, 8.2, -1.9), (5.4, 8.35, -1.9), .16, "hazard", .2)
    s(top, (2.7, 7.4, -1.9), (4.2, 8.25, -1.9), .1, "hazard")
    s(top, (5.3, 8.3, -1.9), (5.3, 7.0, -1.9), .04, "iron")
    hold(ball(top, (5.3, 6.9, -1.9), .2, "red", 7))
    NOTES["Town_BoxE"] = "Workshop. Doors: L0 south x -1 (4.8 m, open), east z 0 (1.8 m); L1 south x -1.3 (1.8 m), east to the terrace z 0 (1.8 m). Anim_Mill turns around y (upright axis). Boxes: L0 (.6, 2.4, 0), (-3.4, 2.4, 0); L1 (-5.3, -1.6, 270)."


@house("Town_BoxF", (12, 8.6, 6), 9000, centre=False, swap=dict(BOX, glass="ice"))
def box_f(r):
    """The green box. Tomatoes against money, seeds against stories. Sir Reginald is the pumpkin, he is not for sale."""
    L0, L1, top = box_house(r)
    h = Box(L0, 0, -5.84, 5.84, 3.7, "leaf leaf white", "leaf_d", S=[(-1.0, 1.0, 0, 2.5), (-5.0, -2.2, 1.0, 2.4), (2.2, 5.0, 1.0, 2.4)], W=[(-1.3, 1.3, 1.0, 2.4)])
    flat(L0, tiles(-5.76, 5.76, -2.76, 2.76, 10, 5, lambda i, j: "coral" if (i + j) % 2 else "rust"))
    sill0(L0, 0, 2.0)
    h.door("S", 0, "white", .16)
    for q, k in (("S", 1), ("S", 2), ("W", 0)):
        h.glass(q, k, "white", "glass", 2)
    # below: shop, seed drawers, potting bench, mushrooms in the dark corner
    b(L0, (3.4, 1.0, .7), (-3.3, .52, -.5), "wood", 0)
    b(L0, (3.6, .08, .85), (-3.3, 1.05, -.5), "white", 0)
    for i, k in enumerate(("red", "banana", "coral", "leaf_l")):
        q = spot(L0, -4.6 + i * .85, -.5, 0, 1.09)
        b(q, (.68, .16, .6), (0, .08, 0), "wood_d", 0)
        for t in range(6):
            hold(ball(q, (-.2 + .2 * (t % 3), .2, -.13 + .26 * (t // 3)), .12, k, 5))
    col(L0, "Counter", (3.6, 1.3, .85), (-3.3, .65, -.5))
    n = h.inn("N")
    n.box(-3.3, 1.2, 4.0, 2.2, .4, "wood_d", .2)
    for i in range(8):
        for j in range(5):
            n.box(-5.05 + i * .5, .42 + j * .42, .44, .36, .05, ("wood", "wood", "banana", "wood", "teal")[(i * 3 + j) % 5], .41)
            n.quad(-5.05 + i * .5, .42 + j * .42, .12, .05, .45, "white")
    col(L0, "Drawers", (4.0, 2.3, .5), (-3.3, 1.15, 2.55))
    table(L0, 3.6, 2.2, 3.4, .9, "wood", .86)
    for i in range(6):
        x = 2.2 + i * .55
        hold(rev(L0, [(0, .12), (.2, .16), (.21, .12)], (x, .87, 2.25), "rust", 8))
        if i != 3:
            hold(bev.blob("p", (.3, .34, .3), (x, 1.22, 2.25), ms("leaf leaf_l leaf_d"), L0, seed=i + 300, subdiv=1, jit=.2))
    col(L0, "Bench", (3.4, 1.0, .95), (3.6, .5, 2.2))
    b(L0, (.9, .3, 2.2), (5.2, .17, -.8), "wood_d", 0)
    b(L0, (.8, .04, 2.1), (5.2, .33, -.8), "soil", 0)
    g = random.Random(5)
    for i in range(9):
        x, z, R = 5.2 + g.uniform(-.28, .28), -1.7 + i * .22, g.uniform(.09, .17)
        c(L0, R * .35, .24, (x, .45, z), "white", 5)
        hold(rev(L0, [(0, R), (R * .5, R * .8), (R * .9, 0)], (x, .54, z), ("red", "coral", "white")[i % 3], 7))
    col(L0, "Mushrooms", (1.0, .7, 2.2), (5.2, .35, -.8))
    lit0, lit1 = pivot(L0, "Light_Room"), pivot(L1, "Light_Glow")
    for x in (-3.0, 2.8):
        lamp(L0, lit0, x, 2.5, .4, 3.76, "white")
    # above: the glass house. Low wall, white bars, panes only where they do not hide the beds; the glass roof is part of Roof
    box_floor(L1, tiles(-5.9, 5.9, -2.9, 2.9, 12, 6, lambda i, j: "white" if (i + j) % 2 else "teal"))
    wins = [(-5.55 + i * 1.12, -5.55 + i * 1.12 + 1.0, .75, 2.0) for i in range(4)] + [(1.17 + i * 1.12, 1.17 + i * 1.12 + 1.0, .75, 2.0) for i in range(4)]
    ends = [(-2.6 + i * 1.32, -2.6 + i * 1.32 + 1.2, .75, 2.0) for i in range(4)]
    u = Box(L1, 1, -5.84, 5.84, 2.25, "white white mint", "white", S=[(-.9, .9, 0, 2.05)] + wins, W=ends, rib="mint")
    U = u.r
    u.door("S", 0, "leaf_d", .14)
    for i in range(8):
        u.glass("S", i + 1, "white", "glass" if i % 3 else "sky", 1, fw=.06)
    for i in range(4):
        u.glass("W", i, "white", "glass" if i % 2 else "sky", 1, fw=.06)
    for q, L_, m_ in (("N", 5.5, 9), ("E", 2.5, 4)):                                                 # panes painted on the far walls
        w = u.inn(q)
        w.many([(rect(-L_ + 2 * L_ * i / m_ + .07, -L_ + 2 * L_ * (i + 1) / m_ - .07, .75, 2.0), "sky" if i % 3 else "glass") for i in range(m_)], .014)
        w.many([([(-L_ + 2 * L_ * (i + .2) / m_, .8), (-L_ + 2 * L_ * (i + .35) / m_, .8), (-L_ + 2 * L_ * (i + .8) / m_, 1.95), (-L_ + 2 * L_ * (i + .65) / m_, 1.95)], "white") for i in range(0, m_, 2)], .028)
    planter(U, -3.4, 0, 2.25, 4.2, .8, 61, "wood", fruit=("red", "red", "coral"), h=.6)
    planter(U, 3.4, 0, 2.25, 4.2, .8, 62, "wood", fruit=("banana", "banana"), h=.6)
    planter(U, -3.2, 0, -.2, 3.0, .8, 63, "wood", fruit=("coral",), h=.35)
    planter(U, 3.2, 0, -.2, 3.0, .8, 64, "wood", fruit=("pink", "white"), h=.35)
    for x in (-3.4, 3.4):
        col(U, "Bed", (4.2, .9, .85), (x, .45, 2.25))
        col(U, "Bed", (3.0, .8, .85), (x * .94, .4, -.2))
    for i in range(7):                                                                                # sunflowers behind the beds
        x = -5.2 + i * 1.7 + (.3 if i > 3 else 0)
        hold(s(U, (x, .4, 2.5), (x + .05, 1.75, 2.45), .05, "leaf_d"))
        w = Wall(U, (x - .5, 2.4), (x + .5, 2.4))
        hold(w.disc(.05, 1.8, .24, .02, "banana", 9, .06))
        hold(w.disc(.05, 1.8, .12, .04, "wood_d", 7))
    hold(rev(U, [(0, .3), (.12, .52), (.38, .6), (.62, .44), (.68, .12)], (0, .02, 1.5), "hazard coral", 12, lambda k, i: i % 2))   # Sir Reginald
    hold(s(U, (0, .6, 1.5), (.08, .9, 1.45), .09, "leaf_d"))
    hold(hoop(U, .17, .06, (0, .86, 1.5), "brass", 7, 4))
    col(U, "Pumpkin", (1.1, .8, 1.1), (0, .4, 1.5))
    for x in (-3.2, 3.2):                                                                             # violet lamps for the seedlings
        q = bev.grp("set", lit1, (0, 4, 0))
        b(q, (2.4, .05, .16), (x, 1.62, -.2), "glow_pink", 0)
        b(U, (2.6, .08, .26), (x, 1.69, -.2), "white", 0)
        for e in (-1, 1):
            s(U, (x + e * 1.25, .3, -.2), (x + e * 1.25, 1.7, -.2), .05, "white")
    # glass roof: a gable with bars, some panes open, one patched
    x0, x1, y0, y1 = -5.96, 5.96, 6.25, 8.3
    nb = 11
    for sg_ in (-1, 1):
        F = []
        for i in range(nb):
            a, e = x0 + (x1 - x0) * i / nb, x0 + (x1 - x0) * (i + 1) / nb
            for j in range(3):
                t0, t1 = j / 3, (j + 1) / 3
                P = lambda x, t: (x, y0 + (y1 - y0) * t, sg_ * 3.0 * (1 - t))
                k = "ice" if (i * 5 + j * 3 + sg_) % 4 else "sky"
                if (i, j, sg_) == (3, 1, -1):
                    k = "banana"
                if (i, j, sg_) in ((7, 1, -1), (8, 1, -1), (2, 1, 1)):                                    # opened to the sky: leaves look out
                    k = "leaf_d"
                F.append(([P(a, t0), P(e, t0), P(e, t1), P(a, t1)], k, (0, 1, sg_)))
        hold(skin(top, F))
        for i in range(nb + 1):
            x = x0 + .05 + (x1 - x0 - .1) * i / nb
            hold(s(top, (x, y0, sg_ * 2.98), (x, y1, 0), .09, "white"))
        for t in (0, 1 / 3, 2 / 3):
            hold(s(top, (x0, y0 + (y1 - y0) * t + .02, sg_ * 2.98 * (1 - t)), (x1, y0 + (y1 - y0) * t + .02, sg_ * 2.98 * (1 - t)), .1 if t else .14, "white"))
    for i in (7, 8):                                                                                   # the open panes stand up
        a = x0 + (x1 - x0) * i / nb
        hold(b(top, (1.0, .05, .95), (a + .54, 7.62, -1.75), "ice", 0, rot=(16, 0, 0)))
        hold(bev.blob("p", (.8, .5, .6), (a + .54, 7.25, -1.5), ms("leaf leaf_l leaf_d"), top, seed=i, subdiv=1, jit=.2))
    hold(s(top, (x0, y1, 0), (x1, y1, 0), .18, "leaf_d"))
    for sx in (-1, 1):
        x = sx * 5.9
        hold(skin(top, [([(x, y0, -2.95), (x, y0, 2.95), (x, y1 - .05, 0)], "mint", (sx, 0, 0)), ([(x, y0, -2.95), (x, y0, 2.95), (x, y1 - .05, 0)], "mint", (-sx, 0, 0))]))
        w = Wall(top, (x, 1), (x, -1)) if sx < 0 else Wall(top, (x, -1), (x, 1))
        w.poly([(-1.3, y0 + .15), (1.3, y0 + .15), (0, y1 - .5)], .03, "sky")
        w.bar(0, y0 + .1, 0, y1 - .4, .08, "white", .04)
    hold(rev(top, [(0, .1), (.12, .14), (.2, .0)], (0, 8.38, 0), "banana", 7))
    NOTES["Town_BoxF"] = "Greenhouse. Doors: L0 south x 0 (2.0 m); L1 south x 0 (1.8 m). Light_Glow: lamps over the seedlings. Boxes: L0 (.6, 2.4, 0), (5.1, -2.33, 0); L1 (-5.3, -2.1, 270), (5.3, -2.1, 90)."


# ---- walks of Boxtown: y 0 of these models is the walk itself (they are placed at 4.0), posts reach down to the ground

def _deck(r, x0, x1, z0, z1, seed):
    flat(r, planks(x0, x1, z0, z1, seed, ("wood", "wood_d", "wood"), .5, "z"), .0)
    b(r, (x1 - x0 - .02, .1, z1 - z0 - .02), ((x0 + x1) / 2, -.06, (z0 + z1) / 2), "wood_d", 0)
    for z in (z0 + .12, (z0 + z1) / 2, z1 - .12):
        b(r, (x1 - x0, .2, .16), ((x0 + x1) / 2, -.2, z), "rust", 0)
    col(r, "Deck", (x1 - x0, .28, z1 - z0), ((x0 + x1) / 2, -.14, (z0 + z1) / 2))


def _deck4(r, gate, end, seed):
    _deck(r, -2, 2, -2, 2, seed)
    for a, d in (((-2, -.0), (2, .0)),) if not gate else (((-2, 0), (-1.2, 0)), ((1.2, 0), (2, 0))):
        A, D = a[0], d[0]
        n = max(1, round((D - A) / 1.0))
        for i in range(n + 1):
            if i == n and D == 2:
                continue                                                                               # the neighbour brings it
            x = A + (D - A) * i / n
            s(r, (x + (.04 if i == 0 else 0), -.1, -1.92), (x + (.04 if i == 0 else 0), 1.0, -1.92), .07, "iron")
        for y, w_ in ((1.02, .1), (.56, .05)):
            s(r, (A, y, -1.92), (D, y, -1.92), w_, "hazard" if y > 1 else "iron")
        s(r, (A, .12, -1.92), (D, .12, -1.92), .05, "hazard", .2)
        col(r, "Rail", (D - A, 1.05, .1), ((A + D) / 2, .52, -1.92))
    if end:
        for i in range(5):
            s(r, (1.92, -.1, -1.92 + i * .96), (1.92, 1.0, -1.92 + i * .96), .07, "iron")
        for y, w_ in ((1.02, .1), (.56, .05)):
            s(r, (1.93, y + .012, -1.93), (1.93, y + .012, 1.96), w_, "hazard" if y > 1 else "iron")
        s(r, (1.93, .135, -1.93), (1.93, .135, 1.96), .05, "hazard", .2)
        col(r, "Rail", (.1, 1.05, 4), (1.92, .52, 0))
    s(r, (0, -3.95, -1.7), (0, -.25, -1.7), .18, "rust")
    b(r, (.44, .14, .44), (0, -3.92, -1.7), "concrete", 0)
    for e in (-1, 1):
        s(r, (0, -1.2, -1.7), (e * 1.0, -.28, -1.7), .1, "rust")
    s(r, (0, -.32, -1.7), (0, -.32, 1.9), .12, "rust", .16)
    col(r, "Post", (.3, 3.6, .3), (0, -2.1, -1.7))


@house("Town_BoxDeck_4", (4, 1.07, 4), 900, centre=False, deep=True)
def boxdeck(r):
    """Walk before the upper doors, 4 x 4 m. The railing looks to -z, the houses stand at +z."""
    _deck4(r, False, False, 3)
    NOTES["Town_BoxDeck_4"] = "y 0 = the walk, place it at 4.0. Railing on -z, open on all other sides. Post at (0, -1.7) down to the ground (-4)."


@house("Town_BoxDeck_4_Gate", (4, 1.07, 4), 1000, centre=False, deep=True)
def boxdeck_gate(r):
    """Not in the plan: last piece of the northern walk, the bridge arrives through the gap."""
    _deck4(r, True, True, 5)
    NOTES["Town_BoxDeck_4_Gate"] = "Like Town_BoxDeck_4: gap of 2.4 m in the railing on -z (for the bridge at x 84, z 27), its +x end is closed."


@house("Town_BoxDeck_4_End", (4, 1.07, 4), 1000, centre=False, deep=True)
def boxdeck_end(r):
    """Not in the plan: last piece of the southern walk."""
    _deck4(r, False, True, 4)
    NOTES["Town_BoxDeck_4_End"] = "Like Town_BoxDeck_4, its +x end is closed as well (east end of the southern walk)."


@house("Town_BoxRail_2", (2, 1.07, .1), 300, centre=False)
def boxrail(r):
    """Not in the plan: closes the walk between two houses (gaps x 54..56 and 68..70)."""
    for x in (-.95, 0, .95):
        s(r, (x, .0, 0), (x, 1.0, 0), .07, "iron")
    for y, w_ in ((1.02, .1), (.56, .05)):
        s(r, (-1, y, 0), (1, y, 0), w_, "hazard" if y > 1 else "iron")
    s(r, (-1, .12, 0), (1, .12, 0), .05, "hazard", .2)
    col(r, "Rail", (2, 1.05, .1), (0, .52, 0))


@house("Town_BoxBridge_6", (6, 1.1, 2.3), 1500, centre=False, deep=True)
def boxbridge(r):
    """Bridge along x, painted by the school. y 0 = the walk."""
    K = ("red", "banana", "teal", "white", "coral", "sky")
    flat(r, [(rect(-3 + i * .5, -3 + i * .5 + .5, -1.05, 1.05), K[i % 6]) for i in range(12)], .0)
    b(r, (5.98, .1, 2.08), (0, -.06, 0), "wood_d", 0)
    for e in (-1, 1):
        z = e * 1.08
        s(r, (-3, -.2, z), (3, -.2, z), .12, "rust", .26)
        for i in range(6):
            x = -2.96 + i * 1.0
            s(r, (x, -.1, z), (x, 1.05, z), .07, "iron")
            s(r, (x, .05, z), (x + 1.0, 1.0, z), .04, "iron")
        s(r, (-3, 1.05, z), (3, 1.05, z), .1, "hazard")
        s(r, (-3, .12, z), (3, .12, z), .05, "hazard", .16)
        col(r, "Rail", (6, 1.1, .12), (0, .54, z))
        for i in range(6):                                                                             # pennants
            x = -2.7 + i * 1.0
            hold(skin(r, [([(x, 1.0, z + e * (.06 + .01 * q)), (x + .5, 1.0, z + e * (.06 + .01 * q)), (x + .25, .56, z + e * (.06 + .01 * q))], K[(i * 2 + 1) % 6], (0, 0, e if q else -e)) for q in (0, 1)]))
        s(r, (0, -4.0, z), (0, -.3, z), .16, "rust")
        s(r, (0, -1.4, z), (1.3, -.32, z), .1, "rust")
        s(r, (0, -1.4, z), (-1.3, -.32, z), .1, "rust")
        col(r, "Post", (.3, 3.6, .3), (0, -2.1, z))
    s(r, (0, -3.4, -1.08), (0, -.7, 1.08), .08, "iron")
    s(r, (0, -3.4, 1.08), (0, -.7, -1.08), .08, "iron")
    col(r, "Deck", (6, .28, 2.1), (0, -.14, 0))
    NOTES["Town_BoxBridge_6"] = "y 0 = the walk, place it at 4.0. Along x, 2.0 m clear between the railings. Posts at x 0 down to the ground (-4)."


@house("Town_BoxStair", (3.4, 5.05, 6), 2600, centre=False)
def boxstair(r):
    """Foot at -z, rises 4 m to +z. As wide as a street and yellow, nobody can say he did not see it."""
    st = pivot(r, "Stair")
    n, W2, Z0, d, k = 16, 1.5, -3.0, 6 / 16, .25
    F = []
    for i in range(n):
        z, y = Z0 + i * d, i * k
        lo = .02 if i == 0 else y
        F += [([(-W2, lo, z), (W2, lo, z), (W2, y + k, z), (-W2, y + k, z)], ("teal", "teal_d")[i % 2], (0, 0, -1)),
              ([(-W2, y + k, z + .1), (W2, y + k, z + .1), (W2, y + k, z + d), (-W2, y + k, z + d)], "wood" if i % 2 else "wood_d", (0, 1, 0)),
              ([(-W2, y + k, z), (W2, y + k, z), (W2, y + k, z + .1), (-W2, y + k, z + .1)], "hazard", (0, 1, 0)),
              ([(-W2, y + k - .07, z - .012), (W2, y + k - .07, z - .012), (W2, y + k, z - .012), (-W2, y + k, z - .012)], "hazard", (0, 0, -1))]
    F.append(([(-W2, 0, Z0 + .3), (W2, 0, Z0 + .3), (W2, 3.72, 3.0), (-W2, 3.72, 3.0)], "iron", (0, -1, .4)))
    skin(st, F)
    for e in (-1, 1):                                                                                  # painted stringers: a wave with a fish on every third step
        x = e * (W2 + .05)
        P = [(x, .02, Z0), (x, .42, Z0), (x, 4.12, 2.62), (x, 4.12, 3.0), (x, 3.55, 3.0), (x, .02, Z0 + .52)]
        hold(extr_x(st, P, .1, "hazard"))
        w = Wall(st, (x + e * .05, 3), (x + e * .05, -3)) if e < 0 else Wall(st, (x + e * .05, -3), (x + e * .05, 3))
        for i in range(5):
            z = -2.2 + i * 1.1
            a, y = (-z if e < 0 else z), (z - Z0) / 1.5 + .06
            hold(w.poly(fishy(a, y, .62, (1 if e < 0 else -1), .46), .014, ("red", "white", "teal", "coral", "white")[i]))
        for i in range(6):
            z = -2.95 + i * 1.17
            y = (z - Z0) / 1.5
            s(st, (x, y + .1, z), (x, y + 1.05 + .1, z), .07, "iron")
        for h_, w_ in ((1.1, .11), (.65, .05)):
            s(st, (x, h_ + .03, -2.95), (x, h_ + 3.93, 2.9), w_, "hazard" if h_ > 1 else "iron")
        for z, y in ((2.4, 3.3), (.4, 1.95)):
            s(st, (x, .02, z), (x, y, z), .16, "rust")
        s(st, (x, .1, .4), (x, 3.2, 2.4), .08, "iron")
    ang = math.degrees(math.atan2(4, 6))
    L = math.hypot(4, 6)
    nv = Vector((0, math.cos(math.radians(ang)), -math.sin(math.radians(ang))))
    for nm, x, w_, u, v in (("Ramp", 0, 3.0, -.25, 0), ("Side_Stair", -W2 - .05, .1, -.3, 1.0), ("Side_Stair", W2 + .05, .1, -.3, 1.0)):
        ca = math.cos(math.radians(ang))
        mid = Vector((x, 2, 0)) + nv * ((u + v) / 2 * ca)
        bev.box("COL_" + nm, (w_, (v - u) * ca, L), tuple(mid), m("concrete"), r, bevel=0, rot=(-ang, 0, 0))
    for z0, z1, h_ in ((-.6, 1.2, 1.1), (1.2, 3.0, 2.3)):
        col(r, "Stair_Below", (3.0, h_, z1 - z0), (0, h_ / 2, (z0 + z1) / 2))
    NOTES["Town_BoxStair"] = "Foot at z -3 on the ground, top at z 3 on 4.0; 3.0 m clear between the stringers. 33.7 degrees."


# ================================================================ factory and fruit hall

def can(r, at, R=.11, h=.16, key="steel", band="red", yaw=0, side=False):
    """Tin with a painted band."""
    hold(rev(r, [(0, R), (h * .7, R), (h, R), (h + .001, 0)], at, key + " " + band, 6, lambda k, i: 1 if k == 0 else 0, rot=(90, yaw, 0) if side else None))


def heap(r, x, z, R, h, seed, n=70, keys=("steel", "white", "steel_l"), bands=("red", "teal", "banana")):
    """Mountain of cans: a faceted core, single cans on it."""
    g = random.Random(seed)
    m_ = 11
    prof = [(1.0, 0), (.8, .3), (.52, .68), (.22, .95)]
    rr = [[(x + math.cos(2 * math.pi * i / m_) * R * q * g.uniform(.9, 1.08), .02 + h * t, z + math.sin(2 * math.pi * i / m_) * R * q * g.uniform(.9, 1.08)) for i in range(m_)] for q, t in prof]
    stack(r, rr, "steel_d steel steel_l", lambda k, i: g.choice((0, 1, 1, 2)))
    for i in range(n):
        a, q = g.uniform(0, 6.28), math.sqrt(g.random()) * 1.02
        t = 0
        for (q0, t0), (q1, t1) in zip(prof, prof[1:]):
            if q1 <= q <= q0:
                t = t0 + (t1 - t0) * (q0 - q) / (q0 - q1)
        if q < .22:
            t = .95
        can(r, (x + math.cos(a) * R * q, .02 + h * t - .03, z + math.sin(a) * R * q), g.uniform(.13, .19), g.uniform(.18, .26), g.choice(keys), g.choice(bands), g.uniform(0, 360), g.random() < .55)
    for q, hh in ((.86, .35), (.55, .8)):
        col(r, "Heap", (R * 1.45 * q, h * hh, R * 1.45 * q), (x, h * hh / 2, z))
        col(r, "Heap", (R * 1.45 * q, h * hh, R * 1.45 * q), (x, h * hh / 2, z), 45)


def belt(r, x0, z0, x1, z1, y=.95, w=.9, key="iron", cans=0, seed=1):
    """Conveyor between two points with rollers and legs."""
    A, D = Vector((x0, 0, z0)), Vector((x1, 0, z1))
    L = (D - A).length
    yaw = math.degrees(math.atan2(-(D - A).z, (D - A).x))
    p = spot(r, (x0 + x1) / 2, (z0 + z1) / 2, yaw)
    b(p, (L, .1, w - .16), (0, y, 0), key, 0)
    for e in (-1, 1):
        b(p, (L + .06, .2, .08), (0, y, e * (w / 2 - .04)), "hazard", 0)
    n = max(2, round(L / 1.8))
    for i in range(n):
        x = -L / 2 + .25 + (L - .5) * i / (n - 1)
        for e in (-1, 1):
            bx(p, (.1, y - .06, .1), (x, (y - .06) / 2 + .01, e * (w / 2 - .05)), "steel_d")
        bx(p, (.08, .08, w - .14), (x, .3, 0), "steel_d")
    g = random.Random(seed)
    for i in range(cans):
        x = -L / 2 + .3 + (L - .6) * (i + g.uniform(.2, .8)) / cans
        can(p, (x, y + .045, g.uniform(-.18, .18)), .14, .2, "steel_l", ("red", "red", "teal")[i % 3])
    col(r, "Belt", (L, y + .1, w), ((x0 + x1) / 2, (y + .1) / 2, (z0 + z1) / 2), yaw)
    return p


@house("Town_Factory", (24, 9.8, 30), 17000, centre=False, swap=dict(concrete_l="white", steel_d="steel", iron="black", wood_l="wood", red_d="red", cream="white", teal_l="teal", rust_d="rust", sky="ice"))
def factory(r):
    """Three Sardines. The line ran for forty years and never stopped, until somebody opened a can and it was empty. So were all the others."""
    top, fl = group(r, "Roof"), group(r, "Floor")
    lit, room, neon_ = group(r, "Light_Hall"), group(r, "Light_Cold"), sign_group(r)
    X, Z, H, T = 11.6, 14.55, 5.2, .36
    g = random.Random(3)
    flat(fl, tiles(-X, X, -Z, Z, 8, 10, lambda i, j: "concrete" if (i * 3 + j * 7) % 5 else "concrete_d"))
    flat(fl, [(rect(-X, X, -11.7, -11.5), "hazard"), (rect(-1.6, -1.4, -11.5, 13.9), "hazard"), (rect(-8.2, -3.8, -15.0, -Z), "concrete"), (rect(-12.0, -X, -4.0, -.8), "concrete"), (rect(X, 12.0, -6.2, -3.8), "concrete"), (rect(-6.6, -3.4, Z, 15.0), "concrete")], .034)
    h = Shell(r, -X, X, -Z, Z, H, T, "white white mint", S=[(-8.0, -4.0, 0, 3.4), (-2.0, 2.0, 2.0, 3.6), (4.6, 9.6, 2.0, 3.6)], W=[(-3.9, -.9, 0, 3.2), (3.5, 8.0, 2.0, 3.6), (-12.0, -6.5, 2.0, 3.6)], E=[(-6.1, -3.9, 0, 2.8)], N=[(-6.5, -3.5, 0, 3.2)], colh=4)
    h.plinth(.8, .14, "blue")
    for q in "SWNE":
        h.clad(q, 1.12, H, .7, .1, "ice", d=.07)
        o = h.out(q)
        o.box(0, H - .3, o.L + T, .6, .08, "blue", .0)
    for q, k in (("S", 0), ("W", 0), ("E", 0), ("N", 0)):
        h.door(q, k, "hazard", .26)
    for q, k in (("S", 1), ("S", 2), ("W", 1), ("W", 2)):
        h.glass(q, k, "blue", "glass", 4, 1)

    # ---- saw-tooth roof: glass to the south, tin to the north
    n, d = 5, (2 * Z + .5) / 5
    for i in range(n):
        z0 = -Z - .25 + i * d
        y0, y1 = H + .02, H + 1.75
        x0, x1 = -X - .25, X + .25
        F = [([(x0, y1, z0 + .5), (x1, y1, z0 + .5), (x1, y0 + .12, z0 + d), (x0, y0 + .12, z0 + d)], "blue", (0, 1, 1)),
             ([(x0, y0, z0), (x0, y1, z0 + .5), (x0, y0 + .12, z0 + d), (x0, y0, z0 + d)], "white", (-1, 0, 0)), ([(x1, y0, z0), (x1, y1, z0 + .5), (x1, y0 + .12, z0 + d), (x1, y0, z0 + d)], "white", (1, 0, 0)),
             ([(x0, y0, z0), (x1, y0, z0), (x1, y0, z0 + d), (x0, y0, z0 + d)], "concrete_d", (0, -1, 0))]
        m_ = 14
        for k in range(m_):
            a, e = x0 + (x1 - x0) * k / m_, x0 + (x1 - x0) * (k + 1) / m_
            F.append(([(a, y0, z0), (e, y0, z0), (e, y1, z0 + .5), (a, y1, z0 + .5)], ("glass", "ice", "glass", "teal")[(k * 3 + i * 5) % 7 % 4], (0, .3, -1)))
        hold(skin(top, F))
        for k in range(m_ + 1):
            a = x0 + (x1 - x0) * k / m_
            hold(s(top, (a, y0, z0 - .02), (a, y1, z0 + .48), .09, "white"))
        for k in range(1, 8):
            a = x0 + (x1 - x0) * k / 8
            hold(s(top, (a, y1 + .02, z0 + .55), (a, y0 + .16, z0 + d - .1), .08, "blue_d", .07))
        hold(s(top, (x0 - .05, y1 + .03, z0 + .48), (x1 + .05, y1 + .03, z0 + .48), .2, "white"))
    # ---- the can: opened, three sardines tucked in, key and rolled lid
    cx, cz, yb = -1.0, -2.0, H + 1.7
    for x in (cx - 4, cx + 4):
        for z in (cz - 2.0, cz + 2.4):
            b(top, (.4, 1.9, .4), (x, yb - .8, z), "black", 0)
    O = lambda hx, hz, R, y: [(cx + sx * (hx - R) + math.cos(math.radians(a)) * R, y, cz + sz * (hz - R) + math.sin(math.radians(a)) * R) for sx, sz, a0 in ((1, -1, -90), (1, 1, 0), (-1, 1, 90), (-1, -1, 180)) for a in (a0, a0 + 45, a0 + 90)]
    hold(stack(top, [O(5.5, 3.3, 1.2, yb), O(5.5, 3.3, 1.2, yb + .18), O(5.4, 3.2, 1.15, yb + .2), O(5.4, 3.2, 1.15, yb + 1.05), O(5.6, 3.4, 1.25, yb + 1.08), O(5.6, 3.4, 1.25, yb + 1.25), O(5.25, 3.05, 1.1, yb + 1.25), O(5.25, 3.05, 1.1, yb + .8)], "steel red hazard white", lambda k, i: {0: 0, 1: 0, 2: 1, 3: 0, 4: 0, 5: 3, 6: 0, 7: 2, -1: 0}.get(k, 0), (True, True)))
    for i in range(3):
        z = cz - 1.95 + i * 1.95
        hold(fish(top, (cx - .1 + .25 * (i % 2), yb + 1.25, z), 9.2, "white fish", 0 if i != 1 else 180, h=.2, w=.19))
        e = -1 if i != 1 else 1
        for sz in (-1, 1):
            hold(ball(top, (cx + e * 3.75, yb + 1.75, z + sz * .42), .24, "white", 8))
            hold(ball(top, (cx + e * 3.9, yb + 1.86, z + sz * .5), .14, "black", 6))
    hold(rev(top, [(-3.1, .62), (3.1, .62)], (cx + 5.5, yb + 1.75, cz), "white steel", 10, lambda k, i: i % 2, rot=(90, 0, 0)))
    hold(s(top, (cx + 5.5, yb + 1.75, cz - 3.0), (cx + 5.5, yb + 1.75, cz - 4.3), .16, "hazard"))
    hold(hoop(top, .5, .13, (cx + 5.5, yb + 1.75, cz - 4.4), "hazard", 10, 5))
    for x, z in ((8.6, 9.5), (8.6, 6.5)):                                                        # chimneys
        c(top, .55, 3.2, (x, H + 2.4, z), "coral", 10, r2=.46)
        c(top, .5, .5, (x, H + 3.5, z), "white", 10)
    f = Wall(top, (-X, -Z - T / 2), (X, -Z - T / 2))
    f.box(4.2, H - .05, 13.6, 1.25, .24, "red", .16)
    neon(Wall(neon_, (-X, -Z - T / 2), (X, -Z - T / 2)), "THREE SARDINES", 4.2, H - .42, .66, "glow_amber", .27, .17, 1.45)
    # ---- 1. intake: a steel basin in the north west, a screw lifts the catch out
    b(r, (4.4, 1.3, 3.0), (-9.0, .67, 11.8), "steel blue steel", 0)
    skin(r, [([(x, 1.332, z) for x, z in rect(-11.0, -7.0, 10.5, 13.1)], "ice", (0, 1, 0))])
    for i in range(16):
        hold(fish(r, (g.uniform(-10.7, -7.3), 1.4, g.uniform(10.8, 12.8)), .7, ("fish blue", "teal blue", "salmon red")[i % 3], g.uniform(0, 360), h=.3, w=.3))
    col(r, "Basin", (4.4, 1.5, 3.0), (-9.0, .75, 11.8))
    p = belt(r, -9.0, 10.1, -9.0, 5.4, .95, .9, "black", 0)
    for i in range(8):
        hold(fish(r, (-9.0 + g.uniform(-.1, .1), 1.05, 9.8 - i * .55), .62, "fish blue", 90 + g.uniform(-25, 25), h=.3, w=.3))
    # 2. the cooker: a red drum with a chimney and dials
    hold(rev(r, [(-1.4, 0), (-1.4, 1.0), (-1.2, 1.15), (1.2, 1.15), (1.4, 1.0), (1.4, 0)], (-9.0, 1.6, 4.0), "red hazard", 14, lambda k, i: 1 if k in (1, 3) else 0, rot=(90, 0, 0)))
    for z in (3.0, 5.0):
        b(r, (2.0, .7, .3), (-9.0, .36, z), "black", 0)
    c(r, .3, 1.5, (-9.0, 3.4, 4.0), "steel", 9)
    c(r, .42, .16, (-9.0, 4.2, 4.0), "hazard", 9)
    q = Wall(r, (-10.2, 5.2), (-10.2, 2.8))
    q.disc(0, 1.7, .4, .06, "white", 10, .3)
    q.bar(0, 1.7, .2, 1.95, .06, "red", .08, .04)
    col(r, "Cooker", (2.4, 2.8, 2.9), (-9.0, 1.4, 4.0))
    belt(r, -9.0, 2.5, -9.0, -.2, .95, .9, "black", 3)                                          # ends before the western gate
    # 3. the filler: a carousel with twelve nozzles, in the middle of the hall
    x, z = 3.2, -2.4
    c(r, 1.7, .9, (x, .47, z), "steel", 16)
    c(r, 1.82, .12, (x, .96, z), "hazard", 16)
    c(r, .6, 2.3, (x, 2.1, z), "blue", 10)
    hold(rev(r, [(0, 1.5), (.3, 1.5), (.75, .95), (1.1, .9), (1.1, .7)], (x, 2.5, z), "red red steel", 12, lambda k, i: 0 if (i // 2) % 2 else 1))
    for i in range(12):
        t = i * math.pi / 6
        ex, ez = x + math.cos(t) * 1.3, z + math.sin(t) * 1.3
        s(r, (ex, 2.55, ez), (ex, 1.5, ez), .1, "steel_l")
        can(r, (ex, 1.02, ez), .19, .26, "steel_l", "red")
    col(r, "Filler", (3.0, 3.2, 3.0), (x, 1.6, z))
    col(r, "Filler", (3.0, 1.0, 3.0), (x, .5, z), 45)
    # 4. the line out of it: east, round the corner, south, past the lids and the labels, into the boxes
    belt(r, 5.0, -2.4, 9.4, -2.4, .95, .9, "black", 9, 7)
    belt(r, 3.2, -4.2, 3.2, -10.4, .95, .9, "black", 13, 9)
    b(r, (1.5, 1.5, 1.4), (3.2, 1.9, -7.0), "teal", 0)
    for e in (-1, 1):
        b(r, (.22, 1.3, 1.3), (3.2 + e * .64, .66, -7.0), "teal", 0)
    q = Wall(r, (2.45, -6.3), (2.45, -7.7))
    q.quad(0, 2.0, 1.1, .7, .014, "white")
    for i in range(3):
        q.poly(fishy(-.05, 1.78 + i * .22, .7, 1, .3), .028, "blue")
    q = Wall(r, (2.45, -7.7), (3.95, -7.7))
    q.text("LIDS", 0, 1.8, .3, "white", .02, .22, 1.5)
    col(r, "Lids", (1.6, 2.6, 1.5), (3.2, 1.3, -7.0))
    for i, (bx_, bz, k) in enumerate(((5.0, -9.0, 3), (6.3, -9.2, 2), (5.6, -10.4, 2), (7.6, -9.4, 1))):       # boxes for shipping
        for j in range(k):
            q = spot(r, bx_, bz, g.uniform(-9, 9), .02 + j * .72)
            b(q, (1.05, .7, .9), (0, .35, 0), "wood", 0)
            Wall(q, (-.5, -.45), (.5, -.45)).poly(fishy(0, .36, .66, 1, .4), .014, "red")
            hold(b(q, (1.07, .03, .16), (0, .695, 0), "banana", 0))
        col(r, "Boxes", (1.15, .72 * k, 1.0), (bx_, .36 * k, bz))
    # ---- the cold room in the north east, its door stands open, breath of ice on the floor
    cold = group(r, "Inner_Cold")
    xw, zs = 2.4, 5.0
    for w, L_, holes, nm in ((Wall(cold, (xw, Z - .2), (xw, zs)), Z - .2 - zs, (), "W"), (Wall(cold, (xw, zs), (X - .2, zs)), X - .2 - xw, [(-2.9, -.9, 0, 2.5)], "S")):
        w.solid(None, -L_ / 2, L_ / 2, 3.3, .3, "white ice ice", holes, None, tones=(0, 1, 2))
        for a0, a1 in _gaps(-L_ / 2, L_ / 2, [(x0 - .12, x1 + .12) for x0, x1, _, _ in holes]):
            w.box((a0 + a1) / 2, .3, a1 - a0, .16, .06, "blue", .16)
            w.box((a0 + a1) / 2, 2.9, a1 - a0, .16, .06, "blue", .16)
            m0 = w.at((a0 + a1) / 2, 1.6)
        for a0, a1 in _gaps(-L_ / 2, L_ / 2, [(x0, x1) for x0, x1, _, _ in holes]):
            col(r, "Inner_Cold", (a1 - a0, 3.2, .3), w.at((a0 + a1) / 2, 1.6), w.yaw)
        if nm == "S":
            doorway(w, w, -1.9, 2.0, 2.5, "blue", .36, .16, None)
            w.text("-20", 1.2, 1.5, .5, "blue", .17, .24)
            w.disc(3.3, 1.75, .4, .18, "red", 10)
    dr = spot(cold, 4.0 - .1, zs - .2, 100)
    flat(fl, tiles(xw + .2, X - .2, zs + .2, Z - .2, 6, 6, lambda i, j: "ice" if (i + j) % 2 else "white"), .034)
    flat(fl, [(blot(5.0, 3.7, 1.3, 3, 10), "ice"), ], .046)
    b(cold, (.16, 2.4, 1.9), (xw + .75 + .06, 1.24, zs - 1.12), "white", 0, rot_y=8)
    b(cold, (.24, 1.0, .1), (xw + .7, 1.3, zs - 1.85), "blue", 0, rot_y=8)
    for i, z in enumerate((8.0, 11.0)):                                                              # rails with tuna on hooks
        s(r, (xw + 1.2, 2.95, z), (X - .4, 2.95, z), .12, "steel")
        for e in (xw + 1.2, X - .5):
            s(r, (e, .02, z), (e, 2.95, z), .12, "steel")
        for k in range(5):
            x = xw + 2.2 + k * 1.45
            if (i, k) == (0, 2):
                continue
            s(r, (x, 2.9, z), (x, 2.6, z), .05, "black")
            hold(fish(r, (x, 1.75, z), 1.75, ("blue ice", "teal ice", "blue ice")[k % 3], rot=(0, 20 * (k % 3), 90), h=.32, w=.26))
        col(r, "Tuna", (7.6, 2.6, .5), (xw + 4.8, 1.4, z))
    for i in range(3):
        b(r, (1.0, .82, .9), (X - .9, .42 + .8 * i, 13.2), "ice", 0, rot_y=4 * i)
        if i < 2:
            b(r, (1.0, .82, .9), (X - 2.1, .42 + .8 * i, 13.3), "ice", 0, rot_y=-3 * i)
    col(r, "Ice", (2.4, 2.0, 1.2), (X - 1.5, 1.0, 13.2))
    for x in (5.0, 8.6):
        hold(b(room, (1.5, .06, .3), (x, 3.2, 9.5), "glow_jelly", 0))
        for e in (-.6, .6):
            hold(s(r, (x + e, 3.22, 9.5), (x + e, 5.1, 9.5), .03, "steel"))
    # ---- mountains of empty cans, one with a bed on it: the night watchman
    heap(r, 8.6, 1.6, 1.9, 2.5, 5, 56)
    heap(r, -4.1, 6.0, 2.3, 3.3, 8, 84)
    heap(r, 9.4, -12.4, 1.5, 1.4, 11, 34)
    # board: the days, and the foreman's desk in the south west corner
    e_ = h.inn("E")
    e_.box(9.0, 3.2, 6.2, 1.5, .1, "blue", .02)
    e_.text("DAYS WITHOUT", 9.0, 3.4, .3, "white", .08, .2, 1.45)
    e_.text("SARDINES 0", 9.0, 2.7, .3, "hazard", .08, .2, 1.45)
    table(r, -10.2, -12.9, 1.9, .9, "wood")
    chair(r, -10.2, -13.7, 180, "red", "red")
    hold(b(r, (.4, .28, .36), (-10.6, .9, -12.9), "white", 0, rot_y=20))
    can(r, (-9.7, .76, -12.8), .13, .18)
    col(r, "Desk", (1.9, .8, 1.0), (-10.2, .4, -12.9))
    for i, k in enumerate(("red", "teal", "white")):                                                       # lockers
        b(r, (.7, 1.9, .55), (.4 + i * .74, .97, -13.95), k, 0)

    col(r, "Lockers", (2.3, 1.9, .6), (1.14, .95, -13.95))
    b(r, (1.1, .16, 1.5), (-4.4, .24, -9.0), "hazard", 0, rot_y=15)                                          # hand truck with cans
    p = spot(r, -4.4, -9.0, 15, .32)
    for i in range(12):
        can(p, (-.33 + .33 * (i % 3), 0, -.5 + .34 * (i // 3)), .15, .3, "steel_l", ("red", "teal")[i % 2])
    for e in (-1, 1):
        hold(s(p, (e * .45, -.05, .7), (e * .45, .85, 1.0), .06, "black"))
        for zz in (-.5, .5):
            hold(ball(p, (e * .42, -.2, zz), .11, "black", 7))
    hold(s(p, (-.45, .85, 1.0), (.45, .85, 1.0), .07, "black"))
    col(r, "Cart", (1.2, .8, 1.7), (-4.4, .4, -9.0), 15)
    for x, z in ((-6.0, -8.5), (-6.0, 1.5), (-6.0, 9.5), (6.5, -5.0)):                                      # hall lamps hang from the roof
        s(top, (x, 4.3, z), (x, H + .1, z), .05, "black")
        hold(rev(top, [(0, .5), (.25, .2), (.3, .05)], (x, 4.1, z), "blue", 9))
        hold(c(top, .32, .04, (x, 4.09, z), "glow_window", 9))
    NOTES["Town_Factory"] = ("Doors: south x -6 (4.0 m), west z -2.4 (3.0 m), east z -5 (2.2 m), north x -5 (3.0 m); cold room: from the south x 4.9 (2.0 m), Inner_Cold x 2.4..11.4, z 5..14.4. "
                             "Free lane 4 to 5 m wide in the west, x -7.5..1. Boxes: (1.4, 13.6, 0), (3.2, 13.6, 0), (-10.9, -9.6, 270), (10.9, -8.6, 90).")


@house("Town_FruitHall", (20, 8.8, 22.6), 12000, centre=False, swap=dict(concrete_l="white", steel_d="steel", iron="steel", wood_l="wood", red_d="red", cream="white", trunk_d="trunk", vine="leaf_d", banana_d="banana", canvas="banana"))
def fruithall(r):
    """Cold store for bananas. One seed fell behind a crate, the power went out, and the rest took twenty years."""
    top, fl, crown = group(r, "Roof"), group(r, "Floor"), group(r, "Crown_Tree")
    room, neon_ = group(r, "Light_Fire"), sign_group(r)
    X, Z, H, T = 9.55, 10.5, 4.6, .34
    g = random.Random(41)
    pal = ("concrete", "concrete", "leaf", "concrete_d")
    flat(fl, tiles(-X, X, -Z, Z, 9, 10, lambda i, j: ("leaf" if math.hypot(i - 5.2, j - 5.8) < g.uniform(1.4, 3.2) else ("concrete_d" if (i * 5 + j * 3) % 7 == 0 else "concrete"))))
    flat(fl, [(rect(-6.1, -1.9, -11.0, -Z), "concrete"), (rect(-9.95, -X, -1.7, 1.7), "concrete"), (rect(-1.7, 1.7, Z, 11.0), "concrete"), (rect(X, 10.0, .4, 4.0), "leaf")], .034)
    h = Shell(r, -X, X, -Z, Z, H, T, "banana white mint", S=[(-5.9, -2.1, 0, 3.2), (3.0, 7.0, 1.6, 3.2)], W=[(-1.6, 1.6, 0, 3.0), (5.0, 8.4, 1.6, 3.2)], E=[(.5, 3.9, 0, 4.0)], N=[(-1.6, 1.6, 0, 3.0)], colh=4)
    h.plinth(.6, .12, "teal")
    for q in "SWNE":
        h.clad(q, .7, H, .9, .45, "white", t=.014)
    for q, k in (("S", 0), ("W", 0), ("N", 0)):
        h.door(q, k, "teal", .24)
    h.glass("S", 1, "teal", "leaf_d", 3, 1)
    h.glass("W", 1, "teal", "leaf_d", 2, 1)
    e_ = h.out("E")                                                                                    # the breach: torn panels, roots
    for a, y, w_, hh, t in ((-1.9 + 2.2, 3.4, .5, 1.5, 24), (1.75 + 2.2, 2.6, .5, 2.2, -14), (-.2 + 2.2, 4.1, 1.4, .5, 8)):
        hold(e_.box(a, y, w_, hh, .09, "white", .1, rot=None))
    for i in range(5):
        z = .7 + i * .7
        hold(ttube(r, [(8.6, .06, z + .2), (9.3, .16 + .2 * (i % 2), z), (9.9, .04, z - .2)], [.13, .16, .05], "trunk", 5))
    # ---- barrel roof of white and teal panels, torn open in the middle
    nx, nz = 10, 8
    hx, hz = 2.0, 2.4                                                                                    # middle of the hole
    yr = lambda x: H + .1 + 2.1 * math.cos(x / 10.1 * math.pi / 2) ** .8
    xs = [-9.95 + 19.9 * i / nx for i in range(nx + 1)]
    zs = [-10.95 + 21.9 * j / nz for j in range(nz + 1)]
    G = [[(x, yr(min(9.95, abs(x))) if abs(x) < 9.94 else H + .1, z) for z in zs] for x in xs]
    hole = {(i, j) for i in range(nx) for j in range(nz) if math.hypot((xs[i] + xs[i + 1]) / 2 - hx, (zs[j] + zs[j + 1]) / 2 - hz) < 3.3}
    F = []
    for i in range(nx):
        for j in range(nz):
            if (i, j) in hole:
                continue
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            moss = math.hypot((xs[i] + xs[i + 1]) / 2 - hx, (zs[j] + zs[j + 1]) / 2 - hz) < 5.4 and (i + j) % 2
            F.append((q, "leaf" if moss else ("teal" if j % 2 else "white"), (0, 1, 0)))
            F.append(([(x, y - .14, z) for x, y, z in q], "mint", (0, -1, 0)))
    skin(top, F)
    for (i, j) in hole:                                                                                 # rim of the hole and bent panels
        for di, dj, a, d in ((-1, 0, (i, j), (i, j + 1)), (1, 0, (i + 1, j), (i + 1, j + 1)), (0, -1, (i, j), (i + 1, j)), (0, 1, (i, j + 1), (i + 1, j + 1))):
            if (i + di, j + dj) not in hole:
                A, D = Vector(G[a[0]][a[1]]), Vector(G[d[0]][d[1]])
                hold(s(top, tuple(A), tuple(D), .16, "steel"))
                M = (A + D) / 2
                out = Vector((M.x - hx, 0, M.z - hz)).normalized()
                hold(skin(top, [([tuple(A), tuple(D), tuple(D + out * .3 + Vector((0, .75, 0))), tuple(A.lerp(D, .3) + out * .4 + Vector((0, 1.0, 0)))], "white", tuple(-out)), ([tuple(A), tuple(D), tuple(D + out * .3 + Vector((0, .75, 0))), tuple(A.lerp(D, .3) + out * .4 + Vector((0, 1.0, 0)))], "teal", tuple(out))]))
    for sg_ in (-1, 1):
        z = sg_ * 10.86
        pts = [(x, y - .02) for x, y, _ in (G[i][0] for i in range(nx + 1))]
        w = Wall(top, (-10, z), (10, z)) if sg_ < 0 else Wall(top, (10, z), (-10, z))
        P = [(x if sg_ < 0 else -x, y) for x, y in pts]
        w.plate(P + [(P[-1][0], H - .1), (P[0][0], H - .1)], -.24, .0, "teal")
        w.many([([(x0, H + .06), (x1, H + .06), (x1, y1 - .22), (x0, y0 - .22)], "white") for k, ((x0, y0), (x1, y1)) in enumerate(zip(P[1:-1], P[2:-1])) if k % 2 == 0 and abs(x0) < 8.5] if sg_ < 0 else [], .014) if sg_ < 0 else None
    # a bunch of bananas over the gate, big as a boat, and the name
    f = Wall(top, (-X, -Z - T / 2), (X, -Z - T / 2))
    f.box(4.6, H - .12, 9.0, 1.3, .3, "teal", .3)
    neon(Wall(neon_, (-X, -Z - T / 2), (X, -Z - T / 2)), "FRUIT CO", 4.6, H - .5, .7, "glow_amber", .45, .22, 1.5)
    for i in range(5):
        t = -.62 + i * .31
        pts = [(-4.0 + math.sin(t) * 2.0 * math.sin(q * .32 + .2), H + 2.1 - q * .43 + .02 * q * q, -10.95 - .55 * math.sin(q * .4) - .1 * abs(i - 2)) for q in range(7)]
        hold(ttube(top, pts, [.12, .26, .33, .35, .32, .22, .08], "banana", 6))
    hold(ball(top, (-4.0, H + 2.2, -10.9), .36, "trunk", 7))
    # ---- the tree. Buttress roots, trunk, a crown through the roof; the crown is a group that fades by itself
    tx, tz = hx, hz
    hold(ttube(r, [(tx, .0, tz), (tx - .1, 1.2, tz), (tx + .15, 2.6, tz + .1), (tx + .05, 4.2, tz)], [1.0, .74, .62, .56], "trunk", 9))
    for i in range(8):
        t = i * .785 + .3
        R = 2.0 + .7 * (i % 3)
        hold(ttube(r, [(tx + math.cos(t) * .55, 1.2, tz + math.sin(t) * .55), (tx + math.cos(t) * 1.1, .42, tz + math.sin(t) * 1.1), (tx + math.cos(t + .15) * R, .06, tz + math.sin(t + .15) * R)], [.3, .28, .08], "trunk", 5))
    col(r, "Tree", (1.7, 4.0, 1.7), (tx, 2.0, tz))
    hold(ttube(crown, [(tx + .05, 4.1, tz), (tx - .05, 5.4, tz), (tx, 6.4, tz)], [.56, .46, .3], "trunk", 8))
    for i in range(5):
        t = i * 1.257 + .5
        hold(ttube(crown, [(tx, 4.9, tz), (tx + math.cos(t) * 1.3, 5.8, tz + math.sin(t) * 1.3), (tx + math.cos(t) * 2.4, 6.4, tz + math.sin(t) * 2.4)], [.26, .2, .1], "trunk", 5))
        hold(bev.blob("p", (3.2, 1.7, 3.2), (tx + math.cos(t) * 2.3, 6.75, tz + math.sin(t) * 2.3), ms("leaf_d leaf leaf_l" if i % 2 else "leaf_d leaf_d leaf"), crown, seed=i + 70, subdiv=2, jit=.16))
    hold(bev.blob("p", (3.4, 1.8, 3.4), (tx, 7.1, tz), ms("leaf_d leaf leaf_l"), crown, seed=99, subdiv=2, jit=.16))
    for i in range(12):
        t = i * .52
        hold(ball(crown, (tx + math.cos(t) * 3.4, 6.25 + .2 * (i % 3), tz + math.sin(t) * 3.4), .24, ("coral", "banana", "pink")[i % 3], 6))
    for i in range(9):                                                                                     # lianas
        t = i * .7
        x, z = tx + math.cos(t) * 2.6, tz + math.sin(t) * 2.6
        hold(ttube(crown, [(x, 6.3, z), (x + .1, 5.0, z), (x - .05, 3.7 - .3 * (i % 3), z + .1)], [.05, .04, .03], "leaf_d", 4))
    # ---- crates of bananas, some burst, a wall of them in the west
    def crate(p, y, k, full, yaw=0):
        q = spot(p, 0, 0, yaw, y)
        b(q, (1.2, .56, .8), (0, .29, 0), k, 0)
        b(q, (1.24, .08, .84), (0, .14, 0), "white", 0)
        if full:
            for i in range(4):
                hold(ttube(q, [(-.42 + i * .26, .56, -.26), (-.38 + i * .26, .7, 0), (-.42 + i * .26, .56, .28)], [.05, .1, .04], "banana" if (i + int(y * 9)) % 3 else "leaf_l", 5))
    for i, (x, z, n_, yw) in enumerate(((-8.6, -8.6, 3, 90), (-8.6, -7.2, 2, 90), (-7.6, -8.7, 1, 80), (-8.6, 9.0, 3, 90), (-7.5, 9.6, 2, 0), (-8.6, 7.6, 2, 84), (4.6, -9.6, 3, 0), (6.0, -9.6, 3, 0), (7.4, -9.5, 2, 6), (8.6, -8.4, 1, 80), (-5.2, 9.6, 1, 8), (5.0, -7.9, 1, 14))):
        p = spot(r, x, z, yw)
        for j in range(n_):
            crate(p, .02 + j * .55, ("wood", "teal", "wood", "coral")[(i + j) % 4], j == n_ - 1, 4 * ((i + j) % 3 - 1))
        col(r, "Crates", (1.3, .57 * n_ + .1, .9), (x, (.57 * n_ + .1) / 2, z), yw)
    # weighing table with a roller belt from the gate
    p = spot(r, -3.6, -3.9, 90)
    for e in (-1, 1):
        b(p, (5.0, .16, .08), (0, .74, e * .42), "teal", 0)
        for i in range(3):
            bx(p, (.1, .68, .1), (-2.3 + i * 2.3, .35, e * .42), "steel")
    for i in range(14):
        b(p, (.12, .1, .78), (-2.34 + i * .36, .77, 0), "white", 0)
    q = spot(p, .4, 0, 0, 0)
    crate(q, .82, "coral", True)
    col(r, "Rollers", (5.0, 1.2, .95), (-3.6, .6, -3.9), 90)
    # three ripening cells along the northern wall: curtains of plastic, one glows
    cell = group(r, "Inner_Cells")
    for i, x in enumerate((3.2, 6.35)):
        w = Wall(cell, (x, 10.3), (x, 7.4))
        w.solid(None, -w.L / 2, w.L / 2, 2.7, .2, "white white banana", (), None, tones=(0, 1, 2))
        col(r, "Inner_Cell", (.2, 2.7, 2.9), (x, 1.35, 8.85))
        w = Wall(cell, (x, 7.4), (x + 3.05, 7.4))
        w.box(0, 2.6, 3.1, .3, .3, "teal", 0)
        w.text(("GREEN", "RIPE")[i], 0, 2.5, .14, "white", .164, .24)
        for k in range(7):
            if (i, k) in ((0, 2), (0, 3), (0, 4), (1, 3), (1, 4), (1, 2), (1, 5)):
                continue
            hold(w.box(-1.3 + k * .43, 1.3, .36, 2.3, .03, "ice", .02 * (k % 2)))
        for j in range(3):                                                                                   # hanging bunches
            bxx, bz = x + .75 + j * .8, 9.3
            s(r, (bxx, 2.62, bz), (bxx, 1.9, bz), .05, "trunk")
            for t in range(3):
                for u_ in range(5):
                    a = u_ * 1.257 + t * .6
                    hold(ttube(r, [(bxx + math.cos(a) * .08, 1.75 - t * .28, bz + math.sin(a) * .08), (bxx + math.cos(a) * .27, 1.72 - t * .28, bz + math.sin(a) * .27), (bxx + math.cos(a) * .32, 1.94 - t * .28, bz + math.sin(a) * .32)], [.05, .07, .03], "leaf_l" if i == 0 else "banana", 4))
        s(r, (x + .1, 2.62, 9.3), (x + 3.0, 2.62, 9.3), .08, "steel")
    # the camp of the harvesters: hammock, fire, drying slices
    for i in range(7):
        a = i * .9
        hold(ball(r, (-2.6 + math.cos(a) * .55, .1, 5.6 + math.sin(a) * .55), .17, "concrete_d", 6))
    for i in range(4):
        hold(s(r, (-2.6 + math.cos(i * 1.6) * .4, .08, 5.6 + math.sin(i * 1.6) * .4), (-2.6 - math.cos(i * 1.6) * .1, .4, 5.6), .1, "trunk"))
    hold(cone(room, (-2.6, .12, 5.6), .26, .55, "glow_amber", 6))
    col(r, "Fire", (1.3, .4, 1.3), (-2.6, .2, 5.6))
    for x, z, k, yw in ((-4.3, 5.4, "coral", 80), (-2.4, 7.4, "teal", 5)):
        hold(b(r, (.8, .1, 1.9), (x, .08, z), k, 0, rot_y=yw - 80 if x < -3 else 90))
        hold(ball(r, (x, .2, z + .75), .2, "white", 6)) if x < -3 else hold(ball(r, (x + .75, .2, z), .2, "white", 6))
    # ferns, flowers and mushrooms in the cracks
    for i, (x, z, S_) in enumerate(((4.6, 5.2, 1.0), (5.6, 1.0, 1.3), (7.7, 5.6, 1.1), (.2, -.6, .9), (8.6, -2.0, 1.2), (-.7, 4.0, .8), (7.8, -5.0, .9), (-8.7, 3.4, .8), (4.0, -1.6, .7))):
        for k in range(6):
            t = k * 1.047 + i
            d = Vector((math.cos(t), 0, math.sin(t)))
            A = Vector((x, .02, z))
            sd = Vector((-d.z, 0, d.x)) * .13 * S_
            P0, P1, P2 = A, A + d * .5 * S_ + Vector((0, .62 * S_, 0)), A + d * 1.05 * S_ + Vector((0, .34 * S_, 0))
            hold(skin(r, [([tuple(P0), tuple(P1 - sd), tuple(P1 + sd)], "leaf_l" if k % 2 else "leaf", (0, 1, 0)), ([tuple(P1 - sd), tuple(P2), tuple(P1 + sd)], "leaf_l" if k % 2 else "leaf", (0, 1, 0)), ([tuple(P0), tuple(P1 - sd), tuple(P1 + sd)], "leaf_d", (0, -1, 0)), ([tuple(P1 - sd), tuple(P2), tuple(P1 + sd)], "leaf_d", (0, -1, 0))]))
        if i % 2 == 0:
            hold(rev(r, [(0, .05), (.1, .24), (.16, .1)], (x, .5 * S_, z), ("pink", "coral", "pink", "red", "pink")[i // 2] + " banana", 7, lambda k, i_: 1 if k == 1 else 0))
    NOTES["Town_FruitHall"] = ("Doors: north x 0 (3.2 m), south x -4 (3.8 m), west z 0 (3.2 m), breach in the east z 2.2 (3.4 m). Tree at (2.0, 2.4), COL 1.7 m, Crown_Tree fades by itself. Ripening cells at the northern wall x 3.2..9.4, z 7.4..10.3, open to the south. "
                               "Light_Fire: camp fire at (-2.6, 5.6). Boxes: (8.75, 9.8, 0), (-9.0, -4.4, 270), (8.9, -6.6, 90), (-3.4, 9.9, 0).")


# ================================================================ the village on stilts: floor on 0, piles down to -1.8, all doors to -z

STILT = dict(steel_d="iron", steel="iron", wood_l="wood", concrete_l="white", red_d="red", cream="white", teal_l="teal", rust_d="rust", rope_d="rope")


def stilts(r, fl, pal, seed, X=2.95, Z=2.95):
    """Platform with joists on nine piles; the piles have weed at the water line."""
    flat(fl, planks(-X, X, -Z, Z, seed, pal, .5))
    b(r, (2 * X - .04, .16, 2 * Z - .04), (0, -.075, 0), pal[1], 0)
    for x in (-2.6, 0, 2.6):
        s(r, (x, -.24, -Z + .05), (x, -.24, Z - .05), .16, "wood_d", .2)
        for z in (-2.6, 0, 2.6):
            c(r, .13, 1.65, (x, -.975, z), "trunk", 6)
            c(r, .155, .3, (x, -1.25, z), "algae", 6)
    for z in (-2.6, 2.6):
        s(r, (-2.6, -1.3, z), (0, -.4, z), .08, "trunk")
        s(r, (2.6, -1.3, z), (0, -.4, z), .08, "trunk")
    col(r, "Floor", (2 * X, .3, 2 * Z), (0, -.13, 0))


def hut(r, key, S, W, clad_key, H=2.5, x=2.62, z0=-2.3, z1=2.62, N=(), E=()):
    h = Shell(r, -x, x, z0, z1, H, .16, key, S=S, W=W, N=N, E=E)
    for q in "SWNE":
        h.clad(q, .06, H, .36, .05, clad_key, t=.014)
    return h


@house("Town_StiltA", (6, 5, 6), 5000, centre=False, deep=True, swap=STILT)
def stilt_a(r):
    """Old Bao fishes through the hole in his floor. He says it is the warmest place to do it."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    stilts(r, fl, ("wood", "wood_d", "wood"), 101)
    h = hut(r, "sky white canvas", [(-.5, 1.3, 0, 2.1)], [(-.9, .9, 1.05, 1.95)], "blue")
    h.door("S", 0, "white", .14)
    h.glass("W", 0, "white", "glass", 1, 1, fw=.08)
    gable(top, -2.7, 2.7, -2.4, 2.7, 2.5, 4.5, ("blue", "blue", "sky", "white"), 5, 8, 7, over=.26, T=.16, wall="sky", trim="white")
    s(top, (1.7, 3.2, 1.5), (1.7, 4.75, 1.5), .26, "iron")
    c(top, .22, .1, (1.7, 4.8, 1.5), "iron", 8)
    # the hole, a stool, a line into the water
    flat(fl, [(disc(-1.2, -.7, .62, 10), "white")], .034)
    flat(fl, [(disc(-1.2, -.7, .5, 10), "blue_d")], .046)
    flat(fl, [(disc(-1.15, -.75, .22, 8), "teal")], .058)
    stool(r, -1.2, .35, .42, "red", "wood_d")
    hold(s(r, (-1.3, .5, .3), (-1.2, 1.5, -.75), .04, "wood"))
    hold(s(r, (-1.2, 1.5, -.75), (-1.2, .06, -.75), .012, "white"))
    hold(ball(r, (-1.2, .12, -.75), .06, "red", 6))
    col(r, "Hole", (1.1, .3, 1.1), (-1.2, .15, -.7))
    bed(r, -1.9, 1.55, 0, "red", "wood_d", .95, 1.9, messy=10)
    col(r, "Bed", (1.0, .7, 1.95), (-1.9, .35, 1.55))
    b(r, (.7, .75, .6), (1.7, .4, 1.9), "iron", 0)                                          # stove with a kettle
    Wall(r, (1.35, 1.6), (2.05, 1.6)).quad(0, .42, .34, .26, .014, "glow_amber")
    c(r, .11, 1.7, (1.7, 1.6, 2.05), "iron", 7)
    hold(rev(r, [(0, .15), (.16, .16), (.24, .05)], (1.7, .78, 1.75), "teal", 8))
    col(r, "Stove", (.7, 1.0, .6), (1.7, .5, 1.9))
    n = h.inn("N")
    for i in range(4):                                                                         # rods
        hold(n.bar(-.3 + i * .22, .2, -.15 + i * .28, 2.3, .04, ("wood", "red", "wood", "teal")[i], .08))
    e_ = h.inn("E")
    e_.box(-.6, 1.5, 2.2, .05, .26, "wood", .13)
    bottles(r, -.1, 1.6, 1.525, 2.42, 6, ("teal", "red", "white"), .3, (.14, .24), "z")
    for i in range(3):                                                                          # dried fish on a string
        hold(e_.plate(fishy(-1.3 + i * .6, 1.1, .46, 1, .36), .04, .07, ("wood", "rust", "wood")[i]))
    hold(s(r, (.3, 2.0, .6), (.3, 4.1, .6), .03, "iron"))
    hold(rev(r, [(0, .24), (.16, .1), (.2, .03)], (.3, 1.95, .6), "white", 7))
    hold(c(lit, .15, .05, (.3, 1.93, .6), "glow_window", 7))
    # outside: buoys on the southern wall, a chair to look at nothing
    o = h.out("S", False)
    for i, (a, y, k) in enumerate(((-2.2, .8, "red"), (-1.75, .5, "banana"), (2.3, .7, "white"))):
        hold(ball(r, o.at(a, y, .17), .17, k, 7))
    NOTES["Town_StiltA"] = "Angler. Door: south x 0.4 (1.8 m). Boxes: (2.1, -1.6, 90), (.4, 2.2, 0)."


@house("Town_StiltB", (6, 5, 6), 5400, centre=False, deep=True, swap=STILT)
def stilt_b(r):
    """The crab woman. Her roof is a tank cut in half, her pot has not been cold since the spring tide."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    stilts(r, fl, ("wood_d", "wood", "rust"), 102)
    h = hut(r, "red coral white", [(-1.4, .4, 0, 2.1), (1.0, 2.1, 1.05, 1.9)], [(-.8, 1.0, 1.05, 1.95)], "coral", 2.3)
    h.door("S", 0, "banana", .14)
    h.glass("S", 1, "banana", "glass", 1, 0, fw=.08)
    h.glass("W", 0, "banana", "glass", 1, 1, fw=.08)
    n_, m_ = 7, 9
    G = [[(-2.95 + 5.9 * i / n_, 2.33 + 2.1 * math.sin(math.pi * j / m_), .15 - math.cos(math.pi * j / m_) * 2.8) for j in range(m_ + 1)] for i in range(n_ + 1)]
    F = []
    for i in range(n_):
        for j in range(m_):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            F.append((q, "banana" if i == 2 else ("teal" if (i, j) in ((5, 3), (4, 6)) else ("rust", "coral")[(i + j) % 2 if i % 3 else 0]), (0, 1, (j - 4) * .3)))
    hold(skin(top, F))
    for x, sg_ in ((-2.95, -1), (2.95, 1)):
        P = [(x, y, z) for _, y, z in G[0]]
        hold(skin(top, [(P, "red", (sg_, 0, 0)), (P, "white", (-sg_, 0, 0))]))
        for a, d in zip(G[0], G[0][1:]):
            hold(s(top, (x, a[1], a[2]), (x, d[1], d[2]), .1, "banana"))
        w = Wall(top, (x, 3), (x, -3)) if sg_ < 0 else Wall(top, (x, -3), (x, 3))
        w.disc(0, 3.25, .42, .03, "white", 12)
        w.disc(0, 3.25, .33, .044, "glass", 12)
    # a crab on the roof, painted by a child: she let it stay
    hold(rev(top, [(-.1, .3), (.1, .62), (.34, .5), (.45, 0)], (.9, 4.2, -.5), "red", 9))
    for e in (-1, 1):
        hold(s(top, (.9 + e * .55, 4.35, -.6), (.9 + e * 1.0, 4.35, -1.05), .12, "red"))
        hold(ball(top, (.9 + e * 1.05, 4.38, -1.15), .22, "coral", 6))
        hold(s(top, (.9 + e * .16, 4.5, -.85), (.9 + e * .18, 4.8, -.95), .05, "red"))
        hold(ball(top, (.9 + e * .18, 4.83, -.95), .1, "white", 6))
        for q in range(3):
            hold(s(top, (.9 + e * .5, 4.3, -.45 + q * .25), (.9 + e * 1.1, 4.0, -.4 + q * .35), .08, "coral"))
    # the pot on its fire, crabs on the edge, stacked pots
    hold(rev(r, [(0, .62), (.36, .62), (.36, .5), (0, .5)], (.9, .02, .9), "concrete", 10, closed=True))
    hold(c(lit, .42, .1, (.9, .1, .9), "glow_amber", 8))
    hold(rev(r, [(.3, .3), (.42, .56), (.95, .62), (1.02, .68), (1.02, .56), (.9, .54)], (.9, .02, .9), "iron", 12))
    skin(r, [([(x, .93, z) for x, z in disc(.9, .9, .55, 12)], "coral", (0, 1, 0))])
    for t in (.4, 2.4, 4.4):
        hold(b(r, (.26, .12, .2), (.9 + math.cos(t) * .3, .99, .9 + math.sin(t) * .3), "red", 0, rot_y=t * 57))
    col(r, "Pot", (1.4, 1.1, 1.4), (.9, .55, .9))
    for i, (x, y, z) in enumerate(((-2.1, 0, 2.0), (-1.3, 0, 2.1), (-1.75, .455, 2.05), (-2.15, 0, 1.25))):   # crab pots: frame with net
        b(r, (.7, .46, .55), (x, y + .27, z), "wood", 0, rot_y=6 * i - 8)
        q = spot(r, x, z, 6 * i - 8, y + .27)
        for w in (Wall(q, (-.35, -.275), (.35, -.275)), Wall(q, (-.35, .275), (-.35, -.275))):
            w.many([(rc(a, b_, .26 * w.L / .7, .17), "iron") for a in (-w.L * .24, w.L * .24) for b_ in (-.1, .1)], .014)
    col(r, "Pots", (1.6, 1.0, 1.4), (-1.8, .5, 1.75))
    table(r, 2.0, -.8, .8, 1.5, "white")
    for i in range(3):
        hold(b(r, (.24, .1, .18), (2.0, .81, -1.25 + i * .42), "coral", 0, rot_y=i * 50))
    col(r, "Table", (.8, .8, 1.5), (2.0, .4, -.8))
    e_ = h.inn("E")
    for i in range(4):
        e_.disc(-1.0 + i * .75, 1.7, .2 + .04 * (i % 2), .05, ("iron", "brass", "iron", "teal")[i], 9)
        e_.bar(-1.0 + i * .75, 1.7, -1.0 + i * .75, 2.1, .05, "wood_d", .05)
    p = spot(r, -2.0, -1.3, 260)
    chair(p, 0, 0, 0, "wood", "banana")
    lamp(r, lit, -.8, 1.85, -.4, 4.4, "banana")
    NOTES["Town_StiltB"] = "Crab kitchen. Door: south x -0.5 (1.8 m). Boxes: (1.95, 2.15, 0), (-2.2, .1, 270)."


@house("Town_StiltC", (6, 5, 6), 5400, centre=False, deep=True, swap=STILT)
def stilt_c(r):
    """Radio Lagoon. One listener is certain: she sends him batteries."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Radio")
    stilts(r, fl, ("wood", "wood_d"), 103)
    h = hut(r, "teal teal white", [(-2.0, -.2, 0, 2.1), (.6, 2.1, 1.05, 1.9)], [(-.9, 1.1, 1.05, 1.95)], "teal_d", 2.4)
    h.door("S", 0, "white", .14)
    h.glass("S", 1, "white", "glow_window", 1, 0, fw=.08)
    h.glass("W", 0, "white", "glass", 1, 1, fw=.08)
    g = random.Random(6)
    A, E = [(x, 2.42, z) for x, z in rect(-2.96, 2.96, -2.7, 2.96)], [(x, 3.45, z) for x, z in rect(-1.1, 1.1, -.95, 1.2)]
    F = []
    for i in range(4):                                                                         # hipped tin roof, a flat top for the masts
        a, d, u, v = Vector(A[i]), Vector(A[(i + 1) % 4]), Vector(E[i]), Vector(E[(i + 1) % 4])
        out = ((0, .5, -1), (1, .5, 0), (0, .5, 1), (-1, .5, 0))[i]
        for k in range(6):
            for j in range(2):
                P = lambda s_, t_: tuple(a.lerp(d, s_).lerp(u.lerp(v, s_), t_))
                F.append(([P(k / 6, j / 2), P((k + 1) / 6, j / 2), P((k + 1) / 6, (j + 1) / 2), P(k / 6, (j + 1) / 2)], ("coral", "red", "coral", "white")[(k * 3 + j + i) % 4 if g.random() < .8 else 0], out))
    F += [(E, "white", (0, 1, 0)), (A, "wood", (0, -1, 0))]
    hold(skin(top, F))
    for i in range(4):
        hold(s(top, A[i], E[i], .1, "white"))
        hold(s(top, A[i], A[(i + 1) % 4], .14, "white"))
    for x, z, h_ in ((-.5, .2, 1.5), (.6, .6, 1.2)):
        s(top, (x, 3.4, z), (x, 3.45 + h_, z), .07, "iron")
        for q in range(3):
            s(top, (x - .5 + .12 * q, 3.45 + h_ - .15 - q * .3, z), (x + .5 - .12 * q, 3.45 + h_ - .15 - q * .3, z), .04, "iron")
    hold(rev(top, [(0, .05), (.1, .35), (.26, .55)], (.55, 3.9, -.5), "white", 10, rot=(-38, 48, 0)))
    s(top, (.55, 3.42, -.5), (.55, 3.95, -.5), .08, "iron")
    hold(ball(pivot(pivot(r, "Roof_Mast"), "Light_Mast"), (-.5, 4.96, .2), .08, "glow_red", 6))
    # the desk with three sets, a microphone, egg boxes on the wall
    table(r, .9, 2.1, 3.0, .85, "wood")
    for i, (x, k, w_) in enumerate(((-.1, "teal", .7), (.8, "red", .8), (1.75, "white", .7))):
        b(r, (w_, .54, .45), (x, 1.01, 2.25), k, 0)
        q = Wall(r, (x - w_ / 2, 2.025), (x + w_ / 2, 2.025))
        q.disc(-.17, 1.05, .15, .014, "iron", 9)
        q.quad(.16, 1.15, .26, .12, .014, "white")
        for e in (0, 1):
            q.disc(.1 + e * .14, .94, .04, .02, "banana", 6)
        Wall(lit, (x - w_ / 2, 2.025), (x + w_ / 2, 2.025)).quad(.16, 1.15, .2, .07, .028, "glow_amber")
    hold(ttube(r, [(.6, .77, 1.85), (.6, 1.1, 1.8), (.65, 1.2, 1.6)], [.02, .02, .02], "iron", 4))
    hold(ball(r, (.66, 1.21, 1.55), .08, "iron", 7))
    chair(r, .7, 1.25, 180, "red", "red")
    col(r, "Desk", (3.0, 1.2, .9), (.9, .6, 2.1))
    n = h.inn("N")
    n.many([(rc(-2.2 + i * .3, 1.55 + j * .3, .24, .24), ("sky", "banana", "white")[(i + j) % 3]) for i in range(5) for j in range(3)], .014)
    n.text("ON AIR", 1.1, 1.75, .3, "red", .02, .24, 1.45)
    shelf(r, 2.25, -.5, 1.9, 1.7, 90, "wood_d", 4, ("red", "teal", "white", "banana", "iron"), 77, .4)
    col(r, "Shelf", (.45, 1.7, 1.9), (2.25, .85, -.5))
    p = spot(r, -2.0, .4, 0)
    b(p, (.8, .3, 1.8), (0, .17, 0), "wood_d", 0)
    b(p, (.76, .12, 1.76), (0, .37, 0), "banana", 0)
    b(p, (.6, .12, .3), (0, .48, .68), "white", 0)
    col(r, "Bed", (.8, .5, 1.8), (-2.0, .25, .4))
    for i, (x, z) in enumerate(((-2.1, 2.15), (-1.7, 2.3), (-1.95, 1.75))):                        # batteries
        b(r, (.3, .3, .22), (x, .17, z), ("red", "teal", "iron")[i], 0, rot_y=20 * i)
    hold(ttube(r, [(-1.7, .2, 2.2), (-1.2, .04, 1.9), (-.6, .04, 2.2), (-.45, .3, 2.4)], [.025] * 4, "iron", 4))
    NOTES["Town_StiltC"] = "Radio hut. Door: south x -1.1 (1.8 m). Boxes: (1.9, -1.83, 0), (-2.15, -1.1, 270)."


@house("Town_StiltD", (6, 4.6, 6), 5400, centre=False, deep=True, swap=STILT)
def stilt_d(r):
    """The roof was a boat, the boat was called Patience. It holds water out now instead of holding it off."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Room")
    stilts(r, fl, ("wood", "wood", "wood_d"), 104)
    h = hut(r, "banana white teal", [(-.9, .9, 0, 2.05)], [(-1.0, .8, 1.05, 1.9)], "white", 2.3)
    h.door("S", 0, "teal", .14)
    h.glass("W", 0, "teal", "glass", 1, 1, fw=.08)
    nx, ny = 9, 8
    G = []
    for i in range(nx + 1):
        t = i / nx
        z = -2.98 + 5.96 * t
        w_ = 2.98 * (1 - max(0, (t - .55) / .45) ** 2.2 * .72) * (1 - max(0, (.12 - t) / .12) * .06)
        G.append([(-math.cos(math.pi * j / ny) * w_ * (1.0 if j in (0, ny) else .97), 2.36 + 2.0 * math.sin(math.pi * j / ny) ** .75 * (1 - .22 * t ** 3) + (.12 if t > .8 else 0), z) for j in range(ny + 1)])
    F = []
    for i in range(nx):
        for j in range(ny):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            k = "white" if j in (0, ny - 1) else ("teal" if j in (1, ny - 2) else ("red", "coral", "red")[(i + j) % 3])
            mid = sum((Vector(p) for p in q), Vector()) / 4
            look = (mid.x, mid.y - 2.2, 0)
            F += [([q[0], q[1], q[2]], k, look), ([q[0], q[2], q[3]], k, look)]
    F += [(G[0], "teal", (0, 0, -1)), (G[-1], "white", (0, 0, 1))]
    hold(skin(top, F))
    b(top, (5.6, .1, 5.3), (0, 2.34, .16), "wood", 0)                                     # her deck is the ceiling now
    hold(ttube(top, [tuple(Vector(q[ny // 2]) + Vector((0, .05, 0))) for q in G], [.12] * len(G), "white", 6))
    for a, d in zip(G, G[1:]):
        for j in (0, ny):
            hold(s(top, a[j], d[j], .1, "teal"))
    f = Wall(top, (-3, -2.98), (3, -2.98))
    f.text("PATIENCE", 0, 2.75, .26, "white", .02, .22, 1.5)
    f.disc(0, 3.65, .3, .03, "banana", 10)
    f.disc(0, 3.65, .22, .044, "glass", 10)
    hold(ball(top, (0, 4.38, 1.2), .16, "white", 6))
    # hammock across the room, oars, a table on a barrel, a shelf of shells
    P = [[(-2.45 + 2.5 * i / 6, 1.45 - .62 * math.sin(math.pi * i / 6), 2.35 - 1.3 * i / 6 + (j - 1) * .4 * math.sin(math.pi * (.1 + .8 * i / 6))) for j in range(3)] for i in range(7)]
    hold(cloth(r, P, "teal white", lambda i, j: i % 2, t=.03))
    s(r, (.08, .02, 1.02), (.08, 2.3, 1.02), .11, "wood")
    col(r, "Post", (.2, 2.2, .2), (.08, 1.1, 1.02))
    hold(rev(r, [(0, .26), (.35, .33), (.68, .26)], (1.7, .02, 1.6), "wood rust", 9, lambda k, i: i % 2))
    c(r, .52, .06, (1.7, .73, 1.6), "wood", 10)
    hold(rev(r, [(0, .06), (.02, .12), (.2, .05), (.3, .05)], (1.6, .75, 1.6), "teal", 7))
    for a in (.8, 3.6):
        stool(r, 1.7 + math.cos(a) * .78, 1.6 + math.sin(a) * .72, .42, "banana", "wood_d")
    col(r, "Table", (1.0, .8, 1.0), (1.7, .4, 1.6))
    n = h.inn("N")
    for e in (-1, 1):                                                                            # crossed oars
        n.bar(1.4 - e * .9, .9, 1.4 + e * .75, 2.05, .06, "wood", .05 + .03 * e)
        n.poly([(1.4 + e * .7, 1.95), (1.4 + e * 1.1, 2.2), (1.4 + e * 1.18, 2.08), (1.4 + e * .82, 1.86)], .075 + .03 * e, "red")
    e_ = h.inn("E")
    e_.box(1.0, 1.4, 1.8, .06, .3, "wood_d", .15)
    for i in range(4):
        hold(rev(r, [(0, .05), (.06, .13), (.18, .02)], (2.35, 1.43, -1.7 + i * .42), ("white", "coral", "white", "pink")[i], 6))
    b(r, (.9, .5, .6), (2.0, .27, -1.6), "coral", 0)
    b(r, (.94, .1, .64), (2.0, .55, -1.6), "wood_d", 0)
    col(r, "Chest", (.95, .65, .65), (2.0, .32, -1.6))
    rug(fl, disc(-1.3, -.9, .75, 12), "red", "banana")
    lamp(r, lit, -.4, 1.85, -.6, 2.5, "teal")
    NOTES["Town_StiltD"] = "Boat roof. Door: south x 0 (1.8 m). Boxes: (-2.1, -1.5, 270), (2.1, 0, 90)."


@house("Town_StiltE", (6, 5, 6), 5600, centre=False, deep=True, swap=dict(STILT, blossom="pink"))
def stilt_e(r):
    """Grandmother Lien's tea house. Everybody takes his shoes off, the raiders too."""
    top, fl, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Light_Lanterns")
    stilts(r, fl, ("wood", "wood_d", "wood"), 105)
    h = hut(r, "violet violet white", [(-.9, .9, 0, 2.05)], [(-1.4, .9, .9, 1.9)], "violet_d", 2.2, 2.3, -2.0, 2.3)
    h.door("S", 0, "red", .14)
    h.glass("W", 0, "red", "glow_window", 3, 1, fw=.08)
    # two curved roofs one above the other
    def pagoda(R, y0, y1, r1, keys, n=6):
        ring_ = lambda t: [(sx * (R + (r1 - R) * t) * (1.0 if not mid_ else .94), y0 + (y1 - y0) * t ** 1.7 + (0 if mid_ else .24 * (1 - t) ** 2), .1 + sz * (R + (r1 - R) * t) * (1.0 if not mid_ else .94)) for sx, sz, mid_ in ((-1, -1, 0), (0, -1, 1), (1, -1, 0), (1, 0, 1), (1, 1, 0), (0, 1, 1), (-1, 1, 0), (-1, 0, 1))]
        hold(stack(top, [ring_(k / n) for k in range(n + 1)], keys, lambda k, i: (k % 2) if k >= 0 else 2, (True, True)))
        for i in (0, 2, 4, 6):
            for k in range(n):
                hold(s(top, tuple(Vector(ring_(k / n)[i]) + Vector((0, .065, 0))), tuple(Vector(ring_((k + 1) / n)[i]) + Vector((0, .065, 0))), .1 + .014 * (k % 2), "banana"))
        return ring_(0)
    q0 = pagoda(2.98, 2.24, 3.3, 1.2, "red coral wood_d")
    b(top, (2.0, .7, 2.0), (0, 3.45, .1), "white", 0)
    for w in (Wall(top, (-1, -.9), (1, -.9)), Wall(top, (-1, 1.1), (-1, -.9))):
        for a in (-.6, 0, .6):
            w.quad(a, 3.52, .44, .34, .014, "glow_window")
    pagoda(1.75, 3.72, 4.62, .1, "red coral wood_d")
    hold(rev(top, [(0, .16), (.14, .2), (.28, .08), (.42, 0)], (0, 4.55, .1), "banana", 8))
    lt = pivot(pivot(r, "Roof_Eaves"), "Light_Eaves")
    for i in (0, 2, 4, 6):
        x, y, z = q0[i]
        hold(s(top, (x * .96, y, z * .96), (x * .96, y - .22, z * .96), .02, "iron"))
        hold(rev(lt, [(0, .06), (.08, .14), (.2, .14), (.28, .06)], (x * .96, y - .5, z * .96), "glow_red", 7))
    # inside: a low table, cushions, a tea chest, a cat that owns it all
    rug(fl, rect(-1.35, 1.2, -.75, 1.45), "red", "banana")
    b(r, (1.3, .08, .8), (-.05, .4, .35), "wood_d", 0)
    for e in (-1, 1):
        b(r, (.1, .36, .7), (-.05 + e * .52, .2, .35), "wood_d", 0)
    hold(rev(r, [(0, .1), (.1, .16), (.2, .1), (.26, .03)], (-.1, .44, .4), "teal", 8))
    for i, (x, z) in enumerate(((.3, .2), (-.45, .15), (-.4, .55))):
        hold(c(r, .055, .08, (x, .47, z), "white", 7))
    for i, (x, z) in enumerate(((-.05, -.38), (-.95, .4), (.9, .35), (-.05, 1.12))):
        hold(rev(r, [(0, .24), (.1, .28), (.16, .1)], (x, .046, z), ("pink", "teal", "violet", "coral")[i], 8))
    col(r, "Table", (1.3, .45, .8), (-.05, .22, .35))
    n = h.inn("N")
    n.box(-.9, .9, 2.2, 1.7, .38, "wood_d", .19)
    for i in range(5):
        for j in range(4):
            n.box(-1.76 + i * .43, .32 + j * .4, .37, .33, .04, ("wood", "red", "wood", "teal", "wood")[(i + j * 2) % 5], .39)
    col(r, "Chest", (2.2, 1.75, .42), (-.9, .87, 2.05))
    e_ = h.inn("E")
    e_.quad(.0, 1.25, .8, 1.5, .02, "white")
    e_.disc(0, 1.6, .22, .034, "red", 12)
    e_.poly([(-.36, .7), (.36, .7), (.1, 1.2), (-.05, 1.0), (-.18, 1.3)], .034, "teal")
    b(r, (.5, .7, 1.3), (1.95, .37, -1.05), "wood", 0)
    col(r, "Sideboard", (.5, .7, 1.3), (1.95, .35, -1.05))
    hold(rev(r, [(0, .17), (.16, .19), (.3, .08)], (1.95, .72, -1.3), "white", 8))                        # the cat
    hold(ball(r, (1.88, 1.08, -1.36), .11, "white", 7))
    for e in (-1, 1):
        hold(cone(r, (1.88 + e * .05, 1.15, -1.36), .04, .09, "coral", 4))
    hold(ttube(r, [(2.05, .75, -1.2), (2.05, .76, -.95), (1.95, .78, -.85)], [.04, .04, .03], "coral", 5))
    for i in range(6):                                                                                   # shoes before the door
        hold(b(r, (.1, .08, .24), (-1.95 + i * .15 + (.08 if i > 1 else 0) + (.08 if i > 3 else 0), .06, -2.5), ("red", "iron", "teal")[i // 2], 0, rot_y=6 * (i % 3) - 6))
    for x, z in ((-1.1, -.9), (1.1, 1.2)):
        hold(s(r, (x, 2.0, z), (x, 2.35, z), .02, "iron"))
        hold(rev(lit, [(0, .08), (.1, .2), (.26, .2), (.36, .08)], (x, 1.66, z), "glow_red", 9))
    NOTES["Town_StiltE"] = "Tea house. Door: south x 0 (1.8 m). Boxes: (1.1, 1.82, 0), (-1.8, -1.3, 270)."


# ================================================================ skyline: only looked at from -x and -z, no collision, nothing behind

def _facade(r, x0, x1, z0, h, key, side="", win=(), roof="roof", D=6.0):
    """Box without back: its front (-z), its left side (-x) and its top."""
    F = [([(x0, 0, z0), (x1, 0, z0), (x1, h, z0), (x0, h, z0)], key, (0, 0, -1)), ([(x0, 0, z0), (x0, 0, z0 + D), (x0, h, z0 + D), (x0, h, z0)], side or key, (-1, 0, 0)), ([(x0, h, z0), (x1, h, z0), (x1, h, z0 + D), (x0, h, z0 + D)], roof, (0, 1, 0))]
    skin(r, F)
    if win:
        w, sd = Wall(r, (x0, z0), (x1, z0)), Wall(r, (x0, z0 + D), (x0, z0))
        nx, ny, ww, hh, y0, dy, lit, seed = win
        g = random.Random(seed)
        w.many([(rc(-w.L / 2 + w.L * (i + .5) / nx, y0 + j * dy, ww, hh), "glow_window" if g.random() < lit else "glass_d") for i in range(nx) for j in range(ny)], .04)
        n2 = max(1, round(nx * D / (x1 - x0)))
        sd.many([(rc(-D / 2 + D * (i + .5) / n2, y0 + j * dy, ww, hh), "glow_window" if g.random() < lit else "glass_d") for i in range(n2) for j in range(ny)], .04)


@house("Town_Skyline_A", (38.6, 12.6, 8), 1500, centre=False, swap=dict(steel_d="iron", rust_d="rust"))
def skyline_a(r):
    """Row of old warehouses, each a head taller than its neighbour."""
    x = -19.4
    for i, (w_, h, k, rf, word) in enumerate(((7.4, 7.0, "coral", "blue", "TEA"), (6.2, 8.6, "banana", "red", ""), (8.4, 6.4, "teal", "rust", "ROPE"), (6.4, 9.4, "white", "blue", ""), (7.6, 7.6, "red", "teal_d", "SALT"))):
        x1, z0, zz = x + w_, -3.4 - .25 * (i % 2), 3.6
        xm, hr = (x + x1) / 2, h + w_ * .42
        _facade(r, x, x1, z0, h, k, k, (4, int(h // 2.6), .8, 1.1, 2.6, 2.3, .18, i), "wood", zz - z0)
        F = [([(x, h, z0), (x1, h, z0), (xm, hr, z0)], k, (0, 0, -1)), ([(x - .2, h - .1, z0 - .25), (xm, hr + .1, z0 - .25), (xm, hr + .1, zz), (x - .2, h - .1, zz)], rf, (-1, 1, 0)), ([(x1 + .2, h - .1, z0 - .25), (xm, hr + .1, z0 - .25), (xm, hr + .1, zz), (x1 + .2, h - .1, zz)], rf, (1, 1, 0))]
        skin(r, F)
        w = Wall(r, (x, z0), (x1, z0))
        for e in (-1, 1):
            w.bar(e * (w_ / 2 + .1), h, 0, hr + .12, .3, "white", .1, .2)
        w.quad(0, 1.2, 1.8, 2.2, .05, "wood_d")
        w.disc(0, h + w_ * .13, .55, .05, "glass_d", 10)
        hold(s(r, (xm, h + w_ * .29, z0 + .1), (xm, h + w_ * .29, z0 - .8), .16, "iron"))
        if word:
            w.text(word, 0, h - .95, .62, "white", .07, .22, 1.5)
        if i % 2:
            b(r, (.9, 2.4, .9), (x + w_ * .22, h + 2.0, 1.2), "rust", 0)
        x = x1 + .55
    NOTES["Town_Skyline_A"] = "Backdrop, no collision, looks to -z and -x."


@house("Town_Skyline_B", (39, 17.4, 9), 1500, centre=False, swap=dict(steel_d="iron", rust_d="rust"))
def skyline_b(r):
    """Two gantry cranes over a wall of containers. One still holds its last box."""
    g = random.Random(22)
    K = ("box_r", "box_b", "box_y", "box_t", "box_w")
    F = []
    for i in range(6):
        for j in range(g.choice((2, 3, 3, 4))):
            x0, z0 = -19.3 + i * 6.5, -1.2 + .3 * ((i + j) % 2)
            y0, k = j * 2.6, K[(i * 2 + j * 3 + i // 3) % 5]
            F += [([(x0, y0, z0), (x0 + 6.1, y0, z0), (x0 + 6.1, y0 + 2.5, z0), (x0, y0 + 2.5, z0)], k, (0, 0, -1)), ([(x0, y0, z0), (x0, y0, z0 + 4.5), (x0, y0 + 2.5, z0 + 4.5), (x0, y0 + 2.5, z0)], k, (-1, 0, 0)), ([(x0, y0 + 2.5, z0), (x0 + 6.1, y0 + 2.5, z0), (x0 + 6.1, y0 + 2.5, z0 + 4.5), (x0, y0 + 2.5, z0 + 4.5)], k, (0, 1, 0))]
            F += [([(x0 + .5 + q * 1.1, y0 + .25, z0 - .03), (x0 + .8 + q * 1.1, y0 + .25, z0 - .03), (x0 + .8 + q * 1.1, y0 + 2.25, z0 - .03), (x0 + .5 + q * 1.1, y0 + 2.25, z0 - .03)], "iron", (0, 0, -1)) for q in range(5) if (i + j) % 2]
    skin(r, F)
    for cx, k, box_y in ((-9.5, "red", 7.5), (9.0, "banana", 0)):
        for x in (cx - 3.6, cx + 3.6):
            for z in (-4.0, 4.0):
                s(r, (x, 0, z), (x, 12.0, z), .55, k)
            s(r, (x, 6.6, -4.0), (x, 6.6, 4.0), .4, k)
            s(r, (x, 1.0, 4.0), (x, 6.4, -4.0), .25, k)
            s(r, (x, 12, -4.3), (x, 12, 4.3), .6, k)
        for z in (-4.0, 4.0):
            s(r, (cx - 3.6, 12.0, z), (cx + 3.6, 12.0, z), .5, k)
            s(r, (cx - 3.6, 6.8, z), (cx + 3.6, 6.8, z), .35, k)
        s(r, (cx - 8.6, 12.7, -1.0), (cx + 8.8, 12.7, -1.0), .8, k, 1.0)                    # boom
        s(r, (cx, 12.8, 0), (cx, 17.0, 0), .5, k)
        s(r, (cx, 17.0, 0), (cx - 8.0, 13.1, -1.0), .16, "iron")
        s(r, (cx, 17.0, 0), (cx + 8.2, 13.1, -1.0), .16, "iron")
        b(r, (1.8, 1.5, 1.6), (cx - 5.2, 11.5, -1.0), "white", 0)
        Wall(r, (cx - 6.1, -1.8), (cx - 4.3, -1.8)).quad(0, 11.6, 1.4, .7, .03, "glass_d")
        hold(ball(r, (cx, 17.15, 0), .3, "glow_red", 6))
        if box_y:
            for e in (-1, 1):
                s(r, (cx + 5.6 + e * 1.6, box_y + 2.5, -1.0), (cx + 5.6, 12.3, -1.0), .08, "iron")
            hold(b(r, (5.6, 2.4, 2.3), (cx + 5.6, box_y + 1.3, -1.0), "box_t", 0, rot_y=7))
    NOTES["Town_Skyline_B"] = "Backdrop, no collision, looks to -z and -x."


@house("Town_Skyline_C", (39, 21, 7), 1500, centre=False, swap=dict(steel_d="iron", rust_d="rust"))
def skyline_c(r):
    """Silos, a gasometer and two blocks of flats, where three windows are still lit."""
    for i in range(4):
        x = -17.2 + i * 4.1
        c(r, 2.0, 11.0, (x, 5.5, .6), "white" if i % 2 else "canvas", 12)
        cone(r, (x, 11.0, .6), 2.15, 1.3, "teal", 12)
        c(r, 2.04, .8, (x, 9.2, .6), "red" if i % 2 else "teal", 12)
    b(r, (17.2, 1.6, 2.4), (-11.0, 13.0, .6), "coral", 0)
    w = Wall(r, (-19.6, -.6), (-2.4, -.6))
    w.many([(rc(-7.4 + i * 1.65, 13.0, .9, .7), "glass_d") for i in range(10)], .03)
    s(r, (-1.9, 0, .6), (-1.9, 13.6, .6), 1.3, "coral", 1.6)
    w = Wall(r, (-19.6, -1.46), (-2.4, -1.46))
    _facade(r, -.6, 7.0, -2.2, 17.0, "sky_d", "sky_d", (6, 7, .7, 1.1, 2.4, 2.2, .1, 4), "iron", 6.4)
    _facade(r, 7.6, 12.6, -.8, 20.2, "coral_d", "coral_d", (4, 8, .7, 1.1, 2.6, 2.25, .1, 9), "iron", 5.0)
    b(r, (1.6, 1.4, 1.6), (4.6, 17.7, 1.0), "white", 0)
    s(r, (9.0, 20.2, 1.4), (9.0, 21.0, 1.4), .2, "iron")
    R, cx = 3.15, 16.2                                                                      # gasometer in its cage
    c(r, R - .3, 7.6, (cx, 3.8, .4), "rust", 14)
    cone(r, (cx, 7.6, .4), R - .3, .9, "rust", 14)
    for i in range(10):
        t = i * .628
        s(r, (cx + math.cos(t) * R, 0, .4 + math.sin(t) * R), (cx + math.cos(t) * R, 11.0, .4 + math.sin(t) * R), .22, "teal_d")
        for y in (5.5, 10.9):
            u = t + .628
            s(r, (cx + math.cos(t) * R, y, .4 + math.sin(t) * R), (cx + math.cos(u) * R, y, .4 + math.sin(u) * R), .2, "teal_d")
    NOTES["Town_Skyline_C"] = "Backdrop, no collision, looks to -z and -x."
