"""kit2 family "houses": the suburb houses in the sample style (muster_props.build_house), plus new house types.

house(kind, palette_index) replaces make_suburbs_kit.house for the old kinds and builds the new ones. It builds and
RETURNS the root "House_<kind>_<palette>" (no lp.reset(), no export). Coordinates are Unity (x right, y up, z front),
origin = centre of the footprint on the ground, door side = +z. See kit2/bev.py.

Kinds (width x depth, footprint of the walls; Unity HouseSize):
- Single 9x8, Double 13x8, Bungalow 11x7: one storey, same footprint and wall height as before.
- SingleUpper 9x8, DoubleUpper 13x8: the same with the facade upper floor.
- Townhouse 7x9, Terrace 18x8 (three units), Shop 8x9 (shop below, flat above), Farmhouse 14x9 (Valeria): upper floor.
- BungalowGarage 15x7: bungalow 11x7 (centre x -2) plus garage 4x6 at the east end (x 3.5..7.5), set back 1 m.

Naming, same as the old kit (Unity groups renderers by name and position, SuburbsMeshMerge.BuildingGroups):
- Floor (top at 0.10), Wall_Front/Back/Left/Right + COL_* per wall piece, door openings without collision, Door empty
  at each door, Chimney empty on each chimney, the old furnish() pieces inside (with their COL_*).
- Ground floor windows: Deco_Window (pane, glows at night), Deco_WindowFrame*, Deco_Sill, Deco_Shutter.
- Everything above the ground floor walls (upper facade storey, roof, gables, chimneys, dormers) is named Deco_Roof* or
  Deco_Gable*: it fades with the roof in the cutaway, so the room stays below CutawayMath.RoomMaxHeight (2.5 m).
- Interior partitions are 2.4 m high, so they stay in the room group.

cutaway_report(root, kind) emulates the Unity grouping and checks: room group height <= 2.5 m, roof covers the room
middle, <= 6 renderers, roof and four wall sides present. The PROPS builders run it and raise on a break.
"""
import math
import os
import random
import re
import sys
import zlib

_T = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for _p in (_T, os.path.join(os.environ.get("DUSTLINE_ROOT", ""), "tools", "blender")):
    if _p and os.path.isfile(os.path.join(_p, "lp.py")) and _p not in sys.path:
        sys.path.insert(0, _p)

import bpy  # noqa: E402
import lp  # noqa: E402
import make_suburbs_kit as kit  # noqa: E402
from kit2 import contract, interior  # noqa: E402
from kit2.bev import mat, box, cyl, prism, blob, seg  # noqa: E402

T = 0.25           # wall thickness
DOOR_H = 2.3
ROOM_MAX = 2.5     # CutawayMath.RoomMaxHeight

# kind: (W, D, H) ground floor walls. Room = (cx, cz, w, d) for the cutaway (default: whole footprint).
KINDS = {
    "Single": (9.0, 8.0, 3.0),
    "Double": (13.0, 8.0, 3.0),
    "Bungalow": (11.0, 7.0, 2.7),
    "SingleUpper": (9.0, 8.0, 3.0),
    "DoubleUpper": (13.0, 8.0, 3.0),
    "Townhouse": (7.0, 9.0, 3.0),
    "Terrace": (18.0, 8.0, 3.0),
    "Shop": (8.0, 9.0, 3.2),
    "BungalowGarage": (15.0, 7.0, 2.7),
    "Farmhouse": (14.0, 9.0, 3.0),
    # one can go up here: a real storey on top, 4 m above the first (World/Storeys)
    "TwoStorey": (7.0, 9.0, 3.9),
}
# door openings (x of the centre, width) on the front wall, as Unity needs them
DOORS = {
    "Single": [(0.0, 2.0)], "Double": [(0.0, 2.0)], "Bungalow": [(0.0, 2.0)],
    "SingleUpper": [(0.0, 2.0)], "DoubleUpper": [(0.0, 2.0)],
    "Townhouse": [(0.0, 1.8)], "Terrace": [(-6.0, 1.6), (0.0, 1.6), (6.0, 1.6)], "Shop": [(0.0, 1.8)],
    "BungalowGarage": [(-2.0, 2.0)], "Farmhouse": [(0.0, 2.0)], "TwoStorey": [(-0.9, 1.8)],
}

FIX = dict(
    stone="#77706A", stone_d="#5E5852", stone_l="#8E877E", frame="#E6DED0", glass="#1E262D", glass_l="#5C7480",
    concrete="#9C978C", concrete_d="#837E74", wood="#8A6440", wood_d="#4A3424", wood_m="#6E5038", wood_l="#A98458",
    iron="#3A3A3C", steel="#8A8F96", steel_d="#5A6068", brick="#8A4F3B", brick_d="#683A2D", moss="#5D6B35",
    leaf_d="#344F24", leaf="#4F7A30", leaf_l="#7A9E40", rust="#7A4A32", flower="#C8463C", flower_y="#D9B23A",
    awning_w="#DDD6C6", sign="#4A3A2E", sign_txt="#D9C9A0", floor="#8D857A", floor_wood="#7A6046", tile_w="#B9B4A8",
    timber="#4B3626", timber_l="#5E4532", door_red="#7E2F28", door_blue="#3F5D7A", door_green="#4E6346",
    door_ochre="#A07A3A", tar="#6A6862", tar_l="#7E7B74", garage="#9AA0A0", garage_d="#7C8282", bin="#3F5444", hay="#C9A85A",
)


def shade(hex_value, f):
    h = hex_value.lstrip("#")
    rgb = [int(h[i:i + 2], 16) for i in (0, 2, 4)]
    if f <= 1:
        rgb = [int(c * f) for c in rgb]
    else:
        rgb = [int(c + (255 - c) * (f - 1)) for c in rgb]
    return "#%02X%02X%02X" % tuple(max(0, min(255, c)) for c in rgb)


def mix(a, b, t=0.5):
    ha, hb = a.lstrip("#"), b.lstrip("#")
    return "#%02X%02X%02X" % tuple(int(int(ha[i:i + 2], 16) * (1 - t) + int(hb[i:i + 2], 16) * t) for i in (0, 2, 4))


class Ctx:
    """One house being built: root, palette, colours, rng."""

    def __init__(self, kind, p):
        self.kind, self.p = kind, p
        pal = kit.PALETTES[p]
        self.cols = dict(
            plaster=pal["plaster"], plaster_d=shade(pal["plaster"], 0.84), plaster2=pal["plaster2"],
            plaster2_d=shade(pal["plaster2"], 0.84), plaster3=mix(pal["plaster"], "#D8CDB8", 0.45),
            roof=pal["roof"], roof_d=shade(pal["roof"], 0.78), roof_l=shade(pal["roof"], 1.12),
            accent=pal["accent"], accent_d=shade(pal["accent"], 0.78),
        )
        self.rng = random.Random(zlib.crc32(kind.encode()) % 1000 * 7 + p * 131)
        self.r = lp.empty(f"House_{kind}_{p}")
        self.used = []       # (side, from, to, bottom, top) of the windows, nothing else hangs there
        self.wear = None

    def m(self, key):
        if key in FIX:
            return mat("hs_" + key, FIX[key])
        return mat(f"hs_{key}{self.p}", self.cols[key])


# ================================================================ helpers on walls

def at_wall(side, along, y, w, h, dep, off, W, D, cx=0.0, cz=0.0):
    """Size and centre of a part on the outside of a wall. off = distance of the part's centre from the wall face."""
    if side in ("front", "back"):
        s = 1 if side == "front" else -1
        return (w, h, dep), (cx + along, y, cz + s * (D / 2 + off))
    s = 1 if side == "right" else -1
    return (dep, h, w), (cx + s * (W / 2 + off), y, cz + along)


def wbox(c, name, side, along, y, w, h, dep, off, m, W, D, cx=0.0, cz=0.0, bevel=0.0, tone=None):
    size, ctr = at_wall(side, along, y, w, h, dep, off, W, D, cx, cz)
    return box(name, size, ctr, m, c.r, bevel=bevel, tone=tone)


def window(c, side, along, y, w, h, W, D, cx=0.0, cz=0.0, shutters=None, loose=False, boarded=False, cross=True,
           sill=True, planter=False, frame_key="frame"):
    """Window on the outside of a wall: frame, pane (Deco_Window), cross, sill, shutters, boards, flower box."""
    fr = c.m(frame_key)
    reach = w * 1.0 + 0.12 if shutters is not None else w / 2 + 0.17
    c.used.append((side, along - reach, along + reach, y - h / 2 - (0.4 if planter else 0.16), y + h / 2 + 0.1))
    wbox(c, "Deco_WindowFrame", side, along, y, w + 0.16, h + 0.16, 0.06, 0.03, fr, W, D, cx, cz)
    wbox(c, "Deco_Window", side, along, y, w, h, 0.07, 0.04, c.m("glass"), W, D, cx, cz)
    if cross and not boarded and (side == "front" or h > 1.3):
        wbox(c, "Deco_WindowFrame_Cross", side, along, y, 0.05, h, 0.08, 0.045, fr, W, D, cx, cz)
        if h > 1.3:
            wbox(c, "Deco_WindowFrame_Cross", side, along, y + h * 0.2, w, 0.05, 0.08, 0.045, fr, W, D, cx, cz)
    if sill:
        wbox(c, "Deco_Sill", side, along, y - h / 2 - 0.1, w + 0.3, 0.07, 0.2, 0.08, c.m("concrete"), W, D, cx, cz)
    if shutters is not None:
        for k in (-1, 1):
            if loose and k > 0 and side in ("front", "back"):
                s = 1 if side == "front" else -1
                # hangs on the frame and stands half open
                size = (w * 0.5, h + 0.02, 0.05)
                ang, half = math.radians(50), w * 0.25
                ctr = (cx + along + w / 2 + 0.08 + math.cos(ang) * half, y, cz + s * (D / 2 + 0.05 + math.sin(ang) * half))
                box("Deco_Shutter", size, ctr, shutters, c.r, bevel=0, rot_y=-s * 50)
                continue
            wbox(c, "Deco_Shutter", side, along + k * (w * 0.75 + 0.1), y, w * 0.5, h + 0.08, 0.06, 0.03, shutters,
                 W, D, cx, cz)
    if boarded:
        for i, (dy, ang) in enumerate(((h * 0.28, 8), (0.0, -6), (-h * 0.3, 4))):
            size, ctr = at_wall(side, along, y + dy, w + 0.25, 0.16, 0.04, 0.1, W, D, cx, cz)
            rot = (0, 0, ang) if side in ("front", "back") else (ang, 0, 0)
            box("Deco_Board", size, ctr, c.m("wood_l" if i % 2 else "wood_m"), c.r, bevel=0, rot=rot)
    if planter:
        wbox(c, "Deco_Planter", side, along, y - h / 2 - 0.26, w + 0.1, 0.24, 0.26, 0.2, c.m("wood_m"), W, D, cx, cz)
        size, ctr = at_wall(side, along, y - h / 2 - 0.1, w * 0.45, 0.16, 0.16, 0.2, W, D, cx, cz)
        blob("Deco_Flowers", size, ctr, [c.m("leaf_d"), c.m("leaf"), c.m("flower")], c.r, seed=c.rng.randint(0, 99),
             subdiv=1)


# ================================================================ ground floor shell

def _cut(a, b, gaps):
    """Interval a..b minus the gaps [(g0, g1)] -> list of intervals."""
    out, x = [], a
    for g0, g1 in sorted(gaps):
        if g1 <= x or g0 >= b:
            continue
        if g0 > x + 0.01:
            out.append((x, g0))
        x = max(x, g1)
    if b > x + 0.01:
        out.append((x, b))
    return out


