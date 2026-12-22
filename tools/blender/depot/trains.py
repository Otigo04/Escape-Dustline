from depot.kit import *  # noqa: F401,F403
"""Tungelheim Depot: everything that rolls (design section 5, package P1).

Length along z, front +z, wagon floor 1.0 m. Walkable cars are cut at CUT: everything above is Deco_Roof, so the camera looks
over a low wall into the car. Wheels that show are Anim_Wheels_* with the axle in the pivot (spin around x), one pivot per axle.
Wagons and coaches keep their wheels in the body: they are plain discs behind frames, and each part would cost a draw call.
"""
import math
import random

from mathutils import Vector

C.update(night="#22344C", night_d="#17253A", night_l="#3B5270",
         moss_d="#4C5A38", plank="#6E5339", plank_d="#614831", plank_l="#7B5F43")   # the Nordstern alone wears midnight blue

F = 1.0         # wagon floor
CUT = 2.12      # where the wall of a walkable car becomes Deco_Roof
CEIL = 3.1      # height of the wall, above is the roof


# ================================================================ shared parts

def sec(hw, y0, ys, yt, n=6, p=2.2, foot=None, bands=()):
    """Front outline of a body: foot, straight side up to ys, vault up to yt. From +x over the top to -x."""
    side = [(hw if foot is None else foot, y0)] + [(hw, y) for y in bands]
    arc = []
    for i in range(n + 1):
        a = math.pi * i / n
        u, v = math.cos(a), math.sin(a)
        arc.append((math.copysign(abs(u) ** (2 / p), u) * hw, ys + (yt - ys) * abs(v) ** (2 / p)))
    return side + arc + [(-x, y) for x, y in side[::-1]]


def hull(r, secs, key, tone=None):
    """Skin over cross sections [(z, outline)], closed at both ends. tone(gap between sections, side of the outline) -> colour,
    gap -1 and len(secs) - 1 are the end faces."""
    n = len(secs[0][1])
    v = [(x, y, z) for z, o in secs for x, y in o]
    f, t = [], []
    for k in range(len(secs) - 1):
        for i in range(n):
            j = (i + 1) % n
            f.append([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i])
            t.append(tone(k, i) if tone else 0)
    f += [list(range(n)), list(range((len(secs) - 1) * n, len(secs) * n))]
    t += [tone(-1, 0) if tone else 0, tone(len(secs) - 1, 0) if tone else 0]
    return mesh(r, v, f, key, t)


def on(secs, z, u):
    """Point on a hull at length z, u = place along the outline (index, fractions between two points)."""
    q = sorted(secs, key=lambda e: e[0])
    z = max(q[0][0], min(q[-1][0], z))
    for (za, a), (zb, d) in zip(q, q[1:]):
        if za <= z <= zb:
            t = (z - za) / (zb - za)
            i = min(int(u), len(a) - 2)
            w = u - i
            p = [(o[i][0] + (o[i + 1][0] - o[i][0]) * w, o[i][1] + (o[i + 1][1] - o[i][1]) * w) for o in (a, d)]
            return (p[0][0] + (p[1][0] - p[0][0]) * t, p[0][1] + (p[1][1] - p[0][1]) * t, z)


def trim(r, secs, zs, u, rad, key, mirror=True):
    """Moulding that follows a hull. u: number or function of z."""
    pts = [on(secs, z, u(z) if callable(u) else u) for z in zs]
    tube(r, pts, rad, key, 4)
    if mirror:
        tube(r, [(-x, y, z) for x, y, z in pts], rad, key, 4)


def put(axis, sg, at, a, q, o=0.0):
    """Place on a wall: a along it, q up, o outward."""
    return (at[0] + sg * o, at[1] + q, at[2] + a) if axis == "x" else (at[0] + a, at[1] + q, at[2] + sg * o)


def pane(r, at, w, h, key, axis="x", sg=1, frame="brass", fw=.07, arch=0.0, t=.028):
    """Window on a wall face, at = its middle. arch: how far the upper corners are cut."""
    nrm = (sg, 0, 0) if axis == "x" else (0, 0, sg)

    def shape(e, k):
        a, q = w / 2 + e, h / 2 + e
        if k:
            return [(-a, -q), (a, -q), (a, q - k), (a - k * .8, q), (-a + k * .8, q), (-a, q - k)]
        return [(-a, -q), (a, -q), (a, q), (-a, q)]
    if frame:
        sheet_poly(r, [put(axis, sg, at, a, q) for a, q in shape(fw, arch)], t, frame, nrm)
    decal(r, [put(axis, sg, at, a, q) for a, q in shape(0, arch)], t + .012 if frame else .014, key, nrm)


def plate(r, at, w, h, key, axis="x", sg=1, t=.03):
    nrm = (sg, 0, 0) if axis == "x" else (0, 0, sg)
    sheet_poly(r, [put(axis, sg, at, a, q) for a, q in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2))], t, key, nrm)


def star(r, at, R, key="brass_d brass_l", axis="y", sg=1, h=.05, short=.6, inner=.26, turn=0.0):
    """The north star: eight rays, folded, light and dark side."""
    def p(a, rad, o):
        u, v = math.sin(a) * rad, math.cos(a) * rad
        return {"y": (at[0] + u, at[1] + sg * o, at[2] + v), "z": (at[0] + u, at[1] + v, at[2] + sg * o),
                "x": (at[0] + sg * o, at[1] + v, at[2] + u)}[axis]
    v = [p(0, 0, h)] + [p(math.pi * i / 8 + turn, inner * R if i % 2 else (R if i % 4 == 0 else R * short), -.012) for i in range(16)]
    f = [[0, i + 1, (i + 1) % 16 + 1] for i in range(16)] + [list(range(1, 17))]
    return mesh(r, v, f, key, [i % 2 for i in range(16)] + [0])


def rivets(r, runs, key="armor_l", size=.045):
    """Rows of rivets as one part. runs: [(p0, p1, count, normal)]"""
    v, f = [], []
    for p0, p1, n, nrm in runs:
        p0, p1, nn = Vector(p0), Vector(p1), Vector(nrm).normalized()
        d = (p1 - p0).normalized()
        e = nn.cross(d)
        for i in range(n):
            q = p0.lerp(p1, (i + .5) / n) - nn * .012
            k = len(v)
            v += [tuple(q + d * size), tuple(q - d * size * .5 + e * size * .87), tuple(q - d * size * .5 - e * size * .87), tuple(q + nn * (size + .012))]
            f += [[k, k + 1, k + 2], [k, k + 1, k + 3], [k + 1, k + 2, k + 3], [k + 2, k, k + 3]]
    return mesh(r, v, f, key)


def planks(r, x0, x1, z0, z1, n, keys, seed=1, y=F, th=.1, along="x"):
    """Floor of boards with its top at y, in the group Floor. along: the way the boards run."""
    g = random.Random(seed)
    q = next((o for o in r.children if o.name.startswith("GRP_Floor")), None) or group(r, "Floor")
    v = []
    for h in (y, y - th):
        for i in range(n + 1):
            t = i / n
            if along == "x":
                v += [(x0, h, z0 + (z1 - z0) * t), (x1, h, z0 + (z1 - z0) * t)]
            else:
                v += [(x0 + (x1 - x0) * t, h, z0), (x0 + (x1 - x0) * t, h, z1)]
    k = 2 * (n + 1)
    f = [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(n)]
    cnt, last, t = len(keys.split()), -1, []
    for i in range(n):
        c0 = g.choice([w for w in range(cnt) if w != last])
        t.append(c0)
        last = c0
    f += [[k + 0, k + 1, k + 2 * n + 1, k + 2 * n], [0, 1, k + 1, k], [2 * n, 2 * n + 1, k + 2 * n + 1, k + 2 * n]]
    for e in (0, 1):
        f.append([2 * i + e for i in range(n + 1)] + [k + 2 * n + e, k + e])
    # the boards share their edges with one long side face, the underside has only its corners
    used = sorted({i for q_ in f for i in q_})
    ix = {o: i for i, o in enumerate(used)}
    return mesh(q, [v[i] for i in used], [[ix[i] for i in q_] for q_ in f], keys, t + [0] * 5)


def flat_poly(r, pts, key, y=F, lift=.012):
    """Carpet, tile or stain on a floor."""
    return decal(r, [(x, y, z) for x, z in pts], lift, key, (0, 1, 0))


def rect(r, x0, x1, z0, z1, key, y=F, lift=.012):
    return flat_poly(r, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], key, y, lift)


def bogie(r, z, base=1.8, rad=.42, key="soot", wheel="soot_l", frame=True, x=.76, out=1.02):
    """Two axles and the frame outside the wheels."""
    for q in (-1, 1):
        for e in (-1, 1):
            c(r, rad, .13, (e * x, rad, z + q * base / 2), wheel, 9, "x")
        s(r, (-out + .02, rad, z + q * base / 2), (out - .02, rad, z + q * base / 2), .1, "steel_d")
    bx(r, (out * 2 - .02, .2, .4), (0, .72, z), key)
    if frame:
        for e in (-1, 1):
            h = base / 2 + .32
            prism(r, [(z - h, .32), (z - h, .56), (z - .4, .84), (z + .4, .84), (z + h, .56), (z + h, .32)], .05, (e * out, 0, 0), key)


def axle_pair(r, z, rad=.44, key="soot", wheel="soot_l"):
    for e in (-1, 1):
        c(r, rad, .13, (e * .76, rad, z), wheel, 10, "x")
        b(r, (.1, .42, .5), (e * 1.0, .66, z), key, bevel=0, taper=1.0)
    s(r, (-1.04, rad, z), (1.04, rad, z), .1, "steel_d")


def buffers(r, z, end, sg, y=.78, beam="burg", key="soot", x=.82, w=2.5):
    """Beam, buffers and hook. z: where the beam sits, end: where the buffers end."""
    if beam:
        bx(r, (w, .32, .14), (0, y, z), beam)
    for e in (-1, 1):
        s(r, (e * x, y, z), (e * x, y, end - sg * .02), .14, "steel_d")
        c(r, .2, .07, (e * x, y, end - sg * .035), key, 8, "z")
    bx(r, (.12, .2, abs(end - z) * .8), (0, y - .03, z + sg * abs(end - z) * .4), "iron")


def cuts(hl, holes):
    """[(from, to)] of a wall from -hl to hl with holes [(middle, width)]."""
    out, z = [], -hl
    for c0, w in sorted(holes):
        out.append((z, c0 - w / 2))
        z = c0 + w / 2
    return out + [(z, hl)]


def shell(r, hw, hl, top, doors=(), end=0.0, out="bottle", out2="cream", inner="wood", rail="brass", skirt="soot", t=.12, thick=0.0,
          col_h=2.1, line=1.6, ends_col=True):
    """Chassis and walls of a walkable car. doors: [(side, z, width)] on the long sides, end: width of the end doors (0 = none).
    The walls below CUT belong to the body, above to Deco_Roof. Returns (roof group, {side: [(z0, z1)]}).
    thick: how far the collision of the long walls reaches into the car (seats that stand there)."""
    rg = group(r, "Deco_Roof")
    prismz(r, [(hw - .05, .93), (hw - .05, .7), (hw - .4, .5), (-hw + .4, .5), (-hw + .05, .7), (-hw + .05, .93)], -hl + .06, hl - .06, skirt)
    keys = f"{out} {inner} {rail}"
    keys2 = f"{out2} {inner} {rail}"
    walls = {}
    for sg in (-1, 1):
        walls[sg] = cuts(hl, [(z, w) for q, z, w in doors if q == sg])
        def tn(f, sg=sg):
            return 2 if abs(f.normal.x) < .5 else (0 if f.normal.x * sg > 0 else 1)
        for z0, z1 in walls[sg]:
            n, mid = z1 - z0, (z0 + z1) / 2
            bx(r, (t, CUT - .86, n), (sg * (hw - t / 2), (CUT + .86) / 2, mid), keys, tone=tn)
            bx(rg, (t - .026, CEIL - CUT + .1, n - .024), (sg * (hw - t / 2), (CEIL + CUT) / 2, mid), keys2, tone=tn)
            if line:
                sheet_poly(r, [(sg * hw, line, z0 + .03), (sg * hw, line, z1 - .03), (sg * hw, line + .06, z1 - .03), (sg * hw, line + .06, z0 + .03)], .025, rail, (sg, 0, 0))
            col(r, "Wall", (t + thick, col_h, n), (sg * (hw - (t + thick) / 2), F + col_h / 2, mid))
        zf = sg * (hl - .02 - t / 2)
        def tz(f, sg=sg):
            return 2 if abs(f.normal.z) < .5 else (0 if f.normal.z * sg > 0 else 1)
        for a0, a1 in (cuts(hw - t + .04, [(0, end)]) if end else [(-hw + t - .04, hw - t + .04)]):
            n, mid = a1 - a0, (a0 + a1) / 2
            bx(r, (n, CUT - .9, t), (mid, (CUT + .86) / 2, zf), keys, tone=tz)
            bx(rg, (n - .024, CEIL - CUT + .08, t - .026), (mid, (CEIL + CUT) / 2, zf), keys2, tone=tz)
            if ends_col:
                col(r, "End", (n, col_h, t), (mid, F + col_h / 2, zf))
    col(r, "Deck", (2 * hw, F, 2 * hl), (0, F / 2, 0))
    return rg, walls


def vault(rg, hw, hl, top, key, tone, n=8, ys=CEIL - .02, p=2.3, lip=.05, over=.02, round_=.5):
    """Roof of a car, the ends drawn in. Returns its sections."""
    ey = ys + (top - ys) * .55
    secs = [(-hl - over, sec(hw * .86, ys - .06, ys + .02, ey, n, p)), (-hl + round_, sec(hw + lip, ys - .06, ys + .06, top, n, p)),
            (hl - round_, sec(hw + lip, ys - .06, ys + .06, top, n, p)), (hl + over, sec(hw * .86, ys - .06, ys + .02, ey, n, p))]
    hull(rg, secs, key, tone)
    return secs


def seat(r, x, z, face=1, key="velvet", key_d="velvet_d", w=.56, y=F, top="cream"):
    """Upholstered seat, face: +1 looks to +z."""
    bx(r, (w, .44, .5), (x, y + .21, z), key_d + " " + key_d + " " + key)
    bx(r, (w - .03, .74, .14), (x, y + .72, z - face * .27), key + " " + key_d + " " + key, rot=(-face * 7, 0, 0))
    if top:
        bx(r, (w - .16, .16, .165), (x, y + .97, z - face * .30), top, rot=(-face * 7, 0, 0))


def lamp(r, x, y, z, key="glow_amber", foot="brass", h=.3, rad=.12):
    """Table lamp with a glowing shade."""
    s(r, (x, y - .01, z), (x, y + h * .7, z), .045, foot)
    c(r, rad, h * .5, (x, y + h * .75, z), key, 6, r2=rad * .6)


def doll(r, x, z, turn=0, sit=True, key="skin", dress=None, head=0, y=F, seed=0, arms=True):
    """Shop window dummy without a face. turn: degrees it looks away from +z, head: degrees the head is turned further."""
    g = grp("Doll", r, (x, y, z), rot_y=turn)
    d = dress or key
    hip = .44 if sit else .86
    bx(g, (.36, .6, .22), (0, hip + .27, 0), d, taper=1.12, tone=None)
    s(g, (0, hip + .5, 0), (0, hip + .7, .01), .1, key)
    h = grp("Head", g, (0, hip + .79, .01), rot=(6, head, 0))
    bev.blob("p", (.115, .165, .135), (0, 0, 0), ms(key), h, seed=seed, jit=0, subdiv=1)
    for e in (-1, 1):
        if sit:
            s(g, (e * .1, hip + .08, -.02), (e * .1, hip + .08, .44), .15, d)
            s(g, (e * .1, hip + .1, .4), (e * .1, .02, .43), .12, key)
        else:
            s(g, (e * .1, hip + .08, 0), (e * .1, .0, .02 * e), .15, d)
        if arms and sit:
            s(g, (e * .23, hip + .52, 0), (e * .25, hip + .24, .06), .09, d)
            s(g, (e * .25, hip + .26, .04), (e * .13, hip + .16, .32), .08, key)
        elif arms:
            s(g, (e * .23, hip + .52, 0), (e * .27, hip + .02, .05), .09, key)
    return g


def spoked(p, rad, w, tire="steel_l", web="burg_d", rim="burg", hub="brass", n=16, spokes=6, sg=1, crank=0.0):
    """Driving wheel on a pivot, the spokes as plates on its outer face."""
    c(p, rad, w, (0, 0, 0), f"{tire} {web} {tire}", n, "x", tone=lambda f: 1 if abs(f.normal.y) > .9 else 0)
    x = sg * w / 2
    hoop(p, rad * .82, rad * .07, (x, 0, 0), rim, n, 3, "x")
    for i in range(spokes):
        a = 2 * math.pi * i / spokes
        d, e = Vector((0, math.cos(a), math.sin(a))), Vector((0, -math.sin(a), math.cos(a)))
        q0, q1 = d * rad * .2, d * rad * .8
        decal(p, [tuple(Vector((x, 0, 0)) + q) for q in (q0 - e * rad * .08, q1 - e * rad * .055, q1 + e * rad * .055, q0 + e * rad * .08)], .027, rim, (sg, 0, 0))
    c(p, rad * .22, .1, (x + sg * .02, 0, 0), hub, 8, "x")


