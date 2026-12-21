"""kit2 family "vehicles": cars, wrecks, carts and bikes in the style of muster_props.build_car.

Props: Car_Kombi, Car_Small, Car_Van, Wreck_Kombi, Wreck_Van (all through car(name, w, d, h, paint, wreck)),
Wreck_Burned, Wreck_Flipped, Wreck_Pickup, Cart_Overturned, Bike_KidsFallen (make_suburbs_life), Bicycle
(make_suburbs_props.bicycle), HayCart (make_valeria_kit.hay_cart).

Unity coordinates throughout (x right, y up, z front). Car side profiles are lists of (z, y) points that bev.prism
extrudes along x. Every car keeps its old COL_Car box.
"""
import math

import bmesh
import lp
from mathutils import Vector

from kit2 import bev
from kit2.bev import mat, box, cyl, prism, blob, patch, seg, grp

C = dict(
    glass="#1E262D", glass_l="#5C7480", tire="#2B2D31", rim="#A9ACA8", hub="#6E7276", iron="#3A3A3C",
    steel="#8A8F96", steel_d="#5A6068", head="#F1E6C4", tail="#C8463C", plate="#D8D2C0", amber="#D98A2B",
    rust="#7A4A32", rust_d="#5A3424", rust_l="#9A5E3A", hole="#151413", soot="#1E1C1B",
    char="#3A312B", char_d="#29231F", ash="#8C847A", ash_d="#5E5650", burnt="#8A4A2A",
    canvas="#6B6A4A", canvas_d="#55543A", olive="#4A6046", cream="#E6DED0", conc="#9C978C", conc_d="#7A766D",
    seat="#4A4038", wood="#8A6440", wood_d="#4A3424", wood_m="#6E5038", wood_l="#A98458",
    hay="#C9A85A", hay_d="#A88A45", hay_l="#D8BE74", pink="#D98AA0", pink_d="#B86A82", white="#D8D2C0",
    red="#B04A3A", grey="#6E7378", cyan="#2FA3B5", yel="#D9B23A", bike="#5D7F8F", bike_d="#46626F",
    leaf="#5A7A34",
)


def m(key):
    return mat("veh_" + key, C[key])


def shade(hex_value, f, mix=None, t=0.0):
    """Darker/lighter variant (f multiplies), optionally mixed towards another colour (t = 0..1)."""
    h = hex_value.lstrip("#")
    rgb = [int(h[i:i + 2], 16) for i in (0, 2, 4)]
    if mix:
        g = mix.lstrip("#")
        o = [int(g[i:i + 2], 16) for i in (0, 2, 4)]
        rgb = [a + (b - a) * t for a, b in zip(rgb, o)]
    return "#" + "".join(f"{max(0, min(255, int(round(c * f)))):02X}" for c in rgb)


def pm(name, hex_value, suffix, f=1.0, mix=None, t=0.0):
    return mat(f"veh_{name}_{suffix}", shade(hex_value, f, mix, t))


def clamp_low(o, y0=0.0):
    """Flattens a part where it would reach below y0 (parent space): flat tyres, crushed corners."""
    mb = o.matrix_basis.copy()
    inv = mb.inverted()
    for v in o.data.vertices:
        p = mb @ v.co
        if p.z < y0:
            p.z = y0
            v.co = inv @ p


def ring(name, R, r, center, mat_, parent, segs=10, sides=4, rot=None, rot_y=0.0):
    """Flat-shaded torus in the Unity x/y plane (axis z), e.g. a bike wheel; rot turns it."""
    bm = bmesh.new()
    rings = []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        rad = Vector((math.cos(a), 0.0, math.sin(a)))
        c = rad * R
        rings.append([bm.verts.new(c + rad * (r * math.cos(2 * math.pi * k / sides + math.pi / sides))
                                   + Vector((0, 1, 0)) * (r * math.sin(2 * math.pi * k / sides + math.pi / sides)))
                      for k in range(sides)])
    for i in range(segs):
        j = (i + 1) % segs
        for k in range(sides):
            n = (k + 1) % sides
            bm.faces.new([rings[i][k], rings[j][k], rings[j][n], rings[i][n]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, mat_, center, bev._rot(rot, rot_y), parent)


def lerp(p0, p1, t):
    return (p0[0] + (p1[0] - p0[0]) * t, p0[1] + (p1[1] - p0[1]) * t)


def panel(name, p0, p1, hw, t, mat_, parent, out=(0.0, 1.0), cx=0.0, a=0.0, b=1.0, lift=0.004, bevel=0.0, tone=None):
    """Thin plate lying on the profile edge p0 -> p1 (z, y), from fraction a to b, thickness t, half width hw at x=cx.
    out = rough outward direction (z, y). Used for glass, hoods, rust patches, glare stripes."""
    q0, q1 = lerp(p0, p1, a), lerp(p0, p1, b)
    dz, dy = q1[0] - q0[0], q1[1] - q0[1]
    ln = math.hypot(dz, dy) or 1.0
    nz, ny = dy / ln, -dz / ln
    if nz * out[0] + ny * out[1] < 0:
        nz, ny = -nz, -ny
    s0 = (q0[0] + nz * lift, q0[1] + ny * lift)
    s1 = (q1[0] + nz * lift, q1[1] + ny * lift)
    prof = [s0, s1, (s1[0] + nz * t, s1[1] + ny * t), (s0[0] + nz * t, s0[1] + ny * t)]
    return prism(name, prof, hw, (cx, 0, 0), mat_, parent, bevel=bevel, tone=tone)


def on_edge(p0, p1, t, x, off=0.012, out=(0.0, 1.0)):
    """3D point (x, y, z) on the profile edge, pushed off the surface (for crack lines and glare)."""
    q = lerp(p0, p1, t)
    dz, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dz, dy) or 1.0
    nz, ny = dy / ln, -dz / ln
    if nz * out[0] + ny * out[1] < 0:
        nz, ny = -nz, -ny
    return (x, q[1] + ny * off, q[0] + nz * off)


# ================================================================ car shapes

def shape(kind, L, W):
    """Side profiles and key points of a car kind, unscaled heights in metres, z scaled by L (half length)."""
    if kind == "Van":
        body = [(1.0, .38), (-1.0, .38), (-1.0, 2.06), (-.97, 2.13), (.5, 2.13), (.58, 2.05), (.79, 1.16),
                (.96, 1.02), (1.02, .64)]
        s = dict(body=body, gh=None, belt=1.16, roof=2.13, wheels=(.64, -.62), rad=.36,
                 ws=((.79, 1.16), (.58, 2.05)), hood=((.79, 1.16), (.96, 1.02)), rear=((-1.0, 1.25), (-1.0, 2.0)),
                 lamp_y=.86, bump_y=.5, body_hw=(W, W - .06, .38, 2.13))
    elif kind == "Small":
        body = [(1.0, .32), (-.98, .32), (-1.0, .76), (-.96, .9), (.3, .92), (.84, .82), (.99, .7), (1.02, .5)]
        gh = [(.3, .91), (.04, 1.28), (-.12, 1.36), (-.56, 1.38), (-.78, 1.28), (-.94, .91)]
        s = dict(body=body, gh=gh, belt=.91, roof=1.38, wheels=(.64, -.65), rad=.31,
                 ws=(gh[0], gh[1]), hood=(body[4], body[5]), rear=(gh[4], gh[5]),
                 lamp_y=.7, bump_y=.42, body_hw=(W, W - .05, .32, .92), gh_hw=(W - .07, W - .25, .91, 1.38))
    elif kind == "Sedan":
        body = [(1.0, .36), (-1.0, .36), (-1.01, .66), (-.97, .93), (-.6, .95), (.4, .95), (.92, .83), (1.01, .6)]
        gh = [(.4, .94), (.12, 1.36), (-.33, 1.38), (-.6, .94)]
        s = dict(body=body, gh=gh, belt=.94, roof=1.38, wheels=(.62, -.62), rad=.33,
                 ws=(gh[0], gh[1]), hood=(body[5], body[6]), rear=(gh[2], gh[3]),
                 lamp_y=.74, bump_y=.46, body_hw=(W, W - .04, .36, .95), gh_hw=(W - .06, W - .21, .94, 1.38))
    else:  # Kombi (estate) like the approved sample
        body = [(1.0, .36), (-.99, .36), (-1.0, .9), (-.96, .96), (.42, .96), (.93, .84), (1.01, .62)]
        gh = [(.42, .95), (.1, 1.36), (-.87, 1.38), (-.96, .95)]
        s = dict(body=body, gh=gh, belt=.95, roof=1.38, wheels=(.61, -.63), rad=.34,
                 ws=(gh[0], gh[1]), hood=(body[4], body[5]), rear=(gh[2], gh[3]),
                 lamp_y=.74, bump_y=.48, body_hw=(W, W - .04, .36, .96), gh_hw=(W - .06, W - .2, .95, 1.38))
    return s


