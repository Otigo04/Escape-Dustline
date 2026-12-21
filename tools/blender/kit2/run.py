"""kit2-Prüflauf ohne Fenster: baut alle Props einer Familie alt und neu, prüft den Vertrag, rendert das Vergleichsblatt.

    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/kit2/run.py -- --family vehicles

Optionen: --family <name> (kit2/<name>.py) oder --family-file <pfad.py>; --only a,b (nur diese Schlüssel);
--no-render (nur JSON); --out <ordner> (Standard docs/devlog/props-kit2). Schreibt <out>/<familie>.json und .png.
Exit-Code 1, wenn ein Prop den Vertrag bricht.

Alt = Originalfunktion aus make_suburbs_props.py, make_suburbs_life.py oder make_valeria_kit.py, geladen ohne
build_all(), ohne Override-Haken, ohne lp.reset() und ohne Export. Bei Funktionen mit Argumenten (car(...)) werden die
Aufrufe aus build_all() aufgezeichnet: jeder Aufruf ist ein eigener Fall (Car_Kombi, Car_Small, ...).
Schlüssel ohne alte Funktion sind neue Props: nur Budget und Ursprung werden geprüft, gerendert wird nur neu.
"""
import argparse
import importlib
import importlib.util
import inspect
import json
import os
import sys
import types

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
PROJ = os.path.dirname(os.path.dirname(TOOLS))
if TOOLS not in sys.path:
    sys.path.insert(0, TOOLS)
os.environ.setdefault("DUSTLINE_ROOT", PROJ)

if __name__ == "__main__":
    sys.modules.setdefault("kit2.run", sys.modules[__name__])  # Familien, die kit2.run importieren, teilen den Cache

SCRIPTS = ("make_suburbs_props.py", "make_suburbs_life.py", "make_valeria_kit.py")
DEFAULT_BUDGET = 600
_cache = {}


def _same_file(fn, path):
    code = getattr(fn, "__code__", None)
    return code is not None and os.path.realpath(code.co_filename) == os.path.realpath(path)


def load_script(fname):
    """Namensraum eines make_*-Skripts ohne build_all()-Aufruf, Haken aus, Export aus, lp.reset() wirkungslos."""
    if fname in _cache:
        return _cache[fname]
    path = os.path.join(TOOLS, fname)
    lines = open(path).read().rstrip().split("\n")
    if lines[-1].strip() == "build_all()":
        lines = lines[:-1]
    ns = {"__file__": path, "__name__": "kit2_old_" + fname[:-3], "KIT2_OVERRIDES": False, "KIT_EXPORT": False}
    exec(compile("\n".join(lines), path, "exec"), ns)
    lp = ns["lp"]
    proxy = types.SimpleNamespace(**{k: getattr(lp, k) for k in dir(lp) if not k.startswith("__")})
    proxy.reset = lambda: None
    proxy.export_fbx = lambda *a, **k: None
    ns["lp"] = proxy
    ns["export"] = lambda root: None
    _cache[fname] = ns
    return ns


def old(fname, name):
    """Originalfunktion (z. B. für Tests: PROPS = {"bush": run.old("make_suburbs_props.py", "bush")})."""
    ns = load_script(fname)
    if isinstance(ns.get("PROPS"), list):
        for f in ns["PROPS"]:
            if f.__name__ == name:
                return f
    return ns[name]


def find_old(key):
    """(skript, art, funktion) für einen Familien-Schlüssel. art: 'life' (fn(r)) oder 'single' (fn(*args))."""
    hits = []
    for fname in SCRIPTS:
        ns = load_script(fname)
        if isinstance(ns.get("PROPS"), list):
            for f in ns["PROPS"]:
                if f.__name__ == key:
                    hits.append((fname, "life", f))
        elif inspect.isfunction(ns.get(key)) and _same_file(ns[key], ns["__file__"]) and key != "build_all":
            hits.append((fname, "single", ns[key]))
    return hits


def record_calls(fname, key):
    """Argumente aller Aufrufe von key in build_all() des Skripts (alle anderen Funktionen sind dabei stumm)."""
    ns = load_script(fname)
    saved, calls = {}, []
    for name, f in list(ns.items()):
        if inspect.isfunction(f) and _same_file(f, ns["__file__"]) and name != "build_all":
            saved[name] = f
            ns[name] = lambda *a, **k: None
    ns[key] = lambda *a, **k: calls.append((a, k))
    try:
        ns["build_all"]()
    finally:
        ns.update(saved)
    return calls


def _life_builder(name, fn):
    import lp

    def build():
        r = lp.empty(name)
        fn(r)
        return r
    return build


def load_family(args):
    if args.family_file:
        path = os.path.abspath(args.family_file)
        name = os.path.splitext(os.path.basename(path))[0]
        spec = importlib.util.spec_from_file_location("kit2_family_" + name, path)
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        return name, mod
    mod = importlib.import_module("kit2." + args.family)
    return args.family, mod