def drivers(r, zs, rad, x, w=.13, n=14, spokes=6, rod=True, crank=.3, rod_x=None, **k):
    """Driving axles as Anim_Wheels_<n> and the rods as Anim_Rods: a rod does not turn, it goes round in a circle of radius
    crank with the wheels (offset 0, cos, sin). Its pivot stands at the lowest point of that circle."""
    for i, z in enumerate(zs):
        p = grp(f"Anim_Wheels_{i}", r, (0, rad, z))
        axle(s(p, (-x, 0, 0), (x, 0, 0), .16, "steel_d"))
        for sg in (-1, 1):
            q = grp("Side", p, (sg * x, 0, 0))
            spoked(q, rad, w, sg=sg, n=n, spokes=spokes, **k)
    if rod:
        p = grp("Anim_Rods", r, (0, rad - crank, zs[len(zs) // 2]))
        rx = rod_x or x + w / 2 + .1
        for sg in (-1, 1):
            axle(bx(p, (.05, .13, zs[0] - zs[-1] + .2), (sg * rx, 0, (zs[0] + zs[-1]) / 2 - zs[len(zs) // 2]), "steel_l"))
            for z in zs:
                o = c(p, .12, .09, (sg * rx, 0, z - zs[len(zs) // 2]), "brass", 6, "x")
                o["axle"] = True
                o["held"] = True


def headlight(r, at, rad, key="glow_white", ring="brass", n=10, deep=.3, name="Light_Head", ax="z"):
    """Lamp that shines to +z and the point for the light in front of it."""
    c(r, rad, deep, (at[0], at[1], at[2] - deep / 2), ring, n, ax, bevel=.0)
    c(r, rad * .78, .08, (at[0], at[1], at[2] - .02), key, n, ax)
    if name:
        point(r, name, (at[0], at[1], at[2] + .1))


# ================================================================ the Express: burgundy and brass, it never stops

EXPRESS_ROOF = dict(yt=3.62)


@prop("Depot_Express", (3, 4, 16), 3500, spins=(("Anim_Wheels", "x"),))
def express(r):
    """A bullet with the crest of a helmet: the brass fin rises out of the headlight and runs back over the whole engine."""
    ST = 1.9        # underside of the casing over the driving wheels
    raw = [(7.93, .30, 1.62, 1.98, 2.36), (7.72, .62, 1.12, 1.98, 2.68), (7.2, .98, .74, 2.0, 3.0), (6.4, 1.25, .54, 2.05, 3.26),
           (5.4, 1.41, .46, 2.1, 3.42), (4.96, 1.44, .44, 2.1, 3.46), (4.9, 1.44, ST, 2.1, 3.46), (-1.0, 1.44, ST, 2.1, 3.46)]
    body = [(z, sec(hw, y0, ys, yt, 8, 2.15, hw - .04)) for z, hw, y0, ys, yt in raw]
    hull(r, body, "burg_d burg burg_l soot", lambda k, i: 1 if i in (0, 1, 8, 9) else (0 if i == 10 else (2 if i in (4, 5) else 1)))
    # crest
    top = [(min(z, 7.9) if z > 0 else -1.06, yt) for z, _, _, _, yt in raw if z != 4.9]
    lift = [.1, .3, .46, .5, .44, .4, .14]
    prism(r, [(z, y + h) for (z, y), h in zip(top, lift)] + [(z, y - .08) for z, y in top[::-1]], .07, (0, 0, 0), "brass_d brass brass_l", tone=lambda f: 2 if abs(f.normal.x) < .5 else 1)
    headlight(r, (0, 2.0, 8.0), .36, n=12, deep=.36)
    hoop(r, .44, .05, (0, 2.0, 7.74), "brass_d", 12, 4, "z")
    # brass whiskers sweep back from the lamp
    zs = [7.86, 7.6, 7.2, 6.4, 5.4, 4.96]
    trim(r, body, zs + [-.97], 1.0, .06, "brass")
    trim(r, body, zs, lambda z: .30 + (z - 4.96) * .08, .05, "brass")
    trim(r, body, zs, lambda z: .62 + (z - 4.96) * .045, .05, "brass")
    trim(r, body, zs + [3.0], lambda z: 2.0, .045, "brass")
    trim(r, body, zs[:-1], lambda z: 3.0, .04, "brass")
    # grille under the lamp
    for i in range(-3, 4):
        s(r, (i * .13, 1.62 - abs(i) * .03, 7.93 - abs(i) * .035), (i * .2, .74, 7.36 - abs(i) * .05), .06, "brass")
    # pilot
    extr(r, [(-1.12, 5.6), (1.12, 5.6), (1.0, 6.5), (.35, 7.55), (-.35, 7.55), (-1.0, 6.5)], .14, .8, "soot")
    for e in (-1, 1):
        for i in range(5):
            t = (i + .5) / 5
            x, z = 1.0 - .65 * t, 6.5 + 1.05 * t
            s(r, (e * (x + .02), .16, z + .03), (e * (x - .03), .78, z - .06), .06, "brass")
    # skirts, open over the wheels
    low = [(4.93, .46), (4.72, .5), (4.45, .86), (4.05, 1.14), (3.6, 1.2), (-.45, 1.2), (-.95, 1.1), (-1.4, .72), (-1.75, .52), (-7.45, .52), (-7.62, .7)]
    for e in (-1, 1):
        prism(r, low + [(-7.62, 2.175), (4.93, 2.175)], .028, (e * 1.458, 0, 0), "burg")
        s(r, (e * 1.485, 1.78, 4.95), (e * 1.485, 1.78, 1.4), .07, "brass", .05)
        s(r, (e * 1.485, 1.5, 4.95), (e * 1.485, 1.5, 3.0), .07, "brass", .05)
        s(r, (e * 1.485, 2.1, -1.0), (e * 1.485, 2.1, -7.6), .08, "brass", .04)
        s(r, (e * 1.48, .74, -1.9), (e * 1.48, .74, -7.5), .06, "brass", .04)
        tube(r, [(e * 1.48, y, z) for z, y in low[1:9]], .035, "brass", 4)
    bx(r, (1.7, .5, 5.6), (0, 1.72, 2.0), "soot")
    bx(r, (2.7, .1, 13.2), (0, 1.93, -.9), "soot")
    drivers(r, (3.45, 1.55, -.35), .9, 1.16, .14, n=16, spokes=6, crank=.3, rod_x=1.36)
    bogie(r, 6.05, 1.2, .38, frame=False)
    bogie(r, -5.5, 2.4, .46, frame=False)
    bx(r, (2.4, 1.1, 5.4), (0, 1.25, -4.9), "soot")
    bx(r, (.5, .5, 1.2), (0, .9, 5.9), "soot")
    # chimney in a brass collar, two domes under the crest line
    for e in (-1, 1):
        c(r, .34, .42, (e * .42, 3.42, 4.6), "brass_d brass", 8, r2=.27, tone=lambda f: 1)
        c(r, .19, .06, (e * .42, 3.62, 4.6), "soot_d", 8)
        bx(r, (.26, .09, 1.1), (e * .5, 3.34, 1.4), "soot", rot=(0, 0, -e * 12))
        for k in range(2):      # louvres
            bx(r, (.1, .05, .7), (e * 1.33, 2.72 - k * .15, 3.6 - k * .35), "soot", rot=(0, 0, e * 18))
    # ---- cab
    cab = [(-.62, sec(1.36, ST + .06, 2.3, 3.2, 8, 2.6)), (-1.12, sec(1.46, ST + .06, 2.45, 3.92, 8, 2.6)), (-3.05, sec(1.46, ST + .06, 2.45, 3.92, 8, 2.6)), (-3.4, sec(1.4, ST + .06, 2.45, 3.62, 8, 2.6))]
    hull(r, cab, "burg burg_l soot", lambda k, i: 2 if k == 0 and 2 < i < 7 else (1 if i in (4, 5) else 0))
    trim(r, cab, [-1.12, -3.05], 3.0, .045, "brass")
    for e in (-1, 1):
        pane(r, (e * 1.46, 2.57, -1.72), .72, .56, "glow_amber", "x", e, arch=.0, fw=.08)
        pane(r, (e * 1.46, 2.57, -2.66), .5, .56, "glow_amber", "x", e, fw=.08)
        # windscreen, follows the slope of the cab front
        a, d = Vector((e * .16, 3.42, -.71)), Vector((e * .16, 3.78, -.98))
        n = (0, .5, .72)
        decal(r, [(e * .14, 3.4, -.72), (e * .92, 3.26, -.72), (e * .84, 3.66, -1.0), (e * .14, 3.78, -1.0)], .05, "glow_amber", n)
    # ---- tender
    hull(r, [(-3.36, sec(1.3, .9, 2.4, 3.3, 8, 3)), (-3.75, sec(1.3, .9, 2.4, 3.3, 8, 3))], "soot")
    ten = [(-3.7, sec(1.4, ST - .5, 2.4, 3.36, 8, 3.2)), (-7.2, sec(1.4, ST - .5, 2.4, 3.36, 8, 3.2)), (-7.64, sec(1.28, ST - .5, 2.4, 3.1, 8, 3.2))]
    hull(r, ten, "burg burg_l", lambda k, i: 1 if 3 < i < 6 else 0)
    trim(r, ten, [-3.72, -7.2, -7.6], 3.0, .045, "brass")
    for e in (-1, 1):
        s(r, (e * .92, 3.4, -4.1), (e * .92, 3.4, -6.7), .1, "brass", .2)
        s(r, (-.96, 3.4, -5.4 + e * 1.3), (.96, 3.4, -5.4 + e * 1.3), .1, "brass", .16)
    heap(r, 1.0, .42, "coal coal_l soot", 3, 9, 3, (0, 3.32, -5.4), .84, 1.2)
    buffers(r, -7.62, -8.0, -1, beam="soot")
    col(r, "Body", (3, 3.6, 13.4), (0, 1.8, -1.2))
    col(r, "Nose", (2.4, 2.8, 2.6), (0, 1.4, 6.6))


@prop("Depot_Express_Coach", (3, 3.8, 16), 2500)
def express_coach(r):
    hl, hw = 7.6, 1.45
    side = dict(n=8, p=2.4, foot=1.32, bands=(.95, 1.62, 1.7))
    S = [(-hl, sec(1.3, .5, 2.75, 3.35, 8, 2.4, 1.2, (.95, 1.62, 1.7))), (-hl + .45, sec(hw, .42, 2.85, 3.74, **side)),
         (hl - .45, sec(hw, .42, 2.85, 3.74, **side)), (hl, sec(1.3, .5, 2.75, 3.35, 8, 2.4, 1.2, (.95, 1.62, 1.7)))]
    # outline: 0 skirt, 1 panel, 2 brass, 3 windows, 4..11 vault, then back
    cols = [3, 0, 2, 0] + [0, 1, 1, 1, 1, 1, 1, 0] + [0, 2, 0, 3] + [3]
    hull(r, S, "burg burg_d brass soot", lambda k, i: cols[i] if 0 <= k < 3 else 3)
    zs = [-hl + .02, -hl + .45, hl - .45, hl - .02]
    trim(r, S, zs, 4.0, .05, "brass")
    trim(r, S, zs, 7.0, .05, "brass")
    b(r, (.34, .16, 12.6), (0, 3.7, 0), "burg_d burg burg_l", bevel=0)
    s(r, (0, 3.79, -6.5), (0, 3.79, 6.5), .08, "brass", .06)
    for e in (-1, 1):
        for i in range(8):
            pane(r, (e * hw, 2.3, -4.55 + i * 1.3), .92, .78, "glow_amber", "x", e, fw=.07, arch=.14)
        for z in (-6.1, 6.1):
            plate(r, (e * hw, 2.02, z), .86, 1.9, "burg_d", "x", e, .052)
            pane(r, (e * (hw + .05), 2.42, z), .46, .6, "glow_amber", "x", e, fw=.06)
            s(r, (e * 1.5, 1.5, z + .36), (e * 1.5, 2.4, z + .36), .04, "brass")
        for i in range(3):      # the whiskers of the engine once more
            s(r, (e * hw, 1.46 - i * .15, 5.55), (e * hw, 1.46 - i * .15, 2.4 - i * 1.3), .06, "brass", .05)
    for z in (-4.4, -1.5, 1.5, 4.4):
        b(r, (.5, .14, .7), (.62 * (1 if z in (-4.4, 1.5) else -1), 3.62, z), "soot soot soot_l", bevel=0, rot=(0, 0, 14 * (-1 if z in (-4.4, 1.5) else 1)))
    for q in (-1, 1):
        bx(r, (1.3, 2.35, .3), (0, 1.95, q * (hl + .08)), "soot")
        bx(r, (.9, 2.0, .06), (0, 1.9, q * (hl + .245)), "soot_d")
        buffers(r, q * (hl - .05), q * 8.0, q, beam="soot")
        bogie(r, q * 5.3, 2.2, .46)
    bx(r, (1.6, .4, 6.4), (0, .56, 0), "soot")
    col(r, "Body", (3, 3.6, 15.6), (0, 1.8, 0))


# ================================================================ freight: slow, heavy, bottle green

STROKES.update({"D": ((0, 0, 0, 1.6), (0, 1.6, .85, 1.6), (0, 0, .85, 0), (1, .1, 1, 1.5)), "O": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 1.6, 1, 1.6), (0, 0, 1, 0)),
                "L": ((0, 0, 0, 1.6), (0, 0, 1, 0)), "P": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 1.6, 1, .8), (0, .8, 1, .8)),
                "4": ((0, .6, .5, 1.6), (0, .6, 1, .6), (.75, 0, .75, 1.1)), "3": ((0, 1.6, 1, 1.6), (.3, .8, 1, .8), (0, 0, 1, 0), (1, 0, 1, 1.6)), "1": ((.5, 0, .5, 1.6), (.15, 1.25, .5, 1.6)),
                "5": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)), ":": ((.5, .35, .5, .55), (.5, 1.05, .5, 1.25)),
                "7": ((0, 1.6, 1, 1.6), (1, 1.6, .35, 0)), "0": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, 1.6, 1, 1.6), (0, 0, 1, 0))})


def sign_x(r, text, x, y, z, size, key, sg, gap=1.5):
    """Painted letters on a long side."""
    g = grp("Sign", r, (x, y, z), rot_y=90 * sg)
    sign(g, text, (0, 0, 0), size, key, 1, size * .24, gap)


@prop("Depot_FreightLoco", (3, 4, 12), 3500, spins=(("Anim_Wheels", "x"),))
def freight_loco(r):
    """A bull: short, thick boiler between side tanks, blinkers around the smokebox."""
    Y0 = 2.42
    bx(r, (1.5, .46, 10.9), (0, 1.14, 0), "soot")
    bx(r, (1.1, .5, 5.0), (0, .76, 1.2), "soot")
    bx(r, (2.86, .09, 8.96), (0, 1.44, .95), "soot soot soot_l")
    for e in (-1, 1):
        bx(r, (.1, .15, 8.9), (e * 1.44, 1.42, .95), "burg")
    # boiler with brass bands, smokebox, door
    rev(r, [(-1.0, 1.04), (3.55, 1.04)], (0, Y0, 0), "bottle_d bottle bottle_l", 12, lambda k, i: 2 if i in (2, 3) else 1, "z")
    rev(r, [(3.5, 1.09), (5.0, 1.09), (5.12, 1.0)], (0, Y0, 0), "soot soot_l", 12, lambda k, i: 1 if i in (2, 3) else 0, "z")
    rev(r, [(5.08, .84), (5.2, .8), (5.34, .4), (5.38, 0)], (0, Y0, 0), "soot_l soot", 10, None, "z")
    for a in (0, 1):
        s(r, (-.8 + a * .02, Y0 - .3 + a * .6, 5.2), (.8, Y0 - .3 + a * .6, 5.2), .07, "steel_d")
    c(r, .3, .1, (0, Y0, 5.37), "brass", 10, "z")
    c(r, .2, .1, (0, Y0, 5.39), "burg", 10, "z")
    for z in (-.2, 1.1, 2.4, 3.5):
        rev(r, [(z - .05, 1.075), (z + .05, 1.075)], (0, Y0, 0), "brass", 12, None, "z")
    # chimney, steam dome, sand dome
    rev(r, [(3.36, .44), (3.5, .32), (3.8, .3), (3.84, .42), (3.98, .42)], (0, 0, 4.35), "soot soot brass brass brass", 10, lambda k, i: 2 if k > 2 else 0)
    c(r, .28, .04, (0, 3.99, 4.35), "soot_d", 8)
    rev(r, [(3.36, .46), (3.44, .36), (3.68, .36), (3.82, .22), (3.86, 0)], (0, 0, 2.95), "brass_d brass brass_l", 10, lambda k, i: min(k, 2) if k else 0)
    b(r, (.8, .5, .8), (0, 3.5, 1.5), "bottle_d bottle bottle_l", bevel=.06, taper=.75)
    c(r, .07, .3, (0, 3.6, .2), "brass", 6)
    for e in (-1, 1):
        # blinkers
        prism(r, [(3.75, 1.48), (5.3, 1.48), (5.3, 2.6), (4.85, 3.42), (3.75, 3.42)], .035, (e * 1.345, 0, 0), "bottle")
        s(r, (e * 1.35, 3.0, 4.2), (e * 1.0, 2.9, 4.2), .06, "soot")
        s(r, (e * 1.385, 1.7, 3.8), (e * 1.385, 1.7, 5.25), .05, "brass")
        # tanks
        b(r, (.62, 1.36, 3.7), (e * 1.14, 2.16, 1.55), "bottle_d bottle bottle_l", bevel=.07)
        for y in (1.72, 2.6):
            s(r, (e * 1.45, y, -.1), (e * 1.45, y, 3.2), .05, "brass", .03)
        for z in (-.1, 3.2):
            s(r, (e * 1.45, 1.72, z), (e * 1.45, 2.6, z), .03, "brass", .05)
        c(r, .17, .12, (e * 1.12, 2.88, 2.7), "brass", 8)
        s(r, (e * 1.02, 3.08, 3.5), (e * 1.02, 3.08, -1.0), .06, "brass")
        # cylinders
        c(r, .33, 1.05, (e * 1.12, .98, 4.62), "bottle_d", 8, "z")
        c(r, .24, 1.2, (e * 1.12, .98, 4.62), "brass", 8, "z")
        s(r, (e * 1.12, .98, 4.6), (e * 1.12, 1.45, 4.6), .5, "soot")
    # ---- cab: heavy roof, lit windows
    secs = [(-3.45, sec(1.42, 1.4, 2.98, 3.44, 6, 2.4)), (-1.05, sec(1.42, 1.4, 2.98, 3.44, 6, 2.4))]
    hull(r, secs, "bottle bottle_d")
    roof = [(-3.75, sec(1.5, 3.04, 3.14, 3.72, 6, 2.4)), (-.75, sec(1.5, 3.04, 3.14, 3.72, 6, 2.4))]
    hull(r, roof, "soot soot_l", lambda k, i: 1 if i in (3, 4) else 0)
    b(r, (.8, .14, .9), (0, 3.74, -2.4), "soot_l", bevel=0)
    for e in (-1, 1):
        pane(r, (e * 1.42, 2.52, -1.72), .74, .7, "glow_amber", "x", e)
        plate(r, (e * 1.42, 2.2, -2.85), .8, 1.5, "bottle_d", "x", e, .04)
        pane(r, (e * 1.455, 2.56, -2.85), .46, .52, "glass", "x", e, fw=.05)
        s(r, (e * 1.435, 1.75, -1.3), (e * 1.435, 1.75, -2.3), .05, "brass")
        pane(r, (e * 1.12, 3.0, -1.06), .34, .4, "glow_amber", "z", 1, fw=.05)
    # ---- bunker
    b(r, (2.7, 1.42, 2.0), (0, 2.12, -4.4), "bottle_d bottle bottle_d", bevel=.05)
    for e in (-1, 1):
        bx(r, (.09, .26, 1.96), (e * 1.27, 2.89, -4.4), "bottle_l")
        s(r, (e * 1.36, 2.62, -3.55), (e * 1.36, 2.62, -5.3), .05, "brass", .04)
    bx(r, (2.5, .24, .09), (0, 2.88, -5.31), "bottle_l")
    heap(r, 1.0, .5, "coal coal_l soot", 5, 9, 3, (0, 2.78, -4.38), 1.18, .84)
    # wheels
    drivers(r, (3.2, 1.85, .5, -.85), .62, 1.06, .13, n=12, spokes=5, crank=.3, tire="steel_l", web="soot", rim="burg", rod_x=1.25)
    axle_pair(r, -4.2, .46)
    # front: beam, buffers, lamps
    bx(r, (2.9, .48, .16), (0, 1.14, 5.5), "burg")
    bx(r, (.7, .3, .05), (0, 1.14, 5.6), "cream")
    for q in (-1, 1):
        buffers(r, q * 5.46, q * 6.0, q, beam="burg" if q < 0 else None, y=1.0)
    bx(r, (2.4, .9, .1), (0, 1.3, -5.42), "soot")
    prism(r, [(5.3, .16), (5.3, 1.0), (5.62, .5), (5.85, .16)], 1.05, (0, 0, 0), "soot soot soot_l")
    for e in (-1, 1):
        headlight(r, (e * 1.02, 1.6, 5.52), .19, "glow_amber", deep=.3, name=None, n=8)
        s(r, (e * 1.02, 1.5, 5.35), (e * 1.02, 1.3, 5.35), .1, "soot")
    headlight(r, (0, 3.66, 5.05), .23, deep=.36, n=8)
    s(r, (0, 3.3, 4.9), (0, 3.55, 4.9), .14, "soot")
    col(r, "Body", (3, 3.4, 11.4), (0, 1.7, 0))


def underframe(r, hw, hl, key="soot", bz=3.3, beam="soot", base=1.7, L=5.0):
    """Beams, bogies and buffers of a wagon, everything below the floor."""
    for e in (-1, 1):
        bx(r, (.12, .28, 2 * hl - .08), (e * (hw - .14), .8, 0), key)
    bx(r, (.7, .28, 2 * hl - .3), (0, .78, 0), key)
    for q in (-1, 1):
        bogie(r, q * bz, base, .42, key)
        buffers(r, q * (hl + .02), q * L, q, y=.8, beam=beam, w=2 * hw - .22)


@prop("Depot_Flat", (3, 1.2, 10), 1200)
def flat(r):
    hw, hl = 1.44, 4.7
    planks(r, -hw + .045, hw - .045, -hl, hl, 18, "plank plank_d plank_l", 4)
    underframe(r, hw, hl, "rust_d")
    for e in (-1, 1):
        bx(r, (.1, .24, 2 * hl - .04), (e * (hw - .01), .905, 0), "rust")
        for i in range(6):      # stake pockets, two stakes are left
            z = -4.05 + i * 1.62
            bx(r, (.09, .3, .24), (e * 1.455, .8, z), "rust_d")
        # tie down rings and worn paint
        for z in (-3.2, 0, 3.2):
            rect(r, e * 1.2 - .1, e * 1.2 + .1, z - .16, z + .16, "iron")
    for q in (-1, 1):
        bx(r, (2 * hw - .06, .32, .1), (0, 1.04, q * (hl - .02)), "rust_d rust rust_l", tone=tone3)
        rect(r, -1.32, 1.32, q * 4.35 - .1, q * 4.35 + .1, "yellow_w")
    for (x, z) in ((-.5, 2.2), (.62, -1.3)):
        rect(r, x - .4, x + .4, z - .22, z + .22, "wood_l", lift=.012)
    point(r, "Point_Crate", (0, F, -2.4))
    point(r, "Point_Guard_A", (0, F, 2.6))
    point(r, "Point_Guard_B", (0, F, .2))
    col(r, "Deck", (3, F, 9.6), (0, F / 2, 0))


@prop("Depot_Gondola", (3, 2, 10), 1200)
def gondola(r):
    """Open towards -x over 4 m, the two flaps hang down."""
    hw, hl, t = 1.42, 4.7, .1
    planks(r, -hw + .02, hw - .02, -hl + .06, hl - .06, 14, "plank_d plank rust_d", 9)
    underframe(r, hw, hl, "soot")
    for sg, segs in ((1, [(-hl, hl)]), (-1, [(-hl, -2), (2, hl)])):
        for z0, z1 in segs:
            n, mid = z1 - z0, (z0 + z1) / 2
            bx(r, (t, 1.1, n), (sg * (hw - t / 2), 1.42, mid), "bottle bottle_d rust", tone=lambda f, sg=sg: 2 if abs(f.normal.x) < .5 else (0 if f.normal.x * sg > 0 else 1))
            for i in range(max(2, round(n / 1.55)) + 1):
                z = z0 + .07 + (n - .14) * i / max(2, round(n / 1.55))
                bx(r, (.08, 1.04, .12), (sg * (hw + .026), 1.43, z), "bottle_d")
            bx(r, (.19, .07, n - .03), (sg * (hw - .02), 1.965, mid), "rust")
            col(r, "Wall", (.16, 1.1, n), (sg * (hw - .02), F + .5, mid))
    for q in (-1, 1):
        bx(r, (2 * hw - .12, 1.06, t), (0, 1.42, q * (hl - .07)), "bottle_d bottle rust", tone=lambda f, q=q: 2 if abs(f.normal.z) < .5 else (1 if f.normal.z * q > 0 else 0))
        bx(r, (2 * hw - .26, .066, .14), (0, 1.95, q * (hl - .07)), "rust")
        for x in (-.8, 0, .8):
            bx(r, (.12, .98, .07), (x, 1.4, q * (hl + .0)), "bottle_d")
        col(r, "End", (2.7, 1.1, .16), (0, F + .5, q * (hl - .07)))
        # a flap that hangs down
        bx(r, (.05, .62, 1.9), (-1.465, .6, q * .98), "bottle bottle_d rust", tone=lambda f: 1 if f.normal.x > .5 else (0 if f.normal.x < -.5 else 2))
        for z in (.35, 1.6):
            bx(r, (.18, .06, .12), (-1.385, .85, q * z), "rust")
        heap(r, .5, .2, "coal coal_l soot", 5 + q, 7, 2, (.86, .97, q * 4.05), .8, .9)
        streak(r, (hw, 1.86, q * 2.6), .5, .7, "rust", "x", 1)
    sign_x(r, "TD 31", hw, 1.32, .78, .2, "cream", 1, gap=1.4)
    point(r, "Point_Crate", (.45, F, -2.9))
    point(r, "Point_Guard_A", (0, F, 2.9))
    point(r, "Point_Guard_B", (.3, F, 0))
    col(r, "Deck", (3, F, 9.6), (0, F / 2, 0))


def van(r, wall, posts, roof, yt=3.72, hl=4.68, hw=1.36, boards=5, foot=.9):
    """Closed wagon body of boards. wall: two or three tones, the boards take turns."""
    n = len(wall.split())
    ys = [foot + .2 + (2.98 - foot - .2) * i / boards for i in range(boards)]
    o = sec(hw, foot, 3.0, 3.2, 4, 2.6, None, ys)
    k = len(ys) + 1
    tones = [i % n for i in range(k)]
    hull(r, [(-hl, o), (hl, o)], wall, lambda a, i: tones[i] if i < k else (tones[2 * k + 3 - i] if k + 3 < i < 2 * k + 4 else 0))
    R0 = [(-hl - .1, sec(hw + .09, 2.97, 3.08, yt - .1, 6, 2.1)), (hl + .1, sec(hw + .09, 2.97, 3.08, yt - .1, 6, 2.1))]
    hull(r, R0, roof, lambda a, i: (0, 0, 1, 2, 2, 1, 0, 0)[i % 8])
    for e in (-1, 1):
        for z in (-hl + .08, -hl + 1.6, hl - 1.6, hl - .08):
            bx(r, (.09, 2.06, .14), (e * (hw + .02), 1.98, z), posts)
        bx(r, (.09, .16, 2 * hl - .06), (e * hw, .97, 0), posts)
    for q in (-1, 1):
        for x in (-.45, .45):
            bx(r, (.14, 2.0, .09), (x, 1.99, q * (hl + .02)), posts)
        bx(r, (2 * hw - .16, .13, .075), (0, 2.1, q * (hl + .02)), posts)
    return R0


def slide_door(r, e, hw, key, frame, w=2.0, z=0.0, cross=True):
    """Sliding door on its rail with a cross of boards."""
    x = e * (hw + .02)
    plate(r, (x, 1.96, z), w, 1.92, key, "x", e, .05)
    for a in (-1, 1):
        bx(r, (.07, 1.86, .12), (x + e * .065, 1.96, z + a * (w / 2 - .1)), frame)
        bx(r, (.05, .12, w - .1), (x + e * .065, 1.96 + a * .84, z), frame)
    if cross:
        s(r, (x + e * .046, 1.16, z - w / 2 + .15), (x + e * .046, 2.76, z + w / 2 - .15), .05, frame, .11)
    bx(r, (.07, .08, w * 1.95), (e * (hw + .05), 2.912, z + e * .45), "iron")


@prop("Depot_Boxcar_A", (3, 3.8, 10), 1200)
def boxcar_a(r):
    """Brick red boards, black irons, a catwalk on the roof."""
    hw, hl = 1.36, 4.68
    R0 = van(r, "brick brick_d brick_l", "soot", "ballast_d ballast ballast_l", boards=5)
    underframe(r, hw, hl)
    for e in (-1, 1):
        slide_door(r, e, hw, "burg", "brick_l")
        s(r, (e * (hw + .01), 1.12, e * 3.1 - 1.35), (e * (hw + .01), 2.85, e * 3.1 + 1.35), .05, "soot", .1)
        sign_x(r, "TD 47", e * hw, 2.3, -e * 2.07, .24, "cream_d", e, 1.45)
    # catwalk and brake wheel
    for i in range(3):
        bx(r, (.2, .06, 9.3), (-.23 + i * .23, 3.7 + (i == 1) * .012, 0), "wood" if i != 1 else "wood_l")
    for z in (-3.2, 3.2):
        bx(r, (.78, .15, .14), (0, 3.617, z), "soot")
    ladder(r, .95, -4.73, 1.0, 3.5, "iron", "x", .42, .42)
    hoop(r, .24, .03, (-.7, 3.5, 4.79), "iron", 6, 3, "z")
    s(r, (-.7, 3.5, 4.79), (-.7, .85, 4.74), .05, "iron")
    decal(r, [(.5, 3.6, 2.0), (1.25, 3.33, 2.1), (1.2, 3.35, 3.3), (.6, 3.58, 3.0)], .05, "rust", (.33, .94, 0))
    col(r, "Body", (3, 3.6, 9.6), (0, 1.8, 0))


@prop("Depot_Boxcar_B", (3, 3.8, 10), 1200)
def boxcar_b(r):
    """Ice wagon: cream boards over a green belly, hatches on the roof, heavy door, rust."""
    hw, hl = 1.36, 4.68
    van(r, "bottle cream cream_d", "bottle_d", "bottle_d bottle bottle_l", boards=4)
    underframe(r, hw, hl)
    for e in (-1, 1):
        x = e * (hw + .01)
        plate(r, (x, 1.98, 0), 1.7, 1.94, "cream_l", "x", e, .07)
        for y in (1.3, 1.98, 2.66):
            bx(r, (.05, .1, 1.9), (x + e * .07, y, 0), "bottle_d")
        bx(r, (.06, 1.6, .1), (x + e * .085, 1.98, .1), "iron")
        plate(r, (e * hw, 2.35, 2.0), 1.6, .62, "bottle", "x", e, .02)
        sign_x(r, "TD 5", e * (hw + .02), 2.15, 2.0, .25, "cream_l", e, 1.4)
        streak(r, (e * hw, 2.86, -2.6), .6, 1.5, "run", "x", e, .02)
        streak(r, (e * hw, 2.86, -3.9), .4, 1.0, "rust", "x", e, .03)
    for q in (-1, 1):
        for e in (-1, 1):
            b(r, (.8, .2, 1.0), (e * .62, 3.6, q * 3.9), "bottle_l" if (q, e) != (1, -1) else "rust", bevel=0, rot=(0, 0, -e * 15))
            bx(r, (.12, .1, .5), (e * .62, 3.72, q * 3.9), "iron", rot=(0, 0, -e * 15))
    ladder(r, .95, -4.73, 1.0, 3.4, "iron", "x", .42, .42)
    b(r, (.9, .22, 1.6), (0, 3.68, 0), "bottle_d bottle_d soot_l", bevel=0)
    decal(r, [(-.4, 3.6, -2.6), (-1.25, 3.34, -2.7), (-1.15, 3.37, -1.5), (-.5, 3.58, -1.7)], .055, "rust", (-.33, .94, 0))
    col(r, "Body", (3, 3.6, 9.6), (0, 1.8, 0))


@prop("Depot_Tanker", (3, 3.8, 10), 1200)
def tanker(r):
    hw, hl, Y0, R1 = 1.5, 4.7, 2.2, 1.17
    bx(r, (2 * hw - .04, .14, 2 * hl), (0, .95, 0), "soot soot soot_l")
    underframe(r, hw - .1, hl)
    rev(r, [(-4.42, .5), (-4.25, .95), (-3.9, R1), (-.62, R1), (.62, R1), (3.9, R1), (4.25, .95), (4.42, .5)], (0, Y0, 0), "cream_d cream cream_l burg burg_d", 12,
        lambda k, i: (3 if i < 6 else 4) if k == 3 else (2 if i in (2, 3) else (0 if i > 6 else 1)), "z")
    for z in (-3.0, 3.0):
        rev(r, [(z - .06, R1 + .03), (z + .06, R1 + .03)], (0, Y0, 0), "soot_l", 12, None, "z")
    for z in (-3.0, 3.0):
        for e in (-1, 1):
            prism(r, [(z - .16, .96), (z + .16, .96), (z + .16, 1.6), (z - .16, 1.6)], .12, (e * .72, 0, 0), "soot")
    rev(r, [(3.2, .52), (3.56, .52), (3.66, .42), (3.72, 0)], (0, 0, 0), "burg burg burg_l", 8, lambda k, i: 2 if k > 1 else 0)
    c(r, .12, .1, (0, 3.74, 0), "brass", 6)
    # walkway beside the dome, ladder on the near side
    for q in (-1, 1):
        bx(r, (.6, .06, 2.3), (0, 3.42, q * 1.75), "wood")
        bx(r, (.5, .1, .1), (0, 3.36, q * 2.6), "soot")
    for sg in (-1, 1):
        for z in (-.3, .3):
            tube(r, [(sg * 1.34, 1.0, z), (sg * 1.34, 2.6, z), (sg * .9, 3.32, z), (sg * .4, 3.44, z)], .03, "iron", 3)
        for y in (1.4, 1.95, 2.5):
            s(r, (sg * 1.34, y, -.3), (sg * 1.34, y, .3), .04, "iron")
        for z in (-2.9, 2.9):
            streak(r, (sg * (R1 - .02), Y0 + .28, z * .66), .7, .9, "run", "x", sg, .05)
    tube(r, [(.5, .9, 4.3), (.5, 1.5, 4.55), (.0, 1.75, 4.5)], .09, "rust", 4)
    col(r, "Body", (2.9, 3.4, 9.6), (0, 1.7, 0))


@prop("Depot_Hopper", (3, 3.8, 10), 1200)
def hopper(r):
    """Coal hopper: the belly narrows towards the middle, ribs outside, a mountain of coal."""
    hw, hl = 1.38, 4.7
    bx(r, (2.2, .14, 2 * hl), (0, .95, 0), "soot soot soot_l")
    underframe(r, hw - .1, hl)
    prism(r, [(-4.4, 3.1), (-4.4, 2.75), (-2.5, 1.1), (2.5, 1.1), (4.4, 2.75), (4.4, 3.1)], hw - .07, (0, 0, 0), "armor_d armor coal", tone=lambda f: 1 if abs(f.normal.x) > .5 else (2 if f.normal.y > .5 else 0))
    for e in (-1, 1):
        for i in range(7):
            z = -4.2 + i * 1.4
            y0 = max(1.12, 1.1 + (abs(z) - 2.5) * .868 + .05)
            bx(r, (.1, 3.02 - y0, .12), (e * (hw - .03), (3.02 + y0) / 2, z), "armor_d")
        bx(r, (.18, .16, 8.96), (e * (hw - .0), 3.06, 0), "rust")
        plate(r, (e * (hw - .07), 2.3, 0), 1.9, .8, "burg", "x", e, .025)
        sign_x(r, "TD 70", e * (hw - .045), 2.1, 0, .25, "cream_d", e, 1.4)
        for i, z in enumerate((-2.1, 2.1)):
            streak(r, (e * (hw - .07), 2.95, z + .2 * e), .7, 1.4, "rust", "x", e, .02)
    for q in (-1, 1):
        bx(r, (2 * hw - .2, .14, .15), (0, 3.05, q * 4.42), "rust")
        for x in (-1.1, 1.1):
            s(r, (x, 1.0, q * 4.5), (x, 3.0, q * 4.42), .1, "armor_d")
        s(r, (-1.1, 1.05, q * 4.52), (1.1, 2.8, q * 4.46), .06, "armor_d")
    heap(r, 1.3, .75, "coal coal_l soot", 8, 11, 4, (0, 2.98, -1.5), .98, 2.15, peak=1.5)
    heap(r, 1.25, .6, "coal soot coal_l", 9, 10, 3, (0, 2.99, 2.1), 1.0, 1.75, peak=1.5)
    col(r, "Body", (3, 3.3, 9.6), (0, 1.65, 0))


@prop("Depot_Shunter", (2.8, 3.4, 7), 3500)
def shunter(r):
    """Small yellow diesel between two bonnets, wasp stripes: where it is, wagons move."""
    bx(r, (2.6, .5, 6.3), (0, .95, 0), "soot soot soot_l")
    bx(r, (2.66, .1, 6.36), (0, 1.22, 0), "iron")
    for q in (-1, 1):
        # bonnet with a chamfered nose
        L = 2.0 if q > 0 else 1.45
        z0 = .72
        o = lambda w, h: [(w, 1.24), (w, h - .3), (w - .28, h), (-w + .28, h), (-w, h - .3), (-w, 1.24)]
        a = [(q * (z0 - .1), o(.92, 2.34)), (q * (z0 + L - .3), o(.92, 2.34)), (q * (z0 + L), o(.78, 2.05))]
        hull(r, a, "yellow_w yellow gold_l soot", lambda k, i: 2 if i == 2 else 1)
        # grille
        plate(r, (0, 1.68, q * (z0 + L)), 1.0, .6, "soot", "z", q, .02)
        for i in range(4):
            bx(r, (.9, .05, .06), (0, 1.5 + i * .13, q * (z0 + L + .04)), "steel")
        for e in (-1, 1):
            for i in range(3 if q > 0 else 2):
                z = q * (z0 + .42 + i * .5)
                plate(r, (e * .92, 1.68, z), .38, .56, "soot", "x", e, .02)
                for k in range(3):
                    decal(r, [(e * .92, 1.5 + k * .16, z - .15), (e * .92, 1.5 + k * .16, z + .15), (e * .92, 1.57 + k * .16, z + .15), (e * .92, 1.57 + k * .16, z - .15)], .035, "steel_d", (e, 0, 0))
            headlight(r, (e * .72, 1.2 + .28, 3.36), .15, "glow_amber", "soot", 8, .5, None) if q > 0 else \
                c(r, .12, .2, (e * .72, 1.48, -2.24), "glow_red", 8, "z")
            # rails along the footplate
            tube(r, [(e * 1.24, 1.24, q * 2.9), (e * 1.24, 2.0, q * 2.9), (e * 1.24, 2.0, q * 1.0), (e * 1.24, 1.24, q * 1.0)], .034, "cream", 4)
            if q > 0:
                bx(r, (.12, .2, .2), (e * .72, 1.32, 3.05), "soot")
        # beam with wasp stripes
        bx(r, (2.74, .6, .16), (0, .95, q * 3.18), "yellow")
        for i in range(5):
            x = -1.1 + i * .55
            decal(r, [(x - .2, .66, q * 3.26), (x + .06, .66, q * 3.26), (x + .3, 1.24, q * 3.26), (x + .04, 1.24, q * 3.26)], .014, "soot_d", (0, 0, q))
        buffers(r, q * 3.2, q * 3.5, q, y=.92, beam=None)
        bx(r, (1.9, .44, .1), (0, .52, q * 3.0), "soot")
    # cab
    o = [(1.12, 1.24), (1.12, 2.5), (1.0, 3.02), (-1.0, 3.02), (-1.12, 2.5), (-1.12, 1.24)]
    hull(r, [(-.72, o), (.72, o)], "yellow_w yellow soot")
    b(r, (2.36, .2, 1.95), (0, 3.08, 0), "bottle_d bottle bottle_l", bevel=.05, taper=.92)
    for q in (-1, 1):
        for e in (-1, 1):
            pane(r, (e * .52, 2.66, q * .72), .72, .42, "glow_amber", "z", q, "soot", .06)
    for e in (-1, 1):
        pane(r, (e * 1.115, 2.16, .06), .84, .56, "glow_amber", "x", e, "soot", .06)
        bx(r, (.3, .06, .7), (e * 1.2, .62, 0), "iron")
        s(r, (e * 1.2, .62, 0), (e * 1.2, .8, 0), .1, "iron")
    c(r, .13, .16, (0, 3.24, .5), "iron", 8)
    c(r, .1, .14, (0, 3.33, .5), "glow_amber", 8)
    # exhaust and horn
    c(r, .13, .75, (.45, 2.6, 1.75), "soot", 8)
    c(r, .17, .12, (.45, 2.98, 1.75), "steel_d", 8)
    c(r, .07, .5, (-.6, 3.24, -.1), "brass", 6, "z", r2=.13)
    c(r, .3, .1, (0, 2.36, 1.5), "soot", 8)
    # wheels: a drive rod outside, two axles
    drivers(r, (1.55, -1.55), .52, .98, .13, n=12, spokes=5, crank=.3, tire="steel_l", web="soot", rim="yellow", rod_x=1.15)
    for z in (1.55, -1.55):
        bx(r, (1.4, .4, .5), (0, .62, z), "soot")
    point(r, "Light_Head", (0, 1.5, 3.5))
    point(r, "Light_Beacon", (0, 3.45, .5))
    col(r, "Body", (2.7, 2.4, 6.6), (0, 1.2, 0))
    col(r, "Cab", (2.4, 3.2, 1.6), (0, 1.6, 0))


@prop("Depot_Rolling", (2.6, 3, 6), 1200)
def rolling(r):
    """The wagon that shoots out of a stall: a ram on wheels, loaded with scrap, one red eye."""
    bx(r, (2.2, .3, 4.9), (0, .84, -.35), "soot soot soot_l")
    for z in (-1.75, 1.05):
        axle_pair(r, z, .48)
    # body: boards between irons, leaning out
    o = [(1.0, .95), (1.2, 2.05), (-1.2, 2.05), (-1.0, .95)]
    hull(r, [(-2.6, o), (1.75, o)], "rust_d coal", lambda k, i: 1 if i == 1 and k == 0 else 0)
    for e in (-1, 1):
        for i in range(4):
            z = -2.45 + i * 1.36
            s(r, (e * 1.04, .98, z), (e * 1.25, 2.1, z), .13, "soot")
        s(r, (e * 1.23, 2.08, -2.7), (e * 1.23, 2.08, 1.85), .14, "rust_l")
        s(r, (e * 1.16, 1.5, -2.55), (e * 1.16, 1.5, 1.7), .1, "burg")
    for z in (-2.64, 1.79):
        s(r, (-1.24, 2.1, z), (1.24, 2.1, z), .13, "rust_l")
    # load: coal, wheel sets, girders
    heap(r, 1.15, .62, "coal coal_l soot rust_d", 11, 10, 3, (0, 1.98, -.5), .96, 1.75)
    c(r, .46, .14, (-.25, 2.52, .55), "steel_d", 10, rot=(24, 0, 80))
    c(r, .46, .14, (.42, 2.45, -1.5), "rust", 10, rot=(62, 20, 0))
    s(r, (-.7, 2.2, -2.75), (.35, 2.86, .7), .17, "rust")
    s(r, (.62, 2.1, -2.3), (.1, 2.72, 1.3), .14, "steel_d")
    # ram: wasp stripes on a wedge
    prism(r, [(1.95, .3), (1.95, 1.75), (2.45, 1.6), (2.95, .75), (2.95, .3)], 1.22, (0, 0, 0), "steel_d steel_d steel_d", tone=lambda f: 0)
    n = Vector((0, .5, .85)).normalized()
    for i in range(5):
        x = -.98 + i * .49
        w = .13
        decal(r, [(x - w - .1, .8, 2.92), (x + w - .1, .8, 2.92), (x + w + .1, 1.56, 2.474), (x - w + .1, 1.56, 2.474)], .02, "red" if i % 2 == 0 else "cream", n)
        s(r, (x, .32, 2.9), (x, .32, 2.99), .16, "iron", .3)
    for e in (-1, 1):
        s(r, (e * .7, .95, 1.6), (e * .7, 1.2, 2.1), .22, "soot")
    c(r, .3, .34, (0, 1.96, 2.1), "soot", 10, "z")
    c(r, .23, .08, (0, 1.96, 2.24), "glow_red", 10, "z")
    s(r, (0, 1.6, 2.1), (0, 1.8, 2.1), .16, "soot")
    buffers(r, -2.76, -3.0, -1, y=.84, beam="burg", x=.75, w=2.3)
    point(r, "Light_Head", (0, 1.96, 2.5))
    col(r, "Body", (2.6, 2.6, 5.9), (0, 1.3, 0))


# ================================================================ the 4:15: cream and bottle green, the only friendly light

def windscreen(r, a, d, sides, key):
    """One pane on every facet between two sections of a hull, the frame is the hull itself."""
    def P(i, t, w):
        lo, hi = (Vector(o[1][i]).lerp(Vector(o[1][i + 1]), w) for o in (a, d))
        q = lo.lerp(hi, t)
        return Vector((q.x, q.y, a[0] + (d[0] - a[0]) * t))
    for i in sides:
        q = [P(i, .18, .07), P(i, .18, .93), P(i, .84, .93), P(i, .84, .07)]
        nn = (q[1] - q[0]).cross(q[3] - q[0]).normalized()
        decal(r, [tuple(v) for v in q], .035, key, nn if nn.z > 0 else -nn)


def dial(r, at, R, hour=4, minute=15, sg=1, tilt=0.0):
    """Station clock that shows 4:15 for ever. Faces sg * z."""
    g = grp("Dial", r, at, rot=(tilt, 0 if sg > 0 else 180, 0))
    c(g, R, .16, (0, 0, 0), "brass", 14, "z")
    c(g, R * .84, .06, (0, 0, .07), "glow_white", 14, "z")
    for i in range(12):
        a = math.pi * i / 6
        d, e = Vector((-math.sin(a), math.cos(a), 0)), Vector((math.cos(a), math.sin(a), 0))
        w, q0 = (.045, .62) if i % 3 == 0 else (.028, .7)
        decal(g, [tuple(d * R * q + e * R * w * k + Vector((0, 0, .1))) for q, k in ((q0, -1), (q0, 1), (.79, 1), (.79, -1))], .013, "soot_d", (0, 0, 1))
    # seen from the front, +x is on the left
    for a, n, w, h in ((2 * math.pi * (hour + minute / 60) / 12, .46, .06, .024), (2 * math.pi * minute / 60, .72, .042, .036)):
        d, e = Vector((-math.sin(a), math.cos(a), 0)), Vector((math.cos(a), math.sin(a), 0))
        decal(g, [tuple(d * R * q + e * R * w * k + Vector((0, 0, .1))) for q, k in ((-.12, -1), (-.12, 1), (n, .5), (n, -.5))], h, "soot_d", (0, 0, 1))
    c(g, R * .09, .08, (0, 0, .13), "brass", 6, "z")
    return g


@prop("Depot_415_Loco", (3, 4, 12), 3500)
def loco_415(r):
    """Round and kind: a moustache of brass between cream and green, a clock for a nose."""
    def S(z, hw, y0, belt, ys, yt, p=2.3):
        return (z, sec(hw, y0, ys, yt, 8, p, hw * .9, (belt, belt + .09)))
    A = [S(5.72, .74, .82, 1.12, 1.5, 2.3), S(5.5, 1.1, .6, 1.15, 1.62, 2.62), S(4.9, 1.36, .5, 1.3, 1.95, 2.86), S(4.1, 1.45, .46, 1.52, 2.15, 3.0),
         S(3.96, 1.45, .46, 1.56, 2.2, 3.06, 2.5), S(3.3, 1.45, .46, 1.68, 2.62, 3.72, 2.5), S(-5.15, 1.45, .46, 1.68, 2.62, 3.72, 2.5), S(-5.62, 1.22, .6, 1.68, 2.5, 3.42, 2.5)]
    # outline: 0 belly, 1 brass belt, 2 side, 3..10 vault, 11 side, 12 belt, 13 belly, 14 underside
    def tone(k, i):
        if i in (0, 13):
            return 0
        if i in (1, 12):
            return 4
        if i == 14 or k >= 7:
            return 5
        if k == 4 and 4 <= i <= 9:
            return 5
        if i in (6, 7):
            return 1
        return 3 if i in (5, 8) else 2
    hull(r, A, "bottle bottle_l cream cream_l brass soot", tone)
    for u in (6.0,):
        trim(r, A[4:], [3.3, -5.15, -5.55], u, .045, "brass")
        trim(r, A[:4], [5.5, 4.9, 4.12], u, .04, "brass")
    # windscreen: warm panes around the whole front
    windscreen(r, A[4], A[5], range(4, 10), "glow_amber")
    # clock and lamps
    dial(r, (0, 1.72, 5.76), .56, tilt=-7)
    for e in (-1, 1):
        headlight(r, (e * .92, 1.4, 5.62), .2, "glow_amber", "brass", 10, .5, None)
        c(r, .1, .12, (e * .62, 1.0, 5.68), "glow_white", 8, "z")
        # doors, portholes, louvres
        plate(r, (e * 1.45, 2.06, 2.75), .74, 1.9, "bottle", "x", e, .045)
        pane(r, (e * 1.49, 2.5, 2.75), .46, .6, "glow_amber", "x", e, fw=.06, arch=.1)
        for z in (2.25, 3.25):
            s(r, (e * 1.46, 1.3, z), (e * 1.46, 2.3, z), .05, "brass")
        for i in range(4):
            z = 1.35 - i * 1.25
            c(r, .33, .08, (e * 1.445, 2.3, z), "brass", 10, "x")
            c(r, .25, .08, (e * 1.46, 2.3, z), "glow_amber", 10, "x")
        for i in range(4):
            bx(r, (.06, .06, 1.2), (e * 1.45, 2.06 + i * .15, -4.15), "bottle_d")
        bx(r, (.12, .1, 7.7), (e * 1.36, .98, -1.2), "bottle_l")
        sign_x(r, "4:15", e * 1.45, 1.18, 0, .3, "cream_l", e, 1.35)
        for z in (-1.2, .6):
            bx(r, (.1, .06, .9), (e * 1.1, 3.36, z), "bottle_d", rot=(0, 0, -e * 42))
    # route board over the windscreen
    b(r, (1.7, .42, .22), (0, 3.79, 3.2), "bottle bottle_d bottle_l", bevel=0)
    plate(r, (0, 3.8, 3.31), 1.5, .3, "glow_white", "z", 1, .02)
    sign(r, "4:15", (0, 3.695, 3.33), .135, "soot_d", 1, .036, 1.5)
    # roof: fan, exhaust, horn
    for z in (-1.0, -3.6):
        c(r, .52, .16, (0, 3.74, z), "bottle_d", 10)
        c(r, .4, .04, (0, 3.83, z), "soot", 10)
        c(r, .09, .13, (0, 3.87, z), "brass_d", 6)
        for k in (0, 1):
            s(r, (-.42 if k else 0, 3.88 + k * .014, z - (0 if k else .42)), (.42 if k else 0, 3.88 + k * .014, z + (0 if k else .42)), .04, "brass")
    c(r, .12, .3, (.5, 3.74, .8), "brass", 8)
    for e in (-1, 1):
        c(r, .05, .5, (e * .16, 3.86, 1.7), "brass", 6, "z", r2=.11)
        s(r, (e * .16, 3.66, 1.6), (e * .16, 3.86, 1.6), .06, "brass")
    # below
    prism(r, [(5.0, .2), (5.0, .62), (5.62, .62), (5.82, .3), (5.78, .2)], 1.02, (0, 0, 0), "bottle_d")
    for e in (-1, 1):
        s(r, (e * .72, .72, 5.4), (e * .72, .72, 5.98), .14, "steel_d")
        c(r, .19, .07, (e * .72, .72, 5.965), "soot", 8, "z")
    for q in (-1, 1):
        bogie(r, q * 3.35, 2.2, .46)
    bx(r, (1.6, .35, 3.4), (0, .42, 0), "soot")
    buffers(r, -5.62, -6.0, -1, beam="bottle_d", w=2.3)
    bx(r, (1.2, 2.2, .3), (0, 1.9, -5.68), "soot")
    point(r, "Light_Head", (0, 1.72, 6.1))
    col(r, "Body", (3, 3.6, 11.6), (0, 1.8, 0))


def coach_table(r, x, z, w=.5, lit=True, cloth="linen", top=None):
    """Small table under the window."""
    bx(r, (w, .05, .5), (x, F + .7, z), cloth)
    s(r, (x, F, z), (x, F + .69, z), .09, "brass_d")
    if lit:
        lamp(r, x + (.12 if x > 0 else -.12), F + .72, z, h=.34, rad=.13)


DOORS_415 = [(q, z, 1.6) for q in (-1, 1) for z in (-3.6, 3.6)]


def coach_body(r, out, out2, inner, rail, roof, roof_tone, pane_key, frame, skirt="soot", pole="brass"):
    """The coach of the 4:15 and of the ghost train: two open doors on each side, seats along both walls."""
    hw, hl = 1.45, 6.7
    rg, walls = shell(r, hw, hl, 3.74, DOORS_415, 0.0, out, out2, inner, rail, skirt, thick=.56)
    secs = vault(rg, hw, hl, 3.74, roof, roof_tone)
    for sg in (-1, 1):
        x = sg * (hw - .013)
        zs = [-2.05, -1.02, 0, 1.02, 2.05]
        for z in zs:
            pane(rg, (x, 2.63, z), .82, .64, pane_key(sg, z), "x", sg, frame, .055, .12)
        for z in (-5.05, 5.05, -6.05, 6.05):
            pane(rg, (x, 2.63, z), .7, .64, pane_key(sg, z), "x", sg, frame, .055, .12)
        for z in (-3.6, 3.6):       # poles at the doors
            e = 1 if z < 0 else -1
            s(r, (sg * (hw - .2), F - .02, z + e * .74), (sg * (hw - .2), CUT + .12, z + e * .74), .05, pole)
    for q in (-1, 1):
        bx(r, (1.25, 1.16, .26), (0, 1.49, q * (hl + .06)), "soot")
        bx(rg, (1.22, .94, .23), (0, 2.56, q * (hl + .06)), "soot")
        buffers(r, q * (hl - .06), q * 7.0, q, beam="soot")
        bogie(r, q * 4.7, 2.0, .44, frame=False)
    bx(r, (1.4, .3, 4.6), (0, .52, 0), "soot")
    return rg, secs


@prop("Depot_415_Coach", (3, 3.8, 14), 2500)
def coach_415(r):
    planks(r, -1.42, 1.42, -6.62, 6.62, 8, "plank wood plank_l", 3, along="z")
    rg, secs = coach_body(r, "bottle", "cream", "wood_l", "brass", "cream_d cream cream_l bottle_l bottle", lambda k, i: 1 if k in (-1, 3) else ((0, 1, 2, 2, 3, 3, 2, 2, 1, 0)[i] if i < 10 else 0),
                          lambda sg, z: "glow_amber", "brass")
    zs = [-6.7, -6.2, 6.2, 6.7]
    trim(rg, secs, zs, 4.0, .045, "brass")
    for z in (-4.6, -1.5, 1.5, 4.6):
        b(rg, (.44, .13, .6), (0, 3.76, z), "bottle_d bottle bottle_l", bevel=0)
    for sg in (-1, 1):
        for z in (-3.6, 3.6):       # a lamp over every door
            bx(rg, (.09, .11, 1.1), (sg * 1.47, 2.98, z), "glow_white")
        sign_x(r, "4:15", sg * 1.45, 1.13, 0, .24, "cream_l", sg, 1.35)
        # pairs of seats that face each other, a table with a lamp between them
        for z0 in (-5.5, -1.32, 1.32, 5.5):
            far = abs(z0) > 4
            d = .58 if far else .74
            seat(r, sg * 1.03, z0 - d, 1)
            seat(r, sg * 1.03, z0 + d, -1)
            coach_table(r, sg * 1.07, z0, .46)
    # runner, luggage that waited too long
    rect(r, -.42, .42, -6.4, 6.4, "bottle", lift=.012)
    for e in (-1, 1):
        rect(r, e * .33 - .03, e * .33 + .03, -6.3, 6.3, "brass", lift=.024)
    b(r, (.3, .42, .62), (-.5, F + .195, 6.2), "leather leather leather_d", bevel=0, rot_y=8)
    bx(r, (.33, .46, .06), (-.521, F + .195, 6.05), "brass_d", rot_y=8)
    bx(r, (.26, .2, .34), (-.5, F + .485, 6.2), "burg", rot_y=-14)
    for i, z in enumerate((-4.6, 0, 4.6)):
        point(r, f"Light_{i}", (0, 2.9, z))
    point(r, "Point_Seat", (0, F, 0))


@prop("Depot_Ghost_Coach", (3, 3.8, 14), 2500)
def ghost_coach(r):
    """The coach of the 4:15 without its colours. The passengers are dummies, and all of them look the same way."""
    g = random.Random(4)
    planks(r, -1.42, 1.42, -6.62, 6.62, 8, "soot_l ballast_d soot", 3, along="z")
    dark = {(1, 0): "linen", (-1, -2.05): "linen", (-1, 5.05): "linen", (1, -5.05): "linen"}
    rg, secs = coach_body(r, "soot", "soot_d", "ballast_d", "soot_l", "soot_d soot soot_l", lambda k, i: 1 if k in (-1, 3) else ((0, 0, 1, 1, 2, 2, 1, 1, 0, 0)[i] if i < 10 else 0),
                          lambda sg, z: dark.get((sg, z), "glass"), "soot_l", pole="steel_d")
    for z in (-3.6, 3.6):
        b(rg, (.44, .13, .6), (0, 3.76, z), "soot soot soot_l", bevel=0)
    who = []
    for sg in (-1, 1):
        for i, z in enumerate((-5.95, -4.95, -1.86, -.62, .62, 1.86, 4.95, 5.95)):
            seat(r, sg * 1.03, z, 1, "velvet_d", "burg_d", top=None)
            if (sg, i) not in ((1, 1), (-1, 3), (1, 5), (-1, 6), (1, 7), (-1, 0), (1, 3), (-1, 4)):
                who.append((sg, z))
    dress = ["linen", "soot", "burg_d", "night", "cream_d", "soot", "ballast", "linen", "bottle_d", "soot", "cream_d"]
    for k, (sg, z) in enumerate(who):
        # one of them has turned round
        doll(r, sg * 1.03, z + .02, 0, True, dress=dress[k % len(dress)], head=0 if k != 5 else 150, seed=1, arms=k % 2 == 0)
    rect(r, -.42, .42, -6.4, 6.4, "burg_d", lift=.012)
    bx(r, (.24, .3, .42), (.52, F + .135, .64), "leather_d", rot_y=6)        # a case beside the empty seat
    point(r, "Point_Loot", (0, F, -5.9))
    point(r, "Point_Seat", (0, F, 0))


# ================================================================ armored train: riveted, improvised, mean

def patch_plate(r, sg, x, y, z, w, h, key, turn=0.0, t=.04, riv="armor_l"):
    """Odd plate riveted on a side wall."""
    a = math.radians(turn)
    pts = [(sg * x, y + u * math.sin(a) + v * math.cos(a), z + u * math.cos(a) - v * math.sin(a)) for u, v in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2))]
    sheet_poly(r, pts, t, key, (sg, 0, 0))
    inn = [tuple(Vector((sg * x, y, z)).lerp(Vector(p), .86) + Vector((sg * t, 0, 0))) for p in pts]
    rivets(r, [(inn[0], inn[1], max(2, round(w / .32)), (sg, 0, 0)), (inn[3], inn[2], max(2, round(w / .32)), (sg, 0, 0))], riv)


