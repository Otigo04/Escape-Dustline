"""Exports the outdoor props of the Industrial Zone (kit2/industrial_yard.py), one FBX per piece.

    blender -b --factory-startup --python tools/blender/make_industrial_yard.py -- [--only A,B] [--no-export] [--sheets]

Writes Assets/_Project/Art/Models/Industrial/Props/<name>.fbx, docs/devlog/industrial/props-yard.json (name: [x, z, height])
and with --sheets the contact sheets docs/devlog/industrial/yard_<n>.png (20 pieces each). Exit code 1 on a fault.
"""
import argparse
import json
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
import style  # noqa: E402
style.ACTIVE = True
style.JITTER = 0.0  # finalise() roughens the pieces itself and then fits them exactly
import lp  # noqa: E402
from kit2 import contract, industrial_yard as yard  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Industrial", "Props")
DOC = os.path.join(ROOT, "docs", "devlog", "industrial")


def build(name):
    r = lp.empty(name)
    yard.PROPS[name](r)
    bpy.context.view_layer.update()
    return r


def faults(name, r):
    w, d, h = yard.SIZES[name]
    q, n = contract.measure(r), contract.tris(r)
    out = [] if n <= yard.BUDGET[name] else [f"{n} tris > {yard.BUDGET[name]}"]
    if any(abs(a - e) > .02 * e + 1e-3 for a, e in zip(q["size"], (w, h, d))):
        out.append(f"size {q['size']}")
    if max(map(abs, q["centre"])) > .005 or q["ground"] != 0:
        out.append(f"origin {q['centre']} {q['ground']}")
    return n, out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--sheets", action="store_true")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    names = [n for n in yard.PROPS if not a.only or any(n.startswith(p) for p in a.only.split(","))]
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(DOC, exist_ok=True)
    bad, tris = 0, {}
    for name in names:
        lp.reset()
        r = build(name)
        tris[name], err = faults(name, r)
        bad += bool(err)
        print(f"[{'FAIL' if err else 'OK'}] {name} {tris[name]} tris {yard.SIZES[name]} {'; '.join(err)}")
        if not a.no_export:
            lp.export_fbx(os.path.join(OUT, name + ".fbx"), [r])
    if not a.only:
        with open(os.path.join(DOC, "props-yard.json"), "w", encoding="utf-8", newline="\n") as f:
            f.write("{\n" + ",\n".join(f' "{n}": {json.dumps(yard.SIZES[n])}' for n in names) + "\n}\n")
    if a.sheets:
        contract.TILE = (480, 300)
        flat = contract._flat_mat
        swap = {"#8C7A5E": "#5A5A57", "#2E4A2A": "#E6E2D4"}  # concrete yard, light labels
        contract._flat_mat = lambda n, hx, rough=.9: flat(n, swap.get(hx, hx), rough)
        stage = contract.setup_stage

        def wide(*k):
            cam, sun, gnd = stage(*k)
            gnd.scale = (4, 4, 1)
            return cam, sun, gnd
        contract.setup_stage = wide
        for i in range(0, len(names), 20):
            lp.reset()
            pairs = [(f"{n} {tris[n]}", None, build(n), True) for n in names[i:i + 20]]
            contract.sheet(pairs, os.path.join(DOC, f"yard_{'test' if a.only else i // 20 + 1}.png"), cols=4, samples=12)
    print(f"YARD {len(names) - bad}/{len(names)} ok")
    return 1 if bad else 0


code = main()
sys.stdout.flush()
if bpy.app.background:
    sys.exit(code)
