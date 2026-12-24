"""Vertragsprüfung alt gegen neu für kit2 (Plan 2026-12-21-prop-kit-neu, Global Constraints).

check(name, old_builder, new_builder, budget) baut beide Props in die aktuelle Szene (Builder ohne Argumente, geben die
Wurzel zurück; old_builder darf None sein = neues Prop) und prüft:
- gleicher Wurzelname (Blender-Suffix .001 wird ignoriert)
- Dreiecke des ausgewerteten Meshes ohne COL_* <= budget
- Grundfläche x/z höchstens ±10 %, Höhe höchstens ±15 % vom alten Prop (mindestens 5 cm Spiel für dünne Teile)
- Ursprung = Mitte der Grundfläche am Boden (5 cm); weicht schon das alte Prop ab, reicht dieselbe Abweichung wie alt
- alle Kinder mit Sondernamen des alten Props gibt es im neuen mit gleichem Namen und Typ (Empty bleibt Empty,
  Anim_* hat ein Mesh darunter)
Rückgabe: dict mit ok, errors, warnings, tris_old/new, size_old/new (Unity x, Höhe, z), special_children.

sheet(pairs, png) rendert je Paar alt (links) und neu (rechts) aus Spielkamera-Sicht (ortho, 50° Neigung, 45° Gieren,
Eevee, warme Sonne, Erdboden, Beschriftung) und setzt die Kacheln zu einem Raster-PNG zusammen.
"""
import math
import os
import re

import bmesh
import bpy
from mathutils import Vector

FOOT_TOL = 0.10
HEIGHT_TOL = 0.15
MIN_TOL = 0.05
ORIGIN_TOL = 0.05
SPECIAL_PREFIX = ("COL_", "Anim_", "Wing_", "Crown", "Deco_Roof", "Deco_Gable")
SPECIAL_EXACT = ("Light", "Door", "Chimney", "Floor", "Wall_Front", "Wall_Back", "Wall_Left", "Wall_Right")


def base(name):
    return re.sub(r"\.\d{3,}$", "", name)


def is_special(name):
    b = base(name)
    return b in SPECIAL_EXACT or b.startswith(SPECIAL_PREFIX)


def is_col(o):
    return base(o.name).startswith("COL_")


def _meshes(root):
    return [o for o in [root] + list(root.children_recursive) if o.type == 'MESH' and not is_col(o)]


def tris(root):
    """Dreiecke des ausgewerteten Meshes ohne COL_*."""
    dg = bpy.context.evaluated_depsgraph_get()
    n = 0
    for o in _meshes(root):
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        me.calc_loop_triangles()
        n += len(me.loop_triangles)
        ev.to_mesh_clear()
    return n


def measure(root):
    """Maße in Unity-Achsen relativ zur Wurzel: size (x, Höhe, z), Mitte der Grundfläche (x, z), Boden (min Höhe)."""
    bpy.context.view_layer.update()
    inv = root.matrix_world.inverted()
    xs, ys, zs = [], [], []
    for o in _meshes(root):
        mw = inv @ o.matrix_world
        for v in o.data.vertices:
            p = mw @ v.co
            xs.append(p.x)
            ys.append(p.y)
            zs.append(p.z)
    if not xs:
        return dict(size=[0.0, 0.0, 0.0], centre=[0.0, 0.0], ground=0.0)
    r = lambda v: round(v, 3)
    return dict(size=[r(max(xs) - min(xs)), r(max(zs)), r(max(ys) - min(ys))],
                centre=[r(-(max(xs) + min(xs)) / 2), r(-(max(ys) + min(ys)) / 2)], ground=r(min(zs)))


def specials(root):
    """{Basisname: {"types": [...], "count": n, "anim_mesh": bool}} für alle Kinder mit Sondernamen."""
    out = {}
    for o in root.children_recursive:
        if not is_special(o.name):
            continue
        e = out.setdefault(base(o.name), {"types": set(), "count": 0, "anim_mesh": False})
        e["types"].add(o.type)
        e["count"] += 1
        if any(c.type == 'MESH' for c in o.children_recursive):
            e["anim_mesh"] = True
    return out


