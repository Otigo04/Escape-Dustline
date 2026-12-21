"""kit2 Familie Pflanzen und Feld: Bäume, Busch, Hecke, umgestürzter Baum, Pflanzkübel, Gemüsebeet, Heu.

Plan docs/superpowers/plans/2026-12-21-prop-kit-neu.md, Task 2. Stil wie muster_props (Bevel, flach, 2-3 Töne), aber
Laub als EIN verschmolzenes Büschel-Mesh (Vereinigung mehrerer Ellipsoide, vom Kronenmittelpunkt aus abgetastet):
Falten zwischen den Büscheln und die Unterseite sind dunkel, der Rand hat Zacken. Kiefer aus hängenden Stufen.
Crown*-Kinder bleiben (der Wald am Rand nutzt sie), COL_* wie vorher.
"""
import math
import random

import bmesh
import lp
from mathutils import Vector

from kit2 import bev
from kit2.bev import mat, box, cyl, loft, seg

# ---------------------------------------------------------------- Farben (eigene Schlüssel, kollidieren nicht)
P = dict(
    leaf_dd="#2A4020", leaf_d="#3A5A28", leaf="#557F32", leaf_l="#7FA344",
    pine_dd="#1F3424", pine_d="#2C4A32", pine="#3E6440", pine_l="#5A8250",
    hedge_d="#33502A", hedge="#4C6E34", hedge_l="#6A8C40",
    dry="#9A8A3E", dry_l="#B9A050",
    bark="#5E4430", bark_d="#3F2D1F", bark_l="#7A5C40", moss="#5D6B35", cut="#B8925E", cut_d="#8E6A42",
    hay="#C9A85A", hay_d="#A08240", hay_l="#DCC27A", twine="#A9602F",
    wood="#8A6440", wood_d="#5A4028", wood_l="#A98458", soil="#4A3A2A", soil_l="#5E4A34",
    conc="#9C978C", conc_d="#7A766D", conc_l="#B2ADA2",
    plant="#5E8A36", plant_l="#7DA444", plant_d="#3F6228",
    fred="#C8463C", fyel="#E3C84A", fwhite="#E4DCC8", carrot="#D2742B", cabbage="#8FAE5A",
)


def m(key):
    return mat("pl_" + key, P[key])


def greens(kind="leaf"):
    """[dunkel, mittel, hell, sehr dunkel] einer Laubgruppe."""
    return [m(kind + "_d"), m(kind), m(kind + "_l"), m(kind + "_dd")] if kind != "hedge" else \
        [m("hedge_d"), m("hedge"), m("hedge_l"), m("leaf_dd")]


# ---------------------------------------------------------------- Mesh aus Unity-Punkten

def _to_b(p):
    return (-p[0], -p[2], p[1])


def _un(n):
    return Vector((-n.x, n.z, -n.y))


def mesh(name, verts, faces, mats, parent, tone, recalc=True, center=(0, 0, 0)):
    """Mesh aus Unity-Punkten (relativ zu center) und Flächen-Indexlisten. tone(i, n, c) -> Materialindex,
    n/c = Normale/Mitte der Fläche i in Unity-Achsen."""
    bm = bmesh.new()
    bv = [bm.verts.new(_to_b(p)) for p in verts]
    for f in faces:
        try:
            bm.faces.new([bv[i] for i in f])
        except ValueError:
            pass
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.faces.index_update()
    idx = [tone(f.index, _un(f.normal), _un(f.calc_center_median())) for f in bm.faces]
    return bev._obj(name, bm, mats, center, (0.0, 0.0, 0.0), parent, tone=lambda f: idx[f.index])


def _ico(subdiv):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=1.0)
    vs = [Vector((v.co.x, v.co.z, v.co.y)) for v in bm.verts]  # beliebige Achsen, nur Richtungen
    fs = [[v.index for v in f.verts] for f in bm.faces]
    bm.free()
    return vs, fs


