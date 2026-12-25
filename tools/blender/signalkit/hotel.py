"""Signal Mountain: Hotel Longwave. Rooms, doors and flights are repeated in SignalLayout.Houses.cs: change both."""
from signalkit.storeys import *  # noqa: F401,F403
from signalkit.kit import *  # noqa: F401,F403
from signalkit.places import gable_roof

# the rooms along the south front, between the middles of their walls: four on the first floor, three on the second (the last is a suite)
ROOMS = ((-13.6, -7.8), (-7.8, -2.0), (-2.0, 3.8), (3.8, 9.6))
HALL = -1.5                     # wall between the rooms and the passage


@prop("Signal_HotelLongwave", (30, 18.5, 18), 28500, centre=False)
def hotel(r):
    """The grand hotel at the end of the cable car, 28 x 14 m, three storeys, two flights. Guests came for the reception."""
    X, Z = 14.0, 7.0
    H = House(r, X, Z, 3)
    x_, z_ = X - H.t, Z - H.t
    win = lambda xs, y0=.95, y1=2.9, w=1.5: [(x, w, y0, y1) for x in xs]
    look = dict(base="stone_d", frame="white", bars=2, rows=2, trim="wood_d", glass="glass")
    beds = win([(a + e) / 2 + k for a, e in ROOMS for k in (-1.3, 1.3)] + [11.6])
    H.outer(0, "cream", "cream_l", S=win((-11.6, -8.8, -6.0, 5.6, 8.6, 11.6), w=1.9) + [(0, 3.0, 0, 2.7)], W=[(-3.0, 2.0, 0, 2.4)] + win((2.2, 5.0)), N=[(-7.0, 1.8, 0, 2.4)] + win((-11.6, 9.4)), **look)
    H.outer(1, "wood", "cream_l", S=beds, W=win((-4.2, .2, 4.2)), N=win((-11.4, -8.4, -5.6, 9.4)), **look)
    H.outer(2, "wood", "cream_l", S=beds, W=win((-4.2, .2, 4.2)), N=win((-11.4, -8.4, -5.6, 9.4)), **look)
    for f in (0, 1):                # two metres before every foot and behind every head, or nobody gets round
        H.stair(f, "e", -2.1, z_ - 2.2, hand="mustard")
        H.stair(f, "n", x_ - 2.2, -4.6, hand="mustard")
    for f in (1, 2):
        H.deck(f)
    lobby(H, x_, z_)
    first(H, x_, z_)
    second(H, x_, z_)
    front(H, X, Z)
    top(H, X, Z)
    NOTES["Signal_HotelLongwave"] = "Doors: front 3 at x 0, left 2 at z -3, back 1.8 at x -7. Flights along the north and the east wall."


# ---------------------------------------------------------------- furniture of a hotel

def bed(p, L, x, z, yaw=0.0, key="cloth_b", made=True, w=1.5):
    """Head to +z."""
    g = at_(p, x, z, yaw)
    held(b(g, (w, .3, 2.0), (0, .25, 0), "wood_d wood wood_d", bevel=0))
    held(b(g, (w - .08, .22, 1.9), (0, .5, 0), "white cream_l cream", bevel=.05))
    held(bx(g, (w + .1, 1.05, .1), (0, .53, 1.02), "wood_d"))
    for e in (-.36, .36):
        held(b(g, (.56, .14, .36), (e * w / 1.5, .67, .68), "white white cream_l", bevel=.05, rot=(0, 0 if made else e * 50, 0)))
    if made:
        held(b(g, (w + .06, .14, 1.25), (0, .58, -.36), key, bevel=.04))
    else:
        held(b(g, (w * .8, .2, .8), (.2, .64, -.45), key, bevel=.07, rot=(0, 24, 4)))
    box_(L, "Bed", (w + .1, .75, 2.1), x, z, yaw)


