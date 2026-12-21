"""kit2 Familie "street": Zäune, Mauern, Straßenmöbel, Dorfkram (Plan 2026-12-21-prop-kit-neu, Task 3).

Überschreibt aus make_suburbs_props: fence_wood, fence_wire, lamp, mailbox, trash_bin, bench, roadblock, fountain;
aus make_suburbs_life: RoadSign_Bent, Cones, Dumpster, BusStop_Wreck, Billboard_Torn, Lantern_Post;
aus make_valeria_kit: well, fence_rural, trough, sign_valeria.
Neue Rand-Props (in suburbs_life.fbx): Wall_Garden, Wall_Stone, Gate_Garden, Pole_Power, Hydrant, Sign_Street,
Mailbox_Row, Bins_Group.

Konvention wie kit2/bev.py: Unity-Achsen (x rechts, y oben, z vorne), Ursprung Mitte der Grundfläche am Boden.
Zaunlatten warm hell (Creme/Holz), nicht grau-weiß: im Schatten wirkte Weiß blau-grau.
"""
import math
import random

import bmesh
from mathutils import Vector

import lp
from kit2 import bev
from kit2.bev import box, cyl, prism, blob, patch, loft, grp, settle

# ---------------------------------------------------------------- Farben (eigene Schlüssel st_*)
P = dict(
    fence_w="#F0E2BF", fence_c="#E3CFA2", fence_b="#B8946A",
    post="#5E4430", post_d="#463222", rail="#6E5038",
    wood="#8A6440", wood_d="#4A3424", wood_m="#6E5038", wood_l="#A98458", wood_g="#9A8A70",
    iron="#3A3A3C", iron_l="#58595C", steel="#8A8F96", steel_d="#5A6068", rust="#7A4A32", rust_d="#5A3424",
    conc="#A8A396", conc_d="#87827A", conc_l="#BDB7A8",
    stone="#A39A8A", stone_d="#80786C", stone_l="#BDB3A0", stone_g="#8E8E84",
    plaster="#D8C8A4", plaster_d="#BCA985", brick="#8A4F3B", brick_d="#6E3E30",
    moss="#5D6B35", leaf="#4F7A30", leaf_l="#7A9E40",
    red="#B2473C", red_d="#8A3530", white="#E8E0CC", yel="#D2A93B", yel_d="#A8842C", orange="#D2692B",
    teal="#3F5A6B", teal_d="#2F4552", bag="#2B2B2B", bag_l="#45464A", paper="#CFC5A8", blue="#3F6A93",
    blue_d="#2F5070", glass="#2E3A44", glass_l="#5C7480", water="#4F7F8C", water_d="#3F6A74", algae="#5A6B3E",
    tire="#2B2D31", beige="#C9C3B4", ink="#2A2622", sign="#C9A24A", sign_d="#A9853A",
    bin_g="#5E6266", bin_gd="#46494D", bin_b="#3F5F86", bin_bd="#2F4866", bin_br="#6A4A32", bin_brd="#4E3624",
    roof="#55504A", roof_d="#433F3A", soil="#4A3A2A", rope="#B8A47A",
)


def m(key):
    return bev.mat("st_" + key, P[key])


def col(name, size, center, parent):
    return bev.kit.col(name, size, center, parent)


def _b(p):
    """Unity-Punkt -> Blender-Punkt."""
    return Vector((-p[0], -p[2], p[1]))


def bars(name, segs, w, mat, parent, sides=4, caps=True, up=(0, 0, 1), d=None):
    """Mehrere Stäbe in EINEM Mesh. segs = [(p0, p1), ...] in Unity-Punkten (relativ zum Parent).
    sides=4: Rechteck w (quer) x d (entlang up), sides=3: dünne Drähte (Dreieck, ohne Kappen)."""
    d = w if d is None else d
    bm = bmesh.new()
    upv = Vector(up)
    for p0, p1 in segs:
        a, b = Vector(p0), Vector(p1)
        t = (b - a).normalized()
        ref = upv if abs(t.dot(upv)) < 0.95 else Vector((1, 0, 0))
        u = t.cross(ref).normalized()
        v = u.cross(t).normalized()
        if sides == 4:
            ring = [u * w / 2 + v * d / 2, -u * w / 2 + v * d / 2, -u * w / 2 - v * d / 2, u * w / 2 - v * d / 2]
        else:
            ring = [(u * math.cos(2 * math.pi * i / sides) + v * math.sin(2 * math.pi * i / sides)) * w / 2
                    for i in range(sides)]
        r0 = [bm.verts.new(_b(a + o)) for o in ring]
        r1 = [bm.verts.new(_b(b + o)) for o in ring]
        n = len(ring)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([r0[i], r0[j], r1[j], r1[i]])
        if caps:
            bm.faces.new(list(reversed(r0)))
            bm.faces.new(r1)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, mat, (0, 0, 0), (0.0, 0.0, 0.0), parent)


def quads(name, rects, mat, parent):
    """Flache Rechtecke (aufgemalte Schrift/Streifen) in EINEM Mesh: rects = [(p0, p1, w), ...] in der x-y-Ebene bei z."""
    bm = bmesh.new()
    for (x0, y0, z), (x1, y1, _), w in rects:
        a, b = Vector((x0, y0, z)), Vector((x1, y1, z))
        t = (b - a).normalized()
        n = Vector((-t.y, t.x, 0)) * w / 2
        ext = t * w / 2
        vs = [bm.verts.new(_b(p)) for p in (a - ext - n, b + ext - n, b + ext + n, a - ext + n)]
        f = bm.faces.new(vs)
        f.normal_update()
    for f in bm.faces:
        if f.normal.y > 0:          # Blender -y = Unity +z: Vorderseite nach vorne
            f.normal_flip()
    return bev._obj(name, bm, mat, (0, 0, 0), (0.0, 0.0, 0.0), parent)


# Blockbuchstaben als Striche im Feld 0..1 (Breite) x 0..1 (Höhe)
GLYPH = {
    "A": [((0, 0), (0.5, 1)), ((0.5, 1), (1, 0)), ((0.22, 0.38), (0.78, 0.38))],
    "D": [((0, 0), (0, 1)), ((0, 1), (0.65, 1)), ((0.65, 1), (1, 0.7)), ((1, 0.7), (1, 0.3)), ((1, 0.3), (0.65, 0)),
          ((0.65, 0), (0, 0))],
    "E": [((0, 0), (0, 1)), ((0, 1), (1, 1)), ((0, 0.5), (0.8, 0.5)), ((0, 0), (1, 0))],
    "G": [((1, 1), (0, 1)), ((0, 1), (0, 0)), ((0, 0), (1, 0)), ((1, 0), (1, 0.45)), ((1, 0.45), (0.55, 0.45))],
    "I": [((0.5, 0), (0.5, 1))],
    "L": [((0, 1), (0, 0)), ((0, 0), (1, 0))],
    "N": [((0, 0), (0, 1)), ((0, 1), (1, 0)), ((1, 0), (1, 1))],
    "O": [((0, 0), (0, 1)), ((0, 1), (1, 1)), ((1, 1), (1, 0)), ((1, 0), (0, 0))],
    "P": [((0, 0), (0, 1)), ((0, 1), (1, 1)), ((1, 1), (1, 0.5)), ((1, 0.5), (0, 0.5))],
    "R": [((0, 0), (0, 1)), ((0, 1), (1, 1)), ((1, 1), (1, 0.52)), ((1, 0.52), (0, 0.52)), ((0.35, 0.52), (1, 0))],
    "S": [((1, 1), (0, 1)), ((0, 1), (0, 0.5)), ((0, 0.5), (1, 0.5)), ((1, 0.5), (1, 0)), ((1, 0), (0, 0))],
    "T": [((0, 1), (1, 1)), ((0.5, 1), (0.5, 0))],
    "U": [((0, 1), (0, 0)), ((0, 0), (1, 0)), ((1, 0), (1, 1))],
    "V": [((0, 1), (0.5, 0)), ((0.5, 0), (1, 1))],
    "W": [((0, 1), (0.25, 0)), ((0.25, 0), (0.5, 0.6)), ((0.5, 0.6), (0.75, 0)), ((0.75, 0), (1, 1))],
    "K": [((0, 0), (0, 1)), ((0, 0.45), (1, 1)), ((0.3, 0.6), (1, 0))],
    "H": [((0, 0), (0, 1)), ((1, 0), (1, 1)), ((0, 0.5), (1, 0.5))],
}


