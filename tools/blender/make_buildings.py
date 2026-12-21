"""Gebäude als begehbare Schnitträume. In Blender: exec(open(pfad).read()).
Rückwände bei Blender -X und -Y, offen bei +X/+Y (so steht die Unity-Kamera). Ursprung = Mitte der Grundfläche.
Exportiert je Gebäude eine FBX nach Assets/_Project/Art/Models/Buildings.
Namen: Floor/Wall_*/Prop_* haben Kollision in Unity, Deco_* nicht. Das Empty 'Interact' ist der Interaktionspunkt.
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
from lp import box, cyl, sphere, wedge, empty, mat
from props import P

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Buildings")
os.makedirs(OUT, exist_ok=True)
WALL_H = 2.7
FLOOR = 0.12


T = 0.22          # Wandstärke
DOOR_W, DOOR_H = 1.7, 2.15
ROOF_RISE = 1.15  # Höhe des Dachfirsts über der Traufe
EAVE = 0.35       # Dachüberstand


def window(root, axis, pos, z, trim, w=1.05, h=0.9, wall_pos=0.0):
    """Fenster in einer Wand. axis 'x': Wand verläuft entlang X (Front/Rückwand), 'y': entlang Y (Seitenwände).
    pos = Mittelpunkt entlang der Wand, wall_pos = Mitte der Wand quer dazu. Rahmen und Glas ragen etwas heraus."""
    if axis == 'x':
        box("Deco_WinFrame", (w + 0.16, T + 0.08, h + 0.16), (pos, wall_pos, z), trim, 0.02, 1, parent=root)
        box("Deco_WinGlass", (w, T + 0.1, h), (pos, wall_pos, z), P['glass'], 0.01, 1, parent=root)
        box("Deco_WinSill", (w + 0.3, T + 0.16, 0.07), (pos, wall_pos, z - h / 2 - 0.1), trim, 0.01, 1, parent=root)
    else:
        box("Deco_WinFrame", (T + 0.08, w + 0.16, h + 0.16), (wall_pos, pos, z), trim, 0.02, 1, parent=root)
        box("Deco_WinGlass", (T + 0.1, w, h), (wall_pos, pos, z), P['glass'], 0.01, 1, parent=root)
        box("Deco_WinSill", (T + 0.16, w + 0.3, 0.07), (wall_pos, pos, z - h / 2 - 0.1), trim, 0.01, 1, parent=root)


def roof_gable(root, W, D, material, ridge_material, z_wall_top):
    """Satteldach mit First entlang X. Dachflächen und Giebel heißen Deco_Roof*/Deco_Gable*: nur Optik, werden in Unity
    ausgeblendet, wenn sie zwischen Kamera und Spieler liegen (OcclusionFader)."""
    s = D / 2 + EAVE
    rise = ROOF_RISE
    length = math.hypot(s, rise)
    ang = math.degrees(math.atan2(rise, s))
    z_e = z_wall_top - 0.05
    for sign, name in ((1, "Deco_RoofFront"), (-1, "Deco_RoofBack")):
        box(name, (W + 2 * EAVE, length + 0.05, 0.16), (0, sign * s / 2, z_e + rise / 2), material, 0.03, 1,
            rot=(-sign * ang, 0, 0), parent=root)
    box("Deco_RoofRidge", (W + 2 * EAVE + 0.06, 0.34, 0.14), (0, 0, z_e + rise + 0.03), ridge_material, 0.03, 1, parent=root)
    # Giebelflächen: drei Stufen, die sich nach oben verjüngen
    for sx in (-1, 1):
        for k in range(3):
            half = (D / 2) * (1.0 - (k + 0.5) / 3.0)
            box("Deco_Gable", (T, 2 * half, rise / 3 + 0.02), (sx * (W / 2 - T / 2), 0, z_wall_top + k * rise / 3 + rise / 6),
                material if k < 2 else ridge_material, 0.01, 1, parent=root)


def shell(root, W, D, wall, floor, accent, trim, door_x=1.4, door_w=DOOR_W, roof=True, door2_y=None, door2_w=1.3):
    """Geschlossenes Gebäude: vier Wände, Tür in der Frontwand (+Y, zur Kamera hin), Fenster, Sockel, Gesims, Satteldach.
    Rückwand und linke Wand liegen hinten (-Y/-X), Front (+Y) und rechte Wand (+X) sind kameranah und werden in Unity
    ausgeblendet, sobald sie den Spieler verdecken."""
    H = WALL_H
    z0 = FLOOR
    zc = z0 + H / 2
    box("Floor", (W, D, FLOOR), (0, 0, FLOOR / 2), floor, 0.03, 2, parent=root)
    box("Wall_Back", (W, T, H), (0, -D / 2 + T / 2, zc), wall, 0.03, 2, parent=root)
    box("Wall_Side", (T, D - T, H), (-W / 2 + T / 2, T / 2, zc), wall, 0.03, 2, parent=root)
    if door2_y is None:
        box("Wall_Right", (T, D - T, H), (W / 2 - T / 2, -T / 2, zc), wall, 0.03, 2, parent=root)
    else:
        # zweiter Eingang in der rechten Wand: Wandstücke vor und hinter der Tür, Sturz darüber
        y_lo, y_hi = -D / 2, D / 2 - T            # Ausdehnung der rechten Wand
        d0, d1 = door2_y - door2_w / 2, door2_y + door2_w / 2
        box("Wall_RightA", (T, d0 - y_lo, H), (W / 2 - T / 2, (y_lo + d0) / 2, zc), wall, 0.03, 2, parent=root)
        box("Wall_RightB", (T, y_hi - d1, H), (W / 2 - T / 2, (d1 + y_hi) / 2, zc), wall, 0.03, 2, parent=root)
        box("Wall_Lintel2", (T, door2_w, H - DOOR_H), (W / 2 - T / 2, door2_y, z0 + DOOR_H + (H - DOOR_H) / 2), wall, 0.03, 2, parent=root)
        for sy in (-1, 1):
            box("Deco_DoorPost", (T + 0.08, 0.16, DOOR_H), (W / 2 - T / 2, door2_y + sy * (door2_w / 2 + 0.04), z0 + DOOR_H / 2), trim, 0.02, 1, parent=root)
        box("Deco_DoorHead", (T + 0.08, door2_w + 0.32, 0.16), (W / 2 - T / 2, door2_y, z0 + DOOR_H + 0.04), trim, 0.02, 1, parent=root)
        box("Deco_Threshold", (T + 0.04, door2_w, 0.05), (W / 2 - T / 2, door2_y, z0 + 0.025), trim, 0.01, 1, parent=root)
        box("Deco_DoorLeaf", (door2_w * 0.55, 0.07, DOOR_H - 0.12), (W / 2 - 0.55, door2_y - door2_w / 2 + 0.02, z0 + DOOR_H / 2), accent, 0.02, 1, rot=(0, 0, -8), parent=root)
    # Frontwand links und rechts der Tür, Sturz darüber
    xl1 = door_x - door_w / 2
    xr0 = door_x + door_w / 2
    box("Wall_FrontL", (xl1 + W / 2, T, H), ((xl1 - W / 2) / 2, D / 2 - T / 2, zc), wall, 0.03, 2, parent=root)
    box("Wall_FrontR", (W / 2 - xr0, T, H), ((xr0 + W / 2) / 2, D / 2 - T / 2, zc), wall, 0.03, 2, parent=root)
    box("Wall_Lintel", (door_w, T, H - DOOR_H), (door_x, D / 2 - T / 2, z0 + DOOR_H + (H - DOOR_H) / 2), wall, 0.03, 2, parent=root)
    # Türrahmen, offenes Türblatt innen, Schwelle
    for sx in (-1, 1):
        box("Deco_DoorPost", (0.16, T + 0.08, DOOR_H), (door_x + sx * (door_w / 2 + 0.04), D / 2 - T / 2, z0 + DOOR_H / 2), trim, 0.02, 1, parent=root)
    box("Deco_DoorHead", (door_w + 0.32, T + 0.08, 0.16), (door_x, D / 2 - T / 2, z0 + DOOR_H + 0.04), trim, 0.02, 1, parent=root)
    box("Deco_Threshold", (door_w, T + 0.04, 0.05), (door_x, D / 2 - T / 2, z0 + 0.025), trim, 0.01, 1, parent=root)
    box("Deco_DoorLeaf", (0.07, door_w * 0.55, DOOR_H - 0.12), (door_x - door_w / 2 + 0.02, D / 2 - 0.55, z0 + DOOR_H / 2), accent, 0.02, 1,
        rot=(0, 0, 8), parent=root)
    # Eckpfosten an allen vier Ecken
    for (x, y) in ((W / 2 - 0.11, -D / 2 + 0.11), (-W / 2 + 0.11, -D / 2 + 0.11), (W / 2 - 0.11, D / 2 - 0.11), (-W / 2 + 0.11, D / 2 - 0.11)):
        box("Wall_Post", (0.26, 0.26, H + 0.04), (x, y, zc + 0.02), trim, 0.03, 2, parent=root)
    # Sockel rundherum (nicht an der Tür) und Gesims in Akzentfarbe
    box("Deco_SkirtBack", (W, 0.05, 0.34), (0, -D / 2 + 0.025, z0 + 0.17), trim, 0.02, 1, parent=root)
    box("Deco_SkirtSide", (0.05, D, 0.34), (-W / 2 + 0.025, 0, z0 + 0.17), trim, 0.02, 1, parent=root)
    if door2_y is None:
        box("Deco_SkirtRight", (0.05, D, 0.34), (W / 2 - 0.025, 0, z0 + 0.17), trim, 0.02, 1, parent=root)
    else:
        d0, d1 = door2_y - door2_w / 2, door2_y + door2_w / 2
        box("Deco_SkirtRightA", (0.05, d0 + D / 2, 0.34), (W / 2 - 0.025, (d0 - D / 2) / 2, z0 + 0.17), trim, 0.02, 1, parent=root)
        box("Deco_SkirtRightB", (0.05, D / 2 - d1, 0.34), (W / 2 - 0.025, (d1 + D / 2) / 2, z0 + 0.17), trim, 0.02, 1, parent=root)
    box("Deco_SkirtFrontL", (xl1 + W / 2, 0.05, 0.34), ((xl1 - W / 2) / 2, D / 2 - 0.025, z0 + 0.17), trim, 0.02, 1, parent=root)
    box("Deco_SkirtFrontR", (W / 2 - xr0, 0.05, 0.34), ((xr0 + W / 2) / 2, D / 2 - 0.025, z0 + 0.17), trim, 0.02, 1, parent=root)
    box("Deco_CorniceBack", (W + 0.1, T + 0.14, 0.14), (0, -D / 2 + T / 2, z0 + H + 0.02), accent, 0.03, 1, parent=root)
    box("Deco_CorniceFront", (W + 0.1, T + 0.14, 0.14), (0, D / 2 - T / 2, z0 + H + 0.02), accent, 0.03, 1, parent=root)
    box("Deco_CorniceSide", (T + 0.14, D, 0.14), (-W / 2 + T / 2, 0, z0 + H + 0.02), accent, 0.03, 1, parent=root)
    box("Deco_CorniceRight", (T + 0.14, D, 0.14), (W / 2 - T / 2, 0, z0 + H + 0.02), accent, 0.03, 1, parent=root)
    # Fenster in allen Wänden
    wz = z0 + 1.65
    for x in (-W / 4 - 0.4, W / 4 + 0.6):
        window(root, 'x', x, wz, trim, wall_pos=-D / 2 + T / 2)
    for y in (-D / 4 + 0.3, D / 4):
        window(root, 'y', y, wz, trim, wall_pos=-W / 2 + T / 2)
        if door2_y is None or abs((y - 0.3) - door2_y) > door2_w / 2 + 0.75:
            window(root, 'y', y - 0.3, wz, trim, wall_pos=W / 2 - T / 2)
    front_l = xl1 + W / 2
    if front_l > 2.2:
        window(root, 'x', (xl1 - W / 2) / 2, wz, trim, wall_pos=D / 2 - T / 2)
    if W / 2 - xr0 > 1.8:
        window(root, 'x', (xr0 + W / 2) / 2, wz, trim, wall_pos=D / 2 - T / 2)
    if roof:
        roof_gable(root, W, D, accent, trim, z0 + H)


def facade_sign(root, D, x, color, w=2.4, h=0.5, z=2.57):
    """Schild an der Fassade (Frontwand, +Y), über den Fenstern. Gibt die Frontposition für Symbole zurück."""
    props.sign("Deco_Sign", root, (x, D / 2 + 0.06, z), color, w, h)
    return D / 2 + 0.15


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
    # Superseded by tools/blender/camp (run.py, environment.py): this script would overwrite the new models and icons.
    if not os.environ.get("DUSTLINE_OLD_CAMP"):
        raise RuntimeError("The camp models are built by tools/blender/camp now. Set DUSTLINE_OLD_CAMP=1 to build the old ones anyway.")
    empty("Interact", interact, root)
    path = os.path.join(OUT, name + ".fbx")
    lp.export_fbx(path, [root])
    print("exported", path)


def build_weapon_forge():
    W, D = 7.0, 6.0
    root = empty("WeaponForge")
    shell(root, W, D, P['plaster'], P['tile'], P['orange'], P['wood_d'], door2_y=0.95, door2_w=1.3)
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
    props.table("Prop_Bench", root, (3.0, -0.75, FLOOR), (0.8, 1.7), 0.85, P['wood'], rot=0)
    box("Deco_PartA", (0.3, 0.18, 0.1), (3.0, -1.1, FLOOR + 0.95), P['metal'], 0.02, 1, parent=root)
    box("Deco_PartB", (0.5, 0.1, 0.06), (3.0, -0.2, FLOOR + 0.92), P['metal_d'], 0.02, 1, parent=root)
    # Schleifstein
    cyl("Prop_WheelBase", 0.1, 0.9, (3.0, 2.25, FLOOR + 0.45), P['wood_d'], 8, 0, 1, parent=root)
    cyl("Deco_Wheel", 0.38, 0.12, (3.0, 2.25, FLOOR + 0.95), P['concrete'], 18, 0.02, 1, parent=root, rot=(0, 90, 0))
    props.lamp_post("Deco_Lamp", root, (-W / 2 + 0.6, D / 2 - 0.6, FLOOR), 2.2)
    fy = facade_sign(root, D, -1.5, P['orange'], 2.6, 0.5)
    box("Deco_SignGunA", (0.7, 0.04, 0.16), (-1.5, fy, FLOOR + 2.6), P['white'], 0.02, 1, parent=root)
    box("Deco_SignGunB", (0.16, 0.04, 0.26), (-1.75, fy, FLOOR + 2.5), P['white'], 0.02, 1, parent=root)
    finish("WeaponForge", root, (1.2, 1.0, FLOOR))


def build_armor_forge():
    W, D = 7.0, 6.0
    root = empty("ArmorForge")
    shell(root, W, D, P['plaster'], P['tile_d'], P['blue'], P['wood_d'], door2_y=0.35, door2_w=1.2)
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
    props.anvil("Prop_Anvil", root, (3.0, 2.0, FLOOR), rot=90)
    # Leder-Trockengestell
    for sx in (-1, 1):
        box("Prop_Rack", (0.1, 0.1, 1.8), (1.2 + sx * 0.9, 2.3, FLOOR + 0.9), P['wood_d'], 0.02, 1, parent=root)
    box("Prop_RackBar", (1.9, 0.08, 0.08), (1.2, 2.3, FLOOR + 1.75), P['wood_d'], 0.02, 1, parent=root)
    for i in range(3):
        box("Deco_Hide", (0.45, 0.04, 0.85), (0.7 + i * 0.5, 2.3, FLOOR + 1.3), P['leather'], 0.03, 2, parent=root)
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.6, D / 2 - 0.6, FLOOR), 2.2)
    fy = facade_sign(root, D, -1.5, P['blue'], 2.6, 0.5)
    box("Deco_SignShield", (0.34, 0.04, 0.34), (-1.5, fy, FLOOR + 2.57), P['white'], 0.06, 2, parent=root)
    finish("ArmorForge", root, (1.4, 1.0, FLOOR))


def build_storage():
    W, D = 6.0, 6.0
    root = empty("Storage")
    shell(root, W, D, P['concrete'], P['tile_d'], P['green'], P['metal_d'], door2_y=0.3, door2_w=1.2)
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
    props.barrel("Prop_BarrelA", root, (2.4, 1.7, FLOOR), 0.36, 0.9, P['green'])
    props.barrel("Prop_BarrelB", root, (1.9, 2.15, FLOOR), 0.36, 0.9, P['yellow'])
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.6, D / 2 - 0.6, FLOOR), 2.2)
    fy = facade_sign(root, D, -1.2, P['green'], 2.4, 0.5)
    box("Deco_SignBox", (0.34, 0.04, 0.26), (-1.2, fy, FLOOR + 2.57), P['white'], 0.04, 2, parent=root)
    finish("Storage", root, (1.4, 1.5, FLOOR))


def build_container():
    """Frachtcontainer als begehbarer Tresorraum: geschlossener Stahlkasten mit Tür vorn (+Y), Wellblechrippen, flaches Dach."""
    W, D = 4.0, 4.0
    H = 2.5
    door_x, door_w, door_h = 0.9, 1.4, 2.05
    root = empty("Container")
    steel = mat("Mat_Steel", "#6C8F7E", 0.55, 0.35)
    t = 0.2
    z0 = FLOOR
    zc = z0 + H / 2
    box("Floor", (W, D, FLOOR), (0, 0, FLOOR / 2), P['metal_d'], 0.03, 2, parent=root)
    box("Wall_Back", (W, t, H), (0, -D / 2 + t / 2, zc), steel, 0.03, 2, parent=root)
    box("Wall_Side", (t, D - t, H), (-W / 2 + t / 2, t / 2, zc), steel, 0.03, 2, parent=root)
    # rechte Wand mit zweiter Tür (Durchgang zur Seite)
    d2y, d2w = -0.6, 1.0
    y_lo, y_hi = -D / 2, D / 2 - t
    d0, d1 = d2y - d2w / 2, d2y + d2w / 2
    box("Wall_RightA", (t, d0 - y_lo, H), (W / 2 - t / 2, (y_lo + d0) / 2, zc), steel, 0.03, 2, parent=root)
    box("Wall_RightB", (t, y_hi - d1, H), (W / 2 - t / 2, (d1 + y_hi) / 2, zc), steel, 0.03, 2, parent=root)
    box("Wall_Lintel2", (t, d2w, H - door_h), (W / 2 - t / 2, d2y, z0 + door_h + (H - door_h) / 2), steel, 0.03, 2, parent=root)
    for sy in (-1, 1):
        box("Deco_DoorPost", (t + 0.06, 0.14, door_h), (W / 2 - t / 2, d2y + sy * (d2w / 2 + 0.03), z0 + door_h / 2), P['yellow'], 0.02, 1, parent=root)
    box("Deco_DoorHead", (t + 0.06, d2w + 0.28, 0.14), (W / 2 - t / 2, d2y, z0 + door_h + 0.03), P['yellow'], 0.02, 1, parent=root)
    xl1, xr0 = door_x - door_w / 2, door_x + door_w / 2
    box("Wall_FrontL", (xl1 + W / 2, t, H), ((xl1 - W / 2) / 2, D / 2 - t / 2, zc), steel, 0.03, 2, parent=root)
    box("Wall_FrontR", (W / 2 - xr0, t, H), ((xr0 + W / 2) / 2, D / 2 - t / 2, zc), steel, 0.03, 2, parent=root)
    box("Wall_Lintel", (door_w, t, H - door_h), (door_x, D / 2 - t / 2, z0 + door_h + (H - door_h) / 2), steel, 0.03, 2, parent=root)
    # Rahmen der Tür und aufgeschwungene Stahltür innen
    for sx in (-1, 1):
        box("Deco_DoorPost", (0.14, t + 0.06, door_h), (door_x + sx * (door_w / 2 + 0.03), D / 2 - t / 2, z0 + door_h / 2), P['yellow'], 0.02, 1, parent=root)
    box("Deco_DoorHead", (door_w + 0.28, t + 0.06, 0.14), (door_x, D / 2 - t / 2, z0 + door_h + 0.03), P['yellow'], 0.02, 1, parent=root)
    box("Deco_DoorLeaf", (0.07, door_w * 0.5, door_h - 0.1), (door_x - door_w / 2 + 0.02, D / 2 + 0.2, z0 + door_h / 2), steel, 0.02, 1, rot=(0, 0, -70), parent=root)
    # Wellblech-Rippen an allen Außenseiten
    for i in range(7):
        x = -W / 2 + 0.35 + i * 0.55
        box("Deco_RibBack", (0.12, 0.06, H - 0.1), (x, -D / 2 - 0.02, zc), steel, 0.02, 1, parent=root)
    for i in range(7):
        y = -D / 2 + 0.55 + i * 0.5
        box("Deco_RibSide", (0.06, 0.12, H - 0.1), (-W / 2 - 0.02, y, zc), steel, 0.02, 1, parent=root)
        if not (d0 - 0.15 < y < d1 + 0.15):
            box("Deco_RibRight", (0.06, 0.12, H - 0.1), (W / 2 + 0.02, y, zc), steel, 0.02, 1, parent=root)
    for x in (-W / 2 + 0.55, -W / 2 + 1.1, W / 2 - 0.55):
        if abs(x - door_x) > door_w / 2 + 0.2:
            box("Deco_RibFront", (0.12, 0.06, H - 0.1), (x, D / 2 + 0.02, zc), steel, 0.02, 1, parent=root)
    # flaches Dach mit gelber Einfassung (Deco_Roof: wird ausgeblendet, wenn es den Spieler verdeckt)
    box("Deco_Roof", (W + 0.16, D + 0.16, 0.16), (0, 0, z0 + H + 0.06), steel, 0.03, 1, parent=root)
    for sy in (-1, 1):
        box("Deco_RoofEdgeY", (W + 0.3, 0.14, 0.22), (0, sy * (D / 2 + 0.08), z0 + H + 0.14), P['yellow'], 0.03, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_RoofEdgeX", (0.14, D + 0.3, 0.22), (sx * (W / 2 + 0.08), 0, z0 + H + 0.14), P['yellow'], 0.03, 1, parent=root)
    # Tresore und Schließfächer im Inneren
    props.locker_row("Prop_Lockers", root, (0.2, -D / 2 + 0.5, FLOOR), 4)
    box("Prop_Safe", (0.9, 0.8, 1.0), (-W / 2 + 0.7, 0.6, FLOOR + 0.5), P['metal_d'], 0.05, 3, parent=root)
    cyl("Deco_SafeDial", 0.16, 0.06, (-W / 2 + 1.12, 0.6, FLOOR + 0.65), P['silver'], 14, 0.01, 1, parent=root, rot=(0, 90, 0))
    box("Prop_Chest", (0.9, 0.55, 0.5), (1.2, 0.2, FLOOR + 0.25), P['wood_d'], 0.04, 2, parent=root)
    box("Deco_ChestBand", (0.1, 0.57, 0.52), (1.2, 0.2, FLOOR + 0.25), P['gold'], 0.02, 1, parent=root)
    props.lamp_post("Deco_Lamp", root, (W / 2 - 0.5, D / 2 - 0.55, FLOOR), 2.0)
    props.sign("Deco_Sign", root, (-1.0, D / 2 + 0.06, FLOOR + 2.1), P['yellow'], 1.5, 0.4)
    finish("Container", root, (0.9, 1.2, FLOOR))


# Lager und Schmieden baut inzwischen make_camp_buildings.py (kleiner, eigene Silhouetten); hier nur noch der Container.
# Die alten Bauten lassen sich mit TARGETS weiter erzeugen, überschreiben dann aber die neuen FBX.
BUILDERS = {"WeaponForge": build_weapon_forge, "ArmorForge": build_armor_forge, "Storage": build_storage, "Container": build_container}
for _name in (globals().get("TARGETS") or ["Container"]):
    lp.reset()
    props.palette()
    BUILDERS[_name]()
print("done")
