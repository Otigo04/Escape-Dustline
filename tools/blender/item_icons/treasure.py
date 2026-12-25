"""Valuables, quest items, keys, blueprints. +x runs to the left of the picture."""
import math

from . import item
from .base import (FWD, SIDE, ball, bolt_sign, box, chaikin, cross, cyl, disc, gearwheel, grp, lathe, mirror, patch, pipe, plate, polar, ring, rivet, root, rrect, shade, stitch, text, tube)
from .trade import FRONT, book, face, lines, paper, seal


def star(rad, inner=.45, n=5):
    return [(math.cos(math.radians(90 + 180 / n * i)) * rad * (1 if i % 2 == 0 else inner), math.sin(math.radians(90 + 180 / n * i)) * rad * (1 if i % 2 == 0 else inner)) for i in range(2 * n)]


def gem(r, at, rad, col, light, dark, h=.8, rot=None, n=8):
    """Cut stone, table up."""
    from .base import _mesh
    t = grp(r, at, rot or (0, 0, 0))
    import bmesh
    import icon_kit as kit
    rings = [(rad * .58, h * rad * .42, 0), (rad, h * rad * .1, .5), (rad, h * rad * .02, .5), (.001, -h * rad, 0)]
    for k, ((q0, y0, o0), (q1, y1, o1)) in enumerate(zip(rings, rings[1:])):
        for part in range(3):
            bm = bmesh.new()
            for i in range(n):
                if i % 3 != part:
                    continue
                a = [2 * math.pi * (i + o + j) / n for o, j in ((o0, 0), (o0, 1), (o1, 1), (o1, 0))]
                v = [bm.verts.new(kit.U(math.sin(a[m]) * q, y, math.cos(a[m]) * q)) for m, (q, y) in enumerate(((q0, y0), (q0, y0), (q1, y1), (q1, y1)))]
                bm.faces.new(v)
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            for f in bm.faces:      # outwards
                f.normal_update()
                m = f.calc_center_median()
                if f.normal.dot((m.x, m.y, m.z + .001)) < 0:
                    f.normal_flip()
            kit._obj("P", bm, kit.c((col, light, dark)[(part + k) % 3]), (0, 0, 0), (0, 0, 0), t)
    plate(t, disc(rad * .58, n, a0=90), .002, (0, h * rad * .42, 0), light, .0005, (-90, 0, 0))
    return t


# ---------------------------------------------------------------- valuables

@item()
def gold_ring():
    r = root()
    t = grp(r, rot=(0, 24, 14))
    ring(t, .16, .026, (0, 0, 0), "gold", "z")
    for a in range(4):
        x, z = math.cos(a * math.pi / 2 + .785) * .045, math.sin(a * math.pi / 2 + .785) * .045
        tube(t, [(x * .5, .165, z * .5), (x * 1.25, .235, z * 1.25)], [.012, .01], "gold_l")
    gem(t, (0, .235, 0), .085, "diamond", "diamond_l", "diamond_d", rot=(14, 0, 0))
    return r


@item()
def cut_diamond():
    r = root()
    gem(r, (0, 0, 0), .2, "diamond", "diamond_l", "diamond_d", 1.0, (14, 0, 0), 10)
    return r


def chain(r, pts, col, rad=.02):
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        m = [(a[k] + b[k]) / 2 for k in range(3)]
        ang = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
        g = grp(r, m, (0, 0, ang))
        if i % 2:
            tube(g, [(-rad * 1.1, 0, 0), (rad * 1.1, 0, 0)], [rad * .36] * 2, col)
        else:
            ring(g, rad, rad * .32, (0, 0, 0), col, "z")


def arc(cx, cy, rx, ry, a0, a1, n, z=0):
    return [(cx + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * rx, cy + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * ry, z) for i in range(n + 1)]


def watch(metal, light, dark, lid):
    r = root()
    t = grp(r, rot=(-14, 16, 0))
    cyl(t, .17, .05, (0, 0, 0), metal, rot=FWD)
    ring(t, .165, .017, (0, 0, .022), light, "z")
    cyl(t, .15, .012, (0, 0, .024), "cream", rot=FWD)
    for i in range(12):
        a = math.radians(30 * i)
        box(t, (.008 if i % 3 else .013, .024, .005), (math.sin(a) * .125, math.cos(a) * .125, .032), "ink", .001, (0, 0, -30 * i))
    for a, l, w in ((-55, .075, .013), (42, .108, .009)):
        g = grp(t, (0, 0, .036), (0, 0, a))
        box(g, (w, l, .005), (0, l / 2 - .01, 0), "black", .001)
    cyl(t, .014, .01, (0, 0, .038), light, rot=FWD)
    cyl(t, .02, .04, (0, .19, 0), metal)
    cyl(t, .026, .028, (0, .215, 0), light)
    ring(t, .032, .008, (0, .25, 0), metal, "z")
    if lid:
        g = grp(t, (.165, .02, .0), (0, -62, 0))
        cyl(g, .168, .016, (.168, 0, 0), metal, rot=FWD)
        ring(g, .158, .012, (.168, 0, .004), light, "z")
        cyl(g, .13, .012, (.168, 0, .006), dark, rot=FWD)
    chain(t, arc(-.13, .25, .13, .1, 170, -80, 13) if not lid else arc(-.12, .24, .12, .1, 165, -90, 13), metal, .021)
    return r


item("old_watch")(lambda: watch("silver", "steel_l", "silver_d", False))
item("q_pocket_watch")(lambda: watch("brass", "gold_l", "brass_d", True))


@item()
def silver_locket():
    r = root()
    h = chaikin(mirror([(0, .075), (.045, .125), (.105, .125), (.15, .07), (.14, -.01), (.07, -.1), (0, -.165)]))
    t = grp(r, (0, -.05, 0), (0, 10, 0))
    plate(t, h, .07, (0, 0, 0), "silver", .026)
    plate(t, [(x * .66, y * .66 - .002) for x, y in h], .02, (0, 0, .034), "silver_d", .007)
    ball(t, (.032, .032, .018), (0, .0, .046), "sapphire")
    ring(t, .024, .007, (0, .125, 0), "silver", "z")
    chain(r, arc(0, .26, .17, .19, -85, -360 - 95 + 0, 26), "silver", .021)
    return r


@item()
def gold_bar():
    r = root()
    t = grp(r, rot=(0, -28, 0))
    box(t, (.44, .13, .22), (0, .065, 0), "gold", .014, taper=.8)
    box(t, (.27, .008, .11), (0, .13, 0), "gold_l", .003)
    text(t, "999", .085, (0, .137, 0), "gold_d", (-90, 0, 0), .006)
    plate(r, star(.045, .28, 4), .008, (.17, .2, .16), "white", .001)
    return r


