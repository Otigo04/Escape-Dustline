"""Exports the Industrial Zone props of the family industrial_props ("inside"): one FBX per piece.

    blender -b --factory-startup --python tools/blender/make_industrial_props.py -- [--only A,B] [--no-export] [--no-sheet]

Writes Assets/_Project/Art/Models/Industrial/Props/<Name>.fbx, docs/devlog/industrial/props-inside.json
({file name: [width x, depth z, height]}) and contact sheets props-inside-<n>.png (20 pieces each).
Exit code 1 when a raw size is more than 5 % off the table, a budget is broken or the floor is not at 0.
"""
import argparse
import json
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
PROJ = os.path.dirname(os.path.dirname(HERE))
os.environ.setdefault("DUSTLINE_ROOT", PROJ)
import style  # noqa: E402

style.ACTIVE = True
from kit2 import contract  # noqa: E402
from kit2 import industrial_props as fam  # noqa: E402
import lp  # noqa: E402

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Industrial", "Props")
DOC = os.path.join(PROJ, "docs", "devlog", "industrial")


def check(root, raw):
    """Errors for one finished piece."""
    w, d, h = fam.SIZES[root.name]
    m, err = contract.measure(root), []
    for got, want, ax in zip(raw, (w, d, h), "xzy"):
        if abs(got - want) > max(.05 * want, .06):
            err.append(f"raw {ax} {got} want {want}")
    if m["ground"] != 0 or abs(m["size"][0] - w) > .02 * w or abs(m["size"][2] - d) > .02 * d or abs(m["size"][1] - h) > .02 * h:
        err.append(f"final {m}")
    n = contract.tris(root)
    if n > fam.BUDGET[root.name]:
        err.append(f"{n} tris > {fam.BUDGET[root.name]}")
    return n, err


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--no-sheet", action="store_true")
    ap.add_argument("--sheet-out", default=DOC)
    a = ap.parse_args(argv)
    only = {s for s in a.only.split(",") if s}
    keys = [k for k in fam.PROPS if not only or k in only or k.rsplit("_", 1)[0] in only]
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(DOC, exist_ok=True)
    bad, rows = 0, []
    raw = {}
    lp.PRE_EXPORT = lambda roots: raw.update(fam.finalize(roots))
    # contact sheet on the map's own concrete with light labels
    flat = contract._flat_mat
    contract._flat_mat = lambda name, hx, rough=.9: flat(name, {"#8C7A5E": "#4B4C4C", "#2E4A2A": "#C9C5B8"}.get(hx, hx), rough)
    stage = contract.setup_stage

    def big_stage(sc, samples):
        cam, sun, gnd = stage(sc, samples)
        gnd.scale = (4, 4, 1)
        return cam, sun, gnd
    contract.setup_stage = big_stage
    for page in range(0, len(keys), 20):
        lp.reset()
        pairs = []
        for key in keys[page:page + 20]:
            root = lp.empty(key)
            fam.PROPS[key](root)
            if a.no_export:
                style.finish([root])
                raw.update(fam.finalize([root]))
            else:
                lp.export_fbx(os.path.join(OUT, key + ".fbx"), [root])
            n, err = check(root, raw[key])
            bad += bool(err)
            rows.append(n)
            print(f"[{'FAIL' if err else 'OK'}] {key} {n} tris {fam.SIZES[key]} {' | '.join(err)}")
            pairs.append((f"{key} {n}", None, root, not err))
        if not a.no_sheet:
            jit, style.JITTER = style.JITTER, 0
            contract.sheet(pairs, os.path.join(a.sheet_out, f"props-inside-{page // 20 + 1}.png"), cols=4, samples=12)
            style.JITTER = jit
    if not only:
        with open(os.path.join(DOC, "props-inside.json"), "w") as f:
            f.write("{\n" + ",\n".join(f' "{k}": {json.dumps(list(v))}' for k, v in fam.SIZES.items()) + "\n}\n")
    print(f"INSIDE {len(keys)} pieces, {bad} bad, {sum(rows)} tris")
    return 1 if bad else 0


if __name__ == "__main__":
    code = main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    sys.stdout.flush()
    sys.exit(code)
