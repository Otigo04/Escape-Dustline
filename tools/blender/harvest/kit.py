"""Shared parts of the Harvest Fields kit (design: docs/superpowers/specs/2026-12-22-harvest-fields-design.md, section 5).

Unity coordinates (x right, y up, z front), origin = centre of the footprint on the ground. A model is a function fn(r)
registered with @prop(name, (w, h, d), budget). Parts below r end up in one mesh "Body", parts below group(r, name) in one
mesh of that name (Deco_Roof, Floor, Deck_*), parts below an Anim_* pivot in one mesh below that pivot.
Checked before the join: faces that flicker, floating parts, moving parts through their whole turn (motion()).
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import style  # noqa: E402
import lp  # noqa: E402
import check_coplanar  # noqa: E402
from kit2 import bev, industrial_yard as Y  # noqa: E402

# Design section 2: gold, rust, faded barn red, sky blue on machines, concrete. Already weathered, style.py leaves them alone.
C = dict(gold="#D9A83A", cream_w="#C9B98F", red_f="#8F4234", bleach="#A3957A", bleach_d="#7F7059", gold_d="#A87424", gold_l="#E8C25C", straw="#C79A45", straw_d="#96702F", straw_l="#DDB765",
         rust="#8A4A2A", rust_d="#5E3421", rust_l="#B0673A", red="#9A3B2E", red_d="#6E2B24", red_l="#B4503C",
         blue="#4E7F96", blue_d="#355A6C", blue_l="#7BA3B3", conc="#B4AC9C", conc_d="#8A8375", conc_l="#CBC4B3",
         steel="#8D9290", steel_d="#5B605F", steel_m="#777D7B", steel_l="#A3A8A2", iron="#33332F", tire="#2B2A28", cream="#D8CBAA",
         cream_d="#AFA27F", wood="#7B5A3A", wood_d="#4E3826", wood_l="#9C7A50", grey="#8B8272", grey_d="#625B4F",
         dark="#1E2022", glass="#33454C", glass_l="#7FA2A6", green="#5E7A34", green_d="#3E5626", green_l="#8BA048",
         red_w="#87453A", yellow_w="#A98440", green_w="#66734A", soil="#5A412B", soil_l="#765A3C", orange="#C8702A", yellow="#D2A02C", cloth="#A88F63", cloth_d="#75603F",
         apple="#A8352A", run="#9C7E5E", bone="#D5CDB4")
GLOW = dict(amber="#FFB24A")

PROPS = {}   # name -> (fn, size, budget, extra)
NOTES = {}
PROFILE = "--profile" in sys.argv
NEAR, FAR = .004, .009     # metres: no two faces closer than NEAR; none of two colours closer than FAR (on a phone far away)


def m(key):
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key in GLOW:
            return lp.mat("Glow_" + key.capitalize(), GLOW[key])
        return lp.mat("Mat_Harv_" + key, C[key])
    finally:
        style.ACTIVE = was


_make = bev._obj


def _traced(*a, **k):
    """Remembers the source line of every part, the fault reports name it."""
    o = _make(*a, **k)
    f = sys._getframe(1)
    while f is not None and (not f.f_globals.get("__name__", "").startswith("harvest.") or f.f_globals["__name__"] == "harvest.kit"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _traced


def _seg(r, p0, p1, w, key, h=None):
    """Bar from p0 to p1. Thin bars have no end caps: they end in other parts, and a railing has hundreds of them."""
    o = bev.seg("p", p0, p1, w, h or w, m(key), r)
    if max(w, h or w) < .11:
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if abs(f.normal.y) > .9], context='FACES_ONLY')
        bm.to_mesh(o.data)
        bm.free()
    return o


Y.m = m  # the part helpers of the industrial yard look the palette and the bars up through these names
Y.s = _seg
b, bx, c, s, mesh, rev, tube, hoop, extr, heap, lumps, stain, ladder, rails = (
    Y.b, Y.bx, Y.c, Y.s, Y.mesh, Y.rev, Y.tube, Y.hoop, Y.extr, Y.heap, Y.lumps, Y.stain, Y.ladder, Y.rails)
ms, tone3, grp = Y.ms, Y.tone3, bev.grp


def prop(name, size, budget, centre=True, extra=False, spins=(), own_check=None, **args):
    """spins: ((pivot prefix, axis), ...) moving parts and the Unity axis they turn around."""
    def deco(fn):
        PROPS[name] = dict(fn=fn, args=args, size=size, budget=budget, centre=centre, extra=extra, spins=spins, own_check=own_check)
        return fn
    return deco


def group(r, name):
    g = grp("GRP_" + name, r)
    return g


def col(r, name, size, at, rot_y=0.0):
    return bev.box("COL_" + name, size, at, m("conc"), r, bevel=0, rot_y=rot_y)


def point(r, name, at):
    o = lp.empty(name, bev.U(*at), parent=r)
    o["point"] = True
    return o


def prism(r, prof, hw, at, key, bevel=0.0, **k):
    """Side profile [(z, y)] extruded along x."""
    keys = key.split()
    if len(keys) == 3 and "tone" not in k:
        k["tone"] = tone3
    return bev.prism("p", prof, hw, at, ms(key), r, bevel=bevel, **k)


def prismz(r, prof, z0, z1, key, tone=None):
    """Front profile [(x, y)] extruded along z."""
    n = len(prof)
    v = [(x, y, z0) for x, y in prof] + [(x, y, z1) for x, y in prof]
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n)), list(range(n, 2 * n))]
    return mesh(r, v, f, key, [tone(i) if tone else 0 for i in range(n)] + [0, 0])


def decal(r, pts, t, key, normal):
    """One face that floats t in front of a surface: paint, rust runs, shards of glass."""
    q = Vector(normal).normalized() * t
    p = [Vector(a) + q for a in pts]
    n = len(p)
    if sum((p[i].cross(p[(i + 1) % n]) for i in range(n)), Vector()).dot(q) > 0:   # U() mirrors, so the winding is turned here
        p.reverse()
    bm = bmesh.new()
    bm.faces.new([bm.verts.new(bev.U(*a)) for a in p])
    bm.normal_update()
    o = bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)
    o["decal"] = True
    return o


def sheet_poly(r, pts, t, key, normal, back=False):
    """Plate on a surface: polygon pts (3D, one plane), thickness t towards normal. The side on the surface is left open and
    reaches 2 cm into it, back=True closes it (plates that are seen from both sides)."""
    nrm = Vector(normal).normalized()
    n = len(pts)
    lo = [Vector(p) - nrm * (0 if back else .02) for p in pts]
    v = [tuple(p) for p in lo] + [tuple(Vector(p) + nrm * t) for p in pts]
    area = sum(((Vector(pts[i]).cross(Vector(pts[(i + 1) % n]))) for i in range(n)), Vector()).dot(nrm)
    f = [[i, (i + 1) % n, n + (i + 1) % n, n + i] for i in range(n)] + [list(range(n, 2 * n))] + ([list(range(n))[::-1]] if back else [])
    if area > 0:    # U() mirrors (Unity is left-handed): the winding turns, or Unity culls the plate from outside
        f = [q[::-1] for q in f]
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*q)) for q in v]
    for q in f:
        bm.faces.new([vs[i] for i in q])
    bm.normal_update()
    return bev._obj("p", bm, ms(key), (0, 0, 0), (0, 0, 0), r)


def streak(r, at, w, h, key="run", side="z", sg=1, d=.03):
    """Rust run on a wall: two or three uneven tongues. at = top middle on the wall face."""
    x, y, z = at
    out = [(-w / 2, 0), (w / 2, 0), (w * .46, -h * .5), (w * .24, -h * .62), (w * .16, -h), (-w * .06, -h * .97), (-w * .12, -h * .45),
           (-w * .3, -h * .7), (-w * .46, -h * .66)]
    if side == "z":
        pts, nrm = [(x + a, y + q, z) for a, q in out], (0, 0, sg)
    else:
        pts, nrm = [(x, y + q, z + a) for a, q in out], (sg, 0, 0)
    return decal(r, pts, d, key, nrm)


STROKES = {  # letters in a 1 x 1.6 field, (x0, y0, x1, y1)
    "G": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, 0, 1, 0), (1, 0, 1, .75), (1, .75, .5, .75)),
    "R": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 1.6, 1, .8), (0, .8, 1, .8), (.35, .8, 1, 0)),
    "A": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (1, 0, 1, 1.6), (0, .8, 1, .8)),
    "I": ((.5, 0, .5, 1.6),),
    "H": ((0, 0, 0, 1.6), (1, 0, 1, 1.6), (0, .8, 1, .8)),
    "V": ((0, 1.6, .5, 0), (1, 1.6, .5, 0)),
    "E": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, .8, .8, .8), (0, 0, 1, 0)),
    "S": ((0, 1.6, 1, 1.6), (0, .8, 0, 1.6), (0, .8, 1, .8), (1, 0, 1, .8), (0, 0, 1, 0)),
    "T": ((.5, 0, .5, 1.6), (0, 1.6, 1, 1.6)),
    "F": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, .8, .8, .8)),
    "C": ((0, 0, 0, 1.6), (0, 1.6, 1, 1.6), (0, 0, 1, 0)),
    "K": ((0, 0, 0, 1.6), (0, .7, 1, 1.6), (.2, .85, 1, 0)),
    "N": ((0, 0, 0, 1.6), (0, 1.6, 1, 0), (1, 0, 1, 1.6)),
}


def letter(r, ch, at, size, key, sg=1, w=.2, skip=()):
    """Painted letter as thin plates on a wall facing sg * z. skip: strokes that have peeled off."""
    at = (at[0], at[1], at[2] - sg * .02)
    for i, (x0, y0, x1, y1) in enumerate(STROKES[ch]):
        if i in skip:
            continue
        a = Vector((-(x0 - .5) * size * sg, y0 * size, 0)) + Vector(at)
        e = Vector((-(x1 - .5) * size * sg, y1 * size, 0)) + Vector(at)
        d = (e - a).normalized() * w * .5
        n = Vector((-d.y, d.x, 0))
        lift = sg * (.045 + .012 * i)   # strokes of different height, so their crossings do not flicker
        front = [a - d + n, e + d + n, e + d - n, a - d - n]
        decal(r, front, abs(lift), key, (0, 0, sg))


def sign(r, text, at, size, key, sg=1, w=.2, gap=1.5):
    """A line of letters, middle at at (foot of the letters), read from the sg * z side."""
    n = len(text)
    for i, ch in enumerate(text):
        if ch != " ":
            letter(r, ch, (at[0] - sg * (i - (n - 1) / 2) * size * gap, at[1], at[2]), size, key, sg, w)


def cloth(r, grid, keys, tone, t=.05, holes=(), closed=False):
    """Canvas over a grid of points grid[i][j]: outer and inner side and a rim, but no faces between the stripes.
    tone(i, j) -> colour index, holes: cells left out. The outer side is the one that looks up or away from the middle."""
    ni, nj = len(grid), len(grid[0])
    P = [[Vector(p) for p in row] for row in grid]
    mid = sum((p for row in P for p in row), Vector()) / (ni * nj) - Vector((0, .6, 0))
    cells = [(i, j) for i in range(ni if closed else ni - 1) for j in range(nj - 1) if (i, j) not in holes]
    nx = lambda i: (i + 1) % ni
    nrm = [[Vector() for _ in range(nj)] for _ in range(ni)]
    side = {}
    for i, j in cells:
        q = [P[i][j], P[nx(i)][j], P[nx(i)][j + 1], P[i][j + 1]]
        n = (q[2] - q[0]).cross(q[3] - q[1]).normalized()
        c0 = sum(q, Vector()) / 4
        s_ = 1 if n.dot(c0 - mid) > 0 else -1
        side[i, j] = s_
        for a, d in ((i, j), (nx(i), j), (nx(i), j + 1), (i, j + 1)):
            nrm[a][d] += n * s_
    v = [tuple(P[i][j]) for i in range(ni) for j in range(nj)]
    v += [tuple(P[i][j] - (nrm[i][j].normalized() if nrm[i][j].length else Vector((0, 1, 0))) * t) for i in range(ni) for j in range(nj)]
    ix, m0 = (lambda i, j: i * nj + j), ni * nj
    faces, tones = [], []
    use = {}
    for i, j in cells:
        q = [ix(i, j), ix(nx(i), j), ix(nx(i), j + 1), ix(i, j + 1)]
        if side[i, j] < 0:
            q.reverse()
        faces += [q, [m0 + k for k in reversed(q)]]
        tones += [tone(i, j)] * 2
        for a, d in zip(q, q[1:] + q[:1]):
            use.setdefault((min(a, d), max(a, d)), []).append((a, d, tone(i, j)))
    for e in use.values():
        if len(e) == 1:
            a, d, k = e[0]
            faces.append([d, a, m0 + a, m0 + d])
            tones.append(k)
    bm = bmesh.new()
    vs = [bm.verts.new(bev.U(*p)) for p in v]
    for f, k in zip(faces, tones):
        if len(set(v[i] for i in f)) < 3:
            continue
        try:
            fc = bm.faces.new([vs[i] for i in reversed(f)])   # U() mirrors
            fc.material_index = k
        except ValueError:
            pass
    bmesh.ops.delete(bm, geom=[q for q in bm.verts if not q.link_faces], context='VERTS')
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bm.normal_update()
    return bev._obj("p", bm, ms(keys), (0, 0, 0), (0, 0, 0), r)


def lug_wheel(r, x, y, z, rad, w, hub="yellow", lugs=0, n=12, dish=1, tire="tire", hubr=.52):
    """Tractor wheel with its axle along x. dish: side (+1/-1) the rim faces."""
    c(r, rad, w, (x, y, z), tire, n, "x", bevel=.05)
    c(r, rad * hubr, w + .08, (x, y, z), hub, 8, "x")
    axle(c(r, rad * .18, w + .2, (x, y, z), "iron", 6, "x"))
    for i in range(lugs):
        a = 2 * math.pi * (i + .5) / lugs
        for q in (-1, 1):
            bx(r, (w * .48, .1, .09), (x + q * w * .26, y + math.cos(a + q * .1) * rad, z + math.sin(a + q * .1) * rad), tire,
               rot=(math.degrees(a + q * .1), 0, 0))


# ---------------------------------------------------------------- finish and checks

def axle(o):
    """Marks a part that is meant to run through its bearing, the motion check leaves it out."""
    o["axle"] = True
    return o


def _base(o):
    return o.name.split(".")[0]


def pivot(r, name, at=(0, 0, 0), rot=None):
    """Pivot of a moving part that is not called Anim_* (Wheel, Cabin_0, Spin)."""
    g = grp(name, r, at, rot=rot)
    g["pivot"] = True
    return g


def _owner(o, r):
    """The group or pivot a part belongs to."""
    p = o.parent
    while p is not r and not p.get("pivot") and not _base(p).startswith(("GRP_", "Anim_")):
        p = p.parent
    return p


def meshes(r):
    return [o for o in r.children_recursive if o.type == 'MESH' and not o.name.startswith("COL_")]


def cull_ground(r):
    """Cuts off what is below the ground, and removes undersides that lie on it: never seen, and they would share one plane."""
    bpy.context.view_layer.update()
    for o in meshes(r):
        mw = r.matrix_world.inverted() @ o.matrix_world
        zs = [(mw @ v.co).z for v in o.data.vertices]
        if max(zs) < .002:
            bpy.data.objects.remove(o, do_unlink=True)
            continue
        if min(zs) < -.021:
            inv = mw.inverted()
            bm = bmesh.new()
            bm.from_mesh(o.data)
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=inv @ Vector((0, 0, 0)),
                                   plane_no=(mw.to_3x3().transposed() @ Vector((0, 0, 1))).normalized(), clear_inner=True)
            bm.to_mesh(o.data)
            bm.free()
        n3 = mw.to_3x3().inverted().transposed()
        bm = bmesh.new()
        bm.from_mesh(o.data)
        down = [f for f in bm.faces if (n3 @ f.normal).normalized().z < -.98 and all((mw @ v.co).z < .03 for v in f.verts)]
        if down and len(down) < len(bm.faces):
            bmesh.ops.delete(bm, geom=down, context='FACES_ONLY')
            bm.to_mesh(o.data)
        bm.free()


def cull_hidden(r):
    """Removes faces that lie completely inside another part of the same group: nobody sees them, they cost triangles and
    they are where parts share a plane."""
    groups = {}
    for o in meshes(r):
        groups.setdefault(_owner(o, r), []).append(o)
    for parts in groups.values():
        info = []
        for o in parts:
            mw, me = o.matrix_world, o.data
            vs = [mw @ v.co for v in me.vertices]
            fs = [[vs[i] for i in p.vertices] for p in me.polygons]
            cen = [sum(f, Vector()) / len(f) for f in fs]
            nrm = [(mw.to_3x3() @ p.normal).normalized() for p in me.polygons]
            convex = len(fs) >= 6 and all((v - c0).dot(n0) < 1e-4 for c0, n0 in zip(cen, nrm) for v in vs)
            used = {}
            for p in me.polygons:
                for k in p.edge_keys:
                    used[k] = used.get(k, 0) + 1
            convex = convex and all(q == 2 for q in used.values())
            lo = [min(v[i] for v in vs) for i in range(3)]
            hi = [max(v[i] for v in vs) for i in range(3)]
            info.append((fs, cen, nrm, convex, lo, hi))
        for a, o in enumerate(parts):
            fs, cen, nrm, _, lo, hi = info[a]
            gone = set()
            for k, (_, c2, n2, convex, lo2, hi2) in enumerate(info):
                if k == a or not convex or any(lo[i] > hi2[i] or lo2[i] > hi[i] for i in range(3)):
                    continue
                for i, f in enumerate(fs):
                    if i not in gone and all((v - q).dot(n) < -.001 for v in f for q, n in zip(c2, n2)):
                        gone.add(i)
            if gone and len(gone) < len(fs):
                bm = bmesh.new()
                bm.from_mesh(o.data)
                bm.faces.ensure_lookup_table()
                bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context='FACES_ONLY')
                bm.to_mesh(o.data)
                bm.free()


def _tree(o, mw=None):
    mw = mw or o.matrix_world
    return BVHTree.FromPolygons([mw @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])


def floating(r):
    """Parts that hang in the air: not connected to anything that stands on the ground."""
    parts = meshes(r)
    trees = [_tree(o) for o in parts]
    boxes = []
    for o in parts:
        pts = [o.matrix_world @ v.co for v in o.data.vertices]
        boxes.append(([min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]))
    ok = [bx_[0][2] < .06 or bool(o.get("held")) for o, bx_ in zip(parts, boxes)]
    todo = [i for i, k in enumerate(ok) if k]
    while todo:
        i = todo.pop()
        for j in range(len(parts)):
            if ok[j]:
                continue
            la, ha = boxes[i]
            lb, hb = boxes[j]
            if any(la[k] > hb[k] + .001 or lb[k] > ha[k] + .001 for k in range(3)):
                continue
            inside = all(la[k] <= lb[k] and ha[k] >= hb[k] for k in range(3))
            if inside or trees[i].overlap(trees[j]):
                ok[j] = True
                todo.append(j)
    return [f"line {parts[i]['line']} {parts[i].data.materials[0].name[9:]}@{tuple(round((-1, -1, 1)[q] * (boxes[i][0][q] + boxes[i][1][q]) / 2, 2) for q in (0, 1, 2))}"
            for i in range(len(parts)) if not ok[i] and not parts[i].get("decal")]


def motion(r, spins, steps=24):
    """Turns every moving part once around: places where it passes through a part it does not already touch at its axle."""
    out = []
    still = [o for o in meshes(r) if not _base(_owner(o, r)).startswith("Anim_") and not _owner(o, r).get("pivot")]
    st = [(o, _tree(o)) for o in still]
    still = [o for o in still if not o.get("axle")]
    st = [q for q in st if not q[0].get("axle")]
    for prefix, axis in spins:
        pivots = [o for o in r.children_recursive if o.type == 'EMPTY' and o.name.startswith(prefix)]
        if not pivots:
            out.append(prefix + " missing")
        ax = {"x": Vector((1, 0, 0)), "y": Vector((0, 0, 1)), "z": Vector((0, 1, 0))}[axis]
        for p in pivots:
            kids = [o for o in meshes(r) if _owner(o, r) is p and not o.get("axle")]
            loc = p.matrix_world.translation
            hits = {}
            for i in range(steps):
                turn = Matrix.Translation(loc) @ Matrix.Rotation(2 * math.pi * i / steps / 1.0, 4, ax) @ Matrix.Translation(-loc)
                for o in kids:
                    t = _tree(o, turn @ o.matrix_world)
                    for q, tq in st:
                        for pa, pb in t.overlap(tq):
                            f = q.data.polygons[pb]
                            w = q.matrix_world @ f.center
                            hits.setdefault(q, []).append((round(-w.x, 2), round(w.z, 2), round(-w.y, 2)))
                            break
            for q, w in hits.items():
                out.append(f"{p.name} x line {q['line']} {q.data.materials[0].name[9:]} {len(w)}x at {w[0]}")
    return out


def join(r):
    """One mesh per group and pivot."""
    bpy.context.view_layer.update()
    owners = {}
    for o in meshes(r):
        own = _owner(o, r)
        glow = all(q.name.startswith("Glow_") for q in o.data.materials)
        owners.setdefault((own, glow), []).append(o)
    for (own, glow), parts in owners.items():
        n = _base(own)
        if own is r:
            name = "Glow_Body" if glow else "Body"
        elif n.startswith("GRP_"):      # keeps its prefix, so a lamp fades with the Deco_Roof it hangs on
            name = n[4:] + ("_Glow" if glow and len([k for k in owners if k[0] is own]) > 1 else "")
        else:
            name = ("Glow_" if glow else "") + (n[5:] if n.startswith("Anim_") else n) + "_Mesh"
        out = Y._join(name, own, parts, 0.0, 0)
        if n.startswith("GRP_"):
            mw = out.matrix_world.copy()
            out.parent = r
            out.matrix_basis = r.matrix_world.inverted() @ own.matrix_world
    for o in [q for q in r.children_recursive if q.name.startswith("GRP_")]:
        bpy.data.objects.remove(o, do_unlink=True)
    idle = True                     # helpers that only placed parts are empty now
    while idle:
        idle = [q for q in r.children_recursive if q.type == 'EMPTY' and not q.children and not q.get("point")]
        for o in idle:
            bpy.data.objects.remove(o, do_unlink=True)
    bpy.context.view_layer.update()


def build(name, checks=True, joined=True):
    """Returns (root, [problems])."""
    p = PROPS[name]
    r = lp.empty(name)
    p["fn"](r, **p["args"])
    bad = []
    if p.get("raw"):
        return r, bad
    bpy.context.view_layer.update()
    fl = floating(r) if checks else []
    turn = motion(r, p["spins"]) if checks else []
    if checks and p["own_check"]:
        turn += p["own_check"](r)
    cull_ground(r)
    cull_hidden(r)
    if checks:
        parts = meshes(r)
        mats = {o.name: o.data.materials[0].name[9:] for o in parts}
        hit = check_coplanar.coplanar(parts, dist=NEAR)
        hit += [q for q in check_coplanar.coplanar(parts, dist=FAR) if mats[q[0]] != mats[q[1]] and q[2] > 5000 and q[:2] not in {w[:2] for w in hit}]
        lines = {o.name: o["line"] for o in parts}
        seen = {}
        for a, d, area, at in hit:
            e = seen.setdefault((lines[a], lines[d]), [f"{mats[a]}/{mats[d]}", 0, 0.0, tuple(round(q, 2) for q in (-at[0], at[2], -at[1]))])
            e[1] += 1
            e[2] = max(e[2], area / 1e6)
        for (la, ld), e in sorted(seen.items(), key=lambda q: -q[1][2]):
            bad.append(f"FLICKER {e[0]} lines {la}/{ld} {e[1]}x {e[2]:.4f} m2 at {e[3]}")
        if PROFILE:
            per = {}
            for o in parts:
                q = per.setdefault(o["line"], [0, 0])
                q[0] += 1
                q[1] += sum(len(f.vertices) - 2 for f in o.data.polygons)
            print("LINES", name, " ".join(f"{k}:{v[1]}({v[0]})" for k, v in sorted(per.items(), key=lambda q: -q[1][1])[:22]))
        if fl:
            bad.append("FLOATING " + " ".join(fl[:10]) + f" ({len(fl)})")
        bad += ["MOTION " + q for q in turn]
    if joined:
        join(r)
    return r, bad
