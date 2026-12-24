"""Schneidet Icon-Raster (Gemini-Sheets mit 10-17 Icons) in Einzel-Icons.

Aufruf:  python tools/slice_sheets.py [--preview DIR] [--only DATEINAME] [--dry]
- Mapping: tools/sheets/mapping.json  {Dateiname: {grid:[Zeilen,Spalten], ids:[zeilenweise ids oder null]}}
- Die Sheets liegen in 'Icon Dump/' (nicht in Git) und sind schon transparent (Alpha-Kanal). Ist der Alpha-Kanal
  leer (Vollbild), wird ein einfarbiger Hintergrund aus den Ecken freigestellt.
- Zellgrenzen: nicht stur gleichmäßig geteilt, sondern an den leeren Lücken (Alpha-Profil) nahe den gleichmäßigen
  Grenzen gesucht. Zeilen zuerst, danach Spalten pro Zeile. Schneidet eine Grenze Inhalt an, gibt es eine Warnung.
- Je Zelle: auf Inhalt zuschneiden, quadratisch zentrieren (8 % Rand wie import_icons.py), auf 512 x 512 skalieren
  (Alpha vormultipliziert, keine Ränder/Halos), speichern nach Assets/_Project/UI/Icons/<id>.png.
- --preview DIR schreibt je Sheet eine Kontaktbogen-Vorschau (dunkler Hintergrund) zur Kontrolle.
"""
import argparse
import json
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Icon Dump")
OUT = os.path.join(ROOT, "Assets", "_Project", "UI", "Icons")
OUT_UI = os.path.join(ROOT, "Assets", "_Project", "Resources", "Icons")  # Mapping mit "ui": true, außer was dort in "items" steht
MAPPING = os.path.join(ROOT, "tools", "sheets", "mapping.json")
SIZE = 512
ALPHA_T = 24      # ab hier zählt ein Pixel als Inhalt (Glow darunter bleibt erhalten, zählt aber nicht für die Box)
SPECK = 3         # Zeilen/Spalten mit höchstens so vielen Inhaltspixeln gelten als leer (Staub)


def key_white(im, glow=False, holes=False, stop=1.0):
    """Weißer Hintergrund (Gemini-JPEG): durchsichtig wird nur, was vom Rand aus erreichbar ist, dazu große rein weiße
    Inseln (Ring). Weiße Motive bleiben ganz. Je Icon im Mapping:
    glow  = Leuchten, Rauch, Funken: der ganze helle Verlauf wird durchscheinend und verliert sein Weiß.
    stop  = bis zu welchem Anteil der Zellenhöhe das Leuchten gilt (darunter liegt helles Motiv).
    holes = auch kleine und leicht getönte weiße Inseln sind Öffnungen (Krone, Fallschirmleinen)."""
    from scipy import ndimage
    rgb = np.array(im.convert("RGB")).astype(float)
    low = rgb.min(axis=2)
    light = low > 236
    if glow:
        end = int(len(low) * stop)
        light[:end] = low[:end] > 120
    seen, _ = ndimage.label(light)
    edge = np.unique(np.concatenate([seen[0], seen[-1], seen[:, 0], seen[:, -1]]))
    back = np.isin(seen, edge[edge > 0])
    gray = rgb.max(axis=2) - low < 8  # ein bläulicher Glanz ist keine Öffnung
    pure, n = ndimage.label((low > (236 if holes else 251)) & gray & ~back)
    if n:
        size = ndimage.sum(np.ones_like(low), pure, np.arange(1, n + 1))
        back |= np.isin(pure, np.where(size > (70 if holes else 900))[0] + 1)
    alpha = np.ones_like(low)
    rim = ndimage.binary_dilation(back, iterations=3 if glow else 5)  # Saum aus dem Weiß herausrechnen
    span = 200 if glow else 110
    alpha[rim] = np.clip((252 - low[rim]) / span, 0, 1)
    a = np.maximum(alpha, 1 / 255)[:, :, None]
    clean = np.where(alpha[:, :, None] < 1, np.clip((rgb - 255 * (1 - a)) / a, 0, 255), rgb)
    return Image.fromarray(np.dstack([clean, alpha * 255]).round().astype(np.uint8))


def is_white(im):
    rgb = np.array(im.convert("RGB"))
    a = np.array(im.getchannel("A"))
    return a.min() > 247 and min(rgb[:6, :6].min(), rgb[:6, -6:].min(), rgb[-6:, :6].min(), rgb[-6:, -6:].min()) > 240


def load(path):
    im = Image.open(path).convert("RGBA")
    a = np.array(im.getchannel("A"))
    if (a > 8).mean() > 0.97:  # Vollbild ohne Alpha: Hintergrund aus den Ecken freistellen
        rgb = np.array(im.convert("RGB")).astype(int)
        corners = np.array([rgb[:6, :6].reshape(-1, 3).mean(0), rgb[:6, -6:].reshape(-1, 3).mean(0),
                            rgb[-6:, :6].reshape(-1, 3).mean(0), rgb[-6:, -6:].reshape(-1, 3).mean(0)])
        bg = np.median(corners, axis=0)
        d = np.abs(rgb - bg).max(axis=2)
        alpha = np.clip((d - 14) * 255 / 26, 0, 255).astype(np.uint8)  # weicher Übergang 14..40
        arr = np.array(im)
        arr[:, :, 3] = alpha
        im = Image.fromarray(arr)
        print("  (kein Alpha: Hintergrund freigestellt)")
    return im