def wall_x(c, name, side, x0, x1, H, m, D, cz=0.0, y0=0.0, col=True):
    z = cz + (D / 2 - T / 2) * (1 if side == "front" else -1)
    size, ctr = (x1 - x0, H - y0, T), ((x0 + x1) / 2, y0 + (H - y0) / 2, z)
    box(name, size, ctr, m, c.r, bevel=0.03)
    if col:
        kit.col(name.replace("Wall_", ""), size, ctr, c.r)


def wall_z(c, name, x, z0, z1, H, m, y0=0.0, col=True, t=T):
    size, ctr = (t, H - y0, z1 - z0), (x, y0 + (H - y0) / 2, (z0 + z1) / 2)
    box(name, size, ctr, m, c.r, bevel=0 if name == "Wall_Partition" else 0.03)
    if col:
        kit.col(name.replace("Wall_", ""), size, ctr, c.r)


def shell(c, W, D, H, doors, bands, cx=0.0, cz=0.0, floor="floor", plinth_h=0.45, right=True):
    """Floor, four walls (front with door openings), their COL_*, plinth. bands = [(x0, x1, material)] across the
    width (two colours for the double house, three for the terrace). doors = [(x, width)] absolute x."""
    box("Floor", (W - 0.1, 0.1, D - 0.1), (cx, 0.05, cz), c.m(floor), c.r, bevel=0)
    gaps = [(x - w / 2, x + w / 2) for x, w in doors]
    for x0, x1, m in bands:
        wall_x(c, "Wall_Back", "back", x0, x1, H, m, D, cz)
        for a, b in _cut(x0, x1, gaps):
            wall_x(c, "Wall_Front", "front", a, b, H, m, D, cz)
    wall_z(c, "Wall_Left", cx - W / 2 + T / 2, cz - D / 2, cz + D / 2, H, bands[0][2])
    if right:
        wall_z(c, "Wall_Right", cx + W / 2 - T / 2, cz - D / 2, cz + D / 2, H, bands[-1][2])
    for x, w in doors:
        m = next(mm for a, b, mm in bands if a - 0.01 <= x <= b + 0.01)
        zf = cz + D / 2 - T / 2
        # a little lower than the wall: under the hipped roof its edge would lie in the roof's face
        box("Wall_Front", (w, H - DOOR_H - 0.05, T), (x, DOOR_H + (H - DOOR_H - 0.05) / 2, zf), m, c.r, bevel=0)
    # plinth: stone band around the outside, broken at the doors
    st = [c.m("stone"), c.m("stone_l")]
    tone = lambda f: 1 if f.normal.y > 0.5 else 0  # noqa: E731
    ph = plinth_h
    for a, b in _cut(cx - W / 2 - 0.06, cx + W / 2 + 0.06, gaps):
        box("Deco_Plinth", (b - a, ph, 0.2), ((a + b) / 2, ph / 2, cz + D / 2 - 0.04), st, c.r, bevel=0, tone=tone)
    box("Deco_Plinth", (W + 0.12, ph, 0.2), (cx, ph / 2, cz - D / 2 + 0.04), st, c.r, bevel=0, tone=tone)
    box("Deco_Plinth", (0.2, ph, D - 0.2), (cx - W / 2 + 0.04, ph / 2, cz), st, c.r, bevel=0, tone=tone)
    if right:
        box("Deco_Plinth", (0.2, ph, D - 0.2), (cx + W / 2 - 0.04, ph / 2, cz), st, c.r, bevel=0, tone=tone)


def door(c, x, w, D, cz=0.0, colour="accent_d", canopy=True, lamp=True, glass=False, canopy_w=None, steps=True):
    """Door opening dressing: frame, leaves swung open inwards, steps, canopy with brackets, lamp, house number, Door
    empty."""
    zf = cz + D / 2
    wd = c.m("wood_d")
    for s in (-1, 1):
        box("Deco_DoorFrame", (0.12, DOOR_H, T + 0.1), (x + s * (w / 2 + 0.06), DOOR_H / 2, zf - T / 2), wd, c.r, bevel=0)
    box("Deco_DoorFrame", (w + 0.36, 0.16, T + 0.1), (x, DOOR_H + 0.08, zf - T / 2), wd, c.r, bevel=0)
    # one leaf of 1.6 m stood across the narrow living rooms of the terrace and shut the way to the back
    leaves = 2 if w >= 1.5 else 1
    lw = w / leaves - 0.04
    lm = c.m("glass") if glass else c.m(colour)
    for k in range(leaves):
        s = -1 if (leaves == 2 and k == 0) or leaves == 1 else 1
        lx = x + s * (w / 2 - 0.05)
        box("Deco_DoorLeaf", (0.06, DOOR_H - 0.14, lw), (lx, 0.13 + (DOOR_H - 0.14) / 2, zf - T - lw / 2 - 0.02),
            c.m(colour), c.r, bevel=0)
        if glass:
            box("Deco_DoorLeaf_Glass", (0.07, 1.2, lw - 0.2), (lx, 1.35, zf - T - lw / 2 - 0.02), lm, c.r, bevel=0)
    lp.empty("Door", kit.U(x, 0, zf), parent=c.r)
    if steps:
        # flat flagstones: the floor inside lies 2 cm above the ground (MapFloor), one would wade through real steps
        box("Deco_Step", (w + 0.6, 0.04, 0.58), (x, 0.02, zf + 0.71), c.m("concrete"), c.r, bevel=0)
        box("Deco_Step", (w + 0.3, 0.05, 0.42), (x, 0.025, zf + 0.21), c.m("stone_l"), c.r, bevel=0)
    if canopy:
        cw = (canopy_w or w + 0.8) / 2
        prism("Deco_Canopy", [(zf, 2.62), (zf + 0.85, 2.5), (zf + 0.85, 2.57), (zf, 2.78)], cw, (x, 0, 0),
              [c.m("roof"), c.m("roof_d")], c.r, bevel=0, tone=lambda f: 1 if f.normal.y < 0.3 else 0)
        for s in (-1, 1):
            prism("Deco_Bracket", [(zf, 2.1), (zf, 2.55), (zf + 0.6, 2.5)], 0.04, (x + s * (cw - 0.12), 0, 0), wd, c.r)
    if lamp:
        box("Deco_Lamp", (0.16, 0.22, 0.12), (x + w / 2 + 0.38, 2.0, zf + 0.08), c.m("iron"), c.r, bevel=0)
        box("Deco_LampGlass", (0.1, 0.1, 0.06), (x + w / 2 + 0.38, 1.95, zf + 0.15), c.m("flower_y"), c.r, bevel=0)
        box("Deco_HouseNo", (0.22, 0.16, 0.03), (x - w / 2 - 0.38, 1.9, zf + 0.02), c.m("frame"), c.r, bevel=0)


def wear(c, W, D, H, cx=0.0, cz=0.0, sides=("front", "left")):
    """Remembered until the windows hang (house)."""
    c.wear = (W, D, H, cx, cz, sides)


def _wear(c, W, D, H, cx, cz, sides):
    """Damp along the plinth, a peeled patch with bricks, moss at the foot, downpipe on the front left corner. All of it
    lies on a wall: what would reach across a door opening ends at the frame."""
    rng = c.rng

    def on_wall(name, side, along, y, w, h, dep, off, m):
        lo, hi = along - w / 2, along + w / 2
        gaps = [(x - cx - dw / 2 - 0.14, x - cx + dw / 2 + 0.14) for x, dw in DOORS[c.kind]] if side == "front" else []
        gaps += [(a, b) for s, a, b, y0, y1 in c.used if s == side and y - h / 2 < y1 and y + h / 2 > y0]
        parts = [(a, b) for a, b in _cut(lo, hi, gaps) if b - a > 0.25]
        if parts:
            a, b = max(parts, key=lambda q: q[1] - q[0])
            wbox(c, name, side, (a + b) / 2, y, b - a, h, dep, off, m, W, D, cx, cz)

    for side in sides:
        L = W if side in ("front", "back") else D
        a = rng.uniform(-L * 0.3, L * 0.3)
        on_wall("Deco_Damp", side, a, 0.62, rng.uniform(1.6, 2.6), 0.32, 0.03, 0.006, c.m("plaster_d"))
        b = rng.uniform(-L * 0.35, L * 0.35)
        on_wall("Deco_Peel", side, b, rng.uniform(1.9, H - 0.5), rng.uniform(0.6, 0.9), 0.42, 0.04, 0.008,
                c.m("brick" if rng.random() < 0.5 else "brick_d"))
    on_wall("Deco_Moss", "front", -W * 0.3 + rng.uniform(-0.5, 0.5), 0.47, 1.3, 0.06, 0.12, 0.08, c.m("moss"))
    sd = c.m("steel_d")
    hp = H - 0.12 if c.kind.startswith("Bungalow") else H      # its eaves hang lower than the wall
    box("Deco_Downpipe", (0.09, hp, 0.09), (cx - W / 2 - 0.06, hp / 2, cz + D / 2 + 0.08), sd, c.r, bevel=0)
    box("Deco_Downpipe", (0.1, 0.08, 0.3), (cx - W / 2 - 0.06, 0.05, cz + D / 2 + 0.2), sd, c.r, bevel=0)


# ================================================================ above the ground floor (fades with the roof)

class RoofBlock:
    """Everything built inside `with RoofBlock(c):` gets a Deco_Roof_ name (meshes only; empties keep their name)."""

    def __init__(self, c):
        self.c = c

    def __enter__(self):
        self.pre = set(bpy.data.objects)
        return self

    def __exit__(self, *exc):
        for o in list(bpy.data.objects):
            if o in self.pre or o.type != 'MESH':
                continue
            n = re.sub(r"\.\d{3,}$", "", o.name)
            if not n.startswith(("Deco_Roof", "Deco_Gable")):
                o.name = "Deco_Roof_" + (n[5:] if n.startswith("Deco_") else n)
        return False


def upper_floor(c, W, D, H, H2, bands, cx=0.0, cz=0.0, cornice="frame"):
    """Facade storey on top of the ground floor walls: cornice, walls (per band), eaves band. Returns its top."""
    y0 = H + 0.2
    box("Cornice", (W + 0.24, 0.2, D + 0.24), (cx, H + 0.1, cz), c.m(cornice), c.r, bevel=0.02)
    for x0, x1, m in bands:
        box("Upper_Walls", (x1 - x0, H2, D), ((x0 + x1) / 2, y0 + H2 / 2, cz), m, c.r, bevel=0.03)
    box("Eaves_Band", (W + 0.12, 0.14, D + 0.12), (cx, y0 + H2 - 0.07, cz), c.m("plaster_d"), c.r, bevel=0.01)
    box("Downpipe_Up", (0.09, H2 + 0.3, 0.09), (cx - W / 2 - 0.06, y0 + H2 / 2 - 0.15, cz + D / 2 + 0.08),
        c.m("steel_d"), c.r, bevel=0)
    return y0 + H2