def night(p, x, z, seed=0):
    held(b(p, (.45, .5, .4), (x, .27, z), "wood_m wood_l wood_d", bevel=0))
    held(c(p, .06, .2, (x, .62, z), "copper", 7)), held(rev(p, [(0, .17), (.2, .1)], (x, .7, z), ("cream_l cream", "mustard_l mustard")[seed % 2], 8))


def wardrobe(p, L, x, z, yaw=0.0, ajar=False):
    g = at_(p, x, z, yaw)
    held(b(g, (1.3, 2.1, .6), (0, 1.05, 0), "wood_m wood_l wood_d", bevel=0))
    held(bx(g, (1.42, .1, .7), (0, 2.14, 0), "wood_d"))
    for e in (-1, 1):
        if ajar and e > 0:
            held(bx(g, (.6, 1.8, .04), (.86, 1.06, -.52), "wood", rot=(0, 70, 0)))
            held(bx(g, (.56, 1.76, .02), (.31, 1.06, -.305), "black"))
        else:
            held(bx(g, (.58, 1.8, .04), (e * .31, 1.06, -.32), "wood"))
            held(bx(g, (.04, .2, .04), (e * .07, 1.1, -.36), "copper_l"))
    box_(L, "Wardrobe", (1.42, 2.1, .7), x, z, yaw)


def suitcase(p, x, z, yaw, key="cloth_r"):
    g = at_(p, x, z, yaw)
    held(b(g, (.75, .5, .24), (0, .25, 0), key, bevel=.04))
    for e in (-.22, .22):
        held(bx(g, (.05, .54, .28), (e, .25, 0), "wood_d"))
    held(bx(g, (.2, .04, .05), (0, .53, 0), "wood_d"))


def basin(p, L, x, z, yaw=0.0):
    g = at_(p, x, z, yaw)
    held(c(g, .08, .72, (0, .36, .06), "white_d", 8)), held(b(g, (.62, .16, .46), (0, .8, 0), "white white white_d", bevel=.05)), held(bx(g, (.44, .012, .28), (0, .885, -.02), "glass_l"))
    held(bx(g, (.5, .66, .03), (0, 1.62, .2), "glass_l")), held(bx(g, (.56, .72, .02), (0, 1.62, .215), "copper"))
    box_(L, "Basin", (.6, .9, .5), x, z, yaw)


# ---------------------------------------------------------------- the storeys

