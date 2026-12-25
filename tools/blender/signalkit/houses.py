"""Signal Mountain: the big houses with storeys. Rooms, doors and flights are repeated in SignalLayout.Houses.cs: change both."""
from signalkit.storeys import *  # noqa: F401,F403
from signalkit.kit import *  # noqa: F401,F403
from signalkit.radio import light


@prop("Signal_BroadcastingHouse", (28.2, 20.5, 18.4), 28500, centre=False)
def broadcasting_house(r):
    """Every word of the mountain left from here. 26 x 16 m, three storeys, two flights that go all the way up."""
    X, Z = 13.0, 8.0
    H = House(r, X, Z, 3)
    out, x_, z_ = "cream", X - H.t, Z - H.t
    win = lambda xs, y0=.95, y1=3.0, w=1.9: [(x, w, y0, y1) for x in xs]
    look = dict(base="stone_d", frame="teal_d", bars=2, rows=3, trim="teal_d", glass="glass")
    H.outer(0, out, "cream_l", S=win((-10.4, -7.1, -3.9, 3.9, 7.1, 10.4)) + [(0, 3.2, 0, 2.7)], W=win((-4.8,)) + [(1.0, 2.0, 0, 2.4)], N=win((-1.2,)) + [(8.0, 2.0, 0, 2.4)], **look)
    H.outer(1, out, "cream_l", S=win((-10.4, -7.1, -3.9, 0, 3.9, 7.1, 10.4)), W=win((-4.8, 0)), N=win((0, 5.0, 9.4)), **look)
    H.outer(2, out, "teal_l", S=win((-10.4, -7.1, -3.9, 0, 3.9, 7.1, 10.4)), W=win((-4.8, 0)), N=win((0,)), **look)
    for f in (0, 1):
        H.stair(f, "e", -10.6, z_ - 2.2)
        H.stair(f, "n", x_ - 2.2, -5.2)
    for f in (1, 2):
        H.deck(f)

    ground(H, x_, z_)
    newsroom(H, x_, z_)
    upstairs(H, x_, z_)
    facade(H, X, Z)
    crown(H, X, Z)
    NOTES["Signal_BroadcastingHouse"] = "Doors: front 3.2 at x 0, left 2 at z 1, back 2 at x 8. Flights along the north and the east wall."


