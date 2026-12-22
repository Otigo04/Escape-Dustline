"""Harvest Fields: machines. Combines (whole and as wrecks), pivot irrigation, crop duster, tractor, truck, wagon, small gear."""
import math
import random

from mathutils import Vector

from harvest.kit import (prop, group, decal, col, point, prism, prismz, sheet_poly, m, ms, b, bx, c, s, mesh, rev, tube, hoop,
                         extr, heap, lumps, stain, ladder, lug_wheel, axle, bev, grp, tone3, NOTES)


def slab_glass(r, pts, key="glass", frame="iron", w=.05):
    """Pane with a bar along every edge."""
    n = len(pts)
    nrm = (Vector(pts[1]) - Vector(pts[0])).cross(Vector(pts[2]) - Vector(pts[1])).normalized()
    if key:
        sheet_poly(r, pts, .01, key, nrm, True)
    for i in range(n):
        s(r, pts[i], pts[(i + 1) % n], w, frame)


# ================================================================ combine harvester

def combine(r, kind="run"):
    """kind: run (drives), a (gutted), b (tipped over, header torn off), c (overgrown)."""
    run = kind == "run"
    g = random.Random({"run": 1, "a": 2, "b": 3, "c": 4}[kind])
    paint, paint_d, trim, rim = {"run": ("blue", "blue_d", "cream", "yellow"), "a": ("red_w", "red_d", "cream_d", "rust"),
                                 "b": ("yellow_w", "rust", "cream_d", "rust_d"), "c": ("green_w", "rust_d", "rust", "rust_d")}[kind]
    root = r
    if kind == "b":
        r = grp("Tipped", r)
    # ---- body
    prism(r, [(-3.3, 1.35), (-2.5, .95), (1.5, .95), (1.75, 1.5), (1.75, 2.1), (.7, 2.1), (.45, 2.75), (-2.9, 2.75), (-3.55, 2.3)],
          1.25, (0, 0, 0), f"{paint_d} {paint} {paint}", bevel=.05)
    prism(r, [(-3.75, 1.0), (-3.0, 1.25), (-3.0, 2.2), (-3.8, 1.75)], 1.02, (0, 0, 0), "iron")          # straw hood
    for i in range(4):
        bx(r, (.05, .7, .1), (-.75 + i * .5, 1.4, -3.82), "steel_d", rot=(18, 0, 0))
    b(r, (2.3, .35, 4.2), (0, .85, -.6), "iron", bevel=0)
    for q in (-1, 1):       # side panels, vents, stripe
        if kind == "a" and q < 0:       # the flap is gone, the machine shows its belts
            bx(r, (.1, 1.2, 1.7), (q * 1.215, 1.72, -.9), "dark")
            for y, z, rad in ((1.55, -1.35, .34), (2.0, -.5, .24), (1.5, -.35, .16)):
                c(r, rad, .1, (q * 1.29, y, z), "rust", 10, "x")
                c(r, rad * .4, .16, (q * 1.29, y, z), "iron", 6, "x")
            s(r, (q * 1.3, 1.9, -1.4), (q * 1.3, 2.24, -.5), .05, "iron")
            s(r, (q * 1.3, 1.2, -1.3), (q * 1.3, 1.35, -.3), .05, "iron")
        else:
            bx(r, (.09, 1.15, 1.75), (q * 1.25, 1.75, -.9), paint)
            bx(r, (.05, .16, 1.68), (q * 1.29, 2.15, -.9), trim)
            for i in range(4):
                bx(r, (.05, .07, .8), (q * 1.29, 1.4 + i * .14, -1.2), "iron")
        bx(r, (.09, .8, .95), (q * 1.24, 1.9, -2.45), trim if q > 0 else paint)
        bx(r, (.05, .5, .6), (q * 1.28, 1.9, -2.45), "iron")
    # grain tank, open on top
    for q in (-1, 1):
        bx(r, (.08, .62, 2.4), (q * 1.2, 2.98, -1.0), trim, rot=(0, 0, -q * 16))
        bx(r, (2.46, .6, .08), (0, 2.97, -1.0 + q * 1.16), trim, rot=(q * 16, 0, 0))
    if run or kind == "c":
        heap(r, 1.12, .5, "gold gold_d gold_l" if run else "soil soil_l green_d", 4, 9, 3, (0, 2.72, -1.0), 1.0, .98)
    # engine hood, exhaust, air filter
    b(r, (1.7, .5, .9), (0, 2.95, -2.75), paint_d, bevel=.04)
    bx(r, (1.2, .3, .06), (0, 2.96, -3.21), "iron")
    c(r, .09, .95, (.62, 3.45, -2.75), "rust", 6)
    c(r, .2, .45, (-.5, 3.32, -2.8), "iron", 8)
    c(r, .26, .1, (-.5, 3.58, -2.8), "steel_d", 8)
    # unloading auger, folded along the side
    if kind != "b":
        y1 = 3.45 if kind != "a" else 2.6
        tube(r, [(1.1, 2.35, .35), (1.42, 2.9, .3), (1.42, 3.05, 0), (1.42, y1, -3.1), (1.42, y1 - .3, -3.5)], .19, trim, 7)
        s(r, (1.0, 2.85, -2.3), (1.42, 3.05 + (y1 - 3.05) * .74 - .1, -2.3), .1, "iron")
    # ---- cab
    z0, z1, y0, y1 = .85, 2.15, 2.05, 3.55
    b(r, (1.9, .25, 1.6), (0, y0, 1.45), paint, bevel=.03)
    glass = {"run": "glass", "a": None, "b": None, "c": "green_d"}[kind]
    hw, ht = .86, .8
    A = [(-hw, y0 + .1, z1 + .13), (hw, y0 + .1, z1 + .13), (ht, y1, z1 - .02), (-ht, y1, z1 - .02)]
    slab_glass(r, A, glass, "iron", .08)
    for q in (-1, 1):
        slab_glass(r, [(q * hw, y0 + .1, z0), (q * hw, y0 + .1, z1 + .1), (q * ht, y1, z1 - .05), (q * ht, y1, z0)][::q], glass, "iron", .07)
    b(r, (1.8, 1.45, .12), (0, y0 + .75, z0), paint_d, bevel=0)
    if not glass:
        b(r, (.52, .5, .5), (0, y0 + .3, 1.25), "iron", bevel=0)
        bx(r, (.5, .6, .12), (0, y0 + .75, 1.05), "rust_d", rot=(-8, 0, 0))
        s(r, (0, y0 + .1, 1.85), (0, y0 + .75, 1.65), .06, "iron")
        hoop(r, .19, .025, (0, y0 + .75, 1.65), "iron", 8, 3)
        s(r, (-.19, y0 + .75, 1.65), (.19, y0 + .75, 1.65), .05, "iron")
    if kind != "a":
        b(r, (2.0, .2, 1.75), (0, y1 + .08, 1.45), trim, bevel=.04, rot=(3 if run else 7, 0, 0))
        for x in (-.72, -.3, .3, .72):
            bx(r, (.26, .17, .12), (x, y1 + .05, 2.34), "amber" if run else "iron")
        if run:
            c(r, .1, .22, (-.7, y1 + .28, .95), "orange", 6)
    # ladder and mirror
    for q in (-1, 1):
        s(r, (q * .8, 2.72, 2.17), (q * 1.45, 2.85, 2.3), .05, "iron")
        bx(r, (.26, .4, .06), (q * 1.5, 2.72, 2.32), "iron")
    s(r, (-1.0, 2.05, 1.55), (-1.75, .75, 2.05), .06, "iron")
    s(r, (-1.0, 2.05, 1.95), (-1.75, .75, 2.4), .06, "iron")
    for t in (.2, .5, .8):
        s(r, (-1.0 - .75 * t, 2.05 - 1.3 * t, 1.55 + .5 * t), (-1.0 - .75 * t, 2.05 - 1.3 * t, 1.95 + .45 * t), .07, "steel_d")
    # ---- wheels
    big = 1.0
    bx(r, (2.24, .24, .24), (0, .62, -2.56), "iron")
    for q in (-1, 1):
        for front in (True, False):
            rad, w, x, z = (big, .62, 1.69, .55) if front else (.56, .4, 1.6, -2.55)
            axle(c(r, .16 if front else .11, 1.0, (q * (x - .5), rad, z), "iron", 6, "x"))
            miss = (kind, q, front) in (("a", 1, True), ("b", 1, True), ("a", -1, False))
            if miss:
                c(r, rad * .4, .3, (q * (x - .1), rad, z), "rust", 8, "x")
                if kind == "a":
                    b(r, (.55, rad * .92, .6), (q * (x - .5), rad * .46, z), "wood_d", bevel=0)
                continue
            if run:
                p = grp(("Anim_Wheel" if front else "Anim_WheelRear") + "RL"[q < 0], r, (q * x, rad, z))
                lug_wheel(p, 0, 0, 0, rad - .02, w, rim, 9 if front else 0, 14 if front else 10)
            else:
                lug_wheel(r, q * x, rad, z, rad - .02, w, rim, 0, 12 if front else 9)
                if kind == "a":     # flat tyre
                    pass
    # ---- header: the mouth of the monster
    if kind in ("run", "a"):
        hz = 2.55
        y = 0.0
        # feeder house
        prism(r, [(1.4, .95), (1.4, 1.6), (hz + .15, 1.15), (hz + .15, .4)], .6, (0, 0, 0), paint_d)
        prism(r, [(hz, .2), (hz + .08, .12), (hz + 1.02, .12), (hz + 1.02, .2), (hz + .3, .32), (hz + .14, .6), (hz + .14, 1.3), (hz, 1.3)], 2.4, (0, 0, 0), paint)
        bx(r, (4.84, .12, .22), (0, 1.33, hz + .07), trim)
        for q in (-1, 1):       # dividers
            prism(r, [(hz - .05, .08), (hz + 1.42, .05), (hz + 1.3, .3), (hz + .75, .85), (hz + .2, 1.42), (hz - .05, 1.42)], .1, (q * 2.48, 0, 0), trim)
            if run or q < 0:
                s(r, (q * 2.36, 1.27, hz + .1), (q * 2.36, 1.25, hz + .9), .1, "iron")
        # auger: core and flights that run to the middle
        ay, az = .47, hz + .4
        c(r, .13, 4.8, (0, ay, az), "steel_d", 6, "x")
        turns, seg = 3, 6
        for q in (-1, 1):
            v, f = [], []
            for i in range(turns * seg + 1):
                a = 2 * math.pi * i / seg
                x = q * (.5 + 1.8 * i / (turns * seg))
                v += [(x, ay + math.cos(a) * .1, az + math.sin(a) * .1), (x, ay + math.cos(a) * .25, az + math.sin(a) * .25)]
            n = len(v)
            v += [(x + .035, yy, zz) for x, yy, zz in v]
            for i in range(turns * seg):
                j = 2 * i
                f += [[j, j + 1, j + 3, j + 2], [n + j, n + j + 2, n + j + 3, n + j + 1], [j + 1, n + j + 1, n + j + 3, j + 3]]
            mesh(r, v, f, "steel_l")
        # knife: a row of teeth
        v, f = [], []
        for i in range(22):
            x = -2.3 + i * .2095
            if kind == "a" and g.random() < .3:
                continue
            k = len(v)
            v += [(x, .11, hz + .98), (x + .17, .11, hz + .98), (x + .085, .13, hz + 1.45), (x + .085, .22, hz + .98)]
            f += [[k, k + 1, k + 2], [k, k + 2, k + 3], [k + 1, k + 3, k + 2]]
        mesh(r, v, f, "steel_l")
        # reel
        cy, cz, R = 1.25, hz + .88, .5
        p = grp("Anim_Reel", r, (0, cy, cz)) if run else r
        o = (0, 0, 0) if run else (0, cy, cz)
        turn = 0 if run else .35
        axle(c(p, .07, 4.7, o, "iron", 6, "x"))
        for i in range(6):
            a = 2 * math.pi * i / 6 + turn
            dy, dz = math.cos(a) * R, math.sin(a) * R
            if kind == "a" and i in (1, 4):
                continue
            bx(p, (4.44, .05, .1), (o[0], o[1] + dy, o[2] + dz), "red" if run else "rust", rot=(math.degrees(a), 0, 0))
            for x in (-2.1, 0, 2.1):
                s(p, (x + .012 * (i % 3), o[1] + dy * .12, o[2] + dz * .12), (x + .012 * (i % 3), o[1] + dy * .97, o[2] + dz * .97), .05, "yellow" if run else "rust_d")
            for x in range(8):       # tines
                xx = -1.95 + x * .557
                q = Vector((0, math.cos(a + .32), math.sin(a + .32))) * (R + .08)
                mesh(p, [(xx - .02, o[1] + dy * .98, o[2] + dz * .98), (xx + .02, o[1] + dy * .98, o[2] + dz * .98), (xx, o[1] + q.y, o[2] + q.z),
                         (xx, o[1] + dy * .9, o[2] + dz * .9)], [[0, 1, 2], [0, 2, 3], [1, 3, 2], [0, 3, 1]], "steel")
    if not run:
        for q in (-1, 1):
            for k in range(3 if kind == "a" else 4):
                z, y, a = -3.0 + k * 1.0 + g.uniform(-.2, .2), g.uniform(1.35, 2.35), g.uniform(.16, .34)
                pts = [(q * 1.25, y + math.sin(t) * a * g.uniform(.6, 1.1), z + math.cos(t) * a * 1.4 * g.uniform(.6, 1.1)) for t in (0, 1.1, 2.1, 3.2, 4.2, 5.3)]
                decal(r, pts, .085 + .004 * k, ("rust", "rust_d")[k % 2], (q, 0, 0))
        for k in range(3):
            x, z, a = g.uniform(-.6, .6), 1.1 + .32 * k, g.uniform(.15, .3)
            if kind != "a":
                decal(r, [(x + math.cos(t) * a * g.uniform(.6, 1.1), y1 + .2, z + math.sin(t) * a * g.uniform(.6, 1.1)) for t in (0, 1.1, 2.1, 3.2, 4.2, 5.3)],
                      .05 + .006 * k, "rust_d", (0, 1, 0))
    if run:
        for q in (-1, 1):       # headlights over the header
            c(r, .13, .12, (q * .55, 1.86, 1.77), "amber", 8, "z")
            c(r, .17, .08, (q * .55, 1.86, 1.74), "iron", 8, "z")
        bx(r, (.8, .5, .06), (0, 1.8, 1.76), "iron")
        for i in range(4):
            bx(r, (.72, .05, .06), (0, 1.63 + i * .115, 1.79), "steel_l")
    return r