@item()
def brass_lighter():
    r = root()
    box(r, (.2, .22, .08), (0, .11, 0), "brass", .02)
    box(r, (.2, .012, .082), (0, .218, 0), "brass_d", .003)
    plate(r, star(.055), .01, (0, .11, .042), "gold_l", .002)
    box(r, (.13, .08, .055), (-.015, .255, 0), "silver", .008)
    for x in (-.05, -.015, .02):
        cyl(r, .009, .06, (x, .265, 0), "black", rot=FWD)
    cyl(r, .024, .03, (.05, .3, 0), "steel_d", rot=FWD)
    t = grp(r, (-.1, .225, 0), (0, 0, -72))
    box(t, (.2, .1, .08), (.1, .05, 0), "brass", .02)
    lathe(r, [(.012, 0), (.036, .035), (.034, .065), (.018, .11), (.003, .17)], (-.02, .3, 0), "ember")
    lathe(r, [(.006, 0), (.02, .03), (.018, .055), (.003, .1)], (-.015, .303, .025), "flame")
    return r


@item()
def vinyl_record():
    r = root()
    t = grp(r, rot=(-14, 8, 0))
    cyl(t, .2, .012, (-.13, 0, -.012), "black", rot=FWD)
    for q in (.18, .155, .13, .105):
        ring(t, q, .003, (-.13, 0, -.005), "steel_d", "z")
    cyl(t, .07, .014, (-.13, 0, -.01), "red", rot=FWD)
    cyl(t, .012, .018, (-.13, 0, -.008), "cream", rot=FWD)
    box(t, (.42, .42, .022), (.07, 0, .008), "teal", .005)
    cyl(t, .13, .006, (.07, .01, .02), "orange", rot=FWD)
    cyl(t, .085, .008, (.07, .01, .021), "yellow", rot=FWD)
    for i, h in enumerate((.05, .1, .07, .12, .06)):
        box(t, (.02, h, .006), (.13 - i * .03, .01, .027), "navy", .002)
    box(t, (.34, .035, .005), (.07, -.165, .02), "cream", .001)
    return r


@item()
def comic_book():
    r = root()
    t = grp(r, rot=(-16, 0, -9))
    box(t, (.33, .45, .016), (-.006, -.004, -.014), "paper", .003)
    box(t, (.33, .45, .01), (0, 0, 0), "yellow", .003)
    box(t, (.33, .085, .004), (0, .182, .005), "red", .001)
    text(t, "BANG", .085, (0, .182, .009), "white")
    plate(t, star(.17, .62, 11), .006, (0, -.045, .006), "orange", .001)
    plate(t, star(.125, .62, 11), .006, (0, -.045, .01), "white", .001)
    g = grp(t, (0, -.05, .016), (0, 0, -12))        # mask of the hero
    plate(g, chaikin([(-.09, .035), (0, .02), (.09, .035), (.08, -.025), (.03, -.032), (0, -.012), (-.03, -.032), (-.08, -.025)]), .012, (0, 0, 0), "blue", .003)
    for s in (-1, 1):
        ball(g, (.022, .013, .006), (s * .045, .004, .006), "white", (0, 0, -s * 14))
    return r


@item()
def silver_cutlery():
    r = root()
    f = grp(r, rot=(0, 0, 26))
    tube(f, [(0, -.26, 0), (0, -.1, 0), (0, .1, 0)], [.022, .011, .013], "silver", .5)
    plate(f, chaikin([(-.045, .13), (0, .09), (.045, .13), (.045, .19), (-.045, .19)], 1), .014, (0, 0, 0), "silver", .004)
    for i in range(4):
        box(f, (.011, .12, .012), (-.039 + i * .026, .235, 0), "silver", .004)
    s = grp(r, (0, 0, .03), (0, 0, -26))
    tube(s, [(0, -.26, 0), (0, -.1, 0), (0, .15, 0)], [.022, .011, .013], "silver", .5)
    ball(s, (.055, .08, .02), (0, .22, 0), "silver")
    ball(s, (.042, .065, .012), (0, .22, .013), "silver_d")
    k = grp(r, (0, 0, .06))
    tube(k, [(0, -.28, 0), (0, -.04, 0)], [.021, .017], "silver", .5)
    plate(k, chaikin([(-.02, -.04), (.024, -.04), (.028, .2), (.0, .3), (-.022, .26)], 1), .014, (0, 0, 0), "steel_l", .004)
    for y in (-.065, -.045, -.025):
        tube(r, [(-.075, y, .03), (0, y - .004, .09), (.075, y, .03)], [.009] * 3, "leather")
    for q in (-1, 1):
        tube(r, [(0, -.045, .095), (q * .05, -.01, .1), (q * .075, -.05, .1), (q * .01, -.05, .1)], [.008] * 4, "leather")
        tube(r, [(0, -.045, .095), (q * .03, -.1, .1), (q * .04, -.14, .095)], [.008] * 3, "leather")
    return r


@item()
def tin_robot():
    r = root()
    k = "red"
    box(r, (.22, .2, .14), (0, .23, 0), k, .02)
    box(r, (.17, .13, .13), (0, .41, 0), "silver_d", .02)
    for s in (-1, 1):
        cyl(r, .026, .02, (s * .04, .425, .065), "lamp", rot=FWD)
        ring(r, .028, .006, (s * .04, .425, .072), "steel_d", "z")
        cyl(r, .022, .03, (s * .098, .41, 0), k, rot=SIDE)
        cyl(r, .034, .1, (s * .06, .09, 0), "silver_d")
        box(r, (.085, .05, .14), (s * .06, .025, .015), k, .014)
        tube(r, [(s * .12, .29, 0), (s * .18, .25, .01), (s * .19, .17, .04)], [.026, .024, .024], "silver_d")
        ring(r, .026, .011, (s * .19, .14, .05), k, "z")
    box(r, (.08, .018, .01), (0, .37, .067), "black", .003)
    cyl(r, .01, .06, (0, .5, 0), "steel")
    ball(r, .02, (0, .535, 0), "yellow")
    cyl(r, .042, .012, (.035, .25, .071), "cream", rot=FWD)
    box(r, (.006, .035, .006), (.035, .262, .08), "red", .001, (0, 0, 30))
    for i, col in enumerate(("yellow", "green", "blue")):
        cyl(r, .013, .014, (-.055, .285 - i * .036, .07), col, rot=FWD)
    t = grp(r, (-.12, .22, -.04))
    cyl(t, .009, .07, (-.03, 0, 0), "gold", rot=SIDE)
    for s in (-1, 1):
        ring(t, .024, .008, (-.075, s * .026, 0), "gold", "z")
    return r


@item()
def pearl_necklace():
    r = root()
    n = 27
    for i in range(n):
        a = math.radians(100 + 340 * i / (n - 1))
        k = .021 + .013 * (1 - abs(i / (n - 1) * 2 - 1))
        ball(r, k, (math.cos(a) * .2, math.sin(a) * .22 + (.0 if math.sin(a) > 0 else math.sin(a) * .03), 0), "pearl")
    ball(r, (.05, .06, .035), (0, -.33, 0), "sapphire")
    ring(r, .052, .01, (0, -.33, .0), "gold", "z")
    ring(r, .014, .006, (0, -.272, 0), "gold", "z")
    ball(r, (.022, .016, .016), (.0, .225, 0), "gold")
    return r