@prop("Depot_Armored_Loco", (3, 4, 12), 3500)
def armored_loco(r):
    """A steam engine under scrap plates: plough, two uneven eyes, chimneys like horns."""
    def O(b0, w, h0, h1, wt):        # outline: foot, widest place, shoulder, roof
        return [(b0, .34), (w, 1.1), (w - .08, h0), (wt, h1), (-wt, h1), (-w + .08, h0), (-w, 1.1), (-b0, .34)]
    keys = "armor armor_d armor_l rust_d"
    hull(r, [(-5.5, O(1.3, 1.42, 2.3, 2.9, 1.0)), (-3.62, O(1.3, 1.42, 2.3, 2.9, 1.0))], keys, lambda k, i: 1 if i in (0, 6, 7) or k != 0 else (2 if i == 3 else 0))
    O2 = lambda *a: [(x, y + (.03 if y == .34 else 0)) for x, y in O(*a)]
    hull(r, [(-3.7, O2(1.3, 1.45, 2.85, 3.6, .92)), (-1.5, O2(1.3, 1.45, 2.85, 3.6, .92)), (-1.1, O2(1.3, 1.45, 2.5, 2.96, 1.0))], keys, lambda k, i: 1 if i in (0, 6, 7) or k == -1 else (2 if i == 3 else 0))
    hull(r, [(-1.2, O(1.3, 1.4, 2.2, 2.8, .86)), (4.0, O(1.3, 1.4, 2.2, 2.8, .86)), (4.75, O(1.1, 1.2, 1.7, 1.95, .75))], keys, lambda k, i: 1 if i in (0, 6, 7) else (2 if i == 3 or (k == 1 and i in (2, 3, 4)) else 0))
    # plough
    v = [(0, .1, 5.96), (1.42, .1, 4.75), (1.42, 1.5, 4.55), (0, 1.75, 5.35), (-1.42, .1, 4.75), (-1.42, 1.5, 4.55), (0, .1, 4.5), (0, 1.55, 4.4)]
    mesh(r, v, [[0, 1, 2, 3], [0, 3, 5, 4], [3, 2, 7], [3, 7, 5], [0, 6, 1], [0, 4, 6], [1, 6, 7, 2], [4, 5, 7, 6]], "steel_d steel rust", [1, 0, 2, 2, 2, 2, 2, 2])
    for e in (-1, 1):
        for i in range(4):       # teeth
            t = (i + .5) / 4
            x, z = 1.42 * t, 5.96 - 1.21 * t
            mesh(r, [(e * (x - .13), .5, z + .02), (e * (x + .13), .5, z - .2), (e * x, .8, z - .16), (e * (x + .1), .42, z + .3 if z + .3 < 5.98 else 5.98), (e * x, .56, z - .4)],
                 [[0, 1, 3], [1, 2, 3], [2, 0, 3], [0, 4, 1], [1, 4, 2], [2, 4, 0]], "bone")
        # hazard strokes on the plough
        n = Vector((e * 1.21, .28, 1.42)).normalized()
        for i in range(2):
            t0 = .3 + i * .34
            P = lambda t, h: Vector((0, .1, 5.96)).lerp(Vector((e * 1.42, .1, 4.75)), t) * (1 - h) + Vector((0, 1.75, 5.35)).lerp(Vector((e * 1.42, 1.5, 4.55)), t) * h
            decal(r, [tuple(P(t0, .52)), tuple(P(t0 + .14, .52)), tuple(P(t0 + .26, .95)), tuple(P(t0 + .12, .95))], .03, "yellow_w", n)
    # eyes: one big, one small, behind bars
    for x, y, rad, k in ((-.5, 2.2, .3, "glow_red"), (.52, 2.12, .2, "glow_amber")):
        c(r, rad, .5, (x, y, 4.42), "iron", 10, "z")
        c(r, rad * .76, .06, (x, y, 4.67), k, 10, "z")
        for i in (-1, 1):
            s(r, (x + i * rad * .35, y - rad, 4.745), (x + i * rad * .35, y + rad, 4.745), .04, "iron")
    # chimneys lean outwards like horns
    for e in (-1, 1):
        tube(r, [(e * .42, 2.6, 3.4), (e * .5, 3.1, 3.3), (e * .82, 3.66, 3.0)], .17, "rust_d", 7)
        c(r, .23, .2, (e * .8, 3.62, 3.02), "iron", 7, rot=(-16, 0, -e * 30))
        tube(r, [(e * .5, 2.6, 2.5), (e * .62, 3.0, 2.4), (e * .8, 3.3, 2.2)], .1, "steel_d", 6)
    # roof: hatch, searchlight, bolted plates, spikes
    bx(r, (1.3, .1, 1.5), (.05, 2.82, 1.2), "rust", rot_y=4)
    bx(r, (1.1, .1, 1.0), (-.1, 2.84, -.1), "steel_d", rot_y=-6)
    c(r, .45, .16, (0, 3.64, -2.7), "armor_d", 8)
    c(r, .33, .1, (0, 3.74, -2.7), "rust", 8)
    s(r, (.55, 3.55, -1.75), (.55, 3.8, -1.75), .08, "iron")
    c(r, .18, .3, (.55, 3.8, -1.7), "iron", 8, "z")
    c(r, .13, .05, (.55, 3.8, -1.54), "glow_white", 8, "z")
    # vision slits
    sheet_poly(r, [(-.75, 3.12, -1.27), (.75, 3.12, -1.27), (.68, 3.34, -1.36), (-.68, 3.34, -1.36)], .03, "iron", (0, .5, .8))
    for e in (-1, 1):
        decal(r, [(e * .1, 3.17, -1.285), (e * .62, 3.17, -1.285), (e * .6, 3.29, -1.34), (e * .1, 3.29, -1.34)], .045, "glow_red", (0, .5, .8))
        xw = 1.375
        for z in (-2.95, -2.05):
            plate(r, (e * xw, 2.35, z), .7, .3, "iron", "x", e, .07)
            decal(r, [(e * xw, 2.31, z - .27), (e * xw, 2.31, z + .27), (e * xw, 2.4, z + .27), (e * xw, 2.4, z - .27)], .085, "glow_red", (e, 0, 0))
        # patchwork
        patch_plate(r, e, 1.37, 1.72, 2.9 if e > 0 else 3.15, 1.5 if e > 0 else 1.15, .86, "rust", 4 * e, .055)
        if e > 0:
            patch_plate(r, e, 1.37, 1.6, 1.2, 1.25, 1.0, "steel_d", -5, .075, "steel_l")
            patch_plate(r, e, 1.38, 1.62, -.75, .8, .9, "bottle_d", 3, .06)
        patch_plate(r, e, 1.385, 1.7, -4.6, 1.4, .7, "yellow_w" if e < 0 else "rust", -3, .05, "iron")
        rivets(r, [((e * 1.4, 1.14, -5.3), (e * 1.4, 1.14, 3.9), 15, (e, .3, 0)), ((e * .8, 2.8, -.9), (e * .8, 2.8, 3.8), 9, (0, 1, 0)), ((e * .84, 3.6, -3.55), (e * .84, 3.6, -1.6), 5, (0, 1, 0))])
        bx(r, (.1, .1, 9.3), (e * 1.4, .98, -.75), "rust_d")
        for i in range(5):      # spikes along the tender
            z = -5.3 + i * .38
            c(r, .06, .5, (e * 1.05, 3.05, z), "steel_l", 4, r2=0, rot=(0, 0, -e * 24))
        bx(r, (.1, .3, 1.9), (e * .96, 2.9, -4.5), "rust_d", rot=(0, 0, e * 20))
    sign_x(r, "NEVER", -1.385, 1.42, .75, .44, "cream", -1, 1.35)
    heap(r, .95, .32, "coal coal_l soot", 5, 8, 3, (0, 2.88, -4.55), .8, .85)
    # wheels behind the plates
    for z in (3.3, 1.7, .1, -2.4, -4.4):
        for e in (-1, 1):
            c(r, .5, .14, (e * .78, .5, z), "steel_d", 9, "x")
        s(r, (-.8, .5, z), (.8, .5, z), .12, "iron")
    buffers(r, -5.5, -6.0, -1, beam="rust_d")
    point(r, "Light_Head", (-.5, 2.2, 5.0))
    point(r, "Light_Search", (.55, 3.8, -1.4))
    col(r, "Body", (3, 3.4, 11.2), (0, 1.7, -.2))


