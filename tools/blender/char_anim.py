"""Charakter v4, Teil 3: Animations-Clips, per Skript in Blender gekeyt (60 fps, alle Zyklen nahtlos).

Gelenkdrehungen werden um Welt-Achsen angegeben (relativ zum Elternknochen): +X kippt nach oben zeigende Teile nach vorn,
nach unten zeigende Teile (Arme, Beine) nach hinten. Figur blickt nach -Y, links = +X, +Z oben.
Clips: Idle_X, Walk_X, Run_X mit X = U (ohne Waffe), A (Waffe getragen), Aim (zielend), dazu Roll und Death.
Alle Gangzyklen beginnen mit dem Kontakt des linken Fußes, damit Walk und Run in Unity phasengleich überblendet werden.
"""
import math
import bpy
from mathutils import Euler, Vector

FPS = 60
L1, L2 = 0.32, 0.29          # Oberschenkel, Unterschenkel
LEG = L1 + L2
HEAD_SCALE = 1.14             # großer Kopf (Chibi-Anmutung), per Knochen-Skalierung


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


class Rig:
    def __init__(self, arm_obj):
        self.o = arm_obj
        self.pb = arm_obj.pose.bones
        self.rest = {b.name: b.matrix_local.to_quaternion() for b in arm_obj.data.bones}
        for p in self.pb:
            p.rotation_mode = 'QUATERNION'
        self.r = {}
        self.pelvis_move = Vector((0, 0, 0))

    def clear(self):
        self.r = {n: (0.0, 0.0, 0.0) for n in self.rest}
        self.pelvis_move = Vector((0, 0, 0))

    def add(self, name, rx=0.0, ry=0.0, rz=0.0):
        a = self.r.get(name, (0.0, 0.0, 0.0))
        self.r[name] = (a[0] + rx, a[1] + ry, a[2] + rz)

    def apply(self):
        for p in self.pb:
            p.scale = (1.0, 1.0, 1.0)
        self.pb["Head"].scale = (HEAD_SCALE, HEAD_SCALE, HEAD_SCALE)
        for name, (rx, ry, rz) in self.r.items():
            q = Euler((math.radians(rx), math.radians(ry), math.radians(rz)), 'XYZ').to_quaternion()
            rest = self.rest[name]
            self.pb[name].rotation_quaternion = rest.inverted() @ q @ rest
        self.pb["Pelvis"].location = self.rest["Pelvis"].inverted() @ self.pelvis_move

    def key(self, frame):
        for p in self.pb:
            p.keyframe_insert('rotation_quaternion', frame=frame)
        self.pb["Pelvis"].keyframe_insert('location', frame=frame)
        self.pb["Head"].keyframe_insert('scale', frame=frame)


def new_action(rig, name):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.o.animation_data_create()
    rig.o.animation_data.action = act
    return act


# ---------------- Beine: Fußbahn und Zwei-Knochen-IK ----------------

def foot_path(u, sh, duty, lift_h):
    """Fußposition relativ zur Hüfte: f nach vorn (m), Höhe über dem Boden, Zehenwinkel, Standphase?"""
    u %= 1.0
    if u < duty:
        t = u / duty
        f = sh * (1 - 2 * t)
        toe = lerp(-12.0, 0.0, smooth(t / 0.2)) + 26.0 * smooth((t - 0.55) / 0.45)
        return f, 0.0, toe, True
    t = (u - duty) / (1 - duty)
    m = -2 * sh * (1 - duty) / duty
    t2, t3 = t * t, t * t * t
    f = (2 * t3 - 3 * t2 + 1) * -sh + (t3 - 2 * t2 + t) * m + (-2 * t3 + 3 * t2) * sh + (t3 - t2) * m
    lift = lift_h * math.sin(t * math.pi)
    toe = lerp(26.0, -12.0, smooth(t))
    return f, lift, toe, False


def solve_leg(f, d):
    """f vor, d unter der Hüfte (Knöchel). Rückgabe: Hüfte, Knie (beide Grad, + = Fuß/Schienbein nach hinten)."""
    dist = math.hypot(f, d)
    dist = max(abs(L1 - L2) + 0.02, min(dist, LEG * 0.998))
    interior = math.acos(max(-1, min(1, (L1 * L1 + L2 * L2 - dist * dist) / (2 * L1 * L2))))
    beta = math.acos(max(-1, min(1, (L1 * L1 + dist * dist - L2 * L2) / (2 * L1 * dist))))
    alpha = math.atan2(-f, d)
    return math.degrees(alpha - beta), math.degrees(math.pi - interior)


