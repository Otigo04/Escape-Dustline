"""Signal Mountain: parts for houses with storeys. A house has the children L0, L1, L2 and Roof (StoreyBuilding), 4 m each. In a storey
the outer walls are Wall_N/E/S/W, partitions Inner_*, flights Stair_*, everything else Rooms. Doors look to -z and -x, and so
do the open sides of the flights: that is where the camera is.
"""
from mathutils import Vector

from signalkit.kit import *  # noqa: F401,F403
from signalkit.places import wall, pane, doorway

HIGH, DECK, RUN, STEPS = 4.0, .3, 6.6, 16


class House:
    def __init__(self, r, X, Z, floors, t=.4):
        self.r, self.X, self.Z, self.floors, self.t = r, X, Z, floors, t
        self.lv = [pivot(r, f"L{f}", (0, HIGH * f, 0)) for f in range(floors)] + [pivot(r, "Roof", (0, HIGH * floors, 0))]
        self.p, self.holes = {}, [[] for _ in range(floors + 1)]

    def part(self, f, name="Rooms"):
        if (f, name) not in self.p:
            self.p[f, name] = pivot(self.lv[f], name)
        return self.p[f, name]

    def _solid(self, f, ax, d, sg, a0, a1, t, holes, h=HIGH - DECK + .02):
        """Boxes of a wall, up to the slab above it. A wall as high as the floor over it would cut the ways up there."""
        q = a0
        for lo, hi in sorted((o[0] - o[1] / 2, o[0] + o[1] / 2) for o in holes if o[2] <= 0) + [(a1, a1)]:
            if lo - q > .05:
                mid, w, off = (q + lo) / 2, lo - q, d - sg * t / 2
                col(self.lv[f], "Wall", (w, h, t) if ax == "z" else (t, h, w), (mid, h / 2, off) if ax == "z" else (off, h / 2, mid))
            q = hi

    def outer(self, f, out, inn, S=(), N=(), W=(), E=(), base=None, frame="white", bars=2, rows=1, trim="wood_d", glass="glass"):
        X, Z, t = self.X, self.Z, self.t
        for nm, ax, d, sg, holes, a in (("S", "z", -Z, -1, S, X), ("N", "z", Z, 1, N, X), ("W", "x", -X, -1, W, Z - t), ("E", "x", X, 1, E, Z - t)):
            p = self.part(f, "Wall_" + nm)
            wall(p, p, ax, d, sg, -a, a, HIGH, t, out, inn, holes, False, ax == "z", base if f == 0 else None, solid=False)
            self._solid(f, ax, d, sg, -a, a, t, holes)
            for h in holes:
                if h[2] <= 0:
                    doorway(p, ax, d, sg, t, h[0], h[1], h[3], trim, f == 0)
                else:
                    pane(p, ax, d, sg, t, h, frame, bars, rows, glass)

    def inner(self, f, name, ax, d, a0, a1, a="cream", e="cream", doors=(), t=.2, trim="wood_d", dado=None):
        """Partition, its middle plane at d. doors = (middle, width). a: colour of the side towards -, e: towards +."""
        p = self.part(f, "Inner_" + name)
        holes = [(x, w, 0, 2.4) for x, w in doors]
        wall(p, p, ax, d - t / 2, -1, a0, a1, HIGH - .02, t, a, e, holes, base=dado, solid=False)
        self._solid(f, ax, d - t / 2, -1, a0, a1, t, holes)
        for x, w in doors:
            doorway(p, ax, d - t / 2, -1, t, x, w, 2.4, trim, False)
        return p

    def glazed(self, f, name, ax, d, a0, a1, doors=(), key="teal_d", sill="wood"):
        """Partition of glass over a wooden sill."""
        p = self.part(f, "Inner_" + name)
        size = (lambda a, y, q: (a, y, q)) if ax == "z" else (lambda a, y, q: (q, y, a))
        at = (lambda a, y: (a, y, d)) if ax == "z" else (lambda a, y: (d, y, a))
        q = a0
        for lo, hi in sorted((x - w / 2, x + w / 2) for x, w in doors) + [(a1, a1)]:
            w, mid = lo - q, (q + lo) / 2
            if w > .1:
                held(bx(p, size(w, .9, .16), at(mid, .45), sill))
                held(bx(p, size(w, 1.7, .05), at(mid, 1.8), "glass_l"))
                held(bx(p, size(w, .14, .2), at(mid, .95), key))
                n = max(1, round(w / 1.6))
                for i in range(n + 1):
                    held(bx(p, size(.11, 1.68, .15), at(q + .055 + (w - .11) * i / n, 1.85), key))
                col(self.lv[f], "Glass", size(w, 2.8, .2), at(mid, 1.4))
            q = hi
        held(bx(p, size(a1 - a0, .16, .22), at((a0 + a1) / 2, 2.76), key))

    def floor(self, f, x0, x1, z0, z1, keys, w=.8, y=.02, seed=1):
        """Tiles or boards on a rectangle, cut out where flights come up. keys: two alternate as tiles, three as boards."""
        F, g = [], random.Random(seed)
        nx, nz = (max(1, round((x1 - x0) / w)), max(1, round((z1 - z0) / w))) if len(keys) == 2 else (max(1, round((x1 - x0) / 3.2)), max(1, round((z1 - z0) / .5)))
        xs = sorted({x0 + (x1 - x0) * i / nx for i in range(nx + 1)} | {q for h in self.holes[f] for q in h[:2] if x0 < q < x1})
        zs = sorted({z0 + (z1 - z0) * i / nz for i in range(nz + 1)} | {q for h in self.holes[f] for q in h[2:] if z0 < q < z1})
        for i, (a, e) in enumerate(zip(xs, xs[1:])):
            for j, (c0, c1) in enumerate(zip(zs, zs[1:])):
                mx, mz = (a + e) / 2, (c0 + c1) / 2
                if e - a < .01 or c1 - c0 < .01 or any(h[0] < mx < h[1] and h[2] < mz < h[3] for h in self.holes[f]):
                    continue
                k = keys[(int((mx - x0) / (x1 - x0) * nx) + int((mz - z0) / (z1 - z0) * nz)) % 2] if len(keys) == 2 else g.choice(keys)
                F.append((rect(a, e, c0, c1), k))
        flat(self.part(f), F, y)

    def deck(self, f, edge="concrete_l"):
        """What one walks on upstairs: boxes around the holes, and the edge of the slab in each hole."""
        X, Z, holes = self.X - .05, self.Z - .05, self.holes[f]
        zs = sorted({-Z, Z} | {q for h in holes for q in h[2:]})
        for z0, z1 in zip(zs, zs[1:]):
            q = -X
            for h in sorted(h for h in holes if h[2] < (z0 + z1) / 2 < h[3]) + [(X, X)]:
                if h[0] - q > .05 and z1 - z0 > .05:
                    col(self.lv[f], "Deck", (h[0] - q, DECK, z1 - z0), ((q + h[0]) / 2, -DECK / 2, (z0 + z1) / 2))
                q = max(q, h[1])
        F = []
        for x0, x1, z0, z1 in holes:
            F += [([(x0, -DECK, z1), (x1, -DECK, z1), (x1, .02, z1), (x0, .02, z1)], edge, (0, 0, -1)),
                  ([(x1, -DECK, z0), (x1, -DECK, z1), (x1, .02, z1), (x1, .02, z0)], edge, (-1, 0, 0))]
        if F:
            skin(self.part(f), F)

    def stair(self, f, to, x, z, w=2.2, tread="wood_l", side="wood_d", rail="iron_d", hand="red"):
        """Flight from storey f to the next, along a wall: to "n" climbs to +z with the wall in the east, "e" to +x with the wall in the
        north. (x, z): its south-western corner. Cuts its hole into the floor above."""
        p, cols = self.part(f, f"Stair_{to}"), self.lv[f]
        P = (lambda u, v, h: (x + v, h, z + u)) if to == "n" else (lambda u, v, h: (x + u, h, z + v))
        up, out = ((0, 0, -1), (-1, 0, 0)) if to == "n" else ((-1, 0, 0), (0, 0, -1))
        d, k, F = RUN / STEPS, HIGH / STEPS, []
        for i in range(STEPS):
            u, h = i * d, i * k
            F.append(([P(u, 0, h + .02), P(u, w, h + .02), P(u, w, h + k), P(u, 0, h + k)], side, up))
            F.append(([P(u, 0, h + k), P(u, w, h + k), P(u + d, w, h + k), P(u + d, 0, h + k)], tread, (0, 1, 0)))
            lo = .02 if f == 0 else max(.02, h - .3)
            F.append(([P(u, 0, lo), P(u + d, 0, lo), P(u + d, 0, h + k), P(u, 0, h + k)], side, out))
        held(skin(p, F))
        for i in range(6):
            u = .1 + (RUN * .74 - .1) * i / 5
            held(s(p, P(u, .06, u / RUN * HIGH + .15), P(u, .06, u / RUN * HIGH + 1.05), .06, rail))
        held(s(p, P(.02, .06, 1.08), P(RUN * .76, .06, RUN * .76 / RUN * HIGH + 1.08), .09, hand))
        ang, L_, yaw = math.atan2(HIGH, RUN), math.hypot(HIGH, RUN), 0 if to == "n" else 90
        n_ = Vector((0, math.cos(ang), -math.sin(ang)) if to == "n" else (-math.sin(ang), math.cos(ang), 0))
        for nm, v, ww, below, above in (("Ramp", w / 2, w, .25, 0), ("Side_Stair", .05, .1, .3, 1.0)):
            mid = Vector(P(RUN / 2, v, HIGH / 2)) + n_ * ((above - below) / 2 * math.cos(ang))
            bev.box("COL_" + nm, (ww, (below + above) * math.cos(ang), L_), tuple(mid), m("concrete"), cols, bevel=0, rot=(-math.degrees(ang), yaw, 0))
        if f == 0:                      # nobody walks below the ground flight
            for u0, u1, h in ((2.4, 4.0, 1.2), (4.0, RUN, 2.2)):
                col(cols, "Stair_Below", (w - .02, h, u1 - u0) if to == "n" else (u1 - u0, h, w - .02), P((u0 + u1) / 2, w / 2, h / 2))
        self.holes[f + 1].append((x, x + w, z, z + RUN) if to == "n" else (x, x + RUN, z, z + w))
        # the guard upstairs: along the open side, and across the foot if no flight goes on from there
        g, L = self.part(f + 1), self.lv[f + 1]
        last = f + 2 >= self.floors
        runs = [((0, -.08), (RUN - .05, -.08))] + ([((-.08, -.08), (-.08, w - .02))] if last else [])
        for (u0, v0), (u1, v1) in runs:
            n = max(1, round(math.hypot(u1 - u0, v1 - v0) / 1.1))
            for i in range(n + 1):
                q = i / n
                held(s(g, P(u0 + (u1 - u0) * q, v0 + (v1 - v0) * q, .02), P(u0 + (u1 - u0) * q, v0 + (v1 - v0) * q, 1.0), .06, rail))
            held(s(g, P(u0, v0, 1.03), P(u1, v1, 1.03), .09, hand))
            held(s(g, P(u0, v0, .52), P(u1, v1, .52), .05, rail))
            a, e = P(u0, v0, 0), P(u1, v1, 0)
            col(L, "Rail", (abs(a[0] - e[0]) + .1, 1.0, abs(a[2] - e[2]) + .1), ((a[0] + e[0]) / 2, .5, (a[2] + e[2]) / 2))

    def roof(self, key="concrete_d", edge="concrete_l", h=.7):
        p, X, Z = self.lv[-1], self.X, self.Z
        held(bx(p, (2 * X - .5, .2, 2 * Z - .5), (0, .0, 0), key))
        for e in (-1, 1):
            held(bx(p, (2 * X + .24, h, .42), (0, h / 2 - .12, e * (Z - .1)), edge))
            held(bx(p, (.42, h - .012, 2 * Z - .62), (e * (X - .1), h / 2 - .12, 0), edge))
        col(p, "Top", (2 * X, .3, 2 * Z), (0, -.05, 0))
        return p


