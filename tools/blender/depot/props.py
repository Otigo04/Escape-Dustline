"""Tungelheim Depot: everything that stands around between trains and buildings.

Once splendid, left in one night: bottle green, burgundy, brass and cream, soot on top. All clocks here stopped at 4:15.
The front is +z. Lamps the game switches are meshes of their own: Light_Red_<n>, Light_Green_<n>.
"""
from depot.kit import *  # noqa: F401,F403
from depot.kit import _owner, _tree

import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

RAIL = .76          # middle of a rail from the middle of the track, as on the Harvest track
RAIL_Y = .12         # top of the rails of Depot_Track_Straight
AMBER = "glow_amber"

STROKES.update({
    "B": ((0, 0, 0, 1.6), (0, 1.6, .9, 1.6), (.9, 1.6, .9, .8), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "D": ((0, 0, 0, 1.6), (0, 1.6, .7, 1.6), (.7, 1.6, 1, 1.2), (1, .4, 1, 1.2), (1, .4, .7, 0), (0, 0, .7, 0)),
    "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)),
    "M": ((0, 0, 0, 1.6), (0, 1.6, .5, .7), (.5, .7, 1, 1.6), (1, 0, 1, 1.6)),
    "O": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8)),
    "U": ((0, 0, 0, 1.6), (0, 0, 1, 0), (1, 0, 1, 1.6)),
    "W": ((0, 0, 0, 1.6), (0, 0, .5, .9), (.5, .9, 1, 0), (1, 0, 1, 1.6)),
    "X": ((0, 0, 1, 1.6), (0, 1.6, 1, 0)),
    "Y": ((0, 1.6, .5, .8), (1, 1.6, .5, .8), (.5, 0, .5, .8)),
    "0": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, 0, 1, 0)),
    "1": ((.5, 0, .5, 1.6), (.2, 1.2, .5, 1.6)),
    "2": ((0, 1.6, 1, 1.6), (1, .8, 1, 1.6), (0, .8, 1, .8), (0, 0, 0, .8), (0, 0, 1, 0)),
    "3": ((0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (.2, .8, 1, .8), (0, 0, 1, 0)),
    "4": ((0, .6, .6, 1.6), (0, .6, 1, .6), (.7, 0, .7, 1.1)),
    "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "7": ((0, 1.6, 1, 1.6), (1, 1.6, .4, 0)),
    ":": ((.5, .3, .5, .35), (.5, 1.1, .5, 1.15)),
    "-": ((.1, .8, .9, .8),),
})


# ================================================================ helpers

def frame(n, up=(0, 1, 0)):
    """Normal, right and up as somebody sees them who stands in front of a face (Unity is left-handed)."""
    n = Vector(n).normalized()
    right = Vector(up).cross(-n).normalized()
    return n, right, (-n).cross(right).normalized()


def art(r, at, n, polys, key, t=.013, up=(0, 1, 0), tones=None):
    """Flat painted shapes [(right, up), ...] on a face with the normal n, t in front of it. One part, many polygons."""
    n, R, W = frame(n, up)
    o0 = Vector(at) + n * t
    bm = bmesh.new()
    for i, p in enumerate(polys):
        area = sum(p[k - 1][0] * p[k][1] - p[k][0] * p[k - 1][1] for k in range(len(p)))
        q = p if area > 0 else p[::-1]
        f = bm.faces.new([bm.verts.new(bev.U(*(o0 + R * x + W * y))) for x, y in q])
        f.material_index = tones[i] if tones else 0
    bm.normal_update()
    o = bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)
    o["decal"] = True
    return o


def rect(x, y, w, h):
    return [(x - w / 2, y - h / 2), (x + w / 2, y - h / 2), (x + w / 2, y + h / 2), (x - w / 2, y + h / 2)]


def disc(x, y, R, n=12, a0=0.0):
    return [(x + math.sin(a0 + 2 * math.pi * i / n) * R, y + math.cos(a0 + 2 * math.pi * i / n) * R) for i in range(n)]


def bar(x0, y0, x1, y1, w, ext=0.0):
    a, e = Vector((x0, y0)), Vector((x1, y1))
    d = (e - a).normalized()
    q = Vector((-d.y, d.x)) * w / 2
    a, e = a - d * ext, e + d * ext
    return [tuple(a - q), tuple(e - q), tuple(e + q), tuple(a + q)]


def text(r, line, at, n, size, key, w=.2, t=.013, gap=1.42, up=(0, 1, 0)):
    """Line of painted letters, at = middle of the line. size = width of a letter, height 1.6 times that."""
    polys, k = [], len(line)
    for i, ch in enumerate(line):
        if ch == " ":
            continue
        x = ((i - (k - 1) / 2) * gap - .5) * size
        for x0, y0, x1, y1 in STROKES[ch]:
            polys.append(bar(x + x0 * size, (y0 - .8) * size, x + x1 * size, (y1 - .8) * size, w * size, w * size / 2))
    return art(r, at, n, polys, key, t, up)


def horn(r, at, n, R, key, t=.013, up=(0, 1, 0)):
    """Post horn: a loop with a bell and a mouthpiece."""
    pts = [(math.sin(a) * R * .55, math.cos(a) * R * .55) for a in [2 * math.pi * i / 8 for i in range(8)]]
    polys = [bar(*p, *q, R * .2, R * .03) for p, q in zip(pts, pts[1:] + pts[:1])]
    polys += [[(-.1 * R, -.62 * R), (.7 * R, -.62 * R), (1.1 * R, -.95 * R), (1.1 * R, -.05 * R), (.7 * R, -.42 * R), (-.1 * R, -.45 * R)],
              bar(-.05 * R, -.54 * R, -1.0 * R, -.3 * R, R * .16)]
    return art(r, at, n, polys, key, t, up)


def clock(r, at, n, R, rim="brass", seg=16, h=4.25):
    """Clock face, stopped at 4:15."""
    art(r, at, n, [disc(0, 0, R, seg)], "cream_l", .012)
    ticks = []
    for i in range(12):
        a = math.pi * i / 6
        k = .72 if i % 3 == 0 else .82
        ticks.append(bar(math.sin(a) * R * k, math.cos(a) * R * k, math.sin(a) * R * .93, math.cos(a) * R * .93, R * (.09 if i % 3 == 0 else .05)))
    art(r, at, n, ticks, "soot", .024)
    hands = [bar(-math.sin(a) * L * .2, -math.cos(a) * L * .2, math.sin(a) * L, math.cos(a) * L, w)
             for a, L, w in ((math.radians(h * 30), R * .52, R * .13), (math.radians((h % 1) * 360), R * .78, R * .085))]
    art(r, at, n, hands + [disc(0, 0, R * .1, 6)], "soot_d", .036)


def lamp(r, name, at, rad, key, parts=((0, 0, 1),), depth=.12):
    """Lamp the game can switch: bulging lenses toward every direction of parts, one mesh."""
    g = grp("GRP_" + name, r, at)
    for d in parts:
        rot = {(0, 0, 1): (90, 0, 0), (0, 0, -1): (-90, 0, 0), (-1, 0, 0): (0, 0, 90), (1, 0, 0): (0, 0, -90), (0, 1, 0): (0, 0, 0)}[d]
        off = max(abs(q) for q in d) * depth
        rev(g, [(-.04, rad), (off * .55, rad * .92), (off, rad * .5)], (0, 0, 0), key, 10, rot=rot)
    return g


def foot(w, l, ch):
    """Rectangle with cut corners, half sizes."""
    return [(-w + ch, -l), (w - ch, -l), (w, -l + ch), (w, l - ch), (w - ch, l), (-w + ch, l), (-w, l - ch), (-w, -l + ch)]


def taper(r, p0, y0, p1, y1, key, tone=None):
    """Body between two footprints with the same number of corners."""
    n = len(p0)
    v = [(x, y0, z) for x, z in p0] + [(x, y1, z) for x, z in p1]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return mesh(r, v, f, key, [tone(i) if tone else 0 for i in range(n)] + [0, len(key.split()) - 1])


def awning(r, x0, x1, top, low, n, keys="burg cream", drop=.22, t=.04):
    """Striped cloth from the line top = (y, z) to low = (y, z), with a scalloped edge."""
    v, f, tn = [], [], []
    k = len(keys.split())
    w = (x1 - x0) / n
    for i in range(n):
        a, e, q = x0 + w * i, x0 + w * (i + 1), len(v)
        sg = 1 if low[1] > top[1] else -1
        v += [(a, *top), (e, *top), (e, *low), (a, *low)]
        v += [(a, top[0] - t, top[1]), (e, top[0] - t, top[1]), (e, low[0] - t, low[1] - sg * t), (a, low[0] - t, low[1] - sg * t)]
        v += [(e, low[0] - drop * .6, low[1]), ((a + e) / 2, low[0] - drop, low[1]), (a, low[0] - drop * .6, low[1])]
        v += [(e, low[0] - drop * .6, low[1] - sg * t), ((a + e) / 2, low[0] - drop, low[1] - sg * t), (a, low[0] - drop * .6, low[1] - sg * t)]
        q0 = [[0, 1, 2, 3], [4, 7, 6, 5], [3, 2, 8, 9, 10], [6, 7, 13, 12, 11], [8, 11, 12, 9], [9, 12, 13, 10]]
        if i == 0:
            q0.append([0, 3, 10, 13, 7, 4])
        if i == n - 1:
            q0.append([1, 5, 6, 11, 8, 2])
        f += [[q + j for j in p] for p in q0]
        tn += [i % k] * len(q0)
    return mesh(r, v, f, keys, tn)


def leaf(r, at, yaw, L, w, rise, droop, key="green green_d", steps=3):
    """Palm frond or long leaf: a folded blade that bends down."""
    d, u = Vector((math.sin(yaw), 0, math.cos(yaw))), Vector((math.cos(yaw), 0, -math.sin(yaw)))
    P = []
    for i in range(steps + 1):
        q = i / steps
        P.append((Vector(at) + d * L * q * (1 - .12 * q) + Vector((0, L * (rise * q - droop * q * q), 0)), w * (.35 + 1.3 * q - 1.6 * q * q)))
    v, f, tn = [], [], []
    for p, ww in P:
        v += [tuple(p + Vector((0, .02, 0))), tuple(p + u * ww - Vector((0, ww * .35, 0))), tuple(p - u * ww - Vector((0, ww * .35, 0)))]
    for i in range(steps):
        a, e = i * 3, i * 3 + 3
        f += [[a, a + 1, e + 1, e], [a, e, e + 2, a + 2], [a + 1, a + 2, e + 2, e + 1]]
        tn += [0, 1, 1]
    return mesh(r, v, f, key, tn)


def tuft(r, at, L, n, sd, key="green_d green", w=.022, lean=.5):
    """Weeds."""
    g = random.Random(sd)
    v, f, tn = [], [], []
    at = Vector(at)
    for i in range(n):
        e = Vector((g.uniform(-lean, lean), 1, g.uniform(-lean, lean))).normalized() * L * g.uniform(.6, 1.1)
        u = Vector((g.uniform(-1, 1), 0, g.uniform(-1, 1))).normalized() * w
        q = e.cross(u).normalized() * w
        k = len(v)
        v += [tuple(at + u), tuple(at - u * .5 + q), tuple(at - u * .5 - q), tuple(at + e)]
        f += [[k, k + 1, k + 3], [k + 1, k + 2, k + 3], [k + 2, k, k + 3]]
        tn += [i % 2] * 3
    return mesh(r, v, f, key, tn)


def case(r, at, size, key, rot_y=0.0, trim="brass_d", rot=None, strap=True, tag=None):
    """Suitcase, at = middle of its underside, size = (long side, thickness, depth). The handle is at +z."""
    g = grp("Case", r, at, rot_y, rot)
    L, H, D = size
    b(g, size, (0, H / 2, 0), key, bevel=.035)
    if strap:
        for q in (-1, 1):
            bx(g, (.07, H, D + .03), (q * L * .29, H / 2 + .02, 0), trim)
    s(g, (-.1, H * .55, D / 2 + .05), (.1, H * .55, D / 2 + .05), .052, "soot")
    for q in (-1, 1):
        s(g, (q * .1, H * .55, D / 2 - .02), (q * .1, H * .55, D / 2 + .055), .036, "soot")
    if tag:
        art(g, (0, H, -.02), (0, 1, 0), [disc(L * .06, 0, D * .2, 7), rect(-L * .14, D * .05, L * .16, D * .28)], tag, up=(0, 0, -1), tones=[0, 1])
    return g


def trunk(r, at, size, key, rot_y=0.0, rib="wood_l"):
    """Steamer trunk with wooden ribs and brass corners."""
    g = grp("Trunk", r, at, rot_y)
    L, H, D = size
    b(g, size, (0, H / 2, 0), key, bevel=.03)
    for q in (-1, 0, 1):
        bx(g, (.08, H, D + .036), (q * L * .36, H / 2 + .02, 0), rib)
    bx(g, (L + .03, .05, D + .064), (0, H * .68, 0), "brass_d")
    for q in (-1, 1):
        bx(g, (.12, .1, .08), (q * L * .18, H * .68, D / 2 + .02), "brass_l")
    return g


def recentre(r):
    """Moves the middle of the footprint to the origin."""
    bpy.context.view_layer.update()
    p = [r.matrix_world.inverted() @ o.matrix_world @ v.co for o in meshes(r) for v in o.data.vertices]
    dx, dy = ((max(q[i] for q in p) + min(q[i] for q in p)) / 2 for i in (0, 1))
    for o in r.children:
        o.location.x -= dx
        o.location.y -= dy


def hatbox(r, at, rad, h, key, band):
    c(r, rad, h, (at[0], at[1] + h / 2, at[2]), key, 10)
    c(r, rad + .025, h * .3, (at[0], at[1] + h * .87, at[2]), band, 10)


def wheel_x(r, x, y, z, rad, w=.12, key="soot_l", hub="rust", n=12, flange=1):
    """Railway wheel, its axle along x. flange = side of the flange."""
    c(r, rad, w, (x, y, z), key, n, "x")
    c(r, rad + .06, .04, (x + flange * (w / 2 - .012), y, z), "soot", n, "x")
    c(r, rad * .62, w + .04, (x, y, z), hub, 8, "x")
    c(r, rad * .24, w + .16, (x, y, z), "soot_l", 6, "x")


def swing(prefix, axis, a0, a1, steps=9):
    """Check: the arm moves from a0 to a1 degrees without cutting through anything that stands still."""
    def check(r):
        bpy.context.view_layer.update()
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 0, 1)), "z": Vector((0, 1, 0))}[axis]
        ps = [o for o in r.children_recursive if o.type == 'EMPTY' and o.name.startswith(prefix)]
        still = [(o, _tree(o)) for o in meshes(r) if _owner(o, r) not in ps and not o.get("axle")]
        out = set() if ps else {prefix + " missing"}
        for p in ps:
            loc = p.matrix_world.translation
            for o in meshes(r):
                if _owner(o, r) is not p or o.get("axle"):
                    continue
                for i in range(steps):
                    a = math.radians(a0 + (a1 - a0) * i / (steps - 1))
                    t = _tree(o, Matrix.Translation(loc) @ Matrix.Rotation(-a if axis == "y" else a, 4, ax) @ Matrix.Translation(-loc) @ o.matrix_world)
                    out |= {f"{p.name} line {o['line']} x line {q['line']}" for q, tq in still if t.overlap(tq)}
        return sorted(out)[:8]
    return check


# ================================================================ the board and the signals