GAITS = {
    # sh: halbe Schrittweite, duty: Standanteil, lift: Fußhöhe, crouch: Grundabsenkung der Hüfte, bob: zusätzliche Hüftbewegung
    "Walk": dict(frames=48, sh=0.28, duty=0.62, lift=0.08, crouch=0.012, lean=3.0, arm=26.0, elbow=14.0, elbow_add=18.0,
                 pelvis_yaw=4.0, chest_yaw=5.0, sway=0.016, roll=2.5, head_stab=0.7),
    "Run": dict(frames=30, sh=0.40, duty=0.34, lift=0.16, crouch=0.030, lean=13.0, arm=52.0, elbow=60.0, elbow_add=40.0,
                pelvis_yaw=6.0, chest_yaw=8.0, sway=0.010, roll=2.0, head_stab=0.8),
}


# Skalierung für andere Proportionen (Charakter v5: kürzere Beine). Standard ist 1.0 = v4.
BOB_DAMP = 0.75   # 0 = Hüfte folgt der Beinstreckung voll, 1 = konstante Höhe
S = 1.0
_GAITS0 = {k: dict(v) for k, v in GAITS.items()}


def configure(s=1.0, head_scale=None):
    """Beinlängen und Schrittmaße mit s skalieren. Muss vor build_all() aufgerufen werden."""
    global L1, L2, LEG, S, HEAD_SCALE
    S = s
    L1, L2 = 0.32 * s, 0.29 * s
    LEG = L1 + L2
    if head_scale is not None:
        HEAD_SCALE = head_scale
    for k, g in GAITS.items():
        for key in ("sh", "lift", "crouch", "sway"):
            g[key] = _GAITS0[k][key] * s


def legs(rig, ph, g, speed_scale=1.0):
    sh, duty = g["sh"], g["duty"]
    fl, ll, tl, sl = foot_path(ph, sh, duty, g["lift"])
    fr, lr, tr, sr = foot_path(ph + 0.5, sh, duty, g["lift"])
    reach = max(abs(fl) if sl else 0.0, abs(fr) if sr else 0.0)
    drop = LEG - math.sqrt(max((LEG * 0.985) ** 2 - reach * reach, 0.04)) + g["crouch"]
    # Die Hüfte folgt der Beinstreckung nur zu einem kleinen Teil: sonst hüpft die Figur bei jedem Schritt (14 cm Bob).
    # Mit konstanter Absenkung bleibt das Standbein in der Mitte leicht gebeugt, das wirkt weicher.
    drop_max = LEG - math.sqrt(max((LEG * 0.985) ** 2 - g["sh"] ** 2, 0.04)) + g["crouch"]
    drop = drop + (drop_max - drop) * BOB_DAMP
    # beim Laufen: in der Flugphase die Hüfte leicht anheben
    if not sl and not sr:
        drop -= 0.005
    for side, f, lift, toe in (("L", fl, ll, tl), ("R", fr, lr, tr)):
        hip, knee = solve_leg(f, LEG - drop - lift)
        rig.add("Leg" + side, rx=hip)
        rig.add("Knee" + side, rx=knee)
        rig.add("Foot" + side, rx=-(hip + knee) + toe)
    return drop


def upper_body(rig, ph, g, stance, drop):
    """Rumpf, Kopf und Arme eines Gangzyklus (ph 0..1). stance: 'U', 'A' oder 'Aim'."""
    c = math.cos(2 * math.pi * ph)
    s = math.sin(2 * math.pi * ph)
    c2 = math.cos(4 * math.pi * ph)
    armed = stance != "U"
    # Hüfte: seitliches Pendeln zum Standbein, Verdrehung gegen die Schultern, Kippen
    rig.pelvis_move = Vector((g["sway"] * -s, 0.0, -drop))
    rig.add("Pelvis", ry=g["roll"] * s * 0.6, rz=-g["pelvis_yaw"] * c)
    twist = (g["pelvis_yaw"] + g["chest_yaw"]) * c
    rig.add("Spine", rx=g["lean"] * 0.55, rz=0.5 * twist, ry=-g["roll"] * s * 0.3)
    rig.add("Chest", rx=g["lean"] * 0.45, rz=0.5 * twist)
    rig.add("Neck", rx=-g["lean"] * 0.4, rz=-g["chest_yaw"] * c * 0.45)
    rig.add("Head", rx=-g["lean"] * 0.5 * g["head_stab"] + 1.2 * c2, rz=-g["chest_yaw"] * c * 0.35)

    swing, elbow, eadd = g["arm"], g["elbow"], g["elbow_add"]
    fwdL = 0.5 - 0.5 * c      # linker Arm vorn, wenn cos < 0
    fwdR = 0.5 + 0.5 * c
    if stance == "U":
        rig.add("ArmL", rx=swing * c, ry=-4)
        rig.add("ArmR", rx=-swing * c, ry=4)
        rig.add("ElbowL", rx=-(elbow + eadd * fwdL))
        rig.add("ElbowR", rx=-(elbow + eadd * fwdR))
    else:
        armed_arms(rig, stance)
        # kleine Mitbewegung vom Lauf
        k = 0.06 * swing / 26.0
        rig.add("ArmR", rx=-k * 8 * s)
        if stance == "A":
            # freier linker Arm schwingt gegen das rechte Bein wie ohne Waffe
            rig.add("ArmL", rx=swing * c * 0.85, ry=-4)
            rig.add("ElbowL", rx=-(elbow + eadd * fwdL))
        else:
            rig.add("ArmL", rx=-k * 8 * s)