def scaled(s, L, drop=0.0, crush=0.0):
    """Applies length L, sinks everything by drop (flat tyres) and pushes roof points down by crush."""
    roof = s["roof"]

    def T(p):
        z, y = p
        k = crush if y > roof - 0.06 else 0.0
        return (z * L, y - drop - k)
    o = dict(s)
    for k in ("body", "gh"):
        if s.get(k):
            o[k] = [T(p) for p in s[k]]
    for k in ("ws", "hood", "rear"):
        o[k] = (T(s[k][0]), T(s[k][1]))
    o["belt"] = s["belt"] - drop
    o["roof"] = roof - drop - crush
    o["lamp_y"] = s["lamp_y"] - drop
    o["bump_y"] = s["bump_y"] - drop
    o["wheels"] = tuple(w * L for w in s["wheels"])
    for k in ("body_hw", "gh_hw"):
        if s.get(k):
            a, b, y0, y1 = s[k]
            o[k] = (a, b, y0 - drop, (y1 - drop - (crush if k == "gh_hw" else 0)))
    return o


def hw_at(hw, y):
    a, b, y0, y1 = hw
    t = 0.0 if y1 == y0 else max(0.0, min(1.0, (y - y0) / (y1 - y0)))
    return a + (b - a) * t


def wheel(r, x, z, rad, side, flat=0.0, rim_mat=None, tire=True, rim=True, wide=0.24):
    """Tyre + rim. flat: tyre sinks by this much and is flattened at the ground."""
    cy = rad - flat
    if tire:
        t = cyl("Tire", rad, wide, (x, cy, z), m("tire"), r, verts=10, rot=(0, 0, 90))
        if flat:
            clamp_low(t, 0.0)
    if rim:
        cyl("Rim", rad * 0.56, 0.04, (x + side * (wide / 2 + 0.005), cy, z), rim_mat or m("rim"), r, verts=8, rot=(0, 0, 90))


def fenders(r, S, W, mat_, rad):
    """Wheel arches slightly wider than the body."""
    base = S["body"][0][1]
    for z in S["wheels"]:
        prism("Fender", [(z - rad * 1.5, base), (z + rad * 1.5, base), (z + rad * 1.1, base + rad * 1.25),
                         (z - rad * 1.1, base + rad * 1.25)], W + 0.04, (0, 0, 0), mat_, r, bevel=0.03)


def glare(r, S, xs):
    p0, p1 = S["ws"]
    for x in xs:
        panel("Glare", p0, p1, 0.05, 0.006, m("glass_l"), r, out=(1, 0.3), cx=x, a=0.2, b=0.8, lift=0.012)


def cracks(r, S, x0, t0=0.5, n=4, seed=1):
    """Spider crack on the windscreen around (x0, t0)."""
    p0, p1 = S["ws"]
    c = on_edge(p0, p1, t0, x0, 0.014, (1, 0.3))
    for i in range(n):
        a = 2 * math.pi * (i + 0.3 * seed) / n
        e = on_edge(p0, p1, max(0.05, min(0.95, t0 + 0.32 * math.sin(a))), x0 + 0.32 * math.cos(a), 0.014, (1, 0.3))
        seg("Crack", c, e, 0.014, 0.004, m("glass_l"), r)


def lights(r, S, L, W, kind, wreck):
    ly, front, back = S["lamp_y"], S["body"][-1][0] if kind != "Van" else S["body"][-1][0], -L
    if kind == "Small":
        for s in (-1, 1):
            if wreck and s > 0:
                cyl("Lamp_Hole", 0.1, 0.05, (s * W * 0.62, ly, L * 1.0 + 0.01), m("hole"), r, verts=8, rot=(90, 0, 0))
            else:
                cyl("Headlamp", 0.11, 0.05, (s * W * 0.62, ly, L * 1.0 + 0.01), m("head"), r, verts=8, rot=(90, 0, 0))
                cyl("Lamp_Ring", 0.13, 0.03, (s * W * 0.62, ly, L * 0.995), m("steel"), r, verts=8, rot=(90, 0, 0))
    else:
        zf = L * 1.0 + 0.02
        for s in (-1, 1):
            k = "hole" if (wreck and s > 0) else "head"
            box("Headlamp", (0.3, 0.13, 0.05), (s * W * 0.68, ly, zf), m(k), r, bevel=0)
            box("Indicator", (0.1, 0.08, 0.05), (s * W * 0.92, ly - 0.02, zf - 0.03), m("amber"), r, bevel=0)
        box("Grille", (W * 0.95, 0.15, 0.04), (0, ly - 0.01, zf - 0.005), m("iron"), r, bevel=0)
    for s in (-1, 1):
        k = "hole" if (wreck and s < 0) else "tail"
        ty = S["belt"] - 0.18 if kind != "Van" else 0.95 - (0.0 if not wreck else 0.1)
        box("Taillight", (0.16, 0.26, 0.05), (s * (W - 0.1), ty, back - 0.015), m(k), r, bevel=0)


def bumpers(r, S, L, W, wreck, front_drop=False, rear=True):
    y = S["bump_y"]
    if front_drop:  # hangs off one bracket, one end on the ground
        box("Bumper", (W * 2.0, 0.16, 0.18), (0.05, max(y - 0.15, 0.31), L + 0.05), m("iron"), r, bevel=0.03, rot=(0, 4, 13))
    else:
        box("Bumper", (W * 2.06, 0.16, 0.18), (0, y, L + 0.06), m("iron"), r, bevel=0.03)
    if rear:
        box("Bumper", (W * 2.06, 0.16, 0.18), (0, y, -L - 0.06), m("iron"), r, bevel=0.03)
    if not wreck:
        box("Plate", (0.42, 0.11, 0.03), (0, y, L + 0.16), m("plate"), r, bevel=0)
    box("Plate", (0.42, 0.11, 0.03), (0, y + 0.18, -L - 0.03), m("plate"), r, bevel=0)


