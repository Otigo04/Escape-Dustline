"""Signal Mountain: everything that sends, listens and watches. The mast, the dishes, the aerials, the loudspeakers, the three
transmitters and the gear of the weather station.
"""
from signalkit.kit import *  # noqa: F401,F403


def light(r, name, at, rad=.14, key="glow_red", n=8):
    """Warning lamp in its own mesh, the game switches it."""
    p = group(r, name)
    rev(p, [(0, 0), (.001, rad), (rad * 1.1, rad), (rad * 1.7, rad * .5), (rad * 1.8, 0)], at, key, n)


@prop("Signal_Mast", (7.9, 62.34, 7.9), 3900, centre=False)
def mast(r):
    """The mast. Seen from everywhere, its lights tell how many transmitters still run."""
    for x in (-1, 1):
        for z in (-1, 1):
            foot_(r, 1.7, 1.1, 1.7, (x * 3.1, 0, z * 3.1))
            b(r, (.8, .5, .8), (x * 3.1, 1.3, z * 3.1), ST, bevel=0)
    lattice(r, 1.3, 13.3, 6.2, 3.6, 3, .42, .19, ("red", "red", "white"))
    lattice(r, 13.3, 49.3, 3.6, 1.7, 9, .34, .15, ("red", "white", "white", "red", "red", "white", "white", "red", "red"))
    for y, w in ((13.3, 4.7), (28.6, 3.7), (43.9, 3.0)):
        b(r, (w, .16, w), (0, y + .06, 0), ST, bevel=0)
        for a, e in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            for h in (.6, 1.1):
                s(r, (a[0] * w / 2, y + h, a[1] * w / 2), (e[0] * w / 2, y + h, e[1] * w / 2), .07, "white_d")
        for x in (-1, 1):
            for z in (-1, 1):
                s(r, (x * w / 2, y, z * w / 2), (x * w / 2, y + 1.15, z * w / 2), .09, "white_d")
    # drums and small dishes on the platforms
    for y, a, R, k in ((15.2, 215, 1.25, "cream cream_l cream_d"), (17.4, 330, .95, "white cream_l white_d"), (30.6, 235, 1.1, "cream cream_l cream_d"), (32.4, 150, .8, "white cream_l white_d")):
        q = math.radians(a)
        rad = 2.35 if y < 20 else 1.95
        at = (math.cos(q) * rad, y, math.sin(q) * rad)
        s(r, (math.cos(q) * .9, y, math.sin(q) * .9), at, .22, "steel_d")
        p = grp("set", r, at, rot_y=-a)
        c(p, R, .45, (.2, 0, 0), k, 14, "x")
        c(p, R * .82, .06, (.44, 0, 0), "red" if y > 30 else "cream_d", 14, "x")
    for i in range(6):
        a = TAU * i / 6
        c(r, .1, 3.0, (math.cos(a) * 1.35, 46.2, math.sin(a) * 1.35), "white" if i % 2 else "red_l", 6)
        s(r, (0, 45.25, 0), (math.cos(a) * 1.35, 45.25, math.sin(a) * 1.35), .1, "steel_d")
    # the needle
    b(r, (1.9, .14, 1.9), (0, 49.36, 0), ST, bevel=0)
    c(r, .5, 1.0, (0, 49.6, 0), ST, 10)
    for i, (y, h, q) in enumerate(((50, 3.6, .3), (53.6, 3.4, .24), (57, 3.0, .17), (60, 1.9, .09))):
        c(r, q, h, (0, y + h / 2, 0), "white" if i % 2 else "red", 8)
    # ladder on the side that is seen
    for x in (-.25, .25):
        s(r, (x, 1.0, -3.2), (x, 13.3, -1.85), .07, "steel_l")
    for i in range(20):
        t = (i + .5) / 20
        s(r, (-.25, 1.0 + 12.3 * t, -3.2 + 1.35 * t), (.25, 1.0 + 12.3 * t, -3.2 + 1.35 * t), .05, "steel_l")
    # cabin with the feeder cables
    b(r, (2.4, 2.5, 1.8), (0, 1.25, .3), "cream_d cream cream_l", bevel=.05)
    b(r, (2.7, .18, 2.1), (0, 2.58, .3), "red_d red red_l", bevel=0)
    bx(r, (.8, 1.8, .08), (.45, .95, -.63), "steel_d")
    warnsign(r, (-.55, 1.5, -.61), (0, 0, -1), .34)
    for x in (-.5, -.2, .1):
        tube(r, [(x, 2.6, .6), (x, 5, .4), (x * .7, 13, .2)], .08, "black", 5)
    light(r, "Light_Top", (0, 61.8, 0), .3)
    for i, y in enumerate((44.2, 28.9, 13.6)):
        w = (1.35, 1.7, 2.2)[i]
        p = group(r, f"Light_Transmitter_{i + 1}")
        for x, z in ((-1, -1), (1, -1), (-1, 1)):
            rev(p, [(0, .3), (.4, .3), (.62, .14), (.64, 0)], (x * w, y, z * w), "glow_red", 8)
    for x in (-1, 1):
        for z in (-1, 1):
            col(r, "Leg", (1.7, 6, 1.7), (x * 3.1, 3, z * 3.1))
    col(r, "Cabin", (2.4, 2.6, 1.8), (0, 1.3, .3))


