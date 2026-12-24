"""Helmets, vests, jackets, boots, backpacks. Colors of the finds are those of the character (E.wear in tools/economy)."""
import math

from . import item
from .base import (FWD, SIDE, ball, box, chaikin, cross, cyl, disc, dome, grp, lathe, mirror, patch, pipe, plate, ring, rivet, root, rrect, shade, stitch, text, tube)

# ---------------------------------------------------------------- vests

VEST = [(0, .37), (.05, .375), (.085, .42), (.09, .52), (.175, .52), (.185, .40), (.215, .33), (.255, .30), (.255, .03), (.235, 0)]
BACK = [(0, .45), (.05, .455), (.085, .48), (.09, .53), (.175, .53), (.185, .40), (.215, .33), (.25, .30), (.25, .03), (.23, 0)]


def vest(col, inner="black", front=VEST, d=.1):
    r = root()
    plate(r, chaikin(mirror(BACK)), d, (0, 0, -.075), inner if inner != "same" else shade(col, .75), .035)
    plate(r, chaikin(mirror(front)), d, (0, 0, .045), col, .035)
    for s in (-1, 1):
        box(r, (.075, .03, .15), (s * .132, .525, -.015), shade(col, .8), .012)
        box(r, (.03, .14, .13), (s * .243, .12, -.015), shade(col, .7), .012)
    return r


def pouch(r, x, y, w, h, col, d=.05, flap=None, z=.1, snap="steel_l"):
    box(r, (w, h, d), (x, y, z + d / 2 - .012), col, .014)
    f = flap or shade(col, .8)
    box(r, (w * 1.05, h * .34, d * 1.06), (x, y + h * .36, z + d / 2 - .009), f, .012)
    if snap:
        rivet(r, (x, y + h * .28, z + d * 1.0), snap, .009)


@item()
def plate_carrier():
    k = "#6B7344"
    r = vest(k)
    box(r, (.3, .15, .03), (0, .28, .1), shade(k, .86), .012)
    for y in (.25, .28, .31):
        box(r, (.27, .012, .008), (0, y, .117), shade(k, .62), .002)
    for x in (-.15, 0, .15):
        pouch(r, x, .12, .125, .15, shade(k, 1.12), .06)
    return r


@item()
def assault_rig():
    k = "#3F454C"
    r = vest(k)
    box(r, (.3, .14, .03), (0, .3, .1), shade(k, .8), .012)
    box(r, (.13, .055, .012), (0, .31, .118), "gold", .004)
    for x in (-.155, -.052, .052, .155):
        pouch(r, x, .15, .092, .18, shade(k, 1.25), .06)
        box(r, (.05, .06, .03), (x, .255, .115), "steel_d", .008)
    pouch(r, 0, .035, .42, .06, shade(k, .95), .045, snap=None)
    box(r, (.06, .12, .045), (-.13, .42, .11), "black", .01)
    cyl(r, .008, .17, (-.145, .55, .11), "black")
    return r


@item()
def kevlar_vest():
    k = "#5F6A78"
    r = vest(k, "dark")
    box(r, (.28, .085, .014), (0, .3, .096), "dark", .006)
    text(r, "POLICE", .068, (0, .3, .105), "white")
    for y in (.06, .14):
        box(r, (.5, .045, .012), (0, y, .094), shade(k, .72), .005)
    box(r, (.12, .055, .018), (.14, .14, .102), shade(k, 1.25), .006)
    box(r, (.12, .055, .018), (-.14, .06, .102), shade(k, 1.25), .006)
    return r


@item()
def medic_vest():
    k = "#E4E1D6"
    r = vest(k, "#8E8C84")
    cross(r, .13, (0, .29, .1), "red", .018)
    for x in (-.145, .145):
        pouch(r, x, .12, .15, .15, "#D2CEC0", .055, "red", snap="white")
    box(r, (.09, .1, .04), (0, .1, .11), "#D2CEC0", .012)
    for x in (-.02, .02):
        cyl(r, .014, .07, (x, .17, .115), "sky")
        cyl(r, .015, .018, (x, .21, .115), "blue")
    return r


