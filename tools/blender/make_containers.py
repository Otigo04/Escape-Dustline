"""Lootable Container für den Raid: Kiste, Werkzeugkasten, Koffer, Waffenkoffer, Medizinbox, Seesack.

In Blender: exec(open(pfad).read()). TARGETS = [...] baut nur einzelne. Mit style.ACTIVE = True im verwitterten Look.
Jedes Modell: Ursprung Mitte der Grundfläche am Boden, Vorderseite = Blender +Y (zur Kamera hin). Das Empty "Lid" liegt im Scharnier
(hintere Oberkante) und trägt alle Deckelteile: Unity klappt es beim Öffnen um die X-Achse auf (LootContainer.openRotation).
Teile Prop_* haben Kollision, Deco_* nicht. Export nach Assets/_Project/Art/Models/Containers/<Name>.fbx.
"""
import sys, os, importlib, math
import bpy

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp, props
importlib.reload(lp); importlib.reload(props)
from lp import box, cyl, sphere, empty, mat
from props import P

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Containers")
os.makedirs(OUT, exist_ok=True)


def export(name, root):
    if globals().get("EXPORT", True):   # EXPORT = False: nur ansehen
        lp.export_fbx(os.path.join(OUT, name + ".fbx"), [root])


def body_and_lid(root, W, D, H, lid_t, body_mat, lid_mat, inside_mat, bevel=0.03):
    """Unterteil mit Innenraum und ein Deckel am Scharnier. Gibt das Lid-Empty zurück."""
    box("Prop_Body", (W, D, H), (0, 0, H / 2), body_mat, bevel, 2, parent=root)
    box("Deco_Inside", (W - 0.14, D - 0.14, 0.03), (0, 0, H + 0.002), inside_mat, 0.005, 1, parent=root)
    lid = empty("Lid", (0, -D / 2, H), root)
    box("Deco_LidTop", (W + 0.02, D + 0.02, lid_t), (0, D / 2, lid_t / 2), lid_mat, bevel, 2, parent=lid)
    return lid


