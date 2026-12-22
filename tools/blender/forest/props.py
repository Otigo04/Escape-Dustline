"""Blackpine Forest: everything that stands around between the trees and the houses.

A winter market that was left with the lights on, a hunters' camp, traps. Snow lies on every top side. The front is +z, the
camera of the game sees -x and -z. Lamps the game switches are meshes of their own (Light_*), moving parts hang below Anim_*.
"""
from forest.kit import *  # noqa: F401,F403
from forest.kit import _owner, _tree

import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

SNOW = "snow_s snow snow_l"
AMBER = "glow_amber"


def s(r, p0, p1, w, key, h=None):
    """Bar between two points. Only wires go without end caps."""
    return bev.seg("p", p0, p1, w, h or w, m(key), r) if w >= .06 else Y.s(r, p0, p1, w, key, h)


STROKES.update({
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, 1.6, .9, .8), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (0, 1.6, .7, 1.6), (.7, 1.6, 1, 1.2), (1, .4, 1, 1.2), (1, .4, .7, 0), (0, 0, .7, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (0, 1.6, .5, .7), (.5, .7, 1, 1.6), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "W": ((0, 0, 0, 1.6), (0, 0, .5, .9), (.5, .9, 1, 0), (1, 0, 1, 1.6)),
    "Y": ((0, 1.6, .5, .8), (1, 1.6, .5, .8), (.5, 0, .5, .8)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
})


# ================================================================ helpers

def frame(n, up=(0, 1, 0)):
    """Normal, right and up as somebody sees them who stands in front of a face (Unity is left-handed)."""
    n = Vector(n).normalized()
    right = Vector(up).cross(-n).normalized()
    return n, right, (-n).cross(right).normalized()


def art(r, at, n, polys, key, t=.013, up=(0, 1, 0), tones=None):
    """Flat painted shapes [(right, up), ...] on a face with the normal n, t in front of it. One part, many polygons."""
    n, R, W = frame(n, up)
    o0 = Vector(at) + n * t
    bm = bmesh.new()
    for i, p in enumerate(polys):
        area = sum(p[k - 1][0] * p[k][1] - p[k][0] * p[k - 1][1] for k in range(len(p)))
        q = p if area > 0 else p[::-1]
        f = bm.faces.new([bm.verts.new(bev.U(*(o0 + R * x + W * y))) for x, y in q])
        f.material_index = tones[i] if tones else 0
    bm.normal_update()
    o = bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)
    o["decal"] = True
    return o


def rect(x, y, w, h):
    return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]


def disc(x, y, R, n=10, sq=1.0):
    return [(x + math.sin(2 * math.pi * i / n) * R, y + math.cos(2 * math.pi * i / n) * R * sq) for i in range(n)]


def bar(x0, y0, x1, y1, w, ext=0.0):
    a, e = Vector((x0, y0)), Vector((x1, y1))
    d = (e - a).normalized()
    q = Vector((-d.y, d.x)) * w / 2
    a, e = a - d * ext, e + d * ext
    return [tuple(a - q), tuple(e - q), tuple(e + q), tuple(a + q)]


def star(x, y, R, k=.42, n=5):
    return [(x + math.sin(math.pi * i / n) * (R if i % 2 == 0 else R * k), y + math.cos(math.pi * i / n) * (R if i % 2 == 0 else R * k)) for i in range(2 * n)]


def heart(x, y, R):
    return [(x, y - R), (x + .85 * R, y - .1 * R), (x + .9 * R, y + .45 * R), (x + .5 * R, y + .8 * R), (x, y + .42 * R),
            (x - .5 * R, y + .8 * R), (x - .9 * R, y + .45 * R), (x - .85 * R, y - .1 * R)]


def fir(x, y, R):
    return [(x, y + R), (x + .42 * R, y + .2 * R), (x + .2 * R, y + .2 * R), (x + .65 * R, y - .6 * R), (x + .12 * R, y - .6 * R), (x + .12 * R, y - R),
            (x - .12 * R, y - R), (x - .12 * R, y - .6 * R), (x - .65 * R, y - .6 * R), (x - .2 * R, y + .2 * R), (x - .42 * R, y + .2 * R)]


def text(r, line, at, n, size, key, w=.2, t=.013, gap=1.42, up=(0, 1, 0)):
    """Line of painted letters, at = middle of the line. size = width of a letter, height 1.6 times that."""
    polys, k = [], len(line)
    for i, ch in enumerate(line):
        if ch == " ":
            continue
        x = ((i - (k - 1) / 2) * gap - .5) * size
        for x0, y0, x1, y1 in STROKES[ch]:
            polys.append(bar(x + x0 * size, (y0 - .8) * size, x + x1 * size, (y1 - .8) * size, w * size, w * size / 2))
    return art(r, at, n, polys, key, t, up)


def foot(w, l, ch):
    """Rectangle with cut corners, half sizes."""
    return [(-w + ch, -l), (w - ch, -l), (w, -l + ch), (w, l - ch), (w - ch, l), (-w + ch, l), (-w, l - ch), (-w, -l + ch)]


def taper(r, p0, y0, p1, y1, key, tone=None):
    """Body between two footprints with the same number of corners."""
    n = len(p0)
    v = [(x, y0, z) for x, z in p0] + [(x, y1, z) for x, z in p1]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return mesh(r, v, f, key, [tone(i) if tone else 0 for i in range(n)] + [0, len(key.split()) - 1])


def polar(R, a, y=0.0):
    return (math.cos(a) * R, y, math.sin(a) * R)


def shell(r, v, f, key, tones, at=(0, 0, 0), rot=None):
    """Mesh with an open underside; faces must look away from the middle of the points."""
    mid = sum((Vector(p) for p in v), Vector()) / len(v) - Vector((0, .02, 0))
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*p)) for p in v]
    for q, k in zip(f, tones):
        p = [Vector(v[i]) for i in q]
        n = sum((p[i].cross(p[(i + 1) % len(p)]) for i in range(len(p))), Vector())
        if n.dot(sum(p, Vector()) / len(p) - mid) > 0:      # U() mirrors
            q = q[::-1]
        bm.faces.new([vs[i] for i in q]).material_index = k
    bm.normal_update()
    return bev._obj("p", bm, ms(key), at, bev._rot(rot, 0), r)


def pillow_outline(w, d, n, sq, jit, g):
    """Outline of a patch: an egg when small, a rectangle with a wavering edge when it covers a roof."""
    if max(w, d) < 1.0:
        out = []
        for i in range(n):
            a = 2 * math.pi * (i + .5) / n
            ca, sa = math.cos(a), math.sin(a)
            k = (abs(ca) ** sq + abs(sa) ** sq) ** (-1 / sq) * (1 - g.uniform(0, 2 * jit))
            out.append((ca * k * w / 2, sa * k * d / 2))
        return out
    x, z = w / 2, d / 2
    e = min(.22, .28 * min(w, d))
    pts = []
    for (x0, z0), (x1, z1) in (((x, -z + e), (x, z - e)), ((x - e, z), (-x + e, z)), ((-x, z - e), (-x, -z + e)), ((-x + e, -z), (x - e, -z))):
        L = math.hypot(x1 - x0, z1 - z0)
        m_ = max(1, round(L / 1.05))
        for i in range(m_ + 1):
            q = 0 if 0 < i < m_ and i % 2 == 0 else (g.uniform(.3, 1) * min(.16, .16 * min(w, d)) if 0 < i < m_ else g.uniform(0, .03))
            px, pz = x0 + (x1 - x0) * i / m_, z0 + (z1 - z0) * i / m_
            pts.append((px - math.copysign(q, px) if abs(x0 - x1) < 1e-6 else px, pz if abs(x0 - x1) < 1e-6 else pz - math.copysign(q, pz)))
    return pts


def snow(r, at, w, d, h, seed=0, n=10, rot=None, over=.03, sq=4.0, jit=.05, key=SNOW, sink=.03):
    """Pillow of snow on a top side: at = middle of that face, w x d its size. Blue below the bulge, bright on top."""
    g = random.Random(seed * 7 + 3)
    ring = [(x, z, g.uniform(.8, 1.15)) for x, z in pillow_outline(w, d, n, sq, jit, g)]
    n = len(ring)
    v = [(x, -sink, z) for x, z, _ in ring]
    ins = min(.2, min(w, d) * .5 * .34)
    for x, z, q in ring:
        L = math.hypot(x, z)
        v.append((x * (1 + over / L), h * .42 * q, z * (1 + over / L)))
    for x, z, q in ring:
        v.append((math.copysign(max(0, abs(x) - ins), x), h * .92 * q, math.copysign(max(0, abs(z) - ins), z)))
    long_ = max(w, d) / min(w, d) > 1.7     # two middles, or the facets of a long patch become splinters
    c0 = max(0, (max(w, d) - min(w, d)) / 2 * .8) if long_ else 0
    mids = [(c0, 1.05), (-c0, .98)] if long_ else [(0, 1.03)]
    v += [(m_, h * q, 0) if w >= d else (0, h * q, m_) for m_, q in mids]
    side = lambda i: 3 * n + (0 if len(mids) == 1 or ring[i][0 if w >= d else 1] > 0 else 1)
    f, t = [], []
    for i in range(n):
        j = (i + 1) % n
        f += [[i, j, n + j, n + i], [n + i, n + j, 2 * n + j, 2 * n + i], [2 * n + i, 2 * n + j, side(j), side(i)] if side(i) != side(j) else [2 * n + i, 2 * n + j, side(i)]]
        t += [0, 1, 2]
    o = shell(r, v, f, key, t, at, rot)
    o["held"] = True
    return o


def drift(r, w, d, h, seed, inner=.62, n=14, at=(0, 0, 0), sq=2.6, key="snow_d snow snow_l", dips=.35):
    """Ring of blown snow around something: outer edge on the ground, crest h high, then down into the thing."""
    g = random.Random(seed)
    v = []
    R = []
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        ca, sa = math.cos(a), math.sin(a)
        k = (abs(ca) ** sq + abs(sa) ** sq) ** (-1 / sq)
        R.append((ca * k * w / 2, sa * k * d / 2, 1 - g.uniform(0, dips), 1 - g.uniform(0, .05)))
    for q, y in ((1, 0), ((1 + inner) / 2 + .04, .62), (inner, 1)):
        for x, z, hh, k in R:
            v.append((x * q * k, y * h * hh, z * q * k))
    f, t = [], []
    for k in range(2):
        for i in range(n):
            j = (i + 1) % n
            f.append([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i])
            t.append(k + (1 if k and i % 3 == 0 else 0))
    f.append(list(range(2 * n, 3 * n)))
    t.append(2)
    return shell(r, v, f, key, t, at)


def fan_snow(r, perim, apex, share, t=.09, key=SNOW):
    """Snow that is left on a pointed roof: from the top down to share[i] of the way to perim[i]."""
    A = Vector(apex)
    n = len(perim)
    P = [A + (Vector(p) - A) * q for p, q in zip(perim, share)]
    up = Vector((0, 1, 0))
    v = [tuple(p - up * .03) for p in P] + [tuple(p + (A - p).normalized() * .07 + up * t) for p in P] + [tuple(A + up * (t + .03))]
    f, tn = [], []
    for i in range(n):
        j = (i + 1) % n
        f += [[i, j, n + j, n + i], [n + i, n + j, 2 * n]]
        tn += [0, 1 + i % 2]
    return shell(r, v, f, key, tn)


def log(r, p0, p1, rad, key="bark log_l", n=8, r1=None):
    """Round timber between two points, the cut ends in the second colour."""
    a, e = Vector(p0), Vector(p1)
    d = (e - a).normalized()
    u = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((0, 0, 1))).normalized()
    w = d.cross(u)
    r1 = rad if r1 is None else r1
    v = []
    for p, R in ((a, rad), (e, r1)):
        for i in range(n):
            q = 2 * math.pi * (i + .5) / n
            v.append(tuple(p + (u * math.cos(q) + w * math.sin(q)) * R))
    k = len(key.split()) - 1
    return mesh(r, v, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))], key, [0] * n + [k, k])


def ball(r, at, rad, key, n=6, tone=None):
    return rev(r, [(-rad, 0), (-rad * .45, rad * .88), (rad * .45, rad * .88), (rad, 0)], at, key, n, tone)


def cone(r, at, rad, h, key, n=4, rot=None):
    """Spike with its foot at at."""
    v = [polar(rad, 2 * math.pi * (i + .5) / n) for i in range(n)] + [(0, h, 0)]
    return mesh(r, v, [[i, (i + 1) % n, n] for i in range(n)] + [list(range(n))], key, None, at, rot)


def sag(p0, p1, drop, n):
    a, e = Vector(p0), Vector(p1)
    return [tuple(a.lerp(e, i / n) - Vector((0, drop * 4 * (i / n) * (1 - i / n), 0))) for i in range(n + 1)]


def rope(r, pts, w, key):
    return tube(r, pts, w * .707, key, 4 if w > .03 else 3)


def chain(r, lamp, p0, p1, drop, n, key=AMBER, rad=.055, wire="iron", off=.05, w=.022):
    """String of bulbs: the wire goes to r, the bulbs to the lamp group."""
    pts = sag(p0, p1, drop, n)
    rope(r, pts, w, wire)
    for i in range(n):
        a = (Vector(pts[i]) + Vector(pts[i + 1])) / 2
        bulb(lamp, a - Vector((0, off, 0)), rad, key)


def bulb(g, at, rad=.055, key=AMBER, n=5):
    return rev(g, [(-rad * 1.2, 0), (-rad * .3, rad), (rad * 1.1, rad * .45)], tuple(at), key, n)


def lantern(r, lamp, at, k=1.0, roof="iron", hang=True):
    """Storm lantern, at = middle of its foot. The glass goes to the lamp group."""
    x, y, z = at
    c(r, .13 * k, .05 * k, (x, y + .025 * k, z), roof, 6)
    rev(lamp, [(.02 * k, .085 * k), (.16 * k, .115 * k), (.325 * k, .08 * k)], (x, y, z), AMBER, 6)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .3
        s(r, (x + math.cos(a) * .125 * k, y + .03 * k, z + math.sin(a) * .125 * k), (x + math.cos(a) * .115 * k, y + .32 * k, z + math.sin(a) * .115 * k), .02 * k, roof)
    rev(r, [(.285 * k, .15 * k), (.4 * k, .06 * k), (.45 * k, .06 * k)], (x, y, z), roof, 6)
    if hang:
        s(r, (x, y + .43 * k, z), (x, y + .54 * k, z), .02 * k, roof)


def antler(r, at, q, k=1.0, key="bone", w=.05):
    """One side of a pair, q = -1 or 1; grows up and out from at."""
    P = lambda x, y, z: (at[0] + q * x * k, at[1] + y * k, at[2] + z * k)
    for a, e, t in ((P(0, 0, 0), P(.2, .26, -.12), 1.25), (P(.2, .26, -.12), P(.36, .62, -.02), 1.0), (P(.06, .08, -.04), P(.12, .22, .2), .8),
                    (P(.2, .25, -.12), P(.42, .34, .06), .8), (P(.3, .47, -.06), P(.5, .6, .1), .7)):
        s(r, a, e, w * k * t, key)


def swing(prefix, axis, a0, a1, steps=9, first=0):
    """Check: the arm moves from a0 to a1 degrees without cutting through anything that stands still."""
    def check(r):
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 0, 1)), "z": Vector((0, 1, 0))}[axis]
        return moved(r, prefix, [Matrix.Rotation(math.radians((-1 if axis == "y" else 1) * (a0 + (a1 - a0) * i / (steps - 1))), 4, ax) for i in range(first, steps)])
    return check


def lift(prefix, y0, y1, steps=7):
    """Check: the part moves along y from y0 to y1."""
    return lambda r: moved(r, prefix, [Matrix.Translation((0, 0, y0 + (y1 - y0) * i / (steps - 1))) for i in range(steps)])


def moved(r, prefix, moves):
    bpy.context.view_layer.update()
    ps = [o for o in r.children_recursive if o.type == 'EMPTY' and o.name.startswith(prefix)]
    still = [(o, _tree(o)) for o in meshes(r) if _owner(o, r) not in ps and not o.get("axle")]
    out = set() if ps else {prefix + " missing"}
    for p in ps:
        loc = p.matrix_world.translation
        for o in meshes(r):
            if _owner(o, r) is not p or o.get("axle"):
                continue
            for q in moves:
                t = _tree(o, Matrix.Translation(loc) @ q @ Matrix.Translation(-loc) @ o.matrix_world)
                out |= {f"{p.name} line {o['line']} x line {k['line']}" for k, tk in still if t.overlap(tk)}
    return sorted(out)[:8]


def both(*checks):
    return lambda r: [q for k in checks for q in k(r)]


# ================================================================ carousel

def legs(g, spots, key, w=.085, hoof=None):
    """spots: ((x, z, y), knee (dz, y), foot (dz, y)) for both sides."""
    for x, z, y, kz, ky, fz, fy in spots:
        for q in (-1, 1):
            e = .05 * q if z > 0 else -.03 * q     # left and right a little apart, it gallops
            s(g, (q * x, y, z), (q * x, ky, kz + e), w, key)
            s(g, (q * x, ky, kz + e), (q * x * 1.06, fy, fz + e), w * .7, hoof or key)


def saddle(g, w, y, z, key, trim="gold", l=.34):
    bx(g, (w, .07, l), (0, y, z), key)
    bx(g, (w + .022, .26, l * .4), (0, y - .12, z), trim)
    bx(g, (w * .7, .1, .07), (0, y + .065, z - l * .35), key)


