"""Rust Harbor, package P4: quay and docks, the guns and the net, and everything that stands around.

Seen from (-x, -z) and 50 degrees above: signs, faces and fronts look to -z or -x. Flat things on the ground lie 3 cm up.
Quay parts: the land lies at +z, the water at -z, the wall face at z = -0.5. Docks: a raster of 4 m, 2 m wide.
What goes below the ground (quay walls down to -1.8, piles) is built with deep=True, the kit would cut it off.
What the game switches or moves is a mesh of its own (Light_*, Anim_*, Rope). The helpers in the first part are those of
checkpoint/props.py in the colours of the harbor.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

from harbor.kit import *  # noqa: F401,F403
from harvest import kit as _hk
from harvest.kit import _owner  # noqa: F401

# the harvest kit cuts everything off below the ground, but a quay wall is all below it
DEEP, _cull_ground = set(), _hk.cull_ground
_hk.cull_ground = lambda r: None if r.name.split(".")[0] in DEEP else _cull_ground(r)

UP, FRONT, LEFT = (0, 1, 0), (0, 0, -1), (-1, 0, 0)

STROKES.update({  # letters in a 1 x 1.6 field
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, 1.6, .9, .8), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (0, 1.6, .7, 1.6), (.7, 1.6, 1, 1.2), (1, .4, 1, 1.2), (1, .4, .7, 0), (0, 0, .7, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (0, 1.6, .5, .7), (.5, .7, 1, 1.6), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "W": ((0, 0, 0, 1.6), (0, 0, .5, .9), (.5, .9, 1, 0), (1, 0, 1, 1.6)),
    "Y": ((0, 1.6, .5, .8), (1, 1.6, .5, .8), (.5, 0, .5, .8)),
    "Z": ((0, 1.6, 1, 1.6), (0, 0, 1, 1.6), (0, 0, 1, 0)),
    "J": ((1, 0, 1, 1.6), (0, 0, 1, 0), (0, 0, 0, .5)),
    "0": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "1": ((.5, 0, .5, 1.6), (.2, 1.25, .5, 1.6)),
    "2": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 0, 0, .8), (0, 0, 1, 0)),
    "3": ((0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (.2, .8, 1, .8), (0, 0, 1, 0)),
    "4": ((0, .6, 0, 1.6), (0, .6, 1, .6), (.75, 0, .75, 1.2)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
    ".": ((.4, 0, .6, 0),),
    "Q": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (.55, .5, 1.1, -.15)),
    "X": ((0, 0, 1, 1.6), (0, 1.6, 1, 0)),
    "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "6": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "8": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 1.6, 1, 1.6), (0, .8, 1, .8), (0, 0, 1, 0)),
    "9": ((0, .8, 0, 1.6), (1, 0, 1, 1.6), (0, 1.6, 1, 1.6), (0, .8, 1, .8)),
    "-": ((.15, .8, .85, .8),),
    "?": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (.5, .8, 1, .8), (.5, .45, .5, .8), (.5, 0, .5, .12)),
    "!": ((.5, .5, .5, 1.6), (.5, 0, .5, .12)),
})


def s(r, p0, p1, w, key, h=None):
    """Bar between two points. Only thin ones go without end caps."""
    return bev.seg("p", p0, p1, w, h or w, m(key), r) if w >= .06 else Y.s(r, p0, p1, w, key, h)


def rc(x, y, w, h):
    """Rectangle around its middle, for art()."""
    return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]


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


def frame(n, up=(0, 1, 0)):
    """Normal, right and up as somebody sees them who stands in front of a face (Unity is left-handed)."""
    n = Vector(n).normalized()
    right = Vector(up).cross(-n).normalized()
    return n, right, (-n).cross(right).normalized()


def art(r, at, n, polys, key, t=.013, up=(0, 1, 0), tones=None):
    """Flat painted shapes [(right, up), ...] on a face with the normal n, t in front of it. One part, many polygons."""
    if not polys:
        return None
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


def dsc(x, y, R, n=10, sq=1.0):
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


def log(r, p0, p1, rad, key="wood_d wood_l", n=8, r1=None):
    """Round wood_d between two points, the cut ends in the second colour."""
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


def splat(r, x, z, rad, key, y, seed, n=8, sx=1.0):
    g = random.Random(seed)
    return flat(r, [([(x + math.cos(2 * math.pi * i / n) * rad * sx * g.uniform(.82, 1.06), z + math.sin(2 * math.pi * i / n) * rad * g.uniform(.82, 1.06)) for i in range(n)], key)], y)


def recentre(r):
    """Origin in the middle of the footprint, collision included."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    cx, cy = ((min(p[i] for p in pts) + max(p[i] for p in pts)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= cx
        o.location.y -= cy


def model(name, size, budget, middle=True, deep=False, **k):
    def deco(fn):
        if deep:
            DEEP.add(name)
        def run(r):
            fn(r)
            unstick(r)
            if middle:
                recentre(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


def put(r, x, z, yaw=0.0, y=0.0, rot=None):
    """A place to build on. yaw 90: its front looks to -x."""
    return bev.grp("set", r, (x, y, z), rot_y=yaw, rot=rot)


def boxes(r, items, key):
    """Many plain boxes as one part: [(w, h, d, x, y, z, colour index)], y = foot."""
    if not items:
        return None
    S_ = []
    for w, h, d, x, y, z, k in items:
        ring = lambda q: [(x - w / 2, q, z - d / 2), (x + w / 2, q, z - d / 2), (x + w / 2, q, z + d / 2), (x - w / 2, q, z + d / 2)]
        S_.append((ring(y), ring(y + h), k, k))
    return _from(_hexas(r, S_, key))


def bottle(r, at, key="green", h=.3, n=6, rad=.045, label=None):
    rev(r, [(0, rad), (h * .55, rad), (h * .72, rad * .4), (h, rad * .4)], at, key, n)
    if label:
        rev(r, [(h * .15, rad * 1.12), (h * .42, rad * 1.12)], at, label, n)


def mug(r, at, key="white", rad=.045, h=.09):
    c(r, rad, h, (at[0], at[1] + h / 2, at[2]), key, 7)
    bx(r, (.05, .05, .014), (at[0] + rad + .012, at[1] + h * .55, at[2]), key)


def plate(r, at, key="white", rad=.12):
    rev(r, [(0, rad * .6), (.022, rad), (.012, rad * .6)], at, key, 9)


def pot(r, at, rad, h, key="coral_d coral", n=8):
    """Flower pot with a rim, earth inside."""
    x, y, z = at
    rev(r, [(0, rad * .68), (h * .78, rad * .92), (h * .78, rad), (h, rad)], at, key, n, tone=lambda k, i: 1 if k > 1 else 0)
    c(r, rad * .86, .02, (x, y + h + .004, z), "soil", n)


def tuft(r, at, n, rad, h, key, seed, w=.035, lean=24):
    """Blades or stalks that grow out of one spot."""
    g = random.Random(seed)
    for i in range(n):
        a = 2 * math.pi * (i + g.uniform(-.3, .3)) / n
        cone(r, (at[0] + math.cos(a) * rad, at[1], at[2] + math.sin(a) * rad), w, h * g.uniform(.75, 1.1), key.split()[i % len(key.split())], 3,
             rot=(math.sin(a) * lean, 0, -math.cos(a) * lean))


def shrub(r, at, radii, key, seed, sub=1, jit=.16):
    return bev.blob("p", radii, at, ms(key), r, seed=seed, subdiv=sub, jit=jit)


def blooms(r, spots, rad, keys, seed=1):
    """Flower heads: flat little drums."""
    g = random.Random(seed)
    for x, y, z in spots:
        rev(r, [(-rad * 1.3, rad * .2), (rad * .15, rad), (rad * .5, 0)], (x, y, z), g.choice(keys.split()), 5)


def crate(r, x, z, w, h, d, yaw=0.0, y=0.0, key="wood wood_d wood_l", lid=True, bands=2):
    """Slatted wooden box: dark core, boards in front."""
    p = put(r, x, z, yaw, y)
    k = key.split()
    bx(p, (w - .05, h - .02, d - .05), (0, h / 2 - .005, 0), k[1])
    B = []
    for i in range(bands):
        hh = (h - .03 * (bands + 1)) / bands
        q = .03 + i * (hh + .03)
        B += [(w, hh, .035, 0, q, e * (d / 2 - .018), (i + (e > 0)) % 2) for e in (-1, 1)] + [(.035, hh, d - .08, e * (w / 2 - .018), q, 0, (i + 1) % 2) for e in (-1, 1)]
    boxes(p, B, k[0] + " " + k[2])
    boxes(p, [(.07, h, .07, e * (w / 2 - .02), 0, q * (d / 2 - .02), 0) for e in (-1, 1) for q in (-1, 1)], k[1])
    if lid:
        n = max(2, round(w / .24))
        boxes(p, [(w / n - .02, .035, d + .02, -w / 2 + w * (i + .5) / n, h, 0, i % 2) for i in range(n)], k[0] + " " + k[2])
    return p


def chair(r, x, z, yaw, key="wood_l", leg="wood_d", y=0.0, rot=None, seat=None, h=.92):
    """Chair for somebody who looks to -z."""
    p = bev.grp("set", r, (x, y, z), rot=rot, rot_y=yaw)
    b(p, (.44, .05, .42), (0, .45, 0), seat or key)
    boxes(p, [(.045, .44, .045, e * .18, 0, -.17, 0) for e in (-1, 1)] + [(.045, h, .045, e * .19, 0, .19, 0) for e in (-1, 1)] + [(.36, .03, .03, 0, .2, -.17, 0)], leg)
    boxes(p, [(.36, .1, .03, 0, h - .13, .19, 0), (.36, .07, .03, 0, h - .32, .19, 0)], key)
    return p


def stool(r, x, z, h=.48, R=.18, key="wood_l", leg="wood_d", y=0.0):
    p = put(r, x, z, 0, y)
    c(p, R, .05, (0, h - .025, 0), key, 9)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        s(p, (math.cos(a) * R * .55, h - .04, math.sin(a) * R * .55), (math.cos(a) * R * .95, 0, math.sin(a) * R * .95), .045, leg)
    return p


def sack(r, x, z, k=1.0, seed=1, key="canvas canvas_d", y=0.0, yaw=0.0):
    p = put(r, x, z, yaw, y)
    rev(p, [(0, .2 * k), (.12 * k, .25 * k), (.42 * k, .22 * k), (.52 * k, .09 * k), (.62 * k, .13 * k)], (0, 0, 0), key, 7, tone=lambda i, j: 1 if i == 3 or (j + seed) % 4 == 0 else 0)
    return p


def pigeon(r, at, yaw=0.0, key="steel steel_d cream", peck=0):
    p = bev.grp("set", r, at, rot=(peck, 0, 0) if peck and not yaw else None, rot_y=yaw)
    rev(p, [(-.13, .02), (-.05, .075), (.06, .07), (.12, .025)], (0, .1, .0), key, 6, tone=lambda k, i: 1 if k == 0 else 0, rot=(-68, 0, 0))
    ball(p, (0, .2, -.1), .042, "steel_d", 5)
    cone(p, (0, .195, -.13), .014, .05, "brass", 3, rot=(-95, 0, 0))
    bx(p, (.07, .015, .13), (0, .075, .15), "steel_d", rot=(8, 0, 0))
    boxes(p, [(.012, .06, .012, e * .025, 0, 0, 0) for e in (-1, 1)], "coral")
    return p


# ---------------------------------------------------------------- furniture, front to -z, foot at y 0

def lane(x0, x1, z0, z1):
    """Check: nothing higher than a carpet inside the rectangle, collision included."""
    def check(r):
        bpy.context.view_layer.update()
        out = []
        for o in r.children_recursive:
            if o.type != 'MESH':
                continue
            for f in o.data.polygons:
                p = [o.matrix_world @ o.data.vertices[i].co for i in f.vertices]
                X, Z, Y_ = [-q.x for q in p], [-q.y for q in p], [q.z for q in p]
                if max(Y_) > .09 and max(X) > x0 + .01 and min(X) < x1 - .01 and max(Z) > z0 + .01 and min(Z) < z1 - .01:
                    out.append(f"lane blocked by line {o.get('line', o.name)} at {round(sum(X) / len(X), 2), round(sum(Z) / len(Z), 2)}")
                    break
        return out[:9]
    return check


def room(name, size, free, budget=3000):
    """free = (x0, x1, z0, z1): the lane."""
    def deco(fn):
        model(name, size, budget, middle=False, own_check=lane(*free))(fn)
        NOTES[name] = f"Free lane x {free[0]}..{free[1]}, z {free[2]}..{free[3]}, open to -x. Backs at +z and +x. " + (fn.__doc__ or "").strip().split("\n")[0]
        return fn
    return deco


def light(k):
    """The lighter tone of a colour, for tops and panels."""
    return k + "_l" if k + "_l" in C else k


def cabinet(p, w, h, d, key="wood_d", doors=2, y=0.0, drawers=0, knob="brass", lift_=.08):
    """Cupboard with panelled doors, below them drawers."""
    k = key
    if lift_:
        bx(p, (w - .06, lift_ + .01, d - .06), (0, y + lift_ / 2, .01), "iron")
    b(p, (w, h - lift_ - .04, d), (0, y + lift_ + (h - lift_ - .04) / 2, 0), f"{k}_d {k} {k}", bevel=.02)
    b(p, (w + .06, .05, d + .04), (0, y + h - .025, -.01), f"{k}_d {light(k)} {light(k)}" if light(k) != k else k, bevel=0)
    n, y0, y1 = doors, y + lift_ + .04, y + h - .08
    F = -d / 2
    dh = min(.2, (y1 - y0) / max(1, drawers)) if drawers else 0
    P, Q, K = [], [], []
    for j in range(drawers):
        yy = y0 + dh * (j + .5)
        P.append(rc(0, yy, w - .1, dh - .03))
        K += [(e * w * .22, yy) for e in ((-1, 1) if w > .6 else (0,))]
    a = y0 + dh * drawers
    if n and y1 - a > .15:
        for i in range(n):
            cx, ww = -w / 2 + .04 + (w - .08) * (i + .5) / n, (w - .08) / n - .03
            P.append(rc(cx, (a + y1) / 2 + .01, ww, y1 - a - .03))
            Q.append(rc(cx, (a + y1) / 2 + .01, ww - .13, y1 - a - .16))
            K.append((cx + (ww / 2 - .05) * (1 if i % 2 == 0 else -1), (a + y1) / 2))
    lit = light(k)
    if P:
        art(p, (0, 0, F), FRONT, P, lit, .012)
    if Q:
        art(p, (0, 0, F), FRONT, Q, k, .023)
    boxes(p, [(.035, .035, .06, x, yy - .017, F - .015, 0) for x, yy in K], knob)
    return p


def shelf(p, w, h, d, rows, key="wood_d", y=0.0, back=True, plinth=.06):
    """Open shelf. Returns the heights of its boards."""
    k = key
    boxes(p, [(.045, h, d, e * (w / 2 - .022), y, 0, 0) for e in (-1, 1)] + [(w + .05, .045, d + .03, 0, y + h - .02, -.01, 1)], f"{k} {light(k)}")
    if back:
        bx(p, (w - .03, h - .05, .025), (0, y + h / 2, d / 2 - .015), k + "_d")
    ys = [y + plinth + (h - plinth) * i / rows for i in range(rows)]
    boxes(p, [(w - .055, .035, d - .025, 0, q - .035, -.0025, 0) for q in ys], k)
    return ys


def books(p, x0, x1, y, z, seed, h=.25, d=.17, keys="red_d green blue_d hazard_d canvas", w=(.045, .085), gap=.12):
    g, B, x, n = random.Random(seed), [], x0, len(keys.split())
    while x < x1 - .05:
        if g.random() < gap:
            x += g.uniform(.05, .14)
            continue
        q = g.uniform(*w)
        if x + q > x1:
            break
        B.append((q - .005, h * g.uniform(.72, 1), d * g.uniform(.85, 1), x + q / 2, y, z, g.randrange(n)))
        x += q
    if B:
        boxes(p, B, keys)


def jars(p, xs, y, z, keys, h=.18, rad=.055, lid="wood_l", n=5):
    k = keys.split()
    for i, x in enumerate(xs):
        q = h * (1, .8, .92, .72)[i % 4]
        rev(p, [(0, rad * .9), (q * .75, rad), (q * .82, rad * .74), (q, rad * .74)], (x, y, z), k[i % len(k)] + " " + lid, n, tone=lambda a, _: 1 if a > 1 else 0)


def table(p, w, d, h=.76, key="wood", leg=None, cloth_=None, legw=.07):
    b(p, (w, .06, d), (0, h - .03, 0), f"{key}_d {key} {key}_l" if key + "_l" in C else key, bevel=0)
    leg = leg or key + "_d"
    boxes(p, [(legw, h - .05, legw, e * (w / 2 - .08), 0, q * (d / 2 - .08), 0) for e in (-1, 1) for q in (-1, 1)] + [(w - .2, .08, .03, 0, h - .13, -(d / 2 - .09), 0), (.03, .08, d - .2, -(w / 2 - .09), h - .13, 0, 0)], leg)
    if cloth_:
        skin(p, [([(-w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, d / 2 - .02), (-w * .32, h + .012, d / 2 - .02)], cloth_, (0, 1, 0)),
                 ([(-w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, -d / 2 - .012), (w * .32, h - .2, -d / 2 - .012), (0, h - .26, -d / 2 - .012), (-w * .32, h - .2, -d / 2 - .012)], cloth_, (0, 0, -1))])


def lamp(p, r, at, h=.42, key="brass", shade=.15):
    """Table lamp, its shade belongs to Light_Lamp. p: where it stands, r: the root."""
    x, y, z = at
    rev(p, [(0, .08), (.03, .08), (.05, .02), (h * .6, .018)], at, key, 7)
    g = group(r, "Light_Lamp") if "lampgroup" not in r else bpy.data.objects[r["lampgroup"]]
    r["lampgroup"] = g.name
    bpy.context.view_layer.update()
    w = r.matrix_world.inverted() @ p.matrix_world @ Vector(bev.U(x, y, z))
    rev(g, [(h * .5, shade), (h, shade * .55)], (-w.x, w.z, -w.y), "glow_window", 8)
    c(p, .02, .03, (x, y + h + .01, z), key, 5)


def paperpile(p, at, n=3, w=.3, d=.22, seed=1, key="paper canvas"):
    g = random.Random(seed)
    for i in range(n):
        b(p, (w - .026 * (i % 2), .062, d - .026 * (i % 2)), (at[0], at[1] + .03 + i * .05, at[2]), key.split()[i % 2], rot_y=g.uniform(-9, 9))


# ---------------------------------------------------------------- small parts

def dk(k):
    """The darker tone of a colour."""
    return k + "_d" if k + "_d" in C else k


def meadow(p, items, held=True):
    """Blades, flower heads and leaves of a whole patch as one part: [("blade", x, z, h, w, lean, dir, key), ("head", x, y, z, R, n, seed, key)]."""
    F = []
    for it in items:
        if it[0] == "blade":
            _, x, z, h, w, lean, a, k = it
            u, v, t = math.cos(a), math.sin(a), (x + math.cos(a + 1.1) * lean, h, z + math.sin(a + 1.1) * lean)
            q = [(x - u * w, 0, z - v * w), (x + u * w, 0, z + v * w), t]
            F += [(q, k, (-v, .2, u)), (q, k, (v, -.2, -u))]
        else:
            _, x, y, z, R, n, sd, k = it
            g = random.Random(sd)
            a0, tx, tz = g.uniform(0, 6.28), g.uniform(-.24, .24), g.uniform(-.24, .24)
            for i in range(n):                                          # petals with a gap between them
                w = math.pi / n * (.85 if n < 5 else .8)
                a, tri = a0 + 2 * math.pi * i / n, [(x, y, z)]
                for e in (-1, 1):
                    q = R * g.uniform(.9, 1.15)
                    dx, dz = math.cos(a + e * w) * q, math.sin(a + e * w) * q
                    tri.append((x + dx, y + R * (.42 if (i + e) % 2 else .2) + dx * tx + dz * tz, z + dz))
                F.append((tri, k, (0, 1, 0)))
    return skin(p, F, held)


def scatter(seed, n, size=4.0, rim=.06, pull=()):
    """Even spots in a square that repeats: the distance counts across its edges, so no seam shows. pull: [(x, z, r)] gaps."""
    g, out = random.Random(seed), []
    H = size / 2 - rim
    for _ in range(n):
        best, far = None, -1
        for _ in range(14):
            x, z = g.uniform(-H, H), g.uniform(-H, H)
            if any(math.hypot(x - a, z - e) < R for a, e, R in pull):
                continue
            q = min((math.hypot(min(abs(x - a), size - abs(x - a)), min(abs(z - e), size - abs(z - e))) for a, e in out), default=9)
            if q > far:
                best, far = (x, z), q
        if best:
            out.append(best)
    return out


def flowers(p, spots, seed, y=0.0, key="poppy", leaf_="grass_d", R=(.09, .13), h=(.26, .46), blades=2):
    """A few poppies that grow next to something, with grass."""
    g, I = random.Random(seed), []
    for x, z in spots:
        hh = g.uniform(*h)
        lx, a = g.uniform(-.03, .03), g.uniform(0, 6.28)
        I.append(("blade", x, z, hh, .022, lx, a, leaf_))
        I.append(("head", x + math.cos(a + 1.1) * lx, hh - .015, z + math.sin(a + 1.1) * lx, g.uniform(*R), 5, g.randrange(9999), key.split()[g.randrange(len(key.split()))]))
        for _ in range(blades):
            I.append(("blade", x + g.uniform(-.12, .12), z + g.uniform(-.12, .12), g.uniform(.14, .3), .03, g.uniform(-.12, .12), g.uniform(0, 6.28), leaf_))
    o = meadow(put(p, 0, 0, 0, y) if y else p, I)
    return o


def turf(p, spots, seed, key="grass grass_d", h=(.12, .3), w=.035, y=0.0, n=3):
    """Tufts of grass."""
    g, k, I = random.Random(seed), key.split(), []
    for x, z in spots:
        for i in range(n):
            I.append(("blade", x + g.uniform(-.05, .05), z + g.uniform(-.05, .05), g.uniform(*h), w, g.uniform(-.13, .13), g.uniform(0, 6.28), g.choice(k)))
    return meadow(put(p, 0, 0, 0, y) if y else p, I)


def bag(p, x, y, z, yaw=0.0, L=.62, W=.36, H=.24, key="canvas", rot=None):
    """Sandbag, a pillow with cut corners."""
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    lo, mid, hi = foot(L * .42, W * .36, .07), foot(L * .5, W * .5, .1), foot(L * .4, W * .33, .07)
    v = [(a, 0, e) for a, e in lo] + [(a, H * .5, e) for a, e in mid] + [(a, H, e) for a, e in hi]
    n = len(lo)
    f = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in (0, 1) for i in range(n)] + [list(range(n)), list(range(2 * n, 3 * n))]
    return mesh(q, v, f, key)


def stripes(p, at, n, w, h, k, key, t=.013, up=(0, 1, 0), lean=.5):
    """Slanted stripes on a face, cut off at its ends. key: one colour, the ground colour is the part below."""
    P, st = [], w / k
    for i in range(k):
        x = -w / 2 + st * (i + .25)
        sh = min(h * lean, st * .5)
        P.append([(x - sh / 2 + 0, -h / 2), (x + st * .5 - sh / 2, -h / 2), (min(w / 2, x + st * .5 + sh / 2), h / 2), (x + sh / 2, h / 2)])
    return art(p, at, n, P, key, t, up)


def cup(p, at, key="white", rad=.05, h=.09, rim="blue_d", handle=True):
    """Enamel mug with a dark rim."""
    rev(p, [(0, rad), (h * .85, rad), (h, rad * 1.04)], at, f"{key} {rim}", 7, tone=lambda k, i: 1 if k else 0)
    if handle:
        bx(p, (.05, .05, .014), (at[0] + rad + .012, at[1] + h * .5, at[2]), key)


def kettle(p, at, key="mint", R=.13, lid="iron"):
    x, y, z = at
    rev(p, [(0, R), (R * .9, R * .95), (R * 1.35, R * .5), (R * 1.5, R * .15), (R * 1.7, R * .12)], at, f"{key} {lid}", 8, tone=lambda k, i: 1 if k > 2 else 0)
    s(p, (x + R * .8, y + R * .6, z), (x + R * 1.7, y + R * 1.3, z), R * .28, key)
    tube(p, [(x - R * .7, y + R * 1.1, z), (x - R * .4, y + R * 2.1, z), (x + R * .4, y + R * 2.1, z), (x + R * .7, y + R * 1.1, z)], .014, lid, 3)


def cooking(p, at, R=.18, h=.24, key="petrol", lid=True, inner="soil"):
    """Enamel pot with two handles."""
    x, y, z = at
    rev(p, [(0, R * .94), (h, R), (h + .015, R * 1.06)], at, f"{key} iron", 10, tone=lambda k, i: 1 if k else 0)
    for e in (-1, 1):
        bx(p, (.08, .025, .1), (x + e * (R + .015), y + h * .75, z), "iron")
    if lid:
        rev(p, [(h + .005, R * .98), (h + .07, R * .4), (h + .075, .03), (h + .12, .03)], at, f"{key} iron", 10, tone=lambda k, i: 1 if k > 1 else 0)
    else:
        c(p, R * .9, .02, (x, y + h + .012, z), inner, 10)


def lockers(p, n, w=.46, h=1.9, d=.5, key="petrol", open_=None, plates=True):
    """Row of steel lockers on short feet. open_: number of the one whose door stands open."""
    W = n * w
    bx(p, (W - .06, .1, d - .08), (0, .05, .01), "iron")
    b(p, (W, h - .08, d), (0, .08 + (h - .08) / 2, 0), f"{dk(key)} {key} {light(key)}", bevel=.02)
    X = [-W / 2 + w * (i + .5) for i in range(n)]
    art(p, (0, 0, -d / 2), FRONT, [rc(x, .08 + (h - .08) / 2, w - .05, h - .16) for i, x in enumerate(X) if i != open_], light(key) if light(key) != key else "steel_l", .012)
    art(p, (0, 0, -d / 2), FRONT, [rc(x, y, w * .5, .025) for i, x in enumerate(X) if i != open_ for y in (h - .2, h - .26, h - .32, .24, .3)], key + "_d", .023)
    boxes(p, [(.03, .12, .05, x + w * .32, h * .5, -d / 2 - .02, 0) for i, x in enumerate(X) if i != open_], "steel_l")
    if plates:
        art(p, (0, 0, -d / 2), FRONT, [rc(x, h - .46, .17, .08) for i, x in enumerate(X) if i != open_], "white", .023)
    if open_ is not None:
        x = X[open_]
        art(p, (0, 0, -d / 2), FRONT, [rc(x, .08 + (h - .08) / 2, w - .05, h - .16)], "black", .012)
        q = put(p, x - w / 2 + .03, -d / 2 - .01, -72)
        b(q, (w - .06, h - .18, .025), (w / 2 - .03, .08 + (h - .08) / 2, 0), key, bevel=0)
    return X


def bunk(p, w=.9, L=2.0, levels=(.42, 1.32), key="petrol", blankets=("olive", "olive"), made=(True, True), rail=True):
    """Steel bunk bed along z, head at +z, flat bars and tubes."""
    top = levels[-1] + .42
    boxes(p, [(.055, top, .055, e * (w / 2 - .03), 0, q * (L / 2 - .03), 0) for e in (-1, 1) for q in (-1, 1)]
          + [(w - .08, .045, .035, 0, y + v, q * (L / 2 - .03), 0) for y in levels for q in (-1, 1) for v in (.22, .36)], key)
    for i, y in enumerate(levels):
        b(p, (w - .02, .07, L - .04), (0, y - .1, 0), f"{dk(key)} {key} {key}", bevel=0)
        b(p, (w - .1, .13, L - .12), (0, y, 0), "canvas_d white white", bevel=0)
        k = blankets[i]
        if k:
            if made[i]:
                b(p, (w - .06, .07, L * .62), (0, y + .06, -L * .16), f"{dk(k)} {k} {k}", bevel=0)
                b(p, (w - .07, .035, .16), (0, y + .098, L * .1), "white", bevel=0)
            else:
                b(p, (w - .12, .1, L * .4), (.05, y + .09, -L * .25), f"{dk(k)} {k} {k}", bevel=.03, rot_y=14)
                b(p, (.42, .13, .4), (-.12, y + .11, L * .02), f"{dk(k)} {k} {k}", bevel=.04, rot_y=-24)
        b(p, (w * .62, .1, .3), (0, y + .1, L / 2 - .25), "canvas white white", bevel=0, rot=(-9, 0, 0))


def steeltable(p, w, d, h=.76, top="mint", leg="steel_d", edge="steel_l", shelf_=False):
    """Table with tubular legs and a linoleum top in a metal edge."""
    b(p, (w, .05, d), (0, h - .035, 0), f"{leg} {edge} {edge}", bevel=0)
    flat(p, [(rect(-w / 2 + .03, w / 2 - .03, -d / 2 + .03, d / 2 - .03), top)], h + .003)
    boxes(p, [(.045, h - .05, .045, e * (w / 2 - .06), 0, q * (d / 2 - .06), 0) for e in (-1, 1) for q in (-1, 1)]
          + [(w - .16, .035, .03, 0, h * .3, d / 2 - .06, 0)] + ([(w - .1, .03, d - .12, 0, h * .32, 0, 0)] if shelf_ else []), leg)


def steelstool(p, x, z, h=.46, R=.17, key="hazard", leg="steel_d", y=0.0):
    q = put(p, x, z, 0, y)
    c(q, R, .045, (0, h - .022, 0), key, 9)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        s(q, (math.cos(a) * R * .5, h - .03, math.sin(a) * R * .5), (math.cos(a) * R, 0, math.sin(a) * R), .035, leg)
    return q