@prop("Combine", (5.2, 4, 8), 3000, spins=(("Anim_Reel", "x"), ("Anim_Wheel", "x")))
def combine_run(r):
    combine(r)
    col(r, "Body", (3.4, 3.2, 5.6), (0, 1.6, -1.1))
    col(r, "Wheels", (4.0, 1.9, 2.0), (0, .95, .55))
    col(r, "Header", (5.1, 1.4, 1.6), (0, .7, 3.1))


@prop("Combine_Wreck_A", (5.2, 4, 8), 2200)
def wreck_a(r):
    """Gutted: no roof, no glass, one side open, jacked up on blocks, one front wheel leans on the tail."""
    combine(r, "a")
    c(r, .97, .6, (2.0, .95, -2.6), "tire", 12, rot=(0, 0, 76))
    c(r, .5, .7, (2.0, .95, -2.6), "rust", 8, rot=(0, 0, 76))
    bx(r, (.06, 1.05, 1.7), (-2.0, .1, -1.0), "red_l", rot=(0, 20, 86))
    lumps(r, [(-1.9, 0, .1)], "rust iron steel_d", 4, (.18, .32))
    stain(r, -.4, .0, -1.0, 1.7, "iron", 5)
    col(r, "Body", (3.4, 3, 5.6), (0, 1.5, -1.1))
    col(r, "Header", (5.1, 1.4, 1.6), (0, .7, 3.1))
    col(r, "Wheel", (.6, 1.9, 2.0), (-1.75, .95, .55))
    col(r, "Tyre", (.9, 1.9, 1.9), (2.05, .95, -2.6))