@prop("Depot_Board", (8, 3.2, .5), 1800)
def board(r):
    """The split-flap board. Reads from +z: time, train, track."""
    bx(r, (7.4, 2.62, .27), (0, 1.35, -.045), "soot")
    # pilasters in three steps
    for q in (-1, 1):
        b(r, (.42, 2.74, .4), (q * 3.79, 1.37, .005), "brass_d", bevel=.03)
        bx(r, (.24, 2.86, .45), (q * 3.79, 1.44, -.01), "brass")
        for k in (-1, 1):
            bx(r, (.035, 2.16, .05), (q * 3.79 + k * .06, 1.3, .22), "brass_l")
        bx(r, (.36, .2, .45), (q * 3.8, .1, .01), "brass_d")
        c(r, .13, .42, (q * 3.79, 2.62, .16), AMBER, 8)
        for y in (2.42, 2.82):
            c(r, .17, .06, (q * 3.79, y, .08), "brass_l", 8)
    b(r, (7.3, .24, .44), (0, .12, 0), "brass", bevel=.03)
    bx(r, (7.3, .1, .46), (0, 2.76, 0), "brass_l")
    bx(r, (7.3, .1, .37), (0, 2.29, -.03), "brass")
    bx(r, (7.2, .4, .33), (0, 2.52, .0), "bottle")
    bx(r, (7.2, .3, .1), (0, 2.12, .08), "soot_d")
    # crest: steps and a sunburst behind the clock
    for w, y, d in ((3.7, 2.86, .36), (2.7, 2.95, .32), (1.7, 3.04, .28)):
        bx(r, (w, .13, d), (0, y, -.03), "brass_d" if w == 2.7 else "brass")
    for i in range(-3, 4):
        a = math.radians(i * 24)
        s(r, (math.sin(a) * .4, 2.78 + math.cos(a) * .2, -.1 + i * .007), (math.sin(a) * (1.35 - .12 * abs(i)) * (1 if i else .5), 2.68 + math.cos(a) * (.5 if i else .49), -.1 + i * .007), .09, "brass_l", .17)
    c(r, .5, .24, (0, 2.68, .1), "brass", 16, "z")
    c(r, .44, .06, (0, 2.68, .22), "brass_d", 16, "z")
    clock(r, (0, 2.68, .25), (0, 0, 1), .41)
    text(r, "TUNGELHEIM", (2.1, 2.52, .165), (0, 0, 1), .165, "cream_l", .2, .015)
    text(r, "DEPARTURES", (-2.1, 2.52, .165), (0, 0, 1), .165, "cream_l", .2, .015)
    # the fields: every cell is an upper and a lower flap
    p, y0, rh = .3611, .3, .42
    cols = [(-3.55, 5), (-3.55 + 5 * p + .3, 11), (-3.55 + 16 * p + .6, 2)]
    v, f, tn = [], [], []
    for row in range(4):
        y = y0 + (3 - row) * rh + rh / 2
        for ci, (u0, n) in enumerate(cols):
            for i in range(n):
                u = u0 + (i + .5) * p
                for ya, za, yb, zb, k in ((y + .008, .15, y + .185, .118, 0), (y - .185, .12, y - .008, .128, 1)):
                    j, w = len(v), .163
                    v += [(-u + w, ya, za), (-u - w, ya, za), (-u - w, yb, zb), (-u + w, yb, zb)]
                    f.append([j, j + 1, j + 2, j + 3])
                    tn.append(k)
            point(r, f"Flap_{row}_{ci}", (-(u0 + n * p / 2), y, .175))
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*q)) for q in v]
    for q, k in zip(f, tn):
        bm.faces.new([vs[i] for i in q]).material_index = k
    bm.normal_update()
    bev._obj("p", bm, ms("soot_l soot_d"), (0, 0, 0), (0, 0, 0), r)["decal"] = True
    for k in range(1, 4):
        bx(r, (7.2, .03, .14), (0, y0 + k * rh, .05), "brass_d")
    for u in (cols[1][0] - .15, cols[2][0] - .15):
        bx(r, (.07, 1.95, .17), (-u, 1.25, .066), "brass")
    for (u0, n), word in zip(cols, ("TIME", "TRAIN", "TRACK")):
        text(r, word, (-(u0 + len(word) * .071), 2.11, .13), (0, 0, 1), .1, "brass_l", .22, .015)
    # back: ribs, the motor and its hatch
    for x in (-2.6, 0, 2.6):
        bx(r, (.14, 2.3, .08), (x, 1.3, -.2), "soot_l")
    bx(r, (1.5, .9, .07), (-1.3, .9, -.195), "bottle_d")
    c(r, .05, .05, (-.75, .9, -.22), "brass", 6, "z")
    bx(r, (1.0, .5, .07), (1.3, 1.7, -.195), "rust_d")
    for q in (-1, 1):       # what it hangs from
        bx(r, (.09, .42, .09), (q * 2.7, 2.99, -.02), "soot_l")
    col(r, "Board", (8, 3.2, .5), (0, 1.6, 0))
    NOTES["Depot_Board"] = ("Reads from +z, turn it 180 degrees to face the camera. Flap_<row 0..3 from the top>_<0 time, 1 train, 2 track> = middle of "
                            "the field; cells 0.361 m apart, 0.37 m high: 5, 11 and 2 characters. Hangers on top: may stand or hang.")


def head(r, x, y, i, scale=1.0, two=True):
    """Signal head, red above green. Visible from both directions."""
    q = scale
    oct_ = lambda w, h, e: [(x - w + e, y - h), (x + w - e, y - h), (x + w, y - h + e), (x + w, y + h - e), (x + w - e, y + h), (x - w + e, y + h), (x - w, y + h - e), (x - w, y - h + e)]
    prismz(r, oct_(.42 * q, .66 * q, .2 * q), -.05, .05, "cream")
    prismz(r, oct_(.35 * q, .59 * q, .17 * q), -.13, .13, "soot_d")
    dirs = ((0, 0, 1), (0, 0, -1)) if two else ((0, 0, 1),)
    for name, dy, key in ((f"Light_Red_{i}", .28 * q, "glow_red"), (f"Light_Green_{i}", -.28 * q, "glow_green")):
        g = grp("GRP_" + name, r, (x, y + dy, 0))
        for d in dirs:
            rev(g, [(.09, .22 * q), (.2, .2 * q), (.27, .11 * q)], (0, 0, 0), key, 10, rot=(90 * d[2], 0, 0))
        for d in dirs:
            z = d[2]
            for a in (-50, 0, 50):      # short hood of three plates, the lens still shows from above
                e = math.radians(a)
                bx(r, (.24 * q, .03, .17), (x + math.sin(e) * .25 * q, y + dy + math.cos(e) * .25 * q, z * (.18 if a else .194)), "soot", rot=(0, 0, -a))


@prop("Depot_Gantry", (16, 7, 1), 1800)
def gantry(r):
    """Signal bridge over two tracks, 7 m apart."""
    y0, y1, z, X = 4.75, 5.55, .36, 7.6
    for q in (-1, 1):
        b(r, (.8, .34, 1), (q * X, .17, 0), "conc_d", bevel=.05)
        for k in (-1, 1):
            s(r, (q * X, .3, k * z), (q * X, y1 + .072, k * z), .17, "bottle")
        for i in range(4):
            a, e = .45 + i * 1.08, .45 + (i + 1) * 1.08
            s(r, (q * X + i % 2 * .014, a, -z if i % 2 else z), (q * X + i % 2 * .014, e, z if i % 2 else -z), .08, "bottle_l")
        # knee with a deco bracket
        for k in (-1, 1):
            s(r, (q * X, 3.7, k * (z - .03)), (q * (X - 1.2), y0, k * (z - .03)), .09, "brass_d")
        c(r, .1, .3, (q * X, 5.72, -z), "brass", 5, r2=.02)
        bx(r, (.2, .5, .74), (q * X, 1.5, 0), "burg")
    for k in (-1, 1):
        for y in (y0, y1):
            s(r, (-X, y, k * z), (X, y, k * z), .13, "bottle")
        n = 12
        for i in range(n):
            a, e = -X + 2 * X * i / n, -X + 2 * X * (i + 1) / n
            s(r, (a, y0 if i % 2 else y1, k * z + i % 2 * .014), (e, y1 if i % 2 else y0, k * z + i % 2 * .014), .075, "bottle_l")
        for i in range(2, n, 2):
            a = -X + 2 * X * i / n
            s(r, (a, y0, k * z), (a, y1, k * z), .06, "bottle_d")
    for i in range(3):
        x = -X * .6 + X * 1.2 * i / 2
        s(r, (x, y0, -z), (x, y0, z), .08, "bottle_d")
    for i in range(6):      # walkway, one plank is gone
        if i != 3:
            bx(r, (2.46, .05, .66), (-6.35 + i * 2.54, y1 + .07 + .006 * (i % 2), 0), "soot_l" if i % 3 else "rust_d")
    for x in (-7.4, -5.2, .2, 5.2, 7.4):
        s(r, (x, y1, z), (x, 6.38, z), .085, "brass_d")
    for y in (6.0, 6.39):
        s(r, (-7.4, y, z), (7.4, y, z), .05, "brass_d")
    for i, x in ((0, 3.5), (1, -3.5)):
        head(r, x, 6.17, i, 1.25)
        for k in (-1, 1):   # track number in front of the beam: a train is 4.13 m high on its rails
            y, w = y0 - .1, k * .47
            bx(r, (.2, .1, .08), (x, y0, w - k * .05), "soot")
            bx(r, (.72, .72, .05), (x, y, w), "cream")
            art(r, (x, y, w + k * .025), (0, 0, k), [bar(-.3, -.3, .3, -.3, .05, .025), bar(-.3, .3, .3, .3, .05, .025), bar(-.3, -.3, -.3, .3, .05), bar(.3, -.3, .3, .3, .05)], "burg")
            text(r, "12"[i], (x, y, w + k * .025), (0, 0, k), .22, "soot_d", .24)
    ladder(r, 7.22, 0, .3, y1, "rust", "z", .42, .5)
    streak(r, (7.6, 1.2, .37), .2, .4, "rust_d")
    for q in (-1, 1):
        col(r, "Leg", (.8, 6, 1), (q * X, 3, 0))
    NOTES["Depot_Gantry"] = ("Tracks at local x +3.5 (lamps _0) and -3.5 (lamps _1). Turned by 90 degrees around y, _0 hangs over the main track. "
                             "Free height below the plates 4.29 m, below the beam 4.7 m.")


@prop("Depot_Signal", (2.0, 5.2, .8), 700, own_check=swing("Anim_Arm", "z", 0, 60))
def signal(r):
    """Semaphore. The arm level = stop, turned up = go."""
    X = -.5
    b(r, (.8, .3, .8), (X, .15, 0), "conc_d", bevel=.04)
    c(r, .2, .5, (X, .5, 0), "bottle_d", 8, r2=.13)
    c(r, .105, 4.2, (X, 2.8, 0), "cream", 8, r2=.085)
    for y in (1.35, 2.35):
        c(r, .125, .5, (X, y, 0), "burg", 8)
    c(r, .15, .08, (X, 4.86, 0), "brass_d", 8)
    c(r, .11, .3, (X, 5.04, 0), "brass", 8, r2=.02)
    ladder(r, X, -.3, .1, 4.1, "soot_l", "x", .34, .42)
    for y in (1.0, 2.6, 3.95):
        s(r, (X, y, 0), (X, y, -.32), .05, "soot_l")
    # lamp box with two lenses
    b(r, (.42, .84, .3), (X, 3.42, .04), "soot_d", bevel=.03)
    for name, y, key in (("Light_Red_0", 3.62, "glow_red"), ("Light_Green_0", 3.22, "glow_green")):
        g = lamp(r, name, (X, y, .18), .16, key, ((0, 0, 1),), .16)
        rev(g, [(.0, .16), (.1, .15), (.15, .08)], (0, 0, -.27), key, 10, rot=(-90, 0, 0))
    axle(c(r, .06, .34, (X, 4.42, .13), "brass", 6, "z"))
    p = grp("Anim_Arm", r, (X, 4.42, .24))
    prismz(p, [(-.32, -.13), (1.4, -.19), (1.5, 0), (1.4, .19), (-.32, .13)], -.03, .03, "red")
    for q in (-1, 1):
        art(p, (0, 0, q * .03), (0, 0, q), [[(-q * 1.02, -.172), (-q * 1.2, -.18), (-q * 1.27, 0), (-q * 1.2, .18), (-q * 1.02, .172), (-q * 1.09, 0)]], "cream_l")
    c(p, .15, .1, (0, 0, 0), "brass", 8, "z")
    bx(p, (.24, .32, .1), (-.38, 0, 0), "soot")
    tuft(r, (X + .45, 0, .25), .4, 6, 3)
    tuft(r, (X - .3, .28, .3), .25, 4, 5)
    col(r, "Mast", (.7, 4.8, .7), (X, 2.4, 0))


@prop("Depot_Barrier", (5.9, 2.1, .9), 700, own_check=swing("Anim_Arm", "z", 0, 82))
def barrier(r):
    """Level crossing barrier, closed. The arm points to +x and rises around z."""
    X = -2.2
    b(r, (.95, .26, .9), (X, .13, -.05), "conc_d", bevel=.04)
    b(r, (.5, 1.15, .42), (X, .8, -.12), "bottle", bevel=.04, taper=.86)
    bx(r, (.56, .07, .48), (X, 1.38, -.12), "brass_d")
    art(r, (X, .8, -.33), (0, 0, -1), [rect(0, 0, .26, .34)], "brass_d", .02)
    c(r, .06, .5, (X, 1.65, -.12), "soot_l", 6)
    bx(r, (.86, .32, .12), (X, 1.88, -.12), "soot_d")
    for i, q in enumerate((-1, 1)):
        g = lamp(r, f"Light_Red_{i}", (X + q * .24, 1.88, -.07), .135, "glow_red", ((0, 0, 1),), .12)
        rev(g, [(.0, .135), (.07, .125), (.12, .07)], (0, 0, -.1), "glow_red", 10, rot=(-90, 0, 0))
    bx(r, (.92, .04, .3), (X, 2.05, -.12), "brass_d")
    axle(c(r, .07, .42, (X, 1.1, .13), "brass", 8, "z"))
    p = grp("Anim_Arm", r, (X, 1.1, .3))
    n, x0, x1 = 9, -.3, 5.15
    v, f, tn = [], [], []
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        h = .13 - .06 * i / n
        sl = .06 if 0 < i < n else 0
        v += [(x - sl, -h, -.05), (x + sl, h, -.05), (x + sl, h, .05), (x - sl, -h, .05)]
    for i in range(n):
        a, e = i * 4, i * 4 + 4
        f += [[a + k, a + (k + 1) % 4, e + (k + 1) % 4, e + k] for k in range(4)]
        tn += [i % 2] * 4
    f += [[0, 1, 2, 3], [n * 4 + k for k in range(4)]]
    mesh(p, v, f, "cream_l red", tn + [0, 0])
    b(p, (.44, .5, .2), (-.5, -.02, 0), "soot", bevel=.04)
    c(p, .17, .13, (0, 0, 0), "brass", 8, "z")
    c(p, .3, .04, (2.9, 0, .0), "cream_l", 12, "z")
    for q in (-1, 1):
        art(p, (2.9, 0, q * .02), (0, 0, q), [disc(0, 0, .23, 12)], "red", .012)
        art(p, (2.9, 0, q * .02), (0, 0, q), [rect(0, 0, .3, .09)], "cream_l", .036)
    for x in (1.5, 4.2):
        s(p, (x, -.06, 0), (x + .06, -.62, 0), .035, "soot_l")
    s(p, (1.45, -.6, 0), (4.4, -.6, 0), .046, "soot_l")
    tuft(r, (X - .42, 0, .3), .32, 5, 8)
    col(r, "Post", (.9, 2, .9), (X, 1, -.05))
    NOTES["Depot_Barrier"] = "Closed at rest. Open: Anim_Arm +80 degrees around z. The post stands at x -2.2, Light_Red_0 and _1 blink in turns."


