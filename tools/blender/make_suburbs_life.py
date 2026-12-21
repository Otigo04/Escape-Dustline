"""Leben für Tungelheim Suburbs: ~37 Kleinteile (Wracks, Lager, Straßenkram, Spielzeug, Wäsche, Lichter, Spielplatz ...).
ALLE Teile in EINER FBX: Assets/_Project/Art/Models/Suburbs/suburbs_life.fbx. Jedes Teil ist ein eigenes Wurzelobjekt (Empty)
mit seinem Namen, alle liegen im Ursprung übereinander (Unity nimmt das Kind mit dem Namen als Prefab-Quelle).
In Blender: exec(open(pfad).read()). Konventionen wie make_suburbs_kit.py (Unity-Koordinaten, U(), COL_*, Anim_*, Light, Deco_*).
Vorne = +z, Ursprung = Mitte der Grundfläche am Boden. Farben: nur flache Materialien, Unity packt sie in SuburbsPalette.
Besondere Namen: COL_* Kollision; Anim_* bewegte Teile (Pivot = Empty, Mesh hängt als Kind darunter); Light Lichtpunkt.
Zum Prüfen: LIFE_LINEUP=True in die Exec-Globals, dann bleiben die Teile als Reihe in der Szene (Export passiert vorher am Ursprung).
"""
import importlib
import math
import os
import sys

import bpy
from mathutils import Matrix

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
_cands = [_here, os.path.join(os.environ.get("DUSTLINE_ROOT") or "", "tools", "blender"),
          os.path.expanduser("~/Desktop/Escape_Dustline/tools/blender")]
_dir = next(p for p in _cands if p and os.path.isfile(os.path.join(p, "make_suburbs_kit.py")))
if _dir not in sys.path:
    sys.path.insert(0, _dir)
import make_suburbs_kit as kit
importlib.reload(kit)
from make_suburbs_kit import U, col, M, fp, lp, OUT

LINEUP = bool(globals().get("LIFE_LINEUP", False))
# KIT_EXPORT=False in den Exec-Globals (oder Umgebung DUSTLINE_KIT_EXPORT=0): alles bauen, aber keine FBX schreiben
KIT_EXPORT = bool(globals().get("KIT_EXPORT", os.environ.get("DUSTLINE_KIT_EXPORT", "1") != "0"))

# ----- Farben (viele sind schon in der Palette: rust, soot, wood, steel, iron, concrete, tire, play_*) -----
C = dict(
    rust="#7A4A32", soot="#1E1C1B", char="#3A312B", ash="#2C2926", wood="#8A6440", woodd="#4A3424", woodl="#A98458", steel="#8A8F96",
    iron="#3A3A3C", conc="#9C978C", tire="#2B2D31", red="#B04A3A", blue="#3F6A93", yel="#D9B23A", olive="#5C6B45",
    tarp="#C9782F", sand="#B8A27A", sand2="#A89468", bark="#5E4430", leaf="#5A7A34", leafd="#4C6E34", teal="#3F5A6B",
    redc="#B2473C", orange="#D2692B", white="#D8D2C0", glass="#2E3A44", magenta="#C2377A", cyan="#2FA3B5",
    lime="#8DB83A", purple="#6A4C93", pink="#D98AA0", bag="#2B2B2B", beige="#C9C3B4", fblue="#5C6B73", fgreen="#5A6B50",
    couch="#5F7A7A", mattress="#B9AE97", soil="#4A3A2A", plant="#5E8A36", plantl="#6B9038", fyel="#E3C84A", fred="#C8463C",
    paper="#CFC5A8", grey="#6E7378", straw="#C2A24F", skin="#E0B08E",
)


def m(key):
    return M("l_" + key, C[key])




# ----- Hilfen (Unity-Koordinaten) -----

def conv(rot):
    """Unity-Euler (x, y, z in Grad; Unity dreht Z, dann X, dann Y) -> Blender-Euler."""
    rx, ry, rz = (math.radians(a) for a in rot)
    r = Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X') @ Matrix.Rotation(rz, 3, 'Z')
    p = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))
    return (p @ r @ p.transposed()).to_euler('XYZ')


def tb(name, size, c, mat, parent, rot=None):
    sx, sy, sz = size
    o = fp.box(name, (sx, sz, sy), U(*c), mat, parent=parent)
    if rot:
        o.rotation_euler = conv(rot)
    return o


def tc(name, r, h, c, mat, parent, verts=8, r2=None, rot=None):
    o = fp.cyl(name, r, h, U(*c), mat, verts=verts, r2=r2, parent=parent)
    if rot:
        o.rotation_euler = conv(rot)
    return o


def ts(name, r, c, mat, parent, segs=6, scale=(1, 1, 1)):
    return fp.sphere(name, r, U(*c), mat, segs=segs, scale=(scale[0], scale[2], scale[1]), parent=parent)


def seg(name, p0, p1, w, h, mat, parent):
    """Quader (Breite w, Höhe h) der von p0 nach p1 reicht (Unity-Punkte)."""
    d = [b - a for a, b in zip(p0, p1)]
    length = math.sqrt(sum(v * v for v in d))
    yaw = math.degrees(math.atan2(d[0], d[2]))
    pitch = -math.degrees(math.atan2(d[1], math.hypot(d[0], d[2])))
    c = [(a + b) / 2 for a, b in zip(p0, p1)]
    return tb(name, (w, h, length), c, mat, parent, rot=(pitch, yaw, 0))


def grp(name, parent, loc=(0, 0, 0), rot=(0, 0, 0)):
    o = lp.empty(name, U(*loc), parent)
    o.rotation_euler = conv(rot)
    return o


def wheel(parent, x, y, z, r=0.3, w=0.24):
    tc("Wheel", r, w, (x, y, z), m("tire"), parent, verts=10, rot=(0, 0, 90))


def solid(root, name, size, c):
    col(name, size, c, root)


def settle(group):
    """Setzt eine gedrehte Gruppe so, dass ihr tiefster Punkt auf dem Boden liegt."""
    bpy.context.view_layer.update()
    lo = min((o.matrix_world @ v.co).z for o in lp.descendants(group) if o.type == 'MESH' for v in o.data.vertices)
    group.location.z -= lo