def supply_crate():
    root = empty("SupplyCrate")
    W, D, H = 0.95, 0.65, 0.5
    wood = mat("Mat_CtWood", "#9A6B3E")
    dark = mat("Mat_CtWoodDark", "#5C3D22")
    lid = body_and_lid(root, W, D, H, 0.07, wood, wood, mat("Mat_CtInside", "#2A1F16"))
    # Latten außen, Metallwinkel an den Ecken
    for i in range(4):
        z = 0.1 + i * 0.12
        box("Deco_SlatF", (W + 0.02, 0.03, 0.07), (0, D / 2 + 0.005, z), dark, 0.01, 1, parent=root)
        box("Deco_SlatB", (W + 0.02, 0.03, 0.07), (0, -D / 2 - 0.005, z), dark, 0.01, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Post", (0.09, D + 0.04, H), (sx * (W / 2 - 0.02), 0, H / 2), dark, 0.015, 1, parent=root)
        box("Deco_LidBattenA", (0.09, D + 0.02, 0.04), (sx * (W / 2 - 0.12), D / 2, 0.09), dark, 0.01, 1, parent=lid)
    box("Deco_Stencil", (0.3, 0.02, 0.18), (0.18, D / 2 + 0.02, 0.28), P['white'], 0.005, 1, parent=root)
    box("Deco_StencilBar", (0.22, 0.02, 0.04), (0.18, D / 2 + 0.025, 0.14), P['red'], 0.005, 1, parent=root)
    box("Deco_Crowbar", (0.04, 0.5, 0.04), (0.2, D / 2 - 0.1, 0.12), P['metal_d'], 0.01, 1, rot=(0, 0, 25), parent=lid)
    # etwas Stoff und Schrott im Inneren
    box("Deco_Cloth", (0.4, 0.3, 0.1), (-0.2, 0.0, H - 0.04), P['canvas'], 0.04, 2, rot=(0, 0, 12), parent=root)
    box("Deco_Scrap", (0.18, 0.12, 0.08), (0.25, 0.05, H - 0.03), P['metal'], 0.02, 1, rot=(0, 0, -20), parent=root)
    export("SupplyCrate", root)


def toolbox():
    root = empty("Toolbox")
    W, D, H = 0.72, 0.32, 0.3
    red = mat("Mat_CtToolRed", "#B8432F")
    lid = body_and_lid(root, W, D, H, 0.07, red, red, mat("Mat_CtInside", "#2A1F16"), 0.04)
    box("Deco_Band", (W + 0.02, 0.04, 0.05), (0, D / 2 + 0.005, 0.12), P['metal_d'], 0.01, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Latch", (0.1, 0.05, 0.12), (sx * 0.26, D / 2 + 0.03, H - 0.04), P['silver'], 0.015, 1, parent=root)
        box("Deco_HandleSide", (0.04, 0.04, 0.12), (sx * 0.2, D / 2, 0.1), P['metal_d'], 0.01, 1, parent=lid)
    box("Deco_Handle", (0.4, 0.04, 0.04), (0, D / 2, 0.19), P['metal_d'], 0.01, 1, parent=lid)
    box("Deco_Wrench", (0.05, 0.3, 0.025), (-0.15, 0.0, H + 0.0), P['silver'], 0.008, 1, rot=(0, 0, 18), parent=root)
    box("Deco_Hammer", (0.22, 0.05, 0.05), (0.14, -0.02, H + 0.02), P['wood_d'], 0.01, 1, rot=(0, 0, -10), parent=root)
    box("Deco_HammerHead", (0.07, 0.09, 0.07), (0.25, -0.02, H + 0.02), P['metal'], 0.01, 1, parent=root)
    export("Toolbox", root)


def suitcase():
    root = empty("Suitcase")
    W, D, H = 0.78, 0.52, 0.2
    leather = mat("Mat_CtLeather", "#7A4B2E")
    lid = body_and_lid(root, W, D, H, 0.11, leather, leather, mat("Mat_CtLining", "#8E3B32"), 0.045)
    box("Deco_LidFrame", (W + 0.03, D + 0.03, 0.03), (0, D / 2, 0.02), P['metal_d'], 0.01, 1, parent=lid)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Deco_Corner", (0.1, 0.1, H + 0.12), (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), (H + 0.12) / 2 - 0.0), P['gold'], 0.015, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Clasp", (0.09, 0.04, 0.08), (sx * 0.22, D / 2 + 0.03, H - 0.01), P['gold'], 0.012, 1, parent=root)
    box("Deco_HandleBase", (0.3, 0.05, 0.03), (0, D / 2 + 0.04, H * 0.5), P['leather'], 0.01, 1, parent=root)
    box("Deco_Strap", (0.07, D + 0.02, 0.012), (0.0, 0.0, H + 0.005), P['black'], 0.004, 1, parent=root)
    box("Deco_Tag", (0.1, 0.01, 0.14), (0.28, D / 2 + 0.03, 0.12), P['white'], 0.004, 1, rot=(0, 0, 8), parent=root)
    box("Deco_Shirt", (0.5, 0.35, 0.07), (0, 0.0, H - 0.02), P['canvas_b'], 0.03, 2, rot=(0, 0, -6), parent=root)
    export("Suitcase", root)


def weapon_case():
    root = empty("WeaponCase")
    W, D, H = 1.15, 0.42, 0.26
    olive = mat("Mat_CtOlive", "#566246")
    lid = body_and_lid(root, W, D, H, 0.1, olive, olive, mat("Mat_CtFoam", "#2B2D2E"), 0.04)
    # Rippen, Beschläge, Griff, zwei Verschlüsse, gelber Streifen
    for i in range(5):
        x = -W / 2 + 0.18 + i * 0.2
        box("Deco_Rib", (0.04, D + 0.02, 0.05), (x, 0, H * 0.5), P['black'], 0.008, 1, parent=root)
    box("Deco_Stripe", (0.7, 0.02, 0.05), (-0.05, D / 2 + 0.02, 0.18), P['yellow'], 0.005, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Latch", (0.12, 0.05, 0.1), (sx * 0.38, D / 2 + 0.03, H - 0.02), P['silver'], 0.015, 1, parent=root)
        box("Deco_Corner", (0.12, D + 0.04, H + 0.02), (sx * (W / 2 - 0.02), 0, H / 2), P['metal_d'], 0.015, 1, parent=root)
    box("Deco_Handle", (0.32, 0.05, 0.05), (0, D / 2 + 0.05, H * 0.5), P['black'], 0.012, 1, parent=root)
    # Schaumstoff mit Waffenumriss im Inneren
    box("Deco_GunCut", (0.8, 0.12, 0.03), (0.0, 0.0, H + 0.01), P['black'], 0.01, 1, parent=root)
    box("Deco_GunCutGrip", (0.12, 0.14, 0.03), (0.28, 0.0, H + 0.012), P['black'], 0.01, 1, rot=(0, 0, 18), parent=root)
    export("WeaponCase", root)


def medical_box():
    root = empty("MedicalBox")
    W, D, H = 0.6, 0.4, 0.34
    white = mat("Mat_CtWhite", "#D8D6CC")
    lid = body_and_lid(root, W, D, H, 0.07, white, white, mat("Mat_CtInside", "#E8E4DA"), 0.04)
    cross = mat("Mat_CtCross", "#C03A32")
    box("Deco_CrossH", (0.22, 0.02, 0.07), (0, D / 2 + 0.01, 0.2), cross, 0.005, 1, parent=root)
    box("Deco_CrossV", (0.07, 0.02, 0.22), (0, D / 2 + 0.01, 0.2), cross, 0.005, 1, parent=root)
    box("Deco_LidCrossH", (0.2, D * 0.5, 0.012), (0, D / 2, 0.075), cross, 0.004, 1, parent=lid)
    box("Deco_LidCrossV", (0.07, D * 0.5, 0.012), (0, D / 2, 0.076), cross, 0.004, 1, parent=lid)
    box("Deco_Handle", (0.22, 0.04, 0.04), (0, -D / 2 - 0.03, 0.2), P['metal_d'], 0.01, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Latch", (0.08, 0.04, 0.1), (sx * 0.2, D / 2 + 0.025, H - 0.02), P['metal'], 0.012, 1, parent=root)
    box("Deco_Bandage", (0.2, 0.12, 0.06), (-0.12, 0.0, H - 0.02), P['white'], 0.03, 2, parent=root)
    box("Deco_Pills", (0.1, 0.07, 0.05), (0.14, 0.04, H - 0.02), P['orange'], 0.02, 1, parent=root)
    export("MedicalBox", root)


def duffel_bag():
    root = empty("DuffelBag")
    L, R = 0.95, 0.24
    cloth = mat("Mat_CtDuffel", "#5A6244")
    dark = mat("Mat_CtDuffelDark", "#3A3F2C")
    # Rumpf als liegender Zylinder (kollidiert), Deckel = obere Klappe am Reißverschluss
    cyl("Prop_Body", R, L, (0, 0, R + 0.0), cloth, 12, 0.04, 2, rot=(0, 90, 0), parent=root)
    for sx in (-1, 1):
        cyl("Deco_EndCap", R * 1.02, 0.05, (sx * (L / 2), 0, R), dark, 12, 0.02, 1, rot=(0, 90, 0), parent=root)
        box("Deco_Strap", (0.07, R * 2.3, 0.025), (sx * 0.22, 0, R * 2 - 0.01), P['canvas'], 0.008, 1, parent=root)
    box("Deco_Bottom", (L * 0.85, R * 1.2, 0.04), (0, 0, 0.02), dark, 0.01, 1, parent=root)
    lid = empty("Lid", (0, -R * 0.55, R * 1.85), root)
    box("Deco_Flap", (L * 0.86, R * 1.1, 0.07), (0, R * 0.55, 0.0), cloth, 0.03, 2, parent=lid)
    box("Deco_Zip", (L * 0.82, 0.025, 0.03), (0, R * 1.05, -0.02), P['silver'], 0.004, 1, parent=lid)
    box("Deco_Inside", (L * 0.8, R * 1.0, 0.03), (0, 0.0, R * 1.82), mat("Mat_CtInside", "#2A1F16"), 0.005, 1, parent=root)
    box("Deco_Handle", (0.3, 0.04, 0.04), (0, R * 0.9, 0.04), dark, 0.01, 1, parent=lid)
    box("Deco_Patch", (0.2, 0.012, 0.12), (0.0, R + 0.02, R + 0.02), P['yellow'], 0.003, 1, parent=root)
    box("Deco_Clothes", (0.45, 0.2, 0.1), (0.0, 0.02, R * 1.86), P['canvas_r'], 0.04, 2, parent=root)
    export("DuffelBag", root)


MAKERS = {"SupplyCrate": supply_crate, "Toolbox": toolbox, "Suitcase": suitcase, "WeaponCase": weapon_case,
          "MedicalBox": medical_box, "DuffelBag": duffel_bag}
for _name in (globals().get("TARGETS") or list(MAKERS)):
    if not globals().get("KEEP_SCENE"):   # KEEP_SCENE = True: mehrere Modelle in einer Szene ansehen
        lp.reset()
    props.palette()
    MAKERS[_name]()
print("containers done")