def _call(builder):
    pre = set(bpy.data.objects)
    root = builder()
    if root is None:
        new = [o for o in bpy.data.objects if o not in pre and o.parent is None]
        if not new:
            raise RuntimeError("Builder hat kein Wurzelobjekt erzeugt")
        root = new[0]
    return root


def check(name, old_builder, new_builder, budget=600, keep=False):
    """Baut alt und neu, prüft den Vertrag. keep=True lässt beide in der Szene (dict["roots"] = (alt, neu))."""
    errors, warnings = [], []
    old = _call(old_builder) if old_builder else None
    # alt aus dem Weg, damit neu seinen Namen ohne Suffix bekommt
    if old is not None:
        old.name = "OLD__" + base(old.name)
    new = _call(new_builder)
    res = dict(name=name, budget=budget)
    m_new = measure(new)
    res.update(tris_new=tris(new), size_new=m_new["size"], centre_new=m_new["centre"], ground_new=m_new["ground"])
    sp_new = specials(new)
    if res["tris_new"] > budget:
        errors.append(f"budget: {res['tris_new']} tris > {budget}")
    # Häuser: jede Tür (Empty "Door", mindestens 1,4 m breit) ist frei, nichts sticht durchs Dach
    doors = [o for o in new.children_recursive if base(o.name) == "Door" and o.type == 'EMPTY']
    if doors:
        inv = new.matrix_world.inverted()
        at = [inv @ o.matrix_world.translation for o in doors]
        errors += doorway_errors(new, [(-p.x, -p.y, 1.4) for p in at], 2.3)
        errors += roof_errors(new)
        errors += layer_errors(new)
    if old is not None:
        old_name = old.name[len("OLD__"):]
        if base(new.name) != old_name:
            errors.append(f"root name: '{base(new.name)}' != '{old_name}'")
        m_old = measure(old)
        res.update(tris_old=tris(old), size_old=m_old["size"], centre_old=m_old["centre"], ground_old=m_old["ground"])
        for i, axis, tol in ((0, "footprint x", FOOT_TOL), (2, "footprint z", FOOT_TOL), (1, "height", HEIGHT_TOL)):
            a, b = m_old["size"][i], m_new["size"][i]
            if abs(b - a) > max(tol * a, MIN_TOL):
                pct = (b - a) / a * 100 if a else float("inf")
                errors.append(f"{axis}: {b:.2f} m vs old {a:.2f} m ({pct:+.0f} %, max ±{tol * 100:.0f} %)")
        # Ursprung: Mitte der Grundfläche am Boden; alte Abweichung wird geduldet
        for i, axis in ((0, "x"), (1, "z")):
            c_new, c_old = m_new["centre"][i], m_old["centre"][i]
            ext = m_old["size"][0 if i == 0 else 2]
            if abs(c_new) > ORIGIN_TOL and abs(c_new - c_old) > ORIGIN_TOL + 0.05 * ext:
                errors.append(f"origin {axis}: footprint centre {c_new:+.2f} m off (old {c_old:+.2f} m)")
        if abs(m_new["ground"]) > ORIGIN_TOL and abs(m_new["ground"] - m_old["ground"]) > ORIGIN_TOL:
            errors.append(f"origin y: lowest point {m_new['ground']:+.2f} m (old {m_old['ground']:+.2f} m)")
        sp_old = specials(old)
        missing, wrong = [], []
        for k, e in sp_old.items():
            n = sp_new.get(k)
            if n is None:
                if k.startswith("COL_") and k not in STRUCTURE and "Door" in sp_old:
                    warnings.append(k + ": furniture of the old model")
                    continue
                missing.append(k)
                continue
            if not e["types"] <= n["types"]:
                wrong.append(f"{k} {sorted(n['types'])} (old {sorted(e['types'])})")
            if k.startswith("Anim_") and e["anim_mesh"] and not n["anim_mesh"]:
                wrong.append(f"{k} has no mesh under the pivot")
            if n["count"] != e["count"]:
                warnings.append(f"{k}: {n['count']}x (old {e['count']}x)")
        if missing:
            errors.append("missing special children: " + ", ".join(sorted(missing)))
        if wrong:
            errors.append("special children changed: " + "; ".join(wrong))
        res["special_children"] = dict(old=sorted(sp_old), new=sorted(sp_new), missing=sorted(missing),
                                       added=sorted(set(sp_new) - set(sp_old)))
    else:
        res.update(tris_old=None, size_old=None)
        for i, axis in ((0, "x"), (1, "z")):
            if abs(m_new["centre"][i]) > ORIGIN_TOL:
                errors.append(f"origin {axis}: footprint centre {m_new['centre'][i]:+.2f} m off")
        if abs(m_new["ground"]) > ORIGIN_TOL:
            errors.append(f"origin y: lowest point {m_new['ground']:+.2f} m")
        res["special_children"] = dict(old=[], new=sorted(sp_new), missing=[], added=sorted(sp_new))
    res.update(ok=not errors, errors=errors, warnings=warnings)
    if keep:
        res["roots"] = (old, new)
    else:
        for rt in (old, new):
            if rt is not None:
                remove(rt)
    return res