def _far_hit(o, d, c, r):
    """Fernster Schnittpunkt Strahl o + t d mit Ellipsoid (Mitte c, Radien r), None wenn kein Treffer."""
    oo = Vector(((o.x - c[0]) / r[0], (o.y - c[1]) / r[1], (o.z - c[2]) / r[2]))
    dd = Vector((d.x / r[0], d.y / r[1], d.z / r[2]))
    a, b, cc = dd.dot(dd), 2 * oo.dot(dd), oo.dot(oo) - 1
    disc = b * b - 4 * a * cc
    if disc < 0:
        return None
    t = (-b + math.sqrt(disc)) / (2 * a)
    return t if t > 0 else None


def foliage(name, clusters, mats, parent, seed=0, subdiv=2, jag=0.07, spikes=0.16, floor=None, squash=None,
            ground_cut=False, light_up=0.5):
    """Laubmasse aus verschmolzenen Büscheln: clusters = [((x, y, z), (rx, ry, rz)), ...] in Unity-Koordinaten.
    mats = [dunkel, mittel, hell, sehr dunkel]. Unterseite und Falten dunkel, Oberseite hell, Zacken am Rand.
    squash = Höhe, unter der die Masse flach gedrückt wird (flache Kronenunterseite). floor = Bodenhöhe (abschneiden).
    ground_cut: Flächen ganz am Boden weglassen (unsichtbar, spart Dreiecke)."""
    rng = random.Random(seed)
    wsum = sum(r[0] * r[1] * r[2] for _, r in clusters)
    c0 = Vector([sum(c[i] * r[0] * r[1] * r[2] for c, r in clusters) / wsum for i in range(3)])
    dirs, faces = _ico(subdiv)
    pts, win = [], []
    for d in dirs:
        best, bi = None, -1
        for k, (c, r) in enumerate(clusters):
            t = _far_hit(c0, d, c, r)
            if t is not None and (best is None or t > best):
                best, bi = t, k
        if best is None:
            best = 0.3
        horiz = 1.0 - abs(d.y)
        k = 1.0 + rng.uniform(-jag, jag)
        if rng.random() < 0.45 * horiz:  # Zacken: einzelne Spitzen am Rand stehen raus
            k += rng.uniform(0.4, 1.0) * spikes
        p = c0 + d * best * k
        if squash is not None and p.y < squash:
            p.y = squash + (p.y - squash) * 0.35
        if floor is not None and p.y < floor:
            p.y = floor
        pts.append(p)
        win.append(bi)
    if ground_cut and floor is not None:
        faces = [f for f in faces if not all(pts[i].y <= floor + 1e-4 for i in f)]
    trng = random.Random(seed + 77)

    def tone(i, n, c):
        f = faces_ref[i]
        ws = {win[j] for j in f}
        ny = n.y + trng.uniform(-0.1, 0.1)
        if ny < -0.35:
            return 3
        if ny < 0.0:
            return 0
        if len(ws) > 1 and ny < 0.75:   # Falte zwischen zwei Büscheln
            return 0
        if ny > light_up:
            return 2
        return 1
    faces_ref = faces
    return mesh(name, [tuple(p) for p in pts], faces, mats, parent, tone, recalc=not ground_cut or True)


def tuft(name, radii, center, mats, parent, seed=0, spikes=0.35, subdiv=2):
    """Loses Heu/Gras mit Volumen: stacheliger, flacher Haufen, unten am Boden (center = Mitte am Boden)."""
    rng = random.Random(seed)
    dirs, faces = _ico(subdiv)
    pts = []
    for d in dirs:
        k = 1.0 + rng.uniform(-0.12, 0.12)
        if d.y > -0.2 and rng.random() < 0.5:
            k += rng.uniform(0.2, 1.0) * spikes
        p = Vector((center[0] + d.x * radii[0] * k, center[1] + max(d.y, -0.15) * radii[1] * k + 0.15 * radii[1],
                    center[2] + d.z * radii[2] * k))
        p.y = max(p.y, center[1])
        pts.append(p)
    faces = [f for f in faces if not all(pts[i].y <= center[1] + 1e-4 for i in f)]
    trng = random.Random(seed + 5)

    def tone(i, n, c):
        ny = n.y + trng.uniform(-0.15, 0.15)
        return 0 if ny < 0.15 else (2 if ny > 0.7 else 1)
    return mesh(name, [tuple(p) for p in pts], faces, mats, parent, tone)