def beast(r, at, yaw, kind, deco):
    """Carved forest animal of the carousel, nose towards local +z. at = middle of its belly."""
    g = grp("Beast", r, at, yaw)
    k = {"fox": 1.12, "wolf": 1.14}.get(kind, 1.28)     # long tails
    g.scale = (k, k, k)
    P = lambda prof, hw, key, bevel=0.0: prism(g, prof, hw, (0, 0, 0), key, bevel=bevel)
    ears = lambda x, z, y, h, key, w=.05, lean=0.0: [cone(g, (q * x, y, z), w, h, key, 4, rot=(lean, 0, -q * 14)) for q in (-1, 1)]
    if kind in ("stag", "white"):
        hide, dark = ("fur_w", "fur_l") if kind == "white" else ("log_l", "log_d")
        P([(-.5, -.1), (-.54, .12), (-.4, .22), (.3, .2), (.5, .1), (.46, -.14), (.2, -.2), (-.25, -.14)], .17, f"{dark} {hide} {hide}", .05)
        P([(.24, .12), (.48, -.02), (.7, .5), (.52, .68)], .095, hide)
        P([(.5, .6), (.56, .78), (.7, .78), (1.0, .6), (.97, .5), (.7, .5)], .085, hide)
        bx(g, (.12, .08, .06), (0, .56, .985), dark)
        ears(.1, .56, .74, .18, dark)
        for q in (-1, 1):
            antler(g, (q * .05, .76, .62), q, .95 if kind == "white" else .8, "gold" if kind == "white" else "bone", .062)
        legs(g, ((.1, .36, -.1, .64, -.2, .58, -.52), (.1, -.38, -.05, -.62, -.28, -.86, -.5)), hide, .085, dark)
        cone(g, (0, .14, -.5), .06, .2, "fur_w" if kind != "white" else dark, 4, rot=(-60, 0, 0))
        saddle(g, .37, .23, -.04, deco)
    elif kind == "fox":
        P([(-.46, -.08), (-.48, .08), (-.3, .16), (.3, .15), (.42, .05), (.36, -.14), (0, -.12)], .14, "red_d blaze blaze", .04)
        P([(.24, .1), (.36, -.1), (.56, .16), (.5, .36), (.34, .34)], .11, "blaze")
        P([(.34, .2), (.36, .44), (.54, .46), (.84, .28), (.82, .22), (.54, .16)], .115, "blaze")
        P([(.36, -.12), (.44, -.1), (.6, .16), (.8, .2), (.8, .24), (.5, .2)], .08, "cream")
        bx(g, (.06, .06, .05), (0, .28, .845), "iron")
        ears(.08, .42, .42, .2, "blaze", .065)
        P([(-.42, .06), (-.6, .02), (-.84, .18), (-.82, .42), (-.6, .3)], .1, "blaze", .04)
        P([(-.8, .14), (-1.0, .44), (-.79, .46)], .075, "cream")
        legs(g, ((.08, .3, -.06, .52, -.16, .66, -.32), (.08, -.36, -.02, -.54, -.2, -.76, -.3)), "blaze", .075, "bark_d")
        saddle(g, .31, .17, -.04, deco)
    elif kind == "bear":
        P([(-.55, -.16), (-.6, .1), (-.42, .3), (.1, .26), (.36, .36), (.54, .16), (.46, -.2), (0, -.26)], .26, "bark bark_l bark_l", .08)
        P([(.36, .04), (.4, .42), (.64, .46), (.76, .3), (.96, .24), (.96, .08), (.7, .0)], .17, "bark_l", .04)
        bx(g, (.13, .09, .06), (0, .2, .97), "bark_d")
        P([(.72, .1), (.972, .05), (.972, .13), (.74, .24)], .1, "canvas")
        for q in (-1, 1):
            c(g, .075, .07, (q * .15, .46, .52), "bark", 6, "z")
        legs(g, ((.17, .36, -.12, .46, -.3, .52, -.5), (.17, -.38, -.12, -.44, -.3, -.42, -.5)), "bark_l", .15, "bark")
        saddle(g, .55, .3, -.12, deco, l=.4)
    elif kind == "hare":
        P([(-.44, -.12), (-.5, .1), (-.3, .28), (0, .24), (.32, .16), (.4, .02), (.3, -.12), (-.1, -.12)], .16, "fur_l cream cream", .05)
        P([(.24, .14), (.3, .36), (.44, .42), (.66, .3), (.66, .2), (.42, .08)], .11, "cream", .03)
        for q in (-1, 1):
            prism(g, [(.32, .36), (.4, .38), (.22, .84), (.06, .92), (.12, .72)], .035, (q * .075, 0, 0), "cream")
            bx(g, (.02, .05, .05), (q * .115, .32, .5), "iron")
        ball(g, (0, .12, -.52), .1, "fur_w", 5)
        legs(g, ((.09, .26, -.06, .44, -.18, .62, -.26), (.105, -.3, -.02, -.43, -.22, -.8, -.38)), "cream", .08)
        saddle(g, .35, .27, -.1, deco, l=.3)
    elif kind == "boar":
        P([(-.52, -.12), (-.54, .1), (-.36, .24), (.1, .34), (.3, .3), (.48, .08), (.42, -.2), (0, -.22)], .2, "bark_d fur_d fur_d", .06)
        P([(.28, .2), (.4, -.1), (.82, -.08), (.84, .06), (.56, .24)], .14, "fur_d", .02)
        bx(g, (.16, .13, .05), (0, -.01, .85), "red_l")
        prism(g, [(-.34, .22), (-.1, .38), (.24, .46), (.4, .3), (.2, .28)], .035, (0, 0, 0), "bark_d")
        ears(.1, .42, .2, .14, "bark_d", .05)
        for q in (-1, 1):
            cone(g, (q * .12, .0, .74), .035, .18, "bone", 4, rot=(-10, 0, -q * 24))
        legs(g, ((.13, .32, -.14, .48, -.26, .5, -.44), (.13, -.36, -.08, -.5, -.24, -.62, -.42)), "fur_d", .09, "bark_d")
        saddle(g, .43, .28, -.12, deco)
    elif kind == "wolf":
        P([(-.5, -.08), (-.52, .1), (-.34, .19), (.3, .22), (.46, .06), (.38, -.18), (0, -.12)], .155, "rock_d rock rock", .05)
        P([(.16, .2), (.38, -.04), (.6, .2), (.52, .46), (.34, .44)], .14, "rock_d")
        P([(.36, .28), (.4, .52), (.58, .52), (.9, .34), (.88, .28), (.62, .2)], .11, "rock")
        P([(.6, .26), (.62, .17), (.84, .14), (.84, .2)], .07, "snow_d")
        bx(g, (.07, .07, .05), (0, .33, .9), "iron")
        ears(.08, .45, .5, .18, "rock_d", .062, -4)
        P([(-.46, .1), (-.72, -.02), (-1.04, -.1), (-.98, .06), (-.7, .18)], .08, "rock_d")
        legs(g, ((.085, .32, -.06, .56, -.16, .7, -.36), (.09, -.38, -.02, -.58, -.22, -.82, -.38)), "rock", .085, "rock_d")
        saddle(g, .34, .2, -.06, deco)
    elif kind == "owl":
        rev(g, [(-.44, .1), (-.3, .26), (.1, .31), (.36, .26), (.46, .29), (.72, .24), (.82, .1)], (0, 0, 0), "bark_l cream log_l", 8, lambda k, i: 1 if k < 3 and i in (1, 2) else (2 if k > 2 else 0))
        for q in (-1, 1):
            art(g, (q * .112, .6, .235), (0, .06, 1), [disc(0, 0, .108, 8)], "cream", .03)
            art(g, (q * .112, .6, .235), (0, .06, 1), [disc(0, 0, .07, 6)], "gold_l", .044)
            art(g, (q * .112, .6, .235), (0, .06, 1), [disc(0, 0, .034, 5)], "iron", .057)
            cone(g, (q * .17, .72, .06), .07, .22, "bark_l", 4, rot=(0, 0, -q * 20))
            prismz(g, [(q * .24, .3), (q * .62, .42), (q * .98, .3), (q * .84, .14), (q * .74, .16), (q * .62, .0), (q * .52, .04), (q * .4, -.12), (q * .24, -.1)], -.09, -.01, "bark log_l", lambda i: 0)
        cone(g, (0, .56, .24), .045, .14, "gold_d", 4, rot=(130, 0, 0))
        prism(g, [(-.14, -.2), (-.2, -.1), (-.56, -.42), (-.44, -.5)], .12, (0, 0, 0), "bark")
        bx(g, (.4, .07, .3), (0, .14, -.3), deco)
        bx(g, (.08, .3, .08), (0, .0, -.3), "gold")
    return g


BEASTS = (("stag", "red", .3), ("bear", "gold_d", .0), ("wolf", "red", .22), ("hare", "blue", .06), ("fox", "blue", .12), ("white", "red", .05), ("boar", "blue", .02), ("owl", "red", .3))


@prop("Forest_Carousel", (6.9, 5.5, 6.9), 5200, spins=(("Anim_Turn", "y"),))
def carousel(r):
    """Forest animals instead of horses. The white stag wears gold antlers. Platform, animals, roof and lamps turn together."""
    n = 16
    A = lambda i: 2 * math.pi * i / n
    # what stands: a plinth, two steps and the snow that blew against it
    rev(r, [(0, 3.36), (.16, 3.32), (.16, 2.6)], (0, 0, 0), "log_d log", n, lambda k, i: k)
    for k, a0 in enumerate((.35, 2.6, 4.2)):
        w, m_ = (1.1, .8, 1.4)[k], 6
        v, f, t = [], [], []
        for i in range(m_ + 1):
            q = math.sin(math.pi * i / m_)
            a = a0 + w * i / m_
            v += [polar(3.27, a, .15 + .02 * q), polar(3.36, a, .17 + .13 * q), polar(3.38 + .15 * q, a, 0)]
        for i in range(m_):
            j = 3 * i
            f += [[j, j + 1, j + 4, j + 3], [j + 1, j + 2, j + 5, j + 4]]
            t += [1, 0]
        shell(r, v, f, "snow_d snow_l", t)
    turn = grp("Anim_Turn", r)
    # platform: planks like the slices of a cake
    deck = rev(turn, [(.19, 3.12), (.36, 3.18), (.39, 3.12), (.39, .5)], (0, 0, 0), "red gold plank log_l", n, lambda k, i: (0, 1, 2 + i % 2, 2)[k])
    deck["held"] = True     # it glides just above the plinth
    for i in range(n):
        art(turn, (math.cos(A(i + .5)) * 3.15 * math.cos(math.pi / n), .272, math.sin(A(i + .5)) * 3.15 * math.cos(math.pi / n)), (math.cos(A(i + .5)), -.3, math.sin(A(i + .5))),
            [rect(0, 0, .5, .06)], "gold_l", .016)
    # drum with mirrors
    c(turn, .74, .3, (0, .5, 0), "red_d", 8)
    c(turn, .6, 3.2, (0, 2.15, 0), "cream", 8)
    rev(turn, [(3.1, .6), (3.5, .95), (3.84, 1.05), (3.92, .4)], (0, 0, 0), "gold red", 8, lambda k, i: 0 if k != 1 else 1)
    rev(turn, [(.64, .74), (.72, .72), (.72, .4)], (0, 0, 0), "gold", 8)
    ap = .6 * math.cos(math.pi / 8)
    for i in range(8):
        a = 2 * math.pi * (i + .5) / 8
        d = (math.cos(a), 0, math.sin(a))
        at = (d[0] * ap, 0, d[2] * ap)
        arch = lambda w, y0, y1: [(-w, y0), (w, y0), (w, y1), (w * .6, y1 + .13), (0, y1 + .18), (-w * .6, y1 + .13), (-w, y1)]
        art(turn, at, d, [arch(.19, .85, 2.75)], "gold", .014)
        if i % 2:
            art(turn, at, d, [arch(.15, .9, 2.72)], "red", .026)
            art(turn, at, d, [fir(0, 1.9, .26), star(0, 2.42, .1), star(0, 1.35, .1)], "cream gold_l gold_l", .038, tones=[0, 1, 2])
        else:
            art(turn, at, d, [arch(.15, .9, 2.72)], "ice", .026)
            art(turn, at, d, [[(-.14, 1.2), (.14, 1.75), (.14, 2.1), (-.14, 1.55)], [(-.14, 1.7), (.14, 2.25), (.14, 2.35), (-.14, 1.8)]], "ice_l", .038)
    # animals
    for i, (kind, deco, y) in enumerate(BEASTS):
        a = 2 * math.pi * i / 8 + .2
        R = 2.42 if i % 2 == 0 else 2.14
        x, _, z = polar(R, a)
        y += 1.28
        c(turn, .035, 3.55, (x, 2.15, z), "gold_l", 6)
        c(turn, .075, .06, (x, .41, z), "gold_d", 6)
        beast(turn, (x, y, z), 180 - math.degrees(a), kind, deco)
    # roof: stripes, painted boards round the rim, scallops, the rest of the snow
    Rr, ye, ya = 2.72, 3.92, 4.94
    rim = [polar(Rr, A(i), ye) for i in range(n)]
    rev(turn, [(ye - .02, Rr), (ye + .42, 1.6), (ya, .26)], (0, 0, 0), "red cream", n, lambda k, i: i % 2)
    rev(turn, [(3.52, 2.76), (3.96, 2.88), (4.0, 2.78), (3.88, 2.64), (3.52, 2.64)], (0, 0, 0), "red_d cream gold gold_d", n,
        lambda k, i: (i % 2, 2, 2, 3, 3)[k], closed=True)
    for i in range(n):
        a, q = A(i + .5), math.cos(math.pi / n)
        d = Vector((math.cos(a), -.27, math.sin(a)))
        at = (math.cos(a) * 2.82 * q, 3.74, math.sin(a) * 2.82 * q)
        art(turn, at, d, [star(0, 0, .17) if i % 2 == 0 else fir(0, 0, .19)], "gold_l" if i % 2 == 0 else "pine", .018)
        v = [polar(2.74, A(i) + .01, 3.54), polar(2.74, A(i + 1) - .01, 3.54), polar(2.77 * q, A(i + .75), 3.36), polar(2.77 * q, a, 3.29), polar(2.77 * q, A(i + .25), 3.36)]
        v += [tuple(Vector(p) - Vector((math.cos(a), 0, math.sin(a))) * .03) for p in v]
        mesh(turn, v, [[0, 1, 2, 3, 4], [9, 8, 7, 6, 5]] + [[k, k + 1, k + 6, k + 5] for k in range(1, 4)] + [[4, 0, 5, 9]], "gold cream", [i % 2] * 6)
    g = random.Random(5)
    sh = [.6 + .13 * math.sin(2 * A(i) + .6) + .05 * math.sin(5 * A(i)) + g.uniform(-.03, .05) for i in range(n)]
    fan_snow(turn, [(x, ye + .06, z) for x, _, z in rim], (0, ya - .02, 0), sh, .1)
    for i, w in ((5, .85), (9, .6), (14, 1.0)):
        a = A(i + .5)
        snow(turn, polar(2.5, a, 4.01), .3, w, .1, i, 7, rot=(0, -math.degrees(a), 0), sink=.06)
    c(turn, .3, .12, (0, 5.05, 0), "gold", 8)
    ball(turn, (0, 5.15, 0), .12, "gold_l", 7)
    prismz(turn, star(0, 5.3, .22), -.035, .035, "gold_l")
    # ring of lamps: sixteen on the corners of the rim. Glass first, so the first material is the lamp
    ring = pivot(turn, "Light_Ring")
    for i in range(n):
        x, y, z = polar(2.92, A(i), 3.78)
        rev(ring, [(-.13, .06), (.0, .13), (.13, .06)], (x, y, z), AMBER, 6)
    for i in range(n):
        bx(ring, (.09, .09, .09), polar(2.82, A(i), 3.78), "gold", rot_y=-math.degrees(A(i)))
    col(r, "Column", (1.6, 3.8, 1.6), (0, 1.9, 0))
    for y in (0, 45, 90, 135):
        col(r, "Edge", (6.4, .39, 2.65), (0, .195, 0), y)
    NOTES["Forest_Carousel"] = ("Anim_Turn turns around +y, the animals look into the direction of positive angles. Light_Ring hangs below Anim_Turn and turns "
                                "with it: slot 0 of its mesh is the glowing glass, slot 1 the brass socket. Column solid, platform 0.39 m high.")


# ================================================================ nutcracker

