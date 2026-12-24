"""Builds the inside of a kit building from its floor plan (kit2/rooms.py): inner walls, furniture, their COL_ boxes.

Inner walls are drawn only LOW high and capped with a dark cut line: while the player is inside, the game takes the roof
off and looks down at an angle, a wall up to the ceiling would hide him and the room behind it (StoreyBuilding cuts its
walls the same way). Their COL_ boxes reach up to the ceiling, nobody shoots or looks over them.
Everything here lies below CutawayMath.RoomMaxHeight. What is called "Room_" goes into the one renderer "Inside", however close to
a wall it stands; the pictures go with the wall they hang on (SuburbsMeshMerge.BuildingGroups).
Furniture is built of plain boxes with its foot at height 0 (Unity lifts it onto the floor).
"""
import bmesh

import make_suburbs_kit as kit
from kit2.bev import box, cyl, blob, mat
from kit2.bev import box as _box
from kit2 import rooms

LOW = 1.15          # what one sees of an inner wall
CEILING = 2.4       # what it blocks

WOOD = ("#8A6440", "#6E5038", "#A98458", "#7A5A3A")
CLOTH = ("#5F7A5A", "#7A4E33", "#3F5D7A", "#8A3E3A", "#5E4A6A", "#A07A3A")
GOODS = ("#B0473A", "#D2B048", "#4F7A9A", "#6E9A4A", "#C08A4A")
WHITE, WHITE_D, IRON, STEEL, STEEL_D, DARK = "#D8D4CA", "#B8B2A6", "#3A3A3C", "#9AA3A8", "#5A6068", "#25272B"


def M(hex_value):
    return mat("furn_" + hex_value.lstrip("#"), hex_value)


