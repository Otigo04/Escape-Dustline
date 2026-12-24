"""Tungelheim Depot: the buildings. The station hall and the goods shed can be entered.

The game camera always looks from (-x, -z) and 50 degrees down: roofs and the -x and -z sides carry the look, the other two
sides are plainer. Floors are mosaics: every tile lies in one plane at 2 cm and no two overlap, so nothing flickers.
"""
import random
import sys

from depot.kit import *  # noqa: F401,F403

STROKES.update({  # noqa: F405  letters the harvest signs did not need
    "U": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 1.6, .5, .8), (.5, .8, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (0, 1.6, 1, 1.6)),
    "D": ((0, 0, 0, 1.6), (1, .3, 1, 1.3), (0, 0, 1, .3), (0, 1.6, 1, 1.3)),
    "P": ((0, 0, 0, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 1.6, 1, 1.6)),
})


# ---------------------------------------------------------------- helpers

def flat(r, polys, y=.02):
    """Mosaic: [([(x, z), ...], key), ...] side by side in one plane, seen from above. One part."""
    keys = sorted({k for _, k in polys})
    bm = bmesh.new()
    for pts, k in polys:
        f = bm.faces.new([bm.verts.new(bev.U(x, y, z)) for x, z in pts])
        f.normal_update()
        if f.normal.z < 0:
            f.normal_flip()
        f.material_index = keys.index(k)
    o = bev._obj("p", bm, [m(k) for k in keys], (0, 0, 0), (0, 0, 0), r)
    o["held"] = True
    return _from(o)


def skin(r, faces, held=True):
    """One part from single faces [(points, key, direction it looks to)]: glazing bars, ribs, rays. Only the visible sides."""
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


def clip(poly, x0, x1, z0, z1):
    """Convex polygon cut to a rectangle."""
    for ax, lim, sg in ((0, x0, 1), (0, x1, -1), (1, z0, 1), (1, z1, -1)):
        out = []
        for p, q in zip(poly, poly[1:] + poly[:1]):
            dp, dq = (p[ax] - lim) * sg, (q[ax] - lim) * sg
            if dp >= -1e-9:
                out.append(p)
            if (dp > 1e-6 and dq < -1e-6) or (dp < -1e-6 and dq > 1e-6):
                t = dp / (dp - dq)
                out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
        poly = out
        if len(poly) < 3:
            return []
    return poly


def frame_band(x, z, w, key):
    """Four mitred strips inside the rectangle +-x, +-z."""
    a, i = [(-x, -z), (x, -z), (x, z), (-x, z)], [(-x + w, -z + w), (x - w, -z + w), (x - w, z - w), (-x + w, z - w)]
    return [([a[k], a[(k + 1) % 4], i[(k + 1) % 4], i[k]], key) for k in range(4)]


def ring(r0, r1, n, key, at=(0, 0)):
    """key: a colour or a function of the sector."""
    out = []
    for i in range(n):
        q = [(at[0] + math.sin(2 * math.pi * j / n) * w, at[1] + math.cos(2 * math.pi * j / n) * w) for j, w in
             ((i, r0), (i, r1), (i + 1, r1), (i + 1, r0))]
        out.append((q if r0 > 0 else q[1:3] + [at], key(i) if callable(key) else key))
    return out


def _from(o):
    """Fault reports name the line that asked for a part, not the helper."""
    f = sys._getframe(2)
    while f.f_code.co_name in ("box", "poly", "quad", "skin", "flat", "floor_mosaic", "plate", "bar", "run", "many", "lines", "panes", "fan", "ivy", "clock", "hand"):
        f = f.f_back
    o["line"] = f.f_lineno
    return o


class Side:
    """A wall seen from outside: a = along the wall, y = up, o = out of the wall. ax "z": wall faces sg * z."""

    def __init__(self, r, ax, sg, d):
        self.r, self.ax, self.sg, self.d = r, ax, sg, d
        self.n = (0, 0, sg) if ax == "z" else (sg, 0, 0)

    def at(self, a, y, o=0.0):
        w = self.sg * (self.d + o)
        return (a, y, w) if self.ax == "z" else (w, y, a)

    def size(self, w, h, d):
        return (w, h, d) if self.ax == "z" else (d, h, w)

    def box(self, a, y, w, h, d, key, o=-.03, **k):
        """Middle (a, y); d deep, its back o in front of the wall face (negative: sunk in, then the back is left out)."""
        p = _from(b(self.r, self.size(w, h, d), self.at(a, y, o + d / 2), key, k.pop("bevel", 0), **k))
        if o < 0:
            i = 1 if self.ax == "z" else 0            # Blender axis of the wall normal, U() turns both signs
            bm = bmesh.new()
            bm.from_mesh(p.data)
            bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal[i] * self.sg > .9], context='FACES_ONLY')
            bm.to_mesh(p.data)
            bm.free()
        return p

    def poly(self, pts, t, key):
        return _from(decal(self.r, [self.at(a, y) for a, y in pts], t, key, self.n))

    def many(self, polys, t):
        """Flat paint as one part: [([(a, y), ...], key), ...]."""
        return _from(skin(self.r, [([self.at(a, y, t) for a, y in pts], k, self.n) for pts, k in polys]))

    def lines(self, segs, w, t, key):
        """Flat bars [(a0, y0, a1, y1), ...] as one part."""
        out = []
        for a0, y0, a1, y1 in segs:
            d = Vector((a1 - a0, y1 - y0)).normalized() * w / 2
            out.append(([(a0 - d.y, y0 + d.x), (a1 - d.y, y1 + d.x), (a1 + d.y, y1 - d.x), (a0 + d.y, y0 - d.x)], key))
        return self.many(out, t)

    def quad(self, a, y, w, h, t, key):
        return self.poly([(a - w / 2, y - h / 2), (a + w / 2, y - h / 2), (a + w / 2, y + h / 2), (a - w / 2, y + h / 2)], t, key)

    def plate(self, a, y, w, h, t, key):
        return sheet_poly(self.r, [self.at(a - w / 2, y - h / 2), self.at(a + w / 2, y - h / 2), self.at(a + w / 2, y + h / 2),
                                   self.at(a - w / 2, y + h / 2)], t, key, self.n)

    def bar(self, a0, y0, a1, y1, w, key, o=.05, h=None):
        return _from(s(self.r, self.at(a0, y0, o), self.at(a1, y1, o), w, key, h))

    def run(self, a, y, w, h, key="run", d=.03):
        return streak(self.r, self.at(a, y), w, h, key, self.ax, self.sg, d)


def panes(sd, a, y, w, h, nx, ny, g, bar="bottle", lit=0.0, dark=.2, t=.03, barw=.07, base="glass", light="glass_l"):
    """Window: dark glass, some panes lighter, lit or gone, glazing bars in front."""
    sd.quad(a, y, w, h, t, base)
    pw, ph = w / nx, h / ny
    for i in range(nx):
        for j in range(ny):
            q = g.random()
            k = "glow_amber" if q < lit else "soot_d" if q < lit + dark else light if q > .72 else None
            if k:
                sd.quad(a - w / 2 + pw * (i + .5), y - h / 2 + ph * (j + .5), pw - .02, ph - .02, t + .016, k)
    sd.lines([(a - w / 2 + pw * i, y - h / 2, a - w / 2 + pw * i, y + h / 2) for i in range(1, nx)]
             + [(a - w / 2, y - h / 2 + ph * j, a + w / 2, y - h / 2 + ph * j) for j in range(1, ny)], barw, t + .036, bar)


def fan(sd, a, y, R, n, keys, t=.03, r0=0.0, arc=math.pi, start=0.0, rib="brass", ribw=.09):
    """Sunburst window: half a circle of rays."""
    pt = lambda q, w: (a + math.cos(w) * q, y + math.sin(w) * q)
    for i in range(n):
        w0, w1 = start + arc * i / n, start + arc * (i + 1) / n
        k = keys[i % len(keys)]
        sd.poly([pt(r0, w0), pt(R, w0), pt(R, w1)] + ([pt(r0, w1)] if r0 > 0 else []), t, k)
    ws = [start + arc * i / n for i in range(n + 1)]
    sd.lines([(*pt(r0, w), *pt(R, w)) for w in ws], ribw, t + .025, rib)
    sd.lines([(*pt(R, w), *pt(R, e)) for w, e in zip(ws, ws[1:])], ribw * 2, t + .04, rib)


def ivy(sd, spots, seed, size=.78):
    """Leaves on a wall: ragged flakes in three greens, each a little further out."""
    g = random.Random(seed)
    for i, (a, y) in enumerate(spots):
        for j, k in enumerate(("green_d", "green", "green_l")):
            q = size * (1 - .27 * j) * g.uniform(.85, 1.2)
            da, dy = g.uniform(-.12, .12) * j, .1 * j
            pts = []
            for n in range(7):
                w = 2 * math.pi * n / 7 + g.uniform(-.25, .25)
                pts.append((a + da + math.cos(w) * q * g.uniform(.6, 1.1), max(.03, y + dy + math.sin(w) * q * g.uniform(.7, 1.15))))
            sd.poly(pts, .03 + .0095 * (j * 6 + i % 6), k)


def floor_mosaic(r, polys):
    return flat(group(r, "Floor"), polys)


def clock(top, r, cx, cy, side, sg, d, R, live=None):
    """Lit dial on a wall. live: name ending of the turning hands, else they stand at 4:15."""
    sd = Side(top, side, sg, d)
    c(top, R * 1.16, .16, sd.at(cx, cy, .04), "brass", 16, side)
    c(top, R, .1, sd.at(cx, cy, .11), "glow_white", 16, side)
    for i in range(12):
        w = math.pi * i / 6
        q0, u = (.72 if i % 3 == 0 else .82), Vector((math.sin(w), math.cos(w)))
        n = Vector((u.y, -u.x)) * (.055 if i % 3 == 0 else .035) * R
        sd.poly([tuple(Vector((cx, cy)) + u * q * R + n * e) for q, e in ((q0, -1), (.93, -1), (.93, 1), (q0, 1))], .18, "soot_d")
    flip = -1 if (side == "z") == (sg > 0) else 1     # clockwise for whoever looks at the dial

    def hand(name, length, w, o, deg):
        if live is None:
            a = math.radians(deg) * flip
            u = Vector((math.sin(a), math.cos(a)))
            sd.bar(cx - u.x * R * .16, cy - u.y * R * .16, cx + u.x * R * length, cy + u.y * R * length, w, "soot_d", o, .03)
            return
        p = pivot(pivot(r, f"Anim_{name}{live}", sd.at(cx, cy, o)), f"Deco_Roof{live or '_S'}_{name}")
        o_ = s(p, (0, -R * .16, 0), (0, R * length, 0), w, "soot_d", .03) if side == "z" else s(p, (0, -R * .16, 0), (0, R * length, 0), .03, "soot_d", w)
        o_["held"] = True
    hand("Hour", .52, .15 * R, .225, 127.5)
    hand("Minute", .84, .1 * R, .27, 90)
    axle(c(top, R * .1, .2, sd.at(cx, cy, .2), "brass", 6, side))


# ================================================================ the station