PROPS = []


def prop(fn):
    PROPS.append(fn)
    return fn


# ----- Wracks -----

@prop
def Wreck_Burned(r):
    """Ausgebranntes Auto, Haube offen, nur drei Räder."""
    ch, so, ru = m("char"), m("soot"), m("rust")
    tb("Body", (1.7, 0.7, 3.8), (0, 0.63, 0), ch, r)
    tb("Cabin", (1.5, 0.38, 1.9), (0, 1.17, -0.3), ch, r)
    tb("Deco_Holes", (1.52, 0.26, 1.92), (0, 1.17, -0.3), so, r)
    tb("Hood", (1.5, 0.05, 1.0), (0, 1.41, 1.15), ch, r, rot=(-60, 0, 0))
    tb("Deco_Engine", (1.0, 0.3, 0.6), (0, 0.98, 1.4), so, r)
    for x, z in ((-0.85, -1.25), (0.85, -1.25), (0.85, 1.25)):
        wheel(r, x, 0.3, z)
    tb("Deco_Rust", (0.04, 0.4, 1.4), (0.86, 0.6, -0.4), ru, r)
    tb("Deco_Rust", (0.04, 0.3, 1.0), (-0.86, 0.6, 0.6), ru, r)
    tb("Deco_Soot", (1.0, 0.04, 1.8), (0, 1.37, -0.3), so, r)
    solid(r, "Car", (1.7, 1.35, 3.8), (0, 0.68, 0))


@prop
def Wreck_Flipped(r):
    """Auto auf dem Dach, Räder zeigen nach oben."""
    body = m("fblue")
    tb("Cabin", (1.5, 0.45, 2.0), (0, 0.23, -0.2), body, r)
    tb("Deco_Holes", (1.52, 0.2, 2.02), (0, 0.23, -0.2), m("soot"), r)
    tb("Body", (1.8, 0.65, 4.2), (0, 0.78, 0), body, r)
    tb("Deco_Under", (1.6, 0.05, 3.8), (0, 1.13, 0), m("iron"), r)
    tb("Deco_Axle", (1.6, 0.08, 0.1), (0, 1.3, 1.3), m("iron"), r)
    tb("Deco_Axle", (1.6, 0.08, 0.1), (0, 1.3, -1.3), m("iron"), r)
    for x, z in ((-0.9, -1.3), (0.9, 1.3), (-0.9, 1.3)):
        wheel(r, x, 1.4, z)
    tb("Deco_Rust", (0.5, 0.04, 1.6), (0.5, 1.14, 0.2), m("rust"), r)
    solid(r, "Car", (1.8, 1.65, 4.2), (0, 0.83, 0))


@prop
def Wreck_Pickup(r):
    """Pickup auf Betonklötzen, ohne Räder, Ladefläche offen."""
    body = m("fgreen")
    for x in (-0.7, 0.7):
        for z in (-1.7, 1.2):
            tb("Block", (0.4, 0.3, 0.4), (x, 0.15, z), m("conc"), r)
    tb("Body", (1.9, 0.5, 5.0), (0, 0.55, 0), body, r)
    tb("Cab", (1.8, 0.75, 1.8), (0, 1.17, 0.9), body, r)
    tb("Deco_Holes", (1.82, 0.4, 1.4), (0, 1.25, 0.9), m("soot"), r)
    tb("Hood", (1.8, 0.1, 1.1), (0, 0.85, 2.0), body, r)
    tb("Bed", (1.7, 0.08, 1.9), (0, 0.84, -1.6), m("rust"), r)
    for s in (-1, 1):
        tb("Rail", (0.08, 0.4, 1.9), (s * 0.9, 1.05, -1.6), body, r)
    tb("Rail", (1.8, 0.4, 0.08), (0, 1.05, -2.55), body, r)
    tb("Deco_Rust", (1.0, 0.04, 1.2), (0, 0.87, 2.0), m("rust"), r)
    solid(r, "Car", (1.9, 1.55, 5.0), (0, 0.78, 0))


# ----- Krempel -----

@prop
def Cart_Overturned(r):
    """Umgekippter Einkaufswagen."""
    g = grp("Cart", r, (0, 0.4, 0), (8, 25, 90))
    st = m("steel")
    tb("Basket", (0.55, 0.04, 0.9), (0, 0.45, 0), st, g)
    for s in (-1, 1):
        for y in (0.55, 0.68, 0.82):
            tb("Rail", (0.03, 0.03, 0.9), (s * 0.27, y, 0), st, g)
        for z in (-0.44, 0.44):
            tb("Post", (0.03, 0.4, 0.03), (s * 0.27, 0.65, z), st, g)
    for y in (0.55, 0.68, 0.82):
        tb("Rail", (0.55, 0.03, 0.03), (0, y, -0.45), st, g)
    for x in (-0.2, 0.0, 0.2):
        tb("Bar", (0.03, 0.03, 0.9), (x, 0.47, 0), st, g)
    tb("Handle", (0.55, 0.04, 0.05), (0, 0.9, -0.5), m("red"), g)
    tb("Frame", (0.4, 0.04, 0.8), (0, 0.25, 0), m("grey"), g)
    for x in (-0.18, 0.18):
        tb("Strut", (0.03, 0.2, 0.03), (x, 0.35, 0), m("grey"), g)
        for z in (-0.35, 0.35):
            tc("Wheel", 0.05, 0.04, (x, 0.12, z), m("iron"), g, verts=6, rot=(0, 0, 90))
    settle(g)


@prop
def Mattress(r):
    """Durchgelegene Matratze mit Kissen und Fleck."""
    g = grp("Mat", r, (0, 0, 0), (0, 20, 3))
    tb("Body", (1.9, 0.2, 1.0), (0, 0.1, 0), m("mattress"), g)
    for z in (-0.3, 0.0, 0.3):
        tb("Deco_Stripe", (1.92, 0.205, 0.05), (0, 0.1, z), m("fblue"), g)
    tb("Deco_Stain", (0.5, 0.01, 0.4), (0.4, 0.205, 0.1), m("woodd"), g)
    tb("Pillow", (0.5, 0.12, 0.35), (-0.65, 0.26, -0.15), m("beige"), g, rot=(0, 10, 0))
    settle(g)