@prop("Depot_Bell", (1.2, 3.1, 1.0), 700, own_check=swing("Anim_Arm", "z", -14, 8))
def bell(r):
    """Line bell: rings before every express. The arm is the hammer."""
    b(r, (.95, .22, .95), (0, .11, 0), "conc_d", bevel=.04)
    rev(r, [(.2, .4), (.36, .4), (.44, .27), (1.45, .22), (1.52, .3), (1.62, .3), (1.68, .16)], (0, 0, 0), "bottle bottle_l brass", 8,
        lambda k, i: 2 if k in (3, 4) else i % 2)
    art(r, (0, .95, .235), (0, 0, 1), [rect(0, 0, .16, .5)], "bottle_d", .02)
    for q in (-1, 1):
        s(r, (q * .1, 1.6, -.28), (q * .5, 1.95, -.28), .08, "soot_l")
        s(r, (q * .5, 1.9, -.28), (q * .5, 2.74, -.28), .1, "soot_l")
        s(r, (q * .1, 1.6 + q * .01, -.28), (0, 1.6 + q * .01, 0), .1, "soot_l")
        s(r, (q * .5, 2.7, -.28), (q * .5, 2.7, .25), .07, "soot_l")
    # big brass bell under a small roof
    rev(r, [(1.92, .45), (1.96, .46), (2.06, .39), (2.3, .33), (2.48, .24), (2.56, .08)], (0, 0, 0), "brass_d brass brass_l", 12, lambda k, i: 0 if k in (0, 5) else (2 if k == 1 else 1))
    c(r, .05, .32, (0, 2.66, 0), "soot_l", 6)
    c(r, .1, .14, (0, 1.88, 0), "soot", 6)
    v = [(-.6, 2.72, -.48), (.6, 2.72, -.48), (.6, 2.72, .48), (-.6, 2.72, .48), (-.2, 2.96, -.16), (.2, 2.96, -.16), (.2, 2.96, .16), (-.2, 2.96, .16)]
    mesh(r, v, [[0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [4, 5, 6, 7], [3, 2, 1, 0]], "burg burg_l", [0, 0, 0, 0, 1, 0])
    c(r, .07, .2, (0, 3.02, 0), "brass", 6, r2=.015)
    p = grp("Anim_Arm", r, (.42, 1.72, .28))
    s(p, (0, -.05, 0), (.12, .4, -.18), .055, "soot_l")
    c(p, .09, .2, (.11, .42, -.18), "rust", 7, "x")
    axle(s(r, (.1, 1.58, .1), (.46, 1.7, .28), .06, "soot_l"))
    axle(c(r, .05, .16, (.42, 1.72, .28), "brass", 6, "z"))
    col(r, "Bell", (.8, 3, .8), (0, 1.5, 0))


# ================================================================ the square

@prop("Depot_ClockPillar", (1.6, 5, 1.6), 900)
def clock_pillar(r):
    """Clock with four faces in front of the station."""
    taper(r, foot(.8, .8, .25), 0, foot(.76, .76, .24), .22, "conc_d conc")
    taper(r, foot(.6, .6, .18), .2, foot(.52, .52, .16), .55, "bottle_d bottle", lambda i: i % 2)
    taper(r, foot(.42, .42, .13), .5, foot(.33, .33, .1), 3.46, "bottle bottle_l", lambda i: i % 2)
    for y, w in ((.62, .5), (2.28, .42), (3.3, .42)):
        taper(r, foot(w, w, .14), y - .05, foot(w, w, .14), y + .05, "brass")
    for n in ((0, 0, 1), (0, 0, -1), (1, 0, 0), (-1, 0, 0)):
        d = Vector(n)
        # brass inlay, tapering like the shaft
        art(r, d * .408, n, [[(-.05, .85), (.05, .85), (.1, 2.05), (-.1, 2.05)]], "brass_l", .02)
        art(r, d * .378, n, [[(-.1, 2.45), (.1, 2.45), (0, 3.15)]], "brass_l", .02)
        clock(r, d * .602 + Vector((0, 3.98, 0)), n, .43)
        ax = "z" if n[2] else "x"
        c(r, .5, .12, d * .535 + Vector((0, 3.98, 0)), "brass", 16, ax)
    b(r, (1.04, 1.06, 1.04), (0, 3.95, 0), "bottle_d", bevel=.06)
    v0, v1 = foot(.68, .68, .16), foot(.3, .3, .1)
    taper(r, v0, 4.44, v0, 4.55, "brass")
    taper(r, foot(.6, .6, .16), 4.53, v1, 4.74, "burg burg_l", lambda i: i % 2)
    c(r, .16, .2, (0, 4.8, 0), AMBER, 8)
    c(r, .19, .13, (0, 4.935, 0), "brass_l", 8, r2=.03)
    tuft(r, (.72, .02, .72), .3, 5, 2)
    point(r, "Light", (0, 4.4, 0))
    col(r, "Pillar", (1.2, 5, 1.2), (0, 2.5, 0))


@prop("Depot_Tram", (2.6, 3.4, 10), 2500)
def tram(r):
    """Tram number 4, stopped with open doors. The windows on the camera side have gone blind."""
    fp = lambda w, l, e=.42: foot(w, l, e)
    # under the floor
    taper(r, fp(1.02, 4.3), .25, fp(1.02, 4.3), .6, "soot_d")
    for z in (-2.3, 2.3):
        for dz in (-.62, .62):
            for q in (-1, 1):
                c(r, .33, .1, (q * .9, .33, z + dz), "soot_l", 10, "x")
                c(r, .12, .2, (q * .9, .33, z + dz), "rust", 6, "x")
        for q in (-1, 1):
            bx(r, (.08, .2, 1.9), (q * 1.04, .42, z), "soot")
    # body: skirt, belt, window band, fascia, roof
    skirt = lambda i: 0
    taper(r, fp(1.24, 4.8), .5, fp(1.27, 4.86), 1.42, "burg", skirt)
    taper(r, fp(1.3, 4.9), 1.4, fp(1.3, 4.9), 1.5, "brass")
    taper(r, fp(1.2, 4.78), 1.48, fp(1.17, 4.72), 2.36, "glass")
    taper(r, fp(1.27, 4.86), 2.32, fp(1.27, 4.86), 2.6, "cream")
    taper(r, fp(1.3, 5.0), 2.58, fp(1.3, 5.0), 2.65, "burg_d")
    taper(r, fp(1.24, 4.92), 2.64, fp(.86, 4.4, .35), 2.86, "cream_d cream")
    taper(r, fp(.62, 3.7, .2), 2.84, fp(.6, 3.66, .2), 3.02, "glass burg", lambda i: 0)
    taper(r, fp(.68, 3.8, .2), 3.0, fp(.5, 3.6, .2), 3.1, "burg_d burg")
    for q in (-1, 1):           # window posts
        for i, z in enumerate((-4.32, -3.1, -2.2, -1.1, 0, 1.1, 2.2, 3.1, 4.32)):
            bx(r, (.12, .9, .16 if i % 8 else .24), (q * 1.2, 1.92, z), "cream")
        # doors at both ends of the side: folded open
        for z in (-3.71, 3.71):
            art(r, (q * 1.252, .56, z), (q, 0, 0), [rect(0, .42, .98, .88)], "soot_d", .025)
            art(r, (q * 1.18, 1.92, z), (q, 0, 0), [rect(0, 0, 1.0, .86)], "soot_d", .03)
            bx(r, (.3, .07, 1.0), (q * 1.14, .42, z), "brass_d")
            for k in (-1, 1):
                bx(r, (.23, 1.7, .05), (q * 1.2, 1.455, z + k * .45), "burg_l")
        bright = [(-.55, 0), (-1.65, 1), (.55, 1), (1.65, 0)]
        for z, k in bright:     # light from the sky in the panes, one pane is broken
            if q < 0 and z == .55:
                art(r, (q * 1.18, 1.92, z), (q, 0, 0), [[(-.4, .35), (-.1, .38), (-.2, .1), (.1, -.05), (-.05, -.35), (-.42, -.3)], [(.38, .3), (.2, .1), (.38, -.2)]], "glass_l", .032)
            else:
                art(r, (q * 1.18, 1.92, z), (q, 0, 0), [[(-.34 + k * .1, -.36), (-.12 + k * .1, -.36), (.26 + k * .1, .36), (.04 + k * .1, .36)]], "glass_l", .032)
        art(r, (q * 1.255, .95, 0), (q, 0, 0), [rect(0, .3, 5.5, .05), rect(0, -.3, 5.5, .05), rect(-2.72, 0, .05, .6), rect(2.72, 0, .05, .6)], "brass", .022)
        text(r, "TUNGELHEIM", (q * 1.255, .95, 0), (q, 0, 0), .25, "cream", .2, .022, 1.5)
        # advertising board along the roof
        s(r, (q * 1.0, 2.7, -1.5), (q * 1.0, 3.0, -1.5), .06, "soot")
        s(r, (q * 1.0, 2.7, 1.5), (q * 1.0, 3.0, 1.5), .06, "soot")
        g = grp("Ad", r, (q * 1.02, 3.0, 0), rot=(0, 0, q * 24))
        bx(g, (.05, .46, 4.0), (0, 0, 0), "bottle")
        for y in (-.24, .24):
            bx(g, (.08, .04, 4.04), (0, y, 0), "brass")
        text(g, "HOTEL TERMINUS", (q * .025, 0, 0), (q, 0, 0), .17, "cream_l", .2, .014, 1.55)
    for e in (-1, 1):           # ends
        for x in (-.5, .5):
            bx(r, (.1, .9, .1), (x * .9, 1.92, e * 4.74), "cream")
        art(r, (0, 1.92, e * 4.72), (0, 0, e), [[(-.3, -.36), (-.1, -.36), (.25, .36), (.05, .36)]], "glass_l", .05)
        c(r, .24, .14, (0, 1.05, e * 4.86), "brass", 10, "z")
        c(r, .185, .1, (0, 1.05, e * 4.94), AMBER if e > 0 else "glass_l", 10, "z")
        for q in (-1, 1):
            c(r, .1, .08, (q * .62, .78, e * 4.85), "red" if e < 0 else "cream_l", 7, "z")
        bx(r, (1.7, .18, .16), (0, .52, e * 4.87), "soot")
        bx(r, (1.36, .27, .12), (0, 2.49, e * 4.88), "soot_d")
        text(r, "TERMINUS", (.08, 2.5, e * 4.94), (0, 0, e), .098, "cream_l", .2, .014)
        c(r, .27, .1, (0, 2.94, e * 4.5), "cream_l", 10, "z")
        text(r, "4", (0, 2.95, e * 4.55), (0, 0, e), .17, "burg", .24, .014)
    # trolley pole, off the wire
    c(r, .22, .12, (0, 3.13, -.4), "soot", 8)
    s(r, (0, 3.16, -.4), (.62, 3.36, -4.3), .055, "soot_l")
    c(r, .07, .06, (.62, 3.36, -4.3), "brass", 6, "x")
    streak(r, (-1.27, 1.38, 1.9), .4, .45, "rust_d", "x", -1, .045)
    streak(r, (1.27, 1.38, -2.3), .3, .4, "rust_d", "x", 1, .045)
    for x, z, sd in ((-1.15, 1.2, 1), (1.12, -1.4, 2), (-1.1, -.9, 3), (.7, 4.75, 4)):
        tuft(r, (x, 0, z), .42, 6, sd)
    point(r, "Light", (0, 1.05, 5.1))
    col(r, "Tram", (2.6, 3.1, 9.8), (0, 1.55, 0))


def stall_frame(r, body, trim, W=1.32, D=.98, H=2.12):
    """Kiosk with an open counter toward +z: plinth, back wall, side walls, four posts, a stage inside."""
    taper(r, foot(W + .06, D + .06, .2), 0, foot(W + .06, D + .06, .2), .14, "soot")
    taper(r, foot(W, D, .2), .12, foot(W, D, .2), 1.02, body, lambda i: i % 2)
    b(r, (2 * W + .16, .09, .62), (0, 1.05, D - .12), "wood_l", bevel=0)
    k = H - .98
    bx(r, (2 * W - .4, k, .08), (0, 1.0 + k / 2, -D + .05), body.split()[0])
    for q in (-1, 1):
        bx(r, (.08, k, 2 * D - .7), (q * (W - .05), 1.0 + k / 2, -.16), body.split()[0])
        for z in (-D + .12, D - .12):
            bx(r, (.16, k + .04, .16), (q * (W - .1), .96 + k / 2, z), trim)
    bx(r, (2 * W - .14, .9, .06), (0, 1.55, -.42), "soot_d")
    taper(r, foot(W + .04, D + .04, .2), H - .06, foot(W + .04, D + .04, .2), H + .1, trim)


@prop("Depot_Kiosk_A", (3, 3, 2.4), 1300)
def kiosk_a(r):
    """News stand. The last headline is still on the board."""
    W, D = 1.32, .9
    stall_frame(r, "bottle bottle_l", "brass_d", W, D)
    taper(r, foot(W - .02, D - .02, .2), 2.2, foot(.72, .42, .12), 2.44, "burg burg_l", lambda i: i % 2)
    taper(r, foot(.95, .24, .1), 2.42, foot(.95, .24, .1), 2.52, "brass")
    # sign on the roof, readable from both sides
    bx(r, (1.7, .5, .14), (0, 2.74, .0), "cream")
    bx(r, (1.8, .06, .2), (0, 2.97, 0), "brass_d")
    for k in (-1, 1):
        text(r, "NEWS", (0, 2.73, k * .07), (0, 0, k), .22, "burg_d", .24, .014, 1.5)
    awning(r, -W - .15, W + .15, (2.16, D), (1.88, D + .54), 7)
    g = random.Random(3)
    papers = ["burg cream brass_l bottle_l blue_d cream_l", 6]
    # shelves of magazines inside, on the counter and at the sides
    for y in (1.36, 1.74):
        bx(r, (2.3, .04, .14), (0, y - .13, -.34), "wood")
        art(r, (0, y, -.28), (0, 0, 1), [rect(-1.0 + i * .25, 0, .2, .24) for i in range(9)], papers[0], .02, tones=[g.randrange(6) for _ in range(9)])
    for i, x in enumerate((-.95, -.55, -.15, .35, .8)):
        h = (.1, .16, .07, .12, .05)[i]
        bx(r, (.3, h, .38), (x, 1.08 + h / 2, D - .08), "paper" if i % 2 else "cream_d", rot_y=(4, -6, 8, -3, 12)[i])
        art(r, (x, 1.08 + h, D - .08), (0, 1, 0), [rect(0, .1, .2, .05), rect(-.05, -.04, .1, .12)], "soot_l", .013, up=(0, 0, -1))
    for q in (-1, 1):
        s(r, (q * (W - .01), 1.9, -.2), (q * (W - .01), 1.9, .5), .04, "brass")
        art(r, (q * W, 1.3, .15), (q, 0, 0), [rect(x, y, .26, .34) for x in (-.32, 0, .32) for y in (-.05, .4)], papers[0], .05, tones=[(k * 2 + (q > 0)) % 6 for k in range(6)])
    # back: posters
    art(r, (0, 1.65, -D + .01), (0, 0, -1), [rect(-.62, .05, .7, 1.0), rect(.25, .1, .66, .9), rect(.86, -.15, .4, .6)], "cream burg paper", .02, tones=[0, 1, 2])
    text(r, "4:15", (-.62, 1.86, -D + .01), (0, 0, -1), .11, "burg", .24, .034)
    art(r, (0, 1.65, -D + .01), (0, 0, -1), [rect(-.62, y, .5, .04) for y in (.02, -.1, -.22)] + [disc(.25, .2, .2, 10)], "soot_l brass_l", .034, tones=[0, 0, 0, 1])
    # headline board and a bundle nobody untied
    gb = grp("Sandwich", r, (-1.12, 0, 1.0), 14)
    prism(gb, [(-.13, 0), (.13, 0), (.02, .82), (-.02, .82)], .25, (0, 0, 0), "soot")
    nn = Vector((0, .13, 1)).normalized()
    art(gb, (0, .43, .075), nn, [rect(0, 0, .42, .66)], "cream_l", .014)
    text(gb, "LAST", (0, .56, .06), nn, .068, "burg_d", .24, .028)
    text(gb, "TRAIN", (0, .38, .083), nn, .056, "burg_d", .24, .028)
    for i in range(3):
        bx(r, (.42 - i % 2 * .03, .12, .32 - i % 2 * .02), (1.12, .06 + i * .105, 1.12), "paper" if i != 1 else "cream_d", rot_y=19)
    bx(r, (.05, .35, .35), (1.12, .175, 1.12), "leather", rot_y=19)
    for x, z, a in ((.35, 1.02, 20), (-.5, 1.12, -35)):
        bx(r, (.3, .025, .22), (x, .014, z), "paper", rot_y=a)
    col(r, "Kiosk", (2.8, 2.6, 2.0), (0, 1.3, 0))
    for o in r.children:
        o.location.y += .15


@prop("Depot_Kiosk_B", (3, 3, 2.4), 1500)
def kiosk_b(r):
    """Coffee stand under a giant cup."""
    W, D = 1.32, .9
    stall_frame(r, "burg burg_d", "cream", W, D)
    c(r, .9, .12, (0, 2.25, 0), "brass_d", 12)
    # the cup: saucer, body, coffee, handle
    rev(r, [(2.28, .5), (2.36, .82), (2.4, .82), (2.38, .4)], (0, 0, 0), "cream_d cream_l", 12, lambda k, i: 0 if k == 0 else 1)
    rev(r, [(2.36, .28), (2.44, .44), (2.64, .6), (2.98, .68), (2.98, .6), (2.88, .56)], (0, 0, 0), "cream_l burg cream coal", 12,
        lambda k, i: 3 if k == 5 else (1 if k == 2 else 0))
    c(r, .575, .04, (0, 2.89, 0), "leather_d", 12)
    tube(r, [(.55, 2.88, 0), (.85, 2.9, 0), (.96, 2.74, 0), (.82, 2.58, 0), (.48, 2.6, 0)], .06, "cream_l", 6)
    awning(r, -W - .15, W + .15, (2.16, D), (1.88, D + .54), 7, "bottle cream", .18)
    for q in (-1, 1):
        art(r, (0, .58, D), (0, 0, 1), [rect(q * .62, 0, .95, .56)], "burg_l", .02)
    text(r, "COFFEE", (0, .58, D), (0, 0, 1), .21, "cream_l", .22, .034, 1.5)
    # machine, cups, cake under glass
    rev(r, [(1.08, .19), (1.14, .2), (1.56, .2), (1.64, .13), (1.72, .13), (1.8, .03)], (-.72, 0, .62), "brass_l brass", 9, lambda k, i: 1 if k in (0, 3) else 0)
    s(r, (-.72, 1.22, .8), (-.72, 1.22, .92), .06, "soot")
    c(r, .1, .06, (-.72, 1.82, .62), "burg", 7)
    for x, z in ((-.35, .85), (-.12, .72), (.1, .9)):
        c(r, .06, .1, (x, 1.14, z), "cream_l", 6, r2=.08)
    c(r, .24, .05, (.72, 1.1, .7), "tile", 10)
    rev(r, [(1.11, .17), (1.23, .17), (1.24, .02)], (.72, 0, .7), "leather cream", 9, lambda k, i: k)
    for y in (1.4, 1.76):
        bx(r, (2.3, .04, .16), (0, y - .1, -.33), "wood")
        for i in range(7):
            if (i * 3 + int(y * 10)) % 5:
                c(r, .07, .16, (-.95 + i * .31, y - .015, -.32), ("brass_d", "tile", "cream", "bottle_l")[i % 4], 6)
    # stools, one has fallen
    for x, z in ((-.75, .98), (.0, 1.02)):
        c(r, .19, .06, (x, .62, z), "velvet", 9)
        c(r, .035, .6, (x, .31, z), "brass_d", 5)
        c(r, .16, .04, (x, .02, z), "soot", 8)
    f = grp("Fallen", r, (1.0, .19, 1.0), rot=(0, -28, 90))
    c(f, .19, .06, (0, .31, 0), "velvet", 9)
    c(f, .035, .6, (0, 0, 0), "brass_d", 5)
    c(f, .16, .04, (0, -.29, 0), "soot", 8)
    # back
    art(r, (0, 1.68, -D + .01), (0, 0, -1), [rect(0, -.04, 1.7, .86)], "cream", .02)
    for q in (-1, 1):
        art(r, (q * (W - .01), 1.6, -.1), (q, 0, 0), [rect(0, 0, .7, .8)], "soot", .016)
        art(r, (q * (W - .01), 1.6, -.1), (q, 0, 0), [rect(0, .28, .36, .06)] + [rect(-.08, .12 - k * .13, .36, .035) for k in range(4)] + [rect(.23, .12 - k * .13, .08, .035) for k in range(4)], "cream", .03)
    text(r, "COFFEE", (0, 1.8, -D + .01), (0, 0, -1), .17, "burg", .22, .034)
    text(r, "UNTIL 4:15", (0, 1.42, -D + .01), (0, 0, -1), .1, "burg_d", .22, .034)
    col(r, "Kiosk", (2.8, 2.6, 2.0), (0, 1.3, 0))
    for o in r.children:
        o.location.y += .15


@prop("Depot_MailCar", (2, 2.2, 4.4), 1700)
def mail_car(r):
    """Post van in faded yellow. The rear doors stand open, a bag lies in the street."""
    Y, YL = "brass_l", "gold_l"
    bx(r, (1.3, .2, 3.62), (0, .48, .27), "soot_d")
    # box body: floor, sides, roof; open at the rear
    for q in (-1, 1):
        bx(r, (.08, 1.36, 1.8), (q * .84, 1.24, -.67), Y)
        bx(r, (.06, .1, 1.8), (q * .87, 1.02, -.655), "burg")
        bx(r, (.06, 1.3, .07), (q * .888, 1.24, -1.56), "burg_d")
        horn(r, (q * .88, 1.46, -.66), (q, 0, 0), .32, "burg_d", .016)
        # doors swung out
        g = grp("Door", r, (q * .84, 1.24, -1.6), -q * 56)
        bx(g, (.8, 1.3, .06), (-q * .4, 0, 0), Y)
        bx(g, (.82, .1, .084), (-q * .4, -.2, 0), "burg")
        bx(g, (.05, .3, .1), (-q * .7, .05, 0), "soot")
        art(g, (-q * .4, .36, -.03), (0, 0, -1), [rect(0, 0, .42, .3)], "glass", .014)
    bx(r, (1.58, .08, 1.7), (0, .58, -.68), "wood_d")
    bx(r, (1.62, 1.34, .08), (0, 1.26, .15), Y)
    prismz(r, [(-.92, 1.9), (-.7, 2.06), (-.3, 2.14), (.3, 2.14), (.7, 2.06), (.92, 1.9)], -1.64, 1.04, "cream_d", lambda i: 0)
    bx(r, (1.0, .06, .3), (0, 2.15, -.6), "cream")
    # cab and bonnet
    prism(r, [(.2, .55), (1.0, .55), (1.0, 1.24), (.88, 1.92), (.2, 1.92)], .82, (0, 0, 0), Y)
    prism(r, [(.95, .575), (2.0, .575), (2.04, .98), (1.94, 1.14), (.95, 1.26)], (.6, .46, .7, 1.26), (0, 0, 0), Y)
    a, e = Vector((0, 1.3, .99)), Vector((0, 1.86, .892))
    n = (0, .17, 1)
    art(r, (0, 1.58, .945), n, [rect(-.36, 0, .62, .46), rect(.36, 0, .62, .46)], "glass", .014)
    art(r, (0, 1.58, .945), n, [[(-.55, -.2), (-.42, -.2), (-.2, .2), (-.33, .2)], [(.2, -.2), (.28, -.2), (.5, .2), (.42, .2)]], "glass_l", .026)
    for q in (-1, 1):
        art(r, (q * .82, 1.56, .55), (q, 0, 0), [rect(0, 0, .56, .5)], "glass", .014)
        art(r, (q * .82, 1.0, .55), (q, 0, 0), [rect(0, .22, .68, .06)], "burg", .016)
        bx(r, (.05, .05, .16), (q * .84, 1.16, .35), "brass_d")
        # wings and running board
        prism(r, [(1.0, .42), (1.05, .74), (1.28, .92), (1.62, .92), (1.92, .72), (1.98, .5), (1.86, .5), (1.6, .8), (1.3, .8), (1.14, .66), (1.1, .42)], .17, (q * .72, 0, 0), "burg_d")
        prism(r, [(-1.9, .5), (-1.82, .82), (-1.6, .96), (-1.24, .96), (-1.02, .82), (-.94, .5), (-1.04, .5), (-1.14, .74), (-1.3, .84), (-1.54, .84), (-1.72, .74), (-1.8, .5)], .09, (q * .92, 0, .47), "burg_d")
        bx(r, (.24, .06, 1.6), (q * .82, .43, .25), "soot")
        for z in (1.45, -.95):
            c(r, .4, .2, (q * .8, .4, z), "tire", 12, "x")
            c(r, .22, .24, (q * .8, .4, z), "cream_d", 8, "x")
            c(r, .08, .28, (q * .8, .4, z), "brass_d", 6, "x")
        c(r, .15, .18, (q * .5, .98, 2.02), "brass_d", 9, "z", r2=.18)
        c(r, .15, .05, (q * .5, .98, 2.12), "cream_l", 9, "z")
    # grille, bumper, plate
    prismz(r, [(-.3, .56), (.3, .56), (.3, 1.06), (.2, 1.2), (-.2, 1.2), (-.3, 1.06)], 1.9, 2.07, "brass")
    art(r, (0, .84, 2.07), (0, 0, 1), [rect(x, 0, .05, .44) for x in (-.2, -.1, 0, .1, .2)], "soot_d", .014)
    bx(r, (1.7, .12, .14), (0, .46, 2.13), "soot_l")
    text(r, "MAIL", (0, 2.01, 1.04), (0, 0, 1), .1, "burg_d", .24)
    # load: bags inside and one that fell out
    for x, y, z, sd, k in ((-.35, .92, -.6, 1, "linen"), (.38, .88, -.95, 2, "cloth"), (.3, .89, -.15, 3, "linen"), (-.3, .84, -1.25, 4, "cloth")):
        bev.blob("p", (.36, .33, .33), (x, y, z), ms("cloth_d %s %s" % (k, k)), r, seed=sd, subdiv=1, jit=.1)
    bev.blob("p", (.34, .24, .27), (.1, .2, -1.86), ms("cloth_d linen linen"), r, seed=8, subdiv=1, jit=.1)
    for x, z, a_ in ((-.4, -2.0, 20), (-.3, -1.6, 70), (.55, -2.05, -30)):
        bx(r, (.22, .03, .15), (x, .014, z), "cream_l", rot_y=a_)
    col(r, "Car", (1.9, 2.0, 4.1), (0, 1.0, 0))


# ================================================================ platform and hall

@prop("Depot_Bench", (2.36, 1.08, .8), 500)
def bench(r):
    """Slatted bench with cast iron ends. Somebody forgot a book."""
    for x in (-1.08, 0, 1.08):
        prism(r, [(-.36, 0), (-.24, 0), (-.18, .4), (.24, .4), (.24, 0), (.36, 0), (.33, .49), (-.2, .49), (-.33, 1.08), (-.41, 1.05), (-.28, .45)], .045, (x, 0, 0), "bottle_d")
    for i in range(4):
        bx(r, (2.36, .06, .115), (0, .505 + .004 * (i % 2), .29 - i * .135), "wood_l" if i != 1 else "wood")
    for i in range(3):
        y = .63 + i * .165
        bx(r, (2.36, .115, .045), (0, y, -.222 - i * .036), "wood_l" if i != 2 else "wood", rot=(-12.5, 0, 0))
    for x in (-1.08, 1.08):
        s(r, (x, .44, .28), (x, .76, .3), .06, "bottle")
        s(r, (x, .75, .34), (x, .77, -.28), .07, "bottle")
        c(r, .06, .1, (x, .77, .34), "brass", 7, "x")
    bx(r, (.24, .05, .17), (.62, .55, .1), "burg", rot_y=24)
    bx(r, (.21, .04, .15), (.62, .585, .1), "cream_l", rot_y=30)
    col(r, "Bench", (2.4, 1.0, .75), (0, .5, 0))


@prop("Depot_Luggage_A", (1.7, 1.4, 1.24), 600)
def luggage_a(r):
    """A family's pile."""
    trunk(r, (-.1, 0, -.12), (1.35, .62, .75), "bottle", 4)
    case(r, (-.2, .63, -.14), (.95, .26, .6), "leather", -8, "leather_d")
    case(r, (-.08, .9, -.12), (.72, .2, .46), "burg", 14, "brass_d")
    hatbox(r, (-.12, 1.11, -.12), .2, .26, "cream", "burg_l")
    case(r, (.3, .02, .42), (.8, .2, .52), "brass_d", 0, "leather_d", rot=(76, 8, 0))
    case(r, (-.55, 0, .44), (.6, .24, .3), "blue_d", -20, "cream_d", tag="cream_l burg")
    s(r, (.78, .0, .2), (.66, .8, -.02), .05, "soot")
    tube(r, [(.665, .78, -.01), (.65, .92, -.03), (.72, .96, 0), (.76, .9, .02)], .022, "brass_l", 5)
    col(r, "Pile", (1.5, 1.1, .95), (-.05, .55, .03))


@prop("Depot_Luggage_B", (1.49, 1.46, 1.13), 600)
def luggage_b(r):
    """A wardrobe trunk that burst open, evening clothes still on the rail."""
    # left half with drawers, right half with the rail
    for q, key, a in ((-1, "burg", 32), (1, "burg", -32)):
        g = grp("Half", r, (q * .33, .006 + q * .006, -.16), a)
        bx(g, (.62, 1.37, .05), (0, .722, -.22), key)
        for e in (-1, 1):
            bx(g, (.05, 1.4, .44), (e * .29, .72, -.01), key)
            bx(g, (.09, .1, .5), (e * .285, 1.4, -.005), "brass_d")
            bx(g, (.09, .1, .5), (e * .285, .08, -.005), "brass_d")
        bx(g, (.56, .05, .41), (0, .078, -.012), key)
        bx(g, (.56, .036, .41), (0, 1.395, -.012), key)
        bx(g, (.6, .045, .065), (0, .72, -.24), "leather")
        if q < 0:
            for i in range(4):
                bx(g, (.51, .27, .34 + (.16 if i == 1 else 0)), (0, .25 + i * .3, .0 + (.08 if i == 1 else 0)), "linen" if i % 2 else "cream_d")
                bx(g, (.12, .03, .05), (0, .25 + i * .3, .18 + (.16 if i == 1 else 0)), "brass")
            bev.blob("p", (.2, .07, .12), (.02, .7, .2), ms("velvet_d velvet velvet"), g, seed=3, subdiv=1, jit=.12)
        else:
            s(g, (-.28, 1.28, 0), (.28, 1.28, 0), .035, "brass_l")
            for i, (k, h) in enumerate((("bottle_l", .82), ("cream_l", .96), ("soot_l", .72), ("velvet", .9))):
                x = -.19 + i * .125
                bx(g, (.085, h, .27), (x, 1.29 - h / 2, .02), k, taper=.72)
    for x, z, k, a, sd in ((-.05, .42, "cream_l", 0, 1), (.42, .4, "velvet", 0, 2)):
        bev.blob("p", (.26, .07, .17), (x, .05, z), ms(f"{k} {k} {k}"), r, seed=sd, subdiv=1, jit=.16)
    for q in (0, 1):        # one pair of dancing shoes
        prism(r, [(-.11, .0), (-.08, .09), (-.02, .04), (.12, .0), (.12, .05), (.02, .1), (-.09, .13), (-.13, .1)], .035, (-.52 + q * .13, 0, .45), "brass_l", rot_y=-20 + q * 30)
    col(r, "Trunk", (1.4, 1.4, .75), (0, .7, -.12))


@prop("Depot_Luggage_C", (1.04, .94, 1.07), 450)
def luggage_c(r):
    """Two cases and a bird cage, its door open."""
    case(r, (-.12, 0, -.12), (.9, .28, .6), "bottle_l", 6, "leather_d")
    case(r, (.12, .02, .36), (.62, .18, .44), "leather", 0, "brass_d", rot=(74, -10, 0))
    c(r, .235, .05, (-.2, .315, -.12), "brass_d", 9)
    for i in range(9):
        a = 2 * math.pi * i / 9
        x, z = math.cos(a) * .215, math.sin(a) * .215
        if i != 2:
            s(r, (-.2 + x, .32, -.12 + z), (-.2 + x, .7, -.12 + z), .019, "brass_l")
        s(r, (-.2 + x * .985, .69, -.12 + z * .985), (-.2 + x * .1, .88, -.12 + z * .1), .032, "brass_l")
    hoop(r, .215, .03, (-.2, .69, -.12), "brass", 9, 3)
    c(r, .04, .1, (-.2, .89, -.12), "brass", 5)
    s(r, (-.402, .5, -.046), (.015, .5, -.12), .018, "wood")
    bx(r, (.05, .02, .15), (-.52, .012, .34), "cream_l", rot_y=-40)      # a feather
    recentre(r)
    col(r, "Pile", (1.0, .8, .85), (-.05, .4, .02))


def spoke_wheel(r, at, R, key, n=8, axis="x", rim="soot_l", w=.07):
    x, y, z = at
    hoop(r, R - .035, .045, at, rim, 12, 4, axis)
    c(r, R * .2, w * 1.7, at, "brass_d", 7, axis)
    for i in range(n):
        a = 2 * math.pi * i / n
        u, v = math.cos(a) * (R - .04), math.sin(a) * (R - .04)
        o = lambda q: (x, y + u * q, z + v * q) if axis == "x" else (x + u * q, y + v * q, z)
        s(r, o(.19), o(1), w * .7, key)


@prop("Depot_LuggageCart", (1.5, 1.78, 2.64), 1400)
def luggage_cart(r):
    """Porter's cart, piled up and never pushed off."""
    bx(r, (1.2, .1, 2.0), (0, .61, -.1), "bottle_d")
    for i in range(5):
        bx(r, (.23, .05, 2.06), (-.5 + i * .25, .67, -.1), "wood_l" if i % 2 else "wood")
    for q in (-1, 1):
        spoke_wheel(r, (q * .69, .42, -.45), .42, "burg", 8)
        spoke_wheel(r, (q * .69, .26, .62), .26, "burg", 6)
    for z, y in ((-.45, .42), (.62, .26)):
        c(r, .04, 1.4, (0, y, z), "soot", 6, "x")
        for q in (-1, 1):
            s(r, (q * .45, y, z), (q * .45, .6, z), .09, "soot")
    # end rail and drawbar
    for q in (-1, 1):
        s(r, (q * .54, .62, -1.08), (q * .54, 1.5, -1.16), .06, "brass")
    for y, z in ((1.12, -1.128), (1.5, -1.16)):
        s(r, (-.56, y, z), (.56, y, z), .055, "brass")
    s(r, (0, .3, .7), (0, .74, 1.42), .06, "soot_l")
    s(r, (-.2, .74, 1.42), (.2, .74, 1.42), .055, "brass_d")
    s(r, (0, .27, .6), (0, .3, .72), .12, "soot")
    trunk(r, (-.05, .685, -.55), (1.0, .55, .72), "burg", 90 + 4)
    case(r, (.02, .685, .36), (.95, .28, .62), "leather", 6, "leather_d")
    case(r, (-.02, .975, .33), (.75, .22, .5), "bottle_l", -10, "brass_d")
    case(r, (-.05, 1.245, -.55), (.86, .24, .55), "brass_d", 86, "leather_d")
    hatbox(r, (-.02, 1.495, -.62), .23, .28, "cream_l", "bottle")
    bev.blob("p", (.2, .12, .16), (.0, 1.27, .32), ms("velvet_d velvet velvet"), r, seed=6, subdiv=1, jit=.12)
    recentre(r)
    col(r, "Cart", (1.4, 1.4, 2.2), (0, .7, -.1))


@prop("Depot_Lamp", (1.7, 4.3, .5), 450)
def lamp_post(r):
    """Platform lamp with two globes."""
    taper(r, foot(.25, .25, .08), 0, foot(.21, .21, .07), .42, "bottle_d")
    c(r, .15, .1, (0, .46, 0), "brass_d", 8)
    c(r, .085, 3.4, (0, 2.1, 0), "bottle", 8, r2=.055)
    for y in (1.5, 3.1):
        c(r, .11, .07, (0, y, 0), "brass", 8)
    # stepped arm
    prismz(r, [(-.72, 3.72), (.72, 3.72), (.62, 3.82), (.24, 3.82), (.18, 4.0), (-.18, 4.0), (-.24, 3.82), (-.62, 3.82)], -.035, .035, "bottle_l")
    c(r, .06, .34, (0, 4.13, 0), "brass_l", 6, r2=.012)
    for q in (-1, 1):
        c(r, .13, .1, (q * .62, 3.7, 0), "brass", 8, r2=.07)
        rev(r, [(3.28, .07), (3.34, .17), (3.5, .23), (3.62, .17), (3.68, .1)], (q * .62, 0, 0), AMBER, 8)
        c(r, .05, .07, (q * .62, 3.26, 0), "brass_d", 6)
    bx(r, (.62, .26, .05), (0, 2.72, 0), "cream")
    for k in (-1, 1):
        art(r, (0, 2.72, k * .025), (0, 0, k), [[(-.22, -.03), (.05, -.03), (.05, -.09), (.22, 0), (.05, .09), (.05, .03), (-.22, .03)]], "burg")
    point(r, "Light", (0, 3.4, 0))
    col(r, "Post", (.4, 3, .4), (0, 1.5, 0))


@prop("Depot_TicketDesk", (4.2, 2.7, 1.4), 1100)
def ticket_desk(r):
    """Ticket counter with three brass windows, front +z. One is still open."""
    bx(r, (4.06, .16, 1.2), (0, .08, 0), "soot")
    bx(r, (3.96, .92, 1.06), (0, .58, 0), "wood")
    bx(r, (4.16, .08, 1.36), (0, 1.07, 0), "tile")
    for i in range(3):
        x = -1.3 + i * 1.3
        art(r, (x, .6, .53), (0, 0, 1), [rect(0, 0, 1.08, .66)], "burg", .016)
        art(r, (x, .6, .53), (0, 0, 1), [[(0, -.26), (.2, 0), (0, .26), (-.2, 0)]], "brass", .03)
        art(r, (x, .6, -.53), (0, 0, -1), [rect(0, .16, 1.06, .28), rect(0, -.17, 1.06, .28)], "wood_l", .016)
        art(r, (x, .6, -.53), (0, 0, -1), [rect(0, .16, .18, .05), rect(0, -.17, .18, .05)], "brass", .03)
        # windows
        for k in range(1, 6):
            if not (i == 1 and k in (2, 3, 4)):
                s(r, (x - .55 + k * .183, 1.36, .24), (x - .55 + k * .183, 2.08, .24), .034, "brass_l")
        s(r, (x - .6, 1.36, .24), (x + .6, 1.36, .24), .05, "brass_d")
        if i != 1:
            bx(r, (.74, .16, .04), (x, 1.88, .268), "cream_l")
            text(r, "CLOSED", (x, 1.88, .288), (0, 0, 1), .066, "burg_d", .22)
        c(r, .13, .04, (x + .25, 1.12, .48), "brass_d", 8)
    for i in range(4):
        x = -1.95 + i * 1.3
        bx(r, (.14, 1.1, .2), (x, 1.62, .24), "wood_d")
        bx(r, (.05, 1.1, .24), (x, 1.62, .24), "brass")
    bx(r, (4.1, .42, .33), (0, 2.34, .24), "bottle")
    bx(r, (4.16, .06, .39), (0, 2.13, .24), "brass")
    for w, y in ((4.16, 2.55), (2.6, 2.6), (1.4, 2.66)):
        bx(r, (w, .08, .36 - .04 * (y - 2.55) / .055), (0, y, .24), "brass_d" if w == 2.6 else "brass")
    for k in (-1, 1):
        text(r, "TICKETS", (0, 2.325, .24 + k * .165), (0, 0, k), .18, "cream_l", .2, .014, 1.6)
    # on the counter: rolls of tickets, the bell, a green lamp, coins at the open window
    for x, k in ((-1.55, "brass_l"), (-1.36, "burg_l"), (1.62, "cream_l")):
        c(r, .08, .1, (x, 1.15, -.2), k, 8)
    c(r, .09, .07, (.42, 1.14, .5), "brass_l", 8, r2=.03)
    c(r, .09, .04, (-.36, 1.12, -.18), "brass", 8)
    c(r, .025, .3, (-.36, 1.28, -.18), "brass", 5)
    prism(r, [(-.1, 1.4), (.1, 1.4), (.05, 1.52), (-.05, 1.52)], .17, (-.36, 0, -.18), "bottle_l")
    art(r, (0, 1.11, .45), (0, 1, 0), [disc(-.12, .06, .035, 6), disc(-.02, -.02, .035, 6), disc(-.16, -.06, .035, 6), rect(-.4, 0, .16, .09), rect(-.44, .13, .16, .09)], "brass_l cream_l", .016, (0, 0, -1), [0, 0, 0, 1, 1])
    col(r, "Desk", (4.1, 1.15, 1.2), (0, .57, 0))
    col(r, "Windows", (4.1, 1.55, .3), (0, 1.9, .24))


@prop("Depot_WaitingRow", (3.2, 1.23, 1.44), 800)
def waiting_row(r):
    """Double row of velvet seats, back to back."""
    for i in range(5):
        x = -1.52 + i * .76
        prism(r, [(-.72, 0), (-.6, 0), (-.56, .38), (.56, .38), (.6, 0), (.72, 0), (.7, .68), (.16, .68), (.1, 1.12), (-.1, 1.12), (-.16, .68), (-.7, .68)], .045, (x, 0, 0), "wood_d")
        for q in (-1, 1):
            bx(r, (.12, .06, .56), (x, .7, q * .44), "brass_d")
    bx(r, (3.2, .07, .26), (0, 1.14, 0), "brass_d")
    for i in range(4):
        x = -1.14 + i * .76
        for q in (-1, 1):
            torn = (i, q) in ((2, 1),)
            b(r, (.7, .14, .5), (x, .46, q * .43), "velvet_d velvet velvet", bevel=0)
            b(r, (.69, .58, .1), (x, .8, q * .13), "velvet_d velvet velvet_d", bevel=0, rot=(-q * 7, 0, 0))
            if torn:
                art(r, (x, .53, q * .43), (0, 1, 0), [[(-.2, -.12), (.02, -.05), (.2, -.14), (.1, .05), (.16, .15), (-.05, .08), (-.18, .13)]], "cream_l", .014, (0, 0, -1))
    # what was left behind: newspaper, a child's scarf
    bx(r, (.36, .03, .26), (-1.14, .54, -.45), "cream_l", rot_y=18)
    prism(r, [(.15, 1.215), (.21, 1.215), (.295, .6), (.235, .6)], .08, (1.3, 0, 0), "brass_l")
    prism(r, [(-.17, 1.165), (.17, 1.165), (.17, 1.23), (-.17, 1.23)], .095, (1.3, 0, 0), "brass_l")
    col(r, "Seats", (3.2, 1.1, 1.35), (0, .55, 0))


@prop("Depot_Phone", (1.2, 2.78, 1.2), 700)
def phone(r):
    """Phone box. The door is ajar, the receiver hangs off the hook."""
    W = .5
    bx(r, (1.16, .14, 1.16), (0, .07, 0), "soot")
    for x in (-1, 1):
        for z in (-1, 1):
            bx(r, (.13, 2.2, .13), (x * W, 1.2, z * W), "burg")
    bx(r, (1.0, .05, 1.0), (0, .15, 0), "tile_d")
    for n in ((0, 0, -1), (1, 0, 0), (-1, 0, 0)):        # three glazed sides
        d = Vector(n)
        u = Vector((abs(n[2]), 0, abs(n[0])))
        sz = lambda w, h, t: (w if n[2] else t, h, t if n[2] else w)
        bx(r, sz(.9, .5, .05), d * W + Vector((0, .4, 0)), "burg")
        bx(r, sz(.9, 1.7, .025), d * W + Vector((0, 1.42, 0)), "glass")
        for y in (.98, 1.42, 1.84):
            bx(r, sz(.9, .05, .07), d * W + Vector((0, y, 0)), "burg_l")
        s(r, d * W + Vector((0, .6, 0)), d * W + Vector((0, 2.12, 0)), .085, "burg_l")
        art(r, d * (W + .015) + Vector((0, 1.63, 0)), n, [[(-.38, -.14), (-.2, -.14), (-.06, .14), (-.24, .14)]], "glass_l", .012)
    # door, open
    g = grp("Door", r, (-.44, .025, .5), 58)
    bx(g, (.84, .5, .04), (.43, .42, 0), "burg")
    bx(g, (.86, 1.48, .018), (.43, 1.385, 0), "glass")
    for x in (.03, .83):
        bx(g, (.07, 1.98, .06), (x, 1.17, 0), "burg_l")
    for y in (.98, 1.42, 2.12):
        bx(g, (.8, .05, .08), (.43, y, 0), "burg_l")
    bx(g, (.05, .24, .12), (.74, 1.1, .0), "brass_l")
    # roof with glowing signs
    bx(r, (1.16, .34, 1.16), (0, 2.42, 0), "burg_d")
    for n in ((0, 0, 1), (0, 0, -1), (1, 0, 0), (-1, 0, 0)):
        d = Vector(n)
        art(r, d * .58 + Vector((0, 2.42, 0)), n, [rect(0, 0, .94, .22)], AMBER, .014)
        text(r, "PHONE", d * .58 + Vector((0, 2.42, 0)), n, .092, "soot_d", .24, .028, 1.6)
    bx(r, (1.2, .06, 1.2), (0, 2.6, 0), "brass_d")
    taper(r, foot(.54, .54, .1), 2.62, foot(.26, .26, .06), 2.78, "burg burg_l", lambda i: i % 2)
    # the telephone
    bx(r, (.4, .55, .142), (0, 1.5, -.405), "soot_d")
    c(r, .1, .04, (.05, 1.56, -.33), "brass_l", 9, "z")
    bx(r, (.5, .05, .28), (0, 1.14, -.36), "wood")
    tube(r, [(-.15, 1.35, -.36), (-.24, .9, -.2), (-.12, .52, -.02), (-.05, .62, .1)], .016, "soot", 4)
    bx(r, (.07, .07, .28), (-.05, .62, .16), "soot_d", rot=(18, 15, 0))
    col(r, "Box", (1.15, 2.6, 1.1), (0, 1.3, -.02))


@prop("Depot_Planter", (2.05, 2.03, 1.87), 600)
def planter(r):
    """Stone bowl with a palm that nobody waters."""
    g = random.Random(5)
    rev(r, [(0, .52), (.1, .52), (.16, .36), (.3, .34), (.5, .62), (.68, .72), (.8, .74), (.8, .6), (.68, .56)], (0, 0, 0), "cream_d cream brass_d", 10,
        lambda k, i: 2 if k == 5 else (0 if k in (1, 2) else 1))
    c(r, .6, .06, (0, .7, 0), "soil", 10)
    bev.loft("p", [(.7, .12, 0, 0), (1.0, .085, .04, .02), (1.3, .09, .02, .05), (1.62, .055, .05, .04)], (0, 0, 0), ms("wood_d wood"), r, 6, lambda f: int(f.center.y * 4) % 2)
    for i in range(11):
        dead = i in (2, 6, 7)
        a = 2 * math.pi * i / 11 + g.uniform(-.15, .15)
        up = i % 3 == 0 and not dead
        leaf(r, (.05, 1.58 - .05 * (i % 2), .04), a, .95 if up else g.uniform(1.1, 1.22), .17, 1.35 if up else (.95 if not dead else .35), 1.0 if not dead else 1.1,
             "straw_d wood" if dead else ("green green_d" if i % 2 else "bottle_l green_d"))
    for x, z, a in ((.8, .3, 1.2), (-.62, .66, 3.4)):
        leaf(r, (x, .015, z), a, .34, .05, .1, .1, "straw_d wood", 2)
    tuft(r, (.25, .7, -.2), .22, 5, 4, "straw straw_d")
    recentre(r)
    col(r, "Bowl", (1.3, .9, 1.3), (0, .45, 0))


@prop("Depot_Statue", (3.15, 4.25, 2.36), 1300)
def statue(r):
    """The winged wheel of the railway company, bronze gone green."""
    taper(r, foot(1.18, 1.18, .4), 0, foot(1.18, 1.18, .4), .16, "conc_d")
    taper(r, foot(.96, .96, .32), .14, foot(.96, .96, .32), .32, "conc")
    taper(r, foot(.74, .74, .24), .3, foot(.6, .6, .2), 1.75, "conc_l conc", lambda i: i % 2)
    taper(r, foot(.76, .76, .24), 1.72, foot(.76, .76, .24), 1.9, "conc_d conc_l")
    for k in (-1, 1):
        nn = (0, .097, k)
        art(r, (0, 1.05, k * .668), nn, [rect(0, 0, .86, .74)], "brass_d", .014)
        text(r, "ON", (0, 1.24, k * .65), nn, .125, "cream_l", .2, .028)
        text(r, "TIME", (0, .92, k * .681), nn, .125, "cream_l", .2, .028)
    # rail and sleepers under the wheel
    bx(r, (.9, .1, .22), (0, 1.94, 0), "tile_d")
    bx(r, (.16, .1, 1.2), (0, 1.995, 0), "bottle_l")
    R, Y = .92, 3.0
    hoop(r, R, .1, (0, Y, 0), "tile", 16, 6, "x")
    hoop(r, R + .06, .05, (.1, Y, 0), "tile_d", 16, 4, "x")
    c(r, .24, .34, (0, Y, 0), "tile_d", 10, "x")
    c(r, .12, .44, (0, Y, 0), "brass", 8, "x")
    for i in range(8):
        a = math.pi * i / 4 + .2
        s(r, (0, Y + math.cos(a) * .22, math.sin(a) * .22), (0, Y + math.cos(a) * R, math.sin(a) * R), .11, "tile_d" if i % 2 else "tile")
    # wings out of the hub: three rows of feathers each
    for q in (-1, 1):
        for row, (n, L0, L1, a0, a1, w, z) in enumerate(((6, 1.75, 1.1, 40, -14, .27, -.105), (5, 1.25, .8, 46, -8, .25, .03), (4, .75, .55, 52, 0, .24, .15))):
            for i in range(n):
                t = i / (n - 1)
                a = math.radians(a0 + (a1 - a0) * t)
                L = L0 + (L1 - L0) * t
                d, u = Vector((q * math.cos(a), math.sin(a), 0)), Vector((-q * math.sin(a), math.cos(a), 0))
                o = Vector((q * .16, Y + .12 - t * .22, z + i * .0156))
                P = [o - u * w * .3, o + d * L * .8 - u * w * .5, o + d * L, o + d * L * .86 + u * w * .5, o + u * w * .3]
                v = [tuple(p - Vector((0, 0, .02))) for p in P] + [tuple(p + Vector((0, 0, .02))) for p in P]
                mesh(r, v, [[4, 3, 2, 1, 0], [5, 6, 7, 8, 9]] + [[j, (j + 1) % 5, 5 + (j + 1) % 5, 5 + j] for j in range(5) if j != 4], ("tile", "bottle_l", "tile_d")[row] if i % 2 else ("tile_d", "tile", "bottle_l")[row])
    tuft(r, (1.05, .1, .75), .4, 7, 2)
    tuft(r, (-.9, .3, -.55), .3, 6, 3)
    col(r, "Base", (2.2, 2, 2.2), (0, 1, 0))
    col(r, "Wheel", (1.2, 2.6, 2.0), (0, 3.2, 0))


@prop("Depot_Chandelier", (2.8, 2.4, 2.8), 900)
def chandelier(r):
    """Three glowing rings. Origin = lowest point, hangs from the point 2.4 m above."""
    def ring(y, R, n, h):
        # a band of frosted glass between two brass hoops, open in the middle
        rev(r, [(y, R - .06), (y + h, R), (y + h, R - .07), (y, R - .13)], (0, 0, 0), AMBER, n, closed=True)
        for yy, rr, k in ((y, R - .06, "brass_d"), (y + h, R, "brass_l")):
            rev(r, [(yy - .04, rr + .02), (yy + .04, rr + .035), (yy + .01, rr - .15)], (0, 0, 0), k, n, closed=True)
        for i in range(0, n, 2):
            q = 2 * math.pi * i / n
            s(r, (math.cos(q) * (R - .05), y, math.sin(q) * (R - .05)), (math.cos(q) * (R + .012), y + h, math.sin(q) * (R + .012)), .06, "brass_d")
        for i in range(2):      # arms from the stem
            q = math.pi * i / 2 + R
            u = (math.cos(q) * (R - .1), math.sin(q) * (R - .1))
            s(r, (-u[0], y + .06 + .03 * i, -u[1]), (u[0], y + .06 + .03 * i, u[1]), .05, "brass")
    ring(1.0, 1.36, 12, .24)
    ring(.62, .92, 10, .24)
    ring(.26, .5, 8, .22)
    c(r, .07, 2.1, (0, 1.3, 0), "brass_d", 6)
    rev(r, [(0, .02), (.1, .1), (.2, .05), (.28, .16)], (0, 0, 0), "brass_l", 7)
    c(r, .2, .12, (0, 2.34, 0), "brass", 9)
    for i in range(4):
        a = math.pi * i / 2 + .4
        s(r, (math.cos(a) * 1.22, 1.23, math.sin(a) * 1.22), (math.cos(a) * .06, 2.2, math.sin(a) * .06), .04, "brass")
    point(r, "Light", (0, .2, 0))


# ================================================================ the tracks and the yard

@prop("Depot_Track_Straight", (3, .32, 6), 400)
def track(r):
    """Six metres of track along z, tileable. The ballast is open at the ends, the next piece follows."""
    g = random.Random(4)
    # ballast: strips of slightly different grey, broken up by cross rows
    xs = [-1.5, -1.24, -.5, .5, 1.24, 1.5]
    zs = [-3, -1.5, 0, 1.5, 3]
    v = [(x + (g.uniform(-.2, .2) if .4 < abs(x) < 1.4 else 0) * (abs(z) < 2.9), 0 if abs(x) > 1.4 else (.035 if abs(x) > 1 else .03),
          z + g.uniform(-.45, .45) * (abs(z) < 2.9)) for z in zs for x in xs]
    f, tn = [], []
    for j in range(4):
        for i in range(5):
            a = j * 6 + i
            f.append([a, a + 6, a + 7, a + 1])
            tn.append(g.choice((0, 0, 0, 1, 2)))
    mesh_up(r, v, f, "ballast ballast_d ballast_l", tn)
    for i in range(8):
        bx(r, (2.4, .08, .28), (g.uniform(-.03, .03), .035, -2.625 + i * .75), "wood_d" if i % 3 else "soil", rot_y=(1.4 if i % 2 else -1))
    for q in (-1, 1):
        x = q * RAIL
        prismz(r, [(x - .09, .06), (x + .09, .06), (x + .035, .1), (x + .035, RAIL_Y + .012), (x - .035, RAIL_Y + .012), (x - .035, .1)], -3, 3, "rust_d")
        art(r, (x, RAIL_Y + .012, 0), (0, 1, 0), [rect(0, 0, .056, 6)], "steel_l", .012, (0, 0, -1))
        for z in (-1.875, 1.125):
            bx(r, (.05, .034, .5), (x + q * .045, .104, z), "rust")
    for x, z, w, y in ((1.02, 1.55, .16, .03), (-1.1, -.75, .2, .03), (.1, -1.1, .17, .02), (-.2, 1.9, .15, .02), (1.2, -2.2, .13, .02)):
        bx(r, (w * 1.3, w * .8, w), (x, y + .02, z), "ballast_l", rot_y=x * 70, taper=.7)
    tuft(r, (-1.2, .02, 1.55), .3, 5, 1)
    tuft(r, (.3, .02, -1.9), .22, 4, 2)
    NOTES["Depot_Track_Straight"] = "Tiles every 6 m along z. Top of the rails 0.14 m, rails at x +-0.76 (the wheels of the Harvest wagons and of the trains)."


def mesh_up(r, v, f, key, tones):
    """Open surface that is only seen from above."""
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*p)) for p in v]
    for q, k in zip(f, tones):
        fc = bm.faces.new([vs[i] for i in q])
        fc.material_index = k
        fc.normal_update()
        if fc.normal.z < 0:
            fc.normal_flip()
    return bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)


