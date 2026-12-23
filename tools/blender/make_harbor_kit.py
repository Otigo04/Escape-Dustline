"""Exports the Rust Harbor kit (tools/blender/harbor/*.py), one FBX per model.

    blender -b --factory-startup --python tools/blender/make_harbor_kit.py -- --module ship [--only A,B] [--no-export] [--no-checks]
                                                                               [--sheet <png>] [--views iso,front,...]

Writes Assets/_Project/Art/Models/Harbor/<name>.fbx and updates docs/devlog/harbor/kit_<module>.json (size, triangles, children).
Exit code 1 on a fault. The JITTER of style.py stays off: moved vertices made parts cut through each other.
"""
import argparse
import json
import math
import os
import sys
import time

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import style  # noqa: E402
style.ACTIVE = True
style.JITTER = 0.0
import lp  # noqa: E402
from kit2 import contract  # noqa: E402
from harbor import kit  # noqa: E402
import importlib  # noqa: E402

MODULE = sys.argv[sys.argv.index("--module") + 1]
importlib.import_module("harbor." + MODULE)

OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Harbor")
DOC = os.path.join(ROOT, "docs", "devlog", "harbor")
VIEWS = {"iso": (225, 50), "iso2": (45, 50), "front": (180, 8), "back": (0, 8), "left": (90, 8), "right": (270, 8), "top": (225, 80), "game": (315, 52)}


def export(name, r):
    if kit.PROPS[name].get("raw"):
        bpy.ops.object.select_all(action='DESELECT')
        r.select_set(True)
        for o in r.children_recursive:
            o.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'MESH', 'EMPTY'},
                                 apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, axis_forward='-Z', axis_up='Y',
                                 add_leaf_bones=False, mesh_smooth_type='FACE', path_mode='STRIP', colors_type='SRGB')
        return
    lp.PUFF_PREFIXES = ()   # nothing lies flush here, and pushed vertices would tear the roofs open
    lp.export_fbx(os.path.join(OUT, name + ".fbx"), [r])


def entry(name, r):
    q, p = contract.measure(r), kit.PROPS[name]
    kids = []
    for o in r.children_recursive:
        e = {"name": o.name, "type": "mesh" if o.type == 'MESH' else "empty"}
        mw = r.matrix_world.inverted() @ o.matrix_world
        t = mw.translation
        e["at"] = [round(-t.x, 3) + 0.0, round(t.z, 3) + 0.0, round(-t.y, 3) + 0.0]
        if o.name.startswith("COL_"):
            x, y, z = o.dimensions
            e["size"] = [round(x, 3), round(z, 3), round(y, 3)]
            e["rot_y"] = round(-math.degrees(mw.to_euler().z), 1) + 0.0
        kids.append(e)
    mats = sorted({mt.name for o in r.children_recursive if o.type == 'MESH' and not o.name.startswith("COL_") for mt in o.data.materials})
    out = {"size": q["size"], "centre": q["centre"], "tris": contract.tris(r), "materials": len(mats), "extra": p["extra"], "children": kids}
    if name in kit.NOTES:
        out["note"] = kit.NOTES[name]
    return q, out


def faults(name, q, e):
    p, bad = kit.PROPS[name], []
    if p.get("raw"):        # crop: it may reach over its cell, that is how the cells grow together
        return bad + ([f"{e['tris']} tris"] if e["tris"] > p["budget"] else []) + ([f"height {q['size'][1]}"] if abs(q["size"][1] - p["size"][1]) > .05 * p["size"][1] else [])
    if e["tris"] > p["budget"]:
        bad.append(f"{e['tris']} tris > {p['budget']}")
    for i, ax in enumerate("xyz"):
        if abs(q["size"][i] - p["size"][i]) > max(.05 * p["size"][i], .04):
            bad.append(f"{ax} {q['size'][i]} not {p['size'][i]}")
    if p["centre"] and max(map(abs, q["centre"])) > .06 + .01 * max(p["size"]):
        bad.append(f"centre {q['centre']}")
    # quay walls, stilts and hulls reach into the water
    if q["ground"] > .03 or q["ground"] < (-2 if p.get("deep") or name.startswith(("Quay_", "Dock_", "Ship_", "Town_Stilt")) else -.03):
        bad.append(f"ground {q['ground']}")
    return bad


