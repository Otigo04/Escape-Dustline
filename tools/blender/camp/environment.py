"""Everything around the camp plot (Hub_Environment.fbx): ground, the road out through the gate, the builders' yard, a
watch tower, garden, power line, forest. Only looked at, nobody walks here (the plot has invisible walls).

    blender -b --factory-startup --python tools/blender/camp/environment.py -- [--export] [--overview [name]]

All places are Unity x/z in meters, the plot is 0..32. The camera looks from -x/-z: on that side (x < 0 or z < 0) only low
things, so nothing stands in front of the camp. The root empty sits at the middle of the plot like in the first version,
because the scene keeps the position of the prefab.
The ground meshes are named Env_Ground, Env_Road and Env_RoadEdge; BaseEnvironment gives them the painted materials
(Resources/Camp). Their UVs are world meters / 12, like the plot picture, so the grass runs over the edge unbroken.
--overview renders the whole camp from the game camera with the suggested buildings.
"""
import argparse
import math
import os
import random
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.dirname(HERE))
from camp import buildings, common, deco, dressing, fixed, stalls  # noqa: E402
from camp.common import PROJ, bev, blob, box, compact, cyl, grp, lp, m, ms, seg, style, crate, barrel, pallet  # noqa: E402
from kit2 import contract, landmarks, life, plants, stories, street, vehicles  # noqa: E402

PLOT, TILE = 32.0, 12.0
LO, HI = -30, 62
GATE = (16.0, 33.7)
ROAD = [(16, 31.4), (16, 36), (15.2, 41), (12.5, 47), (10.5, 54), (11, 63)]
adopt = dressing.adopt


def road_distance(x, z):
    best = 1e9
    for (ax, az), (bx, bz) in zip(ROAD, ROAD[1:]):
        t = max(0, min(1, ((x - ax) * (bx - ax) + (z - az) * (bz - az)) / ((bx - ax) ** 2 + (bz - az) ** 2)))
        best = min(best, math.hypot(x - ax - t * (bx - ax), z - az - t * (bz - az)))
    return best


def height(x, z):
    """Flat at the fence and along the road, soft hills further out."""
    d = max(-x, x - PLOT, -z, z - PLOT, 0)
    k = max(0, min(1, (d - 4) / 12)) * max(0, min(1, (road_distance(x, z) - 3) / 6))
    return k * (0.35 + 0.75 * noise.noise(Vector((x * 0.07, z * 0.07, 3.1)))) * (1.0 + 0.8 * max(0, min(1, (d - 14) / 14)))


def surface(name, faces, material, parent):
    """Mesh from faces of (x, y, z) world points, UV = world / 12."""
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    seen = {}
    for f in faces:
        vs = []
        for p in f:
            k = tuple(round(c, 3) for c in p)
            if k not in seen:
                seen[k] = bm.verts.new(bev.U(p[0] - 16, p[1], p[2] - 16))
            vs.append(seen[k])
        if len(set(vs)) < 3:
            continue
        face = bm.faces.new(vs)
        for loop, p in zip(face.loops, f):
            loop[uv].uv = (p[0] / TILE, p[2] / TILE)
    bm.normal_update()
    for face in bm.faces:
        if face.normal.z < 0:
            face.normal_flip()
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(material)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    o.parent = parent
    return o


