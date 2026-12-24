"""Kleine Dinge zum Benutzen, die auf allen Raid-Karten stehen können (MapLifeDirector): Funkgerät, Wasserpumpe, Musikbox,
Feuerstelle; dazu ein Zugvogel. Je Teil eine FBX nach Assets/_Project/Art/Models/Life/<Name>.fbx; ins Spiel kommen sie
mit "Dustline/Build Life Content".

    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/make_map_life.py [-- --render <ordner>]

Vorn ist -z (zur Kamera). Bewegte Teile: Anim_Handle (Pumpe), Anim_Disc (Musikbox), Anim_Dish (Funkgerät), Anim_Wing_L/Anim_Wing_R (Vogel).
Glow_On ist nur an, solange das Ding läuft.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(os.path.dirname(HERE))
os.environ["DUSTLINE_ROOT"] = PROJ
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import bpy  # noqa: E402
import make_suburbs_kit as kit  # noqa: E402
from kit2 import life, overrides  # noqa: E402
from kit2.bev import box, cyl, seg, grp  # noqa: E402

lp, m = kit.lp, life.m
OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Life")
os.makedirs(OUT, exist_ok=True)
lp.PRE_EXPORT = overrides.compact


def radio():
    r = lp.empty("Life_Radio")
    b = r
    # Kiste als Tisch, darauf das Feldfunkgerät
    box("Crate", (0.95, 0.55, 0.62), (0, 0.28, 0), [m("olive"), m("olive_l")], b, bevel=0.02, tone=lambda f: 1 if f.normal.y > 0.6 else 0)
    for x in (-0.36, 0.36):
        box("Strap", (0.07, 0.57, 0.65), (x, 0.28, 0), m("olive_d"), b, bevel=0)
    box("Latch", (0.12, 0.09, 0.03), (0, 0.4, -0.33), m("steel"), b, bevel=0)
    box("Set", (0.56, 0.36, 0.32), (-0.08, 0.74, 0.04), [m("steel_d"), m("steel")], b, bevel=0.025, tone=lambda f: 1 if f.normal.y > 0.6 else 0)
    box("Face", (0.5, 0.29, 0.02), (-0.08, 0.74, -0.13), m("iron"), b, bevel=0)
    box("Scale", (0.24, 0.07, 0.02), (-0.18, 0.82, -0.145), m("beige"), b, bevel=0)
    for i in range(3):
        cyl("Knob", 0.028, 0.03, (-0.26 + i * 0.09, 0.69, -0.15), m("fyel" if i == 1 else "beige_d"), b, verts=7, rot=(90, 0, 0))
    for i in range(4):
        box("Speaker", (0.012, 0.16, 0.02), (0.03 + i * 0.032, 0.73, -0.145), m("grey"), b, bevel=0)
    # Hörer am Kabel, Karte unter einem Stein
    seg("Hand", (0.3, 0.6, -0.18), (0.42, 0.6, 0.04), 0.05, 0.05, m("soot"), b)
    box("Map", (0.24, 0.008, 0.2), (0.32, 0.562, 0.17), m("paper"), b, bevel=0, rot_y=12)
    box("Stone", (0.07, 0.05, 0.06), (0.38, 0.585, 0.2), m("conc"), b, bevel=0.012)
    # Mast mit drei Abspannungen
    cyl("Mast", 0.025, 2.5, (-0.3, 1.8, 0.16), m("steel"), b, verts=6)
    for y in (1.3, 2.1):
        cyl("Joint", 0.036, 0.08, (-0.3, y, 0.16), m("iron"), b, verts=6)
    d = grp("Anim_Dish", r, (-0.3, 3.05, 0.16))
    for k, w in enumerate((0.75, 0.58, 0.42)):
        seg("Rod", (-w / 2, 0, 0.18 * k - 0.18), (w / 2, 0, 0.18 * k - 0.18), 0.02, 0.02, m("steel_d"), d)
    seg("Beam", (0, 0, -0.26), (0, 0, 0.26), 0.026, 0.026, m("red"), d)
    g = grp("Glow_On", r, (0, 0, 0))
    box("Lamp", (0.045, 0.045, 0.03), (0.13, 0.85, -0.145), life.glow("map_go", "#7BE06A"), g, bevel=0)
    return r


def pump():
    r = lp.empty("Life_Pump")
    b = r
    cyl("Slab", 0.62, 0.12, (0, 0.06, 0), [m("conc"), m("conc_l")], b, verts=9, tone=lambda f: 1 if f.normal.y > 0.6 else 0)
    cyl("Foot", 0.17, 0.1, (0, 0.17, 0.1), m("blue_d"), b, verts=8)
    cyl("Body", 0.105, 0.86, (0, 0.6, 0.1), m("blue"), b, verts=8, r2=0.09)
    cyl("Ring", 0.13, 0.06, (0, 0.86, 0.1), m("blue_d"), b, verts=8)
    cyl("Cap", 0.13, 0.1, (0, 1.07, 0.1), m("blue_d"), b, verts=8, r2=0.06)
    seg("Spout", (0, 0.83, 0.05), (0, 0.8, -0.22), 0.075, 0.075, m("blue"), b)
    seg("Spout", (0, 0.81, -0.21), (0, 0.7, -0.25), 0.07, 0.07, m("blue_d"), b)
    # Trog aus Brettern mit Wasser, ein Eimer daneben
    box("Trough", (0.62, 0.24, 0.36), (0, 0.24, -0.3), [m("wood"), m("woodm")], b, bevel=0.012, tone=lambda f: f.index % 2)
    box("Water", (0.52, 0.012, 0.27), (0, 0.362, -0.3), m("cyan"), b, bevel=0)
    for x in (-0.27, 0.27):
        box("Band", (0.03, 0.26, 0.38), (x, 0.24, -0.3), m("iron"), b, bevel=0)
    cyl("Bucket", 0.12, 0.25, (0.52, 0.125, 0.12), m("steel"), b, verts=8, r2=0.15)
    cyl("BucketIn", 0.125, 0.01, (0.52, 0.252, 0.12), m("cyan"), b, verts=8)
    h = grp("Anim_Handle", r, (0, 1.06, 0.16))
    seg("Lever", (0, 0.02, -0.06), (0, 0.12, 0.2), 0.04, 0.05, m("iron"), h)
    seg("Lever", (0, 0.12, 0.2), (0, -0.2, 0.62), 0.04, 0.045, m("iron"), h)
    seg("Grip", (0, -0.17, 0.58), (0, -0.28, 0.72), 0.055, 0.055, m("woodl"), h)
    return r


def music():
    r = lp.empty("Life_Music")
    b = r
    # Beistelltisch mit Koffergrammophon
    box("Top", (0.72, 0.05, 0.56), (0, 0.56, 0), [m("woodm"), m("woodl")], b, bevel=0.01, tone=lambda f: 1 if f.normal.y > 0.6 else 0)
    for x in (-0.3, 0.3):
        for z in (-0.22, 0.22):
            seg("Leg", (x, 0.55, z), (x * 1.1, 0, z * 1.1), 0.05, 0.05, m("woodd"), b)
    box("Case", (0.5, 0.15, 0.42), (0, 0.66, 0), [m("red_d"), m("red")], b, bevel=0.015, tone=lambda f: 1 if f.normal.y > 0.6 else 0)
    for x in (-0.22, 0.22):
        box("Corner", (0.05, 0.16, 0.43), (x, 0.66, 0), m("yel_d"), b, bevel=0)
    seg("Crank", (0.25, 0.66, 0), (0.36, 0.66, 0), 0.02, 0.02, m("steel"), b)
    seg("Crank", (0.36, 0.67, 0), (0.36, 0.58, 0), 0.02, 0.02, m("steel"), b)
    # Trichter aus Dreiecken, zur Kamera geneigt
    seg("Neck", (0.12, 0.74, 0.14), (0.14, 0.98, 0.17), 0.035, 0.035, m("yel"), b)
    cyl("Horn", 0.05, 0.42, (0.05, 1.1, 0.02), [m("yel"), m("fyel")], b, verts=9, r2=0.3, rot=(-62, 18, 0), tone=lambda f: f.index % 2)
    cyl("HornIn", 0.27, 0.012, (0.02, 1.205, -0.175), m("woodd"), b, verts=9, rot=(-62, 18, 0))
    # Schallplatten am Tischbein
    for i, k in enumerate(("paper", "teal", "tarp")):
        box("Sleeve", (0.3, 0.3, 0.015), (-0.05 + i * 0.04, 0.15, -0.3 - i * 0.03), m(k), b, bevel=0, rot=(-12, 0, 0))
    d = grp("Anim_Disc", r, (-0.05, 0.745, -0.02))
    cyl("Disc", 0.165, 0.012, (0, 0, 0), m("soot"), d, verts=12)
    cyl("Label", 0.055, 0.016, (0, 0, 0), m("orange"), d, verts=8)
    box("Shine", (0.02, 0.014, 0.1), (0.09, 0, 0.04), m("grey"), d, bevel=0)
    return r


def fire():
    r = life.lp.empty("Life_Fire")
    b = r
    life.Campfire(b)
    # Glut und Flammen brennen erst, wenn sie jemand anzündet
    g = grp("Glow_On", r, (0, 0, 0))
    bpy.context.view_layer.update()
    for o in [c for c in b.children if c is not g]:
        if o.name.startswith(("Deco_Embers", "Deco_Flame")):
            w = o.matrix_world.copy()
            o.parent = g
            bpy.context.view_layer.update()
            o.matrix_world = w
        elif o.name.startswith("Light"):
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()
    return r


def bird():
    """Zugvogel für Ketten am Himmel: ein Körper, zwei Flügel, eine Farbe."""
    r = lp.empty("Life_Bird")
    b = r
    k = m("crow_l")
    box("Body", (0.13, 0.12, 0.5), (0, 0, 0), k, b, bevel=0.04)
    seg("Neck", (0, 0.01, 0.2), (0, 0.05, 0.52), 0.05, 0.05, k, b)
    box("Tail", (0.16, 0.02, 0.18), (0, 0.0, -0.32), k, b, bevel=0)
    for s in (-1, 1):
        w = grp("Anim_Wing_L" if s < 0 else "Anim_Wing_R", r, (s * 0.05, 0.03, 0.04))
        box("WingMesh", (0.42, 0.025, 0.24), (s * 0.21, 0, 0), k, w, bevel=0)
        box("WingMesh", (0.4, 0.02, 0.15), (s * 0.58, 0.0, -0.05), k, w, bevel=0, rot=(0, s * 14, 0))
    return r


def render(root, folder):
    """Kontrollbild aus dem Blickwinkel des Spiels."""
    from mathutils import Vector
    scene = bpy.context.scene
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    scene.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = 4.2
    at = Vector((0, 0, 1.1))
    cam.location = at + Vector((-6, 6, 7))
    cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3
    sun.rotation_euler = (0.7, -0.4, -0.5)
    scene.collection.objects.link(sun)
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_cavity = True
    scene.render.resolution_x = scene.render.resolution_y = 420
    scene.render.filepath = os.path.join(folder, root.name + ".png")
    bpy.ops.render.render(write_still=True)
    for o in (cam, sun):
        bpy.data.objects.remove(o, do_unlink=True)


folder = sys.argv[sys.argv.index("--render") + 1] if "--render" in sys.argv else None
for build in (radio, pump, music, fire, bird):
    lp.reset()
    made = build()
    bpy.context.view_layer.update()
    lp.export_fbx(os.path.join(OUT, made.name + ".fbx"), [made])
    print("exported", made.name)
    if folder:
        render(made, folder)
lp.reset()