def sandbags(r, x0, x1, z, y=F, rows=2, seed=1, key="cloth cloth_d"):
    """A row of sacks along x."""
    g = random.Random(seed)
    ks = key.split()
    for k in range(rows):
        n = max(1, round((x1 - x0) / .56)) - k % 2
        for i in range(n):
            x = (x0 + x1) / 2 + (i - (n - 1) / 2) * .56
            b(r, (.55, .25, .34), (x, y + .085 + k * .21 + .022 * (i % 2), z + (-.03, 0, .03)[(i + k) % 3] + g.uniform(-.004, .004)), ks[(i + k) % len(ks)], bevel=0, rot_y=g.uniform(-7, 7), taper=.82)


@prop("Depot_Armored_Gun", (3, 4, 10), 2000, spins=(("Anim_Turret", "y"),))
def armored_gun(r):
    """Flat wagon with a gun tower. The tower turns freely over the parapet; crew stands in front of it and behind it."""
    hw, hl = 1.44, 4.7
    planks(r, -hw + .045, hw - .045, -hl + .09, hl - .09, 14, "armor_d plank_d soot_l", 6)
    underframe(r, hw, hl, "soot", beam="rust_d")
    for e in (-1, 1):
        # parapet of plates with a gap for the crew
        for z0, z1, k in ((-4.7, -2.75, "armor"), (-1.75, 1.75, "armor_d"), (2.75, 4.7, "armor")):
            n, mid = z1 - z0, (z0 + z1) / 2
            bx(r, (.1, .92, n), (e * (hw - .05), 1.32, mid), f"{k} armor_d rust", tone=lambda f, e=e: 2 if abs(f.normal.x) < .5 else (0 if f.normal.x * e > 0 else 1))
            rivets(r, [((e * hw, y, z0 + .1), (e * hw, y, z1 - .1), round(n / .4), (e, 0, 0)) for y in (1.02, 1.68)])
            col(r, "Wall", (.14, .85, n), (e * (hw - .05), F + .42, mid))
        plate(r, (e * hw, 1.35, .45 * e), 1.1, .56, "rust", "x", e, .035)
        streak(r, (e * hw, 1.75, -.9 * e), .5, .7, "rust_d", "x", e, .02)
        bx(r, (.05, .14, 9.3), (e * hw, .87, 0), "rust_d")
    for q in (-1, 1):
        bx(r, (2.7, .8, .1), (0, 1.33, q * (hl - .08)), "armor_d armor rust", tone=tone3)
        sandbags(r, -1.3, 1.3, q * (hl - .34), rows=3, seed=q + 9)
        col(r, "End", (2.7, .85, .5), (0, F + .42, q * (hl - .25)))
    # ring and tower
    c(r, 1.22, .72, (0, 1.3, 0), "armor_d armor", 10, r2=1.05, tone=lambda f: 1 if f.normal.y > .5 else 0)
    axle(c(r, .95, .3, (0, 1.75, 0), "iron", 10))
    rivets(r, [((math.cos(a) * 1.13, 1.32, math.sin(a) * 1.13), (math.cos(a) * 1.13 + .01, 1.32, math.sin(a) * 1.13), 1, (math.cos(a), .2, math.sin(a))) for a in [math.pi * (i + .5) / 5 for i in range(10)]])
    p = grp("Anim_Turret", r, (0, 1.88, 0))
    base = [(.62, 1.35), (1.12, .55), (1.12, -.85), (.6, -1.35), (-.6, -1.35), (-1.12, -.85), (-1.12, .55), (-.62, 1.35)]
    lo, hi = [(x, z) for x, z in base], [(x * .72, z * .74 - .08) for x, z in base]
    n = len(base)
    v = [(x, -.02, z) for x, z in lo] + [(x * 1.04, .5, z * 1.04) for x, z in lo] + [(x, 1.3, z) for x, z in hi]
    f = [[k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i] for k in (0, 1) for i in range(n)] + [list(range(n)), list(range(2 * n, 3 * n))]
    mesh(p, v, f, "armor_d armor armor_l rust", [0] * n + [1, 3, 1, 1, 0, 1, 1, 1] + [0, 2])
    # two barrels in a mantlet
    b(p, (1.0, .62, .5), (0, .72, 1.28), "armor_d armor_d armor", bevel=.05, rot=(-14, 0, 0))
    for e in (-1, 1):
        L = 2.2 if e < 0 else 1.85        # one barrel is not from the same gun
        c(p, .13 if e < 0 else .1, L, (e * .25, .82, 1.4 + L / 2), "steel_d" if e < 0 else "rust_d", 8, "z")
        c(p, .18, .32, (e * .25, .82, 1.4 + L - .1), "iron", 8, "z")
        c(p, .09, .04, (e * .25, .82, 1.4 + L + .065), "soot_d", 8, "z")
        c(p, .17, .3, (e * .25, .82, 1.62), "iron", 8, "z")
        rivets(p, [((e * 1.17, .5, -.8), (e * 1.17, .5, .5), 5, (e, .3, 0))])
        b(p, (.14, .5, 1.0), (e * 1.06, .78, -.2), "rust" if e > 0 else "steel_d", bevel=0, rot=(0, 0, e * 18))
    c(p, .36, .14, (-.3, 1.34, -.35), "armor_d", 8)
    c(p, .3, .08, (-.3, 1.43, -.35), "rust", 8)
    c(p, .15, .26, (.42, 1.44, .2), "iron", 8, "z")
    c(p, .11, .05, (.42, 1.44, .34), "glow_red", 8, "z")
    s(p, (.5, 1.25, -.7), (.5, 2.1, -.78), .04, "iron")
    decal(p, [(.5, 2.08, -.8), (.5, 1.78, -.78), (.5, 1.84, -1.25), (.5, 2.02, -1.3)], .012, "burg", (1, 0, 0))
    decal(p, [(.5, 2.08, -.8), (.5, 1.78, -.78), (.5, 1.84, -1.25), (.5, 2.02, -1.3)], .012, "burg", (-1, 0, 0))
    # ammunition
    b(r, (.5, .36, .8), (.95, F + .165, 2.2), "bottle_d bottle_d bottle", bevel=0, rot_y=4)
    b(r, (.5, .3, .7), (-.95, F + .135, -2.25), "yellow_w", bevel=0, rot_y=-6)
    point(r, "Point_Guard_A", (0, F, 3.2))
    point(r, "Point_Guard_B", (0, F, -3.2))
    point(p, "Light_Muzzle", (0, .82, 3.8))
    col(r, "Deck", (3, F, 9.6), (0, F / 2, 0))
    col(r, "Tower", (2.4, 2.4, 2.4), (0, F + 1.2, 0))


