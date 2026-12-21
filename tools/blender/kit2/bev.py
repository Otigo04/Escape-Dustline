"""Bevel-Bauteile für das neue Prop-Kit (kit2), portiert aus muster_props.py (gleicher Bevel, gleicher Look).

Konvention wie in make_suburbs_kit.py:
- Alle Maße und Punkte in Unity-Koordinaten: x rechts, y oben, z vorne. U() rechnet nach Blender um.
- Größen als (x, Höhe, z). Rotationen als Unity-Euler in Grad (rot=(x, y, z)) oder nur Gieren (rot_y).
- Material über mat(key, hex) = make_suburbs_kit.M (Palette, style.ACTIVE verwittert wie im Kit).
- parent ist Pflicht (Wurzel-Empty des Props oder ein Pivot aus grp()). Position ist relativ zum Parent.
- Flach schattiert, Bevel 1 Segment nur an Kanten über 30° (Zylinder 50°).

tone: Funktion f(face) -> Index in die Materialliste. face.normal und face.center in Unity-Achsen (y oben, z vorne),
face.index ist der Flächenindex. Beispiel: tone=lambda f: 1 if f.normal.y < -0.5 else 0 (Unterseite dunkel).

Beispiel (in einer Familien-Datei, siehe TEMPLATE.md):
    from kit2 import bev
    from kit2.bev import mat, box, cyl
    def Bush(r):
        g = [mat("leaf_d", "#344F24"), mat("leaf", "#4F7A30"), mat("leaf_l", "#7A9E40")]
        bev.blob("Clump", (0.6, 0.45, 0.6), (0, 0.42, 0), g, r, seed=11)

Muster-Code (Blender Z oben, vorne = -Y) umrechnen: loc (x, y, z) -> center (-x, z, -y); size (x, y, z) -> (x, z, y);
prism-Profil (y, z) -> (-y, z); loft-Ring (z, r, dx, dy) -> (z, r, -dx, -dy); Normale n.z -> f.normal.y.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if _dir not in sys.path:
    sys.path.insert(0, _dir)
import make_suburbs_kit as kit  # noqa: E402  (nur Hilfen, baut nichts beim Import)

U = kit.U


def mat(key, hex_value):
    """Flaches Palettenmaterial (gleiches Namensschema wie das Kit: Mat_Sub_<key>)."""
    return kit.M(key, hex_value)


def conv(rot):
    """Unity-Euler (Grad; Unity dreht Z, dann X, dann Y) -> Blender-Euler. Wie make_suburbs_life.conv."""
    rx, ry, rz = (math.radians(a) for a in rot)
    r = Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X') @ Matrix.Rotation(rz, 3, 'Z')
    p = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))
    return (p @ r @ p.transposed()).to_euler('XYZ')


def _rot(rot, rot_y):
    if rot is not None:
        return conv(rot)
    return conv((0, rot_y, 0)) if rot_y else (0.0, 0.0, 0.0)


class Face:
    """Fläche für tone(): Normale und Mitte in Unity-Achsen (lokal zum Bauteil)."""
    __slots__ = ("normal", "center", "index")

    def __init__(self, p):
        n, c = p.normal, p.center
        self.normal = Vector((-n.x, n.z, -n.y))
        self.center = Vector((-c.x, c.z, -c.y))
        self.index = p.index


# ---------------------------------------------------------------- Kern (wie muster_props)

def _bevel(bm, width, angle=30):
    if width <= 0:
        return
    edges = [e for e in bm.edges if e.is_manifold and e.calc_face_angle(0) > math.radians(angle)]
    if edges:
        bmesh.ops.bevel(bm, geom=edges, offset=width, segments=1, affect='EDGES', profile=0.5, clamp_overlap=True)


def _obj(name, bm, mats, center, rot, parent, tone=None, blender_loc=None):
    if parent is None:
        raise ValueError("kit2.bev: parent fehlt für " + name)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    colls = parent.users_collection
    (colls[0] if colls else bpy.context.collection).objects.link(o)
    o.location = blender_loc if blender_loc is not None else U(*center)
    o.rotation_euler = rot
    o.parent = parent  # Position relativ zum Parent (keine Parent-Inverse), wie lp._place
    mats = mats if isinstance(mats, (list, tuple)) else [mats]
    for mt in mats:
        me.materials.append(mt)
    for p in me.polygons:
        p.use_smooth = False
        if tone is not None and len(mats) > 1:
            p.material_index = max(0, min(len(mats) - 1, tone(Face(p))))
    return o


# ---------------------------------------------------------------- Bauteile

def box(name, size, center, mat, parent, bevel=0.02, rot_y=0.0, rot=None, taper=1.0, tone=None):
    """Quader, size = (x, Höhe, z), Mitte bei center. taper < 1 verjüngt die Oberseite."""
    sx, sy, sz = size
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= sx
        v.co.y *= sz
        v.co.z *= sy
        if v.co.z > 0 and taper != 1.0:
            v.co.x *= taper
            v.co.y *= taper
    _bevel(bm, min(bevel, 0.4 * min(size)))
    return _obj(name, bm, mat, center, _rot(rot, rot_y), parent, tone)


def cyl(name, r, h, center, mat, parent, verts=8, r2=None, bevel=0.0, rot_y=0.0, rot=None, caps=True, tone=None):
    """Zylinder/Kegel, Achse senkrecht (Unity y). r2 = oberer Radius. Liegend: rot=(0, 0, 90) (Achse x)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=caps, cap_tris=False, segments=verts, radius1=r,
                          radius2=r if r2 is None else max(r2, 0.0), depth=h)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    _bevel(bm, min(bevel, 0.3 * r), angle=50)
    return _obj(name, bm, mat, center, _rot(rot, rot_y), parent, tone)


