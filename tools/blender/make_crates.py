"""Rendert die drei Kristall-Kisten (Scrap, Raider, Warlord) als Icons mit Workbench.
In Blender: exec(open(pfad).read()). Ergebnis: Assets/_Project/Resources/Icons/crate_<id>.png (512x512, transparent).
Arbeitet in einer eigenen Szene, die offene Szene bleibt unberuehrt.
"""
import os
import math
import bpy
import bmesh
from mathutils import Vector

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Documents/GitHub/Escape-Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
OUT = os.path.join(PROJ, "Assets", "_Project", "Resources", "Icons")

previous = bpy.context.window.scene
scene = bpy.data.scenes.new("CrateIcons")
bpy.context.window.scene = scene
made = []


def mat(name, rgb):
    m = bpy.data.materials.get("crate_" + name) or bpy.data.materials.new("crate_" + name)
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1.0)
    return m


def add(mesh_name, bm, material):
    mesh = bpy.data.meshes.new(mesh_name)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material)
    obj = bpy.data.objects.new(mesh_name, mesh)
    scene.collection.objects.link(obj)
    made.append(obj)
    return obj


def box(center, size, material, bevel=0.025):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(center)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES')
    return add("box", bm, material)


def vault(width, depth, bottom, rise, material, segments=5):
    """Gewoelbter Deckel: halbe Tonne entlang Y."""
    bm = bmesh.new()
    rings = []
    for y in (-width / 2, width / 2):
        ring = []
        for i in range(segments + 1):
            a = math.pi * i / segments
            ring.append(bm.verts.new((-math.cos(a) * depth / 2, y, bottom + math.sin(a) * rise)))
        rings.append(ring)
    for i in range(segments):
        bm.faces.new((rings[0][i], rings[0][i + 1], rings[1][i + 1], rings[1][i]))
    bm.faces.new(rings[0])
    bm.faces.new(list(reversed(rings[1])))
    bm.faces.new((rings[0][0], rings[1][0], rings[1][segments], rings[0][segments]))
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    return add("lid", bm, material)


def cone(base, direction, radius, length, material):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=radius, radius2=0.0, depth=length)
    rot = Vector(direction).to_track_quat('Z', 'Y').to_matrix()
    for v in bm.verts:
        v.co = rot @ v.co + Vector(base) + Vector(direction).normalized() * length / 2
    return add("spike", bm, material)


def chest(body, lid, band, lock, gem):
    W, D, H = 1.7, 1.05, 0.72
    box((0, 0, H / 2), (D, W, H), body, 0.05)
    # Bretterfugen
    for z in (0.24, 0.48):
        box((0, 0, z), (D + 0.012, W + 0.012, 0.022), band, 0.0)
    vault(W, D, H + 0.02, 0.46, lid)
    box((0, 0, H + 0.01), (D + 0.09, W + 0.09, 0.09), band)
    box((0, 0, 0.06), (D + 0.09, W + 0.09, 0.12), band)
    # Spangen ueber Koerper und Deckel
    for y in (-0.52, 0.52):
        box((0, y, H / 2), (D + 0.07, 0.15, H), band)
        vault_band = vault(0.15, D + 0.08, H + 0.02, 0.5, band)
        vault_band.location.y = y
    for y in (-W / 2 + 0.03, W / 2 - 0.03):
        for x in (-D / 2, D / 2):
            box((x, y, H / 2), (0.1, 0.1, H + 0.06), band)
    # Schloss vorne (-X)
    box((-D / 2 - 0.05, 0, H - 0.06), (0.09, 0.34, 0.36), lock, 0.04)
    box((-D / 2 - 0.11, 0, H - 0.05), (0.05, 0.13, 0.16), gem, 0.03)


def scrap():
    wood = mat("wood", (0.36, 0.2, 0.09))
    chest(wood, mat("wood_lid", (0.45, 0.27, 0.12)), mat("rust", (0.22, 0.15, 0.11)),
          mat("iron", (0.42, 0.38, 0.34)), mat("dark", (0.04, 0.03, 0.02)))


def raider():
    chest(mat("steel", (0.1, 0.2, 0.42)), mat("steel_lid", (0.15, 0.3, 0.58)), mat("gunmetal", (0.13, 0.14, 0.17)),
          mat("silver", (0.66, 0.7, 0.74)), mat("red", (0.75, 0.07, 0.05)))
    white = mat("stripe", (0.8, 0.8, 0.76))
    for y in (-0.27, 0.27):
        box((-0.535, y, 0.36), (0.02, 0.09, 0.5), white, 0.0)


def warlord():
    gold = mat("gold", (0.95, 0.6, 0.08))
    chest(mat("black", (0.09, 0.05, 0.06)), mat("blood", (0.34, 0.03, 0.04)), gold,
          mat("gold_lock", (1.0, 0.72, 0.16)), mat("ruby", (0.9, 0.02, 0.08)))
    bone = mat("bone", (0.82, 0.76, 0.6))
    for y in (-0.52, 0.52):
        for x, lean in ((-0.36, -0.6), (0.0, 0.0), (0.36, 0.6)):
            z = 0.74 + math.cos(x / 0.56 * 1.4) * 0.46
            cone((x, y, z), (lean, 0, 1), 0.07, 0.24, bone)


def setup(cam_objects):
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.render.resolution_x = 512
    scene.render.resolution_y = 512
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    shading = scene.display.shading
    shading.light = 'STUDIO'
    shading.color_type = 'MATERIAL'
    shading.show_object_outline = False
    shading.show_specular_highlight = False
    scene.view_settings.view_transform = 'Standard'


cam_data = bpy.data.cameras.new("CrateCam")
cam_data.type = 'ORTHO'
cam_data.ortho_scale = 2.25
cam = bpy.data.objects.new("CrateCam", cam_data)
scene.collection.objects.link(cam)
direction = Vector((-1.0, -0.55, 0.62)).normalized()
center = Vector((0, 0, 0.66))
cam.location = center + direction * 6
cam.rotation_euler = (center - cam.location).to_track_quat('-Z', 'Y').to_euler()
scene.camera = cam
setup(cam)

for name, build in (("scrap", scrap), ("raider", raider), ("warlord", warlord)):
    build()
    scene.render.filepath = os.path.join(OUT, "crate_" + name + ".png")
    bpy.ops.render.render(write_still=True)
    for obj in made:
        bpy.data.objects.remove(obj, do_unlink=True)
    made.clear()

bpy.data.objects.remove(cam, do_unlink=True)
bpy.context.window.scene = previous
bpy.data.scenes.remove(scene)
print("crates done")
