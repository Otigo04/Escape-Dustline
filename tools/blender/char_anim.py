"""Charakter v5, Teil 3: Animations-Clips, per Skript in Blender gekeyt (60 fps, alle Zyklen nahtlos).

Gelenkdrehungen werden um Welt-Achsen angegeben (relativ zum Elternknochen): +X kippt nach oben zeigende Teile nach vorn,
nach unten zeigende Teile (Arme, Beine) nach hinten. Figur blickt nach -Y, links = +X, +Z oben.
Clips: Idle_X, Walk_X, Run_X mit X = U (ohne Waffe), A / Aim (Pistole getragen / zielend), L / LAim (Langwaffe mit beiden
Händen getragen / zielend), dazu Roll, Death, Search sowie Reload_P und Reload_L (nur Oberkörper, liegt in Unity als Ebene
über den Beinen). Alle Gangzyklen beginnen mit dem Kontakt des linken Fußes, damit Walk und Run phasengleich überblendet werden.

Füße und Hände werden per IK gelöst (Rig.fk, ik_leg, ik_arm): Der Fuß im Stand läuft exakt mit konstanter Geschwindigkeit
nach hinten (kein Rutschen, CYCLE_M muss zu CharacterVisual.WalkCycleDistance / RunCycleDistance passen), und die Waffe
bleibt ruhig in Körperkoordinaten, egal wie Hüfte und Brust schwingen.
"""
import math
import bpy
from mathutils import Euler, Matrix, Quaternion, Vector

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
        self.head0 = {b.name: b.head_local.copy() for b in arm_obj.data.bones}
        self.tail0 = {b.name: b.tail_local.copy() for b in arm_obj.data.bones}
        self.par = {b.name: b.parent.name if b.parent else None for b in arm_obj.data.bones}
        self.order = [b.name for b in arm_obj.data.bones]
        for p in self.pb:
            p.rotation_mode = 'QUATERNION'
        self.last = {}
        self.clear()

    def clear(self):
        self.r = {n: (0.0, 0.0, 0.0) for n in self.rest}
        self.q = {}                           # feste Drehungen (IK), gewinnen gegen r
        self.shift = {}                       # Verschiebung eines Gelenks in Achsen des Elternknochens (Schultern)
        self.pelvis_move = Vector((0, 0, 0))

    def add(self, name, rx=0.0, ry=0.0, rz=0.0):
        a = self.r.get(name, (0.0, 0.0, 0.0))
        self.r[name] = (a[0] + rx, a[1] + ry, a[2] + rz)

    def local(self, name):
        if name in self.q:
            return self.q[name]
        return Euler([math.radians(a) for a in self.r[name]], 'XYZ').to_quaternion()

    def fk(self, name):
        """Drehung (gegenüber dem Ruhezustand) und Kopfposition eines Knochens in Figurkoordinaten."""
        par = self.par[name]
        if par is None:
            return self.local(name), self.head0[name] + self.pelvis_move
        dp, pp = self.fk(par)
        pos = pp + dp @ (self.head0[name] - self.head0[par] + self.shift.get(name, Vector((0, 0, 0))))
        return dp @ self.local(name), pos

    def set_world(self, name, delta):
        """Drehung eines Knochens so setzen, dass er in Figurkoordinaten um delta gegen die Ruhelage gedreht ist."""
        self.q[name] = self.fk(self.par[name])[0].inverted() @ delta

    def apply(self):
        for p in self.pb:
            p.scale = (1.0, 1.0, 1.0)
            p.location = (0.0, 0.0, 0.0)
        self.pb["Head"].scale = (HEAD_SCALE, HEAD_SCALE, HEAD_SCALE)
        for name in self.rest:
            rest = self.rest[name]
            q = rest.inverted() @ self.local(name) @ rest
            # gleiche Hälfte der Quaternion-Kugel wie im Bild davor, sonst springt die Kurve
            if name in self.last and q.dot(self.last[name]) < 0:
                q.negate()
            self.last[name] = q
            self.pb[name].rotation_quaternion = q
        self.pb["Pelvis"].location = self.rest["Pelvis"].inverted() @ self.pelvis_move
        for name, v in self.shift.items():
            self.pb[name].location = self.rest[name].inverted() @ v

    def key(self, frame):
        for p in self.pb:
            p.keyframe_insert('rotation_quaternion', frame=frame)
        for n in ("Pelvis", "ArmL", "ArmR"):
            self.pb[n].keyframe_insert('location', frame=frame)
        self.pb["Head"].keyframe_insert('scale', frame=frame)


