"""One look for all item icons: rounded parts, soft light from the upper left, thin dark outline. Used by make_item_icons.py.

Import this module before make_goods2 / make_gadgets / make_industrial_gear: it replaces their part builders (box, cyl,
prism, blob, pipe ...) by fine versions, so every model that is built from them comes out clean without being changed.
The game models are exported from the original scripts and stay low poly.
Unity axes everywhere (x right, y up, z front), like kit2/bev.py.
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, HERE)
import lp  # noqa: E402
from kit2 import bev  # noqa: E402

FINE = 36


def smooth(me, angle=36):
    for p in me.polygons:
        p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(angle))


_obj0 = bev._obj


def _obj(name, bm, mats, center, rot, parent, tone=None, blender_loc=None):
    o = _obj0(name, bm, mats, center, rot, parent, tone, blender_loc)
    smooth(o.data)
    return o


def _bevel(bm, width, angle=30):
    if width <= 0:
        return
    edges = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > math.radians(angle)]
    if edges:
        bmesh.ops.bevel(bm, geom=edges, offset=width, segments=3, affect='EDGES', profile=0.5, clamp_overlap=True)


_cyl0, _box0, _prism0, _loft0 = bev.cyl, bev.box, bev.prism, bev.loft


def cyl(name, r, h, center, mat, parent, verts=8, r2=None, bevel=None, rot_y=0.0, rot=None, caps=True, tone=None):
    """verts <= 6 stays an edged part (nut, gem), everything else is round."""
    if bevel is None or bevel == 0.0:
        bevel = min(0.12 * r, 0.12 * h, 0.012) if caps and (r2 is None or r2 > 0.02) else 0.0
    return _cyl0(name, r, h, center, mat, parent, verts if verts <= 6 else FINE, r2, min(bevel, 0.3 * h), rot_y, rot, caps, tone)


def box(name, size, center, mat, parent, bevel=0.02, rot_y=0.0, rot=None, taper=1.0, tone=None):
    if bevel == 0:
        bevel = 0.08 * min(size)
    return _box0(name, size, center, mat, parent, bevel, rot_y, rot, taper, tone)


def loft(name, rings, center, mat, parent, sides=6, tone=None):
    return _loft0(name, rings, center, mat, parent, sides if sides <= 6 else FINE, tone)


def blob(name, radii, center, mats, parent, seed=0, jit=0.14, subdiv=2, rot=None, squash_below=None):
    """Round and even: one color, the light does the rest."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4, radius=1.0)
    rx, ry, rz = radii
    for v in bm.verts:
        v.co = Vector((v.co.x * rx, v.co.y * rz, v.co.z * ry))
        if squash_below is not None and v.co.z < squash_below:
            v.co.z = squash_below + (v.co.z - squash_below) * 0.35
    mt = mats[len(mats) // 2] if isinstance(mats, (list, tuple)) else mats
    return _obj(name, bm, mt, center, bev._rot(rot, 0.0), parent)


bev._obj, bev._bevel = _obj, _bevel
bev.cyl, bev.box, bev.loft, bev.blob = cyl, box, loft, blob
prism = bev.prism
U = bev.U

import make_industrial_gear as gear  # noqa: E402

_pipe0 = gear.pipe


def curve(pts, steps=6, closed=False):
    """Catmull-Rom through the points."""
    p = [Vector(q) for q in pts]
    n = len(p)
    out = []
    for i in range(n if closed else n - 1):
        a, b, c, d = (p[(i + k) % n] if closed else p[max(0, min(n - 1, i + k))] for k in (-1, 0, 1, 2))
        for s in range(steps):
            t = s / steps
            out.append(tuple(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    if not closed:
        out.append(tuple(p[-1]))
    return out


def pipe(name, pts, r, mat_, parent, sides=5, closed=False, soft=True):
    if soft and (5 if closed else 3) <= len(pts) <= 16:      # four closed points are a frame with corners
        pts = curve(pts, 6 if len(pts) < 9 else 3, closed)
    o = _pipe0(name, pts, r, mat_, parent, 14, closed)
    smooth(o.data, 50)
    return o


def ring(name, major, minor, center, mat_, parent, axis='y', segs=10, sides=4):
    cx, cy, cz = center
    pts = []
    for i in range(48):
        a = 2 * math.pi * i / 48
        c, s = math.cos(a) * major, math.sin(a) * major
        pts.append({'y': (cx + c, cy, cz + s), 'z': (cx + c, cy + s, cz), 'x': (cx, cy + c, cz + s)}[axis])
    return pipe(name, pts, minor, mat_, parent, closed=True, soft=False)


_shell0 = gear.shell


def shell(name, rows, mat_, parent, n=10, a0=-180, a1=180, thick=0.0, cap=False, tone=None):
    return _shell0(name, rows, mat_, parent, max(n, 32), a0, a1, thick, cap, tone)


gear.pipe, gear.ring, gear.shell = pipe, ring, shell
FWD, SIDE = gear.FWD, gear.SIDE
m = gear.m


def lathe(name, prof, center, mat_, parent, rot=None, n=40):
    """Turned part: profile [(radius, y), ...] from bottom to top, closed at both ends."""
    bm = bmesh.new()
    rs = [[bm.verts.new((math.cos(2 * math.pi * i / n) * max(r, 1e-4), math.sin(2 * math.pi * i / n) * max(r, 1e-4), y)) for i in range(n)] for r, y in prof]
    for a, b in zip(rs, rs[1:]):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([a[i], a[j], b[j], b[i]])
    bm.faces.new(list(reversed(rs[0])))
    bm.faces.new(rs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat_, center, bev._rot(rot, 0.0), parent)


def plate(name, outline, depth, center, mat_, parent, bevel=0.006, rot=None, holes=()):
    """Flat part: outline [(x, y), ...] seen from the front, depth along z. Outline may be concave."""
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions, cu.fill_mode = '2D', 'BOTH'
    cu.extrude, cu.bevel_depth, cu.bevel_resolution, cu.offset = max(depth / 2 - bevel, 0.0002), bevel, 2, -bevel
    for ol in (outline, *holes):
        sp = cu.splines.new('POLY')
        sp.points.add(len(ol) - 1)
        for q, (x, y) in zip(sp.points, ol):
            q.co = (x, y, 0, 1)
        sp.use_cyclic_u = True
    tmp = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp, do_unlink=True)
    bm = bmesh.new()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    for v in bm.verts:                      # curve plane (x, y) with depth z -> Blender axes of bev (-x, -z, y)
        v.co = Vector((-v.co.x, -v.co.z, v.co.y))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.material_index = 0
    return _obj(name, bm, mat_, center, bev._rot(rot, 0.0), parent)


def rrect(w, h, r, n=6, cx=0.0, cy=0.0):
    """Rounded rectangle outline."""
    out = []
    for sx, sy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            out.append((cx + sx * (w / 2 - r) + math.cos(a) * r, cy + sy * (h / 2 - r) + math.sin(a) * r))
    return out


def disc(r, n=32, cx=0.0, cy=0.0, a0=0.0):
    return [(cx + math.cos(math.radians(a0 + 360 * i / n)) * r, cy + math.sin(math.radians(a0 + 360 * i / n)) * r) for i in range(n)]


def text(name, body, size, center, mat_, parent, depth=0.004, rot=None, bold=True):
    cu = bpy.data.curves.new(name, 'FONT')
    cu.body, cu.size, cu.extrude = body, size, depth / 2
    cu.align_x, cu.align_y = 'CENTER', 'CENTER'
    if bold:
        cu.offset = size * 0.018
    tmp = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    bpy.data.objects.remove(tmp, do_unlink=True)
    bm = bmesh.new()
    bm.from_mesh(me)
    bpy.data.meshes.remove(me)
    for v in bm.verts:                      # the viewer stands at +z, so unity x runs to the left of the picture: letters are not turned
        v.co = Vector((v.co.x, -v.co.z, v.co.y))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.material_index = 0
    return _obj(name, bm, mat_, center, bev._rot(rot, 0.0), parent)


# ---------------------------------------------------------------- colors

# name -> (hex, roughness, metallic)
TONES = {}
CLEAR = {}      # name -> (hex, alpha)


def tone(key, hex_value, rough=0.62, metal=0.0):
    TONES[key] = (hex_value, rough, metal)


def c(key):
    """Material by name: own tones first, then the shared palette, then glow."""
    if key in CLEAR:
        return glass(key, *CLEAR[key])
    if key in TONES:
        h, r, k = TONES[key]
        return lp.mat("Ico_" + key, h, r, k)
    return m(key)


def glass(key, hex_value, alpha=0.35):
    """See-through part."""
    mt = lp.mat("Clear_" + key, hex_value, 0.08)
    b = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Alpha'].default_value = alpha
    try:
        mt.surface_render_method = 'BLENDED'
    except (AttributeError, TypeError):
        pass
    return mt


METAL = ("steel", "silver", "gold", "brass", "gun", "copper", "metal", "tin", "iron", "chrome", "barrel")


def polish(mt):
    """Loaded and shared materials get a finish by their name."""
    if not mt.use_nodes or mt.name.startswith(("Ico_", "Clear_")):
        return
    b = next((n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b is None:
        return
    low = mt.name.lower()
    if "glow" in low:
        if b.inputs['Emission Strength'].default_value <= 0:
            b.inputs['Emission Color'].default_value = b.inputs['Base Color'].default_value
        b.inputs['Emission Strength'].default_value = 0.75
        return
    if any(k in low for k in METAL):
        b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = 0.35, 0.38
    else:
        b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = 0.0, 0.6


# ---------------------------------------------------------------- picture

GOODS_VIEW, GUN_VIEW = (-0.42, -1.0, 0.45), (-1.0, -0.4, 0.42)


def stage(size):
    sc = bpy.context.scene
    for e in ('BLENDER_EEVEE_NEXT', 'BLENDER_EEVEE'):
        try:
            sc.render.engine = e
            break
        except TypeError:
            continue
    sc.eevee.taa_render_samples = 24
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA'
    sc.view_settings.view_transform = 'Standard'
    w = sc.world or bpy.data.worlds.new("World")
    sc.world = w
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = (0.80, 0.86, 0.95, 1), 0.62
    return sc


def lights(q, center, r):
    """Fixed to the camera, so that all icons are lit alike: warm key upper left, cool rim right, soft fill below."""
    for name, d, power, color, soft in (("Key", (-0.75, 0.95, 0.9), 2.7, (1.0, 0.95, 0.87), 0.35), ("Rim", (1.0, 0.45, -0.35), 1.7, (0.75, 0.87, 1.0), 0.3),
                                        ("Fill", (0.6, -0.5, 1.0), 0.55, (0.92, 0.95, 1.0), 0.6)):
        ld = bpy.data.lights.new(name, 'SUN')
        ld.energy, ld.color, ld.angle = power, color, soft
        o = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(o)
        o.rotation_euler = (q @ Vector(d).normalized()).to_track_quat('Z', 'Y').to_euler()


def refine(o, width):
    """A loaded low poly part: welded, edges broken, soft shading with firm corners."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=width * 0.02)
    bm.to_mesh(o.data)
    bm.free()
    if o.data.has_custom_normals:
        bpy.context.view_layer.objects.active = o
        with bpy.context.temp_override(object=o, active_object=o):
            bpy.ops.mesh.customdata_custom_splitnormals_clear()
    smooth(o.data, 28)
    mod = o.modifiers.new("Soft", 'BEVEL')
    mod.width, mod.segments, mod.limit_method, mod.angle_limit = width, 2, 'ANGLE', math.radians(28)
    mod.harden_normals = False


def shoot(root, path, size=512, view=None, roll=0.0, fill=0.93, soften=False):
    """Photographs everything below root: fills the frame, adds the outline."""
    sc = stage(size)
    bpy.context.view_layer.update()
    meshes = [o for o in root.children_recursive if o.type == 'MESH' and len(o.data.vertices)]
    for o in meshes:
        for s in o.material_slots:
            if s.material:
                polish(s.material)
    q = (-Vector(view or GOODS_VIEW)).normalized().to_track_quat('-Z', 'Y').to_matrix() @ Matrix.Rotation(math.radians(-roll), 3, 'Z')
    pts = np.array([q.transposed() @ (o.matrix_world @ v.co) for o in meshes for v in o.data.vertices])
    lo, hi = pts.min(0), pts.max(0)
    span = max(hi[0] - lo[0], hi[1] - lo[1])
    if soften:
        for o in meshes:
            k = max(abs(x) for x in o.matrix_world.to_scale())
            refine(o, span * 0.0035 / max(k, 1e-6))
    cd = bpy.data.cameras.new("IconCam")
    cd.type, cd.ortho_scale, cd.clip_end = 'ORTHO', span / fill, 1000
    cam = bpy.data.objects.new("IconCam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.rotation_euler = q.to_euler()
    cam.location = q @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] + 2))
    lights(q, None, span)
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    finish(path, size)


def grow(a, n):
    big = a
    for i in range(n):
        p = np.pad(big, 1)
        big = np.max([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]], axis=0)
        if i % 2:
            p = np.pad(big, 1)
            big = np.max([big, p[:-2, :-2], p[2:, 2:], p[:-2, 2:], p[2:, :-2]], axis=0)
    return big


def finish(path, size):
    img = bpy.data.images.load(path)
    px = np.empty(size * size * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(size, size, 4)
    a = px[..., 3]
    rgb = np.where(a[..., None] > 0, px[..., :3], 0)
    grey = rgb.mean(axis=2, keepdims=True)
    rgb = np.clip(grey + (rgb - grey) * 1.12, 0, 1)
    solid = np.clip(a * 1.6, 0, 1)
    big = grow(solid, max(2, round(size / 110)))
    line = np.array([0.07, 0.075, 0.09], dtype=np.float32)
    # see-through parts lie on a pale ground, only the rim of the picture blends into the outline
    p = np.pad(a, 2)
    inside = np.min([p[2 + dy:2 + dy + size, 2 + dx:2 + dx + size] for dy in (-2, 0, 2) for dx in (-2, 0, 2)], axis=0) > 0.12
    ground = np.where(inside[..., None], np.array([0.60, 0.70, 0.75], dtype=np.float32), line)
    out = np.empty_like(px)
    out[..., :3] = rgb * a[..., None] + ground * (1 - a[..., None])
    out[..., 3] = np.maximum(a, big)
    img.pixels.foreach_set(out.ravel())
    img.filepath_raw, img.file_format = path, 'PNG'
    img.save()
    bpy.data.images.remove(img)