# was in einer Türöffnung stehen darf: Rahmen, Flügel, Stufen, Boden (und alles, was über der Öffnung hängt)
ABOVE_ROOF = ("Tower", "Deco_Tower", "Deco_Belfry", "Deco_Clock", "Deco_Cross", "Deco_Spire", "Pillar")      # Turm, Stützen im Dach
# Möbel kommen seit den Grundrissen aus kit2/rooms.py, ihre Kollision heißt nicht mehr wie im alten Haus
STRUCTURE = ("COL_Back", "COL_Front", "COL_Left", "COL_Right", "COL_Pillar", "COL_Tower", "COL_Partition", "COL_Pump", "COL_SignPost")
IN_DOORWAY = ("Deco_DoorFrame", "Deco_DoorLeaf", "Deco_Step", "Floor", "Deco_Rug", "Deco_Path")


def _unity_box(root, o):
    """Kleinster Quader des Teils in Unity-Achsen relativ zur Wurzel: (min, max)."""
    m = root.matrix_world.inverted() @ o.matrix_world
    pts = [m @ v.co for v in o.data.vertices]
    ps = [(-p.x, p.z, -p.y) for p in pts]
    return [min(p[i] for p in ps) for i in range(3)], [max(p[i] for p in ps) for i in range(3)]


def doorway_errors(root, doors, height, depth=0.9):
    """Nichts Sichtbares schwebt in einer offenen Tür: Putzflecken, Leisten, Bretter enden am Rahmen. doors = [(x, z der
    Außenwand, Breite)] in der Vorderwand. Geprüft wird der Gang durch die Tür, depth nach innen und nach außen."""
    bpy.context.view_layer.update()
    out = []
    for o in _meshes(root):
        n = base(o.name)
        if n.startswith(IN_DOORWAY) or not o.data.vertices:
            continue
        lo, hi = _unity_box(root, o)
        for x, z, w in doors:
            if hi[0] > x - w / 2 + 0.03 and lo[0] < x + w / 2 - 0.03 and hi[2] > z - depth and lo[2] < z + depth \
                    and hi[1] > 0.13 and lo[1] < height - 0.25:
                out.append(f"{n} floats in the doorway at x {x:g}")
    return out


def roof_errors(root):
    """Nichts vom Erdgeschoss (Vordach, Wandkrone, Schüssel) stößt durch das Dach: über jeder Ecke liegt Dach oder nichts."""
    from mathutils.bvhtree import BVHTree
    bpy.context.view_layer.update()
    inv = root.matrix_world.inverted()
    verts, polys = [], []
    for o in _meshes(root):
        if base(o.name) in ("Deco_Roof", "Deco_Roof_Garage"):
            m, k = inv @ o.matrix_world, len(verts)
            verts += [m @ v.co for v in o.data.vertices]
            polys += [[k + i for i in p.vertices] for p in o.data.polygons]
    if not polys:
        return []
    tree = BVHTree.FromPolygons(verts, polys)
    bad = {}
    for o in _meshes(root):
        n = base(o.name)
        if n.startswith(("Deco_Roof", "Deco_Gable") + ABOVE_ROOF):
            continue
        m = inv @ o.matrix_world
        for v in o.data.vertices:
            p = m @ v.co
            hit = tree.ray_cast(Vector((p.x, p.y, 60.0)), Vector((0, 0, -1)))[0]
            if hit is not None and p.z > hit.z + 0.02:
                bad[n] = max(bad.get(n, 0.0), p.z - hit.z)
    return [f"{n} sticks {d:.2f} m through the roof" for n, d in sorted(bad.items())]