def dish_back(p, R, depth, n=8, key="steel_d"):
    """Ribs behind a dish."""
    for i in range(n):
        a = TAU * (i + .5) / n
        pts = [(math.cos(a) * R * q, depth * q * q - .2 * R / 5 - .3 * depth * q * (1 - q) - .1, math.sin(a) * R * q) for q in (.12, .55, .97)]
        for u, v in zip(pts, pts[1:]):
            s(p, u, v, .16 * R / 5, key)
    hoop(p, R * .55, .09 * R / 5, (0, depth * .3 - .07 * depth - .2 * R / 5 - .1, 0), key, n * 2, 4)


def feed(p, R, depth, h, key="red"):
    """Three struts and the head they carry over the dish."""
    for i in range(3):
        a = TAU * i / 3 + .5
        s(p, (math.cos(a) * R * .8, depth * .64, math.sin(a) * R * .8), (math.cos(a) * .18, h, math.sin(a) * .18), .09 * R / 5 + .02, "steel_l")
    c(p, .09 * R, .22 * R, (0, h + .04 * R, 0), key + " " + key + "_d", 10)
    c(p, .06 * R, .1 * R, (0, h - .1 * R, 0), "cream_l", 10)


@prop("Signal_WestDish", (18.59, 18.6, 17.95), 3400, centre=False)
def west_dish(r):
    """Transmitter 1: the great dish, it turns on its rails around the middle of the square."""
    # the ring it runs on
    hoop(r, 7.4, .5, (0, .1, 0), "concrete", 28, 4)
    hoop(r, 7.4, .14, (0, .66, 0), "steel_l", 28, 4)
    c(r, 1.7, 1.1, (0, .55, 0), CO, 12)
    t = pivot(r, "Anim_Turn", (0, 0, 0))
    c(t, 1.3, .7, (0, 1.4, 0), ST, 12)
    # carriage with four wheels, two trestles
    for e in (-1, 1):
        beam(t, (e * 4.6, 1.75, -5.9), (e * 4.6, 1.75, 5.9), .7, .7, "steel_d steel steel_d")
        for z in (-5.75, 5.75):
            axle(c(t, .62, .4, (e * 4.6, 1.2, z), "iron_d iron_l", 12, "x"))
            b(t, (.95, .5, 1.1), (e * 4.6, 2.0, z), "mustard_d mustard mustard_l", bevel=0)
        s(t, (e * 4.6, 2.0, -5.2), (e * 4.4, 9.2, 0), .5, "steel")
        s(t, (e * 4.6, 2.0, 5.2), (e * 4.4, 9.2, 0), .5, "steel")
        s(t, (e * 4.55, 5.0, -3.1), (e * 4.55, 5.0, 3.1), .28, "steel_l")
        s(t, (e * 4.58, 2.1, -.2), (e * 4.55, 5.0, 3.0), .2, "steel_l")
        s(t, (e * 4.58, 2.1, .2), (e * 4.55, 5.0, -3.0), .2, "steel_l")
        c(t, 1.0, .9, (e * 4.4, 9.2, 0), "mustard_d mustard", 12, "x")
    for z in (-4.2, 4.2):
        beam(t, (-4.6, 1.75, z), (4.6, 1.75, z), .55, .55, "steel_d steel steel_d")
    beam(t, (-4.6, 1.75, 0), (4.6, 1.75, 0), .8, .6, "steel_d steel steel_d")
    b(t, (3.0, 2.0, 2.4), (0, 3.0, .5), "cream_d cream cream_l", bevel=.05)
    b(t, (3.3, .2, 2.7), (0, 4.05, .5), "red_d red red_l", bevel=0)
    bx(t, (1.6, .7, .06), (.3, 3.35, -.72), "glass_d")
    # the bowl looks up and to the camera
    p = grp("set", t, (0, 9.2, 0), rot=(-38, 0, 0))
    c(p, .55, 8.6, (0, .0, 0), "steel_d", 10, "x")
    c(p, 1.6, 2.45, (0, .25, 0), "steel_d steel", 12)
    q = grp("set", p, (0, 1.5, 0))
    bowl(q, 9.2, 3.1, n=24, thick=.16, rows=5)
    dish_back(q, 9.2, 3.1, 12)
    feed(q, 9.2, 3.1, 6.0)
    hoop(q, 9.2, .13, (0, 3.08, 0), "red", 24, 4)
    # counterweight
    b(p, (2.6, 1.2, 1.6), (0, -1.5, 0), "iron_d iron iron_l", bevel=0)
    lamp_ = group(q, "Light_Dish")
    c(lamp_, .5, .12, (0, 5.0, 0), "glow_red", 12)
    col(r, "Middle", (3.4, 3, 3.4), (0, 1.5, 0))
    NOTES["Signal_WestDish"] = "Anim_Turn turns around y. The ring is 0.3 m high, one steps over it."