def ground(H, x_, z_):
    p, L = H.part(0), H.lv[0]
    H.floor(0, -6, x_, -z_, 3.8, ("cream_d", "teal_d"), 1.1)
    H.floor(0, -x_, -6, -2, 3.8, ("cream_d", "teal_d"), 1.1)
    H.floor(0, -x_, 2, 3.8, z_, ("cream_d", "teal_d"), 1.1)
    H.floor(0, -x_, -6, -z_, -2, ("stone", "stone_l"), .9)
    H.floor(0, 2, x_, 3.8, z_, ("white", "red_l"), .7)
    # the guards sit where the porter sat
    H.inner(0, "GuardN", "z", -2.0, -x_ - .05, -5.9, "mustard_l", "cream_l", dado="teal_d")
    H.inner(0, "GuardE", "x", -6.0, -z_ - .05, -2.1, "mustard_l", "cream_l", [(-4.6, 1.5)], dado="teal_d")
    H.inner(0, "CanteenS", "z", 3.8, 2.1, x_ + .05, "cream_l", "teal_l", [(5.0, 1.8)], dado="teal_d")
    H.inner(0, "CanteenW", "x", 2.0, 3.7, z_ + .05, "cream_l", "teal_l", dado="teal_d")
    # reception: a curved counter below the globe
    rug(p, 0, -4.6, 3.4, 4.6, "red_d", "mustard")
    for i in range(7):
        a = math.radians(200 + 140 * i / 6)
        cx, cz = 1.4 + math.cos(a) * 2.6, 1.7 + math.sin(a) * 1.9
        held(b(p, (1.05, 1.05, .55), (cx, .54, cz), "wood_d wood wood_m", bevel=0, rot=(0, -math.degrees(a) - 90, 0)))
        held(bx(p, (1.12, .08, .68), (cx, 1.1 + .005 * (i % 2), cz), "cream_l", rot=(0, -math.degrees(a) - 90, 0)))
        col(L, "Counter", (1.0, 1.1, .6), (cx, .55, cz), -math.degrees(a) - 90)
    chair(p, 1.4, .9, 180)
    held(ball(p, (3.4, 1.42, .75), .28, "teal", 8))
    # pillars of the hall
    for x in (-3.2, 6.6):
        pillar(p, L, x, -2.2)
    for x in (-4.6, 8.0):
        sofa(p, L, x, -6.9 + .1, 180, 2.0, "teal_d teal teal_l")
    # they expected somebody
    sandbags(p, L, -3.3, -4.9, 90, 2.4, 3, 1), sandbags(p, L, 5.2, -4.6, -80, 2.4, 3, 2), sandbags(p, L, -7.6, 1.6, 25, 2.4, 3, 3)
    for i, (x, z, k) in enumerate(((-9.2, .4, .9), (-9.5, 1.5, .7), (8.2, .3, .9))):
        held(b(p, (k * 1.2, k, k), (x, .02 + k / 2, z), "wood wood_l wood_d", bevel=.04, rot=(0, 14 * i - 9, 0))), held(bx(p, (k * 1.24, .08, k * 1.04), (x, .02 + k * .7, z), "iron_d", rot=(0, 14 * i - 9, 0)))
        box_(L, "Crate", (k * 1.2, k, k), x, z, 14 * i - 9)
    plant(p, -2.4, -7.0, 1.1, 1), plant(p, 2.4, -7.0, 1.1, 2), plant(p, -12.0, 3.1, 1.0, 3)
    picture(p, "z", 3.7, -1, 7.4, 2.0, 1.4, .9, "cloth_g"), picture(p, "z", 3.7, -1, 9.3, 2.0, .8, .9, "cloth_r")
    # guard room
    desk(p, L, -9.4, -5.6, 180, 2)
    chair(p, -9.4, -6.6, 180, "iron_l", "cloth_b")
    cabinet(p, L, -11.9, -2.5, 0, 1.0, 1.7, "steel steel_l steel_d", 3), cabinet(p, L, -10.8, -2.5, 0, 1.0, 1.7, "steel steel_l steel_d", 3)
    for i in range(3):
        held(b(p, (.62, .5, .5), (-12.1, .27 + .5 * (i // 2), -6.9 + .6 * (i % 2)), "pine pine_l pine_d", bevel=.03))
    box_(L, "Crates", (.7, 1.0, 1.2), -12.1, -6.6)
    # canteen: tables, counter with the urn; the back door leads through it
    for x, z in ((4.4, 6.4), (10.9, 5.9)):
        table(p, L, x, z, 0, 1.7, .9, "white")
        for e in (-.45, .45):
            chair(p, x + e, z - .75, 180, "red", "cream_l"), chair(p, x + e, z + .72, 0, "red", "cream_l")
        held(c(p, .06, .12, (x - .3, .86, z), "red", 7)), held(c(p, .14, .03, (x + .3, .81, z - .1), "white_d", 9))


def newsroom(H, x_, z_):
    p, L = H.part(1), H.lv[1]
    H.floor(1, -x_, x_, -z_, 3.8, ("wood", "wood_l", "wood_m"), seed=3)
    H.floor(1, -x_, 2, 3.8, z_, ("wood", "wood_l", "wood_m"), seed=4)
    H.floor(1, 2, x_, 3.8, z_, ("stone_d", "stone"), .8)
    H.inner(1, "SafeS", "z", 3.8, 2.1, x_ + .05, "cream_l", "navy_l", [(5.0, 1.5)], dado="wood_d")
    H.inner(1, "SafeW", "x", 2.0, 3.7, z_ + .05, "cream_l", "navy_l", dado="wood_d")
    # three rows of desks, aisles between them
    n = 0
    for z in (-5.9, -2.9, .1):
        for x in (-10.6, -7.6, -3.6, -.6, 3.4, 6.4):
            n += 1
            if n in (5, 13):            # turned over when they fled
                g = at_(p, x, z, 24)
                held(bx(g, (1.7, .8, .07), (0, .42, .2), "wood_l")), held(bx(g, (.42, .6, .7), (.6, .32, -.15), "wood_d"))
                for i in range(5):
                    held(bx(g, (.22, .01, .3), (-.7 + .34 * i, .02 + .004 * i, -.7 - .13 * (i % 3)), ("paper", "white")[i % 2], rot=(0, 37 * i, 0)))
                box_(L, "Desk", (1.7, .85, .8), x, z, 24)
                continue
            desk(p, L, x, z, 180 if n % 2 else 0, n)
            chair(p, x + .1, z + (-.75 if n % 2 else .75), 180 if n % 2 else 0, "iron_l", ("cloth_b", "cloth_r", "cloth_g")[n % 3])
    for x in (-5.6, 1.4, 8.4):
        pillar(p, L, x, -1.4)
    for i, (x, z) in enumerate(((-5.6, -4.4), (1.4, -4.4))):     # files between the rows, back to back
        shelf(p, L, x - .24, z, 90, 1.8, 1.6, 50 + i, what="file"), shelf(p, L, x + .24, z, -90, 1.8, 1.6, 60 + i, what="file")
    sandbags(p, L, -2.2, 2.6, 60, 1.8, 3, 4), sandbags(p, L, 8.0, 2.4, 80, 1.8, 3, 5)
    # the clocks of the world and the map on the wall behind them
    for i, x in enumerate((6.8, 8.2, 9.6)):
        held(c(p, .42, .08, (x, 2.5, 3.66), "wood_d", 12, "z")), held(c(p, .35, .04, (x, 2.5, 3.6), "cream_l", 12, "z"))
        held(s(p, (x, 2.5, 3.57), (x + math.cos(i * 2.1) * .24, 2.5 + math.sin(i * 2.1) * .24, 3.572), .035, "black"))
        held(s(p, (x, 2.5, 3.535), (x, 2.76, 3.535), .03, "red"))
    shelf(p, L, -12.35, 2.7, -90, 1.9, 2.1, 7, what="file")
    cabinet(p, L, -.9, 7.25, 0), cabinet(p, L, .3, 7.25, 0, key="mustard mustard_l mustard_d")
    plant(p, 1.4, 4.3, 1.0, 5)
    # the safe room; its eastern corner stays free for the strongboxes of the lock
    safe(p, L, 9.8, 7.05, 0, 1.0)
    shelf(p, L, 8.0, 7.35, 0, 2.2, 2.1, 9, "iron", "file")
    table(p, L, 8.6, 5.3, 0, 1.6, .8, "wood")
    for i in range(3):
        held(bx(p, (.34, .06, .24), (8.3 + .22 * i, .84 + .06 * (i == 2), 5.3), ("cloth_b", "paper", "red_d")[i], rot=(0, 20 * i, 0)))
    held(bx(p, (.3, .2, .16), (9.15, .9, 5.35), "mustard_l"))


def upstairs(H, x_, z_):
    p, L = H.part(2), H.lv[2]
    H.floor(2, -4.6, x_, -z_, 3.8, ("stone_l", "cream_d"), 1.2)
    H.floor(2, -x_, -4.6, -1.2, 3.8, ("stone_l", "cream_d"), 1.2)
    H.floor(2, -x_, 2, 3.8, z_, ("stone_l", "cream_d"), 1.2)
    H.floor(2, -x_, -4.6, -z_, -1.2, ("wood_d", "wood", "wood_d"), seed=8)
    H.floor(2, 2, x_, 3.8, z_, ("black", "stone_d"), .8)
    # the office of the director: dark wood, a carpet, the chair everybody was afraid of
    H.inner(2, "OfficeN", "z", -1.2, -x_ - .05, -4.5, "wood_m", "teal_l", dado="wood_d")
    H.inner(2, "OfficeE", "x", -4.6, -z_ - .05, -1.3, "wood_m", "teal_l", [(-3.0, 1.5)], dado="wood_d")
    rug(p, -8.8, -4.4, 5.4, 4.0, "cloth_r", "mustard")
    desk(p, L, -9.6, -4.6, 90, 10, "wood_m", "wood_d", 2.2)
    g = at_(p, -10.75, -4.6, -90)
    held(b(g, (.8, .16, .75), (0, .46, 0), "red_d red red_d", bevel=.05)), held(b(g, (.8, 1.0, .16), (0, .95, .33), "red_d red red_d", bevel=.05)), held(c(g, .28, .36, (0, .2, 0), "iron_d", 8))
    shelf(p, L, -10.9, -1.55, 0, 2.6, 2.2, 21, "wood_d", "record")
    safe(p, L, -7.6, -1.75, 0, .75)
    sofa(p, L, -7.0, -7.1, 180, 2.1, "wood_d wood wood_m")
    picture(p, "z", -1.3, -1, -6.0, 2.1, 1.1, 1.2, "navy_l", "copper")
    # studio one, behind glass
    H.glazed(2, "StudioN", "z", -2.0, 0, 9.2, [(1.4, 1.5)])
    H.glazed(2, "StudioW", "x", 0.0, -z_, -2.1)
    H.glazed(2, "StudioE", "x", 9.2, -z_, -2.1)
    console(p, L, 5.2, -4.3, 0, 3.2)
    chair(p, 4.6, -3.2, 0, "iron_l", "cloth_b"), chair(p, 5.9, -3.2, 0, "iron_l", "cloth_b")
    table(p, L, 4.6, -6.6, 0, 2.2, 1.0, "wood_l", "wood_d")
    microphone(p, 3.0, -6.4, -60), microphone(p, 6.3, -6.5, 60)
    rug(p, 4.6, -6.4, 5.2, 1.9, "navy", "cream_d")
    # the lamp over the studio door
    held(bx(H.part(2, "Inner_StudioN"), (1.5, .42, .2), (1.4, 3.05, -2.0), "iron_d"))
    text(H.part(2, "Inner_StudioN"), "ON AIR", (1.4, 3.05, -2.11), (0, 0, -1), .2, "red_l")
    # record vault: a door like a bank, shelves up to the ceiling
    H.inner(2, "VaultS", "z", 3.8, 2.1, x_ + .05, "teal_l", "iron_l", [(5.0, 1.5)], .3, "copper")
    H.inner(2, "VaultW", "x", 2.0, 3.7, z_ + .05, "teal_l", "iron_l", (), .3)
    for i, x in enumerate((3.6, 6.0, 8.4, 10.8)):
        shelf(p, L, x, 7.35, 0, 2.2, 2.5, 30 + i, "iron_d", "record" if i % 2 else "tape")
    shelf(p, L, 12.35, 5.6, 90, 2.4, 2.5, 40, "iron_d", "record")
    held(c(p, .42, .9, (9.4, .47, 5.3), "wood_d", 10)), held(c(p, .38, .05, (9.4, .96, 5.3), "black", 14)), held(c(p, .12, .06, (9.4, .97, 5.3), "red", 9))
    box_(L, "Gramophone", (.8, 1.0, .8), 9.4, 5.3)
    held(rev(p, [(0, .06), (.5, .16), (.8, .42)], (9.7, 1.0, 5.45), "copper_l copper", 9, tone=lambda j, i: i % 2, rot=(-35, 30, 0)))
    rug(p, 3.6, .9, 11.6, 1.9), rug(p, -7.6, 2.6, 7.0, 1.9)
    sandbags(p, L, -1.6, -.4, 90, 1.8, 3, 6), sandbags(p, L, 7.6, 2.6, 10, 1.8, 3, 7)
    # landing in the north: benches, busts of old voices
    for i, x in enumerate((-2.9, 1.0)):
        held(b(p, (.5, 1.1, .5), (x, .56, 7.1), "cream cream_l cream_d", bevel=.02)), held(ball(p, (x, 1.42, 7.1), .24, ("copper", "copper_l")[i], 7)), held(b(p, (.4, .2, .26), (x, 1.16, 7.1), "copper copper_l copper_d", bevel=.04))
        box_(L, "Bust", (.5, 1.6, .5), x, 7.1)
    sofa(p, L, -9.8, .1, 180, 2.0), plant(p, -11.8, .0, 1.1, 8), plant(p, -5.4, .0, 1.0, 9)


def facade(H, X, Z):
    """Piers from the ground to the roof, bands between the storeys, a portal below the great microphone."""
    for f in range(3):
        S, W = H.part(f, "Wall_S"), H.part(f, "Wall_W")
        for x in (-12.6, -8.75, -5.5, -2.2, 2.2, 5.5, 8.75, 12.6):
            held(bx(S, (.55, HIGH - .02, .34), (x, HIGH / 2, -Z - .15), "cream_l"))
            if f == 0:
                held(bx(S, (.72, .5, .5), (x, .25, -Z - .2), "stone_d"))
        for z in (-7.4, -2.6, 2.6 if f == 0 else 2.0, 7.4):
            held(bx(W, (.34, HIGH - .02, .55), (-X - .15, HIGH / 2, z), "cream_l"))
        if f:
            held(bx(S, (2 * X + .1, .3, .2), (0, .12, -Z - .08), "teal")), held(bx(W, (.2, .3, 2 * Z - .3), (-X - .08, .12, 0), "teal"))
            for x in (-10.4, -7.1, -3.9, 3.9, 7.1, 10.4):       # panels below the windows
                held(bx(S, (1.7, .4, .1), (x, .56, -Z - .03), ("copper", "copper_d")[f - 1]))
    S = H.part(0, "Wall_S")
    # the portal: steps, canopy with lamps under its edge
    held(b(S, (6.4, .13, 1.7), (0, .065, -Z - .84), "stone_l stone stone_d", bevel=0))
    for e in (-1, 1):
        held(b(S, (.5, 3.1, .5), (e * 2.5, 1.55, -Z - 1.0), "teal_d teal teal_d", bevel=.03))
        col(H.lv[0], "Portal", (.5, 3.1, .5), (e * 2.5, 1.55, -Z - 1.0))
    held(b(S, (6.0, .4, 1.9), (0, 3.25, -Z - .95), "teal_d teal teal_d", bevel=0))
    held(bx(S, (5.6, .12, .08), (0, 3.18, -Z - 1.93), "mustard_l"))
    W = H.part(0, "Wall_W")
    held(b(W, (1.3, .22, 3.0), (-X - .65, 2.86, 1.0), "teal_d teal teal_d", bevel=0))


def crown(H, X, Z):
    """The roof: a stepped tower with a microphone of copper, masts, a dish, the machines of the lift."""
    p = H.roof("concrete_d", "teal", .8)
    held(b(p, (6.6, 1.9, 3.4), (0, 1.0, -Z + 2.1), "cream cream_l cream_d", bevel=.05))
    held(b(p, (4.6, 1.5, 2.6), (0, 2.65, -Z + 2.0), "cream cream_l cream_d", bevel=.05))
    held(bx(p, (6.9, .22, 3.7), (0, 1.94, -Z + 2.1), "teal")), held(bx(p, (4.9, .2, 2.9), (0, 3.42, -Z + 2.0), "teal"))
    # ribbed microphone in a ring
    held(rev(p, [(0, .34), (.2, .74), (1.5, .74), (1.95, .42), (2.1, 0)], (0, 4.2, -Z + 2.0), "copper copper_l copper_d", 10, tone=lambda j, i: i % 2))
    for i in range(3):
        held(c(p, .79, .1, (0, 4.6 + .42 * i, -Z + 2.0), "cream_l", 10))
    held(s(p, (0, 3.4, -Z + 2.0), (0, 4.3, -Z + 2.0), .3, "iron_d"))
    for e in (-1, 1):
        held(s(p, (e * 1.2, 3.5, -Z + 2.0), (e * 1.2, 5.4, -Z + 2.0), .16, "iron_d")), held(s(p, (e * 1.25, 5.2, -Z + 2.0), (e * .7, 5.2, -Z + 2.0), .14, "iron_d"))
    # the name of the house in letters as tall as a man, on a frame along the edge
    for y in (.85, 2.75):
        held(bx(p, (21.6, .14, .14), (0, y, -Z + .12), "iron_d"))
    for i in range(10):
        x = -10.7 + 21.4 * i / 9
        held(s(p, (x, .1, -Z + .12), (x, 2.8, -Z + .12), .1, "iron_d")), held(s(p, (x, 2.6, -Z + .16), (x, .1, -Z + 1.1 if abs(x) > 3.6 else -Z + .3), .07, "iron_d"))
    held(bx(p, (21.2, 1.7, .06), (0, 1.8, -Z + .1), "navy_d"))
    text(p, "HALDENMARK RADIO", (0, 1.8, -Z + .06), (0, 0, -1), .92, "glow_red", w=.24)
    # masts and wires
    for x, h in ((-9.6, 6.6), (9.6, 7.6)):
        lattice(p, .1, h, .95, .35, 5, .11, .06, ("red_l",), at=(x, 3.2))
        held(bx(p, (.5, .1, .5), (x, h + .04, 3.2), "iron_d"))
        light(p, "Light_Mast", (x, h + .07, 3.2), .16)
    for q in (0, .5):
        held(tube(p, [(-9.6, 6.2 - q, 3.2), (-4, 5.2 - q, 3.2), (0, 4.95 - q, 3.2), (4, 5.4 - q, 3.2), (9.6, 6.6 - q, 3.2)], .035, "black", 4))
    for x, z, w, d, h in ((-5.2, 5.0, 2.6, 2.0, 1.3), (5.0, 4.6, 2.2, 2.4, 1.0), (-10.4, -3.6, 1.8, 1.8, .9)):
        held(b(p, (w, h, d), (x, h / 2 + .05, z), "steel steel_l steel_d", bevel=.03)), held(c(p, min(w, d) * .36, .12, (x, h + .1, z), "iron_d", 10))
    g = at_(p, 8.6, -4.2, 0, .1)
    held(c(g, .2, 1.4, (0, .7, 0), "steel_d", 8))
    d = grp("g", g, (0, 1.5, 0), rot=(-48, 20, 0))
    held(bowl(d, 1.7, .55, n=14, rows=3)), held(s(d, (0, 0, 0), (0, 1.1, 0), .07, "steel_d")), held(ball(d, (0, 1.15, 0), .14, "red", 6))
