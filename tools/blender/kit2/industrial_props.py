"""kit2 family "industrial_props": everything that stands, hangs or tells a story INSIDE the Industrial Zone buildings.

Plan 2026-12-21-industrial-map.md, section 3.2. Each piece is fn(k, w, d, h): w along x, d along z, h up, metres, Unity
axes, front = +z, origin = centre of the footprint on the floor (also for wall and ceiling pieces: lowest point is y 0).
@piece registers it once per size (`_A`, `_B`, ... when there are several) and adds one collision box unless col=False.
Walkable pieces are named Deck_* and have no COL_ child. Colours: only design section 2.1, used unweathered.
finalize() closes every build: join meshes per pivot, fit to the exact table size, press the floor points onto y 0.
Export with style.JITTER = 0 (make_industrial_props.py does), the offset is already in the mesh.
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

import lp
import style
from kit2 import bev, street

P = dict(
    conc="#4B4C4C", conc_d="#3A3B3D", asph="#333438", grav="#4A423C", slag="#2C2A2C", earth="#4A3D31",
    brick="#5E3B32", brick_d="#432D2A", corr="#5A6468", sheet="#6E4630", plas="#77746A",
    steel="#6B7378", steel_d="#3F464B", rust="#8A4B2A", rust_l="#B0673A",
    yel="#C99A2E", red="#A8362B", blue="#3E5F78", chalk="#C9C5B8", grn="#5C5F3C", grn_l="#6E6845",
    Glow_Heat="#FF7A1F", Glow_Core="#FFD08A", Glow_Power="#5FE3FF", Glow_Gas="#A8E04A", Glow_Lamp="#FFB45C",
)


def m(key):
    """Palette material in the exact design colour (style weathering off); glowing ones start with Glow_."""
    old, style.ACTIVE = style.ACTIVE, False
    try:
        return lp.mat(key if key.startswith("Glow_") else "Mat_Ind_" + key, P[key])
    finally:
        style.ACTIVE = old


def ms(keys):
    return [m(x) for x in keys.split("/")]


# ---------------------------------------------------------------- builder

class K:
    """Short-hand builder. Material strings are "side", "side/top" or "side/top/bottom"."""

    def __init__(s, r):
        s.r = r

    def at(s, x=0, y=0, z=0, ry=0, rot=None):
        return K(bev.grp("Grp", s.r, (x, y, z), ry, rot))

    def anim(s, name, x, y, z):
        return K(bev.grp("Anim_" + name, s.r, (x, y, z)))

    def b(s, mk, size, pos, bv=0, ry=0, rot=None, tp=1.0, name="Box"):
        """Box, size (x, height, z), pos = centre of its underside (centre of the box when rot is given)."""
        x, y, z = pos
        if rot is None:
            y += size[1] / 2
        tone = lambda f: 1 if f.normal.y > 0.5 else (2 if f.normal.y < -0.5 else 0)
        return bev.box(name, size, (x, y, z), ms(mk), s.r, bevel=bv, rot_y=ry, rot=rot, taper=tp, tone=tone)

    def c(s, mk, r, h, pos, n=10, r2=None, ax="y", bv=0, rot=None):
        """Cylinder. ax y: pos = centre of its underside; ax x or z: pos = centre."""
        x, y, z = pos
        if ax == "y" and rot is None:
            y += h / 2
        rot = rot or {"y": None, "x": (0, 0, 90), "z": (90, 0, 0)}[ax]
        tone = lambda f: 1 if abs(f.normal.y) > 0.9 else 0
        return bev.cyl("Cyl", r, h, (x, y, z), ms(mk), s.r, verts=n, r2=r2, bevel=bv, rot=rot, tone=tone)

    def lathe(s, mk, prof, pos, n=12, ax="y", loop=False, turn=0.0):
        """Turned body, prof = [(radius, along), ...] with one material per segment (last one repeats). loop closes it."""
        bm = bmesh.new()
        mats = ms(mk)
        rings = []
        for rad, t in prof:
            if rad < 1e-4:
                rings.append([bm.verts.new(s._ax(0, 0, t, ax))])
                continue
            rings.append([bm.verts.new(s._ax(math.cos(2 * math.pi * (i + turn) / n) * rad,
                                             math.sin(2 * math.pi * (i + turn) / n) * rad, t, ax)) for i in range(n)])
        idx = []
        m_ = len(rings)
        for q in range(m_ if loop else m_ - 1):
            a, b = rings[q], rings[(q + 1) % m_]
            for i in range(n):
                j = (i + 1) % n
                vs = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]
                u = []
                for v in vs:
                    if v not in u:
                        u.append(v)
                if len(u) > 2:
                    bm.faces.new(u)
                    idx.append(min(q, len(mats) - 1))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return bev._obj("Lathe", bm, mats, pos, (0, 0, 0), s.r, lambda f: idx[f.index])

    @staticmethod
    def _ax(a, b, t, ax):
        p = {"y": (a, t, b), "x": (t, a, b), "z": (a, b, t)}[ax]
        return (-p[0], -p[2], p[1])

    def bars(s, mk, w, segs, d=None, sides=4, up=(0, 1, 0)):
        return street.bars("Bars", segs, w, m(mk), s.r, sides=sides, d=d, up=up)

    def p(s, mk, prof, w, pos, bv=0, ry=0, rot=None):
        """Profile [(z, y), ...] pulled along x, width w."""
        tone = lambda f: 1 if f.normal.y > 0.5 else 0
        return bev.prism("Prism", prof, w / 2, pos, ms(mk), s.r, bevel=bv, rot_y=ry, rot=rot, tone=tone)

    def px(s, mk, prof, d, pos, bv=0):
        """Profile [(x, y), ...] pulled along z, depth d."""
        return s.p(mk, [(-x, y) for x, y in prof], d, pos, bv, ry=-90)

    def blob(s, mk, radii, pos, seed=0, jit=0.14, sub=2, flat=None):
        return bev.blob("Blob", radii, pos, ms(mk), s.r, seed=seed, jit=jit, subdiv=sub, squash_below=flat)

    def poly(s, mk, polys, face="y"):
        """Flat marks (rust, paper, stripes) in one mesh, all looking along face (y, z, -z, x, -x)."""
        bm = bmesh.new()
        want = Vector({"y": (0, 0, 1), "z": (0, -1, 0), "-z": (0, 1, 0), "x": (-1, 0, 0), "-x": (1, 0, 0)}[face])
        for pts in polys:
            f = bm.faces.new([bm.verts.new((-x, -z, y)) for x, y, z in pts])
            f.normal_update()
            if f.normal.dot(want) < 0:
                f.normal_flip()
        return bev._obj("Mark", bm, m(mk), (0, 0, 0), (0, 0, 0), s.r)

    def spots(s, mk, size, pos, n=6, seed=1, r=(0.12, 0.35), faces=("z", "-z", "x", "-x", "y"), low=False):
        """Ragged wear marks on the outside of a box (pos = centre of its underside). low = near the lower edge."""
        rng = random.Random(seed)
        w, h, d = size
        by = {}
        for i in range(n):
            f = faces[i % len(faces)]
            ua, ub = {"z": (w, h), "-z": (w, h), "x": (d, h), "-x": (d, h), "y": (w, d)}[f]
            ra = min(rng.uniform(*r), ua * 0.3)
            rb = min(rng.uniform(*r), ub * 0.3)
            cu = rng.uniform(-ua / 2 + ra, ua / 2 - ra)
            cv = (-ub / 2 + rb) if (low and f != "y") else rng.uniform(-ub / 2 + rb, ub / 2 - rb)
            pts = []
            for q in range(6):
                a = 2 * math.pi * q / 6 + rng.uniform(-0.3, 0.3)
                g = rng.uniform(0.55, 1.0)
                u, v = cu + math.cos(a) * ra * g, cv + math.sin(a) * rb * g
                e = 0.012
                x, y, z = {"z": (u, h / 2 + v, d / 2 + e), "-z": (u, h / 2 + v, -d / 2 - e),
                           "x": (w / 2 + e, h / 2 + v, u), "-x": (-w / 2 - e, h / 2 + v, u), "y": (u, h + e, v)}[f]
                pts.append((pos[0] + x, pos[1] + y, pos[2] + z))
            by.setdefault(f, []).append(pts)
        for f, polys in by.items():
            s.poly(mk, polys, f)

    def stripes(s, x0, x1, y0, y1, z, step=0.3, face="z", mk="slag"):
        """Slanted warning stripes on a plane: x is the running axis (z axis for face x / -x)."""
        polys, x, sl = [], x0, min(step / 2, y1 - y0)
        while x + step / 2 + sl <= x1 + 1e-3:
            q = [(x, y0), (x + step / 2, y0), (x + step / 2 + sl, y1), (x + sl, y1)]
            polys.append([(u, v, z) if face in ("z", "-z") else ((u, z, v) if face == "y" else (z, v, u)) for u, v in q])
            x += step
        if polys:
            s.poly(mk, polys, face)

    def text(s, mk, txt, x, y, z, h, w, t=0.03, gap=None):
        """Stroke letters on a plane facing +z, readable from the front."""
        gap = w * 0.4 if gap is None else gap
        segs = street.text_segs(txt, x, y, z, h, w, gap)
        polys = []
        for a, b in segs:
            a, b = Vector(a), Vector(b)
            u = (b - a).normalized()
            n = Vector((-u.y, u.x, 0)) * t / 2
            a, b = a - u * t / 2, b + u * t / 2
            polys.append([tuple(q) for q in (a - n, b - n, b + n, a + n)])
        s.poly(mk, polys, "z")

    # ------------------------------------------------ shared sub-assemblies

    def legs(s, mk, w, d, h, t=0.08, y=0.0):
        s.bars(mk, t, [((x, y, z), (x, y + h, z)) for x in (-w / 2 + t / 2, w / 2 - t / 2) for z in (-d / 2 + t / 2, d / 2 - t / 2)])

    def tire(s, pos, ro, w, ax="x", hub="steel", n=10):
        s.lathe("slag/asph/slag/" + hub, [(ro * 0.55, w / 2), (ro, w / 2), (ro, -w / 2), (ro * 0.55, -w / 2)], pos, n, ax, True)

    def wheel(s, pos, ro, w, ax="x", hub="plas", n=10):
        s.lathe(hub + "/asph/slag/asph/" + hub, [(0, w * 0.3), (ro * 0.55, w * 0.3), (ro, w / 2), (ro, -w / 2), (ro * 0.55, -w * 0.3),
                                                (0, -w * 0.3)], pos, n, ax)

    def crate(s, size, pos, ry=0, mk="sheet/rust", frame="earth", mark=None):
        w, h, d = size
        g = s.at(*pos, ry=ry)
        g.b(mk, (w * 0.94, h * 0.97, d * 0.94), (0, 0, 0))
        t = min(0.09, w * 0.1)
        for z in (-1, 1):
            for y in (0, h - t):
                g.b(frame, (w, t, t), (0, y, z * (d / 2 - t / 2)))
        for x in (-1, 1):
            g.b(frame, (t, h, d), (x * (w / 2 - t / 2), 0, 0))
        if mark:
            g.poly(mark, [[(-w * .16, h * .35, d / 2 + .012), (w * .16, h * .35, d / 2 + .012), (w * .16, h * .65, d / 2 + .012), (-w * .16, h * .65, d / 2 + .012)]], "z")
        return g

    def barrel(s, pos, r=0.29, h=0.85, mk="blue", lid="steel_d", n=9):
        s.lathe("%s/%s/%s/%s/%s/%s" % (mk, mk, "steel_d", mk, mk, lid),
                [(0, 0), (r, 0), (r, h * 0.45), (r * 1.06, h * 0.5), (r, h * 0.55), (r, h), (0, h - 0.02)], pos, n)

    def box_small(s, pos, size=(0.4, 0.3, 0.35), ry=0, mk="sheet/rust"):
        s.b(mk, size, pos, ry=ry)
        s.b("chalk", (size[0] * 0.18, 0.012, size[2] * 1.01), (pos[0], pos[1] + size[1], pos[2]), ry=ry)

    def papers(s, pos, n=4, spread=0.4, seed=1, mk="chalk", size=0.24):
        rng = random.Random(seed)
        polys = []
        for i in range(n):
            x, z = pos[0] + rng.uniform(-spread, spread), pos[2] + rng.uniform(-spread, spread) * 0.7
            a = rng.uniform(0, 3.1)
            y = pos[1] + 0.004 * i
            polys.append([(x + math.cos(a) * u - math.sin(a) * v, y, z + math.sin(a) * u + math.cos(a) * v)
                          for u, v in ((-size / 2, -size * .7), (size / 2, -size * .7), (size / 2, size * .7), (-size / 2, size * .7))])
        s.poly(mk, polys, "y")

    def monitor(s, pos, ry=0, glow="Glow_Power", w=0.5):
        g = s.at(*pos, ry=ry)
        g.b("steel_d", (0.24, 0.05, 0.2), (0, 0, 0))
        g.b("steel_d", (0.07, 0.06, 0.07), (0, 0.04, -0.03))
        g.b("steel_d/steel", (w, 0.25, 0.1), (0, 0.07, 0))
        e = 0.062
        g.poly(glow, [[(-w * .42, .1, e), (w * .42, .1, e), (w * .42, .29, e), (-w * .42, .29, e)]], "z")

    def mug(s, pos, mk="red"):
        s.c(mk + "/slag", 0.05, 0.11, pos, 6)

    def chair(s, pos, ry=0, mk="blue"):
        g = s.at(*pos, ry=ry)
        g.legs("steel_d", 0.42, 0.42, 0.42, 0.04)
        g.b(mk, (0.46, 0.06, 0.46), (0, 0.42, 0))
        g.b(mk, (0.46, 0.36, 0.05), (0, 0.6, -0.2))
        g.bars("steel_d", 0.04, [((x, .45, -.2), (x, .65, -.2)) for x in (-.18, .18)])

    def gauge(s, pos, r=0.12, face="z", mk="chalk"):
        s.c("steel_d", r, 0.06, pos, 8, ax="z")
        x, y, z = pos
        s.poly(mk, [[(x + math.cos(i * math.pi / 4) * r * .75, y + math.sin(i * math.pi / 4) * r * .75, z + .042) for i in range(8)]], "z")
        s.poly("red", [[(x - .012, y, z + .05), (x + .012, y, z + .05), (x + r * .5, y + r * .5, z + .05)]], "z")

    def handwheel(s, pos, r=0.2, ax="y", mk="red"):
        s.lathe(mk, [(r * .8, -.025), (r, -.025), (r, .025), (r * .8, .025)], pos, 8, ax, True)
        x, y, z = pos
        q = r * .85
        ends = {"y": (((x - q, y, z), (x + q, y, z)), ((x, y, z - q), (x, y, z + q))),
                "z": (((x - q, y, z), (x + q, y, z)), ((x, y - q, z), (x, y + q, z))),
                "x": (((x, y - q, z), (x, y + q, z)), ((x, y, z - q), (x, y, z + q)))}[ax]
        s.bars(mk, .035, ends)

    def shelf(s, w, d, h, levels, mk="steel_d", plate="steel", back=True, bay=2.0):
        """Rack: posts per bay, plates at the given heights, a cross brace on the back. Returns bay centres."""
        n = max(1, round(w / bay))
        t = 0.08
        xs = [-w / 2 + t / 2 + i * (w - t) / n for i in range(n + 1)]
        s.bars(mk, t, [((x, 0, z), (x, h, z)) for x in xs for z in (-d / 2 + t / 2, d / 2 - t / 2)])
        for y in levels:
            s.b(plate, (w, 0.06, d * 0.98), (0, y, 0))
        if back:
            top = max(levels)
            s.bars(mk, 0.04, [((xs[i + (q % 2)], .1, -d / 2 + .05), (xs[i + 1 - (q % 2)], top, -d / 2 + .05)) for q, i in enumerate(range(n))])
        return [(xs[i] + xs[i + 1]) / 2 for i in range(n)], (w - t) / n - t

    def rollers(s, xs, y, r, length, mk="steel/steel_d", n=8):
        for x in xs:
            s.c(mk, r, length, (x, y, 0), n, ax="z")


# ---------------------------------------------------------------- registry

PROPS, BUDGET, SIZES, GROUP, RAW = {}, {}, {}, {}, {}


def piece(name, *sizes, budget=1500, col=True, group="props"):
    def deco(fn):
        for i, (w, d, h) in enumerate(sizes):
            key = name if len(sizes) == 1 else "%s_%s" % (name, "ABCDEF"[i])

            def build(r, w=w, d=d, h=h, key=key):
                fn(K(r), w, d, h)
                style.finish([r])       # facet offset per part, before the parts are joined
                finalize([r], key)
                if col:
                    bev.kit.col(key, (w, h, d), (0, h / 2, 0), r)

            # run.py detects "fn(r)" by a parameter without default
            PROPS[key] = build
            BUDGET[key] = budget
            SIZES[key] = (w, d, h)
            GROUP[key] = group
        return fn
    return deco


# ---------------------------------------------------------------- closing step

def _bounds(root):
    inv = root.matrix_world.inverted()
    pts = [inv @ (o.matrix_world @ v.co) for o in root.children_recursive
           if o.type == 'MESH' and not o.name.startswith("COL_") for v in o.data.vertices]
    return (Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)]))


def _join_to(pivot, objs, root):
    """Joins objs into one mesh below pivot, keeps materials as slots and flat shading. Glow stays its own mesh."""
    inv = pivot.matrix_world.inverted()
    groups = {}
    for o in objs:
        slots = [q.material for q in o.material_slots]
        for glow in (False, True):
            if any(q.name.startswith("Glow_") == glow for q in slots):
                groups.setdefault(glow, []).append((o, slots))
    out = []
    base = root.name if pivot is root else pivot.name[5:]
    for glow, items in groups.items():
        bm, mats = bmesh.new(), []
        for o, slots in items:
            me = o.data.copy()
            me.transform(inv @ o.matrix_world)
            keep = []
            for q in me.polygons:
                mt = slots[min(q.material_index, len(slots) - 1)]
                keep.append(mt.name.startswith("Glow_") == glow)
                if keep[-1]:
                    if mt not in mats:
                        mats.append(mt)
                    q.material_index = mats.index(mt)
            if not all(keep):
                part = bmesh.new()
                part.from_mesh(me)
                bmesh.ops.delete(part, geom=[f for f, kp in zip(list(part.faces), keep) if not kp], context='FACES')
                part.to_mesh(me)
                part.free()
            bm.from_mesh(me)
            bpy.data.meshes.remove(me)
        if not bm.faces:
            bm.free()
            continue
        me = bpy.data.meshes.new(base)
        bm.to_mesh(me)
        bm.free()
        for mt in mats:
            me.materials.append(mt)
        for q in me.polygons:
            q.use_smooth = False
        name = ("Glow_" if glow else "Body_") + base
        if objs[0].name.startswith("Deck_"):
            name = objs[0].name.split(".")[0] + ("_Glow" if glow else "")
        ob = bpy.data.objects.new(name, me)
        pivot.users_collection[0].objects.link(ob)
        ob.parent = pivot
        out.append((ob, name))
    for o in objs:
        bpy.data.objects.remove(o, do_unlink=True)
    for ob, name in out:
        ob.name = name                  # free again now, so no .001
    return [ob for ob, _ in out]


def finalize(roots, key):
    """Join per pivot, fit to SIZES, floor exactly 0. The size before fitting goes to RAW for the check."""
    for root in roots:
        bpy.context.view_layer.update()
        buckets = {}
        for o in list(root.children_recursive):
            if o.type != 'MESH' or o.name.startswith("COL_"):
                continue
            piv = o.parent
            while piv is not root and not piv.name.startswith("Anim_"):
                piv = piv.parent
            buckets.setdefault((piv, o.name.startswith("Deck_")), []).append(o)
        meshes = []
        for (piv, _), objs in buckets.items():
            meshes += _join_to(piv, objs, root)
        for o in list(root.children_recursive):
            if o.type == 'EMPTY' and o.name.startswith("Grp"):
                bpy.data.objects.remove(o, do_unlink=True)
        bpy.context.view_layer.update()
        lo, hi = _bounds(root)
        w, d, h = SIZES[key]
        want = (w, d, h)
        RAW[key] = [round(hi[i] - lo[i], 3) for i in range(3)]
        sc = Vector([want[i] / (hi[i] - lo[i]) for i in range(3)])
        off = Vector((-(lo.x + hi.x) / 2 * sc.x, -(lo.y + hi.y) / 2 * sc.y, -lo.z * sc.z))
        for o in root.children:
            if o.name.startswith("Anim_"):
                o.location = Vector([o.location[i] * sc[i] + off[i] for i in range(3)])
        for o in meshes:
            for v in o.data.vertices:
                p = Vector([v.co[i] * sc[i] for i in range(3)])
                if o.parent is root:
                    p += off
                    if p.z < 0.021:
                        p.z = 0.0
                v.co = p
            o.data.update()
        bpy.context.view_layer.update()


# ================================================================ rooms, desks, lockers

@piece("Desk_Guard", (2, 1, 1.1), budget=600)
def desk_guard(k, w, d, h):
    k.b("sheet/earth", (w, .72, .1), (0, 0, d / 2 - .05), .02)
    for x in (-1, 1):
        k.b("sheet/earth", (.1, .72, d - .1), (x * (w / 2 - .05), 0, -.05))
    k.b("earth/plas", (w, .06, d), (0, .72, 0), .015)
    k.b("steel_d/steel", (w * .98, .32, .06), (0, .78, d / 2 - .06))      # counter screen
    k.stripes(-w / 2 + .05, w / 2 - .05, .1, .3, d / 2 + .012, .3, mk="yel")
    k.monitor((.45, .78, -.1), 180, "Glow_Power", .46)
    k.b("steel_d", (.4, .03, .15), (.45, .78, -.36))
    k.b("slag", (.24, .09, .18), (-.35, .78, -.15))
    k.c("slag", .035, .28, (-.35, .9, -.15), 6, ax="x")                    # phone
    k.mug((-.7, .78, .1))
    k.papers((-.55, .79, -.3), 3, .15, 2)
    k.spots("rust", (w, .7, d), (0, 0, 0), 5, 3, faces=("z", "x", "-x"), low=True)


def _lockers(k, w, d, h, seed=1, open_at=2, cols=("blue", "blue", "corr", "blue", "sheet")):
    n = max(1, round(w / .62))
    cw = w / n
    rng = random.Random(seed)
    full, h = h, h - .3
    k.b("steel_d", (w, .1, d * .94), (0, 0, 0))
    for i in range(n):
        x = -w / 2 + cw * (i + .5)
        c = cols[rng.randrange(len(cols))]
        k.b(c + "/steel", (cw - .03, h - .14 - (.0 if i % 4 else .04), d - .06), (x, .1, 0))
        for side in (1, -1):
            z = side * (d / 2 - .03 + .012)
            f = "z" if side > 0 else "-z"
            dark = [[(x + a * cw * .28, y, z), (x - a * cw * .28, y, z), (x - a * cw * .28, y + .035, z), (x + a * cw * .28, y + .035, z)]
                    for a in (1,) for y in (h * .72, h * .77, h * .82)]
            dark.append([(x + cw * .3, h * .45, z), (x + cw * .38, h * .45, z), (x + cw * .38, h * .55, z), (x + cw * .3, h * .55, z)])
            k.poly("slag", dark, f)
        if i == open_at:
            k.b("slag", (cw * .8, h * .8, .02), (x, .16, d / 2 - .035))
            k.b(c, (.03, h * .84, cw * .75), (x - cw * .42, .13, d / 2 - .2), ry=0)
    k.b("steel_d/steel", (w, .05, d), (0, h - .05, 0))
    k.spots("rust", (w, h - .1, d - .04), (0, 0, 0), 7, seed + 3, (.1, .3), low=True)
    # what people left on top
    k.crate((.62, full - h, .5), (-w * .36, h, -.1), 9)
    k.box_small((-w * .2, h, .15), (.5, .2, .36), -14, "plas/chalk")
    k.b("red/brick", (.8, .18, .4), (w * .1, h, 0), .04, ry=-8)                  # sports bag
    k.bars("slag", .04, [((w * .1 - .2, h + .2, .02), (w * .1 + .2, h + .2, -.03))])
    k.lathe("yel", [(0, 0), (.2, 0), (.2, .03), (.14, .05), (.11, .15), (0, .18)], (w * .27, h, .2), 9)
    k.b("blue/corr", (.5, .1, .5), (w * .4, h, -.15), .02, ry=12)
    k.spots("rust", (w, h, d), (0, 0, 0), 3, seed + 9, (.15, .35), faces=("y",))


@piece("Locker_Row", (5, 1.2, 2), (5, 1.4, 2), budget=900)
def locker_row(k, w, d, h):
    _lockers(k, w, d, h, int(d * 10))


@piece("Bench_Long", (4, .6, .5), budget=500)
def bench_long(k, w, d, h):
    for z in (-.2, 0, .2):
        k.b("sheet/rust" if z else "earth/sheet", (w, .06, .17), (0, h - .06, z), .012)
    for x in (-1.6, 0, 1.6):
        k.bars("steel_d", .07, [((x, 0, -.25), (x, h - .06, -.18)), ((x, 0, .25), (x, h - .06, .18)), ((x, .2, -.2), (x, .2, .2))])
    k.b("chalk/plas", (.5, .03, .3), (1.1, h, 0), ry=12, tp=.9)
    k.b("steel_d", (.13, .08, .3), (-.7, 0, .05), ry=20)
    k.b("steel_d", (.13, .08, .3), (-.5, 0, -.05), ry=-8)


@piece("Shower_Wall", (3, .3, 2), budget=600)
def shower_wall(k, w, d, h):
    k.b("plas/chalk", (w, h - .06, .16), (0, 0, 0), .02)
    k.b("steel_d", (w, .06, .22), (0, h - .06, 0))
    lines = [[(-w / 2 + .02, y, z), (w / 2 - .02, y, z), (w / 2 - .02, y + .025, z), (-w / 2 + .02, y + .025, z)] for y in (.4, .8, 1.2, 1.6) for z in (.092,)]
    k.poly("conc", lines, "z")
    k.poly("conc", [[(x, y, -.092) for x, y in ((-w / 2, a), (w / 2, a), (w / 2, a + .025), (-w / 2, a + .025))] for a in (.4, .8, 1.2, 1.6)], "-z")
    for x in (-1, 0, 1):
        z = .115
        k.bars("steel", .05, [((x, .85, z), (x, 1.75, z))])
        k.c("steel", .1, .05, (x, 1.7, z + .02), 7)
        k.handwheel((x, .9, z + .015), .07, "z", "red" if x else "blue")
    k.spots("rust", (w, h, .16), (0, 0, 0), 6, 4, faces=("z", "-z"), low=True)
    k.spots("conc_d", (w, h, .16), (0, 0, 0), 4, 9, faces=("z", "-z"))


@piece("Rack_High", (8, 1.4, 3.4), budget=1500)
def rack_high(k, w, d, h):
    cs, bw = k.shelf(w, d, h, (.12, 1.2, 2.3), "blue", "steel_d", bay=2.66)
    k.bars("yel", .12, [((-w / 2 + .06, y, z), (w / 2 - .06, y, z)) for y in (1.15, 2.25, 3.0) for z in (-d / 2 + .05, d / 2 - .05)], d=.1)
    rng = random.Random(4)
    for li, y in enumerate((.18, 1.26, 2.36)):
        for i, x in enumerate(cs):
            q = (li * 3 + i * 2) % 6
            if q == 5:
                continue
            k.b("earth/sheet", (bw * .8, .1, d * .85), (x, y, 0))
            y1 = y + .1
            if q in (0, 3):
                k.crate((bw * .7, .72, d * .75), (x, y1, 0), rng.uniform(-4, 4))
            elif q in (1,):
                for s in (-1, 1):
                    k.barrel((x + s * .42, y1, .1 * s), .3, .72, ("red", "blue")[s > 0], n=8)
            elif q == 2:
                k.b("corr/chalk", (bw * .75, .6, d * .8), (x, y1, 0), .04)
                k.bars("yel", .06, [((x - .5, y1 + .605, -d * .4), (x - .5, y1 + .605, d * .4)), ((x + .5, y1 + .605, -d * .4), (x + .5, y1 + .605, d * .4))], d=.02)
            else:
                k.box_small((x - .5, y1, 0), (.8, .5, .8), 6)
                k.box_small((x + .5, y1, .05), (.7, .6, .7), -8, "plas/chalk")
    k.spots("rust", (w, h * .6, d), (0, 0, 0), 4, 5, (.05, .06), faces=("z",))


@piece("Rack_Low", (6, 1.2, 1.8), budget=1200)
def rack_low(k, w, d, h):
    cs, bw = k.shelf(w, d, h - .02, (.12, .95), "sheet", "steel_d", bay=2)
    k.b("steel_d/steel", (w, .05, d), (0, h - .55, 0))
    for i, x in enumerate(cs):
        k.crate((bw * .6, .6, d * .7), (x - .2, .18, 0), 5 * i, mark="chalk" if i == 1 else None)
        k.b("blue/steel_d", (.5, .3, .7), (x + .45, 1.01, 0), tp=1.1)
        k.b("red/steel_d", (.5, .3, .7), (x - .3, 1.01, 0), tp=1.1)
    k.c("steel/slag", .22, 1.5, (-1.7, h - .28, .0), 8, ax="x")
    k.box_small((1.2, h - .5, 0), (.9, .45, .7), 8)
    k.box_small((2.4, h - .5, 0), (.6, .3, .6), -12, "plas/chalk")


def _room(k, w, d, h, wall, glow, wear, seed, sign=None):
    """Closed foreman cabin with a flat roof: strips of windows on all sides, clutter on top (that is what the camera sees)."""
    k.b("conc_d", (w - .04, .16, d - .04), (0, 0, 0))
    k.b(wall, (w - .16, h - .5, d - .16), (0, .14, 0), .03)
    n = int(w / .5)
    # board joints
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * ((d - .16) / 2 + .012)
        k.poly("steel_d", [[(x, .16, z), (x + .04, .16, z), (x + .04, 1.0, z), (x, 1.0, z)] for x in [-w / 2 + .3 + i * .62 for i in range(int((w - .6) / .62) + 1)]], f)
    for s in (1, -1):
        zz = s * (d / 2 - .06)
        nw = max(2, int((w - 1.8) / 1.3))
        for i in range(nw):
            x = -w / 2 + .9 + (i + .5) * (w - (2.2 if s > 0 else 1.2)) / nw
            k.b("steel_d", (1.12, 1.0, .08), (x, 1.05, zz))
            lit = (i + seed + (s > 0)) % 3 == 0
            e = s * (d / 2 - .06 + .055)
            k.poly(glow if lit else "blue", [[(x - .48, 1.13, e), (x + .48, 1.13, e), (x + .48, 1.97, e), (x - .48, 1.97, e)]], "z" if s > 0 else "-z")
            if not lit:
                e += s * .012
                k.poly("steel", [[(x - .3, 1.13, e), (x - .12, 1.13, e), (x + .25, 1.97, e), (x + .07, 1.97, e)]], "z" if s > 0 else "-z")
        xx = s * (w / 2 - .06)
        k.b("steel_d", (.08, 1.0, d * .45), (xx, 1.05, 0))
        e = s * (w / 2 - .06 + .055)
        k.poly("blue", [[(e, 1.13, -d * .2), (e, 1.13, d * .2), (e, 1.97, d * .2), (e, 1.97, -d * .2)]], "x" if s > 0 else "-x")
    # door at the front right end
    k.b("sheet/rust", (.95, 2.1, .1), (w / 2 - .85, .12, d / 2 - .06), .015)
    k.b("yel", (.06, .2, .06), (w / 2 - 1.2, 1.05, d / 2 - .03))
    # roof
    k.b("steel_d/corr", (w, .16, d), (0, h - .42, 0), .03)
    nx = int(w / .8)
    k.bars("steel", .05, [((-w / 2 + .4 + i * (w - .8) / nx, h - .25, -d / 2 + .1), (-w / 2 + .4 + i * (w - .8) / nx, h - .25, d / 2 - .1)) for i in range(nx + 1)], d=.04)
    k.b("steel/plas", (1.3, .2, 1.0), (-w * .28, h - .26, -d * .2), .03)
    k.lathe("slag/steel_d", [(0, 0), (.36, 0), (.36, .06), (0, .06)], (-w * .28, h - .06, -d * .2), 10)
    k.bars("rust", .14, [((-w * .28 + .6, h - .17, -d * .2), (w * .2, h - .17, -d * .2)), ((w * .2, h - .17, -d * .2), (w * .2, h - .17, -d / 2 + .1))])
    k.spots(wear, (w, .16, d), (0, h - .42, 0), 5, seed, (.35, .8), faces=("y",))
    k.spots("rust", (w - .16, h - .5, d - .16), (0, .14, 0), 8, seed + 1, (.15, .4), faces=("z", "-z", "x", "-x"), low=True)
    return k


@piece("Loading_Bay_Office", (8, 5, 3), budget=1500)
def loading_bay_office(k, w, d, h):
    _room(k, w, d, h, "corr/steel", "Glow_Lamp", "rust", 3)
    k.stripes(-w / 2 + .1, w / 2 - 1.4, .18, .42, d / 2 - .055, .4, mk="yel")
    k.box_small((1.6, h - .26, 1.3), (.8, .24, .6), 20)
    k.tire((2.8, h - .16, .9), .42, .2, "y")


@piece("Break_Room", (8, 5.1, 3), budget=1500)
def break_room(k, w, d, h):
    _room(k, w, d, h, "plas/chalk", "Glow_Lamp", "conc", 4)
    k.b("red", (2.2, .34, .08), (-1.4, 2.08, d / 2 - .03))
    k.text("chalk", "PAUSE", -1.4, 2.25, d / 2 + .02, .2, .16, .035)
    k.c("steel_d/slag", .16, .26, (2.4, h - .26, .8), 8)
    g = k.at(.6, h - .24, 1.2, 25)
    g.b("sheet", (1.2, .05, .4), (0, .16, 0))
    g.legs("steel_d", 1.1, .36, .16, .05)
    k.box_small((1.6, h - .26, 1.6), (.4, .2, .3), 20)


@piece("Office_Box", (7, 5.1, 3), (7, 5.4, 3), budget=1500)
def office_box(k, w, d, h):
    _room(k, w, d, h, "blue/steel" if d < 5.3 else "sheet/rust", "Glow_Lamp", "sheet", 5 if d < 5.3 else 7)
    k.papers((1.2, h - .24, 1.0), 4, .5, 5, size=.3)
    k.bars("steel", .05, [((2.6, h - .28, -1.8), (2.6, h, -1.8)), ((2.3, h - .08, -1.8), (2.9, h - .08, -1.8)), ((2.4, h - .16, -1.8), (2.8, h - .16, -1.8))])


@piece("Wall_In", (5, .2, 3), (5.6, .2, 3), (6.6, .2, 3), (7.6, .2, 3), budget=600)
def wall_in(k, w, d, h):
    k.b("plas/chalk", (w, h - .08, .14), (0, 0, 0), .012)
    k.b("brick_d", (w, .16, d), (0, 0, 0))
    k.b("steel_d/steel", (w, .08, d), (0, h - .08, 0))
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * .082
        k.poly("corr", [[(-w / 2 + .01, .16, z), (w / 2 - .01, .16, z), (w / 2 - .01, 1.2, z), (-w / 2 + .01, 1.2, z)]], f)
        k.poly("steel_d", [[(-w / 2 + .01, 1.2, z), (w / 2 - .01, 1.2, z), (w / 2 - .01, 1.26, z), (-w / 2 + .01, 1.26, z)]], f)
        x = s * w * .2
        rng = random.Random(int(w * 10) + s)
        pts = [(x + math.cos(a) * rng.uniform(.3, .5), 1.95 + math.sin(a) * rng.uniform(.25, .4), z) for a in [i * .7 for i in range(9)]]
        k.poly("brick", [pts], f)
        k.poly("brick_d", [[(x + u - .12, 1.95 + v, z * 1.09), (x + u + .12, 1.95 + v, z * 1.09), (x + u + .12, 1.98 + v, z * 1.09), (x + u - .12, 1.98 + v, z * 1.09)]
                           for u, v in ((0, 0), (.1, .12), (-.1, .12), (.08, -.12), (-.1, -.12))], f)
    k.spots("conc", (w, h - .1, .14), (0, 0, 0), 6, int(w), (.2, .5), faces=("z", "-z"))
    k.b("blue", (.7, .5, .03), (-w * .22, 1.5, .085))
    k.papers((0, 9, 0), 0)


@piece("Reception", (5, 1.2, 1.2), budget=1000)
def reception(k, w, d, h):
    k.b("steel_d", (w - .2, .12, d - .3), (0, 0, .05))
    k.b("sheet/earth", (w - .1, .86, .5), (0, .1, d / 2 - .33), .02)
    for i in range(7):
        k.b("brick/sheet", (.06, .84, .05), (-w / 2 + .35 + i * (w - .7) / 6, .11, d / 2 - .06))
    k.b("earth/plas", (w, .08, .56), (0, 1.0, d / 2 - .29), .02)
    k.b("earth/sheet", (w - .1, .06, .75), (0, .74, -.2), .015)
    for x in (-1, 1):
        k.b("sheet/earth", (.1, .74, .8), (x * (w / 2 - .12), 0, -.2))
    k.monitor((1.2, .8, -.15), 180, "Glow_Power")
    k.b("steel_d", (.42, .03, .16), (1.2, .8, -.42))
    k.papers((-.2, .82, -.3), 4, .3, 3)
    k.lathe("yel/yel/yel", [(0, 0), (.09, 0), (.06, .07), (0, .1)], (-.4, 1.08, .3), 8)     # bell
    k.b("steel_d/chalk", (.5, .05, .36), (.9, 1.08, .3), ry=8)
    k.b("brick_d", (.24, .12, .24), (-1.9, 1.08, .3))
    k.bars("grn_l", .035, [((-1.9, 1.14, .3), (-1.9 + a, 1.2 - .0 * b, .3 + b)) for a, b in ((.2, .1), (-.18, .1), (.05, -.2), (-.1, -.12))])
    k.spots("rust", (w - .1, .9, d - .1), (0, .1, 0), 4, 3, faces=("z",))


@piece("Desk_Office", (2.4, 1.2, 1.1), (2.5, 1.2, 1.1), budget=650)
def desk_office(k, w, d, h):
    alt = w > 2.45
    k.b("sheet/plas" if not alt else "earth/sheet", (w, .07, d), (0, .7, 0), .015)
    s = -1 if alt else 1
    k.b("steel_d/steel", (.55, .7, d - .2), (s * (w / 2 - .32), 0, 0), .015)
    for y in (.08, .28, .48):
        k.b("corr", (.45, .17, .03), (s * (w / 2 - .32), y, -d / 2 + .09))
        k.b("chalk", (.14, .03, .03), (s * (w / 2 - .32), y + .08, -d / 2 + .065))
    k.b("steel_d", (.06, .7, d - .15), (-s * (w / 2 - .08), 0, 0))
    k.b("steel_d", (w - .3, .4, .04), (0, .3, d / 2 - .12))
    k.monitor((-s * .1, .77, .1), 180, "Glow_Power" if alt else "Glow_Lamp", .5)
    k.b("steel_d/steel", (.44, .03, .16), (-s * .1, .77, -.22))
    k.papers((s * .7, .785, -.05), 4, .16, int(w * 10))
    k.b("red/blue", (.24, .16, .3), (-s * .85, .77, .15), ry=9)
    k.b("blue/chalk", (.22, .06, .3), (-s * .85, .93, .15), ry=-6)
    k.mug((s * .35, .77, -.35))
    k.bars("steel_d", .035, [((s * .95, .77, .3), (s * .95, 1.05, .3)), ((s * .95, 1.05, .3), (s * .7, 1.08, .15))])
    k.c("grn", .1, .08, (s * .68, 1.01, .14), 7, r2=.05)


@piece("Meeting_Table", (8, 2.4, .8), budget=1100)
def meeting_table(k, w, d, h):
    t = .72
    prof = [(-w / 2, -d * .3), (-w / 2 + .6, -d / 2), (w / 2 - .6, -d / 2), (w / 2, -d * .3), (w / 2, d * .3), (w / 2 - .6, d / 2), (-w / 2 + .6, d / 2), (-w / 2, d * .3)]
    bm = bmesh.new()
    bot, top = [bm.verts.new((-x, -z, t - .1)) for x, z in prof], [bm.verts.new((-x, -z, t)) for x, z in prof]
    bm.faces.new(bot), bm.faces.new(top)
    for i in range(8):
        bm.faces.new([bot[i], bot[(i + 1) % 8], top[(i + 1) % 8], top[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bev._obj("Top", bm, ms("brick_d/sheet"), (0, 0, 0), (0, 0, 0), k.r, lambda f: 1 if f.normal.y > .5 else 0)
    k.b("steel_d/blue", (w - 2.2, .02, .55), (0, t, 0))
    for x in (-2.6, 0, 2.6):
        k.b("steel_d", (.5, .62, .9), (x, 0, 0), tp=.6)
        k.b("steel_d", (.9, .06, 1.5), (x, 0, 0))
    for i, x in enumerate((-2.9, -1.5, .2, 1.7, 3.0)):
        k.papers((x, t + .012, .8 * (1 if i % 2 else -1)), 2 + i % 2, .16, 10 + i, size=.26)
    for x, z in ((-2.2, .7), (.9, -.8), (2.4, .75)):
        k.mug((x, t, z), "chalk")
    k.c("grn", .06, .08, (0, t, .1), 7)
    k.b("steel_d", (.5, .07, .35), (-.5, t + .01, -.05), ry=20)
    g = k.at(3.2, t, -.3, 30)
    g.b("sheet", (.5, .08, .36), (0, 0, 0))
    k.spots("earth", (w - 1.4, t, d - .3), (0, 0, 0), 4, 7, (.2, .5), faces=("y",))


@piece("File_Shelves", (6, .8, 2), budget=1200)
def file_shelves(k, w, d, h):
    cs, bw = k.shelf(w, d, h, (.06, .6, 1.14, 1.68), "steel_d", "steel", bay=1.5)
    k.b("steel_d", (w - .1, 1.6, .04), (0, .05, 0))
    rng = random.Random(8)
    cols = ("red", "blue", "grn", "plas", "brick", "chalk", "steel_d")
    for y in (.12, .66, 1.2):
        for x0 in cs:
            for s in (1, -1):
                if rng.random() < .22:
                    k.b("sheet/rust", (.5, .34, .26), (x0 + rng.uniform(-.3, .3), y, s * .2), ry=rng.uniform(-9, 9))
                    continue
                x = x0 - bw / 2 + .04
                for q in range(2):
                    ww = rng.uniform(.3, .62)
                    hh = rng.uniform(.34, .46)
                    k.b(rng.choice(cols) + "/chalk", (ww, hh, .27), (x + ww / 2, y, s * .2))
                    x += ww + .02
    for x, a, c in ((-2.4, 8, "sheet/rust"), (-1.7, -5, "plas/chalk"), (.4, 12, "sheet/rust"), (1.5, -10, "sheet/rust"), (2.3, 4, "blue/corr")):
        k.box_small((x, 1.74, .02 * a / 8), (.55, .25, .5), a, c)
    for z in (-.1, .0, .1):
        k.c("chalk", .05, 1.0, (-.6, 1.8, z), 6, ax="x")
    k.papers((1.0, 1.755, .1), 3, .15, 4)


@piece("Canteen_Table", (2.6, 1, .8), budget=600)
def canteen_table(k, w, d, h):
    k.b("steel_d/plas", (w, .06, d * .62), (0, .6, 0), .015)
    for z in (-1, 1):
        k.b("sheet/rust", (w * .96, .05, .2), (0, .4, z * (d / 2 - .1)), .012)
    for x in (-.85, .85):
        k.bars("steel_d", .06, [((x, 0, -.45), (x, .6, -.12)), ((x, 0, .45), (x, .6, .12)), ((x, .37, -.45), (x, .37, .45))])
    for x, z, r in ((-.7, .1, 8), (.35, -.1, -14)):
        k.b("blue/steel", (.42, .03, .3), (x, .66, z), ry=r)
        k.c("chalk", .09, .03, (x - .06, .69, z), 7)
        k.b("chalk", (.02, .012, .18), (x + .14, .69, z), ry=r)
    k.c("chalk/red", .055, .12, (.95, .66, .12), 6)
    k.c("steel", .035, .1, (0, .66, .08), 5)
    k.c("steel_d", .05, .11, (-.15, .72, -.18), 6, ax="x")


@piece("Serving_Counter", (10, 1, 1.2), budget=1300)
def serving_counter(k, w, d, h):
    k.b("steel_d", (w - .1, .12, d - .25), (0, 0, -.04))
    k.b("steel/plas", (w - .06, .74, d - .28), (0, .12, -.06), .02)
    k.b("steel_d/steel", (w, .06, d - .2), (0, .86, -.08), .015)
    k.bars("steel", .04, [((-w / 2 + .05, .8, z), (w / 2 - .05, .8, z)) for z in (d / 2 - .02, d / 2 - .1, d / 2 - .18)])
    for i in range(6):
        x = -w / 2 + .85 + i * 1.66
        k.poly("steel_d", [[(x - .8, .16, .372), (x - .77, .16, .372), (x - .77, .82, .372), (x - .8, .82, .372)]], "z")
        if i < 4:
            k.b("slag", (1.1, .02, .5), (x, .92, -.1))
            k.b(("rust", "grn_l", "slag", "chalk")[i], (1.0, .03, .4), (x, .925, -.1))
            k.bars("steel", .04, [((x - .55, .94, z), (x + .55, .94, z)) for z in (-.35, .15)])
    k.bars("steel_d", .05, [((x, .9, .2), (x, h - .03, .2)) for x in (-4.6, -1.6, 1.6)])
    k.b("steel_d/steel", (6.4, .04, .34), (-1.5, h - .04, .2))
    for i in range(4):
        k.c("chalk", .13, .03 + .03 * i, (2.4 + (i % 2) * .3, .92, -.3 + (i // 2) * .3), 8)
    k.lathe("steel/steel_d/slag/slag", [(0, 0), (.22, 0), (.22, .26), (.19, .26), (.19, .2), (0, .2)], (3.6, .92, -.05), 10)
    k.bars("steel", .03, [((3.6, 1.12, -.05), (3.85, 1.19, .1))])
    k.b("blue/steel", (.45, .1, .32), (4.5, .92, 0))
    k.spots("rust", (w - .06, .74, d - .28), (0, .12, -.06), 7, 6, faces=("z", "x", "z", "-z"), low=True)


# ================================================================ warehouse

@piece("Crate_Stack", (3, 2, 1.8), (3, 3, 1.8), budget=900)
def crate_stack(k, w, d, h):
    rng = random.Random(int(d))
    for z in (-1, 1) if d > 2.5 else (0,):
        dd = d / 2 if d > 2.5 else d
        z0 = z * d / 4
        k.b("earth", (w, .1, dd * .97), (0, 0, z0))
        k.crate((1.6, 1.0, dd * .92), (-.67, .1, z0), rng.uniform(-2, 2), mark="chalk")
        k.crate((1.2, .85, dd * .8), (.83, .1, z0), rng.uniform(-5, 5), "plas/chalk", "sheet")
    k.crate((1.1, .7, 1.05), (-.5, 1.1, -d * .12), 14, "blue/steel", "steel_d")
    k.crate((.8, .55, .75), (.8, .95, d * .1), -16)
    if d > 2.5:
        k.crate((.8, .6, .8), (-.6, 1.1, .95), -9, mark="red")
        k.barrel((.9, .95, -.9), .28, .8, "red")
    k.b("grn/grn_l", (1.0, .03, .9), (.75, 1.5 if d < 2.5 else .96, .25 if d < 2.5 else -.1), ry=8)


@piece("Rack_Cold", (3.5, 1.3, 2.4), budget=1100)
def rack_cold(k, w, d, h):
    k.b("steel_d", (w - .1, .12, d - .1), (0, 0, 0))
    k.b("chalk/plas", (w, h - .5, .1), (0, .12, -d / 2 + .05), .015)
    for x in (-w / 2 + .06, 0, w / 2 - .06):
        k.b("chalk/plas", (.1, h - .5, d - .06), (x, .12, 0))
    k.b("chalk/plas", (w, .12, d), (0, h - .42, 0), .02)
    k.b("steel_d/steel", (1.3, .25, .9), (-.7, h - .3, 0), .02)
    k.lathe("slag", [(0, 0), (.3, 0), (.3, .05), (0, .05)], (-.7, h - .05, 0), 10)
    k.bars("steel", .07, [((0, h - .2, .2), (1.5, h - .2, .2)), ((0, h - .2, -.1), (1.5, h - .2, -.1))])
    for y in (.72, 1.3):
        k.b("steel", (w - .15, .04, d - .15), (0, y, 0))
    rng = random.Random(2)
    for y in (.13, .76, 1.34):
        for x in (-1.3, -.85, -.4, .4, .85, 1.3):
            if rng.random() < .2:
                continue
            if rng.random() < .5:
                k.b(rng.choice(("blue/chalk", "red/chalk", "corr/chalk")), (.36, .34, .7), (x, y, .1))
            else:
                k.b("chalk", (.3, .24, .6), (x, y, .1), ry=8, tp=.85)
    # frost along the top edge and icicles
    k.bars("chalk", .07, [((x, h - .42, d / 2 - .06), (x, h - .42 - l, d / 2 - .06)) for x, l in ((-1.5, .2), (-1.2, .3), (-.7, .16), (.3, .28), (.7, .14), (1.4, .32))], sides=3)
    k.poly("chalk", [[(x + a * r, .025, z + b * r) for a, b in ((-1, -.4), (0, -.9), (1, -.3), (.8, .5), (-.4, .8))] for x, z, r in ((-.8, .45, .18), (.6, .5, .14))], "y")
    k.spots("corr", (w, h - .5, d), (0, .12, 0), 5, 3, faces=("-z", "x", "-x"), low=True)


@piece("Tire_Rack", (5, 1.4, 2), budget=1700)
def tire_rack(k, w, d, h):
    k.bars("sheet", .09, [((x, 0, z), (x, 1.5, z)) for x in (-w / 2 + .05, 0, w / 2 - .05) for z in (-d / 2 + .05, d / 2 - .05)])
    k.bars("yel", .08, [((-w / 2 + .05, y, z), (w / 2 - .05, y, z)) for y in (.22, 1.12) for z in (-.33, .33)])
    k.bars("sheet", .07, [((x, y, -d / 2 + .05), (x, y, d / 2 - .05)) for y in (.22, 1.12) for x in (-w / 2 + .05, 0, w / 2 - .05)])
    rng = random.Random(3)
    for y, r in ((.62, .45), (1.56, .44)):
        x = -w / 2 + .32
        while x < w / 2 - .25:
            ww = rng.choice((.3, .36, .42))
            if abs(x) > .18 and rng.random() < .9:
                k.lathe("slag/asph/slag/conc_d", [(r * .52, ww / 2), (r, ww / 2 * .85), (r, -ww / 2 * .85), (r * .52, -ww / 2)], (x, y, 0), 9, "x", True)
                if rng.random() < .35:
                    k.c("rust_l/rust", r * .5, ww * .5, (x, y, 0), 7, ax="x")
            x += ww + .12
    k.b("chalk", (.4, .25, .03), (0, 1.2, d / 2 - .0))


@piece("Parts_Shelf", (6, 1.2, 2), (7, 1.2, 2), (8, 1.2, 2), budget=1500)
def parts_shelf(k, w, d, h):
    cs, bw = k.shelf(w, d, h, (.1, .72, 1.34), "yel", "steel_d", bay=2)
    rng = random.Random(int(w))
    for li, y in enumerate((.16, .78, 1.4)):
        for i, x0 in enumerate(cs):
            q = (i * 2 + li + int(w)) % 5
            if q == 0:
                for j in range(3):
                    k.b(("blue", "red", "blue")[j] + "/slag", (.48, .3, .85), (x0 - .55 + j * .55, y, .05), tp=1.08)
            elif q == 1:
                k.c("steel/steel_d", .2, 1.2, (x0, y + .2, .25), 8, ax="x")
                k.c("rust/slag", .2, 1.3, (x0 + .1, y + .2, -.2), 8, ax="x")
            elif q == 2:
                k.lathe("steel_d/steel/steel_d/rust", [(.1, 0), (.34, 0), (.34, .22), (.1, .22)], (x0 - .4, y, 0), 9, "y", True)
                k.lathe("rust/rust_l/rust/steel_d", [(.1, 0), (.26, 0), (.26, .3), (.1, .3)], (x0 + .4, y, .1), 9, "y", True)
            elif q == 3:
                k.crate((1.0, .42, .85), (x0, y, 0), rng.uniform(-8, 8))
            else:
                k.box_small((x0 - .4, y, 0), (.6, .4, .7), 6)
                k.b("steel/steel_d", (.5, .28, .5), (x0 + .4, y, .1), ry=22)
    k.bars("yel", .08, [((-w / 2, h - .04, z), (w / 2, h - .04, z)) for z in (-d / 2 + .04, d / 2 - .04)])


@piece("Cable_Drum_Big", (2, 2, 1.6), budget=700)
def cable_drum_big(k, w, d, h):
    """Drum on its side: the round flange reads from above."""
    k.lathe("sheet/earth/sheet/rust/slag/slag/rust/sheet/earth/sheet/grav",
            [(.16, 0), (w / 2, 0), (w / 2, .16), (.72, .16), (.8, .3), (.8, 1.3), (.72, h - .16), (w / 2, h - .16), (w / 2, h), (.16, h), (.16, h - .2)],
            (0, 0, 0), 16, "y", True)
    k.bars("steel_d", .06, [((.8, y, .0), (0, y, .8)) for y in (.45, .8, 1.15)], d=.03)
    for a in range(6):
        x, z = math.cos(a * 1.047 + .5) * .55, math.sin(a * 1.047 + .5) * .55
        k.c("steel/steel_d", .05, .05, (x, h - .01, z), 6)
    k.poly("earth", [[(-w / 2 * .97, h + .012, z), (w / 2 * .97, h + .012, z), (w / 2 * .97, h + .012, z + .03), (-w / 2 * .97, h + .012, z + .03)] for z in (-.02,)], "y")
    k.poly("earth", [[(-q, h + .012, z), (q, h + .012, z), (q, h + .012, z + .03), (-q, h + .012, z + .03)] for z, q in ((-.4, .88), (.38, .88), (-.75, .6), (.72, .62))], "y")
    k.bars("slag", .08, [((.75, 1.0, .35), (.95, .5, .3)), ((.95, .5, .3), (.92, .04, .35)), ((.92, .04, .35), (.55, .04, .8))])


# ================================================================ workshop, vehicles

@piece("Workbench_Long", (5, 1, 1.2), (5, 1.4, 1.2), budget=1000)
def workbench_long(k, w, d, h):
    k.b("earth/sheet", (w, .1, d), (0, .76, 0), .02)
    for x in (-w / 2 + .15, 0, w / 2 - .15):
        k.bars("steel_d", .1, [((x, 0, -d / 2 + .1), (x, .76, -d / 2 + .1)), ((x, 0, d / 2 - .1), (x, .76, d / 2 - .1))])
    k.b("steel_d/steel", (w - .3, .05, d - .2), (0, .2, 0))
    k.b("red/steel_d", (1.1, .45, d - .25), (1.5, .28, 0))
    k.poly("steel_d", [[(1.0, y, d / 2 - .11), (2.0, y, d / 2 - .11), (2.0, y + .025, d / 2 - .11), (1.0, y + .025, d / 2 - .11)] for y in (.42, .57)], "z")
    k.box_small((-1.4, .25, 0), (.7, .35, .5), 7)
    k.b("steel_d/steel", (w, .34, .05), (0, .86, -d / 2 + .03))                     # low back board
    k.bars("chalk", .035, [((x, .9, -d / 2 + .075), (x + .06, 1.12, -d / 2 + .075)) for x in (-2, -1.8, -1.55, -1.3, .2, .4)], d=.03)
    k.b("blue/steel", (.2, .16, .34), (2.0, .86, .2))                               # vice
    k.b("blue/steel", (.3, .1, .12), (2.0, 1.02, .28))
    k.b("blue/steel", (.3, .1, .06), (2.0, 1.02, .1))
    k.bars("steel", .03, [((1.85, 1.0, .42), (2.15, 1.0, .42))])
    k.b("red", (.5, .2, .24), (-.4, .86, .1), ry=12)
    k.bars("steel_d", .035, [((-.55, 1.1, .1), (-.25, 1.1, .1))])
    k.b("steel_d/steel", (.45, .16, .3), (.75, .86, 0), ry=-12, tp=.8)
    k.c("steel", .06, .3, (1.1, .94, .05), 6, ax="x")
    k.papers((-1.3, .87, .1), 2, .15, 5, "blue", .34)
    k.lathe("rust", [(.07, 0), (.16, 0), (.16, .06), (.07, .06)], (-2.1, .86, .15), 8, "y", True)
    k.spots("slag", (w, .86, d), (0, 0, 0), 4, 3, (.1, .25), faces=("y",))


def _cab_glass(k, pts, face):
    k.poly("steel_d", pts, face)


@piece("Truck_Lifted", (9, 3, 3.4), budget=1800)
def truck_lifted(k, w, d, h):
    """Lorry on a four-post lift, cab at +x, bonnet open, one front wheel missing."""
    lift = 1.0
    for x in (-3.6, 2.4):
        for z in (-1, 1):
            k.b("yel/steel_d", (.24, 1.7, .24), (x, .08, z * (d / 2 - .14)), .02)
            k.b("steel_d", (.5, .08, .3), (x, 0, z * (d / 2 - .15)))
        k.b("yel", (.2, .14, d - .3), (x, .74, 0))
        k.stripes(-.12 + x, x + .13, .3, 1.5, d / 2 - .01, .3)
    for z in (-.85, .85):
        k.b("steel_d/steel", (8.4, .12, .5), (-.1, .86, z))
    k.b("slag/steel_d", (8.3, .22, .8), (-.2, 1.5, 0))
    # cargo bed with canvas bows
    k.b("sheet/earth", (5.4, .16, 2.4), (-1.75, 1.72, 0), .02)
    for z in (-1, 1):
        k.b("blue/steel", (5.4, .5, .07), (-1.75, 1.86, z * 1.18), .015)
    k.b("blue/steel", (.07, .5, 2.4), (-4.42, 1.86, 0))
    for x in (-4.3, -2.7, -1.1, .8):
        k.bars("steel_d", .06, [((x, 2.3, -1.15), (x, 3.1, -1.05)), ((x, 3.1, -1.05), (x, 3.36, 0)), ((x, 3.36, 0), (x, 3.1, 1.05)), ((x, 3.1, 1.05), (x, 2.3, 1.15))])
    k.px("grn/grn_l", [(-4.35, 3.12), (-1.4, 3.12), (-1.5, 3.16), (-4.35, 3.16)], .02, (0, 0, 1.08))
    for s in (-1, 1):
        k.b("grn/grn_l", (3.3, .04, 1.1), (-2.75, 3.24, s * .53), rot=(s * 14, 0, 0))
    k.crate((.9, .6, .9), (-.2, 1.88, .3), 12)
    # cab
    k.px("red/rust", [(1.15, 1.7), (3.0, 1.7), (3.0, 2.45), (2.7, 3.2), (1.15, 3.2)], 2.3, (0, 0, 0), .05)
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * 1.165
        k.poly("steel_d", [[(1.5, 2.45, z), (2.85, 2.45, z), (2.6, 3.05, z), (1.5, 3.05, z)]], f)
        k.poly("slag", [[(1.4, 1.8, z), (1.43, 1.8, z), (1.43, 3.1, z), (1.4, 3.1, z)]], f)
    k.poly("blue", [[(3.02, 2.5, -1), (3.02, 2.5, 1), (2.74, 3.13, .95), (2.74, 3.13, -.95)]], "x")
    k.b("red/steel_d", (1.3, .7, 1.7), (3.65, 1.7, 0), .04)
    k.b("steel/slag", (.9, .25, 1.0), (3.6, 2.3, 0))
    k.b("red/rust", (1.2, .05, 1.7), (3.25, 2.85, 0), rot=(0, 0, 65))
    k.b("steel_d/steel", (.18, .3, 2.3), (4.4, 1.6, 0), .02)
    k.b("slag", (.04, .4, 1.1), (4.31, 1.95, 0))
    for z in (-.95, .95):
        k.c("chalk", .14, .08, (4.36, 2.1, z), 8, ax="x")
        k.b("red/rust", (1.1, .08, .5), (3.6, 2.02, z * 1.02))
    for x in (-3.2, -2.1):
        for z in (-1, 1):
            k.wheel((x, 1.35, z * .98), .52, .38, "z", "plas", 10)
    k.wheel((3.6, 1.35, .98), .52, .34, "z", "plas", 10)
    k.c("rust/steel_d", .16, .3, (3.6, 1.35, -.95), 8, ax="z")
    k.tire((3.9, .18, -1.2), .28, .3, "y")
    k.spots("rust", (1.8, 1.4, 2.32), (2.1, 1.7, 0), 5, 3, faces=("z", "-z", "y"), low=True)


@piece("Fire_Truck", (7.5, 2.8, 3), budget=1800)
def fire_truck(k, w, d, h):
    D = d - .2
    k.b("slag/steel_d", (7.1, .3, 2.2), (-.05, .5, 0))
    for x in (-2.2, 2.35):
        for z in (-1, 1):
            k.wheel((x, .52, z * (D / 2 - .16)), .52, .36, "z", "chalk", 11)
    k.b("red", (4.7, 1.75, D), (-1.3, .75, 0), .05)
    k.b("steel/plas", (4.5, .06, D - .2), (-1.3, 2.5, 0))
    k.px("red", [(1.1, .75), (3.6, .75), (3.6, 1.65), (3.3, 2.45), (1.1, 2.45)], D, (0, 0, 0), .06)
    k.b("chalk", (7.2, .16, D + .03), (-.02, 1.05, 0))
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * (D / 2 + .013)
        k.poly("steel_d", [[(1.45, 1.6, z), (2.25, 1.6, z), (2.25, 2.3, z), (1.45, 2.3, z)], [(2.4, 1.6, z), (3.45, 1.6, z), (3.2, 2.3, z), (2.4, 2.3, z)]], f)
        for i in range(3):
            x = -2.95 + i * 1.5
            k.b("steel/plas", (1.3, 1.05, .05), (x, 1.3, s * (D / 2)))
            k.poly("steel_d", [[(x - .62, y, s * (D / 2 + .038)), (x + .62, y, s * (D / 2 + .038)), (x + .62, y + .03, s * (D / 2 + .038)), (x - .62, y + .03, s * (D / 2 + .038))] for y in (1.5, 1.7, 1.9, 2.1)], f)
    k.poly("blue", [[(3.615, 1.7, -1.1), (3.615, 1.7, 1.1), (3.33, 2.38, 1.05), (3.33, 2.38, -1.05)]], "x")
    k.b("steel_d/steel", (.2, .34, D + .06), (3.62, .5, 0), .03)
    for z in (-.95, .95):
        k.c("Glow_Lamp", .13, .06, (3.63, 1.2, z), 8, ax="x")
        k.b("blue", (.26, .18, .3), (2.2, 2.45, z * .8), .03)
    k.b("steel_d", (.3, .08, 2.0), (2.2, 2.42, 0))
    # ladder on the roof
    k.bars("steel", .07, [((-3.55, 2.82, z), (3.1, 2.9, z)) for z in (-.32, .32)])
    k.bars("chalk", .05, [((-3.3 + i * .5, 2.82 + i * .006, -.32), (-3.3 + i * .5, 2.82 + i * .006, .32)) for i in range(13)])
    k.b("steel_d", (.3, .28, .9), (-3.0, 2.55, 0))
    k.b("steel_d", (.3, .3, .9), (.6, 2.55, 0))
    k.lathe("brick/brick_d", [(.12, 0), (.38, 0), (.38, .16), (.12, .16)], (-1.9, 2.56, .85), 10, "y", True)
    k.lathe("sheet/rust", [(.12, 0), (.34, 0), (.34, .16), (.12, .16)], (-1.0, 2.56, .85), 10, "y", True)
    k.c("steel_d", .1, .3, (-2.2, 2.55, -.8), 7)
    k.bars("steel", .12, [((-2.2, 2.85, -.8), (-1.5, 2.93, -.95))])
    k.b("steel_d", (.1, 1.2, 1.6), (-3.68, .8, 0))
    k.spots("rust", (7.2, 1.6, D), (-.05, .75, 0), 8, 5, (.1, .3), faces=("z", "-z"), low=True)


@piece("Car_Body", (4.4, 2, 1.3), budget=1100)
def car_body(k, w, d, h):
    """Raw body shell from the line: no wheels, no glass, on two low trestles."""
    for x in (-1.4, 1.4):
        k.b("yel/steel_d", (.14, .3, 1.9), (x, 0, 0))
    k.px("plas/steel", [(-2.2, .32), (-1.75, .32), (-1.7, .55), (-1.4, .68), (-1.1, .55), (-1.05, .32), (1.0, .32), (1.05, .55), (1.35, .68), (1.65, .55),
                        (1.7, .32), (2.2, .34), (2.2, .72), (1.0, .84), (-1.5, .86), (-2.2, .8)], 1.9, (0, 0, 0), .025)
    k.b("slag", (2.3, .02, 1.6), (-.25, .87, 0))
    for z in (-1, 1):
        k.bars("steel", .08, [((1.0, .84, z * .86), (.35, 1.26, z * .72)), ((.35, 1.26, z * .72), (-1.0, 1.26, z * .72)), ((-1.0, 1.26, z * .72), (-1.55, .86, z * .86)),
                              ((-.3, .84, z * .88), (-.3, 1.26, z * .72))])
    k.b("plas/steel", (1.4, .05, 1.5), (-.33, 1.25, 0), .015)
    k.b("sheet", (.9, .3, 1.4), (-.9, .87, 0))
    k.poly("steel_d", [[(1.15, .845, -.7), (2.1, .755, -.7), (2.1, .755, .7), (1.15, .845, .7)]], "y")
    k.b("steel_d", (.05, .16, .5), (2.19, .45, 0))
    for z in (-.7, .7):
        k.c("slag", .13, .04, (2.2, .58, z), 8, ax="x")
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * .965
        k.poly("steel_d", [[(x, .36, z), (x + .025, .36, z), (x + .025, .82, z), (x, .82, z)] for x in (.85, -.3)], f)
    k.poly("chalk", [[(.0, .5, .97), (.4, .5, .97), (.4, .72, .97), (0, .72, .97)]], "z")
    k.spots("rust_l", (3.8, .45, 1.9), (0, .36, 0), 6, 4, (.1, .25), faces=("z", "-z", "x"))


@piece("Locomotive", (11, 3.2, 3.6), budget=1800)
def locomotive(k, w, d, h):
    """Old diesel shunter: long bonnet at +x, cab behind, nose stripes."""
    k.b("slag/steel_d", (w - .6, .4, 2.6), (0, .8, 0))
    for x in (-3.9, -2.7, 2.5, 3.7):
        for z in (-1, 1):
            k.wheel((x, .5, z * 1.0), .5, .2, "z", "steel_d", 9)
    for x in (-3.3, 3.1):
        for z in (-1, 1):
            k.b("steel_d", (2.2, .28, .14), (x, .42, z * 1.18), .02)
    k.b("steel_d/steel", (w - .4, .12, d), (0, 1.15, 0), .02)
    k.b("blue/corr", (6.4, 1.35, 1.9), (1.7, 1.27, 0), .1)
    k.b("yel", (6.42, .14, 1.94), (1.7, 1.62, 0))
    for i in range(6):
        for s, f in ((1, "z"), (-1, "-z")):
            x = -.9 + i * .95
            k.poly("steel_d", [[(x, y, s * .962), (x + .7, y, s * .962), (x + .7, y + .06, s * .962), (x, y + .06, s * .962)] for y in (1.95, 2.1, 2.25)], f)
    for x in (.2, 1.7):
        k.lathe("slag/steel/slag", [(0, 0), (.5, 0), (.5, .08), (.4, .08), (.4, .03), (0, .03)], (x, 2.62, 0), 10)
    k.c("steel_d/slag", .16, .6, (3.5, 2.6, .3), 7)
    k.b("steel_d", (.5, .2, .4), (4.2, 2.6, -.3))
    k.b("blue/corr", (2.7, 2.0, 2.7), (-3.2, 1.27, 0), .05)
    k.px("steel_d/steel", [(-1.55, 0), (1.55, 0), (1.3, .33), (-1.3, .33)], 3.0, (-3.2, 3.27, 0), .03)
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * 1.362
        k.poly("Glow_Lamp" if s > 0 else "steel_d", [[(-4.2, 2.35, z), (-3.4, 2.35, z), (-3.4, 3.05, z), (-4.2, 3.05, z)]], f)
        k.poly("steel_d", [[(-2.9, 2.35, z), (-2.2, 2.35, z), (-2.2, 3.05, z), (-2.9, 3.05, z)]], f)
    k.poly("steel_d", [[(-1.838, 2.7, z), (-1.838, 2.7, z + .7), (-1.838, 3.1, z + .7), (-1.838, 3.1, z)] for z in (-1.1, .4)], "x")
    k.poly("steel_d", [[(-4.562, 2.4, z), (-4.562, 2.4, z + .8), (-4.562, 3.05, z + .8), (-4.562, 3.05, z)] for z in (-1.0, .2)], "-x")
    for s, f in ((1, "x"), (-1, "-x")):
        x = s * (w / 2 - .3)
        k.b("yel/red", (.16, .7, 2.8), (x, .6, 0), .02)
        k.stripes(-1.35, 1.35, .64, 1.26, x + s * .092, .5, f)
        for z in (-.9, .9):
            k.c("steel_d", .1, .16, (x + s * .14, 1.0, z), 7, ax="x")
            k.c("steel/steel_d", .24, .08, (x + s * .26, 1.0, z), 9, ax="x")
    k.bars("yel", .05, [((-1.6, 2.15, z * 1.5), (5.1, 2.15, z * 1.5)) for z in (-1, 1)] + [((x, 1.25, z * 1.5), (x, 2.15, z * 1.5)) for z in (-1, 1) for x in (-1.6, .6, 2.8, 5.1)])
    for z in (-.55, .55):
        k.c("chalk", .15, .08, (4.94, 2.2, z), 8, ax="x")
    k.spots("rust", (6.4, 1.35, 1.9), (1.7, 1.27, 0), 9, 3, (.2, .5), faces=("z", "-z", "y"))
    k.spots("rust", (2.7, 2.0, 2.7), (-3.2, 1.27, 0), 5, 8, (.2, .4), faces=("z", "-z", "-x"), low=True)


@piece("Rail_Buffer", (2.4, 1, 1.2), budget=500)
def rail_buffer(k, w, d, h):
    k.b("conc_d/conc", (w, .22, d), (0, 0, 0), .03)
    for x in (-.75, .75):
        k.bars("rust", .14, [((x, .2, -.38), (x, 1.1, .1)), ((x, .2, .2), (x, 1.1, .2))])
        k.c("steel_d", .1, .2, (x, .85, .3), 7, ax="z")
        k.c("steel/steel_d", .2, .07, (x, .85, d / 2 - .06), 9, ax="z")
    k.b("red", (w - .02, .4, .16), (0, .8, .18), .02)
    k.stripes(-1.15, 1.15, .82, 1.18, .275, .6, mk="chalk")
    k.c("Glow_Lamp", .08, .02, (0, 1.19, .18), 7)
    k.spots("rust", (w, .4, .16), (0, .8, .18), 3, 2, faces=("z", "-z", "y"))


# ================================================================ control, power

def _cabinets(k, w, d, h, cols, seed, glow="Glow_Power"):
    n = len(cols)
    cw = w / n
    rng = random.Random(seed)
    k.b("steel_d", (w - .04, .1, d - .06), (0, 0, 0))
    for i, c in enumerate(cols):
        x = -w / 2 + cw * (i + .5)
        k.b(c, (cw - .03, h - .12, d - .06), (x, .1, 0), .015)
        z = d / 2 - .03
        kind = (i + seed) % 4
        if kind == 0:
            for q in (-1, 1):
                k.gauge((x + q * cw * .22, h * .8, z + .02), min(.13, cw * .16))
            k.b("steel_d", (cw * .7, .5, .04), (x, h * .34, z))
            k.b("red", (.07, .3, .1), (x, h * .42, z + .0))
        elif kind == 1:
            k.b("steel_d", (cw * .75, h * .5, .03), (x, h * .38, z))
            pts = []
            for a in range(3):
                for b in range(4):
                    if rng.random() < .6:
                        px, py = x - cw * .22 + a * cw * .22, h * .45 + b * h * .1
                        pts.append([(px - .03, py - .025, z + .03), (px + .03, py - .025, z + .03), (px + .03, py + .025, z + .03), (px - .03, py + .025, z + .03)])
            k.poly(glow, pts, "z")
        elif kind == 2:
            k.poly("steel_d", [[(x - cw * .34, y, z + .013), (x + cw * .34, y, z + .013), (x + cw * .34, y + .035, z + .013), (x - cw * .34, y + .035, z + .013)] for y in [h * .2 + q * .1 for q in range(6)]], "z")
            t = .16
            k.poly("yel", [[(x - t, h * .7, z + .013), (x + t, h * .7, z + .013), (x, h * .7 + t * 1.7, z + .013)]], "z")
            k.poly("slag", [[(x - .02, h * .7 + .05, z + .022), (x + .03, h * .7 + .05, z + .022), (x + .05, h * .7 + .17, z + .022), (x - .0, h * .7 + .17, z + .022)]], "z")
        else:
            k.poly("steel_d", [[(x - cw * .36, h * .12, z + .013), (x + cw * .36, h * .12, z + .013), (x + cw * .36, h * .9, z + .013), (x - cw * .36, h * .9, z + .013)]], "z")
            k.b("yel", (.05, .22, .06), (x + cw * .28, h * .48, z + .01))
    k.b("steel_d/steel", (w, .06, d), (0, h - .06, 0))
    for i in range(0, n, 2):
        x = -w / 2 + cw * (i + .5)
        k.poly("slag", [[(x - cw * .3, h + .012, z), (x + cw * .3, h + .012, z), (x + cw * .3, h + .012, z + .05), (x - cw * .3, h + .012, z + .05)] for z in (-.02, .07, .16, .25)], "y")
    k.spots("rust", (w, h, d), (0, 0, 0), n // 2, seed, (.12, .3), faces=("y",))


@piece("Relay_Cabinet", (4, 1, 2), budget=1100)
def relay_cabinet(k, w, d, h):
    H = h - .14
    k.b("steel_d", (w - .04, .1, d - .06), (0, 0, 0))
    k.b("grn/steel", (w, H - .1, d - .1), (0, .1, -.05), .02)
    for x in (-1, 1):                                                   # two open bays full of relays
        k.b("slag", (1.6, 1.45, .03), (x, .28, d / 2 - .11))
        for y in (.36, .72, 1.08, 1.44):
            for q in range(4):
                k.b(("chalk", "plas", "red", "plas")[(q + int(y * 10)) % 4], (.28, .22, .1), (x - .57 + q * .38, y, d / 2 - .06))
    k.poly("Glow_Power", [[(x - .57 + q * .38 - .04, y + .16, d / 2 + .002), (x - .57 + q * .38 + .04, y + .16, d / 2 + .002), (x - .57 + q * .38 + .04, y + .2, d / 2 + .002), (x - .57 + q * .38 - .04, y + .2, d / 2 + .002)]
                          for x, y, q in ((-1, .36, 1), (-1, 1.08, 3), (1, .72, 0), (1, 1.44, 2), (1, .36, 3))], "z")
    k.bars("slag", .05, [((-1.4, H, 0), (-1.4, h, 0)), ((-1.4, h - .04, 0), (1.5, h - .04, .1)), ((1.5, h - .04, .1), (1.5, H, .1)), ((-1.2, h - .04, -.2), (1.2, h - .04, -.25))])
    k.bars("red", .04, [((-.6, .6, .46), (0, .35, .47)), ((0, .35, .47), (.6, .7, .46))])
    k.spots("rust", (w, H - .1, d - .1), (0, .1, -.05), 6, 5, faces=("x", "-x", "-z", "y"))


@piece("Lever_Frame", (6, 1, 1.6), budget=1200)
def lever_frame(k, w, d, h):
    k.b("steel_d/steel", (w, .5, d * .8), (0, 0, -.1), .03)
    k.p("steel_d/steel", [(-.35, .5), (.35, .5), (.1, .78), (-.35, .78)], w - .2, (0, 0, 0))
    cols = ("red", "blue", "chalk", "yel", "red", "red", "blue", "chalk", "red", "blue", "yel", "red", "blue")
    for i, c in enumerate(cols):
        x = -w / 2 + .42 + i * (w - .84) / 12
        z = .36 if i in (3, 8, 9) else -.02
        k.bars(c, .07, [((x, .6, .0), (x, 1.36, z))])
        k.bars("steel", .05, [((x, 1.36, z), (x, 1.58, z + (.06 if z > 0 else 0)))])
        k.b("chalk", (.16, .1, .02), (x, .3, d * .3 + .005))
    k.b("sheet/earth", (w - .3, .05, .3), (0, 0, d / 2 - .15))
    k.b("steel_d", (w - .6, .05, .06), (0, 1.0, -.45))
    k.bars("steel_d", .06, [((x, .5, -.45), (x, 1.05, -.45)) for x in (-w / 2 + .3, 0, w / 2 - .3)])
    k.spots("rust", (w, .5, d * .8), (0, 0, -.1), 5, 2, faces=("z", "-z", "x"))


@piece("Switch_Panel_Row", (3.5, 1, 2), (8, .8, 2), (10, .8, 2), budget=1500)
def switch_panel_row(k, w, d, h):
    n = round(w / 1.15)
    cols = ["corr/steel", "blue/steel", "corr/steel", "steel/plas"]
    _cabinets(k, w, d, h, [cols[(i * 3 + n) % 4] for i in range(n)], n)
    k.spots("rust", (w, h - .1, d - .06), (0, .05, 0), 6, 3, faces=("-z", "x", "-x", "-z", "z"), low=True)
    k.bars("slag", .09, [((-w * .35, h - .02, -.1), (w * .3, h - .02, -.1))], d=.05)


@piece("Server_Rack_Row", (5, 1, 2), budget=1200)
def server_rack_row(k, w, d, h):
    n = 7
    cw = w / n
    rng = random.Random(6)
    for i in range(n):
        x = -w / 2 + cw * (i + .5)
        if i == 4:                                                      # gutted rack
            k.bars("steel_d", .05, [((x + a * (cw / 2 - .04), 0, z), (x + a * (cw / 2 - .04), h, z)) for a in (-1, 1) for z in (-d / 2 + .05, d / 2 - .05)])
            k.b("steel_d/steel", (cw - .04, .16, d * .8), (x, .5, 0))
            k.bars("red", .035, [((x, .66, .2), (x + .1, 1.2, .3)), ((x + .1, 1.2, .3), (x - .1, 1.6, .1)), ((x - .1, .66, .2), (x - .15, .1, .42))])
            continue
        k.b("slag/steel_d", (cw - .03, h - .03, d - .06), (x, 0, 0), .015)
        z = d / 2 - .03 + .013
        k.poly("steel_d", [[(x - cw * .4, y, z), (x + cw * .4, y, z), (x + cw * .4, y + .13, z), (x - cw * .4, y + .13, z)] for y in [.15 + q * .22 for q in range(8)]], "z")
        led = []
        for q in range(8):
            for a in range(3):
                if rng.random() < .5:
                    px = x + cw * .32 - a * .08
                    led.append([(px, .19 + q * .22, z + .01), (px + .05, .19 + q * .22, z + .01), (px + .05, .24 + q * .22, z + .01), (px, .24 + q * .22, z + .01)])
        k.poly("Glow_Power", led, "z")
        k.lathe("steel_d/steel_d/slag", [(0, 0), (.2, 0), (.2, .03), (0, .03)], (x, h - .03, 0), 8)
    k.bars("steel", .08, [((-w / 2, h - .06, -.35), (w / 2, h - .06, -.35))], d=.08)
    k.bars("blue", .04, [((-1.5, h - .04, .35), (.5, h - .04, .38)), ((.5, h - .04, .38), (.7, .7, .48))])


@piece("Control_Desk", (8, 1.3, 1.2), budget=1300)
def control_desk(k, w, d, h):
    prof = [(d / 2 - .25, 0), (d / 2 - .25, .62), (d / 2, .7), (d / 2, .78), (-.05, 1.0), (-.18, h), (-d / 2, h), (-d / 2, 0)]
    n = 4
    sw = w / n
    for i in range(n):
        k.p("corr/steel", prof, sw - .03, (-w / 2 + sw * (i + .5), 0, 0), .015)
    k.b("steel_d", (w - .1, .1, d - .4), (0, 0, -.08))
    # keys on the sloped top, screens on the back riser
    rng = random.Random(9)
    lights = {"Glow_Power": [], "Glow_Lamp": [], "steel_d": [], "red": []}
    sl = lambda z: .78 + (d / 2 - z) * .22 / (d / 2 + .05) + .014
    for i in range(n):
        x0 = -w / 2 + sw * (i + .5)
        for a in range(6):
            for b in range(3):
                x, z = x0 - .7 + a * .28, .1 + b * .16
                key = rng.choice(("Glow_Power", "steel_d", "steel_d", "red", "Glow_Lamp", "steel_d"))
                lights[key].append([(x, sl(z), z), (x + .16, sl(z), z), (x + .16, sl(z + .09), z + .09), (x, sl(z + .09), z + .09)])
        k.b("steel_d", (sw * .8, .16, .05), (x0, 1.02, -.12))
        k.poly("Glow_Power" if i % 2 else "blue", [[(x0 - .7, 1.05, -.088), (x0 + .7, 1.05, -.088), (x0 + .7, 1.16, -.088), (x0 - .7, 1.16, -.088)]], "z")
    for key, polys in lights.items():
        if polys:
            k.poly(key, polys, "y")
    k.bars("yel", .05, [((-w / 2 + .1, .74, d / 2 + .0), (w / 2 - .1, .74, d / 2 + .0))])
    k.papers((-1.2, h + .013, -.4), 3, .2, 3)
    k.handwheel((3.0, 1.0, .25), .16, "y", "red")
    k.spots("rust", (w, .9, d), (0, 0, 0), 5, 4, faces=("-z", "x", "-x"), low=True)


@piece("Turbine", (9, 4, 2.8), budget=3500)
def turbine(k, w, d, h):
    """Steam turbine set along x: stepped casing with a split flange, bolts, bearing blocks, steam pipes."""
    k.b("conc_d/conc", (w, .45, d), (0, 0, 0), .05)
    k.stripes(-w / 2 + .1, w / 2 - .1, .28, .43, d / 2 + .012, .4, mk="yel")
    cy = 1.35
    k.lathe("steel_d/blue/corr/blue/blue/steel_d/blue/corr/blue/steel_d",
            [(0, -3.3), (.75, -3.3), (.85, -2.3), (.95, -2.3), (.95, -2.15), (1.32, -.6), (1.42, -.6), (1.42, -.3), (1.32, -.3), (1.32, .9), (0, .9)], (0, cy, 0), 18, "x")
    k.b("steel_d/steel", (4.3, .16, 2.75), (-1.15, cy - .08, 0), .02)                       # split flange
    for i in range(9):
        for z in (-1, 1):
            k.c("steel", .07, .1, (-3.05 + i * .48, cy + .08, z * 1.28), 6)
    k.lathe("steel_d/yel/yel/steel_d", [(0, .9), (.45, .9), (.45, 1.7), (0, 1.7)], (0, cy, 0), 12, "x")     # coupling guard
    k.lathe("steel_d/corr/steel/corr/steel/corr/steel_d", [(0, 1.7), (1.1, 1.7), (1.1, 2.3), (1.18, 2.3), (1.18, 2.5), (1.1, 2.5), (1.1, 3.7), (0, 3.7)], (0, cy, 0), 16, "x")
    for i in range(5):
        a = math.radians(30 + i * 30)
        k.b("steel_d", (1.05, .06, .12), (3.1, cy + math.sin(a) * 1.13, math.cos(a) * 1.13), rot=(-math.degrees(a) + 90, 0, 0))
    for x, ww in ((-3.6, .5), (1.3, .5), (4.0, .5)):
        k.b("steel_d/steel", (ww, .9, 1.3), (x, .45, 0), .04, tp=.85)
    k.b("steel_d", (3.6, .8, 1.9), (-.9, .4, 0))
    k.b("steel_d", (1.9, .5, 1.8), (2.7, .4, 0))
    # steam pipes over the casing
    k.bars("plas", .36, [((-1.6, 2.2, 0), (-1.6, h - .18, 0)), ((-1.6, h - .18, .18), (-1.6, h - .18, -1.65)), ((-1.6, h, -1.65), (-1.6, .45, -1.65))])
    k.bars("steel_d", .46, [((-1.6, 2.3, 0), (-1.6, 2.38, 0)), ((-1.6, 1.4, -1.65), (-1.6, 1.48, -1.65))])
    k.bars("rust", .24, [((.4, 2.4, .5), (.4, 2.7, .5)), ((.4, 2.6, .5), (.4, 2.6, 1.65)), ((.4, 2.7, 1.65), (.4, .45, 1.65))])
    k.handwheel((.4, 1.55, 1.84), .26, "z")
    k.handwheel((-2.7, 2.42, .0), .24, "y")
    k.c("steel_d", .07, .35, (-2.7, 2.1, 0), 6)
    k.b("corr/steel", (.9, 1.3, .45), (3.2, .45, 1.65), .02)
    for q in (-.22, .22):
        k.gauge((3.2 + q, 1.45, 1.89), .13)
    k.poly("Glow_Power", [[(3.0, 1.05, 1.89), (3.4, 1.05, 1.89), (3.4, 1.17, 1.89), (3.0, 1.17, 1.89)]], "z")
    k.bars("yel", .06, [((x, .45, z * 1.9), (x, 1.3, z * 1.9)) for z in (-1,) for x in (-4.3, -3, 0, 1.5, 3, 4.3)] + [((-4.3, 1.3, -1.9), (-3, 1.3, -1.9)), ((0, 1.3, -1.9), (4.3, 1.3, -1.9))])
    k.spots("rust", (w, .45, d), (0, 0, 0), 10, 3, (.25, .6), faces=("z", "-z", "y", "x"))
    k.poly("rust", [[(-1.9 + i * .9, cy - .55 + .05 * i, 1.18 + .1 * (i > 0)), (-1.4 + i * .9, cy - .5, 1.2 + .1 * (i > 0)), (-1.5 + i * .9, cy - .1, 1.34)] for i in range(3)], "z")


@piece("Generator", (5, 4, 2.6), budget=1500)
def generator(k, w, d, h):
    k.b("conc_d/conc", (w, .3, d), (0, 0, 0), .04)
    k.b("steel_d", (4.4, .4, 2.6), (0, .3, 0), .03)
    k.b("yel/plas", (2.5, 1.5, 2.3), (-.75, .7, 0), .12)                    # engine hood
    for s, f in ((1, "z"), (-1, "-z")):
        k.poly("slag", [[(-1.7, y, s * 1.163), (.2, y, s * 1.163), (.2, y + .09, s * 1.163), (-1.7, y + .09, s * 1.163)] for y in [.95 + q * .19 for q in range(5)]], f)
    k.b("slag", (.1, 1.3, 1.9), (-2.05, .75, 0))
    k.lathe("steel_d/steel/steel_d", [(.2, 0), (.75, 0), (.75, .1), (.2, .1)], (-2.2, 1.4, 0), 12, "x", True)
    k.lathe("steel_d/blue/steel/blue/steel_d", [(0, .5), (.85, .5), (.85, 1.0), (.95, 1.0), (.95, 1.2), (.85, 1.2), (.85, 2.05), (0, 2.05)], (0, 1.5, 0), 14, "x")
    k.b("steel_d/steel", (1.0, .5, .9), (1.3, 2.05, 0), .03)
    k.c("slag", .13, .3, (-1.2, 2.15, .5), 8)
    k.c("rust/slag", .2, .3, (-1.2, h - .32, .5), 9)
    k.c("steel/steel_d", .28, 1.0, (-.4, 2.32, -.4), 9, ax="x")
    k.b("corr/steel", (.9, 1.5, .4), (1.7, .3, d / 2 - .25), .02)
    k.gauge((1.5, 1.5, d / 2 - .03), .13)
    k.poly("Glow_Power", [[(1.7, 1.4, d / 2 - .038), (2.0, 1.4, d / 2 - .038), (2.0, 1.6, d / 2 - .038), (1.7, 1.6, d / 2 - .038)]], "z")
    k.c("red/steel_d", .42, 1.3, (-1.4, .75, -d / 2 + .5), 10, ax="x")
    k.bars("slag", .1, [((1.7, .9, 1.5), (1.7, .4, 1.2)), ((2.3, 1.4, .3), (2.35, .35, .9)), ((2.35, .35, .9), (2.35, .35, 1.8))])
    k.poly("red", [[(1.1, 1.3, .84), (1.45, 1.3, .84), (1.28, 1.62, .84)]], "z")
    k.spots("rust", (2.5, 1.5, 2.3), (-.75, .7, 0), 6, 3, faces=("z", "-z", "y"), low=True)
    k.spots("slag", (w, .3, d), (0, 0, 0), 3, 8, (.3, .6), faces=("y",))


@piece("Pump_Block", (3, 2, 1.6), (4, 2.5, 1.6), budget=1100)
def pump_block(k, w, d, h):
    k.b("conc_d/conc", (w, .22, d), (0, 0, 0), .04)
    f = w / 3
    for i, z in enumerate((-d * .25, d * .25) if w > 3.5 else (0,)):
        k.b("steel_d", (w * .8, .16, .6), (0, .22, z))
        k.c("blue/steel_d", .38, 1.15 * f, (-w * .22, .78, z), 10, ax="x")              # motor with fins
        k.bars("steel_d", .05, [((-w * .4, .78 + math.sin(a) * .39, z + math.cos(a) * .39), (-w * .06, .78 + math.sin(a) * .39, z + math.cos(a) * .39)) for a in (.4, 1.0, 1.57, 2.1, 2.7)])
        k.b("steel_d", (.3, .18, .24), (-w * .2, 1.12, z))
        k.c("steel", .12, .4, (w * .06, .78, z), 7, ax="x")
        k.lathe("rust/red/rust_l/red/rust", [(0, -.2), (.5, -.2), (.56, 0), (.5, .2), (0, .2)], (w * .2, .78, z), 12, "x")
        k.bars("rust", .26, [((w * .2, .9, z), (w * .2, h - .12, z)), ((w * .2 - .13, h - .13, z), (w / 2 - .12, h - .13, z)), ((w / 2 - .13, h, z), (w / 2 - .13, .2, z))])
        k.bars("steel_d", .36, [((w * .2, 1.32, z), (w * .2, 1.39, z)), ((w / 2 - .18, .6, z), (w / 2 - .18, .67, z))])
    k.handwheel((w * .33, h - .03, 0) if w < 3.5 else (w * .3, 1.35, 0), .22, "y")
    if w > 3.5:
        k.bars("steel_d", .07, [((w * .3, .2, 0), (w * .3, 1.35, 0))])
        k.b("corr/steel", (.5, 1.1, .4), (-w / 2 + .35, .22, 0), .015)
    k.gauge((w * .2, .95, d * .25 + .24 if w > 3.5 else .24), .1)
    k.spots("rust", (w, .22, d), (0, 0, 0), 6, 3, (.15, .4), faces=("y", "z", "y", "-z"))


@piece("Fuse_Box", (1, .6, 1.6), budget=500)
def fuse_box(k, w, d, h):
    k.b("conc_d/conc", (w, .14, d), (0, 0, 0), .02)
    k.b("steel_d/steel", (.86, 1.25, .36), (0, .14, -.05), .02)
    k.b("slag", (.7, 1.0, .02), (0, .28, .13))
    k.b("yel/steel", (.04, 1.1, .4), (-.44, .22, .1), .0)                        # open door
    for r in range(3):
        for c in range(3):
            k.b("chalk" if (r + c) % 3 else "red", (.13, .17, .07), (-.2 + c * .2, .36 + r * .28, .15))
    k.b("red", (.1, .34, .1), (.42, .8, .16), .0)
    k.bars("steel_d", .05, [((.42, 1.1, .2), (.42, 1.1, .28))])
    k.poly("Glow_Power", [[(-.2, 1.19, .146), (.2, 1.19, .146), (.2, 1.25, .146), (-.2, 1.25, .146)]], "z")
    k.c("Glow_Heat", .06, .08, (0, h - .1, -.05), 7)
    k.c("steel_d", .08, .1, (0, 1.39, -.05), 7)
    k.bars("slag", .07, [((-.25, 1.38, -.1), (-.25, h, -.1)), ((.25, 1.38, -.1), (.25, h, -.1))])
    k.poly("yel", [[(-.462, .75, -.02), (-.462, .75, .24), (-.462, 1.0, .11)]], "-x")
    k.stripes(-w / 2 + .03, w / 2 - .03, .02, .12, d / 2 + .012, .2, mk="yel")
    k.spots("rust", (.86, 1.25, .36), (0, .14, -.05), 5, 2, (.08, .2), faces=("x", "-z", "y"), low=True)


# ================================================================ factory

@piece("Conveyor_Long", (12, 1.6, .5), (24, 1.6, .5), budget=1500, col=False)
def conveyor_long(k, w, d, h):
    """Walkable belt: 1 m ramp at both ends, moves toward +x (arrows). One solid Deck_ mesh carries the walk surface."""
    hx, t = w / 2, h - .03
    k.px("asph/slag", [(-hx, 0), (hx, 0), (hx - 1, t), (-hx + 1, t)], d - .26, (0, 0, 0)).name = "Deck_Belt"
    for s in (-1, 1):
        k.px("steel_d/yel", [(-hx, 0), (hx, 0), (hx - 1, h), (-hx + 1, h)], .13, (0, 0, s * (d / 2 - .065))).name = "Deck_Rail"
    n = int((w - 2) / 1.6)
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * (d / 2 + .012)
        k.poly("steel", [[(x + math.cos(a * 1.047) * .15, .25 + math.sin(a * 1.047) * .15, z) for a in range(6)] for x in [-hx + 1.4 + i * (w - 2.8) / n for i in range(n + 1)]], f)
        k.poly("rust", [[(x, .02, z), (x + .7, .02, z), (x + .5, .16, z), (x + .15, .12, z)] for x in [-hx + 2 + i * 3.7 for i in range(int((w - 4) / 3.7) + 1)]], f)
    y = t + .012
    q = d / 2 - .3
    arrows, x = [], -hx + 1.7
    while x < hx - 1.8:
        arrows += [[(x, y, -q * .8), (x + .16, y, -q * .8), (x + .62, y, 0), (x + .46, y, 0)], [(x, y, q * .8), (x + .16, y, q * .8), (x + .62, y, 0), (x + .46, y, 0)]]
        x += 2.0
    k.poly("yel", arrows, "y")
    k.poly("conc_d", [[(a, y - .002, -q - .15), (a + .04, y - .002, -q - .15), (a + .04, y - .002, q + .15), (a, y - .002, q + .15)] for a in [-hx + 1.3 + i * 2.0 for i in range(int((w - 2.4) / 2) + 1)]], "y")


@piece("Press_Big", (4, 4, 3.4), budget=1500)
def press_big(k, w, d, h):
    k.b("conc_d/conc", (w, .2, d), (0, 0, 0), .03)
    k.b("steel_d/steel", (3.2, .75, 2.6), (0, .2, 0), .05)
    for x in (-1, 1):
        k.b("grn/steel", (.75, 2.3, 2.4), (x * 1.35, .2, -.1), .05)
    k.b("grn/steel", (3.6, .85, 2.7), (0, h - .95, -.1), .08)
    k.b("steel/steel_d", (1.9, .35, 2.0), (0, 1.55, 0), .03)
    k.stripes(-.9, .95, 1.58, 1.87, 1.012, .3, mk="yel")
    for x in (-.55, .55):
        for z in (-.5, .5):
            k.c("steel", .13, .65, (x, 1.88, z), 7)
    k.b("rust/steel", (1.3, .12, 1.1), (0, .95, .2), ry=4)
    k.lathe("steel_d/red/steel_d", [(0, 0), (.62, 0), (.62, .2), (0, .2)], (-1.82, 2.6, -.1), 14, "x")          # flywheel
    k.c("steel_d", .2, .1, (-1.95, 2.6, -.1), 8, ax="x")
    k.b("blue/steel", (1.1, .14, .7), (.6, h - .14, -.6), .02)
    k.c("steel_d", .3, .1, (-.7, h - .1, .3), 9)
    k.stripes(-1.5, 1.5, h - .75, h - .5, 1.263, .5, mk="yel")
    k.b("yel/steel_d", (.4, 1.1, .3), (1.55, .2, 1.65), .02)
    k.c("red", .09, .06, (1.45, 1.3, 1.65), 7)
    k.c("grn_l", .07, .05, (1.65, 1.3, 1.65), 7)
    k.poly("yel", [[(-1.9, .212, 1.4), (1.2, .212, 1.4), (1.2, .212, 1.5), (-1.9, .212, 1.5)]], "y")
    k.spots("rust", (3.45, 2.6, 2.4), (0, .2, -.1), 8, 3, faces=("x", "-x", "-z"), low=True)
    k.spots("slag", (3.2, .95, 2.6), (0, 0, 0), 3, 4, faces=("y",))


@piece("Robot_Arm", (2, 2, 2.6), budget=1100)
def robot_arm(k, w, d, h):
    k.b("conc_d/steel_d", (w, .14, d), (0, 0, 0), .03)
    k.stripes(-w / 2 + .05, w / 2 - .05, .0, .13, d / 2 + .012, .26, mk="yel")
    k.lathe("steel_d/yel/steel_d/yel", [(0, 0), (.62, 0), (.52, .3), (.44, .3), (.44, .62), (0, .62)], (0, .14, -.35), 12)
    for x in (-1, 1):
        k.b("yel/plas", (.14, .7, .5), (x * .3, .72, -.35), .03)
    k.c("steel_d", .24, .82, (0, 1.2, -.35), 10, ax="x")
    a, b, c = (0, 1.2, -.35), (0, 2.32, -.62), (0, 1.72, .72)
    bev.seg("Arm", a, b, .36, .42, m("yel"), k.r, .04)
    k.c("steel_d", .27, .6, b, 10, ax="x")
    bev.seg("Arm", b, c, .28, .32, m("yel"), k.r, .04)
    k.c("steel_d", .18, .4, c, 8, ax="x")
    bev.seg("Arm", c, (0, 1.2, .8), .16, .16, m("steel"), k.r)
    k.b("steel_d", (.5, .1, .16), (0, 1.12, .8))
    for x in (-1, 1):
        bev.seg("Claw", (x * .22, 1.14, .8), (x * .12, .85, .82), .07, .12, m("rust"), k.r)
    k.bars("slag", .07, [((.22, .8, -.6), (.3, 1.6, -.85)), ((.3, 1.6, -.85), (.2, 2.5, -.75)), ((.2, 2.5, -.75), (.2, 2.3, .2)), ((.2, 2.3, .2), (.16, 1.8, .7))])
    k.b("blue/steel", (.3, .2, .3), (0, 2.42, -.75))
    k.poly("Glow_Heat", [[(-.05, 1.28, .985 - .1), (.05, 1.28, .885), (.05, 1.36, .885), (-.05, 1.36, .885)]], "z")
    k.spots("rust", (.9, .5, .9), (0, .14, -.35), 4, 3, (.08, .16), faces=("y",))
    k.spots("slag", (w, .14, d), (0, 0, 0), 3, 5, (.15, .35), faces=("y",))


@piece("Lathe", (4, 1.8, 1.5), budget=1200)
def lathe(k, w, d, h):
    k.b("steel_d", (w - .2, .14, 1.0), (0, 0, -.2))
    for x in (-1.45, 1.4):
        k.b("grn/steel", (.95, .62, .95), (x, .1, -.2), .03)
    k.b("steel/steel_d", (w - .4, .22, .75), (0, .68, -.2), .02)
    k.bars("steel", .08, [((-1, .93, z), (w / 2 - .25, .93, z)) for z in (-.42, .02)])
    k.b("grn/steel", (1.1, h - .72, 1.0), (-1.42, .72, -.2), .05)                      # head stock
    k.lathe("steel_d/steel/steel_d/steel", [(0, 0), (.32, 0), (.32, .18), (.12, .18), (.12, .22), (0, .22)], (-.86, 1.15, -.2), 12, "x")
    k.c("rust_l/steel", .11, 2.0, (.3, 1.15, -.2), 9, ax="x")
    k.b("grn/steel", (.5, .5, .5), (1.5, .9, -.2), .04)
    k.c("steel", .07, .4, (1.18, 1.15, -.2), 7, ax="x")
    k.handwheel((1.78, 1.15, -.2), .17, "x", "steel_d")
    k.b("steel_d/steel", (.6, .16, 1.0), (.3, .9, -.05), .02)
    k.b("steel_d", (.2, .16, .2), (.3, 1.06, .12))
    k.handwheel((.3, .78, .5), .16, "z")
    k.b("steel_d", (2.2, .08, .9), (.4, .14, -.2))
    for i, (x, z) in enumerate(((0, .0), (.4, -.3), (.8, .1), (.2, .2))):
        k.lathe("steel", [(.05, 0), (.1, 0), (.1, .03), (.05, .03)], (x, .22 + .0 * i, z), 5, "y", True)
    for i in range(3):
        k.c(("red", "chalk", "steel_d")[i], .045, .03, (-1.75 + i * .16, 1.3, .31), 6, ax="z")
    k.b("sheet/earth", (2.6, .08, .5), (.1, 0, d / 2 - .25), .01)
    k.b("steel_d", (.05, .5, .3), (-.9, .95, .25))
    k.b("corr/steel", (2.6, .5, .04), (.5, .62, -d / 2 + .02))                       # splash guard
    k.b("steel_d", (2.6, .05, .22), (.5, .62, -d / 2 + .12))
    k.b("slag", (.5, .02, .7), (-1.42, h - .015, -.2))
    k.spots("rust", (w - .4, .7, .95), (0, .1, -.2), 6, 6, (.1, .25), faces=("z", "-z", "x", "-x"), low=True)


@piece("Mill_Machine", (2.6, 2.6, 2.2), budget=1200)
def mill_machine(k, w, d, h):
    k.b("steel_d/steel", (1.7, .24, 2.3), (0, 0, -.12), .04)
    k.b("blue/steel", (1.05, h - .24, .95), (0, .24, -.8), .06)
    k.b("blue/steel", (.75, .5, 1.5), (0, h - .6, -.05), .05)                     # overarm
    k.c("steel_d/steel", .2, .5, (0, 1.25, .5), 9)
    k.c("steel", .07, .3, (0, 1.0, .5), 6)
    k.lathe("steel_d/steel", [(0, 0), (.16, 0), (.16, .07), (0, .07)], (0, .98, .5), 8)
    k.b("blue/steel_d", (.7, .5, .7), (0, .24, .35), .03)
    k.b("steel/plas", (w, .13, .62), (0, .76, .5), .02)
    k.poly("steel_d", [[(-w / 2 + .05, .904, z), (w / 2 - .05, .904, z), (w / 2 - .05, .904, z + .05), (-w / 2 + .05, .904, z + .05)] for z in (.32, .48, .64)], "y")
    k.b("rust_l/rust", (.5, .1, .3), (.35, .9, .5), ry=6)
    k.handwheel((-w / 2 + .06, .82, .5), .2, "x")
    k.handwheel((0, .55, .98), .2, "z")
    k.c("steel_d", .06, .3, (0, .55, .8), 6, ax="z")
    k.c("steel_d/steel", .26, .16, (0, h - .12, -.8), 9)
    k.b("corr/steel", (.42, .5, .2), (.72, 1.2, -.55), .015)
    k.poly("Glow_Power", [[(.6, 1.5, -.436), (.84, 1.5, -.436), (.84, 1.62, -.436), (.6, 1.62, -.436)]], "z")
    k.b("steel_d", (.05, .06, .4), (.72, 1.0, -.6))
    k.b("steel_d", (.6, .04, .45), (0, 0, d / 2 - .225))
    k.b("red/steel_d", (.5, .6, .5), (1.0, 0, -.9), .02)
    k.lathe("steel", [(.05, 0), (.11, 0), (.11, .03), (.05, .03)], (-.4, .89, .4), 5, "y", True)
    k.spots("rust", (1.05, h - .24, .95), (0, .24, -.8), 6, 3, faces=("x", "-x", "-z"), low=True)


@piece("Lab_Bench", (4, 1.2, 1.4), budget=1200)
def lab_bench(k, w, d, h):
    k.b("steel_d", (w - .1, .1, d - .2), (0, 0, 0))
    k.b("chalk/plas", (w - .06, .7, d - .16), (0, .1, 0), .02)
    k.b("steel_d/conc", (w, .07, d), (0, .8, 0), .015)
    for s, f in ((1, "z"), (-1, "-z")):
        k.poly("steel", [[(x, .14, s * .532), (x + .025, .14, s * .532), (x + .025, .76, s * .532), (x, .76, s * .532)] for x in (-1.2, -.4, .4, 1.2)], f)
    k.b("steel_d/steel", (w - .4, .04, .3), (0, 1.24, 0))
    k.bars("steel_d", .05, [((x, .85, 0), (x, 1.24, 0)) for x in (-1.7, 0, 1.7)])
    for i, (x, c) in enumerate(((-1.4, "grn_l"), (-1.15, "blue"), (-.9, "chalk"), (.5, "red"), (.75, "blue"))):
        k.c(c, .055, .13, (x, 1.27, 0), 6, r2=.03)
    k.lathe("Glow_Gas/Glow_Gas/corr/corr", [(0, 0), (.16, 0), (.12, .13), (.04, .22), (.04, .32), (0, .32)], (-1.1, .87, .32), 9)
    k.lathe("Glow_Gas/corr", [(0, 0), (.09, 0), (.05, .16), (0, .24)], (-.6, .87, .3), 7)
    k.b("steel_d", (.24, .05, .3), (1.2, .87, .3))
    k.bars("steel_d", .07, [((1.2, .9, .2), (1.2, 1.2, .2)), ((1.2, 1.2, .2), (1.2, 1.0, .42))])
    k.c("steel", .05, .16, (1.2, .98, .38), 6)
    k.monitor((.35, .87, -.32), 180, "Glow_Power", .5)
    k.papers((.2, .885, .3), 3, .2, 6)
    k.b("steel/slag", (.5, .02, .4), (1.65, .87, -.3))
    k.bars("steel", .04, [((1.65, .87, -.5), (1.65, 1.12, -.5)), ((1.65, 1.12, -.5), (1.65, 1.12, -.35))])
    k.poly("Glow_Gas", [[(-.95, .885, .3), (-.75, .885, .2), (-.6, .885, .38), (-.72, .885, .56), (-.92, .885, .5)]], "y")
    k.spots("grn_l", (w - .06, .7, d - .16), (0, .1, 0), 5, 3, faces=("z", "-z", "x"), low=True)


# ================================================================ social block

@piece("Sofa", (3, 1.4, .9), budget=600)
def sofa(k, w, d, h):
    k.b("brick_d", (w - .1, .2, d - .1), (0, .06, 0))
    for i in (-1, 0, 1):
        k.b("brick/red", (.8, .24, 1.0), (i * .82, .24, .16), .05)
        k.b("brick/red", (.8, .5, .3), (i * .82, .42, -.42), .06)
    for s in (-1, 1):
        k.b("brick_d/brick", (.28, .6, d - .06), (s * (w / 2 - .14), .06, 0), .06)
    k.b("brick_d/brick", (w - .1, h - .06, .2), (0, .06, -d / 2 + .1), .05)
    k.b("blue/corr", (1.0, .05, .95), (.75, .47, .15), ry=8)
    k.b("blue/corr", (.95, .3, .04), (.8, .15, d / 2 - .02))
    k.b("chalk/plas", (.46, .14, .32), (-.9, .5, .05), .05, ry=25)
    k.poly("chalk", [[(-.2, .492, .3), (.05, .492, .28), (.1, .492, .42), (-.12, .492, .5)]], "y")
    k.legs("slag", w - .2, d - .2, .08, .1)


@piece("Bunk_Bed", (2, 1, 1.8), budget=750)
def bunk_bed(k, w, d, h):
    k.legs("steel_d", w, d, h, .07)
    for y, c, dx in ((.32, "corr/blue", .25), (1.22, "grn/grn_l", .15)):
        k.bars("steel_d", .06, [((-w / 2, y, z), (w / 2, y, z)) for z in (-d / 2 + .04, d / 2 - .04)])
        k.b("plas/chalk", (w - .14, .13, d - .12), (0, y + .02, 0), .03)
        k.b(c, (1.2, .06, d - .06), (dx, y + .14, 0), .02)
        k.b("chalk", (.36, .09, .6), (-w / 2 + .3, y + .15, 0), .03, ry=6)
    k.bars("steel_d", .05, [((x, h - .1, -d / 2 + .04), (x, h - .1, d / 2 - .04)) for x in (-w / 2 + .035, w / 2 - .035)] + [((-.9, h - .1, -d / 2 + .04), (.9, h - .1, -d / 2 + .04))])
    k.bars("steel", .045, [((x, 0, d / 2 - .02), (x, 1.6, d / 2 - .02)) for x in (.5, .85)] + [((.5, y, d / 2 - .02), (.85, y, d / 2 - .02)) for y in (.35, .7, 1.0)])
    k.b("sheet/earth", (.5, .2, .4), (-.4, 0, .15), ry=8)
    k.b("steel_d", (.12, .1, .28), (.2, 0, .3), ry=-12)
    k.spots("blue", (1.0, .2, .6), (.2, 1.25, 0), 2, 3, faces=("y",))


@piece("Hose_Rack", (4, 1, 2), budget=1400)
def hose_rack(k, w, d, h):
    k.bars("red", .09, [((x, 0, z), (x, h, 0)) for x in (-w / 2 + .05, 0, w / 2 - .05) for z in (-d / 2 + .05, d / 2 - .05)])
    k.bars("red", .07, [((-w / 2 + .05, y, 0), (w / 2 - .05, y, 0)) for y in (h - .05, 1.15)])
    for y in (1.42, .55):
        for i, x in enumerate((-1.5, -1.0, -.5, .5, 1.0, 1.5)):
            if (i, y) == (4, 1.42):
                continue
            c = ("plas/chalk", "brick/red", "plas/chalk", "grn/grn_l")[(i + int(y * 10)) % 4].split("/")
            k.lathe("%s/%s/%s/slag" % (c[0], c[1], c[0]), [(.13, .09), (.4, .09), (.4, -.09), (.13, -.09)], (x, y, 0), 11, "x", True)
            k.c("yel", .06, .14, (x, y - .32, .3), 6, ax="z")
    k.b("steel_d/steel", (w - .3, .05, .7), (0, .06, 0))
    k.b("red", (.3, .3, .5), (1.0, 1.17, .05))


@piece("Foreman_Desk", (4, 1.6, 1.1), budget=1100)
def foreman_desk(k, w, d, h):
    """Heavy desk on two engine blocks with a steel plate, tariff ledger, brass horn."""
    for s in (-1, 1):
        k.b("steel_d/rust", (1.0, .62, 1.1), (s * 1.2, 0, 0), .05)
        for i in range(3):
            k.c("steel", .11, .1, (s * 1.2 - .3 + i * .3, .3, d / 2 - .25), 7, ax="z")
        k.b("steel_d", (1.15, .1, 1.25), (s * 1.2, 0, 0))
    k.b("rust/steel_d", (w, .14, d), (0, .62, 0), .03)
    k.b("brick_d/red", (2.4, .015, 1.0), (0, .76, -.1))
    for x in (-1, 1):
        for z in (-1, 1):
            for q in (0, .35):
                k.c("steel", .05, .03, (x * (w / 2 - .12 - q), .76, z * (d / 2 - .1)), 6)
    k.b("earth/chalk", (.7, .1, .5), (0, .775, -.2), ry=5)
    k.b("red", (.06, .012, .52), (.05, .877, -.2), ry=5)
    k.lathe("yel/yel/slag", [(.03, 0), (.05, .2), (.2, .33), (0, .25)], (1.35, .76 + .0, .1), 9)
    k.lathe("steel_d/yel", [(0, 0), (.14, 0), (.1, .1), (0, .1)], (1.35, .76, .1), 8)
    k.b("steel_d", (.4, .06, .24), (-1.2, .76, -.3))
    k.bars("steel_d", .05, [((-1.2, .8, -.3), (-1.2, 1.06, -.3)), ((-1.2, 1.06, -.3), (-.95, 1.07, -.1))])
    k.c("yel", .12, .07, (-.93, .99, -.08), 8, r2=.06)
    k.poly("Glow_Lamp", [[(-.93 + math.cos(a) * .1, .985, -.08 + math.sin(a) * .1) for a in (0, 1, 2, 3, 4, 5)]], "y")
    k.papers((-.7, .79, .3), 4, .3, 8)
    k.b("yel/chalk", (.4, .24, .26), (.7, .77, .35), .02, ry=-14)
    for i in range(4):
        k.c("yel", .05, .03 + .02 * i, (.35 + i * .1, .77, .5 - (i % 2) * .1), 6)
    k.b("chalk", (.8, .4, .04), (0, .2, d / 2 - .02))
    k.text("red", "TOLL", 0, .4, d / 2 + .012, .2, .12, .03)


@piece("Trophy_Shelf", (7, .8, 2.4), budget=1500)
def trophy_shelf(k, w, d, h):
    k.b("brick_d/earth", (w, .5, d), (0, 0, 0), .03)
    k.b("earth", (w - .1, h - .1, .08), (0, 0, -d / 2 + .05))
    for x in (-w / 2 + .06, -1.15, 1.15, w / 2 - .06):
        k.b("brick_d/earth", (.12, 1.7, d - .06), (x, 0, 0), .015)
    for y in (1.05, 1.68):
        k.b("brick_d/sheet", (w - .1, .06, d - .12), (0, y, 0))
    k.b("brick_d/sheet", (w, .1, .24), (0, h - .1, -d / 2 + .12), .02)
    # what the Foreman took: helmets, horn, bell, licence plate, engine piston, cup, skull-like mask
    for i, (x, c) in enumerate(((-3.0, "yel"), (-2.4, "chalk"), (-1.8, "red"))):
        k.lathe("%s/%s/%s" % (c, c, c), [(0, 0), (.24, 0), (.24, .03), (.17, .05), (.14, .17), (0, .21)], (x, 1.74, .02), 9)
    k.lathe("yel/rust_l/yel/yel", [(0, 0), (.26, 0), (.22, .1), (.15, .3), (.08, .4), (0, .42)], (0, .5, .05), 11)
    k.lathe("yel", [(0, 0), (.1, 0), (.04, .08), (.04, .16), (.14, .22), (.15, .4), (0, .36)], (-.6, 1.11, .05), 9)
    k.lathe("chalk", [(0, 0), (.09, 0), (.03, .08), (.12, .16), (.13, .3), (0, .28)], (-.2, 1.11, .05), 8)
    k.b("chalk", (.6, .22, .04), (.5, 1.11, .15))
    k.text("slag", "VAL", .5, 1.22, .185, .12, .09, .025)
    k.lathe("steel/steel_d/steel", [(0, 0), (.17, 0), (.17, .24), (0, .24)], (2.0, .5, .05), 9)
    k.bars("steel", .08, [((2.0, .74, .05), (2.15, 1.0, .1))])
    k.b("sheet/rust", (.5, .3, .4), (2.8, .5, .02), ry=10)
    k.lathe("steel/steel_d/steel/rust", [(.12, .03), (.3, .03), (.3, -.03), (.12, -.03)], (2.4, 1.98, 0), 12, "z", True)
    k.bars("steel", .06, [((1.4, 1.11, 0), (1.75, 1.58, -.1)), ((1.5, 1.11, .1), (2.0, 1.55, -.1))])
    k.b("steel_d/steel", (.5, .34, .3), (2.8, 1.11, 0), .02)
    k.b("steel_d", (.4, .36, .28), (-2.7, 1.11, 0), .04, tp=.8)
    k.poly("Glow_Heat", [[(-2.8, 1.3, .15), (-2.72, 1.3, .15), (-2.72, 1.35, .15), (-2.8, 1.35, .15)], [(-2.66, 1.3, .15), (-2.58, 1.3, .15), (-2.58, 1.35, .15), (-2.66, 1.35, .15)]], "z")
    k.tire((-1.9, .72, .05), .22, .16, "z")
    k.b("red/yel", (.35, .25, .3), (-2.8, .5, .05), ry=14)
    k.poly("Glow_Lamp", [[(x - .5, h - .075, -d / 2 + .255), (x + .5, h - .075, -d / 2 + .255), (x + .5, h - .03, -d / 2 + .255), (x - .5, h - .03, -d / 2 + .255)] for x in (-2.3, 0, 2.3)], "z")
    k.lathe("yel/rust_l/yel/yel", [(0, 0), (.28, 0), (.22, .1), (.16, .32), (.08, .42), (0, .44)], (0, 1.74, .08), 10)
    k.b("red/yel", (.5, .16, .36), (.9, 1.74, .1), .03, ry=16)
    k.b("steel_d/steel", (.5, .22, .3), (-.8, 1.74, .08), .04, ry=-12)
    k.spots("slag", (w, .5, d), (0, 0, 0), 4, 3, faces=("z", "x"))


# ================================================================ rolling mill, foundry

def _coil(k, x, z, ro, ln, hot=False, mk="steel", ax="z"):
    ri = ro * .42
    c = "Glow_Heat" if hot else mk
    k.lathe("%s/%s/%s/%s/%s/slag" % (mk, "steel_d" if not hot else c, mk, mk, "steel_d" if not hot else c),
            [(ri, ln / 2), (ro * .72, ln / 2), (ro * .97, ln / 2), (ro, 0), (ro * .97, -ln / 2), (ri, -ln / 2)], (x, ro, z), 14, ax, True)
    k.bars("yel" if not hot else "slag", .1, [((x + a * ro * 1.0, ro + b * ro * 1.0, z), (x + a2 * ro, ro + b2 * ro, z)) for a, b, a2, b2 in ((-.71, .71, 0, 1.0), (0, 1.0, .71, .71))], d=.02)


@piece("Coil_Row", (9.5, 2.5, 1.6), (10, 2.4, 1.6), budget=1500)
def coil_row(k, w, d, h):
    r = h / 2
    n = 5
    k.bars("earth", .16, [((-w / 2, .08, z), (w / 2, .08, z)) for z in (-.7, .7)])
    rng = random.Random(int(w * 2))
    for i in range(n):
        x = -w / 2 + r + i * (w - 2 * r) / (n - 1)
        _coil(k, x, rng.uniform(-.12, .12) if i else 0, r - .01, (d if i in (0, n - 1) else d * rng.uniform(.72, .95)), False, ("steel", "rust", "corr")[(i + n + int(w)) % 3])
        if i < n - 1:
            xm = x + (w - 2 * r) / (n - 1) / 2
            for z in (-.7, .7):
                k.px("sheet", [(-.22, .16), (.22, .16), (0, .42)], .16, (xm, 0, z))


@piece("Slab_Stack", (6, 3, 1.4), budget=700)
def slab_stack(k, w, d, h):
    rng = random.Random(5)
    for x in (-2.2, 0, 2.2):
        k.b("earth", (.2, .14, d * .94), (x, 0, 0))
    y = .14
    cols = ("rust/sheet", "steel_d/rust", "sheet/rust", "steel_d/steel", "rust/sheet")
    t = (h - .14 - 3 * .05) / 4
    for i in range(4):
        full = i in (0, 2)
        ww = w if full else w * rng.uniform(.88, .96)
        k.b(cols[i], (ww, t, (d if i == 0 else d * .9) if i != 3 else d * .5), (0 if full else rng.uniform(-.1, .1), y, 0 if i != 3 else -.5), .035, ry=0 if full else rng.uniform(-2, 2))
        y += t
        if i < 3:
            for x in (-1.8, 1.8):
                k.b("earth", (.14, .05, d * .8), (x, y, 0))
            y += .05
    k.text("chalk", "TI  N", -1.2, .14 + t * .5, d / 2 + .014, t * .6, .16, .035)
    k.spots("rust_l", (w * .9, h, d * .45), (0, 0, -.5), 4, 2, (.25, .6), faces=("y",))
    k.spots("slag", (w * .9, h - t - .05, d * .3), (0, 0, .85), 5, 6, (.2, .5), faces=("y",))
    k.bars("steel_d", .04, [((x, h + .01, -d * .24 - .5), (x, h + .01, d * .24 - .5)) for x in (-1.6, 1.6)], d=.02)


@piece("Roller_Line", (30, 3, .9), budget=1900)
def roller_line(k, w, d, h):
    for z in (-1, 1):
        k.b("steel_d/steel", (w, .5, .3), (0, .3, z * (d / 2 - .2)), .02)
        for i in range(8):
            k.b("conc_d/conc", (.5, .32, .4), (-w / 2 + .6 + i * (w - 1.2) / 7, 0, z * (d / 2 - .2)))
        k.b("yel", (w, .08, .08), (0, h - .1, z * (d / 2 - .1)))
    n = 25
    for i in range(n):
        k.c(("steel/steel_d", "rust/steel_d")[i % 4 == 3], .2, d - .66, (-w / 2 + .6 + i * (w - 1.2) / (n - 1), .66, 0), 7, ax="z")
    k.b("Glow_Heat", (5.0, .04, 1.4), (5.5, h - .045, .05), ry=1)
    k.poly("Glow_Core", [[(3.5, h + .01, -.3), (7.4, h + .01, -.35), (7.6, h + .01, .4), (3.3, h + .01, .35)]], "y")
    k.b("steel_d/slag", (3.6, .04, 1.5), (-7, h - .045, -.1), ry=-2)
    k.b("corr/steel", (.8, .4, .34), (-w / 2 + 1.2, .3, d / 2 - .17))
    k.spots("rust", (w, .5, d), (0, .3, 0), 14, 3, (.3, .8), faces=("z", "-z"))


@piece("Roll_Stand", (4, 2.3, 3), budget=1200)
def roll_stand(k, w, d, h):
    """Mill housing: two window frames across x with the rolls between."""
    k.b("conc_d/conc", (w, .2, d), (0, 0, 0), .03)
    for x in (-1, 1):
        for z in (-1, 1):
            k.b("corr/steel", (.6, 2.3, .55), (x * 1.0, .2, z * .72), .04)
        k.b("corr/steel", (.6, .5, 2.0), (x * 1.0, h - .62, 0), .06)
        k.b("corr/steel", (.6, .35, 1.0), (x * 1.0, .2, 0))
        k.c("steel/rust", .16, .5, (x * 1.0, h - .5, 0), 8)
        k.handwheel((x * 1.0, h - .03, 0), .3, "y", "yel")
    for y, r, c in ((.85, .3, "steel/steel_d"), (1.45, .28, "steel/steel_d"), (2.05, .3, "rust/steel_d")):
        k.c(c, r, 1.45, (0, y, 0), 10, ax="x")
        k.c("steel_d", .15, 3.0, (.2, y, 0), 7, ax="x")
    k.b("steel_d/steel", (.6, 1.8, .9), (w / 2 - .3, .2, 0), .04)
    k.bars("steel_d", .1, [((-1, h - .1, -.8), (1, h - .1, -.8))])
    k.poly("Glow_Heat", [[(-.6, 1.17, .22), (.6, 1.17, .22), (.6, 1.13, .3), (-.6, 1.13, .3)]], "z")
    for x in (-1, 1):
        k.stripes(x - .28, x + .32, .4, .9, 1.01, .28, mk="yel")
    k.spots("rust", (2.6, 2.6, 2.0), (0, .2, 0), 7, 5, (.15, .4), faces=("x", "-x"))
    k.bars("slag", .08, [((-1.6, .2, .9), (-1.4, 1.2, .8)), ((-1.4, 1.2, .8), (-1.3, 2.4, .5))])


def _bricks(k, w, h, d, pos, seed, n=16, mk="brick_d"):
    """A few darker bricks on the walls instead of a full pattern."""
    rng = random.Random(seed)
    for f, s in (("z", 1), ("-z", -1)):
        polys = []
        for _ in range(n):
            x, y = rng.uniform(-w / 2 + .3, w / 2 - .3), round(rng.uniform(.1, h - .25) / .16) * .16
            z = s * (d / 2 + .012)
            polys.append([(pos[0] + x - .15, pos[1] + y, pos[2] + z), (pos[0] + x + .15, pos[1] + y, pos[2] + z), (pos[0] + x + .15, pos[1] + y + .12, pos[2] + z), (pos[0] + x - .15, pos[1] + y + .12, pos[2] + z)])
        k.poly(mk, polys, f)


@piece("Reheat_Furnace", (10, 4.5, 3.2), budget=1500)
def reheat_furnace(k, w, d, h):
    k.b("conc_d/conc", (w, .3, d), (0, 0, 0), .04)
    k.b("brick/brick_d", (w - .4, 1.7, d - .5), (0, .3, 0), .05)
    _bricks(k, w - .4, 1.7, d - .5, (0, .3, 0), 3, 22)
    # arched back
    pr = [(math.cos(math.radians(a)) * (d / 2 - .25), 2.0 + math.sin(math.radians(a)) * .75) for a in (0, 30, 60, 90, 120, 150, 180)]
    k.p("brick/brick_d", pr, w - .5, (0, 0, 0))
    for i in range(6):
        x = -w / 2 + .5 + i * (w - 1.0) / 5
        for z in (-1, 1):
            k.b("steel_d/steel", (.2, 1.9, .2), (x, .2, z * (d / 2 - .16)))
        k.bars("steel_d", .14, [((x, 2.05, -d / 2 + .16), (x, 2.8, -.5)), ((x, 2.8, -.5), (x, 2.8, .5)), ((x, 2.8, .5), (x, 2.05, d / 2 - .16))])
    for i in range(5):                                                       # doors with glowing slots
        x = -w / 2 + 1.4 + i * 1.8
        k.b("steel_d/rust", (1.1, 1.0, .12), (x, .6, d / 2 - .22), .02)
        z = d / 2 - .147
        k.poly("Glow_Heat", [[(x - .42, .75, z), (x + .42, .75, z), (x + .42, .93, z), (x - .42, .93, z)]], "z")
        k.poly("Glow_Core", [[(x - .3, .8, z + .012), (x + .3, .8, z + .012), (x + .3, .87, z + .012), (x - .3, .87, z + .012)]], "z")
        k.b("steel", (.5, .06, .08), (x, 1.35, d / 2 - .13))
    k.c("sheet/slag", .4, .6, (-3.2, h - .6, -.4), 10)
    k.c("steel_d", .46, .1, (-3.2, h - .35, -.4), 10)
    k.bars("rust", .3, [((-1.5, 2.95, -.6), (4.0, 2.95, -.6)), ((4.0, 3.1, -.6), (4.0, 2.2, -1.6))])
    for x in (-.9, .9, 2.7):
        k.bars("rust", .16, [((x, 2.9, -.6), (x, 2.75, .6))])
        k.handwheel((x, 3.0, .3), .2, "y")
        k.bars("steel_d", .05, [((x, 2.75, .3), (x, 3.0, .3))])
    k.poly("Glow_Heat", [[(w / 2 - .188, .7, -1.0), (w / 2 - .188, .7, 1.0), (w / 2 - .188, 1.2, 1.0), (w / 2 - .188, 1.2, -1.0)]], "x")
    k.b("steel_d", (.1, .25, 2.4), (w / 2 - .17, 1.22, 0))
    k.spots("slag", (w - .4, 1.7, d - .5), (0, .3, 0), 8, 6, (.3, .8), faces=("-z", "z", "-x"))


@piece("Crane_Cab", (3, 3, 2.4), budget=1100)
def crane_cab(k, w, d, h):
    k.b("steel_d/steel", (w, .2, d), (0, 0, 0), .03)
    k.b("yel/plas", (w - .3, .8, d - .3), (0, .2, 0), .04)
    for x in (-1, 1):
        for z in (-1, 1):
            k.b("yel", (.14, 1.1, .14), (x * (w / 2 - .22), .95, z * (d / 2 - .22)))
    k.b("slag", (w - .6, 1.0, d - .6), (0, 1.0, 0))
    g = (w - .6) / 2 + .015
    for f, sx in (("z", 1), ("-z", -1)):
        k.poly("blue", [[(a, 1.04, sx * g), (a + 1.1, 1.04, sx * g), (a + 1.1, 1.98, sx * g), (a, 1.98, sx * g)] for a in (-1.15, .05)], f)
    for f, sx in (("x", 1), ("-x", -1)):
        k.poly("Glow_Lamp" if sx > 0 else "blue", [[(sx * g, 1.04, a), (sx * g, 1.04, a + 1.1), (sx * g, 1.98, a + 1.1), (sx * g, 1.98, a)] for a in (-1.15, .05)], f)
    k.poly("corr", [[(-1.0, 1.04, g + .012), (-.8, 1.04, g + .012), (-.35, 1.98, g + .012), (-.55, 1.98, g + .012)]], "z")
    k.b("yel/plas", (w - .1, .16, d - .1), (0, 2.0, 0), .04)
    k.b("steel_d/steel", (1.0, .22, .8), (-.5, h - .24, -.4), .02)
    k.c("steel_d/slag", .2, .22, (.8, h - .22, .6), 8)
    k.stripes(-1.3, 1.3, .25, .5, (d - .3) / 2 + .012, .4)
    k.stripes(-1.3, 1.3, .25, .5, -(d - .3) / 2 - .012, .4, face="-z")
    k.bars("steel", .05, [((w / 2 - .02, .2, z), (w / 2 - .02, 1.2, z)) for z in (-1.3, -.7)] + [((w / 2 - .02, 1.2, -1.3), (w / 2 - .02, 1.2, -.7))])
    for z in (-.8, .8):
        k.c("Glow_Lamp", .13, .08, (z, .75, d / 2 - .1), 8, ax="z")
    k.spots("rust", (w - .3, .8, d - .3), (0, .2, 0), 7, 4, faces=("z", "-z", "x", "-x"), low=True)
    k.spots("rust", (w - .1, .16, d - .1), (0, 2.0, 0), 3, 9, (.2, .5), faces=("y",))


def _heap(k, w, d, h, seed, mk, y0=0.0):
    """Lumpy cone heap with a clean footprint."""
    rng = random.Random(seed)
    bm = bmesh.new()
    n, rings = 14, [(1, 0), (.8, .28), (.5, .66), (.22, .93)]
    rs = []
    for q, (f, t) in enumerate(rings):
        ring = []
        for i in range(n):
            a = 2 * math.pi * i / n
            j = rng.uniform(.86, 1.05) if q else 1.0
            ca, sa = math.cos(a), math.sin(a)
            sq = 1 / max(abs(ca), abs(sa)) if q == 0 else 1.0
            sq = min(sq, 1.12)
            ring.append(bm.verts.new((ca * w / 2 * f * j * sq if q else max(-w / 2, min(w / 2, ca * w / 2 * sq)),
                                      sa * d / 2 * f * j if q else max(-d / 2, min(d / 2, sa * d / 2 * sq)), y0 + h * t * (rng.uniform(.88, 1.06) if q else 1))))
        rs.append(ring)
    tip = bm.verts.new((rng.uniform(-.1, .1), rng.uniform(-.1, .1), y0 + h))
    for q in range(3):
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new([rs[q][i], rs[q][j], rs[q + 1][j]])
            bm.faces.new([rs[q][i], rs[q + 1][j], rs[q + 1][i]])
    for i in range(n):
        bm.faces.new([rs[3][i], rs[3][(i + 1) % n], tip])
    bm.faces.new(list(reversed(rs[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    t2 = random.Random(seed + 1)
    return bev._obj("Heap", bm, ms(mk), (0, 0, 0), (0, 0, 0), k.r, lambda f: t2.choice((0, 0, 1, 1, 2)) if f.normal.y > .2 else 0)


@piece("Sand_Bin", (5, 3.4, 2.4), budget=1200)
def sand_bin(k, w, d, h):
    t = .16
    for z in (-1, 1):
        n = 3 if z > 0 else 6
        for i in range(n):
            k.b(("sheet/rust", "earth/sheet")[i % 2], (w - .1, .34, t), (0, .02 + i * .36, z * (d / 2 - .16)), .02)
    for x in (-1, 1):
        for i in range(5):
            k.b(("earth/sheet", "sheet/rust")[i % 2], (t, .34, d - .3), (x * (w / 2 - .16), .02 + i * .36, 0), .02)
    k.bars("steel_d", .16, [((x, 0, z), (x, hh, z)) for x in (-w / 2 + .08, 0, w / 2 - .08) for z, hh in ((-d / 2 + .08, h), (d / 2 - .08, 1.3))])
    k.bars("steel_d", .12, [((-w / 2, h - .06, -d / 2 + .08), (w / 2, h - .06, -d / 2 + .08))])
    _heap(k, w - .5, d - .5, 1.95, 4, "grn_l/plas/chalk", 0)
    g = k.at(.9, .95, .85, 20)
    g.bars("sheet", .05, [((0, .1, .1), (.25, 1.0, .1))])
    g.b("steel/steel_d", (.3, .34, .05), (-.05, -.18, .1), rot=(0, 0, -14))
    k.b("yel", (.7, .3, .04), (-1.4, .5, d / 2 - .06))


@piece("Ore_Hopper", (6, 4.5, 3.4), budget=1300)
def ore_hopper(k, w, d, h):
    for x in (-1, 0, 1):
        for z in (-1, 1):
            k.b("steel_d/steel", (.26, 1.9, .26), (x * (w / 2 - .2), 0, z * (d / 2 - .2)))
            k.b("conc_d/conc", (.5, .14, .5), (x * (w / 2 - .25), 0, z * (d / 2 - .25)))
    k.bars("steel_d", .12, [((a * (w / 2 - .2), .2, z * (d / 2 - .2)), (0, 1.7, z * (d / 2 - .2))) for a in (-1, 1) for z in (-1, 1)])
    # funnel: inverted pyramid, open top full of ore
    k.b("rust/slag", (w - .2, .85, d - .2), (0, 1.9, 0), 0)
    bm = bmesh.new()
    tw, td, bw_, bd, y0, y1 = (w - .3) / 2, (d - .3) / 2, .6, .5, .75, 1.95
    a = [bm.verts.new((sx * bw_, sz * bd, y0)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    b = [bm.verts.new((sx * tw, sz * td, y1)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bm.faces.new(a), bm.faces.new(b)
    for i in range(4):
        bm.faces.new([a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bev._obj("Funnel", bm, ms("sheet"), (0, 0, 0), (0, 0, 0), k.r)
    k.b("steel_d", (1.3, .2, 1.1), (0, .6, 0))
    for z in (-1, 1):
        k.b("steel_d/yel", (w, .18, .16), (0, h - .28, z * (d / 2 - .08)), .02)
        k.b("sheet", (w - .1, .1, .1), (0, 1.95, z * (d / 2 - .07)))
    for x in (-1, 1):
        k.b("steel_d/yel", (.16, .18, d - .3), (x * (w / 2 - .08), h - .28, 0), .02)
    for i in range(5):
        for z in (-1, 1):
            k.b("sheet/rust", (.12, 1.2, .1), (-w / 2 + .6 + i * 1.2, 1.95, z * (d / 2 - .06)))
    _heap(k, w - .3, d - .3, .75, 9, "brick_d/sheet/rust", h - .8)
    k.b("yel", (.5, .1, .1), (.9, .7, .5))
    k.bars("yel", .07, [((1.15, .75, .5), (1.5, 1.2, .9))])
    _heap(k, 2.0, 1.6, .5, 3, "brick_d/sheet/rust", 0)
    k.spots("rust_l", (w - .1, 1.2, d - .1), (0, 1.9, 0), 8, 3, (.2, .5), faces=("z", "-z", "x", "-x"))


@piece("Ore_Pile_S", (4, 3.3, 1.8), budget=500)
def ore_pile_s(k, w, d, h):
    _heap(k, w, d, h, 7, "brick_d/sheet/rust")
    rng = random.Random(3)
    for i in range(9):
        a = rng.uniform(0, 6.28)
        q = rng.uniform(.55, .85)
        k.blob("brick_d/sheet/rust", (.18, .15, .18), (math.cos(a) * w / 2 * q, .12 + (1 - q) * h * .8, math.sin(a) * d / 2 * q), i, .2, 1)
    k.b("slag/brick_d", (.5, .24, .4), (.5, 1.15, .3), rot=(20, 30, 14))


@piece("Car_Press", (7, 5.5, 4.4), budget=1500)
def car_press(k, w, d, h):
    """Baler: deep trough with a squashed car, four pillars, crown with rams; plate rails open toward +z."""
    k.b("conc_d/conc", (w, .25, d), (0, 0, 0), .04)
    for x in (-1, 1):
        k.b("sheet/rust", (.5, 1.5, d - .5), (x * (w / 2 - .4), .25, -.1), .04)
        for z in (-1, 1):
            k.b("steel_d/steel", (.7, 3.2, .7), (x * (w / 2 - .4), .25, z * (d / 2 - .55) - .05), .05)
    k.b("sheet/rust", (w - .8, 1.5, .4), (0, .25, -d / 2 + .4), .04)
    k.b("yel/steel_d", (w, .95, d - .5), (0, h - 1.15, -.1), .1)
    k.stripes(-w / 2 + .2, w / 2 - .2, h - 1.0, h - .55, d / 2 - .33, .8)
    k.stripes(-w / 2 + .2, w / 2 - .2, h - 1.0, h - .55, -d / 2 + .13, .8, face="-z")
    for x in (-1.6, 1.6):
        for z in (-1.1, .9):
            k.c("steel_d/steel", .42, .3, (x, h - .3, z), 10)
        k.c("steel", .28, 1.2, (x, 2.1, -.1), 9)
    k.b("steel_d/steel", (w - 1.6, .35, d - 2.0), (0, 1.8, -.3), .04)
    k.b("steel_d", (1.6, .2, 1.4), (0, h - .22, -.1), .02)
    k.bars("rust", .16, [((-1.6, h - .1, -.6), (0, h - .1, -.6)), ((0, h - .1, -.6), (1.6, h - .1, .5)), ((2.6, h - .3, -2.2), (2.6, .3, -2.62))])
    k.b("blue/steel", (3.4, .5, 1.7), (-.2, .25, .1), .08, ry=6, tp=.9)
    k.b("steel_d/blue", (1.8, .3, 1.5), (-.3, .75, .1), .06, ry=6, tp=.75)
    k.wheel((1.2, .45, 1.1), .3, .2, "z", "steel", 8)
    k.poly("Glow_Heat", [[(s * (w / 2 - .4) - .12, 2.2, d / 2 - .238), (s * (w / 2 - .4) + .12, 2.2, d / 2 - .238), (s * (w / 2 - .4) + .12, 2.44, d / 2 - .238), (s * (w / 2 - .4) - .12, 2.44, d / 2 - .238)] for s in (-1, 1)], "z")
    k.spots("rust", (w, .95, d - .5), (0, h - 1.15, -.1), 9, 3, (.3, .8), faces=("z", "y", "-z", "x", "-x"))


@piece("Press_Plate", (6.6, 2.3, .6), budget=500, col=False)
def press_plate(k, w, d, h):
    k.b("steel/steel_d", (w, .26, d), (0, 0, 0), .05)
    for x in (-2.2, 0, 2.2):
        k.b("steel_d/steel", (.3, .3, d - .3), (x, .24, 0), .03)
    k.b("steel_d/steel", (w - .4, .22, .3), (0, .24, 0))
    for x in (-1.1, 1.1):
        k.c("steel_d/steel", .3, h - .24, (x, .24, 0), 9)
    k.stripes(-w / 2 + .05, w / 2 - .05, .07, .19, d / 2 + .012, .4, mk="yel")
    k.stripes(-w / 2 + .05, w / 2 - .05, .07, .19, -d / 2 - .012, .4, face="-z", mk="yel")
    k.spots("rust", (w, .26, d), (0, 0, 0), 8, 3, (.2, .5), faces=("y",))


@piece("Tool_Rack", (6, 1, 2), budget=1200)
def tool_rack(k, w, d, h):
    k.b("steel_d", (w, .1, d), (0, 0, 0))
    k.b("grn/steel", (w - .1, h - .12, .1), (0, .1, 0), .015)
    for x in (-w / 2 + .06, w / 2 - .06):
        k.p("steel_d", [(-d / 2, .1), (d / 2, .1), (.08, h), (-.08, h)], .1, (x, 0, 0))
    k.b("steel_d/steel", (w - .2, .06, d - .1), (0, .62, 0))
    for s in (1, -1):
        z = s * .1
        f = "z" if s > 0 else "-z"
        k.bars("chalk", .05, [((-2.4, 1.0, z), (-2.4, 1.7, z)), ((-2.1, 1.0, z), (-2.1, 1.6, z))], d=.03)
        k.bars("sheet", .06, [((-1.5, .9, z), (-1.5, 1.7, z)), ((.1, .85, z), (.5, 1.75, z))], d=.04)
        k.b("steel_d", (.36, .14, .1), (-1.5, 1.66, z))
        k.lathe("steel/rust", [(.1, .02), (.26, .02), (.26, -.02), (.1, -.02)], (-.6, 1.4, z + s * .02), 11, "z", True)
        k.bars("red", .06, [((1.0, .95, z), (1.0, 1.65, z)), ((1.0, 1.62, z), (1.28, 1.62, z)), ((1.28, 1.62, z), (1.28, 1.5, z))], d=.05)
        k.poly("steel_d", [[(1.7, 1.0, s * .064), (2.0, 1.0, s * .064), (1.95, 1.7, s * .064), (1.75, 1.7, s * .064)]], f)       # empty outline
        k.bars("yel", .05, [((2.4, .9, z), (2.4, 1.7, z)), ((2.2, 1.7, z), (2.6, 1.7, z))], d=.04)
    k.b("red/steel_d", (.8, .34, .5), (-2.2, .1, .15), .02)
    k.b("blue/steel_d", (.6, .28, .4), (-1.0, .68, .22), .02, ry=8)
    k.c("steel/rust", .1, 1.6, (1.2, .25, .2), 7, ax="x")
    k.c("rust/steel_d", .08, 1.4, (1.4, .22, -.1), 7, ax="x")
    k.box_small((.8, .68, -.2), (.6, .3, .35), 5)
    k.spots("rust", (w - .1, h - .1, .1), (0, .1, 0), 6, 4, (.1, .25), faces=("z", "-z"))


@piece("Blast_Furnace", (9, 8.5, 7.5), budget=3500)
def blast_furnace(k, w, d, h):
    k.b("conc_d/conc", (w, .5, d), (0, 0, 0), .06)
    k.b("brick_d/conc_d", (w - 1.2, .5, d - 1.2), (0, .5, 0), .05)
    k.lathe("brick_d/brick/rust/sheet/rust/steel_d/rust/sheet/steel_d/rust/steel_d/slag",
            [(0, 1), (2.9, 1), (2.9, 2.4), (3.05, 2.4), (3.05, 2.65), (2.95, 2.65), (3.1, 3.6), (2.5, 5.3), (2.62, 5.3), (2.62, 5.55), (2.3, 5.55), (1.6, 6.7), (0, 6.7)], (0, 0, 0), 18)
    # ribs
    for i in range(9):
        a = 2 * math.pi * (i + .5) / 9
        c, s = math.cos(a), math.sin(a)
        k.bars("steel_d", .16, [((c * 3.05, 2.65, s * 3.05), (c * 3.18, 3.6, s * 3.18)), ((c * 3.18, 3.6, s * 3.18), (c * 2.6, 5.3, s * 2.6))])
    # hot blast ring and tuyeres
    ring = 3.7
    k.lathe("steel/steel_d/steel/steel_d", [(ring - .26, 2.75), (ring + .26, 2.75), (ring + .26, 3.2), (ring - .26, 3.2)], (0, 0, 0), 18, "y", True)
    for i in range(10):
        a = 2 * math.pi * i / 10 + .3
        c, s = math.cos(a), math.sin(a)
        k.bars("rust", .24, [((c * ring, 2.8, s * ring), (c * ring, 1.9, s * ring)), ((c * ring, 1.9, s * ring), (c * 2.85, 1.7, s * 2.85))])
    # taphole at +z
    k.b("brick_d/steel_d", (1.9, 1.5, 1.0), (0, 1.0, 2.7), .06)
    k.poly("Glow_Heat", [[(math.cos(q * math.pi / 5) * .5, 1.35 + math.sin(q * math.pi / 5) * .6, 3.215) for q in range(6)]], "z")
    k.poly("Glow_Core", [[(math.cos(q * math.pi / 5) * .28, 1.38 + math.sin(q * math.pi / 5) * .34, 3.23) for q in range(6)]], "z")
    k.b("steel_d", (1.5, .3, 1.1), (0, .85, d / 2 - .85), 0)
    k.b("Glow_Heat", (.8, .04, 1.3), (0, 1.14, d / 2 - .85))
    # glowing cracks in the brick belt
    k.poly("Glow_Heat", [[(sx * 1.55, y, 2.52), (sx * 1.65, y + .02, 2.5), (sx * 1.9, y + .4, 2.36), (sx * 1.78, y + .42, 2.42)] for sx in (-1, 1) for y in (1.25, 1.75)], "z")
    # top: hood, uptakes, charging skip
    k.c("steel_d/steel", 1.0, .5, (0, 6.7, 0), 12, r2=.7)
    k.c("Glow_Heat", .62, .06, (0, 7.17, 0), 10)
    for x in (-1, 1):
        k.bars("rust", .5, [((x * 1.3, 6.0, -.5), (x * 1.3, h - .25, -.5)), ((x * 1.3, h - .25, -.25), (x * 1.3, h - .25, -3.2)), ((x * 1.3, h, -3.2), (x * 1.3, 1.0, -3.4))])
        k.bars("steel_d", .62, [((x * 1.3, 4.2, -3.3), (x * 1.3, 4.32, -3.3))])
    # stair-like skip rail on the right
    k.bars("steel_d", .14, [((4.0, .6, z), (1.0, 6.9, z)) for z in (.7, 1.5)] + [((4.0 - t * 3, .6 + t * 6.3, .7), (4.0 - t * 3, .6 + t * 6.3, 1.5)) for t in (.1, .25, .4, .55, .7, .85, .97)])
    k.b("yel/slag", (.9, .7, .9), (2.35, 4.6, 1.1), rot=(0, 0, -64))
    # platform with railing half way
    k.lathe("steel_d/steel/steel_d", [(2.7, 4.55), (3.7, 4.55), (3.7, 4.65), (2.7, 4.65)], (0, 0, 0), 18, "y", True)
    rl = [(math.cos(2 * math.pi * i / 12) * 3.62, math.sin(2 * math.pi * i / 12) * 3.62) for i in range(12)]
    k.bars("yel", .07, [((x, 4.65, z), (x, 5.5, z)) for x, z in rl] + [((rl[i][0], 5.5, rl[i][1]), (rl[(i + 1) % 12][0], 5.5, rl[(i + 1) % 12][1])) for i in range(12) if i != 0])
    k.b("corr/steel", (1.1, 1.8, .7), (-w / 2 + .9, .5, d / 2 - .8), .03)
    k.gauge((-w / 2 + .9, 1.9, d / 2 - .43), .22)
    k.poly("Glow_Heat", [[(-w / 2 + .6, 1.2, d / 2 - .438), (-w / 2 + 1.2, 1.2, d / 2 - .438), (-w / 2 + 1.2, 1.4, d / 2 - .438), (-w / 2 + .6, 1.4, d / 2 - .438)]], "z")
    k.b("sheet/rust", (1.4, .7, .9), (w / 2 - 1.0, .5, d / 2 - .8), .03)
    k.stripes(-w / 2 + .1, w / 2 - .1, .28, .48, d / 2 + .012, .5, mk="yel")
    k.spots("slag", (w, .5, d), (0, 0, 0), 12, 3, (.4, .9), faces=("y", "z", "y", "-z", "x"))


@piece("Ladle_Big", (4, 4, 3), budget=1200)
def ladle_big(k, w, d, h):
    k.b("steel_d/steel", (3.4, .16, 2.6), (0, 0, 0), .03)
    for x in (-1, 1):
        k.p("steel_d/steel", [(-.9, .16), (.9, .16), (.35, 1.9), (-.35, 1.9)], .3, (x * 1.78, 0, 0), .03)
        k.c("steel/rust", .24, .5, (x * 1.72, 1.9, 0), 9, ax="x")
        k.b("yel/steel_d", (.14, h - 1.6, .4), (x * (w / 2 - .09), 1.6, 0), .02)
    k.lathe("slag/sheet/steel_d/rust/sheet/steel_d/slag/slag/Glow_Heat",
            [(0, .3), (1.15, .3), (1.42, 1.5), (1.52, 1.5), (1.52, 1.75), (1.46, 1.75), (1.6, 2.6), (1.38, 2.6), (1.3, 2.3), (0, 2.3)], (0, 0, 0), 16)
    k.poly("Glow_Core", [[(.2, 2.315, -.5), (.7, 2.315, -.1), (.4, 2.315, .6), (-.3, 2.315, .4), (-.5, 2.315, -.2)]], "y")
    k.b("yel/steel_d", (w, .22, .4), (0, h - .22, 0), .03)
    k.p("sheet/slag", [(1.4, 2.35), (2.0, 2.55), (1.95, 2.65), (1.4, 2.62)], .7, (0, 0, 0))
    k.poly("Glow_Heat", [[(-.12, 2.3, 1.655), (.12, 2.3, 1.655), (.05, 1.4, 1.56), (-.08, 1.5, 1.56)]], "z")
    k.p("steel_d", [(-2.0, 0), (2.0, 0), (1.9, .12), (-1.9, .12)], .4, (0, 0, 0))
    k.spots("rust", (3.4, .16, 2.6), (0, 0, 0), 4, 3, (.2, .4), faces=("y",))


@piece("Casting_Line", (16, 2.4, 1.1), budget=1500)
def casting_line(k, w, d, h):
    k.b("steel_d/slag", (w, .3, d - .5), (0, .28, 0), .03)
    for i in range(8):
        k.b("conc_d/conc", (.6, .3, d - .2), (-w / 2 + .5 + i * (w - 1.0) / 7, 0, 0))
    n = 10
    for i in range(n):                                                                # moulds, first ones still hot
        x = -w / 2 + .95 + i * (w - 1.9) / (n - 1)
        k.b("rust/steel_d" if i % 3 else "sheet/steel_d", (1.25, .42, d - .55), (x, .58, 0), .035, tp=.92)
        g = ("Glow_Core", "Glow_Heat", "Glow_Heat", "Glow_Heat", "rust_l", "rust", "sheet", "slag", "slag", "slag")[i]
        y = 1.0 + .014
        k.poly(g, [[(x - .42, y, z0), (x + .42, y, z0), (x + .42, y, z0 + .62), (x - .42, y, z0 + .62)] for z0 in (-.72, .1)], "y")
        if i < 3:
            k.poly("Glow_Heat", [[(x + .5, .35, d / 2 - .235), (x + .6, .35, d / 2 - .235), (x + .6, .55, d / 2 - .235), (x + .5, .55, d / 2 - .235)]], "z")
    for z in (-1, 1):
        k.bars("yel", .1, [((-w / 2, .95, z * (d / 2 - .06)), (w / 2, .95, z * (d / 2 - .06)))])
        k.bars("steel_d", .1, [((-w / 2 + .3 + i * (w - .6) / 8, 0, z * (d / 2 - .06)), (-w / 2 + .3 + i * (w - .6) / 8, .95, z * (d / 2 - .06))) for i in range(9)])
    k.b("steel_d/steel", (.5, h, .5), (-w / 2 + .25, 0, d / 2 - .25), .02)
    k.b("steel_d/steel", (.5, h, .5), (w / 2 - .25, 0, -d / 2 + .25), .02)
    k.spots("rust", (w, .3, d - .5), (0, .28, 0), 8, 5, (.2, .5), faces=("z", "-z"))


@piece("Mold_Stack", (4, 4, 1.8), budget=900)
def mold_stack(k, w, d, h):
    """Open moulding boxes, crossed layers; the top one shows a gear imprint in sand."""
    def flask(x, y, z, sx, sz, ry, mk):
        g = k.at(x, y, z, ry)
        for q in (-1, 1):
            g.b(mk, (sx, .5, .13), (0, 0, q * (sz / 2 - .065)))
            g.b(mk, (.13, .5, sz - .26), (q * (sx / 2 - .065), 0, 0))
            g.b("steel", (.14, .12, .4), (q * (sx / 2 + .04), .2, 0))
        g.b("grav/grn_l", (sx - .26, .42, sz - .26), (0, .02, 0))
        return g
    for x in (-1, 1):
        for z in (-1, 1):
            flask(x, 0, z, 1.78, 1.9, 0, ("rust/sheet", "steel_d/steel")[(x * z) > 0])
    flask(-.95, .5, .1, 1.8, 2.3, 4, "sheet/rust")
    flask(1.0, .5, -.7, 1.75, 1.8, -5, "steel_d/steel")
    g = flask(-.85, 1.0, -.1, 1.6, 1.6, 12, "rust/sheet")
    g.lathe("slag/slag", [(0, 0), (.45, 0), (.45, .02), (0, .02)], (0, .43, 0), 10)
    g.bars("slag", .14, [((math.cos(a) * .4, .44, math.sin(a) * .4), (math.cos(a) * .6, .44, math.sin(a) * .6)) for a in [i * .785 for i in range(8)]], d=.02)
    k.b("sheet", (.8, .3, .6), (1.0, 1.0, -.7), .02, ry=14)
    k.bars("steel", .08, [((.6, 1.35, -.7), (1.6, 1.35, -.5))])
    k.b("steel_d/steel", (1.0, .06, .7), (1.05, .5, 1.0), ry=10)
    k.c("rust/steel_d", .1, h - 1.44, (-.35, 1.44, -.6), 7)


@piece("Slag_Channel", (6, 2, .3), budget=600, col=False)
def slag_channel(k, w, d, h):
    """Walkable gutter with sloped banks (Deck_): cooled crust, a few glowing cracks."""
    # the bottom stays 2 cm below the glow: the weathering moves it by up to 1 cm
    prof = [(-d / 2, 0), (d / 2, 0), (d / 2 - .4, h - .02), (.42, h - .02), (.3, .105), (-.3, .105), (-.42, h - .02), (-d / 2 + .4, h - .02)]
    k.p("brick_d/conc_d", prof, w, (0, 0, 0)).name = "Deck_Channel"
    n = 6
    for s in (-1, 1):
        k.b("steel_d/rust", (w, .06, .1), (0, h - .06, s * .45))
    rng = random.Random(4)
    y = .135
    crust, hot = [], []
    x = -w / 2
    while x < w / 2 - .2:
        l = min(rng.uniform(.5, .9), w / 2 - x)
        crust.append([(x + .04, y, -.29), (x + l - .05, y, -.27), (x + l - .02, y + .02, .05), (x + l - .1, y, .29), (x + .02, y, .28)])
        x += l
    k.poly("slag", crust, "y")
    k.poly("Glow_Heat", [[(-w / 2, .125, -.3), (w / 2, .125, -.3), (w / 2, .125, .3), (-w / 2, .125, .3)]], "y")
    k.poly("brick", [[(-w / 2 + .1 + i, h - .008, s * .55), (-w / 2 + .7 + i, h - .008, s * .55), (-w / 2 + .7 + i, h - .008, s * .6), (-w / 2 + .1 + i, h - .008, s * .6)] for i in range(n) for s in (-1, 1)], "y")


@piece("Pillar_Big", (1.4, 1.4, 7), budget=600)
def pillar_big(k, w, d, h):
    k.b("conc_d/conc", (w, .5, d), (0, 0, 0), .05)
    for x in (-1, 1):
        k.b("steel_d/steel", (.14, h - .9, .9), (x * .42, .5, 0))
    k.b("corr/steel", (.8, h - .9, .16), (0, .5, 0))
    for y in (1.6, 2.9, 4.2, 5.5):
        for z in (-1, 1):
            k.b("steel_d/steel", (.95, .16, .1), (0, y, z * .4))
    k.b("steel_d/steel", (w, .4, d), (0, h - .4, 0), .03)
    k.b("yel", (1.06, 1.0, 1.0), (0, .5, 0), .01)
    for f, z in (("z", .513), ("-z", -.513)):
        k.stripes(-.48, .5, .55, 1.45, z, .5, face=f)
    for f, x in (("x", .543), ("-x", -.543)):
        k.stripes(-.46, .48, .55, 1.45, x, .5, face=f)
    for x in (-1, 1):
        for z in (-1, 1):
            k.c("steel", .06, .1, (x * .58, .5, z * .58), 6)
    k.bars("slag", .1, [((.2, 1.5, .5), (.2, h - .4, .5))])
    k.spots("rust", (.98, h - 2, .9), (0, 1.5, 0), 6, 3, (.15, .4), faces=("x", "-x"))


@piece("Vault_Wall", (2, .4, 3.6), (6.6, .4, 3.6), budget=1300)
def vault_wall(k, w, d, h):
    k.b("steel_d/steel", (w, h - .1, d - .12), (0, 0, 0), .02)
    k.b("conc_d/conc", (w, .3, d), (0, 0, 0), .02)
    k.b("steel_d/steel", (w, .22, d), (0, h - .22, 0), .02)
    n = max(1, round(w / 1.3))
    pw = w / n
    for i in range(n):
        x = -w / 2 + pw * (i + .5)
        for s in (-1, 1):
            k.b(("corr", "steel")[i % 2] + "/steel", (pw - .16, 1.35, .05), (x, .4, s * (d / 2 - .05)), .015)
            k.b(("steel", "corr")[i % 2] + "/steel", (pw - .16, 1.35, .05), (x, 1.85, s * (d / 2 - .05)), .015)
    for s, f in ((1, "z"), (-1, "-z")):
        z = s * (d / 2 + .0)
        polys = []
        for i in range(n + 1):
            x = max(-w / 2 + .06, min(w / 2 - .06, -w / 2 + pw * i))
            for y in (.5, .9, 1.3, 1.7, 2.1, 2.5, 2.9):
                polys.append([(x + math.cos(a) * .04, y + math.sin(a) * .04, s * (d / 2 - .045)) for a in (0, 1.57, 3.14, 4.71)])
        k.poly("rust_l", polys, f)
    k.stripes(-w / 2 + .05, w / 2 - .05, .05, .25, d / 2 + .012, .4, mk="yel")
    k.spots("rust", (w, h - .5, d - .02), (0, .3, 0), int(w) + 2, 4, (.15, .4), faces=("z", "-z"))


@piece("Vault_Door", (3, .3, 3), budget=1000)
def vault_door(k, w, d, h):
    """Round bank door in a square leaf; the whole root slides or swings."""
    k.b("steel_d/steel", (w, h, .16), (0, 0, -.02), .03)
    k.lathe("steel_d/steel/corr/steel_d/steel/steel", [(0, -.03), (1.35, -.03), (1.35, .05), (1.15, .07), (1.1, .04), (.55, .05), (0, .08)], (0, h / 2, .06), 22, "z")
    for i in range(12):
        a = 2 * math.pi * i / 12
        k.c("rust_l", .07, .04, (math.cos(a) * 1.24, h / 2 + math.sin(a) * 1.24, .12), 6, ax="z")
    k.handwheel((0, h / 2, d / 2 - .025), .42, "z", "yel")
    k.bars("yel", .06, [((-.3, h / 2 - .3, .125), (.3, h / 2 + .3, .125)), ((.3, h / 2 - .3, .125), (-.3, h / 2 + .3, .125))])
    for y in (.45, h - .75):
        k.b("steel_d/steel", (.35, .3, .28), (-w / 2 + .18, y, 0), .02)
    k.b("slag", (.3, .4, .06), (w / 2 - .26, 1.3, .08))
    k.poly("red", [[(w / 2 - .34, 1.58, .118), (w / 2 - .18, 1.58, .118), (w / 2 - .18, 1.65, .118), (w / 2 - .34, 1.65, .118)]], "z")
    k.bars("steel", .1, [((-w * .4, y, -d / 2 + .05), (w * .4, y, -d / 2 + .05)) for y in (.7, 1.5, 2.3)])
    k.spots("rust", (w, h, .16), (0, 0, -.02), 6, 3, (.15, .35), faces=("z", "-z"), low=True)


# ================================================================ wall, ceiling and moving dressing (no collision)

@piece("Wall_Pipe", (2, .4, 1.8), budget=500, col=False, group="wall")
def wall_pipe(k, w, d, h):
    z0 = -d / 2
    k.c("rust/steel_d", .12, w, (0, h - .2, z0 + .2), 8, ax="x")
    k.c("steel/steel_d", .09, w, (0, h - .52, z0 + .16), 7, ax="x")
    k.c("rust/steel_d", .11, h - .3, (.55, 0, z0 + .2), 8)
    k.c("steel_d", .16, .07, (.55, .9, z0 + .2), 8)
    k.c("steel_d", .17, .07, (-.3, h - .2, z0 + .2), 8, ax="x")
    k.handwheel((.55, .7, z0 + .35), .15, "z")
    for x in (-.75, .85):
        k.b("steel_d", (.08, .66, .1), (x, h - .68, z0 + .05))
    k.gauge((-.55, h - .52, z0 + .28), .1)


@piece("Wall_Vent", (1.4, .3, 1.2), budget=300, col=False, group="wall")
def wall_vent(k, w, d, h):
    z0 = -d / 2
    k.b("steel_d/steel", (w, h, .2), (0, 0, z0 + .1), .02)
    k.b("slag", (w - .24, h - .24, .02), (0, .12, z0 + .2))
    for i in range(5):
        k.b("steel/plas", (w - .24, .05, .16), (0, .24 + i * .18, z0 + .22), rot=(35, 0, 0))
    k.spots("slag", (w, h, .2), (0, 0, z0 + .1), 2, 3, (.1, .2), faces=("z",))
    k.spots("rust", (w, h, .2), (0, 0, z0 + .1), 3, 5, (.08, .16), faces=("x", "-x", "y"))


@piece("Wall_Duct", (2, .5, .9), budget=300, col=False, group="wall")
def wall_duct(k, w, d, h):
    z0 = -d / 2
    k.b("corr/steel", (w, .5, .42), (0, .2, z0 + .25), .015)
    for x in (-w / 2 + .05, 0, w / 2 - .05):
        k.b("steel_d/steel", (.08, .58, .49), (x, .16, z0 + .25))
    k.b("steel_d", (.5, .06, .3), (.5, .15, z0 + .25))
    k.b("corr/steel", (.45, .2, .3), (.5, 0, z0 + .25))
    k.b("steel_d", (.05, .3, .1), (-.5, h - .3, z0 + .1))
    k.b("steel_d", (.05, .3, .1), (.5, h - .3, z0 + .1))
    k.spots("rust", (w, .5, .42), (0, .2, z0 + .25), 5, 3, (.1, .25), faces=("z", "y"))


@piece("Wall_CableTray", (2, .35, .7), budget=400, col=False, group="wall")
def wall_cable_tray(k, w, d, h):
    z0 = -d / 2
    k.b("steel", (w, .03, d - .04), (0, .3, z0 + .17))
    k.b("steel", (w, .12, .02), (0, .3, z0 + d - .02))
    for x in (-.7, .7):
        k.p("steel_d", [(z0, .05), (z0 + .05, .05), (z0 + d - .02, .3), (z0, .3)], .05, (x, 0, 0))
    for i, c in enumerate(("slag", "red", "slag", "blue")):
        k.c(c, .035, w, (0, .37, z0 + .06 + i * .07), 5, ax="x")
    k.bars("slag", .05, [((-.2, .36, z0 + .3), (-.15, .0, z0 + .33)), ((.3, .36, z0 + .28), (.34, .12, z0 + .33))])
    k.b("yel/steel", (.34, .3, .16), (0, h - .3, z0 + .09))
    k.bars("slag", .045, [((0, .4, z0 + .1), (0, .42, z0 + .1))])


@piece("Wall_Poster", (1.6, .12, 1.3), budget=300, col=False, group="wall")
def wall_poster(k, w, d, h):
    z0 = -d / 2
    k.b("earth/sheet", (w, h, .05), (0, 0, z0 + .025))
    z = z0 + .064
    k.poly("chalk", [[(-.7, .1, z), (-.1, .1, z), (-.1, 1.1, z), (-.6, 1.12, z), (-.7, 1.0, z)]], "z")
    k.poly("red", [[(-.66, .75, z + .01), (-.14, .75, z + .01), (-.14, 1.05, z + .01), (-.6, 1.05, z + .01)]], "z")
    k.lathe("yel/yel/yel", [(0, 0), (.17, 0), (.13, .02), (0, .03)], (-.4, .48, z), 8, "z")                  # helmet sign
    k.poly("slag", [[(-.62, y, z + .01), (-.2, y, z + .01), (-.2, y + .03, z + .01), (-.62, y + .03, z + .01)] for y in (.16, .22)], "z")
    k.poly("yel", [[(.05, .55, z), (.7, .6, z), (.68, 1.2, z), (.08, 1.18, z)]], "z")
    k.poly("slag", [[(.34, .82, z + .01), (.44, .82, z + .01), (.48, 1.1, z + .01), (.3, 1.1, z + .01)], [(.34, .7, z + .01), (.44, .7, z + .01), (.44, .77, z + .01), (.34, .77, z + .01)]], "z")
    k.poly("blue", [[(.1, .08, z), (.45, .08, z), (.48, .5, z), (.12, .48, z)]], "z")
    k.b("chalk", (.22, .3, .02), (.62, .12, z0 + .08))
    k.b("chalk", (.02, .02, .02), (.62, .4, d / 2 - .01))


@piece("Wall_Lamp", (.5, .5, .7), budget=300, col=False, group="wall")
def wall_lamp(k, w, d, h):
    z0 = -d / 2
    k.b("steel_d", (.2, .3, .05), (0, .35, z0 + .025))
    k.bars("steel_d", .06, [((0, .5, z0 + .03), (0, h - .05, z0 + .1)), ((0, h - .05, z0 + .1), (0, h - .05, z0 + .28)), ((0, h - .05, z0 + .28), (0, .4, z0 + .28))])
    k.c("grn/steel_d", .25, .2, (0, .2, z0 + .25), 10, r2=.09)
    k.c("Glow_Lamp", .13, .2, (0, 0, z0 + .25), 8, r2=.17)


@piece("Ceiling_Lamp_Chain", (.6, .6, 1.6), budget=400, col=False, group="wall")
def ceiling_lamp_chain(k, w, d, h):
    a = k.anim("Swing", 0, h, 0)
    a.b("steel_d", (.2, .06, .2), (0, -.06, 0))
    a.bars("steel_d", .035, [((0, -.05 - i * .2, 0), (0, -.05 - (i + 1) * .2 + .02, 0)) for i in range(5)], d=.07)
    a.bars("steel_d", .07, [((0, -.15 - i * .2, -.0), (0, -.3 - i * .2, 0)) for i in range(4)], d=.03)
    a.c("steel_d", .08, .16, (0, -1.2, 0), 7)
    a.c("grn/steel_d", w / 2, .26, (0, -1.42, 0), 12, r2=.09)
    a.c("Glow_Lamp", .17, .19, (0, -h, 0), 8, r2=.2)
    a.lathe("steel_d", [(w / 2 - .03, 0), (w / 2, 0), (w / 2, .03), (w / 2 - .03, .03)], (0, -1.43, 0), 12, "y", True)


@piece("Crane_Beam", (8, 1, 1), budget=900, col=False, group="wall")
def crane_beam(k, w, d, h):
    """Bridge crane girder, repeatable end to end, with a trolley (bottom flange at y 0)."""
    k.b("yel/plas", (w, .08, .55), (0, .0, 0))
    k.b("yel", (w, .62, .16), (0, .08, 0))
    k.b("yel/plas", (w, .08, .55), (0, .7, 0))
    for i in range(6):
        for z in (-1, 1):
            k.b("rust_l", (.07, .62, .17), (-w / 2 + .5 + i * 1.4, .08, z * .16))
    k.b("steel_d/steel", (1.1, .2, d), (.6, .78, 0), .02)
    k.b("steel_d/steel", (.6, .16, .6), (.6, h - .16, 0), .02)
    for z in (-1, 1):
        for x in (.25, .95):
            k.c("steel", .1, .08, (x, .84, z * (d / 2 - .1)), 8, ax="z")
    k.text("slag", "TI  STEEL", -2.0, .4, .095, .36, .24, .05)
    k.stripes(w / 2 - 1.3, w / 2 - .1, .1, .68, .093, .4)
    k.spots("rust", (w, .62, .16), (0, .08, 0), 7, 4, (.15, .4), faces=("z", "-z"))


@piece("Fan_Big", (2, .5, 2), budget=900, col=False, group="wall")
def fan_big(k, w, d, h):
    """Wall fan: square frame, round shroud, Anim_Fan turns about z."""
    r = .86
    c = h / 2
    for y in (0, h - .14):
        k.b("steel_d/steel", (w, .14, d), (0, y, 0), .02)
    for x in (-1, 1):
        k.b("steel_d/steel", (.14, h - .28, d), (x * (w / 2 - .07), .14, 0))
    k.b("slag", (w - .2, h - .2, .03), (0, .1, -d / 2 + .02))
    k.lathe("sheet/rust/sheet/slag", [(r - .06, .15), (r, .15), (r, -.2), (r - .06, -.2)], (0, c, 0), 18, "z", True)
    a = k.anim("Fan", 0, c, .0)
    for i in range(5):
        an = 2 * math.pi * i / 5
        g = K(bev.grp("Grp", a.r, (0, 0, 0), rot=(0, 0, math.degrees(an))))
        g.b("chalk", (.36, .6, .03), (0, .46, .04), rot=(0, 24, 0), tp=1.3)
    a.c("yel/steel_d", .17, .16, (0, 0, .02), 9, ax="z")
    z = d / 2 - .04
    k.bars("steel_d", .035, [((-r, c, z), (r, c, z)), ((0, c - r, z), (0, c + r, z))] + [((-.62, c - .62, z), (.62, c + .62, z)), ((.62, c - .62, z), (-.62, c + .62, z))])
    k.lathe("steel_d", [(.4, 0), (.43, 0), (.43, .03), (.4, .03)], (0, c, z), 12, "z", True)
    k.spots("rust", (w, h, d), (0, 0, 0), 5, 4, (.06, .08), faces=("y", "x", "-x"))


# ================================================================ stories (no collision, max 400 triangles)

def story(name, w, d, h):
    return piece(name, (w, d, h), budget=400, col=False, group="story")


@story("St_TimeClock", 1.6, .87, 1.9)
def st_time_clock(k, w, d, h):
    """Time clock stopped at 06:12, card rack beside it, cards on the floor."""
    z0 = -d / 2
    k.b("earth/sheet", (w, 1.5, .06), (0, h - 1.5, z0 + .03))
    k.b("steel_d/steel", (.62, .95, .26), (.4, .85, z0 + .18), .02)
    k.c("steel_d", .25, .06, (.4, 1.52, z0 + .33), 10, ax="z")
    z = z0 + .374
    k.poly("chalk", [[(.4 + math.cos(i * .628) * .21, 1.52 + math.sin(i * .628) * .21, z) for i in range(10)]], "z")
    # viewed from the front +x is left: hands for 06:12 (hour down, minute at 72 degrees)
    k.bars("slag", .03, [((.4, 1.52, z + .01), (.41, 1.39, z + .01))], d=.01)
    k.bars("red", .02, [((.4, 1.52, z + .015), (.4 - .17, 1.52 + .055, z + .015))], d=.01)
    k.b("slag", (.3, .05, .02), (.4, 1.05, z0 + .315))
    k.b("steel_d", (.68, 1.15, .1), (-.38, .65, z0 + .08))
    cards = []
    for r in range(4):
        for c in range(4):
            if (r, c) in ((1, 2), (3, 0), (2, 3)):
                continue
            x, y = -.66 + c * .16, .72 + r * .27
            cards.append([(x, y, z0 + .142), (x + .11, y, z0 + .142), (x + .11, y + .2, z0 + .142), (x, y + .2, z0 + .142)])
    k.poly("chalk", cards, "z")
    k.poly("red", [[(a[0][0], a[0][1] + .1, z0 + .15), (a[1][0], a[0][1] + .1, z0 + .15), (a[1][0], a[0][1] + .12, z0 + .15), (a[0][0], a[0][1] + .12, z0 + .15)] for a in cards], "z")
    k.papers((0, .03, .1), 7, .55, 4, size=.13)
    k.b("chalk", (.1, .02, .16), (.7, 0, d / 2 - .1))


@story("St_StrikeSigns", 2.2, 1.7, 1.5)
def st_strike_signs(k, w, d, h):
    """Picket signs, one still up in a tire, fire drum, flasks."""
    k.barrel((.55, 0, -.4), .29, .8, "rust", "Glow_Heat", 8)
    k.blob("slag/brick_d/Glow_Heat", (.2, .12, .2), (.55, .82, -.4), 3, .3, 1)
    k.tire((-.55, .1, -.45), .32, .2, "y", n=8)
    k.bars("sheet", .05, [((-.55, 0, -.45), (-.5, h - .3, -.45))])
    k.b("chalk/plas", (.75, .5, .03), (-.5, h - .5, -.42))
    k.text("red", "STOP", -.5, h - .25, -.385, .24, .12, .04)
    for x, z, a, c in ((-.45, .45, 24, "yel"), (.45, .4, -32, "chalk")):
        g = k.at(x, .03, z, a)
        g.b(c, (.7, .03, .45), (0, 0, 0))
        g.bars("sheet", .05, [((.3, .02, 0), (.95, .02, 0))])
        g.poly("red" if c == "chalk" else "slag", [[(-.25, .042, q), (.25, .042, q), (.25, .042, q + .05), (-.25, .042, q + .05)] for q in (-.13, .0, .12)], "y")
    for x, c in ((.1, "blue"), (.24, "grn")):
        k.c(c + "/steel", .05, .26, (x, 0, -.1 + x * .4), 6)


@story("St_BabyCorner", 2.4, 2.0, 1.7)
def st_baby_corner(k, w, d, h):
    """Crib made of pallet wood, string of lights on two poles, teddy, blanket."""
    g = k.at(-.35, 0, -.3)
    g.b("chalk", (1.1, .1, .6), (0, .32, 0))
    g.b("blue/corr", (.7, .05, .56), (.15, .42, 0))
    g.bars("sheet", .05, [((x, .0, z), (x, .85, z)) for x in (-.6, -.3, 0, .3, .6) for z in (-.33, .33)], d=.04)
    g.bars("rust", .05, [((-.6, y, z), (.6, y, z)) for y in (.3, .83) for z in (-.33, .33)] + [((x, .83, -.33), (x, .83, .33)) for x in (-.6, .6)])
    k.bars("steel_d", .05, [((x, 0, -d / 2 + .05), (x, h, -d / 2 + .05)) for x in (-w / 2 + .05, w / 2 - .05)])
    pts = [(-w / 2 + .05 + i * (w - .1) / 6, h - .05 - .35 * (1 - ((i - 3) / 3) ** 2), -d / 2 + .05) for i in range(7)]
    k.bars("slag", .02, [(pts[i], pts[i + 1]) for i in range(6)], sides=3)
    k.poly("Glow_Lamp", [[(x - .05, y - .12, z), (x + .05, y - .12, z), (x, y + .0, z)] for x, y, z in pts[1:6]], "z")
    k.poly("Glow_Lamp", [[(x - .05, y - .05, z - .02), (x + .05, y - .05, z - .02), (x, y - .06, z + .1)] for x, y, z in pts[1:6]], "y")
    k.b("red/brick", (1.0, .03, .7), (.55, 0, .6), ry=14)
    k.b("sheet", (.16, .2, .12), (.6, .03, .6), .0)
    k.b("sheet/rust", (.15, .13, .13), (.6, .23, .6))
    k.b("yel", (.12, .12, .12), (.1, .0, .75), ry=20)
    k.b("red", (.12, .12, .12), (-.05, .0, .65), ry=-15)
    k.b("blue", (.12, .12, .12), (.03, .12, .7), ry=40)


@story("St_Stretchers", 3.0, 2.0, .9)
def st_stretchers(k, w, d, h):
    """Two stretchers, folded blankets, red-cross box: the rescue train never came."""
    for x, z, a, c, up in ((-.35, -.6, 4, "grn/grn_l", 1), (.2, .45, -8, "plas/chalk", 0)):
        g = k.at(x, 0, z, a)
        y = .42 if up else .1
        g.b(c, (1.8, .04, .56), (0, y, 0))
        g.bars("sheet", .05, [((-1.12, y + .02, q), (1.12, y + .02, q)) for q in (-.3, .3)])
        g.bars("steel_d", .05, [((s * .75, 0, q), (s * .75, y, q)) for s in (-1, 1) for q in (-.28, .28)])
        g.b("chalk", (.32, .08, .44), (-.7, y + .04, 0))
    k.poly("red", [[(.0, .165, .3), (.35, .165, .25), (.45, .165, .5), (.12, .165, .6)]], "y")
    k.b("chalk/plas", (.62, .42, .44), (1.15, 0, -.45), .02)
    k.poly("red", [[(1.1, .425 + .012, -.6), (1.2, .437, -.6), (1.2, .437, -.3), (1.1, .437, -.3)], [(1.0, .44, -.5), (1.3, .44, -.5), (1.3, .44, -.4), (1.0, .44, -.4)]], "y")
    k.b("chalk/plas", (.45, .3, .35), (1.05, .42, -.75), ry=20)
    for i, c in enumerate(("corr", "blue", "grn")):
        k.b(c, (.5, .08, .36), (1.1, i * .08, .25), ry=i * 4)
    k.bars("steel", .035, [((-1.35, 0, .55), (-1.35, h, .55)), ((-1.45, h - .02, .55), (-1.25, h - .02, .55))])
    k.b("red", (.12, .2, .05), (-1.28, h - .24, .55))


@story("St_CakeMetal", 2.0, .9, 1.5)
def st_cake_metal(k, w, d, h):
    """40 years of service: three-tier cake of gear plates with bolt candles, bunting."""
    k.b("sheet/earth", (1.2, .05, .8), (0, .55, 0))
    k.legs("steel_d", 1.1, .7, .55, .05)
    for r, y, c in ((.34, .6, "steel/plas"), (.25, .74, "rust/rust_l"), (.16, .88, "steel/plas")):
        k.c(c, r, .14, (0, y, 0), 11)
    for i in range(4):
        a = i * 1.57
        k.bars("chalk", .03, [((math.cos(a) * .1, 1.02, math.sin(a) * .1), (math.cos(a) * .1, 1.13, math.sin(a) * .1))])
    k.poly("Glow_Heat", [[(math.cos(i * 1.57) * .1 - .02, 1.13, math.sin(i * 1.57) * .1), (math.cos(i * 1.57) * .1 + .02, 1.13, math.sin(i * 1.57) * .1), (math.cos(i * 1.57) * .1, 1.2, math.sin(i * 1.57) * .1)] for i in range(4)], "z")
    z = -d / 2 + .04
    k.bars("steel_d", .05, [((s * (w / 2 - .03), 0, z), (s * (w / 2 - .03), h, z)) for s in (-1, 1)])
    pt = [(-w / 2 + .03 + i * (w - .06) / 8, h - .03 - .2 * (1 - ((i - 4) / 4) ** 2)) for i in range(9)]
    k.bars("chalk", .02, [((*pt[i], z), (*pt[i + 1], z)) for i in range(8)], sides=3)
    for c, o in (("red", 0), ("yel", 1), ("blue", 2)):
        k.poly(c, [[(pt[i][0] + .03, pt[i][1], z + .015), (pt[i + 1][0] - .03, pt[i + 1][1], z + .015), ((pt[i][0] + pt[i + 1][0]) / 2, pt[i][1] - .22, z + .015)] for i in range(o, 8, 3)], "z")
    k.mug((.42, .6, .2))
    k.mug((-.45, .6, .15), "chalk")
    k.b("yel", (.3, .18, .02), (0, .62, .37))
    k.poly("slag", [[(.06, .65, .385), (.09, .65, .385), (.09, .76, .385), (.06, .76, .385)], [(.09, .69, .385), (.12, .69, .385), (.12, .76, .385), (.09, .72, .385)],
                    [(-.1, .65, .385), (-.02, .65, .385), (-.02, .67, .385), (-.1, .67, .385)], [(-.1, .74, .385), (-.02, .74, .385), (-.02, .76, .385), (-.1, .76, .385)],
                    [(-.1, .65, .387), (-.08, .65, .387), (-.08, .76, .387), (-.1, .76, .387)], [(-.04, .65, .387), (-.02, .65, .387), (-.02, .76, .387), (-.04, .76, .387)]], "z")


@story("St_ChalkCrosses", 2.4, .4, 1.8)
def st_chalk_crosses(k, w, d, h):
    """31 chalk crosses on a concrete slab, chalk stubs below."""
    k.b("conc/plas", (w, h - .0, .14), (0, 0, -d / 2 + .07), .02)
    z = -d / 2 + .152
    rng = random.Random(31)
    polys = []
    for i in range(31):
        r, c = divmod(i, 8)
        x, y = w / 2 - .28 - c * .26 + rng.uniform(-.03, .03), h - .42 - r * .36 + rng.uniform(-.03, .03)
        t, a = .014, rng.uniform(-.12, .12)
        polys.append([(x - t + a * .1, y + .13, z), (x + t + a * .1, y + .13, z), (x + t - a * .1, y - .13, z), (x - t - a * .1, y - .13, z)])
        polys.append([(x - .08, y + .05 - t, z + .004), (x + .08, y + .05 - t + a * .1, z + .004), (x + .08, y + .05 + t + a * .1, z + .004), (x - .08, y + .05 + t, z + .004)])
    k.poly("chalk", polys, "z")
    for x, c in ((-.5, "chalk"), (.1, "chalk"), (.7, "chalk")):
        k.c(c + "/Glow_Core", .06, .12, (x, 0, .05), 6)
    k.b("chalk", (.12, .03, .04), (-.8, 0, .12), ry=30)
    k.b("grn", (.3, .05, .2), (.4, 0, d / 2 - .1), ry=10)
    k.poly("red", [[(.33, .06, .1), (.45, .06, .08), (.42, .06, .18)]], "y")


@story("St_CandleGroup", 1.4, 1.2, .55)
def st_candle_group(k, w, d, h):
    """Grave lights and candles in wax, a framed photo."""
    rng = random.Random(7)
    k.poly("chalk", [[(math.cos(a) * .5 * rng.uniform(.8, 1.05), .03, math.sin(a) * .38 * rng.uniform(.8, 1.05)) for a in [i * .7 for i in range(9)]]], "y")
    spots = ((-.55, .1), (-.3, -.3), (-.25, .25), (0, -.05), (.25, .3), (.3, -.25), (.58, .05), (0, .48), (.45, -.45), (-.6, -.4))
    fl = []
    for i, (x, z) in enumerate(spots):
        hh = rng.uniform(.12, .3)
        if i % 3 == 1:
            k.c("red/yel", .075, .18, (x, 0, z), 6)
            hh = .18
        else:
            k.c("chalk", .05, hh, (x, 0, z), 5)
        for s in ((.03, 0), (0, .03)):
            fl.append([(x - s[0], hh, z - s[1]), (x + s[0], hh, z + s[1]), (x, hh + .12, z)])
    k.poly("Glow_Core", fl[::2], "z")
    k.poly("Glow_Core", fl[1::2], "x")
    k.b("sheet", (.4, h, .05), (0, 0, -d / 2 + .06))
    z = -d / 2 + .098
    k.poly("chalk", [[(-.15, .1, z), (.15, .1, z), (.15, h - .06, z), (-.15, h - .06, z)]], "z")
    k.poly("slag", [[(-.08, .12, z + .01), (.08, .12, z + .01), (.06, .28, z + .01), (-.06, .28, z + .01)], [(-.05, .3, z + .01), (.05, .3, z + .01), (.05, .42, z + .01), (-.05, .42, z + .01)]], "z")
    k.poly("red", [[(w / 2, .03, 0), (w / 2 - .12, .03, .05), (w / 2 - .1, .03, -.06)], [(-w / 2, .03, 0), (-w / 2 + .12, .03, .05), (-w / 2 + .1, .03, -.06)], [(0, .03, d / 2), (.05, .03, d / 2 - .1), (-.05, .03, d / 2 - .1)]], "y")


@story("St_BikeDynamo", 2.0, .9, 1.25)
def st_bike_dynamo(k, w, d, h):
    """Bicycle on a stand, chain drive to a dynamo and one burning bulb."""
    for x in (-.55, .45):
        k.lathe("slag", [(.29, -.02), (.33, -.02), (.33, .02), (.29, .02)], (x, .42, 0), 7, "z", True)
        k.poly("steel", [[(x - .29, .41, .01), (x + .29, .41, .01), (x + .29, .43, .01), (x - .29, .43, .01)], [(x - .01, .13, .012), (x + .01, .13, .012), (x + .01, .71, .012), (x - .01, .71, .012)]], "z")
    k.bars("red", .045, [((-.55, .42, 0), (-.18, .95, 0)), ((-.18, .95, 0), (.3, .88, 0)), ((.3, .88, 0), (-.1, .42, 0)), ((-.1, .42, 0), (-.18, .95, 0)), ((-.1, .42, 0), (-.55, .42, 0)), ((.3, .98, 0), (.45, .42, 0))])
    k.b("slag", (.26, .05, .14), (-.2, .98, 0))
    k.bars("steel_d", .035, [((.3, .98, 0), (.27, 1.08, 0)), ((.27, 1.08, -.22), (.27, 1.08, .22)), ((-.75, 0, -.25), (-.55, .42, -.05)), ((-.75, 0, .25), (-.55, .42, .05)), ((.45, .0, -.25), (.45, .42, -.05)), ((.45, .0, .25), (.45, .42, .05))])
    k.b("steel_d", (.5, .06, .3), (-.75, 0, .2))
    k.c("yel/steel_d", .13, .26, (-.75, .19, .2), 8, ax="z")
    k.bars("slag", .025, [((-.75, .3, .05), (-.55, .73, .03)), ((-.65, .1, .3), (-.0, .02, .4)), ((0, .02, .4), (.72, .02, .3)), ((.8, 0, .1), (.8, h - .15, .1))], sides=3)
    k.b("sheet", (.4, .04, .4), (.8, 0, .1))
    k.c("Glow_Core", .08, .15, (.8, h - .15, .1), 7, r2=.05)
    k.b("blue", (.3, .04, .25), (.2, 0, -d / 2 + .13))


@story("St_AltarHood", 2.46, 2.6, 1.6)
def st_altar_hood(k, w, d, h):
    """Wedding: car roof on tires as an altar, two car seats, tin flowers, an arch of exhaust pipe."""
    for x in (-.55, .55):
        k.tire((x, .14, -.85), .33, .28, "y", n=6)
        k.c("slag/asph", .28, .28, (x, .28, -.85), 6)
    k.b("blue/corr", (1.8, .08, .9), (0, .56, -.85), .03)
    k.b("chalk", (.6, .012, .92), (0, .645, -.85))
    for x in (-.55, .55):
        g = k.at(x, 0, .75, 180 + (6 if x > 0 else -6))
        g.b("brick/red", (.55, .22, .55), (0, .08, .05))
        g.b("brick/red", (.55, .6, .16), (0, .28, -.22))
        g.b("steel_d", (.45, .08, .4), (0, 0, 0))
    k.bars("steel", .06, [((-1.2, 0, -1.3), (-1.1, 1.2, -1.3)), ((-1.1, 1.2, -1.3), (-.5, h - .05, -1.3)), ((-.5, h - .05, -1.3), (.5, h - .05, -1.3)), ((.5, h - .05, -1.3), (1.1, 1.2, -1.3)), ((1.1, 1.2, -1.3), (1.2, 0, -1.3))])
    fl = [(-1.1, 1.2), (-.8, 1.38), (-.5, 1.52), (0, 1.55), (.5, 1.52), (.8, 1.38), (1.1, 1.2)]
    for c, o in (("chalk", 0), ("yel", 1)):
        k.poly(c, [[(x + math.cos(a) * .11 * (1 if q % 2 else .5), y + math.sin(a) * .11 * (1 if q % 2 else .5), -1.25) for q, a in enumerate([i * .785 for i in range(8)])] for x, y in fl[o::2]], "z")
    k.poly("red", [[(x + a, .03, z + b) for a, b in ((-.05, -.03), (.05, -.04), (.03, .05))] for x, z in ((-.1, .2), (.15, .5), (0, .9), (-.15, 1.2), (.1, -.1))], "y")


@story("St_DogHut", 2.4, 2.2, 1.2)
def st_dog_hut(k, w, d, h):
    """Kennel of two car bonnets, long chain ending in an empty collar, bowl."""
    k.b("earth/sheet", (1.0, .7, 1.1), (-.55, 0, -.45))
    k.poly("slag", [[(-.55 + math.cos(a) * .27, .28 + math.sin(a) * .3, .112) for a in (0, .8, 1.57, 2.34, 3.14)] + [(-.82, .02, .112), (-.28, .02, .112)]], "z")
    for s, c in ((-1, "red/rust"), (1, "blue/steel")):
        k.b(c, (.95, .05, 1.35), (-.55 + s * .36, .92, -.45), .015, rot=(0, 0, -s * 38))
    k.spots("rust", (.8, .04, 1.2), (-.55, .75, -.45), 1, 3, faces=("-z",))
    pts = [(-.1, .05, .1), (.25, .04, .35), (.45, .04, .15), (.8, .04, .35), (.7, .04, .75), (.95, .04, .95)]
    segs = []
    for a, b in zip(pts, pts[1:]):
        a, b = Vector(a), Vector(b)
        n = 3
        for i in range(n):
            segs.append((tuple(a + (b - a) * (i / n)), tuple(a + (b - a) * ((i + .7) / n))))
    k.bars("steel", .05, segs, d=.04)
    k.lathe("red/red/yel", [(.11, 0), (.14, 0), (.14, .06), (.11, .06)], (1.02, 0, .95), 8, "y", True)
    k.lathe("steel/steel/slag", [(0, 0), (.17, 0), (.14, .09), (0, .04)], (-.95, 0, .55), 8)
    k.bars("chalk", .05, [((-.3, .03, .75), (-.1, .03, .9))])


@story("St_BellHalf", 2.4, 2.2, 1.5)
def st_bell_half(k, w, d, h):
    """Church bell from Valeria tilted in the sand, half melted side glowing."""
    _heap(k, w, d, .5, 5, "grav/grn_l/plas")
    g = k.at(.0, .55, 0, rot=(0, 25, -24))
    g.lathe("yel/yel/rust/yel/yel/rust/yel", [(0, -.35), (.8, -.35), (.68, -.15), (.6, 0), (.5, .35), (.44, .55), (.25, .7), (0, .74)], (0, 0, 0), 12)
    g.lathe("steel_d", [(.06, .72), (.12, .72), (.12, .86), (.06, .86)], (0, 0, 0), 6, "y", True)
    g.poly("Glow_Heat", [[(.1, -.1, .76), (.4, -.12, .62), (.32, .1, .57), (.02, .06, .68)]], "z")
    k.bars("steel_d", .07, [((-1.0, .1, .7), (-.3, .45, .95))])
    k.b("sheet", (.05, .02, .05), (0, 0, 0))


@story("St_RivetWall", 3.0, .4, 2.0)
def st_rivet_wall(k, w, d, h):
    """Plate with rows of rivets, one name each; a map of the three regions."""
    z0 = -d / 2
    for i, c in enumerate(("steel_d/steel", "sheet/rust", "steel_d/steel")):
        k.b(c, (.98, h - (.0 if i != 1 else .08), .1), (-1.0 + i, 0, z0 + .05), .015)
    z = z0 + .112
    rng = random.Random(3)
    riv, nm = [], []
    for r in range(6):
        for c in range(7):
            x, y = 1.35 - c * .27, .3 + r * .27
            riv.append([(x - .035, y, z + .012), (x, y - .035, z + .012), (x + .035, y, z + .012), (x, y + .035, z + .012)])
            l = rng.uniform(.07, .13)
            nm.append([(x - .05, y - .08, z), (x - .05 + l, y - .08, z), (x - .05 + l, y - .06, z), (x - .05, y - .06, z)])
    k.poly("rust_l", riv, "z")
    k.poly("chalk", nm, "z")
    k.b("chalk", (.85, .75, .03), (-1.0, .9, z0 + .13))
    zz = z0 + .16
    k.poly("grn", [[(-1.35, .98, zz), (-1.1, .95, zz), (-1.05, 1.2, zz), (-1.3, 1.28, zz)]], "z")
    k.poly("plas", [[(-1.0, 1.0, zz), (-.7, .97, zz), (-.68, 1.25, zz), (-.95, 1.22, zz)]], "z")
    k.poly("red", [[(-1.2, 1.32, zz), (-.85, 1.3, zz), (-.88, 1.56, zz), (-1.15, 1.54, zz)]], "z")
    k.b("steel_d/steel", (.7, .06, .3), (.3, .0, d / 2 - .15))
    k.bars("rust_l", .05, [((.1 + i * .15, .09, .08), (.18 + i * .15, .09, .14)) for i in range(3)])
    k.bars("sheet", .05, [((.45, .09, .03), (.6, .09, d / 2 - .04))])


@story("St_TeaTable", 1.4, .9, .95)
def st_tea_table(k, w, d, h):
    """Signalman's table: teapot, cup, timetable with the last train circled in red."""
    k.b("sheet/earth", (.95, .06, .8), (-.2, .56, 0), .01)
    k.legs("steel_d", .85, .7, .56, .05)
    k.lathe("blue/blue/corr/blue", [(0, 0), (.11, 0), (.14, .1), (.09, .2), (0, .22)], (.05, .62, -.1), 9)
    k.c("steel_d", .025, .05, (.05, .84, -.1), 5)
    k.bars("blue", .035, [((.17, .7, -.1), (.27, .8, -.1)), ((-.08, .78, -.1), (-.16, .74, -.1)), ((-.16, .74, -.1), (-.09, .66, -.1))])
    k.mug((-.15, .62, .22), "chalk")
    k.poly("chalk", [[(-.62, .632, -.25), (-.28, .632, -.3), (-.24, .632, .12), (-.58, .632, .17)]], "y")
    k.poly("slag", [[(-.55, .642, -.2 + i * .07), (-.32, .642, -.23 + i * .07), (-.32, .642, -.21 + i * .07), (-.55, .642, -.18 + i * .07)] for i in range(5)], "y")
    ring = [(math.cos(i * .785), math.sin(i * .785)) for i in range(8)]
    k.poly("red", [[(-.42 + a * .1, .65, .08 + b * .05), (-.42 + a2 * .1, .65, .08 + b2 * .05), (-.42 + a2 * .075, .65, .08 + b2 * .035), (-.42 + a * .075, .65, .08 + b * .035)]
                   for (a, b), (a2, b2) in zip(ring, ring[1:] + ring[:1])], "y")
    k.c("steel_d", .025, .22, (.15, .62, .25), 5)
    k.c("Glow_Lamp", .06, .11, (.15, h - .11, .25), 6, r2=.03)
    k.b("sheet/rust", (.4, .05, .4), (.48, .4, .05))
    k.at(.48, 0, .05).legs("sheet", .36, .36, .4, .045)
    k.b("sheet", (.05, .36, .4), (w / 2 - .03, .4, .05))
    k.b("chalk", (.02, .02, .1), (0, 0, -d / 2 + .05))