def armed_arms(rig, stance):
    """Arme mit Waffe: A = getragen (Lauf zeigt nach vorn-unten), Aim = angelegt (waagerecht nach vorn)."""
    # Die Waffe sitzt nur in der rechten Hand (HandHold), deshalb hängt der linke Arm frei: kein erhobener Stützarm.
    if stance == "A":
        rig.add("ArmR", rx=-34, rz=6)
        rig.add("ElbowR", rx=-52)
    else:
        rig.add("ArmR", rx=-80, rz=4)
        rig.add("ElbowR", rx=-12)
        # beim Zielen bleibt der linke Arm leicht angewinkelt zur Balance seitlich am Körper
        rig.add("ArmL", rx=-14, ry=-6)
        rig.add("ElbowL", rx=-30)


def gait_action(rig, name, kind, stance):
    g = GAITS[kind]
    act = new_action(rig, name)
    n = g["frames"]
    for i in range(n + 1):
        ph = (i % n) / n
        rig.clear()
        drop = legs(rig, ph, g)
        upper_body(rig, ph, g, stance, drop)
        rig.apply()
        rig.key(i)
    return act


def idle_action(rig, name, stance):
    n = 120
    act = new_action(rig, name)
    for i in range(n + 1):
        ph = (i % n) / n
        w = 2 * math.pi * ph
        rig.clear()
        breath = math.sin(w)
        sway = math.sin(w + 0.9)
        rig.pelvis_move = Vector((0.006 * sway, 0, -0.004 + 0.003 * breath))
        rig.add("Pelvis", rz=1.2 * sway, ry=0.8 * sway)
        rig.add("Spine", rx=0.8 * breath, rz=-0.9 * sway)
        rig.add("Chest", rx=1.4 * breath, rz=-0.7 * sway)
        rig.add("Neck", rx=-0.6 * breath)
        rig.add("Head", rx=-0.8 * breath, rz=2.0 * math.sin(w * 0.5 + 0.3))
        # leichte Beugung der Beine, Gewicht auf einem Bein
        for side, k in (("L", 1.0), ("R", -1.0)):
            rig.add("Leg" + side, rx=-2.0 + 1.5 * sway * k)
            rig.add("Knee" + side, rx=4.0 - 1.5 * sway * k)
            rig.add("Foot" + side, rx=-2.0 + 0.0)
        if stance == "U":
            rig.add("ArmL", rx=2.0 * breath + 1.0, ry=-4)
            rig.add("ArmR", rx=-2.0 * breath + 1.0, ry=4)
            rig.add("ElbowL", rx=-10 - 2 * breath)
            rig.add("ElbowR", rx=-10 + 2 * breath)
        else:
            armed_arms(rig, stance)
            rig.add("ArmR", rx=0.8 * breath)
            if stance == "A":
                rig.add("ArmL", rx=2.0 * breath + 1.0, ry=-4)
                rig.add("ElbowL", rx=-10 - 2 * breath)
            else:
                rig.add("ArmL", rx=0.8 * breath)
            if stance == "Aim":
                rig.add("Spine", rx=-2)
        rig.apply()
        rig.key(i)
    return act