def lobby(H, x_, z_):
    p, L = H.part(0), H.lv[0]
    H.floor(0, -4.2, x_, -z_, 3.1, ("cream_l", "navy_l"), 1.1)
    H.floor(0, -4.2, 5.3, 3.1, z_, ("cream_l", "navy_l"), 1.1)
    H.floor(0, -x_, -4.2, -z_, .8, ("wood", "wood_l", "wood_m"), seed=5)
    H.floor(0, -9.5, -4.2, .8, z_, ("white", "stone_l"), .7)
    H.floor(0, -x_, -9.5, .8, z_, ("stone_d", "stone"), .8)
    H.floor(0, 5.3, x_, 3.1, z_, ("wood_d", "wood"), .9)
    H.inner(0, "DiningE", "x", -4.2, -z_ - .05, .7, "cream_l", "teal_l", [(-3.0, 2.4)], dado="wood_d")
    H.inner(0, "KitchenS", "z", .8, -x_ - .05, -4.1, "cream_l", "white", [(-6.0, 1.6)], dado="wood_d")
    H.inner(0, "KitchenE", "x", -4.2, .9, z_ + .05, "white", "teal_l", dado="wood_d")
    H.inner(0, "StoreE", "x", -9.5, .9, z_ + .05, "cream_d", "white", [(3.4, 1.4)])
    H.inner(0, "SafeS", "z", 3.1, 5.2, x_ + .05, "teal_l", "navy_l", [(7.2, 1.5)], dado="wood_d")
    H.inner(0, "SafeW", "x", 5.3, 3.2, z_ + .05, "teal_l", "navy_l", dado="wood_d")
    # reception: counter, pigeon holes for the keys, the bell
    rug(p, 0, -3.6, 3.2, 5.2, "cloth_r", "mustard")
    held(b(p, (4.4, 1.05, .7), (8.6, .55, .6), "wood_d wood wood_m", bevel=.03)), held(bx(p, (4.6, .08, .86), (8.6, 1.11, .6), "cream_l"))
    for i in range(6):
        held(bx(p, (.5, .7, .04), (6.75 + .74 * i, .56, .235), "wood_l"))
    box_(L, "Counter", (4.6, 1.15, .86), 8.6, .6)
    held(ball(p, (7.4, 1.2, .5), .1, "copper_l", 7)), held(bx(p, (.7, .05, .5), (8.6, 1.17, .55), "cloth_b", rot=(0, 9, 0))), held(bx(p, (.62, .02, .44), (8.6, 1.2, .55), "paper", rot=(0, 9, 0)))
    held(bx(p, (2.7, 1.1, .16), (9.9, 1.75, 2.92), "wood_d"))
    for i in range(7):
        for j in range(3):
            held(bx(p, (.3, .28, .03), (8.79 + .37 * i, 1.4 + .35 * j, 2.83), "black"))
            if (i * 3 + j * 5) % 4:
                held(bx(p, (.05, .14, .03), (8.79 + .37 * i, 1.4 + .35 * j, 2.8), "copper_l"))
    # they waited here for a car that did not come
    for x, z, yaw in ((-2.6, -5.6, 180), (5.8, -5.7, 180), (8.4, -5.7, 180)):
        sofa(p, L, x, z, yaw, 1.9, "red_d cloth_r red_d")
    table(p, L, 7.1, -3.9, 0, 1.2, .8, "wood_d", "copper")
    for x, z, yaw, k in ((2.4, -5.4, 20, "cloth_r"), (3.1, -5.1, -35, "teal_d"), (2.8, -4.4, 80, "mustard_d"), (-3.3, 1.6, 10, "wood")):
        suitcase(p, x, z, yaw, k)
    box_(L, "Suitcases", (1.3, .6, 1.3), 2.8, -5.0)
    for x in (-1.4, 4.3):
        pillar(p, L, x, 1.2, "wood_l copper wood")
    sandbags(p, L, -1.6, -2.0, 80, 2.4, 3, 11), sandbags(p, L, 3.6, -1.6, -70, 2.4, 3, 12), sandbags(p, L, 8.8, -2.2, 10, 1.8, 3, 13)
    plant(p, -3.4, -.2, 1.1, 11), plant(p, 4.6, 2.5, 1.0, 12)
    held(b(p, (.6, 2.3, .45), (1.5, 1.17, 3.9), "wood_d wood wood_m", bevel=.03)), held(c(p, .22, .05, (1.5, 1.95, 3.65), "cream_l", 12, "z")), held(c(p, .09, .04, (1.5, 1.05, 3.66), "copper_l", 9, "z"))
    box_(L, "Clock", (.6, 2.3, .5), 1.5, 3.9)
    # dining room: some tables still laid
    for i, (x, z) in enumerate(((-11.6, -5.0), (-8.6, -5.2), (-5.9, -5.5), (-8.4, -2.4), (-11.4, -.4), (-6.4, -.8))):
        g = at_(p, x, z)
        if i == 3:                      # breakfast ended early
            held(c(g, .62, .06, (.1, .5, .25), "white", 12, rot=(74, 0, 20))), held(s(g, (0, .42, .1), (.05, .1, -.6), .1, "iron_d"))
            held(bx(g, (.46, .07, .46), (-.9, .2, -.2), "cloth_r", rot=(70, 20, 0)))
            box_(L, "Table", (1.2, .9, .8), x, z, 20)
            continue
        held(c(g, .66, .06, (0, .76, 0), "white", 12)), held(rev(g, [(0, .6), (.3, .67)], (0, .46, 0), "white_d white", 12)), held(c(g, .08, .72, (0, .37, 0), "iron_d", 7))
        held(c(g, .13, .02, (-.3, .8, -.1), "ceramic_l", 9)), held(c(g, .13, .02, (.3, .8, .1), "ceramic_l", 9)), held(c(g, .05, .16, (0, .87, .2), ("red", "teal")[i % 2], 7))
        box_(L, "Table", (1.1, .8, 1.1), x, z)
        chair(p, x - .95, z, -90, "wood_l", "cloth_g"), chair(p, x + .95, z, 90, "wood_l", "cloth_g")
    picture(p, "z", .7, -1, -10.6, 2.0, 1.8, 1.0, "teal_l", "copper"), picture(p, "z", .7, -1, -8.2, 2.0, 1.0, .8, "cloth_b", "copper")
    # kitchen: stove under its hood, a long table
    held(b(p, (2.0, .92, .8), (-8.3, .48, 1.4), "iron_d steel_d black", bevel=0))
    for e in (-.6, 0, .6):
        held(c(p, .2, .03, (-8.3 + e, .955, 1.4), "red_d" if e == 0 else "iron_d", 10))
    held(c(p, .2, .24, (-8.9, 1.11, 1.4), "copper copper_l", 10)), held(c(p, .16, .16, (-7.7, 1.07, 1.4), "steel_l", 10))
    box_(L, "Stove", (2.0, .95, .8), -8.3, 1.4)
    table(p, L, -6.6, 3.6, 0, 2.4, .9, "wood_l", "wood_d")
    for i in range(4):
        held(c(p, .13, .03 + .03 * (i % 2), (-7.4 + .5 * i, .83, 3.6), ("ceramic_l", "white")[i % 2], 9))
    shelf(p, L, -4.55, 4.8, 90, 2.0, 1.9, 61, "steel_d", "file")
    # the store: what was too good for the guests
    for i, (x, z) in enumerate(((-13.1, 2.0), (-13.1, 4.0))):
        shelf(p, L, x, z, -90, 1.8, 2.1, 62 + i, "wood_d", "record")
    for x, z in ((-10.3, 1.5), (-11.1, 1.4)):
        held(c(p, .34, .85, (x, .45, z), "wood_l wood", 10)), held(c(p, .36, .07, (x, .3, z), "iron_d", 10)), held(c(p, .36, .07, (x, .66, z), "iron_d", 10))
    box_(L, "Barrels", (1.5, .9, .7), -10.7, 1.45)
    for i in range(3):
        held(tube(p, [(-12.6 + .5 * i, 3.4, .95 + 5.0), (-12.6 + .5 * i, 2.7, 5.95)], .07, ("red_d", "rust_l", "red_l")[i], 6))
    # behind the reception
    safe(p, L, 10.3, 6.1, 0, .95)
    shelf(p, L, 8.4, 6.35, 0, 2.0, 2.1, 65, "wood_d", "file")
    desk(p, L, 9.3, 4.0, 180, 2)


