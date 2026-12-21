"""Baukasten für Tungelheim Suburbs: Häuser (3 Typen x 4 Farbsets) und Landmarks. Je Teil eine FBX nach
Assets/_Project/Art/Models/Suburbs/<Name>.fbx. In Blender: exec(open(pfad).read()).

Alle Maße hier in Unity-Koordinaten (x rechts, y oben, z vorne); U() rechnet nach Blender um (x = -x, y = -z, z = y).
Die Tür liegt immer auf der lokalen Vorderseite (+z). Ursprung = Mitte der Grundfläche am Boden.
Namen, die Unity auswertet:
- COL_*: Kollisionsquader (Wände ohne Türöffnung, Säulen). Werden in Unity zu BoxCollidern ohne Mesh.
- Deco_Roof* / Deco_Gable*: Dach, blendet der OcclusionFader ganz aus.
- Floor: Boden innen (der Fader ignoriert ihn).
- Wall_Front/Back/Left/Right: Wände nach lokaler Seite (Meilenstein 3 blendet die zur Kamera aus).
- Empties: Door (Türmitte), Chimney (Schornsteinspitze, dort raucht es), Light (Lampen).
Danach in Unity: asset refresh, Dustline > Build Suburbs (Greybox).
"""
import importlib
import math
import os
import sys

import bpy

