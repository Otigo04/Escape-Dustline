"""Medicine, food, stims, crafting materials, ammunition, throwables."""
import math

from . import item
from .base import (FWD, SIDE, ball, bolt_sign, box, cross, cyl, disc, gearwheel, grp, lathe, pipe, plate, polar, ring, root, rrect, text)


def injector(band, fluid, sign):
    """Auto-injector lying at an angle: grip, window with the fluid, cap with the needle."""
    r = root()
    t = grp(r, rot=(0, 0, -45))
    cyl(t, .062, .2, (0, .05, 0), "clear")
    cyl(t, .05, .19, (0, .05, 0), fluid)
    cyl(t, .072, .15, (0, -.13, 0), band)
    cyl(t, .076, .022, (0, -.05, 0), "steel_d")
    cyl(t, .072, .05, (0, .165, 0), band)
    cyl(t, .05, .05, (0, .21, 0), "steel_l", r2=.03)
    cyl(t, .009, .13, (0, .29, 0), "silver")
    cyl(t, .05, .05, (0, -.225, 0), "steel_d")
    cyl(t, .066, .025, (0, -.255, 0), band)
    s = grp(t, (0, -.13, 0), (0, 22, 0))
    if sign == "cross":
        cross(s, .07, (0, 0, .073), "white")
    elif sign == "bolt":
        bolt_sign(s, .1, (0, 0, .073), "white")
    elif sign == "eye":
        ring(s, .026, .007, (0, 0, .073), "white", "z")
        cyl(s, .01, .01, (0, 0, .074), "white", rot=FWD)
    elif sign == "coin":
        cyl(s, .03, .01, (0, 0, .073), "gold_l", rot=FWD)
    elif sign == "moon":
        plate(s, [(math.cos(a / 10) * .034, math.sin(a / 10) * .034) for a in range(9, 55, 3)] + [(math.cos(a / 10) * .026 + .014, math.sin(a / 10) * .026) for a in range(54, 9, -3)], .008, (0, 0, .073), "white", .001)
    elif sign == "shield":
        plate(s, [(-.03, .032), (.03, .032), (.03, -.005), (0, -.04), (-.03, -.005)], .008, (0, 0, .073), "white", .001)
    return r


for _id, _b, _f, _s in (("scav_stim", "yellow", "flame", "coin"), ("focus_stim", "blue", "volt", "eye"), ("combat_stim", "red", "alarm", "bolt"),
                        ("shadow_stim", "dark", "purple", "moon"), ("iron_stim", "steel", "steel_l", "shield")):
    item(_id)(lambda b=_b, f=_f, s=_s: injector(b, f, s))


def syringe_body(fluid, level, plunger):
    r = root()
    t = grp(r, rot=(0, 0, 45))
    cyl(t, .055, .3, (0, .02, 0), "clear")
    cyl(t, .046, level, (0, -.13 + level / 2, 0), fluid)
    cyl(t, .05, .03, (0, -.115 + level, 0), "black")
    cyl(t, .012, .3 - level + .1, (0, -.1 + level + (.4 - level) / 2, 0), plunger)
    cyl(t, .055, .018, (0, .31, 0), plunger)
    box(t, (.2, .02, .06), (0, .172, 0), plunger, .008)
    for i in range(5):
        box(t, (.03, .006, .006), (.028, -.07 + .045 * i, .046), "ink", .001)
    cyl(t, .03, .05, (0, -.15, 0), plunger, r2=.05, rot=None)
    cyl(t, .017, .05, (0, -.19, 0), "steel_l")
    cyl(t, .006, .17, (0, -.29, 0), "silver")
    return r


@item()
def syringe():
    return syringe_body("sky", .16, "white")


@item()
def adrenaline():
    return syringe_body("yellow", .2, "red")