def room(H, f, i, x0, x1, made, key, seed):
    """One of the south rooms: bed at the party wall in the west, wardrobe, basin, a suitcase that was never closed."""
    p, L = H.part(f), H.lv[f]
    x = x0 + 1.6
    rug(p, x + 1.9, -4.2, 1.5, 2.4, ("cloth_g", "cloth_b", "cloth_r")[seed % 3], "cream_d")
    bed(p, L, x - .1, -5.3, 180, key, made)
    night(p, x + 1.05, -6.3, seed)
    wardrobe(p, L, x0 + .95, HALL - .5, 0, not made)
    basin(p, L, x1 - .6, -2.3 - .2, 90)
    suitcase(p, x1 - 1.2, -5.7, 30 * seed, ("teal_d", "cloth_r", "mustard_d")[seed % 3])


def passage(H, f, x_, z_):
    """What both upper storeys share: the wall of the rooms, the passage, the lounge in the north west, a room in the north east."""
    H.floor(f, -x_, 9.6, -z_, HALL, ("wood_l", "wood", "wood_m"), seed=20 + f)
    H.floor(f, 9.6, x_, -z_, HALL, ("cream_d", "stone_l"), 1.0)
    H.floor(f, -x_, x_, HALL, 1.9, ("cream_d", "stone_l"), 1.0)
    H.floor(f, -4.2, 6.5, 1.9, z_, ("cream_d", "stone_l"), 1.0)
    H.floor(f, 6.5, x_, 1.9, 4.0, ("cream_d", "stone_l"), 1.0)
    H.floor(f, -x_, -4.2, 1.9, z_, ("wood_d", "wood"), .9)
    H.floor(f, 6.5, x_, 4.0, z_, ("wood_d", "wood"), .9)
    p = H.part(f)
    rug(p, -2.2, .2, 20.5, 1.3, "cloth_r", "mustard")
    H.inner(f, "LoungeE", "x", -4.2, 2.0, z_ + .05, "teal_l", "mustard_l", dado="wood_d")