@prop("Forest_Nutcracker", (1.6, 4.0, 1.3), 1500)
def nutcracker(r):
    """Four metres of painted wood. The jaw hangs open, the eyes are a little too wide."""
    b(r, (1.5, .3, 1.24), (0, .15, 0), "log_d", bevel=.04)
    bx(r, (1.36, .1, 1.1), (0, .34, 0), "gold_d")
    art(r, (0, .15, .62), (0, 0, 1), [rect(0, 0, 1.2, .16)], "gold", .012)
    for q in (-1, 1):
        b(r, (.34, .22, .56), (q * .22, .48, .08), "iron", bevel=.05)
        c(r, .17, .52, (q * .22, .8, 0), "iron", 8)
        c(r, .185, .07, (q * .22, 1.05, 0), "gold", 8)
        c(r, .15, .5, (q * .22, 1.3, 0), "cream", 8)
    # coat, belt, buttons, braid
    taper(r, foot(.5, .34, .12), 1.42, foot(.4, .29, .1), 1.78, "red_d red", lambda i: i % 2)
    taper(r, foot(.41, .3, .1), 1.76, foot(.41, .3, .1), 1.88, "iron")
    taper(r, foot(.4, .29, .1), 1.86, foot(.52, .34, .12), 2.5, "red red_l", lambda i: i % 2)
    taper(r, foot(.51, .33, .12), 2.48, foot(.3, .24, .08), 2.585, "red_l")
    bx(r, (.16, .16, .06), (0, 1.82, .31), "gold_l")
    for i in range(3):
        y = 2.02 + i * .18
        z = .29 + (y - 1.86) / .64 * .05
        art(r, (0, y, z), (0, -.08, 1), [bar(-.24, .04, 0, 0, .045), bar(0, 0, .24, .04, .045)], "gold", .014)
        art(r, (0, y, z), (0, -.08, 1), [disc(-.1, .0, .05, 6), disc(.1, .0, .05, 6)], "gold_l", .027)
    # arms: one on the hip side, one holds the sabre up
    for q in (-1, 1):
        rev(r, [(2.36, .1), (2.42, .22), (2.52, .2), (2.58, .04)], (q * .58, 0, 0), "gold gold_l", 8, lambda k, i: 0 if k < 1 else 1)
        c(r, .125, .62, (q * .6, 2.08, 0), "red", 8)
    c(r, .15, .1, (-.6, 1.8, 0), "gold", 7)
    c(r, .115, .22, (-.6, 1.66, 0), "red_d", 7)
    ball(r, (-.6, 1.48, 0), .13, "cream", 6)
    c(r, .15, .1, (.6, 1.78, .02), "gold", 7)
    s(r, (.6, 1.8, 0), (.6, 1.82, .42), .2, "red")
    ball(r, (.6, 1.83, .48), .13, "cream", 6)
    bx(r, (.1, .05, .3), (.6, 1.95, .48), "gold")
    mesh(r, [(.58, 1.95, .42), (.62, 1.95, .42), (.62, 1.95, .54), (.58, 1.95, .54), (.58, 2.75, .47), (.62, 2.75, .47), (.62, 2.7, .58), (.58, 2.7, .58), (.6, 3.0, .6)],
         [[0, 1, 2, 3], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [4, 5, 8], [5, 6, 8], [6, 7, 8], [7, 4, 8]], "ice_l")
    # head: far too big
    c(r, .2, .2, (0, 2.62, 0), "bone", 7)
    taper(r, foot(.4, .33, .1), 2.94, foot(.43, .36, .1), 3.36, "bone cream", lambda i: i % 2)
    bx(r, (.6, .3, .4), (0, 2.82, -.08), "bone")
    art(r, (0, 2.82, .12), (0, 0, 1), [rect(0, 0, .56, .3)], "red_d", .02)
    # the jaw hangs: lower lip, teeth above and below
    b(r, (.5, .14, .5), (0, 2.67, .16), "bone", bevel=0)
    for i in range(6):
        x = -.2 + i * .08
        bx(r, (.066, .085, .05), (x, 2.915, .315), "snow_l")
        if i != 1:
            bx(r, (.066, .08, .05), (x, 2.77, .37), "snow_l")
    # beard, moustache, hair
    mesh(r, [(-.24, 2.64, .425), (.24, 2.64, .425), (.17, 2.4, .5), (0, 2.18, .5), (-.17, 2.4, .5), (-.24, 2.64, .3), (.24, 2.64, .3), (.17, 2.4, .32), (0, 2.18, .34), (-.17, 2.4, .32)],
         [[0, 1, 2, 3, 4], [5, 6, 7, 8, 9], [0, 1, 6, 5], [1, 2, 7, 6], [2, 3, 8, 7], [3, 4, 9, 8], [4, 0, 5, 9]], "fur_w fur_l", [0, 1, 0, 1, 1, 1, 1])
    for q in (-1, 1):
        prismz(r, [(q * .004, 3.03), (q * .14, 3.05), (q * .34, 2.99), (q * .38, 3.1), (q * .29, 3.06), (q * .12, 3.12), (q * .004, 3.09)], .32, .43, "fur_w")
        bx(r, (.14, .64, .5), (q * .43, 2.98, -.12), "fur_w")
        bx(r, (.16, .16, .4), (q * .45, 2.6, -.12), "fur_l")
        # eyes: white all round, pinpoint pupils that look down at you
        art(r, (q * .165, 3.215, .345), (0, -.07, 1), [disc(0, 0, .115, 9)], "snow_l", .018)
        art(r, (q * .165, 3.215, .345), (0, -.07, 1), [disc(0, -.03, .046, 6)], "iron", .031)
        art(r, (q * .165, 3.215, .345), (0, -.07, 1), [bar(-q * .12, .1, q * .12, .19, .055)], "bark_d", .044)
        art(r, (q * .29, 3.05, .335), (0, -.07, 1), [disc(0, .0, .07, 7)], "red_l", .018)
    cone(r, (0, 3.12, .33), .07, .2, "bone", 4, rot=(68, 0, 0))
    bx(r, (.42, .66, .1), (0, 2.95, -.36), "fur_w")
    # a crack from the brow to the jaw
    art(r, (.05, 3.2, .345), (0, -.07, 1), [[(.0, .16), (.03, .16), (-.0, .06), (.02, -.02), (-.02, -.06), (-.03, -.0), (-.03, .07)]], "bark_d", .06)
    # hat
    taper(r, foot(.46, .39, .11), 3.32, foot(.46, .39, .11), 3.44, "gold")
    taper(r, foot(.42, .35, .1), 3.42, foot(.48, .41, .12), 3.86, "iron")
    prism(r, [(.36, 3.36), (.45, 3.34), (.45, 3.37), (.36, 3.42)], .3, (0, 0, 0), "iron_l")
    art(r, (0, 3.64, .38), (0, -.13, 1), [star(0, 0, .16)], "gold_l", .016)
    snow(r, (0, 3.86, 0), .96, .82, .15, 2, 10)
    for q in (-1, 1):
        snow(r, (q * .6, 2.56, 0), .3, .34, .08, 4 + q, 7)
        snow(r, (q * .56, .39, -.3), .3, .5, .1, 8 + q, 7)
    # lever at the back
    s(r, (0, 2.9, -.38), (0, 2.2, -.62), .1, "log_d")
    # shells and a mitten nobody came back for
    for x, z, a in ((-.5, .4, 0), (.52, .3, 1), (.45, .5, 2)):
        ball(r, (x, .43, z), .07, "log_l", 5)
    b(r, (.12, .06, .2), (-.3, .41, .48), "red_l", rot_y=30)
    col(r, "Body", (1.5, 4.0, 1.24), (0, 2.0, 0))


# ================================================================ traps

@prop("Forest_BearTrap", (1.0, .24, 1.0), 620, own_check=both(swing("Anim_Jaw_R", "z", 0, 80), swing("Anim_Jaw_L", "z", 0, -80)))
def bear_trap(r):
    """Lies open. Black iron on white snow, the pan in the middle is red."""
    v = [polar(R, 2 * math.pi * i / 12, y) for R, y in ((.5, .0), (.44, .022)) for i in range(12)]
    shell(r, v, [[i, (i + 1) % 12, 12 + (i + 1) % 12, 12 + i] for i in range(12)] + [list(range(12, 24))], "snow_s", [0] * 13)
    bx(r, (.07, .03, .66), (0, .027, 0), "iron_l")
    c(r, .05, .07, (0, .04, 0), "iron", 6)
    bx(r, (.6, .03, .07), (0, .034, 0), "iron_l")
    c(r, .13, .04, (0, .082, 0), "red_l", 8)
    c(r, .07, .03, (0, .11, 0), "red_d", 6)
    for q in (-1, 1):       # hinges and leaf springs
        axle(bx(r, (.145, .11, .06), (0, .065, q * .4), "iron"))
        prism(r, [(q * .36, .02), (q * .5, .03), (q * .5, .06), (q * .4, .12), (q * .36, .1)], .055, (0, 0, 0), "rust")
    for name, sg in (("Anim_Jaw_L", -1), ("Anim_Jaw_R", 1)):
        j = grp(name, r, (0, .07, 0))
        k = 7
        A = [math.pi * i / k for i in range(k + 1)]
        pt = lambda a, R=.37, y=0.0: (sg * math.sin(a) * R, y, math.cos(a) * R)
        axle(tube(j, [pt(.04 + a * .975) for a in A], .037, "iron", 4))
        for i in range(1, 7):
            a = A[0] + math.pi * (i + (.0 if sg > 0 else .5)) / 7.5 + .05
            cone(j, pt(a, .36, .015), .036, .15, "steel_l", 4)
    # chain to a peg, and a rag the hunters tied on so they would not step in themselves
    pts = [(.3, .03, -.33), (.36, .03, -.42), (.43, .03, -.4)]
    rope(r, pts, .035, "iron_l")
    log(r, (.43, 0, -.42), (.45, .22, -.44), .03, "log_l", 5)
    decal(r, [(.44, .2, -.45), (.33, .17, -.46), (.35, .09, -.47), (.44, .13, -.45)], .01, "red_l", (0, 0, -1))
    decal(r, [(.44, .2, -.45), (.33, .17, -.46), (.35, .09, -.47), (.44, .13, -.45)], .01, "red_l", (0, 0, 1))
    NOTES["Forest_BearTrap"] = "Open in the file. Closed: Anim_Jaw_R +80 degrees, Anim_Jaw_L -80 degrees around local z (Unity). Hinge at y 0.07."


@prop("Forest_NetTrap", (2.5, 2.86, 2.5), 1400, own_check=lift("Anim_Net", -.12, -1.95))
def net_trap(r):
    """A net with stones in its hem hangs between four bent poles."""
    H = 2.7
    for i, (qx, qz) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        pts = [(qx * 1.1, 0, qz * 1.1), (qx * 1.13, 1.5, qz * 1.13), (qx * 1.02, H + (.1, 0, .14, .04)[i], qz * 1.02)]
        log(r, pts[0], pts[1], .065, "bark log_l", 6, .055)
        log(r, pts[1], pts[2], .055, "bark log_l", 6, .035)
        s(r, pts[2], (0, H + .06 + .02 * i, 0), .035, "cream_d")      # ropes across, the net hangs from them
        # rags, seen from every side
        x, z = qx * 1.1, qz * 1.1
        y = 2.0 + .1 * i
        bx(r, (.15, .1, .15), (x, y, z), "red_l")
        prismz(r, [(x, y), (x - qx * .06, y - .34), (x + qx * .02, y - .28), (x + qx * .07, y - .36), (x + qx * .06, y)], z + qz * .07, z + qz * .1, "red_l")
        snow(r, (qx * 1.1, 0, qz * 1.1), .3, .3, .13, i, 6, sink=0)
    net = grp("Anim_Net", r, (0, H, 0))
    k, W = 6, .9
    y = lambda u, v: -.12 - .5 * max(abs(u), abs(v)) ** 1.6 + .14 * abs(u * v) ** 2
    P = lambda i, j: (W * (2 * i / k - 1), y(2 * i / k - 1, 2 * j / k - 1), W * (2 * j / k - 1))
    for i in range(k + 1):
        w, key = (.05, "log_l") if i in (0, k) else (.034, "cream")
        rope(net, [P(i, j) for j in range(k + 1)], w, key)
        rope(net, [(x, y_ + .012, z) for x, y_, z in (P(j, i) for j in range(k + 1))], w, key)
    s(net, (0, -.14, 0), (0, .06, 0), .05, "cream_d")
    g = random.Random(4)
    for i, j in ((0, 0), (0, 3), (0, 6), (3, 0), (3, 6), (6, 0), (6, 3), (6, 6)):
        x, yy, z = P(i, j)
        b(net, (.2, .18, .17), (x, yy - .1, z), "rock_d rock rock_l", rot_y=g.uniform(0, 90), taper=.75)
    # the trigger: a loop on the ground with bait
    hoop(r, .5, .022, (0, .03, 0), "log_l", 12, 4)
    rope(r, [(.49, .03, .1), (1.03, .05, 1.0), (1.13, .5, 1.1), (1.15, 1.45, 1.15)], .028, "log_l")
    b(r, (.26, .1, .16), (.02, .06, .02), "red red_l red_l", rot_y=25)
    s(r, (.1, .08, .06), (.28, .1, .16), .05, "bone")
    NOTES["Forest_NetTrap"] = "Anim_Net falls straight down: local y 2.70 -> 0.80 (move by -1.9). Free height below it 1.95 m. Poles stand at x, z = +-1.1."


@prop("Forest_LogTrap", (5.0, 3.77, 1.75), 1000, own_check=swing("Anim_Log", "x", -72, 72, 13))
def log_trap(r):
    """A trunk with iron spikes on two ropes, between two trestles."""
    Y0 = 3.55
    for q in (-1, 1):
        for z in (-.68, .68):
            log(r, (q * 2.32 + z * .03, 0, z), (q * 2.2 + z * .03, Y0 + .16, -z * .12), .1, "bark log_l", 7, .08)
            snow(r, (q * 2.32, 0, z), .36, .32, .14, int(q + 2 * z + 4), 6, sink=0)
        s(r, (q * 2.27, 1.4, -.5), (q * 2.27, 1.4, .5), .09, "bark_l")
        for y in (.95, 2.3):        # red paint: keep out
            for z in (-1, 1):
                t = y / (Y0 + .16)
                zz = z * (.68 - t * .77)
                c(r, .115, .3, (q * (2.32 - .12 * t), y, zz), "red_l", 7, rot=(-z * 11.7, 0, 0))
        b(r, (.3, .3, .3), (q * 2.2, Y0, 0), "cream_d", bevel=0)
    beam = log(r, (-2.5, Y0, 0), (2.5, Y0, 0), .115, "bark log_l", 8)
    axle(beam)
    snow(r, (0, Y0 + .1, 0), 4.2, .2, .11, 3, 12)
    sw = grp("Anim_Log", r, (0, Y0, 0))
    L = -2.45
    log(sw, (-1.75, L, 0), (1.75, L, 0), .28, "log_d log_l", 9, .25)
    for q in (-1, 1):
        axle(c(sw, .15, .16, (q * 1.15, 0, 0), "cream_d", 8, "x"))
        for z in (-.09, .09):
            axle(s(sw, (q * 1.15, 0, z), (q * 1.15, L, z * 2.6), .045, "cream_d"))
        c(sw, .3, .16, (q * 1.15, L, 0), "cream_d", 9, "x")
        c(sw, .3, .24, (q * .62, L, 0), "red_l", 9, "x")
        art(sw, (q * 1.75, L, 0), (q, 0, 0), [disc(0, 0, .15, 8)], "log", .012)
    for q in (-1, 1):
        for i, x in enumerate((-1.45, -.88, -.3, .3, .88, 1.45)):
            for dy in ((.0,) if i % 2 else (.13, -.13)):
                cone(sw, (x, L + dy, q * .2), .055, .32, "iron_l", 4, rot=(q * 90 + dy * -60 * q, 0, 0))
    snow(sw, (0, L + .245, 0), 3.1, .24, .1, 6, 12)
    NOTES["Forest_LogTrap"] = ("Anim_Log hangs straight down in the file, pivot on the beam at y 3.55, turns around local x. Pulled back: x = 65 (towards -z) or -65 "
                               "(towards +z). The trunk hangs 2.45 m below the pivot, middle at y 1.10, half length 1.75.")


# ================================================================ sled

@prop("Forest_Sled", (1.2, .95, 2.2), 1000)
def sled(r):
    """Red racing sled with the number 7. It wants to go."""
    X = .44
    for q in (-1, 1):
        pts = [(q * X, .035, -1.02), (q * X, .035, .55), (q * X, .12, .82), (q * X, .3, .99), (q * X, .5, 1.02), (q * X, .6, .9)]
        rope(r, pts, .07, "iron_l")
        up = [(q * X, .4, -1.015), (q * X, .4, .72), (q * X, .56, .9)]
        rope(r, up, .1, "red_d")
        for z in (-.85, -.2, .45):
            s(r, (q * (X + .06), .04, z), (q * (X - .04), .4, z), .075, "log_l")
        s(r, (q * X, .06, .45), (q * X, .38, .78), .05, "log_l")
        # hand rail
        rope(r, [(q * (X + .11), .44, -.9), (q * (X + .13), .62, -.7), (q * (X + .13), .62, .3), (q * (X + .08), .44, .55)], .05, "gold")
        s(r, (q * (X + .12), .61, -.2), (q * (X + .04), .42, -.2), .045, "gold")
    for z in (-.85, -.2, .45):
        bx(r, (1.0, .06, .1), (0, .4, z), "log_l")
    for i in range(5):
        x = (i - 2) * .185
        L = (1.72, 1.86, 1.94, 1.86, 1.72)[i]
        bx(r, (.165, .05, L), (x, .465, -1.0 + L / 2), "red" if i % 2 == 0 else "cream")
    # curled front with the number
    prism(r, [(.8, .44), (.9, .49), (1.04, .74), (1.0, .78), (.86, .55), (.76, .5)], .4, (0, 0, 0), "red red_l red_l")
    n = Vector((0, -.5, 1)).normalized()
    art(r, (0, .615, .97), n, [disc(0, 0, .13, 10)], "cream", .014)
    text(r, "7", (0, .615, .97), n, .09, "red_d", .26, .027)
    # seat: fur over a cushion, back rest
    b(r, (.74, .1, .86), (0, .53, -.5), "leather_d leather leather", bevel=0)
    snow(r, (0, .575, -.52), .8, .62, .07, 3, 10, key="fur_d fur fur_l", over=.05, jit=.1)
    prism(r, [(-.985, .455), (-.905, .455), (-1.02, .92), (-1.09, .92)], .4, (0, 0, 0), "red_d red red_l")
    bx(r, (.86, .06, .1), (0, .925, -1.05), "gold")
    n = Vector((0, .2, -1)).normalized()
    art(r, (0, .7, -1.04), (0, .23, -1), [star(0, 0, .15)], "gold_l", .016)
    # lantern on the bow, reins
    s(r, (.3, .7, .98), (.3, .74, .72), .04, "iron")
    art(r, (0, .49, .35), (0, 1, 0), [disc(0, 0, .23, 12)], "gold_l", .014, up=(0, 0, 1))
    art(r, (0, .49, .35), (0, 1, 0), [disc(0, 0, .195, 12)], "cream", .026, up=(0, 0, 1))
    text(r, "7", (0, .49, .35), (0, 1, 0), .15, "red_d", .26, .038, up=(0, 0, 1))
    lamp = grp("GRP_Light_Sled", r)
    lantern(r, lamp, (.3, .485, .74), .52)
    rope(r, [(-.34, .75, .99), (-.3, .56, .72), (-.33, .5, .3), (-.22, .5, .0)], .035, "gold_l")
    point(r, "Seat", (0, .58, -.45))
    col(r, "Sled", (1.1, .6, 2.1), (0, .3, 0))
    NOTES["Forest_Sled"] = "Drives towards +z. Seat = where the player sits, runners stand on y 0."


# ================================================================ market stalls

def booth(r, wall, dark, post, W=1.3, H=2.1):
    """Wooden stall: back at z -1.15, counter out to z +1.2, open to the front above 1 m."""
    bx(r, (2 * W + .15, .12, 1.86), (0, .06, -.28), "log_d")
    for q in (-1, 1):
        bx(r, (.09, H - .12, 1.5), (q * (W - .06), .09 + (H - .12) / 2, -.37), wall)
        for z in (-1.1, .5):
            bx(r, (.15, H, .15), (q * (W - .02), .02 + H / 2, z), post)
        art(r, (q * (W - .015), 0, -.33), (q, 0, 0), [rect(-.56 + k * .28, 1.1, .03, 1.85) for k in range(5)], dark, .012)
    bx(r, (2 * W - .15, H - .17, .09), (0, .1 + (H - .17) / 2, -1.09), wall)
    art(r, (0, 0, -1.135), (0, 0, -1), [rect(-1.05 + k * .3, 1.1, .03, 1.85) for k in range(8)], dark, .012)
    bx(r, (2 * W - .15, .9, .1), (0, .55, .5), wall)
    art(r, (0, 0, .55), (0, 0, 1), [rect(-1.05 + k * .3, .55, .03, .8) for k in range(8)], dark, .012)
    bx(r, (2 * W + .2, .08, .83), (0, 1.02, .78), "plank")
    for q in (-1, 1):
        s(r, (q * .95, .98, 1.08), (q * .95, .5, .56), .07, post)
    art(r, (0, 1.4, -1.045), (0, 0, 1), [rect(0, 0, 2 * W - .3, 1.3)], "bark_d", .015)
    bx(r, (2 * W - .3, .05, .3), (0, 1.35, -.9), "plank_d")


