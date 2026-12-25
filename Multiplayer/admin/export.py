#!/usr/bin/env python3
"""Takes what the portal and the server need to know from the game: pictures, items, maps, crates.
Run it after items or maps were added:  python export.py [git ref, default origin/signal/map]
Writes public/game/ and ../server/src/items.ts. Reads the ref with git, so no Unity and no checkout is needed."""
import io, json, re, subprocess, sys, tarfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from PIL import Image
from fontTools.ttLib import TTFont

REF = sys.argv[1] if len(sys.argv) > 1 else "origin/signal/map"
HERE = Path(__file__).resolve().parent
OUT = HERE / "public" / "game"
ROOT = subprocess.run(["git", "rev-parse", "--show-toplevel"], cwd=HERE, capture_output=True, text=True, check=True).stdout.strip()
P = "Assets/_Project/"
RARITY = ["common", "uncommon", "rare", "epic", "legendary", "unique"]
CATEGORY = ["consumable", "material", "valuable", "equipment", "ammo", "throwable", "barter", "component", "quest", "key", "blueprint"]

tar = tarfile.open(fileobj=io.BytesIO(subprocess.run(["git", "archive", REF, P + "UI/Icons", P + "UI/AppIcon", P + "Resources/UI", P + "Resources/Icons", P + "Resources/Portraits",
    P + "ScriptableObjects/Items", P + "ScriptableObjects/Cosmetics", P + "ScriptableObjects/Base/Buildings", P + "Scripts"], cwd=ROOT, capture_output=True, check=True).stdout))
FILES = {m.name: m for m in tar.getmembers() if m.isfile()}
DATA = {n: tar.extractfile(m).read() for n, m in FILES.items()}
raw = DATA.__getitem__
pool = ThreadPoolExecutor()
jobs = []
text = lambda name: raw(name).decode("utf-8-sig")

def save(*args):
    jobs.append(pool.submit(shrink, *args))

def shrink(name, target, box, quality=82):
    image = Image.open(io.BytesIO(raw(name))).convert("RGBA")
    image.thumbnail(box, Image.LANCZOS)
    target = OUT / target
    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target, "WEBP", quality=quality, method=6)

def field(asset, name, default=""):
    m = re.search(rf"^  {name}: (.*)$", asset, re.M)
    v = m.group(1).strip() if m else default
    if v[:1] == "'" and v[-1:] == "'":
        v = v[1:-1].replace("''", "'")
    elif v[:1] == '"' and v[-1:] == '"':
        v = json.loads(v)
    return v

guids = {re.search(r"guid: (\w+)", text(n)).group(1): n[:-5] for n in FILES if n.endswith(".png.meta")}

items = {}
for n in sorted(FILES):
    if n.startswith(P + "ScriptableObjects/Items/") and n.endswith(".asset"):
        a = text(n)
        i, icon = field(a, "id"), re.search(r"guid: (\w+)", field(a, "icon"))
        size = re.search(r"x: (\d+), y: (\d+)", field(a, "size", "{x: 1, y: 1}"))
        items[i] = {"n": field(a, "displayName"), "c": CATEGORY[int(field(a, "category", "0"))], "r": RARITY[int(field(a, "rarity", "0"))], "w": int(size[1]), "h": int(size[2]),
                    "s": max(1, int(field(a, "maxStack", "1"))), "v": int(field(a, "sellValue", "0"))}
        if icon and icon[1] in guids:
            save(guids[icon[1]], f"items/{i}.webp", (112, 112))
        else:
            print("no picture:", i)

cosmetics = {}
for n in sorted(FILES):
    if n.startswith(P + "ScriptableObjects/Cosmetics/") and n.endswith(".asset"):
        a = text(n)
        cosmetics[field(a, "id")] = {"n": field(a, "displayName"), "r": RARITY[int(field(a, "rarity", "0"))]}
buildings = {field(a, "id"): field(a, "displayName") for a in (text(n) for n in sorted(FILES) if n.startswith(P + "ScriptableObjects/Base/Buildings/") and n.endswith(".asset"))}

upgradable = re.findall(r'"(\w+)"', re.search(r"Upgradable = \{([^}]*)\}", text(P + "Scripts/BaseBuilding/BuildingLevels.cs"))[1])
src = text(P + "Scripts/Raid/RaidMaps.cs")
maps = []
for part in re.split(r"new RaidMap\s*\{", src)[1:]:
    get = lambda rx: (re.search(rx, part) or [None, ""])[1]
    pin = re.search(r"Pin = new UnityEngine\.Vector2\(([\d.]+)f, ([\d.]+)f\)", part)
    maps.append({"id": get(r'Id = "(\w+)"'), "n": get(r'Name = "([^"]+)"'), "s": get(r'Short = "([^"]+)"'), "level": int(get(r"UnlockLevel = (\d+)") or 1), "x": float(pin[1]), "y": float(pin[2]),
                 "boss": get(r'Boss = "([^"]+)"'), "open": bool(re.search(r"\bScene = ", part))})
