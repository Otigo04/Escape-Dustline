"""Shared parts of the Checkpoint Zero kit (design: docs/superpowers/specs/2026-12-23-checkpoint-zero-design.md, section 5).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the border. A module of
the kit (wall.py, places.py, queue.py, props.py) starts with `from checkpoint.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# a cold blue morning in the west, spring sun in the east: pale concrete, hazard yellow, petrol blue, poppies, cherry blossom
C = dict(_h.C, concrete="#A9ADA8", concrete_d="#7E8482", concrete_l="#C9CBC3", concrete_w="#8D8F86", asphalt="#50565A", asphalt_d="#3B4145", asphalt_l="#6A7073", line="#E8E4D6",
         hazard="#E3B02E", hazard_d="#B08420", petrol="#2F5D6B", petrol_d="#1F414C", petrol_l="#4F8492", mint="#9DBFAE", mint_d="#6E9484", olive="#6B7048", olive_d="#494E32",
         poppy="#D8392B", poppy_d="#A32A20", grass="#7F9A4E", grass_d="#5B7438", grass_l="#A3B968", straw="#C2B277", soil="#6A5440", soil_d="#4A3A2C", mud="#7A6753", blossom="#F0B9C4",
         blossom_l="#FADDE2", blossom_d="#D98FA0", bark="#4F3A33", white="#F1EEE4", cream="#E9DEC2", sky="#7FB2C6", sky_d="#4F8096", coral="#E0785E", coral_d="#B0543F", roof="#4C6A78",
         roof_d="#364E59", wood="#9A7148", wood_d="#6B4B2E", wood_l="#C39A67", steel="#7F8B91", steel_d="#4D575C", steel_l="#AEB8BC", iron="#3A4044", rust="#96522F", rust_d="#6C3920",
         brass="#C9973E", glass="#8FB3B8", glass_d="#32464E", rubber="#2A2B2D", canvas="#C9BE9C", canvas_d="#968B6B", tent_o="#DB8A3A", tent_b="#4B7FA0", tent_g="#6F8F5B",
         tent_r="#B9483F", car_r="#A8413A", car_b="#4A6F92", car_w="#DAD7CB", car_y="#D7A840", car_g="#5F8065", car_t="#9A7B5C", car_k="#45484C", leather="#774A2F", leather_d="#50301F",
         cloth_r="#B4524A", cloth_b="#50718F", cloth_w="#E5DDC9", paper="#EFE5CC", red="#B7352C", red_d="#7F231D", blue="#35587A", blue_d="#233C55", green="#4E7A58", char="#35312E", black="#222326")
GLOW = dict(red="#FF4A2E", green="#6FF0A8", amber="#FFB347", white="#FFF3D6", window="#FFC977", beam="#EAF6FF", scan="#5FE0FF")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white, glow_window, glow_beam, glow_scan."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_Checkpoint_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("checkpoint.wall", "checkpoint.places", "checkpoint.queue", "checkpoint.props"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