def sides(r, S, L, W, paint_d, kind):
    """Door seams, handles, mirrors, rocker rust."""
    belt = S["belt"]
    base = S["body"][0][1]
    hw = hw_at(S["body_hw"], belt - 0.2) + 0.004
    zws = S["ws"][0][0]
    for s in (-1, 1):
        box("Rocker_Rust", (0.03, 0.11, L * 1.15), (s * (W + 0.004), base + 0.07, -0.05 * L), m("rust_d"), r, bevel=0)
        if kind == "Van":
            box("Door_Seam", (0.02, belt - base + 0.6, 0.03), (s * (hw + 0.005), (belt + base + 0.6) / 2, zws - 0.05), m("iron"), r, bevel=0)
            box("Handle", (0.03, 0.04, 0.14), (s * (hw + 0.01), belt - 0.05, zws - 0.22), m("steel"), r, bevel=0)
        else:
            zb = zws - 1.05
            box("Door_Seam", (0.02, belt - base - 0.12, 0.03), (s * hw, (belt + base) / 2, zb), m("iron"), r, bevel=0)
            box("Handle", (0.03, 0.04, 0.14), (s * (hw + 0.005), belt - 0.06, zb + 0.18), m("steel"), r, bevel=0)
            if kind != "Small":
                box("Handle", (0.03, 0.04, 0.14), (s * (hw + 0.005), belt - 0.06, zb - 0.72), m("steel"), r, bevel=0)
        my = belt + (0.5 if kind == "Van" else 0.1)
        mz = zws - (0.05 if kind == "Van" else 0.05)
        box("Mirror", (0.15, 0.12, 0.08), (s * (W + 0.1), my, mz), paint_d, r, bevel=0.012)
        box("Mirror_Arm", (0.12, 0.04, 0.04), (s * (W + 0.01), my - 0.03, mz), m("iron"), r, bevel=0)


def greenhouse(r, S, glass_mats, paint, roof_ny=0.93):
    """Glass house with painted roof (faces facing up)."""
    return prism("Greenhouse", S["gh"], S["gh_hw"], (0, 0, 0), [glass_mats, paint], r, bevel=0.03,
                 tone=lambda f: 1 if f.normal.y > roof_ny else 0)


def pillars(r, S, paint, zs):
    a, b, y0, y1 = S["gh_hw"]
    lean = math.degrees(math.atan2(a - b, y1 - y0))
    ym = (y0 + y1) / 2
    for s in (-1, 1):
        for z in zs:
            box("Pillar", (0.04, (y1 - y0) / math.cos(math.radians(lean)), 0.1),
                (s * (hw_at(S["gh_hw"], ym) + 0.006), ym, z), paint, r, bevel=0, rot=(0, 0, s * lean))


# ================================================================ car(): Car_Kombi, Car_Small, Car_Van, Wreck_Kombi, Wreck_Van

def car(name, w, d, h, paint, wreck=False):
    r = lp.empty(name)
    kind = "Van" if name.endswith("Van") else ("Small" if "Small" in name else "Kombi")
    L, W = d / 2, w / 2
    drop = 0.12 if wreck else 0.0
    crush = 0.12 if (wreck and kind == "Kombi") else 0.0
    S = scaled(shape(kind, L, W), L, drop, crush)
    if wreck:
        # the given colour is the rust; remnants of the old paint survive in patches
        old = {"Kombi": "#5E6E78", "Van": "#B8B2A2"}.get(kind, "#7890A0")
        body_m = [pm(name, paint, "rust", 1.0), pm(name, paint, "rust_d", 0.72)]
        paint_m, paint_d = body_m[0], body_m[1]
        paint_f = pm(name, old, "oldpaint", 0.95)
        paint_f2 = pm(name, old, "oldpaint_d", 0.78)
    else:
        paint_m, paint_d = pm(name, paint, "paint"), pm(name, paint, "paint_d", 0.74)
        paint_f = pm(name, paint, "paint_f", 1.08, "#C8C0B0", 0.35)
        body_m = [paint_m, paint_d]
    prism("Body", S["body"], S["body_hw"], (0, 0, 0), body_m, r, bevel=0.04 if kind == "Small" else 0.035,
          tone=lambda f: 1 if f.normal.y < -0.5 else 0)
    fenders(r, S, W, paint_d, S["rad"])
    # wheels: wrecks sit on flat tyres, one corner on a bare brake drum
    xw = W - 0.08
    for zi, z in enumerate(S["wheels"]):
        for s in (-1, 1):
            if wreck and s < 0 and zi == 1:
                cyl("Brake_Drum", 0.16, 0.14, (s * (xw - 0.02), 0.16, z), m("rust_d"), r, verts=8, rot=(0, 0, 90))
                continue
            if wreck:
                wheel(r, s * xw, z, S["rad"], s, flat=0.1 if (zi + (s > 0)) % 2 else 0.07, rim_mat=m("rust_l"))
            else:
                wheel(r, s * xw, z, S["rad"], s)
    lights(r, S, L, W, kind, wreck)
    bumpers(r, S, L, W, wreck, front_drop=wreck and kind == "Kombi", rear=not (wreck and kind == "Van"))
    sides(r, S, L, W, paint_d, kind)
    hood = S["hood"]
    if kind == "Van":
        van_parts(r, S, L, W, paint_m, paint_d, paint_f, wreck)
    else:
        if wreck:
            greenhouse(r, S, m("hole"), paint_m)
            panel("Windscreen", S["ws"][0], S["ws"][1], S["gh_hw"][0] - 0.07, 0.012, m("glass"), r,
                  out=(1, 0.3), a=0.06, b=0.94, lift=0.006)
            cracks(r, S, -0.25, 0.45, 3)
            # shards left in the side frames
            for s in (-1, 1):
                gz = S["gh"][0][0] - 0.25
                prism("Shard", [(gz, S["belt"] + 0.02), (gz - 0.45, S["belt"] + 0.02), (gz - 0.15, S["belt"] + 0.2)],
                      0.012, (s * (hw_at(S["gh_hw"], S["belt"] + 0.06) + 0.004), 0, 0), m("glass_l"), r)
        else:
            greenhouse(r, S, m("glass"), paint_m, 0.8 if kind == "Small" else 0.93)
            glare(r, S, (-0.3, 0.12))
        zws, zr = S["gh"][0][0], S["gh"][-1][0]
        zbp = zws + (zr - zws) * (0.42 if kind == "Small" else 0.36)
        zcp = zws + (zr - zws) * 0.72
        pillars(r, S, paint_m, (zbp,) if kind == "Small" else (zbp, zcp))
        # faded roof
        ry = S["roof"]
        rz0, rz1 = S["gh"][2][0] if kind != "Small" else S["gh"][4][0], S["gh"][1][0]
        box("Roof_Faded", (2 * S["gh_hw"][1] - 0.12, 0.02, abs(rz1 - rz0) * 0.8), (0, ry + 0.005, (rz0 + rz1) / 2),
            m("cream") if kind == "Small" else paint_f, r, bevel=0)
        if kind == "Small":
            small_parts(r, S, L, W, paint_m, paint_d)
        else:
            kombi_parts(r, S, L, W, wreck)
    # wear: rust on the hood, dent in a door
    panel("Rust_Hood", hood[0], hood[1], 0.26, 0.012, m("rust"), r, cx=0.22, a=0.35, b=0.8)
    panel("Rust_Hood", hood[0], hood[1], 0.1, 0.014, m("rust_d"), r, cx=-0.05, a=0.62, b=0.9)
    box("Dent", (0.03, 0.22, 0.48), (-(hw_at(S["body_hw"], S["belt"] - 0.3) + 0.006), S["belt"] - 0.3, -0.1 * L),
        paint_f, r, bevel=0)
    if wreck:
        wreck_parts(r, S, L, W, kind, paint_f, paint_f2)
    bev.kit.col("Car", (w, h, d), (0, h / 2, 0), r)
    return r


