"""Fünf Kisten der Industrial Zone: Werkstattwagen, Schaltschrank, Gefahrgutfass, Lohntresor, Panzerkiste.

Aufruf: blender -b --factory-startup -P tools/blender/make_industrial_crates.py [-- --sheet bild.png]
Regeln wie make_containers.py: Ursprung Mitte Grundfläche, Vorderseite = Blender +Y, Teile Prop_* und Deco_*, das Empty "Lid" ist das
Scharnier. Schaltschrank und Tresor haben eine Tür: ihr "Lid" sitzt an der linken Vorderkante, Unity dreht es um die Hochachse
(IndustrialContainerBuilder.OpenRotation). Export nach Assets/_Project/Art/Models/Containers/<Name>.fbx.
"""
import math
import os
import sys

import bpy

PROJ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
sys.path.insert(0, os.path.join(PROJ, "tools", "blender"))
import lp, props
from lp import box, cyl, empty, mat
from props import P

OUT = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Containers")


def hazard(root, x0, x1, y, z, h, n, parent=None):
    """Schwarz-gelbe Streifen auf einer Vorderseite."""
    w = (x1 - x0) / n
    for i in range(n):
        box("Deco_Hazard", (w * 1.01, .012, h), (x0 + w * (i + .5), y, z), P['yellow'] if i % 2 == 0 else P['black'], 0, 1, parent=parent or root)


def tool_cabinet():
    root = empty("ToolCabinet")
    red, dark = mat("Mat_IcRed", "#A8362B"), mat("Mat_IcRedDark", "#74241D")
    W, D, H = .98, .52, .78
    box("Prop_Body", (W, D, H - .12), (0, 0, .12 + (H - .12) / 2), red, .025, 2, parent=root)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl("Deco_Wheel", .065, .06, (sx * (W / 2 - .12), sy * (D / 2 - .09), .065), P['black'], 10, .01, 1, rot=(0, 90, 0), parent=root)
    for i, (z, h) in enumerate(((.25, .2), (.44, .13), (.58, .1), (.69, .08))):
        box("Deco_Drawer", (W - .12, .03, h), (0, D / 2 + .012, z), dark if i % 2 else red, .012, 1, parent=root)
        box("Deco_Grip", (W - .3, .035, .025), (0, D / 2 + .035, z + h / 2 - .035), P['silver'], .008, 1, parent=root)
    box("Deco_Sticker", (.12, .01, .08), (-.34, D / 2 + .032, .23), P['yellow'], 0, 1, rot=(0, 8, 0), parent=root)
    cyl("Deco_Push", .02, D * .8, (W / 2 + .06, 0, H - .08), P['silver'], 8, 0, 1, rot=(90, 0, 0), parent=root)
    for sy in (-1, 1):
        box("Deco_PushArm", (.08, .03, .03), (W / 2 + .03, sy * D * .36, H - .08), P['silver'], .005, 1, parent=root)
    box("Deco_Inside", (W - .1, D - .1, .02), (0, 0, H + .002), P['black'], 0, 1, parent=root)
    box("Deco_Wrench", (.32, .05, .025), (-.18, .05, H + .02), P['silver'], .008, 1, rot=(0, 0, 25), parent=root)
    box("Deco_Drill", (.2, .08, .08), (.2, 0, H + .03), P['yellow'], .02, 1, rot=(0, 0, -15), parent=root)
    lid = empty("Lid", (0, -D / 2, H), root)
    box("Deco_LidTop", (W + .02, D + .02, .1), (0, D / 2, .05), red, .025, 2, parent=lid)
    box("Deco_LidPanel", (W - .16, D - .14, .015), (0, D / 2, .105), dark, .006, 1, parent=lid)
    box("Deco_LidGrip", (.26, .035, .04), (0, D + .02, .04), P['silver'], .01, 1, parent=lid)
    return root


