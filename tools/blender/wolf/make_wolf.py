"""The wolves of Blackpine Forest: model, skeleton, colours and moves. Headless:

    blender -b --factory-startup --python tools/blender/wolf/make_wolf.py -- [export] [check] [sheets] [look] [only=Run,Leap]

export  Assets/_Project/Art/Models/Forest/Animals/Forest_Wolf.fbx (mesh, skeleton, clips) and the colours Wolf_Grey.png,
        Wolf_Alpha.png, Wolf_Hound.png (one small palette each); the collar of the hound is a second mesh, "Collar".
        Then in Unity: Dustline > Build Wolves
check   triangles, sliding and sinking paws, overstretched legs
sheets  docs/devlog/forest/wolf_moves_*.png, eight pictures of each move; look: wolf_look.png, the three of them
Everything is given as (f, s, z): metres to the front, to its left, up. Blender: the wolf looks to -Y, its left is +X.
The strides below have to match Scripts/Raid/Forest/WolfVisual.cs, the times WolfRules.cs (WolfTests compares them).
"""
import math
import os
import random
import sys

import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Forest", "Animals")
DOCS = os.path.join(ROOT, "docs", "devlog", "forest")
FPS = 60
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
ONLY = next((a[5:].split(",") for a in args if a.startswith("only=")), None)


def V(f, s, z):
    return Vector((s, -f, z))


# ---------------- skeleton ----------------
# head of every bone in the rest pose, and its parent
BONES = {
    "Hips": (None, (-0.40, 0, 0.76)), "Spine": ("Hips", (-0.14, 0, 0.78)), "Chest": ("Spine", (0.14, 0, 0.78)),
    "Neck": ("Chest", (0.42, 0, 0.86)), "Head": ("Neck", (0.64, 0, 1.03)), "Jaw": ("Head", (0.74, 0, 0.985)),
    "Tail1": ("Hips", (-0.56, 0, 0.78)), "Tail2": ("Tail1", (-0.70, 0, 0.66)), "Tail3": ("Tail2", (-0.80, 0, 0.50)),
}
for _s, _n in ((1, "L"), (-1, "R")):
    BONES.update({
        "Ear" + _n: ("Head", (0.66, 0.085 * _s, 1.16)),
        "FUpper" + _n: ("Chest", (0.31, 0.125 * _s, 0.75)), "FLower" + _n: ("FUpper" + _n, (0.17, 0.135 * _s, 0.50)), "FPaw" + _n: ("FLower" + _n, (0.26, 0.13 * _s, 0.17)),
        "BUpper" + _n: ("Hips", (-0.40, 0.115 * _s, 0.72)), "BLower" + _n: ("BUpper" + _n, (-0.27, 0.13 * _s, 0.47)), "BPaw" + _n: ("BLower" + _n, (-0.54, 0.12 * _s, 0.25)),
    })
HEAD0 = {n: V(*p) for n, (_, p) in BONES.items()}
PARENT = {n: p for n, (p, _) in BONES.items()}
# the ball of the foot, where it stands
TOE = {"FL": V(0.31, 0.13, 0.035), "FR": V(0.31, -0.13, 0.035), "BL": V(-0.46, 0.12, 0.035), "BR": V(-0.46, -0.12, 0.035)}
TIP = {"Jaw": V(1.0, 0, 0.94), "Tail3": V(-0.86, 0, 0.30), "EarL": V(0.62, 0.10, 1.30), "EarR": V(0.62, -0.10, 1.30), "Head": V(1.06, 0, 1.0),
       "FPawL": V(0.36, 0.13, 0.03), "FPawR": V(0.36, -0.13, 0.03), "BPawL": V(-0.41, 0.12, 0.03), "BPawR": V(-0.41, -0.12, 0.03)}

# ---------------- colours ----------------
# one row of 9 cells per animal
KEYS = ["back", "coat", "flank", "belly", "dark", "nose", "eye", "tongue", "leg"]
COLOURS = {
    "Grey": ["#4A4F57", "#6B717A", "#8E949B", "#C9CBC9", "#33363C", "#17181A", "#FFB53A", "#8E3B3B", "#A3A19B"],
    "Alpha": ["#78808B", "#A7ADB5", "#CFD3D6", "#EDEEEC", "#5F6670", "#1B1C1F", "#8FE3FF", "#9A4444", "#C3C5C6"],
    "Hound": ["#1D1B1C", "#2B2827", "#3E3732", "#7A4E2F", "#141314", "#0C0C0D", "#FF7A2E", "#8E3B3B", "#6A4229"],
}


def rgb(h):
    return tuple(int(h[i:i + 2], 16) / 255 for i in (1, 3, 5))


# ---------------- mesh ----------------
class Mesh:
    def __init__(self):
        self.v, self.w, self.f, self.c = [], [], [], []

    def vert(self, p, w):
        self.v.append(p)
        self.w.append(w if isinstance(w, dict) else {w: 1.0})
        return len(self.v) - 1

    def face(self, idx, col, away):
        """away: a point behind the face, inside the body. The front of the face looks away from it."""
        idx = tuple(idx)
        pts = [self.v[i] for i in idx]
        mid = sum(pts, Vector()) / len(pts)
        normal = Vector()
        for a, b in zip(pts, pts[1:] + pts[:1]):
            normal += (a - mid).cross(b - mid)
        self.f.append(idx if normal.dot(mid - away) >= 0 else idx[::-1])
        self.c.append(col)

    def middle(self, *rings):
        ids = [i for r in rings for i in r]
        return sum((self.v[i] for i in ids), Vector()) / len(ids)

    def loft(self, rings, col, cap=(True, True)):
        """rings: lists of vertex ids of equal length. col(ring, side)."""
        n = len(rings[0])
        for r in range(len(rings) - 1):
            for i in range(n):
                j = (i + 1) % n
                self.face((rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i]), col(r, i), self.middle(rings[r], rings[r + 1]))
        if cap[0]:
            self.face(rings[0], col(0, 0), self.middle(rings[1]))
        if cap[1]:
            self.face(rings[-1], col(len(rings) - 2, 0), self.middle(rings[-2]))


