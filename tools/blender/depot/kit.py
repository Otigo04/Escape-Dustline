"""Shared parts of the Tungelheim Depot kit (design: docs/superpowers/specs/2026-12-22-rail-depot-design.md, section 5).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the Depot. A module of
the kit (trains.py, buildings.py, props.py) starts with `from depot.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# faded splendour: bottle green, burgundy, brass, cream, soot, brick, tile, wet ballast
C = dict(_h.C, bottle="#1F4A3D", bottle_d="#15342B", bottle_l="#356A58", burg="#6B2230", burg_d="#4A1722", burg_l="#8A3A46",
         brass="#B98A3C", brass_d="#85602A", brass_l="#D9B469", cream="#D8CBAA", cream_d="#AFA27F", cream_l="#E8DEC2",
         soot="#2A2B2E", soot_d="#1B1C1F", soot_l="#44464A", brick="#7C4A38", brick_d="#5C3529", brick_l="#99614B",
         tile="#A9B7A8", tile_d="#7F8D80", ballast="#5D5A57", ballast_d="#464341", ballast_l="#75716C",
         armor="#5A5F55", armor_d="#3F433C", armor_l="#747A6C", velvet="#7A2433", velvet_d="#561925", linen="#CFC7B4",
         skin="#C9B79C", coal="#222326", coal_l="#36383C", paper="#CDBF9B", leather="#6E4630", leather_d="#4C2F20")
GLOW = dict(red="#FF3B2E", green="#3BE08A", amber="#FFC46B", white="#FFF1CF")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_Depot_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("depot.trains", "depot.buildings", "depot.props"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
