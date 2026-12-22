"""Kestrel Quarry: everything of stone (cliffs, ramps, rubble, rocks, sawn blocks, the great falcon) and what grows on it.

Cliffs, corners and ends share one cross-section at their seams: three courses with tops at H and fronts at D (Cliff: back
edge z = +0.8, front -z). So any of them fits any other. The camera looks from (-x, -z) down at 50 degrees.
"""
from quarry.kit import *  # noqa: F401,F403

import math
import random

import bmesh
import bpy
from mathutils import Vector

TAU = 2 * math.pi
ST = "stone stone_d stone_l stone_s chalk"      # tones 0..4 of every wall
H = (1.35, 2.75, 4.0)
D = (-.72, -.42, -.12)


# ================================================================ helpers

def polar(rad, a, y=0.0, at=(0, 0, 0)):
    return (at[0] + math.cos(a) * rad, at[1] + y, at[2] + math.sin(a) * rad)


def held(o):
    """For parts that rest on others without cutting into them."""
    o["held"] = True
    return o


def shell(r, verts, faces, key, tones=None, up=False):
    """Open mesh, faces as wound (clockwise seen from outside); up = every face looks up."""
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*v)) for v in verts]
    for i, f in enumerate(faces):
        q = []
        for j in f:
            if all((Vector(verts[j]) - Vector(verts[k])).length > 1e-4 for k in q):
                q.append(j)
        if len(q) < 3:
            continue
        fc = bm.faces.new([vs[j] for j in reversed(q)])      # Unity winds clockwise, Blender the other way
        fc.material_index = tones[i] if tones else 0
        fc.normal_update()
        if up and fc.normal.z < 0:
            fc.normal_flip()
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    return held(bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r))


def limb(r, pts, rads, key, n=5, tone=None, yaw=0.0):
    """Tapering branch through pts, radius per point (0 = pointed)."""
    P = [Vector(p) for p in pts]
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
            verts.append(tuple(p + (side * math.cos(a) + up * math.sin(a)) * rads[k]))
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


def crag(r, at, size, seed, n=6, key="stone_d stone stone_l", lean=(0, 0), top=.66, tilt=.22, boxy=4.0, yaw=None, sink=.08, rot=None):
    """Broken block of limestone: steep faces, a slanted bright top. at = middle of its foot, size = (x, y, z)."""
    g = random.Random(seed)
    P, a0 = [], (g.uniform(0, 1) if n > 4 else math.pi / 4 + g.uniform(-.25, .25)) if yaw is None else yaw
    dirn = g.uniform(3.4, 4.4)                      # the top falls to the camera
    turn, reach = [TAU * (i + g.uniform(-.28, .28)) / n for i in range(n)], [g.uniform(.84, 1.04) for _ in range(n)]
    sq = lambda a: (abs(math.cos(a)) ** boxy + abs(math.sin(a)) ** boxy) ** (-1 / boxy)
    for lv, (y, w, k) in enumerate(((-sink, 1.0, n), (.3, 1.02, n), (.76, .5 + top * .5, n), (1.0, top, max(4, n - 2)))):
        for i in range(k):
            a = a0 + (turn[i] if k == n else TAU * (i + g.uniform(-.2, .2)) / k)
            q = sq(a) * w * (reach[i] if k == n else g.uniform(.82, 1.0))
            x, z = math.cos(a) * q, math.sin(a) * q
            fall = -tilt * .5 * (x * math.cos(dirn) + z * math.sin(dirn)) if lv > 1 else 0
            h = min(1.0, max(-sink, y + fall * (1 if lv == 3 else .6) + (g.uniform(-.07, .07) if lv in (1, 2) else 0)))
            P.append(Vector((x * size[0] / 2 + lean[0] * h, h * size[1], z * size[2] / 2 + lean[1] * h)))
    for ax in range(3):                             # exact size, whatever the dice said
        lo, hi = min(p[ax] for p in P), max(p[ax] for p in P)
        for p in P:
            if ax == 1:
                p.y = p.y * size[1] / hi if p.y > 0 else p.y
            else:
                p[ax] = ((p[ax] - lo) / (hi - lo) - .5) * size[ax]
    bm = bmesh.new()
    for q in P:
        bm.verts.new(bev.U(*q))
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(14), verts=bm.verts, edges=bm.edges)
    bm.normal_update()
    return bev._obj("p", bm, ms(key), at, bev._rot(rot, 0), r,
                    tone=lambda f: 0 if f.normal.y < .02 else (2 if f.normal.y > .5 else 1))


def tuft(r, at, h, seed, key="grass grass_d", n=5, spread=.5):
    """Dry blades, each one a folded triangle."""
    g = random.Random(seed)
    v, f, t = [], [], []
    for i in range(n):
        a = TAU * (i + g.uniform(-.3, .3)) / n
        d, w = Vector((math.cos(a), 0, math.sin(a))), h * .13
        u, L = Vector((-d.z, 0, d.x)) * w, h * g.uniform(.7, 1.0)
        p = Vector(at) + d * h * .07
        tip = p + d * L * spread + Vector((0, L, 0))
        k = len(v)
        v += [tuple(p - u), tuple(p + u), tuple(tip), tuple(p + d * w * 1.1 + Vector((0, .0, 0)))]
        f += [[k, k + 1, k + 2], [k + 1, k + 3, k + 2], [k + 3, k, k + 2]]
        t += [i % 2, 1 - i % 2, i % 2]
    return held(mesh(r, v, f, key, t))


# ================================================================ walls

def course(r, pts, backs, y0, y1, cap=2, ch=.07, key=ST, bottom=.16):
    """One layer of a wall. pts: (x, z, dy, tone) from left to right as seen from outside, tone belongs to the piece that starts
    there; backs: (x, z) how far the shelf on top reaches behind each point."""
    v, f, t = [], [], []
    for (x, z, dy, _), (bx_, bz) in zip(pts, backs):
        q = Vector((bx_ - x, 0, bz - z))
        q = q.normalized() * min(ch, q.length * .5) if q.length else q
        lo = y0 - bottom
        hi = max(y1 + dy, lo + .05)
        v += [(x, lo, z), (x, max(hi - ch, lo + .02), z), (x + q.x, hi, z + q.z), (bx_, hi, bz)]
    for i in range(len(pts) - 1):
        a, d = i * 4, i * 4 + 4
        tone = pts[i][3]
        f += [[a, a + 1, d + 1, d], [a + 1, a + 2, d + 2, d + 1], [a + 2, a + 3, d + 3, d + 2]]
        t += [tone, 4 if tone != 3 else 0, cap]
    return shell(r, v, f, key, t)


def blocks(x0, x1, z0, spec):
    """Front line of a course from its blocks (width share, depth, dy, tone, drill holes). The two ends lie at z0, dy 0."""
    e, j = .3, .1
    pts, x = [(x0, z0, 0, spec[0][3])], x0 + e
    total = sum(q[0] for q in spec)
    L = x1 - x0 - 2 * e
    pts.append((x, z0, 0, 1))
    for i, (w, dz, dy, tone, holes) in enumerate(spec):
        a, d = x + j, x + L * w / total - (0 if i < len(spec) - 1 else j)
        pts.append((a, z0 + dz, dy, tone))
        for h in range(holes):          # half barrels left by the drill
            c0 = a + (d - a) * (h + .5) / holes
            pts += [(c0 - .06, z0 + dz, dy, 3), (c0, z0 + dz + .09, dy, 1), (c0 + .06, z0 + dz, dy, tone)]
        pts.append((d, z0 + dz, dy, 3 if i < len(spec) - 1 else 1))
        x = d
    pts.append((x1 - e, z0, 0, spec[-1][3]))
    pts.append((x1, z0, 0, 0))
    return pts


def straight(r, rows, tops=H, fronts=D, back=.8, half=4.0, reach=.42, caps=None):
    y0 = 0
    for k, spec in enumerate(rows):
        pts = blocks(-half, half, fronts[k], spec)
        zb = back if k == len(rows) - 1 else fronts[k + 1] + reach
        course(r, pts, [(p[0], zb) for p in pts], y0, tops[k], caps[k] if caps else 2, bottom=.16 if k else .02)
        y0 = tops[k]


def saw(r, x0, x1, z, y0, y1, n, slope=.0, key="stone_d"):
    """Marks of the wire saw on a flat block."""
    for i in range(n):
        y = y0 + (y1 - y0) * (i + .5) / n
        decal(r, [(x0, y, z), (x1, y + slope, z), (x1, y + slope + .035, z), (x0, y + .035, z)], .014, key, (0, 0, -1))


