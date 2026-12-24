"""Blackpine Forest: the buildings, the gondola and the seaplane in the ice.

The game camera always looks from (-x, -z) and 50 degrees down, so main doors, signs and porches are on the -z and -x sides.
Every house that can be entered is a cutaway: on the two sides next to the camera the wall above CUT belongs to Deco_Roof,
so the room lies open as soon as the roof hides. The collision keeps the full height. The lit windows stay with the wall.
Floors are mosaics in one plane at 2 cm, rugs lie at 4 cm. Thick snow lies on every top.
"""
import random
import sys

from forest.kit import *  # noqa: F401,F403

CUT = 1.4          # metres: height of the camera side walls while the roof is hidden
WOOD = "log log_l log_d bark_l plank"

STROKES.update({  # noqa: F405  letters the harvest signs did not need
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (1, .3, 1, 1.3), (0, 0, 1, .3), (0, 1.6, 1, 1.3)),
    "O": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (0, 1.6, 1, 1.6)),
    "B": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (0, .8, 1, .8), (0, 1.6, 1, 1.6)),
    "P": ((0, 0, 0, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 1.6, 1, 1.6)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .3, 0)),
    "-": ((0, .8, 1, .8),),
})


# ---------------------------------------------------------------- no two faces in one plane

def unstick(r, rounds=8):
    """Parts that rest on or in each other share planes, and such faces flicker. The face of the smaller part moves 1 cm along
    its normal: a cup sinks into the table, a frame stands proud of its wall."""
    bpy.context.view_layer.update()
    for _ in range(rounds):
        parts = {o.name: o for o in meshes(r)}
        mats = {n: o.data.materials[0].name for n, o in parts.items()}
        near = {q[:2] for q in check_coplanar.coplanar(list(parts.values()), dist=NEAR + .0005)}
        hits = [q for q in check_coplanar.coplanar(list(parts.values()), dist=FAR + .0005)
                if q[:2] in near or mats[q[0]] != mats[q[1]] and q[2] > 4000]
        if not hits:
            return
        moved = {}
        for a, d, _, at in hits:
            o, big = sorted((parts[a], parts[d]), key=lambda p: (p.dimensions.x * p.dimensions.y + p.dimensions.y * p.dimensions.z + p.dimensions.z * p.dimensions.x, p.name))
            mw, at = o.matrix_world, Vector(at)
            n3 = mw.to_3x3()
            bn = [((big.matrix_world.to_3x3() @ f.normal).normalized(), big.matrix_world @ f.center) for f in big.data.polygons]
            for f in o.data.polygons:
                n, p0 = (n3 @ f.normal).normalized(), mw @ f.center
                if abs((at - p0).dot(n)) > .012 or (n.z < -.9 and p0.z < .03):
                    continue
                if any(abs(n.dot(q)) > .999 and abs((p1 - p0).dot(n)) < .012 for q, p1 in bn):
                    for i in f.vertices:
                        moved.setdefault((o.name, i), {})[tuple(round(c_, 2) for c_ in n)] = n
        for (name, i), ns in moved.items():
            o = parts[name]
            o.data.vertices[i].co += o.matrix_world.to_3x3().inverted() @ (sum(ns.values(), Vector()) * .0104)
        for name in {k[0] for k in moved}:
            parts[name].data.update()
        bpy.context.view_layer.update()


def building(name, size, budget, **k):
    def deco(fn):
        def run(r):
            fn(r)
            unstick(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


# ---------------------------------------------------------------- flat work

def _from(o):
    """Fault reports name the line that asked for a part, not the helper."""
    f = sys._getframe(2)
    while f.f_code.co_name in _HELPERS:
        f = f.f_back
    o["line"] = f.f_lineno
    return o


def flat(r, polys, y=.02):
    """Mosaic: [([(x, z), ...], key), ...] side by side in one plane, seen from above. One part."""
    return skin(r, [([(x, y, z) for x, z in pts], k, (0, 1, 0)) for pts, k in polys])


def skin(r, faces, held=True):
    """One part from single faces [(points, key, direction it looks to)]. Only the visible sides."""
    keys = sorted({k for _, k, _ in faces})
    bm = bmesh.new()
    for pts, k, look in faces:
        f = bm.faces.new([bm.verts.new(bev.U(*p)) for p in pts])
        f.normal_update()
        if f.normal.dot(Vector(bev.U(*look))) < 0:
            f.normal_flip()
        f.material_index = keys.index(k)
    o = bev._obj("p", bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), r)
    o["held"] = held
    return _from(o)


def rect(x0, x1, z0, z1):
    return [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]


def planks(x0, x1, z0, z1, seed, keys=("plank", "plank_d", "plank", "log_l"), w=.5, along="x", hole=None):
    """Floor boards with staggered joints. hole: rectangle left out (x0, x1, z0, z1), its borders on board joints."""
    g, out = random.Random(seed), []
    lo, hi, a0, a1 = (z0, z1, x0, x1) if along == "x" else (x0, x1, z0, z1)
    n = max(1, round((hi - lo) / w))
    w = (hi - lo) / n
    for i in range(n):
        a, k0 = a0, None
        while a < a1 - 1e-6:
            e = a + g.uniform(1.6, 3.4)
            e = a1 if e > a1 - .9 else e
            k = g.choice([q for q in keys if q != k0] or keys)
            k0 = k
            q = rect(a, e, lo + i * w, lo + (i + 1) * w)
            out.append((q if along == "x" else [(z, x) for x, z in q], k))
            a = e
    return out


class Side:
    """A wall seen from outside: a = along the wall, y = up, o = out of the wall. ax "z": the wall looks to sg * z."""

    def __init__(self, r, ax, sg, d):
        self.r, self.ax, self.sg, self.d = r, ax, sg, d        # d: signed place of the plane on its axis
        self.n = (0, 0, sg) if ax == "z" else (sg, 0, 0)

    def on(self, r):
        return Side(r, self.ax, self.sg, self.d)

    def at(self, a, y, o=0.0):
        w = self.d + self.sg * o
        return (a, y, w) if self.ax == "z" else (w, y, a)

    def box(self, a, y, w, h, d, key, o=0.0, **k):
        """Middle (a, y), middle of its depth o in front of the plane."""
        return _from(b(self.r, (w, h, d) if self.ax == "z" else (d, h, w), self.at(a, y, o), key, k.pop("bevel", 0), **k))

    def many(self, polys, t):
        return _from(skin(self.r, [([self.at(a, y, t) for a, y in pts], k, self.n) for pts, k in polys]))

    def poly(self, pts, t, key):
        return self.many([(pts, key)], t)

    def quad(self, a, y, w, h, t, key):
        return self.poly([(a - w / 2, y - h / 2), (a + w / 2, y - h / 2), (a + w / 2, y + h / 2), (a - w / 2, y + h / 2)], t, key)

    def bar(self, a0, y0, a1, y1, w, key, o=.05, h=None):
        return _from(s(self.r, self.at(a0, y0, o), self.at(a1, y1, o), w, key, h))

    def disc(self, a, y, rad, t, key, n=12, rad0=0.0, start=0.0):
        pt = lambda q, i: (a + math.cos(start + 2 * math.pi * i / n) * q, y + math.sin(start + 2 * math.pi * i / n) * q)
        if rad0 <= 0:
            return self.poly([pt(rad, i) for i in range(n)], t, key)
        return self.many([([pt(rad0, i), pt(rad, i), pt(rad, i + 1), pt(rad0, i + 1)], key) for i in range(n)], t)

    def text(self, word, a, y, size, key, t=.05, w=.24, gap=1.5):
        """Painted word, middle of its foot at (a, y), readable from outside."""
        flip = -self.sg if self.ax == "z" else self.sg         # to the right for the reader
        for i, ch in enumerate(word):
            for j, (x0, y0, x1, y1) in enumerate(STROKES.get(ch, ())):
                p, q = (Vector((a + flip * ((i - (len(word) - 1) / 2) * gap + x - .5) * size, y + v * size)) for x, v in ((x0, y0), (x1, y1)))
                e = (q - p).normalized() * w * size / 2
                f = Vector((-e.y, e.x))
                self.poly([tuple(v) for v in (p - e + f, q + e + f, q + e - f, p - e - f)], t + .011 * j, key)


# ---------------------------------------------------------------- walls

def _hexas(r, solids, keys, held=False):
    """Many closed bodies in one part: [(ring0, ring1, key index, cap index)], rings of points of the same count."""
    if not solids:
        return None
    v, f, t = [], [], []
    for r0, r1, k, cap in solids:
        n, i0 = len(r0), len(v)
        v += r0 + r1
        f += [[i0 + i, i0 + (i + 1) % n, i0 + n + (i + 1) % n, i0 + n + i] for i in range(n)] + [list(range(i0, i0 + n)), list(range(i0 + n, i0 + 2 * n))]
        t += [k] * n + [cap, cap]
    o = mesh(r, v, f, keys, t)
    o["held"] = held
    return _from(o)


def _gaps(a0, a1, holes):
    """The stretches of a0..a1 outside the holes."""
    out, a = [], a0
    for h0, h1 in sorted(holes):
        if h0 > a + .02:
            out.append((a, h0))
        a = max(a, h1)
    if a1 > a + .02:
        out.append((a, a1))
    return out


def logs(r, top, ax, d, a0, a1, n, seed, S=.46, holes=(), cut=None, ends=.28, keys=WOOD, mix=(0, 0, 1, 2)):
    """Wall of round logs, n rows. Walls of the other direction lie half a row lower, so the corners interlock."""
    g, low, high, R = random.Random(seed), [], [], S * .6
    for i in range(n):
        y = S * (i + (.5 if ax == "z" else 0))
        k = g.choice(mix)
        ring = [(math.cos(math.radians(30 + 60 * j)) * R, y + math.sin(math.radians(30 + 60 * j)) * R) for j in range(6)]
        at = (lambda a, o, h: (a, h, d + o)) if ax == "z" else (lambda a, o, h: (d + o, h, a))
        for e0, e1 in _gaps(a0 - ends - g.uniform(0, .05), a1 + ends + g.uniform(0, .05), [(h[0], h[1]) for h in holes if h[2] < y < h[3]]):
            (low if cut is None or y < cut else high).append(([at(e0, o, h) for o, h in ring], [at(e1, o, h) for o, h in ring], k, 4))
    _hexas(r, low, keys)
    _hexas(top, high, keys)


def boards(r, top, ax, d, a0, a1, H, seed, keys, holes=(), cut=None, w=.5, t=.16, low=0.0):
    """Wall of upright boards."""
    g, lo, hi = random.Random(seed), [], []
    n = max(1, round((a1 - a0) / w))
    w = (a1 - a0) / n
    at = (lambda a, o, h: (a, h, d + o)) if ax == "z" else (lambda a, o, h: (d + o, h, a))
    count, k0 = len(keys.split()), 0
    for i in range(n):
        p0, p1 = a0 + i * w, a0 + (i + 1) * w
        k = g.choice([q for q in range(count) if q != k0] or [0])
        k0, th = k, t * (.5 if i % 2 else .62)
        for y0, y1 in _gaps(low, H, [(h[2], h[3]) for h in holes if h[0] < (p0 + p1) / 2 < h[1]] + ([(cut, cut)] if cut else [])):
            for q0, q1, out in ((y0, min(y1, cut or 99), lo), (max(y0, (cut or 99) + .034), y1, hi)):
                if q1 > q0 + .02:
                    ring = lambda y: [at(p0, -th, y), at(p1, -th, y), at(p1, th, y), at(p0, th, y)]
                    out.append((ring(q0), ring(q1), k, k))
    _hexas(r, lo, keys)
    _hexas(top, hi, keys)


def wallcol(r, ax, d, a0, a1, H, doors=(), t=.5, name="Wall"):
    for e0, e1 in _gaps(a0, a1, [(a - w / 2, a + w / 2) for a, w in doors]):
        L, c0 = e1 - e0, (e0 + e1) / 2
        col(r, name, (L, H, t) if ax == "z" else (t, H, L), (c0, H / 2, d) if ax == "z" else (d, H / 2, c0))


def snap(ax, y, S=.46):
    """Nearest joint between two logs."""
    f = 0 if ax == "z" else .5
    return (round(y / S - f) + f) * S


def window(sd, light, a, y0, y1, w, trim="cream", shut=None, depth=.62, nx=2, ny=2, snow=True, pane="glow_amber"):
    """Frame, lit pane and glazing bars, seen from both sides. sd: plane through the middle of the wall."""
    h, y = y1 - y0, (y0 + y1) / 2
    for e in (-1, 1):
        sd.box(a + e * (w / 2 - .02), y, .16, h + .16, depth, trim)
        sd.box(a, y + e * (h / 2 - .01), w + .24, .16, depth + .04, trim)
    sd.on(light).box(a, y, w - .1, h - .1, .08, pane)
    for i in range(1, nx):
        sd.box(a - w / 2 + w * i / nx, y, .07, h - .1, .16, trim)
    for j in range(1, ny):
        sd.box(a, y0 + h * j / ny, w - .1, .07, .19, trim)
    if snow:
        sd.box(a, y0 + .06, w + .3, .15, .22, "snow", depth / 2 + .08, taper=.8)
    if shut:
        for e in (-1, 1):
            q = a + e * (w / 2 + .1 + w * .24)
            sd.box(q, y, w * .46, h + .1, .18, shut, depth / 2 - .02)
            sd.poly([(q - .1, y), (q, y - .17), (q + .1, y), (q, y + .17)], depth / 2 + .085, trim)


def doorframe(sd, a, w, h, key="log_d", depth=.66, post=.24):
    for e in (-1, 1):
        sd.box(a + e * (w / 2 + post / 2 - .03), h / 2, post, h, depth, key)
    sd.box(a, h + .1, w + post * 2 + .3, .26, depth + .06, key)


def leaf(r, hinge, w, h, yaw, key="plank_d", trim="iron", wind=False):
    """Door leaf from its hinge along +x of the turned group."""
    p = bev.grp("leaf", r, hinge, rot_y=yaw)
    bx(p, (w, h - .06, .1), (w / 2, h / 2, 0), key)
    for y in (.45, h - .5):
        bx(p, (w - .16, .12, .16), (w / 2, y, 0), trim)
    if wind:
        bx(p, (w * .56, h * .3, .13), (w / 2, h * .54, 0), "glow_amber")
    bx(p, (.07, .22, .26), (w - .16, h * .46, 0), "gold")
    return p


# ---------------------------------------------------------------- snow and roofs

def drift(sd, a0, a1, h, dep, seed, o=.2, n=None):
    """Snow blown against a wall."""
    g = random.Random(seed)
    n = n or max(2, round((a1 - a0) / 1.1))
    P = []
    for i in range(n + 1):
        k = (.12 if i in (0, n) else g.uniform(.6, 1.05))
        a = a0 + (a1 - a0) * i / n
        P.append((sd.at(a, h * k, o), sd.at(a, h * k * .55, o + dep * k * .4), sd.at(a, 0, o + dep * k)))
    look = tuple(q + (1.2 if i == 1 else 0) for i, q in enumerate(sd.n))
    F = []
    for i, (p, q) in enumerate(zip(P, P[1:])):
        F += [([p[0], q[0], q[1], p[1]], "snow_l" if i % 3 else "snow", look), ([p[1], q[1], q[2], p[2]], "snow" if i % 2 else "snow_d", look)]
    return _from(skin(sd.r, F))