@prop
def Sandbags(r):
    """Sandsack-Barrikade, vier Lagen."""
    rows = (6, 5, 6, 5)
    for i, n in enumerate(rows):
        for k in range(n):
            x = -(n - 1) * 0.2 + k * 0.4
            jitter = ((k * 37 + i * 11) % 7 - 3) * 0.01
            tb("Bag", (0.38, 0.2, 0.3), (x + jitter, 0.1 + i * 0.2, ((k + i) % 3 - 1) * 0.02), m("sand" if (k + i) % 2 else "sand2"), r)
    solid(r, "Sandbags", (2.4, 0.8, 0.4), (0, 0.4, 0))


# ----- Lager -----

@prop
def Tent_Small(r):
    fp.wedge("Tent", (2.0, 2.8, 1.3), U(0, 0, 0), m("olive"), parent=r)
    tb("Deco_Door", (0.5, 0.7, 0.04), (0, 0.35, 1.4), m("soot"), r)
    tb("Deco_Patch", (0.5, 0.5, 0.02), (0.55, 0.3, 0.2), m("tarp"), r, rot=(0, 0, 55))
    tb("Peg", (0.05, 0.2, 0.05), (-1.2, 0.1, 1.5), m("wood"), r, rot=(0, 0, 20))
    tb("Peg", (0.05, 0.2, 0.05), (1.2, 0.1, 1.5), m("wood"), r, rot=(0, 0, -20))
    solid(r, "Tent", (1.8, 0.9, 2.6), (0, 0.45, 0))


@prop
def Tarp_Shelter(r):
    wd = m("wood")
    for x in (-1.4, 1.4):
        seg("Pole", (x, 0, -1.0), (x, 2.0, -1.0), 0.08, 0.08, wd, r)
        seg("Pole", (x, 0, 1.2), (x, 1.0, 1.2), 0.08, 0.08, wd, r)
    seg("Tarp", (0, 2.02, -1.0), (0, 1.02, 1.3), 3.2, 0.04, m("tarp"), r)
    seg("Deco_Tarp", (-1.0, 2.03, -0.6), (-1.0, 1.4, 0.8), 0.7, 0.04, m("blue"), r)
    tb("Bedroll", (0.7, 0.15, 1.5), (0.5, 0.08, -0.3), m("olive"), r)
    tb("Deco_Pillow", (0.5, 0.1, 0.3), (0.5, 0.18, -0.9), m("beige"), r)
    tb("Crate", (0.5, 0.45, 0.5), (-0.7, 0.23, -0.5), m("woodl"), r)
    solid(r, "Pole", (0.3, 2.0, 0.3), (-1.4, 1.0, -1.0))
    solid(r, "Pole", (0.3, 2.0, 0.3), (1.4, 1.0, -1.0))


@prop
def Campfire(r):
    """Feuerstelle mit Steinring; Light-Empty für die Nacht."""
    for i in range(8):
        a = i * math.pi / 4
        tb("Stone", (0.28, 0.2, 0.22), (math.cos(a) * 0.55, 0.1, math.sin(a) * 0.55), m("conc"), r, rot=(0, -math.degrees(a), 0))
    tc("Deco_Ash", 0.42, 0.04, (0, 0.03, 0), m("soot"), r, verts=8)
    for yaw in (0, 60, 120):
        seg("Log", (-0.35, 0.14, 0), (0.35, 0.18, 0), 0.12, 0.12, m("bark"), r).rotation_euler = conv((0, yaw, 0))
    tc("Deco_Embers", 0.22, 0.05, (0, 0.2, 0), M("Glow_ember", "#FF8A3A"), r, verts=7)
    lp.empty("Light", U(0, 0.8, 0), r)
    for x in (-0.95, 0.95):
        tc("Stump", 0.2, 0.35, (x, 0.18, 0.2), m("woodl"), r, verts=7)


@prop
def Crates_Stack(r):
    w, d = m("woodl"), m("woodd")
    for x in (-0.45, 0.45):
        tb("Crate", (0.8, 0.8, 0.8), (x, 0.4, 0), w, r)
        tb("Deco_Band", (0.82, 0.08, 0.82), (x, 0.2, 0), d, r)
        tb("Deco_Band", (0.82, 0.08, 0.82), (x, 0.6, 0), d, r)
    tb("Crate", (0.8, 0.8, 0.8), (0.0, 1.2, 0.05), w, r, rot=(0, 18, 0))
    tb("Deco_Band", (0.82, 0.08, 0.82), (0.0, 1.0, 0.05), d, r, rot=(0, 18, 0))
    tb("Deco_Band", (0.82, 0.08, 0.82), (0.0, 1.4, 0.05), d, r, rot=(0, 18, 0))
    tb("Lid", (0.7, 0.05, 0.4), (0.9, 0.03, 0.5), w, r, rot=(0, 30, 0))
    solid(r, "Crates", (1.7, 1.6, 0.9), (0, 0.8, 0))


@prop
def Barrels_Group(r):
    for x, z, k in ((-0.4, 0.0, "rust"), (0.4, 0.1, "blue"), (0.0, -0.55, "fgreen")):
        tc("Barrel", 0.3, 0.9, (x, 0.45, z), m(k), r, verts=9)
        for y in (0.2, 0.7):
            tc("Deco_Ring", 0.31, 0.06, (x, y, z), m("iron"), r, verts=9)
    tc("Barrel", 0.3, 0.9, (0.25, 0.3, 0.95), m("rust"), r, verts=9, rot=(0, 25, 90))
    solid(r, "Barrels", (1.4, 0.95, 1.7), (0, 0.48, 0.2))


@prop
def JerryCans(r):
    for i, (x, z, k, ry) in enumerate(((-0.25, 0, "redc", 10), (0.15, 0.1, "olive", -20), (0.0, -0.2, "yel", 40))):
        tb("Can", (0.35, 0.45, 0.18), (x, 0.23, z), m(k), r, rot=(0, ry, 0))
        tb("Deco_Handle", (0.18, 0.06, 0.06), (x, 0.48, z), m("iron"), r, rot=(0, ry, 0))
    tb("Can", (0.35, 0.18, 0.45), (0.55, 0.09, 0.15), m("redc"), r, rot=(0, 70, 0))