def steelchair(p, x, z, yaw=0.0, seat="petrol", leg="steel", y=0.0, rot=None):
    """Tube chair for somebody who looks to -z."""
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    b(q, (.43, .045, .41), (0, .45, 0), seat, bevel=0)
    b(q, (.42, .24, .035), (0, .78, .2), seat, bevel=0, rot=(6, 0, 0))
    boxes(q, [(.032, .44, .032, e * .19, 0, -.18, 0) for e in (-1, 1)] + [(.032, .88, .032, e * .19, 0, .19, 0) for e in (-1, 1)], leg)
    return q


def lino(r, x0, x1, z0, z1, a="mint", e="canvas", n=(4, 2), rim="petrol_d", y=.031):
    """A runner of linoleum tiles on the floor."""
    flat(r, [(rect(x0, x1, z0, z1), rim)], y)
    P, G = [], .05
    w, d = (x1 - x0 - 2 * G) / n[0], (z1 - z0 - 2 * G) / n[1]
    for i in range(n[0]):
        for j in range(n[1]):
            P.append((rect(x0 + G + w * i, x0 + G + w * (i + 1), z0 + G + d * j, z0 + G + d * (j + 1)), (a, e)[(i + j) % 2]))
    flat(r, P, y + .0105)


def boots(p, x, z, yaw=0.0, key="black", y=0.0, h=.26):
    q = put(p, x, z, yaw, y)
    boxes(q, [(.1, h, .12, e * .075, 0, .06, 0) for e in (-1, 1)] + [(.1, .09, .16, e * .075, 0, -.07, 0) for e in (-1, 1)], key)
    return q


def phone(p, x, y, z, yaw=0.0, key="black"):
    q = put(p, x, z, yaw, y)
    b(q, (.2, .09, .19), (0, .045, 0), key, bevel=0, taper=.75)
    boxes(q, [(.27, .045, .055, 0, .105, .03, 0), (.06, .04, .07, -.105, .078, .03, 0), (.06, .04, .07, .105, .078, .03, 0)], key)
    art(q, (0, .09, -.05), (0, 1, -.35), [dsc(0, 0, .05, 8)], "white", .012, (0, 0, 1))
    return q


def crane(p, at, yaw=0.0, k=1.0, key="white"):
    """A folded paper bird."""
    q = bev.grp("set", p, at, rot_y=yaw)
    F = []
    for tri in (((-.12, .1, .02), (0, .03, -.05), (0, .03, .06)), ((.12, .1, .02), (0, .03, -.05), (0, .03, .06)), ((0, .1, -.13), (-.02, .02, -.02), (.02, .02, -.02)), ((0, .09, .14), (-.02, .02, .02), (.02, .02, .02))):
        t = [tuple(v * k for v in w) for w in tri]
        F += [(t, key, (.1, 1, -.2)), (t, key, (-.1, -1, .2))]
    return skin(q, F)


def teddy(p, x, y, z, yaw=0.0, k=1.0, key="leather", rot=None):
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    ball(q, (0, .1 * k, 0), .11 * k, key, 6)
    ball(q, (0, .26 * k, -.01), .085 * k, key, 6)
    for e in (-1, 1):
        ball(q, (e * .065 * k, .33 * k, 0), .033 * k, key, 5)
        s(q, (e * .05 * k, .05 * k, -.05 * k), (e * .1 * k, .035 * k, -.17 * k), .065 * k, key)
        s(q, (e * .08 * k, .17 * k, 0), (e * .17 * k, .09 * k, -.05 * k), .05 * k, key)
    return q


def garment(p, at, kind, key, yaw=0.0, k=1.0, t=.03, up=False):
    """Flat piece of clothing: shirt, trousers, sock, pants. Lies on the ground, up: it hangs, front to -z."""
    S_ = dict(shirt=[(-.2, -.28), (.2, -.28), (.19, .08), (.33, -.06), (.42, .06), (.2, .28), (.07, .28), (0, .22), (-.07, .28), (-.2, .28), (-.42, .06), (-.33, -.06), (-.19, .08)],
              trousers=[(-.18, -.4), (-.05, -.4), (0, .08), (.06, -.4), (.2, -.38), (.17, .34), (-.16, .34)],
              sock=[(-.05, .16), (.05, .16), (.05, -.05), (.15, -.12), (.12, -.19), (0, -.18), (-.06, -.1)],
              pants=[(-.18, .1), (.18, .1), (.17, 0), (.05, -.1), (-.05, -.1), (-.17, 0)])[kind]
    q = bev.grp("set", p, at, rot_y=yaw)
    pts = [(x * k, y * k) for x, y in S_]
    if up:
        return prismz(q, pts, -t / 2, t / 2, key)
    return extr(q, pts, 0, t, key)


_HELPERS = {k for k, v in list(globals().items()) if callable(v) and getattr(v, "__module__", "") == __name__} | {
    "b", "bx", "c", "mesh", "rev", "tube", "hoop", "<listcomp>", "<lambda>", "prismz", "extr"}


# ================================================================ small harbor parts

