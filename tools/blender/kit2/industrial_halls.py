"""Industrial Zone, package K1: building parts (walls, decks, stairs, roofs, yard, rails) for the halls.

Table and names: docs/superpowers/plans/2026-12-21-industrial-map.md, section 3.1. Colors: design section 2.1.
Unity axes as in bev.py, outside of a wall = +z. Every part is a root empty; its visible meshes are joined by name:
- Body            normal mesh                      - COL_*   collision box (magenta, no render)
- Deck_*          walkable (top of a deck at y 0)  - Glow_*  own object with a material of the same name
- Deco_Roof_*     roof, hidden with the roof storey
Wall ends, tops and deck edges are plain cuts without bevel, so parts in a row show no groove.
PROPS runs through kit2/run.py. DECKS have their origin on the top face, which run.py would report as a wrong origin;
make_industrial_halls.py checks them (and all exact sizes) itself.
"""
import math
import random

import bpy
from mathutils import Vector

import lp
import style
from kit2 import bev, overrides
from kit2.bev import U

STYLES = ("Brick", "Metal", "Concrete")

COLORS = {
    "concrete": "#4B4C4C", "concrete_d": "#3A3B3D", "asphalt": "#333438", "ballast": "#4A423C", "slag": "#2C2A2C",
    "earth": "#4A3D31", "brick": "#5E3B32", "brick_d": "#432D2A", "sheet": "#5A6468", "sheet_r": "#6E4630",
    "plaster": "#77746A", "steel": "#6B7378", "steel_d": "#3F464B", "rust": "#8A4B2A", "rust_l": "#B0673A",
    "yellow": "#C99A2E", "red": "#A8362B", "blue": "#3E5F78", "chalk": "#C9C5B8", "green": "#5C5F3C", "straw": "#6E6845",
}
GLOW = {"Glow_Window": "#8C7E5C", "Glow_Lamp": "#FFB45C"}


def m(key):
    """Exact palette color: the design colors are already weathered, so the style filter stays off."""
    old, style.ACTIVE = style.ACTIVE, False
    try:
        if key == "col":
            return lp.mat("Mat_Sub_col", "#FF00FF")
        if key in GLOW:
            return lp.mat(key, GLOW[key])
        return lp.mat("Mat_Ind_" + key, COLORS[key])
    finally:
        style.ACTIVE = old


# ---------------------------------------------------------------- mesh helpers (bounds instead of centre + size)

def mesh(name, verts, faces, mats, r):
    """faces = [(indices, outward hint (Unity vector), material index)]. The winding follows the hint."""
    vs = [Vector(U(*v)) for v in verts]
    idx, mi = [], []
    for f, hint, k in faces:
        n = Vector((0, 0, 0))
        for i in range(len(f)):
            n += vs[f[i]].cross(vs[f[(i + 1) % len(f)]])
        idx.append(f if n.dot(Vector(U(*hint))) > 0 else tuple(reversed(f)))
        mi.append(k)
    me = bpy.data.meshes.new(name)
    me.from_pydata(vs, [], idx)
    for k in (mats if isinstance(mats, (list, tuple)) else [mats]):
        me.materials.append(m(k))
    for p, k in zip(me.polygons, mi):
        p.material_index = k
        p.use_smooth = False
    me.update()
    o = bpy.data.objects.new(name, me)
    r.users_collection[0].objects.link(o)
    o.parent = r
    return o


SIDES = {"L": ((0, 1, 3, 2), (-1, 0, 0)), "R": ((4, 5, 7, 6), (1, 0, 0)), "D": ((0, 1, 5, 4), (0, -1, 0)),
         "T": ((2, 3, 7, 6), (0, 1, 0)), "B": ((0, 2, 6, 4), (0, 0, -1)), "F": ((1, 3, 7, 5), (0, 0, 1))}


def bx(r, x, y, z, mat, name="Body", skip="", top=None):
    """Box from ranges x, y, z = (min, max). skip: sides left out (L R D T B F). top: other material on the top."""
    vs = [(a, b, c) for a in x for b in y for c in z]
    mats = [mat] + ([top] if top else [])
    return mesh(name, vs, [(f, n, 1 if top and s == "T" else 0) for s, (f, n) in SIDES.items() if s not in skip], mats, r)


def bbx(r, x, y, z, mat, bevel=0.02, name="Body", **k):
    """Bevelled box from ranges."""
    mt = [m(a) for a in mat] if isinstance(mat, (list, tuple)) else m(mat)
    return bev.box(name, (x[1] - x[0], y[1] - y[0], z[1] - z[0]),
                   ((x[0] + x[1]) / 2, (y[0] + y[1]) / 2, (z[0] + z[1]) / 2), mt, r, bevel=bevel, **k)


def col(r, name, x, y, z):
    return bx(r, x, y, z, "col", "COL_" + name)


def plate(r, pts, z0, z1, mat, name="Body", sides=True):
    """Flat outline [(x, y)] on a wall, from z0 to its visible face z1 (no back)."""
    n = len(pts)
    cx, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
    vs = [(x, y, z1) for x, y in pts] + [(x, y, z0) for x, y in pts]
    fs = [(tuple(range(n)), (0, 0, z1 - z0), 0)]
    if sides:
        for i in range(n):
            j = (i + 1) % n
            mx, my = (pts[i][0] + pts[j][0]) / 2 - cx, (pts[i][1] + pts[j][1]) / 2 - cy
            fs.append(((i, j, n + j, n + i), (mx, my, 0), 0))
    return mesh(name, vs, fs, mat, r)