def twig(name, p0, p1, parent, w=0.04, key="bark_d"):
    return seg(name, p0, p1, w, w, m(key), parent)


# ---------------------------------------------------------------- Bäume

def _trunk(r, rings, sides=6, moss=True):
    rng = random.Random(3)
    bark = [m("bark"), m("bark_d"), m("moss")]

    def tone(f):
        if moss and f.normal.x < -0.4 and f.center.y < 1.2:
            return 2
        return 1 if rng.random() < 0.3 else 0
    return loft("Trunk", rings, (0, 0, 0), bark, r, sides=sides, tone=tone)


def tree_leaf():
    r = lp.empty("Tree_Leaf")
    _trunk(r, [(0.0, 0.3, 0, 0), (0.35, 0.2, 0.02, 0), (1.6, 0.17, 0.08, -0.04), (2.7, 0.15, -0.04, 0.06),
               (3.6, 0.1, 0.0, 0.08)])
    for a, ln in ((25, 0.5), (145, 0.45), (265, 0.42)):
        t = math.radians(a)
        seg("Root", (0.1 * math.cos(t), 0.18, 0.1 * math.sin(t)), (ln * math.cos(t), 0.02, ln * math.sin(t)),
            0.16, 0.11, m("bark_d"), r)
    # Äste unter der Krone, einer abgebrochen
    for p0, p1, w in (((0.06, 2.0, 0.0), (0.85, 2.75, -0.2), 0.11), ((-0.02, 2.2, 0.05), (-0.75, 2.95, 0.4), 0.1),
                      ((0.02, 2.4, 0.08), (0.2, 3.0, 0.85), 0.08), ((0.1, 1.3, 0.0), (0.45, 1.55, -0.3), 0.08)):
        seg("Branch", p0, p1, w, w, m("bark"), r)
    g = greens("leaf")
    foliage("Crown", [((0.0, 3.8, 0.0), (1.4, 1.1, 1.3)), ((0.75, 3.6, 0.35), (0.8, 0.8, 0.8)),
                      ((-0.75, 3.75, -0.35), (0.8, 0.85, 0.8)), ((0.2, 4.45, -0.25), (0.85, 0.8, 0.8)),
                      ((-0.35, 3.5, 0.85), (0.75, 0.7, 0.75)), ((0.55, 3.45, -0.85), (0.75, 0.7, 0.7)),
                      ((-0.4, 4.4, 0.3), (0.7, 0.7, 0.65))],
            g, r, seed=31, subdiv=3, squash=2.85, jag=0.06, spikes=0.14)
    box("COL_Trunk", (0.5, 2.6, 0.5), (0, 1.3, 0), mat("col", "#FF00FF"), r, bevel=0)
    return r