def text_segs(text, cx, cy, z, h, w, gap):
    """Striche für Text, zentriert um (cx, cy). Rückgabe [(p0, p1), ...] (Unity-Punkte)."""
    n = len(text)
    total = n * w + (n - 1) * gap
    x0 = cx - total / 2
    out = []
    for i, ch in enumerate(text):
        lx = x0 + i * (w + gap)
        for (ax, ay), (bx, by) in GLYPH.get(ch, []):
            # von vorne gesehen liegt Unity +x links: Text läuft von +x nach -x
            out.append(((2 * cx - (lx + ax * w), cy - h / 2 + ay * h, z), (2 * cx - (lx + bx * w), cy - h / 2 + by * h, z)))
    return out


def raised_text(name, text, cx, cy, z, h, w, gap, t, depth, mat, parent):
    segs = text_segs(text, cx, cy, z + depth / 2, h, w, gap)
    return bars(name, segs, t, mat, parent, sides=4, caps=True, up=(0, 0, 1), d=depth)


def flat_text(name, text, cx, cy, z, h, w, gap, t, mat, parent):
    segs = text_segs(text, cx, cy, z, h, w, gap)
    return quads(name, [(a, b, t) for a, b in segs], mat, parent)


def tufts(parent, spots, seed=3):
    """Grasbüschel (je 3 Spitzen, 3-seitig)."""
    rng = random.Random(seed)
    for x, z in spots:
        for k in range(3):
            hh = 0.3 + rng.uniform(-0.05, 0.05)
            cyl("Grass", 0.04, hh, (x + rng.uniform(-0.05, 0.05), hh / 2 - 0.01, z + rng.uniform(-0.04, 0.04)),
                m("leaf_l") if k % 2 else m("leaf"), parent, verts=3, r2=0.0,
                rot=(rng.uniform(-14, 14), rng.uniform(0, 120), rng.uniform(-14, 14)))


def picket(name, x, y, z, h, mat, parent, w=0.1, t=0.024, tilt=0.0, broken=False):
    """Zaunlatte mit Spitze, Fläche zeigt nach vorne (+z). Unten bei y."""
    prof = [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h - 0.06)] if broken else \
        [(-w / 2, 0), (w / 2, 0), (w / 2, h - 0.09), (0, h), (-w / 2, h - 0.09)]
    return prism(name, prof, t / 2, (x, y, z), mat, parent, rot=(tilt, 90, 0))


# ================================================================ make_suburbs_props

def fence_wood():
    r = lp.empty("Fence_Wood")
    post, rail = m("post"), m("rail")
    tones = [m("fence_w"), m("fence_c"), m("fence_w"), m("fence_b"), m("fence_w"), m("fence_c"), m("fence_w")]
    for x in (-0.94, 0.94):
        box("Post", (0.11, 1.0, 0.11), (x, 0.5, -0.02), post, r, bevel=0.015)
        cyl("Post_Cap", 0.085, 0.08, (x, 1.04, -0.02), m("fence_c"), r, verts=4, r2=0.0, rot_y=45)
    box("Rail", (1.8, 0.07, 0.04), (0, 0.3, -0.055), rail, r, bevel=0)
    box("Rail", (1.8, 0.07, 0.04), (0, 0.76, -0.055), rail, r, bevel=0, rot=(0, 0, 1.2))
    for i in range(7):
        x = -0.78 + i * 0.26
        hh = 0.6 if i == 2 else 0.92
        picket("Slat", x, 0.06, 0.0, hh, tones[i], r, broken=(i == 2), tilt=(7 if i == 5 else 0))
    box("Moss", (0.15, 0.1, 0.15), (-0.94, 0.05, -0.02), m("moss"), r, bevel=0)
    col("Fence", (2.0, 1.0, 0.15), (0, 0.5, 0), r)
    return r


def fence_wire():
    r = lp.empty("Fence_Wire")
    steel, wire = m("steel"), m("steel_d")
    for x in (-0.96, 0.96):
        cyl("Post", 0.035, 1.22, (x, 0.61, 0), steel, r, verts=6)
        cyl("Post_Cap", 0.045, 0.04, (x, 1.24, 0), m("iron_l"), r, verts=6)
    cyl("Rail", 0.022, 1.92, (0, 1.17, 0), steel, r, verts=6, rot=(0, 0, 90))
    # Maschendraht: Diagonalen in beide Richtungen, leicht durchgebeult
    x0, x1, y0, y1, s = -0.94, 0.94, 0.07, 1.15, 0.24
    segs = []

    def bulge(x, y):
        return 0.02 * math.exp(-((x - 0.35) ** 2 / 0.18 + (y - 0.45) ** 2 / 0.12))

    for sign in (1, -1):
        c = (x0 - sign * y1) if sign > 0 else (x0 + y0)
        cmax = (x1 - sign * y0) if sign > 0 else (x1 + y1)
        while c <= cmax + 1e-6:
            pts = []
            for y in (y0, y1):
                x = c + sign * y
                if x0 <= x <= x1:
                    pts.append((x, y))
            for x in (x0, x1):
                y = (x - c) * sign
                if y0 <= y <= y1:
                    pts.append((x, y))
            pts = sorted(set((round(px, 4), round(py, 4)) for px, py in pts))
            if len(pts) >= 2:
                (ax, ay), (bx, by) = pts[0], pts[-1]
                segs.append(((ax, ay, bulge(ax, ay)), (bx, by, bulge(bx, by))))
            c += s
    bars("Deco_Wire", segs, 0.014, wire, r, sides=3, caps=False)
    bars("Wire_Tension", [((-0.96, 0.07, 0), (0.96, 0.09, 0))], 0.012, wire, r, sides=3, caps=False)
    box("Sign_Plate", (0.32, 0.2, 0.01), (-0.45, 0.82, 0.03), m("white"), r, bevel=0, rot=(0, 0, -4))
    box("Sign_Band", (0.32, 0.05, 0.012), (-0.45, 0.82, 0.032), m("red"), r, bevel=0, rot=(0, 0, -4))
    box("Rust", (0.05, 0.25, 0.05), (0.96, 0.15, 0), m("rust"), r, bevel=0)
    col("Fence", (2.0, 1.2, 0.1), (0, 0.6, 0), r)
    return r


def lamp():
    r = lp.empty("Lamp")
    iron, iron_l = m("iron"), m("iron_l")
    box("Base", (0.24, 0.32, 0.24), (0, 0.16, 0), iron_l, r, bevel=0.025, taper=0.85)
    cyl("Pole", 0.07, 3.66, (0, 2.15, 0), iron, r, verts=8, r2=0.05)
    cyl("Collar", 0.085, 0.08, (0, 0.36, 0), iron_l, r, verts=8)
    cyl("Collar", 0.065, 0.06, (0, 2.6, 0), iron_l, r, verts=8)
    box("Hatch", (0.07, 0.18, 0.03), (0, 0.6, 0.075), iron_l, r, bevel=0)
    box("Rust", (0.1, 0.5, 0.02), (0.02, 0.9, 0.066), m("rust"), r, bevel=0)
    bars("Arm", [((0, 3.72, 0), (0, 3.93, 0.22)), ((0, 3.93, 0.22), (0, 3.96, 0.62))], 0.06, iron, r)
    bars("Arm_Brace", [((0, 3.45, 0), (0, 3.9, 0.35))], 0.03, iron, r)
    box("Deco_LampHead", (0.34, 0.16, 0.5), (0, 3.86, 0.8), iron, r, bevel=0.02, taper=0.6)
    box("Deco_LampGlow", (0.28, 0.03, 0.42), (0, 3.765, 0.8), bev.mat("Glow_lamp", "#FFE3A6"), r, bevel=0)
    lp.empty("Light", bev.U(0, 3.6, 0.8), parent=r)
    col("Pole", (0.25, 4.0, 0.25), (0, 2.0, 0), r)
    return r