def ground(r):
    faces = []
    for x in range(LO, HI, 2):
        for z in range(LO, HI, 2):
            if 0 <= x < PLOT and 0 <= z < PLOT:
                continue
            faces.append([(a, height(a, b), b) for a, b in ((x, z), (x, z + 2), (x + 2, z + 2), (x + 2, z))])
    surface("Env_Ground", faces, m("leaf"), r)
    # the road out: two layers with ragged borders, the wide one trampled grass, the narrow one bare earth
    pts = []
    for (ax, az), (bx, bz) in zip(ROAD, ROAD[1:]):
        n = max(1, int(math.hypot(bx - ax, bz - az) / 0.6))
        pts += [(ax + (bx - ax) * i / n, az + (bz - az) * i / n) for i in range(n)]
    pts = [(x + math.sin(z * 0.45) * 0.25 * min(1, max(0, (z - 36) / 4)), z) for x, z in pts]
    for name, half, lift, mat_, seed in (("Env_RoadEdge", 2.35, 0.012, "olive", 3), ("Env_Road", 1.65, 0.022, "earth", 4)):
        rng = random.Random(seed)
        rows = []
        for i, (x, z) in enumerate(pts):
            u, v = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
            dx, dz = v[0] - u[0], v[1] - u[1]
            ln = math.hypot(dx, dz)
            nx, nz = dz / ln, -dx / ln
            a, b = half + rng.uniform(-0.34, 0.34), half + rng.uniform(-0.34, 0.34)
            rows.append([(x + nx * k, height(x + nx * k, z + nz * k) + lift, z + nz * k) for k in (-a, 0, b)])
        faces = []
        for p, q in zip(rows, rows[1:]):
            faces += [[p[0], q[0], q[1], p[1]], [p[1], q[1], q[2], p[2]]]
        surface(name, faces, m(mat_), r)


def spot(r, name, x, z, yaw=0.0, y=None):
    return grp("Env_" + name, r, (x - 16, height(x, z) if y is None else y, z - 16), rot_y=yaw)


def free(x, z, taken, by):
    if -1.2 < x < PLOT + 1.2 and -1.2 < z < PLOT + 1.2:
        return False
    return road_distance(x, z) > 2.6 + by * 0.5 and all(math.hypot(x - a, z - b) > c + by for a, b, c in taken)


