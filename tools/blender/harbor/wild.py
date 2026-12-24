"""Rust Harbor: everything that grows, lies on the beach or has feathers (package P3 of the design, section 6).

The jungle is made of few, big, well shaped leaves. All leaves of one plant go into one Foliage: every leaf is a closed wedge
(ridge on top, flat below), so nothing is ever seen through from behind. Crown = what fades when it hides the player, it has
no collision, trunks do. The camera looks from (-x, -z) down at 50 degrees: tops and the -x and -z sides carry the detail.
"""
import math
import random

import bmesh
import bpy
from mathutils import Vector

import check_coplanar

from harbor.kit import *  # noqa: F401,F403

TAU = 2 * math.pi
GREEN = "leaf_d leaf leaf_l"


# ================================================================ helpers

def polar(rad, a, y=0.0, at=(0, 0, 0)):
    return (at[0] + math.cos(a) * rad, at[1] + y, at[2] + math.sin(a) * rad)


def held(o):
    """For parts that rest on others without cutting into them."""
    o["held"] = True
    return o


def shell(r, verts, faces, key, tones=None, up=None):
    """Open mesh. up: a direction, every face looks that way (True = up), else as wound (clockwise seen from outside)."""
    want = None if up is None else Vector(bev.U(*((0, 1, 0) if up is True else up)))
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*v)) for v in verts]
    for i, f in enumerate(faces):
        fc = bm.faces.new([vs[j] for j in f])
        fc.material_index = tones[i] if tones else 0
        fc.normal_update()
        if want is not None and fc.normal.dot(want) < 0:
            fc.normal_flip()
    return held(bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r))


def limb(r, pts, rads, key, n=5, tone=None, yaw=0.0, flat=1.0):
    """Tapering trunk, bough, root or rope through pts, radius per point (0 = pointed)."""
    P = [Vector(p) for p in pts]
    if isinstance(rads, (int, float)):
        rads = [rads] * len(P)
    verts, rings, faces, tones = [], [], [], []
    d = (P[1] - P[0]).normalized()
    side = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((0, 0, 1))).normalized()
    for k, p in enumerate(P):
        t = (P[min(k + 1, len(P) - 1)] - P[max(k - 1, 0)]).normalized()
        side = (side - t * side.dot(t)).normalized()
        up = side.cross(t)
        if rads[k] <= 0:
            rings.append([len(verts)] * n)
            verts.append(tuple(p))
            continue
        rings.append(list(range(len(verts), len(verts) + n)))
        for i in range(n):
            a = yaw + TAU * (i + .5) / n
            verts.append(tuple(p + (side * math.cos(a) + up * math.sin(a) * flat) * rads[k]))
    for k in range(len(P) - 1):
        for i in range(n):
            j = (i + 1) % n
            faces.append(list(dict.fromkeys((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))))
            tones.append(tone(k, i) if tone else 0)
    for k, e in ((0, 0), (len(P) - 1, len(P) - 2)):
        if rads[k] > 0:
            faces.append(rings[k])
            tones.append(tone(e, 0) if tone else 0)
    return mesh(r, verts, faces, key, tones)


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


def thing(name, size, budget, mid=False, **k):
    """prop() for models of many parts: what shares a plane is moved apart before the check. mid: moves the model over its origin."""
    def deco(fn):
        def run(r):
            fn(r)
            if mid:
                bpy.context.view_layer.update()
                P = [o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
                for o in r.children:
                    o.location.x -= (max(p.x for p in P) + min(p.x for p in P)) / 2
                    o.location.y -= (max(p.y for p in P) + min(p.y for p in P)) / 2
            unstick(r)
        prop(name, size, budget, **k)(run)
        return fn
    return deco


def two(k, i):
    return (i + k) % 2


def blob(r, radii, at, key=GREEN, seed=0, jit=.12, subdiv=2, low=None):
    return held(bev.blob("p", radii, at, ms(key), r, seed=seed, jit=jit, subdiv=subdiv, squash_below=low))


def stone(r, at, size, seed, n=6, key="concrete_d concrete_w concrete", top=.62, tilt=.2, lean=(0, 0)):
    """Boulder: convex, broken sides, slanted top. at = middle of its foot."""
    g = random.Random(seed)
    P, a0 = [], g.uniform(0, 1)
    for lv, (y, w) in enumerate(((-.1, 1.0), (.32, 1.02), (.74, .5 + top * .5), (1.0, top))):
        for i in range(n):
            a = a0 + TAU * (i + g.uniform(-.25, .25)) / n
            q = w * g.uniform(.85, 1.02)
            x, z = math.cos(a) * q, math.sin(a) * q
            h = y + (tilt * (x + z) * .35 if lv > 1 else 0) + (g.uniform(-.06, .06) if lv in (1, 2) else 0)
            P.append((at[0] + x * size[0] / 2 + lean[0] * h, at[1] + h * size[1], at[2] + z * size[2] / 2 + lean[1] * h))
    bm = bmesh.new()
    for q in P:
        bm.verts.new(bev.U(*q))
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(13), verts=bm.verts, edges=bm.edges)
    bm.normal_update()
    return bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r, tone=lambda f: 0 if f.normal.y < .02 else (2 if f.normal.y > .4 else 1))


# shapes of a leaf: (way along the leaf, half width as share of W)
DIAMOND = ((0, .12), (.45, 1), (1, 0))
OVAL = ((0, .2), (.32, 1), (.7, .8), (1, 0))
HEART = ((0, .55), (.22, 1), (.6, .72), (1, 0))
KITE = ((0, .5), (.36, 1), (1, 0))
BLADE = ((0, 0), (.42, 1), (1, 0))      # the cheapest one, 6 triangles
PADDLE = ((0, .1), (.22, .8), (.55, 1), (.86, .72), (1, 0))
LANCE = ((0, .35), (.3, 1), (.65, .7), (1, 0))


class Foliage:
    """Collects leaves and petals, emit() makes one part of them. Angles in radians, a = heading (0 = +x, quarter turn = +z)."""

    def __init__(self, seed=0):
        self.g, self.F = random.Random(seed), []

    def face(self, pts, want, tone):
        self.F.append(([Vector(p) for p in pts], Vector(want), tone))

    def spine(self, base, a, e0, e1, L, ts, swing=0.0):
        """Points along a bending rib, with the normal that looks up from the leaf."""
        P, p, last, N = [], Vector(base), 0.0, 6
        out = []
        for t in ts:
            for k in range(N):
                q = last + (t - last) * (k + .5) / N
                e, h = e0 + (e1 - e0) * q, a + swing * q
                p = p + Vector((math.cos(h) * math.cos(e), math.sin(e), math.sin(h) * math.cos(e))) * (L * (t - last) / N)
            last = t
            e, h = e0 + (e1 - e0) * t, a + swing * t
            out.append((p.copy(), Vector((-math.cos(h) * math.sin(e), math.cos(e), -math.sin(h) * math.sin(e))), Vector((-math.sin(h), 0, math.cos(h)))))
        return out

    def leaf(self, base, a, e0, e1, L, W, shape=OVAL, tones=(1, 2, 0), ridge=.2, swing=0.0, roll=0.0):
        """W = half width. tones: left half, right half, underside."""
        S = self.spine(base, a, e0, e1, L, [q[0] for q in shape], swing)
        R = []
        for (p, n, s_), (_, w) in zip(S, shape):
            s2 = s_ * math.cos(roll) + n * math.sin(roll)
            n2 = n * math.cos(roll) - s_ * math.sin(roll)
            R.append((p - s2 * W * w, p + n2 * ridge * W * (w ** .5 if w else 0), p + s2 * W * w, n2))
        for A, B in zip(R, R[1:]):
            n = A[3] + B[3]
            end, start = (B[0] - B[2]).length < 1e-6, (A[0] - A[2]).length < 1e-6
            for q, t in ((0, tones[0]), (2, tones[1])):
                self.face([A[1], A[q], B[q]] if end else [A[1], B[q], B[1]] if start else [A[1], A[q], B[q], B[1]], n, t)
            self.face([A[0], A[2], B[2]] if end else [A[0], B[2], B[0]] if start else [A[0], A[2], B[2], B[0]], -n, tones[2])
        return S[-1][0]

    def frond(self, base, a, e0, e1, L, W, n=6, tones=(1, 2, 0), hang=.35, swing=0.0, fat=.12, lead=1.15, wide=None):
        """Feather: n leaflets on each side of a rib. hang: how far their tips droop, wide(t) = share of W along the rib."""
        wide = wide or (lambda t: math.sin(math.pi * min(1, .16 + t * .8)) ** .7)
        S = self.spine(base, a, e0, e1, L, [k / n for k in range(n + 1)] + [1 + 1 / n], swing)
        for k in range(n):
            (p0, n0, s0), (p1, n1, s1), (p2, _, _) = S[k], S[k + 1], S[k + 2]
            w = W * wide((k + .7) / n)
            th = n0 * fat * W
            for sg, t in ((-1, tones[0]), (1, tones[1])):
                tip = p1 + (p2 - p1) * (lead - .5) + s1 * sg * w - n1 * hang * w
                self.face([p0, p1, tip], n0 + s0 * sg * .3, t)
                self.face([p0 - th, p1 - th, tip], -n0, tones[2])
        p0, p1 = S[n - 1][0].lerp(S[n][0], .4), S[n + 1][0]
        s_, n_ = S[n][2], S[n][1]
        w = W * .16
        self.face([p0 - s_ * w, p0 + s_ * w, p1], n_, tones[1])
        self.face([p0 - s_ * w - n_ * .02, p0 + s_ * w - n_ * .02, p1], -n_, tones[2])
        return S[n + 1][0]

    def rosette(self, at, n, L, W, e0, e1, shape=OVAL, yaw=0.0, r0=0.0, var=.12, light=.4, tones=None, sx=1.0, sz=1.0):
        """Ring of leaves around a point, some of them lighter."""
        g = self.g
        for i in range(n):
            a = yaw + TAU * (i + g.uniform(-.18, .18)) / n
            k = g.uniform(1 - var, 1 + var)
            t = tones or ((1, 2, 0) if g.random() < light else ((1, 1, 0) if g.random() < .6 else (0, 1, 0)))
            b_ = (at[0] + math.cos(a) * r0 * sx, at[1], at[2] + math.sin(a) * r0 * sz)
            self.leaf(b_, a, e0 + g.uniform(-.1, .1), e1 + g.uniform(-.12, .12), L * k, W * k, shape, t)

    def emit(self, r, key=GREEN):
        bm = bmesh.new()
        for pts, want, tone in self.F:
            fc = bm.faces.new([bm.verts.new(bev.U(*p)) for p in pts])
            fc.material_index = tone
            fc.normal_update()
            if fc.normal.dot(Vector(bev.U(*want))) < 0:
                fc.normal_flip()
        return held(bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r))


def pad(r, f, at, R, h, n, seed, yaw=0.0, top=True, core=GREEN):
    """One cushion of a crown: a dark core and big leaves that lie over it like tiles. R, h = radius and half height."""
    blob(r, (R * .72, h * .8, R * .72), at, "leaf_d leaf_d leaf", seed, .1)
    f.rosette((at[0], at[1] + h * .1, at[2]), n, R * .74, R * .3, -.05, -1.15, HEART, yaw, R * .42, light=.3)
    f.rosette((at[0], at[1] + h * .62, at[2]), max(5, n - 3), R * .68, R * .27, .3, -.75, KITE, yaw + .35, R * .12, light=.6)
    if top:
        f.rosette((at[0], at[1] + h * .8, at[2]), 4, R * .4, R * .17, .95, .1, DIAMOND, yaw, 0, light=1)


def vine(r, f, p0, p1, sag, rad=.035, leaves=3, key="vine", size=.2, n=5):
    """Hanging liana from p0 to p1 with a few leaves."""
    a, b_ = Vector(p0), Vector(p1)
    P = [a.lerp(b_, k / n) - Vector((0, sag * 4 * (k / n) * (1 - k / n), 0)) for k in range(n + 1)]
    o = held(limb(r, [tuple(p) for p in P], rad, key, 3))
    for i in range(leaves):
        q = P[1 + i % (n - 1)].lerp(P[2 + i % (n - 1)], .5)
        f.leaf(q, f.g.uniform(0, TAU), .1, -1.1, size, size * .4, DIAMOND, (1, 2, 0))
    return o


def bromelia(f, at, L, n=6, tones=(2, 2, 0), yaw=0.0):
    f.rosette(at, n, L, L * .16, 1.0, -.2, DIAMOND, yaw, 0, tones=tones)


# ================================================================ jungle giants

def buttress(r, n, rad, h, reach, seed, key="trunk trunk_d", yaw=0.0):
    """Board roots around the foot of a trunk."""
    g = random.Random(seed)
    for i in range(n):
        a = yaw + TAU * (i + g.uniform(-.2, .2)) / n
        R, H = reach * g.uniform(.8, 1.05), h * g.uniform(.75, 1.1)
        limb(r, [polar(rad * .55, a, H), polar(rad * 1.15, a + .04, H * .42), polar(R * .68, a + .1, H * .12), polar(R, a + .22, -.06)],
             [rad * .3, rad * .42, rad * .34, rad * .14], key, 4, tone=two)


@prop("Wild_Tree_A", (8.9, 13.9, 8.92), 1900, centre=False)
def tree_a(r):
    """The giant: board roots as high as a man, bare trunk, a crown in storeys like green clouds."""
    limb(r, [(0, -.05, 0), (.05, 1.6, .03), (-.1, 5, .1), (.15, 8.6, .05), (.1, 11.6, .1)], [.95, .62, .5, .42, .25], "trunk trunk_d", 7, tone=two)
    buttress(r, 6, .7, 2.5, 1.95, 3)
    cr = group(r, "Crown")
    f = Foliage(4)
    for a, y0, L, y1 in ((3.7, 7.0, 2.7, 8.6), (5.6, 7.7, 2.6, 9.4), (1.3, 7.4, 2.6, 9.0), (2.6, 8.6, 2.1, 10.4)):
        limb(cr, [polar(.1, a, y0), polar(L * .6, a, y0 + .7), polar(L, a, y1)], [.24, .17, .1], "trunk_d trunk", 4, tone=two)
    pad(cr, f, polar(2.7, 3.7, 9.0), 2.45, 1.05, 9, 1)
    pad(cr, f, polar(2.55, 5.6, 9.9), 2.3, 1.0, 8, 2, .3)
    pad(cr, f, polar(2.6, 1.3, 9.5), 2.4, 1.0, 8, 3, .5)
    pad(cr, f, (.0, 12.2, .1), 2.7, 1.45, 9, 5, .1)
    for a, R, y0, y1 in ((3.5, 3.6, 8.3, 3.9), (4.0, 2.7, 8.2, 4.8), (5.3, 3.2, 9.2, 5.4)):
        held(limb(cr, [polar(R, a, y0), polar(R + .15, a, (y0 + y1) / 2), polar(R - .05, a + .04, y1)], .045, "vine", 3))
        for k in range(3):
            f.leaf(polar(R + .1, a, y1 + .2 + k * 1.1), a + k * 2, .1, -1.2, .55, .2, DIAMOND, (1, 2, 0))
    f.emit(cr)
    for a, y in ((3.9, 3.2), (4.7, 4.3), (2.9, 4.0)):        # guests on the bark
        q = Foliage(int(y * 10))
        bromelia(q, polar(.62, a, y), .85, 7)
        q.emit(r)
    col(r, "Trunk", (1.5, 4, 1.5), (0, 2, 0))
    col(r, "Roots_A", (3.0, 1.0, .7), (0, .5, 0), 25)
    col(r, "Roots_B", (3.0, 1.0, .7), (0, .5, 0), 115)
    NOTES["Wild_Tree_A"] = "Crown from 7.5 m up, hanging lianas down to 3.9 m. Crown has no collision."


@prop("Wild_Tree_B", (7.09, 10.84, 7.23), 1800, centre=False)
def tree_b(r):
    """Strangler fig: a cage of grown together stems, a round heavy crown, roots that hang into the air."""
    g = random.Random(2)
    limb(r, [(0, -.05, 0), (0, 2.4, 0), (.1, 6.2, 0)], [.62, .42, .4], "trunk_d", 6)
    for i in range(7):
        a = TAU * i / 7
        a1, a2, a3 = a + .5, a + 1.05, a + 1.5
        limb(r, [polar(1.25 * g.uniform(.8, 1.1), a - .1, -.06), polar(.72, a + .15, .8), polar(.5, a1, 2.5), polar(.44, a2, 4.4), polar(.3, a3, 6.4)],
             [.16, .24, .2, .17, .12], "trunk trunk_d", 4, tone=two)
    cr = group(r, "Crown")
    f = Foliage(7)
    for a, L, y in ((3.9, 2.0, 6.6), (5.9, 1.9, 7.2), (1.6, 1.9, 6.9)):
        limb(cr, [polar(.1, a, 5.4), polar(L * .6, a, 6.0), polar(L, a, y)], [.26, .18, .1], "trunk_d trunk", 4, tone=two)
    pad(cr, f, polar(1.75, 3.9, 6.9), 2.3, 1.25, 8, 11)
    pad(cr, f, polar(1.75, 5.9, 7.5), 2.15, 1.2, 8, 12, .3)
    pad(cr, f, polar(1.8, 1.7, 7.2), 2.25, 1.2, 8, 13, .6)
    pad(cr, f, (0, 9.2, 0), 2.35, 1.45, 8, 14, .2)
    for a, R, y1 in ((3.4, 2.4, 3.1), (4.4, 2.2, 2.8), (3.95, 3.0, 3.6), (5.3, 2.4, 3.4)):
        held(limb(cr, [polar(R, a, 6.4), polar(R + .1, a, 4.8), polar(R, a, y1)], [.05, .05, .02], "trunk", 3))
    f.emit(cr, "leaf_d leaf moss")
    for i, (a, y) in enumerate(((3.3, 1.7), (3.6, 1.95), (3.45, 2.3), (4.4, 2.6), (4.65, 2.3), (4.9, 1.6), (4.0, 3.2), (3.8, 3.5))):          # figs grow on the bark
        bev.blob("p", (.13, .15, .13), polar(.72, a, y), ms("hibiscus hibiscus coral"), r, seed=i, subdiv=1, jit=0)["held"] = True
    col(r, "Trunk", (1.5, 4, 1.5), (0, 2, 0))


@prop("Wild_Tree_C", (8.07, 9.16, 6.66), 1650, centre=False)
def tree_c(r):
    """It wanted to get to the light and went sideways: a leaning trunk full of orchids, two plates of leaves."""
    P = [(.5, -.05, .3), (.45, 1.1, .25), (.05, 2.7, .05), (-.8, 4.4, -.35), (-1.3, 6.2, -.6)]
    limb(r, P, [.62, .42, .36, .3, .2], "trunk trunk_d", 6, tone=two)
    limb(r, [(.05, 2.6, .05), (.95, 4.2, .55), (1.5, 5.6, .9)], [.26, .2, .13], "trunk trunk_d", 5, tone=two)
    for a, R in ((.4, 1.6), (1.7, 1.5), (2.9, 1.2), (4.2, 1.1), (5.4, 1.5)):
        limb(r, [polar(.1, a, .75, (.48, 0, .28)), polar(R * .6, a, .22, (.48, 0, .28)), polar(R, a + .2, -.06, (.48, 0, .28))], [.26, .18, .07], "trunk_d trunk", 4, tone=two)
    cr = group(r, "Crown")
    f = Foliage(3)
    pad(cr, f, (-1.5, 6.9, -.7), 2.7, 1.05, 10, 21)
    pad(cr, f, (1.6, 6.2, .9), 2.3, .95, 9, 22, .4)
    pad(cr, f, (-.2, 8.1, .3), 1.8, .8, 7, 23, .1)
    f.emit(cr, "vine moss leaf_l")
    q = Foliage(5)
    for (x, y, z), L in (((-.1, 2.75, -.42), .8), ((-.75, 3.9, -.72), .7), ((.75, 3.95, .0), .65)):
        bromelia(q, (x, y, z), L)
    q.emit(r)
    o = Foliage(6)
    for x, y, z in ((-.5, 3.1, -.38), (-.3, 3.4, -.62), (-1.05, 4.5, -.7), (.5, 3.5, -.02), (.3, 1.7, -.32), (-.05, 1.9, -.2), (.2, 1.4, -.35)):
        o.rosette((x, y, z), 5, .34, .14, .6, -.2, DIAMOND, y, 0, tones=(0, 1, 0))
    o.emit(r, "violet orchid")
    col(r, "Trunk", (1.1, 3, 1.0), (.4, 1.5, .2))
    NOTES["Wild_Tree_C"] = "Leans to -x -z. Crown from 5.3 m up."


@prop("Wild_Tree_D", (5.47, 11.89, 5.35), 1500, centre=False)
def tree_d(r):
    """Umbrella tree: slim ringed stem on stilt roots, storeys of giant leaves like open hands."""
    pts = [(0, 1.0, 0), (.06, 3, .05), (-.05, 5.5, .1), (.1, 8, 0), (0, 10.9, 0)]
    limb(r, pts, [.34, .27, .24, .2, .12], "concrete_w trunk", 6, tone=lambda k, i: two(k, i))
    for i in range(7):
        a = TAU * i / 7 + .2
        limb(r, [polar(.12, a, 1.55), polar(.62, a, .85), polar(.95 + .12 * (i % 2), a, -.06)], [.13, .11, .08], "trunk trunk_d", 4, tone=two)
    cr = group(r, "Crown")
    f = Foliage(9)
    for y, n, R, yaw in ((7.0, 4, 1.7, .6), (8.7, 5, 1.6, .1), (10.2, 4, 1.15, .7), (11.0, 3, .5, .2)):
        for i in range(n):
            a = yaw + TAU * i / n + 3.4
            e = polar(R, a, y + .85)
            limb(cr, [polar(.05, a, y), polar(R * .55, a, y + .62), e], [.08, .06, .04], "vine", 3)
            k = f.g.uniform(.9, 1.1) * (1.0 if y < 10.5 else .8)
            for j in range(7):      # a hand of leaves
                h = a + (j - 3) * .82
                f.leaf(e, h, .12, -1.0, 1.5 * k * (1 - .06 * abs(j - 3)), .36 * k, KITE, ((1, 2, 0), (1, 1, 0), (0, 1, 0))[(i + j) % 3])
    f.emit(cr)
    col(r, "Trunk", (1.5, 3, 1.5), (0, 1.5, 0))


