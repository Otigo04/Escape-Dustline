"""kit2 family "landmarks": Windmill, Silo, Watchtower for Valeria (make_valeria_kit).

Same root names, footprints, heights and special children as the old builders:
- Windmill: Deco_Roof (cap), Anim_Rotor (empty at the old pivot, turns around its local Blender y = Unity +z in
  ValeriaLife, sails in the Unity x/y plane), COL_Tower.
- Silo: Deco_Roof, COL_Body.
- Watchtower: Deco_Roof, Deco_RoofPost (4x), Light (empty at the old spot), COL_Leg (4x).
Coordinates are Unity (x right, y up, z front), see kit2/bev.py.
"""
import math
import random

import lp
from make_suburbs_kit import U, col
from kit2.bev import mat, box, cyl, blob, patch, seg, grp


def C(key, hex_value):
    return mat("lm_" + key, hex_value)


def _down_dark(f):
    return 1 if f.normal.y < -0.5 else 0


# ================================================================ Windmill

T_R0, T_R1, T_H = 2.3, 1.6, 8.0          # tower vertex radius bottom/top, height (as before)
APO = math.cos(math.radians(22.5))       # octagon: face distance / vertex radius
TILT = math.degrees(math.atan((T_R0 - T_R1) * APO / T_H))


def _tower_face(yaw, y, out=0.0):
    """Point on the tower face at yaw (0 = front +z) and height y, pushed out by `out`; rotation of that face."""
    a = (T_R0 - (T_R0 - T_R1) * y / T_H) * APO + out
    t = math.radians(yaw)
    return (a * math.sin(t), y, a * math.cos(t)), (-TILT, yaw, 0)


def _on_tower(name, size, yaw, y, out, m, parent, bevel=0.0, roll=0.0, along=0.0):
    c, r = _tower_face(yaw, y, out + size[2] / 2)
    t = math.radians(yaw)
    c = (c[0] + along * math.cos(t), c[1], c[2] - along * math.sin(t))
    return box(name, size, c, m, parent, bevel=bevel, rot=(r[0], r[1], roll))