def mailbox():
    r = lp.empty("Mailbox")
    box("Post", (0.09, 0.98, 0.09), (0, 0.49, -0.02), m("wood_m"), r, bevel=0.015)
    box("Bracket", (0.26, 0.04, 0.3), (0, 0.97, 0), m("iron"), r, bevel=0)
    yel, yel_d = m("yel"), m("yel_d")
    box("Box", (0.34, 0.26, 0.4), (0, 1.12, 0), yel, r, bevel=0.03)
    prism("Lid", [(-0.22, 0), (0.22, 0), (0.22, 0.05), (-0.22, 0.1)], 0.18, (0, 1.25, 0), yel_d, r, bevel=0.01)
    box("Slot", (0.2, 0.025, 0.01), (0, 1.17, 0.2), m("ink"), r, bevel=0)
    box("Letter", (0.13, 0.07, 0.005), (0.03, 1.19, 0.205), m("paper"), r, bevel=0, rot=(0, 0, 10))
    box("Horn", (0.1, 0.06, 0.01), (0, 1.06, 0.2), m("ink"), r, bevel=0)
    box("Rust", (0.01, 0.1, 0.14), (0.171, 1.05, -0.08), m("rust"), r, bevel=0)
    box("Rust", (0.12, 0.04, 0.01), (-0.08, 1.0, 0.201), m("rust_d"), r, bevel=0)
    return r


def trash_bin():
    r = lp.empty("TrashBin")
    g, gd = bev.mat("st_bin_green", "#3E5C48"), bev.mat("st_bin_greend", "#2E4636")
    cyl("Foot", 0.29, 0.05, (0, 0.025, 0), gd, r, verts=10)
    cyl("Bin", 0.29, 0.92, (0, 0.5, 0), g, r, verts=10, r2=0.32)
    for y in (0.3, 0.8):
        cyl("Band", 0.31 if y < 0.5 else 0.325, 0.045, (0, y, 0), gd, r, verts=10)
    blob("Bag", (0.22, 0.12, 0.2), (0.06, 0.98, 0.05), [m("bag"), m("bag_l"), m("bag_l")], r, seed=4, subdiv=1)
    lid = grp("LidPivot", r, (0, 0.98, -0.3), rot=(-12, 0, 0))
    cyl("Lid", 0.335, 0.06, (0, 0.03, 0.3), gd, lid, verts=10, bevel=0.015)
    box("Handle", (0.16, 0.04, 0.05), (0, 0.08, 0.32), m("iron"), lid, bevel=0)
    box("Decal", (0.2, 0.12, 0.01), (0, 0.55, 0.305), m("white"), r, bevel=0, rot=(3, 0, 0))
    box("Rust", (0.1, 0.18, 0.01), (-0.18, 0.2, 0.25), m("rust"), r, bevel=0, rot=(0, -35, 0))
    col("Bin", (0.65, 1.1, 0.65), (0, 0.55, 0), r)
    return r


def bench():
    r = lp.empty("Bench")
    iron = m("iron")
    for x in (-0.78, 0.78):
        segs = [((x, 0, 0.21), (x, 0.62, 0.23)),        # Vorderbein bis Armlehne
                ((x, 0, -0.2), (x, 0.9, -0.25)),        # Hinterbein/Rückenstütze
                ((x, 0.41, 0.22), (x, 0.41, -0.22)),    # Sitzträger
                ((x, 0.63, 0.25), (x, 0.66, -0.23))]    # Armlehne
        bars("Frame", segs, 0.05, iron, r, up=(1, 0, 0))
        box("Foot", (0.08, 0.03, 0.12), (x, 0.015, 0.21), iron, r, bevel=0)
        box("Foot", (0.08, 0.03, 0.12), (x, 0.015, -0.2), iron, r, bevel=0)
    tones = [m("wood"), m("wood_l"), m("wood_m")]
    for i, z in enumerate((0.17, 0.03, -0.11)):
        box("Seat", (1.8, 0.04, 0.12), (0, 0.45, z), tones[i], r, bevel=0.012)
    box("Back", (1.8, 0.11, 0.035), (0, 0.65, -0.22), m("wood_m"), r, bevel=0.01, rot=(-8, 0, 0))
    # oberes Rückenbrett gebrochen: linke Hälfte hängt
    box("Back", (1.0, 0.11, 0.035), (0.4, 0.83, -0.245), m("wood"), r, bevel=0.01, rot=(-8, 0, 0))
    box("Back_Broken", (0.75, 0.11, 0.035), (-0.5, 0.75, -0.24), m("wood_l"), r, bevel=0.01, rot=(-8, 0, -11))
    box("Moss", (0.3, 0.012, 0.08), (0.55, 0.475, -0.11), m("moss"), r, bevel=0)
    col("Bench", (1.8, 0.9, 0.6), (0, 0.45, 0), r)
    return r


def roadblock():
    r = lp.empty("Roadblock")
    conc, conc_d, conc_l = m("conc"), m("conc_d"), m("conc_l")
    prof = [(-0.4, 0), (0.4, 0), (0.4, 0.09), (0.2, 0.33), (0.17, 1.08), (-0.17, 1.08), (-0.2, 0.33), (-0.4, 0.09)]
    tone = lambda f: 2 if f.normal.y > 0.8 else (1 if abs(f.normal.y) > 0.3 and f.normal.y > 0 else 0)
    prism("Body", prof, 1.32, (-0.14, 0, 0), [conc, conc_d, conc_l], r, bevel=0.02, tone=tone)
    # abgeschlagenes Ende rechts: niedriger Stumpf, Bewehrung schaut raus
    stump = [(-0.4, 0), (0.4, 0), (0.4, 0.09), (0.2, 0.33), (0.18, 0.62), (0.05, 0.74), (-0.18, 0.66), (-0.2, 0.33),
             (-0.4, 0.09)]
    prism("Stump", stump, 0.16, (1.34, 0, 0), conc_d, r, bevel=0.015)
    bars("Rebar", [((1.25, 0.7, 0.08), (1.42, 1.0, 0.12)), ((1.25, 0.72, -0.08), (1.48, 0.9, -0.14))], 0.025, m("rust"), r)
    for s in (1, -1):
        for i in range(4):
            x = -1.15 + i * 0.62
            box("Deco_Stripe", (0.26, 0.55, 0.012), (x, 0.72, s * 0.19), m("red"), r, bevel=0, rot=(s * -2.3, 0, 0))
    bars("Loop", [((-0.9, 1.08, 0), (-0.9, 1.14, 0)), ((0.6, 1.08, 0), (0.6, 1.14, 0))], 0.05, m("rust_d"), r)
    box("Chip", (0.18, 0.12, 0.14), (1.62, 0.06, 0.25), conc_l, r, bevel=0.02, rot=(8, 30, 5))
    box("Chip", (0.12, 0.08, 0.1), (1.58, 0.04, -0.3), conc, r, bevel=0.015, rot=(-6, -20, 0))
    box("Moss", (0.6, 0.06, 0.02), (-0.9, 0.04, 0.405), m("moss"), r, bevel=0)
    box("Graffiti", (0.5, 0.04, 0.012), (0.2, 0.5, -0.275), m("blue"), r, bevel=0, rot=(-35, 0, 12))
    col("Block", (3.0, 1.1, 0.8), (0, 0.55, 0), r)
    return r


