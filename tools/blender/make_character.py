"""Modularer Charakter (Low Poly). Ausführen in Blender: exec(open(pfad).read()).
Struktur: Character > Pelvis > (Spine > Torso, Head > Haare/Hüte, ArmL, ArmR, Rucksäcke), LegL, LegR.
Die Empties sind die Gelenke für die Code-Animation in Unity. Figur blickt nach Blender -Y (= Unity +Z).
Materialnamen steuern in Unity die Färbung: Mat_Skin, Mat_Top, Mat_Pants, Mat_Hair, Mat_Acc1 werden eingefärbt.
"""
import sys, os, importlib
import bpy
sys.path.insert(0, r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\tools\blender")
import lp
importlib.reload(lp)
from lp import box, cyl, sphere, empty, mat

lp.reset()
skin = mat("Mat_Skin", "#E8B48F")
eye = mat("Mat_Eye", "#1D1D22")
top = mat("Mat_Top", "#8C9199")
pants = mat("Mat_Pants", "#4B5563")
shoes = mat("Mat_Shoes", "#2B2B30")
belt = mat("Mat_Belt", "#3A3028")
hair = mat("Mat_Hair", "#4A3020")
acc1 = mat("Mat_Acc1", "#3F6FB5")
acc2 = mat("Mat_Acc2", "#3A3A40")
glass = mat("Mat_Glass", "#9FD4E8", rough=0.2)

root = empty("Character")
pelvis = empty("Pelvis", (0, 0, 0.62), root)
box("Hips", (0.42, 0.25, 0.14), (0, 0, 0), pants, 0.04, 3, parent=pelvis)

# Beine (L = Blender +X, weil die Figur nach -Y blickt). Teile liegen relativ zum Gelenk.
for side, sx in (("L", 1), ("R", -1)):
    leg = empty("Leg" + side, (0.11 * sx, 0, 0), pelvis)
    box("Leg" + side + "_Mesh", (0.17, 0.19, 0.50), (0, 0, -0.25), pants, 0.045, 3, parent=leg)
    box("Shoe" + side, (0.19, 0.30, 0.12), (0, -0.045, -0.56), shoes, 0.04, 3, parent=leg)

spine = empty("Spine", (0, 0, 0), pelvis)
box("Torso", (0.45, 0.28, 0.50), (0, 0, 0.27), top, 0.07, 3, parent=spine)
box("Belt", (0.46, 0.29, 0.06), (0, 0, 0.04), belt, 0.02, 2, parent=spine)

for side, sx in (("L", 1), ("R", -1)):
    arm = empty("Arm" + side, (0.30 * sx, 0, 0.46), spine)
    box("Sleeve" + side, (0.13, 0.13, 0.30), (0, 0, -0.15), top, 0.05, 3, parent=arm)
    sphere("Hand" + side, 0.07, (0, 0, -0.34), skin, 12, parent=arm)
    if side == "R":
        # Haltepunkt für Waffen, Griff zeigt nach vorn (-Y)
        empty("HandHold", (0, -0.02, -0.34), arm)

head = empty("Head", (0, 0, 0.53), spine)
box("HeadMesh", (0.44, 0.42, 0.40), (0, 0, 0.21), skin, 0.12, 4, parent=head)
for sx in (1, -1):
    box("Eye", (0.05, 0.03, 0.075), (0.10 * sx, -0.208, 0.23), eye, 0.01, 1, parent=head)
box("Mouth", (0.09, 0.02, 0.025), (0, -0.21, 0.10), mat("Mat_Mouth", "#B5654F"), 0.005, 1, parent=head)

def part(name, parent):
    p = empty(name, (0, 0, 0), parent)
    return p

# ---- Haare ----
def hair_base(p, fringe=True):
    box("Cap", (0.47, 0.45, 0.13), (0, 0.0, 0.385), hair, 0.05, 3, parent=p)
    box("Back", (0.47, 0.10, 0.30), (0, 0.175, 0.26), hair, 0.04, 3, parent=p)
    if fringe:
        box("Fringe", (0.40, 0.06, 0.08), (0, -0.215, 0.35), hair, 0.025, 2, parent=p)

h = part("Hair_Short", head); hair_base(h)
h = part("Hair_Buzz", head); box("Cap", (0.455, 0.435, 0.07), (0, 0, 0.405), hair, 0.03, 2, parent=h)
h = part("Hair_Long", head); hair_base(h)
box("Flow", (0.46, 0.09, 0.52), (0, 0.205, 0.04), hair, 0.04, 3, parent=h)
for sx in (1, -1):
    box("Side", (0.06, 0.20, 0.30), (0.235 * sx, 0.04, 0.20), hair, 0.025, 2, parent=h)
h = part("Hair_Mohawk", head)
box("Base", (0.455, 0.435, 0.06), (0, 0, 0.41), hair, 0.03, 2, parent=h)
box("Strip", (0.075, 0.38, 0.16), (0, 0.01, 0.49), hair, 0.03, 3, parent=h)
h = part("Hair_Bun", head); hair_base(h)
sphere("Bun", 0.105, (0, 0.10, 0.54), hair, 12, parent=h)

# ---- Hüte ----
def dome(name, r, loc, scale, material, p):
    return sphere(name, r, loc, material, 14, scale, parent=p)

h = part("Hat_Cap", head)
dome("Dome", 0.25, (0, 0, 0.37), (0.97, 0.93, 0.62), acc1, h)
box("Visor", (0.32, 0.22, 0.03), (0, -0.30, 0.33), acc1, 0.012, 2, parent=h, rot=(-8, 0, 0))
h = part("Hat_Beanie", head)
dome("Dome", 0.25, (0, 0, 0.34), (0.98, 0.95, 0.85), acc1, h)
cyl("Fold", 0.245, 0.075, (0, 0, 0.27), acc2, 16, 0.015, 2, parent=h)
sphere("Pom", 0.06, (0, 0, 0.58), acc2, 10, parent=h)
h = part("Hat_Cowboy", head)
cyl("Brim", 0.36, 0.028, (0, 0, 0.385), acc1, 20, 0.012, 2, parent=h)
cyl("Crown", 0.20, 0.22, (0, 0, 0.50), acc1, 16, 0.03, 2, parent=h, r2=0.17)
cyl("Band", 0.205, 0.045, (0, 0, 0.42), acc2, 16, 0.008, 1, parent=h)
h = part("Hat_Goggles", head)
box("Strap", (0.47, 0.45, 0.065), (0, 0, 0.33), acc2, 0.02, 2, parent=h)
for sx in (1, -1):
    cyl("Rim", 0.085, 0.05, (0.105 * sx, -0.235, 0.34), acc1, 14, 0.01, 2, parent=h, rot=(90, 0, 0))
    cyl("Lens", 0.062, 0.055, (0.105 * sx, -0.245, 0.34), glass, 14, 0.0, 1, parent=h, rot=(90, 0, 0))
h = part("Hat_Helmet", head)
dome("Dome", 0.26, (0, 0, 0.36), (1.0, 0.97, 0.78), acc1, h)
box("Rim", (0.50, 0.48, 0.04), (0, 0, 0.30), acc2, 0.015, 2, parent=h)

# ---- Rucksäcke (hinten = Blender +Y) ----
b = part("Backpack_Small", spine)
box("Bag", (0.30, 0.14, 0.34), (0, 0.21, 0.28), acc1, 0.05, 3, parent=b)
box("Flap", (0.30, 0.15, 0.08), (0, 0.215, 0.40), acc2, 0.03, 2, parent=b)
b = part("Backpack_Big", spine)
box("Bag", (0.38, 0.20, 0.50), (0, 0.24, 0.27), acc1, 0.06, 3, parent=b)
box("PocketL", (0.10, 0.12, 0.22), (0.24, 0.24, 0.17), acc2, 0.03, 2, parent=b)
box("PocketR", (0.10, 0.12, 0.22), (-0.24, 0.24, 0.17), acc2, 0.03, 2, parent=b)
cyl("Roll", 0.075, 0.46, (0, 0.24, 0.56), acc2, 12, 0.01, 2, parent=b, rot=(0, 90, 0))
b = part("Backpack_Scout", spine)
box("Bag", (0.34, 0.17, 0.40), (0, 0.22, 0.28), acc1, 0.06, 3, parent=b)
box("Flap", (0.35, 0.18, 0.12), (0, 0.225, 0.43), acc2, 0.035, 2, parent=b)
for sx in (1, -1):
    box("Pouch", (0.07, 0.10, 0.16), (0.205 * sx, 0.20, 0.22), acc2, 0.025, 2, parent=b)
box("Stripe", (0.06, 0.18, 0.40), (0, 0.222, 0.28), acc2, 0.015, 1, parent=b)

out = r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\Assets\_Project\Art\Models"
os.makedirs(out, exist_ok=True)
lp.export_fbx(os.path.join(out, "Character.fbx"), [root])
print("ok", len(bpy.data.objects), "objects")