# ---------------- Zwei-Knochen-IK ----------------
OVERREACH = {}               # größte Überstreckung je Clip (Meter), zur Kontrolle beim Bauen


def _basis(direction, hinge):
    d = direction.normalized()
    h = (hinge - d * hinge.dot(d)).normalized()
    return Matrix((d, h, d.cross(h))).transposed()


def two_bone(rig, upper, lower, end, target, bend, hinge_sign, label="", soft=0.0):
    """Dreht upper und lower so, dass der Kopf von end auf target liegt. bend: Richtung, in die das Gelenk zeigt.
    soft: ab diesem Anteil der ganzen Länge streckt sich das Glied nur noch zögernd, sonst schnappt das Gelenk zu."""
    a, b, c = rig.head0[upper], rig.head0[lower], rig.head0[end]
    l1, l2 = (b - a).length, (c - b).length
    start = rig.fk(upper)[1]
    line = target - start
    dist = line.length
    over = dist - (l1 + l2) * 0.998
    if over > 0:
        OVERREACH[label] = max(OVERREACH.get(label, 0.0), over)
    if soft and dist > soft * (l1 + l2):
        room = 0.995 - soft
        dist = (l1 + l2) * (soft + room * (1 - math.exp(-(dist / (l1 + l2) - soft) / room)))
    dist = max(abs(l1 - l2) + 0.02, min(dist, (l1 + l2) * 0.998))
    axis = line.normalized()
    side = (bend - axis * bend.dot(axis)).normalized()
    ca = (l1 * l1 + dist * dist - l2 * l2) / (2 * l1 * dist)
    ca = max(-1.0, min(1.0, ca))
    joint = start + axis * (l1 * ca) + side * (l1 * math.sqrt(1 - ca * ca))
    tip = start + axis * dist
    hinge = side.cross(axis) * hinge_sign
    rest_h = Vector((1, 0, 0))
    for name, d0, d1 in ((upper, b - a, joint - start), (lower, c - b, tip - joint)):
        rig.set_world(name, (_basis(d1, hinge) @ _basis(d0, rest_h).transposed()).to_quaternion())


def ik_leg(rig, side, ankle, pitch, yaw=0.0, label=""):
    """Knöchel auf ankle, Fuß um pitch Grad geneigt (+ = Ferse hoch); das Knie zeigt nach vorn."""
    fwd = Vector((math.sin(math.radians(yaw)), -math.cos(math.radians(yaw)), 0))
    two_bone(rig, "Leg" + side, "Knee" + side, "Foot" + side, ankle, fwd, 1.0, label)
    turn = Quaternion((0, 0, 1), math.radians(yaw))
    rig.set_world("Foot" + side, turn @ Quaternion((1, 0, 0), math.radians(pitch)))
    # der Ballen bleibt am Boden, wenn die Ferse abhebt
    if pitch > 0:
        rig.set_world("Toe" + side, turn @ Quaternion((1, 0, 0), math.radians(pitch * 0.35)))


# Griffpunkt der Hände, vom Handgelenk aus im Ruhezustand (HandHold in char5.py, linke Hand gespiegelt)
PALM = {"R": Vector((-0.003, -0.030, -0.035)), "L": Vector((0.003, -0.012, -0.050))}


def ik_arm(rig, side, palm, hand, bend, label=""):
    """Handfläche auf palm, Hand in Drehung hand (Figurkoordinaten), Ellbogen in Richtung bend."""
    two_bone(rig, "Arm" + side, "Elbow" + side, "Hand" + side, palm - hand @ PALM[side], bend, -1.0, label, 0.92)
    rig.set_world("Hand" + side, hand)