@item()
def old_painting():
    r = root()
    t = grp(r, rot=(-6, 0, 0))
    w, h = .56, .4
    box(t, (w - .06, h - .06, .02), (0, 0, 0), "#8CC4DC", .002)
    ball(t, (.032, .032, .004), (-.13, .1, .011), "flame")
    for pts, col, z in (([(-.25, -.02), (-.14, .09), (-.05, .0), (.06, .13), (.17, .02), (.25, .06), (.25, -.1), (-.25, -.1)], "#6E88A8", .012),
                        ([(-.25, -.03), (-.1, .02), (.05, -.05), (.25, .0), (.25, -.17), (-.25, -.17)], "#6E9A55", .015), ([(-.25, -.1), (-.02, -.06), (.25, -.12), (.25, -.17), (-.25, -.17)], "#4C7A45", .018)):
        plate(t, pts, .004, (0, 0, z), col, .0005)
    plate(t, chaikin([(.02, -.05), (.05, -.055), (.0, -.11), (.07, -.17), (-.05, -.17), (-.05, -.11)]), .004, (0, 0, .021), "#79B7D6", .0005)
    plate(t, rrect(w + .03, h + .03, .01), .05, (0, 0, .005), "gold", .014, holes=[rrect(w - .075, h - .075, .004)])
    plate(t, rrect(w - .04, h - .04, .006), .03, (0, 0, .022), "gold_l", .005, holes=[rrect(w - .075, h - .075, .004)])
    for sx in (-1, 1):
        for sy in (-1, 1):
            ball(t, (.04, .04, .026), (sx * w * .49, sy * h * .485, .018), "gold_l")
    for s in (-1, 1):
        ball(t, (.055, .026, .022), (0, s * h * .5, .02), "gold_l")
    return r


@item()
def jeweled_egg():
    r = root()
    lathe(r, [(.02, .1), (.09, .12), (.14, .18), (.158, .26), (.145, .34), (.1, .43), (.05, .475), (.005, .49)], (0, 0, 0), "ruby")
    for y, q in ((.2, .15), (.32, .152)):
        lathe(r, [(q, -.012), (q + .012, -.008), (q + .012, .008), (q, .012)], (0, y, 0), "gold")
    for i in range(6):
        a = math.radians(60 * i + 22)
        for q0, y0, q1, y1 in ((.15, .335, .02, .488), (.15, .19, .06, .11)):
            pipe(r, [(math.sin(a) * (q0 + (q1 - q0) * u ** 2.2 + .004), y0 + (y1 - y0) * u, math.cos(a) * (q0 + (q1 - q0) * u ** 2.2 + .004)) for u in (0, .25, .5, .75, 1)], .0075, "gold")
        b = a + math.radians(30)
        ball(r, (.03, .034, .03), (math.sin(b) * .152, .26, math.cos(b) * .152), "diamond" if i % 2 else "emerald")
        ball(r, .013, (math.sin(a) * .16, .26, math.cos(a) * .16), "pearl")
    ball(r, .026, (0, .505, 0), "gold")
    cross(r, .055, (0, .55, 0), "gold", .014)
    cyl(r, .05, .02, (0, .105, 0), "gold")
    for i in range(3):
        a = math.radians(120 * i + 22)
        tube(r, [(math.sin(a) * .04, .1, math.cos(a) * .04), (math.sin(a) * .11, .07, math.cos(a) * .11), (math.sin(a) * .1, .015, math.cos(a) * .1)], [.013, .012, .014], "gold")
        ball(r, .02, (math.sin(a) * .1, .012, math.cos(a) * .1), "gold_l")
    ring(r, .075, .008, (0, .055, 0), "gold")
    return r


# ---------------------------------------------------------------- quest items: books and papers

def label(t, w, h, y, col="cream", rows=2, ink="ink"):
    box(t, (w, h, .006), (0, y, .003), col, .002)
    for i in range(rows):
        box(t, (w * (.7 - .2 * i), h * .11, .004), (0, y + h * (.18 - .32 * i), .008), ink, .001)


@item()
def q_supply_ledger():
    r, t = book("#A87440", strap="leather_d", corners="brass")
    label(t, .16, .11, .07)
    return r


@item()
def q_nurse_logbook():
    r, t = book("#4E7FA8", ribbon="red")
    cyl(t, .075, .008, (0, .05, .003), "white", rot=FWD)
    cross(t, .095, (0, .05, .01), "red")
    lines(t, (-.08, -.11), -.07, .07, "white", .003)
    return r


@item()
def q_smuggler_book():
    r, t = book("#3F7A4C", strap="black", corners="brass_d")
    pipe(t, [(.0, .11, .008), (.0, -.03, .008)], .009, "gold")        # anchor
    ring(t, .018, .007, (0, .128, .008), "gold", "z")
    tube(t, [(-.06, .01, .008), (-.045, -.03, .008), (0, -.045, .008), (.045, -.03, .008), (.06, .01, .008)], [.008] * 5, "gold")
    tube(t, [(-.035, .085, .008), (.035, .085, .008)], [.008] * 2, "gold")
    return r


@item()
def q_red_notebook():
    r = root()
    t = grp(r, rot=(-22, 0, -9))
    box(t, (.29, .4, .045), (0, 0, -.03), "paper", .004)
    box(t, (.31, .42, .014), (0, 0, -.004), "red", .014)
    box(t, (.31, .42, .014), (0, 0, -.058), "red", .014)
    for i in range(9):
        ring(grp(t, (.15, -.17 + i * .0425, -.03)), .037, .006, (0, 0, 0), "silver")
    box(t, (.02, .425, .075), (-.1, 0, -.03), "black", .005)
    label(t, .15, .09, .08)
    return r


@item()
def q_stolen_list():
    r, t = book("#3B3E45", strap="red_d")
    label(t, .17, .13, .07)
    seal(t, (.04, -.1, .008))
    return r


@item()
def q_class_register():
    r, t = book("#456A9C", corners="cream")
    text(t, "ABC", .1, (0, .07, .006), "white")
    lines(t, (-.02, -.05), -.08, .08, "white", .003)
    p = grp(t, (-.2, -.04, -.02), (0, 0, 8))
    cyl(p, .015, .26, (0, 0, 0), "yellow", n=6)
    cyl(p, .015, .04, (0, -.15, 0), "wood_l", r2=.013)
    lathe(p, [(.003, -.205), (.015, -.165)], (0, 0, 0), "wood_l")
    cyl(p, .016, .03, (0, .145, 0), "pink")
    return r


@item()
def q_name_book():
    r, t = book("#5A4636", strap="leather")
    ball(t, (.036, .03, .01), (-.01, .02, .006), "cream")
    for x, y in ((-.045, .058), (-.022, .08), (.008, .08), (.031, .058)):
        ball(t, (.012, .017, .009), (x - .003, y, .006), "cream")
    lines(t, (-.07, -.1), -.08, .07, "cream", .003)
    return r


@item()
def q_halden_log():
    r, t = book("#7A4A2A", corners="brass", ribbon="blue")
    ring(t, .075, .009, (0, .05, .006), "gold", "z")
    ring(t, .022, .007, (0, .05, .006), "gold", "z")
    for i in range(8):
        a = math.radians(45 * i)
        tube(t, [(math.cos(a) * .022, .05 + math.sin(a) * .022, .006), (math.cos(a) * .1, .05 + math.sin(a) * .1, .006)], [.006, .008], "gold")
    lines(t, (-.1, -.13), -.06, .06, "gold", .003)
    return r