@prop("Combine_Wreck_B", (5.4, 4.0, 8.1), 2200)
def wreck_b(r):
    """Tipped on its side, the header torn off and lying in front."""
    g = combine(r, "b")
    g.rotation_euler = bev.conv((4, 7, 81))
    g.location = bev.U(1.3, 0, -.35)
    bev.settle(g)
    g.location.z -= .06
    # torn header
    h = grp("Header", r, (-.1, .18, 2.8), rot=(-9, -9, 5))
    prism(h, [(-.45, .0), (.5, .0), (.5, .08), (-.15, .16), (-.3, .45), (-.3, 1.1), (-.45, 1.1)], 2.1, (0, 0, 0), "yellow")
    c(h, .22, 3.9, (0, .36, .06), "steel_d", 7, "x")
    for q in (-1, 1):
        prism(h, [(-.5, -.05), (.85, -.08), (.7, .2), (-.2, 1.2), (-.5, 1.2)], .09, (q * 2.15, 0, 0), "cream_d")
    v, f = [], []
    for i in range(14):
        k, x = len(v), -2.0 + i * .285
        v += [(x, .0, .45), (x + .2, .0, .45), (x + .1, .02, .85), (x + .1, .1, .45)]
        f += [[k, k + 1, k + 2], [k, k + 2, k + 3], [k + 1, k + 3, k + 2]]
    mesh(h, v, f, "steel")
    c(r, .97, .6, (1.75, .3, 1.75), "tire", 12, rot=(8, 0, 0))
    c(r, .5, .7, (1.75, .3, 1.75), "rust_d", 8, rot=(8, 0, 0))
    heap(r, 1.0, .4, "gold_d straw straw_d", 6, 9, 3, (-1.55, 0, -1.6), 1, 1.3)
    stain(r, .4, .0, -.4, 1.6, "iron", 7)
    col(r, "Body", (3.6, 2.6, 5.8), (.1, 1.3, -1.0))
    col(r, "Header", (4.4, 1.2, 1.5), (-.1, .6, 3.0))
    col(r, "Side", (.7, 1.4, 2.8), (-2.05, .7, -1.0))
    col(r, "Wheel", (1.8, .6, 1.8), (1.75, .3, 1.75))


def vine(r, pts, key="green_d", leaf="green", seed=0, w=.06):
    g = random.Random(seed)
    for a, e in zip(pts, pts[1:]):
        s(r, a, e, w, key)
        n = max(2, int((Vector(e) - Vector(a)).length / .28))
        for i in range(n):
            p = Vector(a).lerp(Vector(e), (i + g.random()) / n)
            q = p + Vector((g.uniform(-.2, .2), g.uniform(.02, .2), g.uniform(-.2, .2)))
            d = Vector((g.uniform(-1, 1), g.uniform(-.2, .3), g.uniform(-1, 1))).normalized() * .11
            u = q + Vector((g.uniform(-.1, .1), g.uniform(.04, .14), g.uniform(-.1, .1)))
            mesh(r, [tuple(p), tuple(q + d), tuple(u), tuple(q - d + Vector((0, .05, 0)))], [[0, 1, 2], [0, 2, 3], [0, 3, 1], [1, 3, 2]], g.choice((leaf, "green_l")))


