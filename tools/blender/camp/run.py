"""Builds, checks, compares and exports the camp models, without a window:

    blender -b --factory-startup --python tools/blender/camp/run.py -- [--only stall,barrel] [--export] [--icons]
                                                                       [--sheet name] [--old <folder>] [--levels]

--export  writes the FBX files into Assets/_Project/Art/Models
--icons   renders the shop icons into Resources/Icons
--sheet   renders old next to new into docs/devlog/camp-neu/<name>.png; --old = folder with the FBX files to compare
          with (git show <commit>:<path>); --levels = one tile per upgrade level instead
Every run reads the written (or a temporary) FBX back and compares root, Interact marker, footprint and collider names
with the old file; exit code 1 when something the code relies on is gone.
"""
import argparse
import importlib
import json
import os
import re
import shutil
import sys
import tempfile

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
from camp import common  # noqa: E402
from camp.common import lp, style, PROJ  # noqa: E402
from kit2 import contract  # noqa: E402

FAMILIES = ("stalls", "buildings", "deco", "fixed", "dressing")
MODELS_DIR = os.path.join(PROJ, "Assets", "_Project", "Art", "Models")
ICONS = os.path.join(PROJ, "Assets", "_Project", "Resources", "Icons")


def models():
    out = {}
    for f in FAMILIES:
        if os.path.isfile(os.path.join(HERE, f + ".py")):
            out.update(importlib.import_module("camp." + f).MODELS)
    return out


def base(n):
    return re.sub(r"\.\d{3,}$", "", n)


def show_level(root, lv):
    """Removes the parts that a building of this level does not show."""
    for o in list(root.children_recursive):
        try:
            n = base(o.name)
        except ReferenceError:
            continue
        k = re.match(r"(Level|Until)_(\d+)$", n)
        if k and ((k.group(1) == "Level") != (lv >= int(k.group(2)))):
            for c in list(o.children_recursive) + [o]:
                bpy.data.objects.remove(c, do_unlink=True)


def world_box(objs):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in objs if o.type == 'MESH' for v in o.data.vertices]
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    return lo, hi


def load_fbx(path):
    pre = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in pre]
    return next(o for o in new if o.parent is None), new


def tris(objs):
    n = 0
    for o in objs:
        if o.type == 'MESH':
            n += sum(len(p.vertices) - 2 for p in o.data.polygons)
    return n


def facts(path, lv=None):
    root, objs = load_fbx(path)
    if lv is not None:
        show_level(root, lv)
        objs = [root] + list(root.children_recursive)
    lo, hi = world_box(objs)
    mark = next((o for o in objs if base(o.name) == "Interact"), None)
    out = dict(root=base(root.name), lo=[round(v, 2) for v in lo], hi=[round(v, 2) for v in hi], tris=tris(objs),
               parts=sum(o.type == 'MESH' for o in objs),
               interact=[round(v, 2) for v in mark.matrix_world.translation] if mark else None,
               colliders=sorted({base(o.name).split("_")[0] for o in objs if o.type == 'MESH' and base(o.name).startswith(("Floor", "Wall", "Prop"))}),
               materials=sorted({mt.name.split(".")[0] for o in objs if o.type == 'MESH' for mt in o.data.materials}),
               levels=sorted({base(o.name) for o in objs if base(o.name).startswith(("Level_", "Until_"))}))
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)
    lp.reset()
    return out


# materials other assets of the project point at by name (the destructible props of the raids)
KEEP_MATERIALS = {"barrel": ("Mat_Red", "Mat_MetalDark"), "crate": ("Mat_Wood", "Mat_WoodDark"), "fence": ("Mat_Wood", "Mat_WoodDark"), "sandbags": ("Mat_Sand",)}


def check(name, old, new, first):
    errors = []
    if old is None:
        return errors
    if old["root"] != new["root"]:
        errors.append(f"root {old['root']} -> {new['root']}")
    if old["interact"] != new["interact"]:
        errors.append(f"Interact {old['interact']} -> {new['interact']}")
    for i, axis in ((0, "x"), (1, "z")):
        a, b = old["hi"][i] - old["lo"][i], new["hi"][i] - new["lo"][i]
        if abs(b - a) > max(0.1 * a, 0.08):
            errors.append(f"footprint {axis} {a:.2f} -> {b:.2f}")
        ca, cb = (old["hi"][i] + old["lo"][i]) / 2, (new["hi"][i] + new["lo"][i]) / 2
        if abs(ca - cb) > 0.13:
            errors.append(f"centre {axis} {ca:.2f} -> {cb:.2f}")
    if new["lo"][2] < -0.06:
        errors.append(f"below ground {new['lo'][2]}")
    missing = set(old["colliders"]) - set(first["colliders"])
    if missing:
        errors.append(f"collider kinds missing {missing}")
    for k in KEEP_MATERIALS.get(name, ()):
        if k not in new["materials"]:
            errors.append("material missing " + k)
    return errors