def balcony(c, x, y, w, zf, dep=0.95, plant=True, door_w=0.9):
    """Balcony on the front at floor height y, wall face at zf: door, slab, iron railing, pot."""
    box("BalconyDoor_Frame", (door_w + 0.2, 2.05, 0.06), (x, y + 1.1, zf + 0.02), c.m("frame"), c.r, bevel=0)
    box("BalconyDoor", (door_w, 1.9, 0.08), (x, y + 1.05, zf + 0.03), c.m("glass"), c.r, bevel=0)
    box("Balcony_Slab", (w, 0.14, dep), (x, y + 0.05, zf + dep / 2), c.m("concrete"), c.r, bevel=0.02)
    ir = c.m("iron")
    n = max(3, int(w / 0.45))
    for i in range(n + 1):
        box("Rail_Post", (0.04, 0.85, 0.04), (x - w / 2 + 0.06 + i * (w - 0.12) / n, y + 0.55, zf + dep - 0.05), ir, c.r,
            bevel=0)
    box("Rail_Top", (w, 0.05, 0.07), (x, y + 0.98, zf + dep - 0.05), ir, c.r, bevel=0)
    for s in (-1, 1):
        box("Rail_Side", (0.05, 0.05, dep), (x + s * (w / 2 - 0.02), y + 0.98, zf + dep / 2), ir, c.r, bevel=0)
    if plant:
        px = x + w / 2 - 0.4
        cyl("Pot", 0.17, 0.25, (px, y + 0.25, zf + dep / 2), c.m("brick"), c.r, verts=7, r2=0.13)
        blob("Plant", (0.25, 0.22, 0.25), (px, y + 0.5, zf + dep / 2), [c.m("leaf_d"), c.m("leaf"), c.m("leaf_l")], c.r,
             seed=c.rng.randint(0, 99), subdiv=1)


class Roof:
    """Gable roof (or hip roof) over a rectangle. axis 'x': ridge along x (gables left/right), 'z': ridge front-back
    (gable to the street). Profile coordinates: c across the ridge, a along it."""

    def __init__(self, c, x0, z0, L, S, y0, rh, over_s=0.5, over_e=0.45, axis="x", t=0.14):
        self.c, self.x0, self.z0, self.L, self.S, self.y0, self.rh = c, x0, z0, L, S, y0, rh
        self.os, self.oe, self.axis, self.t = over_s, over_e, axis, t
        self.hs = S / 2
        self.ls = math.hypot(self.hs, rh)
        self.rot = 0.0 if axis == "x" else 90.0

    def P(self, a, y, cc):
        if self.axis == "x":
            return (self.x0 + a, y, self.z0 + cc)
        return (self.x0 + cc, y, self.z0 - a)

    def size(self, sa, h, sc):
        return (sa, h, sc) if self.axis == "x" else (sc, h, sa)

    def y_at(self, cc):
        return self.y0 + self.rh * (1 - abs(cc) / self.hs)

    def rbox(self, name, sa, h, sc, a, y, cc, m, bevel=0.0, tone=None):
        return box(name, self.size(sa, h, sc), self.P(a, y, cc), m, self.c.r, bevel=bevel, tone=tone)

    def rprism(self, name, prof, hw, m, bevel=0.0, tone=None):
        return prism(name, prof, hw, (self.x0, 0, self.z0), m, self.c.r, bevel=bevel, rot_y=self.rot, tone=tone)

    def _uv(self, s):
        u = (s * self.hs / self.ls, -self.rh / self.ls)
        n = (s * self.rh / self.ls, self.hs / self.ls)
        return u, n

    def gable(self, wall_mats, rows=4, gable_ends=True, vent=True):
        c, hs, y0, rh, t = self.c, self.hs, self.y0, self.rh, self.t
        L, oe = self.L, self.oe
        rm = [c.m("roof"), c.m("roof_d")]
        if gable_ends:
            self.rprism("Deco_Gable", [(-hs, y0), (hs, y0), (0, y0 + rh)], L / 2, wall_mats)
        top = {}
        for s in (-1, 1):
            u, n = self._uv(s)
            ln = self.ls + self.os
            b0 = (0.0, y0 + rh)
            b1 = (b0[0] + u[0] * ln, b0[1] + u[1] * ln)
            t0 = (b0[0] + n[0] * t, b0[1] + n[1] * t)
            t1 = (b1[0] + n[0] * t, b1[1] + n[1] * t)
            top[s] = (t0, t1)
            self.rprism("Deco_Roof", [b0, b1, t1, t0], L / 2 + oe, rm, bevel=0.02,
                        tone=lambda f: 1 if f.normal.y < 0.3 else 0)
            for k in range(rows):
                f = 0.12 + k * 0.8 / max(rows - 1, 1) * 0.95
                q = (t0[0] + (t1[0] - t0[0]) * f, t0[1] + (t1[1] - t0[1]) * f)
                q2 = (q[0] + u[0] * 0.12, q[1] + u[1] * 0.12)
                self.rprism("Deco_Roof_Tiles", [q, q2, (q2[0] + n[0] * 0.05, q2[1] + n[1] * 0.05),
                                                 (q[0] + n[0] * 0.05, q[1] + n[1] * 0.05)], L / 2 + oe - 0.02,
                            c.m("roof_d") if k % 2 else c.m("roof_l"))
            ge = (b1[0] + s * 0.07, b1[1] - 0.06)
            self.rprism("Deco_Roof_Gutter", [(ge[0] - 0.07, ge[1] - 0.06), (ge[0] + 0.07, ge[1] - 0.06),
                                              (ge[0] + 0.07, ge[1] + 0.06), (ge[0] - 0.07, ge[1] + 0.06)],
                        L / 2 + oe, c.m("steel_d"))
            for e in (-1, 1):
                a = e * (L / 2 + oe - 0.04)
                p0 = self.P(a, t1[1] - 0.06, t1[0])
                p1 = self.P(a, t0[1] - 0.02, 0.0)
                seg("Deco_Roof_Barge", p0, p1, 0.08, 0.22, c.m("wood_d"), c.r)
        yr = y0 + rh + t * hs / self.ls
        self.rprism("Deco_Roof_Ridge", [(0, yr - 0.16), (0.16, yr), (0, yr + 0.16), (-0.16, yr)], L / 2 + oe + 0.04,
                    c.m("roof_d"))
        if vent and gable_ends:
            for e in (-1, 1):
                self.rbox("Deco_Gable_Vent", 0.06, 0.55, 0.7, e * (L / 2 + 0.03), y0 + rh * 0.42, 0.0, c.m("wood_d"))
                self.rbox("Deco_Gable_VentSlats", 0.07, 0.4, 0.55, e * (L / 2 + 0.04), y0 + rh * 0.42, 0.0, c.m("iron"))
        self.top = top

    def hip(self, rows=3):
        c, hs, y0, rh, L, o, oe = self.c, self.hs, self.y0, self.rh, self.L, self.os, self.oe
        drop = rh * o / hs
        yb = y0 - drop
        a0 = L / 2 + oe
        a1 = max(a0 - (hs + o), 0.25)
        rm = [c.m("roof"), c.m("roof_d")]
        prism("Deco_Roof", [(-hs - o, yb), (hs + o, yb), (0, y0 + rh)], (a0, a1, yb, y0 + rh),
              (self.x0, 0, self.z0), rm, c.r, bevel=0.02, rot_y=self.rot, tone=lambda f: 1 if f.normal.y < 0.2 else 0)
        for s in (-1, 1):
            u, n = self._uv(s)
            for k in range(rows):
                f = 0.25 + k * 0.25
                cc = s * (hs + o) * (1 - f)
                y = yb + (y0 + rh - yb) * f
                hw = a0 + (a1 - a0) * f - 0.35
                q = (cc + n[0] * 0.01, y + n[1] * 0.01)
                q2 = (q[0] + u[0] * 0.12, q[1] + u[1] * 0.12)
                self.rprism("Deco_Roof_Tiles", [q, q2, (q2[0] + n[0] * 0.05, q2[1] + n[1] * 0.05),
                                                 (q[0] + n[0] * 0.05, q[1] + n[1] * 0.05)], hw,
                            c.m("roof_d") if k % 2 else c.m("roof_l"))
            ge = (s * (hs + o + 0.07), yb - 0.06)
            self.rprism("Deco_Roof_Gutter", [(ge[0] - 0.07, ge[1] - 0.06), (ge[0] + 0.07, ge[1] - 0.06),
                                              (ge[0] + 0.07, ge[1] + 0.06), (ge[0] - 0.07, ge[1] + 0.06)], a0,
                        c.m("steel_d"))
            for e in (-1, 1):
                seg("Deco_Roof_Hip", self.P(e * a0, yb + 0.05, s * (hs + o)), self.P(e * a1, y0 + rh + 0.05, 0.0), 0.12,
                    0.12, c.m("roof_d"), c.r)
        yr = y0 + rh + 0.03
        self.rprism("Deco_Roof_Ridge", [(0, yr - 0.12), (0.13, yr), (0, yr + 0.12), (-0.13, yr)], a1 + 0.02,
                    c.m("roof_d"))

    def chimney(self, a, cc, above=1.3, brick="brick"):
        c = self.c
        yb = self.y_at(cc) - 0.3
        hgt = above + 0.3 + 0.0
        top = yb + hgt
        self.rbox("Deco_Roof_Chimney", 0.7, hgt, 0.7, a, yb + hgt / 2, cc, [c.m(brick), c.m("brick_d")], bevel=0.02,
                  tone=lambda f: 1 if f.normal.x < -0.5 or f.normal.z < -0.5 else 0)
        self.rbox("Deco_Roof_ChimneyCap", 0.86, 0.12, 0.86, a, top + 0.06, cc, c.m("concrete"))
        self.rbox("Deco_Roof_ChimneySoot", 0.4, 0.04, 0.4, a, top + 0.14, cc, c.m("iron"))
        lp.empty("Chimney", kit.U(*self.P(a, top + 0.2, cc)), parent=c.r)
        return top

    def antenna(self, a, cc, top):
        c = self.c
        x, y, z = self.P(a, top, cc)
        box("Deco_Roof_Antenna", (0.04, 1.2, 0.04), (x + 0.3, y + 0.6, z + 0.3), c.m("steel"), c.r, bevel=0)
        for k, w in enumerate((0.9, 0.6)):
            box("Deco_Roof_AntennaBar", (w, 0.03, 0.03), (x + 0.3, y + 0.85 + k * 0.3, z + 0.3), c.m("steel"), c.r,
                bevel=0, rot_y=25)

    def dormer(self, a, s, wall_m, w=1.5):
        """Dormer on the slope s (+1 front, -1 back) at a."""
        c = self.c
        dep = 1.4
        cc = s * self.hs * 0.42
        yb = self.y_at(cc + s * dep / 2)
        hgt = 1.15
        self.rbox("Deco_Roof_Dormer", w, hgt + 0.5, dep, a, yb - 0.5 + (hgt + 0.5) / 2, cc, wall_m, bevel=0.02)
        ytop = yb + hgt
        x, _, z = self.P(a, 0, cc)
        rot = 90.0 if self.axis == "x" else 0.0
        hw = w / 2 + 0.22
        prism("Deco_Roof_DormerRoof", [(-hw, 0), (hw, 0), (0, 0.62)], dep / 2 + 0.18, (x, ytop - 0.02, z),
              [c.m("roof"), c.m("roof_d")], c.r, bevel=0.02, rot_y=rot,
              tone=lambda f: 1 if f.normal.y < 0.2 else 0)
        fc = cc + s * (dep / 2 + 0.03)
        self.rbox("Deco_Roof_DormerFrame", w * 0.58, 0.76, 0.05, a, yb + hgt * 0.5, fc, c.m("frame"))
        self.rbox("Deco_Roof_DormerWin", w * 0.47, 0.6, 0.06, a, yb + hgt * 0.5, fc + s * 0.005, c.m("glass"))

    def moss(self, a, f, s, w=1.4, d=1.0, key="moss"):
        """Flat patch on the slope s at fraction f from the ridge (moss, missing tiles)."""
        c = self.c
        t0, t1 = self.top[s] if hasattr(self, "top") else ((0, self.y0 + self.rh), (s * self.hs, self.y0))
        q = (t0[0] + (t1[0] - t0[0]) * f, t0[1] + (t1[1] - t0[1]) * f)
        ang = math.degrees(math.atan2(self.rh, self.hs))
        rot = (s * ang, 0, 0) if self.axis == "x" else (0, 0, -s * ang)
        box("Deco_Roof_Patch", self.size(w, 0.03, d), self.P(a, q[1] + 0.02, q[0]), c.m(key), c.r, bevel=0, rot=rot)