@item()
def q_shipping_papers():
    r = root()
    t = grp(r, rot=(-18, 0, -9))
    box(t, (.34, .45, .022), (0, 0, -.012), "wood", .01)
    box(t, (.3, .38, .012), (0, -.015, .006), "white", .002)
    box(t, (.29, .37, .006), (.008, -.022, .014), "paper", .002)
    box(t, (.13, .04, .03), (0, .2, .012), "steel_l", .008)
    cyl(t, .018, .03, (0, .222, .015), "steel", rot=SIDE)
    box(t, (.055, .045, .004), (.095, .1, .019), "orange", .001)
    lines(t, (.115, .085), -.11, .05, z=.019)
    for i, y in enumerate((.02, -.03, -.08)):
        box(t, (.022, .022, .004), (.105, y, .019), "green", .001)
        box(t, (.15 - .02 * i, .009, .004), (.0, y, .019), "ink", .001)
    seal(t, (-.08, -.15, .02), "blue", .036)
    return r


def letter(col="cream"):
    r = root()
    t = grp(r, rot=(-16, 0, -8))
    box(t, (.44, .29, .018), (0, 0, 0), col, .004)
    return r, t


@item()
def q_final_notice():
    r, t = letter("white")
    for i in range(11):
        for s in (-1, 1):
            box(t, (.026, .018, .02), (-.2 + i * .04, s * .137, .001), "red" if i % 2 else "blue", .001, (0, 0, 20))
    for s in (-1, 1):
        tube(t, [(s * .205, .125, .01), (0, -.02, .012)], [.004, .004], "paper_d")
    g = grp(t, (0, -.01, .014), (0, 0, 0))
    plate(g, [(0, .085), (.085, -.06), (-.085, -.06)], .012, (0, 0, 0), "red", .006)
    box(g, (.014, .055, .006), (0, .008, .009), "white", .001)
    box(g, (.014, .014, .006), (0, -.042, .009), "white", .001)
    return r


@item()
def q_captain_iou():
    r, t = paper()
    text(t, "IOU", .125, (0, .125, .01), "ink")
    lines(t, (.04, .01, -.02, -.05), z=.009)
    pipe(t, [(.1, -.12, .01), (.07, -.09, .01), (.055, -.135, .01), (.03, -.1, .01), (.01, -.13, .01), (-.03, -.11, .01)], .005, "blue_d")
    seal(t, (-.09, -.14, .012))
    return r


@item()
def q_patrol_plan():
    r = root()
    t = grp(r, rot=(-20, 0, -7))
    for i in range(3):
        g = grp(t, (.165 - i * .165, 0, 0), (0, (14, -14, 14)[i], 0))
        box(g, (.17, .38, .01), (0, 0, 0), ("#DCD2A6", "#E8DFB8", "#DCD2A6")[i], .001)
        if i == 0:
            plate(g, chaikin([(-.07, .03), (.06, .06), (.07, .16), (-.04, .165)]), .004, (0, 0, .006), "#9DB878", .0005)
        if i == 2:
            plate(g, chaikin([(-.07, -.17), (.05, -.165), (.07, -.05), (-.03, -.03), (-.08, -.08)]), .004, (0, 0, .006), "#8FBFD0", .0005)
        if i == 1:
            plate(g, chaikin([(-.06, -.15), (.03, -.16), (.05, -.08), (-.03, -.06)]), .004, (0, 0, .006), "#9DB878", .0005)
    for a, b in (((.21, -.12), (.17, -.07)), ((.15, -.05), (.1, -.01)), ((.075, .0), (.02, .02)), ((-.005, .03), (-.05, .06)), ((-.075, .075), (-.11, .09))):
        tube(t, [(*a, .032), (*b, .032)], [.008, .008], "red")
    for k in (45, -45):
        g = grp(t, (-.16, .11, .036), (0, 0, k))
        box(g, (.075, .018, .008), (0, 0, 0), "red", .002)
    ring(t, .024, .008, (.22, -.14, .032), "blue", "z")
    return r


def scroll(ribbon, col="paper"):
    r = root()
    t = grp(r, rot=(0, 0, 38))
    cyl(t, .062, .46, (0, 0, 0), col)
    for s in (-1, 1):
        cyl(t, .064, .012, (0, s * .222, 0), "paper_d")
        for q in (.044, .026):
            ring(t, q, .004, (0, s * .231, 0), "paper_d")
    plate(t, [(0, -.225), (.09, -.22), (.1, .0), (.085, .225), (0, .225)], .01, (.02, 0, .045), col, .003, (0, 24, 0))
    cyl(t, .067, .035, (0, 0, 0), ribbon)
    return r, t


@item()
def q_foreman_dispatch():
    r, t = scroll("red")
    g = grp(t, (0, 0, 0), (0, FRONT, 0))
    seal(g, (0, 0, .074), "wax", .05)
    gearwheel(g, .024, 8, .008, (0, 0, .088), "red", .4)
    return r


def curled(col="paper"):
    """Sheet with rolled ends."""
    r = root()
    t = grp(r, rot=(-14, 0, -8))
    box(t, (.32, .38, .01), (0, 0, 0), col, .002)
    for s in (-1, 1):
        cyl(t, .032, .325, (0, s * .195, .018), col, rot=SIDE)
        cyl(t, .018, .33, (0, s * .195, .018), "paper_d", rot=SIDE)
    return r, t


@item()
def q_song_list():
    r, t = curled()
    for y in (.09, -.02):
        for k in range(4):
            box(t, (.26, .004, .003), (0, y + k * .017, .006), "ink", .0005)
        for x, dy in ((.09, 0), (.03, .02), (-.03, .008), (-.09, .028)):
            ball(t, (.013, .01, .005), (x, y + dy, .009), "ink", (0, 0, 20))
            box(t, (.004, .05, .004), (x - .011, y + dy + .025, .009), "ink", .0005)
    lines(t, (-.07, -.1), z=.007)
    ring(t, .036, .006, (-.08, -.12, .008), "red", "z")
    return r


@item()
def q_berth_order():
    r, t = paper()
    pipe(t, [(0, .155, .01), (0, .03, .01)], .009, "navy")
    ring(t, .017, .007, (0, .17, .01), "navy", "z")
    tube(t, [(-.055, .07, .01), (-.04, .035, .01), (0, .022, .01), (.04, .035, .01), (.055, .07, .01)], [.008] * 5, "navy")
    tube(t, [(-.03, .135, .01), (.03, .135, .01)], [.008] * 2, "navy")
    lines(t, (-.03, -.06, -.09), z=.009)
    text(t, "1", .1, (.09, -.145, .01), "navy")
    seal(t, (-.085, -.145, .012), "blue", .042)
    return r


# ---------------------------------------------------------------- quest items: things

@item()
def q_badge():
    r = root()
    t = grp(r, rot=(-8, 10, 0))
    o = chaikin(mirror([(0, .2), (.06, .175), (.13, .2), (.17, .13), (.165, -.02), (.11, -.13), (0, -.2)]))
    plate(t, o, .035, (0, 0, 0), "gold", .012)
    plate(t, [(x * .82, y * .82) for x, y in o], .012, (0, 0, .019), "blue_d", .004)
    plate(t, star(.1), .018, (0, .01, .03), "gold_l", .005)
    cyl(t, .03, .014, (0, .01, .04), "blue_d", rot=FWD)
    return r


