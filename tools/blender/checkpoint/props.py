"""Checkpoint Zero, package P4: the poppy strip, the equipment of the border post, luggage, the far side and the rooms.

Seen from (-x, -z) and 50 degrees above: signs, faces and fronts look to -z or -x. Flat things on the ground lie 3 cm up,
the floors may be 2 cm thick. What the game switches or moves is a mesh of its own (Light_*, Anim_*, State_0/1, Crown).
The helpers in the first part have their roots in oldtown/props.py and rooms.py, in the colours of the border.
"""
import math
import random
import sys

import bmesh
import bpy
from mathutils import Vector

from checkpoint.kit import *  # noqa: F401,F403
from harvest.kit import _owner  # noqa: F401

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


def model(name, size, budget, middle=True, **k):
    def deco(fn):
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


# ---------------------------------------------------------------- the border's own small parts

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


# ================================================================ the strip: poppies, wire and mines

def poppy_patch(name, seed, note, heads=61, blades=59, tall=(.4, .62), gaps=()):
    def fn(r):
        g, I = random.Random(seed), []
        spots = scatter(seed, heads, rim=.16, pull=gaps)
        for i, (x, z) in enumerate(spots):
            h = g.uniform(*tall) if i else tall[1] - .02
            a, ln = g.uniform(0, 6.28), g.uniform(-.1, .1)
            I.append(("blade", x, z, h, .036, ln, a, "grass_d"))
            I.append(("head", x + math.cos(a + 1.1) * ln, h - .02, z + math.sin(a + 1.1) * ln, g.uniform(.17, .25), 4, g.randrange(9999), "poppy"))
        for x, z in scatter(seed + 7, blades, rim=.07):
            I.append(("blade", x, z, g.uniform(.24, .52), .06, g.uniform(-.2, .2), g.uniform(0, 6.28), "grass_d"))
        meadow(r, I)
    fn.__doc__ = note
    prop(name, (4, .7, 4), 500)(fn)
    NOTES[name] = "Tile of 4 m, any turn in steps of 90 degrees. No collision, no shadow. " + note


poppy_patch("Strip_Poppies_A", 11, "Dense all over.")
poppy_patch("Strip_Poppies_B", 23, "Tall ones in groups, an old footprint of grass between them.", 59, 65, (.36, .62), ((.5, -.4, .55), (-1.0, .9, .4)))
poppy_patch("Strip_Poppies_C", 37, "Lower, with more grass.", 54, 78, (.3, .6))


def grass_patch(name, seed, h, keys, ears, note):
    def fn(r):
        g, I = random.Random(seed), []
        for i, (x, z) in enumerate(scatter(seed, 150 if ears else 190, rim=.08)):
            I.append(("blade", x, z, g.uniform(h * .45, h * .98) if i else h, g.uniform(.045, .075), g.uniform(-.24, .24), g.uniform(0, 6.28), keys[0] if g.random() < .66 else keys[1]))
        for x, z in scatter(seed + 3, ears, rim=.12):                 # daisies
            q = g.uniform(.3, .5)
            I.append(("blade", x, z, q, .025, 0, g.uniform(0, 6.28), keys[0]))
            I.append(("head", x, q - .02, z, g.uniform(.07, .1), 5, g.randrange(9999), "cream"))
        meadow(r, I)
    fn.__doc__ = note
    prop(name, (4, h, 4), 500)(fn)
    NOTES[name] = "Tile of 4 m like the poppies, mixes with them. No collision, no shadow. " + note


grass_patch("Strip_Grass_A", 51, .62, ("grass", "grass_d"), 0, "High grass.")
grass_patch("Strip_Grass_B", 67, .5, ("grass_l", "grass"), 24, "Light grass with daisies.")


@model("Strip_Hedgehog", (1.99, 1.49, 2.04), 900)
def hedgehog(r):
    """Tank trap. A bird has moved into the knot in the middle."""
    def beam(p0, p1, up_, key):
        a, e = Vector(p0), Vector(p1)
        d = (e - a).normalized()
        n = d.cross(Vector(up_)).normalized()
        w = n.cross(d)
        S_ = []
        for u0, u1, v0, v1, k in ((-.1, .1, -.1, -.065, 0), (-.1, .1, .065, .1, 0), (-.018, .018, -.065, .065, 1)):
            ring = lambda o: [tuple(o + n * u + w * v) for u, v in ((u0, v0), (u1, v0), (u1, v1), (u0, v1))]
            S_.append((ring(a), ring(e), k, 0))
        _hexas(r, S_, key)
        for t in (.07, .93):                                           # worn hazard paint at the ends
            o = a.lerp(e, t)
            for v in (-.1, .1):
                q = [tuple(o + d * x + n * u + w * (v + (.012 if v > 0 else -.012))) for x, u in ((-.13, -.09), (.13, -.09), (.1, .09), (-.13, .09))]
                skin(r, [(q, "hazard", tuple(w * (1 if v > 0 else -1)))])
    for i, k in enumerate(("rust rust_d", "rust_d rust", "rust rust_d")):
        a = 2 * math.pi * i / 3 + .35
        d = Vector((math.cos(a) * .816, .577, math.sin(a) * .816)) * 1.18
        o = Vector((math.cos(a + 1.57) * .07, .73, math.sin(a + 1.57) * .07))
        beam(tuple(o - d), tuple(o + d), (0, 1, 0), k)
    q = put(r, 0, 0, 0, .97)
    rev(q, [(-.05, .1), (.03, .23), (.11, .25), (.07, .17), (.02, .06)], (0, 0, 0), "wood_d straw", 9, tone=lambda k, i: (i + k) % 2)
    for x, z in ((-.05, .02), (.06, .04), (.01, -.06)):
        ball(q, (x, .085, z), .045, "sky", 5)
    heap(r, .6, .16, "soil soil_d", 5, 9, 2, at=(.0, 0, .05))
    flowers(r, [(-.5, -.3), (.55, -.62), (.35, .55), (-.72, .45), (.78, .2), (-.15, -.75)], 4)
    turf(r, [(-.8, -.42), (.9, -.2), (.2, .85), (-.45, .7), (0, -.5)], 3)
    col(r, "Body", (1.3, 1.3, 1.3), (0, .65, 0))


@model("Strip_Teeth", (4, 1.32, 1.61), 900)
def teeth(r):
    """Dragon's teeth. Somebody gave one of them a face."""
    g = random.Random(3)
    b(r, (3.9, .16, 1.2), (0, .04, 0), "concrete_d concrete_d concrete", bevel=0)
    art(r, (0, .12, 0), UP, [bar(-1.0, -.6, -.85, .1, .03), bar(-.85, .1, -1.05, .6, .03), bar(.95, -.6, 1.1, .0, .025)], "asphalt", .012, (0, 0, 1))
    for i, (x, h, rot) in enumerate(((-1.42, .95, None), (0, 1.02, None), (1.4, .9, (4, 9, -7)))):
        p = bev.grp("set", r, (x, .1, 0), rot=rot)
        lo, hi = foot(.48, .48, .07), foot(.2, .2, .05)
        taper(p, lo, 0, hi, h, "concrete_d concrete concrete_l", tone=lambda q: 0 if q in (2, 3, 4) else 1)
        nn = Vector((0, .28, -h)).normalized()
        mid = lambda y: (0, y, -.48 + .28 * y / h)
        if i == 1:
            art(p, mid(.55), nn, [dsc(-.12, .1, .05, 7), dsc(.12, .1, .05, 7), [(-.18, -.05), (0, -.17), (.18, -.05), (.12, -.05), (0, -.11), (-.12, -.05)]], "black", .014)
            art(p, mid(.55), nn, [dsc(-.23, -.02, .05, 7), dsc(.23, -.02, .05, 7)], "poppy", .014)
            q = put(p, 0, 0, 0, h)
            shrub(q, (0, .05, 0), (.19, .09, .19), "grass_d grass grass_l", 5)
            flowers(q, [(-.1, .02), (.1, .05), (.02, -.1)], 5, h=(.12, .2), R=(.05, .07), blades=0)
        else:
            nr = 0.0 if i else .22
            art(p, mid(.35), nn, [rc(0, 0, .62 - .16, .16)], "hazard", .013)
            stripes(p, mid(.35), nn, .46, .16, 4, "black", .023)
            splat(p, -.08 + nr, .05, .13, "grass_d", h + .014, 4 + i, 7)
        b(p, (.05, .13, .05), (.1, h + .04, .08), "rust", bevel=0)
    bev.blob("p", (.2, .13, .16), (1.72, .1, -.55), ms("concrete_d concrete concrete_l"), r, seed=4, subdiv=1, jit=.2)
    turf(r, [(-1.95 + i * .43, -.66 + g.uniform(-.04, .06)) for i in range(10)], 8)
    turf(r, [(-1.8 + i * .5, .66 + g.uniform(-.06, .04)) for i in range(8)], 9)
    flowers(r, [(-.72, -.62), (.7, -.62), (.62, .62), (-1.9, .3)], 6, blades=1)
    col(r, "Body", (3.8, 1.0, 1.0), (0, .5, 0))


@model("Strip_Wire_4", (4.07, 1.27, 1.21), 1000, middle=False, centre=False)
def wire(r):
    """Coils of wire between posts, with tins that rattle."""
    for x in (-1.93, .07):
        s(r, (x, 0, 0), (x, 1.12, 0), .07, "rust_d")
        for e in (-1, 1):
            s(r, (x, .72, 0), (x, 1.25, e * .3), .05, "rust_d")
        b(r, (.26, .1, .26), (x, .04, 0), "concrete_d concrete concrete", bevel=0)
    N, T = 54, 6.0
    for R, y, z, w, ph, k in ((.42, .44, -.17, .02, 0, "steel_l"), (.4, .42, .2, .02, .5, "steel_d")):
        pts = [(-2 + 4 * i / N, max(.02, y + math.cos(2 * math.pi * (T * i / N + ph)) * R), z + math.sin(2 * math.pi * (T * i / N + ph)) * R) for i in range(N + 1)]
        o = tube(r, pts, w * .8, k, 3)
        o["held"] = True
    for y, z in ((1.22, -.29), (1.22, .29), (.98, 0)):
        o = tube(r, [(-2, y, z), (.07, y, z), (2, y, z)], .013, "steel_d", 3)
        o["held"] = True
        S_ = [([(x - .05, y - .05, z), (x + .05, y + .05, z), (x + .03, y - .03, z)], "steel_l", (0, 0, q)) for x in (-1.5, -1.0, -.45, .55, 1.0, 1.5) for q in (-1, 1)]
        skin(r, S_)
    for x, k in ((-1.25, "coral"), (.85, "steel_l"), (1.28, "sky")):            # tins on a string
        s(r, (x, 1.22, -.29), (x, 1.0, -.3), .012, "canvas_d")
        c(r, .06, .13, (x, .95, -.3), k, 7, rot=(12, 0, 8))
    q = bev.grp("set", r, (-.55, .98, -.3), rot=(0, 0, 0))                          # a torn sleeve
    skin(q, [([(-.13, .24, z_), (.12, .24, z_), (.17, -.02, z_), (.05, .05, z_), (.02, -.2, z_), (-.07, -.05, z_), (-.16, -.13, z_)], "cloth_b", (0, 0, e)) for e, z_ in ((-1, -.004), (1, .012))])
    turf(r, [(-1.7 + i * .55, (-.42, .4)[i % 2]) for i in range(7)], 5, n=2)
    flowers(r, [(-1.4, -.45), (1.65, .35), (.4, -.42)], 6, blades=0)
    col(r, "Body", (4.0, 1.2, .9), (0, .6, 0))
    NOTES["Strip_Wire_4"] = "Along x, joins itself every 4 m (posts at x -1.93 and 0.07)."


@model("Strip_Crater", (3.56, 0.57, 3.47), 1000)
def crater(r):
    """An old crater with rain water. The poppies were quicker than the war."""
    g = random.Random(12)
    prof = [(0, 1.78), (.17, 1.5), (.33, 1.18), (.3, 1.02), (.12, .74), (.035, .5)]
    J = {(k, i): g.uniform(-.075, .075) for k in range(1, 5) for i in range(14)}
    cols = lambda k, i: 0 if k < 2 and (i * 5 + k * 3) % 7 < 3 else (1 if k < 2 else (2 if k > 2 else 1))
    n = 14
    ring = [[(math.cos(2 * math.pi * (i + .5 * (k % 2)) / n) * R * (1 + .5 * J.get((k, i), 0)), max(0, y + J.get((k, i), 0)), math.sin(2 * math.pi * (i + .5 * (k % 2)) / n) * R * (1 + .5 * J.get((k, i), 0))) for i in range(n)] for k, (y, R) in enumerate(prof)]
    F, K = [], ("grass_d", "soil", "soil_d")
    for k in range(5):
        for i in range(n):
            j = (i + 1) % n
            A, B, D, E = ring[k][i], ring[k][j], ring[k + 1][i], ring[k + 1][j]
            for t in (((A, B, D), (B, E, D)) if k % 2 == 0 else ((A, B, E), (A, E, D))):
                F.append((list(t), K[cols(k, i)], (0, 1, 0)))
    F.append((ring[5], "soil_d", (0, 1, 0)))
    skin(r, F)
    flat(r, [([(math.cos(a) * .52 * q, math.sin(a) * .45 * q) for a, q in ((i * .7, 1 + .16 * math.sin(i * 2.3)) for i in range(9))], "sky_d")], .075)
    flat(r, [([(-.26, .02), (-.1, .16), (.14, .12), (-.02, .0)], "sky")], .09)
    for x, z, k in ((-1.35, .5, .16), (1.0, 1.15, .13), (.35, -1.45, .18), (1.45, -.3, .11)):
        bev.blob("p", (k * 1.3, k * .8, k), (x, .12, z), ms("concrete_d concrete concrete_l"), r, seed=int(k * 100), subdiv=1, jit=.2)
    s(r, (-.62, .06, .5), (-.95, .52, .72), .06, "rust")                            # a bent post
    s(r, (-.95, .52, .72), (-.78, .55, 1.0), .05, "rust")
    flowers(put(r, 0, 0, 0, .12), [polar(1.42 + .1 * (i % 3), i * .9 + .2)[::2] for i in range(7)], 7, blades=1, h=(.24, .4))
    turf(put(r, 0, 0, 0, .1), [polar(1.5, i * .7 + .5)[::2] for i in range(9)], 8, n=2)
    turf(r, [polar(.62, i * 1.5 + .3)[::2] for i in range(4)], 9, y=.06, n=2, h=(.16, .3))
    NOTES["Strip_Crater"] = "Flat enough to walk over (rim 0.35 m), no collision."


@model("Strip_Mine", (0.82, 0.29, 0.83), 420)
def mine(r):
    """Dug out by the rain, meant to be seen."""
    rev(r, [(0, .42), (.05, .37), (.075, .3), (.03, .27)], (0, 0, 0), "soil soil_d", 11, tone=lambda k, i: 1 if k == 2 or i % 3 == 0 else 0, jag=lambda k, i: .02 * ((i * 7) % 3 - 1) if k == 1 else 0)
    rev(r, [(0, .27), (.11, .27), (.15, .225), (.15, .2), (.18, .19)], (0, 0, 0), "olive hazard olive_d", 12, tone=lambda k, i: 1 if k == 1 or (k == 0 and i % 2) else (2 if k > 1 else 0))
    for i in range(3):
        a = 2 * math.pi * i / 3 + .4
        s(r, polar(.05, a, .2), polar(.21, a, .2), .04, "steel_l")
    c(r, .075, .05, (0, .2, 0), "iron", 8)
    for i in range(4):
        a = 2 * math.pi * i / 4 + .8
        c(r, .02, .05, polar(.225, a, .165), "steel_l", 5)
    q = group(r, "Light_Blink")
    rev(q, [(.215, .055), (.26, .05), (.29, .02), (.295, 0)], (0, 0, 0), "glow_red", 8)
    turf(r, [polar(.36, a)[::2] for a in (.3, 2.4, 4.4)], 3, n=2, h=(.1, .2), w=.025)
    NOTES["Strip_Mine"] = "Light_Blink is the red cap at y 0.25, a mesh of its own. No collision (the mechanics bring their own trigger)."


@model("Strip_MineSign", (1.04, 1.69, 0.47), 500)
def minesign(r):
    """The second board was nailed on later, after somebody asked."""
    for e in (-1, 1):
        s(r, (e * .36, 0, .03), (e * .34, 1.5, .03), .075, "wood_d")
    b(r, (.98, .62, .045), (0, 1.32, -.03), "red_d poppy poppy", bevel=0, rot=(0, 0, 2))
    q = bev.grp("set", r, (0, 1.32, -.053), rot=(0, 0, 2))
    art(q, (0, 0, 0), FRONT, [rc(0, .285, .94, .03), rc(0, -.285, .94, .03), rc(-.455, 0, .03, .54), rc(.455, 0, .03, .54)], "white", .013)
    text(q, "MINES", (0, -.13, 0), FRONT, .105, "white", .24, .013)
    art(q, (0, .125, 0), FRONT, [[(-.12, .13), (.12, .13), (.15, .03), (.08, -.05), (.07, -.1), (-.07, -.1), (-.08, -.05), (-.15, .03)]], "white", .013)
    art(q, (0, .125, 0), FRONT, [dsc(-.055, .03, .032, 6), dsc(.055, .03, .032, 6), [(-.015, -.03), (.015, -.03), (0, .0)]], "red", .023)
    b(r, (.74, .24, .035), (.03, .85, -.03), "wood_d wood wood_l", bevel=0, rot=(0, 0, -3))
    text(bev.grp("set", r, (.03, .85, -.048), rot=(0, 0, -3)), "YES STILL", (0, 0, 0), FRONT, .048, "white", .24, .013)
    for e in (-1, 1):
        cone(r, (e * .34, 1.5, .03), .055, .05, "wood_d", 4)
    ball(r, (-.34, 1.62, .03), .07, "poppy", 5)
    b(r, (.1, .02, .1), (.34, 1.55, .03), "steel", bevel=0)
    turf(r, [(-.42, -.08), (.4, .1), (-.3, .14), (.1, .05), (.46, -.12)], 4, h=(.14, .34))
    flowers(r, [(-.2, -.14), (.3, -.2)], 9, blades=0)
    col(r, "Body", (.9, 1.6, .15), (0, .8, 0))


@model("Strip_PatrolPath_8", (8, 0.62, 2.17), 1000, middle=False, centre=False)
def path(r):
    """The safe way through: whoever found it marked it with white stones."""
    g = random.Random(6)
    n = 16
    zs = [(-.78, .78)] + [(-.8 + g.uniform(-.17, .14), .8 + g.uniform(-.14, .17)) for _ in range(n - 1)] + [(-.78, .78)]
    zi = [(-.44, .42)] + [(-.42 + g.uniform(-.12, .1) + .12 * math.sin(i * .8), .4 + g.uniform(-.1, .12) + .12 * math.sin(i * .8)) for i in range(1, n)] + [(-.44, .42)]
    X = [-4 + 8 * i / n for i in range(n + 1)]
    P = []
    for i in range(n):
        A, B, a, e = zs[i], zs[i + 1], zi[i], zi[i + 1]
        P += [([(X[i], A[0]), (X[i + 1], B[0]), (X[i + 1], e[0]), (X[i], a[0])], "soil"), ([(X[i], a[0]), (X[i + 1], e[0]), (X[i + 1], e[1]), (X[i], a[1])], "mud"), ([(X[i], a[1]), (X[i + 1], e[1]), (X[i + 1], B[1]), (X[i], A[1])], "soil")]
    flat(r, P, .03)
    S_ = []
    for i in range(13):                                                              # boot prints, one way only
        x, z = -3.75 + i * .6, .12 * math.sin((i + 1) * .9) + (.13 if i % 2 else -.13)
        S_ += [([(x + u, z + v) for u, v in dsc(.06, 0, .062, 6)], "soil_d"), (rect(x - .15, x - .055, z - .045, z + .045), "soil_d")]
    flat(r, S_, .042)
    for i in range(8):                                                               # white stones on both sides
        x, e = -3.5 + i, (-1 if i % 2 else 1)
        bev.blob("p", (.15, .1, .12), (x + g.uniform(-.1, .1), .07, e * (.93 + g.uniform(-.03, .05))), ms("concrete_d white white"), r, seed=i, subdiv=1, jit=.18).data
    for x, z in ((-1.95, -.98), (2.1, 1.0)):                                          # stakes with a rag
        s(r, (x, 0, z), (x + .02, .62, z), .05, "wood_l")
        skin(r, [([(x + .02, .61, z), (x + .42, .55, z + .05), (x + .34, .44, z + .02), (x + .02, .36, z)], "poppy", (0, .3, e)) for e in (-1, 1)])
    turf(r, [(-3.7 + i * .62, (-1 if i % 3 else 1) * (.9 + g.uniform(-.04, .12))) for i in range(12)], 5, n=2, h=(.1, .24))
    NOTES["Strip_PatrolPath_8"] = "Along x, joins itself every 8 m. No collision, soil at 0.03 m."


@model("Strip_Scarecrow", (1.9, 2.04, 0.6), 1000)
def scarecrow(r):
    """Sergeant Straw, eleven years without a day off. The crow has the rank now."""
    s(r, (0, 0, .03), (0, 1.75, .03), .08, "wood_d")
    s(r, (-.86, 1.42, .02), (.86, 1.36, .02), .06, "wood_d")
    p = put(r, 0, 0)
    taper(p, foot(.3, .16, .08), .62, foot(.21, .13, .07), 1.12, "petrol_d petrol", tone=lambda i: i % 2)      # coat
    taper(p, foot(.215, .135, .07), 1.1, foot(.27, .13, .06), 1.5, "petrol", None)
    for e, y in ((-1, 1.4), (1, 1.37)):
        s(p, (e * .2, y + .03, .02), (e * .7, y - .03, .02), .19, "petrol")
        s(p, (e * .66, y - .03, .02), (e * .74, y - .035, .02), .21, "hazard")
        cone(p, (e * .73, y - .03, .02), .08, .22, "straw", 5, rot=(0, 0, -e * 92))
        b(p, (.17, .05, .22), (e * .24, 1.505, .0), "hazard", bevel=0)
    b(p, (.56, .07, .32), (0, 1.1, 0), "leather_d", bevel=0)
    art(p, (0, 1.1, -.16), FRONT, [rc(0, 0, .1, .08)], "brass", .013)
    art(p, (0, 1.3, -.135), FRONT, [dsc(x, y, .022, 6) for x in (-.07, .07) for y in (-.1, 0, .1)], "brass", .02)
    art(p, (0, 1.38, -.13), FRONT, [rc(-.18, 0, .05, .08), rc(-.125, 0, .05, .08)], "poppy", .02)
    art(p, (0, 1.32, -.13), FRONT, [dsc(-.18, 0, .03, 6), dsc(-.125, 0, .03, 6)], "brass", .02)
    for i in range(7):
        a = i * .9
        cone(p, (math.cos(a) * .17, .68, math.sin(a) * .09), .05, .26, ("straw", "straw_l")[i % 2], 3, rot=(180 + math.sin(a) * 14, 0, math.cos(a) * 14))
    rev(p, [(1.5, .06), (1.55, .13), (1.72, .16), (1.86, .12)], (0, 0, 0), "canvas canvas_d", 8, tone=lambda k, i: 1 if k == 0 else 0)
    art(p, (0, 1.73, -.145), FRONT, [bar(-.09, .02, -.03, .06, .02), bar(-.09, .06, -.03, .02, .02), bar(.03, .02, .09, .06, .02), bar(.03, .06, .09, .02, .02), bar(-.08, -.07, .08, -.05, .02), bar(-.04, -.09, -.04, -.03, .014), bar(.03, -.085, .03, -.02, .014)], "black", .016)
    rev(p, [(1.83, .16), (1.9, .165), (1.99, .23), (2.03, .18), (2.04, 0)], (0, 0, .01), "petrol_d petrol", 9, tone=lambda k, i: 1 if k > 0 else 0)          # cap
    extr(p, [(-.14, -.13), (.14, -.13), (.1, -.27), (-.1, -.27)], 1.83, 1.855, "black")
    art(p, (0, 1.95, -.2), (0, -.35, -1), [star(0, 0, .055)], "brass", .02)
    q = pigeon(r, (.52, 1.46, .02), 24, "black iron")
    q.scale = (1.25, 1.25, 1.25)
    heap(r, .3, .1, "soil soil_d", 5, 8, 2)
    flowers(r, [(-.3, -.12), (.25, -.2), (.34, .14), (-.22, .2)], 4, blades=1)
    col(r, "Body", (.6, 2.0, .4), (0, 1, 0))


# ================================================================ the border post

@model("Post_Barrier", (6.11, 1.35, 0.91), 900, middle=False, centre=False)
def barrier(r):
    """The arm that stayed down for three days."""
    X = -2.6
    b(r, (.9, .14, .78), (X, .07, 0), "concrete_d concrete concrete_l", bevel=.03)
    b(r, (.5, .98, .46), (X, .6, .08), "petrol_d petrol petrol", bevel=.03)
    b(r, (.58, .06, .54), (X, 1.11, .08), "petrol_d petrol_l petrol_l", bevel=0)
    art(r, (X, .36, -.15), FRONT, [rc(0, 0, .44, .3)], "hazard", .012)
    stripes(r, (X, .36, -.15), FRONT, .44, .3, 3, "black", .022)
    art(r, (X - .25, .6, .08), LEFT, [rc(0, 0, .3, .62)], "petrol_l", .012)
    art(r, (X - .25, .6, .08), LEFT, [rc(0, .16, .2, .03), rc(0, .1, .2, .03), rc(0, .04, .2, .03)], "petrol_d", .022)
    axle(c(r, .07, .3, (X, 1.0, -.22), "iron", 8, "z"))
    # arm: counterweight behind the axle, stripes, a skirt of rods, the round STOP plate, a lamp at the tip
    a = pivot(r, "Anim_Arm", (X, 1.0, -.32))
    L, n = 5.35, 9
    B = [(L / n, .13, .07, -.12 + L / n * (i + .5), -.065, 0, i % 2) for i in range(n)]
    boxes(a, B, "poppy white")
    b(a, (.34, .3, .14), (-.24, 0, 0), "iron iron steel_d", bevel=0)
    boxes(a, [(.02, .42, .02, .9 + i * .36, -.48, 0, 0) for i in range(12)] + [(4.1, .03, .03, 2.86, -.5, 0, 0)], "steel_l")
    c(a, .29, .035, (2.78, .06, -.06), "white", 8, rot=(90, 0, 0))
    q = put(a, 2.78, -.0775, 0, .06)
    art(q, (0, 0, 0), FRONT, [dsc(0, 0, .25, 8)], "red", .013)
    text(q, "STOP", (0, 0, 0), FRONT, .072, "white", .26, .023)
    g = c(a, .06, .09, (5.15, .1, 0), "glow_red", 7)
    # the fork it rests in
    b(r, (.4, .1, .4), (2.86, .05, -.32), "concrete_d concrete concrete_l", bevel=0)
    boxes(r, [(.08, .82, .08, 2.86, .05, -.32, 0), (.09, .05, .24, 2.86, .86, -.32, 0), (.09, .2, .04, 2.86, .88, -.43, 0), (.09, .2, .04, 2.86, .88, -.21, 0)], "steel_d")
    cup(r, (X + .12, 1.14, .1))                                                      # the guard's cup
    col(r, "Base", (.6, 1.1, .6), (X, .55, .05))
    col(r, "Post", (.2, 1.0, .3), (2.86, .5, -.32))
    NOTES["Post_Barrier"] = "Along x. Anim_Arm turns around z at (-2.6, 1.0, -0.32), +80 degrees lifts the tip. Closed height 1 m, the arm itself has no collision."


@model("Post_Booth", (2.5, 2.91, 2.59), 1000)
def booth(r):
    """Box for one guard. The window has a shelf for the papers, and the shelf is worn."""
    lamp_ = group(r, "Light_Lamp")
    W = 1.06
    b(r, (2.36, .16, 2.36), (0, .08, 0), "concrete_d concrete concrete_l", bevel=.03)
    b(r, (2 * W, .9, 2 * W), (0, .6, 0), "mint_d mint mint", bevel=0)
    for z, n in ((-W, FRONT),):
        art(r, (0, .6, z), n, [rc(-.52, 0, .94, .72), rc(.52, 0, .94, .72)], "mint_d", .012)
    art(r, (-W, .6, 0), LEFT, [rc(-.52, 0, .94, .72), rc(.52, 0, .94, .72)], "mint_d", .012)
    for x in (-1, 1):                                                                # corner posts and glass
        for z in (-1, 1):
            b(r, (.12, 1.2, .12), (x * (W - .05), 1.62, z * (W - .05)), "white", bevel=0)
    b(r, (1.98, 1.1, 1.98), (0, 1.6, 0), "glass_d", bevel=0)
    art(r, (0, 1.6, -.99), FRONT, [[(-.86, -.45), (-.55, -.45), (.05, .5), (-.26, .5)], [(-.4, -.45), (-.28, -.45), (.32, .5), (.2, .5)]], "glass", .013)
    art(r, (-.99, 1.6, 0), LEFT, [[(-.3, -.45), (.05, -.45), (.62, .5), (.27, .5)]], "glass", .013)
    s(r, (0, 1.05, -W + .03), (0, 2.2, -W + .03), .07, "white")
    s(r, (-W + .03, 1.05, 0), (-W + .03, 2.2, 0), .07, "white")
    b(r, (.62, .3, .05), (.52, 1.25, -1.02), "black", bevel=0)                          # hatch and shelf
    b(r, (.95, .06, .4), (.52, 1.06, -1.14), "steel_d steel steel_l", bevel=0)
    paperpile(r, (.62, 1.08, -1.18), 2, .24, .18, 3)
    # roof: a thin slab with a coral edge and the lamp under its brim
    b(r, (2.5, .1, 2.5), (0, 2.27, 0), "petrol_d petrol petrol_l", bevel=0)
    b(r, (2.36, .14, 2.36), (0, 2.39, 0), "canvas_d white white", bevel=0)
    c(r, .16, .2, (.6, 2.52, .55), "steel_d", 8)
    b(r, (1.5, .42, .08), (-.2, 2.7, -.9), "petrol_d petrol petrol", bevel=0)
    boxes(r, [(.06, .2, .06, x, 2.42, -.86, 0) for x in (-.75, .35)], "steel_d")
    text(r, "PAPERS", (-.2, 2.7, -.94), FRONT, .13, "white", .22, .013)
    b(lamp_, (.7, .06, .12), (-.45, 2.19, -1.14), "glow_window", bevel=0)
    # door at the back, a flower on the sill, the stool nobody was allowed to sit on
    art(r, (.3, 1.2, W), (0, 0, 1), [rc(0, 0, .8, 1.9)], "petrol", .02)
    art(r, (.3, 1.2, W), (0, 0, 1), [rc(-.3, -.05, .05, .16)], "steel_l", .03)
    pot(r, (-.6, 1.05, -1.13), .1, .15, "coral_d coral", 7)
    b(r, (.42, .04, .26), (-.6, 1.03, -1.13), "steel", bevel=0)
    flowers(put(r, 0, 0, 0, 1.19), [(-.63, -1.14), (-.56, -1.1), (-.6, -1.18)], 2, h=(.16, .26), R=(.06, .08), blades=1)
    col(r, "Body", (2.2, 2.4, 2.2), (0, 1.2, 0))
    NOTES["Post_Booth"] = "Closed, not walkable. Window to -z, door to +z. Light_Lamp is the strip under the brim."


