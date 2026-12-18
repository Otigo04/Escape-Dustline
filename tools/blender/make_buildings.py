"""Gebäude als begehbare Schnitträume. In Blender: exec(open(pfad).read()).
Rückwände bei Blender -X und -Y, offen bei +X/+Y (so steht die Unity-Kamera). Ursprung = Mitte der Grundfläche.
Exportiert je Gebäude eine FBX nach Assets/_Project/Art/Models/Buildings.
Namen: Floor/Wall_*/Prop_* haben Kollision in Unity, Deco_* nicht. Das Empty 'Interact' ist der Interaktionspunkt.
"""
import sys, os, importlib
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
from lp import box, cyl, sphere, wedge, empty, mat
from props import P

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Buildings")
os.makedirs(OUT, exist_ok=True)
WALL_H = 2.7
FLOOR = 0.12


def shell(root, W, D, wall, floor, accent, trim):
    box("Floor", (W, D, FLOOR), (0, 0, FLOOR / 2), floor, 0.03, 2, parent=root)
    box("Wall_Back", (W, 0.25, WALL_H), (0, -D / 2 + 0.125, FLOOR + WALL_H / 2), wall, 0.03, 2, parent=root)
    box("Wall_Side", (0.25, D - 0.25, WALL_H), (-W / 2 + 0.125, 0.125, FLOOR + WALL_H / 2), wall, 0.03, 2, parent=root)
    # Sockel und Dachkante in Akzentfarbe
    box("Deco_TrimBack", (W + 0.1, 0.34, 0.16), (0, -D / 2 + 0.12, FLOOR + WALL_H + 0.05), accent, 0.04, 2, parent=root)
    box("Deco_TrimSide", (0.34, D + 0.1, 0.16), (-W / 2 + 0.12, 0, FLOOR + WALL_H + 0.05), accent, 0.04, 2, parent=root)
    box("Deco_SkirtBack", (W - 0.2, 0.05, 0.28), (0, -D / 2 + 0.275, FLOOR + 0.14), trim, 0.02, 1, parent=root)
    box("Deco_SkirtSide", (0.05, D - 0.4, 0.28), (-W / 2 + 0.275, 0.1, FLOOR + 0.14), trim, 0.02, 1, parent=root)
    # Eckpfosten an den offenen Ecken
    for (x, y) in ((W / 2 - 0.1, -D / 2 + 0.1), (-W / 2 + 0.1, D / 2 - 0.1)):
        box("Wall_Post", (0.2, 0.2, WALL_H), (x, y, FLOOR + WALL_H / 2), trim, 0.03, 2, parent=root)
    # Fenster in den Rückwänden
    for i, x in enumerate((-W / 4 - 0.4, W / 4 + 0.6)):
        box("Deco_WinFrame", (1.1, 0.06, 0.9), (x, -D / 2 + 0.28, 1.75), trim, 0.02, 1, parent=root)
        box("Deco_WinGlass", (0.92, 0.03, 0.72), (x, -D / 2 + 0.31, 1.75), P['glass'], 0.01, 1, parent=root)
    for y in (-D / 4 + 0.3, D / 4):
        box("Deco_WinFrame", (0.06, 1.1, 0.9), (-W / 2 + 0.28, y, 1.75), trim, 0.02, 1, parent=root)
        box("Deco_WinGlass", (0.03, 0.92, 0.72), (-W / 2 + 0.31, y, 1.75), P['glass'], 0.01, 1, parent=root)


def partition(root, x, D, gap_from, gap_to, material, accent):
    """Niedrige Trennwand bei x, parallel zu Y, mit Türlücke."""
    h = 1.1
    y0, y1 = -D / 2 + 0.25, D / 2
    a = gap_from - y0
    if a > 0.05:
        box("Wall_Part", (0.18, a, h), (x, y0 + a / 2, FLOOR + h / 2), material, 0.03, 2, parent=root)
    b = y1 - gap_to
    if b > 0.05:
        box("Wall_Part", (0.18, b, h), (x, gap_to + b / 2, FLOOR + h / 2), material, 0.03, 2, parent=root)
    box("Deco_PartTop", (0.26, y1 - y0, 0.06), (x, (y0 + y1) / 2, FLOOR + h + 0.03), accent, 0.02, 1, parent=root)


