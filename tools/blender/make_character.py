"""Modularer Charakter v2 (Low Poly, weich und rund, Chibi-Proportionen). Ausführen in Blender: exec(open(pfad).read()).

Struktur: Character > Pelvis > (Spine > Torso, Neck, Head > Gesicht/Haare/Hüte, ArmL/R > ElbowL/R > Hand, Rucksäcke),
LegL/R > KneeL/R > Fuß. Die Empties sind die Gelenke für die Code-Animation in Unity.
Figur blickt nach Blender -Y (= Unity +Z). Höhe ohne Hut ca. 1,40 m, großer Kopf.
Materialnamen steuern in Unity die Färbung: Mat_Skin, Mat_Top, Mat_Pants, Mat_Hair, Mat_Acc1 werden eingefärbt.
Teile ohne Überlappungen sichtbarer Kanten: Gelenke haben Kugeln (Schulter, Ellbogen, Knie), die Lücken schließen.
"""
import sys, os, importlib
import bpy
sys.path.insert(0, r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\tools\blender")
import lp
importlib.reload(lp)
from lp import box, cyl, sphere, empty, mat, ellip, torus

lp.reset()
skin = mat("Mat_Skin", "#E8B48F")
eye = mat("Mat_Eye", "#1D1D22")
white = mat("Mat_White", "#F4F4F4")
top = mat("Mat_Top", "#8C9199")
pants = mat("Mat_Pants", "#4B5563")
shoes = mat("Mat_Shoes", "#2B2B30")
sole = mat("Mat_Sole", "#E4DED3")
belt = mat("Mat_Belt", "#3A3028")
hair = mat("Mat_Hair", "#4A3020")
acc1 = mat("Mat_Acc1", "#3F6FB5")
acc2 = mat("Mat_Acc2", "#3A3A40")
glass = mat("Mat_Glass", "#9FD4E8", rough=0.2)
mouth_m = mat("Mat_Mouth", "#B5654F")

root = empty("Character")
pelvis = empty("Pelvis", (0, 0, 0.50), root)
box("Hips", (0.34, 0.23, 0.16), (0, 0, 0.0), pants, 0.07, 4, parent=pelvis)

# ---------------- Beine ----------------
for side, sx in (("L", 1), ("R", -1)):
    leg = empty("Leg" + side, (0.095 * sx, 0, -0.03), pelvis)
    cyl("Thigh" + side, 0.078, 0.25, (0, 0, -0.125), pants, 14, 0.03, 3, parent=leg)
    knee = empty("Knee" + side, (0, 0, -0.24), leg)
    sphere("KneeCap" + side, 0.074, (0, 0, 0), pants, 12, parent=knee)
    cyl("Shin" + side, 0.066, 0.20, (0, 0, -0.10), pants, 14, 0.025, 3, parent=knee)
    foot = empty("Foot" + side, (0, 0, -0.205), knee)
    box("Boot" + side, (0.15, 0.26, 0.115), (0, -0.045, 0.0), shoes, 0.045, 4, parent=foot)
    box("Sole" + side, (0.16, 0.27, 0.035), (0, -0.045, -0.052), sole, 0.012, 2, parent=foot)

# ---------------- Oberkörper ----------------
spine = empty("Spine", (0, 0, 0.04), pelvis)
box("Torso", (0.40, 0.26, 0.40), (0, 0, 0.21), top, 0.11, 5, parent=spine)
box("Hem", (0.405, 0.265, 0.05), (0, 0, 0.035), top, 0.02, 2, parent=spine)
box("Belt", (0.41, 0.27, 0.045), (0, 0, 0.06), belt, 0.015, 2, parent=spine)
box("Buckle", (0.06, 0.02, 0.04), (0, -0.135, 0.06), mat("Mat_Buckle", "#C9A13C", 0.4, 0.6), 0.008, 1, parent=spine)
cyl("Neck", 0.065, 0.10, (0, 0, 0.44), skin, 12, 0.01, 2, parent=spine)

for side, sx in (("L", 1), ("R", -1)):
    arm = empty("Arm" + side, (0.255 * sx, 0, 0.35), spine)
    sphere("Shoulder" + side, 0.085, (0, 0, 0), top, 14, parent=arm)
    cyl("UpperArm" + side, 0.065, 0.19, (0, 0, -0.10), top, 14, 0.028, 3, parent=arm)
    elbow = empty("Elbow" + side, (0, 0, -0.20), arm)
    sphere("ElbowCap" + side, 0.062, (0, 0, 0), skin, 12, parent=elbow)
    cyl("Forearm" + side, 0.056, 0.17, (0, 0, -0.09), skin, 14, 0.024, 3, parent=elbow)
    hand = empty("Hand" + side, (0, 0, -0.19), elbow)
    sphere("Fist" + side, 0.07, (0, 0, 0), skin, 12, parent=hand)
    if side == "R":
        # Haltepunkt für Waffen, Griff zeigt nach vorn (-Y)
        empty("HandHold", (0, -0.02, 0.0), hand)

# ---------------- Kopf ----------------
head = empty("Head", (0, 0, 0.47), spine)
HR = (0.265, 0.245, 0.235)   # Radien des Kopfes
HC = 0.215                   # Mittelpunkt über dem Gelenk
ellip("HeadMesh", HR, (0, 0, HC), skin, 24, parent=head)
for sx in (1, -1):
    sphere("Ear", 0.055, (0.255 * sx, 0.0, HC - 0.01), skin, 10, scale=(0.5, 0.8, 1.0), parent=head)
    sphere("Eye", 0.045, (0.098 * sx, -0.222, HC + 0.01), eye, 12, scale=(0.85, 0.5, 1.15), parent=head)
    sphere("EyeShine", 0.014, (0.087 * sx, -0.245, HC + 0.035), white, 8, parent=head)
    box("Brow", (0.075, 0.02, 0.018), (0.098 * sx, -0.218, HC + 0.08), hair, 0.008, 2, parent=head,
        rot=(0, 0, 8 * sx))
    sphere("Cheek", 0.035, (0.145 * sx, -0.195, HC - 0.06), mat("Mat_Blush", "#E49B84"), 8, scale=(1, 0.3, 0.7), parent=head)
sphere("Nose", 0.03, (0, -0.245, HC - 0.035), skin, 8, parent=head)
box("Mouth", (0.075, 0.018, 0.02), (0, -0.225, HC - 0.095), mouth_m, 0.006, 1, parent=head)


def part(name, parent):
    return empty(name, (0, 0, 0), parent)


def shell(name, scale, loc, material, parent, hairline, back_low, thick, side_low=0.0):
    """Schale über dem Kopf. Vorne endet sie bei hairline, hinten bei back_low."""
    def cut(x, y, z):
        zz = z + HC * 0  # lokale Koordinaten, Mittelpunkt des Ellipsoids
        front = y < 0
        low = hairline if front else back_low
        # an den Seiten (große |x|) etwas höher enden lassen, damit die Ohren frei bleiben
        low += side_low * min(1.0, abs(x) / HR[0]) ** 2
        return zz < low
    return ellip(name, (HR[0] * scale, HR[1] * scale, HR[2] * scale), loc, material, 24, parent=parent, cut=cut, thick=thick)


# ---------------- Haare ----------------
h = part("Hair_Short", head)
shell("Cap", 1.06, (0, 0.004, HC), hair, h, 0.13, -0.12, 0.03, 0.05)
box("Fringe", (0.34, 0.07, 0.055), (0, -0.222, HC + 0.205), hair, 0.025, 3, parent=h, rot=(-18, 0, 0))
sphere("Tuft", 0.065, (0.11, -0.2, HC + 0.215), hair, 10, scale=(1, 0.8, 0.8), parent=h)

h = part("Hair_Buzz", head)
shell("Cap", 1.025, (0, 0, HC), hair, h, 0.15, -0.07, 0.018, 0.02)

h = part("Hair_Long", head)
shell("Cap", 1.07, (0, 0.006, HC), hair, h, 0.13, -0.20, 0.03, 0.05)
box("Fringe", (0.34, 0.07, 0.055), (0, -0.222, HC + 0.205), hair, 0.025, 3, parent=h, rot=(-18, 0, 0))
ellip("Flow", (0.235, 0.08, 0.25), (0, 0.185, HC - 0.07), hair, 16, parent=h)
for sx in (1, -1):
    ellip("Lock", (0.05, 0.12, 0.2), (0.23 * sx, 0.07, HC - 0.04), hair, 12, parent=h)

h = part("Hair_Mohawk", head)
shell("Cap", 1.025, (0, 0, HC), hair, h, 0.16, -0.07, 0.018, 0.02)
for i in range(6):
    y = -0.14 + i * 0.065
    sphere("Spike", 0.062, (0, y, HC + 0.215 + (0.02 if 0 < i < 5 else 0)), hair, 10, scale=(0.5, 1.15, 1.35), parent=h)

h = part("Hair_Bun", head)
shell("Cap", 1.06, (0, 0.004, HC), hair, h, 0.13, -0.12, 0.03, 0.05)
box("Fringe", (0.34, 0.07, 0.055), (0, -0.222, HC + 0.205), hair, 0.025, 3, parent=h, rot=(-18, 0, 0))
sphere("Bun", 0.115, (0, 0.10, HC + 0.25), hair, 14, parent=h)
torus("Tie", 0.09, 0.018, (0, 0.10, HC + 0.19), acc1, parent=h, scale=(1, 1, 0.8))

# ---------------- Hüte ----------------
h = part("Hat_Cap", head)
shell("Dome", 1.08, (0, 0, HC), acc1, h, 0.10, 0.0, 0.03, 0.04)
box("Visor", (0.30, 0.20, 0.03), (0, -0.285, HC + 0.125), acc1, 0.014, 3, parent=h, rot=(-10, 0, 0))
sphere("Button", 0.03, (0, 0, HC + 0.255), acc2, 8, parent=h)

h = part("Hat_Beanie", head)
shell("Dome", 1.1, (0, 0, HC + 0.01), acc1, h, 0.08, 0.05, 0.035, 0.02)
torus("Fold", 0.26, 0.04, (0, 0, HC + 0.045), acc2, parent=h, scale=(1.0, 0.93, 1.0), major_seg=28)
sphere("Pom", 0.07, (0, 0, HC + 0.275), acc2, 12, parent=h)

h = part("Hat_Cowboy", head)
cyl("Brim", 0.40, 0.025, (0, 0, HC + 0.12), acc1, 28, 0.012, 2, parent=h, rot=(0, 0, 0))
cyl("Crown", 0.20, 0.20, (0, 0, HC + 0.235), acc1, 20, 0.05, 3, parent=h, r2=0.165)
cyl("Band", 0.205, 0.04, (0, 0, HC + 0.16), acc2, 20, 0.008, 1, parent=h)

h = part("Hat_Goggles", head)
torus("Strap", 0.255, 0.028, (0, 0.0, HC + 0.105), acc2, parent=h, scale=(1.0, 0.94, 1.0), major_seg=28)
for sx in (1, -1):
    cyl("Rim", 0.09, 0.05, (0.105 * sx, -0.235, HC + 0.125), acc1, 16, 0.012, 2, parent=h, rot=(90, 0, 0))
    cyl("Lens", 0.066, 0.055, (0.105 * sx, -0.255, HC + 0.125), glass, 16, 0.0, 1, parent=h, rot=(90, 0, 0))
box("Bridge", (0.06, 0.03, 0.025), (0, -0.245, HC + 0.125), acc2, 0.008, 1, parent=h)

h = part("Hat_Helmet", head)
shell("Dome", 1.1, (0, 0, HC + 0.01), acc1, h, 0.10, 0.0, 0.035, 0.03)
torus("Rim", 0.275, 0.03, (0, 0, HC + 0.045), acc2, parent=h, scale=(1.0, 0.95, 1.0), major_seg=28)
box("Ridge", (0.06, 0.44, 0.05), (0, 0, HC + 0.255), acc2, 0.02, 2, parent=h)
cyl("Lamp", 0.045, 0.05, (0, -0.265, HC + 0.17), acc2, 12, 0.01, 2, parent=h, rot=(90, 0, 0))

# ---------------- Rucksäcke (hinten = Blender +Y) ----------------
b = part("Backpack_Small", spine)
box("Bag", (0.30, 0.15, 0.30), (0, 0.205, 0.26), acc1, 0.06, 4, parent=b)
box("Flap", (0.30, 0.16, 0.09), (0, 0.21, 0.36), acc2, 0.035, 3, parent=b)
for sx in (1, -1):
    box("Strap", (0.04, 0.27, 0.05), (0.12 * sx, 0.085, 0.33), acc2, 0.012, 2, parent=b)

b = part("Backpack_Big", spine)
box("Bag", (0.38, 0.20, 0.46), (0, 0.23, 0.25), acc1, 0.08, 4, parent=b)
box("PocketL", (0.11, 0.12, 0.22), (0.235, 0.23, 0.15), acc2, 0.04, 3, parent=b)
box("PocketR", (0.11, 0.12, 0.22), (-0.235, 0.23, 0.15), acc2, 0.04, 3, parent=b)
cyl("Roll", 0.08, 0.44, (0, 0.23, 0.53), acc2, 14, 0.015, 2, parent=b, rot=(0, 90, 0))
for sx in (1, -1):
    box("Strap", (0.045, 0.30, 0.05), (0.13 * sx, 0.09, 0.36), acc2, 0.012, 2, parent=b)

b = part("Backpack_Scout", spine)
box("Bag", (0.34, 0.17, 0.38), (0, 0.215, 0.26), acc1, 0.07, 4, parent=b)
box("Flap", (0.35, 0.18, 0.12), (0, 0.22, 0.38), acc2, 0.04, 3, parent=b)
for sx in (1, -1):
    box("Pouch", (0.07, 0.10, 0.16), (0.205 * sx, 0.20, 0.21), acc2, 0.03, 3, parent=b)
    box("Strap", (0.04, 0.28, 0.05), (0.12 * sx, 0.085, 0.33), acc2, 0.012, 2, parent=b)
cyl("Bedroll", 0.065, 0.30, (0, 0.215, 0.07), acc2, 12, 0.012, 2, parent=b, rot=(0, 90, 0))

out = r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\Assets\_Project\Art\Models"
os.makedirs(out, exist_ok=True)
lp.export_fbx(os.path.join(out, "Character.fbx"), [root])
print("ok", len(bpy.data.objects), "objects")
