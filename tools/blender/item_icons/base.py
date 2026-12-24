"""Short names for the parts of icon_kit.py. r = parent, sizes and places in Unity axes (x right, y up, z to the viewer)."""
import math

import icon_kit as kit
import lp
from icon_kit import FWD, SIDE, bev, disc, rrect  # noqa: F401

for _k, _h, _r, _m in (
        # metals
        ("steel", "#8E999F", .36, .35), ("steel_d", "#4B545A", .42, .35), ("steel_l", "#C3CCD1", .3, .35), ("iron", "#6A6F73", .5, .3),
        ("gold", "#E3A92F", .3, .4), ("gold_l", "#F6CB60", .28, .35), ("gold_d", "#A9741C", .4, .4), ("brass", "#C4943C", .34, .4), ("brass_d", "#8A6224", .42, .4),
        ("copper", "#C8703A", .34, .4), ("copper_d", "#8F4A24", .42, .4), ("silver", "#D3DADF", .26, .35), ("silver_d", "#9AA5AC", .34, .35),
        ("rust", "#8F4E2C", .8, 0), ("rust_l", "#B66B3B", .8, 0), ("lead", "#7B7F86", .5, .3),
        # colors
        ("black", "#24272B", .55, 0), ("dark", "#363B41", .6, 0), ("rubber", "#2D3034", .75, 0), ("white", "#EFECE2", .55, 0), ("cream", "#E3D6B4", .7, 0),
        ("red", "#C6362F", .5, 0), ("red_d", "#8D2523", .55, 0), ("orange", "#E07B2C", .5, 0), ("yellow", "#EDB731", .5, 0), ("green", "#4E8A46", .55, 0),
        ("green_d", "#33593A", .6, 0), ("lime", "#9CCB4A", .5, 0), ("teal", "#2F8F89", .55, 0), ("blue", "#3B74B5", .5, 0), ("blue_d", "#284C78", .55, 0),
        ("sky", "#7DBFE0", .45, 0), ("purple", "#7C54A8", .5, 0), ("pink", "#DE8BA0", .5, 0), ("navy", "#2F3E58", .6, 0),
        ("olive", "#6D7544", .75, 0), ("olive_d", "#4A5131", .8, 0), ("tan", "#B59C6C", .8, 0), ("tan_d", "#8A7349", .8, 0), ("cloth", "#CDBD98", .9, 0), ("cloth_d", "#A39270", .9, 0),
        ("wood", "#9A6439", .6, 0), ("wood_d", "#6A4124", .65, 0), ("wood_l", "#C08E57", .6, 0), ("leather", "#7E4E2C", .6, 0), ("leather_d", "#54331D", .65, 0), ("leather_l", "#A8713F", .6, 0),
        ("paper", "#E9DDBD", .85, 0), ("paper_d", "#CDBB90", .85, 0), ("ink", "#4A4239", .8, 0), ("wax", "#B3262B", .35, 0), ("skin", "#D9A981", .6, 0), ("bone", "#E2D6B6", .6, 0),
        ("pcb", "#2E7D4F", .5, 0), ("pcb_d", "#1E5938", .55, 0), ("chip", "#2A2E33", .45, 0), ("cord", "#D8CFB8", .8, 0), ("grey", "#8B8E8C", .7, 0), ("grey_d", "#5F6362", .7, 0),
        ("camo", "#7C8457", .85, 0), ("ruby", "#D42B4A", .15, 0), ("emerald", "#2BA567", .15, 0), ("sapphire", "#3568D8", .15, 0), ("diamond", "#BDEBFA", .08, 0), ("diamond_l", "#E9FAFF", .08, 0), ("diamond_d", "#7CC4E4", .1, 0),
        ("pearl", "#F4EEE6", .2, 0), ("lens", "#3FA9BD", .12, 0), ("lens_l", "#BFEFF2", .1, 0), ("meat", "#8E2F27", .6, 0), ("meat_l", "#B5503C", .6, 0), ("bean", "#B5552A", .35, 0), ("amber", "#D98324", .25, 0), ("whisky", "#B5611B", .15, 0),
        ("bp", "#2F6FB3", .8, 0), ("bp_d", "#235487", .8, 0), ("bp_l", "#DCEBFA", .7, 0)):
    kit.tone(_k, _h, _r, _m)