@prop("Signal_Dish_M", (5.6, 6.47, 4.45), 900, centre=False)
def dish_m(r):
    """Listening dish on a concrete block."""
    foot_(r, 2.4, .8, 2.4)
    c(r, .5, 2.6, (0, 2.0, 0), "cream_d cream", 10, r2=.4)
    b(r, (.6, 1.1, .4), (.0, 1.5, -.55), ST, bevel=0)
    p = grp("set", r, (0, 3.3, 0), rot=(-42, 0, 0))
    b(p, (.9, .9, .9), (0, .1, 0), "steel_d steel steel_l", bevel=0)
    q = grp("set", p, (0, .6, 0))
    bowl(q, 2.8, 1.0, n=16)
    dish_back(q, 2.8, 1.0, 8)
    feed(q, 2.8, 1.0, 2.0, "navy")
    col(r, "Foot", (2.4, 3.2, 2.4), (0, 1.6, 0))


@prop("Signal_Dish_S", (2.4, 2.8, 1.7), 520, centre=False)
def dish_s(r):
    for i in range(3):
        a = TAU * i / 3 + .3
        s(r, (0, 1.3, 0), (math.cos(a) * .8, 0, math.sin(a) * .8), .1, "steel")
    c(r, .14, .5, (0, 1.4, 0), "steel_d", 8)
    p = grp("set", r, (0, 1.65, 0), rot=(-48, 0, 0))
    bowl(p, 1.2, .42, "white cream_l white_d", 14, .06, 3)
    feed(p, 1.2, .42, .95, "red")
    col(r, "Dish", (1.4, 1.8, 1.4), (0, .9, 0))


@prop("Signal_DishWreck", (4.9, 2.58, 4.91), 700, centre=False)
def dish_wreck(r):
    """A dish that has fallen, half of it in the grass. Cover."""
    p = grp("set", r, (0, .55, .2), rot=(-24, 20, 14))
    held(bowl(p, 2.6, .95, "cream cream_l rust", 14))
    dish_back(p, 2.6, .95, 7, "rust_d")
    s(p, (1.9, .55, 0), (.4, 1.7, .5), .1, "steel")
    rock(r, (1.6, 0, -1.6), (1.1, .6, .9), 401, 6)
    rock(r, (-1.7, 0, 1.2), (.9, .5, .8), 402, 6)
    tuft(r, (-1.2, 0, -1.9), .5, 3)
    col(r, "Dish", (4, 1.6, 3.8), (0, .8, .2))


@prop("Signal_WireMast", (3, 11.7, 2.4), 640, centre=False)
def wire_mast(r):
    """One tree of the antenna farm: tarred timber, cross arms, glass insulators."""
    c(r, .24, 11, (0, 5.5, 0), "wood_d wood", 8, r2=.15)
    for i in range(3):
        a = TAU * i / 3 + .5
        s(r, (0, 2.2, 0), (math.cos(a) * 1.0, 0, math.sin(a) * 1.0), .16, "wood_d")
    for y, w, turn_ in ((10.2, 3.0, 0), (8.4, 2.4, 0), (9.3, 2.4, 90)):
        p = grp("set", r, (0, y, 0), rot_y=turn_)
        beam(p, (-w / 2, 0, -.2), (w / 2, 0, -.2), .15, .17, "wood wood_l wood_d")
        for e in (-1, 1):
            for x in (w * .46, w * .22):
                c(p, .09, .26, (e * x, .18, -.2), "teal teal_l", 5, r2=.05)
            s(p, (e * w * .3, 0, -.2), (0, -.7, -.05), .07, "iron")
    for y in (1.2, 4.2):
        c(r, .27, .14, (0, y, 0), "iron", 8)
    bx(r, (.42, .3, .04), (0, 1.9, -.26), "mustard")
    c(r, .09, 1.0, (0, 11.2, 0), "copper_l copper", 6, r2=.02)
    rock(r, (.4, 0, -.3), (.6, .35, .5), 411, 5)
    col(r, "Mast", (.6, 5, .6), (0, 2.5, 0))