def roll_of(col, stripe=None, core="cream", width=.17):
    """Roll standing on its side with a loose end."""
    r = root()
    t = grp(r, (0, .17, 0), (0, 18, 0))
    cyl(t, .17, width, (0, 0, 0), col, rot=FWD)
    for q in (.15, .125, .1):
        ring(t, q, .004, (0, 0, width / 2 + .001), core, "z")
    cyl(t, .062, width + .012, (0, 0, 0), core, rot=FWD)
    cyl(t, .045, width + .02, (0, 0, 0), "dark", rot=FWD)
    pipe_strip = [(.0, -.17), (.12, -.17), (.26, -.168), (.27, -.16), (.12, -.158), (.0, -.155)]
    plate(t, pipe_strip, width * .98, (0, 0, 0), col, .003)
    if stripe:
        cyl(t, .1715, width * .2, (0, 0, 0), stripe, rot=FWD)
    return r


@item()
def bandage():
    r = root()
    t = grp(r, (0, .16, 0), (0, 30, 0))
    cyl(t, .16, .24, (0, 0, 0), "white", rot=FWD)
    for q in (.14, .115, .09, .065, .04):
        ring(t, q, .005, (0, 0, .12), "cloth", "z")
    plate(t, [(0, -.16), (.3, -.16), (.31, -.15), (.1, -.147), (0, -.14)], .236, (0, 0, 0), "white", .003)
    box(t, (.012, .01, .236), (.25, -.148, 0), "red", .002)
    c = grp(t, (0, .16, 0), (-90, 0, 0))
    cross(c, .13, (0, 0, 0), "red", .012)
    return r


@item()
def medical_tape():
    return roll_of("white", None, "red", .12)


@item()
def duct_tape():
    return roll_of("silver_d", None, "tan", .15)


def case_box(body, trim, size, sign="cross", sign_col="red", handle=True, badge="white"):
    w, h, d = size
    r = root()
    box(r, (w, h * .58, d), (0, h * .29, 0), body, .03)
    box(r, (w, h * .4, d), (0, h * .8, 0), body, .03)
    box(r, (w * 1.008, h * .035, d * 1.01), (0, h * .59, 0), trim, .004)
    for x in (-w * .32, w * .32):
        box(r, (w * .1, h * .2, .022), (x, h * .6, d / 2 + .006), trim, .006)
    if handle:
        pipe(r, [(-w * .2, h, 0), (-w * .2, h * 1.16, 0), (w * .2, h * 1.16, 0), (w * .2, h, 0)], .016, trim, soft=False)
        for x in (-w * .2, w * .2):
            box(r, (.05, .03, .05), (x, h * 1.005, 0), trim, .008)
    if badge:
        cyl(r, h * .25, .016, (0, h * .42, d / 2 + .006), badge, rot=FWD)
    if sign == "cross":
        cross(r, h * .33, (0, h * .42, d / 2 + .018), sign_col)
    return r


@item()
def medkit():
    return case_box("white", "steel_d", (.46, .32, .2), badge=None)


@item()
def q_medical_reserve():
    r = case_box("red", "steel_l", (.6, .32, .2), sign_col="red")
    box(r, (.13, .05, .01), (.2, .1, .103), "gold", .003)
    return r


@item()
def trauma_kit():
    r = root()
    box(r, (.52, .3, .2), (0, .15, 0), "dark", .05)
    box(r, (.4, .17, .05), (0, .12, .11), "black", .025)
    pipe(r, [(-.2, .23, .1), (0, .232, .1), (.2, .23, .1)], .006, "steel_l")
    box(r, (.03, .05, .012), (.12, .21, .108), "red", .004)
    for x in (-.17, .17):
        box(r, (.04, .31, .21), (x, .152, .001), "olive_d", .012)
        box(r, (.055, .035, .02), (x, .25, .106), "steel_d", .006)
    pipe(r, [(-.1, .29, 0), (-.09, .36, 0), (.09, .36, 0), (.1, .29, 0)], .018, "black")
    cyl(r, .07, .014, (0, .12, .137), "white", rot=FWD)
    cross(r, .095, (0, .12, .147), "red")
    return r