crates = {m[0]: {"n": m[1], "t": m[2]} for m in re.findall(r'Id = "(\w+)", Name = "([^"]+)", Blurb = "([^"]+)"', text(P + "Scripts/Economy/Crates.cs"))}
code = text(P + "Scripts/Profile/Perks.cs")
const = dict(re.findall(r'(\w+) = "(\w+)"', code))
perks = {const[k]: {"n": n, "t": t} for k, n, t in re.findall(r'new Perk\((\w+), "([^"]+)", "([^"]+)"', code)}
code = text(P + "Scripts/Loot/StorageCases.cs")
const = dict(re.findall(r'(\w+) = "(\w+)"', code))
cases = {const[k]: {"n": n} for k, n in re.findall(r'new StorageCaseDefinition\((\w+), "([^"]+)"', code)}
skins = {"founder": {"n": "Founder"}, "glacier": {"n": "Glacier"}}
founder = re.search(r'FounderSkin = "(\w+)"', "\n".join(text(n) for n in FILES if n.endswith("StoreBundles.cs")))[1]
skins = {founder: {"n": "Founder"}, "glacier": {"n": "Glacier"}}
assert len(items) > 300 and len(maps) >= 12 and len(crates) == 8 and len(perks) == 7 and len(cases) == 3, (len(items), len(maps), len(crates), len(perks), len(cases))

UI = P + "Resources/UI/"
save(UI + "logo.png", "logo.webp", (720, 440), 90)
save(P + "UI/AppIcon/app_icon.png", "app.webp", (96, 96))
save(UI + "splash.jpg", "splash.webp", (1920, 1080), 78)
save(UI + "world_map.png", "world.webp", (1600, 900), 80)
for m in maps:
    if UI + f"map_{m['id']}.png" in FILES:
        save(UI + f"map_{m['id']}.png", f"maps/{m['id']}.webp", (480, 270), 76)
        m["art"] = True
for f in ["panel_window", "panel_card", "panel_inset", "btn_primary", "btn_primary_pressed", "btn_secondary", "btn_secondary_pressed", "btn_danger", "btn_danger_pressed", "profile_card",
          "slot_common", "slot_uncommon", "slot_rare", "slot_epic", "slot_legendary"]:
    save(UI + f + ".png", f"ui/{f}.webp", (1024, 1024), 92)
wanted = """ui_flag ui_person ui_profile ui_mail ui_gift ui_settings ui_gear ui_lock ui_info ui_look ui_storage ui_coin ui_crystal ui_xp ui_level ui_keyring ui_build ui_build_time ui_upgrade ui_hammer ui_shop ui_crate
 ui_check ui_close ui_learn raid_skull raid_extract raid_kills raid_loot raid_timer raid_inventory event_alarm event_mystery event_people set_sound npc_gatekeeper quest_boss quest_raids quest_streak quest_handin act_reset act_rename act_drop
 act_craft act_store act_talk act_done act_claim perk_xp perk_trader stat_health stat_damage slot_head slot_body slot_feet slot_backpack slot_weapon slot_optic slot_muzzle tab_all weather_storm set_about"""
icons = set(wanted.split()) | {f"crate_{c}" for c in crates} | {f"bld_{b}" for b in buildings} | set(cosmetics) | {"case_junk", "case_ammo", "case_medical"}
for i in sorted(icons):
    if P + f"Resources/Icons/{i}.png" in FILES:
        save(P + f"Resources/Icons/{i}.png", f"icons/{i}.webp", (96, 96))
    else:
        print("no icon:", i)
for n in FILES:
    if n.startswith(P + "Resources/Portraits/") and n.endswith(".png"):
        save(n, f"portraits/{Path(n).stem}.webp", (256, 256))
for job in jobs:
    job.result()
font = TTFont(io.BytesIO(raw(UI + "BebasNeue-Regular.ttf")))
font.flavor = "woff2"
(OUT / "fonts").mkdir(parents=True, exist_ok=True)
font.save(OUT / "fonts" / "bebas.woff2")
(OUT / "fonts" / "BebasNeue-OFL.txt").write_bytes(raw(UI + "BebasNeue-OFL.txt"))

camp = re.search(r"CampPin = new UnityEngine\.Vector2\(([\d.]+)f, ([\d.]+)f\)", src)
catalog = {"camp": {"x": float(camp[1]), "y": float(camp[2])}, "items": items, "cosmetics": cosmetics, "buildings": buildings, "upgradable": upgradable, "maps": maps, "crates": crates, "perks": perks, "cases": cases, "skins": skins}
(OUT / "catalog.json").write_text(json.dumps(catalog, ensure_ascii=False, separators=(",", ":")), encoding="utf-8", newline="\n")

goods = {"ITEM": {k: v["n"] for k, v in items.items() if v["c"] != "quest"}, "COSMETIC": cosmetics, "CRATE": crates, "PERK": perks, "CASE": cases, "WEAPON_SKIN": skins}
lines = ["// Written by ../admin/export.py, do not edit. What a letter may carry: kind -> id -> name.", "const GOODS: { [kind: string]: { [id: string]: string } } = {"]
for kind, things in goods.items():
    lines.append(f"    {kind}: {{")
    lines += [f"        {json.dumps(k)}: {json.dumps(v if isinstance(v, str) else v['n'], ensure_ascii=False)}," for k, v in sorted(things.items())]
    lines.append("    },")
lines += ["};", "const MAP_IDS = " + json.dumps([m["id"] for m in maps]) + ";", "const BUILDING_IDS = " + json.dumps(upgradable) + ";", ""]
(HERE / ".." / "server" / "src" / "items.ts").write_text("\n".join(lines), encoding="utf-8", newline="\n")
print(len(items), "items,", len(maps), "maps,", sum(f.stat().st_size for f in OUT.rglob("*") if f.is_file()) // 1024, "KB")