@prop("Combine_Wreck_C", (5.2, 3.75, 7.6), 2200)
def wreck_c(r):
    """Sunk into the ground and overgrown, a young tree stands in the grain tank."""
    g = grp("Sunk", r, (0, -.42, .45), rot=(-3, 0, 4))
    combine(g, "c")
    # earth banked up against the wheels
    for x, z, a, h, sd in ((1.5, 1.0, 1.15, .5, 1), (-1.5, 1.0, 1.1, .55, 2), (-1.2, -2.1, .9, .4, 3), (1.2, -2.1, .85, .4, 4), (0, 2.5, 1.2, .55, 5)):
        heap(r, a, h, "soil soil_l green_d", sd, 8, 3, (x, 0, z), 1.0, 1.1)
    # tree
    tube(r, [(.1, 2.2, -.6), (.15, 2.9, -.55), (-.05, 3.3, -.5)], .09, "wood_d", 5)
    for x, y, z, q, sd in ((-.35, 3.25, -.75, .5, 1), (.4, 3.2, -.2, .48, 2), (.0, 3.38, -.5, .46, 3)):
        bev.blob("p", (q, q * .75, q), (x, y, z), ms("green_d green green_l"), r, seed=sd, subdiv=1, jit=.16)
    vine(r, [(1.35, .1, -1.6), (1.32, 1.3, -1.5), (1.22, 2.2, -1.1), (1.1, 2.75, -.5)], seed=1)
    vine(r, [(-1.4, .1, -.9), (-1.4, 1.2, -.8), (-1.45, 2.0, -.4), (-1.2, 2.6, -.2)], seed=2)
    vine(r, [(-.6, .3, 2.5), (-.65, 1.7, 2.62), (-.5, 2.6, 2.65), (-.3, 3.2, 2.45)], seed=3)
    vine(r, [(.6, .1, -3.6), (.5, 1.2, -3.45), (.3, 2.3, -3.2)], seed=4)
    sh = random.Random(7)
    v, f = [], []
    for i in range(40):         # wheat that has grown up around it
        a = sh.uniform(0, 2 * math.pi)
        x, z = math.cos(a) * sh.uniform(1.65, 1.95), math.sin(a) * sh.uniform(3.0, 3.4) - .1
        k, h, q = len(v), sh.uniform(.7, 1.25), sh.uniform(0, 3)
        dx, dz = math.cos(q) * .07, math.sin(q) * .07
        lx, lz = sh.uniform(-.15, .15), sh.uniform(-.15, .15)
        v += [(x, 0, z), (x + dx + lx * .6, h * .75, z + dz + lz * .6), (x - dx + lx * .6, h * .75, z - dz + lz * .6), (x + lx * .6 - dz, h * .78, z + lz * .6 + dx), (x + lx, h, z + lz)]
        f += [[k, k + 1, k + 3], [k, k + 3, k + 2], [k, k + 2, k + 1], [k + 4, k + 3, k + 1], [k + 4, k + 2, k + 3], [k + 4, k + 1, k + 2]]
    mesh(r, v, f, "straw straw_l gold", [sh.choice((0, 1, 2)) for _ in range(40) for _ in range(6)])
    col(r, "Body", (3.6, 2.9, 6.4), (0, 1.45, -.2))


# ================================================================ pivot irrigation

@prop("PivotArm", (3.2, 4, 25.9), 2500, centre=False, spins=(("Anim_Wheel", "z"),))
def pivot(r):
    """The arm reaches from the centre tower (origin) along +z. Wheels roll around z when the arm turns around y."""
    L, T = 24.0, (11.4, 21.8)
    # centre tower on a slab
    c(r, 1.55, .16, (0, .08, 0), "conc_d", 8)
    for x in (-1, 1):
        for z in (-1, 1):
            s(r, (x * 1.0, .1, z * 1.0), (x * .28, 3.2, z * .28), .12, "steel")
    for y, w in ((.95, .85), (2.05, .58)):
        for q in (-1, 1):
            s(r, (-w, y, q * w), (w, y, q * w), .08, "steel_d")
            s(r, (q * w, y, -w), (q * w, y, w), .066, "steel_d")
    c(r, .16, 3.4, (0, 1.75, 0), "blue", 8)
    c(r, .3, .25, (0, 3.3, 0), "blue_d", 8)
    tube(r, [(0, 3.35, 0), (0, 3.72, 0), (0, 3.78, .45), (0, 3.55, .9)], .15, "blue", 8)
    b(r, (.55, .75, .3), (-.62, 1.32, .75), "yellow", bevel=0)
    bx(r, (.36, .3, .04), (-.62, 1.45, .91), "dark")

    def h(z):       # height of the pipe: three spans, each a flat arch
        nodes = [0.7, T[0], T[1], L]
        for a, e in zip(nodes, nodes[1:]):
            if a <= z <= e:
                t = (z - a) / (e - a)
                return 3.35 + (.34 * 4 * t * (1 - t) if e < L else 0)
        return 3.35
    zs = [.75, 2.8, 5, 7.2, 9.3, T[0], 13.2, 15.4, 17.7, 19.9, T[1], L - .1]
    tube(r, [(0, h(z), z) for z in zs], .11, "steel_l", 7)
    for a, e in ((0, 5), (5, 10)):
        # hanging truss below the pipe
        low = []
        for i in range(a + 1, e):
            low.append(((-.42, h(zs[i]) - .8, zs[i]), (.42, h(zs[i]) - .8, zs[i]), zs[i]))
            for q in (0, 1):
                s(r, low[-1][q], (0, h(zs[i]), zs[i]), .06 - .012 * q, "steel_d")
            s(r, low[-1][0], low[-1][1], .075, "steel_d")
        for k, q in enumerate((-1, 1)):
            chain = [(q * .1, h(zs[a]) - .05, zs[a] + (.1 if a == 0 else .0))] + [lw[k] for lw in low] + [(q * .1, h(zs[e]) - .05, zs[e])]
            for n, (u, v) in enumerate(zip(chain, chain[1:])):
                s(r, u, v, .052 - .012 * (n % 2), "steel_d")
        for i in range(len(low) - 1):
            s(r, low[i][i % 2], (0, h(low[i + 1][2]), low[i + 1][2]), .045, "steel")
    # end gun
    tube(r, [(0, 3.35, L - .2), (0, 3.6, L - .05), (0, 3.85, L + .3)], .07, "red", 6)
    s(r, (0, 3.4, T[1]), (0, 3.95, T[1]), .06, "steel_d")
    s(r, (0, 3.9, T[1]), (0, 3.42, L - .15), .035, "iron")
    # wheel towers
    R = .62
    for t, z in enumerate(T):
        for q in (-1, 1):
            s(r, (q * 1.15, .8, z), (q * .12, 3.3, z), .12, "blue")
            s(r, (q * .95, 1.24, z - .02), (0, 2.1, z), .08, "blue_d")
        s(r, (-1.3, .78, z), (1.3, .78, z), .18, "blue")
        s(r, (-.55, 2.3, z), (.55, 2.3, z), .08, "blue_d")
        b(r, (.4, .32, .3), (0, .98, z), "yellow", bevel=0)
        s(r, (-.95, .8, z), (.95, .8, z), .07, "iron")
        for i, q in enumerate((-1, 1)):
            axle(s(r, (q * 1.0, .72, z), (q * 1.0, .64, z + .32), .12, "iron"))
            p = grp(f"Anim_Wheel{'AB'[t]}{'LR'[i]}", r, (q * 1.0, R, z + .36))
            c(p, R - .04, .26, (0, 0, 0), "tire", 11, "z")
            c(p, R * .5, .32, (0, 0, 0), "steel_l", 7, "z")
            for k in range(9):
                a = 2 * math.pi * k / 9
                bx(p, (.1, .09, .25), (math.sin(a) * (R - .045), math.cos(a) * (R - .045), 0), "tire", rot=(0, 0, -math.degrees(a)))
    # drops with sprinklers, some hoses are gone
    n = 0
    for i, z in enumerate([2.2 + k * 1.62 for k in range(14)]):
        if i in (5,) or min(abs(z - T[0]), abs(z - T[1])) < .45:
            continue
        q = .16 if i % 2 else -.16
        tube(r, [(0, h(z) + .05, z), (q, h(z) + .14, z), (q * 1.6, h(z) - .3, z), (q * 1.6, 1.75, z)], .028, "iron", 3)
        c(r, .075, .1, (q * 1.6, 1.72, z), "green_l", 5, r2=.03)
        point(r, f"Spray{n}", (q * 1.6, 1.65, z))
        n += 1
    point(r, f"SprayEnd", (0, 3.9, L + .35))
    for z in (4, 9, 16, 20.5):      # rust
        s(r, (0, h(z), z - .3), (0, h(z), z + .3), .235, "rust")
    col(r, "Tower", (2.2, 3, 2.2), (0, 1.5, 0))
    for i, z in enumerate(T):
        col(r, f"Wheels{i}", (3.0, 1.3, .8), (0, .65, z + .15))
    NOTES["PivotArm"] = "origin = pivot axis; the arm reaches along +z. Wheels turn around their local z axis."


