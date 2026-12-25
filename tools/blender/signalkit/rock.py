"""Signal Mountain: the mountain itself. Cliffs, ramps, stairs, loose rock and what the wind lets grow.

A cliff stands with the border of its two levels at z = 0: its face reaches down to z = -2, its back lies below the upper
ground. The faces have no seams of one shape, they simply overlap, so a wall may bend by any angle.
"""
from signalkit.kit import *  # noqa: F401,F403


def face(r, seed, notch=None, half=3.0):
    """Two rows of standing slabs in front of a dark core."""
    g = random.Random(seed)
    bx(r, (half * 2 + .5, 3.85, .9), (0, 1.925, .12), "rock_d")
    x = -half - .15
    i = 0
    while x < half - .2:
        w = min(g.uniform(1.25, 2.1), half + .35 - x)
        hi = 4.0 + g.uniform(.02, .16) if notch is None or abs(x + w / 2 - notch) > .8 else 3.1
        slab(r, (x + w / 2, 0, -.42 + g.uniform(-.14, .1)), (w * 1.16, hi, 1.35), seed * 31 + i, 6)
        x += w
        i += 1
    x = -half + g.uniform(-.2, .3)
    while x < half - .5:
        w = g.uniform(.95, 1.8)
        slab(r, (x + w / 2, 0, -1.12 + g.uniform(-.12, .12)), (w * 1.1, g.uniform(1.0, 2.7), g.uniform(.9, 1.2)), seed * 57 + i, 6, top=.74, tilt=.16)
        x += w * g.uniform(1.0, 1.5)
        i += 1
    for q in range(4):
        x = g.uniform(-half + .3, half - .3)
        rock(r, (x, 0, -1.66 + g.uniform(-.1, .1)), (g.uniform(.4, .8), g.uniform(.25, .5), g.uniform(.4, .6)), seed * 71 + q, 5)
    for q in range(2):
        tuft(r, (g.uniform(-half + .5, half - .5), .0, -1.8), .4, seed + q)


@prop("Signal_Cliff_A", (7.26, 4.16, 2.61), 900, centre=False)
def cliff_a(r):
    face(r, 3)


@prop("Signal_Cliff_B", (6.7, 4.16, 2.6), 900, centre=False)
def cliff_b(r):
    face(r, 8, notch=.6)
    tuft(r, (.6, 3.05, -.6), .5, 4)
    rock(r, (.9, 3.0, -.35), (.6, .5, .5), 90, 5)


@prop("Signal_Cliff_C", (6.81, 4.12, 2.59), 1000, centre=False)
def cliff_c(r):
    """The mountain has been wired: brackets and a cable run across its face."""
    face(r, 14)
    pts = [(-3.2, 2.9, -1.3), (-1.6, 2.55, -1.42), (0, 2.8, -1.38), (1.5, 2.5, -1.42), (3.2, 2.9, -1.3)]
    held(tube(r, pts, .045, "black", 5))
    for x, y, z in pts[1:4]:
        s(r, (x, y + .06, z), (x, y + .12, -.6), .09, "iron_l")


@prop("Signal_CliffPost", (3.08, 4.25, 2.8), 420, centre=False)
def cliff_post(r):
    """Buttress for the bends of a wall."""
    slab(r, (0, 0, 0), (2.5, 4.25, 2.4), 201, 7)
    slab(r, (-.85, 0, -.75), (1.5, 2.7, 1.4), 202, 6, top=.72, tilt=.15)
    slab(r, (.8, 0, -.85), (1.4, 1.6, 1.3), 203, 6, top=.72, tilt=.15)
    rock(r, (-.2, 0, -1.35), (.7, .45, .5), 204, 5)


@prop("Signal_RampSide", (2.35, 4.1, .95), 260, centre=False)
def ramp_side(r):
    """Two metres of rock against the bare side of a ramp, front -z. Scaled in height to what is open there."""
    slab(r, (-.6, 0, -.05), (1.25, 4.1, .72), 211, 6)
    slab(r, (.55, 0, -.02), (1.2, 3.9, .8), 212, 6)
    slab(r, (.0, 0, -.3), (.9, 2.3, .5), 213, 5, top=.74, tilt=.12)


