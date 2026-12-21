"""Kleine Hilfsbibliothek für den Low-Poly-Stil von Dustline (Blender 4.x).

Konventionen (per Export-Test geprüft)
- Blender: Z oben. Nach FBX-Export und Unity-Import gilt: Unity x = -Blender x, Unity z = -Blender y, Unity y = Blender z.
- Vorne ist Blender -Y (normale Blender-Front-Ansicht) = Unity +Z, die Blickrichtung von Figuren.
- Die Unity-Kamera sitzt bei (-x, -z) und blickt nach (+x, +z). In Blender-Koordinaten heißt das: Die Kamera ist auf der
  +X/+Y-Seite. Gebäude haben ihre Rückwände bei -X und -Y und sind bei +X/+Y offen (Schnittmodell).
- Ursprung von Modellen: Mitte der Grundfläche am Boden.
- Alle Maße in Metern. Weiche Kanten durch Bevel, flache Farben, keine Texturen.
"""
import bpy
import bmesh
import math
from mathutils import Vector
import style  # Stilschalter (tools/blender/style.py); bleibt beim Neuladen von lp erhalten

_mats = {}


def reset():
    """Szene komplett leeren (auch versteckte Objekte)."""
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for block in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for item in list(block):
            if item.users == 0:
                block.remove(item)
    _mats.clear()


def hex_color(h):
    h = h.lstrip('#')
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    # sRGB -> linear, damit die Farbe in Unity gleich aussieht
    f = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (f(r), f(g), f(b), 1.0)


def mat(name, hex_value, rough=0.75, metal=0.0):
    key = name
    if key in _mats:
        return _mats[key]
    hex_value = style.color(name, hex_value)
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = hex_color(hex_value)
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    m.diffuse_color = hex_color(hex_value)
    _mats[key] = m
    return m


def _finish(obj, material, bevel, segments, smooth=True, angle=35):
    if material is not None:
        obj.data.materials.clear()
        obj.data.materials.append(material)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    if bevel and bevel > 0:
        mod = obj.modifiers.new('Bevel', 'BEVEL')
        mod.width = bevel
        mod.segments = segments
        mod.limit_method = 'ANGLE'
        mod.angle_limit = math.radians(40)
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        try:
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
        except Exception:
            bpy.ops.object.shade_smooth()
    obj.select_set(False)
    return obj


def _place(obj, name, loc, rot, parent):
    obj.name = name
    obj.data.name = name
    obj.location = loc
    obj.rotation_euler = tuple(math.radians(a) for a in rot)
    if parent is not None:
        obj.parent = parent  # Position ist relativ zum Elternobjekt (keine Parent-Inverse)
    return obj


def box(name, size, loc, material, bevel=0.02, seg=2, rot=(0, 0, 0), parent=None, smooth=True):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.scale = size
    bpy.ops.object.transform_apply(scale=True)
    _place(o, name, loc, rot, parent)
    return _finish(o, material, bevel, seg, smooth)


def cyl(name, r, h, loc, material, verts=14, bevel=0.01, seg=2, rot=(0, 0, 0), parent=None, r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=h)
    o = bpy.context.active_object
    _place(o, name, loc, rot, parent)
    return _finish(o, material, bevel, seg)