for _k, _h in (("volt", "#4FD8FF"), ("ember", "#FF8A2A"), ("flame", "#FFC24A"), ("alarm", "#FF4433"), ("gas", "#9BE24A"), ("lamp", "#FFE9A8"), ("nv", "#59F07A"), ("plasma", "#8CC8FF")):
    kit.gear.GLOW[_k] = _h
kit.CLEAR.update(clear=("#CDE8F0", .3), clear_g=("#6FAE6A", .5), clear_b=("#4FA0DC", .45), clear_a=("#D07A22", .6), clear_v=("#5FE3FF", .35))

c = kit.c


def root():
    return lp.empty("Item")


def grp(r, at=(0, 0, 0), rot=(0, 0, 0)):
    return bev.grp("G", r, at, rot=rot)


def box(r, size, at, col, bv=0.012, rot=None, taper=1.0):
    return kit.box("P", size, at, c(col), r, bv, rot=rot, taper=taper)


def cyl(r, rad, h, at, col, r2=None, rot=None, n=36, bv=None):
    return kit.cyl("P", rad, h, at, c(col), r, n, r2=r2, bevel=bv, rot=rot)


def ring(r, major, minor, at, col, axis='y', rot=None):
    if rot is None:
        return kit.ring("P", major, minor, at, c(col), r, axis)
    return kit.ring("P", major, minor, (0, 0, 0), c(col), grp(r, at, rot), axis)


def pipe(r, pts, rad, col, soft=True, closed=False):
    return kit.pipe("P", pts, rad, c(col), r, soft=soft, closed=closed)


def lathe(r, prof, at, col, rot=None, n=40):
    return kit.lathe("P", prof, at, c(col), r, rot, n)


def plate(r, outline, depth, at, col, bv=0.005, rot=None, holes=()):
    return kit.plate("P", outline, depth, at, c(col), r, bv, rot, holes)


def text(r, body, size, at, col, rot=None, depth=0.004, bold=True):
    return kit.text("P", body, size, at, c(col), r, depth, rot, bold)


def ball(r, radii, at, col, rot=None):
    if not isinstance(radii, tuple):
        radii = (radii,) * 3
    return kit.blob("P", radii, at, c(col), r, rot=rot)


def cross(r, s, at, col, depth=0.008, rot=None):
    k = s * 0.32 / 2
    h = s / 2
    return plate(r, [(-k, -h), (k, -h), (k, -k), (h, -k), (h, k), (k, k), (k, h), (-k, h), (-k, k), (-h, k), (-h, -k), (-k, -k)], depth, at, col, 0.0015, rot)


def bolt_sign(r, s, at, col, depth=0.008, rot=None):
    p = [(-.12, -.5), (.32, .1), (.06, .1), (.2, .5), (-.3, -.06), (-.04, -.06)]
    return plate(r, [(x * s, y * s) for x, y in p], depth, at, col, 0.0012, rot)


def polar(n, rad, a0=0):
    for i in range(n):
        a = math.radians(a0 + 360 * i / n)
        yield math.cos(a) * rad, math.sin(a) * rad, math.degrees(a)


def gearwheel(r, rad, teeth, depth, at, col, hole=0.35, rot=None, tooth=0.2):
    o = []
    for i in range(teeth):
        a = 2 * math.pi * i / teeth
        s = 2 * math.pi / teeth
        for f, q in ((-.3, 1 - tooth), (-.2, 1), (.2, 1), (.3, 1 - tooth)):
            o.append((math.cos(a + f * s) * rad * q, math.sin(a + f * s) * rad * q))
    return plate(r, o, depth, at, col, 0.004, rot, [disc(rad * hole)] if hole else ())


# ---------------------------------------------------------------- soft shapes (clothes, helmets, bags)

def c(key):
    """Tones by name, "#RRGGBB" as cloth."""
    return lp.mat("Ico_" + key[1:], key, .72, 0) if key[0] == "#" else kit.c(key)


def shade(hex_value, k):
    return "#" + "".join("%02X" % min(255, round(int(hex_value[i:i + 2], 16) * k)) for i in (1, 3, 5))


