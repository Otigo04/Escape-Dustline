"""Kontaktbögen des Charakters aus der Spielkamera (50 Grad von oben): Ausrüstung und Schlüsselposen.

blender -b --factory-startup --python tools/blender/render_character.py -- gear|poses|size|motion|strafe [Zielordner]
"""
import math
import os
import sys
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
os.environ["DUSTLINE_ROOT"] = ROOT
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["gear"]
WHAT = args[0]
OUT = args[1] if len(args) > 1 else os.path.join(ROOT, "docs", "devlog", "character-armor")
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ns = {"__file__": os.path.join(HERE, "char5.py"), "__name__": "char5"}
exec(compile(open(ns["__file__"], encoding="utf-8").read(), "char5.py", "exec"), ns)
arm, lp = ns["arm"], ns["lp"]

SOURCE = [o for o in bpy.data.objects if o.type == 'MESH']
SWITCHED = ("Hair_", "Hat_", "Backpack_", "Extra_", "Gear_")
# wie GearLooks.cs: was unter der Ausrüstung verschwindet
HIDES = {"Gear_Boots": ("Boot", "Toecap"), "Gear_Boots_Heavy": ("Kneepad",), "Gear_Vest_Heavy": ("Shoulder",), "Gear_Vest_Plate": ("Shoulder",), "Gear_Vest_Police": ("Shoulder",),
         "Gear_Helm": ("Hat_", "Hair_")}
PACK_COLOR = {"Backpack_Small": (0.55, 0.40, 0.25), "Backpack_Scout": (0.24, 0.49, 0.45), "Backpack_Big": (0.34, 0.38, 0.24)}   # wornColor der Items
PACK_BACK = {"Gear_Vest_Scrap": 0.035, "Gear_Vest_Police": 0.03, "Gear_Vest_Plate": 0.065, "Gear_Vest_Heavy": 0.085}


def group(o):
    while o is not None:
        if o.name.startswith(SWITCHED):
            return o.name.split("__")[0]
        o = o.parent
    return None


GROUPS = {o.name: group(o) for o in SOURCE}
weapons = {}


def weapon(name):
    if name not in weapons:
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Items", name + ".fbx"))
        new = [o for o in bpy.data.objects if o not in before]
        bpy.context.view_layer.update()
        weapons[name] = [(o.data, o.matrix_world.copy()) for o in new if o.type == 'MESH']
        for o in new:
            bpy.data.objects.remove(o)
    return weapons[name]


def snapshot(at, wear=(), gun=None, clip="Idle_U", t=0.0, yaw=0.0, pose=None, tint=None):
    """Stellt eine Kopie der Figur mit dieser Ausrüstung und Pose nach at. yaw 0 = Blick zur Kamera."""
    act = bpy.data.actions[clip]
    arm.animation_data.action = act
    f = act.frame_range[1] * t
    bpy.context.scene.frame_set(int(f), subframe=f - int(f))
    if pose is not None:
        pose(arm)
    bpy.context.view_layer.update()
    hidden = [h for k, v in HIDES.items() for h in v if any(w.startswith(k) for w in wear)]
    back = max([PACK_BACK.get(w, 0) for w in wear] + [0])
    place = Matrix.Translation(Vector(at)) @ Matrix.Rotation(yaw, 4, 'Z')
    for o in SOURCE:
        g = GROUPS[o.name]
        if g is not None and g not in wear:
            continue
        if any((g or o.name).startswith(h) for h in hidden) and not (g == "Hair_Long"):
            continue
        c = bpy.data.objects.new("copy", o.data)
        bpy.context.collection.objects.link(c)
        w = o.matrix_world
        if g and g.startswith("Backpack_") and back:
            chest = arm.pose.bones["Chest"].matrix @ arm.data.bones["Chest"].matrix_local.inverted()
            w = Matrix.Translation(chest.to_3x3() @ Vector((0, back, 0))) @ w
        c.matrix_world = place @ w
        if g in PACK_COLOR and o.data.materials[0].name == "Mat_Acc1":
            c.material_slots[0].link = 'OBJECT'
            c.material_slots[0].material = lp.mat("Mat_" + g, "#" + "".join("%02X" % round(v * 255) for v in PACK_COLOR[g]), 0.9)
    if gun:
        hold = bpy.data.objects["HandHold"].matrix_world
        for data, local in weapon(gun):
            c = bpy.data.objects.new("gun", data)
            bpy.context.collection.objects.link(c)
            c.matrix_world = place @ hold @ Matrix.Rotation(math.radians(90), 4, 'X') @ local