# ================================================================ palms and bananas

def palm(r, pts, rad, n, L, W, seed, nuts=4, seg=7, dead=2):
    """Ringed trunk, feather leaves, coconuts. Returns the Crown."""
    P = [Vector(p) for p in pts]
    Q, W_ = [], []
    m_ = len(P) - 1
    N = 8
    for k in range(N + 1):
        t = k / N * m_
        i = min(int(t), m_ - 1)
        Q.append(tuple(P[i].lerp(P[i + 1], t - i)))
        W_.append(rad * (1.55 if k == 0 else 1 - .45 * k / N) * (1.1 if k % 2 else .92))
    limb(r, Q, W_, "trunk trunk_d", 6, tone=lambda k, i: k % 2)
    cr = group(r, "Crown")
    f = Foliage(seed)
    g = f.g
    T = P[-1]
    for i in range(n):
        a = TAU * (i + g.uniform(-.2, .2)) / n
        up = (.75, .35, .05)[i % 3]
        f.frond(tuple(T - Vector((0, .1, 0))), a, up, up - 1.75 + .25 * (i % 3 == 0), L * g.uniform(.9, 1.06), W, seg,
                ((1, 2, 0), (1, 1, 0), (2, 2, 0))[i % 3], swing=g.uniform(-.25, .25))
    f.emit(cr)
    d = Foliage(seed + 1)
    for i in range(dead):       # old leaves hang down the trunk
        d.frond(tuple(T - Vector((0, .2, 0))), 3.4 + i * 2.1, -.7, -1.5, L * .6, W * .55, 5, (0, 1, 0))
    if dead:
        d.emit(cr, "trunk straw")
    for i in range(nuts):
        blob(cr, (.17, .19, .17), polar(.27, i * TAU / max(1, nuts) + 3.2, -.22 - .08 * (i % 2), tuple(T)), "coconut coconut trunk", i, .04, 1)
    return cr


@prop("Wild_Palm_A", (6.04, 7.08, 6.02), 600, centre=False)
def palm_a(r):
    """The picture postcard: a long bow towards the light."""
    palm(r, [(0, -.05, 0), (-.25, 1.7, -.1), (-.35, 3.7, -.2), (.0, 5.4, -.15), (.55, 6.6, .1)], .2, 11, 3.1, .75, 3)
    col(r, "Trunk", (.5, 3, .5), (-.15, 1.5, -.05))


@prop("Wild_Palm_B", (6.05, 8.73, 5.59), 650, centre=False)
def palm_b(r):
    """High and straight, seen from everywhere."""
    palm(r, [(0, -.05, 0), (.08, 2.8, .05), (-.05, 5.6, .05), (.1, 8.3, 0)], .22, 12, 2.9, .7, 8, 5)
    col(r, "Trunk", (.5, 3, .5), (0, 1.5, 0))


@prop("Wild_Palm_C", (6.71, 4.35, 5.39), 750, centre=False)
def palm_c(r):
    """Two from one nut, one of them lies almost flat, you can sit on it."""
    palm(r, [(.1, -.05, .1), (.35, 1.4, .25), (.8, 2.9, .4), (.95, 4.0, .4)], .17, 9, 2.4, .62, 5, 3, 6, 1)
    P = [(0, -.05, -.05), (-.55, .62, -.4), (-1.3, 1.1, -.85), (-1.75, 2.2, -1.1)]
    limb(r, P, [.24, .18, .16, .12], "trunk_d trunk", 6, tone=lambda k, i: k % 2)
    cr = group(r, "Crown_B")
    f = Foliage(12)
    for i in range(8):
        a, up = TAU * i / 8, (.7, .3)[i % 2]
        f.frond((-1.75, 2.12, -1.1), a, up, up - 1.6, 1.75 * f.g.uniform(.9, 1.05), .5, 6, ((1, 2, 0), (1, 1, 0))[i % 2])
    f.emit(cr)
    col(r, "Trunk_A", (.45, 2.4, .45), (.3, 1.2, .22))
    col(r, "Trunk_B", (1.6, 1.2, .4), (-.75, .6, -.5), 32)


def banana_plant(r, f, at, h, L, W, n, yaw, seed):
    """Stem of leaf sheaths, paddles that the wind has torn."""
    g = random.Random(seed)
    x, _, z = at
    limb(r, [(x, -.05, z), (x + .03, h * .5, z), (x, h, z + .03)], [.19, .14, .1], "vine leaf_l", 6, tone=lambda k, i: 1 if i % 3 == 0 else 0)
    for i in range(n):
        a = yaw + TAU * (i + g.uniform(-.15, .15)) / n
        up = (1.15, .7)[i % 2]
        l_, w = L * g.uniform(.88, 1.08), W * g.uniform(.9, 1.1)
        t = ((1, 2, 0), (2, 2, 1), (1, 1, 0))[i % 3]
        f.leaf((x, h - .08, z), a, up, up - 1.75, l_, w, PADDLE, t, ridge=.24, swing=g.uniform(-.2, .2))
    f.leaf((x, h - .1, z), yaw + 1, 1.5, 1.15, L * .75, W * .35, LANCE, (2, 2, 1))       # the new one, still half rolled


def bunch(r, at, n=3, key="banana banana_d leaf_l", flower=True, size=1.0, green=False):
    """Hanging bunch: tiers of fingers that point up, the red flower below. at = where the stalk leaves the plant."""
    x, y, z = at
    k = size
    held(limb(r, [(x, y, z), (x, y - .15 * k, z), (x, y - (.3 + .2 * n) * k, z)], .03 * k, "vine", 4))
    held(c(r, .1 * k, .2 * n * k, (x, y - (.2 + .1 * n) * k, z), key, 6, r2=.13 * k, tone=lambda f: 2 if green else 1))
    for j in range(n):
        R = (.2 + .028 * (n - j)) * k
        y0 = y - (.27 + .2 * j) * k
        for i in range(6):
            a = TAU * (i + .5 * (j % 2)) / 6 + .11 * j
            held(limb(r, [(x + math.cos(a) * R * .35, y0 - .1 * k, z + math.sin(a) * R * .35), (x + math.cos(a) * R, y0 - .02 * k, z + math.sin(a) * R),
                          (x + math.cos(a + .1) * R * 1.2, y0 + .17 * k, z + math.sin(a + .1) * R * 1.2)], [.05 * k, .085 * k, .02 * k], key, 4,
                      tone=lambda q, w: 2 if green else (1 if q == 0 and w % 2 else 0), yaw=.13 * i + .3 * j))
    if flower:
        y1 = y - (.36 + .2 * n) * k
        held(rev(r, [(-.3 * k, 0), (-.17 * k, .1 * k), (0, .07 * k), (.08 * k, 0)], (x, y1, z), "pink_d hibiscus", 5, tone=lambda q, w: w % 2))


@thing("Wild_Banana_A", (3.65, 3.67, 3.49), 700, centre=False)
def banana_a(r):
    f = Foliage(5)
    banana_plant(r, f, (0, 0, 0), 2.1, 2.3, .42, 8, .3, 4)
    f.emit(r)
    held(limb(r, [(0, 2.0, 0), (-.28, 2.25, -.3), (-.5, 1.95, -.54)], [.06, .05, .04], "vine", 4))
    bunch(r, (-.5, 2.0, -.54), 3, size=1.3)
    col(r, "Trunk", (.4, 2.2, .4), (0, 1.1, 0))


@thing("Wild_Banana_B", (4.54, 3.99, 4.21), 1000, centre=False)
def banana_b(r):
    """A family: mother with a green bunch, two daughters."""
    f = Foliage(9)
    banana_plant(r, f, (.35, 0, .4), 2.5, 2.2, .42, 7, .9, 6)
    banana_plant(r, f, (-.75, 0, .1), 1.45, 1.7, .34, 6, .2, 7)
    banana_plant(r, f, (.25, 0, -.8), 1.0, 1.4, .3, 6, .6, 8)
    f.emit(r)
    held(limb(r, [(.35, 2.4, .4), (.0, 2.65, .1), (-.18, 2.35, -.1)], [.06, .05, .04], "vine", 4))
    bunch(r, (-.18, 2.4, -.1), 3, size=1.2, green=True)
    col(r, "Trunk", (1.5, 2.2, 1.5), (-.05, 1.1, -.1))


# ================================================================ ferns, undergrowth, flowers

def fern(f, at, n, L, W, yaw=0.0, seg=5, up=1.0, tones=None):
    for i in range(n):
        a = yaw + TAU * (i + f.g.uniform(-.2, .2)) / n
        k = f.g.uniform(.85, 1.1)
        f.frond(at, a, up + .15 * (i % 2), up - 1.7, L * k, W * k, seg, tones or ((1, 2, 0), (1, 1, 0), (2, 2, 0))[i % 3], swing=f.g.uniform(-.3, .3))


@prop("Wild_Fern_A", (2.66, 0.75, 2.69), 300, centre=False)
def fern_a(r):
    f = Foliage(1)
    fern(f, (0, .03, 0), 8, 1.5, .34, .2, 6, 1.25)
    fern(f, (0, .1, 0), 3, 1.0, .22, .5, 4, 1.6, (2, 2, 1))
    f.emit(r)


@prop("Wild_Fern_B", (3.34, 2.45, 3.09), 400, centre=False)
def fern_b(r):
    """Tree fern: a shaggy stem as high as a man and a green umbrella."""
    limb(r, [(0, -.05, 0), (.05, .7, 0), (-.03, 1.7, .03)], [.24, .15, .17], "trunk_d trunk", 6, tone=two)
    f = Foliage(2)
    fern(f, (-.03, 1.65, .03), 9, 1.75, .42, 0, 6, .7)
    for i in range(3):          # young ones, still rolled up
        a = i * 2.1 + 3.5
        P = [polar(.05, a, 1.6), polar(.12, a, 2.2), polar(.27, a, 2.4), polar(.36, a, 2.26), polar(.27, a, 2.17)]
        held(limb(r, P, [.045, .04, .05, .05, .03], "leaf_l", 4))
    f.emit(r)
    col(r, "Trunk", (.4, 1.7, .4), (0, .85, 0))


@prop("Wild_Fern_C", (2.59, 1.14, 2.82), 300, centre=False)
def fern_c(r):
    """Bird's nest: broad shining tongues around a brown heart."""
    f = Foliage(3)
    f.rosette((0, .06, 0), 7, 1.35, .24, .75, -.35, PADDLE, 0, .06, light=.4)
    f.rosette((0, .1, 0), 5, 1.15, .2, 1.3, .55, PADDLE, .4, .03, light=.9)
    f.emit(r)
    held(c(r, .16, .2, (0, .1, 0), "trunk_d", 6, r2=.1))


def monstera(f, at, a, h, L, W, tone=(1, 2, 0), lean=.35):
    """Stalk and one broad cut leaf."""
    x, y, z = at
    p = (x + math.cos(a) * lean, y + h, z + math.sin(a) * lean)
    n = Vector((-math.sin(a), 0, math.cos(a))) * .03
    q = Vector((x, y, z))
    for s_ in (1, -1):
        f.face([q - n, q + n, Vector(p) + n, Vector(p) - n], Vector((math.cos(a), .2, math.sin(a))) * s_, 0)
    f.frond(p, a, .15, -.85, L, W, 3, tone, hang=.12, fat=.1, lead=.95, wide=lambda t: (1, .92, .6)[min(2, int(t * 3))])


def taro(f, at, a, h, L, W, tone=(1, 2, 0), lean=.3, shape=HEART):
    x, y, z = at
    p = (x + math.cos(a) * lean, y + h, z + math.sin(a) * lean)
    n = Vector((-math.sin(a), 0, math.cos(a))) * .03
    q = Vector((x, y, z))
    for s_ in (1, -1):
        f.face([q - n, q + n, Vector(p) + n, Vector(p) - n], Vector((math.cos(a), .2, math.sin(a))) * s_, 0)
    f.leaf(p, a, .05, -.95, L, W, shape, tone, ridge=.18)


def spots(seed, n, half, gap):
    """Even but not regular places in a square field."""
    g, out = random.Random(seed), []
    for _ in range(4000):
        p = (g.uniform(-half, half), g.uniform(-half, half))
        if all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 > gap * gap for q in out):
            out.append(p)
            if len(out) == n:
                break
    return out


FIELD = "Field 4 x 4 m, at most knee to hip high, no collision: people wade through."


@thing("Wild_Undergrowth_A", (4.24, 0.91, 4.18), 500, mid=True)
def undergrowth_a(r):
    """Taro and monstera, the big plates."""
    f = Foliage(11)
    for i, (x, z) in enumerate(spots(3, 10, 1.12, .75)):
        for k in range(3):
            a = k * TAU / 3 + i * 1.3
            h = f.g.uniform(.45, .95)
            if i % 4 == 0:
                monstera(f, (x, 0, z), a, h, 1.0, .55, ((1, 2, 0), (1, 1, 0))[k % 2], .2)
            else:
                taro(f, (x, 0, z), a, h * .85, .95, .42, ((1, 2, 0), (2, 2, 1), (0, 1, 0))[k % 3], .15, KITE)
    f.emit(r)
    NOTES["Wild_Undergrowth_A"] = FIELD


@prop("Wild_Undergrowth_B", (4.31, 0.62, 3.69), 500)
def undergrowth_b(r):
    """Ferns, fresh and light."""
    f = Foliage(12)
    for i, (x, z) in enumerate(spots(8, 6, .88, .85)):
        fern(f, (x, .02, z), 5, 1.25, .42, i, 3, 1.25)
    for x, z in spots(21, 3, 1.5, 1.4):
        f.rosette((x, .02, z), 4, .8, .16, 1.3, .2, BLADE, x)
    f.emit(r, "vine leaf leaf_l")
    NOTES["Wild_Undergrowth_B"] = FIELD


@thing("Wild_Undergrowth_C", (3.95, 0.96, 3.85), 500, mid=True)
def undergrowth_c(r):
    """Bromeliads and ginger: the colourful one."""
    f, q = Foliage(13), Foliage(14)
    for i, (x, z) in enumerate(spots(5, 7, 1.05, .95)):
        if i % 2:
            f.rosette((x, .02, z), 7, 1.05, .2, 1.1, -.45, BLADE, i, .04, light=.5)
            q.rosette((x, .18, z), 4, .42, .13, 1.1, .3, BLADE, i + .3, 0, tones=(0, 1, 0))
        else:
            for k in range(5):
                f.leaf((x, .0, z), i + k * TAU / 5, 1.35 - .3 * (k % 2), -.35, 1.35, .24, BLADE, ((1, 2, 0), (1, 1, 0))[k % 2])
            for k in range(2):     # torch of petals
                q.rosette((x, .62 + .16 * k, z), 3, .34 - .08 * k, .13, .95, .5, BLADE, k * 1.05, 0, tones=(0, 1, 0))
            for d in ((0, 0, 1), (0, 0, -1)):
                f.face([(x - .03, 0, z), (x + .03, 0, z), (x + .02, .8, z), (x - .02, .8, z)], d, 0)
    f.emit(r)
    q.emit(r, "pink_d hibiscus")
    NOTES["Wild_Undergrowth_C"] = FIELD


@prop("Wild_Undergrowth_D", (4.03, 0.68, 4.14), 500)
def undergrowth_d(r):
    """Low, dark, dense: the green that swallows the quay."""
    f = Foliage(15)
    for i, (x, z) in enumerate(spots(9, 12, 1.35, .8)):
        f.rosette((x, 0, z), 5, .95, .33, 1.0 + .2 * (i % 3), -.75, BLADE, i * .7, .02, light=.25)
    f.emit(r, "leaf_d vine leaf")
    q = Foliage(16)
    for i, (x, z) in enumerate(spots(30, 6, 1.4, .9)):
        q.rosette((x, .6, z), 3, .24, .12, .4, .1, BLADE, i, 0, tones=(1, 1, 0))
        q.face([(x - .02, .05, z), (x + .02, .05, z), (x + .02, .6, z), (x - .02, .6, z)], (0, 0, -1), 0)
        q.face([(x - .02, .05, z), (x + .02, .05, z), (x + .02, .6, z), (x - .02, .6, z)], (0, 0, 1), 0)
    q.emit(r, "moss white")
    NOTES["Wild_Undergrowth_D"] = FIELD


def stem(r, pts, rad, key="vine leaf", n=5):
    limb(r, pts, [rad * 1.4] + [rad] * (len(pts) - 1), key, n, tone=lambda k, i: i % 2)


@prop("Wild_Flower_A", (1.77, 2.49, 2), 250, centre=False)
def flower_a(r):
    """Giant hibiscus, looks at the player."""
    stem(r, [(.1, -.05, .1), (.18, .8, .15), (.0, 1.55, .0)], .06)
    f = Foliage(1)
    for k in range(5):
        taro(f, (.1, 0, .1), k * TAU / 5 + .4, .35 + .2 * (k % 2), .85, .3, ((1, 2, 0), (1, 1, 0))[k % 2], .12)
    f.emit(r)
    p = Foliage(2)
    top = Vector((0, 1.6, 0))
    ax = Vector((-.55, .75, -.5)).normalized()     # leans to the camera
    u = ax.cross(Vector((0, 1, 0))).normalized()
    v = u.cross(ax)
    for k in range(5):
        a = TAU * k / 5
        d, sd = u * math.cos(a) + v * math.sin(a), -u * math.sin(a) + v * math.cos(a)
        q0, q1, q2, q3 = top + d * .06, top + d * .48 + ax * .3, top + d * .86 + ax * .22, top + d * 1.0 + ax * .02
        w1, w2 = sd * .4, sd * .6
        for sg, t in ((-1, 1), (1, 2)):
            h1, h2 = ax * (.07 * sg - .04), ax * (.1 * sg - .06)       # every petal lies over the next one
            p.face([q0, q1 + w1 * sg + h1, q1], ax, 0)
            p.face([q1, q1 + w1 * sg + h1, q2 + w2 * sg + h2, q2], ax + d * .3, t)
            p.face([q2, q2 + w2 * sg + h2, q3], ax + d * .3, t)
        for tri in ([q0 - ax * .05, q1 - w1 - ax * .14, q1 + w1], [q1 - w1 - ax * .14, q1 + w1, q2 + w2 + ax * .01, q2 - w2 - ax * .19], [q2 - w2 - ax * .19, q2 + w2 + ax * .01, q3 - ax * .03]):
            p.face(tri, -ax, 0)
    p.emit(r, "poppy_d hibiscus coral")
    held(limb(r, [tuple(top - ax * .05), tuple(top + ax * .5), tuple(top + ax * .72)], [.07, .05, .1], "banana banana_d", 5, tone=lambda k, i: 1 if k == 0 else 0))
    col(r, "Stem", (.3, 1.6, .3), (.05, .8, .05))


@prop("Wild_Flower_B", (2.46, 0.51, 2.7), 450, centre=False)
def flower_b(r):
    """Corpse lily: five fat spotted lobes on the ground and a bowl one should not look into."""
    f = Foliage(3)
    for k in range(5):
        a = TAU * k / 5 + .3
        S = f.spine((math.cos(a) * .38, .34, math.sin(a) * .38), a, .55, -.95, .95, (0, .4, .8, 1))
        W = (.34, .52, .36, .1)
        for (A, na, sa), wa, (B, nb, sb), wb, t in zip(S, W, S[1:], W[1:], (1, 2, 1)):
            for sg in (-1, 1):
                f.face([A + na * .08, A + sa * wa * sg, B + sb * wb * sg, B + nb * .08], na, t if sg > 0 else 1)
            f.face([A - sa * wa - na * .1, A + sa * wa - na * .1, B + sb * wb - nb * .1, B - sb * wb - nb * .1], -na, 0)
            for sg in (-1, 1):
                f.face([A + sa * wa * sg, B + sb * wb * sg, B + sb * wb * sg - nb * .1, A + sa * wa * sg - na * .1], sa * sg, 0)
        for t_, sd in ((0, .2), (1, -.24), (1, .18)):
            A, na, sa = S[t_ + 0]
            B = S[t_ + 1][0]
            q = A.lerp(B, .55) + sa * sd + na * .115
            u = (B - A).normalized()
            f.face([q + u * .1, q + sa * .08, q - u * .09, q - sa * .075], na, 3)
    f.emit(r, "red_d red poppy cream")
    held(rev(r, [(0, .3), (.2, .52), (.44, .46), (.46, .36), (.2, .3), (.12, 0)], (0, 0, 0), "red coral char", 9, tone=lambda k, i: (0, 0, 1, 2, 2)[min(4, k)]))
    for i in range(5):
        held(c(r, .035, .2, polar(.14, i * TAU / 5, .2), "banana", 4, r2=.02))
    g = Foliage(4)
    g.rosette((0, .06, 0), 5, 1.2, .24, .25, -.4, OVAL, 0, .25)
    g.emit(r)
    col(r, "Bowl", (.9, .5, .9), (0, .25, 0))


@thing("Wild_Flower_C", (2.12, 1.93, 2.03), 650, centre=False)
def flower_c(r):
    """Pitcher plants: three jugs with a lid, striped, one of them has eaten a sailor's cap."""
    f = Foliage(5)
    f.rosette((0, .03, 0), 7, 1.05, .17, .7, -.45, PADDLE, .2, .05)
    lids = Foliage(6)
    for (x, z), h, k, a in (((-.45, -.35), 1.5, 1.0, 3.8), ((.5, -.15), 1.15, .8, 5.3), ((.05, .5), 1.95, .9, 3.4)):
        held(limb(r, [(x * .2, 0, z * .2), (x, h * .32, z), (x, h * .48, z)], [.05, .05, .08], "vine", 4))
        held(rev(r, [(0, .06), (.18 * k, .2 * k), (.5 * k, .23 * k), (.78 * k, .17 * k), (.92 * k, .29 * k), (.86 * k, .19 * k), (.5 * k, 0)], (x, h * .42, z), "leaf_l poppy_d hibiscus char", 8,
                 tone=lambda q, i: 2 if q == 3 else (3 if q > 3 else i % 2)))
        lids.leaf((x - math.cos(a) * .27 * k, h * .42 + .9 * k, z - math.sin(a) * .27 * k), a, 1.15, -.1, .72 * k, .27 * k, HEART, (0, 1, 0))
    f.emit(r)
    lids.emit(r, "hibiscus coral")
    cap = (-.45, 1.5 * .42 + .9, -.35)
    held(c(r, .2, .09, (cap[0] + .03, cap[1], cap[2] - .03), "white", 8, rot=(14, 0, -12)))
    held(c(r, .23, .05, (cap[0] + .02, cap[1] - .035, cap[2] - .02), "blue_d", 8, rot=(14, 0, -12)))
    col(r, "Stem", (.9, 1.6, .8), (0, .8, 0))