@prop("Depot_Switch", (2.7, 1.72, .97), 700, own_check=swing("Anim_Arm", "z", 0, 62))
def switch(r):
    """Lever of a hand-thrown switch with its lantern. The arm leans toward -x and falls over to +x."""
    for z in (-.3, .3):
        bx(r, (2.6, .16, .26), (0, .08, z), "wood_d" if z < 0 else "soil")
    b(r, (.62, .3, .62), (-.55, .28, 0), "bottle_d", bevel=.03)
    bx(r, (.5, .06, .5), (-.55, .45, 0), "bottle")
    s(r, (-.3, .24, .0), (1.25, .24, .0), .07, "rust")
    bx(r, (.16, .14, .3), (1.2, .24, 0), "rust_d")
    for z in (-.07, .07):
        bx(r, (.16, .26, .05), (-.55, .56, z), "soot_l")
    axle(c(r, .045, .3, (-.55, .6, 0), "brass", 6, "z"))
    # lever with the weight, painted half white
    p = grp("Anim_Arm", r, (-.55, .6, 0))
    s(p, (.02, -.03, 0), (-.68, .92, 0), .07, "soot_l")
    s(p, (-.6, .82, 0), (-.8, 1.09, 0), .12, "burg")
    g = grp("Weight", p, (-.36, .49, 0), rot=(0, 0, 36))
    c(g, .19, .13, (0, -.1, 0), "cream_l", 10)
    c(g, .2, .15, (0, .025, 0), "soot", 10)
    # lantern on its post
    c(r, .05, .8, (.42, .5, 0), "soot_l", 6)
    b(r, (.34, .5, .34), (.42, 1.13, 0), "soot_d", bevel=.03)
    for name, y, key in (("Light_Red_0", 1.24, "glow_red"), ("Light_Green_0", 1.02, "glow_green")):
        g = grp("GRP_" + name, r, (.42, y, 0))
        for d in (1, -1):
            rev(g, [(.15, .1), (.21, .09), (.25, .04)], (0, 0, 0), key, 8, rot=(90 * d, 0, 0))
    mesh(r, [(.2, 1.37, -.22), (.64, 1.37, -.22), (.64, 1.37, .22), (.2, 1.37, .22), (.42, 1.58, 0)], [[0, 1, 4], [1, 2, 4], [2, 3, 4], [3, 0, 4], [0, 1, 2, 3]], "brass_d brass", [0, 1, 0, 1, 0])
    tuft(r, (.8, .0, .42), .3, 5, 4)
    col(r, "Box", (1.4, .9, .8), (-.1, .45, 0))


