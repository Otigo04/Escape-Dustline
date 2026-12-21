"""Deko für den Bau-Shop und feste Hub-Strukturen (Raid-Tor, Händlerstand, Schneiderzelt, Ältestenplatz).
Ausführen in Blender: exec(open(pfad).read()). TARGETS = [...] baut nur einzelne.
Deko: Ursprung in der Mitte der Grundfläche. Vorderseite = Blender +Y (Unity -Z, zur Kamera hin).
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

OUT_DECO = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Deco")
OUT_HUB = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Hub")
os.makedirs(OUT_DECO, exist_ok=True)
os.makedirs(OUT_HUB, exist_ok=True)


def export(folder, name, root, interact=None):
    # Superseded by tools/blender/camp (run.py, environment.py): this script would overwrite the new models and icons.
    if not os.environ.get("DUSTLINE_OLD_CAMP"):
        raise RuntimeError("The camp models are built by tools/blender/camp now. Set DUSTLINE_OLD_CAMP=1 to build the old ones anyway.")
    if interact is not None:
        empty("Interact", interact, root)
    lp.export_fbx(os.path.join(folder, name + ".fbx"), [root])


# ---------------- Deko ----------------
def deco_crate():
    r = empty("crate")
    props.crate("Prop_Crate", r, (0, 0, 0), 0.86)
    return r

def deco_barrel():
    r = empty("barrel")
    props.barrel("Prop_Barrel", r, (0, 0, 0), 0.4, 0.95, P['red'])
    return r

def deco_fence():
    r = empty("fence")
    props.fence("Prop_FenceA", r, (0, -0.5, 0), 1.0, rot=90)
    props.fence("Prop_FenceB", r, (0, 0.5, 0), 1.0, rot=90)
    return r

def deco_lamp():
    r = empty("lamp")
    props.lamp_post("Prop_Lamp", r, (0, 0, 0), 2.8)
    return r

def deco_tent():
    r = empty("tent")
    box("Floor", (1.9, 1.9, 0.05), (0, 0, 0.025), P['canvas_b'], 0.02, 1, parent=r)
    wedge("Prop_Canvas", (1.9, 1.9, 1.6), (0, 0, 0.05), P['canvas'], 0.02, parent=r)
    wedge("Deco_Flap", (0.9, 0.1, 1.1), (0, 0.96, 0.05), P['canvas_r'], 0.01, parent=r)
    cyl("Deco_Pole", 0.04, 0.5, (0, 0.95, 1.8), P['wood_d'], 6, 0, 1, parent=r)
    return r

def deco_banner():
    r = empty("banner")
    cyl("Prop_Pole", 0.05, 3.0, (0, 0, 1.5), P['wood_d'], 8, 0.01, 1, parent=r)
    box("Deco_Flag", (0.75, 0.05, 1.2), (0.42, 0, 2.3), P['red'], 0.02, 1, parent=r)
    box("Deco_Emblem", (0.4, 0.06, 0.4), (0.42, 0, 2.3), P['white'], 0.08, 2, parent=r)
    sphere("Deco_Top", 0.08, (0, 0, 3.05), P['gold'], 10, parent=r)
    box("Deco_Base", (0.4, 0.4, 0.1), (0, 0, 0.05), P['concrete'], 0.02, 1, parent=r)
    return r

def deco_bench():
    r = empty("bench")
    box("Prop_Seat", (1.9, 0.5, 0.1), (0, 0, 0.5), P['wood'], 0.02, 1, parent=r)
    box("Deco_Back", (1.9, 0.08, 0.35), (0, -0.22, 0.85), P['wood'], 0.02, 1, parent=r)
    for sx in (-1, 1):
        box("Prop_Leg", (0.1, 0.45, 0.5), (sx * 0.8, 0, 0.25), P['wood_d'], 0.015, 1, parent=r)
    return r

def deco_campfire():
    r = empty("campfire")
    for i in range(8):
        a = i * math.pi / 4
        sphere("Deco_Stone", 0.12, (math.cos(a) * 0.42, math.sin(a) * 0.42, 0.1), P['concrete'], 8, (1, 1, 0.8), parent=r)
    for i in range(3):
        box("Prop_Log", (0.12, 0.7, 0.12), (0, 0, 0.18 + i * 0.03), P['wood_d'], 0.03, 1, rot=(0, 0, 60 * i), parent=r)
    wedge("Deco_Flame", (0.32, 0.32, 0.55), (0, 0, 0.25), P['orange'], 0.04, parent=r)
    wedge("Deco_FlameIn", (0.18, 0.18, 0.4), (0, 0, 0.27), P['yellow'], 0.03, parent=r)
    return r

def deco_sandbags():
    r = empty("sandbags")
    sand = mat("Mat_Sand", "#C5AF82")
    for row in range(2):
        for i in range(3 - row):
            x = -0.65 + i * 0.65 + row * 0.33
            box("Prop_Bag", (0.62, 0.42, 0.26), (x, 0, 0.14 + row * 0.25), sand, 0.09, 3, parent=r)
    return r

def deco_tree():
    r = empty("tree")
    cyl("Prop_Pot", 0.38, 0.4, (0, 0, 0.2), P['brick'], 14, 0.04, 2, parent=r, r2=0.3)
    cyl("Prop_Trunk", 0.07, 1.1, (0, 0, 0.95), P['wood_d'], 8, 0.01, 1, parent=r)
    for (x, y, z, s, c) in ((0, 0, 1.8, 0.55, P['green']), (0.3, 0.1, 1.45, 0.38, P['green']), (-0.25, -0.15, 1.55, 0.4, mat("Mat_Leaf2", "#79B467"))):
        sphere("Deco_Leaf", s, (x, y, z), c, 12, (1, 1, 0.9), parent=r)
    return r

DECOS = {"crate": deco_crate, "barrel": deco_barrel, "fence": deco_fence, "lamp": deco_lamp, "tent": deco_tent, "banner": deco_banner,
         "bench": deco_bench, "campfire": deco_campfire, "sandbags": deco_sandbags, "tree": deco_tree}


# ---------------- Hub-Strukturen ----------------
def hub_raid_gate():
    """Raid-Tor: zwei Wachtürme mit Plattform, Dach, Scheinwerfer und Leiter, dazwischen ein Stahltor unter einem Querbalken
    mit Schild. Sandsackwälle und Laternen vorn. Türme und Tor haben Kollision (Wall_/Prop_), Plattformen und Dächer nicht."""
    W, D = 8.0, 3.0
    r = empty("RaidGate")
    sand = mat("Mat_Sand", "#C5AF82")
    steel = mat("Mat_GateSteel", "#5E6A66", 0.6, 0.3)
    rust = mat("Mat_GateRust", "#8A4B30", 0.8)
    box("Floor", (W, D, 0.12), (0, 0, 0.06), P['concrete'], 0.03, 2, parent=r)
    box("Deco_Line", (W - 1.0, 0.18, 0.02), (0, 1.2, 0.125), P['yellow'], 0.004, 1, parent=r)
    for sx in (-1, 1):
        x = sx * 3.2
        # Turmkörper mit Wellblech-Rippen und Warnstreifen
        box("Wall_Tower", (1.6, 1.6, 3.6), (x, 0, 1.92), P['concrete'], 0.05, 2, parent=r)
        for i in range(7):
            box("Deco_Rib", (0.07, 0.07, 3.0), (x - 0.66 + i * 0.22, 0.83, 1.95), steel, 0.01, 1, parent=r)
        for i, z in enumerate((0.45, 0.85)):
            box("Deco_Hazard", (1.66, 1.66, 0.2), (x, 0, z), P['yellow'] if i % 2 == 0 else P['black'], 0.01, 1, parent=r)
        box("Deco_Band", (1.7, 1.7, 0.14), (x, 0, 3.3), P['metal_d'], 0.02, 1, parent=r)
        # Wachplattform mit Geländer
        box("Deco_Platform", (2.2, 2.2, 0.16), (x, 0, 3.8), P['metal_d'], 0.03, 2, parent=r)
        for cx in (-1, 1):
            for cy in (-1, 1):
                box("Deco_RailPost", (0.09, 0.09, 0.75), (x + cx * 1.0, cy * 1.0, 4.26), P['metal'], 0.01, 1, parent=r)
        for cy in (-1, 1):
            box("Deco_Rail", (2.1, 0.07, 0.07), (x, cy * 1.0, 4.55), P['metal'], 0.01, 1, parent=r)
        box("Deco_Rail", (0.07, 2.1, 0.07), (x + sx * 1.0, 0, 4.55), P['metal'], 0.01, 1, parent=r)
        # Dach auf vier Pfosten
        for cx in (-1, 1):
            for cy in (-1, 1):
                box("Deco_RoofPost", (0.12, 0.12, 1.45), (x + cx * 0.95, cy * 0.95, 4.6), P['wood_d'], 0.02, 1, parent=r)
        wedge("Deco_Roof", (2.7, 2.7, 0.75), (x, 0, 5.3), rust, 0.02, parent=r)
        box("Deco_RoofRim", (2.7, 2.7, 0.08), (x, 0, 5.28), P['metal_d'], 0.01, 1, parent=r)
        # Scheinwerfer zum Feld hin (+Y) und Warnlicht
        box("Deco_LightBody", (0.5, 0.4, 0.4), (x, 0.7, 4.3), P['metal_d'], 0.04, 2, parent=r)
        cyl("Deco_LightLens", 0.18, 0.1, (x, 0.95, 4.3), P['glow'], 12, 0.01, 1, parent=r, rot=(90, 0, 0))
        # Leiter an der Außenseite
        for ly in (-0.3, 0.3):
            box("Deco_LadderRail", (0.06, 0.06, 3.5), (sx * 0.95 + x, ly, 1.9), P['wood_d'], 0.01, 1, parent=r)
        for k in range(9):
            box("Deco_Rung", (0.05, 0.62, 0.05), (sx * 0.95 + x, 0, 0.4 + k * 0.36), P['wood'], 0.01, 1, parent=r)
        props.lamp_post("Deco_Lamp", r, (x, 1.15, 0.12), 3.0)
    # Querbalken und Schild
    box("Prop_Beam", (4.9, 1.0, 0.8), (0, 0, 3.3), P['metal_d'], 0.06, 2, parent=r)
    box("Deco_Sign", (3.6, 0.12, 0.62), (0, 0.56, 3.3), P['red'], 0.03, 2, parent=r)
    for i in range(5):
        box("Deco_Chevron", (0.22, 0.14, 0.42), (-1.2 + i * 0.6, 0.6, 3.3), P['white'], 0.02, 1, rot=(0, 0, 25), parent=r)
    # Stahltor: zwei Flügel mit Rahmen, Diagonalstreben und Warnstreifen
    for sx in (-1, 1):
        box("Wall_Door", (2.3, 0.25, 2.7), (sx * 1.2, -0.3, 1.47), steel, 0.04, 2, parent=r)
        box("Deco_DoorFrame", (2.4, 0.3, 0.14), (sx * 1.2, -0.28, 2.85), P['metal_d'], 0.02, 1, parent=r)
        box("Deco_DoorFrame", (2.4, 0.3, 0.14), (sx * 1.2, -0.28, 0.2), P['metal_d'], 0.02, 1, parent=r)
        box("Deco_DoorBrace", (0.12, 0.08, 3.0), (sx * 1.2, -0.12, 1.5), P['metal'], 0.01, 1, rot=(0, sx * 38, 0), parent=r)
        box("Deco_DoorStripe", (2.3, 0.27, 0.22), (sx * 1.2, -0.3, 2.45), P['yellow'], 0.01, 1, parent=r)
        box("Deco_DoorStripe", (2.3, 0.27, 0.22), (sx * 1.2, -0.3, 0.55), P['yellow'], 0.01, 1, parent=r)
        box("Deco_Handle", (0.08, 0.2, 0.5), (sx * 0.2, 0.0, 1.4), P['silver'], 0.01, 1, parent=r)
    box("Deco_DoorMid", (0.3, 0.34, 2.9), (0, -0.28, 1.57), P['yellow'], 0.02, 1, parent=r)
    # Sandsackwälle und Vorräte
    for sx in (-1, 1):
        for row in range(2):
            for i in range(2):
                box("Prop_Bag", (0.7, 0.45, 0.28), (sx * 2.4 + (i - 0.5) * 0.74, 1.15, 0.26 + row * 0.26), sand, 0.09, 3, parent=r)
        props.barrel("Prop_Barrel", r, (sx * 3.3, 1.3 + 0.1 * sx, 0.12), 0.3, 0.8, P['red'] if sx > 0 else P['blue'])
    props.crate("Prop_Crate", r, (-3.6, -1.1, 0.12), 0.6, 15)
    # Prügel- und Warnschilder am Tor
    box("Deco_WarnSign", (0.7, 0.05, 0.7), (-1.85, 0.1, 1.9), P['yellow'], 0.02, 1, rot=(0, 0, 45), parent=r)
    box("Deco_WarnMark", (0.1, 0.06, 0.4), (-1.85, 0.14, 1.9), P['black'], 0.01, 1, parent=r)
    return r


def awning_roof(r, W, y_back, y_front, z_back, z_front, colors, overhang=0.3, n=8, fringe=True):
    """Durchgehendes schräges Stoffdach aus n Streifen, hinten hoch, vorn niedrig, mit Fransen an der Vorderkante.
    Teile heißen Deco_Roof*: In Unity verschwinden sie, wenn sie den Spieler verdecken (OcclusionFader)."""
    dy, dz = y_front - y_back, z_front - z_back
    length = math.hypot(dy, dz)
    ang = math.degrees(math.atan2(dz, dy))
    cy, cz = (y_front + y_back) / 2, (z_front + z_back) / 2
    total = W + 2 * overhang
    for i in range(n):
        x = -total / 2 + (i + 0.5) * total / n
        box("Deco_RoofCloth", (total / n + 0.01, length + 0.05, 0.07), (x, cy, cz), colors[i % len(colors)], 0.012, 1, rot=(ang, 0, 0), parent=r)
    if fringe:
        m = n * 2
        for i in range(m):
            x = -total / 2 + (i + 0.5) * total / m
            box("Deco_RoofFringe", (total / m - 0.02, 0.04, 0.22), (x, y_front + 0.02, z_front - 0.12), colors[(i // 2) % len(colors)], 0.01, 1, parent=r)
    box("Deco_RoofBeam", (total, 0.12, 0.12), (0, y_back, z_back - 0.08), P['wood_d'], 0.02, 1, parent=r)
    box("Deco_RoofBeam", (total, 0.12, 0.12), (0, y_front, z_front - 0.1), P['wood_d'], 0.02, 1, parent=r)


def planks_wall(r, W, y, h, material, dark, z0=0.1, t=0.14, name="Wall_Back"):
    """Rückwand aus senkrechten Brettern (leicht unterschiedlich hoch) mit einem Querbalken."""
    box(name, (W, t, h), (0, y, z0 + h / 2), dark, 0.02, 1, parent=r)
    n = int(W / 0.28)
    for i in range(n):
        x = -W / 2 + (i + 0.5) * W / n
        box("Deco_Board", (W / n - 0.03, t + 0.04, h - 0.1 - 0.06 * ((i * 7) % 3)), (x, y + 0.01, z0 + (h - 0.1 - 0.06 * ((i * 7) % 3)) / 2 + 0.03), material, 0.01, 1, parent=r)
    box("Deco_Rail", (W, t + 0.08, 0.12), (0, y + 0.02, z0 + h * 0.55), dark, 0.01, 1, parent=r)


def sack(r, x, y, z, c, rot=0):
    box("Deco_Sack", (0.5, 0.36, 0.3), (x, y, z + 0.15), c, 0.09, 3, rot=(0, 0, rot), parent=r)
    box("Deco_SackTop", (0.22, 0.2, 0.1), (x, y, z + 0.34), c, 0.04, 2, rot=(0, 0, rot + 15), parent=r)


def hub_stall():
    """Händlerstand: Bretterwand mit Regal, Seitenwände, Pfosten, durchgehendes Stoffdach, Theke mit Waren, Vorräte."""
    r = empty("QuartermasterStall")
    W, D = 4.0, 3.0
    box("Floor", (W, D, 0.1), (0, 0, 0.05), P['wood_l'], 0.02, 1, parent=r)
    for i in range(6):
        box("Deco_Plank", (W - 0.1, 0.03, 0.012), (0, -D / 2 + 0.25 + i * 0.5, 0.106), P['wood'], 0.004, 1, parent=r)
    planks_wall(r, W - 0.1, -D / 2 + 0.1, 2.4, P['wood'], P['wood_d'])
    for sx in (-1, 1):
        box("Wall_Side", (0.12, 1.3, 1.25), (sx * (W / 2 - 0.08), -0.75, 0.72), P['wood_d'], 0.02, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 2.55), (sx * (W / 2 - 0.1), 0.0, 1.37), P['wood_d'], 0.03, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 3.0), (sx * (W / 2 - 0.1), -D / 2 + 0.2, 1.6), P['wood_d'], 0.03, 1, parent=r)
    awning_roof(r, W, -D / 2 - 0.15, -0.25, 3.0, 2.75, [P['canvas_r'], P['white']])
    props.shelf("Prop_Shelf", r, (0, -D / 2 + 0.45, 0.1), 3.2, 0.5, 2.1, 4)
    for c, x, z in ((P['green'], -1.15, 0.95), (P['yellow'], -0.4, 1.5), (P['canvas_b'], 0.35, 0.95), (P['red'], 1.1, 1.5)):
        box("Deco_Goods", (0.36, 0.3, 0.26), (x, -D / 2 + 0.55, z), c, 0.05, 2, parent=r)
    # Theke vorn mit Waren und Preisschild
    box("Prop_Counter", (3.4, 0.8, 1.0), (0, 0.95, 0.6), P['wood'], 0.04, 2, parent=r)
    box("Deco_CounterTop", (3.55, 0.95, 0.08), (0, 0.95, 1.14), P['wood_l'], 0.02, 1, parent=r)
    box("Deco_CounterTrim", (3.5, 0.05, 0.16), (0, 1.38, 0.9), P['wood_d'], 0.02, 1, parent=r)
    box("Deco_PriceTag", (0.9, 0.04, 0.3), (-0.9, 1.4, 0.7), P['white'], 0.01, 1, parent=r)
    box("Deco_PriceTagB", (0.7, 0.04, 0.3), (0.9, 1.4, 0.7), P['yellow'], 0.01, 1, parent=r)
    for c, x in ((P['white'], -1.3), (P['green'], -0.75), (P['red'], -0.1), (P['yellow'], 0.6), (P['canvas_b'], 1.2)):
        box("Deco_Goods", (0.3, 0.3, 0.25), (x, 1.0, 1.31), c, 0.04, 2, parent=r)
    box("Deco_AmmoBox", (0.5, 0.3, 0.22), (1.45, 0.85, 1.29), P['green'], 0.03, 1, parent=r)
    # Vorräte links und rechts
    props.crate("Prop_Crate", r, (-1.55, -0.45, 0.1), 0.75, 8)
    props.crate("Prop_CrateTop", r, (-1.55, -0.45, 0.85), 0.55, -14)
    props.barrel("Prop_Barrel", r, (1.62, -0.35, 0.1), 0.34, 0.85, P['green'])
    sack(r, 1.45, -0.95, 0.1, P['canvas'], 10)
    sack(r, 1.1, -0.85, 0.1, P['canvas'], -20)
    # Laternen am Dach und Schild
    for sx in (-1, 1):
        box("Deco_Chain", (0.025, 0.025, 0.35), (sx * 1.1, 0.12, 2.35), P['metal_d'], 0.005, 1, parent=r)
        box("Deco_Lantern", (0.22, 0.22, 0.3), (sx * 1.1, 0.12, 2.1), P['glow'], 0.05, 2, parent=r)
    props.sign("Deco_Sign", r, (0, -D / 2 - 0.05, 3.45), P['red'], 2.4, 0.5)
    return r

def hub_tailor():
    """Schneiderpavillon: Vorhangwand mit Stoffmustern und Spiegel, Seitenwände, Stoffdach über dem hinteren Teil, Mannequins,
    Nähtisch mit Maschine, Stoffballen, Wäscheleine mit Hemden und Laternen."""
    r = empty("TailorTent")
    W, D = 4.0, 3.0
    purple = mat("Mat_Purple", "#8B5FA8")
    purple_d = mat("Mat_PurpleDark", "#5E3F78")
    box("Floor", (W, D, 0.08), (0, 0, 0.04), P['canvas_b'], 0.02, 1, parent=r)
    rug = mat("Mat_TailorRug", "#B58A4E")
    box("Deco_Rug", (2.8, 1.6, 0.02), (0, -0.55, 0.09), rug, 0.01, 1, parent=r)
    box("Deco_RugEdge", (3.0, 1.8, 0.015), (0, -0.55, 0.085), purple_d, 0.01, 1, parent=r)
    # Vorhangwand hinten: dunkle Wand mit senkrechten Stoffbahnen
    box("Wall_Back", (W - 0.1, 0.12, 2.4), (0, -D / 2 + 0.1, 1.28), purple_d, 0.02, 1, parent=r)
    n = 10
    for i in range(n):
        x = -W / 2 + 0.05 + (i + 0.5) * (W - 0.1) / n
        box("Deco_Drape", ((W - 0.1) / n - 0.03, 0.08, 2.25 - 0.08 * (i % 3)), (x, -D / 2 + 0.2, 1.35 - 0.04 * (i % 3)), purple if i % 2 == 0 else P['white'], 0.015, 1, parent=r)
    box("Deco_CurtainRod", (W, 0.08, 0.08), (0, -D / 2 + 0.22, 2.5), P['wood_d'], 0.01, 1, parent=r)
    # Stoffmuster, Spiegel
    for i, c in enumerate((P['canvas_r'], P['yellow'], P['canvas_b'], P['green'])):
        box("Deco_Swatch", (0.34, 0.03, 0.48), (-1.55 + i * 0.4, -D / 2 + 0.28, 1.65 - 0.06 * (i % 2)), c, 0.02, 1, parent=r)
    box("Deco_MirrorFrame", (0.86, 0.05, 1.5), (1.25, -D / 2 + 0.27, 1.35), P['wood_d'], 0.03, 1, parent=r)
    box("Deco_Mirror", (0.7, 0.04, 1.34), (1.25, -D / 2 + 0.3, 1.35), P['glass'], 0.02, 1, parent=r)
    # Seitenwände (halbhoch) und Pfosten
    for sx in (-1, 1):
        box("Wall_Side", (0.12, 1.3, 1.1), (sx * (W / 2 - 0.08), -0.75, 0.63), purple_d, 0.02, 1, parent=r)
        box("Deco_SideTrim", (0.16, 1.3, 0.08), (sx * (W / 2 - 0.08), -0.75, 1.2), P['wood_d'], 0.01, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 2.55), (sx * (W / 2 - 0.1), 0.0, 1.37), P['wood_d'], 0.03, 1, parent=r)
        box("Prop_Post", (0.16, 0.16, 3.0), (sx * (W / 2 - 0.1), -D / 2 + 0.2, 1.6), P['wood_d'], 0.03, 1, parent=r)
    awning_roof(r, W, -D / 2 - 0.15, -0.2, 3.0, 2.75, [purple, P['white']])
    # Mannequins und Nähtisch
    props.mannequin("Prop_ManA", r, (-1.2, -0.85, 0.08), P['red'])
    props.mannequin("Prop_ManB", r, (0.0, -0.95, 0.08), P['blue'])
    props.mannequin("Prop_ManC", r, (1.2, -0.85, 0.08), purple)
    props.table("Prop_Table", r, (0.0, 0.75, 0.08), (2.4, 0.8), 0.8, P['wood'])
    box("Deco_Machine", (0.4, 0.24, 0.3), (-0.55, 0.75, 0.98), P['metal_d'], 0.04, 2, parent=r)
    box("Deco_MachineArm", (0.1, 0.12, 0.22), (-0.45, 0.75, 1.2), P['metal'], 0.02, 1, parent=r)
    box("Deco_Scissors", (0.3, 0.06, 0.03), (0.35, 0.6, 0.9), P['silver'], 0.01, 1, rot=(0, 0, 20), parent=r)
    for i, c in enumerate((P['canvas_r'], P['canvas_b'], P['green'])):
        props.cloth_roll("Deco_Roll", r, (0.5 + i * 0.28, 0.9, 0.9), c)
    for i, c in enumerate((P['yellow'], P['red'], P['white'])):
        cyl("Deco_Spool", 0.05, 0.1, (-0.95 + i * 0.16, 0.95, 0.88), c, 8, 0.005, 1, parent=r)
    # Stoffballen in einer Kiste links, Fass rechts
    props.crate("Prop_Crate", r, (-1.65, 0.45, 0.08), 0.7, 8)
    for i, c in enumerate((P['canvas_r'], P['canvas_b'])):
        cyl("Deco_Bolt", 0.1, 0.8, (-1.65 + (i - 0.5) * 0.22, 0.45, 0.95), c, 10, 0.01, 1, parent=r, rot=(0, 90, 0))
    props.barrel("Prop_Barrel", r, (1.7, 0.5, 0.08), 0.3, 0.75, purple)
    # Wäscheleine mit Hemden und Laternen
    for sx in (-1, 1):
        box("Prop_Pole", (0.08, 0.08, 1.8), (sx * 1.9, 1.35, 0.9), P['wood_d'], 0.015, 1, parent=r)
    box("Deco_Line", (3.8, 0.02, 0.02), (0, 1.35, 1.7), P['black'], 0, 1, parent=r)
    for i, c in enumerate((P['canvas_r'], P['yellow'], P['canvas_b'], P['green'], purple)):
        box("Deco_Shirt", (0.4, 0.03, 0.5), (-1.5 + i * 0.75, 1.35, 1.42), c, 0.03, 2, parent=r)
        box("Deco_ShirtArm", (0.6, 0.03, 0.14), (-1.5 + i * 0.75, 1.35, 1.58), c, 0.02, 1, parent=r)
    for sx in (-1, 1):
        box("Deco_Chain", (0.025, 0.025, 0.35), (sx * 1.0, 0.0, 2.45), P['metal_d'], 0.005, 1, parent=r)
        box("Deco_Lantern", (0.22, 0.22, 0.3), (sx * 1.0, 0.0, 2.2), P['glow'], 0.05, 2, parent=r)
    props.sign("Deco_Sign", r, (0, -D / 2 - 0.05, 3.45), purple, 2.4, 0.5)
    box("Deco_SignNeedle", (0.05, 0.04, 0.34), (0.0, -D / 2 + 0.02, 3.45), P['white'], 0.01, 1, rot=(0, 0, 25), parent=r)
    box("Deco_SignThread", (0.5, 0.04, 0.05), (0.0, -D / 2 + 0.02, 3.4), P['white'], 0.01, 1, parent=r)
    return r

def hub_elder():
    """Platz des Lagerältesten: Bretterwand mit Anschlagbrett, Seitenwände, Stoffdach über dem hinteren Teil, Schreibtisch mit
    Karte, Teppich, Truhe, Hocker, Schlafrolle und ein Flaggenmast."""
    r = empty("ElderPlace")
    W, D = 4.0, 4.0
    box("Floor", (W, D, 0.1), (0, 0, 0.05), P['wood_l'], 0.02, 1, parent=r)
    for i in range(8):
        box("Deco_Plank", (W - 0.1, 0.03, 0.012), (0, -D / 2 + 0.25 + i * 0.5, 0.106), P['wood'], 0.004, 1, parent=r)
    rug = mat("Mat_Rug", "#8E3B32")
    box("Deco_Rug", (2.4, 1.7, 0.02), (0, -0.55, 0.11), rug, 0.01, 1, parent=r)
    box("Deco_RugBorder", (2.6, 1.9, 0.015), (0, -0.55, 0.105), P['yellow'], 0.01, 1, parent=r)
    planks_wall(r, W - 0.1, -D / 2 + 0.1, 2.5, P['wood'], P['wood_d'])
    for sx in (-1, 1):
        box("Wall_Side", (0.12, 2.0, 1.2), (sx * (W / 2 - 0.08), -0.95, 0.7), P['wood_d'], 0.02, 1, parent=r)
        box("Prop_Post", (0.18, 0.18, 2.7), (sx * (W / 2 - 0.1), 0.3, 1.45), P['wood_d'], 0.03, 1, parent=r)
        box("Prop_Post", (0.18, 0.18, 3.2), (sx * (W / 2 - 0.1), -D / 2 + 0.2, 1.7), P['wood_d'], 0.03, 1, parent=r)
    awning_roof(r, W, -D / 2 - 0.15, -0.9, 3.25, 2.95, [P['canvas_b'], P['canvas'], P['canvas_b'], P['cloth']], overhang=0.3, n=8)
    props.table("Prop_Desk", r, (0, -1.2, 0.1), (2.0, 0.9), 0.85, P['wood'])
    box("Deco_Map", (1.1, 0.8, 0.02), (0.0, -1.2, 0.98), P['canvas'], 0.01, 1, parent=r)
    box("Deco_MapPin", (0.06, 0.06, 0.12), (0.2, -1.1, 1.05), P['red'], 0.01, 1, parent=r)
    box("Deco_MapPin", (0.06, 0.06, 0.12), (-0.25, -1.3, 1.05), P['blue'], 0.01, 1, parent=r)
    box("Prop_Chair", (0.5, 0.5, 0.55), (-1.4, 0.2, 0.38), P['wood_d'], 0.05, 2, parent=r)
    box("Deco_ChairBack", (0.5, 0.08, 0.6), (-1.4, 0.43, 0.95), P['wood_d'], 0.03, 1, parent=r)
    cyl("Prop_Stool", 0.24, 0.45, (1.15, 0.1, 0.33), P['wood'], 10, 0.02, 1, parent=r)
    box("Prop_Chest", (0.9, 0.55, 0.5), (1.45, -1.5, 0.38), P['wood_d'], 0.04, 2, parent=r)
    box("Deco_ChestBand", (0.1, 0.57, 0.52), (1.45, -1.5, 0.38), P['gold'], 0.02, 1, parent=r)
    cyl("Deco_Bedroll", 0.17, 0.9, (-1.45, -1.55, 0.3), P['green'], 10, 0.02, 1, rot=(0, 90, 0), parent=r)
    # Anschlagbrett an der Wand
    box("Deco_Board", (1.6, 0.1, 1.1), (1.1, -D / 2 + 0.22, 1.5), P['wood_d'], 0.03, 1, parent=r)
    box("Deco_Note", (0.4, 0.04, 0.5), (0.8, -D / 2 + 0.3, 1.55), P['white'], 0.01, 1, parent=r)
    box("Deco_Note", (0.35, 0.04, 0.4), (1.35, -D / 2 + 0.3, 1.45), P['yellow'], 0.01, 1, parent=r)
    # Flaggenmast vorn rechts und Laternen
    cyl("Prop_FlagPole", 0.06, 4.4, (1.75, 1.6, 2.3), P['wood_d'], 8, 0.01, 1, parent=r)
    box("Deco_Flag", (1.0, 0.04, 0.65), (2.25, 1.6, 3.9), P['red'], 0.02, 1, parent=r)
    box("Deco_FlagStripe", (1.0, 0.045, 0.14), (2.25, 1.6, 3.9), P['yellow'], 0.01, 1, parent=r)
    props.lamp_post("Deco_Lamp", r, (1.6, 1.0, 0.1), 2.4)
    props.lamp_post("Deco_Lamp", r, (-1.6, 1.0, 0.1), 2.4)
    return r

HUBS = {"raid_gate": (hub_raid_gate, (0, 2.0, 0.12)), "stall": (hub_stall, (0, 2.2, 0.1)), "tailor": (hub_tailor, (0, 2.0, 0.08)), "elder": (hub_elder, (0, 0.6, 0.1))}

_targets = globals().get("TARGETS")
if _targets is None:
    _targets = list(DECOS) + list(HUBS)
for _n in _targets:
    lp.reset()
    props.palette()
    if _n in DECOS:
        export(OUT_DECO, _n, DECOS[_n]())
    else:
        fn, inter = HUBS[_n]
        export(OUT_HUB, _n, fn(), inter)
print("hub done")
