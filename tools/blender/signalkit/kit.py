"""Shared parts of the Signal Mountain kit (plan: docs/superpowers/specs/2026-12-25-signal-mountain-design.md).

Every helper of the mine kit (which has those of the quarry and the harvest kits) with the colours and material names of this
map. A module starts with `from signalkit.kit import *` and registers its models with @prop(name, (w, h, d), budget).
Unity axes: x right, y up, z; origin on the ground, front -z. The camera looks from (-x, -z), 50 degrees down.
"""
import math
import os
import random
import sys

import make_mine_kit as mk
import lp
import style
from kit2 import bev, industrial_yard as _Y
from harvest import kit as _h
from quarry import kit as _qk, buildings as _qb, rock as _qr, props as _qp

_h.PROPS.clear()
_h.NOTES.clear()
TAU = 2 * math.pi
mk.OUT = os.path.join(mk.ROOT, "Assets", "_Project", "Art", "Models", "Signal")

# high and clear: blue-grey rock, pale grass, light concrete, cream dishes, red and white steel, warning red
C = dict(mk.C, rock="#6F7C8A", rock_d="#4A5563", rock_l="#94A1AC", rock_m="#7F8C99", rock_h="#B4BEC5", ground="#9AA576", stone="#8B959D", stone_d="#626C76", stone_l="#AEB7BC", stone_h="#C9CFD0",
         grass="#A3AE78", grass_d="#7E8C58", grass_l="#C2C78F", heath="#74607C", heath_l="#93799A", flower="#E8C84E", flower_w="#F1EEDF", pine="#4F6E5C", pine_d="#36503F", pine_l="#6E8E70", path="#B7AC92", gravel="#A9A79C",
         concrete="#B9BAB2", concrete_d="#8C8F8B", concrete_l="#D6D6CB", cream="#E9DFC4", cream_d="#C4B795", cream_l="#F7F0DC", red="#C23B2E", red_d="#86271F", red_l="#DE6652", white="#EFEBE0", white_d="#C9C5B8",
         steel="#77828A", steel_d="#4B555D", steel_l="#A5B0B5", iron="#5C6770", iron_d="#363E46", iron_l="#8B979D", rust="#9C5A36", rust_d="#6D3C24", rust_l="#C07C4D", copper="#B5713C", copper_l="#DB9A5C", copper_d="#7D4A25",
         wood="#8A6544", wood_d="#5D432D", wood_l="#B28C60", wood_m="#9C7650", teal="#3F7C7E", teal_d="#29565A", teal_l="#6FA6A3", navy="#33475E", navy_d="#223143", navy_l="#54708C", mustard="#CE9B3A", mustard_d="#946921",
         mustard_l="#E9C26A", cloth_r="#A84A3C", cloth_g="#D3A34B", cloth_b="#4F7390", cloth_w="#E2D9C2", rope="#BFA376", rubber="#33363B", tire="#2B2D31", glass="#7FA9B8", glass_d="#3A5666", glass_l="#B7D6DB", black="#20242A",
         ceramic="#7B3F2C", ceramic_l="#A85D42", paper="#EDE4CB", water="#4E8CA0", water_l="#9FD0D6", tape="#4A3428", tape_l="#6E5040", bark="#6B5646", cloud="#F3F4F2", cloud_d="#D3DBE3")
GLOW = dict(glow_red="#FF4A2E", glow_amber="#FFB24E", glow_white="#FFF3D6", glow_green="#7BE59A", glow_blue="#6FD0FF", lamp="#FFC46B")