def lerpw(a, b, t):
    t = max(0.0, min(1.0, t))
    return {a: 1.0} if t < 0.02 else {b: 1.0} if t > 0.98 else {a: 1 - t, b: t}


def ring(m, centre, half_w, up, down, w, tilt=0.0, n=8, s0=0.0, square=0.0):
    """A ring across the body: angle 0 on top, to its left first; tilt leans the top backwards (degrees)."""
    f, z = centre
    t = math.radians(tilt)
    out = []
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = math.sin(a), math.cos(a)
        k = 1 + square * abs(x * y) * 1.2
        h = y * (up if y > 0 else down) * k
        out.append(m.vert(V(f - math.sin(t) * h, s0 + x * half_w * k, z + math.cos(t) * h), w))
    return out


def spine_w(f):
    if f < -0.27:
        return lerpw("Hips", "Spine", (f + 0.40) / 0.26 * 0.5)
    if f < 0.0:
        return lerpw("Hips", "Spine", 0.25 + (f + 0.27) / 0.27 * 0.75)
    if f < 0.28:
        return lerpw("Spine", "Chest", 0.15 + f / 0.28 * 0.85)
    return {"Chest": 1.0}


def build_mesh():
    m = Mesh()
    rnd = random.Random(4)

    # trunk: f, z of the middle, half width, up, down
    body = [(-0.60, .75, .045, .045, .06), (-0.55, .745, .105, .115, .13), (-0.42, .735, .15, .165, .165), (-0.22, .735, .135, .155, .14), (-0.02, .725, .15, .165, .175),
            (0.16, .72, .172, .19, .225), (0.32, .73, .178, .215, .235), (0.45, .78, .150, .215, .20)]
    rings = [ring(m, (f, z), w, u, d, spine_w(f)) for f, z, w, u, d in body]
    rings.append(ring(m, (0.55, .885), .128, .185, .165, {"Chest": .35, "Neck": .65}, tilt=32))
    rings.append(ring(m, (0.645, .985), .115, .14, .13, {"Neck": .6, "Head": .4}, tilt=38))

    def coat(r, i):
        if i in (0, 7):
            return "back"
        if i in (1, 6):
            return "back" if r in (1, 5, 6) else "coat"
        if i in (2, 5):
            return "flank" if r not in (0, 1) else "coat"
        return "belly"
    m.loft(rings, coat)

    # skull and muzzle
    H = {"Head": 1.0}
    head = [((0.63, 1.06), .105, .10, .115, 24), ((0.70, 1.075), .132, .105, .125, 12), ((0.785, 1.07), .124, .10, .10, 4), ((0.845, 1.05), .078, .072, .055, -4),
            ((0.955, 1.028), .053, .048, .036, -6), ((1.035, 1.018), .042, .036, .032, -10)]
    hr = [ring(m, c, w, u, d, H, tilt=t, square=.12) for c, w, u, d, t in head]

    def face(r, i):
        if r == 4 and i in (0, 7):
            return "nose"
        if i in (0, 7):
            return "back" if r < 3 else "coat"
        if i in (1, 6):
            return "coat" if r < 3 else "flank"
        return "belly"
    m.loft(hr, face, cap=(True, False))
    m.face(hr[-1], "nose", m.middle(hr[-2]))
    skull = V(.70, 0, 1.03)

    # lower jaw: a flat wedge, red inside
    J = {"Jaw": 1.0}
    jaw = [[m.vert(V(f, s * w, z), J) for s, z in ((-1, zt), (1, zt), (0.7, zb), (-0.7, zb))] for f, w, zt, zb in ((0.73, .075, .995, .945), (0.86, .050, .987, .945), (0.995, .030, .985, .957))]
    m.loft(jaw, lambda r, i: "tongue" if i == 0 else "belly")

    # fur on the cheeks
    for s in (1, -1):
        for a, b, c in (((0.74, .118, 1.10), (0.76, .108, .985), (0.60, .205, 1.0)), ((0.70, .115, 1.03), (0.72, .08, .93), (0.56, .165, .90))):
            ids = [m.vert(V(p[0], p[1] * s, p[2]), H) for p in (a, b, c)] + [m.vert(V(0.63, .07 * s, 1.0), H)]
            tuft = m.middle(ids)
            for t in ((0, 2, 1), (0, 3, 2), (1, 2, 3)):
                m.face([ids[k] for k in t], "flank" if t == (0, 2, 1) else "coat", tuft)
        # eyes lie on the brow, slanting
        eye = [m.vert(V(f, y * s, z), H) for f, y, z in ((0.858, .052, 1.098), (0.798, .098, 1.118), (0.792, .116, 1.090), (0.842, .074, 1.074))]
        m.face(eye, "eye", skull)
        brow = [m.vert(V(f, y * s, z), H) for f, y, z in ((0.872, .040, 1.106), (0.795, .092, 1.142), (0.80, .105, 1.116), (0.862, .054, 1.095))]
        m.face(brow, "dark", skull)
        # ears
        E = {"Ear" + ("L" if s > 0 else "R"): 1.0}
        ear = [m.vert(V(f, y * s, z), E) for f, y, z in ((0.725, .040, 1.150), (0.705, .125, 1.120), (0.635, .085, 1.125), (0.645, .108, 1.315))]
        for t, col in (((0, 1, 3), "dark"), ((1, 2, 3), "back"), ((2, 0, 3), "back")):
            m.face([ear[k] for k in t], col, m.middle(ear))

    # the ruff: a collar of pointed fur over neck and shoulders
    n = 12
    inner, outer, under = [], [], []
    for i in range(n):
        a = 2 * math.pi * i / n
        x, y = math.sin(a), math.cos(a)
        long = i % 2 == 0
        inner.append(m.vert(V(.69 - .03 * y, x * .112, 1.055 + (.105 if y > 0 else .12) * y), {"Head": 1.0}))
        reach = (.33 if long else .43) + (.05 if y < 0 else 0) + rnd.uniform(-.015, .015)
        k = 1.0 if long else .92
        outer.append(m.vert(V(reach, x * .222 * k, .80 + (.215 if y > 0 else .30) * y * k), {"Chest": .75, "Neck": .25}))
        under.append(m.vert(V(reach + .06, x * .13, .80 + (.14 if y > 0 else .17) * y), {"Chest": .8, "Neck": .2}))
    for i in range(n):
        j = (i + 1) % n
        up = math.cos(2 * math.pi * (i + .5) / n)
        col = "back" if up > .6 else "coat" if up > 0 else "flank" if up > -.6 else "belly"
        m.face((outer[i], outer[j], inner[j], inner[i]), col, V(.5, 0, .88))
        m.face((under[i], under[j], outer[j], outer[i]), "dark" if up > 0 else "flank", V(.62, 0, .95))

    # tail: bushy, tip dark
    T = [((-0.55, .79), .045, 20, {"Hips": .6, "Tail1": .4}), ((-0.64, .72), .062, 45, {"Tail1": 1}), ((-0.72, .62), .082, 58, {"Tail1": .35, "Tail2": .65}),
         ((-0.785, .51), .085, 68, {"Tail2": .4, "Tail3": .6}), ((-0.835, .39), .062, 72, {"Tail3": 1}), ((-0.87, .27), .010, 75, {"Tail3": 1})]
    tr = []
    for (f, z), r, down, w in T:
        d = math.radians(down)
        ids = []
        for i in range(6):
            a = 2 * math.pi * i / 6
            x, y = math.sin(a), math.cos(a)
            # around the direction (-cos d, -sin d)
            ids.append(m.vert(V(f - math.sin(d) * y * r, x * r, z + math.cos(d) * y * r), w))
        tr.append(ids)
    m.loft([list(reversed(r)) for r in tr], lambda r, i: "dark" if r >= 3 else ("back" if i in (4, 5, 0) else "coat") if r < 2 else "coat")

    # legs
    for s, side in ((1, "L"), (-1, "R")):
        U, L, P = "FUpper" + side, "FLower" + side, "FPaw" + side
        # f, s, z, half size along f, half size along s, weights
        front = [(.31, .125, .80, .105, .045, {"Chest": .7, U: .3}), (.275, .150, .66, .098, .060, {U: 1}), (.19, .142, .51, .064, .048, {U: .5, L: .5}), (.215, .136, .36, .043, .037, {L: 1}),
                 (.258, .131, .18, .037, .034, {L: .5, P: .5}), (.285, .130, .075, .046, .042, {P: 1})]
        U, L, P = "BUpper" + side, "BLower" + side, "BPaw" + side
        back = [(-.42, .095, .80, .125, .052, {"Hips": .75, U: .25}), (-.375, .135, .63, .125, .066, {U: 1}), (-.30, .134, .47, .082, .054, {U: .5, L: .5}), (-.43, .126, .335, .046, .038, {L: 1}),
                (-.53, .12, .245, .040, .032, {L: .5, P: .5}), (-.495, .12, .12, .036, .033, {P: 1}), (-.475, .12, .070, .046, .042, {P: 1})]
        for rows, paw, name in ((front, .31, "f"), (back, -.46, "b")):
            rr = []
            for f, y, z, a, b, w in rows:
                ids = []
                for i in range(6):
                    t = 2 * math.pi * i / 6
                    ids.append(m.vert(V(f + math.cos(t) * a, (y + math.sin(t) * b) * s, z), w))
                rr.append(ids if s < 0 else list(reversed(ids)))
            m.loft(rr, lambda r, i, k=len(rows): "coat" if r < 1 else "flank" if r < 2 else "leg", cap=(False, False))
            # the paw: a small shoe
            W = {("FPaw" if name == "f" else "BPaw") + side: 1.0}
            top = [m.vert(V(paw + f, (.125 + y) * s, z), W) for f, y, z in ((-.07, -.042, .075), (.03, -.045, .075), (.085, -.030, .045), (.085, .030, .045), (.03, .045, .075), (-.07, .042, .075))]
            low = [m.vert(V(paw + f, (.125 + y) * s, 0), W) for f, y in ((-.065, -.042), (.035, -.052), (.105, -.034), (.105, .034), (.035, .052), (-.065, .042))]
            if s < 0:
                top, low = list(reversed(top)), list(reversed(low))
            m.loft([low, top], lambda r, i: "leg", cap=(False, True))
    return m