def places(r):
    """What has a reason to be there. Returns the taken circles (x, z, radius) for the scatter."""
    taken = [(16, 34, 5.5)]

    def put(name, x, z, yaw, fn, radius, scale=1.0, y=None):
        adopt(spot(r, name, x, z, yaw, y), fn, scale=scale)
        taken.append((x, z, radius))

    put("Gate", GATE[0], GATE[1], 0, fixed.raid_gate, 5)
    put("Tower", 6.0, 36.6, 180, landmarks.watchtower, 2.6, 0.9)
    # builders' yard right of the gate: hut, timber, sand
    put("Builders", 26.0, 37.2, 0, fixed.builder_house, 3.8)
    g = spot(r, "Timber", 30.6, 36.6, 8)
    for row, n in enumerate((4, 3, 2)):
        for i in range(n):
            cyl("Deco_Beam", 0.2, 3.2, (-0.6 + row * 0.2 + i * 0.4, 0.2 + row * 0.34, 0), ms("wood_d", "wood_x", "wood_n"), g, verts=7, rot=(90, 0, 0), tone=lambda f: 2 if abs(f.normal.y) > 0.8 else f.index % 2)
    taken.append((30.6, 36.6, 2.0))
    g = spot(r, "SandHeap", 22.0, 35.0)
    blob("Deco_Sand", (1.0, 0.75, 0.9), (0, 0.1, 0), ms("sand_d", "sand", "sand_l"), g, seed=4, squash_below=-0.02)
    seg("Deco_Shovel", (0.5, 0.35, -0.5), (0.95, 1.35, -0.75), 0.05, 0.05, m("wood_n"), g)
    taken.append((22.0, 35.0, 1.4))
    # garden behind the east fence
    put("Greenhouse", 36.4, 5.5, -90, stories.Greenhouse_Broken, 2.8)
    for i, (x, z) in enumerate(((35.6, 10.0), (35.6, 12.0), (38.2, 11.0))):
        put("Bed%d" % i, x, z, 0, plants.veg_bed, 1.2)
    put("Coop", 36.2, 21.0, -90, stories.Coop, 1.7)
    for i, (x, z) in enumerate(((34.6, 19.3), (35.0, 23.2), (37.6, 19.0))):
        put("Hen%d" % i, x, z, 70 * i, life.hen, 0.4)
    # water tank on its stand
    g = spot(r, "WaterTank", 36.0, 15.8)
    for sx in (-1, 1):
        for sz in (-1, 1):
            seg("Deco_Leg", (sx * 1.15, 0, sz * 1.15), (sx * 0.85, 2.6, sz * 0.85), 0.16, 0.16, m("wood_d"), g)
        seg("Deco_Cross", (sx * 1.1, 0.4, -1.1), (sx * 0.9, 2.3, 0.9), 0.08, 0.08, m("wood"), g)
        seg("Deco_Cross", (-1.1, 0.4, sx * 1.1), (0.9, 2.3, sx * 0.9), 0.08, 0.08, m("wood"), g)
    box("Deco_Stage", (2.3, 0.14, 2.3), (0, 2.66, 0), ms("wood_x", "wood"), g, bevel=0.02, tone=lambda f: 1 if f.normal.y > 0.5 else 0)
    cyl("Deco_Tank", 1.02, 1.7, (0, 3.58, 0), ms("rust", "tin_d", "tin", "tin_d", "tin"), g, verts=12, bevel=0.03, tone=lambda f: (f.index * 5) % 5)
    for y in (2.95, 3.6, 4.2):
        cyl("Deco_Hoop", 1.05, 0.07, (0, y, 0), m("steel_d"), g, verts=12)
    cyl("Deco_Lid", 1.12, 0.5, (0, 4.68, 0), ms("rust_d", "rust"), g, verts=12, r2=0.12, tone=lambda f: f.index % 2)
    seg("Deco_Pipe", (-0.6, 2.6, -0.6), (-0.75, 0.0, -0.75), 0.1, 0.1, m("steel"), g)
    taken.append((36.0, 15.8, 2.0))
    # people sleep behind the workshop
    put("TentA", 36.4, 27.4, -90, life.Tent_Small, 1.7)
    put("TentB", 36.6, 30.8, -70, life.Tent_Small, 1.7)
    put("CampRest", 34.6, 29.2, 30, life.Campfire, 1.0)
    # the power line: four masts, sagging wires, one lead down to the workshop
    masts = [(34.2, -12.0), (34.2, 2.0), (34.2, 17.6), (34.2, 33.4), (34.2, 49.0)]
    for i, (x, z) in enumerate(masts):
        put("Mast%d" % i, x, z, 0, street.Pole_Power, 0.8)
    g = spot(r, "Wires", 16, 16, y=0)
    for (x, z0), (_, z1) in zip(masts, masts[1:]):
        for dx, top in ((-0.78, 6.0), (0.0, 6.4), (0.78, 6.0)):
            a, b = z0 + 1.2, z1 - 1.2
            line = [(x + dx - 16, top + (height(x, z0) * (1 - t) + height(x, z1) * t) - 0.9 * math.sin(math.pi * t), a + (b - a) * t - 16) for t in [k / 5 for k in range(6)]]
            for p, q in zip(line, line[1:]):
                seg("Deco_Wire", p, q, 0.03, 0.03, m("black"), g)
    for p, q in (((34.1, 6.0, 33.4), (33.0, 4.5, 31.6)), ((33.0, 4.5, 31.6), (31.6, 3.0, 28.8))):
        seg("Deco_Wire", (p[0] - 16, p[1], p[2] - 16), (q[0] - 16, q[1], q[2] - 16), 0.03, 0.03, m("black"), g)
    # a car that did not make it, on the road out; barriers beside the gate
    put("BarrierA", 11.0, 32.9, 180, street.roadblock, 1.2)
    put("BarrierB", 21.0, 33.0, 180, street.roadblock, 1.2)
    # near side, all low: a field wall, hay, a fallen tree, crops
    for i, (x, z, yaw) in enumerate(((-2.4, 2.0, 90), (-2.4, 4.6, 90), (-2.5, 12.4, 90), (-2.3, 20.4, 90), (-2.4, 23.0, 90), (3.4, -2.4, 0), (6.0, -2.3, 0), (14.6, -2.4, 0), (24.2, -2.4, 0), (26.8, -2.5, 0))):
        put("Wall%d" % i, x, z, yaw, street.Wall_Stone, 1.4)
    put("HayA", -5.4, 15.6, 30, plants.hay_bale, 1.4)
    put("HayB", -6.6, 18.0, 80, plants.hay_bale, 1.4)
    put("Fallen", 20.0, -5.2, 12, plants.Tree_Fallen, 2.6)
    for i in range(5):
        put("Crop%d" % i, 8.0 + i * 1.2, -6.6, 90, stories.Crop_Row, 1.2)
    put("TroughOut", -4.2, 8.4, 80, street.trough, 1.2)
    return taken


