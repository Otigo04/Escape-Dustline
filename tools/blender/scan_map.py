"""Finds what looks wrong on a map: pieces that stand in each other, surfaces that flicker (two different ones in one
plane) and pieces that float. Reads what ClipScan.cs wrote while the map was built (ClipScan.Folder must be set).

    blender -b --factory-startup --python tools/blender/scan_map.py -- FOLDER Forest [--depth 0.08] [--out report.txt]
"""
import argparse
import collections
import math
import sys

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ap = argparse.ArgumentParser()
ap.add_argument("folder")
ap.add_argument("map")
ap.add_argument("--depth", type=float, default=0.08, help="meters one piece must reach into the other")
ap.add_argument("--plane", type=float, default=0.001, help="meters between two surfaces that flicker")
ap.add_argument("--out")
args = ap.parse_args(sys.argv[sys.argv.index("--") + 1:])
# towards the camera of the game: it looks from -x/-z
CAMERA = np.array([-0.5, 0.707, -0.5])
CAMERA /= np.linalg.norm(CAMERA)


class Piece:
    pass


def load(name):
    data = np.fromfile(f"{args.folder}/{name}.bin", dtype=np.float32).reshape(-1, 12)
    pieces, materials = [], {}
    for line in open(f"{args.folder}/{name}.tsv", encoding="utf8"):
        c = line.rstrip("\n").split("\t")
        if c[0] == "M":
            materials[int(c[1])] = c[2]
            continue
        p = Piece()
        p.kind, p.name, p.variant = c[1], c[2], c[6]
        p.at = tuple(float(v) for v in c[3:6])
        rows = data[int(c[7]):int(c[7]) + int(c[8])]
        p.tris = rows[:, :9].reshape(-1, 3, 3).astype(np.float64)
        p.look = rows[:, 9:]
        p.low, p.high = p.tris.min((0, 1)), p.tris.max((0, 1))
        p.tree = None
        pieces.append(p)
    return pieces, materials


def bvh(p):
    if p.tree is None:
        points = p.tris.reshape(-1, 3)
        p.tree = BVHTree.FromPolygons(points.tolist(), np.arange(len(points)).reshape(-1, 3).tolist(), all_triangles=True)
    return p.tree


def inside(tree, point):
    """Odd number of walls in two directions."""
    for way in (Vector((0.31, 0.93, 0.19)).normalized(), Vector((-0.57, 0.11, 0.81)).normalized()):
        n, at = 0, Vector(point)
        while n < 60:
            hit = tree.ray_cast(at, way)
            if hit[0] is None:
                break
            n += 1
            at = hit[0] + way * 1e-4
        if n % 2 == 0:
            return False
    return True


def reach(a, b):
    """How deep the surface of a lies in b, and where."""
    points = np.concatenate([a.tris.reshape(-1, 3), a.tris.mean(1), (a.tris[:, 0] + a.tris[:, 1]) / 2, (a.tris[:, 1] + a.tris[:, 2]) / 2])
    points = np.unique(points.round(3), axis=0)
    points = points[((points > b.low) & (points < b.high)).all(1)]
    if len(points) > 300:
        points = points[np.random.default_rng(1).choice(len(points), 300, replace=False)]
    best, where, tree, count = 0.0, None, bvh(b), 0
    for q in points:
        if inside(tree, q):
            count += 1
            near = tree.find_nearest(Vector(q))
            if near[3] is not None and near[3] > best:
                best, where = near[3], q
    return best, where, count