@item()
def q_dog_tag():
    r = root()
    t = grp(r, (0, -.08, 0), (0, 14, -10))
    o = chaikin([(-.13, .035), (-.13, .085), (-.075, .095), (-.055, .04), (.055, .04), (.075, .095), (.13, .085), (.13, .035), (.085, 0), (.13, -.035), (.13, -.085), (.075, -.095), (.055, -.04), (-.055, -.04), (-.075, -.095), (-.13, -.085), (-.13, -.035), (-.085, 0)])
    plate(t, [(x * 1.25, y * 1.25) for x, y in o], .028, (0, 0, 0), "silver", .009)
    text(t, "REX", .075, (0, 0, .016), "ink")
    ring(t, .03, .008, (0, .075, 0), "steel_l", "z")
    tube(r, [(-.02, .0, 0), (-.13, .13, 0), (-.08, .25, 0), (.05, .25, 0), (.1, .13, 0), (.0, .0, 0)], [.014] * 6, "red", .5)
    return r


def crate(w, h, d, wood="wood_l", frame="wood"):
    r = root()
    box(r, (w * .97, h * .97, d * .97), (0, h / 2, 0), wood, .006)
    for i in range(1, 4):
        box(r, (w * .98, .006, d * .98), (0, h * i / 4, 0), "wood_d", .001)
    for x in (-1, 1):
        for z in (-1, 1):
            box(r, (.045, h, .045), (x * (w / 2 - .012), h / 2, z * (d / 2 - .012)), frame, .006)
    for y in (.022, h - .022):
        for z in (-1, 1):
            box(r, (w, .044, .02), (0, y, z * (d / 2 + .004)), frame, .005)
        for x in (-1, 1):
            box(r, (.02, .044, d), (x * (w / 2 + .004), y, 0), frame, .005)
    return r


@item()
def q_dispatch_crate():
    r = crate(.44, .28, .28)
    box(r, (.45, .025, .29), (0, .29, 0), "wood", .006)
    for x in (-.11, .11):
        box(r, (.035, .31, .315), (x, .152, 0), "steel_d", .004)
    seal(r, (0, .15, .165), "wax", .055)
    plate(r, star(.026), .008, (0, .15, .18), "red", .001)
    return r


@item()
def q_icon_crate():
    r = crate(.4, .2, .26)
    box(r, (.36, .01, .22), (0, .196, 0), "leather_d", .002)
    t = grp(r, (.01, .3, -.02), (-10, 0, 7))
    box(t, (.24, .32, .03), (0, 0, 0), "gold", .008)
    box(t, (.19, .27, .01), (0, 0, .014), "red_d", .002)
    ring(t, .056, .01, (0, .045, .022), "gold_l", "z")
    cyl(t, .052, .006, (0, .045, .019), "gold", rot=FWD)
    ball(t, (.032, .04, .012), (0, .04, .026), "skin")
    plate(t, chaikin([(-.08, -.13), (.08, -.13), (.055, -.01), (-.055, -.01)]), .01, (0, 0, .021), "blue", .003)
    for i in range(12):
        a = i * 2.4
        tube(r, [(math.cos(a) * .13, .2, math.sin(a) * .08), (math.cos(a) * .17, .225, math.sin(a) * .1), (math.cos(a + .6) * .19, .205, math.sin(a + .5) * .13)], [.006] * 3, "yellow" if i % 2 else "tan")
    return r


@item()
def q_ammo_case():
    r = root()
    k = "#66713F"
    box(r, (.42, .24, .2), (0, .12, 0), k, .014)
    box(r, (.44, .06, .22), (0, .265, 0), shade(k, .85), .014)
    for y in (.05, .19):
        box(r, (.424, .012, .204), (0, y, 0), shade(k, .7), .004)
    text(r, "5.56", .085, (0, .12, .103), "yellow")
    box(r, (.03, .12, .05), (.215, .22, 0), "steel_d", .008)
    pipe(r, [(-.09, .29, 0), (-.085, .345, 0), (.085, .345, 0), (.09, .29, 0)], .014, "steel_d", soft=False)
    seal(r, (-.13, .22, .115), "wax", .036)
    return r


@item()
def q_cooler_box():
    r = root()
    box(r, (.44, .22, .26), (0, .11, 0), "blue", .025)
    box(r, (.445, .03, .265), (0, .2, 0), "white", .01)
    box(r, (.46, .08, .28), (0, .255, 0), "white", .025)
    tube(r, [(-.22, .22, .0), (-.24, .36, .0), (.24, .36, .0), (.22, .22, .0)], [.013] * 4, "steel_l")
    box(r, (.06, .06, .02), (0, .22, .14), "steel_l", .006)
    for a in (0, 60, 120):       # snow flake
        g = grp(r, (0, .1, .134), (0, 0, a))
        box(g, (.012, .13, .008), (0, 0, 0), "white", .002)
        for s in (-1, 1):
            for q in (-1, 1):
                b = grp(g, (0, s * .042, 0), (0, 0, q * 50 * s))
                box(b, (.009, .036, .008), (0, s * .016, 0), "white", .002)
    return r


@item()
def q_morning_tape():
    r = root()
    t = grp(r, rot=(-18, 0, -8))
    box(t, (.44, .28, .045), (0, 0, 0), "cream", .014)
    box(t, (.38, .17, .01), (0, .03, .021), "orange", .003)
    box(t, (.38, .045, .004), (0, .09, .026), "white", .001)
    box(t, (.24, .006, .004), (0, .09, .029), "ink", .001)
    box(t, (.22, .07, .008), (0, .01, .025), "dark", .01)
    for s in (-1, 1):
        cyl(t, .027, .01, (s * .075, .01, .029), "white", rot=FWD)
        for a in (0, 60, 120):
            box(t, (.03, .006, .012), (s * .075, .01, .029), "dark", .001, (0, 0, a))
    plate(t, [(-.13, -.14), (.13, -.14), (.11, -.085), (-.11, -.085)], .055, (0, 0, 0), "tan", .004)
    for x in (-.06, .06):
        cyl(t, .011, .06, (x, -.115, 0), "dark", rot=FWD)
    ball(t, (.024, .024, .004), (-.155, .09, .026), "yellow")
    return r


# ---------------------------------------------------------------- keys

