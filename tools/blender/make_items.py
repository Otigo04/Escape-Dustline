"""Items, Rohstoffe, Waffen, Rüstung als kleine Low-Poly-Modelle. Ausführen in Blender: exec(open(pfad).read()).
Jedes Modell: FBX in Assets/_Project/Art/Models/Items/<id>.fbx, Ursprung in der Mitte (Waffen: am Griff, Lauf nach -Y).
Setze vorher TARGETS = [...] um nur einige zu bauen.
"""
import sys, os, importlib, math
import bpy
# Projektordner: aus __file__, sonst DUSTLINE_ROOT, sonst ~/Documents/GitHub/Escape-Dustline
_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp, props
importlib.reload(lp); importlib.reload(props)
import lp as _lp
from lp import cyl, sphere, wedge, empty, mat
from props import P


def box(name, size, loc, material, bevel=0.02, seg=2, **kw):
    """Wie lp.box, aber immer mit weicheren Kanten (mind. 3 Segmente)."""
    return _lp.box(name, size, loc, material, bevel, max(seg, 3), **kw)


def guard(r, y=0.0, z=0.02, material=None):
    """Abzugsbügel unter dem Gehäuse."""
    m = material or P['metal_d']
    box("GuardF", (0.018, 0.014, 0.06), (0, y - 0.045, z), m, 0.005, 1, parent=r)
    box("GuardB", (0.018, 0.014, 0.06), (0, y + 0.045, z), m, 0.005, 1, parent=r)
    box("GuardL", (0.018, 0.11, 0.014), (0, y, z - 0.03), m, 0.005, 1, parent=r)
    box("Trigger", (0.012, 0.014, 0.04), (0, y + 0.005, z), P['black'], 0.003, 1, rot=(-15, 0, 0), parent=r)

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Items")
os.makedirs(OUT, exist_ok=True)


def torus(name, major, minor, loc, material, parent, rot=(0, 0, 0), segs=20, minor_segs=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=segs, minor_segments=minor_segs)
    o = bpy.context.active_object
    lp._place(o, name, loc, rot, parent)
    return lp._finish(o, material, 0, 1)


GUNS = ("scrap_pistol", "dust_revolver", "rattler_smg", "hunting_rifle", "dustline_ar")


def add_muzzle_point(root):
    """Leeres Objekt "MuzzlePoint" an der Laufspitze (Lauf zeigt nach -Y): Unity setzt dort Mündungsfeuer und Geschoss an.
    Position: kleinstes Y aller Teile, Höhe und Breite vom Teil "Barrel"."""
    from mathutils import Vector
    parts = [o for o in lp.descendants(root) if o.type == 'MESH']
    min_y = min((o.matrix_world @ Vector(c)).y for o in parts for c in o.bound_box)
    barrel = next((o for o in parts if o.name.startswith("Barrel")), None)
    z = barrel.matrix_world.translation.z if barrel else 0.09
    x = barrel.matrix_world.translation.x if barrel else 0.0
    empty("MuzzlePoint", (x, min_y - 0.01, z), root)


def finish(item_id, root):
    if item_id in GUNS:
        add_muzzle_point(root)
    lp.export_fbx(os.path.join(OUT, item_id + ".fbx"), [root])


# ---------------- Rohstoffe ----------------
def scrap():
    r = empty("scrap")
    for i, (x, y, rz, s) in enumerate([(-0.07, 0.02, 20, 0.2), (0.07, -0.03, -35, 0.18), (0.0, 0.06, 70, 0.16)]):
        box("Plate%d" % i, (s, s * 0.7, 0.025), (x, y, 0.03 + i * 0.03), [P['metal'], P['metal_d'], P['concrete']][i], 0.008, 1, rot=(8 * i, -6, rz), parent=r)
    cyl("Gear", 0.07, 0.035, (0.0, -0.05, 0.14), P['metal_d'], 10, 0.006, 1, parent=r)
    cyl("GearHole", 0.025, 0.04, (0.0, -0.05, 0.14), P['black'], 8, 0, 1, parent=r)
    box("Bolt", (0.03, 0.12, 0.03), (0.1, 0.05, 0.12), P['orange'], 0.008, 1, rot=(0, 0, 40), parent=r)
    return r


