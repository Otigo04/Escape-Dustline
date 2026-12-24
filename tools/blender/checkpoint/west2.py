"""Checkpoint Zero, more of it: houses for the west and the poppy strip (plan: 2026-12-23-checkpoint-zero-fuller.md).

Same rules and helpers as places.py (walls on -z and -x low in Body, the rest in Wall_S and Wall_W, Roof on top; read its head).
Importing places registers its models too, so the list is emptied before this file adds its own.
Spots for loot boxes in the notes: (x, z, yaw), yaw 0 = the front of the box looks to -z, 270 = to +x, 180 = to +z, 90 = to -x.
"""
import math
import random
import sys

from mathutils import Vector

from checkpoint import places as _P
from checkpoint.places import *  # noqa: F401,F403
from checkpoint.places import _gaps
from home import Home

PROPS.clear()
NOTES.clear()
STROKES.update({
    "-": ((0, .8, 1, .8),),
    "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "8": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, .8, 1, .8), (0, 0, 1, 0)),
})

_make0 = bev._obj


def _line(*a, **k):
    """Fault reports name the line of the model in this file."""
    o = _make0(*a, **k)
    f = sys._getframe(1)
    while f is not None and (f.f_globals.get("__name__") != __name__ or f.f_code.co_name in _OWN):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _line
_P._from = lambda o: o


# ================================================================ helpers

class Hull:
    """Four walls around x0..x1, z0..z1 (middle planes) with openings (p0, p1, y0, y1) in world x (S, N) or z (W, E).
    An opening that starts on the ground is a door: it gets a gap in the collision."""

    def __init__(self, r, ws, ww, x0, x1, z0, z1, H, T, key, S=(), W=(), N=(), E=(), cut=1.0, tones=(0, 1, 2), colh=None):
        self.r, self.T, self.H, self.cut = r, T, H, cut
        self.x0, self.x1, self.z0, self.z1 = x0, x1, z0, z1
        self.xc, self.zc = (x0 + x1) / 2, (z0 + z1) / 2
        self.w = {"S": Wall(r, (x0, z0), (x1, z0)), "W": Wall(r, (x0, z1), (x0, z0)), "N": Wall(r, (x1, z1), (x0, z1)), "E": Wall(r, (x1, z0), (x1, z1))}
        self.up = {"S": ws, "W": ww, "N": None, "E": None}
        self.open = {"S": S, "W": W, "N": N, "E": E}
        for q, w in self.w.items():
            L = w.L / 2 + (T / 2 if q in "SN" else -T / 2)
            holes = [tuple(sorted((self.a(q, h[0]), self.a(q, h[1])))) + tuple(h[2:]) for h in self.open[q]]
            w.solid(self.up[q], -L, L, H, T, key, holes, cut if self.up[q] else None, tones=tones)
            doors = [((h[0] + h[1]) / 2, h[1] - h[0]) for h in self.open[q] if h[2] < .1]
            ax, d, a0, a1 = {"S": ("z", z0, x0 - T / 2, x1 + T / 2), "N": ("z", z1, x0 - T / 2, x1 + T / 2), "W": ("x", x0, z0, z1), "E": ("x", x1, z0, z1)}[q]
            wallcol(r, ax, d, a0, a1, colh or min(H, 3.2), doors, T, "Wall_" + q)

    def a(self, q, p):
        """Place along the wall (seen from outside) of a world coordinate."""
        return {"S": p - self.xc, "N": self.xc - p, "W": self.zc - p, "E": p - self.zc}[q]

    def top(self, q):
        """The wall, its parts belong to what folds away."""
        return self.w[q].on(self.up[q]) if self.up[q] else self.w[q]

    def out(self, q, up=True):
        """Outer face, o = 0 on the plaster."""
        w = self.top(q) if up else self.w[q].on(self.r)
        w.c = self.w[q].c + self.w[q].n * (self.T / 2)
        return w

    def inn(self, q):
        """Inner face of the north or east wall, seen from inside: a = x or -z."""
        t = self.T / 2
        return Wall(self.r, (self.x0, self.z1 - t), (self.x1, self.z1 - t)) if q == "N" else Wall(self.r, (self.x1 - t, self.z1), (self.x1 - t, self.z0))

    def glass(self, q, k, trim, pane, nx=1, ny=0, d=None, **kw):
        h = self.open[q][k]
        glaze(self.top(q), self.a(q, (h[0] + h[1]) / 2), h[2], h[3], h[1] - h[0], trim, pane, nx, ny, kw.pop("fw", .1), d or self.T + .1, sill=False, **kw)

    def door(self, q, k, key, post=.18, d=None):
        h = self.open[q][k]
        doorway(self.w[q], self.top(q), self.a(q, (h[0] + h[1]) / 2), h[1] - h[0], h[3], key, d or self.T + .16, post, self.cut if self.up[q] else None)


def spot(r, x, z, yaw=0, y=0.0, rot=None):
    """Local frame for a piece of furniture, its front looks to -z."""
    return bev.grp("spot", r, (x, y, z), rot_y=yaw, rot=rot)


def shelf(r, x, z, L, H, yaw, key="wood_d", n=3, goods=(), seed=1, d=.42, side="z"):
    """Rack with its back to +z. goods: colours of the few things that are left."""
    p, g = spot(r, x, z, yaw), random.Random(seed)
    for e in (-1, 1):
        bx(p, (.07, H, d), (e * (L / 2 - .035), H / 2, 0), key)
    bx(p, (L - .1, H - .1, .04), (0, H / 2 + .02, d / 2 - .03), key)
    for i in range(n):
        y = .16 + (H - .3) * i / max(1, n - 1)
        bx(p, (L - .1, .05, d - .06), (0, y, -.01), key)
        a = -L / 2 + .3
        while goods and a < L / 2 - .3:
            w, h = g.uniform(.14, .3), g.uniform(.14, .3)
            if g.random() < .6 and i < n - 1:
                bx(p, (w, h, .22), (a, y + .02 + h / 2, -.02), g.choice(goods))
            a += w + g.uniform(.08, .4)
    return p


def poppies(r, pts, seed, y=0.0, h=(.45, .8), leaf="grass grass_d", heads=("poppy", "poppy", "poppy_d"), size=.13):
    """Single poppies: a stalk with leaves (two crossed blades) and an open flower. 9 triangles each."""
    g = random.Random(seed)
    lk = leaf.split()
    P = {k: ([], []) for k in set(lk) | set(heads)}

    def put(k, vs, fs):
        V, F = P[k]
        n = len(V)
        V += vs
        F += [[n + i for i in f] for f in fs]
    for x, z in pts:
        H, t = g.uniform(*h), g.uniform(0, 6.28)
        dx, dz = g.uniform(-.1, .1), g.uniform(-.1, .1)
        lf, k = g.choice(lk), g.choice(heads)
        for q in (0, 1):
            u, v = math.cos(t + q * 1.57) * .13, math.sin(t + q * 1.57) * .13
            put(lf, [(x - u, y + .0, z - v), (x + u, y + .0, z + v), (x + dx, y + H, z + dz)], [[0, 1, 2]])
            put(lf, [(x - u - .002, y, z - v - .002), (x + dx, y + H, z + dz), (x + u, y, z + v)], [[0, 1, 2]])
        R = size * g.uniform(.8, 1.25)
        c0 = (x + dx, y + H - .02, z + dz)
        ringp = [(c0[0] + math.cos(t + i * 1.257) * R, c0[1] + R * (.7 if i % 2 else .5), c0[2] + math.sin(t + i * 1.257) * R) for i in range(5)]
        put(k, [c0] + ringp, [[0, i + 1, (i + 1) % 5 + 1] for i in range(5)] + [[1, 2, 3, 4, 5]])
    for k, (V, F) in P.items():
        if V:
            _soup(r, V, F, k)


def _soup(r, V, F, key):
    """Loose small pieces in one part, both sides as given."""
    import bmesh
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*v)) for v in V]
    for f in F:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    o = bev._obj("p", bm, [m(key)], (0, 0, 0), (0, 0, 0), r)
    o["held"], o["decal"] = True, True
    return o


def star(w, a, y, R, t, key, r2=.45, turn=0.0):
    w.poly([(a + math.sin(math.pi * i / 5 + turn) * R * (r2 if i % 2 else 1), y + math.cos(math.pi * i / 5 + turn) * R * (r2 if i % 2 else 1)) for i in range(10)], t, key)


def heart(cx, cy, S):
    return [(cx + x * S, cy + y * S) for x, y in ((0, -.9), (.62, -.3), (.9, .15), (.82, .55), (.5, .75), (.18, .66), (0, .42), (-.18, .66), (-.5, .75), (-.82, .55), (-.9, .15), (-.62, -.3))]


def chair(r, x, z, yaw, key="wood", seat=None, y=0.0, fell=False):
    p = spot(r, x, z, yaw, y + (.24 if fell else 0), (90, yaw, 0) if fell else None)
    o = -.24 if fell else 0
    for ex in (-1, 1):
        bx(p, (.05, .45, .05), (ex * .18, .225, -.17 + o), key)
        bx(p, (.05, .95, .05), (ex * .18, .475, .19 + o), key)
    bx(p, (.44, .06, .44), (0, .46, o), seat or key)
    bx(p, (.36, .22, .04), (0, .8, .19 + o), seat or key)
    return p


def board(r, x, z, yaw, word, key, ink, w=1.4, h=.5, y=1.5, size=.2, post="wood_d"):
    """Sign on two posts that reads from its front."""
    p = spot(r, x, z, yaw)
    for e in (-1, 1):
        bx(p, (.08, y + h / 2, .08), (e * w * .36, (y + h / 2) / 2, .06), post)
    q = Wall(p, (-w / 2, 0), (w / 2, 0))
    bx(p, (w, h, .06), (0, y, 0), key)
    lines = word.split("|")
    for i, t in enumerate(lines):
        q.text(t, 0, y - size * .8 + (len(lines) - 1) * size * 1.15 - i * size * 2.3, size, ink, .042, .26, 1.5)
    return p


def hold(p):
    """These parts rest on each other a hair apart (stacks, a seated figure): the check for floating parts trusts them."""
    for o in ([p] if p.type == 'MESH' else p.children_recursive):
        o["held"] = True
    return p


def house(name, size, budget, swap=(), **k):
    """building() of places.py; swap = {colour: colour used instead}, keeps the number of materials (draw calls) low."""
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
        return fn
    return deco


_OWN = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | set(vars(Hull)) | {"put", "<listcomp>", "<genexpr>", "<lambda>"}


# ================================================================ the west