def tag(r, kind, col, sign=None):
    """Tag on the ring, hanging to the right of the head."""
    t = grp(r, (-.17, .1, .012), (0, 0, 22))
    ring(t, .016, .005, (0, .02, 0), "steel_l", "z")
    if kind == "disc":
        plate(t, disc(.07), .02, (0, -.06, 0), col, .006, holes=[disc(.01, 14, 0, .055)])
    else:
        plate(t, chaikin([(-.055, -.17), (.055, -.17), (.055, -.03), (.022, .005), (-.022, .005), (-.055, -.03)], 1), .018, (0, 0, 0), col, .005, holes=[disc(.01, 14, 0, -.018)])
    s = grp(t, (0, -.062 if kind == "disc" else -.095, .013))
    light = "white" if col not in ("cream", "white", "tan", "yellow") else "ink"
    if sign == "cross":
        cross(s, .07, (0, 0, 0), light)
    elif sign == "star":
        plate(s, star(.04), .006, (0, 0, 0), light, .001)
    elif sign == "bolt":
        bolt_sign(s, .085, (0, 0, 0), light)
    elif sign == "mail":
        box(s, (.072, .048, .006), (0, 0, 0), light, .002)
        for q in (-1, 1):
            tube(s, [(q * .034, .02, .005), (0, -.004, .005)], [.004, .004], col)
    elif sign == "flake":
        for a in (0, 60, 120):
            box(s, (.009, .078, .006), (0, 0, 0), light, .001, (0, 0, a))
    elif sign == "anchor":
        tube(s, [(0, .034, 0), (0, -.03, 0)], [.006, .006], light)
        tube(s, [(-.03, -.008, 0), (0, -.034, 0), (.03, -.008, 0)], [.006] * 3, light)
        tube(s, [(-.018, .018, 0), (.018, .018, 0)], [.006] * 2, light)
    elif sign == "gear":
        gearwheel(s, .04, 8, .006, (0, 0, 0), light, .4)
    elif sign == "plane":
        plate(s, [(0, .045), (.009, .015), (.042, -.008), (.042, -.018), (.009, -.008), (.007, -.03), (.018, -.04), (-.018, -.04), (-.007, -.03), (-.009, -.008), (-.042, -.018), (-.042, -.008), (-.009, .015)], .006, (0, 0, 0), light, .0008)
    elif sign == "flame":
        plate(s, chaikin([(0, .044), (.02, .012), (.03, -.012), (.016, -.036), (-.016, -.036), (-.03, -.01), (-.014, .008)]), .006, (0, 0, 0), light, .001)
    elif sign:
        text(s, sign, .062 if len(sign) < 3 else .042, (0, 0, 0), light)


def keyring(r):
    ring(grp(r, (-.05, .2, 0), (0, 30, 0)), .08, .009, (0, 0, 0), "steel_l", "z")


def flat_key(col, kind=None, tcol=None, sign=None, metal="silver"):
    r = root()
    keyring(r)
    t = grp(r, (0, .02, 0), (0, 0, -32))
    plate(t, [(-.03, .02), (-.03, -.28), (-.008, -.31), (.016, -.29), (.016, -.265), (.034, -.25), (.02, -.23), (.034, -.205), (.018, -.185), (.034, -.16), (.02, -.14), (.034, -.115), (.03, -.09), (.03, .02)], .022, (0, 0, 0), metal, .004)
    box(t, (.012, .27, .026), (-.008, -.12, 0), "silver_d", .002)
    plate(t, chaikin([(-.085, .0), (.085, .0), (.1, .1), (.06, .175), (-.06, .175), (-.1, .1)]), .042, (0, 0, 0), col, .014, holes=[chaikin(rrect(.07, .032, .014, cy=.13), 1)])
    plate(t, chaikin([(-.055, .025), (.055, .025), (.06, .085), (-.06, .085)]), .046, (0, 0, 0), shade_of(col), .005)
    if kind:
        tag(r, kind, tcol, sign)
    return r


def shade_of(col):
    return shade(col, 1.25) if col[0] == "#" else col


def old_key(metal, dark, kind=None, tcol=None, sign=None, fancy=False):
    r = root()
    keyring(r)
    t = grp(r, (0, .0, 0), (0, 0, -32))
    if fancy:
        for a in (0, 90, 180):
            x, y = math.cos(math.radians(a)) * .055, .13 + math.sin(math.radians(a)) * .055
            ring(t, .04, .015, (x, y, 0), metal, "z")
        ball(t, (.022, .022, .018), (0, .125, 0), dark)
    else:
        ring(t, .072, .019, (0, .12, 0), metal, "z")
    cyl(t, .02, .34, (0, -.12, 0), metal)
    for y, q in ((.03, .032), (-.0, .028), (-.225, .027)):
        cyl(t, q, .018, (0, y, 0), dark)
    plate(t, [(.0, -.17), (.095, -.17), (.095, -.2), (.06, -.2), (.06, -.215), (.095, -.215), (.095, -.262), (.065, -.262), (.065, -.245), (.035, -.245), (.035, -.262), (0, -.262)], .024, (0, 0, 0), metal, .004)
    ball(t, .022, (0, -.29, 0), metal)
    if kind:
        tag(r, kind, tcol, sign)
    return r


for _id, _a in {"valeria_store_key": ("#C9772E", "tag", "cream", "24"), "suburbs_office_key": ("#3F74B8", "tag", "cream", "7"), "suburbs_pharmacy_key": ("#3E9A57", "disc", "green", "cross"),
                "fields_workshop_key": ("#6F767C", "disc", "orange", "gear"), "fields_flight_key": ("#C93E36", "tag", "red", "plane"), "industrial_locker_key": ("#3A3F45", "disc", "gold", "12"),
                "industrial_scrap_key": ("#3A3F45", "tag", "rust_l", "gear"), "depot_keeper_key": ("#4A4038", "disc", "orange", "1"), "depot_post_key": ("#D8A62C", "tag", "yellow", "mail"),
                "harbor_office_key": ("#2F9A96", "disc", "navy", "anchor"), "harbor_pawn_key": ("#44464F", "disc", "purple", "star"), "forest_ski_key": ("#5AA3D6", "tag", "blue", "flake"),
                "checkpoint_hotel_key": ("#8A55B0", "tag", "purple", "64")}.items():
    item(_id)(lambda a=_a: flat_key(*a))
for _id, _a in {"valeria_barn_key": ("rust_l", "rust", "tag", "wood_l"), "valeria_chapel_key": ("gold", "ruby", None, None, None, True), "quarry_powder_key": ("steel", "steel_d", "tag", "red", "flame"),
                "quarry_pay_key": ("gold_l", "emerald", "disc", "green_d", "star", True), "harbor_stilt_key": ("steel_l", "steel", "tag", "teal", "anchor"), "oldtown_archive_key": ("silver", "sapphire", "tag", "cream", "A-Z", True),
                "oldtown_mint_key": ("copper", "gold", "disc", "gold", "star", True), "forest_cache_key": ("olive", "olive_d", "tag", "leather", "X"), "checkpoint_exchange_key": ("green", "gold", "disc", "gold", "bolt", True)}.items():
    item(_id)(lambda a=_a: old_key(*a))


@item()
def foreman_key():
    r = old_key("steel_l", "orange", "disc", "yellow", "gear")
    t = r.children[1]
    gearwheel(t, .105, 10, .03, (0, .12, -.002), "orange", .62)
    return r