def pairs(pieces, margin=0.0, cell=6.0):
    cells, seen = collections.defaultdict(list), set()
    for i, p in enumerate(pieces):
        for x in range(int(p.low[0] // cell), int(p.high[0] // cell) + 1):
            for z in range(int(p.low[2] // cell), int(p.high[2] // cell) + 1):
                cells[x, z].append(i)
    for group in cells.values():
        for n, i in enumerate(group):
            for k in group[n + 1:]:
                if (i, k) not in seen:
                    seen.add((i, k))
                    a, b = pieces[i], pieces[k]
                    if (a.low < b.high + margin).all() and (b.low < a.high + margin).all():
                        yield a, b


out = open(args.out, "w", encoding="utf8") if args.out else sys.stdout


def say(text):
    print(text, file=out)


def label(p):
    return f"{p.kind} {p.name} ({p.at[0]:.1f}, {p.at[1]:.2f}, {p.at[2]:.1f})" + (f" [variant {p.variant}]" if p.variant else "")


# ----- pieces in pieces -----
pieces, _ = load(args.map + "_pieces")
found = []
for a, b in pairs(pieces):
    if a.kind == b.kind == "tree":
        continue
    if not bvh(a).overlap(bvh(b)):
        # nothing crosses: all of it may still be swallowed
        small = a if np.prod(a.high - a.low) < np.prod(b.high - b.low) else b
        big = b if small is a else a
        if not inside(bvh(big), small.tris.mean((0, 1))):
            continue
        found.append((9.0, small.tris.mean((0, 1)), a, b, 0))
        continue
    da, wa, na = reach(a, b)
    db, wb, nb = reach(b, a)
    depth, where = (da, wa) if da >= db else (db, wb)
    if depth >= args.depth:
        found.append((depth, where, a, b, na + nb))
found.sort(key=lambda f: -f[0])
say(f"## CLIPPING: {len(found)} pairs deeper than {args.depth} m (9.00 = all of it inside)")
for depth, where, a, b, _ in found:
    say(f"{depth:.2f} m at ({where[0]:.1f}, {where[1]:.2f}, {where[2]:.1f}): {label(a)} <> {label(b)}")

# ----- floating -----
scene, materials = load(args.map + "_scene")
everything = Piece()
everything.tris, everything.tree = np.concatenate([p.tris for p in scene]), None
world = bvh(everything)
say("\n## FLOATING: lowest points with nothing within 6 cm below or around")
for p in pieces:
    if p.kind in ("building", "tree"):
        continue
    points = p.tris.reshape(-1, 3)
    low = points[points[:, 1] < p.low[1] + 0.02]
    gaps = []
    for q in np.unique(low.round(2), axis=0)[:12]:
        hit = world.ray_cast(Vector((q[0], q[1] - 0.003, q[2])), Vector((0, -1, 0)))
        gaps.append(hit[3] if hit[0] is not None else 99.0)
    if gaps and min(gaps) > 0.06:
        say(f"{min(gaps):.2f} m above the next surface: {label(p)}")

# ----- flicker -----
owner = np.concatenate([np.full(len(p.tris), i) for i, p in enumerate(scene)])
look = np.concatenate([p.look for p in scene])
tris = everything.tris
normal = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
size = np.linalg.norm(normal, axis=1)
keep = size > 2e-3
normal[keep] /= size[keep, None]
keep &= normal @ CAMERA > 0.05
ids = np.nonzero(keep)[0]
low, high = tris[ids].min(1), tris[ids].max(1)
buckets = collections.defaultdict(list)
WIDE = 0.02
for n, i in enumerate(ids):
    key = tuple(np.round(normal[i] * 25).astype(int))
    x0, x1, z0, z1 = (int(v // 3) for v in (low[n][0], high[n][0], low[n][2], high[n][2]))
    if (x1 - x0) * (z1 - z0) > 400:
        # the ground of the whole map, looked at below
        continue
    for x in range(x0, x1 + 1):
        for z in range(z0, z1 + 1):
            # the plane as seen from this cell: from the middle of the map a tiny error of the normal makes centimeters
            off = float(normal[i] @ (tris[i, 0] - (x * 3 + 1.5, 0.0, z * 3 + 1.5))) / WIDE
            slab = math.floor(off)
            for s in ({slab, slab + 1} if off - slab > 0.5 else {slab, slab - 1}):
                buckets[key + (s, x, z)].append(n)


def flat(t, n):
    u = np.cross(n, [0.0, 1.0, 0.0] if abs(n[1]) < 0.9 else [1.0, 0.0, 0.0])
    u /= np.linalg.norm(u)
    v = np.cross(n, u)
    return np.stack([t @ u, t @ v], 1)


def area(poly):
    x, y = poly[:, 0], poly[:, 1]
    return 0.5 * float(np.dot(x, np.roll(y, -1)) - np.dot(y, np.roll(x, -1)))


def shared(p, q):
    if area(q) < 0:
        q = q[::-1]
    poly = [tuple(v) for v in p]
    for i in range(3):
        a, b = q[i], q[(i + 1) % 3]
        old, poly = poly, []
        side = [(b[0] - a[0]) * (v[1] - a[1]) - (b[1] - a[1]) * (v[0] - a[0]) for v in old]
        for k in range(len(old)):
            s, e, ds, de = old[k - 1], old[k], side[k - 1], side[k]
            if (ds >= 0) != (de >= 0):
                t = ds / (ds - de)
                poly.append((s[0] + (e[0] - s[0]) * t, s[1] + (e[1] - s[1]) * t))
            if de >= 0:
                poly.append(e)
        if len(poly) < 3:
            return 0.0
    return abs(area(np.array(poly)))


done, spots = set(), {}
for group in buckets.values():
    if len(group) < 2:
        continue
    g = np.array(group)
    for n, i in enumerate(g):
        rest = g[n + 1:]
        if not len(rest):
            break
        rest = rest[(np.abs((tris[ids[rest], 0] - tris[ids[i], 0]) @ normal[ids[i]]) < args.plane) & (low[rest] < high[i] + 0.01).all(1) & (high[rest] > low[i] - 0.01).all(1)]
        for k in rest:
            if (i, k) in done:
                continue
            done.add((i, k))
            a, b = ids[i], ids[k]
            if normal[a] @ normal[b] < 0.9995 or np.abs(look[a] - look[b]).max() < 0.004:
                continue
            both = shared(flat(tris[a], normal[a]), flat(tris[b], normal[a]))
            if both < 0.004:
                continue
            at = (np.maximum(low[i], low[k]) + np.minimum(high[i], high[k])) / 2
            spot = spots.setdefault((min(owner[a], owner[b]), max(owner[a], owner[b]), int(at[0] // 1.5), int(at[2] // 1.5)), [0.0, at, set(), normal[a], 9.0])
            spot[0] += both
            spot[2] |= {materials[int(look[a][0])], materials[int(look[b][0])]}
            spot[4] = min(spot[4], abs((tris[b].mean(0) - tris[a, 0]) @ normal[a]))
rows = []
for (i, k, _, _), (size_, at, names, n, gap) in spots.items():
    # seen from the game, or behind something (roofs turn see-through)
    hidden = world.ray_cast(Vector(at + n * 0.03), Vector(CAMERA))[0] is not None
    near = min((np.linalg.norm((p.low + p.high)[[0, 2]] / 2 - at[[0, 2]]), p.name) for p in pieces if (p.low[[0, 2]] < at[[0, 2]] + 0.3).all() and (p.high[[0, 2]] > at[[0, 2]] - 0.3).all() and p.kind != "tree") if any((p.low[[0, 2]] < at[[0, 2]] + 0.3).all() and (p.high[[0, 2]] > at[[0, 2]] - 0.3).all() and p.kind != "tree" for p in pieces) else (0, "ground")
    rows.append((hidden, -size_, at, scene[i].name, scene[k].name, names, near[1], gap, n))
rows.sort(key=lambda r: (r[0], r[1]))
say(f"\n## FLICKER: {len(rows)} spots, {sum(not r[0] for r in rows)} of them in plain sight")
for hidden, size_, at, a, b, names, near, gap, n in rows:
    face = "top" if n[1] > 0.9 else "side"
    say(f"{-size_:.2f} m2 {face} at ({at[0]:.1f}, {at[1]:.2f}, {at[2]:.1f}){' covered' if hidden else ''}, {gap * 1000:.0f} mm apart, near {near}: {a} <> {b} ({', '.join(sorted(names))})")
if args.out:
    out.close()