@prop("Quarry_Cliff_A", (8, 4, 1.6), 500, centre=False)
def cliff_a(r):
    """Sawn benches: big clean blocks, a drilled one, one taken out."""
    straight(r, [[(1.6, -.02, 0, 1, 0), (2.3, .1, -.12, 0, 5), (1.5, -.06, .05, 1, 0), (2.0, .06, 0, 0, 0)],
                 [(2.2, .04, .05, 0, 0), (1.3, .17, -.42, 1, 0), (1.9, -.05, 0, 2, 0), (1.8, .06, -.05, 0, 4)],
                 [(1.4, .0, 0, 2, 0), (2.4, .12, 0, 0, 0), (1.2, -.05, 0, 2, 0), (2.0, .08, 0, 0, 0)]])
    saw(r, -2.0, -.5, D[2] + .12, 3.0, 3.8, 3)
    crag(r, (-3.0, 0, -.54), (.7, .45, .5), 3, 5)
    crag(r, (1.05, 1.35, -.42), (.5, .3, .36), 5, 5)
    crag(r, (2.9, 0, -.6), (.5, .28, .38), 8, 5)
    col(r, "Cliff", (8, 4, 1.4), (0, 2, .1))


@prop("Quarry_Cliff_B", (8, 4, 1.6), 500, centre=False)
def cliff_b(r):
    """Weathered: deep joints, a fallen block on the shelf, dry grass."""
    straight(r, [[(1.1, .08, -.3, 0, 0), (1.9, -.05, .04, 1, 0), (2.6, .12, 0, 0, 0), (1.2, -.04, -.18, 1, 0)],
                 [(1.7, -.04, 0, 0, 5), (1.2, .1, -.1, 2, 0), (2.4, .02, .06, 0, 0), (1.5, .2, -.5, 1, 0)],
                 [(2.1, .1, 0, 0, 0), (1.5, -.06, 0, 2, 0), (1.1, .16, 0, 1, 0), (1.9, .02, 0, 2, 4)]])
    crag(r, (2.55, 2.25, -.36), (.85, .55, .5), 11, 5, rot=(0, 25, 8))
    crag(r, (-3.1, .0, -.5), (.9, .62, .56), 14, 5)
    crag(r, (.3, 0, -.6), (.55, .3, .4), 17, 5)
    tuft(r, (-1.5, 1.38, -.5), .42, 2)
    tuft(r, (.75, 2.72, -.28), .36, 4)
    col(r, "Cliff", (8, 4, 1.4), (0, 2, .1))


@prop("Quarry_Cliff_C", (8, 4, 1.6), 500, centre=False)
def cliff_c(r):
    """The one with the gold: a vein runs up through all three courses."""
    straight(r, [[(2.0, .06, 0, 0, 0), (1.6, -.05, -.1, 1, 0), (1.5, .1, .05, 0, 0), (1.9, -.02, 0, 1, 3)],
                 [(1.5, .12, -.12, 1, 0), (2.2, -.03, .04, 0, 0), (1.6, .08, 0, 2, 0), (1.7, -.05, -.08, 0, 0)],
                 [(1.7, .04, 0, 2, 3), (1.5, .13, 0, 0, 0), (2.3, -.02, 0, 0, 0), (1.5, .1, 0, 2, 0)]])
    path = [(-2.5, .1, -.7), (-2.0, .62, -.68), (-1.5, 1.05, -.72), (-.95, 1.5, -.42), (-.4, 2.0, -.4), (.2, 2.42, -.4), (.75, 2.95, -.07), (1.3, 3.4, -.1), (1.75, 3.82, -.08)]
    g = random.Random(6)
    for i, (a, e) in enumerate(zip(path, path[1:])):
        w = (.34, .46, .36, .5, .4, .5, .4, .3)[i]
        A, E = Vector(a) - Vector((0, 0, .04)), Vector(e) - Vector((0, 0, .04))
        d = (E - A).normalized()
        n_ = Vector((-d.y, d.x, 0))
        M = (A + E) / 2 + n_ * g.uniform(-.06, .06)
        q = [A - d * .2, M + n_ * w * .55, E + d * .2, M - n_ * w * .55]
        ridge = M + Vector((0, 0, -.1))
        v = [tuple(p + Vector((0, 0, .02))) for p in q] + [tuple(ridge), tuple(M + Vector((0, 0, .3)))]
        mesh(r, v, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [0, 1, 5], [1, 2, 5], [2, 3, 5], [3, 0, 5]], "vein yellow_l", [0, 1, 0, 0] + [0] * 4)
    crag(r, (-3.0, 0, -.55), (.6, .4, .48), 23, 5)
    crag(r, (-2.1, 0, -.62), (.3, .2, .3), 29, 5, "yellow_d vein yellow_l")
    crag(r, (3.2, 1.35, -.42), (.5, .3, .36), 25, 5)
    col(r, "Cliff", (8, 4, 1.4), (0, 2, .1))


@prop("Quarry_Cliff_Corner_Out", (1.9, 4, 1.9), 260, centre=False)
def corner_out(r):
    """Corner that sticks out: its walls face -x (seam at z = +1) and -z (seam at x = +1). Its back lies at +1 like that of
    Corner_In, so both stand one metre off the border on each axis."""
    y0 = 0
    for k in range(3):
        s_ = D[k] + .2
        q = (.0, .06, .03)[k]
        e = s_ + .3
        pts = [(s_, 1, 0, 0), (s_, .7, 0, 1), (s_ + q, .6, 0, (1, 0, 2)[k]), (s_ + q, e, 0, 2), (e, s_ + q, 0, (0, 1, 0)[k]),
               (.6, s_ + q, 0, 1), (.7, s_, 0, 0), (1, s_, 0, 0)]
        zb = 1.0 if k == 2 else D[k + 1] + .2 + .42
        backs = [(zb, max(p[1], zb)) if i < 4 else (max(p[0], zb), zb) for i, p in enumerate(pts)]
        course(r, pts, backs, y0, H[k], bottom=.16 if k else .02)
        y0 = H[k]
    crag(r, (-.5, 0, -.5), (.75, .55, .7), 31, 4)
    crag(r, (-.62, 0, .12), (.4, .3, .4), 33, 5)
    col(r, "Cliff", (1.6, 4, 1.6), (.2, 2, .2))


@prop("Quarry_Cliff_Corner_In", (2, 4, 2), 240, centre=False)
def corner_in(r):
    """Corner of a bay: one wall faces -z (seam at x = -1), one faces -x (seam at z = -1). Their backs lie at +1."""
    y0 = 0
    for k in range(3):
        s_ = D[k] + .2
        q = .22
        pts = [(-1, s_, 0, (0, 2, 0)[k]), (s_ - q - .06, s_, 0, 1), (s_, s_ - q, 0, (1, 0, 2)[k]), (s_, -1, 0, 0)]
        zb = 1.0 if k == 2 else D[k + 1] + .2 + .42
        course(r, pts, [(pts[0][0], zb), (pts[1][0], zb), (zb, pts[2][1]), (zb, -1)], y0, H[k], bottom=.16 if k else .02)
        if k == 2:
            shell(r, [(pts[1][0], 4, 1), (1, 4, 1), (1, 4, pts[2][1])], [[0, 1, 2]], "stone_l", up=True)
        else:
            shell(r, [(pts[1][0], H[k], zb), (zb, H[k], zb), (zb, H[k], pts[2][1])], [[0, 1, 2]], "stone_l", up=True)
        y0 = H[k]
    crag(r, (-.62, 0, -.62), (.6, .5, .55), 37, 5)
    crag(r, (-.86, 0, -.2 - .5), (.28, .2, .3), 39, 5)
    col(r, "North", (2, 4, 1.4), (0, 2, .3))
    col(r, "East", (1.4, 4, 2), (.3, 2, 0))


@prop("Quarry_Cliff_End", (2, 4, 2), 330, centre=False)
def cliff_end(r):
    """Free end of a wall, or a pillar: rough on three sides, closed at the back. Seam at x = +1, its fronts lie 0.2 further out
    than those of the cliffs seen from its middle (cliff middle = its middle + 0.2 in z)."""
    y0 = 0
    for k in range(3):
        s_, bk = D[k] - .2, (.98, .8, .6)[k]
        x0 = (-.95, -.7, -.42)[k]
        pts = [(1, bk, 0, 0), (.2, bk - .04, 0, 1), (x0 + .4, bk - .02, -.1 * (k == 1), 0), (x0, bk - .5, 0, (1, 0, 2)[k]), (x0 + .04, s_ + .42, 0, 2),
               (x0 + .42, s_ + .04, 0, (0, 1, 0)[k]), (.62, s_ + .04, 0, 3), (.7, s_, 0, 0), (1, s_, 0, 0)]
        course(r, pts, [(min(1, max(.1, p[0])), 0) for p in pts], y0, H[k], bottom=.16 if k else .02)
        y0 = H[k]
    crag(r, (-.74, 0, -.7), (.5, .42, .5), 41, 5)
    crag(r, (-.72, 0, .7), (.5, .5, .5), 43, 5)
    col(r, "Cliff", (1.7, 4, 1.8), (.15, 2, 0))


HT, DT = (1.5, 3.1, 4.6, 6.2, 7.7, 9.0), (-1.38, -1.0, -.62, -.3, .05, .4)


