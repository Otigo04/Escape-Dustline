"""Modularer Charakter v3 (Low Poly, kantig, schlanke Proportionen ~5,4 Köpfe). Ausführen in Blender: exec(open(pfad).read()).

Struktur: Character > Pelvis > (Spine > Torso, Neck, Head > Gesicht/Haare/Hüte, ArmL/R > ElbowL/R > HandL/R, Rucksäcke),
LegL/R > KneeL/R > FootL/R. Die Empties sind die Gelenke für die Code-Animation in Unity (inkl. Laufen per Zwei-Knochen-IK).
Figur blickt nach Blender -Y (= Unity +Z). Höhe ohne Hut ca. 1,58 m.
Materialnamen steuern in Unity die Färbung: Mat_Skin, Mat_Top, Mat_Pants, Mat_Hair, Mat_Acc1 werden eingefärbt.
Teile mit Namen Hair_*, Hat_*, Backpack_*, Extra_* werden per Code ein- und ausgeblendet.
Abstände: Arme hängen außerhalb des Oberkörpers, Beine haben Luft zueinander, nichts durchdringt beim Gehen.
"""
import sys, os, importlib, math
import bpy
sys.path.insert(0, r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\tools\blender")
import lp
importlib.reload(lp)
from lp import box, cyl, sphere, empty, mat, torus, ico, loft, tube, slab, shade_flat

lp.reset()
skin = mat("Mat_Skin", "#E8B48F")
eye = mat("Mat_Eye", "#17171C")
white = mat("Mat_White", "#F6F6F6")
top = mat("Mat_Top", "#8C9199")
pants = mat("Mat_Pants", "#4B5563")
shoes = mat("Mat_Shoes", "#2E2A28")
sole = mat("Mat_Sole", "#6B6056")
belt = mat("Mat_Belt", "#4A3628")
hair = mat("Mat_Hair", "#4A3020")
acc1 = mat("Mat_Acc1", "#3F6FB5")
acc2 = mat("Mat_Acc2", "#2F3138")
glass = mat("Mat_Glass", "#9FD4E8", rough=0.2)
mouth_m = mat("Mat_Mouth", "#B5654F")
blush = mat("Mat_Blush", "#E49B84")
gold = mat("Mat_Buckle", "#D4A936", 0.4, 0.6)
apron_m = mat("Mat_Apron", "#C9B58E")
vest_m = mat("Mat_Vest", "#5E6B4A")
tape_m = mat("Mat_Tape", "#E8C547")
wood_m = mat("Mat_Wood", "#7A5230")
scarf_m = mat("Mat_Scarf", "#B5413A")

root = empty("Character")
pelvis = empty("Pelvis", (0, 0, 0.77), root)
loft("Hips", [(-0.09, 0.150, 0.100, 0, 0), (-0.03, 0.180, 0.115, 0, 0), (0.05, 0.172, 0.108, 0, 0)], (0, 0, 0), pants, pelvis, sides=10)

# ---------------- Beine ----------------
for side, sx in (("L", 1), ("R", -1)):
    leg = empty("Leg" + side, (0.098 * sx, 0, -0.05), pelvis)
    loft("Thigh" + side, [(0.0, 0.090, 0.092, 0, 0), (-0.09, 0.098, 0.100, 0, 0.004), (-0.20, 0.086, 0.088, 0, 0), (-0.33, 0.068, 0.070, 0, 0)], (0, 0, 0), pants, leg, sides=8)
    knee = empty("Knee" + side, (0, 0, -0.32), leg)
    slab("KneePad" + side, (0.105, 0.050, 0.110), (0, -0.066, 0.0), acc2, knee, bevel=0.014)
    loft("Shin" + side, [(0.0, 0.066, 0.068, 0, 0), (-0.08, 0.070, 0.080, 0, 0.010), (-0.18, 0.058, 0.062, 0, 0.004), (-0.27, 0.050, 0.052, 0, 0)], (0, 0, 0), pants, knee, sides=8)
    foot = empty("Foot" + side, (0, 0, -0.29), knee)
    tube("BootShaft" + side, 0.12, 0.066, 0.070, (0, 0, 0.085), shoes, foot, sides=8)
    ico("BootUpper" + side, (0.066, 0.135, 0.050), (0, -0.045, -0.046), shoes, 2, foot)
    ico("BootToe" + side, (0.060, 0.070, 0.042), (0, -0.140, -0.056), shoes, 2, foot)
    slab("Sole" + side, (0.122, 0.262, 0.026), (0, -0.058, -0.092), sole, foot, bevel=0.012)

# ---------------- Oberkörper ----------------
spine = empty("Spine", (0, 0, 0.06), pelvis)
loft("Torso", [(0.0, 0.165, 0.105, 0, 0), (0.08, 0.165, 0.108, 0, 0), (0.18, 0.196, 0.122, 0, -0.004),
               (0.265, 0.228, 0.124, 0, 0), (0.305, 0.180, 0.100, 0, 0.004)], (0, 0, 0), top, spine, sides=10)
loft("Belt", [(-0.005, 0.172, 0.111, 0, 0), (0.050, 0.172, 0.111, 0, 0)], (0, 0, 0), belt, spine, sides=10)
slab("Buckle", (0.060, 0.015, 0.046), (0, -0.113, 0.022), gold, spine, bevel=0.004)
for sx in (1, -1):
    slab("Pouch", (0.066, 0.056, 0.092), (0.150 * sx, -0.045, 0.0), acc2, spine, rot=(0, 0, -18 * sx), bevel=0.01)
    slab("Strap", (0.038, 0.013, 0.22), (0.082 * sx, -0.128, 0.170), acc2, spine, bevel=0.003)
slab("ChestBuckle", (0.105, 0.013, 0.020), (0, -0.130, 0.200), acc2, spine, bevel=0.003)
loft("Collar", [(0.270, 0.135, 0.098, 0, 0.004), (0.320, 0.108, 0.082, 0, 0.004)], (0, 0, 0), top, spine, sides=10, caps=False)
tube("Neck", 0.12, 0.058, 0.060, (0, 0, 0.360), skin, spine, sides=8)

for side, sx in (("L", 1), ("R", -1)):
    arm = empty("Arm" + side, (0.274 * sx, 0, 0.245), spine)
    ico("Shoulder" + side, (0.078, 0.078, 0.072), (0, 0, 0.004), top, 1, arm)
    loft("UpperArm" + side, [(0.0, 0.058, 0.060, 0, 0), (-0.07, 0.064, 0.066, 0, 0), (-0.17, 0.056, 0.058, 0, 0), (-0.24, 0.050, 0.052, 0, 0)], (0, 0, 0), top, arm, sides=8)
    elbow = empty("Elbow" + side, (0, 0, -0.24), arm)
    ico("ElbowCap" + side, (0.054, 0.054, 0.054), (0, 0, 0), top, 1, elbow)
    loft("Forearm" + side, [(0.0, 0.050, 0.052, 0, 0), (-0.05, 0.054, 0.056, 0, 0), (-0.14, 0.046, 0.046, 0, 0), (-0.21, 0.038, 0.038, 0, 0)], (0, 0, 0), skin, elbow, sides=8)
    tube("Cuff" + side, 0.060, 0.059, 0.056, (0, 0, -0.005), top, elbow, sides=8)
    tube("Wristband" + side, 0.035, 0.046, 0.046, (0, 0, -0.155), acc2, elbow, sides=8)
    hand = empty("Hand" + side, (0, 0, -0.215), elbow)
    ico("Palm" + side, (0.040, 0.025, 0.040), (0, 0, -0.034), skin, 2, hand)
    ico("Fingers" + side, (0.040, 0.027, 0.034), (0, -0.010, -0.080), skin, 2, hand)
    ico("Thumb" + side, (0.015, 0.016, 0.030), (0.040 * (-sx), -0.018, -0.046), skin, 1, hand, rot=(0, 0, 15 * sx))
    if side == "R":
        # Haltepunkt für Waffen, Griff zeigt nach vorn (-Y)
        empty("HandHold", (0, -0.014, -0.066), hand)

# ---------------- Kopf ----------------
head = empty("Head", (0, 0, 0.355), spine)
head.scale = (1.26, 1.26, 1.26)
HR = (0.118, 0.128, 0.142)   # Radien des Kopfes
HC = 0.150                   # Mittelpunkt über dem Gelenk


def jaw(co):
    # unten schmaler, Kinn leicht nach vorn
    t = max(0.0, -co.z / HR[2])
    k = 1.0 - 0.26 * t * t
    co.x *= k
    co.y *= (1.0 - 0.10 * t * t)
    if co.y < 0 and co.z < 0:
        co.y -= 0.012 * t


ico("HeadMesh", HR, (0, 0, HC), skin, 2, head, deform=jaw)
for sx in (1, -1):
    ico("Ear", (0.016, 0.026, 0.034), (0.113 * sx, 0.004, HC - 0.004), skin, 1, head)
    ico("Eye", (0.020, 0.013, 0.027), (0.050 * sx, -0.1175, HC + 0.004), eye, 1, head)
    ico("EyeShine", (0.0065, 0.004, 0.0065), (0.045 * sx, -0.1285, HC + 0.014), white, 1, head)
    slab("Brow", (0.050, 0.012, 0.012), (0.051 * sx, -0.112, HC + 0.046), hair, head, rot=(0, 0, 9 * sx), bevel=0.003)
    ico("Cheek", (0.022, 0.006, 0.016), (0.074 * sx, -0.100, HC - 0.034), blush, 1, head)
ico("Nose", (0.016, 0.020, 0.020), (0, -0.126, HC - 0.022), skin, 1, head)
slab("Mouth", (0.046, 0.008, 0.010), (0, -0.112, HC - 0.070), mouth_m, head, bevel=0.002)


def part(name, parent):
    return empty(name, (0, 0, 0), parent)


def hair_shell(name, scale, material, parent, front=0.075, side=0.045, back=-0.09, thick=0.012, strip=None):
    """Schale über dem Kopf (Flächen über der Haarlinie)."""
    def keep(x, y, z):
        if strip is not None and abs(x) > strip:
            return False
        if y < -0.06:
            return z > front
        if y < 0.0:
            return z > (side if abs(x) > 0.07 else front)
        return z > back
    return ico(name, (HR[0] * scale, HR[1] * scale, HR[2] * scale), (0, 0.003, HC), material, 2, parent, keep=keep, thick=thick)


def tuft(name, loc, length, width, rot, parent, material=hair):
    """Haarsträhne: Keil, der nach unten spitz zuläuft."""
    return ico(name, (width * 0.55, 0.030, length * 0.60), loc, material, 1, parent, rot=(rot[0] - 180, rot[1], rot[2]))


# ---------------- Haare ----------------
h = part("Hair_Short", head)
hair_shell("Cap", 1.075, hair, h, thick=0.016)
for i, x in enumerate((-0.07, -0.02, 0.035, 0.085)):
    tuft("Fringe", (x, -0.128, HC + 0.085), 0.075, 0.062, (180 + (-12 if i % 2 else 10), 0, (x * 90)), h)
for sx in (1, -1):
    ico("Burn", (0.014, 0.024, 0.036), (0.118 * sx, -0.020, HC + 0.020), hair, 1, h)

h = part("Hair_Buzz", head)
hair_shell("Cap", 1.035, hair, h, front=0.085, side=0.055, back=-0.07, thick=0.006)

h = part("Hair_Long", head)
hair_shell("Cap", 1.085, hair, h, back=-0.07, thick=0.016)
for i, x in enumerate((-0.07, -0.02, 0.035, 0.085)):
    tuft("Fringe", (x, -0.130, HC + 0.085), 0.085, 0.062, (180 + (-12 if i % 2 else 10), 0, (x * 90)), h)
ico("Back", (0.128, 0.040, 0.150), (0, 0.120, HC - 0.075), hair, 2, h)
for sx in (1, -1):
    ico("Lock", (0.026, 0.044, 0.115), (0.121 * sx, 0.020, HC - 0.060), hair, 2, h)

h = part("Hair_Mohawk", head)
hair_shell("Cap", 1.05, hair, h, front=0.10, back=-0.05, thick=0.010, strip=0.045)
for i in range(7):
    y = -0.115 + i * 0.038
    tube("Spike", 0.085 + (0.02 if 1 < i < 5 else 0), 0.004, 0.030, (0, y, HC + 0.158 + 0.09 + (0.02 if 1 < i < 5 else 0)), hair, h, sides=4)

h = part("Hair_Bun", head)
hair_shell("Cap", 1.075, hair, h, thick=0.016)
for i, x in enumerate((-0.07, -0.02, 0.035, 0.085)):
    tuft("Fringe", (x, -0.128, HC + 0.085), 0.070, 0.062, (180 + (-12 if i % 2 else 10), 0, (x * 90)), h)
ico("Bun", (0.062, 0.062, 0.062), (0, 0.085, HC + 0.150), hair, 2, h)
torus("Tie", 0.048, 0.010, (0, 0.085, HC + 0.105), acc1, parent=h)
shade_flat(bpy.data.objects["Tie"])

# ---------------- Hüte ----------------
h = part("Hat_Cap", head)
hair_shell("Dome", 1.10, acc1, h, front=0.060, side=0.040, back=-0.015, thick=0.014)
slab("Visor", (0.185, 0.115, 0.012), (0, -0.168, HC + 0.062), acc1, h, rot=(-9, 0, 0), taper=0.8, bevel=0.003)
ico("Button", (0.014, 0.014, 0.012), (0, 0, HC + 0.158), acc2, 1, h)

h = part("Hat_Beanie", head)
hair_shell("Dome", 1.11, acc1, h, front=0.040, side=0.025, back=0.0, thick=0.020)
torus("Fold", 0.130, 0.024, (0, 0.003, HC + 0.040), acc2, parent=h, scale=(1.0, 1.05, 1.0), major_seg=16, minor_seg=6)
shade_flat(bpy.data.objects["Fold"])
ico("Pom", (0.040, 0.040, 0.040), (0, 0, HC + 0.178), acc2, 1, h)

h = part("Hat_Cowboy", head)
loft("Brim", [(0.0, 0.140, 0.150, 0, 0), (0.012, 0.250, 0.270, 0, -0.01), (0.034, 0.262, 0.285, 0, -0.012)], (0, 0, HC + 0.085), acc1, h, sides=12)
loft("Crown", [(0.0, 0.128, 0.140, 0, 0), (0.085, 0.108, 0.122, 0, 0), (0.128, 0.092, 0.110, 0, 0.0)], (0, 0, HC + 0.090), acc1, h, sides=12)
loft("Band", [(0.0, 0.130, 0.142, 0, 0), (0.030, 0.126, 0.138, 0, 0)], (0, 0, HC + 0.092), acc2, h, sides=12)

h = part("Hat_Goggles", head)
torus("Strap", 0.133, 0.014, (0, 0.003, HC + 0.060), acc2, parent=h, scale=(1.0, 1.05, 1.0), major_seg=16, minor_seg=6)
shade_flat(bpy.data.objects["Strap"])
for sx in (1, -1):
    tube("Rim", 0.036, 0.046, 0.048, (0.056 * sx, -0.108, HC + 0.076), acc1, h, rot=(90, 0, 0), sides=10)
    tube("Lens", 0.020, 0.036, 0.036, (0.056 * sx, -0.140, HC + 0.076), glass, h, rot=(90, 0, 0), sides=10)
slab("Bridge", (0.036, 0.016, 0.014), (0, -0.136, HC + 0.076), acc2, h, bevel=0.003)

h = part("Hat_Helmet", head)
hair_shell("Dome", 1.12, acc1, h, front=0.045, side=0.020, back=-0.02, thick=0.018)
torus("Rim", 0.142, 0.014, (0, 0.003, HC + 0.026), acc2, parent=h, scale=(1.0, 1.05, 1.0), major_seg=16, minor_seg=6)
shade_flat(bpy.data.objects["Rim"])
slab("Ridge", (0.036, 0.250, 0.034), (0, 0.0, HC + 0.158), acc2, h, bevel=0.008)
tube("Lamp", 0.032, 0.026, 0.030, (0, -0.152, HC + 0.100), acc2, h, rot=(90, 0, 0), sides=8)

# ---------------- Rucksäcke (hinten = Blender +Y) ----------------
b = part("Backpack_Small", spine)
slab("Bag", (0.250, 0.120, 0.270), (0, 0.176, 0.200), acc1, b, taper=0.92, bevel=0.016)
slab("Flap", (0.256, 0.130, 0.070), (0, 0.178, 0.300), acc2, b, bevel=0.012)
slab("Pocket", (0.150, 0.040, 0.110), (0, 0.250, 0.150), acc2, b, bevel=0.010)
slab("Buckle", (0.030, 0.012, 0.030), (0, 0.246, 0.285), gold, b, bevel=0.003)

b = part("Backpack_Big", spine)
slab("Bag", (0.320, 0.170, 0.420), (0, 0.200, 0.205), acc1, b, taper=0.94, bevel=0.020)
slab("Lid", (0.326, 0.176, 0.075), (0, 0.202, 0.428), acc2, b, bevel=0.014)
for sx in (1, -1):
    slab("Pocket", (0.100, 0.052, 0.170), (0.090 * sx, 0.288, 0.120), acc2, b, bevel=0.010)
tube("Roll", 0.360, 0.062, 0.062, (0.18, 0.300, 0.395), acc2, b, rot=(0, 90, 0), sides=8)

b = part("Backpack_Scout", spine)
slab("Bag", (0.280, 0.140, 0.340), (0, 0.186, 0.220), acc1, b, taper=0.93, bevel=0.016)
slab("Flap", (0.288, 0.150, 0.095), (0, 0.190, 0.340), acc2, b, bevel=0.012)
for sx in (1, -1):
    slab("Pouch", (0.060, 0.060, 0.130), (0.085 * sx, 0.268, 0.160), acc2, b, bevel=0.010)
tube("Bedroll", 0.290, 0.054, 0.054, (0.145, 0.190, 0.060), acc2, b, rot=(0, 90, 0), sides=8)
slab("Buckle", (0.030, 0.012, 0.030), (0, 0.268, 0.315), gold, b, bevel=0.003)

# ---------------- Extras für NPCs (Kleidung und Zubehör) ----------------
e = part("Extra_Beard", head)
ico("Beard", (HR[0] * 1.06, HR[1] * 1.06, HR[2] * 1.06), (0, -0.002, HC), hair, 2, e,
    keep=lambda x, y, z: z < -0.020 and y < 0.045 and (z < -0.07 or abs(x) > 0.045), thick=0.014, deform=jaw)
slab("Mustache", (0.085, 0.020, 0.020), (0, -0.126, HC - 0.052), hair, e, bevel=0.004)

e = part("Extra_Apron", spine)
slab("Apron", (0.255, 0.014, 0.300), (0, -0.124, 0.130), apron_m, e, bevel=0.003)
slab("Bib", (0.140, 0.014, 0.100), (0, -0.120, 0.320), apron_m, e, taper=0.8, bevel=0.003)
slab("Pocket", (0.100, 0.014, 0.070), (0, -0.132, 0.090), mat("Mat_Apron2", "#A8946C"), e, bevel=0.003)
loft("NeckStrap", [(0.340, 0.100, 0.078, 0, 0.002), (0.352, 0.103, 0.080, 0, 0.002)], (0, 0, 0), apron_m, e, sides=10, caps=False)

e = part("Extra_Vest", spine)
loft("Vest", [(0.02, 0.160, 0.106, 0, 0), (0.12, 0.162, 0.108, 0, 0), (0.22, 0.189, 0.122, 0, -0.004), (0.30, 0.212, 0.122, 0, 0), (0.335, 0.170, 0.100, 0, 0.004)],
     (0, 0, 0), vest_m, e, sides=10)
for sx in (1, -1):
    slab("Plate", (0.075, 0.016, 0.090), (0.085 * sx, -0.130, 0.215), acc2, e, bevel=0.006)
    slab("Pad", (0.090, 0.090, 0.030), (0.205 * sx, 0.0, 0.318), acc2, e, rot=(0, 0, -20 * sx), bevel=0.008)
slab("Badge", (0.030, 0.014, 0.030), (-0.095, -0.133, 0.285), gold, e, bevel=0.004)

e = part("Extra_Scarf", spine)
loft("Scarf", [(0.318, 0.125, 0.098, 0, 0.0), (0.366, 0.110, 0.086, 0, 0.0)], (0, 0, 0), scarf_m, e, sides=10)
slab("Tail", (0.060, 0.020, 0.170), (0.060, -0.112, 0.250), scarf_m, e, rot=(0, 0, -6), taper=0.8, bevel=0.004)

e = part("Extra_Glasses", head)
for sx in (1, -1):
    tube("Rim", 0.012, 0.034, 0.034, (0.050 * sx, -0.126, HC + 0.004), acc2, e, rot=(90, 0, 0), sides=8)
    tube("Lens", 0.008, 0.028, 0.028, (0.050 * sx, -0.134, HC + 0.004), glass, e, rot=(90, 0, 0), sides=8)
    slab("Arm", (0.008, 0.120, 0.008), (0.100 * sx, -0.060, HC + 0.012), acc2, e)
slab("Bridge", (0.030, 0.008, 0.008), (0, -0.130, HC + 0.014), acc2, e)

e = part("Extra_Tape", spine)
torus("Tape", 0.118, 0.014, (0, 0.002, 0.330), tape_m, parent=e, scale=(1.0, 0.85, 1.0), major_seg=16, minor_seg=6)
shade_flat(bpy.data.objects["Tape"])
slab("Hang", (0.024, 0.008, 0.170), (0.045, -0.100, 0.245), tape_m, e, rot=(0, 0, 5))

e = part("Extra_Cane", bpy.data.objects["HandR"])
slab("Cane", (0.024, 0.024, 0.80), (0, -0.006, -0.30), wood_m, e, bevel=0.004)
slab("Handle", (0.024, 0.100, 0.024), (0, -0.040, 0.096), wood_m, e, bevel=0.004)

out = r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\Assets\_Project\Art\Models"
os.makedirs(out, exist_ok=True)
lp.export_fbx(os.path.join(out, "Character.fbx"), [root])
print("ok", len(bpy.data.objects), "objects")