def fountain():
    r = lp.empty("Fountain")
    st, st_d, st_l = m("stone_l"), m("stone_d"), m("stone")
    cyl("Step", 1.5, 0.12, (0, 0.06, 0), st_d, r, verts=8, bevel=0.03, rot_y=22.5)
    cyl("Basin", 1.38, 0.42, (0, 0.33, 0), st, r, verts=8, rot_y=22.5)
    cyl("Deco_Water", 1.22, 0.04, (0, 0.52, 0), m("water"), r, verts=8, rot_y=22.5)
    # Beckenrand aus 8 Steinbalken
    ap = 1.3                                             # Apothem der Randmitte
    side = 2 * 1.4 * math.tan(math.radians(22.5)) + 0.02
    for i in range(8):
        a = i * 45.0
        x, z = ap * math.sin(math.radians(a)), ap * math.cos(math.radians(a))
        box("Rim", (side, 0.12, 0.18), (x, 0.6, z), st_l if i % 2 else st, r, bevel=0, rot_y=a)
    box("Rim_Crack", (0.04, 0.3, 0.02), (0.5, 0.36, 1.27), m("stone_g"), r, bevel=0, rot_y=22.5)
    box("Moss", (0.7, 0.08, 0.04), (-0.6, 0.16, 1.32), m("moss"), r, bevel=0, rot_y=-22.5)
    box("Pedestal", (0.5, 0.2, 0.5), (0, 0.6, 0), st_d, r, bevel=0.03)
    cyl("Column", 0.18, 0.86, (0, 1.12, 0), st_l, r, verts=8, r2=0.15)
    cyl("Bowl", 0.3, 0.2, (0, 1.6, 0), st, r, verts=8, r2=0.55, rot_y=22.5)
    cyl("Bowl_Water", 0.48, 0.02, (0, 1.7, 0), m("water_d"), r, verts=8, rot_y=22.5)
    cyl("Finial", 0.08, 0.18, (0, 1.79, 0), st_l, r, verts=6, r2=0.03)
    box("Algae", (0.5, 0.03, 0.5), (0.35, 0.53, -0.35), m("algae"), r, bevel=0, rot_y=20)
    box("Fallen", (0.5, 0.11, 0.17), (1.05, 0.18, 1.08), st, r, bevel=0.02, rot=(0, 30, 8))
    col("Fountain", (3.0, 1.6, 3.0), (0, 0.8, 0), r)
    return r


# ================================================================ make_suburbs_life (fn(r))

def RoadSign_Bent(r):
    """Stoppschild, Mast verbogen."""
    grey = m("steel")
    box("Foot", (0.2, 0.08, 0.2), (0, 0.04, 0), m("conc_d"), r, bevel=0.02)
    bars("Pole", [((0, 0, 0), (0, 1.4, 0)), ((0, 1.4, 0), (0, 2.1, 0.4))], 0.065, grey, r)
    box("Clamp", (0.1, 0.05, 0.1), (0, 1.1, 0), m("iron"), r, bevel=0)
    box("Rust", (0.075, 0.3, 0.075), (0, 0.25, 0), m("rust"), r, bevel=0)
    g = grp("Plate", r, (0, 2.1, 0.4), rot=(-35, 0, 8))
    cyl("Sign_Back", 0.34, 0.025, (0, 0.1, 0.01), m("white"), g, verts=8, rot=(90, 0, 22.5))
    cyl("Sign", 0.3, 0.03, (0, 0.1, 0.025), m("red"), g, verts=8, rot=(90, 0, 22.5))
    flat_text("Deco_Bar", "STOP", 0, 0.1, 0.042, 0.13, 0.085, 0.03, 0.022, m("white"), g)
    box("Dent", (0.12, 0.08, 0.005), (0.14, -0.06, 0.041), m("red_d"), g, bevel=0, rot=(0, 0, 25))


def Cones(r):
    for x, z, down in ((-0.2, 0, False), (0.3, 0.1, True)):
        g = grp("Cone", r, (x, 0.0 if not down else 0.18, z), rot=(0, 0, 90) if down else (0, 0, 0))
        box("Base", (0.4, 0.045, 0.4), (0, 0.0225, 0), m("iron"), g, bevel=0.012)
        cyl("Body", 0.16, 0.58, (0, 0.33, 0), m("orange"), g, verts=8, r2=0.03)
        cyl("Deco_Band", 0.124, 0.08, (0, 0.33, 0), m("white"), g, verts=8, r2=0.103)
        cyl("Deco_Band", 0.083, 0.06, (0, 0.5, 0), m("white"), g, verts=8, r2=0.066)
        box("Scuff", (0.1, 0.06, 0.01), (0.05, 0.16, 0.133), m("bag_l"), g, bevel=0, rot=(14, 0, 0))
        if down:
            settle(g)


def Dumpster(r):
    teal, teal_d = m("teal"), m("teal_d")
    box("Body", (1.84, 0.98, 1.04), (0, 0.62, 0), teal, r, bevel=0.03, taper=1.03)
    box("Deco_Rim", (1.96, 0.08, 1.14), (0, 1.13, 0), m("iron"), r, bevel=0)
    for x in (-0.6, 0.0, 0.6):
        box("Rib", (0.07, 0.8, 0.04), (x, 0.6, 0.54), teal_d, r, bevel=0)
    for s in (-1, 1):
        box("Pocket", (0.06, 0.16, 0.5), (s * 0.96, 0.85, 0), m("iron"), r, bevel=0)
        for z in (-0.42, 0.42):
            cyl("Wheel", 0.07, 0.05, (s * 0.78, 0.07, z), m("tire"), r, verts=6, rot=(0, 0, 90))
    box("Lid", (0.93, 0.05, 1.12), (-0.47, 1.2, 0), teal_d, r, bevel=0.01, rot=(4, 0, -3))
    box("Lid", (0.95, 0.05, 1.1), (0.5, 1.3, -0.25), teal, r, bevel=0.01, rot=(-25, 0, 0))
    blob("Deco_Trash", (0.36, 0.2, 0.3), (0.35, 1.16, 0.1), [m("bag"), m("bag_l"), m("bag_l")], r, seed=2, subdiv=1)
    blob("Deco_Trash", (0.24, 0.12, 0.2), (-0.2, 1.3, -0.1), [m("bag"), m("bag"), m("bag_l")], r, seed=6, subdiv=1)
    blob("Deco_Spill", (0.28, 0.15, 0.22), (0.3, 0.12, 0.78), [m("bag"), m("bag_l"), m("bag_l")], r, seed=8, subdiv=1,
         squash_below=-0.06)
    box("Deco_Spill", (0.3, 0.02, 0.24), (-0.5, 0.01, 0.85), m("paper"), r, bevel=0, rot_y=-15)
    box("Deco_Spill", (0.16, 0.02, 0.12), (-0.15, 0.01, 0.75), m("paper"), r, bevel=0, rot_y=30)
    box("Deco_Stripe", (1.6, 0.1, 0.012), (0, 0.85, 0.53), m("yel"), r, bevel=0)
    box("Rust", (0.4, 0.2, 0.012), (-0.6, 0.3, 0.53), m("rust"), r, bevel=0)
    box("Rust", (0.012, 0.3, 0.4), (0.935, 0.35, -0.2), m("rust_d"), r, bevel=0)
    col("Dumpster", (1.9, 1.3, 1.1), (0, 0.65, 0), r)


def BusStop_Wreck(r):
    """Zerschlagenes Wartehäuschen: Dach hängt, Rückwand nur Rahmen, Plakat halb ab."""
    st, st_d, gl = m("steel"), m("steel_d"), m("glass_l")
    for x in (-1.5, 1.5):
        box("Post", (0.08, 2.4, 0.08), (x, 1.2, -0.5), st, r, bevel=0.012)
    box("Roof", (3.3, 0.07, 1.3), (0, 2.5, -0.1), m("iron_l"), r, bevel=0.015, rot=(6, 0, -3))
    box("Roof_Edge", (3.3, 0.14, 0.04), (0.05, 2.45, 0.54), st_d, r, bevel=0, rot=(6, 0, -3))
    box("Roof_Rust", (0.9, 0.02, 0.6), (-0.6, 2.56, -0.2), m("rust"), r, bevel=0, rot=(6, 0, -3))
    bars("Deco_Frame", [((-1.5, 0.4, -0.5), (1.5, 0.4, -0.5)), ((-1.5, 2.15, -0.5), (1.5, 2.15, -0.5)),
                        ((-0.07, 0.4, -0.5), (-0.07, 2.15, -0.5))], 0.05, st_d, r)
    # linke Scheibe gesplittert (gezackte Oberkante), rechte fehlt
    shard = [(-0.7, 0), (0.7, 0), (0.7, 0.9), (0.45, 1.25), (0.2, 0.85), (-0.1, 1.55), (-0.35, 1.1), (-0.7, 1.7)]
    prism("Back", shard, 0.012, (-0.78, 0.42, -0.5), gl, r, rot=(0, 90, 0))
    box("Deco_Poster", (1.2, 1.6, 0.03), (0.8, 1.2, -0.47), m("paper"), r, bevel=0)
    box("Deco_PosterRed", (0.7, 0.5, 0.035), (0.6, 1.5, -0.46), m("red"), r, bevel=0)
    box("Deco_PosterTear", (0.3, 0.7, 0.04), (1.1, 0.8, -0.46), m("paper"), r, bevel=0, rot=(0, 0, 18))
    box("Timetable", (0.3, 0.4, 0.03), (1.5, 1.6, -0.44), m("white"), r, bevel=0)
    box("Timetable_Head", (0.3, 0.08, 0.035), (1.5, 1.78, -0.44), m("blue"), r, bevel=0)
    box("Seat", (2.0, 0.04, 0.17), (0, 0.5, -0.11), m("wood"), r, bevel=0.01)
    box("Seat", (2.0, 0.04, 0.17), (0.0, 0.5, -0.3), m("wood_l"), r, bevel=0.01, rot=(0, 0, 3))
    box("Seat", (0.07, 0.5, 0.4), (-0.9, 0.25, -0.2), st, r, bevel=0)
    box("Seat", (0.07, 0.5, 0.4), (0.9, 0.25, -0.2), st, r, bevel=0)
    for x, z, a in ((0.2, 0.6, 20), (-0.4, 0.35, -40), (0.75, 0.2, 70)):
        box("Deco_Glass", (0.22, 0.012, 0.14), (x, 0.006, z), gl, r, bevel=0, rot_y=a)
    solid = col
    solid("Back", (3.0, 1.9, 0.2), (0, 1.0, -0.5), r)
    solid("Seat", (2.0, 0.9, 0.5), (0, 0.45, -0.2), r)