_here = os.path.dirname(os.path.abspath(globals().get("__file__") or ""))
_cands = [os.path.join(_here, "..", ".."), os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import style
style.ACTIVE = True
import lp
importlib.reload(lp)
from lp import mat

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Suburbs")
os.makedirs(OUT, exist_ok=True)

T = 0.25          # Wanddicke
DOOR_H = 2.3

PALETTES = [
    {"plaster": "#C9B48F", "plaster2": "#BFA27A", "roof": "#8A4B38", "accent": "#5F7A5A"},
    {"plaster": "#A9B5A1", "plaster2": "#C4C2AE", "roof": "#55504A", "accent": "#7A4E33"},
    {"plaster": "#D2C3A8", "plaster2": "#B9B29A", "roof": "#6B3A2E", "accent": "#3F5D7A"},
    {"plaster": "#B98A6A", "plaster2": "#C9A57F", "roof": "#4C4640", "accent": "#E0D4B8"},
]


class _Flat:
    """Die Grundkörper von lp, aber ohne Abrundung: Der Kit wird hundertfach gesetzt, abgerundete Kanten kosten dort
    ein Vielfaches an Vertices (eine Kiefer 1100 statt 120), sehen aus der Iso-Kamera aber gleich aus."""

    @staticmethod
    def box(*a, **k):
        k["bevel"] = 0
        return lp.box(*a, **k)

    @staticmethod
    def cyl(*a, **k):
        k["bevel"] = 0
        return lp.cyl(*a, **k)

    @staticmethod
    def wedge(*a, **k):
        k["bevel"] = 0
        return lp.wedge(*a, **k)

    @staticmethod
    def sphere(*a, **k):
        return lp.sphere(*a, **k)


fp = _Flat()


def U(x, y, z):
    return (-x, -z, y)


def ubox(name, size, center, material, parent, rot_y=0.0, bevel=0.02):
    """Quader mit Unity-Größe (x, Höhe, z) und Unity-Mitte."""
    sx, sy, sz = size
    return fp.box(name, (sx, sz, sy), U(*center), material, rot=(0, 0, -rot_y), parent=parent)


def col(name, size, center, parent):
    return ubox("COL_" + name, size, center, M("col", "#FF00FF"), parent, bevel=0)


def M(key, hex_value):
    return mat("Mat_Sub_" + key, hex_value)


def window(parent, side, along, y, w, h, W, D, shutters=None, glass="#2E3A44"):
    """Fenster mit Rahmen (und Läden) außen auf einer Wand. side: front, back, left, right."""
    out = 0.03
    frame = M("frame", "#E6DED0")
    pane = M("Glass_dark", glass)
    if side in ("front", "back"):
        z = (D / 2 + out) * (1 if side == "front" else -1)
        ubox("Deco_WindowFrame", (w + 0.16, h + 0.16, 0.05), (along, y, z), frame, parent)
        ubox("Deco_Window", (w, h, 0.07), (along, y, z), pane, parent)
        if shutters:
            for s in (-1, 1):
                ubox("Deco_Shutter", (w * 0.5, h + 0.1, 0.06), (along + s * (w * 0.75 + 0.1), y, z), shutters, parent)
    else:
        x = (W / 2 + out) * (1 if side == "right" else -1)
        ubox("Deco_WindowFrame", (0.05, h + 0.16, w + 0.16), (x, y, along), frame, parent)
        ubox("Deco_Window", (0.07, h, w), (x, y, along), pane, parent)
        if shutters:
            for s in (-1, 1):
                ubox("Deco_Shutter", (0.06, h + 0.1, w * 0.5), (x, y, along + s * (w * 0.75 + 0.1)), shutters, parent)


def shell(root, W, D, H, wall, door_w, wall2=None, cx=0.0, cz=0.0, door=True):
    """Boden, vier Wände (vorne mit Türöffnung und Sturz) und ihre Kollision. wall2 färbt die rechte Hälfte (Doppelhaus)."""
    right = wall2 or wall
    ubox("Floor", (W - 0.1, 0.1, D - 0.1), (cx, 0.05, cz), M("floor", "#8D857A"), root, bevel=0)

    # hinten (bei zwei Farben in zwei Hälften)
    if wall2:
        ubox("Wall_Back", (W / 2, H, T), (cx - W / 4, H / 2, cz - D / 2 + T / 2), wall, root)
        ubox("Wall_Back", (W / 2, H, T), (cx + W / 4, H / 2, cz - D / 2 + T / 2), right, root)
    else:
        ubox("Wall_Back", (W, H, T), (cx, H / 2, cz - D / 2 + T / 2), wall, root)
    ubox("Wall_Left", (T, H, D), (cx - W / 2 + T / 2, H / 2, cz), wall, root)
    ubox("Wall_Right", (T, H, D), (cx + W / 2 - T / 2, H / 2, cz), right, root)
    col("Back", (W, H, T), (cx, H / 2, cz - D / 2 + T / 2), root)
    col("Left", (T, H, D), (cx - W / 2 + T / 2, H / 2, cz), root)
    col("Right", (T, H, D), (cx + W / 2 - T / 2, H / 2, cz), root)

    zf = cz + D / 2 - T / 2
    if not door:
        ubox("Wall_Front", (W, H, T), (cx, H / 2, zf), wall, root)
        col("Front", (W, H, T), (cx, H / 2, zf), root)
        return
    piece = (W - door_w) / 2
    for s, m in ((-1, wall), (1, right)):
        x = cx + s * (door_w / 2 + piece / 2)
        ubox("Wall_Front", (piece, H, T), (x, H / 2, zf), m, root)
        col("Front", (piece, H, T), (x, H / 2, zf), root)
    ubox("Wall_Front", (door_w, H - DOOR_H, T), (cx, DOOR_H + (H - DOOR_H) / 2, zf), wall, root)
    wood = M("wood_dark", "#4A3424")
    for s in (-1, 1):
        ubox("Deco_DoorFrame", (0.12, DOOR_H, T + 0.08), (cx + s * (door_w / 2 + 0.06), DOOR_H / 2, zf), wood, root)
    ubox("Deco_Step", (door_w + 0.4, 0.12, 0.5), (cx, 0.06, cz + D / 2 + 0.25), M("concrete", "#9C978C"), root, bevel=0.01)
    lp.empty("Door", U(cx, 0, cz + D / 2), parent=root)


def gable(root, W, D, H, rh, roof, over=0.45, along_x=True, cx=0.0, cz=0.0, name="Deco_Roof"):
    """Satteldach. along_x: First entlang der Breite."""
    if along_x:
        return fp.wedge(name, (D + over * 2, W + over * 2, rh), U(cx, H, cz), roof, rot=(0, 0, 90), parent=root)
    return fp.wedge(name, (W + over * 2, D + over * 2, rh), U(cx, H, cz), roof, parent=root)


def flat_roof(root, W, D, H, roof, parapet=0.4, cx=0.0, cz=0.0):
    ubox("Deco_Roof", (W + 0.2, 0.25, D + 0.2), (cx, H + 0.12, cz), roof, root, bevel=0.01)
    if parapet > 0:
        for s in (-1, 1):
            ubox("Deco_Roof_Parapet", (W + 0.2, parapet, 0.2), (cx, H + 0.25 + parapet / 2, cz + s * (D / 2)), roof, root)
            ubox("Deco_Roof_Parapet", (0.2, parapet, D + 0.2), (cx + s * (W / 2), H + 0.25 + parapet / 2, cz), roof, root)


def chimney(root, x, y, z, brick="#7E4A3A"):
    ubox("Deco_Roof_Chimney", (0.6, 1.6, 0.6), (x, y, z), M("brick", brick), root)
    lp.empty("Chimney", U(x, y + 0.9, z), parent=root)


def piece(root, name, size, center, hex_value, solid=False, rot_y=0.0):
    """Möbelstück (Gruppe Inside). solid: mit COL_-Quader, gibt Deckung und blockiert den Weg."""
    o = ubox(name, size, center, M("furn_" + hex_value.lstrip("#"), hex_value), root, rot_y=rot_y)
    if solid:
        col(name, size, center, root)
    return o


def chair(root, x, z, rot_y=0.0):
    piece(root, "Chair", (0.45, 0.45, 0.45), (x, 0.23, z), "#7A5A3A", rot_y=rot_y)
    piece(root, "ChairBack", (0.45, 0.5, 0.06), (x, 0.7, z - 0.2), "#7A5A3A", rot_y=rot_y)


def rug(root, x, z, w, d, hex_value):
    ubox("Deco_Rug", (w, 0.02, d), (x, 0.11, z), M("rug_" + hex_value.lstrip("#"), hex_value), root, bevel=0)


# KIT_EXPORT=False in den Exec-Globals (oder Umgebung DUSTLINE_KIT_EXPORT=0): alles bauen, aber keine FBX schreiben
KIT_EXPORT = bool(globals().get("KIT_EXPORT", os.environ.get("DUSTLINE_KIT_EXPORT", "1") != "0"))


def export(root):
    if not KIT_EXPORT:
        print("export off:", root.name)
        return
    lp.export_fbx(os.path.join(OUT, root.name + ".fbx"), [root])
    print("exported", root.name)


# ----- Häuser -----

HOUSES = {
    # Breite, Tiefe, Wandhöhe, Dachhöhe
    "Single": (9.0, 8.0, 3.0, 2.6),
    "Double": (13.0, 8.0, 3.0, 2.6),
    "Bungalow": (11.0, 7.0, 2.7, 1.3),
}


def house(kind, palette_index):
    lp.reset()
    W, D, H, RH = HOUSES[kind]
    pal = PALETTES[palette_index]
    root = lp.empty(f"House_{kind}_{palette_index}")
    wall = M(f"plaster{palette_index}", pal["plaster"])
    wall2 = M(f"plaster2_{palette_index}", pal["plaster2"]) if kind == "Double" else None
    shutters = M(f"accent{palette_index}", pal["accent"])
    shell(root, W, D, H, wall, 2.0, wall2)
    # Sockel
    ubox("Deco_Plinth", (W + 0.06, 0.35, D + 0.06), (0, 0.175, 0), M("plinth", "#77706A"), root, bevel=0.01)
    over = 0.7 if kind == "Bungalow" else 0.45
    gable(root, W, D, H, RH, M(f"roof{palette_index}", pal["roof"]), over=over)
    chimney(root, W * 0.25, H + RH * 0.55, -D * 0.15)

    wy = 1.5
    if kind == "Double":
        for x in (-W / 2 + 1.6, -2.2, 2.2, W / 2 - 1.6):
            window(root, "front", x, wy, 1.0, 1.1, W, D, shutters)
        for x in (-4.2, -1.4, 1.4, 4.2):
            window(root, "back", x, wy, 1.0, 1.1, W, D)
        # zwei Haustüren-Vordächer
        ubox("Deco_Canopy", (2.6, 0.12, 0.9), (0, DOOR_H + 0.25, D / 2 + 0.45), shutters, root)
    else:
        for x in (-W / 2 + 1.5, W / 2 - 1.5):
            window(root, "front", x, wy, 1.0, 1.1, W, D, shutters)
            window(root, "back", x * 0.8, wy, 1.0, 1.1, W, D, shutters)
        ubox("Deco_Canopy", (2.4, 0.12, 0.8), (0, DOOR_H + 0.2, D / 2 + 0.4), shutters, root)
    for side in ("left", "right"):
        window(root, side, 0.0, wy, 1.0, 1.1, W, D, shutters)
    furnish(root, kind, palette_index)
    export(root)


def furnish(root, kind, palette_index):
    """Möbel an den Wänden; die Mitte (Kiste) und der Weg von der Tür bleiben frei."""
    accent = PALETTES[palette_index]["accent"]
    if kind == "Single":
        piece(root, "Bed", (2.0, 0.55, 1.4), (-3.0, 0.33, -2.9), "#8C7B6A", solid=True)
        piece(root, "Deco_Blanket", (1.4, 0.12, 1.42), (-2.7, 0.62, -2.9), accent)
        piece(root, "Wardrobe", (1.3, 2.0, 0.6), (2.8, 1.0, -3.35), "#6E5038", solid=True)
        piece(root, "Kitchen", (0.65, 0.9, 2.4), (3.85, 0.45, 0.4), "#B8B2A6", solid=True)
        piece(root, "Table", (1.2, 0.75, 0.8), (2.6, 0.38, 2.4), "#8A6440", solid=True)
        chair(root, 2.2, 1.7)
        chair(root, 3.0, 1.7)
        rug(root, -2.6, 0.6, 2.0, 1.4, accent)
    elif kind == "Double":
        for s_ in (-1, 1):
            piece(root, "Sofa", (2.0, 0.8, 0.85), (s_ * 4.4, 0.4, -3.2), accent, solid=True)
            piece(root, "Shelf", (0.4, 1.8, 1.6), (s_ * 5.85, 0.9, -0.4), "#6E5038", solid=True)
        piece(root, "Kitchen", (2.4, 0.9, 0.65), (0.0, 0.45, -3.45), "#B8B2A6", solid=True)
        piece(root, "Table", (1.2, 0.75, 0.8), (-3.2, 0.38, 2.0), "#8A6440", solid=True)
        chair(root, -3.6, 1.3)
        chair(root, -2.8, 1.3)
    else:
        piece(root, "Sofa", (2.2, 0.8, 0.85), (-3.5, 0.4, -2.65), accent, solid=True)
        piece(root, "TvTable", (1.4, 0.5, 0.45), (-3.5, 0.25, 0.9), "#5B4632", solid=True)
        piece(root, "Deco_Tv", (1.0, 0.6, 0.08), (-3.5, 0.82, 0.95), "#25272B")
        piece(root, "Table", (1.4, 0.75, 0.9), (3.2, 0.38, -1.9), "#8A6440", solid=True)
        chair(root, 2.7, -1.1)
        chair(root, 3.7, -1.1)
        rug(root, -3.5, -0.9, 2.4, 1.6, accent)


# ----- Landmarks -----

def gas_station():
    lp.reset()
    W, D = 14.0, 10.0
    root = lp.empty("GasStation")
    white = M("concrete_l", "#CFCAC0")
    shell(root, 7.0, 6.0, 3.4, white, 2.0, cx=-2.5, cz=-2.0)
    flat_roof(root, 7.0, 6.0, 3.4, M("trim_red", "#A2463A"), parapet=0.3, cx=-2.5, cz=-2.0)
    # Schaufenster neben der Tür
    for x in (-5.0, 0.0):
        ubox("Deco_Window", (1.6, 1.5, 0.07), (x, 1.6, -2.0 + 3.0 + 0.03), M("Glass_dark", "#2E3A44"), root)
    # Shop innen: Regale hinten, Tresen links
    piece(root, "Shelf", (3.0, 1.6, 0.5), (-3.2, 0.8, -4.55), "#9AA3A8", solid=True)
    piece(root, "Counter", (1.6, 1.0, 0.6), (-5.0, 0.5, -0.9), "#A2463A", solid=True)
    # Tankdach auf vier Säulen, rechts vorne
    steel = M("steel", "#8A8F96")
    for x in (1.0, 6.0):
        for z in (0.5, 4.2):
            ubox("Pillar", (0.35, 4.2, 0.35), (x, 2.1, z), steel, root)
            col("Pillar", (0.35, 4.2, 0.35), (x, 2.1, z), root)
    ubox("Deco_Roof_Canopy", (7.5, 0.4, 5.2), (3.5, 4.3, 2.35), M("trim_red", "#A2463A"), root)
    ubox("Deco_Roof_CanopyLight", (7.0, 0.05, 4.7), (3.5, 4.08, 2.35), M("Glow_white", "#F1EEDF"), root, bevel=0)
    for x in (2.6, 4.4):
        ubox("Pump", (0.7, 1.6, 0.5), (x, 0.8, 2.35), M("pump", "#C8B03C"), root)
        ubox("Deco_PumpScreen", (0.5, 0.3, 0.52), (x, 1.25, 2.35), M("Glass_dark", "#2E3A44"), root)
        col("Pump", (0.7, 1.6, 0.5), (x, 0.8, 2.35), root)
    ubox("Deco_Island", (3.2, 0.15, 1.0), (3.5, 0.075, 2.35), M("concrete", "#9C978C"), root)
    # Preisschild
    ubox("Sign_Post", (0.25, 4.5, 0.25), (-6.4, 2.25, 4.4), steel, root)
    ubox("Deco_Sign", (1.6, 1.8, 0.2), (-6.4, 4.4, 4.4), M("trim_red", "#A2463A"), root)
    col("SignPost", (0.3, 4.5, 0.3), (-6.4, 2.25, 4.4), root)
    export(root)


def bus_shelter():
    lp.reset()
    root = lp.empty("BusShelter")
    steel = M("steel", "#8A8F96")
    glass = M("Glass_light", "#8FA9B3")
    for x in (-2.8, 2.8):
        for z in (-1.3, 1.1):
            ubox("Post", (0.12, 2.4, 0.12), (x, 1.2, z), steel, root)
    ubox("Deco_Glass", (5.6, 1.9, 0.05), (0, 1.25, -1.3), glass, root, bevel=0)
    for x in (-2.8, 2.8):
        ubox("Deco_Glass", (0.05, 1.9, 2.3), (x, 1.25, -0.1), glass, root, bevel=0)
    ubox("Deco_Roof", (6.0, 0.15, 3.0), (0, 2.45, -0.1), M("steel_d", "#5A6068"), root)
    ubox("Bench", (4.0, 0.08, 0.45), (0, 0.48, -0.9), M("wood", "#8A6440"), root)
    ubox("Deco_Sign", (0.9, 0.5, 0.06), (2.9, 2.0, 1.2), M("sign_yellow", "#D9B23A"), root)
    col("Shelter", (6.0, 2.5, 3.0), (0, 1.25, 0), root)
    export(root)


def barn():
    lp.reset()
    W, D, H = 12.0, 8.0, 4.0
    root = lp.empty("Barn")
    wood = M("barn_red", "#8E3B2E")
    shell(root, W, D, H, wood, 3.5)
    gable(root, W, D, H, 3.2, M("barn_roof", "#4E4A44"), over=0.5)
    white = M("trim_white", "#DDD6C6")
    for s in (-1, 1):
        ubox("Deco_Board", (0.15, H, 0.06), (s * 1.9, H / 2, D / 2 + 0.03), white, root)
    ubox("Deco_Board", (4.0, 0.15, 0.06), (0, DOOR_H + 0.1, D / 2 + 0.03), white, root)
    for x in (-4.2, 4.2):
        window(root, "front", x, 2.6, 0.8, 0.8, W, D)
    # Heuballen innen
    hay = M("hay", "#C9A85A")
    for x, z in ((-4.5, -2.6), (-3.2, -2.6), (-4.0, -1.4)):
        ubox("Hay", (1.2, 0.9, 1.0), (x, 0.55, z), hay, root)
        col("Hay", (1.2, 0.9, 1.0), (x, 0.55, z), root)
    export(root)


def church():
    lp.reset()
    W, D, H = 14.0, 10.0, 5.0
    root = lp.empty("Church")
    stone = M("stone_l", "#B8B0A0")
    shell(root, W, D, H, stone, 2.2)
    gable(root, W, D, H, 4.2, M("slate", "#4B4C52"), over=0.4)
    # Turm am rechten Ende, mit Spitze
    tx, tz = W / 2 - 1.9, 0.0
    ubox("Tower", (3.6, 11.0, 3.6), (tx, 5.5, tz), stone, root)
    col("Tower", (3.6, 11.0, 3.6), (tx, 5.5, tz), root)
    fp.cyl("Deco_Spire", 2.6, 5.0, U(tx, 13.5, tz), M("slate", "#4B4C52"), verts=4, r2=0.0, rot=(0, 0, 45), parent=root)
    ubox("Deco_Clock", (1.2, 1.2, 0.08), (tx, 9.0, tz + 1.84), M("trim_white", "#DDD6C6"), root)
    for x in (-4.8, -2.4, 2.4):
        window(root, "front", x, 2.6, 0.9, 2.4, W, D, glass="#3B4E6B")
        window(root, "back", x, 2.6, 0.9, 2.4, W, D, glass="#3B4E6B")
    # Bänke zum Altar (+x), Mittelgang entlang x; vor der Tür (z > 0, x um 0) bleibt frei
    for x in (-3.2, -1.9, -0.6, 0.7):
        for z in (-2.6, 2.6):
            if z > 0 and x > -1.6:
                continue
            piece(root, "Pew", (0.5, 0.9, 2.6), (x, 0.45, z), "#7A5A3A", solid=True)
    piece(root, "Altar", (1.2, 1.0, 0.7), (2.4, 0.5, -3.3), "#D8D0C0", solid=True)
    piece(root, "Deco_AltarCloth", (1.25, 0.05, 0.4), (2.4, 1.02, -3.3), "#8A2E2E")
    export(root)


def pub():
    lp.reset()
    W, D, H = 10.0, 8.0, 3.2
    root = lp.empty("Pub")
    wall = M("pub_wall", "#B59A72")
    shell(root, W, D, H, wall, 2.0)
    ubox("Deco_Beams", (W + 0.04, 0.2, D + 0.04), (0, H - 0.3, 0), M("wood_dark", "#4A3424"), root)
    gable(root, W, D, H, 2.6, M("roof_pub", "#6E3B2C"))
    chimney(root, -W * 0.3, H + 1.4, -D * 0.1)
    for x in (-3.3, 3.3):
        window(root, "front", x, 1.5, 1.3, 1.1, W, D, M("pub_green", "#3E5A3E"))
    window(root, "left", 0, 1.5, 1.2, 1.1, W, D)
    window(root, "right", 0, 1.5, 1.2, 1.1, W, D)
    # Schild am Arm
    ubox("Deco_SignArm", (0.1, 0.1, 1.0), (2.0, 2.9, D / 2 + 0.5), M("iron", "#3A3A3C"), root)
    ubox("Deco_Sign", (0.08, 0.8, 0.9), (2.0, 2.35, D / 2 + 0.75), M("sign_gold", "#B38B3A"), root)
    # Fässer drinnen hinten und Tresen
    piece(root, "Counter", (4.0, 1.05, 0.7), (-1.0, 0.55, -2.7), "#4A3424", solid=True)
    for x in (-3.2, 3.0):
        fp.cyl("Table", 0.45, 0.75, U(x, 0.38, 1.6), M("wood", "#8A6440"), verts=10, parent=root)
        col("Table", (0.9, 0.75, 0.9), (x, 0.38, 1.6), root)
        chair(root, x - 0.7, 1.6)
        chair(root, x + 0.7, 1.6)
    for x in (2.8, 3.6):
        fp.cyl("Deco_Barrel", 0.35, 0.9, U(x, 0.45, -3.0), M("wood", "#8A6440"), parent=root)
    export(root)


def bakery():
    lp.reset()
    W, D, H = 8.0, 7.0, 3.2
    root = lp.empty("Bakery")
    wall = M("bakery_wall", "#D8C9A6")
    shell(root, W, D, H, wall, 1.8)
    gable(root, W, D, H, 2.2, M("roof_bakery", "#7C4532"))
    chimney(root, W * 0.28, H + 1.2, -D * 0.2)
    for x in (-2.55, 2.55):
        ubox("Deco_Window", (2.0, 1.4, 0.07), (x, 1.5, D / 2 + 0.03), M("Glass_dark", "#2E3A44"), root)
        ubox("Deco_Sill", (2.2, 0.1, 0.3), (x, 0.75, D / 2 + 0.12), M("trim_white", "#DDD6C6"), root)
    # gestreifte Markise
    red, white = M("awning_red", "#A8453A"), M("trim_white", "#DDD6C6")
    for i in range(8):
        x = -W / 2 + 0.5 + i * 1.0
        ubox("Deco_Awning", (1.0, 0.08, 1.2), (x, 2.75, D / 2 + 0.55), red if i % 2 == 0 else white, root, bevel=0.005)
    ubox("Deco_Sign", (3.0, 0.45, 0.08), (0, 3.0, D / 2 + 0.05), M("sign_brown", "#5B3A26"), root)
    piece(root, "Counter", (3.4, 1.0, 0.7), (0.4, 0.5, -2.45), "#8A6440", solid=True)
    piece(root, "Shelf", (0.45, 1.9, 2.2), (-3.55, 0.95, -1.4), "#6E5038", solid=True)
    for i in range(3):
        piece(root, "Deco_Bread", (0.3, 0.15, 1.8), (-3.4, 0.6 + i * 0.55, -1.4), "#C08A4A")
    export(root)


def pavilion():
    lp.reset()
    root = lp.empty("Pavilion")
    wood = M("wood_white", "#D9D2C2")
    fp.cyl("Floor", 2.9, 0.3, U(0, 0.15, 0), M("wood", "#8A6440"), verts=8, parent=root)
    for i in range(8):
        a = i * math.pi / 4
        x, z = 2.6 * math.cos(a), 2.6 * math.sin(a)
        ubox("Post", (0.18, 2.6, 0.18), (x, 1.6, z), wood, root)
    ubox("Deco_Rail", (5.0, 0.1, 0.1), (0, 1.0, -2.5), wood, root)
    fp.cyl("Deco_Roof", 3.4, 1.8, U(0, 3.8, 0), M("roof_green", "#4F6A55"), verts=8, r2=0.0, parent=root)
    col("Pavilion", (6.0, 3.0, 6.0), (0, 1.5, 0), root)
    export(root)


def supermarket():
    lp.reset()
    W, D, H = 28.0, 14.0, 5.0
    root = lp.empty("Supermarket")
    wall = M("market_wall", "#C9C4B8")
    shell(root, W, D, H, wall, 4.0)
    flat_roof(root, W, D, H, M("market_roof", "#6A6A6C"), parapet=0.5)
    ubox("Deco_SignBand", (W + 0.1, 1.0, 0.15), (0, H - 0.5, D / 2 + 0.1), M("market_red", "#B23C32"), root)
    ubox("Deco_Sign", (8.0, 0.7, 0.1), (0, H - 0.5, D / 2 + 0.2), M("trim_white", "#DDD6C6"), root)
    glass = M("Glass_light", "#8FA9B3")
    for x in (-9.0, -4.5, 4.5, 9.0):
        ubox("Deco_Glass", (3.8, 2.8, 0.08), (x, 1.6, D / 2 + 0.02), glass, root, bevel=0)
    # Regalreihen
    shelf = M("shelf", "#9AA3A8")
    for x in (-9.0, -4.5, 4.5, 9.0):
        ubox("Shelf", (0.9, 1.8, 6.0), (x, 0.9, -2.5), shelf, root)
        col("Shelf", (0.9, 1.8, 6.0), (x, 0.9, -2.5), root)
        for k, hex_value in enumerate(("#B0473A", "#D2B048", "#4F7A9A", "#6E9A4A")):
            ubox("Deco_Goods", (0.95, 0.25, 5.6), (x, 0.45 + k * 0.42, -2.5), M("goods" + str(k), hex_value), root, bevel=0.01)
    for x, z, r in ((-2.2, 2.5, 30), (2.6, 3.4, -60), (-11.5, 3.0, 80)):
        piece(root, "Deco_Cart", (0.6, 0.5, 0.9), (x, 0.25, z), "#9AA3A8", rot_y=r)
    ubox("Deco_Checkout", (2.4, 0.9, 0.8), (-6.0, 0.45, 3.8), M("market_red", "#B23C32"), root)
    ubox("Deco_Checkout", (2.4, 0.9, 0.8), (6.0, 0.45, 3.8), M("market_red", "#B23C32"), root)
    export(root)


def school():
    lp.reset()
    W, D, H = 22.0, 9.0, 6.0
    root = lp.empty("School")
    wall = M("school_wall", "#C9A26A")
    shell(root, W, D, H, wall, 4.0)
    flat_roof(root, W, D, H, M("school_roof", "#5E5A55"), parapet=0.45)
    ubox("Deco_Band", (W + 0.05, 0.3, D + 0.05), (0, 3.0, 0), M("trim_white", "#DDD6C6"), root)
    for x in (-8.5, -5.5, -2.5 - 1.0, 3.5, 5.5, 8.5):
        window(root, "front", x, 1.5, 1.6, 1.2, W, D)
    for x in (-8.5, -5.5, -2.5, 2.5, 5.5, 8.5):
        window(root, "front", x, 4.4, 1.6, 1.2, W, D)
        window(root, "back", x, 1.5, 1.6, 1.2, W, D)
        window(root, "back", x, 4.4, 1.6, 1.2, W, D)
    ubox("Deco_Clock", (1.0, 1.0, 0.08), (0, 4.6, D / 2 + 0.05), M("trim_white", "#DDD6C6"), root)
    for x in (-2.0, 0.0, 2.0):
        for z in (-2.9, -1.7):
            piece(root, "Desk", (1.2, 0.75, 0.6), (x, 0.38, z), "#8A6440")
            chair(root, x, z + 0.55)
    piece(root, "TeacherDesk", (1.6, 0.8, 0.8), (-8.5, 0.4, -2.8), "#6E5038", solid=True)
    piece(root, "Deco_Blackboard", (4.0, 1.4, 0.08), (0.0, 1.8, -4.33), "#2F4A3A")
    export(root)


def gym():
    lp.reset()
    W, D, H = 14.0, 9.0, 7.0
    root = lp.empty("Gym")
    wall = M("gym_wall", "#B9A88A")
    shell(root, W, D, H, wall, 4.0)
    gable(root, W, D, H, 1.4, M("gym_roof", "#58605E"), over=0.3)
    for x in (-4.5, -1.5, 1.5, 4.5):
        window(root, "back", x, 5.6, 2.2, 1.0, W, D)
    window(root, "left", 0, 5.6, 2.2, 1.0, W, D)
    window(root, "right", 0, 5.6, 2.2, 1.0, W, D)
    ubox("Deco_Floorlines", (W - 1.0, 0.02, 0.1), (0, 0.11, 0), M("trim_white", "#DDD6C6"), root, bevel=0)
    ubox("Deco_Hoop", (1.2, 0.9, 0.08), (0, 3.2, -D / 2 + 0.4), M("trim_white", "#DDD6C6"), root)
    for x in (-4.5, -2.0, 2.0):
        piece(root, "Deco_Mat", (2.0, 0.12, 1.0), (x, 0.17, -3.2), "#3F6A93")
    piece(root, "VaultBox", (1.4, 1.1, 0.8), (5.0, 0.55, 3.0), "#B9925E", solid=True)
    piece(root, "Bench", (3.0, 0.45, 0.4), (-3.5, 0.23, 3.6), "#8A6440", solid=True)
    export(root)


def villa(name, W, D):
    lp.reset()
    H = 3.4
    root = lp.empty(name)
    wall = M("villa_wall", "#E2DDD2")
    shell(root, W, D, H, wall, 2.0)
    gable(root, W, D, H, 2.0, M("villa_roof", "#3F4548"), over=0.6)
    chimney(root, -W * 0.3, H + 1.0, -D * 0.2, brick="#8B8378")
    dark = M("villa_trim", "#3F4548")
    for x in (-W / 2 + 1.4, W / 2 - 1.4):
        window(root, "front", x, 1.6, 1.4, 1.5, W, D, dark)
        window(root, "back", x, 1.6, 1.4, 1.5, W, D, dark)
    window(root, "left", 0, 1.6, 1.4, 1.5, W, D, dark)
    window(root, "right", 0, 1.6, 1.4, 1.5, W, D, dark)
    # Veranda mit zwei Säulen
    for s in (-1, 1):
        ubox("Pillar", (0.3, 2.9, 0.3), (s * 1.6, 1.45, D / 2 + 1.0), wall, root)
    ubox("Deco_Roof_Porch", (4.0, 0.2, 1.6), (0, 2.95, D / 2 + 0.7), dark, root)
    hx, hz = W / 2, D / 2
    piece(root, "Sofa", (2.2, 0.8, 0.9), (-hx + 1.8, 0.4, -hz + 0.75), "#5E4A6A", solid=True)
    piece(root, "Bed", (2.0, 0.55, 1.5), (hx - 1.4, 0.33, -hz + 1.2), "#8C7B6A", solid=True)
    piece(root, "Fireplace", (0.6, 1.2, 1.6), (-hx + 0.45, 0.6, 0.6), "#8B8378", solid=True)
    piece(root, "Deco_Fire", (0.1, 0.4, 0.9), (-hx + 0.78, 0.35, 0.6), "#E07A30")
    piece(root, "Table", (1.2, 0.75, 0.9), (hx - 1.5, 0.38, hz - 1.6), "#8A6440", solid=True)
    if W > 12:
        # Boss-Villa: Tresor und Barrikaden aus umgekippten Möbeln an den vorderen Ecken
        ubox("Deco_Glass", (0.06, 2.0, 3.0), (W / 2 + 0.04, 1.2, -1.5), M("Glass_light", "#8FA9B3"), root, bevel=0)
        piece(root, "Safe", (0.8, 1.0, 0.8), (0.0, 0.5, -hz + 0.6), "#3A3D42", solid=True)
        for x in (-hx + 1.6, hx - 1.6):
            piece(root, "Barricade", (1.8, 1.0, 0.5), (x, 0.5, hz - 1.2), "#6E5038", solid=True, rot_y=15 if x < 0 else -15)
    export(root)


def water_tower():
    lp.reset()
    root = lp.empty("WaterTower")
    steel = M("tower_steel", "#6E7378")
    for x in (-2.2, 2.2):
        for z in (-2.2, 2.2):
            ubox("Leg", (0.35, 9.0, 0.35), (x, 4.5, z), steel, root)
    for y in (3.0, 6.0):
        ubox("Deco_Brace", (4.6, 0.15, 0.15), (0, y, -2.2), steel, root)
        ubox("Deco_Brace", (4.6, 0.15, 0.15), (0, y, 2.2), steel, root)
        ubox("Deco_Brace", (0.15, 0.15, 4.6), (-2.2, y, 0), steel, root)
        ubox("Deco_Brace", (0.15, 0.15, 4.6), (2.2, y, 0), steel, root)
    fp.cyl("Tank", 2.8, 4.0, U(0, 11.0, 0), M("tower_tank", "#8E9A8C"), verts=14, parent=root)
    fp.cyl("Deco_Roof", 3.0, 1.4, U(0, 13.7, 0), M("tower_roof", "#55504A"), verts=14, r2=0.3, parent=root)
    ubox("Deco_Band", (5.7, 0.3, 5.7), (0, 9.4, 0), M("rust", "#7A4A32"), root, bevel=0)
    ubox("Ladder", (0.5, 9.0, 0.08), (0, 4.5, 2.45), steel, root, bevel=0)
    col("Legs", (4.8, 9.0, 4.8), (0, 4.5, 0), root)
    export(root)


def build_all():
    for kind in HOUSES:
        for p in range(len(PALETTES)):
            house(kind, p)
    gas_station()
    bus_shelter()
    barn()
    church()
    pub()
    bakery()
    pavilion()
    supermarket()
    school()
    gym()
    villa("Villa", 9.0, 8.0)
    villa("VillaLarge", 14.0, 10.0)
    water_tower()
    lp.reset()


def _use_kit2_houses():
    """kit2/houses.py baut alle Hausarten (auch die neuen) über house(kind, p); seine PROPS-Schlüssel heißen
    House_<kind>_<p> und treffen keine Funktion hier, darum wird house() von Hand ersetzt und HOUSES erweitert."""
    try:
        import kit2.houses as kh
    except ImportError:
        return
    importlib.reload(kh)

    def house_kit2(kind, palette_index):
        lp.reset()
        export(kh._checked(kind, palette_index))
    globals()["house"] = house_kit2
    HOUSES.clear()
    HOUSES.update({k: v for k, v in kh.KINDS.items()})


# exec() in Blender baut alles; als Modul importiert (make_suburbs_props.py, kit2/houses.py, kit2/buildings.py) nur
# die Hilfsfunktionen. Der kit2-Haken läuft nur hier, sonst importierten sich Familie und Skript gegenseitig.
if globals().get("RUN_ALL", __name__ == "__main__"):
    # kit2: neue Bauten aus tools/blender/kit2/<familie>.py ersetzen gleichnamige Funktionen (Landmarken aus
    # buildings.py); KIT2_OVERRIDES=False in den Exec-Globals baut das alte Kit
    if globals().get("KIT2_OVERRIDES", True):
        # erst das Modul laden (die Familien importieren es): sein reload(lp) setzt lp.PRE_EXPORT sonst zurück
        import make_suburbs_kit  # noqa: E402,F401
        import kit2.overrides  # noqa: E402
        importlib.reload(kit2.overrides)
        kit2.overrides.apply(globals())
        _use_kit2_houses()
    build_all()