def collar_mesh():
    """A leather collar with studs for the hound, on the neck in front of the ruff."""
    m = Mesh()
    w = {"Neck": .5, "Head": .5}
    rows = []
    for off, grow in ((-.035, .9), (-.035, 1.04), (.035, .97), (.035, .85)):
        ids = []
        for i in range(10):
            a = 2 * math.pi * i / 10
            x, y = math.sin(a), math.cos(a)
            h = y * (.25 if y > 0 else .155) * grow
            t = math.radians(38)
            ids.append(m.vert(V(.57 + off * math.cos(t) - math.sin(t) * h, x * .205 * grow, .925 + off * math.sin(t) + math.cos(t) * h), w))
        rows.append(ids)
    m.loft([rows[1], rows[2]], lambda r, i: "tongue", cap=(False, False))
    m.loft([rows[0], rows[1]], lambda r, i: "tongue", cap=(False, False))
    m.loft([rows[2], rows[3]], lambda r, i: "tongue", cap=(False, False))
    return m


def make_object(m, name, material):
    me = bpy.data.meshes.new(name)
    me.from_pydata(m.v, [], m.f)
    uv = me.uv_layers.new(name="UVMap")
    for p, c in zip(me.polygons, m.c):
        for li in p.loop_indices:
            uv.data[li].uv = ((KEYS.index(c) + .5) / len(KEYS), .5)
        p.use_smooth = False
    me.materials.append(material)
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    for b in BONES:
        o.vertex_groups.new(name=b)
    for i, w in enumerate(m.w):
        for b, x in w.items():
            o.vertex_groups[b].add([i], x, 'REPLACE')
    return o


# ---------------- pose ----------------
def q(pitch=0.0, yaw=0.0, roll=0.0):
    """pitch + = nose down, yaw + = to its left, roll + = leans to its left (degrees)."""
    return (Quaternion((0, 0, 1), math.radians(yaw)) @ Quaternion((1, 0, 0), math.radians(pitch)) @ Quaternion((0, 1, 0), math.radians(roll)))