@story("St_Notice", 1.2, .46, 1.8)
def st_notice(k, w, d, h):
    """Free-standing board: last week's canteen menu, every day shorter."""
    k.bars("steel_d", .06, [((s * .5, 0, 0), (s * .5, h, 0)) for s in (-1, 1)] + [((s * .5, .03, -d / 2), (s * .5, .03, d / 2)) for s in (-1, 1)])
    k.b("earth/sheet", (w, 1.05, .06), (0, h - 1.12, 0), .01)
    z = .044
    k.poly("grn", [[(-.55, h - 1.07, z - .002), (.55, h - 1.07, z - .002), (.55, h - .12, z - .002), (-.55, h - .12, z - .002)]], "z")
    k.poly("chalk", [[(-.4, h - .98, z + .01), (.42, h - 1.0, z + .01), (.4, h - .2, z + .01), (-.42, h - .18, z + .01)]], "z")
    k.poly("red", [[(-.25, h - .3, z + .02), (.25, h - .3, z + .02), (.25, h - .24, z + .02), (-.25, h - .24, z + .02)]], "z")
    k.poly("slag", [[(.33 - (.62 - i * .1), h - .42 - i * .09, z + .02), (.33, h - .42 - i * .09, z + .02), (.33, h - .39 - i * .09, z + .02), (.33 - (.62 - i * .1), h - .39 - i * .09, z + .02)] for i in range(6)], "z")
    k.poly("yel", [[(.42, h - .5, z + .015), (.55, h - .52, z + .015), (.54, h - .36, z + .015), (.41, h - .37, z + .015)]], "z")
    k.papers((.1, .03, .05), 3, .3, 5, size=.12)