def sphere(name, r, loc, material, segs=14, scale=(1, 1, 1), parent=None, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=max(6, segs // 2), radius=r)
    o = bpy.context.active_object
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    _place(o, name, loc, rot, parent)
    return _finish(o, material, 0, 1)


def wedge(name, size, loc, material, bevel=0.01, rot=(0, 0, 0), parent=None):
    """Keil (Dach): Grundfläche x/y, Höhe z, First entlang y."""
    sx, sy, sz = size
    bm = bmesh.new()
    v = [bm.verts.new(p) for p in [
        (-sx / 2, -sy / 2, 0), (sx / 2, -sy / 2, 0), (sx / 2, sy / 2, 0), (-sx / 2, sy / 2, 0),
        (0, -sy / 2, sz), (0, sy / 2, sz)]]
    for f in [(0, 1, 2, 3), (0, 4, 1), (3, 2, 5), (0, 3, 5, 4), (1, 4, 5, 2)]:
        bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    _place(o, name, loc, rot, parent)
    return _finish(o, material, bevel, 2)


def empty(name, loc=(0, 0, 0), parent=None, rot=(0, 0, 0)):
    o = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(o)
    o.empty_display_size = 0.1
    o.location = loc
    o.rotation_euler = tuple(math.radians(a) for a in rot)
    if parent is not None:
        o.parent = parent
    return o


def descendants(root):
    out = []
    for c in root.children:
        out.append(c)
        out.extend(descendants(c))
    return out


PUFF_PREFIXES = ("Deco_", "Wall_Post")


def puff(obj, d=0.008):
    """Schiebt jeden Punkt um d entlang seiner Normale nach außen. Bündige Zierteile (Latten, Streifen, Pfosten)
    liegen sonst exakt in der Ebene der Fläche darunter und flackern (Z-Fighting)."""
    if obj.type != 'MESH' or obj.get('puffed'):
        return
    me = obj.data
    me.calc_normals() if hasattr(me, 'calc_normals') else None
    for v in me.vertices:
        v.co += v.normal * d
    me.update()
    obj['puffed'] = True


# optional: fn(objects), läuft in export_fbx nach finish/puff, direkt vor dem Schreiben (kit2 fasst dort Teile zusammen)
PRE_EXPORT = None


def export_fbx(path, objects):
    """Exportiert die Objekte (mit Kindern) als FBX für Unity."""
    style.finish(objects)
    for o in objects:
        for d in [o] + list(descendants(o)):
            if d.name.startswith(PUFF_PREFIXES):
                puff(d)
    if PRE_EXPORT is not None:
        PRE_EXPORT(objects)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.select_set(True)
        for d in descendants(o):
            d.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        object_types={'MESH', 'EMPTY'},
        apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=False,
        axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False,
        mesh_smooth_type='FACE' if style.ACTIVE else 'EDGE',
        path_mode='STRIP',
    )


def ellip(name, radii, loc, material, segs=18, parent=None, rot=(0, 0, 0), cut=None, thick=0.0, rings=None):
    """Ellipsoid (weiche Form für Köpfe, Haare, Hüte). cut(x, y, z) -> True löscht den Punkt (lokale Koordinaten).
    thick > 0 macht aus dem Rest eine dünne Schale (Haare, Mützen)."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segs, v_segments=rings or max(8, segs // 2), radius=1.0)
    for v in bm.verts:
        v.co.x *= radii[0]
        v.co.y *= radii[1]
        v.co.z *= radii[2]
    if cut is not None:
        dead = [v for v in bm.verts if cut(v.co.x, v.co.y, v.co.z)]
        bmesh.ops.delete(bm, geom=dead, context='VERTS')
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    _place(o, name, loc, rot, parent)
    if material is not None:
        o.data.materials.append(material)
    if thick > 0:
        mod = o.modifiers.new('Solid', 'SOLIDIFY')
        mod.thickness = thick
        mod.offset = -1
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def torus(name, major, minor, loc, material, parent=None, rot=(0, 0, 0), scale=(1, 1, 1), major_seg=20, minor_seg=8):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor, major_segments=major_seg, minor_segments=minor_seg)
    o = bpy.context.active_object
    o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    _place(o, name, loc, rot, parent)
    return _finish(o, material, 0, 1)


# ---------------- Zusatz für Figuren (v3): kantige Low-Poly-Formen ----------------

# SMOOTH = True: Charakter-Helfer (ico, loft, tube, slab) liefern weiche Normalen und mehr Segmente.
SMOOTH = True


def shade_flat(obj):
    for p in obj.data.polygons:
        p.use_smooth = False


def shade_auto(obj, angle=30):
    """Glatt, aber harte Kanten ab angle Grad (für runde Teile mit wenigen Segmenten)."""
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))
    except Exception:
        bpy.ops.object.shade_smooth()
    obj.select_set(False)


def _shade(obj, flat, angle):
    """flat: harte Facetten. Sonst weich, aber Kanten über angle Grad bleiben scharf (Kappen, Ecken)."""
    if flat:
        shade_flat(obj)
    else:
        shade_auto(obj, angle)


def _obj_from_bm(bm, name, loc, rot, parent, material):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    _place(o, name, loc, rot, parent)
    if material is not None:
        o.data.materials.append(material)
    return o


def ico(name, radii, loc, material, subdiv=2, parent=None, rot=(0, 0, 0), deform=None, keep=None, thick=0.0, flat=None):
    """Ikosphäre (kantiger Ball). deform(v.co) darf Punkte nach dem Skalieren verschieben,
    keep(x, y, z) -> False löscht Flächen, deren Mittelpunkt (lokal) durchfällt. thick > 0: dünne Schale."""
    flat = (not SMOOTH) if flat is None else flat
    if SMOOTH and subdiv >= 2:
        subdiv += 1
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    for v in bm.verts:
        v.co.x *= radii[0]
        v.co.y *= radii[1]
        v.co.z *= radii[2]
        if deform is not None:
            deform(v.co)
    if keep is not None:
        dead = [f for f in bm.faces if not keep(*f.calc_center_median())]
        bmesh.ops.delete(bm, geom=dead, context='FACES')
        loose = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=loose, context='VERTS')
    o = _obj_from_bm(bm, name, loc, rot, parent, material)
    if thick > 0:
        mod = o.modifiers.new('Solid', 'SOLIDIFY')
        mod.thickness = thick
        mod.offset = 1
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    flat = (not SMOOTH) if flat is None else flat
    for p in o.data.polygons:
        p.use_smooth = not flat
    return o


def loft(name, sections, loc, material, parent=None, rot=(0, 0, 0), sides=10, caps=True, flat=None):
    """Körper aus Querschnitten. sections = [(z, rx, ry, cx, cy), ...] von unten nach oben (lokal)."""
    flat = (not SMOOTH) if flat is None else flat
    if SMOOTH:
        sides = min(18, int(sides * 1.6))
    bm = bmesh.new()
    rings = []
    for (z, rx, ry, cx, cy) in sections:
        ring = []
        for i in range(sides):
            a = 2 * math.pi * i / sides + math.pi / sides
            ring.append(bm.verts.new((cx + math.cos(a) * rx, cy + math.sin(a) * ry, z)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]])
    if caps:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _obj_from_bm(bm, name, loc, rot, parent, material)
    _shade(o, flat, 55)
    return o


def tube(name, length, r_top, r_bottom, loc, material, parent=None, rot=(0, 0, 0), sides=8, flat=None, offset=(0, 0)):
    """Kegelstumpf entlang -Z ab dem Ursprung (oben = Gelenk). offset verschiebt das untere Ende in x/y."""
    sec = [(0.0, r_top, r_top, 0, 0), (-length, r_bottom, r_bottom, offset[0], offset[1])]
    return loft(name, sec, loc, material, parent, rot, sides, True, flat)


def slab(name, size, loc, material, parent=None, rot=(0, 0, 0), taper=1.0, bevel=0.0, flat=None):
    """Quader, optional nach oben verjüngt (taper < 1) und mit Fase."""
    sx, sy, sz = size
    bm = bmesh.new()
    t = taper
    pts = [(-sx / 2, -sy / 2, -sz / 2), (sx / 2, -sy / 2, -sz / 2), (sx / 2, sy / 2, -sz / 2), (-sx / 2, sy / 2, -sz / 2),
           (-sx / 2 * t, -sy / 2 * t, sz / 2), (sx / 2 * t, -sy / 2 * t, sz / 2), (sx / 2 * t, sy / 2 * t, sz / 2), (-sx / 2 * t, sy / 2 * t, sz / 2)]
    v = [bm.verts.new(p) for p in pts]
    for f in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        bm.faces.new([v[i] for i in f])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    o = _obj_from_bm(bm, name, loc, rot, parent, material)
    if bevel > 0:
        mod = o.modifiers.new('Bevel', 'BEVEL')
        mod.width = bevel
        mod.segments = 1
        mod.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier=mod.name)
    flat = (not SMOOTH) if flat is None else flat
    _shade(o, flat, 40)
    return o