def first(H, x_, z_):
    p, L = H.part(1), H.lv[1]
    passage(H, 1, x_, z_)
    H.inner(1, "RoomsN", "z", HALL, -x_ - .05, 9.7, "cream_l", "mustard_l", [(-10.0, 1.4), (-4.4, 1.4), (1.4, 1.4), (7.2, 1.4)], dado="wood_d")
    # somebody made a way from room to room, so nobody had to use the passage
    H.inner(1, "Party1", "x", ROOMS[0][1], -z_ - .05, HALL - .1, "cream_l", "teal_l", [(-3.9, 1.5)], trim="stone_d")
    H.inner(1, "Party2", "x", ROOMS[1][1], -z_ - .05, HALL - .1, "teal_l", "cream_l")
    H.inner(1, "Party3", "x", ROOMS[2][1], -z_ - .05, HALL - .1, "cream_l", "teal_l", [(-3.9, 1.5)], trim="stone_d")
    H.inner(1, "RoomsE", "x", 9.6, -z_ - .05, HALL - .1, "teal_l", "mustard_l", dado="wood_d")
    for i, (a, e) in enumerate(ROOMS):
        room(H, 1, i, a, e, i % 2 == 0, ("cloth_b", "cloth_r", "teal", "mustard")[i], i)
    # the lounge: they listened together, every evening at eight
    H.inner(1, "LoungeS", "z", 1.9, -x_ - .05, -4.1, "mustard_l", "teal_l", [(-6.4, 2.0), (-12.0, 1.4)], dado="wood_d")
    held(b(p, (1.5, 1.5, .6), (-9.2, .77, 6.2), "wood_d wood wood_m", bevel=.06)), held(c(p, .36, .03, (-9.2, 1.05, 5.88), "cloth_g", 14, "z")), held(bx(p, (.9, .16, .03), (-9.2, .5, 5.88), "mustard_l"))
    box_(L, "Radio", (1.5, 1.5, .6), -9.2, 6.2)
    sofa(p, L, -11.8, 4.2, -90, 2.0, "teal_d teal teal_d"), sofa(p, L, -6.6, 4.6, 90, 2.0, "teal_d teal teal_d")
    rug(p, -9.2, 4.2, 3.2, 2.4, "navy", "cream_d")
    table(p, L, -9.2, 3.9, 0, 1.3, .7, "wood_d", "copper")
    plant(p, -13.0, 6.1, 1.1, 15)
    # linen room
    H.inner(1, "LinenS", "z", 4.0, 6.4, x_ + .05, "mustard_l", "white", [(9.8, 1.8)], dado="wood_d")
    H.inner(1, "LinenW", "x", 6.5, 4.1, z_ + .05, "mustard_l", "white", dado="wood_d")
    for i, x in enumerate((7.8, 12.4)):
        shelf(p, L, x, 6.35, 0, 2.0, 2.1, 70 + i, "white_d", "file")
    for i in range(4):
        held(b(p, (.7, .24, .5), (12.9, .14 + .25 * i, 4.9), ("white white cream_l", "cream_l white cream")[i % 2], bevel=.06, rot=(0, 5 * i, 0)))
    box_(L, "Linen", (.75, 1.0, .6), 12.9, 4.9)
    sandbags(p, L, -5.2, .2, 90, 1.8, 3, 16), sandbags(p, L, 5.6, .4, 80, 1.8, 3, 17)
    plant(p, 6.0, 1.6, 1.0, 16)


