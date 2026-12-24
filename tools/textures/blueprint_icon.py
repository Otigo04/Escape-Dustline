#!/usr/bin/env python3
"""Draws the icon of a blueprint from what is there: the paper of the other blueprint icons, and on it the item's own icon
as a white line drawing. For a blueprint without a painted icon.

    python3 tools/textures/blueprint_icon.py scope_thermal bp_thermal
"""
import os
import sys

import numpy as np
from PIL import Image, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Project")
ICONS = os.path.join(ROOT, "UI", "Icons")
SAME_PAPER = ["bp_drum_mag", "bp_assault_rig", "bp_tripwire", "bp_ghillie", "bp_molotov", "bp_mule_frame", "bp_crossbow"]
# the flat part of the sheet, without its colored edge
SHEET = [(212, 138), (432, 176), (424, 240), (372, 400), (128, 362), (160, 262)]
EPIC = "bp_drum_mag"


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float32)


def main(item, out):
    from PIL import ImageDraw
    # where one drawing lies, the other sheets are empty: the median of all is the clean paper
    paper = np.median(np.stack([load(os.path.join(ICONS, n + ".png")) for n in SAME_PAPER]), axis=0)
    mask = Image.new("L", (512, 512), 0)
    ImageDraw.Draw(mask).polygon(SHEET, fill=255)
    inside = np.asarray(mask.filter(ImageFilter.GaussianBlur(4))).astype(np.float32)[..., None] / 255
    base = load(os.path.join(ICONS, EPIC + ".png"))
    base = base * (1 - inside) + paper * inside

    path = next(p for p in (os.path.join(ICONS, item + ".png"), os.path.join(ROOT, "Resources", "Icons", item + ".png")) if os.path.exists(p))
    art = Image.open(path).convert("RGBA")
    art = art.crop(art.getbbox())
    size = 212 / max(art.size)
    art = art.resize((round(art.width * size), round(art.height * size)), Image.LANCZOS)
    layer = Image.new("RGBA", (512, 512))
    layer.paste(art, (282 - art.width // 2, 264 - art.height // 2))
    a = np.asarray(layer).astype(np.float32)
    alpha = a[..., 3] / 255
    light = (a[..., :3].mean(axis=2) / 255) * alpha + 0.45 * (1 - alpha)
    # painted outlines are dark: they become the white lines, the silhouette gets one of its own
    soft = np.asarray(Image.fromarray((light * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4))).astype(np.float32) / 255
    lines = np.clip((soft - light - 0.035) * 9, 0, 1) * alpha
    grown = np.asarray(Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(0.6))).astype(np.float32) / 255
    rim = np.clip(grown - alpha, 0, 1)
    lines = np.clip(np.maximum(lines * 0.85, rim), 0, 1)[..., None]
    fill = (alpha * (0.10 + 0.22 * np.clip(light, 0, 1)))[..., None]
    rgb = base[..., :3]
    rgb = rgb * (1 - fill) + np.array([150, 190, 225]) * fill
    rgb = rgb * (1 - lines) + np.array([236, 244, 250]) * lines
    base[..., :3] = rgb
    Image.fromarray(np.clip(base, 0, 255).astype(np.uint8), "RGBA").save(os.path.join(ICONS, out + ".png"))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
