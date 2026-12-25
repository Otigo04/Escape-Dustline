"""The Clan Post (3 x 3 cells): a meeting place with the clan banner on a mast, a notice board, and a table with a radio
under a canvas roof. Same kit, colors and export as the stalls (camp/stalls.py).

    blender -b --factory-startup --python tools/blender/camp/clan_post.py -- --out <folder> [--icon] [--view]

Writes clan_post.fbx into the folder and checks it (size, triangles, coplanar faces, parts that float).
--icon  also renders the shop icon bld_clan_post.png
--view  also renders view_*.png: the post beside the weapon dealer, seen by the game camera

Free for the player: the front middle of the platform. Banner to the left, board to the right, so the camera (at -x, -z)
sees the front of both.
"""
import os
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from camp.common import *  # noqa: E402,F401,F403
from camp.common import bev, bmesh, bpy, lp, m, math, ms, random  # noqa: E402

W = 2.68


def plate(name, pts, t, center, mat, parent, rot=None):
    """Flat outline [(x, y), ...] with the thickness t along z, center = its middle."""
    bm = bmesh.new()
    front = [bm.verts.new(bev.U(x, y, -t / 2)) for x, y in pts]
    back = [bm.verts.new(bev.U(x, y, t / 2)) for x, y in pts]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    for i in range(len(pts)):
        j = (i + 1) % len(pts)
        bm.faces.new((front[i], back[i], back[j], front[j]))
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return bev._obj(name, bm, mat, center, bev._rot(rot, 0.0), parent)


def shield_outline(w, h):
    """Straight top with a small peak, sides that run into a point; (0, 0) = middle."""
    half = [(0.0, 0.5), (0.22, 0.44), (0.5, 0.47), (0.5, 0.05), (0.42, -0.18), (0.25, -0.36), (0.0, -0.5)]
    return [(x * w, y * h) for x, y in half] + [(-x * w, y * h) for x, y in half[-2:0:-1]]


def emblem(g, y, s=1.0, z=0.0, both=True):
    """Cream shield with a crossed hammer and wrench. Reaches through the cloth, so the back of the banner shows it too."""
    k = 1.0 if both else 0.5
    plate("Deco_EmblemRim", shield_outline(0.72 * s, 0.84 * s), 0.05 * k, (0, y, z), m("yellow_d"), g)
    plate("Deco_Emblem", shield_outline(0.61 * s, 0.73 * s), 0.09 * k, (0, y, z), m("cream"), g)
    for sx, t in ((-1, 0.13), (1, 0.165)):
        a = grp("Tool", g, (0, y + 0.02 * s, z), rot=(0, 0, sx * 42))
        box("Deco_EmblemTool", (0.082 * s, 0.52 * s, t * k), (0, -0.04 * s, 0), m("red_d"), a, bevel=0.0)
        if sx < 0:
            box("Deco_EmblemTool", (0.25 * s, 0.12 * s, (t + 0.03) * k), (0.015 * s, 0.2 * s, 0), m("red_d"), a, bevel=0.0)
        else:
            c = [(-0.055, -0.08), (0.055, -0.08), (0.11, -0.01), (0.11, 0.1), (0.045, 0.1), (0.045, 0.02), (-0.045, 0.02), (-0.045, 0.1), (-0.11, 0.1), (-0.11, -0.01)]
            plate("Deco_EmblemTool", [(px * s, py * s) for px, py in c], (t + 0.03) * k, (0, 0.2 * s, 0), m("red_d"), a)