# ----- Straße -----

@prop
def RoadSign_Bent(r):
    """Stoppschild, Mast verbogen."""
    seg("Pole", (0, 0, 0), (0, 1.4, 0), 0.07, 0.07, m("grey"), r)
    seg("Pole", (0, 1.4, 0), (0, 2.1, 0.4), 0.07, 0.07, m("grey"), r)
    g = grp("Plate", r, (0, 2.1, 0.4), (-35, 0, 8))
    tc("Sign", 0.32, 0.04, (0, 0.1, 0.03), m("redc"), g, verts=8, rot=(90, 22, 0))
    tb("Deco_Bar", (0.4, 0.07, 0.02), (0, 0.1, 0.06), m("white"), g)


@prop
def Cones(r):
    for x, z, down in ((-0.2, 0, False), (0.3, 0.1, True)):
        g = grp("Cone", r, (x, 0.0 if not down else 0.18, z), (0, 0, 90) if down else (0, 0, 0))
        tb("Base", (0.4, 0.04, 0.4), (0, 0.02, 0), m("iron"), g)
        tc("Body", 0.17, 0.55, (0, 0.31, 0), m("orange"), g, verts=7, r2=0.04)
        tc("Deco_Band", 0.12, 0.08, (0, 0.33, 0), m("white"), g, verts=7, r2=0.1)
        if down:
            settle(g)


@prop
def Dumpster(r):
    teal = m("teal")
    tb("Body", (1.9, 1.0, 1.1), (0, 0.65, 0), teal, r)
    tb("Deco_Rim", (1.96, 0.08, 1.16), (0, 1.14, 0), m("iron"), r)
    tb("Lid", (0.95, 0.05, 1.1), (0.5, 1.3, -0.25), teal, r, rot=(-25, 0, 0))
    tb("Deco_Trash", (1.2, 0.12, 0.7), (-0.3, 1.17, 0.05), m("bag"), r)
    tb("Deco_Spill", (0.5, 0.1, 0.4), (0.3, 0.05, 0.8), m("bag"), r, rot=(0, 25, 0))
    tb("Deco_Spill", (0.3, 0.12, 0.3), (-0.5, 0.06, 0.9), m("paper"), r, rot=(0, -15, 0))
    for x in (-0.8, 0.8):
        tc("Wheel", 0.08, 0.06, (x, 0.08, -0.4), m("tire"), r, verts=6, rot=(0, 0, 90))
    tb("Deco_Stripe", (1.9, 0.12, 0.02), (0, 0.8, 0.56), m("yel"), r)
    solid(r, "Dumpster", (1.9, 1.3, 1.1), (0, 0.65, 0))


@prop
def BusStop_Wreck(r):
    """Zerschlagenes Wartehäuschen: Dach hängt, Rückwand nur Rahmen, Plakat halb ab."""
    st, gl = m("steel"), m("glass")
    for x in (-1.5, 1.5):
        tb("Post", (0.08, 2.4, 0.08), (x, 1.2, -0.5), st, r)
    tb("Roof", (3.3, 0.08, 1.3), (0, 2.5, -0.1), st, r, rot=(6, 0, -3))
    tb("Back", (1.4, 1.9, 0.04), (-0.8, 1.15, -0.5), gl, r)
    tb("Deco_Frame", (3.0, 0.06, 0.06), (0, 0.4, -0.5), st, r)
    tb("Deco_Poster", (1.2, 1.6, 0.03), (0.8, 1.2, -0.47), m("paper"), r)
    tb("Deco_PosterRed", (0.7, 0.5, 0.035), (0.6, 1.5, -0.46), m("redc"), r)
    tb("Deco_PosterTear", (0.3, 0.7, 0.04), (1.1, 0.8, -0.46), m("paper"), r, rot=(0, 0, 18))
    tb("Seat", (2.0, 0.07, 0.4), (0, 0.5, -0.2), m("wood"), r)
    tb("Seat", (0.07, 0.5, 0.4), (-0.9, 0.25, -0.2), st, r)
    tb("Seat", (0.07, 0.5, 0.4), (0.9, 0.25, -0.2), st, r)
    tb("Deco_Glass", (0.3, 0.02, 0.3), (0.2, 0.01, 0.6), gl, r, rot=(0, 20, 0))
    solid(r, "Back", (3.0, 1.9, 0.2), (0, 1.0, -0.5))
    solid(r, "Seat", (2.0, 0.9, 0.5), (0, 0.45, -0.2))


@prop
def Billboard_Torn(r):
    st = m("iron")
    for x in (-1.5, 1.5):
        tb("Post", (0.2, 2.8, 0.2), (x, 1.4, 0), st, r)
    tb("Panel", (3.8, 1.9, 0.12), (0, 3.65, 0), m("beige"), r)
    tb("Deco_Frame", (3.9, 0.1, 0.16), (0, 4.65, 0), st, r)
    tb("Deco_Frame", (3.9, 0.1, 0.16), (0, 2.7, 0), st, r)
    tb("Deco_PosterA", (1.5, 1.1, 0.02), (-1.0, 3.9, 0.07), m("blue"), r)
    tb("Deco_PosterB", (1.0, 1.4, 0.02), (0.5, 3.6, 0.07), m("redc"), r)
    tb("Deco_PosterC", (0.9, 0.7, 0.02), (1.3, 4.1, 0.07), m("yel"), r)
    tb("Deco_Tear", (0.5, 0.9, 0.02), (-0.2, 3.3, 0.07), m("paper"), r, rot=(0, 0, 14))
    tb("Deco_Hang", (0.35, 0.8, 0.02), (0.1, 2.5, 0.07), m("redc"), r, rot=(0, 0, -8))
    tb("Walk", (3.8, 0.06, 0.5), (0, 2.65, -0.3), st, r)
    solid(r, "Post", (0.3, 2.8, 0.3), (-1.5, 1.4, 0))
    solid(r, "Post", (0.3, 2.8, 0.3), (1.5, 1.4, 0))


