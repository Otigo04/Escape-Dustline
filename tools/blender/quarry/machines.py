"""Kestrel Quarry: the machines. Signal yellow under rust and lime dust. Front +z, except where the design says otherwise
(bucket wheel and crusher reach to -x). The camera sees -x and -z, so tops and those sides carry the detail.
"""
from quarry.kit import *  # noqa: F401,F403

import math
import random

from mathutils import Vector

TAU = 2 * math.pi
Y3 = "yellow_d yellow yellow_l"
S3 = "steel_d steel steel_l"


def held(o):
    o["held"] = True
    return o


def lerp(a, e, t):
    return tuple(p + (q - p) * t for p, q in zip(a, e))


def crawler(r, L, h, w, at, axis="x", shoes=9, key="steel_d", rollers=4):
    """Caterpillar track: rounded loop, shoes on top and at the ends, road wheels on both sides."""
    g = grp("Track", r, at, rot=(0, 0 if axis == "x" else 90, 0))
    q, k = L / 2, h / 2
    prof = [(-q + k * .7, 0), (q - k * .7, 0), (q - k * .12, k * .55), (q, k), (q - k * .3, h * .86), (q - k * .8, h), (-q + k * .8, h), (-q + k * .3, h * .86), (-q, k), (-q + k * .12, k * .55)]
    prismz(g, prof, -w / 2 + .06, w / 2 - .06, "tire rubber", lambda i: i % 2)
    for i in range(shoes):
        x = -q + k * .9 + (L - 1.8 * k) * i / (shoes - 1)
        bx(g, (.16, .1, w), (x, h + .01, 0), key)
    for sg in (-1, 1):
        for a in (.35, .95):
            bx(g, (.1, h * .22, w), (sg * (q - k * .16 * (1 if a < .5 else .55)), h * (.3 if a < .5 else .74), 0), key, rot=(0, 0, sg * (22 if a < .5 else -26)))
        for i in range(rollers):
            x = -q + k * 1.0 + (L - 2 * k) * i / (rollers - 1)
            big = i in (0, rollers - 1)
            c(g, h * (.32 if big else .22), w + .06, (x, h * (.5 if big else .32), 0), "yellow_d" if big else "steel", 8, "z") if sg > 0 else None
    return g


def truss(r, A, E, n, w, key, thin=None, keyt=None, sides=(0, 1, 2, 3)):
    """Lattice between two frames of four points each (in order around the section)."""
    A, E = [Vector(p) for p in A], [Vector(p) for p in E]
    for p, q in zip(A, E):
        s(r, tuple(p), tuple(q), w, key)
    for f in sides:
        g = (f + 1) % 4
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            p, q = (f, g) if i % 2 else (g, f)
            o = .014 * f
            s(r, tuple(A[p].lerp(E[p], t0 + o)), tuple(A[q].lerp(E[q], t1 - o)), (thin or w * .6) - .012 * f - .01 * (i % 2), keyt or key)


def stripes(r, p0, p1, h, n, t=.05, first=0):
    """Hazard band between two points on one height: a yellow bar with black plates on it. Half of t lies in the wall."""
    A, E = Vector(p0), Vector(p1)
    d, L = (E - A).normalized(), (E - A).length / n
    rot = (0, -math.degrees(math.atan2(d.z, d.x)), 0)
    bx(r, (L * n, h, t), tuple((A + E) / 2), "yellow_l", rot=rot)
    for i in range(first, n, 2):
        bx(r, (L - .03, h + .03, t + .03), tuple(A.lerp(E, (i + .5) / n)), "black", rot=rot)


def fence(r, pts, h=1.05, key="yellow_l", step=1.7, mid=True):
    """Posts and rails along 3D points, posts at every corner."""
    for k, (a, e) in enumerate(zip(pts, pts[1:])):
        n = max(1, round(math.dist(a, e) / step))
        for i in range(0 if k == 0 else 1, n + 1):
            x, y, z = lerp(a, e, i / n)
            s(r, (x, y - .03, z), (x, y + h, z), .068, key)
        for y in ((h * .52, h - .03) if mid else (h - .03,)):
            s(r, (a[0], a[1] + y + .007 * k, a[2]), (e[0], e[1] + y + .007 * k, e[2]), .046, key)


def lamp(r, at, rad=.13, key="glow_red", foot=True):
    """Beacon: dome on a socket."""
    if foot:
        c(r, rad * 1.25, .1, (at[0], at[1] + .04, at[2]), "steel_d", 8)
    return c(r, rad, rad * 2, (at[0], at[1] + .08 + rad, at[2]), key, 8, r2=rad * .6)


def dust(r, x, y, z, w, d, seed=1, key="stone"):
    """Lime dust on something flat."""
    g = random.Random(seed)
    pts = []
    for i in range(7):
        a = TAU * i / 7
        q = g.uniform(.65, 1.0)
        pts.append((x + math.cos(a) * w / 2 * q, y, z + math.sin(a) * d / 2 * q))
    return decal(r, pts, .014, key, (0, 1, 0))


def window(r, pts, normal, key="glass_d", t=.03):
    return sheet_poly(r, pts, t, key, normal)


# ================================================================ bucket wheel excavator