class Pose:
    """Turns against the rest pose, in the frame of the wolf; local ones on top of the parent."""

    def __init__(self):
        self.local = {n: Quaternion() for n in BONES}
        self.move = Vector()
        self.over = 0.0

    def fk(self, n):
        p = PARENT[n]
        if p is None:
            return self.local[n], HEAD0[n] + self.move
        pq, pp = self.fk(p)
        return pq @ self.local[n], pp + pq @ (HEAD0[n] - HEAD0[p])

    def world(self, n, turn):
        self.local[n] = self.fk(PARENT[n])[0].inverted() @ turn

    def leg(self, leg, toe, pitch, bend=None):
        """toe: offset of the ball of the foot (f, s, z) from where it stands at rest, or an absolute point; pitch + = heel up."""
        f = leg[0]
        upper, lower, paw = (f + k + leg[1] for k in ("Upper", "Lower", "Paw"))
        foot = q(pitch)
        # the sole never goes into the ground: a raised heel stands on the tip
        sole = min((toe + foot @ V(d, 0, -.035)).z for d in (.10, -.065))
        toe = toe + Vector((0, 0, max(0.0, -sole)))
        target = toe + foot @ (HEAD0[paw] - TOE[leg])
        a, b, c = HEAD0[upper], HEAD0[lower], HEAD0[paw]
        l1, l2 = (b - a).length, (c - b).length
        start = self.fk(upper)[1]
        line = target - start
        far = line.length
        most = (l1 + l2) * .995
        self.over = max(self.over, far - most)
        dist = max(abs(l1 - l2) + .03, min(far, most))
        axis = line.normalized()
        # the elbow points back, the knee to the front
        want = self.fk(PARENT[upper])[0] @ V(-1 if f == "F" else 1, 0, .15 if f == "F" else .3)
        side = (want - axis * want.dot(axis)).normalized()
        cosa = max(-1, min(1, (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist)))
        joint = start + axis * (l1 * cosa) + side * (l1 * math.sqrt(1 - cosa * cosa))
        end = start + axis * dist
        hinge = axis.cross(side).normalized()
        ra = (c - a).normalized()
        rs = (b - a) - ra * (b - a).dot(ra)
        rest_h = ra.cross(rs.normalized()).normalized()

        def basis(d, h):
            d = d.normalized()
            h = (h - d * h.dot(d)).normalized()
            return Matrix((d, h, d.cross(h))).transposed()
        self.world(upper, (basis(joint - start, hinge) @ basis(b - a, rest_h).transposed()).to_quaternion())
        self.world(lower, (basis(end - joint, hinge) @ basis(c - b, rest_h).transposed()).to_quaternion())
        self.world(paw, foot)


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def track(keys, t):
    """Monotone cubic through [(time, value), ...]; values may be tuples."""
    if isinstance(keys[0][1], (tuple, list)):
        return tuple(track([(k, v[i]) for k, v in keys], t) for i in range(len(keys[0][1])))
    if t <= keys[0][0]:
        return keys[0][1]
    if t >= keys[-1][0]:
        return keys[-1][1]
    n = len(keys)
    d = [(keys[i + 1][1] - keys[i][1]) / (keys[i + 1][0] - keys[i][0]) for i in range(n - 1)]
    s = [0.0] + [0.0 if d[i - 1] * d[i] <= 0 else 2 * d[i - 1] * d[i] / (d[i - 1] + d[i]) for i in range(1, n - 1)] + [0.0]
    i = next(i for i in range(n - 1) if t <= keys[i + 1][0])
    h = keys[i + 1][0] - keys[i][0]
    x = (t - keys[i][0]) / h
    return ((1 + 2 * x) * (1 - x) ** 2 * keys[i][1] + x * (1 - x) ** 2 * h * s[i] + x * x * (3 - 2 * x) * keys[i + 1][1] + x * x * (x - 1) * h * s[i + 1])


def spine(p, hips=0.0, back=0.0, chest=0.0, neck=0.0, head=0.0, jaw=0.0, yaw=0.0, roll=0.0, ears=0.0, tail=(0, 0, 0), wag=0.0, look=0.0):
    """Pitches in degrees (+ = nose down, for the tail + = tucked in) on top of the bone before; yaw runs through the back as a curve."""
    p.local["Hips"] = q(hips, -yaw, roll)
    p.local["Spine"] = q(back, yaw, -roll * .5)
    p.local["Chest"] = q(chest, yaw, -roll * .5)
    p.local["Neck"] = q(neck, look * .5 - yaw * .5)
    p.local["Head"] = q(head, look * .5 - yaw * .5)
    p.local["Jaw"] = q(jaw)
    for e in ("EarL", "EarR"):
        s = 1 if e == "EarL" else -1
        p.local[e] = q(-ears, 0, -ears * .35 * s)
    for i, n in enumerate(("Tail1", "Tail2", "Tail3")):
        p.local[n] = q(-tail[i], wag * (1 + .4 * i))


def gait(p, ph, plan):
    """The four legs. plan per leg: (phase of touch down, share on the ground, stride, lift, middle, wide). Paws on the ground move back
    at exactly the speed of the wolf."""
    for leg, (start, duty, stride, lift, mid, wide, curl) in plan.items():
        u = (ph - start) % 1.0
        half = duty * stride / 2
        s = -wide if leg[1] == "L" else wide
        if u < duty:
            f = mid + half - u * stride
            x = u / duty
            pitch = track([(0, -8), (.18, 0), (.6, 4), (1, 34)], x)
            # the heel comes up over the toe
            z = 0.0
        else:
            x = (u - duty) / (1 - duty)
            # leaves and meets the ground at its speed
            a, b = mid - half, mid + half
            m0 = m1 = -stride * (1 - duty)
            f = ((1 + 2 * x) * (1 - x) ** 2 * a + x * (1 - x) ** 2 * m0 + x * x * (3 - 2 * x) * b + x * x * (x - 1) * m1)
            z = lift * math.sin(math.pi * min(1, x ** .8)) ** 1.15
            pitch = track([(0, 34), (.3, curl), (.65, curl * .35), (1, -8)], x)
        p.leg(leg, TOE[leg] + V(f, s, z), pitch)


CLIPS, STRIDE, SHOW = {}, {}, {}


