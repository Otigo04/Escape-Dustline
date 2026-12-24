"""Floor plans of the enterable kit buildings: rooms, inner walls, furniture, a place for a container per room.

Pure data and geometry, no Blender: kit2/interior.py builds the walls and the furniture from it (houses.py, buildings.py),
and `python3 tools/blender/kit2/rooms.py` writes the same plans for Unity (Scripts/Raid/Maps/HousePlans.Data.cs), where the
layouts, the locked doors and the tests read them. Change a plan here, then: export the models, run this file.

Coordinates as everywhere in the kit: x right, z to the front door, origin = middle of the footprint. Meters.

A plan lists its rooms (rectangles between the walls), each with the opening it is entered by, and the inner walls. The
furniture is set by furnish(): what belongs to the kind of room goes along its walls, never in front of a door, and every
room keeps a way for a body of WALK radius from its doors to its container. Everything is seeded, so a house looks the
same on every machine and every run.
"""
import math
import os
import random
import zlib

T = 0.25            # outer wall
TI = 0.12           # inner wall
DOOR = 1.4          # inner opening. The NavMesh agent has a radius of 0.5, so 1.4 leaves it a lane of 0.4
WALK = 0.56         # half the width that has to stay free (agent 0.5 and a bit for the voxels)
STEP = 0.1          # grid of the way check
LEAF = 1.35         # the front door's leaves swing this far in

# what stands in the rooms: width along the wall, depth, height, blocks the way
PIECES = {
    "Sofa": (2.0, 0.85, 0.8, True), "Armchair": (0.85, 0.85, 0.8, True), "Tv": (1.3, 0.45, 1.1, True),
    "Bookshelf": (1.2, 0.35, 1.75, True), "Dining": (1.5, 1.5, 0.75, True), "Fireplace": (1.6, 0.6, 1.2, True),
    "Plant": (0.45, 0.45, 0.9, True), "Kitchen": (2.4, 0.65, 0.95, True), "KitchenS": (1.8, 0.65, 0.95, True),
    "Fridge": (0.7, 0.68, 1.75, True), "Cupboard": (1.0, 0.42, 1.7, True), "Table": (0.9, 1.3, 0.75, True),
    "Bin": (0.35, 0.35, 0.5, True), "Bed": (1.5, 2.05, 0.95, True), "BedS": (1.0, 2.0, 0.9, True),
    "Nightstand": (0.45, 0.4, 0.75, True), "Wardrobe": (1.3, 0.6, 1.75, True), "Dresser": (1.0, 0.45, 1.3, True),
    "Toilet": (0.45, 0.68, 0.85, True), "Sink": (0.65, 0.45, 1.5, True), "Tub": (1.6, 0.75, 0.6, True),
    "Shower": (0.9, 0.9, 1.75, True), "Washer": (0.62, 0.62, 0.9, True), "Shelf": (1.6, 0.45, 1.75, True),
    "ShelfS": (1.0, 0.45, 1.75, True), "Crates": (0.95, 0.75, 1.0, True), "Barrel": (0.6, 0.6, 0.9, True),
    "Sacks": (0.9, 0.6, 0.55, True), "Desk": (1.2, 1.1, 1.1, True), "Files": (0.9, 0.45, 1.3, True),
    "Coats": (0.8, 0.32, 1.7, True), "ShoeBench": (0.8, 0.35, 0.45, True), "Workbench": (2.0, 0.62, 1.1, True),
    "Tyres": (0.7, 0.7, 0.75, True), "Cooler": (1.4, 0.7, 1.75, True), "Lockers": (1.8, 0.45, 1.75, True),
    "Bench": (1.6, 0.4, 0.45, True), "Oven": (1.4, 0.8, 1.5, True), "Hay": (1.2, 0.8, 0.7, True),
    "Safe": (0.8, 0.75, 1.0, True),
    # a container of the map goes here (ContainerSpot), nothing is built
    "Spot": (1.3, 1.16, 0.7, True),
    # the same for the long weapon case
    "SpotWide": (1.76, 1.16, 0.7, True),
}

