"""kit2 Familie "life": Lager, Kram, Garten, Spielplatz, Tiere (Plan 2026-12-21-prop-kit-neu, Task 4).

Ersetzt aus make_suburbs_life.py (fn(r)): Sandbags, Tent_Small, Tarp_Shelter, Campfire, Crates_Stack, Barrels_Group,
JerryCans, Mattress, Couch_Outdoor, Fridge_Dumped, Trash_Burnt, Toys_Pile, Gnome_Green, Gnome_Fallen, BirdFeeder,
Scarecrow, Clothesline_Colorful, StringLights, Graffiti_Tag, Graffiti_Face, Graffiti_Poster, Board_Graffiti,
Swing_Fixed, Seesaw_Fixed.
Ersetzt aus make_suburbs_props.py (fn() -> Wurzel): fire_barrel, shed, clothesline, gnome, swing, slide, cat, dog, crow.
Neu (ADD_TO, eigene Datei wie Cat.fbx): Hen.

Maßstab ist der Muster-Schuppen (muster_props.build_shed): Bevel 1-4 cm, flach, 2-3 Töne je Materialgruppe,
Gebrauchsspuren. Sondernamen bleiben: COL_*, Anim_* (Pivot mit Mesh darunter; bei Clothesline ist Anim_Cloth* wie
früher selbst das Mesh, Ursprung jetzt an der Leine), Light, Wing_L/Wing_R, Deco_Roof*.
Unity-Koordinaten (x rechts, y oben, z vorne), Ursprung = Mitte der Grundfläche am Boden.
"""
import math
import random

import lp
from kit2 import bev
from kit2.bev import mat, box, cyl, prism, blob, patch, seg, grp

# ---------------------------------------------------------------- Farben (alte life-Palette + Tonstufen)
C = dict(
    rust="#7A4A32", rust_d="#5A3424", rust_l="#94603F", soot="#1E1C1B", char="#3A312B", ash="#2C2926", ash_l="#5A5550",
    wood="#8A6440", woodd="#4A3424", woodm="#6E5038", woodl="#A98458", woodp="#BFA07A",
    steel="#8A8F96", steel_d="#5A6068", iron="#3A3A3C", conc="#9C978C", conc_d="#7E7A70", conc_l="#B4AFA3",
    tire="#2B2D31", red="#B04A3A", red_d="#8A3A2E", blue="#3F6A93", blue_d="#2F516F", yel="#D9B23A", yel_d="#B08E2A",
    olive="#5C6B45", olive_d="#46523A", olive_l="#71805A", tarp="#C9782F", tarp_d="#A55F24", tarp_l="#DB9248",
    sand="#B8A27A", sand2="#A89468", sand3="#C7B48C", bark="#5E4430", bark_d="#463222", leaf="#5A7A34", leafd="#4C6E34",
    teal="#3F5A6B", redc="#B2473C", orange="#D2692B", white="#D8D2C0", glass="#2E3A44", magenta="#C2377A",
    magenta_d="#8E2459", cyan="#2FA3B5", lime="#8DB83A", purple="#6A4C93", pink="#D98AA0", bag="#2B2B2B",
    bag_l="#45474A", beige="#C9C3B4", beige_d="#A9A293", fblue="#5C6B73", fgreen="#5A6B50", couch="#5F7A7A",
    couch_d="#4A6262", couch_l="#7A9292", mattress="#B9AE97", mattress_d="#9C917A", foam="#D8C58A", soil="#4A3A2A",
    fyel="#E3C84A", fred="#C8463C", paper="#CFC5A8", paper_d="#B2A888", grey="#6E7378", straw="#C2A24F",
    straw_d="#9E8238", straw_l="#D8BE74", skin="#E0B08E", skin_d="#C08A6A", nose="#C8685A", denim="#4A5E7A",
    rope="#BFAE88", oil="#24211F", crow="#1F2024", crow_d="#141518", crow_l="#363A44", beak="#3A3530",
    cat="#6E655A", cat_d="#4E473F", cat_l="#8C8272", cat_w="#D6CFC0", eye="#C8C24A",
    dog="#8A6A48", dog_d="#4A3A2A", dog_l="#B08F68", collar="#B23C32", shed_w="#7E6448", metal="#7D7B76",
    metal_d="#504D49", sacking="#B59A6A",
)


def m(key):
    return mat("l_" + key, C[key])


def col(name, size, center, r):
    return box("COL_" + name, size, center, mat("col", "#FF00FF"), r, bevel=0)


def glow(key, hex_value):
    return mat("Glow_" + key, hex_value)


def top_light(f):
    return 1 if f.normal.y > 0.5 else 0


def side_dark(f):
    return 1 if f.normal.y < 0.5 else 0


def stroke(r, name, p0, p1, w, mt, z=0.0, t=0.02, bevel=0.0, mirror=None):
    """Flacher Strich in der Wandebene (x/y) von p0 nach p1, Breite w, Dicke t (entlang z).
    mirror=c spiegelt x um c/2 (x -> c - x): von vorne (+z) gesehen liegt Unity +x links, so liest sich Schrift
    richtig herum."""
    if mirror is not None:
        p0, p1 = (mirror - p0[0], p0[1]), (mirror - p1[0], p1[1])
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dy)
    ang = math.degrees(math.atan2(dy, dx))
    return box(name, (ln + w * 0.5, w, t), ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, z), mt, r, bevel=bevel,
               rot=(0, 0, ang))


# ================================================================ Lager

def Sandbags(r):
    """Sandsack-Barrikade, vier Lagen, Säcke als Kissen (Sechseck-Profil), einer aufgerissen."""
    tones = [m("sand"), m("sand2"), m("sand3")]
    prof = [(-0.12, 0.0), (0.12, 0.0), (0.155, 0.09), (0.11, 0.195), (-0.11, 0.195), (-0.155, 0.09)]
    rows = (6, 5, 6, 5)
    for i, n in enumerate(rows):
        for k in range(n):
            x = -(n - 1) * 0.2 + k * 0.4
            jit = ((k * 37 + i * 11) % 7 - 3) * 0.012
            ry = ((k * 13 + i * 7) % 5 - 2) * 2.5
            if i == 3 and k == 4:
                continue                    # oben fehlt einer
            prism("Bag", prof, (0.18, 0.165, 0.0, 0.2), (x + jit, i * 0.195, ((k + i) % 3 - 1) * 0.015),
                  tones[(k * 2 + i) % 3], r, rot_y=ry)
    # Säcke binden: dunkle Zipfel an den Enden der Front-Reihe
    for x, y in ((-1.18, 0.1), (1.18, 0.49), (-0.98, 0.69)):
        box("Deco_Tie", (0.05, 0.06, 0.08), (x, y, 0.0), m("sand2"), r, bevel=0)
    # aufgerissener Sack oben mit ausgelaufenem Sand
    prism("Bag_Torn", [(-0.12, 0.0), (0.12, 0.0), (0.15, 0.06), (0.08, 0.11), (-0.1, 0.12), (-0.15, 0.06)], 0.16,
          (0.72, 0.585, 0.02), m("sand2"), r, rot_y=-8)
    box("Deco_Tear", (0.12, 0.02, 0.1), (0.76, 0.71, 0.03), m("soil"), r, bevel=0, rot_y=-8)
    box("Deco_Spill", (0.3, 0.04, 0.22), (0.95, 0.6, 0.0), m("sand3"), r, bevel=0.01, rot=(0, 15, -18))
    col("Sandbags", (2.4, 0.8, 0.4), (0, 0.4, 0), r)


def Tent_Small(r):
    """Kleines Firstzelt: Plane mit Durchhang, offene Tür mit eingerollter Klappe, Flicken, Leinen und Heringe."""
    can = [m("olive"), m("olive_d")]
    prof = [(-1.0, 0.0), (1.0, 0.0), (0.5, 0.6), (0.0, 1.22), (-0.5, 0.6)]
    # Firstlinie entlang z: Profil quer (x), Extrusion über rot_y=90 entlang z
    prism("Tent", prof, 1.36, (0, 0, 0), can, r, bevel=0.02, rot_y=90,
          tone=lambda f: 1 if f.center.z > 0.02 or f.normal.y < -0.5 else 0)
    # Tür vorne (+z): dunkles Dreieck, Klappe eingerollt
    prism("Deco_Door", [(-0.42, 0.0), (0.42, 0.0), (0.0, 0.92)], 0.015, (0, 0.0, 1.37), m("soot"), r, rot_y=90)
    cyl("Deco_Roll", 0.06, 0.85, (0.46, 0.5, 1.39), m("olive_l"), r, verts=6, rot=(0, 0, -62))
    box("Deco_Tie", (0.04, 0.12, 0.13), (0.47, 0.52, 1.39), m("rope"), r, bevel=0, rot=(0, 0, -62))
    # Rückwand geschlossen, etwas heller
    prism("Deco_Back", [(-0.9, 0.02), (0.9, 0.02), (0.0, 1.1)], 0.012, (0, 0.0, -1.375), m("olive_l"), r, rot_y=90)
    # Flicken und Schmutzrand
    box("Deco_Patch", (0.5, 0.45, 0.02), (0.56, 0.58, 0.2), m("tarp"), r, bevel=0, rot=(0, 0, -50.5))
    box("Deco_Patch", (0.3, 0.32, 0.02), (-0.5, 0.62, -0.55), m("fblue"), r, bevel=0, rot=(0, 0, 50.5))
    for s in (-1, 1):
        box("Deco_Mud", (0.03, 0.12, 2.6), (s * 0.97, 0.06, 0), m("soil"), r, bevel=0, rot=(0, 0, -s * 50))
    # Firststange ragt vorne und hinten raus
    seg("Pole", (0, 0, 1.42), (0, 1.3, 1.42), 0.05, 0.05, m("wood"), r)
    seg("Pole", (0, 0, -1.42), (0, 1.3, -1.42), 0.05, 0.05, m("wood"), r)
    # Abspannleinen und Heringe
    for x, z0, z1 in ((-1.2, 1.42, 1.48), (1.2, 1.42, 1.48), (-1.2, -1.42, -1.48), (1.2, -1.42, -1.48)):
        seg("Guy", (0, 1.25, z0), (x, 0.08, z1), 0.015, 0.015, m("rope"), r)
        box("Peg", (0.05, 0.2, 0.05), (x, 0.08, z1), m("woodl"), r, bevel=0, rot=(0, 0, -math.copysign(20, x)))
    # Isomatte schaut aus der Tür
    box("Mat", (0.5, 0.03, 0.6), (-0.05, 0.015, 1.25), m("blue"), r, bevel=0, rot_y=6)
    col("Tent", (1.8, 0.9, 2.6), (0, 0.45, 0), r)