# ================================================================ crop duster

@prop("CropDuster", (11, 3, 8), 1800, spins=(("Anim_Prop", "z"),))
def duster(r):
    """Biplane on its tail wheel, nose +z. Built level, tilted at the end."""
    g = grp("Plane", r, (0, 0, 0))
    ring = [  # z, half width, bottom, top
        (2.9, .5, .95, 1.95), (1.6, .56, .78, 2.05), (.3, .56, .75, 2.1), (-1.0, .46, .85, 2.0), (-2.6, .22, 1.15, 1.72), (-3.75, .06, 1.35, 1.6)]
    v, f, tn = [], [], []
    for z, w, lo, hi in ring:
        h = hi - lo
        v += [(-w * .55, lo, z), (w * .55, lo, z), (w, lo + h * .3, z), (w, lo + h * .72, z), (w * .5, hi, z), (-w * .5, hi, z), (-w, lo + h * .72, z), (-w, lo + h * .3, z)]
    for k in range(len(ring) - 1):
        for i in range(8):
            j = (i + 1) % 8
            f.append([k * 8 + i, k * 8 + j, k * 8 + 8 + j, k * 8 + 8 + i])
            tn.append(1 if i in (2, 6) else (2 if i in (0, 1, 7) else 0))
    f += [list(range(8)), list(range(40, 48))]
    mesh(g, v, f, "yellow blue yellow", tn + [0, 0])
    # radial engine
    c(g, .56, .5, (0, 1.45, 3.05), "blue", 10, "z", r2=None)
    c(g, .42, .1, (0, 1.45, 3.31), "dark", 10, "z")
    for i in range(7):
        a = 2 * math.pi * i / 7
        bx(g, (.12, .22, .14), (math.sin(a) * .29, 1.45 + math.cos(a) * .29, 3.4), "steel_d", rot=(0, 0, -math.degrees(a)))
    axle(c(g, .13, .3, (0, 1.45, 3.42), "steel_l", 7, "z"))
    tube(g, [(.42, 1.0, 3.05), (.62, .85, 2.7), (.62, .8, 2.0)], .07, "rust", 5)
    p = grp("Anim_Prop", g, (0, 1.45, 3.66))
    c(p, .15, .24, (0, 0, .02), "red", 7, "z", r2=.05)
    for q in (-1, 1):
        prof = [(q * .05, -.09), (q * .5, -.13), (q * 1.05, -.05), (q * 1.08, .06), (q * .5, .1), (q * .05, .08)]
        prismz(p, [(y, x) for x, y in prof], -.035, .035, "wood_l")
        prismz(p, [(y * 1.05, x) for x, y in ((q * .92, -.085), (q * 1.07, -.05), (q * 1.1, .06), (q * .92, .085))], -.045, .045, "yellow")

    def wing(y, span, z, chord, dih, seedk):
        n = 5
        for q in (-1, 1):
            for i in range(n):
                x0, x1 = span * i / n, span * (i + 1) / n
                k = ("yellow", "yellow", "yellow", "cream", "red")[i]
                if (seedk, q, i) == (1, 1, 2):
                    k = "cream_d"
                y0, y1 = y + dih * x0, y + dih * x1
                c0, c1 = (chord, chord) if i < n - 1 else (chord, chord * .78)
                sec = lambda x, yy, cc: [(x, yy - .05, z - cc / 2), (x, yy - .05, z + cc * .42), (x, yy + .02, z + cc / 2), (x, yy + .09, z + cc * .2), (x, yy - .01, z - cc / 2)]
                vv = sec(q * x0, y0, c0) + sec(q * x1, y1, c1)
                ff = [[j, (j + 1) % 5, 5 + (j + 1) % 5, 5 + j] for j in range(5)]
                if i == n - 1:
                    ff += [[5, 6, 7, 8, 9]]
                o = mesh(g, vv, ff, k)
                mid = Vector(bev.U(*[sum(a[d] for a in vv) / 10 for d in range(3)]))
                for pp in o.data.polygons:
                    if pp.normal.dot(pp.center - mid) < 0:
                        pp.flip()
                o["held"] = True        # open at the joint to its neighbour
    wing(2.95, 5.5, 1.35, 1.45, .0, 0)
    wing(1.02, 4.9, .95, 1.35, .035, 1)
    for q in (-1, 1):
        # struts and wires
        for z in (.95, 1.75):
            s(g, (q * 3.4, 1.12, z - .4), (q * 3.5, 2.95, z), .07, "blue")
            s(g, (q * .42, 2.0, z), (q * .7, 2.93, z), .06, "blue")
        s(g, (q * .5, 1.05, 1.2), (q * 3.45, 2.91, 1.4), .025, "iron")
        s(g, (q * 3.4, 1.16, 1.1), (q * .7, 2.91, 1.5), .025, "iron")
        # spray boom behind the lower wing
        s(g, (q * .3, .82, .12), (q * 4.6, .98, .12), .05, "steel")
        for i in range(6):
            x = .8 + i * .72
            c(g, .035, .14, (q * x, .82 + .037 * (x - .3) - .06, .12), "green_l", 4)
            if i % 2:
                s(g, (q * x, .84 + .037 * (x - .3), .12), (q * x, 1.0 + .035 * x, .5), .035, "steel")
        # landing gear
        s(g, (q * .4, .9, 1.9), (q * .95, .42, 2.05), .1, "blue_d")
        s(g, (q * .4, .9, 1.4), (q * .95, .42, 2.0), .07, "blue_d")
        c(g, .4, .2, (q * 1.05, .42, 2.05), "tire", 10, "x")
        c(g, .2, .26, (q * 1.05, .42, 2.05), "cream", 7, "x")
        # tailplane
        bx(g, (1.2, .1, .16), (q * .76, 1.525, -3.8), "red")
    prism(g, [(-3.9, 0), (-2.95, 0), (-2.85, .04), (-3.05, .08), (-3.9, .05)], 1.43, (0, 1.5, 0), "yellow")
    s(g, (-1.0, .42, 2.05), (1.0, .42, 2.05), .06, "iron")
    prism(g, [(-4.0, 1.45), (-3.2, 1.45), (-2.85, 1.62), (-3.35, 2.3), (-3.62, 2.52), (-4.0, 2.48)], .05, (0, 0, 0), "yellow")
    prism(g, [(-4.02, 1.75), (-3.72, 1.75), (-3.72, 2.36), (-4.02, 2.3)], .065, (0, 0, 0), "red")
    # cockpit: open, windscreen, headrest
    decal(g, [(-.24, 2.08, .1), (.24, 2.08, .1), (.24, 2.03, -.62), (-.24, 2.03, -.62)], .04, "dark", (0, 1, -.07))
    for q in (-1, 1):
        s(g, (q * .27, 2.1, .15), (q * .27, 2.04, -.66), .06, "wood_d")
    bx(g, (.5, .28, .16), (0, 2.12, -.72), "wood_d")
    sheet_poly(g, [(-.3, 2.05, .22), (.3, 2.05, .22), (.24, 2.36, .1), (-.24, 2.36, .1)], .025, "glass_l", (0, .4, 1), True)
    # hopper lid, patches, tail wheel
    c(g, .27, .1, (0, 2.08, .75), "steel", 8)
    for q in (-1, 1):
        decal(g, [(q * .567, 1.25, .5), (q * .567, 1.25, 1.1), (q * .567, 1.6, 1.0), (q * .567, 1.6, .55)], .012, "cream_d", (q, 0, 0))
    s(g, (0, 1.4, -3.4), (0, 1.0, -3.65), .06, "steel_d")
    c(g, .16, .1, (0, .98, -3.68), "tire", 8, "x")
    # stand it on three wheels
    a = math.degrees(math.atan2(.98 - .16 - .02, 2.05 + 3.68))
    g.rotation_euler = bev.conv((-a, 0, 0))
    bev.settle(g)
    g.location.y -= .34
    col(r, "Body", (1.6, 2, 7), (0, 1, .2))
    col(r, "Wing", (9.8, 1.0, 1.4), (0, 1.4, 1.3))