# what a room gets, in the order it is set; a piece that finds no place is left out. The ones before "|" have to fit.
FURNITURE = {
    "Hall": "| Coats ShoeBench Spot Plant",
    "Living": "Sofa Tv Spot | Bookshelf Dining Armchair Plant Dresser",
    "LivingWide": "Sofa Tv SpotWide | Bookshelf Armchair Plant Dresser",
    "LivingFire": "Sofa Fireplace Spot | Dining Bookshelf Armchair Plant",
    "Kitchen": "Kitchen Fridge Spot | Table Cupboard Bin",
    "KitchenSmall": "KitchenS Fridge Spot | Table Bin",
    "LivingKitchen": "Kitchen Sofa Spot | Fridge Tv Table",
    "Bedroom": "Bed Wardrobe Spot | Nightstand Dresser Plant",
    "BedroomSmall": "BedS Wardrobe Spot | Nightstand",
    "Bathroom": "Toilet Sink | Tub Shower Washer Spot Bin",
    "Shower": "Toilet Sink | Shower Washer Bin",
    "Toilet": "Toilet Sink | Bin",
    "Storeroom": "Shelf Spot | Crates Barrel ShelfS Sacks",
    "Stock": "ShelfS Spot | Barrel Crates Sacks",
    "Pantry": "Shelf Spot | Sacks Barrel ShelfS Crates",
    "Office": "Desk Files Spot | Bookshelf Safe Plant",
    "OfficeWide": "Desk Files SpotWide | Bookshelf Safe Plant",
    "Garage": "Workbench Tyres Spot | Shelf Barrel Crates",
    "Lockers": "Lockers Bench Spot | Lockers Bin",
    "Bakehouse": "Oven Workbench Spot | Shelf Sacks Sacks",
    "Cold": "Cooler Cooler Spot | Crates Crates ShelfS",
    "SalesRoom": "Shelf Shelf Cooler Spot | ShelfS Crates Plant",
    "Bar": "Dining Dining Spot | Table Barrel",
    # furnished by the building itself, only a place for a container
    "Plain": "Spot",
}
# the RoomKind of Unity for a furnishing that is not one itself
KIND = {
    "Stock": "Storeroom", "LivingWide": "Living", "OfficeWide": "Office",

    "LivingFire": "Living", "KitchenSmall": "Kitchen", "LivingKitchen": "Living", "BedroomSmall": "Bedroom", "Shower": "Bathroom", "Toilet": "Bathroom",
    "Pantry": "Storeroom", "Lockers": "Storeroom", "Bakehouse": "Workshop", "Cold": "Storeroom", "Plain": "Hall",
}


class Room:
    """Rectangle x0..x1, z0..z1. door = (side, position along that side, width): the opening it is entered by, side n is
    towards +z (the front), e is +x. fixed = solid things the building puts there itself: (x, z, size x, size z, height)."""

    def __init__(self, style, x0, z0, x1, z1, door, lock=False, kind=None, fixed=()):
        self.style, self.kind = style, kind or KIND.get(style, style)
        self.x0, self.z0, self.x1, self.z1 = x0, z0, x1, z1
        self.door, self.lock, self.fixed = door, lock, list(fixed)
        self.pieces = []        # (name, x, z, back) of the middle; back = the side its back is to

    @property
    def door_at(self):
        side, at, _ = self.door
        off = TI / 2
        return {"n": (at, self.z1 + off), "s": (at, self.z0 - off), "e": (self.x1 + off, at), "w": (self.x0 - off, at)}[side]

    @property
    def yaw(self):
        """The way through the door into the room, as a Unity yaw."""
        return {"n": 180, "s": 0, "e": 270, "w": 90}[self.door[0]]

    def spot(self):
        return next((p for p in self.pieces if p[0].startswith("Spot")), None)


class Plan:
    """rooms, inner walls as (axis, at, from, to) with axis x (runs along x at z = at) or z, fronts = front doors (x, w),
    blocks = closed-off boxes (x, z, size x, size z) up to the ceiling, extra = openings that no room is entered by
    (x, z, width, axis of the wall)."""

    def __init__(self, rooms, walls, fronts, front_z, blocks=(), extra=()):
        self.rooms, self.walls, self.fronts, self.front_z = rooms, walls, fronts, front_z
        self.blocks, self.extra = list(blocks), list(extra)

    def mirrored(self):
        flip = {"n": "n", "s": "s", "e": "w", "w": "e"}
        rooms = []
        for r in self.rooms:
            side, at, w = r.door
            door = (flip[side], -at if side in "ns" else at, w)
            rooms.append(Room(r.style, -r.x1, r.z0, -r.x0, r.z1, door, r.lock, r.kind, [(-x, z, sx, sz, h) for x, z, sx, sz, h in r.fixed]))
        walls = [("x", at, -b, -a) if axis == "x" else ("z", -at, a, b) for axis, at, a, b in self.walls]
        return Plan(rooms, walls, [(-x, w) for x, w in self.fronts], self.front_z, [(-x, z, sx, sz) for x, z, sx, sz in self.blocks],
                    [(-x, z, w, axis) for x, z, w, axis in self.extra])

    def openings(self):
        """Every opening in an inner wall: (x, z, width, axis of the wall)."""
        out = list(self.extra)
        for r in self.rooms:
            x, z = r.door_at
            if z < self.front_z - 0.3 or r.door[0] in "ew":
                out.append((x, z, r.door[2], "x" if r.door[0] in "ns" else "z"))
        return out

    def wall_parts(self):
        """The inner walls without their openings: (x, z, size x, size z)."""
        out = []
        for axis, at, a, b in self.walls:
            gaps = sorted((o[0] - o[2] / 2, o[0] + o[2] / 2) if axis == "x" else (o[1] - o[2] / 2, o[1] + o[2] / 2)
                          for o in self.openings() if o[3] == axis and abs((o[1] if axis == "x" else o[0]) - at) < 0.2
                          and a - 0.01 < (o[0] if axis == "x" else o[1]) < b + 0.01)
            at0 = a
            for g0, g1 in gaps + [(b, b)]:
                if g0 - at0 > 0.02:
                    m, ln = (at0 + g0) / 2, g0 - at0
                    out.append((m, at, ln, TI) if axis == "x" else (at, m, TI, ln))
                at0 = max(at0, g1)
        return out

    def solids(self):
        """What blocks the way inside: (x, z, size x, size z, height)."""
        out = [(x, z, sx, sz, 2.4) for x, z, sx, sz in self.wall_parts()] + [(x, z, sx, sz, 2.4) for x, z, sx, sz in self.blocks]
        for r in self.rooms:
            out += r.fixed
            for name, x, z, back in r.pieces:
                if not name.startswith("Spot"):
                    sx, sz = footprint(name, back)
                    out.append((x, z, sx, sz, PIECES[name][2]))
        return out


