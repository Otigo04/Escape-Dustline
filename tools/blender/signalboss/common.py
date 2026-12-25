"""What the scripts of the three bosses of Signal Mountain share: check, pictures, face, export, icon.
Every script beside it is started the same way:

    blender -b --factory-startup --python tools/blender/signalboss/lineman.py -- [export] [check] [icon] [face] [look=folder]
"""
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
for folder in ("..", os.path.join("..", "reaper"), os.path.join("..", "lampman")):
    sys.path.insert(0, os.path.abspath(os.path.join(HERE, folder)))
import make_industrial_gear as gear  # noqa: E402
import make_reaper as rp  # noqa: E402
import make_lampman as lamp  # noqa: E402  (picture, outline; its import also sets the heads of the feet)
from make_industrial_gear import U, lp  # noqa: E402
from kit2 import contract  # noqa: E402
from check_coplanar import coplanar, floating  # noqa: E402

ENEMIES = os.path.join(gear.ROOT, "Assets", "_Project", "Art", "Models", "Signal", "Enemies")
HAND_R, HAND_L = (0.338, 0.480, 0.012), (-0.338, 0.480, 0.012)


def assemble(name, parts, sided):
    """The body: one empty per bone. parts: {bone: fn(root)}, sided: {bone: fn(root, side)}."""
    root = lp.empty(name)
    for bone, fn in parts.items():
        fn(lp.empty("Pivot_" + bone, (0, 0, 0), root))
    for side, s in (("L", -1), ("R", 1)):
        for bone, fn in sided.items():
            fn(lp.empty("Pivot_" + bone + side, (0, 0, 0), root), s)
    return root


def main(name, body, held, others, trophy, budget, face_y=1.110, face_span=0.98, hide=(), bright=None):
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
    opts = dict(a.split("=", 1) for a in argv if "=" in a)
    models = [body] + [fn for fn, _ in held] + list(others) + [trophy]
    bad = 0

    def build(fn):
        root = fn()
        if fn is body:
            rp.pivots(root)
        else:
            gear.join(root)
        return root

    if "check" in argv:
        for fn in models:
            lp.reset()
            root = fn()
            bpy.context.view_layer.update()
            parts = [o for o in root.children_recursive if o.type == 'MESH']
            found = coplanar(parts)
            bad += len(found)
            print("COPLANAR", fn.__name__, len(found), found[:12], "FLOATING", floating(parts))
    if "look" in opts:
        lp.reset()
        body()
        for fn, at in held:
            fn().location = U(*at)
        for file, eye in (("front", (0.35, 0.18, 1)), ("back", (-0.7, 0.45, -1)), ("game", (0.5, 1.0, 0.7))):
            lamp.picture(os.path.join(opts["look"], f"{name}_{file}.png"), (700, 800), eye, (0, 0.72, 0), 1.75)
        lp.reset()
        for i, fn in enumerate([fn for fn, _ in held] + list(others) + [trophy]):
            fn().location = U(1.1 * i, 0.5, 0)
        n = len(held) + len(others)
        lamp.picture(os.path.join(opts["look"], f"{name}_things.png"), (900, 500), (-0.9, 0.5, 1), (0.55 * n, 0.5, 0), 1.2 * (n + 1) + 0.6)
    if "face" in argv:
        lp.reset()
        gear.PAL.update(bright or {})
        body()
        gone = tuple("Pivot_" + b for b in ("Pelvis", "Elbow", "Hand", "Leg", "Knee", "Foot", "Toe", "Spine", "Arm"))
        for o in [o for o in bpy.data.objects if o.type == 'MESH' and (o.parent and o.parent.name.startswith(gone) or o.name.startswith(tuple(hide)) and hide)]:
            bpy.data.objects.remove(o)
        top = next(o for o in bpy.data.objects if o.name == "Pivot_Head")
        top.scale, top.location = (1.4, 1.4, 1.4), U(0, -0.42, 0)
        path = os.path.join(gear.ROOT, "Assets", "_Project", "Resources", "Icons", f"boss_{name}.png")
        lamp.picture(path, (512, 512), (0.16, 0.06, 1), (0, face_y, 0), face_span, True)
        lamp.outline(path)
    if "export" in argv:
        os.makedirs(ENEMIES, exist_ok=True)
        for fn in models:
            lp.reset()
            root = build(fn)
            t = contract.tris(root)
            print("OK  " if t <= budget[fn.__name__] else "OVER", fn.__name__, t, "triangles", contract.measure(root)["size"])
            lp.export_fbx(os.path.join(ENEMIES, fn.__name__ + ".fbx"), [root])
    if "icon" in argv:
        gear.build = build
        gear.icon(trophy)
    print(name, "done,", bad, "coplanar pairs")