# ----- Wohnen -----

@prop
def Clothesline_Colorful(r):
    wd = m("wood")
    for x in (-1.9, 1.9):
        tb("Post", (0.08, 1.9, 0.08), (x, 0.95, 0), wd, r)
    tb("Line", (3.8, 0.02, 0.02), (0, 1.8, 0), m("white"), r)
    items = (
        (-1.5, "fred", "shirt"), (-0.8, "cyan", "sheet"), (-0.1, "fyel", "pants"), (0.55, "lime", "shirt"),
        (1.2, "pink", "sheet"), (1.65, "purple", "shirt"),
    )
    for i, (x, k, kind) in enumerate(items):
        p = grp(f"Anim_Cloth{i}", r, (x, 1.8, 0))
        if kind == "sheet":
            tb("Cloth", (0.7, 0.8, 0.02), (0, -0.4, 0), m(k), p)
        elif kind == "shirt":
            tb("Cloth", (0.4, 0.5, 0.02), (0, -0.25, 0), m(k), p)
            tb("Sleeve", (0.22, 0.18, 0.02), (-0.28, -0.1, 0), m(k), p)
            tb("Sleeve", (0.22, 0.18, 0.02), (0.28, -0.1, 0), m(k), p)
        else:
            tb("Cloth", (0.18, 0.7, 0.02), (-0.1, -0.35, 0), m(k), p)
            tb("Cloth", (0.18, 0.7, 0.02), (0.1, -0.35, 0), m(k), p)
            tb("Cloth", (0.38, 0.2, 0.02), (0, -0.1, 0), m(k), p)


@prop
def Toys_Pile(r):
    ts("Ball", 0.13, (0.35, 0.13, 0.2), m("fred"), r, segs=7)
    tb("Deco_Band", (0.27, 0.05, 0.27), (0.35, 0.13, 0.2), m("white"), r)
    tc("Bucket", 0.1, 0.18, (-0.3, 0.09, 0.1), m("blue"), r, verts=8, r2=0.13)
    tb("Spade", (0.05, 0.03, 0.3), (-0.1, 0.02, 0.35), m("yel"), r, rot=(0, 30, 0))
    tb("ToyCar", (0.12, 0.08, 0.22), (0.0, 0.05, -0.15), m("redc"), r, rot=(0, 40, 0))
    tb("Block", (0.12, 0.12, 0.12), (-0.45, 0.06, -0.2), m("fyel"), r, rot=(0, 20, 0))
    tb("Block", (0.12, 0.12, 0.12), (-0.3, 0.06, -0.3), m("lime"), r, rot=(0, -10, 0))
    tb("Block", (0.12, 0.12, 0.12), (-0.37, 0.18, -0.25), m("cyan"), r, rot=(0, 35, 0))


@prop
def Bike_KidsFallen(r):
    """Kinderrad auf der Seite, mit Stützrädern."""
    g = grp("Bike", r, (0, 0, 0), (82, 15, 0))
    pink = m("pink")
    for x in (-0.38, 0.38):
        lp.torus("Wheel", 0.2, 0.025, U(x, 0.22, 0), m("tire"), g, rot=(0, 0, 0), major_seg=10, minor_seg=4).rotation_euler = conv((90, 0, 0))
    seg("Frame", (-0.38, 0.22, 0), (0.0, 0.45, 0), 0.04, 0.04, pink, g)
    seg("Frame", (0.0, 0.45, 0), (0.38, 0.22, 0), 0.04, 0.04, pink, g)
    seg("Fork", (0.3, 0.55, 0), (0.38, 0.22, 0), 0.03, 0.03, pink, g)
    tb("Handlebar", (0.04, 0.04, 0.35), (0.3, 0.58, 0), m("iron"), g)
    tb("Saddle", (0.16, 0.05, 0.08), (-0.1, 0.52, 0), m("iron"), g)
    for z in (-0.12, 0.12):
        tc("Training", 0.06, 0.03, (-0.38, 0.06, z), m("steel"), g, verts=6, rot=(90, 0, 0))
    settle(g)


@prop
def Gnome_Green(r):
    """Gartenzwerg mit grüner Mütze, Pilz und Angel."""
    tc("Body", 0.12, 0.25, (0, 0.13, 0), m("blue"), r, verts=8, r2=0.09)
    ts("Head", 0.08, (0, 0.31, 0), m("skin"), r, segs=8)
    tc("Hat", 0.09, 0.22, (0, 0.47, 0), m("leaf"), r, verts=8, r2=0.0)
    tb("Deco_Beard", (0.1, 0.1, 0.04), (0, 0.24, 0.07), m("white"), r)
    seg("Rod", (0.1, 0.12, 0.08), (0.28, 0.45, 0.2), 0.015, 0.015, m("wood"), r)
    tc("Stem", 0.04, 0.12, (-0.22, 0.06, 0.05), m("white"), r, verts=6)
    tc("Cap", 0.1, 0.06, (-0.22, 0.14, 0.05), m("fred"), r, verts=7, r2=0.04)


@prop
def Gnome_Fallen(r):
    g = grp("Gnome", r, (0, 0, 0), (88, 30, 0))
    tc("Body", 0.12, 0.25, (0, 0.13, 0), m("fblue"), g, verts=8, r2=0.09)
    ts("Head", 0.08, (0, 0.31, 0), m("skin"), g, segs=8)
    tc("Hat", 0.09, 0.2, (0.3, 0.1, 0.3), m("fred"), r, verts=8, r2=0.0, rot=(0, 0, 80))
    settle(g)


@prop
def BirdFeeder(r):
    tb("Pole", (0.06, 1.6, 0.06), (0, 0.8, 0), m("wood"), r)
    tb("Tray", (0.4, 0.04, 0.4), (0, 1.6, 0), m("woodl"), r)
    tb("Hut", (0.28, 0.25, 0.28), (0, 1.75, 0), m("woodl"), r)
    tb("Deco_Hole", (0.1, 0.1, 0.02), (0, 1.76, 0.15), m("soot"), r)
    fp.wedge("Roof", (0.4, 0.4, 0.2), U(0, 1.87, 0), m("redc"), rot=(0, 0, 90), parent=r)
    tb("Deco_Seed", (0.12, 0.03, 0.1), (0.1, 1.63, 0.1), m("straw"), r)