@prop("Wild_Flower_D", (2.08, 2.52, 1.99), 650, centre=False)
def flower_d(r):
    """Moon bells: bent stems, the bells glow at night (Light_Bells)."""
    f, lit = Foliage(7), group(r, "Light_Bells")
    f.rosette((0, .03, 0), 6, 1.1, .2, .75, -.5, LANCE, 0, .05, light=.2)
    q = Foliage(8)
    for a, h, R, k in ((3.9, 2.5, .62, 1.0), (5.6, 2.0, .7, .85), (2.0, 2.15, .6, .85), (.6, 1.6, .55, .7)):
        p0, p1, p2, p3 = polar(.06, a), polar(.1, a, h * .6), polar(R * .55, a, h), polar(R, a, h - .22 * k)
        held(limb(r, [p0, p1, p2, p3], [.055, .045, .035, .03], "vine", 4))
        q.rosette((p3[0], p3[1] + .03, p3[2]), 5, .36 * k, .14 * k, -.35, -1.45, KITE, a, .02, tones=(0, 1, 0))
        held(rev(lit, [(-.58 * k, .31 * k), (-.42 * k, .2 * k), (-.12 * k, .15 * k), (0, .05)], p3, "glow_teal", 6))
        held(c(r, .035, .3 * k, (p3[0], p3[1] - .62 * k, p3[2]), "glow_white", 4, r2=.02))
    f.emit(r, "leaf_d teal leaf")
    q.emit(r, "violet orchid")
    col(r, "Stem", (.4, 1.6, .4), (0, .8, 0))


# ================================================================ mushrooms, lianas, roots

def toadstool(r, lit, x, z, h, R, seed, lean=(0, 0), key="violet_d violet orchid"):
    """Fat stalk, hat in two colours, glowing gills and dots."""
    top = (x + lean[0], h, z + lean[1])
    held(limb(r, [(x, -.04, z), (x + lean[0] * .3, h * .45, z + lean[1] * .3), top], [R * .34, R * .2, R * .23], "cream canvas", 6, tone=lambda k, i: i % 2))
    held(rev(r, [(-.02 * R, R), (.28 * R, R * .92), (.62 * R, R * .55), (.76 * R, 0)], top, key, 8, tone=lambda k, i: min(2, k) if (i + seed) % 4 else max(0, min(2, k) - 1)))
    held(rev(lit, [(-.06 * R, R * .9), (-.16 * R, R * .3), (-.05 * R, 0)], top, "glow_spore", 8))
    g = random.Random(seed)
    for i in range(4):
        a = i * TAU / 4 + g.uniform(-.4, .4) + 3.6
        k = g.uniform(.5, .72)
        y = .28 + (.92 - k) / .37 * .34
        n = Vector((math.cos(a) * .7, .75, math.sin(a) * .7)).normalized()
        p = Vector(top) + Vector((math.cos(a) * k * R, y * R + .015 * R, math.sin(a) * k * R))
        u = n.cross(Vector((0, 1, 0))).normalized()
        v = n.cross(u)
        w = R * g.uniform(.1, .16)
        shell(lit, [tuple(p + n * .03 + (u * math.cos(b_ * TAU / 5) + v * math.sin(b_ * TAU / 5)) * w) for b_ in range(5)], [[0, 1, 2, 3, 4]], "glow_spore", up=tuple(n))


@thing("Wild_Mushrooms_A", (1.71, 1.44, 1.47), 500, centre=False)
def mushrooms_a(r):
    lit = group(r, "Light_Spore")
    toadstool(r, lit, .1, .15, 1.0, .58, 1, (-.05, -.05))
    toadstool(r, lit, -.5, -.25, .55, .34, 2, (-.06, -.02))
    toadstool(r, lit, .5, -.35, .36, .26, 3, (.05, -.05))
    toadstool(r, lit, .02, -.62, .27, .17, 4)
    col(r, "Stalk", (1.1, 1.2, .9), (0, .6, 0))
    NOTES["Wild_Mushrooms_A"] = "Light_Spore: gills and dots."


@thing("Wild_Mushrooms_B", (2.52, 0.89, 1.35), 500, mid=True)
def mushrooms_b(r):
    """A rotten log with shelves of light."""
    lit = group(r, "Light_Spore")
    limb(r, [(-1.25, .32, .1), (-.3, .3, .0), (.6, .28, .06), (1.2, .3, .0)], [.34, .31, .33, .28], "trunk trunk_d moss", 8, tone=lambda k, i: 2 if i in (1, 2) and k != 1 else i % 2)
    toadstool(r, lit, -.75, -.5, .62, .36, 5, (-.05, -.08), "teal_d teal teal_l")
    toadstool(r, lit, -.2, -.62, .34, .24, 6, (0, -.05), "teal_d teal teal_l")
    toadstool(r, lit, .85, -.5, .45, .3, 7, (.06, -.04), "teal_d teal teal_l")
    for i, (x, y, R) in enumerate(((.05, .46, .26), (.44, .36, .22), (-.35, .5, .2))):        # shelf fungus on the flank
        z, n = -.24 + .1 * (y - .3), 5
        A = [(x + math.cos(math.pi * q / n) * R, y, z - math.sin(math.pi * q / n) * R * .9) for q in range(n + 1)]
        held(mesh(r, A + [(x + (p[0] - x) * .8, y + .08, p[2] * .85 + z * .15) for p in A], [[q, q + 1, q + n + 2, q + n + 1] for q in range(n)] + [list(range(n + 1, 2 * n + 2))] + [[0, n, 2 * n + 1, n + 1]], "coral cream"))
        shell(lit, [(p[0], p[1] - .012, p[2]) for p in A], [list(range(n + 1))], "glow_spore", up=(0, -1, 0))
    col(r, "Log", (2.5, .65, .75), (0, .32, 0))
    NOTES["Wild_Mushrooms_B"] = "Light_Spore: gills, dots and shelves."


@thing("Wild_Lianas_A", (5.78, 3.8, 1.74), 1000)
def lianas_a(r):
    """Gate: three lianas as thick as a leg twisted into an arch, leaves and blossoms hang from it. Free width 3.6 m."""
    def arch(ph, R):
        out = []
        for k in range(9):
            q = k / 8
            a = math.pi * q
            tw = q * TAU * 1.6 + ph
            out.append((-math.cos(a) * (2.35 + .14 * math.cos(tw)), math.sin(a) ** .75 * (3.55 + .14 * math.cos(tw)) - .05 if 0 < k < 8 else -.05, .17 * math.sin(tw)))
        return limb(r, out, [R * 1.7] + [R] * 7 + [R * 1.7], "trunk trunk_d vine", 5, tone=lambda k, i: 2 if (i + k) % 5 == 0 else i % 2)
    for ph, R in ((0, .13), (2.1, .11), (4.2, .09)):
        held(arch(ph, R))
    f, q = Foliage(3), Foliage(4)
    for k in range(13):
        a = math.pi * (k + .5) / 13
        p = (-math.cos(a) * 2.42, math.sin(a) ** .75 * 3.68, 0)
        for sg in (-1, 1):
            f.leaf(p, sg * (1.57 + f.g.uniform(-.7, .7)), .5, -1.1, .95 * f.g.uniform(.8, 1.1), .25, KITE, ((1, 2, 0), (1, 1, 0), (0, 1, 0))[(k + sg) % 3])
    for x, L in ((-1.3, .9), (-.7, 1.3), (.1, .8), (.75, 1.2), (1.35, .8)):
        y = 3.5 * (1 - (x / 2.35) ** 2) ** .4
        held(limb(r, [(x, y, 0), (x + .04, y - L * .6, .03), (x, y - L, 0)], [.03, .03, .015], "vine", 3))
        q.rosette((x, y - L + .03, 0), 5, .3, .12, .1, -.8, KITE, x, 0, tones=(0, 1, 0))
    f.emit(r)
    q.emit(r, "orchid blossom")
    for sg in (-1, 1):
        for a in (.4, 1.9, 3.1, 4.6, 5.5):
            limb(r, [(sg * 2.35, .55, 0), polar(.32, a, .15, (sg * 2.35, 0, 0)), polar(.6, a + .3, -.05, (sg * 2.35, 0, 0))], [.12, .1, .03], "trunk trunk_d", 4, tone=two)
        col(r, "Foot_" + ("L" if sg < 0 else "R"), (.7, 2.6, .7), (sg * 2.3, 1.3, 0))
    NOTES["Wild_Lianas_A"] = "Arch along x, people walk through along z. Free 3.6 m wide, 2.2 m high under the blossoms."


@prop("Wild_Lianas_B", (2.05, 4.95, 1.97), 750, centre=False)
def lianas_b(r):
    """A dead mast, wrung out by lianas: nothing of the wood can be seen any more."""
    held(limb(r, [(0, -.05, 0), (.03, 2.4, 0), (-.05, 4.7, .05)], [.2, .16, .1], "trunk_d", 5))
    for j in range(3):
        P = []
        for k in range(11):
            q = k / 10
            a = j * TAU / 3 + q * 7.5
            P.append(polar(.72 - .62 * min(1, q * 5) if q < .2 else .25 - .08 * q, a, -.05 + q * (4.8 - j * .35)))
        P[0] = polar(.8, j * TAU / 3 - .25, -.06)
        held(limb(r, P, [.1, .13] + [.1] * 7 + [.07, .0], "vine trunk", 4, tone=lambda k, i: 1 if j == 1 else 0))
    f, q = Foliage(8), Foliage(9)
    for k in range(20):
        a, y = k * 2.4, .7 + k * .205
        f.leaf(polar(.24, a, y), a, .55, -1.0, .85 * (1.1 - .02 * k), .25, KITE if k % 3 else HEART, ((1, 2, 0), (1, 1, 0), (0, 1, 0))[k % 3])
    f.rosette((-.05, 4.7, .05), 5, .8, .2, 1.0, -.6, KITE, 0, .03, light=.8)
    for k in range(4):
        a, y = 3.4 + k * .55, 1.4 + k * .75
        q.rosette(polar(.42, a, y), 5, .3, .13, .75, .1, KITE, k, 0, tones=(0, 1, 0))
    f.emit(r)
    q.emit(r, "banana_d banana")
    col(r, "Stem", (.7, 2.6, .7), (0, 1.3, 0))


def slab(r, poly, at, rot, key="concrete_d concrete_w concrete", h=.24):
    """Broken quay slab, tilted."""
    n = len(poly)
    v = [(x, 0, z) for x, z in poly] + [(x * .97, h, z * .97) for x, z in poly]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return held(mesh(r, v, f, key, [i % 2 for i in range(n)] + [0, 2], at, rot))


def root(r, pts, rad, key="trunk trunk_d"):
    n = len(pts)
    return held(limb(r, pts, [rad * (1 - .75 * k / (n - 1)) for k in range(n)], key, 6, tone=lambda k, i: 1 if i % 3 == 0 else 0))


@prop("Wild_Roots_A", (4.1, 0.67, 3.29), 350)
def roots_a(r):
    """Three quay slabs stand like a tent over a root as thick as a barrel."""
    root(r, [(-1.95, -.12, .5), (-1.2, .3, .2), (-.1, .5, .1), (.9, .28, -.35), (1.9, -.08, -.9)], .27)
    root(r, [(-.2, .42, .1), (.6, .3, .75), (1.5, -.08, 1.35)], .18)
    root(r, [(-.9, .3, .15), (-1.2, .14, -.65), (-1.7, -.08, -1.3)], .16)
    slab(r, [(-.75, -.55), (.7, -.6), (.8, .45), (.1, .6), (-.7, .5)], (-.35, .1, -.75), (-24, 8, 4))
    slab(r, [(-.6, -.55), (.65, -.5), (.6, .55), (-.55, .45)], (-.45, .12, .95), (22, -12, 5))
    slab(r, [(-.5, -.5), (.55, -.4), (.5, .5), (-.3, .55)], (1.35, .02, .25), (6, 25, 14))
    slab(r, [(-.4, -.3), (.35, -.4), (.45, .35), (-.2, .4)], (.75, .03, -1.15), (-7, 15, -5), h=.2)
    slab(r, [(-.3, -.35), (.3, -.3), (.25, .4), (-.35, .25)], (-1.55, .02, 1.05), (9, 35, -6), h=.18)
    f = Foliage(2)
    for x, y, z in ((-.8, .42, -.15), (.35, .5, .3), (1.15, .2, -.85)):
        f.rosette((x, y, z), 5, .45, .13, .8, -.4, KITE, x, 0)
    f.emit(r)
    col(r, "Slabs", (2.6, .7, 2.4), (-.1, .35, 0))


@prop("Wild_Roots_B", (6.1, 0.99, 3.13), 500)
def roots_b(r):
    """A root rides over the quay like a sea serpent, three humps."""
    root(r, [(-2.95, -.15, .3), (-2.3, .55, .15), (-1.6, .75, -.05), (-.9, .2, -.2), (-.3, -.05, -.15), (.35, .5, .05), (1.05, .62, .2), (1.75, .15, .2), (2.3, .1, .0), (2.9, -.1, -.35)], .3)
    root(r, [(-1.6, .6, .0), (-1.4, .4, .8), (-.8, -.1, 1.4)], .17)
    root(r, [(1.0, .5, .1), (1.5, .3, -.7), (2.2, -.1, -1.3)], .17)
    root(r, [(-2.2, .45, .1), (-2.0, .3, -.6), (-1.5, -.1, -1.25)], .15)
    slab(r, [(-.8, -.5), (.6, -.6), (.75, .5), (-.6, .55)], (-.6, .06, -.95), (-14, 6, -4))
    slab(r, [(-.6, -.6), (.7, -.45), (.5, .5), (-.65, .5)], (.15, .08, .85), (15, 14, 6))
    slab(r, [(-.45, -.4), (.5, -.35), (.4, .45), (-.4, .4)], (2.35, .05, .8), (10, -20, -9))
    slab(r, [(-.4, -.4), (.45, -.3), (.3, .45), (-.4, .35)], (-2.45, .04, -.75), (-10, 30, 8), h=.2)
    slab(r, [(-.35, -.3), (.35, -.35), (.4, .25), (-.2, .35)], (1.0, .03, -1.05), (-8, -15, 5), h=.18)
    f = Foliage(3)
    for x, y, z in ((-1.8, .85, .1), (.7, .72, .2), (-.35, .15, .2), (1.9, .3, -.2)):
        f.rosette((x, y, z), 5, .5, .14, .8, -.4, KITE, x, 0)
    f.emit(r)
    col(r, "Root_A", (2.0, .9, .7), (-1.75, .45, .05))
    col(r, "Root_B", (1.7, .8, .7), (.95, .4, .12))
    col(r, "Slab", (1.6, .4, 2.2), (-.25, .2, 0))


@prop("Wild_Roots_C", (2.54, 0.55, 2.78), 400)
def roots_c(r):
    """A star of low roots with moss, one can step over it."""
    g = random.Random(5)
    for i in range(6):
        a = TAU * i / 6 + .3
        root(r, [polar(.05, a, .22), polar(.55, a + .2, .24), polar(1.0, a + .05, .1), polar(1.45, a + .3, -.07)], .16)
    blob(r, (.42, .3, .4), (0, .15, 0), "moss algae moss", 4, .12, 1)
    slab(r, [(-.4, -.35), (.4, -.3), (.35, .4), (-.3, .3)], (-.75, .03, -.75), (-9, 40, 6), h=.2)
    slab(r, [(-.4, -.3), (.35, -.35), (.4, .3), (-.35, .35)], (.8, .03, .55), (8, 10, 8), h=.2)
    f = Foliage(4)
    f.rosette((.05, .38, 0), 6, .5, .13, .9, -.3, KITE, 0, 0)
    f.emit(r)
    col(r, "Root", (1.3, .4, 1.3), (0, .2, 0))


# ================================================================ the banana steamer

SHIP = (  # z, keel height, half width at the bilge, at the waterline, at the deck, deck height, stem shift of the deck
    (-29.0, 3.4, .05, .10, .55, 12.3, -2.7),
    (-26.4, 1.6, .25, .75, 2.3, 11.7, -1.7),
    (-22.5, .3, .9, 2.1, 3.7, 10.7, -.6),
    (-17.5, -.3, 2.2, 3.6, 4.55, 9.8, 0),
    (-11.0, -.3, 3.3, 4.5, 4.85, 9.1, 0),
    (-4.0, -.3, 3.7, 4.8, 4.95, 8.7, 0),
    (3.2, -.3, 3.7, 4.85, 4.95, 8.6, 0),
    (11.0, -.3, 3.5, 4.7, 4.9, 8.7, 0),
    (18.0, -.3, 2.6, 4.1, 4.75, 9.0, 0),
    (24.0, -.1, 1.1, 3.0, 4.35, 9.5, 0),
    (28.5, 1.6, .25, 1.5, 3.5, 10.0, .9),
    (30.6, 4.6, .15, .7, 2.2, 10.2, 1.4))
LINE = 4.1        # old waterline: red below, white above


def ship_ring(q):
    """Half section on the -x side, from the keel to the top of the bulwark: [(half width, y)], and the shift in z per point."""
    z, k, wb, ww, wd, yd, sh = q
    y1 = k + (LINE - k) * .28
    pts = [(0.02, k), (wb, k + .02 + (y1 - k) * .3), (wb + (ww - wb) * .72, y1 + .15), (ww, max(LINE, k + .3)), (ww + (wd - ww) * .3, max(LINE, k + .3) + .55),
           (ww + (wd - ww) * .72, yd - 1.7), (wd, yd), (wd + .04, yd + .95)]
    return [(w, y, z + sh * max(0, (y - k) / (yd + .95 - k)) ** 1.3) for w, y in pts]


def hull_at(z, y):
    """Point on the -x side of the hull at height y, and its normal."""
    i = max(0, min(len(SHIP) - 2, max(j for j in range(len(SHIP)) if SHIP[j][0] <= z or j == 0)))
    A, B = ship_ring(SHIP[i]), ship_ring(SHIP[i + 1])
    for j in range(len(A) - 1):
        # both rings cut at height y, then along the plank
        pass
    def cut(R):
        for (w0, y0, z0), (w1, y1, z1) in zip(R, R[1:]):
            if y0 <= y <= y1 and y1 > y0:
                t = (y - y0) / (y1 - y0)
                return Vector((-(w0 + (w1 - w0) * t), y, z0 + (z1 - z0) * t))
        return Vector((-R[-1][0], y, R[-1][2]))
    a, b_ = cut(A), cut(B)
    t = 0 if abs(b_.z - a.z) < 1e-6 else (z - a.z) / (b_.z - a.z)
    return a.lerp(b_, max(-.4, min(1.4, t)))


def deck_y(z):
    for A, B in zip(SHIP, SHIP[1:]):
        if A[0] <= z <= B[0]:
            return A[5] + (B[5] - A[5]) * (z - A[0]) / (B[0] - A[0])
    return SHIP[0][5] if z < 0 else SHIP[-1][5]


def deck_w(z):
    for A, B in zip(SHIP, SHIP[1:]):
        if A[0] <= z <= B[0]:
            return A[4] + (B[4] - A[4]) * (z - A[0]) / (B[0] - A[0])
    return .5


def on_hull(r, pts, t, key):
    """Flat patch on the -x side, pts = [(z, y)]."""
    P = [hull_at(z, y) for z, y in pts]
    n = (P[1] - P[0]).cross(P[2] - P[0]).normalized()
    if n.x > 0:
        n = -n
    return shell(r, [tuple(p + n * t) for p in P], [list(range(len(P)))], key, up=tuple(n))


def hull_text(r, text, z0, y0, size, key, w, gap=1.42):
    """Letters on the -x side. Who looks at it from outside sees +z on the left, so the text runs towards -z."""
    for i, ch in enumerate(text):
        if ch == " ":
            continue
        for k, (a0, b0, a1, b1) in enumerate(STROKES[ch]):
            u0, v0 = z0 - (i * gap + a0) * size, y0 + b0 * size
            u1, v1 = z0 - (i * gap + a1) * size, y0 + b1 * size
            d = math.hypot(u1 - u0, v1 - v0)
            du, dv = (u1 - u0) / d * w / 2, (v1 - v0) / d * w / 2
            on_hull(r, [(u0 - du - dv, v0 - dv + du), (u1 + du - dv, v1 + dv + du), (u1 + du + dv, v1 + dv - du), (u0 - du + dv, v0 - dv - du)], .05 + .012 * k, key)


STROKES.update({
    "Q": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0), (.55, .5, 1.12, -.12)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, .8, .9, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
})


def house(r, z0, z1, w, y0, h, key="hull_w cream white", over=.35, win=0, wy=.55, roof="deck", front=True):
    """One storey of the superstructure: walls, a deck that sticks out as its roof, windows on -x and -z."""
    held(b(r, (2 * w, h, z1 - z0), (0, y0 + h / 2, (z0 + z1) / 2), key, bevel=0))
    held(bx(r, (2 * w + 2 * over, .16, z1 - z0 + 2 * over), (0, y0 + h + .06, (z0 + z1) / 2), "hull_w cream " + roof))
    n = win
    for i in range(n):
        z = z0 + (z1 - z0) * (i + .5) / n
        ww = min(.62, (z1 - z0) / n * .55)
        shell(r, [(-w - .03, y0 + h * wy + a, z + b_) for a, b_ in ((-.32, -ww / 2), (-.32, ww / 2), (.32, ww / 2), (.32, -ww / 2))], [[0, 1, 2, 3]], "glass_d", up=(-1, 0, 0))
    if front:
        k = max(2, int(2 * w / 1.3))
        for i in range(k):
            x = -w + 2 * w * (i + .5) / k
            shell(r, [(x + a, y0 + h * wy + b_, z0 - .03) for a, b_ in ((-.4, -.34), (.4, -.34), (.4, .34), (-.4, .34))], [[0, 1, 2, 3]], "glass_d", up=(0, 0, -1))