# ================================================================ tractor, truck, wagon

@prop("Tractor", (2.4, 2.6, 4), 1100)
def tractor(r):
    prism(r, [(.0, .75), (1.62, .75), (1.7, .9), (1.7, 1.45), (1.55, 1.58), (.0, 1.68)], .38, (0, 0, 0), "blue_d blue blue_l", bevel=.03)
    bx(r, (.6, .56, .06), (0, 1.12, 1.71), "iron")
    for i in range(3):
        bx(r, (.54, .04, .05), (0, .96 + i * .16, 1.74), "steel_l")
    for q in (-1, 1):
        c(r, .1, .1, (q * .3, 1.32, 1.72), "cream", 7, "z")
        bx(r, (.05, .4, .9), (q * .385, 1.15, .85), "iron")
        bx(r, (.05, .1, 1.3), (q * .385, 1.48, .85), "cream")
        # mudguards
        prism(r, [(-1.75, 1.0), (-1.6, 1.42), (-1.15, 1.66), (-.6, 1.6), (-.3, 1.3), (-.4, 1.25), (-.65, 1.47), (-1.13, 1.52), (-1.5, 1.32), (-1.62, 1.0)], .22, (q * .72, 0, 0), "blue")
        lug_wheel(r, q * .93, .74, -1.05, .74, .42, "red", 0, 12)
        lug_wheel(r, q * .78, .4, 1.2, .4, .24, "red", 0, 10)
    b(r, (.7, .55, 1.75), (0, .82, -.8), "iron", bevel=.03)
    c(r, .09, 1.3, (0, .74, -1.05), "iron", 6, "x")
    c(r, .1, 1.4, (0, .42, 1.2), "iron", 6, "x")
    b(r, (.3, .38, .3), (0, .64, 1.15), "iron", bevel=0)
    # seat, wheel, roof on four posts (one is bent)
    b(r, (.5, .14, .46), (0, 1.3, -1.05), "wood_d", bevel=0)
    bx(r, (.46, .5, .12), (0, 1.55, -1.3), "wood_d", rot=(-10, 0, 0))
    s(r, (0, 1.05, -.95), (0, 1.3, -1.05), .3, "iron")
    s(r, (0, 1.6, .0), (0, 1.82, -.36), .05, "iron")
    hoop(r, .2, .025, (0, 1.8, -.34), "iron", 8, 3)
    s(r, (-.2, 1.8, -.34), (.2, 1.8, -.34), .05, "iron")
    for q in (-1, 1):
        s(r, (q * .62, 1.2, -1.45), (q * .6, 2.5, -1.45), .06, "iron")
        s(r, (q * .34, 1.6, -.02), (q * .55, 2.5, -.05), .05, "iron")
    b(r, (1.45, .1, 1.75), (0, 2.5, -.75), "cream", bevel=0, rot=(-2, 0, 0))
    bx(r, (.6, .05, .8), (.3, 2.56, -.6), "rust", rot=(-2, 0, 0))
    c(r, .05, .8, (.22, 1.95, .95), "rust", 6)
    c(r, .075, .26, (.22, 2.02, .95), "iron", 6)
    # hitch
    s(r, (0, .6, -1.5), (0, .45, -2.15), .12, "iron")
    for q in (-1, 1):
        s(r, (q * .3, .62, -1.55), (q * .32, .42, -2.1), .07, "steel_d")
    bx(r, (.8, .08, .08), (0, .44, -2.08), "steel_d")
    for o in r.children:
        o.location.y -= .2
    col(r, "Body", (2.3, 1.7, 2.1), (0, .85, -.75))
    col(r, "Hood", (1.8, 1.6, 1.8), (0, .8, 1.1))


