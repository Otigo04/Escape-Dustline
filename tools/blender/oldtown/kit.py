"""Shared parts of the Old Tungelheim kit (design: docs/superpowers/specs/2026-12-23-old-tungelheim-design.md, section 5).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the old town. A module of
the kit (houses.py, landmarks.py, tunnel.py, props.py, rooms.py) starts with `from oldtown.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# late autumn afternoon after the rain: wet cobbles, coloured plaster, red tiles, brass and verdigris
C = dict(_h.C, cobble="#7C756C", cobble_d="#5F5B57", cobble_l="#978F83", stone="#B5A88F", stone_d="#8C8070", stone_l="#D2C6AC", mustard="#D3A24A", mustard_d="#A67C33",
         salmon="#C97B62", salmon_d="#9C5946", sage="#8FA083", sage_d="#6B7A61", dove="#6F8797", dove_d="#51646F", cream="#E2D2B0", cream_d="#BBAA88", tile="#A5482F",
         tile_d="#7A3222", tile_l="#C26647", timber="#4C3527", timber_d="#32231A", timber_l="#6E4F39", wood="#8C6843", wood_d="#5F4429", wood_l="#B48E60", verdigris="#5E9C86",
         verdigris_d="#3F6F5F", bronze="#8A6A3A", bronze_d="#5E4726", brass="#C9973E", brass_l="#E6C06E", iron="#3D4246", iron_l="#626A70", steel="#7C868C", steel_d="#4C555A",
         rust="#8E4E30", leaf="#C8702E", leaf_d="#94491F", leaf_l="#E0A040", ivy="#5D7345", ivy_d="#42532F", grass="#7E8450", soil="#4F3B2B", red="#A8362E", red_d="#74231E",
         red_l="#D2594B", blue="#3E5F7C", blue_d="#2A4257", green="#4E7358", green_d="#36523E", glass="#86A3A8", glass_d="#33454C", awning_r="#B8483A", awning_w="#EFE4CB",
         cloth="#D8CBB2", cloth_d="#A4967C", leather="#6E4630", velvet="#7D2230", velvet_d="#551420", paper="#E9DFC6", tram="#C9A24A", tram_d="#7C2F28", tunnel="#6D7472",
         tunnel_d="#454B4B", ceramic="#C7D2C4", ceramic_d="#6F8A7B", char="#38322D", white="#EFEAE0", black="#232326")
GLOW = dict(red="#FF4A2E", green="#7FFFC4", amber="#FFB347", white="#FFF3D6", window="#FFC56B", clock="#FFE3A0")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white, glow_window, glow_clock."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_OldTown_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("oldtown.houses", "oldtown.landmarks", "oldtown.tunnel", "oldtown.props", "oldtown.rooms"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