def _pine_tier(name, y, rad, h, n, parent, seed, droop=0.35):
    rng = random.Random(seed)
    off = rng.uniform(0, 2 * math.pi)
    vs = [(0.0, y + h, 0.0)]                                    # 0 Spitze
    for i in range(n):                                          # 1..n Grate
        a = off + 2 * math.pi * i / n
        rr = rad * 0.52 * rng.uniform(0.92, 1.08)
        vs.append((math.cos(a) * rr, y + h * 0.5 + rng.uniform(-0.05, 0.05), math.sin(a) * rr))
    for i in range(n):                                          # n+1.. Rand: Spitze, Kerbe
        a = off + 2 * math.pi * i / n
        rr = rad * rng.uniform(0.9, 1.1)
        vs.append((math.cos(a) * rr, y - droop * rng.uniform(0.8, 1.2), math.sin(a) * rr))
        a2 = a + math.pi / n
        rr2 = rad * 0.7
        vs.append((math.cos(a2) * rr2, y + 0.05, math.sin(a2) * rr2))
    vs.append((0.0, y + h * 0.18, 0.0))                         # Unterseite
    ub = len(vs) - 1
    fs = []
    for i in range(n):
        j = (i + 1) % n
        mi, mj = 1 + i, 1 + j
        ti, ni, tj = 1 + n + 2 * i, 1 + n + 2 * i + 1, 1 + n + 2 * j
        fs += [(0, mi, mj), (mi, ti, ni), (mi, ni, mj), (mj, ni, tj), (ub, ni, ti), (ub, tj, ni)]
    trng = random.Random(seed + 3)

    def tone(i, nn, c):
        if nn.y < -0.2:
            return 3
        k = i % 6
        if k == 2:            # Fläche zur Kerbe: Schatten zwischen den Zweigen
            return 0
        return 2 if (nn.y > 0.55 and trng.random() < 0.6) or k == 1 else 1
    return mesh(name, vs, fs, greens("pine"), parent, tone)


def tree_pine():
    r = lp.empty("Tree_Pine")
    _trunk(r, [(0.0, 0.24, 0, 0), (0.25, 0.17, 0, 0), (1.5, 0.15, 0.02, 0), (5.0, 0.06, 0, 0)], moss=False)
    for a, ln in ((60, 0.38), (200, 0.34), (300, 0.36)):
        t = math.radians(a)
        seg("Root", (0.08 * math.cos(t), 0.14, 0.08 * math.sin(t)), (ln * math.cos(t), 0.02, ln * math.sin(t)),
            0.12, 0.09, m("bark_d"), r)
    seg("Branch", (0.05, 0.95, 0.0), (-0.45, 1.2, 0.2), 0.06, 0.06, m("bark_d"), r)  # trockener Aststummel
    for i, (y, rad, h, n, dr) in enumerate(((1.35, 1.32, 1.45, 9, 0.38), (2.45, 1.1, 1.35, 8, 0.34),
                                            (3.45, 0.85, 1.3, 8, 0.3), (4.4, 0.55, 1.4, 7, 0.22))):
        _pine_tier("Crown", y, rad, h, n, r, seed=50 + i * 11, droop=dr)
    box("COL_Trunk", (0.45, 2.0, 0.45), (0, 1.0, 0), mat("col", "#FF00FF"), r, bevel=0)
    return r


def bush():
    r = lp.empty("Bush")
    g = greens("leaf")
    foliage("Bush", [((0.0, 0.42, 0.0), (0.62, 0.48, 0.55)), ((0.34, 0.52, 0.2), (0.4, 0.45, 0.42)),
                     ((-0.3, 0.38, 0.22), (0.36, 0.36, 0.38)), ((0.15, 0.35, -0.38), (0.42, 0.34, 0.32)),
                     ((-0.2, 0.62, -0.1), (0.38, 0.38, 0.36))],
            g, r, seed=11, subdiv=3, floor=0.0, ground_cut=True, jag=0.07, spikes=0.12, light_up=0.45)
    for p0, p1 in (((0.4, 0.6, 0.1), (0.7, 0.85, 0.05)), ((-0.3, 0.5, -0.25), (-0.58, 0.8, -0.42))):
        twig("Twig", p0, p1, r, w=0.035)
    for x, y, z in ((0.32, 0.93, 0.28),):
        cyl("Flower", 0.06, 0.05, (x, y, z), m("fwhite"), r, verts=5)
    return r