def finish(name, root, interact):
    empty("Interact", interact, root)
    path = os.path.join(OUT, name + ".fbx")
    lp.export_fbx(path, [root])
    print("exported", path)


def build_weapon_forge():
    W, D = 7.0, 6.0
    root = empty("WeaponForge")
    shell(root, W, D, P['plaster'], P['tile'], P['orange'], P['wood_d'])
    partition(root, -0.4, D, D / 2 - 2.6, D / 2 - 1.2, P['plaster_d'], P['orange'])
    # Waffenkammer (hinten links)
    props.rack("Prop_RackA", root, (-2.0, -D / 2 + 0.4, FLOOR), 2.2)
    props.rack("Prop_RackB", root, (-W / 2 + 0.45, 0.2, FLOOR), 2.2, rot=-90, items=('pistol', 'pistol', 'rifle'))
    props.desk("Prop_Desk", root, (-1.7, 1.2, FLOOR), rot=0)
    props.crate("Prop_CrateA", root, (-3.0, 2.3, FLOOR), 0.8, 12)
    props.crate("Prop_CrateB", root, (-3.1, 1.4, FLOOR), 0.6, -8)
    # Schmiedehalle
    props.furnace("Prop_Furnace", root, (1.4, -D / 2 + 0.95, FLOOR))
    props.anvil("Prop_Anvil", root, (1.6, -0.5, FLOOR), rot=0)
    props.barrel("Prop_Water", root, (3.0, -2.35, FLOOR), 0.36, 0.85, P['blue'])
    props.table("Prop_Bench", root, (3.0, -0.4, FLOOR), (0.8, 1.7), 0.85, P['wood'], rot=0)
    box("Deco_PartA", (0.3, 0.18, 0.1), (3.0, -0.8, FLOOR + 0.95), P['metal'], 0.02, 1, parent=root)
    box("Deco_PartB", (0.5, 0.1, 0.06), (3.0, 0.1, FLOOR + 0.92), P['metal_d'], 0.02, 1, parent=root)
    # Schleifstein
    cyl("Prop_WheelBase", 0.1, 0.9, (3.0, 1.9, FLOOR + 0.45), P['wood_d'], 8, 0, 1, parent=root)
    cyl("Deco_Wheel", 0.38, 0.12, (3.0, 1.9, FLOOR + 0.95), P['concrete'], 18, 0.02, 1, parent=root, rot=(0, 90, 0))
    props.lamp_post("Deco_Lamp", root, (-W / 2 + 0.3, D / 2 - 0.3, FLOOR), 2.2)
    props.sign("Deco_Sign", root, (0.4, -D / 2 + 0.38, FLOOR + WALL_H + 0.55), P['orange'], 3.0, 0.8)
    box("Deco_SignGunA", (0.9, 0.05, 0.22), (0.4, -D / 2 + 0.46, FLOOR + WALL_H + 0.62), P['white'], 0.02, 1, parent=root)
    box("Deco_SignGunB", (0.22, 0.05, 0.36), (0.1, -D / 2 + 0.46, FLOOR + WALL_H + 0.45), P['white'], 0.02, 1, parent=root)
    finish("WeaponForge", root, (1.2, 1.0, FLOOR))