# ================================================================ furniture. p: a part of a storey, L: its storey (for the boxes)
# x, z on the floor, yaw in degrees, front to -z

def at_(p, x, z, yaw=0.0, y=0.0):
    return grp("g", p, (x, y + .02, z), rot_y=yaw)


def box_(L, name, size, x, z, yaw=0.0):
    col(L, name, size, (x, size[1] / 2, z), yaw)


def chair(p, x, z, yaw=0.0, key="wood_l", seat="cloth_r"):
    g = at_(p, x, z, yaw)
    held(bx(g, (.46, .07, .46), (0, .45, 0), seat))
    held(bx(g, (.46, .5, .06), (0, .74, .21), key))
    for ex in (-.19, .19):
        for ez in (-.19, .19):
            held(bx(g, (.05, .42, .05), (ex, .21, ez), key))


def desk(p, L, x, z, yaw=0.0, seed=1, top="wood_l", body="wood_d", w=1.7):
    """Desk of an office with what lay on it that day."""
    g, q = at_(p, x, z, yaw), random.Random(seed)
    held(bx(g, (w, .07, .8), (0, .76, 0), top))
    for e in (-1, 1):
        held(bx(g, (.42, .72, .7), (e * (w / 2 - .25), .36, 0), body))
        held(bx(g, (.2, .03, .03), (e * (w / 2 - .25), .56, .36), "copper_l"))
    held(bx(g, (w - .9, .5, .05), (0, .48, -.3), body))
    kind = seed % 4
    if kind == 0:                       # typewriter
        held(b(g, (.44, .16, .36), (-.1, .88, .05), "navy_d navy_l navy", bevel=.03))
        held(c(g, .05, .5, (-.1, 1.0, -.08), "black", 7, "x"))
        held(bx(g, (.28, .22, .012), (-.1, 1.12, -.1), "paper"))
    elif kind == 1:                     # radio
        held(b(g, (.55, .36, .24), (.2, .98, -.12), "wood wood_m wood_l", bevel=.03))
        held(c(g, .11, .02, (.08, .99, .01), "cloth_g", 10, "z"))
        held(bx(g, (.16, .09, .02), (.33, 1.03, .01), "mustard_l"))
    elif kind == 2:                     # telephone and files
        held(b(g, (.24, .12, .2), (-.4, .86, 0), "red_d red red_l", bevel=.03))
        held(s(g, (-.54, .97, 0), (-.26, .97, 0), .06, "red_d"))
        for i in range(3):
            held(bx(g, (.3, .04, .24), (.3, .82 + .05 * i, -.05), ("cloth_b", "mustard", "cream_d")[i], rot=(0, q.uniform(-12, 12), 0)))
    else:                               # tape reels
        for i, e in enumerate((-.22, .24)):
            held(c(g, .19, .04, (e, .82, 0), ("tape_l", "cream_d")[i], 10))
            held(c(g, .07, .06, (e, .83, 0), "steel_l", 6))
    for i in range(2):
        held(bx(g, (.22, .008, .3), (q.uniform(-.5, .5), .8 + .012 * i, .2), ("paper", "white")[i], rot=(0, q.uniform(-30, 30), 0)))
    held(c(g, .07, .03, (w / 2 - .2, .81, -.22), "teal_d", 7))
    held(s(g, (w / 2 - .2, .81, -.22), (w / 2 - .2, 1.15, -.16), .03, "copper"))
    held(rev(g, [(0, .13), (.14, .05)], (w / 2 - .2, 1.12, -.12), "teal teal_l", 8))
    box_(L, "Desk", (w, .82, .8), x, z, yaw)


