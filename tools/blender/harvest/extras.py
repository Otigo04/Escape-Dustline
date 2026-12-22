"""Harvest Fields: extra pieces beyond the contract, for a richer map."""
import math
import random

from mathutils import Vector

from harvest.kit import (prop, group, decal, col, point, prism, prismz, sheet_poly, axle, m, ms, b, bx, c, s, mesh, rev, tube, hoop,
                         heap, lumps, stain, ladder, bev, grp, NOTES)
from harvest.fields import straw_tuft, ragged


@prop("WindPump", (2.6, 8.1, 2.5), 1500, extra=True, spins=(("Anim_Rotor", "z"),))
def wind_pump(r):
    """American wind pump on a lattice tower, with a trough."""
    H, W = 6.6, .95
    q4 = ((-1, -1), (1, -1), (1, 1), (-1, 1))
    for x, z in q4:
        s(r, (x * W, 0, z * W), (x * .16, H, z * .16), .11, "steel_d")
        bx(r, (.4, .22, .4), (x * W, .08, z * W), "conc_d")
    lv = [1.5, 3.1, 4.5, 5.7]
    w = lambda y: W + (.16 - W) * y / H
    for y in lv:
        for (x, z), (x2, z2) in zip(q4, q4[1:] + q4[:1]):
            t = .07 if x == x2 else .06
            s(r, (x * w(y), y, z * w(y)), (x2 * w(y), y, z2 * w(y)), t, "rust")
    for i, (y, y2) in enumerate(zip([.25] + lv, lv)):
        for k, ((x, z), (x2, z2)) in enumerate(zip(q4, q4[1:] + q4[:1])):
            if (i + k) % 2:
                x, z, x2, z2 = x2, z2, x, z
            s(r, (x * w(y), y, z * w(y)), (x2 * w(y2), y2, z2 * w(y2)), .035, "steel_d")
    bx(r, (1.0, .09, 1.0), (0, 5.95, 0), "wood")
    s(r, (0, .3, 0), (0, H, 0), .05, "steel_l")
    c(r, .16, .7, (0, .35, 0), "blue", 8)
    tube(r, [(0, .62, 0), (.35, .75, 0), (.62, .62, .1)], .05, "blue", 6)
    # trough
    rev(r, [(0, .5), (.42, .55), (.42, .49), (.3, .46)], (.62, 0, .3), "steel steel_d", 10, lambda k, i: 1 if k == 2 else 0)
    c(r, .465, .02, (.62, .32, .3), "blue_l", 10)
    # head, vane
    b(r, (.34, .4, .62), (0, 6.75, .05), "red", bevel=.03)
    s(r, (0, 6.8, -.2), (0, 6.86, -1.0), .07, "steel_d")
    prism(r, [(-1.32, 6.45), (-1.35, 7.3), (-.85, 7.05), (-.8, 6.68)], .025, (0, 0, 0), "red")
    decal(r, [(.02, 6.72, -1.26), (.02, 6.72, -.95), (.02, 6.98, -.95), (.02, 7.02, -1.26)], .02, "cream", (1, 0, 0))
    decal(r, [(-.02, 6.72, -1.26), (-.02, 6.72, -.95), (-.02, 6.98, -.95), (-.02, 7.02, -1.26)], .02, "cream", (-1, 0, 0))
    axle(c(r, .07, .34, (0, 6.8, .5), "iron", 6, "z"))
    p = grp("Anim_Rotor", r, (0, 6.8, .72))
    c(p, .16, .16, (0, 0, 0), "red", 8, "z")
    n, R = 14, 1.3
    v, f, tn = [], [], []
    for i in range(n):
        if i == 5:          # one blade is missing
            continue
        a = 2 * math.pi * i / n
        d, u = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        k = len(v)
        for rr, ww in ((.42, .07), (R, .2)):
            for q in (-1, 1):
                v += [tuple(d * rr + u * ww * q + Vector((0, 0, q * ww * .42 + e))) for e in (-.012, .012)]
        f += [[k, k + 2, k + 6, k + 4], [k + 1, k + 5, k + 7, k + 3], [k, k + 4, k + 5, k + 1], [k + 2, k + 3, k + 7, k + 6], [k + 4, k + 6, k + 7, k + 5], [k, k + 1, k + 3, k + 2]]
        tn += [2 if i in (2, 9) else i % 2] * 6
    mesh(p, v, f, "steel_l steel rust", tn)
    for rr in (.5, 1.08):
        hoop(p, rr, .022, (0, 0, -.06), "steel_d", n, 3, "z")
    for i in range(5):
        a = 2 * math.pi * i / 5
        s(p, (math.cos(a) * .1, math.sin(a) * .1, 0), (math.cos(a) * 1.1, math.sin(a) * 1.1, -.06), .045, "steel_d")
    col(r, "Tower", (2.2, 3, 2.2), (0, 1.5, 0))