def nature(r, taken):
    rng = random.Random(17)

    def put(kind, fn, x, z, scale, radius):
        g = spot(r, kind, x, z, rng.uniform(0, 360))
        g.location.z -= 0.04
        adopt(g, fn, scale=scale)
        taken.append((x, z, radius))
    count = tries = 0
    while count < 38 and tries < 2500:  # forest on the far sides
        tries += 1
        x, z = rng.uniform(-14, 56), rng.uniform(-14, 56)
        out = max(x - PLOT, z - PLOT)
        if out < 6.5 or x + z < 34 or not free(x, z, taken, 1.6):
            continue
        put("Pine", plants.tree_pine if count % 4 else plants.tree_leaf, x, z, rng.uniform(0.85, 1.3), 1.5)
        count += 1
    count = tries = 0
    while count < 26 and tries < 2000:  # bushes all around, low enough for the near side
        tries += 1
        x, z = rng.uniform(-13, 46), rng.uniform(-13, 46)
        if not free(x, z, taken, 0.9) or (min(x, z) > -2 and max(x, z) < 34):
            continue
        put("Bush", plants.bush, x, z, rng.uniform(0.7, 1.15), 0.8)
        count += 1
    for i in range(48):
        x, z = rng.uniform(-14, 50), rng.uniform(-14, 50)
        if not free(x, z, taken, 0.5):
            continue
        s = rng.uniform(0.18, 0.75)
        g = spot(r, "Rock", x, z, rng.uniform(0, 360))
        blob("Deco_Rock", (s * 1.2, s * 0.8, s), (0, s * 0.35, 0), ms("stone_d", "stone", "stone_l"), g, seed=i, subdiv=1 if s < 0.4 else 2, squash_below=-s * 0.3)
        if s > 0.45:
            blob("Deco_Rock", (s * 0.5, s * 0.36, s * 0.45), (s * 1.2, s * 0.14, s * 0.3), ms("stone_d", "stone", "stone_l"), g, seed=i + 60, subdiv=1, squash_below=-0.05)
    for i in range(170):  # standing grass, thick along the fence and the road
        x, z = rng.uniform(-11, 44), rng.uniform(-11, 44)
        if i % 3 == 0:
            t = rng.uniform(-1, 33)
            x, z = [(t, 32.9), (32.9, t), (-0.9, t), (t, -0.9)][i // 3 % 4]
            x, z = x + rng.uniform(-0.3, 0.3), z + rng.uniform(-0.3, 0.3)
        if (0 < x < PLOT and 0 < z < PLOT) or road_distance(x, z) < 2.2 or any(math.hypot(x - a, z - b) < c * 0.7 for a, b, c in taken[:45]):
            continue
        g = spot(r, "Tuft", x, z, rng.uniform(0, 360))
        adopt(g, stories.Flower_Patch if i % 9 == 4 else stories.Grass_Tuft, scale=rng.uniform(0.8, 1.35))


def hub_environment():
    r = lp.empty("Hub_Environment")
    r.location = bev.U(16, 0, 16)
    ground(r)
    nature(r, places(r))
    return r


# ---------------------------------------------------------------- picture of the whole camp

DEFAULTS = [("armor_dealer", stalls, "dealer_armor", 10, 11, 4, 3), ("armor_forge", buildings, "ArmorForge", 11, 2, 4, 4), ("container", buildings, "Container", 2, 11, 4, 4),
            ("scrap", stalls, "dealer_scrap", 26, 11, 4, 3), ("storage", buildings, "Storage", 20, 2, 4, 4), ("tailor", stalls, "tailor", 24, 20, 4, 3),
            ("trader", stalls, "stall", 4, 20, 4, 3), ("weapon", stalls, "dealer_weapon", 10, 20, 4, 3), ("forge", buildings, "WeaponForge", 2, 2, 4, 4)]


def painted(name, picture, scale=1.0):
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    nt = mt.node_tree
    p = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(picture)
    nt.links.new(t.outputs[0], p.inputs["Base Color"])
    p.inputs["Roughness"].default_value = 1.0
    return mt


def overview(names, with_buildings=True):
    from camp.run import show_level
    lp.reset()
    env = hub_environment()
    dress = dressing.camp_dressing()
    roots = [env, dress]
    for key, mod, name, x, z, w, d in DEFAULTS if with_buildings else ():
        o = mod.MODELS[name][1]()
        show_level(o, 5)
        o.location = bev.U(x + w / 2, 0, z + d / 2)
        roots.append(o)
    for fn, x, z in ((fixed.home_tent, 19, 19), (fixed.signpost, 16, 29.5)):
        o = fn()
        o.location = bev.U(x, 0, z)
        roots.append(o)
    for i in range(16):
        for far in (0, 1):
            if far and 12 <= i * 2 + 1 <= 20:
                continue
            o = deco.fence_()
            o.location = bev.U(*((i * 2 + 1, 0, 32) if far else (32, 0, i * 2 + 1)))
            o.rotation_euler = bev.conv((0, 90 if far else 0, 0))
            roots.append(o)
    style.finish(roots)
    art = os.path.join(PROJ, "Assets", "_Project", "Art", "Textures", "Ground")
    for o in env.children_recursive:
        k = {"Env_Ground": "meadow", "Env_Road": "dirt", "Env_RoadEdge": "trampled"}.get(o.name)
        if k:
            o.data.materials[0] = painted(k, os.path.join(art, k + ".png"))
    bpy.ops.mesh.primitive_plane_add(size=32, location=bev.U(16, 0, 16))
    plot = bpy.context.object
    plot.data.materials.append(painted("plot", os.path.join(PROJ, "Assets", "_Project", "Resources", "Textures", "BaseGround_Flat.png")))
    for loop in plot.data.loops:  # Unity x = -Blender x, z = -y
        co = plot.data.vertices[loop.vertex_index].co
        plot.data.uv_layers[0].data[loop.index].uv = (0.5 - co.x / 32, 0.5 - co.y / 32)
    sc = bpy.context.scene
    cam, sun, gnd = contract.setup_stage(sc, 32)
    bpy.data.objects.remove(gnd, do_unlink=True)
    sc.render.resolution_x, sc.render.resolution_y = 1800, 1000
    d = Vector(bev.U(-math.cos(math.radians(50)) * 0.7071, math.sin(math.radians(50)), -math.cos(math.radians(50)) * 0.7071))
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    cam.data.clip_end = 500
    out = os.path.join(PROJ, "docs", "devlog", "camp-neu")
    for name, x, z, size in names:
        cam.data.ortho_scale = size
        cam.location = Vector(bev.U(x, 0, z)) + d * 90
        sc.render.filepath = os.path.join(out, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("overview", name)


VIEWS = [("camp-gesamt", 16, 16, 62), ("camp-mitte", 19, 13.5, 24), ("camp-tor", 17, 29, 26), ("camp-werkstatt", 28.5, 24.5, 24), ("camp-garten", 5.5, 26, 24), ("camp-westen", 7, 12, 26)]


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--export", action="store_true")
    ap.add_argument("--overview", action="store_true")
    ap.add_argument("--empty", action="store_true", help="overview of a new camp, without buildings")
    ap.add_argument("--views", default="")
    a = ap.parse_args(argv)
    if a.export:
        lp.reset()
        common.CELL = 4.0  # scenery is culled in 16 m chunks: fewer, bigger parts than on a building
        r = hub_environment()
        path = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Environment", "Hub_Environment.fbx")
        lp.export_fbx(path, [r])
        parts = [o for o in r.children_recursive if o.type == 'MESH']
        print("environment", len(parts), "parts", sum(len(p.vertices) - 2 for o in parts for p in o.data.polygons), "tris")
    if a.overview:
        views = [v for v in VIEWS if not a.views or v[0] in a.views.split(",")]
        if a.empty:
            views = [(n + "-leer", x, z, s) for n, x, z, s in views]
        overview(views, not a.empty)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    sys.stdout.flush()
