"""Shared parts of the camp models (tools/blender/camp), in the look of the kit2 raid props.

Conventions
- Unity coordinates like kit2/bev.py: x right, y up, z forward, sizes (x, height, z).
- The camp camera stands at (-x, -z) and looks down 50 degrees: the open side of a model faces -z (and -x),
  back walls stand at +z and +x. Origin = middle of the footprint on the ground.
- Names decide in Unity: Floor*, Wall_*, Prop_* get a collider, Deco_* is only visible, Deco_Roof* gives way when the
  player stands under it, the empty "Interact" is the place to talk to the building.
- Upgrade levels: parts below the empty Level_NN show from level NN on, parts below Until_NN only before level NN
  (Scripts/BaseBuilding/View/BuildingLook.cs).
- Flat colors only. Unity folds all of them into one palette material (CampPalette), so tones cost no draw calls.
"""
import math
import os
import random
import sys

import bmesh
import bpy

TOOLS = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJ = os.path.dirname(os.path.dirname(TOOLS))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)
os.environ.setdefault("DUSTLINE_ROOT", PROJ)

import style  # noqa: E402
style.ACTIVE = True
import lp  # noqa: E402
from kit2 import bev  # noqa: E402
from kit2.bev import box, cyl, prism, blob, patch, loft, seg, grp  # noqa: E402,F401

COLORS = {
    # wood: weathered grey brown, clearly apart from the earth of the plot
    "wood_x": "#3E2C20", "wood_d": "#5E4330", "wood": "#7F5C3E", "wood_l": "#A57F56", "wood_g": "#8C8071", "wood_n": "#C29A66",
    "steel_d": "#3F444B", "steel": "#666D74", "steel_l": "#9AA0A3", "tin": "#8B9296", "tin_d": "#6F767C", "tin_l": "#B4BABB",
    "rust": "#A35A32", "rust_d": "#7A3F26", "rust_l": "#C47B46",
    "canvas": "#C9B68C", "canvas_d": "#A08C64", "canvas_l": "#E2D3AE",
    "red": "#B9402F", "red_d": "#84291F", "cream": "#E9DFC6", "cream_d": "#C4B797",
    "blue": "#3F6C96", "blue_d": "#2B4B6C", "blue_l": "#6E9CC0",
    "green": "#5C7F43", "green_d": "#3E5A2F", "green_l": "#84A65B",
    "olive": "#6B6E3F", "olive_d": "#4A4D2C", "yellow": "#E0AE3A", "yellow_d": "#AD7F24",
    "purple": "#7D5296", "purple_d": "#54366A", "orange": "#D9772F",
    "stone_d": "#69655E", "stone": "#8E8A80", "stone_l": "#B3AEA2", "brick": "#9C543C", "brick_d": "#6E3A2B", "brick_l": "#BB6E50",
    "leather": "#7E4E30", "black": "#24262A", "soot": "#35322F", "paper": "#EFE7D2",
    "earth_d": "#5B4330", "earth": "#7A5B3E", "sand": "#C2A874", "sand_d": "#96804F", "sand_l": "#DCC894",
    "leaf_d": "#34502A", "leaf": "#4E7A33", "leaf_l": "#7DA343", "straw": "#CDAA57",
    "Glow": "#FFC45E", "Glow_hot": "#FF8A2B", "Glass": "#A9D6E4", "Gold": "#E5B545", "Gold_d": "#B0832A", "Silver": "#C9CFD4",
    "water": "#4F8FA8", "tire": "#2C2C2F", "skin": "#C9A57C",
}


def m(key):
    return bev.mat("camp_" + key, COLORS[key])


def ms(*keys):
    return [m(k) for k in keys]


def top_light(f):
    """Tone for a material pair (body, light top)."""
    return 1 if f.normal.y > 0.6 else 0


def three(f):
    """Tone for (dark underside, body, light top)."""
    return 2 if f.normal.y > 0.6 else (0 if f.normal.y < -0.3 else 1)


def level(r, n):
    return grp("Level_%02d" % n, r)


def until(r, n):
    return grp("Until_%02d" % n, r)


# ---------------------------------------------------------------- free sheets (cloth, tin, flags)

