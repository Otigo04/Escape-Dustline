"""Rendert Item-Icons (transparentes PNG, 256x256) mit Workbench. In Blender: exec(open(pfad).read()).
Nutzt make_items.py zum Aufbau. Ergebnis: Assets/_Project/UI/Icons/<id>.png
"""
import sys, os, math
import bpy
from mathutils import Vector
sys.path.insert(0, r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\tools\blender")

ICON_DIR = r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\Assets\_Project\UI\Icons"
os.makedirs(ICON_DIR, exist_ok=True)
SIZE = 256

TARGETS = globals().get("ICON_TARGETS")
EXPORT = False
_saved_targets = ["__none__"]
exec(open(r"C:\Users\Otigo\Documents\GitHub\Escape-Dustline\tools\blender\make_items.py", encoding="utf-8").read().replace('_targets = globals().get("TARGETS")', '_targets = []'))
# jetzt sind lp, props, MAKERS verfügbar

def setup_render():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x = SIZE
    sc.render.resolution_y = SIZE
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sh = sc.display.shading
    sh.light = 'STUDIO'
    sh.color_type = 'MATERIAL'
    sh.show_object_outline = False
    sh.show_specular_highlight = False
    sh.studio_light = 'studio.sl'
    sc.display.render_aa = '8'
    return sc

def bbox(objs):
    pts = []
    for o in objs:
        if o.type == 'MESH':
            pts += [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return lo, hi

def render_icon(item_id):
    lp.reset()
    props.palette()
    MAKERS[item_id]()
    bpy.context.view_layer.update()
    objs = list(bpy.data.objects)
    lo, hi = bbox(objs)
    center = (lo + hi) / 2
    size = (hi - lo).length
    cam_data = bpy.data.cameras.new("IconCam")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = size * 1.12
    cam = bpy.data.objects.new("IconCam", cam_data)
    bpy.context.collection.objects.link(cam)
    direction = Vector((-1.0, -0.45, 0.55)).normalized()
    cam.location = center + direction * 5
    look = (center - cam.location).normalized()
    cam.rotation_euler = look.to_track_quat('-Z', 'Y').to_euler()
    sc = setup_render()
    sc.camera = cam
    sc.render.filepath = os.path.join(ICON_DIR, item_id + ".png")
    bpy.ops.render.render(write_still=True)

for _id in (ICON_TARGETS if "ICON_TARGETS" in globals() and ICON_TARGETS else list(MAKERS)):
    render_icon(_id)
print("icons done", sorted(os.listdir(ICON_DIR)))