def flat_roof(c, x0, x1, z0, z1, y, edge="concrete", eh=0.18):
    box("Deco_Roof", (x1 - x0, 0.16, z1 - z0), ((x0 + x1) / 2, y + 0.08, (z0 + z1) / 2),
        [c.m("concrete_d"), c.m("tar")], c.r, bevel=0.02, tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    for s in (-1, 1):
        box("Deco_Roof_Edge", (x1 - x0 + 0.04, eh, 0.14), ((x0 + x1) / 2, y + 0.11 + eh / 2, (z0 + z1) / 2 + s * (z1 - z0) / 2),
            c.m(edge), c.r, bevel=0.01)
        box("Deco_Roof_Edge", (0.14, eh, z1 - z0), ((x0 + x1) / 2 + s * (x1 - x0) / 2, y + 0.11 + eh / 2, (z0 + z1) / 2),
            c.m(edge), c.r, bevel=0.01)


# ================================================================ inside

def inside(c):
    """Rooms and furniture from the floor plan (kit2/rooms.py)."""
    interior.build(c.r, f"House_{c.kind}_{c.p}", mix(c.cols["plaster"], "#D8CDB8", 0.35))
    if c.kind == "Shop":
        x, z, sx, sz, h = interior.rooms.plan_of(f"House_Shop_{c.p}").rooms[0].fixed[0]
        P = lambda *a, **k: kit.piece(c.r, *a, **k)  # noqa: E731
        P("Counter", (sx, h - 0.05, sz), (x, (h - 0.05) / 2, z), "#7A4E33", solid=True)
        P("Deco_CounterTop", (sx + 0.1, 0.05, sz + 0.1), (x, h - 0.02, z), "#B8B2A6")
        P("Deco_Register", (0.45, 0.3, 0.4), (x - 0.5, h + 0.14, z), "#3A3D42")


# ================================================================ kinds

def _bands_single(c, W, upper=False):
    key = "plaster2" if upper else "plaster"
    return [(-W / 2, W / 2, c.m(key))]


def _single(c, upper):
    W, D, H = 9.0, 8.0, 3.0
    p, rng = c.p, c.rng
    wall = c.m("plaster")
    sh = c.m("accent")
    shell(c, W, D, H, [(0.0, 2.0)], [(-W / 2, W / 2, wall)])
    # one storey: the eaves reach over the door, a canopy would stick out from under them
    door(c, 0.0, 2.0, D, colour="accent_d", canopy=upper)
    wear(c, W, D, H)
    shutters = sh if p != 3 else None
    window(c, "front", -2.75, 1.6, 1.1, 1.2, W, D, shutters=sh, planter=(p in (1, 2)))
    window(c, "front", 2.75, 1.6, 1.1, 1.2, W, D, shutters=sh, loose=(p in (0, 3)), boarded=(p == 3))
    window(c, "left", -1.0, 1.6, 1.1, 1.2, W, D, shutters=shutters)
    window(c, "right", 0.5, 1.6, 1.1, 1.2, W, D, shutters=shutters, boarded=(p == 1))
    for x in (-2.0, 2.0):
        window(c, "back", x, 1.6, 1.0, 1.1, W, D)
    inside(c)
    with RoofBlock(c):
        y = H
        if upper:
            y = upper_floor(c, W, D, H, 2.5, _bands_single(c, W, True))
            wy = H + 0.2 + 1.3
            window(c, "front", -2.75, wy, 1.0, 1.1, W, D, shutters=sh)
            window(c, "front", 2.75, wy, 1.0, 1.1, W, D, shutters=sh, boarded=(p == 2))
            window(c, "left", -1.0, wy, 1.0, 1.1, W, D, shutters=shutters)
            window(c, "right", 0.5, wy, 1.0, 1.1, W, D)
            window(c, "back", -1.5, wy, 1.0, 1.1, W, D)
            balcony(c, 0.0, H + 0.2, 2.4, D / 2, plant=(p != 3))
        rf = Roof(c, 0, 0, W, D, y, 2.4 if upper else 2.6, over_s=0.5, over_e=0.42)
        rf.gable(c.m("plaster2" if upper else "plaster"), rows=4)
        top = rf.chimney(2.3, -1.5 if p % 2 else 1.4)
        if p in (0, 2):
            rf.antenna(2.3, -1.5 if p % 2 else 1.4, top)
        if p != 1:
            rf.dormer(-2.3, 1, c.m("plaster2"))
        rf.moss(2.4 if p != 1 else -1.6, 0.55, 1, key="moss")
        if p in (1, 3):
            rf.moss(-0.8, 0.35, 1, w=0.7, d=0.5, key="iron")


def _double(c, upper):
    W, D, H = 13.0, 8.0, 3.0
    p = c.p
    wl, wr = c.m("plaster"), c.m("plaster2")
    sh, sh2 = c.m("accent"), c.m("accent_d")
    shell(c, W, D, H, [(0.0, 2.0)], [(-W / 2, 0, wl), (0, W / 2, wr)])
    door(c, 0.0, 2.0, D, colour="accent_d", canopy=upper, canopy_w=2.9)
    wear(c, W, D, H, sides=("front", "left", "right"))
    for x in (-5.0, -2.65):
        window(c, "front", x, 1.6, 1.0, 1.15, W, D, shutters=sh, planter=(x == -5.0 and p % 2 == 0))
    for x in (2.65, 5.0):
        window(c, "front", x, 1.6, 1.0, 1.15, W, D, shutters=sh2 if p != 2 else None, boarded=(x == 5.0 and p in (1, 3)))
    for x in (-4.2, -1.4, 1.4, 4.2):
        window(c, "back", x, 1.6, 1.0, 1.1, W, D)
    window(c, "left", 0.0, 1.6, 1.0, 1.1, W, D, shutters=sh)
    window(c, "right", 0.0, 1.6, 1.0, 1.1, W, D, shutters=sh2 if p != 2 else None)
    inside(c)
    with RoofBlock(c):
        y = H
        if upper:
            y = upper_floor(c, W, D, H, 2.5, [(-W / 2, 0, c.m("plaster2")), (0, W / 2, c.m("plaster3"))])
            wy = H + 0.2 + 1.3
            for x in (-5.0, -2.2):
                window(c, "front", x, wy, 1.0, 1.1, W, D, shutters=sh)
            for x in (2.2, 5.0):
                window(c, "front", x, wy, 1.0, 1.1, W, D, shutters=sh2 if p != 2 else None)
            for x in (-3.5, 3.5):
                window(c, "back", x, wy, 1.0, 1.1, W, D)
            window(c, "left", 0.0, wy, 1.0, 1.1, W, D)
            window(c, "right", 0.0, wy, 1.0, 1.1, W, D)
            balcony(c, -3.6, H + 0.2, 2.2, D / 2, plant=True, door_w=0.8)
            box("Party_Pilaster", (0.3, 2.5, 0.12), (0.0, H + 0.2 + 1.25, D / 2 + 0.04), c.m("frame"), c.r, bevel=0)
        rf = Roof(c, 0, 0, W, D, y, 2.4 if upper else 2.6, over_s=0.5, over_e=0.42)
        rf.gable([c.m("plaster2" if upper else "plaster")], rows=4)
        t1 = rf.chimney(-3.4, -1.4)
        rf.chimney(3.6, 1.2 if p % 2 else -1.4, above=1.1)
        if p != 3:
            rf.antenna(-3.4, -1.4, t1)
        rf.dormer(3.6 if upper else -3.4, 1, c.m("plaster2"))
        rf.moss(-1.2, 0.6, 1, w=1.8)
        if p % 2:
            rf.moss(4.8, 0.3, 1, w=0.8, d=0.6, key="iron")


def _bungalow(c, garage):
    p = c.p
    W, D, H = 11.0, 7.0, 2.7
    cx = -2.0 if garage else 0.0
    wall = c.m("plaster")
    sh = c.m("accent")
    shell(c, W, D, H, [(cx, 2.0)], [(cx - W / 2, cx + W / 2, wall)], cx=cx, right=not garage)
    door(c, cx, 2.0, D, colour="accent_d", canopy=False)
    wear(c, W, D, H, cx=cx, sides=("front", "left"))
    # picture window with flower box, small window, back and sides
    window(c, "front", -3.2, 1.45, 2.2, 1.3, W, D, cx=cx, planter=True, shutters=None)
    window(c, "front", 3.4, 1.5, 1.0, 1.1, W, D, cx=cx, shutters=sh, boarded=(p == 2))
    for x in (-3.0, 0.5, 3.4):
        window(c, "back", x, 1.5, 1.0, 1.0, W, D, cx=cx)
    window(c, "left", 0.0, 1.5, 1.1, 1.1, W, D, cx=cx, shutters=sh if p % 2 == 0 else None)
    if not garage:
        window(c, "right", 0.0, 1.5, 1.1, 1.1, W, D, cx=cx, shutters=sh if p % 2 == 0 else None)
    inside(c)
    if garage:
        _garage(c, cx + W / 2, H)
    with RoofBlock(c):
        rf = Roof(c, cx, 0, W, D, H, 1.4, over_s=0.7, over_e=0.7)
        rf.hip(rows=3)
        top = rf.chimney(cx + 2.4, -1.0 if p % 2 else 1.0, above=1.0)
        if p == 0:
            rf.antenna(cx + 2.4, 1.0, top)


def _garage(c, x0, Hh):
    """Garage 4x6 against the bungalow's east wall x0, front set back 1 m (z -3.5..2.5), roll door to the street."""
    W, D = 4.0, 6.0
    gx, gz = x0 + W / 2, -0.5
    Hg = 2.45
    gm = c.m("plaster2")
    zf = gz + D / 2
    # the bungalow's east wall: outside part in front of the garage, partition with a doorway behind it
    x = x0 - T / 2
    wall_z(c, "Wall_Right", x, zf, 3.5, Hh, c.m("plaster"))
    for z0, z1 in ((-3.5, -0.5), (0.9, zf)):
        wall_z(c, "Wall_Partition", x, z0, z1, 2.4, c.m("plaster"), t=0.2)
    box("Floor", (W - 0.1, 0.1, D - 0.1), (gx, 0.05, gz), c.m("concrete"), c.r, bevel=0)
    wall_z(c, "Wall_Right", x0 + W - T / 2, gz - D / 2, zf, Hg, gm)
    box("Wall_Back", (W, Hg, T), (gx, Hg / 2, gz - D / 2 + T / 2), gm, c.r, bevel=0.03)
    kit.col("Back", (W, Hg, T), (gx, Hg / 2, gz - D / 2 + T / 2), c.r)
    zw = zf - T / 2
    for a, b in ((x0, x0 + 0.45), (x0 + W - 0.45, x0 + W)):
        box("Wall_Front", (b - a, Hg, T), ((a + b) / 2, Hg / 2, zw), gm, c.r, bevel=0.02)
    box("Wall_Front", (W - 0.9, Hg - 2.15, T), (gx, 2.15 + (Hg - 2.15) / 2, zw), gm, c.r, bevel=0.02)
    kit.col("Front", (W, Hg, T), (gx, Hg / 2, zw), c.r)
    # roll door: slats, two guides, handle, a dent
    rw = W - 0.9
    for i in range(7):
        y = 0.15 + i * 0.29 + 0.14
        box("Deco_RollDoor", (rw, 0.27, 0.06), (gx, y, zf - 0.08), c.m("garage" if i % 2 else "garage_d"), c.r, bevel=0)
    for s in (-1, 1):
        box("Deco_RollGuide", (0.08, 2.15, 0.1), (gx + s * (rw / 2 + 0.03), 1.07, zf - 0.04), c.m("steel_d"), c.r, bevel=0)
    box("Deco_RollBox", (rw + 0.2, 0.3, 0.3), (gx, 2.25, zf - 0.05), c.m("steel_d"), c.r, bevel=0.01)
    box("Deco_RollHandle", (0.4, 0.06, 0.08), (gx, 0.5, zf - 0.03), c.m("iron"), c.r, bevel=0)
    box("Deco_Rust", (0.9, 0.5, 0.02), (gx - 0.7, 0.5, zf - 0.04), c.m("rust"), c.r, bevel=0)
    st = [c.m("stone"), c.m("stone_l")]
    box("Deco_Plinth", (0.2, 0.3, D), (x0 + W - 0.04, 0.15, gz), st, c.r, bevel=0.02,
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    box("Deco_Plinth", (W, 0.3, 0.2), (gx, 0.15, gz - D / 2 + 0.04), st, c.r, bevel=0.02,
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    box("Deco_Driveway", (W - 0.6, 0.03, 0.9), (gx, 0.015, zf + 0.45), c.m("concrete_d"), c.r, bevel=0)
    window(c, "right", gz - 1.0, 1.6, 0.9, 0.5, 2 * (x0 + W), 7.0, cross=False, sill=False)
    with RoofBlock(c):
        # shed roof of corrugated sheet, falling to the back
        za, zb = zf + 0.3, gz - D / 2 - 0.2
        xa, xb = x0 - 0.05, x0 + W + 0.76
        ya, yb = Hg + 0.35, Hg + 0.02
        prism("Deco_Roof_Garage", [(za, ya), (zb, yb), (zb, yb - 0.1), (za, ya - 0.1)], (xb - xa) / 2,
              ((xa + xb) / 2, 0, 0), [c.m("garage"), c.m("garage_d")], c.r, bevel=0.01,
              tone=lambda f: 0 if f.normal.y > 0.5 else 1)
        for i in range(6):
            x = xa + 0.4 + i * (xb - xa - 0.8) / 5
            prism("Deco_Roof_Rib", [(za, ya + 0.03), (zb, yb + 0.03), (zb, yb), (za, ya)], 0.03, (x, 0, 0),
                  c.m("garage_d"), c.r)
        box("Deco_Roof_Rust", (1.2, 0.02, 1.6), (xa + 1.4, (ya + yb) / 2 + 0.04, -0.2), c.m("rust"), c.r, bevel=0,
            rot=(-math.degrees(math.atan2(ya - yb, za - zb)), 0, 0))
        box("Deco_Roof_Gutter", (xb - xa, 0.1, 0.12), ((xa + xb) / 2, yb - 0.08, zb - 0.05), c.m("steel_d"), c.r,
            bevel=0)


def _townhouse(c):
    W, D, H, H2 = 7.0, 9.0, 3.0, 2.6
    p = c.p
    wall = c.m("plaster")
    sh = c.m("accent")
    shell(c, W, D, H, [(0.0, 1.8)], [(-W / 2, W / 2, wall)])
    door(c, 0.0, 1.8, D, colour=("accent_d", "door_red", "door_blue", "door_green")[p], canopy_w=2.3)
    wear(c, W, D, H, sides=("front", "left"))
    window(c, "front", -2.4, 1.6, 0.9, 1.25, W, D, shutters=sh, planter=(p % 2 == 0))
    window(c, "front", 2.4, 1.6, 0.9, 1.25, W, D, shutters=sh, loose=(p == 1))
    for z in (-2.4, 1.2):
        window(c, "left", z, 1.6, 1.0, 1.1, W, D, boarded=(p == 3 and z > 0))
        window(c, "right", z, 1.6, 1.0, 1.1, W, D)
    window(c, "back", 1.4, 1.6, 1.0, 1.1, W, D)
    inside(c)
    with RoofBlock(c):
        y = upper_floor(c, W, D, H, H2, [(-W / 2, W / 2, c.m("plaster2"))])
        y1 = H + 0.2
        # oriel (bay window) in the middle of the front, on two brackets
        ox, ow, od, oh = 0.0, 2.2, 0.6, 1.8
        zf = D / 2
        box("Oriel", (ow, oh, od), (ox, y1 + 0.35 + oh / 2, zf + od / 2), c.m("plaster2"), c.r, bevel=0.02)
        prism("Oriel_Roof", [(zf, y1 + 0.35 + oh), (zf + od + 0.15, y1 + 0.3 + oh), (zf + od + 0.15, y1 + 0.38 + oh),
                             (zf, y1 + 0.55 + oh)], ow / 2 + 0.1, (ox, 0, 0), [c.m("roof"), c.m("roof_d")], c.r,
              bevel=0.01, tone=lambda f: 1 if f.normal.y < 0.3 else 0)
        box("Oriel_Base", (ow + 0.1, 0.18, od + 0.08), (ox, y1 + 0.3, zf + od / 2), c.m("frame"), c.r, bevel=0)
        for s in (-1, 1):
            prism("Oriel_Bracket", [(zf, y1 - 0.4), (zf, y1 + 0.22), (zf + od - 0.05, y1 + 0.22)], 0.06,
                  (ox + s * (ow / 2 - 0.25), 0, 0), c.m("frame"), c.r)
        box("Oriel_Frame", (ow - 0.3, 1.2, 0.05), (ox, y1 + 1.25, zf + od + 0.02), c.m("frame"), c.r, bevel=0)
        box("Oriel_Window", (ow - 0.45, 1.05, 0.06), (ox, y1 + 1.25, zf + od + 0.03), c.m("glass"), c.r, bevel=0)
        for s in (-1, 1):
            box("Oriel_Cross", (0.05, 1.05, 0.07), (ox + s * 0.32, y1 + 1.25, zf + od + 0.035), c.m("frame"), c.r, bevel=0)
            box("Oriel_SideWin", (0.06, 1.0, 0.3), (ox + s * (ow / 2 + 0.02), y1 + 1.25, zf + od / 2), c.m("glass"),
                c.r, bevel=0)
        for s in (-1, 1):
            window(c, "front", s * 2.55, y1 + 1.3, 0.7, 1.1, W, D)
        for z in (-2.4, 1.2):
            window(c, "left", z, y1 + 1.3, 0.9, 1.1, W, D, shutters=sh if p != 2 else None)
            window(c, "right", z, y1 + 1.3, 0.9, 1.1, W, D)
        window(c, "back", -1.2, y1 + 1.3, 1.0, 1.1, W, D)
        rf = Roof(c, 0, 0, D, W, y, 2.9, over_s=0.45, over_e=0.5, axis="z")
        rf.gable([c.m("plaster2")], rows=4, vent=False)
        # gable window to the street, a small vent at the back
        box("Deco_Gable_WinFrame", (0.9, 1.0, 0.06), (0, y + 0.95, D / 2 + 0.03), c.m("frame"), c.r, bevel=0)
        box("Deco_Gable_Win", (0.7, 0.8, 0.07), (0, y + 0.95, D / 2 + 0.035), c.m("glass"), c.r, bevel=0)
        box("Deco_Gable_Vent", (0.5, 0.5, 0.06), (0, y + 1.0, -D / 2 - 0.03), c.m("wood_d"), c.r, bevel=0)
        top = rf.chimney(-2.6, 1.5 if p % 2 else -1.5, above=1.2)
        if p != 1:
            rf.antenna(-2.6, 1.5 if p % 2 else -1.5, top)
        rf.moss(1.2, 0.55, -1 if p % 2 else 1, w=1.2, d=1.4)


def _two_storey(c):
    """A townhouse with a real upper floor. What belongs to it is called Up_*, the roof Deco_Roof*/Deco_Gable*, the flight
    Stair*; everything else is the ground floor. The editor (TwoStoreyHouse) sorts the parts into a StoreyBuilding."""
    W, D, H = 7.0, 9.0, 3.9
    S, H2 = interior.rooms.STOREY, 6.8
    p = c.p
    plan = interior.rooms.plan_of(f"House_TwoStorey_{p}")
    wall, wall2, sh = c.m("plaster"), c.m("plaster2"), c.m("accent")
    dx, dw = DOORS["TwoStorey"][0]
    shell(c, W, D, H, [(dx, dw)], [(-W / 2, W / 2, wall)])
    door(c, dx, dw, D, colour=("accent_d", "door_red", "door_blue", "door_green")[p], canopy_w=2.3)
    wear(c, W, D, 3.0, sides=("front", "left"))

    # the walls above, set off by a band of wood on all sides
    zi, xi = D / 2 - T, W / 2 - T
    for s, side in ((1, "front"), (-1, "back")):
        wall_x(c, "Up_Wall_" + side.capitalize(), side, -W / 2, W / 2, H2, wall2, D, y0=H)
    for s, side in ((-1, "Left"), (1, "Right")):
        wall_z(c, "Up_Wall_" + side, s * (W / 2 - T / 2), -zi, zi, H2, wall2, y0=H)
    for s in (-1, 1):
        for y, h, d, m in ((H + 0.06, 0.24, 0.1, "wood_d"), (H2 - 0.1, 0.16, 0.08, "plaster_d")):
            box("Up_Band", (W + 2 * d, h, d), (0, y, s * (D / 2 + d / 2)), c.m(m), c.r, bevel=0)
            box("Up_Band", (d, h, D), (s * (W / 2 + d / 2), y, 0), c.m(m), c.r, bevel=0)

    # windows on both floors, each with its reveal and pane on the inside
    def win(side, along, y, w, h, up=False, **k):
        pre = set(bpy.data.objects)
        window(c, side, along, y, w, h, W, D, **k)
        s = 1 if side in ("front", "right") else -1
        for grow, off, m in ((0.12, 0.015, "frame"), (0.0, 0.03, "glass_l")):
            size = (w + grow, h + grow, 0.03) if side in ("front", "back") else (0.03, h + grow, w + grow)
            at = (along, y, s * (zi - off)) if side in ("front", "back") else (s * (xi - off), y, along)
            box("Deco_WindowIn", size, at, c.m(m), c.r, bevel=0)
        if up:
            for o in list(bpy.data.objects):
                if o not in pre:
                    o.name = "Up_" + o.name

    win("front", -2.75, 1.6, 0.8, 1.25, shutters=None, planter=(p % 2 == 0))
    win("front", 1.35, 1.6, 0.9, 1.25, shutters=sh, loose=(p == 1))
    win("left", 2.4, 1.6, 1.0, 1.1)
    win("left", -1.9, 1.6, 1.0, 1.1, boarded=(p == 3))
    win("back", -1.8, 1.6, 1.0, 1.1)
    win("back", 0.9, 1.7, 0.7, 0.8)
    y = S + 1.55
    for x in (-2.05, 0.0, 2.05):
        win("front", x, y, 0.85, 1.25, up=True, shutters=sh, planter=(x == 0.0 or p % 2 == 0), boarded=(p == 3 and x > 0))
    for z in (2.7, -0.4, -3.1):
        win("left", z, y, 0.9, 1.1, up=True)
    for z in (2.7, -0.8):
        win("right", z, y, 0.9, 1.1, up=True)
    win("back", -1.7, y, 0.7, 0.8, up=True)
    win("back", 1.7, y, 0.9, 1.1, up=True)

    _stair(c, plan, S)
    inside(c)

    rf = Roof(c, 0, 0, D, W, H2, 2.8, over_s=0.45, over_e=0.5, axis="z")
    rf.gable([wall2], rows=4, vent=False)
    with RoofBlock(c):
        box("Deco_Gable_WinFrame", (0.9, 1.0, 0.06), (0, H2 + 0.95, D / 2 + 0.03), c.m("frame"), c.r, bevel=0)
        box("Deco_Gable_Win", (0.7, 0.8, 0.07), (0, H2 + 0.95, D / 2 + 0.035), c.m("glass"), c.r, bevel=0)
        # timber in the gable: two rafters and a beam
        for s in (-1, 1):
            seg("Deco_Gable_Timber", (s * 3.2, H2 + 0.12, D / 2 + 0.04), (0.0, H2 + 2.62, D / 2 + 0.04), 0.14, 0.08, c.m("timber"), c.r)
        box("Deco_Gable_Timber", (6.2, 0.16, 0.08), (0, H2 + 0.16, D / 2 + 0.04), c.m("timber"), c.r, bevel=0)
        box("Deco_Gable_Vent", (0.5, 0.5, 0.06), (0, H2 + 1.0, -D / 2 - 0.03), c.m("wood_d"), c.r, bevel=0)
        top = rf.chimney(-2.4, 1.4 if p % 2 else -1.4, above=1.2)
        if p != 1:
            rf.antenna(-2.4, 1.4 if p % 2 else -1.4, top)
        rf.moss(1.2, 0.55, -1 if p % 2 else 1, w=1.2, d=1.4)


def _stair(c, plan, S):
    """The flight along the right wall, its closed side, the floor above with the opening, the railing around it."""
    x, foot, head, w = plan.stair
    xi, zi = KINDS[c.kind][0] / 2 - T, KINDS[c.kind][1] / 2 - T
    left, right = x - w / 2, x + w / 2
    side = left - 0.06                       # the middle of the closed side, 12 cm thick
    n, run = 20, foot - head
    wood, wood_d, plaster = c.m("wood"), c.m("wood_d"), c.m("plaster3")
    for i in range(n - 1):
        z1 = foot - run * i / n
        y = S * (i + 1) / n
        # the tread reaches a little over the one below
        box("Stair_Step", (w, 0.05, run / n + 0.03), (x, y - 0.025, z1 - run / n / 2 + 0.015), wood, c.r, bevel=0)
        box("Stair_Riser", (w, S / n - 0.05, 0.03), (x, y - 0.05 - (S / n - 0.05) / 2, z1 - 0.015), wood_d, c.r, bevel=0)
    box("Stair_Riser", (w, S / n - 0.12, 0.03), (x, S - 0.12 - (S / n - 0.12) / 2, head + run / n - 0.015), wood_d, c.r, bevel=0)
    prism("Stair_Side", [(foot, 0.0), (foot, 0.22), (head, S - 0.13), (head, 0.0)], 0.06, (side, 0, 0), plaster, c.r)
    prism("Stair_String", [(foot, 0.22), (foot, 0.4), (head + 0.14, S - 0.13), (head, S - 0.13)], 0.075, (side, 0, 0), wood_d, c.r)
    box("Stair_End", (w + 0.12, S - 0.13, 0.12), (x - 0.06, (S - 0.13) / 2, head - 0.06), plaster, c.r, bevel=0)
    slope = S / run
    hand = lambda z: (foot - z) * slope + 0.95  # noqa: E731
    top = head + 0.3
    seg("Stair_Rail", (side, hand(foot - 0.05), foot - 0.05), (side, hand(top), top), 0.07, 0.07, wood_d, c.r)
    k = 7
    for i in range(k):
        z = foot - 0.05 - (foot - 0.05 - top) * i / (k - 1)
        base = (foot - z) * slope + 0.2
        box("Stair_Rail", (0.05, hand(z) - base, 0.05), (side, (hand(z) + base) / 2, z), wood_d, c.r, bevel=0)

    # the floor above: three plates around the opening
    hole1 = plan.upper.rooms[0].z1
    plates = [(-xi, left - 0.12, -zi, zi), (left - 0.12, xi, hole1, zi), (left - 0.12, xi, -zi, head)]
    for a, b, z0, z1 in plates:
        box("Up_Floor", (b - a, 0.12, z1 - z0), ((a + b) / 2, S - 0.06, (z0 + z1) / 2), c.m("floor_wood"), c.r, bevel=0)
        # up to the middle of the outer walls, one stands on it
        a2, b2 = a - (0.12 if a == -xi else 0), b + (0.12 if b == xi else 0)
        q0, q1 = z0 - (0.12 if z0 == -zi else 0), z1 + (0.12 if z1 == zi else 0)
        kit.col("Up_Deck", (b2 - a2, 0.3, q1 - q0), ((a2 + b2) / 2, S - 0.15, (q0 + q1) / 2), c.r)
    ln = hole1 - head
    mid = (hole1 + head) / 2
    box("Up_Rail", (0.07, 0.07, ln), (side, S + 0.97, mid), wood_d, c.r, bevel=0)
    box("Up_Rail", (0.12, 0.08, ln), (side, S + 0.04, mid), wood_d, c.r, bevel=0)
    for i in range(11):
        thick = 0.1 if i in (0, 10) else 0.045
        box("Up_Rail", (thick, 0.92 if thick < 0.1 else 1.06, thick), (side, S + (0.5 if thick < 0.1 else 0.53), head + 0.05 + (ln - 0.1) * i / 10), wood_d, c.r, bevel=0)

    # what one walks on and against
    ang, long = math.atan2(S, run), math.hypot(S, run)
    ny, nz = math.cos(ang), math.sin(ang)
    box("COL_RampWood", (w, 0.2, long), (x, S / 2 - 0.1 * ny, (foot + head) / 2 - 0.1 * nz), kit.M("col", "#FF00FF"), c.r, bevel=0,
        rot=(math.degrees(ang), 0, 0))
    k = 8
    for i in range(k):
        z1, z0 = foot - run * i / k, foot - run * (i + 1) / k
        h = min((foot - z0) * slope + 0.9, S + 1.0)
        kit.col("StairSide", (0.12, h, z1 - z0), (side, h / 2, (z0 + z1) / 2), c.r)
    kit.col("StairEnd", (w + 0.12, S - 0.3, 0.12), (x - 0.06, (S - 0.3) / 2, head - 0.06), c.r)
    kit.col("Up_Rail", (0.12, 1.0, ln), (side, S + 0.5, mid), c.r)


def _terrace(c):
    W, D, H, H2 = 18.0, 8.0, 3.0, 2.5
    p = c.p
    walls = [c.m("plaster"), c.m("plaster3"), c.m("plaster2")]
    order = [(p + i) % 3 for i in range(3)]
    bands = [(-9.0 + 6 * i, -3.0 + 6 * i, walls[order[i]]) for i in range(3)]
    ux = (-6.0, 0.0, 6.0)
    doors = [(x, 1.6) for x in ux]
    shell(c, W, D, H, doors, bands)
    dcol = ["door_red", "door_blue", "door_green", "door_ochre"]
    for i, x in enumerate(ux):
        door(c, x, 1.6, D, colour=dcol[(p + i) % 4], canopy_w=2.0, lamp=(i == 1))
    wear(c, W, D, H, sides=("front",))
    sh = c.m("accent")
    for i, x in enumerate(ux):
        for s in (-1, 1):
            window(c, "front", x + s * 1.98, 1.6, 0.8, 1.15, W, D, shutters=sh if i != 1 else None,
                   planter=(i == 1 and s < 0), boarded=(i == (p % 3) and s > 0 and p != 0))
        window(c, "back", x - 1.2, 1.6, 1.0, 1.1, W, D, sill=False)
    # dividing walls at the front: low garden walls between the doors
    for x in (-3.0, 3.0):
        box("Deco_DivWall", (0.25, 0.8, 1.2), (x, 0.4, D / 2 + 0.6), c.m("brick"), c.r, bevel=0)
    box("Deco_Bin", (0.6, 1.0, 0.6), (-8.4, 0.5, D / 2 + 0.45), c.m("bin"), c.r, bevel=0)
    inside(c)
    with RoofBlock(c):
        y = upper_floor(c, W, D, H, H2, [(a, b, walls[order[i]]) for i, (a, b, _) in enumerate(bands)])
        y1 = H + 0.2
        for i, x in enumerate(ux):
            for s in (-1, 1):
                window(c, "front", x + s * 1.5, y1 + 1.3, 0.9, 1.1, W, D, sill=False)
            window(c, "back", x, y1 + 1.3, 1.0, 1.1, W, D, sill=False)
        for x in (-3.0, 3.0):
            box("Party_Pilaster", (0.3, H2, 0.12), (x, y1 + H2 / 2, D / 2 + 0.04), c.m("frame"), c.r, bevel=0)
            box("Party_Pilaster", (0.3, H2, 0.12), (x, y1 + H2 / 2, -D / 2 - 0.04), c.m("frame"), c.r, bevel=0)
        window(c, "left", 0.0, y1 + 1.3, 0.9, 1.1, W, D)
        window(c, "right", 0.0, y1 + 1.3, 0.9, 1.1, W, D)
        rf = Roof(c, 0, 0, W, D, y, 2.3, over_s=0.5, over_e=0.35)
        rf.gable([c.m("plaster2")], rows=3, vent=False)
        for i, x in enumerate((-3.0, 3.0)):
            rf.chimney(x, -1.2, above=1.0)
        rf.dormer(ux[(p + 1) % 3], 1, walls[order[(p + 1) % 3]], w=1.4)
        rf.moss(ux[(p + 2) % 3], 0.5, 1, w=1.6)
        if p % 2:
            rf.moss(ux[p % 3] - 1.0, 0.3, 1, w=0.8, d=0.6, key="iron")


def _shop(c):
    W, D, H, H2 = 8.0, 9.0, 3.2, 2.5
    p = c.p
    wall = c.m("plaster")
    shell(c, W, D, H, [(0.0, 1.8)], [(-W / 2, W / 2, wall)], floor="tile_w")
    door(c, 0.0, 1.8, D, colour="accent_d", canopy=False, lamp=False, glass=True)
    zf = D / 2
    # shop windows: low riser, big pane with mullion and transom, frame
    for s in (-1, 1):
        x = s * 2.3
        box("Deco_Riser", (2.4, 0.55, 0.1), (x, 0.47, zf + 0.04), c.m("accent_d"), c.r, bevel=0)
        box("Deco_WindowFrame", (2.5, 1.95, 0.07), (x, 1.68, zf + 0.03), c.m("accent"), c.r, bevel=0)
        box("Deco_Window", (2.3, 1.75, 0.08), (x, 1.68, zf + 0.04), c.m("glass"), c.r, bevel=0)
        box("Deco_WindowFrame_Cross", (2.3, 0.06, 0.09), (x, 2.2, zf + 0.045), c.m("accent"), c.r, bevel=0)
        box("Deco_WindowFrame_Cross", (0.06, 1.2, 0.09), (x, 1.4, zf + 0.045), c.m("accent"), c.r, bevel=0)
    if p == 2:
        box("Deco_Board", (1.0, 0.18, 0.04), (2.0, 1.4, zf + 0.1), c.m("wood_l"), c.r, bevel=0, rot=(0, 0, 18))
        box("Deco_Board", (1.0, 0.18, 0.04), (2.4, 1.6, zf + 0.12), c.m("wood_m"), c.r, bevel=0, rot=(0, 0, -14))
    # sign board with letters
    box("Deco_Sign", (W - 0.8, 0.5, 0.08), (0, 2.82, zf + 0.05), c.m("sign"), c.r, bevel=0.01)
    rng = c.rng
    x = -W / 2 + 0.9
    while x < W / 2 - 0.9:
        lw = rng.uniform(0.3, 0.55)
        box("Deco_SignLetter", (lw, 0.26, 0.03), (x + lw / 2, 2.82, zf + 0.1), c.m("sign_txt"), c.r, bevel=0)
        x += lw + rng.uniform(0.1, 0.2) + (0.3 if rng.random() < 0.2 else 0)
    # striped awning over both windows (one stripe torn on some palettes)
    # four stripes over each window, none over the door
    aw = (W / 2 - 0.3 - 1.0) / 4
    for i in range(8):
        ax = -W / 2 + 0.3 + aw * (i + 0.5) if i < 4 else 1.0 + aw * (i - 3.5)
        torn = (p in (1, 3) and i == 2 + p)
        y_end = 1.95 if torn else 2.18
        m = c.m("accent") if i % 2 == 0 else c.m("awning_w")
        prism("Deco_Awning", [(zf + 0.1, 2.58), (zf + 1.2, y_end + 0.1), (zf + 1.2, y_end + 0.03), (zf + 0.1, 2.51)],
              aw / 2, (ax, 0, 0), m, c.r)
        box("Deco_AwningFlap", (aw, 0.22, 0.03), (ax, y_end - 0.04, zf + 1.21), m, c.r, bevel=0)
    for s in (-1, 1):
        seg("Deco_AwningArm", (s * 3.3, 2.55, zf + 0.06), (s * 3.3, 2.17, zf + 1.15), 0.04, 0.04, c.m("iron"), c.r)
    # side and back windows, a bench and a crate by the door
    window(c, "left", -2.0, 1.6, 1.0, 1.1, W, D)
    window(c, "right", -2.5, 1.6, 1.0, 1.1, W, D, boarded=(p == 1))
    window(c, "back", 1.5, 1.7, 0.8, 0.9, W, D)
    wear(c, W, D, H, sides=("left",))
    box("Deco_Crate", (0.6, 0.45, 0.5), (-3.3, 0.23, zf + 0.5), c.m("wood_l"), c.r, bevel=0)
    box("Deco_Crate", (0.6, 0.45, 0.5), (-3.25, 0.68, zf + 0.5), c.m("wood_m"), c.r, bevel=0, rot_y=12)
    inside(c)
    with RoofBlock(c):
        y = upper_floor(c, W, D, H, H2, [(-W / 2, W / 2, c.m("plaster2"))], cornice="accent_d")
        y1 = H + 0.2
        sh = c.m("accent")
        for s in (-1, 1):
            window(c, "front", s * 2.6, y1 + 1.3, 0.9, 1.15, W, D, shutters=sh if p != 3 else None)
        balcony(c, 0.0, y1, 2.2, zf, plant=True, door_w=0.9)
        # laundry line on the balcony
        box("Line", (2.0, 0.02, 0.02), (0, y1 + 1.55, zf + 0.75), c.m("awning_w"), c.r, bevel=0)
        for i, hx in enumerate(("door_blue", "awning_w", "flower")):
            box("Laundry", (0.4, 0.5, 0.03), (-0.6 + i * 0.55, y1 + 1.3, zf + 0.75), c.m(hx), c.r, bevel=0)
        for z in (-2.0, 1.5):
            window(c, "left", z, y1 + 1.3, 0.9, 1.1, W, D)
            window(c, "right", z, y1 + 1.3, 0.9, 1.1, W, D, shutters=sh if p % 2 == 0 else None)
        window(c, "back", 0.0, y1 + 1.3, 1.0, 1.1, W, D)
        # flat roof behind a stepped false front (a shop, not a house)
        flat_roof(c, -W / 2 - 0.1, W / 2 + 0.1, -D / 2 - 0.1, D / 2 + 0.1, y - 0.05, edge="plaster2_d", eh=0.45)
        box("FalseFront", (W + 0.1, 1.1, 0.24), (0, y + 0.55, D / 2 - 0.02), c.m("plaster2"), c.r, bevel=0.02)
        box("FalseFront_Top", (3.4, 0.6, 0.24), (0, y + 1.4, D / 2 - 0.02), c.m("plaster2"), c.r, bevel=0.02)
        box("FalseFront_Cap", (W + 0.3, 0.1, 0.36), (0, y + 1.12, D / 2 - 0.02), c.m("accent_d"), c.r, bevel=0)
        box("FalseFront_Cap", (3.6, 0.1, 0.36), (0, y + 1.72, D / 2 - 0.02), c.m("accent_d"), c.r, bevel=0)
        box("FalseFront_Plate", (2.0, 0.36, 0.04), (0, y + 1.38, D / 2 + 0.11), c.m("frame"), c.r, bevel=0)
        box("FalseFront_Band", (W + 0.12, 0.12, 0.05), (0, y + 0.7, D / 2 + 0.11), c.m("accent"), c.r, bevel=0)
        # roof clutter: tank on legs, vent, chimney stack, tar patches
        cx_, cz_ = 1.8, -2.0
        cyl("Tank", 0.55, 1.1, (cx_, y + 1.0, cz_), [c.m("steel"), c.m("rust")], c.r, verts=10,
            tone=lambda f: 1 if f.normal.y < -0.3 or f.center.y < -0.4 else 0)
        for s in (-1, 1):
            box("TankLeg", (0.08, 0.5, 0.08), (cx_ + s * 0.35, y + 0.4, cz_), c.m("iron"), c.r, bevel=0)
        box("Vent", (0.5, 0.45, 0.5), (-1.0, y + 0.4, -3.0), c.m("steel_d"), c.r, bevel=0.02)
        box("Chimney_Stack", (0.6, 1.3, 0.6), (-2.6, y + 0.8, -1.2), [c.m("brick"), c.m("brick_d")], c.r, bevel=0.02,
            tone=lambda f: 1 if f.normal.x < -0.5 or f.normal.z < -0.5 else 0)
        box("Chimney_Cap", (0.74, 0.1, 0.74), (-2.6, y + 1.5, -1.2), c.m("concrete"), c.r, bevel=0.01)
        lp.empty("Chimney", kit.U(-2.6, y + 1.6, -1.2), parent=c.r)
        box("Patch", (1.6, 0.03, 1.1), (-0.6 + p * 0.3, y + 0.19, 0.6), c.m("tar_l"), c.r, bevel=0)
        box("Hatch", (0.8, 0.12, 0.8), (0.8, y + 0.22, -0.6), c.m("steel_d"), c.r, bevel=0)
        if p % 2:
            box("Patch", (0.9, 0.03, 0.8), (2.2, y + 0.19, 1.8), c.m("moss"), c.r, bevel=0)


def _farmhouse(c):
    W, D, H, H2 = 14.0, 9.0, 3.0, 2.6
    p = c.p
    wall = c.m("plaster")
    shell(c, W, D, H, [(0.0, 2.0)], [(-W / 2, W / 2, wall)], plinth_h=0.9, floor="floor_wood")
    door(c, 0.0, 2.0, D, colour="wood_m", canopy_w=2.8)
    wear(c, W, D, H, sides=("front", "left", "right"))
    sh = c.m("accent") if p != 3 else c.m("wood_m")
    for x in (-5.2, -2.6, 2.6, 5.2):
        window(c, "front", x, 1.7, 0.9, 1.1, W, D, shutters=sh, planter=(x == 2.6),
               boarded=(p == 1 and x == 5.2))
    for x in (-3.0, 3.0):
        window(c, "back", x, 1.7, 0.9, 1.0, W, D)
    for z in (-2.0, 2.0):
        window(c, "left", z, 1.7, 0.9, 1.1, W, D, shutters=sh if z > 0 else None)
        window(c, "right", z, 1.7, 0.9, 1.1, W, D)
    # quoins: stone blocks on the front corners
    for s in (-1, 1):
        for k in range(3):
            yy = 1.15 + k * 0.45
            box("Deco_Quoin", (0.5 if k % 2 else 0.35, 0.4, 0.08), (s * (W / 2 - 0.2 - (0.07 if k % 2 else 0)), yy,
                                                                  D / 2 + 0.03), c.m("stone_l"), c.r, bevel=0)
    # bench by the door, woodpile on the left side under a board roof
    box("Deco_Bench", (1.6, 0.08, 0.4), (-1.9, 0.45, D / 2 + 0.4), c.m("wood"), c.r, bevel=0.01)
    for s in (-1, 1):
        box("Deco_BenchLeg", (0.08, 0.45, 0.35), (-1.9 + s * 0.65, 0.22, D / 2 + 0.4), c.m("wood_d"), c.r, bevel=0)
    box("Deco_Woodpile", (0.6, 1.2, 2.4), (-W / 2 - 0.4, 0.6, -0.25), [c.m("wood_l"), c.m("wood_m")], c.r, bevel=0,
        tone=lambda f: 0 if abs(f.normal.x) > 0.5 else 1)
    box("Deco_WoodpileRoof", (0.8, 0.06, 2.5), (-W / 2 - 0.42, 1.26, -0.25), c.m("wood_d"), c.r, bevel=0, rot=(0, 0, -12))
    inside(c)
    with RoofBlock(c):
        y = upper_floor(c, W, D, H, H2, [(-W / 2, W / 2, c.m("plaster3"))], cornice="timber")
        y1 = H + 0.2
        tm = c.m("timber")
        zf, zb = D / 2 + 0.03, -D / 2 - 0.03
        # timber frame: sill and head beams, posts, braces at the corners (front and back), posts on the sides
        for z in (zf, zb):
            for yy in (y1 + 0.08, y1 + H2 - 0.2):
                box("Timber", (W + 0.04, 0.16, 0.06), (0, yy, z), tm, c.r, bevel=0)
            for x in ((-W / 2 + 0.1, -4.0, -1.2, 1.2, 4.0, W / 2 - 0.1) if z > 0 else (-W / 2 + 0.1, -1.2, 1.2, W / 2 - 0.1)):
                box("Timber", (0.16, H2 - 0.2, 0.06), (x, y1 + (H2 - 0.2) / 2 + 0.05, z), tm, c.r, bevel=0)
            for x0, x1 in ((-W / 2 + 0.1, -W / 2 + 1.5), (W / 2 - 0.1, W / 2 - 1.5)):
                seg("Timber_Brace", (x0, y1 + 0.15, z), (x1, y1 + H2 - 0.3, z), 0.14, 0.06, tm, c.r)
        for x in (-W / 2 - 0.03, W / 2 + 0.03):
            for zz in (-2.9, 2.9):
                box("Timber", (0.06, H2 - 0.2, 0.16), (x, y1 + (H2 - 0.2) / 2 + 0.05, zz), tm, c.r, bevel=0)
            box("Timber", (0.06, 0.16, D), (x, y1 + H2 - 0.2, 0), tm, c.r, bevel=0)
        for x in (-5.2, -2.6, 2.6, 5.2):
            window(c, "front", x, y1 + 1.3, 0.8, 1.0, W, D, shutters=sh, frame_key="frame")
        for x in (-2.6, 2.6):
            window(c, "back", x, y1 + 1.3, 0.8, 1.0, W, D, sill=False)
        window(c, "left", -1.45, y1 + 1.3, 0.8, 1.0, W, D, sill=False)
        window(c, "right", 1.45, y1 + 1.3, 0.8, 1.0, W, D, sill=False)
        # wooden gallery across the middle of the front
        gw, gd = 4.6, 0.95
        zf0 = D / 2
        box("BalconyDoor", (0.9, 1.9, 0.08), (0, y1 + 1.0, zf0 + 0.04), c.m("wood_m"), c.r, bevel=0)
        box("Gallery_Floor", (gw, 0.12, gd), (0, y1 + 0.04, zf0 + gd / 2), c.m("wood"), c.r, bevel=0.01)
        for i in range(5):
            x = -gw / 2 + 0.06 + i * (gw - 0.12) / 4
            box("Gallery_Post", (0.1, 1.0, 0.1), (x, y1 + 0.55, zf0 + gd - 0.06), c.m("timber"), c.r, bevel=0)
        for yy, key in ((y1 + 0.35, "wood_l"), (y1 + 0.62, "wood"), (y1 + 0.98, "wood_m")):
            box("Gallery_Board", (gw, 0.18, 0.04), (0, yy, zf0 + gd - 0.02), c.m(key), c.r, bevel=0)
        for s in (-1, 1):
            box("Gallery_Side", (0.04, 0.18, gd), (s * gw / 2, y1 + 0.98, zf0 + gd / 2), c.m("wood_m"), c.r, bevel=0)
            prism("Gallery_Bracket", [(zf0, y1 - 0.6), (zf0, y1 - 0.02), (zf0 + gd - 0.1, y1 - 0.02)], 0.06,
                  (s * (gw / 2 - 0.4), 0, 0), tm, c.r)
        box("Gallery_FlowerBox", (1.6, 0.22, 0.25), (-1.2, y1 + 1.12, zf0 + gd + 0.08), c.m("wood_m"), c.r, bevel=0)
        blob("Gallery_Flowers", (0.7, 0.16, 0.14), (-1.2, y1 + 1.28, zf0 + gd + 0.08),
             [c.m("leaf_d"), c.m("flower"), c.m("flower_y")], c.r, seed=5 + p, subdiv=1)
        rf = Roof(c, 0, 0, W, D, y, 3.3, over_s=0.8, over_e=0.7)
        rf.gable([c.m("timber"), c.m("wood_m")], rows=4, vent=False)
        for e in (-1, 1):
            rf.rbox("Deco_Gable_Boards", 0.05, 2.0, 2.2, e * (W / 2 + 0.03), y + 1.0, 0.0, c.m("wood_m"))
        top = rf.chimney(-3.4, -1.6, above=1.3, brick="stone")
        rf.chimney(3.0, 1.6 if p % 2 else -1.8, above=1.0)
        rf.moss(4.6, 0.55, 1, w=2.0, d=1.3)
        rf.moss(-1.0 if p % 2 else 1.5, 0.35, 1, w=1.1, d=0.8, key="moss")
        if p in (1, 2):
            rf.moss(-5.0, 0.6, 1, w=0.8, d=0.6, key="iron")


BUILD = {
    "Single": lambda c: _single(c, False),
    "SingleUpper": lambda c: _single(c, True),
    "Double": lambda c: _double(c, False),
    "DoubleUpper": lambda c: _double(c, True),
    "Bungalow": lambda c: _bungalow(c, False),
    "BungalowGarage": lambda c: _bungalow(c, True),
    "Townhouse": _townhouse,
    "Terrace": _terrace,
    "Shop": _shop,
    "Farmhouse": _farmhouse, "TwoStorey": _two_storey,
}


def _balance(c, kind):
    """Keeps the footprint centre on the origin (kit2 contract): if the front reaches further out than the back
    (balcony, canopy), a flagstone patio at the back evens it out (and the other way round, a path at the front)."""
    zs = _extent(c.r)
    if zs is None:
        return
    zmin, zmax = zs
    W, D, _ = KINDS[kind]
    diff = zmax + zmin
    if abs(diff) < 0.04:
        return
    if diff > 0:
        z0, z1 = zmin - diff, -D / 2
        box("Deco_Patio", (min(W - 1.0, 3.6), 0.04, z1 - z0), (-W * 0.15, 0.02, (z0 + z1) / 2),
            [c.m("concrete"), c.m("concrete_d")], c.r, bevel=0, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    else:
        z0, z1 = D / 2 + 0.6, zmax - diff
        box("Deco_Path", (1.2, 0.04, z1 - z0), (0, 0.02, (z0 + z1) / 2), c.m("concrete_d"), c.r, bevel=0)


def _extent(root):
    bpy.context.view_layer.update()
    zs = []
    for o in root.children_recursive:
        if o.type != 'MESH' or o.name.startswith("COL_"):
            continue
        for v in o.data.vertices:
            zs.append(-(o.matrix_world @ v.co).y)
    return (min(zs), max(zs)) if zs else None


def house(kind, palette_index):
    """Builds House_<kind>_<palette_index> and returns its root (no reset, no export)."""
    if kind not in BUILD:
        raise KeyError(f"unknown house kind {kind}")
    c = Ctx(kind, palette_index)
    BUILD[kind](c)
    if c.wear:
        _wear(c, *c.wear)
    _balance(c, kind)
    return c.r


# ================================================================ cutaway check (Unity grouping, SuburbsMeshMerge)

def room_of(kind):
    """Room rectangle (cx, cz, w, d) Unity uses for the cutaway and the grouping (Plot.Center, HouseSize)."""
    W, D, _ = KINDS[kind]
    return (0.0, 0.0, W, D)


def cutaway_report(root, kind):
    """Emulates SuburbsMeshMerge.BuildingGroups on the unmerged model. Returns a dict with the groups, the room
    group's top, whether the roof covers the room middle, the renderer count and the errors."""
    bpy.context.view_layer.update()
    cx, cz, w, d = room_of(kind)
    hx, hz = w / 2, d / 2
    inv = root.matrix_world.inverted()
    groups, mats = {}, set()
    rerouted = set()
    for o in root.children_recursive:
        if o.type != 'MESH':
            continue
        n = re.sub(r"\.\d{3,}$", "", o.name)
        if n.startswith("COL_"):
            continue
        mw = inv @ o.matrix_world
        pts = [mw @ v.co for v in o.data.vertices]
        if not pts:
            continue
        xs = [-p.x for p in pts]
        ys = [p.z for p in pts]
        zs = [-p.y for p in pts]
        lo = (min(xs), min(ys), min(zs))
        hi = (max(xs), max(ys), max(zs))
        ctr = ((lo[0] + hi[0]) / 2 - cx, (lo[2] + hi[2]) / 2 - cz)
        in_room = abs(ctr[0]) < hx - 0.6 and abs(ctr[1]) < hz - 0.6
        if n.startswith(("Deco_Roof", "Deco_Gable")):
            g = "Deco_Roof"
        elif in_room and not n.startswith("Floor") and hi[1] > ROOM_MAX:
            g = "Deco_Roof"
            rerouted.add(n)
        elif n.startswith(("Floor", "Room_")) or in_room:
            g = "Inside"
        elif abs(ctr[1]) / hz >= abs(ctr[0]) / hx:
            g = "Wall_Front" if ctr[1] > 0 else "Wall_Back"
        else:
            g = "Wall_Right" if ctr[0] > 0 else "Wall_Left"
        e = groups.setdefault(g, dict(lo=list(lo), hi=list(hi), parts=0))
        e["lo"] = [min(a, b) for a, b in zip(e["lo"], lo)]
        e["hi"] = [max(a, b) for a, b in zip(e["hi"], hi)]
        e["parts"] += 1
        for slot in o.material_slots:
            if slot.material:
                mats.add(slot.material.name)
    errors = []
    room_top = groups.get("Inside", {}).get("hi", [0, 0, 0])[1]
    if room_top > ROOM_MAX + 0.01:
        errors.append(f"room group reaches {room_top:.2f} m")
    roof = groups.get("Deco_Roof")
    covers = bool(roof) and roof["lo"][0] < cx < roof["hi"][0] and roof["lo"][2] < cz < roof["hi"][2]
    if not covers:
        errors.append("roof does not cover the room middle")
    for g in ("Deco_Roof", "Wall_Front", "Wall_Back", "Wall_Left", "Wall_Right", "Inside"):
        if g not in groups:
            errors.append("missing group " + g)
    if len(groups) > 6:
        errors.append(f"{len(groups)} renderers > 6")
    walls_top = max(groups[g]["hi"][1] for g in groups if g.startswith("Wall_")) if groups else 0
    return dict(kind=kind, groups=sorted(groups), renderers=len(groups), room_top=round(room_top, 3),
                roof_covers=covers, materials=len(mats), walls_top=round(walls_top, 2),
                rerouted_to_roof=sorted(rerouted), errors=errors)


def storey_report(root, kind):
    """The same for a house with a real upper floor: emulates TwoStoreyHouse in the editor. Everything has its storey, the
    parts of the storeys keep to their height, all outer walls are there, one renderer per group."""
    bpy.context.view_layer.update()
    W, D, _ = KINDS[kind]
    groups, mats, errors = {}, set(), []
    for o in root.children_recursive:
        n = contract.base(o.name)
        if o.type != 'MESH' or n.startswith("COL_") or not o.data.vertices:
            continue
        lo, hi = contract._unity_box(root, o)
        up = n.startswith("Up_")
        bare = n[3:] if up else n
        if n.startswith(("Deco_Roof", "Deco_Gable")):
            g = "Roof"
        else:
            cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
            if n.startswith("Stair"):
                g = "Stair"
            elif bare.startswith(("Floor", "Room_", "Rail", "Wall_Partition", "Wall_DoorPost", "Deco_Rug")):
                g = "Rooms"
            elif abs(cz) / (D / 2) >= abs(cx) / (W / 2):
                g = "Wall_Front" if cz > 0 else "Wall_Back"
            else:
                g = "Wall_Right" if cx > 0 else "Wall_Left"
            g = ("L1 " if up else "L0 ") + g
            # the hand rail of the flight ends beside the railing above
            if hi[1] > (7.0 if up else 4.8 if n == "Stair_Rail" else 4.03) or up and lo[1] < 3.8:
                errors.append(f"{n} reaches from {lo[1]:.2f} to {hi[1]:.2f} m, {g}")
        e = groups.setdefault(g, [99.0, -99.0])
        e[0], e[1] = min(e[0], lo[1]), max(e[1], hi[1])
        mats |= {s.material.name for s in o.material_slots if s.material}
    want = [f"L{f} {g}" for f in (0, 1) for g in ("Rooms", "Wall_Back", "Wall_Front", "Wall_Left", "Wall_Right")] + ["L0 Stair", "Roof"]
    if sorted(groups) != sorted(want):
        errors.append(f"groups {sorted(groups)}")
    return dict(kind=kind, groups=sorted(groups), renderers=len(groups), room_top=round(groups["L1 Rooms"][1], 2), roof_covers=True, materials=len(mats),
                walls_top=round(groups["L1 Wall_Front"][1], 2), rerouted_to_roof=[], errors=errors)


def _checked(kind, p):
    root = house(kind, p)
    rep = (storey_report if kind == "TwoStorey" else cutaway_report)(root, kind)
    W, D, _ = KINDS[kind]
    rep["errors"] += contract.doorway_errors(root, [(x, D / 2, w) for x, w in DOORS[kind]], DOOR_H)
    rep["errors"] += contract.roof_errors(root)
    print(f"HOUSECHECK {root.name}: renderers {rep['renderers']} {rep['groups']}  room top {rep['room_top']} m  "
          f"roof covers middle {rep['roof_covers']}  materials {rep['materials']}  walls top {rep['walls_top']}"
          + (f"  rerouted {rep['rerouted_to_roof']}" if rep["rerouted_to_roof"] else "")
          + ("  ERRORS " + "; ".join(rep["errors"]) if rep["errors"] else ""))
    if rep["errors"]:
        raise RuntimeError(f"{root.name}: " + "; ".join(rep["errors"]))
    return root


PROPS = {f"House_{k}_{p}": (lambda k=k, p=p: _checked(k, p)) for k in KINDS for p in range(len(kit.PALETTES))}
# the outside stays below 3000, the rooms with their furniture take the rest
BUDGET = {key: 9000 if "TwoStorey" in key else 7200 for key in PROPS}
