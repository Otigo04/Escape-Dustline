"""Shared parts of the Blackpine Forest kit (design: docs/superpowers/specs/2026-12-22-blackpine-forest-design.md, section 5).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the forest. A module of
the kit (nature.py, buildings.py, props.py) starts with `from forest.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# blue hour in the snow: cold blues, near black pines, warm wood and lamp light
C = dict(_h.C, snow="#DDE6EC", snow_d="#B4C5D3", snow_l="#F1F5F6", snow_s="#8FA6BA", ice="#8DB6C6", ice_d="#5E8DA3", ice_l="#C2DDE3", deep="#1F3E50",
         pine="#25443F", pine_d="#1A322F", pine_l="#3A5F55", bark="#4A3A30", bark_d="#33281F", bark_l="#6B5646", birch="#C9C4B8", rock="#6A7178", rock_d="#4C5359", rock_l="#8B939A",
         log="#6E4A30", log_d="#4C3221", log_l="#94673F", plank="#8A6747", plank_d="#644A33", red="#9E3730", red_d="#6D2622", red_l="#C2524A", cream="#DCCFB2", cream_d="#AD9F82",
         gold="#C2913F", gold_d="#8A642A", gold_l="#E3BD6C", blue="#3E5F82", blue_d="#2A425D", blue_l="#6D8FB0", fur="#6F665E", fur_d="#47413C", fur_l="#9A9187", fur_w="#D9D8D3",
         leather="#6E4630", leather_d="#4C2F20", iron="#3A3E42", iron_l="#666C71", bone="#D8D0BA", moss="#4E5F3E", berry="#B02E36", canvas="#8C8467", canvas_d="#676149", blaze="#D8692B")
GLOW = dict(red="#FF4A36", green="#58E59A", amber="#FFB65A", white="#FFF1CF", ice="#9FE8FF", violet="#B79BFF")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white, glow_ice, glow_violet."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_Forest_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("forest.nature", "forest.buildings", "forest.props"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
