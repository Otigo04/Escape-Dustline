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
WALK = 0.66         # half the width that has to stay free: agent 0.5, and the bake on 17 cm voxels loses the rest in a turned house
ROOMY = 0.74        # the same where one stands before a container: a strip of 1.4 m still vanished from the NavMesh
STEP = 0.1          # grid of the way check
LEAF = 1.35         # the front door's leaves swing this far in

# what stands in the rooms: width along the wall, depth, height, blocks the way
PIECES = {
    "Sofa": (2.0, 0.85, 0.8, True), "Armchair": (0.85, 0.85, 0.8, True), "Tv": (1.3, 0.45, 1.1, True),
    "Bookshelf": (1.2, 0.35, 1.75, True), "Dining": (1.4, 1.4, 0.75, True), "Fireplace": (1.25, 0.6, 1.2, True),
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
    "Safe": (0.8, 0.75, 1.0, True), "Piano": (1.5, 1.15, 1.25, True), "Trolleys": (1.9, 0.6, 1.0, True),
    "Mats": (1.7, 0.9, 0.65, True), "VaultBox": (1.4, 0.6, 1.1, True), "BallRack": (1.4, 0.5, 1.2, True),
    # these stand free in the room (FREE)
    "DiningBig": (2.2, 1.9, 0.76, True), "CoffeeTable": (1.0, 0.6, 0.42, True), "Island": (1.6, 0.75, 0.92, True),
    "Freezer": (2.2, 0.95, 0.9, True), "Pallet": (1.2, 0.9, 0.95, True),
    # a container of the map goes here (ContainerSpot), nothing is built
    "Spot": (1.3, 1.16, 0.7, True),
    # the same for the long weapon case
    "SpotWide": (1.76, 1.16, 0.7, True),
}

# in the middle of a room rather than along its walls
FREE = ("DiningBig", "CoffeeTable", "Island", "Freezer", "Pallet")
# no more than this part of a room is filled, the rest is for walking and fighting
FULL = 0.42

# what a room gets after everything else, in the order it is set. New things belong here and not into FURNITURE: what stands
# there already keeps its place, and with it the containers of the layouts.
MORE = {
    "Hall": "Dresser Bookshelf Bench Plant",
    "Living": "CoffeeTable Sofa Cupboard Plant",
    "LivingWide": "Sofa CoffeeTable DiningBig Fireplace Piano Cupboard Plant",
    "LivingFire": "CoffeeTable Sofa Tv Cupboard Plant",
    "Kitchen": "DiningBig Island Cupboard Shelf Sacks Plant",
    "KitchenSmall": "Cupboard ShelfS Plant",
    "LivingKitchen": "CoffeeTable Bookshelf Cupboard Plant",
    "Bedroom": "Nightstand Armchair Bookshelf Desk Plant",
    "BedroomSmall": "Dresser Bookshelf Plant",
    "Bathroom": "Washer ShelfS Plant",
    "Shower": "ShelfS",
    "Storeroom": "Shelf Barrel Crates Sacks ShelfS Crates",
    "Stock": "Shelf Crates",
    "Pantry": "Crates Sacks",
    "Office": "Cupboard Files Armchair Table Shelf",
    "OfficeWide": "Bookshelf Armchair Cupboard",
    "Garage": "ShelfS Tyres Crates Sacks Barrel",
    "Lockers": "Lockers Bench",
    "Washroom": "Toilet Toilet Sink Sink ShelfS Washer",
    "Bakehouse": "Shelf ShelfS Crates",
    "Cold": "Cooler Pallet Crates Pallet",
    "Stores": "Shelf Shelf Pallet Shelf Crates Pallet Barrel Sacks",
    "Class": "Bookshelf Cupboard Files Plant",
    "SalesRoom": "ShelfS Pallet",
    "Market": "Plant",
    "Gym": "Mats VaultBox BallRack Bench Mats Bench",
    "Bar": "Dining Dining Cupboard Bench Plant",
}

