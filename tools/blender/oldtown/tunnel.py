"""Old Tungelheim: the tram tunnel below the town (package P2, design section 5).

Cross-section along z: track -3..3, a platform on both sides up to +-12, the high wall in the north, a low one in the south towards
the camera. The pieces repeat every 8 m along x: whatever runs through ends exactly at x = +-4, ribs and lamps stand inside.
The platforms are 0.2 m high and the rails end at 0.2 m: put track, ends and platforms at y = -0.2, then the platforms are level 0.
"""
from oldtown.landmarks import *  # noqa: F401,F403
from oldtown.landmarks import _from, _gaps, _octo  # noqa: F401
import math
import random

from mathutils import Vector

PROPS.clear()       # the landmarks have their own module
NOTES.clear()


# ================================================================ the way down

@building("Town_StationStair", (5, 3, 6), 2500)
def station_stair(r):
    """Steps that lead down into the dark. The hole is painted: nothing can lie below the ground."""
    fl, lamp_ = group(r, "Floor"), group(r, "Light_Lamp")
    X, Z = 2.3, 2.8
    # the treads get narrower and darker, the walls beside them grow: from above it goes down
    shades = ["stone_l", "stone", "stone_d", "cobble", "cobble_d", "tunnel_d", "char", "black", "black"]
    n, P = len(shades), []
    z0, dz = -2.9, 5.5 / len(shades)
    hw = lambda i: 2.02 - .085 * i
    for i, k in enumerate(shades):
        a, e = z0 + i * dz, z0 + (i + 1) * dz
        d = shades[min(n - 1, i + 2)]
        P.append((rect(-hw(i), hw(i), a, e - .16), k))
        P.append((rect(-hw(i), hw(i), e - .16, e), d))
        for q in (-1, 1):
            P.append((rect(min(q * hw(i), q * 2.06), max(q * hw(i), q * 2.06), a, e), ("ceramic_d", "ceramic_d", "tunnel", "tunnel", "tunnel_d", "tunnel_d", "char", "black", "black")[i]))
    flat(fl, P)
    flat(fl, [(rect(-hw(i) + .06, hw(i) - .06, z0 + (i + 1) * dz - .24, z0 + (i + 1) * dz - .19), "brass") for i in range(5)], .032)
    # parapet of stone with tiles, brass rail on top
    st = "stone_d stone stone_l"
    for e in (-1, 1):
        b(r, (.3, .8, 5.6), (e * X, .4, .15), st, .03)
        b(r, (.44, .12, 5.66), (e * X, .84, .1), st, .02)
        w = Wall(r, (-X - .15, 2.7), (-X - .15, -2.7)) if e < 0 else Wall(r, (X + .15, -2.7), (X + .15, 2.7))
        w.many([(rc(-2.2 + i * 1.1, .42, .9, .4), "verdigris" if i % 2 else "ceramic_d") for i in range(5)], .014)
        inner = Wall(r, (X - .15, 2.7), (X - .15, -2.7)) if e > 0 else Wall(r, (-X + .15, -2.7), (-X + .15, 2.7))
        inner.many([(rc(-2.25 + i * .9, .4, .84, .7), "ceramic" if i % 2 else "ceramic_d") for i in range(6)], .012)
        for i in range(5):
            c(r, .03, .34, (e * X, 1.06, -2.4 + i * 1.25), "iron", 5)
        s(r, (e * X, 1.22, -2.55), (e * X, 1.22, 2.75), .08, "brass_l")
    b(r, (4.28, .8, .3), (0, .4, Z), st, 0)
    b(r, (5.0, .12, .4), (0, .845, Z), st, .02)
    back = Wall(r, (-2.1, Z - .15), (2.1, Z - .15))
    back.many([(rc(-1.6 + i * .8, .4, .74, .7), "tunnel" if i % 2 else "tunnel_d") for i in range(5)], .012)
    s(r, (-X, 1.22, 2.75), (X, 1.22, 2.75), .08, "brass_l")
    # the iron arch with the sign, green lamps on both posts
    f = Wall(r, (-X, -2.72), (X, -2.72))
    for e in (-1, 1):
        b(r, (.42, 1.0, .42), (e * X, .5, -2.72), st, .04)
        c(r, .075, 1.7, (e * X, 1.85, -2.72), "verdigris_d", 8, r2=.055)
        c(r, .13, .1, (e * X, 1.06, -2.72), "brass", 8)
        c(r, .11, .08, (e * X, 2.6, -2.72), "brass", 8)
        rev(lamp_, [(0, .09), (.1, .17), (.24, .15), (.3, .05)], (e * X, 2.62, -2.72), "glow_green", 8)
        # curled brackets
        f.bar(e * 2.24, 2.0, e * 1.72, 2.32, .06, "verdigris_d", 0)
    for u, v in zip(*(lambda q: (q, q[1:]))([(-2.26, 2.3), (-1.6, 2.72), (-.8, 2.92), (.8, 2.92), (1.6, 2.72), (2.26, 2.3)])):
        f.bar(*u, *v, .09, "verdigris_d", 0)
    f.box(0, 2.42, 3.1, .62, .1, "verdigris_d", 0)
    f.box(0, 2.42, 3.24, .74, .06, "brass_l", 0)
    f.text("TRAM", 0, 2.24, .23, "cream", .064, .24, 1.6)
    for e in (-1, 1):
        f.disc(e * 1.3, 2.42, .13, .064, "brass_l", 8)
        f.bar(e * 1.2, 2.72, e * 1.2, 2.86, .06, "verdigris_d", 0)
    leaves(fl, [(-1.2, -2.2, .6, 6), (1.0, -1.2, .6, 5), (0, .4, .8, 4)], 6, .046)
    ivy(r, None, Wall(r, (-X - .15, 2.7), (-X - .15, -2.7)), [(-2.2, .3, .34), (-1.7, .6, .3), (-2.3, .8, .28)], 8)
    for e in (-1, 1):
        col(r, "Side", (.4, 1.2, 5.7), (e * X, .6, .05))
    col(r, "Back", (4.9, 1.2, .4), (0, .6, Z))
    NOTES["Town_StationStair"] = "Walk in from -z. The steps are painted into the ground (Floor), so the model needs no hole. The sign says TRAM."