def shelf(p, L, x, z, yaw=0.0, w=1.8, h=2.1, seed=1, key="wood_d", what="tape"):
    """Shelf along a wall, full of tapes, records or files."""
    g, q = at_(p, x, z, yaw), random.Random(seed)
    for e in (-1, 1):
        held(bx(g, (.06, h, .42), (e * (w / 2 - .03), h / 2, 0), key))
    held(bx(g, (w - .12, h - .06, .03), (0, h / 2, .19), "wood_m"))
    n = max(2, round(h / .5))
    sets = dict(tape=("cream_d", "tape_l", "red_d", "teal_d", "mustard"), record=("cloth_r", "cloth_b", "mustard", "paper", "teal", "black"), file=("paper", "cloth_b", "cream_d", "mustard_d"))[what]
    for i in range(n + 1):
        held(bx(g, (w - .12, .05, .38), (0, .03 + (h - .08) * i / n, 0), key))
        if i == n:
            break
        a = -w / 2 + .1
        while a < w / 2 - .25:
            ww = q.uniform(.16, .42)
            hh = (h - .08) / n - q.uniform(.1, .2)
            if q.random() < .86 and a + ww < w / 2 - .08:
                held(bx(g, (ww, hh, .27), (a + ww / 2, .055 + (h - .08) * i / n + hh / 2, -.02 - q.uniform(0, .04)), q.choice(sets)))
            a += ww + .025
    box_(L, "Shelf", (w, h, .45), x, z, yaw)


