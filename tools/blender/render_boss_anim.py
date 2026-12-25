"""Builds, checks, draws and exports the boss moves of boss_anim.py.

    blender -b --factory-startup --python tools/blender/render_boss_anim.py -- [export] [check] [sheets] [only=A,B] [out=folder] [side]

export  Assets/_Project/Art/Models/BossClips.fbx (then in Unity: Dustline > Build Boss Clips)
check   lowest points of body and gear, how high the gun points (bullets start at the muzzle), how far the body leaves its place
sheets  one row per move, eight pictures from the camera of the game, with the gear of the boss: docs/devlog/industrial/boss-anim (out=folder: elsewhere)
"""
import math
import os
import sys
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
os.environ["DUSTLINE_ROOT"] = ROOT
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["check"]
opts = dict(a.split("=", 1) for a in args if "=" in a)
OUT = opts.get("out", os.path.join(ROOT, "docs", "devlog", "industrial", "boss-anim"))
ONLY = opts["only"].split(",") if "only" in opts else None

bpy.ops.wm.read_factory_settings(use_empty=True)
ns = {"__file__": os.path.join(HERE, "char5.py"), "__name__": "char5"}
sys.argv = sys.argv[:1]          # "export" is meant for this script, not for char5.py
exec(compile(open(ns["__file__"], encoding="utf-8").read(), "char5.py", "exec"), ns)
arm, lp, ca = ns["arm"], ns["lp"], ns["char_anim"]
sys.path.insert(0, HERE)
import boss_anim as ba
# these have no clips of their own (BossMoves.Moves): for the pictures only, never exported
if "export" not in args:
    for table in (ba.CLIPS, ba.CONTACT, ba.KEYS):
        for his, borrowed in (("Lampman", "Compactor"), ("Weatherman", "Compactor"), ("Lineman", "Poacher"), ("Announcer", "Switchman")):
            table.update({n.replace(borrowed, his): v for n, v in table.items() if n.startswith(borrowed + "_")})