@item()
def scrap_vest():
    r = vest("#5E4632", "leather_d")
    for pts, z, col in (([(-.19, .2), (.0, .17), (.02, .35), (-.17, .36)], .11, "rust"), ([(.0, .18), (.2, .21), (.19, .33), (.02, .355)], .104, "steel_d"),
                        ([(-.22, .03), (-.02, .02), (.0, .19), (-.21, .2)], .104, "steel"), ([(-.03, .025), (.22, .03), (.21, .2), (-.01, .185)], .113, "rust_l")):
        plate(r, pts, .022, (0, 0, z), col, .005)
        cx, cy = sum(p[0] for p in pts) / 4, sum(p[1] for p in pts) / 4
        for x, y in pts:
            rivet(r, (x + (cx - x) * .2, y + (cy - y) * .2, z + .013), "steel_l", .011)
    for s in (-1, 1):
        box(r, (.085, .11, .03), (s * .132, .45, .1), "rubber", .008)
        rivet(r, (s * .132, .43, .118), "brass", .012)
    return r


def spike(r, at, rot, h=.1, rad=.025, col="silver_d"):
    t = grp(r, at, rot)
    cyl(t, rad, h, (0, h / 2, 0), col, r2=.002)


def skull(r, at, s, col="bone"):
    t = grp(r, at)
    ball(t, (.5 * s, .46 * s, .2 * s), (0, .12 * s, 0), col)
    box(t, (.52 * s, .36 * s, .26 * s), (0, -.3 * s, 0), col, .07 * s)
    for k in (-1, 1):
        ball(t, (.15 * s, .16 * s, .08 * s), (k * .2 * s, .02 * s, .17 * s), "black")
        box(t, (.03 * s, .2 * s, .05 * s), (k * .08 * s, -.4 * s, .13 * s), "black", .005 * s)
    plate(t, [(-.06 * s, -.2 * s), (.06 * s, -.2 * s), (0, -.06 * s)], .06 * s, (0, 0, .18 * s), "black", .002 * s)


@item()
def warlord_plate():
    r = vest("#4A3B33", "black", d=.12)
    plate(r, chaikin(mirror([(0, .345), (.09, .37), (.2, .32), (.215, .2), (.12, .13), (0, .12)])), .05, (0, 0, .12), "rust", .016)
    for i, y in enumerate((.095, .045, -.005)):
        plate(r, chaikin(mirror([(0, y + .04), (.2 - .012 * i, y + .05), (.2 - .012 * i, y - .005), (0, y - .02)]), 1), .045, (0, 0, .11), "steel_d" if i % 2 == 0 else "rust", .01)
    skull(r, (0, .25, .155), .15)
    for s in (-1, 1):
        ball(r, (.115, .09, .13), (s * .245, .47, 0), "rust", (0, 0, -s * 28))
        patch(r, (.117, .092, .132), (s * .245, .47, 0), "steel_d", (-180, 180), (-6, 10), .006, (0, 0, -s * 28))
        for a, z in ((10, .03), (38, .02), (66, .0)):
            spike(r, (s * (.245 + .1 * math.sin(math.radians(a))), .47 + .085 * math.cos(math.radians(a)), z), (0, 0, -s * a), .085, .022)
        rivet(r, (s * .17, .3, .147), "brass", .013)
    return r


@item()
def juggernaut_suit():
    k = "#8A6734"
    r = vest(shade(k, .55), "black", d=.14)
    plate(r, chaikin(mirror([(0, .37), (.09, .4), (.225, .35), (.235, .2), (.0, .17)])), .07, (0, 0, .13), k, .024)
    for i in range(3):
        y = .13 - i * .062
        plate(r, chaikin(mirror([(0, y + .035), (.215 - .01 * i, y + .045), (.215 - .01 * i, y - .012), (0, y - .025)]), 1), .06, (0, 0, .125), shade(k, .92 - .1 * i), .014)
    for s in (-1, 1):
        t = grp(r, (s * .275, .44, .0), (0, 0, -s * 22))
        ball(t, (.14, .11, .15), (0, 0, 0), k)
        patch(t, (.145, .115, .155), (0, 0, 0), "red_d", (-180, 180), (-12, 4), .012)
        patch(t, (.13, .1, .14), (s * .015, -.07, 0), shade(k, .75), (-180, 180), (-28, 6), .012)
        for a in (-40, 0, 40):
            rivet(t, (.15 * math.sin(math.radians(a)), -.012, .16 * math.cos(math.radians(a))), "steel_l", .013)
        rivet(r, (s * .175, .3, .167), "steel_l", .015)
        rivet(r, (s * .175, .22, .167), "steel_l", .015)
    lathe(r, [(.13, 0), (.15, .02), (.145, .1), (.125, .105), (.12, .03)], (0, .46, -.02), shade(k, .8), (-8, 0, 0))
    box(r, (.022, .16, .02), (0, .28, .17), "red_d", .006)
    return r


# ---------------------------------------------------------------- jackets

