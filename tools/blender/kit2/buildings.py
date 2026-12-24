"""kit2 family "buildings": the landmark buildings of make_suburbs_kit.py in the sample style (muster_props.build_house).

GasStation, BusShelter, Barn, Church, Pub, Bakery, Pavilion, Supermarket, School, Gym, Villa/VillaLarge, WaterTower.
Valeria places Barn, Church (chapel), Bakery (store), BusShelter (guard booth) and WaterTower (silo) from this kit.

Same root names, footprints, door openings, COL_* boxes, Door/Chimney empties and furniture as the old builders.
Cutaway (SuburbsMeshMerge.BuildingGroups) groups by position: Deco_Roof*/Deco_Gable* -> roof, everything standing in the
room above CutawayMath.RoomMaxHeight (2.5 m, e.g. the church tower) -> roof, the rest of the room -> Inside, all
else -> the wall side it hangs on. So: walls stay Wall_Front/Back/Left/Right, everything on or above the roof is named
Deco_Roof*/Deco_Gable*, window panes stay Deco_Window (night glow), boarded panes are Deco_Pane (no glow).
Coordinates are Unity (x right, y up, z front = door side), see kit2/bev.py.
"""
import math
import os
import random
import sys
import types

import lp
import make_suburbs_kit as kit
from make_suburbs_kit import U, col, DOOR_H, T
from kit2 import interior
from kit2.bev import mat, box, cyl, prism, blob, patch, seg


# ---------------------------------------------------------------- old builders for the check (run.py)
# make_suburbs_kit.py is not one of run.SCRIPTS (it ends in "if ...: build_all()"), so register it here when the
# family is loaded by kit2/run.py; then every landmark is checked against its old builder (villa per build_all call).
def _register_old():
    run = sys.modules.get("kit2.run")
    if run is None or "make_suburbs_kit.py" in getattr(run, "SCRIPTS", ()):
        return
    path = os.path.join(run.TOOLS, "make_suburbs_kit.py")
    ns = {"__file__": path, "__name__": "kit2_old_make_suburbs_kit", "RUN_ALL": False}
    exec(compile(open(path).read(), path, "exec"), ns)
    old_lp = ns["lp"]
    proxy = types.SimpleNamespace(**{k: getattr(old_lp, k) for k in dir(old_lp) if not k.startswith("__")})
    proxy.reset = lambda: None
    proxy.export_fbx = lambda *a, **k: None
    ns["lp"] = proxy
    ns["export"] = lambda root: None
    run._cache["make_suburbs_kit.py"] = ns
    run.SCRIPTS = tuple(run.SCRIPTS) + ("make_suburbs_kit.py",)


_register_old()


SILL = 0.05     # flagstone at a door


def C(key, hex_value):
    return mat("bd_" + key, hex_value)


def under_dark(f):
    return 1 if f.normal.y < -0.3 else 0


def side_dark(f):
    return 1 if abs(f.normal.y) < 0.5 else 0


# ---------------------------------------------------------------- shared colours
def P():
    return dict(
        frame=C("frame", "#E6DED0"), glass=C("Glass_dark", "#2E3A44"), glass_b=C("Glass_blue", "#3B4E6B"),
        glass_l=C("Glass_light", "#8FA9B3"), concrete=C("concrete", "#9C978C"), concrete_d=C("concrete_d", "#7E796F"),
        stone=C("stone", "#77706A"), stone_d=C("stone_d", "#5E5852"), stone_l=C("stone_l", "#8E877E"),
        wood=C("wood", "#8A6440"), wood_d=C("wood_d", "#4A3424"), wood_m=C("wood_m", "#6E5038"),
        iron=C("iron", "#3A3A3C"), steel=C("steel", "#8A8F96"), steel_d=C("steel_d", "#5A6068"),
        rust=C("rust", "#7A4A32"), rust_d=C("rust_d", "#5A3424"), moss=C("moss", "#5D6B35"), moss_d=C("moss_d", "#4A5A2A"),
        brick=C("brick", "#8A4F3B"), brick_d=C("brick_d", "#683A2D"), board=C("board", "#8C7A5E"),
        board_d=C("board_d", "#6E5E46"), crack=C("crack", "#3E3934"), white=C("trim_white", "#DDD6C6"),
        g1=C("graf_pink", "#B0507A"), g2=C("graf_blue", "#4F7FA8"), g3=C("graf_yellow", "#D2B048"),
        leaf=[C("leaf_d", "#344F24"), C("leaf", "#4F7A30"), C("leaf_l", "#7A9E40")], soil=C("soil", "#4A3A2A"),
        oil=C("oil", "#2E2B28"), puddle=C("Glass_puddle", "#4A5660"),
    )


# ---------------------------------------------------------------- one outside wall
class Face:
    """An outside wall. a = along the wall (front/back: x, left/right: z), y = height, o = distance out of the wall."""

    def __init__(self, r, side, W, D, cx=0.0, cz=0.0):
        self.r, self.side, self.cx, self.cz = r, side, cx, cz
        self.ns = side in ("front", "back")
        self.s = 1 if side in ("front", "right") else -1
        self.half = D / 2 if self.ns else W / 2
        self.length = W if self.ns else D

    def p(self, a, y, o):
        if self.ns:
            return (self.cx + a, y, self.cz + self.s * (self.half + o))
        return (self.cx + self.s * (self.half + o), y, self.cz + a)

    def sz(self, sa, sy, so):
        return (sa, sy, so) if self.ns else (so, sy, sa)

    def box(self, name, size, at, m, bevel=0.0, roll=0.0, taper=1.0, tone=None):
        rot = None
        if roll:
            rot = (0, 0, roll) if self.ns else (roll, 0, 0)
        return box(name, self.sz(*size), self.p(*at), m, self.r, bevel=bevel, rot=rot, taper=taper, tone=tone)


def window(f, a, y, w, h, c, shut=None, sill=True, cross=True, boarded=False, askew=False, pane=None, frame=None):
    frame = frame or c["frame"]
    f.box("Deco_WindowFrame", (w + 0.16, h + 0.16, 0.06), (a, y, 0.03), frame)
    f.box("Deco_Pane" if boarded else "Deco_Window", (w, h, 0.08), (a, y, 0.035), pane or c["glass"])
    if cross and not boarded:
        f.box("Deco_WindowFrame_Bar", (0.05, h, 0.1), (a, y, 0.045), frame)
        f.box("Deco_WindowFrame_Bar", (w, 0.05, 0.1), (a, y + h * 0.12, 0.045), frame)
    if sill:
        f.box("Deco_Sill", (w + 0.3, 0.07, 0.2), (a, y - h / 2 - 0.1, 0.09), c["concrete"])
    if shut is not None:
        for k in (-1, 1):
            if askew and k > 0:
                f.box("Deco_Shutter", (w * 0.5, h + 0.08, 0.06), (a + w * 0.75 + 0.2, y - 0.25, 0.06), shut, roll=-14)
            else:
                f.box("Deco_Shutter", (w * 0.5, h + 0.08, 0.06), (a + k * (w * 0.75 + 0.1), y, 0.04), shut)
    if boarded:
        for dy, roll in ((h * 0.28, 7), (-h * 0.05, -5), (-h * 0.34, 4)):
            f.box("Deco_Board", (w + 0.32, 0.17, 0.04), (a, y + dy, 0.1), c["board"], roll=roll)


def crack(f, a, y, ln, c, seed=0):
    rng = random.Random(seed)
    for k in range(3):
        f.box("Deco_Crack", (0.035, ln / 3 + 0.05, 0.02), (a + rng.uniform(-0.08, 0.08) + (k % 2) * 0.06, y - k * ln / 3, 0.012),
              c["crack"], roll=rng.choice((-28, 22, -15, 30)))


def graffiti(f, a, y, w, h, c, seed=0):
    rng = random.Random(seed)
    cols = [c["g1"], c["g2"], c["g3"]]
    rng.shuffle(cols)
    f.box("Deco_Graffiti", (w, h * 0.55, 0.02), (a, y, 0.012), cols[0], roll=rng.uniform(-6, 6))
    f.box("Deco_Graffiti", (w * 0.45, h * 0.7, 0.02), (a - w * 0.3, y + h * 0.1, 0.016), cols[1], roll=rng.uniform(-14, 14))
    f.box("Deco_Graffiti", (w * 0.5, h * 0.25, 0.02), (a + w * 0.25, y - h * 0.15, 0.02), cols[2], roll=rng.uniform(-10, 10))
    f.box("Deco_Graffiti", (w * 0.9, 0.05, 0.02), (a, y - h * 0.35, 0.02), c["crack"], roll=rng.uniform(-4, 4))


def streak(f, a, ytop, ln, m, w=0.22):
    f.box("Deco_Rust", (w, ln, 0.02), (a, ytop - ln / 2, 0.012), m, roll=180, taper=0.3)


def moss(f, a, w, c, y=0.0):
    f.box("Deco_Moss", (w, 0.14, 0.12), (a, y + 0.07, 0.04), c["moss"])


def peel(f, a, y, w, h, c):
    f.box("Deco_Peel", (w, h, 0.03), (a, y, 0.01), c["brick"], roll=6)
    f.box("Deco_Peel", (w * 0.6, h * 0.35, 0.04), (a - w * 0.15, y - h * 0.1, 0.012), c["brick_d"], roll=6)


def downpipe(f, a, H, c, m=None):
    m = m or c["steel_d"]
    f.box("Deco_Downpipe", (0.1, H, 0.1), (a, H / 2, 0.08), m)
    f.box("Deco_Downpipe", (0.12, 0.08, 0.32), (a, 0.04, 0.2), m)


# ---------------------------------------------------------------- shell: floor, walls with door, plinth, COL_* as old
def shell(r, W, D, H, wall, door_w, c, cx=0.0, cz=0.0, plinth=None, ph=0.4, door=True, frame=None, step=True):
    """Like make_suburbs_kit.shell (same Floor, Wall_*, COL_*, Door), plus a plinth and a deeper door frame."""
    box("Floor", (W - 0.1, 0.1, D - 0.1), (cx, 0.05, cz), C("floor", "#8D857A"), r, bevel=0)
    wl = wall if isinstance(wall, list) else [wall]
    tone = (lambda f: 1 if f.normal.y > 0.5 else 0) if len(wl) > 1 else None
    box("Wall_Back", (W, H, T), (cx, H / 2, cz - D / 2 + T / 2), wl, r, bevel=0.03, tone=tone)
    box("Wall_Left", (T, H, D), (cx - W / 2 + T / 2, H / 2, cz), wl, r, bevel=0.03, tone=tone)
    box("Wall_Right", (T, H, D), (cx + W / 2 - T / 2, H / 2, cz), wl, r, bevel=0.03, tone=tone)
    col("Back", (W, H, T), (cx, H / 2, cz - D / 2 + T / 2), r)
    col("Left", (T, H, D), (cx - W / 2 + T / 2, H / 2, cz), r)
    col("Right", (T, H, D), (cx + W / 2 - T / 2, H / 2, cz), r)
    zf = cz + D / 2 - T / 2
    pm = plinth or [c["stone"], c["stone_d"]]
    pt = lambda f: 1 if f.normal.y < 0.5 else 0  # noqa: E731
    if plinth is not False:
        box("Deco_Plinth", (W + 0.1, ph, 0.12), (cx, ph / 2, cz - D / 2 - 0.04), pm, r, bevel=0.02, tone=pt)
        for s in (-1, 1):
            box("Deco_Plinth", (0.12, ph, D + 0.1), (cx + s * (W / 2 + 0.04), ph / 2, cz), pm, r, bevel=0.02, tone=pt)
    if not door:
        box("Wall_Front", (W, H, T), (cx, H / 2, zf), wl, r, bevel=0.03, tone=tone)
        col("Front", (W, H, T), (cx, H / 2, zf), r)
        if plinth is not False:
            box("Deco_Plinth", (W + 0.1, ph, 0.12), (cx, ph / 2, cz + D / 2 + 0.04), pm, r, bevel=0.02, tone=pt)
        return
    piece = (W - door_w) / 2
    for s in (-1, 1):
        x = cx + s * (door_w / 2 + piece / 2)
        box("Wall_Front", (piece, H, T), (x, H / 2, zf), wl, r, bevel=0.03, tone=tone)
        col("Front", (piece, H, T), (x, H / 2, zf), r)
        if plinth is not False:
            box("Deco_Plinth", (piece + 0.05, ph, 0.12), (x - s * 0.025, ph / 2, cz + D / 2 + 0.04), pm, r, bevel=0.02, tone=pt)
    box("Wall_Front", (door_w, H - DOOR_H, T), (cx, DOOR_H + (H - DOOR_H) / 2, zf), wl, r, bevel=0.03, tone=tone)
    fm = frame or c["wood_d"]
    for s in (-1, 1):
        box("Deco_DoorFrame", (0.14, DOOR_H, T + 0.1), (cx + s * (door_w / 2 + 0.07), DOOR_H / 2, zf), fm, r, bevel=0.01)
    box("Deco_DoorFrame", (door_w + 0.42, 0.16, T + 0.1), (cx, DOOR_H + 0.08, zf), fm, r, bevel=0.01)
    if step:
        # a flagstone, not a step: the floor inside lies 2 cm above the ground (MapFloor), one would wade through a step
        box("Deco_Step", (door_w + 0.5, SILL, 0.8), (cx, SILL / 2, cz + D / 2 + 0.4), [c["concrete"], c["concrete_d"]], r,
            bevel=0, tone=pt)
    lp.empty("Door", U(cx, 0, cz + D / 2), parent=r)


