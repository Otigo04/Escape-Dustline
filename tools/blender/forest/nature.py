"""Blackpine Forest: everything that grew or froze there, plus the big tree of the winter market.

Snow lies on everything that looks up. The camera looks from (-x, -z) down at 50 degrees, so tops and the -x and -z sides
carry the detail. Crown = what fades when it hides the player.
"""
from forest.kit import *  # noqa: F401,F403

import math
import random

import bmesh
import bpy
from mathutils import Vector

TAU = 2 * math.pi


# ================================================================ helpers

def polar(rad, a, y=0.0, at=(0, 0, 0)):
    return (at[0] + math.cos(a) * rad, at[1] + y, at[2] + math.sin(a) * rad)


def held(o):
    """For parts that rest on others without cutting into them."""
    o["held"] = True
    return o


def shell(r, verts, faces, key, tones=None, up=False):
    """Open mesh whose faces keep to one side: up = every face looks up, else as wound (clockwise seen from outside)."""
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*v)) for v in verts]
    for i, f in enumerate(faces):
        fc = bm.faces.new([vs[j] for j in f])
        fc.material_index = tones[i] if tones else 0
        fc.normal_update()
        if up and fc.normal.z < 0:
            fc.normal_flip()
    return held(bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r))


def limb(r, pts, rads, key, n=5, snow=None, tone=None, thr=.45, yaw=0.0):
    """Tapering branch or trunk through pts, radius per point (0 = pointed). snow: colour of the faces that look up."""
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
    white = len(key.split())
    for k in range(len(P) - 1):
        for i in range(n):
            j = (i + 1) % n
            f = list(dict.fromkeys((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i])))
            c0 = sum((Vector(verts[q]) for q in f), Vector()) / len(f) - (P[k] + P[k + 1]) / 2
            c0 = c0 - (P[k + 1] - P[k]).normalized() * c0.dot((P[k + 1] - P[k]).normalized())
            faces.append(f)
            tones.append(white if snow and c0.length and c0.normalized().y > thr else (tone(k, i) if tone else 0))
    for k, e in ((0, 0), (len(P) - 1, len(P) - 2)):
        if rads[k] > 0:
            faces.append(rings[k])
            tones.append(tone(e, 0) if tone else 0)
    return mesh(r, verts, faces, key + (" " + snow if snow else ""), tones)


def mound(r, at, rx, rz, h, seed, n=8, key="snow snow_d", peak=(0, 0), inner=.55):
    """Low heap of snow with soft foot."""
    g = random.Random(seed)
    v = [(at[0] + math.cos(TAU * i / n) * rx * g.uniform(.86, 1.08), at[1] - .01, at[2] + math.sin(TAU * i / n) * rz * g.uniform(.86, 1.08)) for i in range(n)]
    v += [(at[0] + peak[0] * .6 + math.cos(TAU * (i + .5) / n) * rx * inner * g.uniform(.85, 1.15), at[1] + h * g.uniform(.6, .85),
           at[2] + peak[1] * .6 + math.sin(TAU * (i + .5) / n) * rz * inner * g.uniform(.85, 1.15)) for i in range(n)]
    v.append((at[0] + peak[0], at[1] + h, at[2] + peak[1]))
    f, t = [], []
    for i in range(n):
        j = (i + 1) % n
        f += [[i, j, n + i], [j, n + j, n + i], [n + i, n + j, 2 * n]]
        t += [1 if g.random() < .35 else 0, 0, 0]
    return shell(r, v, f, key, t, up=True)