@prop("Quarry_CliffHigh_A", (8, 9, 3), 760, centre=False)
def high_a(r):
    straight(r, [[(1.8, -.05, 0, 1, 0), (2.6, .12, -.2, 0, 0), (1.9, -.02, .05, 1, 0)],
                 [(2.4, .1, 0, 0, 6), (1.3, -.08, -.3, 1, 0), (2.4, .06, .04, 0, 0)],
                 [(1.4, -.04, .06, 0, 0), (2.0, .16, -.5, 1, 0), (1.7, -.02, 0, 2, 0), (1.4, .1, 0, 0, 0)],
                 [(2.6, .06, 0, 0, 0), (1.9, -.1, .08, 1, 4), (1.8, .1, -.2, 0, 0)],
                 [(1.5, .12, -.35, 1, 0), (2.4, -.06, 0, 2, 0), (2.0, .08, .05, 0, 0)],
                 [(1.6, .03, -.1, 2, 0), (1.9, -.08, 0, 0, 3), (2.4, .14, -.3, 2, 0)]], HT, DT, 1.5, reach=.6)
    crag(r, (-2.5, 0, -1.2), (1.1, .8, .6), 51, 5)
    crag(r, (2.6, 0, -1.25), (.7, .45, .5), 53, 5)
    crag(r, (-.4, 4.1, -.62), (.9, .55, .5), 55, 5)
    crag(r, (2.2, 6.0, -.12), (.6, .36, .4), 57, 5)
    tuft(r, (1.0, 3.08, -.78), .5, 6)
    col(r, "Cliff", (8, 9, 2.7), (0, 4.5, .15))


@prop("Quarry_CliffHigh_B", (8, 9, 3), 760, centre=False)
def high_b(r):
    straight(r, [[(2.6, .1, 0, 0, 0), (1.7, -.04, -.25, 1, 5), (1.8, .06, 0, 0, 0)],
                 [(1.5, -.06, -.2, 1, 0), (2.4, .1, .05, 0, 0), (2.0, -.02, 0, 2, 0)],
                 [(2.2, .12, -.1, 0, 0), (1.8, -.05, .05, 1, 0), (2.4, .1, -.7, 0, 0)],
                 [(1.6, .02, .05, 2, 5), (2.3, .16, -.3, 0, 0), (1.6, -.08, 0, 1, 0)],
                 [(2.5, -.04, 0, 0, 0), (1.4, .1, -.6, 1, 0), (2.2, .02, .04, 0, 0)],
                 [(2.0, .1, 0, 0, 0), (2.2, -.05, -.25, 2, 0), (1.6, .06, 0, 1, 0)]], HT, DT, 1.5, reach=.6)
    crag(r, (.6, 0, -1.2), (1.2, .7, .56), 61, 6)
    crag(r, (-3.1, 0, -1.25), (.6, .4, .5), 63, 5)
    crag(r, (2.4, 3.9, -.5), (1.3, .8, .62), 65, 5, rot=(0, 14, 5))
    crag(r, (.5, 7.1, .3), (.7, .5, .5), 67, 5)
    tuft(r, (-1.6, 1.3, -1.18), .5, 8)
    tuft(r, (-2.6, 6.2, -.12), .5, 9)
    col(r, "Cliff", (8, 9, 2.7), (0, 4.5, .15))


# ================================================================ ramps

SLOPE = math.degrees(math.atan2(4, 16))
deck_y = lambda z: (z + 8) / 4


def ramp(r, W, seed):
    g = random.Random(seed)
    w2 = W / 2
    inner = w2 - .62
    # --- deck: one sheet, the tracks are coloured strips of it
    tr, wd = (1.75, .85) if W > 8 else (1.15, .6)
    xs = [-inner, -tr - wd / 2, -tr + wd / 2, tr - wd / 2, tr + wd / 2, inner]
    ks = 9
    d_ = group(r, "Deck_Ramp")
    v, f, t = [], [], []
    for k in range(ks):
        z = -8 + 16 * k / (ks - 1)
        for i, x in enumerate(xs):
            v.append((x + (g.uniform(-.13, .13) if 0 < i < 5 else 0), deck_y(z), z))
    for k in range(ks - 1):
        for i in range(5):
            a = k * 6 + i
            f.append([a, a + 6, a + 7, a + 1])
            t.append(1 if i in (1, 3) else (2 if g.random() < .22 else 0))
    shell(d_, v, f, "gravel rock_d rock", t, up=True)
    # --- flanks: courses cut off by the slope, the top one is the kerb
    crest = lambda z: deck_y(z) + .42 * min(1, .35 + (z + 8) / 3)
    for sg in (-1, 1):
        for k in range(3):
            y0 = H[k - 1] if k else 0
            x_f = w2 - .02 - .14 * k
            z = -8.0 if k == 0 else (y0 - .42) * 4 - 8 + .05
            pts = []
            while z < 8:
                L = min(g.uniform(1.4, 2.4), 8 - z)
                if 8 - z - L < .7:
                    L = 8 - z
                dx, tone = g.uniform(0, .13), g.choice((0, 0, 1, 2))
                for q, tn in ((z + (.08 if pts else 0), tone), (z + L, 3)):
                    pts.append((sg * (x_f - dx), min(q, 8), tn))
                z += L
            top = 4.42 if k == 2 else H[k]
            out = []                      # the crest crosses the top of the course somewhere: an extra point there
            zc = (top - .42) * 4 - 8
            for a, e in zip(pts, pts[1:] + [None]):
                out.append(a)
                if e and a[1] < zc - .01 < e[1] - .02 and k < 2:
                    q = (zc - a[1]) / (e[1] - a[1])
                    out.append((a[0] + (e[0] - a[0]) * q, zc, a[2]))
            P = [(x, z_, min(top, crest(z_)) - top, tn) for x, z_, tn in out]
            B = [(sg * (w2 - .72), z_) for _, z_, _ in out]
            if sg > 0:       # left to right as seen from outside; the tone belongs to the piece that starts there
                P2 = [(p[0], p[1], p[2], P[i + 1][3]) if i + 1 < len(P) else p for i, p in enumerate(P)]
                T = [P[max(0, i - 1)][3] for i in range(len(P))]
                P = [(p[0], p[1], p[2], T[i]) for i, p in enumerate(P)]
            else:
                P, B = P[::-1], B[::-1]
                T = [P[min(len(P) - 1, i + 1)][3] for i in range(len(P))]
                P = [(p[0], p[1], p[2], T[i]) for i, p in enumerate(P)]
            course(r, P, B, y0, top, bottom=.16 if k else .02)
        # inner side of the kerb
        n = 6
        zz = [-8 + 16 * i / n for i in range(n + 1)]
        v = [(sg * (w2 - .72), crest(z) + .0, z) for z in zz] + [(sg * (w2 - .72), deck_y(z) - .06, z) for z in zz]
        f = [[i, i + 1, n + 2 + i, n + 1 + i] for i in range(n)]
        shell(r, v, [q if sg > 0 else q[::-1] for q in f], "stone stone_d", [i % 2 for i in range(n)])
    # stones that rolled against the kerb
    for i, z in enumerate((-5.5, -1.2, 2.6, 6.1)):
        x = (1, -1)[i % 2] * (inner - .22)
        crag(r, (x, deck_y(z) - .09, z), (.42, .34, .46), seed + i, 5)
    th = math.radians(SLOPE)
    L = math.hypot(16, 4)
    n_ = (-math.sin(th), math.cos(th))      # (z, y) of the normal
    bev.box("COL_Ramp", (W - 1.2, .4, L), (0, 2 - .2 * n_[1], -.2 * n_[0]), m("conc"), r, bevel=0, rot=(-SLOPE, 0, 0))
    for sg, nm in ((-1, "L"), (1, "R")):
        bev.box("COL_Side_" + nm, (.62, 1.6, L), (sg * (w2 - .31), 2 + .5 * n_[1], .5 * n_[0]), m("conc"), r, bevel=0, rot=(-SLOPE, 0, 0))
        for i in range(3):
            z0 = -4 + 4 * i
            col(r, f"Flank_{nm}{i}", (.62, deck_y(z0) + .6, 4), (sg * (w2 - .31), (deck_y(z0) + .6) / 2, z0 + 2))


@prop("Quarry_Ramp_9", (9, 4.42, 16), 900)
def ramp_9(r):
    ramp(r, 9, 4)


@prop("Quarry_Ramp_6", (6, 4.42, 16), 900)
def ramp_6(r):
    ramp(r, 6, 9)


def fly_rock(r, i, at, size, seed, n=6, rot=None, key="stone_d stone stone_l"):
    """Rock with its pivot in its middle, for the blast."""
    p = grp(f"Anim_Rock_{i:02d}", r, (at[0], at[1] + size[1] / 2, at[2]))
    held(crag(p, (0, -size[1] / 2, 0), size, seed, n, key, sink=.12, rot=rot))
    return p