def card(col, stripe, sign, sign_col):
    r = root()
    t = grp(r, rot=(-20, 0, -14))
    plate(t, chaikin(rrect(.42, .27, .03), 1), .02, (0, 0, 0), col, .005)
    box(t, (.418, .045, .006), (0, .085, .009), stripe, .001)
    plate(t, chaikin(rrect(.075, .06, .012), 1), .008, (.13, .0, .012), "gold", .002)
    for y in (-.012, .012):
        box(t, (.07, .003, .004), (.13, y, .017), "gold_d", .0005)
    lines(t, (-.065, -.095), .0, .165, "ink" if col == "white" else "white", .011, .012)
    g = grp(t, (-.115, -.03, .012))
    if sign == "bolt":
        cyl(g, .062, .006, (0, 0, 0), "yellow", rot=FWD)
        bolt_sign(g, .1, (0, 0, .006), sign_col)
    else:
        plate(g, chaikin(mirror([(0, .06), (.05, .045), (.05, -.01), (0, -.065)])), .008, (0, 0, 0), sign_col, .002)
        plate(g, star(.032), .008, (0, 0, .006), col, .001)
    return r


item("control_keycard")(lambda: card("white", "blue", "bolt", "black"))
item("checkpoint_bunker_card")(lambda: card("red", "black", "shield", "white"))


@item()
def villa_safe_code():
    r, t = paper(.36, .3, "yellow", rot=(-18, 0, -8))
    text(t, "4 7 1 9", .1, (0, .03, .01), "ink")
    tube(t, [(-.12, -.04, .01), (0, -.05, .01), (.12, -.035, .01)], [.006] * 3, "red")
    lines(t, (-.09,), -.06, .06)
    box(t, (.12, .05, .008), (0, .15, .004), "cream", .001, (0, 0, 4))
    return r


# ---------------------------------------------------------------- blueprints: white drawing on a half unrolled blue sheet

def blueprint(draw, band="orange"):
    r = root()
    t = grp(r, rot=(-16, 0, -8))
    w, h = .46, .38
    box(t, (w, h, .01), (0, 0, 0), "bp", .002)
    for i in range(1, 9):
        box(t, (.0025, h * .96, .002), (-w / 2 + i * w / 9, 0, .0055), "bp_d", .0003)
    for i in range(1, 8):
        box(t, (w * .97, .0025, .002), (0, -h / 2 + i * h / 8, .0055), "bp_d", .0003)
    cyl(t, .038, h + .012, (w / 2 + .012, 0, .024), "bp")
    cyl(t, .024, h + .02, (w / 2 + .012, 0, .024), "bp_d")
    cyl(t, .04, .035, (w / 2 + .012, .1, .024), band)
    cyl(t, .02, h + .008, (-w / 2, 0, .014), "bp")

    def ln(pts, rad=.0065, closed=False):
        pts = [(x, y, .009) for x, y in pts]
        pipe(t, pts + ([pts[0]] if closed else []), rad, "bp_l", soft=False)

    def ci(x, y, q, rad=.0065):
        ring(t, q, rad, (x, y, .009), "bp_l", "z")
    draw(ln, ci)
    return r


def _molotov(ln, ci):
    ln([(-.06, -.14), (.06, -.14), (.06, .0), (.022, .05), (.022, .1), (-.022, .1), (-.022, .05), (-.06, .0)], closed=True)
    ln([(-.06, -.03), (.06, -.03)], .005)
    ln([(0, .1), (.03, .125), (.018, .15), (0, .175), (-.022, .145), (-.02, .12), (0, .1)])


def _crossbow(ln, ci):
    ln([(-.17, .012), (.12, .012), (.18, -.03), (.18, -.07), (.1, -.03), (-.17, -.018)], closed=True)
    ln([(-.09, .15), (-.13, .09), (-.145, .0), (-.13, -.09), (-.09, -.15)], .009)
    ln([(-.09, .15), (.04, .0), (-.09, -.15)], .004)
    ln([(.05, -.02), (.07, -.09), (.095, -.085), (.085, -.03)])


def _tripwire(ln, ci):
    ci(.09, -.02, .062)
    ci(.09, -.02, .025)
    ln([(.05, -.07), (.02, -.13)])
    ln([(.13, -.07), (.16, -.13)])
    ln([(.03, .0), (-.17, .03)], .004)
    ln([(-.17, .07), (-.17, -.13)], .009)
    ln([(.09, .042), (.09, .11)])
    ci(.09, .125, .014)


def _suppressor(ln, ci):
    ln([(-.17, .05), (.13, .05), (.13, -.05), (-.17, -.05)], closed=True)
    ln([(.13, .026), (.18, .026), (.18, -.026), (.13, -.026)])
    for i in range(5):
        ln([(-.12 + i * .05, .05), (-.145 + i * .05, -.05)], .0045)
    ln([(-.17, .1), (.18, .1)], .004)
    ln([(-.17, .085), (-.17, .115)], .004)
    ln([(.18, .085), (.18, .115)], .004)


def _ghillie(ln, ci):
    ln([(-.045, .1), (-.03, .15), (.03, .15), (.045, .1), (.03, .065), (-.03, .065)], closed=True)
    ln([(-.045, .09), (-.11, -.05), (-.14, -.12), (-.1, -.1), (-.075, -.15), (-.04, -.11), (0, -.155), (.04, -.11), (.075, -.15), (.1, -.1), (.14, -.12), (.11, -.05), (.045, .09)])
    for x, y in ((-.05, .0), (.0, .03), (.05, -.0), (-.03, -.06), (.03, -.06)):
        ln([(x - .015, y), (x, y - .035), (x + .015, y)], .0045)


def _drum(ln, ci):
    ln([(-.18, .055), (-.04, .055), (-.04, .075), (.09, .075), (.09, .055), (.18, .035), (.18, -.045), (.1, .0), (-.04, .01), (-.04, .03), (-.18, .03)], closed=True)
    ci(.01, -.055, .058)
    ci(.01, -.055, .02)
    ln([(.085, .0), (.1, -.075), (.125, -.07), (.115, -.005)])


def _rig(ln, ci):
    ln([(-.045, .16), (-.09, .16), (-.095, .08), (-.125, .05), (-.125, -.13), (.125, -.13), (.125, .05), (.095, .08), (.09, .16), (.045, .16), (.035, .1), (-.035, .1)], closed=True)
    for x in (-.075, 0, .075):
        ln([(x - .027, -.1), (x + .027, -.1), (x + .027, -.02), (x - .027, -.02)], .005, True)
    ln([(-.07, .06), (.07, .06)], .005)
    ln([(-.07, .03), (.07, .03)], .005)


def _thermal(ln, ci):
    ln([(-.09, .08), (.12, .08), (.12, -.06), (-.09, -.06)], closed=True)
    ln([(-.09, .065), (-.16, .085), (-.16, -.065), (-.09, -.045)])
    ln([(.12, .045), (.165, .045), (.165, -.025), (.12, -.025)])
    ln([(-.06, -.06), (-.06, -.1), (.09, -.1), (.09, -.06)])
    ci(.015, .01, .035)
    ln([(.015, .03), (.015, -.01)], .004)
    ln([(-.005, .01), (.035, .01)], .004)


def _mule(ln, ci):
    ln([(-.1, .16), (.1, .16), (.1, -.15), (-.1, -.15)], .009, True)
    ln([(-.075, .015), (.075, .015), (.075, -.12), (-.075, -.12)], closed=True)
    ln([(-.075, .12), (.075, .12), (.075, .035), (-.075, .035)], closed=True)
    ln([(-.045, -.03), (.045, -.03), (.045, -.09), (-.045, -.09)], .005, True)
    ln([(-.1, -.15), (-.15, -.15)], .009)
    ln([(.1, -.15), (.15, -.15)], .009)