def control_cabinet():
    root = empty("ControlCabinet")
    steel, dark, blue = mat("Mat_IcSteel", "#5F6E76"), mat("Mat_IcDark", "#23282C"), mat("Mat_IcBlue", "#3E5F78")
    W, D, H = .9, .46, 1.5
    box("Prop_Body", (W, D, H - .08), (0, 0, .08 + (H - .08) / 2), steel, .025, 2, parent=root)
    box("Deco_Foot", (W - .08, D - .06, .1), (0, 0, .05), dark, .01, 1, parent=root)
    box("Deco_Roof", (W + .06, D + .08, .05), (0, .01, H + .015), blue, .015, 1, parent=root)
    box("Deco_Inside", (W - .1, .02, H - .2), (0, D / 2 + .001, .8), dark, .005, 1, parent=root)
    # was man drinnen sieht: Sicherungen, Kabel, Platinen
    for r_ in range(3):
        box("Deco_Rail", (W - .2, .02, .03), (0, D / 2 + .012, .45 + r_ * .36), P['silver'], 0, 1, parent=root)
        for i in range(5):
            box("Deco_Fuse", (.08, .03, .14), (-.28 + i * .14, D / 2 + .02, .45 + r_ * .36), (P['orange'], blue, P['white'], P['yellow'], blue)[(i + r_) % 5], .008, 1, parent=root)
    for x in (-.2, .08, .24):
        box("Deco_Cable", (.02, .015, .9), (x, D / 2 + .012, .8), P['red'] if x < 0 else P['yellow'], 0, 1, parent=root)
    lid = empty("Lid", (-W / 2, D / 2 + .035, .1), root)
    box("Deco_Door", (W, .05, H - .14), (W / 2, .025, (H - .14) / 2 + .01), steel, .018, 2, parent=lid)
    box("Deco_Screen", (.34, .015, .2), (W * .4, .055, 1.08), dark, .008, 1, parent=lid)
    box("Deco_ScreenOn", (.28, .012, .14), (W * .4, .062, 1.08), mat("Mat_IcCyan", "#59D8E8"), 0, 1, parent=lid)
    for i, k in enumerate(('red', 'yellow', 'orange')):
        cyl("Deco_Lamp", .028, .03, (W * .74, .06, 1.15 - i * .08), P[k], 8, 0, 1, rot=(90, 0, 0), parent=lid)
    for i in range(4):
        box("Deco_Vent", (.42, .012, .025), (W * .46, .055, .2 + i * .06), dark, 0, 1, parent=lid)
    box("Deco_Handle", (.04, .05, .2), (W - .09, .07, .66), P['silver'], .01, 1, parent=lid)
    box("Deco_Warn", (.17, .012, .15), (W * .36, .055, .68), P['yellow'], .004, 1, parent=lid)
    box("Deco_WarnBolt", (.035, .014, .11), (W * .36, .06, .68), P['black'], 0, 1, rot=(0, 25, 0), parent=lid)
    return root