# ---------------------------------------------------------------- roofs
def gable_roof(r, W, D, H, rh, roof, c, gable, over=0.45, over_end=None, cx=0.0, cz=0.0, t=0.16, rows=4,
               ridge=None, rib=None, nrib=0, gutter=True, barge=None):
    """Gable roof, ridge along x: two slabs (Deco_Roof front, Deco_Roof_Back), gable fill (Deco_Gable), tile rows or
    ribs, ridge cap, gutters and barge boards (all Deco_Roof*). Eaves at height H, ridge H + rh like the old wedge."""
    oe = over if over_end is None else over_end
    Z = D / 2 + over
    k = rh / Z
    L = W + 2 * oe
    rl = roof if isinstance(roof, list) else [roof, roof]
    dark = rl[1]

    def yt(z):
        return H + rh + t - k * abs(z)
    for s in (1, -1):
        prism("Deco_Roof" if s == 1 else "Deco_Roof_Back", [(0, H + rh), (s * Z, H), (s * Z, H + t), (0, H + rh + t)], L / 2,
              (cx, 0, cz), rl, r, bevel=0.02, tone=under_dark)
        if rib is None:
            for i in range(rows):
                f0 = (i + 0.55) / (rows + 0.3)
                z0, z1 = s * Z * f0, s * (Z * f0 + 0.14)
                prism("Deco_Roof_Tiles", [(z0, yt(z0) - 0.01), (z1, yt(z1) - 0.01), (z1, yt(z1) + 0.04), (z0, yt(z0) + 0.04)],
                      L / 2 - 0.02, (cx, 0, cz), dark if i % 2 == 0 else rl[2 % len(rl)], r)
        else:
            for i in range(nrib):
                x = cx - L / 2 + (i + 0.5) * L / nrib
                seg("Deco_Roof_Rib", (x, yt(s * Z) + 0.02, cz + s * Z), (x, yt(0) + 0.01, cz), 0.07, 0.06, rib, r)
        if gutter:
            box("Deco_Roof_Gutter", (L + 0.04, 0.12, 0.14), (cx, H - 0.03, cz + s * (Z + 0.05)), c["steel_d"], r, bevel=0)
    gm = gable if isinstance(gable, list) else [gable]
    prism("Deco_Gable", [(-D / 2, H), (D / 2, H), (D / 2, H + k * over), (0, H + rh), (-D / 2, H + k * over)], W / 2,
          (cx, 0, cz), gm, r)
    box("Deco_Roof_Ridge", (L + 0.06, 0.24, 0.24), (cx, H + rh + t - 0.06, cz), ridge or dark, r, bevel=0.02, rot=(45, 0, 0))
    if barge is not None:
        for sx in (-1, 1):
            for s in (-1, 1):
                seg("Deco_Roof_Barge", (cx + sx * (L / 2 + 0.03), H - 0.02, cz + s * Z), (cx + sx * (L / 2 + 0.03), H + rh + t, cz),
                    0.08, 0.24, barge, r)
    return yt


def roof_patch(r, yt, s, x, z0, z1, w, m, cz=0.0, name="Deco_Roof_Moss", h=0.03):
    """Flat patch lying on a gable slab (s = 1 front, -1 back) between z0 and z1 (distance from the ridge)."""
    a, b = s * z0, s * z1
    prism(name, [(a, yt(a) - 0.01), (b, yt(b) - 0.01), (b, yt(b) + h), (a, yt(a) + h)], w / 2, (x, 0, cz), m, r)


def flat_roof(r, W, D, H, roof, c, parapet=0.4, cx=0.0, cz=0.0, coping=None, parapet_m=None):
    rl = roof if isinstance(roof, list) else [roof]
    box("Deco_Roof", (W + 0.2, 0.25, D + 0.2), (cx, H + 0.125, cz), rl, r, bevel=0.01,
        tone=(lambda f: 1 if f.normal.y < 0.5 else 0) if len(rl) > 1 else None)
    pm = parapet_m or rl[-1]
    cp = coping or c["concrete"]
    if parapet > 0:
        y = H + 0.25 + parapet / 2
        for s in (-1, 1):
            box("Deco_Roof_Parapet", (W + 0.2, parapet, 0.22), (cx, y, cz + s * (D / 2)), pm, r, bevel=0.02)
            box("Deco_Roof_Parapet", (0.22, parapet, D - 0.2), (cx + s * (W / 2), y, cz), pm, r, bevel=0.02)
            box("Deco_Roof_Coping", (W + 0.32, 0.07, 0.32), (cx, H + 0.25 + parapet + 0.03, cz + s * (D / 2)), cp, r, bevel=0)
            box("Deco_Roof_Coping", (0.32, 0.07, D - 0.1), (cx + s * (W / 2), H + 0.25 + parapet + 0.03, cz), cp, r, bevel=0)
    return H + 0.25


def roof_unit(r, x, z, y0, c, w=1.4, d=1.0, h=0.8):
    """Air-conditioning unit with fan and duct on a flat roof."""
    box("Deco_Roof_Unit", (w, h, d), (x, y0 + h / 2, z), [c["steel"], c["steel_d"]], r, bevel=0.03, tone=side_dark)
    cyl("Deco_Roof_UnitFan", min(w, d) * 0.32, 0.06, (x + w * 0.18, y0 + h + 0.03, z), c["iron"], r, verts=8)
    box("Deco_Roof_UnitDuct", (0.3, 0.3, 1.0), (x - w * 0.3, y0 + 0.15, z + d / 2 + 0.5), c["steel_d"], r, bevel=0)


def roof_vent(r, x, z, y0, c, h=0.6):
    cyl("Deco_Roof_Vent", 0.14, h, (x, y0 + h / 2, z), c["steel_d"], r, verts=6)
    cyl("Deco_Roof_VentCap", 0.26, 0.12, (x, y0 + h + 0.06, z), c["steel"], r, verts=6, r2=0.08)


def chimney(r, x, y, z, c, brick=None):
    bl = brick or [c["brick"], c["brick_d"]]
    box("Deco_Roof_Chimney", (0.66, 1.7, 0.66), (x, y, z), bl, r, bevel=0.02,
        tone=lambda f: 1 if f.normal.x > 0.5 or f.normal.z < -0.5 else 0)
    box("Deco_Roof_ChimneyCap", (0.82, 0.12, 0.82), (x, y + 0.9, z), c["concrete"], r, bevel=0.02)
    box("Deco_Roof_ChimneySoot", (0.38, 0.04, 0.38), (x, y + 0.97, z), c["iron"], r, bevel=0)
    lp.empty("Chimney", U(x, y + 0.9, z), parent=r)


def barrel(r, x, z, c, m=None, lying=False, y=0.0, name="Deco_Barrel", hoops=True):
    m = m or [c["wood"], c["wood_d"]]
    if lying:
        cyl(name, 0.33, 0.85, (x, y + 0.33, z), m, r, verts=8, rot=(0, 0, 90), tone=lambda f: 1 if abs(f.normal.x) > 0.5 else 0)
    else:
        cyl(name, 0.33, 0.85, (x, y + 0.425, z), m, r, verts=8, tone=lambda f: 1 if f.normal.y > 0.5 else 0)
        for yy in ((0.18, 0.67) if hoops else ()):
            cyl(name + "Hoop", 0.345, 0.05, (x, y + yy, z), c["iron"], r, verts=8, caps=False)


def plant_pot(r, x, z, c, s=1.0, seed=0, name="Deco_Planter"):
    cyl(name, 0.22 * s, 0.34 * s, (x, 0.17 * s, z), c["brick"], r, verts=7, r2=0.17 * s)
    blob(name + "Plant", (0.3 * s, 0.28 * s, 0.3 * s), (x, 0.5 * s, z), c["leaf"], r, seed=seed, subdiv=1)


# ================================================================ Gas station

