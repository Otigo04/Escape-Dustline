"""Kestrel Quarry: everything that stands around between the machines.

Blasting gear, the ropeway's little brothers, the bathing spot of the workers and Jonas' stone. Seen from (-x, -z) and 50
degrees above. Lamps the game switches are meshes of their own (Light_*), moving parts hang below Anim_*.
"""
import math
import random

from quarry import buildings as _b
from quarry.buildings import *  # noqa: F401,F403
from quarry.kit import PROPS

PROPS.clear()          # the buildings registered themselves on import, this module only makes its own models
prop_ = _b.building    # with the coplanar faces moved apart
_from = _b._from


def dust(r, x, z, rad, seed, y=.012, key="stone_l", n=9, sx=1.0):
    """Thin chalk on the ground around a foot, ends without spikes."""
    return splat(r, x, z, rad, key, y, seed, n, sx)


def recentre(r):
    """Origin in the middle of the footprint, collision included."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    cx, cy = ((min(p[i] for p in pts) + max(p[i] for p in pts)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= cx
        o.location.y -= cy


def cartridge(r, p0, p1, rad, key="powder", band="fuse"):
    """A stick of dynamite with its paper band."""
    p0, p1 = Vector(p0), Vector(p1)
    log(r, tuple(p0), tuple(p1), rad, key + " " + key + "_d", 7)
    d = p1 - p0
    log(r, tuple(p0 + d * .4), tuple(p0 + d * .6), rad * 1.12, band, 7)


# ================================================================ blasting

@prop_("Quarry_BlastBox", (.77, 1.1, .74), 620, own_check=lift("Anim_Plunger", 0, -.2))
def blast_box(r):
    """Push down, count, stand clear."""
    lamp = group(r, "Light_Ready")
    b(r, (.74, .1, .62), (0, .05, 0), "wood_d wood wood_l", bevel=0)
    b(r, (.6, .56, .48), (0, .37, 0), "powder_d powder powder", bevel=.03)
    for e in (-1, 1):
        for q in (-1, 1):
            bx(r, (.07, .6, .07), (e * .29, .38, q * .23), "yellow_d")
    b(r, (.68, .07, .56), (0, .68, 0), "yellow_d yellow yellow_l", bevel=0)
    # collar: the plunger slides through a black sleeve
    c(r, .1, .1, (0, .74, 0), "black", 8)
    p = pivot(r, "Anim_Plunger", (0, .78, 0))
    axle(c(p, .035, .5, (0, 0, 0), "steel_l", 6))
    c(p, .045, .62, (0, .27, 0), "red", 7, "x")
    for e in (-1, 1):
        c(p, .06, .1, (e * .3, .27, 0), "black", 7, "x")
    # front: diamond, terminals, lamp
    warnsign(r, (0, .36, -.24), (0, 0, -1), .26)
    text(r, "FIRE", (-.3, .38, 0), (-1, 0, 0), .06, "fuse", .24)
    for e in (-1, 1):
        c(r, .035, .07, (e * .2, .735, -.17), "vein", 6)
    c(r, .06, .04, (0, .72, -.19), "steel_d", 8)
    rev(lamp, [(.73, .05), (.79, .045), (.82, .02)], (0, 0, -.19), "glow_green", 8)
    # two wires run off, a coil beside the box
    for e, k in ((-1, "red"), (1, "yellow")):
        tube(r, [(e * .2, .76, -.17), (e * .2 + .02, .72, -.3), (e * .16 + .04, .3, -.34), (e * .12 + .1, .03, -.36), (.3, .02, -.38 + .03 * e)], .014, k, 4)
    hoop(r, .1, .025, (.28, .035, -.27), "red", 9, 4)
    col(r, "Box", (.7, 1.0, .6), (0, .5, 0))
    NOTES["Quarry_BlastBox"] = "Anim_Plunger at (0, 0.78, 0) goes down by up to 0.2 m. Light_Ready: green lamp on the front edge."


@prop_("Quarry_Siren", (1.3, 5, 1.3), 760)
def siren(r):
    """Four horns on a mast. When it howls, it is already late."""
    lamp = group(r, "Light_Siren")
    b(r, (.9, .3, .9), (0, .15, 0), "concrete_d concrete stone_l", bevel=.05)
    c(r, .11, 4.2, (0, 2.3, 0), "yellow", 8)
    for y in (.75, 1.35):
        c(r, .118, .3, (0, y, 0), "black", 8)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .4
        s(r, (math.cos(a) * .36, .25, math.sin(a) * .36), (math.cos(a) * .08, 1.0, math.sin(a) * .08), .06, "steel_d")
    # cabinet with the crank
    b(r, (.42, .62, .26), (0, 1.95, -.2), "steel_d steel steel_l", bevel=0)
    warnsign(r, (0, 2.02, -.33), (0, 0, -1), .16)
    c(r, .035, .16, (-.26, 1.85, -.2), "steel_l", 6, "x")
    s(r, (-.32, 1.85, -.2), (-.32, 1.68, -.2), .035, "red")
    # crosshead and the horns
    b(r, (.34, .34, .34), (0, 4.24, 0), "red_d red red_l", bevel=0)
    for i in range(4):
        a = i * 90
        g = bev.grp("set", r, (0, 4.24, 0), rot_y=a + 45)
        rev(g, [(.1, .07), (.34, .1), (.52, .19), (.62, .3), (.6, .24), (.4, .09)], (0, 0, 0), "red red_d", 9, tone=lambda k, j: 1 if k > 2 else 0, axis="y", rot=(-90, 0, 0))
    c(r, .16, .12, (0, 4.46, 0), "steel_d", 8)
    rev(lamp, [(4.5, .13), (4.74, .125), (4.86, .06)], (0, 0, 0), "glow_red", 9)
    c(r, .1, .05, (0, 4.875, 0), "steel_d", 8)
    c(r, .02, .13, (0, 4.94, 0), "steel_d", 5)
    tube(r, [(.12, 4.1, 0), (.15, 3.2, .02), (.13, 2.3, -.1), (.2, 1.9, -.2)], .022, "black", 4)
    col(r, "Mast", (.5, 4, .5), (0, 2, 0))
    NOTES["Quarry_Siren"] = "Light_Siren on top at y 4.7. The mast is slim, the foot 0.9 x 0.9."


@prop_("Quarry_BlastSign", (1.35, 2, .6), 420)
def blast_sign(r):
    """The times are crossed out, one after the other."""
    for e in (-1, 1):
        log(r, (e * .5, 0, .02), (e * .5, 1.92, 0), .055, "wood_d wood_l", 6)
        for q in (-1, 1):
            s(r, (e * .5, .55, 0), (e * .5, .02, q * .27), .06, "wood_d")
    b(r, (1.3, 1.02, .07), (0, 1.38, -.06), "yellow_d yellow yellow_l", bevel=0)
    b(r, (1.34, .06, .16), (0, 1.92, -.04), "wood_d wood wood_l", bevel=0)
    F = (0, 0, -1)
    art(r, (0, 1.38, -.095), F, [rc(0, 0, 1.18, .9)], "white")
    art(r, (0, 1.72, -.095), F, [rc(0, 0, 1.18, .22)], "powder", .026)
    text(r, "BLASTING", (0, 1.72, -.095), F, .092, "white", .24, .039)
    for i, w in enumerate(("0700", "1100")):
        text(r, w, (.22, 1.45 - i * .24, -.095), F, .092, "black", .22, .026)
        art(r, (.22, 1.45 - i * .24, -.095), F, [bar(-.3, -.03, .3, .04, .03)], "red", .042)
    text(r, "NOW", (.22, .99 + .01, -.095), F, .092, "red", .26, .026)
    # a man who runs
    P = [dsc(-.36, 1.55, .055, 7), bar(-.38, 1.47, -.42, 1.26, .08), bar(-.42, 1.27, -.3, 1.16, .055), bar(-.3, 1.17, -.34, 1.03, .05), bar(-.42, 1.27, -.5, 1.13, .055),
         bar(-.5, 1.13, -.57, 1.15, .045), bar(-.39, 1.44, -.27, 1.38, .04), bar(-.27, 1.38, -.22, 1.45, .04), bar(-.39, 1.44, -.5, 1.4, .04)]
    art(r, (0, 0, -.095), F, P, "black", .026)
    lumps(r, [(-.35, 0, -.16), (.36, 0, .16)], "stone stone_d", 3, (.12, .2))
    col(r, "Sign", (1.3, 1.9, .3), (0, .95, 0))


@prop_("Quarry_Charge", (.9, .72, .39), 520)
def charge(r):
    """Seven sticks in a drill hole. Back at z 0.15 on the wall, face to -z."""
    lamp = group(r, "Light_Charge")
    # sawn patch of rock with the hole behind the bundle
    prismz(r, [(-.42, .12), (-.3, .02), (.24, 0), (.44, .16), (.42, .52), (.26, .7), (-.24, .72), (-.45, .5)], .06, .15, "stone_d stone_s", lambda i: i % 2)
    sticks = [(0, 0), (-.116, 0), (.116, 0), (-.058, .19), (.058, .19), (-.058, -.19), (.058, -.19)]
    for x, d in sticks:
        cartridge(r, (x, .14, -.03 - d * .55 + (.02 if d > 0 else 0)), (x, .56, -.03 - d * .55 + (.02 if d > 0 else 0)), .05)
    for y in (.2, .5):
        bx(r, (.36, .035, .2), (0, y, -.02), "black")
    # clock work: box, lamp, two wires
    b(r, (.24, .17, .07), (0, .355, -.145), "steel_d steel steel_l", bevel=0)
    art(r, (.04, .36, -.18), (0, 0, -1), [rc(0, 0, .11, .07)], "black")
    c(r, .045, .02, (-.065, .37, -.185), "black", 8, "z")
    rev(lamp, [(0, .036), (.03, .034), (.05, .015)], (-.065, .37, -.19), "glow_red", 8, rot=(-90, 0, 0))
    tube(r, [(.08, .44, -.15), (.14, .6, -.12), (.05, .66, -.02), (.0, .56, -.04)], .013, "yellow", 4)
    tube(r, [(-.08, .44, -.15), (-.2, .56, -.12), (-.34, .4, -.0), (-.36, .2, .05)], .013, "red", 4)
    # chalk marks of the powderman
    art(r, (.32, .42, .06), (0, 0, -1), [bar(-.05, -.05, .05, .05, .022), bar(-.05, .05, .05, -.05, .022)], "chalk", .02)
    NOTES["Quarry_Charge"] = "Mount it with its back (z +0.15) on the wall, front -z. No collision. Light_Charge: red lamp."


def band(r, y0, y1, r0, r1, key, n):
    """Iron hoop around something round: only its outside."""
    v = [polar(q, 2 * math.pi * i / n, y) for y, q in ((y0, r0), (y1, r1)) for i in range(n)]
    return shell_(r, v, [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)], key)


def shell_(r, v, f, key):
    """Open mesh whose faces look away from its middle."""
    mid = sum((Vector(p) for p in v), Vector()) / len(v)
    return skin(r, [([v[i] for i in q], key, tuple(sum((Vector(v[i]) for i in q), Vector()) / len(q) - mid)) for q in f], held=True)


def keg(r, at, rot=None, yaw=0.0, k=1.0, mark=True, n=10, key="powder powder_d", hoops=(.1, .3, .7, .9)):
    """Powder keg, 0.95 high, belly 0.33."""
    p = bev.grp("set", r, at, rot=rot, rot_y=yaw)
    H = .95 * k
    prof = [(0, .25), (.16, .3), (.5, .335), (.84, .3), (1, .25)]
    rev(p, [(y * H, q * k) for y, q in prof], (0, 0, 0), key, n, tone=lambda j, i: 1 if i % 3 == 0 else 0)
    at = lambda y: next(q0 + (q1 - q0) * (y - a) / (e - a) for (a, q0), (e, q1) in zip(prof, prof[1:]) if a <= y <= e)
    for y in hoops:
        band(p, (y - .028) * H, (y + .028) * H, (at(y - .028) + .014) * k, (at(y + .028) + .014) * k, "steel_d", n)
    c(p, .235 * k, .03, (0, H - .002, 0), "wood_l", n)
    if mark:
        a = math.pi / n
        d = .325 * k * math.cos(a)
        for yy in (0, 90):
            q = bev.grp("set", p, (0, H * .5, 0), rot_y=yy + 180 / n * (1 if n % 4 == 2 and yy == 0 else 0))
            art(q, (0, 0, -.338 * k), (0, 0, -1), [[(0, -.15 * k), (.13 * k, 0), (0, .15 * k), (-.13 * k, 0)]], "fuse", .012)
            art(q, (0, 0, -.338 * k), (0, 0, -1), flame(0, 0, .14 * k), "black", .024)
    return p


@prop_("Quarry_PowderKeg", (.74, 1.09, .74), 460)
def powder_keg(r):
    """Shoot it from far away."""
    keg(r, (0, 0, 0))
    c(r, .05, .06, (.07, .97, -.04), "black", 6)
    tube(r, [(.07, .97, -.04), (.08, 1.04, -.05), (.14, 1.07, -.08), (.2, 1.04, -.14), (.23, .98, -.18)], .02, "fuse", 4)
    dust(r, .04, -.02, .37, 3, key="steel_d", n=12)
    col(r, "Keg", (.66, 1.0, .66), (0, .5, 0))


HOOPS2 = (.24, .76)


@prop_("Quarry_KegStack", (2.42, 1.7, 1.68), 1550)
def keg_stack(r):
    """Five kegs on a pallet, one is on its way out."""
    for z in (-.42, .02, .46):
        bx(r, (1.55, .09, .12), (-.32, .055, z), "wood_d")
    for i in range(5):
        b(r, (.27, .05, 1.1), (-.96 + i * .32, .125, .02), "wood_d wood wood_l", bevel=0)
    for i, (x, z) in enumerate(((-.72, -.28), (-.02, -.26), (-.7, .4), (.0, .42))):
        keg(r, (x, .15, z), yaw=20 * i, k=.78, mark=i < 2, n=8, hoops=HOOPS2)
    for z in (-.12, .2):
        b(r, (1.3, .05, .22), (-.36, .912, z), "wood_d wood wood_l", bevel=0)
    keg(r, (-.4, .934, .04), yaw=15, k=.78, n=8, hoops=HOOPS2)
    p = keg(r, (.45, .3, -.45), rot=(0, 24, -90), k=.88, n=8, mark=False, hoops=HOOPS2)
    for z in (-.75, -.2):
        bx(r, (.16, .1, .1), (.62, .05, z), "wood_d", rot_y=20)
    for i in range(2):                                                            # what trickled out
        splat(r, .98 - .1 * i, -.36 + .04 * i, .26 - .12 * i, "black" if i else "steel_d", .012 + .014 * i, 4 + i)
    col(r, "Pallet", (1.6, 1.4, 1.4), (-.36, .7, .05))
    col(r, "Keg", (.95, .6, .75), (.78, .3, -.4))
    recentre(r)


@prop_("Quarry_DynamiteCrate", (1.2, .6, .95), 620)
def dynamite_crate(r):
    """The lid says THIS SIDE UP, underneath."""
    W, D, H = .86, .56, .46
    X = -.12
    for e in (-1, 1):
        b(r, (W, H, .05), (X, H / 2 + .02, e * D / 2), "wood_d wood wood_l", bevel=0)
        b(r, (.05, H, D), (X + e * W / 2, H / 2 + .02, 0), "wood_d wood wood_l", bevel=0)
        for q in (-1, 1):
            bx(r, (.08, H + .03, .05), (X + e * (W / 2 - .05), H / 2 + .02, q * (D / 2 + .035)), "wood_d")
    bx(r, (W, .05, D), (X, .06, 0), "wood_d")
    bx(r, (W - .04, .06, D - .04), (X, .26, 0), "straw")
    warnsign(r, (X, .26, -D / 2 - .025), (0, 0, -1), .24)
    g = random.Random(2)
    for i in range(7):
        x = X - .33 + i * .11
        if i == 5:
            continue
        cartridge(r, (x, .33 + g.uniform(0, .02), -.21), (x + g.uniform(-.02, .02), .33 + g.uniform(0, .03), .2), .048)
    cartridge(r, (X - .25, .425, -.12), (X + .1, .425, .1), .048)
    # lid leans on the side, a stick lies on it
    b(r, (.05, .62, .9), (.44, .3, 0), "wood_d wood wood_l", bevel=0, rot=(0, 0, 24))
    for z in (-.3, .3):
        bx(r, (.05, .56, .08), (.478, .32, z), "wood_d", rot=(0, 0, 24))
    cartridge(r, (-.52, .05, -.42), (-.2, .05, -.44), .05)
    tube(r, [(-.2, .05, -.44), (-.1, .06, -.43), (-.02, .02, -.4), (.1, .02, -.43)], .012, "fuse", 3)
    col(r, "Crate", (1.0, .5, .7), (-.08, .25, 0))


@prop_("Quarry_BlastMats", (2.6, 1.08, 1.82), 1500)
def blast_mats(r):
    """Mats of old tyres: they keep the stones down. One is rolled up."""
    g = random.Random(3)
    for j in range(3):
        w, d, y, a = 2.1 - .1 * j, 1.6 - .08 * j, .02 + .112 * j, g.uniform(-4, 4)
        p = bev.grp("set", r, (-.22 + g.uniform(-.05, .05), y, -.02), rot_y=a)
        b(p, (w, .12, d), (0, .06, 0), "tire rubber rubber", bevel=0)
        if j == 2:
            nx, nz = 7, 5
            for i in range(nx):
                for k in range(nz):
                    if (i + k) % 2:
                        bx(p, (w / nx * .9, .05, d / nz * .74), (-w / 2 + w * (i + .5) / nx, .13, -d / 2 + d * (k + .5) / nz), "steel_d" if g.random() < .3 else "tire")
        for e in (-1, 1):
            for i in range(3):
                bx(p, (.05, .07, .12), (-w / 2 + .3 + i * (w - .6) / 2, .06, e * (d / 2 + .02)), "steel")
    # the roll with its chains on top
    n, pts = 17, []
    for i in range(n + 1):
        a = i / n * 2 * math.pi * 1.9
        q = .33 - .115 * i / n * 1.9
        pts.append((-.25 + math.cos(a) * q, .73 + math.sin(a) * q))
    v = [(x, y, z) for z in (-.72, .66) for x, y in pts]
    inn = [(-.25 + (x + .25) * .8, .73 + (y - .73) * .8) for x, y in pts]
    v += [(x, y, z) for z in (-.72, .66) for x, y in inn]
    m0, f = n + 1, []
    for i in range(n):
        f += [[i, i + 1, m0 + i + 1, m0 + i], [2 * m0 + i, 3 * m0 + i, 3 * m0 + i + 1, 2 * m0 + i + 1], [i, 2 * m0 + i, 2 * m0 + i + 1, i + 1], [m0 + i, m0 + i + 1, 3 * m0 + i + 1, 3 * m0 + i]]
    f += [[0, m0, 3 * m0, 2 * m0], [n, 2 * m0 + n, 3 * m0 + n, m0 + n]]
    _from(mesh(r, v, f, "tire rubber", [(k // 4 // 2) % 2 for k in range(len(f))]))
    for z in (-.42, .36):
        hoop(r, .345, .025, (-.25, .72, z), "yellow", 12, 4, "z")
    for q in (-.7, -.05):                                                          # wedges
        bx(r, (.2, .14, .5), (q + (.02 if q < -.3 else .16), .42, -.1), "wood_l")
    # hook chain lies ready
    for i in range(6):
        hoop(r, .06, .016, (1.05 + .05 * (i % 2), .025, -.62 + i * .1), "steel_l", 6, 3)
    col(r, "Mats", (2.2, .9, 1.7), (-.22, .45, 0))


# ================================================================ the bathing spot

@prop_("Quarry_Jetty", (3.06, 1.15, 7.1), 1200)
def jetty(r):
    """Built from what a quarry throws away. Shore at -z, water at +z; the deck is the Floor and lies flush."""
    g = random.Random(5)
    fl = group(r, "Floor")
    n = 19
    for i in range(n):
        z = -3.32 + i * 6.64 / (n - 1)
        if i in (12,):
            continue
        bx(fl, (2.3 + g.uniform(-.12, .06), .07, .32), (g.uniform(-.05, .05), .0, z), ("wood", "wood_l", "wood", "wood_d")[g.randrange(4)], rot_y=g.uniform(-1.6, 1.6))
    flat(fl, [(rect(-1.0, 1.0, -3.32 + 12 * 6.64 / 18 - .17, -3.32 + 12 * 6.64 / 18 + .17), "water_d")], .004)
    for e in (-1, 1):
        for i, z in enumerate((-3.1, -.6, 1.6, 3.2)):
            h = (.55, .5, .62, 1.15)[i]
            log(r, (e * 1.27, 0, z), (e * 1.27 + g.uniform(-.03, .03), h, z), .11, "wood_d wood_l", 7)
    for i, (z0, z1, h0, h1) in enumerate(((-3.1, -.6, .5, .45), (-.6, 1.6, .45, .56), (1.6, 3.2, .56, .75))):
        rope(r, sag((-1.27, h0, z0), (-1.27, h1, z1), .14, 5), .035, "fuse")
    # life ring of a tractor tube on the last post
    hoop(r, .3, .075, (-1.44, .62, 3.2), "white", 12, 5, "x")
    for i in range(4):
        a = i * math.pi / 2 + .4
        bx(r, (.17, .18, .17), (-1.44, .62 + math.sin(a) * .3, 3.2 + math.cos(a) * .3), "red", rot=(-math.degrees(a), 0, 0))
    # ladder into the water at the head
    for e in (-1, 1):
        tube(r, [(1.12 + 0, .02, 2.0 + e * .24), (1.2, .62, 2.0 + e * .24), (1.42, .62, 2.0 + e * .24), (1.5, .0, 2.0 + e * .24)], .03, "steel_l", 5)
    for y in (.12, .36):
        s(r, (1.49 - y * .13, y, 1.76), (1.49 - y * .13, y, 2.24), .035, "steel_l")
    # shoes and a towel: somebody is swimming, or was
    bx(r, (.12, .07, .28), (-.6, .055, 2.6), "leather", rot_y=12)
    bx(r, (.12, .07, .28), (-.42, .055, 2.55), "leather", rot_y=-8)
    b(r, (.5, .06, .34), (.35, .06, 2.5), "red_l white white", bevel=0, rot_y=20)
    b(r, (.5, .03, .1), (.35, .1, 2.5), "red", bevel=0, rot_y=20)
    helmet(r, (-.7, .03, 1.95), "yellow", 40, 1.1)
    for e in (-1, 1):
        for z0, z1 in ((-3.1, -.6), (-.6, 1.6), (1.6, 3.2)):
            if e < 0:
                col(r, "Rail", (.18, .9, z1 - z0), (e * 1.3, .45, (z0 + z1) / 2))
        col(r, "Post", (.24, 1, .24), (e * 1.27, .5, 3.2))
    NOTES["Quarry_Jetty"] = "Along z, shore end -z, head +z. Deck 2.3 m wide, top at 0.035 m, walkable. Rope rail on -x, bathing ladder at (1.4, 0, 2.0)."


def deckchair(r, x, z, yaw, stripe, k=1.0):
    """Sling chair, its foot end at -z of the turned group."""
    p = bev.grp("set", r, (x, 0, z), rot_y=yaw)
    for e in (-1, 1):
        X = e * .34
        s(p, (X, .03, -.62), (X, 1.0, .5), .055, "wood_l")
        s(p, (X * .86, .03, .55), (X * .86, .62, -.5), .055, "wood")
        s(p, (X * 1.14, .52, -.12), (X * 1.14, .03, .62), .045, "wood")
    for y, zz, w in ((1.0, .5, .74), (.6, -.48, .66), (.05, -.6, .74), (.05, .56, .8)):
        s(p, (-w / 2, y, zz), (w / 2, y, zz), .05, "wood_l")
    prof = [(1.0, .5), (.72, .3), (.45, .08), (.36, -.12), (.42, -.32), (.6, -.48)]
    X = [-.28, -.17, -.06, .06, .17, .28]
    cloth(p, [[(x_, y, zz) for y, zz in prof] for x_ in X], stripe + " white", lambda i, j: i % 2, .03)
    return p


@prop_("Quarry_Deckchairs", (2.96, 1.03, 1.54), 1250)
def deckchairs(r):
    """Two chairs and a crate with two bottles. Only one has been opened."""
    deckchair(r, -1.0, .08, 14, "red")
    deckchair(r, .98, .1, -10, "blue")
    b(r, (.46, .34, .4), (.02, .17, .1), "wood_d wood wood_l", bevel=0, rot_y=8)
    for i, (x, z) in enumerate(((-.1, .18), (.12, .02))):
        rev(r, [(.33, .045), (.47, .045), (.52, .02), (.58, .02)], (x, 0, z), "pine", 7)
        c(r, .024, .02, (x, .585, z), "vein", 6) if i else None
    bx(r, (.09, .02, .05), (.02, .347, .2), "vein", rot_y=30)
    b(r, (.38, .16, .24), (-.98, .5, .02), "stone_l white white", bevel=0, rot=(28, 14, 0))       # a book, face down
    helmet(r, (.35, 0, -.45), "yellow", 200, 1.1)
    for e in (-1, 1):
        col(r, "Chair", (.8, .8, 1.2), (e * .99, .4, .08), -12 * e)


@prop_("Quarry_Parasol", (2.48, 2.52, 2.37), 520, centre=False)
def parasol(r):
    """An umbrella in a truck wheel full of stones."""
    tyre(r, (0, .16, 0), .42, .3, "y", 11, lugs=False)
    c(r, .25, .2, (0, .12, 0), "stone_l", 9)
    lumps(r, [(.14, .2, .1), (-.12, .2, .12), (.02, .2, -.15)], "stone stone_d", 3, (.1, .16))
    T = 7                                                                         # degrees it leans to the sun
    p = bev.grp("set", r, (0, .1, 0), rot=(T * .5, 0, -T))
    c(p, .035, 2.4, (0, 1.2, 0), "wood_l", 6)
    n, R = 10, 1.24
    ring = lambda q, y, off=0: [(math.cos(2 * math.pi * i / n) * q, y, math.sin(2 * math.pi * i / n) * q) for i in range(n)]
    outer, mid, tip = ring(R, 1.82), ring(R * .55, 2.18), (0, 2.34, 0)
    low = ring(R * 1.0, 1.68)
    v = outer + mid + low + [tip, (0, 2.24, 0)] + ring(R * .98, 1.79)
    f, t = [], []
    for i in range(n):
        j = (i + 1) % n
        k = i % 2
        f += [[i, j, n + j, n + i], [n + i, n + j, 3 * n], [2 * n + i, 2 * n + j, j, i], [3 * n + 2 + j, 3 * n + 2 + i, 3 * n + 1], [2 * n + j, 2 * n + i, 3 * n + 2 + i, 3 * n + 2 + j]]
        t += [k, k, k, 2, 2]
    _from(mesh(p, v, f, "red cream red_d", t))
    c(p, .05, .12, (0, 2.38, 0), "wood_d", 6)
    for i in range(0, n, 2):
        a = 2 * math.pi * i / n
        s(p, (0, 1.85, 0), (math.cos(a) * R * .55, 2.1, math.sin(a) * R * .55), .02, "steel_d")
    col(r, "Foot", (.8, .5, .8), (0, .25, 0))
    NOTES["Quarry_Parasol"] = "Only the foot is solid, the canopy starts at 1.6 m."


@prop_("Quarry_RowBoat", (1.43, .74, 3.4), 900)
def row_boat(r):
    """The good ship GOOSE. Origin on the keel; the waterline is at 0.18 m."""
    st = [(-1.72, .0, .3, .7), (-1.35, .34, .1, .6), (-.6, .62, .03, .52), (.3, .68, .02, .5), (1.1, .6, .04, .54), (1.62, .44, .1, .6)]      # z, half width, keel, gunwale
    v, f, t = [], [], []
    for z, w, k, g_ in st:
        w = max(w, .03)
        v += [(-w, g_, z), (-w * .72, k + (g_ - k) * .4, z), (-w * .3, k, z), (w * .3, k, z), (w * .72, k + (g_ - k) * .4, z), (w, g_, z)]
    N = len(st)
    off = len(v)
    v += [(x * .88, y + (.0 if i % 6 in (0, 5) else .055), z * .97) for i, (x, y, z) in enumerate(v)]
    for a in range(N - 1):
        for i in range(5):
            q = [a * 6 + i, a * 6 + i + 1, (a + 1) * 6 + i + 1, (a + 1) * 6 + i]
            f += [q, [off + k_ for k_ in q[::-1]]]
            t += [(1 if i in (0, 4) else 0), 2]
        for i in (0, 5):
            f.append([a * 6 + i, (a + 1) * 6 + i, off + (a + 1) * 6 + i, off + a * 6 + i])
            t.append(1)
    for a in (0, N - 1):
        f += [[a * 6 + i for i in range(6)], [off + a * 6 + i for i in range(6)][::-1]]
        t += [1, 2]
        f.append([a * 6, a * 6 + 5, off + a * 6 + 5, off + a * 6])
        t.append(1)
    _from(mesh(r, v, f, "blue_d blue wood_l", t))
    for e in (-1, 1):
        for a in range(N - 1):
            p, q = st[a], st[a + 1]
            s(r, (e * max(p[1], .03), p[3] + .01, p[0]), (e * q[1], q[3] + .01, q[0]), .07, "white", .06)
    s(r, (-.44, .61, 1.62), (.44, .61, 1.62), .07, "white", .06)
    for z, w in ((-.75, 1.04), (.25, 1.2), (1.15, 1.0)):
        b(r, (w, .05, .26), (0, .37, z), "wood_d wood wood_l", bevel=0)
    # oars inside, one patched with a road sign
    for e, yw in ((-1, 5), (1, -4)):
        s(r, (e * .3, .44, -1.0), (e * .22 , .43, .95), .05, "wood_l")
        b(r, (.17, .03, .5), (e * .21, .435, 1.12), "red" if e < 0 else "wood_l", bevel=0)
    # tin for bailing, rope at the bow
    c(r, .09, .16, (.12, .16, .68), "vein", 8)
    hoop(r, .13, .025, (0, .42, -.75), "fuse", 9, 4)
    text(r, "GOOSE", (-.70, .4, .3), (-1, 0, .02), .1, "white", .22, .01)
    col(r, "Boat", (1.3, .6, 3.2), (0, .3, 0))
    NOTES["Quarry_RowBoat"] = "Bow to -z. On water sink it by 0.18 m."


# ================================================================ yard

@prop_("Quarry_Scale", (4.36, .5, 9.56), 900)
def truck_scale(r):
    """Weighbridge flush with the road: drive over it along z."""
    fl = group(r, "Floor")
    W, L = 3.7, 8.6
    P = []
    for i in range(2):
        for j in range(4):
            P.append((rect(-W / 2 + i * W / 2 + .03, -W / 2 + (i + 1) * W / 2 - .03, -L / 2 + j * L / 4 + .03, -L / 2 + (j + 1) * L / 4 - .03), "steel" if (i + j) % 2 else "steel_l"))
    flat(fl, [(rect(-W / 2, W / 2, -L / 2, L / 2), "steel_d")], .02)
    flat(fl, P, .032)
    for e in (-1, 1):                                                              # tread marks full of chalk
        flat(fl, [(rect(e * 1.2 - .38, e * 1.2 + .38, -L / 2 + .3 + k * 1.05, -L / 2 + 1.15 + k * 1.05), "stone") for k in range(8)], .044)
        flat(fl, [([(e * W / 2, e * -L / 2), (e * -W / 2, e * -L / 2), (e * (-W / 2 + .1), e * (-L / 2 - .48)), (e * (W / 2 - .1), e * (-L / 2 - .48))], "concrete")], .02)
    for e in (-1, 1):
        x = e * (W / 2 + .2)
        b(r, (.26, .2, L + .5), (x, .1, 0), "concrete_d concrete stone_l", bevel=0)
        sd = Side(r, "x", e, x + e * .13)
        for q in (-1, 1):
            c(r, .11, .5, (x, .25, q * (L / 2 + .05)), "yellow", 8)
            c(r, .115, .12, (x, .32, q * (L / 2 + .05)), "black", 8)
        n = 9
        flat(r, [(rect(x - .13, x + .13, -L / 2 + .25 + (i + .15) * (L - .5) / n, -L / 2 + .25 + (i + .65) * (L - .5) / n), "yellow") for i in range(n)], .212)
        col(r, "Curb", (.28, .3, L + .5), (x, .15, 0))
    NOTES["Quarry_Scale"] = "Drive along z. Curbs of 0.2 m left and right are solid, 3.7 m clear."


@prop_("Quarry_Barrier", (4.81, 1.19, .72), 620, own_check=swing("Anim_Arm", "z", 0, 80))
def barrier(r):
    """Boom across 4 m. The weight is a sawn block, naturally."""
    X = -1.95
    b(r, (.56, .16, .72), (X, .08, 0), "concrete_d concrete stone_l", bevel=0)
    for q in (-1, 1):
        b(r, (.28, .95, .1), (X, .6, q * .2), "yellow_d yellow yellow_l", bevel=0)
    warnsign(r, (X, .72, -.25), (0, 0, -1), .15)
    axle(c(r, .06, .56, (X, 1.0, 0), "steel_d", 8, "z"))
    p = pivot(r, "Anim_Arm", (X, 1.0, 0))
    n = 8
    x0, x1 = .24, 4.25
    for i in range(n):
        a0, a1 = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        o = b(p, (a1 - a0, .15, .09), ((a0 + a1) / 2, 0, 0), "red" if i % 2 == 0 else "white", bevel=0)
    axle(b(p, (.8, .12, .12), (-.02, 0, 0), "steel_d", bevel=0))
    b(p, (.36, .42, .24), (-.35, -.02, 0), "stone_d stone stone_l", bevel=0)
    for i, x in enumerate((1.4, 2.4, 3.4)):                                          # hanging rods
        s(p, (x, -.07, 0), (x, -.4, 0), .03, "steel_l")
    s(p, (1.4, -.4, 0), (3.4, -.4, 0), .035, "steel_l")
    c(p, .12, .05, (2.25, 0, -.06), "red", 9, "z")
    art(p, (2.25, 0, -.085), (0, 0, -1), [rc(0, 0, .15, .04)], "white")
    b(r, (.32, .1, .32), (2.12 + .05, .05, 0), "concrete", bevel=0)
    for q in (-1, 1):
        s(r, (2.17, .08, q * .11), (2.17, 1.12, q * .11), .055, "yellow_d")
    s(r, (2.17, .85, -.14), (2.17, .85, .14), .06, "yellow_d")
    col(r, "Stand", (.8, 1.2, .6), (X, .6, 0))
    col(r, "Arm", (4.1, 1.1, .2), (.2, .55, 0))
    NOTES["Quarry_Barrier"] = "Closed as exported. Anim_Arm at (-1.95, 1.0, 0) opens by turning around z up to 80 degrees (arm end +x goes up). Clear 3.9 m. COL_Arm belongs to the arm."


@prop_("Quarry_TireStack", (2.78, 1.69, 2.4), 1400)
def tire_stack(r):
    """Haul truck tyres. Something with yellow eyes would live here, if this were Blackpine."""
    g = random.Random(4)
    for i in range(3):
        tyre(r, (-.55 + g.uniform(-.06, .06), .28 + i * .53, .3 + g.uniform(-.06, .06)), .88, .54, "y", 13)
    p = tyre(r, (.72, .82, -.32), .86, .5, "x", 13, hub=None, rot=(0, 24, 74))
    c(r, .5, .05, (-.55, .3, .3), "stone_l", 10)
    tyre(r, (-.5, .15, -.94), .29, .22, "y", 9, "yellow", lugs=False, rot=(6, 0, 0))
    for x, z, k in ((.52, .72, "grass_d"), (.7, .52, "grass")):
        for i in range(4):
            a = i * 1.7 + x
            cone(r, (x + math.cos(a) * .07, 0, z + math.sin(a) * .07), .045, .34 + .05 * i, k, 3, rot=(math.sin(a) * 18, 0, -math.cos(a) * 18))
    col(r, "Stack", (1.75, 1.6, 1.75), (-.55, .8, .3))
    col(r, "Tyre", (.9, 1.6, 1.6), (.75, .8, -.32), 24)


@prop_("Quarry_FuelTank", (4.0, 2.78, 2.07), 1500)
def fuel_tank(r):
    """Diesel for thirty trucks, honour system for the coffee money."""
    n, R, Y = 12, .85, 1.62
    prof = [(-1.72, .0), (-1.7, .45), (-1.56, .74), (-1.4, .85), (1.4, .85), (1.56, .74), (1.7, .45), (1.72, .0)]
    rev(r, prof, (-.2, Y, .12), "white yellow", n, tone=lambda k, i: 0, axis="x")
    for x in (-1.0, .0, .9):
        rev(r, [(-.06, R - .02), (-.055, R + .025), (.055, R + .025), (.06, R - .02)], (-.2 + x, Y, .12), "steel_d", n, axis="x")
    rev(r, [(-.3, R - .02), (-.29, R + .013), (.24, R + .013), (.25, R - .02)], (-.65, Y, .12), "red", n, axis="x")
    for x in (-1.2, .85):                                                          # cradles
        prism(r, [(-.75, 0), (.98, 0), (.74, .95), (.5, .84), (.12, .77), (-.28, .84), (-.5, .95)], .13, (x, 0, 0), "steel_d steel steel_l")
        b(r, (.5, .12, 1.95), (x, .06, .12), "concrete", bevel=0)
    # manhole, ladder, rail
    c(r, .26, .14, (-.9, Y + R + .05, .12), "steel_d", 9)
    c(r, .3, .05, (-.9, Y + R + .13, .12), "steel", 9)
    c(r, .05, .3, (.5, Y + R + .12, .12), "steel_d", 6)
    c(r, .1, .06, (.5, Y + R + .28, .12), "red", 7)
    for e in (-1, 1):
        tube(r, [(-1.94, .0, .12 + e * .2), (-1.94, 2.55, .12 + e * .2), (-1.55, 2.7, .12 + e * .2), (-1.3, 2.44, .12 + e * .2)], .028, "yellow", 4)
    for i in range(6):
        s(r, (-1.94, .35 + i * .4, -.08), (-1.94, .35 + i * .4, .32), .035, "yellow")
    # pump with its hose
    b(r, (.56, 1.35, .42), (1.72, .72, -.42), "red_d red red_l", bevel=.03)
    b(r, (.6, .1, .46), (1.72, .06, -.42), "concrete", bevel=0)
    b(r, (.62, .26, .48), (1.72, 1.5, -.42), "white", bevel=0)
    art(r, (1.72, 1.12, -.63), (0, 0, -1), [rc(0, 0, .4, .3)], "white")
    text(r, "07.3", (1.72, 1.12, -.63), (0, 0, -1), .06, "black", .22, .026)
    text(r, "DIESEL", (1.72, 1.5, -.66), (0, 0, -1), .055, "red_d", .24)
    tube(r, [(1.45, .9, -.42), (1.3, .95, -.45), (1.22, .5, -.5), (1.2, .1, -.62), (1.32, .04, -.85), (1.6, .04, -.9), (1.86, .3, -.74), (1.86, .72, -.7)], .035, "black", 5)
    bx(r, (.08, .26, .1), (1.86, .8, -.66), "steel_l")
    tube(r, [(1.4, 1.1, .12), (1.72, 1.1, .12), (1.72, .5, .0), (1.72, .5, -.3)], .05, "steel_d", 5)
    warnsign(r, (.35, 1.62, .12 - R * .966 - .008), (0, 0, -1), .3)
    splat(r, 1.3, -.72, .3, "steel_d", .012, 6)
    c(r, .1, .13, (1.1, .065, -.35), "vein", 7)                                       # the coffee tin
    col(r, "Tank", (3.6, 2.5, 1.8), (-.2, 1.25, .12))
    col(r, "Pump", (.65, 1.65, .5), (1.72, .82, -.42))


@prop_("Quarry_CartTrack_4", (1.5, .16, 4.0), 420)
def cart_track(r):
    """Narrow gauge, 4 m along z, tiles without a seam. Walkable."""
    g = random.Random(4)
    for i in range(6):
        z = -1.667 + i * .6667
        bx(r, (1.42 + g.uniform(-.1, .06), .07, .2), (g.uniform(-.03, .03), .035, z), g.choice(("wood_d", "wood", "wood_d")), rot_y=g.uniform(-3, 3))
        for e in (-1, 1):
            bx(r, (.18, .03, .12), (e * .4, .08, z), "rust_d")
    for e in (-1, 1):
        bx(r, (.09, .03, 4.0), (e * .4, .1, 0), "steel_d")
        bx(r, (.05, .06, 4.0), (e * .4, .13, 0), "steel_l")
    lumps(r, [(.0, 0, -1.3), (-.15, 0, .3), (.15, 0, 1.4), (.62, 0, .7)], "stone stone_d stone_l", 6, (.07, .14))
    NOTES["Quarry_CartTrack_4"] = "Gauge 0.8 m, top of the rail 0.16 m. No collision."


@prop_("Quarry_MineCart", (1.27, 1.41, 2.0), 900)
def mine_cart(r):
    """Tub on the 0.8 m track, wheels stand on 0.16 m rails if you lift it there."""
    for e in (-1, 1):
        bx(r, (.12, .14, 1.7), (e * .27, .38, 0), "wood_d")
        for z in (-.48, .48):
            c(r, .2, .08, (e * .41, .2, z), "steel_d", 10, "x")
            c(r, .23, .03, (e * .35, .23, z), "steel", 9, "x")
            c(r, .07, .12, (e * .43, .2, z), "rust_l", 6, "x")
    for z in (-.48, .48):
        bx(r, (.72, .07, .07), (0, .2, z), "steel_d")
        bx(r, (.6, .1, .14), (0, .3, z), "steel_d")
    for e in (-1, 1):
        bx(r, (.7, .16, .1), (0, .38, e * .86), "steel_d")
        hoop(r, .07, .02, (0, .36, e * .92), "steel_l", 6, 3, "y")
    # tub: V-shaped, open, with a rim
    a, d = [(-.36, -.62), (.36, -.62), (.36, .62), (-.36, .62)], [(-.58, -.8), (.58, -.8), (.58, .8), (-.58, .8)]
    i_, j_ = [(x * .9, z * .93) for x, z in a], [(x * .9, z * .93) for x, z in d]
    v = [(x, .44, z) for x, z in a] + [(x, 1.12, z) for x, z in d] + [(x, 1.12, z) for x, z in j_] + [(x, .52, z) for x, z in i_]
    f = [[k + i, k + (i + 1) % 4, k + 4 + (i + 1) % 4, k + 4 + i] for k in (0, 4, 8) for i in range(4)] + [[0, 1, 2, 3], [12, 13, 14, 15]]
    _from(mesh(r, v, f, "rust rust_l rust_d", [0] * 4 + [1] * 4 + [2] * 6))
    for z in (-.42, 0, .42):
        for e in (-1, 1):
            s(r, (e * .385, .46, z), (e * .6, 1.08, z), .07, "rust_d")
    for e in (-1, 1):
        s(r, (e * .58, 1.12, -.84), (e * .58, 1.12, .84), .08, "steel_d")
        s(r, (-.58, 1.12, e * .8), (.58, 1.12, e * .8), .08, "steel_d")
    # load: pale stone with one honest piece of gold
    heap(r, .72, .42, "stone_d stone stone_l", 9, 9, 3, (0, .92, 0), .74, 1.05)
    lumps(r, [(.2, 1.14, .32), (-.25, 1.12, .1), (.1, 1.16, -.4)], "stone stone_l stone_d", 7, (.2, .28))
    bx(r, (.2, .16, .18), (-.16, 1.3, -.2), "vein", rot=(20, 30, 10), taper=.7)
    text(r, "12", (-.5, .8, 0), (-1, -.32, 0), .16, "fuse", .24, .022)
    col(r, "Cart", (1.2, 1.2, 1.75), (0, .6, 0))
    NOTES["Quarry_MineCart"] = "Runs along z. On Quarry_CartTrack_4 put it at y +0.16."


@prop_("Quarry_BeerTable", (2.2, .98, 1.84), 800)
def beer_table(r):
    """Folding table, two benches, half a game of dominoes."""
    b(r, (2.2, .06, .66), (0, .76, 0), "vein yellow yellow_l", bevel=0)
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (e * .8, .74, q * .22), (e * .8, .02, q * .28), .05, "pine_d")
        s(r, (e * .8, .3, -.26), (e * .8, .3, .26), .04, "pine_d")
        z = e * .72
        b(r, (2.2, .05, .27), (0, .47, z), "vein yellow yellow_l", bevel=0)
        for x in (-.8, .8):
            for q in (-1, 1):
                s(r, (x, .46, z + q * .08), (x, .02, z + q * .13), .045, "pine_d")
    for x, z in ((-.75, -.18), (-.35, .2), (.65, .16)):                               # beer mugs with foam
        c(r, .065, .15, (x, .865, z), "vein", 7)
        c(r, .07, .04, (x, .955, z), "white", 7)
        bx(r, (.05, .09, .03), (x + .075, .86, z), "white")
    g = random.Random(2)
    x, z = -.1, -.08
    for i in range(6):
        bx(r, (.1, .02, .05), (x, .8, z), "white", rot_y=90 * (i % 2) + g.uniform(-6, 6))
        x, z = x + .085, z + (.05 if i % 2 else -.03)
    c(r, .13, .02, (.78, .8, -.12), "white", 8)
    b(r, (.16, .06, .08), (.78, .84, -.12), "leather", bevel=0, rot_y=20)
    helmet(r, (.6, .495, -.72), "red", 30, 1.1)
    c(r, .045, .16, (-1.0, .87, .1), "pine", 6)
    col(r, "Table", (2.2, .85, 1.75), (0, .42, 0))


@prop_("Quarry_LightTower", (1.97, 5.35, 1.8), 1100)
def light_tower(r):
    """Flood lights for the night shift. There has not been one since."""
    lamp = group(r, "Light_Flood")
    b(r, (1.0, .7, 1.5), (0, .72, .05), "yellow_d yellow yellow_l", bevel=.06)
    b(r, (1.06, .06, 1.56), (0, 1.09, .05), "yellow_d yellow_l stone_l", bevel=0)
    for i in range(5):
        bx(r, (.02, .05, .7), (-.505, .56 + i * .09, .2), "black")
    art(r, (0, .75, -.7), (0, 0, -1), [rc(-.18, 0, .36, .34)], "steel_d")
    text(r, "K7", (.25, .76, -.7), (0, 0, -1), .14, "black", .24)
    for e in (-1, 1):
        c(r, .3, .18, (e * .6, .3, .1), "tire", 11, "x")
        c(r, .15, .21, (e * .6, .3, .1), "steel_l", 7, "x")
        bx(r, (.1, .3, .12), (e * .48, .42, .1), "steel_d")
        for z in (-.62, .72):                                                       # stabilisers
            s(r, (e * .4, .5, z * .8), (e * .85, .42, z), .08, "steel_d")
            s(r, (e * .85, .46, z), (e * .85, .04, z), .06, "steel_l")
            c(r, .14, .05, (e * .85, .03, z), "steel_d", 7)
    s(r, (0, .45, -.7), (0, .4, -.95), .09, "steel_d")
    # telescopic mast
    c(r, .1, 2.0, (0, 2.0, .25), "steel", 8)
    c(r, .075, 1.6, (0, 3.6, .25), "steel_l", 8)
    c(r, .12, .1, (0, 2.98, .25), "steel_d", 8)
    bx(r, (1.7, .1, .1), (0, 4.4, .25), "steel_d")
    bx(r, (1.4, .1, .1), (0, 5.0, .25), "steel_d")
    bx(r, (.1, .72, .1), (0, 4.7, .25), "steel_d")
    for x, y in ((-.55, 4.45), (.55, 4.45), (-.45, 5.05), (.45, 5.05)):
        g = bev.grp("set", r, (x, y, .16), rot=(6, 0, 0))                           # faces -z
        b(g, (.6, .46, .16), (0, .06, 0), "steel_d", bevel=0)
        gl = bev.grp("set", lamp, (x, y, .16), rot=(6, 0, 0))
        bx(gl, (.5, .36, .05), (0, .06, -.075), "glow_white")
    tube(r, [(.12, 4.4, .3), (.2, 3.4, .36), (.14, 2.2, .34), (.25, 1.1, .4)], .02, "black", 4)
    col(r, "Trailer", (1.3, 1.2, 1.7), (0, .6, .05))
    NOTES["Quarry_LightTower"] = "The four flood lights (Light_Flood) look to -z."


@prop_("Quarry_ToolRack", (2.3, 1.95, .8), 900)
def tool_rack(r):
    """Hammers of the stonemasons, sorted by who is still angry about them."""
    for e in (-1, 1):
        for q in (-1, 1):
            s(r, (e * 1.05, 0, q * .32), (e * 1.05, 1.72, q * .05), .09, "wood_d")
        s(r, (e * 1.05, .45, -.26), (e * 1.05, .45, .26), .07, "wood_d")
    s(r, (-1.12, 1.7, 0), (1.12, 1.7, 0), .11, "wood")
    s(r, (-1.08, .5, -.2), (1.08, .5, -.2), .07, "wood")
    b(r, (2.3, .05, .42), (0, 1.86, 0), "wood_d wood wood_l", bevel=0, rot=(-14, 0, 0))
    for e in (-1, 1):
        bx(r, (.07, .16, .07), (e * .9, 1.78, 0), "wood_d")
    def tool(x, kind):
        z0, z1 = -.34, -.075
        s(r, (x, .1 if kind != "ham" else .12, z0), (x, 1.66, z1), .045, "wood_l")
        if kind == "ham":                                                         # head on the ground
            b(r, (.34, .17, .17), (x, .1, z0 - .01), "steel_d steel steel_l", bevel=0)
        elif kind == "pick":
            s(r, (x, 1.52, z1 - .02), (x - .34, 1.36, z1 - .06), .06, "steel")
            s(r, (x, 1.52, z1 - .02), (x + .34, 1.36, z1 - .06), .06, "steel")
        elif kind == "shovel":
            art(r, (x, 1.42, z1 - .07), (0, 0, -1), [[(-.13, .12), (.13, .12), (.13, -.12), (0, -.24), (-.13, -.12)]], "steel_l", .012)
            b(r, (.26, .3, .03), (x, 1.42, z1 - .065), "steel_d", bevel=0)
        elif kind == "bar":
            s(r, (x, .04, z0 - .02), (x, 1.62, z1 - .02), .055, "rust")
    for x, k in ((-.82, "ham"), (-.42, "pick"), (.0, "shovel"), (.4, "bar"), (.78, "pick")):
        tool(x, k)
    # chisels in a bucket, gloves on the bar
    c(r, .13, .26, (.62, .13, .1), "yellow_d", 8, r2=.16)
    for i in range(4):
        s(r, (.58 + .04 * i, .2, .08 + .03 * (i % 2)), (.52 + .08 * i, .5, .04 + .08 * (i % 2)), .03, "steel_l")
    b(r, (.13, .24, .05), (-.62, 1.6, -.07), "leather", bevel=0)
    b(r, (.5, .3, .3), (-.45, .15, .12), "blue_d blue blue", bevel=0)
    bx(r, (.24, .04, .04), (-.45, .33, .12), "steel_l")
    for x in (-.55, -.35):
        bx(r, (.03, .06, .04), (x, .315, .12), "steel_l")
    col(r, "Rack", (2.2, 1.7, .7), (0, .85, 0))
    NOTES["Quarry_ToolRack"] = "The tools hang on the -z side."


@prop_("Quarry_Fence", (4.0, 1.25, .5), 420)
def fence(r):
    """Steel cable and scaffold tubes, 4 m, tiles along x."""
    g = random.Random(6)
    for x, h, a in ((-1.33, 1.16, 2), (0, 1.12, -3), (1.33, 1.18, 1)):
        b(r, (.4, .2, .4), (x, .1, 0), "stone_d stone stone_l", bevel=.04, rot_y=a * 6)
        s(r, (x, .1, 0), (x + a * .012, h, 0), .07, "yellow")
        bx(r, (.1, .06, .1), (x + a * .012, h + .02, 0), "red")
    y = [.95, .55]
    for yy in y:
        rope(r, [(-2.0, yy, 0), (-1.33 + .02, yy, 0)] + sag((-1.33, yy, 0), (0, yy, 0), .06, 4)[1:] + sag((0, yy, 0), (1.33, yy, 0), .05, 4)[1:] + [(2.0, yy, 0)], .035, "steel_l")
    # rag and sign on the cable
    b(r, (.44, .3, .025), (-.66, .74, -.03), "yellow", bevel=0)
    art(r, (-.66, .74, -.043), (0, 0, -1), [bar(-.1, -.09, .1, .09, .035), bar(-.1, .09, .1, -.09, .035)], "black", .012)
    sheet_poly(r, [(.55, .92, -.02), (.8, .905, -.02), (.78, .62, -.02), (.68, .7, -.02), (.58, .6, -.02)], .02, "red_l", (0, 0, -1), True)
    col(r, "Fence", (4.0, 1.1, .3), (0, .55, 0))


@prop_("Quarry_Nest", (1.17, .7, 1.14), 900)
def nest(r):
    """Kestrels do not build. This pair did, from detonator wire."""
    g = random.Random(8)
    prof = [(0, .3), (.12, .5), (.3, .56), (.36, .5), (.3, .4), (.17, .26), (.15, 0)]
    rev(r, prof, (0, 0, 0), "wood_d wood leather_d straw_d", 12, tone=lambda k, i: 3 if k > 3 else (i * 7 + k * 5) % 3)
    keys = ("wood", "wood_l", "wood_d", "wood_l", "stone_s", "red", "yellow", "wood", "steel_l")
    for i in range(24):
        a, d = g.uniform(0, 6.28), g.uniform(.5, .95)
        y0, y1, R = g.uniform(.1, .33), g.uniform(.14, .42), g.uniform(.48, .57)
        p0, p1 = polar(R, a, y0), polar(R * g.uniform(.95, 1.1), a + d, y1)
        s(r, p0, p1, .035 if i % 9 in (5, 6, 8) else .045, keys[i % 9])
    for x, z in ((-.09, .03), (.08, .08), (.02, -.1)):                               # eggs
        rev(r, [(.14, .03), (.19, .07), (.25, .06), (.3, .015)], (x, 0, z), "bird_l" if x > 0 else "rust_l", 7)
    # two feathers, and a shiny thing the bird took a liking to
    for a, k in ((2.4, "bird"), (3.6, "bird_d")):
        p = polar(.5, a, .33)
        d = polar(.18, a + .5, .3)
        P = [Vector(p), Vector(p) + Vector(d) * .5 + Vector((.05, 0, .03)), Vector(p) + Vector(d) * 1.25, Vector(p) + Vector(d) * .5 - Vector((.05, 0, .03))]
        v = [tuple(q) for q in P] + [tuple(q - Vector((.02, 0, -.02))) for q in P]
        _from(mesh(r, v, [[0, 1, 2, 3], [7, 6, 5, 4], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]], k))
    hoop(r, .06, .014, (-.2, .235, -.1), "vein", 8, 3)
    NOTES["Quarry_Nest"] = "For ledges and wall tops, no collision."


@prop_("Quarry_Memorial", (2.14, 1.44, 1.58), 1100)
def memorial(r):
    """Jonas Rieker. His helmet, his lunch box, and fresh flowers from a man who cannot hear."""
    g = random.Random(5)
    b(r, (1.9, .14, 1.35), (0, .07, .05), "stone_s stone_d stone", bevel=.04)
    # the stone: sawn smooth in front, rough on the back and the top, as he left his work
    v = [(-.5, .1, .1), (.5, .1, .1), (.5, 1.12, .12), (.22, 1.36, .13), (-.18, 1.44, .13), (-.5, 1.26, .12), (-.58, .1, .5), (.6, .1, .52), (.54, 1.0, .46), (.2, 1.24, .42), (-.22, 1.3, .44), (-.55, 1.1, .46)]
    f = [[0, 1, 2, 3, 4, 5], [1, 7, 8, 2], [2, 8, 9, 3], [3, 9, 10, 4], [4, 10, 11, 5], [5, 11, 6, 0], [6, 11, 10, 9, 8, 7]]
    _from(mesh(r, v, f, "stone_l stone stone_d rock_l", [0, 1, 3, 0, 3, 2, 2]))
    F = (0, .02, -1)
    text(r, "JONAS", (0, .92, .114), F, .125, "stone_s", .2, .014)
    art(r, (0, 1.14, .118), F, [flag_poly(0, 0, .2)], "vein", .014)
    art(r, (0, .74, .112), F, [rc(0, 0, .6, .022)], "stone_s", .014)
    text(r, "HE HEARD", (0, .62, .11), F, .052, "stone_s", .22, .014)
    text(r, "THE BIRDS", (0, .5, .108), F, .052, "stone_s", .22, .014)
    # helmet with a dent, lunch box half open
    helmet(r, (-.52, .14, -.3), "yellow", 28, 1.35)
    b(r, (.46, .2, .28), (.38, .24, -.3), "blue_d blue blue", bevel=0, rot_y=-14)
    b(r, (.46, .04, .28), (.4, .42, -.17), "blue", bevel=0, rot=(-58, -14, 0))
    p = bev.grp("set", r, (.38, .34, -.3), rot_y=-14)
    b(p, (.17, .07, .15), (-.09, .03, 0), "fuse", bevel=0)
    ball(p, (.11, .04, 0), .065, "red", 6)
    # candle, flowers in a cartridge case, a chisel laid down
    c(r, .06, .12, (-.1, .2, -.42), "chalk", 8)
    c(r, .012, .04, (-.1, .28, -.42), "black", 4)
    c(r, .06, .24, (.02, .26, -.08), "vein", 8)
    for i in range(6):
        a = i * 1.05
        t = (.02 + math.cos(a) * .1, .54 + .05 * (i % 3), -.08 + math.sin(a) * .08)
        s(r, (.02, .34, -.08), t, .018, "grass_d")
        ball(r, t, .048, ("red_l", "yellow", "white")[i % 3], 5)
    s(r, (-.32, .155, -.5), (.02, .155, -.56), .035, "steel_l")
    s(r, (-.32, .16, -.5), (-.42, .16, -.482), .05, "red_d")
    # ring of small stones, the kind one brings along
    for i in range(9):
        a = math.pi * (1.02 + i * .12)
        x, z = math.cos(a) * .98, .02 + math.sin(a) * .74
        w = g.uniform(.1, .17)
        b(r, (w * 1.3, w, w), (x, w * .42, z), ("stone_d", "stone", "stone_l", "vein")[i % 4 if i == 3 else i % 3], bevel=0, rot_y=g.uniform(0, 90), taper=.75)
    col(r, "Stone", (1.15, 1.4, .5), (0, .7, .3))
    NOTES["Quarry_Memorial"] = "Reads from -z. Only the stone is solid."