@prop("Quarry_Rubble_Ramp", (7, 5, 16), 1100, centre=False)
def rubble_ramp(r):
    """Lies on Ramp_6 with the same origin. Body: the fine debris, Anim_Rock_*: what the blast throws."""
    g = random.Random(12)
    # debris that hugs the slope
    nx, nz = 6, 8
    v, f, t = [], [], []
    for k in range(nz + 1):
        z = -7.95 + 15.6 * k / nz
        for i in range(nx + 1):
            x = -2.36 + 4.72 * i / nx
            edge = min(i, nx - i, k, nz - k)
            h = -.08 if edge == 0 else (.35 + .3 * min(edge, 2) + g.uniform(-.2, .3))
            v.append((x + (g.uniform(-.15, .15) if edge else 0), deck_y(z) + h, z + (g.uniform(-.25, .25) if edge else 0)))
    for k in range(nz):
        for i in range(nx):
            a = k * (nx + 1) + i
            q = [a, a + nx + 1, a + nx + 2, a + 1]
            for tri in ([q[0], q[1], q[2]], [q[0], q[2], q[3]]) if (i + k) % 2 else ([q[0], q[1], q[3]], [q[1], q[2], q[3]]):
                f.append(tri)
                t.append(g.choice((0, 0, 1, 2)))
    held(shell(r, v, f, "stone stone_d stone_l", t, up=True))
    spots = [(-1.2, -6.4, 1.7, 1.2, 1.6), (1.3, -6.2, 1.9, 1.5, 1.7), (-2.3, -4.4, 2.0, 1.7, 2.0), (.3, -4.5, 2.2, 1.9, 2.0), (2.4, -3.9, 1.9, 1.5, 1.8),
             (-1.2, -2.2, 2.5, 2.1, 2.2), (1.5, -1.9, 2.2, 2.3, 2.1), (-2.5, .0, 1.9, 1.6, 1.9), (.1, .3, 2.5, 2.0, 2.3), (2.4, .5, 2.0, 1.9, 2.0),
             (-1.4, 2.5, 2.4, 1.9, 2.2), (1.4, 2.7, 2.3, 1.7, 2.1), (-2.4, 4.7, 1.8, 1.5, 1.9), (.2, 4.9, 2.4, 1.6, 2.1), (2.4, 4.8, 1.7, 1.4, 1.8), (-.9, 6.7, 1.9, .9, 1.6), (1.5, 6.8, 1.6, .75, 1.5)]
    for i, (x, z, a, h, d) in enumerate(spots):
        y = deck_y(z) + .05
        fly_rock(r, i, (x, y, z), (a, min(h, 5 - y), d), 100 + i, (4, 5, 4, 6)[i % 4])
    th = math.radians(SLOPE)
    bev.box("COL_Rubble", (6.4, 1.8, 15), (0, 2 + .9 * math.cos(th), -.9 * math.sin(th)), m("conc"), r, bevel=0, rot=(-SLOPE, 0, 0))


@prop("Quarry_Rubble_Gorge", (14, 4.5, 3), 1000, centre=False)
def rubble_gorge(r):
    """Wall of fallen blocks across the gorge, on flat ground. Body: fine debris, Anim_Rock_*: what the blast throws."""
    held(heap(r, 1.0, 1.7, "stone stone_d stone_l", 5, 12, 4, (0, -.02, 0), 6.7, 1.45, rough=.12, peak=1.6))
    spots = [(-5.9, -.1, 2.1, 1.9, 2.4), (-4.1, -.45, 2.3, 2.4, 2.0), (-2.0, -.35, 2.5, 2.1, 2.2), (.2, -.45, 2.3, 2.5, 2.0), (2.3, -.4, 2.4, 2.0, 2.1), (4.3, -.35, 2.2, 2.4, 2.2),
             (6.0, 0, 1.9, 1.8, 2.3)]
    n = 0
    for x, z, a, h, d in spots:
        fly_rock(r, n, (x, 0, z), (a, h, d), 140 + n, (4, 5, 4, 6)[n % 4])
        n += 1
    for x, y, z, a, h, d in ((-5.1, 1.7, .3, 1.9, 1.5, 1.7), (-3.0, 1.8, .2, 2.1, 1.7, 1.8), (-.9, 1.9, .25, 2.2, 1.8, 1.7), (1.3, 1.85, .2, 2.0, 1.6, 1.8), (3.3, 1.8, .3, 2.2, 1.8, 1.7),
                             (5.2, 1.6, .2, 1.8, 1.4, 1.7), (-1.9, 3.2, .3, 1.6, 1.1, 1.4), (.3, 3.3, .3, 1.7, 1.2, 1.4), (2.3, 3.15, .35, 1.5, 1.0, 1.3), (-3.9, 3.0, .35, 1.2, .8, 1.1)):
        fly_rock(r, n, (x, y, z), (a, h, d), 140 + n, 4 if n % 2 else 5)
        n += 1
    col(r, "Rubble", (14, 4, 2.4), (0, 2, 0))


# ================================================================ berms

def berm(r, prof, seed):
    """Low ridge of rock along x, four metres; both ends have the same cross-section, so berms join in a line."""
    g = random.Random(seed)
    end = [(-.44, -.02), (-.36, .3), (-.1, .46), (.2, .42), (.44, -.02)]
    n = len(prof) + 2
    v, f, t = [], [], []
    for k in range(n):
        x = -2 + 4 * k / (n - 1) + (g.uniform(-.12, .12) if 0 < k < n - 1 else 0)
        h, w, o = (1, 1, 0) if k in (0, n - 1) else prof[k - 1]
        for j, (z, y) in enumerate(end):
            q = 0 if k in (0, n - 1) else 1
            v.append((x + q * g.uniform(-.1, .1) * (0 < j < 4), y * (h if y > 0 else 1) * (1 + q * g.uniform(-.08, .08)), z * w + o * q))
    for k in range(n - 1):
        for j in range(4):
            a = k * 5 + j
            q = [a, a + 1, a + 6, a + 5]
            tri = ([q[0], q[1], q[2]], [q[0], q[2], q[3]]) if (j + k) % 2 else ([q[0], q[1], q[3]], [q[1], q[2], q[3]])
            f += tri
            tone = 2 if j in (1, 2) else (0, 1)[(k + j) % 2]
            t += [tone, tone if g.random() < .7 else 0]
    f += [[0, 1, 2, 3, 4], [5 * (n - 1) + i for i in range(5)]]
    t += [0, 0]
    mesh(r, v, f, "stone stone_d stone_l", t)


@prop("Quarry_Berm_A", (4, .7, 1), 170, centre=False)
def berm_a(r):
    berm(r, [(1.42, 1.1, .0), (1.0, .85, -.04), (1.3, 1.05, .03), (.8, .9, 0), (1.46, 1.08, -.02)], 5)
    crag(r, (.55, 0, -.2), (.8, .56, .5), 71, 4)
    crag(r, (-.9, 0, .3), (.42, .3, .36), 73, 5)
    col(r, "Berm", (4, 1.4, .8), (0, .7, 0))


@prop("Quarry_Berm_B", (4, .7, 1), 170, centre=False)
def berm_b(r):
    berm(r, [(.9, .9, .03), (1.45, 1.12, -.02), (1.2, .95, .05), (1.48, 1.0, -.03), (.75, .85, .0)], 8)
    crag(r, (-1.1, 0, -.18), (.9, .56, .52), 75, 4)
    tuft(r, (1.35, 0, -.4), .34, 11)
    col(r, "Berm", (4, 1.4, .8), (0, .7, 0))


# ================================================================ rocks

@prop("Quarry_Rock_A", (4, 3, 3.2), 200, centre=False)
def rock_a(r):
    """The big one: a slab that split along its bed."""
    crag(r, (-.35, 0, .1), (3.3, 2.2, 3.0), 201, 5)
    crag(r, (-.15, 2.0, .2), (2.5, 1.0, 2.1), 203, 4, top=.8, rot=(3, 16, -5))
    crag(r, (1.5, 0, -.5), (1.0, 1.3, 1.9), 205, 4)
    crag(r, (-1.2, 0, -1.25), (.9, .5, .7), 207, 5)
    col(r, "Rock", (3.6, 2.8, 2.7), (0, 1.4, .1))


@prop("Quarry_Rock_B", (2.8, 2, 2.2), 160, centre=False)
def rock_b(r):
    crag(r, (-.2, 0, .1), (2.3, 2.0, 2.0), 211, 4, tilt=.4)
    crag(r, (.95, 0, -.35), (.9, 1.0, 1.3), 213, 5)
    crag(r, (-.9, 0, -.8), (.7, .4, .6), 215, 5)
    col(r, "Rock", (2.5, 1.8, 1.8), (0, .9, .05))


@prop("Quarry_Rock_C", (2.2, 1.1, 1.6), 120, centre=False)
def rock_c(r):
    """Flat, good to hide behind crouched."""
    crag(r, (-.1, 0, .05), (2.0, .85, 1.55), 221, 5, top=.8)
    crag(r, (.1, .72, .1), (1.3, .38, 1.0), 223, 4, top=.85, rot=(0, 20, 4))
    crag(r, (.85, 0, -.45), (.5, .45, .55), 225, 5)
    tuft(r, (-.85, 0, -.6), .4, 12)
    col(r, "Rock", (1.9, 1.05, 1.4), (0, .52, .05))