@prop("Depot_Armored_Vault", (3, 4, 10), 2500)
def armored_vault(r):
    """The strong room: a bank door as big as a man, rolled aside, and what they took behind it."""
    hw, hl = 1.4, 4.68
    planks(r, -hw + .07, hw - .07, -hl + .11, hl - .11, 9, "armor_d soot_l armor", 5)
    rg, _ = shell(r, hw, hl, 3.8, [(-1, .9, 3.2)], 0, "armor", "armor", "steel_d", "rust", "soot", line=0, col_h=2.2)
    # roof of three plates, folded
    o = [(1.44, 3.04), (1.44, 3.2), (.92, 3.74), (-.92, 3.74), (-1.44, 3.2), (-1.44, 3.04)]
    hull(rg, [(-hl - .02, o), (hl + .02, o)], "armor_d armor armor_l", lambda k, i: 0 if i in (0, 4, 5) or k != 0 else (2 if i == 2 else 1))
    for z, k, a in ((-3.2, "rust", 3), (-.4, "steel_d", -4), (2.6, "armor_d", 5)):
        bx(rg, (1.62, .07, 1.7), (0, 3.755, z), k, rot_y=a)
        rivets(rg, [((e * .7, 3.79, z - .7), (e * .7, 3.79, z + .7), 4, (0, 1, 0)) for e in (-1, 1)], "steel_l")
    for i in range(6):
        for e in (-1, 1):
            c(rg, .06, .5, (e * 1.12, 3.68, -4.1 + i * 1.64), "steel_l", 4, r2=0, rot=(0, 0, -e * 35))
    c(rg, .3, .3, (.0, 3.85, 1.1), "iron", 8)
    for sg in (-1, 1):
        for z in (-4.45, -2.3, -.95, 2.75, 4.45) if sg < 0 else (-4.45, -2.2, 0, 2.2, 4.45):
            bx(r, (.12, CUT - .84, .2), (sg * hw, (CUT + .84) / 2 - .01, z), "armor_d")
            bx(rg, (.09, .88, .18), (sg * (hw - .02), 2.62, z), "armor_d")
            rivets(r, [((sg * (hw + .045), .98, z), (sg * (hw + .045), 2.05, z), 4, (sg, 0, 0))])
        if sg > 0:
            patch_plate(r, 1, hw, 1.5, 1.1, 1.5, .8, "rust", 4)
            patch_plate(r, 1, hw, 1.45, -3.3, 1.3, .8, "yellow_w", -5, .05, "iron")
            sign_x(rg, "NEVER", hw - .013, 2.4, 1.1, .3, "cream", 1, 1.3)
    # the round door hangs beside the opening
    dz, dy = -2.05, 2.02
    c(r, .98, .1, (-1.425, dy, dz), "steel_d steel brass", 16, "x", tone=lambda f: 1 if abs(f.normal.y) > .9 else 2)
    hoop(r, .78, .045, (-1.468, dy, dz), "brass", 14, 4, "x")
    c(r, .2, .1, (-1.455, dy, dz), "brass", 8, "x")
    for i in range(5):
        a = 2 * math.pi * i / 5 + .3
        s(r, (-1.46, dy + math.cos(a) * .16, dz + math.sin(a) * .16), (-1.46, dy + math.cos(a) * .5, dz + math.sin(a) * .5), .05, "brass_l")
    bx(r, (.1, .1, 5.0), (-hw - .02, .93, -.7), "iron")
    # lock boxes along the far wall
    X = 1.0
    bx(r, (.6, 1.5, 4.4), (X + .02, F + .74, -.2), "steel_d armor_d steel", tone=tone3)
    g = random.Random(3)
    for i in range(8):
        for k in range(3):
            z, y = -2.06 + i * .53, F + .3 + k * .47
            if g.random() < .16:       # forced open
                decal(r, [(X - .28, y - .18, z - .22), (X - .28, y - .18, z + .22), (X - .28, y + .18, z + .22), (X - .28, y + .18, z - .22)], .014, "soot_d", (-1, 0, 0))
                bx(r, (.28, .34, .03), (X - .4, y, z - .22), "brass_d")
            else:
                decal(r, [(X - .28, y - .18, z - .22), (X - .28, y - .18, z + .22), (X - .28, y + .18, z + .22), (X - .28, y + .18, z - .22)], .014, "brass" if (i + k) % 3 else "brass_l", (-1, 0, 0))
    # bullion, sacks, crates at the ends
    for q, z in ((0, -3.9), (1, -3.45)):
        bx(r, (.9, .1, .36), (.72, F + .035, z), "wood_d")
        for k in range(3):
            n = 3 - k
            for i in range(n):
                b(r, (.26, .13, .34), (.72 + (i - (n - 1) / 2) * .3, F + .135 + k * .115, z), "brass brass brass_l", bevel=0, taper=.8)
    for x, z, a in ((-.85, -4.1, 10), (-.3, -4.2, -14), (-.6, -3.72, 40)):
        b(r, (.46, .5, .38), (x, F + .24, z), "cloth" if a > 0 else "cloth_d", bevel=.05, rot_y=a, taper=.6)
    b(r, (1.0, .7, .7), (.75, F + .335, 3.9), "bottle_d bottle_d bottle", bevel=0, rot_y=3)
    b(r, (.7, .5, .6), (.8, F + .92, 3.9), "burg_d burg_d burg", bevel=0, rot_y=-9)
    bx(r, (.72, .54, .07), (.8, F + .92, 3.9), "brass_d", rot_y=-9)
    heap(r, .42, .12, "brass brass_l brass_d", 3, 8, 2, (.25, F - .01, 2.6), 1, 1)
    underframe(r, hw, hl - .04, "soot", beam="rust_d")
    bx(rg, (.5, .08, .16), (0, 3.02, 0), "iron")
    bx(rg, (.36, .06, .1), (0, 2.96, 0), "glow_amber")
    point(r, "Light_0", (0, 2.7, .6))
    point(r, "Point_Loot", (-.3, F, -1.2))
    point(r, "Point_Loot_B", (-.35, F, 3.3))
    col(r, "Boxes", (.6, 1.6, 4.4), (X, F + .8, -.2))
    col(r, "Load", (2.4, .9, 1.2), (0, F + .45, -4.0))
    col(r, "Crates", (1.1, 1.2, .8), (.75, F + .6, 3.9))