MODELS = os.path.join(ROOT, "Assets", "_Project", "Art", "Models")
SWITCHED = ("Hair_", "Hat_", "Backpack_", "Extra_", "Gear_")
# as in IndustrialEnemyBuilder.Bosses: extras, colors, gun, gear on a bone, what the left hand holds, scale
BOSSES = {
    "Foreman": dict(wear=("Extra_Apron", "Extra_Beard"), top="#26282C", pants="#5B4632", skin="#C98F66", hair="#6A4A30", gun="rivet_cannon",
                    gear=[("Acc_WeldMask", "Head", (0, 0, -0.093)), ("Acc_RivetShoulders", "Chest", (0, 0, -0.028))], left="Acc_SledgeHammer", scale=1.45),
    "Dynamo": dict(wear=("Hair_Long", "Extra_Vest", "Extra_Glasses"), top="#3E5F8A", pants="#26282C", skin="#E8B48F", hair="#3A2A20", gun="storm_coil",
                   gear=[("Acc_InsulatorHelm", "Head", (0, 0, 0.18)), ("Acc_CoilPack", "Chest", (0, 0.4, -0.298))], left=None, scale=1.3),
    "Compactor": dict(wear=("Hair_Mohawk", "Extra_Tape", "Extra_Beard"), top="#9A3B32", pants="#26282C", skin="#8A5A3C", hair="#A03A20", gun="scrap_launcher",
                      gear=[("Acc_TirePlates", "Chest", (0, 0, -0.048))], left="Acc_CarDoor", scale=1.5),
    # as in HarvestEnemyBuilder: an own body (make_reaper.py), only the boots are the ordinary ones
    "Reaper": dict(wear=(), only=("Boot", "Toecap"), body="Reaper_Body", eyes=True, top="#26282C", pants="#3B342C", skin="#CDBF9C", hair="#26282C",
                   gun="Acc_ReaperScythe", gear=[("Acc_ReaperHat", "Head", None)], left="Acc_ReaperSickle", scale=1.42),
    # as in DepotEnemyBuilder (switchman/make_switchman.py); the lantern hangs straight down whatever the hand does
    "Switchman": dict(wear=(), only=("Boot", "Toecap"), body="Switchman_Body", eyes=True, eye=((0.053, -0.139, 1.108), (0.040, 0.024, 0.026), "#FFC46B"), folder=os.path.join("Depot", "Enemies"),
                      top="#26282C", pants="#2A2B2E", skin="#BFA48C", hair="#26282C", gun="Acc_SwitchLever", gear=[("Acc_SwitchmanCap", "Head", None)],
                      left="Acc_SignalLantern", hangs=True, scale=1.45),
    # as in ForestEnemyBuilder (poacher/make_poacher.py): snowshoes and pack are part of the body, the trap is in his hand for the throw only
    "Poacher": dict(wear=(), only=("Boot", "Toecap"), body="Poacher_Body", eyes=True, eye=((0.053, -0.146, 1.106), (0.032, 0.020, 0.020), "#FFD9A0"), folder=os.path.join("Forest", "Enemies"),
                    top="#38291F", pants="#293C31", skin="#C39A7E", hair="#98948C", gun="Acc_PoacherRifle", gear=[("Acc_PoacherHat", "Head", None)],
                    left="Acc_PoacherTrap", lamp="Acc_PoacherLamp", scale=1.5),
    # as in QuarryEnemyBuilder (powderman/make_powderman.py): the eyes are part of the body, the left hand changes what it holds
    "Powderman": dict(wear=(), only=("Boot", "Toecap"), body="Powderman_Body", folder=os.path.join("Quarry", "Enemies"), top="#3E5C78", pants="#3C3A38", skin="#D2A07C", hair="#EFEBE0",
                      gun="Acc_PowdermanBox", gear=[], left=None, scale=1.5),
    # as in OldTownEnemyBuilder (bullnuss/make_bullnuss.py): the nut leaves his hand, the shells close, the helmet comes off
    "Bullnuss": dict(wear=(), only=("Boot", "Toecap"), body="Bullnuss_Body", folder=os.path.join("OldTown", "Enemies"), top="#A8483C", pants="#3B2E38", skin="#C48D68", hair="#2B221E",
                     gun="Acc_BullnussNut", gear=[], left=None, scale=1.65),
    # as in CheckpointEnemyBuilder (paulingo/make_paulingo.py): his own shoes too, so nothing of the ordinary figure is left
    "Paulingo": dict(wear=(), only=("Nothing",), body="Paulingo_Body", folder=os.path.join("Checkpoint", "Enemies"), top="#2C2D34", pants="#25272F", skin="#D3A07C", hair="#4A3527",
                     gun="Acc_PaulingoBottle", gear=[], left=None, scale=1.35),
    # as in HarborEnemyBuilder (dschungelmungel/make_dschungelmungel.py): barefoot, nothing of the ordinary figure is left
    "Dschungelmungel": dict(wear=(), only=("Nothing",), body="Mungel_Body", folder=os.path.join("Harbor", "Enemies"), top="#E7DEC8", pants="#33506B", skin="#CF9670", hair="#8A8378",
                            gun="Acc_MungelCoconut", gear=[], left=None, scale=1.6),
    # as in MineEnemyBuilder (lampman/make_lampman.py): moves with the clips of the Compactor (BossMoves), the lamp upright where the door is
    "Lampman": dict(wear=(), only=("Nothing",), body="Lampman_Body", eyes=True, eye=((0.050, -0.172, 1.123), (0.052, 0.020, 0.052), "#FFB45A"), folder=os.path.join("Mine", "Enemies"), top="#7E2020", pants="#33251D",
                    skin="#D8B48A", hair="#2B1C15", gun="Acc_LampmanGun", gear=[], left="Acc_LampmanLamp", upright=True, scale=1.9),
    # as in SignalEnemyBuilder (signalboss/): clips of the Poacher, the Compactor and the Switchman
    "Lineman": dict(wear=(), only=("Nothing",), body="Lineman_Body", folder=os.path.join("Signal", "Enemies"), top="#D8692C", pants="#A2481C", skin="#C98F66", hair="#2B1C15", gun="Acc_LinemanGun", gear=[], left=None, scale=1.35),
    "Weatherman": dict(wear=(), only=("Nothing",), body="Weatherman_Body", folder=os.path.join("Signal", "Enemies"), top="#D9AE2E", pants="#3A4650", skin="#D9A17C", hair="#ECE8DC", gun="Acc_WeathermanHorn", gear=[],
                       left="Acc_WeathermanUmbrella", upright=True, scale=1.7),
    "Announcer": dict(wear=(), only=("Nothing",), body="Announcer_Body", folder=os.path.join("Signal", "Enemies"), top="#7A2436", pants="#1F2024", skin="#E6C3A6", hair="#D5D8DC", gun="Acc_AnnouncerStand", gear=[],
                      left="Acc_AnnouncerPapers", upright=True, scale=1.45),
}
HARVEST = os.path.join("Harvest", "Enemies")
SPARE = Vector((0.150, 0.232, 0.690))
LAMP = Vector((0.236, 0.268, 1.086))
# the Powderman (PowdermanOutfit): the barrel from the chest bone, and model, along the hand or upright, place from the palm
BARREL = Vector((0, 0.375, 0.07))
HANDS = {"stick": ("Acc_PowdermanStick", False, 0.0), "keg": ("Acc_PowdermanKeg", False, -0.275), "horn": ("Acc_PowdermanHorn", True, 0.0), "muffs": ("Acc_PowdermanMuffs", False, -0.3)}
# the Bullnuss (BullnussOutfit): a shell on the shoulder from the chest bone, its long axis and its arch, its size there; closed
# in front of him from the middle between his feet; where the helmet sits from the palm on its horn
WORN_AT, WORN_LONG, WORN_ARCH, WORN_SIZE, WORN_ARM = Vector((-0.300, 0.020, 0.115)), Vector((0.05, -1, 0.06)), Vector((-0.72, 0, 0.70)), 0.52, 0.45
SHUT_AT = Vector((-0.006, -0.20, 0.66))
HELD = Vector((-0.326, 0.030, -0.305))
# Paulingo (PaulingoOutfit): what the right hand holds, place from the grip; the mask in his left hand; phases for the sheets
RIGHT = {"sack": ("Acc_PaulingoSackHeld", (0, 0, 0)), "canister": ("Acc_PaulingoCanister", (0, 0, 0)), "shotgun": ("Acc_PaulingoShotgun", (0, 0, 0)), "crate": ("Acc_PaulingoCrate", (0.264, 0, -0.03)), "smoke": ("Acc_PaulingoSmoke", (0, 0, 0))}
MASK = Vector((-0.12, 0, -1.22))
PARROT = (0.270, 0.0, 1.050)
PHASE = int(opts.get("phase", 1))
HEAD0 = {b.name: b.head_local.copy() for b in arm.data.bones}


