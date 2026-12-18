"""Raid-Umgebung im neuen Stil: Boden mit Weg von der Startecke zur Extraktionsecke, Gras, Randbäume, Felsen, Container.

In Blender: exec(open(pfad).read()). Optional vorher EXPORT_FBX = True setzen, dann wird
Assets/_Project/Art/Models/Environment/Raid_Environment.fbx geschrieben.
Nutzt die Bausteine aus look_dev.py (Stil, Palette). Rein visuell: keine Kollision, flaches Gelände (Höhe unter 0,15 m).

Koordinaten wie in lp.py: Unity x = -Blender x, Unity z = -Blender y. Startpunkt im Spiel (-16, -16) liegt in Blender bei (16, 16),
die Extraktionszone (16, 16) bei (-16, -16). Spielfeld etwa +-20 m. Bäume und Container stehen außerhalb, damit nichts den Weg blockiert.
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

# look_dev.py als Modul laden (ohne dessen Demo-Aufbau auszuführen)
_ld_path = os.path.join(PROJ, "tools", "blender", "look_dev.py")
ld = {"__file__": _ld_path, "__name__": "look_dev"}
exec(compile(open(_ld_path).read(), _ld_path, "exec"), ld)
lp = ld["lp"]

ld["PATH"][:] = [(17, 17), (13, 10.5), (8.5, 8), (4.5, 1.5), (-1, -3), (-5.5, -9), (-10.5, -11), (-17, -17)]
ld["rng"].seed(21)
rng = random.Random(21)

lp.reset()
for c in list(bpy.data.collections):
    bpy.data.collections.remove(c)
ground = ld["make_ground"](half=27.0, seg=72, amp=0.14, patches=((10, -8, 2.4), (-9, 9, 2.0), (-14, -3, 1.5), (3, 14, 1.6)))

# Gras: viele Büschel einsammeln, danach zu EINEM Mesh verschmelzen (ein Draw Call statt tausender Objekte)
placed = ld["scatter_tufts"](2600, area=22.0, height_scale=0.62, min_path=1.7)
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
    for f in tmp.faces:
        f.material_index = mi
    off = {}
    new_verts = {v: bm.verts.new(v.co) for v in tmp.verts}
    for f in tmp.faces:
        nf = bm.faces.new([new_verts[v] for v in f.verts])
        nf.material_index = mi
    tmp.free()
grass_me = bpy.data.meshes.new("Raid_Grass")
bm.to_mesh(grass_me)
bm.free()
for name in mats:
    grass_me.materials.append(bpy.data.materials[name])
for p in grass_me.polygons:
    p.use_smooth = False
grass = bpy.data.objects.new("Raid_Grass", grass_me)
bpy.context.scene.collection.objects.link(grass)
# Vorlagen und Einzelbüschel entfernen
for o in list(coll.objects):
    bpy.data.objects.remove(o, do_unlink=True)
bpy.data.collections.remove(coll)

ground.name = "Raid_Ground"

# Bäume im Ring außerhalb des Spielfelds
def ground_z(x, y):
    ok, loc, n, i = ground.ray_cast(Vector((x, y, 6)), Vector((0, 0, -1)))
    return loc.z if ok else 0.0

props = []
seed = 100
for i in range(34):
    t = i / 34 * 4
    side = int(t) % 4
    u = (t % 1.0) * 2 - 1
    r = rng.uniform(21.5, 25.5)
    x, y = [(u * 24, r), (r, u * 24), (u * 24, -r), (-r, u * 24)][side]
    x += rng.uniform(-1.5, 1.5)
    y += rng.uniform(-1.5, 1.5)
    seed += 1
    # Kameranahe Seite (Blender +x/+y = Unity -x/-z): nur junge, niedrige Bäume, sonst verdecken sie das Spielfeld
    near = side in (0, 1)
    h = rng.uniform(2.4, 3.4) if near else rng.uniform(4.8, 7.2)
    props.append(ld["pine"](f"Raid_Pine{i}", x, y, h, ground_z(x, y) - 0.05, seed))
# einzelne Bäume an der Innenkante
for i, (x, y) in enumerate([(-20.8, -6), (-8, -20.6), (20.5, -14), (-20.4, 15)]):
    seed += 1
    props.append(ld["pine"](f"Raid_PineEdge{i}", x, y, rng.uniform(4.5, 5.8), ground_z(x, y) - 0.05, seed))

# Felsen: Gruppen am Rand, wenige kleine im Feld (ohne Kollision)
for i in range(26):
    ang = rng.uniform(0, math.tau)
    rad = rng.uniform(19.0, 26.0) if i < 18 else rng.uniform(4.0, 18.0)
    x, y = math.cos(ang) * rad, math.sin(ang) * rad
    if ld["dist_to_path"](x, y) < 2.2 and i >= 18:
        continue
    if min(math.hypot(x - 17, y - 17), math.hypot(x + 17, y + 17)) < 6.5:
        continue  # Start und Extraktion bleiben frei
    size = rng.uniform(0.5, 1.2) if i < 18 else rng.uniform(0.18, 0.38)
    props.append(ld["rock"](f"Raid_Rock{i}", x, y, size, ground_z(x, y) - size * 0.1, 200 + i))

# Container und Sandsäcke außerhalb des Spielfelds (Deko)
for i, (x, y, rot) in enumerate([(-24.0, 9.0, 78), (23.5, -11.0, 100), (9.0, 24.0, 12)]):
    root, parts = ld["container"](f"Raid_Container{i}", x, y, math.radians(rot), ground_z(x, y))
    props.append(root)
    props.extend(parts)
for i, (x, y, rot) in enumerate([(21.8, 11.0, 80), (-21.5, -12.5, 98), (-12.0, 21.5, 8)]):
    root = ld["sandbag_stack"](f"Raid_Sandbags{i}", x, y, math.radians(rot), ground_z(x, y), 3, 3)
    props.append(root)

print("raid env: tufts", placed, "| objects", len(bpy.data.objects), "| grass tris", len(grass_me.polygons))

if EXPORT_FBX:
    out = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Environment")
    os.makedirs(out, exist_ok=True)
    for o in bpy.data.objects:
        o.select_set(o.type in ('MESH', 'EMPTY'))
    bpy.context.view_layer.objects.active = ground
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(out, "Raid_Environment.fbx"), use_selection=True,
        object_types={'MESH', 'EMPTY'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', path_mode='STRIP', bake_anim=False)
    print("exported Raid_Environment.fbx")
