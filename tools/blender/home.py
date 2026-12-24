"""Rooms inside a house of Checkpoint Zero or Rust Harbor: thin walls with open doorways, and what a home needs in them.

Both kits have the same helpers under the same names, so Home takes them from the module it is used in (globals()).
Furniture stands with its back to +z at yaw 0, 90 = back to +x, 270 = back to -x, 180 = back to -z, and brings its COL_.
Ways: an enemy needs 1.32 m between two things, and before the front of a loot box 0.75 m on every side of whoever stands there.
"""


class Home:
    def __init__(self, ns, r, key="white white white", door="wood", H=2.6, T=.16):
        self.ns, self.r, self.key, self.dkey, self.H, self.T, self.n = ns, r, key, door, H, T, 0

    def wall(self, ax, at, a0, a1, doors=(), key=None):
        """Along x at z = at (ax "z") or along z at x = at (ax "x"), doors: [(middle, width)]. Its own Inner group: it turns to glass."""
        ns = self.ns
        self.n += 1
        H, inn = self.H + .014 * self.n, ns["group"](self.r, f"Inner_R{self.n}")            # no two tops in one plane
        w = ns["Wall"](inn, *(((a0, at), (a1, at)) if ax == "z" else ((at, a0), (at, a1))))
        mid = (a0 + a1) / 2
        w.solid(None, -w.L / 2, w.L / 2, H, self.T, key or self.key, [(d - mid - wd / 2, d - mid + wd / 2, 0, 2.15) for d, wd in doors], tones=(0, 1, 2))
        for d, wd in doors:
            ns["doorway"](w, w, d - mid, wd, 2.15, self.dkey, self.T + .14, .12, None)
        ns["wallcol"](self.r, ax, at, a0, a1, 2.6, doors, self.T, "Inner")
        return w

    def put(self, x, z, yaw, w, d, h, name):
        """Local frame of a piece w wide and d deep, and its box."""
        self.ns["col"](self.r, name, (w, h, d) if yaw % 180 == 0 else (d, h, w), (x, h / 2, z))
        return self.ns["bev"].grp("spot", self.r, (x, 0, z), rot_y=yaw)

    def tub(self, x, z, yaw=0, L=1.7, key="white", water="sky", tap="steel"):
        b, p = self.ns["b"], self.put(x, z, yaw, L, .76, .62, "Tub")
        b(p, (L, .5, .1), (0, .31, -.33), key, 0)
        b(p, (L, .5, .1), (0, .31, .33), key, 0)
        for e in (-1, 1):
            b(p, (.1, .5, .56), (e * (L / 2 - .05), .31, 0), key, 0)
        b(p, (L - .2, .3, .56), (0, .19, 0), f"{key} {water} {water}", 0)
        b(p, (.06, .3, .06), (L / 2 - .12, .7, 0), tap, 0)
        b(p, (.2, .05, .05), (L / 2 - .2, .84, 0), tap, 0)

    def toilet(self, x, z, yaw=0, key="white", lid="wood"):
        b, p = self.ns["b"], self.put(x, z, yaw, .5, .68, .8, "Toilet")
        b(p, (.44, .42, .2), (0, .6, .23), key, 0)
        b(p, (.3, .36, .34), (0, .2, -.02), key, 0)
        b(p, (.42, .08, .46), (0, .42, -.08), lid, 0)

    def basin(self, x, z, yaw=0, key="white", glass="sky", frame="wood", tap="steel"):
        b, p = self.ns["b"], self.put(x, z, yaw, .64, .46, .9, "Basin")
        b(p, (.16, .7, .16), (0, .37, .08), key, 0)
        b(p, (.62, .16, .44), (0, .78, 0), key, 0)
        b(p, (.46, .03, .28), (0, .87, -.03), glass, 0)
        b(p, (.05, .16, .05), (0, .94, .16), tap, 0)
        b(p, (.12, .5, .04), (0, 1.05, .21), key, 0)
        b(p, (.52, .66, .04), (0, 1.55, .2), f"{frame} {frame} {glass}", 0)

    def wardrobe(self, x, z, yaw=0, w=1.1, key="wood", door="wood_l", H=1.9):
        b, p = self.ns["b"], self.put(x, z, yaw, w, .52, H, "Wardrobe")
        b(p, (w, H, .46), (0, H / 2 + .02, .03), key, 0)
        for e in (-1, 1):
            b(p, (w / 2 - .09, H - .22, .05), (e * (w / 4 - .01), H / 2 + .03, -.21), door, 0)
            b(p, (.04, .2, .05), (e * .07, H * .52, -.25), key, 0)

    def night(self, x, z, yaw=0, key="wood", lamp="hazard"):
        b, p = self.ns["b"], self.put(x, z, yaw, .44, .42, .55, "Night")
        b(p, (.44, .5, .4), (0, .27, 0), key, 0)
        b(p, (.34, .04, .04), (0, .36, -.2), lamp, 0)
        b(p, (.06, .16, .06), (0, .6, .04), key, 0)
        b(p, (.24, .2, .24), (0, .76, .04), lamp, 0, taper=.7)

    def bed(self, x, z, yaw=0, quilt="sky", frame="wood", pillow="white", w=.95, L=1.95):
        b, p = self.ns["b"], self.put(x, z, yaw, w, L, .7, "Bed")
        b(p, (w, .3, L - .05), (0, .17, 0), frame, 0)
        b(p, (w - .06, .16, L - .16), (0, .39, .0), pillow, 0)
        b(p, (w, .14, L * .62), (0, .47, -L * .15), quilt, 0)
        b(p, (w - .3, .13, .36), (0, .53, L / 2 - .32), pillow, 0)
        b(p, (w + .04, .8, .07), (0, .42, L / 2 - .03), frame, 0)

    def kitchen(self, x, z, yaw=0, w=1.8, key="white", top="wood", stove="iron", tap="steel"):
        """A row of cupboards with a hob on the left and a sink on the right."""
        b, p = self.ns["b"], self.put(x, z, yaw, w, .62, .95, "Kitchen")
        b(p, (w, .82, .56), (0, .43, .02), key, 0)
        b(p, (w + .04, .08, .64), (0, .88, 0), top, 0)
        n = max(2, round(w / .6))
        for i in range(n):
            a = -w / 2 + w * (i + .5) / n
            b(p, (w / n - .08, .6, .04), (a, .46, -.27), top if i % 2 else key, 0)
            b(p, (.16, .04, .05), (a, .7, -.3), tap, 0)
        b(p, (.56, .05, .46), (-w / 2 + .36, .93, 0), stove, 0)
        for e in (-1, 1):
            b(p, (.16, .03, .16), (-w / 2 + .36 + e * .13, .965, 0), tap, 0)
        b(p, (.5, .04, .4), (w / 2 - .36, .925, -.02), tap, 0)
        b(p, (.05, .26, .05), (w / 2 - .36, 1.04, .2), tap, 0)

    def desk(self, x, z, yaw=0, w=1.5, d=.7, key="wood", side="wood_d", paper="white"):
        b, p = self.ns["b"], self.put(x, z, yaw, w, d, .85, "Desk")
        b(p, (w, .08, d), (0, .78, 0), key, 0)
        for e in (-1, 1):
            b(p, (.36, .72, d - .12), (e * (w / 2 - .22), .38, 0), side, 0)
        b(p, (.4, .03, .3), (-.1, .83, -.04), paper, 0, rot_y=9)

    def sofa(self, x, z, yaw=0, w=1.9, key="petrol", pillow="hazard"):
        b, p = self.ns["b"], self.put(x, z, yaw, w, .86, .85, "Sofa")
        b(p, (w - .3, .4, .76), (0, .23, -.02), key, 0)
        b(p, (w - .3, .5, .22), (0, .6, .3), key, 0)
        for e in (-1, 1):
            b(p, (.2, .6, .8), (e * (w / 2 - .1), .32, 0), key, 0)
        b(p, (.4, .32, .14), (-w / 2 + .5, .6, .12), pillow, 0, rot_y=9)
