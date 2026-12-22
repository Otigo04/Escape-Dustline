"""Harvest Fields: the abandoned harvest fair (it took the place of the corn maze). Left from one minute to the next:
faded cream and barn-red stripes, gold straw, sun-bleached wood, a little rust."""
import math
import random

import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

from harvest import kit
from harvest.kit import (prop, group, pivot, decal, cloth, sign, letter, col, point, prism, prismz, sheet_poly, axle, m, ms, b, bx, c, s,
                         mesh, rev, tube, hoop, heap, lumps, stain, ladder, bev, grp, NOTES)
from harvest.fields import straw_tuft, ragged

RAD = math.radians


def polar(R, a, y=0.0):
    return (math.cos(a) * R, y, math.sin(a) * R)


def valance(r, pts, drop, keys="red_f cream_w", tone=None, out=None, t=.035):
    """Pennant edge of an awning: one triangle per stripe along pts, seen from both sides."""
    for i, (a, e) in enumerate(zip(pts, pts[1:])):
        A, E = Vector(a), Vector(e)
        d = (E - A).normalized() * .006
        q = (A + E) / 2 - Vector((0, drop, 0))
        n = (E - A).cross(Vector((0, 1, 0))).normalized() * t / 2
        up = Vector((0, .03, 0))
        f = [A + d + up, E - d + up, E - d - Vector((0, drop * .35, 0)), q, A + d - Vector((0, drop * .35, 0))]
        v = [tuple(p + n) for p in f] + [tuple(p - n) for p in f]
        k = keys.split()[(tone(i) if tone else i % 2)]
        mesh(r, v, [[0, 1, 2, 3, 4], [9, 8, 7, 6, 5], [2, 7, 8, 3], [3, 8, 9, 4], [0, 4, 9, 5], [1, 6, 7, 2]], k)