def banner(r, x, z, yaw):
    """Mast with a yard, the cloth hangs from it: what one looks for in the camp."""
    post(r, x, z, 3.2, 0.13)
    g = grp("Banner", r, (x, 0, z), rot_y=yaw)
    for a in (0, 90):
        box("Prop_MastFoot" if a == 0 else "Deco_MastFoot", (0.62, 0.11, 0.12) if a == 0 else (0.115, 0.1, 0.58), (0, 0.155, 0), m("wood_x"), g, bevel=0.012)
    cyl("Deco_MastKnob", 0.075, 0.07, (0, 3.235, 0), m("Gold_d"), g, verts=8)
    cyl("Deco_MastTip", 0.06, 0.14, (0, 3.33, 0), m("Gold"), g, verts=6, r2=0.0)
    # the cloth hangs in front of the mast
    f = grp("Cloth", g, (0, 0, -0.17))
    cyl("Deco_Yard", 0.035, 1.2, (0, 3.03, 0), m("wood_l"), f, verts=8, rot=(0, 0, 90))
    for sx in (-1, 1):
        cyl("Deco_YardEnd", 0.05, 0.06, (sx * 0.61, 3.03, 0), m("Gold"), f, verts=8, rot=(0, 0, 90))
        seg("Deco_YardRope", (sx * 0.34, 3.05, 0), (sx * 0.02, 3.18, 0.13), 0.018, 0.018, m("canvas_d"), f)
        for k in (0.2, 0.45):
            box("Deco_YardLoop", (0.06, 0.12, 0.088), (sx * k, 3.02, 0), m("yellow_d"), f, bevel=0.0)
    box("Deco_YardBlock", (0.1, 0.1, 0.16), (0, 3.03, 0.055), m("steel_d"), f, bevel=0.01)
    hw, top, low = 0.54, 2.985, 1.22

    def cloth(half, y0, y1, tail):
        def fn(u, v):
            q = abs(2 * u - 1)
            return ((2 * u - 1) * half * (1 - 0.03 * math.sin(math.pi * v)), y0 + (y1 + tail * (1 - q) - y0) * v,
                    0.014 * math.cos(u * 6 * math.pi) * v + 0.035 * max(0.0, v - 0.6) ** 2 * 4)
        return fn
    # border tone on the two outer fields and the lowest one, a darker fold between
    n = 10

    def tone(i, j):
        if i in (0, n - 1) or j == 7:
            return 2
        return 1 if i in (3, 6) and j > 4 else 0
    sheet("Deco_BannerCloth", cloth(hw, top, low, 0.26), n, 8, ms("red", "red_d", "yellow_d"), f, tone=tone, t=0.0)
    emblem(f, 2.32, 1.12)
    # tassels at the two points
    for sx in (-1, 1):
        cyl("Deco_Tassel", 0.035, 0.13, (sx * (hw - 0.02), low - 0.05, 0.035), m("yellow"), f, verts=6, r2=0.012)
    return g


def paper(g, x, y, w, h, key, rot=0.0, lines=2, pin="red", z=-0.024, t=0.012):
    p = grp("Paper", g, (x, y, z), rot=(0, 0, rot))
    box("Deco_Paper", (w, h, t), (0, 0, 0), m(key), p, bevel=0.0)
    for i in range(lines):
        box("Deco_PaperLine", (w * (0.66 - 0.2 * (i % 2)), 0.022, 0.01), (-w * 0.05 * (i % 2), h * 0.16 - i * 0.06, -0.014), m("black" if i else "steel"), p, bevel=0.0)
    cyl("Deco_Pin", 0.018, 0.03, (0, h * 0.38, -0.02), m(pin), p, verts=6, rot=(90, 0, 0))
    return p


def notice_board(r, x, z, w=1.12):
    """Stands along the right edge, its front looks to -x."""
    for s in (-1, 1):
        post(r, x, z + s * (w / 2 + 0.03), 1.98, 0.1, 0.07, cap=False)
    g = grp("Board", r, (x - 0.013, 1.32, z), rot_y=90)
    box("Prop_Board", (w - 0.08, 0.9, 0.04), (0, 0, 0), m("wood_n"), g, bevel=0.0)
    for y in (-0.45, 0.45):
        box("Deco_BoardFrame", (w - 0.05, 0.08, 0.085), (0, y, 0), m("wood_d"), g, bevel=0.01)
    for s in (-1, 1):
        box("Deco_BoardFrame", (0.07, 0.82, 0.075), (s * (w / 2 - 0.07), 0, 0), m("wood_d"), g, bevel=0.01)
    # little roof of two boards
    for s, k in ((-1, "wood_l"), (1, "wood")):
        box("Deco_BoardRoof", (w + 0.24, 0.035, 0.24), (0, 0.735, s * 0.1), m(k), g, bevel=0.008, rot=(s * 24, 0, 0))
    box("Deco_BoardRidge", (w + 0.26, 0.045, 0.06), (0, 0.79, 0), m("wood_x"), g, bevel=0.0)
    paper(g, -0.3, 0.17, 0.27, 0.36, "paper", 4, 3, "red")
    paper(g, 0.04, 0.22, 0.25, 0.25, "yellow", -5, 2, "blue")
    paper(g, 0.32, 0.14, 0.23, 0.33, "cream", 3, 3, "red")
    paper(g, -0.24, -0.22, 0.32, 0.23, "blue_l", -3, 2, "yellow")
    # the wanted sheet: a cross and a red ring
    p = paper(g, 0.17, -0.2, 0.34, 0.34, "paper", 6, 0, "red", z=-0.03, t=0.022)
    cyl("Deco_Ring", 0.105, 0.012, (0, -0.02, -0.018), m("red"), p, verts=10, rot=(90, 0, 0))
    cyl("Deco_Ring", 0.07, 0.022, (0, -0.02, -0.022), m("paper"), p, verts=10, rot=(90, 0, 0))