def footprint(name, back):
    w, d = PIECES[name][:2]
    return (w, d) if back in "ns" else (d, w)


# ---------------------------------------------------------------- furnishing

def _overlap(a, b, gap=0.0):
    return abs(a[0] - b[0]) < (a[2] + b[2]) / 2 + gap and abs(a[1] - b[1]) < (a[3] + b[3]) / 2 + gap


def _doorways(plan, room):
    """Openings on the edge of the room, as the keep-out in front of each and the point one steps in at."""
    out = []
    ops = [(x, z, w, axis, 1.05) for x, z, w, axis in plan.openings()]
    ops += [(x, plan.front_z, w, "x", LEAF) for x, w in plan.fronts]
    for x, z, w, axis, deep in ops:
        if axis == "x" and room.x0 - 0.2 < x < room.x1 + 0.2 and (abs(z - room.z1) < 0.4 or abs(z - room.z0) < 0.4):
            s = -1 if abs(z - room.z1) < 0.4 else 1
            edge = room.z1 if s < 0 else room.z0
            out.append(((x, edge + s * deep / 2, w, deep), (x, edge + s * (WALK + 0.04))))
        elif axis == "z" and room.z0 - 0.2 < z < room.z1 + 0.2 and (abs(x - room.x1) < 0.4 or abs(x - room.x0) < 0.4):
            s = -1 if abs(x - room.x1) < 0.4 else 1
            edge = room.x1 if s < 0 else room.x0
            out.append(((edge + s * deep / 2, z, deep, w), (edge + s * (WALK + 0.04), z)))
    return out


def _front_of(name, x, z, back):
    """Where one stands to use a piece."""
    d = PIECES[name][1] / 2 + WALK + 0.06
    return {"n": (x, z - d), "s": (x, z + d), "e": (x - d, z), "w": (x + d, z)}[back]


def _connected(room, rects, points):
    """True if a body of WALK radius gets from the first point to all others inside the room."""
    nx, nz = int((room.x1 - room.x0) / STEP) + 1, int((room.z1 - room.z0) / STEP) + 1

    def free(x, z):
        # openings are part of the walls, a body stands in them with its middle on the edge: handled by the start points
        if x < room.x0 + WALK - 0.01 or x > room.x1 - WALK + 0.01 or z < room.z0 + WALK - 0.01 or z > room.z1 - WALK + 0.01:
            return False
        for rx, rz, sx, sz in rects:
            dx, dz = max(abs(x - rx) - sx / 2, 0), max(abs(z - rz) - sz / 2, 0)
            if dx * dx + dz * dz < WALK * WALK:
                return False
        return True

    def cell(p):
        best, at = 9.0, None
        ci, ck = round((p[0] - room.x0) / STEP), round((p[1] - room.z0) / STEP)
        for i in range(max(0, ci - 3), min(nx, ci + 4)):
            for k in range(max(0, ck - 3), min(nz, ck + 4)):
                x, z = room.x0 + i * STEP, room.z0 + k * STEP
                d = math.hypot(x - p[0], z - p[1])
                if d < best and free(x, z):
                    best, at = d, (i, k)
        return at if best < 0.3 else None

    cells = [cell(p) for p in points]
    if any(c is None for c in cells):
        return False
    seen, todo = {cells[0]}, [cells[0]]
    while todo:
        i, k = todo.pop()
        for di, dk in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            n = (i + di, k + dk)
            if n not in seen and 0 <= n[0] < nx and 0 <= n[1] < nz and free(room.x0 + n[0] * STEP, room.z0 + n[1] * STEP):
                seen.add(n)
                todo.append(n)
    return all(c in seen for c in cells)