def _longshot(ln, ci):
    ln([(-.19, .012), (-.02, .012), (-.02, .03), (.09, .03), (.19, .01), (.19, -.05), (.1, -.03), (-.02, -.03), (-.02, -.012), (-.19, -.012)], closed=True)
    ln([(-.04, .055), (.08, .055), (.08, .085), (-.04, .085)], .006, True)
    ln([(.0, -.03), (.0, -.08), (.035, -.08), (.035, -.03)])
    ln([(.075, -.03), (.09, -.09), (.115, -.085), (.105, -.03)])
    ln([(-.11, -.012), (-.14, -.1)])
    ln([(-.11, -.012), (-.08, -.1)])


for _id, _d, _b in (("bp_molotov", _molotov, "orange"), ("bp_crossbow", _crossbow, "wood_l"), ("bp_tripwire", _tripwire, "red"), ("bp_suppressor", _suppressor, "steel_l"), ("bp_ghillie", _ghillie, "lime"),
                    ("bp_drum_mag", _drum, "yellow"), ("bp_assault_rig", _rig, "teal"), ("bp_thermal", _thermal, "ember"), ("bp_mule_frame", _mule, "gold"), ("bp_longshot", _longshot, "purple")):
    item(_id)(lambda d=_d, b=_b: blueprint(d, b))


# ---------------------------------------------------------------- Hollow Mine

item("mine_powder_key")(lambda: old_key("copper", "gold", "tag", "red", "bolt"))
item("mine_lamp_key")(lambda: old_key("steel_l", "yellow", "disc", "gold", "1", True))
item("signal_newsroom_key")(lambda: old_key("steel_l", "teal", "tag", "cream", "NEWS"))
item("signal_director_key")(lambda: old_key("copper", "ruby", "disc", "gold", "star", True))
item("signal_vault_key")(lambda: old_key("gold_l", "sapphire", "disc", "black", "REC", True))
item("signal_kitchen_key")(lambda: old_key("steel", "rust", "disc", "cream", "gear"))
item("signal_hotel_safe_key")(lambda: old_key("gold", "navy", "tag", "navy", "SAFE"))
item("signal_room_207_key")(lambda: old_key("copper", "teal", "tag", "red", "207", True))


def brass_tag(r, at, rad, sign, rot=(0, 0, 0), col="gold"):
    t = grp(r, at, rot)
    plate(t, disc(rad), .02, (0, 0, 0), col, .006, holes=[disc(rad * .12, 14, 0, rad * .76)])
    ring(t, rad * .88, .005, (0, 0, .011), "gold_l", "z")
    text(t, sign, rad * .95, (0, -rad * .12, .012), "ink")
    return t


@item()
def q_miner_tags():
    r = root()
    ring(grp(r, (0, .2, 0), (0, 20, 0)), .07, .009, (0, 0, 0), "steel_l", "z")
    brass_tag(r, (-.13, .02, -.05), .105, "9", (0, 0, 24), "copper")
    brass_tag(r, (.13, .02, -.025), .105, "30", (0, 0, -24), "gold")
    brass_tag(r, (0, -.03, .02), .125, "17", (0, 0, 4), "gold")
    return r


@item()
def q_tag_one():
    r = root()
    t = grp(r, rot=(-10, 14, -8))
    plate(t, disc(.19), .03, (0, 0, 0), "gold", .01, holes=[disc(.022, 14, 0, .145)])
    ring(t, .165, .007, (0, 0, .017), "gold_l", "z")
    text(t, "1", .22, (0, -.03, .018), "ink", (0, 0, 7))
    ring(grp(t, (0, .175, 0), (0, 70, 0)), .035, .007, (0, 0, 0), "steel_l", "z")
    return r


@item()
def q_shift_book():
    r = root()
    t = grp(r, rot=(-14, 18, -8))
    box(t, (.32, .42, .06), (0, 0, 0), "paper", .004)
    for z in (-1, 1):
        box(t, (.35, .45, .014), (0, 0, z * .036), "leather", .006)
    box(t, (.02, .45, .085), (.17, 0, 0), "leather", .006)
    plate(t, disc(.075), .012, (0, .06, .046), "gold", .004)
    text(t, "41", .075, (0, .06, .054), "ink")
    box(t, (.2, .012, .004), (0, -.09, .045), "gold", .001)
    box(t, (.14, .012, .004), (0, -.13, .045), "gold", .001)
    return r


@item()
def carbide_lamp():
    r = root()
    cyl(r, .1, .15, (0, -.13, 0), "gold")
    cyl(r, .108, .02, (0, -.05, 0), "copper")
    cyl(r, .085, .12, (0, .02, 0), "gold_l", r2=.06)
    cyl(r, .025, .05, (0, .1, 0), "copper")
    cyl(r, .13, .03, (0, .02, .1), "silver", rot=FWD)
    ring(r, .125, .012, (0, .02, .118), "steel_l", "z")
    ball(r, (.03, .045, .03), (0, .03, .14), "yellow")
    pipe(r, [(-.09, -.1, -.03), (-.16, .06, -.03), (-.1, .24, -.03), (.1, .24, -.03), (.16, .06, -.03), (.09, -.1, -.03)], .009, "steel_l")
    return r


@item()
def singing_crystal():
    r = root()
    for (x, z, h, w, tilt), col in zip(((0, 0, .46, .08, 0), (-.1, .03, .3, .055, 20), (.1, .02, .34, .06, -18), (.03, .09, .2, .045, -6)), ("#4FE3D6", "#B46BFF", "#4FE3D6", "#B46BFF")):
        t = grp(r, (x, -.2, z), (0, 0, tilt))
        cyl(t, w, h * .7, (0, h * .35, 0), col, n=6, bv=.002)
        cyl(t, w, h * .3, (0, h * .85, 0), shade(col, 1.2), r2=.004, n=6, bv=.001)
    ball(r, (.2, .06, .15), (0, -.21, .01), "#4A4048")
    return r


@item()
def lampman_lantern():
    r = root()
    box(r, (.25, .04, .25), (0, -.2, 0), "#2A242C", .01)
    box(r, (.19, .27, .19), (0, -.04, 0), "#FFB45A", .02)
    for x in (-1, 1):
        for z in (-1, 1):
            box(r, (.035, .3, .035), (x * .105, -.04, z * .105), "#3A3F45", .006)
    for z in (-1, 1):
        box(r, (.2, .018, .012), (0, -.04, z * .112), "#3A3F45", .003)
        box(r, (.012, .018, .2), (z * .112, -.04, 0), "#3A3F45", .003)
    box(r, (.26, .04, .26), (0, .12, 0), "#2A242C", .01)
    cyl(r, .12, .07, (0, .17, 0), "#3A3F45", r2=.05, n=4 * 4)
    for x in (-1, 1):
        rivet(r, (x * .1, .12, .132))
    ring(grp(r, (0, .27, 0), (0, 25, 0)), .06, .012, (0, 0, 0), "steel_l", "z")
    return r