def cloth():
    r = empty("cloth")
    for i, c in enumerate((P['canvas_r'], P['canvas'], P['canvas_b'])):
        box("Fold%d" % i, (0.24, 0.18, 0.05), (0, 0, 0.03 + i * 0.055), c, 0.02, 2, rot=(0, 0, 4 * i), parent=r)
    box("Stripe", (0.245, 0.03, 0.17), (0, -0.04, 0.09), P['white'], 0.008, 1, parent=r)
    return r


def metal():
    r = empty("metal")
    # Barren in einer kleinen Pyramide: 2 unten, 1 oben
    box("IngotA", (0.14, 0.07, 0.05), (-0.08, 0.0, 0.03), P['metal'], 0.012, 2, parent=r)
    box("IngotB", (0.14, 0.07, 0.05), (0.08, 0.0, 0.03), P['metal'], 0.012, 2, parent=r)
    box("IngotC", (0.14, 0.07, 0.05), (0.0, 0.0, 0.082), P['silver'], 0.012, 2, parent=r)
    box("IngotD", (0.14, 0.07, 0.05), (0.0, 0.085, 0.03), P['metal_d'], 0.012, 2, parent=r)
    return r


def electronics():
    r = empty("electronics")
    pcb = mat("Mat_PCB", "#2E7D5B")
    box("Board", (0.26, 0.18, 0.02), (0, 0, 0.02), pcb, 0.006, 1, parent=r)
    box("Chip", (0.07, 0.07, 0.025), (-0.04, 0.0, 0.044), P['black'], 0.006, 1, parent=r)
    box("Chip2", (0.04, 0.05, 0.02), (0.05, 0.03, 0.04), P['black'], 0.005, 1, parent=r)
    for i in range(3):
        cyl("Cap", 0.014, 0.04, (0.08, -0.05 + i * 0.03, 0.05), P['blue'] if i % 2 == 0 else P['orange'], 8, 0.003, 1, parent=r)
    for i in range(5):
        box("Pin", (0.012, 0.012, 0.012), (-0.11, -0.06 + i * 0.03, 0.036), P['gold'], 0.002, 1, parent=r)
    return r


# ---------------- Wertgegenstände ----------------
def old_watch():
    r = empty("old_watch")
    cyl("Case", 0.075, 0.03, (0, 0, 0.04), P['gold'], 20, 0.008, 2, parent=r)
    cyl("Face", 0.058, 0.032, (0, 0, 0.044), P['white'], 20, 0.002, 1, parent=r)
    box("HandA", (0.01, 0.05, 0.01), (0, -0.02, 0.064), P['black'], 0.002, 1, parent=r)
    box("HandB", (0.035, 0.01, 0.01), (0.015, 0.0, 0.066), P['black'], 0.002, 1, parent=r)
    box("Crown", (0.02, 0.025, 0.02), (0.0, 0.085, 0.04), P['gold'], 0.005, 1, parent=r)
    box("StrapA", (0.06, 0.12, 0.012), (0, -0.14, 0.025), P['leather'], 0.005, 1, parent=r)
    box("StrapB", (0.06, 0.1, 0.012), (0, 0.15, 0.025), P['leather'], 0.005, 1, parent=r)
    return r


def gold_ring():
    r = empty("gold_ring")
    torus("Band", 0.075, 0.02, (0, 0, 0.095), P['gold'], r, (90, 0, 0), 24, 10)
    box("Setting", (0.04, 0.04, 0.03), (0, 0, 0.18), P['gold'], 0.008, 1, parent=r)
    sphere("Gem", 0.032, (0, 0, 0.21), mat("Mat_Gem", "#5CC8E8", 0.15), 10, (1, 1, 1.1), parent=r)
    return r


