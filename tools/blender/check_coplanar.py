"""Finds the faces that flicker in the game: near-coplanar faces of two different parts that overlap (z-fighting), and
parts that touch nothing (floating). Works on the separate parts, so call it before they are joined.

    from check_coplanar import coplanar, floating
    coplanar([o for o in root.children_recursive if o.type == 'MESH'])   # [] = clean
"""
import math

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def _triangles(o):
    """World space triangles (a, b, c, normal) of the object."""
    me, mw = o.data, o.matrix_world
    me.calc_loop_triangles()
    co = [mw @ v.co for v in me.vertices]
    out = []
    for t in me.loop_triangles:
        a, b, c = (co[i] for i in t.vertices)
        n = (b - a).cross(c - a)
        if n.length > 1e-10:
            out.append((a, b, c, n.normalized()))
    return out


def _clip_area(p, q):
    """Area that two triangles in 2D share (Sutherland-Hodgman)."""
    def cross(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    if cross(*q) < 0:
        q = q[::-1]
    poly = list(p)
    for i in range(3):
        a, b = q[i], q[(i + 1) % 3]
        old, poly = poly, []
        for k in range(len(old)):
            s, e = old[k - 1], old[k]
            ds, de = cross(a, b, s), cross(a, b, e)
            if (ds < 0) != (de < 0):
                t = ds / (ds - de)
                poly.append((s[0] + (e[0] - s[0]) * t, s[1] + (e[1] - s[1]) * t))
            if de >= 0:
                poly.append(e)
        if len(poly) < 3:
            return 0.0
    return abs(sum(poly[k - 1][0] * poly[k][1] - poly[k][0] * poly[k - 1][1] for k in range(len(poly)))) / 2


def coplanar(objects, dist=0.0015, angle=2.0, min_area=2e-6):
    """[(name a, name b, shared area in mm2, place), ...] for every pair of parts with such faces, biggest first.
    dist: metres between the faces, angle: degrees between them (facing the same or the opposite way)."""
    bpy.context.view_layer.update()
    limit = math.cos(math.radians(angle))
    parts = []
    for o in objects:
        tris = _triangles(o)
        if tris:
            pts = [p for t in tris for p in t[:3]]
            parts.append((o.name, tris, [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]))
    found = []
    for i, (na, ta, lo_a, hi_a) in enumerate(parts):
        for nb, tb, lo_b, hi_b in parts[i + 1:]:
            if any(lo_a[k] > hi_b[k] + dist or lo_b[k] > hi_a[k] + dist for k in range(3)):
                continue
            area, place = 0.0, None
            for a, b, c, n in ta:
                u = n.orthogonal().normalized()
                v = n.cross(u)
                flat = [((p - a).dot(u), (p - a).dot(v)) for p in (a, b, c)]
                for d, e, f, m in tb:
                    # all three corners near the plane: a tilted face that only crosses it does not count
                    if abs(n.dot(m)) < limit or max(abs((p - a).dot(n)) for p in (d, e, f)) > dist * 2 \
                            or abs(((d + e + f) / 3 - a).dot(n)) > dist:
                        continue
                    s = _clip_area(flat, [((p - a).dot(u), (p - a).dot(v)) for p in (d, e, f)])
                    if s > 0:
                        area += s
                        place = (d + e + f) / 3
            if area > min_area:
                found.append((na, nb, round(area * 1e6, 1), tuple(round(x, 3) for x in place)))
    return sorted(found, key=lambda f: -f[2])


def floating(objects):
    """Names of the parts that are not connected (through other parts) to the biggest group."""
    bpy.context.view_layer.update()
    trees = []
    for o in objects:
        verts = [o.matrix_world @ v.co for v in o.data.vertices]
        trees.append((o.name, BVHTree.FromPolygons(verts, [tuple(p.vertices) for p in o.data.polygons])))
    group = list(range(len(trees)))
    for i in range(len(trees)):
        for j in range(i + 1, len(trees)):
            if group[i] != group[j] and trees[i][1].overlap(trees[j][1]):
                old, new = group[j], group[i]
                group = [new if g == old else g for g in group]
    if not group:
        return []
    main = max(set(group), key=group.count)
    return [trees[i][0] for i, g in enumerate(group) if g != main]