# ================================================================ the running tunnel

NW, SW = 11.9, -12.1       # inner face of the northern wall, middle of the low southern one


def section(r):
    """Outline of the northern wall [(z, y)]: straight up to 3.3, then the vault begins."""
    return [(NW, 0), (NW, 3.3), (NW - .22, 4.1), (NW - .8, 4.95), (NW - .55, 5.2), (NW + .3, 4.5), (NW + .55, 3.4), (NW + .55, 0)]


@building("Town_Tunnel_8", (8, 5.2, 24.8), 2500)
def tunnel_8(r):
    """Eight metres of tunnel: track, tiled wall in the north, a low edge in the south."""
    g = random.Random(6)
    fl, lamp_ = group(r, "Floor"), group(r, "Light_Lamp")
    # ballast, damp in the middle
    P = []
    for i in range(8):
        for z0, z1 in ((-3.2, -1.9), (-1.9, -.6), (-.6, .6), (.6, 1.9), (1.9, 3.2)):
            P.append((rect(-4 + i, -3 + i, z0, z1), g.choice(("tunnel_d", "tunnel_d", "char") if abs(z0 + z1) < 4 else ("cobble_d", "tunnel_d"))))
    flat(fl, P)
    flat(fl, [([(-2.1, -.2), (-1.3, -.42), (.4, -.36), (.9, -.05), (.2, .3), (-1.5, .26)], "glass_d")], .032)
    for i in range(10):
        x = -3.6 + i * .8
        b(r, (.3, .12, 2.5), (x, .06, 0), "timber_d timber_d timber", 0)
        for e in (-1, 1):
            bx(r, (.2, .05, .3), (x, .13, e * .72), "rust")
    for e in (-1, 1):
        bx(r, (8, .05, .16), (0, .14, e * .72), "steel_d")
        bx(r, (8, .08, .07), (0, .16, e * .72), "steel")
    # gravel along the platforms
    lumps(r, [(-4 + .4 + i * .9 + g.uniform(-.2, .2), .0, e * g.uniform(1.7, 2.7)) for i in range(8) for e in (-1, 1)], "cobble cobble_d tunnel", 3, (.09, .17))
    # ---- the northern wall
    S_ = section(r)
    stack(r, [[(x, y, z) for z, y in S_] for x in (-4, 4)], "tunnel tunnel_d", lambda k, i: 1 if i in (3, 4) else 0, (False, False))
    w = Wall(r, (-4, NW), (4, NW))
    w.quad(0, .55, 8, 1.1, .012, "ceramic_d")
    w.quad(0, 1.24, 8, .16, .024, "verdigris_d")
    P = []
    for i in range(10):
        for j in range(4):
            if g.random() < .93:
                P.append((rc(-3.6 + i * .8, 1.56 + j * .44, .75, .39), g.choice(("ceramic", "ceramic", "ceramic", "paper", "ceramic_d"))))
    w.many(P, .014)
    w.quad(0, 3.19, 8, .14, .024, "verdigris_d")
    w.many([(rc(-3.6 + i * .8, 3.19, .14, .1), "brass") for i in range(10)], .036)
    # iron ribs every four metres, their feet in stone
    for x in (-2, 2):
        pts = [(NW - .06, .0), (NW - .06, 3.3), (NW - .28, 4.12), (NW - .84, 4.93)]
        for (z0, y0), (z1, y1) in zip(pts, pts[1:]):
            _from(s(r, (x, y0, z0), (x, y1, z1), .3, "iron", .2))
        b(r, (.62, .8, .34), (x, .4, NW - .05), "stone_d stone stone_l", .04)
        for y in (1.6, 2.5, 3.1):
            bx(r, (.36, .1, .08), (x, y, NW - .18), "iron_l")
    # cables and a pipe under the vault
    for y, rad, k in ((3.55, .07, "rust"), (3.78, .045, "black"), (3.92, .045, "tram_d")):
        z = NW - .1 - (y - 3.3) * .27 - .12
        _from(tube(r, [(-4, y, z), (4, y, z)], rad, k, 5))
    # one lamp in a cage
    b(r, (1.3, .2, .2), (0, 2.86, NW - .08), "iron iron iron_l", 0)
    bx(lamp_, (1.1, .13, .13), (0, 2.8, NW - .17), "glow_green")
    for x in (-.4, 0, .4):
        bx(r, (.04, .2, .2), (x, 2.8, NW - .19), "iron")
    # damp runs
    w.many([([(-3.3, 1.08), (-3.0, 1.08), (-3.06, .3), (-3.2, .12), (-3.28, .5)], "tunnel_d"), ([(.9, 1.08), (1.3, 1.08), (1.2, .5), (1.08, .2), (1.0, .6)], "tunnel_d")], .024)
    # ---- the low wall towards the camera
    b(r, (8, 1.05, .5), (0, .52, SW), "tunnel_d tunnel tunnel", 0)
    bx(r, (8, .14, .62), (0, 1.1, SW), "stone_d stone stone_l")
    q = Wall(r, (-4, SW - .25), (4, SW - .25))
    q.many([(rc(-3.5 + i, .6, .9, .5), "ceramic_d" if i % 2 else "ceramic") for i in range(8)], .012)
    q = Wall(r, (4, SW + .25), (-4, SW + .25))
    q.many([(rc(-3.5 + i, .6, .9, .5), "ceramic" if i % 2 else "ceramic_d") for i in range(8)], .012)
    col(r, "Floor", (8, .1, 6), (0, -.03, 0))
    col(r, "Wall_N", (8, 5, .6), (0, 2.5, NW + .24))
    col(r, "Wall_S", (8, 1.2, .6), (0, .6, SW))
    NOTES["Town_Tunnel_8"] = "Place at y = -0.2, every 8 m along x, centre on TunnelTrackZ. No platforms in it: they are Town_Platform_8 at z +7.5 and -7.5 (turned by 180). COL_Floor: the track bed, walkable."


