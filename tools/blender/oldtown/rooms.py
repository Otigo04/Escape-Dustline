"""Old Tungelheim: the rooms. Furniture groups without walls and floor, each tells who lived or worked there.

Tall furniture stands along +z and +x, everything towards the camera (-x, -z) is low. A lane of at least 1.4 m stays free
through the middle and opens to -x (LANES, checked on every build). The floor may be 2 cm thick: carpets start above it.
"""
import math
import random

from oldtown import props as _p
from oldtown.props import *  # noqa: F401,F403
from oldtown.kit import PROPS

PROPS.clear()          # the street props registered themselves on import, this module only makes the rooms
_owner, _from, _hexas = _p._owner, _p._from, _p._hexas
UP, FRONT = (0, 1, 0), (0, 0, -1)


def lane(x0, x1, z0, z1):
    """Check: nothing higher than a carpet inside the rectangle, collision included."""
    def check(r):
        bpy.context.view_layer.update()
        out = []
        for o in r.children_recursive:
            if o.type != 'MESH':
                continue
            for f in o.data.polygons:
                p = [o.matrix_world @ o.data.vertices[i].co for i in f.vertices]
                X, Z, Y_ = [-q.x for q in p], [-q.y for q in p], [q.z for q in p]
                if max(Y_) > .09 and max(X) > x0 + .01 and min(X) < x1 - .01 and max(Z) > z0 + .01 and min(Z) < z1 - .01:
                    out.append(f"lane blocked by line {o.get('line', o.name)} at {round(sum(X) / len(X), 2), round(sum(Z) / len(Z), 2)}")
                    break
        return out[:9]
    return check


def room(name, size, free, budget=3000):
    """free = (x0, x1, z0, z1): the lane."""
    def deco(fn):
        model(name, size, budget, middle=False, own_check=lane(*free))(fn)
        NOTES[name] = f"Free lane x {free[0]}..{free[1]}, z {free[2]}..{free[3]}, open to -x. Backs at +z and +x. " + (fn.__doc__ or "").strip().split("\n")[0]
        return fn
    return deco


# ---------------------------------------------------------------- furniture, front to -z, foot at y 0

def light(k):
    """The lighter tone of a colour, for tops and panels."""
    return "sage" if k == "green" else k + "_l" if k + "_l" in C else k


def cabinet(p, w, h, d, key="timber", doors=2, y=0.0, drawers=0, knob="brass", lift_=.08):
    """Cupboard with panelled doors, below them drawers."""
    k = key
    if lift_:
        bx(p, (w - .06, lift_ + .01, d - .06), (0, y + lift_ / 2, .01), "timber_d")
    b(p, (w, h - lift_ - .04, d), (0, y + lift_ + (h - lift_ - .04) / 2, 0), f"{k}_d {k} {k}", bevel=.02)
    b(p, (w + .06, .05, d + .04), (0, y + h - .025, -.01), f"{k}_d {light(k)} {light(k)}" if light(k) != k else k, bevel=0)
    n, y0, y1 = doors, y + lift_ + .04, y + h - .08
    F = -d / 2
    dh = min(.2, (y1 - y0) / max(1, drawers)) if drawers else 0
    P, Q, K = [], [], []
    for j in range(drawers):
        yy = y0 + dh * (j + .5)
        P.append(rc(0, yy, w - .1, dh - .03))
        K += [(e * w * .22, yy) for e in ((-1, 1) if w > .6 else (0,))]
    a = y0 + dh * drawers
    if n and y1 - a > .15:
        for i in range(n):
            cx, ww = -w / 2 + .04 + (w - .08) * (i + .5) / n, (w - .08) / n - .03
            P.append(rc(cx, (a + y1) / 2 + .01, ww, y1 - a - .03))
            Q.append(rc(cx, (a + y1) / 2 + .01, ww - .13, y1 - a - .16))
            K.append((cx + (ww / 2 - .05) * (1 if i % 2 == 0 else -1), (a + y1) / 2))
    lit = light(k)
    if P:
        art(p, (0, 0, F), FRONT, P, lit, .012)
    if Q:
        art(p, (0, 0, F), FRONT, Q, k, .023)
    boxes(p, [(.035, .035, .06, x, yy - .017, F - .015, 0) for x, yy in K], knob)
    return p


def shelf(p, w, h, d, rows, key="timber", y=0.0, back=True, plinth=.06):
    """Open shelf. Returns the heights of its boards."""
    k = key
    boxes(p, [(.045, h, d, e * (w / 2 - .022), y, 0, 0) for e in (-1, 1)] + [(w + .05, .045, d + .03, 0, y + h - .02, -.01, 1)], f"{k} {light(k)}")
    if back:
        bx(p, (w - .03, h - .05, .025), (0, y + h / 2, d / 2 - .015), k + "_d")
    ys = [y + plinth + (h - plinth) * i / rows for i in range(rows)]
    boxes(p, [(w - .055, .035, d - .025, 0, q - .035, -.0025, 0) for q in ys], k)
    return ys


def books(p, x0, x1, y, z, seed, h=.25, d=.17, keys="red_d green blue_d mustard_d cream_d", w=(.045, .085), gap=.12):
    g, B, x, n = random.Random(seed), [], x0, len(keys.split())
    while x < x1 - .05:
        if g.random() < gap:
            x += g.uniform(.05, .14)
            continue
        q = g.uniform(*w)
        if x + q > x1:
            break
        B.append((q - .005, h * g.uniform(.72, 1), d * g.uniform(.85, 1), x + q / 2, y, z, g.randrange(n)))
        x += q
    if B:
        boxes(p, B, keys)


def jars(p, xs, y, z, keys, h=.18, rad=.055, lid="wood_l", n=5):
    k = keys.split()
    for i, x in enumerate(xs):
        q = h * (1, .8, .92, .72)[i % 4]
        rev(p, [(0, rad * .9), (q * .75, rad), (q * .82, rad * .74), (q, rad * .74)], (x, y, z), k[i % len(k)] + " " + lid, n, tone=lambda a, _: 1 if a > 1 else 0)


def table(p, w, d, h=.76, key="wood", leg=None, cloth_=None, legw=.07):
    b(p, (w, .06, d), (0, h - .03, 0), f"{key}_d {key} {key}_l" if key + "_l" in C else key, bevel=0)
    leg = leg or key + "_d"
    boxes(p, [(legw, h - .05, legw, e * (w / 2 - .08), 0, q * (d / 2 - .08), 0) for e in (-1, 1) for q in (-1, 1)] + [(w - .2, .08, .03, 0, h - .13, -(d / 2 - .09), 0), (.03, .08, d - .2, -(w / 2 - .09), h - .13, 0, 0)], leg)
    if cloth_:
        skin(p, [([(-w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, d / 2 - .02), (-w * .32, h + .012, d / 2 - .02)], cloth_, (0, 1, 0)),
                 ([(-w * .32, h + .012, -d / 2 - .012), (w * .32, h + .012, -d / 2 - .012), (w * .32, h - .2, -d / 2 - .012), (0, h - .26, -d / 2 - .012), (-w * .32, h - .2, -d / 2 - .012)], cloth_, (0, 0, -1))])


def lamp(p, r, at, h=.42, key="brass", shade=.15):
    """Table lamp, its shade belongs to Light_Lamp. p: where it stands, r: the root."""
    x, y, z = at
    rev(p, [(0, .08), (.03, .08), (.05, .02), (h * .6, .018)], at, key, 7)
    g = group(r, "Light_Lamp") if "lampgroup" not in r else bpy.data.objects[r["lampgroup"]]
    r["lampgroup"] = g.name
    bpy.context.view_layer.update()
    w = r.matrix_world.inverted() @ p.matrix_world @ Vector(bev.U(x, y, z))
    rev(g, [(h * .5, shade), (h, shade * .55)], (-w.x, w.z, -w.y), "glow_window", 8)
    c(p, .02, .03, (x, y + h + .01, z), key, 5)


def rug(r, x, z, w, d, keys="velvet mustard_d velvet_d", y=.034, yaw=0.0, fringe=True):
    """Carpet: bands inside each other."""
    p = put(r, x, z, yaw)
    k = keys.split()
    for i, q in enumerate((0, .12, .24)):
        flat(p, [(rect(-w / 2 + q, w / 2 - q, -d / 2 + q, d / 2 - q), k[i])], y + i * .0095)
    flat(p, [([(-w * .12, 0), (0, -d * .16), (w * .12, 0), (0, d * .16)], k[1])], y + .0285)
    if fringe:
        flat(p, [(rect(e * (w / 2 + .02) - .03, e * (w / 2 + .02) + .03, -d / 2 + (i + .15) * d / 9, -d / 2 + (i + .7) * d / 9), "cream_d") for e in (-1, 1) for i in range(9)], y - .003)
    return p


def picture(p, at, w, h, scene, frame_="brass", rot=None, yaw=0.0):
    """Framed picture that leans or hangs. scene: house, bull, face, sea, tower, moon."""
    q = bev.grp("set", p, at, rot=rot, rot_y=yaw)
    b(q, (w, h, .04), (0, 0, 0), frame_, bevel=0)
    W, H = w - .08, h - .08
    S_ = {"house": ("dove", [([(-.5, -.5), (.5, -.5), (.5, -.15), (-.5, -.05)], "sage_d"), ([(-.18, -.2), (.14, -.2), (.14, .1), (-.18, .1)], "cream"), ([(-.24, .08), (.2, .08), (-.02, .32)], "tile")]),
          "bull": ("mustard", [([(u * .62, v * .7) for u, v in q_], "red_d") for q_ in _p.BULL]),
          "face": ("sage_d", [([(-.34, -.5), (.34, -.5), (.24, -.16), (-.24, -.16)], "blue_d"), (dsc(0, .08, .2, 9, 1.1), "cream"), ([(-.2, .12), (.2, .12), (.16, .33), (-.16, .33)], "timber_d")]),
          "sea": ("cream", [([(-.5, -.5), (.5, -.5), (.5, .0), (-.5, .0)], "dove_d"), ([(-.2, -.06), (.2, -.06), (.12, -.17), (-.14, -.17)], "timber_d"), ([(-.02, -.02), (.2, -.02), (-.02, .34)], "white")]),
          "tower": ("leaf_l", [([(-.5, -.5), (.5, -.5), (.5, -.28), (-.5, -.2)], "tile"), ([(-.1, -.3), (.12, -.3), (.12, .24), (-.1, .24)], "stone"), ([(-.14, .22), (.16, .22), (.01, .46)], "verdigris_d"), (dsc(.01, .1, .07, 8), "white")]),
          "moon": ("blue_d", [([(-.5, -.5), (.5, -.5), (.5, -.2), (.1, -.05), (-.5, -.25)], "green_d"), (dsc(.2, .22, .11, 9), "cream")])}[scene]
    art(q, (0, 0, -.02), FRONT, [rc(0, 0, W, H)], S_[0], .012)
    keys = []
    for _, k in S_[1]:
        if k not in keys:
            keys.append(k)
    art(q, (0, 0, -.02), FRONT, [[(u * W, v * H) for u, v in pts] for pts, _ in S_[1]], " ".join(keys), .022, tones=[keys.index(k) for _, k in S_[1]])
    return q


def clock(p, at, R, hour=8.33, key="brass", face="cream", n=10):
    """Round clock. Nearly all of them stopped at twenty past eight."""
    x, y, z = at
    c(p, R, .06, at, key, n, "z")
    art(p, (x, y, z - .03), FRONT, [dsc(0, 0, R * .84, n)], face, .012)
    a, e = 2 * math.pi * hour / 12, 2 * math.pi * (hour % 1)
    art(p, (x, y, z - .03), FRONT, [bar(0, 0, math.sin(a) * R * .42, math.cos(a) * R * .42, R * .13), bar(0, 0, math.sin(e) * R * .68, math.cos(e) * R * .68, R * .09)]
        + [bar(math.sin(i * math.pi / 2) * R * .66, math.cos(i * math.pi / 2) * R * .66, math.sin(i * math.pi / 2) * R * .8, math.cos(i * math.pi / 2) * R * .8, R * .08) for i in range(4)], "black", .022)


def bed_(p, w, L, key="timber", quilt="red_d", h=.42, pillows=1, head=.95, footb=.62, sheet="white", fold=True):
    """Bed along z, head at +z."""
    b(p, (w, .16, L), (0, h - .16, 0), f"{key}_d {key} {key}", bevel=0)
    boxes(p, [(.08, h - .2, .08, e * (w / 2 - .06), 0, q * (L / 2 - .06), 0) for e in (-1, 1) for q in (-1, 1)], key + "_d")
    b(p, (w + .04, head, .07), (0, head / 2 + .04, L / 2 + .02), f"{key}_d {key} {key}_l" if key + "_l" in C else key, bevel=0)
    b(p, (w + .04, footb, .07), (0, footb / 2 + .04, -L / 2 - .02), f"{key}_d {key} {key}_l" if key + "_l" in C else key, bevel=0)
    b(p, (w - .06, .16, L - .04), (0, h, 0), sheet, bevel=.04)
    for i in range(pillows):
        x = (i - (pillows - 1) / 2) * w * .47
        b(p, (w * (.42 if pillows > 1 else .7), .13, .34), (x, h + .13, L / 2 - .24), "cream_d cream white", bevel=.04, rot=(-10, 0, 0))
    if quilt:
        b(p, (w + .05, .11, L * .6), (0, h + .06, -L * .17), quilt, bevel=.035)
        if fold:
            b(p, (w + .03, .06, .22), (0, h + .115, L * .13), sheet, bevel=0)


def armchair(r, x, z, yaw, key="green", w=.85, seats=1):
    p = put(r, x, z, yaw)
    W = w * seats if seats > 1 else w
    k = f"{key}_d {key} {key}"
    b(p, (W, .3, .74), (0, .24, 0), k, bevel=.04)
    b(p, (W, .58, .2), (0, .62, .3), k, bevel=.05)
    for e in (-1, 1):
        b(p, (.17, .42, .72), (e * (W / 2 - .06), .42, -.03), k, bevel=.05)
    n = (W - .3) / seats
    for i in range(seats):
        b(p, (n - .02, .15, .54), (-(W - .3) / 2 + n * (i + .5), .45, -.08), key, bevel=.04)
    boxes(p, [(.06, .1, .06, e * (W / 2 - .08), 0, q * .3, 0) for e in (-1, 1) for q in (-1, 1)], "timber_d")
    return p