@prop
def Scarecrow(r):
    seg("Post", (0, 0, 0), (0, 1.75, 0), 0.07, 0.07, m("wood"), r)
    seg("Arms", (-0.7, 1.35, 0), (0.7, 1.35, 0), 0.06, 0.06, m("wood"), r)
    tb("Torso", (0.4, 0.6, 0.22), (0, 1.15, 0), m("fred"), r)
    tb("Deco_Plaid", (0.42, 0.12, 0.24), (0, 1.1, 0), m("woodd"), r)
    tb("Sleeve", (0.35, 0.2, 0.18), (-0.5, 1.33, 0), m("fred"), r)
    tb("Sleeve", (0.35, 0.2, 0.18), (0.5, 1.33, 0), m("fred"), r)
    ts("Head", 0.17, (0, 1.65, 0), m("straw"), r, segs=7)
    tb("Deco_Eye", (0.04, 0.04, 0.02), (-0.07, 1.68, 0.16), m("soot"), r)
    tb("Deco_Eye", (0.04, 0.04, 0.02), (0.07, 1.68, 0.16), m("soot"), r)
    tb("Deco_Mouth", (0.14, 0.03, 0.02), (0, 1.58, 0.16), m("soot"), r)
    tc("Hat", 0.3, 0.04, (0, 1.8, 0), m("straw"), r, verts=8)
    tc("Hat", 0.15, 0.2, (0, 1.9, 0), m("straw"), r, verts=8, r2=0.12)
    for x in (-0.75, 0.75):
        tb("Deco_Straw", (0.12, 0.2, 0.05), (x, 1.3, 0), m("straw"), r, rot=(0, 0, 15))
    tb("Deco_Straw", (0.3, 0.2, 0.05), (0, 0.8, 0), m("straw"), r)


@prop
def Couch_Outdoor(r):
    cb = m("couch")
    tb("Seat", (2.0, 0.4, 0.9), (0, 0.3, 0), cb, r)
    tb("Back", (2.0, 0.55, 0.22), (0, 0.65, -0.34), cb, r)
    for s in (-1, 1):
        tb("Arm", (0.2, 0.55, 0.9), (s * 0.9, 0.52, 0), cb, r)
    tb("Deco_Cushion", (0.8, 0.14, 0.7), (-0.4, 0.57, 0.05), m("fblue"), r)
    tb("Deco_Cushion", (0.7, 0.16, 0.55), (0.9, 0.08, 0.95), m("fblue"), r, rot=(0, 25, 4))
    tb("Deco_Stain", (0.5, 0.01, 0.4), (0.4, 0.515, 0.1), m("woodd"), r)
    for x in (-0.9, 0.9):
        tb("Leg", (0.1, 0.1, 0.1), (x, 0.05, 0.35), m("woodd"), r)
    solid(r, "Couch", (2.0, 0.9, 0.9), (0, 0.45, 0))


@prop
def Fridge_Dumped(r):
    wh = m("beige")
    tb("Body", (0.7, 1.7, 0.7), (0, 0.85, 0), wh, r)
    tb("Deco_Door", (0.04, 1.4, 0.5), (0.34, 0.9, 0.3), m("white"), r, rot=(0, 55, 0))
    tb("Deco_Cavity", (0.5, 1.5, 0.04), (0, 0.9, 0.35), m("grey"), r)
    tb("Deco_Handle", (0.04, 0.5, 0.04), (-0.25, 1.1, 0.4), m("iron"), r)
    tb("Deco_Rust", (0.1, 0.4, 0.04), (0.2, 0.3, 0.36), m("rust"), r)
    solid(r, "Fridge", (0.7, 1.7, 0.7), (0, 0.85, 0))


# ----- Spuren und Stimmung -----

def paint(r, name, size, c, k, rot=None):
    return tb(name, size, c, m(k), r, rot=rot)


@prop
def Graffiti_Tag(r):
    """Flaches Wand-Decal, 2,0 x 1,2 m, Vorderseite +z. Kein Hintergrund."""
    paint(r, "Deco_Paint", (1.6, 0.35, 0.03), (0, 0.8, 0), "magenta", (0, 0, 12))
    paint(r, "Deco_Paint", (0.4, 1.0, 0.03), (-0.5, 0.65, 0.005), "magenta", (0, 0, -8))
    paint(r, "Deco_Paint", (1.7, 0.12, 0.035), (0.1, 0.55, 0), "cyan", (0, 0, 10))
    paint(r, "Deco_Paint", (0.3, 0.3, 0.035), (0.8, 1.0, 0), "yel", (0, 0, 45))
    paint(r, "Deco_Drip", (0.06, 0.4, 0.035), (-0.7, 0.3, 0), "magenta")
    paint(r, "Deco_Drip", (0.05, 0.3, 0.035), (0.3, 0.35, 0), "cyan")


@prop
def Graffiti_Face(r):
    """Schablonen-Gesicht, 1,2 x 1,4 m."""
    paint(r, "Deco_Paint", (1.0, 1.1, 0.03), (0, 0.7, 0), "soot", (0, 0, 0))
    paint(r, "Deco_Paint", (0.3, 0.25, 0.035), (-0.25, 0.8, 0), "white")
    paint(r, "Deco_Paint", (0.3, 0.25, 0.035), (0.25, 0.8, 0), "white")
    paint(r, "Deco_Paint", (0.5, 0.1, 0.035), (0, 0.35, 0), "white")
    paint(r, "Deco_Paint", (0.12, 0.4, 0.035), (0, 0.55, 0), "redc")
    paint(r, "Deco_Paint", (1.2, 0.1, 0.035), (0, 1.35, 0), "redc")