def furnish(plan, room, rng):
    text = FURNITURE[room.style]
    must, _, more = text.partition("|")
    names = [(n, True) for n in must.split()] + [(n, False) for n in more.split()]
    doors = _doorways(plan, room)
    keep = [k for k, _ in doors]
    points = [p for _, p in doors]
    rects = [(x, z, sx, sz) for x, z, sx, sz, _ in room.fixed]
    rects += [b for b in plan.blocks if _overlap(b, ((room.x0 + room.x1) / 2, (room.z0 + room.z1) / 2, room.x1 - room.x0, room.z1 - room.z0))]
    gap = 0.03
    for name, needed in names:
        w, d = PIECES[name][:2]
        found = []
        for back in "nsew":
            sx, sz = footprint(name, back)
            lo, hi = (room.x0 + sx / 2 + gap, room.x1 - sx / 2 - gap) if back in "ns" else (room.z0 + sz / 2 + gap, room.z1 - sz / 2 - gap)
            if hi < lo:
                continue
            n = max(1, int((hi - lo) / 0.15))
            for i in range(n + 1):
                a = lo + (hi - lo) * i / n
                x, z = {"n": (a, room.z1 - d / 2 - gap), "s": (a, room.z0 + d / 2 + gap), "e": (room.x1 - d / 2 - gap, a), "w": (room.x0 + d / 2 + gap, a)}[back]
                me = (x, z, sx, sz)
                if any(_overlap(me, k) for k in keep) or any(_overlap(me, r, 0.02) for r in rects):
                    continue
                # into a corner or next to another piece rather than in the middle of a wall; tall pieces at the back
                corner = min(a - lo, hi - a)
                beside = min((math.hypot(x - r[0], z - r[1]) for r in rects), default=3.0)
                score = min(corner, 1.5) + 0.25 * min(beside, 3.0) + rng.random() * 0.8
                if name in ("Nightstand",):
                    score = beside + (0 if any(p[0].startswith("Bed") and p[3] == back for p in room.pieces) else 3)
                if name in ("Tv", "Fireplace"):
                    sofa = next((p for p in room.pieces if p[0] == "Sofa"), None)
                    if sofa and {"n": "s", "s": "n", "e": "w", "w": "e"}[sofa[3]] == back:
                        score += abs(a - (sofa[1] if back in "ns" else sofa[2])) - 2.0
                found.append((score, x, z, back))
        found.sort()
        done = False
        for _, x, z, back in found[:60]:
            sx, sz = footprint(name, back)
            use = [_front_of(name, x, z, back)] if name in ("Spot", "SpotWide", "Toilet", "Sink") else []
            if _connected(room, rects + [(x, z, sx, sz)], points + use):
                room.pieces.append((name, round(x, 3), round(z, 3), back))
                rects.append((x, z, sx, sz))
                points += use
                done = True
                break
        if not done and needed:
            raise RuntimeError(f"{name} finds no place in {room.style} {room.x0}..{room.x1} x {room.z0}..{room.z1}")


# ---------------------------------------------------------------- the plans

def _w(*walls):
    return list(walls)


def single_a():
    # living room across the front, kitchen beside it; bedroom, bath and a storeroom at the back
    return Plan([
        Room("Living", -4.25, -0.4, 1.2, 3.75, ("n", 0.0, 2.0)),
        Room("KitchenSmall", 1.32, 0.35, 4.25, 3.75, ("w", 1.35, DOOR)),
        Room("BedroomSmall", -4.25, -3.75, -0.9, -0.52, ("n", -2.0, DOOR)),
        Room("Bathroom", -0.78, -3.75, 1.2, -0.52, ("n", 0.2, DOOR)),
        Room("Storeroom", 1.32, -3.75, 4.25, 0.23, ("n", 3.0, DOOR), lock=True),
    ], _w(("z", 1.26, -3.75, 3.75), ("x", 0.29, 1.26, 4.25), ("x", -0.46, -4.25, 1.26), ("z", -0.84, -3.75, -0.46)),
        [(0.0, 2.0)], 4.0)


def single_b():
    # a hall down the middle: living room left, kitchen and bath right, bedroom behind with a closet
    return Plan([
        Room("Hall", -1.2, -0.95, 1.2, 3.75, ("n", 0.0, 2.0)),
        Room("Living", -4.25, -0.95, -1.32, 3.75, ("e", 1.2, DOOR)),
        Room("KitchenSmall", 1.32, 1.0, 4.25, 3.75, ("w", 1.85, DOOR)),
        Room("Shower", 1.32, -1.55, 4.25, 0.88, ("w", 0.1, DOOR)),
        Room("BedroomSmall", -4.25, -3.75, 1.2, -1.07, ("n", 0.2, DOOR)),
        Room("Storeroom", 1.32, -3.75, 4.25, -1.67, ("w", -2.75, DOOR), lock=True),
    ], _w(("z", -1.26, -1.01, 3.75), ("z", 1.26, -3.75, 3.75), ("x", -1.01, -4.25, 1.26), ("x", 0.94, 1.26, 4.25), ("x", -1.61, 1.26, 4.25)),
        [(0.0, 2.0)], 4.0)