def bottle_pills(body, cap, stripe, pills, rib=True):
    r = root()
    lathe(r, [(.1, 0), (.112, .012), (.112, .22), (.1, .245), (.085, .255), (.085, .27)], (0, 0, 0), body)
    cyl(r, .1145, .13, (0, .115, 0), "white")
    cyl(r, .1155, .022, (0, .06, 0), stripe)
    cyl(r, .108, .075, (0, .3, 0), cap)
    if rib:
        for x, z, a in polar(20, .108):
            box(r, (.008, .06, .012), (x, .3, z), cap, .002, rot=(0, 90 - a, 0))
    s = grp(r, (0, .13, 0), (0, 22, 0))
    cross(s, .08, (0, 0, .115), stripe)
    for i, (x, z, a, k) in enumerate(((.17, .06, 30, 0), (.1, .16, -50, 1), (.21, .15, 80, 0))):
        g = grp(r, (x, .026, z), (0, a, 90))
        if pills == "caps":
            cyl(g, .025, .035, (0, .018, 0), "red" if k == 0 else "blue")
            ball(g, .025, (0, .035, 0), "red" if k == 0 else "blue")
            cyl(g, .025, .035, (0, -.018, 0), "white")
            ball(g, .025, (0, -.035, 0), "white")
        else:
            cyl(r, .034, .02, (x, .012 + .016 * k, z), "white")
    return r


item("painkillers")(lambda: bottle_pills("orange", "white", "red", "round"))
item("antibiotics")(lambda: bottle_pills("teal", "white", "teal", "caps"))


@item()
def healing_salve():
    r = root()
    cyl(r, .17, .1, (0, .05, 0), "silver")
    cyl(r, .173, .05, (0, .05, 0), "green")
    ring(r, .165, .009, (0, .1, 0), "silver_d")
    cyl(r, .155, .012, (0, .1, 0), "lime")
    for q in (.11, .06):
        ring(r, q, .01, (0, .106, 0), "lime")
    t = grp(r, (.15, .13, -.09), (-62, -12, 0))
    cyl(t, .172, .035, (0, 0, 0), "silver")
    cyl(t, .15, .012, (0, .02, 0), "white")
    s = grp(t, (0, .027, 0), (-90, 0, 0))
    cross(s, .15, (0, 0, 0), "green")
    return r


@item()
def energy_bar():
    r = root()
    t = grp(r, rot=(-12, 0, -28))
    box(t, (.34, .15, .06), (-.04, 0, 0), "blue", .022)
    z = [(-.22, -.08), (-.25, -.06), (-.225, -.04), (-.25, -.02), (-.225, 0), (-.25, .02), (-.225, .04), (-.25, .06), (-.22, .08), (-.19, .08), (-.19, -.08)]
    plate(t, z, .018, (0, 0, 0), "blue_d", .003)
    box(t, (.13, .152, .063), (-.03, 0, 0), "yellow", .02)
    bolt_sign(t, .12, (-.03, 0, .034), "white")
    box(t, (.15, .125, .05), (.17, 0, 0), "wood_l", .02)
    for i, (x, y) in enumerate(((.15, .04), (.2, .03), (.17, -.01), (.22, -.03), (.16, -.045), (.235, .045))):
        ball(t, (.019, .015, .014), (x, y, .024), ("cream", "wood", "red_d")[i % 3], (0, 0, 40 * i))
    plate(t, [(.09, -.078), (.13, -.06), (.1, -.03), (.135, 0), (.1, .03), (.13, .055), (.09, .078)], .066, (0, 0, 0), "silver", .004)
    return r


@item()
def water_bottle():
    r = root()
    lathe(r, [(.085, 0), (.1, .015), (.1, .1), (.092, .115), (.1, .13), (.1, .3), (.085, .35), (.045, .4), (.04, .43)], (0, 0, 0), "clear_b")
    lathe(r, [(.075, .01), (.09, .02), (.09, .3), (.075, .34)], (0, 0, 0), "sky")
    cyl(r, .1025, .13, (0, .215, 0), "white")
    cyl(r, .1035, .03, (0, .175, 0), "blue")
    s = grp(r, (0, .225, 0), (0, 22, 0))
    plate(s, [(0, .045), (.022, .005), (.026, -.012), (.014, -.03), (-.014, -.03), (-.026, -.012), (-.022, .005)], .008, (0, 0, .103), "blue", .001)
    cyl(r, .046, .045, (0, .45, 0), "blue")
    return r