def flag_pole(r, x, z):
    """Tall pole at the back corner, tied to the post of the roof; the flag flies over the canvas."""
    cyl("Prop_FlagPole", 0.034, 3.26, (x, 1.63, z), m("wood_l"), r, verts=7)
    box("Deco_PostFoot", (0.16, 0.14, 0.16), (x, 0.07, z), m("stone_d"), r, bevel=0.02)
    for y in (1.0, 2.3):
        seg("Deco_PoleStrap", (x + 0.02, y, z + 0.015), (x - 0.19, y, z - 0.13), 0.1, 0.06, m("steel_d"), r)
    cyl("Deco_RoofPoleKnob", 0.055, 0.1, (x, 3.3, z), m("Gold"), r, verts=7, r2=0.02)
    f = pennant(r, x, 2.8, z, "red", "red", 0.92, 0.46, yaw=178, name="Deco_RoofFlag")
    for y in (0.04, 0.42):
        cyl("Deco_RoofFlagRing", 0.048, 0.035, (0, y, 0), m("yellow_d"), f, verts=7)


def radio(r, x, y, z, yaw):
    g = grp("Radio", r, (x, y, z), rot_y=yaw)
    box("Deco_Radio", (0.44, 0.3, 0.2), (0, 0.16, 0), ms("olive_d", "olive", "olive"), g, bevel=0.02, tone=three)
    box("Deco_RadioFace", (0.38, 0.23, 0.02), (0, 0.16, -0.1), m("black"), g, bevel=0.0)
    box("Deco_RadioDial", (0.2, 0.07, 0.012), (-0.06, 0.225, -0.114), m("Glow"), g, bevel=0.0)
    cyl("Deco_RadioSpeaker", 0.06, 0.02, (-0.09, 0.115, -0.112), m("steel"), g, verts=10, rot=(90, 0, 0))
    cyl("Deco_RadioSpeaker", 0.03, 0.03, (-0.09, 0.115, -0.115), m("steel_d"), g, verts=8, rot=(90, 0, 0))
    for i, dy in enumerate((0.215, 0.145, 0.085)):
        cyl("Deco_RadioKnob", 0.025, 0.035, (0.13, dy, -0.121), m(("red", "steel_l", "steel_l")[i]), g, verts=7, rot=(90, 0, 0))
    box("Deco_RadioGrip", (0.24, 0.025, 0.035), (0, 0.36, 0), m("leather"), g, bevel=0.0)
    for sx in (-1, 1):
        box("Deco_RadioGrip", (0.025, 0.05, 0.034), (sx * 0.105, 0.33, 0), m("steel_l"), g, bevel=0.0)
    seg("Deco_Antenna", (0.18, 0.3, 0.05), (0.27, 0.86, 0.08), 0.016, 0.016, m("steel_l"), g)
    blob("Deco_AntennaTip", (0.025, 0.025, 0.025), (0.27, 0.87, 0.08), ms("red", "red", "red"), g, subdiv=1, jit=0.0)
    # handset on its cord
    box("Deco_Handset", (0.055, 0.05, 0.21), (-0.33, 0.03, -0.05), m("black"), g, bevel=0.012, rot_y=20)
    seg("Deco_Cord", (-0.21, 0.08, -0.03), (-0.32, 0.04, 0.03), 0.014, 0.014, m("black"), g)


def stool(r, x, z, yaw=0.0, key="wood_l", h=0.42):
    g = grp("Stool", r, (x, 0.1, z), rot_y=yaw)
    for i in range(3):
        a = 2 * math.pi * i / 3
        seg("Deco_StoolLeg", (math.cos(a) * 0.17, 0, math.sin(a) * 0.17), (math.cos(a) * 0.09, h - 0.03, math.sin(a) * 0.09), 0.045, 0.045, m("wood_d"), g)
    cyl("Prop_Stool", 0.19, 0.06, (0, h, 0), ms("wood", key), g, verts=9, bevel=0.012, tone=top_light)