def clip(name, seconds, stride=None, show=None):
    def add(fn):
        CLIPS[name] = (seconds, fn)
        if stride:
            STRIDE[name] = stride
        if show:
            SHOW[name] = show
        return fn
    return add


S = math.sin
TAU = 2 * math.pi


def stand(p, dz=0.0):
    for leg in TOE:
        p.leg(leg, TOE[leg] + V(0, 0, dz), 0)


@clip("Idle", 3.0)
def idle(p, t):
    a = TAU * t / 3.0
    p.move = V(0, .006 * S(a), -.018 + .006 * S(a * 1))
    turn = track([(0, 0), (.5, 0), (.9, 24), (1.5, 22), (1.9, -14), (2.4, -12), (3.0, 0)], t)
    spine(p, hips=1, back=.6 * S(a), chest=-1 - .8 * S(a), neck=16 + 1.5 * S(a), head=-4, look=turn, ears=6 * max(0, S(a * 3)) * (t > 2), tail=(4 + S(a), 3, 4), wag=4 * S(a))
    stand(p)


@clip("Walk", .75, 1.12)
def walk(p, t):
    ph = t / .75
    a = TAU * ph
    p.move = V(0, .012 * S(a + .6), -.040 + .010 * math.cos(2 * a))
    spine(p, hips=1.5 * S(2 * a), back=0, chest=-1.5 * S(2 * a), neck=24 + 3 * S(2 * a + .8), head=-10 - 2 * S(2 * a + .8), yaw=3.5 * S(a), roll=2 * S(a + .4), tail=(6, 4 + 2 * S(2 * a), 5), wag=6 * S(a - .8))
    k = dict(BL=0.0, FL=.25, BR=.5, FR=.75)
    gait(p, ph, {l: (k[l], .60, 1.12, .085 if l[0] == "F" else .07, .02 if l[0] == "F" else .03, .035, 62 if l[0] == "F" else 40) for l in k})


@clip("Trot", .5, 1.7)
def trot(p, t):
    ph = t / .5
    a = TAU * ph
    p.move = V(0, 0, -.045 + .026 * math.cos(2 * (a - TAU * .46)))
    spine(p, hips=2 * S(2 * a), back=1, chest=-2 * S(2 * a), neck=14 + 3 * S(2 * a), head=-6 - 2 * S(2 * a), yaw=3 * S(a), tail=(-14, 2 + 5 * S(2 * a), 4 + 6 * S(2 * a - .7)), wag=3 * S(a), ears=8)
    k = dict(BL=0.0, FR=.02, BR=.5, FL=.52)
    gait(p, ph, {l: (k[l], .36, 1.7, .13 if l[0] == "F" else .11, .03 if l[0] == "F" else .02, .045, 80 if l[0] == "F" else 50) for l in k})


@clip("Run", 26 / 60, 2.95)
def run(p, t):
    ph = t / (26 / 60)
    a = TAU * ph
    # hind legs land together under the belly, push, the body stretches out; then the front legs, the back rounds
    curl = math.cos(a - TAU * .02)          # +1 gathered, -1 stretched
    p.move = V(.02 * S(a), 0, -.065 + .045 * math.cos(TAU * (ph - .43)))
    spine(p, hips=-13 * curl + 1, back=11 * curl, chest=13 * curl - 1, neck=20 - 5 * curl, head=-14 - 3 * curl, jaw=9 + 3 * S(a), ears=42, tail=(-42 - 8 * curl, 8 - 6 * S(a), 8 - 8 * S(a - .7)))
    k = dict(BL=0.0, BR=.09, FL=.50, FR=.60)
    gait(p, ph, {l: (k[l], .23, 2.95, .17 if l[0] == "F" else .15, .06 if l[0] == "F" else .10, .05, 95 if l[0] == "F" else 60) for l in k})


@clip("Stalk", 1.0, .9)
def stalk(p, t):
    ph = t
    a = TAU * ph
    p.move = V(0, .008 * S(a), -.225 + .006 * math.cos(2 * a))
    spine(p, hips=-5, back=3, chest=6 + S(2 * a), neck=24, head=-26 - S(2 * a), jaw=5, yaw=4 * S(a), roll=3 * S(a), ears=50, tail=(-8, -4, -4), wag=5 * S(a))
    k = dict(BL=0.0, FL=.25, BR=.5, FR=.75)
    gait(p, ph, {l: (k[l], .68, .9, .07, .05 if l[0] == "F" else .08, .02, 45 if l[0] == "F" else 30) for l in k})


SPREAD = (.17, .075)


def crouch_pose(t):
    """Channels of the duck, also the start of the leap."""
    return dict(z=track([(0, -.05), (.24, -.30), (.65, -.34)], t), f=track([(0, 0), (.24, -.05), (.65, -.12)], t), hips=track([(0, 0), (.24, -4), (.65, -7)], t),
                chest=track([(0, 0), (.24, 5), (.65, 8)], t), neck=track([(0, 14), (.24, 26), (.65, 24)], t), head=track([(0, -6), (.24, -26), (.65, -25)], t))


@clip("Crouch", .65, show=[0, .1, .2, .3, .4, .48, .56, .65])
def crouch(p, t):
    c = crouch_pose(t)
    wiggle = S(TAU * t * 5.0) * smooth((t - .2) / .12) * smooth((.62 - t) / .1)
    p.move = V(c["f"], .022 * wiggle, c["z"])
    spine(p, hips=c["hips"], back=2, chest=c["chest"], neck=c["neck"], head=c["head"], jaw=track([(0, 0), (.3, 20), (.65, 16)], t), yaw=4 * wiggle, ears=track([(0, 0), (.2, 55), (.65, 60)], t),
          tail=track([(0, (0, 4, 5)), (.25, (-30, -8, -8)), (.65, (-38, -10, -12))], t), wag=12 * wiggle)
    # the front paws step apart and forward: seen from above that is the warning
    for leg in TOE:
        out = 1 if leg[1] == "L" else -1
        late = .03 if leg[1] == "L" else 0
        k = smooth((t - late) / .17)
        reach, wide = SPREAD if leg[0] == "F" else (0, .03)
        p.leg(leg, TOE[leg] + V(reach * k, wide * out * k, .05 * math.sin(math.pi * k)), 0)