def stage(center, distance, width, height, name, pitch=50.0, ground="#A08862", lens=60, azimuth=0.0):
    for o in SOURCE:
        o.hide_render = True
    bpy.ops.mesh.primitive_plane_add(size=80)
    bpy.context.active_object.data.materials.append(lp.mat("Mat_Stage", ground, 1.0))
    sc = bpy.context.scene
    world = bpy.data.worlds.new("World")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.52, 0.60, 0.72, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    sc.world = world
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
    sun.data.energy = 3.4
    sun.data.angle = 0.02
    sun.data.color = (1.0, 0.94, 0.84)
    sun.rotation_euler = (math.radians(42), math.radians(-24), math.radians(20))
    bpy.context.collection.objects.link(sun)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.collection.objects.link(cam)
    p, a = math.radians(pitch), math.radians(azimuth)
    direction = Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)))
    cam.location = Vector(center) + direction * distance
    cam.rotation_euler = (-direction).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = lens
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = width, height
    sc.render.engine = 'BLENDER_EEVEE_NEXT'
    sc.eevee.taa_render_samples = 32
    sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("rendered", sc.render.filepath)


V, H, B, P = "Gear_Vest_", "Gear_Helm_", "Gear_Boots_", "Backpack_"
SETS = [
    ("nackt", ("Hair_Short",), None, "Idle_U"),
    ("Schrott", (V + "Scrap", H + "Work", B + "Trail", P + "Small"), "scrap_pistol", "Idle_A"),
    ("Polizei", (V + "Police", H + "Riot", B + "Runner", P + "Small"), "rattler_smg", "Idle_L"),
    ("Militaer", (V + "Plate", H + "Raider", B + "Runner", P + "Scout"), "dustline_ar", "Idle_L"),
    ("Warlord", (V + "Heavy", H + "Riot", B + "Heavy", P + "Big"), "grinder_lmg", "Idle_LAim"),
]


def gear():
    """Reihe 1 und 2: ganze Sätze von vorn und hinten. Reihe 3 und 4: Einzelteile."""
    for i, (_, wear, gun, clip) in enumerate(SETS):
        snapshot(((i - 2) * 1.35, 0, 0), wear, gun, clip, yaw=math.radians(20))
        snapshot(((i - 2) * 1.35, 1.9, 0), wear, gun, clip, yaw=math.radians(200))
    single = [(V + "Scrap",), (V + "Police",), (V + "Plate",), (V + "Heavy",), (H + "Work",), (H + "Raider",), (H + "Riot",)]
    for i, wear in enumerate(single):
        extra = () if wear[0].startswith(H) else ("Hair_Short",)
        snapshot(((i - 3) * 1.0, -1.9, 0), wear + extra, yaw=math.radians(-20))
    for i, wear in enumerate([(B + "Trail",), (B + "Runner",), (B + "Heavy",), (P + "Small",), (P + "Scout",), (P + "Big",)]):
        snapshot(((i - 2.5) * 1.0, -3.6, 0), wear + ("Hair_Short",), yaw=math.radians(25 if i < 3 else 200))
    stage((0, -0.75, 0.5), 15, 1800, 1500, "ausruestung", lens=66)


def size():
    """So groß wie im Spiel: 15 m entfernt, Bildausschnitt 1:1."""
    for i, (_, wear, gun, clip) in enumerate(SETS):
        snapshot(((i - 2) * 1.8, 0, 0), wear, gun, clip, yaw=math.radians(30))
        snapshot(((i - 2) * 1.8, 1.9, 0), wear, gun, "Run_" + clip.split("_")[1], 0.1, yaw=math.radians(130))
    stage((0, 0.8, 0.5), 15, 1280, 720, "spielgroesse", lens=36)


ARMED = (V + "Plate", H + "Raider", B + "Trail")


