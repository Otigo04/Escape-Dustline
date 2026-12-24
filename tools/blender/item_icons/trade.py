"""Barter goods, crafting parts and the scopes without a model. +x runs to the left of the picture."""
import math

from . import item
from .base import (FWD, SIDE, ball, bolt_sign, box, chaikin, cross, cyl, disc, dome, gearwheel, grp, lathe, mirror, patch, pipe, plate, polar, ring, rivet, root, rrect, shade, stitch, text, tube)

FRONT = 22      # labels on round things turn towards the camera


def face(r, y=0.0, z=0.0, x=0.0):
    return grp(r, (x, y, z), (0, FRONT, 0))


def bolt(r, at, rot, ln=.2, rad=.026, col="rust", thread="rust_l"):
    t = grp(r, at, rot)
    cyl(t, rad, ln, (0, 0, 0), col)
    cyl(t, rad * 2, rad * 1.4, (0, ln / 2 + rad * .6, 0), col, n=6)
    for i in range(int(ln / (rad * .8)) - 2):
        ring(t, rad, rad * .2, (0, -ln / 2 + rad * (.5 + i * .8), 0), thread)


def nut(r, at, rad=.05, col="rust_l", rot=(-70, 0, 0), h=.035):
    plate(r, disc(rad, 6), h, at, col, .005, rot, [disc(rad * .5)])


@item()
def rusty_bolts():
    r = root()
    bolt(r, (.05, .1, -.03), (0, 0, 52), .28, .032)
    bolt(r, (-.09, .06, .07), (0, 20, -64), .24, .03, "rust_l", "rust")
    nut(r, (.16, .02, .13), .062)
    nut(r, (-.02, .015, .19), .05, "rust")
    return r


@item()
def matchbox():
    r = root()
    t = grp(r, rot=(0, -12, 0))
    box(t, (.36, .1, .22), (-.05, .05, 0), "wood_l", .008)
    box(t, (.362, .06, .222), (-.05, .05, 0), "leather_d", .004)
    box(t, (.2, .003, .13), (-.05, .101, 0), "red", .001)
    plate(t, [(0, .045), (.03, 0), (.022, -.03), (-.022, -.03), (-.03, 0)], .004, (-.05, .104, 0), "flame", .001, (-90, 0, 0))
    box(t, (.34, .07, .2), (.12, .045, 0), "cream", .006)
    box(t, (.2, .01, .17), (.19, .078, 0), "leather_d", .002)
    for i in range(7):
        cyl(t, .008, .24, (.17, .088, -.07 + i * .0235), "wood_l", rot=SIDE)
        ball(t, (.018, .012, .012), (.285, .088, -.07 + i * .0235), "red")
    m = grp(r, (.05, .015, .22), (0, 14, 90))
    box(m, (.014, .28, .014), (0, 0, 0), "wood_l", .003)
    ball(m, (.017, .026, .017), (0, .145, 0), "red")
    return r


@item()
def candle():
    r = root()
    lathe(r, [(.13, 0), (.2, .012), (.225, .045), (.21, .045), (.19, .025), (.05, .022)], (0, 0, 0), "brass")
    pipe(r, [(-.2, .03, 0), (-.29, .06, 0), (-.29, .0, 0), (-.2, .015, 0)], .013, "brass")
    lathe(r, [(.09, .02), (.085, .2), (.08, .245), (.06, .24), (.02, .225)], (0, 0, 0), "cream")
    for a, y, l in ((10, .19, .1), (60, .2, .07), (-50, .185, .13), (120, .2, .08)):
        x, z = math.sin(math.radians(a)) * .084, math.cos(math.radians(a)) * .084
        tube(r, [(x * .9, .243, z * .9), (x, y, z), (x * 1.03, y - l, z * 1.03)], [.016, .018, .02], "cream")
    ball(r, (.12, .02, .12), (0, .03, 0), "cream")
    cyl(r, .006, .06, (0, .25, 0), "black")
    lathe(r, [(.012, 0), (.036, .03), (.034, .06), (.018, .1), (.003, .145)], (0, .262, 0), "ember")
    lathe(r, [(.006, 0), (.02, .025), (.018, .05), (.003, .09)], (.004, .266, .025), "flame")
    return r


@item()
def rubber_hose():
    r = root()
    pts = [(math.cos(a) * (.19 + .012 * math.sin(a * 3)), .035 + a / (2 * math.pi) * .06, math.sin(a) * .19) for a in (i * math.pi / 12 for i in range(0, 75))]
    pipe(r, pts, .034, "rubber", soft=False)
    e = pts[-1]
    tube(r, [e, (e[0] + .04, e[1] - .01, e[2] + .09), (e[0] + .15, .06, e[2] + .17)], [.034] * 3, "rubber")
    for p, a in (((e[0] + .16, .056, e[2] + .178), 60),):
        t = grp(r, p, (90, a, 0))
        cyl(t, .042, .05, (0, 0, 0), "brass")
        cyl(t, .034, .07, (0, .02, 0), "brass_d")
    return r


def sack(col, w=.34, h=.44, d=.16, top=None):
    r = root()
    lathe_h = h
    plate(r, chaikin(mirror([(0, h), (w * .42, h), (w * .44, h * .86), (w * .5, h * .6), (w * .52, h * .15), (w * .42, 0), (0, 0)])), d, (0, 0, 0), col, d * .4)
    box(r, (w * .86, h * .1, d * .5), (0, lathe_h * .97, 0), top or shade(col, .8), .012)
    return r


@item()
def fertilizer():
    r = sack("#C9A878", top="#8A6B42")
    plate(r, rrect(.25, .22, .02), .012, (0, .2, .08), "green", .003)
    for s in (-1, 1):
        plate(r, chaikin([(0, -.02), (s * .03, .045), (s * .085, .055), (s * .07, -.0)]), .01, (0, .21, .09), "lime", .002)
    pipe(r, [(0, .125, .092), (0, .2, .092)], .007, "lime")
    stitch(r, [(-.13, .426, .045), (.13, .426, .045)], "cream", .005)
    return r


@item()
def sugar():
    r = root()
    lathe(r, [(.12, 0), (.18, .03), (.19, .14), (.15, .26), (.07, .33), (.06, .345), (.09, .4), (.1, .42), (.02, .41)], (0, 0, 0), "cloth")
    for y in (.335, .35):
        ring(r, .066, .011, (0, y, 0), "leather")
    t = face(r, .15)
    text(t, "SUGAR", .085, (0, 0, .19), "leather_d")
    for x, z, k in ((.2, .1, 1), (.25, .04, .7), (.16, .17, .7)):
        box(r, (.055 * k, .055 * k, .055 * k), (x, .028 * k, z), "white", .006, (0, 30 * k, 0))
    return r


@item()
def cigarettes():
    r = root()
    t = grp(r, rot=(0, -8, 0))
    for i in range(3):
        h = (.42, .37, .4)[i]
        cyl(t, .019, .14, (-.05 + i * .05, h - .06, .0), "white")
        cyl(t, .0195, .05, (-.05 + i * .05, h + .01, .0), "leather_l")
    box(t, (.2, .3, .09), (0, .15, 0), "white", .01)
    box(t, (.203, .13, .093), (0, .235, 0), "red", .01)
    plate(t, [(-.1, .17), (.1, .17), (0, .11)], .095, (0, 0, 0), "red", .002)
    cyl(t, .03, .006, (0, .235, .047), "gold", rot=FWD)
    d = grp(t, (0, .3, -.05), (-55, 0, 0))
    box(d, (.2, .09, .09), (0, .045, 0), "red", .01)
    return r


@item()
def copper_wire():
    r = root()
    t = grp(r, rot=(20, 0, 10))
    for i, (q, y, a) in enumerate(((.18, 0, 0), (.185, .024, 3), (.176, .045, -3), (.187, .066, 2), (.18, .09, -4), (.172, .11, 3))):
        ring(t, q, .015, (0, y, 0), "copper" if i % 2 else "#D9824A", rot=(a, 0, -a))
    for a in (30, 150, 270):
        g = grp(t, (0, .055, 0), (0, a, 0))
        ring(g, .078, .011, (0, 0, .18), "copper_d", rot=(0, 0, 90))
    tube(t, [(.17, .1, .05), (.25, .07, .1), (.26, .0, .16)], [.013] * 3, "copper")
    return r


def cell_(r, x, z, col, band, rad=.055, h=.26):
    cyl(r, rad, h, (x, h / 2, z), col)
    cyl(r, rad * 1.02, h * .28, (x, h * .83, z), band)
    cyl(r, rad * .4, .025, (x, h + .01, z), "silver")


