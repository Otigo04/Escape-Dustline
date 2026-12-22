"""Puts the picture signs of the camp into one atlas, out of icons the game already has.

python tools/textures/camp_signs.py  ->  Assets/_Project/Resources/Camp/CampSigns.png (1024, 4 x 4 cells)

The order of the cells is the order in Scripts/Hub/CampSigns.cs (row 0 at the top). The board has the color of the
quarter (CampQuarters.cs); the last three cells are the status marks.
"""
import os

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.join(HERE, "..", "..", "Assets", "_Project")
ICONS, ITEMS = os.path.join(PROJECT, "Resources", "Icons"), os.path.join(PROJECT, "UI", "Icons")
CELL, BIG = 256, 1024  # painted four times as large, then scaled down
MARKET, YARD, DEPARTURE, HOME = (217, 112, 51), (82, 120, 158), (107, 140, 69), (150, 108, 66)

# (color, big icon, small icon in the corner)
SIGNS = [
    (YARD, "ui_storage", None), (YARD, "act_craft", "battle_rifle"), (YARD, "act_craft", "kevlar_vest"), (DEPARTURE, "ui_gear", None),
    (MARKET, "act_trade", None), (MARKET, "battle_rifle", "ui_coin"), (MARKET, "kevlar_vest", "ui_coin"), (MARKET, "mat_scrap", "ui_coin"),
    (MARKET, "ui_look", None), (DEPARTURE, "act_deploy", None), (HOME, "deco_tent", None),
]
MARKS = [((250, 196, 48), "!"), ((72, 178, 92), "ui_check"), ((74, 140, 214), "ui_arrow_up")]


def icon(name, size):
    path = os.path.join(ICONS, name + ".png")
    img = Image.open(path if os.path.exists(path) else os.path.join(ITEMS, name + ".png")).convert("RGBA")
    img = img.crop(img.getbbox())
    scale = size / max(img.size)
    return img.resize((round(img.width * scale), round(img.height * scale)), Image.LANCZOS)


def put(board, picture, cx, cy, outline=0):
    at = (round(cx - picture.width / 2), round(cy - picture.height / 2))
    if outline:
        a = picture.getchannel("A")
        grown = Image.new("L", (picture.width + 4 * outline, picture.height + 4 * outline))
        grown.paste(a, (2 * outline, 2 * outline))
        grown = grown.filter(ImageFilter.GaussianBlur(outline)).point(lambda v: min(255, v * 5))
        dark = Image.new("RGBA", grown.size, (38, 29, 22, 255))
        dark.putalpha(grown)
        board.alpha_composite(dark, (at[0] - 2 * outline, at[1] - 2 * outline))
    board.alpha_composite(picture, at)


def shade(c, f):
    return tuple(min(255, round(v * f)) for v in c)


def sign(color, big, small):
    img = Image.new("RGBA", (BIG, BIG))
    d = ImageDraw.Draw(img)
    d.polygon([(400, 850), (624, 850), (512, 990)], fill=(38, 29, 22))
    d.rounded_rectangle((60, 40, 964, 900), 190, fill=(38, 29, 22))
    d.polygon([(440, 850), (584, 850), (512, 942)], fill=shade(color, 0.8))
    d.rounded_rectangle((92, 72, 932, 868), 160, fill=shade(color, 0.8))
    d.rounded_rectangle((92, 72, 932, 838), 160, fill=color)
    d.rounded_rectangle((158, 134, 866, 780), 110, fill=(246, 231, 200))
    put(img, icon(big, 570 if not small else 540), 512 if not small else 486, 455 if not small else 440, 12)
    if small:
        put(img, icon(small, 330), 742, 640, 14)
    return img


def mark(color, what):
    img = Image.new("RGBA", (BIG, BIG))
    d = ImageDraw.Draw(img)
    d.ellipse((60, 60, 964, 964), fill=(38, 29, 22))
    d.ellipse((120, 120, 904, 904), fill=(255, 246, 224))
    d.ellipse((176, 176, 848, 848), fill=color)
    if what == "!":
        d.polygon([(440, 270), (584, 270), (556, 590), (468, 590)], fill=(38, 29, 22))
        d.ellipse((448, 640, 576, 768), fill=(38, 29, 22))
    else:
        shape = icon(what, 440)
        white = Image.new("RGBA", shape.size, (255, 255, 255, 255))
        white.putalpha(shape.getchannel("A"))
        put(img, white, 512, 512)
    return img


if __name__ == "__main__":
    atlas = Image.new("RGBA", (4 * CELL, 4 * CELL))
    for i, picture in enumerate([sign(*s) for s in SIGNS] + [mark(*m) for m in MARKS]):
        atlas.paste(picture.resize((CELL, CELL), Image.LANCZOS), (i % 4 * CELL, i // 4 * CELL))
    atlas.save(os.path.join(PROJECT, "Resources", "Camp", "CampSigns.png"))
    print("signs painted")