@clip("Leap", .85, show=[0, .08, .18, .30, .40, .50, .62, .85])
def leap(p, t):
    """In place: the game moves the wolf over the ground from 0 to 0.5 s; then the landing."""
    c = crouch_pose(.65)
    z = track([(0, c["z"]), (.07, -.10), (.24, .34), (.36, .26), (.50, -.12), (.60, -.20), (.85, -.03)], t)
    f = track([(0, c["f"]), (.09, .10), (.3, .05), (.5, 0), (.85, 0)], t)
    hips = track([(0, c["hips"]), (.08, -21), (.24, -9), (.42, 9), (.52, 9), (.64, 2), (.85, 0)], t)
    chest = track([(0, c["chest"]), (.08, -4), (.24, -6), (.42, 4), (.52, 4), (.85, 0)], t)
    neck = track([(0, c["neck"]), (.10, 24), (.26, 25), (.36, 24), (.52, 20), (.85, 14)], t)
    head = track([(0, c["head"]), (.12, -20), (.26, -30), (.36, -4), (.52, -8), (.85, -6)], t)
    jaw = track([(0, 16), (.14, 34), (.28, 44), (.36, 6), (.6, 14), (.85, 2)], t)
    p.move = V(f, 0, z)
    spine(p, hips=hips, back=chest * .4, chest=chest, neck=neck, head=head, jaw=jaw, ears=track([(0, 60), (.4, 45), (.85, 5)], t),
          tail=track([(0, (-38, -10, -12)), (.1, (-20, 10, 14)), (.35, (-62, -10, -8)), (.55, (-30, 8, 10)), (.85, (0, 4, 5))], t))
    for leg in TOE:
        out = 1 if leg[1] == "L" else -1
        if leg[0] == "F":
            late = 0 if leg[1] == "L" else .02
            o = track([(0, (SPREAD[0], SPREAD[1], 0)), (.05 + late, (.15, .06, .02)), (.14 + late, (.20, 0, .36)), (.28, (.36, 0, .47)), (.40, (.26, 0, .18)), (.48 + late, (.12, 0, 0)), (.85, (0, 0, 0))], t)
            pitch = track([(0, 0), (.06, 30), (.14, 70), (.26, 10), (.40, -18), (.50, 0), (.85, 0)], t)
        else:
            late = 0 if leg[1] == "L" else .015
            o = track([(0, (0, .03, 0)), (.07, (0, .03, 0)), (.12 + late, (-.30, 0, .10)), (.26, (-.36, 0, .36)), (.40, (.02, 0, .30)), (.52 + late, (.14, 0, 0)), (.64, (.12, 0, 0)), (.74, (.05, 0, .04 if leg[1] == "L" else 0)), (.85, (0, 0, 0))], t)
            pitch = track([(0, 0), (.07, 34), (.14, 75), (.28, 60), (.42, 12), (.54, 0), (.85, 0)], t)
        p.leg(leg, TOE[leg] + V(o[0], o[1] * out, o[2]), pitch)


@clip("Hit", .32, show=[0, .04, .08, .12, .16, .2, .26, .32])
def hit(p, t):
    k = track([(0, 0), (.07, 1), (.16, .55), (.32, 0)], t)
    p.move = V(-.07 * k, -.045 * k, -.03 - .10 * k)
    spine(p, hips=-5 * k, back=4 * k, chest=7 * k, neck=16 + 12 * k, head=-6 - 8 * k, jaw=26 * k, yaw=12 * k, roll=-9 * k, look=26 * k, ears=55 * k, tail=(16 * k, 10 * k, 8 * k))
    stand(p)


@clip("Death", 1.1, show=[0, .12, .24, .36, .5, .64, .8, 1.1])
def death(p, t):
    """The front gives way, it falls on its left side and lies there."""
    roll = track([(0, 0), (.16, 4), (.36, 24), (.60, 86), (.70, 82), (.80, 86), (1.1, 86)], t)
    z = track([(0, -.03), (.16, -.12), (.36, -.33), (.60, -.60), (.70, -.585), (.80, -.60), (1.1, -.60)], t)
    p.move = V(track([(0, 0), (.36, .09), (.6, .12)], t), track([(0, 0), (.36, .05), (.6, .16), (1.1, .16)], t), z)
    dip = track([(0, 0), (.22, 1), (.45, .5), (.62, 0)], t)
    spine(p, hips=-6 * dip, back=5 * dip, chest=10 * dip, neck=track([(0, 14), (.22, 34), (.5, 10), (.64, -4), (.74, 6), (.85, 2), (1.1, 2)], t), head=track([(0, -6), (.3, 10), (.64, -6), (.8, 6), (1.1, 4)], t),
          jaw=track([(0, 0), (.1, 26), (.6, 6), (1.1, 12)], t), ears=track([(0, 0), (.15, 50), (1.1, 25)], t), tail=track([(0, (0, 4, 5)), (.3, (-20, -8, 0)), (.62, (6, 14, 10)), (.8, (0, 2, 2)), (1.1, (4, 6, 4))], t))
    p.local["Hips"] = q(-6 * dip, 0, roll)
    turn = Quaternion((0, 1, 0), math.radians(roll))
    down = smooth((t - .30) / .28)
    hipq, hip = p.fk("Hips")
    for leg in TOE:
        # from standing on the ground to lying along the side
        near = leg[1] == "L"
        f = track([(0, 0), (.3, .06 if leg[0] == "F" else -.02), (.62, .20 if leg[0] == "F" else -.02), (1.1, .16 if leg[0] == "F" else -.06)], t) + (.0 if near else -.07) * down
        free = turn @ (TOE[leg] - HEAD0["Hips"] + V(f, 0, .13 if near else .17)) + hip
        free.z = max(free.z, .05 if near else .10)
        at = (TOE[leg] + V(f * .4, 0, 0)).lerp(free, down)
        upper = leg[0] + "Upper" + leg[1]
        lying_leg(p, leg, at, turn, down)


def lying_leg(p, leg, at, turn, down):
    """Like Pose.leg, but the foot turns with the body that falls over."""
    old = globals()["q"]
    part = Quaternion().slerp(turn, down)
    globals()["q"] = lambda *a, **k: part @ Quaternion((1, 0, 0), math.radians(18 * down))
    try:
        p.leg(leg, at, 0)
    finally:
        globals()["q"] = old