# what a room gets, in the order it is set; a piece that finds no place is left out. The ones before "|" have to fit.
FURNITURE = {
    # beside a stair there is no place for a container as well
    "LivingStair": "Sofa Tv | Bookshelf Armchair Table Plant",
    "BathTub": "Toilet Sink Tub | Washer Bin Plant",
    "Landing": "| Dresser Plant",
    "BedroomWide": "Bed Wardrobe Spot | Nightstand Nightstand Dresser Armchair Bookshelf Plant",
    "Study": "Desk Bookshelf Spot | Files Armchair Plant",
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
    "Market": "Spot",
    "Washroom": "Toilet Sink | Bin",
    "Stores": "Shelf Spot | Crates Barrel ShelfS Sacks",
    "Class": "Spot",
    "Gym": "Spot",
    "Bar": "Dining Dining Spot | Table Barrel",
    # furnished by the building itself, only a place for a container
    "Plain": "Spot",
}
# the RoomKind of Unity for a furnishing that is not one itself
KIND = {
    "Stock": "Storeroom", "LivingWide": "Living", "OfficeWide": "Office",

    "LivingFire": "Living", "KitchenSmall": "Kitchen", "LivingKitchen": "Living", "BedroomSmall": "Bedroom", "Shower": "Bathroom", "Toilet": "Bathroom",
    "Landing": "Hall", "LivingStair": "Living", "BathTub": "Bathroom", "BedroomWide": "Bedroom", "Study": "Office", "Washroom": "Bathroom", "Stores": "Storeroom", "Class": "Classroom", "Market": "SalesRoom",
    "Pantry": "Storeroom", "Lockers": "Storeroom", "Bakehouse": "Workshop", "Cold": "Storeroom", "Plain": "Hall",
}


