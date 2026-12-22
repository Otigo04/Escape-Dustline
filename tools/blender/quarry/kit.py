"""Shared parts of the Kestrel Quarry kit (design: docs/superpowers/specs/2026-12-23-kestrel-quarry-design.md, section 5).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the quarry. A module of
the kit (rock.py, machines.py, buildings.py, props.py) starts with `from quarry.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# noon in the pit: pale warm limestone, rust and signal yellow, one impossible turquoise
C = dict(_h.C, stone="#CDBE9F", stone_d="#A5926F", stone_l="#E6DBC2", stone_s="#7F7159", vein="#D9A441", rock="#B3A385", rock_d="#85775D", rock_l="#D6C9AC", gravel="#B9AB90",
         earth="#8A6B4B", earth_d="#64492F", chalk="#F2ECDD", water="#3FB8B2", water_d="#1F7F86", water_l="#8FE0D6", yellow="#E0A526", yellow_d="#A8761A", yellow_l="#F2C75A",
         steel="#6F7A80", steel_d="#474F55", steel_l="#9AA5AB", rust="#9C5230", rust_d="#6D3620", rust_l="#C27A4B", tire="#2A2A2C", rubber="#38383A", red="#B5382C", red_d="#7C231B",
         red_l="#D9604F", blue="#3E6E8E", blue_d="#2A4C64", concrete="#A9A698", concrete_d="#7D7B70", wood="#8C6843", wood_d="#5F4429", wood_l="#B48E60", canvas="#A8996F",
         canvas_d="#7C704E", grass="#A3A05A", grass_d="#77773C", pine="#4F6B45", pine_d="#38502F", glass="#7FA7B2", glass_d="#35505C", leather="#6E4630", leather_d="#4C2F20",
         powder="#C8452F", powder_d="#8E2B1E", fuse="#EDE3C4", white="#EFEAE0", black="#232326", bird="#A9663A", bird_d="#5B3A25", bird_l="#E3CDA4")
GLOW = dict(red="#FF4A2E", green="#6BE58C", amber="#FFB347", white="#FFF3D6", turquoise="#7FFFF0")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white, glow_turquoise."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_Quarry_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("quarry.rock", "quarry.machines", "quarry.buildings", "quarry.props"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