def build_armor_forge():
    W, D = 7.0, 6.0
    root = empty("ArmorForge")
    shell(root, W, D, P['plaster'], P['tile_d'], P['blue'], P['wood_d'])
    partition(root, -0.4, D, D / 2 - 2.6, D / 2 - 1.2, P['plaster_d'], P['blue'])
    # Lager für Stoff hinten links
    props.shelf("Prop_ShelfA", root, (-2.0, -D / 2 + 0.55, FLOOR), 2.4, 0.55, 2.2, 4)
    props.shelf("Prop_ShelfB", root, (-W / 2 + 0.55, 0.3, FLOOR), 2.4, 0.55, 2.2, 4, rot=-90)
    for i, c in enumerate((P['canvas_r'], P['canvas_b'], P['green'])):
        props.cloth_roll("Deco_Roll%d" % i, root, (-2.6 + i * 0.35, 1.8, FLOOR), c)
    props.crate("Prop_CrateA", root, (-3.0, 2.4, FLOOR), 0.7, 5)
    # Werkstatt
    props.mannequin("Prop_ManA", root, (1.0, -2.2, FLOOR), P['red'])
    props.mannequin("Prop_ManB", root, (2.3, -2.2, FLOOR), P['blue'])
    props.mannequin("Prop_ManC", root, (3.0, -0.8, FLOOR), P['green'], rot=-30)
    props.table("Prop_Sewing", root, (1.4, 0.0, FLOOR), (1.8, 0.9), 0.85, P['wood_l'], rot=0)
    box("Deco_Machine", (0.4, 0.25, 0.28), (1.0, 0.0, FLOOR + 1.03), P['metal_d'], 0.04, 2, parent=root)
    box("Deco_Fabric", (0.6, 0.5, 0.05), (1.9, 0.05, FLOOR + 0.9), P['canvas_r'], 0.02, 1, parent=root)
    props.anvil("Prop_Anvil", root, (3.0, 1.2, FLOOR), rot=90)
    # Leder-Trockengestell
    for sx in (-1, 1):
        box("Prop_Rack", (0.1, 0.1, 1.8), (1.2 + sx * 0.9, 2.3, FLOOR + 0.9), P['wood_d'], 0.02, 1, parent=root)
    box("Prop_RackBar", (1.9, 0.08, 0.08), (1.2, 2.3, FLOOR + 1.75), P['wood_d'], 0.02, 1, parent=root)
    for i in range(3):
        box("Deco_Hide", (0.45, 0.04, 0.85), (0.7 + i * 0.5, 2.3, FLOOR + 1.3), P['leather'], 0.03, 2, parent=root)
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.2, D / 2 - 0.2, FLOOR), 2.2)
    props.sign("Deco_Sign", root, (0.4, -D / 2 + 0.38, FLOOR + WALL_H + 0.55), P['blue'], 3.0, 0.8)
    box("Deco_SignShield", (0.5, 0.05, 0.5), (0.4, -D / 2 + 0.46, FLOOR + WALL_H + 0.55), P['white'], 0.1, 2, parent=root)
    finish("ArmorForge", root, (1.4, 1.0, FLOOR))


def build_storage():
    W, D = 6.0, 6.0
    root = empty("Storage")
    shell(root, W, D, P['concrete'], P['tile_d'], P['green'], P['metal_d'])
    partition(root, -0.9, D, D / 2 - 2.5, D / 2 - 1.1, P['plaster_d'], P['green'])
    # Büro (hinten links)
    props.desk("Prop_Desk", root, (-2.0, -D / 2 + 0.7, FLOOR))
    props.locker_row("Prop_Lockers", root, (-W / 2 + 0.45, 0.2, FLOOR), 3, rot=-90)
    box("Prop_Chair", (0.45, 0.45, 0.5), (-2.0, -1.5, FLOOR + 0.25), P['rubber'], 0.05, 2, parent=root)
    props.crate("Prop_CrateA", root, (-2.2, 2.3, FLOOR), 0.7, 5)
    # Halle
    props.shelf("Prop_ShelfA", root, (0.9, -D / 2 + 0.55, FLOOR), 2.0, 0.55, 2.3, 4)
    props.shelf("Prop_ShelfB", root, (2.4, -D / 2 + 0.55, FLOOR), 1.0, 0.55, 2.3, 4)
    props.pallet_stack("Prop_Pallets", root, (1.0, 0.0, FLOOR), 3, 8)
    props.crate("Prop_CrateB", root, (2.5, -0.9, FLOOR), 1.0, 0)
    props.crate("Prop_CrateC", root, (2.5, -0.9, FLOOR + 1.0), 0.7, 20)
    props.barrel("Prop_BarrelA", root, (2.6, 1.0, FLOOR), 0.36, 0.9, P['green'])
    props.barrel("Prop_BarrelB", root, (2.2, 1.7, FLOOR), 0.36, 0.9, P['yellow'])
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.2, D / 2 - 0.2, FLOOR), 2.2)
    props.sign("Deco_Sign", root, (0.0, -D / 2 + 0.38, FLOOR + WALL_H + 0.55), P['green'], 2.8, 0.8)
    box("Deco_SignBox", (0.5, 0.05, 0.4), (0.0, -D / 2 + 0.46, FLOOR + WALL_H + 0.55), P['white'], 0.04, 2, parent=root)
    finish("Storage", root, (1.4, 1.5, FLOOR))


