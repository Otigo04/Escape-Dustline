"""Shared parts of the Rust Harbor kit (design: docs/superpowers/specs/2026-12-23-rust-harbor-design.md, section 6).

Everything of harvest/kit.py (part helpers, joins, checks) with the colours and material names of the harbor. A module of
the kit (ship.py, town.py, wild.py, props.py) starts with `from harbor.kit import *` and registers its models with
@prop(name, (w, h, d), budget). This file belongs to the main session: do not edit it, report missing colours.
"""
import sys

from harvest import kit as _h
from kit2 import bev, industrial_yard as _Y
import lp
import style

_h.PROPS.clear()
_h.NOTES.clear()
# salt, rust and neon, and a jungle that does not belong here: rust red hulls, teal water, weathered paint, hot pink signs, wet green
C = dict(_h.C, concrete="#A9ADA8", concrete_d="#7E8482", concrete_l="#C9CBC3", concrete_w="#8D8F86", asphalt="#50565A", asphalt_d="#3B4145", asphalt_l="#6A7073", line="#E8E4D6",
         hazard="#E3B02E", hazard_d="#B08420", petrol="#2F5D6B", petrol_d="#1F414C", petrol_l="#4F8492", mint="#9DBFAE", mint_d="#6E9484", olive="#6B7048", olive_d="#494E32",
         poppy="#D8392B", poppy_d="#A32A20", grass="#7F9A4E", grass_d="#5B7438", grass_l="#A3B968", straw="#C2B277", soil="#6A5440", soil_d="#4A3A2C", mud="#7A6753", blossom="#F0B9C4",
         blossom_l="#FADDE2", blossom_d="#D98FA0", bark="#4F3A33", white="#F1EEE4", cream="#E9DEC2", sky="#7FB2C6", sky_d="#4F8096", coral="#E0785E", coral_d="#B0543F", roof="#4C6A78",
         roof_d="#364E59", wood="#9A7148", wood_d="#6B4B2E", wood_l="#C39A67", steel="#7F8B91", steel_d="#4D575C", steel_l="#AEB8BC", iron="#3A4044", rust="#96522F", rust_d="#6C3920",
         brass="#C9973E", glass="#8FB3B8", glass_d="#32464E", rubber="#2A2B2D", canvas="#C9BE9C", canvas_d="#968B6B", tent_o="#DB8A3A", tent_b="#4B7FA0", tent_g="#6F8F5B",
         tent_r="#B9483F", car_r="#A8413A", car_b="#4A6F92", car_w="#DAD7CB", car_y="#D7A840", car_g="#5F8065", car_t="#9A7B5C", car_k="#45484C", leather="#774A2F", leather_d="#50301F",
         cloth_r="#B4524A", cloth_b="#50718F", cloth_w="#E5DDC9", paper="#EFE5CC", red="#B7352C", red_d="#7F231D", blue="#35587A", blue_d="#233C55", green="#4E7A58", char="#35312E", black="#222326",
         hull="#A5452F", hull_d="#74301F", hull_w="#D9D3C2", hull_k="#33383B", deck="#8C6A4A", deck_d="#64492F", teal="#2E8C8A", teal_d="#1E5F60", teal_l="#63B7AE", algae="#5D7A4A", algae_d="#41573A",
         sand="#D8C08C", sand_d="#B59A68", wetsand="#9A8259", rope="#C2A06A", rope_d="#8E7145", buoy="#E2622F", buoy_w="#EFE8D8", ice="#CFE6EA", fish="#9FB6BF", fish_d="#5F7A86", salmon="#E39178",
         pink="#D9518A", pink_d="#97305E", violet="#6B5494", violet_d="#46366A", banana="#F0C93C", banana_d="#B98F22", leaf="#4C8C3C", leaf_d="#2C5E2E", leaf_l="#8CBF4A", moss="#6C8B3A",
         vine="#4F6B2C", trunk="#6E5334", trunk_d="#4A3622", coconut="#6A452B", orchid="#C765B5", hibiscus="#E5463C", macaw_b="#2F74B8", macaw_y="#F2B233", bone="#E4DBC3",
         box_r="#B24A35", box_b="#3C6C94", box_g="#5D8757", box_y="#D9A53C", box_t="#4AA09A", box_w="#CFCABB")
GLOW = dict(red="#FF4A2E", green="#6FF0A8", amber="#FFB347", white="#FFF3D6", window="#FFC977", beam="#EAF6FF", scan="#5FE0FF", pink="#FF5AA8", teal="#4DF0DC", violet="#B58CFF", jelly="#7FD8FF", spore="#C8FF6A")


def m(key):
    """Material of a palette colour, or of a glowing one: glow_red, glow_green, glow_amber, glow_white, glow_window, glow_beam, glow_scan,
    glow_pink, glow_teal, glow_violet, glow_jelly, glow_spore."""
    was, style.ACTIVE = style.ACTIVE, False
    try:
        if key.startswith("glow_"):
            return lp.mat("Glow_" + key[5:].capitalize(), GLOW[key[5:]])
        return lp.mat("Mat_Harbor_" + key, C[key])
    finally:
        style.ACTIVE = was


def _traced(*a, **k):
    o = _h._make(*a, **k)
    f = sys._getframe(1)
    while f is not None and f.f_globals.get("__name__", "") not in ("harbor.ship", "harbor.town", "harbor.wild", "harbor.props"):
        f = f.f_back
    o["line"] = f.f_lineno if f else 0
    return o


_h.C, _h.GLOW, _h.m, _Y.m, bev._obj = C, GLOW, m, m, _traced
# every helper of the harvest kit under its own name, except the palette above
globals().update({k: v for k, v in vars(_h).items() if not k.startswith("__") and k not in ("C", "GLOW", "m", "_traced")})
__all__ = [k for k in globals() if not k.startswith("_")]