def hedge():
    r = lp.empty("Hedge")
    rng = random.Random(21)
    W, H, D = 1.94, 1.22, 0.72
    xs = [-W / 2 + W * i / 8 for i in range(9)]
    ys = [0.0, 0.32, 0.68, 1.02, H]
    zs = [-D / 2, -D / 6, D / 6, D / 2]
    key, vs = {}, []

    def v(i, j, k):
        if (i, j, k) not in key:
            key[(i, j, k)] = len(vs)
            vs.append([xs[i], ys[j], zs[k]])
        return key[(i, j, k)]
    nx, ny, nz = len(xs) - 1, len(ys) - 1, len(zs) - 1
    fs = []
    for i in range(nx):
        for j in range(ny):
            fs.append((v(i, j, 0), v(i + 1, j, 0), v(i + 1, j + 1, 0), v(i, j + 1, 0)))
            fs.append((v(i, j, nz), v(i, j + 1, nz), v(i + 1, j + 1, nz), v(i + 1, j, nz)))
        for k in range(nz):
            fs.append((v(i, ny, k), v(i + 1, ny, k), v(i + 1, ny, k + 1), v(i, ny, k + 1)))
            fs.append((v(i, 0, k), v(i, 0, k + 1), v(i + 1, 0, k + 1), v(i + 1, 0, k)))
    for j in range(ny):
        for k in range(nz):
            fs.append((v(0, j, k), v(0, j, k + 1), v(0, j + 1, k + 1), v(0, j + 1, k)))
            fs.append((v(nx, j, k), v(nx, j + 1, k), v(nx, j + 1, k + 1), v(nx, j, k + 1)))
    # unregelmäßig geschnitten: Oberkante wellig, obere Kante abgerundet, Seiten ausgebeult
    tops = [rng.uniform(-0.09, 0.06) for _ in xs]
    bulge = [rng.uniform(-0.03, 0.02) for _ in xs]
    for (i, j, k), n in key.items():
        p = vs[n]
        if j == 0:
            p[0] += rng.uniform(-0.02, 0.02)
            p[2] *= 0.94
            continue
        p[0] += rng.uniform(-0.035, 0.035) if 0 < i < nx else (-0.05 if i == 0 else 0.05) * (j / ny)
        side = 1 if p[2] > 0 else -1
        if k in (0, nz):
            p[2] += side * (bulge[i] + rng.uniform(-0.025, 0.025))
        if j == ny:
            p[1] += tops[i] + rng.uniform(-0.02, 0.02)
            if k in (0, nz):
                p[2] -= side * 0.09
                p[1] -= 0.06
            if i in (0, nx):
                p[0] -= (0.09 if i == nx else -0.09)
        elif j == ny - 1:
            p[1] += tops[i] * 0.4
        if i in (0, nx) and j == ny:
            p[1] -= 0.04
    bm_faces = fs
    gaps = {(2, 1, "f"), (6, 2, "b"), (5, 0, "f")}

    def tone_hedge(idx, n, c):
        if n.y < -0.5:
            return 3
        if c.y < 0.3:
            return 0
        if n.y > 0.6:
            return 2 if rng.random() < 0.7 else 1
        if c.y > ys[-2] + 0.05 and n.y > 0.2:
            return 2
        return 0 if rng.random() < 0.18 else 1
    o = mesh("Hedge", [tuple(p) for p in vs], bm_faces, greens("hedge"), r, tone_hedge)
    # Lücken (dunkel, eingedrückt) und vorstehende Büschel
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    front = [f for f in bm.faces if abs(_un(f.normal).z) > 0.7 and 0.3 < _un(f.calc_center_median()).y < 1.05]
    rng2 = random.Random(5)
    rng2.shuffle(front)
    gap_faces, bump_faces = front[:3], front[3:9]
    res = bmesh.ops.inset_individual(bm, faces=gap_faces, thickness=0.06, depth=-0.14)
    for f in gap_faces:
        f.material_index = 3
    ext = bmesh.ops.extrude_discrete_faces(bm, faces=bump_faces)
    for f in ext["faces"]:
        nrm = f.normal.copy()
        cen = f.calc_center_median()
        for vv in f.verts:
            vv.co = cen + (vv.co - cen) * 0.8 + nrm * rng2.uniform(0.03, 0.05)
        f.material_index = 2 if rng2.random() < 0.5 else 1
    del res
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    for p0, p1 in (((-0.5, 1.15, 0.05), (-0.62, 1.42, 0.12)), ((0.35, 1.2, -0.1), (0.5, 1.45, -0.18)),
                   ((0.8, 1.05, 0.25), (0.95, 1.28, 0.42))):
        twig("Twig", p0, p1, r, w=0.03)
    box("COL_Hedge", (2.0, 1.2, 0.8), (0, 0.6, 0), mat("col", "#FF00FF"), r, bevel=0)
    return r