def _lowered(name, lo, hi):
    """Wie weit Unity ein Teil beim Bauen der Karte senkt: MapFloor.DropFor/LiftFor (Boden 0,10 -> 0,02, Teppiche flach
    auf 0,03, Möbel als Ganzes vom Untergrund auf den Boden)."""
    if name.startswith("Room_"):
        return -0.02
    if name.startswith("Floor") and abs(hi - 0.1) < 0.03:
        return 0.08
    if abs(lo - 0.1) < 0.03:
        return hi - 0.03 if hi - lo < 0.06 else lo - 0.02
    if -0.04 < lo < 0.02 and not name.startswith(("Floor", "Wall", "Door", "Deco_Roof", "Deco_Window", "Deco_Plinth")):
        return lo - 0.02
    return 0.0


def layer_errors(root, fine=0.05, apart=0.0009, least=0.03):
    """Zwei Farben in einer Ebene flimmern: nirgends liegen zwei Flächen, die nach oben zeigen, auf gleicher Höhe
    übereinander. Gleiche Prüfung wie MapAudit.Layers, auf den Höhen, die Unity daraus macht. Zweimal: was am Boden zu
    sehen ist (unter Tischplatten hindurch) und was von oben zu sehen ist, wenn das Dach weg ist."""
    bpy.context.view_layer.update()
    inv = root.matrix_world.inverted()
    faces = []
    for o in _meshes(root):
        n = base(o.name)
        if n.startswith(("Deco_Roof", "Deco_Gable")) or not o.data.vertices:
            continue
        lo, hi = _unity_box(root, o)
        drop, m = _lowered(n, lo[1], hi[1]), inv @ o.matrix_world
        o.data.calc_loop_triangles()
        for t in o.data.loop_triangles:
            a, b, c = (m @ o.data.vertices[i].co for i in t.vertices)
            up = (b - a).cross(c - a)
            if up.z < 0.999 * up.length or up.z < 1e-6:
                continue
            mt = o.material_slots[t.material_index].material if o.material_slots else None
            faces.append((a.z - drop, mt.name if mt else "", n, a, b, c))
    found = {}
    # and the same on the floor above, where there is one
    slices = [(-1.0, 0.6), (-1.0, 2.4)] + ([(3.9, 4.6), (3.9, 6.4)] if any(f[2].startswith("Up_") for f in faces) else [])
    for lowest, highest in slices:
        cells = {}
        for y, look, n, a, b, c in faces:
            if not lowest < y <= highest:
                continue
            for i in range(math.ceil((min(a.x, b.x, c.x) - 0.0137) / fine), math.floor((max(a.x, b.x, c.x) - 0.0137) / fine) + 1):
                for k in range(math.ceil((min(a.y, b.y, c.y) - 0.0193) / fine), math.floor((max(a.y, b.y, c.y) - 0.0193) / fine) + 1):
                    x, z = i * fine + 0.0137, k * fine + 0.0193
                    if all((q.x - p.x) * (z - p.y) - (q.y - p.y) * (x - p.x) >= 0 for p, q in ((a, b), (b, c), (c, a))):
                        cells.setdefault((i, k), []).append((y, look, n))
        for (i, k), at in cells.items():
            top = max(at)
            for y, look, n in at:
                if look != top[1] and top[0] - y < apart:
                    e = found.setdefault((" / ".join(sorted((n, top[2]))), highest), [0, -(i * fine), -(k * fine), y])
                    e[0] += 1
                    break
    worst = {}
    for (names, _), e in found.items():
        if e[0] * fine * fine >= least and e[0] > worst.get(names, [0])[0]:
            worst[names] = e
    return [f"{names} lie in one plane: {e[0] * fine * fine:.2f} m2 at height {e[3]:.2f}, e.g. x {e[1]:.1f} z {e[2]:.1f}" for names, e in sorted(worst.items())]


def remove(root):
    for o in list(root.children_recursive) + [root]:
        bpy.data.objects.remove(o, do_unlink=True)