def group(o):
    while o is not None:
        if o.name.startswith(SWITCHED):
            return o.name.split("__")[0]
        o = o.parent
    return None


def bone_of(o):
    while o is not None:
        if o.parent_type == 'BONE':
            return o.parent_bone
        o = o.parent
    return None


# Character.fbx stands in the pose char5 left behind when it was written. Unity may drop a curve that never
# leaves the pose of its own file, so BossClips.fbx has to stand in exactly the same one.
bpy.context.scene.frame_set(bpy.context.scene.frame_current)
STAND = {p.name: p.matrix_basis.copy() for p in arm.pose.bones}
arm.animation_data_clear()
for p in arm.pose.bones:
    p.matrix_basis = Matrix()
bpy.context.view_layer.update()
PARTS = [(o.name, group(o), bone_of(o), o.data, o.matrix_world.copy()) for o in bpy.data.objects if o.type == 'MESH']
HOLD = bpy.data.objects["HandHold"].matrix_world.copy()


def imported(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    out = [(o.data, o.matrix_world.copy()) for o in new if o.type == 'MESH']
    tip = next((o.matrix_world.translation.copy() for o in new if o.name.startswith("MuzzlePoint")), None)
    # where the model has its bones (make_reaper.py), and its "Attach" point
    imported.bones = [o.parent.name[6:].split(".")[0] if o.parent and o.parent.name.startswith("Pivot_") else None for o in new if o.type == 'MESH']
    imported.attach = next((o.matrix_world.translation.copy() for o in new if o.name.startswith("Attach")), None)
    for o in new:
        bpy.data.objects.remove(o)
    return out, tip


def worn_turn():
    """Turn of the right shell on the shoulder: upright axis along his shoulder, the arch up and outwards."""
    def frame(a, b):
        a = a.normalized()
        b = (b - a * b.dot(a)).normalized()
        return Matrix((a, b, a.cross(b))).transposed()
    return frame(WORN_LONG, WORN_ARCH) @ frame(Vector((0, 0, 1)), Vector((-0.8, -0.6, 0))).transposed()


MIRROR = Matrix.Diagonal((-1, 1, 1, 1))


def outfit(boss):
    """All meshes of a boss in the rest pose: (kind, bone, mesh, matrix, color overrides)."""
    b, out = BOSSES[boss], []
    tint = {"Mat_" + k: lp.mat("Mat_" + boss + k, b[c], 0.9) for k, c in (("Top", "top"), ("Pants", "pants"), ("Skin", "skin"), ("Hair", "hair"))}
    for name, g, bone, data, m in PARTS:
        if (g is None and name.startswith(b.get("only", ""))) or g in b["wear"]:
            out.append(("body", bone, data, m, tint))
    held = Matrix.Rotation(math.radians(90), 4, 'X')
    enemies = os.path.join(MODELS, b.get("folder", HARVEST) if "body" in b else os.path.join("Industrial", "Enemies"))
    meshes, tip = imported(os.path.join(enemies if "body" in b else os.path.join(MODELS, "Items"), b["gun"] + ".fbx"))
    out += [("gun", "HandR", d, HOLD @ held @ m, {}) for d, m in meshes]
    muzzle = HOLD @ held @ tip
    for model, bone, at in b["gear"]:
        found = imported(os.path.join(enemies, model + ".fbx"))[0]
        out += [("worn", bone, d, Matrix.Translation(HEAD0[bone] + (Vector(at) if at else -imported.attach)) @ m, {}) for d, m in found]
    if "body" in b:
        found = imported(os.path.join(enemies, b["body"] + ".fbx"))[0]
        out += [("body", bone, d, m, {}) for (d, m), bone in zip(found, imported.bones)]
    if b.get("hangs"):
        # the spare lantern at the back of his belt (SwitchmanOutfit.Belt)
        found = [f for f in imported(os.path.join(enemies, b["left"] + ".fbx"))[0] if not f[0].name.startswith("glow_")]
        out += [("belt", "Pelvis", d, Matrix.Translation(SPARE) @ Matrix.Diagonal((0.8, 0.8, 0.8, 1)) @ m, {}) for d, m in found]
    elif b.get("lamp"):
        # on the hook of his pack (PoacherOutfit.Hook)
        out += [("glow_lamp" if d.name.startswith("glow_") else "worn", "Chest", d, Matrix.Translation(LAMP) @ m, {}) for d, m in imported(os.path.join(enemies, b["lamp"] + ".fbx"))[0]]
    elif boss == "Powderman":
        for kind, model, bone, at in (("cups", "Acc_PowdermanMuffs", "Head", Vector()), ("barrel", "Acc_PowdermanBarrel", "Chest", BARREL)):
            out += [(kind, bone, d, Matrix.Translation(HEAD0[bone] + at) @ m, {}) for d, m in imported(os.path.join(enemies, model + ".fbx"))[0]]
        for kind, (model, along, under) in HANDS.items():
            place = Matrix.Translation(HEAD0["HandL"] + ca.PALM["L"] + Vector((0, 0, under))) @ (held if along else Matrix())
            out += [(kind, "HandL", d, place @ m, {}) for d, m in imported(os.path.join(enemies, model + ".fbx"))[0]]
    elif boss == "Bullnuss":
        for kind, bone, place in (("helmet", "Head", Matrix.Translation(HEAD0["Head"])), ("held", "HandL", Matrix.Translation(HEAD0["HandL"] + ca.PALM["L"] + HELD))):
            out += [(kind, bone, d, place @ m, {}) for d, m in imported(os.path.join(enemies, "Acc_BullnussHelmet.fbx"))[0]]
        right = Matrix.Translation(HEAD0["Chest"] + WORN_AT) @ worn_turn().to_4x4() @ Matrix.Diagonal((WORN_SIZE, WORN_SIZE, WORN_SIZE, 1))
        shut = Matrix.Translation(SHUT_AT)
        for side in "RL":
            for d, m in imported(os.path.join(enemies, "Acc_BullnussShell" + side + ".fbx"))[0]:
                for kind, bone, place in (("shell" + side, "Chest", right), ("shut" + side, "Pelvis", shut)):
                    out.append((kind, bone, d, (place if side == "R" else MIRROR @ place @ MIRROR) @ m, {}))
    elif boss == "Paulingo":
        for kind, model in (("mask_on", "Mask"), ("face", "Face"), ("hood1", "HoodUp"), ("hood2", "HoodDown"), ("burnt", "Burnt")):
            found = imported(os.path.join(enemies, "Paulingo_" + model + ".fbx"))[0]
            out += [(kind, bone, d, m, {}) for (d, m), bone in zip(found, imported.bones)]
        out += [("back", "Chest", d, Matrix.Translation(HEAD0["Chest"]) @ m, {}) for d, m in imported(os.path.join(enemies, "Acc_PaulingoSack.fbx"))[0]]
        for kind, (model, at) in RIGHT.items():
            out += [(kind, "HandR", d, HOLD @ held @ Matrix.Translation(at) @ m, {}) for d, m in imported(os.path.join(enemies, model + ".fbx"))[0]]
        palm = Matrix.Translation(HEAD0["HandL"] + ca.PALM["L"]) @ held
        out += [("gun2", "HandL", d, palm @ m, {}) for d, m in imported(os.path.join(enemies, "Acc_PaulingoBottle.fbx"))[0]]
        out += [("mask", "HandL", d, palm @ Matrix.Translation(MASK) @ m, {}) for d, m in imported(os.path.join(enemies, "Paulingo_Mask.fbx"))[0]]
    elif boss == "Dschungelmungel":
        for kind, model in (("face", "Head"), ("mask1", "Mask"), ("mask3", "MaskCracked"), ("buds", "Buds"), ("vines", "Vines"), ("bloom", "Bloom")):
            found = imported(os.path.join(enemies, "Mungel_" + model + ".fbx"))[0]
            out += [(kind, bone, d, m, {}) for (d, m), bone in zip(found, imported.bones)]
        palm = Matrix.Translation(HEAD0["HandL"] + ca.PALM["L"]) @ held
        out += [("mask_held", "HandL", d, palm @ Matrix.Translation(MASK) @ m, {}) for d, m in imported(os.path.join(enemies, "Mungel_MaskCracked.fbx"))[0]]
        # on the left shoulder (MungelParrot.Seat)
        out += [("bird", "Chest", d, Matrix.Translation(Vector(PARROT)) @ Matrix.Diagonal((0.72, 0.72, 0.72, 1)) @ m, {}) for d, m in imported(os.path.join(enemies, "Captain_Peanut.fbx"))[0]]
    elif "body" in b and b["left"] and not b.get("upright"):
        found = imported(os.path.join(enemies, b["left"] + ".fbx"))[0]
        # ReaperOutfit.Belt: two sickles crossed on his back, tucked into the rope; the grip and where blade and edge point
        for side, depth in ((-1, 0.172), (1, 0.190)):
            z, y = Vector((-0.64 * side, 0, 0.77)), Vector((0.77 * side, 0, 0.64))
            turn = Matrix(((-z).cross(y), -z, y)).transposed().to_4x4()
            out += [("belt" + str(side), "Chest", d, Matrix.Translation((0.03 * side, depth, 0.655)) @ turn @ m, {}) for d, m in found]
    if b.get("eyes"):
        at, size, warm = b.get("eye", ((0.056, -0.148, 1.10), (0.046, 0.030, 0.030), "#FFC24A"))
        glow = lp.mat("Glow_Eye" + (boss if "eye" in b else ""), warm, 0.4)
        bsdf = next(n for n in glow.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
        bsdf.inputs['Emission Color'].default_value = lp.hex_color(warm)
        bsdf.inputs['Emission Strength'].default_value = 1.6
        bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.5)
        ball = bpy.context.active_object
        ball.data.materials.append(glow)
        out += [("body", "Head", ball.data, Matrix.Translation((at[0] * side, at[1], at[2])) @ Matrix.Diagonal((*size, 1)), {}) for side in (-1, 1)]
        bpy.data.objects.remove(ball)
    if b["left"]:
        palm = HEAD0["HandL"] + ca.PALM["L"]
        # the door hangs upright by its handle (BossAnimator.DoorGrip), the hammer points along the hand like a gun
        place = Matrix.Translation(palm - Vector((0, 0.09, 0.68))) if b["left"] == "Acc_CarDoor" else Matrix.Translation(palm) @ (Matrix() if b.get("hangs") or b.get("lamp") or b.get("upright") else held)
        out += [(d.name.split(".")[0] if d.name.startswith("glow_") else "left", "HandL", d, place @ m, {}) for d, m in imported(os.path.join(enemies, b["left"] + ".fbx"))[0]]
    return out, muzzle


OUTFITS = {k: outfit(k) for k in BOSSES}
POINTS = {}
for k, (parts, _) in OUTFITS.items():
    for kind, bone, data, m, _ in parts:
        co = np.empty(len(data.vertices) * 3)
        data.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3) @ np.array(m.to_3x3()).T + np.array(m.translation) - np.array(HEAD0[bone])
        POINTS.setdefault(k, {}).setdefault(kind, {}).setdefault(bone, []).append(co)
    for kind in POINTS[k]:
        POINTS[k][kind] = {b: np.vstack(v) for b, v in POINTS[k][kind].items()}