def rect(x0, x1, y0, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def flat(r, pts, y0, y1, mat, name="Body"):
    """Flat outline [(x, z)] lying on a surface, from y0 to its visible face y1."""
    n = len(pts)
    cx, cz = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
    vs = [(x, y1, z) for x, z in pts] + [(x, y0, z) for x, z in pts]
    fs = [(tuple(range(n)), (0, 1, 0), 0)]
    for i in range(n):
        j = (i + 1) % n
        fs.append(((i, j, n + j, n + i), ((pts[i][0] + pts[j][0]) / 2 - cx, 0, (pts[i][1] + pts[j][1]) / 2 - cz), 0))
    return mesh(name, vs, fs, mat, r)


def prof(r, pts, x, mat, name="Body", skip=""):
    """Convex profile [(z, y)] pushed along x = (min, max)."""
    n = len(pts)
    cz, cy = sum(p[0] for p in pts) / n, sum(p[1] for p in pts) / n
    vs = [(x[0], y, z) for z, y in pts] + [(x[1], y, z) for z, y in pts]
    fs = [] if "L" in skip else [(tuple(range(n)), (-1, 0, 0), 0)]
    if "R" not in skip:
        fs.append((tuple(range(n, 2 * n)), (1, 0, 0), 0))
    for i in range(n):
        j = (i + 1) % n
        fs.append(((i, j, n + j, n + i), (0, (pts[i][1] + pts[j][1]) / 2 - cy, (pts[i][0] + pts[j][0]) / 2 - cz), 0))
    return mesh(name, vs, fs, mat, r)


def seg(r, a, b, w, h, mat, name="Body"):
    return bev.seg(name, a, b, w, h, m(mat), r)


def cyl(r, rad, h, c, mat, name="Body", **k):
    return bev.cyl(name, rad, h, c, m(mat), r, **k)


def wave(r, x0, x1, y0, y1, z0, z1, mats, face=1):
    """Corrugated sheet, three ribs per metre, in phase for every part width. mats = (lit, shaded)."""
    step = 1 / 6
    xs = [x0]
    k = math.floor(x0 / step + 1e-6) + 1
    while k * step < x1 - 1e-6:
        xs.append(k * step)
        k += 1
    xs.append(x1)

    def z(x):
        t = (x / step) % 2
        return z0 + (z1 - z0) * (t if t <= 1 else 2 - t)
    vs = [(x, y, z(x)) for x in xs for y in (y0, y1)]
    fs = []
    for i in range(len(xs) - 1):
        a = 2 * i
        fs.append(((a, a + 1, a + 3, a + 2), (0, 0, face), 0 if z(xs[i + 1]) > z(xs[i]) else 1))
    return mesh("Body", vs, fs, list(mats), r)


def joined(name, build):
    """Root + build + join of all equally named meshes (COL_* stay single boxes)."""
    r = lp.empty(name)
    build(r)
    bpy.context.view_layer.update()
    groups = {}
    for o in r.children:
        if o.type == 'MESH' and not o.name.startswith("COL_"):
            groups.setdefault(o.name.split(".")[0], []).append(o)
    for key, kids in groups.items():
        if len(kids) > 1:
            overrides._join(r, kids).name = key
    return r


# ---------------------------------------------------------------- walls

def blob_pts(rng, cx, cy, rx, ry, n=7):
    return [(cx + math.cos(2 * math.pi * i / n) * rx * rng.uniform(0.7, 1.1),
             cy + math.sin(2 * math.pi * i / n) * ry * rng.uniform(0.7, 1.1)) for i in range(n)]


def streak(r, x, y1, length, w, z, mat, face=1):
    """Run-off mark: wide at the top, thin at the bottom."""
    plate(r, [(x - w / 2, y1), (x + w / 2, y1), (x + w * 0.2, y1 - length), (x - w * 0.1, y1 - length * 0.92)],
          z - 0.01 * face, z, mat, sides=False)


def fallen(r, x, y, z0, z1, k=1.0):
    """Jagged hole in the plaster with bare bricks, stepped along the courses."""
    e = [(-0.5, -0.36), (0.12, -0.36), (0.12, -0.24), (0.6, -0.24), (0.6, 0.0), (0.42, 0.0), (0.42, 0.24), (0.72, 0.24), (0.72, 0.48),
         (0.2, 0.48), (0.2, 0.84), (-0.08, 0.84), (-0.08, 0.6), (-0.36, 0.6), (-0.36, 0.12), (-0.5, 0.12)]
    s = 1 if z1 > z0 else -1
    plate(r, [(x + a * k, y + b * k) for a, b in e], z0, z1, "brick_d", sides=False)
    for a, b in ((-0.3, -0.3), (0.2, -0.12), (-0.2, 0.18), (0.1, 0.36), (-0.02, 0.64)):
        plate(r, rect(x + a * k, x + (a + 0.22) * k, y + b * k, y + (b + 0.09) * k), z0, z1 + 0.003 * s, "brick", sides=False)


def clad(r, s, x0, x1, y0, y1, rng, detail=1.0):
    """Outside of one solid field: core z -0.17..0.12, relief up to 0.2."""
    w, h = x1 - x0, y1 - y0
    if s == "Brick":
        bx(r, (x0, x1), (y0, y1), (-0.17, 0.12), "brick")
        y = math.ceil((y0 + 0.02) / 0.5) * 0.5
        while y < y1 - 0.05:                                   # mortar shadow of every seventh course
            plate(r, rect(x0, x1, y - 0.018, y + 0.018), 0.12, 0.13, "brick_d", sides=False)
            y += 0.5
        for _ in range(int(w * h * 0.75 * detail)):            # single bricks, sooty or pushed out
            if w < 0.5 or h < 0.4:
                break
            bxw = 0.26
            x, yy = rng.uniform(x0 + 0.2, x1 - 0.2 - bxw) if w > 0.7 else x0 + 0.1, y0 + 0.1 + rng.randrange(max(1, int((h - 0.25) / 0.125))) * 0.125
            plate(r, rect(x, x + bxw, yy, yy + 0.1), 0.12, 0.15, rng.choice(["brick_d", "brick_d", "sheet_r"]))
    elif s == "Metal":
        bx(r, (x0, x1), (y0, y1), (-0.12, 0.1), "sheet", skip="F")
        wave(r, x0, x1, y0, y1, 0.11, 0.165, ("sheet", "steel_d"))
    else:
        bx(r, (x0, x1), (y0, y1), (-0.17, 0.13), "concrete_d")
        n = max(1, round(w / 2)) if w > 0.5 else 0
        for i in range(n):                                     # cast panels with a joint around them
            a, b = x0 + w * i / n, x0 + w * (i + 1) / n
            prism_panel(r, a + 0.03, b - 0.03, y0 + 0.03, y1 - 0.03, 0.13, 0.17, "concrete")


def prism_panel(r, x0, x1, y0, y1, z0, z1, mat, b=0.025):
    """Panel with chamfered rim (10 tris)."""
    vs = [(x, y, z0) for x, y in rect(x0, x1, y0, y1)] + [(x, y, z1) for x, y in rect(x0 + b, x1 - b, y0 + b, y1 - b)]
    hints = [(0, -1, 0.5), (1, 0, 0.5), (0, 1, 0.5), (-1, 0, 0.5)]
    fs = [((4, 5, 6, 7), (0, 0, z1 - z0), 0)]
    s = 1 if z1 > z0 else -1
    for i in range(4):
        j = (i + 1) % 4
        h = hints[i]
        fs.append(((i, j, 4 + j, 4 + i), (h[0], h[1], h[2] * s), 0))
    return mesh("Body", vs, fs, mat, r)


def lining(r, s, x0, x1, y0, y1, ribs=True):
    """Inside of one solid field, painted dado below 1.3 m. The camera looks at these faces of the north and east walls."""
    z = -0.12 if s == "Metal" else -0.17
    dado = {"Brick": "blue", "Concrete": "green", "Metal": "steel_d"}[s]
    wall = {"Brick": "plaster", "Concrete": "concrete", "Metal": "sheet"}[s]
    if s == "Metal":
        if y1 > 1.3 and not ribs:
            plate(r, rect(x0, x1, max(y0, 0.95), y1), z, z - 0.02, "sheet", sides=False)
        elif y1 > 1.3:
            wave(r, x0, x1, max(y0, 0.95), y1, z, z - 0.03, ("sheet", "steel_d"), -1)
        if y0 < 0.95:
            bx(r, (x0, x1), (y0, min(y1, 0.95)), (-0.18, z), "concrete", skip="LRDF")
        return
    lo, hi = min(y1, 1.3), max(y0, 1.3)
    if y0 < lo:
        bx(r, (x0, x1), (y0, lo), (z - 0.018, z), dado, skip="LRDF")
    if hi < y1:
        plate(r, rect(x0, x1, hi, y1), z, z - 0.008, wall, sides=False)


def bands(r, s, w, op):
    """Plinth and storey band outside, skirting and beam inside. op = opening (x0, x1, y0, y1) or None."""
    h = w / 2
    lows = [(-h, h)]
    if op and op[2] <= 0:
        lows = [(-h, op[0]), (op[1], h)]
    ph = 0.9 if s == "Metal" else 0.35
    for a, b in lows:
        bx(r, (a, b), (0, ph), (0.1, 0.2), "concrete" if s != "Concrete" else "concrete_d", skip="DB")
        bx(r, (a, b), (0, 0.12), (-0.2, -0.12), "concrete_d", skip="DF")
    # beside the core of the wall, not in it: seen from above with the storey over it hidden, two tops would flicker
    front, back = {"Brick": (0.12, -0.17), "Metal": (0.1, -0.12), "Concrete": (0.13, -0.17)}[s]
    bx(r, (-h, h), (3.78, 4.0), (front, 0.2), {"Brick": "brick_d", "Metal": "steel_d", "Concrete": "concrete_d"}[s], skip="B")
    bx(r, (-h, h), (3.72, 4.0), (-0.2, back), "steel_d", skip="F")
    if s == "Brick" and w >= 4:
        for a, b in ((-h, -h + 0.2), (h - 0.2, h)):            # half pillars, whole ones where two parts meet
            if not op or op[2] > 0:
                bx(r, (a, b), (0.35, 3.78), (0.12, 0.18), "brick_d", skip="DTB")
    if s == "Metal" and w >= 2 and not (op and op[2] <= 0):
        for y in (1.75, 2.9):                                  # girts inside
            if not op or y > op[3]:
                bx(r, (-h, h), (y, y + 0.12), (-0.19, -0.14), "rust", skip="FLR")
        if not op:
            bx(r, (-h, -h + 0.08), (0.12, 3.72), (-0.195, -0.14), "steel_d", skip="FDT")


def weather(r, s, w, rng, op=None):
    """Wear that repeats without being noticed: low, narrow and off centre."""
    h = w / 2
    zf = {"Brick": 0.134, "Metal": 0.172, "Concrete": 0.176}[s]
    if s == "Brick":
        for i in range(max(1, int(w / 1.5))):
            x = -h + 0.5 + i * 1.4 + rng.uniform(-0.1, 0.3)
            if x < h - 0.3 and not (op and op[0] - 0.1 < x < op[1] + 0.1):
                streak(r, x, 3.78, rng.uniform(0.7, 1.6), rng.uniform(0.2, 0.42), zf, "brick_d")
        if not op and w >= 2:                                   # fallen plaster inside shows the bricks
            fallen(r, w * 0.2, 1.3, -0.17, -0.194, 1.0 if w >= 4 else 0.7)
            streak(r, -w * 0.25, 3.72, 1.1, 0.45, -0.186, "straw", -1)
    elif s == "Metal":
        if not op:
            x = round((-h + w * 0.6) * 3) / 3
            if w >= 2:                                          # one sheet replaced with a rusty one
                wave(r, x, x + 2 / 3, 1.5, 3.1, 0.13, 0.185, ("sheet_r", "rust"))
            streak(r, -h + w * 0.3, 3.78, 1.3, 0.3, 0.185, "rust")
        for i in range(int(w)):
            x = -h + 0.45 + i * 0.95
            if not (op and op[0] - 0.2 < x < op[1] + 0.2):
                streak(r, x, 0.9, rng.uniform(0.3, 0.6), 0.16, 0.207 - 0.006, "rust")
    else:
        if not op and w >= 2:                                   # soot and damp inside
            for x, ln, wd, k in ((-0.32, 1.7, 0.5, "concrete_d"), (0.1, 0.9, 0.35, "concrete_d"), (0.36, 1.3, 0.22, "straw")):
                streak(r, x * w, 3.72, ln, wd, -0.186, k, -1)
        if not op:
            n = max(1, round(w / 2))
            pw = w / n
            for i in range(n):
                for y in (0.95, 3.1):                           # tie holes with rust
                    x = -h + pw * i + pw * 0.22
                    plate(r, rect(x - 0.04, x + 0.04, y - 0.04, y + 0.04), 0.17, zf + 0.002, "slag", sides=False)
                    streak(r, x, y - 0.04, 0.5, 0.09, zf, "rust")
            if w >= 2:                                          # spalled corner with the reinforcement
                cx = h - 0.62
                plate(r, blob_pts(rng, cx, 1.55, 0.34, 0.3), 0.17, zf, "concrete_d", sides=False)
                for k in (-0.12, 0.08):
                    bx(r, (cx + k, cx + k + 0.03), (1.3, 1.8), (0.17, 0.195), "rust_l", skip="BDT")
        elif op[2] > 0:
            for x in (op[0] + 0.25, op[1] - 0.4):
                streak(r, x, op[2] - 0.05, 0.7, 0.14, zf, "rust")
        for i in range(int(w)):
            x = -h + 0.55 + i
            if x < h and not (op and op[0] - 0.2 < x < op[1] + 0.2):
                streak(r, x, 3.78, 0.35 + 0.5 * rng.random(), 0.3, zf + 0.001, "concrete_d")


def fields(w, op):
    h = w / 2
    if not op:
        return [(-h, h, 0.0, 4.0)]
    x0, x1, y0, y1 = op
    out = [(-h, x0, 0.0, 4.0), (x1, h, 0.0, 4.0), (x0, x1, y1, 4.0)]
    if y0 > 0:
        out.append((x0, x1, 0.0, y0))
    return out


def wall_solid(s, w):
    def build(r):
        rng = random.Random(f"{s}{w}")
        for f in fields(w, None):
            clad(r, s, *f, rng)
            lining(r, s, *f)
        bands(r, s, w, None)
        weather(r, s, w, rng)
        col(r, "Wall", (-w / 2, w / 2), (0, 4), (-0.2, 0.2))
    return build


def wall_window(s):
    def build(r):
        rng = random.Random("win" + s)
        op = (-4 / 3, 4 / 3, 1.25, 3.2)
        for f in fields(4, op):
            clad(r, s, *f, rng, 0.5)
            lining(r, s, *f, ribs=False)
        bands(r, s, 4, op)
        weather(r, s, 4, rng, op)
        x0, x1, y0, y1 = op
        bx(r, (x0 - 0.08, x1 + 0.08), (y0 - 0.1, y0 + 0.02), (0.05, 0.2), "chalk" if s == "Brick" else "steel", skip="B")
        fr = "rust" if s == "Metal" else "steel_d"
        for a, b in ((x0, x0 + 0.07), (x1 - 0.07, x1)):
            bx(r, (a, b), (y0, y1), (-0.05, 0.07), fr, skip="DT" + ("L" if a == x0 else "R"))
        bx(r, (x0, x1), (y1 - 0.07, y1), (-0.05, 0.07), fr, skip="LRT")
        cols, rows = 4, 3
        cw, rh = (x1 - x0) / cols, (y1 - y0) / rows
        for i in range(1, cols):
            x = x0 + cw * i
            bx(r, (x - 0.025, x + 0.025), (y0, y1), (-0.02, 0.05), fr, skip="DT")
        for i in range(1, rows):
            y = y0 + rh * i
            bx(r, (x0, x1), (y - 0.025, y + 0.025), (-0.015, 0.045), fr, skip="LR")
        broken = {(1, 2), (3, 0)}
        for i in range(cols):
            for j in range(rows):
                a, b, c, d = x0 + cw * i, x0 + cw * (i + 1), y0 + rh * j, y0 + rh * (j + 1)
                if (i, j) in broken:                            # shards left in the frame, the rest is a hole
                    shapes = [[(a, c), (a + cw * 0.75, c), (a + cw * 0.3, c + rh * 0.3), (a, c + rh * 0.8)],
                              [(b, d), (b - cw * 0.5, d), (b, d - rh * 0.55)]]
                else:
                    shapes = [rect(a, b, c, d)]
                for p in shapes:
                    plate(r, p, 0.0, 0.015, "Glow_Window", "Glow_Window", sides=False)
                    plate(r, p, 0.015, 0.0, "Glow_Window", "Glow_Window", sides=False)
        col(r, "Wall", (-2, 2), (0, 4), (-0.2, 0.2))
    return build


def lamp(r, x, y):
    """Sodium lamp over a door, inside the wall depth."""
    bx(r, (x - 0.17, x + 0.17), (y + 0.05, y + 0.11), (0.1, 0.2), "steel_d", skip="B")
    bx(r, (x - 0.12, x + 0.12), (y, y + 0.05), (0.11, 0.19), "Glow_Lamp", "Glow_Lamp", skip="T")


def wall_door(s, w):
    def build(r):
        rng = random.Random(f"door{s}{w}")
        gate = w >= 4
        top = 3.4 if gate else 2.6
        h = w / 2
        op = (-h + 0.1, h - 0.1, 0.0, top)
        f = (-h, h, top, 4.0)
        clad(r, s, *f, rng, 0.6)
        lining(r, s, *f)
        bands(r, s, w, (-h, h, 0.0, top))
        for i in range(int(w)):
            streak(r, -h + 0.4 + i * 0.93, 3.78, 0.2 + 0.2 * rng.random(), 0.28, 0.186,
                   {"Brick": "brick_d", "Metal": "rust", "Concrete": "concrete_d"}[s])
        fr = {"Brick": "steel_d", "Metal": "rust", "Concrete": "steel"}[s]
        for sx in (-1, 1):                                      # steel jambs over the whole depth
            a, b = sorted((sx * h, sx * (h - 0.1)))
            bx(r, (a, b), (0, top), (-0.2, 0.2), fr, skip="D")
            if gate:                                            # hazard stripes and a scraped guide rail
                for k in range(5):
                    y = 0.1 + k * 0.26
                    lo, hi = a + 0.006, b - 0.006
                    plate(r, [(lo, y), (hi, y + 0.08), (hi, y + 0.21), (lo, y + 0.13)], 0.2, 0.2005, "yellow", sides=False)
                    x = sx * (h - 0.1)
                    vs = [(x - sx * 0.002, y, 0.18), (x - sx * 0.002, y, -0.18), (x - sx * 0.002, y + 0.13, -0.18), (x - sx * 0.002, y + 0.13, 0.18)]
                    mesh("Body", vs, [((0, 1, 2, 3), (-sx, 0, 0), 0)], "yellow", r)
                bx(r, tuple(sorted((sx * (h - 0.1), sx * (h - 0.13)))), (0.0, top), (-0.03, 0.03), "steel", skip="DT")
        bx(r, (-h, h), (top, top + 0.1), (-0.2, 0.19), fr)
        if gate:
            # rolled up gate: box on the outside, three slats and the bottom bar just above the clear height
            bx(r, (-h + 0.12, h - 0.12), (top + 0.12, 3.9), (0.1, 0.197), "sheet_r" if s != "Metal" else "steel", skip="B")
            for k in range(3):
                bx(r, (-h + 0.12, h - 0.12), (top + 0.14 + k * 0.12, top + 0.17 + k * 0.12), (0.19, 0.2), "steel_d", skip="LRB")
            n = int(w)
            for k in range(n):
                x = -h + 0.3 + k * (w - 0.6) / n
                plate(r, [(x, top), (x + 0.22, top), (x + 0.32, top + 0.1), (x + 0.1, top + 0.1)], 0.19, 0.196, "yellow", sides=False)
            for sx in (-1, 1):
                x = sx * (h - 0.32)
                bx(r, (x - 0.12, x + 0.12), (3.62, 3.74), (0.16, 0.2), "Glow_Lamp", "Glow_Lamp", skip="B")
            bx(r, (-0.5, 0.5), (3.5, 3.86), (0.15, 0.2), "chalk", skip="B")     # bay sign
            bx(r, (-0.44, 0.44), (3.55, 3.63), (0.18, 0.2002), "red", skip="BLR")
        else:
            lamp(r, 0, top + 0.5)
            bx(r, (-h + 0.25, -h + 0.75), (top + 0.35, top + 0.6), (0.1, 0.195), "blue", skip="B")
            bx(r, (-h + 0.3, -h + 0.7), (top + 0.45, top + 0.5), (0.15, 0.2), "chalk", skip="B")
        for sx, n in ((-1, "JambL"), (1, "JambR")):
            a, b = sorted((sx * h, sx * (h - 0.1)))
            col(r, n, (a, b), (0, top), (-0.2, 0.2))
    return build


def wall_parapet(s):
    def build(r):
        rng = random.Random("par" + s)
        f = (-2, 2, 0.0, 1.38)
        clad(r, s, *f, rng, 0.8)
        if s == "Metal":
            wave(r, -2, 2, 0, 1.38, -0.12, -0.16, ("sheet", "steel_d"), -1)
        else:
            plate(r, rect(-2, 2, 0, 1.38), -0.17, -0.178, {"Brick": "brick_d", "Concrete": "concrete"}[s], sides=False)
        cap = {"Brick": "concrete", "Metal": "steel_d", "Concrete": "steel_d"}[s]
        bx(r, (-2, 2), (1.36, 1.5), (-0.2, 0.2), cap)
        bx(r, (-2, 2), (0, 0.14), (0.1, 0.2), "steel_d", skip="B")              # gutter
        bx(r, (1.25, 1.41), (0.0, 1.2), (0.12, 0.198), "rust", skip="B")        # overflow pipe
        for x in (-1.5, -0.6, 0.5):
            streak(r, x, 1.36, rng.uniform(0.35, 0.9), 0.3, 0.187, {"Brick": "brick_d", "Metal": "rust", "Concrete": "concrete_d"}[s])
        col(r, "Wall", (-2, 2), (0, 1.5), (-0.2, 0.2))
    return build


def wall_corner(s):
    def build(r):
        a = {"Brick": "brick_d", "Metal": "steel_d", "Concrete": "concrete"}[s]
        b = {"Brick": "concrete", "Metal": "concrete", "Concrete": "concrete_d"}[s]
        # 2 to 4 mm proud of the 0.4 m walls: wins over wall ends in the same plane, no flicker
        bbx(r, (-0.202, 0.202), (0.3, 3.8), (-0.202, 0.202), a, 0.02)
        bbx(r, (-0.2038, 0.2038), (0, 0.4), (-0.2038, 0.2038), b, 0.01)
        bx(r, (-0.2038, 0.2038), (3.78, 4), (-0.2038, 0.2038), b if s != "Metal" else "steel")
        for k in range(4):                                      # scraped hazard paint at the foot
            y = 0.5 + k * 0.24
            for z0, z1 in ((0.202, 0.2037), (-0.202, -0.2037)):
                plate(r, [(-0.16, y), (0.16, y + 0.1), (0.16, y + 0.2), (-0.16, y + 0.1)], z0, z1, "yellow", sides=False)
        if s == "Brick":
            for y in (1.7, 2.3, 2.9, 3.4):
                bx(r, (-0.2038, 0.2038), (y, y + 0.1), (-0.2038, 0.2038), "brick")
        col(r, "Pillar", (-0.2, 0.2), (0, 4), (-0.2, 0.2))
    return build


def wall_inner(w):
    def build(r):
        rng = random.Random(f"in{w}")
        h = w / 2
        bx(r, (-h, h), (0, 3), (-0.08, 0.08), "plaster", top="concrete_d")
        for s in (-1, 1):
            z = sorted((s * 0.08, s * 0.094))
            bx(r, (-h, h), (0.1, 1.5), z, "chalk", skip="LRD" + ("B" if s > 0 else "F"))
            bx(r, (-h, h), (0, 0.12), sorted((s * 0.08, s * 0.1)), "concrete_d", skip="LRD")
            bx(r, (-h, h), (1.5, 1.57), sorted((s * 0.08, s * 0.1)), "blue", skip="LR")
            zz = s * 0.0955
            for k in range(1, 5):                               # tile joints
                plate(r, rect(-h, h, 0.12 + k * 0.28 - 0.008, 0.12 + k * 0.28 + 0.008), zz - s * 0.01, zz, "plaster", sides=False)
            for k in range(1, int(w / 0.4)):
                plate(r, rect(-h + k * 0.4 - 0.008, -h + k * 0.4 + 0.008, 0.12, 1.5), zz - s * 0.01, zz, "plaster", sides=False)
            for k in range(int(w * 1.5)):                       # missing and dirty tiles
                i, j = rng.randrange(int(w / 0.4)), rng.randrange(4)
                x, y = -h + i * 0.4, 0.12 + j * 0.28
                plate(r, rect(x + 0.01, x + 0.39, y + 0.01, y + 0.27), zz, s * 0.0975, rng.choice(["concrete", "plaster", "straw"]), sides=False)
            fallen(r, s * w * 0.2, 1.75, s * 0.08, s * 0.0968, 0.7)
            streak(r, -s * w * 0.25, 3.0, 0.9, 0.35, s * 0.088, "straw", s)
        bx(r, (-h, h), (2.94, 3), (-0.1, 0.1), "concrete_d")
        col(r, "Wall", (-h, h), (0, 3), (-0.1, 0.1))
    return build


# ---------------------------------------------------------------- decks, rails, stairs

def grid_top(r, name, xs, zs, tone, mats, y=0.0):
    vs = [(x, y, z) for x in xs for z in zs]
    n = len(zs)
    fs = [((i * n + j, i * n + j + 1, (i + 1) * n + j + 1, (i + 1) * n + j), (0, 1, 0), tone(i, j))
          for i in range(len(xs) - 1) for j in range(len(zs) - 1)]
    return mesh(name, vs, fs, mats, r)


def deck_concrete(w, d):
    def build(r):
        a, b = w / 2, d / 2
        n = "Deck_Slab"

        def cuts(h):
            out = [-h]
            k = -h
            while k < h - 0.01:                                 # panels of 2 m, joints of 3 cm in the surface itself
                out += [k + 0.015, k + 0.55, k + 1.3, k + 1.985, k + 2.0]
                k += 2.0
            return out
        xs, zs = cuts(a), cuts(b)
        rng = random.Random(f"deck{w}{d}")

        def tone(i, j):
            if i % 5 in (0, 4) or j % 5 in (0, 4):
                return 1
            return 2 if rng.random() < 0.07 else 0
        grid_top(r, n, xs, zs, tone, ["concrete", "concrete_d", "asphalt"])
        bx(r, (-a, a), (-0.14, 0), (-b, b), "concrete", n, skip="TD")
        bx(r, (-a, a), (-0.3, -0.14), (-b, b), "steel_d", n, skip="T")          # steel edge beam
    return build


def deck_grate(w, d, name="Deck_Grate"):
    def build(r):
        a, b = w / 2, d / 2
        bx(r, (-a, a), (-0.3, -0.05), (-b, b), "steel_d", name, top="slag")
        for s in (-1, 1):                                       # flat frame, flush with the bars
            bx(r, sorted((s * a, s * (a - 0.07))), (-0.05, 0), (-b, b), "steel", name, skip="D")
            bx(r, (-a + 0.07, a - 0.07), (-0.05, 0), sorted((s * b, s * (b - 0.07))), "steel", name, skip="DLR")
        n = round(w / 0.2)
        for k in range(1, n):
            x = -a + k * w / n
            bx(r, (x - 0.035, x + 0.035), (-0.05, 0), (-b + 0.07, b - 0.07), "rust" if k % 9 == 4 else "steel", name, skip="DFB")
        for k in range(1, round(d)):
            z = -b + k * d / round(d)
            bx(r, (-a + 0.07, a - 0.07), (-0.05, -0.006), (z - 0.04, z + 0.04), "steel_d", name, skip="DLR")
    return build


def catwalk(r):
    deck_grate(3.2, 4)(r)


def rail(w):
    def build(r):
        h = w / 2
        xs = [-h + 0.03, h - 0.03] + ([0] if w >= 2 else [])
        for x in xs:
            bx(r, (x - 0.03, x + 0.03), (0, 1.06), (-0.03, 0.03), "steel_d", skip="DT")
            bx(r, (x - 0.03 if x > -h + 0.05 else -h, x + 0.03 if x < h - 0.05 else h), (0, 0.03), (-0.05, 0.05), "steel_d", skip="D")
        bx(r, (-h, h), (1.03, 1.1), (-0.04, 0.04), "yellow")
        bx(r, (-h, h), (0.76, 0.81), (-0.022, 0.022), "steel", skip="LR")
        bx(r, (-h, h), (0.05, 0.55), (-0.015, 0.015), "sheet", skip="LR")
        for z0, z1 in ((0.015, 0.021), (-0.015, -0.021)):
            rng = random.Random(3)
            for x in ([-0.55, 0.35] if w >= 2 else [0.1]):
                plate(r, blob_pts(rng, x, 0.2, 0.22, 0.12, 6), z0, z1, "rust", sides=False)
            plate(r, rect(-h * 0.35, -h * 0.35 + 0.25, 1.045, 1.085), z0 * 2.7, z1 * 2, "steel_d", sides=False)
        col(r, "Rail", (-h, h), (0, 1.1), (-0.05, 0.05))
    return build


RUN, RISE = 7.0, 4.0


def on_ramp(z):
    return (z + RUN / 2) * RISE / RUN


def stair(kind):
    steel = kind == "Steel"

    def build(r):
        hz, t = RUN / 2, 0.08 if steel else 0.16
        # Deck_Ramp: the walkable face, exactly (z -3.5, y 0) to (z 3.5, y 4)
        prof(r, [(-hz, 0), (hz, RISE), (hz, RISE - 0.25), (-hz + 0.44, 0)], (-1.2 + 0.002, 1.2 - 0.002),
             "steel_d" if steel else "concrete_d", "Deck_Ramp")
        n = 20
        d, k = RUN / n, RISE / n
        w = 1.2 - t
        # steps for the look only: each crosses the ramp in its middle, so feet never sink more than half a riser
        for i in range(n):
            z, y = -hz + i * d, k * (i + 0.5)
            bx(r, (-w, w), (max(0, y - k), y), (z, z + d), "steel" if steel else "concrete", skip="DBLR")
            bx(r, (-w, w), (y - 0.045, y + 0.006), (z - (0.0 if i == 0 else 0.015), z + 0.05), "yellow" if i in (0, n - 1) else ("rust" if steel else "plaster"), skip="DBLR")
        for s in (-1, 1):
            x = sorted((s * 1.2, s * (1.2 - t)))
            xi = sorted((s * 1.19, s * (1.19 - 0.05)))
            if steel:
                prof(r, [(-hz, 0), (hz, RISE - 0.35), (hz, RISE + 0.12), (-hz, 0.12)], x, "steel_d")     # stringer
                prof(r, [(-hz + 0.1, 0.1 + 0.12), (hz - 0.1, RISE + 0.0), (hz - 0.1, RISE + 0.5), (-hz + 0.1, 0.62)], sorted((s * 1.175, s * 1.15)), "sheet")
                for j in range(6):
                    z = -hz + 0.05 + j * (RUN - 0.1) / 5
                    y = on_ramp(z)
                    bx(r, xi, (max(0, y - 0.1), y + 1.05), (z - 0.03, z + 0.03), "steel_d", skip="D")
                prof(r, [(-hz, 1.03), (hz, RISE + 1.03), (hz, RISE + 1.1), (-hz, 1.1)], x, "yellow")
                prof(r, [(-hz, 0.78), (hz, RISE + 0.78), (hz, RISE + 0.83), (-hz, 0.83)], xi, "steel")
                # sheet skirt: the space below the flight is closed
                prof(r, [(-hz + 0.7, 0), (hz - 0.02, 0), (hz - 0.02, RISE - 0.4)], sorted((s * 1.13, s * 1.1)), "sheet_r")
                for z in (-0.8, 0.9, 2.5):
                    bx(r, sorted((s * 1.18, s * 1.13)), (0, on_ramp(z) - 0.3), (z - 0.05, z + 0.05), "steel_d", skip="DT")
            else:
                prof(r, [(-hz, 0), (hz, 0), (hz, RISE + 1.02), (-hz, 1.02)], x, "concrete")
                xc = sorted((s * 1.2, s * (1.2 - t - 0.03)))
                prof(r, [(-hz, 1.02), (hz, RISE + 1.02), (hz, RISE + 1.1), (-hz, 1.1)], xc, "concrete_d")
                rng = random.Random(8 + s)
                for z, dy in ((-2.2, 0.5), (0.4, -0.6), (2.0, -2.2), (2.6, 0.3)):                        # spalls and rust runs outside
                    y = on_ramp(z) + dy
                    o = blob_pts(rng, z, y, 0.4, 0.26, 7)
                    xin = s * (1.2 - t) - s * 0.006
                    if dy > 0:
                        mesh("Body", [(xin, b, a) for a, b in o], [(tuple(range(7)), (-s, 0, 0), 0)], "plaster", r)
            # cheek collider: 1.1 m above the ramp, kept inside the 7 m run
            ang = math.atan2(RISE, RUN)
            hh = 1.1 * math.cos(ang)
            ln = math.hypot(RUN, RISE) - hh * math.tan(ang)
            c = (s * (1.2 - t / 2), RISE / 2 + 0.55, 0)
            bev.box("COL_Cheek", (t, hh, ln), c, m("col"), r, bevel=0, rot=(-math.degrees(ang), 0, 0))
        if steel:
            bx(r, (-1.1, 1.1), (0, RISE - 0.45), (hz - 0.04, hz - 0.01), "sheet_r", skip="DT")
        else:
            bx(r, (-w, w), (0, RISE - 0.2), (hz - 0.03, hz), "concrete", skip="DT")
    return build


def gallery_post(r):
    for z in (-1, 1):                                           # I-beam: two flanges and the web
        bx(r, (-0.15, 0.15), (0.05, 3.55), sorted((z * 0.15, z * 0.12)), "steel_d", skip="DT")
    bx(r, (-0.02, 0.02), (0.05, 3.55), (-0.12, 0.12), "steel_d", skip="DTFB")
    bbx(r, (-0.2, 0.2), (0, 0.06), (-0.2, 0.2), "rust", 0.015)
    bbx(r, (-0.2, 0.2), (3.55, 3.7), (-0.2, 0.2), "steel", 0.015)
    for z0, z1 in ((0.15, 0.156), (-0.15, -0.156)):
        for k in range(4):
            y = 0.25 + k * 0.28
            plate(r, [(-0.15, y), (0.15, y + 0.12), (0.15, y + 0.26), (-0.15, y + 0.14)], z0, z1, "yellow", sides=False)
        plate(r, blob_pts(random.Random(4), 0.02, 2.3, 0.1, 0.3, 6), z0, z1, "rust", sides=False)
        bx(r, (x - 0.025, x + 0.025), (0.06, 0.1), (z - 0.025, z + 0.025), "steel", skip="D") if abs(z) < 0.1 else None
    col(r, "Post", (-0.2, 0.2), (0, 3.7), (-0.2, 0.2))


# ---------------------------------------------------------------- roofs (all parts Deco_Roof_*)

RB, RG = "Deco_Roof_Body", "Deco_Roof_Glass"


def slope(r, p0, p1, x, dy, mat, name=RB, hint=(0, 1, 0)):
    """Sheet strip between two (z, y) points, raised by dy, x = (min, max)."""
    vs = [(x[0], p0[1] + dy, p0[0]), (x[1], p0[1] + dy, p0[0]), (x[1], p1[1] + dy, p1[0]), (x[0], p1[1] + dy, p1[0])]
    return mesh(name, vs, [((0, 1, 2, 3), hint, 0)], mat, r)


def seam(r, p0, p1, x, mat, h=0.05):
    prof_strip = [(x - 0.03, 0), (x - 0.03, h), (x + 0.03, h), (x + 0.03, 0)]
    vs = [(a, p[1] + b, p[0]) for p in (p0, p1) for a, b in prof_strip]
    fs = [((0, 1, 5, 4), (-1, 0, 0), 0), ((1, 2, 6, 5), (0, 1, 0), 0), ((2, 3, 7, 6), (1, 0, 0), 0)]
    mesh(RB, vs, fs, mat, r)


def roof_metal(r):
    rng = random.Random(21)
    prof(r, [(-4, 0), (4, 0), (4, 0.14), (0, 0.84), (-4, 0.14)], (-4, 4), "steel_d", RB)
    tones = ["sheet", "sheet", "sheet", "steel_d", "sheet_r"]
    for s in (-1, 1):
        eave, ridge = (s * 4, 0.14), (s * 0.12, 0.82)
        mid = (s * 2.1, 0.14 + 0.7 * (1.9 / 4))
        for k in range(8):
            x = (-4 + k, -3 + k)
            tone = rng.choice(tones)
            if k in (2, 5):                                     # skylight strip in the lower half
                slope(r, eave, mid, x, 0.02, "Glow_Window", RG)
                slope(r, mid, ridge, x, 0.02, "sheet")
                slope(r, (mid[0] + s * 0.05, mid[1] - 0.009), (mid[0] - s * 0.05, mid[1] + 0.009), x, 0.05, "steel_d")
            else:
                slope(r, eave, mid, x, 0.02, "rust" if (k, s) == (6, -1) else tone)
                slope(r, mid, ridge, x, 0.02, tone)
            seam(r, eave, ridge, -4 + k + (0.03 if k == 0 else 0), "steel")
        seam(r, eave, ridge, 3.97, "steel")
        bx(r, (-4, 4), (0.08, 0.2), sorted((s * 4, s * 3.86)), "rust", RB, skip="D")        # gutter
    bx(r, (-4, 4), (0.8, 0.93), (-0.16, 0.16), "steel_d", RB, skip="D")                     # ridge cap
    for x in (-2.2, 2.2):                                                                    # ridge vents
        bx(r, (x - 0.55, x + 0.55), (0.85, 1.1), (-0.3, 0.3), "sheet_r", RB, skip="D")
        bx(r, (x - 0.65, x + 0.65), (1.1, 1.2), (-0.42, 0.42), "steel_d", RB)


def roof_saw(r):
    """Two sawteeth. The glass looks to -z, towards the game camera."""
    rng = random.Random(5)
    for z0 in (-4, 0):
        top, low = (z0 + 0.25, 2.12), (z0 + 4, 0.22)
        prof(r, [(z0 + 0.1, 0), (z0 + 4, 0), (z0 + 4, 0.2), (z0 + 0.25, 2.1), (z0 + 0.1, 2.1)], (-4, 4), "steel_d", RB)
        for k in range(8):
            slope(r, top, low, (-4 + k, -3 + k), 0.015, rng.choice(["sheet", "sheet", "sheet_r", "steel_d"]))
            if k % 2 == 0:
                seam(r, top, low, -4 + k + (0.03 if k == 0 else 0), "steel")
        bx(r, (-4, 4), (0, 0.42), (z0, z0 + 0.1), "concrete", RB, skip="DF")                 # curb
        bx(r, (-4, 4), (2.0, 2.2), (z0 + 0.02, z0 + 0.3), "steel_d", RB, skip="")            # head flashing
        # glass band with bars; two dark holes
        for k in range(8):
            x0, x1 = -4 + k, -3 + k
            for j, (a, b) in enumerate(((0.42, 1.21), (1.21, 2.0))):
                hole = (k, j, z0) in ((2, 1, -4), (5, 0, 0), (6, 0, 0))
                plate(r, rect(x0, x1, a, b), z0 + 0.1, z0 + 0.085, "slag" if hole else "Glow_Window", RB if hole else RG, sides=False)
            if k:
                bx(r, (x0 - 0.035, x0 + 0.035), (0.42, 2.0), (z0 + 0.04, z0 + 0.1), "rust", RB, skip="DTF")
        bx(r, (-4, 4), (1.18, 1.24), (z0 + 0.05, z0 + 0.1), "rust", RB, skip="LRF")
        bx(r, (-4, 4), (0.2, 0.3), (z0 + 3.88, z0 + 4), "rust", RB, skip="D")                # valley gutter


def roof_flat(r):
    rng = random.Random(9)
    bx(r, (-4, 4), (0, 0.16), (-4, 4), "concrete_d", RB, skip="T")
    xs, zs = [-4, -2.67, -1.33, 0, 1.33, 2.67, 4], [-4, 0.6, 4]
    grid_top(r, RB, xs, zs, lambda i, j: (i + j) % 2 if rng.random() < 0.8 else 2, ["asphalt", "concrete_d", "slag"], 0.16)
    for x in xs[1:-1]:                                          # welded felt joints
        bx(r, (x - 0.05, x + 0.05), (0.16, 0.185), (-4, 4), "slag", RB, skip="DFB")
    for x, z, a, b in ((-2.2, -1.6, 0.8, 0.5), (1.9, 2.1, 0.9, 0.7), (2.8, -2.7, 0.6, 0.5)):
        flat(r, blob_pts(rng, x, z, a, b, 8), 0.16, 0.2, "concrete", RB)
    bbx(r, (-3.2, -2.1), (0.16, 0.36), (1.6, 2.7), "steel_d", 0.02, RB)                      # hatch
    bbx(r, (-3.1, -2.2), (0.34, 0.4), (1.7, 2.6), "sheet", 0.02, RB)
    bbx(r, (0.3, 1.2), (0.16, 0.4), (-2.6, -1.7), "sheet_r", 0.02, RB)                       # vent box
    for k in range(3):
        bx(r, (0.38, 1.12), (0.21 + k * 0.055, 0.235 + k * 0.055), (-2.62, -2.59), "slag", RB, skip="F")
    seg(r, (-0.4, 0.25, -4), (-0.4, 0.25, 4), 0.12, 0.12, "rust", RB)                        # pipe run
    for z in (-3, -0.8, 1.4, 3.4):
        bx(r, (-0.55, -0.25), (0.16, 0.2), (z - 0.08, z + 0.08), "concrete", RB, skip="D")


# ---------------------------------------------------------------- cooling tower

def cooling_tower(r):
    rng = random.Random(77)
    gate = 14.0
    angs = [0, gate] + [gate + (90 - gate) * k / 6 for k in range(1, 7)] + [90 + 90 * k / 7 for k in range(1, 8)]
    angs += [360 - a for a in reversed(angs[:-1])]              # 0..180 mirrored, the last one is 360
    n = len(angs) - 1

    def rad(y):
        return 7.92 - 1.25 * (y / 9.0) ** 0.85
    tops = [rng.uniform(5.9, 8.7) for _ in range(n)]
    for i in range(1, n, 5):
        tops[i] = rng.uniform(5.8, 6.4)
    tops[9], tops[10], tops[0] = 9.0, 8.8, 7.4
    tops.append(tops[0])

    def pt(i, y, off=0.0):
        a = math.radians(angs[i])
        q = rad(y) - off
        return (q * math.cos(a), y, q * math.sin(a))
    for q in range(4):
        name = f"Wall_Q{q}"
        for i in range(n):
            mid = (angs[i] + angs[i + 1]) / 2
            if int(mid // 90) != q:
                continue
            door = mid < gate or mid > 360 - gate
            c = math.radians(mid)
            out = (math.cos(c), 0, math.sin(c))
            inn = (-out[0], 0, -out[2])
            ya, yb = tops[i], tops[i + 1]
            rows = [(0, 0), (1.1, 1.1), (3.4, 3.4), (5.4, 5.4), (ya, yb)]
            for j in range(2 if door else 0, 4):
                (a0, b0), (a1, b1) = rows[j], rows[j + 1]
                vs = [pt(i, a0), pt(i + 1, b0), pt(i + 1, b1), pt(i, a1), pt(i, a0, 0.6), pt(i + 1, b0, 0.6), pt(i + 1, b1, 0.6), pt(i, a1, 0.6)]
                shade = 1 if j == 0 or rng.random() < 0.25 else (2 if j == 3 and rng.random() < 0.2 else 0)
                fs = [((0, 1, 2, 3), out, shade), ((4, 5, 6, 7), inn, 1 if j else 3)]
                if j == 3:
                    fs.append(((3, 2, 6, 7), (0, 1, 0), 2))
                if door and j == 2:
                    fs.append(((0, 1, 5, 4), (0, -1, 0), 1))
                mesh(name, vs, fs, ["concrete", "concrete_d", "plaster", "slag"], r)
            if not door or i == 0:                              # meridian rib at the start of the column
                if i == 0:
                    continue
                a = math.radians(angs[i])
                tx, tz = -math.sin(a) * 0.09, math.cos(a) * 0.09
                ys = [0, 3.4, 5.4, tops[i] - 0.15]
                for y0, y1 in zip(ys, ys[1:]):
                    p0, p1, o0, o1 = pt(i, y0), pt(i, y1), pt(i, y0, -0.08), pt(i, y1, -0.08)
                    vs = [(p[0] + s * tx, p[1], p[2] + s * tz) for p in (p0, o0, o1, p1) for s in (-1, 1)]
                    fs = [((2, 3, 5, 4), (math.cos(a), 0, math.sin(a)), 0), ((0, 2, 4, 6), (-tx, 0, -tz), 0), ((1, 3, 5, 7), (tx, 0, tz), 0)]
                    mesh(name, vs, fs, "concrete_d", r)
            # soot run from the broken edge
            if not door and rng.random() < 0.6:
                y1, y0 = min(ya, yb) - 0.05, rng.uniform(3.6, 5.0)

                def mix(t, y, e=-0.012):
                    a, b = pt(i, y, e), pt(i + 1, y, e)
                    return tuple(a[k] + (b[k] - a[k]) * t for k in range(3))
                ym = 5.4
                mesh(name, [mix(0.25, y1), mix(0.8, y1), mix(0.7, ym), mix(0.3, ym)], [((0, 1, 2, 3), out, 0)], "slag", r)
                mesh(name, [mix(0.3, ym), mix(0.7, ym), mix(0.55, y0), mix(0.4, y0)], [((0, 1, 2, 3), out, 0)], "slag", r)
        # bent reinforcement and lumps on the broken rim
    for i in range(1, n):
        a = math.radians(angs[i])
        for k in range(2):
            x, y, z = pt(i, tops[i] - 0.2, 0.18 + k * 0.25)
            lean = rng.uniform(-0.35, 0.35)
            h = min(rng.uniform(0.35, 0.9), 9.0 - tops[i] + 0.15)
            if h > 0.25:
                seg(r, (x, y, z), (x - math.sin(a) * lean, y + h, z + math.cos(a) * lean), 0.045, 0.045, "rust_l", "Deco_Debris")
        if i % 3 == 0 and tops[i] < 8.3:
            x, y, z = pt(i, tops[i], 0.3)
            bev.blob("Deco_Debris", (0.42, 0.26, 0.42), (x, y + 0.05, z), [m("concrete_d"), m("concrete"), m("plaster")], r, seed=i, subdiv=1)
    # faded warning band, doorway frame (clear width 3.5 m)
    for s in (-1, 1):
        bbx(r, (6.95, 8.0), (0, 3.4), sorted((s * 1.75, s * 2.05)), "steel_d", 0.03, "Gate_Frame")
        for k in range(5):
            y = 0.2 + k * 0.34
            za, zb = sorted((s * 1.78, s * 2.02))
            mesh("Gate_Frame", [(8.003, y, za), (8.003, y + 0.14, zb), (8.003, y + 0.3, zb), (8.003, y + 0.16, za)], [((0, 1, 2, 3), (1, 0, 0), 0)], "yellow", r)
        col(r, "Jamb", (6.95, 8.0), (0, 3.4), sorted((s * 1.75, s * 2.05)))
    bbx(r, (6.95, 8.0), (3.4, 3.75), (-2.05, 2.05), "steel_d", 0.03, "Gate_Frame")
    bx(r, (7.9, 8.0), (3.8, 3.92), (-0.4, 0.4), "Glow_Lamp", "Glow_Lamp")
    for i in range(1, n - 1):                                   # ring of wall colliders without the doorway
        a0, a1 = math.radians(angs[i]), math.radians(angs[i + 1])
        c = (a0 + a1) / 2
        q = 7.55 * math.cos((a1 - a0) / 2)
        bev.box("COL_Ring", (0.62, 6.0, 2 * 7.85 * math.sin((a1 - a0) / 2) + 0.05), (q * math.cos(c), 3.0, q * math.sin(c)),
                m("col"), r, bevel=0, rot_y=-math.degrees(c))


# ---------------------------------------------------------------- yard and backdrop

def barbed(r, w, y0=3.35):
    """Angled arms and three wires up to y 4."""
    n = round(w / 2)
    for k in range(n + 1):
        x = max(-w / 2 + 0.03, min(w / 2 - 0.03, -w / 2 + k * w / n))
        seg(r, (x, y0, 0.0), (x, 3.97, 0.2), 0.05, 0.05, "steel_d")
    for t in (0.3, 0.63, 0.98):
        y, z = y0 + (3.985 - y0) * t, 0.2 * t
        bx(r, (-w / 2, w / 2), (y - 0.014, y + 0.014), (z - 0.014, z + 0.014), "rust", skip="LR")
        for k in range(int(w * 1.25)):                          # barbs
            x = -w / 2 + 0.4 + k * 0.8
            seg(r, (x - 0.05, y - 0.04, z), (x + 0.05, y + (0.012 if t > 0.9 else 0.05), z), 0.015, 0.015, "steel")


def yard_wall(r):
    rng = random.Random(31)
    bx(r, (-4, 4), (0, 3.2), (-0.13, 0.13), "concrete_d")
    for s in (-1, 1):                                           # cast panels on both faces
        for k in range(4):
            a = -4 + 2 * k
            for y0, y1 in ((0.32, 1.7), (1.74, 3.16)):
                prism_panel(r, a + 0.16, a + 1.84, y0, y1, s * 0.13, s * 0.17, "concrete" if rng.random() < 0.8 else "plaster")
        for x, y, ln in ((-3.1, 3.2, 1.2), (-0.7, 3.2, 0.7), (1.4, 3.2, 1.6), (3.3, 3.2, 0.8)):
            streak(r, x, y, ln, 0.34, s * 0.178, "concrete_d", s)
        streak(r, 0.6, 1.72, 0.9, 0.16, s * 0.178, "rust", s)
        bx(r, (-4, 4), (0, 0.3), sorted((s * 0.13, s * 0.25)), "concrete_d", skip="D")
    for k in range(5):
        x0, x1 = max(-4, -4 + 2 * k - 0.13), min(4, -4 + 2 * k + 0.13)
        bx(r, (x0, x1), (0, 3.3), (-0.2, 0.2), "concrete_d", skip="D")
    bx(r, (-4, 4), (3.2, 3.36), (-0.2, 0.2), "concrete", skip="")
    o = blob_pts(rng, 2.4, 2.9, 0.5, 0.3, 7)                    # bricked-up breach
    plate(r, o, 0.17, 0.184, "brick")
    barbed(r, 8)
    col(r, "Wall", (-4, 4), (0, 4), (-0.25, 0.25))


def yard_gate(r):
    """Closed double gate, 8 m, between concrete posts."""
    for s in (-1, 1):
        bbx(r, sorted((s * 4, s * 3.55)), (0, 3.6), (-0.242, 0.242), "concrete", 0.03)
        bx(r, sorted((s * 4, s * 3.5)), (3.6, 3.72), (-0.25, 0.25), "concrete_d")
        for k in range(4):
            y = 0.25 + k * 0.32
            a, b = sorted((s * 3.93, s * 3.62))
            plate(r, [(a, y), (b, y + 0.12), (b, y + 0.28), (a, y + 0.16)], 0.24, 0.2495, "yellow", sides=False)
            plate(r, [(a, y), (b, y + 0.12), (b, y + 0.28), (a, y + 0.16)], -0.24, -0.2495, "yellow", sides=False)
        bx(r, sorted((s * 3.9, s * 3.65)), (3.72, 3.88), (-0.12, 0.12), "Glow_Lamp", "Glow_Lamp", skip="D")
        bx(r, sorted((s * 3.95, s * 3.6)), (3.88, 4.0), (-0.17, 0.17), "steel_d")
        g = "Gate_L" if s < 0 else "Gate_R"
        a, b = sorted((s * 3.53, s * 0.02))
        bx(r, (a, b), (0.12, 3.3), (-0.02, 0.02), "blue", g)
        for y0, y1 in ((0.1, 0.24), (1.62, 1.76), (3.2, 3.34)):
            bx(r, (a, b), (y0, y1), (-0.08, 0.08), "steel_d", g)
        for x in (a, (a + b) / 2 - 0.05, b - 0.1):
            bx(r, (x, x + 0.1), (0.1, 3.34), (-0.075, 0.075), "steel_d", g)
        for zz in (-0.05, 0.05):
            seg(r, (a + 0.1, 0.24, zz), (b - 0.1, 1.62, zz), 0.05, 0.08, "steel", g)
        rng = random.Random(12 + s)
        for z0, z1 in ((0.02, 0.028), (-0.02, -0.028)):
            for x, y in ((a + 0.9, 0.55), (b - 0.8, 2.1), (a + 0.6, 2.9)):
                plate(r, blob_pts(rng, x, y, 0.5, 0.25, 7), z0, z1, "rust", g, sides=False)
        for k in range(7):                                      # spikes
            x = a + 0.3 + k * 0.48
            bev.cyl(g, 0.045, 0.3, (x, 3.48, 0), m("steel_d"), r, verts=4, r2=0.0)
    bbx(r, (-0.32, 0.32), (1.35, 1.95), (0.08, 0.14), "red", 0.01)                         # welded stop sign and chain
    bx(r, (-0.24, 0.24), (1.61, 1.69), (0.14, 0.15), "chalk", skip="B")
    bx(r, (-0.45, 0.45), (1.1, 1.18), (-0.12, 0.12), "rust")
    col(r, "Gate", (-4, 4), (0, 4), (-0.25, 0.25))


def _lit(r, spots, z=3.0):
    for x, y in spots:
        plate(r, rect(x, x + 0.7, y, y + 0.5), z - 0.02, z, "Glow_Lamp", "Glow_Lamp", sides=False)
        plate(r, rect(x, x + 0.7, y, y + 0.5), -z + 0.02, -z, "Glow_Lamp", "Glow_Lamp", sides=False)


def skyline(k):
    def build(r):
        D, E = "slag", "asphalt"
        if k == "A":                                            # sawtooth hall with two chimneys
            bx(r, (-10, 10), (0, 5), (-3, 3), D, skip="D")
            for i in range(4):
                x = -10 + 5 * i
                mesh("Body", [(a, b, c) for c in (-3, 3) for a, b in ((x, 5), (x + 5, 5), (x, 7.2))],
                     [((0, 1, 2), (0, 0, -1), 0), ((3, 4, 5), (0, 0, 1), 0), ((1, 2, 5, 4), (1, 1, 0), 0), ((0, 2, 5, 3), (-1, 0, 0), 0)], E, r)
            cyl(r, 0.75, 7.5, (-5.5, 8.25, 1), E, verts=6, r2=0.5)
            cyl(r, 0.65, 5.5, (4, 7.6, -1), D, verts=6, r2=0.45)
            _lit(r, [(-8, 3), (1, 3.4)])
        elif k == "B":                                          # power plant: two cooling towers and a block
            for x, h in ((-6.6, 11), (0.4, 9.4)):
                bev.loft("Body", [(0, 3.0 if x > 0 else 3.0, 0, 0), (h * 0.65, 2.0, 0, 0), (h, 2.3, 0, 0)], (x, 0, 0), m(E), r, sides=8)
            bx(r, (-10, 10), (0, 2.2), (-3, 3), D, skip="D")
            bx(r, (4.4, 10), (0, 7), (-2.6, 2.6), D, skip="D")
            cyl(r, 0.6, 5, (8.6, 9.5, 0), E, verts=6, r2=0.45)
            _lit(r, [(5.6, 5), (7.6, 5)], 2.61)
        elif k == "C":                                          # refinery: columns, tank, pipe bridge
            bx(r, (-10, 10), (0, 1.6), (-3, 3), D, skip="D")
            cyl(r, 2.9, 6, (-7.0, 3, 0), E, verts=10)
            for x, h, q in ((-2.6, 12, 0.8), (-0.4, 9.5, 1.0), (2.2, 10.6, 0.7)):
                cyl(r, q, h, (x, h / 2, 0), E if h > 10 else D, verts=6)
            bx(r, (-7, 9.2), (4.4, 5.2), (-0.8, 0.8), D)
            for x in (5, 9):
                bx(r, (x - 0.3, x + 0.3), (0, 4.4), (-0.6, 0.6), D, skip="DT")
            bx(r, (3.8, 4.2), (0, 11.4), (-0.2, 0.2), D, skip="D")
            _lit(r, [(-0.75, 7.6)], 1.02)
        else:                                                   # ironworks: furnace, skip bridge, crane
            bx(r, (-10, 2), (0, 5.6), (-3, 3), D, skip="D")
            bev.loft("Body", [(0, 2.6, 0, 0), (6, 2.6, 0, 0), (9, 1.6, 0, 0), (10.6, 1.5, 0, 0)], (-3, 0, 0), m(E), r, sides=8)
            bx(r, (-4.1, -1.9), (10.4, 12), (-1, 1), D)
            seg(r, (7.8, 0.4, 0), (-1.8, 10.8, 0), 1.0, 0.7, E)
            bx(r, (4.6, 10), (0, 3.4), (-3, 3), D, skip="D")
            bx(r, (8.6, 9.2), (0, 10), (-0.4, 0.4), E, skip="D")
            bx(r, (4.0, 10), (10, 10.7), (-0.4, 0.4), E)
            _lit(r, [(-8, 3.6), (5.6, 2.0)])
    return build


# ---------------------------------------------------------------- rails (along x)

def _rail_pair(r, y0, y1, hx=4.0):
    for z in (-0.75, 0.75):
        bx(r, (-hx, hx), (y0, y1 - 0.03), (z - 0.045, z + 0.045), "rust", skip="D")
        bx(r, (-hx, hx), (y1 - 0.03, y1), (z - 0.04, z + 0.04), "steel", skip="D")


def rail_track(r):
    rng = random.Random(2)
    prof(r, [(-1.5, 0), (1.5, 0), (1.2, 0.05), (-1.2, 0.05)], (-4, 4), "ballast")
    for i in range(12):
        x = -4 + 0.333 + i * 0.6667
        dz = rng.uniform(-0.05, 0.05)
        bx(r, (x - 0.12, x + 0.12), (0.03, 0.085), (-1.2 + dz, 1.2 + dz), "earth" if i % 4 else "slag", skip="D")
        for z in (-0.75, 0.75):
            bx(r, (x - 0.08, x + 0.08), (0.08, 0.105), (z - 0.11, z + 0.11), "steel_d", skip="D")
    for i in range(14):                                         # stones and dead weeds
        x, z = rng.uniform(-3.8, 3.8), rng.choice((-1, 1)) * rng.uniform(1.0, 1.25)
        flat(r, blob_pts(rng, x, z, 0.13, 0.1, 5), 0.02, 0.07, rng.choice(["concrete", "slag", "straw"]))
    _rail_pair(r, 0.08, 0.15)


def rail_buffer(r):
    """Stands across the track: 2.4 wide (x), 1 deep, train comes from +z."""
    for x in (-0.75, 0.75):
        seg(r, (x, 0.06, 0.38), (x, 1.05, 0.1), 0.14, 0.14, "steel_d")
        seg(r, (x, 0.06, -0.42), (x, 0.95, 0.1), 0.14, 0.14, "rust")
        bx(r, (x - 0.1, x + 0.1), (0, 0.1), (-0.5, 0.5), "steel_d", skip="D")
        cyl(r, 0.17, 0.12, (x, 0.88, 0.42), "steel", rot=(90, 0, 0), verts=8)
        cyl(r, 0.08, 0.2, (x, 0.88, 0.3), "steel_d", rot=(90, 0, 0), verts=6)
    bbx(r, (-1.2, 1.2), (0.65, 1.12), (0.02, 0.24), "earth", 0.02)
    for i in range(5):                                          # red and chalk board
        a = -1.2 + i * 0.48
        bx(r, (a + 0.01, a + 0.47), (0.7, 1.07), (0.22, 0.255), "red" if i % 2 == 0 else "chalk", skip="B")
    bx(r, (-0.1, 0.1), (1.1, 1.2), (0.05, 0.2), "red")
    bx(r, (-1.0, 1.0), (0.0, 0.16), (-0.35, -0.15), "earth", skip="D")
    col(r, "Buffer", (-1.2, 1.2), (0, 1.2), (-0.5, 0.5))


def rail_crossing(r):
    """Level crossing: rails along x, road along z."""
    rng = random.Random(14)
    bx(r, (-4, 4), (0, 0.02), (-4, 4), "asphalt", skip="D")
    for s in (-1, 1):                                           # ramps of patched asphalt, worn stop line
        prof(r, [(s * 4, 0), (s * 1.75, 0), (s * 1.75, 0.075), (s * 1.95, 0.075), (s * 3.95, 0.022)], (-4, 4), "asphalt")
        for i in range(5):
            x = -3.6 + i * 1.5
            slope(r, (s * 2.75, 0.0565), (s * 3.05, 0.0486), (x, x + 1.1 - 0.4 * (i % 2)), 0.006, "chalk", "Body")
        for i in range(4):
            slope(r, (s * 2.1, 0.0737), (s * 2.6, 0.0605), (-3.5 + i * 2, -2.9 + i * 2 + 0.3 * rng.random()), 0.006, "concrete_d", "Body")
    for a, b in ((-1.72, -0.86), (-0.64, 0.64), (0.86, 1.72)):   # planks between the rails
        for i in range(8):
            x = -4 + i
            dy = rng.choice((0, 0, -0.012))
            n = 3 if b - a > 1 else 2
            for j in range(n):
                z0 = a + (b - a) * j / n
                bx(r, (x + 0.012, x + 0.988), (0.02, 0.08 + dy), (z0 + 0.012, z0 + (b - a) / n - 0.012), "earth" if rng.random() < 0.75 else "ballast", skip="D")
    _rail_pair(r, 0.02, 0.1)


def rail_tunnel(r):
    """Portal for three tracks (6 m apart, along z). Opens to +z, dark inside."""
    rng = random.Random(6)
    cw, top = 2.2, 4.4                                          # half clear width, spring height of the arch
    xs = (-6, 0, 6)

    def arch(c, half, n=6, h=0.75):
        return [(c - half * math.cos(math.pi * k / n), top + h * math.sin(math.pi * k / n)) for k in range(n + 1)]
    piers = [(-9, -6 - cw), (-6 + cw, -cw), (cw, 6 - cw), (6 + cw, 9)]
    for a, b in piers:
        bx(r, (a, b), (0, top), (-3, 2.7), "concrete", skip="DT")
        bx(r, (max(-9, a - 0.08), min(9, b + 0.08)), (0, 0.6), (2.2, 2.85), "concrete_d", skip="D")
        for k in range(4):
            y = 0.75 + k * 0.4
            plate(r, [(a + 0.1, y), (b - 0.1, y + 0.2), (b - 0.1, y + 0.4), (a + 0.1, y + 0.2)], 2.7, 2.712, "yellow", sides=False)
        streak(r, (a + b) / 2, top, 1.4, 0.4, 2.713, "slag")
        col(r, "Pier", (a, b), (0, 6), (-3, 2.85))
    for c in xs:
        o = arch(c, cw)
        # front above the opening, vault, voussoir ring, black end
        for (x0, y0), (x1, y1) in zip(o, o[1:]):
            mesh("Body", [(x0, y0, 2.7), (x1, y1, 2.7), (x1, 5.6, 2.7), (x0, 5.6, 2.7)], [((0, 1, 2, 3), (0, 0, 1), 0)], "concrete", r)
            mesh("Body", [(x0, y0, 2.7), (x1, y1, 2.7), (x1, y1, -2.8), (x0, y0, -2.8)], [((0, 1, 2, 3), (c - (x0 + x1) / 2, -1, 0), 0)], "slag", r)
        o2 = arch(c, cw + 0.32, h=1.07)
        for k in range(6):
            q = [o[k], o[k + 1], o2[k + 1], o2[k]]
            plate(r, q, 2.7, 2.82, "brick" if k % 2 else "brick_d")
        plate(r, rect(c - cw, c + cw, 0, top + 0.76), -2.95, -2.8, "slag", sides=False)
        col(r, "End", (c - cw, c + cw), (0, 5), (-3, -2.7))
        bx(r, (c - 0.3, c + 0.3), (5.3, 5.45), (2.82, 2.95), "Glow_Lamp", "Glow_Lamp")
    for a, b in piers:
        bx(r, (a, b), (top, 5.6), (2.5, 2.7), "concrete", skip="DTB")
    bx(r, (-9, 9), (0, 5.6), (-3, -2.96), "concrete_d", skip="DF")
    for s in (-1, 1):
        mesh("Body", [(s * 9, 0, -3), (s * 9, 0, 2.7), (s * 9, 5.6, 2.7), (s * 9, 5.6, -3)], [((0, 1, 2, 3), (s, 0, 0), 0)], "concrete", r)
    bx(r, (-9, 9), (5.5, 5.72), (-3, 3), "concrete_d")                                       # cornice and roof
    bx(r, (-9, 9), (5.72, 6), (2.55, 2.95), "concrete")
    bx(r, (-9, 9), (5.72, 5.8), (-3, 2.55), "earth", skip="DLR")
    for k in range(9):
        flat(r, blob_pts(rng, -7.8 + k * 1.95, rng.uniform(-2, 1.6), rng.uniform(0.6, 1.0), rng.uniform(0.4, 0.8), 7), 5.8, 5.86,
             rng.choice(["straw", "green", "ballast"]))
    for k in range(8):
        x = -8.1 + k * 2.3 + rng.uniform(-0.2, 0.2)
        streak(r, x, 5.5, rng.uniform(0.3, 0.7), 0.4, 2.722, "slag")
    for x in (-3, 3):
        cyl(r, 0.3, 0.1, (x, 5.05, 2.75), "chalk", rot=(90, 0, 0), verts=10)
        bx(r, (x - 0.04, x + 0.04), (4.9, 5.2), (2.79, 2.81), "red", skip="B")


# ---------------------------------------------------------------- table: name -> (build, size (x, height, z), budget)

TABLE = {}
for _s in STYLES:
    for _w in (4, 2, 1):
        TABLE[f"Wall_{_s}_Solid_{_w}"] = (wall_solid(_s, _w), (_w, 4, 0.4), 300)
    TABLE[f"Wall_{_s}_Window_4"] = (wall_window(_s), (4, 4, 0.4), 300)
    for _w in (2, 3, 4, 5, 6):
        TABLE[f"Wall_{_s}_Door_{_w}"] = (wall_door(_s, _w), (_w, 4, 0.4), 700)
    TABLE[f"Wall_{_s}_Parapet_4"] = (wall_parapet(_s), (4, 1.5, 0.4), 300)
    TABLE[f"Wall_Corner_{_s}"] = (wall_corner(_s), (0.4, 4, 0.4), 300)
TABLE.update({
    "Wall_Inner_4": (wall_inner(4), (4, 3, 0.2), 300), "Wall_Inner_2": (wall_inner(2), (2, 3, 0.2), 300),
    "Deck_Concrete_4x4": (deck_concrete(4, 4), (4, 0.3, 4), 300), "Deck_Concrete_2x2": (deck_concrete(2, 2), (2, 0.3, 2), 300),
    "Deck_Grate_4x4": (deck_grate(4, 4), (4, 0.3, 4), 300), "Deck_Grate_2x2": (deck_grate(2, 2), (2, 0.3, 2), 300),
    "Catwalk_4": (catwalk, (3.2, 0.3, 4), 300),
    "Rail_2": (rail(2), (2, 1.1, 0.1), 300), "Rail_1": (rail(1), (1, 1.1, 0.1), 300),
    "Stair_Steel": (stair("Steel"), (2.4, 5.1, 7), 900), "Stair_Concrete": (stair("Concrete"), (2.4, 5.1, 7), 900),
    "Gallery_Post": (gallery_post, (0.4, 3.7, 0.4), 300),
    "Roof_Metal_8x8": (roof_metal, (8, 1.2, 8), 500), "Roof_Saw_8x8": (roof_saw, (8, 2.2, 8), 500),
    "Roof_Flat_8x8": (roof_flat, (8, 0.4, 8), 500),
    "Cooling_Tower_Broken": (cooling_tower, (16, 9, 16), 3000),
    "Yard_Wall_8": (yard_wall, (8, 4, 0.5), 900), "Yard_Gate_8": (yard_gate, (8, 4, 0.5), 900),
    "Rail_Track_8": (rail_track, (8, 0.15, 3), 700), "Rail_Buffer": (rail_buffer, (2.4, 1.2, 1), 500),
    "Rail_Crossing_8": (rail_crossing, (8, 0.1, 8), 900), "Rail_Tunnel": (rail_tunnel, (18, 6, 6), 900),
})
for _k in "ABCD":
    TABLE["Skyline_" + _k] = (skyline(_k), (20, 12, 6), 150)


def is_deck(name):
    return name.startswith(("Deck_", "Catwalk"))


def make(name):
    return joined(name, TABLE[name][0])


def _builder(name):
    return lambda: make(name)


PROPS = {n: _builder(n) for n in TABLE if not is_deck(n)}
DECKS = {n: _builder(n) for n in TABLE if is_deck(n)}
BUDGET = {n: t[2] for n, t in TABLE.items()}