@item()
def battery_pack():
    r = root()
    for x in (-.115, 0, .115):
        for z in (-.058, .058):
            cell_(r, x, z, "dark", "copper")
    box(r, (.36, .06, .235), (0, .1, 0), "yellow", .012)
    bolt_sign(r, .085, (0, .1, .119), "black", .006)
    for x0, x1, z in ((-.115, 0, .058), (0, .115, -.058)):
        box(r, (x1 - x0 + .04, .008, .03), ((x0 + x1) / 2, .285, z), "silver", .002)
    pipe(r, [(.115, .285, .058), (.18, .33, .06), (.22, .24, .1)], .011, "red")
    pipe(r, [(-.115, .285, .058), (-.14, .34, .06), (-.2, .25, .1)], .011, "black")
    return r


@item()
def lighter_fluid():
    r = root()
    box(r, (.2, .32, .11), (0, .16, 0), "yellow", .02)
    box(r, (.203, .1, .113), (0, .2, 0), "red", .018)
    box(r, (.206, .018, .116), (0, .012, 0), "silver_d", .006)
    box(r, (.206, .018, .116), (0, .312, 0), "silver_d", .006)
    plate(r, chaikin([(0, .055), (.035, 0), (.026, -.035), (-.026, -.035), (-.035, 0)]), .008, (0, .2, .058), "white", .001)
    cyl(r, .03, .03, (0, .335, 0), "red")
    cyl(r, .018, .08, (0, .38, 0), "red", r2=.008)
    return r


@item()
def antiseptic():
    r = root()
    lathe(r, [(.085, 0), (.1, .012), (.1, .2), (.08, .24), (.04, .265), (.04, .285)], (0, 0, 0), "#8A4B1E")
    cyl(r, .102, .12, (0, .1, 0), "white")
    cross(face(r, .1), .08, (0, 0, .102), "red")
    cyl(r, .048, .05, (0, .305, 0), "black")
    ball(r, (.032, .05, .032), (0, .365, 0), "rubber")
    return r


@item()
def coffee_tin():
    r = root()
    cyl(r, .16, .26, (0, .13, 0), "red_d")
    for y in (.012, .25):
        ring(r, .16, .009, (0, y, 0), "gold")
    cyl(r, .162, .11, (0, .13, 0), "cream")
    b = face(r, .13)
    ball(b, (.034, .046, .014), (0, 0, .16), "leather_d", (0, 0, 25))
    tube(b, [(.012, .032, .175), (-.006, 0, .178), (-.012, -.032, .175)], [.004] * 3, "cream")
    cyl(r, .148, .01, (0, .25, 0), "#3C2416")
    for i in range(14):
        a, q = i * 2.4, .12 * math.sqrt((i + .5) / 14)
        ball(r, (.026, .015, .018), (math.cos(a) * q, .257, math.sin(a) * q), "leather_d", (0, 50 * i, 0))
    t = grp(r, (-.05, .25, -.15), (-62, 14, 0))
    cyl(t, .158, .022, (0, .02, .12), "red_d")
    for x, z in ((.2, .08), (.17, .16), (.24, .14)):
        ball(r, (.028, .015, .02), (x, .015, z), "leather_d", (0, x * 400, 0))
    return r


@item()
def spark_plug():
    r = root()
    t = grp(r, rot=(0, 0, 38))
    cyl(t, .022, .04, (0, .3, 0), "silver")
    lathe(t, [(.045, .06), (.05, .08), (.042, .1), (.046, .12), (.038, .14), (.042, .16), (.034, .18), (.036, .2), (.028, .28)], (0, 0, 0), "white")
    cyl(t, .085, .07, (0, .02, 0), "steel_l", n=6)
    cyl(t, .06, .04, (0, -.035, 0), "silver_d")
    cyl(t, .045, .14, (0, -.12, 0), "steel")
    for i in range(6):
        ring(t, .045, .006, (0, -.065 - i * .021, 0), "steel_l")
    cyl(t, .016, .04, (0, -.205, 0), "white")
    cyl(t, .008, .03, (0, -.225, 0), "silver")
    pipe(t, [(.036, -.185, 0), (.036, -.255, 0), (-.005, -.255, 0)], .009, "steel_l", soft=False)
    return r


@item()
def sewing_kit():
    r = root()
    cyl(r, .21, .09, (0, .045, 0), "teal")
    ring(r, .205, .009, (0, .09, 0), "gold")
    cyl(r, .195, .01, (0, .086, 0), "cream")
    for x, z, col in ((-.08, -.05, "red"), (.04, -.09, "blue"), (.1, .03, "yellow")):
        for y in (.1, .185):
            cyl(r, .048, .014, (x, y, z), "wood_l")
        cyl(r, .038, .075, (x, .142, z), col)
        for q in (.115, .135, .155, .172):
            ring(r, .038, .004, (x, q, z), col)
    ball(r, (.06, .045, .06), (-.06, .12, .08), "red")
    for a in (-30, 5, 40):
        p = grp(r, (-.06, .15, .08), (0, 0, a))
        cyl(p, .004, .08, (0, .04, 0), "silver")
        ball(p, .012, (0, .085, 0), "white" if a else "sky")
    t = grp(r, (-.04, .1, -.17), (-68, 10, 0))
    cyl(t, .212, .03, (0, .015, .17), "teal")
    for x, z, c_ in ((.24, .13, "orange"), (.17, .21, "white")):
        plate(r, disc(.034), .012, (x, .01, z), c_, .003, (-90, 0, 0), [disc(.006, 10, s * .01, k * .01) for s in (-1, 1) for k in (-1, 1)])
    return r


def jerrycan(col, spout="black"):
    r = root()
    dk = shade(col, .75)
    plate(r, chaikin([(-.19, 0), (.19, 0), (.2, .36), (.14, .44), (-.19, .44), (-.2, .4)]), .16, (0, 0, 0), col, .03)
    for s in (-1, 1):
        a = math.atan2(.3, .26)
        tube(r, [(-s * .12, .07, .081), (s * .12, .34, .081)], [.013, .013], dk, .6)
    plate(r, chaikin(rrect(.33, .35, .05)), .01, (0, .205, .076), dk, .003, holes=[chaikin(rrect(.3, .32, .04))])
    for z in (-.045, 0, .045):
        pipe(r, [(-.1, .43, z), (-.09, .49, z), (.05, .49, z), (.06, .43, z)], .014, dk, soft=False)
    t = grp(r, (.165, .425, 0), (0, 0, -48))
    cyl(t, .042, .05, (0, .02, 0), dk)
    cyl(t, .048, .035, (0, .055, 0), spout)
    return r


@item()
def fuel_canister():
    r = jerrycan("#C23A31")
    plate(r, chaikin([(0, .075), (.05, .0), (.038, -.05), (-.038, -.05), (-.05, 0)]), .014, (0, .2, .088), "yellow", .002)
    return r


@item()
def diesel_jug():
    r = root()
    k = "#E0AC2E"
    plate(r, chaikin([(-.15, 0), (.15, 0), (.155, .27), (.08, .37), (-.05, .37), (-.155, .33)]), .17, (0, 0, 0), k, .045)
    tube(r, [(-.12, .3, 0), (-.15, .4, 0), (-.06, .44, 0), (.02, .37, 0)], [.024] * 4, k)
    cyl(r, .04, .05, (.055, .39, 0), k)
    cyl(r, .05, .045, (.055, .425, 0), "black")
    plate(r, rrect(.21, .11, .015), .012, (0, .14, .083), "dark", .003)
    text(r, "DIESEL", .06, (0, .14, .092), "yellow")
    return r


@item()
def oil_can():
    r = root()
    k = "#3F6F48"
    box(r, (.24, .3, .13), (0, .15, 0), k, .03)
    cyl(r, .05, .012, (.0, .16, .066), "yellow", rot=FWD)
    plate(r, chaikin([(0, .035), (.022, 0), (.016, -.022), (-.016, -.022), (-.022, 0)]), .008, (0, .16, .075), "black", .001)
    cyl(r, .04, .04, (.05, .315, 0), "steel")
    tube(r, [(.05, .33, 0), (.07, .42, 0), (.16, .47, 0), (.24, .45, 0)], [.024, .018, .013, .009], "steel_l")
    pipe(r, [(-.1, .29, 0), (-.105, .36, 0), (.0, .36, 0), (.0, .29, 0)], .013, shade(k, .7), soft=False)
    return r