def bunting(r, p0, p1, sag, n, keys="red_f cream_w gold", size=.2, seed=0, gone=.12):
    """String of little flags between two points."""
    g = random.Random(seed)
    A, E = Vector(p0), Vector(p1)
    at = lambda t: A.lerp(E, t) - Vector((0, sag * 4 * t * (1 - t), 0))
    k = max(3, n // 3)
    tube(r, [tuple(at(i / k)) for i in range(k + 1)], .012, "bleach_d", 3)
    d = (E - A).normalized()
    v, f, tn = [], [], []
    for i in range(n):
        if g.random() < gone:
            continue
        p = at((i + .5) / n)
        q = len(v)
        nn = Vector((-d.z, 0, d.x)).normalized() * .012
        a, e, l = p - d * size * .42, p + d * size * .42, p - Vector((0, size, 0)) + nn * g.uniform(-4, 4)
        v += [tuple(a + nn), tuple(e + nn), tuple(l + nn), tuple(a - nn), tuple(e - nn), tuple(l - nn)]
        f += [[q, q + 1, q + 2], [q + 3, q + 5, q + 4]]
        tn += [i % len(keys.split())] * 2
    o = mesh(r, v, f, keys, tn)
    me = o.data             # two loose skins: turn each away from the other
    for i, p in enumerate(me.polygons):
        w = Vector(bev.U(*(nn if i % 2 == 0 else -nn)))
        if p.normal.dot(w) < 0:
            p.flip()
    o["decal"] = True
    return o


# ================================================================ ferris wheel

CABINS = 8
WR, WY = 5.95, 9.6


def upright(r, steps=48):
    """Turns the wheel once while the cabins stay upright, as the code does it. Reports every part that is hit."""
    bpy.context.view_layer.update()
    wheel = next(o for o in r.children if o.name.startswith("Wheel"))
    loc = wheel.matrix_world.translation
    own = lambda o: kit._owner(o, r)
    all_ = [o for o in kit.meshes(r) if not o.get("axle")]
    still = [kit._tree(o) for o in all_ if own(o) is r]
    rim = [o for o in all_ if own(o) is wheel]
    cabs = {}
    for o in all_:
        if own(o).name.startswith("Cabin_"):
            cabs.setdefault(own(o), []).append(o)
    out = set()
    for i in range(steps):
        T = Matrix.Translation(loc) @ Matrix.Rotation(2 * math.pi * i / steps, 4, Vector((0, 1, 0))) @ Matrix.Translation(-loc)
        rt = [(o, kit._tree(o, T @ o.matrix_world)) for o in rim]
        for o, t in rt:
            if any(t.overlap(q) for q in still):
                out.add(f"Wheel line {o['line']} hits the frame")
        moved = []
        for cab, parts in cabs.items():
            p = cab.matrix_world.translation
            M = Matrix.Translation((T @ p) - p)
            for o in parts:
                t = kit._tree(o, M @ o.matrix_world)
                moved.append((cab, t))
                if any(t.overlap(q) for q in still):
                    out.add(f"{cab.name} line {o['line']} hits the frame")
                for w, q in rt:
                    if t.overlap(q):
                        out.add(f"{cab.name} line {o['line']} hits the wheel line {w['line']}")
        if i < steps // CABINS:
            for k, (ca, ta) in enumerate(moved):
                for cb, tb in moved[k + 1:]:
                    if ca is not cb and ta.overlap(tb):
                        out.add(f"{ca.name} hits {cb.name}")
    return sorted(out)[:12]


def cabin(p, i):
    """Gondola below its hanging point (origin)."""
    body, trim = (("red_f", "cream_w"), ("cream_w", "red_f"), ("blue", "cream_w"), ("cream_w", "gold_d"))[i % 4]
    g = grp("Tilt", p, rot=(0, 0, 15)) if i == 5 else p
    axle(c(p, .078, 1.76, (0, 0, 0), "iron", 6, "z"))
    for q in (-1, 1):
        axle(s(g, (0, .02, q * .5), (0, -.46, q * .5), .07, "iron"))
    # umbrella roof
    rev(g, [(-.44, .8), (-.36, .8), (-.14, .1)], (0, 0, 0), f"{trim} {body}", 8, lambda k, a: a % 2).scale = (.92, .68, 1)
    for x in (-1, 1):
        for z in (-1, 1):
            s(g, (x * .48, -.42, z * .33), (x * .57, -1.2, z * .45), .045, "bleach_d")
    # tub
    bx(g, (1.22, .08, .95), (0, -1.66, 0), "wood")
    for q in (-1, 1):
        bx(g, (1.26, .52, .07), (0, -1.4, q * .465), body)
        bx(g, (1.38, .07, .11), (0, -1.13, q * .465), trim)
        if i == 2 and q > 0:        # the door is gone
            continue
        bx(g, (.07, .5, .9), (q * .615, -1.4, 0), body)
        bx(g, (.11, .07, .93), (q * .615, -1.14, 0), trim)
    for q in (-1, 1):
        if not (i == 2 and q > 0):
            bx(g, (.24, .06, .88), (q * .445, -1.42, 0), "wood_l")
    if i in (0, 3, 6):
        decal(g, [(-.14, -1.4, .5), (0, -1.55, .5), (.14, -1.4, .5), (0, -1.25, .5)], .012, "gold", (0, 0, 1))


@prop("FerrisWheel", (13.5, 16, 6), 4500, own_check=upright)
def ferris(r):
    # ---- two A-frames, feet left and right, the way between them is free
    for q in (-1, 1):
        for x in (-1, 1):
            s(r, (x * 3.75, .3, q * 2.55), (x * .16, WY + .1, q * 1.22), .26, "red_f")
        for y, k in ((3.6, .17), (6.6, .15)):
            t = (y - .3) / (WY - .2)
            x, z = 3.75 + (.16 - 3.75) * t, 2.55 + (1.22 - 2.55) * t
            s(r, (-x, y, q * z), (x, y, q * z), k, "cream_w")
        s(r, (-2.55, 3.6, q * 2.11), (.0, 6.6, q * 1.7), .09, "bleach_d")
        s(r, (2.55, 3.6, q * 2.11), (.0, 6.6, q * 1.72), .09, "bleach_d")
        b(r, (.55, .55, .3), (0, WY, q * 1.24), "iron", bevel=.04)
        c(r, .42, .1, (0, WY, q * 1.42), "gold", 8, "z")
    for x in (-1, 1):
        b(r, (1.3, .34, 5.9), (x * 3.75, .17, 0), "conc_d", bevel=.05)
        b(r, (.5, .26, 5.7), (x * 3.75, .4, 0), "wood_d", bevel=0)
        s(r, (x * 3.25, 1.6, -2.36), (x * 3.25, 1.6, 2.36), .14, "cream_w")      # higher up the cabins swing through
        s(r, (x * 3.7, .5, -2.45), (x * 3.27, 1.6, 0), .07, "bleach_d")
        s(r, (x * 3.7, .5, 2.45), (x * 3.27, 1.6, 0), .07, "bleach_d")
        col(r, "Foot", (1.4, 3, 5.9), (x * 3.6, 1.5, 0))
    # motor and lever beside the right foot, boarding deck beside the left one
    b(r, (.7, .7, 1.0), (2.72, .35, -1.9), "green_w", bevel=.04)
    c(r, .3, .12, (2.72, .5, -1.36), "iron", 9, "z")
    s(r, (2.45, .6, -2.3), (2.2, 1.35, -2.35), .06, "iron")
    bev.blob("p", (.07, .07, .07), (2.2, 1.37, -2.35), m("red"), r, seed=1, subdiv=1, jit=.02)
    b(r, (1.5, .38, 1.9), (-2.5, .19, 1.95), "wood", bevel=0)
    for i in range(4):
        bx(r, (.33, .11, 1.96), (-3.05 + i * .37, .42, 1.95), "bleach" if i % 2 else "wood_l")
    bx(r, (.4, .2, 1.4), (-1.6, .1, 1.95), "bleach_d")
    for z in (1.1, 2.8):
        s(r, (-3.1, .4, z), (-3.1, 1.35, z), .07, "red_f")
        s(r, (-1.85, .4, z), (-1.85, 1.35, z), .07, "red_f")
        s(r, (-3.1, 1.32, z), (-1.85, 1.32, z), .06, "cream_w")
    col(r, "Platform", (2.1, .5, 2), (-2.35, .25, 1.95))
    col(r, "Motor", (.8, .8, 1.3), (2.7, .4, -1.8))
    # ---- the wheel
    w = pivot(r, "Wheel", (0, WY, 0))
    axle(c(w, .17, 2.9, (0, 0, 0), "iron", 8, "z"))
    n = 16
    for q in (-1, 1):
        z = q * .8
        hoop(w, WR, .085, (0, 0, z), "red_f", n, 4, "z")
        hoop(w, 3.3, .05, (0, 0, z), "bleach_d", 8, 4, "z")
        c(w, .62, .12, (0, 0, z), "red_f", 8, "z")
        c(w, .4, .1, (0, 0, z + q * .07), "gold", 8, "z")
        for i in range(8):
            a = math.pi * i / 4
            d = (math.sin(a), math.cos(a))
            s(w, (d[0] * .5, d[1] * .5, z), (d[0] * WR, d[1] * WR, z), .1, "cream_w" if i % 2 else "red_f")
            a2 = a + math.pi / 8
            s(w, (d[0] * 3.3, d[1] * 3.3, z), (math.sin(a2) * WR * .985, math.cos(a2) * WR * .985, z), .062, "bleach_d")
            a3 = a - math.pi / 8
            s(w, (d[0] * 3.3, d[1] * 3.3, z), (math.sin(a3) * WR * .985, math.cos(a3) * WR * .985, z), .04, "bleach_d")
        for i in range(n):      # bulbs, a few are dead
            a = 2 * math.pi * (i + .5) / n
            c(w, .1, .1, (math.sin(a) * WR * .98, math.cos(a) * WR * .98, z + q * .1), "iron" if i in (3, 4, 9, 14) else "amber", 5, "z")
    for i in range(8):
        a = math.pi * i / 4
        s(w, (math.sin(a) * 3.3, math.cos(a) * 3.3, -.8), (math.sin(a) * 3.3, math.cos(a) * 3.3, .8), .08, "bleach_d")
        a2 = a + math.pi / 8
        s(w, (math.sin(a2) * WR * .98, math.cos(a2) * WR * .98, -.8), (math.sin(a2) * WR * .98, math.cos(a2) * WR * .98, .8), .074, "bleach_d")
    for i in range(CABINS):
        a = 2 * math.pi * i / CABINS
        cabin(pivot(w, f"Cabin_{i}", (math.sin(a) * WR, math.cos(a) * WR, 0)), i)
    NOTES["FerrisWheel"] = ("Wheel turns around its local z (axle at y 9.6). Cabin_0..7 are children of Wheel, pivot = hanging point: keep their "
                            "world rotation. Lowest cabin floor 1.95 m above the ground. Free way along z between the feet: x -1.3 to 2.3.")


# ================================================================ carousel

def beast(r, at, yaw, kind, tint, pole=None, rot=None):
    """Carousel animal, nose towards local +z. at = middle of the belly."""
    g = grp("Beast", r, at, yaw, rot)
    hide, dark, deco = tint
    L = {"horse": .56, "pig": .46, "cow": .58, "hen": .3}[kind]
    if kind == "hen":
        bev.blob("p", (.26, .28, .4), (0, 0, 0), ms(f"{dark} {hide} {hide}"), g, seed=4, subdiv=1, jit=.05)
        prism(g, [(.15, .1), (.42, .2), (.44, .55), (.3, .62), (.2, .5)], .09, (0, 0, 0), hide)
        prism(g, [(.43, .4), (.6, .38), (.43, .48)], .04, (0, 0, 0), "gold")
        prism(g, [(.18, .58), (.46, .6), (.42, .74), (.32, .66), (.24, .74)], .025, (0, 0, 0), "red")
        prism(g, [(-.28, .0), (-.65, .42), (-.5, .5), (-.12, .2)], .07, (0, 0, 0), dark)
        for q in (-1, 1):
            s(g, (q * .1, -.2, 0), (q * .1, -.5, .06), .045, "gold")
    else:
        b(g, (.36 if kind == "horse" else .46, .4 if kind == "horse" else .46, L * 2), (0, 0, 0), f"{dark} {hide} {hide}", bevel=.07)
        if kind == "horse":
            prism(g, [(.3, .05), (.56, .0), (.78, .52), (.6, .7), (.42, .5)], .1, (0, 0, 0), hide)
            prism(g, [(.5, .72), (.62, .74), (1.0, .46), (.95, .34), (.7, .42)], .085, (0, 0, 0), hide)
            prism(g, [(.2, .16), (.32, .16), (.6, .72), (.52, .82)], .035, (0, 0, 0), dark)
        elif kind == "pig":
            b(g, (.34, .34, .3), (0, .06, .56), hide, bevel=.05)
            bx(g, (.17, .14, .12), (0, .02, .74), dark)
        else:
            b(g, (.28, .32, .42), (0, .22, .72), hide, bevel=.05)
            b(g, (.24, .18, .1), (0, .14, .94), "cream_d", bevel=0)
            for q in (-1, 1):
                s(g, (q * .1, .3, .66), (q * .26, .5, .68), .05, "bone")
            decal(g, [(.231, -.05, -.3), (.231, .12, -.36), (.231, .15, -.05), (.231, -.06, .02)], .012, dark, (1, 0, 0))
            decal(g, [(-.231, .0, -.1), (-.231, .15, -.05), (-.231, .1, .3), (-.231, -.08, .22)], .012, dark, (-1, 0, 0))
        leg = {"horse": .55, "pig": .26, "cow": .46}[kind]
        for q in (-1, 1):
            for z, sw in ((L * .8, .2 if kind == "horse" else .04), (-L * .8, -.2 if kind == "horse" else -.04)):
                s(g, (q * .12, -.12, z), (q * .12, -.18 - leg, z + sw), .1, hide)
        s(g, (0, .1, -L + .02), (0, -.3 if kind != "pig" else .2, -L - .2 if kind != "pig" else -L - .1), .07 if kind != "pig" else .04, dark)
    # saddle
    w, h = (.42, .16) if kind == "horse" else ((.31, .2) if kind == "hen" else (.52, .19))
    bx(g, (w, .1, .34), (0, h, -.04 if kind != "hen" else -.08), deco)
    if kind != "hen":
        bx(g, (w + .02, .24, .1), (0, .05, -.04), "gold")
    return g


def striped_roof(r, n, R, y0, y1, r1, keys, drop=.42, sag=.0, hole=()):
    """Round tent roof with a pennant edge."""
    grid = [[polar(R, 2 * math.pi * i / n, y0), polar(R * .52, 2 * math.pi * i / n, y0 + (y1 - y0) * (.42 - sag)), polar(r1, 2 * math.pi * i / n, y1)] for i in range(n)]
    cloth(r, grid, keys, lambda i, j: i % 2, .05, hole, closed=True)
    valance(r, [polar(R - .03, 2 * math.pi * i / n, y0 - .02) for i in range(n + 1)], drop, keys)


@prop("Carousel", (9, 6, 9), 3600, spins=(("Spin", "y"),))
def carousel(r):
    top = group(r, "Deco_Roof")
    n = 16
    R = 4.42
    # fixed middle: column with faded mirrors
    c(r, .95, .5, (0, .25, 0), "wood_d", 8)
    c(r, .78, 3.4, (0, 2.1, 0), "cream_w", 8)
    for i in range(8):
        a = 2 * math.pi * (i + .5) / 8
        k = ("glass_l", "red_f", "glass", "red_f", "glass_l", "red_f", "blue_l", "red_f")[i]
        d, u = Vector(polar(1, a)), Vector((-math.sin(a), 0, math.cos(a)))
        A = .78 * math.cos(math.pi / 8)
        decal(r, [tuple(d * A + u * x + Vector((0, y, 0))) for x, y in ((-.2, .85), (.2, .85), (.2, 3.0), (0, 3.2), (-.2, 3.0))], .02, k, tuple(d))
    c(r, .9, .14, (0, 3.62, 0), "gold_d", 8)
    col(r, "Column", (1.7, 3.6, 1.7), (0, 1.8, 0))
    # canopy
    striped_roof(top, n, R, 4.0, 5.5, .3, "red_f cream_w", .5, .06, hole=((3, 0),))
    s(top, polar(R - .03, 2 * math.pi * 3 / n - .03, 3.99), polar(R - .03, 2 * math.pi * 4 / n + .03, 3.99), .045, "bleach_d")
    c(top, .8, .5, (0, 3.93, 0), "wood_d", 8)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(top, polar(.6, a, 4.12), polar(R - .12, a, 3.9), .08, "bleach_d")
    hoop(top, R - .14, .05, (0, 3.93, 0), "bleach_d", n, 4)
    c(top, .42, .24, (0, 5.5, 0), "gold", 8, r2=.2)
    c(top, .1, 1.5, (0, 4.85, 0), "wood_d", 6)
    c(top, .04, .5, (0, 5.75, 0), "gold_d", 5)
    mesh(top, [(0, 5.98, .012), (0, 5.72, .012), (-.42, 5.84, .05), (0, 5.98, -.012), (0, 5.72, -.012), (-.42, 5.84, .03)], [[0, 1, 2], [3, 5, 4], [0, 2, 5, 3], [1, 4, 5, 2], [0, 3, 4, 1]], "red")
    for i in range(8):          # lamps under the rim
        a = 2 * math.pi * (i + .5) / 8
        if i in (2, 5):
            continue
        c(top, .09, .1, polar(R - .14, a, 3.86), "amber", 5)
    # ---- what turns
    sp = pivot(r, "Spin", (0, 0, 0))
    P = 3.9
    rev(sp, [(.05, P - .12), (.36, P), (.42, P - .05), (.42, 1.06), (.05, 1.06)], (0, 0, 0), "red_f gold_d bleach", n, lambda k, i: 0 if k in (0, 4) else (1 if k == 1 else 2), closed=True)
    for i in range(8):
        a = 2 * math.pi * i / 8
        s(sp, polar(1.12, a, .425), polar(P - .1, a, .425), .05, "bleach_d")
    kinds = [("horse", ("cream_w", "bleach_d", "red_f")), ("pig", ("red_l", "red_f", "blue")), ("horse", ("rust", "rust_d", "cream_w")),
             ("cow", ("cream_w", "iron", "red_f")), ("horse", ("grey", "grey_d", "gold_d")), ("hen", ("cream_w", "gold_d", "red_f")),
             None, ("horse", ("bleach", "wood_d", "blue"))]
    for i, e in enumerate(kinds):
        a = 2 * math.pi * i / 8 + .2
        R2 = 2.95 if i % 2 == 0 else 2.55
        x, _, z = polar(R2, a)
        if e is None:       # its horse lies outside: a bent stump of a pole is left
            tube(sp, [(x, .4, z), (x, .95, z), (x + .2, 1.25, z + .1)], .035, "gold_d", 5)
            s(sp, (x, 2.9, z), (x, 3.72, z), .06, "gold_d")
            s(sp, (x, 3.68, z), polar(1.08, a, 3.68), .05, "gold_d")
            continue
        h = {"horse": 1.35, "pig": 1.0, "cow": 1.22, "hen": 1.15}[e[0]] + .12 * (i % 3)
        s(sp, (x, .4, z), (x, 3.72, z), .06, "gold_d")
        s(sp, (x, 3.68, z), polar(1.08, a, 3.68), .05, "gold_d")
        beast(sp, (x, h, z), -math.degrees(a), *e)
    hoop(sp, 1.1, .05, (0, 3.68, 0), "gold_d", 12, 4)
    col(r, "Edge", (7.2, .4, 3.2), (0, .2, 0))
    for y in (45, 90, 135):
        col(r, "Edge", (7.2, .4, 3.2), (0, .2, 0), y)
    # the broken horse in the grass
    beast(r, (3.62, .3, 3.52), 0, "horse", ("cream_w", "bleach_d", "red_f"), rot=(4, 40, 80))
    col(r, "Horse", (.8, .6, 1.5), (3.65, .3, 3.7))
    s(r, (3.3, .06, 3.95), (4.15, .1, 3.2), .06, "gold_d")
    for x, z, a in ((3.0, 4.1, 20), (4.2, 3.9, 70)):
        bx(r, (.4, .1, .1), (x, .05, z), "cream_w", rot_y=a)
    NOTES["Carousel"] = "Spin turns around its local y. The broken horse lies at (3.6, 3.5) and does not turn."


# ================================================================ festival tent

@prop("FestivalTent", (14, 7, 9.2), 3500)
def tent(r):
    top = group(r, "Deco_Roof")
    X, Z, E = 6.8, 4.32, 2.6
    n = 9
    key = "cream_w red_f"
    zs = [-Z + 2 * Z * i / n for i in range(n + 1)]
    g = random.Random(6)
    for q in (-1, 1):
        # side wall: canvas in soft folds, foot turned out
        grid = [[(q * (X + .06), 0, z), (q * (X - (.1 if i % 2 else 0)), 1.3, z), (q * X, E, z)] for i, z in enumerate(zs)]
        cloth(r, grid, key, lambda i, j: i % 2, .05, holes=((6, 0), (6, 1)) if q > 0 else ())
        if q > 0:       # one bay is rolled up
            c(r, .13, zs[7] - zs[6] - .04, (X - .02, 2.36, (zs[6] + zs[7]) / 2), "cream_w", 7, "z")
        col(r, "Side", (.4, 2.6, 2 * Z), (q * X, 1.3, 0))
        for z in (-Z, 0, Z):
            bx(r, (.12, E - .04, .12), (q * (X - .16), E / 2 - .02, z * .97), "bleach_d")
        # gable walls left and right of the 4 m opening
        for e in (-1, 1):
            m_ = 5
            xs = [2.14 + (X - .05 - 2.14) * i / m_ for i in range(m_ + 1)]
            grid = [[(e * x, 0, q * (Z + .05)), (e * x, 1.3, q * (Z - (.08 if i % 2 else 0))), (e * x, E, q * Z)] for i, x in enumerate(xs)]
            cloth(r, grid, key, lambda i, j: i % 2, .05)
            bx(r, (.18, E + .05, .18), (e * 2.1, (E + .05) / 2, q * (Z - .01)), "wood")
            # curtain tied to the post
            ragged(r, .02, 2.5, .17, .1, .15, .1, "red_f red_d", 7, 7 + q + 3 * e, .06, (e * 2.24, 0, q * (Z - .22)))
            hoop(r, .185, .035, (e * 2.24, 1.2, q * (Z - .22)), "gold", 7, 4)
            col(r, "Gable", (X - 2.05, 2.6, .35), (e * (X + 2.05) / 2, 1.3, q * Z))
    # ---- roof: sagging canvas, eaves reach out a little
    prof = [(6.95, 2.52), (5.0, 3.35), (2.6, 4.75), (0, 6.65)]
    rz = [-Z - .14 + (2 * Z + .28) * i / n for i in range(n + 1)]
    wave = lambda i, k: (-.07 if i % 2 else .0) * (1 if k in (1, 2) else 0)
    line = [(-x, y) for x, y in prof[:-1]] + [(x, y) for x, y in reversed(prof)]
    grid = [[(x, y + wave(i, k if k < 4 else 6 - k), z) for k, (x, y) in enumerate(line)] for i, z in enumerate(rz)]
    cloth(top, grid, key, lambda i, j: i % 2, .06, holes=((2, 1), (6, 4)))
    # torn flaps at the holes
    for (i, k, side) in ((2, 1, -1), (6, 4, 1)):
        z = (rz[i] + rz[i + 1]) / 2
        x0, y0 = line[k] if side < 0 else line[k + 1]
        for e in (-.25, .22):
            sheet_poly(top, [(x0, y0 - .02, z + e - .18), (x0, y0 - .02, z + e + .18), (x0 - side * .1, y0 - .75 - e, z + e * 1.3)], .03, "cream_w" if i % 2 == 0 else "red_f", (side, .2, 0), True)
    for q in (-1, 1):
        valance(top, [(q * 6.96, 2.52, z) for z in rz], .3, "cream_w red_f")
        # gable triangle, closed above the opening
        gx = [-6.6, -5.0, -3.4, -2.05, 0, 2.05, 3.4, 5.0, 6.6]
        def h(x):
            x = abs(x)
            for (x1, y1), (x0, y0) in zip(prof, prof[1:]):
                if x0 <= x <= x1:
                    return y0 + (y1 - y0) * (x - x0) / (x1 - x0) - .09
            return 2.6
        grid = [[(x, 2.57, q * (Z - .02)), (x, max(2.62, h(x)), q * (Z - .02))] for x in gx]
        cloth(top, grid, "red_f cream_w", lambda i, j: i % 2, .05)
        bx(top, (4.54, .14, .16), (0, 2.69, q * (Z + .02)), "wood")
        valance(top, [(x, 2.6, q * (Z + .1)) for x in (-2.0, -1.5, -1.0, -.5, 0, .5, 1.0, 1.5, 2.0)], .22, "gold red_f")
        # wreath over the way in
        hoop(top, .55, .13, (0, 3.75, q * (Z + .06)), "gold_d", 10, 5, "z")
        for k in range(5):
            a = 2 * math.pi * k / 5 + .3
            straw_tuft(top, (math.cos(a) * .55, 3.75 + math.sin(a) * .55, q * (Z + .12)), (math.cos(a), math.sin(a), q * .3), .3, 4, k, "gold_l gold", .03)
    c(top, .06, .6, (0, 6.75, 0), "gold_d", 5)
    mesh(top, [(0, 7.02, .012), (0, 6.78, .012), (.45, 6.9, .04), (0, 7.02, -.012), (0, 6.78, -.012), (.45, 6.9, .02)], [[0, 2, 1], [3, 4, 5], [0, 3, 5, 2], [1, 2, 5, 4], [0, 1, 4, 3]], "red")
    # ---- inside: four poles, bunting, lamps, straw, a small stage
    for x in (-3.1, 3.1):
        for z in (-2.3, 2.3):
            c(r, .11, 2.58, (x, 1.29, z), "bleach", 7)
            for k in range(3):
                c(r, .125, .22, (x, .5 + k * .8, z), "red_f", 7)
            c(top, .1, 1.95, (x, 3.5, z), "bleach", 7)
            col(r, "Pole", (.36, 2.6, .36), (x, 1.3, z))
    for z in (-2.3, 2.3):
        bunting(top, (-3.1, 3.6, z), (3.1, 3.6, z), .45, 14, seed=int(z * 10))
    for x in (-3.1, 3.1):
        s(top, (x, 4.25, -Z + .1), (x, 4.25, Z - .1), .1, "bleach_d")
        bunting(top, (x, 3.7, -2.3), (x, 3.7, 2.3), .35, 10, seed=int(x * 10))
    for z in (-1.9, 1.9):
        s(top, (0, 4.1, z), (0, 6.6, z), .03, "iron")
        c(top, .24, .18, (0, 4.05, z), "iron", 8, r2=.08)
        c(top, .1, .1, (0, 3.94, z), "amber", 6)
        point(r, "Light", (0, 3.7, z))
    b(r, (1.7, .31, 3.2), (5.7, .155, -.6), "wood", bevel=0)
    for i in range(5):
        bx(r, (.31, .08, 3.26), (5.02 + i * .34, .34, -.6), "bleach" if i % 2 else "wood_l")
    b(r, (.5, .5, .5), (5.9, .62, -1.4), "red_f", bevel=.03)
    c(r, .3, .22, (5.7, .475, .2), "cream_w", 9)
    c(r, .31, .05, (5.7, .572, .2), "gold_d", 9)
    col(r, "Stage", (1.8, .4, 3.3), (5.7, .2, -.6))
    for x, z, q, sd in ((-1.0, 1.2, .8, 1), (1.3, -2.6, .65, 2), (-4.9, -2.9, .8, 3)):
        bev.patch("p", q, (x, 0, z), m("straw_d"), r, 8, sd, .03)
    b(r, (1.2, .5, .6), (-5.7, .25, 3.1), "straw straw_d straw_l", bevel=.05, rot_y=12)
    b(r, (1.2, .5, .6), (-5.8, .25, 2.2), "straw straw_d straw_l", bevel=.05, rot_y=-5)
    col(r, "Bales", (1.5, .55, 1.7), (-5.75, .27, 2.65))


# ================================================================ stalls

def stall(r, back="bleach", torn=None):
    """Shell of a fair stall, 4 x 3 x 2.5: counter in front, back wall, striped awning. Returns nothing, the goods come on top."""
    for x in (-1.8, 1.8):
        bx(r, (.12, 2.55, .12), (x, 1.275, .62), "wood")
        bx(r, (.12, 2.86, .12), (x, 1.43, -.98), "wood")
        bx(r, (.07, .95, 1.5), (x, .475, -.18), "red_f")
        s(r, (x, 2.53, .68), (x, 2.8, -1.02), .1, "wood_d")
    bx(r, (3.62, 2.3, .08), (0, 1.22, -.98), back)
    for i in range(5):
        bx(r, (.05, 2.26, .12), (-1.44 + i * .72, 1.21, -.98), "bleach_d")
    # striped counter
    bx(r, (3.5, .88, .1), (0, .44, .72), "cream_w")
    for i in range(5):
        bx(r, (.35, .86, .14), (-1.4 + i * .7, .43, .72), "red_f")
    bx(r, (3.84, .09, .62), (0, .92, .62), "wood_l")
    bx(r, (3.88, .115, .07), (0, .92, .95), "wood_d")
    xs = [-2 + i * .5 for i in range(9)]
    g = random.Random(torn or 1)
    grid = [[(x, 2.98, -1.2), (x, 2.8 - (.05 if i % 2 else 0), 0), (x, 2.5, 1.18)] for i, x in enumerate(xs)]
    cloth(r, grid, "red_f cream_w", lambda i, j: i % 2, .05, holes=((torn, 1),) if torn is not None else ())
    if torn is not None:
        x = xs[torn] + .25
        sheet_poly(r, [(x - .23, 2.775, -.05), (x + .23, 2.775, -.05), (x + .05, 2.2, .16)], .03, "cream_w" if torn % 2 else "red_f", (0, .2, 1), True)
    valance(r, [(x, 2.5, 1.17) for x in xs], .28, "red_f cream_w")
    bx(r, (3.78, .1, .14), (0, 2.55, .62), "wood_d")
    bx(r, (3.78, .1, .14), (0, 2.86, -.98), "wood_d")
    col(r, "Counter", (3.9, 1.1, .75), (0, .55, .65))
    col(r, "Back", (3.8, 2.4, .25), (0, 1.2, -.98))
    for x in (-1.8, 1.8):
        col(r, "Side", (.2, 1.1, 1.5), (x, .55, -.2))


@prop("FairStall_A", (4, 3, 2.5), 1500)
def stall_a(r):
    """Shooting gallery: tin crows on three rails, some shot down."""
    stall(r, "green_w", 5)
    g = random.Random(3)
    for k, y in enumerate((1.12, 1.55, 1.98)):
        bx(r, (3.4, .05, .22), (0, y, -.82), "wood_d")
        for i in range(5):
            if (k, i) in ((0, 1), (1, 4), (2, 2)):
                continue
            x = -1.3 + i * .65 + (.15 if k % 2 else 0)
            fall = (k, i) in ((0, 3), (2, 0))
            p = grp("Crow", r, (x, y + (.03 if not fall else .06), -.8), rot=(0, 0, 0) if not fall else (0, 0, 84))
            pr = [(-.17, .1), (-.02, .06), (.08, .1), (.11, .2), (.2, .21), (.11, .27), (.05, .3), (-.01, .25), (-.06, .18)]
            prismz(p, pr, -.012, .012, "iron")
            bx(p, (.03, .14, .044), (0, .04, 0), "steel_d")
            decal(p, [(.03, .23, .012), (.06, .23, .012), (.045, .26, .012)], .008, "cream_w", (0, 0, 1))
    # round target on the back wall between the rails, prizes: straw dolls
    for x in (-1.0, .55):       # rifles on the counter, chained
        a = 8 if x < 0 else -14
        p = grp("Rifle", r, (x, .985, .66), a)
        bx(p, (.36, .058, .05), (-.24, 0, 0), "wood")
        bx(p, (.5, .035, .035), (.17, .02, 0), "iron")
        bx(p, (.04, .07, .02), (-.03, -.02, .0), "iron")
    for i, x in enumerate((1.35, 1.6)):
        ragged(r, .96, 1.2, .1, .05, .08, .05, "red_f red_d" if i else "blue blue_d", 6, i, .03, (x, 0, .5 + .1 * i))
        bev.blob("p", (.065, .07, .065), (x, 1.26, .5 + .1 * i), m("straw_l"), r, seed=i, subdiv=1, jit=.04)
    # sign: a big tin crow over the awning
    prismz(r, [(x, y + .1) for x, y in ((-.42, 2.36), (-.1, 2.2), (.2, 2.22), (.34, 2.42), (.62, 2.42), (.36, 2.56), (.18, 2.62), (.04, 2.5))], 1.14, 1.23, "iron")
    decal(r, [(.2, 2.59, 1.23), (.27, 2.59, 1.23), (.235, 2.65, 1.23)], .015, "gold", (0, 0, 1))
    c(r, .16, .14, (.9, .07, 1.0), "steel", 7)


@prop("FairStall_B", (4, 3, 2.5), 1500)
def stall_b(r):
    """Candy and apples: sloping crates, jars, a giant lollipop as the sign."""
    stall(r, "cream_w")
    for i, (x, k) in enumerate(((-1.35, "apple"), (-.55, "green_l"))):
        p = grp("Crate", r, (x, 1.06, .6), rot=(14, 0, 0))
        for q in (-1, 1):
            bx(p, (.75, .16, .04), (0, .02, q * .24), "wood")
            bx(p, (.04, .11, .5), (q * .34, .02, 0), "wood")
        bx(p, (.68, .1, .47), (0, .0, 0), k)
        for n in range(6):
            bev.blob("p", (.085, .08, .085), (-.2 + .2 * (n % 3), .07, -.1 + .2 * (n // 3)), m(k), p, seed=n + i, subdiv=1, jit=.04)
    for i, (x, k) in enumerate(((.2, "red_l"), (.5, "gold"), (.8, "blue_l"))):     # candy jars
        c(r, .11, .24, (x, 1.08, .55), "glass_l", 7)
        c(r, .124, .15, (x, 1.025, .55), k, 7)
        c(r, .08, .05, (x, 1.22, .55), "wood_d", 7)
    # candied apples in a board
    bx(r, (.6, .07, .3), (1.4, .99, .6), "wood")
    for i in range(5):
        x, z = 1.18 + .22 * (i % 3) + .1 * (i // 3), .52 + .16 * (i // 3)
        s(r, (x, 1.0, z), (x, 1.24, z), .02, "cream_d")
        bev.blob("p", (.065, .065, .065), (x, 1.26, z), m("red"), r, seed=i, subdiv=1, jit=.03)
    # shelf with loaves and bottles
    bx(r, (3.3, .05, .26), (0, 1.55, -.82), "wood_d")
    for i in range(6):
        x = -1.4 + i * .55
        if i % 2:
            c(r, .06, .26, (x, 1.69, -.82), ("green", "rust_l", "blue")[i // 2], 6, r2=.03)
        else:
            bev.blob("p", (.18, .1, .1), (x, 1.64, -.82), ms("straw_d gold_d gold_d"), r, seed=i, subdiv=1, jit=.05)
    # lollipop sign hangs in front of the awning
    c(r, .42, .07, (-.9, 2.2, 1.26), "cream_w", 12, "z")
    for q in (-1, 1):
        for k in range(6):
            a = math.pi * k / 3
            pts = [(-.9 + math.cos(a + t) * w * .4, 2.2 + math.sin(a + t) * w * .4, 1.26 + q * .035) for w, t in ((.05, 0), (.55, .25), (1, .75), (1, 1.2), (.6, .8))]
            decal(r, pts, .014, "red", (0, 0, q))
    s(r, (-.9, 1.82, 1.26), (-.9, 1.3, 1.26), .05, "bone")
    bx(r, (.06, .06, .16), (-.9, 2.42, 1.18), "iron")
    # spilled apples
    for i, (x, z) in enumerate(((.6, 1.1), (.85, 1.05), (.7, .98))):
        bev.blob("p", (.075, .07, .075), (x, .065, z), m("apple"), r, seed=i, subdiv=1, jit=.04)


@prop("FairStall_C", (4, 3, 2.5), 1700)
def stall_c(r):
    """Beer: two barrels on a rack with taps, mugs on the counter."""
    stall(r, "wood", 2)
    for x in (-.75, .55):
        bx(r, (1.0, .7, .1), (x, .35, -.33), "wood_d")
        bx(r, (1.0, .7, .1), (x, .35, -.72), "wood_d")
        p = grp("Barrel", r, (x, 1.02, -.52))
        rev(p, [(-.36, .29), (-.2, .36), (.2, .36), (.36, .29)], (0, 0, 0), "wood_l wood", 10, lambda k, i: i % 2, "z")
        for z in (-.24, .24):
            rev(p, [(z - .035, .33), (z - .035, .368), (z + .035, .368), (z + .035, .33)], (0, 0, 0), "iron", 10, None, "z")
        c(p, .03, .16, (0, -.18, .42), "gold_d", 5, "z")
        s(p, (0, -.18, .46), (0, -.05, .46), .035, "wood_d")
    g = random.Random(7)

    def mug(x, z, y=.965, lie=False, full=True):
        p = grp("Mug", r, (x, y + (.064 if lie else -.012), z), g.uniform(0, 360), None if not lie else (0, g.uniform(0, 180), 90))
        c(p, .075, .19, (0, .095, 0), "steel_l", 7)
        c(p, .062, .05, (0, .19, 0), "bone" if full else "dark", 7)
        tube(p, [(.06, .15, 0), (.13, .14, 0), (.13, .05, 0), (.06, .04, 0)], .014, "steel_l", 4)
    for x, z, li, fu in ((-1.4, .6, 0, 1), (-1.15, .7, 0, 1), (-1.25, .48, 0, 0), (.1, .62, 1, 0), (.9, .55, 0, 1), (1.15, .68, 0, 0)):
        mug(x, z, .965, li, fu)
    bev.patch("p", .2, (.35, .963, .62), m("gold_l"), r, 8, 3, .02)
    # towel, crate with bottles
    bx(r, (.3, .36, .05), (1.5, .77, .998), "cream_w")
    b(r, (.5, .3, .36), (1.35, .15, 1.0), "wood", bevel=0, rot_y=14)
    for i in range(4):
        c(r, .045, .28, (1.24 + .2 * (i % 2), .36, .93 + .14 * (i // 2)), "green_d", 6, r2=.025)
    # mug as the sign
    c(r, .27, .5, (-1.15, 2.1, 1.12), "gold_d", 9)
    bev.blob("p", (.31, .14, .31), (-1.15, 2.37, 1.12), m("bone"), r, seed=3, subdiv=1, jit=.08)
    tube(r, [(-.92, 2.24, 1.12), (-.7, 2.2, 1.12), (-.7, 1.98, 1.12), (-.92, 1.94, 1.12)], .035, "gold_d", 5)


# ================================================================ booth, high striker, tables

@prop("TicketBooth", (2.2, 3.2, 2.2), 900)
def booth(r):
    b(r, (1.8, .16, 1.8), (0, .08, 0), "wood_d", bevel=0)
    for q in (-1, 1):
        for e in (-1, 1):
            bx(r, (.13, 2.3, .13), (q * .82, 1.25, e * .82), "wood")
    # striped walls, window to the front
    for q in (-1, 1):
        for i in range(5):
            x = -.62 + i * .31
            k = "red_f" if i % 2 else "cream_w"
            bx(r, (.08, 2.13 if i not in (1, 2, 3) or q < 0 else .92, .3), (q * .81, 1.2 if i not in (1, 2, 3) or q < 0 else .6, x), k)     # sides
            tall = q < 0 or i in (0, 4)
            bx(r, (.3, 2.16 if tall else .92, .08), (x, 1.2 if tall else .6, q * .81), k)
    bx(r, (1.66, .06, .5), (0, 1.08, .92), "wood_l")
    bx(r, (.42, .05, 1.0), (.9, 1.07, 0), "wood_l")
    bx(r, (1.66, .34, .1), (0, 1.95, .87), "red_d")
    sign(r, "TICKETS", (0, 1.87, .92), .125, "cream_w", 1, .034, 1.6)
    for i in range(3):       # grille
        s(r, (-.36 + i * .36, 1.1, .82), (-.36 + i * .36, 1.85, .82), .035, "iron")
    # stool, till, tickets
    c(r, .2, .06, (0, .72, -.2), "red_f", 8)
    c(r, .05, .6, (0, .42, -.2), "iron", 6)
    b(r, (.34, .24, .28), (-.45, 1.22, .86), "steel_d", bevel=.02)
    bx(r, (.2, .03, .12), (.3, 1.118, .98), "cream_w", rot_y=20)
    # roof: striped pyramid with a flag
    n = 8
    edge = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)]
    grid = [[(x * 1.08, 2.36, z * 1.08), (x * .55, 2.6, z * .55), (x * .05, 3.02, z * .05)] for x, z in edge]
    cloth(r, grid, "red_f cream_w", lambda i, j: i % 2, .05, closed=True)
    rim = [(x * 1.07, 2.35, z * 1.07) for x, z in edge]
    valance(r, [q for a, e in zip(rim, rim[1:] + rim[:1]) for q in (a, tuple((Vector(a) + Vector(e)) / 2))] + rim[:1], .19)
    bx(r, (1.7, .1, 1.7), (0, 2.37, 0), "wood_d")
    c(r, .09, .1, (0, 3.03, 0), "gold", 6)
    c(r, .02, .3, (0, 3.08, 0), "gold_d", 4)
    col(r, "Booth", (1.9, 2.4, 1.9), (0, 1.2, 0))


@prop("HighStriker", (1.75, 5, 1.4), 800, centre=False)
def striker(r):
    b(r, (1.5, .3, 1.1), (0, .15, -.1), "wood", bevel=0)
    for i in range(4):
        bx(r, (.35, .05, 1.16), (-.555 + i * .37, .315, -.1), "bleach" if i % 2 else "wood_l")
    # tower with a scale in faded colours
    bx(r, (.62, 4.2, .14), (0, 2.38, -.42), "cream_w")
    for q in (-1, 1):
        bx(r, (.126, 4.3, .22), (q * .33, 2.42, -.42), "red_f")
        s(r, (q * .33, 1.9, -.5), (q * .6, .25, -.62), .08, "wood_d")
    for i, k in enumerate(("blue_l", "green_l", "gold_l", "gold", "orange", "red_l", "red")):
        y = .95 + i * .48
        decal(r, [(-.28, y, -.35), (.28, y, -.35), (.28, y + .36, -.35), (-.28, y + .36, -.35)], .02, k, (0, 0, 1))
        bx(r, (.1, .03, .06), (.21, y + .4, -.34), "iron")
    s(r, (0, .5, -.3), (0, 4.45, -.3), .08, "steel_d")
    b(r, (.2, .13, .17), (0, 1.52, -.27), "iron", bevel=0)          # puck got stuck
    # bell on top, star
    c(r, .2, .16, (0, 4.6, -.25), "gold", 9, r2=.08)
    c(r, .22, .04, (0, 4.51, -.25), "gold_d", 9)
    bx(r, (.84, .1, .3), (0, 4.55, -.45), "red_d")
    st = []
    for i in range(10):
        a, R = math.pi * i / 5, .27 if i % 2 == 0 else .115
        st.append((math.sin(a) * R, 4.74 + math.cos(a) * R))
    prismz(r, st, -.5, -.44, "gold")
    # lever and pad
    c(r, .2, .16, (0, .4, .22), "iron", 8)
    c(r, .16, .06, (0, .5, .22), "red_f", 8)
    s(r, (0, .4, .2), (0, .4, -.32), .08, "steel_d")
    # hammer leans at the side, straw
    s(r, (.55, .34, .25), (.42, 1.28, -.3), .05, "wood_l")
    c(r, .12, .34, (.56, .42, .28), "wood_d", 8, rot=(0, 0, 80))
    for x in (.445, .675):
        c(r, .138, .04, (x, .42 - (x - .56) * .18, .28), "iron", 8, rot=(0, 0, 80))
    heap(r, .3, .14, "straw straw_d straw_l", 2, 8, 2, (-.68, 0, .42))
    s(r, (-.8, .02, .5), (-.8, .9, .5), .06, "wood_d")
    bx(r, (.5, .36, .05), (-.74, .84, .52), "cream_w", rot=(0, 0, 5))
    for i in range(3):
        bx(r, (.36, .03, .02), (-.74, .93 - i * .09, .552), "red_d", rot=(0, 0, 5))
    col(r, "Base", (1.6, .5, 1.2), (0, .25, -.1))
    col(r, "Tower", (.9, 3, .4), (0, 1.5, -.42))


def beer_set(g, x=0.0):
    """Folding table along x with two benches; everything below g."""
    for q in (-1, 0, 1):
        bx(g, (2.2, .045, .2), (0, .755 + .02 * q, q * .215), "bleach" if q else "wood_l")
    for x in (-.8, .8):
        for q in (-1, 1):
            s(g, (x, .74, q * .22), (x + (.05 if x < 0 else -.05), .02, -q * .26), .055 + .012 * q, "iron")
        bx(g, (.07, .05, .56), (x, .7175, 0), "wood_d")


def bench(g, z, y=0.0, rot=None, at=None):
    p = grp("Bench", g, at or (0, y, z), rot=rot)
    bx(p, (2.1, .045, .27), (0, .435, 0), "bleach")
    for x in (-.78, .78):
        for q in (-1, 1):
            s(p, (x, .42, q * .06), (x, .015, q * .13), .045 + .006 * q, "iron")
        bx(p, (.08, .04, .22), (x, .406, 0), "wood_d")
    return p


@prop("BeerTable", (2.2, .95, 1.6), 500)
def beer_table(r):
    beer_set(r)
    bench(r, .65)
    bench(r, -.65)
    # what was left standing
    for x, z, k in ((-.6, .15, "bone"), (.25, -.12, "bone"), (.7, .16, "dark")):
        y = .785 if z > 0 else .748
        c(r, .06, .16, (x, y + .08, z), "steel_l", 7)
        c(r, .05, .04, (x, y + .16, z), k, 7)
    c(r, .12, .035, (-.15, .8, .18), "cream_w", 8)
    bev.blob("p", (.07, .05, .05), (-.15, .85, .18), m("straw_d"), r, seed=2, subdiv=1, jit=.05)
    c(r, .1, .04, (-.52, .765, -.18), "cream_w", 8)
    straw_tuft(r, (.02, .8, .0), (0, 1, .1), .15, 5, 3, "gold_l gold", .012)
    c(r, .05, .09, (.02, .81, .0), "blue", 6)
    col(r, "Table", (2.2, .8, 1.6), (0, .4, 0))


@prop("BeerTable_Tipped", (2.27, .7, 2.17), 500)
def beer_tipped(r):
    g = grp("Tipped", r, rot=(97, 6, 0))
    beer_set(g)
    g.location = bev.U(0, 0, -.35)
    bev.settle(g)
    bench(r, .85, rot=(0, -9, 0), at=(.02, 0, .8))
    p = bench(r, 0, rot=(176, 14, 0), at=(-.05, .48, -.72))
    bev.settle(p)
    for x, z, a in ((.5, .3, 20), (-.35, .42, 80), (.85, .25, 130)):
        c(r, .06, .16, (x, .055, z), "steel_l", 7, rot=(0, a, 90))
    bev.patch("p", .22, (.18, 0, .3), m("straw_d"), r, 8, 2, .02)
    col(r, "Table", (2.2, .85, .5), (0, .42, -.3))
    col(r, "Bench", (2.1, .45, .4), (0, .22, .8))


# ================================================================ crown, gate, lights

@prop("HarvestCrown", (2.85, 5, 3), 1650)
def crown(r):
    """Straw crown with ribbons on a pole, the middle of the square."""
    for i in range(8):          # ring of stones, straw inside
        a = 2 * math.pi * i / 8
        b(r, (.5, .3 + .04 * (i % 3), .34), polar(.91, a, .14), "grey" if i % 2 else "conc_d", bevel=.04, rot_y=90 - math.degrees(a), taper=.86)
    heap(r, .78, .42, "straw straw_d straw_l", 4, 10, 3, (0, 0, 0))
    c(r, .1, 4.3, (0, 2.15, 0), "bleach", 8)
    for i in range(9):          # red band winds up the pole
        a = i * .95
        y = .7 + i * .29
        s(r, polar(.098, a, y), polar(.098, a + .95, y + .29), .07, "red_f", .035)
    # crown: two rings and four arches of bound straw
    Y0 = 3.05
    hoop(r, 1.12, .13, (0, Y0, 0), "gold", 14, 6)
    hoop(r, .98, .085, (0, Y0 + .62, 0), "gold_d", 12, 5)
    for i in range(4):
        a = math.pi * i / 2 + .3
        tube(r, [polar(1.12, a, Y0), polar(1.1, a, Y0 + .4), polar(.8, a, Y0 + 1.0), polar(.38, a, Y0 + 1.36), polar(.05, a, Y0 + 1.42)], .1, "gold_l" if i % 2 else "gold", 6)
        s(r, polar(.08, a, Y0 + .02), polar(1.12, a, Y0), .06, "wood_d")
    for i in range(12):
        a = 2 * math.pi * i / 12
        straw_tuft(r, polar(1.16, a, Y0 + .04), (math.cos(a) * .8, .75, math.sin(a) * .8), .32, 3, i, "gold_l straw_l", .035)
    for i in range(6):          # poppies and cornflowers
        a = 2 * math.pi * (i + .5) / 6
        bev.blob("p", (.09, .08, .09), polar(1.24, a, Y0 + .02), m("red" if i % 2 else "blue"), r, seed=i, subdiv=1, jit=.08)
    # ear on top
    straw_tuft(r, (0, 4.42, 0), (0, 1, 0), .5, 9, 3, "gold_l gold", .045)
    hoop(r, .1, .035, (0, 4.5, 0), "red_f", 7, 4)
    # ribbons, blown to one side, one lies on the ground
    g = random.Random(5)
    for i in range(8):
        a = 2 * math.pi * i / 8 + .1
        L = g.uniform(1.0, 1.9)
        p0 = Vector(polar(1.14, a, Y0 - .08))
        u = Vector((-math.sin(a), 0, math.cos(a))) * .055
        w = Vector((.18, 0, .08))
        rows = [p0, p0 + Vector((0, -L * .35, 0)) + w * .3, p0 + Vector((0, -L * .7, 0)) + w * 1.1, p0 + Vector((0, -L, 0)) + w * 1.4]
        cloth(r, [[tuple(p - u), tuple(p + u)] for p in rows], ("red_f", "cream_w", "gold_l", "blue")[i % 4], lambda *_: 0, .02)["held"] = True
    bx(r, (.9, .02, .1), (.7, .012, 1.32), "red_f", rot_y=24)
    col(r, "Stones", (1.9, .5, 1.9), (0, .25, 0))
    col(r, "Pole", (.3, 3, .3), (0, 1.5, 0))


@prop("FairGate", (8, 5, 1.5), 2000)
def gate(r):
    """Arch over the way in: 5 m passage along z, the name on both sides."""
    for q in (-1, 1):
        x = q * 3.0
        b(r, (.95, .3, .95), (x, .15, 0), "conc_d", bevel=.04)
        bx(r, (.6, 3.3, .6), (x, 1.9, 0), "cream_w")
        for i in range(5):       # painted bands
            y = .55 + i * .66
            bx(r, (.64, .33, .64), (x, y, 0), "red_f")
        bx(r, (.78, .16, .78), (x, 3.55, 0), "wood_d")
        # wing fence outside the post
        for y in (.55, 1.0):
            bx(r, (.66, .12, .06), (q * 3.6, y, 0), "bleach")
        bx(r, (.12, 1.3, .12), (q * 3.92, .65, 0), "wood")
        # sheaf at the foot
        for e in (-1, 1):
            for sg, k in ((1, "gold straw_l"), (-1, "straw_d straw")):
                straw_tuft(r, (x + q * .1, .72, e * .4), (.1 * q, sg, e * (.15 if sg > 0 else .1)), .55, 7, int(e + 3 * sg + 5 * q), k, .03)
            hoop(r, .11, .035, (x + q * .1, .72, e * .4), "red_d", 6, 4)
        col(r, "Post", (.95, 3.3, .95), (x, 1.65, 0))
        col(r, "Wing", (.8, 1.2, .2), (q * 3.6, .6, 0))
    # board: a shallow arch
    n = 10
    lo, hi = [], []
    for i in range(n + 1):
        t = -1 + 2 * i / n
        lo.append((t * 3.35, 3.55 + .28 * (1 - t * t)))
        hi.append((t * 3.35, 4.45 + .42 * (1 - t * t)))
    poly = lo + hi[::-1]

    def arch(a, d, z0, z1, key):
        v = [(x, y, z) for z in (z0, z1) for x, y in a + d]
        k = len(a)
        f = []
        for i in range(k - 1):
            f += [[i, i + 1, k + i + 1, k + i], [2 * k + i, 3 * k + i, 3 * k + i + 1, 2 * k + i + 1], [i, 2 * k + i, 2 * k + i + 1, i + 1], [k + i, k + i + 1, 3 * k + i + 1, 3 * k + i]]
        f += [[0, k, 3 * k, 2 * k], [k - 1, 3 * k - 1, 4 * k - 1, 2 * k - 1]]
        return mesh(r, v, f, key)
    arch([(x * .985, y) for x, y in lo], [(x * .985, y) for x, y in hi], -.07, .07, "red_d")
    up = lambda pts, a: [(x, y + a) for x, y in pts]
    arch(up(lo, -.06), up(lo, .07), -.13, .13, "wood_l")
    arch(up(hi, -.07), up(hi, .06), -.13, .13, "wood_l")
    text = "HARVEST FAIR"
    size, w = .33, .085
    for sg in (-1, 1):
        for i, ch in enumerate(text):
            if ch == " ":
                continue
            x = -sg * (i - (len(text) - 1) / 2) * size * 1.6
            t = x / 3.35
            letter(r, ch, (x, 3.7 + .33 * (1 - t * t), sg * .07), size, "cream_w", sg, w)
    # bulbs along the top edge, half of them dead
    for i in range(1, n):
        x, y = hi[i]
        c(r, .055, .1, (x, y + .1, 0), "iron" if i in (2, 3, 7) else "amber", 6)
    # crest of wheat in the middle
    straw_tuft(r, (0, 4.86, 0), (0, 1, 0), .17, 5, 4, "gold_l gold", .04)
    # bunting between the posts, one end has come loose
    bunting(r, (-2.7, 3.45, .2), (2.7, 3.5, .2), .35, 18, seed=4)
    s(r, (2.7, 3.45, -.2), (2.72, 2.1, -.24), .02, "bleach_d")
    NOTES["FairGate"] = "passage along z, 5 m between the posts, 3.4 m high under the board"


@prop("LightChain", (6, 3.2, .4), 700)
def light_chain(r):
    """Two poles with a hanging chain. The glass is the child Bulbs, two are broken."""
    bulbs = group(r, "Bulbs")
    for q in (-1, 1):
        c(r, .05, 3.1, (q * 2.88, 1.55, 0), "bleach", 6)
        for k in range(2):
            c(r, .068, .2, (q * 2.88, .9 + k * 1.1, 0), "red_f", 6)
        b(r, (.24, .1, .4), (q * 2.88, .05, 0), "wood_d", bevel=0)
        c(r, .07, .08, (q * 2.88, 3.12, 0), "gold_d", 6)
    n = 12
    at = lambda t: (-2.88 + 5.76 * t, 3.02 - .62 * 4 * t * (1 - t), 0)
    tube(r, [at(i / n) for i in range(n + 1)], .015, "iron", 4)
    for i in range(n - 1):
        x, y, z = at((i + 1) / n)
        c(r, .034, .1, (x, y - .05, z), "iron", 5)
        if i in (3, 8):
            continue
        bev.blob("p", (.062, .075, .062), (x, y - .15, z), m("amber"), bulbs, seed=i, subdiv=1, jit=.0)
    for q in (-1, 1):
        col(r, "Pole", (.24, 3, .4), (q * 2.88, 1.5, 0))