def world(rig, boss, kind):
    out = []
    for bone, co in POINTS[boss].get(kind, {}).items():
        q, p = rig.fk(bone)
        out.append(co @ np.array(q.to_matrix()).T + np.array(p))
    return np.vstack(out) if out else np.zeros((1, 3)) + 1


if "Bullnuss" in BOSSES:
    # for BullnussOutfit.WornAt, WornTurn (Unity axes)
    u = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
    w = (u @ worn_turn() @ u.inverted()).to_quaternion()
    print("shell worn at", tuple(round(c, 3) for c in u @ WORN_AT), "turn", tuple(round(c, 5) for c in (w.x, w.y, w.z, w.w)), "held", tuple(round(c, 3) for c in u @ HELD))

current = [None]
ba.FLOOR = lambda rig: min(world(rig, current[0], "body")[:, 2].min(), world(rig, current[0], "worn")[:, 2].min())
rig = ca.Rig(arm)


def check():
    for name, (seconds, pose) in ba.CLIPS.items():
        if ONLY and name not in ONLY:
            continue
        boss = current[0] = name.split("_")[0]
        scale = BOSSES[boss]["scale"] * 1.1
        low = {k: (9, 0) for k in ("body", "gun", "left")}
        muzzle, out, clash = [], 0, []
        for i in range(0, round(seconds * 60) + 1, 2):
            t = i / 60
            pose(rig, t)
            for kind in low:
                z = world(rig, boss, kind)[:, 2].min()
                if z < low[kind][0]:
                    low[kind] = (z, t)
            q, p = rig.fk("HandR")
            muzzle.append(((p + q @ (OUTFITS[boss][1] - HEAD0["HandR"])).z * scale, t))
            hip = rig.fk("Pelvis")[1]
            out = max(out, math.hypot(hip.x, hip.y) * scale)
            hq, hp = rig.fk("Head")
            cq, cp = rig.fk("Chest")
            for kind in ("gun", "left"):
                w = world(rig, boss, kind)
                skull = np.array(hp + hq @ Vector((0, 0, 0.105)))
                if np.linalg.norm(w - skull, axis=1).min() < 0.19:
                    clash.append(f"{kind}/head {t:.2f}")
                # trunk as a box around the chest bone
                loc = (w - np.array(cp)) @ np.array(cq.to_matrix())
                deep = (abs(loc[:, 0]) < 0.24) & (abs(loc[:, 1]) < 0.18) & (loc[:, 2] > -0.25) & (loc[:, 2] < 0.12)
                if deep.any():
                    clash.append(f"{kind}/chest {t:.2f}")
        print(f"{name:20s} body {low['body'][0]:+.3f}@{low['body'][1]:.2f}  gun {low['gun'][0]:+.3f}@{low['gun'][1]:.2f}  left {low['left'][0]:+.3f}@{low['left'][1]:.2f}"
              f"  muzzle {min(muzzle)[0]:.2f}..{max(muzzle)[0]:.2f}m@{max(muzzle)[1]:.2f}  hips off {out:.2f}m  {('CLASH ' + ', '.join(clash[:6]) + f' ({len(clash)})') if clash else ''}")