def gun_rotation(yaw=0.0, pitch=0.0, roll=0.0):
    """Drehung der rechten Hand, bei der der Lauf nach vorn zeigt. yaw + = zur linken Seite der Figur, pitch + = nach oben."""
    level = Quaternion((1, 0, 0), math.radians(-90))
    return (Quaternion((0, 0, 1), math.radians(yaw)) @ Quaternion((1, 0, 0), math.radians(-pitch))
            @ Quaternion((0, -1, 0), math.radians(roll)) @ level)


def barrel(hand):
    return hand @ Vector((0, 0, -1))


def gun_up(hand):
    return hand @ Vector((0, -1, 0))


def new_action(rig, name):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    rig.o.animation_data_create()
    rig.o.animation_data.action = act
    return act


# ---------------- Gangzyklen ----------------

SOLE = 0.0825                 # Knöchelhöhe bei flachem Fuß
BALL, HEEL = 0.100, 0.085     # Abstand Knöchel zu Ballen / Ferse

GAITS = {
    # fa / fb: Fuß vor / hinter der Hüfte bei Auftritt und Abstoß, duty: Standanteil, lift: Fußhöhe im Schwung, drop: Hüfte tiefer,
    # bob: Auf und Ab, low: Phase der tiefsten Hüfte, strike / off: Fußwinkel bei Auftritt und Abstoß
    "Walk": dict(frames=48, fa=0.170, fb=-0.250, duty=0.58, lift=0.045, drop=0.032, bob=0.008, low=0.03, strike=-14.0, off=34.0,
                 lean=3.0, arm=24.0, elbow=14.0, elbow_add=16.0, pelvis_yaw=5.0, chest_yaw=5.0, sway=0.012, roll=2.0),
    "Run": dict(frames=36, fa=0.185, fb=-0.310, duty=0.25, lift=0.095, drop=0.072, bob=0.018, low=0.135, strike=-8.0, off=46.0,
                lean=12.0, arm=44.0, elbow=62.0, elbow_add=30.0, pelvis_yaw=7.0, chest_yaw=8.0, sway=0.008, roll=2.0),
}
# Weg eines ganzen Zyklus (Meter, ohne ModelScale). Diese Zahlen stehen auch in CharacterVisual.cs.
CYCLE_M = {k: (g["fa"] - g["fb"]) / g["duty"] for k, g in GAITS.items()}

S = 1.0                       # Skalierung für andere Proportionen (Charakter v5: 0,75), nur noch für Roll und Death


def configure(s=1.0, head_scale=None):
    """Beinlängen mit s skalieren. Muss vor build_all() aufgerufen werden."""
    global L1, L2, LEG, S, HEAD_SCALE
    S = s
    L1, L2 = 0.32 * s, 0.29 * s
    LEG = L1 + L2
    if head_scale is not None:
        HEAD_SCALE = head_scale


def planted(f, pitch):
    """Knöchel (vor der Hüfte, Höhe) eines aufgesetzten Fußes: rollt über Ferse (pitch < 0) oder Ballen (pitch > 0) ab."""
    a = math.radians(pitch)
    arm = -HEEL if pitch < 0 else BALL     # Drehpunkt liegt um arm vor dem Knöchel
    return f + arm - (arm * math.cos(a) - SOLE * math.sin(a)), abs(arm) * abs(math.sin(a)) + SOLE * math.cos(a)