@prop("Depot_Buffer", (2.9, 1.65, 2.2), 700)
def buffer(r):
    """Buffer stop, the track comes from +z."""
    for q in (-1, 1):
        x = q * RAIL
        s(r, (x, .06, 1.1), (x, .1, .5), .1, "rust_d")
        s(r, (x, .08, .7), (x, 1.12, -.1), .13, "rust")
        s(r, (x, .04, -1.05), (x, 1.1, -.02), .16, "rust_d")
        s(r, (x, .1, .6), (x, .1, -1.0), .11, "rust_d")
        c(r, .1, .3, (x, 1.02, .28), "soot_l", 8, "z")
        c(r, .25, .08, (x, 1.02, .44), "soot", 12, "z")
        art(r, (x, 1.02, .48), (0, 0, 1), [disc(0, 0, .13, 10)], "steel_l", .014)
    v, f, tn = [], [], []
    n, w = 7, 2.9
    for i in range(n + 1):
        x = -w / 2 + w * i / n
        k = .1 if 0 < i < n else 0
        v += [(x - k, .8, -.05), (x + k, 1.24, -.05), (x + k, 1.24, .16), (x - k, .8, .16)]
    for i in range(n):
        a, e = i * 4, i * 4 + 4
        f += [[a + j, a + (j + 1) % 4, e + (j + 1) % 4, e + j] for j in range(4)]
        tn += [i % 2] * 4
    f += [[0, 1, 2, 3], [n * 4 + j for j in range(4)]]
    mesh(r, v, f, "red cream_l", tn + [0, 0])
    for z in (-.95, .52):
        bx(r, (2.3, .14, .24), (0, .05, z), "wood_d")
    # stop lamp
    b(r, (.3, .3, .24), (0, 1.38, .05), "soot_d", bevel=.02)
    g = grp("GRP_Light_Red_0", r, (0, 1.38, .05))
    for d in (1, -1):
        rev(g, [(.1, .115), (.16, .1), (.2, .05)], (0, 0, 0), "glow_red", 9, rot=(90 * d, 0, 0))
    bx(r, (.36, .04, .3), (0, 1.54, .05), "brass_d")
    c(r, .05, .1, (0, 1.6, .05), "brass", 6)
    heap(r, .62, .3, "ballast ballast_d ballast_l", 3, 8, 2, (0, 0, -.45), 1.3, .8)
    tuft(r, (1.15, 0, -.6), .4, 6, 1)
    tuft(r, (-1.1, 0, .2), .34, 5, 6)
    col(r, "Stop", (2.6, 1.3, 1.6), (0, .65, -.2))


