"""Exports the Industrial Zone building parts (kit2/industrial_halls.py), one FBX per part, and checks every size.

    blender -b --factory-startup --python tools/blender/make_industrial_halls.py -- [--only a,b] [--no-export]
        [--sheet] [--hall] [--front name,...]

Export: Assets/_Project/Art/Models/Industrial/Halls/<name>.fbx. --sheet: contact sheet, --hall: sample hall 16 x 12 m,
both to docs/devlog/industrial/. Exit code 1 when a size, origin, budget or name is wrong.
"""
import argparse
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(os.path.dirname(HERE))
os.environ["DUSTLINE_ROOT"] = PROJ
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import style  # noqa: E402
import lp  # noqa: E402
from kit2 import industrial_halls as ih, contract, bev  # noqa: E402
from mathutils import Vector  # noqa: E402

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Industrial", "Halls")
DOC = os.path.join(PROJ, "docs", "devlog", "industrial")
style.JITTER = 0.0          # parts must meet exactly: no vertex jitter
lp.puff = lambda *a, **k: None


def bounds(root):
    """Unity bounds of all visible meshes: ((xmin, ymin, zmin), (xmax, ymax, zmax))."""
    bpy.context.view_layer.update()
    inv = root.matrix_world.inverted()
    pts = [inv @ o.matrix_world @ v.co for o in contract._meshes(root) for v in o.data.vertices]
    u = [(-p.x, p.z, -p.y) for p in pts]
    return tuple(min(p[i] for p in u) for i in range(3)), tuple(max(p[i] for p in u) for i in range(3))


def check(name, root):
    _, size, budget = ih.TABLE[name]
    lo, hi = bounds(root)
    bad = []
    modular = name.startswith(("Wall_", "Deck_", "Catwalk", "Rail_1", "Rail_2", "Roof_", "Yard_", "Rail_Track"))
    for i, ax in enumerate("xyz"):
        got = hi[i] - lo[i] if not (name.startswith("Stair") and i == 1) else hi[i]
        tol = 0.003 if modular and i != 1 and "Corner" not in name else 0.02 * size[i]
        if abs(got - size[i]) > tol:
            bad.append(f"{ax} {got:.3f} != {size[i]}")
        if i != 1 and abs(hi[i] + lo[i]) / 2 > max(0.02, 0.004 * size[i]):
            bad.append(f"centre {ax} {(hi[i] + lo[i]) / 2:+.3f}")
    if ih.is_deck(name):
        if abs(hi[1]) > 0.001:
            bad.append(f"top {hi[1]:+.4f}")
    elif abs(lo[1]) > 0.002:
        bad.append(f"ground {lo[1]:+.4f}")
    t = contract.tris(root)
    if t > budget:
        bad.append(f"tris {t} > {budget}")
    kids = [c.name.split(".")[0] for c in root.children_recursive]
    if name.startswith("Roof_") and any(not k.startswith("Deco_Roof_") for k in kids):
        bad.append("roof part without Deco_Roof_")
    if name.startswith(("Wall_", "Stair", "Yard", "Gallery", "Cooling", "Rail_1", "Rail_2")) and not any(k.startswith("COL_") for k in kids):
        bad.append("no COL_")
    if (ih.is_deck(name) or name.startswith("Stair")) and not any(k.startswith("Deck_") for k in kids):
        bad.append("no Deck_")
    uniq = ",".join(sorted(set(kids)))
    print(f"[{'FAIL' if bad else 'OK'}] {name}: {t} tris, {hi[0] - lo[0]:.2f} x {hi[1] - lo[1]:.2f} x {hi[2] - lo[2]:.2f}  {uniq}  {' | '.join(bad)}")
    return not bad


# ---------------------------------------------------------------- pictures

_old_flat = contract._flat_mat


def _flat(name, hex_value, rough=0.9):
    return _old_flat(name, {"Kit2_Dirt": "#4B4C4C"}.get(name, "#D8D4C6" if "Label" in name and "8A1E1E" not in hex_value else hex_value), rough)


_old_stage = contract.setup_stage


def _stage(sc, samples=24):
    cam, sun, gnd = _old_stage(sc, samples)
    gnd.scale = (20, 20, 1)         # the sheet is 60 sites long
    return cam, sun, gnd


contract.setup_stage = _stage


def sheet(names, png, cols=6, back=False):
    contract._flat_mat = _flat
    contract.TILE = (480, 330)
    pairs = []
    for n in names:
        r = ih.make(n)
        if back:                                                # inside of the walls: turn the part below its root
            piv = lp.empty(n + "_in")
            r.parent = piv
            r.rotation_euler = (0, 0, math.pi)
            r = piv
        pairs.append((f"{n}  {contract.tris(r)}", None, r, True))
    contract.sheet(pairs, png, cols=cols, samples=16)


def place(name, x, y, z, yaw=0.0):
    r = ih.make(name)
    r.location = bev.U(x, y, z)
    r.rotation_euler = (0, 0, -math.radians(yaw))
    return r