def kombi_parts(r, S, L, W, wreck):
    """Roof rack with luggage (on the wreck: a bent, half empty rack)."""
    ry = S["roof"]
    z0, z1 = S["gh"][2][0] + 0.15, S["gh"][1][0] - 0.1
    xr = S["gh_hw"][1] - 0.12
    for s in (-1, 1):
        box("Rack_Rail", (0.05, 0.05, z1 - z0), (s * xr, ry + 0.06, (z0 + z1) / 2), m("iron"), r, bevel=0)
    bars = (z0 + 0.15, (z0 + z1) / 2, z1 - 0.15)
    for i, z in enumerate(bars):
        if wreck and i == 1:
            box("Rack_Bar", (1.2, 0.04, 0.05), (0.1, ry + 0.1, z), m("rust_d"), r, bevel=0, rot=(0, 18, 4))
            continue
        box("Rack_Bar", (2 * xr + 0.12, 0.04, 0.05), (0, ry + 0.09, z), m("rust_d" if wreck else "iron"), r, bevel=0)
    if wreck:
        box("Luggage_Rag", (0.6, 0.05, 0.7), (-0.2, ry + 0.12, z0 + 0.6), m("canvas_d"), r, bevel=0.01, rot=(4, -12, 3))
        return
    zl = (z0 + z1) / 2 + 0.1
    box("Luggage", (0.8, 0.22, 0.95), (0.12, ry + 0.2, zl), m("canvas"), r, bevel=0.05, rot=(0, 7, 0))
    box("Strap", (0.86, 0.24, 0.07), (0.12, ry + 0.2, zl + 0.2), m("canvas_d"), r, bevel=0, rot=(0, 7, 0))
    box("Strap", (0.86, 0.24, 0.07), (0.15, ry + 0.2, zl - 0.25), m("canvas_d"), r, bevel=0, rot=(0, 7, 0))
    box("Jerrycan", (0.3, 0.18, 0.4), (-0.5, ry + 0.2, z0 + 0.3), m("olive"), r, bevel=0.02)


def small_parts(r, S, L, W, paint_m, paint_d):
    """Hatchback: chrome strip, rear wiper, hatch seam, roof antenna."""
    rear = S["rear"]
    panel("Hatch_Wiper", rear[0], rear[1], 0.012, 0.015, m("iron"), r, out=(-1, 0.4), cx=0.1, a=0.15, b=0.7, lift=0.012)
    hw = hw_at(S["body_hw"], S["belt"] - 0.25) + 0.006
    for s in (-1, 1):
        box("Chrome_Strip", (0.02, 0.04, L * 1.4), (s * hw, S["belt"] - 0.25, 0.05), m("steel"), r, bevel=0)
    box("Hatch_Seam", (2 * W - 0.2, 0.02, 0.02), (0, S["belt"] - 0.02, -L * 0.995), m("iron"), r, bevel=0)
    seg("Antenna", (W - 0.35, S["roof"] - 0.02, S["gh"][3][0]), (W - 0.42, S["roof"] + 0.1, S["gh"][3][0] - 0.25),
        0.015, 0.015, m("iron"), r)


def van_parts(r, S, L, W, paint_m, paint_d, paint_f, wreck):
    """High-roof van: windscreen, cab and rear windows, sliding door with rail, rear doors, roof rails and vent."""
    ws0, ws1 = S["ws"]
    glass = m("glass")
    hole = m("hole")
    panel("Windscreen", ws0, ws1, W - 0.14, 0.02, glass, r, out=(1, 0.2), a=0.05, b=0.9, lift=0.004)
    if wreck:
        cracks(r, S, 0.3, 0.55, 3, 2)
        panel("Glass_Hole", ws0, ws1, 0.3, 0.02, hole, r, out=(1, 0.2), cx=-0.35, a=0.45, b=0.85, lift=0.012)
    else:
        glare(r, S, (-0.35, 0.05))
    yb, yt = S["belt"] + 0.12, S["roof"] - 0.28
    zc0, zc1 = ws0[0] - 0.62, ws0[0] - 0.08  # cab door window
    for s in (-1, 1):
        xg = s * (hw_at(S["body_hw"], (yb + yt) / 2) + 0.004)
        box("Cab_Window", (0.02, yt - yb, zc1 - zc0), (xg, (yb + yt) / 2, (zc0 + zc1) / 2), glass if not (wreck and s > 0) else hole, r, bevel=0)
        box("Side_Window", (0.02, yt - yb - 0.15, L * 0.42), (xg, (yb + yt) / 2 + 0.05, -L * 0.45),
            hole if wreck else glass, r, bevel=0)
    # sliding door on the right (+x): seams, rail, handle; missing on the wreck
    xs = hw_at(S["body_hw"], 1.2) + 0.006
    zd0, zd1 = zc0 - 1.15, zc0 - 0.08
    base = S["body"][0][1]
    if wreck:
        box("Door_Gap", (0.02, yt - base - 0.1, zd1 - zd0), (xs, (yt + base + 0.1) / 2, (zd0 + zd1) / 2), hole, r, bevel=0)
        box("Seat_Back", (0.5, 0.5, 0.12), (W - 0.45, base + 0.75, (zd0 + zd1) / 2 - 0.2), m("seat"), r, bevel=0)
    else:
        box("Slide_Window", (0.02, yt - yb, zd1 - zd0 - 0.2), (xs + 0.004, (yb + yt) / 2, (zd0 + zd1) / 2), glass, r, bevel=0)
        box("Slide_Handle", (0.03, 0.05, 0.16), (xs + 0.01, S["belt"] - 0.05, zd1 - 0.12), m("steel"), r, bevel=0)
    for z in (zd0, zd1):
        box("Slide_Seam", (0.02, yt - base, 0.03), (xs, (yt + base) / 2, z), m("iron"), r, bevel=0)
    box("Slide_Rail", (0.03, 0.04, zd1 - zd0 + 1.0), (xs + 0.01, yb - 0.08, (zd0 + zd1) / 2 - 0.5), m("iron"), r, bevel=0)
    # rear doors with two windows
    zr = -L - 0.006
    box("Rear_Seam", (0.03, S["roof"] - base - 0.2, 0.02), (0, (S["roof"] + base) / 2, zr), m("iron"), r, bevel=0)
    for s in (-1, 1):
        box("Rear_Window", (W * 0.7, 0.5, 0.02), (s * W * 0.48, 1.55 - (0.12 if wreck else 0), zr), hole if (wreck and s < 0) else glass, r, bevel=0)
    # roof: rails, vent, ladder at the back
    ry = S["roof"]
    for s in (-1, 1):
        box("Roof_Rail", (0.05, 0.05, L * 1.5), (s * (W - 0.18), ry + 0.03, -0.15 * L), m("iron"), r, bevel=0)
    box("Roof_Vent", (0.5, 0.08, 0.5), (0.2, ry + 0.04, -0.2 * L), m("steel_d"), r, bevel=0.02)
    box("Roof_Faded", (2 * W - 0.4, 0.02, L * 1.2), (0, ry + 0.005, -0.15 * L), paint_f, r, bevel=0)
    lx = -W + 0.28
    for s in (-1, 1):
        box("Ladder_Rail", (0.04, 1.5, 0.04), (lx + s * 0.16, 1.32, -L - 0.05), m("steel_d"), r, bevel=0)
    for y in (0.8, 1.15, 1.5, 1.85):
        if wreck and y == 1.15:
            continue
        box("Ladder_Rung", (0.32, 0.03, 0.03), (lx, y, -L - 0.05), m("steel_d"), r, bevel=0)


