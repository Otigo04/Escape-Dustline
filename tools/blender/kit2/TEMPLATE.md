# kit2 family module (template)

One file per family: `tools/blender/kit2/<family>.py` (e.g. `vehicles.py`). Rules: plan `docs/superpowers/plans/2026-12-21-prop-kit-neu.md` (Global Constraints) and spec section A.

```python
import lp
from kit2 import bev
from kit2.bev import mat, box, cyl, prism, blob, patch, loft, seg, grp

# make_suburbs_props / make_valeria_kit: same name and same arguments as the old function.
# Build and RETURN the root. No lp.reset(), no export (the hook adds both).
def car(name, w, d, h, paint, wreck=False):
    r = lp.empty(name)
    box("Body", (w, 0.75, d), (0, 0.75, 0), mat("paint_" + name, paint), r, bevel=0.03)
    box("COL_Car", (w, h, d), (0, h / 2, 0), mat("col", "#FF00FF"), r, bevel=0)  # keep every COL_*/Anim_*/Light/... child
    return r

# make_suburbs_life: same name as the @prop function, signature fn(r), build into r. Return nothing.
def Wreck_Burned(r):
    ...

PROPS = {"car": car, "Wreck_Burned": Wreck_Burned}
BUDGET = {"car": 1200, "Car_Van": 1200}   # optional, by key or by root name; default 600 (house/landmark 3000)
ADD_TO = {"Wall_Garden": "make_suburbs_life"}  # optional: new props (also listed in PROPS), appended by the hook
```

Conventions (`bev.py` docstring has the details):
- Unity coordinates: x right, y up, z front (+z). Sizes as (x, height, z). Rotations as Unity Euler `rot=(x, y, z)` or `rot_y`.
- Origin = centre of the footprint on the ground. Same root name as before.
- Footprint x/z within ±10 %, height within ±15 % of the old prop.
- Keep all special children with the same name and type: `COL_*` (collision boxes), `Anim_*` (pivot empty via `grp()`, mesh below), `Light` (empty via `lp.empty`), `Crown*`, `Wing_*`, `Deco_Roof*`.
- Flat materials only, through `mat(key, hex)`. Bevel 1 to 4 cm, 2 to 3 tones per material group (`tone=` or several `mat`s), signs of wear.
- `parent` is always required. Do not call `lp.reset()` or export anything.
- Blender only headless, never through the MCP in Orhan's open Blender.

Check (builds old and new, writes `docs/devlog/props-kit2/<family>.json` and `.png`, exit code 1 on a contract break):

```
/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/kit2/run.py -- --family <family>
```

Options: `--only car,Bush` (keys or root names), `--no-render`, `--out <dir>`, `--family-file <path>` (scratch file outside kit2).
For functions with arguments (`car`) every call in the old `build_all()` becomes its own case (Car_Kombi, Car_Small, ...).
A key without an old function counts as a new prop: only budget and origin are checked.
In the real scripts the hook `kit2.overrides.apply(globals())` swaps in every family automatically; export with
`KIT_EXPORT=False` in the exec globals (or `DUSTLINE_KIT_EXPORT=0`) builds without writing FBX.