def sofa(p, L, x, z, yaw=0.0, w=2.0, key="cloth_r red_l cloth_r"):
    g = at_(p, x, z, yaw)
    held(b(g, (w, .34, .8), (0, .27, 0), key, bevel=.05))
    held(b(g, (w, .5, .2), (0, .66, .31), key, bevel=.06))
    for e in (-1, 1):
        held(b(g, (.2, .36, .78), (e * (w / 2 - .1), .56, -.01), key, bevel=.06))
    box_(L, "Sofa", (w, .85, .8), x, z, yaw)


def plant(p, x, z, k=1.0, seed=1):
    g, q = at_(p, x, z), random.Random(seed)
    held(rev(g, [(0, .2 * k), (.38 * k, .27 * k), (.42 * k, .22 * k)], (0, 0, 0), "ceramic ceramic_l", 8, tone=lambda j, i: i % 2))
    for i in range(6):
        a = TAU * i / 6 + q.random()
        held(ball(g, (math.cos(a) * .22 * k, (.7 + .3 * (i % 3)) * k, math.sin(a) * .22 * k), .27 * k, ("pine", "pine_l", "grass_d")[i % 3], 5))


def cabinet(p, L, x, z, yaw=0.0, w=1.0, h=1.3, key="teal teal_l teal_d", drawers=4):
    g = at_(p, x, z, yaw)
    held(b(g, (w, h, .5), (0, h / 2, 0), key, bevel=0))
    for i in range(drawers):
        y = .1 + (h - .16) * (i + .5) / drawers
        held(bx(g, (w - .1, (h - .2) / drawers - .05, .03), (0, y, -.26), key.split()[1]))
        held(bx(g, (.18, .03, .04), (0, y + .04, -.29), "steel_l"))
    box_(L, "Cabinet", (w, h, .52), x, z, yaw)