def open_can(body, label, lid=True):
    r = root()
    cyl(r, .13, .25, (0, .125, 0), "silver_d")
    for y in (.012, .245):
        ring(r, .13, .008, (0, y, 0), "silver")
    cyl(r, .1325, .16, (0, .125, 0), label)
    if lid:
        t = grp(r, (-.03, .25, -.115), (-68, 14, 0))
        cyl(t, .122, .008, (0, 0, .11), "silver")
        for q in (.09, .05):
            ring(t, q, .004, (0, .005, .11), "silver_d")
    return r


@item()
def canned_beans():
    r = open_can("silver", "red")
    cyl(r, .134, .03, (0, .075, 0), "cream")
    cyl(r, .121, .01, (0, .238, 0), "meat")
    for i in range(16):
        a, q = i * 2.4, .1 * math.sqrt((i + .5) / 16)
        ball(r, (.026, .018, .017), (math.cos(a) * q, .247, math.sin(a) * q), "bean", (0, 60 * i, 0))
    s = grp(r, (0, .14, 0), (0, 22, 0))
    ball(s, (.042, .026, .01), (0, .015, .134), "bean", (0, 0, 20))
    return r


@item()
def tin_can():
    r = open_can("silver", "silver")
    for y in (.07, .1, .13, .16, .19):
        ring(r, .1325, .004, (0, y, 0), "silver_d")
    cyl(r, .121, .012, (0, .238, 0), "black")
    s = grp(r, (0, .08, 0), (0, 15, 0))
    ball(s, (.05, .03, .006), (0, 0, .1315), "rust_l")
    ball(s, (.02, .034, .006), (.06, .07, .118), "rust_l")
    return r


@item()
def jerky():
    r = root()
    for i, (x, y, a, k) in enumerate(((-.1, .0, 24, 0), (.0, .03, 4, 1), (.1, .0, -20, 0), (.05, -.03, -40, 1), (-.05, -.02, 40, 1))):
        t = grp(r, (x * .6, y, .02 * i), (0, 0, a))
        o = [(-.035, -.2), (0, -.21), (.035, -.19), (.042, -.08), (.03, 0), (.045, .1), (.03, .2), (-.01, .21), (-.04, .18), (-.032, .06), (-.045, -.06)]
        plate(t, o, .03, (0, 0, 0), "meat" if k else "meat_l", .01)
        pipe(t, [(-.012, -.15, .015), (.008, -.03, .016), (-.008, .06, .016), (.008, .15, .015)], .005, "meat_l" if k else "bone")
    pipe(r, [(-.09, -.035, .1), (0, -.045, .125), (.09, -.03, .1)], .014, "cord")
    pipe(r, [(0, -.045, .13), (.03, -.1, .135), (.05, -.13, .13)], .009, "cord")
    pipe(r, [(0, -.045, .13), (-.03, -.1, .135), (-.04, -.14, .13)], .009, "cord")
    ball(r, .022, (0, -.045, .132), "cord")
    return r


@item()
def rush_soda():
    r = root()
    lathe(r, [(.075, 0), (.105, .03), (.105, .31), (.085, .345)], (0, 0, 0), "orange")
    cyl(r, .1065, .05, (0, .07, 0), "red")
    ring(r, .083, .008, (0, .346, 0), "silver")
    cyl(r, .08, .01, (0, .343, 0), "silver_d")
    plate(grp(r, (0, .352, .015), (-90, 0, 0)), rrect(.04, .07, .018), .006, (0, 0, 0), "silver", .001, holes=[disc(.01, cy=-.015)])
    bolt_sign(grp(r, (0, .19, 0), (0, 22, 0)), .2, (0, 0, .107), "white", .012)
    return r