def poses():
    rows = [
        [("Idle_U", .2, None), ("Idle_A", .2, "scrap_pistol"), ("Idle_Aim", .2, "scrap_pistol"), ("Idle_L", .2, "dustline_ar"), ("Idle_LAim", .2, "dustline_ar"),
         ("Idle_LAim", .2, "sawed_off"), ("Idle_LAim", .2, "rattler_smg"), ("Idle_LAim", .2, "rail_gun")],
        [("Walk_U", t, None) for t in (0, .25, .5, .75)] + [("Walk_L", t, "hunting_rifle") for t in (0, .25, .5, .75)],
        [("Run_U", t, None) for t in (0, .14, .3, .5)] + [("Run_A", 0.0, "hand_cannon"), ("Run_A", .3, "hand_cannon"), ("Run_L", 0, "dustline_ar"), ("Run_LAim", .3, "dustline_ar")],
        [("Roll", t, None) for t in (.1, .22, .35, .48, .6, .7, .82, 1.0)],
        [("Reload_L", t, "dustline_ar") for t in (.05, .17, .36, .56, .74, .8)] + [("Reload_P", t, "scrap_pistol") for t in (.17, .74)],
        [("Search", t, None) for t in (0, .5)] + [("Death", t, None) for t in (.3, .6, 1)] + [("Reload_P", t, "scrap_pistol") for t in (.37, .56, .95)],
    ]
    for r, row in enumerate(rows):
        for i, (clip, t, gun) in enumerate(row):
            wear = ARMED if gun else ("Hair_Short",)
            snapshot(((i - 3.5) * 1.15, (2.5 - r) * 1.75, 0), wear, gun, clip, t, yaw=math.radians(-35 if r in (0, 4) else -60))
    stage((0, 0, 0.4), 17, 1800, 1900, "posen", lens=52)


def motion():
    """Kontrolle von der Seite: Gang und Rolle als Bilderfolge auf dem Boden."""
    for r, clip in enumerate(("Walk_U", "Run_U", "Run_LAim", "Roll")):
        for i in range(9):
            snapshot(((i - 4) * 0.95, r * 2.2, 0), ("Hair_Short",), "dustline_ar" if "L" in clip else None, clip, i / 9.0, yaw=math.radians(-90))
    stage((0, 3.2, 0.5), 16, 1900, 1200, "bewegung", pitch=32, lens=56)


def turned(bone, degrees, axis=(0, 0, 1)):
    """Dreht einen Knochen um eine Weltachse, wie CharacterVisual.AddMotion."""
    p = arm.pose.bones[bone]
    m = p.matrix.copy()
    at = m.translation.copy()
    p.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(degrees), 4, Vector(axis)) @ Matrix.Translation(-at) @ m
    bpy.context.view_layer.update()


def strafe():
    """Laufen und dabei zielen: die Hüfte dreht zur Laufrichtung, der Oberkörper bleibt am Ziel. Blick immer nach links unten."""
    def hips(degrees, lean=(0, 0)):
        def pose(_):
            turned("Pelvis", -degrees)           # Unity dreht im Uhrzeigersinn
            turned("Spine", degrees)
            turned("Spine", lean[0], (0, -1, 0))
            turned("Spine", lean[1], (1, 0, 0))
        return pose
    # vor, vor-rechts, rechts, rückwärts-rechts (Zyklus rückwärts), rückwärts, links
    ways = [(0, 1, (0, 0)), (45, 1, (-3, -1)), (80, 1, (-4, -4)), (-45, -1, (-1, -5)), (0, -1, (0, -6)), (-80, 1, (4, -4))]
    for r, (gun, clip) in enumerate((("dustline_ar", "Run_LAim"), ("scrap_pistol", "Run_Aim"))):
        for i, (degrees, way, lean) in enumerate(ways):
            for k in range(2):
                snapshot(((i - 2.5) * 1.5, (1.5 - r * 2 - k) * 1.7, 0), ARMED, gun, clip, (0.1 + 0.3 * k * way) % 1.0, yaw=math.radians(-35), pose=hips(degrees, lean))
    stage((0, 0, 0.4), 16, 1700, 1400, "seitwaerts", lens=52)


{"strafe": strafe, "gear": gear, "size": size, "poses": poses, "motion": motion}[WHAT]()