@thing("Wild_Steamer", (12, 20, 64), 9000)
def steamer(r):
    """Queen of Bananas. She ran up the quay, and what was in her holds has been growing out of her ever since."""
    g = random.Random(4)
    # ---- hull: one skin per side, the -x side carries the tear with the waterfall
    R = [ship_ring(q) for q in SHIP]
    m_ = len(R[0])
    TEAR = {(5, 3), (5, 4), (5, 5)}
    V, F, T = [], [], []
    ix = {}
    for sg in (-1, 1):
        for i, ring in enumerate(R):
            for j, (w, y, z) in enumerate(ring):
                ix[sg, i, j] = len(V)
                V.append((sg * w, y, z))
    for sg in (-1, 1):
        for i in range(len(R) - 1):
            for j in range(m_ - 1):
                if sg < 0 and (i, j) in TEAR:
                    continue
                F.append([ix[sg, i, j], ix[sg, i + 1, j], ix[sg, i + 1, j + 1], ix[sg, i, j + 1]])
                T.append((1, 1, 0, 2, 3, 3 if (i * 3 + j) % 5 else 4, 5)[j])
    for i, e in ((0, 0), (len(R) - 1, 0)):        # stem and stern plate
        F.append([ix[-1, i, j] for j in range(m_)] + [ix[1, i, j] for j in reversed(range(m_))])
        T.append(3)
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*v)) for v in V]
    for f, t in zip(F, T):
        q = [vs[i] for i in f]
        tris_ = [q] if len(q) > 4 else [[q[0], q[1], q[2]], [q[0], q[2], q[3]]]
        c0 = sum((v.co for v in q), Vector()) / len(q)
        for w in tris_:
            fc = bm.faces.new(w)
            fc.material_index = t
            fc.normal_update()
            out = Vector((c0.x, 0, 0)) if len(q) == 4 else Vector((0, c0.y, 0))
            if fc.normal.dot(out) < 0:
                fc.normal_flip()
    held(bev._obj("p", bm, ms("hull hull_d hull_k hull_w cream teal"), (0, 0, 0), (0, 0, 0), r))
    # inside of the bulwark and the deck
    V, F, T = [], [], []
    for i, q in enumerate(SHIP):
        z, wd, yd = q[0] + q[6], q[4], q[5]
        V += [(-wd + .1, yd + .95, z), (-wd + .1, yd - .02, z), (wd - .1, yd - .02, z), (wd - .1, yd + .95, z)]
    for i in range(len(SHIP) - 1):
        a = 4 * i
        F.append([a + 1, a + 2, a + 6, a + 5])
        T.append(i % 2)
    shell(r, V, F, "deck deck_d", T, up=True)
    for sg, k in ((1, 0), (-1, 3)):
        shell(r, V, [[4 * i + k, 4 * i + (1 if k == 0 else 2), 4 * i + 4 + (1 if k == 0 else 2), 4 * i + 4 + k] for i in range(len(SHIP) - 1)], "teal_d", up=(sg, 0, 0))
    rim = [(-q[4] + .03, q[5] + 1.01, q[0] + q[6]) for q in SHIP]
    held(limb(r, rim, .1, "wood", 4, yaw=.3))
    held(limb(r, [(-x, y, z) for x, y, z in rim], .1, "wood", 3, yaw=.3))
    # ---- the tear: dark hold, bent plates, ribs
    z0, z1 = SHIP[5][0], SHIP[6][0]
    shell(r, [(-3.3, 2.5, z0 - .3), (-3.3, 2.5, z1 + .3), (-3.3, 8.4, z1 + .3), (-3.3, 8.4, z0 - .3)], [[0, 1, 2, 3]], "black", up=(-1, 0, 0))
    lo, hi = LINE, 8.4
    for (za, zb), (ya, yb), up_ in (((z0, z0), (lo, hi), (0, 0, 1)), ((z1, z1), (lo, hi), (0, 0, -1))):
        shell(r, [(-4.75, ya, za), (-3.3, ya, za), (-3.3, yb, za), (-4.85, yb, za)], [[0, 1, 2, 3]], "rust_d", up=up_)
    shell(r, [(-4.8, lo, z0), (-4.85, lo, z1), (-3.3, lo, z1), (-3.3, lo, z0)], [[0, 1, 2, 3]], "rust_d", up=True)
    def tooth(p0, p1, tip, key="rust hull_w"):
        a, b_, c0 = Vector(p0), Vector(p1), Vector(tip)
        n = (b_ - a).cross(c0 - a).normalized() * .05
        held(mesh(r, [tuple(q) for q in (a - n, b_ - n, c0, a + n, b_ + n)], [[0, 1, 2], [3, 4, 2], [0, 1, 4, 3], [1, 2, 4], [0, 2, 3]], key, [0, 1, 0, 0, 0]))
    ze = lambda z, y: tuple(hull_at(z, y))
    for y0, y1, d in ((4.1, 5.3, .75), (5.3, 6.5, .5), (6.5, 7.6, .8), (7.6, 8.5, .6)):
        tooth(ze(z0 + .02, y0), ze(z0 + .02, y1), (-5.45, (y0 + y1) / 2 + .2, z0 + d * 1.5))
        tooth(ze(z1 - .02, y0), ze(z1 - .02, y1), (-5.5, (y0 + y1) / 2 - .1, z1 - d * 1.6))
    for k in range(5):
        za, zb = z0 + (z1 - z0) * k / 5, z0 + (z1 - z0) * (k + 1) / 5
        tooth(ze(za, 8.55), ze(zb, 8.55), (-5.4 - .2 * (k % 2), 7.8 - .35 * (k % 2), (za + zb) / 2))
        if k not in (2,):
            tooth(ze(za, 4.1), ze(zb, 4.1), (-5.5, 3.75 + .2 * (k % 2), (za + zb) / 2 + .1), "hull rust")
    for k in range(1, 5):
        z = z0 + (z1 - z0) * k / 5
        held(bx(r, (.14, 4.5, .16), (-4.2, 6.2, z), "rust"))
    # ---- waterfall
    P = [(-3.6, 4.75), (-4.7, 4.68), (-5.25, 4.2), (-5.5, 3.2), (-5.6, 1.6), (-5.66, .0)]
    W = [1.3, 1.35, 1.3, 1.4, 1.55, 1.7]
    zc = -.4
    cols_ = 5
    V, F, T = [], [], []
    for (x, y), w in zip(P, W):
        for k in range(cols_ + 1):
            t = k / cols_ * 2 - 1
            V.append((x - (.16 if k % 2 else 0) + abs(t) ** 3 * .2, y, zc + t * w))
    for i in range(len(P) - 1):
        for k in range(cols_):
            a = i * (cols_ + 1) + k
            F.append([a, a + 1, a + cols_ + 2, a + cols_ + 1])
            T.append((k + i) % 2 if i < 2 else (1 if k in (1, 3) else 0))
    fall = group(r, "Fall")
    shell(fall, V, F, "teal_l sky", T, up=(-1, .4, 0))
    an = grp("Anim_Fall", r, (0, 0, 0))
    for k, (dz, ph, w) in enumerate(((-1.15, .1, .2), (-.62, .8, .16), (-.05, .35, .24), (.5, 1.05, .15), (1.05, .6, .2))):
        for i in range(2):
            y = 3.05 - ph - 1.5 * i
            x0 = lambda yy: -5.5 - (3.2 - yy) * .06 - .26
            L = .85
            shell(an, [(x0(y), y, zc + dz), (x0(y - L * .4) - .02, y - L * .4, zc + dz + w * .5), (x0(y - L), y - L, zc + dz), (x0(y - L * .4) - .02, y - L * .4, zc + dz - w * .5)],
                  [[0, 1, 2, 3]], "white", up=(-1, 0, 0))
    # pool at the foot
    n = 10
    pool = [(-5.0 - .95 * max(0, math.cos(TAU * i / n)) + .5 * min(0, math.cos(TAU * i / n)) * -1, .05, zc + math.sin(TAU * i / n) * 3.2) for i in range(n)]
    shell(fall, [(-5.0, .05, zc)] + pool, [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)], "teal teal_l", [i % 2 for i in range(n)], up=True)
    for i, (x, z, w) in enumerate(((-5.55, -4.0, .8), (-5.6, 3.1, .85), (-5.5, 4.1, .6), (-5.65, -2.9, .55), (-5.7, -1.95, .4), (-5.72, 1.4, .4))):
        stone(r, (x, 0, z), (w * .8, w * .75, w), 10 + i, 6, "concrete_d concrete_w moss")
    for i in range(4):
        blob(fall, (.26, .16, .3), (-5.68, .12, zc - 1.2 + .8 * i), "white ice white", i, .15, 1)
    # ---- name, band, portholes, anchor, rust
    hull_text(r, "QUEEN OF", -9.6, 7.45, .66, "teal_d", .2)
    hull_text(r, "BANANAS", -9.6, 5.35, 1.02, "teal_d", .3)
    for i, z in enumerate([5.2, 7.2, 9.2, 11.2, 13.2, 15.2, 17.2, 19.2, 21.2, 23.2]):
        for y in (7.4,) + ((5.9,) if i % 2 == 0 else ()):
            P0 = hull_at(z, y)
            lamp_on = i in (2, 3)
            pts = lambda rad, d: [(P0.x - d, y + math.sin(a * TAU / 6) * rad, z + math.cos(a * TAU / 6) * rad) for a in range(6)]
            shell(r, pts(.36, .06), [list(range(6))], "brass", up=(-1, 0, 0))
            shell(group(r, "Light_Galley") if lamp_on and y > 7 else r, pts(.24, .085), [list(range(6))], "glow_window" if lamp_on and y > 7 else "glass_d", up=(-1, 0, 0))
    for z, y, h in ((-26.0, 9.0, 2.2), (-20.6, 7.2, 1.9), (-7.2, 5.2, .9), (6.2, 6.9, 1.7), (12.2, 6.9, 2.2), (19.2, 7.0, 2.4), (25.6, 8.0, 2.8)):
        on_hull(r, [(z + .2, y), (z - .22, y), (z - .16, y - h * .35), (z - .05, y - h), (z + .02, y - h * .5), (z + .15, y - h * .62)], .035, "rust")
    a0 = hull_at(-24.4, 9.6)
    held(c(r, .42, .3, (a0.x + .05, a0.y, a0.z), "hull_k", 8, "x"))
    ax_, ay = a0.x - .3, a0.y - .2
    for w, p, q in ((.22, (0, 0), (0, -1.9)), (.2, (0, -1.9), (.75, -1.35)), (.18, (0, -1.9), (-.75, -1.35)), (.16, (-.45, -.3), (.45, -.3))):
        held(bev.seg("p", (ax_ + .05 * q[1], ay + p[1], a0.z + p[0]), (ax_ + .05 * q[1], ay + q[1], a0.z + q[0]), w, w, m("iron"), r))
    # ---- quay slabs she pushed up, earth and roots at her keel
    for i, (x, z, w, rx, rz) in enumerate(((-2.6, -28.6, 2.4, -24, 9), (.6, -30.4, 2.3, -30, -6), (3.0, -28.4, 2.2, -20, -14), (-3.7, -25.4, 1.9, -8, 22), (3.9, -25.2, 1.8, -9, -20))):
        slab(r, [(-w * .55, -w * .5), (w * .5, -w * .55), (w * .55, w * .45), (-w * .45, w * .5)], (x, .35, z), (rx, 10 * i, rz), h=.45)
    for i, (z, w, l_) in enumerate(((-24.0, 2.4, 3.6), (-17.0, 3.4, 4.6), (-9.5, 4.0, 4.6), (7.5, 4.4, 4.4), (15.0, 4.2, 4.6), (22.5, 3.2, 4.6), (28.0, 1.8, 3.6))):
        blob(r, (w + .9, 1.5, l_), (-.2, .0, z), "soil_d soil_d moss", 40 + i, .12, 2 if z < 0 else 1)
    # ---- superstructure, a little aft of the middle
    d = deck_y(8)
    house(r, 4.0, 19.5, 4.0, d - .1, 2.5, win=9)
    house(r, 5.0, 17.5, 3.5, d + 2.55, 2.3, win=7)
    house(r, 5.4, 11.5, 3.1, d + 5.0, 2.2, "hull_w cream white", .3, 3, .58, "teal_d")
    held(bx(r, (11.0, .16, 1.7), (0, d + 5.02, 6.0), "hull_w cream deck"))           # wings of the bridge
    for sg in (-1, 1):
        held(bx(r, (.08, .95, 1.62), (sg * 5.4, d + 5.54, 6.0), "white"))
        held(bx(r, (2.05, .93, .08), (sg * 4.33, d + 5.53, 5.23), "white"))
        held(limb(r, [(sg * 5.1, d + 5.0, 6.0), (sg * 4.0, d + 2.6, 6.0)], .08, "steel_d", 3))
    # railings on the two decks, on the side people see
    for y, x, za, zb in ((d + 2.55, -4.25, 3.8, 19.7), (d + 5.0, -3.75, 7.2, 17.7)):
        for k in range(int((zb - za) / 2) + 1):
            held(bx(r, (.06, .9, .06), (x, y + .5, za + (zb - za) * k / int((zb - za) / 2)), "white"))
        for h in (.5, .95):
            held(bx(r, (.05, .05, zb - za), (x, y + h, (za + zb) / 2), "white"))
    # funnel, yellow with the banana
    fy, fz = d + 5.0, 14.6
    held(rev(r, [(0, 1.62), (4.1, 1.45), (4.1, 1.52), (5.3, 1.46), (5.3, 1.2), (4.7, 1.1), (4.7, 0)], (0, fy, fz), "banana banana_d hull_k black", 12,
             tone=lambda k, i: 2 if k in (2, 3) else (3 if k > 3 else (1 if i in (0, 1, 2) and k == 0 else 0)), rot=(6, 0, 0)))
    n = 6
    A = [(-1.62 + .04 * math.sin(math.pi * k / n), fy + 3.0 - 1.75 * math.sin(math.pi * (k / n) * .9 + .15), fz + 1.0 - 2.1 * k / n) for k in range(n + 1)]
    for k in range(n):
        w0, w1 = .34 * math.sin(math.pi * (k / n) ** .9) + .05, .34 * math.sin(math.pi * ((k + 1) / n) ** .9) + .05
        p, q = A[k], A[k + 1]
        shell(r, [(p[0] - .12, p[1] - w0, p[2]), (q[0] - .12, q[1] - w1, q[2]), (q[0] - .12, q[1] + w1, q[2]), (p[0] - .12, p[1] + w0, p[2])], [[0, 1, 2, 3]], "teal_d", up=(-1, 0, 0))
    for y, z, h in ((d + 5.0, 12.4, 1.5), (d + 5.0, 17.0, 1.2)):         # ventilators
        for sg in (-1, 1):
            held(limb(r, [(sg * 2.3, y, z), (sg * 2.3, y + h, z), (sg * 2.3, y + h + .3, z - .5)], [.24, .24, .5], "white hibiscus", 6, tone=lambda k, i: 1 if k == 1 and i == 99 else 0))
    # lifeboats: one in its davits, one hangs by one rope
    def lifeboat(at, rot):
        q = grp("p", r, at, rot=rot)
        prof = ((-2.1, .06, .35), (-1.3, .62, .02), (0, .78, -.05), (1.3, .62, .02), (2.1, .06, .35))
        V, F, T = [], [], []
        for z, w, y in prof:
            V += [(-w, .75 + max(0, abs(z) - 1.2) * .2, z), (0, y, z), (w, .75 + max(0, abs(z) - 1.2) * .2, z)]
        for i in range(4):
            a = 3 * i
            F += [[a, a + 1, a + 4, a + 3], [a + 1, a + 2, a + 5, a + 4], [a, a + 2, a + 5, a + 3]]
            T += [0, 0, 1]
        held(mesh(q, V, F, "buoy canvas", T))
    lifeboat((-4.75, d + 2.95, 13.0), (0, 0, 0))
    lifeboat((-5.05, d + 1.1, 8.3), (52, 0, 0))
    for z, end in ((11.6, d + 3.65), (14.4, d + 3.65), (9.4, d + 2.9)):
        held(limb(r, [(-3.9, d + 2.6, z), (-4.15, d + 4.5, z), (-4.8, d + 4.7, z)], .08, "steel_l", 4))
        held(limb(r, [(-4.75, d + 4.7, z), (-4.78, end, z)], .03, "rope", 3))
    # ---- masts with cargo booms, hatches full of green
    for z, h in ((-14.5, 19.95), (24.0, 18.0)):
        y0 = deck_y(z)
        held(limb(r, [(0, y0 - .1, z), (0, h * .8, z + .2), (0, h, z + .35)], [.3, .22, .1], "banana_d wood", 6, tone=lambda k, i: 0))
        held(bx(r, (4.2, .16, .22), (0, y0 + 5.2, z + .1), "wood"))
        for sg, l_ in ((-1, 6.2), (1, 5.6)):
            zz = z + (-l_ if sg < 0 else l_) * (.9 if z < 0 else .55)
            held(limb(r, [(sg * .3, y0 + .9, z), (sg * 2.0, y0 + 4.4, zz)], [.13, .08], "banana_d", 4))
            held(limb(r, [(sg * .1, h * .8, z + .2), (sg * 2.0, y0 + 4.4, zz)], .03, "iron", 3))
        held(limb(r, [(0, h * .97, z + .3), (0, deck_y(z - 9 if z < 0 else 29) + (1.0 if z < 0 else .9), max(-31.0, z - 14) if z < 0 else 31.0)], .03, "iron", 3))
    cr = pivot(r, "Crown")
    f, dk, fl = Foliage(1), Foliage(2), Foliage(3)
    for z, l_ in ((-19.5, 4.2), (-8.5, 6.0), (-1.2, 4.2)):
        y = deck_y(z)
        held(bx(r, (5.2, 1.0, l_), (0, y + .45, z), "hull_w cream teal_d"))
        blob(cr, (2.3, 1.1, l_ * .5), (0, y + 1.1, z), "leaf_d leaf_d leaf", int(z * -7), .12, 1)
    # trees that stand in the holds
    def tree(x, y, z, h, R, n, seed, lean=(0, 0)):
        limb(cr, [(x, y, z), (x + lean[0] * .4, y + h * .5, z + lean[1] * .4), (x + lean[0], y + h, z + lean[1])], [.38, .28, .2], "trunk trunk_d", 5, tone=two)
        pad(cr, f, (x + lean[0], y + h + .3, z + lean[1]), R, R * .45, n, seed)
    tree(.6, 9.5, -8.8, 4.8, 3.9, 9, 5, (-.8, -.5))
    tree(-.4, 9.4, -2.4, 3.2, 3.0, 8, 6, (-.6, .3))
    tree(.4, 10.2, -20.2, 3.0, 3.2, 8, 7, (-.5, -.6))
    tree(1.0, 9.2, 22.6, 3.4, 3.3, 8, 8, (-.5, .3))
    # palm on the fore deck
    limb(cr, [(-.6, 11.0, -25.2), (-1.0, 13.0, -25.9), (-1.0, 15.0, -26.9)], [.26, .19, .15], "trunk trunk_d", 5, tone=lambda k, i: k % 2)
    for i in range(9):
        up = (.75, .4, .1)[i % 3]
        f.frond((-1.0, 14.9, -26.9), i * TAU / 9, up, up - 1.65, 3.1, .85, 5, ((1, 2, 0), (1, 1, 0), (2, 2, 0))[i % 3])
    # green that falls over the bulwark on the -x side
    z = -26.0
    while z < 29.0:
        k = g.uniform(.8, 1.25)
        x, y = -deck_w(z) - .02, deck_y(z) + .95
        name = -20.0 < z < -9.0                # keeps the name of the ship free
        f.leaf((x + .5, y - .2, z), math.pi + g.uniform(-.5, .5), .9, -1.35, 1.9 * k if not name else 1.1, .55 * k, KITE, ((1, 2, 0), (1, 1, 0), (0, 1, 0))[g.randrange(3)])
        if g.random() < .5:
            f.leaf((x + .9, y - .3, z + .5), g.uniform(0, TAU), 1.0, -.2, 1.7 * k, .5 * k, KITE, ((1, 2, 0), (2, 2, 1))[g.randrange(2)])
        z += g.uniform(1.0, 1.5)
    for z, L in ((-23.0, 5.6), (-21.8, 3.6), (-7.0, 4.2), (-6.0, 5.4), (-4.7, 3.0), (3.7, 5.0), (4.6, 3.4), (10.3, 4.4), (16.4, 3.6), (18.2, 5.6), (20.2, 4.2), (22.4, 6.0), (26.8, 4.4)):
        y0 = deck_y(z) + .8        # curtains of lianas
        pts = [Vector((-deck_w(z) - .1, y0, z))] + [hull_at(z + .12 * k, y0 - L * k / 4) - Vector((.12, 0, 0)) for k in range(1, 5)]
        held(limb(cr, [tuple(p) for p in pts], [.09, .08, .07, .06, .02], "vine", 3))
        for k in range(int(L * 1.25)):
            q = k / (L * 1.25)
            p = pts[int(q * 4)].lerp(pts[min(4, int(q * 4) + 1)], q * 4 % 1)
            f.leaf(tuple(p), math.pi + (-1) ** k * g.uniform(.3, 1.1), .2, -1.25, g.uniform(1.1, 1.45), .42, KITE, ((1, 2, 0), (1, 1, 0), (0, 1, 0))[k % 3])
            if k % 4 == 2:
                fl.rosette(tuple(p - Vector((.15, 0, 0))), 5, .46, .2, .7, 0, BLADE, k, 0, tones=(0, 1, 0))
    # moss and leaves on the decks of the superstructure
    for x, y, z, s_ in ((-3.2, d + 2.6, 18.6, 1.0), (-2.6, d + 5.05, 16.6, .9), (2.2, d + 5.05, 12.6, .9), (-1.6, d + 7.3, 7.0, 1.0), (1.4, d + 7.3, 9.8, 1.2), (-3.6, d + 2.6, 4.4, .8), (-2.2, 10.0, 27.4, 1.1), (1.6, 9.9, 26.4, 1.2), (2.4, 11.0, -23.4, 1.0)):
        blob(cr, (1.0 * s_, .4 * s_, 1.0 * s_), (x, y, z), "leaf_d leaf moss", int(z * 3 + 90), .15, 1)
        f.rosette((x, y + .25 * s_, z), 6, 1.35 * s_, .36 * s_, .7, -.8, KITE, z, .1)
    # thicket at her feet
    for i in range(17):
        z = -27.5 + i * 3.4
        if abs(z - zc) < 4.4:
            continue
        x = -4.0 - .75 * g.random() if z > -23 else -2.8
        k = g.uniform(.85, 1.15)
        dk.rosette((x, .3, z), 6, 1.65 * k if x > -4.5 else 1.45 * k, .52 * k, 1.05, -.6, KITE, i, .1, light=.35)
    f.emit(cr)
    dk.emit(r)
    fl.emit(cr, "orchid blossom")
    # bananas everywhere: bunches at the tear, crates that slid out of it
    for z, y, k in ((2.3, 6.5, 1.9),):
        bunch(r, (-4.95, y, z), 2, size=k)
    for x, y, z, w, a in ((-5.2, 0, 4.9, .95, 20), (-5.3, 0, -5.2, .9, -15), (-5.15, .72, 4.8, .8, 50)):
        crate(r, (x, y, z), w, a, n=3)
    # Manfred's laundry between bridge and mast, and his lamp
    p0, p1 = Vector((-3.1, d + 7.0, 5.0)), Vector((-1.1, deck_y(-1) + 5.4, -4.0))
    held(limb(r, [tuple(p0), tuple(p0.lerp(p1, .5) - Vector((0, .5, 0))), tuple(p1)], .03, "rope", 3))
    for q, key, w, h in ((.2, "red", .7, .8), (.36, "white", .9, 1.1), (.56, "sky_d", .7, .7), (.72, "banana", .55, .9)):
        p = p0.lerp(p1, q) - Vector((0, 2 * q * (1 - q), 0))
        e = (p1 - p0).normalized() * w / 2
        for sg in (-1, 1):
            shell(r, [tuple(p - e + Vector((.012 * sg, 0, 0))), tuple(p + e + Vector((.012 * sg, 0, 0))), tuple(p + e * .9 + Vector((.012 * sg - .15, -h, 0))), tuple(p - e * .9 + Vector((.012 * sg - .1, -h * .92, 0)))], [[0, 1, 2, 3]], key, up=(sg, 0, 0))
    lamp_ = group(r, "Light_Galley_Lamp")
    held(b(lamp_, (.3, .4, .3), (-4.2, d + 4.4, 5.0), "glow_amber", bevel=0))
    held(bx(r, (.4, .08, .4), (-4.2, d + 4.65, 5.0), "iron"))
    col(r, "Hull", (9.4, 6, 50), (.3, 3, 1.5))
    col(r, "Bow", (5.5, 6, 6), (0, 3, -26.5))
    col(r, "Stern", (6, 6, 5), (0, 3, 29))
    NOTES["Wild_Steamer"] = ("Bow to -z, she shows her -x side (name, tear, waterfall at z -0.4). Anim_Fall: streaks of foam, move them down from 0 to 1.5 m and start again, the pattern repeats. "
                             "Light_Galley, Light_Galley_Lamp: somebody still lives here. Crown: all the green on board.")