def sheet(name, fn, nu, nv, mats, parent, tone=None, t=0.04):
    """A bent plate: fn(u, v) with u, v in 0..1 gives the Unity point; t = thickness downward (0 = both sides, no edge).
    tone(iu, iv) picks the material of a field."""
    bm = bmesh.new()
    grid = [[bm.verts.new(bev.U(*fn(i / nu, j / nv))) for j in range(nv + 1)] for i in range(nu + 1)]
    low = None
    if t > 0:
        low = []
        for i in range(nu + 1):
            row = []
            for j in range(nv + 1):
                x, y, z = fn(i / nu, j / nv)
                row.append(bm.verts.new(bev.U(x, y - t, z)))
            low.append(row)
    mats = mats if isinstance(mats, (list, tuple)) else [mats]

    def add(vs, k):
        f = bm.faces.new(vs)
        f.material_index = k
        return f
    for i in range(nu):
        for j in range(nv):
            k = tone(i, j) if tone else 0
            a, b, c, d = grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]
            add((a, b, c, d), k)
            if low:
                add((low[i][j + 1], low[i + 1][j + 1], low[i + 1][j], low[i][j]), k)
    if low:
        for i in range(nu):
            for j, flip in ((0, True), (nv, False)):
                k = tone(i, min(j, nv - 1)) if tone else 0
                q = (grid[i][j], grid[i + 1][j], low[i + 1][j], low[i][j])
                add(q if not flip else tuple(reversed(q)), k)
        for j in range(nv):
            for i, flip in ((0, False), (nu, True)):
                k = tone(min(i, nu - 1), j) if tone else 0
                q = (grid[i][j], grid[i][j + 1], low[i][j + 1], low[i][j])
                add(q if not flip else tuple(reversed(q)), k)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    else:
        # both sides visible: a second copy facing the other way
        geom = bmesh.ops.duplicate(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:])["geom"]
        bmesh.ops.reverse_faces(bm, faces=[g for g in geom if isinstance(g, bmesh.types.BMFace)])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mt in mats:
        me.materials.append(mt)
    o = bpy.data.objects.new(name, me)
    colls = parent.users_collection
    (colls[0] if colls else bpy.context.collection).objects.link(o)
    o.parent = parent
    return o