@prop("Signal_GuyAnchor", (1.3, 1.23, 1.33), 170, centre=False)
def guy_anchor(r):
    foot_(r, 1.3, .55, 1.3, (0, 0, .1))
    s(r, (0, .5, .1), (0, 1.1, -.45), .12, "iron_l")
    hoop(r, .11, .03, (0, 1.1, -.45), "steel_l", 8, 4, "x")
    for x in (-.4, .4):
        bolt(r, (x, .57, .1), "y", .08, "rust")
    col(r, "Anchor", (1.3, .6, 1.3), (0, .3, .1))


@prop("Signal_Loudspeaker", (1.89, 4.93, 1.89), 780, centre=False)
def loudspeaker(r):
    """The voice of the mountain. Four horns; shot to pieces, this place falls silent."""
    foot_(r, .9, .35, .9)
    c(r, .13, 4.3, (0, 2.4, 0), "steel_d steel", 8, r2=.1)
    b(r, (.44, .66, .28), (0, 1.5, -.2), "red_d red red_l", bevel=0)
    bx(r, (.2, .06, .02), (0, 1.65, -.35), "white")
    h = pivot(r, "Horns", (0, 4.45, 0))
    b(h, (.34, .5, .34), (0, 0, 0), "steel_d steel steel_l", bevel=0)
    for i, a in enumerate((20, 110, 200, 290)):
        g = grp("set", h, (0, .05 if i % 2 else -.02, 0), rot_y=a)
        speaker(g, (0, 0, -.46), 0, .92)
    p = group(r, "Light_OnAir")
    c(p, .1, .3, (0, 4.78, 0), "glow_red", 8)
    col(r, "Pole", (.5, 4.4, .5), (0, 2.2, 0))
    NOTES["Signal_Loudspeaker"] = "Pivot Horns (0, 4.45, 0) breaks off, Light_OnAir goes dark."


@prop("Signal_Searchlight", (2.6, 5.25, 2.6), 900, centre=False)
def searchlight(r):
    """Its beam walks over the mountain until the west dish is off."""
    foot_(r, 2.6, .4, 2.6)
    lattice(r, .4, 3.3, 2.0, 1.4, 2, .15, .08, ("steel_d", "steel"))
    b(r, (2.0, .16, 2.0), (0, 3.36, 0), ST, bevel=0)
    t = pivot(r, "Anim_Turn", (0, 3.45, 0))
    axle(c(t, .5, .3, (0, .08, 0), "mustard_d mustard", 12))
    for e in (-1, 1):
        s(t, (e * .55, .18, 0), (e * .78, 1.1, 0), .13, "mustard")
    p = pivot(t, "Anim_Tilt", (0, 1.1, 0))
    axle(c(p, .62, 1.0, (0, 0, 0), "steel_d steel_l", 12, "z"))
    axle(c(p, .1, 1.7, (0, 0, 0), "steel_l", 6, "x"))
    rev(p, [(0, .62), (.1, .7), (.2, .7), (.2, .56)], (0, 0, -.68), "steel_l steel", 12, rot=(90, 0, 0))
    c(p, .3, .3, (0, 0, .6), "steel_d", 8, "z")
    l = group(p, "Light_Beam")
    c(l, .54, .1, (0, 0, -.8), "glow_white", 12, "z")
    col(r, "Tower", (2.3, 5, 2.3), (0, 2.5, 0))