@prop("GrainTruck_Tipped", (7, 2.6, 3.4), 1800)
def truck(r):
    """Lies on its side: cab at +x, wheels point to -z, the load has poured out towards +z."""
    g = grp("Truck", r)
    # built upright along x with the wheels down, then turned onto its side
    b(g, (6.0, .28, .8), (0, .84, 0), "iron", bevel=0)
    b(g, (1.5, 1.35, 2.1), (2.1, 1.6, 0), "cream cream_d cream", bevel=.06)
    prism(g, [(-1.03, 2.2), (1.03, 2.2), (.89, 2.85), (-.89, 2.85)], .56, (1.95, 0, 0), "cream", bevel=.04)
    decal(g, [(2.51, 2.28, -.78), (2.51, 2.28, .78), (2.51, 2.76, .7), (2.51, 2.76, -.7)], .015, "dark", (1, 0, 0))
    decal(g, [(2.51, 2.28, -.78), (2.51, 2.28, -.2), (2.51, 2.76, -.7)], .03, "glass_l", (1, 0, 0))
    for q in (-1, 1):
        decal(g, [(1.55, 2.28, q * 1.0), (2.35, 2.28, q * 1.0), (2.35, 2.74, q * .905), (1.55, 2.74, q * .905)], .03, "glass", (0, .2, q))
        bx(g, (.07, .1, .1), (2.3, 1.9, q * 1.06), "iron")
    bx(g, (.1, .6, 1.2), (2.86, 1.45, 0), "iron")
    for i in range(3):
        bx(g, (.1, .06, 1.1), (2.89, 1.27 + i * .18, 0), "steel_l")
    for q in (-1, 1):
        c(g, .13, .1, (2.88, 1.5, q * .76), "steel_l", 8, "x")
    bx(g, (.2, .28, 2.0), (2.95, .82, 0), "steel_d")
    # box with side boards
    b(g, (4.3, .18, 2.3), (-.95, 1.05, 0), "wood_d", bevel=0)
    for q in (-1, 1):
        for i, y in enumerate((1.32, 1.68, 2.04)):
            bx(g, (4.26, .3, .08), (-.95, y, q * 1.1), ("red", "red_d", "red")[i])
        for x in (-2.9, -1.6, -.3, 1.0):
            bx(g, (.12, 1.15, .1), (x, 1.68, q * 1.15), "wood")
    for x in (-3.04, 1.12):
        bx(g, (.08, 1.1, 2.1), (x, 1.66, 0), "red_d")
    for x in (2.1, -1.3, -2.35):
        c(g, .07, 1.9, (x, .52, 0), "iron", 6, "x", rot=(90, 0, 0))
        for q in (-1, 1):
            c(g, .5, .3, (x, .52, q * .86), "tire", 10, "z", bevel=.04)
            c(g, .25, .35, (x, .52, q * .86), "rust", 7, "z")
    c(g, .2, .9, (.2, .8, -.52), "steel", 8, "x")
    g.scale = (1.09, 1.0, 1.0)
    g.rotation_euler = bev.conv((79, 0, 0))
    bev.settle(g)
    bev.bpy.context.view_layer.update()
    g.location = bev.U(-.05, -g.location.z * -1 - .05, -1.72)
    # the load
    heap(r, 1.35, .95, "gold gold_d gold_l", 5, 12, 4, (-1.4, 0, .25), 1.5, .92)
    heap(r, .8, .4, "gold gold_d gold_l", 8, 9, 3, (.9, 0, .65), 1.3, 1.0)
    for x, z, q, sd in ((-2.9, .9, .55, 1), (2.1, .7, .5, 2)):
        bev.patch("p", q, (x, 0, z), m("gold_d"), r, 8, sd, .03)
    bx(r, (.9, .06, .3), (2.6, .05, 1.1), "red", rot_y=25)
    bx(r, (1.1, .06, .28), (-.2, .28, 1.05), "red_d", rot=(12, -15, 0))
    for o in r.children:
        o.location.y -= .2
    col(r, "Truck", (6.6, 2.2, 2.4), (0, 1.1, -.35))
    col(r, "Load", (3.0, .7, .6), (-1.4, .35, 1.1))


@prop("GrainWagon", (3, 3.6, 9), 1500)
def wagon(r):
    """Hopper wagon, track along z."""
    b(r, (2.5, .2, 8.2), (0, 1.14, 0), "iron", bevel=0)
    # hopper body: sloped ends, ribs
    prism(r, [(-3.9, 2.0), (-2.6, 1.0), (2.6, 1.0), (3.9, 2.0), (3.9, 3.2), (-3.9, 3.2)], 1.3, (0, 0, 0), "rust_d rust rust", bevel=0)
    for q in (-1, 1):
        for i in range(7):
            z = -3.3 + i * 1.1
            lo = 1.17 if abs(z) < 2.6 else 1.95
            bx(r, (.12, 3.12 - lo, .12), (q * 1.32, (3.12 + lo) / 2, z), "rust_d")
        bx(r, (.16, .16, 7.95), (q * 1.32, 3.18, 0), "rust_l")
        decal(r, [(q * 1.3, 2.0, -.95), (q * 1.3, 2.0, .95), (q * 1.3, 2.85, .95), (q * 1.3, 2.85, -.95)], .016, "cream_d", (q, 0, 0))
        # an ear of wheat as the company sign
        x = q * 1.3
        bx(r, (.1, .68, .045), (x, 2.42, 0), "gold_d")
        for i in range(3):
            for e in (-1, 1):
                decal(r, [(x, 2.3 + i * .16, 0), (x, 2.36 + i * .16, e * .2), (x, 2.5 + i * .16, e * .13)], .035, "gold_d", (q, 0, 0))
        # sill, steps, brake wheel
        bx(r, (.1, .2, 8.3), (q * 1.26, 1.13, 0), "steel_d")
    for q in (-1, 1):
        bx(r, (2.7, .15, .16), (0, 3.17, q * 3.92), "rust_l")
        for x in (-.7, 0, .7):
            s(r, (x, 2.05, q * 3.94), (x, 3.15, q * 3.94), .09, "rust_d")
        s(r, (.95, 1.15, q * 4.02), (.95, 3.2, q * 3.98), .05, "steel_d")
        s(r, (1.25, 1.15, q * 4.02), (1.25, 3.2, q * 3.98), .05, "steel_d")
        for i in range(5):
            y, z = 1.45 + i * .38, q * (4.02 - .0195 * (.3 + i * .38))
            s(r, (.96, y, z), (1.24, y, z), .03, "steel_d")
        for x in (-.75, .75):       # buffers
            c(r, .1, .42, (x, 1.1, q * 4.19), "iron", 7, "z")
            c(r, .22, .08, (x, 1.1, q * 4.42), "steel_d", 9, "z")
        bx(r, (.16, .16, .4), (0, 1.1, q * 4.22), "iron")
    # grain with a tarp pulled back
    heap(r, 1.22, .42, "gold gold_d gold_l", 3, 11, 3, (0, 3.1, 1.3), 1.0, 2.05)
    prismz(r, [(-1.47, 3.22), (-1.0, 3.45), (0, 3.56), (1.0, 3.45), (1.47, 3.22), (1.47, 3.0), (-1.47, 3.0)], -3.87, -1.0, "green_d")
    for z in (-3.4, -2.4, -1.4):
        s(r, (-.99, 3.47, z), (0, 3.58, z), .06, "green")
        s(r, (0, 3.58, z), (.99, 3.47, z), .05, "green")
    c(r, .14, 2.7, (0, 3.52, -.95), "green", 7, "x")
    # outlet chutes and bogies
    for z in (-1.4, 1.4):
        b(r, (1.0, .5, 1.1), (0, .8, z), "steel_d", bevel=0, taper=1.5)
    for z in (-2.95, 2.95):
        b(r, (1.86, .46, 1.5), (0, .83, z), "iron", bevel=0)
        for q in (-1, 1):
            bx(r, (.16, .26, 1.9), (q * .98, .5, z), "steel_d")
            for e in (-.62, .62):
                c(r, .45, .14, (q * .76, .45, z + e), "rust_d", 12, "x")
                c(r, .14, .3, (q * .92, .45, z + e), "iron", 6, "x")
        for e in (-.62, .62):
            c(r, .06, 1.4, (0, .45, z + e), "iron", 5, "x")
    col(r, "Wagon", (2.8, 3.2, 8.4), (0, 1.6, 0))


# ================================================================ small gear