@item()
def bleach():
    r = root()
    plate(r, chaikin([(-.13, 0), (.13, 0), (.135, .24), (.06, .33), (-.04, .33), (-.135, .27)]), .15, (0, 0, 0), "white", .045)
    tube(r, [(-.115, .24, 0), (-.13, .34, 0), (-.06, .38, 0), (.0, .32, 0)], [.021] * 4, "white")
    cyl(r, .04, .06, (.03, .36, 0), "blue")
    plate(r, rrect(.2, .16, .02), .012, (0, .14, .073), "blue", .003)
    plate(r, [(0, .06), (.06, 0), (0, -.06), (-.06, 0)], .01, (0, .14, .082), "orange", .002)
    box(r, (.012, .042, .006), (0, .15, .09), "black", .002)
    box(r, (.012, .012, .006), (0, .115, .09), "black", .002)
    return r


@item()
def car_battery():
    r = root()
    box(r, (.42, .25, .24), (0, .125, 0), "dark", .018)
    box(r, (.43, .06, .25), (0, .265, 0), "black", .014)
    box(r, (.22, .12, .01), (0, .13, .122), "yellow", .004)
    bolt_sign(r, .1, (0, .13, .13), "black", .008)
    for s, col in ((-1, "red"), (1, "blue")):
        cyl(r, .035, .03, (s * .15, .305, .05), col)
        cyl(r, .022, .05, (s * .15, .325, .05), "silver")
    for x in (-.06, 0, .06):
        cyl(r, .022, .015, (x, .3, -.04), "grey_d")
    tube(r, [(-.2, .28, -.02), (-.13, .4, -.02), (.13, .4, -.02), (.2, .28, -.02)], [.013] * 4, "black")
    return r


@item()
def pressure_gauge():
    r = root()
    t = grp(r, (0, .27, 0), (0, 12, 0))
    cyl(t, .19, .08, (0, 0, 0), "brass", rot=FWD)
    ring(t, .178, .017, (0, 0, .04), "gold_l", "z")
    cyl(t, .165, .012, (0, 0, .038), "white", rot=FWD)
    for i in range(11):
        a = math.radians(225 - 27 * i)
        col = "red" if i > 7 else "ink"
        box(t, (.008 if i % 5 else .012, .03, .006), (-math.cos(a) * .135, math.sin(a) * .135, .046), col, .001, (0, 0, 90 - math.degrees(a)))
    t2 = grp(t, (0, 0, .052), (0, 0, -38))
    box(t2, (.012, .13, .006), (0, .045, 0), "red", .002)
    cyl(t, .02, .02, (0, 0, .054), "brass_d", rot=FWD)
    cyl(r, .035, .07, (0, .06, 0), "brass_d")
    cyl(r, .06, .045, (0, .03, 0), "brass", n=6)
    cyl(r, .032, .07, (0, -.025, 0), "brass_d")
    return r


@item()
def surgical_kit():
    r = root()
    t = grp(r, rot=(-38, 0, 0))
    box(t, (.58, .3, .03), (0, 0, 0), "red_d", .014)
    box(t, (.55, .27, .012), (0, 0, .016), "#A83A36", .006)
    box(t, (.55, .035, .02), (0, -.04, .024), "leather_d", .006)
    for x in (.215, ):      # scalpel
        cyl(t, .011, .15, (x, -.03, .036), "silver")
        plate(t, [(-.012, 0), (.012, 0), (.01, .06), (-.008, .085)], .008, (x, .045, .036), "silver", .001)
    for s in (-1, 1):       # scissors
        g = grp(t, (.09, .015, .038 + s * .004), (0, 0, s * 9))
        plate(g, [(-.012, -.01), (.012, -.01), (.003, .11), (-.003, .11)], .007, (0, 0, 0), "silver", .001)
        ring(g, .024, .007, (s * .012, -.105, 0), "silver", "z")
        cyl(g, .007, .08, (0, -.045, 0), "silver")
    for s in (-1, 1):       # tweezers
        tube(t, [(-.03, -.11, .036), (-.03 + s * .02, -.02, .036), (-.03 + s * .004, .1, .036)], [.009, .009, .004], "steel_l")
    cyl(t, .024, .17, (-.13, -.015, .036), "sky")
    cyl(t, .027, .03, (-.13, .075, .036), "white")
    cross(t, .085, (-.22, .02, .03), "white", .012)
    return r


@item()
def whiskey():
    r = root()
    box(r, (.2, .27, .11), (0, .135, 0), "clear_a", .035)
    box(r, (.17, .2, .085), (0, .115, 0), "whisky", .025)
    lathe(r, [(.075, 0), (.05, .035), (.034, .06), (.034, .12), (.042, .125), (.042, .14)], (0, .26, 0), "clear_a")
    cyl(r, .04, .055, (0, .425, 0), "black")
    box(r, (.17, .13, .012), (0, .13, .056), "cream", .004)
    text(r, "1956", .055, (0, .155, .065), "leather_d")
    for y, w in ((.115, .12), (.095, .09)):
        box(r, (w, .008, .004), (0, y, .064), "ink", .001)
    return r


@item()
def military_radio():
    r = root()
    k = "#66713F"
    box(r, (.4, .28, .18), (0, .14, 0), k, .02)
    box(r, (.41, .03, .19), (0, .285, 0), shade(k, .7), .008)
    cyl(r, .075, .014, (.09, .15, .092), "black", rot=FWD)
    for q in (.055, .035, .015):
        ring(r, q, .005, (.09, .15, .1), "steel_d", "z")
    box(r, (.15, .05, .012), (-.1, .2, .092), "lamp", .004)
    box(r, (.005, .045, .006), (-.13, .2, .1), "red", .001)
    for x in (-.05, -.1, -.15):
        cyl(r, .021, .03, (x, .11, .1), "black", rot=FWD)
    ball(r, (.01, .01, .008), (-.16, .055, .092), "alarm")
    cyl(r, .007, .34, (-.16, .45, -.05), "black")
    cyl(r, .014, .04, (-.16, .31, -.05), "steel")
    t = grp(r, (.06, .34, .0), (0, 0, 8))        # handset on top
    tube(t, [(-.12, .0, 0), (-.09, .045, 0), (.09, .045, 0), (.12, .0, 0)], [.022] * 4, "black")
    for s in (-1, 1):
        cyl(t, .042, .035, (s * .125, -.012, 0), "black")
    pipe(r, [(.19, .33, 0), (.25, .22, .06), (.25, .08, .08), (.2, .04, .09)], .01, "black")
    return r


@item()
def gas_analyzer():
    r = root()
    k = "#E3A92C"
    box(r, (.2, .4, .09), (0, .2, 0), "dark", .035)
    box(r, (.17, .37, .1), (0, .2, 0), k, .03)
    box(r, (.13, .1, .012), (0, .28, .05), "black", .006)
    box(r, (.11, .08, .006), (0, .28, .056), "#9CCB6A", .003)
    for i, h in enumerate((.02, .035, .055, .03, .045)):
        box(r, (.013, h, .004), (.036 - i * .018, .25 + h / 2, .06), "green_d", .001)
    for x, y, col in ((-.04, .17, "red"), (.0, .17, "dark"), (.04, .17, "green"), (-.04, .12, "dark"), (.0, .12, "dark"), (.04, .12, "dark")):
        cyl(r, .014, .02, (x, y, .05), col, rot=FWD)
    cyl(r, .035, .06, (0, .42, 0), "steel_d")
    cyl(r, .024, .05, (0, .47, 0), "steel_l")
    for i in range(3):
        box(r, (.1, .008, .01), (0, .045 + i * .02, .05), "black", .002)
    return r


@item()
def nv_tube():
    r = root()
    t = grp(r, rot=(0, 34, 0))
    cyl(t, .1, .3, (0, 0, -.03), "dark", rot=FWD)
    for z in (-.1, -.06, -.02):
        ring(t, .1, .008, (0, 0, z), "black", "z")
    cyl(t, .125, .1, (0, 0, .14), "black", rot=FWD)
    cyl(t, .1, .02, (0, 0, .185), "nv", rot=FWD)
    ring(t, .11, .013, (0, 0, .19), "steel_d", "z")
    ring(t, .055, .005, (0, 0, .196), "green_d", "z")
    box(t, (.05, .05, .14), (0, .11, -.02), "steel_d", .01)
    cyl(t, .03, .03, (0, .145, -.02), "steel_l")
    return r