@prop("Quarry_Rock_D", (1.6, .8, 1.4), 120, centre=False)
def rock_d(r):
    """Three small ones."""
    crag(r, (-.32, 0, .2), (.95, .8, .9), 231, 4)
    crag(r, (.4, 0, .05), (.75, .5, .8), 233, 5)
    crag(r, (-.05, 0, -.5), (.55, .32, .48), 235, 5)
    col(r, "Rock", (1.4, .7, 1.2), (0, .35, .05))


@prop("Quarry_LooseRock", (1.8, 1.8, 1.8), 120)
def loose_rock(r):
    """Rolls: everything hangs under Anim_Roll in its middle."""
    p = grp("Anim_Roll", r, (0, .9, 0))
    g, P = random.Random(9), []
    for i in range(20):                             # evenly spread directions, the corners cut at random
        y = 1 - 2 * (i + .5) / 20
        a, q = i * 2.39996 + g.uniform(-.25, .25), math.sqrt(1 - y * y)
        k = .9 * g.uniform(.93, 1.0)
        P.append((math.cos(a) * q * k, y * .93, math.sin(a) * q * k))
    lo, hi = [min(p_[i] for p_ in P) for i in range(3)], [max(p_[i] for p_ in P) for i in range(3)]
    bm = bmesh.new()
    for q in P:
        bm.verts.new(bev.U(*[((q[i] - lo[i]) / (hi[i] - lo[i]) - .5) * 1.8 for i in range(3)]))
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(10), verts=bm.verts, edges=bm.edges)
    bm.normal_update()
    held(bev._obj("p", bm, ms("stone_d stone stone_l"), (0, 0, 0), (0, 0, 0), p, tone=lambda f: (f.index * 7) % 3))
    col(r, "Rock", (1.5, 1.7, 1.5), (0, .85, 0))


@prop("Quarry_ArenaRock", (3, 2.4, 2), 420, centre=False)
def arena_rock(r):
    """Cover in the arena. Only one State_* is shown at a time: whole, cracked, in pieces."""
    a = group(r, "State_0")
    crag(a, (-.35, 0, .02), (2.3, 2.4, 1.9), 243, 4, tilt=.16, top=.74)
    crag(a, (1.0, 0, .05), (1.0, 1.5, 1.6), 245, 4)
    crag(a, (-1.15, 0, -.45), (.7, .7, .9), 247, 5)
    e = group(r, "State_1")
    crag(e, (-.72, 0, .06), (1.4, 1.85, 1.75), 251, 4, lean=(-.12, 0), tilt=.5)
    crag(e, (.62, 0, .1), (1.25, 1.45, 1.6), 253, 4, lean=(.16, 0), tilt=.6)
    crag(e, (1.24, 0, -.55), (.5, .4, .55), 255, 5)
    crag(e, (-.1, 0, -.72), (.75, .5, .5), 257, 4, yaw=1.2)
    crag(e, (-1.2, 0, -.66), (.45, .3, .5), 259, 5)
    q = group(r, "State_2")
    for i, (x, z, w, h, d) in enumerate(((-.95, .2, 1.0, .62, 1.0), (.05, .35, 1.1, .5, .9), (1.0, .1, .9, .55, 1.0), (-.35, -.55, .8, .36, .7), (.6, -.62, .7, .32, .55), (-1.2, -.65, .5, .26, .5))):
        crag(q, (x, 0, z), (w, h, d), 261 + i, 4 if i % 2 else 5)
    col(r, "Rock", (2.8, 2.4, 1.8), (0, 1.2, 0))


# ================================================================ sawn blocks

def quad_block(r, size, at, seed, holes=0, cuts=0, key="stone_d stone stone_l", rot_y=0.0, chip=True):
    """Sawn cuboid: soft edges, half barrels along the front (-z) and wire marks on the -x side."""
    w, h, d = size
    x, y, z = at
    p = grp("Block", r, (x, y, z), rot_y=rot_y)
    o = b(p, size, (0, h / 2, 0), key, bevel=.07)
    if chip:                                        # a corner broke off
        bm = bmesh.new()
        bm.from_mesh(o.data)
        cut = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=bev.U(w / 2 - .34, h / 2 - .06, -d / 2 + .02),
                                     plane_no=Vector(bev.U(1, 1.15, -.9)).normalized(), clear_outer=True)
        cap_ = bmesh.ops.contextual_create(bm, geom=[e for e in cut["geom_cut"] if isinstance(e, bmesh.types.BMEdge)])["faces"]
        for f in cap_:
            f.material_index = len(o.data.materials) - 1
            f.normal_update()
            if f.normal.dot(Vector(bev.U(1, 1.15, -.9))) < 0:
                f.normal_flip()
        bm.to_mesh(o.data)
        bm.free()
    for i in range(holes):
        px = -w / 2 + w * (i + .7) / (holes + .4)
        L = h * (.62, .5, .7)[i % 3]
        decal(p, [(px - .045, h - .08, -d / 2), (px + .045, h - .08, -d / 2), (px + .045, h - L, -d / 2), (px - .045, h - L, -d / 2)], .015, "stone_s", (0, 0, -1))
    for i in range(cuts):
        q = h * (i + 1) / (cuts + 1)
        decal(p, [(-w / 2, q, -d / 2 + .12), (-w / 2, q + .05, d / 2 - .14), (-w / 2, q + .085, d / 2 - .14), (-w / 2, q + .035, -d / 2 + .12)], .015, "stone_d", (-1, 0, 0))
    return p


def bearers(r, xs, z, L, at=(0, 0)):
    for x in xs:
        b(r, (.22, .2, L), (at[0] + x, .1, at[1] + z), "wood_d wood wood_l", bevel=0)


@prop("Quarry_Block_A", (3, 1.8, 1.9), 170, centre=False)
def block_a(r):
    bearers(r, (-.95, .95), 0, 1.9)
    p = quad_block(r, (3, 1.62, 1.7), (0, .18, 0), 301, 6, 3)
    letter(p, "K", (.55, .5, -.85), .34, "powder", -1)
    col(r, "Block", (3, 1.8, 1.7), (0, .9, 0))


@prop("Quarry_Block_B", (2, 2.4, 1.7), 170, centre=False)
def block_b(r):
    """Stands on end, a wedge still in the split."""
    p = quad_block(r, (2, 2.4, 1.6), (0, 0, 0), 303, 4, 4)
    crag(r, (-.7, 0, -.72), (.45, .3, .26), 305, 5)
    letter(p, "R", (.35, .7, -.8), .34, "powder", -1)
    for x in (-.35, .15):
        b(p, (.09, .3, .16), (x, 2.45 - .1, .2), "steel", bevel=0)
    col(r, "Block", (2, 2.4, 1.6), (0, 1.2, 0))


@prop("Quarry_Block_C", (4, 1.42, 2.1), 170, centre=False)
def block_c(r):
    """Long slab for a lintel, with the chain still around it."""
    bearers(r, (-1.4, 0, 1.4), 0, 2.1)
    quad_block(r, (4, 1.2, 1.9), (0, .18, 0), 307, 0, 2)
    for x in (-1.05, 1.15):
        for a, e in (((x, .22, -.952), (x, 1.4, -.952)), ((x, 1.375, -1.0), (x, 1.375, .97))):
            s(r, a, e, .07 if a[1] < 1 else .1, "steel_d")
    saw_ = [(-1.7, -.6), (-.3, .8)]
    for x0, x1 in saw_:
        for i in range(3):
            y = .5 + i * .26
            decal(r, [(x0, y, -.95), (x1, y + .03, -.95), (x1, y + .065, -.95), (x0, y + .035, -.95)], .015, "stone_d", (0, 0, -1))
    col(r, "Block", (4, 1.4, 1.9), (0, .7, 0))


@prop("Quarry_BlockStack", (4, 3.2, 3.0), 520, centre=False)
def block_stack(r):
    """Five blocks ready for the train to Tungelheim."""
    bearers(r, (-1.6, -.4, .5, 1.6), 0, 3.0)
    quad_block(r, (1.9, 1.4, 2.8), (-1.03, .18, 0), 311, 3, 3)
    quad_block(r, (1.85, 1.25, 2.7), (1.0, .18, .05), 313, 0, 0, "stone stone_l chalk", chip=False)
    for z in (-.8, .8):
        b(r, (3.6, .16, .2), (0, 1.63, z), "wood_d wood wood_l", bevel=0)
    b(r, (1.5, .16, .24), (1.0, 1.49, -.8), "wood_d", bevel=0)
    b(r, (1.5, .16, .24), (1.0, 1.49, .8), "wood_d", bevel=0)
    p = quad_block(r, (2.5, 1.1, 2.0), (-.55, 1.68, .15), 315, 5, 2, rot_y=4)
    letter(p, "K", (.45, .3, -1.0), .32, "powder", -1)
    quad_block(r, (1.05, .9, 1.7), (1.38, 1.68, .1), 317, 0, 0, "stone_d stone_d stone", rot_y=-7, chip=False)
    b(r, (.95, .42, .8), (-.3, 2.98, .3), "stone stone_l chalk", bevel=.05, rot_y=18)
    col(r, "Stack", (4, 1.6, 2.8), (0, .8, 0))
    col(r, "Top", (3.7, 1.4, 1.9), (0, 2.2, .1))