def nook(r):
    """Canvas roof on four posts over the back right: wall, table, radio, map."""
    x0, x1, zf, zb = -0.22, 1.12, 0.46, 1.2
    boards_wall(r, "Wall_Back", x0 - 0.02, x1 + 0.02, 0.1, 2.05, at=zb, seed=61)
    boards_wall(r, "Wall_Side", zf + 0.08, zb - 0.08, 0.1, 1.2, axis="z", at=x1, seed=64, rails=False, ragged=0.14)
    for x in (x0, x1):
        post(r, x, zf, 2.29, 0.11, 0.08)
        post(r, x, zb - 0.02, 2.6, 0.12, 0.08)
        brace(r, (x, 1.95, zf + 0.03), (x, 2.36, zf + 0.42), 0.055)
    box("Deco_RoofBeam", (1.6, 0.09, 0.09), (0.45, 2.66, zb - 0.02), m("wood_d"), r, bevel=0.012)
    box("Deco_RoofBeam", (1.6, 0.085, 0.085), (0.45, 2.345, zf), m("wood_d"), r, bevel=0.012)
    awning(r, -0.36, 1.25, 1.31, 2.855, 0.26, 2.41, ms("canvas", "canvas_l", "canvas_d", "canvas"), stripes=7, sag=0.05, fringe=0)
    # red valance with points, the color of the clan
    n = 7
    w = 1.61 / n
    for i in range(n):
        x = -0.36 + (i + 0.5) * w
        h = w / 2 - 0.013
        plate("Deco_RoofFringe", [(-h, 0.0), (h, 0.0), (h, -0.09), (0, -0.2), (-h, -0.09)], 0.032, (x, 2.4, 0.232), m("red" if i % 2 == 0 else "yellow_d"), r)
    # a patch
    box("Deco_RoofPatch", (0.32, 0.03, 0.28), (0.02, 2.635, 0.86), m("red_d"), r, bevel=0.0, rot=(-22, 6, 0))

    # table along the wall
    for sx in (-1, 1):
        for sz in (-1, 1):
            box("Deco_TableLeg", (0.07, 0.66, 0.07), (0.45 + sx * 0.47, 0.43, 0.79 + sz * 0.2), m("wood_d"), r, bevel=0.01)
    box("Prop_Table", (1.14, 0.045, 0.56), (0.45, 0.775, 0.79), m("wood_x"), r, bevel=0.0)
    for i in range(3):
        box("Deco_TableTop", (1.18 - 0.03 * (i % 2), 0.035, 0.18), (0.45 + 0.01 * (i - 1), 0.81, 0.6 + i * 0.19), m(("wood_l", "wood_n", "wood_l")[i]), r, bevel=0.008)
    radio(r, 0.44, 0.83, 0.8, 24)
    # map with a route and two markers, a mug
    g = grp("Map", r, (0.05, 0.84, 0.7), rot_y=-8)
    box("Deco_Map", (0.38, 0.014, 0.28), (0, 0.005, 0), m("paper"), g, bevel=0.0)
    box("Deco_MapLand", (0.2, 0.012, 0.13), (-0.05, 0.017, 0.03), m("green_l"), g, bevel=0.0, rot_y=20)
    seg("Deco_MapRoute", (-0.13, 0.026, -0.09), (0.1, 0.026, 0.07), 0.018, 0.012, m("red"), g)
    cyl("Deco_MapPin", 0.022, 0.07, (0.12, 0.045, 0.08), m("red"), g, verts=6, r2=0.012)
    cyl("Deco_MapPin", 0.022, 0.07, (-0.14, 0.045, -0.08), m("blue"), g, verts=6, r2=0.012)
    cyl("Deco_Mug", 0.045, 0.09, (0.84, 0.87, 0.66), m("red"), r, verts=8)
    cyl("Deco_MugTea", 0.034, 0.012, (0.84, 0.92, 0.66), m("leather"), r, verts=8)
    lantern(r, 0.98, 1.83, zf, 1.1, hook=0.2)