@item()
def reloading_press():
    r = root()
    k = "#3F7A4E"
    box(r, (.32, .04, .22), (0, .02, 0), shade(k, .7), .012)
    plate(r, chaikin([(-.1, .03), (.08, .03), (.07, .12), (-.02, .16), (-.03, .3), (.07, .34), (.08, .43), (-.09, .43), (-.12, .3)]), .1, (0, 0, 0), k, .025)
    cyl(r, .026, .15, (.05, .2, 0), "silver")
    cyl(r, .045, .025, (.05, .26, 0), "steel")
    cyl(r, .032, .13, (.04, .45, 0), "steel_l")
    cyl(r, .045, .03, (.04, .47, 0), "steel_d", n=6)
    lathe(r, [(.02, 0), (.02, .06), (.012, .075), (.012, .085)], (.05, .272, 0), "brass")
    tube(r, [(-.05, .12, .07), (-.13, .28, .09), (-.17, .46, .1)], [.014] * 3, "steel_l")
    ball(r, .036, (-.175, .49, .1), "red")
    for x, z in ((.17, .16), (.23, .12), (.1, .19)):
        lathe(r, [(.022, 0), (.022, .09), (.014, .105), (.014, .115)], (x, 0, z), "brass")
        lathe(r, [(.013, .112), (.013, .125), (.003, .15)], (x, 0, z), "copper")
    return r


def book(cover, page="paper", w=.32, h=.42, d=.07, rot=(-22, 0, -9), strap=None, corners=None, ribbon=None):
    """Closed book, cover to the viewer; returns root and the group whose z = 0 is the cover."""
    r = root()
    t = grp(r, rot=rot)
    box(t, (w * .95, h * .95, d), (-.006, 0, -d / 2 - .006), page, .004)
    box(t, (w, h, .014), (0, 0, -.007), cover, .005)
    box(t, (w, h, .014), (0, 0, -d - .007), cover, .005)
    box(t, (.022, h, d + .024), (w / 2, 0, -d / 2 - .005), shade(cover, .8) if cover[0] == "#" else cover, .009)
    if corners:
        for sx in (-1, 1):
            for sy in (-1, 1):
                plate(t, [(sx * w / 2, sy * h / 2), (sx * (w / 2 - .06), sy * h / 2), (sx * w / 2, sy * (h / 2 - .06))], .01, (sx * .003, sy * .003, .002), corners, .002)
    if strap:
        box(t, (.028, h * 1.02, d + .035), (-w * .3, 0, -d / 2 - .004), strap, .006)
    if ribbon:
        box(t, (.02, .09, .006), (.04, -h / 2 - .03, -d * .5), ribbon, .001)
    return r, t


@item()
def raider_ledger():
    r, t = book("#6B3D24", strap="leather_d", corners="steel_d", ribbon="red")
    from .gear import skull
    skull(t, (.02, .03, .008), .13)
    return r


def paper(w=.32, h=.42, col="paper", rot=(-16, 0, -8), wave=.012):
    """Sheet with a slight bend."""
    r = root()
    t = grp(r, rot=rot)
    plate(t, [(-w / 2, -h / 2), (w * .1, -h / 2 + .006), (w / 2, -h / 2), (w / 2 - .005, 0), (w / 2, h / 2), (-w * .1, h / 2 - .007), (-w / 2, h / 2), (-w / 2 + .006, h * .1)], .014, (0, 0, 0), col, .004)
    return r, t


def lines(t, ys, x0=-.11, x1=.11, col="ink", z=.009, h=.009, seed=3):
    for i, y in enumerate(ys):
        cut = .02 * ((i * seed) % 4)
        box(t, (x1 - x0 - cut, h, .004), ((x0 + x1 + cut) / 2, y, z), col, .001)


def seal(t, at, col="wax", rad=.042):
    plate(t, [(math.cos(a) * rad * (1 + .08 * math.sin(a * 5)), math.sin(a) * rad * (1 + .08 * math.cos(a * 4))) for a in (2 * math.pi * i / 36 for i in range(36))], .02, at, col, .006)
    ring(t, rad * .6, .004, (at[0], at[1], at[2] + .011), col, "z")


@item()
def raider_orders():
    from .gear import skull
    r, t = paper(col="paper_d")
    skull(t, (0, .1, .008), .14, "ink")
    for a in (-1, 1):
        tube(t, [(-.08, .02 + a * .025, .01), (.08, .02 - a * .025, .01)], [.007, .007], "ink")
    lines(t, (-.05, -.08, -.11), col="ink")
    seal(t, (-.09, -.155, .014))
    return r


@item()
def fusion_cell():
    r = root()
    t = grp(r, rot=(0, 0, -35))
    cyl(t, .1, .3, (0, 0, 0), "clear_v")
    cyl(t, .055, .29, (0, 0, 0), "volt")
    for y in (-.08, 0, .08):
        ring(t, .075, .009, (0, y, 0), "white")
    for s in (-1, 1):
        cyl(t, .118, .07, (0, s * .17, 0), "steel_d")
        cyl(t, .122, .02, (0, s * .155, 0), "yellow")
        cyl(t, .07, .04, (0, s * .22, 0), "steel_l")
    for x, z, a in polar(4, .107, 45):
        cyl(t, .012, .3, (x, 0, z), "steel")
    return r


@item()
def survey_drive():
    r = root()
    t = grp(r, rot=(-20, 0, -38))
    box(t, (.15, .3, .055), (0, -.04, 0), "steel_d", .022)
    box(t, (.1, .15, .01), (0, -.04, .027), "orange", .004)
    text(t, "GEO", .045, (0, -.04, .034), "white")
    box(t, (.1, .1, .035), (0, .155, 0), "silver", .005)
    for s in (-1, 1):
        box(t, (.02, .02, .037), (s * .022, .165, 0), "black", .001)
    ball(t, (.012, .012, .008), (0, .075, .028), "volt")
    ring(t, .024, .007, (0, -.205, 0), "steel", "z")
    return r


@item()
def prototype_chip():
    r = root()
    t = grp(r, rot=(-40, 0, 38))
    for i in range(8):
        q = -.14 + i * .04
        for s in (-1, 1):
            box(t, (.014, .05, .012), (q, s * .19, -.005), "gold", .003)
            box(t, (.05, .014, .012), (s * .19, q, -.005), "gold", .003)
    box(t, (.36, .36, .04), (0, 0, 0), "purple", .01)
    box(t, (.26, .26, .02), (0, 0, .025), "chip", .008)
    box(t, (.15, .15, .02), (0, 0, .037), "gold_l", .008)
    box(t, (.07, .07, .01), (0, 0, .049), "volt", .003)
    for s in (-1, 1):
        for q in (-.04, 0, .04):
            box(t, (.05, .006, .006), (s * .1, q, .036), "gold", .001)
    cyl(t, .012, .006, (.15, .15, .022), "gold", rot=FWD)
    return r


@item()
def warlord_crown():
    r = root()
    lathe(r, [(.2, 0), (.215, .01), (.215, .11), (.2, .12), (.185, .11), (.185, .01)], (0, 0, 0), "rust")
    for i in range(9):
        a = 360 * i / 9 + 20
        t = grp(r, (0, 0, 0), (0, a, 0))
        big = i % 3 == 0
        h = .2 if big else .14
        plate(t, [(-.055, .09), (.055, .09), (.012, .1 + h), (-.012, .1 + h)], .02, (0, 0, .198), "rust_l" if i % 2 else "steel", .004, (5, 0, 0))
        rivet(t, (0, .055, .216), "steel_l", .016)
    for y in (.02, .1):
        ring(r, .213, .009, (0, y, 0), "steel_d")
    t = grp(r, (0, 0, 0), (0, 20, 0))
    ball(t, (.034, .04, .02), (0, .06, .215), "ruby")
    return r


@item()
def captain_signet():
    r = root()
    t = grp(r, rot=(0, 24, 14))
    ring(t, .16, .032, (0, 0, 0), "silver", "z")
    ring(t, .16, .035, (0, -.002, .0), "silver", "z")
    g = grp(t, (0, .17, 0), (-62, 0, 0))
    plate(g, disc(.12, 8, a0=22.5), .06, (0, 0, .01), "silver", .012)
    plate(g, disc(.092, 8, a0=22.5), .02, (0, 0, .038), "navy", .004)
    plate(g, [(math.cos(math.radians(90 + 36 * i)) * (.06 if i % 2 == 0 else .026), math.sin(math.radians(90 + 36 * i)) * (.06 if i % 2 == 0 else .026)) for i in range(10)], .014, (0, 0, .052), "gold_l", .002)
    return r


@item()
def light_bulb():
    r = root()
    lathe(r, [(.045, .1), (.055, .14), (.1, .22), (.135, .31), (.13, .39), (.09, .45), (.03, .475), (.005, .478)], (0, 0, 0), "clear")
    lathe(r, [(.03, .12), (.022, .2), (.028, .22)], (0, 0, 0), "white", n=20)
    for s in (-1, 1):
        pipe(r, [(s * .014, .2, 0), (s * .045, .31, 0)], .005, "steel_d", soft=False)
    pipe(r, [(-.045, .31, 0), (-.022, .335, .01), (0, .305, 0), (.022, .335, -.01), (.045, .31, 0)], .007, "ember")
    cyl(r, .058, .11, (0, .065, 0), "brass")
    for y in (.03, .055, .08, .105):
        ring(r, .058, .008, (0, y, 0), "gold_l")
    lathe(r, [(.018, -.02), (.05, .01)], (0, 0, 0), "black")
    return r


