"""Erzeugt die 9-Slice-Grafiken für alle Fenster (Look seit 22.12.: Werkstatt. Dunkles, warmes Blech, abgeschnittene Ecken
wie bei den gemalten Knöpfen, genietete Kupferwinkel, Kratzer und Staub statt glattem Dunkelblau).
Ausgabe: Assets/_Project/Resources/UI/*.png (in USS per resource("UI/<name>")).
Gemalt und hier nur gelesen: btn_primary*, btn_accent* und slot_*. btn_secondary und btn_danger sind Umfärbungen von btn_accent.
Aufruf: python tools/make_ui_skin.py [Ausgabeordner]
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UI = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI")
OUT = sys.argv[1] if len(sys.argv) > 1 else UI
S = 3  # Supersampling

OUTLINE = "#120d0a"
FRAME = ("#8f7a62", "#4a3c30")
COPPER = ("#f0ad5e", "#a55c23", "#4c260d")


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def cut_mask(W, H, inset, cut):
    """Rechteck mit abgeschnittenen Ecken."""
    m = Image.new("L", (W, H), 0)
    a, b, c, d, k = inset, inset, W - 1 - inset, H - 1 - inset, max(cut - inset * 0.58, 1)
    ImageDraw.Draw(m).polygon([(a + k, b), (c - k, b), (c, b + k), (c, d - k), (c - k, d), (a + k, d), (a, d - k), (a, b + k)], fill=255)
    return m


def vgrad(W, H, top, bottom):
    t = np.linspace(0, 1, H)[:, None, None]
    return np.broadcast_to(np.array(hexc(top)) * (1 - t) + np.array(hexc(bottom)) * t, (H, W, 3)).copy()


def noise(W, H, cell, seed):
    """Weiches Rauschen -1..1."""
    r = np.random.default_rng(seed).random((max(H // cell, 2), max(W // cell, 2)))
    img = Image.fromarray((r * 255).astype("uint8")).resize((W, H), Image.BICUBIC)
    return np.asarray(img, dtype=float) / 127.5 - 1


def paint(img, colors, mask):
    layer = Image.fromarray(np.clip(colors, 0, 255).astype("uint8")).convert("RGBA")
    img.paste(layer, (0, 0), mask)


def flat(W, H, color):
    return np.broadcast_to(np.array(hexc(color), dtype=float), (H, W, 3)).copy()


def line_mask(W, H, points, width, alpha):
    m = Image.new("L", (W, H), 0)
    ImageDraw.Draw(m).line(points, fill=int(255 * alpha), width=width)
    return m


def plate(name, w, h, cut, top, bottom, frame=FRAME, fw=5, line=3, wear=0.0, light=0.0, brackets=0, edge=0, edge_color=None, scratches=0, seed=1):
    """Blech: Kontur, Rahmen mit Lichtkante, dunkle Fuge, Fläche. brackets = Kantenlänge der Kupferwinkel in den Ecken."""
    W, H, CUT, LINE, FW, E = w * S, h * S, cut * S, line * S, fw * S, edge * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    paint(img, flat(W, H, OUTLINE), cut_mask(W, H, 0, CUT))
    if edge:
        # Kante unten: der Knopf steht heraus
        paint(img, flat(W, H, edge_color), cut_mask(W, H, LINE, CUT))
    H2 = H - E
    top_img = Image.new("RGBA", (W, H2), (0, 0, 0, 0))
    grain = noise(W, H2, 7 * S, seed)[..., None]
    if fw:
        paint(top_img, vgrad(W, H2, *frame) * (1 + 0.10 * grain), cut_mask(W, H2, LINE, CUT))
        paint(top_img, flat(W, H2, OUTLINE), cut_mask(W, H2, LINE + FW, CUT))
        inset = LINE + FW + 2 * S
    else:
        inset = LINE
    face = vgrad(W, H2, top, bottom)
    if light:
        yy, xx = np.mgrid[0:H2, 0:W]
        d = np.sqrt(((xx / W - 0.5) / 0.75) ** 2 + ((yy / H2 - 0.1) / 0.95) ** 2)
        face *= (1 + light * (1 - np.clip(d, 0, 1.4)))[..., None]
    if wear:
        spots = noise(W, H2, 46 * S, seed + 3)[..., None] + 0.6 * noise(W, H2, 17 * S, seed + 4)[..., None]
        face *= 1 + wear * (spots * 0.7 + 0.35 * noise(W, H2, 2 * S, seed + 5)[..., None])
    face_mask = cut_mask(W, H2, inset, CUT)
    paint(top_img, face, face_mask)
    rng = np.random.default_rng(seed + 9)
    for _ in range(scratches):
        x, y = rng.uniform(0.1, 0.9) * W, rng.uniform(0.1, 0.9) * H2
        a, n = rng.uniform(-0.5, 0.2), rng.uniform(14, 70) * S
        m = line_mask(W, H2, [(x, y), (x + np.cos(a) * n, y + np.sin(a) * n)], max(S // 2, 1), rng.uniform(0.05, 0.14))
        paint(top_img, flat(W, H2, "#ffe2b8" if rng.random() > 0.35 else "#000000"), Image.composite(m, Image.new("L", (W, H2), 0), face_mask))
    # Lichtkante oben, Schatten unten
    k = inset + S // 2 + 1
    c = max(CUT - k * 0.58, 1)
    paint(top_img, flat(W, H2, "#ffe9cc"), line_mask(W, H2, [(k, H2 * 0.55), (k, k + c), (k + c, k), (W - k - c, k), (W - k, k + c), (W - k, H2 * 0.55)], S, 0.20))
    if fw:
        q = LINE + S // 2
        c = max(CUT - q * 0.58, 1)
        paint(top_img, flat(W, H2, "#ffe9cc"), line_mask(W, H2, [(q, H2 * 0.6), (q, q + c), (q + c, q), (W - q - c, q), (W - q, q + c)], S, 0.38))
    if brackets:
        bracket(top_img, W, H2, CUT, brackets * S, (LINE + FW + 6 * S))
    img.alpha_composite(top_img)
    save(img.resize((w, h), Image.LANCZOS), name)


def bracket(img, W, H, cut, size, width):
    """Vier genietete Kupferwinkel."""
    o = S
    c = cut - o * 0.58
    shape = [(o + c, o), (size, o), (size - 5 * S, width), (width + c * 0.62, width), (width, width + c * 0.62), (width, size - 5 * S), (o, size), (o, o + c)]
    corner = Image.new("RGBA", (size + 4 * S, size + 4 * S), (0, 0, 0, 0))
    n = corner.size[0]
    m = Image.new("L", (n, n), 0)
    ImageDraw.Draw(m).polygon(shape, fill=255)
    paint(corner, flat(n, n, OUTLINE), m.filter(ImageFilter.MaxFilter(2 * (S + S // 2) + 1)))
    flips = [(0, 0), (1, 0), (0, 1), (1, 1)]
    for fx, fy in flips:
        part = corner.copy()
        # Licht kommt immer von oben, deshalb erst spiegeln, dann einfärben
        mm, edge = m, part
        if fx:
            mm, edge = mm.transpose(Image.FLIP_LEFT_RIGHT), edge.transpose(Image.FLIP_LEFT_RIGHT)
        if fy:
            mm, edge = mm.transpose(Image.FLIP_TOP_BOTTOM), edge.transpose(Image.FLIP_TOP_BOTTOM)
        col = vgrad(n, n, COPPER[0], COPPER[1]) * (1 + 0.12 * noise(n, n, 5 * S, 21 + fx + 2 * fy)[..., None])
        inner = mm.filter(ImageFilter.MinFilter(2 * S + 1))
        paint(edge, vgrad(n, n, "#ffd08a", COPPER[2]), mm)
        paint(edge, col, inner)
        d = ImageDraw.Draw(edge)
        a, b = width * 0.56, size * 0.72
        for x, y in ((b, a), (a, b)):
            x, y, r = (n - x if fx else x), (n - y if fy else y), 3.4 * S
            d.ellipse((x - r, y - r, x + r, y + r), fill=hexc(COPPER[2]) + (255,))
            r *= 0.68
            d.ellipse((x - r, y - r - S * 0.4, x + r, y + r - S * 0.4), fill=hexc("#ffcf8c") + (255,))
        img.alpha_composite(edge, (W - n if fx else 0, H - n if fy else 0))


def disc(name, size, top, bottom, ring=FRAME, fw=9, rivets=8, seed=4):
    n = size * S
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))

    def circle(inset):
        m = Image.new("L", (n, n), 0)
        ImageDraw.Draw(m).ellipse((inset, inset, n - 1 - inset, n - 1 - inset), fill=255)
        return m
    k = size / 128
    paint(img, flat(n, n, OUTLINE), circle(0))
    paint(img, vgrad(n, n, *ring) * (1 + 0.1 * noise(n, n, 7 * S, seed)[..., None]), circle(int(3 * S * k)))
    paint(img, flat(n, n, OUTLINE), circle(int((3 + fw) * S * k)))
    paint(img, vgrad(n, n, top, bottom) * (1 + 0.07 * noise(n, n, 20 * S, seed + 1)[..., None]), circle(int((5 + fw) * S * k)))
    d = ImageDraw.Draw(img)
    for i in range(rivets):
        a = 2 * np.pi * (i + 0.5) / rivets
        q = n / 2 - (3 + fw / 2) * S * k
        x, y, r = n / 2 + np.cos(a) * q, n / 2 + np.sin(a) * q, 2.6 * S * k
        d.ellipse((x - r, y - r, x + r, y + r), fill=(40, 28, 20, 255))
        r *= 0.62
        d.ellipse((x - r, y - r - 1, x + r, y + r - 1), fill=(216, 190, 152, 255))
    save(img.resize((size, size), Image.LANCZOS), name)


def recolor(name, source, hue, sat, val, keep_gems=False, folder=UI):
    """Umfärbung eines gemalten Knopfs, damit alle Knöpfe denselben Rahmen haben."""
    img = Image.open(os.path.join(folder, source + ".png")).convert("RGBA")
    alpha = img.getchannel("A")
    hsv = np.asarray(img.convert("RGB").convert("HSV"), dtype=float).copy()
    old = hsv.copy()
    hsv[..., 0] = hue
    hsv[..., 1] = np.clip(hsv[..., 1] * sat, 0, 255)
    hsv[..., 2] = np.clip(hsv[..., 2] * val, 0, 255)
    if keep_gems:
        h, w = hsv.shape[:2]
        yy, xx = np.mgrid[0:h, 0:w]
        corner = (np.minimum(xx, w - 1 - xx) < 26) & (np.minimum(yy, h - 1 - yy) < 26)
        gem = corner & (old[..., 2] > 225)
        hsv[gem] = old[gem]
    out = Image.fromarray(hsv.astype("uint8").copy(), "HSV").convert("RGB").convert("RGBA")
    out.putalpha(alpha)
    save(out, name)


def warm_blue(name, folder):
    """Nur die blauen Pixel werden Messing, das Gold bleibt."""
    img = Image.open(os.path.join(folder, name + ".png")).convert("RGBA")
    a = np.asarray(img, dtype=float).copy()
    blue = a[..., 2] > a[..., 0]
    lum = a[..., :3] @ np.array([0.3, 0.59, 0.11])
    for i, k in enumerate((1.35, 1.0, 0.68)):
        a[..., i][blue] = np.clip(lum[blue] * k, 0, 255)
    save(Image.fromarray(a.astype("uint8")), name)


def save(img, name):
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"), optimize=True)


# Fenster und Karten. Die Mitte wird gedehnt: beim Fenster groß genug, dass Staub und Kratzer nicht verschmieren
plate("panel_window", 768, 512, 26, "#42352a", "#241c16", fw=8, line=4, wear=0.10, light=0.22, brackets=62, scratches=26)
plate("panel_card", 128, 128, 13, "#594938", "#42352a", frame=("#8b745a", "#594836"), fw=3, line=3)
plate("panel_card_selected", 128, 128, 13, "#5f6a3c", "#414a2a", frame=("#ffc062", "#c9741f"), fw=4, line=3)
plate("panel_card_gold", 128, 128, 13, "#7a5a22", "#573e16", frame=("#ffe58a", "#d59a2a"), fw=4, line=3)
plate("panel_inset", 128, 128, 13, "#17110d", "#211913", frame=("#2a2019", "#5c4a39"), fw=2, line=2)
plate("panel_speech", 256, 128, 18, "#56452f", "#3e3122", frame=("#ffc062", "#b3661c"), fw=4, line=3)
plate("panel_tooltip", 128, 96, 14, "#3a2e24", "#221a14", frame=("#ffc062", "#b3661c"), fw=3, line=3)
plate("chip_bg", 128, 72, 16, "#352a21", "#1e1712", fw=4, line=3)
plate("profile_card", 384, 144, 24, "#42352a", "#241c16", fw=6, line=3, wear=0.06, brackets=44)

# Knöpfe
plate("btn_menu", 240, 200, 20, "#4e3f31", "#2f251d", fw=6, line=3, wear=0.07, light=0.15, edge=8, edge_color="#5a4634", brackets=36)
plate("btn_menu_pressed", 240, 200, 20, "#3c3026", "#281f18", fw=6, line=3, wear=0.07, edge=2, edge_color="#5a4634", brackets=36)
plate("btn_tab", 160, 80, 14, "#66543f", "#4a3c2e", frame=("#a08867", "#66523d"), fw=3, line=3, edge=5, edge_color="#2e241b")
plate("btn_tab_active", 160, 80, 14, "#f6ab44", "#d17a22", frame=("#ffdf9c", "#c76f1d"), fw=3, line=3, edge=5, edge_color="#7c3f0f")
disc("btn_round", 128, "#564536", "#2f251d")
disc("btn_round_pressed", 128, "#3d3127", "#261d16")
disc("btn_interact", 256, "#ffbd56", "#dc7f22", ring=("#ffe0a0", "#a8570f"), fw=7, rivets=0)
for suffix in ("", "_pressed"):
    recolor("btn_secondary" + suffix, "btn_accent" + suffix, 20, 0.42 if not suffix else 0.34, 0.44, keep_gems=True)
    recolor("btn_danger" + suffix, "btn_accent" + suffix, 3, 0.95, 0.86)
# gemalte Stücke in Blaugrau, die Vorlagen liegen in tools/ui_source
SOURCE = os.path.join(ROOT, "tools", "ui_source")
recolor("slot_common", "slot_common", 21, 0.85, 0.92, folder=SOURCE)
recolor("btn_primary_disabled", "btn_primary_disabled", 21, 0.9, 0.72, folder=SOURCE)
warm_blue("divider_bar", SOURCE)
warm_blue("divider_gem", SOURCE)
print("skin ok:", OUT)