def double_a():
    return Plan([
        Room("Hall", -1.3, -0.4, 1.3, 3.75, ("n", 0.0, 2.0)),
        Room("LivingFire", -6.25, -0.4, -1.42, 3.75, ("e", 1.2, DOOR)),
        Room("Kitchen", 1.42, -0.4, 6.25, 3.75, ("w", 1.2, DOOR)),
        Room("Bedroom", -6.25, -3.75, -1.42, -0.52, ("n", -3.6, DOOR)),
        Room("Bathroom", -1.3, -3.75, 1.3, -0.52, ("n", 0.0, DOOR)),
        Room("Office", 1.42, -3.75, 4.2, -0.52, ("n", 2.6, DOOR)),
        Room("Pantry", 4.32, -3.75, 6.25, -0.52, ("n", 5.3, DOOR), lock=True),
    ], _w(("z", -1.36, -3.75, 3.75), ("z", 1.36, -3.75, 3.75), ("x", -0.46, -6.25, 6.25), ("z", 4.26, -3.75, -0.46)), [(0.0, 2.0)], 4.0)


def double_b():
    return Plan([
        Room("Living", -6.25, 0.1, 1.3, 3.75, ("n", 0.0, 2.0)),
        Room("Kitchen", 1.42, 0.1, 6.25, 3.75, ("w", 1.3, DOOR)),
        Room("Bedroom", -6.25, -3.75, -2.7, -0.02, ("n", -4.2, DOOR)),
        Room("Bathroom", -2.58, -3.75, -0.4, -0.02, ("n", -1.5, DOOR)),
        Room("BedroomSmall", -0.28, -3.75, 2.9, -0.02, ("n", 0.5, DOOR)),
        Room("Storeroom", 3.02, -3.75, 6.25, -0.02, ("n", 4.7, DOOR), lock=True),
    ], _w(("z", 1.36, 0.04, 3.75), ("x", 0.04, -6.25, 6.25), ("z", -2.64, -3.75, 0.04), ("z", -0.34, -3.75, 0.04), ("z", 2.96, -3.75, 0.04)),
        [(0.0, 2.0)], 4.0)


def bungalow_a():
    return Plan([
        Room("Living", -5.25, -0.35, 1.3, 3.25, ("n", 0.0, 2.0)),
        Room("Kitchen", 1.42, -0.35, 5.25, 3.25, ("w", 1.0, DOOR)),
        Room("Bedroom", -5.25, -3.25, -1.5, -0.47, ("n", -2.7, DOOR)),
        Room("Bathroom", -1.38, -3.25, 1.3, -0.47, ("n", 0.0, DOOR)),
        Room("Storeroom", 1.42, -3.25, 5.25, -0.47, ("n", 4.0, DOOR), lock=True),
    ], _w(("z", 1.36, -3.25, 3.25), ("x", -0.41, -5.25, 5.25), ("z", -1.44, -3.25, -0.41)), [(0.0, 2.0)], 3.5)


def bungalow_b():
    return Plan([
        Room("Hall", -1.3, -0.3, 1.3, 3.25, ("n", 0.0, 2.0)),
        Room("LivingFire", -5.25, -0.3, -1.42, 3.25, ("e", 1.0, DOOR)),
        Room("Kitchen", 1.42, -0.3, 5.25, 3.25, ("w", 1.0, DOOR)),
        Room("BedroomSmall", -5.25, -3.25, -1.42, -0.42, ("n", -3.4, DOOR)),
        Room("Bathroom", -1.3, -3.25, 1.3, -0.42, ("n", 0.0, DOOR)),
        Room("Office", 1.42, -3.25, 5.25, -0.42, ("n", 3.4, DOOR), lock=True),
    ], _w(("z", -1.36, -3.25, 3.25), ("z", 1.36, -3.25, 3.25), ("x", -0.36, -5.25, 5.25)), [(0.0, 2.0)], 3.5)


def bungalow_garage():
    # the house around x = -2, the garage at the east end behind the kitchen
    return Plan([
        Room("Living", -7.25, -0.35, -0.7, 3.25, ("n", -2.0, 2.0)),
        Room("Kitchen", -0.58, -0.9, 3.27, 3.25, ("w", 1.0, DOOR)),
        Room("Bedroom", -7.25, -3.25, -3.5, -0.47, ("n", -4.7, DOOR)),
        Room("Bathroom", -3.38, -3.25, -0.7, -0.47, ("n", -2.0, DOOR)),
        Room("Pantry", -0.58, -3.25, 3.27, -1.02, ("n", 1.2, DOOR)),
        Room("Garage", 3.48, -3.25, 7.25, 2.25, ("w", 0.2, DOOR), lock=True),
    ], _w(("z", -0.64, -3.25, 3.25), ("x", -0.41, -7.25, -0.64), ("x", -0.96, -0.64, 3.27), ("z", -3.44, -3.25, -0.41)), [(-2.0, 2.0)], 3.5)