def windmill():
    r = lp.empty("Windmill")
    stone = [C("mill_stone", "#ADA493"), C("mill_stone_d", "#8C8475")]
    stone_l = C("mill_stone_l", "#C4BCA9")
    stone_k = C("mill_stone_k", "#7C7466")
    moss = C("mill_moss", "#5D6B35")
    wood = C("mill_wood", "#7A5B3E")
    wood_d = C("mill_wood_d", "#4A3424")
    wood_l = C("mill_wood_l", "#9C7A52")
    shingle = [C("mill_cap", "#5E4B3B"), C("mill_cap_d", "#45372B")]
    shingle_l = C("mill_cap_l", "#76604B")
    glass = C("mill_glass", "#2E3A44")
    iron = C("mill_iron", "#3A3A3C")

    # ---- tower: plinth, tapered stone body with courses, loose and darker blocks, moss
    cyl("Plinth", T_R0 + 0.16, 0.5, (0, 0.25, 0), [C("mill_plinth", "#7E776A"), C("mill_plinth_d", "#66605A")], r,
        verts=8, r2=T_R0 + 0.06, bevel=0.03, rot_y=22.5, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    cyl("Tower", T_R0, T_H, (0, T_H / 2, 0), stone, r, verts=8, r2=T_R1, rot_y=22.5,
        tone=lambda f: 1 if (f.normal.x > 0.3 and f.normal.z < 0.4) or f.normal.z < -0.5 else 0)
    for y in (2.6, 5.3):
        rr = T_R0 - (T_R0 - T_R1) * y / T_H
        cyl("Course", rr + 0.06, 0.16, (0, y, 0), stone_k, r, verts=8, r2=rr + 0.05, rot_y=22.5, caps=False)
    rng = random.Random(7)
    for i in range(18):
        yaw = rng.choice((-135, -90, -45, 0, 45, 90, 135, 180))
        y = rng.uniform(0.8, 7.3)
        along = rng.uniform(-0.55, 0.55)
        if yaw == 0 and abs(along) < 0.55 and (y < 2.4 or 3.0 < y < 4.1 or 5.5 < y < 6.6):
            continue                                   # keep door and windows clear
        c, rot = _tower_face(yaw, y, 0.03)
        t = math.radians(yaw)
        c = (c[0] + along * math.cos(t), c[1], c[2] - along * math.sin(t))
        box("Stone", (rng.uniform(0.35, 0.6), rng.uniform(0.2, 0.3), 0.08), c, stone_l if i % 3 else stone_k, r,
            bevel=0, rot=rot)
    # damp foot and moss on the shady side
    for yaw in (-135, 180, 135):
        _on_tower("Damp", (1.6, 0.5, 0.03), yaw, 0.75, 0.0, stone_k, r)
        _on_tower("Moss", (1.2, 0.18, 0.06), yaw, 0.55, 0.0, moss, r)
    blob("Moss_Clump", (0.5, 0.22, 0.35), (-1.7, 0.2, -1.4), [moss, C("mill_moss_l", "#6F7E40"), C("mill_moss_l2", "#83924C")],
         r, seed=4, subdiv=1, squash_below=-0.2)

    # ---- door with plank leaf, frame, lintel and step (front face)
    _on_tower("Door_Frame", (1.4, 2.3, 0.08), 0, 1.15, 0.0, wood_d, r)
    _on_tower("Deco_Door", (1.1, 2.0, 0.1), 0, 1.0, 0.02, [wood, wood_d], r, bevel=0.01)
    for k in (-1, 0, 1):
        _on_tower("Door_Plank", (0.05, 1.9, 0.03), 0, 1.0, 0.11, wood_d, r, along=k * 0.3)
    for y in (0.45, 1.55):
        _on_tower("Door_Brace", (0.95, 0.1, 0.04), 0, y, 0.12, wood_d, r)
    _on_tower("Door_Hinge", (0.4, 0.06, 0.03), 0, 1.7, 0.15, iron, r)
    _on_tower("Lintel", (1.6, 0.3, 0.14), 0, 2.4, 0.0, stone_l, r, bevel=0.02)
    box("Step", (1.6, 0.2, 0.6), (0, 0.1, T_R0 * APO + 0.32), C("mill_step", "#9C978C"), r, bevel=0.02)
    box("Step_Sack", (0.45, 0.5, 0.35), (1.0, 0.25, T_R0 * APO + 0.25), [C("mill_sack", "#B8A47C"), C("mill_sack_d", "#9A8762")],
        r, bevel=0.06, rot_y=20, taper=0.8, tone=_down_dark)
    box("Step_Sack", (0.4, 0.42, 0.32), (1.35, 0.21, T_R0 * APO - 0.1), [C("mill_sack", "#B8A47C"), C("mill_sack_d", "#9A8762")],
        r, bevel=0.06, rot_y=-15, taper=0.8, tone=_down_dark)

    # ---- windows: front (old spots) and sides, with frames, sills and shutters
    for yaw, y in ((0, 3.5), (0, 6.0), (90, 4.6), (-90, 4.6), (180, 3.2)):
        _on_tower("Deco_WindowFrame", (0.78, 0.98, 0.05), yaw, y, 0.0, wood_d, r)
        _on_tower("Deco_Window", (0.6, 0.8, 0.1), yaw, y, 0.0, glass, r)
        _on_tower("Sill", (0.85, 0.08, 0.16), yaw, y - 0.5, 0.0, stone_l, r)
        _on_tower("Mullion", (0.05, 0.8, 0.11), yaw, y, 0.0, wood_d, r)
        if yaw != 0:
            _on_tower("Shutter", (0.32, 0.82, 0.04), yaw, y, 0.0, wood_l, r, along=-0.58)
    # one shutter hanging loose on the right side
    c, rot = _tower_face(90, 4.5, 0.08)
    box("Shutter_Loose", (0.32, 0.82, 0.04), (c[0], c[1], c[2] + 0.5), wood_l, r, rot=(rot[0], rot[1], 14))

    # ---- timber gallery ring under the cap, cap with shingle rows, rim and finial
    cyl("Cap_Curb", 1.9, 0.3, (0, 8.1, 0), wood_d, r, verts=8, rot_y=22.5, bevel=0.02)
    cyl("Deco_Roof", 1.9, 2.2, (0, 9.1, 0), shingle, r, verts=8, r2=0.2, rot_y=22.5,
        tone=lambda f: 1 if f.normal.z < -0.2 or f.normal.x > 0.6 else 0)
    for k, (y0, h) in enumerate(((8.45, 0.25), (8.95, 0.25), (9.45, 0.25))):
        ra = 1.9 - (1.9 - 0.2) * (y0 - 8.0) / 2.2 + 0.06
        rb = 1.9 - (1.9 - 0.2) * (y0 + h - 8.0) / 2.2 + 0.03
        cyl("Deco_RoofRow", ra, h, (0, y0 + h / 2, 0), shingle_l if k % 2 else shingle[1], r, verts=8, r2=rb, rot_y=22.5, caps=False)
    cyl("Deco_RoofRim", 1.98, 0.12, (0, 8.04, 0), wood_l, r, verts=8, rot_y=22.5)
    cyl("Deco_RoofFinial", 0.12, 0.45, (0, 10.3, 0), iron, r, verts=6, r2=0.03)
    box("Deco_RoofPatch", (0.6, 0.5, 0.04), (-0.75, 8.85, -0.75), C("mill_patch", "#8A6C4E"), r,
        rot=(37, -135, 0), bevel=0)
    # tail pole at the back (turns the cap into the wind) with brace and winch wheel
    seg("TailPole", (0, 8.3, -1.4), (0, 2.7, -2.05), 0.18, 0.18, wood, r, bevel=0.02)
    seg("TailBrace", (0, 8.0, -1.2), (0, 4.4, -1.8), 0.1, 0.1, wood_d, r)
    cyl("TailWheel", 0.42, 0.1, (0, 2.8, -2.1), wood_d, r, verts=8, rot=(0, 0, 90))
    for a in (0, 60, 120):
        box("TailSpoke", (0.06, 0.8, 0.06), (0, 2.8, -2.1), wood_l, r, rot=(a, 0, 0), bevel=0)
    # wind shaft sticking out of the cap under the rotor
    cyl("Shaft_Bearing", 0.32, 0.35, (0, 7.6, 1.85), iron, r, verts=8, rot=(90, 0, 0))

    # ---- rotor: same pivot (empty, no rotation) as before; sails lie in the Unity x/y plane
    hub = lp.empty("Anim_Rotor", U(0, 7.6, 2.4), parent=r)
    cyl("Hub", 0.35, 0.5, (0, 0, 0), [wood_d, iron], hub, verts=8, rot=(90, 0, 0), bevel=0.02,
        tone=lambda f: 1 if abs(f.normal.z) > 0.5 else 0)
    cyl("Shaft", 0.2, 0.7, (0, 0, -0.5), iron, hub, verts=8, rot=(90, 0, 0))
    cyl("Hub_Cap", 0.24, 0.22, (0, 0, 0.34), iron, hub, verts=8, r2=0.1, rot=(90, 0, 0))
    cloth = [C("mill_sail", "#DDD3BE"), C("mill_sail_d", "#C2B595")]
    patchm = C("mill_sail_p", "#A8946E")
    s0, s1, wdt = 1.0, 4.6, 1.25
    for i, A in enumerate((45, 135, 225, 315)):
        a = math.radians(A)
        d = (math.cos(a), math.sin(a))
        p = (math.sin(a), -math.cos(a))

        def at(s, o, z):
            return (d[0] * s + p[0] * o, d[1] * s + p[1] * o, z)
        if i < 2:   # two long stocks through the hub
            box("Stock", (9.5, 0.2, 0.18), (0, 0, 0.02), [wood, wood_d], hub, bevel=0.02, rot=(0, 0, A),
                tone=lambda f: 1 if f.normal.y < -0.3 else 0)
        mid = (s0 + s1) / 2
        L = s1 - s0
        box("Sail_Rail", (L, 0.08, 0.08), at(mid, wdt, 0.16), wood_l, hub, rot=(0, 0, A), bevel=0)
        box("Sail_Lead", (L, 0.28, 0.04), at(mid, -0.22, 0.12), wood, hub, rot=(0, 0, A), bevel=0)
        for k in range(7):
            s = s0 + 0.1 + k * (L - 0.2) / 6
            box("Sail_Bar", (0.06, wdt, 0.06), at(s, wdt / 2, 0.16), wood_l, hub, rot=(0, 0, A), bevel=0)
        # cloth: full on two sails, reefed on one, torn on one
        if i in (0, 2):
            box("Sail", (L - 0.15, wdt - 0.12, 0.03), at(mid, wdt / 2, 0.1), cloth[i // 2], hub, rot=(0, 0, A), bevel=0)
            box("Sail_Patch", (0.6, 0.45, 0.035), at(mid + 0.7 * (1 if i else -1), wdt * 0.6, 0.1), patchm, hub, rot=(0, 0, A + 6), bevel=0)
        elif i == 1:
            box("Sail", (L - 0.15, 0.38, 0.05), at(mid, 0.25, 0.1), cloth[1], hub, rot=(0, 0, A), bevel=0)
            box("Sail_Reef", (L - 0.4, 0.14, 0.12), at(mid, 0.48, 0.1), cloth[0], hub, rot=(0, 0, A), bevel=0.02)
        else:
            box("Sail", (1.6, wdt - 0.12, 0.03), at(s0 + 0.9, wdt / 2, 0.1), cloth[0], hub, rot=(0, 0, A), bevel=0)
            box("Sail_Torn", (1.1, 0.55, 0.03), at(s0 + 2.25, wdt * 0.32, 0.1), cloth[1], hub, rot=(0, 0, A - 12), bevel=0)

    col("Tower", (4.0, 9.0, 4.0), (0, 4.5, 0), r)
    return r


# ================================================================ Silo

S_R, S_H = 2.2, 9.0


def silo():
    r = lp.empty("Silo")
    metal = [C("silo_metal", "#A3A9A8"), C("silo_metal_d", "#868C8C")]
    metal_l = C("silo_metal_l", "#BCC1BE")
    roofm = [C("silo_roof", "#848A89"), C("silo_roof_d", "#6C7272")]
    band = C("silo_band", "#5E6466")
    rust = C("silo_rust", "#8A5232")
    rust_d = C("silo_rust_d", "#6A3C26")
    concrete = [C("silo_conc", "#9C978C"), C("silo_conc_d", "#7E796F")]
    steel = C("silo_steel", "#4E5458")
    weed = [C("silo_weed_d", "#3E5527"), C("silo_weed", "#56732F"), C("silo_weed_l", "#7A9542")]

    # ---- concrete ring foundation
    cyl("Foundation", S_R + 0.15, 0.3, (0, 0.15, 0), concrete, r, verts=16, bevel=0.03,
        tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    # ---- corrugated body: alternating light/dark faces read as corrugation at this camera
    n = 28
    cyl("Body", S_R, S_H - 0.3, (0, 0.3 + (S_H - 0.3) / 2, 0), metal, r, verts=n,
        tone=lambda f: (f.index % 2) if abs(f.normal.y) < 0.5 else 0)
    # stiffening bands (old Deco_Ring heights) plus base and top band
    for y in (0.45, 2.0, 4.5, 7.0, 8.85):
        cyl("Deco_Ring", S_R + 0.06, 0.14, (0, y, 0), band, r, verts=n, caps=False)
    # rust bottom skirt
    cyl("Rust_Skirt", S_R + 0.02, 0.5, (0, 0.6, 0), [rust_d, rust], r, verts=n, caps=False,
        tone=lambda f: f.index % 2)
    # rust streaks running down from the bands and seams, replaced panels, a dent
    rng = random.Random(3)
    for i in range(14):
        yaw = rng.uniform(-180, 180)
        top = rng.choice((2.0, 4.5, 7.0, 8.85))
        ln = rng.uniform(0.9, 2.0)
        t = math.radians(yaw)
        rr = S_R + 0.04
        box("Rust_Streak", (rng.uniform(0.14, 0.26), ln, 0.02), (rr * math.sin(t), top - 0.07 - ln / 2, rr * math.cos(t)),
            rust if i % 3 else rust_d, r, bevel=0, rot=(0, yaw, 180), taper=0.35)
    for yaw, y, w, h in ((60, 3.2, 1.0, 1.3), (-110, 5.8, 1.2, 1.0), (160, 2.6, 0.9, 1.1)):
        t = math.radians(yaw)
        rr = S_R + 0.03
        box("Panel_New", (w, h, 0.03), (rr * math.sin(t), y, rr * math.cos(t)), metal_l, r, bevel=0, rot_y=yaw)
    t = math.radians(-35)
    box("Dent", (0.7, 0.5, 0.02), ((S_R + 0.015) * math.sin(t), 1.3, (S_R + 0.015) * math.cos(t)), metal[1], r,
        bevel=0, rot=(0, -35, 18))

    # ---- conical roof (old size) with ribs, rim, vent and roof hatch
    cyl("Deco_Roof", 2.3, 1.4, (0, 9.7, 0), roofm, r, verts=n // 2, r2=0.25,
        tone=lambda f: f.index % 2)
    cyl("Deco_RoofRim", 2.34, 0.12, (0, 9.03, 0), band, r, verts=n // 2, caps=False)
    cyl("Deco_RoofVent", 0.3, 0.45, (0, 10.6, 0), steel, r, verts=8)
    cyl("Deco_RoofVentCap", 0.45, 0.25, (0, 10.9, 0), roofm[0], r, verts=8, r2=0.05)
    box("Deco_RoofHatch", (0.7, 0.08, 0.6), (0, 9.55, 1.45), steel, r, rot=(32, 0, 0), bevel=0.01)
    box("Deco_RoofRust", (0.9, 0.04, 0.7), (-1.2, 9.5, -0.9), rust, r, rot=(32, -125, 0), bevel=0)
    # top landing rail on the front
    for x in (-0.55, 0.55):
        seg("Deco_RoofRail", (x, 9.05, 2.28), (x, 9.9, 1.7), 0.05, 0.05, steel, r)

    # ---- ladder with safety hoops on the front (old position)
    lz = S_R + 0.18
    for x in (-0.25, 0.25):
        box("Ladder", (0.06, S_H + 0.2, 0.06), (x, (S_H + 0.2) / 2, lz), steel, r, bevel=0)
    for k in range(24):
        y = 0.4 + k * 0.37
        box("Ladder_Rung", (0.5, 0.04, 0.04), (0, y, lz), steel, r, bevel=0)
    for k in range(3):
        box("Ladder_Bracket", (0.6, 0.05, 0.2), (0, 1.5 + k * 3.0, S_R + 0.08), steel, r, bevel=0)
    for y in (3.0, 4.6, 6.2, 7.8):
        seg("Ladder_Hoop", (-0.25, y, lz), (-0.35, y, lz + 0.55), 0.04, 0.04, steel, r)
        seg("Ladder_Hoop", (0.25, y, lz), (0.35, y, lz + 0.55), 0.04, 0.04, steel, r)
        box("Ladder_Hoop", (0.74, 0.04, 0.04), (0, y, lz + 0.57), steel, r, bevel=0)
    for x in (-0.33, 0.33):
        box("Ladder_Cage", (0.04, 4.9, 0.04), (x, 5.4, lz + 0.52), steel, r, bevel=0)

    # ---- feed pipe (old chute corner): spout from the body down to a hopper on the ground
    yaw = 45
    t = math.radians(yaw)
    dx, dz = math.sin(t), math.cos(t)

    def P(rad, y):
        return (rad * dx, y, rad * dz)
    cyl("Chute_Collar", 0.3, 0.3, P(S_R + 0.1, 6.4), band, r, verts=8, rot=(90, yaw, 0))
    seg("Chute", P(S_R + 0.15, 6.4), P(2.8, 2.3), 0.38, 0.38, [metal[1]], r, bevel=0.03)
    seg("Chute_Spout", P(2.8, 2.45), P(2.85, 1.2), 0.32, 0.32, steel, r, bevel=0.02)
    seg("Chute_Strut", P(S_R + 0.05, 2.3), P(2.75, 3.0), 0.08, 0.08, steel, r)
    seg("Chute_Strut", P(2.75, 0.6), P(2.75, 2.4), 0.08, 0.08, steel, r)
    box("Chute_Rust", (0.4, 0.6, 0.04), P(2.6, 4.2), rust, r, bevel=0, rot=(0, yaw, 0))
    # wooden hopper/trough under the spout with spilled grain
    box("Hopper", (1.0, 0.55, 0.7), P(2.85, 0.28), [C("silo_wood", "#7A5B3E"), C("silo_wood_d", "#4A3424")], r,
        bevel=0.02, rot_y=yaw, tone=lambda f: 1 if f.normal.y < 0.5 else 0)
    box("Hopper_Grain", (0.86, 0.06, 0.56), P(2.85, 0.53), C("silo_grain", "#C9A85A"), r, bevel=0, rot_y=yaw)
    patch("Grain_Spill", 0.55, P(3.0, 0.0), C("silo_grain_d", "#B39248"), r, seed=5, h=0.03)
    # weeds around the foundation
    for k, (yaw2, s) in enumerate(((-150, 0.35), (120, 0.3), (-60, 0.28))):
        tt = math.radians(yaw2)
        blob("Weed", (s, s * 0.6, s), ((S_R + 0.25) * math.sin(tt), s * 0.6, (S_R + 0.25) * math.cos(tt)), weed, r,
             seed=20 + k, subdiv=1, squash_below=-0.4)

    col("Body", (4.4, 9.0, 4.4), (0, 4.5, 0), r)
    return r


# ================================================================ Watchtower

def watchtower():
    r = lp.empty("Watchtower")
    wood = [C("tw_wood", "#7A5B3E"), C("tw_wood_d", "#5C432D")]
    wood_l = C("tw_wood_l", "#9A7852")
    wood_g = C("tw_wood_g", "#8C826E")       # sun-bleached boards
    dark = C("tw_wood_dk", "#4A3424")
    stone = [C("tw_stone", "#8E877E"), C("tw_stone_d", "#6E675F")]
    tin = [C("tw_tin", "#77776F"), C("tw_tin_d", "#5A5A54")]
    tin_l = C("tw_tin_l", "#8E8E86")
    rust = C("tw_rust", "#7A4A32")
    iron = C("tw_iron", "#3A3A3C")
    sand = [C("tw_sand", "#A89670"), C("tw_sand_d", "#8A7A58")]
    sand_l = C("tw_sand_l", "#BCA982")
    moss = C("tw_moss", "#5D6B35")
    PY = 5.0
    RZ, RX = 1, -1

    def side_dark(f):
        return 1 if f.normal.y < -0.5 or f.normal.x > 0.5 else 0

    # ---- footings and slightly splayed legs
    for x in (-1, 1):
        for z in (-1, 1):
            box("Footing", (0.5, 0.25, 0.5), (x * 1.42, 0.12, z * 1.42), stone, r, bevel=0.03,
                tone=lambda f: 1 if f.normal.y < 0.5 else 0)
            seg("Leg", (x * 1.42, 0.2, z * 1.42), (x * 1.3, PY + 0.05, z * 1.3), 0.24, 0.24, wood[0], r, bevel=0.02)
    box("Footing_Moss", (0.52, 0.05, 0.3), (-1.42, 0.25, -1.5), moss, r, bevel=0)
    # ---- girts and cross bracing on all four sides, two tiers
    def lerp(a, b, t):
        return a + (b - a) * t

    def leg(x, z, y):    # point on a leg at height y
        t = (y - 0.2) / (PY - 0.15)
        return (x * lerp(1.42, 1.3, t), y, z * lerp(1.42, 1.3, t))
    tiers = ((0.5, 2.6), (2.6, 4.75))
    for sx, sz, ex, ez in ((-1, 1, 1, 1), (-1, -1, 1, -1), (-1, -1, -1, 1), (1, -1, 1, 1)):
        for y0, y1 in tiers:
            a, b = leg(sx, sz, y0), leg(ex, ez, y1)
            c, d = leg(sx, sz, y1), leg(ex, ez, y0)
            o = 0.15
            off = lambda p: (p[0] + (o if sx == ex == 1 else -o if sx == ex == -1 else 0),
                             p[1], p[2] + (o if sz == ez == 1 else -o if sz == ez == -1 else 0))
            seg("Brace", off(a), off(b), 0.16, 0.08, wood[1], r)
            seg("Brace", off(c), off(d), 0.16, 0.08, wood[1], r)
        a, b = leg(sx, sz, 2.6), leg(ex, ez, 2.6)
        seg("Girt", a, b, 0.14, 0.18, wood[0], r)
    # ---- platform: joists, planks with one missing and one loose, trapdoor
    for x in (-1.3, 1.3):
        box("Joist", (0.2, 0.24, 3.3), (x, PY - 0.02, 0), wood, r, bevel=0.02, tone=side_dark)
    for z in (-1.3, 1.3):
        box("Joist", (3.3, 0.2, 0.18), (0, PY - 0.02, z), wood, r, bevel=0.02, tone=side_dark)
    for k in range(8):
        z = -1.4 + k * 0.4
        if k == 2:
            continue                                     # missing plank
        mt = wood_g if k % 3 == 0 else (wood_l if k % 3 == 1 else wood[0])
        if k == 6:
            box("Plank", (2.0, 0.08, 0.36), (-0.6, PY + 0.14, z), mt, r, bevel=0.015)
            box("Trapdoor", (1.15, 0.09, 0.36), (1.0, PY + 0.14, z), dark, r, bevel=0.015)
            continue
        box("Plank", (3.2, 0.08, 0.36), (0, PY + 0.14, z), mt, r, bevel=0.015)
    box("Platform", (3.0, 0.08, 0.36), (0, PY + 0.06, -0.6), dark, r, bevel=0)   # old name, under the gap
    box("Plank_Loose", (1.6, 0.06, 0.32), (0.6, PY + 0.24, -0.62), wood_g, r, bevel=0.01, rot=(0, 18, 4))
    # ---- corner posts (old roof posts), rails and wind boards
    for x in (-1.5, 1.5):
        for z in (-1.5, 1.5):
            box("Deco_RoofPost", (0.14, 2.3, 0.14), (x, 6.35, z), wood[0], r, bevel=0.02)
    for s in (-1, 1):
        for y, h in ((6.15, 0.1), (5.7, 0.08)):
            box("Rail", (3.1, h, 0.08), (0, y, s * 1.55), wood_l, r, bevel=0)
            box("Rail", (0.08, h, 3.1), (s * 1.55, y, 0), wood_l, r, bevel=0)
    # wind boards on the back and left, one broken
    for k in range(3):
        box("Board", (3.0, 0.24, 0.04), (0, 5.42 + k * 0.27, -1.6), wood_g if k % 2 else wood[1], r, bevel=0)
    for k in range(3):
        if k == 1:
            box("Board_Broken", (1.2, 0.24, 0.04), (-1.6, 5.69, 0.8), wood_g, r, bevel=0.01, rot=(0, 90, -14))
            continue
        box("Board", (3.0, 0.24, 0.04), (-1.6, 5.42 + k * 0.27, 0), wood_g if k % 2 == 0 else wood[1], r, bevel=0,
            rot=(0, 90, 0))
    # ---- sandbags along the front and right rail
    rng = random.Random(11)
    bags = [(-1.0, 1.25, 0), (-0.35, 1.25, 0), (0.3, 1.25, 0), (0.95, 1.25, 0), (-0.65, 1.25, 1), (0.0, 1.25, 1),
            (0.65, 1.25, 1), (1.25, 0.5, 0), (1.25, -0.15, 0), (1.25, 0.18, 1)]
    for i, (x, z, row) in enumerate(bags):
        side = abs(x) > 1.2
        size = (0.3, 0.2, 0.6) if side else (0.6, 0.2, 0.3)
        box("Sandbag", size, (x, PY + 0.28 + row * 0.19, z), [sand_l if i % 3 == 0 else sand[0], sand[1]], r,
            bevel=0.05, rot_y=rng.uniform(-8, 8), tone=_down_dark)
    # ---- searchlight on the front-left corner
    sl = grp("Searchlight", r, center=(-1.1, PY + 0.2, 1.1), rot_y=-35)
    cyl("Searchlight_Post", 0.06, 0.9, (0, 0.45, 0), iron, sl, verts=6)
    box("Searchlight_Yoke", (0.6, 0.35, 0.06), (0, 0.95, 0), iron, sl, bevel=0.01)
    cyl("Searchlight_Body", 0.26, 0.55, (0, 1.05, 0.05), [C("tw_lamp", "#5F6A5A"), C("tw_lamp_d", "#465046")], sl,
        verts=10, r2=0.3, rot=(80, 0, 0), bevel=0.02, tone=lambda f: 1 if f.normal.y < 0 else 0)
    cyl("Searchlight_Lens", 0.25, 0.04, (0, 1.0, 0.33), C("tw_lens", "#F1E6C4"), sl, verts=10, rot=(80, 0, 0))
    # ---- hanging lantern at the old Light mark
    lp.empty("Light", U(0, 6.8, 0), parent=r)
    seg("Lantern_Wire", (0, 7.32, 0), (0, 7.0, 0), 0.02, 0.02, iron, r)
    box("Lantern", (0.18, 0.26, 0.18), (0, 6.86, 0), [C("tw_lantern", "#E8C878"), iron], r, bevel=0.02,
        tone=lambda f: 1 if abs(f.normal.y) > 0.5 else 0)
    # ---- roof: shallow tin pyramid with ribs, trim, rust patch and a lifted sheet
    box("Deco_RoofBeam", (3.3, 0.16, 0.16), (0, 7.4, 0), wood[1], r, bevel=0.01)
    box("Deco_RoofBeam", (0.16, 0.16, 3.3), (0, 7.4, 0), wood[1], r, bevel=0.01)
    hw = 1.8
    cyl("Deco_Roof", hw * math.sqrt(2), 0.55, (0, 7.75, 0), tin, r, verts=4, r2=0.12, rot_y=45, bevel=0.02,
        tone=lambda f: 1 if f.normal.z < -0.3 or f.normal.x > 0.3 or f.normal.y < -0.5 else 0)
    slope = math.degrees(math.atan2(0.55, hw))
    for s in (-1, 1):
        for k, ln, at in ((-0.6, 0.55, 0.7), (0.0, 0.98, 0.5), (0.6, 0.55, 0.7)):
            t = at * hw
            yy = 8.025 - 0.55 * t / hw + 0.03
            box("Deco_RoofRib", (0.05, 0.04, hw * ln), (k, yy, s * t), tin_l, r, bevel=0, rot=(RZ * s * slope, 0, 0))
            box("Deco_RoofRib", (hw * ln, 0.04, 0.05), (s * t, yy, k), tin_l, r, bevel=0, rot=(0, 0, RX * s * slope))
    box("Deco_RoofRust", (0.8, 0.03, 0.6), (0.7, 7.77, -0.9), rust, r, bevel=0, rot=(-slope, 0, 0))
    box("Deco_RoofSheet", (0.9, 0.04, 0.8), (-0.75, 7.8, 0.95), tin_l, r, bevel=0, rot=(slope - 8, 0, 6))
    box("Deco_RoofCap", (0.3, 0.1, 0.3), (0, 8.05, 0), iron, r, bevel=0.02)
    # ---- ladder on the front, slightly leaning, with a broken rung
    z0, z1 = 1.95, 1.62
    for x in (-0.25, 0.25):
        seg("Ladder", (x, 0.0, z0), (x, PY + 0.9, z1 - 0.05), 0.08, 0.1, dark, r)
    for k in range(13):
        y = 0.35 + k * 0.42
        z = lerp(z0, z1, y / (PY + 0.9))
        if k == 4:
            box("Ladder_Rung", (0.26, 0.05, 0.05), (-0.13, y, z), wood_l, r, bevel=0, rot=(0, 0, -20))
            continue
        box("Ladder_Rung", (0.5, 0.05, 0.05), (0, y, z), wood_l, r, bevel=0)
    # crate and a coil of rope on the platform
    box("Crate", (0.5, 0.4, 0.4), (-0.95, PY + 0.38, -0.95), [wood_l, wood[1]], r, bevel=0.02, rot_y=12, tone=side_dark)
    cyl("Rope", 0.22, 0.1, (0.9, PY + 0.24, -1.05), C("tw_rope", "#A08A5C"), r, verts=8, r2=0.18)

    for x in (-1.3, 1.3):
        for z in (-1.3, 1.3):
            col("Leg", (0.35, 5.0, 0.35), (x, 2.5, z), r)
    return r


PROPS = {"windmill": windmill, "silo": silo, "watchtower": watchtower}
BUDGET = {"windmill": 3000, "silo": 3000, "watchtower": 3000,
          "Windmill": 3000, "Silo": 3000, "Watchtower": 3000}
