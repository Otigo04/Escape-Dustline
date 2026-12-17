"""Erzeugt die 9-Slice-Grafiken für das Hub-UI (weiche Verläufe, Kontur, Glanz, Kante unten).
Ausgabe: Assets/_Project/Resources/UI/*.png (Texturen, werden in USS per resource("UI/<name>") genutzt).
Eigene Grafiken aus 'Icon Dump/ui' mit gleichem Namen ersetzen diese (tools/import_icons.py).
Aufruf: python tools/make_ui_skin.py
"""
import os
from PIL import Image, ImageDraw, ImageOps, ImageChops

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI")
S = 4  # Supersampling


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def gradient(w, h, top, bottom):
    g = Image.linear_gradient("L").resize((w, h))
    return ImageOps.colorize(g, hexc(top), hexc(bottom)).convert("RGBA")


def rrect_mask(w, h, box, r):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle(box, r, fill=255)
    return m


def panel(name, w, h, r, top, bottom, border, bw=3, edge=0, edge_color=None, gloss=0.0, inner=0.0, shadow=None):
    W, H, R, BW, E = w * S, h * S, r * S, bw * S, edge * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    # Außenkontur
    outer = rrect_mask(W, H, (0, 0, W - 1, H - 1), R)
    img.paste(Image.new("RGBA", (W, H), hexc(border) + (255,)), (0, 0), outer)
    # Kante unten (3D-Effekt)
    if edge:
        m = rrect_mask(W, H, (BW, BW, W - 1 - BW, H - 1 - BW), max(R - BW, 1))
        img.paste(Image.new("RGBA", (W, H), hexc(edge_color) + (255,)), (0, 0), m)
    # Fläche mit Verlauf
    fb = (BW, BW, W - 1 - BW, H - 1 - BW - E)
    fh = fb[3] - fb[1] + 1
    face_mask = rrect_mask(W, H, fb, max(R - BW, 1))
    grad = gradient(W, fh, top, bottom)
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    layer.paste(grad, (0, fb[1]))
    img.paste(layer, (0, 0), ImageChops.multiply(face_mask, layer.getchannel("A")))
    # Glanz oben
    if gloss > 0:
        gm = Image.new("L", (W, H), 0)
        d = ImageDraw.Draw(gm)
        d.rounded_rectangle((fb[0] + BW, fb[1] + BW, fb[2] - BW, fb[1] + fh * 0.48), max(R - 2 * BW, 1), fill=int(255 * gloss))
        gm = ImageChops.multiply(gm, face_mask)
        img.paste(Image.new("RGBA", (W, H), (255, 255, 255, 255)), (0, 0), gm)
    # feine Innenlinie oben
    if inner > 0:
        lm = Image.new("L", (W, H), 0)
        d = ImageDraw.Draw(lm)
        d.rounded_rectangle((fb[0] + S, fb[1] + S, fb[2] - S, fb[3] - S), max(R - BW - S, 1), outline=int(255 * inner), width=S)
        # nur obere Hälfte
        d.rectangle((0, fb[1] + fh * 0.5, W, H), fill=0)
        lm = ImageChops.multiply(lm, face_mask)
        img.paste(Image.new("RGBA", (W, H), (255, 255, 255, 255)), (0, 0), lm)
    img = img.resize((w, h), Image.LANCZOS)
    os.makedirs(OUT, exist_ok=True)
    img.save(os.path.join(OUT, name + ".png"), optimize=True)


def button(name, top, bottom, border, edge, w=192, h=96, r=30, gloss=0.22, shift=0):
    panel(name, w, h, r, top, bottom, border, bw=3, edge=10 - shift, edge_color=edge, gloss=gloss, inner=0.35)


def circle(name, size, top, bottom, border, bw=4):
    panel(name, size, size, size // 2, top, bottom, border, bw=bw, gloss=0.18, inner=0.3)


# Fenster und Karten
panel("panel_window", 256, 256, 56, "#2f3654", "#1b1f33", "#0c0e1a", bw=4, gloss=0.0, inner=0.12)
panel("panel_card", 128, 128, 28, "#3b4366", "#2a3050", "#171a2b", bw=3, gloss=0.06, inner=0.2)
panel("panel_card_selected", 128, 128, 28, "#3f5a54", "#2b4440", "#ec9634", bw=4, gloss=0.07, inner=0.25)
panel("panel_card_gold", 128, 128, 28, "#5a4e33", "#41381f", "#ffd65a", bw=4, gloss=0.07, inner=0.25)
panel("panel_inset", 128, 128, 28, "#141829", "#1c2135", "#0c0e1a", bw=3, gloss=0.0, inner=0.0)
panel("panel_speech", 256, 128, 34, "#3b4366", "#2c3252", "#ec9634", bw=3, gloss=0.07, inner=0.2)
panel("chip_bg", 128, 64, 32, "#2c3250", "#171a2b", "#0c0e1a", bw=3, gloss=0.12, inner=0.25)
panel("profile_card", 384, 128, 56, "#2c3250", "#171a2b", "#0c0e1a", bw=4, gloss=0.08, inner=0.2)
panel("panel_tooltip", 128, 96, 28, "#2c3250", "#171a2b", "#ec9634", bw=3, gloss=0.1, inner=0.2)

# Knöpfe (normal und gedrückt)
button("btn_primary", "#76e18e", "#3fae5c", "#1d4f2b", "#2a7a40")
button("btn_primary_pressed", "#5fc77a", "#359a50", "#1d4f2b", "#2a7a40", shift=7, gloss=0.12)
button("btn_secondary", "#6d78a0", "#464f74", "#1a1e30", "#2a3048")
button("btn_secondary_pressed", "#5b668c", "#3c4566", "#1a1e30", "#2a3048", shift=7, gloss=0.12)
button("btn_accent", "#ffbd56", "#e98a24", "#6e3a0a", "#a8570f")
button("btn_accent_pressed", "#f0a63e", "#d27a1c", "#6e3a0a", "#a8570f", shift=7, gloss=0.12)
button("btn_danger", "#ec6f64", "#c4463c", "#5a1a16", "#7e2420")
button("btn_danger_pressed", "#d85a50", "#b03c33", "#5a1a16", "#7e2420", shift=7, gloss=0.12)
button("btn_menu", "#363d5e", "#20243b", "#0c0e1a", "#141729", w=240, h=200, r=40, gloss=0.05)
button("btn_menu_pressed", "#2c3250", "#1a1e32", "#0c0e1a", "#141729", w=240, h=200, r=40, gloss=0.05, shift=7)
button("btn_tab", "#4d567c", "#363e5e", "#1a1e30", "#242a42", w=160, h=80, r=24)
button("btn_tab_active", "#ffbd56", "#e98a24", "#6e3a0a", "#a8570f", w=160, h=80, r=24)
circle("btn_round", 128, "#3b4366", "#1d2136", "#0c0e1a")
circle("btn_round_pressed", 128, "#2c3250", "#171a2b", "#0c0e1a")
circle("btn_interact", 256, "#ffbd56", "#e98a24", "#6e3a0a", bw=6)
print("skin ok:", sorted(os.listdir(OUT)))