def best_cut(profile, center, half):
    """Mitte der längsten Leer-Strecke im Fenster um center; sonst Minimum des Profils."""
    lo, hi = max(1, int(center - half)), min(len(profile) - 1, int(center + half))
    empty = profile[lo:hi] <= SPECK
    best, run_start, best_len = None, None, 0
    for i, e in enumerate(list(empty) + [False]):
        if e and run_start is None:
            run_start = i
        if not e and run_start is not None:
            if i - run_start > best_len:
                best_len, best = i - run_start, lo + (run_start + i) // 2
            run_start = None
    if best is not None:
        return best, True
    return lo + int(np.argmin(profile[lo:hi])), False


def cell_boxes(mask, rows, cols):
    h, w = mask.shape
    rp = mask.sum(axis=1)
    ys = [0] + [None] * (rows - 1) + [h]
    warn = []
    for r in range(1, rows):
        c, ok = best_cut(rp, r * h / rows, h / rows * 0.4)
        ys[r] = c
        if not ok:
            warn.append(f"Zeilengrenze {r} schneidet Inhalt")
    boxes = []
    for r in range(rows):
        band = mask[ys[r]:ys[r + 1]]
        cp = band.sum(axis=0)
        xs = [0] + [None] * (cols - 1) + [w]
        for c in range(1, cols):
            x, ok = best_cut(cp, c * w / cols, w / cols * 0.4)
            xs[c] = x
            if not ok:
                warn.append(f"Spaltengrenze {c} in Zeile {r + 1} schneidet Inhalt")
        for c in range(cols):
            boxes.append((xs[c], ys[r], xs[c + 1], ys[r + 1]))
    return boxes, warn


def to_icon(cell):
    a = np.array(cell.getchannel("A"))
    ys, xs = np.where(a > ALPHA_T)
    if len(xs) < 400:
        return None
    pad = int(max(xs.max() - xs.min(), ys.max() - ys.min()) * 0.03)
    box = (max(0, xs.min() - pad), max(0, ys.min() - pad), min(cell.width, xs.max() + 1 + pad), min(cell.height, ys.max() + 1 + pad))
    im = cell.crop(box)
    arr = np.array(im)
    arr[arr[:, :, 3] < 4, 3] = 0  # Restrauschen weg
    im = Image.fromarray(arr)
    side = int(max(im.size) * 1.08)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.alpha_composite(im, ((side - im.width) // 2, (side - im.height) // 2))
    return canvas.resize((SIZE, SIZE), Image.LANCZOS)  # Pillow skaliert RGBA vormultipliziert


def contact_sheet(items, path, cols=6, tile=170):
    rows = (len(items) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * tile, rows * (tile + 14)), (42, 47, 69, 255))
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(items):
        x, y = (i % cols) * tile, (i // cols) * (tile + 14)
        if im is not None:
            sheet.alpha_composite(im.resize((tile - 8, tile - 8), Image.LANCZOS), (x + 4, y + 14))
        d.text((x + 4, y + 1), name, fill=(255, 255, 255, 255))
    sheet.convert("RGB").save(path)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    ap.add_argument("--only")
    ap.add_argument("--dry", action="store_true", help="nichts nach Assets schreiben")
    args = ap.parse_args()
    mapping = {k: v for k, v in json.load(open(MAPPING, encoding="utf-8")).items() if not k.startswith("_")}
    total = 0
    for name, cfg in mapping.items():
        if args.only and args.only != name:
            continue
        path = os.path.join(SRC, name)
        if not os.path.exists(path):
            print("FEHLT:", name)
            continue
        rows, cols = cfg["grid"]
        ids = cfg["ids"]
        assert len(ids) == rows * cols, f"{name}: {len(ids)} ids fuer {rows}x{cols}"
        print(f"{name}  {cfg.get('package', '')}  {rows}x{cols}")
        raw = Image.open(path).convert("RGBA")
        white = is_white(raw)  # dann stellt key_white jede Zelle einzeln frei
        im = key_white(raw) if white else load(path)
        mask = np.array(im.getchannel("A")) > ALPHA_T
        boxes, warn = cell_boxes(mask, rows, cols)
        for wmsg in warn:
            print("  WARNUNG:", wmsg)
        preview = []
        for item_id, box in zip(ids, boxes):
            cell = key_white(raw.crop(box), item_id in cfg.get("glow", []), item_id in cfg.get("holes", []), cfg.get("stop", {}).get(item_id, 1.0)) if white else im.crop(box)
            icon = to_icon(cell)
            if item_id is None:
                if icon is not None:
                    print(f"  WARNUNG: Zelle ohne id enthaelt Inhalt {box}")
                continue
            if icon is None:
                print(f"  LEER: {item_id}")
                continue
            if not args.dry:
                out = OUT_UI if cfg.get("ui") and item_id not in cfg.get("items", []) else OUT
                os.makedirs(out, exist_ok=True)
                icon.save(os.path.join(out, item_id + ".png"), optimize=True)
            preview.append((item_id, icon))
            total += 1
        if args.preview:
            os.makedirs(args.preview, exist_ok=True)
            contact_sheet(preview, os.path.join(args.preview, os.path.splitext(name)[0].replace(" ", "_") + "_contact.png"))
    print("fertig:", total, "Icons")


if __name__ == "__main__":
    sys.exit(main())