def jacket(col, length=.0, hood=False, quilt=False, collar=None, zipper="silver", cuff=None):
    r = root()
    lo = -length
    body = [(0, .45), (.07, .46), (.16, .44), (.215, .36), (.205, .2), (.215, lo + .02), (.2, lo), (0, lo - .005)]
    plate(r, chaikin(mirror(body)), .2, (0, 0, 0), col, .07)
    dark = shade(col, .72)
    for s in (-1, 1):
        a, b, e = (s * .165, .39, 0), (s * .27, .24, .015), (s * .3, .05, .04)
        tube(r, [a, b, e], [.085, .072, .06], col, 1.0)
        ball(r, .085, a, col)
        tube(r, [(e[0] - s * .004, e[1] + .015, e[2] - .002), (e[0] + s * .006, e[1] - .045, e[2] + .008)], [.064, .062], cuff or dark)
        if quilt:
            for q in (.3, .55, .8):
                p = [a[i] + (b[i] - a[i]) * min(1, q * 1.6) + (e[i] - b[i]) * max(0, q * 1.6 - 1) / .6 for i in range(3)] if q * 1.6 > 1 else [a[i] + (b[i] - a[i]) * q * 1.6 for i in range(3)]
                ring(r, .083 - .022 * q, .005, tuple(p), dark, rot=(0, 0, s * (34 if q < .6 else 12)))
    if quilt:
        for y in (.09, .17, .25, .33):
            for s in (-1, 1):
                stitch(r, [(s * .02, y, .101), (s * .13, y, .101), (s * .165, y, .094)], dark, .005)
    box(r, (.022, .42 + length, .012), (0, .205 - length / 2, .1), zipper, .004)
    if hood:
        patch(r, (.13, .12, .13), (0, .46, -.02), shade(col, .85), (50, 310), (-30, 62), .025)
        ball(r, (.1, .05, .085), (0, .46, -.01), "black")
        for s in (-1, 1):
            pipe(r, [(s * .045, .43, .09), (s * .05, .36, .11), (s * .045, .3, .108)], .006, "white")
            ball(r, .011, (s * .045, .295, .108), "white")
    else:
        ball(r, (.085, .035, .06), (0, .455, .0), "black")
        k = collar or dark
        for s in (-1, 1):
            plate(r, chaikin([(s * .008, .36), (s * .1, .41), (s * .1, .49), (s * .055, .5)], 1), .03, (0, 0, .088), k, .01, (-8, 0, 0))
        patch(r, (.1, .1, .085), (0, .45, -.01), k, (70, 290), (-10, 40), .02)
    return r


@item()
def padded_jacket():
    r = jacket("#9A6539", quilt=True, collar="#D8C39A", cuff="#6B4424", zipper="brass")
    for s in (-1, 1):
        box(r, (.1, .018, .014), (s * .1, .05, .1), "#5D3A1E", .005, (0, 0, s * 14))
    return r


@item()
def windbreaker():
    r = jacket("#2F8C86", hood=True, zipper="white")
    box(r, (.44, .012, .206), (0, .0, 0), "#1F5F5B", .004)
    for s in (-1, 1):
        plate(r, [(s * .03, .235), (s * .19, .31), (s * .19, .275), (s * .03, .2)], .014, (0, 0, .096), "white", .003)
        box(r, (.014, .09, .014), (s * .12, .09, .1), "#1F5F5B", .004, (0, 0, -s * 20))
    return r


@item()
def scav_coat():
    k = "#8C7A52"
    r = jacket(k, length=.2, collar=shade(k, .7), zipper=shade(k, .6), cuff=shade(k, .65))
    box(r, (.43, .045, .212), (0, .13, 0), "leather_d", .012)
    box(r, (.06, .06, .02), (0, .13, .108), "brass", .008)
    for s in (-1, 1):
        pouch(r, s * .11, -.02, .13, .13, shade(k, .9), .03, z=.09, snap="brass")
        pouch(r, s * .105, .28, .1, .08, shade(k, .9), .025, z=.09, snap="brass")
    for y in (.22, .36):
        rivet(r, (.022, y, .108), "brass", .011)
    plate(r, [(-.05, -.05), (.04, -.055), (.05, .035), (-.04, .045)], .012, (.13, -.13, .1), "#6E7A4A", .003, (0, 0, 12))
    return r


