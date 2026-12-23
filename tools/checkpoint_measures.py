#!/usr/bin/env python3
"""Writes Assets/_Project/Scripts/Raid/Maps/CheckpointMeasures.cs from docs/devlog/checkpoint/kit_*.json: the size of every model and
its COL_ boxes with their heights, without the floors one walks on. Run again after models were exported anew, then run the
CheckpointLayoutTests: walls may have moved."""
import glob, json, math, os
here = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
models = {}
for path in sorted(glob.glob(here + "/docs/devlog/checkpoint/kit_*.json")):
    models.update(json.load(open(path, encoding="utf-8"))["models"])
# walked on, not into (the same names as CheckpointBuilder.Walked)
FLOORS = ("COL_Ramp", "COL_Deck", "COL_Floor", "COL_Platform", "COL_Stair", "COL_Step", "COL_Slab", "COL_Roof")
# ... and these are closed bodies all the same (CheckpointBuilder.Solid)
CLOSED = ("COL_Stair_Below", "COL_Stair_Front")
# the most a turned box is cut into slices, so its corners do not count as wall
SLICES = 6
f = lambda v: f"{round(v, 2) + 0:g}f"


def boxes(m):
    for c in m["children"]:
        if not c["name"].startswith("COL_") or c["name"].startswith(FLOORS) and not c["name"].startswith(CLOSED) or "size" not in c:
            continue
        x, y, z = c["at"]
        w, h, d = c["size"]
        low, high = y - h / 2, y + h / 2
        a = math.radians((c.get("rot_y") or 0) % 180)
        if min(a, math.pi - a) < math.radians(3):
            yield x, z, w, d, low, high
        elif abs(a - math.pi / 2) < math.radians(3):
            yield x, z, d, w, low, high
        else:
            n = max(1, min(SLICES, round(max(w, d) / max(min(w, d), .3))))
            length, thick = max(w, d), min(w, d)
            ux, uz = (math.cos(a), -math.sin(a)) if w >= d else (math.sin(a), math.cos(a))
            part = length / n
            for i in range(n):
                t = (i + .5) * part - length / 2
                yield x + ux * t, z + uz * t, abs(ux) * part + abs(uz) * thick, abs(uz) * part + abs(ux) * thick, low, high


rows = []
for name, m in sorted(models.items()):
    if not m.get("size"):
        continue
    w, h, d = m["size"]
    rects = "".join(", " + ", ".join(f(v) for v in b) for b in boxes(m))
    rows.append(f'            Add("{name}", {f(w)}, {f(d)}, {f(h)}{rects});')
open(here + "/Assets/_Project/Scripts/Raid/Maps/CheckpointMeasures.cs", "w", encoding="utf-8", newline="\n").write("""using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/checkpoint_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes that stand in the way (x, z, width, depth, from which height, to which height). Whoever has none is walked
    // through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheckpointMeasures
    {
        public readonly struct Solid
        {
            public readonly Rect Area;
            public readonly float Low, High;

            public Solid(Rect area, float low, float high)
            {
                Area = area;
                Low = low;
                High = high;
            }
        }

        public readonly struct Model
        {
            public readonly Vector3 Size;
            public readonly Solid[] Boxes;

            public Model(Vector3 size, Solid[] boxes)
            {
                Size = size;
                Boxes = boxes;
            }
        }

        public static readonly Dictionary<string, Model> Models = Make();

        static Dictionary<string, Model> Make()
        {
            var models = new Dictionary<string, Model>();
            void Add(string name, float width, float depth, float height, params float[] b)
            {
                var solids = new Solid[b.Length / 6];
                for (int i = 0; i < solids.Length; i++)
                    solids[i] = new Solid(new Rect(b[i * 6] - b[i * 6 + 2] * 0.5f, b[i * 6 + 1] - b[i * 6 + 3] * 0.5f, b[i * 6 + 2], b[i * 6 + 3]), b[i * 6 + 4], b[i * 6 + 5]);
                models[name] = new Model(new Vector3(width, height, depth), solids);
            }

""" + "\n".join(rows) + """
            return models;
        }
    }
}
""")
print(len(rows), "models")