def silver_locket():
    r = empty("silver_locket")
    box("Body", (0.13, 0.04, 0.15), (0, 0, 0.09), P['silver'], 0.04, 3, parent=r)
    box("Inlay", (0.08, 0.045, 0.09), (0, 0, 0.09), P['white'], 0.03, 2, parent=r)
    torus("Loop", 0.025, 0.007, (0, 0, 0.18), P['silver'], r, (90, 0, 0), 12, 6)
    torus("Chain", 0.1, 0.006, (0, 0, 0.26), P['silver'], r, (0, 0, 0), 24, 5)
    return r


# ---------------- Verbrauchsgüter ----------------
def bandage():
    r = empty("bandage")
    cyl("Roll", 0.085, 0.14, (0, 0, 0.085), P['white'], 18, 0.015, 2, parent=r, rot=(90, 0, 0))
    cyl("Core", 0.03, 0.15, (0, 0, 0.085), P['plaster_d'], 10, 0, 1, parent=r, rot=(90, 0, 0))
    box("CrossH", (0.1, 0.145, 0.03), (0, 0, 0.17), P['red'], 0.005, 1, parent=r)
    box("Tail", (0.1, 0.1, 0.012), (0, -0.115, 0.016), P['white'], 0.004, 1, parent=r)
    box("Tape", (0.102, 0.03, 0.014), (0, -0.16, 0.016), P['red'], 0.003, 1, parent=r)
    return r


def painkillers():
    r = empty("painkillers")
    amber = mat("Mat_Amber", "#E59A3B", 0.2)
    cyl("Bottle", 0.06, 0.15, (0, 0, 0.085), amber, 16, 0.012, 2, parent=r)
    cyl("Cap", 0.064, 0.04, (0, 0, 0.18), P['white'], 16, 0.01, 1, parent=r)
    cyl("Label", 0.0615, 0.07, (0, 0, 0.085), P['white'], 16, 0.002, 1, parent=r)
    return r


def energy_bar():
    r = empty("energy_bar")
    box("Wrapper", (0.22, 0.08, 0.03), (0, 0, 0.03), P['green'], 0.012, 2, parent=r)
    box("Stripe", (0.2, 0.086, 0.012), (0, 0, 0.033), P['yellow'], 0.004, 1, parent=r)
    box("EndA", (0.02, 0.09, 0.025), (0.115, 0, 0.03), P['green'], 0.006, 1, parent=r)
    box("EndB", (0.02, 0.09, 0.025), (-0.115, 0, 0.03), P['green'], 0.006, 1, parent=r)
    return r


def medkit():
    r = empty("medkit")
    box("Case", (0.3, 0.12, 0.2), (0, 0, 0.1), P['white'], 0.035, 3, parent=r)
    box("Lid", (0.31, 0.125, 0.015), (0, 0, 0.2), P['red'], 0.006, 1, parent=r)
    box("CrossH", (0.13, 0.13, 0.04), (0, 0, 0.1), P['red'], 0.008, 1, parent=r)
    box("CrossV", (0.04, 0.13, 0.13), (0, 0, 0.1), P['red'], 0.008, 1, parent=r)
    box("Handle", (0.14, 0.03, 0.03), (0, 0, 0.225), P['metal_d'], 0.008, 1, parent=r)
    box("Clasp", (0.03, 0.14, 0.04), (0.1, 0, 0.18), P['metal'], 0.006, 1, parent=r)
    return r