@prop("Depot_WheelSets", (2.02, 1.18, 3.7), 900)
def wheel_sets(r):
    """Three axles on a piece of rail, one has rolled off."""
    for q in (-1, 1):
        bx(r, (.12, .12, 2.5), (q * RAIL, .1, .4), "rust_d")
    for z in (-.6, .4, 1.4):
        bx(r, (2.0, .1, .22), (0, .05, z), "wood_d")
    def axle_(g, y, key, hub):
        c(g, .075, 1.9, (0, y, 0), "rust", 7, "x")
        c(g, .12, .5, (0, y, 0), "rust_d", 7, "x")
        for q in (-1, 1):
            c(g, .5, .15, (q * RAIL, y, 0), key, 12, "x")
            c(g, .55, .06, (q * (RAIL - .1), y, 0), "soot", 12, "x")
            c(g, .3, .19, (q * RAIL, y, 0), hub, 9, "x")
    axle_(grp("A", r, (0, 0, 1.0)), .635, "steel_d", "burg")
    axle_(grp("B", r, (0, 0, -.12)), .635, "soot_l", "burg")
    axle_(grp("C", r, (.08, 0, -1.28), 17), .54, "steel_d", "rust")
    for q in (-1, 1):
        prism(r, [(1.42, .13), (1.68, .13), (1.5, .33)], .08, (q * RAIL, 0, 0), "wood_l")
    tuft(r, (.2, 0, -.7), .35, 6, 4)
    recentre(r)
    col(r, "Wheels", (1.95, 1.1, 2.9), (0, .55, 0))


@prop("Depot_RailStack", (6.1, .92, 1.93), 500)
def rail_stack(r):
    """Stacked rails on sleepers, the top layer has slipped."""
    def rail(y, z, x=0.0, a=0.0, k="rust"):
        g = grp("Rail", r, (x, y, z), a)
        prism(g, [(-.085, 0), (.085, 0), (.035, .05), (.035, .17), (-.035, .17), (-.035, .05)], 2.9, (0, 0, 0), k)
    for x in (-2.0, 0, 2.0):
        bx(r, (.26, .2, 1.7), (x, .1, 0), "wood_d", rot_y=x)
    for i in range(6):
        rail(.19, -.6 + i * .24, .1 * (i % 3 - 1), 0, "rust" if i % 2 else "rust_d")
    for x in (-1.9, 1.9):
        bx(r, (.16, .09, 1.45), (x, .395, 0), "wood")
    for i in range(5):
        rail(.43, -.48 + i * .24, -.09 * (i % 3 - 1), 0, "rust_d" if i % 2 else "rust")
    for x in (-1.6, 1.7):
        bx(r, (.14, .09, 1.1), (x, .635, -.05), "wood")
    for i, a in enumerate((0, 1.2, 7)):
        rail(.665 - .013 * i, -.32 + i * .27, .1 * i, a, ("steel_d", "rust", "steel_d")[i])
    for x in (-2.35, 2.35):     # chain over the stack
        s(r, (x, .1, -.84), (x, .89, -.4), .05, "soot")
        s(r, (x, .89, -.41), (x, .89, .3), .062, "soot")
        s(r, (x, .89, .29), (x, .1, .84), .05, "soot")
    tuft(r, (2.7, 0, .8), .4, 6, 2)
    tuft(r, (-1.1, 0, -.86), .35, 6, 3)
    col(r, "Stack", (5.9, .85, 1.5), (0, .42, 0))


@prop("Depot_SleeperPile", (2.6, 1.19, 2.42), 450)
def sleeper_pile(r):
    """Old sleepers, crosswise. Weeds live in it."""
    g = random.Random(6)
    ks = ("wood_d", "soil", "wood", "wood_d", "leather_d")
    for lay in range(4):
        n = (4, 4, 4, 3)[lay]
        for i in range(n):
            o = (i - (n - 1) / 2) * .62 + g.uniform(-.04, .04)
            a = g.uniform(-2.5, 2.5)
            y = .125 + lay * .238
            if lay % 2 == 0:
                bx(r, (2.5, .25, .3), (g.uniform(-.06, .06), y, o), ks[(i * 2 + lay) % 5], rot_y=a)
            else:
                bx(r, (.3, .25, 2.3), (o, y, g.uniform(-.06, .06)), ks[(i + lay) % 5], rot_y=a)
    bx(r, (2.4, .24, .28), (.1, 1.065, -.35), "wood", rot_y=9)
    for x, z, y in ((-.62, .3, .97), (.02, .45, .97)):
        bx(r, (.2, .05, .16), (x, y, z), "rust", rot_y=x * 40)
    for x, y, z, sd in ((1.15, 0, .9, 1), (-1.1, 0, -.95, 2), (.3, .5, .35, 3)):
        tuft(r, (x, y, z), .5, 7, sd)
    recentre(r)
    col(r, "Pile", (2.5, 1.15, 2.3), (0, .57, 0))


@prop("Depot_CoalHeap_A", (5.2, 1.95, 4.4), 600)
def coal_a(r):
    """Coal heap with a shovel."""
    heap(r, 2.15, 1.95, "coal coal_l coal soot", 3, 14, 6, (-.25, 0, 0), 1.08, .95, .15, 1.15)
    heap(r, 1.0, .75, "coal coal_l coal", 8, 10, 3, (1.55, 0, .75), 1.05, 1.0)
    lumps(r, [(2.0, 0, -.7), (1.6, 0, -1.35), (-2.2, 0, 1.3), (-1.2, 0, 1.95), (.6, 0, 1.95), (2.35, 0, -.1), (-2.45, 0, -.8)], "coal coal_l", 5, (.16, .34))
    bev.patch("p", 2.05, (.1, 0, 0), m("soot_d"), r, 12, 3, .02)
    s(r, (1.05, .55, -1.15), (1.5, 1.75, -1.55), .06, "wood_l")
    s(r, (1.36, 1.77, -1.6), (1.65, 1.74, -1.5), .06, "wood_l")
    prism(r, [(-.18, 0), (.2, .02), (.24, .06), (-.18, .05)], .17, (.98, .42, -1.1), "steel_l", rot=(68, 130, 0))
    recentre(r)
    col(r, "Heap", (3.3, 1.5, 2.9), (-.25, .75, 0))
    col(r, "Side", (1.4, .55, 1.4), (1.5, .27, .7))


@prop("Depot_CoalHeap_B", (3.05, 1.05, 2.6), 500)
def coal_b(r):
    """Small heap and a wheelbarrow."""
    heap(r, 1.15, 1.05, "coal coal_l coal", 11, 11, 4, (-.4, 0, 0), 1.0, 1.0, .15, 1.1)
    lumps(r, [(.3, 0, 1.1), (-1.3, 0, .9), (-.2, 0, -1.2), (.75, 0, .9)], "coal coal_l", 2, (.14, .27))
    g = grp("Barrow", r, (1.05, 0, -.15), 24)
    v = [(-.22, .42, -.38), (.22, .42, -.38), (.22, .36, .26), (-.22, .36, .26), (-.36, .74, -.52), (.36, .74, -.52), (.36, .74, .5), (-.36, .74, .5)]
    mesh(g, v, [[0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7], [0, 1, 2, 3], [4, 5, 6, 7]], "bottle bottle_l coal", [0, 1, 0, 1, 0, 2])
    heap(g, .36, .2, "coal coal_l coal", 5, 7, 2, (0, .73, 0), .9, 1.25)
    c(g, .19, .08, (0, .19, .62), "soot", 9, "x")
    for q in (-1, 1):
        s(g, (q * .06, .19, .66), (q * .26, .42, -.4), .05, "wood")
        s(g, (q * .26, .42, -.38), (q * .3, .56, -1.0), .05, "wood")
        s(g, (q * .24, 0, -.42), (q * .24, .45, -.34), .05, "soot_l")
    recentre(r)
    col(r, "Heap", (1.7, .9, 1.7), (-.5, .45, 0))


@prop("Depot_SteamCrane", (3, 5.9, 6), 2200)
def steam_crane(r):
    """Steam crane on its own truck, a grab full of coal hangs from the jib. The jib points to +z."""
    # truck
    bx(r, (2.3, .3, 5.0), (0, .86, -.4), "soot")
    for z in (-2.95, 2.13):
        bx(r, (2.6, .36, .16), (0, .86, z), "red" if z < 0 else "burg")
        for q in (-1, 1):
            c(r, .07, .2, (q * .8, .86, z + (.14 if z > 0 else -.0)), "soot_l", 6, "z")
    for z in (-2.1, -1.0, .4, 1.4):
        for q in (-1, 1):
            c(r, .4, .13, (q * RAIL, .4, z), "soot_l", 12, "x")
            c(r, .24, .18, (q * RAIL, .4, z), "burg", 8, "x")
    for z in (-1.55, .9):
        for q in (-1, 1):
            bx(r, (.12, .2, 1.7), (q * .9, .5, z), "soot_d")
    for z in (-1.9, 1.3):       # outriggers
        for q in (-1, 1):
            s(r, (q * .9, .86, z), (q * 1.4, .8, z), .15, "soot_l")
            c(r, .07, .8, (q * 1.36, .4, z), "steel", 6)
            c(r, .14, .07, (q * 1.36, .035, z), "soot", 8)
    c(r, 1.02, .22, (0, 1.1, -.5), "rust", 14)
    # house
    bx(r, (2.3, .16, 3.5), (0, 1.26, -.95), "soot_d")
    b(r, (2.2, 1.55, 1.7), (0, 2.08, -.55), "bottle", bevel=.04)
    prismz(r, [(-1.22, 2.82), (-.8, 3.08), (0, 3.18), (.8, 3.08), (1.22, 2.82)], -1.5, .42, "soot soot_l", lambda i: i % 2)
    for q in (-1, 1):
        art(r, (q * 1.1, 2.3, -.35), (q, 0, 0), [rect(0, 0, .8, .62)], "soot_d", .016)
        art(r, (q * 1.1, 1.62, -.55), (q, 0, 0), [rect(0, 0, 1.45, .07), rect(0, 1.03, 1.45, .06)], "brass", .02)
        art(r, (q * 1.1, 2.3, -.35), (q, 0, 0), [[(-.3, -.22), (-.12, -.22), (.1, .22), (-.08, .22)]], "glass_l", .028)
        text(r, "7", (q * 1.1, 2.24, -1.12), (q, 0, 0), .2, "brass_l", .22, .018)
        # big spur wheels of the winch
        c(r, .42, .1, (q * .98, 1.72, .72), "rust", 12, "x")
        c(r, .16, .16, (q * .98, 1.72, .72), "brass_d", 7, "x")
    c(r, .28, 1.9, (0, 1.72, .72), "wood", 10, "x")
    for q in (-1, 1):
        bx(r, (.1, .8, .5), (q * .78, 1.65, .62), "bottle_d")
    # boiler at the back, chimney
    c(r, .74, 1.6, (0, 2.1, -1.95), "bottle_l", 12)
    for y in (1.62, 2.55):
        c(r, .77, .08, (0, y, -1.95), "brass", 12)
    c(r, .74, .22, (0, 2.99, -1.95), "bottle_d", 12, r2=.34)
    c(r, .22, 1.0, (0, 3.5, -1.95), "soot", 9)
    rev(r, [(3.95, .24), (4.1, .33), (4.16, .33), (4.16, .24)], (0, 0, -1.95), "brass_d soot_d", 9, lambda k, i: 0 if k < 2 else 1)
    b(r, (1.7, .5, .3), (0, 1.6, -2.72), "soot_l", bevel=.03)
    c(r, .14, .16, (.0, 2.1, -2.68), "cream_l", 8, "z")
    # jib
    top, z1 = 5.72, 2.55
    P = lambda q, t: (q * (.62 + (.13 - .62) * t), 1.3 + (top - 1.3) * t, .55 + (z1 - .55) * t)
    for q in (-1, 1):
        s(r, P(q, 0), P(q, 1), .14, "brass_d", .2)
    for i in range(6):
        a, e = .08 + i * .15, .08 + (i + 1) * .15
        s(r, P(-1 if i % 2 else 1, a), P(1 if i % 2 else -1, e), .07, "brass_l")
        s(r, P(-1, a), P(1, a), .075, "brass_d")
    c(r, .3, .1, (0, top + .0, z1 + .02), "soot_l", 10, "x")
    axle(c(r, .07, .5, (0, top, z1 + .02), "brass", 6, "x"))
    s(r, (0, 3.15, -.4), (0, top - .05, z1 - .05), .04, "soot")
    for q in (-1, 1):
        s(r, (q * .5, 3.0, -.9), (q * .14, top - .1, z1 - .1), .045, "soot")
    # rope and grab
    s(r, (0, top - .1, z1 + .28), (0, 3.2, z1 + .28), .045, "soot")
    bx(r, (.5, .2, .24), (0, 3.15, z1 + .2), "burg")
    for q in (-1, 1):
        s(r, (q * .2, 3.12, z1 + .2), (q * .42, 2.6, z1 + .2), .07, "soot_l")
        prismz(r, [(q * .03, 2.12), (q * .3, 2.16), (q * .5, 2.4), (q * .46, 2.66), (q * .03, 2.66)], z1 - .1, z1 + .44, "rust")
    heap(r, .34, .2, "coal coal_l coal", 5, 8, 2, (0, 2.6, z1 + .17), 1.1, .72)
    streak(r, (1.1, 1.95, -.05), .22, .36, "rust_d", "x", 1, .036)
    streak(r, (-1.1, 1.95, -.95), .3, .4, "rust_d", "x", -1, .036)
    point(r, "Light", (0, 2.3, .4))
    col(r, "Crane", (2.4, 3.1, 5.1), (0, 1.55, -.4))