def open_below(o):
    """Takes the underside off a box: nobody sees it from above, and it is a sixth of its triangles."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -0.9], context='FACES')
    bm.to_mesh(o.data)
    bm.free()
    return o


class Piece:
    """Puts boxes down in the frame of one piece: u along the wall, v out of the wall into the room, y up."""

    def __init__(self, root, name, x, z, back, seed, base=0.0, pre=""):
        # base = the height of its floor, pre = what the names of its storey begin with
        self.base, self.pre = base, pre
        self.root, self.name, self.back, self.seed = root, name, back, seed
        self.w, self.d, self.h = rooms.PIECES[name][:3]
        self.x, self.z = x, z
        self.wood = WOOD[seed % len(WOOD)]
        self.wood_d = WOOD[(seed + 1) % len(WOOD)]
        self.cloth = CLOTH[(seed // 3) % len(CLOTH)]

    def at(self, u, v):
        o = v - self.d / 2
        return {"s": (self.x + u, self.z + o), "n": (self.x - u, self.z - o), "w": (self.x + o, self.z - u), "e": (self.x - o, self.z + u)}[self.back]

    def box(self, sx, sy, sz, u, y, v, colour, part=""):
        """sx along the wall, sy up from y, sz out of the wall; u, v = its middle, y = its foot."""
        x, z = self.at(u, v)
        size = (sx, sy, sz) if self.back in "ns" else (sz, sy, sx)
        return open_below(box(self.pre + "Room_" + self.name + part, size, (x, self.base + y + sy / 2, z), M(colour), self.root, bevel=0))

    def cyl(self, r, h, u, y, v, colour, verts=8, r2=None):
        x, z = self.at(u, v)
        return cyl(self.pre + "Room_" + self.name, r, h, (x, self.base + y + h / 2, z), M(colour), self.root, verts=verts, r2=r2)

    def chair(self, u, v, toward):
        """toward: which way it looks, +1 out of the wall, -1 to the wall."""
        self.box(0.42, 0.45, 0.42, u, 0, v, self.wood_d)
        self.box(0.42, 0.42, 0.06, u, 0.45, v - toward * 0.18, self.wood_d)

    def goods(self, shelves, width, depth, v):
        for i, y in enumerate(shelves):
            left = -width / 2
            k = 0
            while left < width / 2 - 0.15:
                w = 0.22 + ((self.seed * 7 + i * 5 + k * 3) % 5) * 0.09
                w = min(w, width / 2 - left)
                if (self.seed + i * 3 + k) % 5:
                    h = 0.16 + ((self.seed + i + k * 5) % 4) * 0.05
                    self.box(w - 0.04, h, depth, left + w / 2, y, v, GOODS[(self.seed + i + k) % len(GOODS)])
                left += w
                k += 1


def _sofa(p):
    w, d = p.w, p.d
    p.box(w, 0.42, d, 0, 0, d / 2, p.cloth)
    p.box(w, 0.4, 0.22, 0, 0.4, 0.11, p.cloth)
    for s in (-1, 1):
        p.box(0.2, 0.2, d, s * (w / 2 - 0.1), 0.42, d / 2, p.cloth)
    if w > 1.2:
        p.box(0.4, 0.3, 0.14, -w * 0.28, 0.44, 0.32, "#C9B48F")


def _tv(p):
    p.box(p.w, 0.45, p.d, 0, 0, p.d / 2, p.wood_d)
    p.box(0.3, 0.08, 0.2, 0, 0.45, p.d / 2, DARK)
    p.box(0.95, 0.55, 0.07, 0, 0.53, p.d / 2, DARK)
    p.box(0.85, 0.45, 0.02, 0, 0.58, p.d / 2 + 0.045, "#3B4E6B")


def _bookshelf(p):
    p.box(p.w, p.h, 0.05, 0, 0, 0.025, p.wood_d)
    for s in (-1, 1):
        p.box(0.05, p.h, p.d, s * (p.w / 2 - 0.025), 0, p.d / 2, p.wood)
    # the top lies between the sides and a little lower: in one plane with them it flickers
    for y in (0.05, 0.6, 1.15, p.h - 0.06):
        p.box(p.w - 0.1, 0.04, p.d - 0.04, 0, y, p.d / 2, p.wood)
    p.goods((0.09, 0.64, 1.19), p.w - 0.14, p.d - 0.12, p.d / 2)


def _dining(p):
    c = p.d / 2
    p.box(1.2, 0.06, 0.75, 0, 0.7, c, p.wood)
    for u in (-0.52, 0.52):
        for v in (-0.3, 0.3):
            p.box(0.07, 0.7, 0.07, u, 0, c + v, p.wood_d)
    for u in (-0.3, 0.3):
        p.chair(u, 0.22, 1)
        p.chair(u, p.d - 0.22, -1)
    p.cyl(0.11, 0.04, -0.2, 0.76, c, WHITE)
    p.cyl(0.05, 0.22, 0.25, 0.76, c + 0.1, "#4E6346", verts=6)


def _fireplace(p):
    p.box(p.w, 0.12, p.d, 0, 0, p.d / 2, "#5E5852")
    for s in (-1, 1):
        p.box(0.35, 1.0, p.d - 0.15, s * (p.w / 2 - 0.2), 0.1, p.d / 2 - 0.05, "#8B8378")
    p.box(p.w - 0.7, 0.9, 0.1, 0, 0.1, 0.08, DARK)
    p.box(p.w, 0.14, p.d - 0.05, 0, 1.06, p.d / 2 - 0.02, "#77706A")
    p.box(0.5, 0.14, 0.18, 0, 0.12, 0.26, "#4A3424")
    p.box(0.3, 0.2, 0.12, 0, 0.24, 0.26, "#E07A30")


def _plant(p):
    x, z = p.at(0, p.d / 2)
    cyl(p.pre + "Room_Pot", 0.13, 0.32, (x, p.base + 0.16, z), M("#8A4F3B"), p.root, verts=7, r2=0.18)
    blob(p.pre + "Room_Plant", (0.24, 0.3, 0.24), (x, p.base + 0.6, z), [M("#344F24"), M("#4F7A30"), M("#7A9E40")], p.root, seed=p.seed % 50, subdiv=1)


def _kitchen(p):
    w, d = p.w, p.d
    p.box(w, 0.86, d - 0.05, 0, 0, d / 2 - 0.02, WHITE_D)
    p.box(w, 0.05, d, 0, 0.86, d / 2, p.wood)
    n = int(w / 0.6)
    for i in range(n):
        p.box(w / n - 0.05, 0.66, 0.02, -w / 2 + w / n * (i + 0.5), 0.12, d - 0.035, p.cloth if p.seed % 2 else WHITE)
    # stove with an oven door, sink with a tap
    p.box(0.56, 0.02, d - 0.12, -w / 2 + 0.35, 0.91, d / 2, DARK)
    for u in (-0.13, 0.13):
        for v in (-0.12, 0.12):
            p.cyl(0.08, 0.015, -w / 2 + 0.35 + u, 0.93, d / 2 + v, STEEL_D, verts=6)
    p.box(0.5, 0.42, 0.03, -w / 2 + 0.35, 0.24, d - 0.025, DARK)
    p.box(0.55, 0.02, 0.4, w / 2 - 0.45, 0.91, d / 2, STEEL)
    p.box(0.42, 0.01, 0.28, w / 2 - 0.45, 0.931, d / 2, STEEL_D)
    p.box(0.04, 0.22, 0.04, w / 2 - 0.45, 0.91, 0.1, STEEL)
    p.box(0.04, 0.03, 0.2, w / 2 - 0.45, 1.12, 0.19, STEEL)


def _fridge(p):
    p.box(p.w, p.h, p.d - 0.05, 0, 0, p.d / 2 - 0.02, WHITE)
    p.box(p.w - 0.03, 0.02, 0.04, 0, p.h * 0.66, p.d - 0.03, STEEL_D)
    for y, h in ((0.75, 0.35), (1.24, 0.25)):
        p.box(0.04, h, 0.05, -p.w / 2 + 0.1, y, p.d - 0.02, STEEL_D)


def _cupboard(p):
    p.box(p.w, 0.85, p.d, 0, 0, p.d / 2, p.wood)
    p.box(p.w - 0.06, p.h - 0.88, p.d - 0.12, 0, 0.85, (p.d - 0.12) / 2, p.wood_d)
    p.box(p.w + 0.04, 0.05, p.d, 0, p.h - 0.05, p.d / 2 - 0.03, p.wood)
    for s in (-1, 1):
        p.box(p.w / 2 - 0.12, 0.55, 0.02, s * p.w / 4, 1.0, p.d - 0.11, "#8FA9B3")
        p.box(p.w / 2 - 0.08, 0.68, 0.02, s * p.w / 4, 0.08, p.d + 0.0, p.wood_d)


def _table(p):
    c = p.d / 2
    p.box(0.9, 0.06, 0.6, 0, 0.7, c, p.wood)
    for u in (-0.38, 0.38):
        p.box(0.07, 0.7, 0.45, u, 0, c, p.wood_d)
    p.chair(0, 0.21, 1)
    p.chair(0, p.d - 0.21, -1)
    p.box(0.3, 0.02, 0.22, 0.15, 0.76, c, "#E6DED0")


def _bin(p):
    p.box(p.w - 0.04, 0.42, p.d - 0.04, 0, 0, p.d / 2, STEEL_D)
    p.box(p.w, 0.06, p.d, 0, 0.42, p.d / 2, DARK)


def _bed(p):
    w, d = p.w, p.d
    p.box(w, 0.9, 0.08, 0, 0, 0.04, p.wood_d)
    p.box(w, 0.28, d - 0.08, 0, 0, d / 2 + 0.04, p.wood)
    p.box(w - 0.08, 0.2, d - 0.18, 0, 0.28, d / 2 + 0.03, "#E6DED0")
    p.box(w - 0.02, 0.09, d * 0.62, 0, 0.42, d * 0.66, p.cloth)
    p.box(w, 0.22, 0.05, 0, 0.25, d - 0.03, p.wood_d)
    for u in ((-w / 4, w / 4) if w > 1.2 else (0,)):
        p.box(0.55, 0.12, 0.34, u, 0.47, 0.34, "#F1EEDF")


def _nightstand(p):
    p.box(p.w, 0.5, p.d, 0, 0, p.d / 2, p.wood)
    p.box(p.w - 0.1, 0.16, 0.02, 0, 0.26, p.d + 0.005, p.wood_d)
    p.cyl(0.04, 0.12, 0, 0.5, p.d / 2, IRON, verts=6)
    p.cyl(0.13, 0.16, 0, 0.62, p.d / 2, "#E0D4B8", verts=7, r2=0.08)


def _wardrobe(p):
    p.box(p.w, p.h, p.d - 0.04, 0, 0, p.d / 2 - 0.02, p.wood_d)
    for s in (-1, 1):
        p.box(p.w / 2 - 0.06, p.h - 0.2, 0.04, s * p.w / 4, 0.12, p.d - 0.03, p.wood)
        p.box(0.03, 0.2, 0.05, s * 0.07, 0.85, p.d - 0.01, IRON)


def _dresser(p):
    p.box(p.w, 0.8, p.d - 0.03, 0, 0, p.d / 2 - 0.015, p.wood)
    for y in (0.08, 0.32, 0.56):
        p.box(p.w - 0.1, 0.2, 0.03, 0, y, p.d - 0.02, p.wood_d)
    p.box(0.55, 0.5, 0.04, 0, 0.8, 0.05, p.wood_d)
    p.box(0.46, 0.41, 0.02, 0, 0.85, 0.08, "#8FA9B3")


def _toilet(p):
    p.box(0.42, 0.42, 0.18, 0, 0.4, 0.09, WHITE)
    p.box(0.44, 0.04, 0.2, 0, 0.82, 0.1, WHITE_D)
    p.box(0.24, 0.36, 0.3, 0, 0, 0.35, WHITE_D)
    p.cyl(0.21, 0.1, 0, 0.34, 0.42, WHITE, verts=8)
    p.cyl(0.13, 0.01, 0, 0.44, 0.42, "#5C7480", verts=8)


def _sink(p):
    p.box(0.55, 0.62, 0.3, 0, 0, 0.17, p.wood)
    p.box(p.w, 0.16, p.d, 0, 0.62, p.d / 2, WHITE)
    p.box(p.w - 0.2, 0.01, p.d - 0.18, 0, 0.78, p.d / 2 + 0.02, "#B7C4C8")
    p.box(0.04, 0.14, 0.12, 0, 0.78, 0.08, STEEL)
    p.box(0.5, 0.55, 0.03, 0, 0.98, 0.02, "#8FA9B3")


def _tub(p):
    w, d = p.w, p.d
    p.box(w, 0.2, d, 0, 0, d / 2, WHITE)
    for v in (0.05, d - 0.05):
        p.box(w, 0.38, 0.1, 0, 0.2, v, WHITE)
    for u in (-w / 2 + 0.05, w / 2 - 0.05):
        p.box(0.1, 0.38, d, u, 0.2, d / 2, WHITE)
    p.box(w - 0.2, 0.02, d - 0.2, 0, 0.32, d / 2, "#7FA3AE")
    p.box(0.05, 0.16, 0.05, w / 2 - 0.05, 0.58, d / 2, STEEL)


def _shower(p):
    w, d = p.w, p.d
    p.box(w, 0.12, d, 0, 0, d / 2, WHITE)
    p.box(0.2, 0.01, 0.2, 0, 0.12, d / 2, STEEL_D)
    p.box(w, 1.6, 0.03, 0, 0.12, 0.015, "#B9C6C6")
    p.box(0.04, 1.1, 0.04, 0, 0.6, 0.06, STEEL)
    p.box(0.16, 0.04, 0.2, 0, 1.68, 0.14, STEEL)
    for s in (-1, 1):
        p.box(0.04, 1.6, 0.04, s * (w / 2 - 0.02), 0.12, d - 0.02, STEEL)
    p.box(w * 0.45, 1.45, 0.03, -w * 0.24, 0.2, d - 0.02, p.cloth)


def _washer(p):
    p.box(p.w - 0.02, 0.86, p.d - 0.04, 0, 0, p.d / 2 - 0.02, WHITE)
    p.box(0.4, 0.4, 0.03, 0, 0.22, p.d - 0.03, STEEL_D)
    p.box(0.28, 0.28, 0.04, 0, 0.28, p.d - 0.02, "#5C7480")
    p.box(p.w - 0.1, 0.1, 0.02, 0, 0.72, p.d - 0.03, WHITE_D)


def _shelf(p):
    for u in (-p.w / 2 + 0.03, p.w / 2 - 0.03):
        for v in (0.03, p.d - 0.03):
            p.box(0.05, p.h, 0.05, u, 0, v, STEEL_D)
    for y in (0.12, 0.62, 1.12, 1.6):
        p.box(p.w, 0.04, p.d, 0, y, p.d / 2, STEEL)
    p.goods((0.16, 0.66, 1.16), p.w - 0.12, p.d - 0.1, p.d / 2)


def _crates(p):
    p.box(0.6, 0.5, 0.6, -0.15, 0, 0.35, p.wood)
    p.box(0.62, 0.05, 0.62, -0.15, 0.22, 0.35, p.wood_d)
    p.box(0.45, 0.4, 0.45, -0.12, 0.5, 0.35, "#A98458")
    p.box(0.32, 0.34, 0.5, 0.31, 0, 0.35, "#B9925E")


def _barrel(p):
    p.cyl(0.28, 0.88, 0, 0, p.d / 2, ("#7A4A32", "#3F5D7A", "#4E6346")[p.seed % 3], verts=9)
    for y in (0.25, 0.58):
        p.cyl(0.295, 0.05, 0, y, p.d / 2, STEEL_D, verts=9)


def _sacks(p):
    p.box(0.42, 0.24, 0.55, -0.22, 0, 0.3, "#A89A72")
    p.box(0.42, 0.24, 0.55, 0.22, 0, 0.3, "#9A8C66")
    p.box(0.5, 0.24, 0.45, 0.0, 0.24, 0.28, "#B5A77E")


def _desk(p):
    p.box(p.w, 0.06, 0.62, 0, 0.7, 0.31, p.wood)
    for s in (-1, 1):
        p.box(0.34 if s > 0 else 0.06, 0.7, 0.56, s * (p.w / 2 - (0.17 if s > 0 else 0.03)), 0, 0.3, p.wood_d)
    p.box(0.44, 0.32, 0.06, -0.15, 0.82, 0.16, DARK)
    p.box(0.1, 0.08, 0.1, -0.15, 0.76, 0.16, DARK)
    p.box(0.3, 0.03, 0.22, 0.32, 0.76, 0.36, "#E6DED0")
    p.chair(-0.12, 0.84, -1)


def _files(p):
    for i, s in enumerate((-1, 1)):
        p.box(p.w / 2 - 0.02, p.h, p.d - 0.03, s * p.w / 4, 0, p.d / 2 - 0.015, STEEL_D if i else STEEL)
        for y in (0.1, 0.5, 0.9):
            p.box(p.w / 2 - 0.1, 0.32, 0.03, s * p.w / 4, y, p.d - 0.02, "#7E878C")


def _coats(p):
    p.box(p.w, 0.1, 0.05, 0, 1.45, 0.025, p.wood_d)
    p.box(p.w, 0.04, p.d, 0, 1.6, p.d / 2, p.wood)
    for i, u in enumerate((-0.26, 0.0, 0.26)):
        p.box(0.2, 0.75 - 0.1 * i, 0.14, u, 0.72 + 0.1 * i, 0.13, CLOTH[(p.seed + i) % len(CLOTH)])
    p.box(0.24, 0.1, 0.24, -0.2, 0, 0.14, DARK)


def _shoebench(p):
    p.box(p.w, 0.06, p.d, 0, 0.39, p.d / 2, p.wood)
    for s in (-1, 1):
        p.box(0.05, 0.39, p.d, s * (p.w / 2 - 0.03), 0, p.d / 2, p.wood_d)
    p.box(0.24, 0.1, 0.24, 0.1, 0, 0.17, DARK)


def _workbench(p):
    p.box(p.w, 0.08, p.d, 0, 0.82, p.d / 2, p.wood)
    for s in (-1, 1):
        p.box(0.1, 0.82, p.d - 0.08, s * (p.w / 2 - 0.08), 0, p.d / 2, p.wood_d)
    p.box(p.w - 0.2, 0.05, p.d - 0.12, 0, 0.25, p.d / 2, p.wood_d)
    p.box(0.45, 0.24, 0.24, -0.5, 0.9, 0.22, "#A2463A")
    p.box(0.16, 0.18, 0.26, 0.62, 0.9, p.d - 0.16, IRON)
    p.box(0.6, 0.3, 0.35, 0.3, 0.3, p.d / 2, STEEL_D)


def _tyres(p):
    for i in range(3):
        p.cyl(0.33, 0.22, 0.0 if i % 2 else 0.02, i * 0.23, p.d / 2, DARK, verts=9)
    p.cyl(0.16, 0.02, 0, 0.68, p.d / 2, STEEL_D, verts=7)


def _cooler(p):
    p.box(p.w, p.h, p.d - 0.1, 0, 0, (p.d - 0.1) / 2, WHITE)
    for s in (-1, 1):
        p.box(p.w / 2 - 0.08, p.h - 0.45, 0.03, s * p.w / 4, 0.2, p.d - 0.09, "#5C7480")
        p.box(0.03, 0.4, 0.05, s * 0.07, 0.8, p.d - 0.06, STEEL)
    p.box(p.w, 0.16, 0.04, 0, p.h - 0.18, p.d - 0.08, "#4F7A9A")


def _lockers(p):
    n = 4
    p.box(p.w, p.h, p.d - 0.03, 0, 0, p.d / 2 - 0.015, STEEL_D)
    for i in range(n):
        p.box(p.w / n - 0.05, p.h - 0.16, 0.03, -p.w / 2 + p.w / n * (i + 0.5), 0.1, p.d - 0.02, "#5F7A5A" if p.seed % 2 else "#3F5D7A")


def _bench(p):
    p.box(p.w, 0.06, p.d, 0, 0.4, p.d / 2, p.wood)
    for s in (-1, 1):
        p.box(0.08, 0.4, p.d - 0.06, s * (p.w / 2 - 0.15), 0, p.d / 2, STEEL_D)


def _oven(p):
    p.box(p.w, p.h - 0.05, p.d - 0.04, 0, 0, p.d / 2 - 0.02, "#8A4F3B")
    p.box(p.w + 0.04, 0.1, p.d, 0, p.h - 0.1, p.d / 2, "#683A2D")
    p.box(0.8, 0.36, 0.04, 0, 0.72, p.d - 0.03, IRON)
    p.box(0.5, 0.1, 0.04, 0, 0.82, p.d - 0.01, "#E07A30")
    p.box(0.6, 0.3, 0.04, 0, 0.12, p.d - 0.03, DARK)


def _hay(p):
    p.box(p.w, p.h, p.d, 0, 0, p.d / 2, "#C9A85A")


def _safe(p):
    p.box(p.w, p.h, p.d - 0.06, 0, 0, (p.d - 0.06) / 2, "#3A3D42")
    p.box(p.w - 0.14, p.h - 0.14, 0.04, 0, 0.07, p.d - 0.05, "#4B4F55")
    p.cyl(0.09, 0.05, 0.12, 0.55, p.d - 0.04, "#A9ACA8", verts=8)


def _piano(p):
    p.box(p.w, 0.62, 0.55, 0, 0, 0.275, DARK)
    p.box(p.w, 0.6, 0.3, 0, 0.62, 0.15, DARK)
    p.box(p.w - 0.16, 0.05, 0.16, 0, 0.62, 0.47, "#F1EEDF")
    for i in range(6):
        p.box(0.05, 0.03, 0.09, -0.5 + i * 0.2, 0.67, 0.44, DARK)
    p.box(0.4, 0.24, 0.02, 0, 0.86, 0.32, "#E6DED0")
    p.box(0.7, 0.08, 0.32, 0, 0.42, 0.95, p.cloth)
    p.box(0.6, 0.42, 0.24, 0, 0, 0.95, p.wood_d)


def _dining_big(p):
    c = p.d / 2
    p.box(1.8, 0.07, 0.86, 0, 0.7, c, p.wood)
    for u in (-0.78, 0.78):
        p.box(0.1, 0.7, 0.6, u, 0, c, p.wood_d)
    for u in (-0.55, 0.0, 0.55):
        p.chair(u, 0.25, 1)
        p.chair(u, p.d - 0.25, -1)
    p.box(1.1, 0.01, 0.34, 0, 0.77, c, p.cloth)
    for u in (-0.55, 0.0, 0.55):
        for v in (-0.28, 0.28):
            p.cyl(0.1, 0.02, u, 0.77, c + v, WHITE, verts=7)
    p.cyl(0.06, 0.2, 0, 0.78, c, "#4F7A9A", verts=6)


def _coffee_table(p):
    c = p.d / 2
    p.box(p.w, 0.05, p.d, 0, 0.36, c, p.wood)
    for u in (-p.w / 2 + 0.07, p.w / 2 - 0.07):
        p.box(0.07, 0.36, p.d - 0.1, u, 0, c, p.wood_d)
    p.box(0.26, 0.03, 0.2, -0.2, 0.41, c, GOODS[p.seed % len(GOODS)])
    p.cyl(0.05, 0.1, 0.22, 0.41, c + 0.06, WHITE, verts=6)


def _island(p):
    p.box(p.w - 0.1, 0.86, p.d - 0.12, 0, 0, p.d / 2, WHITE_D)
    p.box(p.w, 0.06, p.d, 0, 0.86, p.d / 2, p.wood)
    p.box(0.4, 0.03, 0.28, -0.4, 0.92, p.d / 2, "#A98458")
    p.cyl(0.13, 0.1, 0.35, 0.92, p.d / 2, STEEL, verts=8)


def _freezer(p):
    p.box(p.w, 0.8, p.d, 0, 0, p.d / 2, WHITE)
    p.box(p.w + 0.02, 0.12, p.d + 0.02, 0, 0.1, p.d / 2, "#4F7A9A")
    p.box(p.w - 0.16, 0.02, p.d - 0.16, 0, 0.8, p.d / 2, "#33424C")
    n = 7
    for i in range(n):
        for v in (0.28, p.d - 0.28):
            p.box(0.24, 0.06, 0.3, -p.w / 2 + 0.24 + i * (p.w - 0.48) / (n - 1), 0.81, v, GOODS[(p.seed + i * 2 + int(v * 3)) % len(GOODS)])
    for u in (-p.w / 2 + 0.03, 0, p.w / 2 - 0.03):
        p.box(0.05, 0.1, p.d, u, 0.8, p.d / 2, STEEL)


def _pallet(p):
    p.box(p.w, 0.12, p.d, 0, 0, p.d / 2, p.wood_d)
    c = GOODS[p.seed % len(GOODS)]
    for i, u in enumerate((-0.38, 0.0, 0.38)):
        for v in (0.24, p.d - 0.24):
            p.box(0.36, 0.38, 0.4, u, 0.12, v, "#B9925E" if i % 2 else "#A98458")
            if (i + int(v * 2) + p.seed) % 3:
                p.box(0.34, 0.34, 0.38, u, 0.5, v, c)


def _trolleys(p):
    c = p.d / 2
    for i in range(5):
        u = -p.w / 2 + 0.42 + i * 0.27
        p.box(0.05, 0.42, 0.5, u + 0.36, 0.45, c, STEEL)
        p.box(0.05, 0.62, 0.5, u - 0.36, 0.38, c, STEEL_D)
        p.box(0.05, 0.05, 0.54, u - 0.38, 0.98, c, "#B0473A")
    for v in (-0.24, 0.24):
        p.box(p.w - 0.1, 0.05, 0.04, 0, 0.84, c + v, STEEL)
        p.box(p.w - 0.1, 0.05, 0.04, 0, 0.44, c + v, STEEL)
        p.box(p.w - 0.1, 0.05, 0.04, 0, 0.1, c + v, STEEL_D)
    p.box(p.w - 0.1, 0.03, 0.46, 0, 0.42, c, STEEL_D)


def _mats(p):
    for i in range(4):
        p.box(p.w - (i % 2) * 0.08, 0.15, p.d - (i % 2) * 0.06, 0.02 * (i % 3), i * 0.16, p.d / 2, ("#3F6A93", "#4F7A9A")[i % 2])


def _vault_box(p):
    for i in range(4):
        p.box(p.w - i * 0.1, 0.22, p.d - i * 0.06, 0, i * 0.23, p.d / 2, p.wood if i % 2 else "#A98458")
    p.box(p.w - 0.36, 0.16, p.d - 0.2, 0, 0.92, p.d / 2, "#7A4E33")


def _ball_rack(p):
    for u in (-p.w / 2 + 0.03, p.w / 2 - 0.03):
        p.box(0.05, p.h, p.d, u, 0, p.d / 2, STEEL_D)
    for i, y in enumerate((0.15, 0.55, 0.95)):
        p.box(p.w, 0.04, p.d - 0.06, 0, y, p.d / 2, STEEL)
        for k in range(4):
            if (p.seed + i + k) % 5:
                p.cyl(0.12, 0.22, -0.48 + k * 0.32, y + 0.04, p.d / 2, ("#C8703A", "#D8D4CA", "#3F6A93")[(i + k) % 3], verts=8)


BUILD = {
    "Piano": _piano, "DiningBig": _dining_big, "CoffeeTable": _coffee_table, "Island": _island, "Freezer": _freezer, "Pallet": _pallet,
    "Trolleys": _trolleys, "Mats": _mats, "VaultBox": _vault_box, "BallRack": _ball_rack,
    "Sofa": _sofa, "Armchair": _sofa, "Tv": _tv, "Bookshelf": _bookshelf, "Dining": _dining, "Fireplace": _fireplace, "Plant": _plant, "Kitchen": _kitchen,
    "KitchenS": _kitchen, "Fridge": _fridge, "Cupboard": _cupboard, "Table": _table, "Bin": _bin, "Bed": _bed, "BedS": _bed, "Nightstand": _nightstand,
    "Wardrobe": _wardrobe, "Dresser": _dresser, "Toilet": _toilet, "Sink": _sink, "Tub": _tub, "Shower": _shower, "Washer": _washer, "Shelf": _shelf,
    "ShelfS": _shelf, "Crates": _crates, "Barrel": _barrel, "Sacks": _sacks, "Desk": _desk, "Files": _files, "Coats": _coats, "ShoeBench": _shoebench,
    "Workbench": _workbench, "Tyres": _tyres, "Cooler": _cooler, "Lockers": _lockers, "Bench": _bench, "Oven": _oven, "Hay": _hay, "Safe": _safe,
}

# the floor of a room that is not the floor of the house
TILES = {"Kitchen": "#B9AE98", "Bathroom": "#9FB0B0", "Garage": "#8A8780", "Storeroom": "#857A68"}
RUGS = ("Living", "Bedroom")


def build(root, model, wall_hex, door_hex="#4A3424"):
    """Inner walls and furniture of the model under root. wall_hex: the plaster of the inner walls."""
    plan = rooms.plan_of(model)
    if plan is None:
        raise KeyError("no floor plan for " + model)
    _storey(root, plan, model, wall_hex, door_hex)
    if plan.upper:
        _storey(root, plan.upper, model, wall_hex, door_hex, rooms.STOREY, UP)
    return plan


# what is called so belongs to the storey above (the editor sorts by it: TwoStoreyHouse)
UP = "Up_"


def _storey(root, plan, model, wall_hex, door_hex, base=0.0, pre=""):
    """The inner walls and the furniture of one storey, on a floor at height base."""
    wall, cap, post = M(wall_hex), M("#5E5248"), M(door_hex)
    # the slab of the ground floor is modelled 10 cm thick and lowered in Unity, the floor above is where it belongs
    lie = base if base else 0.1

    def box(name, size, at, m, parent, bevel=0, **k):
        return _box(pre + name, size, (at[0], at[1] + base, at[2]), m, parent, bevel=bevel, **k)

    def col(name, size, at, parent):
        kit.col(pre + name, size, (at[0], at[1] + base, at[2]), parent)
    for x, z, sx, sz in plan.wall_parts():
        # ends stay out of the outer walls and of each other: two faces in one plane would flicker
        box("Wall_Partition", (sx, LOW, sz), (x, LOW / 2, z), wall, root, bevel=0)
        box("Wall_PartitionCap", (sx + 0.03, 0.05, sz + 0.03), (x, LOW + 0.025, z), cap, root, bevel=0)
        col("Partition", (sx, CEILING, sz), (x, CEILING / 2, z), root)
    for x, z, w, axis in plan.openings():
        for s in (-1, 1):
            size = (0.08, LOW + 0.12, rooms.TI + 0.07) if axis == "x" else (rooms.TI + 0.07, LOW + 0.12, 0.08)
            at = (x + s * (w / 2 - 0.01), (LOW + 0.12) / 2, z) if axis == "x" else (x, (LOW + 0.12) / 2, z + s * (w / 2 - 0.01))
            box("Wall_DoorPost", size, at, post, root, bevel=0)
    for i, r in enumerate(plan.rooms):
        cx, cz, w, d = (r.x0 + r.x1) / 2, (r.z0 + r.z1) / 2, r.x1 - r.x0, r.z1 - r.z0
        if r.kind in TILES and r.style != "Cold":
            box("Deco_Rug_Tiles", (w - 0.04, 0.016, d - 0.04), (cx, lie - base + 0.008, cz), M(TILES[r.kind]), root, bevel=0)
        elif r.kind in RUGS:
            rw, rd = min(w * 0.45, 2.4), min(d * 0.45, 1.7)
            # the border lies around the middle, not under it: Unity lays all of a rug flat at one height (MapFloor.DropFor)
            border = M(CLOTH[(i * 2 + len(model)) % len(CLOTH)])
            open_below(box("Deco_Rug", (rw - 0.3, 0.02, rd - 0.3), (cx, lie - base + 0.01, cz), M("#C9B48F"), root, bevel=0))
            for s in (-1, 1):
                open_below(box("Deco_Rug", (rw, 0.02, 0.15), (cx, lie - base + 0.01, cz + s * (rd / 2 - 0.075)), border, root, bevel=0))
                open_below(box("Deco_Rug", (0.15, 0.02, rd - 0.3), (cx + s * (rw / 2 - 0.075), lie - base + 0.01, cz), border, root, bevel=0))
        for k, (name, x, z, back) in enumerate(r.pieces):
            if name.startswith("Spot"):
                continue
            seed = int(abs(x) * 100) + int(abs(z) * 37) + k
            BUILD[name](Piece(root, name, x, z, back, seed, base, pre))
            sx, sz = rooms.footprint(name, back)
            col(name, (sx, rooms.PIECES[name][2], sz), (x, rooms.PIECES[name][2] / 2, z), root)
    _pictures(root, plan, base, pre)
    for x, z, sx, sz in plan.blocks:
        _boarded_stairs(root, x, z, sx, sz, wall, cap)


HUNG = {"Living": 3, "Bedroom": 2, "Hall": 2, "Office": 2, "Classroom": 4, "Bar": 4, "Kitchen": 1, "Gym": 3}


def _pictures(root, plan, base=0.0, pre=""):
    """Pictures, maps and notices on the outer walls, where nothing tall stands before them. Inner walls are drawn too low."""
    x0, x1 = min(r.x0 for r in plan.rooms), max(r.x1 for r in plan.rooms)
    z0, z1 = min(r.z0 for r in plan.rooms), max(r.z1 for r in plan.rooms)
    for i, r in enumerate(plan.rooms):
        solid = [(x, z) + rooms.footprint(n, b) + (rooms.PIECES[n][2],) for n, x, z, b in r.pieces if not n.startswith("Spot")] + list(r.fixed)
        places = []
        for side, wall in (("s", abs(r.z0 - z0) < 0.01), ("w", abs(r.x0 - x0) < 0.01), ("e", abs(r.x1 - x1) < 0.01), ("n", abs(r.z1 - z1) < 0.01)):
            if not wall:
                continue
            lo, hi = (r.x0, r.x1) if side in "ns" else (r.z0, r.z1)
            a = lo + 0.7
            while a < hi - 0.65:
                x, z = {"s": (a, r.z0), "n": (a, r.z1), "w": (r.x0, a), "e": (r.x1, a)}[side]
                free = all(abs(x - q[0]) > q[2] / 2 + 0.5 or abs(z - q[1]) > q[3] / 2 + 0.5 or q[4] < 1.15 for q in solid)
                if free and not (side == "n" and any(abs(x - f) < w / 2 + 0.9 for f, w in plan.fronts)):
                    places.append((side, x, z))
                a += 1.5
        for k, (side, x, z) in enumerate(places[(i * 3) % 2::2][:HUNG.get(r.kind, 0)]):
            w, h = ((0.7, 0.5), (0.45, 0.6), (0.95, 0.6))[(i + k) % 3]
            dx, dz = {"s": (0, 1), "n": (0, -1), "w": (1, 0), "e": (-1, 0)}[side]
            for grow, off, colour in ((0.08, 0.02, "#4A3424"), (0.0, 0.035, CLOTH[(i + k * 2) % len(CLOTH)] if k % 2 else "#C9B48F")):
                size = (w + grow, h + grow, 0.03) if side in "ns" else (0.03, h + grow, w + grow)
                box(pre + "Deco_Picture", size, (x + dx * off, base + 1.62, z + dz * off), M(colour), root, bevel=0)


def _boarded_stairs(root, x, z, sx, sz, wall, cap):
    """The closed box of the stairs to the flat above: a shut door towards the room, nailed up with boards."""
    h = 2.3
    box("Wall_Stairwell", (sx, h, sz), (x, h / 2, z), wall, root, bevel=0)
    box("Wall_StairwellCap", (sx + 0.03, 0.05, sz + 0.03), (x, h + 0.025, z), cap, root, bevel=0)
    kit.col("Stairwell", (sx, CEILING, sz), (x, CEILING / 2, z), root)
    s = -1 if x > 0 else 1
    f = x + s * sx / 2
    box("Wall_StairDoorFrame", (0.06, 2.06, 1.04), (f + s * 0.02, 1.03, z), M("#4A3424"), root, bevel=0)
    box("Wall_StairDoor", (0.06, 1.96, 0.86), (f + s * 0.04, 0.98, z), M("#6E5038"), root, bevel=0)
    for y, roll, m in ((0.55, 9, "#A98458"), (1.05, -7, "#8C7A5E"), (1.55, 5, "#A98458")):
        box("Wall_StairBoard", (0.04, 0.17, 1.2), (f + s * 0.09, y, z), M(m), root, bevel=0, rot=(roll, 0, 0))