def Billboard_Torn(r):
    st, st_d = m("iron"), m("iron_l")
    for x in (-1.5, 1.5):
        box("Post", (0.2, 2.8, 0.2), (x, 1.4, 0), st, r, bevel=0.02)
        box("Foot", (0.3, 0.1, 0.26), (x, 0.05, 0), m("conc_d"), r, bevel=0.02)
    bars("Brace", [((-1.5, 0.6, 0), (-0.9, 2.7, -0.05)), ((1.5, 0.6, 0), (0.9, 2.7, -0.05))], 0.07, st_d, r)
    box("Panel", (3.8, 1.9, 0.1), (0, 3.65, -0.02), m("beige"), r, bevel=0.02)
    box("Deco_Frame", (3.9, 0.1, 0.16), (0, 4.65, 0), st, r, bevel=0)
    box("Deco_Frame", (3.9, 0.1, 0.16), (0, 2.7, 0), st, r, bevel=0)
    box("Deco_PosterA", (1.5, 1.1, 0.02), (-1.0, 3.9, 0.04), m("blue"), r, bevel=0)
    box("Deco_PosterB", (1.0, 1.4, 0.02), (0.5, 3.6, 0.045), m("red"), r, bevel=0)
    box("Deco_PosterC", (0.9, 0.7, 0.02), (1.3, 4.1, 0.05), m("yel"), r, bevel=0)
    flat_text("Deco_Text", "SALE", -1.0, 4.1, 0.052, 0.3, 0.2, 0.08, 0.06, m("white"), r)
    box("Deco_Tear", (0.5, 0.9, 0.02), (-0.2, 3.3, 0.06), m("paper"), r, bevel=0, rot=(0, 0, 14))
    box("Deco_Hang", (0.35, 0.8, 0.02), (0.1, 2.5, 0.07), m("red"), r, bevel=0, rot=(4, 0, -8))
    box("Walk", (3.8, 0.05, 0.5), (0, 2.65, -0.3), st_d, r, bevel=0)
    bars("Rail", [((-1.9, 2.95, -0.52), (1.9, 2.95, -0.52))], 0.03, st, r)
    for x in (-1.0, 0.0, 1.0):
        bars("Rail", [((x, 2.67, -0.52), (x, 2.95, -0.52))], 0.03, st, r)
    # Leiter am linken Pfosten
    bars("Ladder", [((-1.3, 0.0, -0.25), (-1.3, 2.65, -0.25)), ((-1.0, 0.0, -0.25), (-1.0, 2.65, -0.25))]
         + [((-1.3, y, -0.25), (-1.0, y, -0.25)) for y in (0.5, 1.0, 1.5, 2.0)], 0.035, st_d, r)
    for x in (-1.0, 1.0):
        bars("Lamp_Arm", [((x, 4.7, -0.05), (x, 4.82, 0.05))], 0.04, st, r)
        box("Lamp_Head", (0.3, 0.07, 0.1), (x, 4.82, 0.09), st, r, bevel=0)
    col("Post", (0.3, 2.8, 0.3), (-1.5, 1.4, 0), r)
    col("Post", (0.3, 2.8, 0.3), (1.5, 1.4, 0), r)


def Lantern_Post(r):
    """Holzpfosten mit Haken, Laterne hängt am Pivot Anim_Lantern (schwingt um x, ca. +-10 Grad)."""
    wd, wdd = m("wood"), m("wood_d")
    box("Post", (0.11, 2.2, 0.11), (0, 1.1, 0), wd, r, bevel=0.015)
    box("Post_Top", (0.14, 0.04, 0.14), (0, 2.21, 0), wdd, r, bevel=0)
    box("Stone", (0.2, 0.06, 0.18), (0.02, 0.03, 0.04), m("stone"), r, bevel=0.015, rot_y=15)
    box("Arm", (0.06, 0.06, 0.58), (0, 2.15, 0.25), wd, r, bevel=0.01)
    bars("Brace", [((0, 1.8, 0.04), (0, 2.12, 0.33))], 0.05, wdd, r)
    bars("Hook", [((0, 2.12, 0.5), (0, 2.05, 0.5))], 0.02, m("iron"), r)
    p = grp("Anim_Lantern", r, (0, 2.04, 0.5))
    iron = m("iron")
    bars("Chain", [((0, 0, 0), (0, -0.16, 0))], 0.015, iron, p)
    box("Glass", (0.15, 0.24, 0.15), (0, -0.33, 0), bev.mat("Glow_lantern", "#FFE3A6"), p, bevel=0)
    bars("Cage", [((sx, -0.47, sz), (sx, -0.2, sz)) for sx in (-0.085, 0.085) for sz in (-0.085, 0.085)], 0.025, iron, p)
    cyl("Cap", 0.15, 0.08, (0, -0.16, 0), iron, p, verts=4, r2=0.04, rot_y=45)
    box("Base", (0.21, 0.04, 0.21), (0, -0.48, 0), iron, p, bevel=0.01)
    lp.empty("Light", bev.U(0, -0.33, 0), p)


# ================================================================ make_valeria_kit

def well():
    r = lp.empty("Well")
    st, st_d, st_l = m("stone"), m("stone_d"), m("stone_l")
    cyl("Wall", 1.12, 0.78, (0, 0.39, 0), st_d, r, verts=10)
    cyl("Deco_Water", 1.0, 0.04, (0, 0.7, 0), m("water_d"), r, verts=10)
    rng = random.Random(4)
    for i in range(10):
        a = (i + 0.5) * 36.0
        x, z = 1.06 * math.sin(math.radians(a)), 1.06 * math.cos(math.radians(a))
        box("Coping", (0.68, 0.14 + rng.uniform(-0.02, 0.02), 0.3), (x, 0.84, z), [st, st_l, m("stone_g")][i % 3],
            r, bevel=0, rot_y=a + rng.uniform(-4, 4))
    for i in range(4):
        a = i * 90.0 + 25
        x, z = 1.13 * math.sin(math.radians(a)), 1.13 * math.cos(math.radians(a))
        box("Stone", (0.4, 0.2, 0.08), (x, 0.25 + (i % 3) * 0.17, z), st if i % 2 else st_l, r, bevel=0, rot_y=a)
    box("Moss", (0.5, 0.05, 0.25), (-0.4, 0.92, 0.95), m("moss"), r, bevel=0, rot_y=-22)
    wood = m("wood")
    for s in (-1, 1):
        box("Post", (0.14, 1.95, 0.14), (s * 1.0, 1.4, 0), wood, r, bevel=0.02)
    box("Beam", (2.3, 0.14, 0.14), (0, 2.3, 0), m("wood_m"), r, bevel=0.015)
    cyl("Windlass", 0.09, 1.7, (0, 1.75, 0), m("wood_l"), r, verts=6, rot=(0, 0, 90))
    bars("Crank", [((1.08, 1.75, 0), (1.25, 1.75, 0)), ((1.25, 1.75, 0), (1.25, 1.5, 0)), ((1.25, 1.5, 0), (1.38, 1.5, 0))],
         0.035, m("iron"), r)
    bars("Rope", [((0.3, 1.66, 0), (0.3, 1.3, 0))], 0.025, m("rope"), r, sides=3, caps=False)
    cyl("Bucket", 0.14, 0.26, (0.3, 1.17, 0), m("wood_m"), r, verts=8, r2=0.17)
    cyl("Bucket_Band", 0.165, 0.04, (0.3, 1.25, 0), m("rust"), r, verts=8)
    # Satteldach aus zwei Brettflächen, First quer (x)
    roof = [(-0.84, 0.0), (-0.84, 0.07), (0.0, 0.56), (0.84, 0.07), (0.84, 0.0), (0.0, 0.48)]
    prism("Deco_Roof", roof, 1.3, (0, 2.42, 0), [m("roof"), m("roof_d")], r,
          tone=lambda f: 0 if f.normal.z > 0.05 else 1)
    box("Ridge", (2.64, 0.07, 0.1), (0, 2.99, 0), m("wood_d"), r, bevel=0)
    box("Roof_Patch", (0.5, 0.02, 0.36), (-0.6, 2.75, 0.4), m("wood_g"), r, bevel=0, rot=(30, 0, 4))
    col("Well", (2.6, 1.0, 2.6), (0, 0.5, 0), r)
    return r


