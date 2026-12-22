#!/usr/bin/env python3
"""Writes Assets/_Project/Scripts/Raid/Maps/DepotMeasures.cs from docs/devlog/depot/kit_*.json: the size of every model and
the boxes it stands on (its COL_ parts near the ground, without the floors). Run again after the models were exported anew."""
import glob, json, os
here = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
models = {}
for path in sorted(glob.glob(here + "/docs/devlog/depot/kit_*.json")):
    models.update(json.load(open(path))["models"])
# walked on, not into
FLOORS = ("COL_Ramp", "COL_Deck", "COL_Platform")
f = lambda v: f"{round(v, 2) + 0:g}f"
rows = []
for name, m in sorted(models.items()):
    w, h, d = m["size"]
    boxes = [c for c in m["children"] if c["name"].startswith("COL_") and c["at"][1] - c["size"][1] / 2 < 1.9 and not c["name"].startswith(FLOORS)]
    turned = any(abs(c.get("rot_y") or 0) > 1 for c in boxes)
    rects = "" if turned else "".join(f", {f(c['at'][0])}, {f(c['at'][2])}, {f(c['size'][0])}, {f(c['size'][2])}" for c in boxes)
    rows.append(f'            Add("{name}", {f(w)}, {f(d)}, {f(h)}{rects});')
open(here + "/Assets/_Project/Scripts/Raid/Maps/DepotMeasures.cs", "w").write("""using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Written by tools/depot_measures.py from the exported models, do not edit: width, depth and height of each, then the
    // boxes it stands on (x, z, width, depth). Whoever has none is walked through, or over.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DepotMeasures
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
