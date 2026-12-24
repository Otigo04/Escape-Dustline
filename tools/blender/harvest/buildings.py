"""Harvest Fields: the buildings. The hall of the Cathedral, the barn and the hangar can be entered."""
import math
import random

from mathutils import Vector

from harvest.kit import (prop, group, decal, col, point, prism, prismz, sheet_poly, streak, letter, m, ms, b, bx, c, s, mesh, rev,
                         tube, hoop, extr, heap, lumps, stain, ladder, rails, bev, tone3)


def floor(r, w, d, key, at=(0, 0)):
    """Slab whose top is at MapFloor.Top (2 cm), so it neither flickers on the ground nor trips anyone."""
    g = group(r, "Floor") if not any(q.name.startswith("GRP_Floor") for q in r.children) else \
        next(q for q in r.children if q.name.startswith("GRP_Floor"))
    return bx(g, (w, .04, d), (at[0], 0, at[1]), key)


def broken_window(r, x, y, z, w, h, sg, seed, axis="z", frame="steel_d"):
    """Frame, dark opening, shards that still sit in the corners. (x, y, z) = middle on the wall face, sg = outward."""
    g = random.Random(seed)

    def put(a, q, o):
        return (x + a, y + q, z + sg * o) if axis == "z" else (x + sg * o, y + q, z + a)

    def plate(sw, sh, sd):
        return (sw, sh, sd) if axis == "z" else (sd, sh, sw)
    nrm = (0, 0, sg) if axis == "z" else (sg, 0, 0)

    def quad(a, q, lift, key):
        sheet_poly(r, [put(-a, -q, 0), put(a, -q, 0), put(a, q, 0), put(-a, q, 0)], lift, key, nrm)
    quad(w / 2 + .12, h / 2 + .12, .066, frame)
    decal(r, [put(-w / 2, -h / 2, 0), put(w / 2, -h / 2, 0), put(w / 2, h / 2, 0), put(-w / 2, h / 2, 0)], .08, "dark", nrm)
    bx(r, plate(.07, h + .04, .1), put(g.uniform(-.1, .1) * w, 0, .09), frame)
    for i, (qx, qy) in enumerate(((-1, -1), (1, 1), (1, -1))):
        if g.random() < .8:
            a, e = g.uniform(.35, .6) * w, g.uniform(.35, .75) * h
            decal(r, [put(qx * w / 2, qy * h / 2, 0), put(qx * (w / 2 - a), qy * h / 2, 0), put(qx * w / 2, qy * (h / 2 - e), 0)],
                  .094 + .012 * i, "glass_l", nrm)


def scallop(hx, hz, nx, nz, sag, grow=0.0, segs=3):
    """Footprint of a block of joined grain cells: arcs along every side."""
    out = []

    def side(p0, p1, n):
        p0, p1 = Vector(p0), Vector(p1)
        step = (p1 - p0) / n
        half = step.length / 2
        R = (half * half + sag * sag) / (2 * sag)
        nrm = Vector((step.y, -step.x)).normalized()
        a0 = math.asin(half / R)
        for i in range(n):
            mid = p0 + step * (i + .5) - nrm * (R - sag)
            for k in range(segs):
                a = -a0 + 2 * a0 * k / segs
                p = mid + (step.normalized() * math.sin(a) + nrm * math.cos(a)) * (R + grow)
                out.append((p.x, p.y))
    side((-hx, -hz), (hx, -hz), nx)
    side((hx, -hz), (hx, hz), nz)
    side((hx, hz), (-hx, hz), nx)
    side((-hx, hz), (-hx, -hz), nz)
    return out


# ================================================================ Cathedral