def fence_rural():
    r = lp.empty("Fence_Rural")
    wood, wood_d, wood_g = m("wood_m"), m("wood_d"), m("wood_g")
    for x, lean in ((-1.4, 0.03), (1.4, -0.04)):
        loft("Post", [(0, 0.08, 0, 0), (0.7, 0.075, lean * 0.5, 0.01), (1.2, 0.065, lean, 0)], (x, 0, 0), wood_d, r, sides=6)
    loft("Post", [(0, 0.06, 0, 0), (0.95, 0.055, 0.02, -0.01)], (0.05, 0, -0.02), wood_d, r, sides=5)
    cyl("Rail", 0.05, 3.0, (0, 0.92, 0.03), wood, r, verts=6, rot=(0, 2, 90 - 1.5))
    cyl("Rail", 0.045, 1.6, (-0.72, 0.44, 0.03), wood_g, r, verts=6, rot=(0, -2, 90 + 1))
    cyl("Rail", 0.045, 1.5, (0.8, 0.3, 0.04), wood_g, r, verts=6, rot=(0, -2, 90 + 12))   # abgerutscht
    bars("Wire", [((-1.4, 0.92, 0.1), (-1.4, 0.92, -0.08)), ((1.4, 0.92, 0.1), (1.4, 0.92, -0.08))], 0.03, m("rust"), r)
    box("Moss", (0.18, 0.12, 0.18), (1.4, 0.06, 0), m("moss"), r, bevel=0)
    col("Fence", (3.0, 1.2, 0.2), (0, 0.6, 0), r)
    return r


def trough():
    r = lp.empty("Trough")
    wd, wm, wl = m("wood_d"), m("wood_m"), m("wood")
    for s in (-1, 1):
        box("Plank", (2.0, 0.24, 0.06), (0, 0.22, s * 0.31), wd if s < 0 else wm, r, bevel=0.012)
        box("Plank", (2.0, 0.22, 0.06), (0, 0.46, s * 0.32), wl if s < 0 else wd, r, bevel=0.012, rot=(s * 4, 0, 0))
        box("End", (0.06, 0.48, 0.62), (s * 0.95, 0.34, 0), wm, r, bevel=0.012)
        for x in (-0.7, 0.7):
            box("Leg", (0.1, 0.12, 0.66), (x, 0.06, 0), wd, r, bevel=0.01)
    box("Bottom", (1.86, 0.05, 0.6), (0, 0.13, 0), wd, r, bevel=0)
    for x in (-0.5, 0.5):
        bars("Band", [((x, 0.1, 0.35), (x, 0.58, 0.35)), ((x, 0.1, -0.35), (x, 0.58, -0.35))], 0.05, m("rust_d"), r,
             d=0.012, up=(0, 0, 1))
    box("Deco_Water", (1.84, 0.04, 0.54), (0, 0.5, 0), m("water_d"), r, bevel=0)
    box("Algae", (0.6, 0.012, 0.3), (-0.4, 0.52, 0.08), m("algae"), r, bevel=0, rot_y=10)
    box("Moss", (0.5, 0.08, 0.04), (0.5, 0.05, 0.345), m("moss"), r, bevel=0)
    col("Trough", (2.0, 0.6, 0.7), (0, 0.3, 0), r)
    return r


def sign_valeria():
    r = lp.empty("Sign_Valeria")
    wood, wd = m("wood_m"), m("wood_d")
    for x, tilt in ((-0.7, 0), (0.7, 1.5)):
        box("Post", (0.12, 2.0, 0.12), (x, 1.0, 0), wood, r, bevel=0.02, rot=(0, 0, tilt))
    box("Board", (1.8, 0.3, 0.06), (0, 1.75, 0.07), m("sign"), r, bevel=0.012)
    box("Board", (1.8, 0.3, 0.06), (0, 1.45, 0.07), m("sign_d"), r, bevel=0.012, rot=(0, 0, -0.8))
    box("Frame", (1.84, 0.06, 0.08), (0, 1.92, 0.08), wd, r, bevel=0)
    box("Frame", (1.84, 0.06, 0.08), (0, 1.28, 0.08), wd, r, bevel=0)
    box("Roof", (1.88, 0.04, 0.17), (0, 2.02, 0.05), wd, r, bevel=0.01, rot=(-14, 0, 0))
    raised_text("Deco_Letters", "VALERIA", 0, 1.61, 0.1, 0.32, 0.17, 0.055, 0.05, 0.02, m("ink"), r)
    box("Crack", (0.3, 0.015, 0.005), (0.55, 1.42, 0.101), wd, r, bevel=0, rot=(0, 0, -8))
    box("Moss", (0.16, 0.25, 0.14), (-0.7, 0.12, 0), m("moss"), r, bevel=0)
    col("Sign", (1.6, 2.0, 0.2), (0, 1.0, 0), r)
    return r


# ================================================================ neue Rand-Props (make_suburbs_life)

def Wall_Garden(r):
    """Verputzte Gartenmauer, 2 m Stück, Abdeckplatte, Putz stellenweise ab (Ziegel)."""
    box("Plinth", (2.0, 0.14, 0.32), (0, 0.07, 0), m("plaster_d"), r, bevel=0.015)
    box("Body", (2.0, 0.6, 0.28), (0, 0.44, 0), m("plaster"), r, bevel=0.015)
    box("Cap", (2.0, 0.07, 0.36), (0, 0.775, 0), m("conc_l"), r, bevel=0.015)
    box("Brick", (0.34, 0.16, 0.012), (-0.45, 0.38, 0.142), m("brick"), r, bevel=0, rot=(0, 0, 4))
    box("Brick", (0.2, 0.08, 0.012), (-0.36, 0.5, 0.143), m("brick_d"), r, bevel=0)
    box("Brick", (0.012, 0.14, 0.2), (1.0 - 0.0, 0.3, -0.03), m("brick"), r, bevel=0)
    box("Crack", (0.02, 0.3, 0.012), (0.55, 0.5, 0.142), m("plaster_d"), r, bevel=0, rot=(0, 0, 14))
    box("Stain", (0.7, 0.12, 0.012), (0.3, 0.2, 0.142), m("stone_g"), r, bevel=0)
    box("Moss", (0.5, 0.02, 0.12), (-0.6, 0.82, -0.08), m("moss"), r, bevel=0)
    tufts(r, ((0.75, 0.2), (-0.7, -0.2)), seed=31)
    col("Wall", (2.0, 0.81, 0.36), (0, 0.405, 0), r)