def Tree_Fallen(r):
    g = bev.grp("Log", r)
    cyl("Trunk", 0.35, 4.0, (0, 0.36, 0), [m("bark"), m("bark_d"), m("moss")], g, verts=7, r2=0.24, bevel=0.03,
        rot=(0, 0, -90), tone=lambda f: 2 if f.normal.y > 0.6 and f.center.y < -0.5 else (1 if f.index % 3 == 0 else 0))
    # Wurzelteller mit Erde und Wurzeln, am dicken Ende
    rng = random.Random(9)
    tuft("Roots", (0.22, 0.62, 0.62), (-2.15, 0.0, 0.0), [m("bark_d"), m("soil"), m("soil_l")], g, seed=14, spikes=0.3, subdiv=1)
    for a in range(20, 360, 90):
        t = math.radians(a + rng.uniform(-15, 15))
        seg("Root", (-2.05, max(0.08, 0.4 + 0.35 * math.sin(t)), 0.35 * math.cos(t)),
            (-2.35, max(0.06, 0.4 + 0.7 * math.sin(t)), 0.72 * math.cos(t)), 0.09, 0.09, m("bark_d"), g)
    seg("Branch", (0.9, 0.5, 0.05), (1.5, 1.15, 0.55), 0.12, 0.12, m("bark"), g)
    seg("Branch", (-0.3, 0.55, 0), (0.05, 1.05, -0.6), 0.1, 0.1, m("bark"), g)
    seg("Branch", (-1.0, 0.3, 0.25), (-0.6, 0.1, 0.75), 0.08, 0.08, m("bark_d"), g)
    foliage("Crown", [((2.15, 0.62, 0.0), (0.85, 0.62, 0.85)), ((2.55, 0.5, 0.45), (0.5, 0.45, 0.45)),
                      ((1.75, 0.75, -0.4), (0.55, 0.5, 0.5))],
            [m("leaf_d"), m("leaf"), m("leaf_l"), m("leaf_dd")], g, seed=61, subdiv=3, floor=0.0, ground_cut=True,
            spikes=0.22)
    foliage("Crown", [((1.35, 1.2, 0.7), (0.55, 0.5, 0.55)), ((1.6, 1.05, 0.9), (0.4, 0.38, 0.4))],
            [m("leaf_d"), m("leaf"), m("dry_l"), m("leaf_dd")], g, seed=63, subdiv=2, spikes=0.2)
    box("COL_Trunk", (4.0, 0.8, 0.7), (0, 0.4, 0), mat("col", "#FF00FF"), r, bevel=0)


def Planter_Overgrown(r):
    cc = [m("conc"), m("conc_d"), m("conc_l")]
    box("Box", (1.2, 0.45, 0.5), (0, 0.225, 0), cc, r, bevel=0.03,
        tone=lambda f: 1 if f.center.y < -0.12 else (2 if f.normal.y > 0.5 else 0))
    box("Deco_Chip", (0.18, 0.12, 0.08), (0.48, 0.42, 0.24), m("conc_d"), r, bevel=0.01, rot_y=20)
    box("Deco_Soil", (1.1, 0.04, 0.4), (0, 0.45, 0), m("soil"), r, bevel=0)
    foliage("Plant", [((-0.3, 0.68, 0.0), (0.33, 0.3, 0.28)), ((0.18, 0.78, 0.02), (0.36, 0.34, 0.3)),
                      ((0.45, 0.64, -0.02), (0.24, 0.22, 0.24)), ((-0.05, 0.62, 0.12), (0.3, 0.2, 0.22))],
            [m("plant_d"), m("plant"), m("plant_l"), m("leaf_dd")], r, seed=41, subdiv=3, floor=0.44,
            ground_cut=True, spikes=0.25)
    for p0, p1 in (((-0.58, 0.46, 0.24), (-0.63, 0.1, 0.27)), ((0.3, 0.46, 0.25), (0.36, 0.14, 0.27)),
                   ((-0.1, 0.46, -0.25), (-0.15, 0.24, -0.27))):
        seg("Vine", p0, p1, 0.06, 0.035, m("plant"), r)
    for x, y, z, k in ((-0.22, 0.97, 0.1, "fyel"), (0.25, 1.1, 0.0, "fred"), (0.5, 0.84, 0.08, "fred"),
                       (-0.45, 0.88, -0.08, "fwhite")):
        cyl("Flower", 0.06, 0.05, (x, y, z), m(k), r, verts=5)