# ================================================================ Nordstern: the stranded luxury train, wide enough to live in

NW, NL = 2.13, 6.72     # half width and half length of a car
NT = .14                # wall
NX = NW - NT            # inner face of the wall
SIDE_Z = -4.6           # the door on the -x side


def moss(r, secs, spots, seed=1):
    """Moss and leaves on a roof, small scattered tufts. secs: sections of the hull, spots: (x, z, radius)."""
    g = random.Random(seed)

    def top(x, z):
        return max(on(secs, z, u / 8)[1] for u in range(0, 8 * (len(secs[0][1]) - 1)) if abs(on(secs, z, u / 8)[0] - x) < .1)
    for x, z, rad in spots:
        n = Vector((top(x - .3, z) - top(x + .3, z), .6, 0)).normalized()
        o = Vector((x, max(top(x, z), (top(x - .3, z) + top(x + .3, z)) / 2), z))
        for k in range(6):
            q = rad * (.42 if k == 0 else g.uniform(.12, .26))
            dx, dz = (0, 0) if k == 0 else (g.uniform(-.6, .6) * rad, g.uniform(-1.6, 1.6) * rad)
            pts = []
            for i in range(6):
                a = 2 * math.pi * i / 6
                w = q * g.uniform(.65, 1.15)
                px = dx + math.cos(a) * w
                pts.append((o.x + px, o.y - px * n.x / n.y, z + dz + math.sin(a) * w * 1.3))
            decal(r, pts, .024 + .011 * k, ("green_w", "bottle_d", "moss_d", "bottle", "straw_d", "green_w")[k], n)


def nordstern_car(r, floor_keys, inner="wood", along="z", boards=9, side=True):
    """Body of a Nordstern car: midnight blue under a brass line, cream above, a brass star on the roof."""
    planks(r, -NW + .03, NW - .03, -NL + .1, NL - .1, boards, floor_keys, 5, along=along)
    rg, walls = shell(r, NW, NL, 4.12, [(-1, SIDE_Z, 1.7)] if side else [], 1.7, "night", "cream", inner, "brass", "soot", t=NT, line=1.72)
    secs = vault(rg, NW, NL, 4.12, "night_d night night_l brass", lambda k, i: 3 if i in (0, 9) and k == 1 else (0 if i in (0, 9, 10) else (2 if i in (4, 5) else 1)), p=2.5, lip=.05)
    zs = [-NL + .02, -NL + .5, NL - .5, NL - .02]
    trim(rg, secs, zs, 3.0, .055, "brass")
    for sg in (-1, 1):
        x = sg * (NW - .013)
        for i in range(7):
            z = -4.65 + i * 1.55
            if side and sg < 0 and i == 0:
                continue
            pane(rg, (x, 2.62, z), 1.06, .7, "glass" if (i * 3 + sg) % 5 else "glow_amber", "x", sg, "brass", .06, .16)
        for z0, z1 in walls[sg]:
            sheet_poly(r, [(sg * NW, 1.0, z0 + .04), (sg * NW, 1.0, z1 - .04), (sg * NW, 1.06, z1 - .04), (sg * NW, 1.06, z0 + .04)], .025, "brass", (sg, 0, 0))
    star(rg, (0, 4.11, 0), 1.25, h=.07, short=.55)
    for z in (-5.1, -3.0, 3.0, 5.1):
        b(rg, (.6, .16, .9), (0, 4.1, z), "night_d night night_l", bevel=0)
    for q in (-1, 1):
        for e in (-1, 1):       # frame of the end door
            bx(r, (.1, 1.26, .11), (e * .885, F + .55, q * (NL + .005)), "brass")
            bx(rg, (.09, .96, .09), (e * .885, 2.6, q * NL), "brass")
        bx(rg, (1.7, .12, .1), (0, 3.04, q * NL), "brass")
        bx(r, (1.9, .11, .26), (0, .925, q * (NL + .05)), "steel_d")
        buffers(r, q * (NL - .02), q * 7.0, q, beam="soot", x=1.1, w=3.4)
        bogie(r, q * 4.4, 2.2, .46, frame=False)
    bx(r, (1.8, .3, 4.4), (0, .52, 0), "soot")
    for sg in (-1, 1):
        sign_x(r, "NORDSTERN", sg * NW, 1.17, .4 * sg, .24, "brass_l", sg, 1.75)
    if side:
        for e in (-1, 1):
            s(r, (-NW - .02, 1.3, SIDE_Z + e * .95), (-NW - .02, 2.04, SIDE_Z + e * .95), .05, "brass_l")
    return rg, secs


def low(r, size, at, key, rot_y=0.0, bevel=0, sink=.015, **k):
    """Box that stands on the car floor, at = (x, z) or (x, height, z). sink: how deep it sits in what is below."""
    x, y, z = at if len(at) == 3 else (at[0], 0, at[1])
    return b(r, size, (x, F + y + size[1] / 2 - sink, z), key, bevel=bevel, rot_y=rot_y, **k)


def carpet(r, x0, x1, z0, z1, key="burg", rim="brass_d", lift=.012):
    rect(r, x0, x1, z0, z1, rim, lift=lift)
    rect(r, x0 + .08, x1 - .08, z0 + .08, z1 - .08, key, lift=lift + .011)


def chair(r, x, z, turn, key="velvet", key_d="velvet_d", w=.52):
    """Low dining chair with a brass rail over its back."""
    g = grp("Chair", r, (x, F, z), rot_y=turn)
    bx(g, (w, .44, .48), (0, .195, 0), f"{key_d} {key_d} {key}")
    bx(g, (w - .02, .5, .1), (0, .62, -.22), f"{key} {key_d} brass")
    return g


def armchair(r, x, z, turn, key="bottle", key_d="bottle_d", key_l="bottle_l", w=.86):
    g = grp("Armchair", r, (x, F, z), rot_y=turn)
    bx(g, (w, .4, .72), (0, .185, .02), f"{key_d} {key_d} {key}")
    bx(g, (w - .02, .82, .2), (0, .37, -.3), f"{key_d} {key} {key_l}")
    for e in (-1, 1):
        bx(g, (.16, .6, .7), (e * (w / 2 - .07), .273, .0), f"{key_d} {key} {key_l}")
    return g


