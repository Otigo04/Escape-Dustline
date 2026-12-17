"""Wiederverwendbare Low-Poly-Props (Möbel, Kisten, Fässer, Zaun ...). Benötigt lp.py.
Jede Funktion erzeugt Teile unter dem Elternobjekt `p` (Position relativ zum Elternobjekt)
und gibt das Wurzel-Empty des Props zurück. Namen: Prop_* = hat Kollision in Unity, Deco_* = nur Optik.
"""
import math
import lp
from lp import box, cyl, sphere, wedge, empty, mat

P = {}


def palette():
    P.update(
        wood=mat("Mat_Wood", "#B0804F"), wood_d=mat("Mat_WoodDark", "#6F4B2D"), wood_l=mat("Mat_WoodLight", "#D2A671"),
        plaster=mat("Mat_Plaster", "#DCD0B8"), plaster_d=mat("Mat_PlasterDark", "#B8AC95"),
        brick=mat("Mat_Brick", "#B8674F"), brick_d=mat("Mat_BrickDark", "#8E4B3A"),
        metal=mat("Mat_Metal", "#8A95A3", 0.45, 0.5), metal_d=mat("Mat_MetalDark", "#4B525D", 0.5, 0.4),
        concrete=mat("Mat_Concrete", "#A9A79F"), tile=mat("Mat_Tile", "#8F8B83"), tile_d=mat("Mat_TileDark", "#6F6C66"),
        orange=mat("Mat_Orange", "#E48A3C"), glow=mat("Mat_Glow", "#FFC66B", 0.4), blue=mat("Mat_Blue", "#4F7FB0"),
        red=mat("Mat_Red", "#BE4A40"), green=mat("Mat_Green", "#5B9A5E"), yellow=mat("Mat_Yellow", "#E6BE4A"),
        cloth=mat("Mat_Cloth", "#D8CBB0"), leather=mat("Mat_Leather", "#7B5236"), black=mat("Mat_Black", "#26282D"),
        white=mat("Mat_White", "#EDEAE2"), glass=mat("Mat_Glass", "#9FD4E8", 0.2), rubber=mat("Mat_Rubber", "#303338"),
        gold=mat("Mat_Gold", "#E8B84A", 0.3, 0.6), silver=mat("Mat_Silver", "#C8CFD8", 0.3, 0.6),
        canvas=mat("Mat_Canvas", "#C9B98E"), canvas_r=mat("Mat_CanvasRed", "#B5503F"), canvas_b=mat("Mat_CanvasBlue", "#46698F"),
    )
    return P


def crate(name, p, loc, s=0.8, rot=0, mat_=None):
    r = empty(name, loc, p, (0, 0, rot))
    m = mat_ or P['wood']
    box("Prop_Box", (s, s, s), (0, 0, s / 2), m, 0.03, 2, parent=r)
    for sx in (-1, 1):
        box("Deco_Slat", (0.07 * s / 0.8, s + 0.02, s + 0.02), (sx * (s / 2 - 0.035), 0, s / 2), P['wood_d'], 0.01, 1, parent=r)
    return r


def barrel(name, p, loc, r_=0.38, h=0.9, material=None):
    r = empty(name, loc, p)
    cyl("Prop_Barrel", r_, h, (0, 0, h / 2), material or P['blue'], 16, 0.04, 2, parent=r, r2=r_ * 0.92)
    for z in (0.2, h - 0.2):
        cyl("Deco_Ring", r_ * 1.03, 0.05, (0, 0, z), P['metal_d'], 16, 0.01, 1, parent=r)
    return r