def crate(r, at, w, a, lid=False, n=5, k=1.0):
    """Banana crate, slats with gaps, fruit on top."""
    q = grp("p", r, at, rot_y=a)
    h = w * .62
    held(bx(q, (w * .94, h * .9, w * .72), (0, h * .46, 0), "trunk_d"))
    for y in (.17, .5, .83):
        held(bx(q, (w, h * .24, w * .8), (0, h * y, 0), "wood_l" if y != .5 else "wood"))
    for sx in (-1, 1):
        for sz in (-1, 1):
            held(bx(q, (.09 * w, h * 1.02, .09 * w), (sx * w * .47, h * .51, sz * w * .375), "wood_d"))
    if lid:
        held(bx(q, (w * 1.04, .05, w * .84), (0, h + .035, 0), "wood_l"))
        return q
    for i in range(n):
        x = (-.36 + .72 * i / max(1, n - 1)) * w
        t = .12 * math.sin(i * 2.3)
        held(limb(q, [(x, h * .9, -.3 * w), (x + t * w, h * 1.22, (-.1 + t) * w), (x + t * w, h * 1.2, .14 * w), (x, h * .92, .32 * w)], [.03 * w, .085 * w, .085 * w, .02 * w],
                  "banana banana_d", 4, tone=lambda s_, j: 1 if s_ == 2 and j % 2 else 0))
    return q


# ================================================================ places in the jungle

def drum(r, at, key="hull rust", k=1.0):
    held(c(r, .3 * k, .85 * k, (at[0], at[1] + .425 * k, at[2]), key, 9, tone=lambda f: 1 if f.normal.y > .5 else 0))
    for y in (.28, .57):
        held(c(r, .325 * k, .05 * k, (at[0], at[1] + y * k, at[2]), key.split()[-1], 9, caps=True))