@prop("WickerFigure", (4.3, 6.4, 1.45), 2200, extra=True)
def wicker(r):
    """Giant of straw and willow, arms out. For the crop circle or the threshing floor."""
    g = random.Random(5)
    # legs: bundles bound with rope
    for q in (-1, 1):
        tube(r, [(q * .85, 0, .05), (q * .75, 1.3, .1), (q * .42, 2.5, 0)], .28, "straw", 8)
        for y, x, z in ((.3, .83, .06), (1.2, .755, .1), (1.9, .58, .05)):
            hoop(r, .31, .04, (q * x, y, z), "wood_d", 8, 4)
        straw_tuft(r, (q * .85, .22, .05), (q * .4, -.25, .5), .5, 12, 3 + q, "straw_l straw_d", .035)
    # body: cage of rods around a dark core
    rings = [(2.35, .62, .4), (2.9, .72, .48), (3.7, .86, .55), (4.35, .74, .46), (4.65, .34, .28)]
    n = 9
    pt = lambda k, i, e=0: (math.cos(2 * math.pi * i / n) * (rings[k][1] + e), rings[k][0], math.sin(2 * math.pi * i / n) * (rings[k][2] + e))
    v = [pt(k, i, -.07) for k in range(5) for i in range(n)]
    f = [[k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i] for k in range(4) for i in range(n)]
    mesh(r, v, f + [list(range(n)), list(range(4 * n, 5 * n))], "straw_d gold_d wood_d", [(i + k) % 3 if (i * 5 + k * 3) % 4 else 2 for k in range(4) for i in range(n)] + [2, 0])
    for i in range(n):
        for k in range(4):
            s(r, pt(k, i), pt(k + 1, i), .07 if k % 2 else .058, "wood_l" if i % 2 else "wood")
    for k in range(5):
        for i in range(n):
            s(r, pt(k, i, .02 + .007 * i), pt(k, i + 1, .02 + .007 * i), .066, "straw_l", .08 - .0061 * (i * 3 % 5))
    for k in range(3):       # weave
        for i in range(k % 2, n, 2):
            s(r, pt(k, i, .01), pt(k + 1, i + 1, .01), .045, "straw")
    # arms
    for q in (-1, 1):
        tube(r, [(q * .6, 4.3, 0), (q * 1.25, 4.15, .05), (q * 1.8, 4.5, .15)], .19, "straw", 7)
        for x, y, z in ((1.0, 4.21, .03), (1.45, 4.28, .09)):
            hoop(r, .22, .04, (q * x, y, z), "wood_d", 7, 4, "x")
        straw_tuft(r, (q * 1.75, 4.46, .14), (q * .8, .45, .1), .42, 11, 9 + q, "straw_l straw", .03)
    # head: stag skull shape of bent willow, horns of roots
    rev(r, [(4.5, .24), (4.85, .36), (5.25, .4), (5.55, .28), (5.7, .1)], (0, 0, .04), "straw straw_d", 8, lambda k, i: (i + k) % 2)
    hoop(r, .27, .05, (0, 4.75, .03), "wood_d", 8, 4)
    for q in (-1, 1):
        decal(r, [(q * .07, 5.15, .42), (q * .22, 5.27, .37), (q * .23, 5.08, .37), (q * .1, 5.04, .42)], .05, "dark", (q * .25, 0, 1))
        c(r, .035, .05, (q * .155, 5.13, .405), "amber", 5, "z")
        tube(r, [(q * .2, 5.45, 0), (q * .5, 5.75, .02), (q * .55, 6.1, .08), (q * .42, 6.4, .12)], .06, "wood_d", 5)
        s(r, (q * .52, 5.85, .03), (q * .85, 6.05, .1), .055, "wood_d")
    sheet_poly(r, [(-.16, 4.86, .36), (.16, 4.86, .36), (.1, 4.72, .32), (-.1, 4.72, .32)], .05, "dark", (0, -.25, 1))
    # offerings at its feet
    heap(r, .62, .3, "straw straw_d straw_l", 4, 9, 2, (0, 0, .35), 1.2, .85)
    for x, z, sd in ((-.2, .6, 1), (.25, .5, 2), (.05, .75, 3)):
        bev.blob("p", (.15, .13, .15), (x, .13, z), ms("rust orange orange"), r, seed=sd, subdiv=1, jit=.07)
    for o in r.children:        # middle of the footprint to the origin
        o.location.y += .13
    col(r, "Legs", (2.2, 2.6, .8), (0, 1.3, -.08))