@prop("Signal_Transmitter", (3.4, 3.7, 2.2), 1400, centre=False)
def transmitter(r):
    """The heart of a transmitter: three great valves behind glass, a wheel to shut it down."""
    foot_(r, 3.4, .25, 2.2)
    b(r, (3.0, 1.0, 1.7), (0, .75, .05), "teal_d teal teal_l", bevel=.05)
    for x in (-1.45, 1.45):
        b(r, (.18, 2.1, 1.6), (x, 2.2, .05), "teal_d teal teal_l", bevel=0)
    b(r, (3.2, .24, 1.8), (0, 3.33, .05), "teal_d teal_l teal_l", bevel=0)
    bx(r, (2.8, 1.96, .1), (0, 2.23, .78), "navy_d")
    g = group(r, "Light_Valves")
    for x in (-.9, 0, .9):
        c(r, .32, .24, (x, 1.36, .05), "copper_d copper_l", 10)
        c(r, .24, .16, (x, 3.12, .05), "copper_d copper", 10)
        rev(g, [(0, .2), (.3, .3), (.95, .3), (1.3, .18), (1.62, .16)], (x, 1.46, .05), "glow_amber", 10)
        for a in range(3):
            q = TAU * a / 3 + .5
            s(r, (x + math.cos(q) * .33, 1.45, .05 + math.sin(q) * .33), (x + math.cos(q) * .33, 3.1, .05 + math.sin(q) * .33), .04, "copper")
    hoop(r, .3, .05, (-.95, .8, -.95), "red", 12, 5, "z")
    for i in range(3):
        a = math.pi * i / 3
        s(r, (-.95 - math.cos(a) * .28, .8 - math.sin(a) * .28, -.95), (-.95 + math.cos(a) * .28, .8 + math.sin(a) * .28, -.95), .045, "red_l")
    c(r, .06, .25, (-.95, .8, -.86), "steel_l", 6, "z")
    for i, x in enumerate((-.2, .3, .8)):
        c(r, .19, .06, (x, .92, -.82), "steel_l", 12, "z")
        c(r, .155, .07, (x, .92, -.83), "cream_l", 12, "z")
        s(r, (x, .9, -.875), (x + (-.06, .08, .02)[i], 1.03, -.875), .025, "red")
    for i in range(5):
        c(r, .045, .08, (-.3 + i * .27, .56, -.83), ("mustard", "red", "white", "mustard", "red")[i], 6, "z")
    for x in (-.9, 0, .9):
        insulator(r, (x, 3.44, .3), .26, .1, "ceramic ceramic_l", 6, 2)
    col(r, "Transmitter", (3.4, 3.5, 2.0), (0, 1.75, 0))


@prop("Signal_LinePylon", (4.4, 9.4, 2.4), 1600, centre=False)
def line_pylon(r):
    """One of the three masts of The Lineman. The insulator below its arm takes the shot."""
    for x in (-.9, .9):
        for z in (-.9, .9):
            foot_(r, .6, .35, .6, (x, 0, z))
    lattice(r, .3, 8.2, 1.9, .7, 5, .17, .08, ("steel", "steel_l", "steel", "steel_l", "steel"))
    beam(r, (-2.2, 8.2, 0), (2.2, 8.2, 0), .26, .3, "steel_d steel steel_d")
    for e in (-1, 1):
        s(r, (e * 2.0, 8.3, 0), (0, 9.2, 0), .1, "steel")
    c(r, .12, 1.2, (0, 8.8, 0), "steel_d", 6)
    for e in (-1, 1):
        insulator(r, (e * 1.95, 7.15, 0), .92, .2, "ceramic ceramic_l", 8, 4)
    g = pivot(r, "Insulator", (0, 6.95, -.75))
    insulator(g, (0, 0, 0), 1.15, .34, "ceramic ceramic_l", 10, 4)
    s(r, (0, 8.1, 0), (0, 8.1, -.75), .16, "steel_d")
    l = group(r, "Light_Hit")
    c(l, .2, .12, (0, 6.9, -.75), "glow_amber", 8)
    warnsign(r, (0, 2.2, -.86), (0, 0, -1), .4)
    col(r, "Pylon", (2.2, 6, 2.2), (0, 3, 0))
    NOTES["Signal_LinePylon"] = "Pivot Insulator (0, 6.95, -.75) breaks when shot."


@prop("Signal_LightningRod", (1.6, 7.97, 1.6), 700, centre=False)
def lightning_rod(r):
    """Where the lightning of The Weatherman has to go."""
    foot_(r, 1.6, .5, 1.6)
    c(r, .2, 4.6, (0, 2.8, 0), "copper_d copper", 8, r2=.13)
    c(r, .1, 2.6, (0, 6.3, 0), "copper copper_l", 8, r2=.04)
    for i in range(4):
        hoop(r, .34 - i * .03, .06, (0, 4.3 + i * .32, 0), "copper_l", 10, 4)
        s(r, (-.34 + i * .03, 4.3 + i * .32, 0), (.34 - i * .03, 4.3 + i * .32, 0), .05, "copper")
    ball(r, (0, 7.75, 0), .22, "copper_l copper", 8)
    s(r, (.1, 3.0, -.1), (.6, .45, -.55), .06, "copper")
    b(r, (.4, .5, .25), (0, 1.1, -.28), "steel_d steel steel_l", bevel=0)
    warnsign(r, (0, 2.0, -.24), (0, 0, -1), .34)
    g = group(r, "Light_Charge")
    hoop(g, .42, .03, (0, 5.75, 0), "glow_blue", 12, 4)
    s(g, (0, 5.75, -.4), (0, 5.75, .4), .03, "glow_blue")
    col(r, "Rod", (1.6, 3, 1.6), (0, 1.5, 0))