def stall_col(r, h=2.4):
    col(r, "Stall", (2.8, h, 1.75), (0, h / 2, -.28))
    col(r, "Counter", (2.8, 1.06, .62), (0, .53, .88))


def hang_rail(r, y, z, key):
    """Rod under the eave, carried by the two front posts."""
    s(r, (-1.27, y, z), (1.27, y, z), .045, key)
    for q in (-1, 1):
        s(r, (q * 1.25, y, .45), (q * 1.25, y, z + .03), .06, key)


def gable(r, W, zf, zb, ye, yr, key, t=.09, zr=None):
    """Gable roof, ridge along x."""
    zr = (zf + zb) / 2 if zr is None else zr
    return prism(r, [(zf, ye), (zr, yr), (zb, ye), (zb, ye + t), (zr, yr + t * 1.2), (zf, ye + t)], W, (0, 0, 0), key)


def slope_snow(r, x, y0, z0, y1, z1, w, share, h, seed, n=12, t=.1):
    """Snow on a slope from the eave (y0, z0) to the ridge (y1, z1); share = part of the slope that is covered."""
    a = Vector((0, y0, z0))
    e = Vector((0, y1, z1))
    d = e - a
    p = a + d * (1 - share / 2)
    ang = math.degrees(math.atan2(d.y, abs(d.z))) * (1 if z0 > z1 else -1)
    return snow(r, (x, p.y + .0, p.z), w, d.length * share, h, seed, n, rot=(ang, 0, 0))


def gingerbread(r, at, R, n, sd=0, tie=True):
    """Heart with icing."""
    n = Vector(n).normalized()
    N, X, Y_ = frame(n)
    pts = [tuple(Vector(at) + X * x + Y_ * y) for x, y in heart(0, 0, R)]
    sheet_poly(r, pts, .05, "log_l", tuple(n), back=True)
    e = [bar(*p, *q, R * .11, R * .03) for p, q in zip(heart(0, .02 * R, R * .8), heart(0, .02 * R, R * .8)[1:] + heart(0, .02 * R, R * .8)[:1])]
    art(r, at, n, e, ("cream", "red_l", "snow_l")[sd % 3], .063)
    art(r, at, n, [star(0, .1 * R, R * .3) if sd % 2 else heart(0, .1 * R, R * .3)], ("red_l", "cream", "gold_l")[sd % 3], .077)


@prop("Forest_Stall_A", (3.0, 3.27, 2.5), 2150)
def stall_a(r):
    """Sweets: gingerbread hearts, sugar canes, jars."""
    booth(r, "red", "red_d", "cream")
    zr = -.35
    gable(r, 1.48, .72, -1.27, 2.02, 2.68, "log_d", zr=zr)
    slope_snow(r, 0, 2.11, .72, 2.78, zr, 2.82, .9, .15, 1)
    slope_snow(r, 0, 2.11, -1.27, 2.78, zr, 2.82, .94, .15, 2)
    for q in (-1, 1):       # sugar icing on the gable ends
        prism(r, [(-1.05, 2.05), (.5, 2.05), (zr, 2.62)], .03, (q * 1.24, 0, 0), "red")
        art(r, (q * 1.27, 2.27, zr), (q, 0, 0), [heart(0, 0, .17)], "cream", .014)
        # sugar canes as posts
        pts = [(q * 1.38, .0, 1.12), (q * 1.38, 1.62, 1.12), (q * 1.32, 1.8, 1.12), (q * 1.16, 1.86, 1.12), (q * 1.02, 1.78, 1.12), (q * .98, 1.62, 1.12)]
        tube(r, pts, .075, "snow_l", 6)
        for k in range(6):
            c(r, .085, .11, (q * 1.38, .2 + k * .26, 1.12), "red_l", 6, rot=(0, 0, 18))
        c(r, .085, .1, (q * 1.16, 1.86, 1.12), "red_l", 6, "x")
        c(r, .085, .1, (q * .985, 1.67, 1.12), "red_l", 6)
        snow(r, (q * 1.38, 0, 1.12), .24, .24, .12, 5 + q, 6, sink=0)
    # the big heart on the roof, both sides
    s(r, (0, 2.7, zr), (0, 2.95, zr), .1, "log_d")
    prismz(r, [(x, y) for x, y in heart(0, 2.95, .4)], zr - .07, zr + .07, "log_l")
    for k in (-1, 1):
        art(r, (0, 2.95, zr + k * .07), (0, 0, k), [bar(*p, *q, .05, .012) for p, q in zip(heart(0, 0, .33), heart(0, 0, .33)[1:] + heart(0, 0, .33)[:1])], "snow_l", .013)
        text(r, "SWEETS", (0, 3.0, zr + k * .07), (0, 0, k), .054, "cream", .28, .027)
    # goods
    for i, x in enumerate((-.92, -.46, 0, .46, .92)):
        s(r, (x, 2.0, .665), (x, 1.64, .665), .02, "red_l")
        gingerbread(r, (x, 1.62 - .04 * (i % 2), .64), .19, (0, 0, 1), i)
    hang_rail(r, 1.99, .66, "log_l")
    for i, (x, key, top) in enumerate(((-.98, "red_l", "gold"), (-.72, "gold_l", "red"), (-.46, "pine_l", "gold"))):
        c(r, .11, .26, (x, 1.17, .72), key, 7)
        c(r, .12, .05, (x, 1.32, .72), top, 7)
    for x, z in ((.0, .85), (.42, .9)):         # trays with hearts and buns
        bx(r, (.36, .05, .44), (x, 1.07, z), "log_l")
    art(r, (0, 1.095, .85), (0, 1, 0), [heart(-.08, .1, .08), heart(.08, .1, .08), heart(-.08, -.1, .08), heart(.08, -.1, .08)], "log cream red_l log", .012, up=(0, 0, -1), tones=[0, 1, 2, 3])
    for x, z in ((.33, .78), (.5, .8), (.34, 1.0), (.51, 1.02)):
        ball(r, (x, 1.13, z), .075, "log_l", 6)
    c(r, .13, .22, (.92, 1.15, .84), "blue", 7)      # a pot of small canes
    for i, (dx, dz) in enumerate(((-.05, .02), (.05, .04), (0, -.05))):
        s(r, (.92 + dx, 1.2, .84 + dz), (.92 + dx * 2.4, 1.52, .84 + dz * 2.4), .035, ("red_l", "snow_l", "red_l")[i])
    for i in range(6):
        c(r, .09, .2, (-.95 + i * .38, 1.46, -.9), ("red_l", "gold_l", "cream")[i % 3], 6)
    lamp = grp("GRP_Light_Stall", r)
    chain(r, lamp, (-1.45, 2.05, .75), (1.45, 2.05, .75), .12, 9, off=.04)
    stall_col(r)


@prop("Forest_Stall_B", (2.9, 3.24, 2.5), 2100)
def stall_b(r):
    """Punch, sold out of a barrel big enough to stand in."""
    R, yc, n = 1.32, 1.36, 16
    rev(r, [(-1.1, R - .16), (-.3, R), (.35, R - .02), (.86, R - .14), (.86, R - .24), (-1.1, R - .26)], (0, yc, 0), "log log_l log_d", n,
        lambda k, i: 2 if k > 2 else i % 2, axis="z", closed=True)
    c(r, R - .2, .08, (0, yc, -1.0), "log_d", n, "z")
    art(r, (0, yc, -1.04), (0, 0, -1), [rect(-.8 + k * .32, 0, .03, 2 * math.sqrt(1.05 ** 2 - (-.8 + k * .32) ** 2)) for k in range(6)], "bark_d", .012)
    for z, rr in ((-.95, R - .13), (-.4, R - .005), (.6, R - .07)):
        rev(r, [(z - .05, rr - .05), (z - .05, rr + .035), (z + .05, rr + .035), (z + .05, rr - .06)], (0, yc, 0), "iron", n, axis="z", closed=True)
    # cradle
    for z in (-.8, .55):
        prismz(r, [(-1.2, 0), (1.2, 0), (1.12, .55), (.8, .22), (-.8, .22), (-1.12, .55)], z - .09, z + .09, "bark")
    # front: lower half closed, counter
    prismz(r, [(-1.08, .95), (-.95, .6), (-.6, .3), (0, .2), (.6, .3), (.95, .6), (1.08, .95)], .72, .8, "red")
    art(r, (0, .62, .8), (0, 0, 1), [rect(0, .02, 1.25, .34)], "red_d", .012)
    text(r, "HOT", (0, .64, .8), (0, 0, 1), .14, "gold_l", .24, .025)
    bx(r, (2.9, .08, .62), (0, 1.0, .9), "plank")
    for q in (-1, 1):
        log(r, (q * 1.2, 0, 1.1), (q * 1.2, .97, 1.1), .06, "bark log_l", 6)
        snow(r, (q * 1.2, 0, 1.1), .3, .24, .13, 7 + q, 6, sink=0)
    # copper kettle, ladle, mugs, oranges
    rev(r, [(1.02, .2), (1.1, .27), (1.36, .3), (1.46, .22), (1.5, .24)], (-.55, 0, .84), "blaze rust_l", 9, lambda k, i: 1 if k in (0, 3) else 0)
    c(r, .2, .05, (-.55, 1.49, .84), "red_d", 9)
    s(r, (-.5, 1.48, .84), (-.3, 1.86, .74), .035, "iron_l")
    art(r, (-.55, 1.515, .84), (0, 1, 0), [disc(-.08, .05, .06, 7), disc(.08, -.06, .06, 7)], "blaze", .012, up=(0, 0, -1))
    for i, (x, z) in enumerate(((-.05, .98), (.14, .84), (.3, 1.04), (.95, .8))):
        key = ("red_l", "cream", "blue", "red_l")[i]
        c(r, .07, .17, (x, 1.105, z), key, 7)
        art(r, (x, 1.19, z), (0, 1, 0), [disc(0, 0, .05, 6)], "red_d", .012, up=(0, 0, -1))
        bx(r, (.05, .09, .03), (x + .085, 1.115, z), key)
    bx(r, (.42, .14, .34), (.68, 1.09, 1.0), "log_l")
    for x, z in ((.58, .94), (.76, .92), (.6, 1.08), (.77, 1.07)):
        ball(r, (x, 1.18, z), .08, "blaze", 6)
    bx(r, (1.9, .05, .26), (0, 1.62, -.82), "plank_d")
    for i in range(6):
        c(r, .075, .18, (-.75 + i * .3, 1.73, -.8), ("red_l", "cream", "blue", "cream", "red_l", "gold")[i], 6)
    # small barrels beside it
    for x, z, y in ((1.12, -.95, 0), (-1.2, -.92, 0)):
        rev(r, [(0, .2), (.25, .26), (.5, .2)], (x, y, z - .08), "plank log_d", 8, lambda k, i: 0)
        snow(r, (x, .5, z - .08), .38, .38, .1, 3, 7)
    # snow over the back of the barrel, sign on top
    m_ = 8
    v, f, t = [], [], []
    g = random.Random(8)
    prof = [(-1.12, -.17, -.02), (-1.14, -.1, .07), (-.45, .03, .12), (.3, .02, .11), (.9, -.09, .05), (.9, -.15, -.02)]
    for z, dr, th in prof:
        for i in range(m_ + 1):
            q = i / m_ * 2 - 1
            a = math.radians(90 + q * (56 + g.uniform(-7, 9)))
            e = R + dr + (th if abs(q) < 1 else -.04)
            v.append((math.cos(a) * e, yc + math.sin(a) * e, z))
    w = m_ + 1
    for k in range(len(prof) - 1):
        for i in range(m_):
            f.append([k * w + i, k * w + i + 1, (k + 1) * w + i + 1, (k + 1) * w + i])
            t.append(0 if k in (0, 4) or i in (0, m_ - 1) else 1 + (i in (3, 4)))
    shell(r, v, f, SNOW, t)
    for q in (-1, 1):
        s(r, (q * .6, 2.5, .05), (q * .6, 2.84, .05), .08, "bark")
    b(r, (1.7, .44, .1), (0, 2.96, .05), "log_d", bevel=0)
    for k in (-1, 1):
        art(r, (0, 2.96, .05 + k * .05), (0, 0, k), [rect(0, 0, 1.58, .33)], "red", .012)
        text(r, "PUNCH", (0, 2.96, .05 + k * .05), (0, 0, k), .15, "cream", .24, .025)
    snow(r, (0, 3.17, .05), 1.66, .12, .07, 9, 8, sink=.01)
    lamp = grp("GRP_Light_Stall", r)
    P = [polar(R - .1, math.radians(a)) for a in range(8, 173, 18)]
    pts = [(x, yc + z, .9) for x, _, z in P]
    rope(r, pts, .024, "iron")
    for a, e in zip(pts, pts[1:]):
        p = (Vector(a) + Vector(e)) / 2
        bulb(lamp, (p.x * .97, yc + (p.y - yc) * .97, .93))
    col(r, "Stall", (2.6, 2.6, 1.9), (0, 1.3, -.15))
    col(r, "Counter", (2.72, 1.04, .6), (0, .52, .9))


def teddy(r, at, yaw, key="log_l", dark="log"):
    g = grp("Teddy", r, at, yaw)
    ball(g, (0, .13, 0), .13, key, 6)
    ball(g, (0, .33, .01), .105, key, 6)
    ball(g, (0, .31, .1), .045, "cream", 5)
    for q in (-1, 1):
        c(g, .045, .04, (q * .08, .42, 0), dark, 5, "z")
        s(g, (q * .08, .06, .06), (q * .12, .04, .22), .07, key)
        s(g, (q * .1, .2, .02), (q * .19, .1, .1), .055, key)
    return g


@prop("Forest_Stall_C", (3.0, 3.3, 2.5), 2300)
def stall_c(r):
    """Toys and glass balls under a striped tent roof."""
    booth(r, "pine", "pine_d", "gold_d", H=2.02)
    X0, X1, Z0, Z1, ye = -1.47, 1.47, -1.28, .74, 2.06
    per = []
    for k in range(5):
        per.append((X0 + (X1 - X0) * k / 5, Z0))
    for k in range(3):
        per.append((X1, Z0 + (Z1 - Z0) * k / 3))
    for k in range(5):
        per.append((X1 - (X1 - X0) * k / 5, Z1))
    for k in range(3):
        per.append((X0, Z1 - (Z1 - Z0) * k / 3))
    n, zc = len(per), (Z0 + Z1) / 2
    top = (0, 3.0, zc)
    v = [(x, ye, z) for x, z in per] + [(x * .5, ye + .36, zc + (z - zc) * .5) for x, z in per] + [top]
    f, t = [], []
    for i in range(n):
        j = (i + 1) % n
        f += [[i, j, n + j, n + i], [n + i, n + j, 2 * n]]
        t += [i % 2, i % 2]
    f.append(list(range(n)))
    t.append(0)
    mesh(r, v, f, "pine_l cream", t)
    for i in range(n):          # scallops
        (x0, z0), (x1, z1) = per[i], per[(i + 1) % n]
        out = Vector(((x0 + x1) / 2, 0, (z0 + z1) / 2 - zc))
        out = Vector((math.copysign(1, out.x), 0, 0)) if abs(x0 - x1) < .01 else Vector((0, 0, math.copysign(1, out.z)))
        L = Vector((x1 - x0, 0, z1 - z0))
        a = Vector((x0, ye + .03, z0)) - out * .02
        a, L = a + L * .035, L * .93
        pts = [a, a + L, a + L * .98 - Vector((0, .15, 0)), a + L * .5 - Vector((0, .25, 0)), a + L * .02 - Vector((0, .15, 0))]
        sheet_poly(r, [tuple(p) for p in pts], .03, ("cream", "pine_l")[(i + 1) % 2], tuple(out), back=True)
    g = random.Random(2)
    fan_snow(r, [(x * .5, ye + .37, zc + (z - zc) * .5) for x, z in per], top, [g.uniform(.75, 1.0) for _ in per], .09)
    for x, z, w, d, sd in ((-.65, .42, .9, .36, 1), (.75, -.93, .6, .42, 2), (-.7, -.96, .8, .35, 3)):
        q = max(abs(x) / X1, abs(z - zc) / (Z1 - zc))
        yy = ye + .72 * (1 - q)
        ang = (0, 0, 0)
        snow(r, (x, yy, z), w, d, .12, sd, 8, rot=(35 if z > zc else -35, 0, 0), sink=.06)
    ball(r, (0, 3.14, zc), .16, "red_l", 8)
    c(r, .05, .06, (0, 3.28, zc), "gold", 6)
    # balls on a rail along the front and on the shelf
    hang_rail(r, 1.86, .62, "gold_d")
    keys = ("red_l", "gold_l", "blue_l", "cream", "red", "gold", "ice")
    for i in range(9):
        x = -1.08 + i * .27
        y = 1.66 - .1 * (i % 2)
        s(r, (x, 1.86, .62), (x, y, .62), .014, "gold_l")
        ball(r, (x, y - .05, .62), .095 if i % 2 else .115, keys[i % 7], 6)
    for i in range(7):
        ball(r, (-1.0 + i * .33, 1.47, -.9), .11, keys[(i * 3) % 7], 6)
    # counter: teddy, train, blocks, soldiers
    teddy(r, (-.95, 1.06, .85), 20)
    teddy(r, (-.62, 1.06, .72), -10, "cream", "log_l")
    for i, (key, h) in enumerate((("red", .14), ("blue", .1), ("gold", .1))):
        x = .02 + i * .21
        bx(r, (.17, h, .13), (x, 1.12 + h / 2, .98), key)
        for q in (-1, 1):
            c(r, .04, .16, (x + q * .05, 1.1, .98), "iron", 6, "z")
    bx(r, (.64, .1, .05), (.23, 1.095, .98), "iron")
    c(r, .03, .1, (-.03, 1.3, .98), "iron", 5)
    for x, y, z, key, a in ((.14, 1.12, .72, "red_l", 10), (.32, 1.12, .7, "cream", -12), (.23, 1.245, .71, "blue_l", 30)):
        bx(r, (.14, .14, .14), (x, y, z), key, rot_y=a)
    for i in range(3):          # three small nutcrackers
        x, z = .78 + i * .19, .84 + .06 * (i % 2)
        c(r, .042, .18, (x, 1.13, z), "cream", 6)
        c(r, .06, .14, (x, 1.27, z), ("red", "blue", "red")[i], 6)
        c(r, .045, .1, (x, 1.375, z), "bone", 6)
        c(r, .055, .1, (x, 1.47, z), "iron", 6)
    lamp = grp("GRP_Light_Stall", r)
    chain(r, lamp, (-1.44, 1.84, .8), (1.44, 1.84, .8), .06, 9, off=.04)
    for q in (-1, 1):
        s(r, (q * 1.42, 2.1, .69), (q * 1.44, 1.84, .8), .024, "iron")
    stall_col(r)