@prop("Depot_Handcar", (1.7, 1.6, 2.7), 1120, own_check=swing("Anim_Arm", "x", -15, 15))
def handcar(r):
    """Handcar, the way out in the north west. The pump beam rocks around x."""
    for z in (-.78, .78):
        for q in (-1, 1):
            c(r, .26, .1, (q * RAIL, .27, z), "soot_l", 11, "x")
            c(r, .3, .05, (q * (RAIL - .055), .27, z), "soot", 11, "x")
            c(r, .16, .13, (q * (RAIL + .025), .27, z), "burg", 7, "x")
        c(r, .05, 1.66, (0, .27, z), "rust", 6, "x")
        for q in (-1, 1):
            bx(r, (.1, .24, .2), (q * .5, .33, z), "soot")
    for q in (-1, 1):
        bx(r, (.14, .2, 2.4), (q * .5, .5, 0), "bottle_d")
    for i in range(8):
        bx(r, (1.66, .07, .3), (0, .625, -1.155 + i * .33), "wood_l" if i % 3 else "wood")
    for z in (-1.3, 1.3):
        bx(r, (1.7, .17, .08), (0, .6, z), "red")
        art(r, (0, .6, z + (.04 if z > 0 else -.04)), (0, 0, 1 if z > 0 else -1), [[(x - .12, -.075), (x, -.075), (x + .12, .075), (x, .075)] for x in (-.6, -.2, .2, .6)], "cream_l", .014)
    # stand
    for q in (-1, 1):
        s(r, (q * .2, .62, -.42), (q * .14, 1.36, 0), .09, "bottle")
        s(r, (q * .2, .62, .42), (q * .14, 1.36, 0), .09, "bottle")
        c(r, .1, .06, (q * .15, 1.36, 0), "brass_d", 7, "x")
    axle(c(r, .045, .44, (0, 1.36, 0), "brass", 6, "x"))
    p = grp("Anim_Arm", r, (0, 1.36, 0))
    s(p, (0, 0, -1.0), (0, .0, 1.0), .11, "burg")
    c(p, .11, .16, (0, 0, 0), "brass_d", 8, "x")
    for z in (-1.0, 1.0):
        s(p, (0, 0, z), (0, .2, z * 1.04), .07, "soot_l")
        s(p, (-.5, .2, z * 1.04), (.5, .2, z * 1.04), .055, "wood_l")
        for q in (-1, 1):
            bx(p, (.1, .075, .075), (q * .3, .2, z * 1.04), "brass")
    # luggage for the way: a box, a lantern, a rolled blanket
    case(r, (-.52, .65, .62), (.6, .22, .4), "leather", 84, "brass_d")
    c(r, .085, .5, (.55, .745, -.5), "velvet", 8, "z")
    for z in (-.605, -.39):
        c(r, .115, .05, (.55, .745, z), "leather_d", 8, "z")
    c(r, .1, .06, (.58, .68, .8), "soot", 8)
    c(r, .075, .18, (.58, .79, .8), AMBER, 8)
    c(r, .1, .07, (.58, .91, .8), "brass_d", 8, r2=.03)
    point(r, "Light", (.58, .8, .8))
    col(r, "Car", (1.7, .9, 2.5), (0, .45, 0))


@prop("Depot_MailBag", (1.1, .73, 1.08), 260)
def mail_bag(r):
    """Mail bag as the mail train drops it: easy to see from above."""
    rev(r, [(0, .34), (.07, .43), (.26, .47), (.44, .38), (.55, .17), (.6, .13), (.7, .2), (.72, .1)], (0, 0, 0), "cloth_d linen cream_l burg", 9,
        lambda k, i: 3 if k == 4 else (0 if k == 0 else (2 if k in (3, 5, 6) else 1)), jag=lambda k, i: ((i * 5) % 3 - 1) * (.02 if 1 < k < 6 else 0))
    for k in (0, 1):
        a = math.radians((-40, 140)[k])
        n = Vector((math.sin(a), .42, math.cos(a)))
        horn(r, Vector((math.sin(a) * .44, .34, math.cos(a) * .43)), n, .135, "burg", .035)
    for x, z, a in ((.44, .32, 20), (.5, -.12, -35), (-.35, .46, 60)):
        bx(r, (.24, .025, .16), (x, .013, z), "cream_l", rot_y=a)
        art(r, (x, .025, z), (0, 1, 0), [rect(.05, .03, .04, .04)], "red", .013, (0, 0, -1))
    recentre(r)


def dummy(r, coat, coat_d, hat, arm=1):
    """Shop-window mannequin, standing. No face."""
    c(r, .27, .05, (0, .025, 0), "brass_d", 12)
    for q in (-1, 1):
        s(r, (q * .085, .075, .02), (q * .085, .85, 0), .12 + q * .006, "soot_l")
        bx(r, (.17, .09, .27), (q * .09, .082, .07), "soot_d")
    n = 8
    rings = [(.55, .27, .19), (.95, .19, .14), (1.12, .165, .12), (1.38, .23, .135), (1.47, .19, .11), (1.5, .07, .06)]
    v = [(math.cos(2 * math.pi * (i + .5) / n) * w, y, math.sin(2 * math.pi * (i + .5) / n) * d) for y, w, d in rings for i in range(n)]
    f = [[k * n + i, k * n + (i + 1) % n, k * n + n + (i + 1) % n, k * n + n + i] for k in range(5) for i in range(n)] + [list(range(n)), list(range(5 * n, 6 * n))]
    mesh(r, v, f, f"{coat} {coat_d}", [1 if k == 1 or (k == 0 and i % 2) else 0 for k in range(5) for i in range(n)] + [1, 0])
    c(r, .05, .14, (0, 1.54, 0), "linen", 6)
    rev(r, [(1.58, .05), (1.63, .085), (1.72, .1), (1.8, .085), (1.85, .03)], (0, 0, .01), "linen skin", 8, lambda k, i: 1 if k == 0 else 0)
    return hat


@prop("Depot_Mannequin", (.9, 1.93, .6), 520)
def mannequin(r):
    """She waits with her suitcase and waves at a train that does not come."""
    dummy(r, "burg", "burg_d", None)
    c(r, .19, .025, (0, 1.8, .01), "burg_d", 10)
    c(r, .115, .12, (0, 1.86, .0), "burg", 9, r2=.09)
    c(r, .122, .035, (0, 1.825, .0), "brass_l", 9)
    s(r, (-.2, 1.4, 0), (-.3, 1.12, .02), .085, "burg")
    s(r, (-.3, 1.14, .02), (-.3, .84, .08), .075, "burg_d")
    bx(r, (.09, .17, .1), (-.3, .77, .085), "linen")
    s(r, (.2, 1.4, 0), (.36, 1.52, .06), .085, "burg")
    s(r, (.35, 1.5, .055), (.39, 1.78, .1), .075, "burg_d")
    bx(r, (.06, .19, .11), (.397, 1.84, .107), "linen", rot=(6, 0, -6))
    c(r, .155, .05, (0, 1.46, .0), "cream_l", 8, r2=.13)
    bx(r, (.14, .32, .46), (-.37, .53, .1), "leather")
    for z in (-.06, .26):
        bx(r, (.165, .345, .06), (-.37, .53, z), "brass_d")
    s(r, (-.35, .73, .0), (-.35, .73, .2), .04, "soot")
    for z in (.015, .185):
        s(r, (-.35, .67, z), (-.35, .722, z), .055, "soot")
    col(r, "Body", (.5, 1.8, .45), (0, .9, 0))
    recentre(r)


# ================================================================ small stories

@prop("Depot_St_NameBoard", (5.0, 2.78, .82), 700, extra=True)
def name_board(r):
    """Station name on two posts, readable from both sides."""
    for q in (-1, 1):
        bx(r, (.4, .2, .5), (q * 2.25, .1, 0), "conc_d")
        c(r, .1, 2.6, (q * 2.25, 1.4, 0), "bottle", 8, r2=.075)
        c(r, .13, .08, (q * 2.25, .52, 0), "brass_d", 8)
        c(r, .1, .13, (q * 2.25, 2.72, 0), "brass_l", 8, r2=.02)
    bx(r, (4.3, .82, .12), (0, 1.92, 0), "cream_l")
    for y in (1.49, 2.35):
        bx(r, (4.5, .08, .19), (0, y, 0), "brass")
    s(r, (-1.0, 2.38, 0), (1.0, 2.38, 0), .06, "soot")
    for k in (-1, 1):
        text(r, "TUNGELHEIM", (0, 1.95, k * .06), (0, 0, k), .27, "burg_d", .22, .014, 1.42)
        art(r, (0, 1.58, k * .06), (0, 0, k), [rect(0, 0, 3.7, .035)], "brass_d", .014)
        for x in (-1.1, 1.1):       # lamp hoods
            s(r, (x + k * .03, 2.36, 0), (x + k * .03, 2.6, k * .2), .045, "soot")
            c(r, .17, .12, (x, 2.58, k * .24), "bottle_l", 8, r2=.06)
            c(r, .1, .05, (x, 2.51, k * .24), AMBER, 7)
    tuft(r, (-2.05, 0, .25), .4, 6, 2)
    tuft(r, (2.4, 0, -.25), .3, 5, 3)
    col(r, "Board", (4.3, 2.6, .4), (0, 1.3, 0))


def teddy(r, at, yaw, k="leather", k2="wood_l"):
    """Sitting teddy bear, one eye is missing."""
    g = grp("Teddy", r, at, yaw)
    bev.blob("p", (.15, .17, .13), (0, .15, 0), ms(f"{k} {k} {k}"), g, seed=1, subdiv=1, jit=.03)
    bev.blob("p", (.13, .12, .12), (0, .39, .02), ms(f"{k} {k} {k}"), g, seed=2, subdiv=1, jit=.03)
    c(g, .055, .07, (0, .37, .135), k2, 6, "z")
    c(g, .02, .03, (0, .39, .17), "soot_d", 5, "z")
    c(g, .022, .04, (.05, .43, .12), "soot_d", 5, "z")
    for q in (-1, 1):
        c(g, .055, .04, (q * .09, .475, .01), k2, 6, "z")
        s(g, (q * .09, .06, .06), (q * .14, .06, .24), .085, k)
        c(g, .05, .03, (q * .145, .07, .245), k2, 6, "z")
        s(g, (q * .11, .25, .03), (q * .2, .14, .1), .075, k)
    bx(g, (.13, .05, .08), (0, .28, .1), "red")
    return g


@prop("Depot_St_LostChildren", (2.54, 2.58, 1.21), 1000, extra=True)
def lost_children(r):
    """Meeting point for lost children. Only a bear is waiting."""
    # sign
    c(r, .16, .1, (-.85, .05, -.35), "soot", 9)
    c(r, .05, 1.68, (-.85, .84, -.35), "bottle", 7)
    bx(r, (.86, .86, .08), (-.85, 2.1, -.35), "bottle_l")
    bx(r, (.94, .06, .13), (-.85, 2.55, -.35), "brass")
    bx(r, (.94, .06, .13), (-.85, 1.66, -.35), "brass")
    for k in (-1, 1):       # a big one and a small one hand in hand
        A = (-.85, 2.1, -.35 + k * .04)
        art(r, A, (0, 0, k), [disc(-.15, .27, .085, 8), [(-.24, -.02), (-.2, .17), (-.1, .17), (-.06, -.02), (-.08, -.36), (-.22, -.36)],
                              disc(.18, .05, .07, 8), [(.09, -.16), (.13, -.03), (.23, -.03), (.27, -.16), (.23, -.36), (.13, -.36)],
                              bar(-.09, .1, .02, -.1, .05), bar(.02, -.1, .13, -.07, .05)], "cream_l", .014)
    # little bench
    for x in (-.25, .95):
        bx(r, (.08, .368, .36), (x, .184, -.2), "bottle_d")
        bx(r, (.07, .5, .07), (x, .56, -.38), "bottle_d")
    for i in range(3):
        bx(r, (1.4, .05, .125), (.35, .375, -.34 + i * .14), "wood_l" if i != 1 else "wood")
    for y in (.56, .73):
        bx(r, (1.4, .11, .045), (.35, y, -.345), "wood_l")
    teddy(r, (.05, .4, -.2), 8)
    case(r, (.64, .37, -.2), (.42, .17, .28), "burg", 12, "cream", tag="cream_l brass_l")
    # toys on the ground, small shoes, balloon
    for i, (x, z, k) in enumerate(((.95, .35, "red"), (1.05, .12, "brass_l"), (.8, .16, "blue"))):
        bx(r, (.17, .17, .17), (x, .085, z), k, rot_y=20 + i * 31)
    bx(r, (.168, .168, .168), (.93, .244, .2), "bottle_l", rot_y=50)
    # wooden train
    g = grp("Toy", r, (-.35, 0, .42), 62)
    for i, k in enumerate(("bottle", "burg", "brass_d")):
        z = .3 - i * .28
        bx(g, (.15, .1, .23), (0, .12, z), k)
        for q in (-1, 1):
            for dz in (-.07, .07):
                c(g, .045, .03, (q * .08, .045, z + dz), "soot", 6, "x")
        if i < 2:
            s(g, (0, .1, z - .1), (0, .1, z - .18), .035, "soot")
    c(g, .05, .12, (0, .22, .35), "soot", 6)
    bx(g, (.175, .13, .09), (0, .22, .245), "bottle_l")
    s(r, (.95, .7, -.38), (1.02, 1.62, -.3), .014, "cream_l")
    rev(r, [(1.58, .02), (1.66, .1), (1.82, .2), (1.98, .17), (2.07, .05)], (1.02, 0, -.3), "red red_l", 8, lambda k, i: 1 if i in (1, 2) else 0)
    recentre(r)
    col(r, "Bench", (1.5, .8, .5), (.33, .4, -.1))
    col(r, "Sign", (.3, 2.3, .3), (-.85, 1.15, -.2))


