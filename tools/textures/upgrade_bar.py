"""Paints the parts of the time bar over a building that is being upgraded.

python tools/textures/upgrade_bar.py  ->  Assets/_Project/Resources/Camp/UpgradeBar.png (1024 x 512)

The places of the parts are the ones in Scripts/Hub/UpgradeBars.cs. The gray parts (fill, disc) get their color in the game.
"""
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "_Project", "Resources", "Camp", "UpgradeBar.png")
S = 4
INK, CREAM = (38, 29, 22), (255, 246, 224)


def pill(w, h, box, fill):
    img = Image.new("L", (w * S, h * S))
    x0, y0, x1, y1 = (v * S for v in box)
    ImageDraw.Draw(img).rounded_rectangle((x0, y0, x1, y1), (y1 - y0) / 2, fill=fill)
    return img


def layer(mask, color):
    img = Image.new("RGBA", mask.size, color + (0,))
    img.putalpha(mask)
    return img


def rows(size, stops):
    """A picture whose gray runs from top to bottom through stops (0..1, gray)."""
    w, h = size
    y = np.linspace(0, 1, h)
    line = np.interp(y, [s[0] for s in stops], [s[1] for s in stops])
    return Image.fromarray(np.repeat(line[:, None], w, 1).astype(np.uint8))


def frame():
    w, h = 704, 192
    img = Image.new("RGBA", (w * S, h * S), INK + (0,))
    soft = pill(w, h, (20, 32, 684, 180), 120).filter(ImageFilter.GaussianBlur(7 * S))
    img.alpha_composite(layer(soft, INK))
    img.alpha_composite(layer(pill(w, h, (16, 16, 688, 168), 255), INK))
    img.alpha_composite(layer(pill(w, h, (28, 28, 676, 156), 255), CREAM))
    img.alpha_composite(layer(pill(w, h, (38, 38, 666, 146), 255), INK))
    # the empty groove: darker at the top, so it looks cut in
    groove = pill(w, h, (44, 44, 660, 140), 255)
    tone = rows(groove.size, [(0, 44), (0.35, 58), (0.75, 82), (1, 82)])
    flat = Image.merge("RGBA", (tone, tone.point(lambda v: v * 0.86), tone.point(lambda v: v * 0.76), groove))
    img.alpha_composite(flat)
    return img.resize((w, h), Image.LANCZOS)


def fill():
    w, h = 768, 128
    body = pill(w, h, (16, 16, 752, 112), 255)
    tone = rows(body.size, [(0, 255), (0.12, 250), (0.5, 222), (0.52, 190), (0.88, 150), (1, 142)])
    img = Image.merge("RGBA", (tone, tone, tone, body))
    gloss = pill(w, h, (40, 25, 728, 47), 150).filter(ImageFilter.GaussianBlur(2 * S))
    img.alpha_composite(layer(gloss, (255, 255, 255)))
    img.putalpha(body)
    return img.resize((w, h), Image.LANCZOS)


def ring():
    n = 192
    img = Image.new("RGBA", (n * S, n * S), INK + (0,))
    soft = pill(n, n, (18, 26, 174, 182), 120).filter(ImageFilter.GaussianBlur(5 * S))
    img.alpha_composite(layer(soft, INK))
    img.alpha_composite(layer(pill(n, n, (14, 14, 178, 178), 255), INK))
    img.alpha_composite(layer(pill(n, n, (25, 25, 167, 167), 255), CREAM))
    return img.resize((n, n), Image.LANCZOS)


def disc():
    n = 192
    body = pill(n, n, (35, 35, 157, 157), 255)
    tone = rows(body.size, [(0.18, 255), (0.5, 232), (0.82, 178)])
    return Image.merge("RGBA", (tone, tone, tone, body)).resize((n, n), Image.LANCZOS)


def arrow():
    n = 192
    shape = Image.new("L", (n * S, n * S))
    d = ImageDraw.Draw(shape)
    points = [(96, 46), (144, 98), (116, 98), (116, 142), (76, 142), (76, 98), (48, 98)]
    d.polygon([(x * S, y * S) for x, y in points], fill=255)
    round_ = shape.filter(ImageFilter.GaussianBlur(4 * S)).point(lambda v: 255 if v > 128 else 0)
    dark = round_.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(9))
    img = Image.new("RGBA", shape.size, INK + (0,))
    img.alpha_composite(layer(dark, INK))
    img.alpha_composite(layer(round_, (255, 255, 255)))
    return img.resize((n, n), Image.LANCZOS)


def shine():
    """A slanted band of light, as high as the body of the fill."""
    w, h = 192, 96
    x, y = np.meshgrid(np.arange(w), np.arange(h))
    off = x - w / 2 + (y - h / 2) * 0.55
    a = np.exp(-(off / 20) ** 2) * 200 + np.exp(-((off - 46) / 7) ** 2) * 110
    img = np.full((h, w, 4), 255, np.uint8)
    img[..., 3] = np.clip(a, 0, 255)
    return Image.fromarray(img)


def glow():
    n = 192
    x, y = np.meshgrid(np.arange(n), np.arange(n))
    r = np.hypot(x - 95.5, y - 95.5) / 95.5
    img = np.full((n, n, 4), 255, np.uint8)
    img[..., 3] = np.clip((1 - r), 0, 1) ** 2 * 255
    return Image.fromarray(img)


if __name__ == "__main__":
    atlas = Image.new("RGBA", (1024, 512), (255, 255, 255, 0))
    for picture, at in ((frame(), (0, 0)), (fill(), (0, 192)), (ring(), (0, 320)), (disc(), (192, 320)), (arrow(), (384, 320)), (shine(), (576, 320)), (glow(), (768, 320))):
        atlas.paste(picture, at)
    atlas.save(OUT)
    print("bar painted")