def hazmat_drum():
    root = empty("HazmatDrum")
    yel, dark = mat("Mat_IcHazard", "#C99A2E"), mat("Mat_IcDark", "#23282C")
    R, H = .37, .92
    box("Prop_Pallet", (.92, .84, .09), (0, 0, .045), P['wood_d'], .012, 1, parent=root)
    for x in (-.33, 0, .33):
        box("Deco_Plank", (.24, .86, .03), (x, 0, .1), P['wood'], .006, 1, parent=root)
    b = .115
    cyl("Prop_Body", R, H - .04, (0, 0, b + (H - .04) / 2), yel, 14, .02, 1, parent=root)
    for z in (.06, .33, .62, H - .08):
        cyl("Deco_Ring", R + .022, .045, (0, 0, b + z), dark if z in (.06, H - .08) else yel, 14, .008, 1, parent=root)
    box("Deco_Label", (.34, .02, .3), (0, R - .002, b + .475), P['white'], .004, 1, parent=root)
    box("Deco_LabelMark", (.17, .02, .17), (0, R + .012, b + .5), P['red'], 0, 1, rot=(0, 45, 0), parent=root)
    box("Deco_LabelBar", (.24, .02, .03), (0, R + .012, b + .355), dark, 0, 1, parent=root)
    cyl("Deco_Inside", R - .04, .02, (0, 0, b + H - .035), mat("Mat_IcGoo", "#7FBF3F"), 14, 0, 1, parent=root)
    box("Deco_Canister", (.16, .1, .12), (.08, .06, b + H - .06), P['red'], .015, 1, rot=(0, 0, 20), parent=root)
    cyl("Deco_Bottle", .04, .16, (-.12, -.03, b + H - .04), P['white'], 8, .01, 1, rot=(90, 0, 25), parent=root)
    lid = empty("Lid", (0, -R, b + H - .03), root)
    cyl("Deco_LidTop", R + .015, .06, (0, R, .03), yel, 14, .012, 1, parent=lid)
    cyl("Deco_LidRim", R + .03, .03, (0, R, .012), dark, 14, .005, 1, parent=lid)
    cyl("Deco_Bung", .06, .05, (.14, R + .12, .07), P['silver'], 8, .008, 1, parent=lid)
    box("Deco_Lever", (.05, .14, .05), (0, 2 * R + .03, .015), P['silver'], .01, 1, parent=lid)
    return root


def payroll_safe():
    root = empty("PayrollSafe")
    green, dark = mat("Mat_IcSafe", "#34483F"), mat("Mat_IcSafeDark", "#1F2B27")
    W, D, H = .82, .68, .98
    box("Prop_Body", (W, D, H - .1), (0, 0, .1 + (H - .1) / 2), green, .035, 2, parent=root)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Deco_Foot", (.16, .16, .12), (sx * (W / 2 - .1), sy * (D / 2 - .1), .06), P['black'], .015, 1, parent=root)
    for sx in (-1, 1):
        for z in (.18, H - .08):
            box("Deco_Corner", (.13, .03, .13), (sx * (W / 2 - .06), D / 2 + .004, z), P['gold'], .01, 1, parent=root)
    box("Deco_Crest", (.4, .02, .06), (0, D / 2 + .005, H - .045), P['gold'], .006, 1, parent=root)
    box("Deco_Inside", (W - .22, .02, H - .32), (0, D / 2 + .001, .53), P['black'], 0, 1, parent=root)
    box("Deco_Shelf", (W - .24, .035, .025), (0, D / 2 + .008, .52), P['silver'], 0, 1, parent=root)
    for i in range(3):
        box("Deco_GoldBar", (.15, .04, .06), (-.18 + i * .17, D / 2 + .015, .57), P['gold'], .008, 1, parent=root)
    box("Deco_Cash", (.3, .04, .1), (-.08, D / 2 + .015, .36), mat("Mat_IcCash", "#7C9A62"), .008, 1, parent=root)
    lid = empty("Lid", (-(W - .16) / 2, D / 2 + .045, .2), root)
    w, h = W - .16, H - .27
    box("Deco_Door", (w, .07, h), (w / 2, .01, h / 2), green, .02, 2, parent=lid)
    box("Deco_DoorPanel", (w - .12, .02, h - .12), (w / 2, .048, h / 2), dark, .01, 1, parent=lid)
    cyl("Deco_Dial", .085, .04, (w * .5, .07, h * .68), P['silver'], 14, .008, 1, rot=(90, 0, 0), parent=lid)
    cyl("Deco_DialCore", .045, .05, (w * .5, .08, h * .68), P['black'], 10, .006, 1, rot=(90, 0, 0), parent=lid)
    for a in (0, 60, 120):
        box("Deco_Spoke", (.24, .025, .025), (w * .5, .085, h * .32), P['gold'], .006, 1, rot=(0, a, 0), parent=lid)
    cyl("Deco_Hub", .045, .05, (w * .5, .085, h * .32), P['gold'], 10, .006, 1, rot=(90, 0, 0), parent=lid)
    for z in (.12, h - .12):
        cyl("Deco_Hinge", .028, .13, (-.012, .02, z), P['silver'], 8, 0, 1, parent=lid)
    return root


