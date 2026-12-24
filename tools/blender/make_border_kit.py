"""Baut die Teile des Kartenrands (kit2/border.py) nach Assets/_Project/Art/Models/Border.

    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/make_border_kit.py [-- --only Border_Oak,... --sizes datei.json]

--sizes schreibt Dreiecke, halbe Breite, halbe Tiefe und Höhe jedes Teils (für MapBorderKit.cs).
"""
import json
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
os.environ.setdefault("DUSTLINE_ROOT", os.path.dirname(os.path.dirname(HERE)))
import lp  # noqa: E402
import style  # noqa: E402
from kit2 import bev, border  # noqa: E402

OUT = os.path.join(os.environ["DUSTLINE_ROOT"], "Assets", "_Project", "Art", "Models", "Border")


def join(root):
    """Ein Mesh je Teil: weniger Objekte im FBX, die Farben bleiben als Materialien."""
    parts = [o for o in lp.descendants(root) if o.type == 'MESH']
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.context.view_layer.update()
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    o.name = root.name + "_Mesh"
    return o


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    os.makedirs(OUT, exist_ok=True)
    style.ACTIVE = False
    sizes = {}
    for f in border.PROPS:
        if only and f.__name__ not in only:
            continue
        lp.reset()
        root = lp.empty(f.__name__)
        f(root)
        o = join(root)
        co = [bev_un(o.matrix_world @ v.co) for v in o.data.vertices]
        o.data.calc_loop_triangles()
        sizes[f.__name__] = dict(tris=len(o.data.loop_triangles), x=[round(min(c[0] for c in co), 2), round(max(c[0] for c in co), 2)],
                                 z=[round(min(c[2] for c in co), 2), round(max(c[2] for c in co), 2)], h=round(max(c[1] for c in co), 2))
        lp.export_fbx(os.path.join(OUT, f.__name__ + ".fbx"), [root])
        if "--dump" in args:
            import numpy as np
            d = args[args.index("--dump") + 1]
            t = o.data.loop_triangles
            V = np.array([[co[i] for i in x.vertices] for x in t], 'f4')
            np.savez(os.path.join(d, f.__name__), V=V, M=np.array([x.material_index for x in t], 'i4'), names=np.array([s.name for s in o.data.materials]))
    for n, s in sizes.items():
        print("SIZE", n, s)
    if "--sizes" in args:
        json.dump(sizes, open(args[args.index("--sizes") + 1], "w"), indent=1)


def bev_un(v):
    return (-v.x, v.z, -v.y)


main()