def foot_path(u, g):
    """Knöchel vor der Hüfte, Knöchelhöhe und Fußwinkel zur Phase u (0 = Auftritt)."""
    u %= 1.0
    fa, fb, duty = g["fa"], g["fb"], g["duty"]
    if u < duty:
        t = u / duty
        pitch = g["strike"] * (1 - smooth(t / 0.22)) + g["off"] * smooth((t - 0.50) / 0.50) ** 1.3
        f, z = planted(lerp(fa, fb, t), pitch)
        return f, z, pitch
    t = (u - duty) / (1 - duty)
    f0, z0 = planted(fb, g["off"])
    f1, z1 = planted(fa, g["strike"])
    # Der Schwung übernimmt vorn und hinten die Geschwindigkeit des Fußes am Boden: kein Ruck bei Abstoß und Auftritt
    e, k = 0.004, (1 - duty) / 0.004
    a, b = foot_path(duty - 2 * e, g), foot_path(duty - e, g)
    c, d = foot_path(0.0, g), foot_path(e, g)
    mf0, mf1 = (b[0] - a[0]) * k, (d[0] - c[0]) * k
    mz0, mz1 = min((b[1] - a[1]) * k, 0.25), (d[1] - c[1]) * k
    f = hermite(f0, f1, mf0, mf1, t)
    z = hermite(z0, z1, mz0, mz1, t) + g["lift"] * (4 * t * (1 - t)) ** 2
    # nach dem Abstoß klappt der Fuß nach, vor dem Auftritt hebt sich die Spitze
    pitch = lerp(g["off"], g["strike"], smooth(t)) + 14 * math.sin(math.pi * t) ** 2 * (1 - t)
    return f, z, pitch