def pouch(col, dark, w=.3, h=.36, d=.09):
    r = root()
    t = grp(r, rot=(0, 0, -6))
    box(t, (w, h * .82, d), (0, 0, 0), col, .04)
    for y, k in ((h * .46, 1), (-h * .46, -1)):
        box(t, (w * 1.02, h * .1, .02), (0, y, 0), dark, .006)
        for i in range(12):
            box(t, (.006, h * .09, .024), (-w * .46 + i * w * .0836, y, 0), col, .001)
    return r, t


@item()
def mre():
    r, t = pouch("olive", "olive_d")
    box(t, (.21, .15, .012), (0, .02, .045), "cream", .004)
    text(t, "MRE", .085, (0, .045, .053), "olive_d", bold=False)
    for y, w in ((-.01, .15), (-.032, .11)):
        box(t, (w, .009, .006), (0, y, .052), "ink", .001)
    return r


@item()
def salt():
    r, t = pouch("white", "blue", .26, .34, .1)
    box(t, (.265, .12, .102), (0, .01, 0), "blue", .012)
    text(t, "SALT", .085, (0, .01, .053), "white")
    return r


# ---------------------------------------------------------------- materials

@item()
def cloth():
    r = root()
    for i, (w, col) in enumerate(((.4, "cloth_d"), (.385, "cloth"), (.39, "tan"), (.37, "cloth"))):
        y = .035 + .066 * i
        box(r, (w, .062, .3), (.004 * (i % 2), y, 0), col, .028)
        box(r, (w * .97, .008, .302), (.004, y, .002), "cloth_d" if col != "cloth_d" else "tan_d", .002)
    pipe(r, [(0, .0, .155), (0, .28, .153), (0, .283, -.15)], .012, "leather", soft=False)
    pipe(r, [(-.2, .02, 0), (-.196, .278, 0), (.196, .278, 0), (.2, .02, 0)], .012, "leather", soft=False)
    ball(r, .024, (0, .288, 0), "leather")
    for k in (-1, 1):
        pipe(r, [(0, .29, 0), (k * .05, .33, .02), (k * .09, .31, .05), (k * .02, .292, .02)], .009, "leather")
    return r


def board(r, w, h, chips):
    plate(r, rrect(w, h, .015), .022, (0, 0, 0), "pcb", .003, holes=[disc(.012, 16, sx * (w / 2 - .028), sy * (h / 2 - .028)) for sx in (-1, 1) for sy in (-1, 1)])
    for i in range(9):
        box(r, (.014, .045, .004), (-w * .3 + i * .024, -h / 2 + .026, .012), "gold", .001)
    for x, y, cw, ch, col in chips:
        for k in (-1, 1):
            for j in range(int(cw / .02)):
                box(r, (.007, .012, .008), (x - cw / 2 + .012 + j * .02, y + k * (ch / 2 + .005), .014), "silver", .001)
        box(r, (cw, ch, .03), (x, y, .022), col, .004)
        cyl(r, .006, .004, (x - cw / 2 + .015, y + ch / 2 - .015, .038), "silver_d", rot=FWD)


def trace(r, pts):
    pipe(r, [(x, y, .0115) for x, y in pts], .0035, "gold_l", soft=False)


@item()
def electronics():
    r = root()
    t = grp(r, rot=(-28, 0, -14))
    board(t, .4, .3, [(.02, .02, .12, .12, "chip")])
    for i, (x, y) in enumerate(((-.13, .08), (-.13, .02), (.14, .09))):
        cyl(t, .022, .055, (x, y, .038), ("blue", "blue", "orange")[i], rot=FWD)
        cyl(t, .018, .058, (x, y, .038), "silver", rot=FWD)
    for y in (-.02, -.055):
        cyl(t, .012, .05, (.14, y, .022), "cream", rot=SIDE)
        cyl(t, .0125, .008, (.14, y, .022), "red", rot=SIDE)
    ball(t, (.014, .014, .02), (.1, -.09, .02), "alarm")
    trace(t, [(-.16, -.05), (-.1, -.05), (-.07, -.02), (-.05, -.02)])
    trace(t, [(-.05, .06), (-.09, .1), (-.09, .13), (.06, .13)])
    trace(t, [(.09, .04), (.12, .04), (.15, .05)])
    return r