@prop("Nordstern_Loco", (4.4, 4.2, 14), 5000)
def nordstern_loco(r):
    """The engine with the star on its bow. The driver's cab behind the boiler can be entered."""
    CAB = -2.2
    # ---- long bonnet
    def S(z, hw, y0, ys, yt, p=2.3):
        return (z, sec(hw, y0, ys, yt, 8, p, hw * .97, (1.62, 1.72) if y0 < 1.6 else (y0 + .02, y0 + .04)))
    A = [S(6.7, .95, 1.0, 1.95, 2.75), S(6.35, 1.5, .8, 2.0, 3.15), S(5.5, 1.92, .66, 2.1, 3.5), S(4.2, 2.1, .6, 2.2, 3.7), S(-1.75, 2.1, .6, 2.2, 3.76)]

    def tone(k, i):
        if i in (0, 13):
            return 0
        if i in (1, 12):
            return 4
        if i in (2, 11):
            return 1
        return 3 if i in (3, 10, 14) else (2 if i in (6, 7) else 1)
    hull(r, A, "night_d night night_l night brass", tone)
    zs = [6.62, 6.35, 5.5, 4.2, -1.7]
    trim(r, A, zs, 5.0, .055, "brass")
    trim(r, A, zs[:-1] + [1.6], 3.6, .05, "brass")
    # the star, a sun of brass rays around the lamp
    star(r, (0, 2.02, 6.69), 1.12, axis="z", h=.16, short=.62, inner=.3)
    headlight(r, (0, 2.02, 7.0), .3, "glass_l", "brass", 12, .36)
    # bow: grille and plough
    for i in range(-3, 4):
        s(r, (i * .2, 1.0 + abs(i) * .02, 6.72 - abs(i) * .04), (i * .3, .5, 6.62 - abs(i) * .09), .08, "brass")
    extr(r, [(-1.75, 5.6), (1.75, 5.6), (1.2, 6.35), (.4, 6.66), (-.4, 6.66), (-1.2, 6.35)], .16, .95, "soot")
    for e in (-1, 1):
        c(r, .19, .3, (e * 1.12, 1.42, 6.42), "brass", 8, "z")
        c(r, .14, .08, (e * 1.12, 1.42, 6.56), "glass_l", 8, "z")
        s(r, (e * 1.1, .74, 6.2), (e * 1.1, .74, 6.98), .14, "steel_d")
        c(r, .2, .07, (e * 1.1, .74, 6.955), "soot", 8, "z")
    # fins on the back of the bonnet: three brass ridges and the chimney
    for x, h, z1 in ((0, .3, 5.4), (-.5, .16, 4.4), (.5, .16, 4.4)):
        prism(r, [(z1, 3.45 if x == 0 else 3.5), (z1 - 1.0, 3.72 + h - (0 if x == 0 else .06)), (-1.4, 3.9 - abs(x) * .16), (-1.4, 3.5), (z1 - .6, 3.4)], .04, (x, 0, 0), "brass_d brass brass_l", tone=lambda f: 2 if abs(f.normal.x) < .5 else 1)
    for e in (-1, 1):
        c(r, .34, .3, (e * .95, 3.6, 2.6), "brass", 8, r2=.28)
        c(r, .2, .04, (e * .95, 3.75, 2.6), "soot_d", 8)
        for i in range(4):      # louvres
            bx(r, (.07, .07, 1.7), (e * 2.09, 1.95 + i * .13, 1.0), "night_d")
        for z in (3.1, -1.0):
            c(r, .36, .08, (e * 2.09, 2.2, z), "brass", 10, "x")
            c(r, .27, .08, (e * 2.105, 2.2, z), "glass", 10, "x")
        star(r, (e * 2.06, 1.16, 1.0), .4, axis="x", sg=e, h=.09)
        bx(r, (.16, .1, 6.6), (e * 1.98, .72, 1.2), "brass_d")
    # it stands here for years: rust under the lamps, moss on the back
    for e, z in ((-1, 3.75), (1, -.2), (1, 4.0)):
        streak(r, (e * 2.1, 1.6, z), .5, .7, "rust", "x", e, .02)
    moss(r, A, [(-1.3, .9, .6), (1.35, 3.6, .5), (1.25, -.4, .65), (-1.4, 3.7, .4)], 3)
    # ---- cab: floor, walls, roof that fades
    z0, z1 = -NL, CAB + .5
    planks(r, -NW + .03, NW - .03, z0 + .1, z1, 7, "soot_l steel_d soot", 3)
    rg = group(r, "Deco_Roof")
    prismz(r, [(NW - .05, .93), (NW - .05, .7), (NW - .5, .5), (-NW + .5, .5), (-NW + .05, .7), (-NW + .05, .93)], z0 + .06, 1.6, "soot")
    door = (-4.35, 1.7)
    for sg in (-1, 1):
        parts = ([(z0, door[0] - door[1] / 2), (door[0] + door[1] / 2, CAB + .52)] if sg < 0 else [(z0, CAB + .52)])

        def tn(f, sg=sg):
            return 2 if abs(f.normal.x) < .5 else (0 if f.normal.x * sg > 0 else 1)
        for a, d in parts:
            n, mid = d - a, (a + d) / 2
            bx(r, (NT, CUT - .86, n), (sg * (NW - NT / 2), (CUT + .86) / 2, mid), "night wood brass", tone=tn)
            bx(rg, (NT - .026, CEIL - CUT + .16, n - .024), (sg * (NW - NT / 2), (CEIL + CUT) / 2 + .03, mid), "cream wood brass", tone=tn)
            sheet_poly(r, [(sg * NW, 1.66, a + .03), (sg * NW, 1.66, d - .03), (sg * NW, 1.72, d - .03), (sg * NW, 1.72, a + .03)], .025, "brass", (sg, 0, 0))
            col(r, "Wall", (NT, 2.1, n), (sg * (NW - NT / 2), F + 1.05, mid))
        for z in ((-2.75, -6.0) if sg < 0 else (-2.75, -4.35, -5.95)):
            pane(rg, (sg * (NW - .013), 2.66, z), .9, .72, "glass", "x", sg, "brass", .06, .14)
        for a0, a1 in ((.85, NX + .04),):
            zf = z0 + .02 + NT / 2
            bx(r, (a1 - a0, CUT - .9, NT), (sg * (a0 + a1) / 2, (CUT + .86) / 2, zf), "night wood brass", tone=lambda f: 2 if abs(f.normal.z) < .5 else (0 if f.normal.z < 0 else 1))
            bx(rg, (a1 - a0 - .024, CEIL - CUT + .14, NT - .026), (sg * (a0 + a1) / 2, (CEIL + CUT) / 2 + .03, zf), "cream wood brass", tone=lambda f: 2 if abs(f.normal.z) < .5 else (0 if f.normal.z < 0 else 1))
            col(r, "End", (a1 - a0, 2.1, NT), (sg * (a0 + a1) / 2, F + 1.05, zf))
        bx(r, (.1, 1.26, .11), (sg * .885, F + .55, z0 - .005), "brass")
    R0 = [(z0 - .02, sec(NW * .86, 3.04, 3.12, 3.7, 8, 2.5)), (z0 + .5, sec(NW + .05, 3.04, 3.16, 4.12, 8, 2.5)), (CAB + .1, sec(NW + .05, 3.04, 3.16, 4.12, 8, 2.5)),
          (CAB + .78, sec(NW - .02, 3.04, 3.1, 3.7, 8, 2.5))]
    hull(rg, R0, "night_d night night_l", lambda k, i: 0 if i in (0, 9, 8, 1) or k == 2 else (2 if i in (4, 5) else 1))
    windscreen(rg, R0[2], R0[3], range(2, 8), "glass_l")
    trim(rg, R0, [z0, z0 + .5, CAB + .1], 3.0, .055, "brass")
    star(rg, (0, 4.11, -4.4), 1.05, h=.07, short=.55)
    # boiler back: gauges, fire door, levers; two seats
    bx(r, (3.94, 2.2, .5), (0, 2.05, CAB + .32), "soot soot soot_l", tone=tone3)
    zf = CAB + .07
    c(r, .42, .1, (0, F + .62, zf), "iron", 10, "z")
    c(r, .27, .12, (0, F + .62, zf - .01), "rust", 8, "z")
    for x, y, rad in ((-.8, 1.45, .2), (-.32, 1.62, .15), (.25, 1.62, .15), (.72, 1.45, .2), (1.2, 1.55, .12)):
        c(r, rad, .1, (x, F + y, zf), "brass", 8, "z")
        c(r, rad * .74, .1, (x, F + y, zf - .014), "cream_l", 8, "z")
    for x, a in ((-1.25, .3), (-1.02, .16), (1.45, .24)):
        s(r, (x, F + .55, zf + .02), (x, F + 1.0, zf - a), .05, "brass_l")
        c(r, .06, .08, (x, F + 1.02, zf - a - .01), "burg", 6)
    for x in (-1.45, 1.45):
        chair(r, x, -2.95, 0, "leather", "leather_d")
    low(r, (.6, .75, 1.5), (1.66, -5.6), "leather_d leather_d leather")
    heap(r, .55, .3, "coal coal_l soot", 4, 8, 2, (1.35, F - .01, -4.2), .9, 1.2)
    s(r, (.75, F - .01, -4.4), (1.2, F + .25, -4.1), .05, "wood_l")
    # below
    for z in (4.4, 2.6, .8, -1.0, -4.6):
        for e in (-1, 1):
            c(r, .5, .14, (e * .78, .5, z), "steel_d", 10, "x")
        s(r, (-.8, .5, z), (.8, .5, z), .14, "iron")
        bx(r, (1.2, .6, .4), (0, .76, z), "soot")
    bx(r, (1.9, .11, .26), (0, .925, z0 - .05), "steel_d")
    buffers(r, z0 + .02, -7.0, -1, beam="soot", x=1.1, w=3.4)
    point(r, "Light_Cab", (0, 2.8, -4.2))
    point(r, "Point_Loot", (.2, F, -6.0))
    col(r, "Boiler", (4.2, 3.5, 8.6), (0, 1.75, 2.45))
    col(r, "Deck", (4.26, F, 4.9), (0, F / 2, -4.3))
    col(r, "Locker", (.6, .8, 1.5), (1.66, F + .4, -5.6))


@prop("Nordstern_Salon", (4.4, 4.2, 14), 5000)
def nordstern_salon(r):
    """Bar and piano. The brass star lies in the floor, too."""
    rg, secs = nordstern_car(r, "wood wood_d plank", "wood")
    # ---- star in the floor
    q = [(math.sin(math.pi * i / 8) * 1.2, -1.1 + math.cos(math.pi * i / 8) * 1.2) for i in range(16)]
    flat_poly(r, [(x - .25, z) for x, z in q], "night", lift=.012)
    star(r, (-.25, F + .036, -1.1), 1.08, "brass_d brass_l", h=.014, short=.62, inner=.3)["held"] = True
    carpet(r, -.85, .75, -6.3, -2.6, "burg")
    carpet(r, -.85, .1, .5, 6.3, "burg")
    # ---- bar along +x: counter with a brass rail, shelves with bottles, stools
    low(r, (.5, 1.02, 4.3), (.98, 3.35), "wood_d wood_d wood", bevel=0)
    bx(r, (.66, .07, 4.44), (.96, F + 1.03, 3.35), "cream_l")
    for z in (1.6, 2.5, 3.35, 4.2, 5.1):
        bx(r, (.05, .7, .1), (.725, F + .56, z), "brass")
    s(r, (.62, F + .2, 1.3), (.62, F + .2, 5.4), .06, "brass_l")
    for z in (2.0, 4.7):
        s(r, (.6, F + .2, z), (.76, F + .2, z), .05, "brass")
    low(r, (.36, 1.2, 4.0), (1.84, 3.35), "wood_d wood wood_l", tone=tone3)
    decal(r, [(1.66, F + .5, 1.5), (1.66, F + .5, 5.2), (1.66, F + 1.1, 5.2), (1.66, F + 1.1, 1.5)], .014, "glass_l", (-1, 0, 0))
    g = random.Random(6)
    for i in range(11):
        z = 1.55 + i * .35
        if g.random() < .85:
            k = g.choice(("bottle_l", "brass", "burg_l", "glass_l", "green_w"))
            c(r, .065, .3, (1.8, F + 1.32, z), k, 5, r2=.045)
    for z in (1.9, 2.3, 4.55):
        c(r, .05, .14, (.95 + (z % .3), F + 1.12, z), "glass_l", 5, r2=.07)
    c(r, .11, .3, (1.05, F + 1.2, 5.0), "brass", 6, r2=.14)
    lamp(r, 1.0, F + 1.06, 1.45, h=.42, rad=.17)
    for z in (1.75, 2.65, 3.55, 4.95):
        t = z == 4.95
        if t:       # one lies on the floor
            c(r, .2, .12, (.35, F + .2, z), "velvet", 8, rot=(80, 20, 0))
            s(r, (.35, F + .2, z), (.2, F + .12, z - .6), .07, "brass")
            c(r, .17, .05, (.2, F + .15, z - .6), "brass_d", 8, rot=(80, 20, 0))
        else:
            c(r, .2, .12, (.36, F + .74, z), "velvet_d velvet_d velvet", 8, tone=tone3)
            s(r, (.36, F, z), (.36, F + .7, z), .07, "brass")
            c(r, .17, .05, (.36, F + .015, z), "brass_d", 8)
    # ---- grand piano in front of the +x wall
    px, pz = 1.28, -3.2
    prof = [(-.66, -.78), (.66, -.78), (.66, .95), (.42, 1.2), (.1, 1.12), (-.12, .62), (-.45, .3), (-.66, .1)]
    P = [(px + x, pz + z) for x, z in prof]
    extr(r, P, F + .62, F + .96, "soot_d")
    flat_poly(r, [(px + x * .9, pz + z * .92 + .06) for x, z in prof], "brass_d", F + .96, .012)
    # lid, open towards the room
    lid = [(px + .64, F + .98, pz - .5), (px + .64, F + .98, pz + .95), (px + .3, F + 1.36, pz + 1.12), (px - .02, F + 1.62, pz + .7), (px - .3, F + 1.86, pz + .22), (px - .34, F + 1.9, pz - .5)]
    nl = (Vector(lid[1]) - Vector(lid[0])).cross(Vector(lid[5]) - Vector(lid[0])).normalized()
    sheet_poly(r, lid, .05, "soot soot soot_l", tuple(nl if nl.y > 0 else -nl), True)
    s(r, (px - .15, F + .9, pz + .1), (px - .2, F + 1.76, pz + .1), .05, "brass")
    bx(r, (1.24, .14, .3), (px, F + .67, pz - .9), "soot_d")
    decal(r, [(px - .56, F + .74, pz - 1.03), (px + .56, F + .74, pz - 1.03), (px + .56, F + .74, pz - .8), (px - .56, F + .74, pz - .8)], .013, "cream_l", (0, 1, 0))
    for i in range(9):
        x = px - .48 + i * .12
        if i not in (2, 6):
            decal(r, [(x - .02, F + .74, pz - .93), (x + .02, F + .74, pz - .93), (x + .02, F + .74, pz - .8), (x - .02, F + .74, pz - .8)], .026, "soot_d", (0, 1, 0))
    for x, z in ((-.54, -.62), (.54, -.62), (.3, .9)):
        s(r, (px + x, F - .01, pz + z), (px + x, F + .64, pz + z), .11, "soot_d")
    low(r, (.8, .46, .34), (px - .02, pz - 1.42), "leather_d leather_d velvet", tone=tone3)
    # ---- sofa and armchairs on the -x side
    for z0 in (3.2,):
        low(r, (.78, .44, 2.6), (-1.615, z0), "bottle_d bottle_d bottle", tone=tone3)
        low(r, (.22, .92, 2.62), (-1.86, z0), "bottle_d bottle bottle_l", tone=tone3, sink=.03)
        for e in (-1, 1):
            low(r, (.78, .64, .2), (-1.585, z0 + e * 1.36), "bottle_d bottle bottle_l", tone=tone3, sink=.045)
        for z in (-.62, .55):
            bx(r, (.16, .36, .4), (-1.64, F + .62, z0 + z), "brass_d" if z > 0 else "burg_l", rot=(0, 12, 14))
    armchair(r, -1.42, .62, 125)
    armchair(r, -1.42, -2.55, 60)
    c(r, .34, .05, (-1.5, F + .52, -.95), "brass brass_d", 10)
    s(r, (-1.5, F, -.95), (-1.5, F + .5, -.95), .1, "brass_d")
    lamp(r, -1.5, F + .54, -.95, h=.4, rad=.17)
    # palm in a brass pot
    c(r, .24, .42, (-1.62, F + .2, 5.75), "brass_d", 8, r2=.3)
    for i in range(7):
        a = 2 * math.pi * i / 7
        d, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * .09
        o = Vector((-1.62, F + .38, 5.75))
        L = .3 if d.x < -.3 or d.z > .5 else .5
        mid, tip = o + d * L * .55 + Vector((0, .62, 0)), o + d * L + Vector((0, .42, 0))
        mesh(r, [tuple(o), tuple(mid - w), tuple(mid + w), tuple(tip), tuple(mid + Vector((0, -.06, 0)))], [[0, 1, 2], [1, 3, 2], [0, 4, 1], [0, 2, 4], [1, 4, 3], [2, 3, 4]], "green_w green_d", [0, 0, 1, 1, 1, 1])
    # gramophone cupboard by the end door, sheets on the floor
    low(r, (.62, .8, .8), (1.62, -5.9), "wood_d wood wood_l", tone=tone3)
    c(r, .06, .34, (1.62, F + .95, -5.9), "brass_d", 6)
    c(r, .1, .42, (1.5, F + 1.2, -5.78), "brass_l brass", 8, r2=.32, rot=(28, 0, 34), tone=lambda f: 1)
    for x, z, a in ((.35, -4.75, .3), (-.1, -5.15, 1.1), (.55, -5.35, 2.0)):
        d, e = Vector((math.cos(a), 0, math.sin(a))) * .15, Vector((-math.sin(a), 0, math.cos(a))) * .1
        flat_poly(r, [((d * i + e * k).x + x, (d * i + e * k).z + z) for i, k in ((-1, -1), (1, -1), (1, 1), (-1, 1))], "paper", lift=.035)
    moss(rg, secs, [(-1.05, 2.4, .6), (1.15, -2.6, .75), (-.9, -5.4, .4)], 5)
    for i, z in enumerate((-3.6, 0, 3.6)):
        point(r, f"Light_{i}", (0, 2.9, z))
    point(r, "Point_Loot", (.2, F, 5.95))
    point(r, "Point_Loot_B", (-1.4, F, -6.0))
    col(r, "Bar", (.66, 1.1, 4.44), (.96, F + .55, 3.35))
    col(r, "Shelf", (.34, 1.5, 4.0), (1.83, F + .75, 3.35))
    col(r, "Piano", (1.34, 1.2, 2.3), (px, F + .6, pz + .02))
    col(r, "Sofa", (.8, .9, 2.9), (-1.6, F + .45, 3.2))
    col(r, "Armchair", (.9, .85, .9), (-1.45, F + .42, .62))
    col(r, "Armchair", (.9, .85, .9), (-1.45, F + .42, -2.55))
    col(r, "Table", (.6, .6, .6), (-1.5, F + .3, -.95))
    col(r, "Cupboard", (.62, 1.0, .8), (1.62, F + .5, -5.9))