def station_floor(r):
    g = random.Random(4)
    X, Z = 15.95, 6.95
    P = [(rect(-2, 2, q * Z, q * 7.95) if q > 0 else rect(-2, 2, q * 7.95, q * Z), "brass_d") for q in (-1, 1)]
    P += frame_band(X, Z, .55, "bottle_d") + frame_band(X - .55, Z - .55, .1, "brass")
    x1, z1 = X - .65, Z - .65                                    # inner field 30.6 x 12.6
    R = z1 - .35
    # ---- medallion: a compass rose of sixteen facetted rays
    pt = lambda k, q: (math.sin(math.pi * k / 16) * q, math.cos(math.pi * k / 16) * q)
    r0, L, S = 1.35, R - .95, R - 2.35
    P += ring(0, .62, 16, lambda i: "brass" if i % 2 else "brass_l") + ring(.62, r0, 16, "burg")
    for k in range(16):
        a, tip = k * 2, (L if k % 2 == 0 else S)
        lit, dim = ("cream_l", "cream_d") if k % 2 == 0 else ("brass_l", "brass_d")
        P += [([pt(a, r0), pt(a - 1, r0), pt(a, tip)], lit), ([pt(a, r0), pt(a, tip), pt(a + 1, r0)], dim)]
        o = pt(a + 1, r0)                                          # dark ground between two rays
        nxt = S if k % 2 == 0 else L
        line = [pt(a, tip)] + ([pt(a, L)] if tip < L else []) + [pt(a + 1, L)] + ([pt(a + 2, L)] if nxt < L else []) + [pt(a + 2, nxt)]
        P += [([o, u, v], "bottle") for u, v in zip(line, line[1:])]
    P += ring(L, L + .14, 32, "brass") + ring(L + .14, R - .12, 32, lambda i: "burg" if i % 2 else "cream") + ring(R - .12, R, 32, "brass")

    def sq(k):
        u = pt(k, 1)
        q = z1 / max(abs(u[0]), abs(u[1]))
        return (u[0] * q, u[1] * q)
    for k in range(32):
        P.append(([pt(k, R), sq(k), sq(k + 1), pt(k + 1, R)], "tile_d" if k // 4 % 2 else "tile"))
    # ---- diamonds in the two wings, some tiles are gone
    a = z1 / 7
    for q in (-1, 1):
        x0, xe = (z1 + .12, x1) if q > 0 else (-x1, -z1 - .12)
        P.append((rect(z1, z1 + .12, -z1, z1) if q > 0 else rect(-z1 - .12, -z1, -z1, z1), "brass"))
        for i in range(-19, 20):
            for j in range(-8, 9):
                if (i + j) % 2:
                    continue
                cx, cz = i * a, j * a
                poly = clip([(cx - a, cz), (cx, cz - a), (cx + a, cz), (cx, cz + a)], x0, xe, -z1, z1)
                if len(poly) < 3:
                    continue
                k = "cream" if i % 2 else ("bottle_l" if (i // 2 + j // 2) % 3 == 0 else "tile")
                w = g.random()
                k = "ballast_d" if w < .035 else {"cream": "cream_d", "tile": "tile_d", "bottle_l": "bottle"}[k] if w < .16 else k
                P.append((poly, k))
    floor_mosaic(r, P)


@prop("Depot_Station", (34, 16, 16), 9000, spins=(("Deco_Roof_S_", "z"), ("Deco_Roof_W_", "x")))
def station(r):
    g = random.Random(11)
    top = group(r, "Deco_Roof")
    HX, HZ, T = 16.4, 7.4, .5                     # outer faces and thickness of the walls
    station_floor(r)
    BAYS = ((4.75, 3.5), (9.25, 3.5), (13.55, 3.1))     # windows of half a long wall: middle, width
    PIERS = (7.0, 11.5)
    for q in (-1, 1):                              # ---- long walls, gate in the middle
        out, ins = Side(r, "z", q, HZ), Side(r, "z", -q, -(HZ - T))
        for e in (-1, 1):
            bx(r, (13.3, 1.1, T), (e * 9.2, .55, q * (HZ - T / 2)), "cream")                   # below the windows
            out.box(e * 9.2, .3, 13.2, .6, .12, "bottle_d")
            if q > 0:                                                                           # dado; the camera never sees the -z wall from inside
                ins.box(e * 9.2, .3, 13.2, .6, .1, "bottle")
                ins.box(e * 9.2, 1.13, 13.2, .12, .16, "brass_d", -.02)
            out.box(e * 9.2, 1.13, 13.2, .12, .2, "cream_l", -.02)
            b(r, (1.0, 3.98, .95), (e * 2.52, 1.99, q * 7.27), "cream_l", bevel=.04)             # jamb of the gate
            for d, sd in ((1, out), (-1, ins))[:1 + (q > 0)]:
                sd.box(e * 2.52, 2.2, .18, 3.0, .1, "brass", .325 if d > 0 else -.06)
            for x in PIERS:
                b(r, (1.0, 3.98, .8), (e * x, 1.99, q * 7.25), "cream", bevel=.04)
                out.box(e * x, 2.4, .14, 3.1, .08, "brass_d", .23)
                if q > 0:
                    ins.box(e * x, 2.2, .14, 3.3, .08, "brass_d", .03)
            for x, w in BAYS:
                bx(r, (w + .3, 2.9, .14), (e * x, 2.5, q * (HZ - .25)), "glass")
                for sd, o in ((out, -.17), (ins, -.17))[:1 + (q > 0)]:
                    w2 = Side(r, "z", sd.sg, sd.d + o)
                    for i in range(3):
                        for j in range(2):
                            if g.random() < .5:
                                w2.quad(e * x + (i - 1) * w / 3, 1.9 + j * 1.4, w / 3 - .1, 1.34, .03, g.choice(("glass_l", "glass_l", "soot_d", "tile_d")))
                    w2.lines([(e * x + i * w / 6, 1.1, e * x + i * w / 6, 3.95) for i in (-1, 1)]
                             + [(e * x - w / 2, 2.6, e * x + w / 2, 2.6)], .1, .05, "bottle")
            col(r, "Wall", (14.4, 4, .95), (e * 9.2, 2, q * 7.2))
            # leaves of the gate, folded back into the hall
            bx(r, (.1, 3.5, 1.7), (e * 2.14, 1.79, q * 5.98), "bottle")
            for y in (1.0, 2.6):
                bx(r, (.16, 1.2, 1.3), (e * 2.14, y, q * 5.98), "brass_d")
                bx(r, (.2, 1.04, 1.14), (e * 2.14, y, q * 5.98), "glass_l" if y > 2 else "bottle_d")
            col(r, "GateLeaf", (.24, 3.6, 1.75), (e * 2.14, 1.8, q * 5.98))
    for q in (-1, 1):                              # ---- short walls
        out, ins = Side(r, "x", q, HX), Side(r, "x", -q, -(HX - T))
        bx(r, (T, 1.1, 14.0), (q * (HX - T / 2), .55, 0), "cream")
        out.box(0, .3, 13.4, .6, .12, "bottle_d")
        out.box(0, 1.13, 13.4, .12, .2, "cream_l", -.02)
        for z in (-6.95, 6.95):
            b(r, (1.3, 3.98, 1.3), (q * 15.95, 1.99, z), "cream_l", bevel=.04)
        for z in (-2.3, 2.3):
            b(r, (.8, 3.98, 1.0), (q * 16.25, 1.99, z), "cream", bevel=.04)
            out.box(z, 2.4, .14, 3.1, .08, "brass_d", .23)
        for z, w in ((-4.63, 3.7), (0, 3.6), (4.63, 3.7)):
            bx(r, (.14, 2.9, w + .3), (q * (HX - .25), 2.5, z), "glass" if q < 0 else "cream_d")
            w2 = Side(r, "x", q, HX - .17)
            panes(w2, z, 2.54, w, 2.86, 3, 2, g, barw=.1, dark=.18)
        col(r, "Side", (.95, 4, 14.8), (q * 16.1, 2, 0))
        if q < 0:
            continue
        # the three counters of the ticket hall
        for z in (-4.63, 0, 4.63):
            w3 = Side(r, "x", -1, -15.92)
            w3.box(z, .52, 3.5, 1.04, .5, "bottle")
            for i in range(5):
                w3.box(z - 1.36 + i * .68, .54, .12, .8, .06, "brass_d", .44)
            w3.box(z, 1.1, 3.64, .16, .72, "cream_l", -.03)
            w3.quad(z, 2.3, 3.1, 2.2, .06, "burg_d")
            w3.box(z, 3.62, 3.64, .6, .42, "bottle_d", -.03)                       # board over the counter
            w3.box(z, 3.62, 3.2, .34, .08, "cream", .36)
            for i in range(7):
                w3.bar(z - 1.35 + i * .45, 1.14, z - 1.35 + i * .45, 3.4, .06, "brass", .3)
            w3.bar(z - 1.6, 2.35, z + 1.6, 2.35, .07, "brass", .31)
            for e in (-1, 1):
                w3.box(z + e * 1.69, 2.28, .24, 2.3, .4, "cream_l", -.03)
            w3.quad(z + .45, 1.75, .8, 1.0, .1, "soot_d")
        col(r, "Counter", (.75, 1.3, 13.4), (15.6, .65, 0))

    # ---- eight columns: bottle green marble with brass rings, and two balustrades
    for x in (-10.2, -5.9, 5.9, 10.2):
        for z in (-4.7, 4.7):
            c(r, .5, .5, (x, .25, z), "soot", 8)
            c(r, .36, 3.3, (x, 2.1, z), "bottle_l bottle bottle_l", 8, tone=lambda f: f.index % 2, caps=False)
            c(r, .44, .14, (x, .56, z), "brass", 8)
            c(r, .42, .12, (x, 3.6, z), "brass", 8)
            c(r, .44, .32, (x, 3.8, z), "cream_l", 8, r2=.6)
            col(r, "Column", (.85, 4, .85), (x, 2, z))
    for e in (-1, 1):
        for q in (-1, 1):
            x, z0, z1 = e * 10.2, q * 2.35, q * 4.25
            bx(r, (.34, .16, 1.9), (x, .09, (z0 + z1) / 2), "cream_d")
            bx(r, (.3, .14, 1.95), (x, .98, (z0 + z1) / 2), "brass")
            for i in range(4):
                c(r, .13, .8, (x, .55, z0 + (z1 - z0) * (i + .7) / 4.6), "cream_l", 4, r2=.08, caps=False)
            b(r, (.5, 1.2, .5), (x, .6, z0), "cream_l", bevel=.04)
            c(r, .07, .5, (x, 1.42, z0), "brass_d", 6)
            bev.blob("p", (.2, .2, .2), (x, 1.78, z0), m("glow_amber"), r, seed=1, subdiv=1, jit=0)
            point(r, "Light", (x, 1.8, z0))
            col(r, "Balustrade", (.5, 1.2, 2.3), (x, .6, q * 3.2))

    # ================ everything above four metres
    U1 = 7.5
    bx(top, (32.7, U1 - 3.9, 14.7), (0, (U1 + 3.9) / 2, 0), "cream")
    for q in (-1, 1):
        up = Side(top, "z", q, 7.35)
        up.box(0, 4.12, 31.4, .3, .3, "cream_l")
        up.box(0, 4.33, 31.4, .09, .22, "brass")
        for e in (-1, 1):
            for x, w in ((5.6, 1.9),) + BAYS[1:]:
                panes(up, e * x, 5.6, w - .3, 2.3, 3 if w > 2 else 2, 2, g, lit=.05, dark=.14, barw=.09)
                up.box(e * x, 7.02, w - .1, .36, .13, "burg")
                up.poly([(e * x - .5, 7.02), (e * x, 6.9), (e * x + .5, 7.02), (e * x, 7.14)], .12, "brass_l")
                up.run(e * x + g.uniform(-1, 1) * w * .3, 4.44, g.uniform(.3, .6), g.uniform(.5, .9), "tile_d")
            for x in PIERS:
                up.box(e * x, 5.93, 1.06, 4.1, .45, "cream_l")
                up.box(e * x, 5.95, .22, 3.7, .1, "bottle", .39)
                up.box(e * x, 8.04, 1.14, .3, .62, "cream_l", -.07)
                up.box(e * x, 8.25, .8, .16, .44, "brass", 0)
        up.box(0, 7.52, 31.4, .34, .52, "cream_l", -.05)
    for q in (-1, 1):
        up = Side(top, "x", q, 16.35)
        up.box(0, 4.12, 13.4, .3, .3, "cream_l")
        up.box(0, 4.33, 13.4, .09, .22, "brass")
        up.box(0, 7.52, 13.4, .34, .42, "cream_l", -.05)
        for z in (-4.75, 4.75):
            panes(up, z, 5.6, 2.9, 2.3, 3, 2, g, lit=.05, dark=.14, barw=.09)
            up.box(z, 7.02, 3.1, .36, .13, "burg")
            up.poly([(z - .5, 7.02), (z, 6.9), (z + .5, 7.02), (z, 7.14)], .12, "brass_l")
        # stepped gable in the middle of the short side, with a tall window
        up.box(0, 6.55, 5.8, 5.0, 1.2, "cream_l", -.8)
        up.box(0, 9.3, 4.4, .6, 1.0, "cream", -.78)
        up.box(0, 9.8, 3.0, .5, .8, "bottle", -.76)
        up.box(0, 10.08, 3.2, .1, .9, "brass", -.8)
        gb = Side(top, "x", q, 16.75)
        for e in (-1, 1):
            gb.box(e * 2.35, 6.3, .5, 4.4, .1, "bottle")
        for i, (z, h) in enumerate(((-1.35, 2.6), (0, 3.5), (1.35, 2.6))):
            panes(gb, z, 4.75 + h / 2, 1.0, h, 1, 3 if h < 3 else 4, g, lit=.1, dark=.1, barw=.08)
            gb.box(z, 4.95 + h, 1.2, .2, .14, "brass")
    # corner pavilions
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(top, (1.9, 4.75, 1.9), (ex * 15.75, 6.25, ez * 6.75), "cream_l")
            b(top, (1.4, .5, 1.4), (ex * 15.75, 8.85, ez * 6.75), "cream", bevel=0)
            b(top, (1.1, .6, 1.1), (ex * 15.75, 9.35, ez * 6.75), "bottle", bevel=0, taper=.5)
            c(top, .06, .7, (ex * 15.75, 9.9, ez * 6.75), "brass", 5)
            for sd, a in ((Side(top, "x", ex, 16.7), ez * 6.75), (Side(top, "z", ez, 7.7), ex * 15.75)):
                sd.box(a, 6.3, .5, 3.7, .09, "bottle")
                sd.box(a, 8.3, .6, .12, .1, "brass")
    # flat roof with its parapet: tar strips, two old puddles of moss
    flat(top, [(rect(-15.9 + i * 3.18, -15.9 + (i + 1) * 3.18, -7.2, 7.2), "soot_l" if i % 2 else "ballast_d") for i in range(10)], 7.72)
    # ---- glass vault along the hall
    A, H, N, L1, n = 5.0, 2.3, 8, 14.6, 14
    vp = lambda i, k=1.0: (math.cos(math.pi * i / N) * A * k, 8.02 + math.sin(math.pi * i / N) * H * k)
    for e in (-1, 1):
        bx(top, (29.6, .42, .36), (0, 7.86, e * A), "cream_l")
        bx(top, (.34, .4, 9.9), (e * (L1 + .02), 7.86, 0), "cream_l")
    v, f, tn = [], [], []
    for k in range(n + 1):
        for i in range(N + 1):
            z, y = vp(i)
            v.append((-L1 + 2 * L1 * k / n, y, z))
    for k in range(n):
        for i in range(N):
            a, w = k * (N + 1) + i, g.random()
            f.append([a, a + 1, a + N + 2, a + N + 1])
            hi = min(i, N - 1 - i)                    # rows from the gutter to the ridge catch more and more sky
            tn.append(3 if w < .08 else 4 if w < .13 else ((0, 0, 1, 2) if w > .72 else (0, 1, 1, 1))[hi])
    for k in (0, n):
        f.append([k * (N + 1) + i for i in range(N + 1)])
        tn.append(0)
    mesh(top, v, f, "glass glass_l tile soot_d bottle_l", tn)
    bars = []
    for k in range(0, n + 1):
        x, wide = -L1 + 2 * L1 * k / n, k % 2 == 0
        for i in range(N):
            w, up_ = (.13, 1.03) if wide else (.045, 1.006)
            (z0, y0), (z1, y1), (z2, y2), (z3, y3) = vp(i, up_), vp(i + 1, up_), vp(i + 1, .98), vp(i, .98)
            look = (0, math.sin(math.pi * (i + .5) / N), math.cos(math.pi * (i + .5) / N))
            bars.append(([(x - w, y0, z0), (x + w, y0, z0), (x + w, y1, z1), (x - w, y1, z1)], "bottle", look))
            for e in (-1, 1) if wide else ():
                bars.append(([(x + e * w, y0, z0), (x + e * w, y1, z1), (x + e * w, y2, z2), (x + e * w, y3, z3)], "bottle", (e, 0, 0)))
    skin(top, bars)
    for i in (2, 6):
        z, y = vp(i, 1.01)
        s(top, (-L1 - .05, y, z), (L1 + .05, y, z), .13, "bottle", .14)
    bx(top, (2 * L1 + .08, .3, .5), (0, 8.02 + H + .06, 0), "bottle")
    bx(top, (2 * L1 + .2, .1, .3), (0, 8.02 + H + .24, 0), "brass")
    for e in (-1, 1):
        sd = Side(top, "x", e, L1)
        sd.lines([(0, 8.06, *vp(i, .98)) for i in range(1, N)], .11, .16, "bottle")

    # ---- portal towards the platform (-z) and towards the town (+z)
    for q in (-1, 1):
        w = 4.3
        bx(top, (2 * w, 5.1, 1.5), (0, 6.48, q * 7.0), "cream_l")
        b(top, (2 * w - 1.6, .75, 1.2), (0, 9.33, q * 6.95), "cream", bevel=.04)
        bx(top, (2 * w - 3.4, .5, .9), (0, 9.9, q * 6.9), "bottle")
        bx(top, (2 * w - 3.2, .1, 1.0), (0, 10.18, q * 6.9), "brass")
        for e in (-1, 1):
            for i, h in enumerate((5.0, 4.3)):
                bx(top, (.34, h, .3), (e * (w - .35 - i * .62), 4.0 + h / 2, q * 7.85), "bottle" if i else "cream")
            bx(top, (.76, .16, .8), (e * (w - .4), 9.1, q * 7.4), "brass")
        pf = Side(top, "z", q, 7.75)
        fan(pf, 0, 4.62, 2.45, 9, ("glass", "glow_amber", "glass_l", "glass", "soot_d", "glass_l", "glass", "glow_amber", "glass"), r0=.55)
        pf.box(0, 4.42, 6.6, .3, .58, "cream")
        pf.box(0, 4.42, 6.7, .1, .64, "brass")
        pf.box(0, 7.86, 6.7, 1.0, .16, "bottle_d")
        for y in (7.34, 8.38):
            pf.box(0, y, 6.5, .08, .21, "brass")
        sign(top, "TUNGELHEIM", (0, 7.52, q * 7.88), .42, "brass_l", q, .12, 1.5)

    # ---- the clock tower
    TZ, W = 4.6, 1.95
    b(top, (6.4, 2.4, 5.0), (0, 8.75, TZ + .2), "cream", bevel=.05)
    b(top, (5.1, .9, 4.6), (0, 10.3, TZ + .1), "cream_l", bevel=.05)
    b(top, (2 * W, 3.7, 2 * W), (0, 12.3, TZ), "cream", bevel=.04)
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(top, (.6, 3.7, .6), (ex * (W - .08), 12.4, TZ + ez * (W - .08)), "bottle")
            bx(top, (.72, .16, .72), (ex * (W - .08), 14.3, TZ + ez * (W - .08)), "brass")
    bx(top, (2 * W - .4, .5, 2 * W - .4), (0, 14.3, TZ), "burg")
    bx(top, (2.9, .5, 2.9), (0, 14.7, TZ), "bottle")
    b(top, (2.1, .55, 2.1), (0, 15.15, TZ), "bottle_l", bevel=0, taper=.55)
    c(top, .1, .7, (0, 15.65, TZ), "brass", 6, r2=.02)
    for side, sg, live in (("z", -1, ""), ("x", -1, "_W"), ("z", 1, None), ("x", 1, None)):
        d = W if side == "x" else (W - TZ if sg < 0 else W + TZ)
        clock(top, r, 0 if side == "z" else TZ, 12.42, side, sg, d, 1.28, live)
    # ivy has found the south west corner
    ivy(Side(r, "z", -1, 7.9), [(-15.9, .5), (-15.4, 1.3), (-15.8, 2.2), (-14.8, .7), (-15.6, 3.1), (-13.9, .5)], 3)
    ivy(Side(top, "z", -1, 7.85), [(-15.9, 4.7), (-15.5, 5.5), (-16.0, 6.3), (-15.3, 7.1), (-14.7, 4.6)], 4)
    ivy(Side(r, "x", -1, 16.6), [(-6.8, .6), (-6.3, 1.5), (-6.9, 2.4), (-5.5, .7), (-6.5, 3.3)], 5)
    ivy(Side(top, "x", -1, 16.85), [(-6.9, 4.6), (-6.4, 5.4), (-6.8, 6.4)], 6)


# ================================================================ platform

@prop("Depot_TrainShed", (24, 9, 14), 1650)
def train_shed(r):
    """Ribs and purlins of a glass roof, most panes are gone: from above the platform shows through. Stands in a row along x."""
    g = random.Random(21)
    ZS, N = 6.72, 10
    arc = lambda i, k=0.0: (-math.cos(math.pi * i / N) * (ZS + k), 5.35 + math.sin(math.pi * i / N) * (3.25 + k))
    out = lambda i: (0, math.sin(math.pi * i / N) / 3.25, -math.cos(math.pi * i / N) / ZS)
    RIBS = (-9, -3, 3, 9)
    F = []
    for x in RIBS:
        for i in range(N):
            (z0, y0), (z1, y1), (z2, y2), (z3, y3) = arc(i, .1), arc(i + 1, .1), arc(i + 1, -.26), arc(i, -.26)
            k = "bottle" if i not in (0, N - 1) else "bottle_d"
            F.append(([(x - .13, y0, z0), (x + .13, y0, z0), (x + .13, y1, z1), (x - .13, y1, z1)], "bottle_l", out(i + .5)))
            F += [([(x + e * .13, y0, z0), (x + e * .13, y1, z1), (x + e * .13, y2, z2), (x + e * .13, y3, z3)], k, (e, 0, 0)) for e in (-1, 1)]
        for e in (-1, 1):
            z = e * 6.45
            b(r, (.85, .5, .85), (x, .25, z), "ballast_l", bevel=0)
            c(r, .25, 4.6, (x, 2.75, z), "bottle_l bottle", 6, r2=.19, tone=lambda f: f.index % 2, caps=False)
            c(r, .34, .2, (x, .57, z), "brass", 6)
            c(r, .24, .34, (x, 4.95, z), "brass", 6, r2=.42)
            # fan of three struts from the column into the arch
            for dz, dy, w in ((-.7, 1.35, .1), (-1.7, 1.7, .13)):
                s(r, (x, 4.7, z), (x, 4.95 + dy, z + e * dz), w, "bottle")
            col(r, "Column", (.7, 4, .7), (x, 2, z))
        s(r, (x, 5.9, -6.4), (x, 5.9, 6.4), .06, "brass_d")
        for z in (-2.4, 2.4):
            s(r, (x, 5.9, z), (x, 8.1, z), .05, "brass_d")
    skin(r, F)
    for e in (-1, 1):                                       # gutters with a scalloped valance
        bx(r, (24, .32, .34), (0, 5.4, e * 6.78), "burg")
        bx(r, (23.975, .08, .44), (0, 5.59, e * 6.78), "brass")
        for i in range(12):
            a = -11 + i * 2
            sheet_poly(r, [(a - .9, 5.3, e * 6.9), (a + .9, 5.3, e * 6.9), (a + .6, 5.0, e * 6.9), (a - .6, 5.0, e * 6.9)], .03,
                       "cream" if i % 2 else "burg_d", (0, 0, e), True)
    for i in (1, 2, 3, 7, 8, 9):
        z, y = arc(i, .02)
        s(r, (-12, y, z), (12, y, z), .1, "bottle", .12)
    z, y = arc(5)
    bx(r, (24, .22, .8), (0, 8.68, 0), "bottle")           # ridge with vents
    bx(r, (23.975, .16, .36), (0, 8.84, 0), "burg")
    bx(r, (23.95, .12, .16), (0, 8.94, 0), "brass")
    P = []                                                   # what is left of the glass, seen from both sides
    for i in range(N):
        if i in (4, 5):
            continue
        for k in range(12):
            x0 = -12 + k * 2
            chance = {0: .62, 9: .62, 1: .4, 8: .4}.get(i, .2)
            if g.random() > chance:
                continue
            (z0, y0), (z1, y1) = arc(i, .03), arc(i + 1, .03)
            q = [(x0 + .1, y0, z0), (x0 + 1.9, y0, z0), (x0 + 1.9, y1, z1), (x0 + .1, y1, z1)]
            w = g.random()
            if w > .75:                                      # a broken one
                q = [q[0], q[1], tuple(Vector(q[1]).lerp(Vector(q[2]), g.uniform(.3, .8))), tuple(Vector(q[0]).lerp(Vector(q[3]), g.uniform(.2, 1)))]
            key = g.choice(("glass_l", "glass_l", "tile", "bottle_l", "glass"))
            n = out(i + .5)
            P += [(q, key, n), ([(a, y_ - .02, z_) for a, y_, z_ in q], "glass", tuple(-v for v in n))]
    skin(r, P)
    for x in (-3, 9):                                        # globe lamps over the platform
        s(r, (x, 5.89, 2.6), (x, 4.75, 2.6), .09, "brass")
        c(r, .3, .1, (x, 4.78, 2.6), "brass", 8, r2=.12)
        o = bev.blob("p", (.26, .26, .26), (x, 4.55, 2.6), m("glow_amber"), r, seed=1, subdiv=1, jit=0)
        point(r, "Light", (x, 4.5, 2.6))


def deck_strips(x0, x1, y=None):
    """Kerb stones and the brass line of both platform edges: [(rect, key)] over the length x0..x1."""
    out, n = [], round((x1 - x0) / 1.5)
    w = (x1 - x0) / n
    for e in (-1, 1):
        for i in range(n):
            a = x0 + i * w
            out.append((rect(a, a + w, e * 3.1, e * 2.6), "cream" if i % 2 else "cream_l"))
        out.append((rect(x0, x1, e * 2.6, e * 2.46), "brass_l"))
    return out


@prop("Depot_Platform", (12, 1, 6.2), 420)
def platform(r):
    """Joins its neighbours along x. Both long edges are alike."""
    g = random.Random(5)
    P = deck_strips(-6, 6)
    w, d = 1.2, 4.92 / 4
    for i in range(10):
        for j in range(4):
            x, z = -6 + i * w, -2.46 + j * d
            q = g.random()
            k = "tile" if (i + j) % 2 else "tile_d"
            if (i % 5, j) in ((2, 1), (2, 2)):               # a bottle green lozenge every six metres
                k = None
            elif q < .05:
                k = "ballast_d"
            elif q < .14:
                k = "cream_d"
            if k:
                P.append((rect(x, x + w, z, z + d), k))
    for cx in (-3, 3):
        P.append(([(cx - .6, 0), (cx, -d), (cx + .6, 0), (cx, d)], "bottle"))
        P += [([(cx + a * .6, 0), (cx, q * d), (cx + a * .6, q * d)], "cream") for a in (-1, 1) for q in (-1, 1)]
    flat(r, P, 1.0)
    F = []
    for e in (-1, 1):
        F += [([(-6, .82, e * 3.1), (6, .82, e * 3.1), (6, 1, e * 3.1), (-6, 1, e * 3.1)], "cream_l", (0, 0, e)),
              ([(-6, .82, e * 3.1), (6, .82, e * 3.1), (6, .82, e * 2.95), (-6, .82, e * 2.95)], "cream_d", (0, -1, 0)),
              ([(-6, .82, e * 2.95), (6, .82, e * 2.95), (6, 0, e * 2.95), (-6, 0, e * 2.95)], "brick", (0, 0, e)),
              ([(e * 6, 0, -2.95), (e * 6, 0, 2.95), (e * 6, .99, 2.95), (e * 6, .99, -2.95)], "brick_d", (e, 0, 0))]
    skin(r, F)
    for e in (-1, 1):
        sd = Side(r, "z", e, 2.95)
        sd.many([([(x - .55, .1), (x + .55, .1), (x + .55, .5), (x + .3, .68), (x - .3, .68), (x - .55, .5)], "soot_d") for x in (-4, 0, 4)], .015)
        for x in (-6 + .24, -2, 2, 6 - .24):
            sd.box(x, .4, .44, .8, .12, "brick_l")
    col(r, "Platform", (12, 1, 6.2), (0, .5, 0))


@prop("Depot_PlatformRamp", (3, 1, 6.2), 260)
def platform_ramp(r):
    """High end at -x (1 m), foot at +x. Turned by 180 degrees it closes the other end."""
    h = lambda x: (1.5 - x) / 3
    F = []

    def top(x0, x1, z0, z1, key, up=0.0):
        F.append(([(x0, h(x0) + up, z0), (x1, h(x1) + up, z0), (x1, h(x1) + up, z1), (x0, h(x0) + up, z1)], key, (0, 1, 0)))
    for i in range(6):
        a = -1.5 + i * .5
        for e in (-1, 1):
            top(a, a + .5, e * 3.1, e * 2.6, "cream" if i % 2 else "cream_l")
        top(a, a + .36, -2.46, 2.46, "tile_d")
        top(a + .36, a + .5, -2.46, 2.46, "ballast_d")
    for e in (-1, 1):
        top(-1.5, 1.5, e * 2.6, e * 2.46, "brass_l")
        F += [([(-1.5, 0, e * 3.1), (1.5, 0, e * 3.1), (-1.5, 1, e * 3.1)], "brick", (0, 0, e))]
    F.append(([(-1.5, 0, -3.1), (-1.5, 0, 3.1), (-1.5, .99, 3.1), (-1.5, .99, -3.1)], "brick_d", (-1, 0, 0)))
    skin(r, F)
    a = math.degrees(math.atan2(1, 3))
    bev.box("COL_Ramp", (3.162, .3, 6.2), (-.0474, .3577, 0), m("conc"), r, bevel=0, rot=(0, 0, -a))
    col(r, "RampBase", (1.1, .6, 6.2), (-.95, .3, 0))


# ================================================================ roundhouse

ARENA, DEPTH, HALF = 19.0, 15.0, math.pi / 14               # DepotPlan: ArenaRadius, StallDepth, half of StallAngle's step


def half_width(z):
    """Half the width of a stall z metres behind its gate: the neighbour starts exactly there."""
    return (ARENA + z) * math.tan(HALF)


@prop("Depot_Roundhouse_Stall", (15.5, 10, 15.5), 1500, centre=False, spins=())
def stall(r):
    """Origin = foot of the gate, gate looks to -z (the turntable), the wedge opens to +z. Doors open outwards: L +100, R -100."""
    g = random.Random(31)
    hw = lambda z, k=0.0: half_width(z) - .003 - k
    PROF = [(0, 6.7), (5.0, 7.15), (9.6, 7.15), (DEPTH, 5.5)]                       # height of the roof edge along the depth

    def ty(z):
        for (z0, y0), (z1, y1) in zip(PROF, PROF[1:]):
            if z <= z1 + 1e-6:
                return y0 + (y1 - y0) * (z - z0) / (z1 - z0)
    floor_mosaic(r, [([(-hw(z0), z0), (hw(z0), z0), (hw(z1), z1), (-hw(z1), z1)], k)
                     for z0, z1, k in ((0, 5, "ballast"), (5, 10, "ballast_d"), (10, 14.9, "ballast"))])
    # ---- fire walls: inner side, coping, and the outer side as a mosaic of bays (only the two ends of the row show it)
    F = []
    bays = [0, 3.75, 7.5, 11.25, DEPTH]
    for e in (-1, 1):
        n = (e, 0, -.2282)
        at = lambda z, y, k=0.0: (e * hw(z, k), y, z)
        for z0, z1 in zip(bays, bays[1:]):
            a, d = z0 + .3, z1 - .3
            u, v, y0, y1 = a + .55, d - .55, 1.7, 4.4
            quad = lambda za, zb, ya, yb, key: F.append(([at(za, ya), at(zb, ya), at(zb, yb), at(za, yb)], key, n))
            for p0, p1 in ((z0, a), (d, z1)):
                F.append(([at(p0, 0), at(p1, 0), at(p1, ty(p1)), at(p0, ty(p0))], "cream_d", n))
            quad(a, d, 0, .8, "ballast_d")
            quad(a, d, .8, y0, "brick")
            quad(a, u, y0, y1, "brick")
            quad(v, d, y0, y1, "brick")
            line = [z for z, _ in PROF if a < z < d]
            F.append(([at(a, y1), at(d, y1), at(d, ty(d))] + [at(z, ty(z)) for z in reversed(line)] + [at(a, ty(a))], "brick_l", n))
            for i in range(2):
                for j in range(3):
                    p, q = u + (v - u) * i / 2, y0 + (y1 - y0) * j / 3
                    quad(p, p + (v - u) / 2, q, q + (y1 - y0) / 3, "glass_l" if (i + j) % 3 == 0 else "soot_d" if (i, j) == (1, 1) else "glass")
        for (z0, y0), (z1, y1) in zip(PROF, PROF[1:]):                              # coping and the side towards the roof
            F += [([at(z0, y0), at(z1, y1), at(z1, y1, .34), at(z0, y0, .34)], "cream_d", (0, 1, 0)),
                  ([at(z0, y0, .34), at(z1, y1, .34), at(z1, y1 - .6, .34), at(z0, y0 - .6, .34)], "brick_d", (-e, 0, 0))]
        F.append(([at(.5, 0, .34), at(14.7, 0, .34), at(14.7, 5.2, .34), at(.5, 6.2, .34)], "brick_d", (-e, 0, 0)))
        L = DEPTH / math.cos(HALF)
        w = Vector((e * math.sin(HALF), 0, math.cos(HALF)))
        mid = Vector((e * hw(0), 0, 0)) + w * L / 2 - Vector((e * math.cos(HALF), 0, -math.sin(HALF))) * .2
        col(r, "Side", (.4, 4.5, L), (mid.x, 2.25, mid.z), e * math.degrees(HALF))
        col(r, "Pier", (1.75, 4.5, .6), (e * 3.4, 2.25, .32))
    # ---- roof sheets, radial, some of them rusty
    n = 8
    for (z0, y0), (z1, y1), dy in ((PROF[0], PROF[1], .22), (PROF[1], PROF[2], .22), (PROF[2], PROF[3], .22)):
        if z0 == 5.0:
            z0, z1 = 4.9, 9.7
        for i in range(n):
            t0, t1 = -1 + 2 * i / n, -1 + 2 * (i + 1) / n
            q = g.random()
            k = "rust_d" if q < .06 else "bottle_l" if q < .14 else ("bottle", "soot_l")[i % 2]
            F.append(([(hw(z0, .3) * t0, y0 - dy, z0), (hw(z0, .3) * t1, y0 - dy, z0), (hw(z1, .3) * t1, y1 - dy, z1), (hw(z1, .3) * t0, y1 - dy, z1)], k, (0, 1, 0)))
    F.append(([(-hw(.5, .3), 6.2, .5), (hw(.5, .3), 6.2, .5), (hw(14.8, .3), 5.15, 14.8), (-hw(14.8, .3), 5.15, 14.8)], "soot_d", (0, -1, 0)))
    # back wall
    z = DEPTH
    F += [([(-hw(z), 0, z), (hw(z), 0, z), (hw(z), .8, z), (-hw(z), .8, z)], "ballast_d", (0, 0, 1)),
          ([(-hw(z), .8, z), (hw(z), .8, z), (hw(z), 5.5, z), (-hw(z), 5.5, z)], "brick", (0, 0, 1)),
          ([(-hw(z), 5.5, z), (hw(z), 5.5, z), (hw(z - .4), 5.62, z - .4), (-hw(z - .4), 5.62, z - .4)], "cream_d", (0, 1, .1)),
          ([(-hw(z - .4), 0, z - .4), (hw(z - .4), 0, z - .4), (hw(z - .4), 5.62, z - .4), (-hw(z - .4), 5.62, z - .4)], "brick_d", (0, 0, -1))]
    skin(r, F)
    back, ins = Side(r, "z", 1, DEPTH), Side(r, "z", -1, -(DEPTH - .4))
    for x in (-4.6, 0, 4.6):
        for sd, lit in ((back, 0), (ins, .2)):
            panes(sd, x, 3.0, 2.4, 2.8, 2, 3, g, lit=lit, dark=.15, barw=.1)
    col(r, "Back", (15.2, 4.5, .5), (0, 2.25, DEPTH - .25))
    # ---- front: two brick piers, a stepped cream parapet, half a sun over the gate
    for e in (-1, 1):
        foot = [(e * 2.5, 0), (e * hw(0, .012), 0), (e * hw(.6, .012), .6), (e * 2.5, .6)]
        extr(r, foot, 0, 6.95, "brick")
        fs = Side(r, "z", -1, 0)
        fs.box(e * 3.42, .45, 1.8, .9, .1, "ballast_d")
        fs.box(e * 2.74, 2.75, .46, 4.6, .16, "cream_l")
        fs.box(e * 3.62, 3.2, .3, 4.0, .08, "brass_d")
        extr(r, [(e * 2.4, -.12), (e * hw(-.12), -.12), (e * hw(.7), .7), (e * 2.4, .7)], 6.9, 7.2, "cream_l")
    bx(r, (5.4, 2.33, .64), (0, 6.05, .3), "cream")
    bx(r, (5.7, .3, .84), (0, 5.02, .3), "cream_l")
    bx(r, (5.72, .1, .92), (0, 5.02, .3), "brass")
    bx(r, (3.4, 1.05, .7), (0, 7.6, .3), "cream_l")
    bx(r, (2.3, .3, .62), (0, 8.2, .3), "bottle")
    bx(r, (2.5, .1, .78), (0, 8.38, .3), "brass")
    c(r, .5, .14, (0, 7.55, -.08), "brass", 12, "z")                              # plate for the number of the gate
    c(r, .42, .08, (0, 7.55, -.13), "bottle_d", 12, "z")
    point(r, "Number", (0, 7.55, -.2))
    fan(Side(r, "z", -1, .02), 0, 5.2, 1.6, 7, ("glass", "glass_l", "soot_d", "glass", "soot_d", "glass_l", "glass"), r0=.4, ribw=.08)
    c(r, .3, .34, (0, 5.32, -.12), "brass", 8, "z")                               # signal lamp, lit by the game
    c(r, .2, .12, (0, 5.32, -.32), "burg_l", 8, "z")
    point(r, "Light_Gate", (0, 5.32, -.5))
    # ---- monitor with a band of windows, smoke stack
    m0, m1, k0 = 5.2, 9.2, 1.6
    foot = [(-hw(m0, k0), m0), (hw(m0, k0), m0), (hw(m1, k0), m1), (-hw(m1, k0), m1)]
    extr(r, foot, 6.7, 8.3, "cream_d")
    over = [(-hw(m0, k0 - .3), m0 - .35), (hw(m0, k0 - .3), m0 - .35), (hw(m1, k0 - .3), m1 + .35), (-hw(m1, k0 - .3), m1 + .35)]
    extr(r, over, 8.24, 8.44, "bottle_l")
    skin(r, [([(hw(a, k0 + .5) * t0, 8.47, a), (hw(a, k0 + .5) * t1, 8.47, a), (hw(d, k0 + .5) * t1, 8.47, d), (hw(d, k0 + .5) * t0, 8.47, d)],
              ("glass_l", "glass", "glass_l", "tile_d", "glass", "soot_d")[(i + 2 * j) % 6], (0, 1, 0))
             for j, (a, d) in enumerate(((m0 + .3, m0 + 1.35), (m1 - 1.35, m1 - .3))) for i in range(6)
             for t0, t1 in ((-1 + i / 3 + .03, -1 + (i + 1) / 3 - .03),)])
    panes(Side(r, "z", -1, -m0), 0, 7.68, 7.2, .9, 6, 1, g, lit=.3, dark=.15, barw=.12)
    panes(Side(r, "z", 1, m1), 0, 7.68, 8.8, .9, 6, 1, g, dark=.15, barw=.12)
    c(r, .75, .3, (0, 8.6, 7.2), "soot", 8)
    c(r, .5, 1.1, (0, 9.2, 7.2), "soot_l", 8, r2=.42)
    c(r, .52, .12, (0, 9.35, 7.2), "brass", 8)
    c(r, .72, .28, (0, 9.86, 7.2), "soot", 8, r2=.16)
    # ---- track and pit inside
    for e in (-1, 1):
        bx(r, (.09, .16, 14.2), (e * .72, .08, 7.2), "steel")
    flat(r, [(rect(-.55, .55, 2.5, 13), "soot_d")], .04)
    # ---- the two leaves
    for e, nm in ((-1, "L"), (1, "R")):
        p = pivot(r, "Anim_Door_" + nm, (e * 2.46, 0, .2))
        x = -e * 1.225
        bx(p, (2.43, 4.72, .12), (x, 2.42, 0), "bottle")
        for q in (-1, 1):
            sd = Side(p, "z", q, .06)
            for y in (.3, 2.3, 4.6):
                sd.box(x, y, 2.4, .24, .05, "bottle_l")
            sd.lines([(x - 1.05, .42, x + 1.05, 2.18)] if q * e > 0 else [(x + 1.05, .42, x - 1.05, 2.18)], .2, .035, "bottle_l")
            sd.quad(x, 3.45, 1.9, 1.7, .012, "glass")
            sd.lines([(x, 2.6, x, 4.3), (x - .95, 3.45, x + .95, 3.45)], .1, .026, "brass_d")
        for o in p.children_recursive:
            o["held"] = True
    col(r, "Gate", (5, 4.6, .3), (0, 2.3, .2))


@prop("Depot_Turntable", (18, 2.95, 18), 1500, spins=(("Anim_Bridge", "y"),))
def turntable(r):
    """Flush with the ground so the fight runs over it: kerb 10 cm, bridge 14 cm. The pit is painted: it looks half a metre deep
    from the fixed game camera (-x, -z), so the model is placed without turning it."""
    g = random.Random(8)
    n = 48
    pt = lambda k, q, cx=0.0, cz=0.0: (cx + math.sin(2 * math.pi * k / n) * q, cz + math.cos(2 * math.pi * k / n) * q)
    R0, R1 = 8.5, 9.0
    F = []
    for k in range(n):
        a, d, e, f = pt(k, R0), pt(k + 1, R0), pt(k + 1, R1), pt(k, R1)
        key = "cream_d" if k % 2 else "ballast_l"
        look = (*pt(k + .5, 1),)
        F += [([(a[0], .1, a[1]), (d[0], .1, d[1]), (e[0], .1, e[1]), (f[0], .1, f[1])], key, (0, 1, 0)),
              ([(f[0], .1, f[1]), (e[0], .1, e[1]), (e[0], 0, e[1]), (f[0], 0, f[1])], "ballast_d", (look[0], 0, look[1])),
              ([(a[0], .1, a[1]), (d[0], .1, d[1]), (d[0], .02, d[1]), (a[0], .02, a[1])], "ballast_d", (-look[0], 0, -look[1]))]
    skin(r, F)
    # the far wall of the pit is a crescent of brick, the floor of planks is moved towards the camera
    sh, RF = -.34, 8.02
    P = []
    for k in range(n):
        P.append(([pt(k, R0), pt(k + 1, R0), pt(k + 1, RF, sh, sh), pt(k, RF, sh, sh)], "brick" if k % 2 else "brick_d"))
    P += [(q, k) for q, k in ring(7.1, RF, n, "soot_d", (sh, sh))] + ring(6.86, 7.1, n, "steel_d", (sh, sh))
    P += ring(2.4, 6.86, 24, lambda i: ("wood_d", "soot", "soot_l")[i % 2 if i % 7 else 2], (sh, sh)) + ring(2.1, 2.4, 24, "steel_d", (sh, sh)) + ring(0, 2.1, 12, "soot_d", (sh, sh))
    flat(r, P, .02)
    # ---- the bridge
    p = pivot(r, "Anim_Bridge")
    L, W = 8.25, 2.1
    end = lambda x: L if abs(x) < 1.3 else L - .3
    Q = []
    m_ = 22
    for i in range(m_):
        z0, z1 = -7.6 + 15.2 * i / m_, -7.6 + 15.2 * (i + 1) / m_
        Q.append((rect(-W + .3, W - .3, z0, z1), g.choice(("wood", "wood_d", "wood", "wood_l"))))
    for e in (-1, 1):
        Q.append((rect(e * W, e * (W - .3), -7.6, 7.6), "bottle"))
        for i in range(6):                                   # striped ends
            x0, x1 = -W + i * W / 3, -W + (i + 1) * W / 3
            Q.append(([(x0, e * 7.6), (x1, e * 7.6), (x1, e * (L - .3 * (abs(x1) > 1.5))), (x0, e * (L - .3 * (abs(x0) > 1.5)))], "burg" if i % 2 else "cream"))
    flat(p, Q, .14)
    foot = [(-W, -L + .3), (-1.4, -L), (1.4, -L), (W, -L + .3), (W, L - .3), (1.4, L), (-1.4, L), (-W, L - .3)]
    skin(p, [([(a[0], .05, a[1]), (d[0], .05, d[1]), (d[0], .14, d[1]), (a[0], .14, a[1])], "bottle_d", ((a[0] + d[0]) / 2, 0, (a[1] + d[1]) / 2 if abs(a[0] + d[0]) < 4 else 0))
             for a, d in zip(foot, foot[1:] + foot[:1])])
    for e in (-1, 1):
        bx(p, (.1, .12, 2 * L - .1), (e * .72, .19, 0), "steel_l")
        for z in (-6, -3, 0, 3, 6):
            bx(p, (.34, .06, .22), (e * 1.95, .15, z), "brass")
    flat(p, ring(0, .62, 12, lambda i: "brass" if i % 2 else "brass_l"), .165)
    # driver's cab beside the track, the winch at the other end balances it
    cx, cz = 2.42, 6.1
    bx(p, (1.7, .14, 1.9), (cx, .16, cz), "soot_l")
    b(p, (1.4, 1.1, 1.6), (cx, .75, cz), "bottle", bevel=.06)
    bx(p, (1.46, .1, 1.66), (cx, 1.33, cz), "brass")
    for ex in (-1, 1):
        for ez in (-1, 1):
            bx(p, (.14, 1.1, .14), (cx + ex * .62, 1.85, cz + ez * .72), "bottle_l")
    b(p, (1.2, .95, 1.4), (cx, 1.85, cz), "glass_l", bevel=0)
    b(p, (1.8, .16, 2.0), (cx, 2.44, cz), "burg", bevel=.04)
    b(p, (1.3, .26, 1.5), (cx, 2.62, cz), "burg_l", bevel=0, taper=.6)
    c(p, .1, .3, (cx, 2.8, cz), "brass", 6)
    c(p, .16, .2, (cx - .4, 2.6, cz - 1.0), "brass", 6, "z")
    c(p, .12, .06, (cx - .4, 2.6, cz - 1.12), "cream_l", 6, "z")
    b(p, (1.1, .7, 1.7), (-2.35, .5, -6.1), "bottle", bevel=.05)
    c(p, .42, .8, (-2.35, .95, -5.9), "burg", 10, "x")
    c(p, .46, .1, (-2.62, .95, -5.9), "brass", 10, "x")
    c(p, .46, .1, (-2.08, .95, -5.9), "brass", 10, "x")
    col(p, "Cab", (1.7, 2.6, 1.9), (cx, 1.3, cz))
    col(p, "Winch", (1.2, 1.4, 1.8), (-2.35, .7, -6.1))


# ================================================================ goods shed

def paint(word, o, u, v, n, size, key, w=.2, gap=1.5):
    """Painted word as faces for skin(): o = middle of its foot, u to the right for the reader, v up, n out of the surface."""
    o, u, v, out = Vector(o), Vector(u).normalized(), Vector(v).normalized(), []
    for i, ch in enumerate(word):
        for x0, y0, x1, y1 in STROKES.get(ch, ()):
            a, e = (o + u * ((i - (len(word) - 1) / 2) * gap + x - .5) * size + v * y * size for x, y in ((x0, y0), (x1, y1)))
            d = (e - a).normalized() * w / 2
            q = d.cross(Vector(n).normalized())
            out.append(([tuple(p) for p in (a - d + q, e + d + q, e + d - q, a - d - q)], key, n))
    return out


@prop("Depot_GoodsShed", (26, 8, 12), 2550)
def goods_shed(r):
    g = random.Random(41)
    top = group(r, "Deco_Roof")
    X, Z, H = 12.4, 5.4, 4.0
    # ---- floor: planks along x, a stone lane between the gates, a steel weighing plate
    P = [(rect(-2, 2, z, z + 1.5), "ballast" if i % 2 else "ballast_l") for i, z in enumerate((-6 + k * 1.5 for k in range(8)))]
    for e in (-1, 1):
        P.append((rect(e * 2, e * 2.14, -4.95, 4.95), "brass_d"))
        for j in range(9):
            z0, z1, x = -4.95 + 1.1 * j, -4.95 + 1.1 * (j + 1), 2.14
            for ln in ((3.2, 2.6, 4.06) if j % 2 else (1.9, 4.2, 3.76)):
                P.append((rect(e * x, e * (x + ln), z0, z1), g.choice(("wood", "wood_d", "wood", "wood_l", "grey_d"))))
                x += ln
    floor_mosaic(r, P)
    # ---- brick walls with piers
    for q in (-1, 1):
        out, ins = Side(r, "z", q, Z), Side(r, "z", -q, -(Z - .4))
        for e in (-1, 1):
            bx(r, (10.3, H, .4), (e * 7.2, H / 2, q * (Z - .2)), "brick")
            out.box(e * 7.2, .35, 10.2, .7, .1, "ballast_d")
            out.box(e * 7.2, 3.72, 10.2, .24, .12, "cream_d")
            b(r, (.7, H - .04, .8), (e * 2.35, H / 2 - .02, q * (Z - .2)), "cream_l", bevel=.04)
            for x in (5.0, 8.6, 12.045):
                bx(r, (.75, H - .03, .75), (e * x, H / 2 - .015, q * (Z - .2)), "brick_l")
            col(r, "Wall", (10.7, 4, .75), (e * 7.35, 2, q * 5.2))
            for x, w in ((6.8, 1.9), (10.3, 1.9)):
                for sd in (out, ins)[:1 + (q > 0)]:
                    sd.plate(e * x, 2.5, w + .3, 1.5, .05, "cream_d")
                    panes(sd, e * x, 2.5, w, 1.2, 3, 2, g, lit=.06, t=.07, barw=.07)
            # sliding leaves, parked beside the gate under their rail
            x = e * 3.62
            out.box(x, 1.8, 2.2, 3.4, .12, "bottle", .23)
            for y in (.28, 1.8, 3.34):
                out.box(x, y, 2.24, .22, .07, "bottle_l", .32)
            out.lines([(x - .9, .4, x + .9, 1.7), (x - .9, 3.2, x + .9, 1.9)], .2, .37, "bottle_l")
        out.box(0, 3.72, 9.8, .14, .44, "soot", -.03)
    for q in (-1, 1):
        out, ins = Side(r, "x", q, X), Side(r, "x", -q, -(X - .4))
        bx(r, (.4, H, 9.9), (q * (X - .2), H / 2, 0), "brick")
        out.box(0, .35, 10.0, .7, .1, "ballast_d")
        for z in (-1.9, 1.9):
            bx(r, (.75, H - .03, .7), (q * (X - .2), H / 2 - .015, z), "brick_l")
        for z in (-3.6, 3.6):
            for sd in (out, ins)[:1 + (q > 0)]:
                sd.plate(z, 2.5, 2.2, 1.5, .05, "cream_d")
                panes(sd, z, 2.5, 1.9, 1.2, 3, 2, g, lit=.06, t=.07, barw=.07)
        out.box(0, 1.75, 2.8, 3.3, .12, "burg_d")                                     # nailed up side door
        out.box(0, 3.5, 3.24, .3, .24, "cream_l")
        out.lines([(-1.2, .5, 1.2, 1.5), (-1.25, 2.9, 1.3, 2.2)], .3, .13, "wood_l")
        col(r, "Side", (.75, 4, 10.6), (q * 12.2, 2, 0))
    # ---- posts with braces
    for x in (-8.4, -4.6, 4.6, 8.4):
        for z in (-2.3, 2.3):
            bx(r, (.32, 3.95, .32), (x, 1.975, z), "wood_l")
            bx(r, (.5, .3, .5), (x, .15, z), "ballast_d")
            col(r, "Post", (.45, 4, .45), (x, 2, z))
        bx(top, (.26, .3, 10.2), (x, 4.0, 0), "wood")
    # shelves along the far walls with forgotten parcels
    for x0, w in ((-9.75, 3.6), (9.6, 3.6)):
        for y in (.3, 1.25, 2.2):
            bx(r, (w, .08, .8), (x0, y, 4.46), "wood_d")
        for dx in (-w / 2, 0, w / 2):
            bx(r, (.1, 2.7, .7), (x0 + dx, 1.35, 4.47), "wood")
        for i in (0, 1, 3, 4, 6):
            h = g.uniform(.35, .65)
            bx(r, (g.uniform(.4, .75), h, .5), (x0 - 1.4 + (i % 4) * .92, (.32, 1.27)[i // 4] + h / 2, 4.46), g.choice(("paper", "leather", "cloth_d", "burg", "bottle_l")),
               rot_y=g.uniform(-9, 9))
        col(r, "Shelf", (w + .1, 2.7, .85), (x0, 1.35, 4.52))
    # platform scale
    bx(r, (1.9, .1, 1.9), (-6.5, .05, -2.3 + 1.5), "steel_d")
    bx(r, (1.6, .05, 1.6), (-6.5, .115, -.8), "steel_m")
    bx(r, (.3, 1.5, .24), (-6.5, .75, .3), "bottle")
    c(r, .42, .16, (-6.5, 1.75, .3), "brass", 10, "z")
    c(r, .34, .2, (-6.5, 1.75, .3), "cream_l", 10, "z")
    col(r, "Scale", (.6, 2.1, .4), (-6.5, 1.05, .3))

    # ================ roof
    E, RY, RZ = 3.86, 6.75, 5.98                       # eaves, ridge, overhang
    yz = lambda t: (RZ * (1 - t), E + (RY - E) * t)    # t = 0 eaves, 1 ridge
    F = []
    for q in (-1, 1):
        n = (0, RZ, q * (RY - E))
        cols = 13
        for i in range(cols):
            x0 = -13 + 2 * i
            for j, (t0, t1) in enumerate(((0, .36), (.36, .72), (.72, 1))):
                (z0, y0), (z1, y1) = yz(t0), yz(t1)
                w = g.random()
                k = "glass_l" if j == 1 and i % 4 == 2 else "soot_d" if w < .05 else "rust_d" if w < .1 else ("soot_l", "ballast_d", "soot_l")[(i + j) % 3]
                F.append(([(x0, y0, q * z0), (x0 + 2, y0, q * z0), (x0 + 2, y1, q * z1), (x0, y1, q * z1)], k, n))
        (z0, y0) = yz(0)
        F += [([(-13, y0, q * z0), (13, y0, q * z0), (13, RY, 0), (-13, RY, 0)][::1], "wood_d", (0, -RZ, -q * (RY - E)))]
        s(top, (-13, y0, q * (z0 - .02)), (13, y0, q * (z0 - .02)), .16, "bottle_l", .2)            # gutter
    k = skin(top, [f for f in F if f[1] != "wood_d"])
    skin(top, [([(x, y - .09, z) for x, y, z in f[0]], "wood_d", f[2]) for f in F if f[1] == "wood_d"])
    # its name, painted across the slope that looks to the camera
    n = Vector((0, RZ, -(RY - E))).normalized()
    z, y = yz(.2)
    skin(top, paint("GOODS", (0, y + n.y * .03, -z + n.z * .03), (1, 0, 0), (0, RY - E, RZ), tuple(n), 1.95, "cream_d", .46, 1.75))
    for q in (-1, 1):                                  # gables with a stepped parapet
        prismz_ = [(-Z + .02, 3.9), (Z - .02, 3.9), (Z - .02, 4.12), (0, RY - .12), (-Z + .02, 4.12)]
        sd = Side(top, "x", q, X)
        prism(top, prismz_, .24, (q * (X - .2), 0, 0), "brick")
        for e in (-1, 1):
            s(top, (q * 12.86, E + .12, e * RZ), (q * 12.86, RY + .12, 0), .34 + .01 * e, "cream_d", .24)
        fan(sd, 0, 4.3, 1.5, 7, ("glass", "glass_l", "soot_d", "glass", "glow_amber", "glass", "glass_l"), r0=.3, rib="cream_d")
    # lantern along the ridge
    bx(top, (17, 1.1, 2.1), (0, 7.0, 0), "bottle_d")
    for q in (-1, 1):
        panes(Side(top, "z", q, 1.05), 0, 7.2, 16.4, .55, 10 if q < 0 else 5, 1, g, lit=.12, dark=.2, barw=.14, bar="bottle")
        bl = [([(-8.8, 7.5, q * 1.4), (8.8, 7.5, q * 1.4), (8.8, 7.88, 0), (-8.8, 7.88, 0)], "bottle", (0, 1, q * .3)),
              ([(-8.8, 7.5, q * 1.4), (8.8, 7.5, q * 1.4), (8.8, 7.5, 0), (-8.8, 7.5, 0)], "bottle_d", (0, -1, 0)),
              ([(q * 8.8, 7.5, -1.4), (q * 8.8, 7.5, 1.4), (q * 8.8, 7.88, 0)], "bottle_l", (q, 0, 0))]
        skin(top, bl)
        c(top, .22, .5, (q * 10.6, 6.95, 0), "soot", 6)
        c(top, .4, .2, (q * 10.6, 7.25, 0), "brass_d", 6, r2=.12)
    bx(top, (17.7, .12, .24), (0, 7.93, 0), "brass_d")
    # canopies over the gates
    for q in (-1, 1):
        s(top, (0, 3.98, q * 5.3), (0, 3.86, q * 6.0), 5.2, "bottle", .12)
    for x in (-6.5, 6.5):
        c(top, .3, .2, (x, 3.72, 0), "bottle_l", 8, r2=.1)
        s(top, (x, 3.75, 0), (x, 6.75, 0), .05, "soot")
        c(top, .13, .1, (x, 3.6, 0), "glow_amber", 6)
        point(r, "Light", (x, 3.4, 0))


# ================================================================ signal box, towers

@prop("Depot_SignalBox", (7, 7, 5), 1600)
def signal_box(r):
    """Brick foot, a glazed room on top that is still lit, stairs on the camera side."""
    g = random.Random(51)
    cx, W, D = .72, 2.5, 2.05
    b(r, (2 * W, 3.3, 2 * D), (cx, 1.65, 0), "brick", bevel=0)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(r, (.5, 3.28, .5), (cx + e * (W - .12), 1.64, q * (D - .12)), "brick_l")
    bx(r, (2 * W + .3, .4, 2 * D + .3), (cx, .2, 0), "ballast_d")
    front = {q: Side(r, "z", q, D) for q in (-1, 1)}
    for q, sd in front.items():
        for x in (-1.35, 0, 1.35):
            a = cx + x
            sd.many([([(a - .42, .75), (a + .42, .75), (a + .42, 1.9), (a + .25, 2.2), (a - .25, 2.2), (a - .42, 1.9)], "cream_d")], .02)
            sd.many([([(a - .3, .85), (a + .3, .85), (a + .3, 1.85), (a + .17, 2.07), (a - .17, 2.07), (a - .3, 1.85)], "glass" if x else "soot_d")], .035)
            sd.lines([(a, .85, a, 2.07), (a - .3, 1.45, a + .3, 1.45)], .06, .05, "cream_d")
        sd.box(cx, 2.78, 4.2, .56, .08, "bottle_d")
        skin(r, paint("TUNGELHEIM", (cx, 2.6, q * (D + .07)), (-q, 0, 0), (0, 1, 0), (0, 0, q), .24, "cream_l", .06))
    # upper room
    b(r, (2 * W + .5, .26, 2 * D + .5), (cx, 3.36, 0), "cream_l", bevel=0)
    bx(r, (2 * W + .1, .8, 2 * D + .1), (cx, 3.8, 0), "bottle")
    bx(r, (2 * W - .1, 1.6, 2 * D - .1), (cx, 4.9, 0), "glass")
    bx(r, (2 * W + .3, .12, 2 * D + .3), (cx, 4.2, 0), "brass")
    for q in (-1, 1):
        sd = Side(r, "z", q, D - .05)
        panes(sd, cx, 4.82, 2 * W - .2, 1.2, 7, 2, g, bar="cream", lit=.42 if q < 0 else .15, dark=.05, barw=.1)
        for i in range(8):
            sd.box(cx - 2.2 + i * .63, 3.82, .07, .56, .06, "bottle_l", .08)
        sd = Side(r, "x", q, W - .05 + q * cx)
        panes(sd, 0, 4.82, 2 * D - .2, 1.2, 5, 2, g, bar="cream", lit=.42 if q < 0 else .15, dark=.05, barw=.1)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(r, (.24, 1.5, .24), (cx + e * W, 4.9, q * D), "cream")
    bx(r, (2 * W + .3, .24, 2 * D + .3), (cx, 5.55, 0), "cream")
    # hipped slate roof with a brass ridge
    ex0, ex1, ez, y0, y1 = cx - W - .4, cx + W + .28, 2.48, 5.62, 6.62
    r0, r1 = cx - 1.1, cx + 1.1
    F = [([(ex0, y0, -ez), (ex1, y0, -ez), (ex1, y0, ez), (ex0, y0, ez)], "wood_d", (0, -1, 0))]
    for q in (-1, 1):
        for k in range(3):                             # courses of slate
            t0, t1 = k / 3, (k + 1) / 3
            lx = lambda t: (ex0 + (r0 - ex0) * t, ex1 + (r1 - ex1) * t)
            (a, d), (e_, f) = lx(t0), lx(t1)
            ya, yb, za, zb = y0 + (y1 - y0) * t0, y0 + (y1 - y0) * t1, ez * (1 - t0), ez * (1 - t1)
            key = ("bottle", "bottle_l", "bottle")[k]
            F.append(([(a, ya, q * za), (d, ya, q * za), (f, yb, q * zb), (e_, yb, q * zb)], key, (0, 1, q)))
            x0, x1 = (a, e_) if q < 0 else (d, f)
            F.append(([(x0, ya, -za), (x0, ya, za), (x1, yb, zb), (x1, yb, -zb)], key, (q, 1, 0)))
        s(r, (cx + q * 1.1, y1 + .02, 0), (ex1 if q > 0 else ex0, y0 + .02, -ez), .14, "bottle_d", .1)
        s(r, (cx + q * 1.1, y1 + .02, 0), (ex1 if q > 0 else ex0, y0 + .02, ez), .15, "bottle_d", .1)
    skin(r, F)
    bx(r, (2.5, .14, .22), (cx, y1 + .04, 0), "brass")
    for e in (-1, 1):
        c(r, .08, .4, (cx + e * 1.1, y1 + .18, 0), "brass", 5, r2=.02)
    b(r, (.5, 1.3, .5), (cx + 1.5, 6.2, .9), "brick", bevel=0)
    bx(r, (.62, .14, .62), (cx + 1.5, 6.86, .9), "cream_d")
    # stairs along the -x side
    x, n = -2.72, 11
    for i in range(n):
        bx(r, (1.0, .08, .36), (x, .3 + i * .28, -2.1 + i * .3), "wood_l")
    for e in (-1, 1):
        s(r, (x + e * .5, .06, -2.3), (x + e * .5, 3.18, 1.05), .08, "bottle", .24)
    bx(r, (1.36, .12, 1.4), (x - .02, 3.26, 1.72), "wood_l")
    for z in (1.12, 2.32):
        bx(r, (.12, 3.24, .12), (x - .5, 1.62, z), "bottle_d")
    s(r, (x - .57, 1.05, -2.15), (x - .57, 4.2, 1.1), .05, "brass_d")
    for z, y in ((-2.1, .2), (-.5, 1.7)):
        s(r, (x - .56, y, z), (x - .56, y + .95, z), .09, "bottle_d")
    # nailed up: the room above is shut, nobody shall try the stairs
    for e in (-1, 1):
        bx(r, (.1, 1.6, .1), (x + e * .52, .8, -2.3), "wood_d")
    for y, a in ((.5, 7), (.95, -8), (1.35, 4)):
        b(r, (1.3, .17, .05), (x, y, -2.36), "wood_l", bevel=0, rot=(0, 0, a))
    rails(r, [(x - .6, 1.1), (x - .6, 2.38)], 3.3, "brass_d", .95, mid=False)
    s(r, (x - .6, 4.25, 2.38), (x + .55, 4.25, 2.38), .07, "brass_d")
    ds = Side(r, "x", -1, W - cx)
    ds.box(1.55, 4.28, .85, 1.9, .1, "burg")
    ds.quad(1.55, 4.75, .5, .7, .09, "glow_amber")
    # wires and rods leave the foot towards the tracks
    for i in range(4):
        s(r, (cx - 1.2 + i * .8, .5, -2.0), (cx - 1.2 + i * .8, .08, -2.42), .07, "steel_d")
    s(r, (cx - 2.2, 5.52, -2.0), (cx - 2.2, 5.3, -2.32), .06, "soot")
    c(r, .16, .24, (cx - 2.2, 5.25, -2.3), "brass", 6, r2=.08)
    point(r, "Light", (cx, 4.8, -2.4))
    col(r, "Foot", (5.2, 4, 4.3), (cx, 2, 0))
    col(r, "Stairs", (1.2, 3.2, 4.6), (x, 1.6, .1))


@prop("Depot_HumpTower", (5, 12, 5), 1800)
def hump_tower(r):
    """Cream stem, a glazed octagon like the bridge of a ship, floodlights over the hump."""
    g = random.Random(61)
    A8 = math.pi / 8
    oct_ = lambda R: [(math.sin(A8 + k * math.pi / 4) * R / math.cos(A8), math.cos(A8 + k * math.pi / 4) * R / math.cos(A8)) for k in range(8)]
    ring3 = lambda R0, y0, R1, y1, key: [([(oct_(R0)[k][0], y0, oct_(R0)[k][1]), (oct_(R0)[(k + 1) % 8][0], y0, oct_(R0)[(k + 1) % 8][1]),
                                           (oct_(R1)[(k + 1) % 8][0], y1, oct_(R1)[(k + 1) % 8][1]), (oct_(R1)[k][0], y1, oct_(R1)[k][1])],
                                          key(k) if callable(key) else key, (math.sin((k + 1) * math.pi / 4), -.0 + (R0 - R1) / max(.01, y1 - y0), math.cos((k + 1) * math.pi / 4)))
                                         for k in range(8)]
    b(r, (3.0, 1.0, 3.0), (0, .5, 0), "ballast_d", bevel=.06)
    F = ring3(1.12, .9, .92, 7.0, lambda k: "cream" if k % 2 else "cream_l")
    F += ring3(1.2, 3.2, 1.2, 3.5, "burg") + ring3(1.14, 5.2, 1.14, 5.5, "burg")
    F += ring3(.95, 6.7, 2.2, 7.9, lambda k: "bottle" if k % 2 else "bottle_d")
    F += ring3(2.2, 7.9, 2.2, 8.5, "cream_l")
    # leaning windows
    for k in range(8):
        a0, a1, t0, t1 = oct_(2.12)[k], oct_(2.12)[(k + 1) % 8], oct_(2.38)[k], oct_(2.38)[(k + 1) % 8]
        w = (k + 1) * math.pi / 4
        n = (math.sin(w), -.15, math.cos(w))
        lerp = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t)
        for i in range(3):
            u0, u1 = i / 3, (i + 1) / 3
            key = "glow_amber" if g.random() < .3 else g.choice(("glass", "glass_l", "glass"))
            p0, p1, p2, p3 = lerp(a0, a1, u0), lerp(a0, a1, u1), lerp(t0, t1, u1), lerp(t0, t1, u0)
            F.append(([(p0[0], 8.5, p0[1]), (p1[0], 8.5, p1[1]), (p2[0], 10.0, p2[1]), (p3[0], 10.0, p3[1])], key, n))
            s(r, (p0[0], 8.45, p0[1]), (p3[0], 10.05, p3[1]), .13 if i == 0 else .07, "bottle")
    skin(r, F)
    pts = lambda R: [(x, z) for x, z in oct_(R)]
    extr(r, pts(2.3), 8.42, 8.54, "brass")
    extr(r, pts(2.46), 9.98, 10.24, "burg")
    extr(r, pts(2.49), 10.06, 10.12, "brass")
    extr(r, pts(2.3), 10.2, 10.34, "cream_d")
    extr(r, pts(1.7), 10.3, 10.6, "bottle")
    extr(r, pts(.9), 10.56, 10.85, "bottle_l")
    c(r, .06, 1.14, (0, 11.37, 0), "brass_d", 5)
    s(r, (-.5, 11.5, 0), (.5, 11.5, 0), .05, "brass_d")
    c(r, .12, .16, (0, 11.92, 0), "glow_red", 6)
    # floodlights on the roof edge, two speaker horns
    for a in (-135, -45, 45):
        w = math.radians(a)
        x, z = math.sin(w) * 1.95, math.cos(w) * 1.95
        s(r, (x, 10.3, z), (x, 10.75, z), .08, "soot")
        b(r, (.62, .42, .3), (x, 10.85, z), "soot", bevel=0, rot=(18, a, 0))
        b(r, (.5, .3, .1), (x + math.sin(w) * .15, 10.8, z + math.cos(w) * .15), "glow_white", bevel=0, rot=(18, a, 0))
    # a stair winds round the stem; its lowest metre is gone and what is left is nailed up
    n, y0, y1 = 26, .95, 6.9
    F = []
    turn = lambda t: math.radians(200 + 400 * t)
    for i in range(n):
        t = i / n
        a0, a1, y = turn(t), turn(t + .82 / n), y0 + (y1 - y0) * (t + .5 / n)
        q = [(math.sin(a) * R, math.cos(a) * R) for a, R in ((a0, .9), (a1, .9), (a1, 1.95), (a0, 1.95))]
        F += [([(x, y, z) for x, z in q], "wood_l", (0, 1, 0)), ([(x, y - .08, z) for x, z in q], "wood_d", (0, -1, 0)),
              ([(q[2][0], y, q[2][1]), (q[3][0], y, q[3][1]), (q[3][0], y - .22, q[3][1]), (q[2][0], y - .22, q[2][1])], "bottle", (q[2][0], 0, q[2][1])),
              ([(q[0][0], y, q[0][1]), (q[3][0], y, q[3][1]), (q[3][0], y - .22, q[3][1]), (q[0][0], y - .22, q[0][1])], "bottle_l", (-math.cos(a0), 0, math.sin(a0)))]
    skin(r, F)
    ca = turn(-.01)
    for R_ in (.98, 1.9):
        bx(r, (.09, 1.7, .09), (math.sin(ca) * R_, y0 + .75, math.cos(ca) * R_), "wood_d", rot_y=110)
    for y, tilt in ((1.3, 6), (1.75, -7), (2.2, 5)):
        b(r, (1.15, .17, .05), (math.sin(ca) * 1.42, y, math.cos(ca) * 1.42), "wood_l", bevel=0, rot=(0, 110, tilt))["held"] = True
    prev = None
    for i in range(0, n + 1, 2):
        t = i / n
        a, y = turn(t), y0 + (y1 - y0) * t + .25
        p = (math.sin(a) * 1.9, y, math.cos(a) * 1.9)
        if i % 4 == 0:
            o = s(r, (p[0], y - .4, p[2]), (p[0], y + .9, p[2]), .06, "bottle_d")
            o["held"] = True
        if prev:
            s(r, (prev[0], prev[1] + .88, prev[2]), (p[0], y + .88, p[2]), .06, "brass_d")
        prev = p
    ds = Side(r, "z", -1, 1.09)
    ds.box(0, 1.9, .9, 1.9, .12, "bottle")
    point(r, "Light", (-1.6, 10.6, -1.6))
    col(r, "Stem", (3.2, 5, 3.2), (0, 2.5, 0))


@prop("Depot_WaterTower", (6, 13, 6), 1800)
def water_tower(r):
    """Brick tower with a riveted bottle green tank, brass hoops and a crane for the locomotives."""
    g = random.Random(71)
    n = 12
    rev(r, [(0, 2.25), (.6, 2.2), (.62, 2.0), (6.3, 1.62), (6.35, 1.8), (6.6, 1.85), (7.3, 2.55)], (0, 0, 0), "ballast_d brick brick_l cream_d", n,
        lambda k, i: 0 if k < 2 else 3 if k in (3, 4) else (2 if i % 2 else 1))
    # tall slit windows between the pilasters of the shaft
    for k in range(n):
        w = 2 * math.pi * (k + .5) / n
        u = Vector((math.cos(w), 0, math.sin(w)))
        sd = Vector((-u.z, 0, u.x))
        at = lambda a, y, o=.0: tuple(u * ((2.0 - (y - .62) * .38 / 5.68) * math.cos(math.pi / n) + .02 + o) + sd * a + Vector((0, y, 0)))
        if k % 3 == 0:
            F = [([at(-.3, 1.6), at(.3, 1.6), at(.3, 4.3), at(0, 4.75), at(-.3, 4.3)], "cream_d", tuple(u)),
                 ([at(-.19, 1.72, .015), at(.19, 1.72, .015), at(.19, 4.25, .015), at(0, 4.52, .015), at(-.19, 4.25, .015)], "glass", tuple(u))]
            for y in (2.3, 2.95, 3.6):
                F.append(([at(-.19, y, .028), at(.19, y, .028), at(.19, y + .07, .028), at(-.19, y + .07, .028)], "cream_d", tuple(u)))
            for f in F:
                skin(r, [f])
    # tank
    R = 2.78
    prof = [(7.25, 2.5), (7.3, R)]
    for y in (8.3, 9.6, 10.9):
        prof += [(y - .1, R), (y - .1, R + .08), (y + .1, R + .08), (y + .1, R)]
    prof += [(11.2, R), (11.2, R - .3)]
    rust = {(k, i) for k in (2, 6, 10, 14) for i in range(16) if g.random() < .18}
    rev(r, prof, (0, 0, 0), "bottle bottle_l brass_d bottle_d", 16,
        lambda k, i: 2 if k > 1 and (k - 2) % 4 in (0, 1, 2) and k < 13 else 3 if (k, i) in rust else (1 if i % 2 else 0))
    for i, h in ((3, 1.6), (7, 2.3), (9, 1.2), (14, 1.9)):                                 # it has been leaking
        w = 2 * math.pi * (i + .5) / 16
        u, sd = Vector((math.cos(w), 0, math.sin(w))), Vector((-math.sin(w), 0, math.cos(w)))
        q = lambda a, y: tuple(u * (R * math.cos(math.pi / 16) + .1) + sd * a + Vector((0, y, 0)))
        skin(r, [([q(-.25, 9.5), q(.3, 9.5), q(.16, 9.5 - h * .6), q(.05, 9.5 - h), q(-.1, 9.5 - h * .7)], "green_d", tuple(u))])
    # conical roof, lantern, finial
    rev(r, [(11.1, 2.98), (11.24, 3.0), (12.3, .62)], (0, 0, 0), "brass_d burg burg_d", 16, lambda k, i: 0 if k == 0 else 1 + i % 2)
    c(r, .5, .34, (0, 12.4, 0), "cream_d", 8)
    c(r, .66, .26, (0, 12.66, 0), "brass", 8, r2=.1)
    c(r, .05, .3, (0, 12.86, 0), "brass_d", 5)
    # gallery under the tank
    for i in range(16):
        w = 2 * math.pi * i / 16
        if i % 2 == 0:
            s(r, (math.cos(w) * 1.75, 6.2, math.sin(w) * 1.75), (math.cos(w) * 2.5, 7.3, math.sin(w) * 2.5), .16, "bottle_d")
    # water crane towards -z with its leather hose
    c(r, .24, .5, (0, 4.75, -1.75), "brass", 8, "z")
    tube(r, [(0, 4.75, -1.6), (0, 4.75, -2.7), (0, 4.45, -2.85), (0, 3.4, -2.85)], .15, "bottle_l", 6)
    c(r, .2, .9, (0, 3.0, -2.85), "leather", 6, r2=.16)
    s(r, (0, 6.2, -1.6), (0, 4.85, -2.65), .06, "soot")
    c(r, .3, .08, (.5, 4.75, -1.95), "burg_l", 8, "x")
    s(r, (0, 4.75, -1.95), (.5, 4.75, -1.95), .08, "brass_d")
    # ladder and door on the -x side
    ladder(r, -2.98, 0, .1, 11.1, "soot", "z", .45, .55)
    for y in (2.5, 5, 7.6, 10.4):
        s(r, (-2.98, y, 0), (-1.5 if y < 7 else -2.6, y, 0), .07, "soot")
    dz = math.cos(math.pi / 12)
    b(r, (.9, 2.1, .3), (0, 1.35, -2.0), "bottle", bevel=0)
    b(r, (1.2, .22, .5), (0, 2.5, -1.95), "cream_l", bevel=0)
    b(r, (1.2, .26, .7), (0, .13, -2.3), "ballast_l", bevel=0)
    col(r, "Tower", (4.2, 4.5, 2.4), (0, 2.25, 0))
    col(r, "Tower", (2.4, 4.5, 4.2), (0, 2.25, 0))


@prop("Depot_CoalStage", (14, 11, 8), 3000)
def coal_stage(r):
    """Coal bunker on stilts, a skip climbs an incline from -x, two chutes hang over the track side (-z)."""
    g = random.Random(81)
    X0, X1, Z0, Z1 = -1.6, 6.5, -2.6, 3.5
    zc, xc = (Z0 + Z1) / 2, (X0 + X1) / 2
    # ---- stilts: three frames of concrete
    for x in (-1.0, 2.4, 5.8):
        for z in (Z0 + .4, Z1 - .4):
            b(r, (.8, 4.7, .8), (x, 2.35, z), "ballast_l", bevel=.06)
            bx(r, (1.2, .5, 1.2), (x, .25, z), "ballast_d")
            for e in (-1, 1):
                if X0 < x + e * 1.2 < X1:
                    s(r, (x, 3.3, z), (x + e * 1.2, 4.75, z), .34 + .012 * e, "ballast")
            col(r, "Leg", (1.1, 4, 1.1), (x, 2, z))
        bx(r, (.7, .6, 6.2), (x, 4.7, zc), "ballast")
    # ---- bunker of heavy planks with steel hoops
    F = []
    y0, y1 = 4.95, 8.7
    rows = 5
    for e in (-1, 1):
        for i in range(rows):
            a, d = y0 + (y1 - y0) * i / rows, y0 + (y1 - y0) * (i + 1) / rows
            zz, xx = (Z0 if e < 0 else Z1), (X0 if e < 0 else X1)
            for j in range(4):
                p, q = X0 + (X1 - X0) * j / 4, X0 + (X1 - X0) * (j + 1) / 4
                F.append(([(p, a, zz), (q, a, zz), (q, d, zz), (p, d, zz)], g.choice(("wood", "wood_d", "leather", "leather_d")), (0, 0, e)))
            for j in range(3):
                p, q = Z0 + (Z1 - Z0) * j / 3, Z0 + (Z1 - Z0) * (j + 1) / 3
                F.append(([(xx, a, p), (xx, a, q), (xx, d, q), (xx, d, p)], g.choice(("wood", "wood_d", "leather", "leather_d")), (e, 0, 0)))
    F.append(([(X0, y0, Z0), (X1, y0, Z0), (X1, y0, Z1), (X0, y0, Z1)], "soot_d", (0, -1, 0)))
    skin(r, F)
    for x in (X0 + .1, .4, 2.4, 4.4, X1 - .1):
        for z, q in ((Z0, -1), (Z1, 1)):
            bx(r, (.26, 3.9, .3), (x, 6.8, z + q * .02), "bottle")
    for z in (-1.0, 1.6):
        for e, x in ((-1, X0), (1, X1)):
            bx(r, (.3, 3.9, .26), (x + e * .02, 6.8, z), "bottle")
    for y in (5.0, 8.66):
        bx(r, (X1 - X0 + .5, .22, Z1 - Z0 + .5), (xc, y, zc), "bottle_d")
    # its name
    sg = Side(r, "z", -1, -Z0)
    sg.box(xc, 7.3, 5.4, 1.5, .1, "soot", .12)
    skin(r, paint("COAL", (xc, 6.78, Z0 - .235), (1, 0, 0), (0, 1, 0), (0, 0, -1), .68, "cream", .2, 1.7))
    # ---- open half of the bunker: a heap of coal; the other half has a head house with the winch
    heap(r, 1.7, 1.2, "coal coal_l soot", 5, 10, 3, (4.6, 8.7, zc), 1.0, 1.5)
    hx = .7
    b(r, (4.2, 1.4, 4.6), (hx, 9.4, zc), "cream_d", bevel=.05)
    for q in (-1, 1):
        panes(Side(r, "z", q, 2.3 + q * zc), hx, 9.45, 3.4, .8, 5, 1, g, lit=.2, dark=.2, bar="bottle", barw=.09)
    panes(Side(r, "x", 1, 2.1 + hx), zc, 9.45, 3.4, .8, 4, 1, g, lit=.2, dark=.2, bar="bottle", barw=.09)
    F = []
    for e in (-1, 1):                                  # gable roof across, ridge along z
        for j in range(4):
            z0 = zc - 2.7 + j * 1.35
            F.append(([(hx + e * 2.5, 10.0, z0), (hx, 10.88, z0), (hx, 10.88, z0 + 1.35), (hx + e * 2.5, 10.0, z0 + 1.35)],
                      ("burg", "burg_d", "rust_d", "burg")[(j + e) % 4], (e * .4, 1, 0)))
        F.append(([(hx - 2.5, 10.0, zc + e * 2.7), (hx + 2.5, 10.0, zc + e * 2.7), (hx, 10.88, zc + e * 2.7)], "cream_d", (0, 0, e)))
    F.append(([(hx - 2.5, 10.0, zc - 2.7), (hx + 2.5, 10.0, zc - 2.7), (hx + 2.5, 10.0, zc + 2.7), (hx - 2.5, 10.0, zc + 2.7)], "soot_d", (0, -1, 0)))
    skin(r, F)
    bx(r, (.26, .14, 5.5), (hx, 10.92, zc), "brass_d")
    # ---- incline with rails, trestles and a skip on its way up
    a, d = Vector((-6.7, .35, zc)), Vector((-1.2, 9.35, zc))
    u = (d - a).normalized()
    nr = Vector((-u.y, u.x, 0))
    for e in (-1, 1):
        s(r, tuple(a + Vector((0, 0, e * .85))), tuple(d + Vector((0, 0, e * .85))), .22, "bottle", .34)
        s(r, tuple(a + nr * .24 + Vector((0, 0, e * .6))), tuple(d + nr * .24 + Vector((0, 0, e * .6))), .1, "steel_l")
    L = (d - a).length
    for i in range(1, 12):
        p = a + u * L * i / 12
        s(r, tuple(p + Vector((0, 0, -.85))), tuple(p + Vector((0, 0, .85))), .2, "wood_d", .14)
    for t in (.36, .68):
        p = a + u * L * t
        for e in (-1, 1):
            s(r, (p.x, p.y, zc + e * .85), (p.x, 0, zc + e * 1.35), .2, "bottle_d")
        s(r, (p.x, p.y * .5, zc - 1.1), (p.x, p.y * .5, zc + 1.1), .12, "bottle_d")
    col(r, "Incline", (2.4, 3.2, 2.4), (-5.6, 1.6, zc))
    col(r, "Trestle", (.5, 4, 2.9), ((a + u * L * .68).x, 2, zc))
    p = a + u * L * .47 + nr * .85
    ang = math.degrees(math.atan2(u.y, u.x))
    b(r, (1.7, 1.0, 1.4), tuple(p), "burg", bevel=.05, rot=(0, 0, ang), taper=1.12)
    b(r, (1.5, .3, 1.2), tuple(p + nr * .56), "coal", bevel=0, rot=(0, 0, ang), taper=.7)
    for t in (-.5, .5):
        c(r, .22, 1.38, tuple(p + u * t - nr * .5), "soot", 8, "z")
    s(r, tuple(p + u * .85), tuple(d + nr * .85), .05, "soot")
    # loading pit at the foot
    bx(r, (.6, .7, 3.0), (-6.66, .35, zc), "ballast_l")
    for e in (-1, 1):
        bx(r, (2.0, .66, .4), (-5.8, .33, zc + e * 1.4), "ballast_l")
    # ---- two chutes over the track
    for x in (.7, 4.1):
        b(r, (1.5, .9, .5), (x, 5.6, Z0 - .2), "steel_d", bevel=0)
        F = []
        t0, t1 = Vector((x, 5.75, Z0 - .4)), Vector((x, 4.0, -3.85))
        q = Vector((0, .62, -.35)).normalized() * .45
        for e in (-1, 1):
            w0, w1 = Vector((e * .62, 0, 0)), Vector((e * .45, 0, 0))
            F.append(([tuple(t0 + w0), tuple(t1 + w1), tuple(t1 + w1 + q), tuple(t0 + w0 + q)], "burg", (e, 0, 0)))
            F.append(([tuple(t0 + w0 * .9), tuple(t1 + w1 * .9), tuple(t1 + w1 * .9 + q), tuple(t0 + w0 * .9 + q)], "burg_d", (-e, 0, 0)))
        F.append(([tuple(t0 - Vector((.62, 0, 0))), tuple(t0 + Vector((.62, 0, 0))), tuple(t1 + Vector((.45, 0, 0))), tuple(t1 - Vector((.45, 0, 0)))], "coal_l", tuple(q)))
        F.append(([tuple(t0 - Vector((.62, .05, 0))), tuple(t0 + Vector((.62, -.05, 0))), tuple(t1 + Vector((.45, -.05, 0))), tuple(t1 - Vector((.45, .05, 0)))], "burg_d", tuple(-q)))
        skin(r, F, held=False)
        for e in (-1, 1):
            s(r, (x + e * .55, 7.9, Z0 - .1), (x + e * .45, 4.3, -3.75), .05, "soot")
    # spilled coal, a shovel, a lamp
    heap(r, 1.7, 1.15, "coal coal_l soot", 9, 10, 3, (2.4, 0, .6), 1.4, 1.0)
    heap(r, .9, .5, "coal coal_l soot", 12, 8, 2, (4.0, 0, -3.0))
    heap(r, .7, .4, "coal soot coal_l", 13, 8, 2, (.8, 0, -3.1))
    col(r, "Coal", (3.4, 1, 2.2), (2.4, .5, .6))
    ladder(r, X1 + .3, zc, 0, 8.8, "soot", "z", .5, .55)
    for y in (4.6, 8.2):
        for e in (-1, 1):
            s(r, (X1 + .3, y, zc + e * .25), (X1 - .1, y, zc + e * .25), .08, "soot")
    rails(r, [(3.1, Z0 + .1), (X1 - .1, Z0 + .1)], 8.75, "brass_d", .9, mid=False)
    rails(r, [(X1 - .1, Z1 - .1)], 8.75, "brass_d", .9, mid=False)
    s(r, (X1 - .1, 9.63, Z0 + .1), (X1 - .1, 9.63, Z1 - .1), .07, "brass_d")
    s(r, (2.4, 4.96, -2.7), (2.4, 4.15, -3.25), .06, "soot")
    c(r, .26, .2, (2.4, 4.1, -3.25), "bottle_l", 8, r2=.1)
    c(r, .12, .1, (2.4, 3.97, -3.25), "glow_amber", 6)
    point(r, "Light", (2.4, 3.8, -3.25))


# ================================================================ town

@prop("Depot_Hotel", (22, 14, 9), 3400)
def hotel(r):
    """Hotel Terminus, cannot be entered. Front +z with the marquee and the name on the roof."""
    g = random.Random(91)
    HX, HZ = 10.6, 3.95
    bx(r, (2 * HX, 4.0, 2 * HZ), (0, 2.0, 0), "ballast_l")
    bx(r, (2 * HX - .3, 7.0, 2 * HZ - .3), (0, 7.4, 0), "cream")
    bx(r, (2 * HX + .25, .35, 2 * HZ + .25), (0, 4.05, 0), "cream_l")
    bx(r, (2 * HX + .2, .12, 2 * HZ + .2), (0, 4.3, 0), "brass_d")
    bx(r, (2 * HX + .2, .4, 2 * HZ + .2), (0, 10.95, 0), "cream_l")
    bx(r, (2 * HX - .7, .3, 2 * HZ - .7), (0, 11.1, 0), "soot_l")
    # setback storey in the middle, stepped
    b(r, (10.4, 1.7, 5.0), (0, 11.9, -.1), "cream", bevel=0)
    bx(r, (10.7, .26, 5.3), (0, 12.75, -.1), "cream_l")
    bx(r, (7.2, .12, 3.9), (0, 12.93, -.1), "brass_d")
    bx(r, (7.0, .5, 3.7), (0, 13.05, -.1), "bottle")
    bx(r, (4.4, .4, 2.2), (0, 13.4, -.1), "bottle_l")
    for x in (-7.8, 7.6):
        b(r, (2.4, 1.3, 2.2), (x, 11.8, -1.6), "brick_l", bevel=0)
        bx(r, (2.6, .14, 2.4), (x, 12.5, -1.6), "soot")
    for x in (-8.3, -7.3):
        c(r, .16, .5, (x, 12.8, -1.6), "brick_d", 6)
    # ---- windows: four storeys of them, some rooms still have light
    fr, bk = Side(r, "z", 1, HZ - .15), Side(r, "z", -1, HZ - .15)
    XS = (-9.35, -7.35, -5.35, 5.35, 7.35, 9.35)
    for i, y in enumerate((5.55, 7.75, 9.9)):
        for sd in (fr, bk):
            for x in XS + ((-3.1, -1.05, 1.05, 3.1) if sd is bk else ()):
                k = "glow_amber" if g.random() < .16 else g.choice(("glass", "glass", "glass_l", "soot_d"))
                sd.quad(x, y, 1.2, 1.5, .02, "cream_l")
                sd.quad(x, y, 1.0, 1.3, .035, k)
                if g.random() < .6:                    # curtain
                    sd.many([([(x - .5, y + .65), (x - .5, y - .65), (x - .28, y - .65), (x - .12, y + .65)], "burg"),
                             ([(x + .5, y + .65), (x + .5, y - .65), (x + .28, y - .65), (x + .12, y + .65)], "burg")], .05)
                sd.lines([(x, y - .65, x, y + .65)], .07, .065, "bottle")
        for sd in (fr, bk):
            for e in (-1, 1):
                if i:
                    sd.box(e * 7.35, y - 1.08, 5.6, .5, .08, "burg_d")
    for sd in (fr, bk):                                # piers run through all storeys
        for e in (-1, 1):
            for x in (4.35, 6.35, 8.35, 10.3):
                sd.box(e * x, 7.75, .34 if x < 10 else .5, 6.9, .3, "cream_l")
                sd.box(e * x, 11.35, .54, .7, .36, "bottle" if x < 10 else "burg", -.1)
    for sg in (-1, 1):
        sd = Side(r, "x", sg, HX - .15)
        for z in (-2.35, 0, 2.35):
            for y in (5.55, 7.75, 9.9):
                k = "glow_amber" if g.random() < .16 else g.choice(("glass", "glass", "glass_l", "soot_d"))
                sd.quad(z, y, 1.3, 1.5, .02, "cream_l")
                sd.quad(z, y, 1.1, 1.3, .035, k)
                sd.lines([(z, y - .65, z, y + .65), (z - .55, y + .1, z + .55, y + .1)], .07, .05, "bottle")
        for z in (-1.18, 1.18):
            sd.box(z, 7.75, .3, 6.9, .22, "cream_l")
        for y in (6.65, 8.82):
            sd.box(0, y, 7.0, .45, .08, "burg_d")
        gs = Side(r, "x", sg, HX)
        for z in (-2.2, 2.2):
            gs.quad(z, 2.1, 2.6, 2.2, .02, "bottle")
            panes(gs, z, 2.1, 2.3, 1.9, 3, 2, g, t=.035, lit=.1, bar="brass_d")
        gs.box(0, .3, 7.6, .6, .12, "bottle_d")
    # ---- middle bay: tall glazed stair hall behind fins, rises to the roof
    mb = Side(r, "z", 1, HZ + .16)
    bx(r, (7.6, 7.8, .9), (0, 7.96, HZ - .29), "cream_l")
    for i, x in enumerate((-2.2, 0, 2.2)):
        h = 6.6 if x == 0 else 6.0
        panes(mb, x, 4.9 + h / 2, 1.5, h, 2, 6, g, lit=.22, dark=.08, bar="brass_d", barw=.08)
        mb.box(x, 5.1 + h, 1.7, .22, .16, "brass")
    for x in (-3.4, -1.1, 1.1, 3.4):
        mb.box(x, 8.15, .34, 7.6 if abs(x) < 2 else 7.0, .3, "bottle")
    # ---- ground floor: revolving door, marquee, dead shop windows
    gf = Side(r, "z", 1, HZ)
    gf.box(0, .3, 21.0, .6, .1, "bottle_d")
    for e in (-1, 1):
        for x in (5.6, 8.9):
            gf.quad(e * x, 2.15, 2.9, 2.5, .02, "bottle")
            panes(gf, e * x, 2.15, 2.6, 2.2, 3, 2, g, t=.035, lit=.1, bar="brass_d")
            s(r, (e * x - 1.5, 3.55, 3.93), (e * x + 1.5, 3.55, 3.93), .1, "brass_d")
            sheet_poly(r, [(e * x - 1.45, 3.55, 3.86), (e * x + 1.45, 3.55, 3.86), (e * x + 1.45, 3.05, 4.4), (e * x - 1.45, 3.05, 4.4)], .05,
                       "burg" if x < 6 else "bottle", (0, .54, .5), True)
        gf.box(e * 3.0, 1.93, .7, 3.86, .4, "cream_l")
        for y in (.8, 3.2):
            gf.box(e * 3.0, y, .8, .14, .48, "brass")
    gf.quad(0, 1.7, 4.6, 3.3, .02, "soot_d")
    c(r, 1.1, 3.0, (0, 1.5, 3.45), "glass brass", 8, tone=lambda f: 1 if f.index % 2 else 0)
    c(r, 1.2, .3, (0, 3.1, 3.45), "brass", 8)
    b(r, (6.6, .4, 1.0), (0, 3.72, 4.05), "burg", bevel=0)
    bx(r, (6.7, .1, 1.06), (0, 3.95, 4.05), "brass")
    for i in range(9):
        bx(r, (.16, .16, .1), (-2.9 + i * .725, 3.72, 4.52), "glow_amber")
    # yard side: kitchen door, barred windows, rain pipes, a fire escape, ivy
    yb = Side(r, "z", -1, HZ)
    yb.box(0, .3, 21.0, .6, .1, "bottle_d")
    yb.box(-1.6, 1.4, 1.3, 2.5, .14, "burg_d")
    yb.box(-1.6, 2.78, 1.6, .2, .5, "cream_l")
    for x in (-9, -6.6, 1.4, 4.2, 7.0, 9.4):
        yb.quad(x, 2.2, 1.7, 1.5, .02, "cream_d")
        panes(yb, x, 2.2, 1.5, 1.3, 3, 1, g, t=.035, lit=.1, bar="soot")
    for x in (-4.35, 2.1):
        yb.box(x, 5.6, .16, 10.6, .3, "bottle_d")
    for i, y in enumerate((4.62, 6.82, 8.95)):
        yb.box(-7.35, y, 3.0, .1, .75, "soot", 0)
        s(r, (-8.8, y + .9, -HZ - .7), (-5.9, y + .9, -HZ - .7), .06, "soot")
        for x in (-8.8, -7.35, -5.9):
            s(r, (x, y, -HZ - .7), (x, y + .885, -HZ - .7), .045, "soot")
        if i:
            s(r, (-8.5, y - 2.15, -HZ - .5), (-6.3, y, -HZ - .5), .08, "soot", .3)
    ivy(Side(r, "z", -1, HZ + .16), [(9.9, .6), (9.3, 1.6), (10.1, 2.6), (8.6, .7), (9.8, 3.6), (7.7, .5)], 7)
    # ---- the name on the roof edge, read from the square
    bx(r, (12.4, .16, .2), (0, 12.05, 2.9), "soot")
    for x in (-5.8, -3.4, 3.4, 5.8):
        s(r, (x, 11.0, 2.4), (x, 12.1, 2.9), .1, "soot")
        s(r, (x, 12.0, 2.9), (x, 13.85, 2.9), .13, "soot")
    bx(r, (12.4, 1.72, .12), (0, 13.08, 2.98), "bottle_d")
    for y in (12.2, 13.95):
        bx(r, (12.6, .1, .2), (0, y, 2.98), "brass")
    skin(r, paint("TERMINUS", (0, 12.42, 3.06), (-1, 0, 0), (0, 1, 0), (0, 0, 1), .84, "cream_l", .22, 1.72))
    col(r, "Hotel", (21.4, 5, 8), (0, 2.5, 0))
    col(r, "Door", (3, 3, 1.4), (0, 1.5, 4.0))


@prop("Depot_Gatehouse", (5, 3.4, 4), 900)
def gatehouse(r):
    """The gatekeeper's lodge: a rounded bay with a band of windows under a flat roof."""
    g = random.Random(95)
    def shape(k):
        q = [(1.95 + k, -1.5 - k), (1.95 + k, 1.5 + k), (-.6, 1.5 + k)]
        for i in range(1, 6):
            a = math.pi * i / 6
            q.append((-.6 - math.sin(a) * (1.5 + k), math.cos(a) * (1.5 + k)))
        return q + [(-.6, -1.5 - k)]
    extr(r, shape(.1), 0, .3, "bottle_d")
    extr(r, shape(0), .25, 1.15, "cream")
    extr(r, shape(-.1), 1.1, 2.3, "glass")
    extr(r, shape(.03), .72, .88, "burg")
    extr(r, shape(.06), 1.1, 1.22, "brass")
    extr(r, shape(0), 2.25, 2.7, "cream_l")
    extr(r, shape(.38), 2.66, 2.9, "bottle")
    extr(r, shape(.42), 2.74, 2.82, "brass")
    extr(r, shape(-.1), 2.86, 3.0, "bottle_l")
    pts = shape(-.08)
    F = []
    for i, (p, q) in enumerate(zip(pts, pts[1:] + pts[:1])):
        p_, q_ = Vector((p[0], 0, p[1])), Vector((q[0], 0, q[1]))
        n = Vector((q_.z - p_.z, 0, -(q_.x - p_.x))).normalized()
        if n.dot((p_ + q_) / 2 + Vector((.3, 0, 0))) < 0:
            n = -n
        s(r, (p[0], 1.15, p[1]), (p[0], 2.3, p[1]), .13, "bottle")
        cuts = max(1, round((q_ - p_).length / .8))
        for k in range(cuts):
            a, d = p_.lerp(q_, k / cuts), p_.lerp(q_, (k + 1) / cuts)
            key = "glow_amber" if g.random() < .2 else "glass_l" if g.random() < .4 else None
            if key:
                F.append(([tuple(a + n * .02 + Vector((0, 1.22, 0))), tuple(d + n * .02 + Vector((0, 1.22, 0))),
                           tuple(d + n * .02 + Vector((0, 2.26, 0))), tuple(a + n * .02 + Vector((0, 2.26, 0)))], key, tuple(n)))
            if k:
                s(r, tuple(a + Vector((0, 1.15, 0))), tuple(a + Vector((0, 2.3, 0))), .1, "bottle")
    skin(r, F)
    # door on the front, bench, chimney, lamp and the board
    fs = Side(r, "z", 1, 1.5)
    fs.box(1.2, 1.25, 1.0, 2.2, .12, "burg")
    fs.quad(1.2, 1.75, .6, .8, .11, "glow_amber")
    fs.box(1.2, .12, 1.3, .24, .4, "ballast_l")
    bk = Side(r, "z", -1, 1.5)
    bk.box(.6, .48, 1.8, .08, .42, "wood_l")
    for x in (-.1, 1.3):
        bk.box(x, .24, .1, .48, .36, "soot")
    c(r, .13, .55, (1.4, 3.12, .7), "soot_l", 6)
    c(r, .2, .1, (1.4, 3.36, .7), "brass_d", 6)
    bx(r, (2.3, .46, .1), (.6, 3.12, -1.3), "burg_d")
    skin(r, paint("DEPOT", (.6, 2.97, -1.365), (1, 0, 0), (0, 1, 0), (0, 0, -1), .2, "cream_l", .06))
    c(r, .12, .12, (-2.2, 2.62, 0), "glow_amber", 6)
    point(r, "Light", (-2.2, 2.4, 0))
    # a planter that nobody waters
    bx(r, (.62, .4, 1.4), (2.17, .2, -.4), "ballast_l")
    for z in (-.8, -.4, .0):
        bev.blob("p", (.18, .2, .18), (2.2, .5, z), m("straw_d"), r, seed=int(9 + z * 10), subdiv=1, jit=.2)
    col(r, "House", (4.1, 3, 3.1), (-.05, 1.5, 0))


NOTES.update({
    "Depot_Station": "Clock: Anim_Hour, Anim_Minute on the -z face, Anim_Hour_W, Anim_Minute_W on the -x face, drawn at 12 o'clock; the other two "
                     "faces stand at 4:15. The meshes of the hands are called Deco_Roof_*: they must vanish together with Deco_Roof.",
    "Depot_TrainShed": "Columns at z +-6.45. At world z 12.9 they stand between main and platform track and behind the platform.",
    "Depot_Platform": "Both long edges are alike, repeats every 12 m along x.",
    "Depot_PlatformRamp": "High end at -x: unturned at the +x end of the platform, turned by 180 degrees at the -x end. COL_Ramp is a tilted box.",
    "Depot_Roundhouse_Stall": "Place at DepotPlan.StallMouth(i), yaw DepotPlan.StallAngle(i). Doors open outwards: Anim_Door_L +100, Anim_Door_R -100 "
                              "degrees around y. COL_Gate closes the mouth, switch it off while the gate is open. Number = middle of the plate over the gate.",
    "Depot_Turntable": "Place without turning it, the painted depth of the pit fits the fixed game camera. Anim_Bridge turns around y, rails at x +-0.72.",
    "Depot_Hotel": "Front +z: on the north side of the square turn it by 180 degrees, then the camera sees the front.",
})
