"""Pictures of the Switchman: from near (tilt 12) or as the game sees him (tilt 52).

    blender -b --factory-startup --python tools/blender/switchman/look.py -- file=x.png [tilt=12] [span=9] [size=1600x420] [zoom=1] poses=Switchman_Idle@0:-35,...
A pose is clip@second:yaw. boss@... with another boss works too.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
mine = dict(a.split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if "=" in a)
script = os.path.join(HERE, "..", "render_boss_anim.py")
sys.argv = [script, "--", "none"]
g = {"__file__": script, "__name__": "render_boss_anim"}
exec(compile(open(script, encoding="utf-8").read(), script, "exec"), g)
bpy, ba = g["bpy"], g["ba"]
w, h = (int(v) for v in mine.get("size", "1600x420").split("x"))
span, tilt = float(mine.get("span", 9)), float(mine.get("tilt", 12))
sc = g["scene"](w, h, span, tilt)
sc.eevee.taa_render_samples = 32
sc.camera.location.z += float(mine.get("up", 0.62 * math.cos(math.radians(tilt))))
poses = mine["poses"].split(",")
for i, pose in enumerate(poses):
    clip, rest = pose.split("@")
    t, yaw = (rest.split(":") + ["-35"])[:2]
    x = (i - (len(poses) - 1) / 2) * span / len(poses)
    made = g["snapshot"](clip.split("_")[0], clip, float(t), (x, 0, 0), math.radians(float(yaw)))
    # the light the lantern has in the game
    for o in made:
        key = o.data.name.split(".")[0]
        if key.startswith("glow_"):
            lamp = bpy.data.lights.new("Lamp", 'POINT')
            lamp.color = g["lp"].hex_color("#FF3B2E" if key == "glow_red" else "#3BE08A")[:3]
            lamp.energy, lamp.shadow_soft_size = 14, 0.05
            q = bpy.data.objects.new("Lamp", lamp)
            bpy.context.collection.objects.link(q)
            c = sum((o.matrix_world @ v.co for v in o.data.vertices), g["Vector"]()) / len(o.data.vertices)
            q.location = c + g["Vector"]((0, 0, 0.02))
sc.render.filepath = os.path.abspath(mine["file"])
bpy.ops.render.render(write_still=True)
print("rendered", sc.render.filepath)