def adrenaline():
    r = empty("adrenaline")
    cyl("Barrel", 0.028, 0.2, (0, 0, 0.1), P['glass'], 12, 0.004, 1, parent=r, rot=(90, 0, 0))
    cyl("Fluid", 0.022, 0.12, (0, 0.03, 0.1), P['yellow'], 12, 0.002, 1, parent=r, rot=(90, 0, 0))
    cyl("Needle", 0.006, 0.12, (0, -0.16, 0.1), P['silver'], 6, 0, 1, parent=r, rot=(90, 0, 0))
    cyl("Plunger", 0.01, 0.1, (0, 0.17, 0.1), P['metal_d'], 8, 0.002, 1, parent=r, rot=(90, 0, 0))
    box("Thumb", (0.07, 0.015, 0.04), (0, 0.23, 0.1), P['red'], 0.005, 1, parent=r)
    box("Flange", (0.08, 0.012, 0.03), (0, 0.095, 0.1), P['metal_d'], 0.004, 1, parent=r)
    return r


# ---------------- Waffen (Griff im Ursprung, Lauf nach -Y, oben = +Z) ----------------
def gun_scrap_pistol():
    r = empty("scrap_pistol")
    box("Slide", (0.055, 0.26, 0.07), (0, -0.1, 0.07), P['metal_d'], 0.012, 2, parent=r)
    box("Barrel", (0.035, 0.1, 0.035), (0, -0.28, 0.075), P['metal'], 0.008, 1, parent=r)
    box("Grip", (0.05, 0.07, 0.15), (0, 0.02, -0.02), P['wood'], 0.012, 2, rot=(-12, 0, 0), parent=r)
    box("Tape", (0.06, 0.045, 0.075), (0, -0.04, 0.07), P['orange'], 0.008, 1, parent=r)
    box("Sight", (0.015, 0.02, 0.02), (0, 0.03, 0.115), P['black'], 0.003, 1, parent=r)
    guard(r, -0.07, 0.03)
    return r


def gun_revolver():
    r = empty("dust_revolver")
    box("Frame", (0.05, 0.14, 0.08), (0, -0.04, 0.07), P['metal'], 0.012, 2, parent=r)
    cyl("Drum", 0.05, 0.08, (0, -0.1, 0.07), P['metal_d'], 10, 0.008, 1, parent=r, rot=(90, 0, 0))
    box("Barrel", (0.04, 0.24, 0.04), (0, -0.26, 0.095), P['metal'], 0.008, 1, parent=r)
    box("Grip", (0.05, 0.075, 0.16), (0, 0.03, -0.02), P['wood_d'], 0.015, 2, rot=(-18, 0, 0), parent=r)
    box("Hammer", (0.02, 0.04, 0.045), (0, 0.04, 0.12), P['metal_d'], 0.005, 1, rot=(25, 0, 0), parent=r)
    cyl("Band", 0.052, 0.012, (0, -0.1, 0.07), P['gold'], 10, 0.003, 1, parent=r, rot=(90, 0, 0))
    guard(r, -0.045, 0.02)
    return r


def gun_smg():
    r = empty("rattler_smg")
    box("Body", (0.07, 0.38, 0.1), (0, -0.14, 0.08), P['metal_d'], 0.015, 2, parent=r)
    box("Barrel", (0.04, 0.16, 0.04), (0, -0.4, 0.09), P['metal'], 0.008, 1, parent=r)
    box("Shroud", (0.06, 0.15, 0.06), (0, -0.33, 0.085), P['orange'], 0.012, 1, parent=r)
    box("Mag", (0.045, 0.07, 0.2), (0, -0.12, -0.07), P['metal'], 0.01, 1, rot=(8, 0, 0), parent=r)
    box("Grip", (0.05, 0.07, 0.14), (0, 0.02, -0.02), P['rubber'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.04, 0.2, 0.05), (0, 0.17, 0.08), P['metal_d'], 0.01, 1, parent=r)
    box("Sight", (0.02, 0.03, 0.03), (0, -0.05, 0.15), P['black'], 0.004, 1, parent=r)
    guard(r, -0.04, 0.02)
    box("Vent", (0.072, 0.1, 0.02), (0, -0.3, 0.115), P['black'], 0.004, 1, parent=r)
    return r