def Wall_Stone(r):
    """Trockenmauer aus Bruchstein, 2 m Stück, Steine gehen durch (von beiden Seiten lesbar)."""
    rng = random.Random(17)
    tones = [m("stone"), m("stone_d"), m("stone_l"), m("stone_g")]
    box("Core", (1.96, 0.62, 0.44), (0, 0.31, 0), m("soil"), r, bevel=0, taper=0.8)
    rows = ((0.0, 0.24, 0.54), (0.24, 0.2, 0.48), (0.44, 0.18, 0.42))
    for k, (y0, h, d) in enumerate(rows):
        x = -1.0 + (0.12 if k % 2 else 0.0)
        while x < 0.98:
            w = rng.uniform(0.3, 0.5)
            w = min(w, 1.0 - x)
            if w < 0.12:
                break
            hh = h * rng.uniform(0.88, 1.0)
            box("Stone", (w - 0.03, hh, d * rng.uniform(0.92, 1.0)), (x + w / 2, y0 + hh / 2, rng.uniform(-0.02, 0.02)),
                tones[rng.randrange(4)], r, bevel=0,
                rot=(rng.uniform(-3, 3), rng.uniform(-4, 4), rng.uniform(-4, 4)))
            x += w
        if k == 0:
            box("Stone", (0.12, hh * 0.9, d * 0.9), (-0.94, y0 + hh / 2, 0), tones[1], r, bevel=0)
    for i, x in enumerate((-0.75, -0.25, 0.25, 0.75)):
        box("Cap", (0.46, 0.1, 0.4), (x, 0.67, rng.uniform(-0.02, 0.02)), tones[(i + 2) % 4], r, bevel=0,
            rot=(rng.uniform(-6, 6), rng.uniform(-8, 8), rng.uniform(-5, 5)))
    box("Moss", (0.4, 0.03, 0.3), (0.3, 0.73, 0.02), m("moss"), r, bevel=0, rot_y=8)
    tufts(r, ((-0.5, 0.3), (0.65, -0.3)), seed=33)
    col("Wall", (2.0, 0.72, 0.54), (0, 0.36, 0), r)


def Gate_Garden(r):
    """Gartentor zwischen zwei verputzten Pfeilern (passt zu Wall_Garden), Flügel halb offen nach innen."""
    for x in (-0.8, 0.8):
        box("Pillar", (0.34, 0.98, 0.34), (x, 0.49, 0), m("plaster"), r, bevel=0.02)
        box("Pillar_Cap", (0.4, 0.08, 0.4), (x, 1.02, 0), m("conc_l"), r, bevel=0.015)
    box("Brick", (0.012, 0.2, 0.16), (0.971, 0.35, 0.05), m("brick"), r, bevel=0)
    box("Post_Number", (0.12, 0.12, 0.01), (0.8, 0.8, 0.175), m("blue"), r, bevel=0)
    tones = [m("fence_w"), m("fence_c"), m("fence_w"), m("fence_b")]
    # zwei Flügel: links nach innen, rechts nach außen offen (Durchgang frei, Grundfläche symmetrisch)
    for side, yaw in ((-1, -14), (1, -14)):
        leaf = grp("Gate", r, (side * 0.62, 0, 0.0), rot_y=(yaw if side < 0 else 180 + yaw))
        box("Gate_Rail", (0.6, 0.07, 0.04), (0.31, 0.25, -0.03), m("rail"), leaf, bevel=0)
        box("Gate_Rail", (0.6, 0.07, 0.04), (0.31, 0.74, -0.03), m("rail"), leaf, bevel=0)
        bars("Gate_Brace", [((0.06, 0.27, -0.03), (0.56, 0.72, -0.03))], 0.05, m("rail"), leaf, d=0.035)
        for i in range(4):
            hh = 0.84 if i != (2 if side < 0 else 1) else 0.78
            picket("Gate_Slat", 0.08 + i * 0.15, 0.1, 0.0, hh, tones[(i + (side > 0)) % 4], leaf, w=0.09)
        for y in (0.25, 0.74):
            box("Hinge", (0.12, 0.04, 0.02), (0.05, y, 0.02), m("iron"), leaf, bevel=0)
        if side > 0:
            box("Latch", (0.08, 0.04, 0.03), (0.6, 0.5, 0.02), m("rust"), leaf, bevel=0)
        # Kollision dreht mit dem Flügel (BoxCollider nimmt die lokalen Mesh-Grenzen), sonst läuft man durch
        col("Gate", (0.62, 0.95, 0.1), (0.31, 0.475, -0.01), leaf)
    tufts(r, ((1.0, 0.25), (-1.0, -0.25)), seed=41)
    col("Pillar", (0.34, 1.0, 0.34), (-0.8, 0.5, 0), r)
    col("Pillar", (0.34, 1.0, 0.34), (0.8, 0.5, 0), r)


def Pole_Power(r):
    """Holzmast mit Querträger, drei Isolatoren und Leitungsansätzen (Leitung läuft vorne/hinten weg)."""
    wood, wd = m("wood_g"), m("wood_d")
    cyl("Pole", 0.13, 6.4, (0, 3.2, 0), wood, r, verts=8, r2=0.095)
    cyl("Pole_Foot", 0.14, 0.5, (0, 0.25, 0), wd, r, verts=8, r2=0.13)
    cyl("Pole_Top", 0.1, 0.06, (0, 6.42, 0), m("iron"), r, verts=8)
    box("Crossarm", (1.8, 0.1, 0.1), (0, 6.0, 0), m("wood_m"), r, bevel=0.015)
    bars("Brace", [((-0.08, 5.55, 0.06), (-0.62, 5.97, 0.06)), ((0.08, 5.55, 0.06), (0.62, 5.97, 0.06))], 0.04, m("iron"), r)
    wires = []
    for x in (-0.78, 0.0, 0.78):
        top = 6.05 if x else 6.45
        base = 6.05 if x else 6.42
        if x:
            cyl("Insulator", 0.045, 0.14, (x, 6.12, 0), m("white"), r, verts=6, r2=0.03)
            cyl("Insulator_Disc", 0.065, 0.03, (x, 6.1, 0), m("white"), r, verts=6)
            y = 6.2
        else:
            cyl("Insulator", 0.045, 0.14, (0, 6.53, 0), m("white"), r, verts=6, r2=0.03)
            y = 6.6
        for s in (1, -1):
            wires.append(((x, y, 0), (x, y - 0.12, s * 0.6)))
            wires.append(((x, y - 0.12, s * 0.6), (x, y - 0.2, s * 1.2)))
    bars("Wire", wires, 0.025, m("iron"), r, sides=3, caps=False)
    box("Tag", (0.1, 0.14, 0.012), (0, 1.8, 0.115), m("yel"), r, bevel=0)
    box("Tag_Bolt", (0.04, 0.04, 0.014), (0, 1.84, 0.117), m("ink"), r, bevel=0)
    bars("Step", [((0, y, 0.0), (0.0, y, 0.22 if i % 2 else -0.22)) for i, y in enumerate((2.6, 3.0, 3.4, 3.8))],
         0.025, m("iron"), r, up=(1, 0, 0))
    cyl("Transformer", 0.18, 0.5, (0, 4.8, -0.27), m("steel_d"), r, verts=8)
    cyl("Transformer_Lid", 0.2, 0.05, (0, 5.07, -0.27), m("steel"), r, verts=8)
    box("Moss", (0.3, 0.06, 0.3), (0, 0.03, 0), m("soil"), r, bevel=0)
    col("Pole", (0.3, 6.5, 0.3), (0, 3.25, 0), r)


def Hydrant(r):
    """Überflurhydrant, rot, mit zwei Seitenabgängen und Kappe."""
    red, red_d, wht = m("red"), m("red_d"), m("white")
    cyl("Flange", 0.17, 0.06, (0, 0.03, 0), red_d, r, verts=8, bevel=0.01)
    cyl("Body", 0.12, 0.56, (0, 0.34, 0), red, r, verts=8, r2=0.11)
    cyl("Band", 0.125, 0.06, (0, 0.5, 0), wht, r, verts=8)
    cyl("Hood", 0.14, 0.12, (0, 0.68, 0), red_d, r, verts=8, r2=0.08, bevel=0.01)
    cyl("Nut", 0.04, 0.06, (0, 0.77, 0), m("iron"), r, verts=5)
    for s in (-1, 1):
        cyl("Outlet", 0.05, 0.12, (s * 0.15, 0.42, 0), red, r, verts=6, rot=(0, 0, 90))
        cyl("Outlet_Cap", 0.06, 0.04, (s * 0.22, 0.42, 0), m("steel"), r, verts=6, rot=(0, 0, 90))
    cyl("Outlet", 0.06, 0.1, (0, 0.3, 0.14), red, r, verts=6, rot=(90, 0, 0))
    cyl("Outlet_Cap", 0.07, 0.04, (0, 0.3, 0.2), m("steel"), r, verts=6, rot=(90, 0, 0))
    bars("Chain", [((0.22, 0.38, 0.03), (0.12, 0.25, 0.1))], 0.012, m("iron"), r, sides=3, caps=False)
    box("Rust", (0.08, 0.12, 0.01), (-0.05, 0.2, 0.118), m("rust"), r, bevel=0)
    tufts(r, ((0.18, -0.12),), seed=51)
    col("Hydrant", (0.4, 0.8, 0.35), (0, 0.4, 0), r)


