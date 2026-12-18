"""Setpieces für die Tutorial-Map: Autowrack, Ruine, Lager, Wachturm, Straßensperre, Kontrollposten am Ausgang, Büsche und
Kleinkram. Außerdem ExtractFlare.fbx, die Leuchtfackel für jeden Ausgang.

In Blender: exec(open(pfad).read()). Schreibt Assets/_Project/Art/Models/Environment/Raid_Props.fbx.
Danach in Unity: Dustline > Build Raid Scenery (baut aus den COL_-Quadern die Kollision, Kugeln werden gestoppt).

Positionen stehen in Unity-Koordinaten (x, z); U() rechnet nach Blender um (x = -x, y = -z).
Jedes Setpiece wird zu EINEM Mesh verschmolzen (wenige Draw Calls), Kollision liegt in eigenen COL_-Quadern.
"""
import math
import os
import random
import sys

import bpy
from mathutils import Vector

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
PROJ = os.path.abspath(os.path.join(_here, "..", ".."))
if _here not in sys.path:
    sys.path.insert(0, _here)

import lp
from lp import box, cyl, empty, mat

rng = random.Random(7)

lp.reset()

C = {}


def colors():
    for key, value in {
        "rust": "#A85C36", "rust_d": "#74402A", "paint": "#6F8A72", "glass": "#2E3D49", "tire": "#2B2D31", "rim": "#8A8F96",
        "plaster": "#C9BC9F", "plaster_d": "#9F9379", "brick": "#A95E47", "floor": "#8D877B", "beam": "#6F4B2D", "wood": "#A97B4C",
        "wood_l": "#C89C66", "canvas": "#8E9A62", "canvas_d": "#6C7747", "stone": "#8E8C84", "fire": "#FFB13D", "fire_d": "#E96A2C",
        "concrete": "#B3B0A6", "stripe": "#E3A72F", "red": "#B2473C", "blue": "#47698C", "metal": "#565D68", "bush": "#4F7D30",
        "bush_l": "#6E9A37", "flower_y": "#E8C64C", "flower_w": "#E9E6DA", "green_glow": "#7CF08A",
    }.items():
        C[key] = mat("Mat_Prop_" + key, value)


colors()


def U(x, z, h=0.0):
    return (-x, -z, h)


pieces = []


def piece(name, x, z, rot=0.0):
    root = empty(name, U(x, z), rot=(0, 0, rot))
    pieces.append(root)
    return root


def col(root, size, loc, rot=(0, 0, 0)):
    """Unsichtbarer Kollisionsquader (in Unity BoxCollider)."""
    return box(f"COL_{root.name}_{len(root.children)}", size, loc, C["metal"], 0, 1, rot=rot, parent=root, smooth=False)


def v(root, name, size, loc, color, rot=(0, 0, 0), bevel=0.03):
    return box(name, size, loc, C[color], bevel, 1, rot=rot, parent=root, smooth=False)


def c(root, name, r, h, loc, color, rot=(0, 0, 0), verts=10, r2=None, bevel=0.015):
    return cyl(name, r, h, loc, C[color], verts, bevel, 1, rot=rot, parent=root, r2=r2)


def ico(root, name, r, loc, color, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=r)
    o = bpy.context.active_object
    o.name = name
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    for vert in o.data.vertices:
        vert.co *= rng.uniform(0.86, 1.14)
    o.location = loc
    o.rotation_euler = (0, 0, rng.uniform(0, math.tau))
    o.data.materials.append(C[color])
    o.parent = root
    return o


def wheel(root, x, y, z, flat=False):
    rot = (90, 0, 0) if not flat else (8, 0, 20)
    c(root, "Tire", 0.38, 0.28, (x, y, z), "tire", rot=rot, verts=12, bevel=0.05)
    c(root, "Rim", 0.18, 0.3, (x, y, z), "rim", rot=rot, verts=8)