# ================================================================ the weather station

@prop("Signal_WeatherHut", (1.16, 2.26, 1.04), 560, centre=False)
def weather_hut(r):
    """White louvred box with the thermometers."""
    for x in (-.4, .4):
        for z in (-.34, .34):
            s(r, (x, 0, z), (x, 1.15, z), .08, "white_d")
    b(r, (.92, .8, .8), (0, 1.55, 0), "white_d white white", bevel=0)
    for i in range(5):
        y = 1.24 + i * .15
        for e in (-1, 1):
            bx(r, (.86, .035, .09), (0, y, e * .42), "cream_l", rot=(e * 28, 0, 0))
            bx(r, (.09, .035, .74), (e * .48, y, 0), "cream_l", rot=(0, 0, -e * 28))
    prism(r, [(-.52, 1.94), (.52, 1.94), (0, 2.26)], .58, (0, 0, 0), "red")
    col(r, "Hut", (1.0, 2, .9), (0, 1, 0))


@prop("Signal_Anemometer", (1.13, 5.23, 1.12), 420, centre=False)
def anemometer(r):
    foot_(r, .8, .3, .8)
    c(r, .09, 4.6, (0, 2.6, 0), "white", 8)
    for y in (1.6, 3.2):
        c(r, .1, .5, (0, y, 0), "red", 8)
    t = pivot(r, "Anim_Spin", (0, 5.0, 0))
    axle(c(t, .08, .36, (0, .05, 0), "steel_d", 8))
    for i in range(3):
        a = TAU * i / 3
        d = (math.cos(a), math.sin(a))
        s(t, (0, .1, 0), (d[0] * .5, .1, d[1] * .5), .04, "steel_l")
        ball(t, (d[0] * .52, .1, d[1] * .52), .13, "red red_l", 7)
    s(r, (-.5, 4.3, 0), (.5, 4.3, 0), .05, "steel_l")
    bx(r, (.4, .3, .03), (.42, 4.3, 0), "mustard")
    col(r, "Pole", (.7, 4, .7), (0, 2, 0))


@prop("Signal_RainGauge", (0.6, 1.28, 0.6), 200, centre=False)
def rain_gauge(r):
    foot_(r, .6, .15, .6)
    c(r, .06, .7, (0, .45, 0), "steel_d", 6)
    rev(r, [(0, .1), (.05, .17), (.4, .17), (.46, .22), (.5, .22), (.42, .14)], (0, .78, 0), "copper copper_l copper_d", 10, tone=lambda j, i: 1 if j in (3, 4) else 0)
    col(r, "Gauge", (.5, 1.2, .5), (0, .6, 0))


@prop("Signal_BalloonWeather", (2.6, 6.1, 2.54), 640, centre=False)
def balloon_weather(r):
    """Weather balloon on its winch, it tugs at the rope."""
    foot_(r, 1.4, .25, 1.4)
    c(r, .3, .8, (0, .62, 0), "rope wood_l", 10, "x")
    for e in (-1, 1):
        c(r, .4, .07, (e * .42, .62, 0), "steel_d", 10, "x")
        bx(r, (.08, .5, .3), (e * .52, .45, 0), "mustard")
    a = pivot(r, "Anim_Sway", (0, .8, 0))
    axle(s(a, (0, -.1, 0), (0, 2.3, 0), .035, "rope"))
    b(a, (.34, .3, .34), (0, 2.2, 0), "white_d white white", bevel=0)
    rev(a, [(0, 0), (.12, .14), (.5, .55), (1.1, 1.05), (1.75, 1.3), (2.3, 1.18), (2.75, .72), (2.95, 0)], (0, 2.35, 0), "cream cream_l red", 14, tone=lambda j, i: 2 if i % 7 == 0 else (i % 2))
    col(r, "Winch", (1.3, 1.1, 1.3), (0, .55, 0))