def veg_bed():
    r = lp.empty("VegBed")
    wood = [m("wood"), m("wood_d"), m("wood_l")]
    tw = lambda f: 2 if f.normal.y > 0.5 else (1 if f.center.y < -0.08 else 0)
    for z, rz in ((-0.55, 0), (0.55, 1.5)):
        box("Frame", (2.0, 0.28, 0.1), (0, 0.14, z), wood, r, bevel=0.02, rot=(0, 0, rz), tone=tw)
    for x in (-0.95, 0.95):
        box("Frame", (0.1, 0.28, 1.0), (x, 0.14, 0), wood, r, bevel=0.02, tone=tw)
    for x, z in ((-0.95, -0.55), (0.95, 0.55)):
        box("Post", (0.12, 0.34, 0.12), (x, 0.17, z), m("wood_d"), r, bevel=0.02)
    box("Soil", (1.85, 0.06, 1.05), (0, 0.27, 0), [m("soil"), m("soil_l")], r, bevel=0,
        tone=lambda f: 0)
    for x in (-0.6, 0.0, 0.6):
        box("Deco_Row", (0.5, 0.04, 0.9), (x, 0.31, 0), m("soil_l"), r, bevel=0.01, taper=0.7)
    # Kohl, Salat, Möhrengrün
    for i, (x, z, rad, k) in enumerate(((-0.62, -0.25, 0.2, "cabbage"), (-0.62, 0.25, 0.18, "plant"),
                                        (0.0, -0.25, 0.19, "plant"), (0.0, 0.25, 0.2, "cabbage"),
                                        (0.6, -0.22, 0.16, "plant_l"), (0.6, 0.26, 0.17, "plant"))):
        _rosette("Plant", (x, 0.3, z), rad, [m("plant_d"), m(k), m("plant_l")], r, seed=80 + i)
    seg("Stake", (0.82, 0.28, -0.42), (0.85, 0.58, -0.44), 0.025, 0.025, m("wood_l"), r)
    seg("Stake", (-0.84, 0.28, 0.42), (-0.86, 0.55, 0.45), 0.025, 0.025, m("wood_l"), r)
    return r


def _rosette(name, c, rad, mats, parent, seed=0, n=5):
    rng = random.Random(seed)
    off = rng.uniform(0, 6.28)
    vs = [(c[0], c[1] + rad * 1.3, c[2])]
    for i in range(n):
        a = off + 2 * math.pi * i / n
        rr = rad * rng.uniform(0.95, 1.15)
        vs.append((c[0] + math.cos(a) * rr, c[1] + rad * 0.55, c[2] + math.sin(a) * rr))
        a2 = a + math.pi / n
        vs.append((c[0] + math.cos(a2) * rad * 0.55, c[1] + rad * 0.85, c[2] + math.sin(a2) * rad * 0.55))
    vs.append((c[0], c[1], c[2]))
    b = len(vs) - 1
    fs = []
    for i in range(2 * n):
        j = (i + 1) % (2 * n)
        fs += [(0, 1 + i, 1 + j), (b, 1 + j, 1 + i)]

    def tone(i, nn, cc):
        return 0 if nn.y < 0.1 else (2 if i % 4 == 0 else 1)
    return mesh(name, vs, fs, mats, parent, tone)