@prop("GrainSpill", (3.2, .7, 2.2), 400, extra=True)
def spill(r):
    heap(r, 1.1, .68, "gold gold_d gold_l", 6, 11, 4, (-.35, 0, 0), 1.2, 1.05)
    heap(r, .6, .3, "gold gold_d gold_l", 9, 9, 3, (.95, 0, .35), 1.15, 1.0)
    for x, z, q, sd in ((1.25, -.65, .32, 2), (-1.2, .85, .34, 3)):
        bev.patch("p", q, (x, 0, z), m("gold_d"), r, 8, sd, .025)
    b(r, (.6, .36, .38), (.55, .17, -.75), "cloth", bevel=.07, rot_y=25)
    prism(r, [(.0, .0), (.32, .04), (.3, .0)], .17, (.75, .03, -.6), "gold", rot_y=25)


@prop("Pipe_Broken", (4.1, 1.1, 1.4), 500, extra=True)
def pipe_broken(r):
    """A burst irrigation pipe on its stands, with a puddle."""
    R = .16
    tube(r, [(-2.05, .55, -.1), (-1.2, .55, -.1), (-.25, .5, -.08)], R, "steel_l", 8)
    tube(r, [(.35, .3, .12), (1.2, .22, .3), (2.05, .17, .42)], R, "steel_l", 8)
    for x, y, z in ((-1.75, .55, -.1), (-1.0, .55, -.1)):
        c(r, .21, .1, (x, y, z), "blue", 8, "x")
        for q in (-1, 1):
            s(r, (x, 0, z + q * .3), (x, .5, z + q * .05), .07, "rust")
    c(r, .21, .1, (1.35, .21, .32), "blue", 8, rot=(0, -11, 86))
    # torn ends
    for x0, y, z, q, sd in ((-.27, .5, -.08, 1, 1), (.37, .3, .12, -1, 2)):
        g = random.Random(sd)
        c(r, R * .86, .04, (x0 + q * .01, y, z), "dark", 8, "x")
        for i in range(5):
            a = 2 * math.pi * i / 5
            p = lambda rr, aa, dx: (x0 + q * dx, y + math.cos(aa) * rr, z + math.sin(aa) * rr)
            mesh(r, [p(R, a - .5, -.05), p(R, a + .5, -.05), p(R * g.uniform(1.4, 2.0), a, g.uniform(.12, .24)), p(R * .8, a, -.05)],
                 [[0, 1, 2], [0, 2, 3], [1, 3, 2], [0, 3, 1]], "rust" if i % 2 else "steel_d")
    bev.patch("p", .7, (.1, 0, .05), m("soil"), r, 9, 4, .025)
    bev.patch("p", .48, (.12, .012, .05), m("blue_d"), r, 9, 7, .03)
    tube(r, [(-1.4, .68, -.1), (-1.4, .95, -.1), (-1.4, 1.05, .02)], .035, "rust", 5)
    for o in r.children:
        o.location.y += .11
    col(r, "Pipe", (4.1, .7, .7), (0, .35, -.03))