@prop("Forest_Stall_D", (3.0, 3.27, 2.5), 2050)
def stall_d(r):
    """Roast chestnuts and pretzels, a stove with a pipe through the roof. The embers still glow."""
    booth(r, "blue", "blue_d", "cream_d", H=1.95)
    # one slope down to the back
    prism(r, [(.74, 2.4), (.74, 2.49), (-1.27, 2.06), (-1.27, 1.97)], 1.48, (0, 0, 0), "plank_d")
    for q in (-1, 1):
        prism(r, [(.5, 1.9), (.5, 2.36), (-1.1, 2.02), (-1.1, 1.9)], .025, (q * 1.24, 0, 0), "blue")
    d = Vector((0, .43, 2.01))
    snow(r, (.0, 2.275, -.27), 2.84, 1.98, .17, 5, 14, rot=(-math.degrees(math.atan2(d.y, d.z)), 0, 0))
    # sign along the front edge, read from both sides
    bx(r, (2.7, .4, .09), (0, 2.68, .68), "blue_d")
    for q in (-1, 1):
        s(r, (q * 1.1, 2.4, .66), (q * 1.1, 2.5, .66), .08, "blue_d")
    for k in (-1, 1):
        art(r, (0, 2.68, .68 + k * .045), (0, 0, k), [rect(0, 0, 2.6, .31)], "cream", .012)
        text(r, "CHESTNUTS", (0, 2.68, .68 + k * .045), (0, 0, k), .15, "red", .24, .025)
    snow(r, (0, 2.885, .68), 2.68, .07, .08, 11, 12, sink=.03)
    # stove on the counter's side with an open pan
    rev(r, [(1.04, .3), (1.1, .33), (1.3, .36), (1.34, .4), (1.38, .4), (1.38, .33), (1.3, .3)], (.72, 0, .82), "iron iron_l", 10, lambda k, i: 1 if k in (3, 4) else 0)
    lamp = grp("GRP_Light_Stall", r)
    rev(lamp, [(1.29, .32), (1.325, .3), (1.34, .0)], (.72, 0, .82), "glow_red glow_amber", 10, lambda k, i: (i * 3 + k) % 4 == 0)
    for i in range(11):
        a, q = i * 2.4, .05 + .021 * i
        bx(r, (.07, .06, .06), (.72 + math.cos(a) * q, 1.35, .82 + math.sin(a) * q), "log_d" if i % 3 else "bone", rot_y=i * 37)
    # the pipe comes from the oven behind
    b(r, (.6, .8, .5), (.75, .55, -.55), "iron", bevel=0)
    c(r, .1, 2.2, (.75, 2.0, -.55), "iron", 8)
    c(r, .13, .06, (.75, 2.95, -.55), "iron_l", 8)
    c(r, .2, .13, (.75, 3.2, -.55), "iron_l", 8, r2=.03)
    for a in (0, 2.1, 4.2):
        s(r, (.75 + math.cos(a) * .09, 3.05, -.55 + math.sin(a) * .09), (.75 + math.cos(a) * .12, 3.16, -.55 + math.sin(a) * .12), .025, "iron_l")
    rev(r, [(2.36, .16), (2.52, .2), (2.56, .12)], (.75, 0, -.55), "iron_l", 8)
    # pretzels on a rod
    hang_rail(r, 1.9, .648, "log_l")
    for i in range(4):
        x, y, z = -1.02 + i * .41, 1.71, .648
        pts = [(x, y + .1, z), (x + .13, y + .14, z), (x + .17, y + .0, z), (x + .05, y - .14, z), (x - .05, y - .14, z), (x - .17, y + .0, z), (x - .13, y + .14, z)]
        tube(r, pts, .036, "log_l", 5, loop=True)
        s(r, (x - .1, y - .1, z - .002), (x + .08, y + .19, z - .002), .03, "log_l")
        s(r, (x + .1, y - .1, z + .006), (x - .08, y + .1, z + .006), .03, "log")
    # sacks and paper cones
    for x, z, k, sd in ((-1.1, 1.05, 1, 1), (-.7, 1.0, .85, 2)):
        rev(r, [(0, .2 * k), (.16 * k, .26 * k), (.42 * k, .2 * k), (.5 * k, .24 * k), (.47 * k, .18 * k)], (x, 0, z), "canvas canvas_d", 8, lambda q, i: 1 if q in (0, 3) else 0)
        c(r, .18 * k, .05, (x, .47 * k, z), "log_d", 8)
    bx(r, (.5, .06, .26), (-.85, 1.075, .9), "log_l")
    for i in range(4):
        x, z = -1.0 + i * .12, .9 + .05 * (i % 2)
        cone(r, (x, 1.3, z), .07, .22, "cream" if i % 2 else "red_l", 5, rot=(180, 0, 0))
    c(r, .12, .2, (-.3, 1.16, .92), "iron_l", 7)
    c(r, .15, .05, (-.3, 1.072, .92), "log_d", 7)
    for i in range(4):
        c(r, .1, .22, (-1.0 + i * .3, 1.47, -.9), ("red_l", "cream", "blue_l", "cream")[i], 6)
    chain(r, lamp, (-1.44, 2.3, .8), (1.44, 2.3, .8), .1, 9, off=.04)
    for q in (-1, 1):
        s(r, (q * 1.44, 2.44, .7), (q * 1.44, 2.3, .8), .024, "iron")
    stall_col(r)


# ================================================================ market bits

def present(r, at, size, key, band, rot_y=0.0, bow=True, cap=0, rot=None):
    g = grp("Present", r, at, rot_y, rot)
    w, h, d = size
    bx(g, size, (0, h / 2, 0), key)
    bx(g, (w + .024, h, min(.1, d * .2)), (0, h / 2 + .012, 0), band)
    bx(g, (min(.1, w * .2), h, d + .024), (0, h / 2 + .021, 0), band)
    if bow:
        for q in (-1, 1):
            mesh(g, [(0, h + .02, 0), (q * .15, h + .16, .06), (q * .17, h + .14, -.07), (q * .13, h + .03, .0)], [[0, 1, 2], [0, 3, 1], [0, 2, 3], [1, 3, 2]], band)
    if cap:
        snow(g, (0, h, 0), w * .96, d * .96, .1, cap, 8)
    return g


@prop("Forest_Presents_A", (1.76, 1.1, 1.58), 620)
def presents_a(r):
    """A pile under the tree. One of them has been opened from the inside."""
    present(r, (-.32, 0, -.12), (.8, .55, .7), "red", "gold_l", 8, False)
    present(r, (.45, 0, -.2), (.62, .42, .6), "pine", "cream", -14, False, 3)
    present(r, (-.38, .5, -.12), (.5, .42, .46), "blue", "cream", 24, True)
    present(r, (.0, 0, .45), (.5, .3, .42), "cream", "red_l", 30, True)
    present(r, (-.62, 0, .48), (.3, .3, .3), "gold", "red_d", -20, False, 5)
    c(r, .15, .5, (.42, .53, -.18), "red_l", 8, "x")
    for x in (.24, .6):
        c(r, .16, .06, (x, .53, -.18), "gold_l", 8, "x")
    # the open one: lid beside it, dark inside
    g = grp("Open", r, (.6, 0, .42), 12)
    for q in (-1, 1):
        bx(g, (.36, .3, .034), (0, .15, q * .165), "blue_l")
        bx(g, (.03, .29, .31), (q * .158, .145, 0), "blue_l")
    bx(g, (.32, .03, .33), (0, .125, 0), "iron")
    bx(r, (.4, .05, .4), (.68, .12, .69), "blue_l", rot=(34, 20, 0))
    drift(r, 1.75, 1.5, .1, 3, .8, 12)
    recentre(r)
    col(r, "Presents", (1.3, .9, 1.0), (0, .45, 0))


@prop("Forest_Presents_B", (1.25, .77, 1.01), 420)
def presents_b(r):
    present(r, (-.22, 0, -.05), (.6, .36, .55), "pine", "red_l", -10, False)
    present(r, (-.2, .31, -.05), (.4, .28, .38), "red", "cream", 18, True)
    present(r, (.34, 0, -.1), (.36, .5, .36), "gold", "red", 12, True)
    present(r, (.24, 0, .3), (.34, .2, .26), "blue", "cream", -24, False, 2)
    drift(r, 1.3, 1.05, .08, 5, .8, 10)


@prop("Forest_LightPole", (1.66, 4.0, .88), 950)
def light_pole(r):
    """Candy striped pole, strings of lamps are tied to the two points String_L and String_R."""
    c(r, .16, .5, (0, .25, 0), "log_d", 8, r2=.12)
    c(r, .075, 3.4, (0, 2.0, 0), "cream", 8)
    for k in range(9):
        c(r, .083, .15, (0, .72 + k * .33, 0), "red", 8, rot=(0, k * 45, 14))
    c(r, .11, .08, (0, 3.6, 0), "gold", 8)
    prismz(r, star(0, 3.79, .2), -.03, .03, "gold_l")
    for q in (-1, 1):
        rope(r, [(q * .03, 3.07, 0), (q * .35, 3.3, 0), (q * .6, 3.31, 0), (q * .72, 3.2, 0)], .05, "iron")
    lamp = grp("GRP_Light_Pole", r)
    for q in (-1, 1):
        s(r, (q * .68, 3.26, 0), (q * .68, 3.1, 0), .03, "iron")
        lantern(r, lamp, (q * .68, 2.66, 0), 1.0, hang=False)
        snow(r, (q * .68, 3.09, 0), .2, .2, .07, 4 + q, 6, sink=.02)
        point(r, "String_" + ("L" if q < 0 else "R"), (q * .72, 3.2, 0))
    # wreath of fir with a bow
    hoop(r, .27, .07, (0, 2.35, .09), "pine", 9, 5, "z")
    for a in range(3):
        x, y = math.cos(a * 2.1 + .5) * .27, math.sin(a * 2.1 + .5) * .27
        ball(r, (x, 2.35 + y, .17), .045, "berry", 5)
    prismz(r, [(0, 2.09), (.16, 2.0), (.14, 2.17), (-.14, 2.17), (-.16, 2.0)], .12, .18, "red_l")
    drift(r, .9, .9, .3, 2, .4, 9)
    col(r, "Pole", (.32, 4.0, .32), (0, 2.0, 0))


def carrot(r, at, L, rot):
    return cone(r, at, .055, L, "blaze", 5, rot=rot)


def snowball(r, at, rad, n=9, sq=.92):
    return rev(r, [(-rad * .82 * sq, rad * .55), (-rad * .3 * sq, rad * .96), (rad * .22 * sq, rad * .97), (rad * .66 * sq, rad * .73), (rad * .92 * sq, rad * .36), (rad * sq, 0)], at, "snow_s snow snow_l", n,
               lambda k, i: 0 if k == 0 else (1 if k < 2 else 2))


@prop("Forest_Snowman_A", (1.43, 2.1, 1.07), 760)
def snowman_a(r):
    """The good one: hat, scarf, a broom."""
    snowball(r, (0, .42, 0), .54)
    snowball(r, (0, 1.02, 0), .4)
    snowball(r, (0, 1.52, .0), .29)
    c(r, .31, .12, (0, 1.29, 0), "red_l", 9)
    prismz(r, [(.08, 1.3), (.24, 1.28), (.3, .86), (.16, .88)], .3, .39, "red")
    for q in (-1, 1):
        ball(r, (q * .1, 1.6, .25), .035, "iron", 5)
        s(r, (q * .32, 1.12, .02), (q * .66, 1.4 if q < 0 else 1.0, .12), .04, "bark")
    s(r, (-.56, 1.31, .08), (-.68, 1.3, .2), .03, "bark")
    for i in range(5):
        a = math.radians(-50 + i * 25)
        ball(r, (math.sin(a) * .14, 1.49 - math.cos(a) * .1, .25), .028, "iron", 4)
    for y in (.92, 1.1):
        ball(r, (0, y, .38), .04, "iron", 5)
    carrot(r, (0, 1.53, .24), .3, (86, 0, 0))
    c(r, .27, .04, (0, 1.74, 0), "iron", 9, rot=(-6, 0, 5))
    c(r, .18, .28, (0, 1.88, -.01), "iron", 9, rot=(-6, 0, 5))
    c(r, .2, .09, (0, 1.825, -.0), "red", 9, rot=(-6, 0, 5))
    snow(r, (-.01, 2.02, -.02), .34, .34, .08, 3, 7)
    log(r, (.6, 0, .2), (.68, 1.35, .1), .025, "log_l", 5)
    rev(r, [(.0, .13), (.3, .06), (.36, .04)], (.6, 0, .2), "gold_l", 6)
    drift(r, 1.4, 1.1, .16, 4, .6, 10)
    col(r, "Snowman", (.95, 1.9, .95), (0, .95, 0))


@prop("Forest_Snowman_B", (1.8, 2.12, 1.53), 760)
def snowman_b(r):
    """The other one. Its head lies in the snow and still smiles, somebody set antlers and a trap in its place."""
    g = grp("Figure", r, (-.15, 0, -.1), rot=(0, 0, 7))
    snowball(g, (0, .4, 0), .54)
    snowball(g, (0, 1.0, 0), .4)
    log(g, (0, 1.25, 0), (0, 1.5, 0), .035, "bark log_l", 5)
    prismz(g, [(-.1, 1.36), (.1, 1.36), (.13, 1.6), (.05, 1.68), (-.05, 1.68), (-.13, 1.6)], -.07, .1, "bone")
    for q in (-1, 1):
        art(g, (q * .055, 1.55, .1), (0, 0, 1), [disc(0, 0, .035, 5)], "bark_d", .012)
        antler(g, (q * .06, 1.6, 0), q, .8, "bone", .06)
        s(g, (q * .3, 1.1, 0), (q * .62, 1.42, .1), .045, "bark")
        s(g, (q * .5, 1.3, .06), (q * .68, 1.22, .16), .03, "bark")
    for y in (.8, 1.0):
        ball(g, (0, y, .38), .04, "iron", 5)
    c(g, .3, .1, (0, 1.29, 0), "blaze", 9)
    h = grp("Head", r, (.48, .24, .36), rot=(-28, 24, 62))
    snowball(h, (0, 0, 0), .29)
    for q in (-1, 1):
        ball(h, (q * .1, .08, .25), .04, "iron", 5)
    for i in range(6):
        a = math.radians(-62 + i * 25)
        ball(h, (math.sin(a) * .16, -.02 - math.cos(a) * .1, .245), .034, "iron", 4)
    carrot(h, (0, .0, .25), .28, (90, 0, 0))
    drift(r, 1.7, 1.5, .15, 9, .55, 11)
    recentre(r)
    col(r, "Snowman", (1.0, 1.4, .95), (-.15, .7, -.1))


# ================================================================ hunters' camp

@prop("Forest_HighSeat", (2.6, 4.85, 3.05), 1500)
def high_seat(r):
    """Hunting stand on four trunks, ladder at the front (+z). Nobody has cleared the snow from the window."""
    Y0 = 2.7
    for qx in (-1, 1):
        for qz in (-1, 1):
            log(r, (qx * 1.12, 0, qz * 1.05 - .3), (qx * .8, Y0 + .1, qz * .75 - .3), .11, "bark log_l", 7, .085)
        for a, e in (((qx * 1.06, .5, -1.3), (qx * .86, 2.2, .52)), ((qx * 1.06, .5, .7), (qx * .86, 2.2, -1.1))):
            s(r, a, e, .07, "bark_l")
    for z, q in ((-1.33, 0), (.72, 0)):
        s(r, (-1.03, .7, z * .93), (1.03, .7, z * .93), .08, "bark_l")
    s(r, (-1.0, .75, -1.25), (.85, 2.3, -1.12), .07, "bark_l")
    # floor and cabin of boards
    bx(r, (2.0, .1, 2.0), (0, Y0 + .1, -.3), "plank_d")
    for i in range(3):
        y = Y0 + .3 + i * .27
        for q in (-1, 1):
            bx(r, (.07, .25, 1.64), (q * .86, y, -.3), ("log", "log_l", "log")[i])
        bx(r, (1.72, .24, .07), (0, y, -1.13), ("log_l", "log", "log_l")[i])
        for q in (-1, 1):
            bx(r, (.5, .24, .07), (q * .58, y, .53), ("log", "log_l", "log")[i])
    for qx in (-1, 1):
        for z in (-1.1, .5):
            bx(r, (.15, 1.72, .15), (qx * .83, Y0 + .98, z), "log_d")
    bx(r, (1.6, .06, .3), (0, Y0 + .45, -.9), "plank")
    # roof falls to the back
    prism(r, [(.95, 4.66), (.95, 4.74), (-1.5, 4.36), (-1.5, 4.28)], 1.18, (0, 0, 0), "bark_d")
    snow(r, (0, 4.56, -.27), 2.26, 2.36, .22, 4, 12, rot=(-8.8, 0, 0))
    # camouflage cloth and a rifle that was left leaning
    prism(r, [(-1.18, 3.5), (-1.22, 3.5), (-1.24, 3.02), (-1.19, 3.0)], .6, (.1, 0, 0), "pine_l")
    prism(r, [(-1.19, 3.5), (-1.24, 3.52), (-1.25, 3.2), (-1.2, 3.2)], .22, (-.45, 0, 0), "moss")
    s(r, (.6, Y0 + .15, .3), (.72, Y0 + 1.35, .42), .05, "log_d")
    s(r, (.68, Y0 + .95, .38), (.75, Y0 + 1.65, .45), .03, "iron_l")
    # ladder
    for q in (-1, 1):
        log(r, (q * .27, 0, 1.42), (q * .27, Y0 + .75, .62), .045, "bark_l log_l", 5)
    for i in range(8):
        t = (i + .6) / 8
        s(r, (-.31, t * (Y0 + .35), 1.42 - t * .7), (.31, t * (Y0 + .35), 1.42 - t * .7), .055, "log_l")
        if i in (1, 2, 5):
            snow(r, (0, t * (Y0 + .35) + .025, 1.42 - t * .7), .4, .07, .05, i, 6, sink=.01)
    # hunting sign: antlers under the window
    for q in (-1, 1):
        antler(r, (q * .05, Y0 + .62, -1.16), q, .55, "bone", .07)
    bx(r, (.2, .24, .07), (0, Y0 + .58, -1.185), "bone")
    for i, (x, z) in enumerate(((-1.12, -1.35), (1.12, -1.35), (-1.12, .75), (1.12, .75))):
        snow(r, (x * .96, 0, z), .46, .44, .2, i, 7, sink=0)
    for qx in (-1, 1):
        for qz in (-1, 1):
            col(r, "Leg", (.3, 2.6, .3), (qx * 1.0, 1.3, qz * .93 - .3))
    NOTES["Forest_HighSeat"] = "Scenery, the player walks through below (free height 2.7 m). Ladder at +z, the window looks to -z."