def curb(r, half, seed, step=1.35):
    """Boulders along both sides of a slope of 4 m over 16 m."""
    g = random.Random(seed)
    for e in (-1, 1):
        z, i = .5, 0
        while z < 15.6:
            q = g.uniform(1.1, 1.9)
            y = z / 4
            hh = y + g.uniform(.35, .75)
            slab(r, (e * (half - .3), 0, z + q / 2 - .3), (g.uniform(.7, .9), hh, q * 1.12), seed * 13 + i + 40 * (e + 1), 5, top=.8, tilt=.15)
            z += q
            i += 1


@prop("Signal_Ramp", (8.24, 4.41, 16.35), 1500, centre=False)
def ramp(r):
    """Gravel road up a level: foot at z = 0, top at z = 16, wheel tracks and a drain across it."""
    half = 4.0
    skin(r, [([(-half + .3, 0.012, 0), (half - .3, .012, 0), (half - .3, 4.0, 16), (-half + .3, 4.0, 16)], "path", (0, 1, -.25))])
    for x in (-1.5, 1.5):
        skin(r, [([(x - .42, .03, .1), (x + .42, .03, .1), (x + .42, 3.99, 15.9), (x - .42, 3.99, 15.9)], "gravel", (0, 1, -.25))])
    skin(r, [([(-half, 0, 0), (-half + .3, 0, 0), (-half + .3, 4, 16), (-half, 4, 16)], "rock_d", (0, 1, 0)), ([(half - .3, 0, 0), (half, 0, 0), (half, 4, 16), (half - .3, 4, 16)], "rock_d", (0, 1, 0))])
    curb(r, half, 5)
    for z in (4.2, 8.4, 12.6):
        held(beam(r, (-3.3, z / 4 + .03, z), (3.3, z / 4 + .03, z + .5), .2, .1, "wood_d wood wood_d"))


@prop("Signal_Stairs", (6.24, 5.15, 16.95), 2600, centre=False)
def stairs(r):
    """The pilgrims' stairs: slabs of rock, a rope on iron posts, ribbons on it."""
    half = 3.0
    g = random.Random(4)
    skin(r, [([(-half, 0, 0), (half, 0, 0), (half, 4, 16), (-half, 4, 16)], "rock_d", (0, 1, -.25))])
    n = 26
    for i in range(n):
        z = 16 * (i + .5) / n
        w = half * 2 - 1.1 + g.uniform(-.25, .15)
        held(b(r, (w, .2, 16 / n * .93), (g.uniform(-.08, .08), z / 4 + .03, z), g.choice(("stone_d stone stone_l", "stone_d stone_d stone", "stone_d stone stone_l")), bevel=0, rot_y=g.uniform(-1.6, 1.6)))
    curb(r, half, 9)
    posts = [(half - .62, z / 4, z) for z in (.8, 4.4, 8, 11.6, 15.2)]
    for x, y, z in posts:
        c(r, .045, 1.3, (x, y + .6, z), "iron", 6)
        ball(r, (x, y + 1.27, z), .08, "iron_l", 6)
    for a, e in zip(posts, posts[1:]):
        mid = tuple((p + q) / 2 for p, q in zip(a, e))
        tube(r, [(a[0], a[1] + 1.15, a[2]), (mid[0], mid[1] + .92, mid[2]), (e[0], e[1] + 1.15, e[2])], .028, "rope", 4)
        for k, q in enumerate((.25, .42, .6, .78)):
            p = [a[j] + (e[j] - a[j]) * q for j in range(3)]
            y = p[1] + 1.15 - .92 * q * (1 - q)
            col_ = ("cloth_r", "cloth_w", "cloth_b", "cloth_g")[(k + int(a[2])) % 4]
            held(bx(r, (.025, .3, .16), (p[0], y - .13, p[2]), col_, rot=(g.uniform(-12, 12), 0, 0)))