def townhouse():
    # the stairs to the flat above stand in a closed box beside the living room, their door is nailed shut
    return Plan([
        Room("Living", -3.25, 0.5, 3.25, 4.25, ("n", 0.0, 1.8)),
        Room("KitchenSmall", -3.25, -4.25, -0.35, 0.38, ("n", -1.9, DOOR)),
        Room("Bathroom", -0.23, -1.4, 3.25, 0.38, ("n", 0.7, DOOR)),
        Room("BedroomSmall", -0.23, -4.25, 3.25, -1.52, ("w", -3.0, DOOR), lock=True),
    ], _w(("x", 0.44, -3.25, 3.25), ("z", -0.29, -4.25, 0.44), ("x", -1.46, -0.29, 3.25)), [(0.0, 1.8)], 4.5,
        blocks=[(2.7, 1.25, 1.1, 1.5)])


def terrace():
    # three narrow homes side by side, each with its own front door and nothing between them
    rooms, walls = [], [("z", -3.0, -3.75, 3.75), ("z", 3.0, -3.75, 3.75)]
    for i, cx in enumerate((-6.0, 0.0, 6.0)):
        x0, x1 = (-8.75, -3.06) if i == 0 else (-2.94, 2.94) if i == 1 else (3.06, 8.75)
        s = -1 if i == 1 else 1
        mid = cx + s * 0.35
        rooms.append(Room("LivingKitchen", x0, 0.1, x1, 3.75, ("n", cx, 1.6)))
        left = Room("BedroomSmall", x0, -3.75, mid - 0.06, -0.02, ("n", mid - 1.35, DOOR), lock=i == 1)
        right = Room("Bathroom" if s > 0 else "BedroomSmall", mid + 0.06, -3.75, x1, -0.02, ("n", mid + 1.35, DOOR))
        if s < 0:
            left.style, left.kind, left.lock = "Shower", "Bathroom", False
            right.lock = True
        rooms += [left, right]
        walls += [("x", 0.04, x0, x1), ("z", mid, -3.75, 0.04)]
    return Plan(rooms, walls, [(-6.0, 1.6), (0.0, 1.6), (6.0, 1.6)], 4.0)


def shop():
    # sales room in front (the counter faces the door), storeroom, toilet and office side by side behind
    return Plan([
        Room("SalesRoom", -3.75, -0.7, 3.75, 4.25, ("n", 0.0, 1.8), fixed=[(-2.35, 1.0, 2.2, 0.7, 1.05)]),
        Room("Storeroom", -3.75, -4.25, -0.9, -0.82, ("n", -2.2, DOOR)),
        Room("Toilet", -0.78, -4.25, 0.9, -0.82, ("n", 0.05, DOOR)),
        Room("Office", 1.02, -4.25, 3.75, -0.82, ("n", 2.4, DOOR), lock=True),
    ], _w(("x", -0.76, -3.75, 3.75), ("z", -0.84, -4.25, -0.76), ("z", 0.96, -4.25, -0.76)), [(0.0, 1.8)], 4.5)


def farmhouse():
    return Plan([
        Room("Hall", -1.4, -0.4, 1.4, 4.25, ("n", 0.0, 2.0)),
        Room("LivingFire", -6.75, -0.4, -1.52, 4.25, ("e", 1.5, DOOR)),
        Room("Kitchen", 1.52, -0.4, 6.75, 4.25, ("w", 1.5, DOOR)),
        Room("Bedroom", -6.75, -4.25, -1.52, -0.52, ("n", -4.0, DOOR)),
        Room("Bathroom", -1.4, -4.25, 1.4, -0.52, ("n", 0.0, DOOR)),
        Room("BedroomSmall", 1.52, -4.25, 4.3, -0.52, ("n", 2.7, DOOR)),
        Room("Pantry", 4.42, -4.25, 6.75, -0.52, ("n", 5.6, DOOR), lock=True),
    ], _w(("z", -1.46, -4.25, 4.25), ("z", 1.46, -4.25, 4.25), ("x", -0.46, -6.75, 6.75), ("z", 4.36, -4.25, -0.46)), [(0.0, 2.0)], 4.5)


def villa():
    plan = single_a()
    plan.rooms[0].style = "LivingWide"
    return plan


def villa_large():
    # the Captain's villa: a wide hall, his desk and safe behind it (quest places), the wings left and right
    return Plan([
        Room("Hall", -2.2, 0.1, 2.2, 4.75, ("n", 0.0, 2.0)),
        Room("LivingFire", -6.75, -0.4, -2.32, 4.75, ("e", 1.6, DOOR)),
        Room("Kitchen", 2.32, -0.4, 6.75, 4.75, ("w", 1.6, DOOR)),
        Room("OfficeWide", -2.2, -4.75, 2.2, -0.02, ("n", 0.0, DOOR)),
        Room("Bedroom", -6.75, -4.75, -2.32, -0.52, ("n", -4.2, DOOR)),
        Room("Bathroom", 2.32, -2.44, 6.75, -0.52, ("n", 3.4, DOOR)),
        Room("Storeroom", 2.32, -4.75, 6.75, -2.56, ("w", -3.7, DOOR), lock=True),
    ], _w(("z", -2.26, -4.75, 4.75), ("z", 2.26, -4.75, 4.75), ("x", 0.04, -2.26, 2.26), ("x", -0.46, -6.75, -2.26), ("x", -0.46, 2.26, 6.75),
          ("x", -2.5, 2.26, 6.75)), [(0.0, 2.0)], 5.0)