# ---------------- Autowrack ----------------
def car(x, z, rot, paint):
    r = piece("CarWreck" + paint, x, z, rot)
    v(r, "Chassis", (4.1, 1.75, 0.45), (0, 0, 0.55), paint, bevel=0.1)
    v(r, "Hood", (1.25, 1.66, 0.22), (1.35, 0, 0.85), "rust", bevel=0.07)
    v(r, "Trunk", (0.8, 1.66, 0.3), (-1.6, 0, 0.9), paint, bevel=0.07)
    v(r, "Glass", (1.9, 1.6, 0.5), (-0.35, 0, 1.1), "glass", bevel=0.14)
    v(r, "Roof", (1.55, 1.64, 0.16), (-0.42, 0, 1.42), paint, bevel=0.07)
    for sx in (0.55, -0.35, -1.25):
        for sy in (-0.8, 0.8):
            v(r, "Post", (0.09, 0.07, 0.55), (sx, sy, 1.12), paint, bevel=0.01)
    v(r, "Bumper", (0.18, 1.8, 0.22), (2.1, 0, 0.45), "metal")
    v(r, "BumperB", (0.18, 1.8, 0.22), (-2.1, 0, 0.45), "metal")
    v(r, "Door", (1.0, 0.06, 0.55), (0.15, 1.12, 0.75), "rust_d", rot=(0, 0, 38))
    v(r, "Stain", (0.9, 0.04, 0.22), (-1.0, -0.89, 0.62), "rust_d", bevel=0)
    v(r, "Stain2", (0.6, 0.5, 0.03), (1.5, 0.3, 0.975), "rust_d", bevel=0)
    wheel(r, 1.35, -0.9, 0.38)
    wheel(r, -1.35, -0.9, 0.38)
    wheel(r, -1.35, 0.9, 0.38)
    wheel(r, 2.55, 1.4, 0.14, flat=True)
    col(r, (4.3, 1.85, 1.5), (0, 0, 0.75))


# ---------------- Ruine ----------------
def wall(r, x0, y0, length, heights, along_x=True):
    """Mauer aus Stücken mit ausgefranster Höhe. heights: je 1 m Stück eine Höhe, 0 = Lücke."""
    step = length / len(heights)
    for i, h in enumerate(heights):
        if h <= 0:
            continue
        off = x0 + step * (i + 0.5) if along_x else y0 + step * (i + 0.5)
        loc = (off, y0, h / 2) if along_x else (x0, off, h / 2)
        size = (step + 0.01, 0.34, h) if along_x else (0.34, step + 0.01, h)
        v(r, "Wall", size, loc, "plaster", bevel=0.02)
        top = (step * 0.6, 0.4, 0.14) if along_x else (0.4, step * 0.6, 0.14)
        v(r, "Cap", top, (loc[0], loc[1], h + 0.05), "brick")
        foot = (step, 0.4, 0.3) if along_x else (0.4, step, 0.3)
        v(r, "Foot", foot, (loc[0], loc[1], 0.15), "plaster_d")
        col(r, size, loc)


def ruin(x, z, rot):
    r = piece("Ruin", x, z, rot)
    v(r, "Floor", (5.6, 3.8, 0.08), (0, 0, 0.02), "floor", bevel=0.01)
    for i in range(10):
        v(r, "Tile", (0.7, 0.7, 0.04), (rng.uniform(-2.4, 2.4), rng.uniform(-1.6, 1.6), 0.08), "plaster_d",
          rot=(0, 0, rng.uniform(0, 90)), bevel=0.005)
    wall(r, -3.0, -2.0, 6.0, [2.5, 2.3, 1.0, 0.9, 2.1, 1.4])
    wall(r, -3.0, -2.0, 4.0, [2.4, 1.9, 0, 1.1], along_x=False)
    wall(r, 1.0, 2.0, 2.0, [0.9, 0.7])
    v(r, "Beam", (3.4, 0.22, 0.22), (-1.4, -0.9, 1.15), "beam", rot=(0, 34, 26))
    v(r, "Frame", (1.3, 0.42, 0.14), (-0.5, -2.0, 1.75), "beam")
    for i in range(16):
        s = rng.uniform(0.14, 0.38)
        v(r, "Rubble", (s, s * 1.4, s * 0.7), (rng.uniform(-2.9, 3.4), rng.uniform(-2.6, 2.4), s * 0.25),
          rng.choice(["plaster", "brick", "plaster_d"]), rot=(rng.uniform(-20, 20), rng.uniform(-20, 20), rng.uniform(0, 90)))
    v(r, "Shelf", (0.4, 1.2, 1.2), (-2.55, 0.9, 0.6), "wood")


# ---------------- Lager ----------------
def barrel(r, x, y, color):
    c(r, "Barrel", 0.36, 0.95, (x, y, 0.475), color, verts=12, bevel=0.04)
    for h in (0.22, 0.74):
        c(r, "Ring", 0.385, 0.06, (x, y, h), "metal", verts=12)
    col(r, (0.72, 0.72, 0.95), (x, y, 0.475))