# ================================================================ the Kestrel

def feather(r, root, d, nrm, L, w, key, lift=.1, t=.1, tip=.24):
    """Stone feather: a flat blade with a ridge, d = direction of its tip, nrm = the side it shows."""
    d, n_ = Vector(d).normalized(), Vector(nrm).normalized()
    n_ = (n_ - d * n_.dot(d)).normalized()
    u, R = d.cross(n_) * w / 2, Vector(root)
    e = R + d * L * (1 - tip)
    v = [R - u * .8, R + u * .8, e + u, R + d * L, e - u, R + n_ * lift, e + n_ * lift]
    v += [q - n_ * t for q in v[:5]]
    f = [[0, 5, 6, 4], [5, 1, 2, 6], [4, 6, 3], [6, 2, 3], [0, 1, 5], [7, 8, 9, 10, 11]] + [[i, (i + 1) % 5, 7 + (i + 1) % 5, 7 + i] for i in range(1, 5)]
    keys = key.split()
    tones = [0, len(keys) - 1, 0, len(keys) - 1, 0, 0, 0, 0, 0, 0]
    return held(mesh(r, [tuple(q) for q in v], f, key, tones))


def loft(r, rings, n, key, tone=None, axis="y", yaw=.5):
    """Rings of ellipses: (along, cx, c2, rx, r2); axis y: c2/r2 are z, axis z: c2/r2 are y. Radius 0 = point."""
    v, idx, f, t = [], [], [], []
    for a, cx, c2, rx, r2 in rings:
        if rx <= 0:
            idx.append([len(v)] * n)
            v.append((cx, a, c2) if axis == "y" else (cx, c2, a))
            continue
        idx.append(list(range(len(v), len(v) + n)))
        for i in range(n):
            w = TAU * (i + yaw) / n
            p, q = cx + math.cos(w) * rx, c2 + math.sin(w) * r2
            v.append((p, a, q) if axis == "y" else (p, q, a))
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            f.append(list(dict.fromkeys((idx[k][i], idx[k][j], idx[k + 1][j], idx[k + 1][i]))))
            t.append(tone(k, i) if tone else 0)
    for k in (0, len(rings) - 1):
        if rings[k][3] > 0:
            f.append(idx[k])
            t.append(0)
    return mesh(r, v, f, key, t)


def falcon_head(r, at, yaw):
    """The part Jonas finished: flat crown, brow like a blade, hooked beak, the dark tear under the eye. Looks to -z."""
    h = grp("Head", r, at, rot=(17, yaw, 0))
    # skull, then the shorter face
    loft(h, [(1.5, 0, -.1, .55, .5), (1.05, 0, .02, 1.12, 1.0), (.3, 0, .08, 1.42, 1.22), (-.45, 0, .02, 1.3, 1.1), (-1.0, 0, -.14, .92, .82), (-1.3, 0, -.24, .55, .55)],
         10, "stone_l stone stone_d chalk", lambda k, i: (1 if k < 3 else 3) if 1 <= i <= 3 else (3 if i in (6, 7, 8) else 0), axis="z")
    # beak: cere, hook
    loft(h, [(-1.15, 0, -.2, .52, .5), (-1.5, 0, -.2, .43, .45)], 8, "vein yellow_d", lambda k, i: 1 if i > 3 else 0, axis="z")
    loft(h, [(-1.46, 0, -.22, .38, .4), (-1.9, 0, -.32, .31, .36), (-2.22, 0, -.62, .19, .3), (-2.24, 0, -1.22, 0, 0)], 8, "stone_s rock_d", lambda k, i: 1 if i < 4 else 0, axis="z")
    loft(h, [(-1.2, 0, -.62, .36, .16), (-1.75, 0, -.7, .2, .1)], 6, "stone_s", axis="z")
    for q in (-1, 1):
        # eye: dark socket, golden ring, black pupil. They look forward and to the side
        n_ = Vector((q * .86, .0, -.5)).normalized()
        c0 = Vector((q * 1.1, .2, -.62))
        a = math.degrees(math.atan2(n_.x, n_.z))
        for rad, key, o, th in ((.4, "stone_s", 0, .22), (.31, "vein", .07, .22), (.2, "black", .13, .22)):
            p = c0 + n_ * o
            c(h, rad, th, tuple(p), key, 8, rot=(90, a, 0))
        # brow
        v = [(q * .55, .72, -1.28), (q * 1.12, .52, -1.12), (q * 1.52, .66, -.35), (q * 1.42, .8, .35), (q * .95, 1.05, -.25), (q * .62, .52, -1.1), (q * 1.02, .4, -.9), (q * 1.25, .5, .2)]
        mesh(h, v, [[0, 1, 4], [1, 2, 4], [2, 3, 4], [0, 5, 6, 1], [1, 6, 7, 2], [2, 7, 3], [0, 4, 3, 7, 5], [5, 7, 6]], "stone_l chalk", [1, 1, 1, 0, 0, 0, 0, 0])
        # tear stripe and the feathers behind the cheek
        feather(h, (q * 1.13, -.02, -.66), (q * -.08, -1, .16), (q * .85, 0, -.5), 1.35, .44, "stone_s", .08, .3)
        feather(h, (q * 1.36, .1, .12), (q * -.1, -1, .3), (q, 0, 0), 1.35, .5, "stone_d stone_s", .06, .3)
    for i in range(5):          # feathers of the nape
        x = (i - 2) * .5
        feather(h, (x, .75 - abs(x) * .3, 1.0), (x * .15, -.72, .62), (x * .4, .5, .8), 1.25, .55, "stone stone_l", .07, .16)
    return h


def wing(r, q, done):
    """q = side. The shoulder, the wrist high up and out, three layers of feathers that hang from it."""
    Sh, W = Vector((q * 1.35, 9.5, .55)), Vector((q * 3.35, 12.55, 1.1 if done else .75))
    n_ = Vector((-.42 if done else -.14, .1, -.9)).normalized()          # both turned to the camera
    # arm: shoulder, elbow bulge, wrist
    limb(r, [tuple(Sh + Vector((-q * .5, -.9, .1))), tuple(Sh + Vector((q * .1, .3, -.1))), tuple(Sh.lerp(W, .55) + Vector((0, .1, -.05))), tuple(W), tuple(W + Vector((q * .5, -.75, .22)))],
         [.8, .78, .6, .5, .22], "stone_l stone chalk", 7, tone=lambda k, i: (i * 2 + k) % 3)
    line = lambda t: Sh.lerp(W, t)
    turn = lambda i: n_ + Vector((.05 * (i * 2 % 5 - 2), 0, 0))       # no two blades in one plane
    if done:
        # flight feathers: from the body to the tip, longer and longer, fanning out
        for i in range(11):
            t = i / 10
            root = line(min(1, .12 + t * 1.0)) + (Vector((q * .42, -.35, .16)) * max(0, (t - .85) / .15)) + n_ * (-.1 - .045 * (i % 3) + .012 * i) + Vector((0, -.25, 0))
            a = math.radians(-6 + 17 * t)
            L = 4.4 + 3.1 * math.sin(math.pi * (.18 + .5 * t))
            feather(r, root, (q * math.sin(a), -math.cos(a), .1 + .1 * t), turn(i), L, .66, ("stone_s stone_d", "stone_d stone")[i % 2], .1, .13, .16)
        for i in range(9):
            t = i / 8
            root = line(.1 + t * .95) + n_ * (.17 + .05 * (i % 3) + .012 * i) + Vector((0, -.15, 0))
            a = math.radians(-4 + 14 * t)
            feather(r, root, (q * math.sin(a), -math.cos(a), .1), turn(i + 2), 2.6 + 1.2 * t, .66, ("stone stone_l", "stone_d stone")[i % 2], .1, .13, .22)
        for i in range(8):
            t = i / 7
            root = line(.08 + t * .92) + n_ * (.45 + .05 * (i % 3) + .012 * i) + Vector((0, .0, 0))
            a = math.radians(-2 + 10 * t)
            feather(r, root, (q * math.sin(a), -math.cos(a), .06), turn(i + 1), 1.35 + .5 * t, .62, ("stone_l chalk", "stone stone_l")[i % 2], .1, .13, .3)
        return
    # the other wing is still a slab: only the upper feathers are cut, below them the chalk lines wait
    for i, (t, L) in enumerate(((.1, 1.4), (.24, 1.5), (.38, 1.55), (.52, 1.6), (.66, 1.65), (.8, 1.5), (.94, 1.2))):
        root = line(t) + n_ * (.4 + .045 * (i % 3) + .012 * i)
        feather(r, root, (q * .06, -1, .06), n_, L, .64, ("stone_l chalk", "stone stone_l")[i % 2], .1, .13, .3)
    yaw = math.degrees(math.atan2(-n_.x, -n_.z))
    for (cx, y0, y1, w, d, tn) in ((2.62, 2.4, 11.2, 1.5, 1.0, "stone_d stone stone_l"), (1.5, 3.4, 9.9, 1.2, .9, "stone_s stone_d stone"), (3.72, 5.1, 12.0, .95, .8, "stone_s stone_d stone")):
        b(r, (w, y1 - y0, d), (q * cx, (y0 + y1) / 2, .92 - (cx - 2) * .1), tn, bevel=.08, rot_y=yaw)
    fl = Vector((n_.x, 0, n_.z)).normalized()
    ux = Vector((-fl.z, 0, fl.x))
    base = Vector((q * 2.62, 0, .858)) + fl * .5
    for i in range(4):                              # feathers drawn with chalk on the middle slab
        o = base + ux * (-.52 + .34 * i)
        o = Vector((o.x, 0, o.z))
        fr = Vector((n_.x, 0, n_.z)).normalized()
        y1, y0 = 9.4 - .1 * i, 5.4 + .35 * i
        for a, e in (((0, y1), (0, y0)), ((0, y0), (.17, y0 - .35))):
            A, E = o + ux * a[0] + Vector((0, a[1], 0)), o + ux * e[0] + Vector((0, e[1], 0))
            k = ux * .028
            decal(r, [tuple(A - k), tuple(A + k), tuple(E + k), tuple(E - k)], .03 + .004 * i, "white", tuple(fr))