@prop("Depot_St_TimetablePillar", (1.84, 3.5, 1.8), 800, extra=True)
def timetable_pillar(r):
    """Advertising pillar with timetables. Every train is crossed out but one."""
    n = 12
    rev(r, [(0, .8), (.2, .8), (.26, .72), (2.62, .72), (2.7, .86), (2.84, .9), (2.92, .84), (3.14, .5), (3.24, .2)], (0, 0, 0), "soot_l bottle brass_d burg burg_l", n,
        lambda k, i: 0 if k < 2 else (1 if k == 2 else (2 if k < 6 else 3 + i % 2)))
    c(r, .2, .1, (0, 3.26, 0), "brass", 8)
    c(r, .1, .22, (0, 3.39, 0), "brass_l", 8, r2=.02)
    R = .72 * math.cos(math.pi / n)
    g = random.Random(2)
    def face(i, y=1.45):
        a = 2 * math.pi * (i + .5) / n
        d = Vector((math.cos(a), 0, math.sin(a)))
        return d * R + Vector((0, y, 0)), tuple(d)
    kinds = "TPTxTHTPTxTP"
    for i in range(n):
        at, nn = face(i)
        k = kinds[i]
        if k == "T":        # timetable
            art(r, at, nn, [rect(0, .05, .33, 1.7)], "cream_l", .012)
            art(r, at, nn, [rect(0, .8, .27, .1)] + [rect(-.09, .62 - j * .13, .09, .045) for j in range(10)] + [rect(.06, .62 - j * .13, .15, .045) for j in range(10)],
                "burg soot_l", .024, tones=[0] + [1] * 20)
            art(r, at, nn, [bar(-.15, .62 - j * .13 - .03, .15, .62 - j * .13 + .03, .022) for j in range(10) if j != 6] + [rect(0, .62 - 6 * .13 + q * .06, .32, .016) for q in (-1, 1)],
                "red", .036)
        elif k == "P":      # travel poster: sun over a railway line
            art(r, at, nn, [rect(0, .1, .34, 1.3)], "bottle_l", .014)
            art(r, at, nn, [disc(0, .38, .11, 9), [(-.17, -.5), (.17, -.5), (.03, .15), (-.03, .15)], rect(0, .66, .24, .06)], "brass_l burg cream_l", .027, tones=[0, 1, 2])
        elif k == "H":
            art(r, at, nn, [rect(0, .2, .34, .9)], "burg", .014)
            art(r, at, nn, [rect(0, .45, .24, .05), rect(0, .34, .2, .04), [(-.1, -.1), (.1, -.1), (.1, .12), (0, .22), (-.1, .12)]], "cream_l", .027)
        else:               # torn off
            art(r, at, nn, [[(-.16, .3), (.15, .5), (.16, .75), (-.16, .75)], [(-.16, -.7), (.16, -.7), (.05, -.45), (-.16, -.5)]], "paper", .014)
    for x, z, a in ((.75, -.55, 30), (-.6, .72, -20)):
        bx(r, (.3, .02, .22), (x, .011, z), "cream_l", rot_y=a)
    recentre(r)
    col(r, "Pillar", (1.6, 3.4, 1.6), (0, 1.7, 0))


def cat(r, at, yaw, k="rust_l", k2="cream_l"):
    """Sitting cat, tail around the paws."""
    g = grp("Cat", r, at, yaw)
    rev(g, [(0, .15), (.08, .17), (.2, .135), (.32, .09), (.37, .06)], (0, 0, 0), f"{k} rust", 8, lambda q, i: 1 if q in (1, 3) and i % 2 else 0).scale = (.85, 1.15, 1)
    bev.blob("p", (.1, .09, .095), (0, .44, .06), ms(f"{k} {k} {k}"), g, seed=1, subdiv=1, jit=.03)
    c(g, .045, .05, (0, .415, .15), k2, 6, "z")
    for q in (-1, 1):
        mesh(g, [(q * .02, .49, .06), (q * .1, .47, .06), (q * .05, .49, .0), (q * .075, .6, .04)], [[0, 1, 3], [1, 2, 3], [2, 0, 3], [0, 2, 1]], k)
        s(g, (q * .05, .22, .1), (q * .05, .0, .17), .05, k)
        c(g, .016, .05, (q * .04, .46, .13), "glow_green", 5, "z")
    bx(g, (.12, .16, .03), (0, .24, .115), k2, rot=(-14, 0, 0))
    tube(g, [(.05, .04, -.15), (.2, .035, -.12), (.25, .035, .06), (.12, .04, .2)], .032, k, 5)
    return g


@prop("Depot_St_LuggageCat", (1.45, 1.53, 1.22), 900, extra=True)
def luggage_cat(r):
    """The station cat keeps watch on what is left."""
    trunk(r, (0, 0, 0), (1.3, .6, .75), "burg", -5)
    case(r, (-.1, .61, .0), (.95, .24, .58), "leather", 8, "leather_d")
    b(r, (.62, .1, .44), (-.1, .89, .0), "velvet_d velvet velvet", bevel=0, rot_y=-6)
    cat(r, (-.1, .93, 0), 12)
    case(r, (.35, .02, .52), (.6, .18, .42), "bottle_l", 0, "brass_d", rot=(75, 8, 0))
    c(r, .13, .05, (-.62, .03, .5), "tile", 9)          # somebody still feeds it
    c(r, .1, .03, (-.62, .055, .5), "cream_l", 9)
    bx(r, (.09, .03, .03), (-.4, .015, .62), "steel_l", rot_y=35)
    recentre(r)
    col(r, "Pile", (1.3, .9, .95), (.05, .45, -.02))


@prop("Depot_St_ShoeShine", (1.53, 2.36, 1.64), 900, extra=True)
def shoe_shine(r):
    """Shoe-shine stand. One polished shoe is still on the rest."""
    bx(r, (1.3, .2, 1.1), (0, .1, -.25), "wood_d")
    bx(r, (1.1, .2, .8), (0, .285, -.38), "wood")
    bx(r, (1.34, .035, 1.14), (0, .19, -.25), "brass_d")
    # chair
    for q in (-1, 1):
        bx(r, (.1, .98, .1), (q * .4, .86, -.06), "wood_d")
        bx(r, (.1, 1.94, .1), (q * .4, 1.31, -.708), "wood_d", rot=(-4, 0, 0))
        bx(r, (.14, .08, .76), (q * .4, 1.34, -.38), "brass_d")
        c(r, .075, .1, (q * .4, 2.31, -.776), "brass_l", 7, r2=.02)
        bx(r, (.05, .55, .6), (q * .4, 1.08, -.38), "burg_d")
    b(r, (.72, .16, .68), (0, .87, -.36), "velvet_d velvet velvet_d", bevel=0)
    b(r, (.72, .92, .12), (0, 1.46, -.69), "velvet_d velvet velvet", bevel=0, rot=(-4, 0, 0))
    for x in (-.2, .2):
        for y in (1.3, 1.62):
            c(r, .03, .05, (x, y, -.62 - (y - 1.3) * .07), "brass_l", 6, "z")
    bx(r, (.66, .4, .06), (0, .62, -.06), "burg")
    # foot rests
    for q in (-1, 1):
        s(r, (q * .2, .18, .2), (q * .2, .5, .2), .06, "brass_d")
        prism(r, [(.02, .48), (.38, .5), (.38, .54), (.02, .53)], .065, (q * .2, 0, 0), "brass_l")
    shoe = [(.03, .51), (.36, .52), (.4, .57), (.34, .61), (.22, .63), (.16, .72), (.04, .72)]
    prism(r, shoe, .05, (.2, 0, 0), "leather_d")
    # box of brushes, tins, a rag, the stool of the shoeblack
    b(r, (.44, .24, .3), (-.55, .12, .55), "wood_l", bevel=0)
    s(r, (-.735, .22, .55), (-.735, .42, .55), .04, "wood_d")
    s(r, (-.365, .22, .55), (-.365, .42, .55), .04, "wood_d")
    s(r, (-.78, .41, .55), (-.32, .41, .55), .055, "wood_d")
    for x, z, k in ((-.62, .5, "soot"), (-.48, .6, "burg")):
        bx(r, (.15, .08, .07), (x, .27, z), k, rot_y=x * 40)
    for x, z, k in ((-.15, .62, "burg_l"), (-.02, .74, "soot"), (.12, .6, "brass_l")):
        c(r, .065, .05, (x, .025, z), k, 8)
    c(r, .18, .07, (.55, .34, .62), "leather", 9)
    for i in range(3):
        a = 2 * math.pi * i / 3
        s(r, (.55 + math.cos(a) * .1, .33, .62 + math.sin(a) * .1), (.55 + math.cos(a) * .18, 0, .62 + math.sin(a) * .18), .045, "wood_d")
    # sign on the back
    bx(r, (.86, .28, .05), (0, 2.1, -.765), "cream")
    for k in (-1, 1):
        text(r, "SHINE", (0, 2.1, -.765 + k * .025), (0, 0, k), .1, "burg_d", .22, .013)
    recentre(r)
    col(r, "Stand", (1.3, 2.0, 1.1), (0, 1, -.2))


@prop("Depot_St_Piano", (1.85, 1.72, 1.66), 900, extra=True)
def piano(r):
    """The piano of the waiting hall, a hat with coins, one last song on the stand."""
    b(r, (1.7, 1.34, .5), (0, .7, -.42), "burg_d", bevel=.03)
    bx(r, (1.8, .07, .6), (0, 1.38, -.42), "burg")
    bx(r, (1.72, .16, .4), (0, .72, -.03), "burg_d")
    for q in (-1, 1):
        bx(r, (.09, .34, .46), (q * .84, .74, -.02), "burg")
        c(r, .06, .64, (q * .8, .34, .1), "burg", 8, r2=.045)
        c(r, .09, .14, (q * .8, .07, .1), "brass_d", 8)
        s(r, (q * .62, 1.1, -.2), (q * .62, 1.1, .02), .035, "brass")
        c(r, .05, .03, (q * .62, 1.12, .02), "brass_l", 7)
        c(r, .03, .16, (q * .62, 1.2, .02), "cream_l", 6)
        art(r, (q * .45, .4, -.17), (0, 0, 1), [rect(0, 0, .62, .34)], "burg", .016)
        art(r, (q * .45, .4, -.17), (0, 0, 1), [[(0, -.1), (.1, 0), (0, .1), (-.1, 0)]], "brass", .03)
    # keys, two are stuck
    art(r, (0, .8, .02), (0, 1, 0), [rect(-.735 + i * .07, 0, .062, .25) for i in range(22)], "cream_l", .014, (0, 0, -1))
    art(r, (0, .8, .02), (0, 1, 0), [rect(-.7 + i * .07, .05, .034, .15) for i in range(21) if i % 7 not in (2, 6)], "soot_d", .03, (0, 0, -1))
    # music
    bx(r, (.7, .04, .14), (0, .98, -.13), "brass_d")
    nn = Vector((0, .22, 1)).normalized()
    for q in (-1, 1):
        bx(r, (.25, .33, .018), (q * .135, 1.15, -.125), "cream_l", rot=(-12, 0, 0))
        art(r, (q * .135, 1.15, -.116), nn, [rect(0, -.1 + k * .07, .19, .012) for k in range(4)] + [disc(-.06 + k * .06, -.08 + (k * 5 % 3) * .06, .016, 5) for k in range(3)], "soot", .014)
    for q in (-1, 0, 1):
        s(r, (q * .1, .07, -.2), (q * .1, .07, -.06), .04, "brass_l")
    # on top: photo, wine glass ring, wilted flowers
    c(r, .075, .22, (-.55, 1.51, -.42), "tile", 7, r2=.05)
    for i in range(4):
        a = i * 1.7
        s(r, (-.55, 1.58, -.42), (-.55 + math.cos(a) * .15, 1.7 - .05 * (i % 2), -.42 + math.sin(a) * .15), .018, "green_d")
        c(r, .04, .05, (-.55 + math.cos(a) * .15, 1.7 - .05 * (i % 2), -.42 + math.sin(a) * .15), "velvet" if i % 2 else "straw_d", 5)
    # stool, pushed back; the hat
    c(r, .24, .1, (.12, .56, .55), "velvet", 10)
    c(r, .05, .4, (.12, .34, .55), "brass_d", 6)
    for i in range(3):
        a = 2 * math.pi * i / 3 + .3
        s(r, (.12, .2, .55), (.12 + math.cos(a) * .24, .0, .55 + math.sin(a) * .24), .05, "burg")
    rev(r, [(0, .11), (.1, .14), (.11, .23), (.125, .23), (.12, .12), (.04, .1)], (-.72, 0, .72), "soot_l soot soot_d", 10, lambda k, i: 2 if k > 3 else (1 if k in (0, 1) else 0))
    for x, z in ((-.7, .7), (-.76, .76), (-.68, .77)):
        c(r, .03, .015, (x, .053, z), "brass_l", 6)
    c(r, .03, .012, (-.42, .008, .8), "brass_l", 6)
    recentre(r)
    col(r, "Piano", (1.8, 1.4, .8), (0, .7, -.2))
    col(r, "Stool", (.45, .6, .45), (.12, .3, .6))


@prop("Depot_St_Queue", (3.5, 2.07, 1.46), 1250, extra=True)
def queue(r):
    """The queue for the 4:15: velvet ropes, luggage kept the places, the people are gone."""
    P = [(-1.5, -.62), (-.3, -.62), (.9, -.62), (1.5, .5)]
    for x, z in P:
        c(r, .17, .05, (x, .025, z), "brass_d", 10)
        c(r, .035, .9, (x, .48, z), "brass", 6)
        rev(r, [(.92, .05), (.97, .07), (1.03, .05), (1.06, .01)], (x, 0, z), "brass_l", 7)
    for k, ((x0, z0), (x1, z1)) in enumerate(zip(P, P[1:])):
        if k == 1:          # torn down
            tube(r, [(x1, .86, z1), (x1 - .12, .4, z1 + .05), (x1 - .3, .045, z1 + .12), (x1 - .8, .04, z1 + .2)], .035, "velvet", 5)
            continue
        q = [(x0 + (x1 - x0) * t, .88 - 1.1 * t * (1 - t), z0 + (z1 - z0) * t) for t in (0, .25, .5, .75, 1)]
        tube(r, q, .035, "velvet", 5)
    # sign
    c(r, .2, .06, (-1.5, .03, .45), "soot", 10)
    c(r, .04, 1.4, (-1.5, .7, .45), "brass_d", 6)
    bx(r, (.95, .72, .07), (-1.33, 1.66, .45), "bottle")
    for y in (1.28, 2.04):
        bx(r, (1.02, .06, .12), (-1.33, y, .45), "brass")
    for k in (-1, 1):
        text(r, "4:15", (-1.33, 1.76, .45 + k * .035), (0, 0, k), .16, "cream_l", .22, .014, 1.35)
        art(r, (-1.33, 1.44, .45 + k * .035), (0, 0, k), [[(-.3, -.03), (.12, -.03), (.12, -.1), (.32, 0), (.12, .1), (.12, .03), (-.3, .03)]], "brass_l", .014)
    # places in the queue
    case(r, (-.95, 0, -.05), (.62, .24, .42), "leather", 80, "leather_d")
    for q in (0, 1):        # a pair of shoes in front of nobody
        prism(r, [(-.12, 0), (.14, 0), (.16, .05), (.05, .08), (-.02, .13), (-.12, .13)], .045, (-.45 + q * .13, 0, .0), "soot", rot_y=-88 + q * 10)
    trunk(r, (.1, 0, -.05), (.7, .42, .45), "bottle", 84)
    hatbox(r, (.12, .43, -.03), .19, .22, "cream", "burg_l")
    case(r, (.62, 0, .02), (.5, .2, .36), "burg", 96, "brass_d", tag="cream_l brass_l")
    teddy(r, (.62, .17, .0), 100)
    s(r, (1.05, .02, .3), (1.0, .03, -.38), .05, "soot")    # umbrella on the floor
    bx(r, (.05, .05, .16), (1.05, .05, .36), "wood_l", rot_y=60)
    recentre(r)
    col(r, "Line", (2.7, .5, .6), (-.1, .25, .05))


@prop("Depot_St_CafeTable", (1.79, 1.25, 1.63), 900, extra=True)
def cafe_table(r):
    """Table for two. One chair stands, the other fell over when the whistle blew."""
    c(r, .52, .05, (0, .74, 0), "cream_l", 14)
    c(r, .54, .03, (0, .725, 0), "brass_d", 14)
    c(r, .045, .7, (0, .38, 0), "bottle", 7)
    c(r, .26, .05, (0, .025, 0), "bottle_d", 10)
    def chair(g):
        c(g, .22, .05, (0, .45, 0), "wood_l", 10)
        for x, z in ((-.15, -.15), (.15, -.15), (.15, .15), (-.15, .15)):
            s(g, (x * .9, .45, z * .9), (x * 1.25, 0, z * 1.25), .04, "bottle_d")
        tube(g, [(-.19, .44, -.12), (-.19, .85, -.2), (0, .97, -.23), (.19, .85, -.2), (.19, .44, -.12)], .024, "bottle_d", 5)
        s(g, (-.18, .7, -.17), (.18, .7, -.17), .05, "bottle_l")
    chair(grp("Chair", r, (-.72, 0, -.1), 82))
    g = grp("Fallen", r, (.62, .245, .42), rot=(-90, 0, 0))
    g.rotation_euler = bev.conv((-92, 125, 0))
    chair(g)
    # two cups, one knocked over, a letter, a rose in a glass, a lipstick-red scarf on the chair
    for x, z in ((-.24, -.08), (.2, .1)):
        c(r, .1, .02, (x, .77, z), "tile", 9)
    c(r, .05, .09, (-.24, .815, -.08), "cream_l", 7, r2=.068)
    c(r, .056, .024, (-.24, .857, -.08), "leather_d", 7)
    c(r, .05, .09, (.28, .812, .17), "cream_l", 7, rot=(0, 35, 88))
    bev.patch("p", .11, (.3, .76, .22), m("leather_d"), r, 7, 2, .03)
    bx(r, (.22, .03, .15), (.0, .766, -.24), "paper", rot_y=25)
    text(r, "4:15", (.0, .781, -.24), (0, 1, 0), .03, "burg", .26, .013, 1.4, (0, 0, -1))
    c(r, .045, .16, (-.02, .84, .2), "glass_l", 7, r2=.035)
    s(r, (-.02, .85, .2), (.05, 1.18, .23), .018, "green_d")
    bev.blob("p", (.055, .06, .055), (.055, 1.2, .23), ms("red_d red red"), r, seed=2, subdiv=1, jit=.12)
    tube(r, [(-.86, .97, -.2), (-.98, .8, -.14), (-1.0, .5, -.1), (-.97, .3, -.06)], .045, "red", 5)
    recentre(r)
    col(r, "Table", (1.0, .8, 1.0), (0, .4, 0))
    col(r, "Chair", (.5, .9, .5), (-.65, .45, -.1))