def snapshot(boss, name, t, at, yaw):
    current[0] = boss
    ba.CLIPS[name][1](rig, t)
    place = Matrix.Translation(Vector(at)) @ Matrix.Rotation(yaw, 4, 'Z')
    made = []
    for kind, bone, data, m, tint in OUTFITS[boss][0]:
        # the sickle is in the hand or on the belt
        if boss == "Reaper" and kind in ("left", "belt1") and ba.sickle_at(name, t) != ("hand" if kind == "left" else "belt"):
            continue
        if boss == "Poacher" and (kind == "left" and not ba.trap_at(name, t) or kind == "glow_lamp" and not ba.lamp_at(name, t)):
            continue
        if boss == "Powderman" and kind in ("cups", "barrel", *HANDS) and kind not in ba.powder_at(name, t):
            continue
        if boss == "Bullnuss" and kind != "body" and kind not in ba.bull_at(name, t):
            continue
        if boss == "Paulingo" and kind != "body":
            held = ba.hands_at(name, t)
            off = name == "Paulingo_Death" and t >= ba.MASK_OFF
            seen = dict(gun="bottle" in held, gun2=PHASE == 2 and "second" in held, mask_on=not off, face=off, hood1=PHASE == 1, hood2=PHASE > 1, burnt=PHASE == 3 and not off, back=PHASE < 3 and "sack" not in held)
            if not seen.get(kind, kind in held):
                continue
        if boss == "Dschungelmungel" and kind != "body":
            held = ba.mungel_at(name, t)
            off = "mask_held" in held
            seen = dict(face=True, bird=True, mask1=PHASE < 3 and not off, mask3=PHASE == 3 and not off, buds=PHASE == 1, vines=PHASE > 1, bloom=PHASE == 3)
            if not seen.get(kind, kind in held):
                continue
        q, p = rig.fk(bone)
        if kind.startswith("shut"):
            q, p = Quaternion(), HEAD0[bone]
        elif boss == "Bullnuss" and kind.startswith("shell"):
            # goes along with the arm by half: BullnussOutfit.Place
            aq, ap = rig.fk("Arm" + kind[-1])
            q = q.slerp(aq, WORN_ARM)
            p = ap - q @ (HEAD0["Arm" + kind[-1]] - HEAD0[bone])
        if BOSSES[boss].get("hangs") and (kind.startswith("glow_") or kind in ("left", "belt")):
            held, burns = ba.lantern_at(name, t)
            if (kind == "belt" and not held) or (kind != "belt" and not held) or (kind.startswith("glow_") and kind != burns):
                continue
            if kind != "belt":
                # upright, turned with the chest
                palm = p + q @ ca.PALM["L"]
                f = rig.fk("Chest")[0] @ Vector((0, -1, 0))
                q = Matrix.Rotation(math.atan2(f.x, -f.y), 3, 'Z').to_quaternion()
                p = palm - q @ ca.PALM["L"]
        o = bpy.data.objects.new("copy", data)
        bpy.context.collection.objects.link(o)
        o.matrix_world = place @ Matrix.Translation(p) @ q.to_matrix().to_4x4() @ Matrix.Translation(-HEAD0[bone]) @ m
        for slot in o.material_slots:
            if slot.material and slot.material.name in tint:
                new = tint[slot.material.name]
                slot.link = 'OBJECT'
                slot.material = new
        made.append(o)
    return made