@thing("Wild_Treehouse", (8.85, 9.03, 8.27), 3450, centre=False)
def treehouse(r):
    """Somebody from the crew did not want to sleep on wet ground. Below it is his living room, the ladder is pulled up."""
    limb(r, [(0, -.05, 0), (.05, 1.4, 0), (-.05, 3.4, .05), (0, 5.4, 0)], [1.0, .62, .55, .45], "trunk trunk_d", 8, tone=two)
    buttress(r, 5, .62, 1.3, 1.45, 8, yaw=.5)
    top = 3.75
    up = group(r, "Roof")
    POST = ((-3.2, -3.2), (3.2, -3.2), (3.2, 3.2), (-3.2, 3.2))
    for i, (x, z) in enumerate(POST):
        limb(r, [(x * 1.06, -.05, z * 1.06), (x, 1.9, z), (x * .98, top - .1, z * .98)], [.19, .15, .14], "trunk_d trunk", 6, tone=two)
        held(limb(r, [(x, 2.35, z), (x * .62, top - .14, z * .62)], .09, "wood_d", 4))
        for h in (.32, .4):
            held(c(r, .185, .05, (x * 1.035, h * 2.4, z * 1.035), "rope", 6))
        col(r, "Post_%d" % i, (.4, 3.4, .4), (x * 1.03, 1.7, z * 1.03))
    col(r, "Trunk", (1.5, 3.4, 1.5), (0, 1.7, 0))
    # platform: beams, planks of uneven length
    for x in (-3.2, 3.2):
        held(bx(up, (.2, .22, 7.4), (x, top - .02, 0), "wood_d"))
    for z in (-3.0, 0, 3.0):
        held(bx(up, (7.2, .18, .2), (0, top - .05, z), "wood_d"))
    g = random.Random(4)
    n = 15
    for i in range(n):
        x = -3.7 + 7.4 * (i + .5) / n
        a, b_ = g.uniform(3.45, 3.95), g.uniform(3.45, 3.95)
        held(bx(up, (7.4 / n - .03, .1, a + b_), (x, top + .14 + .008 * (i % 2), (b_ - a) / 2), ("wood", "wood_l", "wood_d")[(i * 2 + i // 4) % 3]))
    y = top + .19
    # railing of rope on two sides
    P = [(-3.55, 3.55), (-3.55, 1.2), (-3.55, -1.2), (-3.55, -3.55), (-1.2, -3.55), (1.2, -3.55), (3.55, -3.55)]
    for x, z in P:
        held(limb(up, [(x, y - .1, z), (x + .03, y + 1.0, z)], .07, "wood_d", 5))
    for (x0, z0), (x1, z1) in zip(P, P[1:]):
        for h in (.5, .92):
            held(limb(up, [(x0, y + h, z0), ((x0 + x1) / 2, y + h - .12, (z0 + z1) / 2), (x1, y + h, z1)], .035, "rope", 3))
    # hut: ship's planks and a cabin door, half around the trunk
    hx, hz, hw, hd, hh = .75, .75, 4.3, 4.3, 1.85
    held(b(up, (hw, hh, hd), (hx, y + hh / 2, hz), "wood_d", bevel=0))
    for i in range(9):
        for side in (0, 1):
            q = -hw / 2 + hw * (i + .5) / 9
            k = ("wood", "wood_l", "teal", "wood", "cream", "wood_l", "wood", "hull", "wood")[(i + 4 * side) % 9]
            hh2 = hh - .06 * (i % 3)
            if side == 0:
                held(bx(up, (hw / 9 - .04, hh2, .08), (hx + q, y + hh2 / 2, hz - hd / 2 - .03), k))
            else:
                held(bx(up, (.08, hh2, hd / 9 - .04), (hx - hw / 2 - .03, y + hh2 / 2, hz + q), k))
    fz, fx = hz - hd / 2 - .1, hx - hw / 2 - .1
    held(b(up, (.95, 1.6, .08), (hx - .7, y + .82, fz), "hull_w", bevel=0))
    held(c(up, .24, .06, (hx - .7, y + 1.15, fz - .05), "brass", 8, "z"))
    held(c(up, .17, .08, (hx - .7, y + 1.15, fz - .05), "glow_window", 8, "z"))
    held(b(up, (.95, .7, .08), (hx + 1.05, y + 1.1, fz), "white", bevel=0))
    held(bx(up, (.78, .54, .1), (hx + 1.05, y + 1.1, fz - .01), "glow_window"))
    held(bx(up, (.06, .54, .13), (hx + 1.05, y + 1.1, fz - .01), "white"))
    held(bx(up, (.1, .7, 1.0), (fx, y + 1.1, hz - .3), "white"))
    held(bx(up, (.12, .54, .82), (fx - .01, y + 1.1, hz - .3), "glass_d"))
    # roof of palm leaves, in three skirts
    f = Foliage(6)
    ry = y + hh
    held(rev(up, [(0, 2.9), (1.35, .55), (1.5, 0)], (hx, ry - .08, hz), "trunk_d", 4, rot=(0, 45, 0)))
    for R, h, n_, L in ((2.15, .28, 16, 1.5), (1.25, .85, 11, 1.4), (.35, 1.32, 7, 1.25)):
        for i in range(n_):
            a = TAU * (i + .25 * (n_ % 2)) / n_
            k = 1 + .12 * abs(math.sin(2 * a))
            f.leaf((hx + math.cos(a) * R * k, ry + h, hz + math.sin(a) * R * k), a, -.25, -.95, L, .46, KITE, ((1, 2, 0), (1, 1, 0), (2, 2, 1))[(i * 2 + n_) % 3])
    f.emit(up, "wood_d straw canvas_d")
    # the tree goes on above the hut
    limb(up, [(0, top, 0), (-.9, 6.0, .7), (-2.3, 7.1, 2.0)], [.42, .3, .16], "trunk trunk_d", 5, tone=two)
    q = Foliage(7)
    pad(up, q, (-2.5, 7.35, 2.3), 2.1, .9, 8, 31)
    pad(up, q, (2.3, 7.85, 2.2), 2.25, .85, 9, 32, .4)
    limb(up, [(.2, 5.2, .2), (1.6, 6.9, 1.6), (2.3, 7.7, 2.2)], [.34, .24, .14], "trunk trunk_d", 5, tone=two)
    q.emit(up)
    # pulled up rope ladder, washing line with a signal flag, lantern
    for s_ in (-.22, .22):
        held(limb(up, [(-2.0 + s_, y + .05, -3.75), (-2.0 + s_, y - .95, -3.8)], .03, "rope", 3))
    for k in range(4):
        held(bx(up, (.56, .05, .07), (-2.0, y - .1 - .25 * k, -3.8), "wood_l"))
    lamp_ = group(r, "Light_Lantern")
    for x, z, h in ((-1.9, -1.4, 2.75), (1.7, 1.9, 2.85)):
        held(limb(r, [(x, top, z), (x, h, z)], .02, "iron", 3))
        held(c(lamp_, .12, .26, (x, h - .16, z), "glow_amber", 6))
        held(c(r, .17, .07, (x, h, z), "iron", 6, r2=.05))
        held(c(r, .14, .05, (x, h - .31, z), "iron", 6))
    # living room below: hammock, table from a cable drum, crates as a shelf
    a0, a1 = Vector((3.2, 1.75, -3.1)), Vector((3.2, 1.75, 3.1))
    K = 6
    V = []
    for k in range(K + 1):
        t = k / K
        p = a0.lerp(a1, .12 + .76 * t) - Vector((0, 3.4 * t * (1 - t) * .9 + .15, 0))
        w = .42 * math.sin(math.pi * (.12 + .76 * t))
        V += [(p.x - w, p.y + .12, p.z), (p.x, p.y, p.z), (p.x + w, p.y + .12, p.z)]
    F = [[3 * k + j, 3 * k + j + 1, 3 * k + j + 4, 3 * k + j + 3] for k in range(K) for j in range(2)]
    shell(r, V, F, "red white", [(i // 2) % 2 for i in range(len(F))], up=True)
    shell(r, [(x, y_ - .025, z) for x, y_, z in V], F, "red_d", up=(0, -1, 0))
    for e, p in ((0, a0), (K, a1)):
        for j in (0, 2):
            held(limb(r, [V[3 * e + j], tuple(p)], .025, "rope", 3))
    tx, tz = -1.9, -1.4
    held(c(r, .62, .08, (tx, .66, tz), "wood_l", 10))
    held(c(r, .24, .6, (tx, .34, tz), "wood_d", 8))
    held(c(r, .55, .08, (tx, .045, tz), "wood", 10))
    held(c(r, .11, .03, (tx - .2, .715, tz - .15), "white", 8))
    held(limb(r, [(tx - .3, .75, tz - .12), (tx - .2, .8, tz - .2), (tx - .08, .75, tz - .15)], [.02, .045, .015], "banana", 4))
    held(c(r, .05, .24, (tx + .2, .82, tz + .1), "green", 6, r2=.035))
    held(bx(r, (.3, .03, .22), (tx + .12, .715, tz - .28), "paper", rot_y=20))
    for x, z in ((-2.85, -1.2), (-1.5, -2.5)):
        held(c(r, .22, .42, (x, .21, z), "trunk", 7, r2=.2))
        held(c(r, .2, .05, (x, .44, z), "leaf_l", 7))
    for i, (x, h) in enumerate(((-1.35, 0), (-.45, 0), (-.9, .56))):
        crate(r, (x, h, 2.95), .86, 4 * (i - 1), lid=i < 2, n=3)
    held(c(r, .13, .3, (.38, .15, 2.9), "teal", 7))
    drum(r, (1.4, 0, 2.7))
    col(r, "Hammock", (.7, 1.2, 4.6), (3.2, .6, 0))
    col(r, "Table", (1.2, .75, 1.2), (tx, .37, tz))
    col(r, "Shelf", (2.0, 1.1, .8), (-.8, .55, 2.95))
    col(r, "Drum", (.6, .85, .6), (1.4, .42, 2.7))
    NOTES["Wild_Treehouse"] = "Open on all sides, walkable below. Roof: platform, hut and crown, hide it while the player is under it. Nobody can climb up."


@thing("Wild_RopeBridge_8", (3.3, 1.46, 8.19), 900)
def rope_bridge(r):
    """Along z. Lies almost on the ground (12 cm), swings only in the imagination."""
    g = random.Random(3)
    n = 21
    for i in range(n):
        z = -3.75 + 7.5 * i / (n - 1)
        if i in (6, 13):
            held(bx(r, (1.1, .06, .27), (-.5 if i == 6 else .5, .075, z), "wood_d", rot_y=9 if i == 6 else -8))
            continue
        held(bx(r, (2.1 + g.uniform(-.12, .1), .07, .3), (g.uniform(-.04, .04), .085, z), ("wood", "wood_l", "wood_d")[(i * 2 + i // 5) % 3], rot_y=g.uniform(-3, 3)))
    for sg in (-1, 1):
        held(limb(r, [(sg * .8, .04, -3.8), (sg * .8, .04, 3.8)], .035, "rope_d", 4))
        for z in (-3.75, 3.75):
            limb(r, [(sg * 1.2, -.05, z), (sg * 1.18, .8, z), (sg * 1.22, 1.45, z)], [.13, .11, .1], "trunk trunk_d", 6, tone=two)
            held(c(r, .14, .12, (sg * 1.2, 1.12, z), "rope", 6))
        pts = lambda h, sag: [(sg * 1.2, h - sag * (1 - (2 * k / 6 - 1) ** 2), -3.75 + 7.5 * k / 6) for k in range(7)]
        held(limb(r, pts(1.15, .28), .04, "rope", 4))
        held(limb(r, pts(.66, .2), .03, "rope", 3))
        for k in range(1, 6):
            p = pts(1.15, .28)[k]
            held(limb(r, [p, (sg * 1.02, .09, p[2])], .025, "rope_d", 3))
        col(r, "Rail_" + ("L" if sg < 0 else "R"), (.2, 1.1, 7.8), (sg * 1.2, .55, 0))
    f = Foliage(4)
    for x, z in ((-1.2, -3.75), (1.2, 3.75), (1.22, -3.7)):
        for k in range(4):
            f.leaf((x, 1.3 - .3 * k, z), k * 2.2 + x + z, .3, -1.1, .55, .2, KITE, ((1, 2, 0), (1, 1, 0))[k % 2])
    f.emit(r)
    NOTES["Wild_RopeBridge_8"] = "Along z, free width 2.1 m, deck 0.12 m high without collision. Wild_Brook_8 fits below it (water at 0.03 m)."


@thing("Wild_Brook_8", (8, 0.37, 5.1), 650)
def brook(r):
    """Piece of a shallow brook along x, the ends fit together."""
    g = random.Random(6)
    nx = 8
    V, F, T = [], [], []
    for i in range(nx + 1):
        x = -4 + 8 * i / nx
        e = 0 if i in (0, nx) else 1
        for k, w in enumerate((-1.75, -1.2, -.35, .5, 1.25, 1.75)):
            V.append((x + e * (g.uniform(-.3, .3) if 0 < k < 5 else 0), .03, w + e * g.uniform(-.18, .18)))
    for i in range(nx):
        for k in range(5):
            a = i * 6 + k
            F.append([a, a + 1, a + 7, a + 6])
            T.append(0 if k in (0, 4) else (2 if (i * 5 + k * 3) % 7 == 0 else 1))
    shell(r, V, F, "teal_d teal teal_l", T, up=True)
    for sg in (-1, 1):          # wet bank
        a = 0 if sg < 0 else 5
        B = [V[i * 6 + a] for i in range(nx + 1)]
        O = [(p[0], 0.0, sg * (2.05 + (g.uniform(-.1, .1) if 0 < i < nx else 0))) for i, p in enumerate(B)]
        shell(r, B + O, [[i, i + 1, nx + 2 + i, nx + 1 + i] for i in range(nx)], "soil_d mud", [i % 2 for i in range(nx)], up=True)
    for i in range(12):
        sg = 1 if i % 2 else -1
        x = -3.6 + 7.2 * i / 11
        if abs(x) < 1.4:
            continue
        w = g.uniform(.3, .6)
        stone(r, (x, 0, sg * 1.85), (w * 1.2, w * .6, w), 20 + i, 5, "concrete_d concrete_w moss")
    for x, z in ((-2.4, .5), (1.9, -.4), (2.7, .8)):
        stone(r, (x, 0, z), (.42, .26, .36), int(x * 9 + 50), 5, "concrete_d concrete_w concrete")
        shell(r, [(x + .1, .045, z - .3), (x + .75, .045, z - .06), (x + .1, .045, z + .3), (x + .3, .045, z)], [[0, 1, 3], [3, 1, 2]], "ice", up=True)
    f = Foliage(5)
    for x, z in ((-3.1, -1.9), (-1.9, 1.95), (2.3, 1.95), (3.3, -1.9)):
        f.rosette((x, .02, z), 5, .75, .2, 1.1, -.3, BLADE, x, 0)
    f.emit(r)
    NOTES["Wild_Brook_8"] = "Not in the plan: the brook for Wild_RopeBridge_8. Along x, ankle deep, water at 0.03 m, no collision. Ends fit together."


@thing("Wild_Pond", (7.47, 1.18, 5.78), 1550, mid=True)
def pond(r):
    """Giant water lilies: a child could sit on them. One frog does."""
    n = 14
    g = random.Random(2)
    E = [polar(1, TAU * i / n) for i in range(n)]
    A = [(x * 2.95 * g.uniform(.93, 1.05), .05, z * 2.45 * g.uniform(.93, 1.05)) for x, _, z in E]
    B = [(x * .62, .05, z * .62) for x, _, z in A]
    V = [(0, .05, 0)] + B + A
    F = [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)] + [[1 + i, 1 + (i + 1) % n, 1 + n + (i + 1) % n, 1 + n + i] for i in range(n)]
    shell(r, V, F, "teal_d teal", [0] * n + [1 if i % 3 else 0 for i in range(n)], up=True)
    for i in range(n):
        x, _, z = A[i]
        a = TAU * i / n
        w = g.uniform(.5, .95)
        stone(r, (x * 1.07, 0, z * 1.07), (w * 1.1, w * (.5 if 7 < i < 13 else .75), w), 60 + i, 5, "concrete_d concrete_w " + ("moss" if i % 3 else "concrete"))
    for x, z, R, a in ((-.9, -.7, .85, .5), (.95, .3, .95, 2.4), (-.7, 1.0, .6, 4.1), (.75, -1.3, .55, 5.6)):
        m_ = 10
        rim = [(x + math.cos(a + .25 + (TAU - .5) * k / (m_ - 1)) * R, z + math.sin(a + .25 + (TAU - .5) * k / (m_ - 1)) * R) for k in range(m_)]
        V = [(x, .1, z)] + [(p, .1, q) for p, q in rim] + [(x + (p - x) * 1.07, .2, z + (q - z) * 1.07) for p, q in rim]
        F = [[0, 1 + k, 2 + k] for k in range(m_ - 1)] + [[1 + k, 2 + k, 2 + m_ + k, 1 + m_ + k] for k in range(m_ - 1)]
        shell(r, V, F, "leaf leaf_l moss", [k % 2 for k in range(m_ - 1)] + [2] * (m_ - 1), up=True)
        shell(r, [(p, .055, q) for p, q in rim] + V[1 + m_:], [[k, k + 1, m_ + k + 1, m_ + k] for k in range(m_ - 1)], "hibiscus", up=None).data.flip_normals()
    q = Foliage(3)
    for x, z, k in ((.2, -.25, 1.0), (-1.75, .45, .8), (1.75, -.75, .7)):
        q.rosette((x, .08, z), 7, .55 * k, .17 * k, .7, .1, KITE, 0, 0, tones=(0, 1, 0))
        q.rosette((x, .1, z), 5, .42 * k, .14 * k, 1.2, .7, KITE, .4, 0, tones=(1, 1, 0))
        held(c(r, .08 * k, .16 * k, (x, .22 * k, z), "banana", 6))
    q.emit(r, "blossom_d blossom")
    # frog
    fx, fz = 1.05, .15
    blob(r, (.17, .12, .2), (fx, .23, fz), "leaf_d leaf_l leaf_l", 3, .04, 1)
    for sg in (-1, 1):
        held(bev.blob("p", (.05, .05, .05), (fx + sg * .08, .35, fz - .12), ms("banana"), r, subdiv=1, jit=0))
        held(bx(r, (.09, .06, .2), (fx + sg * .17, .15, fz + .05), "leaf", rot_y=sg * 25))
    f = Foliage(8)
    for x, z in ((-2.4, 1.7), (2.2, 1.85), (2.9, .7), (-3.0, .5)):
        for k in range(4):
            f.leaf((x, 0, z), k * TAU / 4 + x, 1.45 - .12 * k, .75 - .3 * k, 1.35, .11, LANCE, ((1, 2, 0), (1, 1, 0))[k % 2])
    f.rosette((2.8, .1, -1.5), 6, .95, .25, .9, -.6, KITE)
    f.emit(r)
    col(r, "Pond", (5.4, .5, 3.6), (0, .25, 0))
    col(r, "Pond_B", (3.4, .5, 5.2), (0, .25, 0))
    NOTES["Wild_Pond"] = "Deep: nobody walks in, people shoot over it."


def can(r, at, k, key, rot=None):
    held(c(r, .16 * k, .4 * k, at, key, 7, tone=lambda f: 1 if abs(f.normal.y) > .5 else 0, **({"rot": rot} if rot else {})))


@thing("Wild_Idol", (3.41, 3.65, 2.79), 1950)
def idol(r):
    """The Mungo of tins: banana crates for bones, cans for flesh, headlights for eyes. Somebody brings it fresh fruit."""
    lab = ("fish_d steel_l", "red steel_l", "banana steel_l", "teal steel_l", "salmon steel_l")
    for i, (x, z, a) in enumerate(((-.62, .1, 4), (.62, .1, -5))):
        crate(r, (x, 0, z), 1.0, a, lid=True)
    held(b(r, (2.3, .14, 1.25), (0, .73, .1), "wood_d wood wood_l", bevel=0))
    held(c(r, .62, 1.25, (0, 1.4, .15), "wood_d", 8, r2=.5))
    for j, (y, R) in enumerate(((1.0, .64), (1.42, .68), (1.84, .6))):
        for i in range(9):
            a = TAU * (i + .5 * (j % 2)) / 9
            if math.sin(a) < .75:
                can(r, (math.cos(a) * R, y, .15 + math.sin(a) * R), 1.0, lab[(i * 2 + j) % 5])
    held(c(r, .55, .1, (0, 2.1, .15), "wood_d", 8))
    for sg in (-1, 1):          # arms: cans on a rope, hands on the belly
        P = [Vector((sg * .75, 1.95, .1)), Vector((sg * 1.12, 1.62, -.08)), Vector((sg * 1.1, 1.2, -.4)), Vector((sg * .72, 1.08, -.68))]
        held(limb(r, [tuple(p) for p in P], .05, "rope", 4))
        for p, q, k in ((P[0], P[1], 0), (P[1], P[2], 1), (P[2], P[3], 2)):
            u = (q - p).normalized()
            for e in (.28, .82) if k < 2 else (.4,):
                e_ = p.lerp(q, e)
                held(limb(r, [tuple(e_ - u * .1), tuple(e_ + u * .1)], .15, lab[(k * 2 + int(e * 4)) % 5], 7))
        held(bev.blob("p", (.18, .14, .16), (sg * .6, 1.05, -.74), ms("wood_d wood wood_l"), r, seed=3, subdiv=1))
    # head: a crate turned over, the carved snout in front
    q = grp("p", r, (0, 2.12, .05), rot=(8, 0, 0))
    held(b(q, (1.15, .8, .85), (0, .42, .05), "wood_d wood wood_l", bevel=0))
    for y in (.15, .42, .69):
        held(bx(q, (1.2, .2, .9), (0, y, .05), "wood" if y != .42 else "wood_l"))
    held(prism(q, [(-.38, .08), (-1.0, .14), (-1.05, .3), (-.38, .66)], (.36, .2, .08, .66), (0, 0, 0), "rust"))
    held(b(q, (.26, .16, .14), (0, .31, -1.02), "black", bevel=0))
    for i in range(5):
        held(c(q, .035, .13, (-.2 + .1 * i, .08, -.9 + .02 * abs(i - 2)), "bone", 4, r2=0, rot=(180, 0, 0)))
    eyes = group(r, "Light_Eyes")
    for sg in (-1, 1):
        held(c(q, .2, .1, (sg * .36, .56, -.42), "steel", 8, "z"))
        e = grp("p", eyes, (0, 2.12, .05), rot=(8, 0, 0))
        held(c(e, .15, .08, (sg * .36, .56, -.47), "glow_amber", 8, "z"))
        held(bx(q, (.05, .24, .04), (sg * .36, .56, -.52), "black"))
        held(prism(q, [(-.1, 0), (.12, 0), (.02, .34)], .17, (sg * .45, .82, -.1), "rust_d"))
        held(bx(q, (.34, .07, .1), (sg * .36, .8, -.44), "rust_d", rot=(0, 0, sg * 14)))
    f = Foliage(4)
    for i in range(11):         # mane
        a = math.pi * i / 10
        f.leaf((math.cos(a) * .55, 2.55 + math.sin(a) * .35, .25), 1.57 + (a - 1.57) * -.8, .2 + 1.1 * math.sin(a), -.3 + .6 * math.sin(a), 1.0, .2, LANCE, ((1, 2, 0), (1, 1, 0))[i % 2])
    for i in range(5):
        f.leaf((-.4 + .2 * i, 2.95, .0), 1.57 - (i - 2) * .55, 1.45, .6, .85, .15, LANCE, ((2, 2, 1), (1, 2, 0))[i % 2])
    f.rosette((-1.15, .05, .75), 5, .8, .2, 1.0, -.4, KITE)
    f.rosette((1.2, .05, .6), 5, .75, .2, 1.0, -.4, KITE, .5)
    f.emit(r)
    # offerings
    held(rev(r, [(0, .16), (.16, .36), (.12, .3), (.06, 0)], (0, 0, -.95), "brass wood_d", 9, tone=lambda k, i: 1 if k > 1 else 0))
    for i in range(3):
        held(limb(r, [(-.2 + .08 * i, .14, -1.02 + .07 * i), (.0, .3 + .02 * i, -1.02 + .07 * i), (.22, .16, -.98 + .06 * i)], [.02, .06, .02], "banana", 4))
    lit = group(r, "Light_Candles")
    for x, z, h in ((-.65, -.85, .3), (-.88, -.7, .2), (.62, -.88, .24), (.84, -.74, .36), (.42, -1.05, .14)):
        held(c(r, .06, h, (x, h / 2, z), "cream", 6))
        held(c(lit, .035, .11, (x, h + .05, z), "glow_amber", 4, r2=0))
    col(r, "Idol", (2.3, 2.9, 1.6), (0, 1.45, .1))
    NOTES["Wild_Idol"] = "Looks to -z. Light_Eyes, Light_Candles."


def hand_(r, at, a, k, n=5, tilt=0.0, green=False):
    """One hand of bananas, lying on its tips. tilt < 0: the tips point down."""
    q = grp("p", r, at, rot=(tilt, a, 0))
    for i in range(n):
        x = (i - (n - 1) / 2) * .17 * k
        held(limb(q, [(x * .35, .05 * k, .22 * k), (x * 1.1, .15 * k, -.06 * k), (x * 1.35, .03 * k, -.36 * k)], [.05 * k, .105 * k, .05 * k],
                  "leaf_l moss" if green else "banana banana_d", 4, yaw=.2 * i, tone=lambda s_, j: 1 if j == 3 or s_ == 0 and j == 1 else 0))
    held(bx(q, (.16 * k, .1 * k, .12 * k), (0, .04 * k, .26 * k), "trunk"))


@thing("Wild_BananaPile", (3.51, 1.37, 3.48), 1500)
def banana_pile(r):
    """More than anybody can eat."""
    heap(r, 1.35, .95, "banana banana_d banana", 5, n=11, rings=3, rough=.12, peak=1.6)
    g = random.Random(6)
    for i in range(16):
        a = i * 2.4
        R = 1.36 * math.sqrt((i + .5) / 16)
        y = max(.02, .98 * (1 - (R / 1.42) ** 1.7))
        hand_(r, polar(R * .93, a, y + .03), math.degrees(-a) - 90 + g.uniform(-40, 40), g.uniform(1.4, 1.75), 3, -26 * R, green=i in (5, 10, 14))
    crate(r, (-1.15, 0, -.95), .85, 25, n=3)
    crate(r, (1.2, .0, -.75), .8, -30, lid=True)
    col(r, "Pile", (2.2, 1.0, 2.2), (0, .5, .1))
    col(r, "Crates", (3.0, .6, .8), (0, .3, -.85))


@thing("Wild_Kitchen", (6.73, 3.45, 3.64), 2000, mid=True)
def kitchen(r):
    """The cook never stopped cooking: the ship's stove on bricks, a hatch cover as table, pans on an oar, spices in a row."""
    # stove from the galley
    for x in (-1.95, -.95):
        for z in (.75, 1.35):
            held(b(r, (.24, .24, .2), (x, .12, z), "coral_d hull coral", bevel=0))
    held(b(r, (1.5, .72, .95), (-1.45, .6, 1.05), "hull_k steel_d iron", bevel=.03))
    held(bx(r, (1.6, .07, 1.05), (-1.45, .985, 1.05), "steel"))
    held(bx(r, (.55, .36, .05), (-1.75, .6, .56), "iron"))
    held(bx(r, (.36, .05, .06), (-1.75, .68, .51), "brass"))
    lit = group(r, "Light_Fire")
    held(bx(lit, (.5, .3, .05), (-1.1, .55, .56), "glow_amber"))
    for k in range(3):
        held(bx(r, (.04, .32, .05), (-1.27 + .17 * k, .55, .53), "iron"))
    held(limb(r, [(-1.0, .98, 1.35), (-1.0, 2.3, 1.38), (-.95, 3.35, 1.4)], [.13, .12, .12], "steel_d rust", 7, tone=lambda k, i: 1 if (i + k) % 4 == 0 else 0))
    held(c(r, .24, .1, (-.95, 3.4, 1.4), "iron", 7, r2=.05))
    # big pot with soup and ladle
    held(rev(r, [(0, .3), (.42, .36), (.45, .4), (.4, .33), (.33, 0)], (-1.75, 1.02, 1.0), "steel steel_l orange", 10, tone=lambda k, i: 2 if k == 3 else (1 if k in (1, 2) else 0)))
    held(limb(r, [(-1.72, 1.35, .95), (-1.5, 1.85, .8)], .025, "wood_l", 4))
    for i in range(4):
        held(bx(r, (.1, .05, .1), (-1.75 + .17 * math.cos(i * 1.7), 1.37, 1.0 + .17 * math.sin(i * 1.7)), ("leaf_l", "poppy", "banana", "cream")[i], rot_y=i * 30))
    held(c(r, .24, .09, (-1.05, 1.06, .85), "iron", 9, r2=.27))
    held(c(r, .1, .03, (-1.08, 1.115, .83), "white", 7))
    held(c(r, .05, .04, (-1.08, 1.13, .83), "banana", 6))
    held(bx(r, (.07, .04, .45), (-.95, 1.08, .42), "iron", rot_y=-15))
    # table: hatch cover on two crates
    for x in (.55, 1.95):
        crate(r, (x, 0, .55), .8, 90, lid=True)
    for i in range(4):
        held(bx(r, (2.3, .09, .21), (1.25, .6, .22 + .22 * i), ("wood_l", "wood")[i % 2]))
    for x in (.35, 2.15):
        held(bx(r, (.1, .1, .95), (x, .59, .55), "iron"))
    ty = .645
    held(b(r, (.6, .06, .4), (.75, ty + .03, .5), "canvas", bevel=0, rot_y=10))
    held(limb(r, [(.52, ty + .1, .45), (.72, ty + .13, .52), (.98, ty + .1, .56)], [.02, .1, .02], "salmon fish", 5, tone=lambda k, i: i % 2))
    held(bx(r, (.03, .2, .3), (.98, ty + .16, .42), "steel_l", rot=(0, 25, 6)))
    held(bx(r, (.05, .06, .2), (1.07, ty + .24, .2), "wood_d", rot=(0, 25, 6)))
    for i, (x, z, k, key) in enumerate(((1.4, .72, .17, "leaf leaf_l moss"), (1.62, .4, .11, "orange orange banana"), (1.45, .35, .1, "poppy poppy coral"), (1.72, .66, .12, "coconut coconut trunk"))):
        held(blob(r, (k, k * .95, k), (x, ty + k * .85, z), key, i, .03, 1))
    held(limb(r, [(1.85, ty + .05, .4), (2.02, ty + .11, .52), (2.0, ty + .05, .7)], [.02, .07, .02], "banana", 4))
    held(limb(r, [(1.95, ty + .05, .36), (2.12, ty + .11, .5), (2.1, ty + .05, .68)], [.02, .07, .02], "banana banana_d", 4, tone=two))
    # oar with pans between two posts
    for x in (-.35, 2.55):
        limb(r, [(x, -.05, 1.45), (x + .05, 1.5, 1.45), (x, 2.66, 1.45)], [.1, .08, .07], "trunk trunk_d", 5, tone=two)
        limb(r, [(x, -.05, -1.35), (x - .03, 1.2, -1.35), (x, 2.17, -1.35)], [.09, .07, .06], "trunk trunk_d", 5, tone=two)
    held(limb(r, [(-.6, 2.0, 1.38), (2.8, 2.0, 1.38)], .04, "wood_l", 5))
    held(bx(r, (.55, .26, .05), (-.75, 2.0, 1.38), "wood_l"))
    for i, (x, R, key) in enumerate(((.15, .2, "iron"), (.65, .15, "brass"), (1.15, .23, "iron"), (1.65, .14, "brass"), (2.1, .18, "steel"))):
        y = 1.97 - .28 - R
        held(limb(r, [(x, 2.03, 1.33), (x, y + R * .8, 1.33)], .022, key, 4))
        held(c(r, R, .07, (x, y, 1.32), key, 9, rot=(90, 0, 0)))
        held(c(r, R * .78, .02, (x, y, 1.275), "char" if key != "brass" else "banana_d", 9, rot=(90, 0, 0)))
    # spice shelf
    held(bx(r, (1.3, .05, .2), (1.7, 1.12, 1.4), "wood"))
    held(bx(r, (.05, .5, .18), (1.12, .9, 1.42), "wood_d"))
    held(bx(r, (.05, 1.1, .18), (2.33, .58, 1.42), "wood_d"))
    for i in range(6):
        held(c(r, .06, .15, (1.2 + .19 * i, 1.22, 1.38), ("red", "leaf", "banana", "cream", "orange", "teal")[i], 6))
    # awning: sail and banana leaves
    top = group(r, "Roof")
    V = []
    for i in range(5):
        x = -.6 + 3.4 * i / 4
        for z, y in ((-1.55, 2.28), (0, 2.42 - .1 * (i % 2)), (1.65, 2.82)):
            V.append((x, y - (.1 if i in (1, 3) else .16 if i == 2 else 0), z))
    F = [[3 * i + j, 3 * i + j + 1, 3 * i + j + 4, 3 * i + j + 3] for i in range(4) for j in range(2)]
    shell(top, V, F, "canvas cream hull", [0, 1, 1, 0, 0, 1, 2, 0], up=True)
    shell(top, [(x, y - .03, z) for x, y, z in V], F, "canvas_d", up=(0, -1, 0))
    f = Foliage(3)
    for i, (x, z, a) in enumerate(((-.2, .4, 4.2), (.5, 1.2, 4.4), (1.5, 1.2, 4.9), (2.3, .7, 5.6), (2.35, -.2, 4.9))):
        f.leaf((x, 2.62 + .1 * (z > .5), z), a, .15, -.45, 1.7, .36, PADDLE, ((1, 2, 0), (2, 2, 1))[i % 2])
    f.emit(top)
    # perch of Captain Peanut, stool, sack of rice, chalk board
    limb(r, [(-2.35, -.05, -.7), (-2.35, 1.35, -.7)], [.06, .04], "wood_d", 5)
    held(limb(r, [(-2.6, 1.36, -.72), (-2.1, 1.36, -.68)], .035, "wood_l", 5))
    held(c(r, .07, .1, (-2.62, 1.3, -.72), "brass", 6, r2=.09))
    held(c(r, .26, .02, (-2.35, .012, -.7), "bone", 7))
    held(c(r, .22, .45, (.1, .225, -.75), "trunk", 7, r2=.24))
    held(c(r, .2, .05, (.1, .47, -.75), "wood_l", 7))
    held(blob(r, (.32, .36, .27), (2.45, .28, -.75), "canvas_d canvas cream", 4, .06, 1, low=-.2))
    held(c(r, .1, .14, (2.45, .64, -.75), "canvas", 6, r2=.16))
    q = grp("p", r, (1.35, 0, -1.1), rot=(12, -8, 0))
    held(bx(q, (.75, .95, .05), (0, .5, 0), "wood_d"))
    held(bx(q, (.65, .8, .05), (0, .52, -.02), "char"))
    for i, w in enumerate((.42, .5, .3, .46)):
        held(bx(q, (w, .045, .02), (-.02 * i, .8 - .16 * i, -.05), "white" if i else "banana"))
    held(bx(r, (.05, .9, .05), (1.33, .42, -.82), "wood_d", rot=(-20, -8, 0)))
    g = Foliage(5)
    g.rosette((-2.45, .02, 1.2), 6, .75, .24, 1.1, -.4, KITE)
    g.rosette((2.6, .02, 1.35), 5, .6, .18, 1.1, -.4, KITE)
    g.emit(r)
    col(r, "Stove", (1.6, 1.4, 1.1), (-1.45, .7, 1.05))
    col(r, "Table", (2.3, .8, .95), (1.25, .4, .55))
    col(r, "Shelf", (2.9, 1.2, .3), (1.1, .6, 1.42))
    for i, (x, z) in enumerate(((-.35, 1.45), (2.55, 1.45), (-.35, -1.35), (2.55, -1.35))):
        col(r, "Post_%d" % i, (.18, 2.2, .18), (x, 1.1, z))
    col(r, "Sack", (.6, .7, .55), (2.45, .35, -.75))
    col(r, "Board", (.8, .95, .45), (1.35, .47, -1.0))
    NOTES["Wild_Kitchen"] = "Works from -z. Light_Fire: oven door. Roof: the awning. Perch for the parrot at about (-2.55, 1.4, -0.7)."


# The map presses the grove flat, 8 cm become 5.4 mm (HarborBuilder.PlaceLandmark). What lies on one another needs 15 steps of
# the mesh grid (1/1024 m) here, that is one millimetre there: less flickers on a phone.
GROVE_FLOOR, GROVE_TRAIL, GROVE_FEET, GROVE_ROOTS, GROVE_TUFTS, GROVE_LEAVES = ((7 + 15 * i) / 1024 for i in range(6))


def litter(r, seeds):
    """What makes the arena a clearing: trodden trails, his bare feet, a stone spiral, roots, tufts and leaves. All flat, in the tones
    of the ground, nothing yellow (peels are a danger here) and nothing red."""
    g = random.Random(31)
    keys = "soil trunk_d soil_d algae_d leaf_d vine concrete_d concrete_w leaf".split()
    V, F, T = [], [], []

    def flat_(pts, y, key):
        o = len(V)
        V.extend((x, y, z) for x, z in pts)
        F.extend([o, o + i, o + i + 1] for i in range(1, len(pts) - 1))
        T.extend([keys.index(key)] * (len(pts) - 2))

    def blob(x, z, a, b, turn, y, key, n=7, rough=.18):
        c, s_ = math.cos(turn), math.sin(turn)
        q = []
        for i in range(n):
            t = TAU * i / n
            k = 1 + g.uniform(-rough, rough)
            u, v = math.cos(t) * a * k, math.sin(t) * b * k
            q.append((x + u * c - v * s_, z + u * s_ + v * c))
        flat_(q, y, key)

    # a trail he has trodden, once around and across
    side = []
    for i in range(84):
        t = TAU * i / 84
        R = 12.2 + 1.3 * math.sin(3 * t + .6)
        inn, out_ = R - g.uniform(.6, .95), R + g.uniform(.6, .95)
        side.append(((math.cos(t) * inn, math.sin(t) * inn), (math.cos(t) * out_, math.sin(t) * out_)))
    for i in range(84):
        A, B = side[i], side[(i + 1) % 84]
        flat_([A[0], A[1], B[1], B[0]], GROVE_TRAIL, "soil")
    # the spiral of flat stones he sits in
    for i in range(54):
        t = .9 + i * .29
        R = .9 + .235 * t
        blob(math.cos(t) * R, math.sin(t) * R, g.uniform(.13, .2), g.uniform(.09, .14), t + 1.57, GROVE_FEET, g.choice(("concrete_d", "concrete_d", "concrete_w")), 6)
    # bare feet, large ones, five toes
    for i in range(34):
        t = TAU * i / 34
        R = 12.2 + 1.3 * math.sin(3 * t + .6) + (.34 if i % 2 else -.34)
        x, z, h_ = math.cos(t) * R, math.sin(t) * R, t + 1.57
        c, s_ = math.cos(h_), math.sin(h_)
        P = lambda u, v: (x + u * c - v * s_, z + u * s_ + v * c)
        blob(*P(-.2, 0), .15, .12, h_, GROVE_FEET, "trunk_d", 7, .05)
        blob(*P(.1, 0), .24, .17, h_, GROVE_FEET, "trunk_d", 8, .05)
        for k in range(5):
            blob(*P(.4 - abs(k - (1 if i % 2 else 3)) * .035, (k - 2) * .085), .055, .042, h_, GROVE_FEET, "trunk_d", 5, .05)
    # roots that creep in from the rim
    for i in range(22):
        t = TAU * (i + g.uniform(-.3, .3)) / 22
        R, w, last = 19.8, .17, None        # out from under the leaves of the rim
        for k in range(6):
            p = (math.cos(t) * R, math.sin(t) * R)
            n = (-math.sin(t) * w, math.cos(t) * w)
            now = ((p[0] - n[0], p[1] - n[1]), (p[0] + n[0], p[1] + n[1]))
            if last:
                flat_([last[0], last[1], now[1], now[0]], GROVE_ROOTS, "trunk_d")
            last = now
            R -= g.uniform(.6, 1.2)
            t += g.uniform(-.05, .05)
            w *= .72
    # tufts: more of them where the moss is
    for _ in range(170):
        R = 20 * math.sqrt(g.random())
        t = g.uniform(0, TAU)
        if R < 6 or R < 13 and g.random() < .55:
            continue
        x, z = math.cos(t) * R, math.sin(t) * R
        for k in range(5):
            h_ = t + k * TAU / 5 + g.uniform(-.25, .25)
            L_, w = g.uniform(.2, .42), .045
            pick = g.choice(("leaf_d", "leaf_d", "vine"))
            tone = tone if k else pick      # one colour each, the blades overlap
            flat_([(x - math.sin(h_) * w, z + math.cos(h_) * w), (x + math.sin(h_) * w, z - math.cos(h_) * w), (x + math.cos(h_) * L_, z + math.sin(h_) * L_)], GROVE_TUFTS, tone)
    # fallen leaves, blown together in a few places
    lie = []
    heaps = [(g.uniform(-15, 15), g.uniform(-15, 15)) for _ in range(9)]
    for i in range(230):
        if i % 2:
            hx, hz = heaps[i % 9]
            x, z = hx + g.gauss(0, 1.3), hz + g.gauss(0, 1.3)
        else:
            R, t = 19.5 * math.sqrt(g.random()), g.uniform(0, TAU)
            x, z = math.cos(t) * R, math.sin(t) * R
        if math.hypot(x, z) > 19.8:
            continue
        h_, L_ = g.uniform(0, TAU), g.uniform(.17, .34)
        c, s_ = math.cos(h_), math.sin(h_)
        pick = g.choice(("leaf_d", "algae_d", "soil", "vine"))
        # all at one height, so leaves that touch are of one colour
        pick = next((q[3] for q in lie if math.hypot(q[0] - x, q[1] - z) < q[2] + L_), pick)
        lie.append((x, z, L_, pick))
        flat_([(x - c * L_, z - s_ * L_), (x - s_ * L_ * .42, z + c * L_ * .42), (x + c * L_, z + s_ * L_), (x + s_ * L_ * .42, z - c * L_ * .42)], GROVE_LEAVES, pick)
    shell(group(r, "Litter"), V, F, " ".join(keys), T, up=True)


@prop("Wild_Grove", (42, .1, 42), 6000)
def grove(r):
    """Ground of the arena. A mosaic of dark tones, and on it flat and quiet what lies and grows there: every warning can be read."""
    g = random.Random(9)
    radii = (0, 2.4, 5.0, 7.8, 10.8, 13.8, 16.8, 19.4)
    count = (1, 8, 14, 20, 26, 30, 34, 38)
    rings = []
    for k, (R, n) in enumerate(zip(radii, count)):
        rings.append([(0, GROVE_FLOOR, 0)] if k == 0 else [polar(R + g.uniform(-.55, .55), TAU * (i + g.uniform(-.25, .25)) / n, GROVE_FLOOR) for i in range(n)])
    rim = [polar(20.55, TAU * i / 48, GROVE_FLOOR) for i in range(48)]
    rings.append(rim)
    V, F, T = [], [], []
    ofs = []
    for q in rings:
        ofs.append(len(V))
        V += q
    for k in range(len(rings) - 1):
        A, B = rings[k], rings[k + 1]
        na, nb = len(A), len(B)
        i = j = 0
        while i < na or j < nb:          # zip two rings of different count
            ta, tb = (i + 1) / na if na > 1 else 9, (j + 1) / nb
            if j < nb and tb <= ta or i >= na or na == 1 and j < nb:
                F.append([ofs[k] + i % na, ofs[k + 1] + j % nb, ofs[k + 1] + (j + 1) % nb])
                j += 1
            else:
                F.append([ofs[k] + i % na, ofs[k + 1] + j % nb, ofs[k] + (i + 1) % na])
                i += 1
            if na == 1 and j >= nb:
                break
    seeds = []
    for _ in range(60):                  # trodden earth in the middle, moss creeps in from the rim
        x, z = g.uniform(-20, 20), g.uniform(-20, 20)
        green = math.hypot(x, z) + g.uniform(-4, 4) > 14
        seeds.append((x, z, g.choice((2, 2, 3)) if green else g.choice((0, 0, 1))))
    for f in F:                          # calm patches, not a chessboard
        x, z = sum(V[i][0] for i in f) / 3, sum(V[i][2] for i in f) / 3
        T.append(min(seeds, key=lambda s_: (s_[0] - x) ** 2 + (s_[1] - z) ** 2)[2])
    fl = group(r, "Floor")
    shell(fl, V, F, "soil_d trunk_d algae_d leaf_d", T, up=True)
    out = [polar(21, TAU * i / 48) for i in range(48)]
    shell(r, rim + out, [[i, (i + 1) % 48, 48 + (i + 1) % 48, 48 + i] for i in range(48)], "leaf_d algae_d", [i % 2 for i in range(48)], up=True)
    f = Foliage(2)
    for i in range(44):                  # flat leaves on the rim, none reaches over 10 cm
        a = TAU * i / 44 + g.uniform(-.03, .03)
        p = polar(20.35 + g.uniform(-.1, .1), a, .035)
        for k in range(3):
            h = a + 1.57 + (k - 1) * .75 + (math.pi if i % 2 else 0)
            q = min(.62, .62 if k == 1 else .5)
            f.leaf(p, h, .09, -.08, q, .15, BLADE, ((1, 1, 0), (0, 1, 0), (1, 2, 0))[(i + k) % 3], ridge=.2)
    f.emit(r, "leaf_d vine leaf")
    litter(r, seeds)
    NOTES["Wild_Grove"] = "Floor: a plane at 7 mm up to radius 20.5 with flat litter on it up to 0.08 m, no collision. Leaves only on the rim, at most 0.1 m high."


# ================================================================ Bloom: the flowers of the event, fruit

BLOOM = "Scale Anim_Open: (0.22, 1.15, 0.22) is the closed bud, (1, 1, 1) the open flower. "


@prop("Wild_BloomA", (3.78, 1.77, 3.49), 500, centre=False)
def bloom_a(r):
    """Water lily as wide as a car."""
    f = Foliage(1)
    f.rosette((0, .03, 0), 7, 1.75, .5, .5, -.45, KITE, .2, .1)
    f.emit(r)
    held(rev(r, [(-.05, .5), (.35, .34), (.6, .4)], (0, 0, 0), "vine leaf", 7, tone=lambda k, i: i % 2))
    a = pivot(r, "Anim_Open", (0, .55, 0))
    q = Foliage(2)
    q.rosette((0, 0, 0), 8, 1.6, .46, .75, -.05, OVAL, 0, .22, tones=(0, 1, 0), var=.05)
    q.rosette((0, .06, 0), 7, 1.4, .38, 1.15, .6, OVAL, .3, .16, tones=(1, 2, 0), var=.05)
    q.rosette((0, .1, 0), 5, 1.15, .3, 1.45, 1.0, OVAL, .1, .1, tones=(2, 3, 1), var=.05)
    q.emit(a, "pink_d pink blossom blossom_l")
    held(c(a, .2, .5, (0, .25, 0), "glow_amber", 7, r2=.26))
    col(r, "Stem", (.9, .7, .9), (0, .35, 0))
    NOTES["Wild_BloomA"] = BLOOM + "Fruit fly out at (0, 1.2, 0)."


@prop("Wild_BloomB", (3.18, 3.57, 3.11), 500, centre=False)
def bloom_b(r):
    """Trumpet on a neck, higher than a man. It looks to the camera."""
    limb(r, [(.35, -.05, .3), (.5, .9, .42), (.25, 1.9, .2), (-.05, 2.35, -.05)], [.26, .15, .13, .17], "vine leaf", 6, tone=two)
    f = Foliage(3)
    f.rosette((.35, .04, .3), 6, 1.4, .36, .75, -.5, KITE, 0, .1)
    for y, h in ((.95, 1.0), (1.5, 3.6)):
        f.leaf((.45, y, .35), h, .5, -.8, .8, .26, KITE, (1, 2, 0))
    f.emit(r)
    a = grp("p", pivot(r, "Anim_Open", (-.05, 2.3, -.05)), rot=(-38, 45, 0))
    held(rev(a, [(-.1, .16), (.3, .3), (.65, .52), (.66, .44), (.3, .2), (.12, 0)], (0, 0, 0), "orange banana poppy_d", 9, tone=lambda k, i: 2 if k > 2 else i % 2))
    q = Foliage(4)
    q.rosette((0, .6, 0), 9, .85, .3, .75, -.55, OVAL, 0, .46, tones=(1, 2, 0), var=.05)
    q.emit(a, "poppy_d orange banana")
    for i in range(5):
        an = i * TAU / 5
        held(limb(a, [polar(.05, an, .15), polar(.14, an, .75), polar(.26, an, 1.0)], [.025, .025, .06], "glow_amber", 4))
    col(r, "Stem", (.7, 1.8, .7), (.38, .9, .32))
    NOTES["Wild_BloomB"] = "Scale Anim_Open evenly from 0.3 (bud) to 1 (open), its axis is tilted. The neck leans to the camera; fruit fly out at (-0.6, 3.0, -0.6)."


@prop("Wild_BloomC", (3.31, 1.17, 2.95), 650, centre=False)
def bloom_c(r):
    """Low star of violet tongues around a glowing heart."""
    f = Foliage(5)
    f.rosette((0, .02, 0), 6, 1.5, .3, .35, -.35, KITE, .3, .15)
    f.emit(r, "leaf_d vine leaf")
    held(blob(r, (.5, .3, .5), (0, .1, 0), "leaf_d vine leaf", 2, .06, 1))
    a = pivot(r, "Anim_Open", (0, .25, 0))
    q = Foliage(6)
    q.rosette((0, 0, 0), 11, 1.4, .22, .95, -.55, OVAL, 0, .2, tones=(0, 1, 0), var=.08)
    q.rosette((0, .05, 0), 8, 1.0, .19, 1.3, .2, OVAL, .2, .15, tones=(1, 2, 0), var=.06)
    q.emit(a, "violet_d violet orchid")
    held(rev(a, [(-.05, .24), (.22, .3), (.42, .16), (.48, 0)], (0, 0, 0), "glow_jelly", 7))
    for i in range(6):
        an = i * TAU / 6 + .2
        p = polar(.42, an, .85)
        held(limb(a, [polar(.12, an, .3), polar(.3, an, .7), p], .02, "orchid", 3))
        held(bev.blob("p", (.07, .07, .07), p, ms("glow_jelly"), a, subdiv=1, jit=0))
    col(r, "Heart", (.9, .6, .9), (0, .3, 0))
    NOTES["Wild_BloomC"] = BLOOM + "Fruit fly out at (0, 1.0, 0)."


@prop("Wild_Fruit_Mango", (0.52, 0.58, 0.35), 150, centre=False)
def mango(r):
    """Heals. Twice as big as in the shop, it has to be seen."""
    blob(r, (.2, .25, .17), (0, .24, 0), "poppy orange banana", 3, .03, 2)
    held(limb(r, [(.0, .45, 0), (.03, .58, .0)], [.03, .02], "wood_d", 4))
    f = Foliage(1)
    f.leaf((.02, .52, 0), 3.6, .5, -.6, .34, .1, OVAL, (1, 2, 0))
    f.leaf((.02, .52, 0), .6, .4, -.7, .3, .09, OVAL, (1, 2, 0))
    f.emit(r)


@prop("Wild_Fruit_Coconut", (0.54, 0.67, 0.54), 200, centre=False)
def coconut(r):
    """Goes off: a fuse smoulders in one of its eyes."""
    blob(r, (.24, .25, .24), (0, .245, 0), "trunk_d coconut coconut", 5, .05, 2)
    for i, a in enumerate((3.2, 4.6)):
        held(bev.blob("p", (.045, .045, .045), polar(.19, a, .37), ms("black"), r, subdiv=1, jit=0))
    held(limb(r, [polar(.1, 3.9, .44), polar(.17, 3.9, .56), polar(.27, 3.7, .6)], [.028, .022, .02], "rope", 4))
    held(bev.blob("p", (.055, .055, .055), polar(.28, 3.7, .61), ms("glow_red"), group(r, "Light_Fuse"), subdiv=1, jit=0))
    for i in range(6):
        a = i * TAU / 6 + .3
        held(limb(r, [polar(.215, a, .33), polar(.27, a + .1, .25)], [.03, 0], "trunk", 3))


@prop("Wild_Fruit_GoldBanana", (0.56, 0.59, 0.56), 200, centre=False)
def gold_banana(r):
    """Loot: a hand of three, they shine."""
    lit = group(r, "Light_Gold")
    for i, (x, k) in enumerate(((-.14, .9), (0, 1.05), (.14, .92))):
        held(limb(lit if i == 1 else r, [(x * .3, .5 * k, .12), (x * .8, .3 * k, .16), (x * 1.3, .1 * k, .03), (x * 1.5, .06, -.2 * k), (x * 1.55, .1, -.3 * k)], [.03, .075, .09, .07, .02],
                  "glow_amber" if i == 1 else "banana brass", 6, tone=None if i == 1 else lambda k_, j: 1 if j in (0, 3) else 0))
    held(c(r, .07, .12, (0, .53, .11), "brass", 6))


# ================================================================ beach

SHORE = "concrete_d concrete_w concrete_l"


def barnacles(r, spots):
    for i, (x, y, z, k) in enumerate(spots):
        held(c(r, .09 * k, .1 * k, (x, y, z), "bone", 5, r2=.045 * k, rot=(0, i * 40, 0)))


def starfish(r, at, R, a0, key="coral", rot=(0, 0, 0)):
    q = grp("p", r, at, rot=rot)
    V = [(0, .07 * R / .2, 0)] + [polar(R if i % 2 == 0 else R * .42, a0 + TAU * i / 10, 0) for i in range(10)]
    held(mesh(q, V, [[0, 1 + i, 1 + (i + 1) % 10] for i in range(10)] + [list(range(1, 11))], key))


@thing("Wild_Rocks_A", (2.07, 1.22, 1.74), 250)
def rocks_a(r):
    stone(r, (.2, 0, .15), (1.6, 1.15, 1.35), 3, 7, SHORE)
    stone(r, (-.7, 0, -.35), (.8, .5, .75), 5, 6, "algae_d algae concrete_w")
    stone(r, (.45, 0, -.75), (.55, .3, .45), 7, 5, SHORE)
    starfish(r, (-.68, .5, -.42), .17, .4, rot=(-8, 0, 6))
    barnacles(r, ((-.12, .1, -.62, 1), (.05, .08, -.7, .8), (-.95, .05, -.75, .9), (.9, .06, -.45, .9)))
    col(r, "Rock", (1.5, 1.0, 1.25), (.2, .5, .1))


@thing("Wild_Rocks_B", (3.42, 1.85, 2.48), 350)
def rocks_b(r):
    """Two that hold a tide pool between them."""
    stone(r, (.85, 0, .45), (1.7, 1.75, 1.6), 11, 7, SHORE, lean=(.1, .1))
    stone(r, (-.9, 0, .5), (1.5, 1.1, 1.3), 12, 7, SHORE)
    stone(r, (-1.1, 0, -.7), (.8, .4, .7), 13, 6, "algae_d algae concrete_w")
    stone(r, (.85, 0, -.8), (.9, .5, .7), 14, 6, "algae_d algae concrete_w")
    P = [polar(1, TAU * i / 8) for i in range(8)]
    shell(r, [(-.1 + x * .75, .12, -.45 + z * .55) for x, _, z in P], [list(range(8))], "teal_l", up=True)
    shell(r, [(-.1 + x * .75, .12, -.45 + z * .55) for x, _, z in P] + [(-.1 + x * .98, 0, -.45 + z * .78) for x, _, z in P], [[i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i] for i in range(8)], "concrete_d wetsand", [i % 2 for i in range(8)], up=True)
    starfish(r, (-.25, .14, -.5), .15, .2)
    starfish(r, (.85, .47, -.85), .14, .9, "orchid", rot=(-6, 0, -6))
    held(blob(r, (.1, .1, .1), (.22, .14, -.3), "violet_d", 2, .02, 1))
    barnacles(r, ((-.4, .1, -1.05, 1), (.3, .08, -1.0, .8), (1.5, .08, -.6, 1), (-1.6, .06, -.1, 1)))
    col(r, "Rock_A", (1.6, 1.5, 1.5), (.85, .75, .45))
    col(r, "Rock_B", (1.4, 1.0, 1.2), (-.9, .5, .5))


@thing("Wild_Rocks_C", (3.79, 2.96, 2.81), 300, mid=True)
def rocks_c(r):
    """A needle with a gull's chair on top."""
    stone(r, (.45, 0, .35), (2.0, 2.85, 1.9), 21, 7, SHORE, top=.45, lean=(-.15, -.05))
    stone(r, (-1.0, 0, .1), (1.5, 1.6, 1.6), 22, 7, SHORE, lean=(.1, 0))
    stone(r, (.4, 0, -1.0), (1.4, .8, .9), 23, 6, "algae_d algae concrete_w")
    stone(r, (-1.35, 0, -.95), (.75, .45, .7), 24, 6, "algae_d algae concrete_w")
    stone(r, (1.6, 0, -.3), (.8, .7, .9), 25, 6, SHORE)
    shell(r, [(.05, 2.77, .1), (.55, 2.83, .05), (.62, 2.86, .5), (.2, 2.8, .6)], [[0, 1, 2, 3]], "white", up=True)
    starfish(r, (.35, .8, -1.05), .18, 0, rot=(-6, 0, 0))
    barnacles(r, ((-.3, .1, -1.35, 1.1), (.0, .07, -1.5, .9), (1.1, .07, -1.05, 1), (-1.75, .06, -.5, 1)))
    col(r, "Rock_A", (1.8, 2.6, 1.7), (.4, 1.3, .3))
    col(r, "Rock_B", (1.4, 1.4, 1.5), (-1.0, .7, .1))
    col(r, "Rock_C", (1.3, .7, .8), (.4, .35, -1.0))


DRIFT = "bone canvas_d concrete_l"


@thing("Wild_Driftwood_A", (3.37, 0.86, 1.05), 200, mid=True)
def driftwood_a(r):
    """Bleached trunk with its roots."""
    limb(r, [(-1.25, .32, .1), (-.4, .27, .0), (.7, .22, .06), (1.6, .17, -.1)], [.27, .22, .19, .12], DRIFT, 7, tone=lambda k, i: (i * 2 + k) % 3)
    for i in range(6):
        a = TAU * i / 6 + .3
        held(limb(r, [(-1.2, .32, .1), (-1.45, max(.05, .32 + math.sin(a) * .32), .1 + math.cos(a) * .3), (-1.75 + .1 * (i % 2), max(.0, .32 + math.sin(a) * .55), .1 + math.cos(a) * .55)], [.14, .1, 0], DRIFT, 4, tone=two))
    held(limb(r, [(.4, .3, .0), (.6, .6, -.2), (.95, .75, -.3)], [.1, .07, .02], DRIFT, 4, tone=two))
    col(r, "Log", (3.1, .5, .6), (0, .25, .05))


@thing("Wild_Driftwood_B", (1.81, 1.57, 1.62), 350, centre=False)
def driftwood_b(r):
    """A root like a hand, somebody hung a bottle and shells on it."""
    limb(r, [(0, -.05, 0), (.05, .4, .05), (-.05, .7, 0)], [.34, .22, .2], DRIFT, 7, tone=two)
    for a, L, y, e in ((.3, .95, 1.15, .2), (1.7, .8, 1.3, .1), (2.9, 1.0, 1.05, -.2), (4.0, .75, 1.45, .2), (5.2, .9, 1.0, .2)):
        limb(r, [(-.03, .6, 0), polar(L * .5, a, y * .78), polar(L * .85, a + e, y), polar(L * 1.1, a + e * 1.6, y + .1)], [.16, .1, .07, .02], DRIFT, 5, tone=two)
    p = polar(.66, 4.1, 1.33)
    held(limb(r, [p, (p[0], p[1] - .3, p[2])], .015, "rope", 3))
    held(c(r, .07, .24, (p[0], p[1] - .42, p[2]), "teal_l", 6, r2=.05))
    p = polar(.8, 2.8, 1.03)
    held(limb(r, [p, (p[0], p[1] - .45, p[2])], .015, "rope", 3))
    for i in range(3):
        held(bev.blob("p", (.06, .05, .03), (p[0], p[1] - .15 - .13 * i, p[2]), ms(("coral", "white", "blossom")[i]), r, subdiv=1, jit=0))
    col(r, "Root", (.8, 1.1, .8), (0, .55, 0))


@thing("Wild_Driftwood_C", (2.77, 0.59, 1.73), 400)
def driftwood_c(r):
    """What the tide brings: boards, a crate from a ship that never arrived, a float, one boot."""
    limb(r, [(-1.4, .14, .55), (0, .16, .45), (1.35, .1, .7)], [.15, .13, .07], DRIFT, 6, tone=two)
    limb(r, [(-1.0, .1, -.55), (.1, .34, .15), (.75, .52, .75)], [.09, .09, .05], DRIFT, 5, tone=two)
    held(bx(r, (1.5, .06, .24), (.5, .1, -.45), "bone", rot=(0, 24, 5)))
    held(bx(r, (1.2, .06, .22), (.1, .05, -.75), "canvas_d", rot_y=-8))
    crate(r, (-.75, 0, .0), .72, 33, n=3)
    held(blob(r, (.24, .24, .24), (1.05, .22, .1), "teal_d teal_l teal_l", 1, 0, 2))
    held(limb(r, [(1.05, .45, .1), (1.25, .3, -.1), (1.3, .03, -.35), (.95, .03, -.6)], .025, "rope", 4))
    held(b(r, (.13, .3, .15), (.12, .16, -.4), "leather", bevel=0, rot_y=40))
    held(b(r, (.15, .12, .3), (.02, .075, -.52), "leather_d", bevel=0, rot_y=48))
    col(r, "Heap", (2.6, .5, .95), (0, .25, .25))


@thing("Wild_WhaleBones", (8.98, 3.21, 4.16), 1050)
def whale_bones(r):
    """The ribs stand like the nave of a church, people walk through it along x. The skull lies in front."""
    n = 7
    for i in range(n):
        x = -1.1 + i * .88
        k = (.88, 1.0, 1.03, 1.0, .9, .76, .6)[i]
        H = 2.75 * (.55 + .45 * k)
        for sg in (-1, 1):
            broken = (i, sg) == (4, -1)
            P = [(x, -.05, sg * 1.62 * k), (x + .06, H * .42, sg * 1.9 * k), (x + .1, H * .8, sg * 1.35 * k), (x + .12, H, sg * .1)]
            W = [.08, .13, .14, .12]
            if broken:
                P, W = P[:2] + [(x + .1, H * .62, sg * 1.75 * k)], [.08, .13, .05]
            limb(r, P, W, "bone cream", 5, tone=lambda k_, j: 1 if j in (1, 2) else 0)
        held(b(r, (.5, .34, .36), (x + .12, H + .02, 0), "canvas_d bone cream", bevel=0, taper=.7))
        held(bx(r, (.1, .3, .1), (x + .18, H + .27, 0), "bone"))
    # skull
    held(limb(r, [(-2.6, .55, -.35), (-3.3, .5, -.4), (-4.3, .16, -.45)], [.62, .5, .14], "canvas_d bone cream", 7, tone=lambda k, i: 2 if i in (1, 2) else i % 2, flat=.8))
    for sg in (-1, 1):
        held(blob(r, (.38, .34, .3), (-2.65, .45, -.35 + sg * .55), "canvas_d bone cream", 3, .08, 1))
        held(blob(r, (.15, .13, .1), (-2.92, .62, -.38 + sg * .5), "black", 3, 0, 1))
        held(limb(r, [(-2.45, .12, -.35 + sg * .75), (-3.4, .12, -.42 + sg * .85), (-4.4, .06, -.45 + sg * .25)], [.13, .12, .05], "bone cream", 5, tone=two))
    for x, z in ((-1.75, 1.2), (3.2, -1.75), (-1.9, -1.7)):          # loose vertebrae
        held(c(r, .2, .24, (x, .12, z), "bone cream", 7, tone=lambda f: 1 if f.normal.y > .5 else 0))
        held(bx(r, (.62, .08, .14), (x, .12, z), "bone", rot_y=x * 40))
    g = Foliage(3)
    for x, z in ((.0, -1.75), (2.6, 1.7), (-1.0, 1.75)):
        g.rosette((x, .0, z), 5, .55, .06, 1.35, .5, BLADE, x)
    g.emit(r, "algae_d algae straw")
    col(r, "Ribs_N", (5.6, 2.2, .35), (1.45, 1.1, 1.65))
    col(r, "Ribs_S", (5.6, 2.2, .35), (1.45, 1.1, -1.65))
    col(r, "Skull", (2.1, 1.0, 1.7), (-3.35, .5, -.4))
    NOTES["Wild_WhaleBones"] = "Free lane 2.5 m wide along x between the ribs, in and out beside the skull and at +x."


@thing("Wild_Reeds", (3.52, 1.97, 2.09), 400, mid=True)
def reeds(r):
    f = Foliage(6)
    g = random.Random(3)
    P = spots(4, 12, 1, .36)
    for i, (x, z) in enumerate(P):
        x, z = x * 1.2, z * .55
        for k in range(3):
            f.leaf((x, 0, z), g.uniform(0, TAU), 1.5, .85 - .25 * k, g.uniform(1.2, 1.7), .06, BLADE, ((1, 2, 0), (1, 1, 0), (2, 2, 1))[(i + k) % 3])
        if i % 2 == 0:
            h = g.uniform(1.5, 1.85)
            held(limb(r, [(x, -.03, z), (x + .05, h, z + .03)], .018, "moss", 3))
            held(c(r, .055, .3, (x + .05, h, z + .03), "leather", 5))
    f.emit(r, "algae_d algae straw")


@prop("Wild_Dune", (7.73, 1.38, 4.77), 500)
def dune(r):
    """Low sand hill with a sharp crest, grass on its back."""
    nx, nz = 9, 6
    g = random.Random(4)
    V, F, T = [], [], []
    for i in range(nx + 1):
        for j in range(nz + 1):
            u, w = 2 * i / nx - 1, 2 * j / nz - 1
            edge = i in (0, nx) or j in (0, nz)
            sq = 1 - .3 * (u * w) ** 2
            crest = .25 + .3 * math.sin(u * 2.2)
            s_ = (1 - (w - crest) / (1 - crest)) if w > crest else (1 + w) / (1 + crest)
            h = 0 if edge else 1.02 * max(0, 1 - abs(u) ** 2.4) * max(0, s_) ** 1.15 * g.uniform(.92, 1.06)
            V.append((u * 3.95 * sq * (1 if not edge else g.uniform(.94, 1)), max(0, h), w * 2.45 * sq * (1 if not edge else g.uniform(.94, 1))))
    for i in range(nx):
        for j in range(nz):
            a = i * (nz + 1) + j
            q = [a, a + 1, a + nz + 2, a + nz + 1]
            for t_ in ([q[0], q[1], q[2]], [q[0], q[2], q[3]]) if (i + j) % 2 else ([q[0], q[1], q[3]], [q[1], q[2], q[3]]):
                F.append(t_)
                zc = sum(V[k][2] for k in t_) / 3
                T.append(1 if zc > 1.0 else (2 if g.random() < .15 else 0))
    shell(r, V, F, "sand sand_d canvas", T, up=True)
    f = Foliage(7)
    for x, y, z in ((-1.9, .62, .5), (-.6, .85, .75), (.7, .8, 1.0), (2.0, .5, 1.1), (-2.7, .1, -1.1), (2.6, .12, -.9), (.3, .4, -.9)):
        f.rosette((x, y - .12, z), 7, .75, .05, 1.4, .35, BLADE, x, .03, var=.25)
    f.emit(r, "algae algae straw")
    for x, z, k in ((-1.0, -1.7, .1), (1.4, -1.9, .08), (-2.2, -1.6, .07)):
        blob(r, (k * 1.3, k * .7, k), (x, k * .3 + .12, z), "blossom white white", 3, .05, 1)
    col(r, "Dune", (5.6, .7, 2.2), (0, .35, .55))
    NOTES["Wild_Dune"] = "Solid, nobody walks over it. Steep side to +z."


# ================================================================ animals: they look to -z, wings and heads turn around their pivots

def wing(p, sg, L, W, keys, tips=3, back=.18, t=.035):
    """Spread wing below its pivot: an arm part and fingers of feathers. L = length, W = depth."""
    A = [(0, 0, -W * .45), (sg * L * .5, .05 * L, -W * .55), (sg * L * .5, .05 * L, W * .5), (0, 0, W * .5)]
    B = [A[1], (sg * L * .8, .02 * L, -W * .42 + back * L * .5), (sg * L, -.02 * L, back * L)]
    n = tips
    for k in range(n):
        q = (k + 1) / n
        B.append((sg * L * (.93 - .36 * q), 0.0 + .04 * L * q, W * (.38 + .22 * q) + back * L * (1 - q)))
        if k < n - 1:
            B.append((sg * L * (.8 - .3 * q), .03 * L, W * (.2 + .22 * q) + back * L * (1 - q) * .6))
    B.append(A[2])
    ks = keys.split()
    for pts, key in ((A, ks[0]), (B, ks[1])):
        n_ = len(pts)
        c0 = tuple(sum(q[i] for q in pts) / n_ for i in range(3))
        V = [tuple(q) for q in pts] + [(c0[0], c0[1] + t, c0[2]), (c0[0], c0[1] - t * .6, c0[2])]
        F = [[i, (i + 1) % n_, n_] for i in range(n_)] + [[i, (i + 1) % n_, n_ + 1] for i in range(n_)]
        o = held(mesh(p, V, F, key + " " + ks[2], [0] * n_ + [1] * n_))
    return o


def folded(p, sg, L, H, keys):
    """Wing laid against the body, along +z."""
    V = [(0, H * .35, -L * .28), (sg * .02, H * .5, L * .1), (0, H * .12, L * .72), (0, -H * .3, L * .3), (0, -H * .4, -L * .1), (sg * .05, 0, L * .05)]
    held(mesh(p, V, [[0, 1, 5], [1, 2, 5], [2, 3, 5], [3, 4, 5], [4, 0, 5], [0, 1, 2, 3, 4]], keys, [0, 0, 1, 1, 0, 0]))


def eye(p, at, k, key="black"):
    for sg in (-1, 1):
        held(bev.blob("p", (k, k, k), (sg * at[0], at[1], at[2]), ms(key), p, subdiv=1, jit=0))


def parrot(r, fly):
    y = .34
    held(limb(r, [(0, y + .26, -.1), (0, y + .12, -.08), (0, y - .06, .02), (0, y - .2, .1)], [.1, .15, .14, .05], "poppy poppy_d", 7, tone=lambda k, i: i % 2))
    for x, key, L in ((-.045, "macaw_b", .5), (.045, "macaw_b", .5), (0, "poppy", .68)):      # tail
        held(limb(r, [(x, y - .12, .1), (x * 1.5, y - .3 * L, .1 + L * .6), (x * .6, max(.02, y - .5 * L), .1 + L)], [.05, .045, .0], key, 4, flat=.4))
    for sg in (-1, 1):
        held(limb(r, [(sg * .06, y - .12, 0), (sg * .07, .03, -.02)], .025, "steel_d", 4))
        held(bx(r, (.06, .03, .13), (sg * .07, .015, -.05), "steel_d"))
    h = pivot(r, "Anim_Head", (0, y + .24, -.1))
    held(blob(h, (.13, .13, .14), (0, .08, -.02), "poppy_d poppy poppy", 2, .03, 1))
    for sg in (-1, 1):
        held(bx(h, (.03, .09, .1), (sg * .105, .09, -.06), "white"))
        held(bx(h, (.02, .035, .035), (sg * .125, .1, -.065), "black"))
    held(prism(h, [(-.1, .14), (-.2, .12), (-.25, .03), (-.23, -.06), (-.19, .0), (-.1, .02)], .045, (0, 0, 0), "bone"))
    held(b(h, (.07, .05, .08), (0, .005, -.13), "black", bevel=0))
    for i in range(3):
        held(limb(h, [(0, .17, -.02 + .04 * i), (0, .27 - .02 * i, .05 + .07 * i)], [.03, 0], "banana", 3))
    for sg in (-1, 1):
        w = pivot(r, "Anim_Wing_" + ("L" if sg < 0 else "R"), (sg * .12, y + .14, -.04))
        if fly:
            wing(w, sg, .72, .3, "macaw_y macaw_b macaw_b")
            held(bx(w, (.22, .05, .22), (sg * .1, .025, -.03), "poppy"))
        else:
            folded(w, sg, .5, .3, "macaw_y macaw_b")


@thing("Wild_Parrot", (1.68, 0.85, 1.13), 350, centre=False)
def parrot_fly(r):
    parrot(r, True)
    NOTES["Wild_Parrot"] = "Flies to -z, wings spread: turn Anim_Wing_L/R around z. Sitting: Wild_Parrot_Sit."


@thing("Wild_Parrot_Sit", (0.34, 0.85, 1.13), 300, centre=False)
def parrot_sit(r):
    parrot(r, False)
    NOTES["Wild_Parrot_Sit"] = "Not in the plan: the same parrot with folded wings, for perches."


def gull(r, fly):
    y = .26
    held(limb(r, [(0, y + .06, -.3), (0, y + .02, -.12), (0, y + .02, .12), (0, y + .06, .36)], [.06, .13, .12, .02], "steel_l white white", 7, tone=lambda k, i: 1 if k == 0 else 2))
    held(mesh(r, [(0, y + .1, .22), (-.1, y + .06, .5), (0, y + .07, .47), (.1, y + .06, .5), (0, y + .03, .24)], [[0, 1, 2], [0, 2, 3], [4, 1, 2], [4, 2, 3], [0, 1, 4], [0, 3, 4]], "white"))
    for sg in (-1, 1):
        p = [(sg * .05, y - .06, .03), (sg * .055, .03, .02)] if not fly else [(sg * .05, y - .06, .1), (sg * .05, .06, .24)]
        held(limb(r, p, .018, "orange", 3))
        e = p[1]
        held(mesh(r, [(e[0], .035, e[2] + .02), (e[0] - .045, 0, e[2] - .11), (e[0], .008, e[2] - .13), (e[0] + .045, 0, e[2] - .11)], [[0, 1, 2], [0, 2, 3], [0, 1, 3], [1, 2, 3]], "orange"))
    h = pivot(r, "Anim_Head", (0, y + .08, -.28))
    held(limb(h, [(0, -.03, .04), (0, .09, -.03)], [.08, .07], "white", 6))
    held(blob(h, (.09, .085, .105), (0, .13, -.06), "white", 2, .02, 1))
    held(prism(h, [(-.12, .155), (-.27, .13), (-.29, .08), (-.25, .1), (-.12, .1)], .025, (0, 0, 0), "banana"))
    held(bx(h, (.054, .03, .04), (0, .1, -.25), "red"))
    eye(h, (.075, .155, -.1), .018)
    for sg in (-1, 1):
        w = pivot(r, "Anim_Wing_" + ("L" if sg < 0 else "R"), (sg * .1, y + .1, -.06))
        if fly:
            wing(w, sg, .85, .26, "steel_l steel_l white", 2, .22)
            held(mesh(w, [(sg * .74, .045, .06), (sg * .88, -.002, .19), (sg * .64, .035, .22), (sg * .74, -.02, .14)], [[0, 1, 2], [0, 1, 3], [1, 2, 3], [0, 2, 3]], "black"))
        else:
            folded(w, sg, .52, .22, "steel_l black")


@thing("Wild_Gull", (1.96, 0.55, 1.07), 300, centre=False)
def gull_fly(r):
    gull(r, True)
    NOTES["Wild_Gull"] = "Flies to -z, wings spread: turn Anim_Wing_L/R around z. Sitting: Wild_Gull_Sit."


@thing("Wild_Gull_Sit", (0.3, 0.55, 1.07), 250, centre=False)
def gull_sit(r):
    gull(r, False)
    NOTES["Wild_Gull_Sit"] = "Not in the plan: the same gull with folded wings, for posts and roofs."


@prop("Wild_Pelican", (0.54, 1.29, 1.71), 300, centre=False)
def pelican(r):
    """Has something in his pouch and does not want to talk about it."""
    held(limb(r, [(0, .62, -.3), (0, .55, -.1), (0, .5, .25), (0, .55, .62)], [.12, .25, .22, .03], "cream white white", 7, tone=lambda k, i: 1 if k else 0))
    for sg in (-1, 1):
        held(limb(r, [(sg * .1, .34, .06), (sg * .11, .04, .04)], .035, "coral", 4))
        held(mesh(r, [(sg * .11, .06, .1), (sg * .11 - .1, 0, -.16), (sg * .11, .012, -.2), (sg * .11 + .1, 0, -.16)], [[0, 1, 2], [0, 2, 3], [0, 1, 3], [1, 2, 3]], "coral"))
        w = pivot(r, "Anim_Wing_" + ("L" if sg < 0 else "R"), (sg * .22, .6, -.02))
        folded(w, sg, .85, .4, "white steel_d")
    h = pivot(r, "Anim_Head", (0, .66, -.3))
    held(limb(h, [(0, -.08, .08), (0, .16, -.1), (0, .34, -.02), (0, .48, -.06)], [.13, .09, .075, .08], "white", 6))
    held(blob(h, (.105, .1, .13), (0, .51, -.1), "white", 2, .02, 1))
    held(limb(h, [(0, .53, -.18), (0, .42, -.5), (0, .3, -.78)], [.05, .05, .02], "banana orange", 5, tone=two, flat=.6))
    p = pivot(h, "Anim_Pouch", (0, .47, -.2))
    held(mesh(p, [(-.05, .0, 0), (.05, 0, 0), (0, -.16, -.52), (0, -.24, -.1), (-.075, -.16, -.2), (.075, -.16, -.2)], [[0, 1, 3], [0, 3, 4], [1, 3, 5], [4, 3, 2], [5, 3, 2], [0, 4, 2], [1, 5, 2], [0, 1, 2]], "orange coral", [0, 1, 1, 0, 0, 0, 0, 0]))
    held(mesh(h, [(0, .33, -.42), (-.05, .24, -.54), (.05, .24, -.54), (0, .22, -.44)], [[0, 1, 2], [0, 1, 3], [0, 2, 3], [1, 2, 3]], "fish_d"))
    held(limb(h, [(0, .6, -.06), (0, .62, .12)], [.03, 0], "white", 3))
    eye(h, (.085, .54, -.15), .02)
    col(r, "Body", (.5, .9, .9), (0, .45, .1))


@prop("Wild_Crab", (0.84, 0.4, 0.87), 300, centre=False)
def crab(r):
    held(limb(r, [(0, .1, .16), (0, .2, .1), (0, .24, -.02), (0, .16, -.15)], [.12, .24, .25, .16], "red coral poppy", 8, tone=lambda k, i: (i + k) % 3 if k else 0, flat=.42))
    for sg in (-1, 1):
        held(limb(r, [(sg * .07, .24, -.13), (sg * .08, .36, -.17)], .016, "coral", 3))
        held(bev.blob("p", (.034, .034, .034), (sg * .08, .37, -.17), ms("black"), r, subdiv=1, jit=0))
        l_ = pivot(r, "Anim_Legs_" + ("L" if sg < 0 else "R"), (sg * .17, .17, .02))
        for k in range(3):
            z = -.05 + .1 * k
            held(limb(l_, [(0, 0, z * .7), (sg * .15, .08, z * 1.3), (sg * .25, -.17, z * 1.9)], [.035, .03, .0], "red", 3))
        w = pivot(r, "Anim_Claw_" + ("L" if sg < 0 else "R"), (sg * .17, .18, -.13))
        k = 1.25 if sg < 0 else .95
        held(limb(w, [(0, 0, 0), (sg * .11, .02, -.08), (sg * .09, .05, -.17)], [.035, .04, .045], "red", 4))
        held(limb(w, [(sg * .1, .05, -.14), (sg * .09, .07, -.21 * k), (sg * .02, .06, -.33 * k)], [.05, .08 * k, 0], "poppy coral", 5, tone=two, flat=.6))
        held(limb(w, [(sg * .13, .05, -.18), (sg * .16, .05, -.26 * k), (sg * .09, .05, -.35 * k)], [.03, .035 * k, 0], "coral", 4))
    NOTES["Wild_Crab"] = "Runs along x. Anim_Legs_L/R, Anim_Claw_L/R."


@thing("Wild_Penguin", (0.77, 1.02, 0.63), 450, centre=False)
def penguin(r):
    """He is still here. He has a scarf and a fish."""
    held(limb(r, [(0, .06, .02), (0, .22, .02), (0, .48, .0), (0, .7, .0)], [.17, .25, .23, .14], "blue_d black", 8, tone=lambda k, i: i % 2))
    held(limb(r, [(0, .08, -.06), (0, .24, -.075), (0, .48, -.075), (0, .68, -.045)], [.12, .2, .18, .1], "white cream", 8, tone=lambda k, i: 1 if k == 0 else 0))
    for sg in (-1, 1):
        held(mesh(r, [(sg * .1, .07, .02), (sg * .1 - .08, 0, -.24), (sg * .1, .02, -.27), (sg * .1 + .08, 0, -.24), (sg * .1 - .05, 0, .02), (sg * .1 + .05, 0, .02)], [[0, 1, 2], [0, 2, 3], [0, 4, 1], [0, 3, 5], [4, 5, 3, 2, 1]], "orange"))
        w = pivot(r, "Anim_Wing_" + ("L" if sg < 0 else "R"), (sg * .19, .62, .0))
        held(limb(w, [(0, 0, 0), (sg * .1, -.2, .0), (sg * .17, -.38, .02)], [.05, .085, .02], "black", 5, flat=.45))
    held(limb(r, [(0, .1, .18), (0, .03, .33)], [.07, .0], "black", 4))
    held(c(r, .165, .09, (0, .71, 0), "red", 8, r2=.15))
    held(limb(r, [(.08, .7, -.14), (.11, .54, -.24), (.1, .4, -.255)], [.045, .045, .05], "red", 4))
    held(bx(r, (.1, .035, .05), (.103, .47, -.255), "white"))
    h = pivot(r, "Anim_Head", (0, .74, 0))
    held(blob(h, (.15, .15, .16), (0, .13, 0), "black", 2, .02, 2))
    for sg in (-1, 1):
        held(blob(h, (.05, .07, .05), (sg * .105, .11, -.075), "banana", 1, 0, 1))
    held(limb(h, [(0, .12, -.13), (0, .1, -.29)], [.045, 0], "orange", 4))
    eye(h, (.075, .18, -.12), .022, "white")
    held(limb(r, [(-.36, .3, -.2), (-.36, .24, -.06), (-.36, .25, .1)], [.0, .055, .02], "fish fish_d", 5, tone=two, flat=.7))
    held(mesh(r, [(-.36, .25, .09), (-.36, .33, .19), (-.36, .17, .19), (-.34, .25, .13), (-.38, .25, .13)], [[0, 1, 3], [0, 3, 2], [1, 2, 3], [0, 1, 4], [0, 4, 2], [1, 2, 4]], "fish_d"))
    col(r, "Body", (.5, 1.0, .5), (0, .5, 0))