@item()
def toothpaste():
    r = root()
    t = grp(r, rot=(0, 0, 52))
    from .base import _mesh
    rows = []
    for i in range(11):
        u = i / 10
        a, b = .055 * u + .095 * (1 - u), .055 * u + .012 * (1 - u)
        rows.append([(a * math.cos(q), -.2 + .34 * u, b * math.sin(q)) for q in (2 * math.pi * j / 28 for j in range(28))])
    _mesh(t, rows, True, (0, 0, 0), "white", None)
    for u, col in ((.25, "teal"), (.33, "red")):
        a, b = .055 * u + .095 * (1 - u), .055 * u + .012 * (1 - u)
        _mesh(t, [[((a + .002) * math.cos(q), -.2 + .34 * v, (b + .003) * math.sin(q)) for q in (2 * math.pi * j / 28 for j in range(28))] for v in (u, u + (.4 if col == "teal" else .05) * (1 if col == "red" else .15))], True, (0, 0, 0), col, None)
    text(grp(t, (0, .02, .058), (-7, 0, -90)), "MINT", .062, (0, 0, .0), "teal", depth=.02)
    box(t, (.2, .035, .026), (0, -.21, 0), "teal", .006)
    cyl(t, .028, .03, (0, .155, 0), "white")
    cyl(t, .036, .06, (0, .19, 0), "teal")
    return r


@item()
def old_fuse():
    r = root()
    t = grp(r, rot=(0, 0, -40))
    cyl(t, .075, .2, (0, 0, 0), "cream")
    for s in (-1, 1):
        cyl(t, .082, .075, (0, s * .125, 0), "brass")
        ring(t, .082, .007, (0, s * .095, 0), "brass_d")
        box(t, (.05, .11, .016), (0, s * .2, 0), "copper", .006)
    f = grp(t, rot=(0, FRONT, 0))
    box(f, (.07, .07, .012), (0, 0, .07), "red", .004)
    text(f, "20A", .034, (0, 0, .079), "white")
    return r


@item()
def soap():
    r = root()
    t = grp(r, rot=(0, -14, 0))
    box(t, (.36, .12, .22), (0, .06, 0), "#EBCFC4", .05)
    box(t, (.25, .012, .13), (0, .12, 0), "#D9B3A6", .005)
    text(t, "SOAP", .07, (0, .131, 0), "#F7E9E2", (-90, 0, 0))
    for x, y, z, q in ((.17, .1, .1, .036), (.21, .05, .11, .05), (.13, .04, .14, .032), (.23, .12, .04, .024), (-.15, .13, .08, .028), (-.19, .09, .1, .02)):
        ball(t, q, (x, y, z), "diamond_l")
    return r


@item()
def screwdriver_set():
    r = root()
    t = grp(r, rot=(-32, 0, 0))
    plate(t, chaikin(rrect(.5, .34, .03), 1), .02, (0, 0, 0), "tan_d", .006)
    box(t, (.5, .07, .024), (0, -.03, .012), "leather", .008)
    for i, (x, l, col) in enumerate(((.17, .16, "red"), (.06, .14, "yellow"), (-.05, .12, "blue"), (-.16, .1, "green"))):
        cyl(t, .011, l + .1, (x, -.06, .024), "silver")
        cyl(t, .029, .13, (x, .1, .03), col)
        cyl(t, .031, .02, (x, .15, .03), "black")
        cyl(t, .018, .02, (x, .03, .028), "black")
    for x in (-.105, .005, .115):
        stitch(t, [(x, -.062, .026), (x, .002, .026)], "cream", .004)
    return r


@item()
def pipe_wrench():
    r = root()
    t = grp(r, rot=(0, 0, 32))
    plate(t, chaikin([(-.03, -.36), (.03, -.36), (.036, .1), (-.036, .1)]), .045, (0, 0, 0), "red", .014)
    plate(t, [(-.02, -.31), (.02, -.31), (.022, .02), (-.022, .02)], .052, (0, 0, 0), "red_d", .008)
    plate(t, [(-.06, .08), (.05, .08), (.055, .17), (.1, .2), (.1, .23), (-.05, .19), (-.06, .15)], .06, (0, 0, 0), "red", .01)
    plate(t, chaikin([(-.045, .06), (-.015, .06), (-.015, .29), (.09, .285), (.1, .34), (-.02, .355), (-.05, .32)], 1), .05, (0, 0, 0), "steel_l", .008)
    for i in range(5):
        box(t, (.012, .014, .05), (.0 + i * .02, .28, 0), "steel_d", .002, (0, 0, 45))
        box(t, (.012, .014, .058), (.008 + i * .02, .2 + i * .006, 0), "steel_d", .002, (0, 0, 45))
    cyl(t, .036, .05, (-.03, .125, 0), "steel_d")
    for i in range(3):
        ring(t, .036, .005, (-.03, .11 + i * .015, 0), "silver")
    cyl(t, .013, .055, (0, -.325, 0), "black", rot=FWD)
    return r


@item()
def battery_acid():
    r = root()
    lathe(r, [(.11, 0), (.125, .015), (.125, .22), (.1, .27), (.05, .3), (.05, .33)], (0, 0, 0), "clear_g")
    lathe(r, [(.1, .01), (.113, .02), (.113, .17)], (0, 0, 0), "gas")
    cyl(r, .06, .05, (0, .355, 0), "black")
    t = face(r, .14)
    plate(t, [(0, .08), (.085, -.06), (-.085, -.06)], .012, (0, 0, .126), "yellow", .006)
    box(t, (.014, .05, .006), (0, .01, .135), "black", .002)
    box(t, (.014, .013, .006), (0, -.035, .135), "black", .002)
    return r


@item()
def saltpeter():
    r = root()
    lathe(r, [(.12, 0), (.135, .015), (.135, .2), (.11, .25), (.09, .265), (.09, .285)], (0, 0, 0), "clear")
    lathe(r, [(.115, .01), (.124, .02), (.124, .17), (.06, .2), (.01, .205)], (0, 0, 0), "white")
    cyl(r, .1, .02, (0, .285, 0), "silver_d")
    cyl(r, .085, .07, (0, .325, 0), "wood_l")
    t = face(r, .1)
    box(t, (.15, .08, .008), (0, 0, .131), "cream", .003)
    text(t, "KNO3", .045, (0, 0, .138), "ink")
    return r


@item()
def saline():
    r = root()
    t = grp(r, rot=(0, 0, -8))
    plate(t, chaikin([(-.12, 0), (.12, 0), (.13, .3), (.1, .36), (-.1, .36), (-.13, .3)]), .08, (0, 0, 0), "clear_b", .034)
    plate(t, chaikin([(-.1, .02), (.1, .02), (.11, .25), (-.11, .25)]), .055, (0, 0, 0), "sky", .024)
    box(t, (.2, .035, .03), (0, .355, 0), "white", .008)
    ring(t, .02, .006, (0, .39, 0), "white", "z")
    box(t, (.15, .1, .008), (0, .16, .04), "white", .003)
    cross(t, .06, (.035, .16, .046), "blue", .006)
    lines(t, (.18, .16, .14), -.06, -.01, "blue", .046, .007)
    for x in (-.04, .04):
        cyl(t, .016, .05, (x, -.02, 0), "white")
    pipe(t, [(.04, -.04, 0), (.05, -.12, .02), (.15, -.13, .04), (.2, -.03, .05), (.17, .06, .06)], .01, "sky")
    return r


@item()
def binoculars():
    r = root()
    t = grp(r, rot=(-10, 24, 0))
    for s in (-1, 1):
        g = grp(t, (s * .12, 0, 0))
        cyl(g, .085, .2, (0, 0, .06), "dark", rot=FWD)
        cyl(g, .1, .07, (0, 0, .17), "black", rot=FWD)
        cyl(g, .08, .02, (0, 0, .2), "lens", rot=FWD)
        cyl(g, .055, .16, (-s * .02, .03, -.12), "dark", rot=FWD)
        cyl(g, .062, .04, (-s * .02, .03, -.2), "black", rot=FWD)
        if s > 0:       # broken
            for a in (20, 100, 165, 240, 310):
                p = grp(g, (0, 0, .211), (0, 0, a))
                pipe(p, [(0, 0, 0), (.03, .008, 0), (.066, -.004, 0)], .004, "white", soft=False)
        else:
            box(g, (.014, .06, .004), (.02, .01, .211), "lens_l", .001, (0, 0, -35))
    box(t, (.1, .06, .18), (0, .02, .02), "steel_d", .014)
    cyl(t, .034, .06, (0, .06, -.02), "black", rot=FWD)
    pipe(t, [(.2, .03, -.05), (.32, -.06, .02), (.22, -.15, .12), (0, -.17, .16), (-.22, -.13, .1), (-.3, -.04, .0), (-.2, .03, -.05)], .011, "leather")
    return r