@building("Town_Platform_8", (8, .2, 9), 900)
def platform_8(r):
    """Tiled platform, its edge to -z."""
    g = random.Random(12)
    fl = group(r, "Floor")
    P = []
    for i in range(8):
        for j in range(8):
            k = "ceramic" if (i + j) % 2 else "ceramic_d"
            if g.random() < .12:
                k = "tunnel"
            P.append((rect(-4 + i, -3 + i, -3.5 + j, -2.5 + j), k))
    for i in range(8):
        P.append((rect(-4 + i, -3 + i, -4.0, -3.5), "cobble"))
        P.append((rect(-4 + i, -3 + i, -4.5, -4.0), "stone_l"))
    flat(fl, P, .2)
    flat(fl, [(rect(-3.94 + i * .5, -3.56 + i * .5, -3.86, -3.64), "mustard") for i in range(16)], .212)       # the line to stand behind
    w = Wall(r, (-4, -4.5), (4, -4.5))
    w.many([(rc(0, .1, 8, .2), "stone_d")], 0)["held"] = True
    w.many([(rc(-3.5 + i, .1, .08, .2), "tunnel_d") for i in range(8)], .012)["held"] = True
    col(r, "Platform", (8, .2, 9), (0, .1, 0))
    NOTES["Town_Platform_8"] = "Top at 0.2 m, its edge (stone, yellow line) at -z: yaw 0 for the northern platform, 180 for the southern one. Place at y = -0.2, then one stands at 0."


