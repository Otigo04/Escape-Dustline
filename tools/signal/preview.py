"""Draws Signal Mountain from the JSON of tools/signal/dump.sh, without the Unity editor.

    blender -b --factory-startup --python tools/signal/preview.py -- <signal.json> <out.png> [--at=x,z] [--size metres] [--roofs 0] [--res 1600x1000] [--top] [--shots=name:x,y,z;...]

--shots draws many places in one go: out.png becomes out_<name>.png, y is the height looked at.

Camera like in the game: from (-x, -z), 50 degrees down. The models are the exported FBX files of Art/Models/Signal.
"""
import argparse
import json
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "blender"))
import lp  # noqa: E402

KIT = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Assets", "_Project", "Art", "Models", "Signal")
U = lambda x, y, z: (-x, -z, y)          # Unity to Blender, as in tools/blender/kit2/bev.py
GROUND = ("#8E9C66", "#98A56D", "#A3A97C", "#ABAA8B", "#B4B1A0")


def mat(name, color, rough=1.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        b.inputs['Base Color'].default_value = lp.hex_color(color)
        b.inputs['Roughness'].default_value = rough
    return m


def mesh(name, verts, tris, material):
    me = bpy.data.meshes.new(name)
    me.from_pydata([U(*v) for v in verts], [], [tuple(tris[i:i + 3]) for i in range(0, len(tris), 3)])
    me.materials.append(material)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return o


def strip(name, pts, width, lift, material):
    v, t = [], []
    for i, p in enumerate(pts):
        a, b = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
        d = Vector((b[0] - a[0], b[2] - a[2])).normalized()
        w = width / 2 * (1 + .09 * math.sin(i * 1.7) + .06 * math.sin(i * .6))
        v += [(p[0] - d.y * w, p[1] + lift, p[2] + d.x * w), (p[0] + d.y * w, p[1] + lift, p[2] - d.x * w)]
        if i:
            k = i * 2
            t += [k - 2, k, k - 1, k - 1, k, k + 1]
    for p in (pts[0], pts[-1]):                      # round ends, as in the game
        k = len(v)
        v += [(p[0], p[1] + lift, p[2])] + [(p[0] + math.cos(math.pi * q / 8) * width / 2, p[1] + lift, p[2] + math.sin(math.pi * q / 8) * width / 2) for q in range(16)]
        t += [z for q in range(16) for z in (k, k + 1 + (q + 1) % 16, k + 1 + q)]
    return mesh(name, v, t, material)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("data")
    ap.add_argument("out")
    ap.add_argument("--at", default="0,0")
    ap.add_argument("--size", type=float, default=300)
    ap.add_argument("--roofs", type=int, default=1)
    ap.add_argument("--res", default="1600x1000")
    ap.add_argument("--samples", type=int, default=16)
    ap.add_argument("--top", action="store_true")
    ap.add_argument("--shots", default="")
    words = sys.argv[sys.argv.index("--") + 1:]
    # argparse takes "-18,26" for an option
    for i in range(len(words) - 1, 0, -1):
        if words[i - 1] == "--at":
            words[i - 1:i + 1] = ["--at=" + words[i]]
    a = ap.parse_args(words)
    data = json.load(open(a.data))
    cx, cz = (float(q) for q in a.at.split(","))
    shots = [(name, *(float(q) for q in at.split(","))) for name, at in (w.split(":") for w in a.shots.split(";") if w)] or [("", cx, 8, cz)]
    near = lambda p: any(abs(p[0] - x) < a.size * .9 and abs(p[2] - z) < a.size * .9 for _, x, _, z in shots)
    lp.reset()
    for i, level in enumerate(data["levels"]):
        mesh(f"Level{i}", level["v"], level["t"], mat(f"Ground{i}", GROUND[i]))
    mesh("Slopes", data["slopes"]["v"], data["slopes"]["t"], mat("Slope", "#A79C80"))
    mesh("Faces", data["faces"]["v"], data["faces"]["t"], mat("Rock", "#4A5563"))
    mesh("Outside", data["outside"]["v"], data["outside"]["t"], mat("Ground3", GROUND[3]))
    shapes = {}
    for i, (kind, at, rx, rz) in enumerate(data["patches"]):
        v, t = shapes.setdefault(kind, ([], []))
        k, n, f = len(v), 14, i * 2.4
        v.append((at[0], at[1] + .004 + kind * .003, at[2]))
        for q in range(n):
            w = 2 * math.pi * q / n
            g = 1 + .16 * math.sin(2 * w + f) + .1 * math.sin(3 * w + f * 1.7)
            v.append((at[0] + math.cos(w) * rx * g, at[1] + .004 + kind * .003, at[2] + math.sin(w) * rz * g))
        t += [z for q in range(n) for z in (k, k + 1 + (q + 1) % n, k + 1 + q)]
    for kind, (v, t) in shapes.items():
        mesh(f"Patch{kind}", v, t, mat(f"Patch{kind}", ("#97998F", "#B4B27C", "#83925F")[kind]))
    for i, (name, width, street, pts) in enumerate(data["roads"]):
        strip(name + "_edge", pts, width + 1.1, .02 + .001 * i, mat("RoadEdge", "#9C9674"))
        strip(name, pts, width, .06 + .001 * i, mat("Road", "#A59C88") if street else mat("Path", "#B3A684"))
    for i, (street, y, c) in enumerate(data["landings"]):
        for name, pts, lift, m in (("LandingEdge", c[4:], .019, mat("RoadEdge", "#9C9674")), ("Landing", c[:4], .11, mat("Road", "#A59C88") if street else mat("Path", "#B3A684"))):
            mesh(name, [(p[0], y + lift + .0002 * i, p[1]) for p in pts], [0, 1, 2, 0, 2, 3], m)
    for i, (at, rx, rz, paved, rings) in enumerate(data["yards"]):
        def disc(name, k0, k1, lift, m, n=48):
            pts = [(at[0] + math.cos(2 * math.pi * q / n) * rx * k, at[1] + lift + .001 * i, at[2] + math.sin(2 * math.pi * q / n) * rz * k) for k in (k0, k1) for q in range(n)]
            mesh(name, pts, [z for q in range(n) for z in (q, (q + 1) % n, n + q, (q + 1) % n, n + (q + 1) % n, n + q)], m)
        disc("YardEdge", .001, 1, .10, mat("YardEdge", "#8C8F8B") if paved else mat("RoadEdge", "#9C9674"))
        disc("Yard", .001, 1 - .5 / min(rx, rz), .12, mat("Paved", "#B4B4AA") if paved else mat("Path", "#B3A684"))
        for q in range(rings):
            k = (.42, .68, .9)[q]
            disc("Ring", k, k + .3 / rx, .14, mat("Line", "#C23B2E" if q == 1 else "#E9E4D4") if q != 1 else mat("LineRed", "#C2574A"))
    lx, lz, rx, rz = data["lake"]
    n = 40
    ring = [(lx + math.cos(2 * math.pi * i / n) * rx, 11.84, lz + math.sin(2 * math.pi * i / n) * rz) for i in range(n)]
    mesh("Water", ring + [(lx, 11.84, lz)], [q for i in range(n) for q in (n, (i + 1) % n, i)], mat("Water", "#3F8299", .08))
    mesh("Bank", [(64, 11.99, 5), (64, 11.99, 23), (86, 11.99, 23), (86, 11.99, 5)], [0, 1, 2, 0, 2, 3], mat("Ground3", GROUND[3]))
    sand = [(lx + (x - lx) * 1.13, 11.995, lz + (z - lz) * 1.13) for x, _, z in ring]
    mesh("Shore", sand, [q for i in range(1, n - 1) for q in (0, i + 1, i)], mat("Shore", "#B9AF90"))
    for o in bpy.data.objects:
        if o.name == "Water":
            o.location.z = .18

    kit = {}

    def load(piece):
        if piece not in kit:
            before = set(bpy.data.objects)
            bpy.ops.import_scene.fbx(filepath=os.path.join(KIT, f"Signal_{piece}.fbx"))
            new = [o for o in bpy.data.objects if o not in before]
            bpy.context.view_layer.update()
            parts = []
            for o in new:
                up = o
                roof = False
                while up is not None:
                    roof = roof or up.name.startswith("Deco_Roof")
                    up = up.parent
                if o.type == 'MESH' and not o.name.startswith("COL_"):
                    parts.append((o.data, o.matrix_world.copy(), roof))
            for o in new:
                bpy.data.objects.remove(o, do_unlink=True)
            kit[piece] = parts
        return kit[piece]

    count = 0
    rows = data["cliffs"] + data["around"] + data["buildings"] + data["props"] + data["dressing"] + [["Stairs" if w <= 6 else "Ramp", at, 90 if along else 0, [w / (6 if w <= 6 else 8), 1, 1]] for _, along, at, w in data["ramps"]]
    for piece, at, yaw, scale in rows:
        if not near(at):
            continue
        world = Matrix.Translation(U(*at)) @ Matrix.Rotation(-math.radians(yaw), 4, 'Z') @ Matrix.Diagonal((scale[0], scale[2], scale[1], 1))
        for me, local, roof in load(piece):
            if roof and not a.roofs:
                continue
            o = bpy.data.objects.new(piece, me)
            o.matrix_world = world @ local
            bpy.context.collection.objects.link(o)
            count += len(me.polygons)
    for m in bpy.data.materials:
        if m.name.split(".")[0] in ("glow_red", "glow_amber", "glow_white", "glow_green", "glow_blue", "lamp") and m.node_tree:
            b = next(q for q in m.node_tree.nodes if q.type == 'BSDF_PRINCIPLED')
            b.inputs['Emission Color'].default_value = b.inputs['Base Color'].default_value
            b.inputs['Emission Strength'].default_value = 1.5
    # clouds below
    cloud = mesh("Clouds", [(-900, -7, -900), (-900, -7, 900), (900, -7, 900), (900, -7, -900)], [0, 1, 2, 0, 2, 3], mat("Cloud", "#E9EDF0"))
    cloud.visible_shadow = False
    sc = bpy.context.scene
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.angle, sun.data.color = 3.6, .02, (1, .86, .68)
    d = Vector(U(.75, -.95, .28))
    sun.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(sun)
    sc.world = sc.world or bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = lp.hex_color("#A9C1D9"), .75
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type, cam.data.ortho_scale, cam.data.clip_end = 'ORTHO', a.size, 3000
    e = math.radians(89.9 if a.top else 50)
    s = 0 if a.top else math.sqrt(.5)
    fwd = Vector(U(s * math.cos(e), -math.sin(e), (1 if a.top else s) * math.cos(e)))
    cam.rotation_euler = fwd.to_track_quat('-Z', 'Y').to_euler()
    ids = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.eevee.taa_render_samples = a.samples
    sc.eevee.use_shadows = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = (int(q) for q in a.res.split("x"))
    for name, x, y, z in shots:
        cam.location = Vector(U(x, y, z)) - fwd * 700
        sc.render.filepath = a.out[:-4] + "_" + name + ".png" if name else a.out
        bpy.ops.render.render(write_still=True)
        print("PREVIEW", sc.render.filepath, count, "faces")


main()