def table(p, L, x, z, yaw=0.0, w=1.8, d=.9, key="wood_l", leg="iron_d"):
    g = at_(p, x, z, yaw)
    held(bx(g, (w, .07, d), (0, .74, 0), key))
    for ex in (-1, 1):
        for ez in (-1, 1):
            held(bx(g, (.07, .71, .07), (ex * (w / 2 - .1), .355, ez * (d / 2 - .1)), leg))
    box_(L, "Table", (w, .78, d), x, z, yaw)


def rug(p, x, z, w, d, key="cloth_r", edge="mustard"):
    flat(p, [(rect(x - w / 2, x + w / 2, z - d / 2, z + d / 2), edge)], .034)
    flat(p, [(rect(x - w / 2 + .18, x + w / 2 - .18, z - d / 2 + .18, z + d / 2 - .18), key)], .046)


def picture(p, ax, d, sg, a, y=1.9, w=.9, h=.65, key="cloth_b", frame="wood_d"):
    """On a wall whose face is at d and looks to sg."""
    P = (lambda q: (a, y, d + sg * q)) if ax == "z" else (lambda q: (d + sg * q, y, a))
    S = (lambda u, v, q: (u, v, q)) if ax == "z" else (lambda u, v, q: (q, v, u))
    held(bx(p, S(w, h, .06), P(.03), frame))
    held(bx(p, S(w - .14, h - .14, .03), P(.06), key))