# ---------------------------------------------------------------- Heu (Valeria)

def _round_bale(parent, center, rad, length, axis_rot, seed=0):
    hay = [m("hay"), m("hay_d"), m("hay_l")]
    cyl("Bale", rad, length, center, hay, parent, verts=12, bevel=0.07, rot=axis_rot,
        tone=lambda f: 1 if abs(f.normal.x) > 0.9 else (2 if f.index % 3 == 0 else 0))
    for dx in (-0.32, 0.32):
        cyl("Net", rad + 0.012, 0.05, (center[0] + dx, center[1], center[2]), m("twine"), parent, verts=12, caps=False,
            rot=axis_rot)
    for s in (-1, 1):
        cyl("Swirl", rad * 0.5, 0.03, (center[0] + s * length / 2, center[1], center[2]), m("hay_d"), parent, verts=8,
            rot=axis_rot)


def hay_bale():
    r = lp.empty("HayBale")
    _round_bale(r, (0, 0.7, 0), 0.7, 1.2, (0, 0, 90))
    hm = [m("hay_d"), m("hay"), m("hay_l")]
    tuft("LooseHay", (0.26, 0.16, 0.22), (0.22, 0.0, 0.5), hm, r, seed=3)
    tuft("LooseHay", (0.22, 0.12, 0.2), (-0.25, 0.0, -0.5), hm, r, seed=4)
    tuft("LooseHay", (0.3, 0.12, 0.2), (0.0, 1.36, 0.08), hm, r, seed=6, spikes=0.5)
    for p0, p1 in (((0.55, 1.1, 0.25), (0.66, 1.22, 0.4)), ((-0.5, 0.4, 0.6), (-0.58, 0.28, 0.68))):
        seg("Straw", p0, p1, 0.02, 0.02, m("hay_l"), r)
    box("COL_Bale", (1.2, 1.4, 1.4), (0, 0.7, 0), mat("col", "#FF00FF"), r, bevel=0)
    return r


def haystack():
    r = lp.empty("Haystack")
    hay = [m("hay"), m("hay_d")]
    end = lambda f: 1 if abs(f.normal.x) > 0.9 else 0
    for (x, y, z), ry, mk in (((-0.62, 0.45, 0.0), 2, "hay"), ((0.62, 0.45, 0.02), -3, "hay_l"),
                              ((0.02, 1.33, -0.02), 4, "hay")):
        b = bev.grp("Bale_Pivot", r, (x, y, z), rot_y=ry)
        box("Bale", (1.18, 0.88, 0.94), (0, 0, 0), [m(mk), m("hay_d")], b, bevel=0.04, tone=end)
        for dx in (-0.3, 0.3):
            box("Twine", (0.035, 0.9, 0.96), (dx, 0, 0), m("twine"), b, bevel=0)
    hm = [m("hay_d"), m("hay"), m("hay_l")]
    tuft("LooseHay", (0.4, 0.12, 0.3), (0.05, 1.74, 0.0), hm, r, seed=8, spikes=0.5)
    tuft("LooseHay", (0.28, 0.16, 0.2), (-1.0, 0.0, 0.3), hm, r, seed=9)
    tuft("LooseHay", (0.3, 0.18, 0.2), (1.0, 0.0, -0.28), hm, r, seed=10)
    box("COL_Bales", (2.5, 1.8, 1.0), (0, 0.9, 0), mat("col", "#FF00FF"), r, bevel=0)
    return r


PROPS = {
    "tree_leaf": tree_leaf, "tree_pine": tree_pine, "bush": bush, "hedge": hedge, "Tree_Fallen": Tree_Fallen,
    "Planter_Overgrown": Planter_Overgrown, "veg_bed": veg_bed, "hay_bale": hay_bale, "haystack": haystack,
}
BUDGET = {"Bush": 350, "Hedge": 400}