def crate(r, x, y, s, rot=0):
    v(r, "Crate", (s, s, s), (x, y, s / 2), "wood", rot=(0, 0, rot), bevel=0.03)
    v(r, "Lid", (s * 1.04, s * 0.16, s * 1.02), (x, y, s / 2), "beam", rot=(0, 0, rot), bevel=0.01)
    col(r, (s, s, s), (x, y, s / 2), rot=(0, 0, rot))


def camp(x, z, rot):
    r = piece("Camp", x, z, rot)
    # Zelt: zwei schräge Bahnen, Giebel offen
    for side in (-1, 1):
        v(r, "Tent", (2.5, 0.08, 1.7), (-1.6, side * 0.55, 0.68), "canvas", rot=(side * 40, 0, 0), bevel=0.01)
        v(r, "Edge", (0.12, 0.1, 1.74), (-0.35, side * 0.56, 0.68), "canvas_d", rot=(side * 40, 0, 0), bevel=0.01)
    v(r, "Ridge", (2.7, 0.1, 0.1), (-1.6, 0, 1.34), "beam")
    v(r, "Mat", (2.3, 1.5, 0.06), (-1.6, 0, 0.04), "canvas_d")
    col(r, (2.5, 1.8, 1.3), (-1.6, 0, 0.65))
    # Feuer
    for i in range(9):
        a = math.tau * i / 9
        ico(r, "Stone", 0.16, (1.0 + math.cos(a) * 0.55, math.sin(a) * 0.55, 0.08), "stone")
    for a in (20, 80, 140):
        c(r, "Log", 0.08, 0.85, (1.0, 0, 0.12), "beam", rot=(0, 90, a), verts=6)
    c(r, "Flame", 0.24, 0.6, (1.0, 0, 0.45), "fire_d", verts=6, r2=0.0)
    c(r, "FlameIn", 0.14, 0.45, (1.04, 0.03, 0.42), "fire", verts=5, r2=0.0)
    c(r, "Seat", 0.24, 1.6, (1.0, 1.4, 0.24), "wood", rot=(0, 90, 6), verts=8)
    barrel(r, -0.4, -1.75, "blue")
    barrel(r, 0.35, -1.95, "red")
    crate(r, -3.35, 0.9, 0.8, 14)
    crate(r, -3.2, -0.1, 0.55, -20)


# ---------------- Wachturm ----------------
def tower(x, z, rot):
    r = piece("Watchtower", x, z, rot)
    for sx in (-1, 1):
        for sy in (-1, 1):
            v(r, "Leg", (0.24, 0.24, 3.4), (sx * 1.1, sy * 1.1, 1.65), "beam", rot=(sy * 4, -sx * 4, 0))
            col(r, (0.34, 0.34, 3.0), (sx * 1.17, sy * 1.17, 1.5))
    for side in (-1, 1):
        v(r, "BraceA", (0.1, 0.12, 3.0), (side * 1.16, 0, 1.55), "wood", rot=(42, 0, 0))
        v(r, "BraceB", (0.12, 0.1, 3.0), (0, side * 1.16, 1.55), "wood", rot=(0, 42, 0))
    v(r, "Deck", (2.9, 2.9, 0.18), (0, 0, 3.35), "wood_l")
    for side in (-1, 1):
        v(r, "RailX", (2.9, 0.1, 0.14), (0, side * 1.38, 4.0), "wood")
        v(r, "RailY", (0.1, 2.9, 0.14), (side * 1.38, 0, 4.0), "wood")
        for other in (-1, 1):
            v(r, "Post", (0.12, 0.12, 1.5), (side * 1.38, other * 1.38, 4.1), "beam")
    v(r, "Sheet", (2.9, 0.09, 0.5), (0, -1.4, 3.68), "rust")
    v(r, "Roof", (3.3, 1.8, 0.1), (0, -0.8, 5.05), "rust_d", rot=(14, 0, 0))
    v(r, "Roof2", (3.3, 1.8, 0.1), (0, 0.8, 5.05), "rust", rot=(-14, 0, 0))
    for h in range(10):
        v(r, "Rung", (0.6, 0.07, 0.07), (0, 1.52, 0.3 + h * 0.32), "wood")
    for sx in (-0.3, 0.3):
        v(r, "Ladder", (0.08, 0.08, 3.4), (sx, 1.52, 1.7), "beam")