def hanging(p, x, z, y=3.1, key="teal_d", rad=.34):
    """Lamp from the ceiling, seen from upstairs only when it is cut away, so it hangs low."""
    held(s(p, (x, y, z), (x, HIGH - DECK, z), .03, "black"))
    held(rev(p, [(0, rad), (.1, rad * .8), (.24, .06)], (x, y - .2, z), key, 9))


def safe(p, L, x, z, yaw=0.0, k=1.0):
    g = at_(p, x, z, yaw)
    held(b(g, (1.1 * k, 1.5 * k, .85 * k), (0, .75 * k, 0), "navy navy_l navy_d", bevel=.05))
    held(bx(g, (.86 * k, 1.24 * k, .05), (0, .77 * k, -.44 * k), "navy_l"))
    held(c(g, .15 * k, .08, (.1 * k, .85 * k, -.49 * k), "copper_l", 10, "z"))
    for i in range(3):
        a = TAU * i / 3
        held(s(g, (-.2 * k, .85 * k, -.52 * k), (-.2 * k + math.cos(a) * .15 * k, .85 * k + math.sin(a) * .15 * k, -.52 * k), .04, "steel_l"))
    box_(L, "Safe", (1.1 * k, 1.5 * k, .85 * k), x, z, yaw)


def console(p, L, x, z, yaw=0.0, w=2.6):
    """Mixing desk: sloping top with rows of faders and round meters."""
    g = at_(p, x, z, yaw)
    held(prism(g, [(-.45, 0), (.45, 0), (.45, 1.15), (.3, 1.15), (-.45, .78)], w, (0, 0, 0), "steel_d"))
    n = round(w / .24)
    for i in range(n):
        a = -w / 2 + .2 + (w - .4) * i / (n - 1)
        for j in range(3):
            q = .2 + .22 * j
            held(bx(g, (.07, .05, .08), (a, .78 + .37 * q / .75 + .035, -.45 + q), ("cream_l", "red", "mustard_l", "teal_l")[(i * 3 + j) % 4]))
    for i in range(4):
        a = -w / 2 + .5 + (w - 1) * i / 3
        held(bx(g, (.4, .3, .08), (a, 1.28, .38), "black"))
        held(bx(g, (.32, .2, .03), (a, 1.29, .33), "mustard_l"))
    box_(L, "Console", (w, 1.2, .9), x, z, yaw)


def microphone(p, x, z, yaw=0.0):
    g = at_(p, x, z, yaw)
    held(c(g, .22, .05, (0, .025, 0), "iron_d", 9))
    held(s(g, (0, .04, 0), (0, 1.35, 0), .04, "steel_l"))
    held(s(g, (0, 1.35, 0), (0, 1.5, -.3), .035, "steel_l"))
    held(b(g, (.16, .26, .12), (0, 1.5, -.36), "steel_l steel_d", bevel=.03))


def sandbags(p, L, x, z, yaw=0.0, w=2.4, rows=3, seed=1):
    """Breastwork of the guards, cover for a kneeling man."""
    g, q = at_(p, x, z, yaw), random.Random(seed)
    n = round(w / .6)
    for j in range(rows):
        for i in range(n - j % 2):
            a = -w / 2 + .3 + .6 * i + .3 * (j % 2)
            held(b(g, (.64, .3, .46), (a, .15 + .27 * j, q.uniform(-.03, .03)), "cloth_w cream_d cream", bevel=.09, rot=(0, q.uniform(-6, 6), 0)))
    box_(L, "Sandbags", (w, .3 + .27 * (rows - 1), .5), x, z, yaw)


def pillar(p, L, x, z, key="cream_l teal cream", rad=.32):
    held(rev(p, [(0, rad + .14), (.3, rad + .14), (.36, rad + .02), (3.3, rad), (3.4, rad + .16), (3.68, rad + .16)], (x, .02, z), key, 10, tone=lambda j, i: 1 if j in (0, 4) else (0 if i % 2 else 2)))
    col(L, "Pillar", (rad * 2.1, 3.7, rad * 2.1), (x, 1.85, z))