@prop("Signal_Rock_A", (1.4, 0.9, 1.2), 90)
def rock_a(r):
    rock(r, (0, 0, 0), (1.4, .9, 1.2), 301, 7)


@prop("Signal_Rock_B", (2.4, 1.7, 1.97), 170)
def rock_b(r):
    rock(r, (-.1, 0, .1), (2.2, 1.7, 1.8), 305, 7)
    rock(r, (.75, 0, -.6), (.9, .7, .8), 306, 6)


@prop("Signal_Rock_C", (3.6, 2.6, 2.95), 260)
def rock_c(r):
    slab(r, (.3, 0, .3), (2.8, 2.6, 2.3), 311, 7, top=.68, tilt=.2)
    slab(r, (-1.1, 0, -.4), (1.6, 1.5, 1.7), 312, 6, top=.7, tilt=.2)
    rock(r, (.7, 0, -1.1), (1.0, .6, .8), 313, 6)


@prop("Signal_Needle", (3.18, 6.5, 2.66), 330)
def needle(r):
    """Rock needles between the levels, landmarks for the way."""
    slab(r, (.2, 0, .2), (2.1, 6.5, 2.0), 321, 7, top=.42, tilt=.3, lean=(.3, .2))
    slab(r, (-.85, 0, -.4), (1.5, 4.1, 1.5), 322, 6, top=.45, tilt=.3)
    slab(r, (.95, 0, -.7), (1.4, 2.4, 1.4), 323, 6, top=.55, tilt=.3)
    rock(r, (-.2, 0, -1.2), (.8, .5, .7), 324, 5)


@prop("Signal_Pine", (2.45, 4.75, 2.44), 420, centre=False)
def pine(r):
    """Mountain pine, combed to one side by the wind."""
    limb(r, [(0, -.05, 0), (.1, 1.2, .04), (.42, 2.6, 0), (.95, 4.3, .05)], (.2, .15, .1, .04), "bark", 6)
    for i, (x, y, z, R, h) in enumerate(((.45, 1.35, 0, 1.25, .95), (.72, 2.1, .05, 1.05, .95), (.9, 2.85, 0, .82, .95), (1.12, 3.6, .05, .52, 1.15))):
        rev(r, [(0, R * .55), (.12, R), (h * .55, R * .52), (h, 0 if i == 3 else R * .12)], (x, y, z), ("pine_d pine pine_l", "pine_d pine pine_l")[i % 2], 7,
            tone=lambda j, k, i=i: 0 if j == 0 else (2 if (k + i) % 3 == 0 else 1), jag=lambda j, k: (.16 if k % 2 else -.1) if j == 1 else 0)
    rock(r, (-.25, 0, -.2), (.6, .3, .5), 331, 5)


@prop("Signal_PineDead", (2.05, 3.6, 0.9), 260, centre=False)
def pine_dead(r):
    limb(r, [(0, -.05, 0), (.08, 1.1, 0), (.35, 2.3, .05), (.8, 3.6, .1)], (.19, .14, .09, 0), "stone_l", 6)
    for a, e in (((.1, 1.2, 0), (-.65, 1.9, -.2)), ((.2, 1.7, 0), (1.3, 2.3, -.35)), ((.32, 2.2, .04), (-.3, 2.95, .4)), ((.5, 2.7, .06), (1.4, 3.1, .3)), ((.05, .8, 0), (.75, 1.15, .55))):
        mid = tuple((p + q) / 2 + (.06 if i == 1 else 0) for i, (p, q) in enumerate(zip(a, e)))
        limb(r, [a, mid, e], (.07, .05, 0), "stone_h", 4)
    rock(r, (.1, 0, .1), (.7, .28, .6), 335, 5)