@prop
def Graffiti_Poster(r):
    """Altes zerrissenes Plakat, 1,0 x 1,4 m."""
    paint(r, "Deco_Poster", (0.9, 1.3, 0.02), (0, 0.8, 0), "paper")
    paint(r, "Deco_Poster", (0.6, 0.5, 0.025), (-0.05, 1.0, 0), "blue")
    paint(r, "Deco_Poster", (0.7, 0.15, 0.025), (0, 0.55, 0), "redc")
    paint(r, "Deco_Tear", (0.3, 0.4, 0.03), (0.3, 1.3, 0), "soot", (0, 0, 20))
    paint(r, "Deco_Tape", (0.2, 0.08, 0.03), (-0.4, 1.4, 0), "yel", (0, 0, 30))


@prop
def Board_Graffiti(r):
    """Freistehende Sperrholzplatte auf zwei Pfosten, bemalt (Sichtschutz, Deckung)."""
    for x in (-0.9, 0.9):
        tb("Post", (0.1, 1.9, 0.1), (x, 0.95, -0.12), m("woodd"), r)
    tb("Board", (2.2, 1.5, 0.06), (0, 1.1, 0), m("woodl"), r)
    paint(r, "Deco_Paint", (1.5, 0.3, 0.04), (0, 1.3, 0.01), "lime", (0, 0, 8))
    paint(r, "Deco_Paint", (1.2, 0.1, 0.04), (0.2, 0.95, 0.01), "magenta", (0, 0, 8))
    paint(r, "Deco_Paint", (0.5, 0.5, 0.04), (-0.7, 0.7, 0.01), "cyan", (0, 0, 45))
    solid(r, "Board", (2.2, 1.9, 0.2), (0, 0.95, -0.05))


@prop
def StringLights(r):
    """Lichterkette zwischen zwei Masten. Light-Empty in der Mitte. 8 Glühbirnen (Glow_*)."""
    for x in (-2.0, 2.0):
        tb("Post", (0.08, 2.6, 0.08), (x, 1.3, 0), m("wood"), r)
    pts = [(-2.0 + i * 0.5, 2.55 - 0.45 * math.sin(math.pi * i / 8), 0) for i in range(9)]
    cols = ("#F2C94C", "#E0603A", "#6EC1D6", "#B6E04A")
    for i in range(8):
        seg("Wire", pts[i], pts[i + 1], 0.015, 0.015, m("iron"), r)
    for i in range(1, 8):
        x, y, z = pts[i]
        tb("Bulb", (0.1, 0.12, 0.1), (x, y - 0.1, z), M("Glow_bulb%d" % (i % 4), cols[i % 4]), r)
    lp.empty("Light", U(0, 2.0, 0.2), r)


@prop
def Lantern_Post(r):
    """Holzpfosten mit Haken, Laterne hängt am Pivot Anim_Lantern (schwingt um x, ca. +-10 Grad)."""
    wd = m("wood")
    tb("Post", (0.1, 2.2, 0.1), (0, 1.1, 0), wd, r)
    tb("Arm", (0.06, 0.06, 0.55), (0, 2.15, 0.25), wd, r)
    seg("Brace", (0, 1.8, 0), (0, 2.1, 0.3), 0.05, 0.05, wd, r)
    p = grp("Anim_Lantern", r, (0, 2.12, 0.5))
    tb("Chain", (0.015, 0.2, 0.015), (0, -0.1, 0), m("iron"), p)
    tb("Glass", (0.16, 0.26, 0.16), (0, -0.35, 0), M("Glow_lantern", "#FFE3A6"), p)
    for sx in (-0.09, 0.09):
        for sz in (-0.09, 0.09):
            tb("Cage", (0.03, 0.3, 0.03), (sx, -0.35, sz), m("iron"), p)
    tb("Cap", (0.26, 0.05, 0.26), (0, -0.18, 0), m("iron"), p)
    tb("Base", (0.22, 0.04, 0.22), (0, -0.52, 0), m("iron"), p)
    lp.empty("Light", U(0, -0.35, 0), p)


@prop
def Trash_Burnt(r):
    tc("Deco_Ash", 0.8, 0.03, (0, 0.02, 0), m("ash"), r, verts=9)
    tc("Barrel", 0.3, 0.9, (-0.3, 0.3, 0.1), m("char"), r, verts=9, rot=(0, 20, 90))
    tb("Plank", (0.1, 0.05, 1.0), (0.3, 0.15, -0.3), m("char"), r, rot=(0, 35, 12))
    tb("Plank", (0.1, 0.05, 0.8), (0.1, 0.12, 0.4), m("bark"), r, rot=(0, -50, -8))
    for x, z, ry in ((0.5, 0.2, 20), (-0.1, -0.5, 60)):
        ts("Bag", 0.25, (x, 0.18, z), m("bag"), r, segs=6, scale=(1, 0.7, 0.9))
    tc("Can", 0.04, 0.1, (0.6, 0.05, -0.4), m("steel"), r, verts=6, rot=(0, 0, 90))
    tc("Can", 0.04, 0.1, (-0.7, 0.05, 0.6), m("rust"), r, verts=6, rot=(0, 0, 90))
    tb("Deco_Frame", (0.5, 0.04, 0.4), (0.0, 0.3, 0.2), m("iron"), r, rot=(0, 15, 18))


@prop
def Tree_Fallen(r):
    g = grp("Log", r)
    bk = m("bark")
    tc("Trunk", 0.35, 4.0, (0, 0.38, 0), bk, g, verts=7, r2=0.25, rot=(0, 0, 90))
    tc("Deco_Cut", 0.3, 0.04, (-2.0, 0.38, 0), m("woodl"), g, verts=7, rot=(0, 0, 90))
    ts("Roots", 0.6, (-2.1, 0.62, 0), m("woodd"), g, segs=6, scale=(0.5, 1.0, 1.0))
    seg("Branch", (1.0, 0.5, 0), (1.5, 1.1, 0.6), 0.12, 0.12, bk, g)
    seg("Branch", (-0.2, 0.55, 0), (0.1, 1.0, -0.6), 0.1, 0.1, bk, g)
    ts("Crown", 0.9, (2.1, 0.65, 0), m("leaf"), g, segs=6, scale=(1.0, 0.8, 1.0))
    ts("Crown", 0.6, (1.3, 1.2, 0.7), m("leafd"), g, segs=6)
    solid(r, "Trunk", (4.0, 0.8, 0.7), (0, 0.4, 0))