def search_action(rig, name="Search"):
    """Durchsuchen: tief in der Hocke, Oberkörper nach vorn, beide Hände wühlen abwechselnd vor dem Körper. Schleife von 1,2 s."""
    n = 72
    act = new_action(rig, name)
    hip, knee = 65.0, 115.0
    a1, a2 = math.radians(hip), math.radians(knee - hip)
    drop = LEG - (L1 * math.cos(a1) + L2 * math.cos(a2))      # so tief sinkt die Hüfte
    back = L1 * math.sin(a1) - L2 * math.sin(a2)              # so weit ist der Fuß vor der Hüfte: Becken nach hinten schieben
    for i in range(n + 1):
        ph = (i % n) / n
        w = 2 * math.pi * 2 * ph
        s1, s2 = math.sin(w), math.sin(w + math.pi)
        rig.clear()
        rig.pelvis_move = Vector((0, back, -drop + 0.004 * math.sin(w * 0.5)))
        rig.add("Pelvis", rx=0.0)
        rig.add("Spine", rx=26 + 2 * math.sin(w * 0.5))
        rig.add("Chest", rx=18 + 3 * math.sin(w * 0.5 + 1.0))
        rig.add("Neck", rx=12)
        rig.add("Head", rx=4 + 3 * math.sin(w * 0.5 + 2.0))
        for side in ("L", "R"):
            rig.add("Leg" + side, rx=-hip, ry=(-7 if side == "L" else 7))
            rig.add("Knee" + side, rx=knee)
            rig.add("Foot" + side, rx=-(-hip + knee))   # Fuß bleibt flach auf dem Boden (Hüfte vorn = negativ, wie in den Gangzyklen)
        rig.add("ArmL", rx=-58 + 20 * s1, rz=-8)
        rig.add("ElbowL", rx=-48 - 24 * s2)
        rig.add("ArmR", rx=-58 + 20 * s2, rz=8)
        rig.add("ElbowR", rx=-48 - 24 * s1)
        rig.apply()
        rig.key(i)
    return act


def roll_action(rig, name="Roll"):
    n = 36
    act = new_action(rig, name)
    for i in range(n + 1):
        t = i / n
        tuck = math.sin(min(1.0, t * 1.0) * math.pi)
        tuck = smooth(tuck * 1.15)
        rig.clear()
        # Vorwärtsrolle: ganzer Körper dreht +360 Grad um die X-Achse der Hüfte
        rig.add("Pelvis", rx=360.0 * smooth(t))
        rig.pelvis_move = Vector((0, -0.10 * S * math.sin(t * math.pi), -0.30 * S * tuck))
        rig.add("Spine", rx=38 * tuck)
        rig.add("Chest", rx=22 * tuck)
        rig.add("Neck", rx=14 * tuck)
        rig.add("Head", rx=10 * tuck)
        for side in ("L", "R"):
            rig.add("Leg" + side, rx=-105 * tuck)
            rig.add("Knee" + side, rx=125 * tuck)
            rig.add("Foot" + side, rx=30 * tuck)
            rig.add("Arm" + side, rx=-75 * tuck)
            rig.add("Elbow" + side, rx=-95 * tuck)
        rig.apply()
        rig.key(i)
    return act


def death_action(rig, name="Death"):
    n = 54
    act = new_action(rig, name)
    for i in range(n + 1):
        t = i / n
        f = smooth(t / 0.8)                      # Fallen
        settle = smooth((t - 0.8) / 0.2)         # Nachfedern
        rig.clear()
        # nach hinten umkippen: Becken liegt am Ende flach auf dem Rücken
        rig.add("Pelvis", rx=-88.0 * f)
        rig.pelvis_move = Vector((0, 0.42 * S * f, -0.60 * S * f))
        rig.add("Spine", rx=-6 * f + 2 * settle)
        rig.add("Chest", rx=-4 * f)
        rig.add("Neck", rx=-10 * f)
        rig.add("Head", rx=-8 * f)
        for side, k in (("L", 1.0), ("R", -1.0)):
            rig.add("Leg" + side, rx=(-30 + 14 * k) * f, ry=6 * k * f)
            rig.add("Knee" + side, rx=(40 - 20 * k) * f)
            rig.add("Foot" + side, rx=10 * f)
            rig.add("Arm" + side, rx=(30 + 25 * k) * f, ry=(50) * f * (-1 if side == "L" else 1) * -1)
            rig.add("Elbow" + side, rx=-20 * f)
        rig.apply()
        rig.key(i)
    return act


def build_all(rig):
    for stance, tag in (("U", "U"), ("A", "A"), ("Aim", "Aim")):
        idle_action(rig, "Idle_" + tag, stance)
        gait_action(rig, "Walk_" + tag, "Walk", stance)
        gait_action(rig, "Run_" + tag, "Run", stance)
    roll_action(rig)
    death_action(rig)
    search_action(rig)
    rig.clear()
    rig.apply()
    rig.o.animation_data.action = bpy.data.actions.get("Idle_U")