# ================================================================ Vergleichsblatt (Kamera/Bühne aus muster_props.py)

CAM_FWD = Vector((-math.sin(math.radians(45)) * math.cos(math.radians(50)),
                  -math.cos(math.radians(45)) * math.cos(math.radians(50)),
                  -math.sin(math.radians(50)))).normalized()
SCREEN_RIGHT = Vector((-1, 1, 0)).normalized()
GROUND_FWD = Vector((CAM_FWD.x, CAM_FWD.y, 0)).normalized()
TILE = (800, 450)


def _flat_mat(name, hex_value, rough=0.9):
    import lp
    mt = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mt.use_nodes = True
    bsdf = next(n for n in mt.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = lp.hex_color(hex_value)
    bsdf.inputs['Roughness'].default_value = rough
    return mt


def setup_stage(sc, samples=24):
    try:
        sc.render.engine = 'BLENDER_EEVEE_NEXT'
    except TypeError:
        sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = TILE
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    sc.render.film_transparent = False
    try:
        sc.view_settings.view_transform = 'Standard'
        sc.view_settings.look = 'None'
    except TypeError:
        pass
    ee = sc.eevee
    for attr, val in (("taa_render_samples", samples), ("use_gtao", True), ("gtao_distance", 1.5), ("use_shadows", True),
                      ("shadow_ray_count", 2), ("shadow_step_count", 8)):
        if hasattr(ee, attr):
            try:
                setattr(ee, attr, val)
            except Exception:
                pass
    w = bpy.data.worlds.get("Kit2_World") or bpy.data.worlds.new("Kit2_World")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (0.34, 0.41, 0.42, 1.0)
    bg.inputs[1].default_value = 0.7
    sc.world = w
    coll = sc.collection
    ld = bpy.data.lights.new("Kit2_Sun", 'SUN')
    ld.energy = 4.2
    ld.color = (1.0, 0.86, 0.68)
    ld.angle = math.radians(7)
    sun = bpy.data.objects.new("Kit2_Sun", ld)
    coll.objects.link(sun)
    src = (-SCREEN_RIGHT * 0.9 + GROUND_FWD * -0.35 + Vector((0, 0, 1.25))).normalized()
    sun.rotation_euler = (-src).to_track_quat('-Z', 'Y').to_euler()
    bm = bmesh.new()
    bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=2000)
    me = bpy.data.meshes.new("Kit2_Ground")
    bm.to_mesh(me)
    bm.free()
    gnd = bpy.data.objects.new("Kit2_Ground", me)
    me.materials.append(_flat_mat("Kit2_Dirt", "#8C7A5E"))
    coll.objects.link(gnd)
    cd = bpy.data.cameras.new("Kit2_Cam")
    cd.type = 'ORTHO'
    cd.clip_start, cd.clip_end = 0.1, 1000
    cam = bpy.data.objects.new("Kit2_Cam", cd)
    coll.objects.link(cam)
    cam.rotation_euler = CAM_FWD.to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    return cam, sun, gnd


def label(text, loc, size, hex_value="#3A2E22"):
    cu = bpy.data.curves.new("Lbl", 'FONT')
    cu.body = text
    cu.size = size
    cu.align_x = 'CENTER'
    cu.extrude = 0.01
    o = bpy.data.objects.new("Lbl", cu)
    bpy.context.scene.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (0, 0, math.atan2(SCREEN_RIGHT.y, SCREEN_RIGHT.x))
    cu.materials.append(_flat_mat("Kit2_Label_" + hex_value, hex_value))
    return o


def _visible(objs):
    out = []
    for rt in objs:
        for o in [rt] + list(rt.children_recursive):
            if o.type in ('MESH', 'FONT') and not is_col(o):
                out.append(o)
    return out


def frame_camera(cam, objs, pad=1.12):
    bpy.context.view_layer.update()
    rot = cam.rotation_euler.to_matrix()
    rx, uy, fz = rot @ Vector((1, 0, 0)), rot @ Vector((0, 1, 0)), CAM_FWD
    xs, ys, zs = [], [], []
    for o in objs:
        for c in o.bound_box:
            p = o.matrix_world @ Vector(c)
            xs.append(p.dot(rx))
            ys.append(p.dot(uy))
            zs.append(p.dot(fz))
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    w, h = max(xs) - min(xs), max(ys) - min(ys)
    cam.data.ortho_scale = max(w, h * TILE[0] / TILE[1]) * pad
    cam.location = rx * cx + uy * cy + fz * (min(zs) - 100)