def clan_post():
    r = lp.empty("ClanPost")
    deck(r, W, W, 0.1, 7, seed=71)
    # runner that leads in from the front
    box("Floor_Rug", (0.78, 0.03, 1.5), (-0.02, 0.112, -0.58), m("red_d"), r, bevel=0.0)
    box("Floor_Rug", (0.6, 0.02, 1.32), (-0.02, 0.124, -0.58), m("red"), r, bevel=0.0)
    for i in (-1, 0, 1):
        box("Floor_Rug", (0.2, 0.02, 0.2), (-0.02, 0.133, -0.58 + i * 0.42), m("yellow_d"), r, bevel=0.0, rot_y=45)
    nook(r)
    banner(r, -0.76, 0.96, 41)
    notice_board(r, 1.15, -0.36)
    flag_pole(r, 1.28, 1.28)
    # seats and goods on the left, below the banner
    crate(r, -1.02, 0.1, 0.42, 0.48, 9, mark="red")
    lantern(r, -1.06, 0.6, 0.4, 1.35)
    box("Prop_Bench", (0.26, 0.05, 0.98), (-1.1, 0.5, -0.52), ms("wood", "wood_l"), r, bevel=0.012, tone=top_light)
    for s in (-1, 1):
        box("Deco_BenchLeg", (0.22, 0.38, 0.07), (-1.1, 0.29, -0.52 + s * 0.34), m("wood_d"), r, bevel=0.01)
    box("Deco_BenchRail", (0.05, 0.07, 0.64), (-1.1, 0.3, -0.52), m("wood_x"), r, bevel=0.0)
    box("Deco_Blanket", (0.3, 0.035, 0.34), (-1.1, 0.535, -0.72), m("olive"), r, bevel=0.0, rot_y=3)
    for i in range(2):
        box("Deco_BlanketStripe", (0.306, 0.038, 0.04), (-1.1, 0.536, -0.8 + i * 0.14), m("cream_d"), r, bevel=0.0, rot_y=3)
    stool(r, 0.66, 0.1, 20)
    barrel(r, 1.06, 0.1, -1.06, 0.2, 0.54, "rust", "rust_d", rust=False)
    sack(r, -0.46, 0.1, 0.5, 0.36, 10, seed=6)
    weeds(r, [(-1.3, -1.2), (1.3, 0.42), (-1.3, 1.25), (0.6, -1.3)], seed=12, h=0.17)
    interact(r, 0, 0.1, -2.2)
    return r


MODELS = {"clan_post": ("Hub", clan_post, "bld_clan_post")}


# ---------------------------------------------------------------- export, check, pictures

def main(argv):
    import argparse
    from mathutils import Vector
    from camp import common, run, stalls
    from check_coplanar import coplanar, floating
    from kit2 import contract

    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--icon", action="store_true")
    ap.add_argument("--view", action="store_true")
    a = ap.parse_args(argv)
    os.makedirs(a.out, exist_ok=True)

    def checked(objects):
        parts = [o for o in objects[0].children_recursive if o.type == 'MESH']
        for f in coplanar(parts):
            print("COPLANAR", f)
        print("FLOATING", floating(parts))
        common.compact(objects)
    path = os.path.join(a.out, "clan_post.fbx")
    lp.reset()
    lp.PRE_EXPORT = checked
    lp.export_fbx(path, [clan_post()])
    lp.PRE_EXPORT = common.compact
    lp.reset()
    print("FACTS", run.facts(path))

    if a.icon:
        run.ICONS = a.out
        run.icon(clan_post, "bld_clan_post", 512)
    if a.view:
        for name, half in (("view_game", False), ("view_close", True)):
            lp.reset()
            new, _ = run.load_fbx(path)
            sc = bpy.context.scene
            cam, _, gnd = contract.setup_stage(sc, 32)
            at = Vector((-0.3, -0.3, 1.5))
            if not half:
                old, _ = run.load_fbx(os.path.join(run.MODELS_DIR, "Hub", "dealer_weapon.fbx"))
                old.location.x += 2.2
                new.location.x -= 2.2
                at.x = 0.0
            for o in bpy.data.objects:
                if o.name.startswith("Interact"):
                    o.hide_render = True
            sc.render.resolution_x, sc.render.resolution_y = (1500, 1100) if not half else (1100, 1100)
            p, y = math.radians(50), math.radians(45)
            d = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p)))
            cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
            cam.data.ortho_scale = 4.9 if half else 10.4
            cam.location = at + d * 60
            sc.render.filepath = os.path.join(a.out, name + ".png")
            bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:])
    sys.stdout.flush()