@item()
def ghillie_poncho():
    r = root()
    lathe(r, [(.27, 0), (.25, .12), (.18, .28), (.11, .36), (.09, .38)], (0, 0, 0), "#46532A")
    patch(r, (.13, .12, .13), (0, .4, -.01), "#55622F", (55, 305), (-40, 90), .02)
    ball(r, (.1, .07, .09), (0, .4, 0), "black")
    cols = ("#5E6E34", "#7A8A42", "#4B5A2A", "#8B8550", "#66763A")
    n = 0
    for row, (y, rad, tilt, cnt) in enumerate(((.05, .262, 10, 19), (.125, .25, 20, 18), (.2, .22, 30, 16), (.27, .185, 38, 13), (.335, .14, 48, 10))):
        for i in range(cnt):
            a = 360 * (i + .5 * (row % 2)) / cnt
            n += 1
            ln = .115 + .035 * ((n * 7) % 5) / 4
            t = grp(grp(r, (0, y, 0), (0, a, 0)), (0, 0, rad), (-tilt, 0, ((n * 13) % 7 - 3) * 5))
            plate(t, chaikin([(-.022, .03), (.022, .03), (.034, -.04), (.004, -ln), (-.03, -.045)], 1), .012, (0, 0, .008), cols[(n * 3 + row) % 5], .003)
    return r


# ---------------------------------------------------------------- helmets

def inside(r, radii, y=-.02):
    ball(r, tuple(q * .9 for q in radii), (0, y, 0), "black")


@item()
def work_helmet():
    r = root()
    ball(r, (.235, .016, .275), (0, .0, .025), "yellow")
    dome(r, (.2, .19, .23), (0, 0, 0), "yellow", 0)
    patch(r, (.2, .19, .23), (0, 0, 0), "yellow", (-.03, .03), (8, 172), .02, over=True)
    for x in (-.085, .085):
        patch(r, (.2, .19, .23), (0, 0, 0), "yellow", (x - .013, x + .013), (22, 158), .012, over=True)
    patch(r, (.2, .19, .23), (0, 0, 0), "black", (-180, 180), (3, 9), .003)
    box(r, (.07, .055, .03), (0, .075, .225), "dark", .01)
    cyl(r, .022, .02, (0, .075, .242), "lamp", rot=FWD)
    return r


@item()
def raider_helmet():
    r = root()
    R = (.2, .21, .23)
    dome(r, R, (0, 0, 0), "dark", -.13)
    patch(r, R, (0, 0, 0), "black", (-62, 62), (-42, 14), .004)
    patch(r, R, (0, 0, 0), "red", (-.04, .04), (18, 170), .008, over=True)
    for x in (-.052, .052):
        patch(r, R, (0, 0, 0), "white", (x - .006, x + .006), (18, 170), .008, over=True)
    patch(r, (.21, .22, .245), (0, .03, .004), "clear", (-64, 64), (-18, 16), .006, (-22, 0, 0))
    patch(r, R, (0, 0, 0), "steel_d", (-66, 66), (14, 20), .016)
    for s in (-1, 1):
        cyl(r, .035, .025, (s * .197, .035, .03), "steel", rot=SIDE)
        patch(r, R, (0, 0, 0), "leather", (s * 62, s * 100), (-52, -8), .016)
    pipe(r, [(.15, -.11, .1), (.09, -.21, .1), (0, -.235, .1), (-.09, -.21, .1), (-.15, -.11, .1)], .012, "leather_d")
    box(r, (.045, .035, .016), (.03, -.232, .108), "brass", .006)
    return r


@item()
def riot_helmet():
    r = root()
    R = (.2, .21, .23)
    dome(r, R, (0, 0, 0), "navy", -.12)
    patch(r, R, (0, 0, 0), "black", (-70, 70), (-40, 16), .004)
    patch(r, (.225, .24, .26), (0, -.005, 0), "clear", (-72, 72), (-46, 18), .007)
    patch(r, (.225, .24, .26), (0, -.005, 0), "steel_d", (-74, 74), (16, 23), .012)
    patch(r, (.225, .24, .26), (0, -.005, 0), "steel_d", (-72, 72), (-48, -45), .01)
    for s in (-1, 1):
        cyl(r, .042, .05, (s * .215, .06, .03), "steel", rot=SIDE)
        cyl(r, .02, .06, (s * .215, .06, .03), "steel_d", rot=SIDE)
    patch(r, (.205, .21, .235), (0, -.03, -.01), "navy", (95, 265), (-62, -20), .02)
    patch(r, R, (0, 0, 0), "sky", (-.02, .02), (30, 165), .006, over=True)
    return r