def cases_for(mod):
    """[(fall_name, schlüssel, alt_builder oder None, neu_builder, hinweise)]"""
    out = []
    add_to = getattr(mod, "ADD_TO", None) or {}
    for key, new_fn in mod.PROPS.items():
        hits = find_old(key)
        notes = []
        if len(hits) > 1:
            notes.append("key found in " + ", ".join(h[0] for h in hits) + ", checked against the first")
        if not hits:
            life = add_to.get(key) == "make_suburbs_life" or any(
                p.default is p.empty and p.kind in (p.POSITIONAL_ONLY, p.POSITIONAL_OR_KEYWORD)
                for p in inspect.signature(new_fn).parameters.values())
            out.append((key, key, None, _life_builder(key, new_fn) if life else new_fn, notes + ["new prop"]))
            continue
        fname, kind, old_fn = hits[0]
        if kind == "life":
            out.append((key, key, _life_builder(key, old_fn), _life_builder(key, new_fn), notes))
            continue
        calls = record_calls(fname, key) or [((), {})]
        for a, k in calls:
            out.append((None, key, (lambda f=old_fn, a=a, k=k: f(*a, **k)), (lambda f=new_fn, a=a, k=k: f(*a, **k)), notes))
    return out


def main(argv):
    ap = argparse.ArgumentParser()
    ap.add_argument("--family")
    ap.add_argument("--family-file")
    ap.add_argument("--only", default="")
    ap.add_argument("--no-render", action="store_true")
    ap.add_argument("--out", default=os.path.join(PROJ, "docs", "devlog", "props-kit2"))
    args = ap.parse_args(argv)
    if not (args.family or args.family_file):
        ap.error("--family oder --family-file fehlt")
    import style
    style.ACTIVE = True
    import lp
    lp.reset()
    from kit2 import contract
    fam, mod = load_family(args)
    budget = getattr(mod, "BUDGET", None) or {}
    only = {s for s in args.only.split(",") if s}
    results, pairs = [], []
    for case, key, old_b, new_b, notes in cases_for(mod):
        if only and key not in only and (case or "") not in only:
            continue
        name_box = {}

        def old_named(b=old_b):
            pre = set(bpy.data.objects)
            r = b()
            if r is None:
                r = next(o for o in bpy.data.objects if o not in pre and o.parent is None)
            name_box["n"] = contract.base(r.name)
            return r
        try:
            res = contract.check(case or key, old_named if old_b else None, new_b,
                                 budget.get(case or key, DEFAULT_BUDGET), keep=not args.no_render)
        except Exception as e:  # ein kaputtes Prop soll den Lauf nicht abbrechen
            import traceback
            traceback.print_exc()
            results.append(dict(name=case or key, key=key, ok=False, errors=[f"exception: {e!r}"], warnings=[]))
            continue
        if case is None:
            res["name"] = name_box.get("n", key)
            b = budget.get(res["name"])
            if b is not None and b != res["budget"]:
                res["budget"] = b
                res["errors"] = [e for e in res["errors"] if not e.startswith("budget:")]
                if res["tris_new"] > b:
                    res["errors"].append(f"budget: {res['tris_new']} tris > {b}")
                res["ok"] = not res["errors"]
        res["key"] = key
        res["warnings"] = notes + res["warnings"]
        roots = res.pop("roots", None)
        results.append(res)
        if roots:
            title = f"{res['name']}  {res.get('tris_old') or '-'} > {res['tris_new']} tris  {'OK' if res['ok'] else 'FAIL'}"
            pairs.append((title, roots[0], roots[1], res["ok"]))
        print(f"[{'OK' if res['ok'] else 'FAIL'}] {res['name']}: tris {res.get('tris_old')} -> {res['tris_new']}"
              f" size {res.get('size_old')} -> {res['size_new']}" + ("" if res["ok"] else "  " + " | ".join(res["errors"])))
    os.makedirs(args.out, exist_ok=True)
    summary = dict(family=fam, ok=all(r["ok"] for r in results), count=len(results),
                   failed=[r["name"] for r in results if not r["ok"]], props=results)
    jpath = os.path.join(args.out, fam + ".json")
    with open(jpath, "w") as f:
        json.dump(summary, f, indent=1, ensure_ascii=False)
    print("json", jpath)
    if pairs and not args.no_render:
        contract.sheet(pairs, os.path.join(args.out, fam + ".png"))
    print(f"KIT2 {fam}: {len(results) - len(summary['failed'])}/{len(results)} ok")
    return 0 if summary["ok"] else 1


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    code = main(argv)
    sys.stdout.flush()
    if bpy.app.background:
        sys.exit(code)