@item()
def circuit_board():
    r = root()
    t = grp(r, rot=(-28, 0, -14))
    board(t, .42, .3, [(-.09, .06, .12, .07, "chip"), (.09, .06, .12, .07, "chip"), (-.09, -.05, .07, .07, "chip")])
    for x in (.03, .06, .09, .12, .15):
        box(t, (.014, .07, .022), (x, -.045, .02), "blue_d", .003)
    trace(t, [(-.18, .11), (.18, .11)])
    trace(t, [(-.18, -.01), (-.02, -.01), (.01, .02), (.18, .02)])
    trace(t, [(-.04, -.07), (0, -.09), (.17, -.09)])
    return r


@item()
def metal():
    r = root()

    def ingot(x, y, a=0):
        t = grp(r, (x, y, 0), (0, a, 0))
        box(t, (.2, .09, .36), (0, .045, 0), "silver_d", .012, taper=.78)
        box(t, (.1, .006, .22), (0, .091, 0), "steel", .003)
    ingot(-.105, 0)
    ingot(.105, 0)
    ingot(0, .092, 0)
    r.rotation_euler = (0, 0, math.radians(-38))
    return r


@item()
def scrap():
    r = root()
    plate(r, [(-.2, -.02), (-.05, -.05), (.08, .0), (.16, .16), (.02, .26), (-.06, .2), (-.19, .22)], .02, (-.04, .06, -.08), "rust_l", .004, (-12, 0, 12))
    gearwheel(r, .13, 10, .05, (.1, .11, .02), "steel", .32, (0, 0, 8))
    t = grp(r, (-.1, .06, .08), (0, 0, 58))
    cyl(t, .026, .2, (0, 0, 0), "steel_d")
    cyl(t, .05, .035, (0, .11, 0), "steel_d", n=6)
    for i in range(6):
        ring(t, .026, .005, (0, -.09 + i * .02, 0), "steel")
    pipe(r, [(-.2, .02, .02), (-.1, .0, .12), (.08, .0, .14), (.22, .03, .1)], .022, "copper")
    plate(r, disc(.05, 6), .035, (.16, .035, .15), "rust", .005, (-60, 0, 0), [disc(.024)])
    return r


# ---------------------------------------------------------------- ammunition

def round_(r, at, rad, h, tip, rifle, rot=None):
    t = grp(r, at, rot or (0, 0, 0))
    if rifle:
        lathe(t, [(rad * .95, 0), (rad, .008), (rad * .8, .014), (rad * .8, .02), (rad, .026), (rad, h * .6), (rad * .62, h * .7), (rad * .62, h * .76)], (0, 0, 0), "brass")
        lathe(t, [(rad * .56, h * .74), (rad * .56, h * .8), (rad * .42, h * .92), (rad * .1, h * 1.02)], (0, 0, 0), tip)
    else:
        lathe(t, [(rad * .95, 0), (rad, .008), (rad * .82, .014), (rad * .82, .02), (rad, .026), (rad, h * .66)], (0, 0, 0), "brass")
        lathe(t, [(rad * .92, h * .64), (rad * .92, h * .74), (rad * .75, h * .9), (rad * .35, h)], (0, 0, 0), tip)


def ammo(rifle, box_col, band, tip, label):
    r = root()
    w, d, h = .36, .24, .17
    box(r, (w, h, d), (0, h / 2, 0), box_col, .01)
    box(r, (w * .94, .02, d * .9), (0, h - .006, 0), "black", .003)
    box(r, (w * 1.006, .05, d * 1.008), (0, .045, 0), band, .004)
    rad, hh = (.026, .2) if rifle else (.031, .13)
    nx, nz = (6, 4) if rifle else (5, 3)
    for i in range(nx):
        for k in range(nz):
            round_(r, (-w * .39 + i * w * .78 / (nx - 1), h - (.09 if rifle else .05), -d * .34 + k * d * .68 / (nz - 1)), rad, hh, tip, rifle)
    text(grp(r, (0, .112, d / 2 + .002)), label, .075, (0, 0, 0), "white" if box_col != "tan" else "ink")
    t = grp(r, (.27, .034, .1), (0, 40, -90))
    round_(t, (0, -.1, 0), rad * 1.15, hh * 1.15, tip, rifle)
    return r