class Room:
    """Rectangle x0..x1, z0..z1. door = (side, position along that side, width): the opening it is entered by, side n is
    towards +z (the front), e is +x. fixed = solid things the building puts there itself: (x, z, size x, size z, height).
    preset = pieces set by hand (name, x, z, the side their back is to); then only MORE of the style is added to them."""

    def __init__(self, style, x0, z0, x1, z1, door, lock=False, kind=None, fixed=(), preset=()):
        self.style, self.kind = style, kind or KIND.get(style, style)
        self.x0, self.z0, self.x1, self.z1 = x0, z0, x1, z1
        self.door, self.lock, self.fixed, self.preset = door, lock, list(fixed), list(preset)
        self.by_stair = False   # entered by the stair, not through a wall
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
    (x, z, width, axis of the wall), stair = (x, z of the foot, z of the head, width) of a flight along z to upper, the
    plan of the storey above. A plan with a stair is not mirrored."""

    def __init__(self, rooms, walls, fronts, front_z, blocks=(), extra=(), stair=None, upper=None):
        self.rooms, self.walls, self.fronts, self.front_z = rooms, walls, fronts, front_z
        self.blocks, self.extra = list(blocks), list(extra)
        self.stair, self.upper = stair, upper
        # where the stair ends on this storey: the free floor before it as x, z, width, depth
        self.landing = self.head = None
        if stair:
            x, foot, head, w = stair
            self.landing = (x, foot + 0.7, w, 1.4)
            upper.landing = (x, head - 0.7, w, 1.4)
            upper.head = (x, head, w)

    def mirrored(self):
        flip = {"n": "n", "s": "s", "e": "w", "w": "e"}
        rooms = []
        for r in self.rooms:
            side, at, w = r.door
            door = (flip[side], -at if side in "ns" else at, w)
            rooms.append(Room(r.style, -r.x1, r.z0, -r.x0, r.z1, door, r.lock, r.kind, [(-x, z, sx, sz, h) for x, z, sx, sz, h in r.fixed],
                              [(n, -x, z, flip[b]) for n, x, z, b in r.preset]))
        walls = [("x", at, -b, -a) if axis == "x" else ("z", -at, a, b) for axis, at, a, b in self.walls]
        return Plan(rooms, walls, [(-x, w) for x, w in self.fronts], self.front_z, [(-x, z, sx, sz) for x, z, sx, sz in self.blocks],
                    [(-x, z, w, axis) for x, z, w, axis in self.extra])

    def openings(self):
        """Every opening in an inner wall: (x, z, width, axis of the wall)."""
        out = list(self.extra)
        for r in self.rooms:
            x, z = r.door_at
            if r.by_stair:
                continue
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
    if plan.landing:
        x, z, w, d = plan.landing
        if room.x0 < x < room.x1 and room.z0 < z < room.z1:
            out.append(((x, z, w, d), (x, z)))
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
    d = PIECES[name][1] / 2 + WALK + (0.01 if name.startswith("Spot") else 0.06)
    return {"n": (x, z - d), "s": (x, z + d), "e": (x - d, z), "w": (x + d, z)}[back]


def _roomy(room, rects, p):
    """Room to stand at p, before a container (its own place does not count, no container fills it)."""
    x, z = p
    return room.x0 + ROOMY <= x <= room.x1 - ROOMY and room.z0 + ROOMY <= z <= room.z1 - ROOMY and all(
        math.hypot(max(abs(x - rx) - sx / 2, 0), max(abs(z - rz) - sz / 2, 0)) >= ROOMY for rx, rz, sx, sz in rects)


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


def _free_places(room, name, rects, keep, rng):
    """Places off the walls: the coffee table before the sofa, everything else around the middle of the room."""
    out = []
    cx, cz = (room.x0 + room.x1) / 2, (room.z0 + room.z1) / 2
    sofa = next((p for p in room.pieces if p[0] == "Sofa"), None)
    if name == "CoffeeTable" and not sofa:
        return out
    for back in "nw":
        if name == "CoffeeTable" and (back == "n") != (sofa[3] in "ns"):
            continue
        sx, sz = footprint(name, back)
        for i in range(int((room.x1 - room.x0 - sx) / 0.2) + 1):
            for k in range(int((room.z1 - room.z0 - sz) / 0.2) + 1):
                x, z = room.x0 + sx / 2 + i * 0.2, room.z0 + sz / 2 + k * 0.2
                # a hand's breadth from the wall looks like a mistake
                if min(x - sx / 2 - room.x0, room.x1 - x - sx / 2, z - sz / 2 - room.z0, room.z1 - z - sz / 2) < 0.35:
                    continue
                me = (x, z, sx, sz)
                if any(_overlap(me, q) for q in keep) or any(_overlap(me, r, 0.3) for r in rects):
                    continue
                if name == "CoffeeTable":
                    fx, fz = {"n": (0, -1), "s": (0, 1), "e": (-1, 0), "w": (1, 0)}[sofa[3]]
                    score = math.hypot(x - sofa[1] - fx * 1.1, z - sofa[2] - fz * 1.1)
                    if score > 0.7:
                        continue
                else:
                    score = math.hypot(x - cx, z - cz) + rng.random() * 0.3
                out.append((score, x, z, back))
    return out


def furnish(plan, room, rng, eased=0):
    """eased: 1 = the container gets its place first, 2 = and the last needed piece may be left out, 3 = only the container is needed."""
    text = FURNITURE[room.style]
    must, _, more = text.partition("|")
    if room.preset:
        must = more = ""
    must = must.split()
    if eased:
        must.sort(key=lambda n: not n.startswith("Spot"))
    if eased > 1:
        kept = 1 if eased > 2 else max(len(must) - 1, 1)
        must, more = must[:kept], " ".join(must[kept:]) + " " + more
    names = [(n, True, False) for n in must] + [(n, False, False) for n in more.split()] + [(n, False, True) for n in MORE.get(room.style, "").split()]
    doors = _doorways(plan, room)
    keep = [k for k, _ in doors]
    points = [p for _, p in doors]
    rects = [(x, z, sx, sz) for x, z, sx, sz, _ in room.fixed]
    fronts = []             # before the containers: (point, rectangle of the container)
    rects += [b for b in plan.blocks if _overlap(b, ((room.x0 + room.x1) / 2, (room.z0 + room.z1) / 2, room.x1 - room.x0, room.z1 - room.z0))]
    for name, x, z, back in room.preset:
        room.pieces.append((name, x, z, back))
        rects.append((x, z) + footprint(name, back))
        if name in ("Spot", "SpotWide", "Toilet", "Sink"):
            points.append(_front_of(name, x, z, back))
        if name.startswith("Spot"):
            fronts.append((points[-1], rects[-1]))
        if room.x0 > x - rects[-1][2] / 2 + 0.01 or room.x1 < x + rects[-1][2] / 2 - 0.01 or room.z0 > z - rects[-1][3] / 2 + 0.01 or room.z1 < z + rects[-1][3] / 2 - 0.01:
            raise RuntimeError(f"{name} stands in a wall of {room.style}")
    if room.preset and not (_connected(room, rects, points) and all(_roomy(room, [r for r in rects if r != own], p) for p, own in fronts)):
        raise RuntimeError(f"the pieces set by hand block {room.style}")
    gap = 0.03
    whole = (room.x1 - room.x0) * (room.z1 - room.z0)
    for name, needed, late in names:
        w, d = PIECES[name][:2]
        if late and sum(r[2] * r[3] for r in rects) + w * d > whole * FULL:
            continue
        found = _free_places(room, name, rects, keep, rng) if name in FREE else []
        for back in "" if name in FREE else "nsew":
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
                # some layouts put a long case onto a common place, a little to the side (the weapon case of the guard post
                # lies in such a living room)
                if (late or not needed and room.style == "LivingFire") and any(p[0] == "Spot" and _overlap(me, p[1:3] + footprint("SpotWide", p[3]), 0.3) for p in room.pieces):
                    continue
                # into a corner or next to another piece rather than in the middle of a wall; tall pieces at the back
                corner = min(a - lo, hi - a)
                beside = min((math.hypot(x - r[0], z - r[1]) for r in rects), default=3.0)
                score = min(corner, 1.5) + 0.25 * min(beside, 3.0) + rng.random() * 0.8
                if name in ("Nightstand",):
                    score = beside + (0 if any(p[0].startswith("Bed") and p[3] == back for p in room.pieces) else 3)
                if name == "Sofa" and any(p[0] == "Sofa" for p in room.pieces):
                    # a corner of two sofas
                    first = next(p for p in room.pieces if p[0] == "Sofa")
                    score = math.hypot(x - first[1], z - first[2]) + (2.0 if back == first[3] else 0.0)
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
            me = (x, z, sx, sz)
            stand = fronts + ([(use[0], me)] if name.startswith("Spot") else [])
            if not all(_roomy(room, [r for r in rects + [me] if r != own], p) for p, own in stand):
                continue
            if _connected(room, rects + [me], points + use):
                fronts = stand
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


STAIR_W = 1.6       # between the wall and the railing, wide enough for the NavMesh
STOREY = 4.0        # World/Storeys.Height


def two_storey():
    # a townhouse one can go up in: the flight climbs along the right wall from beside the front door to a landing at the
    # back. Living room, kitchen, toilet and a store below; bedroom, study and bathroom above
    foot, head, x = 2.85, -2.65, 2.45
    upper = Plan([
        Room("Landing", 0.0, -4.25, 3.25, 1.2, ("n", x, STAIR_W), fixed=[(2.39, (head + 1.2) / 2, 1.72, 1.2 - head, 1.0)]),
        Room("BedroomWide", -3.25, 1.32, 3.25, 4.25, ("s", 0.77, DOOR)),
        Room("Study", -3.25, -1.9, -0.12, 1.2, ("e", -0.3, DOOR)),
        Room("BathTub", -3.25, -4.25, -0.12, -2.02, ("e", -3.2, DOOR)),
    ], _w(("x", 1.26, -3.25, 3.25), ("z", -0.06, -4.25, 1.26), ("x", -1.96, -3.25, -0.06)), [], 4.5)
    upper.rooms[0].by_stair = True
    return Plan([
        Room("LivingStair", -3.25, 0.72, 3.25, 4.25, ("n", -0.9, 1.8), fixed=[(2.39, (foot + 0.72) / 2, 1.72, foot - 0.72, 2.4)]),
        Room("KitchenSmall", -3.25, -4.25, -0.45, 0.6, ("n", -1.95, DOOR)),
        Room("Toilet", -0.33, -1.64, 1.53, 0.6, ("n", 0.6, DOOR)),
        Room("Storeroom", -0.33, -4.25, 3.25, -1.76, ("w", -3.1, DOOR), lock=True, fixed=[(2.39, (head - 1.76) / 2, 1.72, -1.76 - head, 2.4)]),
    ], _w(("x", 0.66, -3.25, 1.53), ("z", -0.39, -4.25, 0.66), ("x", -1.7, -0.39, 1.53)), [(-0.9, 1.8)], 4.5, stair=(x, foot, head, STAIR_W), upper=upper)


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
        Room("SalesRoom", -3.75, -0.7, 3.75, 4.25, ("n", 0.0, 1.8), fixed=[(-2.35, 1.06, 2.2, 0.7, 1.05)]),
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
    living, bedroom = plan.rooms[0], plan.rooms[2]
    living.style = "LivingWide"
    living.preset = [("SpotWide", -3.64, 1.131, "w"), ("Sofa", -3.2, 3.295, "n"), ("CoffeeTable", -2.9, 2.35, "n"), ("Fireplace", -3.605, -0.07, "s"), ("Dining", -0.93, 1.68, "n")]
    bedroom.style = "Bedroom"
    bedroom.preset = [("Spot", -3.64, -1.27, "w"), ("Bed", -1.955, -2.97, "e"), ("Wardrobe", -3.92, -2.914, "w"), ("Nightstand", -1.13, -1.97, "e")]
    return plan


def villa_large():
    # the Captain's villa: a wide hall, his desk and safe behind it (quest places), the wings left and right
    return Plan([
        Room("Hall", -2.2, 0.1, 2.2, 4.75, ("n", 0.0, 2.0)),
        Room("LivingFire", -6.75, -0.4, -2.32, 4.75, ("e", 1.6, DOOR),
             preset=[("Spot", -6.14, 0.583, "w"), ("Sofa", -3.35, 4.295, "n"), ("CoffeeTable", -3.6, 3.2, "n"), ("Fireplace", -5.92, 4.42, "n"),
                     ("Piano", -6.145, 2.75, "w"), ("Bookshelf", -2.525, 0.23, "e"), ("Armchair", -2.775, 2.95, "e"), ("Plant", -3.027, -0.145, "s")]),
        Room("Kitchen", 2.32, -0.4, 6.75, 4.75, ("w", 1.6, DOOR),
             preset=[("Spot", 6.14, 0.37, "e"), ("Kitchen", 2.675, 3.52, "w"), ("Fridge", 6.38, 4.37, "e"), ("DiningBig", 4.85, 2.25, "n"), ("Cupboard", 3.769, 4.51, "n")]),
        Room("OfficeWide", -2.2, -4.75, 2.2, -0.02, ("n", 0.0, DOOR)),
        Room("Bedroom", -6.75, -4.75, -2.32, -0.52, ("n", -4.2, DOOR)),
        Room("Bathroom", 2.32, -2.44, 6.75, -0.52, ("n", 3.4, DOOR)),
        Room("Storeroom", 2.32, -4.75, 6.75, -2.56, ("w", -3.7, DOOR), lock=True),
    ], _w(("z", -2.26, -4.75, 4.75), ("z", 2.26, -4.75, 4.75), ("x", 0.04, -2.26, 2.26), ("x", -0.46, -6.75, -2.26), ("x", -0.46, 2.26, 6.75),
          ("x", -2.5, 2.26, 6.75)), [(0.0, 2.0)], 5.0)


def supermarket():
    # four rows of shelves on either side of the way in, a till before every second aisle
    shelves = [(s * x, 1.3, 0.9, 4.5, 1.8) for s in (-1, 1) for x in (4.3, 6.6, 8.9, 11.2)]
    tills = [(s * x, 5.55, 0.9, 1.9, 0.9) for s in (-1, 1) for x in (4.3, 6.6, 8.9)]
    goods = [("Spot", -12.95, -2.29, "s")] + [("Cooler", -13.37, z, "w") for z in (1.3, 2.75, 4.2)] + [("Cooler", 13.37, z, "e") for z in (-2.1, -0.65, 0.8, 2.25, 3.7)]
    goods += [("Freezer", x, z, "w") for x in (-1.35, 1.35) for z in (0.1, 2.35)] + [("Shelf", x, -2.645, "s") for x in (-10.4, -4.6, 4.5, 9.6, 11.4)]
    goods += [("Trolleys", 11.75, 6.42, "n"), ("Trolleys", -11.75, 6.42, "n"), ("Trolleys", -11.75, 5.4, "n"), ("Pallet", -2.7, 4.3, "n"), ("Pallet", 2.7, 4.3, "n")]
    return Plan([
        Room("Market", -13.75, -2.9, 13.75, 6.75, ("n", 0.0, 4.0), fixed=shelves + tills, preset=goods),
        Room("Stores", -13.75, -6.75, -4.6, -3.02, ("n", -7.0, 1.6)),
        Room("Office", -4.48, -6.75, 0.2, -3.02, ("n", -2.2, DOOR)),
        Room("Toilet", 0.32, -6.75, 3.4, -3.02, ("n", 1.8, DOOR)),
        Room("Cold", 3.52, -6.75, 13.75, -3.02, ("n", 7.0, 1.6)),
    ], _w(("x", -2.96, -13.75, 13.75), ("z", -4.54, -6.75, -2.96), ("z", 0.26, -6.75, -2.96), ("z", 3.46, -6.75, -2.96)), [(0.0, 4.0)], 7.0)


def school():
    def desks(s):
        # three rows of three, each desk with its chair behind it; none before the door to the room at the back
        return [(s * x, z, 1.1, 1.0, 0.75) for x in (4.72, 6.14, 7.56) for z in (-1.12, 1.3, 3.72) if x > 5 or z > 0] + [(s * 10.2, 1.0, 0.8, 1.6, 0.8)]
    return Plan([
        Room("Hall", -2.6, -0.4, 2.6, 4.25, ("n", 0.0, 4.0),
             preset=[("Lockers", -2.375, 3.25, "w"), ("Lockers", 2.375, 3.25, "e"), ("Bench", 1.77, -0.17, "s"), ("Bookshelf", -1.7, -0.2, "s")]),
        Room("Class", -10.75, -1.64, -2.72, 4.25, ("e", 1.2, 1.6), fixed=desks(-1), preset=[("Spot", -10.14, 3.419, "w")]),
        Room("Class", 2.72, -1.64, 10.75, 4.25, ("w", 1.2, 1.6), fixed=desks(1), preset=[("Spot", 10.14, -0.88, "e")]),
        Room("Washroom", -2.6, -4.25, 2.6, -0.52, ("n", 0.0, DOOR)),
        Room("Office", -10.75, -4.25, -2.72, -1.76, ("n", -4.2, DOOR), lock=True),
        Room("Stores", 2.72, -4.25, 10.75, -1.76, ("n", 4.2, DOOR)),
    ], _w(("z", -2.66, -4.25, 4.25), ("z", 2.66, -4.25, 4.25), ("x", -0.46, -2.66, 2.66), ("x", -1.7, -10.75, -2.66), ("x", -1.7, 2.66, 10.75)),
        [(0.0, 4.0)], 4.5)


def gym():
    return Plan([
        Room("Gym", -6.75, -4.25, 3.2, 4.25, ("n", 0.0, 4.0), fixed=[(-3.9, 3.9, 3.0, 0.4, 0.45), (-6.0, -0.6, 1.5, 5.0, 1.05)], preset=[("Spot", 2.59, 3.5, "e")]),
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
ONE = {"Townhouse": townhouse, "TwoStorey": two_storey, "Terrace": terrace, "Shop": shop, "Farmhouse": farmhouse, "BungalowGarage": bungalow_garage}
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
            plan = plan.mirrored() if p % 2 and kind not in ("BungalowGarage", "TwoStorey") else plan
    elif model in LANDMARKS:
        plan = LANDMARKS[model]()
    if plan is not None:
        seed = zlib.crc32(model.encode())
        both = [(plan, r) for r in plan.rooms] + ([(plan.upper, r) for r in plan.upper.rooms] if plan.upper else [])
        for i, (part, r) in enumerate(both):
            error = None
            # the order decides what fits: a few tries, the first that sets everything needed
            for attempt in range(1 if r.preset else 160):
                r.pieces = []
                try:
                    furnish(part, r, random.Random(seed + i * 101 + attempt * 7919), attempt // 40)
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


def rooms_of(out, plan, end):
    out.append("                new[]")
    out.append("                {")
    for r in plan.rooms:
        x, z = plan.head[:2] if r.by_stair else r.door_at
        if r.door[0] == "n" and abs(r.z1 + T - plan.front_z) < 0.02:
            z = plan.front_z
        s = r.spot()
        spot = f", new Vector3({_f(s[1])}, {_f({'n': 180, 's': 0, 'e': 270, 'w': 90}[s[3]])}, {_f(s[2])})" if s else ""
        lock = f", {'true' if r.lock else 'false'}" if r.lock or spot else ""
        out.append(f"                    new HousePlan.Room(RoomKind.{r.kind}, {_f(r.x0)}, {_f(r.z0)}, {_f(r.x1)}, {_f(r.z1)}, {_f(x)}, {_f(z)}, {_f(r.door[2])}, {r.yaw}f{lock}{spot}),")
    out.append("                }" + end)


def solids_of(out, m, plan, end):
    solids = list(plan.solids())
    if m.startswith("House_BungalowGarage"):
        # the outer wall between house and garage stands inside the plan, the model builds it with the shell
        solids += [(3.375, -1.875, 0.21, 2.75, 2.4), (3.375, 2.075, 0.21, 2.35, 2.4)]
    nums = ", ".join(", ".join(_f(v) for v in s) for s in solids)
    out.append(f"                new[] {{ {nums} }}{end}")


def write_cs(path):
    out = ["namespace Dustline.Raid", "{",
           "    // Written by tools/blender/kit2/rooms.py, do not edit: the floor plans the walls and the furniture of the models are built from.",
           "    public static partial class HousePlans", "    {", "        static HousePlans()", "        {"]
    for m in models():
        plan = plan_of(m)
        out.append(f'            byModel["{m}"] = new HousePlan(')
        rooms_of(out, plan, ",")
        solids_of(out, m, plan, "," if plan.upper else ");")
        if plan.upper:
            out.append(f"                new HousePlan.Flight({', '.join(_f(v) for v in plan.stair)}),")
            rooms_of(out, plan.upper, ",")
            solids_of(out, m, plan.upper, ");")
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
