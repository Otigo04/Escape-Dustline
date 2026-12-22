#!/usr/bin/env python3
"""Writes Assets/_Project/Scripts/Raid/Maps/QuarryMeasures.cs from docs/devlog/quarry/kit_*.json: the size of every model and
the boxes it stands on (its COL_ parts near the ground, without the floors). Run again after the models were exported anew,
then look at the plan (tools/quarry_plan.sh): walls may have moved."""
import glob, json, math, os
here = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
models = {}
for path in sorted(glob.glob(here + "/docs/devlog/quarry/kit_*.json")):
    models.update(json.load(open(path, encoding="utf-8"))["models"])
# walked on, not into
FLOORS = ("COL_Ramp", "COL_Deck", "COL_Floor", "COL_Platform")
# the most a turned box is cut into slices, so its corners do not count as wall
SLICES = 6
f = lambda v: f"{round(v, 2) + 0:g}f"


def boxes(m):
    for c in m["children"]:
        if not c["name"].startswith("COL_") or c["at"][1] - c["size"][1] / 2 > 1.9 or c["name"].startswith(FLOORS):
            continue
        x, z, w, d = c["at"][0], c["at"][2], c["size"][0], c["size"][2]
        a = math.radians((c.get("rot_y") or 0) % 180)
        if min(a, math.pi - a) < math.radians(3):
            yield x, z, w, d
        elif abs(a - math.pi / 2) < math.radians(3):
            yield x, z, d, w
        else:
            n = max(1, min(SLICES, round(max(w, d) / max(min(w, d), .3))))
            long_x = w >= d
            length, thick = max(w, d), min(w, d)
            ux, uz = (math.cos(a), -math.sin(a)) if long_x else (math.sin(a), math.cos(a))
            part = length / n
            for i in range(n):
                t = (i + .5) * part - length / 2
                yield x + ux * t, z + uz * t, abs(ux) * part + abs(uz) * thick, abs(uz) * part + abs(ux) * thick


rows = []
for name, m in sorted(models.items()):
    if not m.get("size"):
        continue
    w, h, d = m["size"]
    rects = "".join(f", {f(x)}, {f(z)}, {f(bw)}, {f(bd)}" for x, z, bw, bd in boxes(m))
    rows.append(f'            Add("{name}", {f(w)}, {f(d)}, {f(h)}{rects});')
open(here + "/Assets/_Project/Scripts/Raid/Maps/QuarryMeasures.cs", "w", encoding="utf-8", newline="\n").write("""using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/quarry_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes it stands on (x, z, width, depth). Whoever has none is walked through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryMeasures
    {
        public readonly struct Model
        {
            public readonly Vector3 Size;
            public readonly Rect[] Boxes;

            public Model(Vector3 size, Rect[] boxes)
            {
                Size = size;
                Boxes = boxes;
            }
        }

        public static readonly Dictionary<string, Model> Models = Make();

        static Dictionary<string, Model> Make()
        {
            var models = new Dictionary<string, Model>();
            void Add(string name, float width, float depth, float height, params float[] boxes)
            {
                var rects = new Rect[boxes.Length / 4];
                for (int i = 0; i < rects.Length; i++)
                    rects[i] = new Rect(boxes[i * 4] - boxes[i * 4 + 2] * 0.5f, boxes[i * 4 + 1] - boxes[i * 4 + 3] * 0.5f, boxes[i * 4 + 2], boxes[i * 4 + 3]);
                models[name] = new Model(new Vector3(width, height, depth), rects);
            }

""" + "\n".join(rows) + """
            return models;
        }
    }
}
""")
print(len(rows), "models")