@prop("Signal_Heath", (1.46, 0.53, 1.28), 330)
def heath(r):
    """Cushions of mountain heath."""
    for i, (x, z, R) in enumerate(((-.3, .1, .46), (.32, .22, .4), (.05, -.32, .36), (.5, -.2, .24), (-.52, -.25, .22))):
        rev(r, [(-.02, R * .85), (R * .4, R), (R * .85, R * .7), (R * 1.15, 0)], (x, 0, z), "grass_d heath heath_l", 7, tone=lambda j, k, i=i: 0 if j == 0 else (1 + (k + i + j) % 2))


@prop("Signal_Grass", (0.83, 0.58, 0.78), 90)
def grass(r):
    tuft(r, (0, 0, 0), .62, 4, "grass_d grass", 7, .62)
    tuft(r, (.12, 0, -.1), .4, 9, "grass_l grass", 5, .9)


@prop("Signal_Flowers", (0.71, 0.37, 0.58), 200)
def flowers(r):
    g = random.Random(8)
    tuft(r, (0, 0, 0), .3, 5, "grass_d grass", 6, 1.0)
    for i in range(7):
        a, q = TAU * i / 7, g.uniform(.14, .4)
        x, z, h = math.cos(a) * q, math.sin(a) * q * .85, g.uniform(.2, .36)
        s(r, (x * .5, 0, z * .5), (x, h, z), .02, "grass_d")
        c(r, .055, .035, (x, h, z), "flower" if i % 3 else "flower_w", 5)


@prop("Signal_Cairn", (1.15, 1.62, 1.06), 230)
def cairn(r):
    """Piled stones that mark the goat path."""
    y = 0
    for i, (w, h) in enumerate(((1.15, .36), (.88, .32), (.66, .28), (.48, .24), (.3, .2))):
        rock(r, (.03 * (-1) ** i, y - .04 * (i > 0), .03 * (-1) ** (i // 2)), (w, h + .06, w * .92), 341 + i, 6, sink=.0)
        y += h
    s(r, (.0, 1.2, 0), (.05, 1.62, 0), .035, "wood")
    held(bx(r, (.26, .16, .02), (.19, 1.52, 0), "cloth_r"))


# ================================================================ around the map

@prop("Signal_Peak_A", (17, 17, 13), 420, centre=False)
def peak_a(r):
    """The mountains behind the northern and the eastern border."""
    slab(r, (0, 0, 1), (11, 17, 9), 701, 8, top=.3, tilt=.4, lean=(1.2, .4))
    slab(r, (-4.8, 0, -.6), (7.5, 11, 7.5), 702, 7, top=.34, tilt=.4)
    slab(r, (4.8, 0, -1.2), (7, 8, 7), 703, 7, top=.4, tilt=.4)
    slab(r, (-.8, 0, -4), (6, 5, 5), 704, 6, top=.5, tilt=.3)


@prop("Signal_Peak_B", (18, 12, 12), 420, centre=False)
def peak_b(r):
    slab(r, (-2.4, 0, 1), (10, 12, 8), 711, 8, top=.34, tilt=.4)
    slab(r, (4.4, 0, .3), (8.5, 9, 8), 712, 7, top=.36, tilt=.4, lean=(.6, 0))
    slab(r, (.8, 0, -3.4), (7, 4.4, 5), 713, 6, top=.5, tilt=.3)
    slab(r, (-6.6, 0, -1.6), (5, 5.5, 5), 714, 6, top=.45, tilt=.3)


@prop("Signal_Cloud", (22, 4, 13), 420, centre=False)
def cloud(r):
    """One wave of the sea of clouds."""
    for i, (x, z, R, h) in enumerate(((0, 0, 5.4, 4.2), (-6, .8, 4.2, 3.0), (6.2, -.4, 4.4, 3.3), (-2.6, -3.6, 3.6, 2.4), (3.4, 3.4, 3.8, 2.7), (-9, -1.2, 2.4, 1.7), (9.4, 1.4, 2.3, 1.6))):
        rev(r, [(0, R), (h * .45, R * .93), (h * .82, R * .6), (h, 0)], (x, 0, z), "cloud_d cloud", 9, tone=lambda j, k: 0 if j == 0 else 1)