def hall(ox, st, cut):
    """16 x 12 m, two storeys, gallery on the north side. cut: south and west walls left out, so the inside shows."""
    P, w, d = [], 16, 12

    def put(n, x, y, z, yaw=0.0):
        P.append(place(n, ox + x, y, z, yaw))
    hx, hz = w / 2, d / 2
    south, west = ["Window_4", "Door_5", "Solid_1", "Solid_2", "Window_4"], ["Solid_4", "Window_4", "Door_4"]
    for lv in (0, 1):
        y = 4 * lv
        # wall centre lines lie 0.2 inside the footprint; yaw turns the outside (+z) outwards
        runs = [("N", ["Solid_4", "Window_4", "Window_4", "Solid_4"] if lv else ["Solid_4", "Door_3", "Solid_1", "Window_4", "Solid_4"], 0),
                ("E", ["Window_4", "Solid_4", "Window_4"], 90)]
        if not cut:
            runs += [("S", south if lv == 0 else ["Window_4"] * 4, 180), ("W", west if lv == 0 else ["Window_4", "Solid_4", "Window_4"], 270)]
        for side, parts, yaw in runs:
            t = -hx if side in "NS" else -hz
            for p in parts:
                n = int(p.split("_")[-1])
                c = t + n / 2
                t += n
                x, z = {"N": (c, hz - 0.2), "S": (c, -hz + 0.2), "E": (hx - 0.2, c), "W": (-hx + 0.2, c)}[side]
                put(f"Wall_{st}_{p}", x, y, z, yaw)
        for side, yaw in (("N", 0), ("E", 90), ("S", 180), ("W", 270)):
            if lv == 1 and (not cut or side in "NE"):
                L = w if side in "NS" else d
                for k in range(L // 4):
                    c = -L / 2 + 2 + 4 * k
                    x, z = {"N": (c, hz - 0.2), "S": (c, -hz + 0.2), "E": (hx - 0.2, c), "W": (-hx + 0.2, c)}[side]
                    put(f"Wall_{st}_Parapet_4", x, 8, z, yaw)
        for x, z in ((-1, 1), (1, 1), (1, -1), (-1, -1)):
            if not cut or (x, z) in ((1, 1),):
                put(f"Wall_Corner_{st}", x * (hx - 0.2), y, z * (hz - 0.2))
    for i in range(4):
        for k in range(3):
            put("Deck_Concrete_4x4", -6 + 4 * i, 0, -4 + 4 * k)
    kind = "Deck_Grate_4x4" if st == "Metal" else "Deck_Concrete_4x4"
    for i in range(4):
        put(kind, -6 + 4 * i, 4, 4)
    for x in (-7.8, 0, 7.6):
        put("Gallery_Post", x, 0, 2.2)
    put("Stair_Steel" if st != "Concrete" else "Stair_Concrete", -4.8, 0, -1.5)
    put("Rail_2", -7, 4, 2.05)
    put("Rail_1", -3.1, 4, 2.05)
    for k in range(5):
        put("Rail_2", -1.6 + 2 * k, 4, 2.05)
    put("Wall_Inner_4", 5.6, 0, 3.0, 90)
    return P


def render_hall(png, res=(2400, 1500)):
    contract._flat_mat = _flat
    contract.TILE = res
    sc = bpy.context.scene
    cam, sun, _ = contract.setup_stage(sc, 48)
    bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = lp.hex_color("#8794A0")
    bg.inputs[1].default_value = 1.0
    sun.data.color = lp.hex_color("#D8DCDC")[:3]
    sun.data.energy = 4.0
    for g in ("Glow_Window", "Glow_Lamp"):
        b = next(n for n in ih.m(g).node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        b.inputs['Emission Color'].default_value = lp.hex_color(ih.GLOW[g])
        b.inputs['Emission Strength'].default_value = 0.35 if g == "Glow_Window" else 2.0
    roots = []
    for i, (st, cut) in enumerate((("Metal", True), ("Brick", True), ("Concrete", True), ("Brick", False), ("Concrete", False), ("Metal", False))):
        roots += [(i, r) for r in hall(0, st, cut)]
    # two rows of three on the screen: inside above, outside below
    vis = []
    for i, r in roots:
        r.location += contract.SCREEN_RIGHT * ((i % 3) * 22) - contract.GROUND_FWD * ((i // 3) * 27)
        vis += contract._visible([r])
        for o in r.children_recursive:
            if contract.is_col(o):
                o.hide_render = True
    contract.frame_camera(cam, vis, 1.04)
    sc.render.filepath = png
    bpy.ops.render.render(write_still=True)


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", default="")
    ap.add_argument("--no-export", action="store_true")
    ap.add_argument("--sheet", action="store_true")
    ap.add_argument("--inside", action="store_true")
    ap.add_argument("--hall", action="store_true")
    ap.add_argument("--out", default=DOC)
    a = ap.parse_args(argv)
    names = [n for n in ih.TABLE if not a.only or any(n.startswith(k) for k in a.only.split(","))]
    os.makedirs(a.out, exist_ok=True)
    ok = True
    if not (a.sheet or a.hall or a.inside):
        os.makedirs(OUT, exist_ok=True)
        for n in names:
            lp.reset()
            r = ih.make(n)
            ok &= check(n, r)
            if not a.no_export:
                lp.export_fbx(os.path.join(OUT, n + ".fbx"), [r])
        print("ALL OK" if ok else "FAILED", len(names))
    lp.reset()
    if a.sheet:
        sheet(names, os.path.join(a.out, "halls_sheet.png"))
    if a.inside:
        sheet([n for n in names if n.startswith("Wall_") and "Corner" not in n], os.path.join(a.out, "halls_sheet_inside.png"), back=True)
    if a.hall:
        render_hall(os.path.join(a.out, "halls_sample.png"))
    return 0 if ok else 1


if __name__ == "__main__":
    code = main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    sys.stdout.flush()
    sys.exit(code)
