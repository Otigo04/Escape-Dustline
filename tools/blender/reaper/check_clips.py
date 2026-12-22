"""How deep the parts of the Reaper stick in each other, over every clip: scythe and sickles against the body, hat against
shoulders and arms, forearms against trunk and coat, left leg against right leg, everything against the floor.

    blender -b --factory-startup --python tools/blender/reaper/check_clips.py -- [only=Reaper_Sweep,...] [limit=0.02] [step=2]

Depth in metres of the model (the figure is 1.56 times as big in the game). Parts of one joint are not compared.
"""
import os
import sys
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
mine = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a) if "--" in sys.argv else {}
script = os.path.join(HERE, "..", "render_boss_anim.py")
sys.argv = [script, "--", "none"]
g = {"__file__": script, "__name__": "render_boss_anim"}
exec(compile(open(script, encoding="utf-8").read(), script, "exec"), g)
ba, rig, HEAD0 = g["ba"], g["rig"], g["HEAD0"]
only = mine["only"].split(",") if "only" in mine else None
limit, step = float(mine.get("limit", 0.02)), int(mine.get("step", 2))

parts = {}        # name -> (bone, tree in the rest pose, points on its surface)
raw = {}
for kind, bone, data, m, _ in g["OUTFITS"]["Reaper"][0]:
    name = {"gun": "Scythe", "left": "Sickle", "worn": "Hat"}.get(kind) or (kind if kind.startswith("belt") else "Boot" + bone[-1] if bone[:3] in ("Foo", "Toe") else bone)
    raw.setdefault((name, bone), []).append((data, m))
for (name, bone), found in raw.items():
    verts, faces, points = [], [], []
    for data, m in found:
        n = len(verts)
        verts += [m @ v.co for v in data.vertices]
        faces += [[n + i for i in p.vertices] for p in data.polygons]
        for e in data.edges:
            a, b = (m @ data.vertices[i].co for i in e.vertices)
            k = max(1, int((a - b).length / 0.03))
            points += [a.lerp(b, i / k) for i in range(k)]
    parts[name + ("Toe" if bone.startswith("Toe") else "")] = (bone, BVHTree.FromPolygons(verts, faces), np.array(points), np.array(verts))

UPPER = ["ArmL", "ArmR", "ElbowL", "ElbowR"]
TRUNK = ["Chest", "Spine", "Pelvis"]
LEGS = ["LegL", "LegR", "KneeL", "KneeR", "BootL", "BootR"]
pairs = [("Scythe", b) for b in ["Hat", "Head", "belt-1", "belt1", "Sickle"] + UPPER + TRUNK + LEGS]
pairs += [("Sickle", b) for b in ["Hat", "Head"] + UPPER + TRUNK + LEGS]
pairs += [(a, "Hat") for a in UPPER + ["HandL", "HandR", "Chest", "belt-1", "belt1"]]
pairs += [(a + s, b) for s in "LR" for a in ("Elbow", "Hand") for b in ["Head"] + TRUNK + LEGS]
pairs += [(a + "L", b + "R") for a in ("Leg", "Knee", "Boot") for b in ("Leg", "Knee", "Boot")]
pairs = [p for p in pairs if p[0] in parts and p[1] in parts]


def pose_of(bone):
    q, p = rig.fk(bone)
    return Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-HEAD0[bone])


def depth(a, b, at):
    ma, mb = at[parts[a][0]], at[parts[b][0]]
    m = np.array(mb.inverted() @ ma)
    pts = parts[a][2] @ m[:3, :3].T + m[:3, 3]
    v = parts[b][3]
    near = pts[((pts > v.min(0)) & (pts < v.max(0))).all(1)]
    worst = 0
    for p in near:
        hit, normal, _, d = parts[b][1].find_nearest(Vector(p))
        if hit is not None and d > worst and (Vector(p) - hit).dot(normal) < 0:
            # really inside: a ray leaves through a back side as well
            other = parts[b][1].ray_cast(Vector(p), Vector((0.31, 0.22, 0.92)).normalized())
            if other[0] is not None and other[1].dot(Vector((0.31, 0.22, 0.92))) > 0:
                worst = d
    return worst


bad = 0
for name, (seconds, pose) in ba.CLIPS.items():
    if not name.startswith("Reaper_") or (only and name not in only):
        continue
    g["current"][0] = "Reaper"
    found, low = {}, {}
    for i in range(0, round(seconds * 60) + 1, step):
        t = i / 60
        pose(rig, t)
        at = {b: pose_of(b) for b in {p[0] for p in parts.values()}}
        where = ba.sickle_at(name, t)
        for a, b in pairs:
            if ("Sickle" in (a, b) and where != "hand") or ("belt1" in (a, b) and where != "belt"):
                continue
            d = depth(a, b, at)
            if d > limit and d > found.get((a, b), (0, 0))[0]:
                found[a, b] = (d, t)
        for part, (bone, _, _, v) in parts.items():
            if part == "Sickle" and where != "hand":
                continue
            m = np.array(at[bone])
            z = float((v @ m[2, :3] + m[2, 3]).min())
            if z < -limit and z < low.get(part, (0, 0))[0]:
                low[part] = (z, t)
    bad += len(found) + len(low)
    print(f"CLIP {name:15s}", ", ".join(f"{a}/{b} {d * 100:.1f}cm@{t:.2f}" for (a, b), (d, t) in sorted(found.items(), key=lambda x: -x[1][0])) or "clean",
          "FLOOR " + ", ".join(f"{p} {z * 100:.1f}cm@{t:.2f}" for p, (z, t) in low.items()) if low else "")
print("CLIPS DONE,", bad, "above", limit)