def icon(build, name, size=512, lv=None):
    lp.reset()
    root = build()
    if lv is not None:
        show_level(root, lv)
    style.finish([root])
    sc = bpy.context.scene
    lo, hi = world_box([root] + list(root.children_recursive))
    c = (Vector(lo) + Vector(hi)) / 2
    cam, sun, gnd = contract.setup_stage(sc, 32)
    bpy.data.objects.remove(gnd, do_unlink=True)
    sc.render.resolution_x = sc.render.resolution_y = size
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = 'RGBA'
    d = Vector((0.75, 1.0, 0.75)).normalized()
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    rot = cam.rotation_euler.to_matrix()
    rx, uy = rot @ Vector((1, 0, 0)), rot @ Vector((0, 1, 0))
    pts = [Vector((x, y, z)) - c for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])]
    cam.data.ortho_scale = 2 * max(max(abs(p.dot(rx)), abs(p.dot(uy))) for p in pts) * 1.03
    cam.location = c + d * 60
    next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND').inputs[1].default_value = 1.25
    sc.render.filepath = os.path.join(ICONS, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("icon", name)


def sheet(cases, path, cols):
    """cases: [(title, old path or None, builder, level or None)]"""
    lp.reset()
    pairs = []
    for title, old, build, lv in cases:
        o = None
        if old and os.path.isfile(old):
            src, objs = load_fbx(old)
            o = bpy.data.objects.new("OLD_" + title, None)
            bpy.context.scene.collection.objects.link(o)
            src.parent = o
        n = build()
        if lv is not None:
            show_level(n, lv)
        pairs.append((title, o, n, True))
    # contract.sheet turns the raid props' front to the camera; the camp models already face it
    for _, o, n, _ in pairs:
        for rt in (o, n):
            if rt is None:
                continue
            turn = bpy.data.objects.new("TURN", None)
            bpy.context.scene.collection.objects.link(turn)
            for c in [c for c in rt.children]:
                c.parent = turn
                c.matrix_parent_inverse.identity()
            turn.parent = rt
            turn.rotation_euler = (0, 0, 3.14159265)
    # the tiles go through a folder of this run, so several runs can work side by side
    tmp = os.path.join(tempfile.mkdtemp(prefix="camp_"), os.path.basename(path))
    contract.sheet(pairs, tmp, cols=cols)
    shutil.copyfile(tmp, path)


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--export", action="store_true")
    ap.add_argument("--icons", action="store_true")
    ap.add_argument("--sheet", default="")
    ap.add_argument("--cols", type=int, default=2)
    ap.add_argument("--old", default="")
    ap.add_argument("--levels", action="store_true")
    ap.add_argument("--json", default="")
    a = ap.parse_args(argv)
    all_models = models()
    names = [n for n in a.only.split(",") if n] or list(all_models)
    failed, report = 0, {}
    if not a.levels and not (a.icons and not a.export):
        for n in names:
            folder, build, _ = all_models[n]
            path = os.path.join(MODELS_DIR, folder, n + ".fbx") if a.export else os.path.join(tempfile.gettempdir(), "camp_" + n + ".fbx")
            lp.reset()
            lp.export_fbx(path, [build()])
            lp.reset()
            new = facts(path)
            first = facts(path, 1) if new["levels"] else new
            old_path = os.path.join(a.old, n + ".fbx") if a.old else ""
            old = facts(old_path) if os.path.isfile(old_path) else None
            # the footprint of every level has to fit the plot, level 1 is compared with the old model
            errors = check(n, old, new, first)
            failed += bool(errors)
            report[n] = dict(ok=not errors, errors=errors, tris_old=old and old["tris"], tris_new=new["tris"], tris_level1=first["tris"],
                             parts=new["parts"], size=[round(h - l, 2) for l, h in zip(new["lo"], new["hi"])], interact=new["interact"], levels=new["levels"])
            print(f"[{'OK' if not errors else 'FAIL'}] {n}: tris {old and old['tris']} -> {new['tris']} (level 1: {first['tris']}), parts {new['parts']}, size {report[n]['size']}", "; ".join(errors))
    if a.json:
        json.dump(report, open(a.json, "w"), indent=1)
    if a.sheet:
        out = os.path.join(PROJ, "docs", "devlog", "camp-neu")
        os.makedirs(out, exist_ok=True)
        cases = []
        for n in names:
            _, build, _ = all_models[n]
            if a.levels:
                cases += [(f"{n} {lv}", None, build, lv) for lv in range(1, 11)]
            else:
                cases.append((n, os.path.join(a.old, n + ".fbx") if a.old else None, build, None))
        sheet(cases, os.path.join(out, a.sheet + ".png"), a.cols)
    if a.icons:
        for n in names:
            _, build, ic = all_models[n]
            if ic:
                icon(build, ic, 512, 4)
    return 1 if failed else 0


if __name__ == "__main__":
    code = main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    sys.stdout.flush()
    sys.exit(code)