def gas_station():
    c = P()
    r = lp.empty("GasStation")
    red = C("gas_red", "#A2463A")
    red_d = C("gas_red_d", "#7E342B")
    white = [C("gas_wall", "#CFCAC0"), C("gas_wall_d", "#AEA99F")]
    cx, cz, W, D, H = -2.5, -2.0, 7.0, 6.0, 3.4
    shell(r, W, D, H, white, 2.0, c, cx=cx, cz=cz, plinth=[c["concrete_d"], c["stone_d"]], ph=0.3, frame=c["steel_d"])
    top = flat_roof(r, W, D, H, [C("gas_roof", "#6A6A6C"), C("gas_roof_d", "#565658")], c, parapet=0.3, cx=cx, cz=cz,
                    parapet_m=red, coping=c["white"])
    roof_unit(r, cx - 1.6, cz - 1.0, top, c, w=1.3, d=0.9, h=0.7)
    roof_vent(r, cx + 1.8, cz + 0.8, top, c)
    box("Deco_Roof_Patch", (1.6, 0.02, 1.2), (cx + 1.0, top + 0.01, cz - 1.2), C("gas_roof_p", "#4E4E50"), r, bevel=0)
    fr, bk, lf, rt = (Face(r, s, W, D, cx, cz) for s in ("front", "back", "left", "right"))
    # red band under the parapet, white stripe
    for f in (fr, bk, lf, rt):
        f.box("Deco_Band", (f.length + 0.02, 0.45, 0.04), (0, H - 0.35, 0.02), red)
        f.box("Deco_Band", (f.length + 0.02, 0.08, 0.05), (0, H - 0.65, 0.025), c["white"])
    # shop windows (old spots) with steel frames, a glass door leaf, "SHOP" letters over the door
    for x in (-2.5, 2.5):
        a = x
        fr.box("Deco_WindowFrame", (1.8, 1.7, 0.06), (a, 1.6, 0.03), c["steel_d"])
        fr.box("Deco_Window", (1.6, 1.5, 0.08), (a, 1.6, 0.035), c["glass"])
        fr.box("Deco_WindowFrame_Bar", (0.06, 1.5, 0.1), (a, 1.6, 0.045), c["steel_d"])
    fr.box("Deco_Crack", (0.6, 0.03, 0.02), (2.3, 1.9, 0.09), c["frame"], roll=30)
    fr.box("Deco_Crack", (0.5, 0.03, 0.02), (2.5, 1.75, 0.09), c["frame"], roll=-40)
    fr.box("Deco_DoorLeaf", (0.95, 2.15, 0.06), (1.55, 1.1, 0.06), c["glass_l"])
    fr.box("Deco_DoorLeaf_Frame", (1.05, 2.25, 0.04), (1.55, 1.12, 0.04), c["steel_d"])
    for i, (w, h) in enumerate(((0.28, 0.42), (0.28, 0.42), (0.3, 0.42), (0.28, 0.42))):
        fr.box("Deco_Letter", (w, h, 0.04), (-0.55 + i * 0.37, 2.72, 0.05), c["white"])
    # outside: ice chest, gas can rack, newspaper box, trash bin
    box("Deco_IceChest", (1.4, 0.9, 0.7), (cx - 2.4, 0.45, cz + D / 2 + 0.45), [c["white"], C("gas_blue", "#3F5D7A")], r,
        bevel=0.03, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    box("Deco_IceChestLid", (1.42, 0.06, 0.72), (cx - 2.4, 0.93, cz + D / 2 + 0.45), C("gas_blue", "#3F5D7A"), r, bevel=0.01)
    for i in range(3):
        box("Deco_GasCan", (0.3, 0.38, 0.2), (cx + 2.3 + i * 0.36, 0.19, cz + D / 2 + 0.25), red if i != 1 else C("gas_yel", "#C8B03C"), r, bevel=0)
    cyl("Deco_Bin", 0.25, 0.8, (cx - 3.85, 0.4, cz + D / 2 + 0.4), c["steel_d"], r, verts=8)
    # back: gas bottle cage, crates
    box("Deco_Cage", (1.6, 1.3, 0.7), (cx + 1.0, 0.65, cz - D / 2 - 0.4), c["steel"], r, bevel=0.01)
    for i in range(3):
        cyl("Deco_Bottle", 0.15, 0.9, (cx + 0.55 + i * 0.45, 0.45, cz - D / 2 - 0.4), C("gas_btl", "#6E8A6A"), r, verts=6)
    graffiti(lf, -0.5, 1.4, 2.2, 1.1, c, seed=4)
    streak(bk, -2.0, H - 0.1, 1.6, c["rust"])
    crack(rt, -1.0, 2.6, 1.4, c, seed=2)
    downpipe(Face(r, "back", W, D, cx, cz), 3.3, H, c)
    # inside: shop, office, toilet (kit2/rooms.py)
    interior.build(r, "GasStation", "#C9C4B6")

    # ---- canopy on four pillars (old spots), with bollard guards
    steel = [C("gas_pillar", "#D8D4CA"), c["steel_d"]]
    for x in (1.0, 6.0):
        for z in (0.5, 4.2):
            box("Pillar", (0.36, 4.1, 0.36), (x, 2.05, z), steel, r, bevel=0, tone=lambda f: 1 if f.normal.y < -0.5 else 0)
            box("Deco_PillarGuard", (0.5, 0.9, 0.5), (x, 0.45, z), C("gas_yel", "#C8B03C"), r, bevel=0)
            box("Deco_PillarStripe", (0.52, 0.14, 0.52), (x, 0.6, z), c["iron"], r, bevel=0)
            col("Pillar", (0.35, 4.2, 0.35), (x, 2.1, z), r)
    box("Deco_Roof_Canopy", (7.5, 0.45, 5.2), (3.5, 4.33, 2.35), [red, red_d], r, bevel=0.03, tone=under_dark)
    for s in (-1, 1):
        box("Deco_Roof_CanopyStripe", (7.54, 0.1, 0.04), (3.5, 4.3, 2.35 + s * 2.61), c["white"], r, bevel=0)
        box("Deco_Roof_CanopyStripe", (0.04, 0.1, 5.24), (3.5 + s * 3.76, 4.3, 2.35), c["white"], r, bevel=0)
    box("Deco_Roof_CanopyRust", (1.6, 0.03, 1.1), (5.6, 4.6, 0.9), c["rust"], r, bevel=0, rot_y=12)
    box("Deco_Roof_CanopyLight", (7.0, 0.05, 4.7), (3.5, 4.08, 2.35), C("Glow_white", "#F1EEDF"), r, bevel=0)
    for x in (2.0, 5.0):
        box("Deco_Roof_CanopyLamp", (1.2, 0.06, 0.4), (x, 4.04, 2.35), c["white"], r, bevel=0)
    # pump island with yellow kerb, two pumps (old spots)
    box("Deco_Island", (3.4, 0.16, 1.1), (3.5, 0.08, 2.35), [c["concrete"], c["concrete_d"]], r, bevel=0.03,
        tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    for s in (-1, 1):
        box("Deco_IslandEdge", (0.12, 0.18, 1.14), (3.5 + s * 1.7, 0.09, 2.35), C("gas_yel", "#C8B03C"), r, bevel=0)
    for x in (2.6, 4.4):
        box("Pump", (0.7, 1.3, 0.5), (x, 0.8, 2.35), [C("gas_pump", "#D8D4CA"), C("gas_pump_d", "#AEA99F")], r, bevel=0.03,
            tone=side_dark)
        box("Deco_PumpTop", (0.74, 0.32, 0.54), (x, 1.6, 2.35), red, r, bevel=0.02)
        box("Deco_PumpScreen", (0.44, 0.26, 0.56), (x, 1.22, 2.35), c["glass"], r, bevel=0)
        for s in (-1, 1):
            box("Deco_PumpNozzle", (0.12, 0.22, 0.1), (x + s * 0.4, 0.95, 2.35 + s * 0.1), c["iron"], r, bevel=0)
            seg("Deco_PumpHose", (x + s * 0.4, 0.85, 2.35 + s * 0.1), (x + s * 0.45, 0.2, 2.35 + s * 0.45), 0.05, 0.05, c["iron"], r)
        col("Pump", (0.7, 1.6, 0.5), (x, 0.8, 2.35), r)
    for x, z, rr, sd in ((3.0, 1.2, 0.6, 1), (4.8, 3.4, 0.5, 2), (1.8, 3.6, 0.4, 3), (-3.0, 2.8, 0.55, 4)):
        patch("Deco_Oil", rr, (x, 0.0, z), c["oil"], r, seed=sd, h=0.012)
    # tyre stack at the corner
    for i in range(3):
        cyl("Deco_Tyre", 0.34, 0.22, (6.6, 0.11 + i * 0.22, -1.2), c["iron"], r, verts=8)
    # price sign: pole, red board, white panel, three price rows with digit blocks, logo disc (old spot)
    box("Sign_Post", (0.25, 4.5, 0.25), (-6.4, 2.25, 4.4), c["steel_d"], r, bevel=0.02)
    box("Deco_Sign", (1.6, 1.8, 0.2), (-6.4, 4.4, 4.4), [red, red_d], r, bevel=0.03, tone=lambda f: 1 if abs(f.normal.z) < 0.5 else 0)
    box("Deco_SignPanel", (1.36, 1.05, 0.22), (-6.4, 4.12, 4.4), c["white"], r, bevel=0)
    cyl("Deco_SignLogo", 0.3, 0.24, (-6.4, 4.98, 4.4), C("gas_yel", "#C8B03C"), r, verts=10, rot=(90, 0, 0))
    for i in range(3):
        y = 4.47 - i * 0.33
        box("Deco_SignRow", (1.2, 0.24, 0.24), (-6.4, y, 4.4), c["iron"], r, bevel=0)
        for k in range(3):
            box("Deco_SignDigit", (0.16, 0.17, 0.25), (-6.2 + k * 0.2, y, 4.4), C("Glow_amber", "#E0B040"), r, bevel=0)
    col("SignPost", (0.3, 4.5, 0.3), (-6.4, 2.25, 4.4), r)
    return r


# ================================================================ Bus shelter

def bus_shelter():
    c = P()
    r = lp.empty("BusShelter")
    green = [C("bus_green", "#4F6A55"), C("bus_green_d", "#3B5141")]
    glass = c["glass_l"]
    box("Deco_Pad", (6.2, 0.08, 2.9), (0, 0.04, -0.1), [c["concrete"], c["concrete_d"]], r, bevel=0.02,
        tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    for x in (-2.8, 2.8):
        for z in (-1.3, 1.1):
            box("Post", (0.12, 2.4, 0.12), (x, 1.2, z), green, r, bevel=0.015, tone=lambda f: 1 if f.normal.x > 0.5 else 0)
    box("Post", (0.1, 2.3, 0.1), (0, 1.2, -1.3), green, r, bevel=0.01)
    # back glass: left pane whole with graffiti, right pane smashed (shards in the frame and on the ground)
    box("Deco_Glass", (2.7, 1.9, 0.05), (-1.4, 1.25, -1.3), glass, r, bevel=0)
    box("Deco_Graffiti", (1.4, 0.5, 0.02), (-1.6, 1.1, -1.26), c["g1"], r, bevel=0, rot=(0, 0, 6))
    box("Deco_Graffiti", (0.7, 0.6, 0.02), (-2.0, 1.25, -1.25), c["g2"], r, bevel=0, rot=(0, 0, -12))
    box("Deco_Graffiti", (1.2, 0.05, 0.02), (-1.5, 0.85, -1.24), c["crack"], r, bevel=0, rot=(0, 0, 3))
    prism("Deco_GlassShard", [(1.25, 0), (-0.05, 0), (0.6, 0.9)], 0.025, (1.4, 0.35, -1.3), glass, r, rot=(0, 90, 0))
    prism("Deco_GlassShard", [(1.25, 0), (0.2, 0), (1.25, 0.7)], 0.025, (1.4, 2.2, -1.3), glass, r, rot=(0, 90, 180))
    for x, z, sd in ((1.1, -0.9, 1), (1.9, -0.4, 2)):
        patch("Deco_Shards", 0.3, (x, 0.08, z), C("Glass_shard", "#A9C0C8"), r, seed=sd, h=0.01)
    for x in (-2.8, 2.8):
        box("Deco_GlassRail", (0.06, 0.06, 2.4), (x, 0.3, -0.1), green[1], r, bevel=0)
    box("Deco_GlassRail", (5.6, 0.07, 0.07), (0, 2.22, -1.3), green[1], r, bevel=0)
    box("Deco_GlassRail", (5.6, 0.07, 0.07), (0, 0.3, -1.3), green[1], r, bevel=0)
    # left side glass, right side an advertising light box
    box("Deco_Glass", (0.05, 1.9, 2.3), (-2.8, 1.25, -0.1), glass, r, bevel=0)
    box("Deco_AdBox", (0.18, 1.9, 1.5), (2.8, 1.25, -0.5), c["steel_d"], r, bevel=0.02)
    box("Deco_AdPoster", (0.2, 1.6, 1.25), (2.8, 1.3, -0.5), C("bus_poster", "#C9A87A"), r, bevel=0)
    box("Deco_AdPoster", (0.21, 0.5, 1.0), (2.8, 1.65, -0.5), C("bus_poster_r", "#A8453A"), r, bevel=0)
    box("Deco_AdTorn", (0.22, 0.5, 0.4), (2.8, 0.8, -0.2), C("bus_poster_w", "#E6DED0"), r, bevel=0, rot=(20, 0, 0))
    # sloped roof with fascia and a rust patch
    box("Deco_Roof", (6.0, 0.15, 3.0), (0, 2.45, -0.1), [C("bus_roof", "#5A6068"), C("bus_roof_d", "#454A50")], r,
        bevel=0.02, rot=(-4, 0, 0), tone=under_dark)
    box("Deco_Roof_Fascia", (6.04, 0.22, 0.06), (0, 2.45, 1.4), green, r, bevel=0)
    box("Deco_Roof_Rust", (1.4, 0.03, 0.9), (1.6, 2.55, 0.4), c["rust"], r, bevel=0, rot=(-4, 8, 0))
    box("Deco_Roof_Moss", (1.0, 0.03, 0.6), (-2.1, 2.47, -1.1), c["moss"], r, bevel=0, rot=(-4, -6, 0))
    # bench with slats on two brackets, timetable
    for x in (-1.6, 1.6):
        box("Deco_BenchLeg", (0.08, 0.46, 0.45), (x, 0.23, -0.95), c["iron"], r, bevel=0)
    for k in range(3):
        box("Bench", (4.0, 0.05, 0.13), (0, 0.48, -1.1 + k * 0.15), [c["wood"], c["wood_d"]], r, bevel=0.01,
            tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    box("Deco_Timetable", (0.7, 0.9, 0.04), (-2.3, 1.5, -1.25), c["white"], r, bevel=0)
    for k in range(4):
        box("Deco_TimetableLine", (0.55, 0.05, 0.05), (-2.3, 1.75 - k * 0.15, -1.24), c["iron"], r, bevel=0)
    # bus stop sign on its own pole (old spot), yellow disc with green H, bin
    box("Deco_SignPole", (0.08, 2.3, 0.08), (2.9, 1.15, 1.2), c["steel"], r, bevel=0)
    cyl("Deco_Sign", 0.4, 0.06, (2.9, 2.0, 1.2), C("sign_yellow", "#D9B23A"), r, verts=12, rot=(90, 0, 0))
    for x in (-0.12, 0.12):
        box("Deco_SignH", (0.07, 0.38, 0.08), (2.9 + x, 2.0, 1.2), C("bus_sign_g", "#3E6A3E"), r, bevel=0)
    box("Deco_SignH", (0.24, 0.07, 0.08), (2.9, 2.0, 1.2), C("bus_sign_g", "#3E6A3E"), r, bevel=0)
    cyl("Deco_Bin", 0.22, 0.7, (-2.5, 0.43, 1.0), c["steel_d"], r, verts=8)
    cyl("Deco_BinTop", 0.24, 0.06, (-2.5, 0.8, 1.0), c["iron"], r, verts=8)
    patch("Deco_Litter", 0.25, (-1.8, 0.08, 0.6), c["white"], r, seed=5, h=0.01)
    patch("Deco_Litter", 0.2, (0.6, 0.08, 0.2), C("bus_poster", "#C9A87A"), r, seed=6, h=0.01)
    col("Shelter", (6.0, 2.5, 3.0), (0, 1.25, 0), r)
    return r


# ================================================================ Barn

def barn():
    c = P()
    W, D, H, RH = 12.0, 8.0, 4.0, 3.2
    r = lp.empty("Barn")
    red = [C("barn_red", "#8E3B2E"), C("barn_red_d", "#70302A")]
    white = c["white"]
    shell(r, W, D, H, red, 3.5, c, plinth=[c["stone"], c["stone_d"]], ph=0.5, frame=white, step=False)
    box("Deco_Ramp", (4.2, 0.12, 0.5), (0, 0.06, D / 2 + 0.25), [c["concrete"], c["concrete_d"]], r, bevel=0.02,
        tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # vertical battens (board-and-batten siding), white corner boards
    for f in (fr, bk, lf, rt):
        n = int(f.length / 1.0)
        for i in range(n):
            a = -f.length / 2 + (i + 0.5) * f.length / n
            if f is fr and abs(a) < 2.0:
                continue
            f.box("Deco_Batten", (0.08, H - 0.55, 0.04), (a, 0.5 + (H - 0.5) / 2, 0.02), red[1])
        for s in (-1, 1):
            f.box("Deco_Corner", (0.2, H, 0.08), (s * (f.length / 2 - 0.06), H / 2, 0.04), white)
    # door opening framed white (old Deco_Board), open sliding leaf with white X parked to the left, track above
    for s in (-1, 1):
        fr.box("Deco_Board", (0.15, H - 0.5, 0.06), (s * 1.9, 0.5 + (H - 0.5) / 2, 0.05), white)
    fr.box("Deco_Board", (4.0, 0.15, 0.06), (0, DOOR_H + 0.1, 0.05), white)
    fr.box("Deco_DoorTrack", (7.6, 0.1, 0.1), (-1.9, DOOR_H + 0.3, 0.1), c["iron"])
    lx = -3.65
    fr.box("Deco_BarnDoor", (1.8, DOOR_H + 0.05, 0.08), (lx, 1.2, 0.14), red)
    for s in (-1, 1):
        fr.box("Deco_BarnDoorTrim", (0.12, DOOR_H + 0.05, 0.1), (lx + s * 0.85, 1.2, 0.16), white)
        fr.box("Deco_BarnDoorTrim", (1.8, 0.12, 0.1), (lx, 1.2 + s * 1.12, 0.16), white)
        fr.box("Deco_BarnDoorTrim", (0.12, 2.6, 0.09), (lx, 1.2, 0.17), white, roll=s * 38)
    fr.box("Deco_BarnDoor", (1.8, DOOR_H + 0.05, 0.08), (lx - 1.8, 1.2, 0.14), red)
    for s in (-1, 1):
        fr.box("Deco_BarnDoorTrim", (0.12, DOOR_H + 0.05, 0.1), (lx - 1.8 + s * 0.85, 1.2, 0.16), white)
        fr.box("Deco_BarnDoorTrim", (1.8, 0.12, 0.1), (lx - 1.8, 1.2 + s * 1.12, 0.16), white)
    fr.box("Deco_BarnDoorTrim", (0.12, 2.6, 0.09), (lx - 1.8, 1.2, 0.17), white, roll=-38)
    window(fr, 4.2, 2.6, 0.8, 0.8, c, frame=white, sill=False)
    window(bk, -3.0, 2.6, 0.8, 0.8, c, frame=white, sill=False, boarded=True)
    window(bk, 3.5, 2.6, 0.8, 0.8, c, frame=white, sill=False)
    # missing boards and wear
    fr.box("Deco_Gap", (0.18, 1.2, 0.03), (5.3, 1.3, 0.025), c["crack"])
    rt.box("Deco_Gap", (0.18, 0.9, 0.03), (1.6, 1.6, 0.025), c["crack"])
    rt.box("Deco_Patch", (1.0, 0.8, 0.04), (-1.8, 2.2, 0.03), [c["board"]], roll=4)
    moss(fr, 4.6, 1.8, c, y=0.0)
    moss(lf, -1.0, 2.4, c)
    # gable ends: hay loft door with hoist beam (right), round vent (left)
    gl = Face(r, "right", W, D)
    gl.box("Deco_Gable_LoftDoor", (1.4, 1.3, 0.06), (0, H + 0.95, 0.03), [C("barn_red_d", "#70302A")])
    gl.box("Deco_Gable_LoftTrim", (1.6, 0.12, 0.08), (0, H + 1.66, 0.04), white)
    gl.box("Deco_Gable_LoftTrim", (0.12, 2.3, 0.08), (0, H + 0.95, 0.06), white, roll=31)
    gl.box("Deco_Gable_Hoist", (0.16, 0.16, 1.0), (0, H + 2.15, 0.5), c["wood_d"])
    gl.box("Deco_Gable_HoistRope", (0.03, 1.0, 0.03), (0, H + 1.6, 0.95), c["board"])
    lv = Face(r, "left", W, D)
    lv.box("Deco_Gable_Vent", (0.8, 0.8, 0.06), (0, H + 1.2, 0.03), white, roll=45)
    lv.box("Deco_Gable_Vent", (0.6, 0.6, 0.07), (0, H + 1.2, 0.035), c["iron"], roll=45)
    # corrugated metal roof with ribs, rust and patches, cupola on the ridge
    tin = [C("barn_tin", "#6E716E"), C("barn_tin_d", "#4E504E"), C("barn_tin_l", "#878A85")]
    yt = gable_roof(r, W, D, H, RH, tin, c, red, over=0.5, rib=tin[2], nrib=16, barge=white)
    roof_patch(r, yt, 1, -3.2, 1.6, 3.4, 1.8, c["rust"], name="Deco_Roof_Rust")
    roof_patch(r, yt, 1, 2.5, 2.8, 4.1, 1.2, c["rust_d"], name="Deco_Roof_Rust")
    roof_patch(r, yt, -1, 1.0, 1.0, 2.2, 2.2, c["rust"], name="Deco_Roof_Rust")
    roof_patch(r, yt, 1, 4.6, 0.6, 1.4, 1.0, C("barn_tin_new", "#9AA0A0"), name="Deco_Roof_Patch")
    roof_patch(r, yt, 1, -5.0, 3.3, 4.4, 1.5, c["moss"])
    top = H + RH + 0.16
    box("Deco_Roof_Cupola", (1.0, 0.6, 1.0), (0, top + 0.1, 0), [white, C("barn_red_d", "#70302A")], r, bevel=0.02,
        tone=side_dark)
    for s in (-1, 1):
        box("Deco_Roof_CupolaLouvre", (0.7, 0.4, 0.04), (0, top + 0.15, s * 0.51), c["iron"], r, bevel=0)
        box("Deco_Roof_CupolaLouvre", (0.04, 0.4, 0.7), (s * 0.51, top + 0.15, 0), c["iron"], r, bevel=0)
    cyl("Deco_Roof_CupolaCap", 0.85, 0.35, (0, top + 0.55, 0), tin[:2], r, verts=4, r2=0.02, rot_y=45, tone=under_dark)
    # hay bales inside (old), loose hay, a pitchfork leaning on the wall
    hay = [C("hay", "#C9A85A"), C("hay_d", "#A88A45")]
    for x, z in ((-4.5, -2.6), (-3.2, -2.6), (-4.0, -1.4)):
        box("Hay", (1.2, 0.9, 1.0), (x, 0.55, z), hay, r, bevel=0.04, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
        col("Hay", (1.2, 0.9, 1.0), (x, 0.55, z), r)
    patch("Deco_HayLoose", 1.0, (-2.6, 0.1, -0.6), C("hay_l", "#D8BE74"), r, seed=3, h=0.03)
    patch("Deco_HayLoose", 0.8, (3.6, 0.1, 2.6), C("hay_d", "#A88A45"), r, seed=4, h=0.03)
    seg("Deco_Pitchfork", (5.6, 0.1, -3.3), (5.4, 1.7, -3.7), 0.05, 0.05, c["wood"], r)
    return r


# ================================================================ Church

def church():
    c = P()
    W, D, H, RH = 14.0, 10.0, 5.0, 4.2
    r = lp.empty("Church")
    stone = [C("church_stone", "#B8B0A0"), C("church_stone_d", "#9A927F")]
    stone_k = C("church_stone_k", "#8C8475")
    slate = [C("slate", "#4B4C52"), C("slate_d", "#393A3F"), C("slate_l", "#5C5D63")]
    shell(r, W, D, H, stone, 2.2, c, plinth=[c["stone"], c["stone_d"]], ph=0.6, frame=stone_k)
    box("Deco_Step", (3.4, SILL, 0.9), (0, SILL / 2, D / 2 + 0.45), [c["concrete"], c["concrete_d"]], r, bevel=0,
        tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # portal: pointed arch over the door, open double leaves
    fr.box("Deco_Portal", (2.9, 0.25, 0.3), (0, DOOR_H + 0.2, 0.12), stone_k, bevel=0.02)
    prism("Deco_PortalArch", [(0, 0), (0, 1.0), (0.3, 0.0)], 1.45, (0, DOOR_H + 0.32, D / 2 + 0.01), stone_k, r, rot=(0, 0, 0))
    for s in (-1, 1):
        fr.box("Deco_DoorLeaf", (0.55, DOOR_H - 0.1, 0.12), (s * 1.45, 1.1, 0.12), c["wood_d"])
        fr.box("Deco_DoorStud", (0.4, 0.06, 0.14), (s * 1.45, 1.6, 0.13), c["iron"])
    # buttresses between the lancet windows on the long walls, corner buttresses
    for f in (fr, bk):
        for a in (-6.9, -3.6, -1.2, 1.2 if f is bk else None, 3.6, 6.9):
            if a is None:
                continue
            f.box("Deco_Buttress", (0.55, 3.6, 0.6), (a, 1.8, 0.3), stone, bevel=0, taper=0.75, tone=side_dark)
            f.box("Deco_ButtressCap", (0.6, 0.18, 0.66), (a, 3.65, 0.3), stone_k)
    # lancet windows: frame, blue glass, pointed head, lead bar (old spots)
    def lancet(f, a, boarded=False):
        f.box("Deco_WindowFrame", (1.1, 2.5, 0.06), (a, 2.6, 0.03), stone_k)
        f.box("Deco_Pane" if boarded else "Deco_Window", (0.9, 2.4, 0.08), (a, 2.6, 0.035), c["glass_b"])
        f.box("Deco_WindowFrame_Bar", (0.04, 2.4, 0.1), (a, 2.6, 0.045), c["iron"])
        f.box("Deco_WindowFrame_Bar", (0.9, 0.04, 0.1), (a, 3.0, 0.045), c["iron"])
        f.box("Deco_WindowHead", (0.8, 0.8, 0.07), (a, 3.8, 0.04), stone_k, roll=45)
        f.box("Deco_Window" if not boarded else "Deco_Pane", (0.6, 0.6, 0.08), (a, 3.8, 0.045), c["glass_b"], roll=45)
        f.box("Deco_Sill", (1.2, 0.1, 0.22), (a, 1.33, 0.1), stone_k, bevel=0.01)
        if boarded:
            for dy, roll in ((0.6, 6), (0.0, -5), (-0.6, 4)):
                f.box("Deco_Board", (1.2, 0.18, 0.04), (a, 2.6 + dy, 0.1), c["board"], roll=roll)
    for x in (-4.8, -2.4, 2.4):
        lancet(fr, x)
        lancet(bk, x, boarded=(x == -2.4))
    # wear: cracks, moss, ivy at the front left corner
    crack(fr, -5.6, 4.4, 1.6, c, seed=1)
    crack(bk, 0.4, 3.8, 1.2, c, seed=3)
    moss(fr, -4.0, 2.4, c, y=0.0)
    moss(lf, 1.0, 3.0, c)
    blob("Deco_Ivy", (0.5, 1.6, 0.35), (-W / 2 - 0.05, 1.5, D / 2 - 0.4), c["leaf"], r, seed=4, subdiv=1)
    blob("Deco_Ivy", (0.4, 0.9, 0.3), (-W / 2 + 0.6, 2.6, D / 2 + 0.1), c["leaf"], r, seed=5, subdiv=1)
    # slate roof, rose window on the left gable, cross on the right gable
    yt = gable_roof(r, W, D, H, RH, slate, c, stone, over=0.4, rows=5, barge=stone_k)
    roof_patch(r, yt, 1, -3.8, 2.6, 4.0, 1.8, c["moss"])
    roof_patch(r, yt, 1, 0.8, 1.2, 1.9, 0.9, c["iron"], name="Deco_Roof_Hole")
    roof_patch(r, yt, -1, -1.5, 2.2, 3.6, 2.4, c["moss_d"])
    gl = Face(r, "left", W, D)
    cyl("Deco_Gable_Rose", 0.95, 0.1, gl.p(0, H + 1.4, 0.04), stone_k, r, verts=12, rot=(0, 0, 90))
    cyl("Deco_Gable_RoseGlass", 0.75, 0.12, gl.p(0, H + 1.4, 0.05), c["glass_b"], r, verts=12, rot=(0, 0, 90))
    for k in range(2):
        gl.box("Deco_Gable_RoseBar", (1.5, 0.05, 0.13), (0, H + 1.4, 0.06), c["iron"], roll=45 + k * 90)
    # tower (old spot) rising through the nave: corner quoins, belfry louvres, clock faces, cornice, spire with cross
    tx, tz = W / 2 - 1.9, 0.0
    box("Tower", (3.6, 11.0, 3.6), (tx, 5.5, tz), stone, r, bevel=0.04, tone=lambda f: 1 if f.normal.x > 0.5 or f.normal.z < -0.5 else 0)
    col("Tower", (3.6, 11.0, 3.6), (tx, 5.5, tz), r)
    for y in (H + RH + 0.6, 10.75):
        box("Deco_TowerBand", (3.8, 0.25, 3.8), (tx, y, tz), stone_k, r, bevel=0.02)
    for sx in (-1, 1):
        for sz in (-1, 1):
            for k in range(3):
                box("Deco_TowerQuoin", (0.5, 0.35, 0.5), (tx + sx * 1.62, 9.6 + k * 0.8 - 6.0 * 0, tz + sz * 1.62), stone_k, r, bevel=0.02)
            cyl("Deco_TowerPinnacle", 0.22, 1.1, (tx + sx * 1.6, 11.45, tz + sz * 1.6), slate[:2], r, verts=4, r2=0.0, rot_y=45,
                tone=lambda f: 1 if f.normal.x > 0.3 else 0)
    tf = [Face(r, s, 3.6, 3.6, tx, tz) for s in ("front", "back", "left", "right")]
    for f in tf:
        f.box("Deco_Belfry", (1.3, 1.6, 0.06), (0, 9.7, 0.02), c["iron"])
        prism("Deco_BelfryArch", [(0, 0), (0, 0.5), (0.06, 0)], 0.65, f.p(0, 10.5, 0.0), stone_k, r,
              rot_y={"front": 0, "back": 180, "left": -90, "right": 90}[f.side])
        for k in range(3):
            f.box("Deco_BelfryLouvre", (1.25, 0.08, 0.1), (0, 9.2 + k * 0.45, 0.05), c["wood_d"], roll=0)
    for f in (tf[0], tf[2]):
        cyl("Deco_Clock", 0.62, 0.1, f.p(0, 8.3, 0.04), c["white"], r, verts=12, rot=(90, 0, 0) if f.ns else (0, 0, 90))
        cyl("Deco_ClockRim", 0.7, 0.08, f.p(0, 8.3, 0.02), stone_k, r, verts=12, rot=(90, 0, 0) if f.ns else (0, 0, 90))
        f.box("Deco_ClockHand", (0.06, 0.48, 0.04), (0, 8.5, 0.1), c["iron"])
        f.box("Deco_ClockHand", (0.36, 0.06, 0.04), (0.16, 8.3, 0.1), c["iron"])
    for f in tf:
        f.box("Deco_TowerSlit", (0.22, 0.9, 0.05), (0, 7.0, 0.02), c["iron"])
    cyl("Deco_Spire", 2.6, 5.0, (tx, 13.5, tz), slate[:2], r, verts=4, r2=0.0, rot_y=45,
        tone=lambda f: 1 if f.normal.x > 0.3 or f.normal.z < -0.3 else 0)
    box("Deco_SpireRust", (0.5, 1.2, 0.04), (tx - 0.75, 12.8, tz + 0.82), c["moss"], r, bevel=0, rot=(-26, 0, 0))
    box("Deco_Cross", (0.1, 0.95, 0.1), (tx, 16.4, tz), C("Gold_cross", "#B38B3A"), r, bevel=0)
    box("Deco_Cross", (0.5, 0.1, 0.1), (tx, 16.55, tz), C("Gold_cross", "#B38B3A"), r, bevel=0)
    # pews toward the altar (old furnish)
    for x in (-3.2, -1.9, -0.6, 0.7):
        for z in (-2.6, 2.6):
            if z > 0 and x > -1.6:
                continue
            kit.piece(r, "Pew", (0.5, 0.9, 2.6), (x, 0.45, z), "#7A5A3A", solid=True)
    kit.piece(r, "Altar", (1.2, 1.0, 0.7), (2.4, 0.5, -3.3), "#D8D0C0", solid=True)
    kit.piece(r, "Deco_AltarCloth", (1.25, 0.05, 0.4), (2.4, 1.02, -3.3), "#8A2E2E")
    for x in (1.7, 3.1):
        cyl("Deco_Candle", 0.06, 0.5, (x, 0.35, -3.6), C("church_candle", "#E6DED0"), r, verts=6)
    kit.rug(r, -1.2, 0.0, 6.0, 1.0, "#7A2E2E")
    return r


# ================================================================ Pub

def pub():
    c = P()
    W, D, H, RH = 10.0, 8.0, 3.2, 2.6
    r = lp.empty("Pub")
    wall = [C("pub_wall", "#C9B48F"), C("pub_wall_d", "#A88F69")]
    beam = C("pub_beam", "#4A3424")
    green = C("pub_green", "#3E5A3E")
    shell(r, W, D, H, wall, 2.0, c, plinth=[C("pub_brick", "#7E4A3A"), C("pub_brick_d", "#683A2D")], ph=0.55, frame=beam)
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # half-timbering on each wall: sill and head plates, posts, braces
    for f in (fr, bk, lf, rt):
        L = f.length
        f.box("Deco_Timber", (L + 0.04, 0.18, 0.06), (0, H - 0.12, 0.03), beam)
        # the sill plate ends at the door posts
        for a, w in (((-L / 4 - 0.56, L / 2 - 1.08), (L / 4 + 0.56, L / 2 - 1.08)) if f is fr else ((0, L + 0.04),)):
            f.box("Deco_Timber", (w, 0.16, 0.06), (a, 0.62, 0.03), beam)
        posts = [-L / 2 + 0.1, L / 2 - 0.1] + ([-1.3, 1.3] if f is fr else [-L / 6, L / 6])
        for a in posts:
            f.box("Deco_Timber", (0.16, H - 0.7, 0.06), (a, 0.62 + (H - 0.7) / 2, 0.03), beam)
        braces = ((-L / 2 + 0.75, 1), (L / 2 - 0.75, -1)) if f is not fr else ((-4.35, 1), (4.35, -1))
        for a, s in braces:
            f.box("Deco_Timber", (0.14, 1.5, 0.06), (a, 1.6, 0.035), beam, roll=s * 38)
    # windows (old spots) with small panes, green shutters, flower boxes
    for x in (-3.3, 3.3):
        window(fr, x, 1.5, 1.3, 1.1, c, shut=green, sill=False, askew=(x > 0))
        fr.box("Deco_FlowerBox", (1.4, 0.22, 0.25), (x, 0.82, 0.14), c["wood_m"], bevel=0.01)
        for k in range(1):
            blob("Deco_Flowers", (0.62, 0.15, 0.13), fr.p(x, 1.0, 0.14),
                 [c["leaf"][0], c["leaf"][1], C("pub_flower", "#B0506A")], r, seed=10 + k + int(x), subdiv=1)
    window(lf, 0, 1.5, 1.2, 1.1, c, shut=green)
    window(rt, 0, 1.5, 1.2, 1.1, c, shut=green, boarded=True)
    window(bk, -2.0, 1.5, 1.0, 1.0, c)
    # name board over the door, gold letter blocks
    fr.box("Deco_SignBoard", (2.6, 0.45, 0.07), (0, 2.62, 0.06), green, bevel=0.01)
    for i in range(5):
        fr.box("Deco_Letter", (0.26, 0.26, 0.04), (-0.8 + i * 0.4, 2.62, 0.1), C("Gold_letter", "#B38B3A"))
    # hanging sign on an iron arm (old spot) with a beer mug
    fr.box("Deco_SignArm", (0.1, 0.1, 1.1), (2.0, 2.9, 0.55), c["iron"])
    seg("Deco_SignArm", (2.0, 2.4, D / 2 + 0.02), (2.0, 2.88, D / 2 + 0.6), 0.05, 0.05, c["iron"], r)
    for dz in (0.45, 1.05):
        seg("Deco_SignChain", (2.0, 2.85, D / 2 + dz), (2.0, 2.78, D / 2 + dz), 0.03, 0.03, c["iron"], r)
    box("Deco_Sign", (0.08, 0.8, 0.9), (2.0, 2.35, D / 2 + 0.75), C("sign_gold", "#B38B3A"), r, bevel=0.02)
    box("Deco_SignFace", (0.1, 0.66, 0.76), (2.0, 2.35, D / 2 + 0.75), green, r, bevel=0)
    box("Deco_SignMug", (0.12, 0.36, 0.28), (2.0, 2.28, D / 2 + 0.72), C("sign_beer", "#D2A040"), r, bevel=0.01)
    box("Deco_SignMug", (0.12, 0.1, 0.3), (2.0, 2.5, D / 2 + 0.72), c["white"], r, bevel=0.01)
    box("Deco_SignMug", (0.12, 0.2, 0.08), (2.0, 2.28, D / 2 + 0.92), C("sign_beer", "#D2A040"), r, bevel=0)
    # outside: barrels by the door, bench, chalkboard
    barrel(r, 1.75, D / 2 + 0.45, c)
    barrel(r, 2.5, D / 2 + 0.4, c, lying=True)
    box("Deco_Plank", (0.9, 0.05, 0.6), (1.75, 0.87, D / 2 + 0.45), c["wood_m"], r, bevel=0.01)
    box("Deco_Bottle", (0.08, 0.25, 0.08), (1.6, 1.02, D / 2 + 0.45), C("Glass_bottle", "#3E6A4A"), r, bevel=0)
    for x in (-4.1, -2.6):
        box("Deco_BenchLeg", (0.1, 0.42, 0.35), (x, 0.21, D / 2 + 0.45), c["wood_d"], r, bevel=0)
    box("Deco_Bench", (1.8, 0.07, 0.4), (-3.35, 0.45, D / 2 + 0.45), c["wood"], r, bevel=0.01)
    box("Deco_Chalkboard", (0.6, 0.9, 0.05), (-1.6, 0.48, D / 2 + 0.6), c["iron"], r, bevel=0, rot=(-14, 0, 0))
    box("Deco_ChalkboardFrame", (0.66, 0.96, 0.04), (-1.6, 0.48, D / 2 + 0.58), c["wood"], r, bevel=0, rot=(-14, 0, 0))
    # wear
    peel(lf, -2.2, 2.0, 0.8, 0.5, c)
    crack(rt, 2.6, 2.6, 1.2, c, seed=5)
    moss(bk, 1.0, 2.6, c)
    streak(bk, 3.8, H - 0.2, 1.4, c["crack"])
    downpipe(fr, -W / 2 + 0.25, H, c)
    # tiled roof with chimney (old spot) and a small dormer-like vent
    tiles = [C("roof_pub", "#6E3B2C"), C("roof_pub_d", "#58301F"), C("roof_pub_l", "#82503A")]
    yt = gable_roof(r, W, D, H, RH, tiles, c, wall, over=0.45, rows=4, barge=beam)
    roof_patch(r, yt, 1, 2.4, 1.5, 2.8, 1.6, c["moss"])
    roof_patch(r, yt, -1, -2.0, 2.4, 3.8, 2.0, c["moss_d"])
    roof_patch(r, yt, 1, -1.0, 3.2, 3.8, 0.6, c["iron"], name="Deco_Roof_Hole")
    chimney(r, -W * 0.3, H + 1.4, -D * 0.1, c)
    # inside: the bar with its counter, kitchen, toilet and store behind (kit2/rooms.py)
    plan = interior.build(r, "Pub", "#B9A27C")
    x, z, sx, sz, h = plan.rooms[0].fixed[0]
    kit.piece(r, "Counter", (sx, h, sz), (x, h / 2, z), "#4A3424", solid=True)
    box("Deco_CounterTop", (sx + 0.1, 0.06, sz + 0.1), (x, h + 0.03, z), c["wood"], r, bevel=0.01)
    box("Deco_Tap", (0.08, 0.3, 0.08), (x - 0.6, h + 0.2, z), C("Gold_tap", "#B38B3A"), r, bevel=0)
    for k in range(3):
        cyl("Deco_Stool", 0.17, 0.62, (x - 1.0 + k, 0.31, z + 0.62), [c["wood"], c["wood_d"]], r, verts=7)
    return r


# ================================================================ Bakery

def bakery():
    c = P()
    W, D, H, RH = 8.0, 7.0, 3.2, 2.2
    r = lp.empty("Bakery")
    wall = [C("bakery_wall", "#D8C9A6"), C("bakery_wall_d", "#B8A886")]
    shell(r, W, D, H, wall, 1.8, c, plinth=[c["stone"], c["stone_d"]], ph=0.45, frame=c["wood_d"])
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # shop windows (old spots) with frames, mullions, sills and a display shelf with bread behind the glass
    for x in (-2.55, 2.55):
        fr.box("Deco_WindowFrame", (2.2, 1.6, 0.06), (x, 1.5, 0.03), c["wood_d"])
        fr.box("Deco_Window", (2.0, 1.4, 0.07), (x, 1.5, 0.035), c["glass"])
        fr.box("Deco_WindowFrame_Bar", (0.06, 1.4, 0.09), (x, 1.5, 0.045), c["wood_d"])
        fr.box("Deco_Sill", (2.2, 0.1, 0.3), (x, 0.75, 0.12), c["white"], bevel=0.015)
        for k in range(3):
            box("Deco_ShowBread", (0.42, 0.18, 0.2), (x - 0.6 + k * 0.6, 1.0, D / 2 + 0.11), C("bread", "#C08A4A"), r, bevel=0)
    # striped awning (8 stripes as old) sloping out, one stripe torn
    red, white = C("awning_red", "#A8453A"), c["white"]
    for i in range(8):
        x = -W / 2 + 0.5 + i * 1.0
        torn = i == 6
        box("Deco_Awning", (1.0, 0.06, 1.25), (x, 2.75 - (0.15 if torn else 0.0), D / 2 + 0.6), red if i % 2 == 0 else white, r,
            bevel=0.005, rot=(18 if not torn else 34, 0, 4 if torn else 0))
        box("Deco_AwningFlap", (1.0, 0.22, 0.04), (x, 2.42, D / 2 + 1.2), red if i % 2 == 0 else white, r, bevel=0)
    box("Deco_AwningBar", (W, 0.06, 0.06), (0, 2.95, D / 2 + 0.06), c["iron"], r, bevel=0)
    # sign board with cream letter blocks (old spot), pretzel on a bracket at the left corner
    box("Deco_Sign", (3.0, 0.45, 0.08), (0, 3.0, D / 2 + 0.05), C("sign_brown", "#5B3A26"), r, bevel=0.01)
    for i in range(7):
        box("Deco_Letter", (0.24, 0.26, 0.04), (-1.2 + i * 0.4, 3.0, D / 2 + 0.1), C("bakery_cream", "#E6D8B0"), r, bevel=0)
    gold = C("Gold_pretzel", "#C08A3A")
    fr.box("Deco_PretzelArm", (0.08, 0.08, 0.9), (-W / 2 + 0.35, 2.85, 0.45), c["iron"])
    px, py, pz = -W / 2 + 0.35, 2.3, D / 2 + 0.75
    pts = [(-0.3, 0.2), (-0.35, -0.05), (-0.2, -0.25), (0.0, -0.1), (0.2, -0.25), (0.35, -0.05), (0.3, 0.2), (0.0, 0.3), (-0.3, 0.2)]
    for (a0, b0), (a1, b1) in zip(pts, pts[1:]):
        seg("Deco_Pretzel", (px, py + b0, pz + a0), (px, py + b1, pz + a1), 0.09, 0.09, gold, r)
    seg("Deco_Pretzel", (px, py - 0.2, pz - 0.18), (px, py + 0.25, pz + 0.12), 0.08, 0.08, gold, r)
    seg("Deco_Pretzel", (px, py - 0.2, pz + 0.18), (px, py + 0.25, pz - 0.12), 0.08, 0.08, gold, r)
    seg("Deco_SignChain", (px, 2.82, pz - 0.15), (px, py + 0.28, pz), 0.03, 0.03, c["iron"], r)
    # outside: bread crates, flower pot, bench
    for i, y in enumerate((0.15, 0.45)):
        box("Deco_Crate", (0.6, 0.28, 0.42), (W / 2 - 0.5, y, D / 2 + 0.4), C("crate_blue", "#3F5D7A") if i else c["wood_m"], r, bevel=0.02)
    plant_pot(r, -1.3, D / 2 + 0.35, c, seed=2)
    plant_pot(r, 1.3, D / 2 + 0.35, c, seed=3)
    # wear
    graffiti(lf, 0.8, 1.4, 1.8, 0.9, c, seed=7)
    crack(rt, -1.4, 2.6, 1.3, c, seed=4)
    moss(bk, -2.0, 2.0, c)
    peel(rt, 1.6, 1.0, 0.7, 0.4, c)
    window(lf, -1.6, 1.6, 0.9, 1.0, c, shut=C("bakery_shut", "#7A4E33"))
    window(rt, 1.4, 1.6, 0.9, 1.0, c, boarded=True)
    window(bk, 1.5, 1.6, 0.9, 1.0, c, shut=C("bakery_shut", "#7A4E33"), askew=True)
    downpipe(bk, W / 2 - 0.25, H, c)
    # roof (old chimney spot = oven flue)
    tiles = [C("roof_bakery", "#7C4532"), C("roof_bakery_d", "#61362A"), C("roof_bakery_l", "#925640")]
    yt = gable_roof(r, W, D, H, RH, tiles, c, wall, over=0.45, rows=3, barge=c["wood_d"])
    roof_patch(r, yt, 1, -2.0, 1.4, 2.6, 1.5, c["moss"])
    roof_patch(r, yt, -1, 1.2, 2.0, 3.4, 1.4, c["moss_d"])
    chimney(r, W * 0.28, H + 1.2, -D * 0.2, c)
    # inside: the shop, the bakehouse and a store (kit2/rooms.py)
    plan = interior.build(r, "Bakery", "#CDBB98")
    x, z, sx, sz, h = plan.rooms[0].fixed[0]
    kit.piece(r, "Counter", (sx, h, sz), (x, h / 2, z), "#8A6440", solid=True)
    box("Deco_CounterGlass", (sx - 0.2, 0.3, 0.5), (x, h + 0.15, z), c["glass_l"], r, bevel=0)
    for k in range(3):
        kit.piece(r, "Deco_Bread", (0.4, 0.13, 0.28), (x - 0.65 + k * 0.65, h + 0.08, z), "#C08A4A")
    return r


# ================================================================ Pavilion

def pavilion():
    c = P()
    r = lp.empty("Pavilion")
    paint = [C("pav_white", "#D9D2C2"), C("pav_white_d", "#B5AE9E")]
    deck = [C("pav_deck", "#8A6440"), C("pav_deck_d", "#6E5038")]
    roof = [C("roof_green", "#4F6A55"), C("roof_green_d", "#3E5544")]
    cyl("Floor", 2.9, 0.3, (0, 0.15, 0), deck, r, verts=8, rot_y=22.5, bevel=0.02, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    cyl("Deco_DeckBase", 2.95, 0.12, (0, 0.06, 0), [c["stone"]], r, verts=8, rot_y=22.5, caps=False)
    cyl("Deco_DeckBoards", 2.4, 0.02, (0, 0.31, 0), C("pav_deck_l", "#9C7A52"), r, verts=8, rot_y=22.5, caps=True)
    # steps at the front opening
    for k in range(2):
        box("Deco_Step", (1.6, 0.15, 0.4), (0, 0.075 + k * 0.0, 2.95 + 0.35 - k * 0.3), [c["concrete"], c["concrete_d"]], r,
            bevel=0.02, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    # eight posts with knee braces, railing on seven sides (front open)
    pts = []
    for i in range(8):
        a = math.radians(22.5 + i * 45)
        pts.append((2.6 * math.cos(a), 2.6 * math.sin(a)))
    for i, (x, z) in enumerate(pts):
        box("Post", (0.18, 2.6, 0.18), (x, 1.6, z), paint, r, bevel=0.02, tone=lambda f: 1 if f.normal.x > 0.5 else 0)
        box("Deco_PostBase", (0.26, 0.18, 0.26), (x, 0.39, z), paint[1], r, bevel=0.01)
        box("Deco_PostCap", (0.26, 0.14, 0.26), (x, 2.86, z), paint[1], r, bevel=0.01)
    for i in range(8):
        x0, z0 = pts[i]
        x1, z1 = pts[(i + 1) % 8]
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        seg("Deco_Beam", (x0, 2.85, z0), (x1, 2.85, z1), 0.14, 0.18, paint[0], r)
        for t in (0.2, 0.8):
            p0 = (x0, 2.35, z0) if t < 0.5 else (x1, 2.35, z1)
            seg("Deco_Brace", p0, (x0 + (x1 - x0) * t, 2.78, z0 + (z1 - z0) * t), 0.07, 0.07, paint[0], r)
        front = mz > 2.0
        if front:
            continue
        broken = i == 5
        seg("Deco_Rail", (x0, 1.2, z0), (x1, 1.2 if not broken else 0.75, z1), 0.08, 0.1, paint[0], r)
        seg("Deco_Rail", (x0, 0.5, z0), (x1, 0.5, z1), 0.07, 0.07, paint[0], r)
        for t in (0.25, 0.5, 0.75):
            if broken and t > 0.6:
                continue
            bx, bz = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t
            box("Deco_Baluster", (0.05, 0.66, 0.05), (bx, 0.85, bz), paint[1], r, bevel=0)
    # octagonal roof (old size) with ribs, fascia, finial, moss
    cyl("Deco_Roof", 3.4, 1.8, (0, 3.8, 0), roof, r, verts=8, r2=0.0, rot_y=22.5, tone=lambda f: f.index % 2)
    cyl("Deco_Roof_Fascia", 3.38, 0.18, (0, 2.95, 0), paint[0], r, verts=8, rot_y=22.5, caps=False)
    for i in range(8):
        a = math.radians(22.5 + i * 45)
        seg("Deco_Roof_Rib", (3.42 * math.cos(a), 2.93, 3.42 * math.sin(a)), (0, 4.72, 0), 0.08, 0.08, paint[1], r)
    cyl("Deco_Roof_Finial", 0.14, 0.35, (0, 4.85, 0), paint[0], r, verts=6)
    cyl("Deco_Roof_FinialTip", 0.12, 0.3, (0, 5.17, 0), C("Gold_finial", "#B38B3A"), r, verts=6, r2=0.0)
    box("Deco_Roof_Moss", (1.1, 0.04, 0.8), (-1.4, 3.6, -1.2), c["moss"], r, bevel=0, rot=(-25, 45, 0))
    # peeling paint, a bench inside, leaves on the deck
    for x, z in pts[1:3]:
        box("Deco_Peel", (0.19, 0.6, 0.19), (x, 1.2, z), C("pav_wood", "#8C7A5E"), r, bevel=0)
    for k, a in enumerate((200, 250, 300)):
        t = math.radians(a)
        box("Deco_Bench", (1.3, 0.06, 0.4), (2.05 * math.cos(t), 0.72, 2.05 * math.sin(t)), c["wood"], r, bevel=0.01,
            rot_y=-a - 90)
        box("Deco_BenchLeg", (1.1, 0.4, 0.05), (2.05 * math.cos(t), 0.5, 2.05 * math.sin(t)), c["wood_d"], r, bevel=0,
            rot_y=-a - 90)
    patch("Deco_Leaves", 0.5, (0.6, 0.3, -0.5), C("leaves_brown", "#8A6A3A"), r, seed=3, h=0.02)
    patch("Deco_Leaves", 0.35, (-1.0, 0.3, 0.9), C("leaves_ochre", "#A88A45"), r, seed=4, h=0.02)
    col("Pavilion", (6.0, 3.0, 6.0), (0, 1.5, 0), r)
    return r


# ================================================================ Supermarket

LETTERS = {
    # strokes as (x0, y0, x1, y1) in a 0..1 box
    "M": [(0, 0, 0.18, 1), (0.82, 0, 1, 1), (0.18, 0.5, 0.5, 1.0, "f"), (0.5, 0.5, 0.82, 1.0, "r")],
    "A": [(0, 0, 0.2, 1), (0.8, 0, 1, 1), (0, 0.82, 1, 1), (0, 0.4, 1, 0.58)],
    "R": [(0, 0, 0.2, 1), (0, 0.82, 1, 1), (0, 0.42, 1, 0.6), (0.8, 0.5, 1, 1), (0.55, 0, 0.8, 0.45)],
    "K": [(0, 0, 0.2, 1), (0.2, 0.42, 0.55, 0.6), (0.5, 0.5, 1, 1, "r"), (0.5, 0, 1, 0.5, "f")],
    "T": [(0, 0.8, 1, 1), (0.4, 0, 0.6, 0.8)],
    "S": [(0, 0.82, 1, 1), (0, 0.5, 0.2, 0.9), (0, 0.41, 1, 0.59), (0.8, 0.1, 1, 0.5), (0, 0, 1, 0.18)],
    "C": [(0, 0, 0.2, 1), (0, 0.82, 1, 1), (0, 0, 1, 0.18)],
    "H": [(0, 0, 0.2, 1), (0.8, 0, 1, 1), (0, 0.41, 1, 0.59)],
    "U": [(0, 0, 0.2, 1), (0.8, 0, 1, 1), (0, 0, 1, 0.18)],
    "L": [(0, 0, 0.2, 1), (0, 0, 1, 0.18)],
    "E": [(0, 0, 0.2, 1), (0, 0.82, 1, 1), (0, 0.41, 0.8, 0.59), (0, 0, 1, 0.18)],
}


def lettering(f, text, a0, y0, w, h, gap, m, o=0.1, name="Deco_Letter"):
    """Block letters on a wall face, left edge a0 (as the viewer in front of the wall sees it), baseline y0, each
    letter w x h. Strokes "r"/"f" are diagonals rising/falling to the right."""
    mir = 1 if f.side in ("back", "right") else -1     # viewer's right along a
    for i, ch in enumerate(text):
        ax = a0 + i * (w + gap)
        for st in LETTERS.get(ch, []):
            x0, y_0, x1, y_1 = st[:4]
            cxa = mir * (ax + (x0 + x1) / 2 * w)
            cy = y0 + (y_0 + y_1) / 2 * h
            if len(st) > 4:
                ang = math.degrees(math.atan2((y_1 - y_0) * h, (x1 - x0) * w))
                ln = math.hypot((y_1 - y_0) * h, (x1 - x0) * w)
                rv = (90 - ang) * (1 if st[4] == "r" else -1)
                f.box(name, (0.17 * w, ln, 0.05), (cxa, cy, o), m, roll=rv * f.s)
            else:
                f.box(name, ((x1 - x0) * w, (y_1 - y_0) * h, 0.05), (cxa, cy, o), m)


def supermarket():
    c = P()
    W, D, H = 28.0, 14.0, 5.0
    r = lp.empty("Supermarket")
    wall = [C("market_wall", "#C9C4B8"), C("market_wall_d", "#A8A398")]
    red = [C("market_red", "#B23C32"), C("market_red_d", "#8A2E27")]
    shell(r, W, D, H, wall, 4.0, c, plinth=[C("market_plinth", "#6A6A6C"), C("market_plinth_d", "#555557")], ph=0.5,
          frame=c["steel_d"])
    top = flat_roof(r, W, D, H, [C("market_roof", "#6A6A6C"), C("market_roof_d", "#555557")], c, parapet=0.5,
                    parapet_m=wall[1], coping=c["concrete"])
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # red sign band with white block letters "MARKT"
    fr.box("Deco_SignBand", (W + 0.1, 1.0, 0.15), (0, H - 0.5, 0.06), red, bevel=0.02, tone=lambda f: 1 if abs(f.normal.z) < 0.5 else 0)
    fr.box("Deco_SignBand", (W + 0.1, 0.08, 0.18), (0, H - 1.04, 0.08), c["white"])
    lettering(fr, "MARKT", -3.6, H - 0.85, 1.1, 0.7, 0.4, c["white"], o=0.17, name="Deco_Sign")
    for s in (-1, 1):
        for k in range(3):
            fr.box("Deco_SignStripe", (0.9, 0.12, 0.05), (s * (9.5 + k * 0.0) + s * 1.2, H - 0.75 + k * 0.22, 0.16), C("market_yel", "#D2B048"))
    # glass front (old spots) with mullions; one panel smashed and boarded
    glass = c["glass_l"]
    for x in (-9.0, -4.5, 4.5, 9.0):
        fr.box("Deco_GlassFrame", (4.0, 3.0, 0.06), (x, 1.6, 0.0), c["steel_d"])
        boarded = x == -9.0
        fr.box("Deco_Glass" if not boarded else "Deco_GlassBoarded", (3.8, 2.8, 0.08), (x, 1.6, 0.01), glass if not boarded else c["glass"])
        fr.box("Deco_WindowFrame_Bar", (0.08, 2.8, 0.1), (x, 1.6, 0.03), c["steel_d"])
        fr.box("Deco_WindowFrame_Bar", (3.8, 0.08, 0.1), (x, 0.6, 0.03), c["steel_d"])
        if boarded:
            for k, roll in enumerate((4, -3, 6, -5)):
                fr.box("Deco_Board", (1.9, 0.22, 0.04), (x - 0.95 + (k % 2) * 1.9, 0.9 + k * 0.6, 0.08), c["board"], roll=roll)
        else:
            fr.box("Deco_Poster", (0.8, 1.0, 0.02), (x + 1.0, 1.7, 0.06), C("market_poster", "#D2B048"))
            fr.box("Deco_Poster", (0.8, 0.35, 0.02), (x + 1.0, 2.05, 0.07), red[0])
    # entrance: glass sliding leaves parked beside the opening, canopy over the door, cart corral
    for s in (-1, 1):
        fr.box("Deco_DoorLeaf", (1.9, 2.2, 0.06), (s * 3.0, 1.1, 0.06), glass)
        fr.box("Deco_DoorLeafFrame", (2.0, 0.08, 0.08), (s * 3.0, 2.22, 0.07), c["steel_d"])
    fr.box("Deco_Canopy", (6.0, 0.2, 0.9), (0, 2.9, 0.45), [c["steel"], c["steel_d"]], bevel=0.02, tone=under_dark)
    fr.box("Deco_CanopyEdge", (6.04, 0.24, 0.06), (0, 2.9, 0.92), red[0])
    for s in (-1, 1):
        fr.box("Deco_CanopyRod", (0.04, 0.04, 1.0), (s * 2.6, 3.3, 0.45), c["iron"], roll=0)
    for k in range(3):
        box("Deco_Cart", (0.6, 0.55, 0.9), (8.0 + k * 0.12, 0.42, D / 2 + 0.5), c["steel"], r, bevel=0.01)
    box("Deco_CartCorral", (0.06, 1.0, 1.0), (7.5, 0.5, D / 2 + 0.5), c["steel_d"], r, bevel=0)
    box("Deco_CartCorral", (0.06, 1.0, 1.0), (8.9, 0.5, D / 2 + 0.5), c["steel_d"], r, bevel=0)
    box("Deco_CartCorralTop", (1.46, 0.06, 1.0), (8.2, 1.0, D / 2 + 0.5), red[0], r, bevel=0)
    for x in (-5.6, 5.6):
        cyl("Deco_Bollard", 0.13, 0.8, (x, 0.4, D / 2 + 0.5), [C("gas_yel", "#C8B03C")], r, verts=8)
    # back: loading door with ribs and bumpers, pallets
    bk.box("Deco_RollDoor", (3.6, 3.4, 0.06), (6.0, 1.7, 0.03), [c["steel"]])
    for k in range(8):
        bk.box("Deco_RollDoorRib", (3.6, 0.05, 0.08), (6.0, 0.25 + k * 0.42, 0.05), c["steel_d"])
    for s in (-1, 1):
        bk.box("Deco_Bumper", (0.3, 0.4, 0.2), (6.0 + s * 1.6, 0.9, 0.15), c["iron"])
    for k in range(2):
        box("Deco_Pallet", (1.0, 0.15, 1.2), (-W / 2 - 0.65, 0.08 + k * 0.15, -4.0), c["wood"], r, bevel=0.01)
    box("Deco_PalletLoad", (0.9, 0.7, 1.1), (-W / 2 - 0.65, 0.65, -4.0), C("market_wrap", "#B7B9A2"), r, bevel=0.03)
    bk.box("Deco_Door", (1.0, 2.1, 0.06), (-4.0, 1.05, 0.03), c["steel_d"])
    # wear: graffiti, rust streaks from the scuppers, cracks, side vents
    graffiti(lf, 1.5, 1.6, 3.6, 1.6, c, seed=1)
    graffiti(bk, -1.0, 1.4, 3.0, 1.4, c, seed=2)
    for f, a in ((lf, -4.0), (rt, 3.5), (bk, 11.0), (bk, -11.0)):
        f.box("Deco_Scupper", (0.3, 0.2, 0.3), (a, H - 0.2, 0.1), c["steel_d"])
        streak(f, a, H - 0.3, 2.2, c["rust"])
    crack(fr, 12.5, 3.6, 1.6, c, seed=6)
    crack(rt, -2.0, 3.2, 1.4, c, seed=7)
    for a in (-3.0, 3.0):
        rt.box("Deco_Vent", (1.0, 0.6, 0.06), (a, 3.6, 0.03), c["steel_d"])
    moss(fr, -11.5, 3.0, c)
    # roof: units, vents, skylights, membrane patches, a puddle
    for x, z in ((-8.0, -2.5), (6.5, 2.0), (10.5, -3.0)):
        roof_unit(r, x, z, top, c, w=1.8, d=1.2, h=0.9)
    for x in (-3.0, 0.0, 3.0):
        box("Deco_Roof_Skylight", (1.6, 0.3, 4.0), (x, top + 0.15, -1.0), [c["steel_d"]], r, bevel=0.02)
        box("Deco_Roof_SkylightGlass", (1.4, 0.32, 3.8), (x, top + 0.17, -1.0), c["glass_l"], r, bevel=0)
    for x, z in ((-11.0, 4.0), (12.0, 4.5), (-1.5, 4.2)):
        roof_vent(r, x, z, top, c)
    box("Deco_Roof_Patch", (3.0, 0.02, 2.2), (-6.0, top + 0.01, 3.5), C("market_roof_p", "#4E4E50"), r, bevel=0)
    box("Deco_Roof_Patch", (2.2, 0.02, 1.6), (9.0, top + 0.01, 3.8), C("market_roof_p", "#4E4E50"), r, bevel=0)
    patch("Deco_Roof_Puddle", 1.2, (-11.0, top, -4.0), c["puddle"], r, seed=2, h=0.015)
    patch("Deco_Roof_Puddle", 0.9, (2.0, top, 4.4), c["puddle"], r, seed=3, h=0.015)
    # inside: rows of shelves and the tills; store, office, toilet and cold room behind (kit2/rooms.py)
    plan = interior.build(r, "Supermarket", "#B9B4A8", "#5A6068")
    goods = [C("goods" + str(k), v) for k, v in enumerate(("#B0473A", "#D2B048", "#4F7A9A", "#6E9A4A", "#C08A4A", "#D8D4CA"))]
    steel, spine, belt = C("shelf", "#9AA3A8"), C("shelf_d", "#7E878C"), c["iron"]
    for i, (x, z, sx, sz, h) in enumerate(plan.rooms[0].fixed):
        if h < 1.2:
            # a till: the belt, the cash desk at its end, a sign on a pole
            box("Deco_Checkout", (sx, h - 0.1, sz), (x, (h - 0.1) / 2, z), red, r, bevel=0, tone=side_dark)
            box("Deco_CheckoutBelt", (0.5, 0.04, sz - 0.7), (x - 0.1, h - 0.08, z - 0.3), belt, r, bevel=0)
            box("Deco_CheckoutDesk", (0.36, 0.3, 0.34), (x + 0.2, h + 0.05, z + sz / 2 - 0.24), spine, r, bevel=0)
            box("Deco_CheckoutPole", (0.05, 1.3, 0.05), (x + sx / 2 - 0.05, h + 0.55, z + sz / 2 - 0.06), steel, r, bevel=0)
            box("Deco_CheckoutSign", (0.34, 0.26, 0.06), (x + sx / 2 - 0.05, h + 1.2, z + sz / 2 - 0.06), goods[1], r, bevel=0)
            for k in range(3):
                box("Deco_Goods", (0.16, 0.14 + 0.05 * (k % 2), 0.16), (x - 0.12, h + 0.01, z - 0.8 + k * 0.32), goods[(i + k * 2) % 6], r, bevel=0)
            col("Checkout", (sx, h, sz), (x, h / 2, z), r)
            continue
        # a row of shelves seen from both sides: foot, back panel, boards, and on them the goods, here and there a gap
        box("Shelf", (sx, 0.16, sz), (x, 0.08, z), spine, r, bevel=0)
        box("Shelf", (0.08, h - 0.1, sz), (x, h / 2 + 0.05, z), spine, r, bevel=0)
        for s in (-1, 1):
            box("Shelf", (sx, h - 0.1, 0.05), (x, h / 2, z + s * (sz / 2 - 0.03)), steel, r, bevel=0)
        for k, y in enumerate((0.62, 1.08, 1.54)):
            box("Shelf", (sx - 0.06, 0.04, sz - 0.08), (x, y, z), steel, r, bevel=0)
        for k, y in enumerate((0.16, 0.64, 1.10, 1.56)):
            for s in (-1, 1):
                a, n = z - sz / 2 + 0.1, 0
                while a < z + sz / 2 - 0.3:
                    seed = i * 7 + k * 5 + n * 3 + s
                    w = min(0.7 + (seed % 4) * 0.14, z + sz / 2 - 0.1 - a)
                    if seed % 9:
                        gh = 0.2 + (seed % 3) * 0.06
                        interior.open_below(box("Deco_Goods", (0.32, gh, w - 0.05), (x + s * 0.23, y + gh / 2, a + w / 2), goods[seed % 6], r, bevel=0))
                    a, n = a + w, n + 1
        col("Shelf", (sx, h, sz), (x, h / 2, z), r)
    patch("Deco_Spill", 0.6, (1.0, 0.1, 0.5), C("goods1", "#D2B048"), r, seed=8, h=0.02)
    return r


# ================================================================ School

def school():
    c = P()
    W, D, H = 22.0, 9.0, 6.0
    r = lp.empty("School")
    wall = [C("school_wall", "#C9A26A"), C("school_wall_d", "#A8865A")]
    shell(r, W, D, H, wall, 4.0, c, plinth=[c["stone"], c["stone_d"]], ph=0.6, frame=c["steel_d"], step=False)
    top = flat_roof(r, W, D, H, [C("school_roof", "#5E5A55"), C("school_roof_d", "#4A4743")], c, parapet=0.45,
                    parapet_m=wall[1], coping=c["white"])
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    shut = None
    for f in (fr, bk, lf, rt):
        f.box("Deco_Band", (f.length + 0.06, 0.3, 0.06), (0, 3.0, 0.03), c["white"], bevel=0.01)
    # windows (old spots); two boarded, one smashed
    for x in (-8.5, -5.5, -3.5, 3.5, 5.5, 8.5):
        window(fr, x, 1.5, 1.6, 1.2, c, shut=shut, boarded=(x == 5.5))
    for x in (-8.5, -5.5, -2.5, 2.5, 5.5, 8.5):
        window(fr, x, 4.4, 1.6, 1.2, c, boarded=(x == -8.5))
        window(bk, x, 1.5, 1.6, 1.2, c, boarded=(x == 2.5))
        window(bk, x, 4.4, 1.6, 1.2, c, cross=False)
    for f in (lf, rt):
        window(f, -1.8, 4.4, 1.4, 1.2, c, cross=False)
        window(f, 1.8, 1.5, 1.4, 1.2, c, cross=False)
    # entrance: steps, porch slab on two columns, letters and clock (old spot)
    for k in range(2):
        box("Deco_Step", (5.2 - k * 0.6, SILL - k * 0.02, 0.5), (0, SILL / 2 - k * 0.01, D / 2 + 0.25 + k * 0.5),
            [c["concrete"], c["concrete_d"]], r, bevel=0, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    fr.box("Deco_Canopy", (5.4, 0.25, 1.0), (0, 2.75, 0.5), [c["concrete"], c["concrete_d"]], bevel=0.02, tone=under_dark)
    for s in (-1, 1):
        cyl("Deco_Column", 0.15, 2.6, (s * 2.4, 1.4, D / 2 + 0.8), c["white"], r, verts=8)
    lettering(fr, "SCHULE", -1.85, 3.2, 0.45, 0.42, 0.18, C("school_letter", "#3F5D7A"), o=0.05)
    cyl("Deco_Clock", 0.5, 0.08, (0, 4.6, D / 2 + 0.05), c["white"], r, verts=12, rot=(90, 0, 0))
    cyl("Deco_ClockRim", 0.58, 0.06, (0, 4.6, D / 2 + 0.03), c["iron"], r, verts=12, rot=(90, 0, 0))
    fr.box("Deco_ClockHand", (0.05, 0.38, 0.04), (0, 4.75, 0.1), c["iron"])
    fr.box("Deco_ClockHand", (0.3, 0.05, 0.04), (0.12, 4.6, 0.1), c["iron"])
    # bike rack and a bin out front
    for k in range(4):
        seg("Deco_BikeRack", (-7.0 + k * 0.5, 0.0, D / 2 + 0.6), (-7.0 + k * 0.5, 0.7, D / 2 + 0.6), 0.05, 0.05, c["steel"], r)
    box("Deco_BikeRackBar", (1.7, 0.05, 0.05), (-6.25, 0.7, D / 2 + 0.6), c["steel"], r, bevel=0)
    cyl("Deco_Bin", 0.25, 0.8, (6.5, 0.4, D / 2 + 0.5), C("school_bin", "#4F6A55"), r, verts=8)
    # wear: graffiti, cracks, rust from the scuppers, downpipes, moss
    graffiti(fr, -6.9, 0.9, 2.4, 1.0, c, seed=3)
    graffiti(lf, 0.5, 1.0, 2.6, 1.2, c, seed=9)
    crack(fr, 7.0, 4.0, 1.8, c, seed=8)
    crack(bk, -4.0, 2.6, 1.6, c, seed=9)
    for f, a in ((fr, -W / 2 + 0.3), (fr, W / 2 - 0.3), (bk, 0.0)):
        downpipe(f, a, H, c)
    streak(bk, 6.8, H - 0.2, 2.4, c["rust"])
    moss(bk, 8.0, 3.0, c)
    moss(fr, 9.0, 2.0, c)
    # roof: skylights, vents, a unit, membrane patches, puddle
    for x in (-6.0, 6.0):
        box("Deco_Roof_Skylight", (2.2, 0.35, 1.6), (x, top + 0.17, 0.0), [c["steel_d"]], r, bevel=0)
        box("Deco_Roof_SkylightGlass", (2.0, 0.37, 1.4), (x, top + 0.19, 0.0), c["glass_l"], r, bevel=0)
    roof_unit(r, 0.0, -2.0, top, c, w=1.6, d=1.1, h=0.8)
    for x, z in ((-9.0, 2.5), (9.5, -2.5), (3.0, 2.8)):
        roof_vent(r, x, z, top, c)
    box("Deco_Roof_Patch", (2.4, 0.02, 1.6), (-2.5, top + 0.01, 2.2), C("school_roof_p", "#45423E"), r, bevel=0)
    patch("Deco_Roof_Puddle", 1.0, (8.0, top, 2.4), c["puddle"], r, seed=6, h=0.015)
    patch("Deco_Roof_Moss", 0.8, (-9.5, top, -3.0), c["moss"], r, seed=7, h=0.02)
    # inside: the hall, a classroom on either side, toilet, office and store behind (kit2/rooms.py)
    plan = interior.build(r, "School", "#C4B08A")
    for room in plan.rooms:
        if room.kind != "Classroom":
            continue
        s = 1 if room.x0 > 0 else -1
        for x, z, sx, sz, h in room.fixed:
            if h > 0.76:
                kit.piece(r, "TeacherDesk", (sx, h, sz), (x, h / 2, z), "#6E5038", solid=True)
                box("Deco_Book", (0.3, 0.06, 0.24), (x, h + 0.03, z - 0.4), C("goods0", "#B0473A"), r, bevel=0)
                cyl("Deco_Globe", 0.15, 0.26, (x, h + 0.2, z + 0.5), C("goods2", "#4F7A9A"), r, verts=8)
                continue
            # the desk towards the board, the chair behind it
            at = x + s * 0.24
            box("Deco_Desk", (0.55, 0.05, sz - 0.06), (at, h - 0.03, z), C("desk_top", "#A98458"), r, bevel=0)
            for e in (-1, 1):
                box("Deco_Desk", (0.45, h - 0.06, 0.05), (at, (h - 0.06) / 2, z + e * (sz / 2 - 0.1)), c["steel_d"], r, bevel=0)
            for e in (-1, 1):
                box("Deco_SchoolChair", (0.38, 0.42, 0.38), (x - s * 0.33, 0.21, z + e * 0.28), C("desk_wood", "#8A6440"), r, bevel=0)
                box("Deco_SchoolChair", (0.05, 0.4, 0.38), (x - s * 0.5, 0.62, z + e * 0.28), C("desk_wood", "#8A6440"), r, bevel=0)
            box("Deco_Book", (0.22, 0.03, 0.3), (at, h + 0.01, z + 0.25 * (1 if (x + z) % 1 < 0.5 else -1)), c["white"], r, bevel=0)
            kit.col("Desk", (sx, h, sz), (x, h / 2, z), r)
        # the blackboard hangs on the end wall
        xw = s * (W / 2 - T - 0.04)
        box("Deco_Blackboard", (0.06, 1.2, 3.0), (xw, 1.6, 1.0), C("board_green", "#2F4A3A"), r, bevel=0)
        box("Deco_BlackboardFrame", (0.12, 0.08, 3.1), (xw - s * 0.02, 0.97, 1.0), c["wood"], r, bevel=0)
        box("Deco_Chalk", (0.02, 0.04, 0.9), (xw - s * 0.04, 1.8, 0.7), c["white"], r, bevel=0)
    return r


# ================================================================ Gym

def gym():
    c = P()
    W, D, H, RH = 14.0, 9.0, 7.0, 1.4
    r = lp.empty("Gym")
    wall = [C("gym_wall", "#B9A88A"), C("gym_wall_d", "#9A8A70")]
    shell(r, W, D, H, wall, 4.0, c, plinth=[c["concrete_d"], c["stone_d"]], ph=0.4, frame=c["steel_d"])
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    brick = [C("gym_brick", "#8A4F3B"), C("gym_brick_d", "#683A2D")]
    for f in (fr, bk, lf, rt):
        if f is fr:
            for s in (-1, 1):
                f.box("Deco_Brick", (5.0, 2.4, 0.05), (s * 4.5, 1.6, 0.025), brick, tone=side_dark)
        else:
            f.box("Deco_Brick", (f.length, 2.4, 0.05), (0, 1.6, 0.025), brick, tone=side_dark)
        f.box("Deco_BrickCap", (f.length + 0.04, 0.1, 0.1), (0, 2.85, 0.05), c["concrete"])
        n = int(f.length / 2.0)
        for i in range(1, n):
            f.box("Deco_PanelSeam", (0.05, H - 3.0, 0.03), (-f.length / 2 + i * f.length / n, 2.9 + (H - 2.9) / 2, 0.015), wall[1])
    # high band windows (old spots), a fire exit on the right
    for x in (-4.5, -1.5, 1.5, 4.5):
        window(bk, x, 5.6, 2.2, 1.0, c, sill=False, boarded=(x == 1.5))
    window(lf, 0, 5.6, 2.2, 1.0, c, sill=False)
    window(rt, 0, 5.6, 2.2, 1.0, c, sill=False)
    for x in (-4.5, 4.5):
        window(fr, x, 5.6, 2.2, 1.0, c, sill=False)
    rt.box("Deco_ExitDoor", (1.1, 2.1, 0.06), (2.6, 1.05, 0.03), C("gym_green", "#3E6A4A"))
    rt.box("Deco_ExitSign", (0.4, 0.2, 0.05), (2.6, 2.35, 0.04), C("Glow_green", "#5FBF6A"))
    box("Deco_ExitStep", (0.9, SILL, 1.4), (W / 2 + 0.45, SILL / 2, 2.6), [c["concrete"]], r, bevel=0.02)
    # entrance canopy, emblem (ball) over it, letters
    fr.box("Deco_Canopy", (5.0, 0.2, 1.3), (0, 2.85, 0.65), [c["steel"], c["steel_d"]], bevel=0.02, tone=under_dark)
    cyl("Deco_Emblem", 0.75, 0.06, (0, 4.6, D / 2 + 0.03), C("gym_ball", "#C8703A"), r, verts=12, rot=(90, 0, 0))
    fr.box("Deco_EmblemLine", (1.5, 0.06, 0.04), (0, 4.6, 0.07), c["iron"])
    fr.box("Deco_EmblemLine", (0.06, 1.5, 0.04), (0, 4.6, 0.07), c["iron"])
    for s in (-1, 1):
        fr.box("Deco_EmblemLine", (0.05, 1.1, 0.04), (s * 0.4, 4.6, 0.07), c["iron"], roll=-s * 18)
    lettering(fr, "HALLE", -1.45, 3.3, 0.42, 0.42, 0.16, C("gym_letter", "#3F5D7A"), o=0.05)
    # wear
    graffiti(lf, 1.0, 1.5, 2.8, 1.2, c, seed=11)
    graffiti(fr, -4.5, 1.4, 2.0, 0.9, c, seed=12)
    crack(bk, -3.0, 4.8, 1.6, c, seed=10)
    streak(rt, -2.5, H - 0.2, 2.6, c["rust"])
    moss(bk, 3.0, 3.0, c)
    for f, a in ((fr, -W / 2 + 0.3), (fr, W / 2 - 0.3), (bk, -W / 2 + 0.3), (bk, W / 2 - 0.3)):
        downpipe(f, a, H, c)
    # low metal roof with standing seams, ridge vent, rust and moss
    tin = [C("gym_roof", "#58605E"), C("gym_roof_d", "#454B4A"), C("gym_roof_l", "#6E7673")]
    yt = gable_roof(r, W, D, H, RH, tin, c, wall, over=0.3, rib=tin[2], nrib=14, barge=c["steel_d"])
    box("Deco_Roof_RidgeVent", (W * 0.6, 0.25, 0.6), (0, H + RH + 0.3, 0), [c["steel"], c["steel_d"]], r, bevel=0.02, tone=side_dark)
    roof_patch(r, yt, 1, -3.5, 1.5, 4.0, 2.2, c["rust"], name="Deco_Roof_Rust")
    roof_patch(r, yt, -1, 3.0, 2.0, 4.6, 1.8, c["moss"])
    roof_patch(r, yt, 1, 4.5, 3.0, 4.6, 1.4, c["moss_d"])
    # inside: the court (lines, hoop, mats, bench), changing room and store at the side (kit2/rooms.py)
    plan = interior.build(r, "Gym", "#B9A88A", "#5A6068")
    hall = plan.rooms[0]
    hx, hw = (hall.x0 + hall.x1) / 2, hall.x1 - hall.x0
    box("Deco_Floorlines", (hw - 0.8, 0.02, 0.1), (hx, 0.11, 0), c["white"], r, bevel=0)
    box("Deco_Floorlines", (0.1, 0.02, D - 1.0), (hx, 0.11, 0), c["white"], r, bevel=0)
    cyl("Deco_FloorCircle", 1.2, 0.02, (hx, 0.11, 0), C("gym_line_r", "#A8453A"), r, verts=12, caps=False)
    box("Deco_Hoop", (1.2, 0.9, 0.08), (hx, 3.2, -D / 2 + 0.4), c["white"], r, bevel=0.01)
    cyl("Deco_HoopRing", 0.24, 0.04, (hx, 2.95, -D / 2 + 0.75), C("gym_ball", "#C8703A"), r, verts=10, caps=False)
    for x in (-3.9, -1.7):
        kit.piece(r, "Deco_Mat", (2.0, 0.12, 1.0), (x, 0.17, -3.5), "#3F6A93")
    x, z, sx, sz, h = hall.fixed[0]
    kit.piece(r, "Bench", (sx, h, sz), (x, h / 2, z), "#8A6440", solid=True)
    # the stand for the spectators: three steps along the wall
    x, z, sx, sz, h = hall.fixed[1]
    for k in range(3):
        d = sx * (3 - k) / 3
        box("Room_Stand", (d, h / 3 - 0.02, sz), (x - sx / 2 + d / 2, h / 3 * (k + 0.5), z), C("stand" + str(k % 2), ("#8A6440", "#6E5038")[k % 2]), r, bevel=0)
    kit.col("Stand", (sx, h, sz), (x, h / 2, z), r)
    for k in range(2):
        cyl("Deco_Ball", 0.13, 0.24, (-2.0 + k * 0.4, 0.22, 3.2), C("gym_ball", "#C8703A"), r, verts=8)
    return r


# ================================================================ Villa

def villa(name, W, D):
    c = P()
    H, RH = 3.4, 2.0
    r = lp.empty(name)
    wall = [C("villa_wall", "#E2DDD2"), C("villa_wall_d", "#C4BEB0")]
    dark = C("villa_trim", "#3F4548")
    stone_l = C("villa_stone", "#B5AE9E")
    big = W > 12
    shell(r, W, D, H, wall, 2.0, c, plinth=[c["stone_l"], c["stone"]], ph=0.55, frame=dark, step=False)
    fr, bk, lf, rt = (Face(r, s, W, D) for s in ("front", "back", "left", "right"))
    # corner quoins and cornice band on every side
    for f in (fr, bk):
        for s in (-1, 1):
            for k in range(5):
                wq = 0.5 if k % 2 == 0 else 0.34
                f.box("Deco_Quoin", (wq, 0.3, 0.06), (s * (f.length / 2 - wq / 2 + 0.02), 0.85 + k * 0.52, 0.03), stone_l)
    for f in (fr, bk, lf, rt):
        f.box("Deco_Cornice", (f.length + 0.16, 0.18, 0.14), (0, H - 0.1, 0.07), wall[1])
    # windows (old spots) with pediments, dark shutters
    def villa_window(f, a, boarded=False, askew=False):
        window(f, a, 1.6, 1.4, 1.5, c, shut=dark, boarded=boarded, askew=askew)
        prism("Deco_Pediment", [(0, 0), (0, 0.34), (0.1, 0)], 0.9, f.p(a, 2.45, 0.0), stone_l, r,
              rot_y={"front": 0, "back": 180, "left": -90, "right": 90}[f.side])
    for x in (-W / 2 + 1.4, W / 2 - 1.4):
        villa_window(fr, x, boarded=big and x > 0)
        villa_window(bk, x)
    villa_window(lf, 0)
    villa_window(rt, 0, askew=True)
    # porch: steps, two columns (Pillar, old spots), roof slab with balustrade on top
    # the porch floor: three courses of flagstones, flat (see shell)
    for k in range(3):
        box("Deco_Step", (3.9 - k * 0.3, SILL - k * 0.01, 0.52), (0, SILL / 2 - k * 0.005, D / 2 + 0.26 + k * 0.52),
            [c["concrete"], c["concrete_d"]] if k % 2 else [c["concrete_d"], c["concrete"]], r, bevel=0, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    for s in (-1, 1):
        cyl("Pillar", 0.16, 2.75, (s * 1.6, 1.4, D / 2 + 1.0), wall, r, verts=8, tone=side_dark)
        box("Deco_PillarBase", (0.44, 0.2, 0.44), (s * 1.6, 0.1 + SILL, D / 2 + 1.0), stone_l, r, bevel=0.02)
        box("Deco_PillarCap", (0.44, 0.18, 0.44), (s * 1.6, 2.8, D / 2 + 1.0), stone_l, r, bevel=0.02)
        plant_pot(r, s * 2.2, D / 2 + 1.2, c, s=1.2, seed=5 + s, name="Deco_Urn")
    box("Deco_Roof_Porch", (4.0, 0.2, 1.6), (0, 2.95, D / 2 + 0.7), [dark, C("villa_trim_d", "#30353A")], r, bevel=0.02,
        tone=under_dark)
    for k in range(5):
        box("Deco_Roof_PorchBaluster", (0.08, 0.32, 0.08), (-1.6 + k * 0.8, 3.21, D / 2 + 1.42), wall[0], r, bevel=0)
    box("Deco_Roof_PorchRail", (4.0, 0.07, 0.12), (0, 3.4, D / 2 + 1.42), wall[0], r, bevel=0)
    # door leaf (dark, panelled) swung in, fanlight over the door
    fr.box("Deco_Fanlight", (1.6, 0.3, 0.07), (0, DOOR_H + 0.35, 0.04), c["glass"])
    fr.box("Deco_DoorLeaf", (0.9, DOOR_H - 0.1, 0.06), (-1.55, 1.1, 0.06), C("villa_door", "#5B3A26"))
    # wear: ivy, cracks, damp at the plinth
    blob("Deco_Ivy", (0.45, 1.5, 0.3), lf.p(D / 2 - 0.5, 1.6, 0.1), c["leaf"], r, seed=8, subdiv=1)
    crack(fr, -W / 2 + 2.6, 2.9, 1.2, c, seed=12)
    crack(rt, -D / 4, 2.4, 1.0, c, seed=13)
    rt.box("Deco_Damp", (D * 0.6, 0.35, 0.02), (0.5, 0.75, 0.01), wall[1])
    downpipe(fr, W / 2 - 0.2, H, c, dark)
    downpipe(bk, -W / 2 + 0.2, H, c, dark)
    # dark slate roof, chimney (old spot)
    slate = [C("villa_roof", "#3F4548"), C("villa_roof_d", "#30353A"), C("villa_roof_l", "#50575A")]
    yt = gable_roof(r, W, D, H, RH, slate, c, wall, over=0.6, rows=3, barge=wall[1])
    roof_patch(r, yt, 1, W * 0.2, 1.4, 2.6, 1.4, c["moss"])
    roof_patch(r, yt, -1, -W * 0.15, 2.0, 3.6, 1.6, c["moss_d"])
    chimney(r, -W * 0.3, H + 1.0, -D * 0.2, c, brick=[C("villa_chim", "#8B8378"), C("villa_chim_d", "#6E675F")])
    # inside: the rooms of a home (kit2/rooms.py)
    interior.build(r, name, "#CFC8B8", "#3F4548")
    if big:
        # boss villa: winter garden glass on the right (old), sandbags at the porch
        box("Deco_Glass", (0.06, 2.0, 3.0), (W / 2 + 0.04, 1.2, -1.5), c["glass_l"], r, bevel=0)
        for k in range(4):
            box("Deco_GlassFrame", (0.1, 2.1, 0.08), (W / 2 + 0.06, 1.2, -3.0 + k * 1.0), dark, r, bevel=0)
        sand = [C("sandbag", "#A89A72"), C("sandbag_d", "#8A7C58")]
        for s in (-1, 1):
            for k in range(3):
                box("Deco_Sandbag", (0.7, 0.28, 0.4), (s * (3.0 + k * 0.68), 0.14, D / 2 + 0.5), sand, r, bevel=0,
                    tone=lambda f: 1 if f.normal.y < 0.3 else 0)
            for k in range(2):
                box("Deco_Sandbag", (0.7, 0.28, 0.4), (s * (3.34 + k * 0.68), 0.42, D / 2 + 0.5), sand, r, bevel=0,
                    tone=lambda f: 1 if f.normal.y < 0.3 else 0)
        graffiti(lf, -1.5, 1.2, 2.4, 1.0, c, seed=21)
    return r


# ================================================================ Water tower

def water_tower():
    c = P()
    r = lp.empty("WaterTower")
    steel = [C("tower_steel", "#6E7378"), C("tower_steel_d", "#55595D")]
    tank = [C("tower_tank", "#8E9A8C"), C("tower_tank_d", "#748072")]
    band = C("tower_band", "#5E6466")
    rust, rust_d = c["rust"], c["rust_d"]
    # footings and slightly splayed legs (old spots)
    for x in (-2.2, 2.2):
        for z in (-2.2, 2.2):
            box("Deco_Footing", (0.8, 0.4, 0.8), (x * 1.04, 0.2, z * 1.04), [c["concrete"], c["concrete_d"]], r, bevel=0.03,
                tone=lambda f: 1 if f.normal.y < 0.5 else 0)
            seg("Leg", (x * 1.04, 0.3, z * 1.04), (x * 0.95, 9.05, z * 0.95), 0.32, 0.32, steel, r)
    # horizontal struts and X bracing on every side, two bays
    for y0, y1 in ((0.6, 4.6), (4.6, 8.6)):
        for s in (-1, 1):
            k0, k1 = 1.04 - (0.09 * y0 / 9.0), 1.04 - (0.09 * y1 / 9.0)
            a0, a1 = 2.2 * k0, 2.2 * k1
            seg("Deco_Brace", (-a1, y1, s * a1), (a1, y1, s * a1), 0.12, 0.12, steel[0], r)
            seg("Deco_Brace", (s * a1, y1, -a1), (s * a1, y1, a1), 0.12, 0.12, steel[0], r)
            seg("Deco_Brace", (-a0, y0, s * a0), (a1, y1, s * a1), 0.06, 0.06, steel[1], r)
            seg("Deco_Brace", (a0, y0, s * a0), (-a1, y1, s * a1), 0.06, 0.06, steel[1], r)
            seg("Deco_Brace", (s * a0, y0, -a0), (s * a1, y1, a1), 0.06, 0.06, steel[1], r)
            seg("Deco_Brace", (s * a0, y0, a0), (s * a1, y1, -a1), 0.06, 0.06, steel[1], r)
    # riser pipe in the middle
    cyl("Deco_Riser", 0.25, 9.0, (0, 4.5, 0), steel[1], r, verts=8)
    # tank: panels in two tones, bands, shallow bottom cone, painted name band
    n = 16
    cyl("Deco_Band", 2.85, 0.3, (0, 9.4, 0), rust, r, verts=n, caps=False)
    cyl("Deco_TankBottom", 2.8, 0.5, (0, 8.95, 0), tank[1:], r, verts=n, r2=2.8, caps=True)
    cyl("Tank", 2.8, 4.0, (0, 11.0, 0), tank, r, verts=n, tone=lambda f: (f.index % 2) if abs(f.normal.y) < 0.5 else 0)
    for y in (10.2, 12.0, 12.95):
        cyl("Deco_TankRing", 2.84, 0.1, (0, y, 0), band, r, verts=n, caps=False)
    cyl("Deco_NameBand", 2.83, 0.6, (0, 11.1, 0), c["white"], r, verts=n, caps=False)
    for k in range(7):
        a = math.radians(-60 + k * 20)
        box("Deco_NameLetter", (0.3, 0.36, 0.04), (2.86 * math.sin(a), 11.1, 2.86 * math.cos(a)), C("tower_letter", "#3A4A5A"), r,
            bevel=0, rot_y=math.degrees(a))
    rng = random.Random(4)
    for i in range(9):
        a = rng.uniform(0, 360)
        top = rng.choice((10.15, 11.95, 12.9))
        ln = rng.uniform(0.7, 1.6)
        t = math.radians(a)
        box("Deco_Rust", (rng.uniform(0.16, 0.3), ln, 0.02), (2.85 * math.sin(t), top - ln / 2, 2.85 * math.cos(t)),
            rust if i % 2 else rust_d, r, bevel=0, rot=(0, a, 180), taper=0.35)
    # catwalk ring with railing at the tank foot
    cyl("Deco_Catwalk", 3.12, 0.1, (0, 9.05, 0), [C("tower_grate", "#4E5458")], r, verts=n)
    for i in range(12):
        a = math.radians(i * 30 + 15)
        box("Deco_RailPost", (0.05, 0.95, 0.05), (3.05 * math.sin(a), 9.55, 3.05 * math.cos(a)), steel[1], r, bevel=0)
    cyl("Deco_Rail", 3.07, 0.05, (0, 10.0, 0), steel[1], r, verts=n, caps=False)
    cyl("Deco_Rail", 3.07, 0.04, (0, 9.55, 0), steel[1], r, verts=n, caps=False)
    # conical roof (old size) with seams, finial, hatch and moss
    cyl("Deco_Roof", 3.0, 1.4, (0, 13.7, 0), [C("tower_roof", "#55504A"), C("tower_roof_d", "#45403B")], r, verts=n, r2=0.3,
        tone=lambda f: f.index % 2)
    cyl("Deco_Roof_Rim", 3.02, 0.1, (0, 13.05, 0), band, r, verts=n, caps=False)
    cyl("Deco_Roof_Finial", 0.32, 0.25, (0, 14.5, 0), band, r, verts=8)
    cyl("Deco_Roof_FinialTip", 0.08, 0.35, (0, 14.8, 0), steel[1], r, verts=6, r2=0.0)
    box("Deco_Roof_Hatch", (0.7, 0.08, 0.55), (0, 13.75, 1.45), steel[1], r, bevel=0.01, rot=(25, 0, 0))
    box("Deco_Roof_Moss", (1.0, 0.04, 0.7), (-1.3, 13.6, -1.0), c["moss"], r, bevel=0, rot=(25, -130, 0))
    # ladder with rungs from the ground to the catwalk (old spot) and on to the roof
    for x in (-0.22, 0.22):
        box("Ladder", (0.06, 9.0, 0.06), (x, 4.5, 2.45), steel[1], r, bevel=0)
        box("Deco_LadderTop", (0.05, 4.0, 0.05), (x, 11.1, 2.92), steel[1], r, bevel=0)
    for k in range(22):
        box("Deco_LadderRung", (0.44, 0.04, 0.04), (0, 0.4 + k * 0.4, 2.45), steel[1], r, bevel=0)
    for k in range(9):
        box("Deco_LadderRung", (0.44, 0.04, 0.04), (0, 9.4 + k * 0.4, 2.92), steel[1], r, bevel=0)
    for y in (3.0, 5.0, 7.0):
        seg("Deco_LadderHoop", (-0.22, y, 2.45), (0, y, 3.0), 0.04, 0.04, steel[1], r)
        seg("Deco_LadderHoop", (0.22, y, 2.45), (0, y, 3.0), 0.04, 0.04, steel[1], r)
    # puddle and weeds under the tank
    patch("Deco_Puddle", 1.0, (0.6, 0.0, -0.4), c["puddle"], r, seed=3, h=0.012)
    for k, (x, z) in enumerate(((-2.4, 1.8), (2.5, -2.0), (1.9, 2.5))):
        blob("Deco_Weed", (0.32, 0.22, 0.32), (x, 0.24, z), c["leaf"], r, seed=30 + k, subdiv=1, squash_below=-0.4)
    col("Legs", (4.8, 9.0, 4.8), (0, 4.5, 0), r)
    return r


PROPS = {
    "gas_station": gas_station, "bus_shelter": bus_shelter, "barn": barn, "church": church, "pub": pub,
    "bakery": bakery, "pavilion": pavilion, "supermarket": supermarket, "school": school, "gym": gym,
    "villa": villa, "water_tower": water_tower,
}
# the furnished ones cost more; each stays one renderer for its rooms
BUDGET = {
    "gas_station": 5500, "bus_shelter": 3000, "barn": 3000, "church": 4000, "pub": 5500, "bakery": 5500,
    "pavilion": 3000, "supermarket": 13500, "school": 9600, "gym": 5500, "villa": 5500, "water_tower": 3000,
    "GasStation": 5500, "BusShelter": 3000, "Barn": 3000, "Church": 4000, "Pub": 5500, "Bakery": 5500,
    "Pavilion": 3000, "Supermarket": 13500, "School": 9600, "Gym": 5500, "Villa": 5500, "VillaLarge": 7200,
    "WaterTower": 3000,
}