def table(name, p, loc, size=(1.6, 0.8), h=0.85, top=None, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    box("Prop_Top", (size[0], size[1], 0.08), (0, 0, h), top or P['wood_l'], 0.025, 2, parent=r)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box("Deco_Leg", (0.08, 0.08, h), (sx * (size[0] / 2 - 0.1), sy * (size[1] / 2 - 0.1), h / 2), P['wood_d'], 0.015, 1, parent=r)
    return r


def shelf(name, p, loc, w=2.0, d=0.5, h=2.0, shelves=4, rot=0, fill=True):
    r = empty(name, loc, p, (0, 0, rot))
    for sx in (-1, 1):
        box("Prop_Post", (0.08, d, h), (sx * (w / 2 - 0.04), 0, h / 2), P['metal_d'], 0.015, 1, parent=r)
    for i in range(shelves):
        z = 0.15 + i * (h - 0.2) / (shelves - 1)
        box("Deco_Board", (w, d, 0.06), (0, 0, z), P['wood'], 0.015, 1, parent=r)
        if fill and i < shelves - 1:
            cols = [P['red'], P['blue'], P['green'], P['yellow'], P['canvas']]
            x = -w / 2 + 0.25
            k = 0
            while x < w / 2 - 0.3:
                bw = 0.22 + 0.05 * ((k * 7) % 3)
                bh = 0.2 + 0.06 * ((k * 5) % 3)
                box("Deco_Item", (bw, d * 0.7, bh), (x, 0, z + 0.03 + bh / 2), cols[(k + i) % len(cols)], 0.02, 1, parent=r)
                x += bw + 0.08
                k += 1
    return r


def anvil(name, p, loc, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    box("Prop_Stump", (0.55, 0.55, 0.45), (0, 0, 0.225), P['wood_d'], 0.04, 2, parent=r)
    box("Prop_Base", (0.34, 0.26, 0.14), (0, 0, 0.52), P['metal_d'], 0.03, 2, parent=r)
    box("Prop_Top", (0.74, 0.24, 0.16), (0, 0, 0.67), P['metal'], 0.035, 2, parent=r)
    wedge("Deco_Horn", (0.24, 0.20, 0.14), (-0.46, 0, 0.62), P['metal'], 0.01, parent=r, rot=(0, 0, 90))
    return r


def furnace(name, p, loc, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    box("Prop_Body", (1.3, 1.0, 1.1), (0, 0, 0.55), P['brick'], 0.05, 2, parent=r)
    box("Deco_Mouth", (0.7, 0.1, 0.45), (0, 0.5, 0.5), P['black'], 0.03, 2, parent=r)
    box("Deco_Fire", (0.55, 0.06, 0.3), (0, 0.53, 0.42), P['glow'], 0.03, 2, parent=r)
    box("Prop_Hood", (1.0, 0.8, 0.5), (0, -0.05, 1.35), P['brick_d'], 0.05, 2, parent=r)
    cyl("Prop_Chimney", 0.28, 1.7, (0, -0.05, 2.4), P['brick_d'], 12, 0.03, 2, parent=r, r2=0.24)
    return r


def rack(name, p, loc, w=2.0, rot=0, items=('rifle', 'rifle', 'pistol')):
    """Waffenständer an der Wand."""
    r = empty(name, loc, p, (0, 0, rot))
    box("Prop_Board", (w, 0.1, 1.3), (0, 0, 1.3), P['wood_d'], 0.025, 2, parent=r)
    n = len(items)
    for i, it in enumerate(items):
        x = -w / 2 + (i + 0.5) * w / n
        if it == 'rifle':
            box("Deco_Gun", (0.07, 0.07, 1.0), (x, 0.11, 1.3), P['metal_d'], 0.02, 1, parent=r)
            box("Deco_Stock", (0.09, 0.09, 0.32), (x, 0.11, 0.85), P['wood'], 0.02, 1, parent=r)
        else:
            box("Deco_Gun", (0.07, 0.07, 0.45), (x, 0.11, 1.4), P['metal_d'], 0.02, 1, parent=r)
            box("Deco_Grip", (0.08, 0.08, 0.2), (x, 0.11, 1.2), P['wood'], 0.02, 1, parent=r)
    return r


def mannequin(name, p, loc, material=None, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    box("Prop_Stand", (0.5, 0.5, 0.06), (0, 0, 0.03), P['wood_d'], 0.02, 1, parent=r)
    cyl("Prop_Pole", 0.04, 1.2, (0, 0, 0.65), P['wood_d'], 8, 0, 1, parent=r)
    box("Deco_Torso", (0.44, 0.26, 0.55), (0, 0, 1.15), material or P['red'], 0.07, 3, parent=r)
    sphere("Deco_Head", 0.13, (0, 0, 1.63), P['canvas'], 12, parent=r)
    return r


def cloth_roll(name, p, loc, color=None, rot=(0, 90, 0)):
    r = empty(name, loc, p)
    cyl("Deco_Roll", 0.13, 0.7, (0, 0, 0.13), color or P['canvas_r'], 12, 0.01, 1, parent=r, rot=rot)
    return r


def lamp_post(name, p, loc, h=2.6):
    r = empty(name, loc, p)
    cyl("Prop_Pole", 0.06, h, (0, 0, h / 2), P['metal_d'], 8, 0.01, 1, parent=r)
    box("Deco_Arm", (0.5, 0.06, 0.06), (0.22, 0, h), P['metal_d'], 0.01, 1, parent=r)
    box("Deco_Lamp", (0.26, 0.26, 0.2), (0.45, 0, h - 0.12), P['glow'], 0.05, 2, parent=r)
    box("Deco_Base", (0.3, 0.3, 0.12), (0, 0, 0.06), P['metal_d'], 0.02, 1, parent=r)
    return r


def fence(name, p, loc, length=2.0, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    for sx in (-1, 1):
        box("Prop_Post", (0.14, 0.14, 1.0), (sx * (length / 2 - 0.07), 0, 0.5), P['wood_d'], 0.025, 2, parent=r)
    for z in (0.38, 0.78):
        box("Prop_Rail", (length, 0.07, 0.11), (0, 0, z), P['wood'], 0.02, 1, parent=r)
    return r


def desk(name, p, loc, rot=0):
    r = table(name, p, loc, (1.5, 0.75), 0.8, P['wood'], rot)
    box("Deco_Monitor", (0.5, 0.06, 0.34), (0.0, -0.1, 1.07), P['black'], 0.02, 1, parent=r)
    box("Deco_Screen", (0.44, 0.02, 0.28), (0.0, -0.075, 1.07), P['glass'], 0.005, 1, parent=r)
    box("Deco_Stand", (0.1, 0.1, 0.12), (0, -0.1, 0.9), P['black'], 0.01, 1, parent=r)
    return r


def sign(name, p, loc, color, w=2.4, h=0.7, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    box("Deco_Board", (w, 0.12, h), (0, 0, 0), P['wood_d'], 0.03, 2, parent=r)
    box("Deco_Face", (w - 0.18, 0.04, h - 0.18), (0, 0.065, 0), color, 0.02, 1, parent=r)
    return r


def pallet_stack(name, p, loc, n=2, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    for i in range(n):
        box("Prop_Pallet", (1.2, 1.0, 0.14), (0, 0, 0.07 + i * 0.6), P['wood'], 0.02, 1, parent=r)
        box("Prop_Load", (1.0, 0.85, 0.42), (0, 0, 0.35 + i * 0.6), [P['canvas'], P['green'], P['canvas_b']][i % 3], 0.04, 2, parent=r)
    return r


def locker_row(name, p, loc, n=3, rot=0):
    r = empty(name, loc, p, (0, 0, rot))
    for i in range(n):
        x = (i - (n - 1) / 2) * 0.62
        box("Prop_Locker", (0.58, 0.5, 1.8), (x, 0, 0.9), [P['blue'], P['metal']][i % 2], 0.03, 2, parent=r)
        box("Deco_Handle", (0.04, 0.03, 0.18), (x + 0.16, 0.27, 1.0), P['black'], 0.005, 1, parent=r)
    return r