def wreck_parts(r, S, L, W, kind, paint_f, paint_f2):
    """Rust patches, remnants of the old paint, streaks, hood ajar, missing door."""
    belt, base = S["belt"], S["body"][0][1]
    hw = hw_at(S["body_hw"], belt - 0.25) + 0.006
    for s, z, wz, mk in ((1, 0.35 * L, 0.9, paint_f), (-1, -0.35 * L, 1.1, paint_f), (-1, 0.5 * L, 0.5, paint_f2)):
        box("Old_Paint", (0.02, 0.3, wz), (s * hw, belt - 0.25, z), mk, r, bevel=0)
    for s, z in ((1, -0.45 * L), (-1, 0.1 * L)):
        box("Rust_Streak", (0.02, 0.4, 0.06), (s * (hw + 0.003), belt - 0.25, z), m("rust_d"), r, bevel=0)
    ry = S["roof"]
    box("Roof_Rust", (0.5, 0.02, 0.6), (-0.15, ry + 0.012, -0.1 * L), m("rust_d"), r, bevel=0, rot=(0, 15, 0))
    if kind == "Kombi":
        # front door missing on the right: dark opening with the seat inside
        zd = S["ws"][0][0] - 0.5
        box("Door_Gap", (0.02, belt - base - 0.15, 0.85), (hw_at(S["body_hw"], belt - 0.3) + 0.008, (belt + base) / 2 + 0.05, zd),
            m("hole"), r, bevel=0)
        box("Seat_Back", (0.45, 0.42, 0.1), (W - 0.42, belt + 0.02, zd - 0.25), m("seat"), r, bevel=0, rot=(-12, 0, 0))
        # hood ajar: front edge lifted
        h0, h1 = S["hood"]
        panel("Hood_Ajar", h0, (h1[0], h1[1] + 0.12), W - 0.12, 0.03, pm("wk", "#7A4A32", "hood", 0.9), r, a=0.02, b=1.0, lift=0.03)


# ================================================================ make_suburbs_life wrecks

def Wreck_Burned(r):
    """Burnt-out saloon: charred shell, open window frames with seat springs inside, hood up, bare rims."""
    L, W = 1.9, 0.85
    S = scaled(shape("Sedan", L, W), L, drop=0.16, crush=0.07)
    ch = [m("char"), m("char_d")]
    prism("Body", S["body"], S["body_hw"], (0, 0, 0), ch, r, bevel=0.03, tone=lambda f: 1 if f.normal.y < -0.5 else 0)
    fenders(r, S, W, m("char_d"), S["rad"])
    gh, (a, b, y0, y1) = S["gh"], S["gh_hw"]
    # roof plate on the pillars, no glass anywhere
    panel("Roof", gh[1], gh[2], b, 0.05, m("char"), r, a=-0.05, b=1.05, lift=-0.05)
    for s in (-1, 1):
        xa = s * hw_at(S["gh_hw"], (y0 + y1) / 2)
        panel("Pillar_A", gh[0], gh[1], 0.035, 0.06, m("char"), r, out=(1, 0.3), cx=xa, lift=-0.03)
        panel("Pillar_C", gh[2], gh[3], 0.035, 0.06, m("char"), r, out=(-1, 0.3), cx=xa, lift=-0.03)
        box("Pillar_B", (0.05, y1 - y0, 0.09), (xa, (y0 + y1) / 2, (gh[0][0] + gh[3][0]) / 2), m("char"), r, bevel=0)
    # interior seen through the empty windows: ash floor, seat frames, steering wheel
    box("Ash_Floor", (2 * W - 0.2, 0.04, (gh[0][0] - gh[3][0]) * 0.95), (0, S["belt"] - 0.06, (gh[0][0] + gh[3][0]) / 2),
        m("ash_d"), r, bevel=0)
    for s in (-1, 1):
        zs = gh[0][0] - 0.75
        box("Seat_Frame", (0.42, 0.05, 0.45), (s * 0.38, S["belt"] + 0.02, zs), m("rust_d"), r, bevel=0)
        seg("Seat_Back", (s * 0.38, S["belt"], zs - 0.24), (s * 0.38, S["belt"] + 0.38, zs - 0.32), 0.42, 0.05, m("rust"), r)
    box("Rear_Bench", (2 * W - 0.35, 0.05, 0.42), (0, S["belt"] + 0.02, gh[3][0] + 0.35), m("rust_d"), r, bevel=0)
    ring("Steering", 0.16, 0.02, (-0.38, S["belt"] + 0.22, gh[0][0] - 0.3), m("iron"), r, segs=8, sides=3, rot=(-60, 0, 0))
    # hood up (hinged at the screen), engine bay
    h0, h1 = S["hood"]
    hl = math.hypot(h1[0] - h0[0], h1[1] - h0[1])
    ang = 72
    tip = (h0[0] + hl * math.cos(math.radians(ang)) * 0.95, h0[1] + hl * math.sin(math.radians(ang)) * 0.95)
    panel("Hood", h0, tip, W - 0.1, 0.035, m("char"), r, out=(1, 1), lift=0.02)
    panel("Hood_Ash", h0, tip, 0.25, 0.01, m("ash"), r, out=(1, 1), cx=0.2, a=0.3, b=0.8, lift=0.056)
    box("Engine", (1.0, 0.3, 0.6), (0, h0[1] - 0.02, (h0[0] + h1[0]) / 2 + 0.05), m("soot"), r, bevel=0.03)
    box("Engine_Head", (0.7, 0.1, 0.4), (0, h0[1] + 0.15, (h0[0] + h1[0]) / 2 + 0.05), m("rust_d"), r, bevel=0.02)
    cyl("Air_Filter", 0.14, 0.07, (0.25, h0[1] + 0.22, (h0[0] + h1[0]) / 2 + 0.15), m("burnt"), r, verts=8)
    # burnt paint: ash-white and orange blisters
    hw = hw_at(S["body_hw"], S["belt"] - 0.2) + 0.006
    for s, z, wz, k in ((1, -0.3, 1.2, "ash"), (-1, 0.4, 0.8, "burnt"), (1, 0.9, 0.5, "burnt"), (-1, -0.9, 0.6, "ash_d")):
        box("Blister", (0.02, 0.28, wz), (s * hw, S["belt"] - 0.22, z), m(k), r, bevel=0)
    panel("Trunk_Ash", S["body"][3], S["body"][4], 0.5, 0.01, m("ash"), r, cx=-0.1, a=0.15, b=0.85)
    # three bare rims on the ground, the fourth corner on its drum
    xw = W - 0.1
    for zi, z in enumerate(S["wheels"]):
        for s in (-1, 1):
            if s < 0 and zi == 1:
                cyl("Brake_Drum", 0.16, 0.14, (s * xw, 0.16, z), m("rust_d"), r, verts=8, rot=(0, 0, 90))
                continue
            cyl("Rim", 0.24, 0.2, (s * xw, 0.24, z), m("rust_d"), r, verts=10, rot=(0, 0, 90))
            cyl("Rim_Face", 0.15, 0.03, (s * (xw + 0.11), 0.24, z), m("ash_d"), r, verts=8, rot=(0, 0, 90))
    bumpers(r, S, L, W, True, front_drop=True)
    bev.kit.col("Car", (1.7, 1.35, 3.8), (0, 0.68, 0), r)


