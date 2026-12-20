"""Importiert Icons aus 'Icon Dump' (Orhans generierte Bilder) ins Unity-Projekt.

Aufruf: python tools/import_icons.py
- Liest alle PNGs unter 'Icon Dump' (ohne Anforderungen), beliebig tief in Unterordnern.
- Dateiname (klein, ohne Endung) wird über ALIASES oder direkt als Zielname benutzt (siehe Icon Dump/Anforderungen/ICON-LISTE.md).
- Schneidet transparente Ränder ab, bringt das Bild auf ein Quadrat mit etwas Rand und 512 x 512 px.
- Item-Icons (Namen der Items) gehen nach Assets/_Project/UI/Icons, alle anderen nach Assets/_Project/Resources/Icons.
- Nur geänderte Dateien werden neu geschrieben (Merkliste in tools/.icon_cache.json).
"""
import json, os, sys, hashlib, shutil
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Icon Dump")
UI_DIR = os.path.join(ROOT, "Assets", "_Project", "Resources", "Icons")
ITEM_DIR = os.path.join(ROOT, "Assets", "_Project", "UI", "Icons")
CACHE = os.path.join(ROOT, "tools", ".icon_cache.json")
SIZE = 512

ITEMS = {"adrenaline", "bandage", "cloth", "dust_revolver", "dustline_ar", "electronics", "energy_bar", "gold_ring",
         "hunting_rifle", "medkit", "metal", "old_watch", "painkillers", "rattler_smg", "scrap", "scrap_pistol",
         "scrap_vest", "silver_locket", "trail_boots", "work_helmet"}

# Wirtschaft W2: Tauschwaren und neue Wertsachen (tools/economy, gleiche IDs wie EconomyContent.cs)
ITEMS |= {"gold_bar", "rusty_bolts", "duct_tape", "tin_can", "matchbox", "candle", "rubber_hose", "fertilizer",
         "cigarettes", "copper_wire", "battery_pack", "lighter_fluid", "antiseptic", "coffee_tin", "spark_plug",
         "sewing_kit", "circuit_board", "fuel_canister", "car_battery", "pressure_gauge", "surgical_kit", "whiskey",
         "military_radio", "gas_analyzer", "nv_tube", "reloading_press", "raider_ledger", "fusion_cell",
         "survey_drive", "prototype_chip", "warlord_crown", "captain_signet", "foreman_key", "brass_lighter",
         "vinyl_record", "comic_book", "silver_cutlery", "tin_robot", "pearl_necklace", "old_painting", "cut_diamond",
         "jeweled_egg", "light_bulb", "toothpaste", "old_fuse", "soap", "bleach", "medical_tape", "screwdriver_set",
         "salt", "oil_can", "sugar", "pipe_wrench", "syringe", "battery_acid", "saltpeter", "saline", "binoculars",
         "seed_packets", "diesel_jug", "raider_orders", "hand_drill", "transmitter", "propane_tank", "thermite_powder",
         "encrypted_phone", "toolkit", "solar_panel", "defibrillator"}

# Orhans Dateinamen -> Zielnamen
ALIASES = {
    "coins": "ui_coin", "coin": "ui_coin", "crystals": "ui_crystal", "crystal": "ui_crystal",
    "gear": "ui_gear", "look": "ui_look", "storage": "ui_storage", "settings": "ui_settings", "gifts": "ui_gift", "gift": "ui_gift",
    "build": "ui_build", "shop": "ui_shop", "profile": "ui_profile",
    "materials": "tab_materials", "elektroschrott": "mat_electronics", "electronics_mat": "mat_electronics",
    "scrap_mat": "mat_scrap", "cloth_mat": "mat_cloth", "metal_mat": "mat_metal",
}
# Rohstoff-Icons: dieselben Bilder auch als Item-Icon verwenden, wenn es kein eigenes gibt
MATERIAL_AS_ITEM = {"mat_scrap": "scrap", "mat_cloth": "cloth", "mat_electronics": "electronics", "mat_metal": "metal"}
# Dateien, die Orhan unter dem Item-Namen ablegt, gelten für Item UND Rohstoff-Chip
ITEM_AS_MATERIAL = {"scrap": "mat_scrap", "cloth": "mat_cloth", "electronics": "mat_electronics", "metal": "mat_metal"}


def process(path, out_path):
    im = Image.open(path).convert("RGBA")
    box = im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
    if box:
        im = im.crop(box)
    side = int(max(im.size) * 1.08)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.alpha_composite(im, ((side - im.width) // 2, (side - im.height) // 2))
    canvas = canvas.resize((SIZE, SIZE), Image.LANCZOS)
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    canvas.save(out_path, optimize=True)


def main():
    cache = json.load(open(CACHE)) if os.path.exists(CACHE) else {}
    done = []
    for folder, _, files in os.walk(SRC):
        if "Anforderungen" in folder:
            continue
        for name in files:
            if not name.lower().endswith(".png"):
                continue
            path = os.path.join(folder, name)
            if os.path.basename(folder).lower() == "ui":
                # 9-Slice-Grafiken: unverändert durchreichen (Ersatz für die erzeugten aus make_ui_skin.py)
                digest = hashlib.md5(open(path, "rb").read()).hexdigest()
                out = os.path.join(ROOT, "Assets", "_Project", "Resources", "UI", name.lower())
                if cache.get(path) != digest or not os.path.exists(out):
                    os.makedirs(os.path.dirname(out), exist_ok=True)
                    shutil.copyfile(path, out)
                    cache[path] = digest
                    done.append(os.path.relpath(out, ROOT))
                continue
            stem = os.path.splitext(name)[0].lower().replace(" ", "_")
            target = ALIASES.get(stem, stem)
            digest = hashlib.md5(open(path, "rb").read()).hexdigest()
            outs = []
            if target in ITEMS:
                outs.append(os.path.join(ITEM_DIR, target + ".png"))
                if target in ITEM_AS_MATERIAL:
                    outs.append(os.path.join(UI_DIR, ITEM_AS_MATERIAL[target] + ".png"))
            else:
                outs.append(os.path.join(UI_DIR, target + ".png"))
                if target in MATERIAL_AS_ITEM:
                    outs.append(os.path.join(ITEM_DIR, MATERIAL_AS_ITEM[target] + ".png"))
            if cache.get(path) == digest and all(os.path.exists(o) for o in outs):
                continue
            for o in outs:
                process(path, o)
                done.append(os.path.relpath(o, ROOT))
            cache[path] = digest
    json.dump(cache, open(CACHE, "w"), indent=1)
    print("importiert:" if done else "nichts Neues.")
    for d in done:
        print(" ", d)


if __name__ == "__main__":
    sys.exit(main())