def second(H, x_, z_):
    p, L = H.part(2), H.lv[2]
    passage(H, 2, x_, z_)
    H.inner(2, "RoomsN", "z", HALL, -x_ - .05, 9.7, "cream_l", "mustard_l", [(-10.0, 1.4), (-4.4, 1.5), (1.4, 1.4), (7.2, 1.8)], dado="wood_d")
    H.inner(2, "Party1", "x", ROOMS[0][1], -z_ - .05, HALL - .1, "cream_l", "red_d")
    H.inner(2, "Party2", "x", ROOMS[1][1], -z_ - .05, HALL - .1, "red_d", "cream_l")
    H.inner(2, "RoomsE", "x", 9.6, -z_ - .05, HALL - .1, "cream_l", "mustard_l", dado="wood_d")
    room(H, 2, 0, *ROOMS[0], False, "cloth_b", 4)
    # 207: whoever lived here listened to the mountain, not to the programme
    a, e = ROOMS[1]
    bed(p, L, a + .72, -5.4, 180, "cloth_g", False, 1.0)
    desk(p, L, e - 1.35, -6.0, 180, 1, w=2.2)
    chair(p, e - 1.35, -5.0, 0)
    for i in range(3):                  # receivers piled on each other
        held(b(p, (.7 - .1 * i, .42, .45), (e - .55, .25 + .43 * i, -4.3), ("steel_d steel iron_d", "teal_d teal teal_d", "wood_d wood wood_m")[i], bevel=.03))
        held(c(p, .11, .03, (e - .93 + .05 * i, .26 + .43 * i, -4.35), ("mustard_l", "red_l", "cream_l")[i], 9, "x"))
    box_(L, "Receivers", (.75, 1.3, .5), e - .55, -4.3)
    for i in range(9):                  # notes, joined by a red thread
        held(bx(p, (.03, .26, .2), (a + .125, 1.35 + .36 * (i % 3), -4.0 + .55 * (i // 3) + .06 * (i % 2)), ("paper", "cream_l", "white")[i % 3]))
    held(tube(p, [(a + .16, 1.4, -4.0), (a + .16, 2.0, -3.4), (a + .16, 1.45, -2.9)], .02, "red", 4))
    # the suite: two rooms in one, the crew of the house sleeps here
    rug(p, 3.6, -4.2, 4.6, 2.6, "cloth_b", "mustard")
    bed(p, L, -.6, -5.3, 180, "cloth_r", True, 1.8)
    night(p, .75, -6.3, 1)
    sofa(p, L, 4.6, -6.0, 180, 2.1, "cloth_g mustard_l cloth_g")
    table(p, L, 4.5, -4.4, 0, 1.5, .8, "wood_d", "copper")
    wardrobe(p, L, -1.1, HALL - .5, 0), wardrobe(p, L, 4.6, HALL - .5, 0, True)
    held(b(p, (.9, .62, 1.7), (8.8, .33, -5.4), "white white white_d", bevel=.1)), held(bx(p, (.66, .012, 1.4), (8.8, .65, -5.4), "glass_l"))
    box_(L, "Bath", (.9, .65, 1.7), 8.8, -5.4)
    # card room of the guards, trunks of guests who never came back for them
    H.inner(2, "LoungeS", "z", 1.9, -x_ - .05, -4.1, "mustard_l", "teal_l", [(-7.0, 2.0)], dado="wood_d")
    table(p, L, -10.4, 4.2, 0, 1.9, 1.1, "cloth_g", "wood_d")
    for x, z, yaw in ((-11.8, 4.2, -90), (-9.0, 4.2, 90), (-10.4, 5.2, 0)):
        chair(p, x, z, yaw)
    for i in range(6):
        held(bx(p, (.09, .008, .13), (-10.9 + .2 * i, .81, 4.2 + .1 * (i % 3)), ("white", "red_l")[i % 2], rot=(0, 31 * i, 0)))
    for i in range(3):
        bed(p, L, -13.0 + 2.9 * i + (2.0 if i == 2 else 0), 5.5, 0, ("teal_d", "cloth_b", "teal_d")[i], i != 1, .9) if i != 1 else None
    H.inner(2, "TrunksS", "z", 4.0, 6.4, x_ + .05, "mustard_l", "cream_d", [(9.8, 1.8)], dado="wood_d")
    H.inner(2, "TrunksW", "x", 6.5, 4.1, z_ + .05, "mustard_l", "cream_d", dado="wood_d")
    g_ = random.Random(9)
    for i, (x, z, w, h) in enumerate(((7.4, 6.0, 1.2, .8), (8.8, 6.1, 1.0, .6), (10.6, 6.0, 1.3, .9), (12.7, 5.9, 1.2, .7), (12.8, 4.8, 1.0, .8))):
        g = at_(p, x, z, g_.uniform(-8, 8))
        k = ("wood wood_l wood_d", "teal_d teal teal_d", "red_d cloth_r red_d")[i % 3]
        held(b(g, (w, h, .75), (0, h / 2, 0), k, bevel=.04))
        for e_ in (-.3, .3):
            held(bx(g, (.08, h + .02, .78), (e_ * w, h / 2, 0), "iron_d"))
        box_(L, "Trunk", (w, h, .75), x, z)
        if i % 2 == 0:
            suitcase(p, x, z, 10 * i, "mustard_d") if False else held(b(g, (w * .7, .34, .5), (0, h + .18, 0), "mustard_d mustard mustard_d", bevel=.04))
    sandbags(p, L, -7.2, .3, 90, 1.8, 3, 19), sandbags(p, L, 5.0, .4, 95, 1.8, 3, 20)
    plant(p, 6.0, 1.6, 1.0, 18), plant(p, -13.0, .9, 1.1, 19)


# ---------------------------------------------------------------- outside

def front(H, X, Z):
    """Balconies in carved wood along the south front, a porch of stone, shutters."""
    for f in range(3):
        S, W = H.part(f, "Wall_S"), H.part(f, "Wall_W")
        for x in (-13.8, 13.8):
            held(bx(S, (.42, HIGH - .02, .3), (x, HIGH / 2, -Z - .13), "stone_l" if f == 0 else "wood_d"))
        if f == 0:
            for x in (-10.2, -7.4, -4.0, 4.0, 7.1, 10.1):
                held(b(S, (.6, 3.3, .34), (x, 1.65, -Z - .15), "stone stone_l stone_d", bevel=.05))
            continue
        for q, P, n in ((S, "s", 2 * X), (W, "w", 2 * Z)):
            held(bx(q, (n + .1, .3, .22) if P == "s" else (.22, .3, n - .3), (0, .1, -Z - .09) if P == "s" else (-X - .09, .1, 0), "wood_d"))
        for a, e in ROOMS:              # one balcony for every room
            mid = (a + e) / 2
            held(bx(S, (4.9, .14, 1.1), (mid, .12, -Z - .6), "wood_m"))
            for x in (-2.2, 2.2):
                held(s(S, (mid + x, .06, -Z - 1.0), (mid + x, -.75, -Z - .05), .13, "wood_d"))
            held(bx(S, (4.9, .1, .14), (mid, 1.06, -Z - 1.08), "wood_d"))
            for i in range(9):
                held(bx(S, (.4, .8, .05), (mid - 2.2 + .55 * i, .6, -Z - 1.08), ("wood_l", "wood")[i % 2]))
            for x in (-2.42, 2.42):
                held(bx(S, (.08, .92, 1.0), (mid + x, .62, -Z - .58), "wood"))
            for x in (-1.3, 1.3):       # boxes with what is left of the geraniums
                held(b(S, (1.2, .22, .26), (mid + x, 1.2, -Z - 1.12), "wood_m", bevel=0))
                for i in range(3):
                    held(ball(S, (mid + x - .4 + .4 * i, 1.38, -Z - 1.12), .13, ("red", "pine", "red_l", "pine_l")[(i + f) % 4], 5))
    S = H.part(0, "Wall_S")
    held(b(S, (5.6, .13, 2.0), (0, .065, -Z - .98), "stone_l stone stone_d", bevel=0))
    for e in (-1, 1):
        held(b(S, (.6, 2.9, .6), (e * 2.2, 1.55, -Z - 1.45), "stone stone_l stone_d", bevel=.06))
        col(H.lv[0], "Porch", (.6, 3.0, .6), (e * 2.2, 1.5, -Z - 1.45))
    held(b(S, (5.4, .3, 2.2), (0, 3.15, -Z - 1.08), "wood_d wood wood_m", bevel=0))
    held(bx(S, (4.6, .7, .1), (0, 3.62, -Z - 2.06), "navy_d")), held(bx(S, (4.76, .86, .06), (0, 3.62, -Z - 2.02), "copper"))
    text(S, "LONGWAVE", (0, 3.62, -Z - 2.13), (0, 0, -1), .5, "mustard_l", w=.24)
    W = H.part(0, "Wall_W")
    held(b(W, (1.3, .2, 2.8), (-X - .65, 2.8, -3.0), "wood_d wood wood_d", bevel=0))


def top(H, X, Z):
    """A steep roof with dormers, the name along the ridge in red light, chimneys, an aerial somebody added in the night."""
    p = H.lv[-1]
    gable_roof(p, X, Z, 0, 4.6, "red_d", "wood", "red", 13)
    col(p, "Top", (2 * X, .3, 2 * Z), (0, -.05, 0))
    slope = lambda z: 4.6 * (1 - abs(z) / Z)
    for x in (-9.2, -3.1, 3.1, 9.2):    # dormers to the south
        z = -4.6
        held(b(p, (2.0, 1.7, 2.6), (x, slope(z) + .35, z + .5), "wood wood_l wood_d", bevel=0))
        held(bx(p, (1.1, 1.0, .06), (x, slope(z) + .5, z - .83), "white")), held(bx(p, (.9, .8, .06), (x, slope(z) + .5, z - .87), "glass"))
        for e in (-1, 1):
            held(bx(p, (1.35, .14, 3.0), (x + e * .56, slope(z) + 1.5, z + .4), "red_d", rot=(0, 0, -e * 36)))
    for x, z in ((-6.2, 1.6), (7.0, 1.8)):
        held(b(p, (1.0, 2.6, .9), (x, slope(z) + .8, z), "stone stone_l stone_d", bevel=.05)), held(bx(p, (1.2, .2, 1.1), (x, slope(z) + 2.15, z), "stone_d"))
    held(bx(p, (15.6, .12, .14), (0, 4.95, -.25), "iron_d"))
    for i in range(7):
        x = -7.5 + 2.5 * i
        held(s(p, (x, 4.3, -.25), (x, 6.5, -.25), .09, "iron_d"))
    held(bx(p, (15.4, 1.5, .06), (0, 5.75, -.28), "navy_d"))
    text(p, "HOTEL LONGWAVE", (0, 5.75, -.33), (0, 0, -1), .82, "glow_red", w=.24)
    held(s(p, (11.6, 3.0, .6), (11.6, 7.4, .6), .1, "steel_d"))
    for i in range(4):
        held(s(p, (11.6 - .9 + .15 * i, 5.4 + .55 * i, .6), (11.6 + .9 - .15 * i, 5.4 + .55 * i, .6), .05, "steel_l"))