def laid_table(r, x, z, w=.86, d=.8, sg=1, seed=0, lit=True):
    """Table with a cloth to the floor, two covers, a lamp. sg: the wall it stands at."""
    low(r, (w, .74, d), (x, z), "linen cream_d cream_l", tone=lambda f: 2 if f.normal.y > .5 else (0 if abs(f.normal.x) > .5 else 1), taper=.93)
    top = F + .725
    g = random.Random(seed)
    for e in (-1, 1):
        px, pz = x - sg * .08 + g.uniform(-.05, .05), z + e * .23
        c(r, .13, .03, (px, top + .008, pz), "brass_l", 8, r2=.15)
        c(r, .1, .03, (px, top + .018, pz), "cream_l", 8)
        c(r, .035, .15, (px - sg * .22, top + .07, pz - e * .06), "glass_l", 5, r2=.055)
    if lit:
        lamp(r, x + sg * .28, top + .0, z, h=.36, rad=.14)
    else:
        c(r, .05, .32, (x + sg * .26, top + .15, z), "bottle_d", 5, r2=.03)


@prop("Nordstern_Dining", (4.4, 4.2, 14), 5000)
def nordstern_dining(r):
    """Tables still laid. On one of them somebody ate on."""
    rg, secs = nordstern_car(r, "wood_d plank_d wood", "burg_d")
    carpet(r, -.72, .72, -6.35, 6.35, "bottle")
    for i in range(6):
        z = -5.0 + i * 2.0
        flat_poly(r, [(0, z - .3), (.22, z), (0, z + .3), (-.22, z)], "brass_d", lift=.034)
    k = 0
    for sg in (-1, 1):
        for z in (-2.35, -.35, 1.65, 3.65) if sg < 0 else (-1.1, .95, 3.0, 5.05):
            k += 1
            x = sg * 1.5
            if (sg, z) == (-1, 1.65):        # overturned
                g = grp("Fallen", r, (-1.42, F + .33, z + .1), rot=(0, 24, 84))
                b(g, (.86, .72, .8), (0, 0, 0), "linen cream_d cream_l", bevel=0, taper=.93, tone=lambda f: 2 if f.normal.y > .5 else (0 if abs(f.normal.x) > .5 else 1))
                for px, pz in ((-.62, z - .55), (-.42, z + .62), (-.5, z + 1.4)):
                    c(r, .15, .06, (px, F + .005, pz), "cream_l", 8)
                chair(r, -1.55, z - .68, -9)
                gg = grp("Down", r, (-.95, F + .27, z + 1.02), rot=(92, 30, 0))
                bx(gg, (.52, .44, .48), (0, .0, 0), "velvet_d velvet_d velvet")
                bx(gg, (.5, .5, .1), (0, .42, -.22), "velvet velvet_d brass")
                continue
            laid_table(r, x, z, sg=sg, seed=k, lit=k % 3 != 0)
            chair(r, x - sg * .06, z - .66, 0 if k != 3 else -10)
            chair(r, x - sg * .06, z + .66, 180 if k != 6 else 168)
    # the one meal: dish cover, candles, a bottle in ice
    c(r, .16, .13, (1.42, F + .8, .74), "brass_l", 8, r2=.05)
    c(r, .13, .26, (-1.12, F + .845, 3.65), "steel_l", 8, r2=.16)
    s(r, (-1.12, F + .92, 3.65), (-1.05, F + 1.2, 3.62), .08, "bottle_l")
    # ---- galley at the back on +x: stove, sink, copper
    low(r, (.72, .92, 3.2), (1.64, -4.6), "steel_d steel_d steel_l", tone=tone3)
    bx(r, (.05, .1, 3.1), (1.265, F + .84, -4.6), "brass")
    for z in (-5.7, -4.6, -3.5):
        decal(r, [(1.28, F + .14, z - .42), (1.28, F + .14, z + .42), (1.28, F + .7, z + .42), (1.28, F + .7, z - .42)], .012, "soot", (-1, 0, 0))
    for z in (-5.45, -4.95):
        c(r, .2, .03, (1.6, F + .912, z), "soot_d", 8)
    c(r, .19, .26, (1.6, F + 1.04, -5.45), "brass", 8)
    c(r, .16, .14, (1.6, F + .98, -4.95), "rust_l", 8)
    s(r, (1.45, F + 1.02, -4.95), (1.1, F + 1.05, -4.85), .05, "iron")
    for i in range(3):
        c(r, .14 - i * .012, .055, (1.55, F + .915 + i * .04, -3.45), "cream_l", 8)
    low(r, (.5, .5, .5), (1.72, .88, -4.05), "wood wood_d wood_l", tone=tone3)
    low(r, (.6, 1.12, .1), (1.7, -2.93), "wood_d wood wood_l", tone=tone3)
    # trolley left in the aisle by the door
    low(r, (.5, .06, .8), (-1.62, .72, -6.1), "brass")
    low(r, (.5, .06, .8), (-1.62, .25, -6.1), "brass_d")
    for x in (-1.83, -1.41):
        for z in (-6.44, -5.76):
            s(r, (x, F - .01, z), (x, F + .8, z), .05, "brass_l")
    c(r, .16, .14, (-1.62, F + .82, -6.25), "cream_l", 8, r2=.06)
    c(r, .05, .3, (-1.68, F + .9, -5.9), "burg_l", 5, r2=.03)
    moss(rg, secs, [(-1.1, -2.2, .75), (1.0, 2.9, .55), (.9, -4.4, .4)], 8)
    for i, z in enumerate((-3.6, 0, 3.6)):
        point(r, f"Light_{i}", (0, 2.9, z))
    point(r, "Point_Loot", (1.45, F, 6.15))
    point(r, "Point_Loot_B", (-1.45, F, 5.6))
    col(r, "Galley", (.74, 1.2, 3.4), (1.62, F + .6, -4.55))
    for z in (-2.35, -.35, 1.65, 3.65):
        col(r, "Table", (.9, .8, .84), (-1.52, F + .4, z))
    for z in (-1.1, .95, 3.0, 5.05):
        col(r, "Table", (.9, .8, .84), (1.52, F + .4, z))
    col(r, "Trolley", (.5, .9, .8), (-1.62, F + .45, -6.1))


@prop("Nordstern_Sleeper", (4.4, 4.2, 14), 5000)
def nordstern_sleeper(r):
    """Corridor on the -x side, three compartments and the washroom behind it."""
    rg, secs = nordstern_car(r, "plank wood plank_l", "wood_l")
    X0 = -.42          # partition
    carpet(r, -1.72, -.62, -6.4, 6.4, "burg")
    H = 1.12
    def part(x0, x1, z0, z1):
        """Partition up to the cut, its upper half fades with the roof."""
        w, d = x1 - x0, z1 - z0
        at = ((x0 + x1) / 2, (z0 + z1) / 2)
        low(r, (w, H, d), at, "wood_d wood brass", tone=lambda f: 2 if f.normal.y > .5 else (1 if abs(f.normal.x) > abs(f.normal.z) else 0))
        bx(rg, (w - .02, 1.02, d - .02), (at[0], 2.6, at[1]), "wood")
        col(r, "Partition", (max(w, .1), 2.1, max(d, .1)), (at[0], F + 1.05, at[1]))
    rooms = [(-5.2, -1.72), (-1.64, 1.94), (2.02, 5.5)]
    for z0, z1 in ((-5.28, -4.86), (-3.46, -1.3), (.1, 2.36), (3.76, 5.58)):       # doors 1.4 m wide
        part(X0 - .04, X0 + .04, z0, z1)
    for z in (-5.24, -1.68, 1.98, 5.54):
        part(X0 + .06, NX + .05, z - .04, z + .04)
    linen = [("cream_l", "burg"), ("linen", "night"), ("cream_l", "bottle")]
    for i, (z0, z1) in enumerate(rooms):
        sheet, blanket = linen[i]
        zb = z1 - .5
        # bed along the partition, pillow at the window
        low(r, (1.96, .34, .86), (1.0, zb), "wood_d wood_d wood")
        low(r, (1.9, .2, .82), (1.0, .31, zb), sheet)
        low(r, (1.18, .1, .86), (.66, .44, zb - .005), blanket + "_d " + blanket + " " + blanket + "_l", rot_y=0 if i != 1 else 5, tone=tone3)
        low(r, (.36, .14, .6), (1.7, .5, zb), "cream_l", rot_y=0 if i else 9)
        bx(r, (.07, .82, .88), (.02, F + .4, zb), "wood_d wood brass", tone=tone3)
        col(r, "Bed", (2.0, .7, .9), (1.0, F + .35, zb))
        # wash stand and lamp at the window
        zs = z0 + .45
        low(r, (.5, .78, .62), (1.72, zs), "wood_d wood wood_l", tone=tone3)
        c(r, .2, .08, (1.7, F + .8, zs), "cream_l", 8, r2=.24)
        s(r, (1.92, F + .8, zs), (1.92, F + 1.05, zs), .05, "brass")
        s(r, (1.92, F + 1.05, zs), (1.75, F + 1.03, zs), .034, "brass_l")
        col(r, "Stand", (.5, .9, .62), (1.72, F + .45, zs))
        low(r, (.42, .5, .4), (1.76, zb - .76), "wood_d wood wood_l", tone=tone3)
        lamp(r, 1.76, F + .47, zb - .76, h=.38, rad=.15)
        carpet(r, .15, 1.35, z0 + 1.05, z0 + 2.15, blanket + "_d", "brass_d")
        # frame of the door
        for z in (z0 + .35, z0 + 1.73):
            bx(r, (.13, H + .06, .06), (X0, F + H / 2, z), "brass")
    # what was left behind
    low(r, (.7, .26, .5), (.35, -4.75), "leather_d leather leather", rot_y=14, tone=tone3)
    bx(r, (.725, .3, .05), (.35, F + .115, -4.75), "brass_d", rot_y=14)
    low(r, (.62, .1, .5), (.5, -.95), "leather leather_d linen", rot_y=-20, tone=lambda f: 2 if f.normal.y > .5 else 0)       # open case with clothes
    bx(r, (.62, .5, .07), (.6, F + .3, -.68), "leather leather leather", rot=(-14, -20, 0))
    b(r, (.3, .1, .22), (.45, F + .11, -.98), "burg", bevel=0, rot_y=12)
    c(r, .16, .16, (.1, F + .07, 2.75), "soot", 8)          # a hat
    c(r, .27, .04, (.1, F, 2.75), "soot", 10)
    bx(r, (.42, .06, .3), (1.05, F + .51, -2.2), "paper", rot_y=30)
    # wash room at the front: two basins, towels
    low(r, (.5, .84, 1.0), (1.755, 6.1), "tile_d tile cream_l", tone=tone3)
    c(r, .2, .05, (1.72, F + .84, 6.1), "tile_d", 8)
    c(r, .24, .5, (.35, F + .24, 6.25), "brass_d brass", 8, r2=.28)
    # linen cupboard at the back
    low(r, (.6, 1.1, 1.0), (1.68, -6.0), "wood_d wood wood_l", tone=tone3)
    decal(r, [(1.38, F + .1, -6.42), (1.38, F + .1, -5.58), (1.38, F + .98, -5.58), (1.38, F + .98, -6.42)], .012, "wood_d", (-1, 0, 0))
    for i in range(3):
        decal(r, [(1.38, F + .2 + i * .28, -6.36), (1.38, F + .2 + i * .28, -5.64), (1.38, F + .36 + i * .28, -5.64), (1.38, F + .36 + i * .28, -6.36)], .024, ("linen", "cream_l", "linen")[i], (-1, 0, 0))
    # folding seats and a fire bucket in the corridor
    for z in (-1.6, 2.1):
        bx(r, (.34, .07, .4), (-1.85, F + .5, z), "velvet")
        bx(r, (.06, .5, .36), (-1.97, F + .72, z), "velvet_d")
    c(r, .13, .26, (-1.8, F + .12, 5.9), "red_d", 8, r2=.16)
    moss(rg, secs, [(1.1, -1.9, .6), (-1.0, 4.2, .8), (-1.15, .8, .4)], 9)
    point(r, "Light_0", (-1.15, 2.9, 0))
    for i, (z0, z1) in enumerate(rooms):
        point(r, f"Light_{i + 1}", (.8, 2.9, (z0 + z1) / 2))
        point(r, f"Point_Loot_{'ABC'[i]}", (.7, F, z0 + .55))
    col(r, "Basin", (.5, .9, 1.0), (1.74, F + .45, 6.1))
    col(r, "Cupboard", (.6, 1.2, 1.0), (1.68, F + .6, -6.0))


@prop("Nordstern_Gangway", (2.3, 3.4, 2), 600, extra=True)
def nordstern_gangway(r):
    """Closes the 2 m gap between two Nordstern cars that stand 16 m apart: plate, folded bellows, roof that fades."""
    planks(r, -.95, .95, -.985, .985, 4, "steel_d soot_l", 2, along="x")
    for sg in (-1, 1):
        o = []
        for i in range(9):
            o.append((sg * (1.13 if i % 2 else 1.0), -.97 + i * 1.94 / 8))
        poly = o + [(sg * .92, .97), (sg * .92, -.97)]
        extr(r, poly, .86, CUT, "soot_l soot", tone=lambda i: i % 2)
        rg = next((q for q in r.children if q.name.startswith("GRP_Deco_Roof")), None) or group(r, "Deco_Roof")
        extr(rg, [(x - sg * .012 * (1 if abs(x) > .95 else -1), z * .99) for x, z in poly], CUT - .05, 3.22, "soot_l soot", tone=lambda i: i % 2)
        bx(r, (.26, .06, 1.9), (sg * 1.03, CUT, 0), "brass_d")
        s(r, (sg * .8, 0, sg * .5), (sg * .8, .95, sg * .5), .16, "steel_d")
        col(r, "Side", (.2, 2.1, 2), (sg * 1.03, F + 1.05, 0))
    for i in range(4):
        z = -.72 + i * .48
        prismz(rg, [(-1.1, 3.16), (-.7, 3.36), (.7, 3.36), (1.1, 3.16)], z - .2, z + .2, "soot soot_l", lambda k: 1)
    bx(rg, (2.0, .08, 1.9), (0, 3.165, 0), "soot")
    col(r, "Deck", (1.9, F, 2), (0, F / 2, 0))


@prop("Nordstern_Steps", (1.8, 1.9, 1.6), 400, extra=True)
def nordstern_steps(r):
    """Porter's steps up to a car floor (1 m). The top step touches the car at +z; COL_Ramp is the slope to walk on."""
    n = 5
    for i in range(n):
        y, z = F * (i + 1) / n, -.8 + 1.6 * (i + .5) / n
        bx(r, (1.64, .07, .36), (0, y - .035 - (.004 if i == n - 1 else 0), z), "plank plank plank_l", tone=tone3)
        bx(r, (1.5, .04, .04), (0, y - .035, z - .175), "brass")
    for e in (-1, 1):
        prism(r, [(-.8, 0), (-.8, .16), (.72, .98), (.8, .98), (.8, 0)], .04, (e * .84, 0, 0), "night_d night night_l")
        tube(r, [(e * .848, .1, -.72), (e * .848, .98, -.72), (e * .848, 1.86, .7), (e * .848, .9, .7)], .028, "brass", 4)
    bev.box("COL_Ramp", (1.7, .1, 1.95), (0, .441, 0), m("conc"), r, bevel=0, rot=(-math.degrees(math.atan2(F, 1.6)), 0, 0))