@item()
def biker_helmet():
    r = root()
    R = (.2, .215, .235)
    ball(r, R, (0, 0, 0), "#B8382E")
    patch(r, R, (0, -.01, .0), "#B8382E", (-75, 75), (-58, -14), .03)
    patch(r, R, (0, 0, 0), "black", (-72, 72), (-16, 20), .012)
    patch(r, R, (0, 0, 0), "steel", (-46, -14), (4, 9), .016)
    patch(r, R, (0, 0, 0), "white", (-.03, .03), (26, 168), .006, over=True)
    for i in (-1, 0, 1):
        box(r, (.012, .045, .012), (i * .03, -.12, .245), "black", .004, (18, 0, 0))
    patch(r, (.2, .2, .23), (0, 0, 0), "dark", (-180, 180), (-66, -55), .014)
    return r


@item()
def scav_goggles():
    k = "#7B5B38"
    r = root()
    R = (.2, .205, .225)
    dome(r, R, (0, 0, 0), k, -.03)
    inside(r, (.19, .1, .21))
    for x in (-.0, ):
        patch(r, R, (0, 0, 0), shade(k, .75), (x - .012, x + .012), (12, 168), .008, over=True)
    for s in (-1, 1):
        patch(r, R, (0, 0, 0), k, (s * 55, s * 112), (-64, -4), .012)
        patch(r, R, (0, 0, 0), "cloth", (s * 56, s * 111), (-69, -60), .018)
        rivet(r, (s * .205, -.05, .03), "brass", .012)
    patch(r, R, (0, 0, 0), "leather_d", (-180, 180), (14, 28), .009)
    patch(r, R, (0, 0, 0), "cloth", (-54, 54), (-8, 2), .016)
    for s in (-1, 1):
        t = grp(r, (s * .078, .075, .2), (-14, s * 17, 0))
        cyl(t, .07, .05, (0, 0, .015), "leather_d", rot=FWD)
        cyl(t, .068, .03, (0, 0, .04), "brass", rot=FWD)
        cyl(t, .053, .035, (0, 0, .042), "lens", rot=FWD)
        box(t, (.014, .05, .004), (.016, .008, .061), "lens_l", .002, (0, 0, -35))
    box(r, (.04, .022, .025), (0, .085, .235), "brass_d", .006)
    return r


@item()
def gas_mask():
    k = "#5F6E48"
    r = root()
    ball(r, (.17, .22, .16), (0, 0, 0), k)
    patch(r, (.17, .22, .16), (0, 0, 0), "rubber", (-180, 180), (-4, 8), .01)
    patch(r, (.17, .22, .16), (0, 0, 0), "rubber", (-.02, .02), (40, 170), .01, over=True)
    for s in (-1, 1):
        t = grp(r, (s * .078, .035, .125), (-4, s * 20, 0))
        cyl(t, .068, .05, (0, 0, .005), "black", rot=FWD)
        cyl(t, .055, .055, (0, 0, .007), "lens", rot=FWD)
        ring(t, .06, .008, (0, 0, .034), "steel", "z")
        box(t, (.014, .046, .004), (.016, .006, .036), "lens_l", .002, (0, 0, -35))
    cyl(r, .062, .07, (0, -.095, .155), "rubber", rot=FWD)
    cyl(r, .045, .08, (0, -.095, .16), "steel", rot=FWD)
    for a in (0, 60, 120):
        box(r, (.07, .008, .01), (0, -.095, .2), "black", .002, (0, 0, a))
    for s in (-1, 1):
        t = grp(r, (s * .1, -.13, .1), (22, s * 52, 0))
        cyl(t, .062, .08, (0, 0, .05), "#7B8A5E", rot=FWD)
        cyl(t, .066, .02, (0, 0, .085), "steel_d", rot=FWD)
        cyl(t, .046, .02, (0, 0, .09), "black", rot=FWD)
    return r


@item()
def night_ops_helmet():
    k = "#47523F"
    r = root()
    R = (.2, .2, .23)
    dome(r, R, (0, 0, 0), k, -.035)
    inside(r, (.19, .1, .21))
    patch(r, R, (0, 0, 0), shade(k, .7), (-180, 180), (-12, -5), .008)
    for s in (-1, 1):
        patch(r, R, (0, 0, 0), k, (s * 65, s * 120), (-48, -6), .012)
        patch(r, R, (0, 0, 0), "black", (s * 62, s * 118), (2, 14), .016)
        pipe(r, [(s * .17, -.12, .07), (s * .1, -.21, .1), (0, -.225, .11)], .011, "black")
    for x, z, a in ((-.1, 38, 0), (.09, 58, 0)):
        patch(r, R, (0, 0, 0), shade(k, 1.3), (x - .035, x + .035), (z, z + 26), .006, over=True)
    box(r, (.08, .09, .035), (0, .1, .215), "black", .01, (-24, 0, 0))
    box(r, (.03, .035, .09), (0, .075, .265), "steel_d", .008)
    for s in (-1, 1):
        t = grp(r, (s * .05, .03, .27))
        cyl(t, .036, .12, (0, 0, .02), "dark", rot=FWD)
        cyl(t, .043, .035, (0, 0, .075), "black", rot=FWD)
        cyl(t, .032, .02, (0, 0, .087), "nv", rot=FWD)
    return r