def scene(width, height, span, tilt=50.0):
    """Orthographic on purpose: every picture of a row shows the figure from the same side."""
    for o in list(bpy.data.objects):
        o.hide_render = True
    bpy.ops.mesh.primitive_plane_add(size=300)
    bpy.context.active_object.data.materials.append(lp.mat("Mat_Stage", "#8A7A62", 1.0))
    sc = bpy.context.scene
    w = bpy.data.worlds.new("World")
    w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (0.52, 0.60, 0.72, 1)
    bg.inputs[1].default_value = 0.6
    sc.world = w
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy, sun.data.angle = 3.4, 0.02
    sun.rotation_euler = (math.radians(42), math.radians(-24), math.radians(20))
    bpy.context.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.collection.objects.link(cam)
    p = math.radians(tilt)
    d = Vector((0, -math.cos(p), math.sin(p)))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', span
    cam.data.clip_end = 400
    cam.location = Vector((0, 0, 0)) + d * 60
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = width, height
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 16
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    sc.render.image_settings.compression = 100
    return sc


def sheet(rows, file, yaw=-40.0, tilt=50.0):
    cols, step, line = 8, 2.15, 2.9
    p = math.radians(tilt)
    lay = line / math.sin(p) * 0.92         # distance of two rows on the ground
    sc = scene(1500, int(1500 * (len(rows) * lay * math.sin(p) + 0.3) / (cols * step + 0.3)), cols * step + 0.3, tilt)
    if sc.render.resolution_y > sc.render.resolution_x:
        sc.camera.data.ortho_scale *= sc.render.resolution_y / sc.render.resolution_x
    text = lp.mat("Mat_Label", "#1E1E20", 1.0)
    for r, name in enumerate(rows):
        seconds, contact = ba.CLIPS[name][0], ba.CONTACT.get(name)
        looped = contact is None
        times = [seconds * i / (cols if looped else cols - 1) for i in range(cols)]
        if name in ba.KEYS:
            # the poses the move is made of, evenly picked, and always the contact
            keys = [k for k in ba.KEYS[name][1:]]
            times = [keys[round(i * (len(keys) - 1) / (cols - 1))] for i in range(cols)] if len(keys) >= cols else times
            if contact:
                times[min(range(cols), key=lambda i: abs(times[i] - contact))] = contact
        y = ((len(rows) - 1) / 2 - r) * lay - 0.25
        for i, t in enumerate(times):
            x = (i - (cols - 1) / 2) * step
            snapshot(name.split("_")[0], name, t, (x, y, 0), math.radians(yaw))
            c = bpy.data.curves.new("label", 'FONT')
            c.body = f"{name}  {t:.2f}" if i == 0 else f"{t:.2f}" + (" !" if contact is not None and abs(t - contact) < 1e-6 else "")
            c.size, c.align_x = 0.17, 'LEFT'
            c.materials.append(text)
            o = bpy.data.objects.new("label", c)
            bpy.context.collection.objects.link(o)
            o.location = (x - 0.85, y - 1.30, 0.01)
    os.makedirs(OUT, exist_ok=True)
    sc.render.filepath = os.path.join(OUT, file + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", sc.render.filepath)
    for o in list(bpy.data.objects):
        if o.name.startswith(("copy", "label", "Plane", "Sun", "Cam")):
            bpy.data.objects.remove(o, do_unlink=True)


def export():
    """Only the skeleton and the clips, with the same root and bone names as Character.fbx: the paths in the clips fit it."""
    root = ns["root"]
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    done = []
    for boss in BOSSES:
        current[0] = boss
        done += ba.key_all(rig, [n for n in ba.CLIPS if n.startswith(boss + "_")])
    for o in list(bpy.data.objects):
        if o not in (root, arm):
            bpy.data.objects.remove(o, do_unlink=True)
    arm.animation_data.action = None
    for p in arm.pose.bones:
        p.matrix_basis = STAND[p.name]
    bpy.context.view_layer.update()
    root.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = root
    # the same settings as char5.py
    path = os.path.join(MODELS, "BossClips.fbx")
    # the scene starts with 24, then every clip would run 2.5 times too long
    bpy.context.scene.render.fps = ca.FPS
    bpy.context.scene.render.fps_base = 1.0
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'EMPTY', 'ARMATURE'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=False,
        axis_forward='-Z', axis_up='Y', add_leaf_bones=False, path_mode='STRIP', bake_anim=True, bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False, bake_anim_use_all_bones=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0)
    print("exported", path, len(done), "clips")


if "check" in args:
    check()
if "sheets" in args:
    names = [n for n in ba.CLIPS if not ONLY or n in ONLY]
    tilt, yaw = (8.0, -90.0) if "side" in args else (50.0, -40.0)
    for boss in BOSSES:
        mine = [n for n in names if n.startswith(boss + "_")]
        for i in range(0, len(mine), 4):
            sheet(mine[i:i + 4], f"{boss.lower()}-{i // 4 + 1}" + ("-side" if "side" in args else ""), yaw, tilt)
if "export" in args:
    export()
