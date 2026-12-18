"""Stilschalter für die Gebäude-, Hub- und Deko-Skripte (make_buildings.py, make_hub.py, make_items.py ...).

Mit ACTIVE = True werden die bestehenden Bauteile im neuen Look erzeugt, ohne die Baupläne zu ändern:
- Farben verwittert: weniger Sättigung, etwas dunkler, leicht warm (Lichter und Glas bleiben).
- Facetten: flache Schattierung und ein kleiner Versatz der Vertices (1 cm), außer an Böden.
Das Modul wird von lp.py gelesen und beim Neuladen von lp/props nicht zurückgesetzt. Setzen vor dem Ausführen der Skripte:
    import style; style.ACTIVE = True
"""
import colorsys
import random

ACTIVE = False
SATURATION = 0.74
VALUE = 0.86
WARM = 0.006          # Farbton in Richtung Orange schieben
JITTER = 0.010        # Meter
KEEP = ("Glow", "Glass", "Gold", "Silver")
# gezielte Ersatzfarben für die auffälligsten Spielzeug-Töne: Putz wird abgenutzter Lehm, Orange wird Rost
OVERRIDE = {
    "Mat_Plaster": "#B3A383", "Mat_PlasterDark": "#8E7F63",
    "Mat_Orange": "#A9602F", "Mat_Brick": "#8A4F3B", "Mat_BrickDark": "#683A2D",
    "Mat_Concrete": "#8B887F", "Mat_Tile": "#7A776F", "Mat_TileDark": "#5E5C56",
    "Mat_Cloth": "#BCAE90", "Mat_Canvas": "#B09E75",
    # Holz dunkler als die Erde des Bauplatzes (#9E7A54), sonst verschwinden Bänke und Kisten auf dem Boden
    "Mat_Wood": "#6E4B2F", "Mat_WoodDark": "#44301F", "Mat_WoodLight": "#8E6A42",
    "Mat_Metal": "#7D7B76", "Mat_MetalDark": "#504D49", "Mat_Steel": "#6E8478",
}


def color(name, hex_value):
    """Gibt die verwitterte Farbe zurück (oder die Originalfarbe, wenn der Stil aus ist)."""
    if not ACTIVE or any(k in name for k in KEEP):
        return hex_value
    if name in OVERRIDE:
        hex_value = OVERRIDE[name]
    h = hex_value.lstrip('#')
    r, g, b = (int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4))
    hh, ss, vv = colorsys.rgb_to_hsv(r, g, b)
    # Hue Richtung Orange (0.07) ziehen, aber nur ein kleines Stück
    delta = (0.07 - hh + 0.5) % 1.0 - 0.5
    hh = (hh + max(-WARM, min(WARM, delta))) % 1.0
    r, g, b = colorsys.hsv_to_rgb(hh, ss * SATURATION, vv * VALUE)
    return "#%02X%02X%02X" % (round(r * 255), round(g * 255), round(b * 255))


def finish(objects, seed=5):
    """Flache Schattierung und kleiner Vertex-Versatz für alle Meshes der Objekte (und ihrer Kinder)."""
    if not ACTIVE:
        return
    rng = random.Random(seed)
    stack = list(objects)
    while stack:
        o = stack.pop()
        stack.extend(o.children)
        if o.type != 'MESH':
            continue
        me = o.data
        for p in me.polygons:
            p.use_smooth = False
        if o.name.startswith("Floor") or JITTER <= 0:
            continue
        # kleine Teile (Items, Griffe) bekommen weniger Versatz: höchstens 12 % ihrer kleinsten Abmessung
        dims = sorted(o.dimensions)
        jit = min(JITTER, 0.12 * dims[0]) if dims[0] > 0 else 0.0
        if jit <= 0:
            continue
        # gleicher Versatz für Vertices an derselben Stelle, damit keine Löcher entstehen
        cache = {}
        for v in me.vertices:
            key = (round(v.co.x, 4), round(v.co.y, 4), round(v.co.z, 4))
            if key not in cache:
                cache[key] = (rng.uniform(-jit, jit), rng.uniform(-jit, jit), rng.uniform(-jit, jit))
            dx, dy, dz = cache[key]
            v.co.x += dx
            v.co.y += dy
            v.co.z += dz
        me.update()
