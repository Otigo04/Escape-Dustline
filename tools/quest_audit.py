#!/usr/bin/env python3
"""Checks every quest in Resources/Quests against the real sources of the game, without Unity.

    python tools/quest_audit.py            prints the problems, exit code 1 if there are any
    python tools/quest_audit.py --lines    the stories (quests.lines.json) per person, with the level every step opens at
    python tools/quest_audit.py --list     one line per quest as well (level it opens at, maps, what it asks for)

What it reads: the quest files, QuestData.cs (fields, kinds, conditions), RaidMaps.cs, the layouts (containers, exits),
the item, loot, container, enemy and trader assets, TraderRanks.cs. The rules of Tests/EditMode/QuestContentTests that
need no Unity are here too, so a quest can be checked while it is written.
"""
import glob
import json
import math
import os
import re
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "_Project")
CODE = os.path.join(ROOT, "Scripts")
NUM = r"(-?[\d.]+)f?"
problems, notes = [], []


def read(*path):
    with open(os.path.join(ROOT, *path), encoding="utf-8-sig") as f:
        return f.read()


def bad(where, what):
    problems.append(f"{where}: {what}")


def strings(text):
    return re.findall(r'"([^"]*)"', text)


# ----- the game's data -----

guids = {}  # guid -> asset path
for meta in glob.glob(os.path.join(ROOT, "ScriptableObjects", "**", "*.asset.meta"), recursive=True):
    with open(meta, encoding="utf-8") as f:
        guids[re.search(r"guid: (\w+)", f.read()).group(1)] = meta[:-5]