def Sign_Street(r):
    """Straßenschild: Mast mit zwei gekreuzten Namensschildern (weiß, schwarzer Rand, Blockschrift)."""
    cyl("Pole", 0.035, 2.5, (0, 1.25, 0), m("steel"), r, verts=6)
    box("Foot", (0.18, 0.06, 0.18), (0, 0.03, 0), m("conc_d"), r, bevel=0.015)
    box("Rust", (0.075, 0.3, 0.075), (0, 0.2, 0), m("rust"), r, bevel=0)
    # Schild A: zeigt nach vorne
    box("Plate", (0.92, 0.2, 0.025), (0, 2.6, 0.0), m("ink"), r, bevel=0)
    box("Plate_Face", (0.88, 0.16, 0.03), (0, 2.6, 0.0), m("white"), r, bevel=0)
    flat_text("Text", "ALLEE", 0, 2.6, 0.017, 0.09, 0.075, 0.035, 0.018, m("ink"), r)
    # Schild B: quer (zeigt nach rechts), etwas tiefer, verdreht
    g = grp("PlateB", r, (0, 2.37, 0.0), rot_y=-84)
    box("Plate", (0.82, 0.2, 0.025), (0, 0.0, 0.0), m("ink"), g, bevel=0)
    box("Plate_Face", (0.78, 0.16, 0.03), (0, 0.0, 0.0), m("white"), g, bevel=0)
    flat_text("Text", "RING", 0, 0.0, 0.017, 0.09, 0.075, 0.04, 0.018, m("ink"), g)
    box("Bracket", (0.06, 0.1, 0.06), (0, 2.47, 0), m("iron"), r, bevel=0)
    for y in (2.37,):
        box("Clamp", (0.09, 0.05, 0.09), (0, y, 0), m("iron"), r, bevel=0)
    col("Pole", (0.15, 2.7, 0.15), (0, 1.35, 0), r)


def Mailbox_Row(r):
    """Briefkastenreihe auf einem Brett zwischen zwei Pfosten, vier Kästen, einer steht offen."""
    for x in (-0.65, 0.65):
        box("Post", (0.09, 1.05, 0.09), (x, 0.525, -0.08), m("wood_m"), r, bevel=0.015)
    box("Board", (1.5, 0.05, 0.3), (0, 0.9, -0.02), m("wood"), r, bevel=0.012)
    specs = (("yel", "yel_d", 0.32, 0.26, -0.52), ("blue", "blue_d", 0.28, 0.3, -0.18),
             ("steel", "steel_d", 0.3, 0.24, 0.16), ("red", "red_d", 0.3, 0.28, 0.5))
    for i, (c, cd, w, h, x) in enumerate(specs):
        box("Box", (w, h, 0.28), (x, 0.925 + h / 2, 0), m(c), r, bevel=0.02, rot_y=(4 if i == 2 else 0))
        prism("Lid", [(-0.15, 0), (0.15, 0), (0.15, 0.03), (-0.15, 0.07)], w / 2 + 0.01, (x, 0.925 + h, 0), m(cd), r)
        box("Slot", (w * 0.55, 0.02, 0.008), (x, 0.925 + h * 0.7, 0.142), m("ink"), r, bevel=0)
        if i == 1:
            box("Door", (w * 0.9, h * 0.5, 0.02), (x - w / 2 + 0.03, 0.95 + h * 0.28, 0.25), m(c), r, bevel=0,
                rot_y=-75)
            box("Letters", (w * 0.7, 0.06, 0.18), (x, 0.96, 0.0), m("paper"), r, bevel=0)
    box("Name", (0.1, 0.04, 0.006), (-0.52, 1.02, 0.143), m("white"), r, bevel=0)
    box("Rust", (0.1, 0.1, 0.006), (0.18, 0.99, 0.143), m("rust"), r, bevel=0)
    box("Paper", (0.2, 0.015, 0.25), (0.3, 0.008, -0.3), m("paper"), r, bevel=0, rot_y=25)
    col("Mailboxes", (1.5, 1.25, 0.35), (0, 0.625, 0), r)


def Bins_Group(r):
    """Drei Mülltonnen (Rest grau, Papier blau, Bio braun), eine mit offenem Deckel, ein Sack daneben."""
    specs = (("bin_g", "bin_gd", -0.64, 0, 0), ("bin_b", "bin_bd", 0.0, 4, -1), ("bin_br", "bin_brd", 0.64, -6, 1))
    for i, (c, cd, x, yaw, lid) in enumerate(specs):
        g = grp("Bin", r, (x, 0, 0), rot_y=yaw)
        box("Body", (0.54, 0.9, 0.66), (0, 0.47, 0), m(c), g, bevel=0.02, taper=1.08)
        box("Rim", (0.6, 0.05, 0.72), (0, 0.93, 0.0), m(cd), g, bevel=0)
        if lid == 1:       # offen, nach hinten geklappt
            box("Lid", (0.6, 0.05, 0.74), (0, 1.25, -0.39), m(cd), g, bevel=0.012, rot=(-95, 0, 0))
        else:
            box("Lid", (0.6, 0.05, 0.74), (0, 0.98 + (0.04 if lid else 0), 0.01), m(cd), g, bevel=0.012,
                rot=(-4 if lid else 0, 0, 0))
        box("Handle", (0.4, 0.04, 0.05), (0, 0.86, -0.37), m(cd), g, bevel=0)
        cyl("Wheel", 0.08, 0.06, (-0.24, 0.08, -0.3), m("tire"), g, verts=6, rot=(0, 0, 90))
        cyl("Wheel", 0.08, 0.06, (0.24, 0.08, -0.3), m("tire"), g, verts=6, rot=(0, 0, 90))
        box("Label", (0.16, 0.1, 0.008), (0, 0.65, 0.348), m("white"), g, bevel=0, rot=(3, 0, 0))
    blob("Bag", (0.22, 0.12, 0.24), (0.64, 0.98, 0.02), [m("bag"), m("bag_l"), m("bag_l")], r, seed=5, subdiv=1)
    box("Paper", (0.18, 0.015, 0.14), (-0.3, 0.008, 0.46), m("paper"), r, bevel=0, rot_y=-20)
    col("Bins", (1.9, 1.05, 0.8), (0, 0.525, 0), r)


PROPS = {
    "fence_wood": fence_wood, "fence_wire": fence_wire, "lamp": lamp, "mailbox": mailbox, "trash_bin": trash_bin,
    "bench": bench, "roadblock": roadblock, "fountain": fountain,
    "RoadSign_Bent": RoadSign_Bent, "Cones": Cones, "Dumpster": Dumpster, "BusStop_Wreck": BusStop_Wreck,
    "Billboard_Torn": Billboard_Torn, "Lantern_Post": Lantern_Post,
    "well": well, "fence_rural": fence_rural, "trough": trough, "sign_valeria": sign_valeria,
    "Wall_Garden": Wall_Garden, "Wall_Stone": Wall_Stone, "Gate_Garden": Gate_Garden, "Pole_Power": Pole_Power,
    "Hydrant": Hydrant, "Sign_Street": Sign_Street, "Mailbox_Row": Mailbox_Row, "Bins_Group": Bins_Group,
}
ADD_TO = {k: "make_suburbs_life" for k in ("Wall_Garden", "Wall_Stone", "Gate_Garden", "Pole_Power", "Hydrant",
                                           "Sign_Street", "Mailbox_Row", "Bins_Group")}
BUDGET = {"Fence_Wood": 300, "Fence_Wire": 300, "Fence_Rural": 300, "Wall_Garden": 300, "Wall_Stone": 300,
          "fence_wood": 300, "fence_wire": 300, "fence_rural": 300}