@prop("Quarry_BucketWheel", (26, 12, 9), 5000, centre=False, spins=(("Anim_Wheel", "z"),))
def bucket_wheel(r):
    """Boom and wheel reach to -x, one can walk below the boom. The wheel turns around z."""
    # --- undercarriage: two pairs of tracks, frame, slewing ring
    for q in (-1, 1):
        crawler(r, 8.4, 1.55, 1.8, (3.2, 0, q * 3.5), "x", 13, rollers=6)
        b(r, (5.6, .5, .5), (3.2, 1.75, q * 3.5), Y3, bevel=.05)
        for x in (1.4, 5.0):
            b(r, (.8, .7, 3.1), (x, 1.81, q * 1.85), "steel_d steel_d steel", bevel=.05)
    c(r, 2.55, .75, (3.2, 2.35, 0), "steel_d", 14)
    c(r, 2.75, .3, (3.2, 2.82, 0), "steel_l", 14)
    for i in range(14):                             # bolts of the ring
        a = TAU * i / 14 + .1
        bx(r, (.2, .16, .2), (3.2 + math.cos(a) * 2.55, 3.0, math.sin(a) * 2.55), "steel_d", rot_y=-math.degrees(a))
    # --- upper deck
    b(r, (9.2, .45, 5.0), (4.0, 3.28, 0), "steel_d yellow yellow_l", bevel=.06)
    stripes(r, (-.55, 3.3, -2.51), (8.55, 3.3, -2.51), .28, 14)
    stripes(r, (-.61, 3.3, 2.4), (-.61, 3.3, -2.4), .28, 8, first=1)
    # machine house
    b(r, (4.6, 2.5, 3.5), (5.9, 4.72, .35), Y3, bevel=.09)
    b(r, (4.9, .2, 3.8), (5.9, 6.06, .35), "steel_d rust rust_l", bevel=.04)
    dust(r, 5.4, 6.16, .2, 2.6, 2.2, 3, "stone_d")
    for i in range(4):                              # louvres to the camera
        bx(r, (.72, 1.3, .08), (4.35 + i * .98, 4.75, -1.42), "steel_d")
        for k in range(4):
            bx(r, (.66, .06, .1), (4.35 + i * .98, 4.32 + k * .29, -1.46), "yellow_d")
    bx(r, (.08, 1.7, .95), (3.58, 4.4, 1.1), "steel_d")
    for x, z in ((7.2, -.6), (7.2, .9)):
        c(r, .24, 1.2, (x, 6.7, z), "rust", 8)
        c(r, .3, .14, (x, 7.32, z), "rust_d", 8)
    c(r, .75, .3, (4.6, 6.28, .4), "steel", 10)
    c(r, .5, .12, (4.6, 6.46, .4), "steel_d", 6)
    # walkway with rail round the deck
    fence(r, [(-.45, 3.5, -.9), (-.45, 3.5, -2.3), (8.4, 3.5, -2.3), (8.4, 3.5, 2.3)])
    # stairs down to the ground on the camera side
    for q in (-.42, .42):
        s(r, (8.75, 3.35, -1.9 + q), (11.6, .05, -1.9 + q), .12, "yellow_d", .2)
        fence(r, [(8.75, 3.35, -1.9 + q), (11.55, .1, -1.9 + q)], step=2.2, mid=False)
    for i in range(9):
        x, y, z = lerp((8.75, 3.35, -1.9), (11.6, .05, -1.9), (i + .5) / 9)
        bx(r, (.3, .05, .82), (x, y + .06, z), "steel")
    # nailed up at the foot: nobody gets onto the machine
    for q in (-.6, .6):
        bx(r, (.1, 1.6, .1), (11.56, .8, -1.9 + q), "wood_d")
    for y, a in ((.5, 7), (.95, -8), (1.35, 4)):
        b(r, (.05, .17, 1.4), (11.625, y, -1.9), "wood_l", bevel=0, rot=(a, 0, 0))
    # --- mast: two legs that meet high above, and its stays
    for q in (-1, 1):
        s(r, (2.6, 3.4, q * 2.0), (2.9, 11.3, q * .55), .34, "yellow")
        s(r, (4.9, 5.9, q * 1.55), (2.95, 10.9, q * .6), .2, "yellow_d")
    for y, k in ((5.6, 1.6), (7.7, 1.22), (9.7, .85)):
        s(r, (2.68 + (y - 5.6) * .035, y, -k), (2.68 + (y - 5.6) * .035, y, k), .16, "yellow_d")
    s(r, (2.68, 5.6, -1.6), (2.76, 7.7, 1.22), .11, "yellow_d")
    s(r, (2.76, 7.7, -1.22), (2.83, 9.7, .85), .11, "yellow_d")
    b(r, (.95, .5, 1.7), (2.9, 11.3, 0), Y3, bevel=.05)
    for z in (-.4, .4):
        c(r, .34, .16, (2.69, 11.42, z * .64), "steel_d", 10, "z")
    li = group(r, "Light_Beacon")
    lamp(li, (3.1, 11.44, 0), .15, "glow_amber", False)
    # --- boom: lattice box down to the wheel, it carries the belt
    root = [(1.9, 4.0, .1), (1.9, 5.7, .1), (1.9, 5.7, 1.9), (1.9, 4.0, 1.9)]
    tip = [(-9.3, 3.35, .4), (-9.3, 4.35, .4), (-9.3, 4.35, 1.6), (-9.3, 3.35, 1.6)]
    truss(r, root, tip, 8, .2, "yellow", .1, "yellow_d", (0, 2, 3))
    for i in range(0, 9, 2):
        t = i / 8
        A = [lerp(p, q, t) for p, q in zip(root, tip)]
        s(r, (A[1][0], A[1][1] - .11, A[1][2]), (A[2][0], A[2][1] - .11, A[2][2]), .12, "yellow_d")
    p0, p1 = (2.6, 5.62, 1.0), (-9.6, 4.28, 1.0)      # belt on top
    s(r, p0, p1, 1.22, "rubber", .1)
    for q in (-.62, .62):
        s(r, (p0[0], p0[1] + .1, 1.0 + q), (p1[0], p1[1] + .1, 1.0 + q), .1, "yellow", .24)
    g = random.Random(4)
    for i in range(13):                             # what it dug this morning
        x, y, z = lerp(p0, p1, (i + .6) / 13.6)
        w = g.uniform(.28, .52)
        b(r, (w * 1.3, w * .8, w), (x, y + .08 + w * .22, z + g.uniform(-.22, .22)), g.choice(("stone_d stone stone_l", "stone stone_l chalk")), bevel=0, rot_y=g.uniform(0, 90), taper=.7)
    # walkway beside the boom, on the camera side
    s(r, (1.0, 4.05, -.28), (-6.9, 3.58, -.05), .62, "steel", .06)
    fence(r, [(.9, 4.06, -.52), (-6.85, 3.6, -.29)], 1.0, step=1.3)
    # cab hangs beside the boom
    b(r, (1.9, 1.75, 1.45), (-1.9, 5.2, -.95), Y3, bevel=.07)
    b(r, (2.1, .16, 1.65), (-1.9, 6.12, -.95), "steel_d rust_d rust", bevel=.03)
    window(r, [(-2.85, 5.0, -1.55), (-2.85, 5.0, -.35), (-2.85, 5.85, -.35), (-2.85, 5.85, -1.55)], (-1, 0, 0))
    window(r, [(-2.7, 5.0, -1.675), (-1.55, 5.0, -1.675), (-1.55, 5.85, -1.675), (-2.7, 5.85, -1.675)], (0, 0, -1))
    window(r, [(-1.4, 5.0, -1.675), (-1.1, 5.0, -1.675), (-1.1, 5.85, -1.675), (-1.4, 5.85, -1.675)], (0, 0, -1))
    decal(r, [(-2.86 - .02, 5.1, -1.3), (-2.88, 5.1, -1.12), (-2.88, 5.75, -.8), (-2.88, 5.75, -.98)], .02, "glass", (-1, 0, 0))
    for x in (-2.6, -1.2):
        s(r, (x, 4.3, -.75), (x, 4.42, .35), .16, "steel_d")
        s(r, (x, 6.05, -.6), (x, 5.05, .3), .1, "steel_d")
    # --- the wheel
    cx, cy, cz, R = -10.2, 3.25, -.55, 2.25
    s(r, (-9.0, 3.85, .5), (cx, cy, .5), .42, "yellow_d", .6)
    s(r, (-9.0, 3.85, 1.5), (cx, cy, 1.5), .42, "yellow_d", .6)
    axle(c(r, .3, 2.75, (cx, cy, .45), "steel_l", 8, "z"))
    c(r, .62, .7, (cx, cy, 1.0), "steel_d", 10, "z")                  # gearbox
    b(r, (1.3, .7, .8), (-9.25, 4.35 + .2, -.0 + 1.0), "powder_d powder red_l", bevel=.05)
    # chute from the wheel to the belt
    prismz(r, [(-9.55, 4.7), (-8.6, 4.55), (-8.75, 5.35), (-9.9, 5.6)], .3, 1.7, "steel_d")
    p = grp("Anim_Wheel", r, (cx, cy, cz))
    c(p, .55, .9, (0, 0, 0), "yellow_d", 10, "z")
    c(p, .34, 1.1, (0, 0, 0), "steel_l", 8, "z")
    for z in (-.42, .42):
        hoop(p, R, .13, (0, 0, z), "yellow", 18, 4, "z")
    hoop(p, R * .62, .08, (0, 0, -.3), "yellow_d", 9, 4, "z")
    n = 9
    for i in range(n):
        a = TAU * i / n
        d, u = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        for z in (-.4, .4):
            s(p, tuple(d * .5 + Vector((0, 0, z * .8))), tuple(d * (R - .05) + Vector((0, 0, z))), .13, "yellow", .13)
        s(p, tuple(d * R + Vector((0, 0, -.4))), tuple(d * R + Vector((0, 0, .4))), .12, "yellow_d")
        # bucket: open towards +u, so it bites when the wheel turns that way
        P = lambda e, f, z: tuple(d * e + u * f + Vector((0, 0, z)))
        i0, o0, w = R - .02, 2.78, .52
        V = [P(i0, .3, -w), P(i0, .3, w), P(o0, .42, w), P(o0, .42, -w), P(i0, -.28, -w * .8), P(i0, -.28, w * .8), P(o0 - .14, -.24, w * .8), P(o0 - .14, -.24, -w * .8)]
        mesh(p, V, [[4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [0, 1, 2, 3]], "rust steel_d rust_d", [0, 2, 0, 0, 0, 1])
        for z in (-.36, 0, .36):
            mesh(p, [P(o0 - .1, .3, z - .09), P(o0 - .1, .3, z + .09), P(o0 + .04, .3, z), P(o0 + .02, .72, z)], [[0, 1, 2], [0, 3, 1], [1, 3, 2], [2, 3, 0]], "steel_l")
    # --- counterweight arm
    for q in (-1, 1):
        s(r, (6.4, 5.9, q * 1.25 + .35), (11.4, 7.3, q * .95 + .1), .26, "yellow")
        s(r, (8.1, 3.6, q * 1.5), (10.8, 7.0, q * .95 + .1), .18, "yellow_d")
    s(r, (9.0, 6.6, -1.0), (9.0, 6.6, 1.3), .15, "yellow_d")
    b(r, (2.3, 1.9, 3.0), (11.75, 7.55, .1), "concrete_d concrete concrete", bevel=.1)
    b(r, (2.42, .22, 3.12), (11.75, 7.15, .1), "rust_d", bevel=0)
    stripes(r, (10.75, 7.9, -1.41), (12.75, 7.9, -1.41), .3, 6)
    # --- cables
    for z in (-.4, .4):
        s(r, (2.6, 11.4, z), (-8.7, 4.55, .5 + z * .2 + (z > 0) * 1.0), .07, "black")
        s(r, (3.05, 11.4, z), (11.2, 8.4, z * 2), .07, "black")
        s(r, (2.6, 11.2, z), (-3.8, 5.2, .5 + z * .2 + (z > 0) * 1.0), .06, "black")
    # --- discharge belt at the back
    s(r, (6.2, 3.7, 2.5), (12.2, 5.1, 3.4), .96, "rubber", .1)
    for q in (-.5, .5):
        s(r, (6.2, 3.74, 2.5 + q), (12.2, 5.14, 3.4 + q), .1, "yellow", .3)
    s(r, (8.2, 3.4, 2.2), (9.4, 4.45, 2.98), .16, "yellow_d")
    held(heap(r, 1.0, .42, "stone stone_d stone_l", 2, 8, 2, (-8.6, 0, 1.6), 1.3, 1.0))      # what fell off the belt
    for q in (-1, 1):
        col(r, "Track_" + "RL"[q < 0], (8.4, 2, 1.8), (3.2, 1, q * 3.5))
    col(r, "Ring", (5, 3.2, 5.2), (3.2, 1.6, 0))
    col(r, "House", (9.2, 3.2, 5), (4, 4.6, 0))
    col(r, "Wheel", (5.4, 5.6, 2.8), (-10.2, 3.0, 0))
    col(r, "Stairs", (2.8, 1.6, 1.0), (10.4, .8, -1.9))


# ================================================================ haul truck

def mine_wheel(p, rad, w, side, rim="yellow_d", tire="tire", n=14, lugs=7):
    """Giant tyre, axle along x, dish to `side`."""
    c(p, rad, w, (0, 0, 0), tire, n, "x", bevel=.1)
    c(p, rad * .58, .1, (side * (w / 2 + .012), 0, 0), "rubber", n, "x")
    c(p, rad * .5, .17, (side * (w / 2 + .03), 0, 0), rim, 10, "x")
    axle(c(p, rad * .24, .24, (side * (w / 2 + .075), 0, 0), "steel", 8, "x"))
    for i in range(6):
        a = TAU * i / 6
        axle(bx(p, (.08, .11, .11), (side * (w / 2 + .11), math.cos(a) * rad * .37, math.sin(a) * rad * .37), "steel_l"))
    for i in range(lugs * 2):
        a = TAU * (i + .5) / (lugs * 2)
        q = 1 if i % 2 else -1
        bx(p, (w * .46, .1, .2), (q * w * .25, math.cos(a) * rad, math.sin(a) * rad), tire, rot=(math.degrees(a), 0, 0))


def haul_truck(r, wreck=False):
    g = random.Random(5)
    Y_ = "rust_d rust yellow_d" if wreck else Y3
    main, dark, lite = Y_.split()[1], Y_.split()[0], Y_.split()[2]
    R, zf, zr = 1.2, 2.55, -2.0
    # frame, axles
    for q in (-1, 1):
        s(r, (q * .62, 1.55, -3.6), (q * .62, 1.5, 3.9), .3, "steel_d", .5)
    for z in (zf, zr):
        axle(c(r, .3, 3.0, (0, R, z), "steel_d", 8, "x"))
    c(r, .55, 1.0, (0, R, zr), "steel_d", 8, "x")
    # engine block with the big grille
    b(r, (2.1, 1.75, 1.75), (0, 2.25, 3.2), Y_, bevel=.07)
    b(r, (1.75, 1.3, .1), (0, 2.25, 4.1), "steel_d", bevel=0)
    for i in range(5):
        bx(r, (1.62, .07, .08), (0, 1.8 + i * .225, 4.17), "steel" if not wreck else "rust_l")
    b(r, (4.3, .42, .55), (0, 1.22, 4.12), "steel_d" if wreck else "steel_d steel steel", bevel=.05)        # bumper
    if not wreck:
        stripes(r, (-2.05, 1.24, 4.4), (2.05, 1.24, 4.4), .26, 10)
    # deck above the front wheels
    b(r, (4.7, .16, 2.35), (0, 3.18, 3.05), f"{dark} {main} {main}", bevel=.03)
    for q in (-1, 1):
        prism(r, [(1.0, 2.55), (1.35, 3.12), (3.7, 3.12), (4.15, 2.5), (4.0, 2.5), (3.62, 2.95), (1.42, 2.95), (1.12, 2.5)], .5, (q * 1.75, 0, 0), dark)      # mudguard
        s(r, (q * 1.15, 1.5, 3.9), (q * 1.15, 3.1, 3.95), .1, "steel_d")
    # stairs across the front
    for q in (0, .5):
        s(r, (-2.1, 1.35, 4.22 + q * .3), (-1.15, 3.15, 4.22 + q * .3), .07, lite)
    for i in range(6):
        x, y, _ = lerp((-2.1, 1.35, 0), (-1.15, 3.15, 0), (i + .4) / 6)
        bx(r, (.24, .045, .3), (x, y, 4.3), "steel")
    # cab, on the driver's left = the camera side when it drives north
    z0, z1, y0, y1 = 2.05, 3.65, 3.24, 4.55
    b(r, (1.55, 1.42, 1.6), (-1.25, 3.94, 2.85), Y_, bevel=.06)
    b(r, (1.75, .14, 1.85), (-1.25, 4.68, 2.88), f"{dark} {main} {lite}", bevel=.03)
    gl = "black" if wreck else "glass_d"
    window(r, [(-1.9, 3.72, 3.65), (-.6, 3.72, 3.65), (-.6, 4.45, 3.65), (-1.9, 4.45, 3.65)], (0, 0, 1), gl)
    window(r, [(-2.025, 3.72, 2.95), (-2.025, 3.72, 3.52), (-2.025, 4.45, 3.52), (-2.025, 4.45, 2.95)], (-1, 0, 0), gl)
    window(r, [(-2.025, 3.4, 2.2), (-2.025, 3.4, 2.8), (-2.025, 4.45, 2.8), (-2.025, 4.45, 2.2)], (-1, 0, 0), gl)
    window(r, [(-.475, 3.72, 2.2), (-.475, 3.72, 3.5), (-.475, 4.45, 3.5), (-.475, 4.45, 2.2)], (1, 0, 0), gl)
    if not wreck:
        decal(r, [(-1.7, 3.85, 3.68), (-1.5, 3.85, 3.68), (-1.15, 4.36, 3.68), (-1.35, 4.36, 3.68)], .02, "glass", (0, 0, 1))
        s(r, (-2.0, 4.0, 3.6), (-2.3, 4.0, 3.85), .05, "steel_d")
        bx(r, (.3, .5, .07), (-2.3, 4.0, 3.88), "steel_d")
        li = group(r, "Light_Front")
        for x in (-1.75, -1.4, 1.4, 1.75):
            c(li, .13, .09, (x, 1.62, 4.33), "glow_white", 8, "z")
        for x in (-1.575, 1.575):
            b(r, (.78, .41, .2), (x, 1.6, 4.21), "steel_d", bevel=0)
        lw = group(r, "Light_Warn")
        lamp(lw, (-2.2, 3.14, 4.02), .13, "glow_amber", False)
    # deck gear: air filters, rail
    for x in (.35, .95):
        c(r, .26, .75, (x, 3.6, 3.3), "steel_d" if wreck else "steel", 10)
        c(r, .285, .12, (x, 4.02, 3.3), "steel_d", 10)
    b(r, (.95, .6, .7), (1.6, 3.54, 2.4), f"{dark} {main} {main}", bevel=.04)
    fence(r, [(-.3, 3.25, 4.12), (2.25, 3.25, 4.12), (2.25, 3.25, 1.95)], .92, lite, 1.2)
    # tank and hoist cylinders
    c(r, .48, 1.5, (-1.35, 1.75, .25), f"{dark} {main} {main}", 10, "z")
    for z in (-.25, .7):
        c(r, .5, .08, (-1.35, 1.75, z), "steel_d", 10, "z")
    s(r, (-1.2, 1.95, .25), (-.6, 1.8, .25), .2, "steel_d")
    b(r, (.7, .6, 1.1), (1.25, 1.75, .25), "steel_d steel steel", bevel=.03)
    for q in (-1, 1):
        s(r, (q * .85, 1.5, .55), (q * .85, 2.35, -.35), .2, "steel_l")
    # --- wheels
    for q in (-1, 1):
        for front in (True, False):
            z, w, x = (zf, .85, 1.98) if front else (zr, 1.35, 1.78)
            if wreck:
                if front and q < 0:
                    c(r, .42, .3, (q * 1.75, R, z), "rust_d", 8, "x")
                    continue
                pw = grp("W", r, (q * x, R, z))
            else:
                pw = grp("Anim_Wheel_" + ("F" if front else "B") + "RL"[q < 0], r, (q * x, R, z))
            mine_wheel(pw, R - .05, w, q, "rust" if wreck else "yellow", "rubber" if wreck else "tire")
    # --- bed: hinge at the back, floor rises to the rear, canopy over the cab
    hz, hy = -3.0, 2.05
    B = grp("Bed", r, (0, hy, hz)) if wreck else grp("Anim_Bed", r, (0, hy, hz))
    o = lambda x, y, z: (x, y - hy, z - hz)
    fl = [(-4.35, 2.75), (-3.1, 2.42), (1.0, 2.3), (1.62, 3.0), (1.72, 4.78), (4.0, 4.95), (4.0, 5.08), (1.55, 4.95), (1.45, 3.1), (.9, 2.47), (-3.1, 2.6), (-4.35, 2.92)]
    prism(B, [(z - hz, y - hy) for z, y in fl], 2.12, (0, 0, 0), f"{dark} {main} steel_l" if not wreck else "rust_d rust rust_l", tone=lambda f: 0 if f.normal.y < -.3 else (1 if abs(f.normal.x) > .5 or f.normal.z > .3 else 2))
    side = [(-4.35, 2.78), (-3.1, 2.46), (1.0, 2.34), (1.6, 3.0), (1.68, 4.86), (-3.7, 4.62), (-4.2, 3.9)]
    for q in (-1, 1):
        out = [o(q * 2.12, y, z) for z, y in side]
        lean = [o(q * (2.12 + .3 * max(0, (y - 2.6) / 2.2)), y, z) for z, y in side]
        inn = [o(q * (1.98 + .3 * max(0, (y - 2.6) / 2.2)), y, z) for z, y in side]
        n = len(side)
        mesh(B, lean + inn, [list(range(n)), list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], f"{main} {dark} {lite}",
             [0, 1] + [2 if i in (4, 5) else 1 for i in range(n)])
        for z in (-3.55, -2.55, -1.55, -.55, .45, 1.3):                 # ribs
            yb, yt = (2.72 if z < -3.2 else 2.5 if z < 1 else 2.8), 4.72 + (z + 3.7) * .035 - (.2 if z < -3.5 else 0)
            k = lambda y: 2.12 + .3 * max(0, (y - 2.6) / 2.2) + .055
            s(B, o(q * k(yb), yb, z), o(q * k(yt), yt, z), .13, dark, .17)
        s(B, o(q * 2.44, 4.62, -3.75), o(q * 2.46, 4.82, 1.66), .15, lite, .17)
    c(B, .2, 1.7, (0, 0, 0), "steel_d", 8, "x")
    for q in (-1, 1):
        b(B, (.28, .62, .5), o(q * .7, 2.24, -3.0), "steel_d", bevel=0)
    for x in (-1.2, 0, 1.2):                         # ribs under the canopy, dust on it
        s(B, o(x, 4.84, 1.7), o(x, 4.96, 3.95), .12, dark)
    if not wreck:
        stripes(B, o(-2.05, 5.015, 4.01), o(2.05, 5.015, 4.01), .1, 10)
        L = grp("Anim_Load", B, o(0, 2.6, -1.0))
        held(heap(L, 1.0, 2.3, "stone_d stone stone_l", 9, 12, 4, (0, -.1, -.25), 2.05, 2.75, rough=.1, peak=2.3))
        for x, y, z, w in ((-.9, 1.55, -.5, .8), (.7, 1.6, .5, .75), (.2, 2.0, -.6, .6), (-1.1, 1.3, .9, .6), (.9, 1.35, -1.1, .55)):
            held(b(L, (w * 1.2, w * .8, w), (x, y, z), "stone_d stone stone_l", bevel=.05, rot_y=g.uniform(0, 90), taper=.75))
        for x, z, w, d, sd in ((-.7, 2.7, 1.9, 1.5, 2), (1.0, 3.2, 1.3, 1.0, 5)):
            q = dust(B, 0, 0, 0, w, d, sd)
            q.rotation_euler = bev.conv((-2.6, 0, 0))
            q.location = bev.U(*o(x, 5.016 + (z - 2.7) * .053, z))
    else:
        held(heap(B, 1.0, .5, "stone_s stone_d earth", 6, 10, 3, o(.2, 2.44, -1.6), 1.7, 1.9))
        for x, z, w, d, sd, k in ((-.8, 2.6, 1.9, 1.5, 2, "rust_d"), (.9, 3.1, 1.6, 1.3, 5, "stone_d"), (1.2, 2.1, .9, .7, 7, "rust_d")):
            q = dust(B, 0, 0, 0, w, d, sd, k)
            q.rotation_euler = bev.conv((-2.6, 0, 0))
            q.location = bev.U(*o(x, 5.016 + (z - 2.7) * .053, z))


@prop("Quarry_HaulTruck", (5.2, 5.1, 9), 3900, spins=(("Anim_Wheel_", "x"),))
def truck(r):
    """Taller than a house door is wide. Loaded: Anim_Load lies in Anim_Bed and can be taken out."""
    haul_truck(r)
    col(r, "Body", (4.4, 4.6, 8.6), (0, 2.6, 0))
    col(r, "Wheels", (4.9, 2.4, 7), (0, 1.2, .2))


@prop("Quarry_HaulTruck_Wreck", (5.4, 5.0, 9.2), 3200, centre=False)
def truck_wreck(r):
    """Stands on the bottom of the lake since 1987: rusted, one front wheel gone, silt up to the axles."""
    t = grp("Tilt", r, (0, -.42, 0), rot=(5, 0, 5))
    haul_truck(t, True)
    for x, z, a, h, sd in ((-1.4, 2.6, 1.3, .7, 1), (1.3, -2.2, 1.4, .55, 2), (-1.3, -2.0, 1.4, .5, 3), (1.4, 2.4, 1.2, .45, 4)):
        held(heap(r, a, h, "stone_s stone_d earth", sd, 8, 3, (x, 0, z), .95, 1.25))
    col(r, "Body", (4.8, 4.6, 8.8), (0, 2.3, 0))


# ================================================================ crusher

@prop("Quarry_Crusher", (9, 8, 8), 4200, centre=False, spins=(("Anim_Flywheel", "z"),))
def crusher(r):
    """The belt ends in its mouth: 3.4 m wide, on the ground, open to -x and to the sky, so the camera looks down on the teeth.
    The jaws close towards each other along z."""
    X0, X1 = -1.4, 3.1                              # the housing
    mid, wid = (X0 + X1) / 2, X1 - X0
    # --- cheeks beside the mouth
    for q in (-1, 1):
        prism(r, [(q * 2.95, 0), (q * 3.75, 0), (q * 3.75, 2.75), (q * 3.45, 3.3), (q * 2.95, 3.3)], 1.55, (-2.85, 0, 0), Y3, bevel=.05)
        for x in (-4.05, -2.85, -1.75):
            b(r, (.26, 2.8, .22), (x, 1.4, q * 3.82), "yellow_d", bevel=0)
        b(r, (3.2, .34, 1.15), (-2.85, .17, q * 3.38), "concrete_d concrete concrete", bevel=.04)
        stripes(r, (-4.39, 2.6, q * 2.98), (-4.39, 2.6, q * 3.7), .42, 3)
        b(r, (wid, 5.0, 1.25), (mid, 2.5, q * 3.05), Y3, bevel=.09)
        for x in (.2, 1.5, 2.7):
            b(r, (.26, 4.6, .2), (x, 2.3, q * 3.7), "yellow_d", bevel=0)
    # --- housing with the dark throat
    b(r, (wid - .5, 3.4, 5.1), (mid + .1, 1.7, 0), "black", bevel=0)
    b(r, (wid + .14, 1.75, 6.3), (mid, 4.22, 0), "yellow_d yellow yellow_l", bevel=.08)
    stripes(r, (X0 - .07, 3.62, 2.5), (X0 - .07, 3.62, -2.5), .42, 10)
    b(r, (.18, .85, 2.6), (X0 - .07, 4.45, 0), "powder_d powder powder", bevel=.03)
    sign_x = X0 - .165
    decal(r, [(sign_x, 4.18, .55), (sign_x, 4.18, -.55), (sign_x, 4.78, 0)], .02, "white", (-1, 0, 0))
    decal(r, [(sign_x - .012, 4.38, .07), (sign_x - .012, 4.38, -.07), (sign_x - .012, 4.64, -.05), (sign_x - .012, 4.64, .05)], .02, "black", (-1, 0, 0))
    for i in range(6):                              # rubber curtain
        bx(r, (.07, .8 - .12 * (i % 2), .52), (X0 + .16 + .035 * (i % 2), 3.1 + .06 * (i % 2), -1.5 + i * .6), "rubber")
    bx(r, (3.2, .05, 4.6), (-2.8, .025, 0), "steel_d")                          # plate below the jaws
    # --- jaws
    for q, nm in ((-1, "L"), (1, "R")):
        p = grp("Anim_Jaw_" + nm, r, (-2.85, .08, q * 2.3))
        held(b(p, (2.6, 3.0, .6), (0, 1.52, q * .05), "rust_d rust steel_d", bevel=.05))
        for i in range(5):
            x = -1.02 + i * .51
            held(mesh(p, [(x - .22, .06, -q * .24), (x + .22, .06, -q * .24), (x, .06, -q * .62), (x - .22, 3.1, -q * .24), (x + .22, 3.1, -q * .24), (x, 2.8, -q * .62)],
                      [[0, 1, 2], [3, 4, 5], [0, 2, 5, 3], [1, 4, 5, 2], [0, 3, 4, 1]], "steel_l steel white", [0, 2, 0, 1, 0]))
        for x in (-3.7, -2.0):                      # rams that push the jaw
            c(r, .17, .7, (x, 2.2, q * 2.75), "steel_l", 8, "z")
    # --- hopper on top, full of stone
    mesh(r, [(-1.1, 4.9, -1.3), (1.3, 4.9, -1.3), (1.3, 4.9, 1.3), (-1.1, 4.9, 1.3), (-1.9, 6.9, -2.2), (1.9, 6.9, -2.2), (1.9, 6.9, 2.2), (-1.9, 6.9, 2.2)],
         [[0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [0, 1, 2, 3], [4, 5, 6, 7]], "yellow yellow_d stone_s", [0, 1, 1, 0, 1, 2])
    for a, e in (((-1.95, -2.25), (1.95, -2.25)), ((-1.95, 2.25), (1.95, 2.25))):
        s(r, (a[0], 6.93, a[1]), (e[0], 6.93, e[1]), .2, "yellow_l", .26)
    for x in (-1.95, 1.95):
        s(r, (x, 6.92, -2.14), (x, 6.92, 2.14), .18, "yellow_l", .24)
    for z in (-1.0, 0, 1.0):
        s(r, (-1.17, 5.0, z), (-1.94, 6.85, z * 1.6), .13, "yellow_d")
    for x in (-.6, .2, 1.0):
        s(r, (x, 5.0, -1.37), (x * 1.5, 6.85, -2.24), .13, "yellow_d")
    held(heap(r, 1.0, .9, "stone_d stone stone_l", 9, 10, 3, (0, 6.86, 0), 1.75, 2.0, rough=.08, peak=1.6))
    for x, y, z, w in ((-.8, 7.3, -.7, .7), (.6, 7.25, .8, .75), (.5, 7.45, -.5, .5), (-.7, 7.3, .9, .55)):
        b(r, (w * 1.2, w * .8, w), (x, y, z), "stone_d stone stone_l", bevel=.04, rot_y=x * 70, taper=.75)
    # --- flywheel and motor on the camera side
    p = grp("Anim_Flywheel", r, (1.1, 5.55, -4.0))
    hoop(p, 1.35, .18, (0, 0, 0), "powder", 16, 4, "z")
    axle(c(p, .26, 1.5, (0, 0, .45), "steel_l", 8, "z"))
    c(p, .4, .3, (0, 0, 0), "steel_d", 8, "z")
    for i in range(5):
        a = TAU * i / 5
        s(p, (math.cos(a) * .3, math.sin(a) * .3, 0), (math.cos(a) * 1.3, math.sin(a) * 1.3, 0), .13, "powder_d", .18)
    b(r, (1.0, 1.0, .75), (1.1, 5.5, -2.75), "steel_d steel steel_l", bevel=.05)
    b(r, (.9, 1.3, 2.6), (2.6, 5.7, .9), Y3, bevel=.06)                         # engine
    b(r, (1.0, .14, 2.75), (2.6, 6.4, .9), "rust_d rust rust_l", bevel=0)
    for z in (.3, 1.4):
        c(r, .17, 1.1, (2.7, 7.0, z), "rust_d", 8)
        c(r, .23, .12, (2.7, 7.52, z), "steel_d", 8)
    fence(r, [(-1.35, 5.07, -2.4), (-1.35, 5.07, -3.0), (-.45, 5.07, -3.0)], step=1.0)
    fence(r, [(-1.35, 5.07, 2.4), (-1.35, 5.07, 3.0), (2.9, 5.07, 3.0)], step=1.5)
    # lamps on the cheeks
    lw = group(r, "Light_Warn")
    for z in (-3.2, 3.2):
        c(r, .27, .5, (-4.0, 3.45, z), "steel_d", 8)
        lamp(lw, (-4.0, 3.58, z), .2, "glow_amber", False)
    # --- gravel leaves at the back over a short rising belt
    s(r, (2.8, 1.5, 0), (4.3, 3.1, 0), 1.3, "rubber", .12)
    for q in (-.7, .7):
        s(r, (2.8, 1.55, q), (4.3, 3.15, q), .14, "yellow", .34)
        s(r, (3.95, .0, q), (3.95, 2.7, q), .16, "yellow_d")
    c(r, .19, 1.5, (4.3, 3.1, 0), "steel_d", 8, "z")
    ladder(r, -.75, -3.72, 0, 5.9, "yellow_l", "x", .55, .42)
    for x, z, w in ((-4.1, -2.6, .3), (-1.0, -3.8, .45), (3.3, -3.2, .55), (-3.3, -4.0 + .15, .28)):
        b(r, (w * 1.2, w * .8, w), (x, w * .36, z), "stone_d stone stone_l", bevel=0, rot_y=w * 90, taper=.7)
    for q, nm in ((-1, "L"), (1, "R")):
        col(r, "Cheek_" + nm, (3.1, 3.6, 1.2), (-2.85, 1.8, q * 3.2))
        col(r, "Side_" + nm, (wid, 5, 1.3), (mid, 2.5, q * 3.05))
    col(r, "Back", (wid - .3, 5, 5), (mid + .15, 2.5, 0))
    col(r, "Out", (1.4, 3.2, 1.7), (3.8, 1.6, 0))


# ================================================================ belt

@prop("Quarry_Belt_8", (3, .39, 8), 330)
def belt(r):
    """Runs to +z, can be walked on, surface at 0.35. The moving cross bars come from StoneCrusher."""
    s_ = 1.38
    for q in (-1, 1):
        b(r, (.24, .385, 8), (q * s_, .1925, 0), "yellow_d yellow yellow_l", bevel=0)
        for i in range(8):
            bx(r, (.1, .2, .3), (q * 1.42, .15, -3.5 + i), "steel_d")
        for i in range(4):
            bx(r, (.265, .04, .5), (q * s_, .378, -3.0 + i * 2 + .2 * q), "black")
    bx(r, (2.5, .35, 8), (0, .175, 0), "rubber")
    col(r, "Deck_Belt", (3, .35, 8), (0, .175, 0))


@prop("Quarry_BeltHead", (3, 1, 1.5), 420)
def belt_head(r):
    """Start of the belt: the drum at -z, motor on the camera side. Joins Belt_8 at z = +0.75."""
    axle(c(r, .12, 2.5, (0, .122, -.3), "rubber", 10, "x"))
    bx(r, (2.46, .22, 1.02), (0, .14, .24), "rubber")
    for q in (-1, 1):
        prism(r, [(-.75, 0), (.75, 0), (.75, .3), (.2, .46), (-.5, .46), (-.75, .28)], .12, (q * 1.36, 0, 0), "yellow_d yellow yellow_l")
        c(r, .13, .1, (q * 1.47 - q * .02, .2, -.3), "steel_l", 8, "x")
    b(r, (.62, .5, .62), (-1.12, .7, -.05), "powder_d powder red_l", bevel=.05)
    for i in range(3):
        bx(r, (.66, .04, .5), (-1.12, .58 + i * .13, -.05), "powder_d")
    c(r, .06, .12, (-1.12, .95, .1), "steel_d", 6)
    b(r, (.3, .55, .3), (1.32, .6, .1), "steel_d steel steel", bevel=.02)
    bx(r, (.12, .12, .06), (1.32, .74, -.06), "powder")
    stripes(r, (-1.27, .2, -.62), (1.27, .2, -.62), .2, 8)
    col(r, "Deck_Belt", (3, .27, 1.5), (0, .135, 0))


# ================================================================ drill rig, excavator

@prop("Quarry_DrillRig", (3, 6, 5), 2200, centre=False, spins=(("Anim_Drill", "y"),))
def drill_rig(r):
    """Mast at the front (+z). Anim_Drill: turn around y, move y down by 0.5."""
    for q in (-1, 1):
        crawler(r, 3.6, .85, .62, (q * 1.14, 0, -.5), "z", 8, rollers=5)
    b(r, (1.8, .45, 2.9), (0, .8, -.5), "steel_d", bevel=.04)
    b(r, (2.3, 1.15, 2.2), (0, 1.58, -1.2), Y3, bevel=.08)
    b(r, (1.9, .1, 1.5), (0, 2.19, -1.35), "rust_d rust rust", bevel=0)
    dust(r, -.2, 2.24, -1.5, 1.2, .9, 3, "rust_l")
    for i in range(4):
        bx(r, (1.5, .07, .08), (0, 1.25 + i * .2, -2.32), "steel_d")
        bx(r, (.08, .07, .9), (-1.16, 1.25 + i * .2, -1.5), "steel_d")
    c(r, .1, .8, (.75, 2.55, -1.7), "rust_d", 6)
    # cab
    b(r, (1.05, 1.55, 1.15), (-.62, 1.95, .45), Y3, bevel=.06)
    b(r, (1.2, .1, 1.3), (-.62, 2.77, .45), "rust_d rust rust_l", bevel=0)
    window(r, [(-1.145, 1.85, 0), (-1.145, 1.85, .9), (-1.145, 2.55, .9), (-1.145, 2.55, 0)], (-1, 0, 0))
    window(r, [(-1.05, 1.85, 1.025), (-.2, 1.85, 1.025), (-.2, 2.55, 1.025), (-1.05, 2.55, 1.025)], (0, 0, 1))
    c(r, .32, 1.1, (.6, 1.4, .5), "steel", 10, "z")                   # compressor tank
    c(r, .34, .1, (.6, 1.4, .2), "powder", 10, "z")
    # mast: two rails, rungs, foot plate, chain wheel
    for q in (-1, 1):
        s(r, (q * .34, .22, 1.7), (q * .34, 5.85, 1.7), .17, "yellow")
        s(r, (q * .5, 1.0, .3), (q * .36, 2.6, 1.62), .13, "steel_l")
        s(r, (q * .3, 2.2, -.3), (q * .34, 4.1, 1.64), .12, "yellow_d")
    for i in range(6):
        y = .9 + i * .88
        s(r, (-.34, y, 1.64), (.34, y + .02, 1.64), .1, "yellow_d")
    b(r, (1.1, .16, 1.1), (0, .1, 2.0), "steel_d", bevel=0)
    b(r, (.95, .26, .5), (0, 5.85, 1.75), Y3, bevel=.03)
    c(r, .2, .3, (0, 5.75, 1.98), "steel_d", 8, "x")
    b(r, (.62, .4, .24), (0, 4.6, 1.8), "steel_d", bevel=0)
    p = grp("Anim_Drill", r, (0, 0, 2.05))
    axle(b(p, (.36, .55, .6), (0, 4.6, 0), "powder_d powder powder", bevel=.03))
    c(p, .16, .3, (0, 4.2, 0), "steel_l", 8)
    axle(c(p, .075, 3.7, (0, 2.3, 0), "steel_l", 6))
    for i in range(7):                              # flights of the drill
        a = i * 1.1
        axle(bx(p, (.3, .035, .13), (0, .62 + i * .2, 0), "steel", rot=(0, math.degrees(a), 16)))
    axle(c(p, .13, .3, (0, .34, 0), "rust", 6, r2=.09))
    tube(r, [(.7, 1.6, 1.0), (.95, 2.4, 1.25), (.85, 3.6, 1.6), (.4, 4.0, 1.78)], .06, "black", 5)
    # rod rack
    for i in range(3):
        c(r, .06, 2.3, (.62 + i * .16, 3.0, 1.45 - .05 * i), "steel_l", 6)
    for y in (2.2, 3.55):
        b(r, (.75, .08, .26), (.65, y, 1.45), "yellow_d", bevel=0)
    held(heap(r, .62, .22, "stone stone_l chalk", 3, 8, 2, (.35, 0, 2.05), 1, .7))
    lamp(group(r, "Light_Warn"), (-.62, 2.72, .3), .11, "glow_amber", False)
    col(r, "Body", (2.9, 2.6, 3.8), (0, 1.3, -.5))
    col(r, "Mast", (1.2, 4, .9), (0, 2, 1.8))


@prop("Quarry_Excavator", (4, 5, 8), 2600, centre=False)
def excavator(r):
    """Boom to +z, the bucket rests on the ground."""
    for q in (-1, 1):
        crawler(r, 4.4, 1.05, .8, (q * 1.5, 0, -1.4), "z", 9, rollers=5)
    b(r, (2.4, .5, 2.4), (0, .8, -1.4), "steel_d", bevel=.05)
    c(r, 1.05, .35, (0, 1.2, -1.4), "steel_d", 12)
    b(r, (3.4, .3, 4.1), (0, 1.5, -1.7), "steel_d yellow_d yellow_d", bevel=.04)
    b(r, (3.3, 1.35, 1.7), (0, 2.28, -2.75), Y3, bevel=.12)                 # engine
    prism(r, [(-3.9, 1.6), (-3.55, 1.45), (-3.45, 2.6), (-3.8, 2.4)], 1.6, (0, 0, 0), "steel_d")   # counterweight
    b(r, (1.2, 1.1, 2.0), (1.0, 2.15, -.75), Y3, bevel=.06)
    for i in range(5):
        bx(r, (.08, .07, 1.1), (-1.67, 1.9 + i * .17, -2.75), "steel_d")
    c(r, .13, .75, (.9, 3.2, -3.0), "rust_d", 8)
    dust(r, -.4, 2.965, -2.75, 1.7, 1.1, 6, "stone")
    # cab
    b(r, (1.25, 1.74, 1.75), (-1.0, 2.48, -.65), Y3, bevel=.07)
    b(r, (1.4, .12, 1.9), (-1.0, 3.4, -.65), "rust_d rust rust_l", bevel=0)
    window(r, [(-1.625, 2.35, -1.3), (-1.625, 2.35, -.35), (-1.625, 3.2, -.35), (-1.625, 3.2, -1.3)], (-1, 0, 0))
    window(r, [(-1.625, 2.35, -.22), (-1.625, 2.35, .1), (-1.625, 3.2, .1), (-1.625, 3.2, -.22)], (-1, 0, 0))
    window(r, [(-1.5, 2.1, .225), (-.5, 2.1, .225), (-.5, 3.2, .225), (-1.5, 3.2, .225)], (0, 0, 1))
    # boom, stick, bucket: a bent arm that rests
    prism(r, [(-.7, 1.75), (-.2, 1.6), (.7, 2.9), (2.0, 4.05), (3.15, 4.3), (3.1, 4.75), (1.75, 4.62), (.2, 3.5)], .24, (.12, 0, 0), Y3, bevel=.03)
    prism(r, [(2.7, 4.85), (3.1, 4.95), (3.75, 3.2), (3.95, 1.5), (3.6, 1.45), (3.2, 3.0), (2.75, 4.2)], .19, (.12, 0, 0), Y3, bevel=.03)
    for z, y, k in ((3.0, 4.52, .34), (3.76, 1.62, .34), (-.42, 1.9, .4)):
        c(r, .14, k * 2, (.12, y, z), "steel_d", 8, "x")
    for q in (-.36, .36):
        s(r, (.12 + q, 1.75, .35), (.12 + q, 2.75, .82), .17, "steel_d")
        s(r, (.12 + q, 2.65, .78), (.12 + q, 3.6, 1.22), .1, "steel_l")
        c(r, .1, .3, (.12 + q * .75, 3.58, 1.22), "steel_d", 6, "x")
    s(r, (.12, 4.75, 1.4), (.12, 4.86, 2.2), .17, "steel_d")
    s(r, (.12, 4.85, 2.1), (.12, 4.82, 2.85), .1, "steel_l")
    c(r, .1, .3, (.12, 4.62, 1.45), "steel_d", 6, "x")
    prism(r, [(3.95, 1.7), (4.1, 1.05), (3.95, .35), (3.45, .02), (2.75, .0), (2.8, .1), (3.4, .16), (3.75, .45), (3.88, 1.0), (3.55, 1.5)], .62, (.12, 0, 0), "steel_d rust steel", tone=lambda f: 1 if f.normal.z > .2 else 0)
    for q in (-1, 1):
        prism(r, [(3.92, 1.6), (4.05, 1.05), (3.92, .4), (3.45, .06), (2.78, .04), (3.15, .95), (3.5, 1.5)], .05, (.12 + q * .6, 0, 0), "steel_d")
    for i in range(5):
        mesh(r, [(-.38 + i * .25 - .07, .01, 2.86), (-.38 + i * .25 + .07, .01, 2.86), (-.38 + i * .25, .0, 2.5), (-.38 + i * .25, .13, 2.86)], [[0, 1, 2], [0, 3, 1], [1, 3, 2], [2, 3, 0]], "steel_l")
    held(heap(r, .85, .32, "stone stone_d stone_l", 7, 9, 2, (.1, 0, 2.85), 1.2, .9))
    fence(r, [(.5, 2.7, -1.7), (1.52, 2.7, -1.7), (1.52, 2.7, .1)], .6, step=1.4, mid=False)
    lamp(group(r, "Light_Warn"), (-1.0, 3.36, -1.2), .11, "glow_amber", False)
    col(r, "Body", (3.9, 3.2, 5.0), (0, 1.6, -1.6))
    col(r, "Arm", (1.3, 2.6, 3.0), (.12, 1.3, 2.6))


# ================================================================ saw, pump

@prop("Quarry_StoneSaw", (5, 4, 3), 1700, centre=False, spins=(("Anim_Blade", "z"),))
def stone_saw(r):
    """Gantry with the great blade, half way through a block. The blade turns around z, its flat side looks at the camera."""
    for z in (-1.3, 1.3):                           # rails
        b(r, (5.0, .16, .24), (0, .08, z), "steel_d steel steel_l", bevel=0)
    for x in (-2.0, 2.0):
        for z in (-1.3, 1.3):
            b(r, (.36, 3.1, .3), (x, 1.75, z), Y3, bevel=.04)
            c(r, .2, .16, (x, .24, z), "steel_d", 8, "z")
        b(r, (.3, .3, 2.84), (x, 3.3, 0), Y3, bevel=.03)
    for z in (-.55, .55):
        b(r, (4.5, .34, .22), (0, 3.38, z), Y3, bevel=.03)
    stripes(r, (-1.75, 3.38, -.67), (1.75, 3.38, -.67), .22, 8)
    # carriage with motor
    axle(b(r, (1.15, .75, 1.5), (-.45, 3.3, 0), "powder_d powder red_l", bevel=.05))      # the blade runs up into it
    c(r, .3, .8, (-.45, 3.72, .1), "steel_d steel steel_l", 10, "x")
    b(r, (.4, 1.2, .3), (-.45, 2.55, .36), "steel_d steel steel", bevel=.03)
    p = grp("Anim_Blade", r, (-.45, 2.05, 0))
    c(p, 1.3, .07, (0, 0, 0), "steel_l", 20, "z")
    c(p, .42, .15, (0, 0, 0), "powder", 10, "z")
    axle(c(p, .13, .9, (0, 0, .2), "steel_d", 8, "z"))
    for i in range(20):                             # diamond teeth
        a = TAU * (i + .5) / 20
        bx(p, (.1, .2, .12), (math.cos(a) * 1.3, math.sin(a) * 1.3, 0), "steel_d", rot=(0, 0, math.degrees(a)))
    # block with the open cut: two halves, joined at the far end
    b(r, (3.3, .32, 2.0), (0, .16, 0), "wood_d wood wood_l", bevel=0)
    for q in (-1, 1):
        b(r, (3.0, 1.45, .82), (0, 1.02, q * .5), "stone_d stone stone_l", bevel=.04)
    b(r, (.46, 1.44, .3), (1.23, 1.0, 0), "stone_s stone_d stone_l", bevel=0)
    # water hose, mud
    tube(r, [(1.9, 3.55, .55), (1.0, 3.75, .5), (.1, 3.6, .3), (-.05, 2.6, .22)], .05, "blue", 5)
    b(r, (.5, .75, .3), (2.0, 1.5, -1.5 + .02), "steel_d steel steel", bevel=.02)
    bx(r, (.12, .12, .05), (1.9, 1.66, -1.64), "powder")
    bx(r, (.12, .12, .05), (2.1, 1.66, -1.64), "pine")
    col(r, "Block", (3.3, 1.8, 2.0), (0, .9, 0))
    for x in (-2.0, 2.0):
        col(r, f"Leg_{'R' if x > 0 else 'L'}", (.4, 3.4, 3.0), (x, 1.7, 0))


@prop("Quarry_Pump", (2.1, 2, 1.7), 1000, centre=False, spins=(("Anim_Wheel", "z"),))
def pump(r):
    """Keeps the lake where it is. Suction at -x."""
    for z in (-.55, .55):
        b(r, (1.9, .18, .2), (.05, .09, z), "steel_d", bevel=0)
    b(r, (1.7, .12, 1.4), (.1, .23, 0), "rust_d rust rust_l", bevel=0)
    b(r, (1.0, .85, .8), (.42, .7, .1), "blue_d blue blue", bevel=.06)        # engine
    b(r, (.8, .2, .6), (.42, 1.2, .1), "steel_d", bevel=.03)
    for i in range(4):
        bx(r, (.07, .55, .05), (.12 + i * .2, .72, -.32), "blue_d")
    c(r, .07, .7, (.7, 1.6, .2), "rust_d", 6)
    c(r, .1, .07, (.7, 1.95, .2), "rust", 6)
    p = grp("Anim_Wheel", r, (.42, .75, -.52))
    hoop(p, .36, .055, (0, 0, 0), "powder", 12, 4, "z")
    axle(c(p, .07, .4, (0, 0, .1), "steel_l", 6, "z"))
    for i in range(3):
        a = TAU * i / 6
        s(p, (math.cos(a) * .35, math.sin(a) * .35, 0), (-math.cos(a) * .35, -math.sin(a) * .35, 0), .03 + .01 * i, "powder_d")
    c(r, .44, .34, (-.42, .72, .1), "blue_d", 12, "z")                       # the snail
    c(r, .3, .46, (-.42, .72, .1), "blue", 10, "z")
    tube(r, [(-.42, .72, .3), (-.42, .72, .62), (-.75, .45, .72), (-.98, .1, .72)], .15, "rubber", 7)
    tube(r, [(-.6, .95, .1), (-.6, 1.5, .1), (-.6, 1.62, .1), (-.6, 1.62, .5), (-.6, 1.62, .98)], .13, "steel", 8)
    for y in (1.2,):
        c(r, .2, .09, (-.6, y, .1), "steel_d", 8)
    c(r, .2, .09, (-.6, 1.62, .85), "steel_d", 8, "z")
    c(r, .03, .3, (-.6, 1.85, .1), "steel_d", 5)
    hoop(r, .17, .03, (-.6, 1.97, .1), "powder", 8, 4)
    s(r, (-.77, 1.97, .1), (-.43, 1.97, .1), .03, "powder")
    b(r, (.28, .36, .28), (-.3, .46, -.42), "yellow_d yellow yellow_l", bevel=.02)       # canister
    col(r, "Pump", (1.9, 1.4, 1.6), (0, .7, 0))