def shoot(jobs, png, tile=(420, 340), cols=4, samples=8, hide=(), key="#B4C5D3"):
    """jobs: [(label, root, view)]. One picture per job, joined to a sheet."""
    import numpy as np
    contract.TILE = tile
    sc = bpy.context.scene
    cam, sun, gnd = contract.setup_stage(sc, samples)
    gnd.location.z = -.005
    roots = []
    for _, r, _ in jobs:
        if r not in roots:
            roots.append(r)
    for i, r in enumerate(roots):
        r.location = (i * 300.0, 0, 0)
    pix = []
    for i, (label, r, view) in enumerate(jobs):
        yaw, pitch = VIEWS[view]
        a, e = math.radians(yaw), math.radians(pitch)
        # the camera stands on the yaw side (Unity: 0 = +z would be behind the model's back), looks at the model
        fwd = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), -math.sin(e)))
        contract.CAM_FWD = fwd
        cam.rotation_euler = fwd.to_track_quat('-Z', 'Y').to_euler()
        side = fwd.cross(Vector((0, 0, 1))).normalized()
        src = (-side * .9 - Vector((fwd.x, fwd.y, 0)).normalized() * .45 + Vector((0, 0, 1.15))).normalized()
        sun.rotation_euler = (-src).to_track_quat('-Z', 'Y').to_euler()
        for o in sc.objects:
            if o.type == 'MESH':
                o.hide_render = True
        show = [o for o in r.children_recursive if o.type == 'MESH' and not o.name.startswith("COL_") and not o.name.startswith(tuple(hide) or ("~",))]
        for o in show:
            o.hide_render = False
        gnd.hide_render = False
        contract.frame_camera(cam, show, 1.08)
        path = os.path.join(bpy.app.tempdir, f"t{i}.png")
        sc.render.filepath = path
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(path)
        pix.append(np.array(img.pixels[:], dtype=np.float32).reshape(tile[1], tile[0], 4))
        bpy.data.images.remove(img)
    rows = (len(pix) + cols - 1) // cols
    cv = np.ones((rows * tile[1], cols * tile[0], 4), dtype=np.float32)
    for i, px in enumerate(pix):
        rr, cc = divmod(i, cols)
        y = (rows - 1 - rr) * tile[1]
        px[:, :2, :3] = .1
        px[:2, :, :3] = .1
        cv[y:y + tile[1], cc * tile[0]:(cc + 1) * tile[0]] = px
    out = bpy.data.images.new("Sheet", cols * tile[0], rows * tile[1], alpha=False)
    out.pixels.foreach_set(cv.ravel())
    out.filepath_raw, out.file_format = png, 'PNG'
    out.save()
    print("sheet", png)


def field(crop, png, n=9):
    """The crop as the game shows it: n x n cells, random turn, on earth."""
    import random
    g = random.Random(1)
    r, _ = kit.build(crop, False)
    r.name = "shown"
    src = next(o for o in r.children if o.type == 'MESH')
    for i in range(n):
        for j in range(n):
            if i == j == 0:
                continue
            o = src.copy()
            bpy.context.collection.objects.link(o)
            o.location = (i, j, 0)
            o.rotation_euler = (0, 0, g.uniform(0, 6.28))
            o.scale = (1, 1, g.uniform(.9, 1.1))
    return r


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--module", required=True, help="ship, town, wild or props")
    ap.add_argument("--only", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--no-checks", action="store_true")
    ap.add_argument("--sheet", default="")
    ap.add_argument("--views", default="iso,iso2,front,left")
    ap.add_argument("--hide", default="")
    ap.add_argument("--field", default="", help="crop names: renders a patch of 9 x 9 cells")
    ap.add_argument("--profile", action="store_true", help="triangles per source line")
    ap.add_argument("--cols", type=int, default=4)
    ap.add_argument("--tile", default="420x340")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    names = [] if a.field else [n for n in kit.PROPS if not a.only or n in a.only.split(",")]
    os.makedirs(OUT, exist_ok=True)
    done, bad, jobs = {}, 0, []
    lp.reset()
    for name in names:
        t = time.time()
        r, err = kit.build(name, not a.no_checks)
        q, e = entry(name, r)
        err += faults(name, q, e)
        bad += bool(err)
        print(f"[{'FAIL' if err else 'OK'}] {name} {e['tris']} tris {q['size']} c{q['centre']} mats {e['materials']} {time.time() - t:.1f}s")
        for x in err:
            print("     ", x)
        done[name] = e
        if not a.no_export:
            export(name, r)
        if a.sheet:
            r.name = "shown_" + name
            jobs += [(name, r, v) for v in a.views.split(",")]
        else:
            lp.reset()
    if not a.no_export:
        path = os.path.join(DOC, f"kit_{MODULE}.json")
        data = {"models": {}}
        if os.path.isfile(path):
            data = json.load(open(path, encoding="utf-8"))
        data["note"] = ("Unity axes [x, y, z] in metres, front +z, origin on the ground. at = position of the child, "
                        "tris = null: planned, not built yet. Written by tools/blender/make_harbor_kit.py")
        data["models"].update(done)
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write('{\n "note": ' + json.dumps(data["note"]) + ',\n "models": {\n'
                    + ",\n".join(f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in data["models"].items()) + "\n }\n}\n")
    if a.field:
        lp.reset()
        jobs = [(c, field(c, a.sheet), v) for c in a.field.split(",") for v in a.views.split(",")]
        a.sheet = a.sheet or os.path.join(DOC, "props_crops.png")
    if jobs:
        w, h = map(int, a.tile.split("x"))
        shoot(jobs, a.sheet, (w, h), a.cols, hide=[q for q in a.hide.split(",") if q])
    print(f"KIT {len(names) - bad}/{len(names)} ok")
    return 1 if bad else 0


if __name__ == "__main__":
    code = main()
    sys.stdout.flush()
    if bpy.app.background:
        sys.exit(code)