def m(key):
    """Material of a colour. The shining ones are called Glow_ until the join has put them into a mesh of their own."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        return lp.mat("Glow_" + key, GLOW[key]) if key in GLOW else lp.mat("Mat_Signal_" + key, C[key])
    finally:
        style.ACTIVE = was


SMALL = mk.SMALL + ("slab", "lattice", "insulator", "bowl", "foot_", "speaker", "wheel", "guy", "spool", "<genexpr>")


def _traced(*a, **k):
    o = mk._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and (not f.f_globals.get("__name__", "").startswith("signalkit.") or f.f_code.co_name in SMALL or f.f_code.co_name == "_traced"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


bev._obj = _traced
for _mod in (_h, _qk, _qb, _qr, _qp, _Y, mk):
    _mod.m = m
_h.C = _qk.C = mk.C = C
mk.GLOW.clear()
mk.GLOW.update(GLOW)

globals().update({k: v for k, v in vars(mk).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced", "SMALL", "main", "picture", "TAU")})
from quarry.rock import tuft, shell  # noqa: E402,F401
from quarry.props import warnsign, pivot, axle, cone, ball, taper, decal  # noqa: E402,F401
from quarry.buildings import STROKES, text, rect  # noqa: E402,F401

RK = "rock_d rock rock_l rock_m"
ST = "steel steel_l steel_d"
CO = "concrete concrete_l concrete_d"


# ================================================================ helpers

def slab(r, at, size, seed, n=6, key=RK, top=.86, tilt=.06, **k):
    """Standing block of the mountain: steeper and flatter on top than a loose rock."""
    return rock(r, at, size, seed, n, key, top=top, tilt=tilt, **k)


def foot_(r, w, h, d, at=(0, 0, 0)):
    """Concrete base with a broken edge."""
    return b(r, (w, h, d), (at[0], at[1] + h / 2, at[2]), CO, bevel=min(.08, h * .3))


def lattice(r, y0, y1, w0, w1, n, legs, braces, keys, at=(0, 0), ring=True):
    """Square lattice tower, narrower to the top. keys: colours of the sections from below."""
    def corner(i, t):
        w = (w0 + (w1 - w0) * t) / 2
        sx, sz = ((-1, -1), (1, -1), (1, 1), (-1, 1))[i % 4]
        return (at[0] + sx * w, y0 + (y1 - y0) * t, at[1] + sz * w)
    for j in range(n):
        t0, t1 = j / n, (j + 1) / n
        key = keys[j % len(keys)]
        k = (1 - .45 * t0) * (.9 if j % 2 else 1)
        for i in range(4):
            s(r, corner(i, t0), corner(i, t1), legs * k, key)
            a, e = (i, i + 1) if (i + j) % 2 else (i + 1, i)
            s(r, corner(a, t0), corner(e, t1), braces * k, key)
            if ring:
                s(r, corner(i, t1), corner(i + 1, t1), braces * k, key)


def insulator(r, at, h, rad=.12, key="ceramic ceramic_l", n=8, count=4, rot=None):
    """Stack of ribbed porcelain plates, standing on at."""
    prof = []
    for i in range(count):
        y = h * i / count
        prof += [(y, rad * .5), (y + h / count * .35, rad), (y + h / count * .7, rad * .5)]
    prof.append((h, rad * .45))
    return rev(r, prof, at, key, n, tone=lambda j, i: 1 if j % 3 == 1 else 0, rot=rot)


def bowl(r, R, depth, key="cream cream_l cream_d", n=16, thick=.1, rows=4):
    """Dish opening upwards, its lowest point at the origin. Panels in two tones inside, darker outside."""
    inn = [(depth * (i / rows) ** 2, max(R * i / rows, .0)) for i in range(rows + 1)]
    out = [(y - thick, q) for y, q in reversed(inn)]
    return rev(r, inn + out, (0, 0, 0), key, n, tone=lambda j, i: (2 if j > rows else 1 if j == rows else (i + j) % 2))


def speaker(r, at, yaw, k=1.0, key="steel_l steel steel_d", pitch=12):
    """Horn loudspeaker, its mouth looks to -z of the turned group."""
    p = grp("set", r, at, rot_y=yaw)
    q = grp("set", p, (0, 0, 0), rot=(-90 - pitch, 0, 0))
    rev(q, [(-.32 * k, 0), (-.32 * k, .13 * k), (-.05 * k, .13 * k), (.0, .08 * k), (.22 * k, .13 * k), (.42 * k, .3 * k), (.46 * k, .34 * k), (.42 * k, .27 * k), (.2 * k, .07 * k), (.2 * k, 0)], (0, 0, 0), key, 10,
        tone=lambda j, i: 2 if j in (0, 7, 8) else 1 if j in (5, 6) else 0)
    return p


def spool(r, at, R, w, yaw=0.0, wire="black", key="wood wood_l wood_d", tilt=None):
    """Cable drum standing on its rims, axle along x of the turned group."""
    p = grp("set", r, at, rot_y=yaw, rot=tilt)
    for e in (-1, 1):
        c(p, R, .09, (e * w / 2, R, 0), key, 12, "x")
        c(p, R * .22, .05, (e * (w / 2 + .06), R, 0), "iron", 8, "x")
        for i in range(3):
            a = math.pi * i / 3 + .2
            bx(p, (.03, R * 1.7, .12), (e * (w / 2 + .05), R, 0), "wood_d", rot=(math.degrees(a), 0, 0))
    c(p, R * .74, w - .1, (0, R, 0), wire, 12, "x")
    for i in range(3):
        c(p, R * .765, w * .1, (w * (i - 1) * .3, R, 0), wire if i % 2 else "rubber", 12, "x")
    return p


__all__ = [k for k in globals() if not k.startswith("_")]