def Wreck_Flipped(r):
    """Car on its roof, wheels in the air, rusty underside with axles, exhaust and tank."""
    L, W = 2.05, 0.9
    g = grp("Car", r, (0, 0, 0), rot=(3, 0, 180))
    S = scaled(shape("Sedan", L, W), L, drop=0.0, crush=0.06)
    paint = "#5C6B73"
    pt, pd = pm("flip", paint, "paint"), pm("flip", paint, "paint_d", 0.72)
    prism("Body", S["body"], S["body_hw"], (0, 0, 0), [pt, m("rust_d")], g, bevel=0.035,
          tone=lambda f: 1 if f.normal.y < -0.5 else 0)
    fenders(r=g, S=S, W=W, mat_=pd, rad=S["rad"])
    greenhouse(g, S, m("hole"), pt)
    zws, zr = S["gh"][0][0], S["gh"][-1][0]
    pillars(g, S, pt, ((zws + zr) / 2,))
    # wheels hang down (suspension unloaded): further out of the body
    xw, droop = W - 0.08, 0.27
    for zi, z in enumerate(S["wheels"]):
        for s in (-1, 1):
            if s > 0 and zi == 1:
                cyl("Hub", 0.12, 0.1, (s * (xw - 0.05), S["rad"] - droop + 0.05, z), m("rust"), g, verts=8, rot=(0, 0, 90))
                continue
            wheel(g, s * xw, z, S["rad"], s, flat=droop)
    # underside (now on top)
    base = S["body"][0][1]
    for s in (-1, 1):
        box("Chassis_Rail", (0.1, 0.08, L * 1.8), (s * 0.5, base - 0.03, 0), m("rust_d"), g, bevel=0)
    for z in S["wheels"]:
        box("Axle", (2 * xw - 0.1, 0.08, 0.1), (0, S["rad"] - droop + 0.04, z), m("iron"), g, bevel=0)
    seg("Exhaust", (0.3, base - 0.08, L * 0.5), (0.35, base - 0.08, -L * 1.02), 0.07, 0.07, m("rust"), g)
    box("Muffler", (0.24, 0.16, 0.6), (0.35, base - 0.1, -L * 0.45), m("rust_l"), g, bevel=0.03)
    box("Tank", (0.9, 0.18, 0.5), (-0.15, base - 0.08, -L * 0.62), m("iron"), g, bevel=0.03)
    box("Oil_Pan", (0.45, 0.12, 0.5), (0, base - 0.06, L * 0.68), m("steel_d"), g, bevel=0.02)
    box("Under_Rust", (0.8, 0.02, 1.2), (-0.15, base - 0.005, 0.1), m("rust"), g, bevel=0, rot=(0, 12, 0))
    # paint wear and lights
    lights(g, S, L, W, "Sedan", True)
    bumpers(g, S, L, W, True)
    hw = hw_at(S["body_hw"], S["belt"] - 0.25) + 0.006
    for s, z in ((1, -0.6), (-1, 0.5)):
        box("Rust_Side", (0.02, 0.3, 0.7), (s * hw, S["belt"] - 0.25, z), m("rust"), g, bevel=0)
    panel("Rust_Hood", S["hood"][0], S["hood"][1], 0.3, 0.012, m("rust"), g, cx=0.2, a=0.3, b=0.8)
    bev.settle(g)
    bev.kit.col("Car", (1.8, 1.65, 4.2), (0, 0.83, 0), r)


def Wreck_Pickup(r):
    """Pickup on concrete blocks, no wheels, open bed with junk, cracked screen, rust."""
    L, W = 2.45, 0.9
    lift = 0.3
    green = "#5A6B50"
    pt, pd = pm("pick", green, "paint"), pm("pick", green, "paint_d", 0.72)
    pf = pm("pick", green, "paint_f", 1.1, "#C8C0B0", 0.35)
    y0 = lift
    body = [(L, y0 + 0.05), (-L, y0 + 0.05), (-L, y0 + 0.62), (-0.2, y0 + 0.62), (0.55 * L, y0 + 0.62),
            (0.97 * L, y0 + 0.55), (1.01 * L, y0 + 0.3)]
    hw = (W, W - 0.03, y0, y0 + 0.62)
    prism("Body", body, hw, (0, 0, 0), [pt, pd], r, bevel=0.035, tone=lambda f: 1 if f.normal.y < -0.5 else 0)
    cab = [(0.48 * L, y0 + 0.6), (0.3 * L, y0 + 1.22), (-0.12 * L, y0 + 1.24), (-0.16 * L, y0 + 0.6)]
    chw = (W - 0.05, W - 0.17, y0 + 0.6, y0 + 1.24)
    prism("Cab", cab, chw, (0, 0, 0), [m("hole"), pt], r, bevel=0.03, tone=lambda f: 1 if (f.normal.y > 0.93 or f.normal.z < -0.6) else 0)
    S = dict(ws=(cab[0], cab[1]))
    panel("Windscreen", cab[0], cab[1], W - 0.2, 0.012, m("glass"), r, out=(1, 0.3), a=0.06, b=0.94, lift=0.006)
    cracks(r, S, 0.3, 0.4, 3)
    box("Roof_Faded", (2 * chw[1] - 0.12, 0.02, 0.7), (0, y0 + 1.245, 0.06 * L), pf, r, bevel=0)
    for s in (-1, 1):
        box("Pillar", (0.04, 0.6, 0.1), (s * (hw_at(chw, y0 + 0.92) + 0.006), y0 + 0.92, -0.14 * L), pt, r, bevel=0,
            rot=(0, 0, s * 11))
    # bed: rusty floor, walls with caps, tailgate hanging open, junk
    bz0, bz1 = -L + 0.02, -0.2 * L
    box("Bed_Floor", (2 * W - 0.16, 0.04, bz1 - bz0 - 0.05), (0, y0 + 0.4, (bz0 + bz1) / 2), m("rust"), r, bevel=0)
    for x in (-0.5, 0.0, 0.5):
        box("Bed_Rib", (0.06, 0.03, bz1 - bz0 - 0.1), (x, y0 + 0.43, (bz0 + bz1) / 2), m("rust_d"), r, bevel=0)
    for s in (-1, 1):
        box("Bed_Wall", (0.08, 0.42, bz1 - bz0), (s * (W - 0.04), y0 + 0.83, (bz0 + bz1) / 2), pt, r, bevel=0.02)
        box("Bed_Cap", (0.12, 0.04, bz1 - bz0), (s * (W - 0.04), y0 + 1.05, (bz0 + bz1) / 2), pd, r, bevel=0)
    box("Bed_Front", (2 * W, 0.42, 0.08), (0, y0 + 0.83, bz1), pt, r, bevel=0.02)
    seg("Tailgate", (0, y0 + 0.62, -L - 0.03), (0, y0 + 0.1, -L - 0.2), 2 * W - 0.1, 0.06, pd, r)
    bev.cyl("Bed_Tire", 0.33, 0.2, (0.3, y0 + 0.52, -L * 0.62), m("tire"), r, verts=10, rot=(8, 0, 0))
    bev.cyl("Bed_Tire_Rim", 0.18, 0.21, (0.3, y0 + 0.52, -L * 0.62), m("rim"), r, verts=8, rot=(8, 0, 0))
    box("Bed_Crate", (0.45, 0.32, 0.45), (-0.4, y0 + 0.58, -L * 0.35), m("wood_m"), r, bevel=0.02, rot=(0, 20, 0))
    # nose: grille, one headlamp gone, bumper, hood rust
    zf = L * 1.0 + 0.03
    box("Grille", (W * 1.1, 0.2, 0.04), (0, y0 + 0.42, zf), m("iron"), r, bevel=0)
    for s in (-1, 1):
        box("Headlamp", (0.24, 0.15, 0.05), (s * W * 0.72, y0 + 0.44, zf - 0.005), m("hole" if s > 0 else "head"), r, bevel=0)
        box("Taillight", (0.08, 0.26, 0.05), (s * (W - 0.05), y0 + 0.75, -L - 0.02), m("tail"), r, bevel=0)
    box("Bumper", (2 * W + 0.06, 0.16, 0.18), (0, y0 + 0.13, L + 0.07), m("steel"), r, bevel=0.03)
    panel("Rust_Hood", body[4], body[5], 0.35, 0.012, m("rust"), r, cx=0.1, a=0.15, b=0.85)
    panel("Rust_Hood", body[3], body[4], 0.2, 0.012, m("rust_d"), r, cx=-0.4, a=0.75, b=0.98)
    # wheel arches without wheels: dark well, brake drum, blocks underneath
    for z in (0.62 * L, -0.66 * L):
        for s in (-1, 1):
            box("Wheel_Well", (0.03, 0.42, 0.78), (s * (W + 0.003), y0 + 0.2, z), m("hole"), r, bevel=0)
            cyl("Brake_Drum", 0.17, 0.12, (s * (W - 0.12), y0 + 0.1, z), m("rust_d"), r, verts=8, rot=(0, 0, 90))
            bz = z + (0.12 if s > 0 else -0.08)
            box("Block", (0.38, lift, 0.4), (s * (W - 0.25), lift / 2, bz), m("conc"), r, bevel=0, rot_y=s * 6)
            box("Block_Hole", (0.12, 0.012, 0.28), (s * (W - 0.25) - 0.06, lift + 0.003, bz), m("conc_d"), r, bevel=0, rot_y=s * 6)
        box("Fender_Lip", (2 * W + 0.06, 0.06, 0.95), (0, y0 + 0.47, z), pd, r, bevel=0.02)
    hws = W + 0.006
    for s in (-1, 1):
        box("Rocker_Rust", (0.03, 0.1, L * 0.7), (s * hws, y0 + 0.1, 0.0), m("rust_d"), r, bevel=0)
        box("Door_Seam", (0.02, 0.5, 0.03), (s * hws, y0 + 0.36, -0.12 * L), m("iron"), r, bevel=0)
        box("Mirror", (0.12, 0.12, 0.08), (s * (W + 0.07), y0 + 0.75, 0.42 * L), pd, r, bevel=0.012)
    box("Rust_Side", (0.02, 0.28, 0.9), (hws, y0 + 0.4, -0.55 * L), m("rust"), r, bevel=0)
    box("Old_Plate", (0.42, 0.11, 0.03), (0, y0 + 0.45, -L - 0.03), m("plate"), r, bevel=0)
    bev.kit.col("Car", (1.9, 1.55, 5.0), (0, 0.78, 0), r)


