"""Override-Haken: neue kit2-Bauten ersetzen gleichnamige alte Funktionen in den make_*-Skripten.

Aufruf direkt vor build_all() in make_suburbs_props.py, make_suburbs_life.py und make_valeria_kit.py:
    kit2.overrides.apply(globals())
Familien = jede kit2/<name>.py außer bev, contract, overrides, run, __init__ (und Dateien mit "_" vorne).
Eine Familie definiert PROPS = {"<AlterName>": fn}:
- make_suburbs_life: Name = Name der @prop-Funktion (= Wurzelname). fn(r) baut in die übergebene Wurzel. Der Eintrag
  in PROPS (Liste) und die globale Funktion werden ersetzt; der __name__ bleibt der alte Name.
- make_suburbs_props / make_valeria_kit: Name = Funktionsname (car, bush, hay_bale ...). fn(*gleiche Argumente) baut
  das Prop und gibt die Wurzel zurück, ohne lp.reset() und ohne Export. Der Haken umhüllt fn mit reset + export.
Optional ADD_TO = {"<NeuerName>": "make_suburbs_life" | "make_suburbs_props" | "make_valeria_kit"} hängt neue Props an
(life: fn(r) in die PROPS-Liste; sonst fn() -> Wurzel, gebaut und exportiert nach dem alten build_all).
Ohne Familien-Dateien ändert apply() nichts. KIT2_OVERRIDES=False in den Exec-Globals schaltet den Haken ab.
"""
import importlib
import inspect
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.dirname(HERE)
SKIP = {"bev", "contract", "overrides", "run", "__init__"}


def family_names():
    return sorted(f[:-3] for f in os.listdir(HERE)
                  if f.endswith(".py") and not f.startswith("_") and f[:-3] not in SKIP)


def load_family(name):
    if TOOLS not in sys.path:
        sys.path.insert(0, TOOLS)
    mod_name = "kit2." + name
    if mod_name in sys.modules:
        return importlib.reload(sys.modules[mod_name])
    return importlib.import_module(mod_name)


def _same_file(fn, g):
    f = g.get("__file__")
    code = getattr(fn, "__code__", None)
    if not f or code is None:
        return code is not None
    return os.path.realpath(code.co_filename) == os.path.realpath(f)


def _named(fn, name):
    def wrapped(r):
        return fn(r)
    wrapped.__name__ = wrapped.__qualname__ = name
    wrapped.__doc__ = fn.__doc__
    wrapped.kit2_new = fn
    return wrapped


def _single(fn, g, name):
    """Hülle für Ein-Prop-Funktionen: Szene leeren, bauen, exportieren (wie die alten Funktionen)."""
    def wrapped(*a, **k):
        g["lp"].reset()
        root = fn(*a, **k)
        if root is None:
            raise RuntimeError(f"kit2: {name} muss die Wurzel zurückgeben")
        g["export"](root)
        return root
    wrapped.__name__ = wrapped.__qualname__ = name
    wrapped.kit2_new = fn
    return wrapped


def apply(g, verbose=True):
    """Ersetzt in g (globals() eines make_*-Skripts) alle Funktionen, die eine kit2-Familie neu baut. Gibt die Liste
    der ersetzten Namen zurück."""
    if not g.get("KIT2_OVERRIDES", True):
        return []
    script = os.path.splitext(os.path.basename(g.get("__file__") or ""))[0]
    life = g.get("PROPS") if isinstance(g.get("PROPS"), list) else None
    done, extra = [], []
    for fam in family_names():
        mod = load_family(fam)
        for key, fn in (getattr(mod, "PROPS", None) or {}).items():
            if life is not None:
                idx = [i for i, f in enumerate(life) if f.__name__ == key]
                if not idx:
                    continue
                w = _named(fn, key)
                for i in idx:
                    life[i] = w
                g[key] = w
                done.append(f"{fam}.{key}")
            elif inspect.isfunction(g.get(key)) and _same_file(g[key], g) and key != "build_all":
                g[key] = _single(fn, g, key)
                done.append(f"{fam}.{key}")
        for key, target in (getattr(mod, "ADD_TO", None) or {}).items():
            if target != script:
                continue
            fn = getattr(mod, "PROPS", {}).get(key) or getattr(mod, key)
            if life is not None:
                life.append(_named(fn, key))
            else:
                extra.append((key, fn))
            done.append(f"{fam}.{key} (new)")
    if extra:
        old_build = g["build_all"]

        def build_all():
            old_build()
            for key, fn in extra:
                g["lp"].reset()
                root = fn()
                if root is None:
                    raise RuntimeError(f"kit2: {key} muss die Wurzel zurückgeben")
                g["export"](root)
            g["lp"].reset()
        g["build_all"] = build_all
    if verbose and done:
        print("kit2 overrides:", ", ".join(done))
    return done