def supermarket():
    shelves = [(x, 1.0, 0.9, 5.0, 1.8) for x in (-9.0, -4.5, 4.5, 9.0)]
    tills = [(x, 5.6, 2.4, 0.8, 0.9) for x in (-6.0, 6.0)]
    return Plan([
        Room("SalesRoom", -13.75, -2.9, 13.75, 6.75, ("n", 0.0, 4.0), fixed=shelves + tills),
        Room("Storeroom", -13.75, -6.75, -4.6, -3.02, ("n", -7.0, 1.6)),
        Room("Office", -4.48, -6.75, 0.2, -3.02, ("n", -2.2, DOOR)),
        Room("Toilet", 0.32, -6.75, 3.4, -3.02, ("n", 1.8, DOOR)),
        Room("Cold", 3.52, -6.75, 13.75, -3.02, ("n", 7.0, 1.6)),
    ], _w(("x", -2.96, -13.75, 13.75), ("z", -4.54, -6.75, -2.96), ("z", 0.26, -6.75, -2.96), ("z", 3.46, -6.75, -2.96)), [(0.0, 4.0)], 7.0)


def school():
    def desks(cx):
        return [(cx + dx, z, 1.2, 0.6, 0.75) for dx in (-1.5, 1.5) for z in (0.3, 2.1)]
    return Plan([
        Room("Hall", -2.6, -0.4, 2.6, 4.25, ("n", 0.0, 4.0)),
        Room("Plain", -10.75, -1.64, -2.72, 4.25, ("e", 1.2, 1.6), kind="Classroom", fixed=desks(-7.2) + [(-10.2, 1.0, 0.8, 1.6, 0.8)]),
        Room("Plain", 2.72, -1.64, 10.75, 4.25, ("w", 1.2, 1.6), kind="Classroom", fixed=desks(7.2) + [(10.2, 1.0, 0.8, 1.6, 0.8)]),
        Room("Toilet", -2.6, -4.25, 2.6, -0.52, ("n", 0.0, DOOR)),
        Room("Office", -10.75, -4.25, -2.72, -1.76, ("n", -4.2, DOOR), lock=True),
        Room("Storeroom", 2.72, -4.25, 10.75, -1.76, ("n", 4.2, DOOR)),
    ], _w(("z", -2.66, -4.25, 4.25), ("z", 2.66, -4.25, 4.25), ("x", -0.46, -2.66, 2.66), ("x", -1.7, -10.75, -2.66), ("x", -1.7, 2.66, 10.75)),
        [(0.0, 4.0)], 4.5)


def gym():
    return Plan([
        Room("Plain", -6.75, -4.25, 3.2, 4.25, ("n", 0.0, 4.0), kind="Gym", fixed=[(-3.9, 3.9, 3.0, 0.4, 0.45)]),
        Room("Lockers", 3.32, 0.1, 6.75, 4.25, ("w", 1.6, DOOR), lock=True),
        Room("Storeroom", 3.32, -4.25, 6.75, -0.02, ("w", -1.8, DOOR)),
    ], _w(("z", 3.26, -4.25, 4.25), ("x", 0.04, 3.26, 6.75)), [(0.0, 4.0)], 4.5)


def pub():
    return Plan([
        Room("Bar", -4.75, -1.34, 4.75, 3.75, ("n", 0.0, 2.0), fixed=[(-1.5, 0.5, 3.0, 0.7, 1.05)]),
        Room("KitchenSmall", -4.75, -3.75, -0.7, -1.46, ("n", -2.9, DOOR)),
        Room("Toilet", -0.58, -3.75, 1.70, -1.46, ("n", 0.80, DOOR)),
        Room("Stock", 1.82, -3.75, 4.75, -1.46, ("n", 2.6, DOOR), lock=True),
    ], _w(("x", -1.4, -4.75, 4.75), ("z", -0.64, -3.75, -1.4), ("z", 1.76, -3.75, -1.4)), [(0.0, 2.0)], 4.0)


def bakery():
    return Plan([
        Room("Plain", -3.75, 0.1, 3.75, 3.25, ("n", 0.0, 1.8), kind="SalesRoom", fixed=[(-2.3, 0.95, 2.2, 0.7, 1.0)]),
        Room("Bakehouse", -3.75, -3.25, 1.3, -0.02, ("n", 0.3, DOOR)),
        Room("Storeroom", 1.42, -3.25, 3.75, -0.02, ("n", 2.6, DOOR), lock=True),
    ], _w(("x", 0.04, -3.75, 3.75), ("z", 1.36, -3.25, 0.04)), [(0.0, 1.8)], 3.5)


