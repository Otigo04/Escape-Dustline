"""All item icons of the game in one look (icon_kit.py). Headless:

    blender -b --factory-startup --python tools/blender/make_item_icons.py -- --out FOLDER [--only a,b] [--part 0/4] [--size 512]

Every item id has one source: a model of the game (MODELS), a part of the character (gear), or a builder made for the
picture (item_icons/*.py and the goods of make_goods2.py). --list prints ids without a source.
"""
import importlib
import os
import sys
import traceback

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import icon_kit as kit  # noqa: E402  (first: it refines the builders of the modules below)
import lp  # noqa: E402
import make_goods2 as goods  # noqa: E402
import item_icons  # noqa: E402
for _f in sorted(os.listdir(os.path.dirname(item_icons.__file__))):
    if _f.endswith(".py") and _f[0] != "_" and _f != "base.py":
        importlib.import_module("item_icons." + _f[:-3])

ITEMS = os.path.join(kit.ROOT, "Assets", "_Project", "Art", "Models", "Items")
GUNS = """dust_revolver dustline_ar hunting_rifle rattler_smg scrap_pistol sawed_off hand_cannon arc_pistol ridge_dmr grinder_lmg tesla_scatter
plasma_rifle rail_gun nail_gun dust_torch rivet_cannon storm_coil scrap_launcher pipe_smg service_pistol scrap_crossbow lever_rifle machine_pistol
pump_shotgun burst_carbine drumbeat_smg breacher battle_rifle harvester_lmg longshot""".split()
MODELS = "noise_maker smoke_grenade flashbang sticky_bomb tripwire_mine shock_grenade welding_mask scope_holo scope_3x scope_6x soda_suppressor suppressor suppressor_long dynamo_core compactor_plate reaper_sickle".split()
# trophies of the bosses: models next to their enemies
TROPHIES = dict(signal_lantern="Depot/Enemies/signal_lantern", poacher_whistle="Forest/Enemies/poacher_whistle", powderman_plunger="Quarry/Enemies/powderman_plunger",
                bullnuss_helmet="OldTown/Enemies/bullnuss_helmet", paulingo_mask="Checkpoint/Enemies/Trophy_PaulingoMask", mungel_mask="Harbor/Enemies/Trophy_MungelMask")


def sources():
    s = {}
    for f in goods.GOODS:
        s[f.__name__] = dict(make=f)
    for item, w in goods.wear_data().items():
        s[item] = dict(make=goods.gear_model(item, w), soften=True)
    for item in GUNS:
        s[item] = dict(fbx=item, view=kit.GUN_VIEW, roll=32, soften=True)
    for item in MODELS:
        s[item] = dict(fbx=item, soften=True)
    for item, path in TROPHIES.items():
        s[item] = dict(fbx=os.path.join("..", path), soften=True)
    for item, e in item_icons.ITEMS.items():
        s[item] = e
    return s


def shoot(item, e, folder, size):
    lp.reset()
    if "fbx" in e:
        root = lp.empty(item)
        top, objs = goods.gear.load_fbx(os.path.join(ITEMS, e["fbx"] + ".fbx"))
        for o in objs:
            if o.parent is None:
                mw = o.matrix_world.copy()
                o.parent = root
                o.matrix_world = mw
    else:
        root = e["make"]()
    kit.shoot(root, os.path.join(folder, item + ".png"), size, e.get("view"), e.get("roll", 0), e.get("fill", 0.93), e.get("soften", False))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arg = lambda k, d=None: argv[argv.index(k) + 1] if k in argv else d
    src = sources()
    if "--module" in argv:
        print("SOURCES", ",".join(k for k, e in item_icons.ITEMS.items() if e["module"] == arg("--module")))
        return
    if "--list" in argv:
        print("SOURCES", ",".join(sorted(src)))
        return
    ids = arg("--only").split(",") if arg("--only") else sorted(src)
    if arg("--part"):
        i, n = map(int, arg("--part").split("/"))
        ids = ids[i::n]
    folder = os.path.abspath(arg("--out"))
    os.makedirs(folder, exist_ok=True)
    bad = []
    for item in ids:
        try:
            shoot(item, src[item], folder, int(arg("--size", 512)))
        except Exception:
            traceback.print_exc()
            bad.append(item)
    print("ICONS", len(ids) - len(bad), "BAD", bad)


if __name__ == "__main__":
    main()