def build_container():
    W, D = 4.0, 4.0
    root = empty("Container")
    steel = mat("Mat_Steel", "#6C8F7E", 0.55, 0.35)
    box("Floor", (W, D, FLOOR), (0, 0, FLOOR / 2), P['metal_d'], 0.03, 2, parent=root)
    box("Wall_Back", (W, 0.2, 2.5), (0, -D / 2 + 0.1, FLOOR + 1.25), steel, 0.03, 2, parent=root)
    box("Wall_Side", (0.2, D - 0.2, 2.5), (-W / 2 + 0.1, 0.1, FLOOR + 1.25), steel, 0.03, 2, parent=root)
    for i in range(7):  # Wellblech-Rippen
        x = -W / 2 + 0.35 + i * 0.55
        box("Deco_RibBack", (0.12, 0.06, 2.4), (x, -D / 2 - 0.02, FLOOR + 1.25), steel, 0.02, 1, parent=root)
    for i in range(7):
        y = -D / 2 + 0.55 + i * 0.5
        box("Deco_RibSide", (0.06, 0.12, 2.4), (-W / 2 - 0.02, y, FLOOR + 1.25), steel, 0.02, 1, parent=root)
    box("Deco_Roof", (W + 0.1, 0.5, 0.14), (0, -D / 2 + 0.2, FLOOR + 2.55), P['yellow'], 0.03, 2, parent=root)
    box("Deco_RoofS", (0.5, D + 0.1, 0.14), (-W / 2 + 0.2, 0, FLOOR + 2.55), P['yellow'], 0.03, 2, parent=root)
    # Tresore und Schließfächer im Inneren
    props.locker_row("Prop_Lockers", root, (0.2, -D / 2 + 0.5, FLOOR), 4)
    box("Prop_Safe", (0.9, 0.8, 1.0), (-W / 2 + 0.7, 0.6, FLOOR + 0.5), P['metal_d'], 0.05, 3, parent=root)
    cyl("Deco_SafeDial", 0.16, 0.06, (-W / 2 + 1.12, 0.6, FLOOR + 0.65), P['silver'], 14, 0.01, 1, parent=root, rot=(0, 90, 0))
    box("Prop_Chest", (0.9, 0.55, 0.5), (1.2, 0.9, FLOOR + 0.25), P['wood_d'], 0.04, 2, parent=root)
    box("Deco_ChestBand", (0.1, 0.57, 0.52), (1.2, 0.9, FLOOR + 0.25), P['gold'], 0.02, 1, parent=root)
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.2, D / 2 - 0.2, FLOOR), 2.2)
    props.sign("Deco_Sign", root, (0.0, -D / 2 + 0.25, FLOOR + 2.95), P['yellow'], 2.0, 0.5)
    finish("Container", root, (0.9, 1.2, FLOOR))


BUILDERS = {"WeaponForge": build_weapon_forge, "ArmorForge": build_armor_forge, "Storage": build_storage, "Container": build_container}
for _name in (globals().get("TARGETS") or list(BUILDERS)):
    lp.reset()
    props.palette()
    BUILDERS[_name]()
print("done")
