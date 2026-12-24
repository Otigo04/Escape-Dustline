"""Gadgets: throwables, sights and suppressors (Assets/_Project/Scripts/Economy/GadgetPlan.cs). Headless:

    blender -b --factory-startup --python tools/blender/make_gadgets.py -- [--only a,b] [--no-export] [--icons]

Default: FBX export to Art/Models/Items. --icons: 512 px icons to UI/Icons, same look as make_industrial_gear.py.
Unity axes (x right, y up, z front). Throwables stand on y = 0. Sights: rail on y = 0, front lens to +z.
Suppressors: thread in the origin, front to +z, empty "MuzzlePoint" at the tip (CharacterVisual screws them on).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import make_industrial_gear as gear  # noqa: E402
import lp  # noqa: E402
from kit2 import contract  # noqa: E402
from make_industrial_gear import FWD, SIDE, bolts, box, cyl, m, pipe, prism, ring, seg, shell  # noqa: E402

gear.PAL.update(gun="#33383D", gun_l="#4B5258", gun_d="#22262A", green="#4F6B3A", cola="#B5302A", tin="#A9B1B4", tape="#8D8F88",
                clay="#B9A070", brass="#C79A3A")
gear.GLOW.update(lens="#4FB3B8", lens_l="#A9E6E2", holo="#FF4A3A", flash="#FFF3C8")


def circle(n, r, off=0.0):
    for i in range(n):
        a = math.radians(off + 360 * i / n)
        yield math.cos(a) * r, math.sin(a) * r, math.degrees(a)


# ---------------------------------------------------------------- throwables

def fuse_head(r, y, lever):
    """Neck, cap, safety lever and pin ring of a canister grenade."""
    cyl("Neck", 0.026, 0.04, (0, y + 0.02, 0), m('steel_l'), r, 8)
    cyl("Cap", 0.03, 0.022, (0, y + 0.048, 0), m('steel_d'), r, 8)
    box("LeverTop", (0.085, 0.014, 0.028), (-0.03, y + 0.064, 0), m(lever), r, 0)
    seg("Lever", (-0.07, y + 0.064, 0), (-0.09, y - 0.09, 0), 0.028, 0.012, m(lever), r)
    ring("Ring", 0.027, 0.006, (0.055, y + 0.04, 0), m('steel_l'), r, 'z', 10, 4)


def smoke_grenade():
    r = lp.empty("smoke_grenade")
    cyl("Body", 0.06, 0.2, (0, 0.11, 0), m('steel'), r, 12, bevel=0.01)
    cyl("Foot", 0.063, 0.016, (0, 0.012, 0), m('steel_d'), r, 12)
    cyl("Band", 0.0625, 0.062, (0, 0.105, 0), m('green'), r, 12)
    for y in (0.068, 0.142):
        cyl("Line", 0.0632, 0.01, (0, y, 0), m('chalk'), r, 12)
    # the holes the smoke comes out of
    for x, z, a in circle(6, 0.0605, 15):
        box("Hole", (0.012, 0.022, 0.012), (x, 0.182, z), m('black'), r, 0, rot=(0, -a, 0))
    fuse_head(r, 0.208, 'chalk')
    return r


def flashbang():
    r = lp.empty("flashbang")
    k = m('gun_d')
    for y in (0.02, 0.196):
        cyl("Hex", 0.066, 0.034, (0, y, 0), m('gun_l'), r, 6, bevel=0.005)
    cyl("Core", 0.045, 0.17, (0, 0.108, 0), m('flash'), r, 10)
    for x, z, a in circle(6, 0.052, 30):
        box("Rib", (0.014, 0.15, 0.022), (x, 0.108, z), k, r, 0, rot=(0, -a, 0))
    cyl("Band", 0.0595, 0.034, (0, 0.108, 0), m('chalk'), r, 6)
    fuse_head(r, 0.21, 'steel_l')
    return r


def noise_maker():
    """Tin can with a bell alarm clock movement on top: two bells and a hammer, battery taped to the side."""
    r = lp.empty("noise_maker")
    cyl("Can", 0.066, 0.13, (0, 0.067, 0), m('tin'), r, 12)
    for y in (0.006, 0.128):
        cyl("Rim", 0.07, 0.012, (0, y, 0), m('steel_l'), r, 12)
    cyl("Label", 0.0675, 0.062, (0, 0.067, 0), m('yellow'), r, 12)
    box("Mark", (0.036, 0.036, 0.012), (0, 0.067, 0.063), m('cola'), r, 0, rot=(0, 0, 45))
    box("MarkL", (0.012, 0.036, 0.036), (0.063, 0.067, 0), m('cola'), r, 0, rot=(45, 0, 0))
    for sx in (-1, 1):
        shell("Bell", [(0.158, 0.043, 0.043, 0), (0.172, 0.041, 0.041, 0), (0.194, 0.026, 0.026, 0), (0.202, 0.008, 0.008, 0)],
              m('brass'), r, 9, cap=True).location.x += -sx * 0.044
        cyl("BellPost", 0.008, 0.05, (sx * 0.044, 0.15, 0), m('steel_d'), r, 5)
    seg("Hammer", (0, 0.13, 0), (0, 0.215, 0), 0.01, 0.01, m('steel_d'), r)
    cyl("HammerHead", 0.013, 0.036, (0, 0.215, 0), m('steel'), r, 7, rot=SIDE)
    cyl("Battery", 0.022, 0.09, (-0.084, 0.07, 0.012), m('gun_d'), r, 8)
    cyl("BatteryTop", 0.022, 0.018, (-0.084, 0.122, 0.012), m('rust_l'), r, 8)
    pipe("Wire", [(-0.084, 0.13, 0.012), (-0.08, 0.158, 0.03), (-0.04, 0.15, 0.036), (-0.01, 0.13, 0.02)], 0.005, m('red'), r, 4)
    return r


def sticky_bomb():
    """Three sticks of clay in tape, a timer and spikes of glue."""
    r = lp.empty("sticky_bomb")
    for x, z in ((-0.034, -0.02), (0.034, -0.02), (0, 0.036)):
        cyl("Stick", 0.034, 0.2, (x, 0.1, z), m('clay'), r, 9)
        cyl("StickEnd", 0.026, 0.21, (x, 0.1, z), m('leather'), r, 9)
    shell("Tape", [(0.045, 0.075, 0.075, 0.0), (0.082, 0.075, 0.075, 0.0)], m('tape'), r, 9)
    shell("Tape2", [(0.13, 0.075, 0.075, 0.0), (0.165, 0.075, 0.075, 0.0)], m('tape'), r, 9)
    box("Timer", (0.085, 0.066, 0.03), (0, 0.108, 0.083), m('gun'), r, 0.006)
    box("Screen", (0.056, 0.026, 0.01), (0, 0.118, 0.1), m('alarm'), r, 0)
    for i in range(3):
        box("Key", (0.012, 0.01, 0.01), (-0.018 + i * 0.018, 0.09, 0.1), m('chalk'), r, 0)
    pipe("WireA", [(-0.03, 0.14, 0.085), (-0.045, 0.2, 0.06), (-0.034, 0.215, 0.0), (-0.034, 0.2, -0.02)], 0.005, m('red'), r, 4)
    pipe("WireB", [(0.03, 0.14, 0.085), (0.05, 0.21, 0.05), (0.034, 0.22, 0.0), (0.034, 0.2, -0.02)], 0.005, m('yellow'), r, 4)
    return r


def tripwire_mine():
    """Flat mine on three legs with a feeler ring and a red lamp."""
    r = lp.empty("tripwire_mine")
    cyl("Base", 0.125, 0.034, (0, 0.05, 0), m('olive'), r, 12, bevel=0.008)
    cyl("Lid", 0.1, 0.028, (0, 0.08, 0), m('gun'), r, 12, 0.082)
    cyl("Stripe", 0.127, 0.012, (0, 0.05, 0), m('yellow'), r, 12)
    for x, z, a in circle(3, 0.12, 90):
        seg("Leg", (x * 0.95, 0.055, z * 0.95), (x * 1.42, 0.0, z * 1.42), 0.024, 0.014, m('steel_d'), r)
    for x, z, a in circle(3, 0.062, 30):
        seg("Feeler", (x, 0.085, z), (x * 1.55, 0.155, z * 1.55), 0.008, 0.008, m('steel_l'), r)
        box("Tip", (0.016, 0.016, 0.016), (x * 1.55, 0.158, z * 1.55), m('alarm'), r, 0)
    cyl("LampRing", 0.032, 0.02, (0, 0.1, 0), m('steel_l'), r, 8)
    shell("Lamp", [(0.108, 0.024, 0.024, 0), (0.126, 0.02, 0.02, 0), (0.137, 0.006, 0.006, 0)], m('alarm'), r, 8, cap=True)
    return r


# ---------------------------------------------------------------- sights

def rail(r, length, y=0.0):
    """Clamp of a sight: foot, two jaws, two screws."""
    box("Foot", (0.052, 0.018, length), (0, y + 0.02, 0), m('gun'), r, 0.004)
    for sx in (-1, 1):
        box("Jaw", (0.012, 0.024, length * 0.9), (sx * 0.028, y + 0.01, 0), m('gun_l'), r, 0)
        for sz in (-1, 1):
            cyl("Screw", 0.01, 0.012, (sx * 0.037, y + 0.014, sz * length * 0.3), m('steel_l'), r, 6, rot=SIDE)


def scope_holo():
    r = lp.empty("scope_holo")
    rail(r, 0.17)
    box("Body", (0.062, 0.036, 0.17), (0, 0.047, 0), m('gun'), r, 0.006)
    box("Battery", (0.07, 0.03, 0.05), (0, 0.045, -0.05), m('gun_l'), r, 0.005)
    # hood: two walls and a roof round the glass
    for sx in (-1, 1):
        prism("Wall", [(-0.02, 0.06), (0.078, 0.06), (0.078, 0.132), (0.012, 0.14)], 0.006, (sx * 0.037, 0, 0), m('gun_l'), r)
    box("Roof", (0.08, 0.012, 0.068), (0, 0.137, 0.044), m('gun_l'), r, 0.003, rot=(-5, 0, 0))
    box("Glass", (0.066, 0.068, 0.006), (0, 0.099, 0.06), m('lens'), r, 0)
    ring("Circle", 0.02, 0.0028, (0, 0.099, 0.066), m('holo'), r, 'z', 14, 3)
    box("Dot", (0.007, 0.007, 0.006), (0, 0.099, 0.066), m('holo'), r, 0)
    for x in (-0.012, 0.012):
        box("Key", (0.014, 0.01, 0.006), (x, 0.045, 0.087), m('steel_l'), r, 0)
    return r


def tube_scope(name, rows, y, base, turrets, glass, mark):
    """Round scope from rows (z, radius); the last row is the front."""
    r = lp.empty(name)
    rail(r, base)
    for sz in (-1, 1):
        box("Mount", (0.034, y - 0.02, 0.028), (0, y * 0.5 + 0.012, sz * base * 0.32), m('gun'), r, 0.004)
        cyl("Clamp", min(q[1] for q in rows) + 0.009, 0.03, (0, y, sz * base * 0.32), m('gun_l'), r, 10, rot=FWD)
    for (z0, r0), (z1, r1) in zip(rows, rows[1:]):
        if z1 - z0 > 0.002:
            cyl("Tube", r0, z1 - z0, (0, y, (z0 + z1) / 2), m('gun' if r0 == r1 else 'gun_l'), r, 10, r1, rot=FWD)
    front, back = rows[-1], rows[0]
    cyl("Lens", front[1] * 0.84, 0.006, (0, y, front[0] + 0.001), m(glass), r, 10, rot=FWD)
    cyl("Shine", front[1] * 0.3, 0.004, (0.3 * front[1], y + 0.32 * front[1], front[0] + 0.005), m('lens_l'), r, 8, rot=FWD)
    ring("LensRing", front[1] * 0.93, front[1] * 0.1, (0, y, front[0]), m('gun_l'), r, 'z', 10, 3)
    ring("EyeRing", back[1] * 0.93, 0.006, (0, y, back[0]), m('gun_l'), r, 'z', 10, 3)
    for x, dy, rot in turrets:
        cyl("Turret", 0.021, 0.034, (x * 0.05, y + dy * 0.05, 0), m('gun_l'), r, 8, rot=rot)
        cyl("TurretCap", 0.0165, 0.044, (x * 0.05, y + dy * 0.05, 0), m('gun'), r, 8, rot=rot)
    if mark:
        cyl("Mark", front[1] * 1.015, 0.012, (0, y, front[0] - 0.024), m(mark), r, 10, rot=FWD)
    return r


TOP, LEFT = (0, 1, (0, 0, 0)), (-1, 0, SIDE)


def scope_3x():
    # short and thick: a prism block between two rings
    r = tube_scope("scope_3x", [(-0.075, 0.036), (-0.05, 0.036), (-0.044, 0.03), (0.05, 0.03), (0.056, 0.042), (0.09, 0.042)],
                   0.075, 0.12, [TOP, LEFT], 'lens', None)
    box("Block", (0.066, 0.062, 0.076), (0, 0.075, 0.0), m('gun'), r, 0.008)
    box("Panel", (0.07, 0.03, 0.04), (0, 0.072, 0.0), m('olive'), r, 0.004)
    return r


def scope_6x():
    return tube_scope("scope_6x", [(-0.2, 0.034), (-0.13, 0.034), (-0.115, 0.022), (0.075, 0.022), (0.13, 0.044), (0.215, 0.044)],
                      0.072, 0.16, [TOP, LEFT], 'lens', 'brass')


# ---------------------------------------------------------------- suppressors

def soda_suppressor():
    """A drinks can on a pipe thread, wrapped in tape (like its painted icon)."""
    r = lp.empty("soda_suppressor")
    cyl("Thread", 0.018, 0.03, (0, 0, 0.012), m('steel_d'), r, 8, rot=FWD)
    cyl("NeckBack", 0.026, 0.016, (0, 0, 0.028), m('steel_l'), r, 12, 0.036, rot=FWD)
    cyl("Can", 0.036, 0.13, (0, 0, 0.101), m('tin'), r, 12, rot=FWD)
    for i, key in enumerate(('tape', 'tape', 'rust_l', 'tape')):
        cyl("Wrap", 0.0378, 0.02, (0, 0, 0.054 + i * 0.031), m(key), r, 12, rot=(90 + (6 if i % 2 else -6), 0, 0))
    cyl("NeckFront", 0.036, 0.014, (0, 0, 0.173), m('tin'), r, 12, 0.028, rot=FWD)
    cyl("Hole", 0.011, 0.004, (0, 0, 0.181), m('black'), r, 8, rot=FWD)
    lp.empty("MuzzlePoint", gear.U(0, 0, 0.185), r)
    return r


def _can(name, radius, length, rings, band):
    r = lp.empty(name)
    cyl("Thread", radius * 0.62, 0.03, (0, 0, 0.012), m('steel_d'), r, 10, rot=FWD)
    cyl("Back", radius * 0.8, 0.02, (0, 0, 0.034), m('gun_l'), r, 12, radius, rot=FWD)
    cyl("Tube", radius, length - 0.06, (0, 0, 0.044 + (length - 0.06) / 2), m('gun'), r, 12, rot=FWD)
    for i in range(rings):
        cyl("Groove", radius * 1.035, 0.008, (0, 0, 0.062 + i * 0.018), m('gun_l'), r, 12, rot=FWD)
    cyl("Band", radius * 1.03, 0.014, (0, 0, length - 0.045), m(band), r, 12, rot=FWD)
    cyl("Front", radius, 0.016, (0, 0, length - 0.008), m('gun_l'), r, 12, radius * 0.82, rot=FWD)
    cyl("Hole", radius * 0.36, 0.004, (0, 0, length + 0.001), m('black'), r, 8, rot=FWD)
    lp.empty("MuzzlePoint", gear.U(0, 0, length + 0.004), r)
    return r


def suppressor():
    return _can("suppressor", 0.03, 0.22, 4, 'steel')


def suppressor_long():
    return _can("suppressor_long", 0.036, 0.33, 7, 'brass')


# ---------------------------------------------------------------- main

THROWN = [smoke_grenade, flashbang, noise_maker, sticky_bomb, tripwire_mine]
SIGHTS = [scope_holo, scope_3x, scope_6x]
CANS = [soda_suppressor, suppressor, suppressor_long]
# where the camera of the icon stands
SIDEWAYS = (0.95, -1.0, 0.62)
VIEWS = {f: SIDEWAYS for f in SIGHTS + CANS}
VIEWS[tripwire_mine] = (-0.42, -1.0, 0.8)
# painted icons that exist already and stay
KEEP_ICONS = ("soda_suppressor", "suppressor")
BUDGET = 900


def build(fn):
    root = fn()
    gear.join(root)
    gear.bpy.context.view_layer.update()
    if fn in THROWN:
        gear.fit(root, None, True)
    return root


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = argv[argv.index("--only") + 1].split(",") if "--only" in argv else None
    todo = [f for f in THROWN + SIGHTS + CANS if only is None or f.__name__ in only]
    # icon() of the industrial gear builds through this name
    gear.build = build
    bad = 0
    for fn in todo:
        if "--icons" in argv:
            if fn.__name__ in KEEP_ICONS:
                continue
            gear.icon(fn, view=VIEWS.get(fn))
            continue
        lp.reset()
        root = build(fn)
        t = contract.tris(root)
        bad += t > BUDGET
        print("OK  " if t <= BUDGET else "OVER", fn.__name__, t, contract.measure(root)["size"])
        if "--no-export" not in argv:
            lp.export_fbx(os.path.join(gear.ITEMS, fn.__name__ + ".fbx"), [root])
    print("gadgets done", len(todo), "over budget", bad)


if __name__ == "__main__":
    main()