@model("Post_Pit", (5.04, 1, 2.2), 1000)
def pit(r):
    """Inspection pit: they looked under every car. The mirror on wheels did the rest."""
    lamp_ = group(r, "Light_Lamp")
    x0, x1, z0, z1 = -2.3, 2.3, -.6, .6
    flat(r, [(rect(x0, x1, z0, z1), "black")], .024)
    # painted depth: the far walls of the pit
    flat(r, [([(x0, z1), (x1, z1), (x1 - .22, z1 - .3), (x0 + .02, z1 - .3)], "concrete_d"), ([(x1, z1), (x1, z0), (x1 - .22, z0 + .02), (x1 - .22, z1 - .3)], "asphalt_l")], .034)
    flat(r, [(rect(x0 + .35 + i * .38, x0 + .41 + i * .38, z1 - .27, z1 - .04), "asphalt") for i in range(5)], .044)
    for x, z, w, d in ((0, z0 - .13, 5.04, .26), (0, z1 + .13, 5.04, .26)):
        b(r, (w, .07, d), (x, .035, z), "hazard", bevel=0)
        art(r, (x, .07, z), UP, [[(-w / 2 + .1 + i * .5, -.13), (-w / 2 + .32 + i * .5, -.13), (-w / 2 + .47 + i * .5, .13), (-w / 2 + .25 + i * .5, .13)] for i in range(10)], "black", .013, (0, 0, 1))
    for x in (x0 - .1, x1 + .1):
        b(r, (.2, .06, 1.2), (x, .03, 0), "concrete_d concrete concrete_l", bevel=0)
    # grating over the western part, one panel pushed aside
    G = []
    for px, pz, n in ((-1.55, 0, 6), (-.2, .0, 6)):
        G += [(.05, .045, 1.28, px - .55 + i * .22, .05, pz, 0) for i in range(n)] + [(1.2, .045, .05, px, .046, pz + e * .6, 0) for e in (-1, 0, 1)]
    boxes(r, G, "steel_d")
    p = put(r, 1.7, -.2, 14, .075)
    boxes(p, [(.05, .04, 1.2, -.44 + i * .22, 0, 0, 0) for i in range(5)] + [(1.0, .04, .05, 0, .004, e * .58, 0) for e in (-1, 1)], "steel")
    b(lamp_, (.5, .04, .1), (.98, .06, .42), "glow_window", bevel=0)
    # mirror on wheels
    q = put(r, -1.2, -1.02, -24)
    b(q, (.62, .035, .42), (0, .09, 0), "iron", bevel=0)
    flat(q, [(rect(-.27, .27, -.17, .17), "glass")], .12)
    flat(q, [([(-.2, -.15), (-.08, -.15), (.14, .15), (.02, .15)], "white")], .131)
    for x in (-.26, .26):
        for z in (-.16, .16):
            c(q, .05, .04, (x, .05, z), "rubber", 7, "x")
    s(q, (.28, .1, .1), (.95, .9, .2), .035, "steel_l")
    s(q, (.88, .82, .185), (1.02, .98, .21), .062, "poppy")
    # tool box and a jack
    q = put(r, .7, -1.05, 12)
    b(q, (.5, .2, .26), (0, .1, 0), "red_d poppy poppy", bevel=0)
    tube(q, [(-.16, .2, 0), (-.13, .3, 0), (.13, .3, 0), (.16, .2, 0)], .015, "steel_l", 3)
    c(r, .2, .035, (1.55, .1, -1.05), "steel_d", 9, "y")
    c(r, .2, .08, (1.55, .04, -1.05), "rubber", 9, "y")
    NOTES["Post_Pit"] = "Long side along x (cars drive along x). Flat, at most 0.12 m, no collision; the pit is painted. Light_Lamp is the work light in it."


def sandbags(r, rows, seed, keys="canvas canvas_d canvas cream", H=.235):
    """rows: per layer [(x, z, yaw)]."""
    g, k = random.Random(seed), keys.split()
    for j, row in enumerate(rows):
        for x, z, yaw in row:
            bag(r, x + g.uniform(-.015, .015), j * (H - .03), z + g.uniform(-.03, .03), yaw + g.uniform(-5, 5), .66, .4, H * g.uniform(.96, 1.05), g.choice(k))


@model("Post_Sandbags_A", (3.39, 1.09, 1), 1000)
def sandbags_a(r):
    """Straight wall, four layers. Somebody sowed what was in the bags."""
    rows = []
    for j in range(4):
        n = 5 if j < 3 else 3
        rows.append([((i - (n - 1) / 2) * .64 + (.16 if j % 2 else -.0) - (.3 if j == 3 else 0), 0, 0) for i in range(n)])
    sandbags(r, rows, 4)
    bag(r, 1.35, .0, -.32, 74, .6, .38, .22, "canvas_d")
    splat(r, 1.18, -.58, .2, "straw", .03, 5)
    turf(put(r, 0, 0, 0, .6), [(1.3, .02), (1.1, .06)], 3, n=3, h=(.2, .34))
    flowers(put(r, 0, 0, 0, .6), [(1.2, .0), (1.42, .08)], 5, blades=0, h=(.24, .36), R=(.07, .1))
    q = bev.grp("set", r, (-.35, .82, .0), rot=(0, 18, 0))                            # helmet with a nest of flowers
    rev(q, [(0, .15), (.07, .19), (.1, .185), (.085, .14)], (0, 0, 0), "olive_d olive", 9, tone=lambda k, i: 1 if k else 0)
    c(q, .14, .02, (0, .09, 0), "soil", 8)
    flowers(put(q, 0, 0, 0, .09), [(-.04, .02), (.06, -.03)], 8, key="cream", blades=1, h=(.08, .14), R=(.045, .06))
    col(r, "Body", (3.3, .95, .5), (0, .47, 0))


@model("Post_Sandbags_B", (3.36, 0.65, 1.86), 1200)
def sandbags_b(r):
    """Half round nest, open to +z, with a gap for the barrel and a deck chair behind it."""
    rows = []
    for j in range(3):
        n, row = 8, []
        for i in range(n):
            a = math.pi * (1 + (i + (.5 if j % 2 else .25)) / n)
            if j == 2 and i in (3, 4):
                continue
            row.append((math.cos(a) * 1.45, math.sin(a) * 1.35 + .75, -math.degrees(a) + 90))
        rows.append(row)
    sandbags(r, rows, 9)
    b(r, (1.5, .05, .28), (-.02, .45, -.62), "wood_d wood wood_l", bevel=0)
    # deck chair with a paperback
    p = put(r, .1, .52, 190)
    boxes(p, [(.045, .045, .95, e * .3, .24, 0, 0) for e in (-1, 1)] + [(.045, .28, .045, e * .3, 0, q * .4, 0) for e in (-1, 1) for q in (-1, 1)], "wood_l")
    F = []
    P = [(.3, -.42), (.2, -.1), (.24, .22), (.6, .55)]
    for (y0, z0), (y1, z1) in zip(P, P[1:]):
        for i in range(5):
            x = -.26 + i * .104
            F += [([(x, y0, z0), (x + .104, y0, z0), (x + .104, y1, z1), (x, y1, z1)], ("coral", "cream")[i % 2], (0, e, -e * .4)) for e in (1, -1)]
    skin(p, F)
    boxes(p, [(.6, .045, .045, 0, .58, .55, 0)], "wood_l")
    for e in (-1, 1):
        s(p, (e * .3, .26, .1), (e * .3, .6, .55), .04, "wood_l")
    b(p, (.17, .035, .22), (.02, .235, -.1), "sky_d", bevel=0, rot_y=20)
    cup(r, (-.62, .47, -.62))
    col(r, "Side", (.45, .7, 1.4), (-1.42, .35, .45))
    col(r, "Side", (.45, .7, 1.4), (1.42, .35, .45))
    col(r, "Front", (2.4, .6, .5), (0, .3, -.55))
    NOTES["Post_Sandbags_B"] = "Cover towards -z and to the sides, open to +z."


@model("Post_Cones", (2.11, 0.79, 1.3), 700)
def cones(r):
    """Four cones and a chain. The smallest one was given a scarf."""
    def cone_(x, z, k, rot=None, y=0.0):
        p = bev.grp("set", r, (x, y, z), rot=rot)
        b(p, (.44 * k, .05, .44 * k), (0, .025, 0), "rubber", bevel=0)
        rev(p, [(.04, .17 * k), (.24 * k, .125 * k), (.42 * k, .085 * k), (.56 * k, .055 * k), (.72 * k, .025 * k)], (0, 0, 0), "orange white", 9, tone=lambda q, i: 1 if q in (1, ) else 0)
        return p
    cone_(-.85, .3, 1.1)
    cone_(.3, .42, 1.1)
    p = cone_(-.2, -.42, .85)
    hoop(p, .1, .04, (0, .37, 0), "sky", 8, 4)
    s(p, (.03, .37, -.1), (.07, .16, -.17), .07, "sky")
    cone_(.85, -.1, 1.1, (0, 35, 82), .19)
    for a, e in (((-.85, .72, .3), (.3, .72, .42)),):
        pts = sag(a, e, .32, 9)
        for i in range(9):
            if True:
                s(r, pts[i], pts[i + 1], .034, ("poppy", "white")[i % 2], .034)
    NOTES["Post_Cones"] = "No collision, may be kicked over."


def signposts(r, xs, h, z=.05, key="steel_d", w=.08):
    for x in xs:
        s(r, (x, 0, z), (x, h, z), w, key)
        b(r, (.34, .12, .34), (x, .04, z), "concrete_d concrete concrete_l", bevel=0)


@model("Post_Signs_A", (2.47, 2.8, 0.6), 700)
def signs_a(r):
    """What everybody saw first: STOP, and a table of what to have ready."""
    signposts(r, (-.9, .9), 2.75)
    p = put(r, 0, -.015)
    c(p, .56, .06, (-.72, 2.28, 0), "white", 8, rot=(90, 0, 0)).rotation_euler.y += math.radians(22.5)
    art(p, (-.72, 2.28, -.03), FRONT, [[(math.sin(math.radians(22.5 + i * 45)) * .5, math.cos(math.radians(22.5 + i * 45)) * .5) for i in range(8)]], "poppy", .013)
    text(p, "STOP", (-.72, 2.28, -.03), FRONT, .15, "white", .24, .023)
    b(p, (1.42, .98, .06), (.52, 2.2, 0), "petrol_d petrol petrol", bevel=0)
    art(p, (.52, 2.2, -.03), FRONT, [rc(0, .46, 1.34, .02), rc(0, -.46, 1.34, .02), rc(-.67, 0, .02, .92), rc(.67, 0, .02, .92)], "white", .013)
    for i, w in enumerate(("PAPERS", "SMILE", "PATIENCE")):
        text(p, w, (.62, 2.48 - i * .285, -.03), FRONT, .083, "white", .22, .013)
        x = -.02 - .02
        art(p, (x, 2.48 - i * .285, -.03), FRONT, [rc(0, 0, .14, .14)], "white", .013)
        if i < 2:
            art(p, (x, 2.48 - i * .285, -.03), FRONT, [bar(-.05, 0, -.01, -.045, .03), bar(-.01, -.045, .07, .07, .03)], "poppy", .023)
    b(p, (2.3, .3, .05), (0, 1.42, 0), "hazard_d hazard hazard", bevel=0)
    stripes(p, (0, 1.42, -.025), FRONT, 2.3, .3, 9, "black", .013)
    turf(r, [(-.9, -.2), (.95, -.18), (-1.05, .2), (.8, .24)], 4, n=2)
    q = put(r, -1.12, .05, 0, 0)
    col(r, "Body", (2.0, 2.7, .2), (0, 1.35, .05))