@item()
def juggernaut_helm():
    k = "#8A6734"
    r = root()
    lathe(r, [(.17, -.21), (.205, -.19), (.21, .02), (.195, .1), (.14, .18), (.06, .215), (.01, .22)], (0, 0, 0), k)
    for y, q in ((-.17, .207), (.05, .208)):
        lathe(r, [(q, -.022), (q + .014, -.016), (q + .014, .016), (q, .022)], (0, y, 0), shade(k, .65))
        for i in range(16):
            a = 2 * math.pi * (i + .5) / 16
            ball(r, .012, (math.sin(a) * (q + .013), y, math.cos(a) * (q + .013)), "steel_l")
    patch(r, (.21, 1.0, .21), (0, -.005, 0), "black", (-58, 58), (-1.8, 1.2), .006)
    patch(r, (.21, 1.0, .21), (0, -.005, 0), shade(k, .8), (-64, 64), (1.2, 2.4), .02)
    box(r, (.045, .2, .03), (0, -.06, .215), shade(k, .75), .01)
    for s in (-1, 1):
        for i in range(3):
            for j in range(2):
                a = math.radians(s * (17 + 13 * i))
                ball(r, .011, (math.sin(a) * .21, -.085 - .038 * j, math.cos(a) * .21), "black")
    box(r, (.035, .05, .28), (0, .2, 0), "red_d", .014)
    return r


# ---------------------------------------------------------------- boots (toe to the left of the picture = +x)

def pair(build, gap=.2, shift=.1):
    r = root()
    build(grp(r, (-shift, .0, -gap)))
    build(grp(r, (shift * .5, 0, .06), (0, 6, 0)))
    return r


def boot(t, col, sole, h=.36, cap=None, laces="cream", cuff=None, w=.15, sole_h=.035, strap=None):
    up = [(-.115, .02), (-.12, .16), (-.105, h), (.055, h + .005), (.06, .2), (.12, .15), (.205, .125), (.235, .08), (.23, .02)]
    plate(t, chaikin(up), w, (0, 0, 0), col, .052)
    so = [(-.112, 0), (-.112, .045), (.245, .045), (.25, .01), (.235, 0)]
    plate(t, chaikin(so, 1), w - .025, (0, 0, 0), sole, .014)
    box(t, (.1, sole_h, w - .03), (-.058, -.01, 0), sole, .01)
    if cap:
        plate(t, chaikin([(.14, .035), (.15, .14), (.21, .13), (.245, .085), (.24, .035)]), w + .012, (0, 0, 0), cap, .05)
    ball(t, (.075, .02, w * .34), (-.025, h - .002, 0), "black")
    if cuff:
        plate(t, chaikin([(-.115, h - .045), (-.115, h + .012), (.065, h + .012), (.068, h - .045)], 1), w + .02, (0, 0, 0), cuff, .03)
    if laces:
        for i in range(4):
            y = .19 + i * (h - .24) / 3.2
            x = .075 - (.012 * i if i else -.015)
            tube(t, [(x, y, -.045), (x + .012, y + .004, 0), (x, y, .045)], [.008, .008, .008], laces)
            tube(t, [(x, y, .045), (x - .035, y + .012, .072)], [.008, .008], laces)
    if strap:
        for y in strap:
            plate(t, [(-.122, y), (-.12, y + .035), (.066, y + .035), (.07, y)], w + .012, (0, 0, 0), "black", .006)
            box(t, (.035, .045, .014), (-.02, y + .018, w / 2 + .008), "steel_l", .005)


@item()
def trail_boots():
    return pair(lambda t: (boot(t, "#8B5A33", "rubber", .32, cuff="#C7A878", laces="#E0C68C"), box(t, (.03, .13, .154), (-.105, .14, 0), "#6B4326", .012)))


@item()
def runner_boots():
    return pair(lambda t: (boot(t, "#B98F5B", "#3C3430", .27, cap="#8A6438", laces="orange"), plate(t, chaikin([(-.09, .06), (-.09, .12), (.05, .13), (.13, .06)], 1), .156, (0, 0, 0), "#8A6438", .01)))


@item()
def heavy_boots():
    return pair(lambda t: boot(t, "#34383D", "black", .37, cap="silver_d", laces="grey", cuff="#22252A", strap=(.24,), w=.16))