def doll(r, at, yaw=0.0, dress="salmon", hair="timber", k=1.0, sit=True, arm=True, skin_="cream"):
    p = bev.grp("set", r, at, rot_y=yaw)
    rev(p, [(0, .085 * k), (.17 * k, .03 * k)], (0, 0, 0), dress, 5)
    ball(p, (0, .21 * k, 0), .062 * k, skin_, 5)
    rev(p, [(.2 * k, .066 * k), (.265 * k, .055 * k), (.285 * k, 0)], (0, 0, .012 * k), hair, 5)
    if sit:
        boxes(p, [(.032 * k, .032 * k, .13 * k, e * .035 * k, .004, -.12 * k, 0) for e in (-1, 1)], skin_)
    for e in ((-1, 1) if arm else (1,)):
        s(p, (e * .03 * k, .14 * k, 0), (e * .1 * k, .06 * k, -.03 * k), .025 * k, skin_)
    return p


def paperpile(p, at, n=3, w=.3, d=.22, seed=1, key="paper cream_d"):
    g = random.Random(seed)
    for i in range(n):
        b(p, (w - .026 * (i % 2), .062, d - .026 * (i % 2)), (at[0], at[1] + .03 + i * .05, at[2]), key.split()[i % 2], rot_y=g.uniform(-9, 9))


def plant(r, x, z, y=0.0, rad=.16, h=.24, leaf_="ivy green", n=7, tall=.55, seed=2):
    pot(r, (x, y, z), rad, h)
    tuft(r, (x, y + h - .02, z), n, rad * .35, tall, leaf_, seed, .05, 26)


# ================================================================ shops