@model("Post_Signs_B", (2.1, 2.88, 0.63), 1000)
def signs_b(r):
    """The clerk who changed the number every morning, until he ran out of room."""
    signposts(r, (-.8, .8), 2.55, .06, "wood_d", .1)
    p = put(r, 0, -.015)
    b(p, (1.96, 1.5, .06), (0, 1.86, 0), "wood_d white white", bevel=0)
    prismz(p, [(-1.05, 2.6), (1.05, 2.6), (0, 2.88)], -.1, .16, "petrol_d")
    art(p, (0, 1.86, -.03), FRONT, [rc(0, .53, 1.88, .36)], "petrol", .013)
    text(p, "OPENS IN", (0, 2.39, -.03), FRONT, .125, "white", .22, .023)
    # numbers crossed out, the last one stands alone
    for (x, y, k, w) in ((-.62, 1.98, .15, "3"), (-.22, 1.98, .15, "9"), (.28, 1.98, .15, "60")):
        text(p, w, (x, y, -.03), FRONT, k, "asphalt", .2, .013)
        art(p, (x, y, -.03), FRONT, [bar(-.12 * len(w), -.11, .12 * len(w), .11, .04)], "poppy", .024)
    text(p, "SOON", (-.05, 1.52, -.03), FRONT, .2, "poppy", .22, .013)
    art(p, (0, 1.22, -.03), FRONT, [bar(-.86 + i * .06 + (i // 5) * .1, -.05, -.86 + i * .06 + (i // 5) * .1, .05, .018) for i in range(20)], "asphalt", .013)
    # a ladder for the clerk and a pot of paint
    q = bev.grp("set", r, (.98, 0, -.32), rot=(9, 0, 0))
    ladder(q, -.42, 0, 0, 1.25, "wood_l", "x", .36, .3)
    c(r, .1, .18, (.12, .09, -.26), "steel", 9)
    c(r, .085, .02, (.12, .185, -.26), "poppy", 9)
    s(r, (.12, .19, -.26), (.27, .36, -.24), .025, "wood_l")
    turf(r, [(-.85, -.16), (-.65, .2), (.9, .24)], 4)
    col(r, "Body", (1.9, 2.7, .25), (0, 1.35, .05))


@model("Post_Signs_C", (2.4, 2.34, 0.47), 1000)
def signs_c(r):
    """Not allowed, in pictures, because nobody believed the words."""
    signposts(r, (-.95, .95), 2.3)
    p = put(r, 0, -.015)
    b(p, (2.4, 1.52, .06), (0, 1.58, 0), "steel_d white white", bevel=0)
    art(p, (0, 1.58, -.03), FRONT, [rc(0, .55, 2.32, .34)], "poppy", .013)
    text(p, "NOT ALLOWED", (0, 2.13, -.03), FRONT, .11, "white", .22, .023)
    D = dict(
        piano=[[(-.2, -.13), (-.14, -.13), (-.14, .0), (.12, .0), (.12, -.13), (.18, -.13), (.2, .06), (.12, .17), (-.02, .17), (-.08, .08), (-.2, .08)]],
        bear=[dsc(0, -.05, .13, 9), dsc(0, .1, .09, 8), dsc(-.08, .17, .035, 6), dsc(.08, .17, .035, 6)],
        balloon=[dsc(0, .07, .135, 10), [(-.05, -.07), (.05, -.07), (.03, -.11), (-.03, -.11)], rc(0, -.165, .09, .06)],
        flower=[dsc(math.sin(i * 1.257) * .075, .07 + math.cos(i * 1.257) * .075, .052, 6) for i in range(5)] + [bar(0, 0, 0, -.19, .025), [(0, -.12), (.1, -.05), (.05, -.13)]],
        boat=[[(-.18, -.07), (.18, -.07), (.11, -.16), (-.12, -.16)], [(.01, -.04), (.01, .19), (.15, -.04)], [(-.02, -.04), (-.02, .13), (-.12, -.04)]],
        bike=[[(-.1 + e + math.sin(q * .785) * R_, -.08 + math.cos(q * .785) * R_) for q in range(8)] for e, R_ in ((0, .08), (.2, .08))] + [bar(-.1, -.06, 0, .06, .022), bar(0, .06, .1, -.06, .022), bar(-.04, .06, .06, .06, .022), bar(.06, .1, .1, -.06, .022)])
    for i, k in enumerate(("piano", "bear", "balloon", "flower", "boat", "bike")):
        x, y = -.76 + (i % 3) * .76, 1.66 - (i // 3) * .52
        art(p, (x, y, -.03), FRONT, [[(u * 1.25, v * 1.2) for u, v in q_] for q_ in D[k]], "asphalt_d", .013)
        art(p, (x, y, -.03), FRONT, [bar(-.25, -.22, .25, .22, .04)], "poppy", .026)
    q = bev.grp("set", r, (.8, .72, -.07), rot=(0, 0, 4))                             # added by hand
    b(q, (.78, .24, .03), (0, 0, 0), "wood_d wood_l wood_l", bevel=0)
    text(q, "HOPE OK", (0, 0, -.015), FRONT, .062, "petrol_d", .22, .013)
    s(r, (.95, .72, .04), (.95, .72, -.066), .062, "steel_d")
    turf(r, [(-1.05, -.15), (.75, .22), (1.05, -.1)], 6)
    col(r, "Body", (2.2, 2.3, .2), (0, 1.15, .05))


@model("Post_Lamp", (2.74, 5.22, 0.68), 500)
def postlamp(r):
    """Twin lamp over the lanes, slim enough to look past."""
    L_ = group(r, "Light_Lamp")
    b(r, (.66, .5, .66), (0, .25, 0), "concrete_d concrete concrete_l", bevel=.05)
    art(r, (0, .27, -.33), FRONT, [rc(0, 0, .54, .24)], "hazard", .012)
    stripes(r, (0, .27, -.33), FRONT, .54, .24, 4, "black", .022)
    rev(r, [(.48, .12), (.62, .08), (3.0, .062), (4.6, .05)], (0, 0, 0), "petrol_d petrol", 8, tone=lambda k, i: i % 2)
    for e in (-1, 1):
        tube(r, [(0, 4.5, 0), (e * .22, 4.86, 0), (e * .62, 5.02, 0), (e * 1.0, 5.04, 0)], .04, "petrol_d", 5)
        b(r, (.62, .12, .3), (e * 1.06, 5.1, 0), "petrol_d petrol petrol_l", bevel=0)
        b(L_, (.5, .06, .22), (e * 1.08, 5.02, 0), "glow_window", bevel=0)
    b(r, (.2, .3, .05), (0, 1.35, -.09), "white", bevel=0)
    text(r, "4", (0, 1.35, -.115), FRONT, .09, "poppy", .26, .013)
    pigeon(r, (.45, 4.98, 0), 25)
    col(r, "Post", (.6, 4.5, .6), (0, 2.25, 0))


@model("Post_Loudspeaker", (1.45, 4.1, 1.45), 1000)
def loudspeaker(r):
    """Every morning at six the same sentence. One horn has tenants."""
    b(r, (.6, .4, .6), (0, .2, 0), "concrete_d concrete concrete_l", bevel=.04)
    rev(r, [(.38, .09), (3.6, .06), (4.05, .05)], (0, 0, 0), "steel_d steel", 7, tone=lambda k, i: i % 2)
    c(r, .085, .06, (0, 4.07, 0), "poppy", 7)
    for i, (yaw, y, k) in enumerate(((200, 3.72, "canvas"), (290, 3.55, "canvas"), (20, 3.3, "canvas"), (110, 3.08, "canvas"))):
        p = bev.grp("set", r, (0, y, 0), rot=(4, yaw + 24, 0))
        s(p, (0, 0, -.04), (0, 0, -.2), .1, "steel_d")
        rev(p, [(.18, .085), (.3, .08), (.46, .14), (.6, .24), (.68, .34), (.66, .3), (.5, .13)], (0, 0, 0), "canvas_d canvas black", 10, tone=lambda q, j: 2 if q > 4 else (0 if q == 0 else 1), rot=(-90, 0, 0))
        if i == 1:
            rev(p, [(-.06, .1), (.0, .19), (.05, .2), (.02, .13)], (0, -.16, -.6), "wood_d straw", 8, tone=lambda q, j: (q + j) % 2)
            ball(p, (.03, -.08, -.6), .07, "sky_d", 6)
            cone(p, (.03, -.06, -.66), .018, .06, "hazard", 3, rot=(-90, 0, 0))
    # amplifier box, its cable and the note of a listener
    b(r, (.42, .6, .26), (0, 1.5, -.12), "petrol_d petrol petrol_l", bevel=0)
    art(r, (0, 1.5, -.25), FRONT, [rc(0, .16, .3, .16)], "petrol_d", .012)
    art(r, (0, 1.5, -.25), FRONT, [dsc(-.09, .16, .035, 7), dsc(.0, .16, .035, 7), dsc(.09, .16, .035, 7)], "hazard", .022)
    b(r, (.34, .26, .015), (0, 1.38, -.26), "paper", bevel=0, rot=(0, 0, 5))
    text(r, "THANKS", (0, 1.41, -.2675), FRONT, .034, "red", .24, .012)
    text(r, "WE HEARD", (0, 1.33, -.2675), FRONT, .025, "red", .24, .012)
    tube(r, [(.12, 1.8, -.1), (.13, 2.4, -.08), (.09, 3.0, -.03)], .02, "black", 4)
    turf(r, [(-.36, -.2), (.38, .1), (.1, -.38), (-.2, .36)], 3)
    col(r, "Post", (.55, 3.6, .55), (0, 1.8, 0))


@model("Post_FlagRow", (5.4, 4.93, 0.5), 900)
def flagrow(r):
    """Four flags: two neighbours, one that nobody remembers, one bed sheet."""
    b(r, (5.4, .2, .5), (0, .1, 0), "concrete_d concrete concrete_l", bevel=0)
    def flag(x, top, cells, W, H, drop):
        n, F = 4, []
        gx = lambda i: x + .05 + W * i / n
        gz = lambda i: -.02 - .13 * math.sin(i * 1.7) * (i / n) - .1 * i / n
        for i in range(n):
            for (v0, v1, k) in cells:
                q = [(gx(i), top - H * v0 - drop * (i / n) ** 2, gz(i)), (gx(i + 1), top - H * v0 - drop * ((i + 1) / n) ** 2, gz(i + 1)), (gx(i + 1), top - H * v1 - drop * ((i + 1) / n) ** 2, gz(i + 1)), (gx(i), top - H * v1 - drop * (i / n) ** 2, gz(i))]
                key = k[i % len(k)] if isinstance(k, tuple) else k
                F += [(q, key, (0, .1, -1)), (q, key, (0, -.1, 1))]
        skin(r, F)
    for i, x in enumerate((-2.4, -1.0, .4, 1.8)):
        h = (4.9, 4.9, 4.9, 4.5)[i]
        rev(r, [(.18, .06), (h - .06, .035)], (x, 0, 0), "steel_l steel", 7, tone=lambda k, j: j % 2)
        ball(r, (x, h - .03, 0), .06, "brass", 6)
        c(r, .14, .08, (x, .22, 0), "steel_d", 8)
    flag(-2.4, 4.75, ((0, .5, "petrol"), (.5, 1, "hazard")), 1.15, .8, .12)
    flag(-1.0, 4.75, ((0, .34, "poppy"), (.34, .66, "white"), (.66, 1, "poppy")), 1.15, .8, .2)
    flag(.4, 4.75, ((0, .5, ("grass_d", "white")), (.5, 1, ("white", "grass_d"))), 1.15, .8, .08)
    flag(1.8, 4.25, ((0, 1, "cream"),), .85, 1.15, .15)
    skin(r, [([(2.05, 3.7, -.075 + e * .014), (2.35, 3.7, -.09 + e * .014), (2.35, 3.42, -.09 + e * .014), (2.05, 3.42, -.075 + e * .014)], "sky", (0, 0, e)) for e in (-1, 1)])
    col(r, "Body", (5.2, .5, .4), (0, .25, 0))
    col(r, "Post", (.16, 4.4, .16), (-2.4, 2.2, 0))
    col(r, "Post", (.16, 4.4, .16), (1.8, 2.2, 0))


@model("Post_Barricade", (2.6, 1.31, 1.22), 700)
def barricade(r):
    """Folding barricade with a lunch box and a child's drawing."""
    lamp_ = group(r, "Light_Blink")
    for x in (-1.0, 1.0):
        for e in (-1, 1):
            s(r, (x, 0, e * .45), (x, 1.12, e * .05), .07, "wood_d")
        s(r, (x, .3, -.34), (x, .3, .34), .05, "wood_d")
    for y, z in ((.94, -.15), (.58, -.28)):
        n, L = 9, 2.6
        q = bev.grp("set", r, (0, y, z), rot=(20, 0, 0))
        boxes(q, [(L / n, .24, .04, -L / 2 + L / n * (i + .5), -.12, 0, i % 2) for i in range(n)], "poppy white")
    q = bev.grp("set", r, (-.45, .945, -.18), rot=(20, 0, 3))
    b(q, (.4, .3, .012), (0, 0, 0), "paper", bevel=0)
    art(q, (0, 0, -.006), FRONT, [[(-.15, -.1), (-.02, -.1), (-.02, .0), (-.15, .0)], dsc(.1, .08, .035, 7), bar(.05, -.1, .05, .0, .02), bar(.12, -.1, .12, -.03, .02)], "sky_d", .012)
    art(q, (0, 0, -.006), FRONT, [[(-.18, .0), (.01, .0), (-.085, .08)]], "poppy", .012)
    c(r, .08, .05, (1.0, 1.13, 0), "iron", 8)
    rev(lamp_, [(1.14, .07), (1.26, .07), (1.31, .035)], (1.0, 0, 0), "glow_amber", 8)
    p = put(r, .35, -.5, 16)
    b(p, (.34, .18, .2), (0, .09, 0), "sky_d sky sky", bevel=0)
    tube(p, [(-.08, .18, 0), (-.07, .24, 0), (.07, .24, 0), (.08, .18, 0)], .012, "steel_l", 3)
    ball(r, (.68, .05, -.48), .055, "poppy", 6)
    bag(r, -1.0, 0, .3, 90, .55, .34, .2)
    bag(r, 1.0, 0, .3, 84, .55, .34, .2, "canvas_d")
    col(r, "Body", (2.5, 1.1, .5), (0, .55, 0))


@model("Post_Fence_4", (4.09, 2.73, 0.53), 1000, middle=False, centre=False)
def fence(r):
    """Mesh between concrete posts. Letters and locks of those who waited."""
    for x in (-1.92, .08):
        s(r, (x, 0, 0), (x, 2.3, 0), .13, "concrete")
        s(r, (x, 2.25, .02), (x, 2.7, -.32), .1, "concrete_l")
        b(r, (.34, .1, .34), (x, .03, 0), "concrete_d", bevel=0)
    for y in (.12, 1.2, 2.22):
        for x0, x1 in ((-2, .08), (.08, 2)):
            s(r, (x0, y, -.02), (x1, y, -.02), .035, "steel_d")["held"] = True
    F, H, y0, st = [], 2.1, .12, .38                                                 # diagonals, one part, seen from both sides
    for x0, x1 in ((-1.86, .02), (.14, 1.99)):
        for sg in (-1, 1):
            u = x0 - H
            while u < x1:
                ax_, bx_ = max(u, x0), min(u + H, x1)
                if bx_ - ax_ > .1:
                    f = (lambda x: y0 + (x - u)) if sg > 0 else (lambda x: y0 + H - (x - u))
                    w = .012
                    for e in (-1, 1):
                        z = -.02 + sg * .008
                        F.append(([(ax_, f(ax_) - w, z), (bx_, f(bx_) - w, z), (bx_, f(bx_) + w, z), (ax_, f(ax_) + w, z)], "steel_l", (0, 0, e)))
                u += st
    skin(r, F)
    for y, z in ((2.45, -.13), (2.57, -.22), (2.68, -.31)):
        tube(r, [(-2, y, z), (.08, y, z), (2, y, z)], .012, "steel_d", 3)["held"] = True
        skin(r, [([(x - .05, y - .05, z), (x + .05, y + .05, z), (x + .03, y - .035, z)], "steel_l", (0, 0, e)) for x in (-1.5, -.9, -.3, .5, 1.1, 1.7) for e in (-1, 1)])
    # letters, ribbons and padlocks
    g = random.Random(2)
    for i, (x, y, k, w) in enumerate(((-1.45, 1.42, "paper", .26), (-1.02, 1.2, "blossom_l", .22), (-.6, 1.55, "paper", .24), (-.45, 1.08, "sky", .2), (.62, 1.36, "paper", .26), (1.05, 1.6, "cream", .22), (1.5, 1.2, "blossom_l", .24))):
        q = bev.grp("set", r, (x, y, -.055), rot=(0, 0, g.uniform(-12, 12)))
        b(q, (w, w * .72, .012), (0, 0, 0), k, bevel=0)["held"] = True
        art(q, (0, 0, -.006), FRONT, [rc(0, .04 - j * .045, w * .7, .014) for j in range(3)] if k != "blossom_l" else [heart(0, 0, .06)], "asphalt" if k != "blossom_l" else "poppy", .012)
    for x, k in ((-1.6, "brass"), (-1.25, "coral"), (.8, "brass"), (1.3, "sky_d"), (1.42, "brass")):
        b(r, (.07, .07, .035), (x, .92, -.045), k, bevel=0)["held"] = True
    for x, k in ((-.75, "poppy"), (.42, "sky")):
        skin(r, [([(x, 2.2, -.05), (x + .05, 2.2, -.05), (x + .1, 1.75, -.07), (x + .03, 1.72, -.07)], k, (0, 0, e)) for e in (-1, 1)])
    turf(r, [(-1.75 + i * .5, (-.1, .1)[i % 2]) for i in range(8)], 5, n=2, h=(.15, .34))
    col(r, "Body", (4.0, 2.4, .2), (0, 1.2, 0))
    NOTES["Post_Fence_4"] = "Along x, joins itself every 4 m (posts at x -1.92 and 0.08). The overhang leans to -z."


# ================================================================ luggage: State_0 closed, State_1 burst open

def luggage(name, size, budget=1000):
    def deco(fn):
        model(name, size, budget, middle=False, centre=False)(fn)
        NOTES[name] = "State_0 closed (centre of its foot at the origin), State_1 burst open; show one of them. No collision. " + (fn.__doc__ or "").strip()
        return fn
    return deco


def tray(p, w, h, d, key, inner, t=.03):
    """Open lower half of a case."""
    boxes(p, [(w, h, t, 0, 0, e * (d / 2 - t / 2), 0) for e in (-1, 1)] + [(t, h, d - 2 * t, e * (w / 2 - t / 2), 0, 0, 0) for e in (-1, 1)], key)
    b(p, (w - 2 * t, h * .4, d - 2 * t), (0, h * .36, 0), inner, bevel=0)


def lid(p, w, h, d, t, key, inner, angle, side=0.0):
    """Lid on the rear edge (+z), angle 0 = closed, seen from inside when it stands open."""
    q = bev.grp("set", p, (side, h - .016, d / 2 - .014), rot=(angle, 0, 0))
    b(q, (w, t, d), (0, t / 2, -d / 2), key, bevel=0)
    art(q, (0, 0, -d / 2), (0, -1, 0), [rc(0, 0, w - .06, d - .06)], inner, .012, (0, 0, 1))
    return q


def corners(p, w, h, d, key, k=.09, y=0.0):
    boxes(p, [(k, k * .9, k, e * (w / 2 - k / 2 + .012), y + v, q * (d / 2 - k / 2 + .012), 0) for e in (-1, 1) for q in (-1, 1) for v in (-.004, h - k * .9 + .012)], key)


@luggage("Bag_A", (1.46, 0.65, 1.39))
def bag_a(r):
    """Grandfather's leather case with straps and stickers: shirts, one sock, an alarm clock."""
    a = group(r, "State_0")
    b(a, (.8, .26, .52), (0, .13, 0), "leather_d leather leather", bevel=.035)
    b(a, (.82, .025, .54), (0, .15, 0), "leather_d", bevel=0)
    for x in (-.22, .22):
        boxes(a, [(.06, .28, .55, x, 0, 0, 0)], "wood_l")
        b(a, (.08, .07, .02), (x, .16, -.28), "brass", bevel=0)
    corners(a, .8, .26, .52, "leather_d")
    tube(a, [(-.1, .13, -.26), (-.08, .13, -.33), (.08, .13, -.33), (.1, .13, -.26)], .018, "leather_d", 4)
    art(a, (0, .26, 0), UP, [dsc(-.02, .08, .08, 9)], "sky", .013, (0, 0, 1))
    art(a, (0, .26, 0), UP, [[(-.09, -.16), (.1, -.19), (.12, -.08), (-.07, -.05)]], "poppy", .013, (0, 0, 1))
    art(a, (0, .26, 0), UP, [star(-.02, .08, .05)], "white", .024, (0, 0, 1))
    art(a, (0, .26, 0), UP, [[(.29, .02), (.37, .06), (.33, .16), (.27, .12)]], "hazard", .013, (0, 0, 1))
    e = put(group(r, "State_1"), .02, .06, 7, .012)
    tray(e, .8, .16, .52, "leather", "coral_d")
    q = lid(e, .8, .16, .52, .1, "leather_d leather leather", "coral", 108)
    boxes(q, [(.06, .012, .55, x, .098, -.26, 0) for x in (-.22, .22)], "wood_l")
    garment(e, (-.12, .12, -.02), "shirt", "white", 12, .8)
    garment(e, (.2, .15, .06), "trousers", "blue", 80, .62)
    b(e, (.3, .08, .22), (-.22, .17, .08), "canvas_d cloth_r cloth_r", bevel=0, rot_y=-9)
    garment(e, (.12, .0, -.55), "shirt", "sky", -24, .85, .025)
    garment(e, (-.62, .0, -.12), "sock", "poppy", 40, 1.0, .03)
    garment(e, (.56, .0, -.1), "pants", "white", -30, 1.0, .028)
    garment(e, (.55, .02, .35), "sock", "hazard", 200, .9, .03)
    q = bev.grp("set", e, (-.42, .1, -.52), rot=(-24, 30, 0))
    c(q, .085, .06, (0, 0, 0), "brass", 9, "z")
    art(q, (0, 0, -.03), FRONT, [dsc(0, 0, .066, 9)], "white", .012)
    art(q, (0, 0, -.03), FRONT, [bar(0, 0, .0, .05, .014), bar(0, 0, .035, .0, .014)], "black", .022)
    for x in (-1, 1):
        ball(q, (x * .05, .095, 0), .032, "brass", 5)


@luggage("Bag_B", (1.56, 0.96, 1.38))
def bag_b(r):
    """Sky blue steamer trunk, far too heavy: books, a teapot, a portrait."""
    a = group(r, "State_0")
    b(a, (1.0, .56, .6), (0, .28, 0), "sky_d sky sky", bevel=0)
    boxes(a, [(.05, .585, .625, x, -.0, 0, 0) for x in (-.3, .3)] + [(1.025, .05, .625, 0, .36, 0, 0)], "wood_d")
    corners(a, 1.0, .56, .6, "brass", .11)
    b(a, (.13, .15, .03), (0, .37, -.32), "brass", bevel=0)
    for e in (-1, 1):
        tube(a, [(e * .5, .22, -.09), (e * .56, .19, -.08), (e * .56, .19, .08), (e * .5, .22, .09)], .018, "leather_d", 4)
    text(a, "LOLA", (0, .565, 0), UP, .1, "white", .24, .013, up=(0, 0, 1))
    e = put(group(r, "State_1"), 0, .05, -8, .012)
    tray(e, 1.0, .37, .6, "sky", "sky_d", .035)
    corners(e, 1.0, .37, .6, "brass", .11)
    q = lid(e, 1.0, .37, .6, .17, "sky_d sky sky", "blossom_l", 100)
    boxes(q, [(.05, .02, .62, x, .165, -.3, 0) for x in (-.3, .3)], "wood_d")
    b(e, (.88, .1, .47), (0, .27, 0), "blossom_d blossom blossom_l", bevel=0)
    for i, (x, z, k, yaw) in enumerate(((-.3, -.05, "red", 10), (-.27, -.04, "petrol", -8), (.02, .08, "hazard", 24), (-.62, -.42, "green", 34), (.12, -.6, "red", -20), (.2, -.56, "petrol_l", 5))):
        y = (.33, .39, .33, .03, .03, .09)[i]
        b(e, (.2, .055, .28), (x, y, z), k, bevel=0, rot_y=yaw)
        b(e, (.19, .035, .272), (x + .012, y, z - .012), "paper", bevel=0, rot_y=yaw)
    kettle(e, (.3, .31, -.02), "white", .1, "sky_d")
    q = bev.grp("set", e, (.66, .19, -.3), rot=(16, -28, 0))
    b(q, (.3, .38, .03), (0, 0, 0), "brass", bevel=0)
    art(q, (0, 0, -.015), FRONT, [rc(0, 0, .23, .31)], "cream", .012)
    art(q, (0, 0, -.015), FRONT, [[(-.09, -.15), (.09, -.15), (.06, -.04), (-.06, -.04)], dsc(0, .035, .055, 8)], "leather", .022)
    skin(e, [([(-.1, .372, -.3), (.18, .372, -.3), (.24, .16, -.33), (.1, .03, -.4), (-.06, .12, -.33)], "blossom", (0, .3, w)) for w in (-1, 1)])


@luggage("Bag_C", (1.57, 0.64, 1.06))
def bag_c(r):
    """The checked bag every family had: a bear, wool, shoes for a child who has outgrown them."""
    a = group(r, "State_0")
    lo, hi = foot(.4, .24, .06), foot(.36, .13, .05)
    taper(a, lo, 0, foot(.41, .25, .06), .34, "white")
    taper(a, foot(.41, .25, .06), .34, hi, .52, "white")
    P = [rc(-.3 + i * .2, .17, .06, .33) for i in range(4)] + [rc(0, y, .72, .05) for y in (.08, .24)]
    art(a, (0, 0, -.245), FRONT, P[:4], "poppy", .013)
    art(a, (0, 0, -.245), FRONT, P[4:], "sky_d", .024)
    art(a, (-.405, 0, 0), LEFT, [rc(x, .17, .06, .33) for x in (-.1, .1)], "poppy", .013)
    art(a, (-.405, 0, 0), LEFT, [rc(0, y, .4, .05) for y in (.08, .24)], "sky_d", .024)
    art(a, (0, .43, -.19), (0, .55, -.83), [rc(-.3 + i * .2, 0, .06, .19) for i in range(4)], "poppy", .013)
    art(a, (0, .43, -.19), (0, .55, -.83), [rc(0, 0, .7, .05)], "sky_d", .024)
    art(a, (0, .52, 0), UP, [rc(0, 0, .64, .025)], "iron", .013, (0, 0, 1))
    for z in (-1, 1):
        tube(a, [(-.17, .36, z * .24), (-.13, .62, z * .07), (.13, .62, z * .07), (.17, .36, z * .24)], .018, "sky_d", 4)
    s(a, (-.33, .012, -.262), (.33, .012, -.262), .024, "poppy")
    e = put(group(r, "State_1"), 0, .05, 9, .012)
    F, g = [], random.Random(5)                                                   # slack bag, torn open like a crown
    n = 12
    lo = [polar(1, 2 * math.pi * i / n) for i in range(n)]
    A = [(x * .44, 0, z * .3) for x, _, z in lo]
    B = [(x * .5, .24 + (.1 if i % 2 else -.02), z * .37) for i, (x, _, z) in enumerate(lo)]
    for i in range(n):
        j = (i + 1) % n
        for w in (1, -1):
            F.append(([A[i], A[j], B[j], B[i]], ("white", "poppy", "white", "sky_d")[i % 4] if w > 0 else "canvas", (w * (A[i][0] + A[j][0]), .1, w * (A[i][2] + A[j][2]))))
    F.append((A, "canvas_d", (0, 1, 0)))
    skin(e, F)
    b(e, (.62, .16, .4), (0, .09, 0), "sky_d sky sky", bevel=0)
    teddy(e, .06, .15, .03, 24, 1.25, "leather")
    for x, y, z, R, k in ((-.24, .24, -.04, .085, "poppy"), (-.52, .085, -.42, .085, "hazard"), (.3, .23, -.1, .07, "mint")):
        ball(e, (x, y, z), R, f"{k}", 7)
    o = tube(e, [(-.52, .1, -.34), (-.36, .02, -.5), (-.1, .02, -.46), (.04, .02, -.62), (.2, .02, -.58)], .014, "hazard", 3)
    for x, yaw in ((.42, 20), (.56, 70)):
        q = put(e, x, -.4, yaw, .0)
        boxes(q, [(.075, .045, .15, 0, 0, 0, 0), (.075, .05, .07, 0, .04, .04, 0)], "poppy")
    b(e, (.36, .035, .3), (-.6, .02, .12), "sky", bevel=0, rot_y=18)
    flat(put(e, -.6, .12, 18), [(rect(-.18, .18, -.15 + i * .1, -.1 + i * .1), "white") for i in range(3)], .049)
    b(e, (.24, .025, .2), (.62, .015, .1), "blossom", bevel=0, rot_y=-22)


@luggage("Bag_D", (1.52, 0.55, 1.12))
def bag_d(r):
    """A sailor's duffel bag, all provisions: sausages, bread, pickles, no clothes at all."""
    a = group(r, "State_0")
    rev(a, [(-.56, .19), (-.5, .235), (.42, .235), (.5, .2), (.56, .1), (.62, .13), (.66, .11)], (0, .22, 0), "olive olive_d canvas", 10, tone=lambda k, i: 2 if k > 3 else (1 if k == 0 or i % 5 == 0 else 0), rot=(0, 0, -90))
    for x in (-.3, .22):
        rev(a, [(x - .03, .245), (x + .03, .245)], (0, .22, 0), "leather", 10, rot=(0, 0, -90))
    tube(a, [(-.3, .44, -.08), (-.2, .53, -.1), (.12, .53, -.1), (.22, .44, -.08)], .022, "leather", 4)
    art(a, (0, .425, -.0), UP, [star(-.04, .02, .1)], "white", .025, (0, 0, 1))
    for q in (-1, 1):
        b(a, (.7, .06, .08), (-.05, .02, q * .13), "olive_d", bevel=0)
    e = put(group(r, "State_1"), -.02, .02, -9, .012)
    rev(e, [(-.55, .2), (-.48, .235), (-.05, .22), (.12, .26), (.2, .19), (.0, .14)], (-.1, .2, .05), "olive_d olive canvas_d black", 9, tone=lambda k, i: 3 if k > 4 else (2 if k == 3 else (1 if (i + k) % 4 else 0)), jag=lambda k, i: .05 * (i % 2) if k in (3, 4) else 0, rot=(0, 0, -90))
    P = [(.1, .16, .05), (.28, .08, -.02), (.4, .045, -.14), (.42, .045, -.32), (.28, .045, -.46), (.1, .045, -.5), (-.06, .045, -.42)]
    for i in range(6):                                                              # chain of sausages
        p0, p1 = Vector(P[i]), Vector(P[i + 1])
        d = p1 - p0
        log(e, tuple(p0 + d * .08), tuple(p1 - d * .08), .045, "coral_d coral", 6)
        ball(e, tuple(p1), .022, "coral_d", 4)
    log(e, (.3, .085, .32), (.68, .085, .2), .085, "brass straw", 8, r1=.07)
    for t in (.3, .5, .7):
        x, z = .3 + .38 * t, .32 - .12 * t
        b(e, (.03, .02, .11), (x, .166, z), "straw_l", bevel=0, rot_y=30)
    c(e, .085, .2, (-.38, .1, -.42), "grass_l", 9)                                 # pickles
    c(e, .09, .04, (-.38, .215, -.42), "poppy", 9)
    art(e, (-.38, .1, -.506), FRONT, [rc(0, 0, .11, .09)], "white", .014)
    c(e, .085, .2, (-.62, .085, -.2), "hazard", 9, "x")
    c(e, .09, .04, (-.5, .085, -.2), "white", 9, "x")
    prismz(e, [(.5, .012), (.78, .012), (.5, .14)], -.14, .02, "hazard")             # cheese
    ball(e, (.6, .06, -.4), .06, "poppy", 6)
    ball(e, (.74, .055, -.3), .055, "grass_l", 6)
    ball(e, (-.12, .06, -.62), .06, "poppy", 6)


@luggage("Bag_E", (1.44, 0.62, 1.22))
def bag_e(r):
    """A round hat box with a ribbon. Under the hat: all the letters he never sent."""
    a = group(r, "State_0")
    c(a, .3, .36, (0, .18, 0), "blossom", 14)
    rev(a, [(.28, .3), (.28, .325), (.4, .325), (.41, .29)], (0, 0, 0), "coral", 14)
    for q in (0, 1):
        u = (.09, .42, .66) if q else (.66, .428, .09)
        b(a, u, (0, u[1] / 2 - .001, 0), "white", bevel=0)
    for x, w in ((-.1, 28), (.1, -28)):
        b(a, (.2, .06, .11), (x, .455, 0), "white", bevel=0, rot=(0, 0, w))
    b(a, (.075, .08, .09), (0, .45, 0), "canvas", bevel=0)
    e = put(group(r, "State_1"), 0, .04, 13, .012)
    n = 14
    rev(e, [(0, .295), (.36, .295), (.36, .265), (.1, .265), (.1, 0)], (0, 0, 0), "blossom coral_d", n, tone=lambda k, i: 1 if k > 1 else 0)
    c(e, .25, .14, (0, .16, 0), "blossom_l", 9)
    q = bev.grp("set", e, (.38, .3, .26), rot=(-62, 40, 0))                          # its lid leans on it
    rev(q, [(-.055, .325), (.055, .325), (.06, .29)], (0, 0, 0), "coral", n)
    b(q, (.64, .015, .09), (0, .066, 0), "white", bevel=0)
    q = bev.grp("set", e, (-.08, .3, .02), rot=(-14, 0, 8))                           # the hat
    rev(q, [(0, .27), (.03, .28), (.035, .15), (.09, .15), (.2, .13), (.23, .06), (.22, 0)], (0, 0, 0), "petrol_d poppy", 11, tone=lambda k, i: 1 if k == 2 else 0)
    cone(q, (.13, .06, -.06), .035, .28, "white", 3, rot=(-22, 0, -20))
    g = random.Random(6)
    for i, (x, z) in enumerate(((-.42, -.38), (-.2, -.52), (.06, -.44), (.3, -.52), (.5, -.3), (-.55, -.12), (-.5, .22), (.14, -.62), (.6, -.05), (-.34, -.2))):
        q = bev.grp("set", e, (x, .012 + .006 * (i % 3), z), rot_y=g.uniform(-60, 60))
        b(q, (.2, .016, .135), (0, .008, 0), ("white", "blossom_l", "cream", "sky")[i % 4], bevel=0)
        art(q, (0, .016, 0), UP, [[(-.1, .066), (0, -.012), (.1, .066), (.085, .066), (0, .004), (-.085, .066)]] if i % 3 else [heart(0, 0, .04)], "canvas_d" if i % 3 else "poppy", .012, (0, 0, 1))
    skin(e, [([(-.3, .2, -.12), (-.28, .28, -.14), (-.62, .035, -.34), (-.7, .03, -.28)], "white", (0, w, -w * .3)) for w in (-1, 1)])


@model("Bag_Cart", (2.08, 1.35, 1.01), 1200)
def bagcart(r):
    """Porter's cart, loaded for a train that never had a platform."""
    b(r, (1.9, .07, .95), (0, .33, 0), "steel_d steel steel_l", bevel=0)
    b(r, (1.96, .1, 1.01), (0, .3, 0), "poppy", bevel=0)
    for x in (-.65, .65):
        for z in (-.4, .4):
            c(r, .15, .08, (x, .15, z), "rubber", 9, "z")
            c(r, .07, .1, (x, .15, z), "steel_l", 6, "z")
            b(r, (.06, .2, .05), (x, .26, z * .86), "steel_d", bevel=0)
    tube(r, [(.9, .34, -.38), (1.08, 1.12, -.38), (1.08, 1.12, .38), (.9, .34, .38)], .025, "steel_l", 5)
    s(r, (.99, .73, -.38), (.99, .73, .38), .035, "steel_l")
    p = put(r, -.42, 0, 3, .37)                                                      # bottom: the trunk
    b(p, (.92, .44, .7), (0, .22, 0), "petrol_d petrol petrol", bevel=0)
    boxes(p, [(.05, .46, .725, x, 0, 0, 0) for x in (-.26, .26)], "leather")
    corners(p, .92, .44, .7, "brass", .1)
    p = put(r, .42, -.05, -4, .37)
    b(p, (.62, .24, .74), (0, .12, 0), "leather_d leather leather", bevel=.03)
    b(p, (.64, .025, .76), (0, .13, 0), "leather_d", bevel=0)
    p = put(r, .44, .02, 5, .61)
    b(p, (.56, .22, .5), (0, .11, 0), "hazard_d hazard hazard", bevel=0)
    boxes(p, [(.05, .235, .52, e * .16, 0, 0, 0) for e in (-1, 1)], "white")
    p = put(r, -.5, .04, -7, .82)
    b(p, (.66, .2, .46), (0, .1, 0), "poppy", bevel=0)
    corners(p, .66, .2, .46, "white", .07)
    tube(p, [(-.08, .1, -.23), (-.07, .1, -.29), (.07, .1, -.29), (.08, .1, -.23)], .015, "leather_d", 3)
    c(r, .19, .22, (-.42, 1.13, .05), "blossom", 11)
    rev(r, [(1.2, .205), (1.29, .205), (1.295, .18)], (-.42, 0, .05), "coral", 11)
    q = bev.grp("set", r, (.42, .84, .0), rot=(0, 28, 0))                              # bird cage, door open, nobody home
    c(q, .17, .03, (0, .015, 0), "brass", 9)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(q, polar(.155, a, .02), polar(.155, a, .34), .014, "brass")
        s(q, polar(.155, a, .335), (0, .47, 0), .014, "brass")
    hoop(q, .155, .012, (0, .34, 0), "brass", 8, 3)
    ball(q, (0, .48, 0), .03, "brass", 5)
    s(q, (-.1, .15, 0), (.1, .15, 0), .018, "wood_d")["held"] = True
    b(r, (.02, .12, .18), (-.888, .66, -.16), "white", bevel=0)
    art(r, (-.898, .66, -.16), LEFT, [rc(0, .02, .12, .015), rc(0, -.02, .12, .015)], "red", .012)
    garment(r, (-.1, .84, -.38), "sock", "poppy", 12, .8, .03, up=True)["held"] = True
    col(r, "Body", (1.95, 1.2, 1.0), (0, .6, 0))


@model("Desk_Visa", (2.39, 2.21, 1.86), 1300)
def visa(r):
    """The stamp that opens the border. The clerk left it on the pad, and went himself."""
    lamp_ = group(r, "Light_Lamp")
    b(r, (2.1, .1, .8), (0, .05, .05), "iron", bevel=0)
    b(r, (2.16, .66, .84), (0, .42, .05), "petrol_d petrol petrol", bevel=.02)
    art(r, (0, .43, -.37), FRONT, [rc(-.7, 0, .62, .5), rc(0, 0, .62, .5), rc(.7, 0, .62, .5)], "petrol_l", .012)
    art(r, (0, .43, -.37), FRONT, [rc(0, 0, .2, .2)], "hazard", .024)
    art(r, (0, .43, -.37), FRONT, [star(0, -.005, .075)], "petrol_d", .036)
    art(r, (-1.08, .43, .05), LEFT, [rc(0, 0, .66, .5)], "petrol_l", .012)
    b(r, (2.36, .07, 1.0), (0, .79, .0), "wood_d wood_l wood_l", bevel=0)
    flat(r, [(rect(-.82, .82, -.36, .32), "mint_d")], .84)
    # the stamp on its pad and the paper it hits
    b(r, (.5, .04, .4), (-.1, .86, -.1), "white", bevel=0)
    art(r, (-.1, .88, -.1), UP, [rc(0, .13, .36, .025), rc(-.05, .09, .26, .02), rc(0, -.14, .36, .02)], "asphalt", .012, (0, 0, 1))
    a = pivot(r, "Anim_Stamp", (-.1, .9, -.1))
    b(a, (.3, .09, .22), (0, .055, 0), "poppy", bevel=0)["held"] = True
    b(a, (.32, .05, .24), (0, .12, 0), "wood_d wood wood_l", bevel=0)
    rev(a, [(.14, .05), (.26, .038), (.32, .075), (.4, .085), (.45, .04), (.455, 0)], (0, 0, 0), "wood_d wood_l", 9, tone=lambda k, i: i % 2)
    b(r, (.34, .05, .26), (.42, .86, -.14), "iron", bevel=0)
    flat(put(r, .42, -.14), [(rect(-.14, .14, -.1, .1), "red")], .896)
    # done and not done
    paperpile(r, (-.7, .84, .12), 5, .32, .24, 4)
    paperpile(r, (.8, .84, .12), 1, .32, .24, 7)
    c(r, .075, .05, (.78, .85, -.28), "brass", 9)                                   # bell
    ball(r, (.78, .875, -.28), .055, "brass", 8)
    b(r, (.44, .15, .05), (-.7, .92, -.36), "wood_d wood wood_l", bevel=0)
    text(r, "NEXT", (-.7, .92, -.385), FRONT, .06, "white", .24, .012)
    # lamp
    s(r, (.3, .82, .3), (.3, 1.22, .3), .035, "brass")
    s(r, (.3, 1.22, .3), (.12, 1.4, .12), .035, "brass")
    c(r, .09, .03, (.3, .84, .3), "brass", 8)
    rev(r, [(1.3, .17), (1.42, .07), (1.46, .05)], (.1, 0, .1), "green", 9)
    c(lamp_, .14, .03, (.1, 1.3, .1), "glow_window", 9)
    # board behind the desk
    for x in (-.85, .85):
        s(r, (x, .7, .42), (x, 2.2, .42), .06, "steel_d")
    b(r, (2.0, .56, .06), (0, 1.93, .4), "petrol_d white white", bevel=0)
    text(r, "EXIT VISA", (0, 2.02, .37), FRONT, .125, "poppy", .24, .013)
    text(r, "ONE PER LIFE", (0, 1.77, .37), FRONT, .06, "petrol_d", .22, .013)
    # his chair, pushed back, and what was refused
    steelchair(r, .35, .78, 12, "poppy")
    rev(r, [(0, .14), (.42, .19), (.41, .16)], (1.02, 0, -.62), "steel_d steel", 9, tone=lambda k, i: i % 2)
    for i, (x, y, z) in enumerate(((1.0, .43, -.6), (1.08, .47, -.67), (.72, .05, -.7), (1.12, .4, -.55))):
        bev.blob("p", (.08, .065, .08), (x, y, z), m("paper"), r, seed=i, subdiv=1, jit=.2)
    col(r, "Desk", (2.3, .85, .95), (0, .42, .02))
    NOTES["Desk_Visa"] = "Applicants stand at -z. Anim_Stamp rests 1 cm above the paper at (-0.115, 0.9, -0.222); lift it 0.35 m and let it fall. Light_Lamp is the desk lamp."


# ================================================================ the far side: everything ready for guests

def petals(r, seed, n, X, Z, y=.03, keys=("blossom", "blossom_l"), hole=0.0):
    g, P = random.Random(seed), []
    for _ in range(n):
        a, q = g.uniform(0, 6.28), math.sqrt(g.uniform(hole, 1))
        x, z, k, w = math.cos(a) * q * X, math.sin(a) * q * Z, g.uniform(.05, .1), g.uniform(0, 6.28)
        P.append(([(x + math.cos(w + t) * k * f, z + math.sin(w + t) * k * f) for t, f in ((0, 1.1), (1.5, .6), (3.14, .9), (4.7, .6))], g.choice(keys)))
    return flat(r, P, y)


def cherry(name, size, seed, trunk, limbs, clouds, note, extra=None):
    def fn(r):
        cr = group(r, "Crown")
        bev.loft("p", trunk, (0, 0, 0), ms("bark"), r, 7)
        for p0, p1, w in limbs:
            s(r, p0, p1, w, "bark")
        for i, (x, y, z, R, h) in enumerate(clouds):
            bev.blob("p", (R, h, R), (x, y, z), ms(("blossom_d blossom blossom_l", "coral_d blossom_d blossom", "blossom_d blossom blossom_l")[i % 3]), cr, seed=seed + i, subdiv=2, jit=.17)["held"] = True
        for a in (.4, 2.2, 3.9, 5.3):                                                # roots
            s(r, polar(.12, a, .2), polar(.5, a, -.02), .13, "bark")
        petals(r, seed, 42, size[0] * .4, size[2] * .4, hole=.03)
        if extra:
            extra(r)
        col(r, "Trunk", (.5, 2.6, .5), (0, 1.3, 0))
    fn.__doc__ = note
    model(name, size, 900, middle=False, centre=False)(fn)
    NOTES[name] = "Trunk at the origin. Crown is a mesh of its own (fades), it starts above 2.6 m, with gaps between its clouds. " + note


def swing(r):
    for x in (-2.02, -1.42):
        s(r, (x, .55, .32), (x, 3.0, .32), .025, "canvas")["held"] = True
    b(r, (.74, .06, .28), (-1.72, .54, .32), "coral_d coral coral", bevel=0)["held"] = True


cherry("Far_Cherry_A", (5.2, 5.6, 5.0), 31, [(0, .3, 0, 0), (.4, .2, .02, 0), (1.5, .17, -.08, .04), (2.5, .15, .05, .02), (3.5, .1, .0, -.05), (4.4, .06, .1, 0)],
       [((0, 2.3, 0), (1.45, 3.35, .5), .1), ((0, 2.45, 0), (-1.4, 3.4, -.55), .1), ((0, 2.6, 0), (.45, 3.4, -1.45), .09), ((0, 2.7, 0), (-.5, 3.5, 1.45), .09), ((1.0, 3.0, .35), (1.95, 3.35, -.4), .06)],
       [(1.55, 3.6, .75, .95, .62), (-1.6, 3.6, -.7, .95, .64), (.55, 3.6, -1.6, .88, .58), (-.7, 3.75, 1.6, .92, .6), (.1, 4.8, .05, 1.05, .74), (2.0, 3.65, -.6, .62, .42), (-1.75, 3.95, .55, .6, .42)],
       "Straight, for the avenue.")
cherry("Far_Cherry_B", (5.6, 5.1, 5.0), 77, [(0, .32, 0, 0), (.4, .22, .05, 0), (1.4, .19, .28, .05), (2.3, .17, .3, .1), (2.9, .13, .1, .05)],
       [((.3, 2.2, .1), (1.75, 3.2, .3), .11), ((.15, 2.75, .05), (-2.3, 3.05, .33), .12), ((.1, 2.8, .05), (.5, 3.5, 1.5), .09), ((.1, 2.8, .05), (-.4, 3.5, -1.5), .09), ((-.9, 2.95, .2), (-1.2, 3.7, .2), .07)],
       [(1.85, 3.5, .45, 1.0, .64), (-2.05, 3.55, .5, .8, .5), (.65, 3.7, 1.65, .92, .58), (-.45, 3.65, -1.6, .95, .6), (.2, 4.4, -.1, 1.05, .68), (1.3, 3.55, -1.1, .7, .45), (-1.05, 4.05, .4, .72, .5)],
       "Leans and spreads, a swing hangs on its long branch (over -x).", swing)


@model("Far_Table", (3.5, 1.3, 2.17), 1000)
def fartable(r):
    """Laid for ten, fresh every morning, with a name card for everybody who was on the list."""
    b(r, (3.3, .06, 1.0), (0, .74, 0), "wood_d", bevel=0)
    W, D, Y0 = 1.72, .56, .805
    n = 9
    F = [([(-W, Y0, -D), (W, Y0, -D), (W, Y0, D), (-W, Y0, D)], "white", (0, 1, 0))]
    for e in (-1, 1):
        for i in range(n):
            x0, x1 = -W + 2 * W * i / n, -W + 2 * W * (i + 1) / n
            F.append(([(x0, Y0, e * D), (x1, Y0, e * D), (x1, .5 - .04 * ((i + 1) % 2), e * (D + .03 * ((i + 1) % 2))), (x0, .5 - .04 * (i % 2), e * (D + .03 * (i % 2)))], "white", (0, 0, e)))
        F.append(([(e * W, Y0, -D), (e * W, Y0, D), (e * (W + .03), .48, D), (e * (W + .03), .48, -D)], "white", (e, 0, 0)))
    skin(r, F)
    flat(r, [(rect(-W, W, -.16, .16), "blossom")], .818)
    for x in (-1.25, 1.25):
        for z in (-.38, .38):
            s(r, (x, 0, z), (x, .73, z), .08, "wood_l")
    P, Q, K, N = [], [], [], []
    for i in range(5):
        for e in (-1, 1):
            if (i, e) == (3, -1):
                continue
            x = -1.34 + i * .67
            P.append((dsc(x, e * .36, .145, 9), "sky"))
            Q.append((dsc(x, e * .36, .1, 9), "white"))
            K += [(rect(x + .19, x + .21, e * .36 - .1, e * .36 + .1), "steel_l"), (rect(x - .21, x - .19, e * .36 - .1, e * .36 + .1), "steel_l")]
            N.append((.1, .065, .02, x, .798, e * .19, 0))
    flat(r, P, .818), flat(r, Q, .829), flat(r, K, .8185)
    boxes(r, N, "cream")
    # cake under a cover, jug of tulips, bread
    rev(r, [(0, .06), (.08, .05), (.1, .2), (.12, .2)], (.1, .82, 0), "white", 9)
    rev(r, [(0, .17), (.09, .17), (.1, .14), (.17, .13), (.18, 0)], (.1, .94, 0), "blossom_l coral", 9, tone=lambda k, i: 1 if k == 1 else 0)
    blooms(r, [(.1 + math.cos(a) * .08, 1.14, math.sin(a) * .08) for a in (0, 2.1, 4.2)], .035, "poppy", 2)
    rev(r, [(0, .06), (.1, .09), (.2, .055), (.24, .07)], (-.72, .82, 0), "sky white", 8, tone=lambda k, i: 1 if k == 1 else 0)
    flowers(put(r, 0, 0, 0, 1.03), [(-.77, .0), (-.68, .04), (-.7, -.05), (-.74, .06)], 5, key="coral hazard blossom", h=(.14, .27), R=(.055, .075), blades=0)
    log(r, (.75, .87, -.04), (1.05, .87, .05), .06, "brass straw", 7)
    c(r, .05, .2, (1.35, .92, .02), "glass", 7)
    for x in (-1.2, .52):
        c(r, .03, .11, (x, .87, 0), "cream", 6)
        cone(r, (x, .92, 0), .016, .05, "hazard", 4)
    # two benches, painted
    for e, k in ((-1, "coral"), (1, "mint")):
        z = e * .92
        b(r, (3.0, .055, .3), (0, .44, z), f"{k}_d {k} {k}", bevel=0)
        boxes(r, [(.06, .42, .26, x, 0, z, 0) for x in (-1.3, 1.3)] + [(2.6, .07, .04, 0, .26, z, 0)], k + "_d")
    b(r, (.34, .06, .3), (.68, .49, -.93), "hazard", bevel=0, rot_y=8)
    petals(r, 5, 12, 1.7, 1.1, .03)
    col(r, "Table", (3.4, .85, 1.1), (0, .42, 0))
    for e in (-1, 1):
        col(r, "Bench", (3.0, .46, .3), (0, .23, e * .92))


@model("Far_Lampions_6", (6.4, 3.57, 0.66), 1000, middle=False)
def lampions(r):
    """Paper lanterns over the lane, lit every evening for nobody."""
    lamp_ = group(r, "Light_Lamp")
    for e in (-1, 1):
        x = e * 3.0
        rev(r, [(0, .2), (.22, .17), (.22, .05), (3.45, .035)], (x, 0, 0), "coral white", 8, tone=lambda k, i: 0 if k < 2 else i % 2)
        ball(r, (x, 3.5, 0), .07, "hazard", 6)
    pts = sag((-3, 3.38, 0), (3, 3.38, 0), .55, 12)
    tube(r, pts, .014, "iron", 3)["held"] = True
    glow = ("glow_window", "glow_amber", "glow_white", "glow_window", "glow_amber")
    paper = ("coral", "sky", "blossom", "hazard", "mint")
    for i in range(5):
        x, y, z = pts[2 + i * 2]
        R = (.3, .24, .33, .25, .29)[i]
        y -= R + .1
        tall = 1.25 if i % 2 else .95
        rev(lamp_, [(-R * tall * .62, R * .8), (0, R), (R * tall * .62, R * .8)], (x, y, z), glow[i], 8)["held"] = True
        for q in (-1, 1):                                                              # coloured paper above and below the glow
            rev(r, [(q * R * tall * .58, R * .87), (q * R * tall, R * .4)], (x, y, z), paper[i], 8)["held"] = True
        s(r, (x, y + R * tall * .95, z), (x, y + R + .12, z), .02, "iron")["held"] = True
        skin(r, [([(x - .03, y - R * tall, z), (x + .03, y - R * tall, z), (x + .015, y - R * tall - .14, z), (x - .015, y - R * tall - .14, z)], paper[i], (0, 0, e)) for e in (-1, 1)])
    flowers(r, [(-3.12, -.12), (-2.9, .14), (3.12, -.1), (2.88, .1)], 4, key="blossom hazard", h=(.2, .32), R=(.06, .09))
    for e in (-1, 1):
        col(r, "Post", (.3, 3.4, .3), (e * 3.0, 1.7, 0))
    NOTES["Far_Lampions_6"] = "Along x, posts at x -3 and 3 (a chain: next one 6.5 m on). Lanterns hang above 2.3 m."


@model("Far_Planter", (1.42, 1.01, 0.76), 800)
def planter(r):
    """Tub of tulips in a painted box, labelled for people who might not know the flower."""
    b(r, (1.24, .1, .6), (0, .05, 0), "petrol_d", bevel=0)
    n = 6
    for e in (-1, 1):
        boxes(r, [(1.3 / n - .015, .42, .05, -.65 + 1.3 / n * (i + .5), .08, e * .31, i % 2) for i in range(n)], "sky white")
        boxes(r, [(.05, .42, .19, e * .635, .08, -.195 + i * .195, i % 2) for i in range(3)], "white sky")
    b(r, (1.4, .05, .1), (0, .52, -.33), "white", bevel=0)
    b(r, (1.4, .05, .1), (0, .52, .33), "white", bevel=0)
    for e in (-1, 1):
        b(r, (.1, .05, .56), (e * .65, .52, 0), "white", bevel=0)
    b(r, (1.2, .4, .56), (0, .28, 0), "soil", bevel=0)
    g = random.Random(4)
    for i in range(13):                                                              # tulips: closed cups
        x, z, h = -.5 + (i % 5) * .25 + g.uniform(-.05, .05), (-.17, .02, .19)[i // 5] + g.uniform(-.03, .03), g.uniform(.24, .42)
        s(r, (x, .46, z), (x, .48 + h, z), .02, "green")
        rev(r, [(-.05, .02), (.01, .062), (.09, .045)], (x, .5 + h, z), ("poppy", "hazard", "blossom", "coral")[g.randrange(4)], 5)
    turf(r, [(-.5 + (i % 6) * .2, (-.16, .14)[i // 6]) for i in range(12)], 5, "green grass", (.14, .28), .045, .47, 2)
    s(r, (.42, .4, -.24), (.42, .78, -.26), .025, "wood_l")
    b(r, (.3, .16, .02), (.42, .8, -.275), "white", bevel=0)
    text(r, "TULIP", (.42, .8, -.285), FRONT, .035, "petrol", .24, .012)
    col(r, "Body", (1.35, .6, .7), (0, .3, 0))


@model("Far_Bench", (1.86, 1, 0.81), 700)
def bench(r):
    """White bench with a cushion, a rug and a sign: reserved for you."""
    for x in (-.8, .8):
        tube(r, [(x, 0, -.34), (x, .42, -.36), (x, .62, -.36), (x, .64, .16)], .03, "petrol", 5)
        tube(r, [(x, 0, .3), (x, .42, .18), (x, .98, .36)], .03, "petrol", 5)
        s(r, (x, .4, -.35), (x, .4, .2), .05, "petrol")
    for i in range(4):
        b(r, (1.86, .035, .11), (0, .435, -.29 + i * .135), "canvas white white", bevel=0)
    for i in range(3):
        b(r, (1.86, .11, .035), (0, .6 + i * .15, .235 + i * .05), "canvas white white", bevel=0, rot=(18, 0, 0))
    b(r, (.4, .38, .13), (-.6, .65, .13), "coral_d coral coral", bevel=.03, rot=(16, 0, 6))
    F = []
    for e in (-1, 1):                                                                # a folded rug over the back
        F += [([(.45, 1.0, .33 + e * .035), (.82, 1.0, .33 + e * .035), (.82, .62, .22 + e * .035), (.45, .6, .22 + e * .035)], "mint", (0, 0, e))]
    F += [([(.45, .985, .29), (.82, .985, .29), (.82, .985, .4), (.45, .985, .4)], "mint", (0, 1, 0))]
    skin(r, F)
    skin(r, [([(.45 + j * .37 * .72 + .03, 1.002 - .38 * i_ * .98, .29 - .11 * i_ * .98) for j, i_ in ((0, 0), (.25, 0), (.25, 1), (0, 1))], "white", (0, 0, -1))])
    b(r, (.3, .035, .2), (.12, .47, -.1), "sky", bevel=0, rot_y=12)
    b(r, (.28, .02, .18), (.125, .495, -.1), "paper", bevel=0, rot_y=12)
    b(r, (.46, .2, .02), (0, .3, -.375), "hazard", bevel=0)
    boxes(r, [(.02, .12, .05, x, .36, -.352, 0) for x in (-.16, .16)], "iron")
    text(r, "FOR YOU", (0, .3, -.385), FRONT, .042, "petrol_d", .24, .012)
    petals(r, 9, 14, .95, .42)
    col(r, "Body", (1.9, .7, .7), (0, .35, 0))


@model("Far_Fountain", (3.84, 2.21, 3.8), 1000)
def fountain(r):
    """Paper boats sail in it, one for every family that was expected."""
    n = 12
    rev(r, [(0, 1.9), (.12, 1.9), (.12, 1.72), (.5, 1.66), (.56, 1.8), (.64, 1.8), (.64, 1.5), (.2, 1.46)], (0, 0, 0), "canvas cream white", n, tone=lambda k, i: 2 if k in (1, 5) else (0 if k in (4, 6) else 1))
    flat(r, [([polar(1.49, 2 * math.pi * i / n)[::2] for i in range(n)], "sky")], .47)
    for i in range(n):
        a = 2 * math.pi * (i + .5) / n
        R = 1.69 * math.cos(math.pi / n)
        art(r, (math.cos(a) * R, .31, math.sin(a) * R), (math.cos(a), .155, math.sin(a)), [[(0, .11), (.11, 0), (0, -.11), (-.11, 0)]], ("coral", "sky_d")[i % 2], .02)
    rev(r, [(.3, .34), (.62, .26), (.74, .15), (1.1, .12), (1.18, .2), (1.32, .66), (1.4, .72), (1.4, .62), (1.32, .5)], (0, 0, 0), "cream white", 10, tone=lambda k, i: 1 if k in (4, 6) else i % 2)
    c(r, .61, .03, (0, 1.35, 0), "sky", 10)
    rev(r, [(1.3, .09), (1.6, .08), (1.66, .16), (1.78, .26), (1.82, .2)], (0, 0, 0), "white cream", 9, tone=lambda k, i: i % 2)
    q = pigeon(r, (0, 1.8, 0), 40, "white canvas")                                     # a dove on top
    q.scale = (1.7, 1.7, 1.7)
    for i in range(6):                                                               # falling water and the rings it makes
        a = 2 * math.pi * (i + .5) / 6
        A = [polar(.68, a, 1.42), polar(.82, a, 1.38), polar(.93, a, 1.15), polar(1.0, a, .47)]
        t, F = Vector((-math.sin(a), 0, math.cos(a))), []
        for k, (p0, p1) in enumerate(zip(A, A[1:])):
            u, v = t * (.1 - .02 * k), t * (.08 - .02 * k)
            for e in (-1, 1):
                F.append(([tuple(Vector(p0) - u), tuple(Vector(p0) + u), tuple(Vector(p1) + v), tuple(Vector(p1) - v)], "white", (math.cos(a) * e, .6 * e, math.sin(a) * e)))
        skin(r, F)
        x, _, z = polar(1.02, a)
        flat(r, [([(x + math.sin(q) * k, z + math.cos(q) * k) for q, k in ((j * .785, .15), (j * .785, .11), (j * .785 + .785, .11), (j * .785 + .785, .15))], "white") for j in range(8) if j % 4 != 3], .482)
    for i, (a, k) in enumerate(((.5, "white"), (1.7, "hazard"), (3.1, "coral"), (4.0, "white"), (5.2, "blossom"))):
        p = put(r, *polar(1.24, a)[::2], yaw=i * 50, y=.46)
        skin(p, [([(-.16, .1, 0), (.16, .1, 0), (.09, .0, e * .05), (-.09, .0, e * .05)], k, (0, .1, e)) for e in (-1, 1)] + [([(-.07, .05, 0), (.07, .05, 0), (0, .19, 0)], k, (0, 0, e)) for e in (-1, 1)])
    petals(r, 12, 14, 1.9, 1.9, .03, hole=.93)
    col(r, "Basin", (3.4, .65, 1.6), (0, .32, 0))
    col(r, "Basin", (3.4, .65, 1.6), (0, .32, 0), 60)
    col(r, "Basin", (3.4, .65, 1.6), (0, .32, 0), 120)


@model("Far_Signpost", (2.12, 3.06, 0.84), 700)
def signpost(r):
    """Every arm points to something good."""
    rev(r, [(0, .28), (.16, .24), (.2, .09), (2.9, .06)], (0, 0, 0), "cream white", 8, tone=lambda k, i: 0 if k < 2 else i % 2)
    ball(r, (0, 2.96, 0), .1, "coral", 7)
    for y, w, k, word, yaw, sg in ((2.64, 1.05, "coral", "CAKE", 6, 1), (2.3, 1.12, "sky_d", "LAKE", -8, -1), (1.96, 1.05, "green", "BEDS", -7, 1), (1.62, 1.05, "hazard", "HOME", 7, -1)):
        q = bev.grp("set", r, (0, y, -.085), rot_y=yaw)
        x0, x1 = -.16, w - .02
        P = [(x0, -.12), (x1 - .14, -.12), (x1, 0), (x1 - .14, .12), (x0, .12)]
        prismz(q, [(sg * a, e) for a, e in P], -.025, .025, k)
        text(q, word, (sg * (w * .42), 0, -.025), FRONT, .09, "petrol_d" if k == "hazard" else "white", .24, .012)
    rev(r, [(.0, .3), (.1, .34), (.1, .22)], (0, 0, 0), "concrete_l", 9)
    flowers(r, [(-.3, -.22), (.3, -.18), (.24, .28), (-.26, .26), (0, -.36)], 7, key="blossom hazard white", h=(.2, .34), R=(.06, .09), blades=2)
    col(r, "Post", (.4, 2.9, .4), (0, 1.45, 0))


@model("Far_Hedge_4", (4, 1.08, 1.02), 700, middle=False)
def hedge(r):
    """Clipped to the centimetre. Still."""
    g = random.Random(8)
    n = 10
    X = [-2 + 4 * i / n for i in range(n + 1)]
    prof = [(-.4, 0), (-.43, .5), (-.36, .98), (0, 1.06), (.36, .98), (.43, .5), (.4, 0)]
    G = [[(x, max(0, y + (g.uniform(-.008, .008) if 0 < i < n and y else 0)), z + (g.uniform(-.012, .012) if 0 < i < n else 0)) for z, y in prof] for i, x in enumerate(X)]
    F = []
    for i in range(n):
        for j in range(len(prof) - 1):
            q = [G[i][j], G[i + 1][j], G[i + 1][j + 1], G[i][j + 1]]
            k = g.choice(("green", "grass_d")) if j not in (2, 3) else g.choice(("grass", "grass_l", "grass"))
            look = (0, .2, -1) if j < 2 else ((0, 1, 0) if j in (2, 3) else (0, .2, 1))
            F += [(q[:3], k, look), ([q[0], q[2], q[3]], k, look)]
    skin(r, F)
    for e in (-1, 1):
        prismx = [(e * 1.995, y, z) for z, y in prof]
        skin(r, [(prismx, "grass_d", (e, 0, 0))])
    P = []
    for i in range(30):                                                              # small white and pink flowers in it
        x = -1.85 + i * .127
        j = g.choice((1, 1, 0, 2))
        z, y = ((-.425, g.uniform(.12, .5)), (-.41, g.uniform(.5, .9)), (g.uniform(-.3, .3), 1.045))[j]
        P.append(("head", x, y, z - (.02 if j < 2 else 0), g.uniform(.045, .07), 4, g.randrange(9999), g.choice(("white", "blossom", "white"))))
    meadow(r, P)
    turf(r, [(-1.8 + i * .52, -.45) for i in range(8)], 4, n=2, h=(.1, .22))
    col(r, "Body", (4.0, 1.0, .8), (0, .5, 0))
    NOTES["Far_Hedge_4"] = "Along x, joins itself every 4 m."


@model("Far_WelcomeArch", (7.1, 4.83, 1.16), 1000)
def arch(r):
    """Repainted every spring. Below it, in small letters: at last."""
    lamp_ = group(r, "Light_Lamp")
    H = 3.45
    for e in (-1, 1):
        x = e * 3.0
        b(r, (.95, .5, .95), (x, .25, 0), "cream white white", bevel=0)
        for z in (-.28, .28):
            for q in (-.28, .28):
                s(r, (x + q, .48, z), (x + q, H, z), .1, "white")
        for i in range(4):                                                           # lattice for the roses
            y = .55 + i * .72
            s(r, (x - .28, y, -.28), (x + .28, y + .72, -.28), .045, "mint")
            s(r, (x + .28, y, -.28), (x - .28, y + .72, -.28), .045, "mint")
        b(r, (.8, .12, .8), (x, H, 0), "coral_d coral coral", bevel=0)
        bev.blob("p", (.4, .7, .4), (x + e * .12, .95, -.05), ms("green grass_d grass"), r, seed=5 + e, subdiv=1, jit=.24)
        bev.blob("p", (.3, .55, .32), (x - e * .1, 1.95, .02), ms("green grass_d grass"), r, seed=8 + e, subdiv=1, jit=.24)
        g = random.Random(5 + e)
        meadow(r, [("head", x + g.uniform(-.34, .34) + e * .04, .62 + i * .17, -.42 - .05 * (i % 2), g.uniform(.09, .13), 4, i, ("poppy", "blossom", "coral")[i % 3]) for i in range(13)])
    # board on a flat curve
    n, W = 12, 3.5
    f = lambda x: 4.05 + .42 * math.cos(x / W * math.pi / 2)
    pts = [(-W + 2 * W * i / n) for i in range(n + 1)]
    prismz(r, [(x, 3.5) for x in pts[::n]] + [(x, f(x)) for x in reversed(pts)], -.1, .1, "petrol")
    prismz(r, [(x, f(x) - .02) for x in pts] + [(x, f(x) + .1) for x in reversed(pts)], -.17, .17, "coral")
    b(r, (7.1, .1, .32), (0, 3.52, 0), "coral", bevel=0)
    text(r, "WELCOME", (0, 3.97, -.1), FRONT, .38, "white", .24, .014)
    b(r, (2.1, .4, .05), (0, 3.28, -.21), "white", bevel=0)
    text(r, "AT LAST", (0, 3.28, -.235), FRONT, .13, "coral_d", .24, .013)
    boxes(r, [(.03, .2, .08, x, 3.4, -.17, 0) for x in (-.85, .85)], "iron")
    q = pigeon(r, (-1.1, f(1.1) + .07, 0), 30, "white canvas")
    q.scale = (1.4, 1.4, 1.4)
    for e in (-1, 1):
        s(r, (e * 2.3, 3.5, -.0), (e * 2.3, 3.28, 0), .025, "iron")
        rev(lamp_, [(2.86, .13), (3.05, .2), (3.24, .13)], (e * 2.3, 0, 0), "glow_window", 6)["held"] = True
        rev(r, [(3.2, .15), (3.29, .05)], (e * 2.3, 0, 0), "coral", 6)
        col(r, "Post", (.95, 3.4, .95), (e * 3.0, 1.7, 0))
    petals(r, 3, 18, 2.4, .5, .03, ("blossom", "poppy", "blossom_l"))
    NOTES["Far_WelcomeArch"] = "One passes along z, 5 m wide and 2.75 m high. Text to -z."


@model("Far_BikeStand", (2.62, 1.29, 1.67), 1000)
def bikes(r):
    """Free bicycles, pumped up every Monday."""
    b(r, (2.3, .07, .12), (0, .04, -.62), "white", bevel=0)
    for i in range(4):
        tube(r, [(-1.05 + i * .7 - .07, .05, -.62), (-1.05 + i * .7 - .07, .42, -.62), (-1.05 + i * .7 + .07, .42, -.62), (-1.05 + i * .7 + .07, .05, -.62)], .018, "steel_l", 4)
    for i, (x, k, yaw) in enumerate(((-1.05, "coral", 3), (-.35, "sky", -3), (1.05, "hazard", 2))):
        p = bev.grp("set", r, (x, 0, .05), rot=(0, yaw, 5))
        n, F = 9, []
        for q in (-.5, .5):
            for j in range(n):
                a, e = 2 * math.pi * j / n, 2 * math.pi * (j + 1) / n
                for w in (-1, 1):
                    F.append(([(w * .014, .34 + math.cos(u) * R, q + math.sin(u) * R) for u, R in ((a, .27), (a, .34), (e, .34), (e, .27))], "rubber", (w, 0, 0)))
            for w in (-1, 1):
                for j in range(3):
                    a = math.pi * j / 3
                    d, t = (math.cos(a), math.sin(a)), (-math.sin(a) * .008, math.cos(a) * .008)
                    F.append(([(w * .006, .34 + d[0] * v * .28 + t[0] * o, q + d[1] * v * .28 + t[1] * o) for v, o in ((-1, -1), (1, -1), (1, 1), (-1, 1))], "steel_l", (w, 0, 0)))
        skin(p, F)
        fr = ((0, .34, .5), (0, .34, .08), (0, .8, .18), (0, .78, -.32), (0, .34, -.5))
        for u, v in ((0, 1), (0, 2), (1, 2), (1, 3), (3, 4)):
            s(p, fr[u], fr[v], .04, k)
        s(p, fr[3], (0, 1.0, -.27), .035, "steel_l")
        tube(p, [(-.25, .99, -.1), (-.18, 1.01, -.26), (.18, 1.01, -.26), (.25, .99, -.1)], .018, "steel_d", 4)
        s(p, fr[2], (0, .92, .22), .03, "steel_l")
        b(p, (.15, .06, .26), (0, .94, .23), "leather", bevel=0)
        rev(p, [(.82, .11), (1.0, .16), (.98, .12)], (0, 0, -.46), "wood_l", 6)
        s(p, (0, .85, -.42), (0, .9, -.28), .062, "steel_d")
        meadow(p, [("head", x_, 1.01, z_, .09, 4, j, (("poppy", "white", "blossom")[i], "hazard")[j % 2]) for j, (x_, z_) in enumerate(((-.07, -.52), (.07, -.5), (.06, -.38), (-.06, -.4)))])
    s(r, (.36, 0, -.62), (.36, 1.2, -.62), .05, "white")
    b(r, (.52, .28, .04), (.36, 1.15, -.65), "green", bevel=0)
    text(r, "FREE", (.36, 1.15, -.67), FRONT, .07, "white", .24, .012)
    col(r, "Body", (2.5, .8, 1.5), (0, .4, 0))


# ================================================================ rooms in the wall: steel, enamel, linoleum

@room("Room_Bunks", (5.85, 2.08, 4.66), (-3, 1.5, -.95, .45), 2800)
def bunks(r):
    """Four beds, three of them made. The fourth man packed his guitar last."""
    bunk(put(r, -2.45, 1.45), blankets=("olive", "petrol_l"), key="steel_d")
    bunk(put(r, -.2, 1.45), blankets=("olive", "olive"), made=(False, True), key="steel_d")
    p = put(r, -1.33, 2.2)
    lockers(p, 2, .5, 1.85, .5, "petrol", 1)
    b(p, (.4, .3, .26), (.25, .8, .02), "white", bevel=0)
    art(p, (-.25, 1.2, -.25), FRONT, [rc(0, 0, .26, .34)], "paper", .036)                # a calendar, the last page crossed out
    art(p, (-.25, 1.17, -.25), FRONT, [rc(-.09 + (i % 5) * .045, .07 - (i // 5) * .05, .028, .03) for i in range(17)], "poppy", .047)
    p = put(r, 1.15, 2.2)
    lockers(p, 3, .46, 1.85, .5, "petrol")
    b(p, (.5, .24, .34), (-.35, 1.96, 0), "leather_d leather leather", bevel=0)
    c(p, .15, .16, (.3, 1.93, 0), "olive", 9)
    # washing line between the bunks
    o = tube(r, sag((-2.0, 1.72, .5), (-.65, 1.72, .5), .1, 5), .01, "canvas", 3)
    o["held"] = True
    for x, k, kind in ((-1.75, "poppy", "sock"), (-1.55, "poppy", "sock"), (-1.2, "white", "pants"), (-.9, "steel_l", "sock")):
        garment(r, (x, 1.52 if kind == "sock" else 1.56, .5), kind, k, 0, .72, .022, up=True)["held"] = True
    # the officer's cot on the right with the guitar
    p = put(r, 2.5, .55)
    boxes(p, [(.05, .5, .05, e * .4, 0, q * .92, 0) for e in (-1, 1) for q in (-1, 1)] + [(.05, .4, .05, e * .4, .5, .92, 0) for e in (-1, 1)] + [(.76, .05, .04, 0, y, .92, 0) for y in (.62, .8)], "steel_d")
    b(p, (.86, .16, 1.9), (0, .36, 0), "canvas_d canvas canvas", bevel=0)
    b(p, (.88, .06, 1.1), (0, .45, -.35), "red_d cloth_r cloth_r", bevel=0)
    b(p, (.56, .11, .3), (0, .49, .7), "canvas white white", bevel=0)
    q = bev.grp("set", p, (.02, .49, -.35), rot=(0, 16, 0))
    extr(q, [(-.15, -.36), (.15, -.36), (.2, -.24), (.13, -.08), (.15, .06), (.06, .13), (-.06, .13), (-.15, .06), (-.13, -.08), (-.2, -.24)], 0, .1, "wood_l")
    flat(q, [(dsc(0, .0, .05, 7), "black"), (rect(-.07, .07, -.26, -.22), "wood_d")], .112)
    b(q, (.05, .03, .5), (0, .115, .36), "wood_d", bevel=0)
    b(q, (.09, .035, .13), (0, .115, .66), "black", bevel=0)
    # towards the window: bench with boots, cards on a crate, a football
    p = put(r, -1.9, -2.12)
    b(p, (1.9, .05, .34), (0, .43, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.05, .42, .3, e * .8, 0, 0, 0) for e in (-1, 1)], "steel_d")
    for i in range(4):
        boots(p, -.7 + i * .42, -.02, (4, -6, 0, 12)[i], ("black", "leather_d", "black", "black")[i])
    b(p, (.36, .09, .26), (.6, .5, 0), "canvas_d canvas canvas", bevel=0, rot_y=8)
    crate(r, .75, -1.85, .72, .5, .56, 6, key="olive olive_d olive")
    p = put(r, .75, -1.85, 6, .535)
    for i, (x, z, w) in enumerate(((-.2, -.1, 10), (-.1, -.12, 24), (.02, .1, -8), (.12, .08, -20), (.22, -.08, 5))):
        b(p, (.08, .012, .12), (x, .012 + .003 * (i % 2), z), "white", bevel=0, rot_y=w)
    cup(p, (.25, 0, .14))
    steelstool(r, .05, -2.07)
    steelstool(r, 1.42, -2.1, key="petrol_l")
    ball(r, (2.45, .13, -1.75), .13, "white black", 8, tone=lambda k, i: 1 if (i * 3 + k) % 5 == 0 else 0)
    lino(r, -2.9, 1.3, -.8, .3, n=(8, 2))
    for x in (-2.45, -.2):
        col(r, "Bunk", (.92, 1.7, 2.0), (x, .85, 1.45))
    col(r, "Locker", (1.0, 1.9, .5), (-1.33, .95, 2.2))
    col(r, "Locker", (1.4, 1.9, .5), (1.15, .95, 2.2))
    col(r, "Cot", (.9, .55, 1.95), (2.5, .27, .55))
    col(r, "Bench", (1.9, .7, .4), (-1.9, .35, -2.12))
    col(r, "Crate", (.72, .55, .56), (.75, .27, -1.85), 6)


@room("Room_Mess", (5.94, 2.15, 4.86), (-3, 1.45, -.95, 1.2), 2800)
def mess(r):
    """Soup on every day of the week. On Sunday somebody was given a candle with it."""
    # counter with pots
    p = put(r, -.9, 1.85)
    b(p, (3.9, .1, .62), (0, .05, .02), "iron", bevel=0)
    b(p, (3.96, .76, .7), (0, .47, 0), "steel_d steel steel", bevel=0)
    art(p, (0, .47, -.35), FRONT, [rc(-1.6 + i * .8, 0, .72, .62) for i in range(5)], "steel_l", .012)
    art(p, (0, .47, -.35), FRONT, [rc(-1.6 + i * .8, .22, .3, .035) for i in range(5)], "steel_d", .023)
    b(p, (4.06, .05, .8), (0, .87, 0), "steel_d steel_l steel_l", bevel=0)
    boxes(p, [(3.9, .025, .03, 0, .93, -.5 + i * .07, 0) for i in range(2)] + [(.03, .06, .14, x, .87, -.46, 0) for x in (-1.8, 0, 1.8)], "steel")          # tray rail
    cooking(p, (-1.45, .895, .02), .25, .32, "petrol", False, "orange")
    s(p, (-1.4, 1.1, .05), (-1.12, 1.55, .12), .035, "steel_l")
    cooking(p, (-.8, .895, .06), .22, .28, "mint")
    cooking(p, (-.26, .895, .04), .2, .22, "poppy")
    for i in range(5):
        b(p, (.46 - .022 * i, .03, .34 - .022 * i), (.5, .905 + i * .025, .02), ("mint_d", "canvas")[i % 2], bevel=0)
    for i in range(6):
        rev(p, [(i * .03, .06), (.05 + i * .03, .1)], (1.05, .895, .08), "white blue_d"[: 5 if i % 2 else 5] if i < 5 else "blue_d", 8)
    log(p, (1.4, .96, -.12), (1.75, .96, .05), .07, "brass straw", 7)
    log(p, (1.42, .96, .14), (1.8, .96, .22), .07, "brass straw", 7)
    # board with the menu
    for x in (-1.9, .5):
        s(r, (x, 0, 2.36), (x, 2.12, 2.36), .06, "steel_d")
    b(r, (2.6, .74, .05), (-.7, 1.78, 2.33), "wood_d", bevel=0)
    art(r, (-.7, 1.78, 2.305), FRONT, [rc(0, 0, 2.5, .64)], "asphalt_d", .012)
    for i, (a, e) in enumerate((("MON", "SOUP"), ("TUE", "SOUP"), ("SUN", "SOUP!"))):
        text(r, a, (-1.55, 1.97 - i * .19, 2.305), FRONT, .062, "hazard", .22, .023)
        text(r, e, (-.35, 1.97 - i * .19, 2.305), FRONT, .062, "white", .22, .023)
    # tea urn and bread trolley on the right
    p = put(r, 2.55, 1.75, 90)
    steeltable(p, 1.0, .65, .8, "canvas", shelf_=True)
    rev(p, [(.81, .19), (.86, .21), (1.42, .21), (1.5, .12), (1.56, .04)], (-.12, 0, .03), "steel_l steel", 10, tone=lambda k, i: 0 if k != 1 else i % 2)
    s(p, (-.12, .95, -.16), (-.12, .95, -.3), .04, "brass")
    for i in range(3):
        cup(p, (.26 + (i % 2) * .12, .803, -.12 + i * .11), ("white", "mint", "white")[i])
    # tables with benches, low on the window side
    p = put(r, -1.45, -1.72)
    steeltable(p, 2.7, .66, .74, "mint", edge="steel_l")
    for i, (x, z, k) in enumerate(((-1.0, -.16, 1), (-.35, .16, 1), (.35, -.15, 0), (1.0, .15, 1))):
        rev(p, [(0, .06), (.05, .11)], (x, .745, z), "white", 9)
        flat(p, [(dsc(x, z, .095, 9), "orange" if k else "white")], .787)
        b(p, (.025, .012, .2), (x + .17, .752, z), "steel_l", bevel=0)
    b(p, (.17, .07, .12), (.1, .78, .02), "brass straw_l straw_l", bevel=0)            # Sunday's candle in a slice of bread
    c(p, .013, .12, (.1, .87, .02), "poppy", 5)
    cone(p, (.1, .92, .02), .018, .05, "hazard", 4)
    for e in (-1, 1):
        b(r, (2.5, .05, .26), (-1.45, .44, -1.72 + e * .55), "hazard_d hazard hazard", bevel=0)
        boxes(r, [(.05, .42, .22, -1.45 + x, 0, -1.72 + e * .55, 0) for x in (-1.0, 1.0)], "steel_d")
    p = put(r, 2.1, -1.65, 90)
    steeltable(p, 1.3, .7, .74, "mint")
    rev(p, [(0, .06), (.05, .11)], (-.3, .745, -.1), "white", 9)
    b(p, (.3, .02, .22), (.2, .752, .0), "paper", bevel=0, rot_y=20)
    c(p, .03, .09, (.5, .79, .1), "white", 6)
    c(p, .03, .09, (.42, .79, .16), "black", 6)
    steelchair(r, 1.42, -1.22, -90, "petrol")
    steelchair(r, 1.1, -1.95, 0, "petrol", y=.22, rot=(-90, 70, 0))
    steelchair(r, 2.78, -1.5, 90, "petrol")
    col(r, "Counter", (4.0, 1.1, .8), (-.9, .55, 1.85))
    col(r, "Board", (2.6, 2.1, .1), (-.7, 1.05, 2.36))
    col(r, "Urn", (.65, 1.5, 1.0), (2.55, .75, 1.75))
    col(r, "Table", (2.7, .8, 1.35), (-1.45, .4, -1.72))
    col(r, "Table", (.7, .8, 1.3), (2.1, .4, -1.65))


@room("Room_Washroom", (5.9, 2.06, 4.62), (-3, 1.35, -.95, 1.1), 2800)
def washroom(r):
    """Six in the morning, every morning. One mirror still says good luck."""
    # trough with four taps and mirrors
    p = put(r, -1.2, 1.95)
    W = 3.4
    boxes(p, [(W, .05, .5, 0, .66, 0, 0), (W, .2, .05, 0, .66, -.27, 0), (W, .2, .05, 0, .66, .27, 0), (.05, .2, .55, -W / 2, .66, 0, 0), (.05, .2, .55, W / 2, .66, 0, 0)], "white")
    boxes(p, [(W + .1, .03, .07, 0, .855, e * .275, 0) for e in (-1, 1)], "blue_d")
    boxes(p, [(.12, .64, .4, x, .02, .02, 0) for x in (-1.3, 0, 1.3)], "steel")
    flat(p, [(rect(-W / 2 + .05, W / 2 - .05, -.22, .22), "sky")], .725)
    b(p, (W + .06, 1.18, .05), (0, 1.44, .4), "mint_d mint mint", bevel=0)
    boxes(p, [(.06, 1.0, .05, e * 1.5, 0, .4, 0) for e in (-1, 1)], "steel_d")
    art(p, (0, 0, .375), FRONT, [rc(-1.27 + i * .85, 1.5, .52, .66) for i in range(4)], "white", .012)
    art(p, (0, 0, .375), FRONT, [rc(-1.27 + i * .85, 1.5, .44, .58) for i in range(4)], "glass", .023)
    art(p, (0, 0, .375), FRONT, [[(x - .16, 1.26), (x - .06, 1.26), (x + .16, 1.7), (x + .06, 1.7)] for x in (-1.27, .43, 1.28)], "white", .034)
    text(p, "LUCK", (-.42, 1.5, .375), FRONT, .062, "poppy", .24, .036)
    art(p, (-.42, 1.36, .375), FRONT, [heart(0, 0, .055)], "poppy", .036)
    s(p, (-1.65, .98, .355), (1.65, .98, .355), .045, "brass")
    for i in range(4):
        x = -1.27 + i * .85
        s(p, (x, .98, .36), (x, .97, .08), .04, "brass")
        s(p, (x, .985, .1), (x, .9, .1), .06, "brass")
        bx(p, (.1, .03, .03), (x, 1.01, .33), "brass")
    for i, k in enumerate(("poppy", "sky_d", "hazard")):                             # tooth mugs on the rim shelf
        x = -.85 + i * .85
        cup(p, (x, .87, -.275), "white", .042, .085, "blue_d", False)
        s(p, (x, .92, -.275), (x + .03, 1.06, -.27), .016, k)
    b(p, (.1, .04, .07), (-1.5, .89, -.275), "blossom", bevel=0)
    # two showers on the right, one curtain drawn
    for j, z in enumerate((1.7, .35)):
        b(r, (1.0, .1, 1.1), (2.45, .05, z), "steel_d white white", bevel=0)
        flat(r, [(dsc(2.45, z, .09, 8), "iron")], .113)
        s(r, (2.88, .1, z + .3), (2.88, 2.06, z + .3), .05, "steel_l")
        s(r, (2.88, 2.04, z + .3), (2.5, 2.04, z + .1), .045, "steel_l")
        rev(r, [(1.9, .11), (1.95, .1), (2.05, .03)], (2.5, 0, z + .1), "steel_l", 8)
        for y, k in ((1.1, "poppy"), (1.25, "sky_d")):
            c(r, .05, .06, (2.83, y, z + .3), k, 6, "x")
    s(r, (1.95, 0, 2.3), (1.95, 2.0, 2.3), .05, "steel_l")
    s(r, (1.95, 0, -.22), (1.95, 2.0, -.22), .05, "steel_l")
    s(r, (1.95, 1.98, -.22), (1.95, 1.98, 2.3), .045, "steel_l")
    F = []
    for i in range(8):
        z0, z1, x0, x1 = 1.2 + i * .13, 1.33 + i * .13, 1.95 - .05 * (i % 2), 1.95 - .05 * ((i + 1) % 2)
        for e in (-1, 1):
            F.append(([(x0, 1.97, z0), (x1, 1.97, z1), (x1, .3, z1), (x0, .3, z0)], ("cream", "sky")[i % 2], (e, 0, 0)))
    skin(r, F)
    garment(r, (1.93, 1.72, .5), "shirt", "canvas", 90, .8, .03, up=True)["held"] = True
    # low front: laundry tub with a washboard, bench with towels, bath slippers
    p = put(r, -2.2, -1.8)
    rev(p, [(.3, .36), (.62, .44), (.63, .4), (.42, .35)], (0, 0, 0), "steel_l steel", 11, tone=lambda k, i: i % 2)
    boxes(p, [(.9, .05, .5, 0, .26, 0, 0)] + [(.06, .28, .06, e * .38, 0, q * .2, 0) for e in (-1, 1) for q in (-1, 1)], "wood")
    c(p, .36, .03, (0, .53, 0), "sky", 11)
    shrub(p, (-.08, .55, .06), (.2, .1, .17), "sky white white", 4)
    q = bev.grp("set", p, (.17, .62, -.12), rot=(-22, 10, 0))
    b(q, (.3, .5, .03), (0, 0, 0), "wood_l", bevel=0)
    art(q, (0, 0, -.015), FRONT, [rc(0, -.14 + i * .07, .22, .03) for i in range(5)], "steel_l", .012)
    p = put(r, -.2, -1.9)
    boxes(p, [(1.7, .035, .1, 0, .43, -.13 + i * .13, 0) for i in range(3)], "wood_l")
    boxes(p, [(.05, .43, .34, e * .7, 0, 0, 0) for e in (-1, 1)], "steel_d")
    for i, k in enumerate(("white", "mint", "white", "coral")):
        b(p, (.36, .07, .28), (-.5, .5 + i * .065, 0), k, bevel=0, rot_y=(3, -4, 2, 6)[i])
    kettle(p, (.35, .465, 0), "white", .11, "blue_d")
    for i, x in enumerate((-.45, -.05, .35)):
        q = put(r, x - .1, -1.5, (6, -10, 24)[i])
        boxes(q, [(.09, .035, .23, e * .065, 0, 0, 0) for e in (-1, 1)], ("sky_d", "poppy", "petrol")[i])
    rev(r, [(0, .19), (.5, .25), (.49, .2)], (1.55, 0, -1.9), "steel steel_l", 10, tone=lambda k, i: i % 2)
    garment(r, (1.55, .47, -1.95), "shirt", "olive", 20, .8, .1)
    b(r, (.42, .06, .4), (2.4, .04, -1.7), "petrol_d petrol petrol", bevel=0)        # scales
    c(r, .09, .02, (2.4, .08, -1.6), "white", 8)
    for x in (-2.0, .1):                                                             # duck boards and a puddle
        boxes(r, [(1.7, .03, .11, x, .045, -.36 + i * .18, 0) for i in range(5)] + [(.07, .025, .86, x + e * .6, .02, 0, 1) for e in (-1, 1)], "wood_l wood_d")
    splat(r, 1.12, -.2, .26, "sky", .032, 6, 9, 1.0)
    col(r, "Trough", (3.5, .9, .65), (-1.2, .45, 1.95))
    col(r, "Mirror", (3.5, 2.0, .1), (-1.2, 1.0, 2.36))
    col(r, "Shower", (1.0, 2.0, 1.2), (2.45, 1.0, 1.75))
    col(r, "Tub", (.9, .7, .8), (-2.2, .35, -1.8))
    col(r, "Bench", (1.7, .7, .4), (-.2, .35, -1.9))
    col(r, "Basket", (.5, .5, .5), (1.55, .25, -1.9))


def rifle(p, at, rot, k=1.0, wood="leather"):
    """Upright rifle, its butt at the foot."""
    q = bev.grp("set", p, at, rot=rot)
    boxes(q, [(.05, .3, .13, 0, 0, .02, 0), (.05, .26, .075, 0, .3, 0, 1), (.045, .3, .06, 0, .56, 0, 0), (.026, .34, .026, 0, .82, 0, 1), (.03, .2, .07, 0, .34, -.09, 1)], f"{wood} iron")
    return q


@room("Room_GunRacks", (5.88, 2.19, 4.71), (-3, 1.4, -.95, 1.0), 2800)
def gunracks(r):
    """Every gun has a number, two are missing. The shell case holds the armourer's flowers."""
    def rack(x, n, gone, w):
        p = put(r, x, 2.1)
        b(p, (w, .12, .5), (0, .06, 0), "iron", bevel=0)
        b(p, (w, 1.72, .06), (0, .98, .2), "mint_d mint mint", bevel=0)
        boxes(p, [(.07, 1.78, .44, e * (w / 2 - .035), .1, 0, 0) for e in (-1, 1)], "petrol_d")
        b(p, (w + .06, .07, .5), (0, 1.87, 0), "petrol_d petrol_l petrol_l", bevel=0)
        boxes(p, [(w - .14, .07, .1, 0, .98, .0, 0)], "wood_l")
        for i in range(n):
            gx = -w / 2 + .2 + (w - .4) * i / (n - 1)
            b(p, (.13, .09, .02), (gx, 1.62, .16), "white", bevel=0)
            if i not in gone:
                rifle(p, (gx, .12, -.08), (8, 0, 0), wood="leather" if i % 3 else "wood_d")
            else:
                art(p, (gx, 1.3, .17), FRONT, [bar(-.05, -.08, .05, .08, .02), bar(-.05, .08, .05, -.08, .02)], "poppy", .013)
        return p
    rack(-1.95, 6, (3,), 1.95)
    rack(.15, 5, (1,), 1.7)
    b(r, (1.5, .26, .04), (-.85, 2.06, 1.84), "hazard_d hazard hazard", bevel=0)
    boxes(r, [(.05, .2, .1, x, 1.88, 1.9, 0) for x in (-1.3, -.4)], "iron")
    text(r, "COUNT THEM", (-.85, 2.06, 1.82), FRONT, .072, "black", .22, .013)
    # helmets and boxes on a shelf in the corner
    p = put(r, 1.95, 2.2)
    ys = shelf(p, 1.5, 1.75, .45, 3, "steel")
    for i in range(3):
        rev(p, [(0, .16), (.1, .15), (.17, .09), (.19, 0)], (-.47 + i * .46, ys[2], 0), ("olive", "olive", "olive_d")[i], 8)
    for i in range(3):
        b(p, (.36, .24, .3), (-.46 + i * .46, ys[1] + .12, 0), "olive_d olive olive", bevel=0)
        art(p, (-.46 + i * .46, ys[1] + .13, -.15), FRONT, [rc(0, 0, .2, .07)], "hazard", .013)
    for i in range(2):
        b(p, (.6, .3, .34), (-.36 + i * .7, ys[0] + .15, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.3, .2, .2, -.4, 1.75, 0, 0)], "canvas")
    # work bench along the right wall: vice, a stripped gun on a cloth, oil
    p = put(r, 2.5, .25, 90)
    steeltable(p, 2.3, .85, .84, "wood_l", shelf_=True)
    flat(p, [([(-.55, -.34), (.5, -.36), (.52, .2), (-.52, .22)], "cloth_r")], .857)
    boxes(p, [(.5, .035, .05, -.22, .86, .04, 0), (.3, .06, .07, .14, .86, .05, 1), (.36, .05, .1, -.2, .86, -.18, 1), (.12, .03, .03, .16, .86, -.12, 0), (.05, .03, .16, .32, .86, -.14, 0), (.2, .025, .03, .12, .86, -.26, 0)], "iron leather")
    q = put(p, .88, -.22, 0, .84)
    b(q, (.18, .12, .26), (0, .06, 0), "sky_d sky_d sky", bevel=0)
    boxes(q, [(.22, .1, .06, 0, .12, e * .07, 0) for e in (-1, 1)], "sky_d")
    s(q, (0, .1, -.12), (0, .1, -.3), .035, "steel_l")
    s(q, (-.12, .1, -.27), (.12, .1, -.27), .025, "steel_l")
    lamp(p, r, (-.85, .84, .22), .44, "iron", .15)
    rev(p, [(0, .05), (.12, .05), (.16, .015), (.24, .01)], (.62, .832, .22), "poppy", 7)
    cup(p, (-.72, .835, -.2))
    boxes(p, [(.5, .22, .34, -.6, .3, 0, 0), (.44, .18, .3, .4, .3, 0, 1)], "olive wood")
    steelstool(r, 1.72, .3, .56)
    # low front: ammunition boxes, a target with all holes beside the middle, flowers in a shell case
    for i, (x, z, y, k, yaw) in enumerate(((-2.4, -1.98, 0, "olive", 3), (-1.6, -2.02, 0, "olive", -4), (-2.05, -1.99, .3, "canvas", 8))):
        p = put(r, x, z, yaw, y)
        b(p, (.74, .29, .44), (0, .145, 0), f"{dk(k)} {k} {k}", bevel=0)
        boxes(p, [(.05, .3, .47, e * .22, 0, 0, 0) for e in (-1, 1)], "wood_d" if k == "canvas" else "olive_d")
        art(p, (0, .15, -.22), FRONT, [rc(0, 0, .22, .1)], "hazard", .013)
    q = bev.grp("set", r, (-.45, .42, -1.95), rot=(18, 0, 0))
    b(q, (.8, .8, .04), (0, 0, 0), "wood_l", bevel=0)
    s(q, (0, .35, .02), (0, -.3, .36), .05, "wood_d")
    for i, (R_, k) in enumerate(((.36, "white"), (.27, "poppy"), (.18, "white"), (.09, "poppy"))):
        art(q, (0, 0, -.02), FRONT, [dsc(0, 0, R_, 10)], k, .011 + .0105 * i)
    art(q, (0, 0, -.02), FRONT, [dsc(x, y, .022, 5) for x, y in ((.3, .24), (.33, .3), (-.31, -.28), (.25, -.31), (-.34, .2))], "black", .056)
    rev(r, [(0, .14), (.03, .14), (.04, .115), (.46, .11), (.5, .095)], (.55, 0, -1.9), "brass", 9)
    flowers(put(r, 0, 0, 0, .46), [(.5, -1.9), (.6, -1.87), (.55, -1.97), (.52, -1.84), (.62, -1.95)], 4, blades=1, h=(.22, .36), R=(.08, .1))
    p = put(r, 1.75, -1.8, 12)
    b(p, (1.1, .4, .5), (0, .22, 0), "petrol_d petrol petrol", bevel=0)
    b(p, (1.14, .06, .54), (0, .44, 0), "petrol_d petrol_l petrol_l", bevel=0)
    stripes(p, (0, .22, -.25), FRONT, 1.0, .12, 6, "hazard", .013)
    P = [(rect(-2.8, 1.0, z, z + .07), "hazard") for z in (-.72, .72)]                  # a yellow line, and where to put your feet
    P += [(rect(x, x + .07, -.65, .72), "hazard") for x in (-2.8, .93)]
    for x in (-2.1, -.9, .3):
        for e in (-1, 1):
            P += [([(x + e * .12 + u, .2 + v) for u, v in dsc(0, .1, .075, 7, 1.5)], "hazard"), (rect(x + e * .12 - .05, x + e * .12 + .05, -.06, .06), "hazard")]
    flat(r, P, .032)
    col(r, "Rack", (3.95, 1.9, .55), (-1.0, .95, 2.1))
    col(r, "Shelf", (1.5, 1.8, .45), (1.95, .9, 2.2))
    col(r, "Bench", (.85, .9, 2.3), (2.5, .45, .25))
    col(r, "Boxes", (1.6, .6, .5), (-2.0, .3, -2.0))
    col(r, "Target", (.8, .8, .4), (-.45, .4, -1.9))
    col(r, "Chest", (1.1, .5, .5), (1.75, .25, -1.8), 12)


def filing(p, n=4, w=.48, h=1.32, d=.6, key="petrol", open_=None):
    """Steel filing cabinet."""
    b(p, (w, h, d), (0, h / 2, 0), f"{dk(key)} {key} {light(key)}", bevel=0)
    dh = (h - .08) / n
    Y_ = [.05 + dh * (i + .5) for i in range(n)]
    art(p, (0, 0, -d / 2), FRONT, [rc(0, y, w - .06, dh - .03) for i, y in enumerate(Y_) if i != open_], light(key) if light(key) != key else "steel_l", .012)
    art(p, (0, 0, -d / 2), FRONT, [rc(0, y + dh * .22, .16, .05) for i, y in enumerate(Y_) if i != open_], "white", .023)
    boxes(p, [(.14, .025, .04, 0, y - .04, -d / 2 - .02, 0) for i, y in enumerate(Y_) if i != open_], "iron")
    if open_ is not None:
        y = Y_[open_]
        b(p, (w - .06, dh - .04, .42), (0, y, -d / 2 - .19), f"{dk(key)} {key} {key}", bevel=0)
        boxes(p, [(w - .12, .06, .025, 0, y + dh / 2 - .025, -d / 2 - .36 + i * .055, i % 3) for i in range(6)], "paper canvas white")
    return p


def typewriter(p, x, y, z, yaw=0.0, key="mint_d"):
    q = put(p, x, z, yaw, y)
    b(q, (.36, .09, .34), (0, .045, 0), key, bevel=0)
    b(q, (.34, .12, .15), (0, .12, .08), key, bevel=0)
    c(q, .035, .44, (0, .2, .09), "black", 7, "x")
    b(q, (.24, .2, .012), (0, .3, .12), "white", bevel=0, rot=(8, 0, 0))
    art(q, (0, .092, -.08), UP, [rc(-.11 + (i % 6) * .044, .03 - (i // 6) * .045, .03, .03) for i in range(18)], "white", .012, (0, 0, 1))
    return q


@room("Room_Office", (5.88, 2.1, 4.71), (-3, 1.2, -.95, .6), 2800)
def office(r):
    """The commander's desk, facing the door. The map on the easel ends at the white line."""
    # map on a stand, cabinets behind
    for x in (-2.7, -.9):
        s(r, (x, 0, 2.3), (x, 2.1, 2.3), .06, "wood_d")
    b(r, (2.1, 1.25, .05), (-1.8, 1.48, 2.25), "wood_d wood wood", bevel=0)
    M_ = lambda polys, k, t: art(r, (-1.8, 1.48, 2.225), FRONT, polys, k, t)
    M_([rc(0, 0, 1.96, 1.1)], "canvas", .012)
    M_([[(-.98, -.55), (-.3, -.55), (-.22, -.1), (-.32, .2), (-.24, .55), (-.98, .55)]], "straw", .023)
    M_([[(.0, -.55), (.36, -.55), (.3, 0), (.38, .55), (.04, .55), (-.04, .0)]], "poppy", .023)
    M_([[(.36, -.55), (.52, -.55), (.47, 0), (.54, .55), (.38, .55), (.3, 0)]], "sky", .034)
    M_([rc(-.2, 0, .1, 1.1)], "asphalt", .034)
    M_([bar(-.98, .02, .4, .0, .05)], "white", .045)
    M_([dsc(.74, -.16, .035, 6), dsc(.7, .22, .035, 6)], "poppy", .023)
    text(r, "?", (-1.02, 1.5, 2.225), FRONT, .16, "petrol_d", .22, .023)
    filing(put(r, -.35, 2.12), 4, open_=2)
    filing(put(r, .17, 2.12), 4)
    pot(r, (.17, 1.32, 2.12), .13, .18, "coral_d coral")
    tuft(r, (.17, 1.5, 2.12), 8, .04, .42, "grass_d grass", 3, .04, 26)
    # the safe with a cake tin on it
    p = put(r, 1.15, 2.1)
    b(p, (.8, .95, .66), (0, .49, 0), "iron iron steel_d", bevel=.03)
    art(p, (0, .5, -.33), FRONT, [rc(0, 0, .66, .8)], "steel_d", .013)
    c(p, .09, .06, (.0, .55, -.35), "brass", 8, "z")
    s(p, (.2, .44, -.36), (.2, .68, -.36), .04, "brass")
    c(p, .16, .13, (-.12, 1.03, 0), "poppy", 10)
    b(p, (.24, .3, .03), (.24, 1.1, .06), "brass", bevel=0, rot=(10, -14, 0))
    # the desk at the right, its chair at the wall
    p = put(r, 1.95, .1, 90)
    b(p, (2.0, .05, .95), (0, .765, 0), "steel_d steel_l steel_l", bevel=0)
    flat(p, [(rect(-.94, .94, -.43, .43), "green")], .802)
    for e in (-1, 1):
        q = put(p, e * .72, 0)
        b(q, (.48, .72, .84), (0, .38, 0), "petrol_d petrol petrol", bevel=0)
        art(q, (0, 0, -.42), FRONT, [rc(0, .38, .4, .6)], "petrol_l", .012)
    b(p, (.98, .5, .04), (0, .48, -.36), "petrol", bevel=0)
    typewriter(p, .28, .8, .06, 180)
    phone(p, -.62, .8, .1, 160, "poppy")
    phone(p, -.3, .8, .2, 176, "black")
    lamp(p, r, (.8, .8, .2), .42, "brass", .15)
    paperpile(p, (-.72, .8, -.24), 6, .3, .22, 3)
    b(p, (.42, .1, .04), (.1, .85, -.4), "wood_d wood wood_l", bevel=0)
    text(p, "CHIEF", (.1, .85, -.42), FRONT, .038, "white", .24, .012)
    cup(p, (.05, .8, -.16))
    q = put(r, 2.68, .12, -90)
    b(q, (.52, .1, .5), (0, .48, 0), "leather_d leather leather", bevel=0)
    b(q, (.52, .62, .1), (0, .88, .22), "leather_d leather leather", bevel=0)
    c(q, .04, .42, (0, .24, 0), "steel_l", 6)
    boxes(q, [(.5, .04, .06, 0, .02, 0, 0), (.06, .04, .5, 0, .021, 0, 0)], "iron")
    # chairs for those who had to wait, coat stand, paper basket, a fishing rod in the umbrella stand
    for i, x in enumerate((-2.5, -1.9, -1.3)):
        steelchair(r, x, -2.05, 180, "mint_d")
    b(r, (.34, .1, .24), (-1.9, .53, -2.0), "poppy", bevel=0, rot_y=8)
    p = put(r, -.4, -1.95)
    b(p, (.85, .05, .5), (0, .4, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.05, .38, .05, e * .36, 0, q_ * .18, 0) for e in (-1, 1) for q_ in (-1, 1)], "wood_d")
    b(p, (.3, .02, .22), (-.16, .44, 0), "sky", bevel=0, rot_y=10)
    b(p, (.3, .02, .22), (-.1, .465, .03), "coral", bevel=0, rot_y=-14)
    rev(p, [(0, .08), (.03, .11), (.025, .07)], (.25, .425, .02), "glass", 8)
    rev(r, [(0, .13), (.44, .15), (.43, .12)], (2.55, 0, -1.65), "steel_d", 9)
    s(r, (2.55, .1, -1.6), (2.2, 1.0, -1.5), .025, "wood_l")
    s(r, (2.58, .1, -1.68), (2.8, .85, -1.8), .045, "black")
    s(r, (2.8, .84, -1.8), (2.75, .9, -1.88), .04, "wood")
    rev(r, [(0, .13), (.3, .17), (.29, .14)], (1.35, 0, -1.55), "petrol", 9)
    for i, (x, y, z) in enumerate(((1.33, .3, -1.52), (1.42, .33, -1.6), (1.02, .05, -1.72))):
        bev.blob("p", (.075, .06, .075), (x, y, z), m("paper"), r, seed=i + 3, subdiv=1, jit=.2)
    flat(r, [(rect(-2.95, 1.05, -.72, .38), "red_d")], .031)                           # a runner, worn where people turned round
    flat(r, [(rect(-2.95, 1.05, z, z + .05), "brass") for z in (-.62, .23)] + [(rect(-2.95, 1.05, -.52, .18), "red")], .042)
    splat(r, .35, -.17, .24, "cloth_r", .053, 3)
    col(r, "Map", (2.1, 2.1, .12), (-1.8, 1.05, 2.27))
    col(r, "Cabinet", (1.05, 1.35, .62), (-.09, .67, 2.12))
    col(r, "Safe", (.8, 1.1, .68), (1.15, .55, 2.1))
    col(r, "Desk", (.98, .9, 2.0), (1.95, .45, .1))
    col(r, "Chairs", (1.75, .85, .5), (-1.9, .42, -2.05))
    col(r, "Table", (.85, .45, .5), (-.4, .22, -1.95))


@room("Room_Archive", (5.75, 2.17, 4.82), (-3, 1.4, -.95, .9), 2800)
def archive(r):
    """Every application ever filed, and the sacks with the answers that were never sent."""
    g = random.Random(7)
    for k_, (x, w) in enumerate(((-1.95, 1.95), (.1, 1.95))):
        p = put(r, x, 2.2)
        ys = shelf(p, w, 2.05, .48, 5, "steel", plinth=.08)
        B = []
        for j, y in enumerate(ys):
            q = -w / 2 + .1
            while q < w / 2 - .16:
                if g.random() < .13:
                    q += .16
                    continue
                ww = min(g.uniform(.17, .25), w / 2 - .05 - q)
                B.append((ww - .02, .29 * g.uniform(.84, 1), .34, q + ww / 2, y - .013, -.03, g.choice((0, 0, 1, 2, 3))))
                q += ww
        boxes(p, B, "canvas canvas_d petrol cloth_r")
        art(p, (0, 0, -.2), FRONT, [rc(e[3], e[4] + .17, .08, .08) for e in B if e[6] > 1], "white", .012)
        b(p, (.5, .17, .03), (0, 2.08, -.27), "petrol_d", bevel=0)
        text(p, ("A - K", "L - Z")[k_], (0, 2.08, -.285), FRONT, .06, "white", .22, .013)
    # card index with one drawer out, on the right
    p = put(r, 2.55, 1.35, 90)
    b(p, (1.5, 1.25, .5), (0, .67, 0), "wood_d wood wood_l", bevel=0)
    bx(p, (1.42, .06, .44), (0, .03, 0), "iron")
    C_ = [(-.56 + i * .28, .22 + j * .2) for i in range(5) for j in range(5) if (i, j) != (1, 3)]
    art(p, (0, 0, -.25), FRONT, [rc(x, y, .25, .17) for x, y in C_], "wood_l", .013)
    art(p, (0, 0, -.25), FRONT, [rc(x, y + .025, .11, .05) for x, y in C_], "white", .024)
    boxes(p, [(.03, .03, .03, x, y - .06, -.265, 0) for x, y in C_], "brass")
    b(p, (.24, .15, .5), (-.28, .82, -.42), "wood_d wood_l wood_l", bevel=0)
    boxes(p, [(.2, .05, .02, -.28, .885, -.62 + i * .06, i % 2) for i in range(7)], "white sky")
    lamp(p, r, (.5, 1.295, 0), .4, "brass", .14)
    ball(p, (-.45, 1.38, .02), .1, "steel_l", 7)                                       # the archive cat, asleep on the files
    rev(p, [(-.2, .02), (-.12, .1), (.06, .115), (.16, .04)], (-.2, 1.37, .02), "steel_l steel", 7, axis="x", tone=lambda k, i: i % 3 == 0)
    for e in (-1, 1):
        cone(p, (-.47 + .0, 1.45, .02 + e * .05), .028, .06, "steel_l", 3)
    # ladder on rails
    q = bev.grp("set", r, (1.32, 0, 1.6), rot=(12, 0, 0))
    ladder(q, 0, 0, 0, 2.05, "wood_l", "x", .42, .34)
    # reading desk
    p = put(r, 2.35, -.5, 90)
    steeltable(p, 1.4, .72, .76, "mint_d")
    b(p, (.44, .025, .3), (.05, .775, -.04), "canvas", bevel=0, rot_y=4)
    b(p, (.4, .02, .27), (.05, .797, -.04), "white", bevel=0, rot_y=4)
    paperpile(p, (-.45, .765, .08), 7, .3, .22, 5)
    phone(p, .5, .765, .1, 170)
    steelstool(r, 1.75, -1.25)
    # sacks full of letters, low in front
    def mail(x, z, k, seed, yaw=0):
        p = put(r, x, z, yaw)
        rev(p, [(0, .24 * k), (.16 * k, .3 * k), (.42 * k, .27 * k), (.56 * k, .22 * k), (.52 * k, .17 * k)], (0, 0, 0), "canvas canvas_d", 8, tone=lambda i, j: 1 if i == 3 or (j + seed) % 4 == 0 else 0)
        h = random.Random(seed)
        for i in range(4):
            q = bev.grp("set", p, (h.uniform(-.1, .1) * k, .55 * k + i * .015, h.uniform(-.1, .1) * k), rot=(h.uniform(-30, 30), h.uniform(0, 180), 0))
            b(q, (.2, .014, .13), (0, 0, 0), ("white", "sky", "blossom_l", "cream", "white")[i], bevel=0)["held"] = True
    mail(-2.45, -1.8, 1.1, 1)
    mail(-1.75, -2.0, 1.0, 2)
    mail(-1.05, -1.8, 1.05, 3)
    b(r, (.52, .2, .025), (-1.75, .24, -2.33), "white", bevel=0, rot=(-8, 0, 0))["held"] = True
    text(bev.grp("set", r, (-1.75, .24, -2.3425), rot=(-8, 0, 0)), "ANSWERS", (0, 0, 0), FRONT, .042, "poppy", .24, .013)
    for i in range(8):
        x, z, w = -.35 + g.uniform(-.4, .55), -1.85 + g.uniform(-.35, .3), g.uniform(-80, 80)
        b(r, (.2, .012, .13), (x, .034 + .012 * (i % 4), z), ("white", "sky", "cream", "blossom_l")[i % 4], bevel=0, rot_y=w)["held"] = True
    for i, (x, z, yaw, y) in enumerate(((.95, -1.95, 4, 0), (.98, -1.93, -7, .32), (1.62, -2.05, 10, 0))):
        p = put(r, x, z, yaw, y)
        b(p, (.52, .31, .4), (0, .155, 0), "canvas_d canvas canvas", bevel=0)
        b(p, (.55, .07, .43), (0, .3, 0), "canvas_d", bevel=0)
        art(p, (0, .15, -.2), FRONT, [rc(0, 0, .2, .1)], "white", .013)
    P = []                                                                           # cards on the floor, a trail to the open drawer
    for i in range(13):
        x, z, w = -2.7 + i * .35 + g.uniform(-.1, .1), .1 + .3 * math.sin(i * 1.15) + g.uniform(-.12, .12), g.uniform(-1.2, 1.2)
        P.append(([(x + u * math.cos(w) - v * math.sin(w), z + u * math.sin(w) + v * math.cos(w)) for u, v in rc(0, 0, .15, .1)], ("white", "cream", "sky")[i % 3]))
    flat(r, P, .033)
    col(r, "Shelf", (4.0, 2.1, .5), (-.95, 1.05, 2.2))
    col(r, "Index", (.5, 1.3, 1.5), (2.55, .65, 1.35))
    col(r, "Desk", (.72, .8, 1.4), (2.35, .4, -.5))
    col(r, "Sacks", (2.1, .6, .65), (-1.75, .3, -1.88))
    col(r, "Boxes", (1.25, .6, .5), (1.25, .3, -2.0))


def cellcot(p, w=1.95, d=.78, h=.42, blanket="olive", key="steel_d"):
    """Iron cot along x, the pillow at +x."""
    b(p, (w, .06, d), (0, h - .06, 0), f"{key} {key} steel", bevel=0)
    boxes(p, [(.05, h, .05, e * (w / 2 - .05), 0, q * (d / 2 - .05), 0) for e in (-1, 1) for q in (-1, 1)], key)
    b(p, (w - .06, .1, d - .06), (0, h + .01, 0), "canvas_d canvas canvas", bevel=0)
    b(p, (.34, .09, .5), (w / 2 - .24, h + .09, 0), "canvas white white", bevel=0)
    if blanket:
        b(p, (w * .55, .05, d + .02), (-w * .18, h + .055, 0), f"{dk(blanket)} {blanket} {blanket}", bevel=0)


def toilet(p):
    """Steel bowl, front to -z."""
    b(p, (.42, .95, .12), (0, .48, .2), "steel_d steel steel_l", bevel=0)
    rev(p, [(0, .13), (.24, .15), (.38, .2), (.4, .2), (.36, .15), (.28, .1)], (0, 0, -.03), "steel_l steel", 9, tone=lambda k, i: i % 2)
    c(p, .03, .03, (.1, .78, .13), "brass", 6, "z")


@room("Room_Cell_A", (3.19, 1.82, 3.62), (-1.7, .75, -.7, .75), 1600)
def cell_a(r):
    """One man, 1140 days, and a mouse with a front door."""
    cellcot(put(r, -.55, 1.35))
    for x in (-1.3, .2):
        s(r, (x, 0, 1.82), (x, 1.82, 1.82), .045, "wood_d")
    b(r, (1.75, .82, .04), (-.55, 1.4, 1.8), "asphalt_d", bevel=0)                       # slate with the days
    T = []
    for i in range(48):
        g_ = i // 5
        x, y = -.76 + (g_ % 5) * .33 + (i % 5) * .045, .24 - (g_ // 5) * .26
        T.append(bar(x - .2, y - .16, x + .02, y - .0, .02) if i % 5 == 4 else bar(x, y - .16, x, y, .018))
    art(r, (-.55, 1.4, 1.78), FRONT, T, "white", .013)
    b(r, (.4, .1, .26), (-1.25, .52, 1.4), "sky_d sky sky", bevel=0, rot_y=14)
    toilet(put(r, 1.4, 1.2, 90))
    # shelf box on the right with his treasures
    p = put(r, 1.42, -.1, 90)
    b(p, (.8, .5, .42), (0, .25, 0), "petrol_d petrol petrol_l", bevel=0)
    art(p, (0, .25, -.21), FRONT, [rc(0, 0, .7, .4)], "petrol_d", .012)
    cup(p, (-.25, .5, -.04))
    flowers(put(p, 0, 0, 0, .56), [(-.25, -.04)], 2, blades=1, h=(.2, .22), R=(.08, .09))
    books(p, 0, .32, .5, .02, 4, .22, .16)
    c(p, .05, .05, (.0, .53, -.12), "cream", 6)
    # low front: stool and board as a table, a chess game against the mouse
    p = put(r, -.9, -1.4)
    b(p, (.9, .05, .52), (0, .42, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.06, .4, .4, e * .34, 0, 0, 0) for e in (-1, 1)], "steel_d")
    flat(p, [(rect(-.2, .2, -.2, .2), "canvas")], .455)
    flat(p, [(rect(-.2 + i * .1, -.1 + i * .1, -.2 + j * .1, -.1 + j * .1), "wood_d") for i in range(4) for j in range(4) if (i + j) % 2], .466)
    for x, z, k in ((-.15, -.15, "white"), (.05, -.05, "white"), (.15, .05, "black"), (-.05, .15, "black"), (.15, .15, "black")):
        rev(p, [(0, .022), (.05, .012), (.075, .02), (.09, 0)], (x, .455, z), k, 5)
    steelstool(r, -.1, -1.5, .4)
    q = put(r, .75, -1.62, 0)                                                         # mouse house from a box
    b(q, (.4, .22, .26), (0, .11, 0), "coral_d coral coral", bevel=0)
    prismz(q, [(-.24, .21), (.24, .21), (0, .36)], -.16, .16, "wood_d")
    art(q, (0, .1, -.13), FRONT, [[(-.05, -.09), (.05, -.09), (.05, .01), (.025, .05), (-.025, .05), (-.05, .01)]], "black", .013)
    art(q, (.13, .12, -.13), FRONT, [rc(0, 0, .06, .06)], "hazard", .013)
    rev(r, [(0, .02), (.02, .045), (.06, .035), (.09, 0)], (.55, 0, -1.72), "steel_l", 6)
    prismz(r, [(.93, 0), (1.05, 0), (.93, .07)], -1.78, -1.7, "hazard")
    rev(r, [(0, .14), (.3, .18), (.28, .15)], (1.35, 0, -1.1), "steel", 9)
    col(r, "Cot", (1.95, .55, .8), (-.55, .27, 1.35))
    col(r, "Board", (1.75, 1.8, .1), (-.55, .9, 1.8))
    col(r, "Toilet", (.6, .95, .45), (1.4, .47, 1.2))
    col(r, "Box", (.42, .8, .8), (1.42, .4, -.1))
    col(r, "Table", (.9, .5, .52), (-.9, .25, -1.4))


@room("Room_Cell_B", (3.27, 1.9, 3.51), (-1.7, .7, -.75, .65), 1800)
def cell_b(r):
    """Two sisters. They had no window, so they painted one."""
    # two bunks on chains
    p = put(r, -.3, 1.4)
    for y, k in ((.4, "cloth_r"), (1.2, "sky_d")):
        b(p, (1.95, .06, .8), (0, y, 0), "steel_d steel_d steel", bevel=0)
        b(p, (1.88, .1, .74), (0, y + .07, 0), "canvas_d canvas canvas", bevel=0)
        b(p, (1.05, .05, .82), (-.35, y + .12, 0), k, bevel=0)
        b(p, (.32, .09, .48), (.75, y + .15, 0), "canvas white white", bevel=0)
    boxes(p, [(.06, 1.85, .06, e * .94, 0, .38, 0) for e in (-1, 1)] + [(.05, .4, .05, e * .9, 0, -.34, 0) for e in (-1, 1)], "steel_d")
    for e in (-1, 1):
        s(p, (e * .94, 1.83, .36), (e * .94, 1.22, -.36), .025, "steel_l")
    # the painted window on a sheet, at the right
    q = put(r, 1.55, .35, 90)
    for x in (-.52, .52):
        s(q, (x, 0, 0), (x, 1.9, 0), .05, "wood_d")
    b(q, (1.1, 1.2, .03), (0, 1.3, 0), "white", bevel=0)
    art(q, (0, 1.3, -.015), FRONT, [rc(0, 0, .84, .94)], "sky", .012)
    art(q, (0, 1.3, -.015), FRONT, [[(-.42, -.47), (.42, -.47), (.42, -.16), (.1, -.06), (-.42, -.24)]], "grass", .023)
    art(q, (0, 1.3, -.015), FRONT, [dsc(.18, .22, .12, 9)] + [bar(.18 + math.sin(a) * .15, .22 + math.cos(a) * .15, .18 + math.sin(a) * .21, .22 + math.cos(a) * .21, .025) for a in [i * .785 for i in range(8)]], "hazard", .023)
    art(q, (0, 1.3, -.015), FRONT, [rc(0, 0, .05, .94), rc(0, 0, .84, .05)], "wood", .036)
    art(q, (0, 1.3, -.015), FRONT, [dsc(-.25, -.32, .04, 6), dsc(-.12, -.27, .04, 6), dsc(.24, -.28, .04, 6)], "poppy", .036)
    # paper cranes on a string from the bunk to the frame
    o = tube(r, sag((-1.2, 1.82, 1.02), (1.5, 1.86, .85), .12, 8), .007, "canvas", 3)
    o["held"] = True
    pts = sag((-1.2, 1.82, 1.02), (1.5, 1.86, .85), .12, 8)
    for i in range(1, 8):
        d = .14 + .1 * (i % 2)
        s(r, pts[i], (pts[i][0], pts[i][1] - d, pts[i][2]), .008, "canvas")["held"] = True
        crane(r, (pts[i][0], pts[i][1] - d - .06, pts[i][2]), i * 37, .95, ("white", "blossom", "sky", "hazard", "coral", "white", "mint")[i - 1])
    toilet(put(r, 1.42, 1.45, 90))
    # low front: a table laid for two, cards, the wool that ran out
    p = put(r, -.75, -1.45)
    b(p, (.85, .05, .5), (0, .4, 0), "steel_d steel steel_l", bevel=0)
    c(p, .06, .38, (0, .2, 0), "steel_d", 6)
    b(p, (.4, .03, .4), (0, .02, 0), "steel_d", bevel=0)
    flat(p, [(rect(-.36, .36, -.14, .14), "cloth_r")], .44)
    for e in (-1, 1):
        plate(p, (e * .24, .435, 0), "white", .09)
        cup(p, (e * .24 + .02, .43, .17), "white", .04, .075, "poppy", False)
    steelstool(r, -1.42, -1.5, .4, key="coral")
    steelstool(r, -.05, -1.5, .4, key="sky")
    rev(r, [(0, .15), (.18, .19), (.17, .15)], (.75, 0, -1.5), "wood_l wood", 9, tone=lambda k, i: i % 2)
    ball(r, (.7, .2, -1.52), .09, "poppy", 7)
    ball(r, (.83, .19, -1.44), .08, "sky", 7)
    s(r, (.7, .24, -1.52), (.98, .44, -1.62), .016, "wood_d")
    F, W_ = [], .2                                                                    # the scarf, two metres and no end
    P = [(.58, .2, -1.4), (.5, .05, -1.28), (.42, .035, -1.05), (.9, .035, -.98), (1.28, .035, -1.2)]
    for i in range(4):
        A, B = Vector(P[i]), Vector(P[i + 1])
        d = (B - A).normalized()
        n = Vector((-d.z, 0, d.x)) * W_ / 2
        for j in range(3):
            u, v = A.lerp(B, j / 3), A.lerp(B, (j + 1) / 3)
            F.append(([tuple(u - n), tuple(v - n), tuple(v + n), tuple(u + n)], ("poppy", "white", "sky")[(i * 3 + j) % 3], (0, 1, 0)))
    skin(r, F)
    col(r, "Bunk", (1.95, 1.8, .85), (-.3, .9, 1.4))
    col(r, "Window", (.1, 1.9, 1.1), (1.55, .95, .35))
    col(r, "Toilet", (.6, .95, .45), (1.42, .47, 1.45))
    col(r, "Table", (.85, .45, .5), (-.75, .22, -1.45))


def rack19(p, w, h, d, rows, r, seed, key="petrol", glow="glow_amber"):
    """Cabinet full of devices: dials, switches, little lamps (Light_Panel)."""
    g, lit = random.Random(seed), group(r, "Light_Panel") if "panel" not in r else bpy.data.objects[r["panel"]]
    r["panel"] = lit.name
    b(p, (w, h - .06, d), (0, .06 + (h - .06) / 2, 0), f"{dk(key)} {key} {light(key)}", bevel=0)
    bx(p, (w - .06, .07, d - .06), (0, .035, 0), "iron")
    y, H = .12, (h - .2) / rows
    Pl, D, K, S_, L = [], [], [], [], []
    for i in range(rows):
        yy = y + H * (i + .5)
        Pl.append(rc(0, yy, w - .1, H - .04))
        kind = g.randrange(3)
        if kind == 0:
            for q in (-1, 1):
                D.append(dsc(q * w * .22, yy, min(H * .33, w * .15), 9))
                K.append(bar(q * w * .22, yy, q * w * .22 + .05 * g.uniform(-1, 1), yy + H * .24, .018))
        elif kind == 1:
            S_ += [rc(-w * .33 + j * w * .11, yy, .03, H * .36) for j in range(4)]
            D.append(dsc(w * .25, yy, H * .28, 9))
        else:
            S_ += [rc(-w * .33 + j * w * .13, yy - H * .14, .05, .035) for j in range(6)]
        L += [rc(-w * .35 + j * .075, yy + H * .3, .035, .03) for j in range(g.randrange(1, 5))]
    F = -d / 2
    art(p, (0, 0, F), FRONT, Pl, "steel", .012)
    art(p, (0, 0, F), FRONT, D, "cream", .023)
    art(p, (0, 0, F), FRONT, K, "poppy", .034)
    art(p, (0, 0, F), FRONT, S_, "iron", .023)
    glow_art(r, p, lit, (0, 0, F), FRONT, L, glow, .023)
    return lit


def glow_art(r, p, g, at, n, polys, key, t=.013, up=(0, 1, 0)):
    """art() on p that belongs to the group g."""
    o = art(p, at, n, polys, key, t, up)
    bpy.context.view_layer.update()
    mw = o.matrix_world.copy()
    o.parent = g
    o.matrix_basis = g.matrix_world.inverted() @ mw
    return o


@room("Room_Radio", (5.8, 2.18, 4.82), (-3, 1.2, -.95, .95), 2800)
def radio(r):
    """The voice of the morning announcement sat here. The sheet with the sentence is worn thin."""
    for i, (x, w, h, n, k) in enumerate(((-2.45, .8, 1.95, 5, "petrol"), (-1.6, .8, 1.95, 4, "petrol"), (.6, .75, 1.75, 4, "olive"))):
        rack19(put(r, x, 2.15), w, h, .6, n, r, 3 + i * 5, k)
    # tape machine with two big reels
    p = put(r, -.45, 2.15)
    b(p, (1.3, 1.85, .56), (0, .98, 0), "steel_d mint mint", bevel=0)
    bx(p, (1.24, .07, .5), (0, .035, 0), "iron")
    art(p, (0, 1.28, -.28), FRONT, [rc(0, 0, 1.16, .98)], "steel_d", .012)
    for e in (-1, 1):
        c(p, .25, .05, (e * .28, 1.42, -.32), "leather" if e < 0 else "steel_l", 12, "z")
        art(p, (e * .28, 1.42, -.345), FRONT, [dsc(math.sin(a) * .13, math.cos(a) * .13, .06, 7) for a in (0, 2.1, 4.2)], "black", .013)
        c(p, .05, .08, (e * .28, 1.42, -.33), "poppy", 7, "z")
    art(p, (0, 1.05, -.28), FRONT, [rc(-.25 + i * .125, -.08, .07, .1) for i in range(5)], "cream", .023)
    art(p, (0, .45, -.28), FRONT, [rc(0, 0, 1.1, .5)], "mint_d", .012)
    # antenna globe and coil on top
    b(r, (.34, .24, .3), (-2.45, 2.06, 2.15), "wood_d wood wood_l", bevel=0)
    # the desk with the microphone, at the right wall
    p = put(r, 2.45, .35, 90)
    steeltable(p, 2.1, .9, .78, "mint_d", shelf_=False)
    rev(p, [(0, .12), (.04, .11), (.06, .03), (.3, .022)], (-.1, .78, -.2), "iron", 9)
    q = bev.grp("set", p, (-.1, 1.14, -.2), rot=(-14, 0, 0))
    b(q, (.15, .22, .1), (0, 0, 0), "steel_l", bevel=0)
    art(q, (0, 0, .05), (0, 0, 1), [rc(0, -.07 + i * .035, .12, .014) for i in range(5)], "iron", .012)
    art(q, (0, 0, -.05), FRONT, [rc(0, -.07 + i * .035, .12, .014) for i in range(5)], "iron", .012)
    b(q, (.17, .03, .12), (0, -.03, 0), "poppy", bevel=0)
    b(p, (.32, .02, .42), (.3, .795, -.12), "paper", bevel=0, rot_y=7)
    art(put(p, .3, -.12, 7), (0, .805, 0), UP, [rc(0, .15 - i * .05, .24 - .05 * (i % 2), .018) for i in range(6)], "asphalt", .012, (0, 0, 1))
    b(p, (.5, .34, .34), (-.72, .95, .12), "wood_d wood wood_l", bevel=0)
    art(p, (-.72, .95, -.05), FRONT, [rc(-.1, 0, .24, .24)], "canvas", .012)
    art(p, (-.72, .95, -.05), FRONT, [dsc(.14, .06, .05, 8), dsc(.14, -.07, .04, 8)], "brass", .012)
    boxes(p, [(.3, .16, .3, .8, .78, .12, 0)], "petrol")
    boxes(p, [(.022, .1, .022, .7 + i * .05, .94, .05, 0) for i in range(5)], "steel_l")
    kettle(p, (.52, .785, .24), "poppy", .09)
    b(p, (.34, .26, .03), (.05, .895, .36), "brass", bevel=0, rot=(10, 0, 0))
    art(p, (.05, .895, .342), (0, .17, -1), [rc(0, 0, .28, .2)], "sky", .014)
    art(p, (.05, .895, .342), (0, .17, -1), [[(-.14, -.1), (.14, -.1), (.14, -.03), (-.14, .0)]], "grass", .025)
    hoop(p, .1, .02, (-.38, .8, -.28), "black", 9, 4)                                  # headphones
    for e in (-1, 1):
        c(p, .05, .05, (-.38 + e * .1, .81, -.28), "iron", 7)
    # chair with a blanket: the nights were long
    q = steelchair(r, 1.6, .35, -90, "petrol")
    skin(q, [([(-.25, .93, .24 + e * .02), (.25, .93, .24 + e * .02), (.28, .36, .26 + e * .02), (-.24, .3, .26 + e * .02)], "cloth_r", (0, 0, e)) for e in (-1, 1)])
    # low front: crates of tapes, spare horn, a camp bed for the night shift
    p = put(r, -2.25, -1.9)
    b(p, (1.3, .4, .5), (0, .22, 0), "steel_d steel steel", bevel=0)
    boxes(p, [(.05, .3, .3, -.55 + i * .1, .38, 0, (i * 2) % 3) for i in range(11)], "poppy cream petrol")
    art(p, (0, .2, -.25), FRONT, [rc(0, 0, .9, .16)], "white", .013)
    text(p, "6.00  6.00  6.00", (0, .2, -.25), FRONT, .038, "petrol_d", .24, .024)
    q = bev.grp("set", r, (-.85, .0, -1.95), rot=(0, 30, 0))
    rev(q, [(0, .34), (.03, .33), (.2, .2), (.42, .11), (.55, .1), (.56, .06)], (0, 0, 0), "canvas canvas_d", 10, tone=lambda k, i: i % 2)
    p = put(r, .95, -1.95)
    b(p, (1.9, .06, .74), (0, .32, 0), "olive_d olive olive", bevel=0)
    for e in (-1, 0, 1):
        for q_ in (-1, 1):
            s(p, (e * .85, 0, q_ * .32), (e * .85, .32, -q_ * .3), .04, "wood_l")
    b(p, (.4, .1, .5), (.7, .39, 0), "canvas white white", bevel=0)
    b(p, (.9, .06, .78), (-.3, .37, 0), "petrol_d petrol_l petrol_l", bevel=0, rot_y=4)
    b(p, (.22, .04, .16), (.2, .37, -.1), "hazard", bevel=0, rot_y=20)
    tube(r, [(1.0, .02, 1.95), (1.35, .02, 1.6), (1.5, .02, .95), (1.98, .02, .8)], .02, "black", 4)
    col(r, "Racks", (3.85, 1.9, .62), (-.95, .95, 2.15))
    col(r, "Desk", (.9, .9, 2.1), (2.45, .45, .35))
    col(r, "Crate", (1.3, .6, .5), (-2.25, .3, -1.9))
    col(r, "Horn", (.6, .5, .6), (-.85, .25, -1.95))
    col(r, "Bed", (1.9, .42, .75), (.95, .21, -1.95))


@room("Room_Switchboard", (5.8, 2.06, 4.71), (-3, 1.5, -1.0, .55), 2800)
def switchboard(r):
    """Three women connected families across the wall. The scarf grew between two calls."""
    lit = group(r, "Light_Panel")
    p = put(r, -.9, 2.05)
    W = 4.0
    b(p, (W, .72, .6), (0, .42, 0), "wood_d wood wood", bevel=0)
    bx(p, (W - .1, .07, .5), (0, .035, 0), "iron")
    b(p, (W, 1.22, .3), (0, 1.38, .16), "wood_d wood wood_l", bevel=0)
    b(p, (W + .1, .08, .4), (0, 2.02, .14), "wood_d wood_l wood_l", bevel=0)
    b(p, (W, .05, .34), (0, .8, -.42), "wood_d wood_l wood_l", bevel=0)                 # ledge
    boxes(p, [(.05, .3, .2, x, .5, -.36, 0) for x in (-1.9, -.66, .66, 1.9)], "wood_d")
    g = random.Random(4)
    for i in range(3):
        cx = -1.32 + i * 1.32
        art(p, (cx, 1.4, .01), FRONT, [rc(0, 0, 1.2, 1.04)], "iron", .012)
        J = [rc(-.5 + a * .111, .42 - e * .12, .04, .04) for a in range(10) for e in range(6)]
        art(p, (cx, 1.4, .01), FRONT, J, "brass", .023)
        glow_art(r, p, lit, (cx, 1.4, .01), FRONT, [rc(-.5 + g.randrange(10) * .111, -.4 + .0, .05, .05) for _ in range(4)], ("glow_amber", "glow_green", "glow_amber")[i], .023)
        # cords from the ledge to the holes
        for j in range(4):
            x0, a, e = cx - .4 + j * .27, g.randrange(10), g.randrange(4)
            x1, y1 = cx - .5 + a * .111, 1.82 - e * .12
            tube(p, [(x0, .84, -.4), (x0, 1.0, -.38), ((x0 + x1) / 2, (1.0 + y1) / 2 - .1, -.2), (x1, y1, -.01)], .015, ("poppy", "sky", "hazard", "white")[(i + j) % 4], 4)["held"] = True
        art(p, (cx, .66, -.3), FRONT, [rc(0, -.12, 1.1, .4)], "wood_l", .012)
        b(p, (.4, .13, .03), (cx, 1.985, -.02), "white", bevel=0)
        text(p, ("EVA", "IRMA", "NINA")[i], (cx, 1.985, -.035), FRONT, .05, "petrol_d", .24, .012)
        q = steelstool(r, -.9 + cx, 1.02, .6, .19, ("poppy", "mint", "hazard")[i])
        if i == 1:
            c(q, .215, .05, (0, .605, 0), "blossom", 9)
    hoop(p, .1, .018, (.62, .85, -.42), "black", 9, 4)                                 # headset on the ledge
    c(p, .05, .05, (.52, .855, -.42), "iron", 7)
    cup(p, (-1.72, .825, -.42), "white", .05, .09, "poppy")
    # the unfinished scarf from the middle stool down to the floor, over the lane it lies flat
    F, P = [], [(-.75, .65, 1.02), (-.62, .3, .88), (-.5, .035, .62), (.0, .035, .12), (.7, .035, .02), (1.2, .035, .3)]
    for i in range(5):
        A, B = Vector(P[i]), Vector(P[i + 1])
        d = (B - A).normalized()
        n = Vector((-d.z, 0, d.x)).normalized() * .12
        for j in range(4):
            u, v = A.lerp(B, j / 4), A.lerp(B, (j + 1) / 4)
            F.append(([tuple(u - n), tuple(v - n), tuple(v + n), tuple(u + n)], ("poppy", "cream", "sky_d")[(i * 4 + j) % 3], (.2, 1, -.2)))
    skin(r, F)
    # directory shelf and a wall clock on a post, right side
    p = put(r, 2.62, 1.45, 90)
    ys = shelf(p, 1.5, 1.45, .42, 3, "petrol")
    for j in range(3):
        n = 6 - j
        boxes(p, [(.17, .3 - .02 * (i % 3), .28, -.6 + i * .2, ys[j] - .012, 0, (i + j) % 3) for i in range(n)], "hazard cream coral")
        art(p, (0, ys[j] + .17, -.14), FRONT, [rc(-.6 + i * .2, 0, .1, .08) for i in range(n)], "petrol_d", .013)
    pot(p, (.45, 1.45, 0), .12, .17, "white", 8)
    tuft(p, (.45, 1.62, 0), 8, .04, .4, "grass_d grass", 6, .04, 30)
    # the supervisor's table on the right, low
    p = put(r, 2.45, -.35, 90)
    steeltable(p, 1.3, .8, .76, "hazard")
    phone(p, -.35, .765, .0, 170, "white")
    phone(p, .05, .765, .12, 184, "poppy")
    b(p, (.4, .03, .3), (.38, .775, -.08), "petrol", bevel=0, rot_y=8)
    b(p, (.36, .02, .26), (.38, .797, -.08), "white", bevel=0, rot_y=8)
    rev(p, [(0, .05), (.14, .07), (.13, .05)], (-.1, .765, -.24), "sky", 7)
    blooms(p, [(-.12, .95, -.26), (-.06, .97, -.2), (-.14, .96, -.2)], .05, "poppy hazard", 2)
    # low front: coats and shoes left behind, cable drum, wool basket, tool bag
    p = put(r, -2.3, -1.9)
    c(p, .42, .06, (0, .03, 0), "wood_l", 11)
    c(p, .42, .06, (0, .57, 0), "wood_l", 11)
    c(p, .27, .5, (0, .3, 0), "poppy", 11)
    c(p, .07, .02, (0, .606, 0), "iron", 7)
    tube(p, [(.26, .3, .05), (.55, .03, -.1), (.8, .03, .12), (1.05, .03, .0)], .022, "poppy", 4)
    p = put(r, -.6, -1.95)
    b(p, (1.5, .06, .4), (0, .42, 0), "wood_d wood_l wood_l", bevel=0)
    boxes(p, [(.05, .4, .34, e * .62, 0, 0, 0) for e in (-1, 1)], "wood_d")
    b(p, (.4, .22, .16), (-.42, .56, 0), "leather_d leather leather", bevel=0)
    tube(p, [(-.52, .66, 0), (-.5, .8, 0), (-.34, .8, 0), (-.32, .66, 0)], .014, "leather_d", 4)
    b(p, (.55, .08, .34), (.3, .49, 0), "petrol_d petrol petrol", bevel=0, rot_y=5)
    for i, k in enumerate(("poppy", "sky_d", "hazard_d")):
        q = put(p, -.45 + i * .42, -.02, (4, -7, 10)[i])
        for e in (-1, 1):
            extr(q, [(e * .06 - .035, .1), (e * .06 + .035, .1), (e * .06 + .04, -.08), (e * .06, -.14), (e * .06 - .04, -.08)], .012, .08, k)
    rev(r, [(0, .19), (.24, .25), (.22, .2)], (1.05, 0, -1.8), "wood_l wood_d", 10, tone=lambda k, i: i % 2)
    for x, z, k in ((.96, -1.86, "poppy"), (1.14, -1.8, "cream"), (1.02, -1.68, "sky_d")):
        ball(r, (x, .26, z), .1, k, 7)
    for e in (-1, 1):
        s(r, (1.05, .26, -1.8), (1.05 + e * .22, .55, -1.74), .016, "wood_l")
    rev(r, [(0, .14), (.02, .15), (.03, .03), (.9, .025)], (2.4, 0, -1.7), "steel_d", 8)  # a small fan
    c(r, .2, .06, (2.4, .95, -1.74), "mint", 10, "z")
    art(r, (2.4, .95, -1.77), FRONT, [[(0, 0), (math.sin(a) * .16, math.cos(a) * .16), (math.sin(a + .7) * .16, math.cos(a + .7) * .16)] for a in (0, 1.57, 3.14, 4.71)], "steel_l", .013)
    col(r, "Board", (4.05, 2.0, .75), (-.9, 1.0, 2.0))
    col(r, "Shelf", (.45, 1.5, 1.5), (2.62, .75, 1.45))
    col(r, "Table", (.8, .85, 1.3), (2.45, .42, -.35))
    col(r, "Drum", (.8, .6, .8), (-2.3, .3, -1.9))
    col(r, "Bench", (1.5, .55, .4), (-.6, .27, -1.95))


@room("Room_ScreenDesk", (5.79, 1.77, 4.9), (-3, 1.4, -.95, .55), 2800)
def screendesk(r):
    """What the X-ray saw: a bear, a trumpet, and somebody's cat."""
    lit = group(r, "Light_Scan")
    p = put(r, -.9, 1.86)
    b(p, (4.0, .74, .8), (0, .42, .05), "petrol_d petrol petrol", bevel=0)
    bx(p, (3.9, .07, .7), (0, .035, .05), "iron")
    b(p, (4.1, .06, 1.0), (0, .81, 0), "steel_d steel_l steel_l", bevel=0)
    art(p, (0, .42, -.35), FRONT, [rc(-1.5 + i * 1.0, 0, .9, .56) for i in range(4)], "petrol_l", .012)
    D = dict(
        bear=[dsc(0, -.05, .1, 8), dsc(0, .08, .07, 8), dsc(-.06, .14, .028, 6), dsc(.06, .14, .028, 6), bar(-.05, -.12, -.12, -.17, .045), bar(.05, -.12, .12, -.17, .045), bar(-.07, .0, -.16, -.04, .04), bar(.07, .0, .16, -.04, .04)],
        horn=[[(-.2, -.02), (.06, -.02), (.2, -.12), (.2, .13), (.06, .03), (-.2, .03)], bar(-.08, -.1, .02, -.1, .025), bar(-.08, -.1, -.08, .0, .025), bar(.02, -.1, .02, .0, .025), rc(-.07, .07, .025, .08), rc(-.02, .07, .025, .08), rc(.03, .07, .025, .08)],
        cat=[[(-.12, -.13), (.1, -.13), (.09, .0), (.0, .06), (-.08, .04)], dsc(-.08, .08, .062, 7), [(-.14, .1), (-.09, .14), (-.13, .19)], [(-.07, .14), (-.02, .1), (-.03, .19)], bar(.09, -.11, .19, -.05, .03), bar(.19, -.06, .18, .06, .03)])
    for i, k in enumerate(("bear", "horn", "cat")):
        q = put(p, -1.35 + i * 1.02, .1, (-6, 0, 6)[i], .84)
        b(q, (.9, .74, .56), (0, .42, 0), "steel_d canvas canvas", bevel=.03)
        b(q, (.6, .5, .3), (0, .42, .38), "steel_d canvas_d canvas_d", bevel=0)
        b(q, (.6, .07, .4), (0, .03, 0), "iron", bevel=0)
        art(q, (0, .45, -.28), FRONT, [rc(0, 0, .8, .58)], "iron", .012)
        glow_art(r, q, lit, (0, .45, -.28), FRONT, [rc(0, 0, .72, .5)], "glow_scan", .023)
        art(q, (0, .45, -.28), FRONT, [rc(0, -.225, .52, .025), rc(0, .185, .52, .025), rc(-.25, -.02, .025, .42), rc(.25, -.02, .025, .42), rc(0, .22, .14, .025)], "petrol_d", .034)
        art(q, (0, .45, -.28), FRONT, D[k], "petrol_d", .034)
    # keyboard, big red button, a sandwich
    b(p, (.8, .05, .26), (-.35, .86, -.34), "canvas_d canvas canvas", bevel=0, rot=(-6, 0, 0))
    art(p, (-.35, .89, -.34), (0, 1, -.1), [rc(-.32 + (i % 9) * .08, .07 - (i // 9) * .065, .055, .045) for i in range(27)], "steel_d", .014, (0, 0, 1))
    b(p, (.24, .08, .22), (.5, .87, -.34), "hazard", bevel=0)
    rev(p, [(0, .08), (.05, .08), (.07, .05)], (.5, .905, -.34), "poppy", 9)
    plate(p, (.95, .84, -.32), "white", .13)
    prismz(p, [(.87, .852), (1.04, .852), (.87, .96)], -.38, -.26, "straw_l")
    cup(p, (1.25, .835, -.36), "white", .05, .09, "sky_d")
    b(p, (.26, .32, .26), (1.72, 1.0, .1), "steel_d steel steel_l", bevel=0)
    # confiscation shelf at the right: every thing with a tag
    p = put(r, 2.6, 1.0, 90)
    ys = shelf(p, 2.1, 1.75, .45, 3, "steel")
    teddy(p, -.75, ys[0], -.02, 6, 1.1)
    ball(p, (-.2, ys[0] + .14, 0), .14, "poppy white", 8, tone=lambda k, i: i % 2)
    b(p, (.55, .26, .3), (.55, ys[0] + .13, 0), "sky_d sky sky", bevel=0)
    rev(p, [(0, .1), (.05, .12), (.12, .05), (.3, .035), (.34, .06)], (-.7, ys[1], 0), "white sky", 8, tone=lambda k, i: i % 2)
    b(p, (.5, .3, .2), (-.12, ys[1] + .15, 0), "wood_d wood wood_l", bevel=0)
    art(p, (-.12, ys[1] + .15, -.1), FRONT, [dsc(-.1, 0, .09, 9), dsc(.13, .05, .035, 6)], "canvas", .013)
    for i in range(3):
        rev(p, [(0, .05), (.2, .055), (.27, .02), (.34, .02)], (.42 + i * .16, ys[1], .0), ("green", "coral", "green")[i], 6)
    rev(p, [(0, .16), (.02, .23), (.05, .12), (.18, .1), (.2, 0)], (-.6, ys[2], 0), "straw poppy", 10, tone=lambda k, i: 1 if k == 2 else 0)
    q = bev.grp("set", p, (.3, ys[2] + .05, 0), rot=(0, 0, -90))                         # the trumpet itself
    rev(q, [(-.35, .025), (.15, .03), (.3, .06), (.38, .14), (.37, .1)], (0, 0, 0), "brass", 8)
    boxes(p, [(.03, .14, .03, .16 + i * .06, ys[2] + .06, 0, 0) for i in range(3)], "brass")
    art(p, (0, 0, -.2), FRONT, [rc(x, y, .12, .07) for x, y in ((-.75, ys[0] - .0), (-.2, ys[0]), (.55, ys[0]), (-.7, ys[1]), (-.12, ys[1]), (.55, ys[1]), (-.6, ys[2]), (.3, ys[2]))], "white", .05)
    # swivel chair at the desk edge (the lane stays free)
    q = put(r, .75, 1.05, 200)
    c(q, .24, .08, (0, .48, 0), "poppy", 9)
    c(q, .035, .42, (0, .25, 0), "steel_l", 6)
    for i in range(5):
        a = i * 1.257
        s(q, (0, .06, 0), (math.cos(a) * .25, .03, math.sin(a) * .25), .045, "iron")
    b(q, (.4, .28, .06), (0, .84, .24), "poppy", bevel=0, rot=(8, 0, 0))
    s(q, (0, .46, .18), (0, .82, .27), .06, "iron")
    # low front: bags that have to wait, a cat basket with an open lid
    p = put(r, -2.25, -2.05, 5)
    b(p, (.95, .3, .55), (0, .15, 0), "leather_d leather leather", bevel=0)
    corners(p, .95, .3, .55, "leather_d", .09)
    p = put(r, -2.15, -2.02, -7, .3)
    b(p, (.75, .24, .46), (0, .12, 0), "mint_d mint mint", bevel=0)
    boxes(p, [(.05, .25, .48, e * .2, 0, 0, 0) for e in (-1, 1)], "white")
    p = put(r, -.75, -1.95, -8)
    b(p, (.72, .4, .5), (0, .2, 0), "wood_d wood_l wood_l", bevel=0)
    art(p, (0, .2, -.25), FRONT, [rc(-.27 + i * .09, 0, .03, .28) for i in range(7)], "wood_d", .013)
    q = bev.grp("set", p, (0, .4, .25), rot=(105, 0, 0))
    b(q, (.74, .04, .5), (0, .02, -.25), "wood_l", bevel=0)
    b(p, (.6, .05, .4), (0, .405, 0), "cloth_r", bevel=0)
    text(p, "MIMI", (0, .2, -.25), FRONT, .055, "poppy", .26, .026)
    rev(r, [(0, .11), (.05, .13), (.045, .1)], (.0, 0, -2.0), "sky white", 9, tone=lambda k, i: 0)
    c(r, .095, .012, (.0, .046, -2.0), "white", 9)
    for i in range(6):                                                                # paw prints that lead to the door
        x, z = -.55 - i * .4, -1.25 + .22 * i + .07 * (i % 2)
        z = min(z, .1 + .05 * (i % 2))
        flat(r, [([(x + u, z + v) for u, v in dsc(0, 0, .04, 6)], "white")] + [([(x + u, z + v) for u, v in dsc(-.06, k_, .017, 5)], "white") for k_ in (-.045, 0, .045)], .032)
    p = put(r, 1.5, -1.95, 0)
    steeltable(p, 1.5, .65, .6, "mint")
    rev(p, [(0, .2), (.09, .26), (.08, .22)], (-.4, .6, 0), "petrol", 9)
    for i, (x, z, k) in enumerate(((-.47, 0, "brass"), (-.36, .07, "poppy"), (-.36, -.08, "steel_l"), (-.42, .03, "sky"))):
        bx(p, (.09, .05, .06), (x, .67 + .012 * i, z), k, rot_y=i * 40)
    b(p, (.44, .03, .32), (.3, .615, 0), "white", bevel=0, rot_y=-6)
    s(p, (.2, .645, .05), (.42, .645, -.08), .02, "poppy")
    col(r, "Desk", (4.05, 1.5, 1.0), (-.9, .75, 1.89))
    col(r, "Shelf", (.45, 1.8, 2.1), (2.6, .9, 1.0))
    col(r, "Bags", (.95, .55, .55), (-2.25, .27, -1.95))
    col(r, "Basket", (.72, .5, .5), (-.75, .25, -1.95))
    col(r, "Table", (1.5, .65, .65), (1.5, .32, -1.95))


@room("Room_Interview", (5.66, 2.05, 4.62), (-3, .95, -.95, .6), 2600)
def interview(r):
    """One lamp, two chairs, and a box of crayons for those who had to come along."""
    # the mirror nobody believed in
    p = put(r, -1.55, 2.24)
    for x in (-1.15, 1.15):
        s(p, (x, 0, 0), (x, 2.05, 0), .08, "steel_d")
    b(p, (2.4, 1.15, .07), (0, 1.45, 0), "steel_d steel steel_l", bevel=0)
    art(p, (0, 1.45, -.035), FRONT, [rc(0, 0, 2.2, .96)], "glass_d", .012)
    art(p, (0, 1.45, -.035), FRONT, [[(-.9, -.48), (-.55, -.48), (.05, .48), (-.3, .48)], [(-.4, -.48), (-.28, -.48), (.32, .48), (.2, .48)]], "glass", .023)
    art(p, (.78, 1.3, -.035), FRONT, [dsc(0, 0, .13, 9)], "glass", .023)                 # a face behind it
    b(p, (2.3, .5, .32), (0, .27, .0), "petrol_d petrol petrol_l", bevel=0)
    art(p, (0, .27, -.16), FRONT, [rc(-.75 + i * .75, 0, .68, .38) for i in range(3)], "petrol_d", .012)
    for i in range(3):
        b(p, (.3, .1, .24), (-.8 + i * .32, .56, 0), ("cream", "canvas", "cream")[i], bevel=0)
    # tape recorder cabinet
    p = put(r, .35, 2.1)
    cabinet(p, 1.0, .92, .55, "olive", 2)
    b(p, (.72, .2, .4), (0, 1.0, 0), "steel_d canvas canvas", bevel=0)
    for e in (-1, 1):
        c(p, .15, .03, (e * .17, 1.11, .02), "leather", 10)
        c(p, .045, .05, (e * .17, 1.12, .02), "white", 7)
    art(p, (0, .98, -.2), FRONT, [rc(-.22 + i * .11, 0, .07, .06) for i in range(5)], "poppy", .012)
    # the table on the right, lamp turned to the visitor's chair
    p = put(r, 1.95, .95, 0)
    steeltable(p, 1.5, 1.0, .77, "steel", edge="steel_d")
    s(p, (-.5, .78, .2), (-.5, 1.12, .28), .035, "iron")
    c(p, .1, .03, (-.5, .79, .2), "iron", 8)
    s(p, (-.5, 1.12, .28), (-.36, 1.28, .02), .035, "iron")
    q = bev.grp("set", p, (-.33, 1.24, -.04), rot=(34, 0, 20))
    rev(q, [(-.1, .16), (.04, .08), (.09, .05)], (0, 0, 0), "green", 9)
    g = group(r, "Light_Lamp")
    rev(g, [(-.02, .1), (.02, .12)], (1.95 - .35, 1.155, .95 - .09), "glow_window", 8)["held"] = True
    b(p, (.32, .025, .24), (.05, .785, .14), "cream", bevel=0, rot_y=5)
    b(p, (.3, .02, .22), (.05, .805, .14), "white", bevel=0, rot_y=5)
    s(p, (.1, .825, .18), (.18, .825, .06), .016, "black")
    c(p, .04, .1, (.42, .82, -.24), "glass", 7)
    b(p, (.22, .1, .13), (.05, .82, -.3), "sky", bevel=0)                               # handkerchiefs, half used
    cone(p, (.05, .86, -.3), .06, .12, "white", 4)
    steelchair(r, 1.95, 1.85, 0, "petrol")
    steelchair(r, 1.95, .0, 172, "wood_l", "steel_d")
    # child's corner, low by the window: small chair, drawings, blocks
    p = put(r, .75, -1.85)
    b(p, (1.1, .05, .65), (0, .44, 0), "coral_d coral coral", bevel=0)
    boxes(p, [(.06, .42, .06, e * .46, 0, q_ * .25, 0) for e in (-1, 1) for q_ in (-1, 1)], "coral_d")
    q = put(p, -.2, 0, 8, .467)
    b(q, (.42, .012, .32), (0, .006, 0), "white", bevel=0)
    art(q, (0, .012, 0), UP, [rc(0, -.03, .32, .07)], "steel", .012, (0, 0, 1))              # the wall, and a sun on both sides
    art(q, (0, .012, 0), UP, [dsc(-.12, .1, .035, 7), dsc(.12, .1, .035, 7)], "hazard", .012, (0, 0, 1))
    art(q, (0, .012, 0), UP, [bar(-.12, -.13, -.12, -.08, .02), bar(.12, -.13, .12, -.08, .02), dsc(0, .06, .03, 6)], "poppy", .024, (0, 0, 1))
    for i, k in enumerate(("poppy", "sky_d", "hazard", "green", "coral")):
        s(p, (.15 + i * .07, .478, -.12), (.18 + i * .065, .478, .04), .024, k)
    for x, z, w, k in ((.45, -1.25, 170, "hazard"), (1.68, -1.75, -80, "sky")):
        q = bev.grp("set", r, (x, 0, z - .05), rot_y=w)
        b(q, (.32, .04, .3), (0, .28, 0), k, bevel=0)
        b(q, (.32, .16, .035), (0, .5, .14), k, bevel=0)
        boxes(q, [(.035, .28, .035, e * .13, 0, e2 * .12, 0) for e in (-1, 1) for e2 in (-1, 1)] + [(.035, .32, .03, e * .13, .26, .14, 0) for e in (-1, 1)], "white")
    teddy(r, 1.7, .3, -1.8, 100, .8, "canvas_d")
    boxes(r, [(.13, .13, .13, 2.35, 0, -1.95, 0), (.13, .13, .13, 2.52, 0, -1.9, 1), (.13, .13, .13, 2.42, .131, -1.93, 2)], "poppy sky hazard")
    # waiting bench with a coat and a number
    p = put(r, -1.75, -1.95)
    for i in range(4):
        b(p, (.5, .05, .42), (-.84 + i * .56, .44, 0), ("mint", "mint", "poppy", "mint")[i], bevel=0)
        b(p, (.5, .3, .04), (-.84 + i * .56, .72, -.23), ("mint", "mint", "poppy", "mint")[i], bevel=0, rot=(-8, 0, 0))
    boxes(p, [(2.2, .05, .06, 0, .37, 0, 0)] + [(.06, .4, .36, e * .9, 0, 0, 0) for e in (-1, 1)] + [(.04, .3, .04, -.84 + i * .56, .38, -.2, 0) for i in range(4)], "steel_d")
    b(p, (.46, .1, .36), (-.84, .51, .02), "blue_d blue blue", bevel=0, rot_y=7)
    b(p, (.14, .01, .1), (.28, .474, .05), "white", bevel=0, rot_y=20)
    # coat stand
    s(r, (2.6, 0, -.95), (2.6, 1.75, -.95), .05, "wood_d")
    c(r, .2, .05, (2.6, .025, -.95), "wood_d", 8)
    for a in (0, 2.1, 4.2):
        s(r, (2.6, 1.6, -.95), (2.6 + math.cos(a) * .2, 1.74, -.95 + math.sin(a) * .2), .035, "wood_d")
    rev(r, [(1.72, .15), (1.74, .2), (1.76, .11), (1.87, .1), (1.88, 0)], (2.6, 0, -.95), "petrol_d", 9)
    col(r, "Mirror", (2.4, 2.0, .4), (-1.55, 1.0, 2.3))
    col(r, "Cabinet", (1.0, 1.1, .55), (.35, .55, 2.1))
    col(r, "Table", (1.5, .85, 1.0), (1.95, .42, .95))
    col(r, "Table", (1.1, .5, .65), (.75, .25, -1.85))
    col(r, "Chairs", (2.2, .8, .5), (-1.75, .4, -1.98))


@room("Room_EyeControl", (6.01, 2.18, 4.7), (-3, 1.4, -.95, .45), 2800)
def eyecontrol(r):
    """Five levers for five lights. Whoever sat here named them after his daughters."""
    lit = group(r, "Light_Panel")
    # console in a flat curve along the back
    N = 5
    cen, R_ = Vector((-.33, 0, -3.1)), 5.18
    for i in range(N):
        a = math.radians(-23 + i * 11.5)
        p = put(r, cen.x + math.sin(a) * R_, cen.z + math.cos(a) * R_, math.degrees(a))
        prism(p, [(-.38, 0), (-.38, .72), (-.5, .8), (-.46, .86), (.1, 1.06), (.3, 1.06), (.3, 0)], .515, (0, 0, 0), "petrol")
        art(p, (0, .4, -.38), FRONT, [rc(0, 0, .9, .58)], "petrol_l", .012)
        nn = Vector((0, .56, -.2)).normalized()
        fc = (0, .96, -.18)
        art(p, fc, nn, [rc(0, 0, .97, .5)], "steel_d", .013)
        art(p, fc, nn, [rc(.28, .0, .3, .34)], "cream", .024)
        art(p, fc, nn, [bar(.28, -.12, .28 + .1 * math.sin(i * 2.0), .1, .02)] + [dsc(-.05, -.14 + .1 * j, .03, 6) for j in range(3)], "poppy", .035)
        glow_art(r, p, lit, fc, nn, [dsc(-.38, .15, .05, 8)], ("glow_beam", "glow_beam", "glow_red", "glow_beam", "glow_beam")[i], .026)
        art(p, fc, nn, [rc(-.38, -.05, .05, .26)], "black", .024)                       # slot and lever
        t = (.07, .07, -.05, .07, .07)[i]
        s(p, (-.38, .94, -.2), (-.38, 1.2, -.24 + t), .035, "steel_l")
        ball(p, (-.38, 1.23, -.245 + t), .055, "poppy", 7)
        b(p, (.36, .1, .02), (-.3, .765, -.485), "white", bevel=0, rot=(-32, 0, 0))["held"] = True
    for i, w in enumerate(("ADA", "BEA", "CLEO", "DORA", "EMMA")):
        a = math.radians(-23 + i * 11.5)
        p = put(r, cen.x + math.sin(a) * R_, cen.z + math.cos(a) * R_, math.degrees(a))
        text(bev.grp("set", p, (-.3, .765, -.4955), rot=(-32, 0, 0)), w, (0, 0, 0), FRONT, .038, "petrol_d", .24, .013)
    # periscope from the ceiling line in the right corner
    p = put(r, 2.56, .82)
    c(p, .4, .06, (0, .03, 0), "steel_d", 10)
    rev(p, [(.05, .1), (1.25, .1), (1.25, .15), (1.6, .15), (1.62, .1), (2.18, .1)], (0, 0, 0), "steel_l steel", 9, tone=lambda k, i: 1 if k in (1, 2) else 0)
    b(p, (.34, .22, .24), (0, 1.42, -.2), "iron iron steel_d", bevel=0)
    for e in (-1, 1):
        c(p, .05, .1, (e * .08, 1.44, -.36), "black", 7, "z")
        s(p, (e * .1, 1.36, -.1), (e * .42, 1.3, -.12), .045, "steel_d")
        s(p, (e * .34, 1.315, -.115), (e * .47, 1.29, -.123), .062, "poppy")
    # map table: the strip, the river and five cones of light
    p = put(r, 2.3, -.75, 0)
    b(p, (1.2, .06, 1.0), (0, .8, 0), "wood_d wood wood_l", bevel=0)
    c(p, .12, .76, (0, .4, 0), "steel_d", 8)
    b(p, (.6, .05, .6), (0, .025, 0), "steel_d", bevel=0)
    flat(p, [(rect(-.52, -.3, -.42, .42), "concrete"), (rect(-.3, .28, -.42, .42), "poppy"), (rect(.28, .52, -.42, .42), "sky")], .843)
    C_ = []
    for x, z, a in ((-.3, .28, .3), (-.3, -.22, -.2), (.02, .16, 1.0), (.02, .16, -.9)):
        C_.append(([(x, z), (x + math.cos(a + .24) * .3, z + math.sin(a + .24) * .3), (x + math.cos(a) * .33, z + math.sin(a) * .33), (x + math.cos(a - .24) * .3, z + math.sin(a - .24) * .3)], "hazard"))
    flat(p, C_, .855)
    c(p, .05, .12, (.02, .9, .16), "white", 8)
    for x, z in ((-.1, -.3), (.12, -.26), (.0, -.1), (.18, -.05)):
        cone(p, (x, .84, z), .025, .06, "black", 4)
    # swivel chair with a cushion, set back
    q = put(r, .85, .9, 190)
    c(q, .25, .08, (0, .5, 0), "leather", 9)
    c(q, .19, .07, (0, .56, 0), "blossom", 8)
    c(q, .035, .42, (0, .26, 0), "steel_l", 6)
    for i in range(5):
        a = i * 1.257
        s(q, (0, .06, 0), (math.cos(a) * .26, .03, math.sin(a) * .26), .045, "iron")
    b(q, (.42, .34, .06), (0, .92, .25), "leather", bevel=0, rot=(8, 0, 0))
    s(q, (0, .48, .18), (0, .84, .28), .06, "iron")
    # low front: a spare lamp with its lens, a lunch for one, a toy theatre with five dolls
    p = put(r, -2.3, -1.9, -20)
    c(p, .36, .4, (0, .42, 0), "steel_d", 11, "z")
    rev(p, [(.2, .36), (.24, .4), (.28, .36)], (0, .42, 0), "steel_l", 11, rot=(-90, 0, 0))
    art(p, (0, .42, -.27), FRONT, [dsc(0, 0, .33, 11)], "glass", .02)
    art(p, (0, .42, -.27), FRONT, [[(-.2, -.06), (-.1, -.18), (.16, .14), (.06, .24)]], "white", .032)
    boxes(p, [(.8, .06, .4, 0, 0, 0, 0)] + [(.06, .42, .1, e * .39, 0, 0, 0) for e in (-1, 1)], "petrol")
    p = put(r, -.75, -1.95)
    b(p, (1.5, .06, .5), (0, .42, 0), "wood_d wood_l wood_l", bevel=0)
    boxes(p, [(.06, .4, .42, e * .62, 0, 0, 0) for e in (-1, 1)], "petrol_d")
    for i, (h, k) in enumerate(((.3, "poppy"), (.27, "hazard"), (.24, "sky"), (.21, "blossom"), (.17, "mint"))):         # his five, carved
        x = -.55 + i * .2
        rev(p, [(.0, .07 * h / .24), (h * .62, .03)], (x, .45, 0), k, 6)
        ball(p, (x, .45 + h * .8, 0), .055 * h / .24, "canvas", 6)
    b(p, (.24, .13, .16), (.52, .515, 0), "petrol_d petrol petrol", bevel=0)
    c(p, .045, .2, (.33, .55, -.12), "coral", 7)
    c(p, .035, .05, (.33, .67, -.12), "white", 7)
    p = put(r, 1.15, -1.95, 10)
    b(p, (.9, .3, .5), (0, .16, 0), "olive_d olive olive", bevel=0)
    b(p, (.94, .05, .54), (0, .325, 0), "olive_d", bevel=0)
    for i in range(3):
        c(p, .09, .15, (-.25 + i * .25, .42, 0), "glass", 8)
        c(p, .05, .05, (-.25 + i * .25, .52, 0), "brass", 7)
    boots(r, 2.3, -2.05, 12)
    # rings of light painted on the floor
    P = []
    for x, z, R in ((-2.1, -.3, .5), (-.2, -.2, .5)):
        P += [([(x + math.cos(a) * k, z + math.sin(a) * k) for a, k in ((j * .449, R), (j * .449, R - .06), (j * .449 + .449, R - .06), (j * .449 + .449, R))], "hazard") for j in range(14)]
    flat(r, P, .032)
    for i in range(N):
        a = math.radians(-23 + i * 11.5)
        col(r, "Console", (1.04, 1.1, .7), (cen.x + math.sin(a) * R_, .55, cen.z + math.cos(a) * R_), math.degrees(a))
    col(r, "Periscope", (.5, 2.1, .5), (2.56, 1.05, .82))
    col(r, "Table", (1.2, .85, 1.0), (2.3, .42, -.7))
    col(r, "Lamp", (.85, .8, .5), (-2.3, .4, -1.9), -20)
    col(r, "Bench", (1.5, .7, .5), (-.75, .35, -1.95))
    col(r, "Chest", (.9, .5, .5), (1.15, .25, -1.95), 10)


# ================================================================ rooms of the far village: bright painted wood

def painted_bed(p, k, w=1.15, L=1.95, quilt=("coral", "white")):
    """Bed along z, head at +z, a heart cut out of the headboard."""
    b(p, (w, .22, L), (0, .32, 0), f"{dk(k)} {k} {k}", bevel=0)
    boxes(p, [(.09, .34, .09, e * (w / 2 - .05), 0, q * (L / 2 - .05), 0) for e in (-1, 1) for q in (-1, 1)], "white")
    prismz(p, [(-w / 2 - .03, .2), (w / 2 + .03, .2), (w / 2 + .03, .92), (w * .28, 1.14), (-w * .28, 1.14), (-w / 2 - .03, .92)], L / 2 - .02, L / 2 + .06, k)
    art(p, (0, .92, L / 2 - .02), FRONT, [heart(0, 0, .11)], "white", .013)
    b(p, (w + .06, .52, .07), (0, .36, -L / 2 - .02), f"{dk(k)} {k} {k}", bevel=0)
    art(p, (0, .38, -L / 2 - .055), FRONT, [rc(e * w * .24, 0, w * .4, .3) for e in (-1, 1)], "white", .013)
    b(p, (w - .06, .16, L - .08), (0, .48, 0), "canvas white white", bevel=0)
    for e in (-1, 1):
        b(p, (w * .4, .13, .34), (e * w * .23, .61, L / 2 - .26), "canvas white white", bevel=.03, rot=(-14, 0, 0))
    b(p, (w + .05, .1, L * .62), (0, .55, -L * .17), f"{dk(quilt[0])} {quilt[0]} {quilt[0]}", bevel=0)
    n, m_, W, D = 4, 5, (w - .04) / 4, L * .6 / 5
    flat(p, [(rect(-w / 2 + .02 + i * W, -w / 2 + .02 + (i + 1) * W, -L * .47 + j * D, -L * .47 + (j + 1) * D), quilt[1 + (i * 2 + j) % (len(quilt) - 1)]) for i in range(n) for j in range(m_) if (i + j) % 2], .612)


@room("Room_GuestBeds", (5.75, 2.16, 4.84), (-3, 1.5, -1.0, .41), 2800)
def guestbeds(r):
    """Beds made every day for eleven years, a chocolate on each towel."""
    painted_bed(put(r, -2.25, 1.48), "sky", quilt=("coral", "white", "hazard"))
    painted_bed(put(r, -.15, 1.48), "coral", quilt=("mint", "white", "blossom"))
    for x, tw in ((-2.25, "blossom_l"), (-.15, "sky")):                                  # towels with a chocolate
        b(r, (.42, .07, .3), (x, .635, .95), tw, bevel=0)
        b(r, (.34, .06, .24), (x, .69, .95), "white", bevel=0)
        b(r, (.07, .035, .07), (x, .735, .95), "leather", bevel=0, rot_y=45)
    p = put(r, -1.2, 2.2)                                                              # bedside table
    cabinet(p, .62, .62, .46, "mint", 1, drawers=1, knob="coral")
    lamp(p, r, (-.12, .62, .04), .42, "white", .15)
    rev(p, [(0, .05), (.12, .06), (.16, .035), (.2, .045)], (.18, .62, .0), "sky", 7)
    flowers(put(p, 0, 0, 0, .79), [(.16, 0), (.21, .03), (.19, -.04)], 3, key="blossom hazard", blades=0, h=(.12, .22), R=(.05, .07))
    b(p, (.18, .13, .02), (.06, .68, -.18), "white", bevel=0, rot=(12, 0, 0))
    # painted wardrobe and a jug stand on the right
    p = put(r, 1.45, 2.12)
    b(p, (1.35, 1.8, .6), (0, .98, 0), "petrol_d petrol_l petrol_l", bevel=0)
    boxes(p, [(1.25, .1, .5, 0, 0, 0, 0)], "white")
    prismz(p, [(-.74, 1.86), (.74, 1.86), (.7, 1.98), (.25, 2.16), (-.25, 2.16), (-.7, 1.98)], -.35, .3, "white")
    art(p, (0, 0, -.3), FRONT, [rc(e * .33, .98, .58, 1.56) for e in (-1, 1)], "white", .012)
    art(p, (0, 0, -.3), FRONT, [rc(e * .33, y, .48, .66) for e in (-1, 1) for y in (.6, 1.36)], "sky", .023)
    for e in (-1, 1):
        for y, k in ((1.36, "poppy"), (.6, "hazard")):
            art(p, (e * .33, y, -.3), FRONT, [dsc(math.sin(a) * .09, .06 + math.cos(a) * .09, .055, 6) for a in [q * 1.257 for q in range(5)]], k, .034)
            art(p, (e * .33, y, -.3), FRONT, [dsc(0, .06, .04, 6)], "white", .046)
            art(p, (e * .33, y, -.3), FRONT, [bar(0, -.05, 0, -.26, .025), [(0, -.2), (.12, -.1), (.05, -.2)], [(0, -.22), (-.12, -.12), (-.05, -.22)]], "green", .034)
        ball(p, (e * .06, .98, -.31), .035, "brass", 5)
    p = put(r, 2.62, .75, 90)
    cabinet(p, 1.1, .78, .52, "coral", 2, knob="white")
    rev(p, [(0, .13), (.12, .24), (.14, .25), (.1, .18)], (-.18, .78, 0), "white sky", 10, tone=lambda k, i: 1 if k == 1 else 0)
    rev(p, [(0, .07), (.12, .1), (.24, .055), (.3, .07)], (.26, .78, .05), "white sky", 8, tone=lambda k, i: 1 if k == 1 else 0)
    # name cards on the beds' feet
    for x, w in ((-2.25, "ANNA"), (-.15, "OTTO")):
        b(r, (.44, .17, .02), (x, .68, .44), "white", bevel=0, rot=(14, 0, 0))["held"] = True
        text(bev.grp("set", r, (x, .68, .428), rot=(14, 0, 0)), w, (0, 0, 0), FRONT, .055, "petrol_d", .24, .012)
    # low front: slippers in four sizes, bench chest, cradle, rocking chair turned to the river
    for i, (k, q_) in enumerate((("poppy", 1.0), ("sky_d", .95), ("hazard", .75), ("blossom", .6))):
        x = -2.7 + i * .42
        for e in (-1, 1):
            q = put(r, x + e * .07 * q_, -1.35, 0)
            extr(q, [(-.045 * q_, .12 * q_), (.045 * q_, .12 * q_), (.055 * q_, -.08 * q_), (0, -.14 * q_), (-.055 * q_, -.08 * q_)], .012, .06, k)
    p = put(r, -1.95, -2.05)
    b(p, (1.5, .4, .5), (0, .23, 0), "sky_d sky sky", bevel=0)
    b(p, (1.58, .06, .56), (0, .46, 0), "white", bevel=0)
    art(p, (0, .23, -.25), FRONT, [heart(0, 0, .11), heart(-.45, 0, .08), heart(.45, 0, .08)], "poppy", .013)
    b(p, (.5, .12, .4), (-.4, .54, 0), "hazard_d hazard hazard", bevel=0, rot_y=5)
    teddy(p, .3, .48, .0, 14, 1.05, "leather")
    p = put(r, .2, -1.9)                                                               # cradle
    for z in (-.36, .36):
        prismz(p, [(-.36, .1), (-.2, .02), (.2, .02), (.36, .1), (.3, .12), (.18, .07), (-.18, .07), (-.3, .12)], z - .025, z + .025, "white")
        prismz(p, [(-.24, .12), (.24, .12), (.32, .56), (.0, .68), (-.32, .56)], z - .02, z + .02, "mint")
    for e in (-1, 1):
        skin(p, [([(e * .23, .13, -.35), (e * .23, .13, .35), (e * .315, .52, .35), (e * .315, .52, -.35)], "mint", (w * e, 0, 0)) for w in (-1, 1)], held=True)
    boxes(p, [(.12, .06, .7, 0, .065, 0, 0)], "white")
    b(p, (.44, .16, .66), (0, .26, 0), "canvas white white", bevel=0)["held"] = True
    b(p, (.48, .07, .4), (0, .36, -.1), "blossom_d blossom blossom", bevel=0)["held"] = True
    q = put(r, 2.05, -1.55, 200)                                                       # rocking chair
    for e in (-1, 1):
        tube(q, [(e * .27, .16, -.5), (e * .27, .04, -.22), (e * .27, .03, .1), (e * .27, .1, .45), (e * .27, .2, .6)], .025, "white", 4)
        boxes(q, [(.05, .44, .05, e * .27, .03, -.2, 0)], "white")
        s(q, (e * .27, .06, .2), (e * .25, 1.1, .36), .05, "white")
        b(q, (.07, .04, .5), (e * .28, .64, .02), "white", bevel=0)
        s(q, (e * .28, .4, -.2), (e * .28, .64, -.2), .045, "white")
    b(q, (.56, .06, .52), (0, .42, 0), "poppy", bevel=0)
    boxes(bev.grp("set", q, (0, .46, .27), rot=(9, 0, 0)), [(.5, .1, .04, 0, .52, 0, 0), (.5, .07, .04, 0, .06, 0, 0)] + [(.05, .5, .03, -.18 + i * .12, .06, 0, 0) for i in range(4)], "white")
    b(r, (.28, .05, .2), (2.05, .47, -1.53), "sky", bevel=0, rot_y=30)
    # round rag rug
    for i, k in enumerate(("coral", "cream", "sky", "white")):
        flat(r, [([(-.9 + math.cos(a) * (1.25 - .3 * i), -.24 + math.sin(a) * (.62 - .15 * i)) for a in [2 * math.pi * j / 14 for j in range(14)]], k)], .031 + .0105 * i)
    col(r, "Bed", (1.2, .75, 2.05), (-2.25, .37, 1.48))
    col(r, "Bed", (1.2, .75, 2.05), (-.15, .37, 1.48))
    col(r, "Table", (.62, .7, .46), (-1.2, .35, 2.2))
    col(r, "Wardrobe", (1.4, 2.1, .62), (1.45, 1.05, 2.12))
    col(r, "Cabinet", (.52, .9, 1.1), (2.62, .45, .75))
    col(r, "Chest", (1.55, .6, .55), (-1.95, .3, -2.05))
    col(r, "Cradle", (.65, .6, .75), (.2, .3, -1.9))
    col(r, "Chair", (.65, 1.0, .9), (2.05, .5, -1.5), 20)


def cafetable(r, x, z, k, cloth_, R=.42):
    p = put(r, x, z)
    c(p, R, .04, (0, .72, 0), k, 10)
    c(p, .04, .7, (0, .36, 0), "white", 6)
    c(p, .24, .04, (0, .02, 0), "white", 7)
    flat(p, [([(-.26, 0), (0, -.26), (.26, 0), (0, .26)], cloth_)], .752)
    return p


def cafechair(r, x, z, yaw, k):
    q = put(r, x, z, yaw)
    c(q, .21, .05, (0, .45, 0), k, 7)
    boxes(q, [(.035, .44, .035, e * .13, 0, f * .13, 0) for e in (-1, 1) for f in (-1, 1)] + [(.035, .42, .035, e * .15, .46, .17, 0) for e in (-1, 1)] + [(.36, .1, .035, 0, .8, .17, 0), (.27, .06, .03, 0, .64, .17, 0)], k)
    return q


@room("Room_CafeCounter", (5.66, 2.12, 4.69), (-3, 1.25, -.9, .75), 2800)
def cafecounter(r):
    """Coffee is free today, it says so every day. The third cup is still warm."""
    # shelves along the back
    p = put(r, -1.1, 2.18)
    b(p, (3.5, .86, .4), (0, .43, 0), "mint_d mint mint", bevel=0)
    art(p, (0, .44, -.2), FRONT, [rc(-1.45 + i * .58, 0, .5, .66) for i in range(6)], "white", .012)
    ys = [y + .86 for y in shelf(put(p, 0, .03, 0, .86), 3.5, 1.24, .32, 3, "mint", plinth=.05)]
    for j in range(3):
        for i in range(8 - 2 * j):
            x = -1.5 + i * .37
            if (i * 3 + j) % 5 == 4:
                continue
            if j == 0:
                rev(p, [(0, .05), (.1, .075), (.095, .05)], (x, ys[0], -.02), ("white", "coral", "sky")[i % 3], 5)
            elif j == 1:
                rev(p, [(0, .07), (.19, .07), (.25, .05)], (x, ys[1], -.0), ("poppy", "hazard", "sky_d", "white")[i % 4] + " wood_l", 5, tone=lambda k, _: 1 if k > 0 else 0)
            else:
                rev(p, [(0, .05), (.18, .055), (.24, .02), (.3, .02)], (x, ys[2], 0), ("green", "glass", "coral")[i % 3], 5)
    b(p, (1.2, .6, .05), (1.0, 1.75, -.2), "wood_l", bevel=0)["held"] = True
    art(p, (1.0, 1.75, -.225), FRONT, [rc(0, 0, 1.1, .5)], "petrol_d", .012)
    text(p, "COFFEE", (1.0, 1.86, -.225), FRONT, .082, "white", .22, .023)
    text(p, "FREE", (1.0, 1.64, -.225), FRONT, .1, "hazard", .24, .023)
    # counter with a glass case and the machine
    p = put(r, -1.0, 1.2)
    b(p, (3.2, .86, .6), (0, .45, 0), "coral_d coral coral", bevel=0)
    n = 7
    boxes(p, [(3.2 / n - .02, .74, .03, -1.6 + 3.2 / n * (i + .5), .08, -.31, i % 2) for i in range(n)], "white coral")
    b(p, (3.36, .06, .74), (0, .91, 0), "wood_d wood_l wood_l", bevel=0)
    boxes(p, [(1.3, .035, .5, -.75, .94, 0, 0), (1.3, .035, .5, -.75, 1.31, 0, 0)] + [(.03, .36, .03, -.75 + e * .63, .95, f * .23, 0) for e in (-1, 1) for f in (-1, 1)], "white")
    for i, (x, k, k2) in enumerate(((-1.2, "blossom", "poppy"), (-.86, "leather", "cream"), (-.52, "hazard", "white"))):
        plate(p, (x, .975, 0), "white", .15)
        rev(p, [(0, .12), (.09, .12), (.1, .1), (.12, 0)], (x, .985, 0), f"{k} {k2}", 7, tone=lambda q, _: 1 if q > 0 else 0)
    for i in range(3):                                                                # rolls on the glass top
        rev(p, [(0, .05), (.05, .07), (.09, 0)], (-1.1 + i * .27, 1.34, .02 + .05 * (i % 2)), "brass", 5)
    q = put(p, .55, .05, 0, .94)                                                      # coffee machine
    b(q, (.8, .12, .5), (0, .06, 0), "steel_d", bevel=0)
    b(q, (.8, .24, .46), (0, .44, .02), "poppy", bevel=0)
    b(q, (.74, .2, .2), (0, .22, .12), "steel_l", bevel=0)
    boxes(q, [(.84, .04, .5, 0, .56, .02, 0)] + [(.03, .16, .03, x, .16, -.12, 0) for x in (-.36, .36)], "brass")
    for x in (-.2, .2):
        c(q, .05, .06, (x, .31, -.14), "steel_l", 5)
        s(q, (x, .31, -.16), (x, .29, -.34), .04, "black")
        cup(q, (x, .12, -.13), "white", .045, .07, "white", False)
    ball(q, (0, .62, .02), .07, "brass", 7)
    cup(p, (1.2, .935, -.12), "white", .06, .08, "coral")
    c(p, .1, .015, (1.2, .948, -.12), "white", 9)
    rev(p, [(0, .08), (.2, .09)], (1.42, .94, .12), "glass", 8)
    blooms(p, [(1.4, 1.16, .1), (1.46, 1.18, .15), (1.38, 1.17, .17)], .06, "poppy blossom", 3)
    # cake trolley at the right
    p = put(r, 2.45, 1.35, 90)
    boxes(p, [(1.2, .04, .6, 0, .32, 0, 0), (1.2, .04, .6, 0, .78, 0, 0)], "white")
    boxes(p, [(.04, .82, .04, e * .57, .1, f * .27, 0) for e in (-1, 1) for f in (-1, 1)] + [(.04, .04, .6, -.66, .95, 0, 0)], "brass")
    for e in (-1, 1):
        for f in (-1, 1):
            c(p, .07, .05, (e * .57, .07, f * .27), "rubber", 7, "x")
        s(p, (-.57, .9, e * .27), (-.66, .97, e * .27), .04, "brass")
    for i in range(3):                                                                # three tiers for a wedding that is still to come
        c(p, .24 - .07 * i, .16, (.18, .89 + i * .155, 0), ("white", "blossom_l", "white")[i], 8)
        c(p, .252 - .07 * i, .03, (.18, .83 + i * .155, 0), "blossom", 8)
    for e, k in ((-1, "black"), (1, "white")):
        rev(p, [(0, .035), (.09, .02), (.13, .028), (.16, 0)], (.18 + e * .04, 1.275, 0), k, 6)
    boxes(p, [(.2, .02, .2, -.32, .82 + i * .024, 0, i % 2) for i in range(4)], "white sky")
    # two round tables, low by the window
    p = cafetable(r, -2.0, -1.78, "sky", "white")
    for a, k in ((.6, "coral"), (3.6, "hazard")):
        cup(p, (math.cos(a) * .24, .74, math.sin(a) * .24), "white", .045, .07, "coral")
    c(p, .04, .12, (.05, .8, .1), "glass", 6)
    blooms(p, [(.05, .9, .1)], .06, "poppy", 1)
    cafechair(r, -2.65, -1.88, -80, "coral")
    cafechair(r, -1.32, -1.88, 70, "hazard")
    p = cafetable(r, .65, -1.88, "coral", "cream")
    b(p, (.3, .012, .22), (-.05, .765, -.02), "white", bevel=0, rot_y=14)
    art(put(p, -.05, -.02, 14), (0, .771, 0), UP, [rc(0, .06 - i * .04, .22, .014) for i in range(4)], "asphalt", .012, (0, 0, 1))
    plate(p, (.2, .752, .14), "white", .1)
    cafechair(r, .0, -1.88, -90, "mint")
    cafechair(r, 1.3, -1.98, 84, "sky")
    # newspaper stand
    p = put(r, 2.45, -1.75, 60)
    boxes(p, [(.05, .95, .05, e * .3, 0, 0, 0) for e in (-1, 1)] + [(.6, .04, .3, 0, .04, 0, 0)], "white")
    for i in range(3):
        b(p, (.5, .22, .02), (0, .3 + i * .27, -.05 + .02 * i), "paper", bevel=0, rot=(10, 0, 0))
        boxes(p, [(.6, .03, .03, 0, .33 + i * .27, 0, 0)], "coral")
        art(bev.grp("set", p, (0, .3 + i * .27, -.0605 + .02 * i), rot=(10, 0, 0)), (0, 0, 0), FRONT, [rc(0, .06, .4, .04), rc(-.1, -.03, .2, .07)], "petrol_d", .012)
    # sun on the floorboards: painted star
    flat(r, [([(-.8 + x, -.08 + z) for x, z in star(0, 0, .75, .55, 8)], "hazard")], .031)
    flat(r, [([(-.8 + x, -.08 + z) for x, z in dsc(0, 0, .34, 12)], "cream")], .042)
    col(r, "Shelf", (3.55, 2.1, .42), (-1.1, 1.05, 2.18))
    col(r, "Counter", (3.3, 1.2, .72), (-1.0, .6, 1.2))
    col(r, "Trolley", (.65, 1.1, 1.2), (2.45, .55, 1.35))
    col(r, "Table", (.8, .75, .8), (-2.0, .37, -1.78))
    col(r, "Table", (.8, .75, .8), (.65, .37, -1.88))
    col(r, "Stand", (.6, .95, .35), (2.45, .47, -1.75), 60)


@room("Room_DutyFreeShelves", (5.72, 2.16, 4.76), (-3, 1.35, -.95, .8), 2800)
def dutyfree(r):
    """Presents for those who arrive. The till has never shown anything but zero."""
    g = random.Random(6)
    for q_, (x, k) in enumerate(((-2.0, "blossom"), (-.15, "sky"))):
        p = put(r, x, 2.25)
        ys = shelf(p, 1.75, 1.8, .44, 4, k)
        art(p, (0, 0, .2), FRONT, [rc(0, 1.0, 1.6, 1.6)], "white", .012)
        prismz(p, [(-.9, 1.79), (.9, 1.79), (.8, 2.0), (.3, 2.16), (-.3, 2.16), (-.8, 2.0)], -.24, -.18, "white")
        text(p, ("DUTY", "FREE")[q_], (0, 1.96, -.24), FRONT, .12, "poppy" if q_ == 0 else "petrol", .24, .013)
        for j, y in enumerate(ys):
            if q_ == 0 and j in (0, 2):                                                 # boxes with ribbons
                B = [(.24, .2 + .06 * (i % 2), .24, -.64 + i * .32, y, -.02, (i + j) % 3) for i in range(5)]
                boxes(p, B, "coral white mint")
                boxes(p, [(.04, e[1] + .012, .255, e[3], y, -.02, 0) for e in B], "hazard")
            elif q_ == 0:                                                              # bottles
                for i in range(6):
                    rev(p, [(0, .055), (.17, .06), (.23, .022), (.3, .022)], (-.68 + i * .27, y, -.02), ("green", "coral", "glass")[(i + j) % 3], 6)
            elif j == 0:
                for i in range(3):
                    ball(p, (-.55 + i * .55, y + .16, -.02), .16, ("poppy white", "sky_d hazard", "green white")[i], 8, tone=lambda a, e: e % 2)
            elif j == 1:                                                               # tin toys
                for i in range(3):
                    z0 = put(p, -.55 + i * .55, -.04, 90, y)
                    boxes(z0, [(.14, .1, .34, 0, .05, 0, 0), (.13, .09, .16, 0, .15, .03, 1)], ("poppy white", "hazard white", "petrol_l white")[i])
                    for e in (-.1, .1):
                        c(z0, .045, .17, (0, .045, e), "black", 7, "x")
            elif j == 2:                                                               # perfume
                for i in range(6):
                    b(p, (.12, .14, .09), (-.68 + i * .27, y + .07, -.04), ("blossom", "hazard", "coral")[i % 3], bevel=0)
                    ball(p, (-.68 + i * .27, y + .17, -.04), .04, "brass", 5)
            else:
                books(p, -.75, .75, y, 0, 5, .26, .2, "coral sky_d hazard mint_d white", (.07, .12), .08)
    # the till, on the right
    p = put(r, 2.45, 1.25, 90)
    b(p, (1.7, .84, .62), (0, .43, 0), "hazard_d hazard hazard", bevel=0)
    art(p, (0, .44, -.31), FRONT, [dsc(-.6 + i * .4, 0, .13, 10) for i in range(4)], "white", .013)
    b(p, (1.82, .06, .74), (0, .87, 0), "white", bevel=0)
    q = put(p, .3, .04, 0, .9)
    b(q, (.5, .16, .46), (0, .08, 0), "petrol_d petrol petrol", bevel=0)
    b(q, (.46, .3, .2), (0, .29, .1), "petrol_d petrol petrol_l", bevel=0)
    art(q, (0, .35, 0), FRONT, [rc(0, 0, .4, .15)], "white", .012)
    text(q, "0.00", (0, .35, 0), FRONT, .058, "poppy", .26, .024)
    art(q, (0, .16, -.12), UP, [rc(-.15 + (i % 5) * .075, .03 - (i // 5) * .075, .05, .05) for i in range(10)], "white", .012, (0, 0, 1))
    for i in range(3):                                                                # paper bags
        x = -.62 + i * .24
        b(p, (.2, .28, .13), (x, 1.04, .05 * (i % 2)), ("white", "blossom", "white")[i], bevel=0)
        art(p, (x, 1.04, .05 * (i % 2) - .065), FRONT, [heart(0, 0, .055)], "poppy", .012)
        tube(p, [(x - .05, 1.17, .05 * (i % 2)), (x - .04, 1.26, .05 * (i % 2)), (x + .04, 1.26, .05 * (i % 2)), (x + .05, 1.17, .05 * (i % 2))], .01, "coral", 3)
    # umbrellas for the rain that was forecast
    p = put(r, 2.55, -.55)
    rev(p, [(0, .17), (.5, .2), (.49, .16)], (0, 0, 0), "white coral", 9, tone=lambda k, i: i % 2)
    for i, k in enumerate(("poppy", "sky_d", "hazard", "green")):
        a = i * 1.57 + .4
        s(p, (math.cos(a) * .05, .1, math.sin(a) * .05), (math.cos(a) * .15, .82, math.sin(a) * .15), .065, k)
        s(p, (math.cos(a) * .15, .8, math.sin(a) * .15), (math.cos(a) * .17, .96, math.sin(a) * .17), .03, "wood_l")
    # low island in front: a pyramid of chocolate, a globe, postcards
    p = put(r, -1.7, -1.8)
    b(p, (1.9, .46, .85), (0, .25, 0), "mint_d mint mint", bevel=0)
    b(p, (2.0, .06, .95), (0, .5, 0), "white", bevel=0)
    art(p, (0, .25, -.425), FRONT, [rc(-.6 + i * .6, 0, .5, .3) for i in range(3)], "white", .013)
    B, k = [], 0
    for j, n in enumerate((4, 3, 2, 1)):
        for i in range(n):
            B.append((.2, .09, .26, -.5 + (i - (n - 1) / 2) * .215, .525 + j * .0905, .05, (i + j) % 3))
    boxes(p, B, "leather hazard coral")
    rev(p, [(0, .11), (.03, .1), (.05, .02), (.1, .02)], (.35, .53, .08), "brass", 8)
    ball(p, (.35, .78, .08), .17, "sky grass sky", 9, tone=lambda k_, i: 1 if (i * 3 + k_) % 4 == 0 else 0)
    boxes(p, [(.02, .15, .11, .66 + (i % 2) * .15, .525, -.25 + (i // 2) * .16, i % 4) for i in range(8)], "coral sky white hazard")
    # shopping baskets and a rocking horse nobody has paid for, because nothing costs anything
    for i in range(3):
        rev(r, [(.02 + i * .09, .2), (.22 + i * .09, .26), (.21 + i * .09, .22)], (.1, 0, -1.95), "wood_l wood", 8, tone=lambda k_, e: e % 2)
    p = put(r, 1.45, -1.8, 62)
    for e in (-1, 1):
        tube(p, [(e * .17, .2, -.55), (e * .17, .05, -.3), (e * .17, .03, 0), (e * .17, .05, .3), (e * .17, .2, .55)], .028, "poppy", 4)
        for q_ in (-.24, .24):
            s(p, (e * .17, .05, q_ * 1.1), (e * .1, .48, q_), .06, "white")
    b(p, (.26, .26, .66), (0, .56, 0), "canvas white white", bevel=0)
    b(p, (.16, .36, .2), (0, .78, -.34), "canvas white white", bevel=0, rot=(-24, 0, 0))
    b(p, (.15, .15, .3), (0, .92, -.5), "canvas white white", bevel=0, rot=(14, 0, 0))
    b(p, (.06, .4, .12), (0, .86, -.24), "coral", bevel=0, rot=(-24, 0, 0))
    b(p, (.3, .05, .26), (0, .7, .04), "sky_d", bevel=0)
    for e in (-1, 1):
        cone(p, (e * .05, .98, -.4), .03, .09, "white", 4)["held"] = True
    s(p, (0, .62, .32), (0, .36, .46), .07, "coral")
    # arrows on the floor that lead past everything
    P = []
    for i in range(4):
        x = -2.6 + i * 1.0
        P.append(([(x, -.22), (x + .38, -.22), (x + .38, -.36), (x + .68, -.08), (x + .38, .2), (x + .38, .06), (x, .06)], ("blossom", "sky", "hazard", "mint")[i]))
    flat(r, P, .032)
    col(r, "Shelf", (3.65, 2.0, .46), (-1.08, 1.0, 2.25))
    col(r, "Till", (.72, 1.1, 1.75), (2.45, .55, 1.25))
    col(r, "Island", (2.0, .8, .95), (-1.7, .4, -1.8))
    col(r, "Umbrellas", (.4, .8, .4), (2.55, .4, -.55))
    col(r, "Horse", (.4, .9, 1.1), (1.45, .45, -1.8), 62)