def Tarp_Shelter(r):
    """Plane zwischen vier Stangen: hängt durch, geflickt, Leinen zu Heringen, darunter Schlafsack, Kiste, Topf."""
    wd = [m("wood"), m("woodd")]
    for x in (-1.4, 1.4):
        seg("Pole", (x, 0, -1.0), (x * 1.01, 2.06, -1.0), 0.09, 0.09, wd[0], r, bevel=0.015)
        seg("Pole", (x, 0, 1.2), (x * 1.01, 1.06, 1.2), 0.08, 0.08, wd[1], r, bevel=0.015)
        box("Deco_Lash", (0.12, 0.06, 0.12), (x, 1.98, -1.0), m("rope"), r, bevel=0)
        box("Deco_Lash", (0.11, 0.06, 0.11), (x, 0.98, 1.2), m("rope"), r, bevel=0)
    tp = [m("tarp"), m("tarp_d")]
    mid = (0, 1.47, 0.1)
    seg("Tarp", (0, 2.04, -1.05), mid, 3.2, 0.03, tp[0], r)
    seg("Tarp", mid, (0, 1.03, 1.3), 3.2, 0.03, tp[1], r)
    seg("Deco_Tarp", (-1.0, 2.07, -0.75), (-1.0, 1.52, 0.05), 0.7, 0.03, m("blue"), r)
    seg("Deco_Tarp", (0.7, 1.45, 0.25), (0.7, 1.2, 0.85), 0.45, 0.03, m("tarp_l"), r)
    # Wassersack in der Mitte
    box("Deco_Sag", (0.9, 0.02, 0.5), (0.1, 1.47, 0.12), m("tarp_d"), r, bevel=0, rot=(-30, 0, 0))
    # Leinen nach vorne zu den Heringen
    for s in (-1, 1):
        seg("Guy", (s * 1.58, 1.03, 1.3), (s * 1.6, 0.05, 1.05), 0.015, 0.015, m("rope"), r)
        box("Peg", (0.05, 0.16, 0.05), (s * 1.6, 0.06, 1.05), m("woodl"), r, bevel=0)
    # Schlafplatz: Isomatte, Schlafsack halb eingerollt, Kissen
    box("Mat", (0.8, 0.025, 1.7), (0.45, 0.013, -0.25), m("blue_d"), r, bevel=0)
    box("Bedroll", (0.7, 0.12, 1.1), (0.45, 0.085, -0.05), [m("olive"), m("olive_d")], r, bevel=0, tone=side_dark)
    cyl("Bedroll_Roll", 0.12, 0.7, (0.45, 0.13, 0.55), m("olive_l"), r, verts=7, rot=(0, 0, 90))
    box("Deco_Pillow", (0.45, 0.1, 0.28), (0.45, 0.16, -0.85), m("beige"), r, bevel=0.03, rot_y=8)
    # Kiste als Tisch mit Dose und Topf
    box("Crate", (0.5, 0.42, 0.5), (-0.7, 0.21, -0.45), [m("woodl"), m("woodm")], r, bevel=0, tone=side_dark)
    for y in (0.12, 0.3):
        box("Deco_Slat", (0.52, 0.03, 0.52), (-0.7, y, -0.45), m("woodd"), r, bevel=0)
    cyl("Pot", 0.11, 0.12, (-0.62, 0.48, -0.4), m("iron"), r, verts=8)
    cyl("Can", 0.04, 0.1, (-0.85, 0.47, -0.55), m("steel"), r, verts=6)
    box("Deco_Book", (0.14, 0.03, 0.2), (-0.75, 0.435, -0.62), m("redc"), r, bevel=0, rot_y=20)
    # Kanister und Feuerholz an der Seite
    box("Jerry", (0.3, 0.38, 0.15), (-1.05, 0.19, 0.55), m("redc"), r, bevel=0, rot_y=-15)
    for i in range(3):
        cyl("Log", 0.06, 0.6, (-0.4 + i * 0.13, 0.06 + (0.1 if i == 1 else 0), 0.8 - (0.05 if i == 1 else 0)),
            [m("bark"), m("woodl")], r, verts=6, rot=(0, 0, 90), tone=lambda f: 1 if abs(f.normal.x) > 0.9 else 0)
    col("Pole", (0.3, 2.0, 0.3), (-1.4, 1.0, -1.0), r)
    col("Pole", (0.3, 2.0, 0.3), (1.4, 1.0, -1.0), r)


def Campfire(r):
    """Feuerstelle: Steinring, Asche, gekreuzte Scheite mit Glut und kleinen Flammen, zwei Hocker; Light-Empty."""
    rng = random.Random(4)
    stones = [m("conc"), m("conc_d"), m("conc_l")]
    for i in range(9):
        a = i * 2 * math.pi / 9 + rng.uniform(-0.1, 0.1)
        rad = rng.uniform(0.11, 0.15)
        cyl("Stone", rad, rng.uniform(0.13, 0.2), (math.cos(a) * 0.56, 0.07, math.sin(a) * 0.56), stones, r, verts=5,
            r2=rad * 0.7, rot=(rng.uniform(-10, 10), rng.uniform(0, 70), rng.uniform(-10, 10)),
            tone=lambda f: 2 if f.normal.y > 0.6 else (1 if f.index % 2 else 0))
    patch("Deco_Ash", 0.5, (0, 0.0, 0), m("ash"), r, n=8, seed=3, h=0.03)
    patch("Deco_Ash", 0.3, (0.05, 0.02, -0.05), m("ash_l"), r, n=6, seed=8, h=0.02)
    logs = [m("bark"), m("char")]
    for yaw in (10, 70, 130):
        g = grp("LogPivot", r, (0, 0.0, 0), rot_y=yaw)
        cyl("Log", 0.06, 0.78, (0, 0.13, 0), logs, g, verts=6, rot=(0, 0, 80),
            tone=lambda f: 1 if f.center.y > 0.15 or abs(f.normal.y) > 0.9 else 0)
    cyl("Deco_Embers", 0.22, 0.05, (0, 0.06, 0), glow("ember", "#FF8A3A"), r, verts=7)
    for x, z, h, k in ((0.0, 0.0, 0.27, "flame"), (0.09, 0.05, 0.18, "ember"), (-0.08, -0.04, 0.2, "flame")):
        cyl("Deco_Flame", 0.07, h, (x, 0.1 + h / 2, z), glow(k, "#FFC14A" if k == "flame" else "#FF8A3A"), r,
            verts=4, r2=0.0, rot_y=30)
    # Hocker (Baumstümpfe) mit heller Schnittfläche
    for x, z in ((-0.95, 0.2), (0.95, 0.15)):
        cyl("Stump", 0.2, 0.34, (x, 0.17, z), [m("bark"), m("woodl")], r, verts=7, bevel=0.015,
            tone=lambda f: 1 if f.normal.y > 0.6 else 0)
        cyl("Deco_Ring", 0.12, 0.01, (x, 0.345, z), m("woodm"), r, verts=7)
    # Feuerholz-Stapel und Blechtopf
    cyl("Pot", 0.1, 0.12, (0.62, 0.06, -0.45), m("iron"), r, verts=8)
    seg("Deco_Handle", (0.53, 0.13, -0.45), (0.71, 0.13, -0.45), 0.015, 0.015, m("steel"), r)
    for i, (x, z) in enumerate(((-0.62, -0.5), (-0.5, -0.56), (-0.56, -0.48))):
        cyl("Firewood", 0.05, 0.45, (x, 0.05 + (0.08 if i == 2 else 0), z), [m("bark"), m("woodl")], r, verts=5,
            rot=(0, 30, 90), tone=lambda f: 1 if abs(f.normal.x) > 0.8 else 0)
    bev.grp("Light", r, (0, 0.8, 0))


def _crate(g, tone_key="woodl"):
    """Holzkiste 0,8 m (Ursprung in der Mitte) mit Bändern, Eckleisten und Schablonen-Nummer."""
    box("Crate", (0.8, 0.8, 0.8), (0, 0, 0), [m(tone_key), m("woodm")], g, bevel=0.02, tone=side_dark)
    for y in (-0.22, 0.22):
        box("Deco_Band", (0.82, 0.07, 0.82), (0, y, 0), m("woodd"), g, bevel=0)
    for x in (-0.37, 0.37):
        box("Deco_Post", (0.07, 0.82, 0.07), (x, 0, 0.37), m("woodd"), g, bevel=0)
    box("Deco_Stencil", (0.3, 0.12, 0.01), (0, 0.0, 0.41), m("soot"), g, bevel=0)


def Crates_Stack(r):
    """Drei Holzkisten gestapelt, obere verdreht; Deckel und Brechstange am Boden, eine Plane halb darüber."""
    for x, k in ((-0.45, "woodl"), (0.45, "woodp")):
        _crate(grp("CratePivot", r, (x, 0.4, 0), rot_y=-3 if x < 0 else 4), k)
    _crate(grp("CratePivot", r, (0.0, 1.2, 0.05), rot_y=18), "woodl")
    # Plane über die rechte Kiste gehängt
    box("Deco_Cover", (0.5, 0.03, 0.84), (0.62, 0.815, 0.0), m("olive"), r, bevel=0, rot_y=4)
    box("Deco_Cover", (0.03, 0.55, 0.84), (0.865, 0.55, 0.02), m("olive_d"), r, bevel=0, rot_y=4)
    # Deckel am Boden (drei Bretter) mit Nägeln
    lid = grp("LidPivot", r, (0.9, 0.0, 0.5), rot_y=30)
    for i in range(3):
        box("Lid", (0.7, 0.04, 0.13), (0, 0.02, -0.15 + i * 0.15), [m("woodl"), m("woodm")][i % 2], lid, bevel=0)
    box("Lid", (0.08, 0.05, 0.42), (-0.25, 0.045, 0), m("woodd"), lid, bevel=0)
    seg("Crowbar", (0.55, 0.02, 0.62), (1.05, 0.04, 0.3), 0.035, 0.035, m("red_d"), r)
    # Stroh/Holzwolle ausgelaufen
    patch("Deco_Straw", 0.22, (-0.35, 0.0, 0.5), m("straw"), r, n=6, seed=2, h=0.03)
    col("Crates", (1.7, 1.6, 0.9), (0, 0.8, 0), r)


def _barrel(g, k, lying=False):
    tones = [m(k), m(k + "_d") if (k + "_d") in C else m("rust_d"), m("rust")]
    rng = random.Random(len(k) * 7 + (3 if lying else 0))
    cyl("Barrel", 0.3, 0.9, (0, 0, 0), tones, g, verts=10,
        tone=lambda f: 2 if (f.normal.y < 0.5 and rng.random() < 0.25) else (1 if f.normal.y > 0.5 else 0))
    for y in (-0.25, 0.25):
        cyl("Deco_Ring", 0.315, 0.05, (0, y, 0), m("iron"), g, verts=10, caps=False)
    cyl("Deco_Rim", 0.31, 0.03, (0, 0.445, 0), m("steel_d"), g, verts=10, caps=False)
    cyl("Deco_Bung", 0.04, 0.03, (0.15, 0.455, 0.08), m("steel"), g, verts=6)


def Barrels_Group(r):
    """Drei stehende Fässer (Rost, Blau, Grün) mit Ringen, eines liegt und leckt Öl."""
    for x, z, k, ry in ((-0.4, 0.0, "rust", 10), (0.4, 0.1, "blue", -20), (0.0, -0.55, "fgreen", 35)):
        _barrel(grp("BarrelPivot", r, (x, 0.45, z), rot_y=ry), k)
    _barrel(grp("BarrelPivot", r, (0.25, 0.3, 0.95), rot=(0, 25, 90)), "rust", lying=True)
    patch("Deco_Oil", 0.35, (0.55, 0.0, 1.05), m("oil"), r, n=7, seed=5, h=0.012)
    box("Deco_Label", (0.2, 0.25, 0.01), (0.4, 0.5, 0.405), m("yel"), r, bevel=0, rot_y=-20)
    box("Deco_Label", (0.18, 0.2, 0.01), (-0.4, 0.55, 0.302), m("white"), r, bevel=0, rot_y=10)
    col("Barrels", (1.4, 0.95, 1.7), (0, 0.48, 0.2), r)


def _jerry(g, k):
    """Kanister: Ursprung Bodenmitte, breit (x) und flach (z), X-Prägung, Dreifach-Griff, Tülle."""
    box("Can", (0.35, 0.42, 0.18), (0, 0.21, 0), [m(k), m("rust_d")], g, bevel=0.025,
        tone=lambda f: 1 if f.center.y < -0.16 and f.normal.y < 0.5 else 0)
    box("Deco_X", (0.32, 0.03, 0.012), (0, 0.21, 0.094), m("soot"), g, bevel=0, rot=(0, 0, 50))
    box("Deco_X", (0.32, 0.03, 0.012), (0, 0.21, 0.094), m("soot"), g, bevel=0, rot=(0, 0, -50))
    box("Handle", (0.2, 0.04, 0.05), (-0.04, 0.47, 0), m("iron"), g, bevel=0)
    for x in (-0.12, 0.04):
        box("Handle", (0.03, 0.06, 0.05), (x, 0.43, 0), m("iron"), g, bevel=0)
    cyl("Spout", 0.035, 0.07, (0.13, 0.45, 0), m("steel_d"), g, verts=6, rot=(0, 0, -25))


def JerryCans(r):
    """Kanister-Gruppe: drei stehen, einer liegt in seiner Lache."""
    for x, z, k, ry in ((-0.25, 0, "redc", 10), (0.15, 0.1, "olive", -20), (0.0, -0.2, "yel", 40)):
        _jerry(grp("CanPivot", r, (x, 0, z), rot_y=ry), k)
    g = grp("CanPivot", r, (0.42, 0.09, 0.22), rot=(90, 115, 0))
    _jerry(g, "redc")
    bev.settle(g)
    patch("Deco_Spill", 0.26, (0.45, 0.0, -0.05), m("oil"), r, n=7, seed=9, h=0.01)


