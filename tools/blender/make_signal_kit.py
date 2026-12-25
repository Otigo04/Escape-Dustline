"""Builds and exports the Signal Mountain kit, one FBX per model.

    blender -b --factory-startup --python tools/blender/make_signal_kit.py -- [--only A,B] [--module rock,radio] [--no-export] [--sheet <png>] [--views game,front]

The models are in tools/blender/signalkit (rock, radio, places, houses, props; storeys: parts of the houses). Matt parts are one mesh "Body" with the materials
Mat_Signal_<colour>, shining ones "Glow_Body". COL_* boxes are collision only, Anim_* are pivots of moving parts.
"""
import argparse
import importlib
import os
import sys
import time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_mine_kit as mk  # noqa: E402
from signalkit import kit  # noqa: E402

MODULES = [q for q in ("rock", "radio", "places", "houses", "hotel", "props") if os.path.exists(os.path.join(mk.HERE, "signalkit", q + ".py"))]
OF = {}
for _name in MODULES:
    _before = set(mk.PROPS)
    importlib.import_module("signalkit." + _name)
    OF.update({p: _name for p in mk.PROPS if p not in _before})


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--module", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--no-checks", action="store_true")
    ap.add_argument("--sheet", default="")
    ap.add_argument("--views", default="game")
    a = ap.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    mk.lp.reset()
    os.makedirs(mk.OUT, exist_ok=True)
    only, modules = [q for q in a.only.split(",") if q], [q for q in a.module.split(",") if q]
    names = [n for n in mk.PROPS if (not only or n in only or n[7:] in only) and (not modules or OF[n] in modules)]
    bad, jobs, total = 0, [], 0
    for name in names:
        t = time.time()
        r, err = mk.make(name, not a.no_checks)
        q, p, n = mk.contract.measure(r), mk.PROPS[name], mk.contract.tris(r)
        total += n
        if n > p["budget"]:
            err.append(f"{n} tris > {p['budget']}")
        for i, ax in enumerate("xyz"):
            if abs(q["size"][i] - p["size"][i]) > max(.12 * p["size"][i], .06):
                err.append(f"{ax} {q['size'][i]} not {p['size'][i]}")
        if p["centre"] and max(map(abs, q["centre"])) > .06 + .03 * max(p["size"]):
            err.append(f"centre {q['centre']}")
        if abs(q["ground"]) > .03:
            err.append(f"ground {q['ground']}")
        bad += bool(err)
        w, h, d = q["size"]
        print(f"[{'FAIL' if err else 'OK'}] {name} | {w:.2f} x {h:.2f} x {d:.2f} | {n} tris | {time.time() - t:.1f}s")
        for x in err:
            print("     ", x[:900])
        if not a.no_export:
            mk.export(name, r)
        if a.sheet:
            r.name = "shown_" + name
            jobs += [(name, r, v) for v in a.views.split(",")]
        else:
            mk.lp.reset()
    if jobs:
        mk.shine()
        for i in range(0, len(jobs), 24):
            mk.shoot(jobs[i:i + 24], a.sheet if len(jobs) <= 24 else a.sheet.replace(".png", f"_{i // 24 + 1}.png"))
    print(f"SIGNAL {len(names) - bad}/{len(names)} ok, {total} tris")
    return 1 if bad else 0


if __name__ == "__main__":
    code = main()
    sys.stdout.flush()
    sys.exit(code)