@prop("FieldKitchen", (3.6, 2.5, 2.2), 1100, extra=True)
def kitchen(r):
    """Where the harvest workers ate: table with benches, a stove trailer, a sunshade."""
    # stove on two wheels
    b(r, (1.1, .62, .72), (-1.1, .86, -.45), "green_w", bevel=.04)
    bx(r, (1.2, .07, .8), (-1.1, 1.19, -.45), "iron")
    c(r, .22, .3, (-1.35, 1.35, -.45), "steel", 9)
    c(r, .24, .04, (-1.35, 1.51, -.45), "steel_d", 9)
    c(r, .17, .16, (-.82, 1.29, -.45), "rust", 8)
    c(r, .07, 1.0, (-1.58, 1.7, -.72), "iron", 6)
    c(r, .12, .1, (-1.58, 2.24, -.72), "iron", 6, r2=.03)
    bx(r, (.34, .28, .05), (-1.1, .88, -.08), "iron")
    for q in (-1, 1):
        c(r, .32, .1, (-1.1, .32, -.45 + q * .46), "tire", 10, "z")
        c(r, .16, .14, (-1.1, .32, -.45 + q * .46), "rust", 7, "z")
    c(r, .05, .95, (-1.1, .32, -.45), "iron", 5, "z")
    s(r, (-1.1, .32, -.45), (-1.1, .6, -.45), .16, "iron")
    s(r, (-.58, .62, -.45), (-.2, .1, -.45), .06, "iron")
    # table, benches
    for q in (-1, 0, 1):
        bx(r, (1.9, .06, .24), (.75, .78 + .004 * q, .35 + q * .26), "wood_l" if q else "wood")
    for x in (.0, 1.5):
        bx(r, (.1, .76, .1), (x, .38, .35), "wood_d")
        bx(r, (.075, .1, .7), (x, .72, .35), "wood_d")
        bx(r, (.075, .08, 1.5), (x, .36, .35), "wood_d")
    for q in (-1, 1):
        bx(r, (1.9, .06, .28), (.75, .42, .35 + q * .68), "wood")
        for x in (.0, 1.5):
            bx(r, (.09, .4, .1), (x, .2, .35 + q * .68), "wood_d")
    for x, z, k in ((.2, .15, "cream"), (.95, .5, "cream"), (1.35, .2, "blue_l")):
        c(r, .11, .07, (x, .82 if k == "cream" else .815, z), k, 8)
    c(r, .06, .12, (.5, .86, .45), "red", 6)
    c(r, .05, .24, (1.1, .92, .2), "green_d", 6, r2=.03)
    bev.blob("p", (.14, .08, .09), (.62, .86, .2), ms("straw_d gold_d gold_d"), r, seed=2, subdiv=1, jit=.05)
    # sunshade on four poles, sags in the middle
    P = {(-1, -1): 2.18, (1, -1): 2.36, (1, 1): 2.05, (-1, 1): 2.3}
    for (x, z), y in P.items():
        s(r, (.75 + x * 1.0, 0, .3 + z * .72), (.75 + x * .95, y + .1, .3 + z * .7), .055, "wood")
    v = [(.75 + x * 1.02, P[(x, z)], .3 + z * .76) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    v += [(.75, 2.05, .3)]
    v += [(a, y - .035, d) for a, y, d in v]
    f = [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [6, 5, 9], [7, 6, 9], [8, 7, 9], [5, 8, 9], [0, 5, 6, 1], [1, 6, 7, 2], [2, 7, 8, 3], [3, 8, 5, 0]]
    mesh(r, v, f, "cream cream_d", [0, 1, 0, 1] + [1] * 8)
    col(r, "Stove", (1.3, 1.3, .95), (-1.1, .65, -.45))
    col(r, "Table", (2.0, .9, 1.7), (.75, .45, .35))


@prop("CircleStone", (1.05, 1.6, .74), 200, extra=True)
def circle_stone(r):
    """Marker stone of the crop circle, with a spiral of paint."""
    g = random.Random(4)
    rings = [(0, .46, .33), (.35, .44, .31), (.95, .37, .25), (1.4, .27, .18), (1.6, .1, .07)]
    n = 7
    v = [(math.cos(2 * math.pi * i / n) * w * g.uniform(.92, 1.06) + y * .04, y * (g.uniform(.95, 1.0) if y else 1), math.sin(2 * math.pi * i / n) * d * g.uniform(.92, 1.06)) for y, w, d in rings for i in range(n)]
    f = [[k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i] for k in range(4) for i in range(n)] + [list(range(n)), list(range(4 * n, 5 * n))]
    mesh(r, v, f, "conc_d grey conc", [0 if k == 0 else (2 if (i * 3 + k) % 4 == 0 else (i + k) % 2) for k in range(4) for i in range(n)] + [0, 2])
    pts = []
    for i in range(12):
        a, rr = i * .62, .025 + i * .0175
        pts.append((.04 + math.cos(a) * rr, .88 + math.sin(a) * rr, .275 - .055 * abs(math.cos(a) * rr) * 4 - .08 * (math.sin(a) * rr)))
    for p, q in zip(pts, pts[1:]):
        s(r, p, q, .035, "red")
    bev.blob("p", (.16, .1, .14), (.33, .06, .3), ms("conc_d grey conc"), r, seed=5, subdiv=1, jit=.12)
    straw_tuft(r, (-.34, 0, .16), (-.2, 1, .2), .3, 6, 5, "straw straw_d", .018)
    col(r, "Stone", (.85, 1.5, .6), (0, .75, 0))


@prop("ReaperTotem", (1.1, 2.85, .9), 700, extra=True)
def totem(r):
    """Warning sign of the threshing floor: scythe blades, a horned skull, sheaves of wheat."""
    s(r, (0, 0, 0), (.03, 2.35, 0), .13, "wood_d")
    s(r, (-.5, 1.72, .02), (.54, 1.8, .02), .08, "wood_d")
    hoop(r, .11, .03, (.02, 1.76, .02), "straw", 6, 4)
    # skull
    h = grp("Skull", r, (.03, 2.25, .1), rot=(-8, 0, 0))
    rev(h, [(-.3, .05), (-.2, .09), (.02, .15), (.12, .13), (.18, .05)], (0, 0, 0), "bone cream_d", 7, lambda k, i: 1 if k == 0 else 0)
    for q in (-1, 1):
        decal(h, [(q * .035, .02, .13), (q * .11, .06, .11), (q * .1, -.03, .11), (q * .05, -.05, .125)], .035, "dark", (q * .3, 0, 1))
        tube(h, [(q * .1, .1, 0), (q * .34, .16, 0), (q * .5, .36, .02), (q * .46, .58, .04)], .035, "bone", 5)
    # two blades hang from the bar
    for q, sd in ((-1, 1), (1, 2)):
        x0, y0 = q * .44, 1.75 + q * .035
        v = [(x0 - .03, y0 + .05, .07), (x0 + .03, y0 + .05, .07), (x0 + q * .1, y0 - .5, .1), (x0 - q * .02, y0 - .95, .13), (x0 - q * .3, y0 - 1.2, .16), (x0 - q * .1, y0 - .85, .13), (x0 - q * .02, y0 - .45, .1)]
        n = len(v)
        w = v + [(x, y, z + .02) for x, y, z in v]
        w = [(x, y, z - .035) for x, y, z in w]
        mesh(r, w, [list(range(n)), list(range(n, 2 * n))] + [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], "steel rust", [0, 0] + [i % 2 for i in range(n)])
    # sheaves tied to the pole, rags
    for i, (a, L) in enumerate(((.3, .75), (2.4, .7), (4.4, .72))):
        straw_tuft(r, (math.cos(a) * .06, .62, math.sin(a) * .06), (math.cos(a) * .35, 1, math.sin(a) * .35), L, 7, i, "gold straw_l", .03)
        straw_tuft(r, (math.cos(a) * .06, .66, math.sin(a) * .06), (math.cos(a) * .5, -1, math.sin(a) * .5), L * .8, 5, i + 9, "straw_d straw", .03)
    hoop(r, .13, .045, (0, .64, 0), "red_d", 8, 4)
    ragged(r, 1.05, 1.62, .1, .1, .07, .07, "red_d red", 6, 3, .2, (.03, 0, .02))
    lumps(r, [(.28, 0, .2), (-.25, 0, .22), (.1, 0, -.3), (-.3, 0, -.18)], "conc_d grey", 3, (.16, .28))
    col(r, "Pole", (.4, 2.2, .4), (0, 1.1, 0))


@prop("Track_Straight", (2.6, .42, 6), 400, extra=True)
def track(r):
    """Six metres of track along z, tileable. Ballast ends open, the next piece follows."""
    for i in range(8):
        z = -2.625 + i * .75
        bx(r, (2.3, .14, .26), (0, .13, z), "wood_d" if i % 3 else "wood", rot_y=(1.5 if i % 2 else -1))
    prismz(r, [(-1.3, 0), (-1.1, .1), (1.1, .1), (1.3, 0)], -3, 3, "grey")
    for q in (-1, 1):       # rail gauge fits the GrainWagon (wheels at x +-0.76)
        prismz(r, [(q * .76 - .07, .19), (q * .76 + .07, .19), (q * .76 + .04, .22), (q * .76 + .04, .3), (q * .76 - .04, .3), (q * .76 - .04, .22)], -3, 3, "rust_d rust", lambda i: 0)
        bx(r, (.045, .03, 5.98), (q * .76, .3, 0), "steel_l")
    for x, z, sd in ((1.0, 1.2, 1), (-1.05, -1.9, 2)):
        straw_tuft(r, (x, .08, z), (.1, 1, 0), .32, 6, sd, "green_l straw", .02)
    NOTES["Track_Straight"] = "tiles every 6 m along z; rail top 0.30 m, stand the GrainWagon at y 0.30"