def Mattress(r):
    """Durchgelegene Matratze: Mulde, Streifen, Knöpfe, Flecken, aufgerissene Ecke mit Federn, Kissen."""
    g = grp("Mat", r, (0, 0, 0), rot=(0, 20, 3))
    prof = [(-0.5, 0.0), (0.5, 0.0), (0.5, 0.2), (0.28, 0.175), (0.0, 0.16), (-0.28, 0.175), (-0.5, 0.2)]
    prism("Body", prof, 0.95, (0, 0, 0), [m("mattress"), m("mattress_d")], g, bevel=0.025,
          tone=lambda f: 0 if f.normal.y > 0.5 else 1)
    for z in (-0.4, 0.4):
        box("Deco_Stripe", (1.9, 0.012, 0.05), (0, 0.195, z), m("fblue"), g, bevel=0)
    box("Deco_Stripe", (1.9, 0.012, 0.05), (0, 0.162, 0.0), m("fblue"), g, bevel=0)
    for x in (-0.55, 0.0, 0.55):
        for z in (-0.22, 0.22):
            box("Deco_Button", (0.04, 0.012, 0.04), (x, 0.172, z), m("mattress_d"), g, bevel=0)
    patch("Deco_Stain", 0.22, (0.35, 0.155, 0.08), m("woodm"), g, n=6, seed=1, h=0.02)
    patch("Deco_Stain", 0.12, (-0.4, 0.165, -0.25), m("rust"), g, n=5, seed=6, h=0.02)
    # aufgerissene Ecke: Schaum und zwei Federn
    box("Deco_Foam", (0.3, 0.02, 0.25), (0.8, 0.2, 0.36), m("foam"), g, bevel=0)
    for x, z in ((0.85, 0.32), (0.72, 0.42)):
        cyl("Deco_Spring", 0.04, 0.08, (x, 0.24, z), m("steel"), g, verts=5, caps=False)
    box("Pillow", (0.5, 0.12, 0.35), (-0.65, 0.24, -0.15), [m("beige"), m("beige_d")], g, bevel=0.04, rot_y=10,
        taper=0.85, tone=side_dark)
    bev.settle(g)


def Couch_Outdoor(r):
    """Ausrangiertes Sofa: Polster eingesunken, Riss mit Füllung, ein Kissen liegt vorne im Dreck."""
    cb = [m("couch"), m("couch_d")]
    box("Base", (2.0, 0.28, 0.9), (0, 0.22, 0), cb, r, bevel=0.03, tone=side_dark)
    box("Back", (2.0, 0.6, 0.24), (0, 0.66, -0.33), cb, r, bevel=0.05, tone=side_dark, rot=(-6, 0, 0))
    for s in (-1, 1):
        box("Arm", (0.22, 0.5, 0.9), (s * 0.89, 0.5, 0.0), cb, r, bevel=0.06, tone=side_dark)
    # Sitzpolster: links eingesunken, rechts fehlt (liegt vorne)
    box("Seat", (0.78, 0.14, 0.68), (-0.4, 0.42, 0.07), [m("couch_l"), m("couch")], r, bevel=0.04, rot=(0, 0, 3),
        tone=side_dark)
    box("Deco_Springs", (0.74, 0.03, 0.6), (0.4, 0.37, 0.08), m("woodd"), r, bevel=0)
    for x in (0.2, 0.4, 0.6):
        cyl("Deco_Spring", 0.05, 0.06, (x, 0.41, 0.1), m("steel"), r, verts=5, caps=False)
    box("Cushion", (0.72, 0.14, 0.62), (0.9, 0.08, 0.95), [m("couch_l"), m("couch")], r, bevel=0.04, rot=(0, 25, 4),
        tone=side_dark)
    box("Deco_BackCushion", (0.8, 0.4, 0.14), (-0.4, 0.68, -0.18), [m("couch_l"), m("couch")], r, bevel=0.04,
        rot=(-12, 0, 0), tone=side_dark)
    # Riss mit Füllung, Flecken, ein Plaid über der Lehne
    box("Deco_Tear", (0.2, 0.16, 0.02), (-0.89, 0.55, 0.46), m("foam"), r, bevel=0)
    box("Deco_Stain", (0.4, 0.01, 0.3), (-0.5, 0.496, 0.12), m("woodm"), r, bevel=0, rot=(0, 15, 3))
    box("Deco_Blanket", (0.55, 0.04, 0.5), (0.45, 0.97, -0.3), m("fred"), r, bevel=0.01, rot=(-10, 6, 0))
    box("Deco_Blanket", (0.55, 0.45, 0.04), (0.45, 0.76, -0.47), m("red_d"), r, bevel=0, rot=(-6, 6, 0))
    for x in (-0.9, 0.9):
        for z in (-0.35, 0.35):
            box("Leg", (0.09, 0.08, 0.09), (x, 0.04, z), m("woodd"), r, bevel=0)
    patch("Deco_Weeds", 0.18, (-1.0, 0.0, 0.45), m("leafd"), r, n=6, seed=12, h=0.06)
    col("Couch", (2.0, 0.9, 0.9), (0, 0.45, 0), r)


def Fridge_Dumped(r):
    """Weggeworfener Kühlschrank: offen, Tür lehnt rechts daneben, Fächer mit Resten, Rost, Kühlschlange hinten."""
    wh = [m("beige"), m("beige_d")]
    box("Back", (0.7, 1.7, 0.07), (0, 0.85, -0.315), wh, r, bevel=0.02, tone=side_dark)
    for s in (-1, 1):
        box("Side", (0.07, 1.7, 0.7), (s * 0.315, 0.85, 0), wh, r, bevel=0.03, tone=side_dark)
    box("Top", (0.7, 0.08, 0.7), (0, 1.66, 0), [m("white"), m("beige_d")], r, bevel=0.03, tone=side_dark)
    box("Kick", (0.62, 0.14, 0.66), (0, 0.07, 0), m("grey"), r, bevel=0)
    box("Deco_Cavity", (0.56, 1.44, 0.02), (0, 0.88, -0.27), m("paper_d"), r, bevel=0)
    for y in (0.55, 0.95):
        box("Shelf", (0.56, 0.025, 0.5), (0, y, -0.02), m("steel"), r, bevel=0)
    box("Freezer", (0.56, 0.05, 0.56), (0, 1.3, 0), m("white"), r, bevel=0)
    box("Deco_Freezer", (0.56, 0.22, 0.02), (0, 1.45, 0.27), m("steel_d"), r, bevel=0)
    box("Deco_Jar", (0.1, 0.14, 0.1), (-0.15, 1.04, 0.0), m("lime"), r, bevel=0.01)
    box("Deco_Box", (0.2, 0.1, 0.16), (0.12, 0.62, -0.05), m("redc"), r, bevel=0.01)
    box("Deco_Mould", (0.3, 0.02, 0.25), (0.05, 0.16, -0.02), m("fgreen"), r, bevel=0)
    # Tür lehnt rechts schräg an der Seite
    door = grp("DoorPivot", r, (0.46, 0.0, 0.05), rot=(0, 0, 9))
    box("Deco_Door", (0.06, 1.45, 0.64), (0, 0.73, 0), [m("white"), m("beige_d")], door, bevel=0.02,
        tone=lambda f: 1 if f.normal.x < -0.5 else 0)
    box("Deco_Liner", (0.02, 1.2, 0.5), (-0.04, 0.75, 0), m("paper"), door, bevel=0)
    box("Deco_Handle", (0.03, 0.4, 0.04), (0.04, 1.0, 0.26), m("steel_d"), door, bevel=0)
    bev.settle(door)
    # Rost und Beulen
    box("Deco_Rust", (0.02, 0.35, 0.22), (-0.352, 0.25, 0.1), m("rust"), r, bevel=0)
    box("Deco_Rust", (0.3, 0.02, 0.2), (-0.12, 1.705, -0.1), m("rust_l"), r, bevel=0)
    box("Deco_Dent", (0.02, 0.18, 0.15), (-0.352, 1.2, -0.15), m("beige_d"), r, bevel=0)
    for y in (0.4, 0.7, 1.0):
        box("Deco_Coil", (0.5, 0.025, 0.02), (0, y, -0.36), m("iron"), r, bevel=0)
    col("Fridge", (0.7, 1.7, 0.7), (0, 0.85, 0), r)


def Trash_Burnt(r):
    """Abgebrannter Müllhaufen: Asche, verkohlte Tonne, Bretter, Säcke, Bettgestell, Dosen, letzte Glut."""
    cyl("Deco_Ash", 0.72, 0.03, (0, 0.015, 0), m("ash"), r, verts=9)
    patch("Deco_Ash", 0.35, (0.2, 0.02, -0.1), m("ash_l"), r, n=6, seed=22, h=0.02)
    g = grp("BarrelPivot", r, (-0.3, 0.3, 0.1), rot=(0, 20, 90))
    cyl("Barrel", 0.3, 0.9, (0, 0, 0), [m("char"), m("rust_d"), m("rust")], g, verts=10, caps=False,
        tone=lambda f: 0 if (f.index * 5) % 4 else 1 + f.index % 2)
    cyl("Deco_Bottom", 0.29, 0.02, (0, -0.44, 0), m("char"), g, verts=10)
    cyl("Deco_Inside", 0.28, 0.02, (0, 0.38, 0), m("soot"), g, verts=10)
    for y in (-0.25, 0.25):
        cyl("Deco_Ring", 0.31, 0.05, (0, y, 0), m("rust_d"), g, verts=10, caps=False)
    box("Plank", (0.1, 0.05, 1.0), (0.3, 0.15, -0.3), [m("char"), m("soot")], r, bevel=0.01, rot=(0, 35, 12),
        tone=lambda f: 1 if f.center.z > 0.3 else 0)
    box("Plank", (0.12, 0.05, 0.8), (0.1, 0.12, 0.4), [m("bark"), m("char")], r, bevel=0.01, rot=(0, -50, -8),
        tone=lambda f: 1 if f.center.z < -0.15 else 0)
    box("Plank", (0.1, 0.04, 0.6), (0.45, 0.05, 0.15), m("char"), r, bevel=0, rot=(0, 80, 0))
    for i, (x, z) in enumerate(((0.5, 0.25), (-0.15, -0.5))):
        blob("Bag", (0.24, 0.16, 0.22), (x, 0.13, z), [m("bag"), m("bag"), m("bag_l")], r, seed=40 + i, subdiv=1,
             jit=0.18, squash_below=-0.5)
    box("Deco_BagTie", (0.06, 0.08, 0.06), (0.52, 0.29, 0.25), m("bag_l"), r, bevel=0)
    cyl("Can", 0.04, 0.1, (0.6, 0.05, -0.4), m("steel"), r, verts=6, rot=(0, 0, 90))
    cyl("Can", 0.04, 0.1, (-0.62, 0.05, 0.55), m("rust"), r, verts=6, rot=(0, 30, 90))
    # Bettgestell: Rahmen mit Federstreben, schräg im Haufen
    f = grp("FramePivot", r, (0.05, 0.3, 0.2), rot=(0, 15, 18))
    for x in (-0.25, 0.25):
        box("Deco_Frame", (0.03, 0.03, 0.45), (x, 0, 0), m("iron"), f, bevel=0)
    for z in (-0.2, 0.0, 0.2):
        box("Deco_Frame", (0.5, 0.02, 0.02), (0, 0, z), m("rust_d"), f, bevel=0)
    # Glut
    for x, z in ((-0.05, -0.15), (0.2, 0.05), (-0.25, 0.35)):
        box("Deco_Glow", (0.1, 0.03, 0.08), (x, 0.04, z), glow("ember", "#FF8A3A"), r, bevel=0, rot_y=x * 200)