def gas_station():
    # the shop stands around (-2.5, -2), 7 x 6
    return Plan([
        Room("SalesRoom", -5.75, -2.4, 0.75, 0.75, ("n", -2.5, 2.0)),
        Room("Office", -5.75, -4.75, -2.0, -2.52, ("n", -3.4, DOOR), lock=True),
        Room("Toilet", -1.88, -4.75, 0.75, -2.52, ("n", -0.6, DOOR)),
    ], _w(("x", -2.46, -5.75, 0.75), ("z", -1.94, -4.75, -2.46)), [(-2.5, 2.0)], 1.0)


TWO = {"Single": (single_a, single_b), "SingleUpper": (single_b, single_a), "Double": (double_a, double_b), "DoubleUpper": (double_b, double_a),
       "Bungalow": (bungalow_a, bungalow_b)}
ONE = {"Townhouse": townhouse, "Terrace": terrace, "Shop": shop, "Farmhouse": farmhouse, "BungalowGarage": bungalow_garage}
LANDMARKS = {"Villa": villa, "VillaLarge": villa_large, "Supermarket": supermarket, "School": school, "Gym": gym, "Pub": pub, "Bakery": bakery,
             "GasStation": gas_station}
_done = {}


def plan_of(model):
    """The furnished plan of a model (House_<kind>_<palette> or a landmark), None without one."""
    if model in _done:
        return _done[model]
    plan = None
    if model.startswith("House_"):
        kind, p = model[6:].rsplit("_", 1)
        p = int(p)
        if kind in TWO:
            plan = TWO[kind][p % 2]()
            plan = plan.mirrored() if p >= 2 else plan
        elif kind in ONE:
            plan = ONE[kind]()
            plan = plan.mirrored() if p % 2 and kind != "BungalowGarage" else plan
    elif model in LANDMARKS:
        plan = LANDMARKS[model]()
    if plan is not None:
        seed = zlib.crc32(model.encode())
        for i, r in enumerate(plan.rooms):
            error = None
            # the order decides what fits: a few tries, the first that sets everything needed
            for attempt in range(40):
                r.pieces = []
                try:
                    furnish(plan, r, random.Random(seed + i * 101 + attempt * 7919))
                    error = None
                    break
                except RuntimeError as e:
                    error = e
            if error:
                raise RuntimeError(f"{model}: {error}")
    _done[model] = plan
    return plan


def models():
    return [f"House_{k}_{p}" for k in list(TWO) + list(ONE) for p in range(4)] + list(LANDMARKS)


# ---------------------------------------------------------------- Unity

def _f(v):
    s = f"{v:.3f}".rstrip("0").rstrip(".")
    return ("0" if s in ("-0", "") else s) + "f"


def write_cs(path):
    out = ["namespace Dustline.Raid", "{",
           "    // Written by tools/blender/kit2/rooms.py, do not edit: the floor plans the walls and the furniture of the models are built from.",
           "    public static partial class HousePlans", "    {", "        static HousePlans()", "        {"]
    for m in models():
        plan = plan_of(m)
        out.append(f'            byModel["{m}"] = new HousePlan(')
        out.append("                new[]")
        out.append("                {")
        for r in plan.rooms:
            x, z = r.door_at
            if r.door[0] == "n" and abs(r.z1 + T - plan.front_z) < 0.02:
                z = plan.front_z
            s = r.spot()
            spot = f", new Vector3({_f(s[1])}, {_f({'n': 180, 's': 0, 'e': 270, 'w': 90}[s[3]])}, {_f(s[2])})" if s else ""
            lock = f", {'true' if r.lock else 'false'}" if r.lock or spot else ""
            out.append(f"                    new HousePlan.Room(RoomKind.{r.kind}, {_f(r.x0)}, {_f(r.z0)}, {_f(r.x1)}, {_f(r.z1)}, {_f(x)}, {_f(z)}, {_f(r.door[2])}, {r.yaw}f{lock}{spot}),")
        out.append("                },")
        solids = list(plan.solids())
        if m.startswith("House_BungalowGarage"):
            # the outer wall between house and garage stands inside the plan, the model builds it with the shell
            solids += [(3.375, -1.875, 0.21, 2.75, 2.4), (3.375, 2.075, 0.21, 2.35, 2.4)]
        nums = ", ".join(", ".join(_f(v) for v in s) for s in solids)
        out.append(f"                new[] {{ {nums} }});")
    out += ["        }", "    }", "}", ""]
    out.insert(0, "using UnityEngine;\n")
    with open(path, "w") as f:
        f.write("\n".join(out))
    print("wrote", path)


if __name__ == "__main__":
    here = os.path.dirname(os.path.abspath(__file__))
    for m in models():
        p = plan_of(m)
        print(m, " ".join(f"{r.kind}[{len(r.pieces)}]{'*' if r.spot() else '-'}" for r in p.rooms))
    write_cs(os.path.join(here, "..", "..", "..", "Assets", "_Project", "Scripts", "Raid", "Maps", "HousePlans.Data.cs"))