@prop("Forest_Tent_A", (2.7, 1.92, 3.05), 700)
def tent_a(r):
    """Ridge tent, open to the front, somebody's bed is still made."""
    H, W, z0, z1 = 1.75, 1.18, -1.4, 1.25
    for q in (-1, 1):
        g = [[(q * .045, H, z), (q * W * .52, H * .46 - .05, z), (q * W, .02, z)] for z in (z0, (z0 + z1) / 2, z1)]
        cloth(r, g, "canvas canvas_d", lambda i, j: j, .04)
        art(r, (q * W * .77, .39, .55), (q, .7, 0), [rect(0, 0, .34, .3)], "red_d", .02)
        # door flaps folded back
        mesh(r, [(q * .1, H - .15, z1 + .02), (q * W * .98, .02, z1 + .02), (q * W * .62, .02, z1 + .28), (q * .3, H * .62, z1 + .14)], [[0, 1, 2], [0, 2, 3], [0, 3, 1], [1, 3, 2]], "canvas_d")
        log(r, (q * .5, 0, z1 + .06), (-q * .06, H + .16, z1 - .02 + q * .05), .035, "bark log_l", 5)
        for z in (-1.1, 1.0):
            s(r, (q * W * .9, .2, z), (q * 1.28, .02, z), .022, "cream_d")
            bx(r, (.05, .16, .05), (q * 1.3, .06, z), "log_l", rot=(0, 0, q * 20))
        a = math.degrees(math.atan2(H * .54, W * .52))
        snow(r, (q * W * .27, H * .745, (z0 + z1) / 2 - .06), .74, 2.45, .11, 5 + q, 12, rot=(0, 0, -q * a), sink=.05)
    mesh(r, [(0, H, z0 + .02), (-W, .02, z0 + .02), (W, .02, z0 + .02), (0, H, z0 + .07), (-W, .02, z0 + .07), (W, .02, z0 + .07)],
         [[0, 1, 2], [3, 5, 4], [0, 1, 4, 3], [1, 2, 5, 4], [2, 0, 3, 5]], "canvas_d")
    log(r, (0, H + .0, z0 - .1), (0, H + .0, z1 + .25), .04, "bark log_l", 5)
    log(r, (0, 0, z0 - .06), (0, H + .1, z0 - .06), .035, "bark log_l", 5)
    # bed: mat, bag, pillow; boots in front
    bx(r, (1.2, .06, 2.1), (0, .035, -.1), "pine")
    b(r, (.62, .18, 1.7), (-.12, .14, -.2), "red_d red red", bevel=0)
    bx(r, (.66, .22, .3), (-.12, .145, .42), "cream")
    b(r, (.46, .12, .28), (-.12, .15, -1.0), "cream", bevel=0)
    for q in (-1, 1):
        b(r, (.12, .24, .13), (.55 + q * .08, .17, .72), "leather_d")
        bx(r, (.13, .09, .16), (.55 + q * .08, .08, .82), "leather_d")
    for x, z, sd in ((-1.1, -.9, 1), (1.12, -.2, 2), (-1.12, .5, 3)):
        snow(r, (x, 0, z), .44, 1.0, .2, sd, 8, sink=0)
    col(r, "Tent", (2.0, 1.4, 2.5), (0, .7, -.1))


@prop("Forest_Tent_B", (3.65, 3.05, 3.7), 1100)
def tent_b(r):
    """Round bell tent with a stove, warm light in the open door (+z) and in the window towards the camera."""
    n = 10
    R, ye, ya = 1.62, 1.0, 2.75
    A = lambda i: 2 * math.pi * (i + .5) / n + math.pi / 2
    hole = (n - 1,)
    grid = [[polar(R + .1, A(i), .02), polar(R, A(i), ye)] for i in range(n)]
    cloth(r, grid, "canvas canvas_d", lambda i, j: i % 2, .05, holes=tuple((i, 0) for i in hole), closed=True)
    rim = [polar(R + .14, A(i), ye - .06) for i in range(n)]
    grid = [[rim[i], polar(R * .5, A(i), ye + (ya - ye) * .46), polar(.1, A(i), ya)] for i in range(n)]
    cloth(r, grid, "cream_d canvas", lambda i, j: i % 2, .05, closed=True)
    log(r, (0, 0, 0), (0, ya + .3, 0), .05, "log_l", 6)
    g = random.Random(4)
    fan_snow(r, [(x, y + .07, z) for x, y, z in rim], (0, ya + .02, 0), [g.uniform(.5, .74) + (.22 if i in (3, 6) else 0) for i in range(n)], .1)
    # scalloped red hem
    for i in range(n):
        a, e = Vector(rim[i]), Vector(rim[(i + 1) % n])
        out = ((a + e) / 2)
        out.y = 0
        a, e = a.lerp(e, .012), e.lerp(a, .012)
        d = Vector((0, 1, 0))
        pts = [a + d * .03, e + d * .03, e - d * .08, (a + e) / 2 - d * .19, a - d * .08]
        sheet_poly(r, [tuple(p - out.normalized() * .02) for p in pts], .025, "red" if i % 2 else "red_d", tuple(out), back=True)
    # flaps of the door
    x = abs(math.cos(A(n - 1)) * R)
    zd = math.sin(A(0)) * R
    for q in (-1, 1):
        prism(r, [(zd - .02, .03), (zd + .3, .03), (zd + .04, 1.0), (zd - .02, 1.0)], .025, (q * (x + .02), 0, 0), "canvas_d")
    # stove pipe through the back slope, tent pegs, a crate
    c(r, .085, 1.6, (-.85, 2.1, -.5), "iron", 7)
    c(r, .15, .1, (-.85, 2.94, -.5), "iron_l", 7, r2=.04)
    c(r, .13, .06, (-.85, 2.03, -.5), "iron_l", 7)
    b(r, (.5, .62, .5), (-.85, .33, -.5), "iron", bevel=0)
    c(r, .1, .8, (-.85, .95, -.5), "iron", 7)
    bx(r, (1.3, .24, .62), (.45, .14, -.75), "leather_d")
    bx(r, (1.2, .14, .56), (.45, .31, -.75), "fur_l")
    lamp = grp("GRP_Light_Tent", r)
    rev(lamp, [(1.18, .07), (1.28, .1), (1.4, .06)], (.14, 0, .0), AMBER, 6)
    s(r, (.0, 1.5, 0), (.14, 1.44, 0), .03, "iron")
    c(r, .1, .06, (.14, 1.405, 0), "iron", 6)
    for i in (3, 5):       # windows of oiled cloth on the camera side, lit from inside
        a = 2 * math.pi * (i + 1) / n + math.pi / 2
        d = Vector((math.cos(a), .1, math.sin(a)))
        q = (R + .055) * math.cos(math.pi / n)
        at = (math.cos(a) * q, .52, math.sin(a) * q)
        art(r, at, d, [rect(0, 0, .5, .4)], "log_d", .03)
        art(lamp, at, d, [rect(-.115, 0, .19, .3), rect(.115, 0, .19, .3)], AMBER, .042)
    for i in range(1, n - 1, 2):
        s(r, polar(R + .1, A(i), ye - .05), polar(R + .2, A(i), .02), .022, "cream_d")
    for i, w in ((1, .9), (4, 1.2), (7, 1.0)):
        a = A(i) + .3
        snow(r, polar(1.68, a, 0), .3, w, .26, i, 8, rot=(0, -math.degrees(a), 0), sink=0)
    col(r, "Tent", (2.9, 2.2, 2.9), (0, 1.1, 0))
    NOTES["Forest_Tent_B"] = "Light_Tent = lamp behind the door (0.14, 1.28, 0) and two windows towards -x/-z."


@prop("Forest_FishTent", (2.4, 2.21, 3.26), 900)
def fish_tent(r):
    """Ice fishing tent with a hole in front of its door (+z). The line is still out."""
    z0 = -.6
    H = 1.75
    # cube of cloth, every wall pushed out by a pole cross
    w = .95
    top = (0, 2.05, z0)
    cor = [(-w, -w), (w, -w), (w, w), (-w, w)]
    for i in range(4):
        (xa, za), (xb, zb) = cor[i], cor[(i + 1) % 4]
        out = Vector(((xa + xb) / 2, 0, (za + zb) / 2)).normalized()
        if i == 2:          # front: open, two flaps
            for q in (-1, 1):
                mesh(r, [(q * w, .02, z0 + w), (q * .42, .02, z0 + w + .12), (q * .34, H - .1, z0 + w + .1), (q * w, H, z0 + w), (q * .6, .02, z0 + w - .06), (q * .6, H - .1, z0 + w - .06)],
                     [[0, 1, 2, 3], [0, 3, 5, 4], [1, 4, 5, 2], [0, 4, 1], [3, 2, 5]], "blaze red_d", [0, 1, 1, 0, 0])
            continue
        mid = Vector(((xa + xb) / 2, .95, (za + zb) / 2 + z0)) + out * .16
        al = Vector((xb - xa, 0, zb - za)).normalized() * .012
        P = [Vector((xa, .02, za + z0)) + al, Vector((xb, .02, zb + z0)) - al, Vector((xb, H, zb + z0)) - al, Vector((xa, H, za + z0)) + al]
        v = [tuple(p) for p in P] + [tuple(mid)] + [tuple(p - out * .05) for p in P]
        mesh(r, v, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [5, 6, 7, 8], [0, 1, 6, 5], [1, 2, 7, 6], [2, 3, 8, 7], [3, 0, 5, 8]], "blaze red_d red_l", [1, 0, 0 if i else 2, 0, 1, 1, 1, 1, 1])
        for k, (a, e) in enumerate(((P[0], P[2]), (P[1], P[3]))):
            rope(r, [tuple(q + out * (.005 + .011 * k)) for q in (a, mid, e)], .05, "iron")
    v = [(x * 1.03, H + .02, z * 1.03 + z0) for x, z in cor] + [top] + [(x * 1.03, H - .05, z * 1.03 + z0) for x, z in cor]
    mesh(r, v, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [8, 7, 6, 5]] + [[i, (i + 1) % 4, 5 + (i + 1) % 4, 5 + i] for i in range(4)], "blaze red_l red_d", [0, 1, 0, 1, 2, 2, 2, 2, 2])
    fan_snow(r, [(x, H + .01, z + z0) for x, z in ((-w, -w), (0, -w), (w, -w), (w, 0), (w, w), (0, w), (-w, w), (-w, 0))], top, (.9, .75, .92, .8, .62, .5, .8, .85), .13)
    # the hole, rod, bucket with fish, stool
    c(r, .42, .05, (.05, .02, 1.05), "snow_d", 11)
    c(r, .3, .03, (.05, .045, 1.05), "deep", 10)
    for x, z, a in ((-.38, 1.32, 20), (.46, 1.3, 50), (-.34, .78, 70)):
        bx(r, (.22, .12, .16), (x, .06, z), "ice", rot_y=a, taper=.7)
    s(r, (.5, .02, .62), (.5, .36, .66), .05, "log_d")
    s(r, (.53, .3, .5), (.08, .66, 1.05), .03, "log_l")
    s(r, (.09, .65, 1.04), (.06, .04, 1.05), .016, "cream")
    ball(r, (.06, .1, 1.05), .055, "red_l", 6)
    rev(r, [(0, .15), (.32, .2), (.32, .17), (.24, .15)], (-.72, 0, 1.0), "blue ice_d", 8, lambda k, i: 1 if k == 3 else 0)
    for q in (-1, 1):
        prism(r, [(-.05, .2), (.05, .2), (.03, .46), (.07, .56), (-.07, .56), (-.03, .46)], .02, (-.72 + q * .06, 0, 1.0 + q * .03), "ice_l" if q > 0 else "ice")
    c(r, .19, .05, (.02, .42, .12), "canvas", 8)
    for a in range(3):
        s(r, (.02 + math.cos(a * 2.1) * .15, .42, .12 + math.sin(a * 2.1) * .15), (.02 - math.cos(a * 2.1) * .15, .01, .12 - math.sin(a * 2.1) * .15), .03, "iron_l")
    lamp = grp("GRP_Light_Tent", r)
    lantern(r, lamp, (.0, 1.32, -.35), .75)
    s(r, (0, 1.7, -.355), (.02, 2.02, z0 + .05), .02, "iron")
    for x, z, a, sd in ((-1.02, -.7, 0, 1), (1.02, -.4, 0, 2), (0, -1.63, 90, 3)):
        snow(r, (x, 0, z), .34, 1.3, .24, sd, 8, rot=(0, a, 0), sink=0)
    recentre(r)
    col(r, "Tent", (1.9, 1.9, 1.9), (0, .95, -.5))
    NOTES["Forest_FishTent"] = "Stands on ice; hole in front of the door at about (0.05, 0, 1.2). Light_Tent = lantern inside."