# ---------------- Straßensperre ----------------
def barrier(r, x, y, rot):
    v(r, "Base", (2.0, 0.62, 0.45), (x, y, 0.22), "concrete", rot=(0, 0, rot), bevel=0.08)
    v(r, "Top", (1.96, 0.32, 0.8), (x, y, 0.8), "concrete", rot=(0, 0, rot), bevel=0.08)
    a = math.radians(rot)
    for i in (-0.55, 0.0, 0.55):
        v(r, "Stripe", (0.22, 0.34, 0.5), (x + math.cos(a) * i, y + math.sin(a) * i, 0.88), "stripe", rot=(0, 0, rot), bevel=0.01)
    col(r, (2.0, 0.55, 1.3), (x, y, 0.65), rot=(0, 0, rot))


def tires(r, x, y, n):
    for i in range(n):
        ox, oy = rng.uniform(-0.05, 0.05), rng.uniform(-0.05, 0.05)
        c(r, "Tire", 0.46, 0.28, (x + ox, y + oy, 0.15 + i * 0.29), "tire", verts=12, bevel=0.08)
        c(r, "Hole", 0.2, 0.3, (x + ox, y + oy, 0.155 + i * 0.29), "metal", verts=8)
    col(r, (0.9, 0.9, 0.3 * n), (x, y, 0.15 * n))


def roadblock(x, z, rot):
    r = piece("Roadblock", x, z, rot)
    barrier(r, -2.0, 0.0, 6)
    barrier(r, 0.2, 0.25, -8)
    barrier(r, 2.9, -0.5, 24)
    tires(r, -3.5, 0.5, 4)
    tires(r, -3.3, -0.55, 2)
    barrel(r, 1.75, 0.9, "red")


def stack(x, z, rot):
    """Kleine Deckung aus Kisten und Fässern, mitten im Feld."""
    r = piece(f"Cover{int(x)}_{int(z)}", x, z, rot)
    crate(r, 0, 0, 1.25, 0)
    crate(r, 1.15, 0.15, 0.95, 18)
    barrel(r, -1.05, -0.1, rng.choice(["blue", "red"]))


def sign(x, z, rot, color):
    r = piece(f"Sign{int(x)}_{int(z)}", x, z, rot)
    v(r, "Post", (0.14, 0.14, 1.9), (0, 0, 0.95), "beam")
    v(r, "Board", (1.3, 0.1, 0.46), (0.1, 0, 1.75), "wood_l", rot=(0, 4, 0))
    v(r, "Mark", (0.7, 0.13, 0.12), (0.0, 0, 1.75), color)
    v(r, "Tip", (0.22, 0.13, 0.22), (0.42, 0, 1.75), color, rot=(0, 45, 0))


# ---------------- Ausgang: Kontrollposten ----------------
def gate(x, z, rot):
    r = piece("Gate", x, z, rot)
    for side in (-1, 1):
        v(r, "Post", (0.34, 0.34, 3.5), (side * 2.6, 0, 1.75), "beam")
        v(r, "Foot", (0.75, 0.75, 0.3), (side * 2.6, 0, 0.15), "concrete")
        v(r, "Brace", (0.14, 0.14, 1.2), (side * 2.25, 0, 3.0), "wood", rot=(0, -side * 45, 0))
        v(r, "Cloth", (0.5, 0.07, 1.25), (side * 2.6, -0.22, 2.35), "green_glow", bevel=0.01)
        v(r, "Tip", (0.36, 0.08, 0.36), (side * 2.6, -0.22, 1.7), "green_glow", rot=(0, 45, 0), bevel=0.01)
        col(r, (0.5, 0.5, 3.0), (side * 2.6, 0, 1.5))
    v(r, "Beam", (6.0, 0.3, 0.32), (0, 0, 3.55), "beam")
    v(r, "Board", (2.6, 0.16, 0.8), (0, -0.14, 3.0), "rust_d", bevel=0.05)
    for i in (-0.7, 0.0, 0.7):
        v(r, "ChevronA", (0.16, 0.06, 0.4), (i, -0.24, 3.11), "green_glow", rot=(0, 40, 0), bevel=0.01)
        v(r, "ChevronB", (0.16, 0.06, 0.4), (i, -0.24, 2.89), "green_glow", rot=(0, -40, 0), bevel=0.01)