def Toys_Pile(r):
    """Spielzeughaufen: Ball, Eimer mit Schaufel, Spielzeugauto, Bauklötze, Teddy."""
    blob("Ball", (0.13, 0.13, 0.13), (0.35, 0.13, 0.2), [m("red_d"), m("fred"), m("white")], r, seed=3, subdiv=1,
         jit=0.03)
    cyl("Bucket", 0.1, 0.18, (-0.3, 0.09, 0.1), [m("blue"), m("blue_d")], r, verts=8, r2=0.13,
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    cyl("Deco_Sand", 0.115, 0.02, (-0.3, 0.17, 0.1), m("sand"), r, verts=8)
    seg("Deco_BucketHandle", (-0.42, 0.18, 0.1), (-0.3, 0.24, 0.1), 0.012, 0.012, m("yel"), r)
    seg("Spade", (-0.2, 0.02, 0.24), (-0.02, 0.03, 0.45), 0.03, 0.025, m("yel"), r)
    box("Spade", (0.09, 0.02, 0.11), (0.0, 0.015, 0.47), m("yel_d"), r, bevel=0, rot_y=40)
    # Spielzeugauto
    car = grp("CarPivot", r, (0.0, 0.0, -0.18), rot_y=40)
    box("ToyCar", (0.13, 0.06, 0.24), (0, 0.06, 0), [m("redc"), m("red_d")], car, bevel=0.015, tone=side_dark)
    box("ToyCar", (0.11, 0.05, 0.11), (0, 0.11, -0.02), m("glass"), car, bevel=0.01)
    for x in (-0.07, 0.07):
        for z in (-0.08, 0.08):
            cyl("Wheel", 0.03, 0.025, (x, 0.03, z), m("tire"), car, verts=6, rot=(0, 0, 90))
    # Bauklötze
    for name, k, c, ry in (("Block", "fyel", (-0.45, 0.06, -0.2), 20), ("Block", "lime", (-0.3, 0.06, -0.32), -10),
                           ("Block", "cyan", (-0.37, 0.18, -0.25), 35)):
        box(name, (0.12, 0.12, 0.12), c, m(k), r, bevel=0.01 if k == "cyan" else 0, rot_y=ry)
    # Teddy sitzt, Kopf geneigt
    t = grp("TeddyPivot", r, (0.2, 0.0, -0.25), rot_y=-25)
    fur = [m("woodm"), m("wood")]
    box("Teddy", (0.15, 0.13, 0.11), (0, 0.075, 0), fur, t, bevel=0.03, tone=top_light)
    box("Teddy", (0.12, 0.1, 0.1), (0.01, 0.19, 0.0), fur, t, bevel=0.03, rot=(0, 0, 10), tone=top_light)
    box("Deco_Snout", (0.05, 0.04, 0.03), (0.01, 0.18, 0.06), m("woodp"), t, bevel=0)
    for x in (-0.05, 0.06):
        cyl("Ear", 0.025, 0.02, (x, 0.245, 0), m("woodm"), t, verts=6, rot=(90, 0, 0))
        box("Leg", (0.05, 0.04, 0.09), (x, 0.02, 0.07), m("wood"), t, bevel=0)
    box("Deco_Patch", (0.05, 0.05, 0.01), (-0.03, 0.08, 0.057), m("fblue"), t, bevel=0)


# ================================================================ Garten

def _gnome(p, hat, coat, rod=False, hatless=False):
    """Gartenzwerg (Ursprung Bodenmitte, ca. 0,58 m): Stiefel, Mantel mit Gürtel, Bart, Zipfelmütze, Abplatzer."""
    for x in (-0.045, 0.045):
        box("Boot", (0.07, 0.05, 0.11), (x, 0.025, 0.02), m("soot"), p, bevel=0)
    cyl("Body", 0.105, 0.2, (0, 0.15, 0), [m(coat), m(coat + "_d") if (coat + "_d") in C else m("iron")], p, verts=8,
        r2=0.08, tone=lambda f: 1 if f.normal.y < -0.5 else 0)
    cyl("Deco_Belt", 0.098, 0.03, (0, 0.14, 0), m("woodd"), p, verts=8, caps=False)
    box("Deco_Buckle", (0.035, 0.03, 0.01), (0, 0.14, 0.1), m("yel"), p, bevel=0)
    for s in (-1, 1):
        seg("Arm", (s * 0.085, 0.23, 0), (s * 0.095, 0.15, 0.06), 0.045, 0.045, m(coat), p)
        box("Hand", (0.04, 0.04, 0.04), (s * 0.095, 0.135, 0.075), m("skin"), p, bevel=0)
    blob("Head", (0.07, 0.065, 0.065), (0, 0.31, 0), [m("skin_d"), m("skin"), m("skin")], p, seed=5, subdiv=1, jit=0.04)
    box("Nose", (0.035, 0.035, 0.03), (0, 0.305, 0.065), m("nose"), p, bevel=0)
    for x in (-0.026, 0.026):
        box("Deco_Eye", (0.018, 0.018, 0.01), (x, 0.33, 0.062), m("soot"), p, bevel=0)
    cyl("Beard", 0.065, 0.13, (0, 0.235, 0.04), m("white"), p, verts=6, r2=0.015, rot=(165, 0, 0))
    if not hatless:
        cyl("Hat", 0.078, 0.13, (0, 0.41, -0.005), [m(hat), m(hat + "_d") if (hat + "_d") in C else m("iron")], p,
            verts=8, r2=0.045, tone=lambda f: 1 if f.normal.x > 0.3 else 0)
        cyl("Hat", 0.046, 0.12, (0, 0.52, -0.035), m(hat), p, verts=8, r2=0.0, rot=(-28, 0, 0))
        box("Deco_Chip", (0.03, 0.03, 0.01), (0.03, 0.42, 0.07), m("conc_l"), p, bevel=0, rot_y=20)
    if rod:
        seg("Rod", (0.1, 0.13, 0.08), (0.27, 0.5, 0.22), 0.015, 0.015, m("wood"), p)
        seg("Deco_Line", (0.27, 0.5, 0.22), (0.29, 0.06, 0.24), 0.005, 0.005, m("white"), p)


def Gnome_Green(r):
    """Gartenzwerg mit grüner Mütze, Angel und Fliegenpilz, Mütze verblasst und abgeplatzt."""
    _gnome(r, "leaf", "blue", rod=True)
    cyl("Stem", 0.035, 0.12, (-0.22, 0.06, 0.05), m("white"), r, verts=6)
    cyl("Cap", 0.1, 0.06, (-0.22, 0.14, 0.05), [m("fred"), m("red_d")], r, verts=7, r2=0.035,
        tone=lambda f: 1 if f.normal.y < -0.3 else 0)
    for x, z in ((-0.26, 0.08), (-0.19, 0.02), (-0.2, 0.11)):
        box("Deco_Dot", (0.022, 0.012, 0.022), (x, 0.162, z), m("white"), r, bevel=0)
    patch("Deco_Moss", 0.07, (0.1, 0.0, 0.02), m("leafd"), r, n=5, seed=3, h=0.02)


def Gnome_Fallen(r):
    """Umgekippter Zwerg, Mütze abgebrochen daneben, Scherben."""
    g = grp("Gnome", r, (0, 0, 0), rot=(88, 30, 0))
    _gnome(g, "fred", "fblue", hatless=True)
    box("Deco_Break", (0.07, 0.015, 0.07), (0, 0.37, 0), m("conc_l"), g, bevel=0)
    bev.settle(g)
    h = grp("HatPivot", r, (0.3, 0.075, 0.3), rot=(0, 0, 80))
    cyl("Hat", 0.078, 0.13, (0, 0, 0), [m("fred"), m("red_d")], h, verts=8, r2=0.045,
        tone=lambda f: 1 if f.normal.x > 0.3 else 0)
    cyl("Hat", 0.046, 0.12, (0, 0.11, -0.03), m("fred"), h, verts=8, r2=0.0, rot=(-28, 0, 0))
    cyl("Deco_BreakHat", 0.076, 0.012, (0, -0.066, 0), m("conc_l"), h, verts=8)
    for x, z, ry in ((0.12, 0.05, 20), (0.3, -0.08, 70), (-0.12, 0.12, 40)):
        box("Deco_Shard", (0.04, 0.015, 0.03), (x, 0.008, z), m("fred" if x > 0.2 else "blue"), r, bevel=0, rot_y=ry)


def BirdFeeder(r):
    """Vogelhaus auf Pfahl: Satteldach mit Moos, Einflugloch, Sitzstange, Körner, ein Spatz auf dem Brett."""
    box("Pole", (0.07, 1.56, 0.07), (0, 0.78, 0), [m("wood"), m("woodd")], r, bevel=0.012,
        tone=lambda f: 1 if f.center.y < -0.6 else 0)
    for s in (-1, 1):
        seg("Brace", (0, 1.3, s * 0.035), (0, 1.56, s * 0.15), 0.035, 0.035, m("woodm"), r)
    box("Tray", (0.4, 0.035, 0.4), (0, 1.575, 0), [m("woodl"), m("woodm")], r, bevel=0.01, tone=side_dark)
    for s in (-1, 1):
        box("Rim", (0.4, 0.035, 0.025), (0, 1.605, s * 0.188), m("woodm"), r, bevel=0)
        box("Rim", (0.025, 0.035, 0.35), (s * 0.188, 1.605, 0), m("woodm"), r, bevel=0)
    box("Hut", (0.26, 0.24, 0.24), (0, 1.71, -0.03), [m("woodl"), m("woodp")], r, bevel=0.015,
        tone=lambda f: 1 if f.normal.z > 0.5 else 0)
    cyl("Deco_Hole", 0.04, 0.01, (0, 1.74, 0.095), m("soot"), r, verts=6, rot=(90, 0, 0))
    seg("Perch", (0, 1.66, 0.09), (0, 1.66, 0.16), 0.015, 0.015, m("woodd"), r)
    rf = [m("redc"), m("red_d")]
    prism("Roof", [(-0.2, 0.0), (0.2, 0.0), (0.0, 0.14)], 0.2, (0, 1.83, -0.03), rf, r, bevel=0.01, rot_y=90,
          tone=lambda f: 1 if f.normal.x < -0.3 else 0)
    box("Deco_RoofMoss", (0.12, 0.02, 0.14), (0.07, 1.9, -0.1), m("leafd"), r, bevel=0, rot=(0, 0, -35))
    patch("Deco_Seed", 0.08, (-0.1, 1.59, 0.1), m("straw"), r, n=5, seed=2, h=0.015)
    # Spatz
    b = grp("BirdPivot", r, (0.11, 1.593, 0.1), rot_y=-35)
    blob("Bird", (0.035, 0.03, 0.05), (0, 0.035, 0), [m("woodm"), m("woodm"), m("wood")], b, seed=3, subdiv=1, jit=0.05)
    blob("Bird", (0.022, 0.022, 0.022), (0, 0.068, 0.04), [m("woodd"), m("woodm"), m("woodm")], b, seed=4, subdiv=1,
         jit=0.03)
    box("Deco_Beak", (0.01, 0.01, 0.02), (0, 0.066, 0.065), m("yel_d"), b, bevel=0)
    box("Deco_Tail", (0.02, 0.008, 0.05), (0, 0.045, -0.06), m("woodd"), b, bevel=0, rot=(20, 0, 0))
    box("Stake", (0.14, 0.04, 0.14), (0, 0.02, 0), m("conc_d"), r, bevel=0)


def Scarecrow(r):
    """Vogelscheuche: Sackkopf mit Stichen, Flanellhemd mit Flicken, Jeans, Strohbüschel, Hut mit Loch."""
    seg("Post", (0, 0, 0), (0, 1.78, 0), 0.08, 0.08, m("woodm"), r, bevel=0.012)
    seg("Arms", (-0.72, 1.36, -0.04), (0.72, 1.36, -0.04), 0.06, 0.06, m("wood"), r)
    shirt = [m("fred"), m("red_d")]
    box("Torso", (0.42, 0.56, 0.24), (0, 1.12, 0), shirt, r, bevel=0.03, taper=1.12,
        tone=lambda f: 1 if abs(f.normal.x) > 0.5 else 0)
    for y in (1.02, 1.22):
        box("Deco_Plaid", (0.44, 0.04, 0.26), (0, y, 0), m("woodd"), r, bevel=0)
    box("Deco_Plaid", (0.04, 0.5, 0.26), (0.1, 1.12, 0), m("red_d"), r, bevel=0)
    box("Deco_Patch", (0.12, 0.12, 0.01), (-0.1, 1.2, 0.125), m("denim"), r, bevel=0, rot=(0, 0, 10))
    for s in (-1, 1):
        box("Sleeve", (0.38, 0.2, 0.18), (s * 0.4, 1.33, 0), shirt, r, bevel=0.025, rot=(0, 0, -s * 6),
            tone=lambda f: 1 if f.normal.y < -0.5 else 0)
        cyl("Deco_Straw", 0.08, 0.2, (s * 0.67, 1.3, 0), [m("straw"), m("straw_d")], r, verts=5, r2=0.02,
            rot=(0, 0, s * 105), tone=lambda f: f.index % 2)
    # Hose hängt unter dem Hemd
    for s in (-1, 1):
        box("Pants", (0.17, 0.42, 0.16), (s * 0.1, 0.66, 0), [m("denim"), m("blue_d")], r, bevel=0.02, rot=(0, 0, s * 4),
            tone=lambda f: 1 if f.center.y < -0.12 else 0)
        cyl("Deco_Straw", 0.06, 0.16, (s * 0.12, 0.4, 0), m("straw"), r, verts=5, r2=0.015, rot=(180, 0, s * 10))
    box("Deco_Rope", (0.44, 0.04, 0.26), (0, 0.86, 0), m("rope"), r, bevel=0)
    # Kopf: Sack mit Schnurbund, Stichgesicht
    blob("Head", (0.16, 0.16, 0.14), (0, 1.63, 0), [m("sacking"), m("sacking"), m("straw_l")], r, seed=7, subdiv=1,
         jit=0.08)
    box("Deco_Neck", (0.16, 0.05, 0.14), (0, 1.47, 0), m("rope"), r, bevel=0)
    for x in (-0.06, 0.06):
        box("Deco_Eye", (0.05, 0.05, 0.02), (x, 1.67, 0.135), m("soot"), r, bevel=0, rot=(0, 0, 45))
    box("Deco_Mouth", (0.16, 0.025, 0.02), (0, 1.57, 0.13), m("soot"), r, bevel=0, rot=(0, 0, -5))
    for x in (-0.05, 0.0, 0.05):
        box("Deco_Stitch", (0.012, 0.06, 0.02), (x, 1.57, 0.135), m("soot"), r, bevel=0)
    cyl("Hat", 0.3, 0.035, (0, 1.79, 0), [m("straw_d"), m("straw")], r, verts=8, rot=(4, 0, -6),
        tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    cyl("Hat", 0.14, 0.18, (0.0, 1.89, 0.0), m("straw_d"), r, verts=8, r2=0.11, rot=(4, 0, -6))
    box("Deco_HatBand", (0.24, 0.035, 0.24), (0.0, 1.835, 0), m("redc"), r, bevel=0, rot=(4, 45, -6))
    box("Deco_HatHole", (0.08, 0.01, 0.06), (0.15, 1.81, 0.1), m("soot"), r, bevel=0, rot=(4, 0, -6))
    box("Deco_Straw", (0.3, 0.04, 0.05), (-0.18, 1.79, 0.14), m("straw_l"), r, bevel=0, rot=(0, 0, 20))


def _cloth(pivot, kind, k, as_mesh_name=None):
    """Ein Wäschestück unter einem Pivot an der Leine (Ursprung = Leinenpunkt, hängt nach -y).
    as_mesh_name: das erste Teil bekommt diesen Namen und wird selbst zum Pivot (Clothesline, alte Konvention)."""
    tones = [m(k), m(k + "_d")] if (k + "_d") in C else [m(k)]
    shade = lambda f: 1 if f.center.y < -0.3 else 0   # unterer Rand dunkler (nass/schmutzig)

    def sheet(w, h, name):
        prof = [(-0.01, 0.0), (0.01, 0.0), (0.035, -h * 0.5), (0.012, -h), (-0.012, -h), (0.012, -h * 0.5)]
        return prism(name, prof, w / 2, (0, 0, 0), tones, pivot, tone=shade)
    if kind == "sheet":
        o = sheet(0.7, 0.8, as_mesh_name or "Cloth")
        p = o if as_mesh_name else pivot
        box("Deco_Hem", (0.7, 0.05, 0.03), (0, -0.76, 0.012), m("white"), p, bevel=0)
    elif kind == "towel":
        o = sheet(0.42, 0.62, as_mesh_name or "Cloth")
        p = o if as_mesh_name else pivot
        for y in (-0.12, -0.5):
            box("Deco_Stripe", (0.42, 0.05, 0.03), (0, y, 0.01), m("white"), p, bevel=0)
    elif kind == "shirt":
        o = sheet(0.4, 0.52, as_mesh_name or "Cloth")
        p = o if as_mesh_name else pivot
        for s in (-1, 1):
            box("Sleeve", (0.22, 0.17, 0.02), (s * 0.27, -0.11, 0), m(k), p, bevel=0, rot=(0, 0, s * 28))
        box("Deco_Collar", (0.16, 0.06, 0.03), (0, -0.03, 0.01), m("white") if k != "white" else m("beige_d"), p,
            bevel=0)
        box("Deco_Pocket", (0.08, 0.08, 0.03), (0.1, -0.17, 0.01), tones[-1], p, bevel=0)
    else:  # pants
        o = prism(as_mesh_name or "Cloth", [(-0.01, 0.0), (0.01, 0.0), (0.01, -0.12), (-0.01, -0.12)], 0.19, (0, 0, 0),
                  tones[0], pivot)
        p = o if as_mesh_name else pivot
        oy = 0.0
        for s in (-1, 1):
            box("Leg", (0.17, 0.6, 0.02), (s * 0.1, -0.42 + oy, 0), tones, p, bevel=0, rot=(0, 0, s * 3), tone=shade)
        box("Deco_Knee", (0.09, 0.08, 0.03), (0.1, -0.45 + oy, 0.01), m("beige"), p, bevel=0)
        return o
    for x in (-0.15, 0.15):
        box("Peg", (0.025, 0.07, 0.03), (x, -0.01, 0.0), m("woodl"), p, bevel=0)
    return o


def _line_y(x, span=1.9, top=1.8, sag=0.08):
    return top - sag * (1 - (x / span) ** 2)


def _posts(r, span=1.9, h=1.9, bevel=0.012):
    wd = [m("wood"), m("woodd")]
    for s in (-1, 1):
        box("Post", (0.08, h, 0.08), (s * span, h / 2, 0), wd, r, bevel=bevel,
            tone=lambda f: 1 if f.center.y < -h / 2 + 0.25 else 0)
        seg("Brace", (s * (span - 0.03), 1.0, 0), (s * (span - 0.4), 0.0, 0), 0.05, 0.05, m("woodm"), r)
        box("Deco_Hook", (0.06, 0.03, 0.06), (s * (span - 0.05), 1.8, 0), m("iron"), r, bevel=0)


def _line(r, span=1.9, top=1.8, sag=0.08, n=4):
    xs = [-span + 2 * span * i / n for i in range(n + 1)]
    for a, b in zip(xs, xs[1:]):
        seg("Line", (a, _line_y(a, span, top, sag), 0), (b, _line_y(b, span, top, sag), 0), 0.018, 0.018, m("white"), r)


def Clothesline_Colorful(r):
    """Bunte Wäscheleine: Leine hängt durch, sechs Teile an Pivots Anim_Cloth0..5 (schwingen um x), Klammern."""
    _posts(r, bevel=0)
    _line(r)
    items = ((-1.5, "fred", "shirt"), (-0.8, "cyan", "sheet"), (-0.1, "fyel", "pants"), (0.52, "lime", "shirt"),
             (1.15, "pink", "towel"), (1.65, "purple", "shirt"))
    for i, (x, k, kind) in enumerate(items):
        p = grp(f"Anim_Cloth{i}", r, (x, _line_y(x), 0))
        _cloth(p, kind, k)
    box("Deco_PegBag", (0.14, 0.16, 0.06), (-1.78, 1.6, 0.0), m("blue"), r, bevel=0)


def StringLights(r):
    """Lichterkette zwischen zwei Masten mit Kappe und Abspannung; 7 Birnen in Fassungen (eine kaputt). Light mittig."""
    wd = [m("wood"), m("woodd")]
    for s in (-1, 1):
        box("Post", (0.09, 2.6, 0.09), (s * 2.0, 1.3, 0), wd, r, bevel=0.015,
            tone=lambda f: 1 if f.center.y < -1.0 else 0)
        box("Deco_Cap", (0.12, 0.04, 0.12), (s * 2.0, 2.62, 0), m("iron"), r, bevel=0)
        seg("Guy", (s * 2.0, 2.3, 0), (s * 2.03, 0.0, 0.06), 0.012, 0.012, m("iron"), r)
        box("Footing", (0.16, 0.1, 0.14), (s * 2.0, 0.05, 0), m("conc"), r, bevel=0.01)
    pts = [(-2.0 + i * 0.5, 2.55 - 0.45 * math.sin(math.pi * i / 8), 0) for i in range(9)]
    cols = ("#F2C94C", "#E0603A", "#6EC1D6", "#B6E04A")
    for i in range(8):
        seg("Wire", pts[i], pts[i + 1], 0.015, 0.015, m("iron"), r)
    for i in range(1, 8):
        x, y, z = pts[i]
        box("Deco_Socket", (0.06, 0.06, 0.06), (x, y - 0.04, z), m("iron"), r, bevel=0)
        bulb = M_bulb(i, cols) if i != 5 else m("glass")
        cyl("Bulb", 0.065, 0.13, (x, y - 0.135, z), bulb, r, verts=6, r2=0.03, rot=(180, 0, 0))
    bev.grp("Light", r, (0, 2.0, 0.2))


def M_bulb(i, cols):
    return glow("bulb%d" % (i % 4), cols[i % 4])


# ================================================================ Wand-Decals und Bretter

TAG_MX = 0.19


def Graffiti_Tag(r):
    """Flaches Wand-Decal (2,0 x 1,2 m, Vorderseite +z): Bubble-Letters mit Outline, Glanzlichter, Krone, Tropfen."""
    out, fill, hi = m("soot"), m("magenta"), m("white")
    # Buchstaben als Strich-Gerüst: (p0, p1); jeder Strich als Outline (z 0) + Füllung (z 0.012)
    sl = 0.12
    letters = []
    for i, x0 in enumerate((-0.72, -0.28, 0.16, 0.58)):
        b, t = 0.42 + (i % 2) * 0.05, 1.0 - (i % 2) * 0.04
        if i == 0:    # D
            letters += [((x0, b), (x0 + sl, t)), ((x0 + sl, t), (x0 + 0.3, t - 0.12)), ((x0 + 0.3, t - 0.12), (x0 + 0.25, b + 0.08)),
                        ((x0 + 0.25, b + 0.08), (x0, b))]
        elif i == 1:  # U
            letters += [((x0, b + 0.1), (x0 + sl, t)), ((x0 + 0.28, b + 0.1), (x0 + 0.28 + sl, t)), ((x0, b + 0.1), (x0 + 0.28, b + 0.1))]
        elif i == 2:  # S
            letters += [((x0 + 0.32, t), (x0 + 0.04, t - 0.06)), ((x0 + 0.04, t - 0.06), (x0 + 0.25, b + 0.25)),
                        ((x0 + 0.25, b + 0.25), (x0 - 0.02, b))]
        else:         # T
            letters += [((x0 - 0.02, t), (x0 + 0.38, t + 0.02)), ((x0 + 0.12, b), (x0 + 0.12 + sl, t))]
    for p0, p1 in letters:
        stroke(r, "Deco_Paint", p0, p1, 0.2, out, z=0.0, t=0.015, mirror=TAG_MX)
    for p0, p1 in letters:
        stroke(r, "Deco_Paint", p0, p1, 0.12, fill, z=0.012, t=0.015, mirror=TAG_MX)
    for (p0, p1) in letters[::3]:
        stroke(r, "Deco_Shine", (p0[0] + 0.02, p0[1] + 0.03), ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2 + 0.03), 0.025, hi,
               z=0.024, t=0.012, mirror=TAG_MX)
    # Unterstrich-Swoosh, Krone, Stern
    stroke(r, "Deco_Paint", (-0.82, 0.32), (0.3, 0.27), 0.07, m("cyan"), z=0.008, t=0.015, mirror=TAG_MX)
    stroke(r, "Deco_Paint", (0.3, 0.27), (0.98, 0.4), 0.07, m("cyan"), z=0.008, t=0.015, mirror=TAG_MX)
    stroke(r, "Deco_Paint", (0.82, 0.38), (0.98, 0.4), 0.12, m("cyan"), z=0.01, t=0.015, mirror=TAG_MX)
    for a, b in (((-0.62, 1.07), (-0.55, 1.2)), ((-0.55, 1.2), (-0.48, 1.1)), ((-0.48, 1.1), (-0.4, 1.21)),
                 ((-0.4, 1.21), (-0.33, 1.07))):
        stroke(r, "Deco_Crown", a, b, 0.035, m("yel"), z=0.008, t=0.015, mirror=TAG_MX)
    for ang in (0, 60, 120):
        box("Deco_Star", (0.26, 0.05, 0.015), (TAG_MX - 0.88, 0.98, 0.008), m("yel"), r, bevel=0, rot=(0, 0, ang))
    # Tropfen
    for x, top, ln, k in ((-0.66, 0.42, 0.3, "magenta"), (-0.18, 0.5, 0.2, "magenta"), (0.35, 0.28, 0.16, "cyan"),
                          (0.72, 0.4, 0.26, "magenta")):
        box("Deco_Drip", (0.035, ln, 0.015), (TAG_MX - x, top - ln / 2, 0.01), m(k), r, bevel=0)
        box("Deco_Drip", (0.05, 0.04, 0.015), (TAG_MX - x, top - ln, 0.01), m(k), r, bevel=0)


def Graffiti_Face(r):
    """Schablonen-Gesicht (1,2 x 1,4 m): runder Kopf, X-Augen, Zahngrinsen, rote Krone, Tropfen."""
    cyl("Deco_Paint", 0.56, 0.015, (0, 0.74, 0.0), m("soot"), r, verts=8, rot=(90, 0, 0))
    cyl("Deco_Paint", 0.49, 0.015, (0, 0.74, 0.008), m("ash"), r, verts=8, rot=(90, 0, 0))
    for x in (-0.19, 0.19):
        for ang in (45, -45):
            box("Deco_Eye", (0.24, 0.06, 0.015), (x, 0.87, 0.016), m("white"), r, bevel=0, rot=(0, 0, ang))
    box("Deco_Mouth", (0.5, 0.16, 0.015), (0, 0.5, 0.016), m("white"), r, bevel=0, rot=(0, 0, -4))
    for x in (-0.15, -0.05, 0.05, 0.15):
        box("Deco_Teeth", (0.02, 0.16, 0.015), (x, 0.5 - x * 0.07, 0.024), m("soot"), r, bevel=0, rot=(0, 0, -4))
    box("Deco_Nose", (0.1, 0.12, 0.015), (0, 0.68, 0.016), m("redc"), r, bevel=0, rot=(0, 0, 45))
    # Krone
    pts = ((-0.5, 1.2), (-0.38, 1.4), (-0.19, 1.24), (0.0, 1.4), (0.19, 1.24), (0.38, 1.4), (0.5, 1.2))
    for a, b in zip(pts, pts[1:]):
        stroke(r, "Deco_Crown", a, b, 0.06, m("redc"), z=0.004, t=0.015)
    stroke(r, "Deco_Crown", (-0.52, 1.2), (0.52, 1.2), 0.07, m("redc"), z=0.004, t=0.015)
    for x, ln in ((-0.3, 0.2), (0.1, 0.32), (0.34, 0.14)):
        box("Deco_Drip", (0.03, ln, 0.015), (x, 0.3 - ln / 2 + 0.02, 0.0), m("soot"), r, bevel=0)
    for x, ln in ((-0.22, 0.12), (0.28, 0.1)):
        box("Deco_Drip", (0.025, ln, 0.015), (x, 1.17 - ln / 2, 0.004), m("redc"), r, bevel=0)


def Graffiti_Poster(r):
    """Altes Plakat (1,0 x 1,4 m): Titelband, Bildfeld mit Silhouette, Textzeilen, Klebeband, Ecke abgerissen,
    darunter ein älteres Plakat."""
    box("Deco_Poster", (0.86, 1.1, 0.01), (0.1, 0.88, -0.004), m("yel_d"), r, bevel=0, rot=(0, 0, -4))
    pp = [m("paper"), m("paper_d")]
    box("Deco_Poster", (0.88, 1.28, 0.012), (0, 0.8, 0.006), pp, r, bevel=0, tone=lambda f: 1 if f.center.y < -0.4 else 0)
    box("Deco_Title", (0.76, 0.16, 0.01), (0, 1.3, 0.014), m("redc"), r, bevel=0)
    box("Deco_Image", (0.66, 0.52, 0.01), (-0.03, 0.92, 0.014), m("blue"), r, bevel=0)
    # Silhouette: Kopf und Schultern
    cyl("Deco_Figure", 0.08, 0.01, (-0.03, 1.02, 0.02), m("soot"), r, verts=6, rot=(90, 0, 0))
    box("Deco_Figure", (0.3, 0.2, 0.01), (-0.03, 0.78, 0.02), m("soot"), r, bevel=0, taper=0.6)
    for i, w in enumerate((0.6, 0.5, 0.56, 0.3)):
        box("Deco_Text", (w, 0.035, 0.01), (-0.06 + (0.6 - w) / 2 * -1, 0.56 - i * 0.075, 0.014), m("grey"), r, bevel=0)
    # abgerissene Ecke oben rechts, rollt sich leicht ab
    prism("Deco_Tear", [(0.0, 0.0), (0.03, 0.0), (0.03, 0.34), (0.0, 0.3)], 0.13, (0.33, 1.2, 0.012), m("paper_d"), r)
    box("Deco_TearHole", (0.24, 0.22, 0.01), (0.33, 1.34, 0.016), m("conc_d"), r, bevel=0, rot=(0, 0, 25))
    for x, y, ang in ((-0.42, 1.44, 30), (0.42, 0.22, 25), (-0.42, 0.21, -30)):
        box("Deco_Tape", (0.2, 0.07, 0.01), (x, y, 0.02), m("beige"), r, bevel=0, rot=(0, 0, ang))
    box("Deco_Stain", (0.3, 0.2, 0.01), (0.2, 0.3, 0.016), m("paper_d"), r, bevel=0, rot=(0, 0, 10))


def Board_Graffiti(r):
    """Bretterwand auf zwei Pfosten: sechs Latten (eine kürzer, eine fehlt halb), Querriegel, Nägel, Farbe."""
    for x in (-0.9, 0.9):
        box("Post", (0.1, 1.9, 0.1), (x, 0.95, -0.12), [m("woodd"), m("bark_d")], r, bevel=0.015,
            tone=lambda f: 1 if f.center.y < -0.7 else 0)
    for y in (0.55, 1.6):
        box("Rail", (2.0, 0.1, 0.05), (0, y, -0.05), m("woodm"), r, bevel=0.01)
    tones = [m("woodl"), m("woodp"), m("wood"), m("woodl"), m("woodp"), m("woodl")]
    for i in range(6):
        x = -0.92 + i * 0.368
        top = 1.85 - (0.25 if i == 4 else 0) - (0.06 if i % 2 else 0)
        bot = 0.35 + (0.15 if i == 1 else 0)
        box("Board", (0.35, top - bot, 0.035), (x, (top + bot) / 2, 0), [tones[i], m("woodm")], r, bevel=0,
            rot=(0, 0, 2 if i == 1 else 0), tone=lambda f: 1 if f.center.y < -0.55 else 0)
        for y in (0.55, 1.6):
            if bot < y < top:
                box("Deco_Nail", (0.025, 0.025, 0.01), (x, y, 0.022), m("iron"), r, bevel=0)
    # Farbe
    stroke(r, "Deco_Paint", (-0.85, 1.25), (0.75, 1.42), 0.26, m("lime"), z=0.028, t=0.012)
    stroke(r, "Deco_Paint", (-0.3, 0.92), (0.8, 1.06), 0.09, m("magenta"), z=0.028, t=0.012)
    stroke(r, "Deco_Paint", (-0.7, 0.55), (-0.4, 0.95), 0.18, m("cyan"), z=0.028, t=0.012)
    stroke(r, "Deco_Paint", (-0.4, 0.95), (-0.15, 0.6), 0.18, m("cyan"), z=0.03, t=0.012)
    for x, ln in ((-0.5, 0.25), (0.3, 0.18), (0.6, 0.3)):
        box("Deco_Drip", (0.03, ln, 0.01), (x, 1.2 - ln / 2, 0.03), m("lime"), r, bevel=0)
    box("Deco_Stencil", (0.3, 0.1, 0.01), (0.6, 0.6, 0.026), m("soot"), r, bevel=0)
    col("Board", (2.2, 1.9, 0.2), (0, 0.95, -0.05), r)


# ================================================================ Spielplatz

def _swing_frame(r, half_x, half_z, top, bar_len, ft=True):
    red = [m("red"), m("red_d")]
    for x in (-half_x, half_x):
        for z in (-half_z, half_z):
            seg("Leg", (x, 0, z), (x, top, 0), 0.1, 0.1, red[0], r, bevel=0.015)
            if ft:
                box("Footing", (0.2, 0.08, 0.2), (x, 0.04, z), m("conc"), r, bevel=0)
        seg("Brace", (x, 0.9, -half_z * 0.62), (x, 0.9, half_z * 0.62), 0.06, 0.06, red[1], r)
    cyl("Bar", 0.065, bar_len, (0, top, 0), red, r, verts=8, rot=(0, 0, 90),
        tone=lambda f: 1 if f.normal.y < -0.3 else 0)
    for x in (-half_x, half_x):
        box("Deco_Clamp", (0.16, 0.16, 0.16), (x, top, 0), m("iron"), r, bevel=0)
    box("Deco_Chip", (0.3, 0.02, 0.1), (-0.95, top + 0.06, 0.0), m("rust"), r, bevel=0)
    box("Deco_Chip", (0.04, 0.3, 0.06), (half_x + 0.05, top * 0.45, half_z * 0.55), m("rust"), r, bevel=0)


def _seat(p, length, k):
    """Kette (zwei Stränge mit Haken) und gebogener Gummisitz unter einem Pivot (hängt nach -y)."""
    for s in (-0.22, 0.22):
        box("Hook", (0.05, 0.08, 0.05), (s, -0.02, 0), m("iron"), p, bevel=0)
        box("Chain", (0.025, length - 0.08, 0.025), (s, -length / 2, 0), m("steel"), p, bevel=0)
        box("Chain", (0.035, length * 0.4, 0.012), (s, -length * 0.55, 0), m("steel_d"), p, bevel=0)
    prof = [(-0.13, 0.04), (-0.06, 0.0), (0.06, 0.0), (0.13, 0.04), (0.13, 0.07), (0.06, 0.035), (-0.06, 0.035),
            (-0.13, 0.07)]
    prism("Seat", prof, 0.28, (0, -length - 0.05, 0), [m(k), m("tire")], p, tone=lambda f: 1 if f.normal.y < -0.3 else 0)


def Swing_Fixed(r):
    """Doppelschaukel: A-Gestell, Fundamente, Querstreben, Klammern; Sitze an Anim_SwingSeat0/1 (Pivot an der Stange)."""
    top = 2.4
    _swing_frame(r, 1.6, 0.8, top, 3.5)
    for i, x in enumerate((-0.6, 0.6)):
        p = grp(f"Anim_SwingSeat{i}", r, (x, top - 0.06, 0))
        _seat(p, 1.72, "blue" if i == 0 else "yel")
    col("Frame", (0.3, 2.4, 1.8), (-1.6, 1.2, 0), r)
    col("Frame", (0.3, 2.4, 1.8), (1.6, 1.2, 0), r)


def Seesaw_Fixed(r):
    """Wippe: Bock mit Lagerbuchse, Reifenstopper halb eingegraben; Anim_SeesawBoard mit Brett, Griffen, Sitzpolstern."""
    red = [m("red"), m("red_d")]
    for z in (-0.4, 0.4):
        box("Foot", (0.7, 0.1, 0.12), (0, 0.05, z), red, r, bevel=0.015, tone=side_dark)
    for x in (-0.25, 0.25):
        seg("Support", (x, 0.05, -0.36), (x, 0.47, 0), 0.07, 0.07, red[0], r)
        seg("Support", (x, 0.05, 0.36), (x, 0.47, 0), 0.07, 0.07, red[1], r)
    cyl("Deco_Bush", 0.07, 0.56, (0, 0.52, 0), m("iron"), r, verts=8, rot=(0, 0, 90))
    for z in (-1.35, 1.35):
        cyl("Stopper", 0.17, 0.12, (0, 0.1, z), [m("tire"), m("bag_l")], r, verts=8, rot=(0, 0, 90),
            tone=lambda f: 1 if abs(f.normal.x) > 0.9 else 0)
        cyl("Deco_Hub", 0.08, 0.125, (0, 0.1, z), m("soot"), r, verts=6, rot=(0, 0, 90))
    p = grp("Anim_SeesawBoard", r, (0, 0.52, 0))
    box("Board", (0.34, 0.07, 2.8), (0, 0, 0), [m("yel"), m("yel_d")], p, bevel=0.02, tone=side_dark)
    for z in (-0.7, 0.7):
        box("Deco_Seam", (0.345, 0.075, 0.02), (0, 0, z), m("yel_d"), p, bevel=0)
    box("Pin", (0.5, 0.08, 0.08), (0, 0, 0), m("iron"), p, bevel=0)
    for s in (-1, 1):
        box("Grip", (0.48, 0.045, 0.045), (0, 0.24, s * 1.05), m("iron"), p, bevel=0)
        for x in (-0.2, 0.2):
            box("Grip", (0.045, 0.22, 0.045), (x, 0.12, s * 1.05), m("steel_d"), p, bevel=0)
        box("Pad", (0.3, 0.05, 0.36), (0, 0.06, s * 1.3), [m("red"), m("red_d")], p, bevel=0.015, tone=side_dark)
        box("Deco_Wear", (0.12, 0.08, 0.2), (0.05, 0.0, s * 0.45), m("rust"), p, bevel=0)
    col("Base", (0.5, 0.5, 0.6), (0, 0.25, 0), r)


# ================================================================ make_suburbs_props: Einzel-Props (fn() -> Wurzel)

def fire_barrel():
    """Feuertonne: Rost in drei Tönen, Ringe, glühende Löcher, Glut und Flammen, Scheite ragen raus; Light oben."""
    r = lp.empty("FireBarrel")
    rng = random.Random(8)
    cyl("Barrel", 0.3, 0.86, (0, 0.43, 0), [m("rust"), m("rust_d"), m("rust_l")], r, verts=10, caps=False,
        tone=lambda f: 1 if f.center.y < -0.3 else (2 if rng.random() < 0.25 else 0))
    cyl("Deco_Bottom", 0.29, 0.02, (0, 0.01, 0), m("rust_d"), r, verts=10)
    for y in (0.22, 0.62):
        cyl("Deco_Ring", 0.315, 0.05, (0, y, 0), m("iron"), r, verts=10, caps=False)
    cyl("Deco_Rim", 0.315, 0.04, (0, 0.86, 0), m("soot"), r, verts=10, caps=False)
    cyl("Deco_Soot", 0.29, 0.02, (0, 0.8, 0), m("soot"), r, verts=10)
    hot = glow("fire", "#FF8A3A")
    for a in (20, 70, 120, 200, 290):
        t = math.radians(a)
        box("Deco_Vent", (0.07, 0.07, 0.03), (math.sin(t) * 0.3, 0.38 + (a % 3) * 0.05, math.cos(t) * 0.3), hot, r,
            bevel=0, rot_y=a)
    cyl("Deco_Embers", 0.27, 0.05, (0, 0.84, 0), hot, r, verts=10)
    for x, z, h, k in ((0.0, 0.02, 0.15, "flame"), (0.1, -0.06, 0.11, "fire"), (-0.1, 0.06, 0.12, "fire")):
        cyl("Deco_Flame", 0.07, h, (x, 0.86 + h / 2, z), glow(k, "#FFC14A" if k == "flame" else "#FF8A3A"), r,
            verts=4, r2=0.0, rot_y=20)
    seg("Deco_Log", (-0.12, 0.75, 0.05), (-0.26, 0.98, -0.1), 0.06, 0.06, m("char"), r)
    seg("Deco_Log", (0.1, 0.75, -0.05), (0.24, 0.95, 0.12), 0.05, 0.05, m("bark"), r)
    box("Deco_Dent", (0.02, 0.15, 0.12), (-0.3, 0.55, 0.05), m("rust_d"), r, bevel=0)
    bev.grp("Light", r, (0, 1.2, 0))
    col("Barrel", (0.7, 1.0, 0.7), (0, 0.5, 0), r)
    return r


def shed():
    """Der freigegebene Muster-Schuppen (muster_props.build_shed), auf die alten Maße gebracht (3,0 x 2,5 m Wände,
    Dach 3,4 x 2,9 m). Dachteile heißen Deco_Roof* (OcclusionFader blendet sie aus)."""
    r = lp.empty("Shed")
    W, D, HF, HB = 3.0, 2.5, 2.38, 1.95
    wood, wood_m, wood_l, wood_d = m("wood"), m("woodm"), m("woodl"), m("woodd")
    fz = D / 2
    prism("Walls", [(fz, 0), (-fz, 0), (-fz, HB), (fz, HF)], W / 2, (0, 0, 0), wood_d, r, bevel=0.02)
    # Bretter vorne links der Tür (drei Töne)
    tones = [wood, wood_m, wood_l, wood_m, wood, wood_l]
    for i in range(6):
        x = W / 2 - 0.13 - i * 0.26
        h = HF - 0.05 - (0.14 if i == 3 else 0)
        box("Plank", (0.24, h, 0.04), (x, h / 2, fz + 0.02), tones[i], r, bevel=0)
    # Stülpschalung an den Seiten
    for s in (-1, 1):
        for k in range(6):
            y = 0.2 + k * 0.31
            box("Clap", (0.04, 0.28, D + 0.02), (s * (W / 2 + 0.02), y, 0), tones[(k + (s > 0)) % 6], r, bevel=0,
                rot=(0, 0, s * 8))
    for x in (-W / 2, W / 2):
        for z in (-fz, fz):
            h = HF if z > 0 else HB
            box("Corner", (0.1, h, 0.1), (x, h / 2, z), wood_d, r, bevel=0)
    # Tür mit Z-Strebe, Bändern, Riegel
    dx = -0.72
    box("Door", (0.9, 1.95, 0.05), (dx, 0.99, fz + 0.035), wood_l, r, bevel=0)
    for y in (0.35, 1.65):
        box("Door_Ledge", (0.84, 0.12, 0.04), (dx, y, fz + 0.07), wood_m, r, bevel=0)
    seg("Door_Brace", (dx + 0.34, 0.42, fz + 0.07), (dx - 0.34, 1.58, fz + 0.07), 0.1, 0.035, wood_m, r)
    for y in (0.35, 1.65):
        box("Hinge", (0.4, 0.06, 0.03), (dx - 0.26, y, fz + 0.095), m("iron"), r, bevel=0)
    box("Latch", (0.05, 0.16, 0.05), (dx + 0.35, 1.0, fz + 0.1), m("rust"), r, bevel=0)
    # kleines Fenster an der linken Seite (Unity +x)
    box("Win_Frame", (0.04, 0.5, 0.6), (W / 2 + 0.06, 1.5, 0.35), wood_l, r, bevel=0)
    box("Win_Pane", (0.05, 0.38, 0.48), (W / 2 + 0.07, 1.5, 0.35), m("glass"), r, bevel=0)
    # Wellblech-Pultdach, nach hinten fallend
    over_z, over_x = 0.2, 0.2
    y_at = lambda z: HB + (HF - HB) * (z + fz) / D
    zf, zb = fz + over_z, -fz - over_z
    yf, yb = y_at(zf) + 0.06, y_at(zb) + 0.06
    prism("Deco_Roof", [(zf, yf - 0.02), (zb, yb - 0.02), (zb, yb + 0.02), (zf, yf + 0.02)], W / 2 + over_x, (0, 0, 0),
          m("metal"), r)
    for i in range(7):
        x = W / 2 + 0.1 - i * 0.53
        seg("Deco_RoofRib", (x, yf + 0.035, zf), (x, yb + 0.035, zb), 0.07, 0.04,
            m("metal_d") if i % 2 else m("steel"), r)
    seg("Deco_RoofRust", (-0.5, y_at(0.6) + 0.085, 0.6), (-0.5, y_at(-0.3) + 0.085, -0.3), 0.9, 0.02, m("rust"), r)
    seg("Deco_RoofRust", (0.9, y_at(-0.4) + 0.1, -0.4), (0.9, y_at(-1.1) + 0.1, -1.1), 0.5, 0.02, m("rust_d"), r)
    # Schaufel an der Seitenwand
    seg("Shovel_Handle", (W / 2 + 0.1, 0.35, -0.5), (W / 2 + 0.1, 1.5, -0.7), 0.04, 0.04, wood_l, r)
    box("Shovel_Grip", (0.04, 0.04, 0.18), (W / 2 + 0.1, 1.53, -0.71), wood_d, r, bevel=0)
    box("Shovel_Blade", (0.03, 0.32, 0.25), (W / 2 + 0.1, 0.2, -0.47), m("steel"), r, bevel=0, rot=(-10, 0, 0))
    col("Shed", (3.0, 2.4, 2.5), (0, 1.2, 0), r)
    return r


def clothesline():
    """Wäscheleine (gedeckte Farben). Anim_Cloth0..3 sind wie früher selbst Meshes, Ursprung jetzt an der Leine."""
    r = lp.empty("Clothesline")
    _posts(r, span=1.9)
    _line(r)
    for i, (x, k, kind) in enumerate(((-1.3, "beige", "sheet"), (-0.5, "fblue", "shirt"), (0.3, "red", "towel"),
                                      (1.1, "denim", "pants"))):
        _cloth(r, kind, k, as_mesh_name=f"Anim_Cloth{i}").location = bev.U(x, _line_y(x), 0)
    return r


def gnome():
    r = lp.empty("Gnome")
    _gnome(r, "fred", "blue")
    return r


def swing():
    """Statische Schaukel (ohne Anim, wie früher): A-Gestell, zwei Sitze, einer um die Stange verdreht."""
    r = lp.empty("Swing")
    top = 2.4
    _swing_frame(r, 1.45, 0.44, top, 3.0, ft=False)
    for i, x in enumerate((-0.7, 0.7)):
        p = grp("SeatPivot", r, (x, top - 0.06, 0), rot=(0, 0, 0) if i == 0 else (0, 14, 0))
        _seat(p, 1.72 if i == 0 else 1.2, "blue")
    for x in (-1.45, 1.45):
        col("Leg", (0.2, 2.5, 1.0), (x, 1.25, 0), r)
    return r


def slide():
    """Rutsche: Turm mit vier Pfosten, Podest, Seitenwänden, Leiter hinten; Rutschbahn mit Wangen und Auslauf."""
    r = lp.empty("Slide")
    blue = [m("blue"), m("blue_d")]
    zc, half = -1.2, 0.45
    for x in (-half, half):
        for z in (zc - half, zc + half):
            box("Post", (0.09, 1.78, 0.09), (x, 0.89, z), m("steel_d"), r, bevel=0.012)
            box("Deco_PostCap", (0.12, 0.06, 0.12), (x, 1.8, z), m("red"), r, bevel=0)
    box("Deck", (0.98, 0.08, 0.98), (0, 1.36, zc), blue, r, bevel=0.02, tone=side_dark)
    for s in (-1, 1):
        box("Wall", (0.04, 0.34, 0.86), (s * half, 1.6, zc), blue, r, bevel=0, tone=lambda f: 1 if f.center.y < -0.1 else 0)
        box("Deco_Port", (0.05, 0.14, 0.24), (s * half, 1.6, zc), m("yel"), r, bevel=0)
        box("Rail", (0.05, 0.05, 0.9), (s * half, 1.78, zc), m("steel"), r, bevel=0)
    # Leiter hinten
    for x in (-0.28, 0.28):
        seg("Ladder", (x, 0.0, zc - half - 0.2), (x, 1.36, zc - half), 0.05, 0.05, m("steel"), r)
    for i in range(5):
        y = 0.25 + i * 0.27
        z = zc - half - 0.2 + 0.2 * y / 1.36
        box("Rung", (0.56, 0.035, 0.05), (0, y, z), m("steel_d"), r, bevel=0)
    # Rutschbahn: vom Podest (z -0.75, y 1.4) nach vorne bis z 1.2, Auslauf bis 1.55
    y = [m("yel"), m("yel_d")]
    a, b = (0, 1.36, zc + half), (0, 0.3, 1.25)
    seg("Chute", a, b, 0.62, 0.04, y[0], r)
    seg("Deco_Scuff", (0, 1.2, -0.45), (0, 0.45, 1.0), 0.2, 0.045, m("yel_d"), r)
    for s in (-1, 1):
        seg("Chute_Side", (s * 0.33, a[1] + 0.07, a[2]), (s * 0.33, b[1] + 0.07, b[2]), 0.04, 0.16, y[1], r)
    box("Runout", (0.62, 0.04, 0.38), (0, 0.29, 1.42), y[0], r, bevel=0.01)
    for s in (-1, 1):
        box("Chute_Side", (0.04, 0.12, 0.38), (s * 0.33, 0.34, 1.42), y[1], r, bevel=0)
        box("Leg", (0.05, 0.29, 0.05), (s * 0.28, 0.145, 1.5), m("steel_d"), r, bevel=0)
    patch("Deco_Sand", 0.3, (0, 0.0, 1.35), m("sand"), r, n=6, seed=4, h=0.015)
    col("Slide", (1.0, 2.0, 3.5), (0, 1.0, 0), r)
    return r


# ================================================================ Tiere (keine Kollision, SuburbsLife bewegt sie)

def leg_pivot(r, x, y, z):
    """Hüfte oder Schulter eines Tiers: Unity schwingt das Bein um diesen Punkt (AnimalLegs), F/B vorn/hinten, L/R."""
    return bev.grp(f"Anim_Leg_{'B' if z < 0 else 'F'}{'L' if x < 0 else 'R'}", r, (x, y, z))


def cat():
    """Getigerte Streunerkatze: kantiger Körper, Kopf mit Ohren (eins eingerissen), weiße Pfoten, Ringelschwanz."""
    r = lp.empty("Cat")
    fur = [m("cat_d"), m("cat"), m("cat_l")]
    blob("Body", (0.125, 0.105, 0.21), (0, 0.215, -0.03), fur, r, seed=12, subdiv=1, jit=0.06)
    blob("Chest", (0.075, 0.08, 0.07), (0, 0.2, 0.14), [m("cat_w"), m("cat_w"), m("cat_l")], r, seed=3, subdiv=1, jit=0.05)
    blob("Head", (0.085, 0.075, 0.08), (0, 0.31, 0.25), fur, r, seed=21, subdiv=1, jit=0.05)
    box("Muzzle", (0.07, 0.045, 0.05), (0, 0.28, 0.32), m("cat_w"), r, bevel=0.012)
    box("Deco_Nose", (0.025, 0.015, 0.015), (0, 0.3, 0.348), m("nose"), r, bevel=0)
    for x in (-0.035, 0.035):
        box("Deco_Eye", (0.026, 0.018, 0.01), (x, 0.325, 0.322), m("eye"), r, bevel=0)
    for s, h in ((-1, 0.075), (1, 0.06)):
        prism("Ear", [(-0.03, 0.0), (0.03, 0.0), (0.0, h)], 0.01, (s * 0.048, 0.365, 0.24), m("cat_d"), r,
              rot=(0, s * 20, s * -15))
        prism("Deco_EarIn", [(-0.018, 0.0), (0.018, 0.0), (0.0, h * 0.65)], 0.006, (s * 0.05, 0.37, 0.248),
              m("nose"), r, rot=(0, s * 20, s * -15))
    for x in (-0.065, 0.065):
        for z in (-0.15, 0.13):
            g = leg_pivot(r, x, 0.17, z)
            box("Leg", (0.045, 0.16, 0.05), (0, -0.08, 0), m("cat"), g, bevel=0)
            box("Paw", (0.05, 0.03, 0.065), (0, -0.155, 0.01), m("cat_w"), g, bevel=0)
    # Schwanz in drei Gliedern, hochgebogen, Ringe
    pts = [(0, 0.24, -0.22), (0, 0.22, -0.36), (0.03, 0.29, -0.47), (0.07, 0.41, -0.5)]
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        seg("Tail", a, b, 0.04, 0.04, m("cat_d") if i % 2 else m("cat"), r)
    # Tigerstreifen über den Rücken
    for z, w in ((-0.16, 0.15), (-0.06, 0.17), (0.04, 0.16)):
        box("Deco_Stripe", (w * 1.25, 0.02, 0.035), (0, 0.31, z), m("cat_d"), r, bevel=0)
    box("Deco_Stripe", (0.09, 0.012, 0.025), (0, 0.384, 0.25), m("cat_d"), r, bevel=0)
    return r


def dog():
    """Streunender Mischling: Sattelfleck, ein Schlappohr und ein Stehohr, rotes Halsband mit Marke, buschiger Schwanz."""
    r = lp.empty("Dog")
    fur = [m("dog"), m("dog"), m("dog_d")]          # Oberseite dunkel = Sattel
    blob("Body", (0.15, 0.15, 0.34), (0, 0.52, -0.03), fur, r, seed=31, subdiv=1, jit=0.05)
    blob("Chest", (0.12, 0.13, 0.12), (0, 0.5, 0.24), [m("dog_l"), m("dog_l"), m("dog")], r, seed=7, subdiv=1, jit=0.05)
    box("Neck", (0.15, 0.18, 0.14), (0, 0.66, 0.33), m("dog"), r, bevel=0.03, rot=(-30, 0, 0))
    box("Head", (0.2, 0.18, 0.2), (0, 0.76, 0.42), [m("dog"), m("dog_d")], r, bevel=0.04,
        tone=lambda f: 1 if f.center.y > 0.07 else 0)
    box("Snout", (0.12, 0.1, 0.17), (0, 0.71, 0.56), m("dog_l"), r, bevel=0.025, taper=0.9)
    box("Deco_Nose", (0.06, 0.04, 0.03), (0, 0.745, 0.645), m("soot"), r, bevel=0)
    box("Deco_Mouth", (0.1, 0.012, 0.1), (0, 0.665, 0.58), m("dog_d"), r, bevel=0)
    for x in (-0.055, 0.055):
        box("Deco_Eye", (0.03, 0.025, 0.012), (x, 0.79, 0.52), m("soot"), r, bevel=0)
    prism("Ear", [(-0.04, 0.0), (0.04, 0.0), (0.0, 0.14)], 0.014, (-0.07, 0.83, 0.38), m("dog_d"), r, rot=(0, 0, 12))
    box("Ear", (0.03, 0.13, 0.08), (0.115, 0.76, 0.39), m("dog_d"), r, bevel=0.01, rot=(0, 0, -20))
    cyl("Collar", 0.085, 0.04, (0, 0.66, 0.33), m("collar"), r, verts=8, caps=False, rot=(60, 0, 0))
    box("Deco_Tag", (0.035, 0.04, 0.01), (0, 0.6, 0.41), m("yel"), r, bevel=0)
    for x in (-0.085, 0.085):
        for z in (-0.24, 0.22):
            g = leg_pivot(r, x, 0.44, z)
            box("Leg", (0.07, 0.42, 0.08), (0, -0.23, 0), [m("dog"), m("dog_l")], g, bevel=0, taper=1.15,
                tone=lambda f: 1 if f.center.y < -0.14 else 0)
            box("Paw", (0.075, 0.04, 0.1), (0, -0.42, 0.02), m("dog_l"), g, bevel=0)
    g = bev.grp("Anim_Tail", r, (0, 0.6, -0.34))
    seg("Tail", (0, 0, 0), (0, 0.12, -0.14), 0.06, 0.06, m("dog"), g)
    seg("Tail", (0, 0.12, -0.14), (0.03, 0.18, -0.24), 0.07, 0.06, m("dog_d"), g)
    box("Deco_Scar", (0.01, 0.02, 0.1), (0.16, 0.58, -0.1), m("dog_l"), r, bevel=0, rot=(20, 0, 0))
    return r


def crow():
    """Krähe: kantiger Körper mit Glanz, Kopf mit Schnabel, Fächerschwanz, Beine; Flügel an Wing_L/Wing_R wie früher."""
    r = lp.empty("Crow")
    black = [m("crow")]  # ein Schwarz + Schnabel: Krähen sind Laufzeit-Objekte (je Material ein Draw Call, plus Schatten)
    blob("Body", (0.07, 0.075, 0.14), (0, 0.15, -0.01), black, r, seed=5, subdiv=1, jit=0.05)
    blob("Head", (0.052, 0.05, 0.055), (0, 0.22, 0.13), black, r, seed=9, subdiv=1, jit=0.04)
    cyl("Beak", 0.022, 0.08, (0, 0.212, 0.2), m("beak"), r, verts=4, r2=0.0, rot=(90, 45, 0))
    for x in (-0.035, 0.035):
        box("Deco_Eye", (0.012, 0.014, 0.014), (x, 0.23, 0.155), m("beak"), r, bevel=0)
    for x in (-0.03, 0.03):
        seg("Leg", (x, 0.1, 0.0), (x, 0.0, 0.015), 0.014, 0.014, m("beak"), r)
        box("Foot", (0.02, 0.008, 0.06), (x, 0.004, 0.03), m("beak"), r, bevel=0)
    for ry in (-14, 0, 14):
        box("Tail", (0.05, 0.012, 0.13), (math.sin(math.radians(ry)) * 0.06, 0.13, -0.17), m("crow"), r, bevel=0,
            rot=(-12, ry, 0))
    for s in (-1, 1):
        w = lp.empty(f"Wing_{'L' if s < 0 else 'R'}", bev.U(s * 0.06, 0.16, 0), parent=r)
        box("WingMesh", (0.13, 0.025, 0.16), (s * 0.065, 0, 0.0), m("crow"), w, bevel=0)
        box("WingMesh", (0.09, 0.02, 0.13), (s * 0.15, -0.005, -0.015), m("crow"), w, bevel=0, rot=(0, -s * 8, 0))
        for k in range(3):
            box("WingMesh", (0.05, 0.015, 0.03), (s * 0.2, -0.008, 0.02 - k * 0.045), m("crow"), w, bevel=0,
                rot=(0, -s * (10 + k * 10), 0))
    return r


def hen():
    """Huhn: rundes weißes Gefieder, hochgestellter Schwanz, roter Kamm. Drei Materialien, weil es zur Laufzeit läuft."""
    r = lp.empty("Hen")
    red, horn = m("redc"), m("yel_d")
    feather = [m("white")]
    blob("Body", (0.105, 0.1, 0.15), (0, 0.2, -0.01), feather, r, seed=6, subdiv=2, jit=0.05)
    seg("Neck", (0, 0.22, 0.08), (0, 0.36, 0.135), 0.085, 0.095, feather, r)
    box("Head", (0.075, 0.075, 0.085), (0, 0.375, 0.145), feather, r, bevel=0.018)
    cyl("Beak", 0.022, 0.055, (0, 0.368, 0.208), horn, r, verts=4, r2=0.0, rot=(90, 45, 0))
    prism("Comb", [(-0.045, 0.0), (0.045, 0.0), (0.05, 0.035), (0.015, 0.025), (0.0, 0.05), (-0.05, 0.03)], 0.01,
          (0, 0.405, 0.145), red, r)
    box("Wattle", (0.03, 0.04, 0.02), (0, 0.33, 0.185), red, r, bevel=0)
    for x in (-1, 1):
        box("Plume", (0.025, 0.09, 0.17), (x * 0.1, 0.215, -0.025), feather, r, bevel=0, rot=(-12, x * 4, 0))
        box("Tail", (0.03, 0.15, 0.09), (x * 0.022, 0.305, -0.155), feather, r, bevel=0, rot=(-28, x * 12, 0))
        g = leg_pivot(r, x * 0.045, 0.13, 0.0)
        seg("Leg", (0, 0, 0), (0, -0.13, 0.01), 0.018, 0.018, horn, g)
        box("Foot", (0.05, 0.01, 0.07), (0, -0.125, 0.025), horn, g, bevel=0)
    return r


PROPS = {
    "Sandbags": Sandbags, "Tent_Small": Tent_Small, "Tarp_Shelter": Tarp_Shelter, "Campfire": Campfire,
    "Crates_Stack": Crates_Stack, "Barrels_Group": Barrels_Group, "JerryCans": JerryCans, "Mattress": Mattress,
    "Couch_Outdoor": Couch_Outdoor, "Fridge_Dumped": Fridge_Dumped, "Trash_Burnt": Trash_Burnt, "Toys_Pile": Toys_Pile,
    "Gnome_Green": Gnome_Green, "Gnome_Fallen": Gnome_Fallen, "BirdFeeder": BirdFeeder, "Scarecrow": Scarecrow,
    "Clothesline_Colorful": Clothesline_Colorful, "StringLights": StringLights, "Graffiti_Tag": Graffiti_Tag,
    "Graffiti_Face": Graffiti_Face, "Graffiti_Poster": Graffiti_Poster, "Board_Graffiti": Board_Graffiti,
    "Swing_Fixed": Swing_Fixed, "Seesaw_Fixed": Seesaw_Fixed,
    "fire_barrel": fire_barrel, "shed": shed, "clothesline": clothesline, "gnome": gnome, "swing": swing,
    "slide": slide, "cat": cat, "dog": dog, "crow": crow, "Hen": hen,
}
# neu, eigene Datei Hen.fbx wie Cat.fbx
ADD_TO = {"Hen": "make_suburbs_props"}
BUDGET = {"Hen": 300}