def icicles(r, spots, seed, size=(.2, .55)):
    """Row of icicles hanging from the points."""
    g, S_ = random.Random(seed), []
    v, f = [], []
    for x, y, z in spots:
        i0, L, q = len(v), g.uniform(*size), g.uniform(.035, .06)
        v += [(x + math.cos(a) * q, y + .04, z + math.sin(a) * q) for a in (0, 2.1, 4.2)] + [(x, y - L, z)]
        f += [[i0, i0 + 1, i0 + 3], [i0 + 1, i0 + 2, i0 + 3], [i0 + 2, i0, i0 + 3], [i0, i0 + 1, i0 + 2]]
    o = mesh(r, v, f, "ice_l ice", [0, 0, 1, 1] * (len(v) // 4))
    o["held"] = True
    return _from(o)


def roof(top, ax, hl, RZ, E, RY, seed, at=(0, 0), th=.34, n=None, slid=(), trim="log_d", under="log_d", ice=(-1,), horns=0.0, board=.3, rake=(-1, 1), bare=(),
         shingle=("bark", "bark_d", "log_d")):
    """Gabled roof under thick snow. Ridge along ax, half length hl, half span RZ, eaves at E, ridge at RY (top of the boards).
    slid: {(station, side): share of the slope} where the snow has come down and the shingles show. ice: sides with icicles.
    horns: how far the carved rake boards cross over the ridge. rake: ends that have boards."""
    g = random.Random(seed)
    n = n or max(4, round(hl * 2 / 1.5))
    slid = dict(slid)
    for q, amp in bare:                          # the snow line wanders up and down the slope
        w0, w1 = g.uniform(0, 6), g.uniform(0, 6)
        for k in range(n + 1):
            w = .5 + .32 * math.sin(w0 + k * 1.13) + .18 * math.sin(w1 + k * 2.3)
            slid.setdefault((k, q), max(0, amp * w))
    cx, cz = at
    F = (lambda u, y, v: (cx + u, y, cz + v)) if ax == "x" else (lambda u, y, v: (cx + v, y, cz + u))
    L = math.hypot(RZ, RY - E)
    dn, up = Vector((RZ, E - RY)) / L, Vector((RY - E, RZ)) / L                  # down the slope, out of it (v, y)
    base = lambda t: Vector((RZ * (1 - t), E + (RY - E) * t))
    T = .15
    # boards
    prof = [(RZ, E), (0, RY), (-RZ, E), (-RZ + up.x * T, E - up.y * T), (0, RY - T / up.y), (RZ - up.x * T, E - up.y * T)]
    v = [F(.035 - hl, y, q) for q, y in prof] + [F(hl - .035, y, q) for q, y in prof]
    _from(mesh(top, v, [[i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i] for i in range(6)] + [[0, 1, 4, 5], [1, 2, 3, 4], [6, 7, 10, 11], [7, 8, 9, 10]], under))
    # snow
    rings = []
    for k in range(n + 1):
        u, half = -hl + 2 * hl * k / n, {}
        for q in (-1, 1):
            t0 = slid.get((k, q), 0) + (g.uniform(-.005, .02))
            tq, o = th * g.uniform(.85, 1.15), g.uniform(.08, .17)
            P = [base(t0) - up * .03, base(t0) + dn * o + up * tq * .3, base(t0) + dn * o * .35 + up * tq * .85, base((t0 + 1) / 2) + up * tq * g.uniform(.95, 1.1)]
            half[q] = [(p.x * q, p.y) for p in P]
        ridge = RY + th * g.uniform(.95, 1.15)
        rings.append([F(u, y, q) for q, y in half[-1] + [(0, ridge)] + half[1][::-1] + [(0, RY - .04)]])
    M = len(rings[0])
    v, f, t = [p for q in rings for p in q], [], []
    ton = [2, 1, 0, 3, 3, 0, 1, 2, 2, 2]                                     # lip, lip, lower slope, slope to the ridge, and back
    for k in range(n):
        for i in range(M):
            f.append([k * M + i, k * M + (i + 1) % M, (k + 1) * M + (i + 1) % M, (k + 1) * M + i])
            t.append(ton[i])
    half_ = M // 2
    for k in (0, n):                                                             # end faces, left and right half (the ring is a chevron)
        f += [[k * M + i for i in range(half_)] + [k * M + M - 1], [k * M + i for i in range(half_ - 1, M)]]
        t += [1, 1]
    _from(mesh(top, v, f, "snow snow_d snow_s snow_l", t))
    # shingles where the snow has gone
    for q in (-1, 1):
        S_ = [k for k in range(n + 1) if slid.get((k, q), 0) > .015]
        if S_:
            u0, u1 = -hl + 2 * hl * max(0, S_[0] - 1) / n, -hl + 2 * hl * min(n, S_[-1] + 1) / n
            tm = max(slid[k, q] for k in S_) + .06
            rows, cols, faces = max(2, round(tm * L / .42)), max(2, round((u1 - u0) / .5)), []
            for j in range(rows):
                p0, p1 = base(tm * j / rows) + up * .035, base(tm * (j + 1) / rows) + up * .012
                for i in range(cols):
                    a0, a1 = u0 + (u1 - u0) * i / cols, u0 + (u1 - u0) * (i + 1) / cols
                    faces.append(([F(a0, p0.y, p0.x * q), F(a1, p0.y, p0.x * q), F(a1, p1.y, p1.x * q), F(a0, p1.y, p1.x * q)], g.choice(shingle), F(0 - cx * (ax == "x"), 1, q)))
            skin(top, faces)
    # rake boards, crossed over the ridge
    for e in rake:
        for q in (-1, 1):
            p0, p1 = base(-.03) - up * .08, base(1) - up * .08 + Vector((-dn.x, -dn.y)) * (horns + .04)
            u = e * (hl + .04 + (.035 if q > 0 else 0))
            _from(s(top, F(u, p0.y, p0.x * q), F(u, p1.y, p1.x * q), .12, trim, board))
            if horns:
                p2 = p1 + Vector((-.05, .42 * horns))
                _from(s(top, F(u, p1.y - .06, p1.x * q), F(u, p2.y, p2.x * q), .115, trim, board * .7))
    for q in ice:
        sp = []
        for k in range(int(hl * 2.6)):
            u = g.uniform(-hl + .1, hl - .1)
            if slid.get((round((u + hl) / (2 * hl) * n), q), 0) < .02:
                sp.append(F(u, E + .0, q * (RZ + .06)))
        if sp:
            icicles(top, sp, seed + 5)
    return base


def gable(top, sd, hw, y0, y1, seed, keys=("log", "log_d", "log_l"), n=8, a=0.0, o=.0, step=None):
    """Triangle of upright boards between the wall and the roof, outer side."""
    g, P, k0 = random.Random(seed), [], None
    line = lambda x: y0 + (y1 - y0) * (1 - abs(x) / hw)
    for i in range(n):
        x0, x1 = -hw + 2 * hw * i / n, -hw + 2 * hw * (i + 1) / n
        k = g.choice([q for q in keys if q != k0])
        k0 = k
        pts = [(a + x0, y0), (a + x1, y0)] + ([(a + x1, line(x1))] if line(x1) > y0 + .01 else []) + ([(a + x0, line(x0))] if line(x0) > y0 + .01 else [])
        P.append((pts, k))
    return _from(sd.on(top).many(P, o))


def stones(sd, a0, a1, y0, y1, seed, count, t=.02, keys=("rock_l", "rock_d", "rock_l"), size=(.16, .3)):
    """Field stones shown on a wall of rock."""
    g, P, used = random.Random(seed), [], []
    for _ in range(count * 12):
        if len(P) >= count:
            break
        w, h = g.uniform(*size), g.uniform(*size) * .7
        a, y = g.uniform(a0 + w, a1 - w), g.uniform(y0 + h, y1 - h)
        if any(abs(a - p) < w + pw and abs(y - q) < h + ph for p, q, pw, ph in used):
            continue
        used.append((a, y, w, h))
        P.append(([(a - w, y - h * .4), (a - w * .4, y - h), (a + w * .7, y - h * .8), (a + w, y + h * .3), (a + w * .3, y + h), (a - w * .7, y + h * .7)], g.choice(keys)))
    return _from(sd.many(P, t))


def chimney(top, x, z, w, d, y0, y1, seed):
    b(top, (w, y1 - y0, d), (x, (y0 + y1) / 2, z), "rock", bevel=.05)
    for sd, cn, q in ((Side(top, "x", -1, x - w / 2), z, d), (Side(top, "z", -1, z - d / 2), x, w)):
        stones(sd, cn - q / 2 + .04, cn + q / 2 - .04, y0 + .1, y1 - .25, seed, max(3, int(q * (y1 - y0) * 2.2)))
    b(top, (w + .24, .2, d + .24), (x, y1 - .02, z), "rock_d", bevel=0)
    bx(top, (w - .3, .24, d - .3), (x, y1 + .1, z), "bark_d")
    b(top, (w + .26, .16, .22), (x, y1 + .13, z - d / 2 - .02), "snow_l", bevel=0, taper=.86)
    b(top, (.22, .15, d - .1), (x - w / 2 - .02, y1 + .125, z + .1), "snow", bevel=0, taper=.86)


# ---------------------------------------------------------------- things in the rooms

def antlers(r, at, size, ax="z", sg=-1, key="bone", skull=True):
    """Hunting trophy on a wall: two beams with tines."""
    sd = Side(r, ax, sg, at[2] if ax == "z" else at[0])
    a0, y0, q = (at[0] if ax == "z" else at[2]), at[1], size
    if skull:
        sd.poly([(a0 - .24 * q, y0 + .16 * q), (a0, y0 - .42 * q), (a0 + .24 * q, y0 + .16 * q), (a0, y0 + .28 * q)], .03, "log_d")
        sd.box(a0, y0 - .04 * q, .2 * q, .36 * q, .16 * q, key, .1 * q, taper=1.3)
    for e in (-1, 1):
        P = [(0.05, .1, .08), (.42, .26, .22), (.74, .62, .3), (.8, 1.05, .22)]
        for p, n in zip(P, P[1:]):
            _from(s(r, sd.at(a0 + e * p[0] * q, y0 + p[1] * q, p[2] * q), sd.at(a0 + e * n[0] * q, y0 + n[1] * q, n[2] * q), .12 * q, key))
        for (p, n) in (((.3, .2, .18), (.22, .56, .4)), ((.56, .42, .26), (.42, .86, .44)), ((.74, .62, .3), (1.05, .8, .4)), ((.78, .9, .24), (.58, 1.2, .3))):
            _from(s(r, sd.at(a0 + e * p[0] * q, y0 + p[1] * q, p[2] * q), sd.at(a0 + e * n[0] * q, y0 + n[1] * q, n[2] * q), .085 * q, key))


def deer_head(r, at, size=1.0, ax="z", sg=-1):
    sd = Side(r, ax, sg, at[2] if ax == "z" else at[0])
    a, y, q = (at[0] if ax == "z" else at[2]), at[1], size
    sd.disc(a, y, .34 * q, .04, "log_l", 8, start=.39)
    _from(s(r, sd.at(a, y - .06, 0), sd.at(a, y + .16 * q, .4 * q), .26 * q, "fur", .34 * q))
    _from(s(r, sd.at(a, y + .24 * q, .28 * q), sd.at(a, y + .06 * q, .74 * q), .2 * q, "leather", .22 * q))
    antlers(r, tuple(Vector(sd.at(a, y + .3 * q, .22 * q))), .72 * q, ax, sg, skull=False)


def lantern(r, light, at, size=1.0, hang=0.0):
    x, y, z = at
    if r.name.startswith("set"):                 # the lamp belongs to the group of lights, but stands where the furniture stands
        g = bev.grp("set", light)
        g.location, g.rotation_euler = r.location, r.rotation_euler
        light = g
    q = size
    y += 0 if hang else .17 * q                  # without a hook y is the top of the table it stands on
    bx(r, (.2 * q, .05 * q, .2 * q), (x, y - .15 * q, z), "iron")
    b(r, (.26 * q, .1 * q, .26 * q), (x, y + .17 * q, z), "iron", bevel=0, taper=.5)
    bx(light, (.15 * q, .29 * q, .15 * q), (x, y, z), "glow_amber")
    if hang:
        _from(s(r, (x, y + .2 * q, z), (x, y + hang, z), .04, "iron"))


def rug(r, x, z, w, d, keys=("red", "cream", "red_d"), yaw=0.0, y=.04):
    a = math.radians(yaw)
    R = lambda p: (x + p[0] * math.cos(a) + p[1] * math.sin(a), z - p[0] * math.sin(a) + p[1] * math.cos(a))
    P, w2, d2 = [], w / 2, d / 2
    ring = lambda k: [(-w2 + k, -d2 + k), (w2 - k, -d2 + k), (w2 - k, d2 - k), (-w2 + k, d2 - k)]
    for i, k in ((0, keys[0]), (.16, keys[1]), (.26, keys[2])):
        o, n = ring(i), ring({0: .16, .16: .26, .26: 0}[i]) if i < .2 else None
        P += [([R(o[j]), R(o[(j + 1) % 4]), R(n[(j + 1) % 4]), R(n[j])], k) for j in range(4)] if n else [([R(p) for p in o], k)]
    flat(r, P, y)
    n = max(1, int((w - .7) / .8))
    flat(r, [([R((c_ - .2, 0)), R((c_, -.28)), R((c_ + .2, 0)), R((c_, .28))], keys[1]) for c_ in ((i - (n - 1) / 2) * .8 for i in range(n))], y + .015)


def pelt(r, x, z, L, yaw, key="fur", y=.045, head=True):
    """Hide on the floor, head at the +x end."""
    a = math.radians(yaw)
    R = lambda p, q, h=0: (x + p * L * math.cos(a) + q * L * math.sin(a), y + h, z - p * L * math.sin(a) + q * L * math.cos(a))
    half = [(.36, .1), (.42, .34), (.3, .36), (.2, .2), (-.18, .22), (-.3, .4), (-.42, .34), (-.36, .1)]
    for k, q, h in ((1, "bark_d", 0), (.8, key, .012)):
        pts = [R(p * k, s_ * k, h) for p, s_ in half] + [R(p * k, -s_ * k, h) for p, s_ in half[::-1]]
        n = len(pts)
        skin(r, [([pts[i], pts[i + 1], pts[n - 2 - i], pts[n - 1 - i]], q, (0, 1, 0)) for i in range(len(half) - 1)])
    if head:
        p = R(.46, 0)
        b(r, (.42, .26, .36), (p[0], .14, p[2]), key, bevel=.05, rot_y=yaw)
        p = R(.46 + .28 / L, 0)
        bx(r, (.26, .14, .2), (p[0], .1, p[2]), "fur_l", rot_y=yaw)


def table(r, x, z, w, d, h=.78, yaw=0.0, key="plank", solid=True):
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    b(p, (w, .1, d), (0, h - .05, 0), key, bevel=0)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(p, (.12, h - .06, .12), (e * (w / 2 - .14), (h - .06) / 2, q * (d / 2 - .12)), "log_d")
    if solid:
        col(r, "Table", (w, h, d), (x, h / 2, z), yaw)
    return p


def chair(r, x, z, yaw, key="log_l"):
    """Its back is at -z."""
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    bx(p, (.44, .07, .44), (0, .45, 0), key)
    for e in (-1, 1):
        bx(p, (.06, .43, .34), (e * .17, .215, 0), "log_d")
        bx(p, (.06, .6, .06), (e * .17, .75, -.19), "log_d")
    bx(p, (.44, .22, .05), (0, .9, -.19), key)


def bed(r, x, z, yaw, key="red", w=1.05, L=2.0):
    """Pillow at -z."""
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    for q, h in ((-1, .95), (1, .62)):
        bx(p, (w + .12, h, .1), (0, h / 2, q * L / 2), "log_d")
    bx(p, (w, .3, L - .08), (0, .27, 0), "log")
    bx(p, (w - .06, .16, L - .16), (0, .47, 0), "cream")
    b(p, (w + .02, .14, L * .6), (0, .55, L * .16), key, bevel=0, taper=.96)
    bx(p, (w + .03, .05, .22), (0, .615, -L * .1), "cream")
    b(p, (w - .3, .15, .36), (0, .6, -L / 2 + .32), "snow_l", bevel=0, taper=.8)
    col(r, "Bed", (w + .1, .7, L + .1), (x, .35, z), yaw)


def shelf(r, x, z, w, yaw, seed, h=1.9, rows=3, d=.4, fill="jars", solid=True):
    """Open back at -z of the turned group, front at +z."""
    g, p = random.Random(seed), bev.grp("set", r, (x, 0, z), rot_y=yaw)
    for e in (-1, 1):
        bx(p, (.08, h, d), (e * (w / 2 - .04), h / 2, 0), "log_d")
    bx(p, (w - .1, h - .1, .05), (0, h / 2, -d / 2 + .03), "bark_d")
    for j in range(rows + 1):
        y = .14 + (h - .2) * j / rows
        bx(p, (w - .12, .06, d - .03), (0, y, .01), "plank_d")
        if j == rows:
            break
        a = -w / 2 + .2
        while a < w / 2 - .22:
            if fill == "books":
                q, t = g.uniform(.24, .36), g.uniform(.1, .2)
                bx(p, (t, q, .24), (a, y + .02 + q / 2, .02), g.choice(("red_d", "blue_d", "pine_l", "leather", "gold_d", "cream_d")))
                a += t + g.choice((.02, .02, .3))
            else:
                q = g.uniform(.16, .3)
                k = g.choice(("canvas", "red", "blue_l", "cream_d", "gold", "iron_l"))
                if g.random() < .4:
                    c(p, .1, q, (a, y + .03 + q / 2, .03), k, 6)
                else:
                    bx(p, (.26, q, .24), (a, y + .03 + q / 2, .03), k, rot_y=g.uniform(-12, 12))
                a += g.uniform(.32, .5)
    if solid:
        col(r, "Shelf", (w, h, d + .04), (x, h / 2, z), yaw)
    return p


def stove(r, light, x, z, top=None, pipe=2.7, yaw=0.0):
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    b(p, (.9, .06, .9), (0, .06, 0), "rock_d", bevel=0)
    b(p, (.66, .62, .6), (0, .54, 0), "iron", bevel=.05)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(p, (.08, .2, .08), (e * .25, .16, q * .22), "iron")
    bx(p, (.74, .07, .68), (0, .88, 0), "iron_l")
    q = bev.grp("set", light, (x, 0, z), rot_y=yaw)
    bx(q, (.34, .2, .05), (0, .56, -.31), "glow_amber")
    bx(p, (.05, .22, .03), (0, .56, -.335), "iron")
    _from(c(top or p, .09, pipe - .9, (x if top else 0, (pipe + .9) / 2, z if top else 0), "iron", 6))
    c(p, .13, .18, (.14, 1.0, .06), "red", 6)
    col(r, "Stove", (.8, 1.0, .75), (x, .5, z), yaw)


def firewood(r, x, z, w, h, yaw, seed, d=.6):
    """Stacked split logs, their ends at +-z of the turned group."""
    g, p, S_ = random.Random(seed), bev.grp("set", r, (x, 0, z), rot_y=yaw), []
    q = .15
    for j in range(max(1, int(h / (q * 1.75)))):
        n = int(w / (2 * q)) - j % 2
        for i in range(n):
            cx, cy, a0, e = -w / 2 + q * (1 + j % 2) + 2 * q * i, q * .95 + j * q * 1.72, g.uniform(0, 1), d / 2 * g.uniform(.86, 1)
            ring = [(cx + math.cos(a0 + k * 1.2566) * q * 1.04, cy + math.sin(a0 + k * 1.2566) * q * 1.04) for k in range(5)]
            S_.append(([(a, max(0, y), -e) for a, y in ring], [(a, max(0, y), e) for a, y in ring], g.choice((0, 1)), g.choice((2, 2, 3))))
    _hexas(p, S_, "bark bark_l plank log_l")
    b(p, (w - .1, .16, d + .06), (0, q * 1.95 + (max(1, int(h / (q * 1.75))) - 1) * q * 1.72 + .03, 0), "snow_l snow snow", bevel=0, taper=.86)
    col(r, "Firewood", (w, h, d), (x, h / 2, z), yaw)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | {
    k for k in vars(Side) if not k.startswith("__")}


# ================================================================ the ranger's house

@building("Forest_RangerHouse", (9, 5, 7), 5200)
def ranger_house(r):
    """Elias Kray's house. On the far wall hangs what he has never put down: everybody who went into the forest."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lw, lamp = group(r, "Light_Window"), group(r, "Light_Lamp")
    X, ZF, ZB, S = 3.85, -2.3, 2.95, .46
    y0, y1, x0, x1 = snap("z", 1.0), snap("z", 2.0), snap("x", 1.0), snap("x", 2.0)
    DX, DW = .4, 1.7
    flat(fl, planks(-X, X, ZF + .3, ZB, 3) + planks(DX - DW / 2, DX + DW / 2, ZF - 1.0, ZF + .3, 4, along="z"))
    wins = [(-2.1, 1.3)]
    logs(r, top, "z", ZF, -X, X, 6, 1, S, [(DX - DW / 2, DX + DW / 2, 0, 2.3), (-2.75, -1.45, y0, y1), (2.15, 3.05, y0, y1)], CUT)
    logs(r, top, "z", ZB, -X, X, 6, 2, S, [(-2.75, -1.65, y0, y1)])
    logs(r, top, "x", -X, ZF, ZB, 6, 3, S, [(-.2, 1.0, x0, x1)], CUT)
    logs(r, top, "x", X, ZF, ZB, 6, 4, S, [(-.4, .6, x0, x1)])
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    window(f, lw, -2.1, y0, y1, 1.3, shut="pine_l")
    window(f, lw, 2.6, y0, y1, .9, shut=None)
    window(bk, lw, -2.2, y0, y1, 1.1, snow=False)
    window(lf, lw, .4, x0, x1, 1.2, shut="pine_l")
    window(rt, lw, .1, x0, x1, 1.0, snow=False)
    doorframe(f, DX, DW, 2.3)
    leaf(r, (DX - DW / 2 - .02, 0, ZF - .3), 1.2, 2.2, 118, "pine_l", wind=False)
    wallcol(r, "z", ZF, -X - .25, X + .25, 3, [(DX, DW)])
    wallcol(r, "z", ZB, -X - .25, X + .25, 3)
    for q in (-1, 1):
        wallcol(r, "x", q * X, ZF, ZB, 3, name="Side")
    roof(top, "x", 4.35, 3.1, 2.62, 4.5, 7, at=(0, .32), horns=.34, trim="log_l", bare=((-1, .42),), n=8)
    for q in (-1, 1):
        gable(top, Side(top, "x", q, q * X), 2.75, 2.5, 4.22, 5 + q, a=.32, o=.12, n=10)
    # badge of the forest service on the gable
    g_ = Side(top, "x", -1, -X)
    g_.disc(.32, 3.35, .5, .2, "gold", 6, start=.52)
    g_.disc(.32, 3.35, .41, .215, "pine", 6, start=.52)
    g_.many([([(.32 - .2 * k, 3.13 + h), (.32 + .2 * k, 3.13 + h), (.32, 3.42 + h * 1.2)], "cream") for h, k in ((0, 1.2),)], .23)
    # porch
    b(top, (2.5, .12, 1.25), (DX, 2.62, ZF - .62), "log_d", bevel=0, rot=(-13, 0, 0))
    b(top, (2.6, .24, 1.3), (DX, 2.8, ZF - .64), "snow_d snow snow_l", bevel=.07, rot=(-13, 0, 0))
    for e in (-1, 1):
        bx(r, (.16, 2.4, .16), (DX + e * 1.1, 1.2, ZF - 1.02), "log_l")
        col(r, "Post", (.2, 2.4, .2), (DX + e * 1.1, 1.2, ZF - 1.02))
    icicles(top, [(DX - 1.1 + .3 * i, 2.52, ZF - 1.26) for i in range(8)], 4, (.12, .32))
    lantern(r, lamp, (DX + 1.1, 1.95, ZF - 1.2), 1.0, .3)
    firewood(r, -2.1, ZF - .58, 1.8, .85, 0, 3, .55)
    drift(lf, ZF + .2, ZB + .1, .5, .42, 3)
    drift(f, 1.75, X + .3, .42, .6, 5)
    # skis and snow shoes beside the door
    f.bar(1.62, .0, 1.72, 2.0, .1, "red", .32)
    f.bar(1.86, .0, 1.8, 2.05, .1, "red", .32)
    chimney(top, 2.55, 1.5, .8, .8, 3.3, 4.95, 5)
    point(r, "Smoke", (2.55, 5.2, 1.5))
    # ---- the room: bed and stove, the desk with the radio under the wall of the missing
    rug(r, -.6, .5, 2.6, 1.7, ("pine", "cream_d", "pine_l"))
    bed(r, -3.0, 1.75, 180, "pine_l", w=1.1)
    # his bedroom: a wall one looks over (the camera stands above), solid up to the ceiling like the inner walls of the houses
    for z0, z1 in ((.65, ZB - .25), (ZF + .25, -.75)):
        bx(r, (.12, 1.15, z1 - z0), (-2.1, .575, (z0 + z1) / 2), "plank_d")
        bx(r, (.16, .06, z1 - z0 + .02), (-2.1, 1.18, (z0 + z1) / 2), "log_d")
        col(r, "Inner", (.12, 2.4, z1 - z0), (-2.1, 1.2, (z0 + z1) / 2))
    for z in (.65, -.75):
        bx(r, (.2, 1.3, .14), (-2.1, .65, z), "log_l")
    stove(r, lamp, 3.05, 2.2, pipe=2.72)
    firewood(r, 3.3, 1.0, .9, .5, 90, 8, .4)
    p = table(r, .75, 2.32, 2.2, .75)
    bx(p, (.62, .36, .34), (.6, .96, .1), "canvas_d")
    for i, k in enumerate(("cream", "cream", "red")):
        c(p, .045, .05, (.42 + i * .16, 1.03, -.08), k, 5, "z")
    s(p, (.84, 1.1, .1), (1.0, 2.05, .2), .025, "iron")
    flat(p, [(rect(-.8, -.2, -.28, .1), "cream"), (rect(-.12, .16, -.26, .06), "snow_l")], .79)
    bx(p, (.24, .1, .3), (-.88, .83, .14), "red_d")
    lantern(p, lamp, (-.45, .78, .2), .9)
    chair(r, .5, 1.45, 14)
    wall_ = Side(r, "z", -1, ZB - .24)
    wall_.quad(.75, 1.8, 2.5, 1.2, .05, "plank_d")
    g = random.Random(12)
    spots = [(-.3 + i * .42 + g.uniform(-.05, .05), 1.52 + j * .52 + g.uniform(-.05, .05)) for j in range(2) for i in range(6)]
    wall_.many([([(a - .12, y - .16), (a + .12, y - .16), (a + .12, y + .16), (a - .12, y + .16)], g.choice(("cream", "snow_l", "cream_d"))) for a, y in spots], .065)
    wall_.many([([(a - .07, y - .05), (a + .07, y - .05), (a + .05, y + .1), (a - .05, y + .1)], g.choice(("fur_d", "blue_d", "leather"))) for a, y in spots], .08)
    for i, j in ((0, 7), (7, 2), (2, 9), (9, 4), (4, 11), (7, 9)):
        wall_.bar(spots[i][0], spots[i][1] + .13, spots[j][0], spots[j][1] + .13, .022, "red_l", .1)["held"] = True
    shelf(r, -1.0, 2.5, 1.0, 180, 6, 1.7, 3, .36)
    # casts of tracks on the low bench under the front window
    p = table(r, 2.5, -1.62, 1.5, .55, .5, key="log_l")
    for i in range(3):
        c(p, .15, .06, (-.45 + i * .45, .53, 0), "snow_l", 7)
        c(p, .07, .03, (-.45 + i * .45, .575, .01), "snow_s", 5)
    c(r, .26, .14, (3.57, 1.5, -.95), "canvas_d", 8, "x")
    c(r, .13, .1, (3.5, 1.5, -.95), "red", 8, "x")
    point(r, "Light", (.3, 2.1, .6))


# ================================================================ the hunting lodge

def armchair(r, x, z, yaw, key="leather"):
    """Its back is at -z."""
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    b(p, (1.0, .42, .9), (0, .25, 0), key, bevel=.06)
    b(p, (1.0, 1.05, .26), (0, .62, -.38), key, bevel=.07)
    for e in (-1, 1):
        b(p, (.22, .64, .84), (e * .43, .34, .04), "leather_d", bevel=.05)
    b(p, (.52, .14, .56), (0, .5, .1), "red", bevel=0, taper=.92)
    col(r, "Armchair", (1.0, 1.0, .95), (x, .5, z), yaw)


@building("Forest_Lodge", (18, 10, 11), 12500)
def lodge(r):
    g = random.Random(3)
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    LW = [group(r, f"Light_Window_{i}") for i in range(4)]             # 0: front (-z), 1: side (-x), 2: back (+z), 3: side (+x)
    fire, lamps = group(r, "Light_Fire"), group(r, "Light_Lamps")
    X, ZF, ZB, S, N, H = 7.95, -3.4, 4.6, .5, 7, 3.6
    CX, DW = -2.1, 2.6                                                   # main door
    zy0, zy1, xy0, xy1 = snap("z", 1.0, S), snap("z", 2.5, S), snap("x", 1.25, S), snap("x", 2.25, S)
    PX = 3.3                                                             # wall between the hall and the gun room
    flat(fl, planks(-X, PX, ZF + .3, ZB, 5, ("plank", "log_l", "plank_d", "plank"), .55) + planks(PX, X, ZF + .3, ZB, 6, ("log", "plank_d", "log_d", "log"), .55)
         + planks(CX - 2.9, CX + 2.9, -5.15, ZF - .3, 7, ("plank_d", "log", "plank_d"), .5) + planks(CX - DW / 2, CX + DW / 2, ZF - .3, ZF + .3, 8, along="z")
         + planks(-X - .35, -X, -1.9, 0, 9, along="z") + planks(X, X + .35, -1.7, .1, 9, along="z"))
    front = [(-6.2, 1.7), (2.0, 1.1), (4.7, 1.5), (6.9, 1.1)]
    back = [(-6.6, 1.3), (1.4, 1.3), (5.6, 1.5)]
    logs(r, top, "z", ZF, -X, X, N, 1, S, [(CX - DW / 2, CX + DW / 2, 0, 2.5)] + [(a - w / 2, a + w / 2, zy0, zy1) for a, w in front], CUT + .15, .34)
    logs(r, top, "z", ZB, -X, X, N, 2, S, [(a - w / 2, a + w / 2, zy0, zy1) for a, w in back], None, .34)
    logs(r, top, "x", -X, ZF, ZB, N, 3, S, [(-1.9, 0, 0, 2.25), (1.4, 3.2, xy0, xy1)], CUT + .15, .34)
    logs(r, top, "x", X, ZF, ZB, N, 4, S, [(-1.7, .1, 0, 2.25), (1.7, 3.1, xy0, xy1)], None, .34)
    logs(r, top, "x", PX, ZF + .2, ZB - .2, N, 5, S, [(-1.5, .7, 0, 9)], CUT - .2, 0)
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    for a, w in front:
        window(f, LW[0], a, zy0, zy1, w, "log_l", "red" if a < 0 or a == 4.7 else None, .68, 2, 3)
    for a, w in back:
        window(bk, LW[2], a, zy0, zy1, w, "log_l", None, .68, 2, 3, snow=False)
    window(lf, LW[1], 2.3, xy0, xy1, 1.8, "log_l", "red", .68, 3, 2)
    window(rt, LW[3], 2.4, xy0, xy1, 1.4, "log_l", None, .68, 2, 2, snow=False)
    doorframe(f, CX, DW, 2.5, "log_l", .74, .3)
    doorframe(lf, -.95, 1.9, 2.25, "log_l", .74)
    doorframe(rt, -.8, 1.8, 2.25, "log_l", .74)
    leaf(r, (CX - DW / 2 - .1, 0, ZF - .42), 1.3, 2.4, 172, "red_d", wind=True)
    leaf(r, (CX + DW / 2 + .1, 0, ZF - .42), 1.3, 2.4, 8, "red_d", wind=True)
    leaf(r, (-X - .42, 0, 0.1), 1.3, 2.15, -98, "red_d")
    for d, dr in ((ZF, [(CX, DW)]), (ZB, [])):
        wallcol(r, "z", d, -X - .25, X + .25, H, dr)
    wallcol(r, "x", -X, ZF, ZB, H, [(-.95, 1.9)], name="Side")
    wallcol(r, "x", X, ZF, ZB, H, [(-.8, 1.8)], name="Side")
    wallcol(r, "x", PX, ZF, ZB, H, [(-.4, 2.2)], .5, "Partition")
    for z in (-1.5, .7):
        c(r, .24, 3.4 if z > 0 else CUT, (PX, (3.4 if z > 0 else CUT) / 2, z), "log_l", 8)

    # ================ the great roof
    C0 = (ZF + ZB) / 2
    base = roof(top, "x", 8.6, 4.85, 2.85, 8.1, 21, at=(0, C0), th=.42, n=16, bare=((-1, .55), (1, .2)), shingle=("log", "leather", "red_d", "log_d"), horns=.75, trim="log_l", board=.4)
    for q in (-1, 1):
        gb = Side(top, "x", q, q * X)
        gable(top, gb, 4.3, 3.2, 7.75, 8 + q, a=C0, o=.16, n=12)
        if q > 0:
            continue
        # carved truss on the gable that looks to the camera, its window and the antlers
        gb.box(C0, 3.42, 8.2, .3, .2, "log_l", .28)
        gb.box(C0, 5.5, 3.9, .24, .2, "log_l", .28)
        for e in (-1, 1):
            gb.bar(C0 + e * 2.9, 3.5, C0 + e * 1.5, 5.45, .18, "log_l", .27)
            gb.many([([(C0 + e * (.5 + i * .62), 5.36), (C0 + e * (.78 + i * .62), 5.36), (C0 + e * (.64 + i * .62), 5.08)], "gold") for i in range(3)], .39)
            gb.many([([(C0 + e * (.4 + i * .8), 3.3), (C0 + e * (.8 + i * .8), 3.3), (C0 + e * (.6 + i * .8), 2.98)], "gold") for i in range(5)], .39)
        gb.box(C0, 4.42, 1.7, 1.5, .1, "log_l", .2)
        gb.box(C0, 4.42, 1.44, 1.24, .1, "glow_amber", .24)
        gb.box(C0, 4.42, .1, 1.3, .1, "log_l", .28)
        gb.box(C0, 4.42, 1.5, .1, .1, "log_l", .3)
        antlers(top, (-X - .24, 5.95, C0), .95, "x", -1)
    # ---- the porch with its own gable
    PZ, RW, E2, R2 = -4.35, 3.25, 3.05, 6.5
    roof(top, "z", 2.75, RW, E2, R2, 33, at=(CX, -2.55), th=.4, n=6, horns=0, trim="log_l", board=.4, ice=(-1, 1), rake=(-1,), bare=((-1, .3), (1, .4)), shingle=("log", "leather", "red_d", "log_d"))
    antlers(top, (CX, 6.95, -5.0), 1.55)
    pg = Side(top, "z", -1, PZ)
    gable(top, pg, 2.75, 3.3, 6.15, 4, a=CX, o=0, n=8, keys=("red_d", "red", "red_d"))
    pg.box(CX, 3.28, 6.0, .4, .4, "log_l", .02)
    pg.many([([(CX - 2.55 + i * .51 - .2, 3.1), (CX - 2.55 + i * .51 + .2, 3.1), (CX - 2.55 + i * .51, 2.72)], "gold" if i % 2 else "log_l") for i in range(11)], .24)
    pg.disc(CX, 4.55, .72, .05, "log_l", 12)
    pg.disc(CX, 4.55, .58, .07, "glow_amber", 12)
    for i in range(3):
        a = math.pi * i / 3
        pg.bar(CX - math.cos(a) * .6, 4.55 - math.sin(a) * .6, CX + math.cos(a) * .6, 4.55 + math.sin(a) * .6, .07, "log_l", .1 + i * .012)
    antlers(top, (CX, 3.55, PZ - .3), 1.55)
    for e in (-1, 1):
        for z in (-4.85, ZF - .42):
            if z < -4:
                c(r, .23, 3.1, (CX + e * 2.72, 1.55, z), "log log_l log", 8, tone=lambda q: q.index % 2, caps=False)
                c(r, .3, .3, (CX + e * 2.72, .15, z), "rock", 8)
                for y in (.8, 2.5):
                    c(r, .27, .1, (CX + e * 2.72, y, z), "gold_d", 8)
                col(r, "Post", (.5, 3.2, .5), (CX + e * 2.72, 1.6, z))
                s(top, (CX + e * 2.6, 2.3, z), (CX + e * 1.7, 3.15, z), .17, "log_l")
        s(top, (CX + e * 2.72, 3.22, -5.1), (CX + e * 2.72, 3.22, ZF), .3, "log_l", .3)
        # railing beside the steps
        z0, x_ = -4.85, CX + e * 2.72
        s(r, (x_, .95, z0), (x_, .95, ZF - .3), .13, "log_l")
        s(r, (x_, .35, z0), (x_, .35, ZF - .3), .1, "log_l")
        s(r, (x_, .35, z0 + .1), (x_, .95, ZF - .4), .09, "log_l")
        s(r, (x_ + .03, .95, z0 + .1), (x_ + .03, .35, ZF - .4), .085, "log_l")
        col(r, "Railing", (.2, 1.0, 1.3), (x_, .5, -4.2))
        lantern(r, lamps, (CX + e * 1.72, 1.95, ZF - .5), 1.25, .3)
        s(r, (CX + e * 1.72, 2.25, ZF - .2), (CX + e * 1.72, 2.25, ZF - .55), .06, "iron")
    # ---- two dormers
    for i, x in enumerate((3.35, 6.1)):
        z = -3.3
        bx(top, (1.4, 1.7, 1.8), (x, 4.7, z + .9), "log")
        roof(top, "z", 1.4, 1.05, 5.05, 6.05, 40 + i, at=(x, z + 1.05), th=.3, n=3, trim="log_l", board=.22, ice=(), rake=(-1,))
        dm = Side(top, "z", -1, z)
        gable(top, dm, .85, 5.0, 5.85, 3, a=x, o=.012, n=4)
        dm.box(x, 4.66, 1.05, .95, .1, "log_l", .02)
        dm.box(x, 4.66, .82, .74, .1, "glow_amber", .05)
        dm.box(x, 4.66, .08, .8, .1, "log_l", .09)
        dm.box(x, 4.2, 1.2, .14, .26, "snow_l", .1, taper=.85)
    # ---- chimneys
    chimney(top, CX, 3.75, 1.7, 1.2, 4.2, 9.75, 7)
    chimney(top, 6.2, 2.4, .85, .85, 5.6, 9.0, 8)
    point(r, "Smoke", (CX, 10.0, 3.75))
    # ---- snow and wood against the walls
    drift(lf, .2, ZB + .3, .6, .55, 3, .25)
    drift(lf, ZF - .2, -2.1, .55, .5, 4, .25)
    drift(f, 1.1, 5.3, .5, .9, 5, .25)
    drift(f, -X - .3, -5.2, .55, .9, 6, .25)
    firewood(r, 6.7, ZF - .72, 2.3, 1.0, 0, 4, .7)

    # ================ the hall
    # fireplace opposite the door
    FZ = ZB - .25
    b(r, (3.3, 1.3, .9), (CX, .65, FZ - .42), "rock", bevel=0)
    bx(r, (1.7, .96, .06), (CX, .6, FZ - .885), "bark_d")
    b(r, (3.7, .2, 1.15), (CX, 1.36, FZ - .5), "log_l", bevel=.04)
    b(r, (2.4, 2.1, .75), (CX, 2.45, FZ - .36), "rock", bevel=.04, taper=.86)
    b(r, (3.3, .14, .7), (CX, .08, FZ - 1.1), "rock_d", bevel=0)
    hs = Side(r, "z", -1, FZ - .87)
    for e in (-1, 1):
        stones(hs, CX + e * 1.24 - .4, CX + e * 1.24 + .4, .14, 1.25, 8 + e, 7)
    stones(Side(r, "z", -1, FZ - .735), CX - .95, CX + .95, 1.5, 2.6, 5, 7, t=.045)
    for e in (-1, 1):
        s(r, (CX - e * .55, .26, FZ - .98), (CX + e * .5, .34, FZ - 1.12), .2, "bark")
    for i, (x, h, w) in enumerate(((-.42, .45, .34), (-.1, .72, .42), (.22, .55, .36), (.48, .34, .26))):
        c(fire, w * .5, h, (CX + x, .3 + h / 2, FZ - .99 - .03 * (i % 2)), "glow_amber", 5, r2=.02)
    deer_head(r, (CX, 2.45, FZ - .73), 1.15)
    for x, k, h in ((-1.4, "gold", .3), (-1.05, "cream", .2), (1.1, "red", .26), (1.45, "gold", .22)):
        c(r, .08, h, (CX + x, 1.46 + h / 2, FZ - .55), k, 6)
    col(r, "Fireplace", (3.4, 3.4, 1.2), (CX, 1.7, FZ - .5))
    point(r, "FirePoint", (CX, 1.2, FZ - 1.7))
    # seats around the bear hide
    pelt(r, CX, 1.35, 2.3, 180 + 24, "leather")
    armchair(r, CX - 1.95, 1.75, 62)
    armchair(r, CX + 1.95, 1.75, -62)
    # long table for a hunt that never came back
    T_ = table(r, -6.1, 1.75, 1.15, 3.6, .8, key="plank")
    for i in range(4):
        z = -1.35 + i * .9
        for e in (-1, 1):
            c(T_, .15, .03, (e * .32, .82, z), "cream", 7)
        if i % 2 == 0:
            c(T_, .06, .3, (.05, .95, z + .35), "pine_l", 6, r2=.03)
    b(T_, (.6, .08, .4), (0, .84, 0), "log_d", bevel=0)
    b(T_, (.42, .2, .26), (0, .96, 0), "leather", bevel=.05)
    for e in (-1, 1):
        b(r, (.34, .1, 3.4), (-6.1 + e * .95, .45, 1.75), "log_l", bevel=0)
        for z in (.35, 3.15):
            bx(r, (.26, .42, .12), (-6.1 + e * .95, .21, z), "log_d")
    col(r, "Benches", (2.3, .5, 3.5), (-6.1, .25, 1.75))
    for z in (.35, 2.05):
        lantern(T_, lamps, (.05, .8, z - 1.2), .85)
    # bookcase, trophies on the far wall
    shelf(r, .12, ZB - .47, 1.0, 180, 6, 2.3, 4, .42, "books")
    shelf(r, 2.55, ZB - .47, 1.0, 180, 9, 2.3, 4, .42, "books")
    deer_head(r, (-4.75, 2.45, ZB - .26), .85)
    antlers(r, (-7.4, 2.2, ZB - .26), .5)
    antlers(r, (-5.65, 2.75, ZB - .26), .5)
    # chest and coat hooks left of the door are hidden behind the wall for the camera: only a stand with coats further in
    c(r, .06, 1.9, (.9, .95, -2.6), "log_d", 6)
    c(r, .26, .06, (.9, .05, -2.6), "log_d", 6)
    for a, k in ((20, "red"), (150, "fur"), (270, "pine_l")):
        w = math.radians(a)
        b(r, (.34, .95, .22), (.9 + math.cos(w) * .13, 1.2, -2.6 + math.sin(w) * .13), k, bevel=0, rot_y=-a + 90, taper=.6)
    col(r, "Coats", (.6, 1.9, .6), (.9, .95, -2.6))
    rug(r, CX, -1.6, 2.2, 2.2, ("red_d", "gold", "red"))
    # chandelier of antlers
    c(top, .05, 2.4, (CX, 5.2, .6), "iron", 5)
    hoop(top, 1.0, .07, (CX, 4.0, .6), "bone", 10, 4)
    for i in range(5):
        a = 2 * math.pi * i / 5
        p = (CX + math.cos(a) * 1.0, 4.0, .6 + math.sin(a) * 1.0)
        s(top, (CX, 4.05, .6), p, .07, "bone")
        s(top, p, (p[0] + math.cos(a) * .35, 4.4, p[2] + math.sin(a) * .35), .06, "bone")
        c(top, .07, .2, (p[0], 4.12, p[2]), "glow_amber", 5)
    point(r, "Light", (CX, 3.0, .4))

    # ================ the gun room
    gw = Side(r, "z", -1, ZB - .26)
    # rifles in their rack beside the back window
    rx = 4.15
    gw.box(rx, 1.35, 1.1, 1.9, .08, "log_d", .05)
    for y in (.95, 1.85):
        gw.box(rx, y, 1.16, .1, .24, "plank", .12)
    for i in range(4):
        a = rx - .39 + i * .26
        gw.bar(a, .72, a, 1.2, .13, "log_l", .2)
        gw.bar(a, 1.2, a, 2.15, .055, "iron", .2)
    # gun safe: the lodge pays
    b(r, (1.0, 1.7, .75), (7.05, .85, ZB - .68), "pine", bevel=.05)
    sf = Side(r, "z", -1, ZB - 1.055)
    sf.quad(7.05, .86, .8, 1.46, .02, "pine_l")
    c(r, .16, .1, (7.05, 1.0, ZB - 1.1), "gold", 8, "z")
    sf.box(7.3, .7, .07, .34, .1, "gold", .05)
    col(r, "Safe", (1.0, 1.7, .8), (7.05, .85, ZB - .68))
    # bench with traps
    p = table(r, 5.6, 3.95, 1.5, .75, .9, key="plank_d")
    hoop(p, .24, .035, (-.35, .925, 0), "iron_l", 8, 4)
    for i in range(3):
        c(p, .05, .2, (.2 + i * .16, 1.0, .1), "gold", 6)
    bx(p, (.34, .14, .22), (.4, .97, -.2), "red_d", rot_y=14)
    lantern(p, lamps, (.02, .9, .2), .9)
    # the hounds sleep here
    for x, z, yw in ((4.35, 1.55, 0), (6.9, 1.7, 30)):
        c(r, .62, .22, (x, .11, z), "log_l", 10, r2=.68)
        c(r, .52, .06, (x, .22, z), "red_d", 10)
        s(r, (x - .22, .29, z), (x + .2, .29, z + .1), .09, "bone")
        col(r, "Basket", (1.1, .3, 1.1), (x, .15, z))
    # stretched hides on the far side wall
    sw = Side(r, "x", -1, X - .26)
    for z, k in ((-2.45, "fur_l"), (3.95 - 2.95, "leather")):
        q = .9
        sw.many([([(z - .62 * q, 2.3), (z - .3 * q, 2.1), (z + .3 * q, 2.1), (z + .62 * q, 2.3), (z + .42 * q, 1.75), (z + .5 * q, 1.0), (z + .16 * q, .8), (z - .16 * q, .8), (z - .5 * q, 1.0),
                   (z - .42 * q, 1.75)], k)], .06)
        sw.box(z, 2.34, 1.4, .08, .08, "log_l", .1)
    bed(r, 6.6, -2.35, -90, "red", 1.05)
    pelt(r, 5.4, -.6, 1.7, 40, "leather")
    point(r, "Light", (5.6, 2.6, 1.2))


# ================================================================ the sawmill

def blade(p, R, th, key="iron_l", teeth=20):
    """Circular saw in the xy plane of the group."""
    v = [(math.cos(2 * math.pi * i / (2 * teeth)) * (R if i % 2 == 0 else R * .9), math.sin(2 * math.pi * i / (2 * teeth)) * (R if i % 2 == 0 else R * .9)) for i in range(2 * teeth)]
    return _hexas(p, [([(x, y, -th / 2) for x, y in v], [(x, y, th / 2) for x, y in v], 0, 0)], key)


@building("Forest_Sawmill", (22, 8, 12), 9000, spins=(("Anim_Saw", "z"),))
def sawmill(r):
    g = random.Random(17)
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lamp = group(r, "Light_Lamps")
    X0, X1, Z, H = -8.6, 10.2, 5.0, 3.9
    GW = 4.2                                                             # gates in the middle of both long sides
    flat(fl, planks(X0, -2.1, -Z + .1, Z - .1, 4, ("plank_d", "log", "plank_d", "bark_l"), .62) + planks(2.1, X1, -Z + .1, Z - .1, 5, ("plank_d", "log", "plank_d", "bark_l"), .62)
         + planks(-2.1, 2.1, -5.7, 5.7, 6, ("rock_d", "rock", "rock_d"), .95))
    K = "log bark_l log_d plank_d"
    wy0, wy1 = 1.45, 2.75
    wf, wb = [(-6.9, 1.8), (-4.3, 1.8), (4.4, 1.8), (8.2, 1.8)], [(-6.9, 1.8), (-4.3, 1.8), (4.6, 1.8), (8.2, 1.8)]
    f, bk, lf, rt = Side(r, "z", -1, -Z), Side(r, "z", 1, Z), Side(r, "x", -1, X0), Side(r, "x", 1, X1)
    for sd, d, ws, ct in ((f, -Z, wf, wy0), (bk, Z, wb, None)):
        boards(r, top, "z", d, X0, X1, H, 5 + int(d), K, [(-GW / 2, GW / 2, 0, 9)] + [(a - w / 2, a + w / 2, wy0, wy1) for a, w in ws], ct, .55)
        for a, w in ws:
            window(sd, lamp if a in (-4.3, 4.4) and d < 0 else r, a, wy0, wy1, w, "cream_d", None, .3, 3, 2, snow=d < 0, pane="glow_amber" if a in (-4.3, 4.4) and d < 0 else "deep")
        for e in (-1, 1):
            bx(r, (.4, H + .1, .5), (e * (GW / 2 + .2), H / 2 + .05, d), "red")
        wallcol(r, "z", d, X0 - .2, X1 + .2, 4, [(0, GW)], .5)
    boards(r, top, "x", X0, -Z, Z, H, 11, K, [(-3.5, -1.7, wy0, wy1), (1.7, 3.5, wy0, wy1)], wy0, .55)
    boards(r, top, "x", X1, -Z, Z, H, 12, K, [(-3.5, -1.7, wy0, wy1), (1.7, 3.5, wy0, wy1)], None, .55)
    for sd, ns in ((lf, True), (rt, False)):
        for z in (-2.6, 2.6):
            window(sd, lamp if ns else r, z, wy0, wy1, 1.8, "cream_d", None, .3, 3, 2, snow=ns, pane="glow_amber" if ns else "deep")
    wallcol(r, "x", X0, -Z, Z, 4, name="Side")
    wallcol(r, "x", X1, -Z, Z, 4, name="Side")
    for x in (X0, X1):                                                    # corner posts
        for z in (-Z, Z):
            bx(r, (.42, H, .42), (x, H / 2, z), "red_d")
    # sliding gates, open
    for sd, q in ((f, -1), (bk, 1)):
        for e in (-1, 1):
            sd.box(e * 3.35, 1.65, 1.9, 3.2, .12, "red", .3)
            for y in (.25, 3.1):
                sd.box(e * 3.35, y, 1.94, .2, .08, "cream", .38)
            sd.bar(e * 3.35 - .85, .35, e * 3.35 + .85, 3.0, .18, "cream", .37, .07)
        sd.box(0, 3.5, 9.0, .16, .22, "iron", .26)
    # posts and trusses
    for x in (-5.6, -2.5, 2.5, 7.4):
        for z in (-2.7, 2.7):
            if x == 7.4 and z < 0 or x == 2.5 and z < 0:
                continue                                                 # stands free of the carriage
            bx(r, (.3, H, .3), (x, H / 2, z), "log_l")
            bx(r, (.46, .3, .46), (x, .15, z), "rock_d")
            col(r, "Post", (.4, 4, .4), (x, 2, z))
        bx(top, (.26, .3, 9.8), (x, 4.0, 0), "log_l")
    # ================ roof with a raised lantern and the saw blade everybody steers by
    CXR = (X0 + X1) / 2
    roof(top, "x", 9.85, 5.75, 3.75, 6.2, 51, at=(CXR + .1, 0), th=.36, n=16, bare=((-1, .5), (1, .2)), trim="cream_d", shingle=("rock_d", "iron", "rock_d", "leather"))
    for q, x in ((-1, X0), (1, X1)):
        gable(top, Side(top, "x", q, x), 5.0, 3.85, 5.95, 6 + q, o=.12, n=14, keys=("log", "log_d", "bark_l"))
    bx(top, (8.4, 1.3, 1.9), (CXR - 1.2, 6.5, 0), "red_d")
    ln = Side(top, "z", -1, -.95)
    ln.many([([(CXR - 1.2 - 3.9 + i * 1.32, 6.72), (CXR - 1.2 - 3.9 + i * 1.32 + 1.1, 6.72), (CXR - 1.2 - 3.9 + i * 1.32 + 1.1, 7.04), (CXR - 1.2 - 3.9 + i * 1.32, 7.04)],
              "glow_amber" if i in (1, 4) else "deep") for i in range(6)], .03)
    roof(top, "x", 4.55, 1.45, 7.0, 7.55, 52, at=(CXR - 1.2, 0), th=.28, n=5, trim="cream_d", board=.2)
    sg_ = bev.grp("set", top, (X0 - .95, 5.3, 0), rot_y=90)
    blade(sg_, 1.5, .1, "rock_l", 16)
    gs = Side(top, "x", -1, X0 - 1.0)
    gs.disc(0, 5.3, .95, .02, "red", 14)
    gs.disc(0, 5.3, .38, .04, "cream", 10)
    gs.box(0, 5.3, .5, .5, 1.1, "iron", -.53)
    # name over the gate
    board = bev.grp("set", top, (0, 4.35, -5.62), rot=(34, 0, 0))              # leans back, so it can be read from above
    sb = Side(board, "z", -1, 0)
    sb.box(0, 0, 6.6, .95, .14, "cream_d", .06)
    sb.box(0, 0, 6.3, .7, .1, "red_d", .1)
    sb.text("BLACKPINE", 0, -.27, .34, "cream", .165, .26, 1.8)
    sb.box(0, .53, 6.7, .16, .34, "snow_l", .02, taper=.92)
    for e in (-1, 1):
        s(top, (e * 2.7, 4.2, -5.6), (e * 2.7, 4.3, -4.6), .12, "log_l")
        s(top, (e * 3.55, 4.05, -4.95), (e * 3.55, 5.05, -5.85), .05, "iron")          # beside the letters as the camera sees them
        c(top, .3, .18, (e * 3.55, 5.0, -5.85), "iron", 8, r2=.1)
        c(top, .13, .1, (e * 3.55, 4.88, -5.85), "glow_amber", 6)
    # ================ dust cyclone at the corner next to the camera
    cx, cz = -10.05, -3.1
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (cx + e * .62, 0, cz + q * .62), (cx + e * .5, 3.4, cz + q * .5), .13, "iron")
        s(r, (cx - .58, 1.3, cz + e * .58), (cx + .56, 2.6, cz + e * .54), .07, "iron")
        s(r, (cx + e * .58, 1.3, cz + .58), (cx + e * .54, 2.6, cz - .56), .07, "iron")
    c(r, .16, 1.9, (cx, 2.75, cz), "iron_l", 10, r2=.86, caps=False)
    c(r, .86, 1.5, (cx, 4.4, cz), "iron_l rock iron_l", 10, tone=lambda q: q.index % 2, caps=False)
    for y in (3.75, 5.05):
        c(r, .9, .12, (cx, y, cz), "red", 10)
    c(r, .95, .5, (cx, 5.36, cz), "snow_l", 10, r2=.2)
    c(r, .2, .55, (cx, 5.8, cz), "iron", 6)
    c(r, .3, .16, (cx, 6.1, cz), "snow_l", 6, r2=.12)
    tube(top, [(cx + .6, 4.7, cz), (cx + 1.6, 4.7, cz), (cx + 2.9, 4.4, cz + .3)], .26, "iron", 6)
    heap(r, .75, .95, "gold gold_l plank", 6, 8, 3, at=(cx, 0, cz))
    col(r, "Cyclone", (1.5, 5, 1.5), (cx, 2.5, cz))
    drift(lf, -1.9, Z + .2, .6, .9, 3, .12)
    drift(f, X0 + .2, -4.4, .5, .6, 4, .12)
    drift(f, 4.5, X1 + .2, .55, .6, 5, .12)
    # ================ the great saw: rails, carriage and log on the +x side
    SZ = -.9
    for z in (SZ - .45, SZ + .75):
        bx(r, (7.4, .12, .12), (6.1, .1, z), "iron_l")
    for i in (0, 2, 3, 4, 5, 6):                                          # the blade runs where the second one would be
        bx(r, (.18, .06, 1.7), (2.9 + i * 1.08, .05, SZ + .15), "log_d")
    b(r, (3.6, .3, 1.1), (7.6, .4, SZ + .15), "red", bevel=.04)
    for x in (6.3, 8.9):
        for z in (SZ - .45, SZ + .75):
            c(r, .19, .14, (x, .27, z), "iron", 8, "z")
        bx(r, (.16, .9, .3), (x + .1, .95, SZ + .72), "iron_l")
    c(r, .5, 4.6, (7.0, 1.02, SZ + .05), "bark bark_l bark", 9, "x", tone=lambda q: q.index % 2, caps=False)
    for q in (-1, 1):
        sd = Side(r, "x", q, 7.0 + q * 2.3)
        sd.disc(SZ + .05, 1.02, .5, .0, "log_l", 9)
        sd.disc(SZ + .05, 1.02, .34, .012, "plank", 9)
        sd.disc(SZ + .05, 1.02, .14, .024, "log", 7)
    p = pivot(r, "Anim_Saw", (3.65, 1.05, SZ + .05))
    blade(p, 1.02, .05, "iron_l", 22)
    axle(c(p, .62, .062, (0, 0, 0), "red", 12, "z"))
    axle(c(p, .13, .5, (0, 0, .1), "iron", 6, "z"))
    axle(b(r, (.7, 1.25, .5), (3.65, .625, SZ + .55), "pine", bevel=.04))
    axle(b(r, (.95, .9, .8), (3.65, .45, SZ + 1.15), "pine_d", bevel=.04))
    axle(c(r, .3, .2, (3.65, 1.05, SZ + 1.05), "gold", 10, "z"))
    axle(bx(r, (.3, .7, .3), (4.5, .35, SZ + 1.25), "pine_l"))
    axle(c(r, .07, .06, (4.5, .73, SZ + 1.25), "glow_red", 6))
    heap(r, 1.0, .5, "gold gold_l plank", 9, 9, 3, at=(2.95, 0, SZ - 1.2), rough=.2)
    col(r, "Saw", (6.6, 1.5, 1.4), (6.3, .75, SZ + .1))
    col(r, "Motor", (1.2, 1.3, .9), (3.75, .65, SZ + 1.2))
    # sawn boards, stacked with spacers
    for x, z, n, yw in ((8.0, 3.7, 5, 0), (4.4, 3.8, 3, 0)):
        for j in range(n):
            for i in range(4):
                bx(r, (2.9 if x > 5 else 2.4, .1, .3), (x + g.uniform(-.1, .1), .16 + j * .2, z - .52 + i * .35), g.choice(("plank", "log_l", "gold", "plank")))
            for e in (-1, 1):
                bx(r, (.1, .1, 1.45), (x + e * .9, .06 + j * .2, z), "log_d")
        col(r, "Boards", (3.0 if x > 5 else 2.5, n * .2 + .1, 1.5), (x, n * .1 + .05, z))
    # ================ the other half: workshop
    p = table(r, -6.6, 4.35, 3.4, .85, .92, key="plank_d")
    bx(p, (.3, .3, .3), (-1.2, 1.06, -.1), "pine_l")
    bx(p, (.12, .16, .6), (-1.2, 1.27, -.1), "iron_l")
    s(p, (-.4, .98, -.2), (.7, .98, .15), .1, "red", .1)
    c(p, .12, .3, (1.2, 1.07, .1), "gold", 6)
    lantern(p, lamp, (.8, .92, .2), 1.0)
    tl = Side(r, "z", -1, Z - .12)
    q = bev.grp("set", r, (-5.6, 3.25, Z - .1))
    blade(q, .42, .04, "iron_l", 12)
    tl.disc(-5.6, 3.25, .14, .09, "red", 8)
    for i, a in enumerate((-8.0, -7.6, -3.1)):
        tl.bar(a, 1.3, a, 2.5, .07, "log_l", .0)
        tl.quad(a + .1, 2.45, .34, .22, .125, "iron_l")
    # logs waiting on a rack
    for i, (dx, y) in enumerate(((-.62, .42), (0, .42), (.62, .42), (-.3, .95), (.32, .95))):
        x = -7.35 + dx
        c(r, .31, 3.6, (x, y, -2.3), "bark bark_l bark", 8, "z", tone=lambda q: q.index % 2, caps=False)
        for e in (-1, 1):
            Side(r, "z", e, -2.3 + e * 1.8).disc(x, y, .31, 0, "log_l" if (i + e) % 2 else "plank", 8, start=.39)
    for z in (-3.4, -1.2):
        bx(r, (2.2, .14, .16), (-7.33, .07, z), "log_d")
        for e in (-1, 1):
            s(r, (-7.35 + e * 1.08, 0, z), (-7.35 + e * 1.12, 1.3, z), .1, "red")
    col(r, "Logs", (2.2, 1.3, 3.7), (-7.35, .65, -2.3))
    heap(r, 1.35, .85, "gold gold_l plank gold", 12, 11, 4, at=(-3.75, 0, 3.3), rough=.18)
    s(r, (-3.3, .5, 2.9), (-2.75, 1.5, 2.2), .06, "log_l")
    col(r, "Sawdust", (1.7, .7, 1.7), (-3.75, .35, 3.3))
    for x in (-5.4, 5.2):
        c(top, .34, .22, (x, 3.68, -.4), "red", 8, r2=.1)
        s(top, (x, 3.75, -.4), (x, 5.8, -.4), .05, "iron")
        c(top, .15, .1, (x, 3.54, -.4), "glow_amber", 6)
        point(r, "Light", (x, 3.2, -.4))


# ================================================================ the gondola

@building("Forest_GondolaStation", (14, 8, 12), 8000, spins=(("Anim_Wheel", "y"),))
def gondola_station(r):
    """Valley station. The cabin stands at local (4, 0, 0), the cable leaves to +x."""
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lw, lamp = group(r, "Light_Window"), group(r, "Light_Lamps")
    X0, X1, Z, H = -6.1, 6.3, 5.1, 3.88
    ROPE = 4.4
    # floor: stone, the berth of the cabin framed in warning red
    P = []
    g = random.Random(4)
    for i in range(12):
        for j in range(9):
            x0, x1_, z0, z1 = X0 + i * 12.4 / 12, X0 + (i + 1) * 12.4 / 12, -4.95 + j * 1.1, -4.95 + (j + 1) * 1.1
            inside = x0 > 1.0 and 2 < j < 6
            P.append((rect(x0, x1_, z0, z1), ("iron" if (i + j) % 2 else "bark_d") if inside else g.choice(("rock", "rock_l", "rock", "rock_d"))))
    P += [(rect(-3.4, -.4, -5.4, -4.95), "rock_d"), (rect(-3.4 + 2.95, -.4, -5.4, -4.95), "rock_d")][:1]
    flat(fl, P)
    zl = 1.65 + .1
    flat(r, [(rect(1.1 + i * .65, 1.1 + (i + 1) * .65, q * zl - .1, q * zl + .1), "red" if i % 2 else "cream") for i in range(8) for q in (-1, 1)], .04)
    f, bk, lf = Side(r, "z", -1, -Z), Side(r, "z", 1, Z), Side(r, "x", -1, X0)
    DX, DW = -1.9, 3.0
    wf, wb = [(-4.8, .9), (1.35, 1.5), (4.45, 1.5)], [(-4.4, 1.9), (-1.2, 1.9), (2.0, 1.9), (4.9, 1.6)]
    wl = [(-3.0, 1.7), (3.0, 1.7)]
    y0, y1 = 1.45, 2.85
    SK = "cream cream_d"

    def plaster(sd, ax, d, a0, a1, wins, doors, cut):
        """Stone foot, plaster with timber framing."""
        holes = [(a - w / 2, a + w / 2) for a, w in wins]
        dh = [(a - w / 2, a + w / 2) for a, w in doors]
        for e0, e1 in _gaps(a0, a1, dh):
            sd.box((e0 + e1) / 2, .45, e1 - e0, .9, .5, "rock")
            stones(sd, e0 + .1, e1 - .1, .1, .86, int(e0 * 7) + 90, int((e1 - e0) * 2.2), .27)
            sd.box((e0 + e1) / 2, .93, e1 - e0 + .02, .12, .56, "log_d")
        for e0, e1 in _gaps(a0, a1, dh):
            sd.box((e0 + e1) / 2, (.9 + y0) / 2, e1 - e0, y0 - .9, .34, "cream")
        up = sd if cut is None else sd.on(top)
        for e0, e1 in _gaps(a0, a1, dh + holes):
            up.box((e0 + e1) / 2, (y0 + H) / 2, e1 - e0, H - y0, .34, "cream")
        for e0, e1 in [(a - w / 2, a + w / 2) for a, w in wins]:
            up.box((e0 + e1) / 2, (y1 + H) / 2, e1 - e0, H - y1, .34, "cream")
        for a, w in doors:
            up.box(a, (3.0 + H) / 2, w, H - 3.0, .34, "cream")
        up.box((a0 + a1) / 2, H - .12, a1 - a0 + .3, .26, .5, "log_d")
        for a, w in wins:
            window(sd, lw, a, y0, y1, w, "log_d", "red" if cut else None, .46, 3 if w > 1.6 else 2, 2, snow=cut is not None)

    plaster(f, "z", -Z, X0, X1, wf, [(DX, DW)], y0)
    plaster(bk, "z", Z, X0, X1, wb, [], None)
    plaster(lf, "x", X0, -Z, Z, wl, [], y0)
    doorframe(f, DX, DW, 2.9, "log_d", .6, .28)
    wallcol(r, "z", -Z, X0 - .2, X1 + .2, 4.2, [(DX, DW)])
    wallcol(r, "z", Z, X0 - .2, X1 + .2, 4.2)
    wallcol(r, "x", X0, -Z, Z, 4.2, name="Side")
    for x in (X0, X1):
        for z in (-Z, Z):
            bx(r, (.54, H, .54), (x, H / 2, z), "log_d")
    # mouth on the +x side: two gate posts and the portal beam
    for z in (-2.45, 5.1 - .1 - .0):
        if z < 0:
            c(r, .22, H, (X1 - .1, H / 2, z), "log_l", 8)
            col(r, "Post", (.45, 4, .45), (X1 - .1, 2, z))
    bx(top, (.4, .4, 6.2), (X1 - .02, 4.74, 0), "log_l")
    # ================ roof
    roof(top, "x", 6.7, 5.65, 4.0, 6.6, 61, at=(.1, 0), th=.38, n=12, bare=((-1, .45), (1, .15)), shingle=("rock_d", "iron", "rock_d"), horns=0, trim="red", board=.4)
    gb = Side(top, "x", -1, X0)
    gable(top, gb, 5.0, 3.86, 6.3, 6, o=.2, n=12)
    gable(top, Side(top, "x", 1, X1), 3.2, 4.95, 6.2, 6, o=.02, n=8)
    # the sign of the line: a red cabin on its rope, in a white disc as wide as the gable is high
    c(top, 1.52, .5, (X0 - .6, 4.95, 0), "red", 16, "x")
    gs = Side(top, "x", -1, X0 - .85)
    gs.disc(0, 4.95, 1.24, .02, "snow_l", 16)
    gs.many([([(-1.12, 5.28), (-1.12, 5.36), (1.12, 5.84), (1.12, 5.76)], "iron")], .035)
    gs.many([([(-.04, 5.05), (.04, 5.05), (.04, 5.6), (-.04, 5.6)], "iron"), ([(-.55, 4.95), (.55, 4.95), (.42, 5.18), (-.42, 5.18)], "red_d"),
             ([(-.6, 4.92), (-.5, 4.2), (.5, 4.2), (.6, 4.92)], "red")], .05)
    gs.many([([(-.48, 4.86), (-.44, 4.56), (-.06, 4.56), (-.06, 4.86)], "glow_amber"), ([(.48, 4.86), (.44, 4.56), (.06, 4.56), (.06, 4.86)], "glow_amber")], .065)
    # wheel house on the ridge with the return sheaves
    b(top, (3.2, 1.2, 2.6), (-1.6, 6.9, 0), "red", bevel=0)
    wh = Side(top, "z", -1, -1.3)
    wh.many([([(-2.95 + i * .95, 6.95), (-2.2 + i * .95, 6.95), (-2.2 + i * .95, 7.32), (-2.95 + i * .95, 7.32)], "glow_amber" if i == 1 else "deep") for i in range(3)], .02)
    Side(top, "x", -1, -3.2).quad(0, 7.12, 1.7, .4, .02, "deep")
    b(top, (3.6, .16, 3.0), (-1.6, 7.52, 0), "log_d", bevel=0)
    b(top, (3.7, .34, 3.1), (-1.6, 7.74, 0), "snow_d snow snow_l", bevel=.12)
    # porch over the entrance
    b(top, (3.9, .14, 1.1), (DX, 3.12, -Z - .32), "log_d", bevel=0, rot=(-14, 0, 0))
    b(top, (4.0, .28, 1.14), (DX, 3.32, -Z - .34), "snow_d snow snow_l", bevel=.08, rot=(-14, 0, 0))
    icicles(top, [(DX - 1.8 + .33 * i, 3.0, -Z - .87) for i in range(11)], 5, (.14, .4))
    for e in (-1, 1):
        s(r, (DX + e * 1.72, 2.2, -Z - .2), (DX + e * 1.72, 2.95, -Z - .75), .14, "log_l")
        lantern(r, lamp, (DX + e * 1.72, 2.0, -Z - .45), 1.1, .5)
    # board over the door: open or closed
    sb = Side(top, "z", -1, -Z - .2)
    drift(lf, -Z + .1, Z, .7, .5, 3, .24)
    drift(f, X0, -4.1, .6, .5, 7, .24)
    drift(f, .4, X1, .6, .5, 4, .24)
    # ================ bull wheel: one rope over the berth (z 0), the other comes back at z 3.8
    WX, WZ, WR = -1.9, 1.9, 1.9
    p = pivot(r, "Anim_Wheel", (WX, ROPE, WZ))
    hoop(p, WR - .1, .13, (0, 0, 0), "red", 18, 6)
    hoop(p, WR - .1, .055, (0, .15, 0), "red_l", 18, 4)
    for i in range(6):
        a = math.pi * i / 3
        s(p, (math.cos(a) * .2, 0, math.sin(a) * .2), (math.cos(a) * (WR - .16), 0, math.sin(a) * (WR - .16)), .16, "cream" if i % 2 else "cream_d", .14)
    axle(c(p, .34, .4, (0, 0, 0), "gold", 8))
    for z in (0, 3.8):
        axle(s(r, (WX, ROPE, z), (7.0, ROPE, z), .07, "iron"))
    axle(c(r, .2, ROPE - .1, (WX, (ROPE - .1) / 2, WZ), "iron", 8))
    axle(b(r, (1.5, 1.35, 1.3), (WX, .68, WZ), "pine", bevel=.06))
    axle(b(r, (1.1, .5, .9), (WX, 1.6, WZ), "pine_l", bevel=.05))
    axle(c(r, .46, .3, (WX - .85, .85, WZ), "gold", 10, "x"))
    axle(c(r, .3, .34, (WX - .87, .85, WZ), "iron", 8, "x"))
    axle(s(r, (WX + .55, 1.2, WZ - .5), (WX + .2, ROPE - .3, WZ), .14, "iron"))
    col(r, "Drive", (1.9, 2, 1.5), (WX, 1, WZ))
    # control desk with the lever, ticket counter, bench, skis
    b(r, (1.5, 1.0, .6), (.1, .5, 4.3), "red_d", bevel=.04)
    b(r, (1.6, .1, .75), (.1, 1.04, 4.25), "iron", bevel=0, rot=(-10, 0, 0))
    for i, k in enumerate(("glow_red", "glow_green", "glow_amber", "cream")):
        c(r, .06, .06, (-.35 + i * .22, 1.1, 4.2), k, 6)
    s(r, (.6, 1.0, 4.2), (.72, 1.55, 4.1), .06, "iron")
    c(r, .08, .12, (.73, 1.6, 4.09), "red", 6)
    col(r, "Desk", (1.6, 1.2, .8), (.1, .6, 4.3))
    b(r, (1.0, 1.15, 3.0), (-5.15, .575, 2.9), "log", bevel=0)
    b(r, (1.2, .12, 3.2), (-5.15, 1.2, 2.9), "plank", bevel=0)
    Side(r, "x", 1, -4.65).many([([(1.6 + i * .7, .2), (2.1 + i * .7, .2), (2.1 + i * .7, 1.0), (1.6 + i * .7, 1.0)], "log_l") for i in range(4)], .02)
    bx(r, (.4, .34, .5), (-5.2, 1.43, 2.2), "gold_d")
    lantern(r, lamp, (-5.2, 1.26, 3.7), 1.0)
    col(r, "Counter", (1.15, 1.3, 3.1), (-5.15, .65, 2.9))
    bw = Side(r, "z", -1, Z - .18)
    for x in (3.5,):
        b(r, (2.4, .1, .5), (x, .5, 4.45), "plank", bevel=0)
        bx(r, (2.4, .5, .08), (x, .78, 4.68), "plank")
        for e in (-1, 1):
            bx(r, (.1, .46, .44), (x + e * 1.0, .23, 4.45), "iron")
        col(r, "Bench", (2.4, 1, .55), (x, .5, 4.5))
    # poster and timetable between the back windows
    bw.quad(-2.8, 2.15, .9, 1.25, .03, "blue_d")
    bw.many([([(-3.2, 1.75), (-2.4, 1.75), (-2.62, 2.2), (-2.8, 2.05), (-2.98, 2.35)], "snow_l")], .045)
    bw.quad(.4, 2.2, .8, 1.1, .03, "log_d")
    bw.many([([(.08, 1.8 + j * .2), (.72, 1.8 + j * .2), (.72, 1.9 + j * .2), (.08, 1.9 + j * .2)], "cream") for j in range(5)], .045)
    # the bell that rings ten seconds before
    c(r, .2, .3, (X1 - .1, 2.6, -2.85), "gold", 8, r2=.1)
    s(r, (X1 - .1, 2.85, -2.45), (X1 - .1, 2.85, -2.95), .07, "iron")
    for x in (-4.0, 3.4):
        c(top, .34, .22, (x, 3.75, -1.6), "red", 8, r2=.1)
        s(top, (x, 3.8, -1.6), (x, 5.85, -1.6), .05, "iron")
        c(top, .15, .1, (x, 3.62, -1.6), "glow_amber", 6)
        point(r, "Light", (x, 3.3, -1.6))
    point(r, "CabinStop", (4.0, 0, 0))


@building("Forest_GondolaMast", (3, 12, 3), 1500)
def gondola_mast(r):
    """Lattice tower, the ropes run along x over the two arms at z -1.4 and 1.4."""
    lamp = group(r, "Light_Top")
    b(r, (2.3, .7, 2.3), (0, .3, 0), "rock_d rock rock_l", bevel=.1)
    b(r, (2.0, .2, 2.0), (0, .72, 0), "snow_d snow snow_l", bevel=.07)
    at = lambda e, q, y: (e * (.82 - .52 * y / 11), y, q * (.82 - .52 * y / 11))
    ys = [.6, 2.7, 4.7, 6.6, 8.4, 10.1]
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, at(e, q, .5), at(e, q, 10.9), .17, "red")
    ring_ = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for i, (a0, a1) in enumerate(zip(ys, ys[1:])):
        for k in range(4):
            u, v = ring_[k], ring_[(k + 1) % 4]
            w0, w1 = (u, v) if i % 2 else (v, u)
            s(r, at(*w0, a0), at(*w1, a1), .08, "red_d")
            s(r, at(*u, a1), at(*v, a1), .09, "red")
    # head with two arms and three sheaves on each side
    b(r, (.9, .4, 2.9), (0, 11.0, 0), "red", bevel=.05)
    b(r, (.8, .2, 2.7), (0, 11.28, 0), "snow_d snow snow_l", bevel=.06)
    for q in (-1, 1):
        bx(r, (3.0, .14, .1), (0, 10.62, q * 1.28), "iron")
        bx(r, (.3, .5, .12), (0, 10.76, q * 1.3), "iron")
        for x in (-1.24, 0, 1.24):
            c(r, .24, .12, (x, 10.5, q * 1.4), "gold", 8, "z")
        bx(r, (3.0, .1, .16), (0, 10.75, q * 1.28), "snow_l")
        s(r, at(-1, q, 9.2), (0, 10.85, q * 1.2), .1, "red_d")
    s(r, (0, 11.3, 0), (0, 11.8, 0), .1, "iron")
    c(lamp, .15, .22, (0, 11.87, 0), "glow_red", 6)
    ladder(r, -.92, 0, .75, 2.9, "iron_l", "z", .4, .4)
    sd = Side(r, "z", -1, -.62)
    sd.box(0, 2.72, .9, .7, .06, "cream", .06)
    sd.text("7", 0, 2.47, .3, "red", .1, .3)
    col(r, "Mast", (2.2, 5, 2.2), (0, 2.5, 0))


@building("Forest_GondolaCabin", (3, 4.5, 4), 2600)
def gondola_cabin(r):
    """Travels along z. Both long sides have an open door, so it can stand either way round. The grip is at y 4.4."""
    top, fl, lamp = group(r, "Deco_Roof"), group(r, "Floor"), group(r, "Light_Cabin")
    X, Z = 1.3, 1.82
    b(r, (2.5, .12, 3.6), (0, -.01, 0), "iron", bevel=0)
    flat(fl, planks(-X + .06, X - .06, -Z + .06, Z - .06, 3, ("plank", "plank_d", "log_l"), .42, "z"), .062)
    DW = .85                                                             # half of the door opening
    for e in (-1, 1):
        sd = Side(r, "x", e, e * X)
        for q in (-1, 1):
            a = q * (DW + (Z - DW) / 2)
            sd.box(a, .6, Z - DW, 1.1, .12, "red")
            sd.box(a, 1.18, Z - DW + .02, .1, .18, "cream")
            sd.box(a, 1.75, Z - DW - .16, 1.06, .05, "ice_l")
            sd.box(q * (DW + .06), 1.24, .13, 2.42, .17, "red_d")
        sd.box(0, 2.42, 2 * Z, .16, .18, "red")
        # door leaves, slid open outside
        sd.box(e * -(DW + .44), 1.3, .84, 2.05, .06, "red_l", .15)
        sd.box(e * -(DW + .44), 1.78, .6, .78, .05, "ice_l", .17)
        sd.box(0, 2.42, 3.3, .1, .1, "iron", .16)
        for q in (-1, 1):
            col(r, "Side", (.16, 2.4, Z - DW), (e * X, 1.2, q * (DW + (Z - DW) / 2)))
    for q in (-1, 1):
        sd = Side(r, "z", q, q * Z)
        sd.box(0, .6, 2 * X - .1, 1.1, .12, "red")
        sd.box(0, 1.18, 2 * X - .08, .1, .18, "cream")
        sd.box(0, 1.75, 2 * X - .3, 1.06, .05, "ice_l")
        sd.box(0, 2.42, 2 * X - .05, .16, .15, "red")
        sd.box(0, 1.75, .1, 1.1, .1, "red_d")
        for e in (-1, 1):
            bx(r, (.2, 2.5, .2), (e * X, 1.27, q * Z), "red_d")
        sd.text("7", 0, .4, .36, "cream", .075, .28)
        # bench and lamp at each end
        b(r, (2.3, .1, .45), (0, .62, q * (Z - .32)), "plank", bevel=0)
        bx(r, (2.2, .52, .08), (0, .33, q * (Z - .5)), "log_d")
        bx(lamp, (.5, .1, .06), (0, 2.31, q * (Z - .1)), "glow_amber")
        col(r, "End", (2 * X, 2.4, .2), (0, 1.2, q * Z))
        col(r, "Seat", (2.3, .6, .5), (0, .3, q * (Z - .35)))
        bx(r, (2.0, .14, .12), (0, .34, q * (Z + .1)), "iron")
    b(top, (2.86, .16, 3.86), (0, 2.56, 0), "red_d", bevel=.05)
    b(top, (2.8, .34, 3.8), (0, 2.8, 0), "snow_d snow snow_l", bevel=.13, taper=.9)
    # hanger, bent to the side so that it passes the sheaves
    for q in (-1, 1):
        s(top, (0, 2.6, q * .75), (0, 3.45, q * .12), .14, "iron")
    tube(top, [(0, 3.3, 0), (.0, 3.7, 0), (.34, 3.95, 0), (.34, 4.2, 0), (0, 4.36, 0)], .09, "iron", 6)
    b(top, (.24, .26, .9), (0, 4.36, 0), "gold", bevel=.04)
    icicles(top, [(x, 2.46, -1.95) for x in (-1.1, -.8, -.3, .5, .9)] + [(e * 1.45, 2.46, z) for e in (-1, 1) for z in (-1.75, -1.6, 1.7)], 3, (.12, .3))


# ================================================================ boathouse, ski rental, hunter's hut

def rowboat(r, x, y, z, yaw, L, key="red", rot=None, inner="plank"):
    """Clinker boat, bow at +x of the turned group."""
    p = bev.grp("set", r, (x, y, z), rot_y=yaw) if rot is None else bev.grp("set", r, (x, y, z), rot=rot)
    ST = [(-.5, .3, .1, .52), (-.25, .5, .02, .5), (.05, .54, 0, .5), (.32, .36, .04, .56), (.5, .02, .2, .7)]      # x, half width, keel, gunwale
    F = []
    for (a, w, k, h), (a1, w1, k1, h1) in zip(ST, ST[1:]):
        for e in (-1, 1):
            lo, mid, up = ((a * L, k, 0), (a * L, k + (h - k) * .45, e * w * .8), (a * L, h, e * w)), None, None
            hi = ((a1 * L, k1, 0), (a1 * L, k1 + (h1 - k1) * .45, e * w1 * .8), (a1 * L, h1, e * w1))
            F += [([lo[0], hi[0], hi[1], lo[1]], key + "_d", (0, -1, e)), ([lo[1], hi[1], hi[2], lo[2]], key, (0, -.2, e)),
                  ([(q[0], q[1] + .04, q[2] * .94) for q in (lo[0], hi[0], hi[1], lo[1])], inner + "_d", (0, 1, -e * .4)),
                  ([(q[0], q[1] + .03, q[2] * .94) for q in (lo[1], hi[1])] + [(q[0], q[1], q[2] * .92) for q in (hi[2], lo[2])], inner, (0, .3, -e))]
            s(p, tuple(Vector(lo[2])), tuple(Vector(hi[2])), .07, "cream")
    a, w, k, h = ST[0]
    F += [([(a * L, k, 0), (a * L, k + (h - k) * .45, -w * .8), (a * L, h, -w), (a * L, h, w), (a * L, k + (h - k) * .45, w * .8)], key, (-1, 0, 0))]
    skin(p, F, held=False)
    for q in (-.22, .12):
        bx(p, (.24, .05, .92), (q * L, .38, 0), inner)
    return p


@building("Forest_Boathouse", (8, 5, 6), 5200)
def boathouse(r):
    """Open to the lake at -x, side door at -z."""
    top, fl, lamp = group(r, "Deco_Roof"), group(r, "Floor"), group(r, "Light_Lamps")
    X0, X1, Z, H = -2.9, 3.4, 2.35, 2.9
    GW, y0, y1 = 3.0, 1.35, 2.25
    flat(fl, planks(X0 - .9, X1, -Z, Z, 3, ("plank_d", "bark_l", "log", "plank_d"), .47) + planks(1.0, 2.7, -Z - .3, -Z, 4, ("plank_d",), .4))
    K = "blue blue_d blue blue_l"
    boards(r, top, "z", -Z, X0, X1, H, 4, K, [(1.0, 2.7, 0, 2.2), (-1.6, -.2, y0, y1)], CUT, .42)
    boards(r, top, "z", Z, X0, X1, H, 5, K, [(-1.8, -.4, y0, y1), (1.0, 2.4, y0, y1)], None, .42)
    boards(r, top, "x", X1, -Z, Z, H, 6, K, [], None, .42)
    boards(r, top, "x", X0, -Z, Z, H, 7, K, [(-GW / 2, GW / 2, 0, 2.55)], 2.55, .425)
    f, bk, lf = Side(r, "z", -1, -Z), Side(r, "z", 1, Z), Side(r, "x", -1, X0)
    window(f, lamp, -.9, y0, y1, 1.4, "cream", None, .34, 2, 2)
    window(bk, lamp, -1.1, y0, y1, 1.4, "cream", None, .34, 2, 2, snow=False)
    window(bk, lamp, 1.7, y0, y1, 1.4, "cream", None, .34, 2, 2, snow=False)
    doorframe(f, 1.85, 1.7, 2.2, "cream", .34, .18)
    doorframe(lf, 0, GW, 2.5, "cream", .34, .2)
    leaf(r, (1.0, 0, -Z - .2), 1.25, 2.1, 168, "blue_d", "cream")
    for e in (-1, 1):                                                     # gates to the lake, swung wide
        leaf(r, (X0 - .22, 0, e * (GW / 2 + .06)), 1.5, 2.45, 180 + e * 62, "blue_d", "cream")
        for z in (e * Z,):
            for x in (X0, X1):
                bx(r, (.26, H, .26), (x, H / 2, z), "cream")
    wallcol(r, "z", -Z, X0 - .15, X1 + .15, 3, [(1.85, 1.7)], .4)
    wallcol(r, "z", Z, X0 - .15, X1 + .15, 3, (), .4)
    wallcol(r, "x", X1, -Z, Z, 3, (), .4, "Side")
    wallcol(r, "x", X0, -Z, Z, 3, [(0, GW)], .4, "Side")
    roof(top, "x", 3.55, 2.9, 2.62, 4.55, 71, at=(.2, 0), th=.34, n=8, bare=((-1, .5),), trim="cream", board=.26)
    gb = Side(top, "x", -1, X0)
    gable(top, gb, 2.45, 2.85, 4.35, 6, ("blue", "blue_d", "blue_l"), 10, o=.12)
    # life ring on the gable
    p = bev.grp("set", top, (X0 - .22, 3.42, 0))
    pts = [(math.cos(2 * math.pi * i / 12) * .44, math.sin(2 * math.pi * i / 12) * .44) for i in range(12)]
    for i in range(12):
        (y_, z_), (y2, z2) = pts[i], pts[(i + 1) % 12]
        s(p, (0, y_, z_), (0, y2, z2), .19, "red" if i % 3 == 0 else "snow_l", .19)
    # hoist beam
    bx(top, (1.3, .18, .18), (X0 - .35, 4.18, 0), "log_d")
    # a boat drying against the wall, paddles, a barrel
    f.bar(-2.35, 0, -2.55, 2.3, .07, "log_l", .18)
    f.quad(-2.56, 2.2, .22, .5, .24, "cream")
    f.bar(-2.0, 0, -2.1, 2.2, .07, "log_l", .18)
    f.quad(-2.1, 2.15, .22, .5, .24, "red")
    c(r, .28, .8, (3.15, .4, -Z - .42), "blue_d", 9)
    c(r, .3, .14, (3.15, .85, -Z - .42), "snow_l", 9, r2=.22)
    drift(f, X0 + .1, .5, .42, .45, 3, .1)
    # jetty into the ice
    for x in (-3.72,):
        for e in (-1, 1):
            c(r, .12, .95, (x, .42, e * 1.95), "log_d", 7)
            c(r, .14, .12, (x, .93, e * 1.95), "snow_l", 7, r2=.08)
    # ---- inside: a boat on its cradle, nets, tins, a bench
    for x in (-1.0, .9):
        bx(r, (.16, .3, 1.1), (x, .17, .35), "log_d")
    rowboat(r, -.05, .27, .35, 180, 3.1, "red")
    col(r, "Boat", (3.1, .9, 1.1), (-.05, .45, .35))
    p = table(r, 2.55, 1.85, 1.4, .6, .85, key="plank_d")
    c(p, .14, .26, (-.4, .98, 0), "red", 7)
    c(p, .1, .2, (-.1, .95, .05), "gold", 7)
    lantern(p, lamp, (.35, .85, 0), .95)
    sw = Side(r, "x", -1, X1 - .09)
    for i in range(5):                                                    # net with floats
        sw.bar(-1.7 + i * .42, 2.5, -1.45 + i * .3, 1.0, .03, "canvas", .02)
        sw.bar(-1.75, 2.4 - i * .3, .2 - i * .08, 2.35 - i * .28, .03, "canvas", .032)
        c(r, .08, .12, (X1 - .14, 2.52 - .02 * (i % 2), -1.7 + i * .45), "red" if i % 2 else "cream", 6, "z")
    for i in range(3):
        c(r, .16, .13, (3.0, .06 + i * .11, -.4), "canvas_d", 8)
    # fish hanging to dry
    s(r, (X0, 2.3, Z - .4), (X1, 2.3, Z - .4), .04, "canvas")
    for i in range(5):
        c(r, .08, .36, (-2.4 + i * .5, 2.12, Z - .4), "ice_d" if i % 2 else "ice", 4, r2=.02)
    point(r, "Light", (.6, 2.3, 0))


@building("Forest_SkiRental", (7, 4, 5), 5000)
def ski_rental(r):
    """Gable with the crossed skis to -z, open shop front."""
    g = random.Random(8)
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lw = group(r, "Light_Lamps")
    X, ZF, ZB, H = 2.95, -1.25, 2.1, 2.35
    y0, y1 = 1.35, 2.1
    DX, DW = -1.0, 1.8
    flat(fl, planks(-X, X, -2.3, ZB, 3, ("plank", "plank_d", "log_l", "plank"), .44))
    K = "pine_l pine pine_l"
    boards(r, top, "z", ZF, -X, X, H, 4, K, [(DX - DW / 2, DX + DW / 2, 0, 2.2), (.5, 2.5, 1.0, 2.1)], CUT, .42)
    boards(r, top, "z", ZB, -X, X, H, 5, K, [], None, .42)
    boards(r, top, "x", -X, ZF, ZB, H, 6, K, [(-.3, 1.1, y0, y1)], CUT, .42)
    boards(r, top, "x", X, ZF, ZB, H, 7, K, [(-.3, 1.1, y0, y1)], None, .42)
    f, bk, lf, rt = Side(r, "z", -1, ZF), Side(r, "z", 1, ZB), Side(r, "x", -1, -X), Side(r, "x", 1, X)
    window(lf, lw, .4, y0, y1, 1.4, "cream", None, .34)
    window(rt, lw, .4, y0, y1, 1.4, "cream", None, .34, snow=False)
    doorframe(f, DX, DW, 2.15, "cream", .34, .18)
    # hatch with counter
    f.box(1.5, 1.0, 2.3, .12, .75, "plank", .12)
    for e in (-1, 1):
        f.box(1.5 + e * 1.06, 1.55, .16, 1.15, .34, "cream")
    f.box(1.5, 2.12, 2.3, .14, .36, "cream")
    for x_, z_ in ((X, ZB), (-X, ZB), (-X, ZF), (X, ZF)):
        bx(r, (.26, H, .26), (x_, H / 2, z_), "cream")
    wallcol(r, "z", ZF, -X - .15, X + .15, 2.6, [(DX, DW)], .4)
    wallcol(r, "z", ZB, -X - .15, X + .15, 2.6, (), .4)
    for q in (-1, 1):
        wallcol(r, "x", q * X, ZF, ZB, 2.6, (), .4, "Side")
    roof(top, "z", 2.38, 3.42, 1.98, 3.6, 81, th=.32, n=6, trim="red", board=.26, ice=(-1, 1), bare=((-1, .3),))
    gb = Side(top, "z", -1, ZF)
    gable(top, gb, 3.0, 2.2, 3.42, 6, ("pine", "pine_l"), 12, o=.12)
    # porch posts, rack with skis for hire
    for e in (-1, 1):
        bx(r, (.16, 2.1, .16), (e * 2.95, 1.05, -2.2), "cream")
        col(r, "Post", (.2, 2.2, .2), (e * 2.95, 1.1, -2.2))
    # the sign: a pair of giant skis across the slope that looks to the camera
    n_ = Vector((-(3.6 - 1.98), 3.42, 0)).normalized()
    up_ = Vector((3.42, 3.6 - 1.98, 0)).normalized()
    mid = Vector((-1.62, 1.98 + 1.62 * (1 - 1.62 / 3.42), 0)) + n_ * .42
    for e, k in ((-1, "red"), (1, "gold")):
        u = (up_ * .74 + Vector((0, 0, e * .67))).normalized()
        w_ = u.cross(n_) * .17
        q, L = mid + n_ * (.1 if e > 0 else 0), 1.6
        sheet_poly(top, [tuple(p) for p in (q - u * L - w_, q + u * L - w_, q + u * (L + .32), q + u * L + w_, q - u * L + w_)], .08, k, tuple(n_), back=True)
        skin(top, [([tuple(q + u * a_ + w_ * i + n_ * .095) for a_, i in ((y_, -1), (y_ + h_, -1), (y_ + h_, 1), (y_, 1))], kk, tuple(n_))
                   for y_, h_, kk in ((-.3, .6, "iron"), (.8, .18, "snow_l"), (1.12, .18, "snow_l"))])
    for a_ in (-1.0, 1.0):
        s(top, tuple(mid + up_ * a_ * .8 - n_ * .5), tuple(mid + up_ * a_ * .8 + n_ * .02 + Vector((0, 0, .72 * a_))), .1, "iron")
    ks = ("red", "gold", "blue_l", "cream", "berry", "blaze")
    s(r, (-2.95, 1.1, -2.2), (-2.05, 1.1, -2.2), .08, "log_l")
    bx(r, (.1, 1.12, .1), (-2.08, .56, -2.2), "log_l")
    for i in range(4):
        x = -2.75 + i * .2
        s(r, (x, .02, -2.36), (x + .02, 1.7, -2.14), .1, ks[i], .04)
        s(r, (x + .02, 1.7, -2.14), (x + .02, 1.84, -2.2), .1, ks[i], .04)
    col(r, "Rack", (1.0, 1.4, .3), (-2.5, .7, -2.2))
    lantern(r, lw, (DX + 1.05 + .2, 1.75, ZF - .35), .95, .3)
    s(r, (DX + 1.25, 2.05, ZF), (DX + 1.25, 2.05, ZF - .4), .05, "iron")
    drift(lf, ZF, ZB + .15, .5, .4, 3, .1)
    # ---- inside: walls of skis and boots
    wb = Side(r, "z", -1, ZB - .1)
    wb.box(-.3, 1.75, 4.6, .1, .14, "log_l", .08)
    for i in range(13):
        a = -2.4 + i * .34 + g.uniform(-.03, .03)
        h, k = g.uniform(1.85, 2.2), g.choice(ks)
        wb.bar(a, .05, a, h, .13, k, .12, .05)
        wb.quad(a, .95, .1, .28, .155, "iron")
    shelf(r, 2.55, .75, 2.2, -90, 5, 1.3, 2, .4)
    b(r, (1.9, .95, .55), (1.4, .475, -.35), "log", bevel=0)
    b(r, (2.0, .1, .65), (1.4, 1.0, -.35), "plank", bevel=0)
    col(r, "Counter", (2.0, 1.0, .65), (1.4, .5, -.35))
    bx(r, (.34, .26, .3), (1.9, 1.18, -.35), "gold_d")
    lantern(r, lw, (.8, 1.05, -.35), .95)
    b(r, (1.5, .1, .42), (-1.6, .42, 1.2), "plank", bevel=0)
    for e in (-1, 1):
        bx(r, (.1, .38, .36), (-1.6 + e * .6, .19, 1.2), "log_d")
        b(r, (.14, .28, .3), (-1.7 + e * .16, .16, .8), "red", bevel=0)
    col(r, "Bench", (1.5, .5, .45), (-1.6, .25, 1.2))
    rug(r, -1.0, -.1, 1.5, 1.2, ("blue_d", "cream", "blue"))
    point(r, "Light", (-.4, 2.0, .2))


@building("Forest_HunterHut", (5, 4, 4), 3600)
def hunter_hut(r):
    top, fl = group(r, "Deco_Roof"), group(r, "Floor")
    lw = group(r, "Light_Lamps")
    X, ZF, ZB, S = 1.95, -1.15, 1.55, .44
    DX, DW = .55, 1.6
    y0, y1 = snap("x", 1.1, S), snap("x", 1.8, S)
    flat(fl, planks(-X, X, ZF + .3, ZB, 3, ("plank_d", "log", "plank_d"), .45) + planks(DX - DW / 2, DX + DW / 2, ZF - .45, ZF + .3, 4, along="z"))
    M_ = (2, 0, 2, 3)
    logs(r, top, "z", ZF, -X, X, 5, 11, S, [(DX - DW / 2, DX + DW / 2, 0, 2.1)], CUT, .24, mix=M_)
    logs(r, top, "z", ZB, -X, X, 5, 12, S, [], None, .24, mix=M_)
    logs(r, top, "x", -X, ZF, ZB, 5, 13, S, [(-.3, .7, y0, y1)], CUT, .24, mix=M_)
    logs(r, top, "x", X, ZF, ZB, 5, 14, S, [], None, .24, mix=M_)
    f, lf = Side(r, "z", -1, ZF), Side(r, "x", -1, -X)
    window(lf, lw, .2, y0, y1, 1.0, "plank", "log_l", .58)
    doorframe(f, DX, DW, 2.1, "log_l", .6, .2)
    leaf(r, (DX + DW / 2 + .02, 0, ZF - .3), 1.1, 2.0, 24, "log")
    wallcol(r, "z", ZF, -X - .22, X + .22, 2.6, [(DX, DW)])
    wallcol(r, "z", ZB, -X - .22, X + .22, 2.6)
    for q in (-1, 1):
        wallcol(r, "x", q * X, ZF, ZB, 2.6, name="Side")
    roof(top, "x", 2.32, 1.74, 2.1, 3.42, 91, at=(0, .16), th=.36, n=7, horns=.3, trim="log_l", board=.24, bare=((-1, .55),))
    for q in (-1, 1):
        gable(top, Side(top, "x", q, q * X), 1.5, 2.0, 3.2, 5 + q, a=.2, o=.12, n=6)
    antlers(top, (-X - .14, 2.62, .2), .5, "x", -1)
    # hide on a frame beside the door, wood under the window
    h = Side(r, "z", -1, ZF - .3)
    a = -1.2
    for e in (-1, 1):
        h.bar(a + e * .55, 0, a + e * .5, 2.0, .08, "log_l", .0)
        h.bar(a - .62, 1.02 + e * .82, a + .62, 1.02 + e * .82, .07, "log_l", .03)
    h.many([([(a - .42, 1.72), (a - .14, 1.6), (a + .14, 1.6), (a + .42, 1.72), (a + .3, 1.2), (a + .4, .5), (a + .1, .34), (a - .1, .34), (a - .4, .5), (a - .3, 1.2)], "leather"),
            ], .02)
    h.many([([(a - .1, 1.45), (a + .1, 1.45), (a + .14, .7), (a - .14, .7)], "fur_l")], .032)
    firewood(r, -X - .4, .25, 1.6, .55, 90, 3, .36)
    c(top, .11, 1.3, (1.2, 3.25, .9), "iron", 6)
    c(top, .2, .16, (1.2, 3.92, .9), "iron_l", 6, r2=.05)
    point(r, "Smoke", (1.2, 4.1, .9))
    drift(f, 1.45, X + .3, .3, .45, 3)
    lantern(r, lw, (DX - DW / 2 - .1, 1.72, ZF - .4), .9, .3)
    s(r, (DX - DW / 2 - .1, 2.02, ZF - .1), (DX - DW / 2 - .1, 2.02, ZF - .46), .05, "iron")
    # ---- inside
    bed(r, -.85, 1.0, 90, "red", .78, 1.75)
    stove(r, lw, 1.3, .92, pipe=2.6)
    antlers(r, (-.6, 1.55, ZB - .24), .42)
    wb = Side(r, "z", -1, ZB - .24)
    wb.bar(.3, 1.6, .3, 1.95, .05, "log_l", .02)
    wb.bar(.05, 1.75, .85, 1.75, .06, "iron", .05)
    pelt(r, .35, -.15, 1.2, 60, "bark_l")
    b(r, (.42, .4, .42), (-1.3, .22, -.4), "plank", bevel=0)
    c(r, .06, .24, (-1.3, .53, -.4), "pine_l", 6)
    col(r, "Box", (.45, .5, .45), (-1.3, .25, -.4))
    point(r, "Light", (.2, 1.9, .2))


# ================================================================ the seaplane

@building("Forest_Seaplane", (10, 4, 9), 4200, centre=True)
def seaplane(r):
    """Red high-wing floatplane, frozen in where it broke through. The nose looks to -z, towards the camera. The hold behind the
    wing is open to -x and up. Rolled over to +x: that wing tip lies on a ridge of ice."""
    g = random.Random(5)
    lamp = group(r, "Light_Beacon")
    p = bev.grp("set", r, (-.1, -.02, .2), rot=(-5, 0, -13))
    # fuselage: sections (z, half width, bottom, top), nose at -z
    ST = [(-3.75, .5, .75, 1.75), (-3.1, .66, .5, 2.0), (-2.2, .74, .38, 2.15), (-1.75, .78, .35, 2.62), (-.35, .8, .35, 2.7), (1.55, .74, .42, 2.45), (2.6, .5, .85, 2.15), (4.35, .16, 1.45, 2.0)]

    def sec(i):
        z, w, lo, hi = ST[i]
        h = hi - lo
        return [(-w * .7, lo, z), (-w, lo + h * .25, z), (-w, lo + h * .72, z), (-w * .55, hi, z), (w * .55, hi, z), (w, lo + h * .72, z), (w, lo + h * .25, z), (w * .7, lo, z)]
    F = []
    HOLD = 4                                                             # the bay between station 4 and 5 is open
    for i in range(len(ST) - 1):
        a, b_ = sec(i), sec(i + 1)
        for k in range(8):
            n = (k + 1) % 8
            look = [(-1, -.6, 0), (-1, 0, 0), (-1, .8, 0), (0, 1, 0), (1, .8, 0), (1, 0, 0), (1, -.6, 0), (0, -1, 0)][k]
            if i == HOLD and k in (1, 2, 3):
                continue
            key = ["red_d", "red", "red", "red_l", "red", "red", "red_d", "red_d"][k]
            if k in (1, 5) and i not in (0,):
                # white cheat line along the flank
                t0, t1 = .42, .62
                L = lambda u, v, t: tuple(Vector(u) + (Vector(v) - Vector(u)) * t)
                q = [a[k], a[n], b_[n], b_[k]]
                for u0, u1, kk in ((0, t0, key), (t0, t1, "cream"), (t1, 1, key)):
                    F.append(([L(q[0], q[1], u0), L(q[0], q[1], u1), L(q[3], q[2], u1), L(q[3], q[2], u0)], kk, look))
                continue
            F.append(([a[k], a[n], b_[n], b_[k]], key, look))
    F += [(sec(0), "red_d", (0, 0, -1)), (sec(len(ST) - 1), "red_d", (0, 0, 1))]
    skin(p, F)
    # the hold: floor, far wall, bulkheads
    z0, z1 = -.33, 1.53
    H_ = [([(-.72, .62, z0), (.74, .62, z0), (.7, .62, z1), (-.7, .62, z1)], "plank_d", (0, 1, 0)),
          ([(.75, .6, z0), (.75, 2.2, z0), (.7, 2.0, z1), (.7, .6, z1)], "iron_l", (-1, 0, 0)),
          ([(.75, 2.2, z0), (.42, 2.62, z0), (.38, 2.38, z1), (.7, 2.0, z1)], "iron", (-1, -1, 0)),
          ([(-.76, .6, z0), (.76, .6, z0), (.76, 2.0, z0), (.42, 2.64, z0), (-.42, 2.64, z0), (-.76, 2.0, z0)], "iron_l", (0, 0, 1)),
          ([(-.7, .6, z1), (.7, .6, z1), (.7, 1.9, z1), (.38, 2.38, z1), (-.38, 2.38, z1), (-.7, 1.9, z1)], "rock", (0, 0, -1)),
          ([(-.79, .42, z0), (-.73, .5, z1), (-.7, .62, z1), (-.72, .62, z0)], "iron", (-1, .3, 0))]
    skin(p, H_)
    for z in (.3, .95):
        s(p, (.68, .62, z), (.68, 2.05, z), .07, "canvas")
    s(p, (-.44, 2.66, z0), (-.4, 2.42, z1), .1, "red_d")                 # torn edge
    for a, b2 in (((-.79, 2.0, z0), (-.79, .85, z0)), ((-.79, 2.0, z0), (-.44, 2.66, z0)), ((-.72, 1.9, z1), (-.73, .92, z1)), ((-.72, 1.9, z1), (-.4, 2.42, z1))):
        s(p, a, b2, .1, "cream")
    bx(p, (.4, .3, .4), (.42, .78, 1.2), "canvas")
    bx(p, (.34, .26, .5), (.46, .76, .1), "canvas_d", rot_y=8)
    bx(r, (.1, .28, 1.2), (-.36, .69, .6), "plank_d")                    # the weapon case of the layout lies level on it
    # cargo door, torn off and leaning on the hull
    # cockpit glass
    a, b_ = sec(2), sec(3)
    lift = Vector((0, .05, -.05))
    W = [([(-.4, 2.17, -2.23), (.4, 2.17, -2.23), (.4, 2.62, -1.83), (-.4, 2.62, -1.83)], "ice_l", (0, .6, -1))]
    for e in (-1, 1):
        W.append(([(e * .76, 1.75, -2.05), (e * .815, 1.9, -1.72), (e * .815, 1.9, -.95), (e * .81, 1.42, -.95), (e * .785, 1.42, -2.05)], "ice_l", (e, 0, 0)))
    skin(p, W)
    s(p, (0, 2.18, -2.27), (0, 2.66, -1.84), .07, "red_d")
    s(p, (-.815, 1.42, -1.42), (-.815, 1.95, -1.42), .07, "red_d")
    # engine: cowling, cylinders, spinner, bent propeller
    c(p, .74, .75, (0, 1.24, -3.85), "red red_l red", 10, "z", tone=lambda f_: f_.index % 2)
    c(p, .78, .16, (0, 1.24, -4.18), "cream", 10, "z")
    c(p, .58, .1, (0, 1.24, -4.24), "bark_d", 10, "z")
    for i in range(7):
        w = 2 * math.pi * i / 7 + .3
        s(p, (math.cos(w) * .15, 1.24 + math.sin(w) * .15, -4.3), (math.cos(w) * .5, 1.24 + math.sin(w) * .5, -4.3), .13, "iron_l")
    c(p, .17, .4, (0, 1.24, -4.42), "gold", 8, "z", r2=.17)
    for w, bend in ((112, .0), (232, .0), (352, .22)):
        u = Vector((math.cos(math.radians(w)), math.sin(math.radians(w)), 0))
        P0, P1, P2 = Vector((0, 1.24, -4.5)), Vector((0, 1.24, -4.5)) + u * .6, Vector((0, 1.24, -4.5)) + u * 1.0 + Vector((0, 0, bend))
        s(p, tuple(P0), tuple(P1), .2, "iron", .05)
        s(p, tuple(P1), tuple(P2), .18, "gold", .05)
    # wing on top, one panel lost its skin
    WZ0, WZ1, WY = -1.95, -.4, 2.72
    prof = [(WZ0, .0), (WZ0 + .12, .13), (WZ0 + .55, .2), (WZ1, .04), (WZ1, -.02), (WZ0 + .3, -.06)]
    for x0, x1, k in ((-4.95, -3.9, "cream"), (-3.9, 3.9, "red"), (3.9, 4.95, "cream")):
        v = [(x, WY + y, z) for x in (x0, x1) for z, y in prof]
        n = len(prof)
        mesh(p, v, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))], k)
    # snow on wing and hull, uneven
    for x0, x1, h in ((-4.7, -1.5, .2), (-1.0, 1.4, .17), (1.7, 4.4, .22)):
        b(p, (x1 - x0, h, 1.15), ((x0 + x1) / 2, WY + .17 + h / 2 - .03, -1.12), "snow_d snow snow_l", bevel=.09, rot=(5, 0, 0), taper=.93)
    b(p, (.62, .17, 1.3), (0, 2.12, -2.98), "snow_d snow snow_l", bevel=.06, rot=(-8, 0, 0), taper=.8)
    s(p, (0, 2.3, 1.75), (0, 2.06, 3.3), .4, "snow_l", .16)
    # struts
    for e in (-1, 1):
        for z in (-1.7, -.7):
            s(p, (e * .72, .7, z), (e * 2.5, WY - .02, z), .1, "cream", .1)
    # registration on the wing, painted to be read from the camera
    # floats, sunk to their decks
    for e in (-1, 1):
        x = e * 1.35
        FS = [(-3.9, .06, .3, .5), (-3.2, .3, -.3, .52), (-.6, .36, -.4, .5), (1.8, .22, -.2, .46), (2.7, .05, .2, .42)][:5 if e > 0 else 3]              # the one at -x broke off behind the wing: that is the way to the hold
        rings = [[(x - w, hi, z), (x - w, (lo + hi) / 2, z), (x, lo, z), (x + w, (lo + hi) / 2, z), (x + w, hi, z)] for z, w, lo, hi in FS]
        v = [q for rg in rings for q in rg]
        fc = [[i * 5 + k, i * 5 + (k + 1) % 5, (i + 1) * 5 + (k + 1) % 5, (i + 1) * 5 + k] for i in range(len(FS) - 1) for k in range(5)] + [list(range(5)), list(range(len(v) - 5, len(v)))]
        mesh(p, v, fc, "cream red", [1 if i % 5 == 4 else 0 for i in range(5 * len(FS) - 5)] + [0, 0])
        for z in (-2.0, .4)[:2 if e > 0 else 1]:
            s(p, (x, .4, z), (e * .55, .8, z + (.3 if z < 0 else -.2)), .11, "iron_l")
    # tail
    prism(p, [(3.0, 2.0), (3.62, 3.4), (4.3, 3.4), (4.45, 1.55)], .06, (0, 0, 0), "red")
    prism(p, [(3.5, 3.12), (3.67, 3.6), (4.31, 3.67), (4.33, 3.2)], .095, (0, 0, 0), "cream")
    for e in (-1, 1):
        v = [(e * .1, 1.92, 3.3), (e * 1.65, 1.98, 3.6), (e * 1.65, 1.98, 4.2), (e * .1, 1.92, 4.35)]
        bt = [(x, y - .09, z) for x, y, z in v]
        mesh(p, v + bt, [[0, 1, 2, 3], [4, 5, 6, 7]] + [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)], "red")
        b(p, (1.25, .12, .6), (e * .92, 2.02, 3.86), "snow_l", bevel=0, taper=.85)
    c(bev.grp("set", lamp, (-.1, -.02, .2), rot=(-5, 0, -13)), .08, .16, (0, 3.64, 3.95), "glow_red", 6)
    # ---- ice: slabs pushed up around the hull, dark water line, snow
    flat(r, [([(-1.95, -3.9), (-.5, -4.45), (1.2, -4.3), (2.35, -3.0), (2.5, 1.6), (1.6, 3.1), (-1.1, 3.0), (-2.1, 1.8), (-2.3, -1.6)], "ice_d")], .012)
    flat(r, [([(-1.3, -3.9), (.8, -4.1), (1.9, -2.7), (1.95, 1.3), (1.1, 2.6), (-.8, 2.6), (-1.55, 1.2), (-1.7, -1.9)], "deep")], .03)
    for x, z, w, d, rx, rz, yw in ((-2.35, -2.6, 1.3, 1.5, 0, 17, 12), (-2.2, 2.55, 1.3, 1.2, -10, 15, -30), (2.6, -1.2, 1.2, 1.9, 0, -20, 8), (2.35, 1.7, 1.3, 1.4, 8, -14, 35),
                                   (.9, -4.1, 1.7, .8, 16, 0, 10), (-1.1, -4.0, 1.4, .8, 18, 6, -22), (.4, 3.25, 1.7, .9, -14, 0, 6)):
        q = bev.grp("set", r, (x, .1, z), rot=(rx, yw, rz))
        b(q, (w, .24, d), (0, 0, 0), "ice_d ice ice_l", bevel=.05, taper=.92)
        b(q, (w * .55, .1, d * .5), (w * .08, .15, 0), "snow_l", bevel=0, taper=.8)
    # the ridge of ice that the low wing came down on
    for x, y, z, w, d, rx, rz, yw in ((4.1, .3, -1.0, 1.5, 1.9, 0, 24, 6), (4.35, .72, -1.35, 1.2, 1.5, 6, -14, -24), (4.2, 1.12, -.95, 1.1, 1.2, -5, 12, 30)):
        q = bev.grp("set", r, (x, y, z), rot=(rx, yw, rz))
        b(q, (w, .42, d), (0, 0, 0), "ice_d ice ice_l", bevel=.07, taper=.84)
        b(q, (w * .6, .12, d * .55), (-w * .06, .25, .06), "snow_l", bevel=0, taper=.8)
    # a way to the hold: a flat firm floe with the lost cargo door on it
    b(r, (1.7, .14, 1.9), (-1.95, .06, .6), "ice_d ice ice_l", bevel=.04, taper=.96)
    b(r, (.08, 1.15, 1.5), (-1.5, .24, .62), "red", bevel=0, rot=(0, 0, 74))
    b(r, (.09, .3, 1.5), (-1.56, .27, .62), "cream", bevel=0, rot=(0, 0, 74))
    col(r, "Nose", (1.5, 2.2, 3.9), (0, 1.1, -2.45))
    col(r, "Hold", (.35, 2.4, 2.0), (.65, 1.2, .5))
    col(r, "HoldFloor", (1.35, .5, 2.0), (.0, .25, .5))
    col(r, "Tail", (1.1, 2.4, 2.9), (0, 1.2, 3.0))
    col(r, "WingTip", (1.7, 1.6, 2.0), (4.2, .8, -1.1))
    col(r, "Float", (.7, .8, 3.0), (-1.4, .4, -2.4))
    point(r, "Crate", (-.05, .55, .6))
    for o in r.children:                                                  # the raised wing reaches less far: centre of the footprint
        o.location.x += .45