def shack(x, z, rot):
    """Wachhäuschen, vorne (+x) offen."""
    r = piece("Shack", x, z, rot)
    v(r, "Floor", (2.6, 3.0, 0.12), (0, 0, 0.06), "floor", bevel=0.01)
    v(r, "Back", (0.2, 3.0, 2.3), (-1.2, 0, 1.15), "paint")
    col(r, (0.25, 3.0, 2.3), (-1.2, 0, 1.15))
    for side in (-1, 1):
        v(r, "Side", (2.4, 0.2, 2.3), (0, side * 1.45, 1.15), "paint")
        col(r, (2.4, 0.25, 2.3), (0, side * 1.45, 1.15))
        for i in range(5):
            v(r, "Rib", (0.09, 0.26, 2.3), (-1.0 + i * 0.5, side * 1.47, 1.15), "canvas_d", bevel=0.008)
        v(r, "Jamb", (0.16, 0.22, 2.3), (1.2, side * 1.42, 1.15), "beam")
    v(r, "Window", (0.08, 1.1, 0.6), (-1.08, 0, 1.5), "green_glow", bevel=0.01)
    v(r, "Roof", (3.1, 3.5, 0.14), (0.1, 0, 2.55), "rust", rot=(0, 9, 0))
    for i in range(6):
        v(r, "RoofRib", (3.1, 0.12, 0.08), (0.1, -1.5 + i * 0.6, 2.66), "rust_d", rot=(0, 9, 0), bevel=0.008)
    v(r, "Desk", (0.55, 1.4, 0.75), (-0.8, 0, 0.45), "wood")
    v(r, "Radio", (0.3, 0.5, 0.3), (-0.8, -0.2, 0.98), "metal")
    c(r, "Mast", 0.05, 2.4, (-1.0, 1.0, 3.7), "metal", verts=6)
    for h, w in ((3.9, 0.9), (4.35, 0.65), (4.75, 0.4)):
        v(r, "Antenna", (0.06, w, 0.06), (-1.0, 1.0, h), "metal", bevel=0.005)


def sandbags(x, z, rot):
    r = piece("Sandbags", x, z, rot)
    for row in range(3):
        for i in range(4 - row % 2):
            v(r, "Bag", (0.66, 0.42, 0.3), (-1.0 + i * 0.68 + (0.34 if row % 2 else 0), 0, 0.16 + row * 0.28), "canvas",
              rot=(0, 0, rng.uniform(-5, 5)), bevel=0.12)
    col(r, (2.75, 0.5, 0.95), (0, 0, 0.47))


car(-2.9, -11.6, 35, "paint")
car(17.0, 6.5, -70, "blue")
ruin(5.5, -13.0, 8)
camp(-15.5, 6.5, -40)
tower(15.5, -14.5, 25)
roadblock(-4.0, 9.8, -38)
stack(4.5, 9.8 + 3.0, 20)
stack(-10.5, -5.0, -30)
stack(9.0, 0.0, 65)
sign(-13.0, -17.5, 20, "red")
sign(-6.0, -4.5, -30, "stripe")
sign(12.5, 15.5, 40, "green_glow")
gate(18.5, 18.5, -45)
shack(12.6, 19.2, 134)
sandbags(19.4, 13.6, 58)

# ---------------- Büsche, Steine, Blumen ----------------
PATH = [(-17, -17), (-13, -10.5), (-8.5, -8), (-4.5, -1.5), (1, 3), (5.5, 9), (10.5, 11), (17, 17)]
BUSY = [(-12, -9), (-6, -14), (-14, -2), (-9, 3), (-5, -2), (0, -9), (8, 5), (2, 2), (-10, 11), (-2, 13), (5, 16), (12, 9), (14, 3),
        (11, -6), (-15, 13), (11, 15), (-2, -11), (17, 6.5), (5.5, -13), (-15.5, 6.5), (15.5, -14.5), (-4, 9.8), (4.5, 12.8),
        (-10.5, -5), (9, 0), (-16, -16), (16, 16), (18.5, 18.5), (12.6, 19.2), (19.4, 13.6)]


def path_distance(x, z):
    best = 99.0
    p = Vector((x, z))
    for a, b in zip(PATH, PATH[1:]):
        a, b = Vector(a), Vector(b)
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
        best = min(best, (p - (a + ab * t)).length)
    return best


def free_spot(margin_path, margin_busy, half=19.5):
    for _ in range(200):
        x, z = rng.uniform(-half, half), rng.uniform(-half, half)
        if path_distance(x, z) < margin_path:
            continue
        if any(math.hypot(x - bx, z - bz) < margin_busy for bx, bz in BUSY):
            continue
        return x, z
    return None