@room("Room_Shop_Bakery", (6, 2.2, 5), (-3, 1.3, -1.3, .15))
def bakery(r):
    """The baker: everything ready for the festival, and a cake for Bruno."""
    # oven of bricks in the back corner
    p = put(r, 2.05, 1.78)
    b(p, (1.9, 1.3, 1.4), (0, .65, 0), "tile_d tile tile", bevel=.04)
    b(p, (1.7, .62, 1.25), (0, 1.55, .03), "cream_d cream cream", bevel=.12)
    b(p, (.5, .4, .5), (.35, 2.0, .2), "cream_d cream cream", bevel=0)
    b(p, (2.0, .1, 1.48), (0, 1.27, 0), "stone_d stone stone_l", bevel=0)
    art(p, (0, 0, -.7), FRONT, [[(-.42, .72), (.42, .72), (.42, 1.02), (.26, 1.16), (-.26, 1.16), (-.42, 1.02)]], "black", .013)
    art(p, (0, 0, -.7), FRONT, [rc(-.1, .35, .46, .3)], "iron", .013)
    g = random.Random(2)
    art(p, (0, 0, -.7), FRONT, [rc(g.choice((-.8, -.62, .62, .8)), .15 + i * .11, .17, .07) for i in range(10)], "tile_l", .013)
    b(p, (.96, .05, .3), (0, .69, -.82), "stone_d stone stone_l", bevel=0)
    for x, k in ((-.22, 0), (.16, 8)):                                              # two loaves nobody took out
        b(p, (.3, .13, .16), (x, .77, -.82), "bronze_d bronze brass", bevel=.04, rot_y=k)
    s(r, (.92, 0, 1.15), (.86, 1.95, 1.5), .04, "wood_l")                          # peel
    b(r, (.3, .42, .03), (.855, 1.93, 1.5), "wood_l", rot=(10, 0, 2))
    # bread shelves at the back
    p = put(r, -1.55, 2.27)
    ys = shelf(p, 2.6, 1.95, .44, 4, "wood")
    for j, y in enumerate(ys):
        for i in range(5 if j < 3 else 0):
            if (i, j) in ((3, 1), (0, 2), (4, 2)):
                continue
            x = -1.0 + i * .5
            if j == 0:
                rev(p, [(0, .13), (.09, .16), (.15, .08)], (x, y, -.02), "bronze brass", 7, tone=lambda k, i_: 1 if k else 0)
            elif j == 1:
                b(p, (.36, .15, .2), (x, y + .07, -.02), "bronze_d bronze wood_l", bevel=.04)
            else:
                s(p, (x - .16, y + .05, -.08), (x + .16, y + .05, .04), .09, "brass")
    for x, k in ((-.85, 1), (.1, .85)):                                             # delivery baskets on top
        rev(p, [(1.94, .17 * k), (2.14, .21 * k), (2.12, .17 * k), (1.99, .14 * k)], (x, 0, 0), "wood_l wood_d", 8, tone=lambda a, i: i % 2)
    b(p, (.95, .3, .04), (-.6, 1.74, -.05), "black", bevel=0, rot=(-6, 0, 0))
    text(p, "NUT BREAD", (-.6, 1.745, -.072), (0, -.1, -1), .055, "cream", .2, .016)
    plate(p, (.7, ys[3], 0), "brass", .16)
    for i in range(3):
        c(p, .1 - .02 * i, .07, (.7, ys[3] + .06 + i * .07, 0), ("cream", "salmon", "cream")[i], 8)
    # counter with glass, till and the cake
    p = put(r, -.75, .52)
    b(p, (3.1, .84, .6), (0, .43, 0), "sage_d sage sage", bevel=.02)
    art(p, (0, 0, -.3), FRONT, [rc(-1.16 + i * .58, .42, .5, .62) for i in range(5)], "cream", .013)
    art(p, (0, 0, -.3), FRONT, [rc(-1.16 + i * .58, .42, .4, .52) for i in range(5)], "sage", .023)
    b(p, (3.24, .06, .7), (0, .88, 0), "stone_d stone_l white", bevel=0)
    b(p, (1.3, .3, .5), (-.7, 1.06, 0), "glass", bevel=0)
    b(p, (1.36, .04, .54), (-.7, 1.22, 0), "brass", bevel=0)
    for i in range(4):
        rev(p, [(0, .06), (.05, .075), (.09, 0)], (-1.16 + i * .3, 1.24, -.04 + .06 * (i % 2)), ("salmon", "bronze", "cream", "velvet")[i], 7)
    # till
    q = put(p, .55, .05, 6, .91)
    b(q, (.36, .2, .36), (0, .1, 0), "bronze_d bronze brass", bevel=0)
    b(q, (.34, .2, .16), (0, .28, .08), "bronze_d bronze brass", bevel=0)
    art(q, (0, .3, 0), FRONT, [rc(0, .02, .24, .08)], "cream", .013)
    art(q, (0, .1, -.18), FRONT, [rc(-.1 + (i % 3) * .1, .04 - (i // 3) * .08, .055, .045) for i in range(6)], "cream", .013)
    # the birthday cake
    q = put(p, 1.18, 0, 0, .91)
    plate(q, (0, 0, 0), "white", .24)
    c(q, .19, .13, (0, .08, 0), "cream", 11)
    c(q, .2, .03, (0, .155, 0), "salmon", 11)
    art(q, (0, .17, 0), UP, bull(.2), "red_d", .013, (.4, 0, 1))
    for i in range(6):
        a = math.pi * 2 * i / 6
        s(q, (math.cos(a) * .15, .16, math.sin(a) * .15), (math.cos(a) * .15, .25, math.sin(a) * .15), .016, ("red_l", "dove", "brass_l")[i % 3])
    # right wall: dough table with rolling pin and flour
    p = put(r, 2.55, -.35, 90)
    table(p, 1.5, .75, .82, "wood")
    flat(p, [([(-.3, -.22), (.1, -.28), (.34, -.1), (.2, .18), (-.22, .2), (-.42, .02)], "white")], .834)
    b(p, (.34, .1, .28), (0, .88, 0), "cream_d cream cream", bevel=.04)
    log(p, (-.62, .87, -.2), (-.3, .87, .12), .045, "wood_l wood", 7)
    rev(p, [(0, .1), (.16, .19), (.14, .15)], (.5, .82, .08), "ceramic", 9)
    # low things by the window: sacks, children's step, basket of rolls
    sack(r, 2.5, -1.75, 1.15, 1, "cream cream_d")
    sack(r, 2.02, -2.0, 1.0, 2, "cream cream_d")
    sack(r, 2.62, -2.22, .9, 3)
    p = put(r, -2.35, -2.05, 0)
    table(p, 1.2, .6, .5, "wood", cloth_="awning_r")
    rev(p, [(0, .18), (.14, .26), (.12, .2)], (0, .5, -.02), "wood_l wood_d", 9, tone=lambda k, i: i % 2)
    for i in range(5):
        a = i * 1.26
        ball(p, (math.cos(a) * .12, .64, -.02 + math.sin(a) * .11), .075, "brass", 5)
    stool(r, -1.0, -2.1, .3, .19)
    doll(r, (-1.0, .3, -2.1), 20, "dove", "leaf", 1.1)
    chair(r, .2, -2.05, 200)
    col(r, "Oven", (1.95, 2.1, 1.6), (2.05, 1.05, 1.7))
    col(r, "Shelf", (2.65, 1.95, .46), (-1.55, .97, 2.27))
    col(r, "Counter", (3.2, 1.2, .68), (-.75, .6, .52))
    col(r, "Table", (.75, .85, 1.5), (2.55, .42, -.35))
    col(r, "Sacks", (1.0, .6, .9), (2.4, .3, -1.98))
    col(r, "Table", (1.2, .7, .6), (-2.35, .35, -2.05))


@room("Room_Shop_Clockmaker", (6, 2.2, 5), (-3, 1.6, -1.0, .5))
def clockmaker(r):
    """The clockmaker: all clocks stand at twenty past eight, only one was wound again."""
    # panel full of clocks
    p = put(r, -1.2, 2.38)
    b(p, (3.3, 1.42, .06), (0, 1.465, 0), "timber_d", bevel=0)
    cabinet(put(r, -1.2, 2.2), 3.3, .8, .5, "timber", 4, drawers=1)
    p = put(r, -1.2, 2.365)
    for x, y, R, k, f in ((-1.35, 1.78, .24, "brass", "cream"), (-.85, 1.35, .2, "timber_l", "white"), (-.72, 1.9, .16, "verdigris", "cream"), (-.25, 1.62, .3, "bronze", "white"), (.3, 1.95, .15, "red_d", "cream"),
                          (.34, 1.38, .22, "brass", "cream"), (.82, 1.74, .25, "dove_d", "white"), (1.32, 1.42, .2, "timber_l", "cream")):
        clock(p, (x, y, -.03), R, 8.33, k, f)
    q = put(p, 1.36, -.1, 0, 1.78)                                                   # cuckoo clock, the wound one
    b(q, (.28, .26, .18), (0, 0, 0), "wood_d wood wood_l", bevel=0)
    prismz(q, [(-.2, .1), (.2, .1), (0, .3)], -.14, .1, "tile_d")
    art(q, (0, -.01, -.09), FRONT, [dsc(0, 0, .09, 9)], "white", .012)
    art(q, (0, -.01, -.09), FRONT, [bar(0, 0, .05, .02, .02), bar(0, 0, -.02, .07, .015)], "black", .022)
    for e in (-1, 1):
        s(q, (e * .06, -.12, 0), (e * .06, -.34 - .07 * e, 0), .012, "brass")
        rev(q, [(-.07, .02), (0, .035), (.06, .01)], (e * .06, -.38 - .07 * e, 0), "brass", 5)
    for x, k in ((-1.3, "brass"), (-.6, "timber"), (.15, "bronze")):                  # mantel clocks on the cabinet
        p = put(r, -1.2 + x, 2.15)
        prismz(p, [(-.17, .8), (.17, .8), (.14, 1.0), (.07, 1.1), (-.07, 1.1), (-.14, 1.0)], -.1, .08, k)
        art(p, (0, .97, -.1), FRONT, [dsc(0, 0, .075, 8)], "cream", .012)
    # grandfather clocks in the corner
    for x, yaw, k, h in ((1.35, 0, "timber", 2.0), (2.62, 62, "wood", 2.14)):
        p = put(r, x, 2.2 if yaw == 0 else 2.05, yaw)
        b(p, (.56, .34, .4), (0, .17, 0), f"{k}_d {k} {k}", bevel=0)
        b(p, (.42, h - .86, .32), (0, .34 + (h - .86) / 2, 0), f"{k}_d {k} {k}", bevel=0)
        b(p, (.56, .5, .4), (0, h - .3, 0), f"{k}_d {k} {k}_l", bevel=0)
        prismz(p, [(-.3, h - .06), (.3, h - .06), (.0, h + .06)], -.22, .2, k + "_l")
        art(p, (0, .34 + (h - .86) / 2, -.16), FRONT, [rc(0, 0, .28, h - 1.05)], "black", .012)
        s(p, (.05, 1.3, -.19), (.09, .82, -.19), .02, "brass")
        c(p, .075, .02, (.09, .78, -.19), "brass_l", 9, "z")
        clock(p, (0, h - .3, -.2), .19, 8.33, "brass", "white")
    # work bench at the right, everything laid out for a watch
    p = put(r, 2.45, .1, 90)
    table(p, 1.9, .95, .8, "wood", legw=.09)
    cabinet(put(p, .62, .06, 0), .5, .7, .7, "timber", 0, drawers=3)
    b(p, (.6, .02, .42), (-.12, .81, -.12), "green_d", bevel=0)
    rev(p, [(0, .09), (.03, .1), (.04, .02)], (-.12, .82, -.12), "brass_l", 9)
    for i, (x, z, R) in enumerate(((-.32, -.22, .05), (.08, -.02, .035), (.1, -.24, .045), (-.3, .0, .03))):
        c(p, R, .014, (x, .829, z), ("brass", "steel", "bronze", "brass")[i], 8)
    lamp(p, r, (-.7, .8, .2), .45)
    tube(p, [(.5, .8, .1), (.5, 1.08, .1), (.3, 1.2, 0), (.14, 1.1, -.06)], .016, "iron", 4)          # lens on an arm
    hoop(p, .085, .013, (.06, 1.1, -.06), "brass", 9, 3)
    boxes(p, [(.02, .02, .2, .3 + i * .05, .8, -.3, 0) for i in range(4)], "steel")
    mug(p, (.78, .8, -.2), "blue")
    b(p, (.24, .3, .03), (-.35, .94, .36), "timber_l", bevel=0, rot=(12, 0, 0))                         # a photograph
    art(p, (-.35, .94, .335), (0, .2, -1), [rc(0, 0, .18, .24)], "cream", .013)
    art(p, (-.35, .94, .335), (0, .2, -1), [dsc(-.03, .03, .035, 7), dsc(.045, .0, .028, 7), [(-.08, -.1), (.08, -.1), (.05, -.02), (-.06, .0)]], "timber_d", .024)
    stool(r, 1.78, .82, .52, .18)
    # wheels of the town hall clock, low by the window
    def gear(at, R, n, key, yaw=0.0, rot=None, t=.08):
        q = bev.grp("set", r, at, rot=rot, rot_y=yaw)
        pts = []
        for i in range(n):
            for w, k in ((-.28, .86), (-.18, 1), (.18, 1), (.28, .86)):
                a = 2 * math.pi * (i + w) / n
                pts.append((math.sin(a) * R * k, math.cos(a) * R * k))
        prismz(q, pts, -t / 2, t / 2, key)
        c(q, R * .2, t * 1.8, (0, 0, 0), "iron", 8, "z")
        art(q, (0, 0, -t / 2), FRONT, [[(math.sin(a - .3) * R * .72, math.cos(a - .3) * R * .72), (math.sin(a + .3) * R * .72, math.cos(a + .3) * R * .72), (math.sin(a) * R * .3, math.cos(a) * R * .3)] for a in [2 * math.pi * k / 5 for k in range(5)]], "timber_d", .012)
    p = put(r, -1.7, -2.1)
    table(p, 2.2, .7, .42, "timber")
    gear((-2.35, .84, -2.0), .44, 12, "brass", rot=(-14, 0, 0))
    gear((-1.35, .725, -2.08), .32, 10, "bronze", rot=(-12, 0, 8))
    gear((-.82, .46, -2.12), .2, 8, "steel", rot=(90, 0, 0))
    crate(r, .35, -2.0, .7, .42, .55, 6, lid=False)
    for i, (x, z, k) in enumerate(((.2, -2.05, "brass"), (.5, -1.92, "bronze"), (.42, -2.12, "steel"))):
        c(r, .12 - .02 * i, .05, (x, .41, z), k, 8, rot=(20 * i, 0, 15))
    # customers' chair and the repair box with a ticket
    chair(r, 2.45, -1.75, 60, "wood_l", seat="velvet")
    b(r, (.26, .18, .18), (2.44, .56, -1.74), "timber_d timber timber_l", rot_y=70)
    rug(r, -.6, -.25, 2.6, 1.3, "blue_d brass blue_d")
    col(r, "Cabinet", (3.3, 2.1, .55), (-1.2, 1.05, 2.2))
    col(r, "Clock", (.6, 2.1, .42), (1.35, 1.05, 2.2))
    col(r, "Clock", (.6, 2.1, .42), (2.62, 1.05, 2.05), 62)
    col(r, "Bench", (.95, .85, 1.9), (2.45, .42, .1))
    col(r, "Gears", (2.3, 1.1, .75), (-1.65, .55, -2.08))
    col(r, "Crate", (.7, .5, .55), (.35, .25, -2.0), 6)


@room("Room_Shop_Dolls", (6, 2.2, 5), (-3, 1.4, -1.2, .4))
def dolls(r):
    """The doll doctor: patients wait on the shelf, one is still on the table."""
    HAIR, DRESS = ("timber", "leaf_l", "black", "tile"), ("salmon", "dove", "sage", "mustard", "red_l", "cream")
    p = put(r, -1.5, 2.25)
    ys = shelf(p, 2.8, 2.0, .46, 4, "wood")
    n = 0
    for j, y in enumerate(ys):
        for i in range(5):
            if (i, j) in ((1, 1), (4, 2), (2, 3), (0, 0), (0, 3), (3, 2), (2, 0), (4, 3)):
                continue
            n += 1
            doll(p, (-1.12 + i * .56, y, -.1), (n * 7) % 24 - 12, DRESS[n % 6], HAIR[n % 4], 1.12 if j else 1.25, arm=n % 4 != 0)
    b(p, (.36, .26, .3), (.0, ys[3] + .13, 0), "sage_d sage sage", bevel=0)
    # apothecary cabinet of spare parts
    p = put(r, 1.05, 2.22)
    b(p, (1.7, 1.5, .5), (0, .79, 0), "timber_d timber timber_l", bevel=.02)
    bx(p, (1.62, .06, .44), (0, .03, 0), "timber_d")
    P = [rc(-.63 + i * .42, .3 + j * .28, .38, .24) for i in range(4) for j in range(5)]
    art(p, (0, 0, -.25), FRONT, P, "timber_l", .013)
    boxes(p, [(.04, .04, .03, -.63 + i * .42, .24 + j * .28, -.27, 0) for i in range(4) for j in range(5)], "brass")
    art(p, (0, 0, -.25), FRONT, [rc(-.63 + i * .42, .35 + j * .28, .16, .06) for i in range(4) for j in range(5)], "cream", .024)
    jars(p, (-.6, -.38, -.16), 1.54, 0, "glass ceramic glass", .24, .08)
    for i in range(4):                                                              # heads without hair
        ball(p, (.18 + i * .18, 1.61, -.02 + .05 * (i % 2)), .07, "cream", 6)
    # sign with a cross
    b(r, (.62, .5, .05), (2.4, 1.86, 2.44), "white", bevel=0)
    s(r, (2.4, 0, 2.46), (2.4, 1.65, 2.46), .07, "timber")
    art(r, (2.4, 1.86, 2.415), FRONT, [rc(0, 0, .34, .11), rc(0, 0, .11, .34)], "red_l", .013)
    b(r, (.5, .08, .4), (2.4, .04, 2.3), "timber_d", bevel=0)
    # the operating table
    p = put(r, 2.4, .25, 90)
    table(p, 1.7, .85, .82, "cream", "timber")
    b(p, (.95, .03, .55), (-.1, .835, 0), "white", bevel=0)
    q = bev.grp("set", p, (-.12, .9, -.02), rot=(0, 90, 90))
    doll(q, (0, 0, 0), 0, "dove", "leaf_l", 1.7, sit=False, arm=False)
    b(p, (.3, .05, .36), (-.38, .875, -.02), "salmon", bevel=0)
    s(p, (.32, .855, .12), (.22, .855, .22), .04, "cream")                            # her arm, not on yet
    rev(p, [(0, .05), (.06, .07), (.05, .05)], (.6, .82, .2), "steel", 8)
    boxes(p, [(.02, .015, .2, .5 + i * .06, .825, -.18, 0) for i in range(4)], "steel")
    bottle(p, (.42, .82, .3), "glass", .22, label="cream")
    lamp(p, r, (-.7, .82, .28), .46)
    s(p, (.72, .84, -.05), (.72, .84, .12), .05, "red_l")
    stool(r, 1.75, 1.05, .52)
    # waiting corner by the window: small chairs, a crib, a box of legs
    for x, yaw, k in ((-2.55, 172, "red_l"), (-1.95, 186, "dove")):
        p = put(r, x, -2.0, yaw)
        b(p, (.36, .05, .34), (0, .3, 0), k)
        boxes(p, [(.04, .3, .04, e * .14, 0, q_ * .13, 0) for e in (-1, 1) for q_ in (-1, 1)] + [(.36, .26, .04, 0, .32, .15, 0)], k)
    doll(r, (-1.95, .325, -2.0), 172, "mustard", "timber", 1.1)
    p = put(r, -1.0, -2.0, 8)
    b(p, (.8, .3, .46), (0, .3, 0), "white", bevel=0)
    b(p, (.72, .06, .38), (0, .45, 0), "salmon", bevel=0)
    b(p, (.05, .55, .46), (.4, .4, 0), "white", bevel=0)
    for e in (-1, 1):
        tube(p, [(e * .3, .1, -.3), (e * .3, .02, -.12), (e * .3, .02, .12), (e * .3, .1, .3)], .025, "wood_l", 4)
        s(p, (e * .3, .02, 0), (e * .3, .2, 0), .05, "wood_l")
    ball(p, (.26, .53, 0), .07, "cream", 7)
    p = crate(r, .3, -2.05, .62, .36, .5, -8, lid=False)
    g = random.Random(4)
    for i in range(9):
        x, z = g.uniform(-.2, .2), g.uniform(-.14, .14)
        s(p, (x, .3, z), (x + g.uniform(-.1, .1), .52, z + g.uniform(-.07, .07)), .045, "cream")
    # teddy with a bandage in the armchair of the waiting mothers
    q = armchair(r, 2.35, -1.85, 65, "sage", .8)
    ball(q, (0, .64, .0), .13, "bronze", 6)
    ball(q, (0, .83, -.02), .1, "bronze", 7)
    for e in (-1, 1):
        ball(q, (e * .08, .91, -.01), .04, "bronze_d", 5)
        s(q, (e * .07, .57, -.06), (e * .11, .56, -.26), .07, "bronze")
    rev(q, [(.83, .105), (.88, .095)], (0, 0, -.02), "white", 7)
    rug(r, -.7, -.4, 2.5, 1.25, "salmon_d cream sage_d")
    col(r, "Shelf", (2.85, 2.0, .48), (-1.5, 1, 2.25))
    col(r, "Cabinet", (1.75, 1.6, .52), (1.05, .8, 2.22))
    col(r, "Table", (.85, .85, 1.7), (2.4, .42, .25))
    col(r, "Chairs", (1.9, .55, .5), (-1.75, .28, -2.0))
    col(r, "Box", (.65, .4, .5), (.3, .2, -2.05), -8)
    col(r, "Chair", (.8, .9, .8), (2.35, .45, -1.85), 65)


@room("Room_Shop_Pub", (6, 2.2, 5), (-3, 1.55, -.9, .55))
def pub(r):
    """The pub: chairs already up, but one stool, the wide one, is still reserved for Bruno."""
    # back shelf with bottles and a mirror
    p = put(r, -.9, 2.3)
    cabinet(p, 3.6, .86, .4, "timber", 5)
    b(p, (3.6, .06, .26), (0, 1.42, .06), "timber_l", bevel=0)
    b(p, (3.6, 1.24, .05), (0, 1.47, .16), "timber_d", bevel=0)
    b(p, (3.76, .1, .34), (0, 2.12, .03), "timber_d timber timber_l", bevel=0)
    for e in (-1, 1):
        b(p, (.12, 1.26, .3), (e * 1.76, 1.46, .04), "timber", bevel=0)
    b(p, (1.0, .92, .04), (0, 1.52, .13), "brass", bevel=0)
    art(p, (0, 1.52, .11), FRONT, [rc(0, 0, .88, .8)], "glass", .012)
    art(p, (0, 1.52, .11), FRONT, [[(-.38, -.36), (-.2, -.36), (.2, .36), (.02, .36)]], "ceramic", .022)
    g = random.Random(3)
    for y in (.86, 1.45):
        for i in range(14):
            x = -1.55 + i * .235
            if abs(x) < .6 and y > 1 or g.random() < .16 or abs(x) < .2:
                continue
            bottle(p, (x, y, -.02 + .04 * (i % 2)), g.choice(("green", "bronze", "green_d", "glass", "red_d")), g.uniform(.28, .38), 5, .045)
    # bar with taps
    p = put(r, -.75, 1.05)
    b(p, (3.3, .98, .5), (0, .5, 0), "timber_d timber timber", bevel=.02)
    b(p, (3.5, .07, .66), (0, 1.02, -.04), "wood_d wood wood_l", bevel=0)
    art(p, (0, 0, -.25), FRONT, [rc(-1.3 + i * .65, .56, .55, .66) for i in range(5)], "timber_l", .013)
    art(p, (0, 0, -.25), FRONT, [rc(-1.3 + i * .65, .56, .4, .5) for i in range(5)], "timber", .023)
    b(p, (3.3, .1, .05), (0, .1, -.27), "brass", bevel=0)
    c(p, .07, .34, (-.25, 1.2, .05), "brass", 8)
    c(p, .055, .66, (-.25, 1.4, .05), "brass", 8, "x")
    for i in range(3):
        x = -.49 + i * .24
        s(p, (x, 1.4, .02), (x, 1.36, -.1), .035, "brass_l")
        s(p, (x, 1.42, .05), (x, 1.62, .02), .035, ("red", "cream", "green")[i])
    for x, z in ((.45, -.1), (.62, .02), (-1.05, -.12)):
        rev(p, [(0, .05), (.15, .06), (.13, .04)], (x, 1.05, z), "glass", 7)
    rev(p, [(0, .08), (.07, .17), (.055, .12)], (1.12, 1.055, -.08), "wood_d wood_l", 9)              # his nuts
    for i in range(5):
        ball(p, (1.12 + math.cos(i * 1.3) * .08, 1.12, -.08 + math.sin(i * 1.3) * .08), .04, "bronze", 5)
    b(p, (.3, .16, .02), (1.12, 1.13, -.32), "cream", bevel=0, rot=(-12, 0, 0))
    text(p, "BRUNO", (1.12, 1.13, -.332), (0, .2, -1), .035, "red_d", .22, .012)
    # his stool: twice as wide, iron legs, helmet hook
    c(r, .34, .09, (2.05, .7, .75), "velvet", 11)
    c(r, .36, .05, (2.05, .64, .75), "brass", 11)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        s(r, (2.05 + math.cos(a) * .2, .64, .75 + math.sin(a) * .2), (2.05 + math.cos(a) * .3, 0, .75 + math.sin(a) * .3), .07, "iron")
    hoop(r, .27, .02, (2.05, .22, .75), "iron", 8, 4)
    # barrels at the right wall
    for x, y, z in ((2.55, .36, 2.05), (2.55, .36, 1.3), (2.55, .89, 1.68)):
        q = bev.grp("set", r, (x, y, z), rot_y=90)
        rev(q, [(-.4, .28), (-.14, .35), (.14, .35), (.4, .28)], (0, 0, 0), "wood wood_d", 10, tone=lambda k, i: i % 2, axis="z")
        for zz, R in ((-.28, .322), (.28, .322)):
            rev(q, [(zz - .03, R), (zz + .03, R)], (0, 0, 0), "iron", 10, axis="z")
        c(q, .24, .03, (0, 0, -.4), "wood_l", 10, "z")
        c(q, .03, .12, (0, -.14, -.45), "brass", 6, "z")
    boxes(r, [(.7, .1, .1, 2.55, 0, z, 0) for z in (1.0, 1.6, 1.75, 2.36)], "timber_d")
    # round tables by the window, low; chairs on one of them
    for x, z in ((-2.2, -1.75), (.2, -1.8)):
        c(r, .5, .05, (x, .74, z), "wood_d wood_l", 12, tone=lambda f: 1 if f.normal.y > .5 else 0)
        c(r, .06, .7, (x, .37, z), "iron", 7)
        c(r, .28, .05, (x, .025, z), "iron", 9)
    chair(r, -2.2, -2.14, 180, "wood", y=0)
    chair(r, -1.42, -1.78, 85, "wood")
    chair(r, .2, -1.8, 24, "wood", rot=(180, 0, 0), y=1.22)
    chair(r, 1.0, -1.95, 70, "wood")
    for i, (x, z) in enumerate(((-2.35, -1.62), (-2.05, -1.9))):
        rev(r, [(0, .05), (.15, .06), (.13, .04)], (x, .765, z), ("glass", "brass")[i], 7)
    art(r, (-2.2, .765, -1.72), UP, [rc(x_, y_, .07, .1) for x_, y_ in ((-.05, .05), (.05, .0), (.12, .1))], "white", .012, (.2, 0, 1))
    # piano at the right
    p = put(r, 2.55, -1.15, 90)
    b(p, (1.35, 1.12, .42), (0, .58, .12), "timber_d timber timber_l", bevel=.02)
    b(p, (1.35, .1, .3), (0, .68, -.2), "timber_d timber timber_l", bevel=0)
    b(p, (1.2, .03, .16), (0, .74, -.24), "white", bevel=0)
    boxes(p, [(.035, .03, .09, -.54 + i * .084, .75, -.2, 0) for i in range(14) if i % 7 not in (2, 6)], "black")
    for e in (-1, 1):
        s(p, (e * .6, 0, -.28), (e * .6, .66, -.28), .08, "timber")
    b(p, (.3, .22, .02), (-.1, .98, -.12), "paper", bevel=0, rot=(12, 0, 0))
    lamp(p, r, (.45, 1.14, .1), .36)
    stool(r, 1.88, -1.2, .5)
    col(r, "Shelf", (3.7, 2.1, .45), (-.9, 1.05, 2.3))
    col(r, "Bar", (3.5, 1.1, .66), (-.75, .55, 1.03))
    col(r, "Barrels", (.85, 1.3, 1.5), (2.55, .65, 1.68))
    col(r, "Stool", (.6, .7, .6), (2.05, .35, .75))
    col(r, "Piano", (.75, 1.15, 1.4), (2.55, .57, -1.15))
    for x, z in ((-2.2, -1.75), (.2, -1.8)):
        col(r, "Table", (.9, .75, .9), (x, .38, z))


@room("Room_Shop_Print", (6, 2.2, 5), (-3, 1.3, -1.1, .5))
def printer(r):
    """The printer: he printed STAY CALM for the mayor, and LEAVE for everybody else."""
    # iron hand press
    p = put(r, 1.95, 1.55, 40)
    for e in (-1, 1):
        b(p, (.2, 1.75, .3), (e * .55, .92, .1), "iron iron iron_l", bevel=.03)
        b(p, (.32, .1, 1.1), (e * .5, .05, -.1), "iron iron iron_l", bevel=0)
    b(p, (1.4, .3, .4), (0, 1.86, .1), "iron iron iron_l", bevel=.05)
    prismz(p, [(-.4, 1.98), (.4, 1.98), (.2, 2.14), (-.2, 2.14)], -.02, .2, "brass")
    b(p, (.92, .12, 1.25), (0, .78, -.2), "steel_d steel steel", bevel=0)
    b(p, (.8, .03, .8), (0, .85, -.3), "cream", bevel=0)
    text(p, "LEAVE", (0, .866, -.3), UP, .09, "black", .26, .013, up=(0, 0, 1))
    b(p, (.86, .1, .66), (0, 1.24, .1), "iron_l", bevel=0)
    c(p, .08, .5, (0, 1.5, .1), "brass", 8)
    s(p, (0, 1.42, .1), (-.72, 1.42, -.28), .05, "steel")
    ball(p, (-.76, 1.42, -.3), .07, "red", 6)
    # type cases at the back
    p = put(r, -1.75, 2.2)
    cabinet(p, 1.9, .95, .56, "wood", 0, drawers=4)
    q = bev.grp("set", p, (0, 1.18, .02), rot=(-38, 0, 0))
    b(q, (1.8, .06, .66), (0, 0, 0), "timber", bevel=0)
    g = random.Random(2)
    P = [rc(-.8 + i * .178, -.24 + j * .16, .15, .13) for i in range(10) for j in range(4)]
    art(q, (0, .03, 0), UP, P, "timber_d steel bronze_d", .013, (0, 0, 1), tones=[g.randrange(3) for _ in P])
    for e in (-1, 1):
        s(p, (e * .8, .93, .2), (e * .8, 1.36, .24), .06, "timber")
    # paper shelf
    p = put(r, .0, 2.25)
    ys = shelf(p, 1.3, 1.6, .46, 4, "timber")
    for j, y in enumerate(ys):
        for i in range(2):
            if (i, j) != (1, 2):
                paperpile(p, (-.3 + i * .6, y, 0), (4, 3, 5, 3)[(i + j) % 4], .46, .32, i + j * 3, ("paper cream_d", "salmon cream", "cream paper")[(i + j) % 3])
    for i, k in enumerate(("red_d", "black", "blue_d")):
        c(p, .085, .16, (-.4 + i * .24, 1.69, 0), k, 8)
        c(p, .088, .03, (-.4 + i * .24, 1.77, 0), "steel", 8)
    # drying line with posters over the back corner
    s(r, (-2.9, 0, 1.6), (-2.9, 2.18, 1.6), .06, "timber")
    s(r, (.9, 0, 1.75), (.9, 2.18, 1.75), .06, "timber")
    b(r, (.3, .06, .3), (-2.85, .03, 1.62), "timber_d", bevel=0)
    b(r, (.3, .06, .3), (.9, .03, 1.75), "timber_d", bevel=0)
    pts = sag((-2.9, 2.12, 1.6), (.9, 2.12, 1.75), .06, 6)
    rope(r, pts, .018, "black")
    for i, (x, k, word) in enumerate(((-2.4, "white", "CALM"), (-1.75, "white", "CALM"), (-1.1, "mustard", "BULL"), (-.45, "white", "LEAVE"), (.25, "salmon", "DANCE"))):
        z = 1.6 + (x + 2.9) / 3.8 * .15
        q = (x + 2.9) / 3.8
        y = 2.13 - .24 * q * (1 - q)
        b(r, (.46, .6, .014), (x, y - .29, z), k, bevel=0, rot=(3 * (-1) ** i, 0, 0))
        text(r, word, (x, y - .17, z - .02), FRONT, .06, "black" if i != 2 else "red_d", .24, .016)
        art(r, (x, y - .38, z - .02), FRONT, [bar(-.15, .06 - j * .08, (.15, .15, .06)[j], .06 - j * .08, .025) for j in range(3)] if i != 2 else bull(.2), "black" if i != 2 else "red_d", .016)
    # cutting table on the right
    p = put(r, 2.5, -.75, 90)
    table(p, 1.7, .85, .84, "wood", legw=.1)
    paperpile(p, (-.35, .84, -.05), 5, .55, .4, 4)
    b(p, (.5, .012, .36), (-.35, 1.095, -.05), "white", bevel=0, rot_y=5)
    text(p, "STAY", (-.35, 1.103, .02), UP, .06, "black", .24, .013, up=(0, 0, 1))
    text(p, "CALM", (-.35, 1.103, -.12), UP, .06, "black", .24, .013, up=(0, 0, 1))
    b(p, (.5, .06, .5), (.45, .87, 0), "iron", bevel=0)
    b(p, (.05, .28, .56), (.2, 1.0, -.02), "steel", bevel=0)
    log(p, (.3, .945, .16), (.7, .945, .16), .06, "black steel", 8)
    lamp(p, r, (-.72, .84, .28), .45)
    stool(r, 1.75, -1.5, .5)
    # bundles for the paper boys, low, by the window
    for i, (x, z, n, k) in enumerate(((-2.55, -2.0, 5, 6), (-1.85, -2.1, 7, -8), (-1.2, -1.95, 3, 14))):
        for j in range(n):
            b(r, (.5, .1, .38), (x, .05 + j * .1, z), ("paper", "cream_d")[j % 2], rot_y=k + (j % 3 - 1) * 4)
        s(r, (x, .1 * n + .005, z - .19), (x, .1 * n + .005, z + .19), .025, "red")
    for x in (-.35, .1):
        c(r, .2, .42, (x, .21, -2.05 + x * .2), "iron", 9)
        c(r, .17, .02, (x, .425, -2.05 + x * .2), "black" if x < 0 else "red_d", 9)
    flat(r, [([(.35, -2.2), (.7, -2.35), (1.05, -2.1), (.9, -1.75), (.5, -1.8)], "black")], .036)       # spilled ink and a cat that walked through
    flat(r, [(dsc(.9 - .24 * i, -1.62 + .07 * i + .07 * (i % 2), .035, 5), "black") for i in range(7)], .036)
    # his bicycle bag and coat
    s(r, (2.62, 0, -2.15), (2.62, 1.0, -2.15), .05, "wood_l")
    b(r, (.42, .34, .16), (2.4, .2, -2.1), "leather", rot=(-8, 30, 0))
    chair(r, 1.9, -2.12, 200, "wood_l")
    col(r, "Press", (1.45, 2, 1.2), (1.95, 1, 1.55), 40)
    col(r, "Cases", (1.95, 1.4, .6), (-1.75, .7, 2.2))
    col(r, "Shelf", (1.35, 1.8, .48), (0, .9, 2.25))
    col(r, "Table", (.85, .9, 1.7), (2.5, .45, -.75))
    col(r, "Paper", (1.9, .55, .5), (-1.9, .28, -2.02))
    col(r, "Ink", (.85, .45, .45), (-.12, .22, -2.05))


@room("Room_Shop_Pharmacy", (6, 2.2, 5), (-3, 1.7, -1.2, .3))
def pharmacy(r):
    """The pharmacist: bags with names stand ready, three of them were never fetched."""
    p = put(r, -.95, 2.25)
    cabinet(p, 3.9, .95, .5, "green", 0, drawers=0, lift_=.08)
    P = [rc(-1.71 + i * .38, .25 + j * .22, .34, .18) for i in range(10) for j in range(3)]
    art(p, (0, 0, -.25), FRONT, P, "sage", .013)
    art(p, (0, 0, -.25), FRONT, [rc(-1.71 + i * .38, .28 + j * .22, .14, .05) for i in range(10) for j in range(3)], "cream", .023)
    art(p, (0, 0, -.25), FRONT, [dsc(-1.71 + i * .38, .195 + j * .22, .024, 5) for i in range(10) for j in range(3)], "brass", .03)
    ys = shelf(put(p, 0, .06), 3.9, 1.2, .34, 3, "green", y=.95, plinth=.02)
    g = random.Random(5)
    for j, y in enumerate(ys):
        x = -1.8
        while x < 1.8:
            if abs(x) < .36 and j > 0 or g.random() < .14:
                x += .2
                continue
            if j == 1:
                bottle(p, (x, y, .05), g.choice(("bronze", "green", "blue", "bronze")), g.uniform(.2, .28), 5, .05)
                x += .25
            else:
                jars(p, (x,), y, .05, g.choice(("white", "ceramic", "white", "dove")), g.uniform(.2, .27), .07, "brass")
                x += .27
    b(p, (.6, .6, .05), (0, 1.72, -.04), "white", bevel=0)
    art(p, (0, 1.72, -.065), FRONT, [rc(0, 0, .42, .14), rc(0, 0, .14, .42)], "green", .013)
    # ladder on its rail
    q = bev.grp("set", r, (1.25, 0, 1.72), rot=(9, 0, 0))
    for e in (-1, 1):
        s(q, (e * .2, 0, 0), (e * .2, 2.0, 0), .05, "wood_l")
    for i in range(6):
        s(q, (-.2, .25 + i * .3, 0), (.2, .25 + i * .3, 0), .035, "wood")
    # counter: scale, mortar, the bags
    p = put(r, -.9, .72)
    b(p, (3.2, .9, .6), (0, .46, 0), "timber_d timber timber", bevel=.02)
    b(p, (3.34, .06, .7), (0, .94, 0), "stone_d stone_l white", bevel=0)
    art(p, (0, 0, -.3), FRONT, [rc(-1.2 + i * .6, .46, .52, .7) for i in range(5)], "timber_l", .013)
    art(p, (0, 0, -.3), FRONT, [rc(-1.2 + i * .6, .46, .38, .54) for i in range(5)], "timber", .023)
    c(p, .12, .04, (-1.1, .99, 0), "brass", 9)                                        # scale
    s(p, (-1.1, .98, 0), (-1.1, 1.42, 0), .03, "brass")
    s(p, (-1.38, 1.36, 0), (-.82, 1.42, 0), .025, "brass_l")
    for x, y in ((-1.36, 1.12), (-.84, 1.18)):
        for q_ in (-1, 1):
            s(p, (x, y + .24, 0), (x + q_ * .08, y - .015, 0), .01, "brass")
        rev(p, [(-.03, .03), (.0, .11), (-.01, .06)], (x, y, 0), "brass_l", 8)
    rev(p, [(0, .07), (.04, .06), (.16, .1), (.13, .07)], (-.4, .97, -.05), "white", 9)
    s(p, (-.38, 1.05, -.05), (-.28, 1.25, -.1), .035, "white")
    for i, (x, w) in enumerate(((.1, "ROSA"), (.44, "OTTO"), (.78, "MIA"), (1.14, "BRUNO"))):
        big = 1.35 if i == 3 else 1
        rev(p, [(0, .1 * big), (.22 * big, .11 * big), (.25 * big, .06 * big)], (x, .97, -.04), "paper", 4, rot=(0, 45, 0))
        text(p, w, (x, .97 + .12 * big, -.04 - .078 * big), (0, 0.0, -1), .024 * big, "red_d", .22, .016)
    # right wall: glass cabinet of poisons, weighing machine
    p = put(r, 2.62, 1.45, 90)
    cabinet(p, 1.3, .7, .5, "green", 2)
    b(p, (1.2, 1.2, .4), (0, 1.32, .02), "glass_d", bevel=0)
    boxes(p, [(.06, 1.24, .44, e * .6, .7, .02, 0) for e in (-1, 0, 1)] + [(1.26, .06, .44, 0, y, .02, 0) for y in (1.1, 1.5, 1.9)], "green_d")
    for j, y in enumerate((.72, 1.16, 1.56)):
        art(p, (0, y, -.18), FRONT, [rc(-.45 + i * .16 + (.09 if i > 2 else 0), .11, .09, .2) for i in range(6)], "red_l brass_l ceramic", .012, tones=[(i + j) % 3 for i in range(6)])
    p = put(r, 2.5, .15, 90)
    b(p, (.5, .1, .6), (0, .05, 0), "iron iron iron_l", bevel=0)
    b(p, (.36, .02, .3), (0, .11, -.1), "steel", bevel=0)
    b(p, (.14, 1.2, .14), (0, .7, .2), "red_d red red_l", bevel=0)
    clock(p, (0, 1.45, .15), .22, 3, "red", "white")
    # waiting bench, plant, umbrella stand low at the front
    p = put(r, -1.6, -2.1, 180)
    b(p, (1.9, .06, .42), (0, .44, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.07, .42, .36, e * .8, 0, 0, 0) for e in (-1, 1)], "iron")
    b(p, (.32, .24, .16), (-.55, .59, 0), "leather", bevel=0, rot_y=10)
    b(p, (.24, .02, .3), (.1, .48, .0), "paper", rot_y=14)
    plant(r, -.15, -2.05, 0, .2, .32, "ivy green", 8, .62)
    p = put(r, 2.45, -1.7, 90)                                                       # small table: tea for those who wait
    table(p, 1.0, .6, .62, "timber", cloth_="white")
    rev(p, [(0, .08), (.07, .11), (.15, .06), (.18, .02)], (-.05, .635, .0), "ceramic", 8)
    s(p, (-.15, .7, 0), (-.24, .78, 0), .03, "ceramic")
    mug(p, (.22, .635, -.08), "white")
    mug(p, (.3, .635, .12), "white")
    lamp(p, r, (-.36, .62, .12), .4)
    crate(r, 1.35, -2.1, .55, .4, .45, -10, key="white cream_d cream")
    art(put(r, 1.35, -2.1, -10), (0, .435, 0), UP, [rc(0, 0, .26, .08), rc(0, 0, .08, .26)], "red_l", .013, (0, 0, 1))
    col(r, "Shelf", (3.95, 2.15, .55), (-.95, 1.07, 2.25))
    col(r, "Counter", (3.3, 1.2, .7), (-.9, .6, .72))
    col(r, "Cabinet", (.55, 1.95, 1.35), (2.62, .97, 1.45))
    col(r, "Scale", (.6, 1.6, .5), (2.5, .8, .15))
    col(r, "Bench", (1.9, .5, .45), (-1.6, .25, -2.1))
    col(r, "Table", (.6, .65, 1.0), (2.45, .33, -1.7))


@room("Room_Shop_Tailor", (6, 2.2, 5), (-3, 1.35, -1.1, .45))
def tailor(r):
    """The tailor: a singlet of record width lies on the table, half sewn."""
    KEYS = ("red", "dove", "mustard", "sage", "velvet", "cream", "blue_d", "salmon")
    p = put(r, -1.55, 2.25)
    ys = shelf(p, 2.8, 1.95, .46, 5, "timber")
    n = 0
    for j, y in enumerate(ys):
        for i in range(6):
            n += 1
            if (i, j) in ((2, 1), (5, 3), (0, 4), (3, 4)):
                continue
            k = KEYS[(i * 3 + j * 5) % 8]
            log(p, (-1.13 + i * .45, y + .1, -.21), (-1.13 + i * .45, y + .1, .18), .1, f"{k} cream_d", 7)
    # three mannequins
    def mannequin(x, z, yaw, coat, trim=None, skirt=False):
        q = put(r, x, z, yaw)
        c(q, .2, .04, (0, .02, 0), "timber_d", 8)
        s(q, (0, .02, 0), (0, .85, 0), .05, "timber")
        prof = [(.78, .24 if skirt else .16), (.98, .15), (1.12, .125), (1.34, .185), (1.5, .16), (1.56, .06), (1.64, .05)] if not skirt else [(.38, .34), (.78, .24), (1.08, .125), (1.32, .175), (1.48, .15), (1.55, .055), (1.63, .05)]
        rev(q, prof, (0, 0, 0), f"{coat} {trim or coat}", 8, tone=lambda k, i: 1 if i in (6,) and trim or k > 4 else 0)
        ball(q, (0, 1.665, 0), .05, "brass", 6)
        return q
    mannequin(.3, 2.15, 10, "blue_d", "cream")
    mannequin(1.0, 2.2, -8, "velvet", "brass", True)
    q = mannequin(2.6, 1.05, 78, "sage", "cream")
    boxes(q, [(.02, .5, .05, .1 * e, 1.0, -.15, 0) for e in (-1, 1)], "brass_l")               # tape around its neck
    # mirror
    p = put(r, 2.13, 2.06, 32)
    b(p, (.9, 1.9, .06), (0, 1.02, 0), "brass", bevel=0)
    art(p, (0, 1.02, -.03), FRONT, [rc(0, 0, .76, 1.74)], "glass", .012)
    art(p, (0, 1.02, -.03), FRONT, [[(-.34, -.7), (-.16, -.7), (.3, .5), (.3, .8), (.22, .8)]], "ceramic", .022)
    b(p, (1.0, .08, .4), (0, .04, 0), "timber_d", bevel=0)
    prismz(p, [(-.4, 1.95), (.4, 1.95), (0, 2.16)], -.04, .04, "brass")
    # cutting table with the great singlet
    p = put(r, 2.3, -.75, 90)
    table(p, 2.1, 1.1, .84, "wood", legw=.09)
    art(p, (-.05, .84, 0), UP, [[(-.7, -.42), (.7, -.42), (.62, .1), (.44, .14), (.36, .48), (.2, .48), (.14, .2), (-.14, .2), (-.2, .48), (-.36, .48), (-.44, .14), (-.62, .1)]], "red", .014, (0, 0, 1))
    art(p, (-.05, .84, -.06), UP, bull(.42, .02, -.06), "brass_l", .025, (0, 0, 1))
    art(p, (-.05, .84, 0), UP, [bar(-.66, -.36, -.4, -.36, .02), bar(-.3, -.36, -.05, -.36, .02), bar(.05, -.36, .3, -.36, .02)], "white", .025, (0, 0, 1))
    tube(p, [(.62, .86, -.3), (.78, .86, -.1), (.7, .86, .15), (.86, .86, .36)], .014, "mustard", 4)
    for e in (-1, 1):                                                                # scissors
        s(p, (-.9, .86, .1 + e * .04), (-.78, .86, .42 - e * .04), .025, "steel")
    ball(p, (.9, .88, -.35), .06, "red_l", 6)
    lamp(p, r, (-.9, .84, -.38), .42)
    stool(r, 1.6, -1.95, .5)
    # sewing machine at the window
    p = put(r, -2.2, -2.07, 180)
    table(p, 1.1, .55, .66, "wood", "iron")
    b(p, (.5, .06, .2), (0, .69, 0), "black", bevel=0)
    b(p, (.1, .24, .12), (.18, .83, 0), "black", bevel=0)
    b(p, (.46, .1, .1), (0, .96, 0), "black", bevel=0)
    b(p, (.06, .2, .07), (-.19, .84, 0), "black", bevel=0)
    art(p, (.0, .96, -.05), FRONT, [bar(-.14, 0, .14, 0, .03)], "brass_l", .012)
    c(p, .1, .03, (.26, .93, 0), "steel", 9, "x")
    b(p, (.34, .03, .3), (-.3, .69, -.1), "dove", bevel=0, rot_y=12)
    hoop(p, .2, .02, (.3, .26, 0), "iron", 9, 3, "x")
    stool(r, -1.25, -2.15, .46, .19)
    # basket of buttons and cloth, box of finished things with a ribbon
    rev(r, [(0, .2), (.26, .27), (.24, .22)], (-.6, 0, -2.2), "wood_l wood_d", 9, tone=lambda k, i: i % 2)
    shrub(r, (-.6, .24, -2.2), (.2, .1, .2), "salmon_d salmon cream", 4)
    for i, (w, k) in enumerate(((.62, "dove"), (.5, "cream"), (.36, "salmon"))):
        b(r, (w, .18, w * .7), (.35, .09 + i * .18, -2.2), k, bevel=0, rot_y=i * 9 - 6)
        b(r, (w * .16, .18, w * .7 + .03), (.35, .102 + i * .18, -2.2), "red" if i != 2 else "white", bevel=0, rot_y=i * 9 - 6)
    rug(r, -.75, -.3, 2.4, 1.2, "sage_d cream dove_d")
    col(r, "Shelf", (2.85, 1.95, .48), (-1.55, .97, 2.25))
    col(r, "Dummies", (1.2, 1.7, .5), (.65, .85, 2.17))
    col(r, "Mirror", (1.0, 2, .4), (2.13, 1, 2.06), 32)
    col(r, "Dummy", (.45, 1.7, .45), (2.6, .85, 1.05))
    col(r, "Table", (1.1, .85, 2.1), (2.3, .42, -.75))
    col(r, "Sewing", (1.1, .9, .55), (-2.2, .45, -2.07))
    col(r, "Boxes", (.65, .55, .5), (.35, .28, -2.2))


# ================================================================ flats

@room("Room_Flat_Kitchen", (6, 2.2, 5), (-3, 1.4, -.55, .95))
def kitchen(r):
    """A family of three: the table is laid, the soup went cold, the child's height is marked on the cupboard."""
    # tiled stove
    p = put(r, -2.2, 2.05)
    b(p, (1.2, .84, .74), (0, .44, 0), "ceramic_d ceramic ceramic", bevel=.02)
    b(p, (1.26, .06, .8), (0, .88, 0), "iron iron iron_l", bevel=0)
    art(p, (0, 0, -.37), FRONT, [rc(-.3, .5, .44, .4), rc(.3, .62, .42, .2), rc(.3, .3, .42, .26)], "iron", .013)
    boxes(p, [(.2, .03, .05, -.3, .66, -.4, 0), (.2, .03, .05, .3, .7, -.4, 0)], "brass")
    b(p, (.3, 1.3, .3), (.36, 1.55, .2), "ceramic_d ceramic ceramic", bevel=0)
    rev(p, [(0, .17), (.2, .17), (.2, .18), (.23, .15), (.24, .03), (.27, .04)], (-.28, .91, -.05), "red red_d", 7, tone=lambda k, i: 1 if k > 1 else 0)
    c(p, .13, .05, (.26, .93, -.16), "iron", 9)
    s(p, (.26, .95, -.28), (.26, .97, -.5), .03, "iron")
    # sink and dresser with plates
    p = put(r, -.95, 2.12)
    cabinet(p, 1.2, .86, .6, "sage", 2)
    b(p, (.6, .03, .4), (0, .868, -.02), "white", bevel=0)
    b(p, (.48, .02, .3), (0, .888, -.02), "ceramic_d", bevel=0)
    tube(p, [(0, .86, .22), (0, 1.12, .22), (0, 1.14, .06), (0, 1.05, .04)], .02, "brass", 4)
    plate(p, (.42, .86, -.02), "white", .12)
    p = put(r, .55, 2.15)
    cabinet(p, 1.6, .9, .54, "timber", 3, drawers=1)
    ys = shelf(put(p, 0, .1), 1.5, 1.15, .28, 2, "timber", y=.9, plinth=.05)
    for y in ys:
        for i in range(5):
            c(p, .12, .02, (-.56 + i * .28, y + .13, .16), ("white", "dove", "white", "ceramic", "white")[i], 9, rot=(78, 0, 0))
    jars(p, (-.6, -.42, .3, .5), .9, -.1, "cream red_l dove mustard", .2, .07, "wood_l")
    art(p, (-.8 , 0, 0), (-1, 0, 0), [bar(-.1, .3 + i * .13, .06, .3 + i * .13, .02) for i in range(4)], "white", .013)
    # ice box with drawing on it
    p = put(r, 2.05, 2.1)
    b(p, (.8, 1.5, .66), (0, .8, 0), "cream_d cream white", bevel=.05)
    bx(p, (.7, .08, .56), (0, .04, 0), "timber_d")
    art(p, (0, 0, -.33), FRONT, [rc(0, .5, .7, .72), rc(0, 1.2, .7, .56)], "white", .013)
    boxes(p, [(.04, .22, .05, -.28, .6, -.36, 0), (.04, .16, .05, -.28, 1.08, -.36, 0)], "steel")
    art(p, (.08, 1.2, -.33), FRONT, [rc(0, 0, .36, .28)], "paper", .024)
    art(p, (.08, 1.2, -.33), FRONT, [dsc(.12, .08, .035, 6), [(-.15, -.1), (-.01, -.1), (-.01, .0), (-.15, .0)], [(-.17, .0), (.01, .0), (-.08, .09)], bar(.06, -.1, .06, -.02, .015), dsc(.06, .0, .02, 5)], "brass_l dove red_l", .035, tones=[0, 1, 2, 2, 2])
    b(p, (.5, .24, .36), (0, 1.67, 0), "wood_d wood wood_l", bevel=0)
    # right wall: larder shelf with preserves, broom
    p = put(r, 2.72, .75, 90)
    ys = shelf(p, 1.5, 1.7, .4, 4, "wood")
    for j, y in enumerate(ys):
        jars(p, [-.52 + i * .34 for i in range(4) if (i + j * 2) % 7 != 4], y, 0, ("red_l leaf mustard", "ivy sage velvet", "leaf_l red cream", "dove cream sage")[j], .24, .085, "cream")
    bottle(p, (-.4, 1.7, 0), "green", .32)
    rev(p, [(0, .1), (.2, .17), (.17, .13)], (.3, 1.7, 0), "wood_l wood_d", 8, tone=lambda k, i: i % 2)
    s(r, (2.75, .25, -.28), (2.86, 1.6, -.28), .035, "wood_l")
    b(r, (.12, .28, .34), (2.74, .14, -.28), "straw", bevel=0, taper=.5)
    # the table: three plates, one small chair with a cushion
    X, Z = 1.35, -1.6
    p = put(r, X, Z)
    table(p, 1.7, .95, .76, "wood", cloth_="awning_w")
    for x, z in ((-.5, -.2), (.5, -.2), (0, .24)):
        plate(p, (x, .775, z), "white", .13)
        c(p, .085, .012, (x, .795, z), "leaf", 8)
        boxes(p, [(.018, .012, .15, x + .19, .757, z - .06, 0)], "steel")
    rev(p, [(0, .1), (.1, .16), (.16, .15), (.14, .11)], (.02, .772, -.12), "ceramic", 9)
    b(p, (.3, .1, .14), (-.62, .82, .24), "bronze_d bronze brass", bevel=.03)
    rev(p, [(0, .04), (.1, .06), (.18, .03), (.2, .04)], (.66, .76, .28), "dove", 7)
    blooms(p, [(.62, .99, .28), (.71, .98, .25), (.67, 1.01, .33)], .06, "leaf_l salmon red_l", 2)
    chair(r, X - 1.12, Z - .1, -90, "wood_l")
    chair(r, X + 1.12, Z - .1, 84, "wood_l")
    q = chair(r, X + .1, Z - .62, 176, "red_l")
    b(q, (.38, .12, .36), (0, .53, 0), "dove", bevel=.03)
    # low by the window: bench with laundry, crate of potatoes, cat bowl
    p = put(r, -2.15, -2.05)
    b(p, (1.4, .06, .5), (0, .45, 0), "wood_d wood wood_l", bevel=0)
    boxes(p, [(.06, .44, .42, e * .6, 0, 0, 0) for e in (-1, 1)], "wood_d")
    rev(p, [(0, .2), (.2, .28), (.18, .22)], (-.25, .48, 0), "wood_l wood_d", 9, tone=lambda k, i: i % 2)
    shrub(p, (-.25, .66, 0), (.21, .12, .19), "cream_d cream white", 4)
    plant(p, .4, 0, .48, .11, .16, "ivy grass", 6, .3)
    p = crate(r, -.95, -2.1, .55, .32, .42, 8, lid=False)
    _p._fruit(p, 0, 0, .4, .3, .3, "wood wood_l stone_d", 4, .085, nx=2)
    rev(r, [(0, .11), (.06, .13), (.045, .09)], (-.35, 0, -2.2), "blue", 8)
    col(r, "Stove", (1.25, 1.1, .8), (-2.2, .55, 2.05))
    col(r, "Sink", (1.2, .9, .6), (-.95, .45, 2.12))
    col(r, "Dresser", (1.6, 2.05, .56), (.55, 1.02, 2.15))
    col(r, "Icebox", (.8, 1.6, .7), (2.05, .8, 2.1))
    col(r, "Shelf", (.42, 1.7, 1.5), (2.72, .85, .75))
    col(r, "Table", (1.7, .78, .95), (X, .39, Z))
    col(r, "Bench", (1.4, .6, .5), (-2.15, .3, -2.05))


@room("Room_Flat_Bedroom", (6, 2.2, 5), (-3, 1.2, -1.15, .3))
def bedroom(r):
    """A widow: one side of the bed is made since years, the suitcase is half packed."""
    # the bed stands along the back
    p = put(r, .15, 1.45, 90)
    p.rotation_euler = bev.conv((0, -90, 0))
    bed_(p, 1.7, 2.1, "timber", None, .42, 2, 1.15, .6)
    b(p, (.86, .12, 1.4), (-.43, .5, -.28), "velvet_d velvet velvet", bevel=.03)       # his side: tight
    b(p, (.8, .13, .9), (.42, .51, -.5), "velvet_d velvet velvet", bevel=.03, rot_y=7)   # her side: thrown back
    b(p, (.78, .09, .3), (.42, .53, .06), "cream", bevel=0, rot_y=9)
    # wardrobe
    p = put(r, -2.15, 2.12)
    cabinet(p, 1.6, 2.1, .66, "wood", 2, drawers=1)
    # dressing table with mirror, right wall
    p = put(r, 2.62, -.15, 90)
    cabinet(put(p, -.5, 0), .42, .74, .5, "wood", 0, drawers=3)
    cabinet(put(p, .5, 0), .42, .74, .5, "wood", 0, drawers=3)
    b(p, (1.5, .06, .56), (0, .765, 0), "wood_d wood_l wood_l", bevel=0)
    for e in (-1, 1):
        s(p, (e * .36, .78, .18), (e * .36, 1.3, .18), .045, "brass")
    q = bev.grp("set", p, (0, 1.32, .16), rot=(6, 0, 0))
    c(q, .42, .05, (0, 0, 0), "brass", 12, "z")
    art(q, (0, 0, -.025), FRONT, [dsc(0, 0, .36, 12)], "glass", .012)
    art(q, (0, 0, -.025), FRONT, [[(-.2, -.22), (-.08, -.28), (.2, .2), (.1, .27)]], "ceramic", .022)
    bottle(p, (-.5, .795, -.05), "salmon", .16)
    bottle(p, (-.38, .795, .05), "glass", .2)
    rev(p, [(0, .06), (.05, .08), (.07, .02)], (.4, .795, -.1), "ceramic", 8)
    p2 = put(p, .58, .1, 0, .795)
    b(p2, (.2, .28, .03), (0, .13, 0), "brass", rot=(12, 0, 0))
    art(p2, (0, .13, -.017), (0, .2, -1), [rc(0, 0, .14, .2)], "cream", .012)
    art(p2, (0, .13, -.017), (0, .2, -1), [dsc(0, .03, .035, 7), [(-.055, -.09), (.055, -.09), (.04, -.01), (-.04, -.01)]], "timber_d", .022)
    stool(r, 1.98, -.25, .46, .2, "velvet")
    # night tables on both sides
    p = put(r, 1.6, 2.28)
    cabinet(p, .5, .6, .4, "timber", 1, drawers=1)
    lamp(p, r, (0, .6, .03), .42)
    p = put(r, 2.55, 2.2)
    cabinet(p, .8, 1.1, .5, "timber", 0, drawers=4)
    picture(p, (-.1, 1.335, .12), .44, .5, "face", rot=(10, 0, 0))
    c(p, .035, .12, (.22, 1.16, -.05), "cream", 6)
    c(p, .035, .16, (-.3, 1.18, -.1), "cream", 6)
    rev(p, [(0, .04), (.12, .055), (.2, .03)], (.3, 1.1, .08), "dove", 7)
    # chest with the suitcase
    p = put(r, -2.0, -1.95)
    b(p, (1.3, .46, .6), (0, .25, 0), "timber_d timber timber_l", bevel=.03)
    boxes(p, [(.07, .47, .62, e * .45, .02, 0, 0) for e in (-1, 1)], "iron")
    q = put(p, .02, -.02, 5, .49)
    b(q, (.9, .16, .5), (0, .08, 0), "leather", bevel=0)
    b(q, (.8, .04, .4), (0, .165, 0), "cream_d", bevel=0)
    boxes(q, [(.34, .08, .32, -.2, .18, 0, 0), (.3, .06, .16, .2, .18, -.08, 1), (.3, .05, .14, .2, .18, .1, 2)], "dove salmon white")
    b(q, (.9, .5, .07), (0, .38, .3), "leather", bevel=0, rot=(16, 0, 0))
    art(q, (0, .38, .262), (0, .28, -1), [rc(0, 0, .8, .4)], "cream_d", .013)
    # chair with his coat, slippers for two, one pair never moved
    q = chair(r, -.55, -2.05, 160, "wood_l", seat="velvet")
    b(q, (.5, .46, .1), (0, .72, .2), "blue_d", bevel=.03)
    b(q, (.12, .4, .1), (.24, .6, .2), "blue_d", bevel=0)
    rug(r, .3, -.45, 2.3, 1.2, "dove_d cream velvet_d")
    for x, z, k, yaw in ((-1.15, .46, "leather", 5), (-1.0, .48, "leather", -4)):
        b(r, (.1, .07, .24), (x - .15, .06, z + .05), k, rot_y=yaw)
    p = put(r, 1.7, -2.1, 180)                                                       # knitting basket and low bench
    b(p, (1.2, .14, .5), (0, .4, 0), "sage_d sage sage", bevel=.04)
    boxes(p, [(.06, .34, .06, e * .5, 0, q_ * .18, 0) for e in (-1, 1) for q_ in (-1, 1)], "timber_d")
    ball(p, (-.2, .54, 0), .09, "red_l", 7)
    ball(p, (0, .53, .06), .075, "dove", 7)
    for e in (-1, 1):
        s(p, (-.3, .54, e * .04), (-.02, .7, -e * .06), .014, "steel")
    b(p, (.36, .04, .3), (.35, .49, 0), "red_l", bevel=0, rot_y=10)
    plant(r, 2.62, -2.12, 0, .18, .3, "ivy green", 7, .6)
    col(r, "Bed", (2.3, .8, 1.75), (.15, .4, 1.45))
    col(r, "Wardrobe", (1.65, 2.1, .7), (-2.15, 1.05, 2.12))
    col(r, "Dresser", (.56, 1.7, 1.5), (2.62, .85, -.15))
    col(r, "Drawers", (.8, 1.6, .5), (2.55, .8, 2.2))
    col(r, "Chest", (1.35, 1.0, .65), (-2.0, .5, -1.95))
    col(r, "Bench", (1.2, .5, .5), (1.7, .25, -2.1))


@room("Room_Flat_Parlour", (6, 2.2, 5), (-3, 1.5, -.95, .55))
def parlour(r):
    """Two old friends: the chess game stopped one move before mate."""
    p = put(r, -1.95, 2.27)
    ys = shelf(p, 2.0, 2.1, .42, 5, "timber")
    for j, y in enumerate(ys):
        books(p, -.92, (.9, .3, .9, .55, .9)[j], y, -.02, 10 + j, .3 if j % 2 == 0 else .27, w=(.08, .14))
    clock(p, (.62, ys[1] + .17, -.05), .15, 8.33, "brass", "white", 9)
    rev(p, [(0, .06), (.1, .1), (.22, .04), (.26, .06)], (.75, ys[3], -.02), "ceramic dove", 8, tone=lambda k, i: k % 2)
    # sofa below a picture
    q = armchair(r, .35, 2.02, 0, "green", .92, 2)
    b(q, (.36, .32, .12), (-.5, .66, .1), "mustard", bevel=.04, rot=(18, 10, 8))
    b(q, (.34, .3, .12), (.48, .65, .1), "velvet", bevel=.04, rot=(18, -12, -6))
    # tile stove in the corner
    p = put(r, 2.45, 2.0)
    b(p, (.95, .22, .85), (0, .11, 0), "stone_d stone stone_l", bevel=0)
    b(p, (.85, 1.3, .75), (0, .87, 0), "verdigris_d verdigris verdigris", bevel=.03)
    b(p, (.93, .1, .83), (0, 1.55, 0), "verdigris_d verdigris verdigris", bevel=0)
    b(p, (.66, .5, .56), (0, 1.84, 0), "verdigris_d verdigris verdigris", bevel=.03)
    b(p, (.76, .08, .66), (0, 2.12, 0), "verdigris_d verdigris verdigris", bevel=0)
    art(p, (0, 0, -.375), FRONT, [rc(-.27 + i * .27, .98 + j * .27, .23, .23) for i in range(3) for j in range(2)], "verdigris_d", .013)
    art(p, (0, 0, -.375), FRONT, [rc(0, .5, .4, .32)], "iron", .013)
    art(p, (-.425, 0, 0), (-1, 0, 0), [rc(-.24 + i * .24, .44 + j * .27, .2, .23) for i in range(3) for j in range(4)], "verdigris_d", .013)
    # right wall: gramophone cabinet and records
    p = put(r, 2.65, .75, 90)
    cabinet(p, 1.1, .74, .5, "timber", 2)
    b(p, (.42, .16, .4), (-.2, .82, 0), "timber_d timber timber_l", bevel=0)
    c(p, .17, .02, (-.2, .91, 0), "black", 11)
    c(p, .05, .024, (-.2, .912, 0), "red", 7)
    h = bev.grp("set", p, (-.3, .9, .12), rot=(-52, -30, 0))
    rev(h, [(0, .02), (.2, .05), (.38, .14), (.47, .27), (.43, .17), (.24, .03)], (0, 0, 0), "brass brass_l", 9, tone=lambda k, i: i % 2)
    boxes(p, [(.02, .3, .3, .2 + i * .035, .74, .02, i % 4) for i in range(8)], "red_d cream blue_d mustard_d")
    # chess by the lamp
    X, Z = 2.0, -1.65
    c(r, .42, .05, (X, .62, Z), "timber_l", 11)
    c(r, .06, .6, (X, .31, Z), "timber", 7)
    c(r, .26, .05, (X, .025, Z), "timber_d", 9)
    p = put(r, X, Z, 20, .645)
    b(p, (.46, .03, .46), (0, .012, 0), "timber_d", bevel=0)
    W = .05
    flat(p, [(rect(-.2 + i * W, -.2 + (i + 1) * W, -.2 + j * W, -.2 + (j + 1) * W), "cream" if (i + j) % 2 else "tile_d") for i in range(8) for j in range(8)], .04)
    for i, (x, z, k, hh) in enumerate(((0, 1, "white", .1), (2, 2, "white", .06), (3, 1, "white", .06), (5, 3, "white", .08), (6, 0, "white", .06), (1, 6, "black", .06), (3, 5, "black", .06), (4, 7, "black", .1), (6, 6, "black", .06), (5, 5, "black", .08))):
        rev(p, [(0, .018), (hh * .7, .008), (hh * .85, .014), (hh, 0)], (-.175 + x * W, .039, -.175 + z * W), k, 4)
    q = armchair(r, 1.12, -1.75, -78, "red", .8)
    b(q, (.42, .05, .5), (.1, .55, -.1), "mustard", bevel=0, rot_y=8)
    q = armchair(r, 2.44, -.62, 25, "dove", .8)
    rev(q, [(0, .03), (.09, .04), (.12, .035), (.14, .012)], (.35, .615, -.1), "timber", 6)
    # floor lamp beside the chess
    c(r, .16, .03, (2.72, .015, -2.2), "brass", 9)
    s(r, (2.72, .02, -2.2), (2.72, 1.35, -2.2), .03, "brass")
    lamp(r, r, (2.72, 1.2, -2.2), .44, "brass", .24)
    mug(r, (X - .3, .645, Z + .2), "white")
    mug(r, (X + .3, .645, Z - .16), "white")
    # low front: cat basket on a cushion, radio table, footstool, papers
    p = put(r, -2.3, -2.0, 0)
    table(p, 1.1, .55, .5, "timber")
    b(p, (.6, .34, .28), (-.1, .67, .02), "wood_d wood wood_l", bevel=.05)
    art(p, (-.1, .67, -.12), FRONT, [rc(-.12, .02, .26, .2)], "cream_d", .013)
    art(p, (-.1, .67, -.12), FRONT, [dsc(.16, .06, .045, 8), dsc(.16, -.07, .035, 8)], "brass_l", .013)
    paperpile(p, (.36, .5, 0), 2, .24, .3, 3)
    hoop(r, .27, .07, (-1.2, .1, -2.0), "wood_l", 10, 5)
    c(r, .27, .08, (-1.2, .06, -2.0), "salmon", 10)
    rev(r, [(-.05, .08), (.0, .17), (.08, .13), (.12, 0)], (-1.2, .14, -2.0), "leaf leaf_l", 8, tone=lambda k, i: i % 3 == 0)            # the cat stayed
    ball(r, (-1.36, .21, -2.08), .07, "leaf", 6)
    for e in (-1, 1):
        cone(r, (-1.36 + e * .035, .25, -2.08), .025, .06, "leaf", 3)
    p = put(r, -.3, -2.05, 12)
    b(p, (.55, .22, .42), (0, .24, 0), "red_d red red", bevel=.05)
    boxes(p, [(.05, .14, .05, e * .2, 0, q_ * .14, 0) for e in (-1, 1) for q_ in (-1, 1)], "timber_d")
    rug(r, -.55, -.2, 2.9, 1.4, "velvet mustard_d blue_d")
    col(r, "Shelf", (2.05, 2.1, .45), (-1.95, 1.05, 2.27))
    col(r, "Sofa", (1.85, .85, .78), (.35, .42, 2.02))
    col(r, "Stove", (.95, 2.1, .85), (2.45, 1.05, 2.0))
    col(r, "Cabinet", (.5, 1.1, 1.1), (2.65, .55, .75))
    col(r, "Chess", (.8, .65, .8), (X, .33, Z))
    col(r, "Chair", (.8, .85, .8), (1.12, .42, -1.75))
    col(r, "Chair", (.8, .85, .8), (2.44, .42, -.62), 25)
    col(r, "Table", (1.1, .8, .55), (-2.3, .4, -2.0))


@room("Room_Flat_Bath", (4.3, 2.2, 3.7), (-2.2, .95, -.85, .6))
def bath(r):
    """A couple: two toothbrushes, one duck, and the water still in the tub."""
    # tub on feet along the back
    p = put(r, -.75, 1.35)
    n = 12
    el = lambda a, b_, y: [(math.cos(2 * math.pi * i / n) * a, y, math.sin(2 * math.pi * i / n) * b_) for i in range(n)]
    R_ = [el(.62, .26, .16), el(.82, .37, .34), el(.88, .42, .66), el(.94, .47, .68), el(.94, .47, .72), el(.84, .38, .72), el(.8, .35, .54)]
    F = []
    for k in range(len(R_) - 1):
        for i in range(n):
            j = (i + 1) % n
            f = [R_[k][i], R_[k][j], R_[k + 1][j], R_[k + 1][i]]
            m0 = sum((Vector(q) for q in f), Vector()) / 4
            look = (0, 1, 0) if k == 4 else ((-m0.x, 0, -m0.z) if k == 5 else (m0.x, 0, m0.z) if k != 2 else (m0.x * .2, -1, m0.z * .2))
            F.append((f, "white" if k > 1 else "salmon", look))
    F.append((R_[6], "dove", (0, 1, 0)))
    F.append((R_[0], "salmon", (0, -1, 0)))
    skin(p, F, held=False)
    for e in (-1, 1):
        for q in (-1, 1):
            s(p, (e * .5, .22, q * .2), (e * .6, 0, q * .28), .08, "brass")
    ball(p, (.2, .57, .05), .06, "brass_l", 6)                                       # the duck
    ball(p, (.14, .65, .03), .038, "brass_l", 6)
    cone(p, (.11, .65, .02), .014, .04, "leaf", 3, rot=(0, 0, 90))
    for x, z in ((-.35, -.1), (-.5, .05), (-.3, .1), (-.55, -.12)):
        ball(p, (x, .55, z), .07, "white", 6)
    b(p, (.3, .03, 1.0), (-.05, .735, 0), "wood_d wood wood_l", bevel=0)
    b(p, (.12, .05, .08), (-.05, .77, -.12), "sage", bevel=0)
    # copper boiler
    p = put(r, 1.65, 1.4)
    b(p, (.62, .36, .6), (0, .18, 0), "iron iron iron_l", bevel=0)
    art(p, (0, .19, -.3), FRONT, [rc(0, 0, .3, .2)], "black", .013)
    rev(p, [(.36, .27), (1.62, .27), (1.78, .18), (1.84, .07)], (0, 0, 0), "bronze brass", 11, tone=lambda k, i: 1 if i % 3 == 0 else 0)
    for y in (.6, 1.4):
        rev(p, [(y - .025, .28), (y + .025, .28)], (0, 0, 0), "brass_l", 11)
    s(p, (0, 1.8, 0), (0, 2.18, 0), .1, "iron")
    tube(r, [(1.65, .95, 1.4), (.65, .95, 1.45), (.14, .95, 1.42), (.07, .84, 1.37)], .025, "brass", 5)
    # wash stand with mirror on the right
    p = put(r, 1.8, .2, 90)
    cabinet(p, .9, .78, .5, "sage", 2)
    rev(p, [(.76, .14), (.86, .22), (.86, .25), (.8, .12)], (0, 0, -.02), "white", 11)
    c(p, .17, .012, (0, .825, -.02), "ceramic_d", 11)
    b(p, (.62, .82, .05), (0, 1.55, .2), "wood_l", bevel=0)
    s(p, (-.28, .76, .2), (-.28, 1.2, .2), .04, "wood_l")
    s(p, (.28, .76, .2), (.28, 1.2, .2), .04, "wood_l")
    art(p, (0, 1.55, .175), FRONT, [rc(0, 0, .5, .7)], "glass", .013)
    art(p, (0, 1.55, .175), FRONT, [[(-.2, -.3), (-.08, -.3), (.2, .3), (.1, .3)]], "ceramic", .023)
    art(p, (.02, 1.5, .175), FRONT, [heart(0, 0, .08)], "red_l", .034)                      # lipstick
    c(p, .04, .1, (-.34, .83, .06), "dove", 7)
    for e, k in ((-1, "red_l"), (1, "blue")):
        s(p, (-.34, .84, .06), (-.34 + e * .04, 1.0, .06), .016, k)
    bottle(p, (.34, .78, .1), "glass", .18, label="salmon")
    lamp(p, r, (.36, .78, -.12), .3, shade=.09)
    # toilet
    p = put(r, 1.65, -.95, 90)
    rev(p, [(0, .15), (.2, .12), (.36, .2), (.4, .22)], (0, 0, -.08), "white", 9)
    c(p, .21, .035, (0, .415, -.08), "wood", 9)
    b(p, (.44, .34, .2), (0, .62, .2), "cream_d white white", bevel=.02)
    s(p, (0, .28, -.02), (0, .52, .2), .1, "white")
    b(p, (.12, .03, .05), (0, .8, .2), "brass", bevel=0)
    # low front: stool with towels, laundry basket, mat, scales
    p = put(r, -1.5, -1.5)
    b(p, (.7, .06, .4), (0, .42, 0), "white", bevel=0)
    boxes(p, [(.06, .4, .32, e * .28, 0, 0, 0) for e in (-1, 1)], "white")
    boxes(p, [(.42, .07, .3, -.06, .45 + i * .07, 0, i) for i in range(4)], "dove cream salmon cream")
    rev(r, [(0, .19), (.46, .25), (.44, .2)], (-.65, 0, -1.55), "wood_l wood_d", 10, tone=lambda k, i: i % 2)
    shrub(r, (-.65, .44, -1.55), (.2, .1, .2), "cream_d white dove", 6)
    b(r, (.34, .06, .32), (.25, .03, -1.6), "steel_d steel steel", bevel=0)
    c(r, .07, .012, (.25, .066, -1.68), "white", 8)
    flat(r, [(rect(-1.45, -.2, .05, .55), "dove"), ], .034)
    flat(r, [(rect(-1.37, -.28, .12 + i * .15, .17 + i * .15), "white") for i in range(3)], .044)
    # towel on a stand
    for e in (-1, 1):
        s(r, (-2.0, 0, 1.1 + e * .3), (-2.0, .95, 1.1 + e * .3), .04, "wood_l")
        s(r, (-2.16, .02, 1.1 + e * .3), (-1.84, .02, 1.1 + e * .3), .05, "wood_l")
    s(r, (-2.0, .93, .78), (-2.0, .93, 1.42), .035, "wood_l")
    b(r, (.07, .55, .4), (-2.0, .7, 1.1), "red_l", bevel=0)
    skin(r, [([(-2.04, .52 + i * .06, .9), (-2.04, .52 + i * .06, 1.3), (-2.04, .55 + i * .06, 1.3), (-2.04, .55 + i * .06, .9)], "white", (-1, 0, 0)) for i in range(2)])
    col(r, "Tub", (1.9, .75, .95), (-.75, .37, 1.35))
    col(r, "Boiler", (.65, 2, .6), (1.65, 1, 1.4))
    col(r, "Basin", (.5, 1.9, .9), (1.8, .95, .2))
    col(r, "Toilet", (.75, .75, .5), (1.65, .37, -.95))
    col(r, "Stool", (.7, .7, .4), (-1.5, .35, -1.5))
    col(r, "Basket", (.5, .5, .5), (-.65, .25, -1.55))


@room("Room_Flat_Kids", (5.75, 2.05, 4.9), (-3, 1.3, -.95, .55))
def kids(r):
    """Brother and sister: they packed the train, but had to leave the bull."""
    # bunk bed at the back
    p = put(r, -1.75, 1.95, 90)
    p.rotation_euler = bev.conv((0, -90, 0))
    boxes(p, [(.08, 1.75, .08, e * .46, 0, q * 1.02, 0) for e in (-1, 1) for q in (-1, 1)], "wood_l")
    for y, k in ((.38, "dove"), (1.3, "red_l")):
        b(p, (.94, .12, 2.0), (0, y - .06, 0), "wood_d wood wood_l", bevel=0)
        b(p, (.86, .14, 1.94), (0, y + .06, 0), "white", bevel=0)
        b(p, (.9, .1, 1.25), (0, y + .12, -.33), k, bevel=.03)
        b(p, (.6, .11, .32), (0, y + .18, .74), "cream", bevel=.03)
    boxes(p, [(.04, .1, 2.0, e * .47, 1.52, 0, 0) for e in (1,)] + [(.86, .1, .04, 0, 1.55, e * 1.02, 0) for e in (-1, 1)], "wood")
    for i in range(4):                                                               # ladder on the front
        s(r, (-1.05, .3 + i * .28, 1.42), (-.7, .3 + i * .28, 1.42), .035, "wood")
    for x in (-1.05, -.7):
        s(r, (x, 0, 1.38), (x, 1.62, 1.44), .045, "wood_l")
    q = put(r, -2.45, 1.85, 30, .56)                                                 # teddy in the lower bed
    ball(q, (0, .1, 0), .11, "bronze", 6)
    ball(q, (0, .26, -.01), .085, "bronze", 6)
    for e in (-1, 1):
        ball(q, (e * .065, .33, 0), .033, "bronze_d", 5)
    # wardrobe with stickers, toy shelf
    p = put(r, .35, 2.18)
    cabinet(p, 1.1, 1.75, .56, "dove", 2)
    art(p, (0, 0, -.28), FRONT, [star(-.3, 1.3, .1), star(.12, .7, .08)], "brass_l", .036)
    art(p, (0, 0, -.28), FRONT, [heart(.3, 1.35, .09)], "red_l", .036)
    p2 = put(p, .1, 0, 0, 1.74)
    b(p2, (.5, .3, .36), (-.2, .14, 0), "red_d red red_l", bevel=0)
    c(p2, .12, .16, (.28, .08, 0), "mustard", 9)
    p = put(r, 1.95, 2.25)
    ys = shelf(p, 1.7, 1.25, .42, 3, "wood")
    books(p, -.78, -.1, ys[0], 0, 4, .24, .18, "red_l dove brass_l sage")
    books(p, .1, .8, ys[1], 0, 6, .22, .18, "salmon blue mustard cream")
    ball(p, (.4, ys[0] + .13, -.02), .12, "red_l white", 8, tone=lambda k, i: i % 2)
    doll(p, (-.5, ys[1], 0), 10, "salmon", "leaf_l", 1.1)
    doll(p, (-.2, ys[1], 0), -8, "sage", "timber", 1.1)
    boxes(p, [(.22, .14, .14, -.5 + i * .28, ys[2], 0, i) for i in range(4)], "dove red_l mustard sage")
    # globe and kite
    rev(p, [(1.25, .09), (1.28, .02), (1.34, .02)], (-.5, 0, 0), "brass", 7)
    ball(p, (-.5, 1.46, 0), .13, "dove sage", 8, tone=lambda k, i: (i * 3 + k) % 4 == 0)
    q = bev.grp("set", p, (.42, 1.62, .12), rot=(8, 0, 14))
    skin(q, [([(0, .38, 0), (-.27, .08, 0), (0, .08, 0)], "red_l", (0, 0, -1)), ([(0, .38, 0), (.27, .08, 0), (0, .08, 0)], "brass_l", (0, 0, -1)), ([(0, -.4, 0), (-.27, .08, 0), (0, .08, 0)], "brass_l", (0, 0, -1)), ([(0, -.4, 0), (.27, .08, 0), (0, .08, 0)], "red_l", (0, 0, -1))])
    s(q, (0, -.4, .02), (0, .38, .02), .025, "wood_l")
    # desk on the right with a drawing
    p = put(r, 2.55, .35, 90)
    table(p, 1.4, .7, .66, "wood")
    b(p, (.42, .012, .3), (-.1, .668, -.06), "white", bevel=0, rot_y=6)
    art(p, (-.1, .674, -.06), UP, bull(.22), "red_l", .013, (.1, 0, 1))
    for i, k in enumerate(("red_l", "brass_l", "blue", "ivy")):
        s(p, (.24 + i * .07, .675, -.2), (.28 + i * .06, .675, .0), .022, k)
    lamp(p, r, (-.5, .66, .18), .4)
    books(p, .2, .62, .66, .2, 9, .22, .16, "sage red_d dove")
    # rocking bull
    p = put(r, 2.2, -1.65, 58)
    for e in (-1, 1):
        tube(p, [(e * .2, .2, -.62), (e * .2, .05, -.35), (e * .2, .03, .0), (e * .2, .05, .35), (e * .2, .2, .62)], .035, "wood_l", 4)
        for q_ in (-.28, .28):
            s(p, (e * .2, .05, q_ * 1.2), (e * .13, .5, q_), .07, "bronze_d")
    b(p, (.34, .32, .78), (0, .62, 0), "bronze_d bronze bronze", bevel=.06)
    b(p, (.24, .24, .32), (0, .78, -.5), "bronze_d bronze bronze", bevel=.05)
    b(p, (.18, .12, .08), (0, .72, -.67), "cream", bevel=0)
    for e in (-1, 1):
        tube(p, [(e * .1, .86, -.46), (e * .3, .92, -.48), (e * .33, 1.12, -.58)], .042, "cream", 5)
        ball(p, (e * .075, .82, -.66), .024, "black", 5)
    b(p, (.38, .06, .32), (0, .79, .06), "red", bevel=0)
    s(p, (-.22, .92, -.36), (.22, .92, -.36), .04, "wood_l")
    s(p, (0, .75, -.36), (0, .92, -.36), .04, "wood_l")
    s(p, (0, .72, .38), (.04, .5, .5), .04, "bronze_d")
    # castle of blocks, play mat, train track with a gap where the train was
    g = random.Random(3)
    B = []
    for x, h in ((-2.5, 4), (-1.9, 5), (-2.2, 2)):
        for j in range(h):
            B.append((.2, .115, .2, x + g.uniform(-.01, .01), .035 + j * .12, -1.95, g.randrange(4)))
    boxes(r, B, "red_l brass_l dove sage")
    for x, h in ((-2.5, .5), (-1.9, .62)):
        cone(r, (x, h, -1.95), .15, .2, "tile", 4)
    flat(r, [(rect(-2.85, -1.35, -2.4, -1.5), "blue_d")], .034)
    N = 14
    pt = lambda a, k: (-.1 + math.cos(a) * .72 * k, -1.72 + math.sin(a) * .56 * k)
    flat(r, [([pt(2 * math.pi * i / N + .02, .86), pt(2 * math.pi * i / N + .02, 1.12), pt(2 * math.pi * (i + 1) / N - .06, 1.12), pt(2 * math.pi * (i + 1) / N - .06, .86)], "wood_l") for i in range(N)], .036)
    flat(r, [([pt(2 * math.pi * i / N, k), pt(2 * math.pi * i / N, k + .05), pt(2 * math.pi * (i + 1) / N, k + .05), pt(2 * math.pi * (i + 1) / N, k)], "iron") for i in range(N) for k in (.9, 1.03)], .047)
    b(r, (.26, .16, .16), (-.1, .13, -2.27), "red_d red red_l", bevel=0)               # only one wagon left
    for e in (-1, 1):
        c(r, .04, .19, (-.1 + e * .08, .085, -2.27), "black", 7, "z")
    b(r, (.12, .2, .12), (-.1, .1, -1.72), "cream", bevel=0)
    prismz(r, [(-.1, .2), (.1, .2), (0, .29)], -1.81, -1.63, "tile")
    rug(r, -.7, -.2, 2.6, 1.3, "sage cream salmon")
    col(r, "Bunk", (2.15, 1.75, 1.0), (-1.75, .87, 1.95))
    col(r, "Wardrobe", (1.1, 1.8, .6), (.35, .9, 2.18))
    col(r, "Shelf", (1.75, 1.3, .45), (1.95, .65, 2.25))
    col(r, "Desk", (.7, .7, 1.4), (2.55, .35, .35))
    col(r, "Bull", (.5, 1.0, 1.2), (2.2, .5, -1.65), 58)


@room("Room_Flat_Studio", (6, 2.2, 5), (-3, 1.25, -1.05, .5))
def studio(r):
    """The painter: the same window every day, the last one has no people in the square."""
    # day bed at the back left
    p = put(r, -1.95, 2.05, 0)
    bx(p, (1.8, .14, .6), (0, .07, 0), "timber_d")
    b(p, (2.0, .3, .8), (0, .26, 0), "timber_d timber timber", bevel=.02)
    b(p, (1.94, .16, .76), (0, .46, 0), "cream_d cream cream", bevel=.04)
    b(p, (1.0, .06, .82), (.3, .55, 0), "mustard", bevel=0, rot_y=3)
    b(p, (.4, .16, .56), (-.72, .6, 0), "dove", bevel=.04)
    picture(p, (-.5, .92, .3), .7, .8, "tower", "timber_l", rot=(4, 0, 0))
    picture(p, (.42, .84, .3), .84, .62, "house", "brass", rot=(4, 0, 0))
    # canvases that lean on each other
    for i, (x, w, h, sc) in enumerate(((-.3, .9, 1.3, "moon"), (-.14, .8, 1.02, "sea"), (.02, .66, .78, "tower"))):
        picture(r, (x, h / 2 + .01, 2.32 - i * .13), w, h, sc, ("timber_l", "cream", "wood_l")[i], rot=(9, 0, 0))
    # shelf with pigments
    p = put(r, 1.55, 2.25)
    ys = shelf(p, 1.5, 1.75, .42, 4, "wood")
    jars(p, [-.58 + i * .19 for i in range(7)], ys[1], 0, "red_l brass_l blue verdigris leaf velvet cream", .2, .07, "wood_l", 6)
    jars(p, [-.5 + i * .19 for i in range(5)], ys[2], 0, "sage dove salmon mustard white", .2, .07, "wood_l", 6)
    for i in range(6):
        log(p, (-.55 + i * .17, ys[0] + .07, -.18), (-.55 + i * .17, ys[0] + .07, .16), .06, "paper cream_d", 6)
    books(p, -.65, .0, ys[3], 0, 3, .26)
    # plaster head
    q = put(p, .38, 0, 12, 1.75)
    b(q, (.2, .07, .2), (0, .035, 0), "timber_d", bevel=0)
    rev(q, [(.06, .13), (.14, .1), (.17, .055), (.2, .055), (.25, .1), (.36, .11), (.44, .05), (.45, 0)], (0, 0, 0), "white cream", 8, tone=lambda k, i: i % 2)
    b(q, (.03, .06, .05), (0, .29, -.11), "white", bevel=0)
    # the easel with the last picture
    p = put(r, 1.95, .55, 42)
    for e in (-1, 1):
        s(p, (e * .42, 0, -.22), (e * .1, 2.02, .16), .06, "wood_l")
    s(p, (0, 0, .7), (0, 1.8, .14), .055, "wood")
    s(p, (-.42, .78, -.13), (.42, .78, -.13), .07, "wood")
    q = bev.grp("set", p, (0, 1.3, -.09), rot=(10.5, 0, 0))
    b(q, (1.0, .98, .04), (0, 0, 0), "cream", bevel=0)
    A = lambda polys, key, t, tn=None: art(q, (0, 0, -.02), FRONT, polys, key, t, tones=tn)
    A([rc(0, 0, .94, .92)], "leaf_l", .012)
    A([[(-.47, -.46), (.47, -.46), (.47, -.12), (-.47, -.12)], [(-.47, -.12), (-.2, -.12), (-.2, .16), (-.47, .22)], [(.24, -.12), (.47, -.12), (.47, .24), (.24, .12)], [(-.06, -.12), (.08, -.12), (.08, .3), (-.06, .3)]], "cobble salmon dove stone", .022, [0, 1, 2, 3])
    A([[(-.09, .29), (.11, .29), (.01, .44)], dsc(.01, .2, .045, 8), rc(-.33, .02, .07, .1), rc(.35, .02, .07, .1), dsc(.05, -.27, .07, 8, .5)], "verdigris_d white timber_d dove", .032, [0, 1, 2, 2, 3])
    # paint table and stool
    p = put(r, 2.55, -.75, 90)
    table(p, 1.1, .6, .7, "wood")
    q = put(p, -.2, -.05, 20, .7)
    extr(q, [(-.24, -.05), (-.16, -.17), (.06, -.19), (.24, -.08), (.22, .1), (.05, .16), (-.12, .12), (-.2, .1)], 0, .02, "wood_l")
    blooms(q, [(-.13, .03, -.09), (0, .03, -.12), (.12, .03, -.06), (.13, .03, .05), (0, .03, .08)], .035, "red_l brass_l blue white verdigris", 7)
    rev(p, [(0, .06), (.15, .065), (.13, .04)], (.3, .7, .1), "ceramic", 7)
    for i in range(5):
        a = i * 1.26
        s(p, (.3, .75, .1), (.3 + math.cos(a) * .08, 1.02, .1 + math.sin(a) * .08), .018, ("wood_l", "red", "timber")[i % 3])
    lamp(p, r, (-.42, .7, .16), .4)
    stool(r, 1.7, -1.32, .5, .19)
    # model's chair on a small stage with a shawl, plus drawings on the ground by the window
    b(r, (1.5, .16, .9), (-2.15, .08, -1.95), "timber_d timber timber_l", bevel=0)
    q = chair(r, -2.2, -1.9, 170, "timber_l", y=.16, seat="velvet", h=.8)
    skin(q, [([(-.2, .82, .16), (.12, .82, .16), (.16, .3, .165), (-.05, .22, .165), (-.24, .34, .165)], "salmon", (0, 0, w)) for w in (-1, 1)])
    rev(r, [(.16, .1), (.34, .13), (.46, .07), (.52, .09)], (-1.62, 0, -2.05), "blue dove", 8, tone=lambda k, i: k % 2)
    tuft(r, (-1.62, .48, -2.05), 6, .04, .42, "leaf mustard ivy", 5, .035, 20)
    g = random.Random(8)
    for i in range(5):
        x, z, w = -.75 + i * .42, -2.1 + g.uniform(-.12, .2), g.uniform(-.5, .5)
        c_, s_ = math.cos(w), math.sin(w)
        f = lambda u, v: (x + u * c_ - v * s_, z + u * s_ + v * c_)
        flat(r, [([f(-.15, -.2), f(.15, -.2), f(.15, .2), f(-.15, .2)], "paper")], .034 + .002 * (i % 2))
        flat(r, [([f(-.09, -.12), f(.09, -.12), f(.09, -.02), f(-.09, .02)], "cobble_l"), ([f(-.02, .0), f(.03, .0), f(.03, .13), f(-.02, .13)], "cobble_d")], .046)
    g = random.Random(4)
    for i in range(11):                                                              # drops of paint around the easel
        x, z = 1.35 + g.uniform(-.45, .5), -.1 + g.uniform(-.55, .35)
        flat(r, [([(x + u, z + v) for u, v in dsc(0, 0, g.uniform(.025, .06), 6)], g.choice(("red_l", "brass_l", "blue", "verdigris")))], .036)
    crate(r, 1.95, -2.05, .7, .45, .5, -7, lid=False)
    for i in range(4):
        picture(r, (1.72 + i * .13, .5, -2.05 + .02 * i), .36, .5, ("sea", "house", "moon", "tower")[i], "wood_l", rot=(0, 78, 6))
    col(r, "Bed", (2.0, .7, .85), (-1.95, .35, 2.05))
    col(r, "Canvas", (1.0, 1.3, .5), (-.18, .65, 2.2))
    col(r, "Shelf", (1.55, 1.8, .45), (1.55, .9, 2.25))
    col(r, "Easel", (.95, 1.9, .5), (1.98, .95, .62), 42)
    col(r, "Table", (.6, .75, 1.1), (2.55, .37, -.75))
    col(r, "Stage", (1.5, .9, .9), (-2.15, .45, -1.95))
    col(r, "Crate", (.7, .7, .5), (1.95, .35, -2.05), -7)