@building("Town_Tunnel_End", (1, 5.2, 24.8), 1500)
def tunnel_end(r):
    """The western end: the tunnel goes on, black, behind an arch of stone."""
    top, sig = group(r, "Deco_Roof"), group(r, "Light_Signal")
    XF = .2
    w = Wall(r, (XF - .3, -12.4), (XF - .3, 12.4))                      # looks to +x, a = z
    A = arch(0, 0, 2.2, 5.6, 0, 8, .8)
    cut = [p for p in A if p[1] <= CUT + 1e-6]
    for e in (-1, 1):
        w.slab(.6, [([(e * 2.8, 0), (e * 12.4, 0), (e * 12.4, CUT), (e * 2.8, CUT)], 0, 1, 1)], "tunnel_d tunnel")
    w.on(top).slab(.6, [([(-12.4, CUT + .02), (-2.8, CUT + .02)] + A[1:-1] + [(2.8, CUT + .02), (12.4, CUT + .02), (12.4, 4.6), (11.2, 5.2), (-10.8, 5.2), (-12.4, 4.2)], 0, 1, 1)], "tunnel_d tunnel")
    d = Wall(r, (XF - .6, -3), (XF - .6, 3))
    d.quad(0, CUT / 2, 5.9, CUT, 0, "black")["held"] = True
    d.on(top).poly([(-2.95, CUT + .02), (2.95, CUT + .02)] + [(a, y) for a, y in arch(0, 0, 2.2, 5.9, 0, 8, .82)[-2:0:-1]], 0, "black")["held"] = True
    f = Wall(r, (XF, -12.4), (XF, 12.4))
    t = f.on(top)
    # voussoirs around the mouth, two tones
    B0, B1 = arch(0, 0, 2.2, 5.6, .02, 8, .8), arch(0, 0, 2.2, 5.6, .55, 8, .8)
    for i in range(1, 9):
        t.plate([B0[i], B0[i + 1], B1[i + 1], B1[i]], -.05, .16, "stone_l" if i % 2 else "stone_d")
    for e in (-1, 1):
        f.box(e * 3.08, CUT / 2, .54, CUT, .42, "stone_d stone stone_l", 0, .03)
        t.box(e * 3.08, (CUT + 2.2) / 2 + .02, .54, 2.2 - CUT - .04, .4, "stone stone_l stone_l", 0)
        P = [(rc(e * (3.9 + i * .95), .55, .9, .9), "ceramic_d" if i % 2 else "tunnel") for i in range(9)]
        f.many(P, .012)
        t.many([(rc(e * (3.9 + i * .95), 1.9 + j * .72, .9, .66), "ceramic" if (i + j) % 3 else "ceramic_d") for i in range(9) for j in range(2 if i > 1 else 1)], .012)
    # signal beside the mouth, a warning board
    f.box(4.0, .9, .1, 1.8, .1, "iron", .22)
    f.box(4.0, 2.05, .42, .84, .22, "black", .22)
    f.box(4.0, .06, .4, .12, .4, "stone_d", .2)
    f.on(sig).disc(4.0, 2.24, .12, .345, "glow_green", 8)
    f.disc(4.0, 1.86, .12, .345, "red_d", 8)
    f.box(-4.3, 1.8, 1.5, .62, .08, "mustard", .06)
    f.box(-4.3, .8, .1, 1.6, .1, "iron", .06)
    f.text("KEEP OUT", -4.3, 1.68, .12, "black", .114, .24)
    # rails and sleepers run into the dark
    flat(r, [(rect(-.38, .5, -2.99, 2.99), "char")], .02)
    for e in (-1, 1):                                                   # the platforms reach the wall
        b(r, (.36, .2, 9.38), (.32, .1, e * 7.7), "tunnel tunnel cobble", 0)
    for e in (-1, 1):
        bx(r, (.86, .08, .07), (.07, .16, e * .72), "steel")
        bx(r, (.86, .05, .16), (.07, .14, e * .72), "steel_d")
    bx(r, (.3, .12, 2.5), (0, .06, 0), "timber_d")
    for z0, z1 in ((-12.4, -2.8), (2.8, 12.4)):
        col(r, "Wall", (.8, 5, z1 - z0), (-.05, 2.5, (z0 + z1) / 2))
    col(r, "Mouth", (.3, 5, 5.6), (-.4, 2.5, 0))
    NOTES["Town_Tunnel_End"] = "Yaw 0 for the western end (looks to +x), 180 for the eastern one. Place at y = -0.2. Everything above 1.4 m is Deco_Roof: in the west it stands between camera and player."