@prop("Signal_RadarTower", (4.1, 9.31, 4.1), 900, centre=False)
def radar_tower(r):
    """Rain radar: a white ball of panels on a round tower."""
    c(r, 1.9, .5, (0, .25, 0), CO, 12)
    c(r, 1.45, 4.8, (0, 2.9, 0), "concrete concrete_l", 12, r2=1.25)
    for y in (2.2, 3.9):
        c(r, 1.45, .3, (0, y, 0), "red", 12)
    c(r, 2.05, .25, (0, 5.4, 0), "steel_d steel_l", 12)
    hoop(r, 1.98, .045, (0, 6.35, 0), "steel_l", 12, 4)
    for i in range(12):
        a = TAU * i / 12
        s(r, (math.cos(a) * 1.98, 5.5, math.sin(a) * 1.98), (math.cos(a) * 1.98, 6.35, math.sin(a) * 1.98), .05, "steel_l")
    n = 12
    pr = [(0, 1.25)] + [(1.75 - math.cos(math.radians(q)) * 1.85, math.sin(math.radians(q)) * 1.85) for q in (55, 80, 105, 130, 155)] + [(3.6, 0)]
    rev(r, sorted(pr), (0, 5.5, 0), "white cream_l white_d", n, tone=lambda j, i: (i + j) % 3)
    bx(r, (.9, 1.9, .1), (0, 1.35, -1.44), "navy")
    text(r, "7", (0, 3.0, -1.4), (0, 0, -1), .42, "navy")
    light(r, "Light_Top", (0, 9.08, 0), .13)
    col(r, "Tower", (3.4, 6, 3.4), (0, 3, 0))


# ================================================================ small gear

@prop("Signal_CableDrum", (1.39, 1.9, 1.9), 420)
def cable_drum(r):
    spool(r, (0, 0, 0), .95, 1.2)
    for e in (-1, 1):
        held(bx(r, (.3, .14, .2), (0, .07, e * .45), "wood_d"))
    col(r, "Drum", (1.4, 1.9, 1.7), (0, .95, 0))


@prop("Signal_CableDrum_Side", (2.25, 1, 1.7), 420, centre=False)
def cable_drum_side(r):
    """Lying on its rim, somebody has used it as a table."""
    for y in (.05, .83):
        c(r, .85, .1, (0, y, 0), "wood wood_l", 12)
    c(r, .55, .74, (0, .43, 0), "teal_d teal", 12)
    tube(r, [(.5, .5, -.2), (.95, .08, -.35), (1.35, .05, .1), (1.1, .05, .5)], .05, "teal", 5)
    c(r, .07, .12, (.2, .94, -.2), "red", 8)
    b(r, (.4, .03, .3), (-.2, .9, .1), "paper", bevel=0, rot_y=20)
    col(r, "Drum", (1.6, .9, 1.6), (0, .45, 0))


@prop("Signal_Generator", (3, 2.17, 1.64), 760, centre=False)
def generator(r):
    foot_(r, 3.0, .2, 1.6)
    b(r, (2.2, 1.3, 1.2), (.2, .85, 0), "mustard_d mustard mustard_l", bevel=.05)
    for i in range(6):
        bx(r, (.05, .8, .03), (-.35 + i * .16, .85, -.61), "iron_d")
    b(r, (.5, 1.0, .9), (-1.15, .7, 0), "steel_d steel steel_l", bevel=0)
    c(r, .36, .1, (-1.42, .75, 0), "iron_d", 12, "x")
    c(r, .1, .7, (.7, 1.75, .2), "iron_d iron", 8)
    c(r, .13, .1, (.7, 2.12, .2), "rust", 8)
    c(r, .22, .5, (.1, 1.62, .2), "steel", 10, "x")
    warnsign(r, (.95, .95, -.61), (0, 0, -1), .34)
    tube(r, [(-1.2, .3, -.4), (-1.35, .12, -.7), (-.9, .08, -.8)], .05, "black", 5)
    g = group(r, "Light_On")
    c(g, .06, .05, (.55, 1.3, -.61), "glow_green", 6, "z")
    col(r, "Generator", (2.9, 1.6, 1.4), (0, .8, 0))


@prop("Signal_Console", (2.12, 1.42, 0.91), 620, centre=False)
def console(r):
    """Mixing desk with faders."""
    b(r, (2.1, .7, .7), (0, .35, .1), "wood_d wood wood_l", bevel=0)
    prism(r, [(-.45, .7), (.45, .7), (.45, 1.1), (-.45, .82)], 1.05, (0, 0, 0), "navy")
    g = random.Random(3)
    for i in range(12):
        x = -.9 + i * .163
        z = -.3 + g.uniform(0, .25)
        held(bx(r, (.05, .04, .09), (x, .86 + (z + .3) * .31, z), ("white", "red", "mustard")[i % 3]))
    b(r, (2.0, .34, .14), (0, 1.25, .36), "steel_d steel steel_l", bevel=0)
    for x in (-.6, -.2):
        c(r, .13, .04, (x, 1.25, .28), "cream_l", 10, "z")
    l = group(r, "Light_Lamps")
    for i in range(5):
        c(l, .035, .04, (.2 + i * .14, 1.25, .28), ("glow_green", "glow_green", "glow_amber", "glow_amber", "glow_red")[i], 6, "z")
    col(r, "Desk", (2.1, 1.1, .9), (0, .55, 0))