def hermite(a, b, ma, mb, t):
    t2, t3 = t * t, t * t * t
    return (2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * ma + (-2 * t3 + 3 * t2) * b + (t3 - t2) * mb


def legs(rig, ph, g, label):
    for side, k, off in (("L", 1.0, 0.0), ("R", -1.0, 0.5)):
        f, z, pitch = foot_path(ph + off, g)
        ik_leg(rig, side, Vector((k * 0.108, -f, z)), pitch, 5 * k, label)


# Waffenhaltung in Figurkoordinaten: Griff (rechte Hand) und Lage der Waffe, linke Hand fore Meter weiter vorn am Vorderschaft
HOLDS = {
    # Pistole gesenkt neben der Hüfte, bereit
    "A": dict(grip=(-0.300, -0.225, 0.655), yaw=6, pitch=-28, roll=0, blade=4, shoulder=(0.0, -0.01, 0.0), elbow=(-0.55, 0.9, -0.35)),
    # Pistole einhändig ausgestreckt, rechte Schulter vorn
    "Aim": dict(grip=(-0.215, -0.395, 0.845), yaw=0, pitch=0, roll=0, blade=16, shoulder=(0.02, -0.03, 0.0), elbow=(-0.5, 0.1, -0.9)),
    # Langwaffe quer vor der Brust, beide Hände dran
    "L": dict(grip=(-0.165, -0.290, 0.690), yaw=52, pitch=18, roll=-8, blade=-14, shoulder=(0.03, -0.07, 0.0), elbow=(-0.8, 0.5, -0.4),
              fore=0.180, shoulder_l=(-0.09, -0.09, -0.02), elbow_l=(0.8, 0.0, -0.7)),
    # Langwaffe im Anschlag, linke Schulter vorn
    "LAim": dict(grip=(-0.095, -0.310, 0.825), yaw=0, pitch=0, roll=0, blade=-24, shoulder=(0.05, -0.09, 0.0), elbow=(-0.9, 0.2, -0.5),
                 fore=0.180, shoulder_l=(-0.10, -0.10, -0.02), elbow_l=(0.75, 0.0, -0.75)),
}


def hold_arms(rig, h, move=Vector((0, 0, 0)), yaw=0.0, pitch=0.0, roll=0.0, label=""):
    """Rechte Hand an den Griff, bei Langwaffen die linke an den Vorderschaft."""
    hand = gun_rotation(h["yaw"] + yaw, h["pitch"] + pitch, h["roll"] + roll)
    grip = Vector(h["grip"]) + move
    rig.shift["ArmR"] = Vector(h["shoulder"])
    ik_arm(rig, "R", grip, hand, Vector(h["elbow"]), label + " R")
    if "fore" in h:
        rig.shift["ArmL"] = Vector(h["shoulder_l"])
        # Hand von unten am Vorderschaft
        fore = grip + barrel(hand) * h["fore"] + gun_up(hand) * 0.025
        ik_arm(rig, "L", fore, hand, Vector(h["elbow_l"]), label + " L")


def blade(rig, degrees):
    """Dreht die Schultern gegen die Hüfte, der Blick bleibt vorn."""
    rig.add("Spine", rz=degrees * 0.4)
    rig.add("Chest", rz=degrees * 0.6)
    rig.add("Neck", rz=-degrees * 0.5)
    rig.add("Head", rz=-degrees * 0.5)


def upper_body(rig, ph, g, stance, bob, label):
    """Rumpf, Kopf und Arme eines Gangzyklus (ph 0..1)."""
    c, s = math.cos(2 * math.pi * ph), math.sin(2 * math.pi * ph)
    c2 = math.cos(4 * math.pi * (ph - g["low"]))
    aiming = stance in ("Aim", "LAim")
    lean = g["lean"] * (AIM_LEAN if aiming else 1.0)
    # beim Zielen gleicht die Wirbelsäule die Hüfte aus, die Schultern bleiben ruhig
    turn = -g["pelvis_yaw"] * c                      # Hüfte: das vordere Bein nimmt seine Seite mit
    chest = g["chest_yaw"] * c * (0.0 if aiming else 0.45 if stance == "L" else 1.0)
    twist = -turn + chest
    rig.add("Spine", rx=lean * 0.55, rz=0.5 * twist, ry=-g["roll"] * s * (1.0 if aiming else 0.6))
    rig.add("Chest", rx=lean * 0.45, rz=0.5 * twist)
    # der Kopf schaut geradeaus
    rig.add("Neck", rx=-lean * 0.45, rz=-chest * 0.5)
    rig.add("Head", rx=-lean * 0.45 + (0.4 if aiming else 0.9) * c2, rz=-chest * 0.5)

    fwdL, fwdR = 0.5 - 0.5 * c, 0.5 + 0.5 * c        # 1, wenn der Arm vorn ist
    if stance == "U":
        rig.add("ArmL", rx=g["arm"] * c + 4, ry=-5)
        rig.add("ArmR", rx=-g["arm"] * c + 4, ry=5)
        rig.add("ElbowL", rx=-(g["elbow"] + g["elbow_add"] * fwdL))
        rig.add("ElbowR", rx=-(g["elbow"] + g["elbow_add"] * fwdR))
        return

    h = HOLDS[stance]
    blade(rig, h["blade"])
    # die Waffe federt den Schritt ab: ein Teil des Auf und Ab, beim Tragen schwingt sie etwas mit
    soft = 0.35 if aiming else 0.8
    k = g["arm"] / 44.0
    move = Vector((0, -lean * 0.0012, bob * soft))
    if stance == "A":
        hold_arms(rig, h, move + Vector((0, 0.045 * k * c, 0.012 * k * c2)), pitch=-5 * k * c, label=label)
    elif stance == "L":
        hold_arms(rig, h, move + Vector((0.012 * k * s, 0.0, 0.010 * k * c2)), yaw=3 * k * s, pitch=2.5 * k * c, label=label)
    else:
        hold_arms(rig, h, move, label=label)
    if stance == "A":
        rig.add("ArmL", rx=g["arm"] * c * 0.8 + 4, ry=-5)
        rig.add("ElbowL", rx=-(g["elbow"] + g["elbow_add"] * fwdL))
    elif stance == "Aim":
        rig.add("ArmL", rx=10 + 5 * k * c, ry=-14)
        rig.add("ElbowL", rx=-62)


# Anteil der Vorneigung beim Zielen (CharacterVisual.AimLean)
AIM_LEAN = 0.35


def gait_action(rig, name, kind, stance):
    g = GAITS[kind]
    act = new_action(rig, name)
    n = g["frames"]
    for i in range(n + 1):
        ph = (i % n) / n
        s, c = math.sin(2 * math.pi * ph), math.cos(2 * math.pi * ph)
        rig.clear()
        bob = -g["bob"] * math.cos(4 * math.pi * (ph - g["low"]))
        rig.pelvis_move = Vector((g["sway"] * s, 0.0, bob - g["drop"]))
        rig.add("Pelvis", rx=2.0 if kind == "Walk" else 5.0, ry=g["roll"] * s * 0.6, rz=-g["pelvis_yaw"] * c)
        rig.add("Spine", rx=-2.0 if kind == "Walk" else -5.0)
        legs(rig, ph, g, name + " leg")
        upper_body(rig, ph, g, stance, bob, name)
        rig.apply()
        rig.key(i)
    return act


def idle_action(rig, name, stance):
    """Ruhig stehen: ein Atemzug in 4 s, das Gewicht wandert dabei langsam; die Füße stehen fest (IK)."""
    n = 240
    act = new_action(rig, name)
    aiming = stance in ("Aim", "LAim")
    calm = 0.5 if aiming else 1.0
    for i in range(n + 1):
        w = 2 * math.pi * (i % n) / n
        rig.clear()
        # Einatmen etwas schneller als Ausatmen
        breath = math.sin(w + 0.35 * math.sin(w))
        sway = math.sin(w + 0.9) * calm
        rig.pelvis_move = Vector((0.007 * sway, 0, -0.016 + 0.003 * breath))
        rig.add("Pelvis", rz=1.0 * sway, ry=0.8 * sway)
        rig.add("Spine", rx=0.6 * breath * calm + 1.0, rz=-0.6 * sway, ry=-0.5 * sway)
        rig.add("Chest", rx=-1.6 * breath * calm, rz=-0.4 * sway)
        rig.add("Neck", rx=0.5 * breath * calm - 0.5)
        rig.add("Head", rx=0.5 * breath * calm - 0.5, rz=0.0 if aiming else 2.2 * math.sin(w - 0.6))
        # hüftbreiter Stand, beim Zielen ein Fuß weiter vorn
        fL, fR = {"Aim": (-0.045, 0.050), "LAim": (0.060, -0.055)}.get(stance, (0.012, -0.012))
        ik_leg(rig, "L", Vector((0.130, -fL, SOLE)), 0.0, 9, name + " leg")
        ik_leg(rig, "R", Vector((-0.130, -fR, SOLE)), 0.0, -9, name + " leg")
        if stance != "U":
            h = HOLDS[stance]
            blade(rig, h["blade"])
            hold_arms(rig, h, Vector((0, 0, 0.004 * breath * calm)), pitch=0.8 * breath * calm, label=name)
        if stance in ("U", "A"):
            rig.add("ArmL", rx=3 + 1.2 * breath, ry=-5 - 0.8 * breath)
            rig.add("ElbowL", rx=-14 - 1.5 * breath)
        if stance == "U":
            rig.add("ArmR", rx=3 + 1.2 * breath, ry=5 + 0.8 * breath)
            rig.add("ElbowR", rx=-14 - 1.5 * breath)
        if stance == "Aim":
            rig.add("ArmL", rx=10, ry=-14)
            rig.add("ElbowL", rx=-62)
        rig.apply()
        rig.key(i)
    return act


def track(keys, t):
    """Weiche Folge von Stützpunkten [(t, werte), ...], werte = Tupel."""
    for (t0, a), (t1, b) in zip(keys, keys[1:]):
        if t <= t1:
            k = smooth((t - t0) / (t1 - t0))
            return [lerp(x, y, k) for x, y in zip(a, b)]
    return list(keys[-1][1])


def reload_action(rig, name, long_gun):
    """Nachladen, normiert auf 0..1 (Unity streckt es auf die Nachladezeit): Waffe kippen, altes Magazin weg, linke Hand zum
    Gürtel, neues Magazin rein, durchladen. Nur ab der Wirbelsäule benutzt, die Beine kommen aus dem Gang."""
    n = 90
    act = new_action(rig, name)
    # Griff x y z, yaw, pitch, roll
    if long_gun:
        gun = [(0.0, (-0.130, -0.320, 0.750, 14, 6, 0)), (0.14, (-0.075, -0.275, 0.740, 28, 24, -26)), (0.50, (-0.075, -0.275, 0.735, 28, 22, -26)),
               (0.58, (-0.075, -0.275, 0.765, 28, 26, -22)), (0.70, (-0.085, -0.280, 0.745, 24, 14, 8)), (0.86, (-0.100, -0.295, 0.750, 18, 10, 6)),
               (1.0, (-0.130, -0.320, 0.750, 14, 6, 0))]
        mag, top = (0.0, 0.085, -0.09), (0.0, 0.10, 0.10)
    else:
        gun = [(0.0, (-0.170, -0.310, 0.760, 8, 8, 0)), (0.14, (-0.060, -0.270, 0.790, 26, 30, -20)), (0.50, (-0.060, -0.270, 0.785, 26, 28, -20)),
               (0.58, (-0.060, -0.270, 0.815, 26, 32, -16)), (0.70, (-0.070, -0.275, 0.790, 20, 8, 4)), (0.86, (-0.090, -0.285, 0.780, 16, 8, 2)),
               (1.0, (-0.170, -0.310, 0.760, 8, 8, 0))]
        mag, top = (0.0, 0.0, -0.09), (0.0, 0.07, 0.12)
    # Weg der linken Hand: Anteile (Vorderschaft, Magazin, Gürtel, Verschluss hinten)
    left = [(0.0, (1, 0, 0, 0, 0)), (0.13, (0, 1, 0, 0, 0)), (0.18, (0, 1, 0, 0, 0)), (0.34, (0, 0, 1, 0, 0)), (0.40, (0, 0, 1, 0, 0)),
            (0.54, (0, 1, 0, 0, 0)), (0.60, (0, 1, 0, 0, 0)), (0.70, (0, 0, 0, 1, 0)), (0.78, (0, 0, 0, 0, 1)), (0.84, (0, 0, 0, 1, 0)),
            (1.0, (1, 0, 0, 0, 0))]
    belt = Vector((0.190, -0.265, 0.660))
    for i in range(n + 1):
        t = i / n
        rig.clear()
        gx, gy, gz, yaw, pitch, roll = track(gun, t)
        look = smooth(t / 0.15) * (1 - smooth((t - 0.6) / 0.25))
        blade(rig, -18.0 if long_gun else -12.0)
        rig.add("Chest", rx=4 * look)
        rig.add("Neck", rx=5 * look)
        rig.add("Head", rx=9 * look, rz=-6 * look)
        hand = gun_rotation(yaw, pitch, roll)
        grip = Vector((gx, gy, gz))
        rig.shift["ArmR"] = Vector((0.04, -0.07, 0.0))
        rig.shift["ArmL"] = Vector((-0.10, -0.10, -0.02))
        ik_arm(rig, "R", grip, hand, Vector((-0.9, 0.2, -0.5)), name + " R")
        at = lambda o: grip + hand @ Vector((o[0], -o[2], -o[1]))   # (seitlich, vorn, oben) an der Waffe
        points = [at((0, 0.180, 0.025)) if long_gun else at((0.03, 0.02, -0.03)), at(mag), belt, at(top), at((top[0], top[1] - 0.075, top[2]))]
        weights = track(left, t)
        palm = sum((p * w for p, w in zip(points, weights)), Vector((0, 0, 0)))
        # auf dem Weg zum Gürtel und zurück um die Waffe herum
        palm += Vector((0.05, -0.02, 0)) * 4 * weights[1] * weights[2]
        ik_arm(rig, "L", palm, hand.slerp(Quaternion((1, 0, 0), math.radians(-35)), weights[2]), Vector((0.8, 0.1, -0.6)), name + " L")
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


ROLL_SPIN_END = 0.78          # danach steht die Figur auf; Unity blendet dort in den Lauf zurück (CharacterVisual.RollOut)


def roll_action(rig, name="Roll"):
    """Ausweichrolle: eintauchen, über den Rücken rollen, auf die Füße kommen. Der tiefste Punkt bleibt dabei am Boden."""
    n = 36
    act = new_action(rig, name)
    for i in range(n + 1):
        t = i / n
        spin = smooth(t / ROLL_SPIN_END)
        spin = lerp(t / ROLL_SPIN_END, spin, 0.6) if t < ROLL_SPIN_END else 1.0
        tuck = smooth(t / 0.25) * (1 - smooth((t - 0.62) / 0.30))
        rise = smooth((t - 0.62) / 0.16) * (1 - smooth((t - 0.80) / 0.20))   # Hocke beim Aufkommen
        rig.clear()
        rig.add("Pelvis", rx=360.0 * spin)
        rig.add("Spine", rx=40 * tuck + 14 * rise + 4)
        rig.add("Chest", rx=26 * tuck + 8 * rise + 4)
        rig.add("Neck", rx=22 * tuck - 8 * rise - 4)
        rig.add("Head", rx=18 * tuck - 10 * rise - 4)
        for side, k in (("L", 1.0), ("R", -1.0)):
            # Schrittstellung beim Aufkommen: links vorn
            rig.add("Leg" + side, rx=-112 * tuck - (52 + 16 * k) * rise - 8 * k * (1 - tuck))
            rig.add("Knee" + side, rx=128 * tuck + 78 * rise + 14 * (1 - tuck))
            rig.add("Foot" + side, rx=18 * tuck - (26 - 16 * k) * rise - 8 * (1 - tuck))
            rig.add("Arm" + side, rx=-70 * tuck - 30 * rise - 6, ry=-6 * k)
            rig.add("Elbow" + side, rx=-100 * tuck - 50 * rise - 20)
        rig.pelvis_move = Vector((0, 0, 0))
        rig.pelvis_move.z = -lowest(rig)
        rig.apply()
        rig.key(i)
    return act


# grobe Hülle der Figur: Punkte je Knochen (Ruhelage), damit Rolle und Tod auf dem Boden liegen statt darin
HULL = {
    "Head": [(x * 0.21, y * 0.21, 1.10 + z * 0.21) for x, y, z in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, .7, .7), (0, -.7, .7), (0, .7, -.7))],
    "Chest": [(x, y, z) for x in (-0.2, 0.2) for y in (-0.25, 0.25) for z in (0.78, 0.96)],
    "Pelvis": [(x, y, z) for x in (-0.15, 0.15) for y in (-0.19, 0.19) for z in (0.48, 0.62)],
}
for _k, _s in ((1, "L"), (-1, "R")):
    HULL["Foot" + _s] = [(_k * 0.12, y, z) for y, z in ((0.10, 0.0), (-0.18, 0.0), (0.09, 0.16))]
    HULL["Knee" + _s] = [(_k * 0.12, y, 0.30) for y in (-0.11, 0.10)]
    HULL["Elbow" + _s] = [(_k * 0.325, y, 0.70) for y in (-0.08, 0.08)]
    HULL["Hand" + _s] = [(_k * 0.338, -0.02, 0.42)]


def lowest(rig):
    z = []
    for bone, points in HULL.items():
        d, p = rig.fk(bone)
        z += [(p + d @ (Vector(q) - rig.head0[bone])).z for q in points]
    return min(z)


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


STANCES = ("U", "A", "Aim", "L", "LAim")


def build_all(rig):
    OVERREACH.clear()
    for stance in STANCES:
        idle_action(rig, "Idle_" + stance, stance)
        gait_action(rig, "Walk_" + stance, "Walk", stance)
        gait_action(rig, "Run_" + stance, "Run", stance)
    roll_action(rig)
    death_action(rig)
    search_action(rig)
    reload_action(rig, "Reload_P", False)
    reload_action(rig, "Reload_L", True)
    rig.clear()
    rig.apply()
    rig.o.animation_data.action = bpy.data.actions.get("Idle_U")
    print("cycles (m):", {k: round(v, 4) for k, v in CYCLE_M.items()})
    print("overreach (m):", {k: round(v, 3) for k, v in OVERREACH.items() if v > 0.004})