@item()
def seed_packets():
    r = root()
    for i, (x, a, col, z) in enumerate(((.13, 16, "#E9B53A", -.05), (-.13, -16, "#5E9E52", -.025), (0, 0, "#D8573F", 0.02))):
        t = grp(r, (x, 0, z), (0, 0, a))
        box(t, (.2, .3, .03), (0, 0, 0), "cream", .008)
        box(t, (.201, .06, .032), (0, .125, 0), col, .006)
        if i == 0:
            for j in range(8):
                g = grp(t, (0, -.03, .018), (0, 0, 45 * j))
                ball(g, (.017, .034, .008), (0, .048, 0), "yellow")
            cyl(t, .03, .014, (0, -.03, .018), "leather_d", rot=FWD)
        elif i == 1:
            tube(t, [(0, .02, .02), (0, -.1, .02)], [.032, .005], "orange")
            for a2 in (-25, 0, 25):
                g = grp(t, (0, .025, .02), (0, 0, a2))
                ball(g, (.01, .03, .008), (0, .025, 0), "green")
        else:
            ball(t, (.055, .048, .02), (0, -.035, .015), "red")
            for a2 in (-60, -20, 20, 60):
                g = grp(t, (0, .008, .032), (0, 0, a2))
                ball(g, (.008, .022, .006), (0, .014, 0), "green")
    return r


@item()
def hand_drill():
    r = root()
    t = grp(r, rot=(0, 0, 62))
    cyl(t, .013, .46, (0, 0, 0), "steel_d")
    gearwheel(t, .11, 22, .025, (0, .02, .035), "red", .0, tooth=.1)
    cyl(t, .03, .05, (0, .02, .045), "steel_d", rot=FWD)
    for a in range(5):
        x, y = math.cos(a * 1.256) * .062, math.sin(a * 1.256) * .062
        cyl(t, .02, .03, (x, .02 + y, .036), "red_d", rot=FWD)
    tube(t, [(0, .02, .07), (.1, .06, .075), (.13, .07, .08)], [.013] * 3, "steel_l")
    cyl(t, .022, .08, (.135, .072, .12), "wood_l", rot=FWD)
    cyl(t, .03, .13, (0, .25, 0), "wood")
    ball(t, (.042, .025, .042), (0, .325, 0), "wood")
    lathe(t, [(.02, -.02), (.04, .0), (.04, .07), (.025, .09)], (0, -.27, 0), "silver_d")
    cyl(t, .013, .14, (0, -.35, 0), "steel_l", r2=.013)
    for i in range(6):
        ring(t, .013, .005, (0, -.29 - i * .02, 0), "silver", rot=(0, 0, 22))
    return r


@item()
def transmitter():
    r = root()
    box(r, (.2, .3, .1), (0, .15, 0), "dark", .025)
    box(r, (.14, .07, .01), (0, .23, .05), "volt", .004)
    for y in (.09, .115, .14):
        box(r, (.12, .01, .01), (0, y, .05), "black", .002)
    for x, col in ((-.05, "alarm"), (.05, "nv")):
        ball(r, (.012, .012, .008), (x, .175, .05), col)
    cyl(r, .016, .04, (.06, .32, 0), "steel")
    cyl(r, .009, .24, (.06, .44, 0), "black")
    ball(r, .016, (.06, .56, 0), "red")
    cyl(r, .022, .03, (-.05, .31, 0), "steel_d")
    for q in (.07, .11):
        g = grp(r, (.06, .56, 0))
        for s in (-1, 1):
            tube(g, [(s * q * math.cos(b), q * math.sin(b), 0) for b in (-.7, -.35, 0, .35, .7)], [.009] * 5, "volt")
    return r


@item()
def propane_tank():
    r = root()
    lathe(r, [(.1, .02), (.16, .06), (.18, .11), (.18, .28), (.16, .34), (.09, .385), (.02, .395)], (0, 0, 0), "white")
    ring(r, .125, .014, (0, .01, 0), "steel")
    cyl(r, .182, .05, (0, .2, 0), "red")
    patch(r, (.1, 1, .1), (0, .43, 0), "white", (40, 320), (-3.5, 2.5), .012)
    cyl(r, .024, .07, (0, .42, 0), "brass")
    cyl(r, .02, .08, (.02, .435, .03), "brass_d", rot=FWD)
    cyl(r, .045, .025, (0, .47, 0), "red")
    t = face(r, .2)
    plate(t, chaikin([(0, .08), (.045, 0), (.034, -.05), (-.034, -.05), (-.045, 0)]), .012, (0, 0, .184), "yellow", .002)
    return r


@item()
def thermite_powder():
    r = root()
    cyl(r, .14, .28, (0, .14, 0), "steel_d")
    for y in (.012, .27):
        ring(r, .14, .009, (0, y, 0), "steel_l")
    cyl(r, .1425, .12, (0, .14, 0), "orange")
    t = face(r, .14)
    plate(t, chaikin([(0, .06), (.026, .02), (.042, -.015), (.026, -.045), (-.026, -.045), (-.042, -.01), (-.02, .012)]), .012, (0, 0, .143), "black", .002)
    lathe(r, [(.13, .268), (.1, .3), (.04, .335), (.005, .34)], (0, 0, 0), "rust")
    for x, z, k in ((.05, .05, .02), (-.04, .07, .016), (0, -.02, .02), (.07, -.03, .015)):
        ball(r, k, (x, .315, z), "ember")
    return r


@item()
def encrypted_phone():
    r = root()
    t = grp(r, rot=(-14, 0, -12))
    box(t, (.22, .42, .035), (0, 0, 0), "black", .015)
    box(t, (.195, .37, .006), (0, 0, .017), "#17303A", .002)
    plate(t, rrect(.09, .075, .012), .012, (0, -.03, .024), "nv", .003)
    pipe(t, [(-.028, .005, .024), (-.028, .035, .024), (0, .058, .024), (.028, .035, .024), (.028, .005, .024)], .009, "nv")
    cyl(t, .011, .006, (0, -.024, .032), "black", rot=FWD)
    box(t, (.007, .024, .006), (0, -.038, .032), "black", .001)
    for i in range(4):
        cyl(t, .009, .005, (-.045 + .03 * i, -.115, .021), "nv", rot=FWD)
    box(t, (.05, .007, .006), (0, .197, .017), "steel_d", .002)
    return r


@item()
def toolkit():
    r = root()
    box(r, (.44, .16, .22), (0, .08, 0), "red", .016)
    box(r, (.41, .01, .19), (0, .158, 0), "black", .003)
    for s, z in ((-1, -.12), (1, .12)):
        t = grp(r, (0, .22, z), (s * 8, 0, 0))
        box(t, (.42, .07, .1), (0, .0, 0), "red_d", .01)
        box(t, (.39, .01, .08), (0, .033, 0), "black", .003)
        for x in (-.2, .2):
            tube(r, [(x * 1.06, .12, z * .3), (x * 1.06, .23, z)], [.011, .011], "steel_l")
    tube(r, [(-.12, .26, .12), (.1, .27, .12)], [.013, .013], "silver")
    cyl(r, .024, .1, (.14, .272, .12), "yellow", rot=SIDE)
    g = grp(r, (-.05, .29, -.1), (0, 0, 70))
    plate(g, chaikin([(-.014, -.12), (.014, -.12), (.014, .1), (-.014, .1)], 1), .016, (0, 0, 0), "steel_l", .004)
    plate(g, disc(.034), .018, (0, .12, 0), "steel_l", .004, holes=[disc(.016, 6)])
    pipe(r, [(-.2, .16, 0), (-.2, .36, 0), (.2, .36, 0), (.2, .16, 0)], .014, "steel_d", soft=False)
    cyl(r, .024, .2, (0, .36, 0), "black", rot=SIDE)
    for x in (-.13, .13):
        box(r, (.05, .06, .02), (x, .12, .112), "steel_l", .006)
    return r


@item()
def solar_panel():
    r = root()
    for s in (-1, 1):
        t = grp(r, (s * .165, .16, 0), (-24, s * 16, 0))
        box(t, (.31, .38, .025), (0, 0, 0), "silver_d", .006)
        for i in range(3):
            for j in range(4):
                box(t, (.088, .082, .008), (-.095 + i * .095, -.133 + j * .089, .012), "blue_d" if (i + j) % 2 else "#2F5C94", .002)
    for y in (.06, .26):
        cyl(r, .014, .05, (0, y, .035 - y * .3), "steel_d")
    pipe(r, [(-.2, -.0, .1), (-.24, -.04, .16), (-.12, -.06, .2), (-.02, -.045, .2)], .009, "black")
    box(r, (.05, .03, .035), (0, -.045, .2), "orange", .008)
    return r