@prop("Signal_Rack", (1.04, 2.24, 0.79), 460, centre=False)
def rack(r):
    b(r, (1.04, 2.24, .7), (0, 1.12, .03), "navy_d navy navy_l", bevel=0)
    for i, (y, h, k) in enumerate(((.32, .4, "steel"), (.78, .36, "cream_d"), (1.2, .34, "steel"), (1.6, .34, "cream_d"), (1.98, .28, "steel"))):
        bx(r, (.88, h, .06), (0, y, -.34), k)
        if i % 2 == 0:
            for x in (-.26, .0):
                c(r, .08, .04, (x, y, -.385), "black", 8, "z")
        else:
            for q in range(4):
                bx(r, (.06, h * .6, .03), (-.3 + q * .13, y, -.385), "navy")
    g = group(r, "Light_Lamps")
    for i, (x, y) in enumerate(((.3, .4), (.3, .78), (.2, 1.24), (.34, 1.24), (.3, 1.62), (.22, 1.98), (.35, 1.98))):
        c(g, .035, .04, (x, y, -.385), ("glow_green", "glow_amber", "glow_red")[i % 3], 6, "z")
    col(r, "Rack", (1.05, 2.2, .75), (0, 1.1, 0))


@prop("Signal_TapeShelf", (2.38, 2.77, 0.61), 900, centre=False)
def tape_shelf(r):
    """Tapes up to the ceiling."""
    for x in (-1.15, 1.15):
        bx(r, (.08, 2.75, .6), (x, 1.375, 0), "wood_d")
    bx(r, (2.24, 2.7, .04), (0, 1.38, .28), "wood_d")
    for i in range(6):
        bx(r, (2.3, .05, .57), (0, .06 + i * .53, -.0), "wood")
    g = random.Random(6)
    for i in range(5):
        x = -1.06
        while x < .98:
            w = g.uniform(.07, .16)
            h = g.uniform(.32, .42)
            if g.random() < .82:
                held(bx(r, (w * .94, h, .42), (x + w / 2, .085 + i * .53 + h / 2, -.03 + g.uniform(-.03, .03)), g.choice(("tape", "tape_l", "cream_d", "red_d", "navy", "teal_d", "paper"))))
            x += w + .015
    col(r, "Shelf", (2.4, 2.8, .65), (0, 1.4, 0))


@prop("Signal_TapeMachine", (1.4, 2, 0.86), 640, centre=False)
def tape_machine(r):
    """Two big reels, still turning."""
    b(r, (1.4, 2.0, .7), (0, 1.0, .08), "cream_d cream cream_l", bevel=.04)
    bx(r, (1.24, 1.0, .05), (0, 1.42, -.29), "navy_d")
    for i, x in enumerate((-.32, .32)):
        t = pivot(r, f"Anim_Reel_{i + 1}", (x, 1.5, -.34))
        axle(c(t, .27, .05, (0, 0, 0), "tape tape_l", 12, "z"))
        c(t, .1, .08, (0, 0, -.01), "steel_l", 8, "z")
        for q in range(3):
            a = TAU * q / 3
            s(t, (0, 0, -.045), (math.cos(a) * .27, math.sin(a) * .27, -.045), .04, "steel_l")
    s(r, (-.32, 1.2, -.33), (.32, 1.2, -.33), .025, "tape")
    b(r, (.24, .14, .1), (0, 1.14, -.34), "steel_d steel steel_l", bevel=0)
    for i in range(4):
        bx(r, (.14, .1, .06), (-.36 + i * .24, .72, -.3), ("steel_l", "steel_l", "red", "mustard")[i])
    l = group(r, "Light_On")
    c(l, .04, .04, (.5, .92, -.29), "glow_red", 6, "z")
    col(r, "Machine", (1.4, 2, .8), (0, 1, 0))


@prop("Signal_OnAirSign", (1.9, 1.05, 0.25), 200, centre=False)
def on_air(r):
    b(r, (1.9, .7, .2), (0, .7, 0), "iron_d iron iron_l", bevel=0)
    for x in (-.6, .6):
        s(r, (x, 0, 0), (x, .4, 0), .06, "iron")
    g = group(r, "Light_OnAir")
    bx(g, (1.7, .52, .04), (0, .7, -.11), "glow_red")
    text(r, "ON AIR", (0, .7, -.135), (0, 0, -1), .15, "cream_l")