def asset(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def field(text, name, default="0"):
    m = re.search(rf"^  {name}: (.*)$", text, re.M)
    return m.group(1).strip().strip('"') if m else default


def refs(text):
    return [guids[g] for g in re.findall(r"guid: (\w+)", text) if g in guids]


items, by_path = {}, {}
for guid in re.findall(r"guid: (\w+), type: 2", read("Resources", "ItemCatalog.asset")):
    if guid not in guids:
        continue
    text = asset(guids[guid])
    item = dict(id=field(text, "id"), category=int(field(text, "category")), sell=int(field(text, "sellValue")),
                buy=int(field(text, "buyPrice")), slot=int(field(text, "equipSlot")), heal=float(field(text, "healAmount")),
                effect=float(field(text, "effectSeconds")), size=field(text, "size"))
    mods = re.search(r"^  modifiers:\n((?:    .*\n)+)", text, re.M)
    item["effect"] = item["effect"] > 0 and item["slot"] == 0 and mods and any(float(v) != 0 for v in re.findall(r": (-?[\d.]+)", mods.group(1)))
    items[item["id"]] = by_path[guids[guid]] = item
QUEST = 8  # ItemCategory.Quest

planned = dict((m[0], int(m[1])) for m in re.findall(r'\("(\w+)", "[^"]*", "[^"]*", (\d+)\)', read("Scripts", "Economy", "EconomyContent.cs")))
# what is not built yet, but stands in a plan with everything it needs: the builder only has to run
recipes = {m for m in re.findall(r'new Recipe\("\w+", Workshop\.\w+, "(\w+)"', read("Scripts", "Economy", "ForgeRecipes.cs"))}
blueprints = {m[0]: dict(teaches=m[1], sell=int(m[2]), forge=m[3], level=int(m[4])) for m in re.findall(
    r'Plan\("(\w+)", "\w+", "(\w+)", "[^"]*", Rarity\.\w+, (\d+), \d+, Workshop\.(\w+), (\d+),', read("Scripts", "Economy", "BlueprintPlan.cs"))}
if len(blueprints) != len(re.findall(r'^            Plan\("', read("Scripts", "Economy", "BlueprintPlan.cs"), re.M)):
    bad("BlueprintPlan.cs", "written in a new way, fix the pattern here")
cosmetics = set(re.findall(r"^  id: (\S+)", "\n".join(asset(p) for p in guids.values() if os.sep + "Cosmetics" + os.sep in os.path.normpath(p)), re.M))

maps = {}
for block in re.split(r"new RaidMap\s*\{", read("Scripts", "Raid", "RaidMaps.cs"))[1:]:
    def val(name, rx=r"(\d+)"):
        m = re.search(rf"\b{name} = {rx}", block)
        return m.group(1) if m else None
    boss = val("Boss", r'"([^"]*)"') or ""
    maps[val("Id", '"([^"]*)"')] = dict(
        level=int(val("UnlockLevel") or 1), quest=val("UnlockQuest", '"([^"]*)"'), scene=val("Scene", r"([\w.]+)"),
        enemies=int(val("EnemiesMin") or 0), waves="Reinforcements = false" not in block, minutes=float(val("Minutes", NUM) or 0),
        bosses=[b.strip().lower().replace(" ", "_") for b in boss.split(",")])

LAYOUT = dict(valeria="Valeria", suburbs="Suburbs", fields="Harvest", industrial="Industrial", depot="Depot", quarry="Quarry",
              oldtown="OldTown", forest="Forest", checkpoint="Checkpoint", harbor="Harbor", mine="Mine")
houses = {m[0]: (float(m[1]) + float(m[3]) / 2, float(m[2]) + 7) for m in
          re.findall(rf'new House\("(\w+)", {NUM}, {NUM}, {NUM}', read("Scripts", "Raid", "OldTown", "OldTownPlan.cs"))}
doors = [tuple(map(float, m)) for m in re.findall(rf"Vector3\({NUM}, {NUM}, {NUM}\)",
         re.search(r"HourDoors = \{(.*?)\};", read("Scripts", "Raid", "OldTown", "OldTownPlan.cs"), re.S).group(1))]
sections = {m[0]: (-23.0, (float(m[1]) + float(m[2])) / 2) for m in
            re.findall(rf'new Section\("(\w+)", [\w.]+, {NUM}, {NUM}', read("Scripts", "Raid", "Checkpoint", "CheckpointPlan.cs"))}


def layout(map_id):
    return "\n".join(asset(p) for p in sorted(glob.glob(os.path.join(CODE, "Raid", "Maps", LAYOUT[map_id] + "Layout*.cs"))))


marks = {m[0]: tuple(map(float, m[1:])) for m in
         re.findall(rf'new Landmark\("(\w+)", [\w.]+, "\w+", {NUM}, {NUM}, {NUM}', layout("checkpoint"))}


def containers(map_id):
    """kind, x, z, level of every container that is there in each raid"""
    if not layout(map_id):  # not built yet
        return []
    body = re.search(r"\bContainers\s*=(?!>).*?\n        \};|\bContainers =>.*?\n        \};", layout(map_id), re.S).group(0)
    found = []
    if map_id == "industrial":
        for m in re.finditer(rf'Kind = "(\w+)".*?Vector2\({NUM}, {NUM}\), Floor = (\d)([^}}]*)', body):
            if "Variant" not in m.group(5):
                found.append((m.group(1), float(m.group(2)), float(m.group(3)), int(m.group(4))))
        return found
    for m in re.finditer(r"\b(new ContainerSpot|[CHWV])\(([^()]*)\)", body):
        how, args = m.group(1), [a.strip() for a in m.group(2).split(",")]
        names = [a.strip('"') for a in args if a.startswith('"')]
        numbers = [float(a[:-1]) if a.endswith("f") else float(a) for a in args if re.fullmatch(r"-?[\d.]+f?", a)]
        if how == "H" and map_id == "oldtown":  # model, house, level, x, z
            x, z = houses[names[1]]
            found.append((names[0], x + numbers[1], z + numbers[2], int(numbers[0])))
        elif how == "V":  # model, door, right, behind
            x, _, z = doors[int(numbers[0])]
            found.append((names[0], x + numbers[1], z + numbers[2], 0))
        elif how == "W":  # section, model, x, z, level
            x, z = sections[names[0]]
            found.append((names[1], x + numbers[0], z + numbers[1], int(numbers[2]) if len(numbers) > 2 else 0))
        elif how == "H":  # house, model, x, z, turned with the house
            cx, cz, yaw = marks[names[0]]
            a = math.radians(yaw)
            x, z = numbers[0], numbers[1]
            found.append((names[1], cx + x * math.cos(a) + z * math.sin(a), cz - x * math.sin(a) + z * math.cos(a), 0))
        elif len(names) > 1 or "variant:" in m.group(2):  # only in raids that roll this variant
            continue
        else:
            found.append((names[0], numbers[0], numbers[1], int(numbers[3]) if map_id == "checkpoint" and len(numbers) > 3 else None))
    return found


boxes = {m: containers(m) for m in LAYOUT}
for m, found in boxes.items():
    if len(found) < 15:
        bad(f"map {m}", f"only {len(found)} containers read, the layout is written in a new way: fix containers() here")

exits = {m: [(float(a), float(b), rule, float(after or 0)) for a, b, rule, after in re.findall(
    rf'new Exit\([^,]+, "[^"]+", {NUM}, {NUM}, ExitRule\.(\w+)(?:, {NUM})?', layout(m))] for m in LAYOUT}

# item -> lowest player level at which it can be found or bought
obtainable = {}


def obtain(path, level):
    if path in by_path:
        i = by_path[path]["id"]
        obtainable[i] = min(level, obtainable.get(i, 999))


def entries(text):
    return [guids[g] for g, w in re.findall(r"item: \{fileID: \d+, guid: (\w+), type: 2\}\n    weight: ([\d.]+)", text) if float(w) > 0 and g in guids]


for m, found in boxes.items():
    for kind in {c[0] for c in found}:
        path = os.path.join(ROOT, "ScriptableObjects", "Containers", f"Container_{kind}.asset")
        if not os.path.exists(path):
            bad(f"map {m}", f"container {kind} has no asset")
            continue
        text = asset(path)
        table = refs(field(text, "table"))
        for path in entries(asset(table[0])) if table else []:
            obtain(path, maps[m]["level"])
        guaranteed = re.search(r"^  guaranteed:(.*?)^  \w", text, re.M | re.S)
        for path in refs(guaranteed.group(1)) if guaranteed else []:
            obtain(path, maps[m]["level"])

gates = {m[0]: [int(n) for n in m[1].split(",")] for m in re.findall(r'\{ "(\w+)", new\[\] \{ ([\d, ]+) \} \}', read("Scripts", "Trading", "TraderRanks.cs"))}
ranks, sold = {}, {}
for path in glob.glob(os.path.join(ROOT, "ScriptableObjects", "Trading", "Stock_*.asset")):
    text = asset(path)
    trader = field(text, "id")
    split = re.split(r"^  - title: ", re.search(r"^  ranks:\n(.*?)^  [a-z]", text + "\n  z", re.M | re.S).group(1), flags=re.M)[1:]
    ranks[trader] = [int(re.search(r"minLevel: (\d+)", r).group(1)) or gates[trader][i] for i, r in enumerate(split)]
    sold[trader] = set()
    for i, r in enumerate(split):
        for item in refs(re.search(r"^    items:(.*?)^    quests:", r, re.M | re.S).group(1)):
            if item in by_path and by_path[item]["buy"] > 0:
                sold[trader].add(by_path[item]["id"])
                obtain(item, ranks[trader][i])
    barters = re.search(r"^  barters:\n(.*)", text, re.M | re.S)
    for deal in re.split(r"^  - item: ", barters.group(1), flags=re.M)[1:] if barters else []:
        level = max(1, int(re.search(r"^    level: (\d+)", deal, re.M).group(1)))
        for item in refs(deal.split("\n")[0]):
            obtain(item, ranks[trader][min(level, len(ranks[trader])) - 1])

enemy_bosses = {field(asset(p), "displayName").lower().replace(" ", "_") for p in guids.values()
                if os.path.basename(p).startswith("Enemy_") and field(asset(p), "rank") == "2"}

# ----- the quest code -----

data = read("Scripts", "Quests", "QuestData.cs")
fields = {}
for name, body in re.findall(r"public class (\w+)\s*\{(.*?)\n    \}", data, re.S):
    fields[name] = set(re.findall(r"public (?!static|const|override)[\w<>]+ (\w+)(?: = [^;]+)?;", body))


def table(name):
    body = re.search(rf"string\[\] {name} = \{{(.*?)\}}", data, re.S).group(1)
    consts = dict(re.findall(r'const string (\w+) = "([^"]*)"', data))
    return [t.strip('"') if t.startswith('"') else consts[t] for t in re.findall(r'"[^"]*"|\w+', body)]


KINDS, CONDS, TARGETS, BOSSES, STATES, GIVERS = (table(n) for n in ("All", "Conditions", "Targets", "Bosses", "States", "Givers"))
XP = dict((a, int(b)) for a, b in re.findall(r'case "(\w+)": return (\d+);', data))
RAID = [k for k in KINDS if k not in ("HANDIN", "DELIVER", "STATE")]

# work with a button (QuestActions): the words, and the longest that fits on it
ACTIONS = re.findall(r'\{ (?:"(\w+)"|Put), new Verb\("(\w+)"', read("Scripts", "Quests", "QuestActions.cs"))
ACTIONS = {word or "place": button for word, button in ACTIONS}
for word, button in ACTIONS.items():
    if len(button) > 10:
        bad(f"action {word}", "too long for the button")

LANDINGS = re.findall(r'new Landing\("(\w+)"', read("Scripts", "Raid", "Harbor", "HarborPlan.cs"))
# where a condition can come true, and what the raid director asks for it
ONLY = dict(in_wheat="fields", storm="fields", ring_stands="fields", on_train="depot", the_415="depot", on_sled="forest", last_gondola="forest",
            on_ropeway="quarry", on_roof="oldtown", bell_rings="oldtown", rode_tram="oldtown", visa="checkpoint", rode_belt="checkpoint",
            alarm="checkpoint", no_alarm="checkpoint", crossed_line="checkpoint", wall_gun="checkpoint",
            on_boat="harbor", harpoon="harbor", drowned="harbor", fish_net="harbor", tank_burst="harbor", lamp_lit="harbor")
hooks = re.findall(r"public static Func<[\w, ]+> (\w+);", read("Scripts", "Quests", "QuestRaidDirector.cs"))
raid_code = "\n".join(asset(p) for p in glob.glob(os.path.join(CODE, "Raid", "**", "*.cs"), recursive=True))
for hook in hooks:
    if not re.search(rf"QuestRaidDirector\.{hook} = (?!null)", raid_code):
        bad(f"QuestRaidDirector.{hook}", "no map sets it, its condition never comes true")


def heeds(kind, cond):  # QuestKinds.Heeds
    raids = kind in ("STREAK", "RAIDS")
    if cond == "ring_stands": return kind == "BOSS"
    if cond in ("the_415", "last_gondola", "rode_tram"): return kind == "EXTRACT"
    if cond in ("visa", "rode_belt", "alarm", "no_alarm", "crossed_line", "tank_burst", "lamp_lit") or cond.startswith("landed:"): return kind == "EXTRACT" or raids
    if cond in ("wall_gun", "harpoon", "drowned", "fish_net"): return kind == "KILL" or raids
    if cond.startswith(("blasts:", "bells:")): return kind in ("KILL", "BOSS", "VISIT", "EXTRACT") or raids
    if cond in ("on_sled", "on_ropeway", "on_boat"): return kind in ("KILL", "VISIT") or raids
    if cond == "bell_rings": return kind in ("KILL", "BOSS", "VISIT") or raids
    if cond in ("on_train", "on_roof"): return kind in ("KILL", "VISIT", "SEARCH") or raids
    if kind in ("KILL", "BOSS"): return True
    if cond == "storm" and kind in ("VISIT", "SEARCH") or cond == "in_wheat" and kind == "VISIT": return True
    raid = cond in ("night", "day") or cond.startswith("wear:")
    return (raid or not cond.startswith("buff:")) if raids else raid and kind in ("VISIT", "SEARCH", "EXTRACT")


# ----- the quests -----

quests, places, order, lines = {}, {}, [], []
for path in sorted(glob.glob(os.path.join(ROOT, "Resources", "Quests", "*.json"))):
    name = os.path.basename(path)
    if not os.path.exists(path + ".meta"):
        bad(name, "no .meta file")
    try:
        pack = json.loads(asset(path))
    except ValueError as e:
        bad(name, f"not valid JSON: {e}")
        continue
    for p in pack.get("places", []):
        if p["id"] in places:
            bad(name, f"place {p['id']} comes twice")
        places[p["id"]] = p
    for q in pack.get("quests", []):
        if q["id"] in quests:
            bad(name, f"quest {q['id']} comes twice")
        quests[q["id"]] = q
        order.append(q)
    lines += pack.get("lines", [])


def known(where, thing, cls):
    for key in thing:
        if key not in fields[cls]:
            bad(where, f"field '{key}' is not in {cls}, Unity drops it silently")


# the stories: every step waits for the one before it (QuestPack.Link)
in_line = {}
for line in lines:
    w = f"line {line.get('id')}"
    known(w, line, "Storyline")
    if not line.get("name") or len(line["name"]) > 24:
        bad(w, "no name, or one that does not fit beside the dots (24 letters)")
    # the detour to a boss is a line of its own
    if not 3 <= len(line.get("quests", [])) <= 12 and line["id"] not in ("mara_mungel", "mara_paulingo", "mara_lampman"):
        bad(w, f"{len(line.get('quests', []))} quests, a story has 3 to 12")
    for i, step in enumerate(line.get("quests", [])):
        q = quests.get(step)
        if not q:
            bad(w, f"unknown quest {step}")
            continue
        if q["giver"] != line["giver"]:
            bad(w, f"{step} is the quest of {q['giver']}")
        if q.get("secret"):
            bad(w, f"{step} is secret, those are found")
        if step in in_line:
            bad(w, f"{step} stands in {in_line[step]} already")
        in_line[step] = line["id"]
        if i and line["quests"][i - 1] not in q.setdefault("after", []):
            q["after"].append(line["quests"][i - 1])
for key in ("id", "name"):
    for value in {l.get(key) for l in lines}:
        if sum(l.get(key) == value for l in lines) > 1:
            bad(f"line {value}", f"the {key} belongs to two lines")
for q in order:
    if not q.get("secret") and q["id"] not in in_line:
        bad(q["id"], "stands in no line (quests.lines.json)")
for giver in GIVERS:
    if not os.path.exists(os.path.join(ROOT, "Resources", "Portraits", ("elder" if giver == "mara" else giver) + ".png")):
        bad(giver, "gives quests and has no portrait")
    if not any(l["giver"] == giver and not quests.get(l["quests"][0], {}).get("after") and quests.get(l["quests"][0], {}).get("level", 0) <= 1 for l in lines):
        bad(giver, "has no story that can start at once")


def objectives(q):
    return q.get("objectives", []) + [o for c in q.get("choices", []) for o in c.get("objectives", [])]


def rewards(q):
    return [q.get("reward", {})] + [c.get("reward", {}) for c in q.get("choices", [])]


def before(q, seen=()):
    """every quest that has to be done first"""
    out = set()
    for a in q.get("after", []):
        if a in quests and a not in seen:
            out |= {a} | before(quests[a], seen + (a,))
    return out


def rank_of(q):
    return q.get("rank") or max(1, q.get("chapter", 0))


def offered(q):
    level = max([1, q.get("level", 0)] + [quests[a].get("level", 0) for a in before(q)])
    for other in [q] + [quests[a] for a in before(q)]:
        if other["giver"] != "mara" and other["giver"] in ranks:
            level = max(level, ranks[other["giver"]][min(rank_of(other), len(ranks[other["giver"]])) - 1])
    return level


def inside(p, x, z):
    if p.get("w") and p.get("d"):
        return abs(x - p["x"]) <= p["w"] / 2 and abs(z - p["z"]) <= p["d"] / 2
    return math.hypot(x - p["x"], z - p["z"]) <= p.get("r", 4)


for p in places.values():
    known(f"place {p['id']}", p, "QuestPlace")
    if p["map"] not in LAYOUT:
        bad(f"place {p['id']}", f"map '{p['map']}' is not playable")
    if not p.get("name"):
        bad(f"place {p['id']}", "no name")
    spot = re.search(rf'new (?:QuestSpot|Place)\("{p["id"]}", {NUM}, {NUM}', layout(p["map"])) if p["map"] in LAYOUT else None
    if spot and (float(spot.group(1)), float(spot.group(2))) != (p["x"], p["z"]):
        bad(f"place {p['id']}", f"lies at {p['x']}, {p['z']}, the layout says {spot.group(1)}, {spot.group(2)}")


# where an objective can be done: its own maps, its places, the boss, the condition, the quest
def where_of(q, o):
    spots = [s for s in o.get("places", []) + [o.get("place")] if s]
    found = set(o.get("maps") or q.get("maps") or LAYOUT)
    if spots:
        found = {places[s]["map"] for s in spots if s in places} & (set(o["maps"]) if o.get("maps") else set(LAYOUT))
    for c in o.get("cond", []):
        only = ONLY.get(c) or ("quarry" if c.startswith("blasts:") else "oldtown" if c.startswith("bells:") else "harbor" if c.startswith("landed:") else None)
        if only:
            found &= {only}
    if o["kind"] == "BOSS" and o.get("target") not in (None, "", "any"):
        found &= {m for m in LAYOUT if o["target"] in maps[m]["bosses"]}
    return found


def earliest(o):
    """seconds into the raid until the exit or the moment an objective waits for is there"""
    at = 0
    for c in o.get("cond", []):
        if c == "the_415": at = max(at, 255)
        if c == "last_gondola": at = max(at, 180)
        if c.startswith("bells:"): at = max(at, 180 + 240 * (int(c[6:]) - 1))
        if c == "bell_rings": at = max(at, 180)
    p = places.get(o.get("place"))
    if p and o["kind"] == "EXTRACT":
        for x, z, rule, after in exits.get(p["map"], []):
            if inside(p, x, z):
                at = max(at, after, 420 if rule == "TwoBells" else 0)
    return at


def check_objective(q, o, w):
    known(w, o, "QuestObjective")
    kind, count, cond = o.get("kind"), o.get("count", 1), o.get("cond", [])
    if kind not in KINDS:
        return bad(w, f"unknown kind {kind}")
    w = f"{w} {kind}"
    if count < 1:
        bad(w, "count below 1")
    if o.get("min_kills") and kind not in ("STREAK", "RAIDS"):
        bad(w, "min_kills is only looked at for STREAK and RAIDS")
    by_hand = kind == "PLACE" or kind == "VISIT" and o.get("action")
    if o.get("hold") and (kind != "VISIT" or by_hand):
        bad(w, "hold is only looked at for VISIT without an action")
    if o.get("action") and (kind not in ("VISIT", "PLACE") or o["action"] not in ACTIONS):
        bad(w, f"action '{o['action']}' is unknown (QuestActions) or not looked at")
    if o.get("thing") and (kind != "VISIT" or not o.get("action")):
        bad(w, "thing is only looked at for VISIT with an action")
    if by_hand and {"on_train", "on_sled", "on_ropeway", "on_boat", "bell_rings"} & set(cond):
        bad(w, "15 seconds of work do not fit on something that moves or into the stroke of the clock")
    if by_hand and q.get("secret"):
        bad(w, "a button would give the secret away")
    if o.get("place") and kind not in ("VISIT", "PLACE", "SEARCH", "KILL", "STREAK", "RAIDS", "EXTRACT"):
        bad(w, "place is not looked at")
    if o.get("places") and kind not in ("FETCH", "SEARCH"):
        bad(w, "places is only looked at for FETCH and SEARCH")
    for m in o.get("maps", []):
        if m not in LAYOUT or not maps[m]["scene"]:
            bad(w, f"map '{m}' is not playable")
        elif q.get("maps") and m not in q["maps"] and set(o["maps"]).isdisjoint(q["maps"]):
            bad(w, f"counts on {o['maps']}, the quest names {q['maps']}")
    for s in o.get("places", []) + ([o["place"]] if o.get("place") else []):
        if s not in places:
            bad(w, f"unknown place '{s}'")
        elif o.get("maps") and places[s]["map"] not in o["maps"] or q.get("maps") and places[s]["map"] not in q["maps"]:
            bad(w, f"place '{s}' lies on {places[s]['map']}")

    slots = []
    for c in cond:
        if c not in CONDS and not re.fullmatch(r"(weapon|wear|buff):\w+|dist:[\d.]+|blasts:[1-4]|bells:[1-5]|landed:(" + "|".join(LANDINGS) + ")", c):
            bad(w, f"unknown condition {c}")
        elif not heeds(kind, c):
            bad(w, f"condition {c} is never looked at")
        prefix, _, named = c.partition(":")
        if prefix in ("weapon", "wear", "buff"):
            i = items.get(named)
            if not i or named not in obtainable:
                bad(w, f"{c}: the item {'neither drops nor is sold' if i else 'does not exist'}")
            elif prefix == "weapon" and i["slot"] != 1 or prefix == "wear" and i["slot"] in (0, 1) or prefix == "buff" and not i["effect"]:
                bad(w, f"{c}: the wrong kind of item")
            elif prefix == "wear":
                slots.append(i["slot"])
    if len(slots) != len(set(slots)):
        bad(w, "two pieces of gear for one slot")
    if {"night", "day"} <= set(cond) or {"alarm", "no_alarm"} <= set(cond):
        bad(w, "conditions that exclude each other")

    here = where_of(q, o)
    if kind in RAID and not here:
        bad(w, "cannot be done on any map: place, boss, condition and maps do not fit together")
        return
    level = offered(q)
    if kind in RAID and min(maps[m]["level"] for m in here) > level:
        bad(w, f"offered at level {level}, its map opens at {min(maps[m]['level'] for m in here)}")
    for m in here if len(here) == 1 else []:
        if maps[m]["quest"] and maps[m]["quest"] not in before(q):
            bad(w, f"{m} only opens after {maps[m]['quest']}, which the quest does not wait for")

    # as many as one raid has
    crowd = max(maps[m]["enemies"] + (6 if maps[m]["waves"] else 0) for m in here) if here else 0
    if kind in ("STREAK", "RAIDS") and o.get("min_kills", 0) > crowd:
        bad(w, f"{o['min_kills']} kills in a raid, the map has {crowd}")
    if q.get("one_raid"):
        most = dict(KILL=crowd, BOSS=1, VISIT=1, EXTRACT=1, RAIDS=1, STREAK=0).get(kind)
        if most is not None and count > most:
            bad(w, f"{count} in one raid, possible are {most}")
        limit = q.get("raid_minutes", 0) * 60
        if limit and earliest(o) + 30 > limit:
            bad(w, f"has to be done within {limit} s, but is first possible after {earliest(o)} s")

    if kind in ("FETCH", "HANDIN", "DELIVER", "PLACE", "USE"):
        i = items.get(o.get("item"))
        issued = sum(g.get("count", 1) for g in q.get("issue", []) if g["item"] == o.get("item"))
        fetched = any(f["kind"] == "FETCH" and f.get("item") == o.get("item") for f in objectives(q))
        if not i:
            return bad(w, f"item '{o.get('item')}' is not in the game")
        if kind == "FETCH":
            if i["category"] != QUEST:
                bad(w, f"{i['id']} is no quest item")
            if len(o.get("places", [])) < min(count, 4):
                bad(w, "fewer places than pieces")
            for s in o.get("places", []):
                p = places.get(s)
                if p and not any(math.hypot(x - p["x"], z - p["z"]) < 9 and (level is None or level == p.get("floor", level))
                                 for _, x, z, level in boxes[p["map"]]):
                    bad(w, f"no container near {s} to hide it in")
        elif kind == "HANDIN" and i["category"] == QUEST:
            bad(w, "quest items are delivered, not handed in")
        elif i["category"] == QUEST:
            if not issued and not fetched:
                bad(w, f"nobody hands out {i['id']}")
        elif i["id"] not in obtainable:
            bad(w, f"{i['id']} neither drops nor is sold")
        elif not issued and obtainable[i["id"]] > level:
            bad(w, f"{i['id']} comes at level {obtainable[i['id']]}, the quest at {level}")
        if kind == "USE" and not (i["heal"] > 0 or i["effect"]):
            bad(w, f"{i['id']} cannot be used")
    if kind in ("VISIT", "PLACE") and not o.get("place"):
        bad(w, "no place")
    if kind == "BOSS" and o.get("target", "") not in BOSSES:
        bad(w, f"unknown boss {o.get('target')}")
    if kind in ("KILL", "STREAK", "RAIDS") and o.get("target", "") not in TARGETS:
        bad(w, f"unknown target {o.get('target')}")
    if kind == "STATE" and o.get("item") not in STATES:
        bad(w, f"unknown state {o.get('item')}")
    if kind == "SEARCH":
        want = o.get("container", "")
        if want != "body":
            for m in here:
                spots = [s for s in o.get("places", []) + [o.get("place")] if s in places]
                fit = [c for c in boxes[m] if want.lower() in c[0].replace("_", "").lower() and (not spots or any(inside(places[s], c[1], c[2]) for s in spots))]
                if not fit:
                    # the falcon caches are no layout containers, the director puts them there
                    if m == "quarry" and spots and all(s.startswith("k_cache") for s in spots):
                        continue
                    if len(here) == 1:
                        bad(w, f"no {want or 'container'} there on {m}")
                elif q.get("one_raid") and len(fit) < count:
                    bad(w, f"{count} in one raid, there are {len(fit)}")


INCOME = dict(industrial=1500, checkpoint=1200, mine=1100, forest=1000, oldtown=900, harbor=850, quarry=800, suburbs=650, fields=650, depot=650, valeria=250)


def raids(o):  # QuestContentTests.Raids
    kind, n, cond = o["kind"], o.get("count", 1), o.get("cond", [])
    if kind == "KILL":
        return n / 2 if "storm" in cond else n / {"elite": 4, "raider": 7}.get(o.get("target"), 9) * (1.5 if cond else 1)
    if kind == "SEARCH":
        return n if o.get("places") else n / (2.5 if o.get("container") else 8)
    return {"BOSS": 1.5 * n, "STREAK": n, "RAIDS": n, "EXTRACT": n, "FETCH": .5, "VISIT": .5, "PLACE": .5, "USE": n / 4, "HEAL": n / 4}.get(kind, 0)


def without_function(item):
    """why a reward would be of no use to the player, or None"""
    if item in blueprints:
        teaches = blueprints[item]["teaches"]
        if teaches not in items:
            return f"teaches {teaches}, which is not in the game"
        return None if teaches in recipes else f"teaches {teaches}, no forge makes it (ForgeRecipes)"
    if item not in items:
        return "is only planned, the player would wait for it for good" if item in planned else "is not in the game"
    if item.startswith("bp_"):
        return "is a blueprint that teaches nothing (BlueprintPlan)"
    return "is a quest item, it has no use after the quest" if items[item]["category"] == QUEST else None


def check_reward(q, w):
    for r in rewards(q):
        known(w, r, "QuestReward")
        if r.get("xp_tier") and r["xp_tier"] not in XP:
            bad(w, f"unknown XP tier {r['xp_tier']}")
        for i in r.get("items", []):
            useless = without_function(i["item"])
            if useless:
                bad(w, f"reward item '{i['item']}' {useless}")
        for d in r.get("deals", []):
            if d["trader"] not in ranks or d["item"] not in items:
                bad(w, f"deal {d['trader']}:{d['item']} does not exist")
        if r.get("cosmetic") and r["cosmetic"] not in cosmetics:
            notes.append(f"{w}: cosmetic {r['cosmetic']} is not in the game yet")

    sell = lambda i: items[i]["sell"] if i in items else blueprints[i]["sell"] if i in blueprints else 0
    asked = objectives(q)
    paid = q.get("reward", {}).get("coins", 0) + max([c.get("reward", {}).get("coins", 0) for c in q.get("choices", [])] + [0]) + \
        sum(sell(i["item"]) * i.get("count", 1) for i in q.get("reward", {}).get("items", []))
    work, goods = sum(map(raids, asked)), sum(sell(o["item"]) * o.get("count", 1) for o in asked if o["kind"] == "HANDIN")
    if q.get("final") or q["id"] == "Q-MAIN-5-01" or work <= 0 and goods <= 0:
        return
    used = [m for o in asked for m in (o.get("maps", []) if o.get("maps") or o.get("place") not in places else [places[o["place"]]["map"]])] or list(LAYOUT)
    income = max([INCOME[m] for m in used if maps[m]["level"] <= offered(q)] + [0])
    worth = goods * 1.5 + (max(1, work) * income if work > 0 else 0)
    if paid > worth:
        bad(w, f"pays {paid} for work worth {worth:.0f}")
    if q["giver"] != "mara" and asked and not q.get("choices") and all(o["kind"] == "HANDIN" for o in asked) and paid > goods * 1.5:
        bad(w, f"pays {paid} for goods worth {goods}")


# a story goes forward: a step that opens at a lower level than the one before it stands in the wrong place
def own_level(q):
    level = max([1, q.get("level", 0)] + [maps[m]["level"] for m in q.get("maps", []) if m in maps])
    return max(level, ranks[q["giver"]][min(rank_of(q), len(ranks[q["giver"]])) - 1]) if q["giver"] in ranks else level


for line in lines:
    # a talk or a hand-in without a level or a map of its own simply follows the one before
    steps = [quests[s] for s in line["quests"] if s in quests and (quests[s]["giver"] in ranks or quests[s].get("level") or quests[s].get("maps"))]
    for a, b in zip(steps, steps[1:]):
        if own_level(b) < own_level(a):
            bad(f"line {line['id']}", f"{b['id']} (level {own_level(b)}) stands after {a['id']} (level {own_level(a)})")

for b, plan in blueprints.items():
    if without_function(b):
        bad(f"blueprint {b}", without_function(b))
    if not 1 <= plan["level"] <= 10:
        bad(f"blueprint {b}", f"asks for forge level {plan['level']}")

titles, names = {}, {}
flags = {f for q in order for r in rewards(q) for f in r.get("flags", [])}
for q in order:
    w = q["id"]
    known(w, q, "QuestDef")
    if q.get("giver") not in GIVERS:
        bad(w, f"unknown giver {q.get('giver')}")
        continue
    if not re.fullmatch(r"Q-(QM|WD|AD|SD|MAIN|SEC|IND)-\d+(-\d+)?", q["id"]):
        bad(w, "the id is not in the form of the others")
    if q["giver"] != "mara" and rank_of(q) > len(ranks[q["giver"]]):
        bad(w, f"the trader has no rank {rank_of(q)}")
    if q["giver"] == "mara" and not q.get("act"):
        bad(w, "a story quest needs an act")
    if q.get("raid_minutes") and not q.get("one_raid"):
        bad(w, "raid_minutes without one_raid")

    for text in ("name", "offer", "turnin"):
        if not q.get(text, "").strip() and not ((q.get("secret") or q.get("auto") or q.get("choices")) and text != "name"):
            bad(w, f"no text for '{text}'")
    for text in [q.get("offer", ""), q.get("turnin", "")] + [c.get(k, "") for c in q.get("choices", []) for k in ("label", "reply", "turnin")]:
        if re.search(r"[äöüß„“–—]", text):
            bad(w, "German letters or typographic signs in an English text")

    for a in q.get("after", []):
        if a not in quests:
            bad(w, f"waits for unknown quest {a}")
        elif a == w or w in before(quests[a]):
            bad(w, f"waits for itself ({a})")
        else:
            missing = [m for m in quests[a].get("maps", []) if m not in LAYOUT]
            if missing:
                bad(w, f"waits for {a}, whose map {missing} is not playable")
    for m in q.get("maps", []):
        if m not in LAYOUT or not maps[m]["scene"]:
            bad(w, f"map '{m}' is not playable")
        elif max(1, q.get("level", 0)) < maps[m]["level"]:
            bad(w, f"level {q.get('level', 0)}, but {m} opens at {maps[m]['level']}")

    choices = q.get("choices", [])
    if len(choices) == 1 or len({c.get("id") for c in choices}) != len(choices):
        bad(w, "a choice needs two or more options with their own ids")
    for c in choices:
        known(w, c, "QuestChoice")
        if not c.get("label") or not (c.get("reply") or c.get("turnin") or q.get("turnin")):
            bad(w, f"choice {c.get('id')} has no text")
    for line in q.get("turnin_if", []):
        if line["flag"] not in flags:
            bad(w, f"no quest sets the flag {line['flag']}")
    if not objectives(q) and not choices and not q.get("reward"):
        bad(w, "asks for nothing and gives nothing")

    # what is asked for twice in one quest is counted twice from one piece
    for base in [q.get("objectives", [])] + [q.get("objectives", []) + c.get("objectives", []) for c in choices]:
        for kind, key in (("HANDIN", "item"), ("FETCH", "item"), ("PLACE", "place"), ("VISIT", "place")):
            seen = [(o.get(key), o.get("item"), tuple(o.get("cond", []))) for o in base if o.get("kind") == kind]
            if len(seen) != len(set(seen)):
                bad(w, f"{kind} asks for the same thing twice")
    for g in q.get("issue", []):
        if g["item"] not in items:
            bad(w, f"hands out unknown item {g['item']}")
        elif not any(o["kind"] in ("PLACE", "DELIVER") and o.get("item") == g["item"] for o in objectives(q)):
            bad(w, f"hands out {g['item']}, nobody needs it")
    for o in objectives(q):
        check_objective(q, o, w)
    check_reward(q, w)
    for r in rewards(q):
        if r.get("title"):
            if r["title"] in titles:
                bad(w, f"title '{r['title']}' is already the one of {titles[r['title']]}")
            titles[r["title"]] = w
    names.setdefault(q.get("name"), []).append(w)

for name, ids in names.items():
    if len(ids) > 1:
        notes.append(f"the name '{name}' belongs to {', '.join(ids)}")
for b in BOSSES:
    if b not in ("", "any") and (b not in enemy_bosses or not any(b in maps[m]["bosses"] for m in LAYOUT)):
        bad(f"boss {b}", "no enemy or no map has it")
crystals = sum(q.get("reward", {}).get("crystals", 0) + max([c.get("reward", {}).get("crystals", 0) for c in q.get("choices", [])] + [0]) for q in order)
cap = int(re.search(r"CrystalCap = (\d+)", read("Scripts", "Quests", "QuestPack.cs")).group(1))
if crystals > cap:
    bad("crystals", f"{crystals} from quests, allowed are {cap}")
used_items = {o.get("item") for q in order for o in objectives(q)} | {g["item"] for q in order for g in q.get("issue", [])}
for i in items.values():
    if i["category"] == QUEST and i["id"] not in used_items:
        bad(f"quest item {i['id']}", "no quest uses it")

if "--lines" in sys.argv:
    for giver in GIVERS:
        for line in [l for l in lines if l["giver"] == giver]:
            print(f"{giver:14} {line['name']:24} " + " > ".join(f"{quests[s]['name']} ({offered(quests[s])})" for s in line["quests"]))
if "--list" in sys.argv:
    for q in order:
        print(f"{offered(q):3} {q['id']:14} {','.join(q.get('maps', [])) or '-':22} {q['name']}: " +
              "; ".join(f"{o['kind']} {o.get('count', 1)} {o.get('item') or o.get('target') or o.get('place') or ''} {' '.join(o.get('cond', []))}".strip() for o in objectives(q)))
for line in notes:
    print("note   ", line)
for line in problems:
    print("PROBLEM", line)
print(f"{len(order)} quests in {len(lines)} lines, {len(places)} places, {len(items)} items, {crystals} of {cap} crystals: {len(problems)} problems")
sys.exit(1 if problems else 0)