# Deko ohne Kollision, in vier Vierteln zu je einem Mesh, damit die Kamera Unsichtbares aussortieren kann
quarters = {}


def quarter(x, z):
    key = (x >= 0, z >= 0)
    if key not in quarters:
        r = empty(f"Scatter{len(quarters)}", (0, 0, 0))
        pieces.append(r)
        quarters[key] = r
    return quarters[key]


for i in range(55):
    spot = free_spot(2.0, 1.8, 20.5)
    if spot is None:
        continue
    x, z = spot
    r = quarter(x, z)
    s = rng.uniform(0.22, 0.46)
    ico(r, "Bush", s, U(x, z, s * 0.6), "bush", (1.15, 1.15, 0.85))
    ico(r, "BushTop", s * 0.66, U(x + s * 0.7, z + s * 0.3, s * 0.45), "bush_l", (1.1, 1.1, 0.85))

for i in range(70):
    spot = free_spot(1.3, 1.0)
    if spot is None:
        continue
    x, z = spot
    r = quarter(x, z)
    color = rng.choice(["flower_y", "flower_w", "flower_w"])
    for k in range(rng.randint(2, 4)):
        ico(r, "Flower", 0.07, U(x + rng.uniform(-0.3, 0.3), z + rng.uniform(-0.3, 0.3), 0.14), color, (1, 1, 0.7))

for i in range(45):
    spot = free_spot(0.9, 1.0)
    if spot is None:
        continue
    x, z = spot
    s = rng.uniform(0.07, 0.18)
    ico(quarter(x, z), "Pebble", s, U(x, z, s * 0.35), "stone", (1.2, 1.0, 0.6))

for i in range(7):
    spot = free_spot(2.6, 2.4, 18.5)
    if spot is None:
        continue
    x, z = spot
    r = quarter(x, z)
    a = rng.uniform(0, 180)
    c(r, "FallenLog", 0.2, rng.uniform(1.6, 2.6), U(x, z, 0.18), "beam", rot=(0, 90, a), verts=8)


# ---------------- verschmelzen und exportieren ----------------
def join(root):
    meshes = [o for o in root.children if o.type == "MESH" and not o.name.startswith("COL_")]
    if not meshes:
        return
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    meshes[0].name = root.name + "_Mesh"
    meshes[0].data.name = root.name + "_Mesh"


for root in pieces:
    join(root)

bpy.context.view_layer.update()
tris = 0
for o in bpy.data.objects:
    if o.type == "MESH" and not o.name.startswith("COL_"):
        o.data.calc_loop_triangles()
        tris += len(o.data.loop_triangles)

out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Environment", "Raid_Props.fbx")
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=out, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL",
    bake_space_transform=False, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
print("raid props:", len(pieces), "pieces,", tris, "triangles,", sum(1 for o in bpy.data.objects if o.name.startswith("COL_")), "colliders")


# ---------------- Leuchtfackel (steht an jedem Ausgang, eigene Datei) ----------------
lp.reset()
colors()
pieces.clear()
r = empty("ExtractFlare", (0, 0, 0))
pieces.append(r)
for i in range(7):
    a = math.tau * i / 7
    ico(r, "Stone", 0.17, (math.cos(a) * 0.42, math.sin(a) * 0.42, 0.07), "stone", (1.1, 1.1, 0.8))
for i in range(3):
    a = math.tau * i / 3
    v(r, "Leg", (0.06, 0.06, 0.62), (math.cos(a) * 0.17, math.sin(a) * 0.17, 0.27), "metal",
      rot=(math.degrees(0.52 * math.sin(a)), math.degrees(-0.52 * math.cos(a)), 0), bevel=0.008)
c(r, "Tube", 0.11, 0.52, (0, 0, 0.66), "green_glow", verts=10)
c(r, "Band", 0.125, 0.09, (0, 0, 0.55), "metal", verts=10)
c(r, "Band2", 0.125, 0.07, (0, 0, 0.88), "metal", verts=10)
c(r, "Nozzle", 0.07, 0.08, (0, 0, 0.95), "tire", verts=8)
join(r)
flare_out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Environment", "ExtractFlare.fbx")
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    o.select_set(True)
bpy.ops.export_scene.fbx(
    filepath=flare_out, use_selection=True, object_types={"MESH", "EMPTY"}, apply_scale_options="FBX_SCALE_ALL",
    bake_space_transform=False, axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", path_mode="STRIP", bake_anim=False)
print("flare exported")