def talons(r, x, y, z):
    """Shin and four toes that grip the edge of the block at (y, z)."""
    limb(r, [(x, y + 1.5, z + 1.15), (x, y + .75, z + .8), (x, y + .22, z + .62)], [.42, .3, .34], "stone_l stone", 7, tone=lambda k, i: i % 2)
    for a in (-.62, 0, .62):
        d = Vector((math.sin(a), 0, -math.cos(a)))
        p0 = Vector((x, y + .26, z + .6))
        p1, p2, p3 = p0 + d * .5 + Vector((0, .12, 0)), p0 + d * .92 + Vector((0, -.04, 0)), p0 + d * 1.12 + Vector((0, -.5, 0))
        limb(r, [tuple(p0), tuple(p1), tuple(p2)], [.24, .22, .17], "stone_l stone", 6, tone=lambda k, i: i % 2)
        limb(r, [tuple(p2 - d * .06), tuple(p2 + d * .16 + Vector((0, -.06, 0))), tuple(p3)], [.15, .11, 0], "stone_s", 5)


@prop("Quarry_Kestrel", (9.6, 13.6, 8), 5000, centre=False)
def kestrel(r):
    """Jonas Rieker's falcon, looks to -z with its head turned to the camera. Down below and on its left (+x) it is still a block."""
    # --- the raw block: sawn benches, drill marks, a corner that broke away
    b(r, (7.6, 1.2, 6.7), (0, .6, .55), "stone_s stone_d stone", bevel=.12)
    b(r, (6.2, 1.7, 5.5), (-.1, 2.0, .45), "stone_d stone stone_l", bevel=.1)
    b(r, (4.7, 1.55, 4.7), (.15, 3.45, .1), "stone_d stone stone_l", bevel=.1)
    b(r, (1.7, 1.3, 1.9), (2.75, 1.65, -1.55), "stone_s stone_d stone_l", bevel=.08, rot_y=8)
    b(r, (2.1, 1.9, 2.0), (-2.0, 3.6, 2.0), "stone_s stone_d stone_l", bevel=.1, rot_y=-6)      # a corner still higher than the rest
    crag(r, (-2.6, 2.75, -.2), (1.0, .8, 1.3), 411, 4)
    crag(r, (-2.75, 1.1, -2.35), (1.0, .7, .9), 413, 4)
    crag(r, (2.2, 0, 4.0), (1.4, .9, .9), 415, 5)
    b(r, (3.3, 4.6, 1.7), (.05, 6.2, 1.75), "stone_s stone_d stone_l", bevel=.12)      # the back is not freed yet
    b(r, (2.3, 2.4, 1.4), (-.3, 8.9, 1.55), "stone_s stone_d stone", bevel=.12)
    for i in range(9):
        x = -2.75 + i * .5
        decal(r, [(x - .06, 2.75, -2.3), (x + .06, 2.75, -2.3), (x + .06, 1.55 + .2 * (i % 3), -2.3), (x - .06, 1.55 + .2 * (i % 3), -2.3)], .02, "stone_s", (0, 0, -1))
    for i in range(8):
        z = -1.9 + i * .6
        decal(r, [(-3.2, 2.75, z - .06), (-3.2, 2.75, z + .06), (-3.2, 1.6 + .22 * (i % 3), z + .06), (-3.2, 1.6 + .22 * (i % 3), z - .06)], .02, "stone_s", (-1, 0, 0))
    for i, (x, z, w, h) in enumerate(((-3.95, -1.6, .9, .7), (-3.2, -3.0, .9, .5), (.4, -3.1, 1.0, .55), (-4.0, .9, .8, .5), (1.5, -3.3, .6, .35), (-1.3, -3.2, .5, .3))):
        crag(r, (x, 0, z), (w, h, w * .9), 401 + i, 5 if i % 2 else 4)
    # --- body
    prof = [(4.1, 0, .35, 1.35, 1.25), (5.1, 0, .1, 1.72, 1.6), (6.5, 0, -.12, 2.02, 1.85), (7.9, 0, -.3, 2.08, 1.95), (9.1, 0, -.35, 1.85, 1.75), (10.1, 0, -.3, 1.4, 1.42), (11.3, 0, -.3, 1.15, 1.2)]
    loft(r, prof, 12, "stone stone_d stone_l", lambda k, i: (i * 5 + k * 3) % 3)

    def skin(y, a):
        """Point and normal on the chest, a = angle from the front."""
        k = max(i for i in range(len(prof) - 1) if prof[i][0] <= y)
        q = (y - prof[k][0]) / (prof[k + 1][0] - prof[k][0])
        _, _, cz, rx, rz = [u + (w - u) * q for u, w in zip(prof[k], prof[k + 1])]
        slope = (prof[k + 1][4] - prof[k][4]) / (prof[k + 1][0] - prof[k][0])
        return Vector((math.sin(a) * rx * .97, y, cz - math.cos(a) * rz * .97)), Vector((math.sin(a) / rx, -slope / rz, -math.cos(a) / rz)).normalized()
    for k in range(8):                              # breast feathers in rows, every third one with the dark drop of a kestrel
        y = 10.35 - k * .66
        cnt = 6 + (k % 2)
        for i in range(cnt):
            a = math.radians((i - (cnt - 1) / 2) * 27)
            p, n_ = skin(y, a)
            L, w = .98, .3 + .5 * math.sin(math.pi * min(.5, .2 + k * .07))
            dark = (i + k * 2) % 3 == 0 and k > 0
            feather(r, p + n_ * (.03 + .02 * (i % 2) + .017 * (k % 3)), Vector((0, -1, 0)) + n_ * .1, n_, L, w, "stone_d stone_s" if dark else ("stone_l chalk", "stone stone_l")[(i + k) % 2], .09, .16, .42)
    # --- trousers and talons
    for q in (-1, 1):
        loft(r, [(4.75, q * 1.0, -1.5, .4, .4), (5.5, q * 1.05, -1.25, .82, .8), (6.4, q * 1.1, -.95, .9, .95), (7.2, q * .95, -.6, .6, .8)], 8, "stone stone_l stone_d", lambda k, i: (i + k) % 3)
        for i in range(5):
            a = (i - 2) * .55
            d = Vector((math.sin(a) + q * .1, 0, -math.cos(a)))
            feather(r, Vector((q * 1.05, 5.95, -1.12)) + d * .84, Vector((0, -1, 0)) - d * .3, d, 1.2, .5, ("stone_l chalk", "stone stone_l")[i % 2], .07, .16, .4)
        talons(r, q * 1.0, 4.2, -2.1)
    # --- wings, tail, head
    wing(r, -1, True)
    wing(r, 1, False)
    for i in range(5):
        feather(r, (-.8 + i * .4, 5.6, 2.55 + .04 * (i % 2)), ((i - 2) * .06, -1, .2), (0, .2, 1), 4.2, .62, ("stone_d stone", "stone stone_l")[i % 2], .08, .16)
    falcon_head(r, (0, 12.35, -.45), 34)
    # --- scaffold in front of the wing that is not done
    X, Z = (1.85, 4.3), (-2.85, -1.75)
    tops = {(0, 0): 9.3, (1, 0): 11.2, (0, 1): 9.3, (1, 1): 11.2}
    for i in (0, 1):
        for j in (0, 1):
            y0 = 0 if i else 1.2
            s(r, (X[i], y0 if (i, j) != (0, 1) else 2.6, Z[j]), (X[i], tops[i, j], Z[j]), .11, "wood_l")
    for n, y in enumerate((3.9, 6.4, 8.8)):
        for j in (0, 1):
            s(r, (X[0] - .3, y - .1, Z[j] - .06), (X[1] + .2, y - .1, Z[j] - .06), .1, "wood_d")
        for x in (X[0] + .3, X[1] - .3):
            s(r, (x, y - .09, Z[0] - .1), (x, y - .09, Z[1] + .02), .09, "wood_d")
        for i in range(3):
            b(r, (X[1] - X[0] + .4 - .12 * ((i + n) % 3), .07, .32), ((X[0] + X[1]) / 2 + .03 * (i % 2), y - .03, Z[0] + .225 + i * .335), ("wood", "wood_l", "canvas")[(i + n) % 3], bevel=0)
        for y_ in (.95,):
            s(r, (X[0], y + y_, Z[0] + .01), (X[1], y + y_, Z[0] + .01), .07, "wood_l")
            s(r, (X[1] - .01, y + y_ + .016, Z[0]), (X[1] - .01, y + y_ + .016, Z[1]), .07, "wood_l")
    s(r, (X[0], 4.0, Z[0] - .075), (X[1], 6.3, Z[0] - .075), .08, "wood_d")
    s(r, (X[1], 1.0, Z[0] - .075), (X[0] + .2, 3.7, Z[0] - .075), .08, "wood_d")
    s(r, (X[1] + .085, 6.5, Z[1]), (X[1] + .085, 8.7, Z[0]), .08, "wood_d")
    ladder(r, 3.7, Z[0] - .112, 0, 4.9, "wood_l", "x", .5, .5)
    ladder(r, 2.4, Z[0] - .112, 3.95, 7.4, "wood_l", "x", .5, .5)
    # his things: bucket, mallet, a cloth over the rail, plans
    c(r, .2, .34, (2.3, 8.94, -2.3), "steel_d", 8, r2=.25)
    b(r, (.5, .32, .4), (3.85, 6.53, -2.34), "powder_d powder powder", bevel=0)
    s(r, (3.1, 8.82, -2.3), (3.5, 8.9, -2.3), .06, "wood_d")
    b(r, (.16, .16, .3), (3.5, 8.87, -2.3), "steel", bevel=0, rot_y=25)
    cloth(r, [[(2.5 + .45 * i, 9.02 + q_, -2.84 + o) for q_, o in ((-.5, .13), (.74, .09), (.8, 0), (.74, -.1), (-.0 - .22 * (i % 2), -.16))] for i in range(4)], "canvas canvas_d", lambda i, j: i % 2, t=.03)["held"] = True
    col(r, "Block", (7.4, 4.2, 6.2), (0, 2.1, .5))
    col(r, "Body", (4, 10, 4), (0, 9, 0))
    col(r, "Scaffold", (2.7, 3, 1.3), (3.05, 1.5, -2.3))