def chaikin(p, n=2):
    """Closed outline with cut corners: round, but keeps its shape."""
    for _ in range(n):
        q = []
        for (x0, y0), (x1, y1) in zip(p, p[1:] + p[:1]):
            q += [(x0 * .75 + x1 * .25, y0 * .75 + y1 * .25), (x0 * .25 + x1 * .75, y0 * .25 + y1 * .75)]
        p = q
    return p


def mirror(half):
    """Right half of an outline from the top to the bottom -> the whole."""
    return half + [(-x, y) for x, y in reversed(half) if x > 1e-6]


def _mesh(r, grid, closed_u, at, col, rot):
    import bmesh
    bm = bmesh.new()
    vs = [[bm.verts.new(kit.U(*p)) for p in row] for row in grid]
    n = len(vs[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n if closed_u else n - 1):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    if closed_u:
        bm.faces.new(vs[0])
        bm.faces.new(list(reversed(vs[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return kit._obj("P", bm, c(col), at, bev._rot(rot, 0.0), r)


def tube(r, pts, radii, col, flat=1.0, at=(0, 0, 0), rot=None, n=20):
    """Round bar with a changing radius (sleeves, straps); flat < 1 presses it along z. Runs mostly in the picture plane."""
    from mathutils import Vector
    if len(pts) > 2:
        both = kit.curve([(*p,) for p in pts], 6)
        k = [radii[min(len(radii) - 1, i // 6)] * (1 - (i % 6) / 6) + radii[min(len(radii) - 1, i // 6 + 1)] * ((i % 6) / 6) for i in range(len(both))]
        pts, radii = both, k
    ps = [Vector(p) for p in pts]
    rows = []
    for i, p in enumerate(ps):
        t = (ps[min(i + 1, len(ps) - 1)] - ps[max(i - 1, 0)]).normalized()
        z = Vector((0, 0, 1)) if abs(t.z) < .9 else Vector((0, 1, 0))
        z = (z - t * z.dot(t)).normalized()
        w = t.cross(z)
        rows.append([tuple(p + (w * math.cos(a) + z * math.sin(a) * flat) * radii[i]) for a in (2 * math.pi * j / n for j in range(n))])
    return _mesh(r, rows, True, at, col, rot)


def patch(r, radii, at, col, az, el, th=.012, rot=None, over=False, n=26):
    """Piece of a shell: az 0 = front, + to unity x; el 0 = middle, 90 = top. over=True: az is x0, x1 and el runs over the top."""
    def pt(u, v, k):
        rx, ry, rz = (q + k for q in radii)
        v = math.radians(v)
        if over:
            s = math.sqrt(max(0, 1 - (u / rx) ** 2))
            return u, ry * s * math.sin(v), rz * s * math.cos(v)
        u = math.radians(u)
        return rx * math.sin(u) * math.cos(v), ry * math.sin(v), rz * math.cos(u) * math.cos(v)
    us = [az[0] + (az[1] - az[0]) * i / n for i in range(n + 1)]
    vs = [el[0] + (el[1] - el[0]) * i / n for i in range(n + 1)]
    rows = [[pt(u, v, th) for u in us] + [pt(u, v, 0) for u in reversed(us)] for v in vs]
    return _mesh(r, rows, True, at, col, rot)


def dome(r, radii, at, col, cut=0.0, rot=None, n=40):
    """Upper part of a ball, closed below at the height cut."""
    rx, ry, rz = radii
    a0 = math.asin(max(-1, min(1, cut / ry)))
    rows = []
    for i in range(18):
        v = a0 + (math.radians(89.5) - a0) * i / 17
        rows.append([(rx * math.cos(v) * math.sin(u), ry * math.sin(v), rz * math.cos(v) * math.cos(u)) for u in (2 * math.pi * j / n for j in range(n))])
    return _mesh(r, rows, True, at, col, rot)


def rivet(r, at, col="steel_l", rad=.012):
    return ball(r, (rad, rad, rad * .6), at, col)


def stitch(r, pts, col, rad=.0035):
    return pipe(r, pts, rad, col, soft=False)