def gun_hunting_rifle():
    r = empty("hunting_rifle")
    box("Stock", (0.06, 0.34, 0.1), (0, 0.15, 0.05), P['wood'], 0.02, 2, rot=(-4, 0, 0), parent=r)
    box("Fore", (0.055, 0.3, 0.07), (0, -0.2, 0.07), P['wood'], 0.015, 2, parent=r)
    box("Receiver", (0.05, 0.2, 0.07), (0, -0.04, 0.095), P['metal_d'], 0.01, 1, parent=r)
    box("Barrel", (0.03, 0.5, 0.03), (0, -0.6, 0.105), P['metal'], 0.006, 1, parent=r)
    cyl("Scope", 0.03, 0.22, (0, -0.06, 0.17), P['black'], 12, 0.006, 1, parent=r, rot=(90, 0, 0))
    cyl("Lens", 0.034, 0.03, (0, -0.19, 0.17), P['glass'], 12, 0.002, 1, parent=r, rot=(90, 0, 0))
    box("Mount", (0.02, 0.1, 0.05), (0, -0.06, 0.14), P['metal_d'], 0.004, 1, parent=r)
    box("Grip", (0.05, 0.07, 0.14), (0, 0.02, -0.02), P['wood'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    guard(r, -0.05, 0.03)
    box("Bolt", (0.014, 0.05, 0.014), (0.045, -0.02, 0.105), P['metal'], 0.004, 1, parent=r)
    return r


def gun_ar():
    r = empty("dustline_ar")
    box("Body", (0.065, 0.42, 0.1), (0, -0.1, 0.08), P['black'], 0.014, 2, parent=r)
    box("Hand", (0.07, 0.3, 0.07), (0, -0.4, 0.075), P['metal_d'], 0.012, 2, parent=r)
    box("Barrel", (0.025, 0.2, 0.025), (0, -0.66, 0.08), P['silver'], 0.005, 1, parent=r)
    box("Mag", (0.05, 0.08, 0.24), (0, -0.08, -0.08), P['blue'], 0.012, 2, rot=(14, 0, 0), parent=r)
    box("Grip", (0.05, 0.07, 0.14), (0, 0.03, -0.02), P['rubber'], 0.012, 2, rot=(-15, 0, 0), parent=r)
    box("Stock", (0.055, 0.26, 0.09), (0, 0.27, 0.07), P['black'], 0.014, 2, parent=r)
    box("Rail", (0.03, 0.36, 0.02), (0, -0.12, 0.14), P['metal'], 0.004, 1, parent=r)
    box("Sight", (0.04, 0.07, 0.05), (0, -0.1, 0.17), P['red'], 0.01, 1, parent=r)
    box("Accent", (0.068, 0.05, 0.02), (0, -0.42, 0.115), P['gold'], 0.004, 1, parent=r)
    guard(r, -0.01, 0.03)
    box("Muzzle", (0.04, 0.06, 0.04), (0, -0.78, 0.08), P['black'], 0.008, 1, parent=r)
    return r


# ---------------- Rüstung ----------------
def scrap_vest():
    r = empty("scrap_vest")
    box("Body", (0.38, 0.17, 0.4), (0, 0, 0.22), P['canvas'], 0.07, 3, parent=r)
    for i, x in enumerate((-0.1, 0.1)):
        box("Plate", (0.14, 0.04, 0.22), (x, -0.095, 0.26), P['metal'], 0.02, 2, parent=r)
    box("Strap", (0.07, 0.19, 0.1), (-0.14, 0, 0.44), P['leather'], 0.02, 1, parent=r)
    box("Strap", (0.07, 0.19, 0.1), (0.14, 0, 0.44), P['leather'], 0.02, 1, parent=r)
    box("Belt", (0.4, 0.18, 0.04), (0, 0, 0.08), P['leather'], 0.01, 1, parent=r)
    return r


def work_helmet():
    r = empty("work_helmet")
    sphere("Dome", 0.16, (0, 0, 0.12), P['yellow'], 16, (1, 1, 0.8), parent=r)
    box("Brim", (0.26, 0.34, 0.025), (0, -0.04, 0.045), P['yellow'], 0.01, 1, parent=r)
    box("Ridge", (0.04, 0.3, 0.04), (0, 0, 0.25), P['orange'], 0.012, 1, parent=r)
    box("Lamp", (0.07, 0.04, 0.05), (0, -0.16, 0.14), P['glow'], 0.01, 1, parent=r)
    return r


def trail_boots():
    r = empty("trail_boots")
    for sx in (-1, 1):
        box("Sole", (0.12, 0.28, 0.04), (0.09 * sx, -0.02, 0.02), P['rubber'], 0.01, 1, parent=r)
        box("Shoe", (0.1, 0.22, 0.09), (0.09 * sx, -0.04, 0.075), P['leather'], 0.025, 2, parent=r)
        box("Shaft", (0.1, 0.1, 0.17), (0.09 * sx, 0.03, 0.15), P['leather'], 0.025, 2, parent=r)
        box("Cuff", (0.11, 0.11, 0.03), (0.09 * sx, 0.03, 0.245), P['wood_d'], 0.01, 1, parent=r)
        box("Lace", (0.03, 0.02, 0.1), (0.09 * sx, -0.1, 0.1), P['cloth'], 0.005, 1, parent=r)
    return r


# ---------------- Munition und Granate ----------------
def cartridge(r, x, y, z, radius, length, lying=False):
    """Eine Patrone: Messinghülse mit kupferner Spitze, stehend oder liegend."""
    brass, tip = P['gold'], P['orange']
    if lying:
        cyl("Case", radius, length, (x, y, z), brass, 10, 0.003, 1, parent=r, rot=(90, 0, 0))
        cyl("Tip", radius * 0.72, length * 0.34, (x, y - length * 0.62, z), tip, 10, radius * 0.4, 1, parent=r, rot=(90, 0, 0))
    else:
        cyl("Case", radius, length, (x, y, z + length / 2), brass, 10, 0.003, 1, parent=r)
        cyl("Tip", radius * 0.72, length * 0.36, (x, y, z + length * 1.14), tip, 10, radius * 0.4, 1, parent=r)


def ammo_pistol():
    r = empty("ammo_pistol")
    olive = mat("Mat_Olive", "#5B6B3A")
    box("Box", (0.2, 0.13, 0.1), (0.0, 0.03, 0.05), olive, 0.014, 2, parent=r)
    box("Label", (0.205, 0.135, 0.032), (0.0, 0.03, 0.05), P['orange'], 0.006, 1, parent=r)
    for i in range(4):
        cartridge(r, -0.06 + i * 0.04, 0.03, 0.098, 0.016, 0.045)
    cartridge(r, -0.05, -0.085, 0.018, 0.017, 0.055, lying=True)
    cartridge(r, 0.02, -0.09, 0.018, 0.017, 0.055, lying=True)
    return r


def ammo_rifle():
    r = empty("ammo_rifle")
    olive = mat("Mat_Olive", "#5B6B3A")
    box("Box", (0.24, 0.12, 0.13), (0.0, 0.03, 0.065), olive, 0.014, 2, parent=r)
    box("Label", (0.245, 0.125, 0.04), (0.0, 0.03, 0.065), P['blue'], 0.006, 1, parent=r)
    for i in range(5):
        cartridge(r, -0.082 + i * 0.041, 0.03, 0.126, 0.016, 0.075)
    for i in range(2):
        cartridge(r, -0.04 + i * 0.07, -0.085, 0.02, 0.019, 0.1, lying=True)
    return r


def frag_grenade():
    r = empty("frag_grenade")
    olive = mat("Mat_Olive", "#5B6B3A")
    sphere("Body", 0.085, (0, 0, 0.095), olive, 14, (1, 1, 1.12), parent=r)
    for z in (0.065, 0.095, 0.125):
        torus("Groove", 0.085 if z == 0.095 else 0.078, 0.006, (0, 0, z), P['black'], r, segs=18, minor_segs=6)
    cyl("Neck", 0.035, 0.035, (0, 0, 0.2), P['metal_d'], 10, 0.004, 1, parent=r)
    cyl("Cap", 0.028, 0.02, (0, 0, 0.228), P['metal'], 10, 0.004, 1, parent=r)
    box("Lever", (0.032, 0.02, 0.14), (0.085, 0, 0.165), P['metal'], 0.005, 1, rot=(0, -26, 0), parent=r)
    box("LeverTop", (0.075, 0.022, 0.016), (0.035, 0, 0.225), P['metal'], 0.004, 1, parent=r)
    torus("Ring", 0.028, 0.006, (-0.05, 0, 0.228), P['gold'], r, rot=(90, 0, 0), segs=16, minor_segs=6)
    box("Stripe", (0.172, 0.03, 0.022), (0, 0, 0.095), P['yellow'], 0.004, 1, parent=r)
    return r


# ---------------- Rucksäcke (liegen am Boden, getragen wird der Teil am Charaktermodell) ----------------
def _pack(item_id, color, w, d, h, roll=False, pockets=False):
    r = empty(item_id)
    body = mat("Mat_" + item_id, color)
    box("Body", (w, d, h), (0, 0, h / 2), body, 0.04, 3, parent=r)
    box("Flap", (w * 0.9, d * 0.3, h * 0.34), (0, -d / 2 - 0.01, h * 0.78), body, 0.02, 2, parent=r)
    box("Pocket", (w * 0.64, d * 0.3, h * 0.36), (0, -d / 2 - 0.02, h * 0.3), P['canvas'], 0.02, 2, parent=r)
    box("Buckle", (0.035, 0.025, 0.05), (0, -d / 2 - 0.055, h * 0.66), P['metal'], 0.006, 1, parent=r)
    for sx in (-1, 1):
        box("Strap", (0.045, 0.05, h * 0.8), (sx * w * 0.28, d / 2 + 0.015, h * 0.5), P['leather'], 0.012, 1, parent=r)
        if pockets:
            box("Side", (w * 0.2, d * 0.6, h * 0.45), (sx * (w / 2 + w * 0.08), 0, h * 0.3), P['canvas'], 0.02, 2, parent=r)
    if roll:
        cyl("Roll", h * 0.14, w * 1.08, (0, 0, h + h * 0.11), P['canvas_r'], 12, 0.01, 1, parent=r, rot=(0, 90, 0))
    return r


def pack_small():
    return _pack("pack_small", "#8C6640", 0.26, 0.15, 0.24)


def pack_scout():
    return _pack("pack_scout", "#3E7D74", 0.32, 0.18, 0.34, roll=True)


def pack_big():
    return _pack("pack_big", "#57613D", 0.36, 0.22, 0.44, roll=True, pockets=True)


MAKERS = {
    "scrap": scrap, "cloth": cloth, "metal": metal, "electronics": electronics,
    "old_watch": old_watch, "gold_ring": gold_ring, "silver_locket": silver_locket,
    "bandage": bandage, "painkillers": painkillers, "energy_bar": energy_bar, "medkit": medkit, "adrenaline": adrenaline,
    "scrap_pistol": gun_scrap_pistol, "dust_revolver": gun_revolver, "rattler_smg": gun_smg, "hunting_rifle": gun_hunting_rifle, "dustline_ar": gun_ar,
    "scrap_vest": scrap_vest, "work_helmet": work_helmet, "trail_boots": trail_boots,
    "ammo_pistol": ammo_pistol, "ammo_rifle": ammo_rifle, "frag_grenade": frag_grenade,
    "pack_small": pack_small, "pack_scout": pack_scout, "pack_big": pack_big,
}

_targets = globals().get("TARGETS")
if _targets is None:
    _targets = list(MAKERS)
for _id in _targets:
    lp.reset()
    props.palette()
    root = MAKERS[_id]()
    if globals().get("EXPORT", True):
        finish(_id, root)
print("items done")