@item()
def defibrillator():
    r = root()
    k = "#D8483C"
    box(r, (.42, .12, .28), (0, .06, 0), k, .025)
    box(r, (.38, .01, .24), (0, .12, 0), "dark", .003)
    t = grp(r, (0, .13, -.14), (-14, 0, 0))
    box(t, (.42, .28, .06), (0, .14, 0), k, .025)
    box(t, (.37, .23, .01), (0, .14, .03), "dark", .003)
    box(t, (.2, .12, .01), (.06, .16, .036), "#12303A", .003)
    pipe(t, [(.15, .155, .044), (.1, .155, .044), (.085, .2, .044), (.065, .12, .044), (.045, .165, .044), (.03, .155, .044), (-.03, .155, .044)], .005, "nv", soft=False)
    bolt_sign(t, .13, (-.12, .15, .036), "yellow")
    for s in (-1, 1):
        g = grp(r, (s * .1, .135, .02))
        box(g, (.13, .03, .15), (0, .005, 0), "white", .012)
        tube(g, [(0, .02, -.05), (0, .07, -.03), (0, .07, .03), (0, .02, .05)], [.017] * 4, "red" if s > 0 else "grey_d")
    pipe(r, [(.1, .14, .09), (.06, .15, .13), (-.05, .15, .13), (-.1, .14, .09)], .009, "black")
    return r


# ---------------------------------------------------------------- crafting parts

@item()
def metal_plate():
    r = root()
    t = grp(r, rot=(-32, 0, -16))
    plate(t, chaikin(rrect(.42, .34, .03), 1), .03, (0, 0, 0), "steel_l", .007)
    for sx in (-1, 1):
        for sy in (-1, 1):
            cyl(t, .02, .012, (sx * .17, sy * .13, .016), "steel_d", rot=FWD)
            ball(t, (.014, .014, .01), (sx * .17, sy * .13, .02), "silver")
    for x0, y0, x1, y1 in ((-.08, .06, .02, .1), (-.02, .02, .08, .06), (.02, -.08, .07, -.06)):
        tube(t, [(x0, y0, .014), (x1, y1, .014)], [.004, .004], "white")
    return r


@item()
def gun_parts():
    r = root()
    t = grp(r, rot=(-25, 0, 0))
    g = grp(t, (.02, .13, 0), (0, 0, 78))           # barrel
    cyl(g, .03, .38, (0, 0, 0), "steel_d")
    cyl(g, .036, .06, (0, .17, 0), "steel")
    cyl(g, .038, .08, (0, -.14, 0), "steel")
    pts = [(math.cos(a) * .035 + 0, -.13 + a * .0072, math.sin(a) * .035) for a in (i * .42 for i in range(90))]
    s = grp(t, (-.09, -.02, .02), (0, 0, 78))        # spring
    pipe(s, pts, .009, "silver", soft=False)
    p = grp(t, (.13, -.09, .03), (0, 0, 10))         # trigger
    plate(p, chaikin([(-.03, .08), (.035, .08), (.03, .03), (.01, -.0), (.03, -.06), (.012, -.075), (-.02, -.02), (-.035, .03)]), .035, (0, 0, 0), "brass", .007)
    cyl(p, .012, .04, (0, .055, 0), "steel_d", rot=FWD)
    b = grp(t, (-.1, -.16, .03), (0, 0, -8))         # slide
    box(b, (.24, .065, .06), (0, 0, 0), "steel", .01)
    box(b, (.08, .03, .064), (.01, .01, 0), "black", .004)
    for i in range(4):
        box(b, (.007, .05, .064), (-.07 - i * .013, 0, 0), "steel_d", .001)
    return r


@item()
def fabric_roll():
    r = root()
    for (x, y), col, a in (((-.09, .08), "#4F7FA8", 0), ((.09, .08), "#B5503C", 0), ((0, .225), "#7F9150", 0)):
        t = grp(r, (x, y, 0), (0, 14, 0))
        cyl(t, .085, .4, (0, 0, 0), col, rot=FWD)
        for q in (.064, .044):
            ring(t, q, .005, (0, 0, .2), shade(col, .7), "z")
        cyl(t, .026, .41, (0, 0, 0), "wood_l", rot=FWD)
        cyl(t, .0865, .03, (0, 0, .1), "cream", rot=FWD)
        cyl(t, .0865, .03, (0, 0, -.1), "cream", rot=FWD)
    return r


@item()
def gunpowder():
    r = root()
    lathe(r, [(.115, 0), (.145, .1), (.15, .16), (.145, .22), (.115, .32)], (0, 0, 0), "wood")
    for i in range(14):
        a = 2 * math.pi * i / 14
        pipe(r, [(math.sin(a) * q, y, math.cos(a) * q) for q, y in ((.116, .005), (.1455, .1), (.1505, .16), (.1455, .22), (.116, .315))], .003, "wood_d")
    for y, q in ((.035, .127), (.1, .147), (.22, .147), (.285, .128)):
        lathe(r, [(q, -.014), (q + .005, -.012), (q + .005, .012), (q, .014)], (0, y, 0), "steel_d")
    cyl(r, .105, .012, (0, .318, 0), "wood_d")
    lathe(r, [(.095, .32), (.06, .345), (.005, .365)], (0, 0, 0), "black")
    t = face(r, .16)
    cyl(t, .05, .012, (0, 0, .147), "cream", rot=FWD)
    plate(t, chaikin([(0, .034), (.018, .008), (.024, -.012), (.013, -.028), (-.013, -.028), (-.024, -.01), (-.01, .006)]), .01, (0, 0, .154), "red", .001)
    return r


@item()
def wiring_harness():
    r = root()
    t = grp(r, rot=(-15, 0, 0))
    for i, col in enumerate(("red", "yellow", "blue", "green", "black")):
        y = (i - 2) * .02
        pipe(t, [(.24, .13 + y * 2.4, .02 * (i % 2)), (.13, .09 + y * 1.3, 0), (.04, .02 + y, .012 * (i % 3)), (-.05, -.03 + y, 0), (-.14, -.07 + y * 1.3, .01), (-.23, -.13 + y * 2.4, .01 * i)], .0115, col)
    for x, y in ((.075, .05), (-.075, -.045)):
        box(t, (.03, .12, .06), (x, y, .008), "white", .008, (0, 0, 25))
    box(t, (.07, .3, .05), (.26, .14, .01), "white", .01, (0, 0, 4))
    for i in range(5):
        box(t, (.03, .028, .012), (.265, .14 + (i - 2) * .052, .034), "grey_d", .003)
    for i, col in enumerate(("red", "yellow", "blue", "green", "black")):
        cyl(t, .012, .05, (-.25, -.14 + (i - 2) * .05, .01 * i), "gold", rot=(0, 0, 100))
    return r


@item()
def precision_parts():
    r = root()
    t = grp(r, rot=(-34, 0, 0))
    gearwheel(t, .14, 16, .045, (.08, .06, 0), "silver_d", .4)
    for a in range(5):
        cyl(t, .017, .05, (.08 + math.cos(a * 1.256) * .083, .06 + math.sin(a * 1.256) * .083, 0), "steel_d", rot=FWD)
    gearwheel(t, .085, 11, .06, (-.13, -.03, .01), "gold", .35)
    ring(t, .072, .017, (-.08, -.19, .01), "silver", "z")      # bearing
    ring(t, .036, .012, (-.08, -.19, .01), "silver", "z")
    for x, y, a in polar(8, .054):
        ball(t, .0135, (-.08 + x, -.19 + y, .012), "steel_l")
    s = grp(t, (.12, -.16, .02), (0, 0, 60))
    cyl(s, .017, .18, (0, 0, 0), "steel")
    cyl(s, .034, .03, (0, .1, 0), "steel_l", n=6)
    for i in range(7):
        ring(s, .017, .0045, (0, -.08 + i * .02, 0), "silver")
    return r


@item()
def power_core():
    r = root()
    for y in (.03, .35):
        cyl(r, .17, .06, (0, y, 0), "steel_d")
        cyl(r, .175, .018, (0, y, 0), "orange")
    cyl(r, .1, .28, (0, .19, 0), "clear_v")
    ball(r, .078, (0, .19, 0), "volt")
    for a in ((0, 0, 0), (60, 0, 20), (-60, 0, -20)):
        ring(r, .095, .006, (0, .19, 0), "white", rot=a)
    for x, z, a in polar(4, .145, 45):
        cyl(r, .021, .28, (x, .19, z), "steel")
    cyl(r, .08, .04, (0, .39, 0), "steel_l")
    pipe(r, [(-.07, .4, 0), (-.07, .46, 0), (.07, .46, 0), (.07, .4, 0)], .013, "steel_l", soft=False)
    return r