# ================================================================ column with a lamp (extra)

@building("Town_TunnelColumn", (1, 4.6, 1), 900)
def tunnel_column(r):
    """Cast iron, tiled foot. A row of them makes a station out of a pipe."""
    lamp_ = group(r, "Light_Lamp")
    b(r, (.92, .16, .92), (0, .08, 0), "stone_d stone stone_l", .03)
    b(r, (.7, 1.0, .7), (0, .64, 0), "ceramic_d ceramic ceramic", .05)
    b(r, (.78, .12, .78), (0, 1.18, 0), "verdigris_d verdigris verdigris", .03)
    rev(r, [(1.2, .24), (1.36, .2), (3.7, .16), (3.76, .24), (3.86, .24), (3.96, .18), (4.3, .4)], (0, 0, 0), "verdigris_d brass", 10, lambda k, i: 1 if k in (3, 4) else 0)
    b(r, (.96, .3, .96), (0, 4.45, 0), "verdigris_d verdigris verdigris", .04)
    for sd in sides(r, .35, .35):
        sd.quad(0, .66, .46, .7, .014, "verdigris")
    for e in (-1, 1):
        s(r, (0, 3.3, 0), (e * .4, 3.42, 0), .05, "brass")
        rev(lamp_, [(-.3, .03), (-.24, .12), (-.1, .13), (0, .05)], (e * .37, 3.4, 0), "glow_window", 6)
    col(r, "Column", (.9, 4.6, .9), (0, 2.3, 0))
    NOTES["Town_TunnelColumn"] = "Not in the table: stand them on the platforms, 1.6 m behind the edge, every 8 m (y = 0)."


# ================================================================ the maintenance room