@item()
def juggernaut_boots():
    k = "#8A6734"

    def b(t):
        boot(t, shade(k, .55), "black", .36, cap=k, laces=None, w=.17)
        plate(t, chaikin([(.0, .17), (.0, .37), (.085, .38), (.1, .2), (.135, .16)], 1), .15, (0, 0, 0), k, .03)
        for y in (.2, .29):
            box(t, (.19, .035, .186), (-.025, y, 0), "black", .01)
            box(t, (.04, .046, .014), (-.045, y, .095), "steel_l", .005)
        for x, y in ((.17, .07), (.215, .06)):
            rivet(t, (x, y, .092), "steel_l", .011)
        box(t, (.012, .13, .03), (.1, .3, 0), "red_d", .005, (0, 0, 4))
    return pair(b)


@item()
def exo_greaves():
    k = "#D69A30"

    def b(t):
        boot(t, "#3B4046", "black", .38, cap=k, laces=None, w=.15)
        plate(t, chaikin([(.01, .17), (.0, .4), (.085, .42), (.1, .21), (.13, .17)], 1), .13, (0, 0, 0), k, .025)
        cyl(t, .042, .03, (-.02, .1, .08), "steel", rot=FWD)
        cyl(t, .02, .04, (-.02, .1, .08), k, rot=FWD)
        tube(t, [(-.03, .12, .085), (-.05, .3, .085)], [.018, .018], "steel_d")
        tube(t, [(-.045, .25, .085), (-.055, .4, .085)], [.01, .01], "silver")
        cyl(t, .038, .03, (-.055, .4, .08), k, rot=FWD)
        box(t, (.012, .12, .05), (.092, .3, 0), "volt", .004, (0, 0, 4))
    return pair(b)


def shoe(t, col, sole, toe=None, stripe=None, laces="white", h=.17, w=.145):
    up = [(-.17, .03), (-.18, .12), (-.165, h), (-.12, h - .008), (-.05, h - .03), (.02, h - .012), (.1, .115), (.19, .09), (.215, .05), (.21, .03)]
    plate(t, chaikin(up), w, (0, 0, 0), col, .045)
    plate(t, chaikin([(-.172, 0), (-.17, .05), (.225, .045), (.235, .015), (.21, 0)], 1), w - .022, (0, 0, 0), sole, .014)
    if toe:
        plate(t, chaikin([(.12, .04), (.125, .11), (.19, .098), (.225, .06), (.22, .035)]), w + .008, (0, 0, 0), toe, .045)
    ball(t, (.075, .02, w * .32), (-.09, h - .012, 0), "black")
    if stripe:
        plate(t, chaikin([(-.12, .055), (-.02, .06), (.09, .1), (.075, .11), (-.03, .085), (-.12, .08)], 1), w + .008, (0, 0, 0), stripe, .003)
    if laces:
        for i in range(4):
            x, y = .105 - .026 * i, .122 + .0115 * i
            tube(t, [(x, y - .008, -.042), (x + .004, y + .006, 0), (x, y - .008, .042)], [.008] * 3, laces)


@item()
def sneakers():
    return pair(lambda t: shoe(t, "#C2473C", "white", "white", "white"), .19, .08)


@item()
def silent_soles():
    return pair(lambda t: (shoe(t, "#57525F", "#B9A98A", None, None, None), box(t, (.05, .035, .152), (.02, .135, 0), "#3B3842", .012, (0, 0, -14)), box(t, (.05, .035, .152), (-.04, .145, 0), "#3B3842", .012, (0, 0, -6))), .19, .08)


# ---------------------------------------------------------------- backpacks

def pack(col, w=.36, h=.42, d=.2, lid=None, pocket=True, side=True, buckle="steel_l", straps=True):
    r = root()
    dk, lt = shade(col, .72), shade(col, 1.18)
    box(r, (w, h, d), (0, h / 2, 0), col, .055, taper=.94)
    k = lid or lt
    box(r, (w * 1.02, h * .2, d * 1.1), (0, h * .93, .006), k, .045)
    box(r, (w * .98, h * .16, .04), (0, h * .8, d / 2 + .012), k, .018)
    if pocket:
        box(r, (w * .68, h * .36, .08), (0, h * .27, d / 2 + .025), lt, .03)
        box(r, (w * .7, h * .12, .088), (0, h * .42, d / 2 + .026), dk, .022)
    if side:
        for s in (-1, 1):
            box(r, (.07, h * .42, d * .62), (s * (w / 2 + .02), h * .25, .01), lt, .028)
            box(r, (.074, h * .1, d * .66), (s * (w / 2 + .02), h * .43, .01), dk, .02)
    if straps:
        for s in (-1, 1):
            box(r, (.03, h * .32, .014), (s * w * .27, h * .66, d / 2 + .03), dk, .005)
            box(r, (.042, .034, .02), (s * w * .27, h * .6, d / 2 + .036), buckle, .006)
    pipe(r, [(-.045, h * 1.01, -.03), (-.04, h * 1.12, -.03), (.04, h * 1.12, -.03), (.045, h * 1.01, -.03)], .012, dk)
    return r