@item()
def optic_lens():
    r = root()
    t = grp(r, rot=(0, 30, 0))
    ring(t, .19, .028, (0, 0, 0), "brass", "z")
    ring(t, .192, .02, (0, 0, -.03), "brass_d", "z")
    ball(t, (.18, .18, .045), (0, 0, 0), "lens")
    box(t, (.03, .15, .004), (.05, .04, .046), "lens_l", .002, (0, 0, -40))
    box(t, (.014, .09, .004), (.0, -.0, .05), "lens_l", .002, (0, 0, -40))
    for a in (0, 90, 180, 270):
        rivet(t, (math.cos(math.radians(a + 45)) * .19, math.sin(math.radians(a + 45)) * .19, .026), "gold_l", .012)
    return r


@item()
def charge_coil():
    r = root()
    t = grp(r, rot=(0, 0, -42))
    cyl(t, .05, .44, (0, 0, 0), "steel_d")
    for i in range(11):
        ring(t, .083, .0165, (0, -.14 + i * .028, 0), "copper" if i % 2 else "#D9824A")
    cyl(t, .08, .3, (0, 0, 0), "copper_d")
    for s in (-1, 1):
        cyl(t, .125, .035, (0, s * .175, 0), "cream")
        cyl(t, .04, .05, (0, s * .235, 0), "volt")
    return r


@item()
def composite_plate():
    r = root()
    t = grp(r, rot=(-18, 0, -8))
    o = [(-.17, -.2), (.17, -.2), (.19, -.17), (.19, .1), (.1, .22), (-.1, .22), (-.19, .1), (-.19, -.17)]
    plate(t, o, .05, (0, 0, 0), "#3B434D", .012)
    plate(t, o, .02, (0, 0, -.03), "teal", .006)
    for i in range(-3, 4):
        for j in range(-3, 4):
            x, y = i * .078, j * .09 + (.045 if i % 2 else 0)
            if abs(x) < .15 and -.17 < y < .19 - max(0, abs(x) - .06) * 1.1:
                plate(t, disc(.04, 6), .012, (x, y, .025), "#566270", .003)
    return r


# ---------------------------------------------------------------- scopes

def tube_scope(rows, rail, lens, big, turret=True, y=.13, turn=40, band=None):
    r = root()
    t = grp(r, rot=(0, turn, 0))
    if band:
        ring(t, big + .001, .009, (0, y, rows[-1][1] - .035), band, "z")
    lathe(t, rows, (0, y, 0), "dark", rot=FWD)
    z0, z1 = rows[0][1], rows[-1][1]
    cyl(t, big * .86, .012, (0, y, z1 + .003), lens, rot=FWD)
    ring(t, big * .93, big * .07, (0, y, z1), "black", "z")
    box(t, (big * .16, big * .75, .004), (big * .3, y + big * .1, z1 + .011), "lens_l", .001, (0, 0, -35))
    if turret:
        cyl(t, .034, .05, (0, y + .085, 0), "steel_d")
        cyl(t, .03, .05, (.085, y, 0), "steel_d", rot=SIDE)
    for z in rail:
        box(t, (.07, .09, .04), (0, .055, z), "steel_d", .01)
        ring(t, .062, .015, (0, y, z), "steel", "z")
    box(t, (.08, .03, abs(rail[1] - rail[0]) + .09), (0, .015, sum(rail) / 2), "black", .008)
    return r


item("scope_2x")(lambda: tube_scope([(.07, -.17), (.075, -.12), (.055, -.09), (.055, .06), (.088, .1), (.092, .18)], (-.05, .05), "lens", .092))
item("scope_4x")(lambda: tube_scope([(.07, -.25), (.076, -.17), (.05, -.13), (.05, .1), (.085, .16), (.09, .28)], (-.09, .07), "lens", .09, turn=58))
item("scope_3x")(lambda: tube_scope([(.075, -.15), (.095, -.11), (.095, .13)], (-.06, .06), "lens", .095, turn=44, band="lime"))
item("scope_6x")(lambda: tube_scope([(.066, -.34), (.072, -.24), (.042, -.19), (.042, .14), (.085, .23), (.09, .38)], (-.11, .08), "lens", .09, turn=64, band="gold"))


@item()
def scope_holo():
    r = root()
    t = grp(r, rot=(0, 34, 0))
    box(t, (.16, .035, .34), (0, .018, 0), "black", .008)
    box(t, (.15, .07, .32), (0, .065, 0), "dark", .014)
    plate(t, chaikin(mirror([(0, .27), (.09, .27), (.095, .2), (.095, .09), (0, .09)]), 1), .2, (0, 0, .03), "dark", .012, holes=[chaikin(mirror([(0, .245), (.065, .245), (.07, .2), (.07, .115), (0, .115)]), 1)])
    box(t, (.145, .135, .01), (0, .18, .1), "volt", .003)
    ring(t, .042, .006, (0, .18, .108), "alarm", "z")
    ball(t, (.01, .01, .006), (0, .18, .108), "alarm")
    for x in (-.035, .035):
        box(t, (.035, .02, .012), (x, .06, .162), "steel_l", .004)
    for z in (-.1, .1):
        cyl(t, .024, .02, (.08, .03, z), "steel_l", rot=SIDE)
    return r


def can(ln, rad, col, band, rings, tip="steel_d"):
    r = root()
    t = grp(r, rot=(0, 0, 45))
    cyl(t, rad, ln, (0, 0, 0), col)
    cyl(t, rad * .8, .05, (0, -ln / 2 - .02, 0), "steel_l")
    for i in range(rings):
        ring(t, rad, .007, (0, -ln * .36 + i * ln * .42 / max(1, rings - 1), 0), "black")
    cyl(t, rad * 1.02, .03, (0, ln * .27, 0), band)
    cyl(t, rad * .98, .02, (0, ln / 2 + .004, 0), tip)
    cyl(t, rad * .42, .024, (0, ln / 2 + .006, 0), "black")
    t.rotation_euler = (t.rotation_euler[0] + .35, t.rotation_euler[1], t.rotation_euler[2])
    return r


item("suppressor")(lambda: can(.4, .075, "dark", "steel_l", 5))
item("suppressor_long")(lambda: can(.56, .07, "dark", "gold", 9))


@item()
def soda_suppressor():
    r = can(.36, .1, "silver_d", "orange", 0, "silver")
    t = r.children[0]
    cyl(t, .1025, .12, (0, -.02, 0), "red")
    bolt_sign(grp(t, (0, -.02, 0), (0, FRONT, 0)), .1, (0, 0, .103), "white", .01)
    for y in (-.13, .15):
        cyl(t, .104, .035, (0, y, 0), "steel")
    return r


@item()
def scope_reddot():
    r = root()
    t = grp(r, rot=(0, 36, 0))
    box(t, (.13, .035, .28), (0, .018, 0), "black", .008)
    box(t, (.12, .05, .26), (0, .055, 0), "dark", .012)
    plate(t, chaikin(rrect(.17, .19, .04), 1), .05, (0, .165, .08), "dark", .008, holes=[chaikin(rrect(.125, .145, .028), 1)])
    plate(t, chaikin(rrect(.13, .15, .028), 1), .008, (0, .165, .08), "clear", .001)
    ball(t, (.015, .015, .008), (0, .165, .09), "alarm")
    for s in (-1, 1):
        cyl(t, .02, .02, (s * .065, .055, -.05), "steel_l", rot=SIDE)
    return r


@item()
def scope_thermal():
    r = root()
    t = grp(r, rot=(0, 38, 0))
    box(t, (.15, .03, .3), (0, .015, 0), "black", .008)
    box(t, (.17, .17, .3), (0, .12, -.01), "dark", .025)
    cyl(t, .088, .07, (0, .125, .16), "black", rot=FWD)
    ring(t, .078, .012, (0, .125, .195), "steel_d", "z")
    cyl(t, .07, .012, (0, .125, .193), "ember", rot=FWD)
    ball(t, (.042, .042, .012), (0, .125, .196), "flame")
    cyl(t, .055, .06, (0, .125, -.18), "black", rot=FWD)
    for i, col in enumerate(("red", "steel_d", "steel_d")):
        box(t, (.034, .014, .04), (0, .208, .07 - i * .06), col, .005)
    box(t, (.01, .1, .16), (.086, .12, -.02), "orange", .003)
    return r