@prop("Plow", (2.4, 1.3, 2.6), 500)
def plow(r):
    s(r, (-.85, .78, -1.1), (.75, .78, .85), .13, "red")
    s(r, (-.9, .78, .15), (.75, .78, .8), .1, "red_d")
    for i in range(4):
        t = .06 + i * .29
        x, z = -.85 + 1.6 * t, -1.1 + 1.95 * t
        s(r, (x, .8, z), (x, .22, z + .16), .09, "red_d")
        v = [(x - .02, .02, z + .42), (x + .4, .03, z - .05), (x + .52, .42, z - .25), (x + .1, .5, z + .1), (x - .06, .03, z + .36), (x + .34, .04, z - .11), (x + .46, .42, z - .31), (x + .02, .5, z + .04)]
        mesh(r, v, [[0, 1, 2, 3], [4, 7, 6, 5], [0, 4, 5, 1], [1, 5, 6, 2], [2, 6, 7, 3], [3, 7, 4, 0]], "steel_l" if i % 2 else "steel")
    c(r, .34, .12, (-1.05, .34, -.55), "tire", 10, "x")
    c(r, .16, .18, (-1.05, .34, -.55), "rust", 7, "x")
    s(r, (-1.0, .34, -.55), (-.62, .8, -.75), .07, "steel_d")
    for q in (-1, 1):
        s(r, (.2 + q * .4, .72, .8), (.2 + q * .1, 1.25, .95), .08, "red")
        s(r, (.2 + q * .4, .72, .75), (.2 + q * .38, .62, 1.3), .08, "iron")
    s(r, (.2, 1.2, .95), (-.45, .8, -.61), .06, "steel_d")
    s(r, (-.28, .72, .82), (.75, .72, .82), .09, "iron")
    col(r, "Plow", (2.2, 1, 2.2), (0, .5, 0))


@prop("SeedDrill", (4, 1.6, 2), 900)
def drill(r):
    prism(r, [(-.4, .75), (.3, .75), (.52, 1.42), (-.58, 1.42)], 1.65, (0, 0, -.1), "green_d green green", bevel=.03)
    b(r, (3.4, .08, 1.18), (0, 1.45, -.13), "yellow", bevel=0)
    for x in (-.8, .8):
        bx(r, (.3, .05, .08), (x, 1.51, -.45), "iron")
    decal(r, [(-.9, .95, .28), (.9, .95, .28), (.9, 1.2, .36), (-.9, 1.2, .36)], .025, "cream", (0, -.31, 1))
    b(r, (3.5, .12, .14), (0, .72, -.05), "iron", bevel=0)
    for q in (-1, 1):
        lug_wheel(r, q * 1.83, .58, -.1, .56, .22, "yellow", 0, 12)
    c(r, .06, 3.6, (0, .58, -.1), "iron", 6, "x")
    for i in range(9):
        x = -1.4 + i * .35
        tube(r, [(x, .78, -.2), (x, .5, -.42), (x, .2, -.55)], .035, "iron", 3)
        c(r, .19, .035, (x + .075, .19, -.52), "steel_l", 8, "x")
        s(r, (x + .05, .19, -.52), (x + .05, .68, -.08), .052, "steel_d")
    bx(r, (3.3, .07, .3), (0, .5, -.86), "wood")         # foot board
    for x in (-1.4, 0, 1.4):
        s(r, (x, .7, -.1), (x, .48, -.95), .06, "steel_d")
    s(r, (-.8, .7, .0), (0, .45, 1.0), .09, "red_d")
    s(r, (.8, .7, .0), (0, .45, 1.0), .09, "red_d")
    bx(r, (.16, .12, .22), (0, .44, .92), "iron")
    s(r, (0, .0, .85), (0, .45, .9), .07, "iron")
    col(r, "Drill", (3.9, 1.5, 1.4), (0, .75, -.2))


@prop("FuelTank", (2.6, 2.2, 1.4), 600)
def tank(r):
    c(r, .55, 2.2, (0, 1.42, 0), "red", 12, "x", bevel=.08)
    c(r, .565, .5, (.2, 1.42, 0), "cream_d", 12, "x")
    for x in (-.75, .75):
        c(r, .575, .07, (x, 1.42, 0), "red_d", 12, "x")
        for q in (-1, 1):
            s(r, (x, .0, q * .58), (x, 1.05, q * .42), .1, "iron")
        s(r, (x, .5, -.52), (x, .5, .52), .07, "iron")
        s(r, (x, .15, -.55), (x, .95, .43), .05, "steel_d")
    for q in (-1, 1):
        s(r, (-.75, .5, q * .5), (.75, .5, q * .5), .06, "iron")
    c(r, .16, .12, (-.3, 2.0, 0), "iron", 8)
    c(r, .05, .22, (.4, 2.05, 0), "steel_d", 6)
    # pump and hose
    b(r, (.3, .5, .34), (1.16, 1.1, .0), "yellow", bevel=.03)
    c(r, .09, .05, (1.16, 1.2, .18), "cream", 8, "z")
    tube(r, [(1.2, .95, .16), (1.24, .5, .3), (1.05, .16, .45), (.55, .08, .56), (.2, .22, .55), (.18, .5, .53)], .035, "tire", 5)
    s(r, (.18, .45, .52), (.2, .68, .62), .07, "iron")
    b(r, (2.3, .1, 1.38), (0, .05, 0), "conc_d", bevel=0)
    stain(r, .85, .112, .3, .3, "iron", 3)
    c(r, .17, .36, (-1.02, .27, .4), "blue", 7)
    col(r, "Tank", (2.5, 2, 1.3), (0, 1, 0))


@prop("Windsock", (2.2, 5, .65), 300, centre=False)
def windsock(r):
    c(r, .32, .16, (0, .08, 0), "conc_d", 8)
    c(r, .07, 4.75, (0, 2.45, 0), "steel_l", 6, r2=.045)
    for i in range(3):
        c(r, .085 - .007 * i, .3, (0, 1.2 + i * 1.1, 0), "red", 6)
    c(r, .08, .1, (0, 4.86, 0), "iron", 6)
    p = grp("Anim_Sock", r, (0, 4.6, 0))
    c(p, .09, .16, (0, 0, 0), "iron", 6)
    s(p, (0, 0, 0), (.24, .02, 0), .04, "iron")
    pts, rad = [(.22, .0), (.62, -.06), (1.02, -.16), (1.42, -.32), (1.78, -.54)], [.31, .27, .23, .19, .15]
    v, f, tn, n = [], [], [], 7
    for k, ((x, y), q) in enumerate(zip(pts, rad)):
        tilt = .12 + .16 * k
        for i in range(n):
            a = 2 * math.pi * i / n
            v.append((x + math.cos(a) * q * math.sin(tilt), y + math.cos(a) * q * math.cos(tilt), math.sin(a) * q))
    for k in range(4):
        for i in range(n):
            j = (i + 1) % n
            f.append([k * n + i, k * n + j, k * n + n + j, k * n + n + i])
            tn.append(k % 2)
    m0 = len(f)
    f += [list(range(n)), list(range(4 * n, 5 * n))]
    mesh(p, v, f, "orange cream dark", tn + [2, 2])
    hoop(p, .31, .025, (.22, 0, 0), "iron", 7, 3, "x")
    col(r, "Pole", (.4, 3, .4), (0, 1.5, 0))
    NOTES["Windsock"] = "origin = pole; Anim_Sock turns around y"