@item()
def pack_small():
    r = pack("#E08A33", .32, .36, .17, side=False, straps=False)
    pipe(r, [(-.15, .29, .108), (0, .275, .116), (.15, .29, .108)], .006, "cream")
    box(r, (.018, .045, .01), (.11, .26, .118), "cream", .004)
    return r


@item()
def pack_scout():
    return pack("#A98F5C", .36, .42, .19)


def bedroll(r, y, w, col, z=.02, rad=.065, band="leather_d"):
    cyl(r, rad, w, (0, y, z), col, rot=SIDE)
    for s in (-1, 1):
        cyl(r, rad + .006, .028, (s * w * .27, y, z), band, rot=SIDE)
        for q in (.7, .4):
            ring(r, rad * q, .004, (s * w / 2, y, z), band, "x")


@item()
def pack_big():
    r = pack("#5B7A46", .4, .48, .22)
    bedroll(r, .605, .46, "#B59C6C")
    return r


@item()
def tactical_pack():
    k = "#474C55"
    r = pack(k, .36, .44, .2, lid="#5B6A48", side=False)
    for y in (.09, .125, .16):
        box(r, (.22, .012, .01), (0, y, .17), "black", .002)
    for s in (-1, 1):
        for y in (.12, .2, .28):
            box(r, (.012, .02, .15), (s * .184, y, 0), "black", .003)
    box(r, (.11, .05, .012), (0, .36, .145), "#7B8A5E", .004)
    return r


@item()
def military_ruck():
    k = "#7D6B45"
    r = pack(k, .42, .52, .23, lid=shade(k, .9))
    bedroll(r, .655, .5, "#5E6E44")
    for s in (-1, 1):
        box(r, (.075, .15, .13), (s * .235, .38, .01), shade(k, 1.05), .026)
    return r


@item()
def mule_frame():
    k = "#8A4B2A"
    r = root()
    for s in (-1, 1):
        pipe(r, [(s * .23, -.03, -.13), (s * .23, .74, -.13)], .017, "steel_d", soft=False)
    for y in (.02, .37, .72):
        pipe(r, [(-.23, y, -.13), (.23, y, -.13)], .014, "steel", soft=False)
    pipe(r, [(-.23, -.02, -.13), (-.23, -.02, .13), (.23, -.02, .13), (.23, -.02, -.13)], .015, "steel_d", soft=False)
    box(r, (.4, .3, .22), (0, .15, 0), k, .05)
    box(r, (.28, .17, .07), (0, .11, .13), shade(k, 1.3), .028)
    box(r, (.29, .055, .078), (0, .185, .131), shade(k, .7), .02)
    box(r, (.38, .2, .21), (0, .405, 0), "#B59C6C", .04)
    for s in (-1, 1):
        box(r, (.035, .52, .235), (s * .125, .25, 0), "black", .01)
        box(r, (.05, .04, .02), (s * .125, .33, .122), "brass", .006)
    bedroll(r, .585, .5, "#5B7A46", .0, .08)
    return r


@item()
def sling_bag():
    k = "#7E5679"
    r = root()
    t = grp(r, rot=(0, 0, 24))
    box(t, (.42, .24, .13), (0, 0, 0), k, .055)
    box(t, (.28, .13, .05), (.02, -.035, .075), shade(k, 1.2), .022)
    pipe(t, [(-.13, .065, .072), (0, .07, .074), (.15, .065, .072)], .006, "silver")
    box(t, (.022, .042, .01), (-.1, .045, .08), "silver", .004)
    box(t, (.08, .05, .012), (.02, -.035, .103), shade(k, .65), .004)
    for s in (-1, 1):
        box(t, (.05, .08, .05), (s * .205, .06, 0), shade(k, .65), .014)
    tube(t, [(.21, .07, 0), (.24, .24, -.02), (.1, .37, -.04), (-.1, .37, -.04), (-.24, .24, -.02), (-.21, .07, 0)], [.03] * 6, shade(k, .55), .35)
    box(t, (.075, .055, .035), (.12, .362, -.03), "steel_l", .01, (0, 0, -22))
    return r