# ================================================================ carts and bikes

def Cart_Overturned(r):
    """Shopping cart on its side: tapered wire basket, red handle, child seat flap, casters."""
    g = grp("Cart", r, (0, 0.4, 0), rot=(8, 25, 90))
    st, std = m("steel"), m("steel_d")
    # basket corners: back (z=-0.45) wide/tall, front (z=+0.45) narrower
    def pt(fx, fy, fz):
        hb, hf = 0.25, 0.2
        z = fz * 0.41
        hwx = hb + (hf - hb) * (fz + 1) / 2
        y = 0.42 + fy * (0.45 if fz < 0 else 0.4)
        return (fx * hwx, y, z)
    W_ = 0.012
    # top rim and bottom frame
    for fy in (0, 1):
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            seg("Rim" if fy else "Floor", pt(a[0], fy, a[1]), pt(b[0], fy, b[1]), 0.03, 0.03, st, g)
    # corner posts and side wires
    for fx in (-1, 1):
        for fz in (-1, 1):
            seg("Post", pt(fx, 0, fz), pt(fx, 1, fz), 0.025, 0.025, st, g)
        for fy in (0.33, 0.66):
            seg("Wire", pt(fx, fy, -1), pt(fx, fy, 1), 0.015, 0.015, st, g)
        for fz in (-0.33, 0.33):
            seg("Wire", pt(fx, 0, fz), pt(fx, 1, fz), 0.015, 0.015, std, g)
    seg("Wire", pt(0, 0, 1), pt(0, 1, 1), 0.015, 0.015, std, g)
    for fy in (0.5,):
        seg("Wire", pt(-1, fy, 1), pt(1, fy, 1), 0.015, 0.015, std, g)
    # back gate with child seat flap (red plastic) and handle
    box("Seat_Flap", (0.42, 0.3, 0.025), (0, 0.72, -0.43), m("red"), g, bevel=0, rot=(-15, 0, 0))
    for fy in (0.4, 0.75):
        seg("Gate_Wire", pt(-1, fy, -1), pt(1, fy, -1), 0.015, 0.015, std, g)
    for s in (-1, 1):
        seg("Handle_Arm", pt(s, 1, -1), (s * 0.23, 0.9, -0.52), 0.03, 0.03, st, g)
    box("Handle", (0.52, 0.05, 0.06), (0, 0.9, -0.53), m("red"), g, bevel=0)
    # chassis and casters
    for s in (-1, 1):
        seg("Base_Rail", (s * 0.2, 0.18, -0.44), (s * 0.15, 0.18, 0.42), 0.035, 0.035, m("grey"), g)
        seg("Strut", (s * 0.2, 0.18, -0.4), (s * 0.24, 0.42, -0.44), 0.03, 0.03, m("grey"), g)
    seg("Base_Cross", (-0.2, 0.18, -0.48), (0.2, 0.18, -0.48), 0.035, 0.035, m("grey"), g)
    box("Base_Tray", (0.36, 0.02, 0.5), (0, 0.2, -0.15), m("grey"), g, bevel=0)
    for s in (-1, 1):
        for z in (-0.45, 0.4):
            cyl("Caster", 0.055, 0.035, (s * (0.2 if z < 0 else 0.15), 0.06, z), m("iron"), g, verts=6, rot=(0, 0, 90))
    # a plastic bag still caught in the basket
    box("Bag", (0.22, 0.18, 0.2), (0.05, 0.55, 0.15), m("cream"), g, bevel=0, rot=(10, 30, 20))
    bev.settle(g)


def Bike_KidsFallen(r):
    """Kid's bike on its side: pink frame, training wheels, white basket, streamers."""
    g = grp("Bike", r, (0, 0, 0), rot=(82, 15, 0))
    pink, pink_d = m("pink"), m("pink_d")
    for x in (-0.38, 0.38):
        ring("Wheel", 0.2, 0.028, (x, 0.22, 0), m("tire"), g, segs=10, sides=4)
        for a in (30, 120):
            seg("Spoke", (x + 0.18 * math.cos(math.radians(a)), 0.22 + 0.18 * math.sin(math.radians(a)), 0),
                (x - 0.18 * math.cos(math.radians(a)), 0.22 - 0.18 * math.sin(math.radians(a)), 0), 0.01, 0.01, m("steel_d"), g)
    seg("Frame", (-0.38, 0.22, 0), (-0.02, 0.48, 0), 0.045, 0.045, pink, g)
    seg("Frame", (-0.02, 0.48, 0), (0.3, 0.5, 0), 0.04, 0.04, pink, g)
    seg("Frame", (-0.02, 0.48, 0), (0.0, 0.25, 0), 0.04, 0.04, pink, g)
    seg("Frame", (0.0, 0.25, 0), (0.3, 0.5, 0), 0.045, 0.045, pink, g)
    for s in (-1, 1):
        seg("Fork", (0.3, 0.55, s * 0.035), (0.38, 0.22, s * 0.035), 0.025, 0.025, pink_d, g)
        seg("Stay", (0.0, 0.25, s * 0.03), (-0.38, 0.22, s * 0.035), 0.02, 0.02, pink_d, g)
    seg("Stem", (0.3, 0.5, 0), (0.28, 0.62, 0), 0.03, 0.03, m("steel"), g)
    box("Handlebar", (0.04, 0.04, 0.26), (0.28, 0.62, 0), m("steel"), g, bevel=0)
    for s in (-1, 1):
        box("Grip", (0.05, 0.05, 0.08), (0.28, 0.62, s * 0.15), m("white"), g, bevel=0)
        seg("Streamer", (0.28, 0.62, s * 0.18), (0.14, 0.52, s * 0.18), 0.03, 0.006, m("cyan" if s > 0 else "yel"), g)
    box("Saddle", (0.18, 0.05, 0.1), (-0.05, 0.53, 0), m("white"), g, bevel=0)
    box("Chain_Guard", (0.36, 0.07, 0.02), (-0.18, 0.24, 0.05), pink_d, g, bevel=0)
    cyl("Crank", 0.06, 0.03, (0.0, 0.25, 0.04), m("iron"), g, verts=6, rot=(90, 0, 0))
    box("Pedal", (0.08, 0.025, 0.05), (0.06, 0.16, 0.1), m("iron"), g, bevel=0)
    box("Basket", (0.18, 0.13, 0.2), (0.45, 0.6, 0), m("white"), g, bevel=0, taper=1.12)
    for z in (-0.14, 0.14):
        seg("Training_Arm", (-0.36, 0.22, z * 0.3), (-0.38, 0.08, z), 0.02, 0.02, m("steel"), g)
        cyl("Training", 0.065, 0.03, (-0.38, 0.065, z), m("tire"), g, verts=6, rot=(90, 0, 0))
    bev.settle(g)


