"""Hub-Umgebung im neuen Stil: Gelände mit Gras rund um den Bauplatz, Kiefern, Felsen, Container, ein Weg nach draußen.

In Blender: exec(open(pfad).read()). Optional vorher EXPORT_FBX = True setzen, dann wird
Assets/_Project/Art/Models/Environment/Hub_Environment.fbx geschrieben.
Der Bauplatz (32 x 32 m, Unity x und z von 0 bis 32) bleibt frei und leicht abgesenkt; Unity legt dort sein Raster darüber.
Alles hängt an einem Empty "Hub_Environment" bei Blender (-16, -16), dem Platzmittelpunkt. Lokal liegt der Platz bei -16..16.
Kameraseite (Unity -x/-z = lokal +x/+y): nur niedrige junge Bäume, damit die Sicht frei bleibt. Dahinter hohe.
Rein visuell, ohne Kollision.
"""
import sys, os, math, random, importlib
import bpy
import bmesh
from mathutils import Vector

_cands = [os.path.join(os.path.dirname(globals().get("__file__") or ""), "..", ".."),
          os.environ.get("DUSTLINE_ROOT"), os.path.expanduser("~/Desktop/Escape_Dustline")]
PROJ = next((os.path.abspath(p) for p in _cands if p and os.path.isfile(os.path.join(p, "tools", "blender", "lp.py"))), None)
if not PROJ:
    raise RuntimeError("Projektordner nicht gefunden: DUSTLINE_ROOT setzen")
try:
    EXPORT_FBX
except NameError:
    EXPORT_FBX = False

_ld_path = os.path.join(PROJ, "tools", "blender", "look_dev.py")
ld = {"__file__": _ld_path, "__name__": "look_dev"}
exec(compile(open(_ld_path).read(), _ld_path, "exec"), ld)
lp = ld["lp"]

PLOT = (-16.0, 16.0, -16.0, 16.0)           # lokal: x0, x1, y0, y1
# Weg von der fernen Platzseite (lokal -y) nach draußen, leicht geschwungen
ld["PATH"][:] = [(2, -15), (4, -22), (1, -30), (-3, -38), (-2, -46)]
ld["rng"].seed(33)
rng = random.Random(33)

lp.reset()
for c in list(bpy.data.collections):
    bpy.data.collections.remove(c)

ground = ld["make_ground"](half=46.0, seg=100, amp=0.20, flat_rect=(*PLOT, 1.6),
                           patches=((-26, 10, 2.4), (24, -22, 2.0), (-24, -26, 1.6), (22, 24, 1.8)))
placed = ld["scatter_tufts"](3000, area=44.0, height_scale=0.62, min_path=1.6,
                             exclude=(PLOT[0] - 0.4, PLOT[1] + 0.4, PLOT[2] - 0.4, PLOT[3] + 0.4))
coll = next(c for c in bpy.data.collections if c.name.startswith("Grass"))
tufts = [o for o in coll.objects if not o.hide_render]
bm = bmesh.new()
mats = []
for o in tufts:
    me = o.data
    key = me.materials[0].name
    if key not in mats:
        mats.append(key)
    mi = mats.index(key)
    tmp = bmesh.new()
    tmp.from_mesh(me)
    bmesh.ops.transform(tmp, matrix=o.matrix_world, verts=tmp.verts)
    nv = {v: bm.verts.new(v.co) for v in tmp.verts}
    for f in tmp.faces:
        bm.faces.new([nv[v] for v in f.verts]).material_index = mi
    tmp.free()
grass_me = bpy.data.meshes.new("Hub_Grass")
bm.to_mesh(grass_me)
bm.free()
for name in mats:
    grass_me.materials.append(bpy.data.materials[name])
for p in grass_me.polygons:
    p.use_smooth = False
grass = bpy.data.objects.new("Hub_Grass", grass_me)
bpy.context.scene.collection.objects.link(grass)
for o in list(coll.objects):
    bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(coll)
ground.name = "Hub_Ground"


def ground_z(x, y):
    ok, loc, n, i = ground.ray_cast(Vector((x, y, 6)), Vector((0, 0, -1)))
    return loc.z if ok else 0.0


def outside_plot(x, y, margin):
    return not (PLOT[0] - margin <= x <= PLOT[1] + margin and PLOT[2] - margin <= y <= PLOT[3] + margin)


props = [ground, grass]
seed = 300
tries = 0
count = 0
while count < 54 and tries < 600:
    tries += 1
    x, y = rng.uniform(-40, 40), rng.uniform(-40, 40)
    near_cam = (x + y) > -6.0      # Kameraseite: näher an der Kamera als der Platzmittelpunkt (Unity x+z klein)
    if not outside_plot(x, y, 4.5):
        continue
    if ld["dist_to_path"](x, y) < 3.0:
        continue
    # Kameraseite: nur ein Streifen direkt am Rand und niedrig; fern: dichter Wald, hoch
    if near_cam:
        if rng.random() > 0.35:
            continue
        h = rng.uniform(2.2, 3.2)
    else:
        h = rng.uniform(4.8, 7.4)
    seed += 1
    props.append(ld["pine"](f"Hub_Pine{count}", x, y, h, ground_z(x, y) - 0.05, seed))
    count += 1

for i in range(30):
    x, y = rng.uniform(-42, 42), rng.uniform(-42, 42)
    if not outside_plot(x, y, 2.5) or ld["dist_to_path"](x, y) < 2.2:
        continue
    size = rng.uniform(0.35, 1.1)
    props.append(ld["rock"](f"Hub_Rock{i}", x, y, size, ground_z(x, y) - size * 0.1, 400 + i))

for i, (x, y, rot) in enumerate([(-26.0, 8.0, 80), (-10.0, -27.0, 12)]):
    root, parts = ld["container"](f"Hub_Container{i}", x, y, math.radians(rot), ground_z(x, y))
    props.append(root)
    props.extend(parts)
for i, (x, y, rot) in enumerate([(-24.0, -4.0, 85), (8.0, -26.0, 5)]):
    props.append(ld["sandbag_stack"](f"Hub_Sandbags{i}", x, y, math.radians(rot), ground_z(x, y), 3, 3))

# alles unter einen Empty am Platzmittelpunkt
root = bpy.data.objects.new("Hub_Environment", None)
bpy.context.scene.collection.objects.link(root)
for o in list(bpy.data.objects):
    if o is not root and o.parent is None and o.type in ('MESH', 'EMPTY'):
        o.parent = root
root.location = (-16.0, -16.0, 0.0)
bpy.context.view_layer.update()
print("hub env: tufts", placed, "| pines", count, "| objects", len(bpy.data.objects), "| grass tris", len(grass_me.polygons))

if EXPORT_FBX:
    # Superseded by tools/blender/camp (run.py, environment.py): this script would overwrite the new models and icons.
    if not os.environ.get("DUSTLINE_OLD_CAMP"):
        raise RuntimeError("The camp models are built by tools/blender/camp now. Set DUSTLINE_OLD_CAMP=1 to build the old ones anyway.")
    out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Environment")
    os.makedirs(out, exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(o.type in ('MESH', 'EMPTY'))
    bpy.context.view_layer.objects.active = root
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, "Hub_Environment.fbx"), use_selection=True,
        object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', bake_anim=False)
    print("exported Hub_Environment.fbx")
