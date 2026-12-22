"""Sichtbare Ausrüstung am Charakter v5: Helme, Westen, Stiefel. Wird von char5.py geladen und mit nach Character.fbx geschrieben.

Jedes Teil ist ein einziges Mesh an einem Knochen (mehrere Farben = mehrere Slots, CharacterBake macht daraus wieder einen Draw Call).
Namen: Gear_<Slot>_<Look>, gehört ein Look zu mehreren Knochen, folgt __<Knochen>: Gear_Vest_Heavy, Gear_Vest_Heavy__Pelvis,
auch einzeln abnehmbare Stücke: Gear_Vest_Heavy__ShoulderL ...
Welcher Gegenstand welchen Look trägt, steht in Scripts/Character/GearLooks.cs. Dort steht auch, welche Körperteile (Stiefel,
Knieschoner, Schulterkappen) unter der Ausrüstung verschwinden.
Lesbar aus der Spielkamera (50 Grad von oben, 15 m): jede Stufe hat eine eigene Silhouette und eine eigene Hauptfarbe.
"""
import math
import random
import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

COLORS = {
    # Schrott: Leder und drei Sorten Blech
    "GearLeather": "#6B4A30", "GearLeatherDark": "#4A3322", "GearTin": "#9A9C98", "GearTinDark": "#6E716F", "GearRust": "#9C5631",
    # Arbeit
    "GearYellow": "#E0A92E", "GearYellowDark": "#B9821F", "GearLamp": "#F6E7B0", "GearRubber": "#2A2B2D",
    # Polizei
    "GearNavy": "#2F4468", "GearNavyDark": "#212F49", "GearReflex": "#D9DEDC",
    # Militär
    "GearOlive": "#4C5A34", "GearOliveDark": "#343D26", "GearTan": "#BFA46C",
    # schwer
    "GearSteel": "#4A5058", "GearSteelDark": "#31353B", "GearSteelEdge": "#7F8790", "GearRed": "#A5352B",
    # Riot
    # neue Looks: die Hauptfarbe setzt der Gegenstand (GearLooks.Tint: Main und MainDark), der Rest bleibt
    "GearMain": "#8A7A5C", "GearMainDark": "#5E533F", "GearCross": "#B23A30", "GearGlow": "#7BE08A", "GearVolt": "#5FE3FF", "GearLeaf": "#7F8C45",
    "GearVisorBlue": "#8FC7DA", "GearSole": "#D8D2C4", "GearTeal": "#3E7F7B", "GearOrange": "#D9722E",
}