def bicycle():
    """Grown-up bike on its kickstand: diamond frame, fenders, rack, chainring."""
    root = lp.empty("Bicycle")
    g = grp("Bike", root, (0, 0, 0), rot=(-3, 0, 0))
    fr, frd = m("bike"), m("bike_d")
    R = 0.32
    for x in (-0.55, 0.55):
        ring("Wheel", R, 0.03, (x, 0.34, 0), m("tire"), g, segs=12, sides=4)
        for a in (35, 125):
            seg("Spoke", (x + 0.27 * math.cos(math.radians(a)), 0.34 + 0.27 * math.sin(math.radians(a)), 0),
                (x - 0.27 * math.cos(math.radians(a)), 0.34 - 0.27 * math.sin(math.radians(a)), 0), 0.006, 0.006, m("steel_d"), g)
    bb, st, ht = (-0.05, 0.34, 0), (-0.17, 0.74, 0), (0.38, 0.72, 0)
    seg("Seat_Tube", bb, st, 0.045, 0.045, fr, g)
    seg("Top_Tube", st, ht, 0.04, 0.04, fr, g)
    seg("Down_Tube", bb, (0.4, 0.6, 0), 0.05, 0.05, fr, g)
    seg("Head_Tube", (0.36, 0.78, 0), (0.42, 0.56, 0), 0.05, 0.05, frd, g)
    for s in (-1, 1):
        seg("Chain_Stay", bb, (-0.55, 0.34, s * 0.04), 0.025, 0.025, frd, g)
        seg("Seat_Stay", st, (-0.55, 0.34, s * 0.04), 0.022, 0.022, frd, g)
        seg("Fork", (0.42, 0.58, s * 0.035), (0.55, 0.34, s * 0.035), 0.025, 0.025, frd, g)
    seg("Stem", (0.37, 0.76, 0), (0.33, 0.9, 0), 0.03, 0.03, m("steel"), g)
    box("Handlebar", (0.05, 0.04, 0.44), (0.33, 0.9, 0), m("steel"), g, bevel=0)
    for s in (-1, 1):
        box("Grip", (0.06, 0.05, 0.1), (0.32, 0.9, s * 0.2), m("iron"), g, bevel=0)
    seg("Seat_Post", st, (-0.2, 0.84, 0), 0.025, 0.025, m("steel"), g)
    box("Saddle", (0.26, 0.06, 0.12), (-0.21, 0.865, 0), m("iron"), g, bevel=0.02, taper=0.85)
    cyl("Chainring", 0.1, 0.02, (-0.05, 0.34, 0.06), m("steel_d"), g, verts=8, rot=(90, 0, 0))
    seg("Crank", (-0.05, 0.34, 0.08), (0.06, 0.22, 0.08), 0.03, 0.02, m("iron"), g)
    box("Pedal", (0.1, 0.025, 0.07), (0.06, 0.22, 0.12), m("iron"), g, bevel=0)
    # rear rack and fenders
    box("Rack", (0.3, 0.02, 0.14), (-0.5, 0.7, 0), m("steel_d"), g, bevel=0)
    seg("Rack_Strut", (-0.62, 0.7, 0.06), (-0.55, 0.36, 0.06), 0.015, 0.015, m("steel_d"), g)
    box("Rack_Box", (0.24, 0.12, 0.18), (-0.5, 0.77, 0), m("wood_m"), g, bevel=0)
    for x, a0 in ((-0.55, 60), (0.55, 40)):
        pts = [(x + (R + 0.04) * math.cos(math.radians(a)), 0.34 + (R + 0.04) * math.sin(math.radians(a)), 0)
               for a in (a0, a0 + 70)]
        seg("Fender", pts[0], pts[1], 0.07, 0.012, frd, g)
    # kickstand
    seg("Kickstand", (-0.12, 0.33, -0.03), (-0.2, 0.0, -0.14), 0.02, 0.02, m("iron"), g)
    box("Bell", (0.04, 0.04, 0.04), (0.33, 0.93, 0.15), m("yel"), g, bevel=0)
    bev.settle(g)
    return root


def hay_cart():
    """Farm wagon: plank bed, ladder sides, spoked wheels, drawbar, heaped hay with a pitchfork."""
    root = lp.empty("HayCart")
    wood, wd, wl, wm = m("wood"), m("wood_d"), m("wood_l"), m("wood_m")
    # bed of planks
    for i, x in enumerate((-0.6, 0.0, 0.6)):
        box("Plank", (0.58, 0.1, 3.2), (x, 0.82, 0), (wood, wm, wl)[i], root, bevel=0.015 if i != 1 else 0)
    # ladder sides
    for s in (-1, 1):
        for z in (-1.5, 1.5):
            box("Stake", (0.08, 0.65, 0.08), (s * 0.86, 1.18, z), wd, root, bevel=0)
        box("Side_Rail", (0.06, 0.08, 3.2), (s * 0.86, 1.48, 0), wood, root, bevel=0)
        box("Side_Board", (0.05, 0.22, 3.2), (s * 0.86, 1.0, 0), wm, root, bevel=0)
    # wheels: spoked, rear big, front small
    for z, R, n in ((-1.0, 0.55, 8), (1.0, 0.46, 8)):
        for s in (-1, 1):
            ring("Wheel", R - 0.04, 0.05, (s * 1.0, R, z), wd, root, segs=n, sides=3, rot_y=90)
            for a in ((0, 60, 120) if z < 0 else (45, 135)):
                ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
                seg("Spoke", (s * 1.0, R + (R - 0.06) * sa, z + (R - 0.06) * ca),
                    (s * 1.0, R - (R - 0.06) * sa, z - (R - 0.06) * ca), 0.04, 0.04, wood, root)
    # drawbar: two shafts to a yoke resting on the ground
    for s in (-1, 1):
        seg("Shaft", (s * 0.45, 0.72, 1.4), (s * 0.08, 0.06, 3.15), 0.08, 0.08, wood, root)
    # hay heaped over the rails, a fallen tuft and a pitchfork
    hay = [m("hay_d"), m("hay"), m("hay_l")]
    blob("Hay", (0.95, 0.42, 1.55), (0, 1.22, -0.1), hay, root, seed=7, jit=0.12, subdiv=1)
    patch("Hay_Loose", 0.35, (0.75, 0, -1.4), m("hay_d"), root, n=6, seed=3, h=0.04)
    seg("Fork_Handle", (0.25, 1.35, 0.3), (-0.3, 1.82, 0.85), 0.04, 0.04, wl, root)
    box("Fork_Head", (0.2, 0.04, 0.04), (0.28, 1.31, 0.27), m("iron"), root, bevel=0, rot=(0, -45, 0))
    bev.kit.col("Cart", (2.0, 1.6, 3.4), (0, 0.8, 0), root)
    return root


PROPS = {
    "car": car,
    "Wreck_Burned": Wreck_Burned,
    "Wreck_Flipped": Wreck_Flipped,
    "Wreck_Pickup": Wreck_Pickup,
    "Cart_Overturned": Cart_Overturned,
    "Bike_KidsFallen": Bike_KidsFallen,
    "bicycle": bicycle,
    "hay_cart": hay_cart,
}
BUDGET = {"car": 1200, "Car_Kombi": 1200, "Car_Small": 1200, "Car_Van": 1200, "Wreck_Kombi": 1200,
          "Wreck_Van": 1200, "Wreck_Burned": 1200, "Wreck_Flipped": 1200, "Wreck_Pickup": 1200}