def recentre(r):
    """Moves the middle of the footprint to the origin."""
    bpy.context.view_layer.update()
    p = [r.matrix_world.inverted() @ o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    dx, dy = ((max(q[i] for q in p) + min(q[i] for q in p)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= dx
        o.location.y -= dy


@prop("Forest_Campfire", (1.84, 1.63, 1.84), 760)
def campfire(r):
    """Fire in a ring of stones, a pot on three legs. Light_Fire is the flame."""
    v = [polar(R, 2 * math.pi * i / 11, y) for R, y in ((.93, 0), (.8, .02)) for i in range(11)]
    shell(r, v, [[i, (i + 1) % 11, 11 + (i + 1) % 11, 11 + i] for i in range(11)] + [list(range(11, 22))], "snow_s soil", [0] * 11 + [1])
    g = random.Random(2)
    for i in range(10):
        a = 2 * math.pi * i / 10
        w = g.uniform(.17, .24)
        b(r, (w, g.uniform(.15, .22), w * 1.05), polar(.52, a, .08), "rock_d rock rock_l", rot_y=g.uniform(0, 90), taper=.72)
        if i % 3 == 0:
            snow(r, polar(.55, a, .16), .16, .15, .05, i, 6, sink=.03)
    c(r, .43, .05, (0, .03, 0), "bark_d", 10)
    for i in range(5):
        a = 2 * math.pi * i / 5 + .3
        log(r, polar(.36, a, .07), (math.cos(a + 2.7) * .07, .32 + .03 * i, math.sin(a + 2.7) * .07), .05, "bark_d log", 6)
    f = grp("GRP_Light_Fire", r)
    c(f, .26, .06, (0, .072, 0), "glow_red", 8)
    for x, z, R, h, key, tilt in ((0, 0, .17, .72, AMBER, 5), (.13, .06, .11, .46, "glow_red", -14), (-.12, .07, .11, .5, "glow_red", 12), (0, -.14, .12, .44, "glow_red", 0)):
        rev(f, [(.06, R * .7), (h * .3, R), (h * .65, R * .55), (h, 0)], (x, 0, z), key, 6, rot=(tilt * .5, 0, tilt))
    # tripod and pot
    for i in range(3):
        a = 2 * math.pi * i / 3 + math.pi / 2
        log(r, polar(.82, a, 0), (-math.cos(a) * .07, 1.62, -math.sin(a) * .07), .03, "bark_l log_l", 5)
    s(r, (0, 1.5, 0), (0, 1.14, 0), .022, "iron")
    rev(r, [(.8, .12), (.86, .2), (1.02, .22), (1.08, .2), (1.08, .17), (1.02, .16)], (0, 0, 0), "iron iron_l", 9, lambda k, i: 1 if k == 3 else 0)
    c(r, .17, .02, (0, 1.04, 0), "rust_l", 9)
    for q in (-1, 1):
        s(r, (q * .19, 1.06, .008), (q * .016, 1.2, .008), .02, "iron")
    col(r, "Fire", (1.2, .5, 1.2), (0, .25, 0))
    NOTES["Forest_Campfire"] = "Light_Fire = flames and embers; without it the wood is cold. Fire at (0, 0.35, 0)."


def hide_shape(w, h):
    """Stretched deer hide."""
    p = [(.0, .5), (.12, .46), (.2, .36), (.44, .44), (.5, .36), (.34, .2), (.3, -.08), (.36, -.24), (.52, -.4), (.42, -.48), (.2, -.34), (.06, -.4)]
    return [(x * w, y * h) for x, y in p] + [(-x * w, y * h) for x, y in p[:0:-1]]


@prop("Forest_HideRack", (3.04, 2.29, 1.12), 800)
def hide_rack(r):
    """Hides on a drying frame, one of them has no fur anybody could name."""
    for q in (-1, 1):
        log(r, (q * 1.4, 0, -.38), (q * 1.34, 2.28, .06), .05, "bark log_l", 6)
        log(r, (q * 1.38, 0, .38), (q * 1.32, 2.2, -.06), .05, "bark log_l", 6)
        snow(r, (q * 1.36, 0, -.4), .28, .26, .13, 2 + q, 6, sink=0)
        snow(r, (q * 1.36, 0, .4), .28, .26, .13, 5 + q, 6, sink=0)
    log(r, (-1.5, 2.12, 0), (1.5, 2.12, 0), .05, "bark log_l", 6)
    log(r, (-1.42, .42, 0), (1.42, .42, 0), .04, "bark log_l", 6)
    snow(r, (0, 2.172, 0), 2.3, .07, .07, 4, 12, sink=.06)
    for x, w, h, key, back in ((-.84, .96, 1.4, "log_l", "cream"), (.05, .8, 1.2, "fur", "cream_d"), (.9, .78, 1.3, "blaze", "bone")):
        pts = [(x + a, 1.28 + e, 0) for a, e in hide_shape(w, h)]
        n_ = len(pts)
        v = [(a, e, -.022) for a, e, _ in pts] + [(a, e, .022) for a, e, _ in pts]
        mesh(r, v, [list(range(n_)), list(range(n_, 2 * n_))] + [[i, (i + 1) % n_, n_ + (i + 1) % n_, n_ + i] for i in range(n_)], f"{key} {back}", [0, 1] + [0] * n_)
        art(r, (x, 1.28, -.022), (0, 0, -1), [[(-.06 * w, .42 * h), (.06 * w, .42 * h), (.05 * w, -.32 * h), (-.05 * w, -.32 * h)]], {"log_l": "log", "fur": "fur_d", "blaze": "red_d"}[key], .012)
        for a, e in ((.42, .42), (-.42, .42), (.46, -.42), (-.46, -.42)):
            s(r, (x + a * w, 1.28 + e * h, 0), (x + a * w * 1.0, 2.12 if e > 0 else .42, 0), .02, "cream_d")
    # a flaying knife on the end
    s(r, (-1.36, 1.5, -.16), (-1.36, 1.05, -.32), .05, "log_l")
    bx(r, (.03, .3, .09), (-1.36, .92, -.36), "iron_l", rot=(20, 0, 0))
    col(r, "Rack", (2.9, 2.2, .5), (0, 1.1, 0))


@prop("Forest_Snowmobile", (1.19, 1.32, 3.0), 1300)
def snowmobile(r):
    """Red snowmobile, half snowed in, the key is gone."""
    # track and skis
    prism(r, [(-1.38, .16), (-1.2, .02), (.2, .02), (.38, .2), (.2, .42), (-1.25, .42)], .22, (0, 0, 0), "iron")
    for i in range(7):
        bx(r, (.46, .05, .07), (0, .43, -1.15 + i * .2), "iron_l")
    for q in (-1, 1):
        pts = [(.2, .04), (1.2, .04), (1.42, .16), (1.48, .3)]
        rope(r, [(q * .47, y, z) for z, y in pts], .05, "iron_l")
        bx(r, (.16, .035, 1.05), (q * .47, .055, .72), "red_d")
        s(r, (q * .47, .08, .72), (q * .2, .48, .62), .07, "iron")
        s(r, (q * .47, .1, .74), (q * .3, .52, .9), .05, "iron_l")
        bx(r, (.14, .06, 1.1), (q * .33, .36, -.45), "iron")      # foot rests
    # body: nose, cowl, seat
    prism(r, [(1.3, .42), (1.36, .54), (.85, .86), (.35, .98), (.1, .72), (-.2, .62), (-.2, .36), (.9, .32)], (.36, .26, .4, 1.0), (0, 0, 0), "red_d red red_l", bevel=.05)
    prism(r, [(.42, .92), (.86, .84), (.6, 1.3), (.5, 1.32)], (.26, .19, .85, 1.3), (0, 0, 0), "ice_d ice_l ice_l")
    b(r, (.42, .22, 1.35), (0, .6, -.72), "iron iron iron_l", bevel=.05)
    b(r, (.38, .2, .3), (0, .78, -1.2), "iron", bevel=0)
    bx(r, (.44, .06, .3), (0, .47, -1.36), "red_d")
    for q in (-1, 1):       # stripe and number
        art(r, (q * .355, .56, .35), (q, .14, 0), [bar(-.42, -.06, .42, .06, .07)], "cream", .025)
        art(r, (q * .345, .63, .72), (q, .2, 0), [disc(0, 0, .1, 9)], "cream", .03)
    s(r, (0, .8, .22), (0, 1.15, .15), .06, "iron")
    s(r, (-.36, 1.14, .1), (.36, 1.14, .1), .045, "iron")
    for q in (-1, 1):
        s(r, (q * .2, 1.14, .1), (q * .4, 1.14, .02), .065, "leather_d")
    lamp = grp("GRP_Light_Head", r)
    for q in (-1, 1):
        rev(lamp, [(-.04, .09), (.05, .085), (.08, .04)], (q * .13, .635, 1.2), "glow_white", 7, rot=(58, 0, 0))
    snow(r, (0, .7, -.68), .4, .85, .13, 2, 9)
    snow(r, (0, .86, .78), .44, .4, .09, 3, 8, rot=(26, 0, 0), sink=.05)
    snow(r, (0, .87, -1.2), .36, .28, .1, 6, 7)
    for x, z, w, d, sd in ((-.38, -1.0, .36, .9, 4), (.4, -.7, .34, 1.1, 5), (.47, 1.0, .24, .5, 6)):
        snow(r, (x, 0, z), w, d, .2, sd, 8, sink=0)
    col(r, "Body", (.9, .9, 2.8), (0, .45, 0))


# ================================================================ timber

@prop("Forest_LogPile_A", (4.1, 1.7, 2.32), 860)
def log_pile_a(r):
    """Trunks along x between stakes, snow on top."""
    g = random.Random(6)
    R = .29
    rows = [(4, R), (3, R + .45), (2, R + .9)]
    for cnt, y in rows:
        for i in range(cnt):
            z = (i - (cnt - 1) / 2) * .55
            e = g.uniform(-.12, .12)
            key = ("bark log_l", "bark_l log_l", "bark_d log_l")[g.randrange(3)]
            rr = R * g.uniform(.93, 1.0)
            log(r, (-1.94 + e, y, z), (1.94 + e, y, z), rr, key, 9, rr * .95)
            for q in (-1, 1):
                art(r, (q * 1.94 + e, y, z), (q, 0, 0), [disc(0, 0, rr * .62, 7)], "log", .012)
                art(r, (q * 1.94 + e, y, z), (q, 0, 0), [disc(0, 0, rr * .28, 6)], "log_l", .024)
    for x in (-1.2, 1.2):
        for q in (-1, 1):
            log(r, (x, 0, q * 1.12), (x, 1.2, q * 1.06), .05, "bark_l log_l", 6)
    snow(r, (0, R + .9 + .2, 0), 3.7, .95, .28, 2, 14, over=.06)
    for q in (-1, 1):
        snow(r, (.2 * q, .97, q * .66), 3.4, .32, .16, 4 + q, 12)
        snow(r, (-.2 * q, .54, q * .95), 3.5, .28, .14, 7 + q, 12)
    col(r, "Logs", (4.0, 1.1, 2.2), (0, .55, 0))
    col(r, "Top", (4.0, .6, 1.2), (0, 1.35, 0))


@prop("Forest_LogPile_B", (2.5, 1.25, 1.79), 1000)
def log_pile_b(r):
    """Split firewood, a chopping block with the axe still in it (+z)."""
    g = random.Random(9)
    for q in (-1, 1):
        s(r, (q * 1.2, 0, -.62), (q * 1.2, 1.12, -.62), .115, "bark_l")
        s(r, (q * 1.2, 0, -.3), (q * 1.2, 1.12, -.3), .115, "bark_l")
    for row in range(5):
        cnt = 9 if row % 2 == 0 else 8
        for i in range(cnt):
            x = (i - (cnt - 1) / 2) * .245
            y = .13 + row * .195
            R = g.uniform(.115, .13)
            z0, z1 = -.8 + g.uniform(-.04, .04), -.12 + g.uniform(-.05, .05)
            a0 = i * .43 + row * .8
            pts = [(x + math.cos(a0 + 2 * math.pi * k / 5) * R, y + math.sin(a0 + 2 * math.pi * k / 5) * R * .95) for k in range(5)]
            v = [(a, e, z0) for a, e in pts] + [(a, e, z1) for a, e in pts]
            o = mesh(r, v, [[4, 3, 2, 1, 0], [5, 6, 7, 8, 9]] + [[k, (k + 1) % 5, 5 + (k + 1) % 5, 5 + k] for k in range(5)], "bark log_l plank", [1 + g.randrange(2)] * 2 + [0] * 5)
            o["held"] = True
    snow(r, (0, 1.0, -.46), 2.3, .72, .24, 3, 13, over=.05)
    log(r, (.45, 0, .55), (.45, .42, .55), .24, "bark log_l", 9)
    s(r, (.5, .42, .55), (.02, .86, .62), .045, "log_l")
    prism(r, [(-.06, 0), (.06, 0), (.05, .2), (-.05, .2)], .025, (.5, .36, .55), "iron_l", rot=(0, 20, 42))
    for x, z, a in ((-.4, .5, 20), (-.75, .35, 70), (.95, .4, -30), (-.2, .78, 120), (.85, .8, 60)):
        prism(r, [(-.2, 0), (.2, 0), (.2, .09), (-.2, .09)], .06, (x, 0, z), "log_l", rot_y=a)
    snow(r, (-.85, 0, .75), .5, .3, .1, 5, 7, sink=0)
    col(r, "Wood", (2.5, 1.2, .8), (0, .6, -.46))
    col(r, "Block", (.5, .5, .5), (.45, .25, .55))


def tyre(r, x, y, z, R=.46, w=.24, hub="iron_l"):
    c(r, R, w, (x, y, z), "tire", 11, "x")
    c(r, R * .5, w + .06, (x, y, z), hub, 7, "x")


@prop("Forest_LogTruck", (2.73, 3.21, 9.0), 2700)
def log_truck(r):
    """Old bonneted truck with a load of trunks, cab towards +z. Snowed in where it stopped."""
    # frame, wheels
    for q in (-1, 1):
        bx(r, (.14, .24, 8.2), (q * .42, .82, -.1), "iron")
        tyre(r, q * 1.08, .5, 3.25, .5, .28)
        for z in (-1.0, -2.05, -3.55):
            tyre(r, q * 1.02, .5, z, .5, .42)
    for z in (3.25, -1.0, -2.05, -3.55):
        c(r, .09, 2.0, (0, .5, z), "iron", 6, "x")
        for q in (-1, 1):
            bx(r, (.12, .3, .3), (q * .42, .62, z), "iron")
    # bonnet, grille, wings
    prism(r, [(2.35, .95), (4.05, .95), (4.12, 1.1), (4.08, 1.68), (3.9, 1.78), (2.35, 1.95)], .56, (0, 0, 0), "pine_d pine pine_l", bevel=.05)
    bx(r, (.86, .62, .08), (0, 1.32, 4.12), "iron")
    for i in range(6):
        bx(r, (.05, .56, .04), (-.35 + i * .14, 1.32, 4.17), "iron_l")
    b(r, (2.5, .26, .18), (0, .74, 4.36), "iron_l", bevel=.03)
    for q in (-1, 1):
        bx(r, (.1, .16, .4), (q * .42, .81, 4.12), "iron")
        prism(r, [(2.5, .8), (2.6, .98), (2.9, 1.14), (3.65, 1.14), (3.95, .9), (3.86, .84), (3.6, 1.04), (2.92, 1.04), (2.68, .9)], .29, (q * 1.0, 0, 0), "pine_d")
        prism(r, [(2.95, 1.1), (3.6, 1.1), (3.5, 1.3), (3.0, 1.4)], .1, (q * .62, 0, 0), "pine_d")
        c(r, .18, .2, (q * .9, 1.3, 3.72), "iron_l", 9, "z")
        s(r, (q * .9, 1.0, 3.7), (q * .9, 1.2, 3.7), .08, "iron")
        bx(r, (.42, .07, 1.1), (q * 1.02, .625, 1.9), "iron")
        bx(r, (.66, .12, .14), (q * .7, .675, 1.9), "iron")
    lamp = grp("GRP_Light_Head", r)
    for q in (-1, 1):
        rev(lamp, [(-.02, .15), (.05, .14), (.09, .06)], (q * .9, 1.3, 3.82), "glow_white", 9, rot=(90, 0, 0))
    # cab
    taper(r, foot(1.12, .85, .1), .9, foot(1.12, .85, .1), 1.92, "pine_d pine", lambda i: 0 if i % 4 == 2 else 1)
    taper(r, foot(1.06, .79, .1), 1.9, foot(.96, .66, .1), 2.62, "glass")
    for qx in (-1, 1):
        for z0, z1 in ((.7, .58), (-.7, -.58)):
            s(r, (qx * .98, 1.88, z0), (qx * .88, 2.66, z1), .15, "pine")
        s(r, (qx * 1.05, 1.9, -.05), (qx * .95, 2.64, -.05), .09, "pine")
    s(r, (0, 1.92, .8), (0, 2.62, .67), .06, "pine")
    taper(r, foot(1.08, .8, .14), 2.6, foot(.98, .7, .14), 2.74, "pine_d pine_l")
    for o in list(r.children)[-10:]:
        o.location.y -= 1.6      # the cab was built around z 0
    for q in (-1, 1):
        art(r, (q * 1.12, 1.4, 1.62), (q, 0, 0), [rect(0, .0, 1.1, .8)], "pine_l", .012)
        art(r, (q * 1.12, 1.42, 1.62), (q, 0, 0), [fir(0, 0, .3)], "cream", .024)
        s(r, (q * .93, 2.0, 2.34), (q * 1.29, 2.2, 2.42), .04, "iron")
        bx(r, (.05, .34, .2), (q * 1.29, 2.24, 2.42), "iron_l")
        art(r, (q * 1.02, 2.27, 1.95), (q, .1, 0), [[(-.2, -.24), (-.06, -.24), (.14, .24), (.0, .24)]], "glass_l", .03)
    art(r, (0, 2.27, 2.33), (0, .18, 1), [[(-.72, -.26), (-.5, -.26), (-.2, .26), (-.42, .26)], [(.3, -.26), (.4, -.26), (.66, .26), (.56, .26)]], "glass_l", .03)
    c(r, .07, 2.2, (.98, 2.05, .62), "iron_l", 7)
    c(r, .095, .1, (.98, 3.16, .62), "iron", 7)
    # bunks with stakes, the load
    bx(r, (2.3, .1, .2), (0, .98, .55), "iron")
    for z in (-.35, -3.75):
        bx(r, (2.5, .22, .24), (0, 1.02, z), "rust")
        for q in (-1, 1):
            bx(r, (.12, 1.35, .18), (q * 1.2, 1.7, z), "rust")
    g = random.Random(5)
    R = .31
    for cnt, y in ((3, 1.42), (4, 1.88), (3, 2.34)):
        for i in range(cnt):
            x = (i - (cnt - 1) / 2) * .565
            e, rr = g.uniform(-.16, .16), R * g.uniform(.9, 1.0) * (.93 if cnt == 4 else 1)
            key = ("bark log_l", "bark_l log_l", "bark_d log_l")[g.randrange(3)]
            log(r, (x, y, -4.3 + e), (x, y, .36 + e), rr, key, 9, rr * .94)["held"] = True
            art(r, (x, y, -4.3 + e), (0, 0, -1), [disc(0, 0, rr * .6, 7)], "log", .014)
            art(r, (x, y, .36 + e), (0, 0, 1), [disc(0, 0, rr * .6, 7)], "log", .014)
    for z in (-1.3, -2.8):          # chains over the load
        rope(r, [(-1.12, .95, z), (-1.21, 1.9, z), (-.92, 2.645, z), (.92, 2.645, z), (1.21, 1.9, z), (1.12, .95, z)], .045, "iron_l")
    bx(r, (1.9, .2, .08), (0, .82, -4.2), "rust_d")
    for q in (-1, 1):
        c(r, .1, .06, (q * .75, .82, -4.26), "red_l", 7, "z")
    bx(r, (.04, .34, .55), (0, 2.3, -4.36), "red_l")
    # snow
    snow(r, (0, 2.6, -1.95), 1.62, 4.3, .3, 3, 16, over=.08)
    snow(r, (0, 2.735, 1.6), 2.0, 1.44, .22, 4, 12)
    snow(r, (0, 1.83, 3.2), 1.0, 1.4, .16, 5, 11, rot=(6, 0, 0), sink=.07)
    for q in (-1, 1):
        snow(r, (q * 1.02, 1.13, 3.28), .46, .7, .1, 7 + q, 8)
        for z, d, sd in ((3.2, 1.7, 1), (-1.5, 2.6, 2), (-3.7, 1.4, 3)):
            snow(r, (q * 1.12, 0, z), .44, d, .3, sd + q, 9, sink=0)
    col(r, "Load", (2.5, 2.9, 5.0), (0, 1.45, -1.95))
    col(r, "Cab", (2.4, 2.8, 1.8), (0, 1.4, 1.6))
    col(r, "Bonnet", (2.4, 1.8, 2.0), (0, .9, 3.4))


# ================================================================ cars

def car(r, key, dark, light, wagon=False, tilt=None):
    """Small saloon or estate, nose to +z, 4.1 m."""
    g = grp("Car", r, rot=tilt)
    W, L = .84, 2.02
    for q in (-1, 1):
        for z in (-1.28, 1.24):
            c(g, .31, .2, (q * .752, .31, z), "tire", 9, "x")
            c(g, .16, .23, (q * .752, .31, z), "iron_l", 7, "x")
    prism(g, [(-L, .34), (-L - .02, .7), (-L + .1, .86), (.7, .88), (1.75, .78), (L, .64), (L + .02, .36), (1.6, .26), (-1.6, .26)], W, (0, 0, 0), f"{dark} {key} {light}", bevel=.06)
    zb = -1.9 if wagon else -1.28
    prof = [(zb, .85), (.72, .85), (.18, 1.36), (-1.72 if wagon else -.86, 1.38)]
    prism(g, prof, (.76, .6, .86, 1.38), (0, 0, 0), "glass")
    zt = -1.74 if wagon else -.88
    prism(g, [(zt - .03, 1.34), (.26, 1.31), (.2, 1.41), (zt + .05, 1.43)], .63, (0, 0, 0), f"{dark} {key} {light}")
    for q in (-1, 1):
        s(g, (q * .755, .84, .72), (q * .61, 1.36, .17), .07, key)
        s(g, (q * .755, .84, zb + .02), (q * .61, 1.36, zt), .09, key)
        for z in ((-.35, -1.15) if wagon else (-.35,)):
            s(g, (q * .765, .84, z), (q * .615, 1.36, z), .07, key)
        c(g, .13, .06, (q * .58, .62, L + .0), "cream", 8, "z")
        bx(g, (.24, .12, .05), (q * .6, .66, -L - .005), "red_l")
        bx(g, (.02, .035, .16), (q * (W + .005), .74, .1), "iron_l")
    for e in (-1, 1):
        b(g, (1.62, .13, .12), (0, .42, e * (L + .02)), "iron_l")
    bx(g, (.7, .16, .05), (0, .6, L + .01), "iron")
    bx(g, (.42, .12, .03), (0, .56, -L - .02), "cream")
    return g


@prop("Forest_SnowCar_A", (2.5, 1.7, 4.85), 1000)
def snow_car_a(r):
    """Saloon, buried to the windows. Somebody has wiped a hole into the windscreen, from the inside."""
    g = car(r, "blue", "blue_d", "blue_l", tilt=(0, 0, 3))
    snow(g, (0, 1.42, -.36), 1.24, 1.12, .28, 1, 11, over=.05)
    snow(g, (0, .86, 1.32), 1.5, 1.0, .2, 2, 11, rot=(7, 0, 0), sink=.06)
    snow(g, (0, .86, -1.62), 1.48, .62, .24, 3, 10)
    n = Vector((0, .54, .51)).normalized()      # windscreen: snow with a wiped hole
    art(g, (0, 1.1, .455), n, [[(-.62, -.3), (.62, -.3), (.6, -.05), (-.61, -.12)], [(-.61, -.12), (-.3, -.1), (-.26, .2), (-.52, .27)], [(.3, -.07), (.6, -.05), (.52, .27), (.2, .24)]], "snow_d", .03)
    art(g, (0, 1.1, .455), n, [[(-.24, -.02), (-.18, .16), (.1, .18), (.22, .02), (.04, -.06)]], "glass_l", .03)
    drift(r, 2.5, 4.9, .66, 3, .74, 18, sq=3.2, dips=.45)
    col(r, "Car", (1.8, 1.45, 4.2), (0, .72, 0))


@prop("Forest_SnowCar_B", (3.1, 1.84, 4.8), 1300)
def snow_car_b(r):
    """Estate with skis on the roof. The door stands open and the family's things lie in the snow."""
    g = car(r, "red", "red_d", "red_l", True)
    for z in (-1.3, -.2):
        bx(g, (1.3, .05, .06), (0, 1.48, z), "iron_l")
        for q in (-1, 1):
            bx(g, (.04, .1, .05), (q * .56, 1.42, z), "iron_l")
    for x, key in ((-.42, "blaze"), (-.28, "blaze"), (.36, "blue_l"), (.5, "blue_l")):
        rope(g, [(x, 1.53, -1.75), (x, 1.53, .2), (x, 1.58, .38)], .08, key)
    b(g, (.52, .22, 1.24), (.03, 1.6, -.75), "leather_d leather leather")
    snow(g, (.03, 1.7, -.75), .5, 1.2, .13, 4, 8)
    snow(g, (0, 1.42, -1.55), 1.1, .3, .1, 9, 8)
    snow(g, (0, .85, 1.35), 1.45, .95, .16, 2, 10, rot=(7, 0, 0), sink=.06)
    # driver's door open on the camera side (-x), dark behind it
    art(g, (-.84, .6, .2), (-1, 0, 0), [rect(0, 0, .95, .44)], "iron", .035)
    d = grp("Door", g, (-.84, 0, .68), 62)
    prism(d, [(0, .36), (0, .86), (-.95, .86), (-.95, .36)], .035, (0, 0, 0), "red")
    prism(d, [(-.08, .84), (-.5, 1.3), (-.92, 1.32), (-.92, .84)], .018, (0, 0, 0), "glass")
    # suitcase, a child's boot, scarf
    b(r, (.62, .16, .42), (-1.1, .2, -.75), "leather", rot=(0, 24, 8))
    b(r, (.6, .3, .06), (-1.0, .4, -1.0), "leather_d", rot=(-24, 24, 8))
    bx(r, (.4, .1, .26), (-1.1, .3, -.72), "cream", rot=(4, 40, 0))
    for dz in (0, .16):
        bx(r, (.1, .3, .1), (-1.24, .16, dz), "gold_l")
        bx(r, (.18, .1, .115), (-1.29, .06, dz), "gold_l")
    drift(r, 2.7, 4.9, .4, 6, .7, 18, at=(.1, 0, 0), sq=3.2)
    recentre(r)
    col(r, "Car", (1.8, 1.45, 4.2), (.15, .72, 0))
    NOTES["Forest_SnowCar_B"] = "Open door and suitcase on the -x side, the side the camera sees."


# ================================================================ trails

@prop("Forest_TrailBoard", (2.75, 2.63, 1.03), 1050)
def trail_board(r):
    """Hiking map on the front, on the back the ones who did not come home."""
    for q in (-1, 1):
        log(r, (q * 1.05, 0, 0), (q * 1.05, 2.4, 0), .085, "bark log_l", 7)
        s(r, (q * 1.04, 1.95, .05), (q * 1.04, 2.25, .36), .06, "bark_l")
        s(r, (q * 1.06, 1.95, -.05), (q * 1.06, 2.25, -.36), .06, "bark_l")
        snow(r, (q * 1.05, 0, 0), .5, .46, .2, 3 + q, 7, sink=0)
    bx(r, (2.0, 1.3, .1), (0, 1.4, 0), "log")
    for y in (.72, 2.08):
        bx(r, (2.16, .1, .16), (0, y, 0), "log_d")
    gable(r, 1.36, .5, -.5, 2.2, 2.5, "log_d", .06)
    for q in (-1, 1):
        slope_snow(r, 0, 2.26, q * .5, 2.57, 0, 2.6, .98, .12, 4 + q, 12)
    # map: paper, forest, lake, path, places
    f = (0, 1.4, .05)
    art(r, f, (0, 0, 1), [rect(0, -.08, 1.8, 1.04)], "cream", .012)
    art(r, f, (0, 0, 1), [[(-.8, -.5), (.8, -.5), (.84, .12), (.4, .2), (-.3, .16), (-.82, .21)]], "pine_l", .024)
    art(r, f, (0, 0, 1), [disc(-.42, -.06, .27, 10, .66)], "ice", .036)
    pts = [(-.7, -.42), (-.3, -.36), (.0, -.28), (.1, -.05), (.05, .08), (.35, .1), (.6, -.02)]
    art(r, f, (0, 0, 1), [bar(*a, *e, .035, .012) for a, e in zip(pts, pts[1:])], "cream", .048)
    art(r, f, (0, 0, 1), [star(.62, -.02, .1), fir(.02, -.34, .12), disc(-.7, -.42, .05, 7), fir(.3, -.2, .1), fir(.5, -.3, .13), fir(.68, -.22, .1), fir(-.08, .02, .1)], "red_l pine_d", .06, tones=[0, 1, 0, 1, 1, 1, 1])
    text(r, "BLACKPINE", (0, 1.73, .05), (0, 0, 1), .085, "red_d", .26, .072)
    # back: notes, photographs, one lantern still burns below them
    k = (0, 1.4, -.05)
    g = random.Random(3)
    notes, faces, eyes = [], [], []
    for i in range(10):
        x, y = -.76 + (i % 5) * .38 + g.uniform(-.03, .03), .12 - (i // 5) * .52 + g.uniform(-.03, .03)
        notes.append(rect(x, y, .27, .36))
        faces.append(rect(x, y + .05, .19, .18))
        eyes += [disc(x, y + .07, .045, 6), [(x - .07, y - .035), (x + .07, y - .035), (x + .045, y + .02), (x - .045, y + .02)], rect(x, y - .11, .17, .025)]
    art(r, k, (0, 0, -1), notes, "cream snow_l", .012, tones=[i % 3 == 0 for i in range(10)])
    art(r, k, (0, 0, -1), faces, "fur_l ice_d", .024, tones=[i % 2 for i in range(10)])
    art(r, k, (0, 0, -1), eyes, "bark_d", .036)
    art(r, k, (0, 0, -1), [bar(-.52, -.52, -.24, -.18, .04), bar(-.52, -.18, -.24, -.52, .04), bar(.24, -.06, .52, .28, .04), bar(.24, .28, .52, -.06, .04)], "red_l", .048)
    bx(r, (1.1, .14, .05), (0, 1.93, -.06), "red_d")
    text(r, "MISSING", (0, 1.93, -.085), (0, 0, -1), .075, "cream", .26, .013)
    lamp = grp("GRP_Light_Board", r)
    lantern(r, lamp, (-.6, .0, -.3), .7, hang=False)
    lantern(r, lamp, (-.32, .0, -.36), .5, hang=False)
    col(r, "Board", (2.3, 2.4, .3), (0, 1.2, 0))
    NOTES["Forest_TrailBoard"] = "Map on +z, photographs of the missing on -z (the side the camera sees). Light_Board = two small lanterns at (-0.6, 0.1, -0.3)."


@prop("Forest_SignPost", (2.04, 2.7, 1.07), 620)
def sign_post(r):
    """Arrows to the lake, the market and the lodge, readable from both sides."""
    log(r, (0, 0, 0), (0, 2.6, 0), .08, "bark log_l", 7)
    for i, (word, y, yaw, sg, key) in enumerate((("MARKET", 2.25, 10, 1, "red"), ("LAKE", 1.86, -28, -1, "blue"), ("LODGE", 1.47, 36, 1, "pine"))):
        g = grp("Arrow", r, (0, y, 0), yaw)
        L = .34 + .105 * len(word)
        x0, x1 = -.24 * sg, L * sg
        P = [(x0, -.145), (x1, -.145), (x1 + .19 * sg, 0), (x1, .145), (x0, .145), (x0 + .08 * sg, 0)]
        prismz(g, P, -.095, .095, "log_l")
        for k in (-1, 1):
            q = [((x * (.94 if abs(x) > .3 else .9)) * -k, yy * .82) for x, yy in P]
            art(g, (0, 0, k * .095), (0, 0, k), [q], key, .012)
            text(g, word, ((x0 + x1) / 2 + .03 * sg, 0, k * .095), (0, 0, k), .095, "cream", .26, .025)
        snow(g, ((x0 + x1) / 2, .145, 0), abs(x1 - x0) * .96, .17, .08, i, 9, sink=.02)
    snow(r, (0, 2.6, 0), .19, .19, .1, 5, 7)
    drift(r, .8, .75, .24, 3, .4, 9)
    recentre(r)
    col(r, "Post", (.22, 2.6, .22), (0, 1.3, 0))


@prop("Forest_Lantern", (.96, 2.24, .5), 400)
def lantern_post(r):
    """Trail lantern on a bent pole, one every few steps along the ways."""
    log(r, (-.22, 0, 0), (-.2, 1.7, 0), .06, "bark log_l", 6, .05)
    log(r, (-.2, 1.66, 0), (.02, 2.12, 0), .05, "bark log_l", 6, .04)
    log(r, (.0, 2.1, 0), (.42, 2.16, 0), .04, "bark log_l", 6, .03)
    s(r, (-.18, 1.45, 0), (.12, 2.1, 0), .035, "bark_l")
    lamp = grp("GRP_Light_Lantern", r)
    s(r, (.3, 2.14, 0), (.3, 1.99, 0), .022, "iron")
    lantern(r, lamp, (.3, 1.41, 0), 1.3, hang=False)
    snow(r, (.3, 1.98, 0), .16, .16, .07, 2, 6, sink=.02)
    snow(r, (.2, 2.175, 0), .4, .08, .06, 3, 7, sink=.03)
    bx(r, (.16, .1, .14), (-.21, 1.2, 0), "red_l")
    drift(r, .55, .52, .2, 4, .4, 8, at=(-.21, 0, 0))
    recentre(r)
    col(r, "Post", (.2, 2.0, .2), (-.2, 1.0, 0))


@prop("Forest_Fence", (3.0, 1.23, .45), 460)
def fence(r):
    """Split rails, 3 m, tiles along x."""
    for x, h in ((-.75, 1.14), (.75, 1.08)):
        log(r, (x, 0, 0), (x + .03, h, 0), .08, "bark log_l", 7, .07)
        snow(r, (x + .03, h, 0), .17, .17, .09, int(x * 4), 6, sink=.02)
        snow(r, (x, 0, 0), .4, .4, .17, int(x * 4) + 9, 7, sink=0)
    for y, dz, key in ((.42, .08, "log"), (.86, -.08, "log_d")):
        log(r, (-1.5, y + .02, dz), (1.5, y - .02, dz), .06, key + " log_l", 6)
    snow(r, (-.02, .925, -.08), 2.7, .08, .08, 3, 12, sink=.06)
    snow(r, (.1, .475, .08), 1.2, .1, .06, 5, 8, sink=.02)
    col(r, "Fence", (3.0, 1.0, .25), (0, .5, 0))


@prop("Forest_Bridge", (3.23, 1.75, 5.97), 1500)
def bridge(r):
    """Footbridge along z. The deck is flush with the ground (0.02 m), only the rails are solid."""
    g = random.Random(4)
    fl = group(r, "Floor")
    n = 16
    for i in range(n):
        z = -2.82 + i * 5.64 / (n - 1)
        if i == 10:
            continue
        bx(fl, (2.5 + g.uniform(-.1, .06), .05, .325), (g.uniform(-.04, .04), -.005, z), ("plank", "plank_d", "log_l", "plank")[g.randrange(4)])
    art(fl, (0, .0, -2.82 + 10 * 5.64 / (n - 1)), (0, 1, 0), [rect(0, 0, 2.2, .37)], "bark_d", .017, up=(0, 0, 1))
    lamp = grp("GRP_Light_Bridge", r)
    for q in (-1, 1):
        X = q * 1.4
        log(r, (X, .1, -2.95), (X, .1, 2.95), .13, "bark log_l", 7)
        for i, z in enumerate((-2.7, -.9, .9, 2.7)):
            h = 1.375 if i in (0, 3) else 1.0
            log(r, (X, 0, z), (X, h, z), .105, "bark_l log_l", 7)
            if h > 1.1 and not (q < 0) == (i == 0):
                snow(r, (X, h, z), .2, .2, .1, i + q, 6, sink=.02)
        log(r, (X, .95, -2.8), (X, .95, 2.8), .06, "log log_l", 6)
        for z in (-2.7, -.9, .9):
            s(r, (X - q * .044, .2, z), (X - q * .044, .92, z + 1.8), .06, "log_l")
            s(r, (X + q * .036, .92, z), (X + q * .036, .2, z + 1.8), .06, "log_l")
        snow(r, (X, 1.0, -.1), .12, 5.0, .1, 7 + q, 16, sink=.02)
        z = -2.7 if q < 0 else 2.7
        lantern(r, lamp, (X, 1.335, z), 1.1, hang=False)
        for z, d, sd in ((-1.8, 1.3, 1), (.9, 1.7, 2)):
            snow(r, (q * 1.5, 0, z), .22, d, .2, sd + q, 8, sink=0)
        col(r, "Rail", (.3, 1.1, 5.9), (X, .55, 0))
    for x, z, w, d, sd in ((-.75, -1.6, .8, 1.2, 1), (.85, .5, .6, 1.5, 2), (-.95, 2.1, .5, .9, 3)):
        snow(fl, (x, .02, z), w, d, .05, sd, 8, jit=.12, sink=.02)
    NOTES["Forest_Bridge"] = "Deck 2.5 m wide, walk along z. Floor without collision. Light_Bridge = lanterns at (-1.4, 1.53, -2.7) and (1.4, 1.53, 2.7)."


@prop("Forest_SledGate", (5.3, 3.85, 1.0), 1900)
def sled_gate(r):
    """Start of the toboggan run, 4.4 m clear. Readable from both sides."""
    X = 2.38
    for q in (-1, 1):
        c(r, .13, 3.0, (q * X, 1.5, 0), "cream", 9)
        for k in range(6):
            c(r, .14, .24, (q * X, .4 + k * .46, 0), "red", 9, rot=(0, 0, 0))
        for z in (-1, 1):
            s(r, (q * X, 1.0, z * .05), (q * X, .03, z * .46), .09, "log_d")
        c(r, .17, .07, (q * X, 3.02, 0), "gold", 9)
        snow(r, (q * X, 0, 0), .5, .9, .22, 3 + q, 9, sink=0)
        # flags
        log(r, (q * X, 3.0, 0), (q * X, 3.85, 0), .025, "iron_l", 5)
        v = [(q * X, 3.82, .0), (q * X, 3.5, .0), (q * (X - .5), 3.6, .07), (q * (X - .46), 3.76, .05)]
        mesh(r, v + [(a, e, z - .02) for a, e, z in v], [[0, 1, 2, 3], [7, 6, 5, 4], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], "blaze")
    # board with a curved top
    top = [(-X, 2.42), (X, 2.42), (X, 2.86), (1.3, 3.14), (.5, 3.3), (-.5, 3.3), (-1.3, 3.14), (-X, 2.86)]
    prismz(r, top, -.08, .08, "log_d")
    inner = [(x * .965, 2.5 + (y - 2.42) * .82) for x, y in top]
    for k in (-1, 1):
        art(r, (0, 0, k * .08), (0, 0, k), [inner], "red", .012)
        text(r, "SLED RUN", (0, 2.8, k * .08), (0, 0, k), .27, "cream", .24, .025)
        art(r, (0, 0, k * .08), (0, 0, k), [star(-1.92, 2.69, .15), star(1.92, 2.69, .15)], "gold_l", .025)
    for x, w, y, a in ((0, 1.1, 3.3, 0), (.93, .95, 3.215, -11.5), (-.93, .95, 3.215, 11.5), (1.86, 1.05, 3.0, -14.5), (-1.86, 1.05, 3.0, 14.5)):
        snow(r, (x, y, 0), w, .24, .15, int(x * 9) + 20, 9, rot=(0, 0, a), sink=.04)
    # a little sled as a crest
    for q in (-1, 1):
        rope(r, [(-.4, 3.44, q * .07), (.3, 3.44, q * .07), (.46, 3.54, q * .07), (.44, 3.66, q * .07)], .03, "iron_l")
        for x in (-.25, .15):
            s(r, (x, 3.45, q * .07), (x, 3.58, q * .07), .035, "gold_d")
    bx(r, (.72, .04, .2), (-.02, 3.59, 0), "gold")
    lamp = grp("GRP_Light_Gate", r)
    for k in (-1, 1):
        chain(r, lamp, (-X, 2.46, k * .12), (X, 2.46, k * .12), .16, 11, rad=.065, off=.05)
    for q in (-1, 1):
        col(r, "Post", (.35, 3.0, .7), (q * X, 1.5, 0))
    NOTES["Forest_SledGate"] = "The run goes through along z, clear width 4.4 m, clear height 2.2 m."