@building("Town_TunnelRoom", (8, 3.4, 5.7), 2500)
def tunnel_room(r):
    """The room of the line keeper. The smugglers kept his coffee machine and everything else."""
    top, fl, lamp_ = group(r, "Deco_Roof"), group(r, "Floor"), group(r, "Light_Lamp")
    g = random.Random(15)
    X, ZB, ZF, H, T = 3.85, 2.7, -2.7, 3.3, .3
    LOW = 1.1
    flat(fl, [(rect(-4 + i, -3 + i, ZF - .1 + j * .92, ZF + .82 + j * .92), g.choice(("cobble", "cobble_d", "tunnel", "cobble"))) for i in range(8) for j in range(6)])
    flat(fl, [(rect(-1.2, 1.4, -1.0, .8), "velvet_d")], .032)
    flat(fl, [(rect(-1.0, 1.2, -.8, .6), "mustard_d")], .044)
    flat(fl, [(rect(-.8, 1.0, -.6, .4), "velvet")], .056)
    key = "tunnel_d ceramic_d tunnel"
    north, east, west = Wall(r, (4, ZB), (-4, ZB)), Wall(r, (X, ZF), (X, ZB - .15)), Wall(r, (-X, ZB - .15), (-X, ZF))
    north.solid(top, -4, 4, H, T, key, tones=(0, 1, 2))
    east.solid(top, -east.L / 2, east.L / 2, H, T, key, tones=(0, 1, 2))
    west.solid(top, -west.L / 2, west.L / 2, H, T, key, (), LOW, tones=(0, 1, 2))
    # short walls beside the wide opening, a lintel over it
    for e in (-1, 1):
        q = Wall(r, (-4, ZF), (-2.4, ZF)) if e < 0 else Wall(r, (2.4, ZF), (4, ZF))
        q.solid(top, -.8, .8, H, T, key, (), LOW, tones=(0, 1, 2))
        b(r, (.3, LOW, .42), (e * 2.4, LOW / 2, ZF), "iron iron iron_l", 0)
        b(top, (.3, H - LOW - .02, .42), (e * 2.4, (LOW + H) / 2, ZF), "iron iron iron_l", 0)
    b(top, (8.02, .34, .44), (0, H - .08, ZF), "iron iron iron_l", 0)
    f = Wall(top, (-4, ZF - .22), (4, ZF - .22))
    f.box(0, 2.84, 2.6, .5, .1, "mustard", .04)
    f.text("LINE KEEPER", 0, 2.73, .13, "black", .104, .22)
    # inside of the high walls: dado, pipes, valves
    n, e_ = Wall(r, (-3.7, ZB - T / 2), (3.7, ZB - T / 2)), Wall(r, (X - T / 2, ZB - .15), (X - T / 2, ZF + .15))
    for w, L_ in ((n, 3.68), (e_, 2.5)):
        w.quad(0, .5, 2 * L_, 1.0, .012, "ceramic_d")
        w.quad(0, 1.06, 2 * L_, .12, .024, "verdigris_d")
    for y, rad, k in ((2.9, .11, "rust"), (2.62, .07, "verdigris")):
        _from(tube(r, [n.at(-3.68, y, .2), n.at(3.5, y, .2), e_.at(-2.2 + (.0), y, .2), e_.at(2.48, y, .2)], rad, k, 6))
    for w, aa in ((n, (-3.2, -.8, 1.4, 3.2)), (e_, (-1.6, .2, 2.0))):       # clamps hold the pipes
        for a in aa:
            w.box(a, 2.76, .1, .5, .16, "iron", .08)
    for a in (-1.7, .1):
        s(r, n.at(a, 2.9, .2), n.at(a, 1.5, .2), .1, "rust")
        hoop(r, .2, .035, n.at(a, 1.62, .34), "red_l", 8, 4, "z")
        s(r, n.at(a, 1.62, .2), n.at(a, 1.62, .36), .06, "iron")
        n.bar(a - .19, 1.62, a + .19, 1.62, .05, "red_l", .34)
    # the switchboard with its green lamps
    n.box(2.2, 1.2, 1.9, 2.0, .4, "iron iron iron_l", .2)
    n.box(2.2, .1, 2.0, .2, .5, "stone_d", .22)
    for i in range(3):
        for j in range(2):
            n.disc(1.62 + i * .58, 1.9 - j * .42, .15, .412, "cream", 8)
            n.bar(1.62 + i * .58, 1.9 - j * .42, 1.7 + i * .58, 1.98 - j * .42, .03, "black", .42)
        n.box(1.62 + i * .58, .95, .1, .3, .1, "brass_l", .44)
        n.on(lamp_).box(1.62 + i * .58, 1.23, .1, .08, .06, "glow_green" if i else "glow_red", .41)
    # workbench under the east wall with a lamp and coffee
    b(r, (.8, .1, 2.2), (3.25, .88, .1), "wood_d wood wood_l", 0)
    for z in (-.85, 1.05):
        bx(r, (.66, .84, .1), (3.28, .42, z), "wood_d")
    bx(r, (.7, .06, 1.9), (3.28, .3, .1), "wood")
    for i, k in enumerate(("red", "dove", "mustard")):
        bx(r, (.4, .3, .4), (3.3, .47, -.5 + i * .55), k)
    c(r, .1, .3, (3.35, 1.07, .75), "brass", 7, r2=.07)
    c(r, .05, .1, (3.15, .98, .45), "cream", 6)
    c(r, .1, .05, (3.4, .95, -.6), "iron", 7)
    s(r, (3.4, .95, -.6), (3.3, 1.35, -.5), .035, "iron")
    c(r, .15, .13, (3.26, 1.38, -.46), "verdigris", 7, r2=.05)
    c(lamp_, .1, .05, (3.26, 1.31, -.46), "glow_window", 7)
    # crates of the smugglers behind the low wall
    for x, y, z, w, h, d, k, yaw in ((-3.05, .4, 1.9, .95, .8, .9, "wood_d wood wood_l", 4), (-3.1, .35, .8, .85, .7, .8, "wood_d wood_d wood", -6), (-3.0, 1.09, 1.85, .7, .62, .66, "wood_d wood_l wood_l", 14), (-3.2, .3, -.3, .7, .6, .8, "sage_d sage_d sage", 3)):
        b(r, (w, h, d), (x, y, z), k, .03, rot_y=yaw)
        bx(r, (w + .03, .07, d + .03), (x, y + h * .2, z), "iron", rot_y=yaw)
    # a camp bed for the night shift
    b(r, (.0 + 1.9, .16, .8), (-1.35, .38, 2.02), "cloth_d cloth cloth", .03)
    b(r, (1.2, .06, .84), (-1.05, .49, 2.02), "dove_d dove dove", 0)
    b(r, (.4, .14, .6), (-2.0, .5, 2.02), "cream", .03)
    for x in (-2.15, -.55):
        bx(r, (.08, .34, .7), (x, .17, 2.02), "iron")
    # calendar and key board
    n.many([(rc(-3.0, 1.9, .5, .66), "paper"), ], .014)
    n.many([(rc(-3.0, 2.12, .5, .2), "red")], .026)
    s(top, (0, H + .02, .2), (0, 2.95, .2), .04, "iron")
    s(top, (0, H, ZF), (0, H, ZB), .1, "iron")
    c(top, .26, .16, (0, 2.9, .2), "verdigris_d", 8, r2=.07)
    c(group(r, "Deco_Roof_Lamp"), .15, .05, (0, 2.8, .2), "glow_window", 8)
    # collision
    col(r, "Wall_N", (8, 3.3, .3), (0, 1.65, ZB))
    col(r, "Wall_E", (.3, 3.3, 5.4), (X, 1.65, 0))
    col(r, "Wall_W", (.3, 3.3, 5.4), (-X, 1.65, 0))
    for e in (-1, 1):
        col(r, "Wall_S", (1.6, 3.3, .3), (e * 3.2, 1.65, ZF))
    col(r, "Board", (2.0, 2.2, .5), (2.2, 1.1, 2.32))
    col(r, "Bench", (.9, 1.0, 2.2), (3.25, .5, .1))
    col(r, "Crates", (1.05, 1.4, 1.7), (-3.05, .7, 1.4))
    col(r, "Crate", (.8, .6, .9), (-3.2, .3, -.3))
    col(r, "Bed", (1.95, .56, .8), (-1.35, .28, 2.02))
    NOTES["Town_TunnelRoom"] = "Stands on the platform (y = 0), opening of 4.6 m to the track (-z). Free floor x -2.5..2.7, z -2.4..1.5."