def _footprint(root):
    m = measure(root)
    return max(m["size"][0], m["size"][2], 0.3)


def sheet(pairs, png_path, cols=3, samples=24):
    """pairs: [(titel, alt_wurzel oder None, neu_wurzel, ok), ...]. Rendert je Paar eine Kachel und setzt sie zum Raster
    png_path zusammen. COL_* wird nicht gerendert. Die Wurzeln werden dafür verschoben und gedreht (Front zur Kamera)."""
    import numpy as np
    import style
    sc = bpy.context.scene
    cam, sun, gnd = setup_stage(sc, samples)
    tmp_dir = os.path.join(os.path.dirname(png_path), "_tiles")
    os.makedirs(tmp_dir, exist_ok=True)
    roots = [rt for _, o, n, _ in pairs for rt in (o, n) if rt is not None]
    for rt in roots:
        for o in [rt] + list(rt.children_recursive):
            if is_col(o):
                o.hide_render = True
        style.finish([rt])
    tiles = []
    for i, (title, old, new, ok) in enumerate(pairs):
        site = Vector((i * 200.0, 0, 0))
        fo = _footprint(old) if old else 0.0
        fn = _footprint(new)
        d = (max(fo, fn) * 0.62 + 0.4) if old else 0.0
        placed = []
        for side, rt, txt in ((-1, old, "alt"), (1, new, "neu")):
            if rt is None:
                continue
            rt.location = site + SCREEN_RIGHT * side * d
            rt.rotation_euler = (0, 0, math.radians(180))
            placed.append(rt)
        s = max(fo, fn)
        lbl = []
        if old:
            for side, txt in ((-1, "alt"), (1, "neu")):
                lbl.append(label(txt, site + SCREEN_RIGHT * side * d + GROUND_FWD * -(s * 0.7 + 0.3) + Vector((0, 0, 0.01)),
                                 0.18 * s + 0.12))
        lbl.append(label(title, site + GROUND_FWD * -(s * 0.7 + 0.3 + 0.3 * s + 0.35) + Vector((0, 0, 0.01)),
                         0.16 * s + 0.12, "#2E4A2A" if ok else "#8A1E1E"))
        for o in list(sc.objects):
            if o.type in ('MESH', 'FONT', 'EMPTY'):
                o.hide_render = True
        show = _visible(placed) + lbl
        for o in show:
            o.hide_render = False
        gnd.hide_render = False
        frame_camera(cam, show)
        path = os.path.join(tmp_dir, f"tile_{i:03d}.png")
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        tiles.append(path)
    # Raster zusammensetzen (numpy, Zeilen in Blender von unten nach oben)
    tw, th = TILE
    n = len(tiles)
    cols = max(1, min(cols, n))
    rows = (n + cols - 1) // cols
    canvas = np.ones((rows * th, cols * tw, 4), dtype=np.float32)
    canvas[..., :3] = 0.2
    for i, path in enumerate(tiles):
        img = bpy.data.images.load(path)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(th, tw, 4)
        bpy.data.images.remove(img)
        r, c = divmod(i, cols)
        y0 = (rows - 1 - r) * th
        canvas[y0:y0 + th, c * tw:(c + 1) * tw] = px
        canvas[y0:y0 + th, c * tw:c * tw + 2, :3] = 0.15
        canvas[y0:y0 + 2, c * tw:(c + 1) * tw, :3] = 0.15
        os.remove(path)
    try:
        os.rmdir(tmp_dir)
    except OSError:
        pass
    out = bpy.data.images.new("Kit2_Sheet", cols * tw, rows * th, alpha=True)
    out.pixels.foreach_set(canvas.ravel())
    out.filepath_raw = png_path
    out.file_format = 'PNG'
    out.save()
    bpy.data.images.remove(out)
    print("sheet", png_path, n, "tiles")
    return png_path