@prop("Cathedral", (22, 24, 14), 7000)
def cathedral(r):
    HX, HZ, SAG = 10.13, 6.12, .9
    FX, FZ = HX + .8, HZ + .796      # where the middle facets of the cells stand
    top = group(r, "Deco_Roof")
    floor(r, 20.8, 12.8, "conc_d")
    for q in (-1, 1):
        floor(r, 3.98, .36, "conc_d", (0, q * 6.59))
        # ---- hall walls, gate 4 m wide in the middle
        for e in (-1, 1):
            b(r, (8.7, 3.97, .4), (e * 6.35, 1.985, q * 6.5), "conc", bevel=.03)
            bx(r, (8.5, .55, .16), (e * 6.42, .275, q * 6.72), "conc_d")
            bx(r, (.42, 3.93, .62), (e * 2.24, 1.965, q * 6.56), "conc_l")                    # gate jamb
            for x in (6.06, 9.95):
                b(r, (.75, 3.9, .5), (e * x, 1.95, q * 6.68), "conc_l", bevel=.04, taper=.86)  # buttress
            col(r, "Wall", (8.7, 4, .45), (e * 6.35, 2, q * 6.5))
        bx(r, (4.3, .5, .36), (0, 3.7, q * 6.5), "conc_l")
        bx(r, (9.1, .12, .3), (q * 2.3, 3.6, q * 6.84), "iron")                               # rail of the sliding gate
        gx = q * 4.05
        b(r, (2.5, 3.3, .2), (gx, 1.78, q * 6.79), "red_d", bevel=0)
        for y in (.35, 1.8, 3.2):
            bx(r, (2.42, .16, .06), (gx, y, q * 6.91), "red")
        s(r, (gx - 1.05, .45, q * 6.91), (gx + 1.05, 1.7, q * 6.91), .05, "red", .12)
        broken_window(r, q * -4.1, 2.2, q * 6.7, 1.5, 1.1, q, 5 + q)
        broken_window(r, q * -8, 2.2, q * 6.7, 1.5, 1.1, q, 8 + q)
        broken_window(r, q * 8, 2.2, q * 6.7, 1.5, 1.1, q, 11 + q)
        streak(r, (q * -4.5, 1.6, q * 6.71), .5, 1.0, "run", "z", q)
        streak(r, (q * -7.6, 1.6, q * 6.71), .4, .9, "run", "z", q)
        # ---- gable ends of the hall
        b(r, (.4, 3.95, 12.7), (q * 10.5, 1.975, 0), "conc", bevel=.03)
        bx(r, (.16, .52, 13.2), (q * 10.72, .26, 0), "conc_d")
        col(r, "Side", (.45, 4, 13.2), (q * 10.5, 2, 0))
        for z in (-2.03, 2.03):
            b(r, (.5, 3.88, .75), (q * 10.68, 1.94, z), "conc_l", bevel=.04, taper=.86)
        for z in (-4.2, 0, 4.2):
            broken_window(r, q * 10.7, 2.3, z, 1.5, 1.2, q, int(20 + z + q), "x")
            streak(r, (q * 10.71, 1.65, z + .4), .4, 1.0, "run", "x", q)

    # ---- the cells: a block like a bundle of organ pipes
    extr(top, scallop(HX, HZ, 5, 3, SAG), 4.05, 15.0, "conc conc_l conc_d", lambda i: (0, 1, 0)[i % 3] if i // 3 % 5 != 3 else (0, 0, 2)[i % 3])
    for y0, y1, g, k in ((3.86, 4.5, .07, "conc_d"), (14.55, 15.1, .07, "conc_l")):
        extr(top, scallop(HX, HZ, 5, 3, SAG, g), y0, y1, k)
    for q in (-1, 1):   # lintel band over the hall, hides the wall top
        bx(top, (21.7, .42, .75), (0, 4.02, q * 6.45), "conc_l")
        bx(top, (.75, .4, 12.4), (q * 10.45, 4.02, 0), "conc_l")
        # gate canopy
        bx(top, (5, .12, 1.05), (0, 4.36, q * 6.42), "steel_d")

    # faded lettering, one letter on each cell
    for q in (-1, 1):
        for i, ch in enumerate("GRAIN"):
            x = -q * (i - 2) * HX * .4
            decal(top, [(x - .71, 9.8, q * FZ), (x + .71, 9.8, q * FZ), (x + .71, 12.8, q * FZ), (x - .71, 12.8, q * FZ)], .025, "cream_d", (0, 0, q))
            letter(top, ch, (x, 10.35, q * (FZ + .04)), 1.18, "red", q, .26)
        g = random.Random(4 + q)
        for i, x in enumerate((-2, -1, 0, 1, 2)):
            streak(top, (x * HX * .4 + g.uniform(-.3, .3), 14.5, q * FZ), g.uniform(.35, .7), g.uniform(1.0, 1.6), "run", "z", q)
            streak(top, (x * HX * .4 + g.uniform(-.4, .4), 9.5 - .95, q * FZ), g.uniform(.3, .8), g.uniform(1.4, 3.2),
                   g.choice(("run", "run", "conc_d")), "z", q)
        # a cell has burst, the grain stands behind the hole
        hx, hy, zf = -q * HX * .4, 6.3, q * FZ
        rim = [(-.6, -.75), (-.2, -1.15), (.35, -1.0), (.7, -.4), (.62, .2), (.7, .6), (.35, .85), (.05, .7), (-.3, 1.0), (-.68, .55), (-.55, .0)]
        decal(top, [(hx + a, hy + y, zf) for a, y in rim], .02, "dark", (0, 0, q))
        decal(top, [(hx + a * .86, hy + y * .86, zf) for a, y in rim[:4]] + [(hx + .35, hy - .1, zf), (hx - .1, hy + .12, zf), (hx - .46, hy - .15, zf)],
              .04, "gold", (0, 0, q))
        streak(top, (hx + .1, hy - .75, zf), .5, 1.0, "gold_d", "z", q, .05)
        for z in (-1, 0, 1):
            zz = z * HZ * 2 / 3
            streak(top, (q * FX, 14.5, zz + g.uniform(-.2, .2)), g.uniform(.5, .9), g.uniform(3, 5.2), "run", "x", q)
            bx(top, (.1, 1.5, .55), (q * FX, 6.6, zz), "dark")                                   # slit windows
            for e in (-1, 1):
                bx(top, (.16, .1, .8), (q * FX, 6.6 + e * .78, zz), "conc_d")
            streak(top, (q * FX, 5.75, zz + .1), .4, 1.1, "run", "x", q)

    # ---- roof of the cells
    for x, z in ((-9, 4.6), (-9, -4.6), (0, 4.9), (4.2, -4.9), (8.2, 4.8), (8.2, -4.8)):
        c(top, .7, .5, (x, 15.2, z), "steel_d", 8)
        c(top, .78, .1, (x, 15.47, z), "rust", 8)
    bev.patch("p", 1.1, (3, 15.085, 4.9), m("rust"), top, 8, 3, .035)
    bev.patch("p", .9, (-2, 15.085, -4.9), m("green_w"), top, 8, 5, .035)
    pts = [(-10.2, -6.1), (-10.2, 6.1)]
    rails(top, [(10.3, -5.6), (10.3, 0), (10.3, 5.6)], 15.05, "rust", 1.0)
    rails(top, [(-3, -6.2), (1, -6.2), (5, -6.2)], 15.05, "rust", 1.0)
    rails(top, [(1, 6.2), (5, 6.2), (9, 6.2)], 15.05, "rust", 1.0)

    # ---- long head house in rusty sheet
    b(top, (14.2, 3.4, 5.4), (2.9, 16.5, 0), "steel", bevel=.04)
    for q in (-1, 1):
        for i in range(6):
            x = -3.0 + i * 2.52
            bx(top, (.14, 3.1, .1), (x, 16.6, q * 2.72), "steel_d")
        for i, x in enumerate((-1.5, 1.02, 3.54, 6.06, 8.58)):
            broken_window(top, x, 17.0, q * 2.7, .95, 1.1, q, 40 + i * 3 + q, frame="rust_d")
            streak(top, (x + .2, 16.35, q * 2.7), .4, 1.1, "rust", "z", q, .04)
        bx(top, (1.1, 1.5, .07), (4.8, 15.95, q * 2.75), "rust")
    for z in (-1.6, 0, 1.6):
        bx(top, (.1, 3.1, .14), (10.02, 16.6, z), "steel_d")
    broken_window(top, 10.0, 16.9, .8, 1.0, 1.1, 1, 77, "x", "rust_d")
    prism(top, [(-3.05, 18.1), (3.05, 18.1), (0, 19.75)], 7.35, (2.85, 0, 0), "rust_d")
    n = Vector((0, 3.05, 1.65)).normalized()
    for q in (-1, 1):
        nn = (0, n.y, q * n.z)
        for i in range(6):
            x0 = -4.55 + i * 2.48 + q * .01
            k = ("steel", "steel_d", "rust", "steel", "steel_l", "steel_d")[(i * (3 + q)) % 6]
            y = lambda z: 19.75 - abs(z) * 1.65 / 3.05
            z0, z1 = q * .02, q * 3.2
            sheet_poly(top, [(x0, y(z0), z0), (x0 + 2.4, y(z0), z0), (x0 + 2.4, y(z1), z1), (x0, y(z1), z1)], .06, k, nn)
    bx(top, (14.9, .16, .3), (2.85, 19.8, 0), "steel_d")
    for x in (0, 4.8, 8.4):   # turning vents
        c(top, .2, .5, (x, 20.05, 0), "steel_d", 6)
        c(top, .36, .42, (x, 20.45, 0), "steel_l", 8, r2=.2)

    # ---- the tower
    TX, TW, TD = -6.75, 6.0, 7.0
    b(top, (TW, 7.0, TD), (TX, 18.4, 0), "conc_l conc conc_l", bevel=.06, tone=lambda f: 1 if f.normal.y < .3 and abs(f.normal.x) > .5 else 0)
    for ex in (-1, 1):
        for ez in (-1, 1):
            b(top, (.7, 7.05, .7), (TX + ex * (TW / 2 - .22), 18.5, ez * (TD / 2 - .22)), "conc_d", bevel=.04)
    bx(top, (TW + .5, .3, TD + .5), (TX, 21.85, 0), "conc_d")
    b(top, (TW + .9, 1.75, TD + .9), (TX, 22.82, 0), "rust rust_d rust_l", bevel=0, taper=.12,
      tone=lambda f: 0 if abs(f.normal.z) > .3 else (2 if f.normal.x < 0 else 1))
    for ex in (-1, 1):
        for ez in (-1, 1):
            s(top, (TX + ex * 3.42, 21.99, ez * 3.92), (TX + ex * .38, 23.7, ez * .45), .16, "steel_d")
    c(top, .05, .75, (TX, 23.62, 0), "iron", 5)
    # rose windows: the reason for the name
    for side, sg in (("z", 1), ("z", -1), ("x", -1)):
        def at(a, y, o):
            return (TX + a, y, sg * (TD / 2 + o)) if side == "z" else (TX + sg * (TW / 2 + o), y, a)
        cy, R = 18.95, 1.55
        c(top, R, .1, at(0, cy, 0), "dark", 12, side)
        hoop(top, R + .06, .16, at(0, cy, .02), "conc_d", 12, 4, side)
        hoop(top, .42, .07, at(0, cy, .08), "rust_d", 8, 4, side)
        for i in range(10):
            w = math.pi * i / 5
            s(top, at(math.cos(w) * .4, cy + math.sin(w) * .4, .105), at(math.cos(w) * R, cy + math.sin(w) * R, .105), .09, "rust_d")
        nrm = (0, 0, sg) if side == "z" else (sg, 0, 0)
        for i, k in enumerate(("glass_l", "gold_d", None, "glass", "gold", "glass_l", None, "gold_l", "glass", "gold_d")):
            if k is None:
                continue
            w0, w1 = math.pi * i / 5 + .06, math.pi * (i + 1) / 5 - .06
            far = R - .05 if i not in (3, 7) else R * .7
            decal(top, [at(math.cos(w) * q, cy + math.sin(w) * q, .055) for w, q in
                             ((w0, .45), (w0, far), (w1, R - .05), (w1, .45))], .02, k, nrm)
        for e in (-1, 1):
            bx(top, (.55, 1.1, .12) if side == "z" else (.12, 1.1, .55), at(e * 1.2, 16.15, .0), "dark")
            bx(top, (.8, .14, .26) if side == "z" else (.26, .14, .8), at(e * 1.2, 15.6, .05), "conc_d")
        streak(top, at(-.3, 17.25, 0), .7, 1.9, "run", side, sg)
        streak(top, at(1.7, 21.6, 0), .6, 1.8, "run", side, sg)
    # spouts from the tower to the cells
    for q in (-1, 1):
        tube(top, [(TX + 2.4, 20.9, q * 3.2), (TX + 2.9, 20.4, q * 4.3), (-1.2, 17.2, q * 4.7), (-.6, 15.0, q * 4.7)], .22, "steel", 6)
        tube(top, [(TX - 1.5, 17.6, q * 3.2), (TX - 1.8, 17.1, q * 4.4), (TX - 2.2, 15.4, q * 4.6)], .2, "rust", 6)
    # ladder up the front, between two cells, and one on the tower
    ladder(top, 6.08, 6.62, 4.4, 15.9, "rust_d", "x", .5, 1.25)
    ladder(top, -6.08, -6.62, 4.4, 15.9, "rust_d", "x", .5, 1.25)
    for y in (6, 9.8, 13.4):
        s(top, (6.08, y, 6.1), (6.08, y, 6.62), .06, "rust_d")
        s(top, (-6.08, y, -6.1), (-6.08, y, -6.62), .06, "rust_d")

    # ---- inside: four pillars, stairs to a landing, bucket lift, grain
    for x in (-5, 5):
        for z in (-3.3, 3.3):
            b(r, (.6, 3.9, .6), (x, 1.95, z), "conc_l", bevel=.05)
            bx(r, (.7, .7, .7), (x, .35, z), "yellow")
            col(r, "Pillar", (.7, 4, .7), (x, 2, z))
    for z in (-3.3, 3.3):
        bx(top, (20.4, .4, .4), (0, 3.95, z), "rust_d")
    # stairs on the -x wall
    N = 10
    for i in range(N):
        bx(r, (1.27, .06, .42), (-9.6, .26 + i * .27, -3.6 + i * .42), "steel_d")
    for x in (-10.22, -8.95):
        s(r, (x, .18, -3.85), (x, 2.78, .35), .07, "rust", .26)
    bx(r, (1.8, .1, 2.6), (-9.5, 2.82, 1.5), "steel_d")
    for x, z in ((-8.7, .35), (-8.7, 2.65)):
        bx(r, (.12, 2.85, .12), (x, 1.42, z), "rust")
    rails(r, [(-8.68, .3), (-8.68, 2.7)], 2.8, "yellow", 1.0)
    s(r, (-8.95, 3.4, .32), (-8.95, .9, -3.6), .05, "yellow")
    s(r, (-8.95, .02, -3.6), (-8.95, .95, -3.58), .1, "yellow")
    # nailed up at the foot: the landing leads nowhere
    for y, a in ((.5, 7), (.95, -8), (1.35, 4)):
        b(r, (1.5, .17, .05), (-9.58, y, -3.92), "wood_l", bevel=0, rot=(0, 0, a))
    col(r, "Stairs", (1.6, 3, 6.4), (-9.5, 1.5, -.7))
    # bucket lift
    b(r, (1.1, 3.94, .8), (-8.7, 1.97, -5.4), "red", bevel=.04)
    b(r, (1.6, .9, 1.2), (-8.7, .45, -5.3), "red_d", bevel=.04)
    bx(r, (.5, .7, .1), (-8.7, 2.4, -4.99), "steel_l")
    c(r, .28, .8, (-7.6, .5, -5.4), "blue", 8, "x")
    c(r, .3, .5, (-8.1, 1.25, -5.0), "iron", 8, "x")
    col(r, "Lift", (2.4, 3, 1.4), (-8.4, 1.5, -5.4))
    # sacks
    for i, (x, y, z, a) in enumerate(((-4.6, .22, -5.5, 5), (-3.6, .22, -5.6, -8), (-4.1, .6, -5.5, 12), (-6.6, .22, 5.6, 80), (-7.3, .22, 5.3, 95), (-6.9, .6, 5.5, 88))):
        b(r, (.95, .44, .6), (x, y, z), "cloth" if i % 2 else "cloth_d", bevel=0, rot_y=a, taper=.8)
    col(r, "Sacks", (2.1, .9, .9), (-4.1, .45, -5.6))
    col(r, "Sacks", (1.6, .9, 1.1), (-6.9, .45, 5.5))
    # grain: a hill under a hopper, a smaller one, drifts
    heap(r, 2.75, 2.3, "gold gold_d gold_l", 7, 10, 4, (7.5, 0, -3.6), 1.0, .97)
    heap(r, 1.7, 1.1, "gold gold_d gold_l", 9, 9, 3, (8.5, 0, 4.5))
    col(r, "Grain", (4.2, 1.6, 4.0), (7.9, .8, -4.0))
    col(r, "Grain", (2.6, .8, 2.6), (8.7, .4, 4.7))
    rev(top, [(2.75, .3), (3.1, .34), (4.1, 1.5)], (7.5, 0, -3.6), "steel_d", 8)
    c(top, .16, .95, (7.5, 2.62, -3.6), "gold_l", 6, r2=.24)
    for x, z, q, sd in ((3.6, -5.0, .9, 1), (-1.2, 5.4, .6, 2), (6.2, 4.6, .7, 4)):
        bev.patch("p", q, (x, .01, z), m("gold_d"), r, 8, sd, .035)
    # shovel in the hill
    s(r, (6.2, .7, -2.6), (5.2, 2.0, -1.7), .05, "wood_l")
    for x in (-5, 5):
        c(top, .3, .22, (x, 3.62, 0), "iron", 8, r2=.1)
        s(top, (x, 3.6, 0), (x, 4.1, 0), .04, "iron")
        c(top, .13, .12, (x, 3.48, 0), "amber", 6)
        point(r, "Light", (x, 3.3, 0))


# ================================================================ silo and conveyor

@prop("GrainSilo", (7, 16, 7), 900)
def silo(r):
    R = 3.28
    c(r, 3.5, .5, (0, .25, 0), "conc_d", 14)
    prof, y = [(.4, R)], .4
    rows = [2.4, 4.5, 6.6, 8.7, 10.8]
    for q in rows:
        prof += [(q - .09, R), (q, R + .08), (q + .09, R)]
    prof.append((13.0, R))
    g = random.Random(3)
    rust = {(k, i) for k in range(0, 40, 3) for i in range(14) if g.random() < .16}
    rev(r, prof, (0, 0, 0), "steel steel_l steel_d rust", 14,
        lambda k, i: 2 if k % 3 else (3 if (k, i) in rust else (1 if i % 5 == 1 else 0)))
    rev(r, [(12.9, 3.36), (13.08, 3.46), (15.35, .62)], (0, 0, 0), "steel_d steel rust", 14, lambda k, i: 2 if i in (3, 9) else (1 if i % 2 else 0))
    c(r, .62, .5, (0, 15.5, 0), "steel_l", 8)
    c(r, .74, .28, (0, 15.86, 0), "rust", 8, r2=.3)
    ladder(r, 0, 3.42, .45, 13.7, "rust_d", "x", .46, 1.1)
    for y in (4, 8, 12):
        bx(r, (.4, .07, .3), (0, y, 3.3), "rust_d")
    b(r, (1.1, 1.7, .3), (2.25, 1.32, 2.35), "blue_d", bevel=0, rot_y=43.7)
    s(r, (-2.5, 1.7, -2.1), (-3.0, .7, -2.7), .5, "steel_d")
    for a in (0, 45, 90, 135):
        col(r, "Silo", (6.8, 14, 2.8), (0, 7, 0), a)


@prop("ConveyorBridge", (14, 12, 2), 1500)
def conveyor(r):
    """Low end at -x (feed hopper on the ground), head at +x, 12 m high, spout pointing down."""
    p0, p1 = Vector((-5.7, 1.4, 0)), Vector((5.7, 10.4, 0))
    d = (p1 - p0).normalized()
    up = Vector((-d.y, d.x, 0))
    s(r, tuple(p0), tuple(p1), 1.3, "steel", 1.5)
    n = 9
    for i in range(n + 1):      # frames around the gallery
        p = p0.lerp(p1, (i + .3) / (n + .6))
        for q in (-1, 1):
            a, e = p - up * .86, p + up * .8
            s(r, (a.x, a.y, q * .68), (e.x, e.y, q * .68), .12, "rust_d" if i % 3 else "rust")
    s(r, tuple(p0 + up * .78), tuple(p1 + up * .78), 1.6, "rust", .12)
    for t0, t1, k in ((.08, .24, "steel_l"), (.42, .5, "rust_l"), (.66, .82, "steel_d")):
        s(r, tuple(p0.lerp(p1, t0) + up * .82), tuple(p0.lerp(p1, t1) + up * .82), 1.45, k, .1)
    s(r, tuple(p0 - up * .8 + d * .1), tuple(p1 - up * .8), 1.1, "steel_d", .17)
    for t in (.2, .46, .72):    # small windows, one row each side
        for q in (-1, 1):
            a, e = p0.lerp(p1, t - .032), p0.lerp(p1, t + .032)
            s(r, (a.x, a.y, q * .64), (e.x, e.y, q * .65), .09, "dark", .5)
            bev_y = p0.lerp(p1, t) - up * .265
            s(r, (bev_y.x - .42 * d.x, bev_y.y - .42 * d.y, q * .66), (bev_y.x + .42 * d.x, bev_y.y + .42 * d.y, q * .675), .11, "steel_d", .07)
    # feed house
    b(r, (2.0, 1.7, 1.86), (-5.8, .85, 0), "red", bevel=.04)
    bx(r, (2.1, .3, 1.96), (-5.8, .15, 0), "conc_d")
    b(r, (1.36, .5, 1.44), (-6.2, 1.86, 0), "steel_d", bevel=0, taper=1.22)
    heap(r, .62, .35, "gold gold_d gold_l", 3, 8, 3, (-6.15, 2.1, 0))
    # head
    b(r, (2.0, 2.0, 1.7), (5.8, 10.75, 0), "red_d", bevel=.05)
    prism(r, [(-1.0, 11.7), (1.0, 11.7), (0, 12.0)], 1.15, (5.8, 0, 0), "rust")
    c(r, .22, .6, (5.6, 10.6, .8), "blue", 8, "x")
    b(r, (.8, 1.5, .8), (6.45, 9.35, 0), "steel", bevel=0)
    tube(r, [(6.45, 9.0, 0), (6.6, 8.1, 0), (6.75, 7.3, 0)], .24, "rust", 6)
    # trestles
    for x in (-1.3, 3.4):
        p = p0.lerp(p1, (x - p0.x) / (p1.x - p0.x))
        h = p.y - .8
        for q in (-1, 1):
            for e in (-.45, .45):
                s(r, (x + e * 1.5, .06, q * .9), (x + e * .8, h + e * .5, q * .5), .16, "rust_d")
            bx(r, (1.8, .3, .4), (x, .1, q * .78), "conc_d")
        lv = [.4, h * .5, h * .93] if h < 5 else [.4, h * .33, h * .62, h * .93]
        for j, y in enumerate(lv):
            w = .9 - .4 * y / h
            for q in (-1, 1):
                s(r, (x - .62, y, q * w), (x + .62, y, q * w), .1, "rust_d")
            for e in (-1, 1):
                s(r, (x + e * .56, y, -w), (x + e * .56, y, w), .09, "rust_d")
        for y, y2 in zip(lv, lv[1:]):
            w, w2 = .9 - .4 * y / h, .9 - .4 * y2 / h
            s(r, (x - .56, y, -w), (x - .5, y2, w2), .07, "rust")
            s(r, (x + .56, y, w), (x + .5, y2, -w2), .07, "rust")
        col(r, "Leg", (1.9, 3.5, 2), (x, 1.75, 0))
    col(r, "Feed", (2.2, 2.2, 2), (-5.8, 1.1, 0))


# ================================================================ barn

@prop("RedBarn", (14, 9, 10), 3500)
def red_barn(r):
    X, Z, H = 6.4, 4.6, 3.9
    top = group(r, "Deco_Roof")
    floor(r, 12.6, 9.0, "wood_d")
    floor(r, 3.96, .18, "wood_d", (0, 4.6))
    # walls 25 cm thick
    for e in (-1, 1):
        b(r, (4.4, H, .25), (e * 4.2, H / 2, Z - .1), "red", bevel=0)
        b(r, (.25, H - .02, 9.1), (e * X, H / 2 - .01, 0), "red", bevel=0)
        col(r, "Front", (4.4, H, .35), (e * 4.2, H / 2, Z - .1))
        col(r, "Side", (.35, H, 9.2), (e * X, H / 2, 0))
        for q in (-1, 1):
            bx(r, (.34, H + .06, .34), (e * (X + .02), H / 2 + .03, q * (Z - .1)), "cream")
        bx(r, (.3, 3.75, .36), (e * 2.17, 1.875, Z - .08), "cream")
        # stone foot
        bx(r, (4.1, .4, .42), (e * 4.3, .2, Z - .09), "grey")
        bx(r, (.42, .43, 8.7), (e * (X + .01), .215, 0), "grey")
    b(r, (12.8, H - .01, .25), (0, H / 2, -Z + .1), "red", bevel=0)
    bx(r, (12.38, .4, .42), (0, .2, -Z + .09), "grey")
    col(r, "Back", (12.8, H, .35), (0, H / 2, -Z + .1))
    bx(r, (4.7, .34, .32), (0, 3.72, Z - .08), "cream")
    g = random.Random(2)
    for q, zf in ((1, Z + .02), (-1, -Z - .02)):      # battens, a few boards lost
        for i in range(12):
            x = -5.9 + i * 1.07
            if q > 0 and abs(x) < 2.5:
                continue
            if g.random() < .15:
                bx(r, (.22, 1.6, .06), (x + .4, 1.9, zf), "dark")
                continue
            bx(r, (.1, H - .46, .1), (x, .35 + (H - .46) / 2, zf), "red_d")
    for e in (-1, 1):
        for i in range(8):
            z = -3.75 + i * 1.07
            if abs(abs(z) - 2.15) < .65:
                continue
            bx(r, (.1, H - .52, .1), (e * (X + .12), .35 + (H - .52) / 2, z), "red_d")
        for z in (-2.15, 2.15):
            broken_window(r, e * (X + .125), 2.2, z, .8, .9, e, int(50 + z * 3 + e), "x", "cream")
    broken_window(r, -4, 2.3, -Z - .025, .9, .9, -1, 60, "z", "cream")
    broken_window(r, 4, 2.3, -Z - .025, .9, .9, -1, 63, "z", "cream")
    b(r, (1.7, .9, .1), (.3, 1.7, -Z - .09), "wood_l", bevel=0, rot=(0, 0, 6))
    # sliding doors, parked open
    bx(r, (12.2, .12, .25), (0, 3.8, Z + .11), "iron")
    for e in (-1, 1):
        x = e * 3.5
        bx(r, (2.3, 3.55, .1), (x, 2.03, Z + .16), "red_d")
        for q in (-1, 1):
            bx(r, (.18, 3.35, .08), (x + q * 1.02, 2.02, Z + .22), "cream")
            bx(r, (2.25, .18, .08), (x, 2.02 + q * 1.58, Z + .235), "cream")
        ln = math.degrees(math.atan2(1.9, 3.0))
        bx(r, (.16, 3.5, .07), (x, 2.02, Z + .205), "cream", rot=(0, 0, ln))
        bx(r, (.16, 3.5, .07), (x, 2.02, Z + .19), "cream", rot=(0, 0, -ln))

    # ---- gable walls and gambrel roof, everything above the walls
    prof = [(-X - .1, 3.8), (X + .1, 3.8), (4.35, 6.62), (0, 8.0), (-4.35, 6.62)]
    for q in (-1, 1):
        z0, z1 = (Z - .26, Z + .06) if q > 0 else (-Z - .06, -Z + .26)
        prismz(top, prof, z0, z1, "red")
        zf = q * (Z + .06)
        for x in (-4.6, -3.5, -2.4, 2.4, 3.5, 4.6):
            hh = 6.4 - 3.9 if abs(x) < 4.4 else 1.9
            bx(top, (.1, hh, .08), (x, 3.95 + hh / 2, zf), "red_d")
        bx(top, (12.7, .2, .12), (0, 3.95, zf), "cream")
        # hay loft door
        bx(top, (1.9, 1.9, .06), (0, 5.55, zf), "red_d")
        for e in (-1, 1):
            bx(top, (.18, 2.1, .2), (e * .98, 5.55, zf), "cream")
            bx(top, (1.8, .18, .165), (0, 5.55 + e * .955, zf), "cream")
            bx(top, (.15, 2.5, .115 + .015 * e), (0, 5.55, zf), "cream", rot=(0, 0, 45 * e))
        c(top, .42, .1, (0, 7.15, zf), "dark", 8, "z")
        hoop(top, .45, .07, (0, 7.15, zf + q * .03), "cream", 8, 4, "z")
        for e in (-1, 1):         # barge boards
            s(top, (e * 6.95, 3.86, q * 4.86), (e * 4.5, 6.72, q * 4.86), .12 + .01 * e, "cream", .26)
            s(top, (e * 4.56, 6.68, q * 4.86), (0, 8.14, q * 4.86), .17 + .01 * e, "cream", .25)
    bx(top, (.2, .22, 1.3), (0, 7.62, 4.35), "wood_d")
    s(top, (0, 7.55, 4.85), (0, 6.8, 4.85), .04, "straw")
    bx(top, (.2, .22, .12), (0, 6.75, 4.85), "iron")

    def panel(p, q, z0, z1, key, t=.12, lift=.0):
        (xa, ya), (xb, yb) = p, q
        nx, ny = yb - ya, xa - xb
        if ny < 0:
            nx, ny = -nx, -ny
        l = math.hypot(nx, ny)
        ox, oy = nx / l * lift, ny / l * lift
        return sheet_poly(top, [(xa + ox, ya + oy, z0), (xb + ox, yb + oy, z0), (xb + ox, yb + oy, z1), (xa + ox, ya + oy, z1)], t, key, (nx, ny, 0))
    for e in (-1, 1):
        lo = [(e * 7.0, 3.72), (e * 4.4, 6.72)]
        hi = [(e * 4.46, 6.66), (0, 8.06)]
        for pq, seed in ((lo, 3), (hi, 6)):
            keys = ["steel_d", "grey_d", "steel_d", "steel", "grey_d", "steel_d", "steel"]
            for i in range(7):
                z0 = -4.9 + i * 1.4 + e * .012 + seed * .006
                hole = (e, seed, i) in ((-1, 6, 2), (1, 3, 4))
                k = "rust" if g.random() < .22 else keys[(i * seed + seed) % 7]
                panel(*pq, z0, z0 + 1.42 - .05, "dark" if hole else k, .05 if hole else .12)
                if hole:
                    for t in (.25, .5, .75):
                        a = [pq[0][j] + (pq[1][j] - pq[0][j]) * t for j in (0, 1)]
                        s(top, (a[0], a[1] + .05, z0 - .05), (a[0], a[1] + .05, z0 + 1.45), .12, "wood_l")
            # rafters under the sheets close the joints
            a, d = ([pq[0][j] + (pq[1][j] - pq[0][j]) * t for j in (0, 1)] for t in (.015, .985))
            panel(a, d, -4.84 + e * .01, 4.84 + e * .01, "wood_d", .06, -.05)
    bx(top, (.4, .14, 9.8), (0, 8.17, 0), "steel_d")
    # cupola with weather cock
    b(top, (1.2, .8, 1.2), (0, 8.35, -1.4), "cream", bevel=0)
    for q in (-1, 1):
        bx(top, (.8, .4, .08), (0, 8.5, -1.4 + q * .6), "dark")
        bx(top, (.08, .4, .8), (q * .6, 8.5, -1.4), "dark")
    c(top, 1.05, .5, (0, 8.78, -1.4), "rust", 4, r2=.06, rot=(0, 45, 0))
    # ---- inside
    for e in (-1, 1):
        for z in (-2.2, 2.0):
            b(r, (.28, 3.8, .28), (e * 3.4, 1.9, z), "wood", bevel=.03)
            bx(r, (3.1, .22, .2), (e * 4.85, 3.6, z), "wood")
            s(r, (e * 3.4, 2.9, z), (e * 4.2, 3.55, z), .14, "wood_d")
            col(r, "Post", (.4, 3.8, .4), (e * 3.4, 1.9, z))
    for z in (-2.2, 2.0):         # tie beams across, with the roof
        bx(top, (7, .26, .24), (0, 3.82, z), "wood")
    # stalls on the left
    for y in (.5, .95, 1.4):
        bx(r, (.08, .2, 4.2), (-3.4, y, -.1), "wood_l")
        bx(r, (2.72, .19, .07), (-4.77, y, -2.2), "wood_l")
    col(r, "Stall", (.25, 1.6, 4.2), (-3.4, .8, -.1))
    col(r, "Stall", (2.9, 1.6, .25), (-4.85, .8, -2.2))
    b(r, (.6, .6, 1.6), (-5.84, .3, .2), "wood_d", bevel=0)
    bx(r, (.45, .1, 1.45), (-5.9, .6, .2), "straw")
    # hay on the right
    for i, (x, y, z, a) in enumerate(((5.45, .42, -3.3, 0), (5.45, .42, -1.9, 3), (4.2, .42, -3.4, 90), (5.5, 1.2, -2.7, 5), (5.4, .42, 2.9, 12))):
        b(r, (1.1, .8, 1.3), (x, y, z), "straw straw_d straw_l", bevel=.05, rot_y=a, tone=lambda f: 1 if abs(f.normal.x) > .6 else 0)
        for q in (-.3, .3):
            bev.box("p", (1.125, .825, .05), (x + math.sin(math.radians(a)) * q, y, z + math.cos(math.radians(a)) * q), m("rust_d"), r, bevel=0, rot_y=a)
    col(r, "Hay", (2.6, 1.6, 2.9), (4.95, .8, -2.75))
    col(r, "Hay", (1.4, .85, 1.5), (5.4, .42, 2.9))
    for x, z, q, sd in ((3.6, -1.2, .9, 1), (-5.0, 1.6, .9, 2), (.8, -2.6, .7, 5)):
        bev.patch("p", q, (x, .01, z), m("straw_d"), r, 8, sd, .035)
    ladder(r, -5.0, -4.2, .0, 3.8, "wood_l", "x", .5, .5)
    s(r, (2.9, .0, -4.0), (2.6, 1.7, -4.36), .05, "wood_l")
    bx(r, (.34, .3, .05), (2.93, .18, -3.95), "iron", rot=(-12, 0, 0))
    c(top, .22, .2, (0, 3.5, -.1), "iron", 8, r2=.08)
    s(top, (0, 3.5, -.1), (0, 4.0, -.1), .03, "iron")
    bx(top, (.2, .2, 4.3), (0, 3.95, -.1), "wood_d")
    c(top, .1, .1, (0, 3.38, -.1), "amber", 6)
    point(r, "Light", (0, 3.2, -.1))


# ================================================================ hangar

@prop("Hangar", (12, 6, 12), 2500)
def hangar(r):
    top = group(r, "Deco_Roof")
    R, T, N = 5.72, .14, 10
    Z0, Z1 = -5.7, 5.7
    floor(r, 11.0, 11.4, "conc_d")

    def pt(i, q):
        a = math.pi * i / N
        return (math.cos(a) * q, math.sin(a) * q)

    def shell(to, i, z0, z1, key, r0=R, r1=R + T, ends=False, cap=None):
        """Piece of the vault: outer and inner skin, no faces towards its neighbours."""
        q = [pt(i, r0), pt(i + 1, r0), pt(i + 1, r1), pt(i, r1)]
        v = [(x, y, z) for z in (z0, z1) for x, y in q]
        f = [[0, 1, 5, 4], [2, 3, 7, 6]] + ([[0, 1, 2, 3], [4, 5, 6, 7]] if ends else [])
        if cap is not None:         # the edge you see when the roof fades
            f.append([1, 2, 6, 5] if cap else [0, 3, 7, 4])
        o = mesh(to, v, f, key)
        mid = Vector(bev.U(*[sum(p[k] for p in v) / 8 for k in range(3)]))
        for p in o.data.polygons:
            if p.normal.dot(p.center - mid) < 0:
                p.flip()
        o["held"] = True        # open pieces of one vault
        return o
    g = random.Random(8)
    bays = 4
    w = (Z1 - Z0) / bays
    for i in range(N):
        low = i in (0, N - 1)
        for k in range(bays):
            key = "rust" if g.random() < .13 else ("steel" if g.random() < .5 else "steel_m")
            shell(r if low else top, i, Z0 + k * w + .065, Z0 + (k + 1) * w - .125, key, cap=(i == 0) if low else None)
    for k in range(bays + 1):       # arches, proud of the sheets on both sides
        z = Z0 + k * w - .03
        for i in range(N):
            low = i in (0, N - 1)
            shell(r if low else top, i, z - .09, z + .09, "rust_d" if k in (0, bays) else "steel_d", R - .1, R + .26, True, (i == 0) if low else None)
    # painted band over the front opening
    for i in range(2, N - 2):
        shell(top, i, Z1 + .02, Z1 + .24, "blue" if i % 2 else "cream", R - .42, R + .3, True, True if i == N - 3 else (False if i == 2 else None))
    # back wall
    H = (R + .05) * math.sin(math.pi / N)
    prismz(r, [pt(0, R + .05), pt(1, R + .05), pt(N - 1, R + .05), pt(N, R + .05)], Z0 + .1, Z0 + .28, "steel")
    prismz(top, [pt(i, R + .07) for i in range(1, N)], Z0 + .08, Z0 + .3, "steel")
    for i in range(9):
        x = -4.4 + i * 1.1
        hh = math.sqrt(R * R - x * x) - .25
        bx(r, (.14, H - .16, .12), (x, H / 2 - .08, Z0 + .07), "steel_d")
        bx(top, (.14, hh - H + .06, .3), (x, (hh + H) / 2 - .03, Z0 + .045), "steel_d")
    for x in (-1.65, 1.65):
        broken_window(top, x, 3.4, Z0 + .08, 1.3, 1.0, -1, 71 + int(x), frame="rust_d")
        broken_window(top, x, 3.4, Z0 + .3, 1.3, 1.0, 1, 74 + int(x), frame="rust_d")
    bx(r, (1.7, 1.1, .08), (3.3, .8, Z0 + .07), "rust")
    col(r, "Back", (11.4, 3, .4), (0, 1.5, Z0 + .2))
    for e in (-1, 1):
        col(r, "Side", (.7, 3, 11.6), (e * 5.55, 1.5, 0))
        # folded door leaves
        for q, x in ((0, 5.0), (1, 4.5)):
            bx(r, (.9, 2.9, .1), (e * x, 1.5, 5.32 - q * .16), "blue" if q == 0 else "blue_d", rot_y=e * 6 * (1 - 2 * q))
            bx(r, (.78, .14, .16), (e * x, 2.2 - q * .3, 5.33 - q * .16), "cream", rot_y=e * 6 * (1 - 2 * q))
        col(r, "Door", (1.4, 3, .5), (e * 4.8, 1.5, 5.25))
        for z in (-3, 0, 3):
            b(r, (.5, .35, .5), (e * 5.62, .17, z), "conc", bevel=.03)
    # work corner: bench, vice, cabinet, drums, spare propeller, tyres
    bx(r, (2.6, .1, .8), (-3.4, .95, -4.85), "wood_l")
    for x in (-4.5, -2.3):
        bx(r, (.12, .92, .7), (x, .46, -4.85), "wood")
    bx(r, (2.2, .06, .62), (-3.4, .35, -4.85), "wood")
    b(r, (.55, .32, .4), (-3.9, 1.14, -4.9), "red", bevel=0)
    b(r, (.24, .26, .3), (-2.6, 1.1, -4.7), "steel_d", bevel=0)
    c(r, .13, .3, (-3.2, 1.13, -4.9), "yellow", 6)
    col(r, "Bench", (2.7, 1.1, .9), (-3.4, .55, -4.85))
    b(r, (1.0, 1.9, .6), (-.9, .95, -5.0), "blue_d", bevel=.03)
    bx(r, (.04, 1.7, .05), (-.9, .95, -4.69), "iron")
    col(r, "Cabinet", (1.0, 1.9, .6), (-.9, .95, -5.0))
    for x, z, k in ((3.9, -4.6, "red"), (3.2, -4.9, "blue"), (3.35, -4.1, "rust")):
        c(r, .32, .95, (x, .475, z), k, 10, bevel=.03)
        for y in (.32, .64):
            c(r, .345, .05, (x, y, z), k + "_d", 10)
    col(r, "Drums", (1.4, 1, 1.5), (3.55, .5, -4.5))
    for i, y in enumerate((.14, .38, .62)):
        c(r, .42 - .02 * i, .28, (4.55, y, 1.6 + .05 * i), "tire", 10, bevel=.05)
        c(r, .2, .3 if i == 2 else .2, (4.55, y + .02, 1.6 + .05 * i), "steel_d", 8)
    col(r, "Tyres", (.9, .85, .9), (4.55, .42, 1.6))
    s(r, (-4.75, .05, -1.6), (-4.9, 2.2, -1.2), .06, "wood_l", .24)
    stain(r, 1.0, .02, .8, .9, "iron", 4)
    stain(r, -1.6, .02, 2.6, .55, "iron", 9)
    for z in (-2.85, 2.85):
        c(top, .28, .2, (0, 5.2, z), "iron", 8, r2=.1)
        s(top, (0, 5.2, z), (0, 5.75, z), .04, "iron")
        c(top, .12, .1, (0, 5.09, z), "amber", 6)
    point(r, "Light", (0, 4.6, 0))
    c(top, .3, .3, (0, 5.84, 0), "rust", 8, r2=.2)


# ================================================================ small ones

@prop("FruitStand", (4, 2.6, 2.5), 900)
def fruit_stand(r):
    for x in (-1.75, 1.75):
        bx(r, (.12, 2.42, .12), (x, 1.21, .85), "wood")
        bx(r, (.12, 2.06, .12), (x, 1.03, -.92), "wood")
        s(r, (x, .66, .8), (x, .66, -.95), .07, "wood_d")
    bx(r, (3.6, 1.5, .07), (0, .85, -.98), "wood_l")
    for y in (.45, .85, 1.25):
        bx(r, (3.64, .05, .13), (0, y, -.98), "wood_d")
    # striped awning, one stripe torn
    a, e = Vector((0, 2.05, -1.2)), Vector((0, 2.5, 1.18))
    nrm = (0, 2.38, -.45)
    for i in range(8):
        x0 = -1.96 + i * .49
        zz = e if i != 5 else a.lerp(e, .68)
        sheet_poly(r, [(x0, a.y, a.z), (x0 + .49 - .012, a.y, a.z), (x0 + .478, zz.y - (.08 if i == 5 else 0), zz.z), (x0, zz.y, zz.z)], .05,
                   "red" if i % 2 else "cream", nrm, True)
        if i != 5:
            bx(r, (.46, .24, .04), (x0 + .24, 2.4, 1.18), "red" if i % 2 else "cream")
    for z, y in ((.85, 2.38), (-.95, 2.05)):
        bx(r, (3.8, .1, .1), (0, y, z), "wood_d")
    # counter with sloping crates
    bx(r, (3.7, .08, 1.0), (0, .72, .5), "wood_l", rot=(10, 0, 0))
    bx(r, (3.6, .6, .08), (0, .33, .9), "red_d")
    for x in (-1.2, 0, 1.2):
        bx(r, (.5, .3, .05), (x, .36, .95), "cream")
    g = random.Random(5)
    for i, (x, k) in enumerate(((-1.38, "apple"), (-.46, "orange"), (.46, "green_l"), (1.38, "yellow"))):
        for q in (-1, 1):
            bx(r, (.82, .3, .05), (x, .82 - q * .06, .5 + q * .36), "wood")
            bx(r, (.05, .3, .7), (x + q * .39, .82, .5), "wood", rot=(10, 0, 0))
        bx(r, (.765, .2, .73), (x, .81, .5), k, rot=(10, 0, 0))
        for n in range(4):
            bev.blob("p", (.12, .11, .12), (x - .2 + .3 * (n % 2) + .1 * (n // 2), .97 - .05 * (n // 2), .35 + .29 * (n // 2)), m(k), r, seed=n, subdiv=1, jit=.05)
    b(r, (.5, .3, .4), (-1.45, .15, -.35), "wood", bevel=0, rot_y=12)
    bev.blob("p", (.24, .2, .24), (1.55, .19, 1.0), ms("rust orange orange"), r, seed=3, subdiv=1, jit=.06)
    c(r, .03, .12, (1.55, .42, 1.0), "green_d", 5)
    col(r, "Stand", (3.8, 1.1, 2.1), (0, .55, -.05))


@prop("ChickenCoop", (3, 2.2, 2.5), 900)
def coop(r):
    for x in (-1.2, 1.2):
        for z in (-.8, .5):
            bx(r, (.14, .62, .14), (x, .31, z), "wood_d")
    b(r, (2.6, 1.1, 1.6), (0, 1.0, -.15), "red", bevel=0)
    for i in range(6):
        for q in (-1, 1):
            if q < 0 or i not in (1, 3, 4):
                bx(r, (.06, 1.05, .06), (-1.15 + i * .46, 1.0, -.15 + q * .81), "red_d")
    bx(r, (2.7, .1, 1.7), (0, .46, -.15), "wood")
    prismz(r, [(-1.32, 1.5), (1.32, 1.5), (0, 2.1)], -.93, .63, "red_d")
    for e in (-1, 1):
        n = (e * .6, 1.32, 0)
        for i in range(4):
            z0 = -1.18 + i * .53 + e * .02
            sheet_poly(r, [(e * 1.5, 1.42, z0), (0, 2.1, z0), (0, 2.1, z0 + .51), (e * 1.5, 1.42, z0 + .51)], .07,
                       ("grey_d", "steel_d", "rust", "grey_d")[(i + (e > 0)) % 4], n)
    bx(r, (.16, .08, 2.18), (0, 2.16, -.13), "wood_d")
    # door hole, ramp, nest boxes, straw
    decal(r, [(-.83, .53, .65), (-.37, .53, .65), (-.37, 1.16, .65), (-.83, 1.16, .65)], .045, "dark", (0, 0, 1))
    bx(r, (.7, .1, .13), (-.6, 1.2, .67), "cream")
    for q in (-1, 1):
        bx(r, (.08, .66, .1), (-.6 + q * .27, .85, .665), "cream")
    s(r, (-.6, .05, 1.2), (-.6, .52, .6), .42, "wood_l", .05)
    for t in (.25, .5, .75):
        bx(r, (.44, .04, .05), (-.6, .09 + .47 * t, 1.2 - .6 * t), "wood_d")
    decal(r, [(.25, .88, .65), (1.05, .88, .65), (1.05, 1.33, .65), (.25, 1.33, .65)], .045, "dark", (0, 0, 1))
    for i in range(5):
        bx(r, (.03, .47, .09), (.33 + i * .16, 1.1, .68), "steel_l")
    b(r, (.34, .45, 1.2), (1.42, .95, -.15), "wood_l", bevel=0)
    bx(r, (.4, .05, 1.28), (1.4, 1.2, -.15), "grey_d", rot=(0, 0, -12))
    heap(r, .38, .16, "straw straw_d straw_l", 2, 8, 2, (.55, 0, .9))
    bev.blob("p", (.08, .06, .06), (.5, .17, .86), m("bone"), r, seed=1, subdiv=1, jit=.02)
    col(r, "Coop", (2.8, 1.6, 1.8), (0, .8, -.15))