def armored_crate():
    root = empty("ArmoredCrate")
    slate, dark, org = mat("Mat_IcSlate", "#4A5560"), mat("Mat_IcDark", "#23282C"), mat("Mat_IcOrange", "#D9772B")
    W, D, H = 1.36, .68, .56
    box("Prop_Body", (W, D, H - .06), (0, 0, .06 + (H - .06) / 2), slate, .035, 2, parent=root)
    for x in (-.45, .45):
        box("Deco_Skid", (.16, D + .06, .08), (x, 0, .04), dark, .012, 1, parent=root)
    for sx in (-1, 1):
        box("Deco_Post", (.13, D + .05, H - .03), (sx * (W / 2 - .05), 0, H / 2 + .01), dark, .025, 1, parent=root)
        box("Deco_Handle", (.04, .26, .05), (sx * (W / 2 + .045), 0, .34), P['silver'], .01, 1, parent=root)
        box("Deco_Rib", (.07, D + .03, H - .1), (sx * .25, 0, H / 2 + .02), slate, .015, 1, parent=root)
    hazard(root, -.2, .2, D / 2 + .022, .16, .07, 6)
    box("Deco_Plate", (.34, .02, .17), (0, D / 2 + .01, .36), org, .008, 1, parent=root)
    box("Deco_PlateText", (.24, .015, .03), (0, D / 2 + .022, .39), P['white'], 0, 1, parent=root)
    box("Deco_PlateText", (.16, .015, .03), (-.04, D / 2 + .022, .33), P['white'], 0, 1, parent=root)
    box("Deco_Inside", (W - .16, D - .14, .02), (0, 0, H + .002), mat("Mat_IcFoam", "#2B2D2E"), 0, 1, parent=root)
    box("Deco_Gun", (.7, .07, .05), (-.05, .06, H + .025), P['black'], .012, 1, rot=(0, 0, 5), parent=root)
    box("Deco_Cell", (.12, .12, .1), (.4, -.12, H + .035), mat("Mat_IcCyan", "#59D8E8"), .015, 1, parent=root)
    box("Deco_Cell", (.12, .12, .1), (.24, -.14, H + .035), mat("Mat_IcCyan", "#59D8E8"), .015, 1, parent=root)
    lid = empty("Lid", (0, -D / 2, H), root)
    box("Deco_LidTop", (W + .02, D + .02, .13), (0, D / 2, .065), slate, .035, 2, parent=lid)
    for sx in (-1, 1):
        box("Deco_LidPost", (.13, D + .06, .15), (sx * (W / 2 - .05), D / 2, .07), dark, .025, 1, parent=lid)
        box("Deco_Latch", (.1, .05, .16), (sx * .38, D + .035, 0), org, .012, 1, parent=lid)
    box("Deco_LidPanel", (.62, D - .2, .03), (0, D / 2, .135), dark, .012, 1, parent=lid)
    box("Deco_Lock", (.2, .05, .12), (0, D + .03, .0), P['silver'], .012, 1, parent=lid)
    box("Deco_LockLight", (.1, .02, .035), (0, D + .06, .01), mat("Mat_IcCyan", "#59D8E8"), 0, 1, parent=lid)
    return root


MAKERS = {"ToolCabinet": tool_cabinet, "ControlCabinet": control_cabinet, "HazmatDrum": hazmat_drum, "PayrollSafe": payroll_safe, "ArmoredCrate": armored_crate}

if __name__ == "__main__":
    for name, make in MAKERS.items():
        lp.reset()
        props.palette()
        root = make()
        lp.export_fbx(os.path.join(OUT, name + ".fbx"), [root])
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        print(name, len(meshes), "parts", sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons), "tris")