@clip("Howl", 1.8, show=[0, .25, .45, .7, .95, 1.2, 1.5, 1.8])
def howl(p, t):
    k = track([(0, 0), (.20, -.35), (.55, 1), (1.30, 1), (1.8, 0)], t)
    b = S(TAU * t * 5) * .8 * (k > .9)
    p.move = V(-.03 * k, 0, -.018 - .035 * k)
    spine(p, hips=-5 * k, back=-3 * k, chest=-7 * k, neck=15 - 48 * k + b, head=-4 - 34 * k + b, jaw=track([(0, 0), (.5, 4), (.62, 26), (1.25, 22), (1.4, 0), (1.8, 0)], t), ears=45 * max(0, k), tail=(2 + 6 * k, 4, 5))
    stand(p)


# ---------------- armature ----------------
def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    root = bpy.data.objects.new("Wolf", None)
    bpy.context.collection.objects.link(root)
    ad = bpy.data.armatures.new("Wolf")
    arm = bpy.data.objects.new("Armature", ad)
    bpy.context.collection.objects.link(arm)
    arm.parent = root
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode='EDIT')
    kids = {"Hips": "Spine", "Spine": "Chest", "Chest": "Neck", "Neck": "Head", "Tail1": "Tail2", "Tail2": "Tail3"}
    for s in "LR":
        for f in "FB":
            kids[f"{f}Upper{s}"], kids[f"{f}Lower{s}"] = f"{f}Lower{s}", f"{f}Paw{s}"
    for n in BONES:
        b = ad.edit_bones.new(n)
        b.head = HEAD0[n]
        b.tail = TIP[n] if n in TIP else HEAD0[kids[n]]
        b.use_connect = False
        if PARENT[n]:
            b.parent = ad.edit_bones[PARENT[n]]
    bpy.ops.object.mode_set(mode='OBJECT')
    mat = bpy.data.materials.new("Mat_Wolf")
    mat.use_nodes = True
    body = make_object(build_mesh(), "Body", mat)
    collar = make_object(collar_mesh(), "Collar", mat)
    for o in (body, collar):
        o.parent = arm
        o.modifiers.new("Armature", 'ARMATURE').object = arm
    return arm, body, collar, mat


def image(name):
    img = bpy.data.images.new("Wolf_" + name, 16 * len(KEYS), 16)
    px = np.ones((16, 16 * len(KEYS), 4), dtype=np.float32)
    for i, c in enumerate(COLOURS[name]):
        px[:, i * 16:(i + 1) * 16, :3] = rgb(c)
    img.pixels.foreach_set(px.ravel())
    return img


def paint(mat, img):
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image, tex.interpolation = img, 'Closest'
    nt.links.new(tex.outputs[0], bsdf.inputs['Base Color'])
    bsdf.inputs['Roughness'].default_value = .9


def matrices(p):
    """Skin matrix of every bone: takes a point of the rest pose to its place."""
    out = {}
    for n in BONES:
        r, h = p.fk(n)
        out[n] = Matrix.Translation(h) @ r.to_matrix().to_4x4() @ Matrix.Translation(-HEAD0[n])
    return out


def posed(name, t):
    p = Pose()
    CLIPS[name][1](p, t)
    return p


def skinned(o, p):
    mats = matrices(p)
    names = [g.name for g in o.vertex_groups]
    out = []
    for v in o.data.vertices:
        c = Vector()
        for g in v.groups:
            c += (mats[names[g.group]] @ v.co) * g.weight
        out.append(c)
    return out


def check(body):
    tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
    print("triangles", tris)
    for name, (seconds, _) in CLIPS.items():
        low, over, slide, plant = 9, 0, 0, 0
        n = round(seconds * FPS)
        last = None
        for i in range(n + 1):
            p = posed(name, i / FPS)
            over = max(over, p.over)
            low = min(low, min(v.z for v in skinned(body, p)))
            toes = {l: (lambda r, h: h + r @ (TOE[l] - HEAD0[l[0] + "Paw" + l[1]]))(*p.fk(l[0] + "Paw" + l[1])) for l in TOE}
            if last and name in STRIDE:
                for l in TOE:
                    if toes[l].z < .04 and last[l].z < .04:
                        plant += 1
                        slide = max(slide, abs((toes[l] - last[l]).y - STRIDE[name] / seconds / FPS) * FPS)
            last = toes
        first, end = posed(name, 0), posed(name, seconds)
        jump = max(math.degrees(first.fk(b)[0].rotation_difference(end.fk(b)[0]).angle) for b in BONES)
        print(f"{name:7s} {seconds:.3f}s lowest {low:+.3f}  overstretched {over:.3f}  " + (f"speed {STRIDE[name] / seconds:.2f} m/s  slide {slide:.3f} m/s ({plant} steps on ground)  " if name in STRIDE else "") + f"start to end {jump:.1f} deg")


def key_all(arm):
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    arm.animation_data_create()
    for name, (seconds, _) in CLIPS.items():
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        arm.animation_data.action = act
        last = {}
        for i in range(round(seconds * FPS) + 1):
            p = posed(name, i / FPS)
            for pb in arm.pose.bones:
                r = rest[pb.name].to_quaternion()
                k = r.inverted() @ p.local[pb.name] @ r
                if pb.name in last and k.dot(last[pb.name]) < 0:
                    k.negate()
                last[pb.name] = k
                pb.rotation_quaternion = k
                pb.keyframe_insert('rotation_quaternion', frame=i)
            hips = arm.pose.bones["Hips"]
            hips.location = rest["Hips"].to_quaternion().inverted() @ p.move
            hips.keyframe_insert('location', frame=i)


