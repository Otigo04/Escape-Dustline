"""Schreibt nur die laufenden Tiere neu (Cat, Dog, Hen), deren Beine an Anim_Leg_* hängen. Die Modelle stehen in
kit2/life.py; make_suburbs_props.py und make_suburbs_life.py bauen dieselben.

    /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup --python tools/blender/make_suburbs_animals.py
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
os.environ["DUSTLINE_ROOT"] = os.path.dirname(os.path.dirname(HERE))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import make_suburbs_kit as kit  # noqa: E402
from kit2 import life, overrides  # noqa: E402

kit.lp.PRE_EXPORT = overrides.compact
for build in (life.cat, life.dog, life.hen):
    kit.lp.reset()
    kit.export(build())
kit.lp.reset()