def prism(name, prof, hw, center, mat, parent, bevel=0.0, rot_y=0.0, rot=None, tone=None):
    """Profil [(z, y), ...] (z vorne, y oben) entlang x extrudiert.
    hw: halbe Breite, Zahl oder (hw_unten, hw_oben, y_unten, y_oben) für eine Verjüngung nach oben."""
    def half(y):
        if not isinstance(hw, tuple):
            return hw
        a, b, y0, y1 = hw
        t = 0.0 if y1 == y0 else max(0.0, min(1.0, (y - y0) / (y1 - y0)))
        return a + (b - a) * t
    bm = bmesh.new()
    left = [bm.verts.new((-half(y), -z, y)) for z, y in prof]
    right = [bm.verts.new((half(y), -z, y)) for z, y in prof]
    bm.faces.new(right)
    bm.faces.new(list(reversed(left)))
    n = len(prof)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([left[i], left[j], right[j], right[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    _bevel(bm, bevel)
    return _obj(name, bm, mat, center, _rot(rot, rot_y), parent, tone)


def blob(name, radii, center, mats, parent, seed=0, jit=0.14, subdiv=2, rot=None, squash_below=None):
    """Kantiger Klumpen (Ikosphäre mit Versatz), radii = (x, Höhe, z). mats = [dunkel, mittel, hell]: Töne nach
    Flächenneigung. squash_below (lokale Höhe, negativ): darunter flach gedrückt (sitzt auf dem Boden)."""
    rng = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    rx, ry, rz = radii
    for v in bm.verts:
        k = 1.0 + rng.uniform(-jit, jit)
        v.co.x *= rx * k
        v.co.y *= rz * k
        v.co.z *= ry * k
        if squash_below is not None and v.co.z < squash_below:
            v.co.z = squash_below + (v.co.z - squash_below) * 0.35
    trng = random.Random(seed + 99)

    def tone(f):
        ny = f.normal.y + trng.uniform(-0.12, 0.12)
        return 0 if ny < -0.1 else (2 if ny > 0.55 else 1)
    return _obj(name, bm, mats, center, _rot(rot, 0.0), parent, tone)


def patch(name, r, center, mat, parent, n=7, seed=0, h=0.03):
    """Flacher, unregelmäßiger Fladen am Boden (loses Heu, Laub, Erde). center = Mitte am Boden."""
    rng = random.Random(seed)
    bm = bmesh.new()
    vs = [bm.verts.new((math.cos(2 * math.pi * i / n) * r * rng.uniform(0.6, 1.15),
                        math.sin(2 * math.pi * i / n) * r * rng.uniform(0.6, 1.15), 0.0)) for i in range(n)]
    f = bm.faces.new(vs)
    ext = bmesh.ops.extrude_face_region(bm, geom=[f])
    for v in [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]:
        v.co.z = h
        v.co.x *= 0.9
        v.co.y *= 0.9
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat, center, (0.0, 0.0, 0.0), parent)


def loft(name, rings, center, mat, parent, sides=6, tone=None):
    """Stamm/Röhre: rings = [(y, r, dx, dz), ...] von unten nach oben, Versatz dx/dz in Unity-Achsen."""
    bm = bmesh.new()
    rs = []
    for y, r, dx, dz in rings:
        rs.append([bm.verts.new((-dx + math.cos(2 * math.pi * i / sides) * r, -dz + math.sin(2 * math.pi * i / sides) * r, y))
                   for i in range(sides)])
    for k in range(len(rs) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            bm.faces.new([rs[k][i], rs[k][j], rs[k + 1][j], rs[k + 1][i]])
    bm.faces.new(rs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return _obj(name, bm, mat, center, (0.0, 0.0, 0.0), parent, tone)


def seg(name, p0, p1, w, h, mat, parent, bevel=0.0):
    """Quader von p0 nach p1 (Unity-Punkte), Querschnitt w (quer) x h (hoch)."""
    a, b = Vector(U(*p0)), Vector(U(*p1))
    d = b - a
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= w
        v.co.y *= d.length
        v.co.z *= h
    _bevel(bm, min(bevel, 0.4 * min(w, h, d.length)))
    o = _obj(name, bm, mat, None, (0.0, 0.0, 0.0), parent, blender_loc=(a + b) / 2)
    o.rotation_euler = d.to_track_quat('Y', 'Z').to_euler()
    return o


# ---------------------------------------------------------------- Gruppen, Boden, Vorschau

def grp(name, parent, center=(0, 0, 0), rot_y=0.0, rot=None):
    """Empty als Pivot (für Anim_*, Wing_*, Crown*-Gruppen, Light). Kinder hängen relativ darunter."""
    o = bpy.data.objects.new(name, None)
    colls = parent.users_collection if parent is not None else ()
    (colls[0] if colls else bpy.context.collection).objects.link(o)
    o.empty_display_size = 0.1
    o.location = U(*center)
    o.rotation_euler = _rot(rot, rot_y)
    o.parent = parent
    return o


def descendants(root):
    return list(root.children_recursive)


def settle(group):
    """Setzt eine (gedrehte) Gruppe so, dass ihr tiefster Mesh-Punkt auf dem Boden liegt (wie make_suburbs_life.settle)."""
    bpy.context.view_layer.update()
    pts = [(o.matrix_world @ v.co).z for o in group.children_recursive if o.type == 'MESH' for v in o.data.vertices]
    if pts:
        group.location.z -= min(pts)


def finish(root):
    """Vorschau wie im Export: flache Schattierung + 1 cm Versatz (style.finish). lp.export_fbx macht das selbst,
    also nur für Renders aufrufen, nicht vor dem Export."""
    import style
    style.finish([root])