def export(arm, body, collar):
    os.makedirs(OUT, exist_ok=True)
    for name in COLOURS:
        img = image(name)
        img.filepath_raw = os.path.join(OUT, f"Wolf_{name}.png")
        img.file_format = 'PNG'
        img.save()
    bpy.context.scene.render.fps, bpy.context.scene.render.fps_base = FPS, 1.0
    key_all(arm)
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix()
    bpy.ops.object.select_all(action='DESELECT')
    for o in (arm.parent, arm, body, collar):
        o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    path = os.path.join(OUT, "Forest_Wolf.fbx")
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'EMPTY', 'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False, axis_forward='-Z', axis_up='Y',
        mesh_smooth_type='FACE', add_leaf_bones=False, path_mode='STRIP', bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
    print("exported", path, os.path.getsize(path) // 1024, "KB")


# ---------------- pictures ----------------
def stage(width, height, span, tilt):
    sc = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=300)
    snow = bpy.data.materials.new("Snow")
    snow.use_nodes = True
    next(n for n in snow.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.62, .72, .80, 1)
    bpy.context.active_object.data.materials.append(snow)
    w = bpy.data.worlds.new("World")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value, bg.inputs[1].default_value = (.42, .52, .72, 1), .75
    sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.angle = 2.6, .03
    sun.data.color = (1, .93, .84)
    sun.rotation_euler = (math.radians(44), math.radians(-30), math.radians(20))
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    for o in (sun, cam):
        bpy.context.collection.objects.link(o)
    p = math.radians(tilt)
    d = Vector((0, -math.cos(p), math.sin(p)))
    cam.data.type, cam.data.ortho_scale, cam.data.clip_end = 'ORTHO', span, 400
    cam.location = d * 60
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = width, height
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    return sc


def close_up(body, mats):
    """All around, to find faces that look the wrong way."""
    sc = stage(1840, 1000, 7.0, 25)
    for i in range(6):
        at = Vector(((i % 3 - 1) * 2.3, .9 - (i // 3) * 3.4, 0))
        put(body, posed("Idle", 0), at, math.radians(i * 60 - 20), mat=mats["Grey"])
    sc.render.filepath = os.path.join(next(a[6:] for a in args if a.startswith("close=")), "close.png")
    bpy.ops.render.render(write_still=True)
    wipe()


def put(o, p, at, yaw, scale=1.0, mat=None):
    me = o.data.copy()
    for v, c in zip(me.vertices, skinned(o, p)):
        v.co = c
    if mat:
        me.materials[0] = mat
    c = bpy.data.objects.new("copy", me)
    bpy.context.collection.objects.link(c)
    c.matrix_world = Matrix.Translation(at) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Scale(scale, 4)
    return c


def label(text, at, size=.14):
    c = bpy.data.curves.new("label", 'FONT')
    c.body, c.size = text, size
    m = bpy.data.materials.get("Label") or bpy.data.materials.new("Label")
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.02, .02, .03, 1)
    c.materials.append(m)
    o = bpy.data.objects.new("label", c)
    bpy.context.collection.objects.link(o)
    o.location = at


def wipe():
    for o in list(bpy.data.objects):
        if o.name.startswith(("copy", "label", "Plane", "Sun", "Cam")):
            bpy.data.objects.remove(o, do_unlink=True)


def sheet(body, mat, rows, file, tilt, yaw):
    cols, step = 8, 2.05
    p = math.radians(tilt)
    line = 2.0 if tilt > 30 else 1.75          # on the picture
    span = cols * step + .1
    sc = stage(1840, int(1840 * (len(rows) * line + .1) / span), span, tilt)
    if tilt <= 30:
        sc.camera.location.z += 30
    for r, name in enumerate(rows):
        seconds = CLIPS[name][0]
        times = SHOW.get(name) or [seconds * i / cols for i in range(cols)]
        up = ((len(rows) - 1) / 2 - r) * line - (.35 if tilt > 30 else .6)
        for i, t in enumerate(times):
            x = (i - (cols - 1) / 2) * step
            if tilt > 30:
                at = Vector((x, up / math.sin(p), 0))
            else:
                # seen from the side a row stands on its own strip in the air
                at = Vector((x, 0, up / math.cos(p) + 30))
                bpy.ops.mesh.primitive_plane_add(size=1, location=at)
                bpy.context.active_object.scale = (step, .8, 1)
            put(body, posed(name, t), at, math.radians(yaw), mat=mat)
            label((name + "  " if i == 0 else "") + f"{t:.2f}", at + (Vector((-.9, -.95, .01)) if tilt > 30 else Vector((-.9, -.38, .02))))
    sc.render.filepath = os.path.join(DOCS, file)
    bpy.ops.render.render(write_still=True)
    print("rendered", sc.render.filepath)
    wipe()


def materials(mat):
    """As in the game: the back of a face cannot be seen."""
    out = {}
    for name in COLOURS:
        m = mat.copy()
        m.use_backface_culling = True
        paint(m, image(name))
        out[name] = m
    return out


def looks(body, collar, mats):
    sc = stage(1840, 1000, 7.4, 45)
    for i, (name, scale, move, t) in enumerate((("Grey", 1.0, "Idle", 0), ("Alpha", 1.22, "Howl", .9), ("Hound", 1.08, "Stalk", .3))):
        for row, yaw in enumerate((-55, 120)):
            at = Vector(((i - 1) * 2.35, .95 - row * 2.6, 0))
            pose = posed(move, t)
            put(body, pose, at, math.radians(yaw), scale, mats[name])
            if name == "Hound":
                put(collar, pose, at, math.radians(yaw), scale, mats[name])
        label(name, Vector(((i - 1) * 2.35 - .3, -2.75, .01)), .18)
    sc.render.filepath = os.path.join(DOCS, "wolf_look.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", sc.render.filepath)
    wipe()


arm, body, collar, mat = build()
if "check" in args:
    check(body)
if "look" in args or "sheets" in args or any(a.startswith("close=") for a in args):
    body.hide_render = collar.hide_render = True
    mats = materials(mat)
    if "look" in args:
        looks(body, collar, mats)
    if any(a.startswith("close=") for a in args):
        close_up(body, mats)
    if "sheets" in args:
        names = [n for n in CLIPS if not ONLY or n in ONLY]
        for i in range(0, len(names), 5):
            sheet(body, mats["Grey"], names[i:i + 5], f"wolf_moves_{i // 5 + 1}.png", 50, -40)
            sheet(body, mats["Grey"], names[i:i + 5], f"wolf_side_{i // 5 + 1}.png", 8, -90)
    body.hide_render = collar.hide_render = False
if "export" in args:
    export(arm, body, collar)