def cap(r, o, t=.12, thr=.5, key="snow", lip=.05, keep=0.0):
    """Lays a blanket of snow over the faces of o that look up; the faces below it are taken out."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.normal_update()
    todo = {f for f in bm.faces if f.normal.z > thr}
    regions = []
    while todo:
        reg, stack = set(), [todo.pop()]
        while stack:
            f = stack.pop()
            reg.add(f)
            for e in f.edges:
                for q in e.link_faces:
                    if q in todo:
                        todo.discard(q)
                        stack.append(q)
        if sum(f.calc_area() for f in reg) > keep:
            regions.append(reg)
    out, gone = bmesh.new(), []
    for reg in regions:
        gone += list(reg)
        vs = {v for f in reg for v in f.verts}
        rim = {e for f in reg for e in f.edges if sum(q in reg for q in e.link_faces) == 1}
        rv = {v for e in rim for v in e.verts}
        mid = sum((v.co for v in vs), Vector()) / len(vs)
        hi, lo = {}, {}
        for v in vs:
            d = Vector((v.co.x - mid.x, v.co.y - mid.y, 0))
            L = d.length or 1
            hi[v] = out.verts.new(v.co + Vector((0, 0, t)) - (d / L * min(t * .8, L * .3) if v in rv else Vector()))
            if v in rv:
                lo[v] = out.verts.new(v.co + d / L * lip - Vector((0, 0, lip * .5)))
        for f in reg:
            out.faces.new([hi[v] for v in f.verts])
        for f in reg:
            for q in f.loops:
                if q.edge in rim:
                    a, e = q.vert, q.link_loop_next.vert
                    out.faces.new([hi[e], hi[a], lo[a], lo[e]])
    if not gone:
        bm.free()
        out.free()
        return None
    bmesh.ops.delete(bm, geom=gone, context='FACES')
    if bm.faces:
        bm.to_mesh(o.data)
    bm.free()
    out.normal_update()
    q = bev._obj("p", out, ms(key), (0, 0, 0), (0, 0, 0), o.parent, blender_loc=o.location)
    q.rotation_euler = o.rotation_euler
    return held(q)


def rock(r, at, size, seed, n=6, key="rock_d rock rock_l", snow=.12, thr=.6, lean=(0, 0), top=.62, tilt=.24):
    """Crag: steep broken sides, a slanted top. size = (x, y, z), at = middle of its foot, n = corners of the foot."""
    g = random.Random(seed)
    P, a0 = [], g.uniform(0, 1)
    dirn = g.uniform(3.4, 4.4)                      # the top falls to the camera, there its snow can be seen
    turn, reach = [TAU * (i + g.uniform(-.3, .3)) / n for i in range(n)], [g.uniform(.82, 1.04) for _ in range(n)]
    sq = lambda a, e=3.0: (abs(math.cos(a)) ** e + abs(math.sin(a)) ** e) ** (-1 / e)
    for lv, (y, w, k) in enumerate(((-.1, 1.0, n), (.3, 1.02, n), (.74, .5 + top * .5, n), (1.0, top, max(4, n - 2)))):
        for i in range(k):
            a = a0 + (turn[i] if k == n else TAU * (i + g.uniform(-.2, .2)) / k)
            q = sq(a) * w * (reach[i] if k == n else g.uniform(.8, 1.0))
            x, z = math.cos(a) * q, math.sin(a) * q
            fall = tilt * (.5 - .5 * (x * math.cos(dirn) + z * math.sin(dirn)) - .5) if lv > 1 else 0
            h = min(1.0, max(-.1, y + fall * (1 if lv == 3 else .6) + (g.uniform(-.07, .07) if lv in (1, 2) else 0)))
            P.append((at[0] + x * size[0] / 2 + lean[0] * h, at[1] + h * size[1], at[2] + z * size[2] / 2 + lean[1] * h))
    hy = max(q[1] for q in P)
    P = [(x, at[1] + (y - at[1]) * size[1] / (hy - at[1]) if y > at[1] else y, z) for x, y, z in P]
    bm = bmesh.new()
    for q in P:
        bm.verts.new(bev.U(*q))
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(13), verts=bm.verts, edges=bm.edges)
    bm.normal_update()
    o = bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r,
                 tone=lambda f: 0 if f.normal.y < .02 else (2 if f.normal.y > .34 else 1))
    if snow:
        cap(r, o, snow, thr, lip=min(.07, snow * .5))
    return o


# ================================================================ pines

def tier(g, V, F, T, c0, top, rim, R, n, snow, yaw, droop=.12, fat=.1, bare=.12, ragged=.16):
    """One skirt of boughs: every bough has a ridge and hangs, snow on its back, green at the tip, dark below.
    Tones: 0 snow, 1 snow in shade, 2 green, 3 light green, 4 dark. Returns the tips of the boughs."""
    H = top - rim
    k0, m2 = len(V), 2 * n
    V.append((c0[0], top, c0[1]))
    V.append((c0[0], rim + H * .42, c0[1]))
    mid, out, tips = [], [], []
    naked = [g.random() < bare for _ in range(n)]
    for i in range(m2):
        a = yaw + math.pi * (i + (g.uniform(-.2, .2) if i % 2 == 0 else 0)) / n
        if i % 2 == 0:
            L = R * g.uniform(1 - ragged, 1 + ragged * .5)
            s_ = snow * g.uniform(.86, 1.12)
            y = rim - H * droop * g.uniform(.4, 1.5)
            out.append(polar(L, a, y, (c0[0], 0, c0[1])))
            mid.append(polar(L * s_, a, rim + H * ((1 - s_) + fat) - H * droop * .35, (c0[0], 0, c0[1])))
            tips.append(out[-1])
        else:
            L = R * g.uniform(.6, .7)
            out.append(polar(L, a, rim + H * .13, (c0[0], 0, c0[1])))
            mid.append(polar(L * .74, a, rim + H * .4, (c0[0], 0, c0[1])))
    a0 = len(V)
    V += mid + out
    for i in range(m2):
        j = (i + 1) % m2
        no = naked[(i // 2 + i % 2) % n]
        F.append([k0, a0 + i, a0 + j])
        T.append(2 if no else (1 if g.random() < .22 else 0))
        F.append([a0 + i, a0 + m2 + i, a0 + m2 + j, a0 + j])
        T.append(3 if g.random() < .3 else 2)
        F.append([k0 + 1, a0 + m2 + j, a0 + m2 + i])
        T.append(4)
    return tips


def pine_crown(r, tiers, n, seed, key="snow snow_d pine pine_l pine_d", **k):
    """tiers: (top, rim, radius, (x, z), snow share), from below. Each skirt is a closed part of its own."""
    g = random.Random(seed)
    tips = []
    for i, (top, rim, R, at, snow) in enumerate(tiers):
        V, F, T = [], [], []
        nn = n if isinstance(n, int) else n[i]
        tips.append(tier(g, V, F, T, at, top, rim, R, nn, snow, i * 2.4 + g.uniform(0, .5), **k))
        held(mesh(r, V, F, key, T))
    return tips


def foot(r, rad, h, seed, n=6, key="bark bark_d", lean=(0, 0)):
    """Trunk up into the crown, with a heap of snow around it."""
    limb(r, [(0, -.05, 0), (lean[0] * .2, h * .22, lean[1] * .2), (lean[0], h, lean[1])], [rad * 1.55, rad, rad * .7], key, n, tone=lambda k, i: i % 2)
    mound(r, (0, 0, 0), rad * 3.6, rad * 3.4, rad * .95, seed, 6, inner=.5)
    col(r, "Trunk", (rad * 2.4, 2.4, rad * 2.4), (0, 1.2, 0))


@prop("Forest_Pine_A", (4, 7, 4), 450, centre=False)
def pine_a(r):
    """The classic one: full, even, a tree from a picture book."""
    foot(r, .2, 1.9, 3)
    g = group(r, "Crown")
    pine_crown(g, [(2.9, 1.3, 2.3, (0, 0), .88), (4.0, 2.45, 1.9, (.04, .02), .87), (5.0, 3.55, 1.5, (0, .04), .86), (6.0, 4.6, 1.08, (.03, 0), .84),
                   (7.0, 5.5, .68, (0, 0), .7)], (8, 8, 7, 6, 5), 11)


@prop("Forest_Pine_B", (2.9, 9, 3.1), 450, centre=False)
def pine_b(r):
    """Slim spear with short hanging boughs, it leans a little."""
    foot(r, .19, 2.1, 5, lean=(.02, .03))
    g = group(r, "Crown")
    T = []
    for i in range(8):
        q = i / 7
        T.append((2.9 + 6.1 * q, 1.25 + 6.15 * q ** 1.02, 1.32 * (1 - q) ** .85 + .4, (.3 * q * q, .2 * q * q), .85))
    pine_crown(g, T, (6, 6, 6, 6, 6, 5, 5, 4), 23, droop=.26, fat=.13)


@prop("Forest_Pine_C", (6, 11, 6), 450, centre=False)
def pine_c(r):
    """The old giant: bare high trunk with dead stubs, wide uneven storeys with air between them, a broken second top."""
    foot(r, .34, 3.4, 9, 7)
    for a, y, L in ((3.6, 1.75, .9), (4.9, 2.3, .75), (.6, 2.1, .8)):
        limb(r, [polar(.2, a, y), polar(L, a + .1, y - .12)], [.075, 0], "bark_d", 4, "snow")
    g = group(r, "Crown")
    pine_crown(g, [(4.3, 2.75, 3.0, (-.15, -.1), .9), (5.7, 4.1, 2.75, (.22, .1), .9), (6.9, 5.4, 2.2, (-.18, .12), .88), (8.2, 6.6, 1.85, (.12, -.12), .87),
                   (9.4, 7.9, 1.3, (-.05, .05), .84), (11.0, 9.1, .8, (.02, 0), .7)], (8, 8, 8, 7, 6, 5), 37, droop=.3, ragged=.3, bare=.2, fat=.14)


@prop("Forest_Pine_D", (3.7, 5.1, 3.6), 450, centre=False)
def pine_d(r):
    """Young and stout, buried by the snow: its tip bows under the weight."""
    foot(r, .15, 1.2, 13)
    g = group(r, "Crown")
    pine_crown(g, [(2.0, .45, 1.9, (0, 0), 1.0), (3.0, 1.35, 1.6, (-.05, -.04), 1.0), (3.9, 2.35, 1.2, (-.12, -.08), .98), (4.6, 3.3, .78, (-.24, -.16), .95)],
               (8, 8, 7, 6), 41, fat=.2, bare=.03, droop=.08)
    limb(g, [(-.24, 4.2, -.16), (-.3, 4.72, -.2), (-.52, 4.98, -.36), (-.86, 4.8, -.58)], [.2, .17, .13, 0], "pine", 5, "snow", thr=.1)


# ================================================================ other trees

@prop("Forest_Pine_Dead", (2.8, 7, 2.3), 420, centre=False)
def pine_dead(r):
    """Struck by lightning: grey, split top, claws for boughs."""
    limb(r, [(0, -.05, 0), (.03, .6, .02), (.1, 2.6, .05), (0, 4.6, .1), (.12, 6.0, .06), (.2, 7.0, .02)], [.36, .23, .19, .15, .1, 0], "bark_l bark_d bark", 6,
         tone=lambda k, i: (i + k) % 3)
    limb(r, [(.03, 4.8, .1), (-.2, 5.6, -.02), (-.24, 6.35, -.08)], [.11, .08, 0], "bark_l bark_d", 4, tone=lambda k, i: i % 2)
    g = random.Random(8)
    for i in range(9):
        a, y = i * 2.4 + 3.4, 1.7 + i * .47
        L = 1.75 * (1 - i / 14) * g.uniform(.75, 1.05)
        p0, p1, p2 = polar(.05, a, y), polar(L * .55, a + .12, y + .1), polar(L, a - .1, y - .32)
        limb(r, [p0, p1, p2], [.085, .06, 0], "bark_d", 4, "snow", thr=.3)
        if i % 2 == 0:
            limb(r, [p1, polar(L * .95, a + .55, y - .02)], [.045, 0], "bark_d", 3, "snow", thr=.2)
    mound(r, (0, 0, 0), .95, .9, .24, 4, 7)
    col(r, "Trunk", (.5, 2.4, .5), (0, 1.2, 0))


def birch(r, stems, seed, n_twig):
    """White stem with black scars, boughs that rise and let long frozen twigs hang."""
    g = random.Random(seed)
    cr = group(r, "Crown")
    for pts, w in stems:
        P = [Vector(p) for p in pts]
        # thin dark rings between long white pieces
        Q, W, scar = [], [], set()
        for k in range(len(P) - 1):
            f0, f1 = k / (len(P) - 1), (k + 1) / (len(P) - 1)
            Q += [P[k], P[k].lerp(P[k + 1], .5), P[k].lerp(P[k + 1], .5 + .13 / (P[k + 1] - P[k]).length)]
            wide = lambda f: w * (1 - .8 * f) * (1.25 if f == 0 else 1)
            W += [wide(f0), wide((f0 + f1) / 2), wide((f0 + f1) / 2 + .02)]
            i0 = g.randrange(6)
            scar |= {(3 * k + 1, (i0 + q) % 6) for q in range(3)}
        limb(r, [tuple(p) for p in Q + [P[-1]]], W + [.02], "birch bark_d", 6, tone=lambda k, i: 1 if (k, i) in scar or k == 0 and i % 3 == 0 else 0)
        for i in range(n_twig):
            q = .36 + .62 * (i + .5) / n_twig
            f = q * (len(P) - 1)
            k = min(int(f), len(P) - 2)
            p = P[k].lerp(P[k + 1], f - k)
            a = i * 2.4 + g.uniform(-.3, .3) + w * 20
            L = (1.75 - 1.0 * q) * g.uniform(.85, 1.15)
            d = Vector((math.cos(a), 0, math.sin(a)))
            e1, e2 = p + d * L * .5 + Vector((0, L * .5, 0)), p + d * L + Vector((0, L * .42, 0))
            limb(cr, [tuple(p - d * .03), tuple(e1), tuple(e2)], [.06, .05, 0], "bark", 3, "snow", thr=-.1)
            u = Vector((-d.z, 0, d.x))
            for z, sg in enumerate((.5, -.45, .15)[:3 - i % 2]):
                b0 = p.lerp(e1, .9) if z == 0 else e1.lerp(e2, (.4, .4, .9)[z])
                D = L * g.uniform(.55, .85)
                m0, tip = b0 + (d * .22 + u * sg * .6) * D * .5 - Vector((0, D * .25, 0)), b0 + (d * .3 + u * sg * .8) * D * .7 - Vector((0, D, 0))
                limb(cr, [tuple(b0), tuple(m0), tuple(tip)], [0, .075, 0], ("snow_d", "gold_d", "snow")[(i + z) % 3], 3)
    return cr


@prop("Forest_Birch_A", (2.4, 6, 2.5), 450, centre=False)
def birch_a(r):
    birch(r, [([(0, -.05, 0), (.05, 1.3, .02), (-.06, 2.8, .1), (.08, 4.4, .06), (.02, 5.9, .1)], .2)], 5, 11)
    mound(r, (0, 0, 0), .7, .65, .17, 2, 6)
    col(r, "Trunk", (.36, 2.4, .36), (0, 1.2, 0))


@prop("Forest_Birch_B", (3.7, 5.9, 2.1), 600, centre=False)
def birch_b(r):
    """Twin stems from one root."""
    birch(r, [([(-.05, -.05, 0), (-.25, 1.2, .05), (-.6, 2.6, -.05), (-.75, 4.2, .08), (-1.0, 5.1, 0)], .17),
              ([(.12, -.05, .05), (.22, 1.4, .1), (.55, 3.0, .2), (.5, 4.6, .16), (.72, 5.9, .3)], .16)], 9, 5)
    mound(r, (0, 0, 0), .85, .7, .2, 6, 7)
    col(r, "Trunk", (.6, 2.4, .4), (0, 1.2, 0))


@prop("Forest_Stump_A", (1.33, 0.60, 1.22), 220, centre=False)
def stump_a(r):
    """Sawn off, with a cushion of snow that slid half off the rings."""
    for i in range(5):
        a = i * TAU / 5 + .3
        limb(r, [polar(.2, a, .24), polar(.42, a + .05, .1), polar(.64, a + .1, -.06)], [.17, .12, .06], "bark_d bark", 4, tone=lambda k, j: j % 2)
    c(r, .36, .5, (0, .25, 0), "bark bark_d bark_l", 9, r2=.32, tone=lambda f: f.index % 3)
    c(r, .315, .03, (0, .505, 0), "log_l", 9)
    c(r, .17, .02, (-.06, .525, -.05), "log", 7)
    held(mound(r, (.09, .51, .09), .29, .25, .09, 3, 7, inner=.7))
    mound(r, (.1, 0, .1), .66, .62, .15, 8, 7)


@prop("Forest_Stump_B", (1.56, 1.30, 1.52), 190, centre=False)
def stump_b(r):
    """Broken by the storm: splinters stand up at the back."""
    n, g = 9, random.Random(4)
    rev(r, [(-.05, .5), (.16, .38), (.62, .33)], (0, 0, 0), "bark bark_d bark_l", n, tone=lambda k, i: (i + k) % 3)
    for i in range(7):
        a = .1 + i * .36 - .5
        h = (.62, 1.0, 1.3, .92, 1.12, .8, .7)[i]
        limb(r, [polar(.25, a, .4 + .02 * i), polar(.27, a, h)], [.12, 0], "log_l log", 4, tone=lambda k, j: j % 2)
    held(mound(r, (-.03, .6, -.05), .32, .31, .08, 5, 8, inner=.7))
    for a in (3.4, 4.7, 5.7, 1.4):
        limb(r, [polar(.25, a, .24), polar(.72, a + .15, -.06)], [.18, .07], "bark_d", 4, "snow", thr=.6)
    mound(r, (.15, 0, .2), .7, .6, .2, 6, 7)


@prop("Forest_FallenGiant", (14, 2.4, 3), 900)
def fallen(r):
    """Fallen giant along x: the root plate at -x, where the camera sees it, the broken top at +x."""
    g = random.Random(12)
    pts = [(-6.2, 1.05, .1), (-4.4, .92, .05), (-1.5, .8, -.05), (1.8, .66, .05), (4.4, .52, .1), (6.0, .42, .2)]
    rad = [.85, .72, .64, .54, .43, .34]
    limb(r, pts, rad, "bark bark_d bark_l", 9, tone=lambda k, i: (i * 2 + k) % 3)
    # snow along its back, with gaps where the bark shows
    prev = None
    for x0, x1, w in ((-5.6, -3.0, .5), (-2.7, .3, .46), (.8, 3.1, .38), (3.5, 5.6, .3)):
        V, F, m_ = [], [], 5
        for k in range(m_):
            q = k / (m_ - 1)
            x = x0 + (x1 - x0) * q
            i = max(j for j in range(len(pts) - 1) if pts[j][0] <= x)
            t = (x - pts[i][0]) / (pts[i + 1][0] - pts[i][0])
            y, z, R = (pts[i][1] + (pts[i + 1][1] - pts[i][1]) * t, pts[i][2] + (pts[i + 1][2] - pts[i][2]) * t, rad[i] + (rad[i + 1] - rad[i]) * t)
            ww = w * (.35 if k in (0, m_ - 1) else g.uniform(.85, 1.2))
            top = .0 if k in (0, m_ - 1) else .16
            V += [(x, y + R * .72, z - ww * 1.12), (x, y + R + top, z - ww * .45), (x, y + R + top * .9, z + ww * .45), (x, y + R * .72, z + ww * 1.12)]
        for k in range(m_ - 1):
            for j in range(3):
                a = k * 4 + j
                F.append([a, a + 1, a + 5, a + 4])
        shell(r, V, F, "snow", up=True)
    # root plate: a ragged disc of earth with roots like fingers
    n = 11
    ring = [(1.2 if i % 2 else 1.0) * g.uniform(.92, 1.1) for i in range(n)]
    V = [(-6.55, 1.15, .1)] + [(-6.35 + g.uniform(-.12, .12), 1.15 + math.sin(TAU * i / n) * q, .1 + math.cos(TAU * i / n) * q) for i, q in enumerate(ring)] + [(-5.75, 1.1, .1)]
    F = [[0, 1 + i, 1 + (i + 1) % n] for i in range(n)] + [[n + 1, 1 + i, 1 + (i + 1) % n] for i in range(n)]
    mesh(r, V, F, "bark_d bark", [i % 2 for i in range(2 * n)])
    for i in range(10):
        a = TAU * (i + .3) / 10
        L = 1.38 if math.sin(a) < .9 else 1.25
        sy, sz = math.sin(a), math.cos(a)
        limb(r, [(-6.3, 1.15 + sy * .5, .1 + sz * .5), (-6.55, 1.15 + sy * .95, .1 + sz * L * .8), (-6.85 + .3 * (i % 2), max(.02, 1.15 + sy * 1.22), .1 + sz * L)],
             [.24, .17, .05], "bark_l bark", 4, "snow", thr=.75, tone=lambda k, j: j % 2)
    for z, y in ((-.35, 1.5), (.45, 1.85), (.2, .75)):
        rock(r, (-6.6, y - .12, z), (.3, .3, .34), int(y * 10), 5, snow=0)["held"] = True
    for x, a, L in ((-2.6, -1, 1.0), (-.6, 1, 1.15), (1.5, -1, .95), (2.9, 1, 1.0), (4.0, -1, .9)):
        y = .85 - (x + 6) * .035
        limb(r, [(x, y, a * .3), (x + .35, y + .42, a * L * .8), (x + .85, y + .5, a * L * 1.1)], [.13, .09, 0], "bark_d", 4, "snow", thr=.3)
    for i, (x, sg, L) in enumerate(((2.3, -1, 1.35), (3.3, 1, 1.2), (3.9, -1, 1.25), (4.7, 1, 1.1), (5.1, -1, 1.0), (1.2, 1, 1.15))):   # green boughs left
        y, zz = .8 - (x + 6) * .03, sg * .25
        V = [(x, y + .25, zz), (x + .45, y + .5, zz + sg * L * .38), (x + 1.35, y + .12, zz + sg * L), (x - .12, y - .05, zz + sg * L * .6), (x + 1.0, y - .02, zz + sg * L * .35), (x + .5, y - .15, zz + sg * L * .5),
             (x + .3, y + .52, zz + sg * L * .3), (x + .85, y + .42, zz + sg * L * .72)]
        mesh(r, V, [[0, 3, 1], [0, 1, 4], [3, 2, 1], [1, 2, 4], [0, 5, 3], [0, 4, 5], [3, 5, 2], [5, 4, 2]], "pine pine_d pine_l snow", [3, 0, 2, 2, 1, 1, 1, 1])["held"] = True
    for a in range(5):          # splintered top
        q = a * TAU / 5
        limb(r, [(5.85, .42 + math.sin(q) * .16, .2 + math.cos(q) * .16), (6.6 + .35 * (a % 2), .42 + math.sin(q) * .22, .2 + math.cos(q) * .25)], [.14, 0], "log_l log", 4, tone=lambda k, j: j % 2)
    mound(r, (-6.0, 0, .7), .95, .75, .5, 3, 8)
    mound(r, (-2.2, 0, .65), 2.4, .8, .45, 5, 9)
    mound(r, (2.8, 0, -.45), 2.3, .7, .32, 7, 9)
    mound(r, (4.5, 0, .6), 1.6, .7, .3, 9, 8)
    col(r, "Trunk", (10.4, 1.5, 1.3), (-.8, .75, 0))
    col(r, "Roots", (1.3, 2.4, 2.4), (-6.3, 1.2, .1))
    col(r, "Top", (2.4, 1, .8), (5.4, .5, .15))


# ================================================================ rocks

@prop("Forest_Rock_A", (1.47, 0.95, 1.14), 120, centre=False)
def rock_a(r):
    rock(r, (0, 0, 0), (1.4, .85, 1.15), 3, 6, snow=.1)
    rock(r, (-.62, 0, -.42), (.45, .32, .4), 5, 5, snow=.06)
    col(r, "Rock", (1.2, .9, 1), (0, .45, 0))


@prop("Forest_Rock_B", (2.3, 1.63, 2), 170, centre=False)
def rock_b(r):
    rock(r, (.2, 0, .15), (1.9, 1.5, 1.6), 8, 7, snow=.13, lean=(-.15, 0))
    rock(r, (-.75, 0, -.5), (.95, .65, .85), 12, 6, snow=.09)
    mound(r, (.1, 0, -.75), .9, .4, .2, 3, 7)
    col(r, "Rock", (1.8, 1.5, 1.5), (.15, .75, .1))


@prop("Forest_Rock_C", (2.8, 2.6, 2.7), 210, centre=False)
def rock_c(r):
    """Two that lean on each other."""
    rock(r, (.5, 0, .3), (2.0, 2.4, 2.1), 21, 7, snow=.16, lean=(-.25, -.1), top=.65)
    rock(r, (-.75, 0, -.2), (1.6, 1.45, 1.7), 24, 6, snow=.14, lean=(.1, 0))
    rock(r, (.55, 0, -1.1), (.75, .5, .6), 27, 5, snow=.08)
    mound(r, (-.2, 0, -.95), 1.2, .5, .28, 5, 7)
    col(r, "Rock", (2.8, 2.2, 1.9), (0, 1.1, .15))


@prop("Forest_Rock_D", (3.5, 3.4, 3), 290, centre=False)
def rock_d(r):
    """A tooth of stone with steps of snow."""
    rock(r, (.45, 0, .45), (2.3, 3.2, 2.0), 31, 7, snow=.18, lean=(.1, .1), top=.6)
    rock(r, (-.7, 0, .1), (2.2, 2.0, 2.2), 36, 7, snow=.17, lean=(.1, 0))
    rock(r, (.35, 0, -.9), (2.0, 1.1, 1.3), 33, 6, snow=.14)
    rock(r, (-1.55, 0, -1.0), (.8, .55, .7), 39, 5, snow=.08)
    mound(r, (-.6, 0, -1.2), 1.3, .5, .3, 5, 8)
    col(r, "Rock", (3.2, 2.6, 2.6), (0, 1.3, .1))


# foot to top to back, (z, y): the same at both ends, so A and B join in any order
CLIFF = [(-1.95, 0), (-1.75, 1.35), (-1.2, 1.55), (-1.02, 3.1), (-.55, 3.3), (-.38, 4.55), (.1, 4.8), (1.1, 3.5), (2.0, 0)]


def cliff(r, seed, tall, ice=None):
    """Wall of steps along x, the rock face looks to -z, the back is a snow slope. tall: height of the inner stations."""
    g = random.Random(seed)
    nx, nr = len(tall) + 2, len(CLIFF)
    V, F, T = [], [], []
    for i in range(nx):
        x = -4 + 8 * i / (nx - 1)
        end = i in (0, nx - 1)
        jog = 0 if end else (g.uniform(.05, .5) if i % 2 else g.uniform(-.05, .12))
        h = 1 if end else tall[i - 1]
        for k, (z, y) in enumerate(CLIFF):
            fr = k < 6
            if not end:
                z = max(-1.98, z + (jog + g.uniform(-.1, .1) if fr else g.uniform(-.08, .08) if k < 8 else 0))
                y = y * (h + g.uniform(-.05, .05)) if k else 0
            V.append((x + (0 if end or k in (0, nr - 1) else g.uniform(-.18, .18)), min(y, 4.8), z))
    for i in range(nx - 1):
        for k in range(nr - 1):
            a, b_, c0, d = i * nr + k, (i + 1) * nr + k, (i + 1) * nr + k + 1, i * nr + k + 1
            flat = k in (1, 3) or k >= 5
            for f in ([a, b_, c0], [a, c0, d]) if (i + k) % 2 else ([a, b_, d], [b_, c0, d]):
                F.append(f)
                if flat:
                    T.append(4 if k == 7 and g.random() < .4 else 3)
                else:
                    T.append(g.choice((0, 1, 1, 2)))
    F += [[k for k in range(nr)], [(nx - 1) * nr + k for k in range(nr)]]
    T += [0, 0]
    o = mesh(r, V, F, "rock_d rock rock_l snow snow_d", T)
    # overhanging snow at the edges of the steps
    for k, w in ((2, .2), (4, .18), (6, .3)):
        for i in range(nx - 1):
            if g.random() < .22 or ice and abs((V[i * nr][0] + V[(i + 1) * nr][0]) / 2 - ice) < 1.0 and k < 6:
                continue
            e = k - 1
            p, q = Vector(V[i * nr + e]), Vector(V[(i + 1) * nr + e])
            p2, q2 = Vector(V[i * nr + k]), Vector(V[(i + 1) * nr + k])
            up, out = Vector((0, .15, 0)), Vector((0, -.1, -.1))
            p3, q3 = p.lerp(p2, .9), q.lerp(q2, .9)
            c0, c1 = p.lerp(q, .5), p3.lerp(q3, .5)
            ps = [p + out * .3, c0 + out + Vector((0, -.08, 0)), q + out * .3, p.lerp(p3, .3) + up, c0.lerp(c1, .3) + up * 1.5, q.lerp(q3, .3) + up, p3, c1 + up * .5, q3]
            ps = [Vector((max(-4, min(4, v.x)), min(5.0, v.y), v.z)) for v in ps]
            shell(r, [tuple(v) for v in ps], [[0, 1, 4, 3], [1, 2, 5, 4], [3, 4, 7, 6], [4, 5, 8, 7]], "snow_l", up=True)
    for i in range(1, nx - 1, 2):                       # boulders at the foot
        if ice is None or abs(V[i * nr][0] - ice) > 1:
            w = g.uniform(.5, .85)
            rock(r, (V[i * nr][0], 0, -1.62 + w * .1), (w * 1.3, w, .62), seed + i, 5, snow=.07)
    col(r, "Cliff", (8, 5, 2.9), (0, 2.5, -.2))
    return V, nr


@prop("Forest_Cliff_A", (8, 5, 4), 620)
def cliff_a(r):
    cliff(r, 5, (.92, 1.04, .98, .86, 1.0, 1.04, .9, .97))


@prop("Forest_Cliff_B", (8, 5, 4), 620)
def cliff_b(r):
    """With a frozen waterfall."""
    cliff(r, 18, (1.02, .95, .84, .78, .8, .9, 1.04, .98), ice=.4)
    g = random.Random(2)
    n = 6
    rows = [(-.02, 4.05, .55), (-.62, 3.95, .62), (-1.05, 3.0, .7), (-1.3, 1.75, .78), (-1.75, 1.2, .95), (-1.92, 0, 1.15)]
    V, F, T = [], [], []
    for k, (z, y, w) in enumerate(rows):
        for i in range(n):
            q = i / (n - 1) * 2 - 1
            V.append((.4 + q * w, y - (0 if k == 5 else abs(q) * .1), max(-1.99, z - (.22 if i % 2 else 0) * (k > 0) + abs(q) ** 3 * .45)))
    for k in range(len(rows) - 1):
        for i in range(n - 1):
            a = k * n + i
            F.append([a, a + 1, a + n + 1, a + n])
            T.append(3 if k == 0 else (0, 1, 0, 2, 1)[(i + k) % 5])
    o = shell(r, V, F, "ice ice_l ice_d snow", T)
    for p in o.data.polygons:                           # all faces look up or out to the camera
        if p.normal.y < 0 and p.normal.z < .3:
            p.flip()
    for i in range(7):
        x = -.35 + i * .25
        y = 3.2 if i % 2 else 1.95
        L = g.uniform(.5, .95)
        z = -1.2 if i % 2 else -1.62
        c(r, .1, L, (x, y - L / 2, z), "ice_l", 4, r2=0, rot=(180, 0, 0))["held"] = True
    mound(r, (.4, 0, -1.45), 1.5, .5, .22, 7, 9)


@prop("Forest_Den", (12, 5, 9), 2200)
def den(r):
    """Ring of rock, open to -x and -z. The back half is roofed by slabs (Deco_Roof). Walkable up to the back wall."""
    snowy = dict(snow=.18)
    # back and flanks: the ring falls from the back corner (+x, +z) to the mouth
    rock(r, (3.9, 0, 2.7), (4.0, 4.4, 3.4), 51, 7, lean=(-.4, -.3), top=.75, **snowy)
    rock(r, (.6, 0, 3.25), (3.8, 3.9, 2.4), 54, 7, lean=(0, -.3), top=.75, **snowy)
    rock(r, (-2.5, 0, 3.3), (3.1, 3.2, 2.3), 57, 7, lean=(.1, -.2), top=.75, **snowy)
    rock(r, (4.6, 0, -.3), (2.7, 3.5, 3.0), 61, 7, lean=(-.3, 0), top=.75, **snowy)
    rock(r, (4.55, 0, -2.9), (2.6, 2.3, 2.4), 64, 7, top=.7, **snowy)
    rock(r, (-4.6, 0, 3.1), (2.5, 2.1, 2.4), 67, 7, top=.7, **snowy)
    for x, z, w, h, q in ((-5.4, 1.5, 1.2, .9, 70), (3.4, -4.0, 1.3, .8, 73), (5.5, -4.0, 1.0, .7, 76), (-3.2, 1.75, .7, .45, 79)):
        rock(r, (x, 0, z), (w, h, w * .95), q, 11, snow=.09)
    roof = group(r, "Deco_Roof")
    rock(roof, (2.1, 2.75, 1.35), (5.4, 1.15, 4.0), 82, 7, snow=.2, top=.88, key="rock_d rock_d rock")["held"] = True
    rock(roof, (2.6, 3.7, 1.9), (3.7, 1.05, 2.9), 85, 7, snow=.22, top=.8)["held"] = True
    rock(roof, (-.95, 2.6, 2.3), (2.9, .8, 2.5), 88, 6, snow=.17, top=.85, key="rock_d rock_d rock")["held"] = True
    for i, (x, z) in enumerate(((-.4, .72), (.35, -.32), (1.0, -.5), (1.6, -.45), (2.5, -.52), (3.3, -.4), (-1.6, 1.15))):   # teeth over the mouth
        L = (.5, .85, .55, 1.0, .7, .9, .45)[i]
        c(roof, .11, L, (x, 3.08 - L / 2, z + .12), "ice_l", 4, r2=0, rot=(180, 0, 0))["held"] = True
    fl = group(r, "Floor")
    edge = random.Random(21)
    pts = [(-2.6, -1.6), (-.4, -2.9), (2.2, -2.8), (3.6, -1.6), (4.0, 1.9), (2.4, 2.9), (-2.7, 2.9), (-3.9, 1.5)]
    rag = []
    for i, (x, z) in enumerate(pts):                # ragged edge, trodden earth fingers out into the snow
        x1, z1 = pts[(i + 1) % 8]
        rag += [(x, z)] + [(x + (x1 - x) * q + edge.uniform(-.28, .28), z + (z1 - z) * q + edge.uniform(-.3, .3)) for q in (.25, .5, .75)]
    cx, cz = .1, -.2
    shell(fl, [(cx, .02, cz)] + [(x, .02, z) for x, z in rag], [[0, 1 + i, 1 + (i + 1) % len(rag)] for i in range(len(rag))], "bark_d", up=True)
    for x, z, rx, rz, q in ((-3.3, -.7, .8, .5, 1), (-1.7, -2.6, .9, .45, 2), (.9, -3.2, 1.0, .45, 3), (3.1, -2.4, .7, .6, 4)):
        mound(r, (x, 0, z), rx, rz, .13, 40 + q, 8)
    # trampled earth, bedding, bones
    shell(r, [(x * .8 - .1 + .5, .034, z * .7 + .1) for x, z in pts], [list(range(8))], "fur_d", up=True)
    g = random.Random(6)
    for i in range(9):
        a = i * TAU / 9
        limb(r, [(1.9 + math.cos(a) * .75, .08, .9 + math.sin(a) * .62), (1.9 + math.cos(a + .75) * .85, .16, .9 + math.sin(a + .75) * .7)], [.1, .06], "fur fur_l", 4, tone=lambda k, j: j % 2)
    for x, z, a, L in ((-1.2, -1.1, .5, .7), (-.6, -.5, 2.2, .6), (.5, -1.7, 1.2, .75), (-1.9, .3, 1.9, .55), (.1, .6, .2, .65), (2.6, -1.3, 2.7, .6)):
        d = Vector((math.cos(a), 0, math.sin(a))) * L / 2
        p = Vector((x, .1, z))
        s(r, tuple(p - d), tuple(p + d), .07, "bone")
        for q in (-1, 1):
            bx(r, (.15, .11, .15), tuple(p + d * q), "bone", rot_y=40)
    # ribs of a stag at the mouth
    for i in range(5):
        x, h = -2.5 + i * .3, .75 - abs(i - 1.6) * .1
        for sg in (-1, 1):
            limb(r, [(x, .08, -1.75), (x + .04, h * .7, -1.75 + sg * .42), (x + .1, h, -1.75 + sg * .16)], [.055, .045, 0], "bone", 4)
    s(r, (-2.7, .1, -1.75), (-1.1, .1, -1.75), .1, "bone")
    skull(r, (-3.05, .02, -1.95), 1.5)
    # what is left of somebody: a red pack and a scarf
    b(r, (.5, .55, .32), (3.0, .3, -.9), "red", rot=(18, 35, 0), bevel=.05)
    b(r, (.54, .16, .37), (2.98, .56, -.92), "red_d", rot=(18, 35, 0), bevel=0)
    art_strip(r, [(2.6, -1.15), (2.2, -1.0), (1.85, -1.3), (1.4, -1.15)], .17, "red_l")
    # eyes in the cracks of the back wall
    ey = group(r, "Light_Eyes")
    for (x, y, z), w in (((-.35, 1.0, 1.75), .19), ((2.75, .75, .75), .16)):
        for sg in (-1, 1):
            u = Vector((.75, 0, -.35)).normalized() * w * sg
            p = Vector((x, y, z)) + u
            q = Vector((.75, 0, -.35)).normalized()
            shell(ey, [tuple(p - q * .13), tuple(p + Vector((0, .07 + .035 * sg, 0))), tuple(p + q * .13), tuple(p - Vector((0, .06, 0)))], [[0, 1, 2, 3]], "glow_amber")
    for x, z, rx, rz, h, q in ((-4.7, 1.9, 1.2, .8, .4, 1), (4.2, -4.0, 1.5, .45, .35, 2), (-1.2, 4.1, 2.6, .4, .8, 3)):
        mound(r, (x, 0, z), rx, rz, h, q, 9)
    col(r, "Back", (9.8, 4, 2.6), (1.0, 2, 3.25))
    col(r, "Corner", (3.2, 4, 2.0), (4.2, 2, 2.1))
    col(r, "Left", (2.6, 2, 2.2), (-4.6, 1, 3.2))
    col(r, "Right", (2.7, 3, 6.0), (4.65, 1.5, -1.0))
    col(r, "Mouth", (1.6, 1, 1), (3.6, .5, -3.9))
    point(r, "Point_Loot", (.2, .02, .9))
    point(r, "Point_Mouth", (-3.0, .02, -2.6))


def art_strip(r, pts, w, key, y=.055):
    """Ribbon lying on the ground."""
    V = []
    for i, (x, z) in enumerate(pts):
        a, e = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
        d = Vector((e[0] - a[0], 0, e[1] - a[1])).normalized()
        V += [(x - d.z * w / 2, y, z + d.x * w / 2), (x + d.z * w / 2, y, z - d.x * w / 2)]
    return shell(r, V, [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(len(pts) - 1)], key, up=True)


def skull(r, at, k=1.0):
    """Skull of a stag, it looks to -x and -z."""
    q = grp("Skull", r, at, rot_y=225)
    b(q, (.26 * k, .2 * k, .28 * k), (0, .12 * k, -.05 * k), "bone", bevel=.03, taper=.8)
    b(q, (.15 * k, .12 * k, .3 * k), (0, .072 * k, .2 * k), "bone", bevel=0, taper=.7)
    for sg in (-1, 1):
        bx(q, (.05 * k, .06 * k, .09 * k), (sg * .122 * k, .13 * k, .04 * k), "bark_d")
        P = [(sg * .08 * k, .2 * k, -.1 * k), (sg * .3 * k, .42 * k, -.22 * k), (sg * .42 * k, .72 * k, -.16 * k), (sg * .34 * k, .98 * k, -.02 * k)]
        limb(q, P, [.035 * k, .03 * k, .025 * k, 0], "bone", 4)
        for i, d in ((1, (sg * .12, .2, .2)), (2, (sg * .2, .16, .12))):
            limb(q, [P[i], tuple(P[i][j] + d[j] * k for j in range(3))], [.026 * k, 0], "bone", 3)


# ================================================================ standing stones

RUNES = [  # strokes in a 1 x 1.6 field
    ((.5, 0, .5, 1.6), (.5, 1.6, 1, 1.15), (.5, 1.15, 1, .7)),
    ((.1, 0, .1, 1.6), (.9, 0, .9, 1.6), (.1, 1.0, .9, .6)),
    ((.5, 0, .5, 1.6), (.5, 1.0, 0, 1.6), (.5, 1.0, 1, 1.6)),
    ((.5, 0, .5, 1.6), (.05, 1.2, .5, 1.6), (.95, 1.2, .5, 1.6)),
    ((0, .8, .5, 1.6), (.5, 1.6, 1, .8), (1, .8, .5, 0), (.5, 0, 0, .8)),
    ((.2, 0, .2, 1.6), (.2, 1.6, .8, 1.1), (.8, 1.1, .2, .75), (.2, .75, .9, 0)),
]


def menhir(r, at, w, d, h, seed, lean=(0, 0), twist=0.0, runes=(), side=(), size=.3, chip=0.0, lamp="Light_Rune"):
    """Tapered block; its -z face is one flat plane, the runes sit on it (and on the -x face for side)."""
    g = random.Random(seed)
    q = grp("Stone", r, at, rot_y=twist)
    lev = [(-.15, 1.04), (h * .45, 1.0), (h * .86, .86), (h, .52)]
    V, rings = [], []
    ch = .15
    for y, k in lev:
        t = max(0, y / h)
        hw, hd = w / 2 * k, d / 2 * (k * .6 + .4)
        ox, oz = lean[0] * t, lean[1] * t
        slope = chip * (1 if y == h else 0)
        jw = lambda: g.uniform(-.035, .035)
        # flat front (-z) and left (-x); the back is rough
        P = [(-hw + ch * k, -hd), (hw - ch * k, -hd), (hw + jw(), -hd + ch), (hw + jw(), hd - ch), (hw - ch, hd + jw()), (-hw + ch, hd + jw()), (-hw, hd - ch), (-hw, -hd + ch)]
        rings.append(len(V))
        V += [(ox + x, y - slope * (x / hw * .5 + .5), oz + z) for x, z in P]
    F, T = [], []
    for k in range(3):
        for i in range(8):
            a, e = rings[k] + i, rings[k] + (i + 1) % 8
            F.append([a, e, e + 8, a + 8])
            T.append({0: 1, 7: 0, 6: 1, 1: 0}.get(i, g.choice((0, 1, 2))))
    F.append([rings[3] + i for i in range(8)])
    T.append(2)
    o = mesh(q, V, F, "rock_d rock rock_l", T)
    cap(q, o, .13, .5, lip=.05)

    def on(face, u, y):
        """Point on the front (0) or left (7) face, u = metres to the right as the camera sees it."""
        k = next(k for k in range(2, -1, -1) if y >= lev[k][0] - 1e-6)
        t = (y - lev[k][0]) / (lev[k + 1][0] - lev[k][0])
        a, e = (rings[k], rings[k] + 1) if face == 0 else (rings[k] + 6, rings[k] + 7)
        A, E = Vector(V[a]).lerp(Vector(V[a + 8]), t), Vector(V[e]).lerp(Vector(V[e + 8]), t)
        return (A + E) / 2 + (E - A).normalized() * u
    glow = group(q, lamp)
    for face, lst in ((0, runes), (7, side)):
        nrm = Vector((0, 0, -1)) if face == 0 else Vector((-1, 0, 0))
        for i, y0 in lst:
            polys = []
            for x0, a0, x1, a1 in RUNES[i]:
                A, E = on(face, (x0 - .5) * size, y0 + a0 * size), on(face, (x1 - .5) * size, y0 + a1 * size)
                dd = (E - A).normalized()
                n2 = dd.cross(nrm).normalized() * .026
                A, E = A - dd * .015, E + dd * .015
                polys.append([A + n2, E + n2, E - n2, A - n2])
            for z, P in enumerate(polys):
                decal(glow, [tuple(p) for p in P], .0095 + .007 * (len(polys) + 2 + z), "glow_ice", nrm)
            # the groove around it
            for z, P in enumerate(polys):
                mid = sum(P, Vector()) / 4
                decal(q, [tuple(mid + (p - mid) * 1.0 + (p - mid).project((P[0] - P[3]).normalized()) * .9) for p in P], .0095 + .007 * z, "deep", nrm)
    return q


@prop("Forest_StoneCircle_A", (1.60, 3, 1.35), 300, centre=False)
def stone_a(r):
    menhir(r, (0, 0, 0), 1.05, .72, 2.86, 3, lean=(-.06, .1), runes=((0, 1.9), (2, 1.36), (4, .62)), chip=.08)
    mound(r, (.05, 0, .05), .85, .68, .22, 4, 9)
    col(r, "Stone", (1.05, 3, .65), (0, 1.5, .03))


@prop("Forest_StoneCircle_B", (1.80, 3, 1.51), 260, centre=False)
def stone_b(r):
    """Leans, a chip of it lies in the snow."""
    menhir(r, (.12, 0, .1), .9, .8, 2.86, 11, lean=(.3, .16), runes=((5, 1.55), (3, .6)), side=((1, 1.4),), size=.34, chip=.14)
    rock(r, (-.6, 0, -.42), (.55, .4, .45), 7, 5, snow=.07)
    mound(r, (.1, 0, .1), .85, .75, .24, 5, 9)
    col(r, "Stone", (1.0, 3, .85), (.2, 1.5, .15))


@prop("Forest_StoneCircle_C", (3.6, 3, 1.23), 520, centre=False)
def stone_c(r):
    """Gate of two stones with a lintel: passage 1.5 m wide between x = -.75 and .75, 2.2 m high."""
    menhir(r, (-1.12, 0, 0), .74, .72, 2.36, 15, runes=((3, 1.3), (0, .5)), side=((4, 1.25),), size=.28)
    menhir(r, (1.12, 0, 0), .74, .72, 2.36, 19, runes=((1, 1.3), (5, .5)), size=.28, lamp="Light_Rune_R")
    V = [(x * w, y, z * d) for y, w, d in ((2.22, 1.48, .4), (2.4, 1.58, .47), (2.8, 1.5, .45), (2.88, 1.4, .34)) for x, z in ((-1, -1), (-.3, -1.04), (.35, -.97), (1, -1), (1, 1), (.1, 1.05), (-1, 1))]
    F, T = [], []
    for k in range(3):
        for i in range(7):
            a, e = k * 7 + i, k * 7 + (i + 1) % 7
            F.append([a, e, e + 7, a + 7])
            T.append((0, 1, 2, 1, 0, 1, 0)[i] if k == 1 else k // 2 + (i % 2))
    F += [list(range(7)), list(range(21, 28))]
    T += [0, 2]
    o = held(mesh(r, V, F, "rock_d rock rock_l", T))
    cap(r, o, .12, .7, lip=.05)
    for x in (-.8, .8, 1.35):
        c(r, .06, .34, (x, 2.1, -.34), "ice_l", 4, r2=0, rot=(180, 0, 0))["held"] = True
    mound(r, (-1.2, 0, .05), .62, .62, .2, 5, 7)
    mound(r, (1.2, 0, .05), .62, .62, .2, 8, 7)
    col(r, "Stone_L", (.75, 3, .75), (-1.12, 1.5, 0))
    col(r, "Stone_R", (.75, 3, .75), (1.12, 1.5, 0))


# ================================================================ small things of the snow

def drift(r, L, W, H, seed, n=9, bow=.25):
    """Dune of snow along x with a sharp crest: long slope to -z (the wind side), short shaded one to +z."""
    g = random.Random(seed)
    rows = [(-1, 0), (-.45, .5), (.22, 1), (.42, .55), (.72, 0)]
    V, F, T = [], [], []
    for i in range(n):
        q = i / (n - 1) * 2 - 1
        e = max(0, 1 - abs(q) ** 2.2)
        for k, (z, y) in enumerate(rows):
            zz = z * W / 1.72 * (e ** .55) + bow * W * (1 - q * q) - bow * W * .5 + (W * .08)
            V.append((q * L / 2, (y * H * e * g.uniform(.86, 1.0) if y == 1 else y * H * e * g.uniform(.8, 1.15)) if y else -.008, zz))
    m_ = len(rows)
    for i in range(n - 1):
        for k in range(m_ - 1):
            a = i * m_ + k
            for f in ([a, a + 1, a + m_ + 1], [a, a + m_ + 1, a + m_]):
                P = [Vector(V[j]) for j in f]
                if (P[1] - P[0]).cross(P[2] - P[0]).length > 1e-5:
                    F.append(f)
                    T.append(1 if k >= 2 else (2 if k == 1 else 0))
    o = shell(r, V, F, "snow snow_d snow_l", T, up=True)
    return o


@prop("Forest_Drift_A", (4, 0.48, 1.90), 110, centre=False)
def drift_a(r):
    drift(r, 4, 1.9, .5, 3)


@prop("Forest_Drift_B", (3, 0.67, 2.2), 110, centre=False)
def drift_b(r):
    drift(r, 3, 2.2, .7, 8, 8, bow=.1)


@prop("Forest_Drift_C", (6, 0.85, 2.6), 150, centre=False)
def drift_c(r):
    drift(r, 6, 2.6, .95, 14, 12, bow=.32)
    for x, z, a in ((-1.2, -.35, .4), (-.95, -.5, 1.6), (1.5, -.2, 2.6)):   # grass that looks out of it
        limb(r, [(x, .2, z), (x + math.cos(a) * .2, .85, z + math.sin(a) * .2)], [.035, 0], "gold_d", 3)


def bush(r, seed, n, R, H, berries=0):
    g = random.Random(seed)
    for i in range(n):
        a = i * 2.4 + g.uniform(-.2, .2)
        q = .35 + .65 * ((i + .5) / n) ** .6
        tip = polar(R * q, a, H * (1.12 - .55 * q) * g.uniform(.88, 1.08))
        mid = polar(R * q * .5, a + .15, tip[1] * .62)
        limb(r, [(math.cos(a) * .05, 0, math.sin(a) * .05), mid, tip], [.05, .035, 0], "bark", 3)
    # cushions of snow caught in the twigs, green below
    for i in range(6):
        a = i * TAU / 5 + .4
        x, _, z = polar(R * .5 if i < 5 else 0, a)
        y = H * (.5 if i < 5 else .74) * g.uniform(.92, 1.08)
        w = R * (.42 if i < 5 else .48)
        V = [(x, y - w * .5, z)] + [polar(w * g.uniform(.85, 1.15), k * TAU / 6 + i, y + g.uniform(-.05, .02), (x, 0, z)) for k in range(6)]
        V += [polar(w * .62, k * TAU / 3 + i, y + w * .42, (x, 0, z)) for k in range(3)]
        F = [[0, 1 + k, 1 + (k + 1) % 6] for k in range(6)]
        for k in range(3):
            a0, a1, a2 = 1 + 2 * k, 1 + (2 * k + 1) % 6, 1 + (2 * k + 2) % 6
            F += [[a0, a1, 7 + k], [a1, 7 + (k + 1) % 3, 7 + k], [a1, a2, 7 + (k + 1) % 3]]
        F.append([7, 8, 9])
        held(mesh(r, V, F, "pine_d pine snow snow_d", [k % 2 for k in range(6)] + [1, 2, 0, 0, 2, 1, 1, 3, 1] + [2]))
    for i in range(berries):
        k, a = i % 5, i * 2.4 + 2.9
        x, _, z = polar(R * .5, k * TAU / 5 + .4)
        bulb(r, polar(R * .33, a, H * .5 + R * .07, (x, 0, z)), .055, "berry" if i % 3 else "red_l")


@prop("Forest_Bush_A", (1.63, 1.08, 1.61), 270, centre=False)
def bush_a(r):
    bush(r, 4, 9, .95, 1.15)
    mound(r, (0, 0, 0), .7, .65, .16, 3, 7)


@prop("Forest_Bush_B", (1.27, 0.84, 1.33), 420, centre=False)
def bush_b(r):
    """Rowan with red berries, the only red the forest makes itself."""
    bush(r, 9, 8, .75, 1.0, 20)
    mound(r, (0, 0, 0), .55, .5, .14, 5, 6)


@prop("Forest_Reeds", (1.77, 1.66, 1.25), 380, centre=False)
def reeds(r):
    g = random.Random(3)
    for i in range(17):
        a, q = i * 2.4, .72 * math.sqrt((i + .5) / 17)
        x, z = math.cos(a) * q * 1.0, math.sin(a) * q * .75
        h = g.uniform(.75, 1.3)
        lx, lz = g.uniform(.05, .3), g.uniform(-.12, .12)
        limb(r, [(x, -.02, z), (x + lx * .4, h * .7, z + lz * .4), (x + lx, h, z + lz)], [.03, .034, 0], "gold_d" if i % 3 else "plank", 3)
    for x, z, h in ((-.35, -.2, 1.45), (.1, .1, 1.62), (.4, -.25, 1.3), (-.1, .38, 1.4)):
        limb(r, [(x, -.02, z), (x + .1, h, z)], [.022, .014], "plank_d", 3)
        c(r, .062, .3, (x + .085, h - .2, z), "leather_d", 6)
        held(c(r, .1, .09, (x + .09, h - .01, z), "snow", 6, r2=.03))
    mound(r, (0, 0, 0), .85, .62, .14, 5, 9)


@prop("Forest_Icicles", (2, .9, .3), 150)
def icicles(r):
    """Row for the edge of a roof or a rock: hang it with its top (y = 0.9) at the edge."""
    g = random.Random(5)
    n = 9
    V = []
    for i in range(n):
        x = -1 + 2 * i / (n - 1)
        w = .05 if i in (0, n - 1) else .13
        V += [(x, .78 - g.uniform(0, .05), -w), (x, .9 if 0 < i < n - 1 else .84, 0), (x, .78 - g.uniform(0, .04), w)]
    F, T = [], []
    for i in range(n - 1):
        a = i * 3
        F += [[a, a + 1, a + 4, a + 3], [a + 1, a + 2, a + 5, a + 4], [a + 2, a, a + 3, a + 5]]
        T += [0, 0, 1]
    F += [[0, 1, 2], [3 * n - 3, 3 * n - 2, 3 * n - 1]]
    T += [0, 0]
    held(mesh(r, V, F, "snow ice", T))
    for i in range(11):
        x = -.88 + i * .176
        L = (.42, .7, .35, .8, .55, .3, .66, .46, .78, .38, .5)[i]
        c(r, .062, L, (x, .8 - L / 2 - .02, (-.03, .02, 0)[i % 3]), "ice_l ice", 4, r2=0, rot=(180, 0, 0), tone=lambda f: f.index % 2)


# ================================================================ the ice of the lake

HALF = 1.5


def clip(poly, p, n):
    """Part of the polygon on the side of p where n points away from."""
    out = []
    for i in range(len(poly)):
        a, e = poly[i - 1], poly[i]
        da, de = (a[0] - p[0]) * n[0] + (a[1] - p[1]) * n[1], (e[0] - p[0]) * n[0] + (e[1] - p[1]) * n[1]
        if (da > 0) != (de > 0):
            t = da / (da - de)
            out.append((a[0] + (e[0] - a[0]) * t, a[1] + (e[1] - a[1]) * t))
        if de <= 0:
            out.append(e)
    return out


def plates(seeds):
    """Cells around the seeds, together exactly the 3 x 3 m square."""
    sq = [(-HALF, -HALF), (HALF, -HALF), (HALF, HALF), (-HALF, HALF)]
    out = []
    for i, a in enumerate(seeds):
        P = sq
        for j, e in enumerate(seeds):
            if i != j:
                P = clip(P, ((a[0] + e[0]) / 2, (a[1] + e[1]) / 2), (e[0] - a[0], e[1] - a[1]))
        out.append(P)
    return out


def flat(r, polys, y, key, tones=None):
    V, F = [], []
    for P in polys:
        F.append(list(range(len(V), len(V) + len(P))))
        V += [(x, q, z) for (x, z), q in zip(P, y if isinstance(y, (list, tuple)) else [y] * len(P))]
    return shell(r, V, F, key, tones, up=True)


def inset(P, w, edge=True):
    """Moves the sides of a convex polygon inwards; edge=True leaves those on the rim of the tile where they are."""
    out = P
    cx, cz = sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P)
    for i in range(len(P)):
        a, e = P[i - 1], P[i]
        if edge and any(abs(abs(a[k]) - HALF) < 1e-6 and abs(a[k] - e[k]) < 1e-6 for k in (0, 1)):
            continue
        n = Vector((e[1] - a[1], a[0] - e[0]))
        if n.length < 1e-6:
            continue
        n.normalize()
        if n.dot(Vector((a[0] - cx, a[1] - cz))) < 0:
            n = -n
        out = clip(out, (a[0] - n.x * w, a[1] - n.y * w), n)
    return out


def crack(a, e, w, g, steps=3, wide=False):
    """Jagged line, pointed at both ends (wide: only at the far one): polygons for flat()."""
    A, E = Vector(a), Vector(e)
    d = (E - A).normalized()
    n = Vector((-d.y, d.x))
    P = [A.lerp(E, i / steps) + n * (0 if i in (0, steps) else g.uniform(-.07, .07)) for i in range(steps + 1)]
    W = [w / 2 if wide else 0] + [w * g.uniform(.7, 1.0) / 2 * (1 - .5 * i / steps if wide else 1) for i in range(steps - 1)] + [0]
    out = []
    for i in range(steps):
        q = [P[i] - n * W[i], P[i + 1] - n * W[i + 1], P[i + 1] + n * W[i + 1], P[i] + n * W[i]]
        q = [tuple(v) for k, v in enumerate(q) if not (W[i] == 0 and k == 3 or W[i + 1] == 0 and k == 2)]
        out.append(q)
    return out


def floe(r, seeds, dust, veins, lost, seed):
    """The four states lie 1 cm below each other: ice sinks under the load, and they never flicker. They have no sides.
    0 whole, 1 a white star of cracks, 2 loose plates with dark water between them, 3 dark open water with drifting pieces."""
    g = random.Random(seed)
    P = plates(seeds)
    full = [(-HALF, -HALF), (HALF, -HALF), (HALF, HALF), (-HALF, HALF)]
    # 0: calm ice, a breath of snow, a few veins
    s0 = group(r, "State_0")
    flat(s0, [full], .114, "ice")
    for (x, z), rx, rz, a in dust:
        n = 8
        D = [(math.cos(TAU * i / n) * rx * g.uniform(.75, 1.15), math.sin(TAU * i / n) * rz * g.uniform(.75, 1.15)) for i in range(n)]
        flat(s0, [[(x + u * math.cos(a) - v * math.sin(a), z + u * math.sin(a) + v * math.cos(a)) for u, v in D]], .1235, "snow")
    flat(s0, [q for a, e in veins for q in crack(a, e, .05, g)], .133, "ice_l")
    # 1: the first cracks, white, from the middle outwards
    s1 = group(r, "State_1")
    flat(s1, [full], .0945, "ice")
    x0, z0 = g.uniform(-.25, .25), g.uniform(-.25, .25)
    rays, a0 = [], g.uniform(0, 1)
    rays.append([(x0 + math.cos(a0 + TAU * i / 6) * .1, z0 + math.sin(a0 + TAU * i / 6) * .1) for i in range(6)])
    for i in range(6):
        a, L = a0 + TAU * (i + g.uniform(-.2, .2)) / 6, g.uniform(.85, 1.2)
        d = Vector((math.cos(a), math.sin(a)))
        rays += crack((x0 + d.x * .05, z0 + d.y * .05), (x0 + d.x * L, z0 + d.y * L), .11, g, 3, True)
    flat(s1, rays, .104, "snow_l")
    # 2: broken into plates, water shows
    s2 = group(r, "State_2")
    flat(s2, [full], .045, "deep")
    flat(s2, [inset(q, .055) for q in P], .06, "ice_d ice", [i % 3 == 1 for i in range(len(P))])
    flat(s2, [inset(inset(q, .055), .05) if i % 2 else inset(q, .2, False) for i, q in enumerate(P) if i % 3 != 1], .0755, "ice")
    # 3: open water; teeth of ice stay along the rim, pieces drift
    s3 = group(r, "State_3")
    flat(s3, [full], .012, "deep")
    n = 5
    rims = []
    for k in range(4):
        rot = lambda x, z, k=k: ((x, z), (-z, x), (-x, -z), (z, -x))[k]
        W = [.02] + [g.uniform(.07, .34) for _ in range(n - 1)] + [.02]
        top, wall = [], []
        for i in range(n):
            x0, x1 = -HALF + 3 * i / n, -HALF + 3 * (i + 1) / n
            top.append([rot(x0, -HALF), rot(x1, -HALF), rot(x1, -HALF + W[i + 1]), rot(x0, -HALF + W[i])])
            wall.append((rot(x0, -HALF + W[i]), rot(x1, -HALF + W[i + 1])))
        rims += top
        V, F = [], []
        for a, e in wall:
            j = len(V)
            V += [(a[0], .085, a[1]), (e[0], .085, e[1]), (e[0], .005, e[1]), (a[0], .005, a[1])]
            F.append([j, j + 1, j + 2, j + 3])
        o = shell(s3, V, F, "ice_d")
        for p in o.data.polygons:
            if p.normal.x * p.center.x + p.normal.y * p.center.y > 0:
                p.flip()
    flat(s3, rims, .085, "ice")
    for i, q in enumerate(P):
        if i in lost:
            continue
        cx, cz = sum(p[0] for p in q) / len(q), sum(p[1] for p in q) / len(q)
        a, k = g.uniform(-.5, .5), g.uniform(.42, .52)
        D = [(cx * .78 + ((x - cx) * math.cos(a) - (z - cz) * math.sin(a)) * k, cz * .78 + ((x - cx) * math.sin(a) + (z - cz) * math.cos(a)) * k) for x, z in q]
        tx, tz = g.choice((-1, 1)) * g.uniform(.04, .055), g.choice((-1, 1)) * g.uniform(.04, .055)
        hs = [max(.044, .07 + (x - cx * .78) * tx + (z - cz * .78) * tz) for x, z in D]
        low = [(x + (x - cx * .78) * .08, z + (z - cz * .78) * .08) for x, z in D]
        flat(s3, [low], .023 + .005 * (i % 3), "ice_d")
        flat(s3, [D], hs, "ice_l" if i % 2 else "ice")


SEEDS = {
    "A": [(-.9, -1.0), (.2, -.75), (1.1, -.95), (-.45, .05), (.75, .2), (-1.15, .75), (.0, 1.05), (1.05, 1.15)],
    "B": [(-1.05, -.6), (-.1, -1.1), (.95, -.55), (.1, -.05), (-.85, .5), (1.15, .55), (.35, 1.0), (-.6, 1.25)],
    "C": [(-.65, -1.1), (.6, -1.05), (-1.1, -.05), (-.1, -.25), (1.05, -.05), (-.55, .85), (.5, .7), (1.2, 1.2), (-1.3, 1.3)],
}


@prop("Forest_IceFloe_A", (3, .13, 3), 420)
def floe_a(r):
    floe(r, SEEDS["A"], (((.75, .75), .62, .22, .4), ((-.1, .3), .4, .12, .5), ((-.8, -1.1), .45, .16, .3)), (((-1.1, .3), (-.2, -.5)), ((-.2, -.5), (.5, -1.0))), (3, 4), 3)


@prop("Forest_IceFloe_B", (3, .13, 3), 420)
def floe_b(r):
    floe(r, SEEDS["B"], (((-.7, -.65), .6, .2, .5), ((.6, .95), .5, .16, .35)), (((.2, .2), (1.1, -.4)),), (3, 0), 8)


@prop("Forest_IceFloe_C", (3, .13, 3), 420)
def floe_c(r):
    floe(r, SEEDS["C"], (((.85, -.85), .42, .15, .45),), (((-1.0, -.9), (-.1, .1)), ((-.1, .1), (.2, 1.1)), ((-.1, .1), (1.0, .5))), (3, 6), 12)


@prop("Forest_IceFloe_Safe", (3, .2, 3), 160)
def floe_safe(r):
    """The ice that never breaks, the way to the plane: thick pale slab with a raised crust of snow and a trodden trail."""
    g = random.Random(4)
    s0 = group(r, "State_0")
    q = [(-HALF, -HALF), (HALF, -HALF), (HALF, HALF), (-HALF, HALF)]
    V = [(x, 0, z) for x, z in q] + [(x, .125, z) for x, z in q]
    mesh(s0, V, [[i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i] for i in range(4)] + [[4, 5, 6, 7]], "ice_l")
    # crust: a rounded square with a broken rim, it nearly meets the crust of the next tile
    n = 14
    ring = []
    for i in range(n):
        a = TAU * i / n
        k = (abs(math.cos(a)) ** 5 + abs(math.sin(a)) ** 5) ** -.2 * 1.44 * g.uniform(.87, 1.0)
        ring.append((math.cos(a) * k, math.sin(a) * k))
    V = [(x, .118, z) for x, z in ring] + [(x * .9, .185, z * .9) for x, z in ring] + [(x * .5, .17, z * .5) for x, z in ring] + [(0, .165, 0)]
    F, T = [], []
    for i in range(n):
        j = (i + 1) % n
        F += [[i, j, n + j, n + i], [n + i, n + j, 2 * n + j, 2 * n + i], [2 * n + i, 2 * n + j, 3 * n]]
        T += [1, 0, 2]
    shell(s0, V, F, "snow_l snow_d snow", T, up=True)
    # boot prints, one after the other
    for i in range(5):
        x, z = -1.0 + i * .5, .17 if i % 2 else -.17
        flat(s0, [[(x + math.cos(TAU * k / 6) * .17, z + math.sin(TAU * k / 6) * .085) for k in range(6)]], .199, "snow_s")


# ================================================================ the tree of the winter market

def bulb(r, p, w, key):
    x, y, z = p
    v = [(x, y + w * 1.2, z), (x, y - w * 1.2, z), (x - w, y, z), (x, y, z - w), (x + w, y, z), (x, y, z + w)]
    return held(mesh(r, v, [[0, 2, 3], [0, 3, 4], [0, 4, 5], [0, 5, 2], [1, 2, 3], [1, 3, 4], [1, 4, 5], [1, 5, 2]], key))


@prop("Forest_MarketTree", (9, 16, 9), 3200, centre=False)
def market_tree(r):
    """The landmark: 16 m, four chains of lights, balls, a garland of gold and a star."""
    limb(r, [(0, -.05, 0), (0, .8, 0), (0, 3.2, 0)], [.85, .6, .5], "bark bark_d", 8, tone=lambda k, i: i % 2)
    # ring of field stones with a bench of planks around the foot
    rev(r, [(-.02, 1.75), (.5, 1.7), (.56, 1.62), (.56, 1.2), (.3, 1.15)], (0, 0, 0), "rock rock_d rock_l", 14, tone=lambda k, i: (i * 2 + k) % 3)
    rev(r, [(.52, 1.95), (.62, 1.95), (.62, 1.45), (.52, 1.45)], (0, 0, 0), "plank plank_d", 14, tone=lambda k, i: i % 2, closed=True)
    mound(r, (0, .3, 0), 1.3, 1.3, .35, 4, 10)
    g = group(r, "Crown")
    T = []
    n = 9
    for i in range(n):
        q = i / (n - 1)
        rim = 1.95 + 11.0 * q ** .95
        T.append((rim + 2.5 - .25 * q, rim, 3.62 * (1 - q) ** .92 + .7, (0, 0), .97))
    tips = pine_crown(g, T, (13, 13, 12, 11, 10, 9, 8, 7, 5), 77, droop=.1, fat=.1, bare=.05, ragged=.09)
    # bulbs on the tips and between them, in turn on the four chains
    chain = [group(r, f"Light_Chain_{i}") for i in range(4)]
    keys = ("glow_amber", "glow_red", "glow_ice", "glow_amber")
    ball = random.Random(9)
    for i, row in enumerate(tips):
        k = len(row)
        for j, p in enumerate(row):
            e = row[(j + 1) % k]
            c0 = Vector((T[i][3][0], 0, T[i][3][1]))
            P, E = Vector(p), Vector(e)
            w = .2 - .008 * i
            bulb(chain[(i + j) % 4], tuple(P + Vector((0, .05, 0))), w, keys[(i + j) % 4])
            M = (P + E) / 2
            M = Vector((M.x * .76, M.y + .3, M.z * .76))
            # garland sags from tip to tip
            if i % 2 == 0 and i < n - 1:
                limb(g, [tuple(P), tuple(M + Vector((M.x * .06, -.06, M.z * .06))), tuple(E)], [.07, .07, .07], "gold_l gold", 3, tone=lambda k_, j_: j_ % 2)["held"] = True
            elif i < n - 1:
                q = Vector((M.x * 1.02, M.y - .12, M.z * 1.02))
                bulb(g, tuple(q), .3 - .015 * i, ("red", "gold", "red", "cream")[j % 4])
                bulb(chain[(i + j + 2) % 4], tuple(Vector((M.x * .8, M.y + .55, M.z * .8))), w * .85, keys[(i + j + 2) % 4])
    # star: two crossed ones, so it has five points from every side
    st = group(r, "Light_Star")
    for yaw in (0, 90):
        V = [(0, 0, -.16), (0, 0, .16)] + [(math.sin(TAU * i / 10) * (.82 if i % 2 == 0 else .34), math.cos(TAU * i / 10) * (.82 if i % 2 == 0 else .34), 0) for i in range(10)]
        F = [[0, 2 + i, 2 + (i + 1) % 10] for i in range(10)] + [[1, 2 + i, 2 + (i + 1) % 10] for i in range(10)]
        held(mesh(st, V, F, "glow_amber glow_white", [i % 2 for i in range(20)], at=(0, 15.18, 0), rot=(0, 45 + yaw, 0)))
    col(r, "Trunk", (3.2, 3, 3.2), (0, 1.5, 0))