def tin_roof(name, x0, x1, z0, y0, z1, y1, parent, mats=None, n=12, seed=0, amp=0.035, patches=1):
    """Corrugated sheets from (z0, y0) to (z1, y1), panels in two tones and a few rusty ones."""
    mats = mats or ms("tin", "tin_d", "tin_l", "rust")
    rng = random.Random(seed)
    cols = [rng.choice((0, 0, 1, 2)) for _ in range(n // 3 + 1)]
    for _ in range(patches):
        cols[rng.randrange(len(cols))] = 3

    def fn(u, v):
        i = round(u * n)
        return (x0 + (x1 - x0) * u, y0 + (y1 - y0) * v + (amp if i % 2 else 0.0), z0 + (z1 - z0) * v)
    return sheet(name, fn, n, 1, mats, parent, tone=lambda i, j: cols[i // 3], t=0.035)


def awning(r, x0, x1, z_back, y_back, z_front, y_front, mats, stripes=8, sag=0.1, name="Deco_RoofCloth", fringe=0.2):
    """Striped cloth roof, hanging a little between its beams, with a scalloped front edge."""
    n = stripes * 2

    def fn(u, v):
        s = math.sin(math.pi * v) * sag * (0.75 + 0.25 * math.cos(2 * math.pi * u * 2))
        return (x0 + (x1 - x0) * u, y_back + (y_front - y_back) * v - s, z_back + (z_front - z_back) * v)
    k = len(mats) // 2 if len(mats) >= 4 else 0

    def tone(i, j):
        c = (i // 2) % 2
        return c + (2 if k and j == 2 else 0)
    sheet(name, fn, n, 3, mats, r, tone=tone, t=0.045)
    if fringe:
        w = (x1 - x0) / n

        def drop(i):
            x = x0 + (i + 0.5) * w
            c = (i // 2) % 2
            prism("Deco_RoofFringe", [(0.018, 0.0), (0.018, -fringe * (0.7 if i % 2 else 1.0)), (-0.018, -fringe * (0.7 if i % 2 else 1.0)), (-0.018, 0.0)],
                  w / 2 - 0.006, (x, y_front + 0.0, z_front - 0.01), mats[c], r)
        for i in range(n):
            drop(i)


# ---------------------------------------------------------------- building parts

def deck(r, w, d, h=0.1, n=8, mats=None, seed=0, frame="wood_x"):
    """Plank floor on a frame: "Floor" carries the collider, the boards lie on it in changing tones."""
    rng = random.Random(seed)
    mats = mats or ms("wood_l", "wood", "wood_g")
    box("Floor", (w, h - 0.03, d), (0, (h - 0.03) / 2, 0), m(frame), r, bevel=0.0)
    bw = d / n
    for i in range(n):
        z = -d / 2 + (i + 0.5) * bw
        dx = rng.uniform(0.0, 0.06)
        split = rng.random() < 0.4
        spans = [(-w / 2 + dx, w / 2 - rng.uniform(0, 0.06))]
        if split:
            c = rng.uniform(-w * 0.25, w * 0.25)
            spans = [(spans[0][0], c - 0.012), (c + 0.012, spans[0][1])]
        for a, b in spans:
            box("Floor_Board", (b - a, 0.035, bw - 0.035), ((a + b) / 2, h - 0.013 + rng.uniform(-0.004, 0.004), z), rng.choice(mats), r, bevel=0.0)


def boards_wall(r, name, a, b, y0, h, parent=None, axis="x", at=0.0, t=0.07, mats=None, n=None, seed=0, ragged=0.1, rails=True, gap=0.02):
    """Wall of upright boards between a and b (along axis), standing at `at` on the other axis. A thin slab with the
    collider name sits inside, boards on both sides of it show uneven ends."""
    p = parent or r
    rng = random.Random(seed)
    mats = mats or ms("wood", "wood_d", "wood_l", "wood_g")
    L = b - a
    n = n or max(3, round(L / 0.27))

    def pos(u, y, off):
        return (u, y, at + off) if axis == "x" else (at + off, y, u)

    def size(l, hh, th):
        return (l, hh, th) if axis == "x" else (th, hh, l)
    box(name, size(L - 0.02, h - ragged - 0.02, 0.03), pos((a + b) / 2, y0 + (h - ragged) / 2, 0), m("wood_x"), p, bevel=0.0)
    for i in range(n):
        w = L / n
        hh = h - rng.uniform(0, ragged)
        box("Deco_Board", size(w - gap, hh, t), pos(a + (i + 0.5) * w, y0 + hh / 2, rng.uniform(-0.006, 0.006)), rng.choice(mats), p, bevel=0.008)
    if rails:
        s = -1
        for f in (0.24, 0.78):
            box("Deco_Rail", size(L, 0.09, 0.045), pos((a + b) / 2, y0 + h * f, s * (t / 2 + 0.02)), m("wood_d"), p, bevel=0.01)


def post(r, x, z, h, w=0.13, y0=0.0, name="Prop_Post", key="wood_d", cap=True, foot=True):
    box(name, (w, h, w), (x, y0 + h / 2, z), ms("wood_x", key, "wood"), r, bevel=0.015, tone=three)
    if foot:
        box("Deco_PostFoot", (w + 0.09, 0.12, w + 0.09), (x, y0 + 0.06, z), m("stone_d"), r, bevel=0.02)
    if cap:
        box("Deco_PostBand", (w + 0.03, 0.05, w + 0.03), (x, y0 + h - 0.14, z), m("steel_d"), r, bevel=0.0)


def brace(r, p0, p1, w=0.07, key="wood_d", name="Deco_Brace"):
    seg(name, p0, p1, w, w, m(key), r, bevel=0.01)


def nails(r, spots, key="steel_l", s=0.03):
    for p in spots:
        box("Deco_Nail", (s, s, s), p, m(key), r, bevel=0.0)


# ---------------------------------------------------------------- props

def crate(r, x, y, z, s=0.7, yaw=0.0, wood=("wood", "wood_l", "wood_d"), h=None, lid=False, mark=None, name="Prop_Crate"):
    g = grp("Crate", r, (x, y, z), rot_y=yaw)
    h = h or s
    box(name, (s - 0.05, h - 0.03, s - 0.05), (0, h / 2, 0), ms(wood[0], wood[0]), g, bevel=0.0)
    e, t = s / 2 - 0.035, 0.07
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_Edge", (t, h, t), (sx * e, h / 2, sz * e), m(wood[2]), g, bevel=0.01)
    for sz in (-1, 1):
        box("Deco_Slat", (s - 0.14, 0.09, 0.03), (0, h * 0.5, sz * (s / 2 - 0.02)), m(wood[2]), g, bevel=0.0)
    for sx in (-1, 1):
        box("Deco_Slat", (0.03, 0.09, s - 0.14), (sx * (s / 2 - 0.02), h * 0.5, 0), m(wood[2]), g, bevel=0.0)
    n = 4
    for i in range(n):
        w = (s - 0.02) / n
        if lid and i == n - 1:
            continue
        box("Deco_Top", (w - 0.02, 0.035, s - 0.01), (-s / 2 + 0.01 + (i + 0.5) * w, h, 0), m(wood[1] if i % 3 else wood[0]), g, bevel=0.0)
    if mark:
        box("Deco_Mark", (s * 0.36, h * 0.26, 0.012), (s * 0.12, h * 0.72, -(s / 2 + 0.004)), m(mark), g, bevel=0.0)
        box("Deco_Mark", (0.012, h * 0.26, s * 0.36), (-(s / 2 + 0.004), h * 0.3, s * 0.08), m(mark), g, bevel=0.0)
    return g


def barrel(r, x, y, z, rad=0.3, h=0.85, key="blue", dark="blue_d", yaw=0.0, open_=None, name="Prop_Barrel", rust=True, lying=False, sides=10):
    rot = (0, yaw, 90) if lying else (0, yaw, 0)
    g = grp("Barrel", r, (x, y + (rad if lying else 0), z), rot=rot)
    c = 0 if lying else h / 2
    cyl(name, rad, h, (0, c, 0), ms(dark, key, key), g, verts=sides, bevel=0.03, tone=three)
    for k in (-0.2, 0.2):
        cyl("Deco_Hoop", rad + 0.02, 0.05, (0, c + k * h, 0), m(dark), g, verts=sides)
    cyl("Deco_Rim", rad + 0.012, 0.04, (0, c + h / 2 - 0.02, 0), m("steel_d"), g, verts=sides)
    if open_:
        cyl("Deco_Fill", rad - 0.05, 0.03, (0, c + h / 2 + 0.005, 0), m(open_), g, verts=sides)
    else:
        cyl("Deco_Bung", 0.045, 0.04, (rad * 0.45, c + h / 2 + 0.015, 0.05), m("steel_l"), g, verts=6)
    if rust:
        box("Deco_Rust", (rad * 0.6, h * 0.2, 0.02), (0.02, c - h * 0.33, -rad * 0.955), m("rust"), g, bevel=0.0)
    return g


def sack(r, x, y, z, s=0.42, yaw=0.0, mats=("canvas_d", "canvas", "canvas_l"), seed=1, tie="red_d"):
    g = grp("Sack", r, (x, y, z), rot_y=yaw)
    blob("Deco_Sack", (s * 0.52, s * 0.5, s * 0.42), (0, s * 0.4, 0), ms(*mats), g, seed=seed, jit=0.09, subdiv=1, squash_below=-s * 0.25)
    cyl("Deco_SackNeck", s * 0.13, s * 0.18, (0.01, s * 0.93, 0), m(mats[1]), g, verts=6, r2=s * 0.2)
    cyl("Deco_SackTie", s * 0.16, 0.035, (0.01, s * 0.87, 0), m(tie), g, verts=6)
    return g


def jerry(r, x, y, z, yaw=0.0, key="red", dark="red_d", s=1.0):
    g = grp("Jerry", r, (x, y, z), rot_y=yaw)
    box("Deco_Can", (0.34 * s, 0.42 * s, 0.16 * s), (0, 0.21 * s, 0), ms(dark, key, key), g, bevel=0.03, tone=three)
    box("Deco_CanX", (0.2 * s, 0.2 * s, 0.18 * s), (0, 0.2 * s, 0), m(dark), g, bevel=0.02)
    box("Deco_CanGrip", (0.2 * s, 0.035, 0.04), (0.03, 0.47 * s, 0), m(dark), g, bevel=0.0)
    cyl("Deco_CanCap", 0.035, 0.07, (-0.12 * s, 0.44 * s, 0), m("steel_l"), g, verts=6)
    return g


def lantern(r, x, y, z, s=1.0, hook=0.0, name="Deco_Lantern"):
    """Oil lantern, y = its foot; hook > 0: hangs from a wire of that length."""
    g = grp("Lantern", r, (x, y, z))
    cyl(name, 0.09 * s, 0.05 * s, (0, 0.025 * s, 0), m("steel_d"), g, verts=6)
    cyl(name, 0.07 * s, 0.17 * s, (0, 0.13 * s, 0), m("Glow"), g, verts=6)
    cyl(name, 0.1 * s, 0.07 * s, (0, 0.25 * s, 0), m("steel_d"), g, verts=6, r2=0.03 * s)
    for a in (-1, 1):
        box(name, (0.014, 0.18 * s, 0.014), (a * 0.08 * s, 0.13 * s, 0), m("steel_d"), g, bevel=0.0)
    if hook:
        box("Deco_Wire", (0.015, hook, 0.015), (0, 0.28 * s + hook / 2, 0), m("black"), g, bevel=0.0)
    return g


def flood(r, x, y, z, yaw=0.0, s=1.0, name="Deco_Flood"):
    """Flood light looking to -z, tilted down."""
    g = grp("Flood", r, (x, y, z), rot=(-28, yaw, 0))
    box(name, (0.34 * s, 0.26 * s, 0.14 * s), (0, 0, 0), ms("steel_d", "steel"), g, bevel=0.02, tone=top_light)
    box(name + "Lens", (0.28 * s, 0.2 * s, 0.03), (0, 0, -0.08 * s), m("Glow"), g, bevel=0.0)
    box(name + "Hood", (0.36 * s, 0.03, 0.16 * s), (0, 0.14 * s, -0.08 * s), m("steel_d"), g, bevel=0.0)
    box(name + "Arm", (0.05, 0.16 * s, 0.05), (0, -0.18 * s, 0.02), m("steel_d"), g, bevel=0.0)
    return g


def shelf(r, x, y, z, w=1.6, h=1.7, d=0.42, rows=3, yaw=0.0, goods=None, seed=0, name="Prop_Shelf"):
    """Open shelf of planks (front to -z) with boxes, tins and bundles."""
    g = grp("Shelf", r, (x, y, z), rot_y=yaw)
    rng = random.Random(seed)
    for sx in (-1, 1):
        box(name, (0.06, h, d), (sx * (w / 2 - 0.03), h / 2, 0), m("wood_d"), g, bevel=0.01)
    box("Deco_ShelfBack", (w - 0.1, h - 0.1, 0.02), (0, h / 2, d / 2 - 0.02), m("wood_x"), g, bevel=0.0)
    goods = goods or ("olive", "red", "cream", "blue", "yellow", "canvas", "rust")
    for i in range(rows):
        y0 = 0.12 + i * (h - 0.16) / rows
        box("Deco_ShelfBoard", (w - 0.06, 0.04, d), (0, y0, 0), m("wood_l" if i % 2 else "wood"), g, bevel=0.0)
        cx = -w / 2 + 0.14
        while cx < w / 2 - 0.22:
            bw = rng.uniform(0.13, 0.27)
            bh = rng.uniform(0.12, min(0.32, (h - 0.16) / rows - 0.1))
            k = rng.choice(goods)
            if rng.random() < 0.35:
                cyl("Deco_Tin", bw * 0.42, bh, (cx + bw / 2, y0 + 0.02 + bh / 2, -0.03), m(k), g, verts=7)
            else:
                box("Deco_Goods", (bw, bh, d * 0.6), (cx + bw / 2, y0 + 0.02 + bh / 2, -0.03), m(k), g, bevel=0.015)
            cx += bw + rng.uniform(0.03, 0.12)
    return g


def rifle(r, x, y, z, rot=(0, 0, 0), s=1.0, wood="wood", metal="steel_d", scope=False, name="Deco_Gun"):
    """Long gun lying along x, muzzle to +x."""
    g = grp("Gun", r, (x, y, z), rot=rot)
    box(name, (0.42 * s, 0.09 * s, 0.05 * s), (0, 0, 0), m(metal), g, bevel=0.012)
    box(name, (0.5 * s, 0.035 * s, 0.035 * s), (0.44 * s, 0.02 * s, 0), m("steel"), g, bevel=0.0)
    box(name, (0.26 * s, 0.06 * s, 0.055 * s), (0.28 * s, -0.02 * s, 0), m(wood), g, bevel=0.01)
    prism(name, [(0.022 * s, 0.03 * s), (0.022 * s, -0.09 * s), (-0.022 * s, -0.09 * s), (-0.022 * s, 0.03 * s)], 0.15 * s, (-0.33 * s, -0.01 * s, 0), m(wood), g)
    box(name, (0.055 * s, 0.17 * s, 0.035 * s), (0.08 * s, -0.12 * s, 0), m(metal), g, bevel=0.0, rot=(0, 0, 12))
    box(name, (0.05 * s, 0.12 * s, 0.035 * s), (-0.13 * s, -0.09 * s, 0), m(wood), g, bevel=0.0, rot=(0, 0, -16))
    if scope:
        box(name, (0.2 * s, 0.045 * s, 0.045 * s), (0.02 * s, 0.085 * s, 0), m("black"), g, bevel=0.01)
    return g


def pistol(r, x, y, z, rot=(0, 0, 0), s=1.0, name="Deco_Gun"):
    g = grp("Pistol", r, (x, y, z), rot=rot)
    box(name, (0.26 * s, 0.07 * s, 0.045 * s), (0.04 * s, 0, 0), m("steel_d"), g, bevel=0.01)
    box(name, (0.07 * s, 0.14 * s, 0.04 * s), (-0.05 * s, -0.09 * s, 0), m("wood"), g, bevel=0.01, rot=(0, 0, -12))
    return g


def helmet(r, x, y, z, key="olive", dark="olive_d", s=1.0, yaw=0.0, name="Deco_Helmet"):
    g = grp("Helmet", r, (x, y, z), rot_y=yaw)
    loft(name, [(0.0, 0.165 * s, 0, 0), (0.09 * s, 0.155 * s, 0, 0), (0.16 * s, 0.1 * s, 0, 0.01), (0.185 * s, 0.03 * s, 0, 0.01)], (0, 0, 0), m(key), g, sides=8)
    cyl(name, 0.19 * s, 0.025, (0, 0.015, 0), m(dark), g, verts=8)
    return g


def dummy(r, x, y, z, vest="olive", dark="olive_d", yaw=0.0, head=None, plate=None, name="Prop_Dummy"):
    """Tailor's dummy on a cross foot, wearing a vest."""
    g = grp("Dummy", r, (x, y, z), rot_y=yaw)
    for a in (0, 90):
        box("Deco_DummyFoot", (0.46, 0.05, 0.07), (0, 0.025, 0), m("wood_d"), g, bevel=0.0, rot_y=a + 45)
    cyl(name, 0.035, 0.95, (0, 0.5, 0), m("wood_d"), g, verts=6)
    prism("Deco_Torso", [(0.12, 0.0), (0.15, 0.3), (0.11, 0.52), (-0.11, 0.52), (-0.13, 0.3), (-0.12, 0.0)], (0.17, 0.23, 0.0, 0.5), (0, 0.78, 0), ms(dark, vest), g, bevel=0.03,
          tone=lambda f: 0 if f.normal.y < -0.3 else 1)
    for sx in (-1, 1):
        box("Deco_Strap", (0.07, 0.06, 0.28), (sx * 0.13, 1.31, 0), m(dark), g, bevel=0.01)
        box("Deco_Pouch", (0.12, 0.13, 0.06), (sx * 0.1, 0.92, -0.16), m(dark), g, bevel=0.015)
    if plate:
        box("Deco_Plate", (0.26, 0.24, 0.05), (0, 1.13, -0.15), ms(plate, "Silver"), g, bevel=0.03, tone=top_light)
    cyl("Deco_Neck", 0.05, 0.12, (0, 1.36, 0), m("wood_l"), g, verts=6)
    blob("Deco_Head", (0.1, 0.13, 0.11), (0, 1.5, 0), ms("canvas_d", "canvas", "canvas_l"), g, seed=4, jit=0.03, subdiv=1)
    if head:
        helmet(g, 0, 1.52, 0, head, dark, 0.86)
    return g


def sign(r, x, y, z, w=1.6, h=0.42, key="red", dark="red_d", yaw=0.0, icon=None, name="Deco_Sign", chains=0.0, frame="wood_d"):
    """Painted board facing -z. icon(g) draws on it, its front is at z = -0.05."""
    g = grp("SignBoard", r, (x, y, z), rot_y=yaw)
    box(name, (w, h, 0.05), (0, 0, 0), m(frame), g, bevel=0.012)
    n = 2 if h < 0.5 else 3
    for i in range(n):
        hh = (h - 0.08) / n
        box(name + "Face", (w - 0.09 - 0.02 * (i % 2), hh - 0.012, 0.03), (0.005 * (-1) ** i, -h / 2 + 0.04 + (i + 0.5) * hh, -0.028), m(key if i % 2 == 0 else dark) if n > 2 else m(key), g, bevel=0.0)
    if chains:
        for sx in (-1, 1):
            box(name + "Chain", (0.02, chains, 0.02), (sx * w * 0.38, h / 2 + chains / 2, 0), m("steel_d"), g, bevel=0.0)
    if icon:
        icon(g)
    return g


def pennant(r, x, y, z, key="red", dark="red_d", w=0.7, h=0.42, yaw=0.0, name="Deco_Flag", tail=True):
    """Waving flag starting at x (pole side) toward +x."""
    g = grp("Flag", r, (x, y, z), rot_y=yaw)

    def fn(u, v):
        cut = 0.0 if not tail else (0.18 * w * (1 - abs(2 * v - 1)) if u > 0.99 else 0.0)
        return (u * w - cut, v * h - 0.06 * u, 0.07 * math.sin(u * 5.2) * u)
    sheet(name, fn, 5, 2, ms(key, dark), g, tone=lambda i, j: 1 if i % 2 else 0, t=0.0)
    return g


def bunting(r, p0, p1, keys=("red", "cream", "blue", "yellow"), n=8, sag=0.25, s=0.2, name="Deco_Bunting"):
    """Little flags on a cord between two points."""
    def at(t):
        return tuple(a + (b - a) * t for a, b in zip(p0, p1))
    pts = []
    for i in range(n + 1):
        t = i / n
        x, y, z = at(t)
        pts.append((x, y - sag * 4 * t * (1 - t), z))
    for i in range(n):
        seg(name + "Cord", pts[i], pts[i + 1], 0.015, 0.015, m("black"), r)
        a, b = pts[i], pts[i + 1]
        fa = tuple(a[k] + (b[k] - a[k]) * 0.2 for k in range(3))
        fb = tuple(a[k] + (b[k] - a[k]) * 0.8 for k in range(3))

        def fn(u, v, fa=fa, fb=fb):
            c = [(fa[k] + fb[k]) / 2 for k in range(3)]
            e = [fa[k] + (fb[k] - fa[k]) * u for k in range(3)]
            q = [e[k] + (c[k] - e[k]) * v * 0.96 for k in range(3)]
            return (q[0], q[1] - v * s, q[2])
        sheet(name, fn, 1, 1, m(keys[i % len(keys)]), r, t=0.0)


def wheel(r, x, y, z, rad=0.3, w=0.16, rot=(0, 0, 0), name="Prop_Tire", hub="steel_l"):
    """Tire, axis upright (lying) without rot."""
    g = grp("Wheel", r, (x, y, z), rot=rot)
    cyl(name, rad, w, (0, 0, 0), ms("black", "tire", "steel_d"), g, verts=12, bevel=0.035, tone=three)
    cyl("Deco_Hub", rad * 0.52, w + 0.02, (0, 0, 0), m(hub), g, verts=8)
    cyl("Deco_HubCap", rad * 0.2, w + 0.05, (0, 0, 0), m("rust"), g, verts=6)
    return g


def gear(r, x, y, z, rad=0.2, t=0.05, key="steel_l", rot=(0, 0, 0), teeth=7, name="Deco_Gear"):
    g = grp("Gear", r, (x, y, z), rot=rot)
    cyl(name, rad * 0.8, t, (0, 0, 0), m(key), g, verts=10)
    for i in range(teeth):
        a = 2 * math.pi * i / teeth
        box(name, (rad * 0.32, t, rad * 0.26), (math.cos(a) * rad * 0.86, 0, math.sin(a) * rad * 0.86), m(key), g, bevel=0.0, rot_y=-math.degrees(a))
    cyl(name, rad * 0.28, t + 0.03, (0, 0, 0), m("steel_d"), g, verts=6)
    return g


def hammer(r, x, y, z, rot=(0, 0, 0), s=1.0, name="Deco_Tool"):
    g = grp("Hammer", r, (x, y, z), rot=rot)
    box(name, (0.035 * s, 0.34 * s, 0.035 * s), (0, 0, 0), m("wood_l"), g, bevel=0.0)
    box(name, (0.17 * s, 0.075 * s, 0.075 * s), (0, 0.18 * s, 0), m("steel"), g, bevel=0.012)
    return g


def weeds(r, spots, seed=0, h=0.2, name="Deco_Weed"):
    """Small tufts of grass around posts and corners."""
    rng = random.Random(seed)
    for x, z in spots:
        for _ in range(5):
            a = rng.uniform(0, 2 * math.pi)
            dx, dz = math.cos(a) * 0.09, math.sin(a) * 0.09
            hh = h * rng.uniform(0.6, 1.1)
            cyl(name, 0.028, hh, (x + dx * 0.6, hh / 2, z + dz * 0.6), m(rng.choice(("leaf", "leaf_l", "leaf_d"))), r, verts=3, r2=0.0,
                rot=(math.degrees(dz) * 3.2, 0, -math.degrees(dx) * 3.2))


def pallet(r, x, y, z, w=1.1, d=0.9, yaw=0.0, name="Prop_Pallet"):
    g = grp("Pallet", r, (x, y, z), rot_y=yaw)
    for k in (-1, 0, 1):
        box("Deco_Runner", (w, 0.08, 0.09), (0, 0.04, k * (d / 2 - 0.05)), m("wood_d"), g, bevel=0.0)
    box(name, (w - 0.02, 0.02, d - 0.02), (0, 0.09, 0), m("wood_d"), g, bevel=0.0)
    for i in range(5):
        box("Deco_Slat", (w / 5 - 0.04, 0.03, d), (-w / 2 + (i + 0.5) * w / 5, 0.108, 0), m("wood_l" if i % 2 else "wood_g"), g, bevel=0.0)
    return g


# ---------------------------------------------------------------- fewer objects in the FBX

CELL = 1.3


def _class(o, lo, hi):
    n = o.name
    if n.startswith("Deco_Roof"):
        return "Deco_RoofDetail"
    if n.startswith("Floor"):
        return "Floor"
    if not n.startswith("Deco_"):
        return None  # colliders keep their own mesh
    if hi[1] - lo[1] < 0.35 and hi[1] < 1.2:
        return "Deco_Flat%d" % int(hi[1] / 0.3)  # what Unity treats as flat stays flat
    return "Deco_Detail"


def compact(objects):
    """lp.PRE_EXPORT: joins the small visible parts that lie together (same level group, same fading class, same 1.3 m
    cell) to one mesh. A stall goes from 260 to about 50 objects; Unity still knows which part may hide the player."""
    bpy.context.view_layer.update()
    for root in objects:
        groups = {}
        for o in root.children_recursive:
            if o.type != 'MESH':
                continue
            top = root
            q = o.parent
            while q is not None and q is not root:
                if q.name.startswith(("Level_", "Until_", "Piece_", "Trophy_", "Empty_")):
                    top = q
                    break
                q = q.parent
            mat_ = top.matrix_world.inverted() @ o.matrix_world
            pts = [mat_ @ v.co for v in o.data.vertices]
            if not pts:
                continue
            lo = (min(-p.x for p in pts), min(p.z for p in pts), min(-p.y for p in pts))
            hi = (max(-p.x for p in pts), max(p.z for p in pts), max(-p.y for p in pts))
            k = _class(o, lo, hi)
            if k is None:
                continue
            big = k == "Deco_Detail" and max(hi[i] - lo[i] for i in range(3)) > 1.6
            c = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
            cell = (o.name,) if big else (0, 0) if k in ("Floor", "Deco_RoofDetail") and CELL < 2 else (math.floor(c[0] / CELL), math.floor(c[1] / CELL))
            groups.setdefault((top, k, cell), []).append((o, mat_))
        for (top, k, _), items in groups.items():
            bm = bmesh.new()
            mats = []
            for o, mat_ in items:
                me = o.data.copy()
                me.transform(mat_)
                if mat_.determinant() < 0:
                    me.flip_normals()
                idx = []
                for mt in me.materials:
                    if mt not in mats:
                        mats.append(mt)
                    idx.append(mats.index(mt))
                for p in me.polygons:
                    p.material_index = idx[min(p.material_index, len(idx) - 1)]
                bm.from_mesh(me)
                bpy.data.meshes.remove(me)
            me = bpy.data.meshes.new(k)
            bm.to_mesh(me)
            bm.free()
            for mt in mats:
                me.materials.append(mt)
            n = bpy.data.objects.new(k, me)
            bpy.context.scene.collection.objects.link(n)
            for o, _ in items:
                bpy.data.objects.remove(o, do_unlink=True)
            n.name = k
            n.parent = top
        # pivots that lost all their parts
        while True:
            dead = [o for o in root.children_recursive if o.type == 'EMPTY' and not o.children
                    and not o.name.startswith(("Interact", "Level_", "Until_", "Piece_", "Trophy_", "Empty_"))]
            if not dead:
                break
            for o in dead:
                bpy.data.objects.remove(o, do_unlink=True)


lp.PRE_EXPORT = compact


def interact(r, x, y, z):
    """The marker the code looks up. Coordinates are Unity's."""
    e = lp.empty("Interact", bev.U(x, y, z), r)
    return e