@prop
def Planter_Overgrown(r):
    tb("Box", (1.2, 0.45, 0.5), (0, 0.23, 0), m("conc"), r)
    tb("Deco_Soil", (1.1, 0.04, 0.4), (0, 0.46, 0), m("soil"), r)
    for x, y, rad, k in ((-0.35, 0.65, 0.3, "plant"), (0.2, 0.75, 0.35, "plantl"), (0.45, 0.6, 0.22, "plant")):
        ts("Plant", rad, (x, y, 0), m(k), r, segs=6)
    tb("Vine", (0.06, 0.5, 0.04), (-0.62, 0.35, 0.28), m("plant"), r, rot=(0, 0, 8))
    tb("Vine", (0.06, 0.35, 0.04), (0.3, 0.3, 0.27), m("plantl"), r)
    for x, y in ((-0.2, 0.95), (0.25, 1.05), (0.5, 0.82)):
        ts("Flower", 0.05, (x, y, 0.1), m("fyel" if x < 0.4 else "fred"), r, segs=5)


# ----- Spielplatz (funktioniert: Pivot oben an der Stange) -----

@prop
def Swing_Fixed(r):
    """Schaukel mit zwei Sitzen. Anim_SwingSeat0/1 sind Empties genau an der Oberstange (y=2.4);
    Ketten und Sitz hängen als Kinder darunter. Zum Schwingen den Empty um die lokale x-Achse drehen (+-30 Grad)."""
    red, st = m("red"), m("steel")
    top = 2.4
    for x in (-1.6, 1.6):
        for z in (-0.8, 0.8):
            seg("Leg", (x, 0, z), (x, top, 0), 0.1, 0.1, red, r)
    tb("Bar", (3.5, 0.12, 0.12), (0, top, 0), red, r)
    for i, x in enumerate((-0.6, 0.6)):
        p = grp(f"Anim_SwingSeat{i}", r, (x, top - 0.06, 0))
        for s in (-0.22, 0.22):
            tb("Chain", (0.025, 1.75, 0.025), (s, -0.875, 0), st, p)
            tb("Hook", (0.06, 0.06, 0.06), (s, 0.0, 0), m("iron"), p)
        tb("Seat", (0.55, 0.06, 0.26), (0, -1.78, 0), m("blue" if i == 0 else "yel"), p)
    solid(r, "Frame", (0.3, 2.4, 1.8), (-1.6, 1.2, 0))
    solid(r, "Frame", (0.3, 2.4, 1.8), (1.6, 1.2, 0))


@prop
def Seesaw_Fixed(r):
    """Wippe. Anim_SeesawBoard: Pivot genau auf der Drehachse (y=0.5, Mitte), Brett liegt entlang z. Um die lokale x-Achse
    kippen (+-18 Grad): dann berühren die Enden gerade den Boden bzw. die Reifenstopper."""
    tb("Foot", (0.7, 0.1, 0.12), (0, 0.05, 0.4), m("red"), r)
    tb("Foot", (0.7, 0.1, 0.12), (0, 0.05, -0.4), m("red"), r)
    seg("Support", (-0.25, 0.05, 0), (-0.25, 0.46, 0), 0.08, 0.08, m("red"), r)
    seg("Support", (0.25, 0.05, 0), (0.25, 0.46, 0), 0.08, 0.08, m("red"), r)
    for z in (-1.35, 1.35):
        tc("Stopper", 0.17, 0.12, (0, 0.1, z), m("tire"), r, verts=8, rot=(0, 0, 90))
    p = grp("Anim_SeesawBoard", r, (0, 0.52, 0))
    tb("Board", (0.34, 0.07, 2.8), (0, 0, 0), m("yel"), p)
    tb("Pin", (0.5, 0.08, 0.08), (0, 0, 0), m("iron"), p)
    for s in (-1, 1):
        tb("Grip", (0.5, 0.05, 0.05), (0, 0.22, s * 1.05), m("iron"), p)
        tb("Grip", (0.05, 0.22, 0.05), (-0.2, 0.1, s * 1.05), m("iron"), p)
        tb("Grip", (0.05, 0.22, 0.05), (0.2, 0.1, s * 1.05), m("iron"), p)
    solid(r, "Base", (0.5, 0.5, 0.6), (0, 0.25, 0))


# ----- Bauen, Prüfen, Exportieren -----

def stats(root):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in lp.descendants(root) if o.type == 'MESH' and not o.name.startswith("COL_") for v in o.data.vertices]
    xs, ys, zs = [p.x for p in pts], [p.y for p in pts], [p.z for p in pts]
    kids = lp.descendants(root)
    tris = sum(len(o.data.polygons) for o in kids if o.type == 'MESH' and not o.name.startswith("COL_"))
    cols = sum(1 for o in kids if o.name.startswith("COL_"))
    marks = sorted({o.name.rstrip("0123456789") for o in kids if o.type == 'EMPTY' and (o.name.startswith("Anim_") or o.name == "Light")})
    return (round(max(xs) - min(xs), 2), round(max(ys) - min(ys), 2), round(max(zs), 2), round(min(zs), 2), cols, tris, marks)


def build_all():
    lp.reset()
    roots = []
    for fn in PROPS:
        r = lp.empty(fn.__name__)
        fn(r)
        roots.append(r)
    for r in roots:
        s = stats(r)
        print(f"{r.name}|{s[0]}|{s[1]}|{s[2]}|minY={s[3]}|COL={s[4]}|faces={s[5]}|{','.join(s[6])}")
    if KIT_EXPORT:
        lp.export_fbx(os.path.join(OUT, "suburbs_life.fbx"), roots)
        print("exported suburbs_life.fbx,", len(roots), "props")
    else:
        print("export off: suburbs_life.fbx", " ".join(r.name for r in roots))
    if LINEUP:
        for i, r in enumerate(roots):
            r.location = ((i % 8) * -6.0, -(i // 8) * 6.0, 0)
    else:
        lp.reset()


# kit2: neue Bauten aus tools/blender/kit2/<familie>.py ersetzen gleichnamige Funktionen (ohne Familien: unverändert)
import kit2.overrides  # noqa: E402
importlib.reload(kit2.overrides)
kit2.overrides.apply(globals())
build_all()