def coil(p, at, R, w, key="rope rope_d", rings=2, layers=2, n=10):
    """Rope laid down in rings, one turned body."""
    prof = [(0, R + .5 * w), (.7 * w, R + w), (1.4 * w, R + .5 * w)]
    if layers > 1:
        prof += [(2.1 * w, R + .85 * w), (2.8 * w, R + .1 * w)]
    top = prof[-1][0]
    for i in range(rings):
        prof += [(top - .6 * w, R - (.75 + 1.6 * i) * w), (top, R - (1.5 + 1.6 * i) * w)]
    prof += [(0, prof[-1][1] - .4 * w)]
    return rev(p, prof, at, key, n, tone=lambda k, i: (k // 2 + (i % 5 == 0)) % 2)


def gull(p, at, yaw=0.0, k=1.0, look=0.0):
    """Sits, looks to -z."""
    q = bev.grp("set", p, at, rot_y=yaw)
    S_ = lambda *v: tuple(a * k for a in v)
    rev(q, [(-.2 * k, .02 * k), (-.08 * k, .085 * k), (.08 * k, .09 * k), (.17 * k, .035 * k)], S_(0, .19, .02), "white steel_l iron", 6,
        tone=lambda j, i: 2 if j == 0 else (1 if i in (3, 4, 5) else 0), rot=(-98, 0, 0))
    for e in (-1, 1):                                                                # folded wings
        skin(q, [([S_(e * .09, .235, -.09), S_(e * .098, .14, -.02), S_(e * .035, .15, .3), S_(e * .055, .265, .04)], "steel", (e, .5, 0))])
    h = bev.grp("set", q, S_(0, .33, -.13), rot_y=look)
    ball(h, (0, 0, 0), .062 * k, "white", 6)
    s(h, S_(0, -.03, .02), S_(0, -.12, .06), .075 * k, "white")
    cone(h, S_(0, -.005, -.04), .022 * k, .1 * k, "hazard", 3, rot=(-96, 0, 0))
    art(h, (0, .012 * k, 0), (-1, 0, -.35), [dsc(0, 0, .011 * k, 5)], "black", .062 * k)
    art(h, (0, .012 * k, 0), (1, 0, -.35), [dsc(0, 0, .011 * k, 5)], "black", .062 * k)
    boxes(q, [(.014 * k, .13 * k, .014 * k, e * .03 * k, 0, .02 * k, 0) for e in (-1, 1)] + [(.045 * k, .012 * k, .06 * k, e * .03 * k, 0, 0, 0) for e in (-1, 1)], "hazard")
    return q


def droppings(p, spots, y, seed=1, rad=.05):
    g = random.Random(seed)
    for i, (x, z) in enumerate(spots):
        splat(p, x, z, rad * g.uniform(.7, 1.3), "white", y, seed + i, 6)


def torus(p, at, R, w, key, n=12, sides=6, rot=None, tone=None):
    """Thick ring around y. tone(i) -> colour index of segment i."""
    v, f, t = [], [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        for j in range(sides):
            q = 2 * math.pi * (j + .5) / sides
            v.append((math.cos(a) * (R + math.cos(q) * w), math.sin(q) * w, math.sin(a) * (R + math.cos(q) * w)))
    for i in range(n):
        for j in range(sides):
            f.append([i * sides + j, i * sides + (j + 1) % sides, (i + 1) % n * sides + (j + 1) % sides, (i + 1) % n * sides + j])
            t.append(tone(i) if tone else 0)
    return mesh(p, v, f, key, t, at, rot)


def sphere(p, at, R, key, n=8):
    return rev(p, [(-R, 0), (-R * .8, R * .6), (-R * .3, R * .95), (R * .3, R * .95), (R * .8, R * .6), (R, 0)], at, key, n)


def tyre(p, at, R=.36, w=.13, rot=None):
    return torus(p, at, R - w, w, "rubber iron", 12, 6, rot, tone=lambda i: 1 if i % 3 == 0 else 0)


def lifering(p, at, R=.36, rot=None, key="buoy buoy_w"):
    q = bev.grp("set", p, at, rot=rot)
    torus(q, (0, 0, 0), R * .74, R * .26, key, 12, 6, tone=lambda i: 1 if i % 3 == 0 else 0)
    hoop(q, R * 1.04, .012, (0, 0, 0), "rope", 12, 3)["held"] = True   # grab line, a finger wide off the ring
    return q


# ================================================================ the quay: raster of 4 m, land at +z, wall face at z -0.5

COURSES = ((-.07, -.5), (-.53, -.95))       # visible courses of the wall, below them algae and water


def ashlar(r, x0, x1, z, seed=1, face=FRONT):
    """Quay wall along x, its face at z. Blocks of 1 m, every other course by half a block, so tiles of 4 m join."""
    g, F, lip = random.Random(seed), [], .03
    F.append(([(x0, .015, z + lip), (x1, .015, z + lip), (x1, -1.0, z + lip), (x0, -1.0, z + lip)], "concrete_d", FRONT))
    for j, (t, u) in enumerate(COURSES):
        x = x0 - (.5 if j else 0)
        while x < x1 - .01:
            a, e = max(x0, x + .015), min(x1, x + .985)
            a, e = (x0 if x < x0 else a), (x1 if x + 1 > x1 + .01 else e)
            k = g.choice(("concrete", "concrete", "concrete_w", "concrete"))
            F += [([(a, t, z), (e, t, z), (e, u, z), (a, u, z)], k, FRONT), ([(a, t, z), (e, t, z), (e, t, z + lip), (a, t, z + lip)], "concrete_l", UP)]
            for q, sg in ((a, -1), (e, 1)):
                if x0 < q < x1:
                    F.append(([(q, t, z), (q, u, z), (q, u, z + lip), (q, t, z + lip)], "concrete_d", (sg, 0, 0)))
            x += 1
    n = max(2, round((x1 - x0) * 2))                                                 # algae with a ragged upper edge
    X = [x0 + (x1 - x0) * i / n for i in range(n + 1)]
    H = [-.9] + [-.9 + g.uniform(-.09, .1) for _ in range(n - 1)] + [-.9]
    zz = z - .025
    for i in range(n):
        F += [([(X[i], H[i], zz), (X[i + 1], H[i + 1], zz), (X[i + 1], -1.12, zz), (X[i], -1.12, zz)], "algae", FRONT),
              ([(X[i], H[i], zz), (X[i + 1], H[i + 1], zz), (X[i + 1], H[i + 1], z + lip), (X[i], H[i], z + lip)], "algae", UP)]
    F.append(([(x0, -1.12, zz), (x1, -1.12, zz), (x1, -1.8, zz), (x0, -1.8, zz)], "algae_d", FRONT))
    return skin(r, F)


def coping(r, x0, x1, z0=-.56, z1=.5, step=2.0, key="concrete concrete_l"):
    """Granite slabs, top at 0.06. The joints of 4 m tiles meet at the seam."""
    n = round((x1 - x0) / step)
    F, y, ch = [], .06, .05
    for i in range(n):
        a, e = x0 + step * i + .012, x0 + step * (i + 1) - .012
        F += [([(a, y, z0 + ch), (e, y, z0 + ch), (e, y, z1), (a, y, z1)], key.split()[i % 2], UP),
              ([(a, y - ch, z0), (e, y - ch, z0), (e, y, z0 + ch), (a, y, z0 + ch)], "concrete_l", (0, 1, -1)),
              ([(a, y - ch, z0), (e, y - ch, z0), (e, -.08, z0), (a, -.08, z0)], "concrete", FRONT),
              ([(a, y, z1), (e, y, z1), (e, -.05, z1), (a, -.05, z1)], "concrete", (0, 0, 1))]
        for q, sg in ((a, -1), (e, 1)):
            F.append(([(q, y, z1), (q, y, z0 + ch), (q, y - ch, z0), (q, -.08, z0), (q, -.05, z1)], "concrete_d", (sg, 0, 0)))
    skin(r, F)
    flat(r, [(rect(x0, x1, z0 + .04, z1), "asphalt")], .02)


@model("Quay_Edge_4", (4, 0.07, 1.3), 440, middle=False, centre=False, deep=True)
def quay_edge(r):
    """Granite coping, a wall of blocks with algae, timber fenders and a tyre. No kerb: whoever is pushed goes over."""
    ashlar(r, -2, 2, -.5, 4)
    coping(r, -2, 2)
    P = []                                                                          # the yellow line, worn off in places
    for a, e in ((-2, -.93), (-.72, .4), (.55, 1.32), (1.4, 2)):
        P.append((rect(a, e, -.44, -.31), "hazard"))
    flat(r, P, .073)
    boxes(r, [(4, .16, .1, 0, -.42, -.61, 0)], "wood")                                # rubbing strake
    boxes(r, [(.24, 1.5, .13, x, -1.62, -.7, 0) for x in (-1.25, 1.25)], "wood_d")     # fender piles
    boxes(r, [(.26, .04, .15, x, -.13, -.7, 0) for x in (-1.25, 1.25)] + [(.07, .07, .05, x, y, -.78, 0) for x in (-1.25, 1.25) for y in (-.38, -.75)], "rust")
    tyre(r, (.1, -.66, -.66), .34, .12, (90, 0, 0))
    for e in (-1, 1):
        s(r, (.1 + e * .12, -.4, -.7), (.1 + e * .3, -.02, -.57), .03, "iron")
    decal(r, [(-.5, -.1, -.5), (-.28, -.1, -.5), (-.33, -.5, -.5), (-.4, -.78, -.5), (-.45, -.45, -.5)], .012, "rust", FRONT)
    NOTES["Quay_Edge_4"] = "Along x, joins itself every 4 m. Water at -z: wall face z -0.5, fenders to -0.77. Coping z -0.56..0.5, top 0.06, the ground of the land may run on below it. No collision."


@model("Quay_Corner", (1.11, 0.06, 1.11), 200, middle=False, centre=False, deep=True)
def quay_corner(r):
    """The corner stone with its steel shoe: the coping turns around it, outside corners and inside ones."""
    c1, a, e, ch, y = .3, -.56, .5, .05, .06
    top = [(a + c1, a), (e, a), (e, e), (a, e), (a, a + c1)]
    inn = [(a + c1 + .02, a + ch), (e, a + ch), (e, e), (a + ch, e), (a + ch, a + c1 + .02)]
    F = [([(x, y, z) for x, z in inn], "concrete_l", UP)]
    for (x0, z0), (x1, z1), (u0, w0), (u1, w1), look in ((top[0], top[1], inn[0], inn[1], (0, 0, -1)), (top[4], top[3], inn[4], inn[3], (-1, 0, 0)), (top[4], top[0], inn[4], inn[0], (-1, 0, -1))):
        F += [([(x0, y - ch, z0), (x1, y - ch, z1), (u1, y, w1), (u0, y, w0)], "concrete_l", (look[0], 1, look[2])),
              ([(x0, y - ch, z0), (x1, y - ch, z1), (x1, -.08, z1), (x0, -.08, z0)], "concrete", look)]
    skin(r, F)
    q = .06                                                                          # the wall, set back below the stone
    P = [(e, a + q), (a + c1 + .03, a + q), (a + q, a + c1 + .03), (a + q, e)]
    W = []
    for (x0, z0), (x1, z1), look in ((P[1], P[0], (0, 0, -1)), (P[2], P[1], (-1, 0, -1)), (P[2], P[3], (-1, 0, 0))):
        for t, u, k in ((-.02, -.5, "concrete"), (-.5, -.53, "concrete_d"), (-.53, -.9, "concrete_w"), (-.9, -1.12, "algae"), (-1.12, -1.8, "algae_d")):
            W.append(([(x0, t, z0), (x1, t, z1), (x1, u, z1), (x0, u, z0)], k, look))
    skin(r, W)
    n = Vector((-1, 0, -1)).normalized()                                             # steel shoe with hazard paint
    mid = (a + c1 / 2, 0, a + c1 / 2)
    R = Vector((1, 0, -1)).normalized()
    def plate_(t, w, y0, y1, key):
        o = Vector(mid) + n * t
        skin(r, [([tuple(o + R * (sg * w) + Vector((0, yy, 0))) for sg, yy in ((-1, y0), (1, y0), (1, y1), (-1, y1))], key, tuple(n))])
    b(r, (.46, .7, .05), (mid[0] - .005, -.42, mid[2] - .005), "hazard_d hazard hazard", bevel=0, rot_y=45)
    for i in range(3):
        o = Vector(mid) + n * .055 + Vector((0, -.22 - i * .22, 0))
        skin(r, [([tuple(o + R * (sg * .23) + Vector((0, h, 0))) for sg, h in ((-1, -.1), (1, .04), (1, .13), (-1, -.01))], "black", tuple(n))])
    NOTES["Quay_Corner"] = "1 m: x and z -0.56..0.5, wall faces x -0.5 and z -0.5, water at -x and -z. For an inside corner turn it so that the two faces lie in the ground. No collision."


@model("Quay_Steps", (4.02, 0.82, 3.1), 700, middle=False, centre=False, deep=True)
def quay_steps(r):
    """Stairs down to the boats, the lowest steps belong to the algae."""
    coping(r, -2, 2)
    n, d, X = 6, .34, 1.62
    Y_ = [-.17 - .205 * i for i in range(n)]
    F, G = [], []
    for i, y in enumerate(Y_):
        z0, z1 = -.5 - d * i, -.5 - d * (i + 1)
        up = .06 if i == 0 else Y_[i - 1]
        k = ("concrete_l", "concrete_l", "concrete", "concrete_w", "algae", "algae_d")[i]
        F += [([(-X, y, z0), (X, y, z0), (X, y, z1), (-X, y, z1)], k, UP), ([(-X, up if i else -.02, z0), (X, up if i else -.02, z0), (X, y, z0), (-X, y, z0)], ("concrete", "concrete", "concrete_w", "concrete_d", "algae_d", "algae_d")[i], FRONT)]
        if i < 4:
            G.append(([(-X + .06, y, z1 + .03), (X - .06, y, z1 + .03), (X - .06, y, z1 + .1), (-X + .06, y, z1 + .1)], "hazard", UP))
    z2 = -.5 - d * n
    F.append(([(-X, Y_[-1], z2), (X, Y_[-1], z2), (X, -1.8, z2), (-X, -1.8, z2)], "algae_d", FRONT))
    skin(r, F)
    skin(put(r, 0, 0, 0, .012), G)
    for e in (-1, 1):                                                                # cheeks: stone above, algae below
        for y0, y1, y2, y3, k in ((-.95, -.02, -.6, -.95, "concrete_w concrete_l concrete"), (-1.8, -.95, -.95, -1.8, "algae_d algae algae")):
            prism(r, [(-.45, y0), (-.45, y1), (-.9, y1), (z2 - .05, y2), (z2 - .05, y3)], .19, (e * 1.81, 0, 0), k)
        q = lambda z: -.02 if z > -.9 else -.02 - (-.9 - z) * .58 / (-.9 - z2 + .05)
        pts = [(e * 1.81, q(z) + h, z) for z, h in ((-.7, -.1), (-.7, .78), (-1.0, .84), (-2.3, .82), (-2.42, .7), (-2.42, -.1))]
        tube(r, pts, .032, "teal", 5)
        s(r, (e * 1.81, q(-1.6) - .05, -1.6), (e * 1.81, q(-1.6) + .84, -1.6), .05, "teal_d")
    hoop(r, .11, .02, (1.5, -.5, z2 - .02), "iron", 8, 4, "z")
    droppings(r, [(-1.1, -.7), (.6, -1.03), (-.4, .1)], .075, 4)
    b(r, (.62, .24, .03), (-1.7, .56, -.72), "wood_d wood_l wood_l", bevel=0)
    text(r, "SLIPPERY", (-1.7, .61, -.735), FRONT, .045, "red", .24, .012)
    text(r, "ASK GREG", (-1.7, .51, -.735), FRONT, .036, "iron", .24, .012)
    NOTES["Quay_Steps"] = "Takes the place of one Quay_Edge_4 and reaches 2.6 m into the water (to z -2.6), lowest step -1.2. No collision."


@model("Quay_Ladder", (0.6, 0.39, 0.55), 300, middle=False, centre=False, deep=True)
def quay_ladder(r):
    """Rescue ladder on the wall."""
    for e in (-1, 1):
        tube(r, [(e * .22, -1.75, -.72), (e * .22, .2, -.72), (e * .22, .36, -.6), (e * .22, .36, -.36), (e * .22, .02, -.28)], .028, "hazard", 5)["held"] = True
        for y in (-.35, -.95):
            s(r, (e * .22, y, -.72), (e * .22, y, -.49), .05, "steel_d")
    boxes(r, [(.42, .035, .06, 0, -1.62 + i * .28, -.72, 0 if i > 2 else 1) for i in range(7)], "steel_l algae")
    boxes(r, [(.16, .03, .16, e * .22, .06, -.28, 0) for e in (-1, 1)], "rust")
    NOTES["Quay_Ladder"] = "Same origin as Quay_Edge_4: hangs on the wall face z -0.5, handles 0.4 m above the coping. Between the fenders at x -0.6. No collision."


@model("Quay_Bollard", (0.97, 0.74, 0.99), 580, middle=False, centre=False)
def bollard(r):
    """Cast iron, polished by a hundred years of rope."""
    b(r, (.84, .07, .84), (0, .035, 0), "concrete_d concrete_w concrete", bevel=0)
    rev(r, [(.06, .3), (.12, .27), (.2, .2), (.42, .17), (.52, .2), (.58, .29), (.66, .29), (.73, .2), (.74, 0)], (0, 0, 0), "hull_k iron steel_d", 12, tone=lambda k, i: 2 if k in (5, 6) else (1 if i % 2 else 0))
    for i in range(4):
        a = math.pi / 2 * (i + .5)
        c(r, .035, .06, polar(.36, a, .09), "rust", 6)
    rev(r, [(.28, .186), (.36, .18)], (0, 0, 0), "hazard", 12)
    for i in range(2):
        hoop(r, .22 - i * .005, .035, (0, .24 + i * .065 + .15 * i, 0), ("rope", "rope_d")[i], 10, 4)
    tube(r, [(.2, .4, .08), (.32, .3, -.1), (.42, .07, -.2), (.52, .035, -.34), (.4, .035, -.5), (.1, .035, -.54)], .034, "rope", 5)
    droppings(r, [(.03, .04), (-.1, -.07)], .745, 3, .045)
    col(r, "Body", (.6, .74, .6), (0, .37, 0))


@model("Quay_Lamp", (1.52, 5.55, 0.74), 940)
def quay_lamp(r):
    """Swan neck and enamel shade. The ring is for swimmers, the note is for everybody else."""
    L_ = group(r, "Light_Lamp")
    b(r, (.56, .3, .56), (0, .15, 0), "concrete_d concrete concrete_l", bevel=.04)
    rev(r, [(.28, .15), (.5, .13), (.6, .08), (2.4, .07), (2.5, .1), (2.58, .1), (2.66, .06), (4.5, .05)], (0, 0, 0), "teal_d teal hazard", 8, tone=lambda k, i: 2 if k in (4,) else i % 2)
    tube(r, [(0, 4.45, 0), (0, 4.85, 0), (-.12, 5.08, 0), (-.4, 5.17, 0), (-.68, 5.08, 0), (-.78, 4.86, 0)], .038, "teal_d", 6)
    rev(r, [(.2, .05), (.12, .1), (.02, .36), (-.02, .37), (.0, .33)], (-.78, 4.68, 0), "teal teal_d white", 12, tone=lambda k, i: 2 if k == 3 else (0 if k == 1 else 1))
    c(r, .335, .02, (-.78, 4.69, 0), "white", 12)
    rev(L_, [(-.13, 0), (-.1, .09), (.0, .12)], (-.78, 4.68, 0), "glow_window", 8)
    b(r, (.09, .1, .2), (0, 1.62, -.13), "steel_d", bevel=0)
    lifering(r, (0, 1.3, -.2), .34, (90, 0, 0))
    b(r, (.52, .3, .03), (0, 2.05, -.075), "white", bevel=0)
    text(r, "NO DIVING", (0, 2.12, -.09), FRONT, .035, "red", .24, .012)
    text(r, "NO FISH LEFT", (0, 2.0, -.09), FRONT, .026, "blue", .24, .012)
    gull(r, (-.36, 5.2, 0), 60, .9)
    col(r, "Post", (.5, 4.5, .5), (0, 2.25, 0))


@model("Quay_Rail_4", (4, 1.1, 0.28), 420, middle=False, centre=False)
def quay_rail(r):
    """Iron railing with a chain, for places where nobody is meant to fall."""
    for x in (-1, 1):
        rev(r, [(0, .14), (.05, .14), (.08, .055), (.98, .045), (1.0, .075), (1.08, .06), (1.1, 0)], (x, 0, 0), "teal_d teal", 8, tone=lambda k, i: i % 2)
        boxes(r, [(.04, .05, .04, x + a, .03, z, 0) for a, z in ((-.09, -.09), (.09, .09))], "rust")
    for y, w, k in ((.92, .06, "teal"), (.5, .045, "teal_d")):
        s(r, (-2, y, 0), (2, y, 0), w, k)["held"] = True
    boxes(r, [(.03, .4, .02, x, .51, 0, 0) for x in (-1.75, -1.5, -1.25, -.75, -.5, -.25, 0, .25, .5, .75, 1.25, 1.5, 1.75)], "teal")
    b(r, (.5, .3, .025), (0, .7, -.02), "white", bevel=0)
    art(r, (0, .7, -.0325), FRONT, [rc(0, .125, .46, .02), rc(0, -.125, .46, .02)] , "red", .012)
    art(r, (.0, .72, -.0325), FRONT, [dsc(-.12, .04, .035, 7), bar(-.12, -.0, -.04, -.05, .04), bar(-.04, -.05, .02, -.01, .03), bar(-.1, -.02, -.02, .03, .025)], "iron", .012)
    art(r, (.0, .7, -.0325), FRONT, [bar(-.2 + i * .1, -.075 + (i % 2) * .03, -.1 + i * .1, -.045 - (i % 2) * .03, .02) for i in range(4)], "blue", .022)
    col(r, "Body", (4, 1.1, .12), (0, .55, 0))
    NOTES["Quay_Rail_4"] = "Along x, joins itself every 4 m (posts at x -1 and 1). Only where nobody shall go over the edge."


# ================================================================ docks: 2 m wide, raster of 4 m (corner 2 x 2)

def planks(r, x0, x1, W, seed, pitch=.25, along="x"):
    """Boards across the dock, tops at 0.02 (none higher), ends uneven. Seen from above and from the sides."""
    g, F = random.Random(seed), []
    n = round((x1 - x0) / pitch)
    keys = ("wood", "wood_l", "deck", "wood", "wood_l", "bleach")
    for i in range(n):
        a, e = x0 + pitch * i + .011, x0 + pitch * (i + 1) - .011
        q0, q1 = W / 2 - g.uniform(0, .035), W / 2 - g.uniform(0, .035)
        k, y, t = keys[g.randrange(6)], .02, .07
        P = lambda x, y, z: (x, y, z) if along == "x" else (z, y, x)
        F += [([P(a, y, -q0), P(e, y, -q0), P(e, y, q1), P(a, y, q1)], k, UP)]
        for z, sg in ((-q0, -1), (q1, 1)):
            F.append(([P(a, y, z), P(e, y, z), P(e, y - t, z), P(a, y - t, z)], "wood_d", P(0, 0, sg)))
        for x, sg in ((a, -1), (e, 1)):
            F.append(([P(x, y, -q0), P(x, y, q1), P(x, y - .05, q1), P(x, y - .05, -q0)], "wood_d", P(sg, 0, 0)))
    return skin(r, F)


def pile(r, x, z, top=-.12, R=.12, low=-1.8, n=7):
    """Pile with a dark band of algae at the water line."""
    rev(r, [(low, R * 1.05), (-1.15, R * 1.05), (-.92, R * 1.02), (top, R)], (x, 0, z), "algae_d algae trunk", n, tone=lambda k, i: k)


@model("Dock_Plank_4", (4, 0.03, 2), 480, middle=False, centre=False, deep=True)
def dock_plank(r):
    """Four metres of dock on four piles."""
    f = group(r, "Floor")
    planks(f, -2, 2, 2.0, 5)
    for z in (-.78, .78):
        s(r, (-2, -.13, z), (2, -.13, z), .1, "wood_d", .13)["held"] = True
    for x in (-1, 1):
        s(r, (x, -.27, -.98), (x, -.27, .98), .13, "deck_d", .15)
        for z in (-.78, .78):
            pile(r, x, z, -.3)
    for z in (-.78, .78):                                                            # braces against the current
        s(r, (-1, -.95, z), (1, -.4, z), .07, "wood_d")
    flat(f, [([(.31 + a, -.35 + e) for a, e in ((0, 0), (.17, .02), (.17, .55), (0, .5))], "teal")], .0325)
    col(r, "Floor", (4, .12, 2), (0, -.04, 0))
    NOTES["Dock_Plank_4"] = "Along x, 2 m wide, top 0.02. Joins itself every 4 m and side by side every 2 m. Floor is the deck, piles at x -1 and 1 down to -1.8. COL_Floor carries whoever walks."


@model("Dock_Corner", (1.99, 0.03, 1.99), 480, middle=False, centre=False, deep=True)
def dock_corner(r):
    """Two by two metres: corner, crossing, branch or end of a dock."""
    f, H, B = group(r, "Floor"), .995, []
    keys, g = ("wood_l", "wood", "deck", "wood_l", "wood"), random.Random(8)
    pit = .28                                                                       # boards laid diagonally, in a frame
    I = H - .15
    n = 9
    for i in range(-n, n):
        lo, hi = pit * i + .014, pit * (i + 1) - .014                                  # strip lo < x + z < hi, cut to the square
        P = [(-I, -I), (I, -I), (I, I), (-I, I)]
        for sg, lim in ((1, lo), (-1, -hi)):
            out = []
            for j in range(len(P)):
                (xa, za), (xb, zb) = P[j - 1], P[j]
                da, db = sg * (xa + za) - lim, sg * (xb + zb) - lim
                if (da < 0) != (db < 0):
                    t = da / (da - db)
                    out.append((xa + (xb - xa) * t, za + (zb - za) * t))
                if db >= 0:
                    out.append((xb, zb))
            P = out
            if len(P) < 3:
                break
        if len(P) >= 3:
            B.append((P, g.choice(keys)))
    flat(f, B, .012)
    flat(f, [(rect(-I, I, -I, I), "wood_d")], -.012)
    boxes(f, [(2 * H, .08, .14, 0, -.06, e * (H - .07), 0) for e in (-1, 1)] + [(.14, .08, 2 * H - .29, e * (H - .07), -.06, 0, 0) for e in (-1, 1)], "deck")
    for z in (-.78, .78):
        s(r, (-.98, -.13, z), (.98, -.13, z), .1, "wood_d", .13)["held"] = True
        for x in (-.78, .78):
            pile(r, x, z, -.18, .13)
    for i in range(4):                                                               # iron angles on the corners
        x, z = ((-1, -1), (1, -1), (1, 1), (-1, 1))[i]
        flat(f, [([(x * .97, z * .97), (x * .7, z * .97), (x * .7, z * .9), (x * .9, z * .9), (x * .9, z * .7), (x * .97, z * .7)], "rust")], .0325)
    col(r, "Floor", (2, .12, 2), (0, -.04, 0))
    NOTES["Dock_Corner"] = "2 x 2 m, top 0.02, joins Dock_Plank_4 on all four sides."


@model("Dock_Post", (0.46, 1.46, 0.59), 540, middle=False, centre=False, deep=True)
def dock_post(r):
    """Mooring post with a tenant."""
    rev(r, [(-1.8, .17), (-1.15, .17), (-.9, .165), (.92, .15), (1.0, .11)], (0, 0, 0), "algae_d algae trunk white", 8, tone=lambda k, i: (0, 1, 2 if i % 3 else 2, 3)[k])
    c(r, .115, .02, (0, 1.0, 0), "white", 8)
    rev(r, [(.7, .166), (.84, .162)], (0, 0, 0), "buoy", 8)
    for i in range(3):
        hoop(r, .185, .03, (0, .3 + i * .062, 0), ("rope", "rope_d")[i % 2], 9, 4)
    tube(r, [(.17, .36, -.06), (.25, .1, -.12), (.24, -.3, -.12), (.2, -.75, -.1)], .025, "rope", 4)
    gull(r, (0, 1.005, .0), 35, 1.15, -25)
    col(r, "Post", (.36, 1.1, .36), (0, .5, 0))


@model("Dock_Rail_4", (4, 1.02, 0.2), 420, middle=False, centre=False, deep=True)
def dock_rail(r):
    """Two ropes between posts. They hold children and nobody else."""
    for x in (-1, 1):
        rev(r, [(-.3, .075), (.93, .065), (1.02, .035)], (x, 0, 0), "trunk wood_l", 7, tone=lambda k, i: k)
        for y in (.86, .48):
            hoop(r, .078, .022, (x, y, 0), "rope_d", 7, 3)
    for y, dr in ((.86, .13), (.48, .1)):
        for a, e in ((-3, -1), (-1, 1), (1, 3)):
            P = [p for p in sag((a, y, 0), (e, y, 0), dr, 6) if -2.001 <= p[0] <= 2.001]
            tube(r, P, .02, "rope", 3)["held"] = True
    for x, k in ((-.45, "buoy"), (.38, "buoy_w")):                                     # net floats, hung up to dry
        yy = .86 - .13 * (1 - x * x)
        s(r, (x, yy, 0), (x, yy - .16, 0), .015, "rope_d")
        ball(r, (x, yy - .24, 0), .085, k, 6)
    col(r, "Body", (4, 1, .12), (0, .5, 0))
    NOTES["Dock_Rail_4"] = "Along x, joins itself every 4 m (posts at x -1 and 1). On a dock: z +-0.93 from its middle."


@model("Dock_Lanterns_6", (6.23, 3.05, 0.36), 1200, middle=False, centre=False, deep=True)
def dock_lanterns(r):
    """Lanterns over the dock, each from a different boat."""
    L_ = group(r, "Light_Lamps")
    for e in (-1, 1):
        rev(r, [(-.3, .09), (2.95, .07), (3.05, .03)], (e * 3, 0, 0), "trunk wood_l", 7, tone=lambda k, i: k)
        s(r, (e * 3, 2.5, 0), (e * 2.62, 2.88, 0), .05, "wood_d")
        s(r, (e * 3, 2.88, 0), (e * 2.55, 2.88, 0), .06, "wood_d")
        hoop(r, .09, .025, (e * 3, 1.2, 0), "rope", 8, 3)
    W = sag((-2.98, 2.92, 0), (2.98, 2.92, 0), .42, 14)
    tube(r, W, .016, "iron", 3)
    for i, (j, k, g_) in enumerate(((2, "coral", "glow_amber"), (4, "teal", "glow_window"), (6, "banana", "glow_window"), (8, "pink", "glow_pink"), (10, "teal", "glow_teal"), (12, "coral", "glow_amber"))):
        x, y, _ = W[j]
        s(r, (x, y, 0), (x, y - .14, 0), .014, "iron")
        if i % 2:                                                                    # paper lantern
            rev(L_, [(-.4, .07), (-.33, .15), (-.24, .18), (-.15, .15), (-.1, .07)], (x, y, 0), g_, 8)
            for q, R in ((-.41, .085), (-.095, .085)):
                c(r, R, .03, (x, y + q, 0), k, 8)
            s(r, (x, y - .42, 0), (x, y - .56, 0), .03, k)
        else:                                                                        # ship's lantern
            c(r, .1, .05, (x, y - .42, 0), "brass", 7)
            rev(L_, [(-.4, .08), (-.2, .08)], (x, y, 0), g_, 7)
            rev(r, [(-.21, .11), (-.15, .06), (-.1, .02)], (x, y, 0), k, 7)
            boxes(r, [(.02, .22, .02, x + a, y - .41, z, 0) for a, z in ((-.09, 0), (.09, 0), (0, -.09), (0, .09))], "brass")
    for e in (-1, 1):
        col(r, "Post", (.2, 3, .2), (e * 3, 1.5, 0))
    NOTES["Dock_Lanterns_6"] = "Along x, posts at x -3 and 3, the lowest lantern hangs 1.95 m above the deck."


@model("Quay_Crane", (5.4, 14.12, 12.49), 2600, middle=False, centre=False)
def quay_crane(r):
    """The old harbour crane. It has lifted nothing since the crane man hung his armchair on it."""
    H = 4.6
    for x in (-1, 1):
        for z in (-1, 1):
            b(r, (.8, .5, .8), (x * 2.3, .25, z * 2.1), "concrete_d concrete concrete_l", bevel=.05)
            s(r, (x * 2.3, .4, z * 2.1), (x * 1.75, H, z * 1.6), .34, "teal")
            b(r, (.5, .5, .5), (x * 2.27, .75, z * 2.07), "hazard_d hazard hazard", bevel=0)
            col(r, "Leg", (.8, 4.4, .8), (x * 2.15, 2.2, z * 1.97))
    for e in (-1, 1):
        s(r, (-1.95, 3.0, e * 1.79), (1.95, 3.0, e * 1.79), .2, "teal_d")
        s(r, (e * 1.95, 3.0, -1.79), (e * 1.95, 3.0, 1.79), .2, "teal_d")
        for q in (-1, 1):
            s(r, (q * 1.9, 3.05, e * 1.77), (0, H - .05, e * 1.62), .12, "rust")
            s(r, (e * 1.92, 3.05, q * 1.74), (e * 1.77, H - .05, 0), .12, "rust")
    b(r, (4.1, .3, 3.8), (0, H + .1, 0), "teal_d teal teal_l", bevel=.04)
    b(r, (3.3, .62, .1), (0, 3.55, -1.86), "wood_d wood_l wood_l", bevel=0)
    text(r, "GONE FISHING", (0, 3.55, -1.91), FRONT, .165, "red", .24, .013)
    for e in (-1, 1):
        s(r, (e * 1.3, 3.2, -1.82), (e * 1.3, H, -1.72), .07, "iron")
    # ladder to the platform, its lower half is gone
    for e in (-1, 1):
        s(r, (2.02, 1.9, e * .2), (2.02, H + 1.1, e * .2), .05, "steel_d")
    boxes(r, [(.05, .04, .44, 2.02, 2.1 + i * .36, 0, 0) for i in range(8)], "steel_l")
    s(r, (1.7, 3.0, .2), (2.05, 3.0, .2), .05, "steel_d")
    # slewing ring, house, cab
    c(r, 1.15, .3, (0, H + .38, 0), "iron", 14)
    c(r, 1.3, .12, (0, H + .3, 0), "rust", 14)
    y0 = H + .5
    b(r, (2.7, .16, 4.3), (0, y0 + .06, .35), "iron iron steel_d", bevel=0)
    prismz(r, [(-1.2, y0 + .1), (1.2, y0 + .1), (1.2, y0 + 2.0), (0, y0 + 2.55), (-1.2, y0 + 2.0)], -.7, 2.2, "buoy")
    for e in (-1, 1):                                                                # tin roof
        q = Vector((e * .55, 1.2, 0)).normalized()
        pts = [(0, y0 + 2.6, -.85), (e * 1.4, y0 + 1.96, -.85), (e * 1.4, y0 + 1.96, 2.35), (0, y0 + 2.6, 2.35)]
        sheet_poly(r, pts, .05, "hull_d", tuple(q), back=True)
        for i in range(5):
            z = -.6 + i * .7
            s(r, (e * .02, y0 + 2.66, z), (e * 1.38, y0 + 2.03, z), .05, "hull_k")
    boxes(r, [(.04, 1.7, .05, -1.21, y0 + .15, -.5 + i * .5, 0) for i in range(6)], "hull")
    art(r, (-1.2, y0 + 1.15, 1.2), LEFT, [rc(0, 0, .9, .75)], "white", .03)
    art(r, (-1.2, y0 + 1.15, 1.2), LEFT, [rc(0, 0, .75, .6)], "glass_d", .045)
    art(r, (-1.2, y0 + 1.15, 1.2), LEFT, [[(-.3, -.3), (-.1, -.3), (.2, .3), (0, .3)]], "glass", .057)
    b(r, (2.0, 1.3, .7), (0, y0 + .85, 2.5), "concrete_d concrete_w concrete", bevel=.05)     # counterweight
    text(r, "4", (0, y0 + .9, 2.85), (0, 0, 1), .4, "white", .2, .013)
    cab = put(r, -1.15, -1.35, 0, y0)                                                 # glass cab, front left
    b(cab, (1.2, .7, 1.3), (0, .35, 0), "teal_d teal teal", bevel=0)
    b(cab, (1.08, 1.0, 1.18), (0, 1.15, 0), "glass_d", bevel=0)
    boxes(cab, [(.1, 1.05, .1, x * .55, .68, z * .6, 0) for x in (-1, 1) for z in (-1, 1)], "white")
    b(cab, (1.4, .12, 1.5), (0, 1.74, 0), "teal_d teal_l teal_l", bevel=0)
    art(cab, (0, 1.15, -.59), FRONT, [[(-.4, -.4), (-.2, -.4), (.2, .4), (0, .4)]], "glass", .013)
    art(cab, (-.54, 1.15, 0), LEFT, [[(-.4, -.4), (-.2, -.4), (.2, .4), (0, .4)]], "glass", .013)
    # lattice jib over the water, A-frame and stays
    A, T = Vector((.35, y0 + .5, -.9)), Vector((.35, 13.7, -8.7))
    d = (T - A).normalized()
    up = Vector((1, 0, 0)).cross(d).normalized()
    up = up if up.y > 0 else -up
    n, L = 8, (T - A).length
    def P(i, x, h):
        t = i / n
        w = (.55, .62, .4)[0] * (1 - .55 * t) if i else .5
        return tuple(A + d * (L * t) + Vector((x * w, 0, 0)) + up * (h * w * 1.2))
    for x in (-1, 1):
        s(r, P(0, x, 0), P(n, x, 0), .13, "hazard")
    s(r, P(0, 0, .2), P(1, 0, 1), .1, "hazard")
    s(r, P(1, 0, 1), P(n, 0, 1), .13, "hazard")
    for i in range(n):
        x = -1 if i % 2 else 1
        s(r, P(i, x, 0), P(i + 1, -x, 0), .065, "hazard_d")
        s(r, P(i + 1, -1, 0), P(i + 1, 1, 0), .065, "hazard_d")
        if i:
            for x in (-1, 1):
                s(r, P(i, 0, 1), P(i + 1, x, 0), .06, "hazard_d")
                s(r, P(i, 0, 1), P(i, x, 0), .06, "hazard_d")
    top = (.35, y0 + 4.3, .9)
    for e in (-1, 1):
        s(r, (.35 + e * .75, y0 + 1.9, .1), top, .13, "teal_d")
        s(r, (.35 + e * .75, y0 + 1.9, 2.0), top, .1, "teal_d")
    c(r, .26, .2, (top[0], top[1], top[2]), "iron", 10, "x")
    for x in (-.08, .08):
        s(r, (top[0] + x, top[1], top[2]), P(n - 1, x, 1), .04, "iron")
    c(r, .3, .16, tuple(T), "iron", 10, "x")
    b(r, (.5, .5, .5), tuple(T), "hazard_d hazard hazard", bevel=0)
    rev(r, [(.2, .09), (.28, .12), (.4, .08), (.42, 0)], tuple(T), "poppy", 8)
    # what hangs on the hook
    hx, hz, hy = .35, -8.95, 7.6
    s(r, (hx, 13.6, hz), (hx, hy + 1.35, hz), .045, "iron")
    b(r, (.3, .4, .22), (hx, hy + 1.35, hz), "hazard_d hazard hazard", bevel=0)
    ch = put(r, hx, hz, 40, hy)
    for x in (-1, 1):
        for z in (-1, 1):
            s(ch, (0, 1.25, 0), (x * .42, .5 if z < 0 else .95, z * .36), .035, "rope")
    b(ch, (1.05, .34, .9), (0, .17, 0), "red_d red red", bevel=.04)
    b(ch, (1.05, .8, .24), (0, .6, .36), "red_d red red", bevel=.05)
    b(ch, (.74, .12, .62), (0, .39, -.1), "coral_d coral coral", bevel=.02)
    for x in (-1, 1):
        b(ch, (.2, .34, .84), (x * .43, .45, -.02), "red_d red red", bevel=.04)
        boxes(ch, [(.08, .12, .08, x * .4, -.12, z * .33, 0) for z in (-1, 1)], "wood_d")
    gull(ch, (0, .45, -.1), 0, 1.3, 20)
    droppings(r, [(-1.3, -1.2), (.9, -1.5), (1.5, .8)], H + .27, 5, .1)
    NOTES["Quay_Crane"] = "Landmark, stands still. Four legs, 3.6 m free between them, the jib reaches over -z to z -9.4 (lowest point there 7.4 m): water at -z. Collision only at the legs."


# ================================================================ guns and nets

@model("Gun_Harpoon", (1.3, 1.58, 2.81), 1300, middle=False, centre=False)
def harpoon(r):
    """Whaler's gun. The last whale it saw it only waved at."""
    b(r, (1.3, .1, 1.3), (0, .05, 0), "wood_d deck wood", bevel=0)
    rev(r, [(.1, .5), (.18, .46), (.26, .3), (.62, .22), (.7, .3), (.76, .3)], (0, 0, 0), "hull_d hull iron", 10, tone=lambda k, i: 2 if k > 3 else i % 2)
    for i in range(6):
        c(r, .035, .06, polar(.42, i * math.pi / 3, .2), "iron", 6)
    coil(r, (-.45, .1, -.45), .17, .026, layers=2, rings=2, n=8)
    col(r, "Base", (1.0, 1.1, 1.0), (0, .55, 0))
    y = pivot(r, "Anim_Yaw", (0, .76, 0))
    c(y, .28, .1, (0, .03, 0), "brass", 10)
    for e in (-1, 1):
        prism(y, [(-.2, .06), (.2, .06), (.1, .5), (-.1, .5)], .05, (e * .27, 0, 0), "hull")
        c(y, .09, .06, (e * .34, .42, 0), "brass", 8, "x")
    p = pivot(y, "Anim_Pitch", (0, .42, 0))
    rev(p, [(-.62, .1), (-.55, .17), (-.1, .17), (.0, .15), (.7, .1), (.72, .13), (.84, .13), (.86, .08)], (0, .02, 0), "iron steel_d brass", 10,
        tone=lambda k, i: 2 if k in (0, 5, 6) else i % 2, rot=(90, 0, 0))
    b(p, (.44, .16, .2), (0, 0, 0), "hull_d hull hull", bevel=0)
    c(p, .035, 1.0, (0, .02, 1.1), "steel_l", 6, "z")                                   # the harpoon in the barrel
    cone(p, (0, .02, 1.56), .1, .3, "steel_l", 4, rot=(90, 0, 0))
    for a in (45, 225):
        q = bev.grp("set", p, (0, .02, 1.6), rot=(0, 0, a))
        s(q, (0, 0, 0), (0, .16, -.2), .035, "steel")
    hoop(p, .06, .015, (0, .02, 1.02), "rope", 8, 3, "z")
    tube(p, [(0, .06, 1.02), (.12, -.12, .8), (.22, -.24, .35), (.25, -.14, .12)], .018, "rope", 4)
    c(p, .15, .16, (.33, -.08, .02), "rope", 10, "x")                                   # reel
    for x in (.24, .42):
        c(p, .2, .025, (x, -.08, .02), "teal", 10, "x")
    s(p, (0, .04, -.58), (0, .1, -.92), .07, "iron")                                   # handle
    s(p, (-.2, .1, -.92), (.2, .1, -.92), .06, "wood")
    hoop(p, .07, .014, (0, .32, .3), "brass", 8, 3, "z")
    s(p, (0, .1, .3), (0, .26, .3), .025, "brass")
    art(p, (-.17, .04, -.3), LEFT, [[(-.12, 0), (-.04, .05), (.06, .03), (.12, .07), (.1, 0), (.12, -.06), (.06, -.03), (-.04, -.05)]], "white", .014)
    point(p, "Muzzle", (0, .02, 1.86))
    point(y, "Seat", (0, 0, -1.2))
    NOTES["Gun_Harpoon"] = "Barrel along +z at 1.2 m. Anim_Yaw at y 0.76, below it Anim_Pitch (1.18) with the empty Muzzle, Seat = where the gunner stands."


@model("Gun_Water", (1.43, 1.48, 2.17), 1300, middle=False, centre=False)
def watergun(r):
    """Fire boat monitor, red as a lobster."""
    b(r, (1.2, .1, 1.2), (0, .05, 0), "steel_d steel steel_l", bevel=0)
    rev(r, [(.1, .42), (.16, .42), (.18, .2), (.6, .18), (.62, .27), (.72, .27)], (0, 0, 0), "poppy_d poppy hazard", 10, tone=lambda k, i: 2 if k > 3 else i % 2)
    tube(r, [(-.1, .34, .0), (-.45, .34, .02), (-.62, .26, .1), (-.72, .1, .24), (-.74, .09, .56)], .09, "canvas", 7)       # hose
    c(r, .12, .1, (-.36, .34, .01), "brass", 8, "x")
    for i in range(6):
        c(r, .035, .05, polar(.35, i * math.pi / 3, .18), "iron", 6)
    b(r, (.3, .34, .16), (.42, .27, -.36), "poppy_d poppy poppy", bevel=0)
    c(r, .1, .03, (.42, .3, -.45), "white", 10, "z")
    art(r, (.42, .3, -.465), FRONT, [bar(0, 0, .05, .05, .018)], "red", .013)
    col(r, "Base", (1.0, 1.1, 1.0), (0, .55, 0))
    y = pivot(r, "Anim_Yaw", (0, .72, 0))
    c(y, .25, .12, (0, .05, 0), "brass", 10)
    for e in (-1, 1):                                                                # the two bows of the pipe
        tube(y, [(0, .1, 0), (e * .22, .12, 0), (e * .3, .24, 0), (e * .3, .44, 0), (e * .2, .5, 0)], .075, "poppy", 7)
    p = pivot(y, "Anim_Pitch", (0, .5, 0))
    axle(c(p, .1, .46, (0, 0, 0), "brass", 8, "x"))
    rev(p, [(-.3, .06), (-.26, .13), (.18, .13), (.24, .16), (.32, .16), (.36, .12), (1.05, .075), (1.08, .12), (1.26, .13), (1.3, .09), (1.2, .06)], (0, 0, 0), "poppy poppy_d brass black", 10,
        tone=lambda k, i: 3 if k == 9 else (2 if k in (3, 4, 7, 8) else i % 2), rot=(90, 0, 0))
    for e in (-1, 1):
        s(p, (e * .08, .05, -.26), (e * .26, .2, -.72), .05, "iron")
        s(p, (e * .26, .2, -.68), (e * .28, .22, -.86), .075, "rubber")
    hoop(p, .17, .025, (0, .22, -.1), "teal", 10, 4)                                    # valve wheel
    s(p, (0, .08, -.1), (0, .25, -.1), .04, "iron")
    s(p, (-.16, .22, -.1), (.16, .22, -.1), .025, "teal")
    c(p, .08, .06, (0, .19, .3), "white", 8)
    point(p, "Muzzle", (0, 0, 1.32))
    point(y, "Seat", (0, 0, -1.2))
    NOTES["Gun_Water"] = "Barrel along +z at 1.22 m. Anim_Yaw at y 0.72, below it Anim_Pitch (1.22) with the empty Muzzle, Seat = where the gunner stands."


def fish(p, at, L=.5, yaw=0.0, key="fish fish_d white", roll=0.0, pitch=0.0, belly=True, eye=True):
    """Fish along x, head at -x. Roll 90: it lies on its side."""
    k = key.split()
    q = bev.grp("set", p, at, rot=(roll, yaw, pitch))
    h, w = L * .15, L * .07
    X = [(-.5, .12), (-.36, .75), (-.12, 1.0), (.14, .72), (.36, .22)]
    v, f, t = [], [], []
    for x, a in X:
        v += [(x * L, a * h, 0), (x * L, 0, a * w), (x * L, -a * h * .9, 0), (x * L, 0, -a * w)]
    for i in range(len(X) - 1):
        for j in range(4):
            f.append([i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j])
            t.append(1 if j in (0, 3) else 2 if belly else 0)
    f += [[0, 1, 2, 3], [16, 17, 18, 19]]
    t += [0, 1]
    n = len(v)
    v += [(.32 * L, 0, 0), (.52 * L, h * 1.1, .004 * L), (.46 * L, 0, 0), (.52 * L, -h * 1.05, .004 * L), (.32 * L, 0, w * .3), (.52 * L, h * 1.1, .012 * L), (.46 * L, 0, w * .3), (.52 * L, -h * 1.05, .012 * L)]
    f += [[n, n + 1, n + 2], [n, n + 2, n + 3], [n + 4, n + 5, n + 6], [n + 4, n + 6, n + 7]]
    t += [1] * 4
    o = mesh(q, v, f, " ".join(k), t)
    return q


def fishheap(p, R, H, n, seed, keys=("fish fish_d white", "sky sky_d white", "salmon coral white"), at=(0, 0, 0), L=(.4, .62), core="fish_d"):
    """Dome of fish on a dark core."""
    g = random.Random(seed)
    heap(p, R * .92, H * .9, core + " fish", seed, 9, 3, at=at)
    for i in range(n):
        t = ((i + .5) / n) ** .5
        a = i * 2.4
        x, z = math.cos(a) * R * t * .92, math.sin(a) * R * t * .92
        y = H * (1 - t ** 1.3) * .74 + .02
        fish(p, (at[0] + x, at[1] + y, at[2] + z), g.uniform(*L), g.uniform(0, 360), keys[g.randrange(len(keys))], g.uniform(60, 100), g.uniform(-14, 14))


@model("Net_Fish", (3.12, 6, 2.86), 2260, middle=False, centre=False)
def net_fish(r):
    """A ton of fish on one rope. The rope is painted, so that nobody can say he did not see it."""
    PX, PZ, T = 1.8, -1.5, 5.75
    b(r, (.9, .3, .9), (PX, .15, PZ), "concrete_d concrete concrete_l", bevel=.05)
    s(r, (PX, .2, PZ), (PX, T + .25, PZ), .24, "wood")
    for y in (1.0, 3.2, 5.2):
        b(r, (.29, .12, .29), (PX, y, PZ), "rust", bevel=0)
    a = Vector((-PX, 0, -PZ)).normalized()
    tip = (-a.x * -.25, T, -a.z * -.25)
    s(r, (PX - a.x * .4, T, PZ - a.z * .4), tip, .2, "wood_l", .22)
    s(r, (PX, T - 1.7, PZ), (PX * .45, T - .08, PZ * .45), .15, "wood_d")
    c(r, .17, .12, (0, T - .16, 0), "iron", 10, "z")                                    # pulleys and winch
    boxes(r, [(.05, .3, .18, 0, T - .22, 0, 0)], "rust")
    c(r, .13, .3, (PX - .24, 1.45, PZ - .19), "steel_d", 9, "z")
    s(r, (PX - .24, 1.45, PZ - .3), (PX - .24, 1.72, PZ - .36), .05, "poppy")
    b(r, (.5, .34, .03), (PX - .0, 2.35, PZ - .14), "hazard_d hazard hazard", bevel=0)
    text(r, "HEAD", (PX, 2.42, PZ - .155), FRONT, .055, "black", .26, .012)
    text(r, "FISH", (PX, 2.27, PZ - .155), FRONT, .055, "black", .26, .012)
    col(r, "Post", (.6, 5, .6), (PX, 2.5, PZ))
    rp = group(r, "Rope")
    P = [(PX - .24, 1.55, PZ - .19), (PX - .3, 3.4, PZ - .1), (.13, T - .06, -.11), (0, T - .0, 0), (0, 4.95, 0)]
    for i, (p0, p1) in enumerate(zip(P, P[1:])):
        n = max(1, round((Vector(p1) - Vector(p0)).length / .32))
        for j in range(n):
            q = [tuple(Vector(p0).lerp(Vector(p1), (j + e) / n)) for e in (0, 1)]
            s(rp, q[0], q[1], .085, ("poppy", "white")[(i + j) % 2])["held"] = True
    nt = pivot(r, "Anim_Net", (0, 4.95, 0))
    hoop(nt, .1, .03, (0, -.08, 0), "iron", 8, 4, "z")
    prof = [(-.16, .07), (-.42, .2), (-.8, .62), (-1.2, .86), (-1.6, .74), (-1.88, .3), (-1.95, 0)]
    rev(nt, [(y + .02 * (y < -.3), max(0, R - .12)) for y, R in prof], (0, 0, 0), "fish fish_d sky", 10, tone=lambda k, i: (i * 7 + k * 3) % 3)
    g = random.Random(4)
    for i in range(20):                                                              # fish that look out between the meshes
        an, k = i * 2.4, .1 + .85 * ((i * 7) % 20) / 20
        y = -.62 - 1.15 * k
        R = next(R0 + (R1 - R0) * ((y0 - y) / (y0 - y1)) for (y0, R0), (y1, R1) in zip(prof, prof[1:]) if y1 <= y <= y0)
        x, z = math.cos(an) * R * .89, math.sin(an) * R * .89
        fish(nt, (x, y, z), g.uniform(.45, .62), -math.degrees(an) + 90 + g.uniform(-20, 20), ("fish fish_d white", "sky sky_d white", "salmon coral white", "banana hazard white")[i % 4], g.uniform(-12, 12), g.uniform(-50, 50)).children[0]["held"] = True   # the net holds them
    n = 10                                                                           # the net: two sets of diagonals
    for sg in (-1, 1):
        for i in range(n):
            pts = []
            for k, (y, R) in enumerate(prof[:-1]):
                an = 2 * math.pi * (i + sg * k * .5) / n
                pts.append((math.cos(an) * (R + .035), y, math.sin(an) * (R + .035)))
            tube(nt, pts, .015, "rope", 3)["held"] = True
    hoop(nt, .1, .035, (0, -.2, 0), "rope_d", 8, 4)
    NOTES["Net_Fish"] = "Origin = below the net, where it comes down. Post at (1.8, -1.5), so that camera, net and rope do not hide each other at yaw 0. Anim_Net hangs from (0, 4.95, 0), its lowest point is 3.0 m above the ground. Rope = the red and white rope from the winch over the beam to the net."


@model("Net_Pile", (3.18, 1.04, 3.07), 2040)
def net_pile(r):
    """What is left of a ton of fish. Some of it still disagrees."""
    fishheap(r, 1.25, .68, 28, 5)
    for i, (x, z) in enumerate(((1.35, .4), (-1.4, -.5), (-.6, 1.4), (.7, -1.35))):
        fish(r, (x, .06, z), .5, i * 77, ("salmon coral white", "fish fish_d white")[i % 2], 85, 0)
    fish(r, (.1, .72, 0), .6, 30, "banana hazard white", 10, 62)
    n = 9
    for sg in (-1, 1):                                                               # the torn net over it
        for i in range(n):
            pts = []
            for k in range(6):
                t = .1 + k * .19
                an = 2 * math.pi * (i + sg * k * .45) / n
                R = 1.42 * t
                pts.append((math.cos(an) * R, max(.02, .8 * (1 - min(1, t) ** 1.7) + .06), math.sin(an) * R))
            tube(r, pts, .015, "rope", 3)["held"] = True
    tube(r, [(-1.2, .03, .9), (-1.5, .03, .4), (-1.45, .03, .1), (-1.55, .03, -.1)], .03, "poppy", 4)
    NOTES["Net_Pile"] = "No collision: a heap to walk through, loot stands on it."


# ================================================================ cargo and gear

def tub(p, x, y, z, key, fill=None, yaw=0.0, w=.78, d=.5, h=.26, seed=1):
    """Plastic fish box. fill: "ice", "fish", None (empty)."""
    q = put(p, x, z, yaw, y)
    k = key.split()[0]
    v = [(-w * .47, 0, -d * .46), (w * .47, 0, -d * .46), (w * .47, 0, d * .46), (-w * .47, 0, d * .46), (-w / 2, h, -d / 2), (w / 2, h, -d / 2), (w / 2, h, d / 2), (-w / 2, h, d / 2),
         (-w / 2 + .035, h, -d / 2 + .035), (w / 2 - .035, h, -d / 2 + .035), (w / 2 - .035, h, d / 2 - .035), (-w / 2 + .035, h, d / 2 - .035)]
    f = [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)] + [[4 + i, 4 + (i + 1) % 4, 8 + (i + 1) % 4, 8 + i] for i in range(4)] + [[0, 1, 2, 3], [8, 9, 10, 11]]
    dark = {"buoy": "coral_d"}.get(k, dk(k))
    mesh(q, v, f, f"{k} {'ice' if fill else dark}", [0] * 9 + [1])
    art(q, (0, h * .62, -d * .49), FRONT, [rc(0, 0, w * .34, .05)], "iron", .014)
    if fill:
        g = random.Random(seed)
        for i in range(5 if fill == "fish" else 2):
            fish(q, (g.uniform(-.06, .06), h + .02 + .018 * (i % 2), -d * .32 + d * .16 * i), g.uniform(.46, .56), g.choice((0, 180)) + g.uniform(-12, 12), ("fish fish_d white", "salmon coral white", "sky sky_d white")[(i + seed) % 3], 80)
        if fill == "ice":
            for i in range(4):
                b(q, (.09, .07, .08), (g.uniform(-.28, .28), h + .02, g.uniform(-.15, .15)), "ice", bevel=0, rot_y=g.uniform(0, 90))
    return q


@model("Prop_Crates_A", (1.94, 1.18, 1.22), 1060)
def crates_a(r):
    """Fish boxes, sorted by colour until Tuesday."""
    b(r, (1.75, .05, 1.2), (0, .115, 0), "wood_d wood wood_l", bevel=0)
    boxes(r, [(.12, .09, 1.2, x, 0, 0, 0) for x in (-.75, 0, .75)], "wood_d")
    for i, (x, z, ks) in enumerate(((-.42, .28, ("teal", "buoy", "box_b", "teal")), (.42, .29, ("box_b", "teal", "buoy")), (-.42, -.29, ("buoy", "box_y")), (.44, -.28, ("teal",)))):
        for j, k in enumerate(ks):
            tub(r, x, .14 + j * .235, z, k, ("ice", "fish", "fish", "ice")[i] if j == len(ks) - 1 else None, (3, -4, 2, 5, -3)[(i + j) % 5], seed=i + 2)
    gull(r, (.82, .14, -.02), 90, .8)
    col(r, "Body", (1.7, .95, 1.15), (0, .47, 0))


@model("Prop_Crates_B", (2.23, 1.62, 1.66), 1180)
def crates_b(r):
    """Sea freight. One crate held four thousand rubber ducks, a few are left."""
    crate(r, -.45, .25, 1.1, .95, 1.0, 4)
    crate(r, -.5, .3, .72, .6, .66, -12, y=.985, key="deck deck_d wood")
    p = crate(r, .62, -.1, .95, .7, .85, -9, lid=False)
    flat(p, [(rect(-.43, .43, -.38, .38), "straw")], .705)
    g = random.Random(3)
    for i in range(7):
        duck(p, (g.uniform(-.3, .3), .69, -.27 + .09 * i), g.uniform(0, 360), g.uniform(.8, 1.1))
    b(r, (.95, .035, .3), (.7, .2, -.68), "wood_l", bevel=0, rot=(62, -9, 0))
    duck(r, (-.25, 0, -.62), 30, 1.1)
    duck(r, (-.02, 0, -.72), 60, .9)
    q = put(r, -.45, .25, 4)
    text(q, "QUACK", (0, .5, -.505), FRONT, .1, "black", .22, .03)
    s(r, (1.12, 0, .5), (.95, 1.0, .33), .05, "iron")                                 # crowbar
    col(r, "Body", (1.1, 1.55, 1.0), (-.45, .77, .25), 4)
    col(r, "Body", (.95, .75, .85), (.62, .37, -.1), -9)


def duck(p, at, yaw=0.0, k=1.0):
    q = bev.grp("set", p, at, rot_y=yaw)
    rev(q, [(0, .06 * k), (.05 * k, .085 * k), (.1 * k, .05 * k)], (0, 0, 0), "banana", 6)
    ball(q, (0, .135 * k, -.035 * k), .048 * k, "banana", 6)
    cone(q, (0, .13 * k, -.075 * k), .022 * k, .05 * k, "buoy", 3, rot=(-90, 0, 0))
    cone(q, (0, .07 * k, .06 * k), .04 * k, .07 * k, "banana", 3, rot=(50, 0, 0))
    return q


def fruitbox(p, x, y, z, yaw=0.0, fruit="banana", seed=1, key="wood_l wood"):
    """Flat slatted box with fruit."""
    q, w, h, d = put(p, x, z, yaw, y), .7, .24, .46
    bx(q, (w - .13, h - .08, d - .13), (0, h / 2 - .025, 0), "wood_d")
    boxes(q, [(w, .09, .025, 0, yy, e * d / 2, i) for i, yy in enumerate((.01, .13)) for e in (-1, 1)] + [(.025, .09, d - .03, e * (w / 2 - .013), yy, 0, i) for i, yy in enumerate((.01, .13)) for e in (-1, 1)], key)
    boxes(q, [(.05, h + .02, .05, e * (w / 2 - .04), 0, f_ * (d / 2 - .04), 0) for e in (-1, 1) for f_ in (-1, 1)], "wood")
    g = random.Random(seed)
    if fruit == "banana":
        for i in range(3):
            bananas(q, (-.2 + i * .2, h - .02, g.uniform(-.04, .04)), g.uniform(-25, 25))
    elif fruit:
        for i in range(12):
            ball(q, (-.255 + (i % 4) * .17 + g.uniform(-.015, .015), h - .035 + .015 * (i % 3), -.14 + (i // 4) * .14), .082, fruit.split()[i % len(fruit.split())], 5)
    return q


def bananas(p, at, yaw=0.0, k=1.0, key="banana banana_d", n=4):
    """A hand of bananas, lying."""
    q = bev.grp("set", p, at, rot_y=yaw)
    for i in range(n):
        x = (-.5 + i / (n - 1)) * .16 * k
        tube(q, [(x * .3, .1 * k, .13 * k), (x * .8, .11 * k, .04 * k), (x * 1.15, .075 * k, -.07 * k), (x * 1.2, .02 * k, -.15 * k)], .028 * k, key.split()[i % 2], 5)
    b(q, (.07 * k, .05 * k, .06 * k), (0, .1 * k, .14 * k), "trunk", bevel=0)
    return q


@model("Prop_Crates_C", (1.54, 0.86, 1.25), 2020)
def crates_c(r):
    """Fruit from the steamer. The bananas are fine, which worries everybody."""
    for j in range(3):
        fruitbox(r, -.4, j * .25, .12, 3 - j * 4, "banana" if j == 2 else None, 4 + j)
    for j in range(2):
        fruitbox(r, .4, j * .25, .16, -5 + j * 6, "coral buoy hazard" if j == 1 else None, 7 + j)
    fruitbox(r, .1, 0, -.5, 14, "leaf_l leaf", 3)
    b(r, (.46, .3, .025), (.52, .42, -.085), "white", bevel=0, rot=(-14, 0, 0))
    text(bev.grp("set", r, (.52, .42, -.0975), rot=(-14, 0, 0)), "2 CLIPS", (0, .04, 0), FRONT, .037, "red", .24, .012)
    text(bev.grp("set", r, (.52, .42, -.0975), rot=(-14, 0, 0)), "PER KILO", (0, -.06, 0), FRONT, .032, "iron", .24, .012)
    ball(r, (-.62, .08, -.5), .08, "coral", 6)
    col(r, "Body", (1.6, .85, .95), (0, .42, .05))


def lobsterpot(p, x, y, z, yaw=0.0, key="wood_l", rot=None):
    """Half round pot of laths with netting, along x."""
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    L, R = .82, .27
    boxes(q, [(L, .03, .05, 0, 0, zz, 0) for zz in (-.24, -.08, .08, .24)], key)
    n = 6
    for i in range(n + 1):
        a = math.pi * i / n
        if i not in (0, n):
            s(q, (-L / 2, .04 + math.sin(a) * R, math.cos(a) * R), (L / 2, .04 + math.sin(a) * R, math.cos(a) * R), .035, key)
    for xx in (-L / 2 + .03, 0, L / 2 - .03):
        tube(q, [(xx, .03 + math.sin(math.pi * i / n) * (R - .008), math.cos(math.pi * i / n) * (R - .008)) for i in range(n + 1)], .024, "wood_d", 3)
    v = [(xx, .03 + math.sin(math.pi * i / n) * (R - .045), math.cos(math.pi * i / n) * (R - .045)) for xx in (-L / 2 + .06, L / 2 - .06) for i in range(n + 1)]
    mesh(q, v, [[i, i + 1, n + 2 + i, n + 1 + i] for i in range(n)] + [list(range(n + 1)), list(range(n + 1, 2 * n + 2))], "algae_d algae", [i % 2 for i in range(n)] + [0, 0])
    for e in (-1, 1):
        hoop(q, .09, .018, (e * (L / 2 - .06), .16, 0), "rope", 6, 3, "x")
    return q


@model("Prop_Pots_A", (1.9, 0.8, 1.26), 1620)
def pots_a(r):
    """Lobster pots. The lobster on top runs the place now."""
    for x, y, z, w in ((-.42, 0, .32, 2), (-.42, 0, -.32, -3), (.44, 0, .3, -4), (-.0, .29, .06, 6)):
        lobsterpot(r, x, y, z, w)
    lobster(r, (-.02, .57, .02), 35)
    coil(r, (.62, 0, -.42), .2, .03, "teal teal_d", 2, 2, 8)
    ball(r, (.95, .12, -.12), .12, "buoy", 7)
    s(r, (.95, .2, -.12), (.95, .33, -.12), .03, "wood_d")
    col(r, "Body", (1.7, .6, 1.1), (0, .3, 0))


def lobster(p, at, yaw=0.0, k=1.0, key="poppy poppy_d"):
    a, d = key.split()
    q = bev.grp("set", p, at, rot_y=yaw)
    for i, (z, w, h) in enumerate(((-.1, .11, .085), (.02, .12, .095), (.12, .1, .08), (.2, .08, .065), (.27, .065, .05))):
        b(q, (w * k, h * k, .1 * k), (0, (h / 2 + .02) * k, z * k), (a, d)[i % 2], bevel=0, taper=.7)
    skin(q, [([(0, .03 * k, .3 * k), (-.1 * k, .02 * k, .38 * k), (0, .025 * k, .43 * k), (.1 * k, .02 * k, .38 * k)], a, (0, 1, 0))])
    for e in (-1, 1):
        s(q, (e * .05 * k, .05 * k, -.1 * k), (e * .16 * k, .06 * k, -.2 * k), .035 * k, d)
        b(q, (.075 * k, .05 * k, .16 * k), (e * .17 * k, .065 * k, -.29 * k), a, bevel=0, rot_y=e * -10, taper=.7)
        tube(q, [(e * .025 * k, .09 * k, -.14 * k), (e * .07 * k, .2 * k, -.24 * k), (e * .16 * k, .22 * k, -.4 * k)], .007 * k, d, 3)
        ball(q, (e * .035 * k, .105 * k, -.14 * k), .016 * k, "black", 5)
        for i in range(3):
            s(q, (e * .05 * k, .04 * k, (-.02 + i * .07) * k), (e * .16 * k, 0, (0 + i * .08) * k), .018 * k, d)
    return q


@model("Prop_Pots_B", (1.57, 1.06, 1.5), 1820)
def pots_b(r):
    """Crab cages of wire, stacked by somebody tall."""
    def cage(x, y, z, k, rot=None):
        q = bev.grp("set", r, (x, y, z), rot=rot)
        rev(q, [(.03, .33), (.3, .27)], (0, 0, 0), "algae_d algae", 9, tone=lambda k_, i: i % 2)
        for yy, R in ((.025, .36), (.17, .335), (.315, .3)):
            hoop(q, R, .02, (0, yy, 0), k, 9, 3)
        for i in range(6):
            a = 2 * math.pi * (i + .5) / 6
            s(q, polar(.36, a, .02), polar(.3, a, .32), .025, k)
        c(q, .1, .05, (0, .315, 0), "iron", 7)
        tube(q, [(-.2, .28, 0), (0, .44, 0), (.2, .28, 0)], .014, "rope", 3)
    cage(-.35, 0, .2, "steel_l")
    cage(-.33, .3, .18, "hazard")
    cage(-.36, .6, .21, "steel_l")
    cage(.42, 0, .25, "steel_l")
    cage(.43, .3, .22, "teal")
    cage(.12, .33, -.45, "hazard", (-78, 20, 0))
    for x, z, k in ((.55, -.35, "buoy"), (.75, -.25, "buoy_w")):
        rev(r, [(0, .05), (.05, .1), (.2, .1), (.27, .03), (.4, .03)], (x, 0, z), f"{k} wood_d", 7, tone=lambda k_, i: 1 if k_ > 2 else 0)
    col(r, "Body", (1.4, .9, .75), (.03, .45, .22))


def drum(p, x, z, key, y=0.0, rot=None, yaw=0.0, top="iron", H=.88, R=.29):
    """Steel barrel with two ribs."""
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    dk_ = {"buoy": "coral_d"}.get(key, dk(key))
    rev(q, [(0, R), (.29, R), (.3, R + .018), (.32, R + .018), (.33, R), (.56, R), (.57, R + .018), (.59, R + .018), (.6, R), (H, R), (H, R - .03), (H - .025, R - .03)], (0, 0, 0), f"{key} {dk_}", 11,
        tone=lambda k, i: 1 if (k in (2, 6, 9) or (i * 5 + k) % 9 == 0) else 0)
    c(q, .04, .03, (.13, H - .015, 0), top, 6)
    return q


@model("Prop_Barrels_A", (1.98, 0.88, 1.34), 1160)
def barrels_a(r):
    """Fuel, paint and something that smells of herring."""
    drum(r, -.42, .32, "teal")
    drum(r, .24, .36, "buoy")
    q = drum(r, -.18, -.3, "hazard")
    art(q, (0, .45, -.285), FRONT, [[(-.1, -.07), (.1, -.07), (0, .11)]], "black", .02)
    art(q, (0, .45, -.285), FRONT, [rc(0, .02, .02, .07), rc(0, -.04, .02, .02)], "hazard", .032)
    drum(r, .35, -.42, "rust", y=.3, rot=(90, 62, 0))
    splat(r, .95, -.3, .26, "black", .03, 4, 9)
    b(r, (.12, .1, .3), (.72, .05, .05), "wood", bevel=0, rot_y=28)
    col(r, "Body", (1.25, .9, 1.2), (-.12, .45, .05))
    col(r, "Body", (.85, .6, .6), (.7, .3, -.2), 28)


def cask(p, x, z, y=0.0, rot=None, yaw=0.0, H=.9, R=.27, key="wood wood_l iron"):
    q = bev.grp("set", p, (x, y, z), rot=rot, rot_y=yaw)
    rev(q, [(0, R), (.1 * H, R * 1.1), (.17 * H, R * 1.15), (.5 * H, R * 1.25), (.83 * H, R * 1.15), (.9 * H, R * 1.1), (H, R), (H, R - .035), (H - .035, R - .035)], (0, 0, 0), key, 10,
        tone=lambda k, i: 2 if k in (1, 4) else (i % 2))
    return q


@model("Prop_Barrels_B", (2.04, 1.29, 1.56), 1100)
def barrels_b(r):
    """Rum. The upright one has been the regulars' table for years."""
    cask(r, -.5, .1, H=.95)
    q = put(r, -.5, .1, 0, .95)
    c(q, .4, .05, (0, .02, 0), "wood_d", 10)
    mug(q, (-.18, .045, -.1), "steel_l")
    mug(q, (.2, .045, .05), "steel_l")
    bottle(q, (.02, .045, .14), "green", .3, label="paper")
    flat(q, [(rc(-.02, -.12, .1, .14), "white"), (rc(.1, -.18, .1, .14), "poppy")], .058)
    cask(r, .2, .52, y=.335, rot=(90, 90, 0))
    cask(r, .2, -.12, y=.335, rot=(90, 90, 0))
    cask(r, .22, .2, y=.88, rot=(90, 90, 0), key="wood wood_l hazard_d")
    for z in (.2,):
        b(r, (.12, .12, .3), (.5, .06, z), "wood_d", bevel=0)
    stool(r, -.75, -.52, .46, .17)
    s(r, (-.2, .34, -.13), (-.32, .32, -.13), .05, "brass")
    splat(r, -.38, -.4, .14, "red_d", .03, 3)
    col(r, "Body", (.8, 1.0, .8), (-.5, .5, .1))
    col(r, "Body", (1.0, 1.2, 1.3), (.6, .6, .2))


@model("Prop_Ropes_A", (1.43, 0.55, 1.47), 880)
def ropes_a(r):
    """Hawser as thick as an arm. A cat would sleep here if there were cats."""
    for j in range(4):
        hoop(r, .56 - .012 * j, .07, (.012 * (j % 2), .07 + j * .105, 0), ("rope", "rope_d")[j % 2], 12, 5)
    for j in range(2):
        hoop(r, .42, .07, (0, .06 + j * .105, 0), ("rope_d", "rope")[j], 11, 5)
    tube(r, [(.5, .42, .2), (.66, .3, .3), (.74, .06, .22), (.72, .06, -.2), (.6, .06, -.52), (.36, .06, -.72)], .06, "rope", 5)
    b(r, (.16, .14, .14), (.34, .07, -.74), "buoy", bevel=0, rot_y=30)
    q = bev.grp("set", r, (-.36, .42, -.24), rot=(0, 40, 0))                              # a forgotten captain's cap
    rev(q, [(0, .13), (.05, .13), (.08, .19), (.12, .15), (.125, 0)], (0, 0, 0), "blue white", 9, tone=lambda k, i: 1 if k > 0 else 0)
    extr(q, [(-.1, -.09), (.1, -.09), (.07, -.2), (-.07, -.2)], .005, .025, "black")
    col(r, "Body", (1.1, .45, 1.1), (0, .22, 0))


@model("Prop_Ropes_B", (1.28, 1.12, 1.43), 900)
def ropes_b(r):
    """Cable drum, half unrolled."""
    q = put(r, 0, 0, 14, .56)
    for e in (-1, 1):
        c(q, .56, .07, (e * .4, 0, 0), "wood_d wood", 12, "x", tone=lambda f: 1 if abs(f.normal.x) > .5 or abs(f.normal.y) > .9 else 0)
        boxes(q, [(.02, .92, .12, e * .445, -.46, 0, 0), (.02, .12, .9, e * .443, -.06, 0, 0)], "wood_l")
        c(q, .1, .03, (e * .46, 0, 0), "iron", 8, "x")
    for i in range(6):
        c(q, .4 - .02 * (i % 2), .118, (-.3 + i * .12, 0, 0), ("teal", "teal_d")[i % 2], 11, "x")
    tube(q, [(.12, -.05, -.4), (.1, -.35, -.48), (.05, -.52, -.62), (-.1, -.52, -.8), (-.4, -.52, -.82), (-.55, -.52, -.7)], .035, "teal", 5)
    for z, w in ((.45, 0), (-.42, 0)):
        prism(q, [(-.12, 0), (.12, 0), (.12 if z > 0 else -.12, .16)], .3, (0, -.56, z), "wood")
    text(q, "KEEP", (-.46, .2, 0), LEFT, .075, "white", .24, .014)
    text(q, "ROLLING", (-.46, -.2, 0), LEFT, .06, "white", .24, .014)
    col(r, "Body", (1.0, 1.1, 1.1), (0, .55, 0), 14)


def navlight(r, at, k="glow_red", name="Light_Lamp", R=.09):
    L_ = group(r, name)
    rev(L_, [(0, R), (R * 1.6, R), (R * 2.1, R * .5), (R * 2.2, 0)], at, k, 8)
    return L_


@model("Prop_Buoys_A", (1.48, 2.93, 1.48), 700, middle=False, centre=False)
def buoys_a(r):
    """Fairway buoy, number 7. Nobody knows where 1 to 6 went."""
    rev(r, [(0, .35), (.12, .62), (.24, .74), (.5, .74), (.62, .6), (.7, .3)], (0, 0, 0), "hull_d buoy buoy_w", 12, tone=lambda k, i: 0 if k < 2 else (2 if k == 2 and i % 4 == 0 else 1))
    for i in range(3):
        a = 2 * math.pi * i / 3 + .3
        s(r, polar(.44, a, .62), polar(.16, a, 2.2), .07, "buoy")
    for y, R in ((1.15, .345), (1.7, .245)):
        hoop(r, R, .03, (0, y, 0), "buoy", 9, 4)
    for q, (n, up) in enumerate(((FRONT, 0), (LEFT, 0))):
        p = put(r, 0, 0, 90 * q)
        b(p, (.42, .5, .03), (0, 1.42, -.32), "buoy_w", bevel=0)
        text(p, "7", (0, 1.42, -.335), FRONT, .17, "red", .24, .013)
    c(r, .24, .06, (0, 2.22, 0), "iron", 9)
    navlight(r, (0, 2.24, 0), "glow_red", R=.12)
    boxes(r, [(.025, .32, .025, x, 2.24, z, 0) for x, z in ((-.15, 0), (.15, 0), (0, -.15), (0, .15))] + [(.36, .025, .06, 0, 2.55, 0, 0), (.06, .025, .36, 0, 2.56, 0, 0)], "iron")
    s(r, (0, 2.55, 0), (0, 2.75, 0), .04, "iron")
    hoop(r, .09, .022, (0, 2.82, 0), "hazard", 8, 4, "z")
    droppings(r, [(.52, -.2), (-.45, -.4), (.1, .5)], .67, 2, .06)
    for a in (.9, 4.0):
        hoop(r, .1, .025, polar(.77, a, .4), "iron", 7, 4, "z")
    col(r, "Body", (1.3, 2.3, 1.3), (0, 1.15, 0))
    NOTES["Prop_Buoys_A"] = "Stands or swims: water line at y 0.35."


@model("Prop_Buoys_B", (2.1, 1.56, 0.95), 1100)
def buoys_b(r):
    """Fenders and floats on a rack, in the colours of all the boats that are gone."""
    for x in (-.95, .95):
        s(r, (x, 0, -.4), (x, 1.55, .0), .08, "wood_d")
        s(r, (x, 0, .4), (x, 1.55, .0), .08, "wood_d")
    s(r, (-1.05, 1.5, 0), (1.05, 1.5, 0), .09, "wood")
    for i, (x, y, R, k) in enumerate(((-.7, 1.02, .2, "buoy"), (-.27, .84, .23, "banana"), (.2, 1.0, .19, "pink"), (.64, .86, .22, "teal"))):
        s(r, (x, 1.52, 0), (x, y + R, 0), .022, "rope")
        sphere(r, (x, y, 0), R, k, 9)
        c(r, R * .3, .06, (x, y + R, 0), "iron", 7)
    for i, (x, z, k) in enumerate(((-.5, -.3, "buoy_w"), (.05, .28, "buoy"), (.5, -.28, "sky"))):
        sphere(r, (x, .195, z), .2, k, 9)
        c(r, .06, .06, (x + .06, .385, z), "iron", 6)
    rev(r, [(0, .05), (.06, .11), (.5, .11), (.56, .05)], (.02, .125, -.36), "blue buoy_w", 8, tone=lambda k, i: 1 if i % 4 == 0 else 0, rot=(0, 0, 76))
    col(r, "Body", (2.0, 1.55, .7), (0, .77, 0))


@model("Prop_Buoys_C", (1.86, 2.15, 1.04), 900)
def buoys_c(r):
    """Marker poles with flags, each fisherman his own. One of them fished under a pirate flag."""
    q = drum(r, 0, .1, "blue", H=.62)
    c(q, .25, .03, (0, .6, 0), "black", 9)
    for i, (x, z, k, f_) in enumerate(((-.5, -.12, "hazard", "poppy"), (-.12, .3, "wood_l", "black"), (.3, -.05, "hazard", "teal"), (.55, .22, "wood_l", "pink"))):
        a, e = Vector((x * .25, .1, .1 + z * .2)), Vector((x * 1.05, 2.15 - .12 * (i % 2), z))
        s(r, tuple(a), tuple(e), .045, k)
        t = a.lerp(e, .55)
        rev(bev.grp("set", r, tuple(t), rot=(math.degrees(math.atan2(e.z - a.z, e.y - a.y)), 0, -math.degrees(math.atan2(e.x - a.x, e.y - a.y)))),
            [(-.12, .04), (-.06, .11), (.06, .11), (.12, .04)], (0, 0, 0), ("buoy", "buoy_w", "banana", "buoy")[i], 7)
        w, h = .42, .3
        F = []
        for sg in (-1, 1):
            F.append(([(e.x, e.y, e.z), (e.x + w, e.y - .06, e.z + .06), (e.x + w * .86, e.y - h * .6, e.z + .03), (e.x + w, e.y - h - .02, e.z + .06), (e.x - .02, e.y - h, e.z)], f_, (0, 0, sg)))
        skin(r, F, False)
        if f_ == "black":
            q2 = (e.x + .2, e.y - .16, e.z + .02)
            art(r, q2, FRONT, [dsc(0, .03, .062, 7), rc(0, -.045, .06, .04), bar(-.1, -.11, .1, -.07, .025), bar(-.1, -.07, .1, -.11, .025)], "white", .02)
            art(r, q2, FRONT, [dsc(-.024, .025, .016, 5), dsc(.026, .025, .016, 5)], "black", .032)
    rev(r, [(0, .05), (.05, .13), (.3, .13), (.36, .04)], (-.52, .13, -.42), "buoy buoy_w", 8, tone=lambda k, i: 1 if k == 1 and i % 2 else 0, rot=(0, 25, 90))
    coil(r, (.42, 0, -.42), .19, .028, "rope rope_d", 2, 2, 8)
    col(r, "Body", (.65, 1.3, .65), (0, .65, .1))


@model("Prop_Anchor", (2.04, 2.36, 1.37), 900)
def anchor(r):
    """Anchor of a ship that did not need it any more."""
    b(r, (1.9, .22, 1.2), (0, .11, 0), "concrete_d concrete concrete_l", bevel=.05)
    p = bev.grp("set", r, (0, .22, .1), rot=(-9, 0, 0))
    b(p, (.17, 1.75, .17), (0, 1.0, 0), "hull_k", bevel=.03, taper=.8)
    P = [(-.84, .62), (-.74, .3), (-.42, .08), (0, .0), (.42, .08), (.74, .3), (.84, .62)]
    for q, e in zip(P, P[1:]):
        s(p, (q[0], q[1] + .06, 0), (e[0], e[1] + .06, 0), .17, "hull_k", .19)
    for e in (-1, 1):
        prismz(p, [(e * .62, .52), (e * 1.02, .6), (e * .92, .98)], -.13, .13, "rust")
    s(p, (0, 1.58, -.55), (0, 1.58, .55), .1, "wood_d")
    for e in (-1, 1):
        ball(p, (0, 1.58, e * .56), .09, "iron", 6)
    hoop(p, .16, .035, (0, 1.98, 0), "steel_d", 10, 5, "z")
    links = [(.12, 2.05, -.12), (.3, 1.75, -.3), (.42, 1.35, -.36), (.5, .95, -.4), (.56, .58, -.42), (.52, .29, -.44), (.25, .28, -.5), (-.05, .28, -.46), (-.35, .28, -.5), (-.6, .28, -.44)]
    for i, (a, e) in enumerate(zip(links, links[1:])):
        A, E = Vector(a), Vector(e)
        d = (E - A) * .6
        side = d.cross(Vector((0, 1, 0)) if i % 2 or abs(d.normalized().y) > .9 else d.cross(Vector((0, 1, 0)))).normalized() * .055
        if side.length < .01:
            side = Vector((.055, 0, 0))
        m0 = (A + E) / 2
        tube(r, [tuple(m0 - d - side * .4), tuple(m0 - d * .5 - side), tuple(m0 + d * .5 - side), tuple(m0 + d - side * .4), tuple(m0 + d + side * .4), tuple(m0 + d * .5 + side), tuple(m0 - d * .5 + side), tuple(m0 - d + side * .4)], .022, ("rust", "rust_d")[i % 2], 3, loop=True)
    b(r, (.8, .16, .03), (0, .12, -.605), "brass", bevel=0)
    text(r, "HOLD ON", (0, .12, -.62), FRONT, .05, "iron", .24, .012)
    col(r, "Body", (1.9, 2.0, .9), (0, 1.0, 0))


@model("Prop_Propeller", (2.09, 2.38, 1.06), 900)
def propeller(r):
    """Bronze, two tons. The one thing nobody could steal."""
    for e in (-1, 1):
        prismz(r, [(e * .35, 0), (e * 1.0, 0), (e * 1.0, .16), (e * .55, .34)], -.4, .4, "wood_d")
    b(r, (1.9, .1, .2), (0, .05, -.3), "wood", bevel=0)
    p = bev.grp("set", r, (0, 1.33, 0), rot=(0, 0, 45))
    rev(p, [(-.4, .06), (-.32, .2), (-.1, .27), (.25, .25), (.3, .14)], (0, 0, 0), "brass hazard_d", 12, tone=lambda k, i: 1 if k == 1 else 0, rot=(90, 0, 0))
    for i in range(4):
        q = bev.grp("set", p, (0, 0, 0), rot=(0, 0, 90 * i + 0))
        rows = [(.18, -.1, .1, .1), (.5, -.27, .26, .17), (.85, -.4, .34, .13), (1.12, -.36, .28, .07), (1.28, -.14, .1, .02)]
        v, f, t = [], [], []
        for y, x0, x1, tw in rows:
            for j in range(4):
                x = x0 + (x1 - x0) * j / 3
                v.append((x, y, (x / .4) * tw - .03))
        n = len(v)
        v += [(a, y, z + .06) for a, y, z in v]
        for k in range(len(rows) - 1):
            for j in range(3):
                a0 = k * 4 + j
                f += [[a0, a0 + 1, a0 + 5, a0 + 4], [n + a0, n + a0 + 1, n + a0 + 5, n + a0 + 4]]
                t += [1 if k == 0 else 0] * 2
        rim = [k * 4 for k in range(5)] + [17, 18] + [k * 4 + 3 for k in range(4, -1, -1)] + [2, 1]
        for a0, e0 in zip(rim, rim[1:] + rim[:1]):
            f.append([a0, e0, n + e0, n + a0])
            t.append(1)
        mesh(q, v, f, "brass gold_d", t)
    splat(r, .5, -.55, .12, "algae", .03, 3)
    q = put(r, -.1, 0, 0)
    art(q, (0, 1.33, -.4), FRONT, [dsc(0, 0, .04, 6)], "iron", .02)
    col(r, "Body", (2.4, 2.5, .6), (0, 1.25, 0))


@model("Prop_Nets_A", (2.08, 0.58, 1.59), 1000)
def nets_a(r):
    """Trawl net on a heap, good to sleep on."""
    heap(r, .95, .5, "teal_d algae teal", 6, 12, 4, sx=1.05, sz=.8)
    heap(r, .5, .34, "algae teal_d", 9, 9, 3, at=(.52, .0, -.32))
    g = random.Random(5)
    for i in range(6):
        a = i * 1.05
        P = [(math.cos(a + t * .9) * R * 1.05, h, math.sin(a + t * .9) * R * .8) for t, (R, h) in enumerate(((.3, .5), (.55, .4), (.76, .26), (.98, .05)))]
        tube(r, P, .02, "rope", 3)
    for i in range(9):
        a = i * .72 + .2
        R = .55 + .33 * ((i * 5) % 3) / 2
        h = .5 * (1 - R / 1.0) ** .77 + .03
        ball(r, (math.cos(a) * R * 1.02, h, math.sin(a) * R * .78), .075, ("buoy", "buoy_w", "banana")[i % 3], 6)
    fish(r, (.1, .5, .05), .42, 20, "fish fish_d white", 60, 25)
    boots(r, .95, .35, 40, "banana")
    col(r, "Body", (1.6, .42, 1.2), (0, .21, 0))


@model("Prop_Nets_B", (3.2, 2.06, 1.29), 1100)
def nets_b(r):
    """Net hung up for mending. The mending has been going on for a while."""
    for x in (-1.5, 1.5):
        s(r, (x, 0, -.45), (x, 2.05, .02), .08, "wood_d")
        s(r, (x, 0, .45), (x, 2.05, -.02), .08, "wood_d")
        s(r, (x, .5, -.36), (x, .5, .36), .06, "wood_d")
    s(r, (-1.6, 1.95, 0), (1.6, 1.95, 0), .09, "wood")
    X = lambda i: -1.35 + 2.7 * i / 12
    low = lambda x: .32 + .1 * math.cos(x * 4) + (.35 if .15 < x < .7 else 0)
    zz = lambda x, t: -.07 - .16 * (1 - t) ** 2 - .04 * math.sin(x * 5) * (1 - t)
    F, w = [], .013
    N = 12
    for sg in (-1, 1):                                                               # diagonals, as one flat part seen from both sides
        for i in range(-6, N + 6, 1):
            pts = []
            for k in range(7):
                x = X(i + sg * k + (0 if sg > 0 else 6)) if sg > 0 else X(i - k + 6)
                if -1.36 <= x <= 1.36:
                    t = 1 - k / 6
                    lo = low(x)
                    pts.append((x, lo + (1.93 - lo) * t, zz(x, t) + sg * .004))
            for a, e in zip(pts, pts[1:]):
                for q in (-1, 1):
                    F.append(([(a[0] - w, a[1], a[2]), (a[0] + w, a[1], a[2]), (e[0] + w, e[1], e[2]), (e[0] - w, e[1], e[2])], "teal", (0, 0, q)))
    skin(r, F)
    P = [(X(i), low(X(i)), zz(X(i), 0)) for i in range(13)]
    tube(r, P, .022, "rope", 3)["held"] = True
    for i in (0, 2, 4, 7, 10, 12):
        ball(r, (X(i), P[i][1] - .03, P[i][2]), .07, ("buoy", "buoy_w")[(i // 2) % 2], 6)["held"] = True
    stool(r, .55, -.62, .42, .17)
    c(r, .06, .1, (.55, .47, -.6), "buoy", 6, "x")
    s(r, (-.9, 1.98, 0), (-.9, 1.99, .02), .03, "rope")
    F = [([(-.95, 1.98, -.05), (-.5, 1.98, -.05), (-.52, 1.5, -.1), (-.93, 1.46, -.1)], "banana", (0, 0, e)) for e in (-1, 1)]
    skin(r, F)
    col(r, "Body", (3.1, 1.95, .5), (0, .97, 0))


def pricetag(p, at, line, key="white", ink="red", w=.3, h=.2, size=.05):
    x, y, z = at
    s(p, (x, y - .05, z + .012), (x, y + h * .6, z + .012), .022, "iron")
    b(p, (w, h, .018), (x, y + h * .9, z), key, bevel=0)
    text(p, line, (x, y + h * .9, z - .009), FRONT, size, ink, .24, .012)


@model("Prop_IceTable_A", (2.36, 1.28, 1.22), 1300)
def icetable_a(r):
    """Fresh fish on ice. The ice is still fresh."""
    boxes(r, [(.08, .8, .08, x, 0, z, 0) for x in (-1.1, 1.1) for z in (-.42, .42)] + [(2.2, .06, .06, 0, .22, z, 0) for z in (-.42, .42)], "steel_d")
    b(r, (2.36, .24, 1.04), (0, .84, 0), "steel_d steel_l steel_l", bevel=0)
    art(r, (0, .84, -.52), FRONT, [rc(0, 0, 2.3, .14)], "teal", .013)
    art(r, (0, .84, -.52), FRONT, [[(-1.05 + i * .3, -.04), (-.95 + i * .3, .03), (-.85 + i * .3, -.04), (-.95 + i * .3, -.01)] for i in range(7)], "white", .024)
    q = bev.grp("set", r, (0, .97, 0), rot=(-7, 0, 0))
    b(q, (2.24, .1, .94), (0, .01, 0), "ice", bevel=0)
    g = random.Random(3)
    for i in range(12):
        b(q, (.1, .08, .09), (g.uniform(-1.05, 1.05), .07, g.uniform(-.42, .42)), "ice", bevel=0, rot_y=g.uniform(0, 90))
    for i in range(4):
        fish(q, (-.75, .085, -.33 + i * .2), .58, 180 + g.uniform(-6, 6), "fish fish_d white", 80)
    for i in range(3):
        fish(q, (.02 + i * .16, .1, -.02), .74, 90 + g.uniform(-5, 5), "salmon coral white", 80)
    lobster(q, (.82, .06, .2), 60, .85)
    for i in range(5):
        ball(q, (.68 + (i % 3) * .14, .09, -.3 + (i // 3) * .13), .06, "iron", 5)
    for i in range(2):
        s(q, (.6, .08, -.12), (1.0, .08, -.16), .03, "steel_l")
    pricetag(r, (-.75, 1.0, .47), "FRESH", w=.42, size=.052)
    pricetag(r, (.2, 1.0, .47), "FRESHER", w=.5, size=.046)
    pricetag(r, (.86, 1.0, .47), "ALIVE", w=.4, size=.052)
    tub(r, .5, .0, .05, "buoy", None, 5)
    flat(r, [([(-.8, -.65), (-.3, -.7), (-.2, -.48), (-.7, -.4)], "ice")], .03)
    col(r, "Body", (2.3, 1.05, 1.0), (0, .52, 0))


@model("Prop_IceTable_B", (2.3, 2.51, 1.34), 1500)
def icetable_b(r):
    """Stall with an awning. The octopus is the salesman."""
    b(r, (2.1, .82, .85), (0, .43, .05), "wood_d wood wood", bevel=0)
    boxes(r, [(.24, .76, .03, -.9 + i * .3, .05, -.385, i % 2) for i in range(7)], "coral cream")
    b(r, (2.2, .08, 1.0), (0, .87, 0), "wood_d wood_l wood_l", bevel=0)
    b(r, (2.0, .09, .8), (0, .93, 0), "ice", bevel=0)
    for e in (-1, 1):
        s(r, (e * 1.03, 0, .5), (e * 1.03, 2.5, .5), .07, "wood_d")
        s(r, (e * 1.03, .9, -.42), (e * 1.03, 2.12, -.62), .06, "wood_d")
    F, n = [], 8
    for i in range(n):
        x0, x1 = -1.15 + 2.3 * i / n, -1.15 + 2.3 * (i + 1) / n
        k = ("teal", "white")[i % 2]
        A = [(x0, 2.5, .6), (x1, 2.5, .6), (x1, 2.13, -.72), (x0, 2.13, -.72)]
        F += [(A, k, (0, 1, -.3)), ([(x, y - .015, z) for x, y, z in A], k, (0, -1, .3))]
        V = [(x0, 2.13, -.72), (x1, 2.13, -.72), (x1, 1.97, -.74), ((x0 + x1) / 2, 1.9, -.74), (x0, 1.97, -.74)]
        F += [(V, k, (0, 0, -1)), ([(x, y, z + .012) for x, y, z in V], k, (0, 0, 1))]
    skin(r, F, False)
    s(r, (-1.1, 2.47, .5), (1.1, 2.47, .5), .06, "wood_d")
    s(r, (-1.1, 2.1, -.62), (1.1, 2.1, -.62), .05, "wood_d")
    # the octopus
    q = put(r, -.4, -.05, 0, .96)
    rev(q, [(0, .15), (.08, .17), (.2, .17), (.33, .2), (.45, .15), (.5, 0)], (0, 0, 0), "orchid pink", 8, tone=lambda k, i: 1 if (i + k) % 4 == 0 else 0)
    for e in (-1, 1):
        ball(q, (e * .09, .2, -.15), .05, "white", 6)
        art(q, (e * .09, .2, -.195), FRONT, [dsc(0, 0, .026, 6)], "black", .014)
    for i in range(7):
        a = -math.pi / 2 + (i - 3) * .62
        P = [(math.cos(a) * t, h, math.sin(a) * t * .8) for t, h in ((.1, .07), (.28, .05), (.42, .035), (.5, .07 if i % 2 else .03))]
        tube(q, P, .04, "orchid", 5)
    q = put(r, .35, -.02, 0, .98)
    for i in range(3):
        fish(q, (.0 + i * .2, .025, 0), .6, 90 + (i - 1) * 6, ("sky sky_d white", "fish fish_d white")[i % 2], 80)
    # scales
    s(r, (.8, 2.42, .3), (.8, 1.75, .1), .02, "iron")
    c(r, .13, .07, (.8, 1.68, .08), "white", 10, "z")
    art(r, (.8, 1.68, .045), FRONT, [bar(0, 0, -.06, .05, .02)], "red", .013)
    rev(r, [(0, .03), (.05, .18), (.06, .18)], (.8, 1.3, .08), "steel_l", 9)
    for e in (-1, 1):
        s(r, (.8, 1.62, .08), (.8 + e * .15, 1.35, .08), .015, "iron")
    b(r, (.9, .26, .04), (-.3, .56, -.41), "wood_d wood_l wood_l", bevel=0, rot=(0, 0, 3))
    text(bev.grp("set", r, (-.3, .56, -.43), rot=(0, 0, 3)), "ASK HIM", (0, 0, 0), FRONT, .083, "violet_d", .24, .013)
    col(r, "Body", (2.2, .95, 1.0), (0, .47, 0))


def bigfish(r, L, sect, key, n=10, tone=None):
    """Body along x, head at -x: sect = [(x 0..1, middle y, half height, half width)], upright."""
    v, f, t = [], [], []
    for x, y, h, w in sect:
        v += [((x - .5) * L, y + math.cos(2 * math.pi * j / n) * h, math.sin(2 * math.pi * j / n) * w) for j in range(n)]
    for i in range(len(sect) - 1):
        for j in range(n):
            f.append([i * n + j, i * n + (j + 1) % n, i * n + n + (j + 1) % n, i * n + n + j])
            q = math.cos(2 * math.pi * (j + .5) / n)
            t.append(tone(i, q) if tone else (0 if q > .35 else 1 if q > -.4 else 2))
    f += [list(range(n)), list(range(n * (len(sect) - 1), n * len(sect)))]
    t += [1, 0]
    return mesh(r, v, f, key, t)


def fin(p, pts, key, t=.03):
    """Flat fin, points (x, y) upright in the plane of the body."""
    return prismz(p, pts, -t / 2, t / 2, key)


@model("Prop_Tuna", (2.55, 0.86, 0.58), 700)
def tuna(r):
    """Four hundred kilos. It looks surprised."""
    p = put(r, 0, 0)
    S_ = [(0, .33, .03, .02), (.06, .34, .13, .09), (.16, .36, .235, .17), (.32, .38, .3, .23), (.5, .38, .27, .21), (.68, .37, .17, .13), (.82, .36, .075, .055), (.9, .36, .035, .03)]
    bigfish(p, 2.5, S_, "blue steel_l white", 10)
    fin(p, [(.98, .36), (1.3, .86), (1.22, .86), (1.05, .42), (1.05, .3), (1.22, -.0), (1.3, .0)], "blue_d")
    fin(p, [(-.3, .64), (.0, .62), (.02, .84), (-.06, .82)], "blue_d")
    fin(p, [(.1, .6), (.28, .55), (.3, .78), (.24, .76)], "hazard")
    fin(p, [(.12, .16), (.3, .2), (.32, -.0), (.25, .02)], "hazard")
    for i in range(5):
        x = .42 + i * .11
        for e in (-1, 1):
            cone(p, (x, .36 + e * (.2 - i * .035), 0), .03, .085, "hazard", 3, rot=(0, 0, -30) if e > 0 else (180, 0, 30))
    for e in (-1, 1):
        q = [(-.62, .3, e * .14), (-.3, .2, e * .29), (-.26, .24, e * .28), (-.58, .38, e * .16)]
        skin(p, [(q, "blue_d", (0, .3, k)) for k in (-1, 1)], False)
        ball(p, (-1.0, .4, e * .09), .05, "white", 7)
        art(p, (-1.0, .4, e * .136), (0, 0, e), [dsc(0, 0, .034, 7)], "black", .01)
    col(r, "Body", (2.4, .65, .42), (0, .33, 0))
    NOTES["Prop_Tuna"] = "Upright on its belly along x, head to -x. For the waterspout and as decoration."


@model("Prop_Swordfish", (3.02, 0.97, 0.44), 700)
def swordfish(r):
    """It won most arguments."""
    p = put(r, 0, 0)
    S_ = [(0, .32, .012, .02), (.27, .32, .03, .045), (.31, .32, .1, .085), (.4, .34, .19, .14), (.52, .35, .2, .15), (.7, .35, .135, .1), (.85, .34, .06, .045), (.92, .34, .03, .025)]
    bigfish(p, 3.0, S_, "violet_d petrol_l steel_l", 9)
    fin(p, [(1.2, .34), (1.52, .84), (1.44, .84), (1.27, .4), (1.27, .28), (1.44, .0), (1.52, .0)], "violet_d")
    fin(p, [(-.4, .5), (-.08, .52), (.04, .56), (-.06, .72), (-.16, .97), (-.24, .96)], "violet_d")
    fin(p, [(.4, .18), (.56, .22), (.6, .02), (.52, .04)], "violet_d")
    for e in (-1, 1):
        skin(p, [([(-.3, .24, e * .08), (.0, .08, e * .22), (.04, .12, e * .21), (-.22, .32, e * .1)], "violet_d", (0, .3, k)) for k in (-1, 1)], False)
        ball(p, (-.5, .37, e * .078), .045, "banana", 7)
        art(p, (-.5, .37, e * .12), (0, 0, e), [dsc(0, 0, .032, 7)], "black", .01)
    lime = put(r, -1.05, 0, 0, .3)                                                    # a lemon on the sword
    ball(lime, (0, .02, 0), .075, "banana", 7)
    col(r, "Body", (2.0, .55, .3), (.35, .3, 0))
    NOTES["Prop_Swordfish"] = "Upright along x, sword to -x. For the waterspout and as decoration."


# ================================================================ vehicles and stalls

@model("Prop_Forklift", (1.35, 2.28, 3.01), 1500)
def forklift(r):
    """Number 3. Drives only backwards, so nobody took it."""
    b(r, (1.16, .52, 1.5), (0, .56, .35), "hazard_d hazard hazard", bevel=.05)
    b(r, (1.12, .5, .5), (0, .82, 1.0), "iron iron steel_d", bevel=.08)                  # counterweight
    text(r, "3", (0, .85, 1.25), (0, 0, 1), .16, "white", .22, .013)
    for x in (-1, 1):
        for z, R in ((-.36, .3), (.9, .24)):
            c(r, R, .2, (x * .56, R, z), "rubber", 11, "x")
            c(r, R * .55, .23, (x * .56, R, z), "buoy_w", 8, "x")
    stripes(r, (-.58, .62, .35), LEFT, .8, .16, 5, "black", .013)
    b(r, (.5, .12, .48), (0, .88, .42), "leather", bevel=.02)
    b(r, (.5, .5, .1), (0, 1.12, .68), "leather", bevel=.02, rot=(8, 0, 0))
    s(r, (0, .8, -.3), (0, 1.12, -.06), .05, "iron")
    hoop(r, .15, .02, (0, 1.14, -.04), "iron", 9, 4)
    s(r, (-.14, 1.14, -.04), (.14, 1.14, -.04), .03, "iron")
    for x in (-.5, .5):                                                              # roll cage
        tube(r, [(x, .78, -.36), (x * .92, 2.1, -.2), (x * .92, 2.16, .7), (x, .78, 1.0)], .035, "iron", 5)
    for i in range(5):
        s(r, (-.46, 2.14, -.1 + i * .18), (.46, 2.14, -.1 + i * .18), .045, "iron")
    c(r, .07, .12, (.36, 2.22, .62), "glow_amber", 7)
    for x in (-.3, .3):                                                              # mast and fork
        s(r, (x, .08, -.6), (x, 2.2, -.52), .1, "steel_d")
        s(r, (x * 1.15, .13, -.7), (x * 1.15, .13, -1.75), .11, "steel", .05)
        s(r, (x * 1.15, .1, -.68), (x * 1.15, .8, -.655), .1, "steel", .05)
    for y in (.3, .74, 1.4, 2.16):
        s(r, (-.42, y, -.63 + y * .035), (.42, y, -.63 + y * .035), .07, "steel_d")
    s(r, (0, .2, -.58), (0, 1.7, -.53), .09, "steel_l")
    boxes(r, [(.2, .22, .3, x, .36, -.47, 0) for x in (-.3, .3)], "iron")
    tub(r, 0, .155, -1.2, "teal", "fish", 4, .8, .62, .28, 4)
    b(r, (.2, .2, .08), (.4, .95, -.4), "buoy_w", bevel=0)
    col(r, "Body", (1.25, 1.6, 2.0), (0, .8, .3))
    col(r, "Fork", (.9, .45, 1.1), (0, .22, -1.2))


@model("Prop_HandCart", (1.31, 1.29, 1.97), 800)
def handcart(r):
    """Market cart with somebody's whole move on it."""
    b(r, (.95, .08, 1.35), (0, .5, 0), "wood_d wood wood_l", bevel=0)
    for e in (-1, 1):
        b(r, (.05, .2, 1.35), (e * .46, .62, 0), "teal", bevel=0)
        c(r, .36, .07, (e * .56, .36, .1), "wood_d", 12, "x")
        c(r, .29, .085, (e * .56, .36, .1), "wood_l", 12, "x")
        c(r, .08, .13, (e * .57, .36, .1), "iron", 7, "x")
        for i in range(3):
            q = bev.grp("set", r, (e * .604, .36, .1), rot=(60 * i, 0, 0))
            bx(q, (.02, .56, .05), (0, 0, 0), "wood_d")
        s(r, (e * .38, .48, -.6), (e * .34, .75, -1.25), .06, "wood_d")
        s(r, (e * .36, .5, -.5), (e * .36, 0, -.56), .06, "wood_d")
    axle(c(r, .035, 1.1, (0, .36, .1), "iron", 6, "x"))
    s(r, (-.42, .75, -1.25), (.42, .75, -1.25), .06, "wood_l")
    b(r, (.8, .2, .9), (0, .64, .1), "canvas_d cloth_w cloth_w", bevel=.05)                 # mattress
    b(r, (.55, .4, .36), (-.1, .93, .3), "leather_d leather leather", bevel=.03, rot_y=9)
    boxes(put(r, -.1, .3, 9, .73), [(.04, .42, .38, x, 0, 0, 0) for x in (-.16, .16)], "leather_d")
    c(r, .13, .1, (.25, .79, -.15), "teal_l", 8)                                         # a lamp with a shade
    rev(r, [(.0, .02), (.25, .02), (.22, .17), (.45, .1)], (.25, .84, -.15), "brass coral", 8, tone=lambda k, i: 1 if k > 1 else 0)
    rev(r, [(0, .1), (.12, .13), (.13, .1)], (-.24, .74, -.2), "sky", 8)
    ball(r, (-.24, .9, -.2), .06, "fish", 5)
    for z in (-.3, .52):
        tube(r, [(-.48, .7, z), (-.36, .77, z), (.36, .77, z), (.48, .7, z)], .016, "rope", 3)
    col(r, "Body", (1.15, 1.1, 1.4), (0, .55, .05))


@model("Prop_Scooter", (0.75, 1.25, 1.9), 1100)
def scooter(r):
    """Pink, no fuel, a heart on the side box. The keys are still in it."""
    for z in (-.6, .55):
        c(r, .23, .12, (0, .23, z), "rubber", 11, "x")
        c(r, .12, .15, (0, .23, z), "buoy_w", 8, "x")
    prism(r, [(-.32, .2), (.32, .2), (.36, .3), (-.3, .3)], .19, (0, 0, 0), "pink_d pink pink")                       # floor
    prism(r, [(.22, .28), (.86, .4), (.84, .62), (.62, .74), (.2, .7)], .2, (0, 0, 0), "pink_d pink pink", bevel=.05)      # rear
    b(r, (.3, .1, .62), (0, .76, .42), "leather_d leather leather", bevel=.03)
    prism(r, [(-.42, .26), (-.3, .26), (-.42, .92), (-.54, .92)], .23, (0, 0, 0), "pink_d pink pink")                 # shield
    prism(r, [(-.86, .38), (-.66, .5), (-.42, .42), (-.4, .52), (-.64, .6), (-.88, .46)], .11, (0, 0, 0), "pink")          # mudguard
    s(r, (0, .25, -.6), (0, .98, -.46), .07, "steel_d")
    b(r, (.2, .18, .18), (0, 1.0, -.48), "pink_d pink pink", bevel=.03)
    c(r, .075, .04, (0, 1.01, -.58), "white", 9, "z")
    tube(r, [(-.34, 1.04, -.36), (-.14, 1.05, -.46), (.14, 1.05, -.46), (.34, 1.04, -.36)], .025, "steel_l", 5)
    for e in (-1, 1):
        s(r, (e * .24, 1.045, -.41), (e * .36, 1.04, -.35), .055, "rubber")["held"] = True
        s(r, (e * .22, 1.05, -.42), (e * .27, 1.2, -.44), .02, "steel_l")
        c(r, .055, .02, (e * .275, 1.2, -.44), "steel", 7, "z")
        art(r, (e * .2, .5, .52), (e, 0, 0), [heart(0, 0, .09)], "white", .014)
    b(r, (.36, .3, .32), (0, .95, .78), "teal_d teal teal_l", bevel=.03)
    text(r, "PIZZA", (0, .96, .94), (0, 0, 1), .045, "white", .24, .013)
    s(r, (0, .7, .75), (0, .84, .78), .1, "steel_d")
    b(r, (.09, .05, .03), (0, .5, .852), "red", bevel=0)
    s(r, (.1, .24, .1), (.3, .0, .16), .03, "iron")
    s(r, (.14, .44, .6), (.14, .24, 1.0), .07, "steel_l")
    col(r, "Body", (.55, 1.0, 1.65), (0, .5, 0))


def wheelstand(r, x, z, R=.32):
    c(r, R, .08, (x, R, z), "rubber", 12, "x")
    c(r, R * .72, .1, (x, R, z), "buoy_w", 10, "x")
    c(r, R * .22, .13, (x, R, z), "iron", 7, "x")


@model("Prop_FoodCart_A", (2.52, 2.55, 2.03), 1700)
def foodcart_a(r):
    """Noodles. The pot has been simmering since the last night of the harbour."""
    L_ = group(r, "Light_Lamp")
    b(r, (2.0, .82, .95), (0, .72, 0), "red_d red red", bevel=.03)
    boxes(r, [(1.96, .05, .03, 0, y, -.485, 0) for y in (.36, 1.04)] + [(.05, .73, .03, x, .36, -.482, 0) for x in (-.95, -.32, .32, .95)], "hazard")
    b(r, (2.2, .07, 1.2), (0, 1.16, -.06), "wood_d wood_l wood_l", bevel=0)
    for x in (-1.06, 1.06):
        wheelstand(r, x, .15)
    boxes(r, [(.07, .36, .07, x, 0, -.38, 0) for x in (-.85, .85)], "wood_d")
    text(r, "HOT", (0, .72, -.475), FRONT, .15, "hazard", .22, .014)
    art(r, (-.63, .7, -.475), FRONT, [bar(-.14 + i * .14, -.14, -.08 + i * .14, .0, .035) for i in range(3)] + [bar(-.08 + i * .14, .0, -.14 + i * .14, .14, .035) for i in range(3)], "white", .014)
    art(r, (.63, .7, -.475), FRONT, [bar(-.14 + i * .14, -.14, -.08 + i * .14, .0, .035) for i in range(3)] + [bar(-.08 + i * .14, .0, -.14 + i * .14, .14, .035) for i in range(3)], "white", .014)
    for x in (-.97, .97):
        for z in (-.42, .42):
            s(r, (x, 1.15, z), (x, 2.33, z), .06, "wood_d")
    prism(r, [(-.85, 2.12), (-.8, 2.2), (0, 2.52), (.8, 2.2), (.85, 2.12), (0, 2.43)], 1.25, (0, 0, 0), "teal_d teal teal")
    boxes(r, [(2.5, .05, .05, 0, 2.5, 0, 0)], "hazard")
    for i, x in enumerate((-.8, -.27, .27, .8)):
        s(r, (x, 2.2, -.72), (x, 2.06, -.72), .016, "iron")
        rev(L_, [(-.26, .06), (-.2, .11), (-.12, .13), (-.05, .11), (0, .06)], (x, 2.07, -.72), "glow_red", 8)
        c(r, .065, .025, (x, 2.075, -.72), "hazard", 7)
    cooking(r, (-.5, 1.19, .1), .24, .26, "steel_l", False, "salmon")
    s(r, (-.4, 1.4, .1), (-.2, 1.75, -.05), .025, "wood_l")
    for i in range(3):
        rev(r, [(0, .05), (.07, .12), (.075, .1), (.04, .07)], (.15 + i * .28, 1.195, -.38), ("teal", "white", "coral")[i] + " canvas", 8, tone=lambda k, j: 1 if k == 2 else 0)
        for e in (-1, 1):
            s(r, (.15 + i * .28 + e * .012, 1.23, -.38), (.27 + i * .28 + e * .03, 1.4, -.33), .012, "wood_d")
    for i in range(3):
        bottle(r, (.5 + i * .15, 1.195, .3), ("green", "red", "leather")[i], .28, 6, .045)
    crate(r, .1, .28, .4, .2, .3, 5, 1.195, lid=False, bands=1)
    stool(r, -.55, -.98, .5, .17, "red", "steel_d")
    stool(r, .3, -1.0, .5, .17, "red", "steel_d")
    col(r, "Body", (2.2, 1.2, 1.1), (0, .6, -.03))


@model("Prop_FoodCart_B", (2.26, 2.63, 1.94), 1500)
def foodcart_b(r):
    """Ice cream in a harbour full of fish. Three flavours, one of them mackerel."""
    b(r, (1.6, .72, .9), (0, .78, 0), "sky white white", bevel=.06)
    for i, k in enumerate(("pink", "banana", "teal_l")):
        art(r, (0, .56 + i * .1, -.45), FRONT, [rc(0, 0, 1.46, .06)], k, .013)
        art(r, (-.8, .56 + i * .1, 0), LEFT, [rc(0, 0, .76, .06)], k, .013)
    b(r, (1.66, .06, .98), (0, 1.16, 0), "steel_l", bevel=0)
    for x in (-.86, .86):
        wheelstand(r, x, .1, .34)
    boxes(r, [(.06, .44, .06, 0, 0, -.32, 0)], "iron")
    tube(r, [(-.75, .9, .42), (-.78, .95, .78), (.78, .95, .78), (.75, .9, .42)], .03, "pink", 5)
    for i, (x, k) in enumerate(((-.5, "pink"), (-.1, "banana"), (.3, "fish"))):           # tubs with heaped scoops
        c(r, .17, .06, (x, 1.21, .02), "steel_d", 9)
        rev(r, [(0, .155), (.08, .13), (.13, .06), (.14, 0)], (x, 1.235, .02), k, 7)
    pricetag(r, (.3, 1.22, .28), "MACKEREL", w=.44, h=.16, size=.031)
    q = put(r, .64, -.1, 0, 1.155)                                                      # stack of cones
    for i in range(3):
        rev(q, [(.02 + i * .08, .03), (.28 + i * .08, .1)], (0, 0, 0), "straw wood_l", 7, tone=lambda k, j: j % 2)
    # parasol with one scoop too many
    s(r, (.0, 1.15, .36), (0, 2.45, .36), .05, "white")
    rev(r, [(2.02, 1.02), (2.12, 1.0), (2.42, .5), (2.55, 0)], (0, 0, .1), "pink white", 10, tone=lambda k, i: i % 2)
    rev(r, [(2.03, 1.0), (2.4, .5), (2.5, 0)], (0, 0, .1), "blossom_d", 10)
    s(r, (0, 2.45, .36), (0, 2.5, .1), .05, "white")
    ball(r, (0, 2.56, .1), .07, "banana", 6)
    g = put(r, -1.0, -.42, 25)                                                       # a giant cone as a sign
    c(g, .2, .05, (0, .025, 0), "iron", 8)
    rev(g, [(.04, .05), (.75, .22), (.8, .24), (.86, .22)], (0, 0, 0), "straw wood_l", 9, tone=lambda k, j: (j + k) % 2)
    sphere(g, (0, 1.0, 0), .23, "pink", 8)
    sphere(g, (0, 1.29, 0), .18, "banana", 8)
    ball(g, (0, 1.49, 0), .055, "poppy", 6)
    col(r, "Body", (1.8, 1.2, 1.0), (0, .6, 0))
    col(r, "Cone", (.4, 1.4, .4), (-1.0, .7, -.42))


@model("Prop_Jukebox", (1.04, 1.72, 0.75), 1000)
def jukebox(r):
    """Plays one song. Everybody hates it and everybody knows the words."""
    N = group(r, "Light_Neon")
    arch_ = lambda w, h: [(-w, 0), (w, 0), (w, h - w)] + [(math.cos(a) * w, h - w + math.sin(a) * w) for a in (math.pi * k / 8 for k in range(1, 8))] + [(-w, h - w)]
    prismz(r, [(x, y + .02) for x, y in arch_(.5, 1.7)], -.24, .34, "leather_d leather", tone=lambda i: 1 if i % 2 else 0)
    def ring(w0, h0, w1, h1, z, key, g):
        A, B = (a[1:] + a[:1] for a in (arch_(w0, h0), arch_(w1, h1)))
        for p, q, p1, q1 in zip(A, A[1:], B, B[1:]):
            skin(g, [([(p[0], p[1] + .02, z), (q[0], q[1] + .02, z), (q1[0], q1[1] + .02, z), (p1[0], p1[1] + .02, z)], key, FRONT)])
    ring(.47, 1.67, .405, 1.6, -.255, "glow_pink", N)
    ring(.39, 1.585, .335, 1.53, -.255, "glow_teal", N)
    prismz(r, [(x, y + .92) for x, y in arch_(.31, .62)], -.27, -.2, "glass_d")
    art(r, (0, 1.12, -.27), FRONT, [[(-.2, -.12), (-.1, -.12), (.1, .28), (0, .28)]], "glass", .013)
    c(N, .15, .02, (0, 1.2, -.29), "glow_amber", 12, "z")
    c(r, .05, .03, (0, 1.2, -.3), "red", 8, "z")
    b(r, (.62, .12, .16), (0, .86, -.28), "steel_d steel_l steel_l", bevel=0, rot=(20, 0, 0))
    boxes(r, [(.04, .03, .05, -.24 + i * .08, .9, -.33, i % 3) for i in range(7)], "red white teal")
    boxes(r, [(.035, .62, .03, -.24 + i * .08, .16, -.255, i % 2) for i in range(7)], "brass hazard_d")
    b(r, (.62, .7, .02), (0, .47, -.24), "red_d", bevel=0)
    art(N, (0, .5, -.272), FRONT, [star(0, 0, .13)], "glow_amber", .012)
    boxes(r, [(1.04, .1, .64, 0, 0, .05, 0)], "iron")
    b(r, (.3, .2, .015), (.18, 1.5, -.262), "paper", bevel=0, rot=(0, 0, -7))
    text(bev.grp("set", r, (.18, 1.5, -.2695), rot=(0, 0, -7)), "SORRY", (0, 0, 0), FRONT, .035, "red", .24, .012)
    col(r, "Body", (1.0, 1.7, .6), (0, .85, .05))
    NOTES["Prop_Jukebox"] = "Light_Neon: both arches, the record and the star."


# ================================================================ neon: Light_Neon is all that glows. Board, tubes, a joke.

def neon(g, lines, at, key, rad=.022, k=1.0):
    """Tubes in front of a board that looks to -z. lines: polylines of (x, y), a closed one ends where it starts."""
    x, y, z = at
    for L in lines:
        loop = len(L) > 3 and L[0] == L[-1]
        o = tube(g, [(x + a * k, y + e * k, z) for a, e in (L[:-1] if loop else L)], rad, f"glow_{key}", 4, loop=loop)
        o["held"] = True


def neontext(g, line, at, size, key, rad=.022, gap=1.42):
    n, L = len(line), []
    for i, ch in enumerate(line):
        if ch != " ":
            x = ((i - (n - 1) / 2) * gap - .5) * size
            L += [[(x + x0 * size, (y0 - .8) * size), (x + x1 * size, (y1 - .8) * size)] for x0, y0, x1, y1 in STROKES[ch]]
    neon(g, L, at, key, rad)


def arc(x, y, R, a0, a1, n=8, sq=1.0):
    return [(x + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * R, y + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * R * sq) for i in range(n + 1)]


def ringline(x, y, R, n=10, sq=1.0):
    L = arc(x, y, R, 0, 360, n, sq)
    L[-1] = L[0]
    return L


def board(r, pts, z0, z1, key, rim="iron"):
    prismz(r, pts, z0, z1, f"{key} {rim}")
    o = r.children[-1]
    for i, f in enumerate(o.data.polygons):
        f.material_index = 0 if i >= len(pts) else 1


@model("Prop_NeonSign_A", (1.7, 3.15, 0.68), 1000)
def neon_a(r):
    """Standing: a flamingo, and opening hours that can be discussed."""
    N = group(r, "Light_Neon")
    c(r, .34, .1, (0, .05, 0), "iron", 10)
    for x in (-.55, .55):
        s(r, (x * .3, .08, 0), (x, 1.2, 0), .08, "iron")
    board(r, [(-.85, 1.1), (.85, 1.1), (.85, 1.75), (.7, 1.9), (.7, 2.75), (.35, 3.15), (-.35, 3.15), (-.7, 2.75), (-.7, 1.9), (-.85, 1.75)], -.05, .07, "violet_d", "violet")
    z = -.085
    neontext(N, "OPEN-ISH", (0, 1.42, z), .135, "teal")
    P = [(.2, -.05), (-.12, -.14), (-.3, .02), (-.24, .2), (-.02, .24), (.16, .12), (.12, .34), (-.02, .5), (.02, .68), (.16, .74), (.27, .66), (.3, .54)]
    neon(N, [P], (.0, 2.2, z), "pink", .028)
    neon(N, [[(-.08, -.14), (-.08, -.4), (.04, -.42)], [(-.02, -.12), (.12, -.26), (-.04, -.36)]], (0, 2.2, z), "pink", .02)
    neon(N, [ringline(.17, .65, .02, 5)], (0, 2.2, z), "white", .012)
    neon(N, [arc(-.42, 0, .1, 200, 340, 4), arc(.42, .0, .1, 200, 340, 4), arc(.42, -.17, .1, 200, 340, 4), arc(-.42, -.17, .1, 200, 340, 4)], (0, 2.05, z), "teal", .016)
    b(r, (.3, .26, .16), (0, 1.02, .05), "steel_d", bevel=0)
    col(r, "Body", (1.6, 3.1, .3), (0, 1.55, 0))


@model("Prop_NeonSign_B", (2.2, 1.52, 0.28), 900)
def neon_b(r):
    """On the wall: the tattooist could draw, but."""
    N = group(r, "Light_Neon")
    board(r, [(-1.1, .22), (-.95, 0), (.95, 0), (1.1, .22), (1.1, 1.3), (.95, 1.52), (-.95, 1.52), (-1.1, 1.3)], -.05, .1, "blue_d", "brass")
    z = -.085
    neontext(N, "TATOOS", (0, 1.18, z), .2, "amber", .026)
    neon(N, [[(0, -.2), (.2, .02), (.21, .15), (.12, .22), (0, .12), (-.12, .22), (-.21, .15), (-.2, .02), (0, -.2)]], (-.0, .62, z), "red", .028)
    neon(N, [[(-.42, -.18), (-.2, -.06)], [(.2, .14), (.42, .26)], [(.32, .28), (.42, .26), (.4, .15)], [(-.42, -.18), (-.46, -.1)], [(-.42, -.18), (-.36, -.25)]], (0, .62, z), "white", .018)
    text(N, "NO REFUNDS", (0, .22, -.05), FRONT, .085, "glow_teal", .22, .02)
    boxes(r, [(.1, .1, .08, x, y, .12, 0) for x in (-.8, .8) for y in (.3, 1.2)], "iron")
    NOTES["Prop_NeonSign_B"] = "For a wall: back at z +0.15, lower edge at y 0. Hang it at y 2.4 or higher."


@model("Prop_NeonSign_C", (1.9, 2.85, 0.8), 1000)
def neon_c(r):
    """On legs, for a roof or a yard: the only fish that stayed for a drink."""
    N = group(r, "Light_Neon")
    for x in (-.6, .6):
        for z in (-.05, .55):
            s(r, (x, 0, z), (x, 1.0 if z < 0 else .9, .04), .07, "rust")
        b(r, (.2, .05, .8), (x, .025, .25), "iron", bevel=0)
    s(r, (-.6, .45, 0), (.6, .8, .02), .05, "rust")
    board(r, [(-.95, .7), (.95, .7), (.95, 1.25), (.75, 1.25), (.75, 2.6), (.5, 2.85), (-.5, 2.85), (-.75, 2.6), (-.75, 1.25), (-.95, 1.25)], -.04, .08, "teal_d", "hull_k")
    z = -.075
    neontext(N, "DRY DOCK", (0, .98, z), .148, "pink", .024)
    neon(N, [[(-.5, .55), (.5, .55), (0, 0), (-.5, .55)], [(0, 0), (0, -.45)], [(-.25, -.45), (.25, -.45)]], (0, 2.05, z), "white", .025)
    neon(N, [[(-.36, .4), (-.2, .45), (-.06, .4), (.08, .45), (.22, .4), (.36, .42)]], (0, 2.02, z), "teal", .02)
    neon(N, [[(-.16, .2), (0, .3), (.13, .2), (.24, .29), (.24, .12), (.13, .2), (0, .1), (-.16, .2)]], (-.03, 2.07, z), "amber", .02)
    neon(N, [[(.3, .3), (.52, .75)], ringline(.28, .68, .07, 6)], (0, 1.98, z), "red", .02)
    col(r, "Body", (1.9, 2.8, .3), (0, 1.4, 0))


@model("Prop_NeonSign_D", (2.35, 2.52, 0.6), 1100)
def neon_d(r):
    """Arrow with bulbs. It has pointed at the same wall for thirty years."""
    N = group(r, "Light_Neon")
    b(r, (.9, .12, .6), (.2, .06, 0), "concrete_d concrete concrete_l", bevel=0)
    s(r, (.2, .1, .03), (.2, 1.6, .03), .12, "steel_d")
    A = [(-1.2, 1.75), (-.45, 1.0), (-.45, 1.35), (1.15, 1.35), (1.15, 2.15), (-.45, 2.15), (-.45, 2.5)]
    board(r, A, -.05, .13, "poppy", "hazard")
    z = -.085
    neontext(N, "LOST?", (.38, 1.93, z), .15, "white", .025)
    neontext(N, "GOOD", (.38, 1.59, z), .15, "amber", .025)
    P = [Vector((x, y)) for x, y in A]                                                # bulbs around the rim
    mid = Vector((-.1, 1.75))
    for a, e in zip(P, P[1:] + P[:1]):
        n = max(1, round((e - a).length / .24))
        for i in range(n):
            q = a.lerp(e, (i + .5) / n)
            d = Vector((-(e - a).y, (e - a).x)).normalized()
            q = q + d * (.06 if (mid - q).dot(d) > 0 else -.06)
            o = c(N, .032, .04, (q.x, q.y, -.066), "glow_window", 5, "z")
            o["held"] = True
    gull(r, (.75, 2.15, .04), 60, .95)
    col(r, "Post", (.9, 1.0, .5), (.2, .5, 0))
    col(r, "Body", (2.3, 1.4, .3), (0, 1.8, .04))
    NOTES["Prop_NeonSign_D"] = "The arrow points to -x, mirrored by a turn of 180 degrees it shows its back."


@model("Prop_NeonSign_E", (1.9, 2.2, 0.29), 1000)
def neon_e(r):
    """On the wall: it was a hotel until two letters fell off and somebody made the best of it."""
    N = group(r, "Light_Neon")
    board(r, [(-.95, 0), (.95, 0), (.95, 2.2), (-.95, 2.2)], -.05, .1, "hull_k", "teal")
    z = -.085
    neontext(N, "HOT", (-.0, 1.72, z), .33, "red", .034)
    neontext(N, "EEL", (-.0, .95, z), .33, "teal", .034)
    P = [(-.78, .02), (-.62, .14), (-.44, .1), (-.3, -.04), (-.12, -.08), (.06, .02), (.2, .13), (.38, .11), (.52, 0), (.68, -.02), (.8, .08)]
    neon(N, [P, [(p[0], p[1] - .09 + .006 * abs(i - 5) * (i > 5)) for i, p in enumerate(P)][1:-1], [(-.78, .02), (-.7, -.08), (-.6, .04)]], (0, .33, z), "green", .02)
    neon(N, [ringline(-.64, .055, .022, 5)], (0, .33, z), "white", .012)
    for i in range(3):
        neon(N, [[(0, 0), (.04, .07), (-.03, .13), (.02, .2)]], (-.2 + i * .2, 1.3, z), "amber", .014)
    boxes(r, [(.1, .1, .1, x, y, .12, 0) for x in (-.7, .7) for y in (.3, 1.8)], "iron")
    b(r, (.24, .3, .02), (.72, 2.02, -.075), "rust", bevel=0, rot=(0, 0, 20))
    NOTES["Prop_NeonSign_E"] = "For a wall: back at z +0.17, lower edge at y 0. Hang it at y 2.4 or higher."


@model("Prop_NeonSign_F", (2.24, 3.1, 0.6), 1220)
def neon_f(r):
    """Standing: a crab with a microphone. Two claws, one song."""
    N = group(r, "Light_Neon")
    b(r, (1.5, .16, .6), (0, .08, 0), "concrete_d concrete concrete_l", bevel=.03)
    for x in (-.55, .55):
        s(r, (x, .1, .03), (x, 1.15, .03), .1, "steel_d")
    board(r, [(x * 1.12, 2.1 + y * 1.0) for x, y in (dsc(0, 0, 1.0, 12))], -.05, .09, "pink_d", "banana")
    board(r, [(-1.1, .72), (1.1, .72), (1.1, 1.22), (-1.1, 1.22)], -.11, .06, "violet_d", "banana")
    neontext(N, "CRABAOKE", (0, .97, -.145), .17, "teal", .025)
    z, o = -.085, (0, 2.05)
    neon(N, [ringline(0, 0, .42, 12, .62)], (0, 2.05, z), "red", .032)
    for e in (-1, 1):
        neon(N, [[(e * .12, .25), (e * .14, .42)], ringline(e * .15, .48, .055, 6), [(e * .38, .12), (e * .62, .22), (e * .66, .42)]], (0, 2.05, z), "red", .024)
        neon(N, [[(e * .66, .42), (e * .56, .56), (e * .62, .72), (e * .68, .56), (e * .76, .7), (e * .78, .52), (e * .66, .42)]], (0, 2.05, z), "red", .024)
        neon(N, [[(e * (.36 - i * .07), -.12 - i * .05), (e * (.62 - i * .1), -.2 - i * .06), (e * (.64 - i * .1), -.38 - i * .03)] for i in range(3)], (0, 2.05, z), "red", .018)
    neon(N, [arc(0, .02, .17, 200, 340, 5)], (0, 2.05, z), "white", .02)
    neon(N, [ringline(.42, -.02, .08, 7), [(.47, -.1), (.58, -.3)]], (0, 2.1, z - .03), "amber", .022)
    neon(N, [[(-.86, .12), (-.86, .34), (-.72, .38), (-.72, .16)], ringline(-.9, .12, .04, 5), ringline(-.76, .16, .04, 5)], (0, 2.05, z), "amber", .016)
    col(r, "Body", (2.0, 3.0, .4), (0, 1.5, 0))


# ================================================================ street and yard

@model("Prop_Umbrella", (2.47, 2.62, 2.47), 500)
def umbrella(r):
    """Parasol of a brand of rum nobody remembers, for obvious reasons."""
    rev(r, [(0, .32), (.1, .32), (.14, .1), (.34, .05)], (0, 0, 0), "concrete_w concrete", 9, tone=lambda k, i: i % 2)
    s(r, (0, .1, 0), (0, 2.55, 0), .06, "wood_l")
    q = bev.grp("set", r, (0, 2.0, 0), rot=(5, 0, -4))
    rev(q, [(-.08, 1.24), (.05, 1.22), (.36, .64), (.55, 0)], (0, 0, 0), "coral cream", 12, tone=lambda k, i: i % 2)
    rev(q, [(.035, 1.2), (.34, .63), (.5, 0)], (0, 0, 0), "coral_d", 12)
    for i in range(6):
        a = 2 * math.pi * i / 6
        s(q, polar(.05, a, .1), polar(.85, a, .22), .025, "wood_d")
    ball(q, (0, .57, 0), .05, "coral_d", 6)
    col(r, "Post", (.5, 2.0, .5), (0, 1, 0))
    NOTES["Prop_Umbrella"] = "Head room 1.9 m. Goes with Prop_CafeTable (its table has no hole: put it beside)."


def bistrochair(r, x, z, yaw, key, tilt=None):
    q = bev.grp("set", r, (x, 0, z), rot=tilt, rot_y=yaw)
    c(q, .21, .04, (0, .46, 0), key, 9)
    for a, e in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        s(q, (a * .13, .45, e * .13), (a * .19, 0, e * .19), .032, "iron")
    tube(q, [(-.18, .45, .13), (-.2, .82, .22), (-.1, .93, .25), (.1, .93, .25), (.2, .82, .22), (.18, .45, .13)], .02, key, 4)
    for i in (-1, 0, 1):
        s(q, (i * .08, .46, .17), (i * .08, .92, .25), .022, key)
    return q


@model("Prop_CafeTable", (2.02, 0.98, 0.87), 1000)
def cafetable(r):
    """Two chairs, two cups, one of them still full."""
    rev(r, [(0, .26), (.04, .24), (.07, .05), (.7, .04), (.73, .1)], (0, 0, 0), "iron", 8)
    c(r, .42, .04, (0, .74, 0), "marble" if "marble" in C else "white", 12)
    hoop(r, .425, .016, (0, .74, 0), "brass", 12, 4)
    bistrochair(r, -.78, .05, 88, "teal")
    bistrochair(r, .76, -.1, -70, "teal")
    cup(r, (-.18, .76, -.08), "coral", .05, .08)
    c(r, .041, .01, (-.18, .838, -.08), "leather_d", 7)
    cup(r, (.17, .76, .1), "coral", .05, .08)
    pot(r, (.02, .76, .16), .06, .09, "sky_d sky", 7)
    blooms(r, [(.02, .95, .16)], .06, "hibiscus")
    s(r, (.02, .85, .16), (.02, .95, .16), .014, "leaf")
    flat(r, [(rc(.1, -.16, .2, .13), "paper")], .772)
    col(r, "Body", (.8, .78, .8), (0, .39, 0))


@model("Prop_Bench", (2, 1.05, 0.67), 700)
def bench(r):
    """A bench made of half a rowing boat."""
    P = [(-1.0, .0), (-.92, -.22), (-.55, -.34), (0, -.38), (.55, -.34), (.92, -.22), (1.0, 0)]
    top = [(x, z * 1.0) for x, z in P] + [(1.0, .1), (-1.0, .1)]
    lo = [(x * .84, z * .55) for x, z in P] + [(.84, .1), (-.84, .1)]
    taper(r, lo, .1, top, .4, "teal_d teal", tone=lambda i: 0 if i > 5 else i % 2)
    for x in (-.5, .5):
        b(r, (.14, .14, .5), (x, .07, -.08), "wood_d", bevel=0)
    boxes(r, [(1.7, .04, .13, 0, .4, -.27 + i * .15, i % 2) for i in range(3)], "wood_l wood")
    for i in range(3):
        b(r, (1.86 - .14 * i, .15, .04), (0, .56 + i * .175, .14 + i * .035), ("white", "teal", "white")[i], bevel=0, rot=(11, 0, 0))
    for x in (-.62, .62):
        s(r, (x, .3, .1), (x, 1.04, .26), .055, "wood_d")
    text(bev.grp("set", r, (0, .735, .175), rot=(11, 0, 0)), "LILLY II", (0, 0, -.021), FRONT, .06, "white", .24, .013)
    coil(r, (.66, .44, -.12), .13, .024, layers=2, rings=1, n=8)
    b(r, (.34, .02, .26), (-.45, .455, -.12), "paper", bevel=0, rot_y=14)
    col(r, "Body", (2.0, .8, .6), (0, .4, -.05))


@model("Prop_Bin", (1.14, 1.18, 0.74), 700)
def bin_(r):
    """Full since Thursday. The gulls are happy."""
    rev(r, [(.04, .25), (.1, .28), (.8, .3), (.82, .33), (.88, .33), (.88, .28), (.76, .26)], (0, 0, 0), "teal_d teal hazard iron", 11, tone=lambda k, i: (3 if k > 4 else 2) if k > 2 else i % 2)
    c(r, .27, .06, (0, .8, 0), "black", 9)
    art(r, (0, .5, -.285), FRONT, [[(-.12, 0), (-.04, .06), (.06, .03), (.13, .08), (.11, 0), (.13, -.07), (.06, -.03), (-.04, -.06)]], "white", .02)
    b(r, (.22, .2, .16), (-.1, .92, .05), "paper", bevel=0, rot=(10, 30, 14))
    bottle(r, (.12, .8, -.08), "green", .28)
    fish(r, (.1, .92, .06), .42, 30, "fish fish_d white", 20, 58)
    bev.blob("p", (.24, .2, .2), (.45, .17, .16), ms("black iron iron"), r, seed=4, subdiv=1, jit=.14)
    s(r, (.45, .34, .16), (.47, .44, .16), .07, "iron")
    c(r, .05, .12, (-.42, .05, -.2), "poppy", 7, rot=(90, 30, 0))
    flat(r, [(rc(.3, -.3, .26, .18), "paper"), (rc(-.36, .2, .2, .2), "cream")], .03)
    gull(r, (-.2, .885, -.2), 70, .75)
    col(r, "Body", (.62, .88, .62), (0, .44, 0))


def leafy(p, at, n, L, w, key, seed=1, up=.7, droop=.5):
    """Rosette of folded leaves: banana, palm, agave. One part."""
    g, F, x, y, z = random.Random(seed), [], *at
    ks = key.split()
    for i in range(n):
        a = 2 * math.pi * (i + g.uniform(-.25, .25)) / n
        l_, k = L * g.uniform(.8, 1.1), ks[i % len(ks)]
        d, sd = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        P = [Vector((x, y, z)), Vector((x, y + l_ * up * .7, z)) + d * l_ * .35, Vector((x, y + l_ * (up - droop * .3), z)) + d * l_ * .75, Vector((x, y + l_ * (up - droop), z)) + d * l_]
        W = [w * .25, w, w * .8, 0]
        for (p0, w0), (p1, w1) in zip(zip(P, W), list(zip(P, W))[1:]):
            for e in (-1, 1):
                q = [p0, p1] + ([p1 + sd * e * w1 - Vector((0, w1 * .3, 0))] if w1 else []) + [p0 + sd * e * w0 - Vector((0, w0 * .3, 0))]
                q = [tuple(v) for v in q]
                F += [(q, k, tuple(Vector((0, 1, 0)) + sd * e * .3)), (q, k, tuple(Vector((0, -1, 0)) - sd * e * .3))]
    return skin(p, F, False)


@model("Prop_Planter_A", (1.44, 0.84, 1), 900)
def planter_a(r):
    """Two half oil drums full of hibiscus."""
    for x, z, k, s_ in ((-.38, .05, "rust", 1), (.42, -.06, "teal", 2)):
        rev(r, [(0, .3), (.2, .3), (.21, .32), (.25, .32), (.26, .3), (.42, .3), (.42, .26), (.37, .26)], (x, 0, z), f"{k} {k}_d", 10, tone=lambda q, i: 1 if q in (2, 5) or (i * 3 + q) % 8 == 0 else 0)
        c(r, .265, .04, (x, .37, z), "soil", 9)
        shrub(r, (x, .58, z), (.31, .24, .29), "leaf_d leaf leaf_l", s_)
        g = random.Random(s_)
        blooms(r, [(x + math.cos(a) * .22, .64 + .1 * (i % 2), z + math.sin(a) * .2) for i, a in enumerate((.3, 1.7, 3.0, 4.2, 5.4))] + [(x, .8, z)], .075, ("hibiscus blossom", "orchid pink")[s_ - 1], s_)
    pot(r, (.02, 0, -.42), .13, .2, "coral_d coral", 8)
    leafy(r, (.02, .2, -.42), 7, .24, .03, "leaf_l leaf", 3, .9, .5)
    col(r, "Body", (1.4, .6, .65), (0, .3, 0))


@model("Prop_Planter_B", (2.04, 1.5, 1.65), 1000)
def planter_b(r):
    """Bath tub garden: tomatoes at the tap end."""
    lo, hi = foot(.62, .24, .14), foot(.8, .36, .18)
    taper(r, lo, .14, hi, .6, "steel_l white white", tone=lambda i: 1)
    taper(r, foot(.86, .42, .2), .58, foot(.86, .42, .2), .64, "white white white")
    taper(r, foot(.76, .33, .17), .6, foot(.76, .33, .17), .665, "soil")
    for x in (-.5, .5):
        for z in (-.2, .2):
            s(r, (x, .2, z), (x * 1.1, 0, z * 1.3), .06, "brass")
    tube(r, [(.8, .6, 0), (.8, .85, 0), (.68, .9, 0), (.6, .82, 0)], .03, "brass", 5)
    for z in (-.12, .12):
        c(r, .05, .03, (.8, .74, z), "steel_l", 6)
        s(r, (.8, .72, 0), (.8, .72, z), .03, "brass")
    leafy(r, (-.35, .65, .02), 8, .85, .11, "leaf leaf_l leaf", 5, 1.1, .75)
    for i, (x, z) in enumerate(((.12, -.1), (.42, .1))):
        s(r, (x, .62, z), (x, 1.5, z), .028, "wood_l")
        for j in range(3):
            shrub(r, (x + (-1) ** j * .05, .85 + j * .24, z), (.17 - .03 * j, .13, .16 - .03 * j), "leaf_d leaf leaf", i * 3 + j)
            ball(r, (x + (-1) ** j * .13, .8 + j * .24, z - .14 + .02 * j), .05, "poppy", 5)
    duck(r, (-.68, .64, -.32), -20, 1.0)
    col(r, "Body", (1.7, .66, .84), (0, .33, 0))


@model("Prop_Planter_C", (0.94, 1.91, 0.91), 1000)
def planter_c(r):
    """Tyres and sunflowers. They look at the lighthouse at night."""
    for i in range(3):
        torus(r, (.02 * i, .11 + i * .19, .015 * i), .3, .125, ("rubber iron", "teal teal_d", "rubber iron")[i], 12, 6, tone=lambda q: 1 if q % 3 == 0 else 0)
    c(r, .22, .05, (.04, .58, .03), "soil", 9)
    for i, (x, z, h, tilt) in enumerate(((-.08, .08, 1.75, 40), (.14, .02, 1.45, 48), (.0, -.12, 1.15, 52))):
        X, Z = x * 2.2, z * 2.2
        tube(r, [(x, .55, z), (x * 1.6, .55 + (h - .55) * .6, z * 1.6), (X, h, Z)], .024, "leaf", 4)
        q = bev.grp("set", r, (X, h, Z), rot=(-tilt, 35, 0))
        rev(q, [(-.03, .06), (.0, .25), (.02, .1)], (0, 0, 0), "banana hazard", 12, tone=lambda k, j: j % 2)
        c(q, .115, .06, (0, .015, 0), "leather_d", 9)
        leafy(r, (x * 1.4, .55 + (h - .55) * .4, z * 1.4), 3, .3, .08, "leaf_d leaf", i, .3, .3)
    tuft(r, (.04, .58, .03), 7, .17, .22, "grass grass_d", 4)
    col(r, "Body", (.85, .6, .85), (0, .3, 0))


def pole(r, x, H, key="wood_d", z=0.0):
    s(r, (x, 0, z), (x, H, z), .09, key)
    b(r, (.3, .08, .3), (x, .04, z), "concrete_d concrete_w concrete", bevel=0)


def cloth_flat(r, pts, key, z, marks=()):
    """Piece of cloth, seen from both sides; marks: [(polygon, key)] on the front."""
    skin(r, [([(x, y, z) for x, y in pts], key, (0, 0, e)) for e in (-1, 1)])
    for i, (q, k) in enumerate(marks):
        skin(r, [([(x, y, z + e * .012) for x, y in q], k, (0, 0, e)) for e in (-1, 1)])


@model("Prop_Laundry_A", (4.3, 2.35, 0.51), 900)
def laundry_a(r):
    """Sailor shirts, three of a kind, and one pair of pants with hearts."""
    pole(r, -2, 2.35)
    pole(r, 2, 2.35)
    L = sag((-2, 2.2, 0), (2, 2.2, 0), .2, 12)
    tube(r, L, .014, "rope", 3)
    top = lambda x: 2.2 - .2 * (1 - (x / 2) ** 2) + .01
    for i, x in enumerate((-1.45, -.72)):
        y = top(x)
        P = [(x - .26, y - .02), (x + .26, y - .02), (x + .44, y - .34), (x + .32, y - .4), (x + .24, y - .24), (x + .25, y - .78), (x - .25, y - .76), (x - .24, y - .24), (x - .32, y - .4), (x - .44, y - .34)]
        cloth_flat(r, P, "white", .0, [([(x - .235, y - .3 - j * .13), (x + .235, y - .3 - j * .13), (x + .235, y - .36 - j * .13), (x - .235, y - .36 - j * .13)], ("blue", "red")[i]) for j in range(4)])
    x, y = .1, top(.1)
    cloth_flat(r, [(x - .27, y - .02), (x + .27, y - .02), (x + .3, y - .5), (x + .05, y - .52), (x, y - .3), (x - .05, y - .52), (x - .3, y - .5)], "blossom", 0, [(heart(x + a, y - e, .06), "red") for a, e in ((-.16, .16), (.13, .14), (-.17, .38), (.17, .37))])
    x, y = .92, top(.92)
    cloth_flat(r, [(x - .38, y - .01), (x + .38, y - .05), (x + .37, y - 1.05), (x - .37, y - 1.0)], "sky", 0, [([(x - .372, y - .82), (x + .37, y - .86), (x + .37, y - .94), (x - .37, y - .9)], "white")])
    for i, x in enumerate((1.5, 1.72)):
        y = top(x)
        cloth_flat(r, [(x - .06, y), (x + .06, y), (x + .06, y - .26), (x + .16, y - .34), (x + .13, y - .41), (x, y - .4), (x - .07, y - .3)], ("poppy", "teal")[i], 0)
    boxes(r, [(.03, .09, .04, x, top(x) - .05, 0, i % 2) for i, x in enumerate((-1.66, -1.24, -.93, -.51, -.12, .32, .58, 1.26, 1.5, 1.72))], "wood_l coral")
    q = put(r, -.9, -.02, 12)
    tub(q, 0, 0, 0, "buoy", None, 0, .56, .4, .24)
    cloth_ = bev.blob("p", (.2, .1, .13), (0, .22, 0), ms("cloth_b sky white"), q, seed=3, subdiv=1, jit=.2)
    for e in (-1, 1):
        col(r, "Post", (.16, 2.3, .16), (e * 2, 1.15, 0))
    NOTES["Prop_Laundry_A"] = "Only the posts stop anybody, the washing hangs down to 1.0 m."


@model("Prop_Laundry_B", (4.38, 2.7, 0.35), 900)
def laundry_b(r):
    """The sweater has eight sleeves. Nobody asks who it is for."""
    pole(r, -2, 2.35, "steel_d")
    pole(r, 2, 2.35, "steel_d")
    tube(r, sag((-2, 2.2, 0), (2, 2.2, 0), .16, 12), .014, "rope", 3)
    top = lambda x: 2.2 - .16 * (1 - (x / 2) ** 2) + .01
    x, y = -.75, top(-.75)
    arms = []
    for e in (-1, 1):
        for j in range(4):
            y0 = y - .08 - j * .17
            arms.append([(x + e * .24, y0), (x + e * (.68 - .05 * j), y0 - .26 - .05 * j), (x + e * (.61 - .05 * j), y0 - .35 - .05 * j), (x + e * .24, y0 - .14)])
    cloth_flat(r, [(x - .26, y), (x + .26, y), (x + .27, y - .84), (x - .27, y - .84)], "orchid", 0,
               [([(x - .255, y - a), (x + .255, y - a), (x + .255, y - a - .07), (x - .255, y - a - .07)], "banana") for a in (.12, .36, .6)])
    for a in arms:
        skin(r, [([(px, py, .004) for px, py in a], "orchid", (0, 0, e)) for e in (-1, 1)])
        q0, q1 = a[1], a[2]
        skin(r, [([(q0[0], q0[1], e * .016), (q1[0], q1[1], e * .016), (q1[0] - (q1[0] - a[3][0]) * .14, q1[1] - (q1[1] - a[3][1]) * .14, e * .016), (q0[0] - (q0[0] - a[0][0]) * .12, q0[1] - (q0[1] - a[0][1]) * .12, e * .016)], "banana", (0, 0, e)) for e in (-1, 1)])
    x, y = .55, top(.55)
    cloth_flat(r, [(x - .5, y - .02), (x + .5, y - .02), (x + .48, y - .74), (x - .5, y - .7)], "cloth_w", 0,
               [([(x - .43, y - .11), (x - .02, y - .11), (x - .02, y - .3), (x - .43, y - .3)], "coral"), ([(x + .05, y - .38), (x + .42, y - .4), (x + .42, y - .62), (x + .05, y - .6)], "teal")])
    for i, xx in enumerate((1.3, 1.62)):
        y = top(xx)
        cloth_flat(r, [(xx - .12, y), (xx + .12, y), (xx + .11, y - .34), (xx - .12, y - .32)], ("mint", "banana")[i], 0)
    boxes(r, [(.03, .09, .04, xx, top(xx) - .05, 0, i % 2) for i, xx in enumerate((-.97, -.53, .1, 1.0, 1.21, 1.4, 1.53, 1.72))], "wood_l pink")
    gull(r, (2, 2.35, 0), 50, .9)
    for e in (-1, 1):
        col(r, "Post", (.16, 2.3, .16), (e * 2, 1.15, 0))
    NOTES["Prop_Laundry_B"] = "Only the posts stop anybody."


@model("Prop_Hammock", (3.52, 1.65, 0.89), 800)
def hammock(r):
    """Occupied by a book. It is on page nine."""
    for e in (-1, 1):
        s(r, (e * 1.7, 0, 0), (e * 1.6, 1.65, 0), .12, "trunk")
        s(r, (e * 1.15, 0, 0), (e * 1.62, 1.0, 0), .08, "wood_d")
        b(r, (.16, .1, .8), (e * 1.68, .05, 0), "wood_d", bevel=0)
        hoop(r, .085, .025, (e * 1.605, 1.45, 0), "rope", 7, 4)
        for z in (-.3, -.1, .1, .3):
            tube(r, [(e * 1.56, 1.44, 0), (e * 1.08, 1.02, z)], .012, "rope", 3)
        s(r, (e * 1.08, 1.02, -.4), (e * 1.08, 1.02, .4), .045, "wood_l")
    F, n = [], 8
    X = [-1.08 + 2.16 * i / n for i in range(n + 1)]
    Y0 = [.56 + .46 * (x / 1.08) ** 2 for x in X]
    for i in range(n):
        for z0, z1, h0, h1 in ((-.42, -.16, .1, .0), (-.16, .16, 0, 0), (.16, .42, 0, .1)):
            k0, k1 = 1 - (X[i] / 1.08) ** 2, 1 - (X[i + 1] / 1.08) ** 2
            q = [(X[i], Y0[i] + h0 * k0, z0), (X[i + 1], Y0[i + 1] + h0 * k1, z0), (X[i + 1], Y0[i + 1] + h1 * k1, z1), (X[i], Y0[i] + h1 * k0, z1)]
            F += [(q, ("teal", "cream")[i % 2], (0, 1, 0)), ([(a, y - .014, z) for a, y, z in q], ("teal_d", "canvas_d")[i % 2], (0, -1, 0))]
    skin(r, F, False)
    b(r, (.42, .13, .5), (-.72, .85, 0), "coral_d coral coral", bevel=.03, rot=(0, 0, -24))
    b(r, (.24, .05, .32), (.15, .6, .02), "red", bevel=0, rot_y=18)
    b(r, (.2, .02, .28), (.15, .632, .02), "paper", bevel=0, rot_y=18)
    bottle(r, (.35, 0, -.42), "green", .3, label="paper")
    for e in (-1, 1):
        col(r, "Post", (.5, 1.5, .4), (e * 1.5, .75, 0))
    col(r, "Body", (2.4, .8, .7), (0, .4, 0))


@model("Prop_Antenna", (1.16, 3.35, 1.12), 900)
def antenna(r):
    """Wok, forks and hope. Receives one station: weather."""
    for i in range(3):
        a = 2 * math.pi * i / 3 + .5
        s(r, polar(.6, a), (0, .9, 0), .05, "steel_d")
    s(r, (0, .1, 0), (0, 3.2, 0), .06, "steel_l")
    s(r, (-.55, 2.75, 0), (.6, 2.75, 0), .04, "steel")
    for i, x in enumerate((-.5, -.28, .1, .32, .54)):
        L = .5 - .06 * i
        s(r, (x, 2.75, -L), (x, 2.75, L), .03, "steel_l")
    q = bev.grp("set", r, (-.06, 1.9, -.12), rot=(-62, 24, 0))
    rev(q, [(-.02, .1), (.05, .3), (.16, .46), (.17, .43), (.07, .27), (.02, .08)], (0, 0, 0), "iron steel_d steel_l", 12, tone=lambda k, i: 1 if k == 2 else (2 if k > 2 and i % 3 == 0 else (0 if k < 2 else 1)))
    s(q, (0, .02, 0), (0, .36, 0), .03, "steel_l")
    ball(q, (0, .38, 0), .05, "poppy", 6)
    b(r, (.34, .42, .22), (.02, 1.15, -.06), "teal_d teal teal_l", bevel=0)
    art(r, (.02, 1.15, -.17), FRONT, [dsc(-.07, .08, .04, 7), dsc(.07, .08, .04, 7), rc(0, -.08, .24, .1)], "cream", .013)
    c(r, .04, .06, (.02, 1.39, -.06), "glow_red", 6)
    tube(r, [(.03, .98, .0), (.12, .6, .05), (.3, .03, .1), (.6, .03, .3)], .016, "black", 3)
    hoop(r, .09, .02, (0, 3.24, 0), "hazard", 8, 4, "z")
    skin(r, [([(0, 3.15, .0), (.34, 3.08, .05), (.0, 2.98, .0)], "coral", (0, 0, e)) for e in (-1, 1)], False)
    col(r, "Body", (.6, 2, .6), (0, 1, 0))


@model("Prop_WaterTank", (1.6, 3.1, 1.85), 900)
def watertank(r):
    """Rain water, filtered through somebody's good trousers."""
    for x in (-.62, .62):
        for z in (-.62, .62):
            s(r, (x * 1.15, 0, z * 1.15), (x, 1.5, z), .1, "wood_d")
    for e in (-1, 1):
        s(r, (-.7, .3, e * .69), (.65, 1.3, e * .64), .06, "wood")
        s(r, (e * .69, .3, -.7), (e * .64, 1.3, .65), .06, "wood")
    b(r, (1.6, .1, 1.6), (0, 1.54, 0), "wood_d wood wood_l", bevel=0)
    rev(r, [(1.58, .7), (1.85, .72), (1.9, .75), (1.96, .72), (2.3, .72), (2.35, .75), (2.41, .72), (2.8, .72), (2.98, .5), (3.02, .2)], (0, 0, 0), "blue_d blue", 14, tone=lambda k, i: 0 if k in (1, 5) or i % 7 == 3 else 1)
    c(r, .22, .1, (0, 3.05, 0), "iron", 9)
    art(r, (0, 2.12, -.7), FRONT, [[(0, .22), (.1, .02), (.07, -.09), (0, -.13), (-.07, -.09), (-.1, .02)]], "white", .035)
    tube(r, [(-.45, 1.72, -.56), (-.52, 1.7, -.82), (-.52, 1.05, -.84), (-.52, .98, -.92)], .035, "steel_l", 5)
    c(r, .065, .02, (-.52, 1.2, -.9), "poppy", 7, "z")
    s(r, (-.52, 1.2, -.84), (-.52, 1.2, -.91), .025, "iron")
    rev(r, [(0, .12), (.26, .16), (.28, .17), (.24, .14)], (-.5, 0, -.88), "steel steel_l sky_d", 9, tone=lambda k, i: 2 if k > 2 else i % 2)
    c(r, .135, .01, (-.5, .22, -.88), "sky", 9)
    flat(r, [(dsc(-.3, -.72, .28, 9, .7), "sky_d")], .03)
    col(r, "Body", (1.6, 3.0, 1.6), (0, 1.5, 0))


@model("Prop_Grill", (1.73, 1.14, 1.03), 1000)
def grill(r):
    """Half a drum, five sardines, one opinion."""
    E = group(r, "Light_Fire")
    for x in (-.4, .4):
        s(r, (x, .75, 0), (x * 1.1, 0, -.3), .05, "iron")
        s(r, (x, .75, 0), (x * 1.1, 0, .3), .05, "iron")
    n, R = 7, .32
    P = [(math.cos(math.pi + math.pi * i / n) * R, math.sin(math.pi + math.pi * i / n) * R) for i in range(n + 1)]
    v = [(x, .85 + y, z) for x in (-.58, .58) for z, y in P]
    mesh(r, v, [[i, i + 1, n + 2 + i, n + 1 + i] for i in range(n)] + [list(range(n + 1)), list(range(n + 1, 2 * n + 2)), [0, n, 2 * n + 1, n + 1]], "rust rust_d char", [i % 2 for i in range(n)] + [0, 0, 2])
    g = random.Random(2)
    for i in range(12):
        b(E if i % 3 else r, (.1, .06, .1), (-.48 + (i % 6) * .19, .87, -.13 + .26 * (i // 6)), "glow_amber" if i % 3 else "char", bevel=0, rot_y=g.uniform(0, 90))
    boxes(r, [(.02, .018, .66, -.55 + i * .1, .935, 0, 0) for i in range(12)] + [(1.2, .022, .022, 0, .93, z, 0) for z in (-.32, .32)] + [(.03, .11, .03, x, .83, z, 0) for x in (-.55, .55) for z in (-.31, .31)], "steel_d")
    for i in range(4):
        fish(r, (-.36 + i * .22, .965, 0), .48, 90 + g.uniform(-6, 6), ("fish fish_d white", "salmon coral white")[i == 2], 80)
    boxes(r, [(.26, .04, .6, .74, .86, 0, 0)], "wood_l")
    s(r, (.58, .84, 0), (.88, .84, 0), .04, "iron")
    bottle(r, (.76, .88, .16), "banana", .24, 6, .04)
    plate(r, (.75, .885, -.1), "white", .12)
    s(r, (.66, .55, -.31), (.64, 1.02, -.31), .03, "steel_l")
    b(r, (.09, .14, .015), (.64, 1.07, -.31), "steel_l", bevel=0)
    s(r, (.6, .84, -.34), (.6, .84, -.02), .025, "iron")
    crate(r, -.6, .48, .4, .28, .3, 12, lid=False, bands=1)
    col(r, "Body", (1.5, .95, .7), (.05, .47, 0))


@model("Prop_Goal", (3.11, 2.04, 1.09), 900)
def goal(r):
    """Boxtown United against the Welders, 14 to 14 since autumn."""
    for x in (-1.5, 1.5):
        s(r, (x, 0, -.45), (x, 2.0, -.45), .09, "white")
        s(r, (x, 0, .55), (x, 1.96, -.42), .05, "steel_l")
        s(r, (x, .03, -.45), (x, .03, .55), .05, "steel_l")
    s(r, (-1.545, 2.0, -.45), (1.545, 2.0, -.45), .09, "white")
    s(r, (-1.5, .03, .55), (1.5, .03, .55), .05, "steel_l")
    F, w, n = [], .01, 11
    pt = lambda u, t: (-1.5 + 3 * u, 1.96 * (1 - t), -.42 + .97 * t + .05 * math.sin(math.pi * t) * math.sin(math.pi * u))
    nr = Vector((0, .45, .9))
    for i in range(1, n):
        P = [pt(i / n, t / 5) for t in range(6)]
        for a, e in zip(P, P[1:]):
            for q in (-1, 1):
                F.append(([(a[0] - w, a[1], a[2]), (a[0] + w, a[1], a[2]), (e[0] + w, e[1], e[2]), (e[0] - w, e[1], e[2])], "white", tuple(nr * q)))
    for j in range(1, 7):
        t = j / 7
        P = [pt(i / 6, t) for i in range(7)]
        for a, e in zip(P, P[1:]):
            for q in (-1, 1):
                F.append(([(a[0], a[1] - w, a[2] + .008), (e[0], e[1] - w, e[2] + .008), (e[0], e[1] + w, e[2] + .008), (a[0], a[1] + w, a[2] + .008)], "white", tuple(nr * q)))
    skin(r, F)
    sphere(r, (.62, .13, .02), .13, "white iron", 8)
    q = r.children[-1]
    for i, f in enumerate(q.data.polygons):
        f.material_index = 1 if i % 5 == 0 else 0
    b(r, (.7, .26, .02), (-.85, 1.86, -.495), "wood_l", bevel=0, rot=(0, 0, -4))
    text(bev.grp("set", r, (-.85, 1.86, -.505), rot=(0, 0, -4)), "14 - 14", (0, 0, 0), FRONT, .06, "red", .24, .012)
    for x in (-1.5, 1.5):
        col(r, "Post", (.14, 2, 1.0), (x, 1, .05))
    col(r, "Back", (3, .5, .1), (0, .25, .5))


def mural(r, W, H, ground):
    b(r, (W, H, .05), (0, H / 2, 0), ground, bevel=0)
    return lambda polys, key, lay=1: art(r, (0, H / 2, -.025), FRONT, polys, key, .003 + .0105 * lay)


@model("Prop_Mural_A", (3.4, 2.3, 0.1), 500)
def mural_a(r):
    """A whale carries a small town on its back."""
    A = mural(r, 3.4, 2.3, "sky")
    A([[(-1.7, -1.15), (1.7, -1.15), (1.7, -.5), (1.3, -.38), (.9, -.52), (.4, -.36), (-.1, -.52), (-.6, -.38), (-1.1, -.52), (-1.7, -.4)]], "teal")
    A([dsc(1.2, .7, .27, 12)], "banana")
    A([[(-1.35, -.5), (-1.3, -.12), (-1.0, .14), (-.4, .24), (.3, .14), (.85, -.12), (1.1, .02), (1.12, .36), (1.3, .2), (1.55, .3), (1.42, .02), (1.22, -.2), (.9, -.5), (.2, -.72), (-.8, -.74)]], "blue", 2)
    A([[(-1.33, -.44), (-.5, -.48), (.0, -.62), (.2, -.72), (-.8, -.74), (-1.25, -.6)]], "white", 3)
    A([dsc(-.98, -.22, .05, 7)], "white", 3)
    A([[(-.8, .15), (-.52, .15), (-.52, .45), (-.66, .6), (-.8, .45)], [(-.15, .15), (.15, .1), (.15, .5), (0, .66), (-.15, .5)]], "coral", 3)
    A([[(-.48, .2), (-.2, .18), (-.2, .78), (-.34, .95), (-.48, .78)], [(.2, .12), (.42, .05), (.42, .34), (.31, .46), (.2, .34)]], "cream", 3)
    A([rc(-.66, .32, .1, .12), rc(-.34, .62, .1, .12), rc(-.34, .38, .1, .12), rc(0, .36, .1, .12), rc(.31, .23, .08, .1)], "banana", 4)
    A([bar(-1.0, .5, -1.0, .75, .04), bar(-1.0, .75, -1.2, .92, .04), bar(-1.0, .75, -.82, .92, .04)], "white", 3)
    NOTES["Prop_Mural_A"] = "Panel for a wall: painted side to -z, back at z +0.025, lower edge y 0. No collision."


@model("Prop_Mural_B", (3.4, 2.3, 0.1), 600)
def mural_b(r):
    """The gull as an emperor. The gulls had it painted."""
    A = mural(r, 3.4, 2.3, "pink_d")
    A([[(math.cos(a - .13) * 2.4, -.2 + math.sin(a - .13) * 2.4), (math.cos(a + .13) * 2.4, -.2 + math.sin(a + .13) * 2.4), (0, -.2)] for a in ()] or [[(0, -.2), (x0, y0), (x1, y1)] for x0, y0, x1, y1 in ((-1.7, .1, -1.7, .7), (-1.5, 1.15, -.8, 1.15), (-.3, 1.15, .3, 1.15), (.8, 1.15, 1.5, 1.15), (1.7, .7, 1.7, .1), (1.7, -.5, 1.7, -1.0), (-1.7, -1.0, -1.7, -.5))], "coral")
    A([[(-.95, -1.15), (-.85, -.55), (-.5, -.3), (-.42, .3), (-.2, .62), (.15, .68), (.42, .48), (.46, .1), (.4, -.2), (.75, -.45), (.95, -1.15)]], "white", 2)
    A([[(-.95, -1.15), (-.85, -.55), (-.55, -.34), (-.3, -1.15)], [(.95, -1.15), (.75, -.45), (.52, -.3), (.35, -1.15)]], "poppy", 3)
    A([[(.4, .38), (.98, .16), (.95, .02), (.42, .1)]], "hazard", 3)
    A([bar(.55, .17, .95, .1, .025)], "iron", 4)
    A([dsc(.14, .32, .1, 9)], "banana", 3)
    A([dsc(.17, .32, .05, 7), bar(-.02, .46, .3, .42, .045)], "black", 4)
    A([[(-.3, .6), (-.36, 1.02), (-.14, .82), (0, 1.1), (.12, .82), (.36, 1.0), (.28, .62)]], "banana", 3)
    A([dsc(-.36, 1.02, .05, 6), dsc(0, 1.1, .05, 6), dsc(.36, 1.0, .05, 6)], "teal", 4)
    text(r, "MINE", (-1.15, .28, -.025), FRONT, .15, "white", .24, .0345)
    text(r, "MINE", (1.2, -.62, -.025), FRONT, .13, "white", .24, .0345)
    text(r, "MINE", (1.18, .72, -.025), FRONT, .1, "white", .24, .0345)
    NOTES["Prop_Mural_B"] = NOTES["Prop_Mural_A"]


@model("Prop_Mural_C", (3.4, 2.3, 0.14), 600)
def mural_c(r):
    """An octopus at the accordion, under the moon."""
    A = mural(r, 3.4, 2.3, "blue_d")
    A([dsc(-1.1, .62, .3, 12)], "banana")
    A([dsc(-.98, .7, .26, 12)], "blue_d", 2)
    A([star(1.2, .8, .1, .4, 4), star(.75, .95, .06, .4, 4), star(-.3, .9, .07, .4, 4), star(-1.5, .1, .06, .4, 4), star(1.45, .3, .06, .4, 4)], "white")
    P = []
    for e in (-1, 1):
        for x0, L in ((.12, [(.2, -.55), (.45, -.95), (.75, -1.0)]), (.26, [(.5, -.45), (.9, -.75), (1.2, -.7), (1.3, -.5)]), (.32, [(.7, -.18), (1.15, -.3), (1.4, -.1), (1.3, .12)])):
            q = [(e * x0, -.15)] + [(e * a, y) for a, y in L]
            for i, (a, c_) in enumerate(zip(q, q[1:])):
                P.append(bar(*a, *c_, .15 - .028 * i, .03))
    for i, p in enumerate(P):
        A([p], "orchid", 1 + (i % 4) * .9)
    A([[(-.42, -.2), (-.38, .1), (-.5, .4), (-.36, .74), (0, .88), (.36, .74), (.5, .4), (.38, .1), (.42, -.2)]], "orchid", 5)
    A([dsc(-.17, .34, .1, 9), dsc(.17, .34, .1, 9)], "white", 6)
    A([dsc(-.15, .32, .045, 7), dsc(.15, .32, .045, 7)], "black", 7)
    A([rc(0, -.3, .72, .44)], "cream", 6)
    A([rc(-.27, -.3, .16, .5), rc(.27, -.3, .16, .5)] , "poppy", 7)
    A([rc(-.13 + i * .087, -.3, .022, .44) for i in range(4)], "iron", 7)
    A([dsc(.27, -.45 + i * .1, .025, 6) for i in range(4)] + [dsc(-.27, -.45 + i * .1, .025, 6) for i in range(4)], "white", 8)
    A([dsc(.75, .42, .06, 6), bar(.8, .44, .8, .72, .03), bar(.8, .72, .95, .66, .04), dsc(-.8, .1, .06, 6), bar(-.75, .12, -.75, .4, .03)], "teal_l", 1)
    NOTES["Prop_Mural_C"] = NOTES["Prop_Mural_A"]


def tin(p, x, y, z, R=.09, h=.13, key="steel_l", label="teal", n=8, rot=None):
    q = bev.grp("set", p, (x, y, z), rot=rot)
    rev(q, [(0, R), (.18 * h, R * 1.03), (.82 * h, R * 1.03), (h, R)], (0, 0, 0), f"{key} {label}", n, tone=lambda k, i: 1 if k == 1 else 0)
    return q


@model("Prop_Cans_A", (1.67, 1.05, 1.08), 1300)
def cans_a(r):
    """Three Sardines, family size. The pyramid is load bearing, please do not buy."""
    ks = ("teal", "poppy", "banana")
    for j in range(4):
        n = 4 - j
        for i in range(n):
            for q in range(max(1, 3 - j)):
                tin(r, (i - (n - 1) / 2) * .3, j * .262, (q - (max(1, 3 - j) - 1) / 2) * .3, .14, .26, "steel_l", ks[(i + j + q) % 3], 7)
    for x, z, a in ((-.66, -.42, 20), (.6, -.5, 75)):
        tin(r, x, .14, z, .14, .26, "steel_l", "teal", 9, (90, a, 0))
    q = put(r, 0, -.44, 0, 0)
    for k in range(2):
        art(q, (.15 - .3 * k, .13, 0), FRONT, [[(-.07, 0), (-.02, .035), (.04, .015), (.08, .045), (.065, 0), (.08, -.04), (.04, -.015), (-.02, -.035)]], "white", .012)
    col(r, "Body", (1.2, 1.0, .85), (0, .5, 0))


@model("Prop_Cans_B", (1.95, 0.73, 1.29), 900)
def cans_b(r):
    """Advertising tin, two people long. Three sardines under a blanket."""
    lo = foot(.85, .5, .28)
    taper(r, lo, 0, lo, .36, "poppy_d poppy", tone=lambda i: 1)
    taper(r, foot(.89, .54, .3), .33, foot(.89, .54, .3), .39, "steel_l")
    taper(r, foot(.8, .45, .25), .37, foot(.8, .45, .25), .402, "banana_d banana")
    for i in range(3):
        q = put(r, -.02, -.26 + i * .26, 0, .43)
        fish(q, (0, 0, 0), 1.35, 0, "fish fish_d white", 78)
    b(r, (.62, .1, .78), (.42, .47, 0), "sky white sky", bevel=.03)
    b(r, (.16, .12, .8), (.16, .48, 0), "white", bevel=0)
    F = []                                                                           # the lid, rolled up
    P = [(-.8, .37), (-.98, .46), (-1.06, .58), (-1.02, .7), (-.92, .72), (-.86, .64), (-.92, .58)]
    for (x0, y0), (x1, y1) in zip(P, P[1:]):
        for e in (-1, 1):
            F.append(([(x0, y0, -.4), (x1, y1, -.4), (x1, y1, .4), (x0, y0, .4)], "steel_l" if e > 0 else "steel", ((y0 - y1) * e, (x1 - x0) * e, 0)))
    skin(r, F, False)
    tube(r, [(-.93, .62, -.55), (-.93, .62, .5)], .034, "iron", 4)["held"] = True
    hoop(r, .1, .02, (-.93, .62, -.635), "iron", 8, 4, "x")
    text(r, "THREE SARDINES", (0, .17, -.5), FRONT, .062, "white", .24, .013)
    col(r, "Body", (1.75, .5, 1.05), (0, .25, 0))


# ================================================================ shipyard and work

@model("Prop_Weld", (2, 1.44, 1.06), 1000)
def weld(r):
    """Gas bottles on a trolley, and a piece of ship that was nearly finished."""
    q = put(r, -.5, .15, 0)
    b(q, (.72, .05, .4), (0, .16, 0), "iron", bevel=0)
    for e in (-1, 1):
        c(q, .16, .06, (e * .4, .16, .12), "rubber", 10, "x")
        tube(q, [(e * .3, .16, .18), (e * .3, 1.2, .2), (e * .3, 1.34, .32)], .022, "iron", 4)
    s(q, (-.3, 1.34, .32), (.3, 1.34, .32), .05, "rubber")
    s(q, (-.3, .8, .19), (.3, .8, .19), .04, "iron")
    for x, k in ((-.17, "red"), (.17, "blue")):
        rev(q, [(.18, .14), (1.15, .14), (1.28, .08), (1.32, .045), (1.4, .045)], (x, 0, 0), f"{k} {k}_d", 9, tone=lambda k_, i: 1 if i % 4 == 0 else 0)
        c(q, .06, .03, (x, 1.42, 0), "brass", 7)
        c(q, .05, .03, (x, 1.36, -.075), "white", 8, "z")
        s(q, (x, 1.36, 0), (x, 1.36, -.07), .03, "brass")
    tube(r, [(-.67, 1.36, .1), (-.6, 1.0, -.15), (-.45, .3, -.35), (-.2, .025, -.45), (.2, .025, -.52), (.42, .1, -.3), (.42, .5, -.12)], .018, "red", 4)
    tube(r, [(-.33, 1.36, .1), (-.35, .9, -.12), (-.25, .25, -.28), (-.05, .025, -.36), (.25, .025, -.44), (.46, .1, -.25), (.46, .5, -.1)], .018, "blue", 4)
    for x in (.3, .82):                                                              # trestle with a plate on it
        s(r, (x, .55, .1), (x, 0, -.18), .06, "wood_d")
        s(r, (x, .55, .1), (x, 0, .38), .06, "wood_d")
    b(r, (.86, .06, .7), (.56, .58, .1), "steel_d rust steel", bevel=0)
    b(r, (.8, .34, .05), (.56, .76, .22), "rust_d hull hull", bevel=0)
    flat(r, [([(.2 + i * .12, .165), (.29 + i * .12, .165), (.3 + i * .12, .19), (.19 + i * .12, .19)], "steel_l") for i in range(6)], .625)
    s(r, (.44, .5, -.11), (.44, .69, .0), .04, "brass")
    s(r, (.44, .68, .0), (.47, .66, .1), .025, "brass")
    q = bev.grp("set", r, (.78, .61, -.12), rot=(-70, 25, 0))                           # the mask
    taper(q, foot(.13, .08, .04), 0, foot(.15, .1, .05), .3, "iron")
    art(q, (0, .2, -.095), FRONT, [rc(0, 0, .16, .09)], "glass", .015)
    crate(r, .85, -.38, .34, .26, .26, 14, lid=False, bands=1)
    col(r, "Body", (.85, 1.35, .55), (-.5, .67, .15))
    col(r, "Body", (.95, .85, .75), (.56, .42, .1))


@model("Prop_Scaffold_4", (4, 4, 1.42), 900, middle=False, centre=False)
def scaffold(r):
    """Four metres of scaffold, two floors, one lunch."""
    for x in (-1, 1):
        for z in (-.6, .6):
            s(r, (x, .03, z), (x, 4.0, z), .06, ("steel_l", "steel")[z > 0])
            b(r, (.22, .05, .22), (x, .025, z), "wood_d", bevel=0)
        for y in (2.0, 3.86):
            s(r, (x, y - .1, -.68), (x, y - .1, .68), .055, "steel_d")
    for z in (-.6, .6):
        for y in (1.86, 2.95, 3.72):
            if y > 2 and z < 0 and y < 3:
                continue
            s(r, (-2, y + .02, z * 1.09), (2, y + .02, z * 1.09), .05, "steel")["held"] = True
    s(r, (-1, .1, .66), (1, 1.85, .66), .045, "hazard")
    s(r, (1, 2.05, .66), (-1, 3.7, .66), .045, "hazard")
    boxes(r, [(1.985, .05, .28, -1 + 2 * (i % 2), 1.95 + .0 * i, -.45 + .3 * (i // 2), (i + i // 2) % 2) for i in range(8)], "wood wood_l")
    boxes(r, [(1.985, .05, .28, -1, 3.8, -.45 + .3 * i, i % 2) for i in range(4)] + [(1.985, .05, .28, 1, 3.8, -.45 + .3 * i, (i + 1) % 2) for i in range(1, 4)], "wood_l wood")
    boxes(r, [(3.98, .15, .03, 0, 2.0, -.63, 0)], "hazard_d")
    b(r, (.3, .2, .2), (.4, 2.1, .1), "poppy_d poppy poppy", bevel=.02)
    cup(r, (.75, 2.0, -.1), "white")
    q = put(r, -1.55, -.3, 10, 2.0)
    rev(q, [(0, .12), (.24, .15), (.26, .16), (.2, .13)], (0, 0, 0), "steel hull", 8, tone=lambda k, i: 1 if k > 2 else 0)
    c(q, .13, .01, (0, .2, 0), "hull", 8)
    for x in (-1, 1):
        for z in (-.6, .6):
            col(r, "Post", (.16, 4, .16), (x, 2, z))
    NOTES["Prop_Scaffold_4"] = "Along x, joins itself every 4 m (posts at x -1 and 1). For the eye only, the floors at 2.0 and 3.85 carry nobody. Below it 1.1 m wide and 1.8 m high."


@model("Prop_Timber", (3.85, 1.02, 1.46), 700)
def timber(r):
    """Ship's timber, seasoned since the last order."""
    g = random.Random(4)
    for x in (-1.2, 1.2):
        b(r, (.14, .12, 1.25), (x, .06, 0), "wood_d", bevel=0)
    for j in range(3):
        n = (4, 4, 2)[j]
        for i in range(n):
            L = 3.8 - g.uniform(0, .35)
            z = (i - (n - 1) / 2) * .3 + (0 if j < 2 else -.12)
            y = .12 + j * .31
            o = b(r, (L, .25, .27), (g.uniform(-.08, .08), y + .125, z), ("wood", "wood_l", "deck")[g.randrange(3)] + " straw", bevel=0, tone=lambda f: 1 if abs(f.normal.x) > .9 else 0)
        if j < 2:
            for x in (-1.2, 1.2):
                b(r, (.1, .08, 1.2 if j == 0 else 1.0), (x, y + .28, 0), "wood_d", bevel=0)
    log(r, (-1.7, .13, -.66), (1.5, .13, -.72), .12, "trunk wood_l", 8)
    art(r, (.4, .56, -.585), FRONT, [rc(0, 0, .02, .2), rc(.4, 0, .02, .2)], "white", .012)
    q = bev.grp("set", r, (.6, .98, -.05), rot=(0, 25, 0))                              # saw
    skin(q, [([(-.35, .01, -.05), (.25, .01, -.09), (.25, .01, .09), (-.35, .01, .03)], "steel_l", (0, 1, 0))])
    b(q, (.18, .04, .2), (.32, .02, 0), "red", bevel=0)
    col(r, "Body", (3.8, .95, 1.3), (0, .47, -.05))


@model("Prop_Fence_4", (4, 2.12, 0.37), 700, middle=False, centre=False)
def fence(r):
    """Everything flat that floated by: hull plates, a door, a hatch, half a sign."""
    for x in (-1, 1):
        s(r, (x, 0, .1), (x, 2.12, .1), .12, "wood_d")
    for y in (.45, 1.65):
        s(r, (-2, y, .03), (2, y, .03), .07, "wood_d")["held"] = True
    def sheet(x0, x1, h, key, dark, z=0.0, step=.13):                                 # corrugated: one zigzag part
        F, n = [], max(2, round((x1 - x0) / step))
        for i in range(n):
            a, e = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
            za, ze = (z - .02 - .035 * (i % 2)), (z - .02 - .035 * ((i + 1) % 2))
            q = [(a, .05, za), (e, .05, ze), (e, h, ze), (a, h, za)]
            F += [(q, key if i % 2 else dark, (0, 0, -1)), (q, dark, (0, 0, 1))]
        skin(r, F, True)
    sheet(-2, -1.12, 2.0, "teal", "teal_d")
    sheet(.28, 1.05, 1.86, "hull", "hull_d")
    sheet(1.05, 2, 2.05, "sky", "sky_d")
    b(r, (.86, 1.98, .05), (-.66, 1.03, -.03), "banana_d banana banana", bevel=0)          # a cabin door
    art(r, (-.66, 1.03, -.055), FRONT, [rc(0, -.48, .62, .7)], "banana_d", .012)
    c(r, .2, .03, (-.66, 1.5, -.06), "brass", 12, "z")
    c(r, .15, .02, (-.66, 1.5, -.08), "glass_d", 12, "z")
    ball(r, (-.33, .98, -.075), .035, "brass", 6)
    boxes(r, [(.2, h, .035, -.12 + i * .21, .04, -.02, i % 2) for i, h in enumerate((1.75, 1.92))], "wood_l wood")
    b(r, (.95, .3, .046), (1.32, 1.35, -.077), "white", bevel=0, rot=(0, 0, 6))
    text(bev.grp("set", r, (1.32, 1.35, -.1), rot=(0, 0, 6)), "KEEP OU", (.0, 0, 0), FRONT, .078, "red", .24, .012)
    streak(r, (-1.6, 1.7, -.055), .3, .7, "rust", "z", -1, .014)
    streak(r, (.6, 1.6, -.055), .25, .6, "rust_d", "z", -1, .014)
    turf(r, [(-1.7 + i * .42, (-.12, .1)[i % 2]) for i in range(9)], 5, n=2, h=(.12, .3))
    col(r, "Body", (4, 2.0, .2), (0, 1, .02))
    NOTES["Prop_Fence_4"] = "Along x, joins itself every 4 m. Front to -z."


@model("Prop_Barrier", (2.22, 0.95, 0.95), 500)
def barrier(r):
    """Concrete, and a mermaid's phone number."""
    P = [(-.32, 0), (.32, 0), (.32, .1), (.15, .36), (.11, .86), (-.11, .86), (-.15, .36), (-.32, .1)]
    prism(r, P, 1.1, (0, 0, 0), "concrete_d concrete concrete_l")
    n = Vector((0, .08, -1)).normalized()
    art(r, (0, .61, -.13), tuple(n), [[(-1.05 + i * .3, -.17), (-.9 + i * .3, -.17), (-.78 + i * .3, .17), (-.93 + i * .3, .17)] for i in range(7)], "poppy", .013)
    text(r, "CALL ME", (-.42, .2, -.245), (0, .55, -.85), .07, "teal", .24, .013)
    text(r, "555 FISH", (.5, .2, -.245), (0, .55, -.85), .07, "teal", .24, .013)
    for x in (-.7, .7):
        hoop(r, .07, .018, (x, .87, 0), "rust", 7, 4, "z")
    c(r, .05, .09, (.2, .905, 0), "glow_amber", 7)
    c(r, .07, .03, (.2, .87, 0), "iron", 7)
    lumps(r, [(1.05, 0, -.38), (-.95, 0, .4)], "concrete concrete_w", 3, (.1, .16))
    col(r, "Body", (2.2, .88, .55), (0, .44, 0))


@model("Prop_Sandbags", (3.1, 1.75, 1.27), 1100)
def sandbags(r):
    """Curved, with a flag made of a tea towel."""
    g = random.Random(6)
    for j in range(4):
        n = 6 if j < 3 else 3
        for i in range(n):
            a = math.radians(200 + (140 / 5.5) * (i + (.5 if j % 2 else 0) + (1.2 if j == 3 else 0)))
            if a > math.radians(345):
                continue
            bag(r, math.cos(a) * 1.35, j * .205, math.sin(a) * 1.0 + .55, -math.degrees(a) + 90 + g.uniform(-5, 5), .7, .42, .235, g.choice(("canvas", "canvas_d", "cream", "canvas")))
    s(r, (.95, .1, -.05), (1.0, 1.75, -.05), .04, "wood_l")
    cloth_flat(r, [(1.0, 1.72), (1.5, 1.66), (1.48, 1.34), (.99, 1.38)], "white", -.05, [([(1.0 + i * .16, 1.715 - i * .02), (1.07 + i * .16, 1.705 - i * .02), (1.06 + i * .16, 1.37 - i * .012), (.995 + i * .16, 1.378 - i * .012)], "sky") for i in range(3)])
    cup(r, (.0, .82, -.42), "teal")
    col(r, "Front", (2.0, .8, .5), (0, .4, -.38))
    col(r, "Side", (.55, .6, .7), (-1.15, .3, .1))
    col(r, "Side", (.55, .6, .7), (1.15, .3, .1))
    NOTES["Prop_Sandbags"] = "Cover towards -z, open to +z."


# ================================================================ signs, beach, landmark

@model("Prop_Signs_A", (1.78, 3.22, 0.8), 700)
def signs_a(r):
    """Sign post for people who are lost at sea on land."""
    s(r, (0, 0, 0), (0, 2.85, 0), .12, "wood_d")
    heap(r, .34, .16, "concrete concrete_w", 5, 8, 2)
    for i, (t, y, sg, k, ink) in enumerate((("SEA", 2.55, 1, "teal", "white"), ("MORE SEA", 2.2, -1, "sky", "blue_d"), ("SOUP", 1.85, 1, "coral", "white"), ("HOME ?", 1.5, -1, "banana", "iron"))):
        q = put(r, 0, 0, (14, -10, 24, 8)[i])
        w = .5 + .075 * len(t)
        prismz(q, [(-sg * .22, y - .13), (sg * (w - .17), y - .13), (sg * w, y), (sg * (w - .17), y + .13), (-sg * .22, y + .13)], -.105, -.065, k)
        text(q, t, (sg * (w - .3) / 2 + sg * .02, y, -.105), FRONT, .078 if len(t) < 7 else .066, ink, .24, .013)
    gull(r, (0, 2.85, 0), 20, .95, 30)
    turf(r, [(-.3, -.2), (.32, .1), (.05, .36)], 2, n=2)
    col(r, "Post", (.35, 2.6, .35), (0, 1.3, 0))


@model("Prop_Signs_B", (2.6, 2.46, 0.46), 1000)
def signs_b(r):
    """Departures. The last line was corrected by hand."""
    for x in (-1.1, 1.1):
        s(r, (x, 0, .06), (x, 2.4, .06), .12, "teal_d")
        b(r, (.34, .14, .34), (x, .07, .06), "concrete_d concrete concrete_l", bevel=0)
    b(r, (2.4, 1.5, .08), (0, 1.5, 0), "hull_k", bevel=0)
    prism(r, [(-.16, 2.33), (.3, 2.4), (.3, 2.46), (-.16, 2.39)], 1.3, (0, 0, 0), "teal_d teal teal_l")
    b(r, (2.3, .3, .03), (0, 2.06, -.05), "hazard", bevel=0)
    text(r, "DEPARTURES", (0, 2.06, -.065), FRONT, .095, "iron", .24, .013)
    for i, (n, w, k) in enumerate((("06.00 HALDEN", "LATE", "coral"), ("07.30 QUEEN", "STUCK", "coral"), ("09.00 FERRY", "SANK", "coral"), ("NOON", "LUNCH", "teal_l"))):
        y = 1.72 - i * .25
        art(r, (0, y, -.04), FRONT, [rc(0, 0, 2.26, .2)], "iron", .012)
        text(r, n, (-.34, y, -.04), FRONT, .055, "white", .22, .0235)
        text(r, w, (.82, y, -.04), FRONT, .062, k, .26, .0235)
    b(r, (.34, .42, .015), (-.9, .92, -.05), "paper", bevel=0, rot=(0, 0, 7))
    text(bev.grp("set", r, (-.9, .95, -.0575), rot=(0, 0, 7)), "LOST", (0, .1, 0), FRONT, .038, "red", .24, .012)
    text(bev.grp("set", r, (-.9, .95, -.0575), rot=(0, 0, 7)), "PENGUIN", (0, -.02, 0), FRONT, .026, "iron", .24, .012)
    text(bev.grp("set", r, (-.9, .95, -.0575), rot=(0, 0, 7)), "SMALL", (0, -.12, 0), FRONT, .026, "iron", .24, .012)
    col(r, "Body", (2.4, 2.3, .25), (0, 1.15, .03))


@model("Prop_Signs_C", (1.27, 1.24, 0.87), 500)
def signs_c(r):
    """Folding board of a kitchen without surprises."""
    for e in (-1, 1):
        q = bev.grp("set", r, (0, 1.22, e * .03), rot=(e * -14, 0, 0))
        b(q, (.8, 1.16, .035), (0, -.62, 0), "hull_k", bevel=0)
        boxes(q, [(.07, 1.26, .05, x, -1.25, 0, 0) for x in (-.4, .4)] + [(.74, .06, .05, 0, y, 0, 0) for y in (-.09, -1.18)], "wood_l")
        if e < 0:
            for i, (t, k, s_) in enumerate((("TODAY", "banana", .068), ("SOUP", "white", .085), ("TOMORROW", "banana", .052), ("SOUP", "white", .085))):
                text(q, t, (0, -.27 - i * .235, -.0175), FRONT, s_, k, .22, .013)
    s(r, (-.36, .45, -.2), (-.36, .45, .2), .02, "iron")
    fish(r, (.55, .03, -.35), .36, 40, "fish fish_d white", 85)
    c(r, .04, .03, (-.5, .015, -.3), "white", 6)
    col(r, "Body", (.85, 1.2, .5), (0, .6, 0))


@model("Prop_LifeRing", (.89, .22, .89), 420)
def lifering_(r):
    """Lies flat, swims flat."""
    lifering(r, (0, .115, 0), .42)
    NOTES["Prop_LifeRing"] = "Lying. Upright on a wall: turn by 90 degrees around x. No collision."


@model("Prop_Campfire", (2.2, 0.86, 1.6), 1300)
def campfire(r):
    """Drift wood fire with fish on sticks. One marshmallow, very old."""
    L_ = group(r, "Light_Fire")
    splat(r, 0, 0, .62, "char", .025, 4, 11)
    g = random.Random(7)
    for i in range(10):
        a = 2 * math.pi * i / 10
        bev.blob("p", (.13, .1, .12), polar(.55, a, .06), ms("concrete_d concrete_w concrete"), r, seed=i, subdiv=1, jit=.18)
    for i in range(5):
        a = 2 * math.pi * i / 5 + .2
        log(r, polar(.4, a, .05), polar(.04, a + .3, .42), .05, "bark char", 6)
    for i, (x, z, h, R, k) in enumerate(((0, 0, .78, .17, "glow_amber"), (.13, .06, .52, .11, "glow_red"), (-.12, .07, .56, .12, "glow_red"), (.02, -.13, .5, .1, "glow_window"))):
        rev(L_, [(.08, R * .6), (.08 + h * .28, R), (.08 + h * .65, R * .5), (.08 + h, 0)], (x, 0, z), k, 5, rot=(0, i * 25, 0))
    for i, a in enumerate((.6, 2.4, 3.9)):
        p0, p1 = polar(.78, a), polar(.32, a, .72)
        s(r, p0, p1, .028, "wood_l")
        q = Vector(p0).lerp(Vector(p1), .9)
        if i < 2:
            fish(r, tuple(q), .34, -math.degrees(a), ("fish fish_d white", "salmon coral white")[i], 0, 57)
        else:
            c(r, .045, .07, tuple(q), "white", 7)
    log(r, (-.95, .14, .35), (-.62, .14, -.72), .14, "trunk wood_l", 8)
    log(r, (.35, .13, -.88), (1.05, .13, -.32), .13, "trunk wood_l", 8)
    bottle(r, (.98, 0, .3), "green", .28, label="paper")
    col(r, "Body", (1.1, .5, 1.1), (0, .25, 0))
    NOTES["Prop_Campfire"] = "Light_Fire: the flames."


@model("Prop_Tent", (2.91, 2.03, 3.07), 700)
def tent(r):
    """Sewn from three sails. The number on the sail is still 13."""
    H, W, Z = 1.85, 1.35, 1.3
    for z in (-Z, Z):
        for e in (-1, 1):
            s(r, (e * (W + .08), 0, z), (-e * .1, H + .16, z), .06, "wood_d")
    s(r, (0, H + .02, -Z - .12), (0, H + .02, Z + .12), .06, "wood_d")
    F = []
    keys = (("cream", "coral", "cream", "cream"), ("teal", "cream", "cream", "teal"))
    for q, e in enumerate((-1, 1)):
        for i in range(4):
            z0, z1 = -Z + 2 * Z * i / 4, -Z + 2 * Z * (i + 1) / 4
            for (x0, y0, d0), (x1, y1, d1) in (((0, H, 0), (W * .55, H * .42, -.07)), ((W * .55, H * .42, -.07), (W, .03, 0))):
                P = [(e * (x0 + d0), y0, z0), (e * (x0 + d0), y0, z1), (e * (x1 + d1), y1, z1), (e * (x1 + d1), y1, z0)]
                F += [(P, keys[q][i], (e, .6, 0)), ([(x - e * .015, y - .012, z) for x, y, z in P], "canvas_d", (-e, -.6, 0))]
    for sg in (-1, 1):                                                               # back wall
        F.append(([(0, H, Z - .02 + sg * .006), (.48 * W * 1.0, H * .42, Z - .02 + sg * .006), (W, .03, Z - .02 + sg * .006), (-W, .03, Z - .02 + sg * .006), (-.48 * W, H * .42, Z - .02 + sg * .006)], "canvas", (0, 0, sg)))
    for e in (-1, 1):                                                                # flaps, tied open
        for sg in (-1, 1):
            F.append(([(e * .02, H - .03, -Z - .01), (e * .62, H * .42, -Z - .01), (e * W, .03, -Z - .01), (e * .95, .03, -Z - .16), (e * .52, H * .4, -Z - .14)], "cream", (0, 0, sg)))
    skin(r, F)
    n = Vector((-H * .58, W * .55, 0)).normalized()
    text(r, "13", (-.36, H - .56, -.33), tuple(n), .2, "blue", .2, .03)
    b(r, (1.0, .12, 1.9), (.35, .06, .2), "cloth_b sky sky", bevel=.03)
    b(r, (.6, .12, .34), (.35, .16, .92), "white", bevel=.03)
    b(r, (.86, .05, .8), (.38, .13, -.32), "red_d cloth_r cloth_r", bevel=0, rot_y=6)
    c(r, .07, .03, (-.62, .015, -.2), "iron", 7)
    c(r, .055, .16, (-.62, .11, -.2), "glow_window", 7)
    c(r, .07, .03, (-.62, .2, -.2), "iron", 7)
    boots(r, -.75, -1.0, 15, "banana")
    tube(r, [(0, H + .02, Z + .1), (0, .02, Z + .3)], .012, "rope", 3)
    col(r, "Side", (.35, 1.0, 2.6), (-1.1, .5, 0), 0)
    col(r, "Side", (.35, 1.0, 2.6), (1.1, .5, 0), 0)
    col(r, "Back", (2.2, 1.6, .12), (0, .8, Z))
    NOTES["Prop_Tent"] = "Open to -z, too low to live in: 1.85 m at the ridge."


@model("Prop_Surfboard", (0.8, 2.3, 0.78), 500)
def surfboard(r):
    """Somebody had a taste of it."""
    q = bev.grp("set", r, (0, -.12, 0), rot=(-9, 0, 5))
    half = [(.0, .0), (.17, .12), (.27, .45), (.32, .95), (.31, 1.45), (.24, 1.95), (.12, 2.3), (0, 2.45)]
    bite = [(.24, 1.95), (.1, 1.88), (.13, 1.76), (.03, 1.68), (.08, 1.55), (.02, 1.45), (.12, 1.36), (.13, 1.25), (.315, 1.18)]
    L = [(-x, y) for x, y in half[::-1]][:-1] + half[:4] + bite[::-1] + half[6:7]
    prismz(q, L, -.035, .035, "coral white", tone=lambda i: 1)
    o = q.children[-1]
    for f in list(o.data.polygons)[-2:]:
        f.material_index = 0
    art(q, (0, 0, -.035), FRONT, [[(-.045, .1), (.045, .1), (.02, 1.4), (-.02, 1.4)], [(-.045, 1.75), (-.02, 1.4), (.02, 1.4), (.0, 1.68), (-.03, 1.75)]], "white", .012)
    art(q, (0, 0, -.035), FRONT, [[(-.3, .8), (-.05, .92), (-.05, 1.08), (-.31, .96)], [(.05, .92), (.31, .8), (.31, .96), (.05, 1.08)]], "teal", .012)
    art(q, (0, 0, .035), (0, 0, 1), [[(-.3, .8), (.3, .8), (.31, .96), (-.31, .96)]], "teal", .012)
    prismz(q, [(-.02, .3), (.02, .3), (.02, .55), (-.02, .55)], .02, .2, "iron")
    heap(r, .38, .2, "sand sand_d", 5, 9, 3)
    c(r, .06, .02, (.3, .1, -.26), "coral", 5)
    col(r, "Body", (.55, 2.1, .3), (0, 1.05, .1))


@model("Prop_Statue", (2.32, 4.26, 2.16), 2000)
def statue(r):
    """The Unknown Deckhand. He points out to sea, the gull points at him."""
    BR = "sky_d petrol_l"                                                            # bronze gone green, polished where people touch it
    taper(r, foot(1.08, 1.08, .25), 0, foot(1.08, 1.08, .25), .2, "concrete_w concrete_w concrete")
    taper(r, foot(.86, .86, .2), .18, foot(.86, .86, .2), .38, "concrete concrete concrete_l")
    taper(r, foot(.66, .66, .12), .36, foot(.56, .56, .1), 1.42, "concrete_w concrete", tone=lambda i: i % 2)
    taper(r, foot(.68, .68, .12), 1.4, foot(.68, .68, .12), 1.54, "concrete concrete concrete_l")
    b(r, (.86, .42, .05), (0, .92, -.62), "brass", bevel=0, rot=(5.5, 0, 0))
    q = bev.grp("set", r, (0, .92, -.645), rot=(5.5, 0, 0))
    text(q, "HE WAS", (0, .09, 0), FRONT, .062, "iron", .24, .013)
    text(q, "LATE TOO", (0, -.08, 0), FRONT, .062, "iron", .24, .013)
    p = put(r, 0, 0, 0, 1.53)
    coil(p, (.36, 0, .3), .18, .035, "petrol_l sky_d", 2, 2, 8)
    for e in (-1, 1):                                                                # boots, wide trousers
        b(p, (.21, .13, .4), (e * .18, .065, -.07), "iron", bevel=.03)
        taper(put(p, e * .18, 0), foot(.155, .17, .06), .1, foot(.14, .16, .05), .92, "petrol_l teal_l", tone=lambda i: i % 2)
    c(p, .052, .02, (-.18, .135, -.2), "brass", 7)
    taper(p, foot(.31, .2, .08), .86, foot(.37, .22, .09), 1.55, "petrol_l teal_l", tone=lambda i: i % 2)       # jacket
    taper(p, foot(.37, .22, .09), 1.54, foot(.15, .13, .05), 1.7, "teal_l")
    b(p, (.66, .09, .44), (0, .92, 0), "petrol", bevel=0)
    art(p, (0, .92, -.22), FRONT, [rc(0, 0, .13, .1)], "brass", .013)
    skin(p, [([(-.27, 1.6, -.215), (0, 1.32, -.245), (.27, 1.6, -.215), (.1, 1.7, -.17), (-.1, 1.7, -.17)], "petrol", (0, .3, -1))])
    s(p, (0, 1.38, -.235), (.02, 1.12, -.24), .07, "petrol")
    # one arm points, the other holds a rope
    s(p, (-.34, 1.5, 0), (-.72, 1.6, -.36), .2, "teal_l")
    s(p, (-.7, 1.595, -.34), (-1.02, 1.74, -.68), .165, "petrol_l")
    b(p, (.12, .09, .14), (-1.06, 1.76, -.72), "teal_l", bevel=0, rot=(-14, 43, 0))
    s(p, (-1.08, 1.78, -.74), (-1.22, 1.84, -.89), .045, "teal_l")
    s(p, (.35, 1.48, 0), (.5, 1.12, .06), .2, "teal_l")
    s(p, (.5, 1.15, .06), (.37, .84, -.14), .165, "petrol_l")
    b(p, (.13, .13, .13), (.36, .81, -.16), "teal_l", bevel=0)
    tube(p, [(.36, .86, -.18), (.38, .55, -.24), (.44, .2, .0), (.4, .06, .2)], .03, "petrol", 4)
    # head: beard, cap
    h = bev.grp("set", p, (0, 1.72, -.01), rot_y=24)
    c(h, .1, .14, (0, .02, 0), "teal_l", 8)
    rev(h, [(.03, .09), (.08, .16), (.24, .175), (.36, .15)], (0, 0, 0), "teal_l petrol_l", 9, tone=lambda k, i: 0)
    taper(h, foot(.1, .06, .03), -.06, foot(.17, .1, .04), .16, "petrol")
    for o in h.children[-1:]:
        o.location.y += .1
    b(h, (.05, .09, .07), (0, .2, -.185), "brass", bevel=0)
    for e in (-1, 1):
        b(h, (.075, .025, .03), (e * .07, .275, -.172), "petrol", bevel=0)
        art(h, (e * .07, .238, -.165), FRONT, [rc(0, 0, .04, .03)], "iron", .014)
    rev(h, [(.31, .18), (.38, .19), (.4, .25), (.47, .23), (.49, 0)], (0, 0, 0), "petrol petrol_l", 10, tone=lambda k, i: 0 if k < 1 else 1)
    extr(h, [(-.13, -.14), (.13, -.14), (.09, -.3), (-.09, -.3)], .32, .345, "petrol")
    art(h, (0, .36, -.18), FRONT, [star(0, 0, .05)], "brass", .02)
    gull(h, (0, .485, .02), 70, 1.35, 20)
    droppings(put(h, 0, 0, 0, 0), [(.1, .1), (-.09, .12)], .478, 3, .05)
    droppings(r, [(.4, -.75), (-.5, .7), (.75, .2)], .395, 6, .07)
    flowers(r, [(-.62, -.76), (-.5, -.8), (-.56, -.7)], 3, .385, "poppy blossom")
    col(r, "Base", (2.1, .4, 2.1), (0, .2, 0))
    col(r, "Body", (1.3, 4.0, 1.3), (0, 2.0, 0))