@house("Place_PetrolStation", (16, 6, 12), 5000, dict(iron="asphalt_d", concrete_l="white", wood_d="wood", petrol_d="petrol", wood_l="wood", grass_l="grass", grass_d="grass"))
def petrol(r):
    """LAST PETROL. The price is ASK, the pumps are dry, and the queue of canisters has not moved for a year. Air is still free."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Sign")
    g = random.Random(7)
    X0, X1, Z0, Z1, H, T = -1.6, 7.55, 1.2, 5.65, 3.1, .3
    asph = lambda i, j: g.choice(("asphalt", "asphalt", "asphalt_d", "asphalt"))
    flat(fl, tiles(-8, 8, -6, Z0, 8, 4, asph) + tiles(-8, X0, Z0, 6, 3, 2, asph) + tiles(X0, X1, Z0, Z1, 9, 5, lambda i, j: "white" if (i + j) % 2 else "petrol_l")
         + [(rect(X0, 8, Z1, 6), "concrete"), (rect(X1, 8, Z0, Z1), "concrete")])
    flat(fl, [(blot(-4.6, -1.6, .8, 3), "asphalt_d"), (blot(-.6, -3.9, .6, 4), "asphalt_d"), (rect(-.2, 3.0, .3, 1.05), "concrete"),
              (rect(-7.7, -7.55, -5.6, .2), "white"), (rect(3.4, 3.55, -5.6, .2), "white")], .034)
    ground_text(fl, "OUT", 1.6, -3.0, .8, "white", .034, (0, 1))
    # ---- shop
    h = Hull(r, ws, ww, X0, X1, Z0, Z1, H, T, "white white petrol_l", S=[(.4, 2.4, 0, 2.4), (3.3, 6.9, 1.15, 2.45)], W=[(2.4, 4.6, 1.15, 2.4)], tones=(0, 1, 2))
    h.door("S", 0, "poppy")
    h.glass("S", 1, "petrol", "glass", 2)
    h.glass("W", 0, "petrol", "glass", 1)
    f, fw = h.out("S", False), h.out("W", False)
    for a0, a1 in _gaps(-f.L / 2 - .1, f.L / 2 + .1, [(h.a("S", .2), h.a("S", 2.6))]):
        f.box((a0 + a1) / 2, .3, a1 - a0, .5, .08, "poppy", .02)
    fw.box(0, .3, fw.L + .2, .5, .08, "poppy", .02)
    b(top, (X1 - X0 + .7, .42, Z1 - Z0 + .7), (h.xc, H + .2, h.zc), "petrol poppy white", 0)
    b(top, (X1 - X0 - .1, .1, Z1 - Z0 - .1), (h.xc, H + .42, h.zc), "concrete", 0)
    b(top, (1.3, .6, 1.0), (5.6, H + .7, 4.2), "steel", 0)
    c(top, .36, .08, (5.6, H + 1.02, 4.2), "iron", 8)
    for x, z, w_, d_ in ((-.6, 3.2, 1.2, 1.6), (2.9, 4.6, 1.8, 1.0)):       # patched felt
        b(top, (w_, .05, d_), (x, H + .47, z), "steel", 0)
    # ---- wing over the pumps, its gutter lies on two round pillars
    XV, ZA, ZB = -2.9, -5.85, .75
    for xe in (-7.85, 2.75):
        P = [(XV, 4.05, ZA), (XV, 4.05, ZB), (xe, 4.95, ZB), (xe, 4.95, ZA)]
        hexbox(top, P, [(x, y + .2, z) for x, y, z in P], "petrol_l white white")
        for z in (ZA, ZB):
            s(top, (XV, 4.2, z), (xe, 5.1, z), .12, "poppy", .42)
        s(top, (xe, 5.1, ZA - .06), (xe, 5.1, ZB + .06), .12, "poppy", .42)
        for t in (.3, .62):                                                 # sheet joints
            at = lambda z, o: (XV + (xe - XV) * t + o, 4.262 + .9 * (t + o / (xe - XV)), z)
            skin(top, [([at(ZA + .1, -.06), at(ZA + .1, .06), at(ZB - .1, .06), at(ZB - .1, -.06)], "steel", (0, 1, 0))])
    wing = lambda x, z, o: (x, 4.25 + .9 * abs((x - XV) / ((-7.85 if x < XV else 2.75) - XV)) + o, z)       # the last drop, painted for the pilots
    drop = [(0, 1.35), (-.42, .55), (-.78, -.1), (-.78, -.6), (-.42, -1.02), (.42, -1.02), (.78, -.6), (.78, -.1), (.42, .55)]
    skin(top, [([wing(.05 + a, -2.5 + y, .034) for a, y in drop], "poppy", (0, 1, 0))])
    skin(top, [([wing(.05 + a, -2.5 + y, .046) for a, y in ((-.5, -.1), (-.5, -.5), (-.2, -.78), (-.2, -.1))], "white", (0, 1, 0))])
    for x0, x1, z0, z1 in ((-7.4, -6.35, -4.2, -2.4), (-4.4, -3.4, -1.6, .2)):                                   # sheets that were mended
        skin(top, [([wing(x, z, .034) for x, z in rect(x0, x1, z0, z1)], "concrete", (0, 1, 0))])
    b(r, (1.1, .2, 5.6), (XV, .1, -2.6), "concrete_l", .05)
    for z in (-4.9, -.3):
        c(r, .19, 4.1, (XV, 2.05, z), "white", 10)
        c(r, .23, .5, (XV, .45, z), "poppy", 10)
        col(r, "Pillar", (.5, 3, .5), (XV, 1.5, z))
    for i, z in enumerate((-3.4, -1.8)):
        b(r, (.66, 1.3, .8), (XV, .84, z), "poppy", .06)
        b(r, (.7, .5, .66), (XV, 1.62, z), "petrol petrol white", .05)
        c(r, .1, .16, (XV, 1.92, z), "steel", 8)
        ball(lit, (XV, 2.2, z), .27, "glow_white", 9)
        for e in (-1, 1):
            w = Wall(r, (XV + e * .35, z - e * -.4), (XV + e * .35, z + e * -.4)) if e < 0 else Wall(r, (XV + .35, z - .4), (XV + .35, z + .4))
            w.quad(0, 1.62, .5, .3, .014, "white")
            w.text("0.00", 0, 1.54, .085, "asphalt_d", .026, .26, 1.4)
            w.quad(0, .95, .44, .5, .014, "white")
            w.text("DRY" if i else "NO", 0, .86, .1, "poppy", .026, .28, 1.45)
        zz = z + (.44 if i else -.44)
        tube(r, [(XV - .1, 1.5, zz), (XV - .3, 1.3, zz), (XV - .42, .6, zz), (XV - .2, .4, zz), (XV - .16, 1.05, zz)], .035, "asphalt_d", 5)
        b(r, (.1, .3, .14), (XV - .15, 1.14, zz), "steel", 0)
        col(r, "Pump", (.8, 1.8, .9), (XV, .9, z))
    # the queue of canisters
    for i in range(7):
        x, z = -3.95 - .5 * i + .06 * (i % 2), -3.4 + .13 * i * (1 if i < 4 else 1.6)
        p = spot(r, x, z, 90 + g.uniform(-14, 14))
        b(p, (.36, .46, .18), (0, .25, 0), ("petrol", "poppy", "hazard", "petrol_l", "poppy", "petrol", "hazard")[i], 0)
        bx(p, (.2, .06, .06), (-.02, .505, 0), "asphalt_d")
    # price pole
    XP = 6.55
    for e in (-1, 1):
        b(r, (.16, 5.7, .16), (XP + e * 1.15, 2.85, -5.1), "white", 0)
    b(r, (2.8, .24, .8), (XP, .12, -5.1), "concrete_l", 0)
    b(r, (2.75, 1.86, .3), (XP, 4.95, -5.1), "petrol poppy poppy", 0)
    b(r, (2.45, 1.12, .26), (XP, 3.38, -5.1), "asphalt_d", 0)
    w = Wall(r, (XP - 1.4, -5.25), (XP + 1.4, -5.25))
    w.text("LAST", 0, 4.98, .46, "white", .014, .26, 1.4)
    w.text("PETROL", 0, 4.2, .29, "white", .014, .26, 1.45)
    wl = Wall(lit, (XP - 1.4, -5.23), (XP + 1.4, -5.23))
    wl.text("ASK", 0, 2.99, .5, "glow_amber", .014, .24, 1.45)
    c(r, .06, .06, (XP, 5.9, -5.1), "poppy", 6)
    col(r, "Pole", (2.8, 3, .8), (XP, 1.5, -5.1))
    flowers(r, [(XP - 1.0, -4.55, .24), (XP + .8, -4.6, .3)], 3, 0, ("poppy", "white", "poppy"))
    # ---- free air, the tyre tower
    fw.box(h.a("W", 5.2), .5, .5, .9, .34, "hazard", .2)
    p = board(r, -3.2, 4.2, 40, "AIR IS|FREE", "white", "petrol", 1.7, 1.1, 1.3, .2, "steel")
    tube(r, [(-2.1, .6, 5.2), (-2.4, .3, 5.2), (-2.8, .06, 5.0), (-3.4, .06, 5.3), (-3.9, .06, 5.0)], .035, "asphalt_d", 5)
    for i in range(4):
        hold(rev(r, [(0, .2), (0, .42), (.1, .47), (.2, .42), (.2, .2)], (-6.6 + .05 * (i % 2), .02 + i * .205, 4.7 - .06 * (i % 2)), "asphalt_d", 10, closed=True))
    rev(r, [(0, .2), (0, .42), (.1, .47), (.2, .42), (.2, .2)], (-5.7, .44, 5.2), "asphalt_d", 10, closed=True, rot=(72, 30, 0))
    col(r, "Tyres", (1.0, 1, 1.0), (-6.6, .5, 4.7))
    # ---- inside: a counter, a fridge full of light, shelves with next to nothing
    b(r, (.75, .95, 2.4), (5.85, .48, 3.98), "petrol petrol white", 0)
    b(r, (.5, .3, .44), (5.85, 1.1, 4.5), "steel", 0)
    c(r, .1, .22, (5.8, 1.06, 3.1), "glass", 7)
    chair(r, 6.85, 3.8, 90, "wood", "poppy")
    col(r, "Counter", (.75, 1, 2.4), (5.85, .5, 3.98))
    shelf(r, 2.6, 5.28, 3.4, 1.8, 0, "wood", 4, ("poppy", "hazard", "white"), 4)
    col(r, "Shelf", (3.4, 1.8, .5), (2.6, .9, 5.25))
    b(r, (1.0, 2.0, .6), (.0, 1.0, 5.2), "white white white", 0)
    n = Wall(r, (-.5, 4.9), (.5, 4.9))
    n.quad(0, 1.05, .8, 1.6, .014, "petrol")
    Wall(lit, (-.5, 4.9), (.5, 4.9)).quad(0, 1.05, .68, 1.48, .028, "glow_white")
    for i in range(3):
        n.box(0, .7 + .45 * i, .7, .04, .03, "steel", .034)
    n.box(-.16, .82, .1, .2, .05, "poppy", .036)                             # the last bottle
    col(r, "Fridge", (1, 2, .6), (0, 1, 5.2))
    iw = h.inn("N")
    iw.box(h.xc + 3.05 - h.xc - 1.1, 2.3, 1.5, .7, .06, "hazard", .0)
    iw.text("PAY FIRST", h.xc - h.xc + 1.95, 2.21, .1, "asphalt_d", .044, .26, 1.45)
    NOTES["Place_PetrolStation"] = ("Entrance of the shop: south, x 1.4 (2.0 m). Shop floor x -1.4..7.4, z 1.4..5.5. Boxes: (-0.9, 2.1, 270), (3.9, 1.95, 180), (6.9, 2.0, 90). "
                                    "Pumps on an island at x -2.9, z -5.4..0.2; lanes of 4 m on both sides. Roof holds the wing over the pumps as well. Light_Sign: ASK, pump globes, fridge.")


def van(p, L, D, H, key, stripe, trim="white", lit=False, band=.62):
    """Caravan along x around the origin of p, its front looks to -z. The outline is an egg."""
    y0 = .34
    prof = [(-L / 2 + .3, y0), (L / 2 - .12, y0), (L / 2, y0 + .4), (L / 2 - .06, H * .68), (L / 2 - .3, H * .92), (L / 2 - .8, H), (-L / 2 + 1.0, H), (-L / 2 + .42, H * .92), (-L / 2 + .08, H * .62), (-L / 2, y0 + .42)]
    lower = {0, 1, 9}
    prismz(p, prof, -D / 2, D / 2, key + " " + stripe + " " + trim, lambda i: 1 if i in lower else (2 if 3 <= i <= 7 else 0))
    for e, w in ((-1, Wall(p, (-L / 2, -D / 2), (L / 2, -D / 2))), (1, Wall(p, (L / 2, D / 2), (-L / 2, D / 2)))):
        k = -e
        w.poly([(k * a, y) for a, y in [(-L / 2 + .32, y0 + .03), (L / 2 - .14, y0 + .03), (L / 2 - .02, y0 + .4), (L / 2 - .03, y0 + band), (-L / 2 + .02, y0 + band), (-L / 2 + .02, y0 + .42)]], .014, stripe)
        for a in ((-L * .28, L * .02) if e < 0 else (-L * .2, L * .2)):
            wd = L * .2
            sash(w, a, H * .5, H * .76, wd, trim, "glow_window" if lit and a < 0 else "glass", 1, 0, .07)
        if e < 0:
            w.box(L * .29, (y0 + H * .8) / 2, .72, H * .8 - y0, .05, trim, .03)
            w.quad(L * .29, H * .62, .4, .34, .07, "glass")
            w.box(L * .29 - .26, H * .42, .06, .06, .06, "iron", .08)
        c(p, .33, .16, (L * .06, .33, e * (D / 2 - .02)), "iron", 10, "z")
        c(p, .15, .2, (L * .06, .33, e * (D / 2 - .02)), trim, 6, "z")
    b(p, (.7, .1, .6), (.1, H + .03, 0), "glass", 0)                                       # roof hatch


@house("Place_CaravanHotel", (14, 8, 9), 5000, dict(wood_d="wood", blossom_d="coral", grass_l="grass"))
def caravanhotel(r):
    """Three caravans that ran out of road, one on top of the other: three stars, one per floor. The best room is the one without a ladder."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Sign")
    g = random.Random(3)
    X, Z0, Z1, H, T = 5.35, -1.0, 3.9, 2.55, .2
    ZC = (Z0 + Z1) / 2
    flat(fl, planks(-X, X, Z0, Z1, 5, ("wood", "wood_l", "wood"), .7)
         + [(q_, k) for q_, k in tiles(-6.6, -1.0, -4.45, Z0, 3, 2, lambda i, j: "grass" if (i + j) % 2 else "grass_d")] + tiles(1.0, 6.7, -4.45, Z0, 3, 2, lambda i, j: "grass_d" if (i + j) % 2 else "grass")
         + planks(-1.0, 1.0, -4.45, Z0, 2, ("wood_l", "wood"), .58))
    flat(fl, [(rect(-.7, .7, -.7, 1.5), "coral")], .034)
    flat(fl, tiles(2.44, 5.24, -.88, 3.78, 5, 8, lambda i, j: "white" if (i + j) % 2 else "mint"), .034)
    # ---- ground floor: a mobile home
    h = Hull(r, ws, ww, -X, X, Z0, Z1, H, T, "mint white white", S=[(-1.0, 1.0, 0, 2.2), (-4.5, -2.0, 1.15, 2.05), (2.0, 4.5, 1.15, 2.05)], W=[(.5, 2.4, 1.15, 2.05)], E=[(.5, 2.4, 1.15, 2.05)], tones=(0, 1, 2))
    h.door("S", 0, "coral")
    for q, k in (("S", 1), ("S", 2), ("W", 0), ("E", 0)):
        h.glass(q, k, "white", "glass", 1)
    for q in "SW":                                                       # the painted wave
        w = h.out(q, False)
        for a0, a1 in _gaps(-w.L / 2 - .1, w.L / 2 + .1, [(-1.2, 1.2)] if q == "S" else []):
            w.quad((a0 + a1) / 2, .55, a1 - a0, .5, .014, "mint")
            w.box((a0 + a1) / 2, .1, a1 - a0, .18, .1, "iron", .0)
    fS = h.out("S", False)
    for x in (-3.25, 3.25):
        c(r, .4, .2, (x, .4, Z0 - .16), "iron", 12, "z")
        c(r, .18, .26, (x, .4, Z0 - .16), "white", 8, "z")
    for e in (-1, 1):                                                       # drawbar in the west
        s(r, (-5.4, .4, ZC + e * .7), (-6.8, .45, ZC), .1, "iron")
    c(r, .1, .7, (-6.75, .38, ZC), "iron", 6)
    ball(r, (-6.85, .5, ZC), .1, "coral", 6)
    pr = [(-2.62, H - .06), (-2.62, H + .1), (-2.2, H + .38), (2.2, H + .38), (2.62, H + .1), (2.62, H - .06)]
    prism(top, pr, X + .16, (0, 0, ZC), "mint white white")
    for z, k in ((ZC - 1.55, "mint"), (ZC + 1.55, "mint")):                                     # stripes over the roof, a hatch
        b(top, (2 * X + .34, .03, .42), (0, H + .385, z), k, 0)
    b(top, (.9, .16, .7), (4.1, H + .44, ZC), "mint glass glass", 0)
    c(top, .16, .5, (4.6, H + .6, 3.2), "iron", 7)
    # ---- first and second floor
    for x, z in ((-3.4, 2.6), (-3.4, .5), (1.0, 2.6), (1.0, .5)):
        b(top, (.3, .34, .9), (x, H + .5, z), "wood", 0)
    p1 = bev.grp("van1", top, (-1.2, H + .62, 1.5), rot_y=-9)
    van(p1, 6.4, 2.5, 2.45, "white", "coral", lit=True)
    y2 = H + .62 + 2.45
    for x, z in ((-1.7, 1.0), (-1.7, 2.1), (1.2, 1.0), (1.2, 2.1)):
        b(top, (.26, .26, .7), (x, y2 + .08, z), "wood", 0)
    p2 = bev.grp("van2", top, (-.2, y2 + .18, 1.55), rot_y=13)
    van(p2, 4.5, 2.1, 2.0, "white", "mint", lit=True)
    s(top, (-.2, y2 + 2.1, 1.7), (-.2, 7.98, 1.7), .06, "iron")
    for y, L in ((7.55, .5), (7.8, .34)):
        s(top, (-.2 - L, y, 1.7), (-.2 + L, y, 1.7), .05, "iron")
    # a porch on stilts with a rail and flower pots, that is the balcony of the first floor
    b(top, (4.6, .1, 1.1), (.9, H + .56, -.75), "wood_d wood wood_l", 0)
    for x in (-1.3, .9, 3.1):
        s(top, (x, H + .6, -1.24), (x, H + 1.5, -1.24), .07, "white")
    s(top, (-1.36, H + 1.5, -1.24), (3.16, H + 1.5, -1.24), .08, "white")
    s(top, (-1.36, H + 1.05, -1.24), (3.16, H + 1.05, -1.24), .06, "white")
    for x in (-1.2, 1.2, 3.0):
        s(top, (x, H + .5, -1.2), (x, H - .1, Z0 - .05), .09, "wood")
    for x, k in ((-.6, "coral"), (.2, "hazard"), (1.9, "mint"), (2.5, "white")):       # washing on the rail
        b(top, (.5, .56, .05), (x, H + 1.2, -1.3), k, 0)
    # ladders
    ladder(top, -5.72, 3.0, .02, 3.9, "wood", "z", .5, .42)
    lx = lambda t: (-4.6 + t * 1.0, 3.1 + t * 2.9, -.2 + t * .5)
    for e in (-1, 1):
        s(top, tuple(Vector(lx(0)) + Vector((0, 0, e * .22))), tuple(Vector(lx(1)) + Vector((0, 0, e * .22))), .06, "wood")
    for i in range(7):
        q = Vector(lx((i + .6) / 7))
        s(top, tuple(q - Vector((0, 0, .22))), tuple(q + Vector((0, 0, .22))), .06, "wood")
    b(top, (1.2, .1, 1.1), (-4.5, H + .42, .0), "wood_d wood wood_l", 0)
    # ---- the sign
    SX, SZ = 6.25, -1.9
    b(r, (.16, 7.4, .16), (SX, 3.7, SZ + .16), "iron", 0)
    b(r, (.9, .2, .9), (SX, .1, SZ + .1), "wood_d", 0)
    b(r, (1.2, 5.1, .22), (SX, 4.75, SZ), "coral coral white", 0)
    w, wl = Wall(r, (SX - .6, SZ - .11), (SX + .6, SZ - .11)), Wall(lit, (SX - .6, SZ - .11), (SX + .6, SZ - .11))
    for i, ch in enumerate("HOTEL"):
        wl.text(ch, 0, 6.3 - i * .92, .46, "glow_white", .014, .27)
    for i in range(3):
        star(w, -.36 + .36 * i, 2.42, .16, .014, "hazard" if i < 2 else "white")
    wW = Wall(lit, (SX - .6, SZ + .11), (SX - .6, SZ - .11))
    for i in range(9):
        wW.quad(0, 2.5 + i * .56, .1, .1, .014, "glow_white")
    col(r, "Sign", (.9, 3, .9), (SX, 1.5, SZ))
    # ---- in front: awning, two deckchairs, the flamingo that came with the third caravan
    for i in range(6):
        x0 = 1.9 + i * .56
        P = [(x0, 2.42, Z0 - .1), (x0 + .56, 2.42, Z0 - .1), (x0 + .56, 2.0, -3.3), (x0, 2.0, -3.3)]
        k = "coral" if i % 2 else "white"
        skin(top, [([(x, y + .06, z) for x, y, z in P], k, (0, 1, 0)), (P, k, (0, -1, 0)), ([(x0, 1.78, -3.3), (x0 + .56, 1.78, -3.3), (x0 + .56, 2.06, -3.3), (x0, 2.06, -3.3)], k, (0, 0, -1))])
    for x in (1.95, 5.2):
        s(top, (x, 0, -3.25), (x, 2.02, -3.25), .07, "white")
    for x, k in ((2.8, "mint"), (4.2, "coral")):
        p = spot(r, x, -2.3, 12 if k == "mint" else -8)
        for e in (-1, 1):
            s(p, (e * .32, .0, -.55), (e * .32, .9, .5), .06, "wood_l")
            s(p, (e * .27, .0, .5), (e * .27, .62, -.4), .06, "wood_l")
        P = [(-.27, .5, -.38), (.27, .5, -.38), (.27, .3, 0), (-.27, .3, 0), (-.27, .86, .44), (.27, .86, .44)]
        hexbox(p, [P[0], P[1], P[2], P[3]], [(x_, y + .04, z) for x_, y, z in P[:4]], k)
        hexbox(p, [P[3], P[2], P[5], P[4]], [(x_, y + .04, z - .03) for x_, y, z in (P[3], P[2], P[5], P[4])], k)
        s(p, (-.32, .02, .5), (.32, .02, .5), .06, "wood_l")
        s(p, (-.34, .86, .46), (.34, .86, .46), .06, "wood_l")
    c(r, .3, .05, (3.5, .5, -1.75), "white", 8)
    c(r, .05, .5, (3.5, .25, -1.75), "iron", 5)
    for x, z, t in ((-2.6, -2.6, 20), (-3.3, -3.4, -30)):
        p = spot(r, x, z, t)
        s(p, (.04, 0, 0), (.0, .62, 0), .035, "iron")
        s(p, (-.1, 0, .03), (-.06, .62, .03), .035, "iron")
        prism(p, [(-.12, .1), (.1, .0), (.34, .16), (.06, .3), (-.16, .26)], .11, (0, .55, 0), "blossom_d")
        tube(p, [(0, .76, -.1), (0, .98, -.24), (0, 1.17, -.18), (0, 1.14, -.34)], .045, "blossom_d", 5)
        cone(p, (0, 1.13, -.33), .045, .14, "iron", 4, rot=(-110, 0, 0))
    board(r, -5.4, -2.6, 28, "ROOMS WITH|A VIEW", "white", "coral", 2.2, .84, 1.35, .14, "wood")
    for x, z in ((-1.75, -3.9), (1.75, -3.9)):
        flowers(r, [(x, z, .3)], round(x * 9 + 30), 0, ("coral", "white", "hazard"))
    for x, z, k in ((6.0, 4.05, "coral"), (6.5, 4.15, "mint"), (6.7, 3.6, "coral")):                   # gas bottles
        c(r, .2, .8, (x, .42, z), k, 8)
        c(r, .08, .16, (x, .88, z), "iron", 6)
    col(r, "Gas", (1.2, .9, 1.0), (6.35, .45, 3.9))
    # ---- inside: reception with the keys (all still there), the best room in the west, the washroom for all three floors
    h_ = Home(globals(), r, "mint white white", "coral", 2.35, .14)
    h_.wall("x", -1.95, Z0 + .1, Z1 - .1, [(.75, 1.5)])
    h_.wall("x", 2.35, Z0 + .1, Z1 - .1, [(.75, 1.5)])
    b(r, (1.9, 1.0, .66), (1.0, .5, 2.7), "wood_d wood white", 0)
    c(r, .1, .1, (.4, 1.05, 2.6), "hazard", 8, r2=.03)
    b(r, (.46, .06, .34), (1.2, 1.03, 2.66), "coral", 0)
    col(r, "Desk", (1.9, 1, .66), (1.0, .5, 2.7))
    n = h.inn("N")
    n.box(1.0, 1.6, 1.7, .9, .08, "wood_d", .03)
    n.many([(rc(.4 + .4 * (i % 4), 1.86 - .48 * (i // 4), .08, .2), "hazard") for i in range(8)], .08)
    chair(r, 1.0, 3.38, 180, "wood", "coral")
    b(r, (1.9, .36, .95), (-4.2, .2, 3.25), "wood_d wood wood", 0)
    b(r, (1.86, .2, .9), (-4.2, .46, 3.25), "white", 0)
    b(r, (1.2, .1, .93), (-3.88, .56, 3.25), "coral", 0)
    b(r, (.4, .14, .6), (-4.9, .6, 3.25), "mint", 0)
    col(r, "Bed", (1.9, .7, .95), (-4.2, .35, 3.25))
    h_.night(-2.98, 3.5, 0, "wood", "hazard")
    n.box(-4.2, 1.75, 1.1, .75, .06, "hazard", .02)                             # picture of the sea, of the caravan by the sea
    n.many([(rc(-4.2, 1.88, .94, .33), "mint"), (rc(-4.2, 1.57, .94, .28), "wood_l")], .064)
    n.quad(-4.05, 1.68, .3, .18, .078, "coral")
    h_.tub(4.3, 3.36, 0, 1.7, "white", "mint", "iron")
    h_.toilet(2.8, 3.4, 0, "white", "coral")
    h_.basin(4.95, 1.7, 90, "white", "glass", "coral", "iron")
    NOTES["Place_CaravanHotel"] = ("Entrance: south, x 0 (2.0 m). Ground floor z -0.9..3.8: bedroom x -5.2..-2, reception x -1.9..2.3, washroom x 2.4..5.2, doors at z 0.75 (1.5 m). Boxes: (-4.6, 0.0, 270), (4.6, 0.0, 90). The upper caravans, the balcony and the awning are "
                                   "in Roof and go while the player is inside; not walkable. Light_Sign: HOTEL.")


@house("Place_FieldHospital", (14, 5, 8), 5000)
def hospital(r):
    """BE PATIENT. The first in the queue is still sitting there with his number. Heart instead of a cross: the cross belongs to somebody else."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    X, Z, H, T = 6.45, 3.3, 2.05, .1
    flat(fl, planks(-X, X, -Z, Z, 8, ("canvas", "white", "canvas"), 1.1) + [(rect(-1.5, 1.5, -4.0, -Z), "canvas_d"), (rect(-7, -X, -1.4, 1.4), "canvas_d")])
    flat(fl, [(rect(-5.9, 5.9, .55, .67), "mint_d")], .034)
    h = Hull(r, ws, ww, -X, X, -Z, Z, H, T, "canvas white white", S=[(-1.1, 1.1, 0, 2.0)], W=[(-1.0, 1.0, 0, 2.0)], tones=(0, 1, 2), cut=.95)
    for q in "SWNE":                                                      # hem, seams, plastic windows
        w, wu = h.out(q, False), h.out(q)
        L = w.L / 2 + (.05 if q in "SN" else -.05)
        hole = [(-1.1, 1.1)] if q in "SW" else []
        for a0, a1 in _gaps(-L, L, hole):
            w.quad((a0 + a1) / 2, .16, a1 - a0, .28, .014, "mint_d")
            n = max(1, round((a1 - a0) / 1.9))
            for i in range(n):
                a = a0 + (a1 - a0) * (i + .5) / n
                wu.quad(a, 1.5, .8, .5, .014, "mint_d")
                wu.quad(a, 1.5, .66, .36, .026, "glass")
    for q, a in (("S", 0), ("W", 0)):                                         # the flaps are rolled aside
        wd = 1.1 if q == "S" else 1.0
        for e in (-1, 1):
            x = a + e * (wd + .06)
            w = h.w[q]
            c(r, .1, .9, w.at(x, .47, .05), "canvas_d", 7)
            c(h.up[q], .1, 1.06, w.at(x, 1.5, .05), "canvas_d", 7)
    # ---- tent roof with two peaks
    xs = [-6.95, -5.2, -3.5, -1.75, 1.75, 3.5, 5.2, 6.95]
    ry = [4.0, 4.3, 4.88, 4.4, 4.4, 4.88, 4.3, 4.0]
    ey = [1.9, 1.98, 1.98, 1.98, 1.98, 1.98, 1.98, 1.9]
    ZE = 3.72
    G = [[(x, ey[i], -ZE), (x, ry[i], 0), (x, ey[i], ZE)] for i, x in enumerate(xs)]
    shell(top, G, lambda i, j: .06, "white mint canvas", lambda p, i, j: 2 if p != "top" else i % 2)["held"] = True
    F = []
    for e in (-1, 1):                                                    # valance
        for i in range(7):
            x0, x1, y0, y1 = xs[i], xs[i + 1], ey[i], ey[i + 1]
            F.append(([(x0, y0, e * (ZE + .005)), (x1, y1, e * (ZE + .005)), (x1, y1 - .2, e * (ZE + .005)), ((x0 + x1) / 2, (y0 + y1) / 2 - .32, e * (ZE + .005)), (x0, y0 - .2, e * (ZE + .005))], "mint" if i % 2 == 0 else "white", (0, 0, e)))
    skin(top, F)
    for x in (-3.5, 3.5):
        c(r, .07, 1.0, (x, .5, 0), "wood", 7)
        c(top, .07, 4.0, (x, 3.02, 0), "wood", 7)
        cone(top, (x, 4.8, 0), .2, .2, "poppy", 7)
        col(r, "Pole", (.2, 2.5, .2), (x, 1.25, 0))
    sl = Vector((0, 4.4 - 1.98, ZE)).normalized()                                # the slope between the peaks is flat
    nn = Vector((0, ZE, -(4.4 - 1.98))).normalized()
    on = lambda a, t, o: tuple(Vector((a, 1.98, -ZE)) + sl * t + nn * o)
    skin(top, [([on(a, t, .02) for a, t in heart(0, 2.3, 1.35)], "poppy", tuple(nn))])
    a_ = math.radians(35)
    bar = lambda L, W, o, k, dx=0: skin(top, [([on(dx * math.cos(a_) + u * math.cos(a_) - v * math.sin(a_), 2.35 + dx * math.sin(a_) + u * math.sin(a_) + v * math.cos(a_), o) for u, v in ((-L, -W), (L, -W), (L, W), (-L, W))], k, tuple(nn))])
    bar(.95, .2, .034, "canvas")
    bar(.26, .2, .046, "canvas_d")
    for e, q in ((-1, Wall(ww, (-X - .05, Z), (-X - .05, -Z))), (1, Wall(top, (X + .05, -Z), (X + .05, Z)))):      # gables
        q.slab(.08, [([(-3.25, H - .02), (3.25, H - .02), (0, 4.0)], 0, 0, 0)], "canvas")
        q.poly(heart(0, 2.95, .42), .054, "poppy")
    for x, y in zip(xs[::2] + xs[-1:], ey[::2] + ey[-1:]):
        for e in (-1, 1):
            s(r, (x, y - .05, e * ZE), (x * 1.002, .05, e * 3.95), .035, "wood")
            b(r, (.08, .24, .08), (x, .1, e * 3.94), "wood", 0)
    # ---- porch sign
    board(r, 2.6, -3.93, 0, "BE PATIENT", "white", "poppy", 2.3, .5, .95, .14, "wood")
    # ---- four beds, curtains between them
    inn = group(r, "Inner_1")
    for i in range(4):
        x = -5.1 + i * 2.45
        for zz, hh in ((3.05, 1.05), (1.0, .7)):
            for e in (-1, 1):
                bx(r, (.05, hh, .05), (x + e * .45, hh / 2, zz), "steel")
            bx(r, (.9, .05, .05), (x, hh - .03, zz), "steel")
            bx(r, (.9, .05, .05), (x, hh - .26, zz), "steel")
        b(r, (.92, .16, 2.02), (x, .46, 2.03), "white", 0)
        b(r, (.96, .1, 1.3), (x, .53, 1.72), ("mint", "poppy", "mint", "canvas")[i], 0)
        b(r, (.62, .13, .38), (x, .6, 2.76), "white", 0, rot_y=(0, 8, -12, 0)[i])
        col(r, "Bed", (1.0, .9, 2.1), (x, .45, 2.03))
        if i < 3:
            cx = x + 1.22
            s(inn, (cx, 1.95, .7), (cx, 1.95, 3.2), .04, "steel")
            s(inn, (cx, .02, .72), (cx, 1.95, .72), .04, "steel")
            zs = [1.1 + .28 * k for k in range(8)] if i != 1 else [2.1 + .16 * k for k in range(8)]
            V = []
            for k, z in enumerate(zs):
                V += [(cx + (.05 if k % 2 else -.05), .3, z), (cx + (.05 if k % 2 else -.05), 1.94, z)]
            faces = []
            for k in range(7):
                q0, q1 = V[2 * k], V[2 * k + 2]
                u0, u1 = V[2 * k + 1], V[2 * k + 3]
                kk = "mint" if k % 2 else "mint_d"
                faces += [([q0, q1, u1, u0], kk, (-1, 0, 0)), ([(a + .02, y, z) for a, y, z in (q0, q1, u1, u0)], kk, (1, 0, 0))]
            skin(inn, faces)
    for x, k in ((-4.42, "poppy"), (2.93, "glass")):                                   # drips
        s(r, (x, .03, 2.7), (x, 1.75, 2.7), .05, "steel")
        b(r, (.36, .05, .36), (x, .05, 2.7), "steel", 0)
        s(r, (x - .14, 1.75, 2.7), (x + .14, 1.75, 2.7), .04, "steel")
        b(r, (.16, .26, .07), (x - .1, 1.58, 2.7), k, 0)
    # ---- the doctor's room behind a wall of canvas: his table under the lamp
    h_ = Home(globals(), r, "canvas white white", "wood", 1.9, .08)
    h_.wall("x", 3.5, -Z + .06, -.1, [(-1.35, 1.6)])
    h_.wall("x", 3.5, .1, Z - .06)
    b(r, (.74, .12, 1.9), (5.95, .84, 1.85), "steel mint mint", 0)
    b(r, (.5, .1, .36), (5.95, .94, 2.5), "white", 0)
    for e in (-1, 1):
        bx(r, (.6, .78, .1), (5.95, .4, 1.85 + e * .7), "steel")
    col(r, "Table", (.76, 1, 1.9), (5.95, .5, 1.85))
    # ---- medicine table and the waiting line: one skeleton, number 1
    b(r, (.7, .06, 1.9), (6.0, .86, -.6), "steel", 0)
    b(r, (.62, .05, 1.8), (6.0, .3, -.6), "steel", 0)
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(r, (.05, .84, .05), (6.0 + ex * .3, .42, -.6 + ez * .88), "steel")
    for i, (z, k, hh) in enumerate(((-1.3, "poppy", .22), (-1.05, "glass", .3), (-.8, "wood", .18), (-.2, "mint_d", .26), (.1, "glass", .2))):
        c(r, .075, hh, (6.0 - .06 * (i % 2), .88 + hh / 2, z), k, 7)
    b(r, (.44, .24, .34), (6.0, .45, -.2), "white", 0)
    b(r, (.4, .22, .4), (6.0, .44, -1.0), "canvas_d", 0)
    col(r, "Table", (.8, 1, 2.0), (6.0, .5, -.6))
    for i in range(3):
        chair(r, 1.75 + i * .62, -2.8, 180, "wood", "mint_d")
    col(r, "Chairs", (1.8, .9, .5), (2.37, .45, -2.8))
    p = spot(r, 2.37, -2.8, 180)                                             # he waits
    bx(p, (.3, .12, .2), (0, .56, .02), "white")
    s(p, (0, .6, .06), (0, 1.12, .1), .07, "white")
    for i in range(3):
        bx(p, (.32 - .04 * abs(i - 1), .05, .2), (0, .8 + .11 * i, .05), "white")
    b(p, (.21, .22, .22), (.0, 1.27, .02), "white", 0, rot_y=14)
    q = Wall(p, (-.1, -.1), (.1, -.1))
    for e in (-1, 1):
        bx(p, (.055, .06, .02), (e * .05 - .02, 1.29, -.1), "iron")
        s(p, (e * .1, .54, 0), (e * .13, .52, -.42), .06, "white")
        s(p, (e * .13, .54, -.42), (e * .13, .03, -.36), .05, "white")
        bx(p, (.08, .05, .2), (e * .13, .045, -.44), "white")
        s(p, (e * .18, 1.02, .06), (e * .24, .78, -.06), .05, "white")
        s(p, (e * .24, .78, -.06), (e * .08, .66, -.3), .045, "white")
    c(p, .19, .04, (0, 1.4, .02), "wood", 9)
    c(p, .12, .14, (0, 1.47, .02), "wood", 9)
    b(p, (.24, .2, .02), (0, .74, -.32), "poppy", 0)
    Wall(p, (-.12, -.33), (.12, -.33)).text("1", 0, .67, .09, "white", .014, .26)
    hold(p)
    NOTES["Place_FieldHospital"] = ("Entrances: south x 0 (2.2 m), west z 0 (2.0 m). Beds stand along the north wall (z 1..3.1), aisle z -3.2..0.9 with two thin poles at x +-3.5. "
                                    "The doctor has x 3.6..6.4, door z -1.35 (1.6 m). Boxes: (-4.6, -2.7, 180), (4.7, -2.7, 180), (4.4, 2.75, 0). Inner_1: rails and curtains between the beds.")


@house("Place_Exchange", (7, 5, 6), 5000, dict(char="petrol_d", wood_d="wood", wood_l="wood", concrete="concrete_l", grass_d="grass", grass_l="grass"))
def exchange(r):
    """The smallest bank of the country, with the biggest coin. Every rate is a line, and the pig on the counter has paid out."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    X, Z0, Z1, H, T = 3.05, -1.75, 2.8, 3.1, .3
    zc = (Z0 + Z1) / 2
    flat(fl, tiles(-X, X, Z0, Z1, 6, 5, lambda i, j: "white" if (i + j) % 2 else "petrol_l") + [(rect(-3.5, 3.5, -3.0, Z0), "concrete_l")])
    flat(fl, [(rect(-.75, .75, -2.9, .1), "poppy")], .034)
    h = Hull(r, ws, ww, -X, X, Z0, Z1, H, T, "cream cream mint", S=[(-1.0, 1.0, 0, 2.4)], tones=(0, 1, 2))
    h.door("S", 0, "brass", .16)
    f, fl_ = h.out("S"), h.out("S", False)
    for e in (-1, 1):
        fl_.box(e * 2.2, .2, 2.0, .36, .1, "concrete", .0)
        f.box(e * 2.12, 1.78, 1.1, 1.1, .06, "petrol", .01)                       # closed shutters with a brass ring
        f.many([(rc(e * 2.12, 1.4 + .19 * i, .94, .05), "petrol_d") for i in range(5)], .054)
    for q in "WNE":
        w = h.out(q, False)
        w.box(0, .2, w.L + (.1 if q == "N" else .28), .36, .1, "concrete", .0)
    # ---- portico: four columns, broken pediment, the coin stands in the gap
    ZP = -2.72
    for x in (-2.9, -1.4, 1.4, 2.9):
        b(r, (.52, .16, .52), (x, .1, ZP), "concrete", 0)
        c(r, .19, .8, (x, .56, ZP), "cream", 10)
        c(ws, .19, 1.94, (x, 2.0, ZP), "cream", 10, r2=.165)
        b(ws, (.46, .16, .46), (x, 3.02, ZP), "brass", 0)
        col(r, "Column", (.45, 3, .45), (x, 1.5, ZP))
    b(top, (6.7, .56, 1.26), (0, H + .26, -2.45), "cream cream white", 0)
    b(top, (6.95, .12, 1.4), (0, H + .58, -2.45), "brass", 0)
    w = Wall(top, (-3.35, -3.08), (3.35, -3.08))
    w.text("EXCHANGE", 0, H + .07, .27, "petrol_d", .014, .26, 1.6)
    for e in (-1, 1):
        hexbox(top, [(e * 3.4, H + .62, -3.05), (e * .8, H + .62, -3.05), (e * .8, H + .62, -1.95), (e * 3.4, H + .62, -1.95)],
               [(e * 3.4, H + .7, -3.05), (e * .8, H + 1.22, -3.05), (e * .8, H + 1.22, -1.95), (e * 3.4, H + .7, -1.95)], "cream cream petrol")
        s(top, (e * 3.42, H + .74, -3.06), (e * .72, H + 1.28, -3.06), .16, "brass", .14)
        ball(top, (e * .86, H + 1.3, -2.7), .13, "brass", 7)
    CY = H + 1.21
    c(top, .68, .22, (0, CY, -2.72), "brass", 18, "z")
    w = Wall(top, (-1, -2.83), (1, -2.83))
    w.disc(0, CY, .66, .014, "brass", 18)
    w.disc(0, CY, .56, .026, "hazard", 18)
    w.text("0", 0, CY - .33, .41, "brass", .04, .24)
    # roof of the hall
    stack(top, [rct(3.32, 2.35, H - .02, at=(0, zc + .05)), rct(3.32, 2.35, H + .2, at=(0, zc + .05)), rct(2.4, 1.4, H + .75, at=(0, zc + .2)), rct(2.3, 1.3, H + .75, at=(0, zc + .2))], "petrol cream petrol", lambda k, i: 1 if k < 1 else 0)
    b(top, (1.6, .3, 1.0), (0, H + .86, zc + .2), "petrol_d cream glass", 0)
    # ---- the board of rates: outside in the west, once more inside
    flags = (("poppy", "white"), ("petrol", "hazard"), ("mint", "white"), ("white", "poppy"), ("hazard", "petrol_d"))

    def rates(w, a, y, wd):
        w.box(a, y, wd, 1.5, .08, "brass", .02)
        w.quad(a, y, wd - .14, 1.36, .072, "char")
        w.text("RATES", a, y + .42, .13, "hazard", .086, .24, 1.5)
        for i, (k0, k1) in enumerate(flags):
            yy = y + .25 - .2 * i
            u = a - wd / 2 + .3
            w.many([(rc(u - .07, yy, .14, .13), k0), (rc(u + .07, yy, .14, .13), k1), (rc(a + .02, yy, .3, .035), "white"), (rc(a + .5, yy, .3, .035), "white")], .086)
    rates(h.out("W"), 0, 1.98, 1.9)
    rates(h.inn("N"), -1.2, 1.95, 1.9)
    # ---- counter with glass, open safe, the pig
    zq = .72
    b(r, (3.6, .98, .5), (-1.1, .5, zq), "wood_d wood wood_l", 0)
    for i in range(4):
        Wall(r, (-2.9, zq - .25), (.7, zq - .25)).quad(-1.32 + i * .88, .5, .7, .62, .014, "wood_l")
    for x in (-2.86, -1.1, .65):
        bx(r, (.07, .84, .07), (x, 1.4, zq), "brass")
    bx(r, (3.58, .07, .09), (-1.11, 1.83, zq), "brass")
    for x0, x1, y0 in ((-2.82, -1.14, 1.24), (-1.06, .61, 1.24)):
        bx(r, (x1 - x0, 1.8 - y0, .035), ((x0 + x1) / 2, (1.8 + y0) / 2, zq), "glass")
    col(r, "Counter", (3.6, 1, .5), (-1.1, .5, zq))
    s_ = spot(r, 2.45, 2.25, 20)
    b(s_, (.8, 1.1, .1), (0, .56, .28), "petrol_d", 0)
    for e in (-1, 1):
        b(s_, (.1, 1.1, .6), (e * .36, .56, 0), "petrol", 0)
    for y in (.06, .56, 1.08):
        b(s_, (.76, .08, .6), (0, y, .0), "petrol", 0)
    d_ = bev.grp("door", s_, (-.4, 0, -.3), rot_y=68)
    b(d_, (.78, 1.02, .1), (-.39, .56, 0), "petrol", 0)
    c(d_, .15, .06, (-.42, .6, -.07), "brass", 8, "z")
    b(s_, (.1, .05, .06), (.1, .63, -.1), "brass", 0)                                # one coin left
    col(r, "Safe", (.9, 1.1, .8), (2.45, .55, 2.25))
    p = spot(r, .25, zq + .02, 25, .98)
    ball(p, (0, .19, .0), .14, "poppy", 8)
    b(p, (.1, .09, .06), (-.15, .2, 0), "poppy", 0)
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(p, (.05, .1, .05), (ex * .07, .05, ez * .06), "poppy")
    chair(r, -.4, 1.45, 0, "wood", "poppy")
    flowers(r, [(-3.2, -1.95 + .0, .2), (3.25, -1.98, .22)], 5, 0, ("poppy", "white", "hazard"))
    NOTES["Place_Exchange"] = ("Entrance: south between the columns, x 0 (2.0 m). Hall in front of the counter x -2.9..2.9, z -1.6..0.4; behind it z 1.0..2.6, gap at x 0.7..2.9 (2.2 m). "
                               "Boxes: (-2.4, -1.0, 270), (2.4, -1.0, 90), (-2.4, 1.8, 270).")


def broken(w, line, holes, t, key, tones=(0, 1, 2)):
    """Ruined wall: line [(a, y)] is its torn upper edge, holes (a0, a1, y0, y1)."""
    xs = sorted({p[0] for p in line} | {q for h in holes for q in h[:2]})
    top = lambda a: next(y0 + (y1 - y0) * (a - a0) / (a1 - a0) for (a0, y0), (a1, y1) in zip(line, line[1:]) if a0 - 1e-6 <= a <= a1 + 1e-6)
    out = []
    for p, q in zip(xs, xs[1:]):
        yp, yq = top(p + 1e-5), top(q - 1e-5)
        lo = 0.0
        for h in sorted((h for h in holes if h[0] < (p + q) / 2 < h[1]), key=lambda h: h[2]):
            if h[2] > lo + .02:
                out.append(([(p, lo), (q, lo), (q, h[2]), (p, h[2])],) + tones)
            lo = h[3]
        if min(yp, yq) > lo + .02:
            out.append(([(p, lo), (q, lo), (q, yq), (p, yp)],) + tones)
    w.slab(t, out, key)


@house("Place_TruckHall", (16, 7, 10), 5000, dict(iron="asphalt_d", wood_l="wood", rubber="asphalt_d", wood_d="wood", concrete="concrete_l"))
def truckhall(r):
    """They took the truck apart down to the last screw, sorted it, numbered it, and found a ham roll. Nobody knows how it goes together again."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(16)
    X, Z, H, T = 7.6, 4.55, 4.2, .3
    flat(fl, tiles(-X, X, -Z, Z, 8, 5, lambda i, j: g.choice(("concrete_l", "concrete_l", "concrete_w"))) + [(rect(-8, -X, -.9, 3.3), "asphalt_d"), (rect(3.6, 6.4, -5, -Z), "asphalt_d")])
    flat(fl, [(blot(1.6, 1.3, .9, 3, 9), "asphalt_d"), (blot(-6.3, 1.6, .5, 4, 8), "asphalt_d")] + [(rect(-7.3, 6.2, z, z + .12), "hazard") for z in (-.72, 2.98)], .034)
    h = Hull(r, ws, ww, -X, X, -Z, Z, H, T, "concrete_l petrol petrol_l", S=[(3.8, 6.2, 0, 2.6), (-5.9, -3.3, 2.0, 3.0), (-1.9, .9, 2.0, 3.0)], W=[(-.7, 3.1, 0, 3.5)], N=(), E=[(-3.0, -.6, 1.7, 2.9)], tones=(0, 1, 2), cut=1.05)
    h.door("S", 0, "hazard", .2)
    h.door("W", 0, "hazard", .24)
    for q, k in (("S", 1), ("S", 2), ("E", 0)):
        h.glass(q, k, "steel", "glass", 2)
    for q in "SW":                                                         # ribs of the sheet metal, concrete foot
        w, wu = h.out(q, False), h.out(q)
        hole = [(h.a(q, 3.4), h.a(q, 6.6))] if q == "S" else [(h.a(q, 3.5), h.a(q, -1.1))]
        L = w.L / 2 + (.1 if q == "S" else -.1)
        for a0, a1 in _gaps(-L, L, hole):
            w.box((a0 + a1) / 2, .3, a1 - a0, .56, .14, "concrete_l", .0)
            n = round((a1 - a0) / .62)
            for i in range(n):
                a = a0 + (a1 - a0) * (i + .5) / n
                wu.quad(a, 1.53, .16, .82, .014, "petrol_l")
                wu.quad(a, 3.68, .16, .96, .014, "petrol_l")
    # sawtooth: glass looks to the west, the sheets fall to the east
    n, W = 4, (2 * X + .5) / 4
    for i in range(n):
        x0, x1 = -X - .25 + i * W, -X - .25 + (i + 1) * W
        y0, y1 = H - .02, H + 1.95
        hexbox(top, [(x0, y1, -Z - .3), (x1, y0 + .1, -Z - .3), (x1, y0 + .1, Z + .3), (x0, y1, Z + .3)], [(x0, y1 + .14, -Z - .3), (x1 + .04, y0 + .24, -Z - .3), (x1 + .04, y0 + .24, Z + .3), (x0, y1 + .14, Z + .3)], "steel steel steel")
        sl = lambda t, z, o=.0: (x0 + (x1 - x0) * t, y1 + .14 + (y0 + .1 - y1) * t + o, z)
        for k in range(6):                                                        # sheets, some of them newer
            za = -Z - .3 + (2 * Z + .6) * k / 6
            zb = za + (2 * Z + .6) / 6 - .05
            kk = g.choice(("steel_l", "steel_l", "petrol_l", "concrete_w"))
            skin(top, [([sl(.03, za + .03, .02), sl(.97, za + .03, .02), sl(.97, zb, .02), sl(.03, zb, .02)], kk, (0, 1, 0))])
        for e in (-1, 1):
            hexbox(top, [(x0 + .02, y0, e * (Z + .14)), (x1, y0, e * (Z + .14)), (x1, y0 + .12, e * (Z + .14)), (x0 + .02, y1, e * (Z + .14))],
                   [(x0 + .02, y0, e * (Z - .1)), (x1, y0, e * (Z - .1)), (x1, y0 + .12, e * (Z - .1)), (x0 + .02, y1, e * (Z - .1))], "petrol")
            s(top, (x0 - .02, y1 + .06, e * (Z + .3)), (x1, y0 + .16, e * (Z + .3)), .1, "hazard", .24)
        w = Wall(top, (x0 + .06, Z), (x0 + .06, -Z))
        w.box(0, (y0 + y1) / 2 + .05, 2 * Z - .1, y1 - y0 - .3, .06, "glass", 0)
        w.box(0, y0 + .12, 2 * Z + .2, .22, .16, "steel", .0)
        for k in range(7):
            w.box(-Z + .1 + (2 * Z - .2) * k / 6, (y0 + y1) / 2 + .05, .09, y1 - y0 - .1, .12, "steel", .02)
    for i, z in ((1, 2.6), (2, -2.6)):                                                # ventilators
        x = -X - .25 + i * W + .8
        c(top, .3, 1.0, (x, H + 1.8, z), "concrete_l", 9)
        rev(top, [(0, .3), (.1, .5), (.3, .46), (.44, .1)], (x, H + 2.28, z), "steel_l steel", 9, lambda k, i_: i_ % 2)
    f = h.out("S")
    f.box(1.55 - 3.05, 3.74, 6.0, .84, .1, "hazard", .06)
    f.text("TRUCK CHECK", 1.55 - 3.05, 3.45, .36, "asphalt_d", .124, .26, 1.45)
    # ---- the truck: ladder frame on stands, naked cab
    zt = 1.15
    for e in (-1, 1):
        b(r, (7.6, .2, .14), (-.6, .86, zt + e * .46), "poppy_d", 0)
    for i in range(5):
        b(r, (.14, .16, .92), (-4.2 + i * 1.65, .86, zt), "poppy_d", 0)
    for x in (-3.7, -2.4, 2.3):
        c(r, .08, 1.9, (x, .7, zt), "steel", 7, "z")
        b(r, (.4, .3, .4), (x, .66, zt), "steel", 0)
    for x in (-4.2, -1.2, 2.9):
        for e in (-1, 1):
            hexbox(r, [(x + u * .24, .0, zt + e * .5 + v * .24) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(x + u * .09, .78, zt + e * .5 + v * .09) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))], "hazard")
    p = spot(r, 2.55, zt, 0, .925)
    b(p, (1.8, .16, 2.1), (0, .1, 0), "poppy_d", 0)
    b(p, (.12, .9, 2.1), (-.84, .6, 0), "poppy", 0)
    b(p, (.5, .72, 2.1), (.66, .5, 0), "poppy", 0)
    for e in (-1, 1):
        for x0, x1 in ((-.84, -.84), (.5, .86)):
            s(p, (x1, .8, e * 1.0), (x0, 1.86, e * 1.0), .1, "poppy")
    b(p, (1.5, .14, 2.2), (-.16, 1.9, 0), "poppy poppy poppy", 0)
    b(p, (.12, .24, 2.1), (-.84, 1.72, 0), "poppy", 0)
    b(p, (.5, .2, .6), (-.4, .26, -.45), "wood", 0)                                       # one seat, a wheel
    b(p, (.2, .7, .6), (-.7, .52, -.45), "wood", 0)
    hold(hoop(p, .22, .03, (.3, .98, -.45), "asphalt_d", 9, 4, "x"))
    s(p, (.3, .98, -.45), (.5, .7, -.45), .06, "asphalt_d")
    for e in (-1, 1):
        c(p, .14, .08, (.93, .45, e * .74), "concrete_l", 8, "x")
    col(r, "Truck", (7.8, 1.8, 2.1), (-.4, .9, zt))
    # ---- sorted: wheels at the wall, parts on a white sheet, each with its number
    for i in range(6):
        x = -5.4 + i * 1.12
        q = c(r, .5, .3, (x, .5, 4.1), "asphalt_d", 12, "z")
        c(r, .24, .34, (x, .5, 4.1), "hazard", 7, "z")
        Wall(r, (x - .2, 3.92), (x + .2, 3.92)).text(str((1, 2, 3, 4, 5, 8)[i]), 0, .4, .13, "asphalt_d", .02, .28)
    col(r, "Wheels", (6.8, 1, .5), (-2.6, .5, 4.1))
    flat(fl, [(rect(-6.2, 1.8, -2.55, -.95), "white")], .046)
    for i in range(10):
        for j in range(2):
            x, z = -5.8 + i * .8, -2.15 + j * .8
            k, y = g.randrange(6), .05
            if k == 0:
                c(r, .16, .14, (x, y + .07, z), "steel", 8)
                c(r, .07, .2, (x, y + .1, z), "asphalt_d", 6)
            elif k == 1:
                s(r, (x - .26, y + .05, z - .1), (x + .26, y + .05, z + .1), .09, "steel_l")
            elif k == 2:
                b(r, (.4, .16, .28), (x, y + .08, z), "poppy", 0)
            elif k == 3:
                hoop(r, .19, .045, (x, y + .04, z), "asphalt_d", 9, 4)
            elif k == 4:
                b(r, (.3, .26, .26), (x, y + .13, z), "steel petrol steel_l", 0, rot_y=20)
                c(r, .05, .14, (x, y + .3, z), "hazard", 5)
            else:
                for q in range(4):
                    c(r, .05, .07, (x - .2 + q * .13, y + .04, z), "steel_l", 6)
            flat(fl, [(rect(x - .1, x + .1, z - .36, z - .27), "hazard")], .058)
    for i, (x, z, ry) in enumerate(((7.05, 2.4, 0), (7.05, 1.1, 0))):                       # doors lean on the wall
        q = spot(r, x, z, 90, 0, (12, 90, 0))
        b(q, (1.0, .9, .08), (0, .46, 0), "poppy", 0)
        for e in (-1, 1):
            s(q, (e * .45, .9, 0), (e * .38, 1.5, 0), .07, "poppy")
        s(q, (-.4, 1.5, 0), (.4, 1.5, 0), .07, "poppy")
        b(q, (.2, .05, .04), (-.3, .74, -.05), "steel_l", 0)
    col(r, "Doors", (.6, 1.5, 2.4), (7.1, .75, 1.75))
    # the engine hangs from its crane
    b(r, (.16, 2.9, .16), (5.6, 1.46, 3.9), "hazard", 0)
    b(r, (1.2, .12, .9), (5.6, .07, 3.8), "hazard", 0)
    s(r, (5.6, 2.8, 4.0), (5.6, 2.8, 2.5), .14, "hazard", .2)
    s(r, (5.6, 2.2, 3.9), (5.6, 2.74, 3.2), .1, "hazard")
    s(r, (5.6, 2.75, 2.6), (5.6, 1.5, 2.6), .04, "asphalt_d")
    b(r, (.5, .55, .9), (5.6, 1.3, 2.6), "steel steel steel_l", 0)
    for i in range(3):
        for e in (-1, 1):
            b(r, (.22, .16, .2), (5.6 + e * .2, 1.6, 2.32 + i * .28), "petrol", 0)
    c(r, .2, .1, (5.6, 1.22, 2.13), "asphalt_d", 8, "z")
    col(r, "Crane", (1.2, 2.6, 2.2), (5.6, 1.3, 3.2))
    # and the find, under a lamp
    b(r, (.9, .95, .9), (2.7, .48, -3.95), "white", 0)
    b(r, (.5, .03, .4), (2.7, .97, -3.95), "petrol_l", 0)
    b(r, (.3, .07, .17), (2.7, 1.02, -3.95), "wood", 0, rot_y=20)
    b(r, (.33, .03, .19), (2.7, 1.065, -3.95), "poppy", 0, rot_y=20)
    b(r, (.29, .08, .16), (2.7, 1.115, -3.95), "wood", 0, rot_y=20)
    ew = Wall(r, (2.25, -3.5), (2.25, -4.4))                                             # its west side, that is the one the camera sees
    ew.quad(0, .6, .8, .5, .014, "hazard")
    ew.text("FOUND", 0, .64, .095, "asphalt_d", .026, .26, 1.45)
    ew.text("1 ROLL", 0, .42, .08, "asphalt_d", .026, .26, 1.45)
    col(r, "Find", (.9, 1.2, .9), (2.7, .6, -3.95))
    NOTES["Place_TruckHall"] = ("Entrances: west z 1.2 (3.8 m, the truck gate; one walks in left or right of the frame), south x 5 (2.4 m). Truck frame x -4.3..3.5, z 0.1..2.2, east aisle x 3.5..5.0. "
                                "South aisle z -4.4..0 with small parts on a white sheet (no collision). Boxes: (-6.7, -3.7, 270), (-1.0, -3.85, 180), (6.8, -1.8, 90).")


@house("Place_FarmRuin", (14, 7, 10), 5000, dict(wood_d="bark", straw="wood_l", concrete="concrete_w", grass_l="grass_d", poppy_d="poppy", blossom_d="blossom", mint="petrol_l", grass="grass_d", char="bark"))
def farmruin(r):
    """The farm was here before the border. Then somebody drew a line through the kitchen, right across the table: three plates here, two over there."""
    fl = group(r, "Floor")
    g = random.Random(61)
    X, Z, T = 6.3, 4.4, .46
    P = [q for q in planks(-2, X, -Z, Z, 12, ("wood", "wood_l", "wood"), .55)] + tiles(-X, -2, -Z, Z, 4, 8, lambda i, j: g.choice(("concrete_l", "concrete_w", "concrete_l", "grass_d")))
    flat(fl, P)
    out_ = [(blot(-1.3, -4.6, 1.5, 2, 9, .25), "soil"), (blot(5.4, -4.6, 1.4, 4, 9, .25), "grass_d"), (blot(-5.6, -4.6, 1.2, 5, 9, .3), "grass_d"), (blot(-6.3, 1.0, .75, 6, 9, 1.8), "grass_d"), (blot(6.4, 2.0, .6, 7, 9, 2.0), "grass_d"), (blot(0, 4.5, 2.6, 8, 9, .17), "grass_d")]
    for i, q in enumerate(out_):
        flat(fl, [q], .008 + .0005 * i)
    flat(fl, [(blot(-4.2, 2.2, 1.0, 9), "grass_d"), (blot(5.2, -3.2, .8, 10), "grass_d"), (blot(-1.0, 3.2, .6, 11), "soil")], .034)
    # the line
    XL = 2.95
    for i in range(9):
        z = -4.95 + i * 1.03
        flat(fl, [(rect(XL - .09, XL + .09, z, z + .66), "white")], .046)
    # ---- walls
    KEY = "concrete_w concrete_l cream"
    S, W_, N, E = Wall(r, (-X, -Z), (X, -Z)), Wall(r, (-X, Z), (-X, -Z)), Wall(r, (X, Z), (-X, Z)), Wall(r, (X, -Z), (X, Z))
    broken(S, [(-6.53, 1.15), (-5.7, 1.0), (-5.0, .62), (-3.6, .8), (-2.35, 1.0), (-.25, .95), (1.0, .7), (2.2, .32), (3.4, .4), (4.5, .85), (6.53, 1.1)], [(-2.3, -.3, 0, 3)], T, KEY)
    broken(W_, [(-4.17, 1.25), (-3.0, .9), (-1.5, .55), (.2, .3), (1.6, .75), (2.8, 1.0), (4.17, 1.0)], [], T, KEY)
    broken(N, [(-6.53, 3.7), (-4.4, 3.2), (-3.0, 3.35), (-.8, 3.1), (.6, 2.3), (1.5, 2.5), (2.6, 1.5), (4.3, 1.7), (5.4, 2.6), (6.53, 2.2)], [(-5.6, -4.3, 1.1, 2.3), (3.3, 4.4, .95, 2.4)], T, KEY)
    broken(E, [(-4.17, 1.7), (-3.2, 2.6), (-2.2, 3.3), (-1.3, 4.4), (-.5, 5.0), (.35, 4.75), (1.2, 4.5), (2.0, 3.6), (3.1, 3.2), (4.17, 3.5)], [(-2.0, -.8, 1.1, 2.4), (-.55, .45, 3.0, 3.9)], T, KEY)
    for w, a0, a1, y1, holes, sd in ((S, -6.4, 6.4, .8, [(-2.5, -.1, 0, 3), (1.4, 3.9, 0, 3)], 3), (W_, -4.1, 4.1, .8, [(-1.6, 1.8, 0, 3)], 4)):
        w.stones(a0, a1, .05, y1, sd, T / 2 + .014, holes, .42, ("concrete_d", "concrete_l", "concrete_w"), .3, .6)
    iN, iE = Wall(r, (-X, Z), (X, Z)), Wall(r, (X, Z), (X, -Z))
    iN.stones(-6.0, 6.0, .1, 3.0, 5, T / 2 + .014, [(-4.5, -3.2, .8, 3), (4.2, 5.7, .8, 3), (-.7, 0, 2.1, 3), (0, 6.3, 1.4, 3), (.7, 3.3, 0, 3)], .2, ("concrete_d", "concrete_l"), .34, .7)
    iE.stones(-4.0, 4.0, .1, 3.0, 6, T / 2 + .014, [(.6, 2.2, .9, 2.6), (2.0, 4.2, 1.6, 3), (-4.1, -3.2, 2.6, 3)], .2, ("concrete_d", "concrete_l"), .34, .7)
    for a, y0, y1, w, wd in ((4.95 - 0, 1.1, 2.3, iN, 1.3), (-3.85, .95, 2.4, iN, 1.1), (1.4, 1.1, 2.4, iE, 1.2)):         # old window frames, a sill, one curtain left
        for e in (-1, 1):
            w.box(a + e * (wd / 2 - .05), (y0 + y1) / 2, .1, y1 - y0, .2, "petrol_l", .0)
        w.box(a, y0 + .04, wd, .1, .5, "petrol_l", .1)
        w.box(a, y1 - .05, wd, .1, .2, "petrol_l", .0)
        w.box(a, (y0 + y1) / 2, .06, y1 - y0, .1, "petrol_l", .0)
    # inner wall with the sleeping room behind
    inn = group(r, "Inner_1")
    q = Wall(inn, (-2, -Z), (-2, Z))
    broken(q, [(-4.17, .9), (-3.3, .7), (-2.7, .9), (-.6, 1.3), (.4, 1.9), (1.4, 1.7), (2.6, 2.6), (4.17, 3.0)], [(-2.7, -.7, 0, 3)], .26, "concrete_w cream mint")
    # ---- chimney with the hearth, a kettle, one last stork's nest
    XC = 1.9
    for x0, x1, y0, y1 in ((XC - 1.05, XC - .62, 0, 1.45), (XC + .62, XC + 1.05, 0, 1.45), (XC - 1.05, XC + 1.05, 1.38, 2.2)):
        b(r, (x1 - x0, y1 - y0, .95), ((x0 + x1) / 2, (y0 + y1) / 2, 3.85), "concrete_d concrete_w concrete_l", 0)
    b(r, (1.3, 1.44, .1), (XC, .74, 4.14), "char", 0)
    b(r, (2.4, .14, 1.15), (XC, 2.2, 3.8), "wood_d", 0)
    hexbox(r, rct(1.0, .46, 2.24, at=(XC, 3.92)), rct(.5, .4, 3.3, at=(XC, 4.0)), "concrete_l")
    b(r, (.98, 3.3, .78), (XC, 4.84, 4.0), "concrete_d concrete_w concrete_l", 0)
    b(r, (1.16, .16, .96), (XC, 6.42, 4.0), "concrete_d", 0)
    for y, x, z, k in ((3.9, -.3, 0, "concrete_d"), (4.6, .2, 0, "concrete_l"), (5.3, -.12, 0, "concrete_d"), (5.9, .25, 0, "concrete_l")):
        b(r, (.4, .26, .81), (XC + x, y, 4.0), k, 0)
        b(r, (1.01, .24, .34), (XC, y + .35, 4.0 + x * .5), k, 0)
    hold(rev(r, [(0, .3), (.2, .52), (.28, .5), (.14, .1)], (XC, 6.48, 4.0), "straw bark", 9, lambda k, i: i % 2))
    ball(r, (XC + .1, 6.72, 4.0), .13, "white", 6)
    ball(r, (XC - .14, 6.7, 3.9), .12, "white", 6)
    hold(c(r, .26, .3, (XC, .42, 3.7), "char", 9, r2=.2))
    hold(hoop(r, .22, .02, (XC, .6, 3.7), "char", 8, 4, "z"))
    for i in range(3):
        log(r, (XC - .35, .1, 3.7 + .1 * i), (XC + .35, .13, 3.6 + .16 * i), .07, "wood_d wood_l", 6)
    # ---- the table, laid for five
    TZ, TW = .35, 2.9
    b(r, (TW, .07, 1.3), (XL, .77, TZ), "cream", 0)
    for e in (-1, 1):
        skin(r, [([(XL - TW / 2 + i * TW / 8, .8, TZ + e * .66), (XL - TW / 2 + (i + 1) * TW / 8, .8, TZ + e * .66), (XL - TW / 2 + (i + .5) * TW / 8, .52 if i % 2 else .58, TZ + e * .665)], "cream", (0, 0, e)) for i in range(8)])
        for q in (-1, 1):
            b(r, (.1, .76, .1), (XL + e * 1.25, .38, TZ + q * .5), "wood_d", 0)
    b(r, (.16, .03, 1.34), (XL, .8, TZ), "poppy", 0)
    seats = ((-.95, -1), (-.95, 1), (-.35, -1), (.85, -1), (.85, 1))
    for i, (dx, e) in enumerate(seats):
        x, z = XL + dx, TZ + e * .4
        c(r, .17, .03, (x, .822, z), "white", 10)
        c(r, .1, .022, (x, .842, z), "petrol_l", 8)
        c(r, .04, .13, (x + .24, .87, z + e * -.08), "petrol_l", 6)
        if i == 3:
            chair(r, x + .35, TZ + e * 1.3, 50, "wood_d", None, 0, True)
        else:
            chair(r, x, TZ + e * (.98 if i else 1.2), 0 if e > 0 else 180, "wood_d", "poppy" if i % 2 else None)
    c(r, .2, .2, (XL - .45, .9, TZ + .12), "poppy", 9)
    c(r, .21, .03, (XL - .45, 1.015, TZ + .12), "white", 9)
    c(r, .05, .24, (XL + .4, .92, TZ), "white", 6)
    poppies(r, [(XL + .42, TZ + .02), (XL + .36, TZ - .02)], 5, .98, (.2, .3))
    col(r, "Table", (2.9, .8, 1.3), (XL, .4, TZ))
    # striped post: two of them, both inside the kitchen
    for z in (-3.7, 2.35):
        c(r, .1, 1.25, (XL + .28, .62, z), "white", 7)
        for y in (.3, .75, 1.14):
            c(r, .112, .18, (XL + .28, y, z), "poppy", 7)
    # ---- a dresser, the bed, a cherry tree that sleeps in it
    b(r, (.55, 1.0, 1.9), (5.75, .5, 2.7), "wood_d wood wood_l", 0)
    b(r, (.34, .07, 1.8), (5.86, 1.5, 2.7), "wood", 0)
    for e in (-1, 1):
        b(r, (.34, 1.0, .07), (5.86, 1.5, 2.7 + e * .9), "wood", 0)
    b(r, (.38, .08, 1.94), (5.86, 2.0, 2.7), "wood_d", 0)
    for i in range(4):
        c(r, .13, .03, (5.92, 1.655, 2.05 + i * .4), ("white", "petrol_l", "white", "white")[i], 9, "x")
    col(r, "Dresser", (.6, 2, 1.9), (5.75, 1, 2.7))
    for x, hh in ((-5.95, 1.15), (-3.95, .75)):
        for e in (-1, 1):
            bx(r, (.06, hh, .06), (x, hh / 2, 2.3 + e * .6), "char")
        for y in (hh - .03, hh - .35):
            bx(r, (.05, .05, 1.2), (x, y, 2.3), "char")
    b(r, (2.0, .1, 1.2), (-4.95, .4, 2.3), "char", 0)
    b(r, (1.9, .14, 1.12), (-4.95, .5, 2.3), "cream", 0)
    b(r, (.4, .14, .8), (-5.6, .62, 2.3), "white", 0)
    col(r, "Bed", (2.1, .9, 1.3), (-4.95, .45, 2.3))
    ttube(r, [(-4.6, .0, 2.4), (-4.55, 1.2, 2.45), (-4.8, 2.3, 2.6), (-4.6, 3.3, 2.5)], [.2, .15, .13, .06], "bark", 6)
    for p1_, rr in (((-3.6, 3.2, 2.0), .8), ((-5.5, 3.5, 3.0), .95), ((-4.5, 4.1, 2.4), .9), ((-4.9, 3.1, 1.6), .62)):
        ttube(r, [(-4.75, 2.2, 2.58), p1_], [.09, .04], "bark", 5)
        bev.blob("p", (rr, rr * .7, rr), p1_, ms("blossom_d blossom blossom_l"), r, seed=int(rr * 100), subdiv=1, jit=.2)
    for i in range(16):
        a, q = g.uniform(0, 6.28), g.uniform(.5, 2.0)
        flat(fl, [(blot(-4.6 + math.cos(a) * q, 2.0 + math.sin(a) * q * .9, .1, i, 5), "blossom")], .058)
    # ---- fallen rafters, rubble, poppies
    s(r, (6.05, 3.3, -1.7), (3.9, .1, -3.6), .2, "wood_d")
    s(r, (6.1, 3.15, 3.9), (3.4, 1.9, 4.45), .2, "wood_d")
    s(r, (-1.9, 2.3, 2.2), (-.3, .08, 3.4), .18, "wood_d")
    rubble(r, 5.3, -3.6, .8, 3, 5, ("concrete_w", "concrete_d"), (.22, .42))
    rubble(r, 2.2, -4.55, .25, 4, 4, ("concrete_w", "concrete_d"), (.2, .36))
    rubble(r, -6.3, .4, .25, 5, 4, ("concrete_w", "concrete_l"), (.2, .4))
    spots_ = [(-6.75 + g.uniform(-.2, .2), g.uniform(-4.2, 3.5)) for _ in range(9)] + [(g.uniform(3.2, 6.8), g.uniform(-4.95, -4.72)) for _ in range(9)] + [(g.uniform(-6.6, -3.2), g.uniform(-4.95, -4.72)) for _ in range(8)] + [(5.6 + g.uniform(-.6, .4), -3.2 + g.uniform(-.7, .7)) for _ in range(6)]
    poppies(r, spots_, 9)
    # ---- collision
    wallcol(r, "z", -Z, -6.5, 6.5, 1.1, [(-1.3, 2.0)], T, "Wall_S")
    wallcol(r, "x", -X, -Z, Z, 1.1, (), T, "Wall_W")
    wallcol(r, "z", Z, -6.5, 6.5, 3.0, (), T, "Wall_N")
    wallcol(r, "x", X, -Z, Z, 3.2, (), T, "Wall_E")
    wallcol(r, "x", -2, -Z, Z, 1.6, [(-1.7, 2.0)], .3, "Inner")
    col(r, "Hearth", (2.2, 3, 1.0), (XC, 1.5, 3.85))
    col(r, "Beam", (.5, 1.4, .5), (4.4, .7, -3.2))
    NOTES["Place_FarmRuin"] = ("Entrance: south x -1.3 (2.0 m); door to the sleeping room in the inner wall x -2 at z -1.7 (2.0 m). No roof, no Wall groups: the camera side walls are at most 1.2 m high. "
                               "Boxes: (-5.4, -3.6, 180), (0.1, 3.4, 0), (0.6, -3.6, 180). The white line (x 2.95) is the border.")


@house("Place_Windmill", (9, 14, 9), 5000, dict(concrete="concrete_w", grass_l="grass_d", wood_l="canvas", wood="wood_d", grass="grass_d", concrete_d="concrete_w"), spins=(("Anim_Sails", "z"),))
def windmill(r):
    """Five hundred years old, and its shadow crosses the border forty times a minute. That is why a speed limit hangs on it."""
    g = random.Random(500)
    st = math.pi / 8
    R8 = lambda R, y: ring(R, y, 8, start=st)
    # ---- foot of field stones
    pal = {}
    rows = 6
    rr = [ring(3.55 - .42 * i / rows, 3.1 * i / rows, 16, start=math.pi / 16) for i in range(rows + 1)]
    stack(r, rr, "concrete_w concrete_l concrete_d", lambda k, i: pal.setdefault((k, i), g.choice((0, 0, 1, 1, 2, 0))))
    # ---- gallery
    stack(r, [R8(4.85, 3.12), R8(4.85, 3.28)], "wood_d wood", lambda k, i: 1 if k == 1 else 0)
    for i in range(16):
        a = 2 * math.pi * i / 16
        if i % 2 == 0:
            s(r, polar(3.3, a, 1.7), polar(4.25, a, 3.12), .16, "wood_d")
    P = R8(4.7, 0)
    for i in range(8):
        p, q = Vector(P[i]), Vector(P[(i + 1) % 8])
        for k in range(2):
            v = p.lerp(q, k / 2)
            s(r, (v.x, 3.26, v.z), (v.x, 4.14, v.z), .09, "white")
        for y, w in ((4.14, .1), (3.72, .07)):
            s(r, (p.x, y, p.z), (q.x, y, q.z), w, "white")
    for i in range(8):                                                             # boards of the gallery, seen from above
        a0, a1 = Vector(P[i]), Vector(P[(i + 1) % 8])
        k = 3
        for j in range(k):
            if (i + j) % 2:
                u, v = a0.lerp(a1, j / k), a0.lerp(a1, (j + 1) / k)
                skin(r, [([(u.x, 3.292, u.z), (v.x, 3.292, v.z), (v.x * .62, 3.292, v.z * .62), (u.x * .62, 3.292, u.z * .62)], "wood_l", (0, 1, 0))])
    # ---- body of shingles
    rad = lambda t: 2.95 - 1.05 * t ** .85
    courses(r, dict(n=9, f=lambda t, o: R8(rad(t) + o * 1.4, 3.26 + 5.3 * t)), "wood_d petrol petrol_l mint", 4)
    for i in range(8):
        a = 2 * math.pi * i / 8 + st
        s(r, polar(rad(0) + .04, a, 3.3), polar(rad(1) + .04, a, 8.56), .13, "white")
    # windows on the two sides the camera sees
    for a_deg, y, wd in ((-90, 5.0, .75), (-135, 6.4, .6), (180, 5.0, .75), (-90, 7.2, .55), (135, 5.2, .6)):
        a = math.radians(a_deg)
        R = rad((y - 3.26) / 5.3) * math.cos(st)
        t = Vector((-math.sin(a), 0, math.cos(a)))
        c0 = Vector(polar(R + .06, a))
        w = Wall(r, tuple((c0 - t * .8).xz), tuple((c0 + t * .8).xz))
        if w.n.dot(c0) < 0:
            w = Wall(r, tuple((c0 + t * .8).xz), tuple((c0 - t * .8).xz))
        w.box(0, y, wd + .24, 1.14, .22, "white", -.06)
        w.box(0, y, wd, .9, .24, "glass", -.05)
        w.box(0, y, .07, .9, .26, "white", -.05)
        w.box(0, y, wd, .07, .26, "white", -.05)
    # door in the foot, millstone, sacks, the sign
    w = Wall(r, (-1, -3.42), (1, -3.42))
    w.box(0, 1.15, 1.9, 2.3, .5, "white", -.12)
    w.box(0, 1.1, 1.5, 2.16, .54, "poppy", -.12)
    for e in (-1, 1):
        w.bar(e * .06, .2, e * .7, 2.0, .1, "wood_d", .18, .05)
    w.box(0, 1.05, .1, 2.16, .06, "wood_d", .17)
    b(r, (2.2, .16, 1.0), (0, .09, -3.95), "concrete_l", 0)
    rev(r, [(-.14, .16), (-.14, .72), (.14, .72), (.14, .16)], (1.9, .74, -3.62), "concrete_l concrete_w", 14, lambda k, i: 1 if (i + k) % 3 == 0 else 0, "z", True, rot=(-78, -14, 0))
    for x, z, y, ry in ((-1.75, -3.65, .28, 10), (-2.3, -3.35, .28, -30), (-2.0, -3.5, .76, 40)):
        hold(b(r, (.62, .52, .46), (x, y, z), "canvas", .1, rot_y=ry, taper=.8))
    S0 = Vector(polar(4.76 * math.cos(st), math.radians(-135)))
    dd = Vector((.7071, 0, -.7071))
    w = Wall(r, tuple((S0 - dd).xz), tuple((S0 + dd).xz))
    w = w if w.n.dot(S0) > 0 else Wall(r, tuple((S0 + dd).xz), tuple((S0 - dd).xz))
    c14 = [(math.cos(2 * math.pi * i / 14) * .62, 3.95 + math.sin(2 * math.pi * i / 14) * .62) for i in range(14)]
    hold(w.plate(c14, .02, .1, "poppy"))
    w.disc(0, 3.95, .47, .114, "white", 14)
    w.text("30", 0, 3.72, .29, "char", .13, .28, 1.45)
    # ---- cap like an upturned boat
    cap = [(8.5, 2.12, 2.12, 0), (8.72, 2.3, 2.3, 0), (9.0, 2.2, 2.35, .05), (9.9, 1.75, 2.15, .1), (10.7, 1.0, 1.75, .15), (11.15, .3, 1.3, .2)]
    stack(r, [[(math.cos(2 * math.pi * i / 8 + st) * a, y, math.sin(2 * math.pi * i / 8 + st) * d + o) for i in range(8)] for y, a, d, o in cap], "poppy poppy_d", lambda k, i: 1 if k < 1 or (k + i) % 2 == 0 else 0)
    s(r, (0, 11.14, -1.1), (0, 11.2, 1.6), .16, "white")
    s(r, (0, 11.1, 1.45), (0, 12.1, 1.45), .06, "char")                                     # weather cock
    b(r, (.05, .34, .6), (0, 11.95, 1.4), "hazard", 0)
    cone(r, (0, 12.0, 1.7), .09, .3, "hazard", 4, rot=(60, 0, 0))
    # ---- sails
    HY, HZ_ = 9.48, -2.72
    axle(c(r, .2, 1.4, (0, HY, HZ_ + .8), "char", 8, "z"))
    p = pivot(r, "Anim_Sails", (0, HY, HZ_))
    axle(c(p, .3, .5, (0, 0, 0), "white", 8, "z"))
    axle(c(p, .16, .3, (0, 0, -.32), "poppy", 8, "z"))
    for q in range(4):
        a = q * math.pi / 2
        u, v = Vector((math.sin(a), math.cos(a), 0)), Vector((math.cos(a), -math.sin(a), 0))
        at = lambda x, y, z=0.0: tuple(u * y + v * x + Vector((0, 0, z)))
        s(p, at(0, .1, -.05), at(0, 4.5, -.05), .15, "wood_d")
        L0, L1, wd = 1.15, 4.35, .92
        s(p, at(wd, L0), at(wd, L1), .07, "wood_d")
        for i in range(6):
            y = L0 + (L1 - L0) * i / 5
            s(p, at(-.14, y), at(wd + .03, y), .07, "wood_d")
        keep = {0: (0, 1, 2, 3, 4), 1: (0, 1, 2, 3, 4), 2: (0, 1), 3: (0, 1, 2, 3)}[q]
        F = []
        for i in keep:
            y0, y1 = L0 + (L1 - L0) * i / 5 + .02, L0 + (L1 - L0) * (i + 1) / 5 - .02
            k = "poppy" if (i == 2 and q != 1) else "white"
            for z, n_ in ((-.05, -1), (.05, 1)):
                pts = [at(.06, y0, z), at(wd - .02, y0, z), at(wd - .02, y1, z), at(.06, y1, z)]
                F.append((pts, k, (0, 0, n_)))
        skin(p, F)
        if q == 2:                                                               # torn cloth
            skin(p, [([at(.06, 2.45, z), at(wd - .02, 2.45, z), at(.62, 2.8, z), at(.5, 2.55, z), at(.2, 3.05, z)], "white", (0, 0, n_)) for z, n_ in ((-.05, -1), (.05, 1))])
    poppies(r, [(math.cos(a) * q, math.sin(a) * q) for a, q in ((g.uniform(0, 6.28), g.uniform(3.7, 4.3)) for _ in range(26)) if not (-2.6 < math.cos(a) * q < 2.6 and math.sin(a) < 0)], 8)
    col(r, "Mill", (6.4, 3.2, 4.0), (0, 1.6, 0))
    col(r, "Mill", (4.0, 3.2, 6.6), (0, 1.6, 0))
    col(r, "Mill", (5.4, 3.2, 5.4), (0, 1.6, 0))
    col(r, "Stuff", (3.6, 1.2, .8), (-.1, .6, -3.6))
    NOTES["Place_Windmill"] = "Not walkable. Anim_Sails turns around z, pivot (0, 9.48, -2.72), lowest point of the sails 4.9 m. Gallery at 3.3 m reaches 4.5 m from the middle: one can walk below it. Decorative door in the south."


@house("Place_Greenhouse", (12, 5, 6), 5000, dict(steel="white", wood_d="wood", concrete="concrete_l", poppy_d="poppy"))
def greenhouse(r):
    """The sign says TOMATOES. There is one tomato. Everything else has come through the broken panes from the minefield."""
    top, fl, ws, ww = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W")
    g = random.Random(77)
    X, Z, H, RY = 5.7, 2.75, 2.3, 4.55
    flat(fl, tiles(-X, X, -1.55, 1.35, 9, 3, lambda i, j: g.choice(("concrete_l", "concrete_w", "concrete_l"))) + [(rect(-X, X, -Z, -1.55), "soil"), (rect(-X, X, 1.35, Z), "soil"), (rect(-6, -X, -1.0, 1.0), "concrete_w"), (rect(X, 6, -1.0, 1.0), "concrete_w")])
    h = Hull(r, None, None, -X, X, -Z, Z, .8, .26, "concrete_w brick_ brick_".replace("brick_", "coral_d"), W=[(-.9, .9, 0, .81)], E=[(-.9, .9, 0, .81)], cut=None, colh=2.2)
    for q in "SWNE":
        w = h.w[q]
        for a0, a1 in _gaps(-w.L / 2 - .16, w.L / 2 + .16, [(-.95, .95)] if q in "WE" else []):
            w.box((a0 + a1) / 2, .83, a1 - a0, .09, .36, "concrete_l")
    pane = lambda p, pts, n_, k="glass": hexbox(p, [tuple(Vector(q) - Vector(n_) * .012) for q in pts], [tuple(Vector(q) + Vector(n_) * .012) for q in pts], k)

    def glassy(p, A, B, D, C_, seed, share=.5):
        """One field A B (below) C D (above): whole pane, a shard in the corner, or nothing."""
        A, B, C_, D = map(Vector, (A, B, C_, D))
        mid = (A + B + C_ + D) / 4                                                  # 2.5 cm of air to the next pane, the bars hide it
        A, B, C_, D = [q + Vector([(.025 if d > .05 else -.025 if d < -.05 else 0) for d in mid - q]) for q in (A, B, C_, D)]
        n_ = (B - A).cross(D - A).normalized()
        t = g.random()
        k = "glass" if g.random() < .6 else "sky"
        if t < share:
            pane(p, [A, B, C_, D], n_, k)
        elif t < share + .26:
            u, v = g.uniform(.35, .8), g.uniform(.3, .8)
            if g.random() < .5:
                pane(p, [A, A.lerp(B, u), A.lerp(B, .3).lerp(D, .3), A.lerp(D, v)], n_, k)
            else:
                pane(p, [B, B.lerp(C_, v), B.lerp(A, .28).lerp(C_, .3), B.lerp(A, u)], n_, k)
    n = 8
    xs = [-X + 2 * X * i / n for i in range(n + 1)]
    for e, p in ((-1, ws), (1, r)):                                                   # long sides
        for i, x in enumerate(xs):
            s(p, (x, .84, e * Z), (x, H, e * Z), .09, "steel")
        s(p, (-X - .05, H, e * Z), (X + .05, H, e * Z), .13, "steel")
        for i in range(n):
            glassy(p, (xs[i], .88, e * Z), (xs[i + 1], .88, e * Z), (xs[i], H - .05, e * Z), (xs[i + 1], H - .05, e * Z), i)
    for e, p in ((-1, ww), (1, r)):                                                       # gables
        zs = [-Z, -.95, .95, Z]
        for z in zs[1:3]:
            s(r, (e * X, .02, z), (e * X, .85, z), .13, "steel")
            s(p, (e * X, .84, z), (e * X, H + (RY - H) * (1 - abs(z) / Z), z), .13, "steel")
        s(p, (e * X, H, -Z), (e * X, H, Z), .12, "steel")
        for q in (-1, 1):
            s(p, (e * X, H, q * Z), (e * X, RY, 0), .13, "steel")
            glassy(p, (e * X, .88, q * Z), (e * X, .88, q * .95), (e * X, H - .05, q * Z), (e * X, H - .05, q * .95), 3, .6)
            zt = H + (RY - H) * (1 - .95 / Z)
            a = [(e * X, H + .06, q * (Z - .1)), (e * X, H + .06, q * .95), (e * X, zt, q * .95)]
            pane(p, a, (1, 0, 0), "glass")
        if e < 0:
            pane(p, [(e * X, H + .06, -.95), (e * X, H + .06, .95), (e * X, zt, .95), (e * X, RY - .06, 0), (e * X, zt, -.95)], (1, 0, 0), "sky")
    for i, x in enumerate(xs):                                                       # roof
        for e in (-1, 1):
            s(top, (x, H, e * Z), (x, RY, 0), .08, "steel")
    s(top, (-X - .1, RY, 0), (X + .1, RY, 0), .16, "steel")
    for e in (-1, 1):
        s(top, (-X, (H + RY) / 2, e * Z / 2), (X, (H + RY) / 2, e * Z / 2), .1, "steel")
    for i in range(n):
        for e in (-1, 1):
            for j in range(2):
                f = lambda x, t: (x, H + (RY - H) * t + .012, e * (Z * (1 - t) + .01))
                glassy(top, f(xs[i], j / 2), f(xs[i + 1], j / 2), f(xs[i], (j + 1) / 2), f(xs[i + 1], (j + 1) / 2), i, .42)
    for i in range(12):
        cone(top, (-X + (i + .5) * 2 * X / 12, RY + .06, 0), .06, .22, "steel", 4)
    for e in (-1, 1):
        ball(top, (e * (X + .06), RY + .25, 0), .2, "coral_d", 7)
        s(top, (e * (X + .06), RY, 0), (e * (X + .06), RY + .2, 0), .08, "steel")
    # ---- beds
    for z0, z1 in ((-2.6, -1.62), (1.42, 2.6)):
        for z in (z0 + .02, z1):
            if abs(z) < 2.2:
                b(r, (10.9, .42, .09), (0, .22, z), "wood", 0)
        for e in (-1, 1):
            b(r, (.09, .42, z1 - z0), (e * 5.45, .22, (z0 + z1) / 2), "wood", 0)
        b(r, (10.85, .1, z1 - z0 + .06), (0, .33, (z0 + z1) / 2), "soil", 0)
        col(r, "Bed", (11, .6, z1 - z0 + .1), (0, .3, (z0 + z1) / 2))
    pts = [(-5.25 + 10.5 * (i + g.uniform(.1, .9)) / 34, g.uniform(-2.5, -1.75)) for i in range(34)]
    pts += [q for q in ((-5.25 + 10.5 * (i + g.uniform(.1, .9)) / 52, g.uniform(1.55, 2.5)) for i in range(52)) if not 1.7 < q[0] < 2.9]
    poppies(r, pts, 12, .37, (.5, 1.05), size=.15)
    # poppies found the joints between the slabs, and the outside
    poppies(r, [(-4.9, .95), (-4.5, 1.15), (4.8, -1.1), (5.1, -1.3), (-1.2, 1.2), (-5.9, -1.6), (-5.92, -2.2), (-5.9, 1.9), (-3.4, -2.94), (-2.9, -2.96), (1.2, -2.95), (3.9, -2.95), (4.3, -2.96)], 13)
    # the tomato
    s(r, (2.3, .36, 2.0), (2.3, 1.9, 2.0), .04, "wood")
    tube(r, [(2.24, .36, 1.96), (2.36, .9, 1.94), (2.22, 1.4, 1.97), (2.32, 1.75, 1.98)], .03, "grass_d", 4)
    for y, dx, dz in ((.8, .2, -.05), (1.1, -.2, .04), (1.45, .17, -.06), (1.7, -.12, 0)):
        hold(bev.blob("p", (.2, .08, .14), (2.3 + dx, y, 2.0 + dz), ms("grass_d grass grass"), r, seed=int(y * 10), subdiv=1, jit=.2))
    hold(ball(r, (2.46, 1.24, 1.8), .11, "poppy", 7))
    w = Wall(r, (1.85, 1.36), (2.75, 1.36))
    w.box(0, .3, .5, .26, .04, "white", .03)
    w.text("1", 0, .2, .12, "poppy", .064, .3)
    # sign, can, pots, barrow of the gardener
    p = board(r, -5.86, -2.0, 90, "TOMATOES", "white", "poppy", 1.7, .5, 1.5, .13, "wood")
    c(r, .17, .3, (-3.6, .17, -1.2), "coral_d", 8)
    s(r, (-3.44, .1, -1.2), (-3.16, .36, -1.2), .05, "coral_d")
    hoop(r, .13, .02, (-3.6, .36, -1.2), "coral_d", 7, 4, "z")
    for i, (x, z, k) in enumerate(((5.1, 1.05, 3), (4.75, 1.1, 1), (3.0, -1.35, 2))):
        for j in range(k):
            hold(rev(r, [(0, .1), (.2, .15), (.2, .11), (.03, .08)], (x, .02 + j * .09, z), "coral_d", 8))
    NOTES["Place_Greenhouse"] = ("Entrances: west z 0 and east z 0 (1.8 m each). One aisle x -5.5..5.5, z -1.5..1.3 between the flower beds. Boxes: (-1.6, -1.05, 180), (3.4, 0.85, 0), (0.6, 0.85, 0): 0.9 m deep, so 1.9 m stay free. "
                                 "Glass is an opaque material, about half of the panes are gone.")


@house("Place_Bunker", (10, 4, 8), 5000, dict(wood_d="wood", concrete="concrete_w", grass_l="grass", steel="iron", poppy_d="poppy", white="cream", concrete_d="iron", sky="mint"))
def bunker(r):
    """Built for the last war, furnished for the evening. The window with the sunny view is painted, the shell on the table holds the poppies."""
    top, fl, ws, ww, lit = group(r, "Roof"), group(r, "Floor"), group(r, "Wall_S"), group(r, "Wall_W"), group(r, "Light_Lamp")
    g = random.Random(44)
    X, Z, H, T = 4.25, 3.2, 2.6, .6
    flat(fl, planks(-X, X, -Z, Z, 6, ("wood", "wood", "wood_l"), .6) + [(rect(1.0, 3.0, -4, -Z), "concrete_w")])
    flat(fl, [(rect(-.1, 2.7, -.95, 1.55), "poppy_d")], .034)
    flat(fl, [(rect(.15, 2.45, -.7, 1.3), "cream")], .046)
    flat(fl, [(rect(.35, 2.25, -.5, 1.1), "poppy_d")], .058)
    flat(fl, tiles(-3.94, -.98, -2.88, -.32, 6, 5, lambda i, j: "cream" if (i + j) % 2 else "mint"), .034)
    flat(fl, [(rect(1.4, 2.6, -3.95, -3.3), "poppy_d")], .034)
    h = Hull(r, ws, ww, -X, X, -Z, Z, H, T, "concrete_w concrete_w mint", S=[(1.1, 2.9, 0, 2.05), (-3.0, -.6, 1.3, 1.65)], W=[(-1.3, 1.3, 1.3, 1.65)], tones=(0, 1, 2), cut=1.0)
    # ---- battered foot, chamfered corner blocks, hoods over the slits
    for q in "SWNE":
        w = h.out(q, False)
        L = w.L / 2 + (.37 if q in "SN" else -.2)
        for a0, a1 in _gaps(-L, L, [(h.a("S", .9), h.a("S", 3.1))] if q == "S" else []):
            hexbox(r, [w.at(a0, 0, -.02), w.at(a1, 0, -.02), w.at(a1, 0, .38), w.at(a0, 0, .38)], [w.at(a0, .93, -.02), w.at(a1, .93, -.02), w.at(a1, .93, .06), w.at(a0, .93, .06)], "concrete_l")
    for e, f_ in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
        c(r, .62, .96, (e * (X + .23), .48, f_ * (Z + .23)), "concrete_l", 8, r2=.42)
    for q, a0, a1 in (("S", -3.2, -.4), ("W", -1.5, 1.5)):
        w = h.out(q)
        p0, p1 = sorted((h.a(q, a0), h.a(q, a1)))
        w.plate([(p0, 1.69), (p1, 1.69), (p1 - .25, 2.06), (p0 + .25, 2.06)], -.05, .34, "concrete_l")
        w.quad((p0 + p1) / 2, 1.475, p1 - p0 - .4, .35, -.42, "iron")
    for q in "SW":                                                          # imprint of the boards the concrete was cast in
        w = h.out(q)
        for y in (1.18, 2.2):
            for a0, a1 in _gaps(-w.L / 2 - .2, w.L / 2 + .2, [(h.a("S", .85), h.a("S", 3.15))] if q == "S" else []):
                w.quad((a0 + a1) / 2, y, a1 - a0, .05, .014, "concrete_d")
    f = h.out("S")
    h.door("S", 0, "iron", .2)
    f.box(h.a("S", 2.0), 2.32, 1.3, .34, .08, "wood", .14)
    f.text("HOME", h.a("S", 2.0), 2.21, .14, "cream", .194, .26, 1.5)
    # ---- roof: two slabs, a meadow, somebody's garden
    ch = lambda hx, hz, k, y: octo(hx, hz, k, y, 1)
    stack(top, [ch(5.0, 3.85, .9, H - .02), ch(5.0, 3.85, .9, H + .3), ch(4.75, 3.6, .9, H + .42), ch(4.1, 2.95, .8, H + .46)], "concrete_w concrete_l grass", lambda k, i: 2 if k >= 3 else (1 if k in (1, 2) else 0))
    stack(top, [ch(4.1, 2.95, .8, H + .4), ch(3.7, 2.6, .8, H + .68), ch(2.3, 1.5, .5, H + .86)], "grass_d grass", lambda k, i: 1 if k > 0 else 0)
    poppies(top, [(g.uniform(-3.3, 3.3), g.uniform(-2.1, 2.1)) for _ in range(22)], 6, H + .58, (.3, .5))
    c(top, .1, 1.0, (-1.5, H + .9, .6), "iron", 7)                                            # periscope with a flower pot hat
    b(top, (.3, .22, .22), (-1.58, H + 1.32, .6), "iron", 0)
    s(top, (1.4, H + .7, .9), (1.4, 3.98, .9), .05, "iron")
    for y, L in ((3.74, .5), (3.88, .36)):
        s(top, (1.4 - L, y, .9), (1.4 + L, y, .9), .04, "iron")
    p = spot(top, .2, -.9, 30, H + .8)                                                         # deck chair
    s(p, (-.3, 0, -.4), (-.3, .62, .42), .06, "wood")
    s(p, (.3, 0, -.4), (.3, .62, .42), .06, "wood")
    s(p, (-.3, 0, .4), (-.3, .36, -.1), .06, "wood")
    s(p, (.3, 0, .4), (.3, .36, -.1), .06, "wood")
    hexbox(p, [(-.27, .12, -.24), (.27, .12, -.24), (.27, .62, .42), (-.27, .62, .42)], [(-.27, .17, -.26), (.27, .17, -.26), (.27, .67, .4), (-.27, .67, .4)], "poppy")
    hold(p)
    q = spot(top, -1.9, -1.1, 0, H + 1.02, (34, 40, 0))                                             # parasol, blown over
    hold(rev(q, [(0, .95), (.3, .5), (.46, .03)], (0, 0, 0), "poppy white", 10, lambda k, i: i % 2))
    hold(s(q, (0, -.35, 0), (0, .56, 0), .05, "wood"))
    P = lambda i, j: [(1.5 + .32 * (i + u), H + .875 - .001 * i, -1.35 + .32 * (j + v)) for u, v in ((0, 0), (1, 0), (1, 1), (0, 1))]
    skin(top, [(P(i, j), "poppy" if (i + j) % 2 else "white", (0, 1, 0)) for i in range(4) for j in range(3)])       # picnic rug
    # ---- outside: sand bags, mail box
    for j in range(3):
        for i in range(4 - j):
            hold(b(r, (.62, .24, .36), (-.42 + (i + j * .5) * .6 - 1.6, .13 + .22 * j, -3.76), "cream", .07, rot_y=g.uniform(-5, 5)))
    col(r, "Bags", (2.6, .8, .5), (-1.1, .4, -3.72))
    b(r, (.08, 1.1, .08), (3.7, .55, -3.86), "wood", 0)
    b(r, (.34, .3, .24), (3.7, 1.2, -3.86), "poppy", 0)
    Wall(r, (3.5, -3.98), (3.9, -3.98)).quad(0, 1.24, .22, .05, .014, "iron")
    # ---- living room. wallpaper stripes
    n, e_ = h.inn("N"), h.inn("E")
    for w, L in ((n, X - T / 2), (e_, Z - T / 2)):
        k = round(L * 2 / .7)
        w.many([(rc(-L + 2 * L * (i + .5) / k, 1.36, .2, 2.4), "cream") for i in range(k)], .014)
        w.box(0, .12, 2 * L, .2, .05, "wood", .02)
    # the view
    e_.box(.3, 1.55, 1.7, 1.2, .08, "wood", .04)
    e_.many([(rc(.3, 1.76, 1.5, .58), "sky"), (rc(.3, 1.24, 1.5, .46), "grass")], .092)
    e_.disc(.72, 1.78, .16, .104, "hazard", 9)
    e_.box(.3, 1.55, .06, 1.04, .05, "wood", .1)
    for q in (-1, 1):
        e_.plate([(.3 + q * .95, .8), (.3 + q * .62, .86), (.3 + q * .66, 1.4), (.3 + q * .5, 2.2), (.3 + q * .95, 2.2)][::q], .1, .15, "poppy")
    e_.bar(-.75, 2.22, 1.35, 2.22, .05, "iron", .13)
    # sofa, arm chair, table with the shell, television on an ammunition box, lamp
    h_ = Home(globals(), r, "cream mint mint", "wood", 2.4, .14)
    h_.wall("x", -.9, -Z + T / 2, Z - T / 2, [(.6, 1.5)])
    h_.wall("z", -.25, -X + T / 2, -.98, [(-1.85, 1.45)])
    h_.bed(-2.95, 2.4, 270, "poppy", "wood", "cream", .9, 1.9)
    h_.wardrobe(-3.66, .45, 270, 1.0, "wood", "wood_l", 1.8)
    h_.toilet(-3.55, -.72, 270, "cream", "wood")
    p = spot(r, .65, 2.4, 0)
    b(p, (2.4, .42, .85), (0, .25, 0), "petrol", .06)
    b(p, (2.4, .55, .25), (0, .68, .36), "petrol", .06)
    for q in (-1, 1):
        b(p, (.26, .66, .87), (q * 1.2, .36, 0), "petrol", .06)
        b(p, (.42, .36, .16), (q * .72, .64, .16), "poppy" if q < 0 else "hazard", 0, rot=(-14, q * 12, 0))
    col(r, "Sofa", (2.7, .9, .9), (.65, .45, 2.4))
    b(r, (1.2, .08, .7), (1.2, .46, .3), "wood_l", 0)
    for q in (-1, 1):
        b(r, (.1, .44, .6), (1.2 + q * .48, .22, .3), "wood", 0)
    c(r, .1, .38, (1.4, .68, .3), "hazard", 8)
    poppies(r, [(1.37, .28), (1.43, .33), (1.4, .36), (1.44, .25)], 3, .84, (.22, .36), size=.1)
    c(r, .06, .1, (1.0, .55, .2), "white", 7)
    col(r, "Table", (1.2, .5, .7), (1.2, .25, .3))
    b(r, (.6, .5, 1.1), (3.55, .27, -.9), "grass_d", 0)                                       # box under the television
    Wall(r, (3.25, -.35), (3.25, -1.45)).text("AMMO", 0, .2, .16, "hazard", .014, .24, 1.45)
    b(r, (.5, .62, .8), (3.55, .82, -.9), "wood", 0)
    w = Wall(r, (3.3, -.5), (3.3, -1.3))
    w.quad(.08, .84, .54, .44, .014, "iron")
    Wall(lit, (3.3, -.5), (3.3, -1.3)).quad(.08, .84, .46, .36, .026, "glow_scan")
    for y in (.95, .8):
        w.box(-.3, y, .07, .07, .05, "hazard", .02)
    for q in (-1, 1):
        s(r, (3.55, 1.1, -.9), (3.55, 1.5, -.9 + q * .24), .03, "iron")
    col(r, "Television", (.7, 1.2, 1.1), (3.55, .6, -.9))
    c(r, .2, .06, (-.55, .05, -2.55), "iron", 8)
    c(r, .03, 1.5, (-.55, .8, -2.55), "iron", 5)
    c(r, .34, .36, (-.55, 1.62, -2.55), "hazard", 9, r2=.2)
    c(lit, .2, .1, (-.55, 1.42, -2.55), "glow_window", 7)
    # cuckoo clock and a certificate: tidiest bunker of the sector
    n.plate([(2.6, 1.5), (3.2, 1.5), (3.2, 1.95), (3.3, 1.93), (2.9, 2.3), (2.5, 1.93), (2.6, 1.95)], .0, .16, "wood")
    n.disc(2.9, 1.74, .17, .174, "white", 10)
    n.bar(2.9, 1.74, 2.9, 1.87, .03, "iron", .2)
    n.bar(2.9, 1.74, 2.99, 1.7, .03, "iron", .2)
    for q in (-1, 1):
        n.bar(2.9 + q * .1, 1.5, 2.9 + q * .1, 1.12 + q * .08, .02, "iron", .08)
        n.box(2.9 + q * .1, 1.1 + q * .08, .07, .16, .07, "hazard", .08)
    n.box(.65, 1.75, 1.15, .72, .06, "hazard", .03)
    n.quad(.65, 1.75, 1.0, .58, .074, "white")
    n.text("1ST PRIZE", .65, 1.8, .06, "iron", .088, .26, 1.45)
    star(n, .65, 1.63, .1, .088, "poppy")
    NOTES["Place_Bunker"] = ("Entrance: south x 2.0 (1.8 m). Living room x -0.8..3.9, z -2.9..2.9; bedroom x -3.9..-1, z -0.2..2.9 (door z 0.6, 1.5 m); store and toilet south of it (door x -1.85, 1.45 m). Boxes: (2.95, 2.3, 0), (-3.4, -2, 270). Light_Lamp: television and standard lamp.")


@house("Place_PlaneWreck", (14, 4, 12), 5000, dict(iron="char", wood_d="wood", grass_l="grass", concrete_d="steel", poppy_d="poppy", glass="sky"))
def planewreck(r):
    """The night mail. It got across the wall with nine hundred letters, and only the letters got any further."""
    fl = group(r, "Floor")
    g = random.Random(900)
    # furrow and scorched earth, everything irregular
    A = Vector((math.cos(math.radians(20)), 0, math.sin(math.radians(20))))                    # flight direction: from the east to the west, nose at -A
    B = Vector((-A.z, 0, A.x))
    F = []
    for i, (t, w) in enumerate(((6.7, .25), (5.2, .8), (3.4, 1.1), (1.2, 1.3), (-1.6, 1.5), (-4.0, 1.7), (-5.6, 1.0))):
        F.append((t, w * g.uniform(.9, 1.1), w * g.uniform(.9, 1.1)))
    flat(fl, [([tuple((A * t + B * w).xz) for t, w, _ in F] + [tuple((A * t - B * w).xz) for t, _, w in F[::-1]], "soil")], .02)
    flat(fl, [([tuple((A * t * .9 + B * w * .6).xz) for t, w, _ in F[1:]] + [tuple((A * t * .9 - B * w * .6).xz) for t, _, w in F[:0:-1]], "soil_d")], .034)
    for i in range(20):                                                                          # clods along the furrow
        t, e = g.uniform(-5.2, 5.0), g.choice((-1, 1))
        q = A * t + B * e * g.uniform(1.4, 1.9)
        w = g.uniform(.25, .55)
        hold(b(r, (w * 1.4, w * .7, w), (q.x, w * .2, q.z), g.choice(("soil", "soil_d")), 0, rot=(g.uniform(-15, 15), g.uniform(0, 180), g.uniform(-15, 15)), taper=.7))

    def hull(p, st, n=10, key="hazard petrol white hazard_d", tone=None):
        """Fuselage from stations (x, middle y, half height, half width)."""
        return stack(p, [[(x, y + math.sin(2 * math.pi * (i + .5) / n) * a, math.cos(2 * math.pi * (i + .5) / n) * d) for i in range(n)] for x, y, a, d in st], key, tone or (lambda k, i: 0 if k < 0 or k > len(st) else (2 if i in (0, 4) and k > 0 else (1 if i in (5, 6, 7, 8, 9) and k > 0 else 0))))
    # ---- front half: nose down in the earth
    f = bev.grp("front", r, (-1.3, .9, -.45), rot=(0, -20, 5))
    hull(f, [(-3.2, 0, .62, .62), (-2.9, 0, .78, .78), (-1.6, .06, .84, .8), (0, .1, .85, .8), (1.5, .1, .8, .74), (2.3, .1, .74, .68)])
    c(f, .6, .3, (-3.3, 0, 0), "char", 12, "x")
    for i in range(7):                                                                               # radial engine
        a = 2 * math.pi * i / 7
        b(f, (.22, .2, .2), (-3.3, math.sin(a) * .62, math.cos(a) * .62), "steel", 0, rot=(-math.degrees(a), 0, 0))
    cone(f, (-3.4, 0, 0), .24, .5, "poppy", 8, rot=(0, 0, 90))
    hold(hexbox(f, [(-3.62, .1, -.12), (-3.56, .1, .12), (-3.5, .1, .12), (-3.56, .1, -.12)], [(-3.9, 1.5, -.04), (-3.84, 1.55, .16), (-3.79, 1.55, .16), (-3.85, 1.5, -.04)], "wood"))
    hold(hexbox(f, [(-3.62, -.05, -.1), (-3.5, -.05, -.1), (-3.5, .12, -.1), (-3.62, .12, -.1)], [(-3.35, -.5, -1.15), (-3.28, -.5, -1.15), (-3.25, -.3, -1.2), (-3.33, -.3, -1.2)], "wood"))
    # cabin on top, windscreen
    hexbox(f, [(-1.75, .75, -.52), (.55, .85, -.52), (.55, .85, .52), (-1.75, .75, .52)], [(-1.2, 1.35, -.42), (.45, 1.35, -.42), (.45, 1.35, .42), (-1.2, 1.35, .42)], "hazard glass hazard")
    for x0, x1 in ((-1.77, -1.22), (-.62, -.52), (.56, .46)):
        for e in (-1, 1):
            s(f, (x0, .78, e * .52), (x1, 1.36, e * .43), .08, "white")
    # the torn edge
    for i in range(10):
        a = 2 * math.pi * (i + .5) / 10
        a1 = 2 * math.pi * (i + 1.5) / 10
        p0, p1 = [(2.3, .1 + math.sin(q) * .73, math.cos(q) * .67) for q in (a, a1)]
        L = (.5, .18, .34, .1, .42, .22, .55, .15, .3, .2)[i]
        mid = (2.3 + L, .1 + math.sin((a + a1) / 2) * .76, math.cos((a + a1) / 2) * .7)
        n_ = (0, math.sin((a + a1) / 2), math.cos((a + a1) / 2))
        skin(f, [([p0, p1, mid], "hazard", n_), ([p0, p1, mid], "char", tuple(-q for q in n_))])
    hold(c(f, .6, .02, (2.31, .1, 0), "char", 10, "x"))
    # upper wing: the south half is whole, the north half hangs
    def wing(p, z0, z1, y0, y1, k0="hazard", torn=False):
        c0, c1 = 1.0, .78
        xm = -.35
        pro = lambda c_, y: [(xm - c_, y), (xm - c_ * .55, y + .13), (xm + c_ * .2, y + .14), (xm + c_, y + .01), (xm - c_ * .4, y - .05)]
        R = [[(x, y, z) for x, y in pro(c_, yy)] for z, c_, yy in ((z0, c0, y0), (z0 + (z1 - z0) * .5, c0, (y0 + y1) / 2), (z0 + (z1 - z0) * .92, c1 + .1, y0 + (y1 - y0) * .92), (z1, c1 * .6, y1))]
        stack(p, R, k0 + " white hazard_d", lambda k, i: 1 if k == 3 or (k == 2) else (2 if i in (3, 4) else 0))
        for t in (.12, .35, .62, .8):                                                                      # ribs
            z, yy = z0 + (z1 - z0) * t, y0 + (y1 - y0) * t
            skin(p, [([(xm - .5, yy + .144, z - .03), (xm - .5, yy + .144, z + .03), (xm + .18, yy + .156, z + .03), (xm + .18, yy + .156, z - .03)], "hazard_d", (0, 1, 0))])
        return xm
    b(f, (1.7, .1, 1.0), (-.35, 1.38, 0), "hazard_d", 0)
    wing(f, -.4, -5.0, 1.42, 1.62)
    for x in (-.9, .2):
        s(f, (x, -.2, -.74), (x, 1.48, -2.6), .09, "white")
    at_ = lambda x, z: (x, 1.42 + .2 * (-.4 - z) / 4.6 + .172, z)
    word = "MAIL"
    for i, ch in enumerate(word):                                                                     # readable from the camera side
        for j, (x0, y0, x1, y1) in enumerate(STROKES[ch]):
            S_ = .62
            cx = -1.1 - i * .9
            p, q = [Vector((-.35 + (y - .8) * S_ * .72, 0, cx - (v - .5) * S_)) for v, y in ((x0, y0), (x1, y1))]
            e_ = (q - p).normalized() * .075
            nn = Vector((-e_.z, 0, e_.x))
            skin(f, [([at_(v.x, v.z)[:1] + (at_(v.x, v.z)[1] + .011 * j,) + at_(v.x, v.z)[2:] for v in (p - e_ + nn, q + e_ + nn, q + e_ - nn, p - e_ - nn)], "petrol", (0, 1, 0))])
    w2 = bev.grp("wing2", r, (-3.0, .2, 4.1), rot=(3, -38, 3))                                            # the other wing lies on the ground
    wing(w2, -1.9, 2.4, -.1, .1)
    s(w2, (-.9, -.05, -1.0), (-1.1, -.5, -1.6), .08, "white")
    hold(w2)
    # ---- tail, thrown round
    t_ = bev.grp("tail", r, (3.4, .56, .95), rot=(6, 6, -4))
    hull(t_, [(-1.35, .1, .68, .62), (0, .12, .55, .5), (1.6, .2, .36, .3), (3.0, .3, .16, .12)])
    for i in range(10):
        a, a1 = 2 * math.pi * (i + .5) / 10, 2 * math.pi * (i + 1.5) / 10
        p0, p1 = [(-1.35, .1 + math.sin(q) * .68, math.cos(q) * .62) for q in (a, a1)]
        L = (.2, .45, .15, .3, .5, .1, .35, .2, .42, .16)[i]
        am = (a + a1) / 2
        mid, n_ = (-1.35 - L, .1 + math.sin(am) * .7, math.cos(am) * .64), (0, math.sin(am), math.cos(am))
        skin(t_, [([p0, p1, mid], "hazard", n_), ([p0, p1, mid], "char", tuple(-q for q in n_))])
    c(t_, .56, .02, (-1.37, .1, 0), "char", 10, "x")
    w = Wall(t_, (1.6, -.05), (3.5, -.05))
    w.plate([(-.25, .3), (.95, .3), (1.05, 1.9), (.8, 3.35), (.45, 3.55), (.2, 2.8)], -.1, 0, "poppy")
    w.plate([(.19, 2.45), (.98, 2.45), (1.04, 2.0), (.06, 2.0)], -.115, .015, "white")
    for e in (-1, 1):
        hexbox(t_, [(1.9, .38, e * .1), (3.1, .38, e * .1), (3.05, .42, e * 1.6), (2.4, .42, e * 1.6)], [(1.9, .46, e * .1), (3.1, .46, e * .1), (3.05, .47, e * 1.6), (2.4, .47, e * 1.6)], "hazard")
    hold(t_)
    bev.blob("p", (.85, .62, .6), (5.75, .1, .75), ms("soil_d soil soil"), r, seed=8, subdiv=1, jit=.16)     # the earth it pushed up
    # wheel, bent strut
    rev(r, [(-.1, .18), (-.13, .36), (0, .42), (.13, .36), (.1, .18)], (1.5, .42, -2.9), "char", 11, axis="z", closed=True, rot=(16, 40, 0))["held"] = True
    c(r, .2, .12, (1.5, .42, -2.9), "white", 8, rot=(90 + 16, 40, 0))["held"] = True
    # ---- the mail: sacks and letters, thickest where the hull broke
    for x, z, ry, k in ((1.15, -1.0, 20, 1), (.9, 1.35, -40, 1), (2.0, -.5, 70, .85), (1.65, 2.5, 10, .9)):
        q = spot(r, x, z, ry)
        hold(rev(q, [(0, .3 * k), (.16, .44 * k), (.42 * k, .4 * k), (.66 * k, .16 * k), (.74 * k, .1 * k), (.86 * k, .2 * k)], (0, .0, 0), "canvas", 8, rot=(0, 0, 24 if k < 1 else 6)))
    b(r, (.6, .4, .45), (2.35, .2, -1.9), "wood", 0, rot_y=24)
    b(r, (.08, .43, .48), (2.35, .2, -1.9), "poppy", 0, rot_y=24)
    P = {"white": [], "sky": [], "canvas": [], "poppy": []}
    n = 0
    while n < 78:
        a, q = g.uniform(0, 6.28), abs(g.gauss(0, 2.6))
        x, z = 1.4 + math.cos(a) * q * 1.25, .2 + math.sin(a) * q
        if abs(x) > 6.7 or abs(z) > 5.7:
            continue
        ry, y = g.uniform(0, 3.14), .05 + .02 * (n % 7)
        u, v = Vector((math.cos(ry), g.uniform(-.12, .12), math.sin(ry))) * .19, Vector((-math.sin(ry), g.uniform(-.12, .12), math.cos(ry))) * .125
        c0 = Vector((x, y + .04, z))
        k = g.choice(("white", "white", "white", "sky", "canvas"))
        P[k].append([tuple(c0 + a_ * u + b_ * v) for a_, b_ in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        up_ = Vector((0, .016, 0))
        P["poppy"].append([tuple(c0 + a_ * u + b_ * v + up_) for a_, b_ in ((.5, .3), (.86, .3), (.86, .82), (.5, .82))])
        n += 1
    for k, q in P.items():
        o = skin(r, [(pts, k, (0, 1, 0)) for pts in q])
        o["decal"] = True
    # poppies round about
    poppies(r, [(-6.0 + g.uniform(-.9, .9), -1.6 + g.uniform(-1.4, 1.4)) for _ in range(12)] + [(g.uniform(4.2, 6.6), g.uniform(-2.6, -.6)) for _ in range(10)] + [(g.uniform(-1, 2), g.uniform(3.8, 5.4)) for _ in range(8)] + [(-.3, -5.7), (.2, -5.6), (.5, -5.3), (-.7, -5.4)], 4)
    col(r, "Hull", (6.4, 2.2, 1.9), (-1.5, 1.1, -.5), -20)
    NOTES["Place_PlaneWreck"] = "Not walkable, but one can walk below the south wing. Collision: hull, tail, broken wing; the gap between hull and tail is only 0.5 m."
    col(r, "Tail", (4.4, 1.6, 1.3), (4.2, .8, .9), 6)
    col(r, "Wing", (2.0, 1.0, 4.4), (-3.1, .5, 4.05), -38)


@house("Place_SpeakerTower", (4, 11, 4), 2500, dict(steel_d="steel", concrete="concrete_l", concrete_w="concrete_l", concrete_d="concrete_l", blossom_d="blossom", blossom_l="blossom", poppy_d="poppy", wood_l="wood", grass_d="grass", grass_l="grass", petrol_d="petrol", petrol_l="petrol"))
def speakertower(r):
    """PLEASE WAIT, eight times, in every direction. Somebody climbed up at night with a pillow. A stork took the rest of the roof."""
    lit = group(r, "Light_Blink")
    TOP = 7.9
    leg = lambda q, y: (((-1, -1), (1, -1), (1, 1), (-1, 1))[q % 4][0] * (1.55 - 1.0 * y / TOP), y, ((-1, -1), (1, -1), (1, 1), (-1, 1))[q % 4][1] * (1.55 - 1.0 * y / TOP))
    for q in range(4):
        x, _, z = leg(q, 0)
        b(r, (.62, .3, .62), (x, .15, z), "concrete_d concrete concrete_l", 0)
        s(r, leg(q, .1), leg(q, TOP), .17, "petrol")
    lv = [.5, 2.6, 4.5, 6.2, 7.6]
    for i, y in enumerate(lv):
        for q in range(4):
            s(r, leg(q, y), leg(q + 1, y), .09, "petrol")
            if i + 1 < len(lv):
                if (q + i) % 2:
                    s(r, leg(q, y), leg(q + 1, lv[i + 1]), .07, "steel")
                else:
                    s(r, leg(q + 1, y), leg(q, lv[i + 1]), .07, "steel")
    # platform and rail
    b(r, (2.3, .12, 2.3), (0, TOP + .02, 0), "steel_d wood wood_l", 0)
    for q in range(4):
        e0, e1 = [((-1, -1), (1, -1), (1, 1), (-1, 1))[k % 4] for k in (q, q + 1)]
        s(r, (e0[0] * 1.1, TOP + .05, e0[1] * 1.1), (e0[0] * 1.1, TOP + .85, e0[1] * 1.1), .07, "hazard")
        s(r, (e0[0] * 1.1, TOP + .85, e0[1] * 1.1), (e1[0] * 1.1, TOP + .85, e1[1] * 1.1), .07, "hazard")
    c(r, .13, 2.5, (0, TOP + 1.25, 0), "petrol", 8)
    # horns: four big ones above, four small ones below the platform
    def horn(at, yaw, R, L, key="concrete_l", tilt=8):
        p = bev.grp("horn", r, at, rot=(-tilt, yaw, 0))                                               # opens to -z
        rev(p, [(-.1, R * .3), (L * .25, R * .2), (L * .7, R * .55), (L, R), (L - .03, R * .9), (L * .62, R * .4), (L * .4, .02)], (0, 0, 0), key + " char hazard", 10, lambda k, i: 2 if k == 3 else (1 if k > 3 else 0), rot=(-90, 0, 0))
        c(p, R * .34, .26, (0, 0, .16), "steel_d", 8, "z")
        return p
    for i in range(4):
        horn((math.sin(math.radians(i * 90 + 180)) * .34, TOP + 1.6, math.cos(math.radians(i * 90 + 180)) * .34), i * 90, .68, 1.05)
        a = math.radians(i * 90 + 225)
        horn((math.sin(a) * .75, TOP - .5, math.cos(a) * .75), i * 90 + 45, .46, .8, "steel_l", 14)
    # the pillow, in the horn that looks at the camera
    a = math.radians(225)
    q = bev.grp("pillow", r, (math.sin(a) * 1.5, TOP - .74, math.cos(a) * 1.5), rot=(-14, 45, 10))
    hold(bev.blob("p", (.42, .3, .24), (0, 0, 0), ms("blossom_d blossom blossom_l"), q, seed=4, subdiv=1, jit=.12))
    hold(b(q, (.86, .1, .06), (0, 0, -.05), "white", 0))
    # stork
    NY = TOP + 2.5
    hold(rev(r, [(0, .3), (.18, .62), (.26, .56), (.12, .1)], (0, NY - .05, 0), "wood wood_l", 9, lambda k, i: i % 2))
    for q in range(5):
        a = q * 1.3
        s(r, (math.cos(a) * .3, NY + .08, math.sin(a) * .3), (math.cos(a + .5) * .78, NY + .16, math.sin(a + .5) * .78), .045, "wood_l")
    p = spot(r, 0, 0, 50, NY + .02)
    prism(p, [(-.24, .22), (-.05, .1), (.3, .16), (.46, .26), (.1, .36), (-.18, .36)], .13, (0, 0, 0), "white")
    prism(p, [(.1, .16), (.52, .2), (.42, .32), (.1, .34)], .15, (0, 0, 0), "char")
    tube(p, [(0, .26, -.18), (0, .42, -.32), (0, .48, -.3)], .05, "white", 5)
    ball(p, (0, .5, -.33), .075, "white", 6)
    cone(p, (0, .49, -.38), .035, .32, "poppy", 4, rot=(-104, 0, 0))
    hold(p)
    # board, cabinet, ladder, lamp
    b(r, (2.5, 1.15, .1), (0, 3.4, -1.3), "hazard", 0)
    w = Wall(r, (-1.25, -1.35), (1.25, -1.35))
    w.text("PLEASE", 0, 3.5, .25, "char", .014, .26, 1.45)
    w.text("WAIT", 0, 2.96, .25, "char", .014, .26, 1.45)
    for e in (-1, 1):
        s(r, (-1.46, .0, e * .22), (-.62, TOP + .8, e * .22), .06, "steel_l")
    for i in range(17):
        t = (i + .7) / 18
        s(r, (-1.46 + .84 * t, (TOP + .8) * t, -.22), (-1.46 + .84 * t, (TOP + .8) * t, .22), .045, "steel_l")
    b(r, (.8, 1.2, .5), (.35, .62, .9), "petrol_d petrol petrol_l", 0)
    b(r, (.86, .08, .56), (.35, 1.24, .9), "steel_l", 0)
    b(r, (.9, .12, .7), (.35, .06, .9), "concrete_l", 0)
    tube(r, [(.35, 1.2, .9), (.35, 1.8, .5), (.05, 2.2, .1), (0, TOP - .1, 0)], .05, "char", 5)
    c(lit, .1, .2, (1.1, TOP + .98, -1.1), "glow_red", 7)
    c(lit, .1, .2, (-1.1, TOP + .98, 1.1), "glow_red", 7)
    flat(r, [(blot(0, 0, 1.75, 3, 10, 1.0), "concrete_w")], .02)
    poppies(r, [(-1.75, -1.1), (-1.8, -.9), (1.2, -1.85), (1.0, -1.8), (1.85, .3), (-1.0, 1.85), (-1.85, 1.0)], 3)
    col(r, "Tower", (3.4, 3.2, 3.4), (0, 1.6, 0))
    NOTES["Place_SpeakerTower"] = "Not walkable. Light_Blink: two red lamps on the rail."