# ================================================================ what grows here

@prop("Quarry_Pine", (3.8, 4.2, 3.1), 520, centre=False)
def pine(r):
    """Umbrella pine that held on through sixty years of blasting: bent away from the wind, crown in flat cushions."""
    limb(r, [(-.5, -.05, -.1), (-.42, .7, -.05), (-.02, 1.5, .05), (.12, 2.3, .0), (.5, 3.2, .1)], [.34, .22, .19, .16, .09], "wood_d leather wood", 6, tone=lambda k, i: (i + k) % 3)
    limb(r, [(-.02, 1.5, .05), (-.55, 2.05, -.25), (-1.0, 2.75, -.35)], [.13, .1, .05], "wood_d leather", 5, tone=lambda k, i: i % 2)
    limb(r, [(.12, 2.3, 0), (.7, 2.6, -.5), (1.1, 2.9, -.75)], [.1, .08, .04], "wood_d leather", 5, tone=lambda k, i: i % 2)
    limb(r, [(-.2, 1.15, .0), (.3, 1.32, -.42), (.52, 1.28, -.62)], [.07, .05, 0], "wood_l", 4)        # dead stub
    for a in (3.4, 4.6, 5.9, 1.5):
        limb(r, [polar(.12, a, .3, (-.5, 0, -.1)), polar(.38, a + .1, .08, (-.5, 0, -.1)), polar(.7, a + .15, -.06, (-.5, 0, -.1))], [.13, .1, .04], "wood_d leather", 4, tone=lambda k, i: i % 2)
    g = group(r, "Crown")
    for i, (x, y, z, a, h, d, sd) in enumerate(((.55, 3.55, .15, 1.35, .62, 1.25, 2), (-.95, 2.95, -.35, .95, .46, .9, 3), (1.15, 3.05, -.75, .75, .38, .72, 5), (-.1, 3.2, .85, .9, .45, .8, 7))):
        held(bev.blob("p", (a, h, d), (x, y, z), ms("pine_d pine grass_d"), g, sd, .13, 2, squash_below=-h * .35))
    col(r, "Trunk", (.5, 2.4, .5), (-.35, 1.2, 0))


def bush(r, spec, seed, key):
    g = random.Random(seed)
    for i, (x, z, a, h) in enumerate(spec):
        bev.blob("p", (a, h, a * .92), (x, h * .62, z), ms(key), r, seed + i, .2, 2 if i == 0 else 1, squash_below=-h * .6)
    for i in range(5):                              # dry twigs stick out
        a = i * 1.27 + g.uniform(-.2, .2)
        limb(r, [polar(.1, a, .1), polar(spec[0][2] * 1.25, a, spec[0][3] * g.uniform(1.0, 1.7))], [.035, 0], "wood_l", 3)


@prop("Quarry_Bush_A", (1.45, .8, 1.3), 190, centre=False)
def bush_a(r):
    bush(r, [(0, .05, .55, .5), (-.42, -.22, .32, .28), (.4, -.12, .34, .3)], 21, "pine_d grass_d grass")


@prop("Quarry_Bush_B", (1.08, .8, 1.0), 310, centre=False)
def bush_b(r):
    """Broom in flower: yellow tips."""
    g = random.Random(4)
    for i in range(18):
        a, q = i * 2.4, (i + .5) / 18
        R, y = .58 * math.sqrt(q) * g.uniform(.85, 1.0), .8 - .42 * q * g.uniform(.8, 1.2)
        p1 = polar(R, a, y)
        limb(r, [polar(.05, a, -.02), polar(R * .4, a, y * .62), p1], [.03, .045, 0], ("grass_d", "pine")[i % 2], 3)
        for k in range(2):
            p2 = polar(R * (.98 - .22 * k), a + .3 * k, y - .03 - .1 * k)
            held(c(r, .055, .075, p2, ("yellow", "yellow_l")[(i + k) % 2], 3, r2=0, rot=(20 * k, i * 50, 160)))


@prop("Quarry_GrassDry", (.96, .56, .96), 140, centre=False)
def grass_dry(r):
    tuft(r, (-.18, 0, .1), .56, 31, "grass straw", 9, .55)
    tuft(r, (.28, 0, -.1), .42, 32, "straw grass_d", 7, .6)
    tuft(r, (-.05, 0, -.34), .32, 33, "grass straw", 6, .7)
    crag(r, (.16, 0, .3), (.26, .16, .22), 34, 4)


@prop("Quarry_Reeds", (1.35, 1.9, .8), 280, centre=False)
def reeds(r):
    """Stands in the shallow edge of the lake, cattails among the blades."""
    g = random.Random(6)
    v, f, t = [], [], []
    for i in range(20):
        x, z = (i % 7 - 3) * .17 + g.uniform(-.07, .07), (i // 7 - 1) * .24 + g.uniform(-.07, .07)
        h, dx, dz = g.uniform(1.0, 1.75), g.uniform(-.24, .24), g.uniform(-.2, .2)
        w, a = .035, g.uniform(0, 3.1)
        u = Vector((math.cos(a), 0, math.sin(a))) * w
        n_ = Vector((-math.sin(a), 0, math.cos(a))) * w * .8
        P, k = Vector((x, -.02, z)), len(v)
        M = P + Vector((dx * .3, h * .6, dz * .3))
        v += [tuple(q) for q in (P - u, P + u, P + n_, M - u, M + u, M + n_, P + Vector((dx, h, dz)))]
        f += [[k, k + 1, k + 4, k + 3], [k + 1, k + 2, k + 5, k + 4], [k + 2, k, k + 3, k + 5], [k + 3, k + 4, k + 6], [k + 4, k + 5, k + 6], [k + 5, k + 3, k + 6]]
        t += [i % 3] * 6
    held(mesh(r, v, f, "pine grass_d grass", t))
    for x, z, h in ((-.36, .08, 1.62), (.12, -.2, 1.85), (.42, .14, 1.5)):
        s(r, (x, 0, z), (x + .04, h, z), .03, "grass_d")
        held(c(r, .055, .3, (x + .035, h - .1, z), "leather leather_d", 5))
    crag(r, (.5, 0, -.3), (.36, .2, .3), 41, 4)