def build(m, lp, arm, attach, prism, block, blob, HC):
    c = {k: lp.mat("Mat_" + k, v, 0.85, 0.0) for k, v in COLORS.items()}
    c["dark"] = m["dark"]
    rad = math.radians

    def part(name, bone, loc, pieces):
        """pieces: (bmesh, Farbe, Ort, Drehung in Grad, Versatz der Ecken). Alles in Figurkoordinaten."""
        slots, out = [], bmesh.new()
        rnd = random.Random(name)
        for piece in pieces:
            bm, color, at = piece[:3]
            rot = piece[3] if len(piece) > 3 else (0, 0, 0)
            jitter = piece[4] if len(piece) > 4 else 0.003
            if color not in slots:
                slots.append(color)
            for v in bm.verts:
                v.co += Vector([rnd.uniform(-jitter, jitter) for _ in range(3)])
            bm.transform(Matrix.Translation(Vector(at) - Vector(loc)) @ Euler([rad(a) for a in rot]).to_matrix().to_4x4())
            for f in bm.faces:
                f.material_index = slots.index(color)
            tmp = bpy.data.meshes.new("tmp")
            bm.to_mesh(tmp)
            bm.free()
            out.from_mesh(tmp)
            bpy.data.meshes.remove(tmp)
        me = bpy.data.meshes.new(name)
        out.to_mesh(me)
        out.free()
        for s in slots:
            me.materials.append(c[s])
        for p in me.polygons:
            p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        bpy.context.collection.objects.link(ob)
        ob.location = loc
        return attach(ob, bone)

    H = lambda dx=0, dy=0, dz=0: (HC[0] + dx, HC[1] + dy, HC[2] + dz)

    def dome(radius, scale, cut, seed, subdiv=2):
        bm = blob(radius, scale, seed, 0.012, cut_below=cut, subdiv=subdiv)
        # unten schließen, damit man von schräg nicht hineinsieht
        edges = [e for e in bm.edges if e.is_boundary]
        if edges:
            bmesh.ops.holes_fill(bm, edges=edges)
        return bm

    def rib(radius, scale):
        """Rippe über der Kuppel: eine flach gedrückte Kugel, die ringsum gleich weit heraussteht."""
        return blob(radius, scale, 5, 0.0, cut_below=0.03, subdiv=2)

    def on_dome(size, color, center, radius, azimuth, elevation, spin=0.0):
        """Blech, das flach auf einer Kuppel liegt. azimuth 0 = vorn, 90 = links."""
        a, e = rad(azimuth), rad(elevation)
        n = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
        turn = n.to_track_quat('Z', 'Y').to_matrix() @ Matrix.Rotation(rad(spin), 3, 'Z')
        return (block(size[0], size[1], size[2], 0.92, 0.006), color, Vector(center) + n * radius, [math.degrees(v) for v in turn.to_euler()], 0.0)

    def visor(radius, height, front, back):
        """Gebogene Scheibe: der vordere Teil eines Zylinderrings."""
        bm = bmesh.new()
        steps, rings = 6, []
        for i in range(steps + 1):
            a = rad(-front + 2 * front * i / steps)
            x, y = math.sin(a), -math.cos(a) * 1.06
            rings.append([bm.verts.new((x * r, y * r, z)) for r, z in ((radius, 0), (radius, height), (radius - back, height), (radius - back, 0))])
        for p, q in zip(rings, rings[1:]):
            for j in range(4):
                bm.faces.new((p[j], q[j], q[(j + 1) % 4], p[(j + 1) % 4]))
        bm.faces.new(rings[0])
        bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return bm

    def rivets(points, color, size=0.022):
        return [(block(size, size, size, 0.8), color, p, (0, 0, 0), 0.0) for p in points]

    # ---------------- Helme ----------------
    # Bauhelm: gelbe Kuppel, breite Krempe, Mittelrippe, Stirnlampe
    part("Gear_Helm_Work", "Head", HC, [
        (dome(0.252, (1.0, 1.06, 0.92), -0.02, 201), "GearYellow", H(0, 0.012, 0.075)),
        (prism(10, 0.292, 0.284, 0.028, (1.0, 1.06)), "GearYellowDark", H(0, 0.0, 0.050)),
        (block(0.30, 0.13, 0.026, 0.88, 0.008), "GearYellowDark", H(0, -0.300, 0.052), (6, 0, 0)),
        (rib(0.268, (0.14, 1.05, 0.95)), "GearYellowDark", H(0, 0.012, 0.075), (0, 0, 0), 0.0),
        (rib(0.244, (0.09, 1.03, 0.95)), "GearYellowDark", H(-0.095, 0.012, 0.075), (0, -8, 0), 0.0),
        (rib(0.244, (0.09, 1.03, 0.95)), "GearYellowDark", H(0.095, 0.012, 0.075), (0, 8, 0), 0.0),
        (block(0.110, 0.060, 0.080, 0.9, 0.012), "dark", H(0, -0.262, 0.105)),
        (prism(8, 0.036, 0.036, 0.022), "GearLamp", H(0, -0.290, 0.145), (90, 0, 0), 0.0),
        on_dome((0.080, 0.050, 0.012), "GearTin", H(0, 0.012, 0.075), 0.240, 48, 30, 20),              # abgeplatzter Lack
        on_dome((0.060, 0.040, 0.012), "GearTin", H(0, 0.012, 0.075), 0.240, 200, 34, -15),
    ])
    # Plündererhelm: Topf aus Rostblech, Stahlbänder mit Nieten, Nackenblech, Stachelkamm
    raider = [
        (dome(0.254, (1.0, 1.05, 0.98), -0.055, 211), "GearRust", H(0, 0.012, 0.070)),
        (prism(8, 0.268, 0.266, 0.052, (1.0, 1.05)), "GearTinDark", H(0, 0.010, 0.022)),
        (rib(0.266, (0.15, 1.05, 0.99)), "GearTinDark", H(0, 0.012, 0.070), (0, 0, 0), 0.0),
        (rib(0.264, (1.02, 0.15, 0.99)), "GearTinDark", H(0, 0.012, 0.070), (0, 0, 0), 0.0),
        on_dome((0.150, 0.130, 0.026), "GearTin", H(0, 0.012, 0.070), 0.236, 135, 34, 12),            # Flicken
        on_dome((0.110, 0.090, 0.022), "GearTinDark", H(0, 0.012, 0.070), 0.238, -48, 36, -10),
        (block(0.330, 0.045, 0.130, 1.1, 0.010), "GearRust", H(0, 0.235, -0.110), (12, 0, 0)),        # Nackenschutz
        (block(0.040, 0.150, 0.170, 0.9, 0.010), "GearTinDark", H(-0.238, 0.0, -0.110), (0, 6, 0)),
        (block(0.040, 0.150, 0.170, 0.9, 0.010), "GearTinDark", H(0.238, 0.0, -0.110), (0, -6, 0)),
        (block(0.034, 0.034, 0.120, 0.8, 0.0), "GearTinDark", H(0, -0.262, -0.045)),                  # Nasensteg
    ]
    for i, (y, z, tilt) in enumerate(((-0.150, 0.250, 34), (-0.050, 0.300, 14), (0.060, 0.305, -8), (0.160, 0.265, -32))):
        raider.append((prism(4, 0.038, 0.004, 0.120), "GearTin", H(0, y, z), (tilt, 0, 0), 0.0))
    raider += rivets([H(0.245 * math.cos(rad(a)), 0.010 + 0.258 * math.sin(rad(a)), 0.040) for a in (-150, -120, -60, -30, 30, 60, 120, 150)], "GearTin")
    part("Gear_Helm_Raider", "Head", HC, raider)
    # Einsatzhelm: dunkelblau, geschlossen, großes helles Visier, Nackenschild, weißer Streifen
    part("Gear_Helm_Riot", "Head", HC, [
        (dome(0.272, (1.0, 1.06, 0.98), -0.120, 221), "GearNavy", H(0, 0.018, 0.055)),
        (rib(0.284, (0.19, 1.06, 0.985)), "GearReflex", H(0, 0.018, 0.055), (0, 0, 0), 0.0),
        (prism(10, 0.284, 0.282, 0.050, (1.0, 1.06)), "GearNavyDark", H(0, 0.014, 0.060)),
        (visor(0.292, 0.180, 62, 0.030), "GearVisorBlue", H(0, 0.012, -0.115), (0, 0, 0), 0.0),
        (visor(0.304, 0.042, 68, 0.050), "GearNavyDark", H(0, 0.012, 0.062), (0, 0, 0), 0.0),
        (visor(0.300, 0.030, 64, 0.045), "GearNavyDark", H(0, 0.012, -0.135), (0, 0, 0), 0.0),
        (block(0.040, 0.120, 0.130, 1.0, 0.012), "GearNavyDark", H(-0.262, -0.090, -0.030)),
        (block(0.040, 0.120, 0.130, 1.0, 0.012), "GearNavyDark", H(0.262, -0.090, -0.030)),
        (block(0.420, 0.060, 0.170, 1.12, 0.016), "GearNavyDark", H(0, 0.235, -0.160), (16, 0, 0)),
        (block(0.110, 0.012, 0.016), "GearReflex", H(0.085, -0.290, -0.020), (0, 26, 16), 0.0),         # Kratzer im Visier
    ])

    # ---- Helme der zweiten Welle (data3.js) ----
    # Motorradhelm: runde Schale, dunkles Visier, heller Streifen, Kinnteil
    part("Gear_Helm_Biker", "Head", HC, [
        (dome(0.274, (1.0, 1.06, 1.0), -0.130, 251), "GearMain", H(0, 0.016, 0.045)),
        (rib(0.284, (0.16, 1.06, 1.0)), "GearSole", H(0.0, 0.016, 0.045), (0, 0, 0), 0.0),
        (visor(0.294, 0.115, 64, 0.030), "dark", H(0, 0.010, -0.055), (0, 0, 0), 0.0),
        (visor(0.302, 0.085, 74, 0.050), "GearMainDark", H(0, 0.010, -0.145), (0, 0, 0), 0.0),
        (visor(0.300, 0.026, 68, 0.040), "GearMainDark", H(0, 0.010, 0.062), (0, 0, 0), 0.0),
        (block(0.120, 0.012, 0.018), "GearReflex", H(-0.090, -0.292, 0.022), (0, 24, -17), 0.0),
    ])
    # Sammlerkappe: Lederkappe mit Ohrklappen, Lupenbrille auf der Stirn, Lampe an der Seite
    lens = lambda x, r, z: [
        (prism(8, r, r, 0.050), "GearTin", H(x, -0.225, z), (78, 0, 0), 0.0),
        (prism(8, r * 0.76, r * 0.76, 0.058), "GearVisorBlue", H(x, -0.223, z), (78, 0, 0), 0.0),
    ]
    part("Gear_Helm_Scav", "Head", HC, [
        (dome(0.250, (1.0, 1.05, 0.90), -0.010, 261), "GearMain", H(0, 0.014, 0.070)),
        (prism(10, 0.258, 0.256, 0.046, (1.0, 1.05)), "GearMainDark", H(0, 0.014, 0.058)),
        (block(0.046, 0.150, 0.180, 1.1, 0.012), "GearMain", H(-0.236, 0.020, -0.120), (0, 6, 0)),
        (block(0.046, 0.150, 0.180, 1.1, 0.012), "GearMain", H(0.236, 0.020, -0.120), (0, -6, 0)),
        (prism(8, 0.042, 0.042, 0.130), "GearRubber", H(-0.262, -0.050, 0.130), (90, 0, 0), 0.0),
        (prism(8, 0.052, 0.052, 0.034), "GearLamp", H(-0.262, -0.162, 0.130), (90, 0, 0), 0.0),
    ] + lens(-0.088, 0.078, 0.135) + lens(0.088, 0.092, 0.140))
    # Gasmaske: Gummihaube, zwei große Gläser, Filter
    glass = lambda x: [
        (prism(8, 0.078, 0.078, 0.052), "GearRubber", H(x, -0.205, -0.002), (90, 0, 0), 0.0),
        (prism(8, 0.060, 0.060, 0.060), "GearVisorBlue", H(x, -0.203, -0.002), (90, 0, 0), 0.0),
    ]
    part("Gear_Helm_Gas", "Head", HC, [
        (dome(0.262, (1.0, 1.03, 1.0), -0.150, 271), "GearMain", H(0, 0.012, 0.040)),
        (rib(0.272, (0.16, 1.03, 1.0)), "GearMainDark", H(0, 0.012, 0.040), (0, 0, 0), 0.0),
        (block(0.170, 0.110, 0.120, 0.86, 0.020), "GearRubber", H(0, -0.240, -0.165)),
        (prism(8, 0.066, 0.072, 0.080), "GearTinDark", H(0, -0.285, -0.120), (78, 0, 0), 0.0),
        (prism(8, 0.050, 0.050, 0.012), "GearRust", H(0, -0.364, -0.103), (78, 0, 0), 0.0),
        (prism(8, 0.052, 0.052, 0.070), "GearTinDark", H(0.165, -0.190, -0.120), (90, 0, 40), 0.0),
    ] + glass(-0.092) + glass(0.092))
    # Nachteinsatz: hoher Helm mit Schienen, Nachtsichtgerät mit zwei Röhren vor der Stirn
    tube = lambda x: [
        (prism(8, 0.044, 0.050, 0.140), "GearRubber", H(x, -0.255, 0.020), (90, 0, 0), 0.0),
        (prism(8, 0.038, 0.038, 0.012), "GearGlow", H(x, -0.394, 0.020), (90, 0, 0), 0.0),
    ]
    part("Gear_Helm_Night", "Head", HC, [
        (dome(0.260, (1.0, 1.06, 0.95), -0.045, 281), "GearMain", H(0, 0.016, 0.065)),
        (prism(10, 0.270, 0.268, 0.034, (1.0, 1.06)), "GearMainDark", H(0, 0.014, 0.030)),
        (block(0.034, 0.190, 0.050, 0.94, 0.008), "dark", H(-0.262, 0.010, 0.070)),
        (block(0.034, 0.190, 0.050, 0.94, 0.008), "dark", H(0.262, 0.010, 0.070)),
        (block(0.070, 0.066, 0.110, 0.9, 0.010), "dark", H(0, -0.272, 0.080), (-10, 0, 0)),
        (block(0.170, 0.050, 0.044, 1.0, 0.008), "dark", H(0, -0.275, 0.040)),
        (block(0.120, 0.060, 0.080, 0.94, 0.012), "GearMainDark", H(0, 0.285, 0.030)),
        (block(0.046, 0.090, 0.170, 1.0, 0.012), "GearMainDark", H(-0.236, 0.010, -0.140), (0, 5, 0)),
        (block(0.046, 0.090, 0.170, 1.0, 0.012), "GearMainDark", H(0.236, 0.010, -0.140), (0, -5, 0)),
    ] + tube(-0.056) + tube(0.056))
    # Koloss: Kübel aus Stahlplatte mit Sehschlitz, Nieten und Kinnplatte
    part("Gear_Helm_Jugg", "Head", HC, [
        (prism(8, 0.290, 0.284, 0.330, (1.0, 1.04)), "GearSteel", H(0, 0.012, -0.170)),
        (prism(8, 0.286, 0.190, 0.090, (1.0, 1.04)), "GearSteelDark", H(0, 0.012, 0.162)),
        (prism(8, 0.302, 0.302, 0.046, (1.0, 1.04)), "GearSteelDark", H(0, 0.012, 0.128)),
        (block(0.310, 0.050, 0.150, 0.98, 0.012), "GearSteelDark", H(0, -0.288, -0.060)),
        (block(0.250, 0.060, 0.034, 1.0, 0.0), "dark", H(0, -0.290, 0.006), (0, 0, 0), 0.0),
        (block(0.230, 0.070, 0.120, 1.12, 0.016), "GearSteel", H(0, -0.290, -0.190), (-6, 0, 0)),
        (block(0.030, 0.026, 0.130, 1.0, 0.004), "GearRed", H(0, -0.322, -0.052), (0, 0, 0), 0.0),
    ] + rivets([H(k * 0.285, 0.090, z) for k in (-1, 1) for z in (-0.110, 0.030)] + [H(k * 0.095, -0.328, -0.140) for k in (-1, 1)], "GearSteelEdge", 0.030))

    # ---------------- Westen ----------------
    C = (0, 0, 0.86)
    ring = lambda r0, r1, h, z, color, k=0.80, j=0.004: (prism(8, r0, r1, h, (1.0, k)), color, (0, 0, z), (0, 0, 0), j)

    # Schrottweste: Ledergeschirr, darauf ungleiche Bleche, ein Gurt quer
    part("Gear_Vest_Scrap", "Chest", C, [
        ring(0.302, 0.326, 0.200, 0.690, "GearLeather", 0.80),
        ring(0.318, 0.318, 0.042, 0.690, "GearLeatherDark", 0.82),
        (block(0.215, 0.034, 0.200, 0.94, 0.010), "GearTin", (-0.105, -0.272, 0.735), (4, 6, -9)),
        (block(0.185, 0.034, 0.165, 0.94, 0.010), "GearRust", (0.112, -0.268, 0.780), (5, -9, 10)),
        (block(0.150, 0.030, 0.090, 0.94, 0.008), "GearTinDark", (0.105, -0.284, 0.695), (4, 5, 8)),
        (block(0.330, 0.034, 0.230, 0.94, 0.010), "GearTinDark", (0.010, 0.268, 0.725), (-4, 4, 0)),
        (block(0.160, 0.030, 0.120, 0.94, 0.008), "GearRust", (-0.070, 0.292, 0.800), (-4, -8, 0)),
        (block(0.095, 0.420, 0.030, 0.96, 0.008), "GearLeatherDark", (0.165, 0.0, 0.968), (0, 8, 0)),
        (block(0.095, 0.420, 0.030, 0.96, 0.008), "GearLeather", (-0.165, 0.0, 0.968), (0, -8, 0)),
        (block(0.190, 0.200, 0.036, 0.86, 0.012), "GearTin", (-0.300, 0.0, 1.020), (0, -22, 6)),
        (block(0.110, 0.120, 0.024, 0.86, 0.008), "GearRust", (-0.335, 0.020, 1.040), (0, -30, -14)),          # ein einzelnes Schulterblech
    ] + rivets([(-0.185, -0.298, 0.900), (-0.035, -0.306, 0.905), (-0.185, -0.290, 0.760), (0.045, -0.296, 0.915), (0.180, -0.282, 0.915)], "GearLeatherDark"))

    # Polizeiweste: dunkelblau, helle Reflexstreifen und Schriftfeld vorn und hinten, Funkgerät
    part("Gear_Vest_Police", "Chest", C, [
        ring(0.314, 0.336, 0.285, 0.665, "GearNavy", 0.82),
        ring(0.327, 0.328, 0.042, 0.705, "GearReflex", 0.835, 0.0),
        ring(0.326, 0.326, 0.036, 0.655, "GearNavyDark", 0.835),
        (block(0.250, 0.024, 0.090, 0.98, 0.006), "GearReflex", (0, -0.272, 0.835), (3, 0, 0), 0.0),
        (block(0.300, 0.024, 0.100, 0.98, 0.006), "GearReflex", (0, 0.276, 0.825), (-3, 0, 0), 0.0),
        (block(0.105, 0.420, 0.032, 0.96, 0.010), "GearNavyDark", (0.165, 0.0, 0.966), (0, 8, 0)),
        (block(0.105, 0.420, 0.032, 0.96, 0.010), "GearNavyDark", (-0.165, 0.0, 0.966), (0, -8, 0)),
        (block(0.070, 0.050, 0.120, 0.92, 0.008), "dark", (0.205, -0.255, 0.880), (0, 0, 12)),
        (block(0.016, 0.016, 0.110), "dark", (0.225, -0.250, 0.995), (0, 0, 0), 0.0),
        (block(0.110, 0.050, 0.080, 0.94, 0.010), "GearNavyDark", (-0.150, -0.285, 0.690), (0, 0, -10)),
        (block(0.110, 0.050, 0.080, 0.94, 0.010), "GearNavyDark", (0.150, -0.285, 0.690), (0, 0, 10)),
    ])

    # Schulterkappen: von oben sieht man die Schultern zuerst, deshalb trägt jede Weste dort ihre Farbe.
    # Sie hängen an der Brust, nicht am Arm: mit erhobener Waffe kippen sie sonst zur Seite weg
    def caps(look, base, band, radius, extra=lambda k: []):
        for k, side in ((1, "L"), (-1, "R")):
            part(f"Gear_Vest_{look}__Shoulder{side}", "Chest", (k * 0.31, 0, 0.90), [
                (dome(radius, (1.05, 1.06, 0.86), -0.05, 241 + k, 1), base, (k * 0.338, 0.0, 0.932)),
                (prism(8, radius * 1.04, radius * 1.02, 0.028, (1.03, 1.05)), band, (k * 0.338, 0.0, 0.872), (0, k * 6, 0)),
            ] + extra(k))

    caps("Police", "GearNavy", "GearReflex", 0.130)
    caps("Plate", "GearOlive", "GearOliveDark", 0.136,
         lambda k: [(block(0.080, 0.090, 0.016, 0.94, 0.004), "GearTan", (k * 0.372, 0.0, 1.022), (0, k * 24, 0), 0.0)])

    # Plattenträger: oliv, dicke Platten vorn und hinten, drei dunkle Magazintaschen (in Sand sahen sie wie eine Pappe vor dem Bauch aus), Funkantenne
    plate = [
        ring(0.314, 0.330, 0.190, 0.660, "GearOliveDark", 0.81),
        (block(0.370, 0.070, 0.270, 0.80, 0.022), "GearOlive", (0, -0.262, 0.700), (3, 0, 0)),
        (block(0.390, 0.075, 0.300, 0.82, 0.024), "GearOlive", (0, 0.268, 0.675), (-3, 0, 0)),
        (block(0.110, 0.440, 0.044, 0.94, 0.014), "GearOlive", (0.160, 0.0, 0.966), (0, 8, 0)),
        (block(0.110, 0.440, 0.044, 0.94, 0.014), "GearOlive", (-0.160, 0.0, 0.966), (0, -8, 0)),
        (block(0.180, 0.020, 0.050, 0.98, 0.004), "GearTan", (0, -0.298, 0.900), (3, 0, 0), 0.0),
        (block(0.200, 0.030, 0.060, 0.98, 0.006), "GearOliveDark", (0, 0.302, 0.880), (-3, 0, 0)),
        (block(0.120, 0.080, 0.150, 0.92, 0.012), "GearOliveDark", (-0.285, 0.080, 0.665), (0, 0, 70)),
        (block(0.100, 0.070, 0.160, 0.92, 0.010), "dark", (0.170, 0.300, 0.800)),
        (block(0.016, 0.016, 0.260), "dark", (0.195, 0.305, 0.950), (-8, 6, 0), 0.0),
    ]
    for x in (-0.122, 0.0, 0.122):
        plate.append((block(0.102, 0.062, 0.130, 0.94, 0.010), "GearOliveDark", (x, -0.318, 0.672), (3, 0, 0)))
        plate.append((block(0.106, 0.068, 0.036, 0.96, 0.006), "GearOlive", (x, -0.320, 0.786), (3, 0, 0)))
    part("Gear_Vest_Plate", "Chest", C, plate)

    # Warlord: dunkler Stahl in Schichten, Kragen, rote Kanten, mächtige Schulterplatten mit Stachel, Platten an der Hüfte
    part("Gear_Vest_Heavy", "Chest", C, [
        ring(0.330, 0.362, 0.260, 0.700, "GearSteel", 0.84),
        ring(0.366, 0.300, 0.050, 0.955, "GearSteelDark", 0.84),
        (block(0.400, 0.070, 0.200, 0.84, 0.024), "GearSteelDark", (0, -0.290, 0.770), (6, 0, 0)),
        (block(0.300, 0.050, 0.090, 0.88, 0.016), "GearSteel", (0, -0.300, 0.690), (4, 0, 0)),
        (block(0.060, 0.026, 0.190, 0.8, 0.006), "GearRed", (0, -0.330, 0.775), (6, 0, 0), 0.0),
        (block(0.420, 0.090, 0.260, 0.84, 0.026), "GearSteelDark", (0, 0.296, 0.700), (-4, 0, 0)),
        (block(0.070, 0.026, 0.230, 0.8, 0.006), "GearRed", (0, 0.342, 0.715), (-4, 0, 0), 0.0),
        # Kragen: halbhoch, vorn offen
        (block(0.340, 0.050, 0.110, 1.10, 0.014), "GearSteel", (0, 0.205, 0.965), (-14, 0, 0)),
        (block(0.050, 0.250, 0.090, 1.0, 0.014), "GearSteel", (0.185, 0.080, 0.965), (0, 14, 0)),
        (block(0.050, 0.250, 0.090, 1.0, 0.014), "GearSteel", (-0.185, 0.080, 0.965), (0, -14, 0)),
        (block(0.120, 0.012, 0.040), "GearSteelEdge", (0.120, -0.324, 0.900), (6, -24, 0), 0.0),        # Kratzer
    ] + rivets([(-0.160, -0.330, 0.920), (0.160, -0.330, 0.810), (-0.170, -0.332, 0.810), (-0.160, 0.340, 0.900), (0.160, 0.340, 0.900)], "GearSteelEdge"))
    for k, side in ((1, "L"), (-1, "R")):
        part(f"Gear_Vest_Heavy__Shoulder{side}", "Chest", (k * 0.31, 0, 0.90), [
            (dome(0.172, (1.06, 1.10, 0.74), -0.03, 231 + k, 1), "GearSteel", (k * 0.345, 0.0, 0.930)),
            (prism(8, 0.190, 0.182, 0.034, (1.04, 1.10)), "GearRed", (k * 0.345, 0.0, 0.895), (0, k * 10, 0)),
            (prism(8, 0.150, 0.165, 0.090, (1.0, 1.08)), "GearSteelDark", (k * 0.348, 0.0, 0.800), (0, k * 4, 0)),
            (prism(4, 0.046, 0.004, 0.120), "GearSteelEdge", (k * 0.385, 0.0, 1.030), (0, k * 24, 0), 0.0),
        ])
    # ---- Looks für die zweite Welle (data3.js): Jacke, Mantel, Sanitäter, Poncho ----
    quilt = lambda z, r: ring(r, r + 0.004, 0.060, z, "GearMain", 0.82)
    collar = lambda: [
        (block(0.300, 0.060, 0.090, 1.06, 0.016), "GearMainDark", (0, 0.190, 0.950), (-12, 0, 0)),
        (block(0.060, 0.240, 0.080, 1.0, 0.016), "GearMainDark", (0.170, 0.060, 0.950), (0, 12, 0)),
        (block(0.060, 0.240, 0.080, 1.0, 0.016), "GearMainDark", (-0.170, 0.060, 0.950), (0, -12, 0)),
    ]
    # Jacke: gesteppte Wülste, Reißverschluss, Kragen
    part("Gear_Vest_Jacket", "Chest", C, [
        ring(0.306, 0.322, 0.330, 0.632, "GearMainDark", 0.81, 0.0), quilt(0.640, 0.316), quilt(0.716, 0.324), quilt(0.792, 0.331), quilt(0.868, 0.331),
        (block(0.034, 0.024, 0.280, 1.0, 0.004), "GearSole", (0, -0.268, 0.642), (3, 0, 0), 0.0),
        (block(0.110, 0.024, 0.030, 1.0, 0.006), "dark", (0.140, -0.262, 0.724), (0, 0, 14), 0.0),
        (block(0.110, 0.024, 0.030, 1.0, 0.006), "dark", (-0.140, -0.262, 0.724), (0, 0, -14), 0.0),
    ] + collar())
    caps("Jacket", "GearMain", "GearMainDark", 0.128)
    # Sammlermantel: lang, voller Taschen, Gurt quer mit Werkzeug
    pocket = lambda x, y, z, turn, w=0.120: [
        (block(w, 0.056, 0.110, 1.0, 0.010), "GearMainDark", (x, y, z), (0, 0, turn)),
        (block(w + 0.010, 0.066, 0.034, 0.98, 0.006), "GearMain", (x, y, z + 0.096), (0, 0, turn)),
    ]
    part("Gear_Vest_Coat", "Chest", C, [
        ring(0.318, 0.332, 0.330, 0.632, "GearMain", 0.82),
        ring(0.334, 0.334, 0.046, 0.700, "GearLeatherDark", 0.835, 0.0),
        (block(0.030, 0.020, 0.260, 1.0, 0.004), "GearMainDark", (0, -0.274, 0.660), (3, 0, 0), 0.0),
        (block(0.060, 0.030, 0.054, 1.0, 0.006), "GearTan", (0.045, -0.292, 0.696), (0, 0, 0), 0.0),
        (block(0.030, 0.026, 0.150, 1.0, 0.004), "GearTin", (0.262, -0.205, 0.735), (0, 10, 40), 0.0),
        (block(0.046, 0.036, 0.070, 1.0, 0.006), "GearOrange", (0.250, -0.205, 0.665), (0, 10, 40), 0.0),
    ] + pocket(0.130, -0.268, 0.800, 10) + pocket(-0.130, -0.268, 0.800, -10) + pocket(-0.170, -0.290, 0.622, -16) + pocket(0.140, -0.300, 0.590, 12) + collar())
    caps("Coat", "GearMain", "GearLeatherDark", 0.130)
    part("Gear_Vest_Coat__Pelvis", "Pelvis", (0, 0, 0.60), [
        (prism(8, 0.322, 0.300, 0.130, (1.0, 0.84)), "GearMain", (0, 0, 0.480)),
        (prism(8, 0.330, 0.328, 0.026, (1.0, 0.84)), "GearMainDark", (0, 0, 0.470)),
    ])
    # Sanitäter: helle Weste, rotes Kreuz vorn und hinten, Verbandsrollen am Gürtel
    cross = lambda y, z, tilt: [
        (block(0.150, 0.022, 0.048, 1.0, 0.004), "GearCross", (0, y, z), (tilt, 0, 0), 0.0),
        (block(0.048, 0.026, 0.150, 1.0, 0.004), "GearCross", (0, y, z - 0.051), (tilt, 0, 0), 0.0),
    ]
    part("Gear_Vest_Medic", "Chest", C, [
        ring(0.314, 0.336, 0.285, 0.665, "GearMain", 0.82),
        ring(0.327, 0.327, 0.050, 0.655, "GearMainDark", 0.836, 0.0),
        (block(0.105, 0.420, 0.032, 0.96, 0.010), "GearMainDark", (0.165, 0.0, 0.966), (0, 8, 0)),
        (block(0.105, 0.420, 0.032, 0.96, 0.010), "GearMainDark", (-0.165, 0.0, 0.966), (0, -8, 0)),
        (block(0.120, 0.066, 0.100, 0.94, 0.012), "GearCross", (-0.185, -0.275, 0.640), (0, 0, -16)),
        (prism(8, 0.036, 0.036, 0.110), "GearSole", (0.140, -0.300, 0.690), (0, 90, 12), 0.0),
        (prism(8, 0.036, 0.036, 0.110), "GearSole", (0.140, -0.290, 0.762), (0, 90, 12), 0.0),
    ] + cross(-0.285, 0.850, 3) + cross(0.290, 0.840, -3))
    caps("Medic", "GearMain", "GearCross", 0.130)
    # Tarnponcho: drei Lagen Lappen übereinander, unten ausgefranst, Laubbüschel
    leaves = []
    rnd_leaf = random.Random(77)
    for row, (z, radius, count) in enumerate(((0.610, 0.385, 12), (0.720, 0.375, 11), (0.830, 0.345, 10))):
        for i in range(count):
            a = 360 / count * (i + 0.5 * (row % 2))
            leaves.append((block(0.150, 0.034, rnd_leaf.uniform(0.110, 0.160), 0.62, 0.006), ("GearMain", "GearMainDark", "GearLeaf")[(i + row) % 3],
                           (radius * math.sin(rad(a)), -radius * 0.86 * math.cos(rad(a)), z - 0.050), (rnd_leaf.uniform(-20, -10), 0, a)))
    part("Gear_Vest_Poncho", "Chest", C, [
        (prism(9, 0.395, 0.215, 0.370, (1.0, 0.86)), "GearMainDark", (0, 0, 0.610)),
        (prism(8, 0.215, 0.180, 0.070, (1.0, 0.95)), "GearMain", (0, 0.010, 0.945)),
    ] + leaves)

    part("Gear_Vest_Heavy__Pelvis", "Pelvis", (0, 0, 0.60), [
        (prism(8, 0.300, 0.300, 0.050, (1.0, 0.80)), "GearSteelDark", (0, 0, 0.604)),
        (block(0.130, 0.090, 0.040, 0.9, 0.008), "GearRed", (0, -0.232, 0.610), (0, 0, 0)),
        (block(0.050, 0.240, 0.170, 1.0, 0.014), "GearSteel", (0.290, 0.0, 0.455), (0, 10, 0)),
        (block(0.050, 0.240, 0.170, 1.0, 0.014), "GearSteel", (-0.290, 0.0, 0.455), (0, -10, 0)),
    ])

    # ---------------- Stiefel ----------------
    # Sie ersetzen Boot, Toecap (und beim schweren Paar den Knieschoner) des Körpers.
    def boots(look, foot, toe, shin):
        for k, side in ((1, "L"), (-1, "R")):
            x = k * 0.12
            part(f"Gear_Boots_{look}__Foot{side}", "Foot" + side, (x, 0, 0.0825), foot(x, k))
            part(f"Gear_Boots_{look}__Toe{side}", "Toe" + side, (x, -0.10, 0.045), toe(x, k))
            part(f"Gear_Boots_{look}__Knee{side}", "Knee" + side, (x, 0, 0.30), shin(x, k))

    shaft = lambda r0, r1, h, x, z, color, k=1.0: (prism(7, r0, r1, h, (1.0, k)), color, (x, 0.0, z))
    # Wanderstiefel: braunes Leder, helle Schnürung, umgeschlagener Schaft
    boots("Trail",
          lambda x, k: [(prism(7, 0.106, 0.098, 0.150, (1.0, 1.35)), "GearLeather", (x, -0.035, 0.022)),
                        (block(0.205, 0.270, 0.034, 0.96, 0.010), "GearRubber", (x, -0.030, 0.0)),
                        (block(0.075, 0.018, 0.110, 0.9), "GearTan", (x, -0.158, 0.060), (-14, 0, 0), 0.0)],
          lambda x, k: [(block(0.160, 0.100, 0.082, 0.88, 0.014), "GearLeather", (x, -0.142, 0.014)),
                        (block(0.180, 0.115, 0.030, 0.98, 0.008), "GearRubber", (x, -0.142, 0.0))],
          lambda x, k: [shaft(0.108, 0.114, 0.080, x, 0.105, "GearLeather"),
                        shaft(0.124, 0.122, 0.042, x, 0.178, "GearTan")])
    # Laufschuhe: petrol, dicke helle Sohle, orange Streifen und Fersenkappe
    boots("Runner",
          lambda x, k: [(prism(7, 0.104, 0.092, 0.125, (1.0, 1.35)), "GearTeal", (x, -0.035, 0.034)),
                        (block(0.215, 0.280, 0.044, 0.94, 0.012), "GearSole", (x, -0.032, 0.0)),
                        (block(0.215, 0.050, 0.075, 0.9, 0.006), "GearOrange", (x, -0.060, 0.052), (24, 0, 0)),
                        (block(0.110, 0.040, 0.100, 0.9, 0.010), "GearOrange", (x, 0.100, 0.044))],
          lambda x, k: [(block(0.160, 0.105, 0.070, 0.86, 0.014), "GearTeal", (x, -0.142, 0.032)),
                        (block(0.186, 0.125, 0.044, 0.94, 0.012), "GearSole", (x, -0.142, 0.0)),
                        (block(0.110, 0.030, 0.040, 0.9, 0.006), "GearOrange", (x, -0.192, 0.042))],
          lambda x, k: [shaft(0.104, 0.106, 0.055, x, 0.120, "GearRubber")])
    # Kampfstiefel: schwarz mit Stahlkappe, Schienbeinplatte und Knieplatte, breite Sohle
    boots("Heavy",
          lambda x, k: [(prism(7, 0.116, 0.108, 0.150, (1.0, 1.32)), "GearSteelDark", (x, -0.032, 0.026)),
                        (block(0.230, 0.300, 0.046, 0.96, 0.012), "GearRubber", (x, -0.030, 0.0)),
                        (block(0.150, 0.030, 0.070, 0.9, 0.008), "GearSteelEdge", (x, 0.118, 0.040))],
          lambda x, k: [(block(0.190, 0.125, 0.100, 0.84, 0.020), "GearSteelEdge", (x, -0.146, 0.014)),
                        (block(0.206, 0.135, 0.044, 0.98, 0.010), "GearRubber", (x, -0.146, 0.0))],
          lambda x, k: [shaft(0.118, 0.124, 0.120, x, 0.090, "GearSteelDark"),
                        (block(0.150, 0.045, 0.170, 1.05, 0.014), "GearSteel", (x, -0.112, 0.090), (3, 0, 0)),
                        (block(0.030, 0.020, 0.140, 0.9, 0.004), "GearRed", (x, -0.142, 0.100), (3, 0, 0), 0.0),
                        (block(0.165, 0.060, 0.115, 0.84, 0.018), "GearSteelEdge", (x, -0.108, 0.250), (-6, 0, 0))])
    # Exo-Schienen: Kampfstiefel im Rahmen, Gelenkmotor am Knie, Kolben an der Wade
    boots("Exo",
          lambda x, k: [(prism(7, 0.106, 0.098, 0.140, (1.0, 1.34)), "GearSteelDark", (x, -0.034, 0.030)),
                        (block(0.226, 0.300, 0.044, 0.95, 0.012), "GearRubber", (x, -0.030, 0.0)),
                        (block(0.030, 0.170, 0.050, 0.94, 0.008), "GearMain", (x + k * 0.118, -0.020, 0.062))],
          lambda x, k: [(block(0.170, 0.112, 0.086, 0.86, 0.016), "GearMain", (x, -0.144, 0.018)),
                        (block(0.190, 0.124, 0.042, 0.97, 0.010), "GearRubber", (x, -0.144, 0.0))],
          lambda x, k: [shaft(0.108, 0.114, 0.110, x, 0.095, "GearSteelDark"),
                        (block(0.036, 0.060, 0.230, 0.94, 0.008), "GearMain", (x + k * 0.122, 0.0, 0.090)),
                        (prism(8, 0.058, 0.058, 0.050), "GearMainDark", (x + k * 0.104, 0.0, 0.300), (0, 90 * k, 0), 0.0),
                        (prism(8, 0.030, 0.030, 0.058), "GearVolt", (x + k * 0.104, 0.0, 0.300), (0, 90 * k, 0), 0.0),
                        (block(0.140, 0.044, 0.120, 0.88, 0.014), "GearMain", (x, -0.108, 0.150), (3, 0, 0)),
                        (prism(6, 0.020, 0.020, 0.170), "GearSteelEdge", (x, 0.128, 0.100), (0, 0, 0), 0.0)])