for _id, _a in {"ammo_pistol": (False, "tan", "tan_d", "copper", "9 mm"), "ammo_pistol_ap": (False, "green_d", "lime", "black", "AP"), "ammo_pistol_hp": (False, "red_d", "orange", "red", "HP"),
                "ammo_rifle": (True, "tan", "tan_d", "copper", "5.56"), "ammo_rifle_ap": (True, "green_d", "lime", "black", "AP"), "ammo_rifle_hp": (True, "red_d", "orange", "red", "HP")}.items():
    item(_id)(lambda a=_a: ammo(*a))


def cell(bands, glow, cap, sign=None):
    r = root()
    cyl(r, .115, .34, (0, .19, 0), "dark")
    for y in (.02, .36):
        cyl(r, .124, .05, (0, y, 0), cap)
    cyl(r, .06, .035, (0, .4, 0), "steel_l")
    for i in range(bands):
        y = .19 + (i - (bands - 1) / 2) * .085
        cyl(r, .1185, .045, (0, y, 0), glow)
    for x, z, a in polar(4, .118, 20):
        box(r, (.022, .3, .02), (x, .19, z), "steel_d", .005, rot=(0, 90 - a, 0))
    return r


item("energy_cell")(lambda: cell(1, "volt", "steel"))
item("energy_cell_ap")(lambda: cell(2, "gas", "green"))
item("energy_cell_hp")(lambda: cell(3, "ember", "red"))


# ---------------------------------------------------------------- throwables

@item()
def frag_grenade():
    r = root()
    lathe(r, [(.05, 0), (.1, .03), (.135, .1), (.14, .16), (.125, .23), (.085, .285), (.05, .3)], (0, 0, 0), "olive")
    for y, q in ((.075, .126), (.125, .1395), (.175, .1395), (.225, .1275)):
        ring(r, q, .006, (0, y, 0), "olive_d")
    for i in range(10):
        a = 2 * math.pi * i / 10
        pipe(r, [(math.cos(a) * q, y, math.sin(a) * q) for q, y in ((.102, .03), (.136, .1), (.141, .16), (.126, .23), (.088, .283))], .006, "olive_d")
    cyl(r, .05, .06, (0, .32, 0), "steel")
    cyl(r, .034, .04, (0, .365, 0), "steel_d")
    pipe(r, [(-.03, .385, 0), (.05, .385, 0), (.12, .34, 0), (.165, .24, 0), (.17, .13, 0)], .016, "steel_l")
    ring(r, .055, .009, (-.1, .36, .03), "gold", "z")
    return r


@item()
def fire_bottle():
    r = root()
    t = grp(r, rot=(0, 0, 16))
    lathe(t, [(.08, 0), (.095, .012), (.095, .2), (.075, .25), (.036, .3), (.034, .38), (.042, .385), (.042, .4)], (0, 0, 0), "clear_g")
    lathe(t, [(.082, .01), (.086, .02), (.086, .16)], (0, 0, 0), "amber")
    cyl(t, .0965, .09, (0, .11, 0), "cream")
    text(grp(t, (0, .11, 0), (0, 22, 0)), "XX", .07, (0, 0, .097), "red_d")
    pipe(t, [(0, .3, 0), (0, .41, 0), (.03, .45, .01), (.07, .44, .02), (.1, .39, .03)], .026, "cloth")
    f = grp(t, (.02, .47, .02), (0, 0, -16))
    lathe(f, [(.03, -.04), (.062, .0), (.06, .04), (.036, .1), (.004, .19)], (0, 0, 0), "ember")
    lathe(f, [(.02, -.02), (.036, .01), (.03, .05), (.003, .115)], (.012, 0, .035), "flame")
    return r
