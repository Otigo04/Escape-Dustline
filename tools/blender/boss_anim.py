"""Moves of the bosses (Industrial Zone, Harvest Fields, Tungelheim Depot, Blackpine Forest, Kestrel Quarry, Old Tungelheim, Checkpoint Zero, Rust Harbor), keyed by script on the skeleton of char5.py (60 fps).

They go into their own file, Art/Models/BossClips.fbx (skeleton and clips, no mesh), so Character.fbx and everybody who
uses it stays as it is. In Unity: Dustline > Build Boss Clips. Played by Scripts/Enemies/Industrial/BossAnimator.cs; the
contact times below have to match Scripts/Enemies/Industrial/BossMoves.cs (BossMoveTests compares the lengths).

    blender -b --factory-startup --python tools/blender/render_boss_anim.py -- [export] [sheets] [check] [only=Foreman_Slam,...]

A move is a list of keys K(seconds, channel=value ...). A channel is only keyed where it is named; in between it runs
through its keys without overshoot (monotone cubic), so a pose that is passed does not stop the movement. hit=True: the
channels of this key arrive at full speed and stop dead (the contact frame).
Axes as in char_anim.py: the figure looks to -Y, its left is +X, +Z is up. Channels:
  p   pelvis offset (m)            pr, sp, ch, ne, he  turn of pelvis, spine, chest, neck, head (degrees around X Y Z:
      +X bends forward, +Y leans to the left, +Z turns to the left)
  fl, fr  ankle x, y, height of the sole above the floor, pitch (+ = heel up), yaw
  rp, lp  palm of the right / left hand      ra, la  turn of that hand, made with tool() or plate()
  re, le  where the elbow points             rs, ls  shift of the shoulder
  tw  (the Reaper, the Poacher) the left hand on the shaft in the right one: metres from it, share
"""
import math
import random
from mathutils import Euler, Matrix, Quaternion, Vector
import char_anim as ca

SOLE = ca.SOLE
CLIPS = {}        # name -> (seconds, function(rig, t))
CONTACT = {}      # name -> second of the contact, for the sheets
KEYS = {}         # name -> seconds of the keys, for the sheets
CYCLES = {}       # name -> meters of one cycle (model size)


# ---------------- channels ----------------

def tool(direction, up=(0, 0, 1)):
    """Turn of a hand that holds a gun or a shaft along direction; up is where the top of the tool points."""
    d = Vector(direction).normalized()
    u = Vector(up)
    u = u - d * u.dot(d)
    if u.length < 1e-3:
        u = Vector((0, 1, 0)) - d * d.y
    u.normalize()
    a, b = Vector((0, 0, -1)), Vector((0, -1, 0))        # barrel and top while the arm hangs down
    return (Matrix((d, u, d.cross(u))).transposed() @ Matrix((a, b, a.cross(b)))).to_quaternion()


def plate(pitch=0.0, roll=0.0, yaw=0.0):
    """Turn of the left hand with the car door: 0 = upright in front; pitch + = top forward, yaw + = to the left side."""
    return (Quaternion((0, 0, 1), math.radians(yaw)) @ Quaternion((0, 1, 0), math.radians(roll))
            @ Quaternion((1, 0, 0), math.radians(pitch)))


class K:
    def __init__(self, t, hit=False, **ch):
        self.t, self.hit, self.ch = t, hit, ch


class Curve:
    """Monotone cubic through (t, vector); a hit key is reached at full speed and left from rest."""

    def __init__(self, keys):
        self.t = [k[0] for k in keys]
        self.v = [list(k[1]) for k in keys]
        self.hit = [k[2] for k in keys]
        if len(self.v[0]) == 4:
            for a, b in zip(self.v, self.v[1:]):
                if sum(x * y for x, y in zip(a, b)) < 0:
                    b[:] = [-x for x in b]
        n, dim = len(keys), len(self.v[0])
        s = [[(self.v[i + 1][d] - self.v[i][d]) / (self.t[i + 1] - self.t[i]) for d in range(dim)] for i in range(n - 1)]
        self.a = [[0.0] * dim for _ in range(n)]          # slope when leaving
        self.b = [[0.0] * dim for _ in range(n)]          # slope when arriving
        for i in range(n):
            for d in range(dim):
                if self.hit[i]:
                    self.b[i][d] = 1.9 * s[i - 1][d] if i else 0.0
                elif 0 < i < n - 1 and s[i - 1][d] * s[i][d] > 0:
                    w0, w1 = 2 * (self.t[i + 1] - self.t[i]) + self.t[i] - self.t[i - 1], self.t[i + 1] - self.t[i] + 2 * (self.t[i] - self.t[i - 1])
                    self.a[i][d] = self.b[i][d] = (w0 + w1) / (w0 / s[i - 1][d] + w1 / s[i][d])

    def __call__(self, t):
        if t <= self.t[0]:
            return self.v[0]
        for i in range(len(self.t) - 1):
            if t <= self.t[i + 1]:
                h = self.t[i + 1] - self.t[i]
                k = (t - self.t[i]) / h
                return [ca.hermite(x, y, m * h, n * h, k) for x, y, m, n in zip(self.v[i], self.v[i + 1], self.a[i], self.b[i + 1])]
        return self.v[-1]


REST = dict(p=(0, 0, -0.05), pr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), ne=(0, 0, 0), he=(0, 0, 0),
            fl=(0.18, 0, 0, 0, 14), fr=(-0.18, 0, 0, 0, -14), re=(-0.6, 0.3, -0.7), le=(0.7, 0.3, -0.7), rs=(0, 0, 0), ls=(0, 0, 0))


def tread(pitch):
    """How high the ankle is over the floor while the ball (or the heel) of a foot at this pitch rests on it."""
    a = math.radians(pitch)
    toe = 0.08 * math.sin(math.radians(pitch * (0.35 if pitch < 60 else 1.0))) if pitch > 0 else 0.0
    return (ca.BALL if pitch > 0 else ca.HEEL) * abs(math.sin(a)) + SOLE * max(0.0, math.cos(a)) + toe


def put(rig, v, label=""):
    """Sets the skeleton to the pose v (channel -> value)."""
    rig.clear()
    rig.pelvis_move = Vector(v["p"])
    for bone, ch in (("Pelvis", "pr"), ("Spine", "sp"), ("Chest", "ch"), ("Neck", "ne"), ("Head", "he")):
        rig.add(bone, *v[ch])
    hips = rig.fk("Pelvis")[0]
    for side, ch in (("L", "fl"), ("R", "fr")):
        x, y, z, pitch, yaw = v[ch]
        turn = Quaternion((0, 0, 1), math.radians(yaw))
        ca.two_bone(rig, "Leg" + side, "Knee" + side, "Foot" + side, Vector((x, y, tread(pitch) + z)), hips @ (turn @ Vector((0, -1, 0))), 1.0, label + " leg", 0.97)
        rig.set_world("Foot" + side, turn @ Quaternion((1, 0, 0), math.radians(pitch)))
        if 0 < pitch < 60:
            rig.set_world("Toe" + side, turn @ Quaternion((1, 0, 0), math.radians(pitch * 0.35)))
    if "tw" in v:
        # the left hand holds the shaft: at along from the right one, by this much
        along, much = v["tw"]
        much = max(0.0, min(1.0, much))
        q = Quaternion(v["ra"]).normalized()
        v = {**v, "lp": Vector(v["lp"]).lerp(Vector(v["rp"]) + q @ Vector((0, 0, -along)), much), "la": Quaternion(v["la"]).normalized().slerp(q, much)}
    for side, pos, turn, bend, shift in (("R", "rp", "ra", "re", "rs"), ("L", "lp", "la", "le", "ls")):
        q = Quaternion(v[turn]).normalized()
        # the shoulder reaches along, up to 9 cm, before the arm is stretched out
        s = Vector(v[shift])
        rig.shift["Arm" + side] = s
        goal = Vector(v[pos]) - q @ ca.PALM[side]
        dp, at = rig.fk("Arm" + side)
        lack = (goal - at).length - 0.335
        if lack > 0:
            rig.shift["Arm" + side] = s + rig.fk("Chest")[0].inverted() @ ((goal - at).normalized() * min(lack, 0.09))
        ca.ik_arm(rig, side, Vector(v[pos]), q, Vector(v[bend]), label + " " + side)


FLOOR = None      # function(rig) -> lowest point of the body, set by render_boss_anim.py


def move(name, seconds, base, keys, contact=None, tremble=(), back=True, ground=False):
    """A move from the pose base through the keys, back to base at the end. tremble: (from, to, degrees) strain or shock."""
    all_keys = [K(0.0, **base)] + list(keys) + ([K(seconds, **base)] if back else [])
    curves = {ch: Curve([(k.t, k.ch[ch], k.hit) for k in all_keys if ch in k.ch]) for ch in base}

    def pose(rig, t):
        v = {ch: c(t) for ch, c in curves.items()}
        for a, b, deg in tremble:
            if a < t < b:
                k = deg * min(1.0, (t - a) / 0.08, (b - t) / 0.08)
                n = [math.sin(t * f + o) for f, o in ((83, 0), (97, 1.3), (71, 2.1), (113, 0.4))]
                v["ch"] = [x + k * y for x, y in zip(v["ch"], (n[0], n[1], n[2] * 0.6))]
                v["he"] = [x + k * y for x, y in zip(v["he"], (n[1], n[3], n[0]))]
                for ch, j in (("rp", 0), ("lp", 2)):
                    v[ch] = [x + k * 0.0035 * y for x, y in zip(v[ch], (n[j], n[j + 1], n[3 - j]))]
        put(rig, v, name)
        if ground and FLOOR:
            for _ in range(2):
                low = FLOOR(rig)
                if low < 0.0:
                    v["p"] = [v["p"][0], v["p"][1], v["p"][2] - low]
                    put(rig, v, name)

    CLIPS[name] = (seconds, pose)
    KEYS[name] = sorted({round(k.t, 3) for k in all_keys})
    if contact is not None:
        CONTACT[name] = contact


def loop(name, seconds, base, change):
    """An endless pose: change(v, w) edits the pose v for the angle w (0 to 2 pi)."""

    def pose(rig, t):
        v = {ch: list(x) for ch, x in base.items()}
        change(v, 2 * math.pi * (t / seconds))
        put(rig, v, name)

    CLIPS[name] = (seconds, pose)


def inc(v, ch, *d):
    v[ch] = [a + b for a, b in zip(v[ch], d)] + list(v[ch][len(d):])


def walk(name, base, g, frames=60):
    """A heavy gait. Legs as in char_anim.foot_path, wide; the trunk falls into every step and swings against the hips."""
    CYCLES[name] = (g["fa"] - g["fb"]) / g["duty"]

    def pose(rig, t):
        ph = (t / (frames / 60.0)) % 1.0
        c, s = math.cos(2 * math.pi * ph), math.sin(2 * math.pi * ph)
        # lowest just after the foot is down: the weight drops onto it, then is pushed up slowly
        w = 4 * math.pi * (ph - g["low"])
        bob = -g["bob"] * (math.cos(w) + 0.25 * math.cos(2 * w))
        v = {ch: list(x) for ch, x in base.items()}
        v["p"] = [g["sway"] * s, base["p"][1], bob - g["drop"]]
        v["pr"] = [base["pr"][0], g["roll"] * s, -g["hips"] * c]
        inc(v, "sp", 1.5 * math.cos(w), -g["roll"] * s * 0.4, g["hips"] * c + 0.5 * g["chest"] * c)
        inc(v, "ch", 2.0 * math.cos(w - 0.6), -g["roll"] * s * 0.9, 0.5 * g["chest"] * c)
        inc(v, "he", -2.5 * math.cos(w - 1.2), g["roll"] * s * 0.6, -g["chest"] * c)
        k = g["swing"]
        for ch, sx in (("rp", -1), ("lp", 1)):
            side = c * sx
            inc(v, ch, g["sway"] * s, -k[ch] * side, bob * 0.9 + 0.012 * math.cos(w - 0.9))
        for ch, sx, off in (("fl", 1, 0.0), ("fr", -1, 0.5)):
            f, z, pitch = ca.foot_path(ph + off, g)
            v[ch] = [sx * g["wide"], -f, z - ca.planted(0.0, pitch)[1], pitch, sx * g["toes"]]
        put(rig, v, name)

    CLIPS[name] = (frames / 60.0, pose)


def on(base, **ch):
    return {**base, **ch}


# ---------------- The Foreman: rivet cannon right, sledgehammer left ----------------

F_AIM = on(REST, p=(0, 0, -0.065), pr=(3, 0, 0), sp=(5, 0, 6), ch=(4, 0, 8), ne=(-3, 0, -6), he=(-5, 0, -8),
           fl=(0.18, -0.11, 0, 0, 12), fr=(-0.20, 0.10, 0, 0, -24),
           rp=(-0.36, -0.36, 0.83), ra=tool((0.04, -1, 0)), re=(-0.8, 0.1, -0.7),
           lp=(0.46, -0.20, 0.80), la=tool((0.10, 0.50, 0.86), (0, -1, 0)), le=(0.8, 0.5, -0.5))
F_IDLE = on(F_AIM, p=(-0.02, 0, -0.045), pr=(0, -2, 0), sp=(5, 1, 0), ch=(4, 2, -4), ne=(0, 0, 2), he=(-3, 0, 2),
            fl=(0.20, -0.06, 0, 0, 22), fr=(-0.17, 0.03, 0, 0, -16),
            rp=(-0.40, -0.12, 0.54), ra=tool((-0.12, -0.80, -0.55)), re=(-0.7, 0.7, -0.2),
            lp=(0.45, -0.27, 0.86), la=tool((0.10, -0.10, -1), (0, -1, 0)), le=(0.9, 0.4, -0.1))
F_CARRY = on(F_AIM, p=(0, 0, -0.07), pr=(4, 0, 0), sp=(7, 0, 0), ch=(5, 0, 0), ne=(-4, 0, 0), he=(-5, 0, 0),
             rp=(-0.40, -0.27, 0.70), ra=tool((0.05, -1, -0.10)), re=(-0.7, 0.6, -0.4))


def foreman():
    def idle(v, w):
        b, s = math.sin(w + 0.35 * math.sin(w)), math.sin(w + 0.9)
        inc(v, "p", 0.028 * s, 0, 0.009 * b)
        inc(v, "pr", 0, 2.5 * s, 0)
        inc(v, "sp", 2.0 * b, 1.5 * s, 0)
        inc(v, "ch", -5.5 * b, 1.0 * s, 2.5 * s)
        inc(v, "he", 3.0 * b, 0, 11 * math.sin(w - 0.8))
        inc(v, "rp", 0.012 * s, 0, 0.012 * b)
        inc(v, "rs", 0, 0, 0.016 * b)
        inc(v, "ls", 0, 0, 0.016 * b)
    loop("Foreman_Idle", 4.0, F_IDLE, idle)

    def aim(v, w):
        b, s = math.sin(w), math.sin(w + 0.9)
        inc(v, "p", 0.022 * s, 0, 0.011 * b)
        inc(v, "sp", 2.0 * b, 2.0 * s, 0)
        inc(v, "ch", -4.5 * b, 0, 1.5 * s)
        inc(v, "he", 1.4 * b, 0, -1.2 * s)
        inc(v, "rp", 0.004 * s, 0, 0.007 * b)
        inc(v, "lp", 0.012 * s, 0, 0.026 * b)
        inc(v, "ls", 0, 0, 0.014 * b)
    loop("Foreman_Aim", 2.2, F_AIM, aim)

    walk("Foreman_Walk", F_CARRY, dict(fa=0.215, fb=-0.315, duty=0.50, lift=0.085, drop=0.085, bob=0.020, low=0.07, strike=-10.0, off=40.0,
                                       sway=0.045, roll=8.5, hips=10.0, chest=13.0, wide=0.165, toes=12, swing=dict(rp=0.05, lp=0.025)))

    # the blow: heaves the hammer over the head, a leg up, and comes down with everything he has
    move("Foreman_Slam", 1.8, F_AIM, [
        K(0.14, p=(0.02, 0.02, -0.12), sp=(10, 4, -8), ch=(8, 3, -12), he=(-14, 0, 14), lp=(0.50, -0.12, 0.72), la=tool((0.25, 0.70, 0.60), (0, -1, 0)),
          rp=(-0.40, -0.28, 0.74), fl=(0.18, -0.11, 0, 0, 12)),
        K(0.38, p=(-0.02, 0.06, -0.03), pr=(-5, -4, 0), sp=(-9, -3, -8), ch=(-10, -3, -12), he=(6, 0, 16), lp=(0.42, -0.06, 1.14), la=tool((0.10, 0.45, 0.9), (0, -1, 0)),
          rp=(-0.56, -0.20, 0.86), ra=tool((-0.75, -0.65, 0.05)), fl=(0.18, -0.14, 0.03, 10, 12), ls=(0, 0, 0.05), le=(0.9, -0.1, 0.1)),
        K(0.60, p=(-0.05, 0.07, 0.0), pr=(-9, -5, 0), sp=(-14, -3, -4), ch=(-13, -2, -6), he=(14, 0, 9), lp=(0.36, 0.03, 1.28), la=tool((-0.02, 0.62, 0.78), (0, -1, 0)),
          rp=(-0.62, -0.10, 0.98), ra=tool((-0.9, -0.40, 0.12)), fl=(0.18, -0.22, 0.13, 6, 10), ls=(0, 0.02, 0.09), le=(0.9, -0.2, 0.2)),
        K(0.76, p=(-0.05, 0.09, 0.005), pr=(-11, -5, 0), sp=(-17, -3, -3), ch=(-16, -2, -4), he=(18, 0, 7), lp=(0.36, 0.07, 1.29), la=tool((-0.03, 0.80, 0.60), (0, -1, 0)),
          rp=(-0.63, -0.06, 1.0), fl=(0.18, -0.27, 0.16, -8, 8)),
        K(0.83, p=(-0.02, 0.0, -0.05), sp=(4, 0, 0), ch=(2, 0, 0), lp=(0.33, -0.42, 1.08), la=tool((-0.05, -0.45, 0.9), (0, -1, 0.3))),
        K(0.90, True, p=(0, -0.10, -0.20), pr=(13, 0, 0), sp=(24, 0, 0), ch=(22, 0, 6), he=(-26, 0, -4), lp=(0.27, -0.54, 0.55), la=tool((-0.20, -0.84, -0.50), (0, -0.5, 1)),
          rp=(-0.58, 0.02, 0.66), ra=tool((-0.75, -0.65, -0.05)), fl=(0.20, -0.33, 0, 0, 10), fr=(-0.20, 0.17, 0, 24, -20), le=(0.9, 0.2, 0.3), ls=(0, 0, 0)),
        K(0.96, p=(0, -0.11, -0.235), sp=(28, 0, 0), ch=(25, 0, 6), he=(-20, 0, -4), rp=(-0.56, 0.0, 0.60)),
        K(1.06, p=(0, -0.10, -0.205), sp=(24, 0, 0), ch=(22, 0, 6), he=(-28, 0, -4), rp=(-0.52, -0.08, 0.66), lp=(0.27, -0.54, 0.555)),
        K(1.22, p=(0.0, -0.09, -0.20), sp=(25, 0, 0), ch=(22, 0, 4), lp=(0.27, -0.54, 0.55), la=tool((-0.20, -0.84, -0.50), (0, -0.5, 1)), fl=(0.20, -0.33, 0, 0, 10)),
        K(1.34, p=(0.02, 0.0, -0.17), sp=(20, 0, 0), ch=(14, 0, -4), he=(-22, 0, 4), lp=(0.28, -0.48, 0.58), la=tool((-0.18, -0.86, -0.46), (0, -0.5, 1)), rp=(-0.44, -0.26, 0.76),
          ra=tool((-0.25, -1, 0))),
        K(1.46, p=(0, 0.05, -0.06), pr=(-2, 0, 0), sp=(-5, 2, 2), ch=(-6, 3, 0), he=(4, 0, -2), lp=(0.40, -0.36, 0.86), la=tool((0.12, -0.45, 0.88), (0, -1, 0)), fr=(-0.20, 0.10, 0, 0, -24),
          fl=(0.19, -0.24, 0.05, 8, 12)),
        K(1.62, p=(0, 0.01, -0.085), sp=(8, 0, 6), ch=(6, 0, 8), he=(-8, 0, -8), lp=(0.47, -0.20, 0.77), fl=(0.18, -0.11, 0, 0, 12)),
    ], contact=0.9, tremble=[(0.55, 0.80, 0.9), (0.90, 1.12, 1.6)])

    # "Tap the furnace!": swings the hammer up high, holds it, and points with it on the word
    move("Foreman_Tap", 1.6, F_AIM, [
        K(0.16, p=(0, 0.02, -0.11), sp=(9, 0, -6), ch=(8, 0, -10), he=(-10, 0, 12), lp=(0.50, -0.16, 0.70), la=tool((0.3, 0.3, 0.9), (0, -1, 0))),
        K(0.40, p=(0, 0.04, -0.02), pr=(-4, 0, 0), sp=(-9, -4, -6), ch=(-10, -4, -10), he=(4, 0, 14), lp=(0.44, -0.10, 1.26), la=tool((0.08, 0.10, 1), (0, -1, 0)),
          rp=(-0.38, -0.30, 0.74), ls=(0, 0, 0.09), le=(0.9, -0.1, 0.0), fl=(0.18, -0.11, 0.04, 10, 12)),
        K(0.66, p=(0, 0.06, -0.01), sp=(-12, -4, -8), ch=(-13, -4, -12), he=(6, 0, 16), lp=(0.44, -0.04, 1.29), la=tool((0.10, 0.34, 0.95), (0, -1, 0)), fl=(0.18, -0.15, 0.08, 4, 12)),
        K(0.80, True, p=(0, -0.07, -0.13), pr=(8, 0, 0), sp=(12, 0, -8), ch=(10, 0, -16), he=(-18, 0, 18), lp=(0.30, -0.42, 0.98), la=tool((0.0, -1, 0.12), (0, 0, 1)),
          fl=(0.20, -0.24, 0, 0, 10), fr=(-0.20, 0.13, 0, 14, -22), rp=(-0.42, -0.14, 0.72), ls=(0, -0.04, 0.02)),
        K(0.88, p=(0, -0.08, -0.145), sp=(14, 0, -8), ch=(12, 0, -16), la=tool((0.0, -1, 0.02), (0, 0, 1)), lp=(0.30, -0.43, 0.95)),
        K(1.16, p=(0, -0.06, -0.12), sp=(11, 0, -8), ch=(9, 0, -16), he=(-16, 0, 18), lp=(0.30, -0.42, 0.98), la=tool((0.0, -1, 0.10), (0, 0, 1)), fl=(0.20, -0.24, 0, 0, 10), rp=(-0.40, -0.20, 0.76)),
        K(1.38, sp=(2, 0, 4), ch=(0, 0, 4), lp=(0.47, -0.26, 0.98), la=tool((0.16, -0.05, 1), (0, -1, 0)), fl=(0.19, -0.17, 0.04, 8, 12), fr=(-0.20, 0.10, 0, 0, -24)),
    ], contact=0.8)

    # "Next shift, move!": rears up without the mask, then swings the hammer in circles overhead and waves the men in
    circle = []
    for i in range(7):
        a = i * math.pi / 3 * 1.0
        circle.append(K(0.46 + i * 0.105, lp=(0.45 + 0.05 * math.cos(a), -0.06 - 0.10 * math.sin(a), 1.24),
                        la=tool((0.12 + 0.55 * math.cos(a), -0.55 * math.sin(a), 0.85), (0, -1, 0)),
                        p=(0.02 * math.cos(a), 0.03, -0.03 - 0.015 * math.sin(a)), ch=(-8, 5 * math.cos(a), -6 + 6 * math.sin(a))))
    move("Foreman_Shift", 1.95, F_AIM, [
        K(0.12, p=(0, -0.01, -0.13), sp=(16, 0, 0), ch=(14, 0, 0), he=(4, 0, 0), lp=(0.46, -0.24, 0.72), rp=(-0.42, -0.28, 0.70)),
        K(0.34, p=(0, 0.04, -0.02), pr=(-4, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), he=(-14, 0, 0), lp=(0.56, -0.12, 1.12), la=tool((0.6, 0.1, 0.8), (0, -1, 0)),
          rp=(-0.58, -0.22, 0.94), ra=tool((-0.8, -0.6, 0.05)), ls=(0, 0, 0.06), le=(0.9, 0, -0.1)),
        K(0.46, sp=(-8, 0, 0), he=(2, 0, 0)),
    ] + circle + [
        K(1.22, sp=(-9, 0, 0), he=(4, 0, 6), p=(0, 0.05, -0.02), lp=(0.46, 0.02, 1.27), la=tool((0.12, 0.6, 0.8), (0, -1, 0)), fl=(0.18, -0.13, 0.05, 6, 12)),
        K(1.40, True, p=(0, -0.06, -0.13), pr=(6, 0, 0), sp=(12, 0, -6), ch=(10, 0, -12), he=(-18, 0, 14), lp=(0.36, -0.40, 0.94), la=tool((0.05, -1, 0.05), (0, 0, 1)),
          fl=(0.20, -0.22, 0, 0, 10), rp=(-0.40, -0.22, 0.78), ra=tool((-0.2, -1, 0))),
        K(1.60, sp=(10, 0, -4), ch=(8, 0, -8), lp=(0.37, -0.39, 0.96), la=tool((0.05, -1, 0.10), (0, 0, 1)), fl=(0.20, -0.22, 0, 0, 10)),
        K(1.80, lp=(0.48, -0.25, 0.92), la=tool((0.16, 0.10, 1), (0, -1, 0)), fl=(0.18, -0.13, 0.02, 4, 12)),
    ], contact=1.4)

    # the fight begins: both arms out, hammer up, a roar with the whole body
    roar("Foreman_Roar", 1.3, F_AIM,
         low=dict(lp=(0.44, -0.30, 0.66), la=tool((0.3, 0.1, 0.95), (0, -1, 0)), rp=(-0.42, -0.28, 0.70)),
         wide=dict(lp=(0.62, -0.10, 1.10), la=tool((0.62, 0.15, 0.80), (0, -1, 0)), rp=(-0.64, -0.14, 0.92), ra=tool((-0.80, -0.60, 0.04)), le=(0.9, 0.2, -0.3)))
    # 60 %: beats the hammer into the ground beside him and rears up burning
    move("Foreman_Rage", 1.5, F_AIM, [
        K(0.18, p=(0, 0.04, -0.03), sp=(-8, 0, 0), ch=(-10, 0, 0), he=(8, 0, 0), lp=(0.50, -0.14, 1.14), la=tool((0.25, 0.2, 0.95), (0, -1, 0)), ls=(0, 0, 0.05), le=(0.9, 0, 0)),
        K(0.36, True, p=(0.04, -0.03, -0.20), pr=(4, 4, 0), sp=(18, 6, 4), ch=(18, 6, 6), he=(-8, 0, 0), lp=(0.50, -0.34, 0.66), la=tool((0.18, -0.72, -0.62), (0, -0.5, 1)),
          rp=(-0.44, -0.20, 0.72), ra=tool((-0.45, -0.9, 0)), ls=(0, 0, 0)),
        K(0.50, p=(0.04, -0.03, -0.215), sp=(21, 6, 4), ch=(20, 6, 6), he=(0, 0, 0), lp=(0.50, -0.34, 0.655)),
        K(0.78, p=(0, 0.05, 0.0), pr=(-6, 0, 0), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-16, 0, 0), lp=(0.64, -0.08, 1.12), la=tool((0.68, 0.15, 0.74), (0, -1, 0)),
          rp=(-0.66, -0.12, 0.96), ra=tool((-0.86, -0.5, 0.05)), ls=(0, 0, 0.06), le=(0.9, 0.2, -0.3)),
        K(1.16, p=(0, 0.05, -0.01), sp=(-16, 0, 0), ch=(-19, 0, 0), he=(-18, 0, 0), lp=(0.65, -0.07, 1.10), rp=(-0.66, -0.12, 0.93)),
    ], contact=0.36, tremble=[(0.70, 1.22, 1.5)])

    # every rivet goes through the whole body; three of them 0.28 s apart, each starts the move again
    move("Foreman_Shot", 0.5, F_AIM, [
        K(0.05, p=(0, 0.045, -0.075), pr=(-2, 0, -5), sp=(-3, -2, -6), ch=(-9, -2, -14), he=(4, 0, 14), rp=(-0.41, -0.22, 0.90), ra=tool((0.04, -1, 0.28)),
          lp=(0.47, -0.24, 0.76), la=tool((0.12, 0.36, 0.93), (0, -1, 0)), fr=(-0.20, 0.10, 0, 0, -24)),
        K(0.14, p=(0, 0.035, -0.095), sp=(3, -1, 0), ch=(-3, 0, -4), he=(0, 0, 3), rp=(-0.38, -0.29, 0.86), ra=tool((0.04, -1, 0.12))),
        K(0.28, p=(0, 0.0, -0.068), sp=(6, 0, 7), ch=(5, 0, 9), he=(-6, 0, -9), rp=(-0.36, -0.37, 0.825), ra=tool((0.04, -1, -0.02))),
    ], contact=0.0)

    hit("Foreman_Hit", F_AIM, dict(lp=(0.52, -0.10, 0.84), la=tool((0.40, 0.40, 0.83), (0, -1, 0)), rp=(-0.52, -0.22, 0.80), ra=tool((-0.45, -0.9, 0.08))))

    # leans on the hammer, it slips away, down on the knees, down on the face
    move("Foreman_Death", 2.4, F_AIM, [
        K(0.12, p=(0, 0.07, -0.05), sp=(-14, 0, -8), ch=(-16, -4, -10), he=(-16, 0, 0), rp=(-0.58, -0.14, 0.86), ra=tool((-0.7, -0.6, 0.3)), lp=(0.54, -0.10, 0.88), la=tool((0.5, 0.1, 0.86), (0, -1, 0)),
          fr=(-0.20, 0.10, 0, 0, -24)),
        K(0.34, p=(0.03, 0.06, -0.10), pr=(0, 6, 0), sp=(6, 8, 0), ch=(8, 6, 0), he=(8, 0, 0), rp=(-0.46, -0.10, 0.62), ra=tool((-0.4, -0.8, -0.35)), lp=(0.50, -0.32, 0.86), la=tool((0.10, -0.20, -1), (0, -1, 0)),
          fr=(-0.22, 0.24, 0.05, 20, -20), fl=(0.18, -0.11, 0, 0, 12)),
        K(0.62, p=(0.05, 0.07, -0.13), pr=(2, 8, 0), sp=(14, 8, 0), ch=(14, 6, 0), he=(16, 0, 0), rp=(-0.42, -0.10, 0.52), ra=tool((-0.3, -0.8, -0.45)), lp=(0.50, -0.34, 0.83), fr=(-0.21, 0.27, 0, 30, -18)),
        K(0.86, p=(0.02, 0.08, -0.12), pr=(0, 2, 0), sp=(4, 0, 0), ch=(2, 0, 0), he=(-10, 0, 0), lp=(0.52, -0.36, 0.80), la=tool((0.20, -0.45, -0.88), (0, -1, 0)), fl=(0.18, -0.04, 0, 0, 12)),
        K(1.10, True, p=(0, 0.06, -0.205), pr=(2, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), he=(18, 0, 0), fl=(0.17, 0.26, 0.02, 72, 6), fr=(-0.19, 0.28, 0.02, 72, -8),
          rp=(-0.44, -0.10, 0.42), ra=tool((-0.3, -0.85, -0.35)), lp=(0.52, -0.36, 0.52), la=tool((0.35, -0.85, -0.42), (1, 0.3, 0.6))),
        K(1.42, p=(0, 0.08, -0.195), pr=(-2, 0, 0), sp=(2, 3, 0), ch=(2, 3, 0), he=(2, 4, 0), rp=(-0.46, -0.10, 0.40), lp=(0.54, -0.32, 0.46), fl=(0.17, 0.27, 0.02, 74, 6), fr=(-0.19, 0.29, 0.02, 74, -8)),
        K(1.62, p=(0, 0.14, -0.21), pr=(26, 0, 0), sp=(12, 2, 0), ch=(10, 2, 0), he=(6, 6, 6), rp=(-0.52, -0.20, 0.34), lp=(0.54, -0.42, 0.32), la=tool((0.32, -0.92, -0.20), (1, 0.3, 0.3)), fl=(0.17, 0.34, 0.03, 84, 6), fr=(-0.19, 0.36, 0.03, 84, -8)),
        K(1.84, True, p=(0, 0.22, -0.30), pr=(84, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), he=(-22, 4, 26), ne=(-14, 0, 14), rp=(-0.56, -0.36, 0.09), ra=tool((-0.45, -0.9, -0.02)), re=(-0.8, 0.5, 0.4),
          lp=(0.54, -0.44, 0.125), la=tool((0.30, -0.95, 0.0), (1, 0.3, 0.05)), le=(0.8, 0.5, 0.4), fl=(0.18, 0.66, 0.05, 104, 10), fr=(-0.20, 0.62, 0.05, 104, -14)),
        K(1.95, p=(0, 0.22, -0.275), pr=(81, 0, 0), sp=(-3, 0, 0), he=(-14, 4, 28)),
        K(2.10, True, p=(0, 0.22, -0.30), pr=(85, 0, 0), sp=(3, 0, 0), he=(-22, 4, 30)),
        K(2.40, p=(0, 0.22, -0.30), sp=(3, 0, 0), he=(-22, 4, 30)),
    ], back=False, ground=True)


def roar(name, seconds, base, low, wide, contact=0.42):
    """Gathers low, bursts open and stands there shaking."""
    k = seconds / 1.3
    move(name, seconds, base, [
        K(0.18 * k, p=(0, -0.01, -0.15), pr=(4, 0, 0), sp=(18, 0, 0), ch=(16, 0, 0), ne=(6, 0, 0), he=(10, 0, 0), **low),
        K(contact * k, True, p=(0, 0.035, -0.01), pr=(-5, 0, 0), sp=(-12, 0, 0), ch=(-15, 0, 0), ne=(-6, 0, 0), he=(-10, 0, 0), **wide),
        K((contact + 0.1) * k, p=(0, 0.045, -0.025), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-17, 0, 0)),
        K((contact + 0.5) * k, p=(0, 0.04, -0.03), sp=(-13, 0, 0), ch=(-16, 0, 0), ne=(-6, 0, 0), he=(-15, 0, 0), **wide),
    ], contact=contact * k, tremble=[(contact * k, (contact + 0.55) * k, 1.5)])


def hit(name, base, arms):
    """A big hit: the chest is thrown back and round, a foot catches the weight."""
    x, y = base["fr"][0], base["fr"][1]
    move(name, 0.7, base, [
        K(0.07, p=(0.01, 0.08, -0.07), pr=(-5, 0, -6), sp=(-13, -5, -8), ch=(-17, -6, -12), ne=(6, 0, 0), he=(14, -6, -10), **arms),
        K(0.18, p=(0.0, 0.10, -0.11), pr=(-2, 0, -4), sp=(-4, -4, -6), ch=(-6, -4, -8), he=(-10, 0, 6), fr=(x, y + 0.10, 0.03, 16, -24)),
        K(0.34, p=(0, 0.05, -0.12), sp=(10, 0, 0), ch=(9, 0, 0), he=(-10, 0, 4), fr=(x, y + 0.09, 0, 6, -24)),
        K(0.55, p=(0, 0.01, -0.07), fr=(x, y + 0.03, 0.02, 6, -24)),
    ], contact=0.07)


# ---------------- The Dynamo: storm coil right, the left hand is free ----------------

D_AIM = on(REST, p=(0, 0, -0.075), pr=(2, 0, 0), sp=(4, 0, 0), ch=(3, 0, 4), ne=(-2, 0, 0), he=(-6, 0, -4),
           fl=(0.21, -0.10, 0, 0, 20), fr=(-0.22, 0.08, 0, 0, -26),
           rp=(-0.42, -0.30, 0.74), ra=tool((0.22, -0.95, 0.12)), re=(-0.9, 0.4, -0.3),
           lp=(0.46, -0.30, 0.70), la=tool((0.30, -0.85, 0.10)), le=(0.9, 0.4, -0.3))
D_IDLE = on(D_AIM, p=(0, 0, -0.05), sp=(3, 0, 0), ch=(1, 0, 0), he=(-4, 0, 0), fl=(0.17, -0.03, 0, 0, 16), fr=(-0.18, 0.03, 0, 0, -18),
            rp=(-0.43, -0.16, 0.56), ra=tool((-0.10, -0.80, -0.50)), lp=(0.44, -0.16, 0.56), la=tool((0.25, -0.5, -0.8)))
D_LINK = on(D_AIM, p=(0, 0.01, 0.22), pr=(4, 0, 0), sp=(-3, 0, 0), ch=(-6, 0, 0), ne=(-2, 0, 0), he=(2, 0, 0),
            fl=(0.13, 0.04, 0.16, 46, 10), fr=(-0.15, 0.14, 0.22, 58, -12),
            rp=(-0.62, -0.20, 0.94), ra=tool((-0.50, -0.85, 0.10)), re=(-0.7, 0.5, -0.5),
            lp=(0.66, -0.14, 1.04), la=tool((0.85, -0.45, 0.15)), le=(0.7, 0.5, -0.5))


def dynamo():
    def hum(v, w, k=1.0):
        b, s = math.sin(w), math.sin(w + 0.9)
        inc(v, "p", 0.020 * s * k, 0, 0.010 * b)
        inc(v, "sp", 1.6 * b, 2.4 * s * k, 0)
        inc(v, "ch", -4.0 * b, 0, 2.0 * s * k)
        inc(v, "he", 1.6 * b, 1.5 * s, -2.0 * s * k)
        inc(v, "rp", 0.012 * math.sin(w + 0.5), 0.012 * math.cos(w), 0.034 * math.sin(w - 0.5))
        inc(v, "lp", 0.012 * math.sin(w + 2.0), 0.014 * math.cos(w + 0.8), 0.040 * math.sin(w - 1.1))
    loop("Dynamo_Idle", 3.6, D_IDLE, hum)
    loop("Dynamo_Aim", 2.0, D_AIM, hum)

    def link(v, w):
        # hangs in the current of her boxes
        hum(v, w, 1.6)
        lift = 0.030 * math.sin(w)
        inc(v, "p", 0.012 * math.sin(w + 0.7), 0, lift)
        inc(v, "fl", 0, 0.025 * math.sin(w - 0.9), lift + 0.012 * math.sin(w - 0.8), 5 * math.sin(w - 1.2))
        inc(v, "fr", 0, 0.030 * math.sin(w - 1.5), lift + 0.015 * math.sin(w - 1.4), 6 * math.sin(w - 1.8))
        inc(v, "rp", 0.012 * math.sin(w), 0, lift)
        inc(v, "lp", 0.012 * math.sin(w), 0, lift)
    loop("Dynamo_Link", 2.6, D_LINK, link)

    walk("Dynamo_Walk", on(D_AIM, sp=(7, 0, 0), ch=(5, 0, 0), he=(-8, 0, 0)),
         dict(fa=0.205, fb=-0.315, duty=0.46, lift=0.075, drop=0.075, bob=0.014, low=0.07, strike=-8.0, off=42.0,
              sway=0.034, roll=7.0, hips=11.0, chest=14.0, wide=0.150, toes=10, swing=dict(rp=0.05, lp=0.06)))

    # gathers the current between her hands, then throws it forward: shot on the contact
    move("Dynamo_Arc", 1.05, D_AIM, [
        K(0.16, p=(0, 0.03, -0.10), sp=(-6, 0, -4), ch=(-8, 0, -6), he=(-2, 0, 10), rp=(-0.66, -0.10, 0.94), ra=tool((-0.55, -0.8, 0.15)), lp=(0.68, -0.08, 0.98), la=tool((0.8, -0.5, 0.3))),
        K(0.36, p=(0, 0.07, -0.15), pr=(-3, 0, -6), sp=(4, 0, -10), ch=(4, 0, -18), he=(-8, 0, 28), rp=(-0.34, -0.10, 0.70), ra=tool((0.12, -1, 0.05)), lp=(-0.02, -0.34, 0.76), la=tool((-0.8, -0.6, 0.0)),
          fl=(0.21, -0.14, 0.03, 8, 16), le=(0.9, 0.0, -0.4)),
        K(0.50, p=(0, 0.13, -0.18), sp=(2, 0, -13), ch=(0, 0, -24), rp=(-0.34, -0.07, 0.72), lp=(-0.04, -0.33, 0.78), fl=(0.21, -0.19, 0.06, 0, 14)),
        K(0.60, True, p=(0, -0.17, -0.15), pr=(10, 0, 4), sp=(13, 0, 4), ch=(10, 0, 8), he=(-26, 0, -12), rp=(-0.24, -0.68, 0.86), ra=tool((0.04, -1, 0.0)), lp=(0.22, -0.66, 0.90), la=tool((0.10, -0.9, 0.5)),
          fl=(0.20, -0.36, 0, 0, 10), fr=(-0.22, 0.16, 0, 34, -24), le=(0.9, 0.3, -0.5), re=(-0.9, 0.3, -0.5)),
        K(0.67, p=(0, -0.11, -0.13), sp=(2, 0, 4), ch=(-5, 0, 8), he=(-10, 0, -12), rp=(-0.26, -0.52, 0.97), ra=tool((0.04, -1, 0.30)), lp=(0.26, -0.50, 1.02)),
        K(0.82, p=(0, -0.09, -0.12), sp=(7, 0, 3), ch=(5, 0, 6), rp=(-0.28, -0.50, 0.86), ra=tool((0.06, -1, 0.04)), lp=(0.32, -0.46, 0.86), fl=(0.20, -0.36, 0, 0, 10)),
        K(0.94, fl=(0.21, -0.22, 0.04, 6, 16), fr=(-0.22, 0.10, 0, 8, -26), p=(0, -0.03, -0.09)),
    ], contact=0.6, tremble=[(0.32, 0.58, 1.1)])

    # curls up and is lifted off the ground, bursts into a star, drops back on her feet
    move("Dynamo_Burst", 2.2, D_AIM, [
        K(0.22, p=(0, 0, -0.17), sp=(18, 0, 0), ch=(16, 0, 0), he=(8, 0, 0), rp=(-0.40, -0.30, 0.52), lp=(0.42, -0.28, 0.50)),
        K(0.60, p=(0, 0.03, 0.02), pr=(14, 0, 0), sp=(26, 0, 0), ch=(24, 0, 0), ne=(8, 0, 0), he=(18, 0, 0), rp=(-0.34, -0.50, 0.58), ra=tool((0.90, -0.42, -0.10)),
          lp=(0.20, -0.52, 0.72), la=tool((-0.8, -0.3, 0.1)), fl=(0.17, -0.06, 0.09, 34, 10), fr=(-0.17, 0.02, 0.07, 40, -12), re=(-0.9, 0.0, -0.4), le=(0.9, 0.0, -0.4)),
        K(1.05, p=(0, 0.05, 0.20), pr=(20, 0, 0), sp=(30, 0, 0), ch=(28, 0, 0), he=(24, 0, 0), rp=(-0.32, -0.52, 0.70), lp=(0.18, -0.54, 0.84), fl=(0.14, -0.08, 0.33, 52, 6), fr=(-0.15, 0.00, 0.30, 56, -8)),
        K(1.31, p=(0, 0.05, 0.22), pr=(22, 0, 0), ra=tool((0.90, -0.42, -0.10)), la=tool((-0.8, -0.3, 0.1)), re=(-0.9, 0.0, -0.4), le=(0.9, 0.0, -0.4), sp=(33, 0, 0), ch=(31, 0, 0), he=(28, 0, 0), rp=(-0.30, -0.50, 0.70), lp=(0.16, -0.52, 0.84), fl=(0.13, -0.08, 0.36, 54, 6), fr=(-0.14, -0.01, 0.34, 58, -8)),
        K(1.40, True, p=(0, 0.02, 0.32), pr=(-6, 0, 0), sp=(-12, 0, 0), ch=(-16, 0, 0), ne=(-4, 0, 0), he=(-14, 0, 0), rp=(-0.70, -0.12, 1.08), ra=tool((-0.92, -0.15, 0.40)), lp=(0.71, -0.10, 1.10), la=tool((0.9, -0.1, 0.45)),
          fl=(0.36, -0.02, 0.26, 44, 40), fr=(-0.36, 0.03, 0.24, 46, -40), re=(-0.6, 0.6, -0.5), le=(0.6, 0.6, -0.5)),
        K(1.48, p=(0, 0.02, 0.35), sp=(-16, 0, 0), ch=(-20, 0, 0), he=(-20, 0, 0), rp=(-0.70, -0.06, 1.13), lp=(0.70, -0.04, 1.15), fl=(0.39, 0.02, 0.30, 50, 44), fr=(-0.39, 0.07, 0.28, 52, -44)),
        K(1.66, p=(0, 0.02, 0.29), sp=(-12, 0, 0), ch=(-14, 0, 0), he=(-12, 0, 0), rp=(-0.68, -0.10, 1.06), lp=(0.69, -0.08, 1.08), fl=(0.33, 0.0, 0.25, 36, 34), fr=(-0.33, 0.05, 0.23, 38, -36)),
        K(1.84, True, p=(0, 0, -0.13), pr=(4, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), he=(-10, 0, 0), rp=(-0.56, -0.26, 0.80), ra=tool((-0.35, -0.95, 0.1)), lp=(0.58, -0.24, 0.80), la=tool((0.6, -0.7, 0)),
          fl=(0.22, -0.10, 0, 0, 20), fr=(-0.23, 0.08, 0, 0, -26)),
        K(1.94, p=(0, 0, -0.17), sp=(17, 0, 0), ch=(14, 0, 0), he=(-14, 0, 0), rp=(-0.50, -0.30, 0.66), lp=(0.52, -0.28, 0.62)),
    ], contact=1.4, tremble=[(0.55, 1.38, 1.8), (1.42, 1.64, 1.6)])

    roar("Dynamo_Roar", 1.3, D_AIM,
         low=dict(rp=(-0.42, -0.36, 0.60), lp=(0.26, -0.38, 0.62), la=tool((-0.5, -0.8, 0))),
         wide=dict(rp=(-0.68, -0.14, 1.00), ra=tool((-0.80, -0.45, 0.40)), lp=(0.70, -0.14, 1.04), la=tool((0.7, -0.4, 0.6)), re=(-0.6, 0.5, -0.6), le=(0.6, 0.5, -0.6)))

    # short circuit: thrown from one cramp into the next, then it all comes back up through her
    r = random.Random(11)
    cramps = []
    for i, t in enumerate((0.07, 0.17, 0.26, 0.38, 0.48, 0.60, 0.72)):
        s = 1 if i % 2 else -1
        cramps.append(K(t, p=(0.035 * s, 0.03 * r.uniform(-1, 1), -0.08 - 0.10 * r.random()), pr=(r.uniform(-8, 8), 7 * s, 6 * s), sp=(r.uniform(-14, 16), 10 * s, r.uniform(-12, 12)),
                        ch=(r.uniform(-16, 14), 9 * s, r.uniform(-16, 16)), he=(r.uniform(-24, 18), -14 * s, r.uniform(-24, 24)),
                        rp=(-0.46 - 0.14 * r.random(), -0.10 - 0.25 * r.random(), 0.72 + 0.26 * s * r.random()), ra=tool((r.uniform(-0.9, 0.2), -0.8, r.uniform(-0.4, 0.6))),
                        lp=(0.48 + 0.14 * r.random(), -0.10 - 0.25 * r.random(), 0.76 - 0.28 * s * r.random()), la=tool((r.uniform(-0.1, 0.9), -0.7, r.uniform(-0.6, 0.6)))))
    move("Dynamo_Rage", 1.6, D_AIM, cramps + [
        K(0.88, p=(0, 0, -0.17), pr=(4, 0, 0), sp=(20, 0, 0), ch=(20, 0, 0), he=(14, 0, 0), rp=(-0.36, -0.34, 0.56), lp=(0.36, -0.34, 0.56)),
        K(1.02, True, p=(0, 0.03, 0.0), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-18, 0, 0), he=(-18, 0, 0), rp=(-0.69, -0.10, 1.06), ra=tool((-0.88, -0.25, 0.42)), lp=(0.70, -0.10, 1.08), la=tool((0.8, -0.2, 0.6))),
        K(1.32, p=(0, 0.03, -0.01), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-20, 0, 0), rp=(-0.69, -0.10, 1.04), lp=(0.70, -0.10, 1.06)),
    ], contact=1.02, tremble=[(0.02, 0.86, 2.4), (1.0, 1.4, 1.8)])

    hit("Dynamo_Hit", D_AIM, dict(lp=(0.60, -0.20, 0.86), la=tool((0.8, -0.5, 0.4)), rp=(-0.56, -0.18, 0.84), ra=tool((-0.5, -0.85, 0.2))))

    # the current leaves her: cramps, down on the knees, one last arch, falls on her side
    move("Dynamo_Death", 2.5, D_AIM, [
        K(0.10, p=(0.02, 0.06, -0.06), sp=(-16, 6, 8), ch=(-18, 6, 10), he=(-22, 8, 0), rp=(-0.64, -0.14, 0.98), ra=tool((-0.8, -0.5, 0.3)), lp=(0.64, -0.16, 0.70), la=tool((0.8, -0.5, -0.4))),
        K(0.26, p=(-0.03, 0.05, -0.12), sp=(10, -8, -8), ch=(12, -8, -10), he=(16, -10, 0), rp=(-0.50, -0.26, 0.62), lp=(0.56, -0.20, 0.98), la=tool((0.6, -0.5, 0.6))),
        K(0.42, p=(0.03, 0.04, -0.10), sp=(-12, 6, 6), ch=(-12, 6, 8), he=(-18, 8, 0), rp=(-0.60, -0.16, 0.90), lp=(0.50, -0.26, 0.60)),
        K(0.60, p=(0, 0.05, -0.14), sp=(12, 0, 0), ch=(12, 0, 0), he=(10, 0, 0), rp=(-0.44, -0.18, 0.54), ra=tool((-0.3, -0.8, -0.5)), lp=(0.42, -0.22, 0.54), fl=(0.20, -0.06, 0, 0, 16), fr=(-0.21, 0.10, 0, 10, -20)),
        K(0.84, True, p=(0, 0.06, -0.205), pr=(2, 0, 0), sp=(12, 0, 0), ch=(14, 0, 0), he=(20, 0, 0), fl=(0.18, 0.27, 0.02, 72, 6), fr=(-0.19, 0.28, 0.02, 72, -8),
          rp=(-0.44, -0.12, 0.40), ra=tool((-0.3, -0.9, -0.25)), lp=(0.42, -0.14, 0.42), la=tool((0.2, -0.4, -0.9))),
        K(1.10, p=(0, 0.08, -0.19), pr=(-4, 0, 0), sp=(8, 0, 0), ch=(8, 0, 0), he=(16, 0, 0)),
        K(1.26, p=(0, 0.05, -0.185), pr=(-6, 0, 0), sp=(-16, 0, 0), ch=(-18, 0, 0), he=(-26, 0, 0), rp=(-0.64, -0.10, 0.62), ra=tool((-0.75, -0.6, 0.1)), lp=(0.62, -0.10, 0.66), la=tool((0.8, -0.3, 0.2))),
        K(1.52, p=(0.02, 0.05, -0.19), pr=(-4, -4, 0), sp=(-12, -4, 0), ch=(-14, -4, 0), he=(-20, -4, 0), rp=(-0.62, -0.12, 0.56), lp=(0.60, -0.10, 0.62), fl=(0.18, 0.27, 0.02, 72, 6), fr=(-0.19, 0.28, 0.02, 72, -8)),
        K(1.74, p=(0.10, 0.04, -0.22), pr=(4, -34, 0), sp=(4, -10, 0), ch=(6, -8, 0), he=(6, -8, 0), rp=(-0.52, -0.20, 0.20), ra=tool((-0.5, -0.85, 0)), lp=(0.46, -0.22, 0.72), fl=(0.24, 0.26, 0.05, 66, 4)),
        K(1.96, True, p=(0.24, 0.02, -0.28), pr=(10, -84, 0), sp=(8, -3, 0), ch=(10, 0, 0), he=(8, 6, 0), ne=(6, 4, 0), rp=(-0.36, -0.42, 0.10), ra=tool((-0.35, -0.94, 0)), re=(0, 0.3, 0.9),
          lp=(0.00, -0.42, 0.30), la=tool((-0.3, -0.8, -0.5)), le=(0.2, 0.2, 0.9), fl=(0.60, 0.08, 0.26, 40, -60), fr=(0.58, 0.20, 0.03, 46, -60)),
        K(2.08, p=(0.24, 0.02, -0.262), pr=(10, -80, 0), ch=(4, 2, 0), he=(0, 10, 0)),
        K(2.24, True, p=(0.24, 0.02, -0.28), pr=(10, -85, 0), ch=(12, 0, 0), he=(12, 5, 0), lp=(-0.02, -0.44, 0.13), la=tool((-0.3, -0.95, -0.1)), fl=(0.60, 0.06, 0.20, 40, -60)),
        K(2.50, ch=(12, 0, 0), he=(12, 5, 0), lp=(-0.02, -0.44, 0.12)),
    ], back=False, ground=True, tremble=[(0.02, 0.60, 2.4), (1.20, 1.60, 2.0)])


# ---------------- The Compactor: scrap launcher right, car door left ----------------

C_AIM = on(REST, p=(0, 0.02, -0.09), pr=(4, 0, 0), sp=(7, 0, -2), ch=(5, 0, -4), ne=(-4, 0, 2), he=(-6, 0, 4),
           fl=(0.20, -0.13, 0, 0, 14), fr=(-0.23, 0.13, 0, 0, -30),
           rp=(-0.42, -0.30, 0.76), ra=tool((0.05, -1, 0)), re=(-0.8, 0.4, -0.4),
           lp=(0.36, -0.41, 0.74), la=plate(4, 0, 8), le=(0.9, 0.2, -0.5))
C_IDLE = on(C_AIM, p=(0.01, 0.02, -0.05), pr=(0, 2, 0), sp=(5, 0, 2), ch=(4, 0, 0), he=(-2, 0, -2), fl=(0.19, -0.05, 0, 0, 20), fr=(-0.19, 0.06, 0, 0, -22),
            rp=(-0.43, -0.14, 0.54), ra=tool((-0.15, -0.80, -0.55)), re=(-0.8, 0.6, -0.2), lp=(0.47, -0.33, 0.70), la=plate(-3, 0, 34))
C_RUN = on(C_AIM, p=(0, -0.02, -0.10), pr=(12, 0, 0), sp=(18, 0, -10), ch=(14, 0, -16), ne=(-12, 0, 8), he=(-20, 0, 18),
           rp=(-0.50, -0.06, 0.62), ra=tool((-0.25, -0.9, -0.25)), lp=(0.20, -0.52, 0.76), la=plate(12, 0, -6), le=(0.9, 0.0, 0.1))


def compactor():
    def breathe(v, w, k=1.0):
        b, s = math.sin(w + 0.3 * math.sin(w)), math.sin(w + 0.9)
        inc(v, "p", 0.030 * s * k, 0, 0.011 * b)
        inc(v, "sp", 2.0 * b, 2.5 * s * k, 0)
        inc(v, "ch", -5.0 * b, 0.6 * s, 0)
        inc(v, "he", 1.8 * b, 0, 5 * k * math.sin(w - 0.8))
        inc(v, "rp", 0.008 * s, 0, 0.012 * b)
        inc(v, "lp", 0.004 * s, 0.004 * b, 0.007 + 0.007 * b)
        inc(v, "rs", 0, 0, 0.016 * b)
    loop("Compactor_Idle", 4.2, C_IDLE, breathe)

    def guard(v, w):
        # peers past the door, the door comes up a little with every breath
        breathe(v, w, 0.5)
        inc(v, "he", 0, 0, -3)
        inc(v, "lp", 0, 0, 0.010 * math.sin(w))
    loop("Compactor_Aim", 2.4, C_AIM, guard)

    walk("Compactor_Walk", on(C_AIM, lp=(0.36, -0.41, 0.775), rp=(-0.42, -0.24, 0.72), sp=(9, 0, 0), ch=(6, 0, 0)),
         dict(fa=0.205, fb=-0.295, duty=0.54, lift=0.080, drop=0.085, bob=0.022, low=0.07, strike=-8.0, off=34.0,
              sway=0.055, roll=9.0, hips=9.0, chest=7.0, wide=0.185, toes=16, swing=dict(rp=0.04, lp=0.012)))

    # scrapes the ground like a bull, goes down behind the door, shoulder first
    move("Compactor_Warn", 0.9, C_AIM, [
        K(0.14, p=(0, 0.04, -0.07), sp=(-4, 0, -4), ch=(-6, 0, -8), he=(-10, 0, 10), fr=(-0.21, -0.02, 0.12, -10, -16), lp=(0.32, -0.42, 0.84), la=plate(-4, 0, 2), rp=(-0.52, -0.16, 0.70)),
        K(0.24, True, fr=(-0.21, -0.08, 0, 0, -14)),
        K(0.38, p=(0, 0.02, -0.12), pr=(8, 0, 0), sp=(12, 0, -8), ch=(10, 0, -12), he=(-14, 0, 14), fr=(-0.21, 0.30, 0.01, 34, -16), lp=(0.26, -0.45, 0.78), la=plate(8, 0, -3)),
        K(0.50, fr=(-0.21, 0.02, 0.10, 4, -16), p=(0, 0.04, -0.11)),
        K(0.57, True, fr=(-0.21, -0.05, 0, 0, -14)),
        K(0.72, p=(0, 0.07, -0.16), pr=(14, 0, 0), sp=(20, 0, -10), ch=(16, 0, -18), ne=(-12, 0, 8), he=(-20, 0, 20), fr=(-0.21, 0.31, 0.01, 36, -16), lp=(0.21, -0.45, 0.77), la=plate(12, 0, -6), rp=(-0.54, -0.02, 0.60),
          ra=tool((-0.25, -0.9, -0.25))),
        K(0.90, p=(0, 0.09, -0.18), pr=(15, 0, 0), sp=(23, 0, -11), ch=(18, 0, -19), he=(-24, 0, 21), fr=(-0.21, 0.31, 0.01, 40, -16), lp=(0.21, -0.43, 0.78), la=plate(14, 0, -6), rp=(-0.54, 0.02, 0.58)),
    ], back=False, contact=0.9, tremble=[(0.70, 0.95, 1.0)])

    walk("Compactor_Run", C_RUN, dict(fa=0.235, fb=-0.345, duty=0.235, lift=0.125, drop=0.095, bob=0.034, low=0.13, strike=-6.0, off=48.0,
                                      sway=0.018, roll=5.0, hips=9.0, chest=5.0, wide=0.150, toes=6, swing=dict(rp=0.10, lp=0.014)), frames=36)

    # against the wall: thrown back, the door swings aside, sees stars, shakes it off
    dizzy = []
    for i in range(5):
        a = i * math.pi * 0.62
        c, s = math.cos(a), math.sin(a)
        dizzy.append(K(0.62 + i * 0.30, p=(0.055 * c, 0.09 + 0.03 * s, -0.12), pr=(2 * s, 6 * c, 0), sp=(8 + 6 * s, 9 * c, 0), ch=(8 + 5 * s, 8 * c, 4 * s), he=(12 + 10 * s, 16 * c, 8 * s),
                       rp=(-0.45 + 0.03 * c, -0.08, 0.50), lp=(0.58 + 0.012 * c, 0.03, 0.765)))
    side = plate(-4, 9, 118)
    move("Compactor_Stun", 2.5, C_AIM, [
        K(0.06, p=(0, 0.05, -0.15), pr=(8, 0, 0), sp=(12, 0, -6), ch=(9, 0, -8), he=(-4, 0, 0), lp=(0.26, -0.38, 0.75), la=plate(4, 0, 0), rp=(-0.50, -0.20, 0.70)),
        K(0.22, p=(0, 0.13, -0.07), pr=(-8, 0, 0), sp=(-14, 4, 4), ch=(-16, 4, 6), he=(-20, 0, 0), lp=(0.52, -0.30, 0.86), la=plate(-14, 0, 40), rp=(-0.62, -0.12, 0.90), ra=tool((-0.8, -0.6, 0.1)), fr=(-0.23, 0.24, 0.06, 12, -30)),
        K(0.38, p=(0.02, 0.12, -0.13), sp=(-4, 0, 0), ch=(-4, 0, 0), he=(-4, 0, 0), lp=(0.60, -0.02, 0.86), la=side, rp=(-0.52, -0.08, 0.62), ra=tool((-0.3, -0.75, -0.6)), fr=(-0.23, 0.28, 0, 10, -30), fl=(0.21, -0.08, 0.05, 6, 16)),
        K(0.48, True, lp=(0.58, 0.03, 0.765), fl=(0.21, -0.04, 0, 0, 16)),
    ] + dizzy + [
        K(1.96, p=(0, 0.08, -0.14), sp=(16, 0, 0), ch=(14, 0, 0), he=(16, 0, 0), fr=(-0.23, 0.28, 0, 10, -30), fl=(0.21, -0.04, 0, 0, 16), lp=(0.58, 0.03, 0.765), la=side, ra=tool((-0.3, -0.75, -0.6))),
        K(2.04, he=(10, 0, -26)), K(2.13, he=(6, 0, 26), sp=(6, 0, 0), ch=(4, 0, 0)), K(2.22, he=(0, 0, -20)),
        K(2.32, lp=(0.48, -0.36, 0.82), la=plate(0, 0, 34), fr=(-0.23, 0.20, 0.03, 12, -30), rp=(-0.44, -0.24, 0.72)),
        K(2.42, True, lp=(0.36, -0.41, 0.735), la=plate(4, 0, 8), p=(0, 0.02, -0.12), fr=(-0.23, 0.13, 0, 0, -30), he=(-6, 0, 4)),
    ], contact=0.06)

    # stretches the launcher out, digs the heels in and hauls at the invisible rope for two seconds
    haul = []
    for i in range(3):
        t = 0.98 + i * 0.62
        haul += [K(t, p=(0, 0.10, -0.13), pr=(-6, 0, 0), sp=(-7, 0, 4), ch=(-7, 0, 10), he=(4, 0, -14), rp=(-0.27, -0.50, 0.90), ra=tool((0.0, -1, 0.03))),
                 K(t + 0.34, p=(0, 0.16, -0.18), pr=(-10, 0, -4), sp=(-14, 0, -4), ch=(-14, 0, -8), he=(12, 0, 6), rp=(-0.36, -0.34, 0.80), ra=tool((0.05, -1, 0.10)))]
    move("Compactor_Magnet", 3.2, C_AIM, [
        K(0.20, p=(0, 0.03, -0.12), sp=(8, 0, -10), ch=(6, 0, -14), he=(-8, 0, 18), rp=(-0.52, -0.04, 0.74), lp=(0.52, -0.32, 0.76), la=plate(0, 0, 36)),
        K(0.42, p=(0, -0.03, -0.09), pr=(4, 0, 0), sp=(7, 0, 6), ch=(6, 0, 14), he=(-12, 0, -16), rp=(-0.24, -0.53, 0.92), ra=tool((0.0, -1, 0.02)), lp=(0.58, -0.18, 0.76), la=plate(0, 0, 72), fl=(0.21, -0.24, 0.06, -12, 14)),
        K(0.60, True, fl=(0.21, -0.27, 0, 0, 14), fr=(-0.23, 0.15, 0, 0, -34)),
        K(0.80, p=(0, 0.05, -0.11), pr=(-3, 0, 0), sp=(0, 0, 6), ch=(0, 0, 14), he=(-4, 0, -16)),
    ] + haul + [
        K(2.80, p=(0, 0.13, -0.15), fl=(0.21, -0.27, 0, 0, 14), fr=(-0.23, 0.15, 0, 0, -34), lp=(0.58, -0.18, 0.76), la=plate(0, 0, 72), rp=(-0.40, -0.26, 0.80)),
        K(3.00, fl=(0.20, -0.20, 0.04, 6, 14)),
    ], contact=0.8, tremble=[(0.78, 2.80, 0.9)])

    # "Drop it!": hoists the door like a flag for the crane, and rams it into the ground when the cube lands
    move("Compactor_Crane", 1.8, C_AIM, [
        K(0.16, p=(0, 0.02, -0.13), sp=(12, 0, 0), ch=(10, 0, 0), he=(-6, 0, 0), lp=(0.36, -0.40, 0.72)),
        K(0.44, p=(0, 0.05, -0.03), pr=(-4, 0, 0), sp=(-8, -3, -4), ch=(-10, -3, -6), he=(-4, 0, 8), lp=(0.40, -0.36, 1.16), la=plate(-10, 6, 10), ls=(0, 0, 0.06), le=(0.9, 0.2, 0.0)),
        K(0.72, lp=(0.42, -0.36, 1.20), la=plate(-6, -8, 12), ch=(-10, 3, -6)),
        K(0.96, lp=(0.40, -0.35, 1.19), la=plate(-8, 8, 10), ch=(-11, -3, -6)),
        K(1.18, p=(0, 0.06, -0.02), sp=(-11, -2, -4), ch=(-13, -2, -6), lp=(0.40, -0.32, 1.23), la=plate(-14, 0, 10)),
        K(1.30, True, p=(0, -0.02, -0.17), pr=(6, 0, 0), sp=(14, 0, 0), ch=(12, 0, 0), he=(-16, 0, 2), lp=(0.36, -0.45, 0.70), la=plate(4, 0, 6), ls=(0, 0, 0)),
        K(1.38, p=(0, -0.02, -0.185), sp=(17, 0, 0), ch=(14, 0, 0)),
        K(1.54, p=(0, 0, -0.14), sp=(11, 0, 0), ch=(9, 0, -2), lp=(0.36, -0.44, 0.71)),
    ], contact=1.3)

    roar("Compactor_Roar", 1.3, C_AIM,
         low=dict(lp=(0.30, -0.44, 0.72), la=plate(8, 0, 0), rp=(-0.36, -0.34, 0.66)),
         wide=dict(lp=(0.64, -0.14, 0.92), la=plate(-10, 0, 78), rp=(-0.64, -0.14, 0.88), ra=tool((-0.80, -0.60, 0.04))))

    # 50 %: rams the door into the ground three times, then tears both arms apart
    beat = []
    for t in (0.30, 0.58, 0.86):
        beat += [K(t - 0.13, lp=(0.38, -0.40, 0.93), la=plate(-8, 0, 12), ls=(0, 0, 0.04), ch=(-8, 0, -6), sp=(-5, 0, -2), p=(0, 0.04, -0.04), he=(-4, 0, 6), rp=(-0.48, -0.22, 0.84)),
                 K(t, True, lp=(0.36, -0.44, 0.71), la=plate(4, 0, 8), ls=(0, 0, 0), ch=(11, 0, 0), sp=(12, 0, 0), p=(0, -0.01, -0.16), he=(-14, 0, 4), rp=(-0.46, -0.24, 0.70)),
                 K(t + 0.05, ch=(13, 0, 0), p=(0, -0.01, -0.17))]
    move("Compactor_Rage", 1.7, C_AIM, beat + [
        K(1.12, True, p=(0, 0.04, -0.01), pr=(-5, 0, 0), sp=(-14, 0, 0), ch=(-17, 0, 0), he=(-16, 0, 0), lp=(0.64, -0.14, 0.94), la=plate(-12, 0, 80), rp=(-0.65, -0.12, 0.90), ra=tool((-0.86, -0.5, 0.05))),
        K(1.42, p=(0, 0.04, -0.02), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-18, 0, 0), lp=(0.64, -0.14, 0.92), la=plate(-10, 0, 80), rp=(-0.65, -0.12, 0.88)),
    ], contact=0.30, tremble=[(1.10, 1.46, 1.5)])

    # the scrap cannon kicks like a mule
    move("Compactor_Shot", 0.7, C_AIM, [
        K(0.06, p=(0, 0.10, -0.08), pr=(-4, 0, -8), sp=(-6, -3, -8), ch=(-10, -4, -16), he=(4, 0, 18), rp=(-0.48, -0.10, 0.84), ra=tool((0.04, -1, 0.36)), lp=(0.36, -0.36, 0.76), la=plate(-6, 0, 8),
          fr=(-0.23, 0.13, 0, 0, -30)),
        K(0.18, p=(0, 0.10, -0.13), sp=(4, -1, -4), ch=(0, -1, -8), he=(-2, 0, 10), rp=(-0.46, -0.16, 0.80), ra=tool((0.04, -1, 0.16)), fr=(-0.23, 0.22, 0.03, 14, -30)),
        K(0.30, True, fr=(-0.23, 0.23, 0, 4, -30)),
        K(0.44, p=(0, 0.05, -0.10), sp=(9, 0, 0), ch=(7, 0, -2), rp=(-0.42, -0.31, 0.75), ra=tool((0.05, -1, -0.03)), lp=(0.36, -0.42, 0.735), la=plate(6, 0, 8), fr=(-0.23, 0.20, 0.03, 10, -30)),
    ], contact=0.0)

    hit("Compactor_Hit", C_AIM, dict(lp=(0.44, -0.34, 0.80), la=plate(-10, 0, 20), rp=(-0.52, -0.18, 0.80), ra=tool((-0.35, -0.95, 0.12))))

    # holds on to the door, it tips over, and he goes down on top of it
    move("Compactor_Death", 2.5, C_AIM, [
        K(0.12, p=(0, 0.10, -0.06), sp=(-14, 0, 4), ch=(-16, 3, 6), he=(-18, 0, 0), lp=(0.44, -0.32, 0.80), la=plate(-10, 0, 16), rp=(-0.60, -0.14, 0.86), ra=tool((-0.7, -0.6, 0.3))),
        K(0.40, p=(-0.04, 0.10, -0.13), pr=(2, -6, 0), sp=(8, -8, 0), ch=(8, -6, 0), he=(10, 0, 0), lp=(0.40, -0.38, 0.72), la=plate(4, 0, 6), rp=(-0.48, -0.08, 0.54), ra=tool((-0.3, -0.6, -0.75)), fr=(-0.25, 0.22, 0, 10, -28), fl=(0.20, -0.10, 0.04, 6, 14)),
        K(0.70, p=(0.04, 0.09, -0.14), pr=(2, 6, 0), sp=(8, 8, 0), ch=(8, 6, 0), he=(8, 0, 0), lp=(0.36, -0.42, 0.71), fl=(0.21, -0.03, 0, 0, 14)),
        K(1.00, True, p=(0, 0.08, -0.205), pr=(2, 0, 0), sp=(12, 0, 0), ch=(12, 0, 0), he=(18, 0, 0), fl=(0.18, 0.28, 0.02, 72, 6), fr=(-0.21, 0.30, 0.02, 72, -8),
          lp=(0.32, -0.40, 0.70), la=plate(5, 0, 0), rp=(-0.48, -0.10, 0.38), ra=tool((-0.35, -0.9, -0.2))),
        K(1.36, p=(0, 0.10, -0.195), sp=(6, 0, 0), ch=(6, 0, 0), he=(8, 0, 0), lp=(0.28, -0.42, 0.71), la=plate(8, 0, 0), fl=(0.18, 0.29, 0.02, 74, 6), fr=(-0.21, 0.31, 0.02, 74, -8), rp=(-0.50, -0.10, 0.38)),
        K(1.66, p=(0, 0.14, -0.20), pr=(28, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), he=(2, 0, 4), lp=(0.18, -0.52, 0.56), la=plate(42, 0, 0), rp=(-0.54, -0.22, 0.30), fl=(0.18, 0.34, 0.03, 84, 6), fr=(-0.21, 0.36, 0.03, 84, -8)),
        K(1.88, True, p=(0, 0.24, -0.20), pr=(80, 0, 0), sp=(3, 0, 0), ch=(4, 0, 0), ne=(-10, 0, 10), he=(-16, 4, 26), lp=(0.12, -0.56, 0.215), la=plate(86, 0, 0), le=(0.9, 0.3, 0.4),
          rp=(-0.60, -0.32, 0.11), ra=tool((-0.5, -0.86, 0)), re=(-0.8, 0.5, 0.5), fl=(0.19, 0.66, 0.05, 102, 10), fr=(-0.22, 0.62, 0.05, 102, -14)),
        K(2.00, p=(0, 0.24, -0.175), pr=(77, 0, 0), sp=(-3, 0, 0), he=(-8, 4, 28)),
        K(2.16, True, p=(0, 0.24, -0.20), pr=(81, 0, 0), sp=(3, 0, 0), he=(-18, 4, 30)),
        K(2.50, p=(0, 0.24, -0.20), sp=(3, 0, 0), he=(-18, 4, 30)),
    ], back=False, ground=True)


# ---------------- The Reaper of Harvest Fields: scythe right (or in both hands), sickles on the belt ----------------
# tw: where the left hand holds the shaft (metres from the right one, + = towards the blade) and how much it does (0 to 1)

R_AIM = on(REST, p=(0, 0.01, -0.075), pr=(4, 0, -4), sp=(10, 0, -4), ch=(9, 0, -6), ne=(4, 0, 4), he=(-13, 0, 10),
           fl=(0.17, -0.13, 0, 0, 10), fr=(-0.17, 0.11, 0, 0, -26),
           rp=(-0.25, -0.42, 0.62), ra=tool((-0.92, -0.12, -0.36), (0, -1, 0)), re=(-0.8, 0.5, -0.2),
           lp=(0.44, -0.28, 0.66), la=tool((0.2, -0.8, -0.4)), le=(0.9, 0.0, -0.3), tw=(-0.33, 1))
# leans on the scythe like a farmer on his fence
R_IDLE = on(R_AIM, p=(-0.035, 0, -0.045), pr=(0, -3, 0), sp=(9, -2, 0), ch=(12, -2, -3), ne=(8, 0, 2), he=(-8, 4, 4),
            fl=(0.16, -0.05, 0, 0, 18), fr=(-0.14, 0.03, 0, 0, -14),
            rp=(-0.49, -0.15, 0.535), ra=tool((-0.05, -0.02, 1), (-0.45, -0.9, 0)), re=(-0.7, 0.7, -0.1),
            lp=(0.40, -0.06, 0.50), la=tool((0.10, -0.25, -1)), tw=(-0.33, 0))
# the scythe trails behind him
R_DRAG = on(R_AIM, p=(0, 0, -0.075), pr=(5, 0, 0), sp=(13, 0, 0), ch=(12, 0, 0), ne=(2, 0, 0), he=(-17, 0, 0),
            rp=(-0.45, 0.02, 0.54), ra=tool((-0.34, 0.80, -0.34), (-0.60, 0.05, 0.75)), re=(-0.8, 0.6, 0.0),
            lp=(0.42, -0.16, 0.54), la=tool((0.15, -0.55, -0.8)), tw=(-0.33, 0))

# seconds in which the sickle is in the left hand instead of on the belt (ReaperOutfit.cs)
SICKLE = {"Reaper_Throw": (0.24, 0.90), "Reaper_Catch": (0.35, 0.72)}


def sickle_at(name, t):
    a, b = SICKLE.get(name, (9, 9))
    if a <= t < b:
        return "hand"
    return "belt" if name not in SICKLE or (t < a if name == "Reaper_Throw" else t >= b) else "air"


def reaper():
    def sway(v, w, k=1.0):
        # like cloth on a pole: slow, a little crooked, never quite still
        b, s = math.sin(w + 0.35 * math.sin(w)), math.sin(w + 1.1)
        inc(v, "p", 0.016 * s * k, 0, 0.007 * b)
        inc(v, "sp", 1.6 * b, 2.6 * s * k, 0)
        inc(v, "ch", -3.0 * b, 1.4 * s * k, 1.5 * s)
        inc(v, "he", 2.0 * b, -5.0 * k * s, 7 * k * math.sin(w - 0.9))
        inc(v, "lp", 0.010 * s, 0.012 * math.sin(w + 0.4), 0.007 * b)

    loop("Reaper_Idle", 4.4, R_IDLE, sway)

    def ready(v, w):
        sway(v, w, 0.5)
        inc(v, "rp", 0.006 * math.sin(w + 0.6), 0, 0.012 * math.sin(w))
    loop("Reaper_Aim", 2.4, R_AIM, ready)

    # long quiet strides, the blade behind him
    walk("Reaper_Walk", R_DRAG, dict(fa=0.215, fb=-0.305, duty=0.52, lift=0.060, drop=0.080, bob=0.012, low=0.07, strike=-9.0, off=38.0,
                                     sway=0.024, roll=5.0, hips=10.0, chest=9.0, wide=0.128, toes=8, swing=dict(rp=0.018, lp=0.075)))
    # towards the wheat, bent low
    walk("Reaper_Run", on(R_DRAG, pr=(12, 0, 0), sp=(20, 0, 0), ch=(16, 0, 0), he=(-32, 0, 0), rp=(-0.53, 0.02, 0.56)),
         dict(fa=0.235, fb=-0.345, duty=0.235, lift=0.120, drop=0.095, bob=0.028, low=0.13, strike=-6.0, off=48.0,
              sway=0.012, roll=4.0, hips=9.0, chest=8.0, wide=0.128, toes=6, swing=dict(rp=0.025, lp=0.12)), frames=36)

    # one wide cut from his right to his left; the feet and the hips go first
    move("Reaper_Sweep", 1.75, R_AIM, [
        K(0.16, p=(0, 0, -0.12), sp=(14, 0, -8), ch=(11, 0, -14), he=(-14, 0, 20), rp=(-0.33, -0.39, 0.62)),
        K(0.48, p=(-0.03, 0.05, -0.10), pr=(2, 0, -14), sp=(7, 0, -16), ch=(5, 0, -24), ne=(2, 0, 14), he=(-8, 0, 32), rp=(-0.50, -0.20, 0.74),
          ra=tool((-0.86, 0.42, -0.02), (-0.4, -0.9, 0)), tw=(-0.33, 1), fl=(0.17, -0.17, 0.03, 8, 6), fr=(-0.17, 0.11, 0, 0, -30)),
        K(0.82, p=(-0.03, 0.08, -0.125), pr=(1, 0, -17), sp=(7, 0, -18), ch=(4, 0, -28), he=(-8, 0, 36), rp=(-0.50, -0.16, 0.76),
          ra=tool((-0.80, 0.54, -0.02), (-0.5, -0.8, 0)), tw=(-0.32, 1), fl=(0.17, -0.20, 0.05, 2, 4)),
        K(0.92, p=(-0.01, 0.0, -0.13), pr=(4, 0, -6), sp=(11, 0, -7), ch=(8, 0, -10), he=(-14, 0, 14), rp=(-0.60, -0.40, 0.70), ra=tool((-0.78, -0.60, -0.14), (0.6, -0.8, 0)),
          lp=(0.40, -0.26, 0.86), la=tool((0.5, -0.8, 0.1)), tw=(-0.30, 0), fl=(0.17, -0.30, 0.02, -8, 4)),
        K(1.00, True, p=(0.01, -0.09, -0.16), pr=(8, 0, 6), sp=(16, 0, 7), ch=(13, 0, 12), ne=(2, 0, -6), he=(-22, 0, -14), rp=(-0.36, -0.48, 0.60),
          ra=tool((0.18, -1, -0.16), (1, 0.1, 0)), lp=(0.54, 0.02, 0.88), la=tool((0.8, -0.2, 0.3)), le=(0.7, 0.6, -0.3), fl=(0.18, -0.32, 0, 0, 2), fr=(-0.17, 0.15, 0, 22, -26)),
        K(1.11, p=(0.02, -0.09, -0.165), pr=(8, 0, 12), sp=(15, 0, 14), ch=(12, 0, 22), he=(-20, 0, -30), rp=(0.02, -0.52, 0.66), ra=tool((0.95, -0.28, -0.08), (0.3, 0.95, 0)),
          lp=(0.52, 0.14, 0.84)),
        K(1.26, p=(0.02, -0.08, -0.15), sp=(14, 0, 15), ch=(11, 0, 24), he=(-18, 0, -32), rp=(0.06, -0.50, 0.67), ra=tool((0.98, -0.18, -0.02), (0.2, 0.95, 0)), fl=(0.18, -0.32, 0, 0, 2)),
        K(1.36, rp=(-0.06, -0.54, 0.76), ra=tool((0.45, -0.35, 0.80), (0.1, -1, 0))),
        K(1.48, p=(0.01, -0.03, -0.10), pr=(5, 0, 2), sp=(11, 0, 3), ch=(9, 0, 4), he=(-15, 0, -2), rp=(-0.22, -0.47, 0.80), ra=tool((-0.10, -0.25, 0.96), (0, -1, 0)),
          lp=(0.46, -0.16, 0.78), tw=(-0.24, 0), fl=(0.17, -0.22, 0.04, 6, 8), fr=(-0.17, 0.11, 0, 6, -26)),
    ], contact=1.0, tremble=[(0.50, 0.84, 0.7)])

    # the scythe turned over in the wrist and brought back: follows the sweep without a pause
    over = dict(tw=(-0.30, 0), lp=(0.50, 0.02, 0.86), la=tool((0.8, -0.2, 0.3)), le=(0.7, 0.6, -0.3))
    move("Reaper_Back", 1.55, R_AIM, [
        K(0.24, p=(0.02, -0.07, -0.15), pr=(6, 0, 12), sp=(12, 0, 15), ch=(9, 0, 23), he=(-16, 0, -30), rp=(0.06, -0.48, 0.70), ra=tool((0.97, -0.16, 0.16), (0.1, -0.35, 0.95)), fl=(0.18, -0.30, 0, 0, 2), fr=(-0.17, 0.12, 0, 16, -26), **over),
        K(0.58, p=(0.03, 0.0, -0.13), pr=(3, 0, 16), sp=(8, 0, 19), ch=(5, 0, 29), ne=(2, 0, -10), he=(-10, 0, -38), rp=(0.10, -0.42, 0.80), ra=tool((0.90, 0.10, 0.30), (-0.1, -0.98, 0.1)), fl=(0.17, -0.20, 0.02, 4, 8), fr=(-0.17, 0.06, 0, 4, -20), **over),
        K(0.80, p=(0.01, -0.04, -0.14), pr=(6, 0, 8), sp=(12, 0, 9), ch=(9, 0, 13), he=(-16, 0, -18), rp=(-0.02, -0.52, 0.70), ra=tool((0.80, -0.62, -0.10), (-0.6, -0.8, 0)), fl=(0.17, -0.12, 0, 0, 12), fr=(-0.17, -0.12, 0.04, -4, -14), **over),
        K(0.90, True, p=(-0.01, -0.09, -0.16), pr=(8, 0, -4), sp=(16, 0, -5), ch=(13, 0, -9), ne=(2, 0, 6), he=(-22, 0, 12), rp=(-0.24, -0.52, 0.60), ra=tool((-0.10, -1, -0.16), (-1, 0.1, 0)), fl=(0.17, 0.06, 0, 14, 18), fr=(-0.17, -0.26, 0, 0, -8), **over),
        K(1.01, p=(-0.03, -0.09, -0.165), pr=(8, 0, -11), sp=(14, 0, -13), ch=(11, 0, -20), he=(-20, 0, 28), rp=(-0.52, -0.38, 0.64), ra=tool((-0.95, -0.28, -0.12), (-0.3, 0.95, 0)), fl=(0.17, 0.08, 0, 16, 18), fr=(-0.17, -0.26, 0, 0, -8), **over),
        K(1.18, p=(-0.02, -0.07, -0.14), sp=(12, 0, -13), ch=(10, 0, -19), he=(-17, 0, 28), rp=(-0.54, -0.30, 0.66), ra=tool((-0.98, -0.06, -0.08), (-0.1, 0.98, 0)), fl=(0.17, 0.06, 0, 14, 16), fr=(-0.17, -0.24, 0, 0, -10), **over),
        K(1.36, p=(0, -0.02, -0.10), sp=(11, 0, -8), ch=(9, 0, -11), he=(-14, 0, 18), rp=(-0.40, -0.38, 0.66), ra=tool((-0.95, -0.10, -0.24), (-0.05, -0.2, 0.95)), fl=(0.17, -0.06, 0.04, 6, 12), fr=(-0.17, -0.06, 0.03, 4, -20)),
    ], contact=0.9, tremble=[(0.44, 0.62, 0.6)])

    # draws a sickle from his back, winds up behind the head, throws it flat
    side = dict(rp=(-0.44, -0.38, 0.62), ra=tool((-0.92, -0.05, -0.36), (0, -1, 0)))
    move("Reaper_Throw", 1.6, R_AIM, [
        K(0.10, tw=(-0.33, 0), lp=(0.38, -0.12, 0.62), la=tool((0.0, 0.2, -1)), rp=(-0.36, -0.40, 0.62)),
        K(0.24, p=(0.01, 0.02, -0.10), sp=(12, 0, 8), ch=(8, 0, 10), he=(-13, 0, -8), lp=(0.27, 0.20, 0.64), la=tool((-0.64, 0.05, 0.77), (0.77, 0.1, 0.64)), le=(0.9, 0.5, 0.2), **side),
        K(0.33, lp=(0.48, 0.24, 0.70), la=tool((0.25, 0.9, 0.3), (0.6, -0.2, 0.7))),
        K(0.42, p=(0, 0.05, -0.08), pr=(0, 0, 8), sp=(2, 0, 12), ch=(0, 0, 16), he=(-6, 0, -26), lp=(0.52, 0.16, 0.90), la=tool((0.5, 0.55, 0.6), (0.3, -0.8, 0.5)), le=(0.9, 0.3, -0.2),
          fl=(0.17, -0.13, 0.02, 8, 12)),
        K(0.74, p=(0, 0.09, -0.10), pr=(-2, 0, 12), sp=(-3, 0, 16), ch=(-4, 0, 22), ne=(2, 0, -10), he=(-4, 0, -34), lp=(0.50, 0.24, 0.98), la=tool((0.35, 0.75, 0.55), (0.3, -0.6, 0.75)),
          fl=(0.17, -0.19, 0.06, -4, 10), fr=(-0.17, 0.11, 0, 0, -30), rp=(-0.50, -0.36, 0.66)),
        K(0.90, True, p=(0, -0.09, -0.13), pr=(7, 0, -6), sp=(15, 0, -9), ch=(12, 0, -16), ne=(2, 0, 6), he=(-20, 0, 18), lp=(0.25, -0.50, 0.86), la=tool((-0.05, -1, 0.05), (-1, 0, 0.1)),
          le=(0.9, 0.2, -0.2), fl=(0.18, -0.31, 0, 0, 4), fr=(-0.17, 0.14, 0, 20, -28), rp=(-0.52, -0.34, 0.60), ra=tool((-0.92, 0.10, -0.36), (-0.1, -0.9, 0))),
        K(1.02, p=(0, -0.09, -0.14), sp=(17, 0, -12), ch=(14, 0, -20), he=(-22, 0, 24), lp=(0.05, -0.47, 0.72), la=tool((-0.7, -0.7, -0.2), (-0.7, 0.7, 0))),
        K(1.26, p=(0, -0.05, -0.11), sp=(13, 0, -8), ch=(11, 0, -12), lp=(0.26, -0.40, 0.72), la=tool((0, -0.9, -0.3)), fl=(0.18, -0.26, 0.03, 6, 6), fr=(-0.17, 0.12, 0, 8, -26), **side),
        K(1.42, tw=(-0.33, 0), lp=(0.30, -0.32, 0.72)),
    ], contact=0.9, tremble=[(0.48, 0.76, 0.6)])

    # takes it out of the air, the swing carries it round to the belt
    move("Reaper_Catch", 0.95, R_AIM, [
        K(0.09, tw=(-0.33, 0), lp=(0.34, -0.34, 0.74), rp=(-0.36, -0.40, 0.62)),
        K(0.35, True, p=(0, -0.05, -0.07), sp=(6, 0, -6), ch=(3, 0, -12), he=(-14, 0, 14), lp=(0.40, -0.44, 0.96), la=tool((0.2, -0.6, 0.75), (-0.8, 0, 0.3)), le=(0.9, 0.1, -0.4), **side),
        K(0.46, p=(0, 0.05, -0.09), sp=(4, 0, 6), ch=(2, 0, 10), he=(-10, 0, -10), lp=(0.53, -0.16, 0.92), la=tool((0.6, 0.2, 0.75), (-0.5, 0.8, 0.2))),
        K(0.60, lp=(0.48, 0.24, 0.72), la=tool((0.25, 0.9, 0.3), (0.6, -0.2, 0.7))),
        K(0.72, p=(0, 0.02, -0.09), sp=(12, 0, 8), ch=(8, 0, 10), he=(-12, 0, -8), lp=(0.27, 0.20, 0.64), la=tool((-0.64, 0.05, 0.77), (0.77, 0.1, 0.64)), le=(0.9, 0.5, 0.2), **side),
        K(0.86, tw=(-0.33, 0), lp=(0.40, -0.10, 0.62)),
    ], contact=0.35)

    # head first into the wheat; he is gone at the end of it
    move("Reaper_Dive", 0.5, R_DRAG, [
        K(0.16, p=(0, 0.04, -0.17), pr=(12, 0, 0), sp=(22, 0, 0), ch=(18, 0, 0), he=(-26, 0, 0), rp=(-0.48, 0.02, 0.60), lp=(0.46, 0.08, 0.62), fl=(0.15, -0.10, 0, 0, 8), fr=(-0.15, 0.10, 0, 10, -10)),
        K(0.32, p=(0, -0.14, 0.03), pr=(46, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), he=(-32, 0, 0), rp=(-0.50, -0.04, 0.72), lp=(0.50, -0.20, 0.84), fl=(0.14, 0.12, 0.05, 40, 6), fr=(-0.14, 0.30, 0.06, 56, -6)),
        K(0.50, p=(0, -0.24, -0.14), pr=(74, 0, 0), sp=(16, 0, 0), ch=(10, 0, 0), he=(-30, 0, 0), rp=(-0.56, -0.28, 0.42), ra=tool((-0.46, 0.86, 0.20), (-0.6, -0.1, 0.8)), lp=(0.44, -0.62, 0.40),
          fl=(0.14, 0.24, 0.22, 76, 6), fr=(-0.14, 0.34, 0.26, 84, -6)),
    ], back=False, contact=0.5)

    # crouched in the wheat, up in a high arc (the way through the air is made by ReaperBoss), the blade comes down first
    move("Reaper_Leap", 2.0, R_DRAG, [
        K(0.36, p=(0, 0.02, -0.21), pr=(14, 0, 0), sp=(28, 0, 0), ch=(20, 0, 0), he=(-34, 0, 0), rp=(-0.54, 0.0, 0.50), lp=(0.40, -0.30, 0.34), fl=(0.16, -0.12, 0, 0, 10), fr=(-0.16, 0.12, 0, 12, -12)),
        K(0.56, p=(0, 0.0, 0.06), pr=(4, 0, 0), sp=(-2, 0, -4), ch=(-4, 0, -8), he=(0, 0, 8), rp=(-0.56, 0.03, 0.98), ra=tool((-0.45, 0.62, 0.62), (-0.3, 0.3, 0.9)), re=(-0.8, 0.5, 0.0),
          lp=(0.56, -0.22, 0.86), la=tool((0.7, -0.6, 0.2)), fl=(0.16, 0.10, 0.12, 40, 8), fr=(-0.16, 0.16, 0.14, 50, -10)),
        K(0.86, p=(0, 0.02, 0.10), pr=(-4, 0, 0), sp=(-8, 0, -8), ch=(-9, 0, -12), he=(6, 0, 12), rp=(-0.57, 0.05, 1.06), ra=tool((-0.42, 0.74, 0.50), (-0.1, 0.4, 0.9)),
          lp=(0.54, -0.34, 0.92), fl=(0.16, -0.12, 0.30, 26, 8), fr=(-0.16, 0.14, 0.24, 58, -10)),
        K(1.00, p=(0, -0.04, 0.02), pr=(4, 0, 0), sp=(6, 0, -2), ch=(4, 0, -4), he=(-10, 0, 4), rp=(-0.46, -0.32, 1.02), ra=tool((-0.22, -0.55, 0.80), (0, -0.85, -0.5)), lp=(0.44, -0.34, 0.78),
          tw=(-0.24, 0), fl=(0.17, -0.28, 0.12, -8, 6), fr=(-0.17, 0.12, 0.10, 30, -12)),
        K(1.10, True, p=(0, -0.06, -0.20), pr=(12, 0, 0), sp=(24, 0, 4), ch=(18, 0, 6), ne=(2, 0, 0), he=(-28, 0, -6), rp=(-0.14, -0.50, 0.56), ra=tool((0.04, -1, 0.20), (0, 0, -1)), re=(-0.8, 0.4, 0.0),
          lp=(0.50, -0.34, 0.54), la=tool((0.3, -0.9, -0.2)), tw=(-0.24, 0), fl=(0.19, -0.30, 0, 0, 10), fr=(-0.18, 0.16, 0, 24, -22)),
        K(1.18, p=(0, -0.06, -0.225), sp=(27, 0, 4), ch=(20, 0, 6), he=(-24, 0, -6), lp=(0.50, -0.36, 0.46)),
        # it is stuck
        K(1.46, p=(0, -0.02, -0.19), sp=(20, 0, 0), ch=(14, 0, -2), he=(-22, 0, 2), rp=(-0.15, -0.48, 0.565), ra=tool((0.03, -1, 0.21), (0, 0, -1))),
        K(1.58, p=(0, 0.02, -0.14), pr=(4, 0, 0), sp=(10, 0, -4), ch=(6, 0, -8), he=(-14, 0, 8), rp=(-0.34, -0.48, 0.64), ra=tool((-0.10, -1, 0.26), (0, -0.1, -1)), lp=(0.50, -0.26, 0.60), fl=(0.19, -0.27, 0.01, 0, 10)),
        K(1.72, p=(0, 0.05, -0.08), pr=(2, 0, -4), sp=(4, 0, -8), ch=(2, 0, -12), he=(-6, 0, 16), rp=(-0.50, -0.34, 0.76), ra=tool((-0.75, -0.10, 0.45), (-0.1, -0.9, 0)), tw=(-0.26, 0),
          lp=(0.42, -0.22, 0.70), fl=(0.18, -0.20, 0.03, 6, 10), fr=(-0.17, 0.11, 0, 0, -20)),
    ], contact=1.1, tremble=[(1.10, 1.26, 1.4), (1.44, 1.60, 1.2)])

    # lifts the scythe high, holds it there, and rams the foot of it into the ground: the field burns
    move("Reaper_Harvest", 2.1, R_AIM, [
        K(0.20, p=(0, 0, -0.14), sp=(18, 0, -4), ch=(15, 0, -6), he=(-8, 0, 6), tw=(-0.33, 0), lp=(0.40, -0.26, 0.60), rp=(-0.46, -0.42, 0.64), ra=tool((-0.75, -0.10, 0.45), (-0.1, -0.9, 0))),
        K(0.62, p=(0, 0.04, -0.02), pr=(-4, 0, 0), sp=(-8, 0, 0), ch=(-9, 0, -4), ne=(-2, 0, 0), he=(-8, 0, 2), rp=(-0.58, -0.20, 1.06), ra=tool((-0.06, -0.02, 1), (-0.35, -0.95, 0)), re=(-0.9, 0.2, -0.3),
          rs=(0, 0, 0.05), lp=(0.62, -0.12, 0.98), la=tool((0.75, -0.4, 0.5)), fl=(0.17, -0.13, 0, 0, 14)),
        K(1.22, p=(0, 0.055, -0.005), pr=(-5, 0, 0), sp=(-10, 0, 0), ch=(-12, 0, -4), he=(-12, 0, 2), rp=(-0.58, -0.18, 1.10), ra=tool((-0.05, 0.02, 1), (-0.35, -0.95, 0)), lp=(0.64, -0.08, 1.04),
          fl=(0.17, -0.17, 0.05, 6, 12)),
        K(1.40, True, p=(-0.02, -0.04, -0.19), pr=(8, 0, 0), sp=(20, 0, -4), ch=(17, 0, -8), he=(-26, 0, 8), rp=(-0.50, -0.30, 0.522), ra=tool((-0.03, -0.03, 1), (-0.35, -0.95, 0)), rs=(0, 0, 0),
          re=(-0.8, 0.6, 0.0), lp=(0.48, 0.10, 0.62), la=tool((0.4, 0.2, -0.8)), fl=(0.18, -0.24, 0, 0, 10), fr=(-0.17, 0.13, 0, 14, -24)),
        K(1.50, p=(-0.02, -0.04, -0.205), sp=(23, 0, -4), ch=(19, 0, -8), he=(-22, 0, 8), rp=(-0.50, -0.30, 0.520)),
        K(1.78, p=(-0.01, 0.0, -0.12), sp=(10, 0, -2), ch=(8, 0, -6), he=(-18, 0, 8), rp=(-0.49, -0.28, 0.540), ra=tool((-0.05, -0.05, 1), (-0.35, -0.95, 0)), lp=(0.46, -0.10, 0.66),
          fl=(0.18, -0.22, 0.03, 6, 10), tw=(-0.33, 0)),
    ], contact=1.4, tremble=[(0.60, 1.26, 1.0), (1.40, 1.60, 1.2)])

    wide = dict(tw=(-0.33, 0), rp=(-0.62, -0.12, 0.90), ra=tool((-0.80, -0.10, 0.60), (-0.3, -0.9, 0)), lp=(0.64, -0.12, 0.90), la=tool((0.8, -0.4, 0.3)))
    roar("Reaper_Roar", 1.3, R_AIM, low=dict(tw=(-0.33, 0), rp=(-0.36, -0.46, 0.56), lp=(0.34, -0.34, 0.56)), wide=wide)

    # folds up over the scythe and tears himself open again; in the last phase the hat goes
    move("Reaper_Rage", 1.5, R_AIM, [
        K(0.18, p=(0, 0.02, -0.17), pr=(6, 0, 0), sp=(26, 0, 0), ch=(24, 0, 0), ne=(6, 0, 0), he=(12, 0, 0), tw=(-0.33, 0), rp=(-0.36, -0.50, 0.52), lp=(0.32, -0.36, 0.54)),
        K(0.36, True, p=(0, 0.035, 0.0), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-16, 0, 0), ne=(-6, 0, 0), he=(-14, 0, 0), **wide),
        K(0.62, p=(0, 0.04, -0.01), sp=(-13, 5, 6), ch=(-15, 4, 8), he=(-16, 12, 10)),
        K(0.88, p=(0, 0.04, -0.01), sp=(-14, -5, -6), ch=(-16, -4, -8), he=(-16, -12, -10)),
        K(1.14, p=(0, 0.035, -0.02), sp=(-12, 0, 0), ch=(-14, 0, 0), he=(-14, 0, 0), **wide),
    ], contact=0.36, tremble=[(0.34, 1.18, 1.8)])

    hit("Reaper_Hit", R_AIM, dict(tw=(-0.33, 0), rp=(-0.50, -0.34, 0.72), ra=tool((-0.92, -0.05, 0.05), (0, -1, 0)), lp=(0.54, -0.14, 0.82), la=tool((0.6, -0.5, 0.5))))

    # his cover is gone: thrown out into the open, holds on to the scythe and sways
    reel = []
    for i in range(4):
        a = i * math.pi * 0.7
        c, s = math.cos(a), math.sin(a)
        reel.append(K(0.62 + i * 0.29, p=(-0.03 + 0.04 * c, 0.02 + 0.025 * s, -0.14), pr=(3, 5 * c, 0), sp=(16 + 6 * s, 8 * c, 0), ch=(16 + 5 * s, 6 * c, 5 * s), he=(12 + 8 * s, 12 * c, 10 * s),
                      lp=(0.42 + 0.03 * c, -0.20, 0.42 + 0.02 * s)))
    post = dict(rp=(-0.50, -0.26, 0.522), ra=tool((-0.03, 0.02, 1), (-0.4, -0.9, 0)), re=(-0.8, 0.5, 0.0))
    move("Reaper_Stun", 2.0, R_DRAG, [
        K(0.06, p=(0, 0.04, -0.15), sp=(-8, 4, 0), ch=(-12, 4, 0), he=(-16, 0, 0), lp=(0.58, -0.12, 0.90), rp=(-0.52, -0.04, 0.70)),
        K(0.24, p=(0, 0.08, -0.08), pr=(-4, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), he=(-14, 0, 0), lp=(0.60, -0.16, 0.94), la=tool((0.7, -0.5, 0.5)), rp=(-0.56, -0.10, 0.76), ra=tool((-0.5, 0.1, 0.8), (-0.5, -0.8, 0)),
          fr=(-0.17, 0.20, 0.04, 14, -20), fl=(0.17, -0.06, 0, 0, 14)),
        K(0.44, p=(-0.02, 0.03, -0.13), sp=(12, 4, 0), ch=(12, 4, 0), he=(8, 6, 0), la=tool((0.2, -0.3, -0.9)), fr=(-0.17, 0.20, 0, 8, -20), **post),
    ] + reel + [
        K(1.66, p=(0, 0.02, -0.12), sp=(12, 0, 0), ch=(10, 0, 0), he=(-4, 0, 0), lp=(0.42, -0.18, 0.50), fr=(-0.17, 0.20, 0, 8, -20), fl=(0.17, -0.06, 0, 0, 14), **post),
        K(1.84, rp=(-0.50, -0.12, 0.62), ra=tool((-0.55, 0.45, 0.35), (-0.5, -0.3, 0.7)), fr=(-0.17, 0.12, 0.04, 8, -14)),
    ], contact=0.06)

    # the strings are cut: holds on to the scythe, sinks to his knees and hangs there, an empty scarecrow
    move("Reaper_Death", 2.5, R_AIM, [
        K(0.12, p=(0, 0.07, -0.05), sp=(-12, 0, -8), ch=(-15, -4, -10), he=(-16, 0, 0), tw=(-0.33, 0), rp=(-0.56, -0.16, 0.82), ra=tool((-0.6, -0.3, 0.6), (-0.4, -0.9, 0)), lp=(0.56, -0.12, 0.86), la=tool((0.6, -0.4, 0.5))),
        K(0.42, p=(-0.03, 0.03, -0.11), pr=(2, -5, 0), sp=(12, -6, 0), ch=(12, -5, 0), he=(10, -6, 0), lp=(0.42, -0.16, 0.48), la=tool((0.1, -0.3, -0.95)), fr=(-0.18, 0.16, 0, 8, -20), **post),
        K(0.80, p=(-0.05, 0.02, -0.13), pr=(2, -7, 0), sp=(12, -8, 0), ch=(10, -6, 0), he=(-12, -6, 6), lp=(0.40, -0.18, 0.46), fl=(0.17, -0.08, 0, 0, 12), fr=(-0.18, 0.16, 0, 8, -20), **post),
        K(1.12, True, p=(0, 0.06, -0.205), pr=(2, 0, 0), sp=(10, 0, 0), ch=(10, 0, 0), he=(14, 0, 0), fl=(0.16, 0.27, 0.02, 72, 6), fr=(-0.16, 0.28, 0.02, 72, -8),
          rp=(-0.50, -0.24, 0.50), ra=tool((-0.08, -0.10, 1), (-0.4, -0.9, 0)), lp=(0.42, -0.14, 0.38)),
        K(1.40, p=(0, 0.07, -0.195), sp=(5, 0, 0), ch=(4, 0, 0), he=(-10, 0, 0), rp=(-0.50, -0.26, 0.50), ra=tool((-0.20, -0.30, 0.93), (-0.5, -0.8, 0)), lp=(0.44, -0.12, 0.36)),
        # the scythe tips over, the head follows
        K(1.62, rp=(-0.50, -0.31, 0.35), ra=tool((-0.36, -0.72, 0.62), (-0.7, -0.6, 0))),
        K(1.78, True, p=(0, 0.07, -0.205), pr=(5, 0, 0), sp=(18, 3, 0), ch=(16, 3, 0), ne=(8, 0, 0), he=(20, 4, 4), rp=(-0.50, -0.34, 0.075), ra=tool((-0.45, -0.89, 0.0), (-0.9, 0.4, 0.02)),
          lp=(0.40, -0.26, 0.12), la=tool((0.2, -0.9, -0.2), (0, 0, 1))),
        K(1.92, p=(0, 0.07, -0.20), sp=(15, 3, 0), ch=(13, 3, 0), he=(12, 4, 4), rp=(-0.50, -0.34, 0.085)),
        K(2.12, p=(0, 0.07, -0.205), sp=(20, 3, 0), ch=(18, 3, 0), ne=(10, 0, 0), he=(24, 6, 6), rp=(-0.50, -0.34, 0.075), lp=(0.40, -0.27, 0.10)),
        K(2.50, p=(0, 0.07, -0.205), pr=(5, 0, 0), sp=(20, 3, 0), ch=(18, 3, 0), ne=(10, 0, 0), he=(25, 7, 6), fl=(0.16, 0.27, 0.02, 72, 6), fr=(-0.16, 0.28, 0.02, 72, -8),
          rp=(-0.50, -0.34, 0.075), ra=tool((-0.45, -0.89, 0.0), (-0.9, 0.4, 0.02)), lp=(0.40, -0.27, 0.10), la=tool((0.2, -0.9, -0.2), (0, 0, 1)), tw=(-0.33, 0)),
    ], back=False, ground=True)


# ---------------- The Switchman of Tungelheim Depot: switch lever right, signal lantern left ----------------
# Upright and stiff like a man in uniform, the opposite of the Reaper. The lantern hangs by itself (its turn is made in
# render_boss_anim.py and in SwitchmanOutfit.cs), so la only turns the fist.

S_AIM = on(REST, p=(0, 0.01, -0.055), pr=(1, 0, -8), sp=(3, 0, -6), ch=(2, 0, -8), ne=(-2, 0, 8), he=(-12, 0, 14),
           fl=(0.15, -0.14, 0, 0, 4), fr=(-0.15, 0.11, 0, 0, -30),
           rp=(-0.50, -0.06, 0.62), ra=tool((-0.55, 0.55, -0.40)), re=(-0.8, 0.5, 0.0),
           lp=(0.34, -0.42, 0.86), la=plate(), le=(0.5, 0.9, 0.0))
# stands at the platform and waits: both feet together, the lever as a cane
S_IDLE = on(S_AIM, p=(-0.02, 0, -0.035), pr=(0, -2, 0), sp=(0, -1, 0), ch=(-1, -1, -3), ne=(0, 0, 2), he=(-7, 0, 4),
            fl=(0.13, -0.03, 0, 0, 16), fr=(-0.13, 0.02, 0, 0, -16),
            rp=(-0.47, -0.20, 0.525), ra=tool((-0.03, -0.01, 1), (-0.4, -0.9, 0)), re=(-0.7, 0.7, -0.1),
            lp=(0.43, -0.12, 0.58), le=(0.8, 0.6, 0.0))
# over the shoulder
S_CARRY = on(S_AIM, p=(0, 0, -0.06), pr=(2, 0, 0), sp=(4, 0, 0), ch=(3, 0, 0), ne=(-2, 0, 0), he=(-13, 0, 0),
             rp=(-0.40, -0.24, 0.80), ra=tool((-0.20, 0.72, 0.56), (0, -0.6, 0.8)), re=(-0.7, 0.5, -0.5),
             lp=(0.37, -0.34, 0.80))
# he comes for you: the light held out in front of him, the lever drags behind
S_HUNT = on(S_AIM, p=(0, -0.01, -0.07), pr=(9, 0, 0), sp=(12, 0, 0), ch=(9, 0, 0), ne=(0, 0, 0), he=(-20, 0, 0),
            rp=(-0.52, 0.02, 0.60), ra=tool((-0.42, 0.80, -0.36)), re=(-0.8, 0.6, 0.0),
            lp=(0.26, -0.52, 0.94))

# the lantern: when it is in his left hand, and which glass burns (SwitchmanOutfit.cs)
AWAY = {"Switchman_Throw": (0.90, 1.30)}
GREEN = ("Switchman_Sweep", "Switchman_Back", "Switchman_Run")
DARK = {"Switchman_Throw": (1.30, 1.45), "Switchman_Stun": (0.10, 3.60), "Switchman_Death": (1.70, 99.0)}


def lantern_at(name, t):
    """(in his hand, the glass that burns or None)"""
    a, b = AWAY.get(name, (9, 9))
    c, d = DARK.get(name, (99, 99))
    return not a <= t < b, None if c <= t < d else "glow_green" if name in GREEN else "glow_red"


def switchman():
    def stand(v, w, k=1.0):
        # breathes in the chest only, looks left and right along the track
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.010 * s * k, 0, 0.006 * b)
        inc(v, "sp", 0.8 * b, 1.2 * s * k, 0)
        inc(v, "ch", -2.6 * b, 0.6 * s, 0.8 * s)
        inc(v, "he", 1.5 * b, 0, 13 * k * math.sin(w - 0.9))
        inc(v, "lp", 0.006 * s, 0.008 * math.sin(w + 0.4), 0.008 * b)
        inc(v, "ls", 0, 0, 0.010 * b)

    loop("Switchman_Idle", 4.6, S_IDLE, stand)

    def ready(v, w):
        stand(v, w, 0.25)
        inc(v, "lp", 0, 0, 0.010 * math.sin(w))
        inc(v, "rp", 0.005 * math.sin(w + 0.6), 0, 0.008 * math.sin(w))
    loop("Switchman_Aim", 2.4, S_AIM, ready)

    # measured steps, sleeper after sleeper
    walk("Switchman_Walk", S_CARRY, dict(fa=0.215, fb=-0.305, duty=0.52, lift=0.055, drop=0.070, bob=0.013, low=0.07, strike=-11.0, off=38.0,
                                         sway=0.018, roll=3.5, hips=8.0, chest=7.0, wide=0.115, toes=8, swing=dict(rp=0.012, lp=0.045)))
    walk("Switchman_Run", S_HUNT, dict(fa=0.245, fb=-0.355, duty=0.243, lift=0.110, drop=0.090, bob=0.024, low=0.13, strike=-8.0, off=48.0,
                                       sway=0.012, roll=4.0, hips=10.0, chest=8.0, wide=0.115, toes=6, swing=dict(rp=0.03, lp=0.03)), frames=36)

    # the lever: heaved up behind him, held there, and round in one cut from his right to his left
    move("Switchman_Sweep", 1.75, S_AIM, [
        K(0.16, p=(0, 0, -0.10), sp=(9, 0, -8), ch=(7, 0, -12), he=(-10, 0, 20), rp=(-0.46, -0.14, 0.58), lp=(0.38, -0.36, 0.74)),
        K(0.48, p=(-0.03, 0.05, -0.05), pr=(-2, 0, -14), sp=(-2, 2, -14), ch=(-3, 2, -20), ne=(4, 0, 12), he=(-2, 0, 32), rp=(-0.58, -0.04, 0.98), ra=tool((-0.62, 0.42, 0.66), (-0.5, -0.8, 0)),
          re=(-0.9, 0.2, -0.3), lp=(0.44, -0.34, 0.80), fl=(0.15, -0.18, 0.03, 8, 2)),
        K(0.82, p=(-0.03, 0.08, -0.075), pr=(-3, 0, -17), sp=(-4, 2, -17), ch=(-5, 2, -25), he=(0, 0, 38), rp=(-0.57, 0.05, 1.04), ra=tool((-0.52, 0.62, 0.58), (-0.6, -0.7, 0)),
          lp=(0.46, -0.30, 0.84), fl=(0.15, -0.21, 0.05, 2, 0)),
        K(0.92, p=(-0.01, 0.0, -0.10), pr=(4, 0, -6), sp=(6, 0, -7), ch=(6, 0, -10), he=(-10, 0, 14), rp=(-0.60, -0.34, 0.86), ra=tool((-0.88, -0.36, 0.22), (0.3, -0.8, 0)),
          lp=(0.52, -0.14, 0.84), fl=(0.16, -0.31, 0.02, -8, 0)),
        K(1.00, True, p=(0.01, -0.09, -0.14), pr=(8, 0, 7), sp=(14, 0, 8), ch=(12, 0, 13), ne=(2, 0, -6), he=(-20, 0, -14), rp=(-0.34, -0.50, 0.66),
          ra=tool((0.12, -1, -0.24), (1, 0.1, 0)), re=(-0.8, 0.4, 0.0), lp=(0.60, 0.02, 0.82), le=(0.1, 1, 0.4), fl=(0.17, -0.33, 0, 0, -2), fr=(-0.15, 0.15, 0, 22, -26)),
        K(1.11, p=(0.02, -0.09, -0.15), pr=(8, 0, 12), sp=(13, 0, 14), ch=(11, 0, 22), he=(-18, 0, -30), rp=(-0.02, -0.52, 0.66), ra=tool((0.88, -0.48, -0.22), (0.3, 0.95, 0)),
          lp=(0.60, 0.10, 0.78), re=(-0.6, 0.4, 0.7)),
        K(1.26, p=(0.02, -0.08, -0.135), sp=(12, 0, 15), ch=(10, 0, 23), he=(-16, 0, -32), rp=(0.00, -0.50, 0.68), ra=tool((0.93, -0.36, -0.18), (0.2, 0.95, 0)), fl=(0.17, -0.33, 0, 0, -2)),
        K(1.46, p=(0.01, -0.03, -0.08), pr=(3, 0, 0), sp=(6, 0, 2), ch=(5, 0, 3), he=(-10, 0, 0), rp=(-0.42, -0.40, 0.80), ra=tool((-0.20, -0.62, 0.60), (0.4, -0.3, 0.6)),
          lp=(0.44, -0.24, 0.80), fl=(0.15, -0.23, 0.04, 6, 2), fr=(-0.15, 0.11, 0, 6, -28)),
        K(1.60, rp=(-0.52, -0.20, 0.76), ra=tool((-0.66, 0.15, 0.36))),
    ], contact=1.0, tremble=[(0.50, 0.84, 0.7)])

    # and back again from his left to his right: the last phase
    move("Switchman_Back", 1.55, S_AIM, [
        K(0.24, p=(0.01, -0.02, -0.11), pr=(4, 0, 8), sp=(8, 0, 12), ch=(7, 0, 18), he=(-14, 0, -24), rp=(-0.02, -0.48, 0.70), ra=tool((0.90, -0.42, 0.08), (0, 0.3, 1)),
          lp=(0.60, 0.08, 0.76), le=(0.1, 1, 0.4), re=(-0.6, 0.4, 0.7)),
        K(0.70, p=(0.03, 0.05, -0.10), pr=(1, 0, 14), sp=(4, 0, 17), ch=(3, 0, 26), ne=(3, 0, -10), he=(-8, 0, -36), rp=(0.02, -0.44, 0.80), ra=tool((0.90, -0.30, 0.38), (-0.4, 0, 0.9)),
          lp=(0.58, 0.12, 0.76), re=(-0.6, 0.4, 0.7), fl=(0.16, -0.13, 0, 0, 10), fr=(-0.16, -0.02, 0.05, 4, -14)),
        K(0.80, p=(0.01, -0.03, -0.12), sp=(9, 0, 8), ch=(8, 0, 12), rp=(-0.06, -0.52, 0.72), ra=tool((0.62, -0.78, 0.05), (-0.8, -0.5, 0.2)), fr=(-0.17, -0.18, 0.03, -6, -10)),
        K(0.90, True, p=(-0.02, -0.09, -0.15), pr=(8, 0, -6), sp=(14, 0, -8), ch=(12, 0, -13), he=(-20, 0, 16), rp=(-0.34, -0.50, 0.66), ra=tool((-0.12, -1, -0.24), (-1, 0.1, 0)),
          re=(-0.8, 0.4, 0.0), fr=(-0.17, -0.24, 0, 0, -8), fl=(0.16, 0.10, 0, 20, 22), lp=(0.60, -0.04, 0.82)),
        K(1.01, p=(-0.03, -0.08, -0.15), pr=(7, 0, -13), sp=(12, 0, -14), ch=(10, 0, -21), he=(-16, 0, 32), rp=(-0.60, -0.24, 0.68), ra=tool((-0.94, -0.10, -0.24), (-0.1, 0.9, 0.3)), lp=(0.40, -0.26, 0.86)),
        K(1.18, rp=(-0.58, -0.14, 0.68), ra=tool((-0.88, 0.16, -0.26)), sp=(9, 0, -12), ch=(7, 0, -17), fr=(-0.17, -0.24, 0, 0, -8), fl=(0.16, 0.10, 0, 20, 22), p=(-0.02, -0.06, -0.12)),
        K(1.36, p=(0, -0.01, -0.08), fr=(-0.16, -0.06, 0.05, 8, -20), fl=(0.15, -0.02, 0, 4, 12)),
    ], contact=0.9, tremble=[(0.40, 0.72, 0.7)])

    # throws the points: the toe goes into the ground on the contact, then he hauls the lever over
    move("Switchman_Points", 1.4, S_AIM, [
        K(0.14, p=(0, 0, -0.09), sp=(8, 0, -2), ch=(6, 0, -4), rp=(-0.50, -0.20, 0.78), ra=tool((-0.58, 0.28, 0.40)), lp=(0.40, -0.40, 0.82)),
        K(0.34, p=(0, 0.04, -0.02), pr=(-3, 0, 0), sp=(-6, 0, -2), ch=(-7, 0, -4), ne=(0, 0, 0), he=(-4, 0, 4), rp=(-0.46, -0.30, 1.12), ra=tool((-0.06, -0.52, 0.84), (0, -0.85, -0.5)),
          re=(-0.9, 0.2, -0.3), rs=(0, 0, 0.04), lp=(0.50, -0.28, 1.12), fl=(0.15, -0.16, 0.06, 6, 4)),
        K(0.47, rp=(-0.46, -0.28, 1.14), ra=tool((-0.05, -0.40, 0.90), (0, -0.9, -0.4)), lp=(0.51, -0.26, 1.15)),
        K(0.60, True, p=(-0.01, -0.09, -0.15), pr=(7, 0, 0), sp=(16, 0, -2), ch=(13, 0, -4), he=(-24, 0, 6), rp=(-0.32, -0.47, 0.835), ra=tool((0.02, -0.58, -0.80), (0, -0.8, 0.6)), re=(-0.9, 0.2, 0.0),
          rs=(0, 0, 0), lp=(0.60, -0.20, 1.06), fl=(0.16, -0.31, 0, 0, 2), fr=(-0.15, 0.13, 0, 18, -26)),
        K(0.68, p=(-0.01, -0.09, -0.165), sp=(18, 0, -2), ch=(14, 0, -4)),
        K(0.96, p=(0, 0.03, -0.13), pr=(1, 0, 0), sp=(3, 0, -2), ch=(1, 0, -4), he=(-8, 0, 6), rp=(-0.34, -0.33, 0.90), ra=tool((0.02, -0.72, -0.70), (0, -0.7, 0.7)), lp=(0.52, -0.24, 1.02),
          fl=(0.16, -0.31, 0, 0, 2)),
        K(1.12, rp=(-0.45, -0.34, 0.88), ra=tool((-0.30, -0.62, 0.55)), fl=(0.15, -0.22, 0.04, 6, 2), lp=(0.42, -0.36, 0.94)),
        K(1.26, rp=(-0.52, -0.20, 0.76), ra=tool((-0.66, 0.15, 0.36))),
    ], contact=0.6, tremble=[(0.60, 0.92, 1.3)])

    # swings the lantern back and lets it go; the one from his belt follows
    move("Switchman_Throw", 1.6, S_AIM, [
        K(0.16, p=(0, 0, -0.09), sp=(8, 0, 4), ch=(6, 0, 6), he=(-10, 0, 0), lp=(0.44, -0.22, 0.66)),
        K(0.44, p=(0, 0.06, -0.08), pr=(-1, 0, 10), sp=(0, 0, 13), ch=(-1, 0, 18), ne=(3, 0, -8), he=(-6, 0, -28), lp=(0.56, 0.14, 0.78), la=plate(-30, 0, 20), le=(0.8, 0.5, 0.2),
          fl=(0.15, -0.16, 0.03, 8, 8), rp=(-0.54, -0.20, 0.74), ra=tool((-0.72, 0.05, 0.40))),
        K(0.72, p=(0, 0.09, -0.11), pr=(-2, 0, 13), sp=(-2, 0, 16), ch=(-3, 0, 22), he=(-4, 0, -34), lp=(0.55, 0.22, 0.86), la=plate(-50, 0, 20), fl=(0.15, -0.21, 0.06, -4, 6), rp=(-0.55, -0.22, 0.78)),
        K(0.90, True, p=(0, -0.09, -0.11), pr=(6, 0, -5), sp=(10, 0, -8), ch=(8, 0, -14), ne=(2, 0, 6), he=(-16, 0, 18), lp=(0.28, -0.52, 1.02), la=plate(60, 0, -10), le=(0.9, 0.2, -0.2),
          fl=(0.16, -0.32, 0, 0, 0), fr=(-0.15, 0.14, 0, 20, -28), rp=(-0.56, 0.04, 0.62), ra=tool((-0.75, 0.40, -0.34))),
        K(1.02, sp=(13, 0, -10), ch=(10, 0, -16), lp=(0.18, -0.52, 0.80), la=plate(80, 0, -20)),
        K(1.30, p=(0, 0.0, -0.08), pr=(2, 0, -2), sp=(6, 0, 4), ch=(4, 0, 6), he=(-10, 0, -4), lp=(0.36, 0.20, 0.66), la=plate(0, 0, 40), le=(0.9, 0.6, 0.2), fl=(0.15, -0.22, 0.03, 6, 2), fr=(-0.15, 0.11, 0, 6, -30)),
        K(1.44, lp=(0.52, -0.06, 0.74), la=plate(0, 0, 20)),
    ], contact=0.9, tremble=[(0.46, 0.74, 0.6)])

    # "All change!": sets the toe against the rim of the turntable and walks the lever round
    move("Switchman_Turn", 1.7, S_AIM, [
        K(0.09, rp=(-0.53, -0.20, 0.82), ra=tool((-0.64, 0.10, 0.40))),
        K(0.18, p=(-0.02, 0.02, -0.06), sp=(-2, 0, -8), ch=(-3, 0, -12), he=(-4, 0, 18), rp=(-0.52, -0.22, 0.98), ra=tool((-0.45, -0.60, 0.55), (0, -0.7, -0.6)), lp=(0.44, -0.30, 0.88)),
        K(0.38, True, p=(-0.05, -0.06, -0.13), pr=(6, 0, -12), sp=(14, 0, -10), ch=(11, 0, -16), he=(-20, 0, 24), rp=(-0.58, -0.38, 0.835), ra=tool((0.10, -0.55, -0.80), (0, -0.8, 0.5)),
          lp=(0.50, -0.24, 0.92), fl=(0.17, -0.25, 0, 0, 0), fr=(-0.18, 0.12, 0, 12, -30)),
        K(0.52, p=(-0.05, -0.05, -0.15), sp=(16, -4, -10), ch=(12, -4, -16)),
        K(0.80, True, p=(0.03, -0.06, -0.14), pr=(6, 0, 8), sp=(14, 5, 6), ch=(11, 5, 10), he=(-20, 0, -8), rp=(-0.26, -0.50, 0.835), ra=tool((-0.18, -0.55, -0.80), (0, -0.8, 0.5)),
          lp=(0.60, -0.04, 0.92), fl=(0.17, -0.25, 0, 0, 0), fr=(-0.18, 0.12, 0, 20, -24)),
        K(1.12, p=(0.06, -0.05, -0.12), pr=(5, 0, 14), sp=(12, 7, 10), ch=(9, 6, 16), he=(-16, 0, -18), rp=(-0.08, -0.52, 0.85), ra=tool((-0.36, -0.48, -0.80), (0, -0.8, 0.5)), lp=(0.60, 0.02, 0.90)),
        K(1.36, p=(0.02, -0.02, -0.08), rp=(-0.42, -0.38, 0.88), ra=tool((-0.35, -0.55, 0.55)), fl=(0.16, -0.20, 0.04, 6, 2), lp=(0.44, -0.26, 0.90)),
        K(1.54, rp=(-0.52, -0.20, 0.76), ra=tool((-0.66, 0.15, 0.36))),
    ], contact=0.8, tremble=[(0.40, 0.78, 1.5)])

    # the signal of his trade: the red light swung high in a wide arc, for a train that has to come in
    swing = []
    for i, t in enumerate((0.50, 0.84, 1.18, 1.50)):
        s = 1 if i % 2 == 0 else -1
        swing.append(K(t, lp=(0.70, -0.10, 1.06) if s > 0 else (0.22, -0.46, 1.06), p=(0.03 * s, 0, -0.045), pr=(0, 2 * s, 3 * s), sp=(-3, 4 * s, 4 * s), ch=(-5, 4 * s, 7 * s), he=(-9, -3 * s, -4 * s)))
        if i < 3:
            swing.append(K(t + 0.17, lp=(0.50, -0.38, 1.20)))
    post = dict(rp=(-0.47, -0.22, 0.525), ra=tool((-0.03, -0.01, 1), (-0.4, -0.9, 0)), re=(-0.7, 0.7, -0.1))
    move("Switchman_Signal", 1.9, S_AIM, [
        K(0.20, p=(0, 0, -0.08), sp=(6, 0, 0), ch=(5, 0, 0), lp=(0.42, -0.34, 0.72), le=(0.9, 0.2, -0.2), **post),
    ] + swing + [K(1.68, lp=(0.42, -0.38, 0.96), **post)], contact=0.5)

    wide = dict(rp=(-0.62, -0.14, 0.92), ra=tool((-0.72, -0.20, 0.62), (-0.4, -0.8, 0)), lp=(0.60, -0.20, 1.12))
    roar("Switchman_Roar", 1.3, S_AIM, low=dict(rp=(-0.50, -0.26, 0.74), ra=tool((-0.66, 0.05, 0.36)), lp=(0.32, -0.40, 0.66)), wide=wide)

    # beats the lever on the rail, twice, like a man who calls over a whole yard, and rears up
    move("Switchman_Rage", 1.5, S_AIM, [
        K(0.09, rp=(-0.52, -0.20, 0.80), ra=tool((-0.64, 0.15, 0.40))),
        K(0.18, p=(0, 0.02, -0.05), sp=(-3, 0, -4), ch=(-5, 0, -8), he=(-2, 0, 8), rp=(-0.50, -0.24, 0.98), ra=tool((-0.30, -0.70, 0.50)), lp=(0.44, -0.30, 0.92)),
        K(0.36, True, p=(0, -0.05, -0.15), pr=(5, 0, 0), sp=(16, 0, -4), ch=(14, 0, -6), he=(-20, 0, 6), rp=(-0.38, -0.44, 0.60), ra=tool((-0.10, -0.92, -0.38)), lp=(0.52, -0.28, 0.80)),
        K(0.52, p=(0, 0, -0.08), sp=(4, 0, -4), ch=(2, 0, -8), rp=(-0.46, -0.32, 0.90), ra=tool((-0.24, -0.82, 0.36))),
        K(0.66, True, p=(0, -0.05, -0.155), sp=(17, 0, -4), ch=(15, 0, -6), he=(-22, 0, 6), rp=(-0.38, -0.44, 0.60), ra=tool((-0.10, -0.92, -0.38))),
        K(0.88, True, p=(0, 0.035, 0.0), pr=(-5, 0, 0), sp=(-10, 0, 0), ch=(-13, 0, 0), ne=(-4, 0, 0), he=(-12, 0, 0), **wide),
        K(1.18, p=(0, 0.035, -0.01), sp=(-11, 0, 0), ch=(-14, 0, 0), he=(-14, 0, 0), **wide),
    ], contact=0.36, tremble=[(0.86, 1.22, 1.6)])

    hit("Switchman_Hit", S_AIM, dict(rp=(-0.57, -0.10, 0.74), ra=tool((-0.72, 0.30, 0.10)), lp=(0.54, -0.18, 0.90)))

    # the last train is through and the one he waits for was not in it: down on one knee, the dead lantern beside him
    knee = dict(p=(-0.02, 0.05, -0.215), pr=(4, 0, -4), fl=(0.16, -0.17, 0, 0, 6), fr=(-0.16, 0.27, 0.02, 70, -8))
    hold = dict(rp=(-0.44, -0.30, 0.525), ra=tool((-0.02, 0.04, 1), (-0.4, -0.9, 0)), re=(-0.8, 0.5, 0.1))
    breath = []
    for i in range(5):
        t = 0.80 + i * 0.48
        breath += [K(t, sp=(20, 3, 0), ch=(19, 3, 2), ne=(10, 0, 0), he=(14, 4, 4), lp=(0.44, -0.16, 0.432)),
                   K(t + 0.24, sp=(15, 3, 0), ch=(12, 3, 2), ne=(8, 0, 0), he=(9, 4, 4), lp=(0.44, -0.16, 0.438))]
    move("Switchman_Stun", 4.0, S_AIM, [
        K(0.12, p=(0, 0.02, -0.08), sp=(-4, 0, 0), ch=(-6, 0, 0), he=(-12, 0, 4), rp=(-0.46, -0.24, 0.62), ra=tool((-0.10, -0.20, 0.95), (-0.4, -0.9, 0)), lp=(0.44, -0.26, 0.78)),
        K(0.46, True, **knee, sp=(16, 3, 0), ch=(14, 3, 2), ne=(6, 0, 0), he=(6, 4, 4), lp=(0.45, -0.18, 0.46), le=(0.9, 0.4, 0.1), **hold),
    ] + breath + [
        # he lifts his head, there is still a timetable to keep
        K(3.24, sp=(10, 0, 0), ch=(8, 0, 0), ne=(2, 0, 0), he=(-10, 0, 6), lp=(0.44, -0.18, 0.45), **knee, **hold),
        K(3.50, p=(-0.01, 0.0, -0.12), pr=(3, 0, -4), sp=(9, 0, -2), ch=(6, 0, -4), fr=(-0.16, 0.16, 0.05, 20, -18), lp=(0.42, -0.26, 0.60), rp=(-0.45, -0.28, 0.56), ra=tool((-0.05, 0.02, 1), (-0.4, -0.9, 0))),
        K(3.76, p=(0, 0.01, -0.06), fr=(-0.15, 0.11, 0, 0, -28), rp=(-0.47, -0.18, 0.62), ra=tool((-0.60, -0.10, 0.50), (-0.4, -0.9, 0)), lp=(0.36, -0.40, 0.82)),
    ], contact=0.46)

    # nobody falls here: he kneels down, puts the lantern on the ground, looks up once for the train, and the light goes out
    move("Switchman_Death", 2.5, S_AIM, [
        K(0.12, p=(0, 0.06, -0.05), sp=(-10, 0, -6), ch=(-12, -3, -8), he=(-14, 0, 0), rp=(-0.56, -0.14, 0.78), ra=tool((-0.7, -0.1, 0.4), (-0.4, -0.9, 0)), lp=(0.52, -0.18, 0.88)),
        K(0.44, p=(-0.02, 0.03, -0.10), pr=(2, -3, 0), sp=(8, -4, 0), ch=(8, -3, 0), he=(4, -4, 0), lp=(0.42, -0.30, 0.66), fr=(-0.16, 0.16, 0, 8, -20), **hold),
        K(0.82, True, p=(0, 0.06, -0.205), pr=(2, 0, 0), sp=(10, 0, 0), ch=(9, 0, 0), he=(8, 0, 0), fl=(0.15, 0.27, 0.02, 72, 6), fr=(-0.15, 0.28, 0.02, 72, -8), lp=(0.38, -0.36, 0.50), **hold),
        K(1.10, sp=(18, 4, 0), ch=(15, 4, 4), he=(10, 0, -10), lp=(0.36, -0.40, 0.425)),
        # up to the lights once more
        K(1.46, p=(0, 0.07, -0.195), sp=(2, 1, 0), ch=(-2, 1, 0), ne=(-4, 0, 0), he=(-22, 0, 0), lp=(0.36, -0.40, 0.425), rp=(-0.45, -0.32, 0.50), ra=tool((-0.10, -0.12, 0.98), (-0.4, -0.9, 0))),
        K(1.72, sp=(4, 1, 0), ch=(1, 1, 0), he=(-18, 0, 0), rp=(-0.48, -0.36, 0.34), ra=tool((-0.50, -0.60, 0.60), (-0.7, -0.6, 0))),
        K(1.92, True, p=(0, 0.07, -0.205), pr=(5, 0, 0), sp=(17, 2, 0), ch=(15, 2, 0), ne=(9, 0, 0), he=(18, 3, -4), rp=(-0.48, -0.36, 0.10), ra=tool((-0.62, -0.78, 0.0), (-0.9, 0.4, 0.02)), lp=(0.36, -0.40, 0.425)),
        K(2.06, sp=(15, 2, 0), ch=(13, 2, 0), he=(13, 3, -4), rp=(-0.48, -0.36, 0.115)),
        K(2.50, p=(0, 0.07, -0.205), pr=(5, 0, 0), sp=(20, 2, 0), ch=(18, 2, 0), ne=(11, 0, 0), he=(25, 5, -5), fl=(0.15, 0.27, 0.02, 72, 6), fr=(-0.15, 0.28, 0.02, 72, -8),
          rp=(-0.48, -0.36, 0.10), ra=tool((-0.62, -0.78, 0.0), (-0.9, 0.4, 0.02)), lp=(0.36, -0.40, 0.425)),
    ], back=False, ground=True)


# ---------------- The Poacher of Blackpine Forest: long rifle right, the left hand on it or free ----------------
# Big, slow and quiet. He stands sideways like a marksman: the arms are short, only so do both hands reach the rifle.

P_AIM = on(REST, p=(0, 0.02, -0.075), pr=(2, 0, -30), sp=(4, 0, -10), ch=(4, 0, -12), ne=(-1, 0, 18), he=(-8, 0, 32),
           fl=(0.13, -0.20, 0, 0, -10), fr=(-0.17, 0.17, 0, 0, -56),
           rp=(-0.33, -0.13, 0.68), ra=tool((0.20, -0.95, 0.26)), re=(-0.9, 0.5, -0.3),
           lp=(-0.20, -0.44, 0.76), la=tool((0.20, -0.95, 0.26)), le=(0.5, -0.3, -0.8), tw=(0.29, 1.0))
# waits beside a tree: the rifle upright, a hand on the strap of the pack
P_IDLE = on(P_AIM, p=(-0.025, 0, -0.045), pr=(1, -2, 0), sp=(6, -1, 0), ch=(6, -1, -3), ne=(3, 0, 2), he=(-4, 0, 3),
            fl=(0.17, -0.05, 0, 0, 14), fr=(-0.17, 0.03, 0, 0, -16),
            rp=(-0.45, -0.23, 0.55), ra=tool((-0.05, -0.34, 0.94), (0.3, 0.9, 0)), re=(-0.8, 0.6, -0.1),
            lp=(0.17, -0.27, 0.80), la=plate(-60, 0, -50), le=(0.9, 0.1, -0.5), tw=(0.29, 0.0))
# the rifle in one hand at his side, bent under the pack, eyes on the ground
P_CARRY = on(P_IDLE, p=(0, 0, -0.07), pr=(6, 0, 0), sp=(10, 0, 0), ch=(8, 0, 0), ne=(2, 0, 0), he=(-10, 0, 0),
             rp=(-0.47, -0.10, 0.54), ra=tool((0.02, -0.97, 0.24)), re=(-0.8, 0.7, 0.0),
             lp=(0.42, -0.16, 0.56), la=plate(-10, 0, 0), le=(0.8, 0.6, 0.0))

# the bear trap is in his left hand (PoacherOutfit.cs), and his lamp burns
TRAP = {"Poacher_Snare": (0.16, 0.55)}
LAMP_OUT = {"Poacher_Vanish": (0.95, 99.0), "Poacher_Death": (1.90, 99.0)}


def trap_at(name, t):
    a, b = TRAP.get(name, (9, 9))
    return a <= t < b


def lamp_at(name, t):
    a, b = LAMP_OUT.get(name, (999, 999))
    return not a <= t < b


def poacher():
    def stand(v, w):
        # looks over the ground, from one track to the next
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.014 * s, 0, 0.007 * b)
        inc(v, "sp", 1.2 * b, 1.4 * s, 0)
        inc(v, "ch", -3.6 * b, 0.8 * s, 1.0 * s)
        inc(v, "he", 4.0 + 3.0 * math.sin(w - 0.4), 0, 14 * math.sin(w - 0.9))
        inc(v, "rs", 0, 0, 0.012 * b)
        inc(v, "ls", 0, 0, 0.012 * b)
        inc(v, "lp", 0.002 * s, -0.004 * b, 0.010 * b)
    loop("Poacher_Idle", 5.2, P_IDLE, stand)

    def ready(v, w):
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.006 * s, 0, 0.006 * b)
        inc(v, "ch", -2.4 * b, 0, 0.6 * s)
        inc(v, "he", 1.4 * b, 0, -0.6 * s)
        inc(v, "rp", 0.002 * s, 0, 0.010 * b)
        inc(v, "ls", 0, 0, 0.008 * b)
    loop("Poacher_Aim", 2.8, P_AIM, ready)

    # snowshoes: wide, every foot lifted high and set down flat
    walk("Poacher_Walk", P_CARRY, dict(fa=0.205, fb=-0.265, duty=0.54, lift=0.095, drop=0.080, bob=0.017, low=0.08, strike=-5.0, off=26.0,
                                       sway=0.040, roll=7.0, hips=7.0, chest=8.0, wide=0.165, toes=6, swing=dict(rp=0.03, lp=0.07)))

    # the shot: the rifle comes up, he holds his breath, and it is very still for a moment
    up = dict(rp=(-0.27, -0.13, 0.94), ra=tool((0.02, -1, 0.0)), re=(-1.0, 0.1, 0.2), le=(0.3, -0.1, -1.0))
    move("Poacher_Snipe", 2.4, P_AIM, [
        K(0.16, p=(0, 0.02, -0.095), sp=(7, 0, -10), ch=(8, 0, -12), rp=(-0.33, -0.15, 0.64), fl=(0.13, -0.20, 0, 0, -10)),
        K(0.46, p=(0, 0.035, -0.07), pr=(0, -3, -34), sp=(0, -2, -12), ch=(-1, -3, -13), ne=(5, 0, 20), he=(1, 8, 35), fl=(0.13, -0.25, 0, 0, -8), fr=(-0.17, 0.19, 0, 0, -58), **up),
        K(0.84, p=(0, 0.02, -0.08), sp=(2, -2, -12), ch=(1, -3, -13), he=(2, 9, 35)),
        K(1.17, p=(0, 0.018, -0.082), sp=(2, -2, -12), ch=(1, -3, -13), rp=(-0.27, -0.13, 0.94), ra=tool((0.02, -1, 0.0))),
        # the kick goes through the whole man
        K(1.26, p=(0, 0.085, -0.075), pr=(-4, -3, -37), sp=(-6, -3, -15), ch=(-9, -4, -19), ne=(4, 0, 22), he=(6, 6, 38), rp=(-0.29, -0.05, 0.99), ra=tool((0.04, -1, 0.32)),
          fr=(-0.17, 0.19, 0, 0, -58)),
        K(1.44, p=(0, 0.045, -0.085), sp=(1, -2, -12), ch=(0, -3, -14), he=(1, 5, 35), rp=(-0.28, -0.12, 0.90), ra=tool((0.04, -1, 0.10))),
        # lowers it and works the bolt
        K(1.72, p=(0, 0.02, -0.085), pr=(2, 0, -30), sp=(7, 0, -9), ch=(7, 0, -10), he=(4, 0, 24), rp=(-0.31, -0.17, 0.76), ra=tool((0.18, -0.92, 0.40), (0.5, 0, 0.8)), re=(-0.9, 0.5, -0.3)),
        K(1.88, rp=(-0.33, -0.09, 0.755), ra=tool((0.18, -0.92, 0.42), (0.5, 0, 0.8)), ch=(6, 0, -14), tw=(0.33, 1.0)),
        K(2.02, rp=(-0.31, -0.18, 0.75), ra=tool((0.19, -0.93, 0.36), (0.3, 0, 0.9)), ch=(7, 0, -10), tw=(0.29, 1.0)),
        K(2.18, fl=(0.13, -0.22, 0.02, 4, -9), he=(-4, 0, 30)),
    ], contact=1.2, tremble=[(1.20, 1.42, 1.4)])

    # a trap off the pack, and low over the snow
    move("Poacher_Snare", 1.5, P_AIM, [
        K(0.14, p=(0, 0.0, -0.09), pr=(3, 0, -8), sp=(6, 0, 4), ch=(6, 0, 8), ne=(0, 0, 0), he=(-8, 0, 0), rp=(-0.45, -0.18, 0.62), ra=tool((-0.10, -0.75, 0.66)), tw=(0.29, 0.0),
          lp=(0.44, 0.04, 0.70), la=plate(0, 0, 0), le=(0.8, 0.8, 0.2)),
        K(0.32, p=(0, 0.05, -0.12), pr=(3, 0, 10), sp=(9, 0, 14), ch=(8, 0, 20), ne=(3, 0, -10), he=(-10, 0, -30), lp=(0.50, 0.20, 0.60), la=plate(-40, 0, 20), le=(0.8, 0.6, 0.2),
          fl=(0.17, -0.12, 0, 0, 8), fr=(-0.17, 0.10, 0, 0, -30)),
        K(0.42, p=(0, 0.03, -0.13), lp=(0.50, 0.18, 0.56), la=plate(-46, 0, 20)),
        # around the body, not through it
        K(0.49, lp=(0.52, -0.22, 0.72)),
        K(0.55, True, p=(0, -0.08, -0.13), pr=(6, 0, -6), sp=(10, 0, -10), ch=(7, 0, -16), ne=(0, 0, 6), he=(-14, 0, 18), lp=(0.26, -0.50, 0.86), la=plate(50, 0, -10), le=(0.9, 0.3, -0.2),
          fl=(0.17, -0.28, 0, 0, 4), fr=(-0.17, 0.12, 0, 18, -30), rp=(-0.50, -0.02, 0.62), ra=tool((-0.25, -0.62, 0.74))),
        K(0.72, sp=(9, 0, -12), ch=(6, 0, -18), lp=(0.20, -0.48, 1.00), la=plate(80, 0, -10)),
        K(1.02, p=(0, -0.02, -0.09), pr=(3, 0, -14), sp=(6, 0, -8), ch=(5, 0, -10), he=(-8, 0, 22), lp=(0.12, -0.42, 0.84), rp=(-0.42, -0.16, 0.66), ra=tool((-0.02, -0.86, 0.48)),
          fl=(0.15, -0.24, 0.02, 4, 0), fr=(-0.17, 0.15, 0, 6, -44)),
        K(1.26, tw=(0.29, 0.75)),
    ], contact=0.55)

    # the butt of the rifle, thrust from the hip with his whole weight
    move("Poacher_Butt", 1.7, P_AIM, [
        K(0.18, p=(0, 0.02, -0.10), sp=(7, 0, -14), ch=(6, 0, -18), he=(-8, 0, 42), rp=(-0.40, -0.14, 0.68), ra=tool((0.10, -0.60, 0.78)), tw=(0.29, 0.6)),
        K(0.46, p=(-0.02, 0.07, -0.08), pr=(-2, 0, -38), sp=(-2, 0, -16), ch=(-4, 0, -22), ne=(4, 0, 22), he=(-2, 0, 44), rp=(-0.52, 0.02, 0.80), ra=tool((-0.10, 0.25, 0.96), (0, 1, 0)),
          re=(-0.7, 0.8, 0.1), tw=(0.29, 0.0), lp=(0.20, -0.40, 0.88), la=plate(40, 0, -20), le=(0.8, 0.2, -0.5), fl=(0.14, -0.24, 0.04, 6, -8)),
        K(0.76, p=(-0.03, 0.11, -0.10), pr=(-3, 0, -42), sp=(-4, 0, -18), ch=(-6, 0, -25), he=(0, 0, 48), rp=(-0.53, 0.08, 0.84), ra=tool((-0.12, 0.42, 0.90), (0, 1, 0)), lp=(0.18, -0.42, 0.92),
          fl=(0.14, -0.28, 0.08, -6, -8)),
        K(0.90, True, p=(0.01, -0.11, -0.15), pr=(8, 0, 4), sp=(12, 0, 8), ch=(10, 0, 16), ne=(0, 0, -6), he=(-18, 0, -16), rp=(-0.20, -0.50, 0.82), ra=tool((-0.38, 0.86, 0.34), (0, 0.4, 1)),
          re=(-0.9, 0.3, 0.2), lp=(0.50, -0.06, 0.76), la=plate(0, 0, 20), le=(0.6, 0.9, 0.2), fl=(0.16, -0.36, 0, 0, 0), fr=(-0.17, 0.15, 0, 24, -34)),
        K(1.00, p=(0.02, -0.11, -0.155), sp=(13, 0, 10), ch=(11, 0, 19), rp=(-0.14, -0.49, 0.83)),
        K(1.18, p=(0.01, -0.09, -0.14), sp=(11, 0, 8), ch=(9, 0, 15), he=(-16, 0, -14), rp=(-0.18, -0.47, 0.80), ra=tool((-0.42, 0.82, 0.38), (0, 0.4, 1)), fl=(0.16, -0.36, 0, 0, 0)),
        K(1.40, p=(0, -0.02, -0.09), pr=(3, 0, -16), sp=(6, 0, -4), ch=(6, 0, -4), he=(-8, 0, 18), rp=(-0.44, -0.20, 0.72), ra=tool((-0.30, -0.20, 0.92), (0.2, 0.9, 0)), lp=(0.24, -0.38, 0.80),
          fl=(0.14, -0.26, 0.04, 6, -6), fr=(-0.17, 0.16, 0, 8, -48), tw=(0.29, 0.1)),
        K(1.56, rp=(-0.36, -0.16, 0.70), ra=tool((0.06, -0.80, 0.55)), tw=(0.29, 0.8)),
    ], contact=0.9, tremble=[(0.48, 0.78, 0.6)])

    # the whistle: a deep breath, and one long note
    post = dict(rp=(-0.46, -0.20, 0.57), ra=tool((-0.10, -0.12, 1), (0.3, 0.9, 0)), re=(-0.8, 0.6, -0.1), tw=(0.29, 0.0))
    lips = dict(lp=(0.055, -0.285, 0.985), la=plate(150, 0, -60), le=(0.9, -0.1, -0.5))
    move("Poacher_Whistle", 1.8, P_AIM, [
        K(0.22, p=(0, 0.0, -0.07), pr=(2, 0, -8), sp=(6, 0, -4), ch=(6, 0, -4), ne=(4, 0, 4), he=(6, 0, 6), lp=(0.16, -0.32, 0.82), la=plate(80, 0, -40), le=(0.9, 0, -0.5),
          fl=(0.17, -0.14, 0, 0, 6), fr=(-0.17, 0.10, 0, 0, -34), **post),
        K(0.48, p=(0, 0.02, -0.04), sp=(-2, 0, -2), ch=(-6, 0, -2), ne=(3, 0, 2), he=(4, 0, 2), **lips),
        K(0.86, p=(0, 0.045, -0.02), pr=(-2, 0, -6), sp=(-7, 0, 0), ch=(-13, 0, 0), ne=(0, 0, 0), he=(-4, 0, 0), lp=(0.055, -0.250, 1.035), ls=(0, 0, 0.03)),
        K(1.00, True, p=(0, -0.02, -0.075), pr=(3, 0, -4), sp=(6, 0, 0), ch=(4, 0, 0), ne=(2, 0, 0), he=(-13, 0, 0), lp=(0.055, -0.330, 0.995), ls=(0, 0, 0)),
        K(1.40, p=(0, -0.02, -0.08), sp=(9, 0, 0), ch=(9, 0, 0), he=(-15, 0, 0), lp=(0.055, -0.350, 0.960), la=plate(150, 0, -60)),
        K(1.62, lp=(0.02, -0.38, 0.82), la=plate(80, 0, -30), rp=(-0.40, -0.18, 0.64), ra=tool((0.06, -0.60, 0.70)), tw=(0.29, 0.3)),
    ], contact=1.0, tremble=[(1.00, 1.42, 0.8)])

    # a hand at his lips, he listens, and folds himself into the dark
    move("Poacher_Vanish", 1.7, P_AIM, [
        K(0.20, p=(0, 0.0, -0.07), pr=(2, 0, -8), sp=(5, 0, -4), ch=(5, 0, -4), ne=(3, 0, 4), he=(-2, 0, 6), lp=(0.16, -0.34, 0.84), la=plate(80, 0, -40), le=(0.9, 0, -0.5),
          fl=(0.17, -0.14, 0, 0, 6), fr=(-0.17, 0.10, 0, 0, -34), **post),
        K(0.46, p=(0, 0.01, -0.05), sp=(1, 0, 0), ch=(-1, 0, 0), ne=(2, 0, 0), he=(-7, 0, 0), lp=(0.05, -0.300, 0.990), la=plate(165, 0, -30), le=(0.9, -0.1, -0.5)),
        K(0.86, he=(-6, 6, 14), sp=(2, 2, 2), ch=(0, 2, 4), lp=(0.05, -0.300, 0.990), la=plate(165, 0, -30)),
        K(1.08, he=(-5, -5, -14), sp=(3, 0, -2), ch=(2, 0, -4), p=(0, 0.0, -0.06)),
        K(1.40, p=(0, 0.03, -0.20), pr=(14, 0, 0), sp=(24, 0, 0), ch=(22, 0, 0), ne=(12, 0, 0), he=(10, 0, 0), lp=(0.18, -0.38, 0.62), la=plate(40, 0, -40), rp=(-0.40, -0.26, 0.56),
          ra=tool((0.20, -0.80, 0.45))),
        K(1.70, p=(0, 0.03, -0.205), pr=(14, 0, 0), sp=(26, 0, 0), ch=(24, 0, 0), ne=(12, 0, 0), he=(12, 0, 0), lp=(0.18, -0.38, 0.60)),
    ], contact=1.4, back=False)

    # no roar: he reads the ground, follows the track with his head, and there you are
    move("Poacher_Roar", 1.3, P_AIM, [
        K(0.22, p=(0, -0.01, -0.09), pr=(4, 0, -12), sp=(14, 0, 0), ch=(13, 0, 4), ne=(10, 0, 0), he=(16, 0, -16), rp=(-0.44, -0.18, 0.60), ra=tool((-0.02, -0.80, 0.55)), lp=(0.40, -0.26, 0.60),
          la=plate(), le=(0.8, 0.5, 0.0), tw=(0.29, 0.0), fl=(0.17, -0.14, 0, 0, 6), fr=(-0.17, 0.10, 0, 0, -34)),
        K(0.42, p=(0, 0.0, -0.05), sp=(6, 0, 0), ch=(4, 0, 2), ne=(2, 0, 4), he=(-14, 0, 6)),
        K(0.78, p=(0, 0.02, -0.03), pr=(-1, 0, -14), sp=(-2, 0, -4), ch=(-5, 0, -4), ne=(-2, 0, 6), he=(-12, 4, 14), lp=(0.34, -0.34, 0.70)),
        K(1.06, tw=(0.29, 0.7), rp=(-0.36, -0.15, 0.68), ra=tool((0.12, -0.92, 0.36))),
    ], contact=0.42)

    # the butt goes into the snow beside him, and he straightens up under the whole load
    move("Poacher_Rage", 1.5, P_AIM, [
        K(0.18, p=(0, 0.02, -0.04), pr=(0, 0, -10), sp=(-4, 0, -4), ch=(-6, 0, -4), he=(-2, 0, 8), rp=(-0.47, -0.22, 0.80), ra=tool((-0.05, -0.05, 1), (0.3, 0.9, 0)), re=(-0.9, 0.3, -0.2),
          tw=(0.29, 0.0), lp=(0.42, -0.26, 0.72), la=plate(), le=(0.8, 0.5, 0.0), fl=(0.17, -0.14, 0, 0, 6), fr=(-0.17, 0.10, 0, 0, -34)),
        K(0.36, True, p=(-0.01, -0.02, -0.17), pr=(5, 0, -6), sp=(16, 0, -4), ch=(14, 0, -6), ne=(4, 0, 0), he=(-4, 0, 6), rp=(-0.47, -0.27, 0.42), ra=tool((-0.05, -0.05, 1), (0.3, 0.9, 0)),
          lp=(0.46, -0.26, 0.60)),
        K(0.52, p=(-0.01, -0.02, -0.18), sp=(19, 0, -4), ch=(17, 0, -6), he=(4, 0, 6)),
        K(0.92, p=(0, 0.045, -0.01), pr=(-4, 0, 0), sp=(-9, 0, 0), ch=(-13, 0, 0), ne=(-4, 0, 0), he=(-14, 0, 0), rp=(-0.52, -0.20, 0.72), ra=tool((-0.28, -0.20, 0.94), (0.3, 0.9, 0)),
          lp=(0.58, -0.18, 0.78), la=plate(-20, 0, 30)),
        K(1.18, p=(0, 0.045, -0.015), sp=(-9, 0, 0), ch=(-14, 0, 0), he=(-13, 0, 0), rp=(-0.52, -0.20, 0.71), lp=(0.58, -0.18, 0.76), tw=(0.29, 0.0)),
    ], contact=0.36, tremble=[(0.86, 1.20, 1.2)])

    hit("Poacher_Hit", P_AIM, dict(rp=(-0.40, -0.06, 0.76), ra=tool((0.05, -0.90, 0.45))))

    # torn out of the dark: on one knee, holding on to the rifle, and out of breath
    knee = dict(p=(-0.02, 0.05, -0.215), pr=(5, 0, -4), fl=(0.18, -0.17, 0, 0, 6), fr=(-0.18, 0.27, 0.10, 70, -8))
    prop = dict(rp=(-0.45, -0.29, 0.42), ra=tool((0.04, 0.02, 1), (0.3, 0.9, 0)), re=(-0.8, 0.5, 0.1), tw=(0.29, 0.0))
    breath = []
    for i in range(5):
        t = 0.80 + i * 0.46
        breath += [K(t, sp=(20, 3, 0), ch=(20, 3, 2), ne=(8, 0, 0), he=(8, 4, 4), lp=(0.34, -0.30, 0.47)),
                   K(t + 0.23, sp=(14, 3, 0), ch=(11, 3, 2), ne=(6, 0, 0), he=(2, 4, 4), lp=(0.34, -0.30, 0.48))]
    move("Poacher_Stun", 4.0, P_AIM, [
        K(0.14, p=(0, 0.08, -0.08), pr=(-4, 0, -14), sp=(-12, -4, -6), ch=(-15, -5, -8), ne=(4, 0, 4), he=(12, -6, 0), rp=(-0.52, -0.10, 0.74), ra=tool((-0.30, -0.40, 0.86), (0.3, 0.9, 0)),
          tw=(0.29, 0.0), lp=(0.52, -0.12, 0.86), la=plate(-30, 0, 30), le=(0.8, 0.4, 0.2), fr=(-0.17, 0.20, 0.02, 10, -40)),
        K(0.50, True, **knee, sp=(18, 3, 0), ch=(16, 3, 2), ne=(6, 0, 0), he=(6, 4, 4), lp=(0.34, -0.30, 0.47), la=plate(20, 0, -20), le=(0.9, 0.4, 0.1), **prop),
    ] + breath + [
        K(3.20, sp=(9, 0, 0), ch=(7, 0, 0), ne=(2, 0, 0), he=(-12, 0, 6), lp=(0.36, -0.28, 0.50), **knee, **prop),
        K(3.50, p=(-0.01, 0.0, -0.13), pr=(4, 0, -12), sp=(9, 0, -4), ch=(7, 0, -6), ne=(0, 0, 8), he=(-10, 0, 14), fl=(0.16, -0.18, 0, 0, 0), fr=(-0.17, 0.18, 0.05, 20, -30), lp=(0.24, -0.36, 0.64),
          rp=(-0.45, -0.24, 0.52), ra=tool((0.02, -0.20, 0.96), (0.3, 0.9, 0))),
        K(3.78, p=(0, 0.015, -0.085), fr=(-0.17, 0.17, 0, 0, -52), rp=(-0.37, -0.16, 0.64), ra=tool((0.12, -0.80, 0.52)), tw=(0.29, 0.6)),
    ], contact=0.50)

    # he goes down on both knees, puts the rifle away and lays his hand into a footprint. It is his own
    move("Poacher_Death", 2.5, P_AIM, [
        K(0.12, p=(0, 0.08, -0.06), pr=(-3, 0, -16), sp=(-11, -3, -6), ch=(-14, -4, -8), he=(-10, 0, 6), rp=(-0.52, -0.12, 0.74), ra=tool((-0.35, -0.60, 0.65)), tw=(0.29, 0.0),
          lp=(0.52, -0.14, 0.84), la=plate(-20, 0, 20), le=(0.8, 0.5, 0.1)),
        K(0.46, p=(-0.02, 0.03, -0.11), pr=(3, -3, -6), sp=(8, -4, 0), ch=(8, -3, 0), he=(6, -4, 0), fl=(0.17, -0.08, 0, 0, 8), fr=(-0.17, 0.18, 0, 8, -24), rp=(-0.47, -0.28, 0.46),
          ra=tool((-0.06, -0.02, 1), (0.3, 0.9, 0)), lp=(0.44, -0.28, 0.60)),
        K(0.84, True, p=(0, 0.06, -0.205), pr=(3, 0, 0), sp=(10, 0, 0), ch=(9, 0, 0), ne=(4, 0, 0), he=(10, 0, 0), fl=(0.17, 0.27, 0.10, 72, 6), fr=(-0.17, 0.28, 0.10, 72, -8),
          rp=(-0.48, -0.30, 0.40), ra=tool((-0.20, -0.10, 0.96), (0.3, 0.9, 0)), lp=(0.42, -0.34, 0.44)),
        K(1.16, sp=(16, 0, -2), ch=(13, 0, -4), rp=(-0.50, -0.34, 0.22), ra=tool((-0.62, -0.58, 0.52), (0.3, 0.9, 0)), lp=(0.34, -0.38, 0.36), re=(-0.9, 0.2, 0.2)),
        K(1.40, True, p=(0, 0.05, -0.205), sp=(22, 3, 0), ch=(20, 4, 2), ne=(8, 0, 0), he=(6, 0, -10), rp=(-0.50, -0.36, 0.10), ra=tool((-0.70, -0.71, 0.02), (0.6, -0.6, 0.1))),
        K(1.74, pr=(8, 0, 0), sp=(32, 6, 4), ch=(28, 6, 6), ne=(12, 0, 0), he=(4, 0, -12), lp=(0.24, -0.50, 0.10), la=plate(80, 0, -10), le=(0.9, 0.2, 0.3)),
        # one look up, along the track
        K(2.00, sp=(30, 6, 4), ch=(26, 6, 6), ne=(4, 0, 0), he=(-16, 0, -8)),
        K(2.50, p=(0, 0.05, -0.21), pr=(9, 0, 0), sp=(36, 6, 4), ch=(31, 6, 6), ne=(16, 0, 0), he=(20, 4, -10), fl=(0.17, 0.27, 0.10, 72, 6), fr=(-0.17, 0.28, 0.10, 72, -8),
          rp=(-0.50, -0.36, 0.10), ra=tool((-0.70, -0.71, 0.02), (0.6, -0.6, 0.1)), lp=(0.24, -0.50, 0.09), la=plate(80, 0, -10), tw=(0.29, 0.0)),
    ], back=False, ground=True)


# ---------------- The Powderman of Kestrel Quarry: plunger box right, the left hand throws, rolls and blows the horn ----------------
# Broad and heavy, leans back against the barrel on his back. Big gestures: he wants everybody to see what comes.

W_AIM = on(REST, p=(0, 0.01, -0.075), pr=(2, 0, -7), sp=(3, 0, -4), ch=(2, 0, -6), ne=(-2, 0, 6), he=(-9, 0, 11),
           fl=(0.20, -0.14, 0, 0, 10), fr=(-0.20, 0.11, 0, 0, -30),
           rp=(-0.50, -0.15, 0.66), ra=tool((-0.22, -0.90, -0.12)), re=(-0.9, 0.5, 0.0),
           lp=(0.44, -0.30, 0.68), la=plate(20, 0, -20), le=(0.9, 0.5, -0.1))
# belly out, the box hangs from his hand
W_IDLE = on(W_AIM, p=(-0.02, 0, -0.045), pr=(-3, -2, 0), sp=(-3, 1, 0), ch=(1, 1, 0), ne=(0, 0, 0), he=(-4, 0, 0),
            fl=(0.19, -0.05, 0, 0, 20), fr=(-0.19, 0.02, 0, 0, -20),
            rp=(-0.47, -0.04, 0.56), ra=tool((-0.08, -0.20, -0.96), (0, -1, 0)), re=(-0.8, 0.7, 0.0),
            lp=(0.43, -0.10, 0.58), la=plate(0, 0, -10), le=(0.9, 0.6, 0.0))
W_CARRY = on(W_AIM, p=(0, 0, -0.07), pr=(3, 0, 0), sp=(5, 0, 0), ch=(4, 0, 0), ne=(-3, 0, 0), he=(-9, 0, 0),
             rp=(-0.48, -0.16, 0.62), ra=tool((-0.10, -0.92, -0.30)), lp=(0.45, -0.18, 0.62), la=plate(10, 0, -10))
# the barrel burns: everything he has, forward
W_RUN = on(W_CARRY, p=(0, -0.01, -0.075), pr=(11, 0, 0), sp=(13, 0, 0), ch=(9, 0, 0), ne=(-2, 0, 0), he=(-24, 0, 0),
           rp=(-0.49, -0.22, 0.68), ra=tool((-0.15, -0.95, 0.10)), lp=(0.46, -0.20, 0.70), la=plate(50, 0, -10))

# what is to be seen of his things (PowdermanOutfit.cs, PowdermanBoss.cs)
POWDER = {"Powderman_Throw": [("stick", 0.0, 0.35), ("stick", 0.45, 0.80), ("stick", 0.90, 1.25)], "Powderman_Roll": [("keg", 0.20, 0.90)], "Powderman_Clear": [("stick", 0.10, 0.50)],
          "Powderman_Horn": [("horn", 0.0, 3.2)], "Powderman_Death": [("muffs", 1.25, 99.0)]}


def powder_at(name, t):
    out = [k for k, a, b in POWDER.get(name, ()) if a <= t < b]
    if not (name == "Powderman_Death" and t >= 1.25):
        out.append("cups")
    if name != "Powderman_Stun":
        out.append("barrel")
    return out


def powderman():
    def stand(v, w):
        # breathes into the belly, rocks on his heels, and looks up at the wall
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.018 * s, 0.006 * b, 0.007 * b)
        inc(v, "pr", 0, 1.6 * s, 0)
        inc(v, "sp", -2.0 * b, 1.4 * s, 0)
        inc(v, "ch", -2.6 * b, 1.0 * s, 1.5 * s)
        inc(v, "he", 3.0 * b - 3.0 * max(0.0, math.sin(w - 0.7)), 0, 15 * math.sin(w - 0.9))
        inc(v, "rs", 0, 0, 0.012 * b)
        inc(v, "ls", 0, 0, 0.012 * b)
    loop("Powderman_Idle", 4.8, W_IDLE, stand)

    def ready(v, w):
        b, s = math.sin(w), math.sin(w + 0.9)
        inc(v, "p", 0.014 * s, 0, 0.010 * b)
        inc(v, "sp", 1.4 * b, 1.4 * s, 0)
        inc(v, "ch", -3.4 * b, 0, 1.2 * s)
        inc(v, "he", 1.6 * b, 0, -1.2 * s)
        inc(v, "rp", 0.006 * s, 0, 0.014 * b)
        inc(v, "lp", 0.010 * s, 0.006 * b, 0.018 * b)
    loop("Powderman_Aim", 2.2, W_AIM, ready)

    walk("Powderman_Walk", W_CARRY, dict(fa=0.215, fb=-0.305, duty=0.52, lift=0.080, drop=0.080, bob=0.019, low=0.07, strike=-10.0, off=38.0,
                                         sway=0.045, roll=8.0, hips=9.0, chest=11.0, wide=0.170, toes=13, swing=dict(rp=0.05, lp=0.09)))
    walk("Powderman_Run", W_RUN, dict(fa=0.245, fb=-0.355, duty=0.243, lift=0.115, drop=0.095, bob=0.026, low=0.13, strike=-8.0, off=48.0,
                                      sway=0.022, roll=7.0, hips=11.0, chest=13.0, wide=0.150, toes=9, swing=dict(rp=0.07, lp=0.15)), frames=36)

    # three sticks, one after the other, over the shoulder: every throw turns the whole man
    throws = []
    for i, side in enumerate((8, -4, 2)):
        t = i * 0.45
        throws += [
            K(t + 0.17, p=(0.03, 0.06, -0.06), pr=(-3, 2, 8), sp=(-8, 3, 12), ch=(-10, 3, 18), ne=(4, 0, -8), he=(4, 0, -16), lp=(0.50, 0.05, 1.12), la=plate(-60, 0, 10), le=(0.9, 0.4, -0.3),
              ls=(0, 0.02, 0.04), rp=(-0.50, -0.26, 0.74), ra=tool((-0.10, -1, 0.10)), fl=(0.20, -0.18, 0.05, 4, 8)),
            K(t + 0.35, True, p=(0, -0.05, -0.11), pr=(6, 0, -8), sp=(13, -2, -8), ch=(12, -2, -18 + side), ne=(-2, 0, 6), he=(-18, 0, 18), lp=(0.24, -0.50, 0.96), la=plate(70, 0, 0), le=(0.9, 0.1, 0.0),
              ls=(0, -0.04, 0), rp=(-0.52, -0.06, 0.68), ra=tool((-0.35, -0.85, -0.10)), fl=(0.20, -0.24, 0, 0, 6)),
        ]
    move("Powderman_Throw", 1.9, W_AIM, throws + [
        K(1.38, sp=(15, -2, -8), ch=(14, -2, -20), lp=(0.18, -0.46, 0.78), la=plate(80, 0, 0), fl=(0.20, -0.24, 0, 0, 6)),
        K(1.64, p=(0, 0, -0.085), sp=(6, 0, -5), ch=(5, 0, -8), he=(-11, 0, 12), lp=(0.36, -0.36, 0.68), fl=(0.20, -0.18, 0.03, 6, 9)),
    ], contact=0.35)

    # the keg: hauled from behind him, swung back low, and let go along the ground
    move("Powderman_Roll", 1.6, W_AIM, [
        K(0.20, p=(0.03, 0.03, -0.14), pr=(5, 4, 8), sp=(12, 6, 12), ch=(10, 6, 14), he=(-6, 0, -16), lp=(0.53, 0.02, 0.56), la=plate(0, 0, 0), le=(0.9, 0.4, 0.1), rp=(-0.52, -0.22, 0.74), ra=tool((-0.4, -0.9, 0.1))),
        K(0.56, p=(0.03, 0.08, -0.11), pr=(6, 4, 16), sp=(13, 6, 14), ch=(12, 6, 20), ne=(0, 0, -10), he=(-16, 0, -26), lp=(0.56, 0.20, 0.66), la=plate(-42, 0, 6), rp=(-0.50, -0.30, 0.82),
          ra=tool((-0.2, -0.95, 0.2)), fl=(0.20, -0.20, 0.05, 4, 8)),
        K(0.70, p=(0.02, 0.05, -0.13), lp=(0.55, 0.16, 0.62), la=plate(-32, 0, 6)),
        K(0.90, True, p=(0.03, -0.10, -0.23), pr=(12, 2, -6), sp=(24, 3, -4), ch=(20, 3, -10), ne=(-4, 0, 4), he=(-34, 0, 12), lp=(0.48, -0.46, 0.52), la=plate(18, 0, 0), le=(0.9, 0.3, 0.2),
          fl=(0.21, -0.32, 0, 0, 8), fr=(-0.20, 0.16, 0, 24, -24), rp=(-0.56, 0.06, 0.66), ra=tool((-0.7, -0.6, -0.05)), ls=(0, -0.03, 0)),
        K(1.02, sp=(26, 3, -4), ch=(22, 3, -14), lp=(0.36, -0.56, 0.66), la=plate(60, 0, 0), fl=(0.21, -0.32, 0, 0, 8)),
        K(1.32, p=(0, -0.01, -0.12), pr=(4, 0, -7), sp=(9, 0, -4), ch=(8, 0, -8), he=(-14, 0, 12), lp=(0.44, -0.36, 0.72), la=plate(30, 0, -20), rp=(-0.52, -0.10, 0.66), fl=(0.20, -0.20, 0.03, 6, 10), fr=(-0.20, 0.12, 0, 4, -30)),
    ], contact=0.9)

    # points down the line, holds the box high, and rams it into the rock: the first charge goes
    move("Powderman_Drill", 1.7, W_AIM, [
        K(0.22, p=(0, 0.02, -0.09), sp=(0, 0, 6), ch=(-2, 0, 14), he=(-8, 0, -12), lp=(0.38, -0.44, 0.96), la=plate(88, 0, 0), le=(0.9, 0.2, -0.2), rp=(-0.48, -0.12, 0.80), ra=tool((-0.10, -0.40, -0.90), (0, -1, 0))),
        K(0.62, p=(0, 0.05, -0.03), pr=(-3, 0, -4), sp=(-7, 0, 4), ch=(-9, 0, 8), he=(4, 0, -4), lp=(0.40, -0.44, 1.00), la=plate(92, 0, 0), rp=(-0.42, -0.24, 1.10), ra=tool((0.0, -0.18, -0.98), (0, -1, 0)), rs=(0, 0, 0.05)),
        K(0.84, p=(0, 0.06, -0.02), sp=(-8, 0, 4), ch=(-10, 0, 8), lp=(0.41, -0.42, 1.01), la=plate(92, 0, 0), rp=(-0.41, -0.24, 1.13), ra=tool((0.0, -0.18, -0.98), (0, -1, 0))),
        K(1.00, True, p=(-0.02, -0.06, -0.21), pr=(9, -2, 0), sp=(20, -4, 4), ch=(17, -4, 8), ne=(-3, 0, -4), he=(-32, 0, -6), rp=(-0.36, -0.42, 0.46), ra=tool((0.0, -0.05, -1), (0, -1, 0)), re=(-0.9, 0.4, 0.4), rs=(0, 0, 0),
          lp=(0.50, -0.20, 0.84), la=plate(40, 0, -20), fl=(0.22, -0.22, 0, 0, 12)),
        K(1.08, p=(-0.02, -0.06, -0.225), sp=(22, -4, 4), ch=(19, -4, 8), rp=(-0.36, -0.42, 0.455)),
        K(1.32, p=(-0.02, -0.05, -0.19), sp=(18, -3, 2), ch=(15, -3, 4), he=(-28, 0, -2), rp=(-0.36, -0.42, 0.47), ra=tool((0.0, -0.05, -1), (0, -1, 0)), fl=(0.22, -0.22, 0, 0, 12)),
        K(1.54, p=(0, 0, -0.10), pr=(3, 0, -6), sp=(6, 0, -3), ch=(5, 0, -5), he=(-11, 0, 10), rp=(-0.48, -0.22, 0.66), ra=tool((-0.18, -0.80, -0.50)), fl=(0.20, -0.17, 0.02, 4, 10)),
    ], contact=1.0, tremble=[(1.0, 1.22, 1.3)])

    # the box in both hands, over the head, and down
    move("Powderman_Slam", 1.5, W_AIM, [
        K(0.12, p=(0, 0.0, -0.14), pr=(5, 0, 0), sp=(14, 0, 0), ch=(12, 0, 0), he=(-16, 0, 4), rp=(-0.40, -0.34, 0.66), lp=(0.36, -0.36, 0.66), la=plate(40, 0, -30)),
        K(0.40, p=(0, 0.07, -0.01), pr=(-7, 0, 0), sp=(-12, 0, 0), ch=(-12, 0, 0), ne=(0, 0, 0), he=(6, 0, 0), rp=(-0.30, -0.10, 1.27), ra=tool((0.10, 0.10, 1), (0, 1, 0)), re=(-0.9, -0.3, 0.1), rs=(0, 0, 0.08),
          lp=(0.32, -0.10, 1.25), la=plate(-170, 0, 0), le=(0.9, -0.3, 0.1), ls=(0, 0, 0.08), fl=(0.20, -0.18, 0.07, 6, 10)),
        K(0.62, p=(0, 0.09, 0.0), pr=(-9, 0, 0), sp=(-16, 0, 0), ch=(-15, 0, 0), he=(10, 0, 0), rp=(-0.30, -0.02, 1.28), ra=tool((0.10, 0.42, 0.90), (0, 1, 0)), lp=(0.32, -0.03, 1.26), fl=(0.20, -0.23, 0.10, -4, 10)),
        K(0.72, p=(0, 0.0, -0.05), sp=(4, 0, 0), ch=(4, 0, 0), rp=(-0.26, -0.46, 1.10), ra=tool((0.05, -0.60, 0.80), (0, 1, 0.5)), lp=(0.28, -0.44, 1.06), la=plate(130, 0, 0)),
        K(0.80, True, p=(0, -0.10, -0.22), pr=(13, 0, 0), sp=(26, 0, 0), ch=(22, 0, 0), he=(-34, 0, 0), rp=(-0.25, -0.56, 0.47), ra=tool((0.05, -0.30, -0.95), (0, -1, 0.3)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0),
          lp=(0.28, -0.54, 0.52), la=plate(30, 0, 0), le=(0.9, 0.3, 0.4), ls=(0, 0, 0), fl=(0.22, -0.33, 0, 0, 10), fr=(-0.21, 0.15, 0, 22, -26)),
        K(0.87, p=(0, -0.10, -0.24), sp=(29, 0, 0), ch=(24, 0, 0), he=(-30, 0, 0)),
        K(1.10, p=(0, -0.08, -0.21), sp=(24, 0, 0), ch=(20, 0, 0), he=(-32, 0, 0), rp=(-0.25, -0.55, 0.48), ra=tool((0.05, -0.30, -0.95), (0, -1, 0.3)), lp=(0.32, -0.48, 0.56), fl=(0.22, -0.33, 0, 0, 10)),
        K(1.32, p=(0, 0.0, -0.12), pr=(4, 0, -5), sp=(8, 0, -3), ch=(6, 0, -5), he=(-14, 0, 8), rp=(-0.46, -0.28, 0.64), ra=tool((-0.18, -0.85, -0.40)), lp=(0.44, -0.34, 0.66), la=plate(20, 0, -20), fl=(0.20, -0.20, 0.03, 6, 10), fr=(-0.20, 0.12, 0, 4, -30)),
    ], contact=0.8, tremble=[(0.80, 1.02, 1.7)])

    # a bundle over the rock, thrown high
    move("Powderman_Clear", 1.5, W_AIM, [
        K(0.14, p=(0.02, 0.02, -0.12), pr=(3, 0, 6), sp=(6, 3, 8), ch=(5, 3, 12), he=(-10, 0, -8), lp=(0.50, -0.06, 0.62), la=plate(-10, 0, 0)),
        K(0.34, p=(0.04, 0.09, -0.05), pr=(-6, 3, 12), sp=(-12, 4, 16), ch=(-14, 4, 22), ne=(6, 0, -10), he=(-2, 0, -24), lp=(0.52, 0.12, 1.06), la=plate(-80, 0, 10), le=(0.9, 0.3, -0.4), ls=(0, 0.03, 0.05),
          rp=(-0.46, -0.34, 0.86), ra=tool((0.0, -1, 0.25)), fl=(0.20, -0.22, 0.10, 0, 8)),
        K(0.50, True, p=(0, -0.05, -0.08), pr=(4, 0, -8), sp=(8, -2, -10), ch=(6, -2, -22), ne=(0, 0, 8), he=(-22, 0, 22), lp=(0.24, -0.40, 1.24), la=plate(125, 0, 0), le=(0.9, -0.1, 0.0), ls=(0, -0.05, 0.06),
          rp=(-0.54, -0.02, 0.70), ra=tool((-0.45, -0.80, -0.05)), fl=(0.20, -0.28, 0, 0, 6), fr=(-0.20, 0.13, 0, 16, -28)),
        K(0.68, sp=(12, -2, -10), ch=(10, -2, -26), lp=(0.12, -0.46, 0.92), la=plate(90, 0, 0), fl=(0.20, -0.28, 0, 0, 6)),
        # a hand over the eyes: did it land well?
        K(1.02, p=(0, 0.02, -0.07), pr=(0, 0, -7), sp=(-2, 0, -6), ch=(-3, 0, -10), he=(-14, 0, 12), lp=(0.30, -0.26, 0.98), la=plate(120, 0, -60), le=(1, 0.1, 0.2), ls=(0, 0, 0.02), fl=(0.20, -0.20, 0, 0, 8), fr=(-0.20, 0.11, 0, 0, -30)),
        K(1.22, lp=(0.32, -0.27, 0.96)),
    ], contact=0.5)

    # the horn, three times, the box higher with every call; then he throws the horn aside and rams the box down
    blow = dict(lp=(0.10, -0.34, 1.055), la=tool((0.30, -0.93, 0.20)), le=(0.9, 0.0, -0.5))
    call = []
    for i in range(3):
        t, up = 0.45 + i * 0.95, i * 0.10
        call += [K(t, p=(0, 0.01, -0.09), sp=(2, 0, -8), ch=(2, 0, -22), ne=(0, 0, 10), he=(-3, 0, 18), rp=(-0.50, -0.14, 0.88 + up), ra=tool((-0.15, -0.20, 1), (0, 1, 0)), **blow),
                 K(t + 0.16, p=(0, 0.03, -0.045), pr=(-3, 0, -6), sp=(-8, 0, -8), ch=(-9, 0, -22), he=(-9, 0, 18), rp=(-0.51, -0.10, 0.95 + up), ra=tool((-0.15, -0.05, 1), (0, 1, 0)), re=(-0.9, 0.2, -0.3), rs=(0, 0, 0.03 + 0.02 * i), **blow),
                 K(t + 0.62, p=(0, 0.03, -0.05), sp=(-7, 0, -8), ch=(-8, 0, -22), he=(-8, 0, 18), rp=(-0.51, -0.10, 0.94 + up), **blow)]
    move("Powderman_Horn", 5.0, W_AIM, call + [
        K(3.20, p=(0, 0.02, -0.08), sp=(-2, 0, -4), ch=(-2, 0, -4), ne=(0, 0, 0), he=(-6, 0, 4), lp=(0.46, -0.26, 0.94), la=tool((0.8, -0.5, 0.3)), rp=(-0.46, -0.10, 1.16)),
        K(3.52, p=(0, 0.08, 0.0), pr=(-8, 0, 0), sp=(-15, 0, 0), ch=(-14, 0, 0), he=(4, 0, 0), rp=(-0.36, -0.04, 1.28), ra=tool((0.06, 0.25, 0.97), (0, 1, 0)), re=(-0.9, -0.3, 0.1), rs=(0, 0, 0.08),
          lp=(0.36, -0.04, 1.26), la=plate(-170, 0, 0), le=(0.9, -0.3, 0.1), ls=(0, 0, 0.08), fl=(0.20, -0.18, 0.08, 4, 10)),
        K(3.84, p=(0, 0.09, 0.005), pr=(-9, 0, 0), sp=(-17, 0, 0), ch=(-16, 0, 0), he=(8, 0, 0), rp=(-0.35, 0.0, 1.29), lp=(0.35, 0.0, 1.27), fl=(0.20, -0.22, 0.10, -2, 10)),
        K(4.00, True, p=(0, -0.09, -0.25), pr=(12, 0, 0), sp=(26, 0, 0), ch=(22, 0, 0), he=(-20, 0, 0), rp=(-0.24, -0.54, 0.46), ra=tool((0.02, -0.10, -1), (0, -1, 0)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0),
          lp=(0.27, -0.52, 0.50), la=plate(30, 0, 0), le=(0.9, 0.3, 0.4), ls=(0, 0, 0), fl=(0.23, -0.31, 0, 0, 12), fr=(-0.22, 0.15, 0, 22, -28)),
        K(4.12, p=(0, -0.09, -0.265), sp=(29, 0, 0), ch=(25, 0, 0), he=(-10, 0, 0)),
        K(4.50, p=(0, -0.08, -0.24), sp=(25, 0, 0), ch=(21, 0, 0), he=(-26, 0, 0), rp=(-0.24, -0.54, 0.465), ra=tool((0.02, -0.10, -1), (0, -1, 0)), lp=(0.30, -0.48, 0.54), fl=(0.23, -0.31, 0, 0, 12), fr=(-0.22, 0.15, 0, 22, -28)),
        K(4.78, p=(0, 0, -0.12), pr=(4, 0, -5), sp=(8, 0, -3), ch=(6, 0, -5), he=(-14, 0, 8), rp=(-0.46, -0.28, 0.64), ra=tool((-0.18, -0.85, -0.40)), lp=(0.44, -0.34, 0.66), fl=(0.20, -0.20, 0.03, 6, 10), fr=(-0.20, 0.12, 0, 4, -30)),
    ], contact=4.0, tremble=[(0.61, 1.07, 0.7), (1.56, 2.02, 0.8), (2.51, 2.97, 1.0), (3.55, 3.88, 0.9), (4.0, 4.4, 1.8)])

    # reaches over his shoulder with the burning match, and starts to run
    move("Powderman_Fuse", 1.2, W_AIM, [
        K(0.16, p=(0, 0, -0.10), sp=(6, 0, 4), ch=(6, 0, 8), he=(-4, 0, -4), lp=(0.36, -0.36, 0.76), la=plate(60, 0, -30)),
        K(0.42, p=(0.02, 0.0, -0.09), pr=(3, 0, 10), sp=(6, 4, 14), ch=(4, 4, 20), ne=(6, 0, 14), he=(6, 0, 26), lp=(0.38, 0.12, 1.22), la=plate(-150, 0, 0), le=(0.9, -0.2, 0.5), ls=(0, 0.04, 0.07), rp=(-0.48, -0.28, 0.72)),
        K(0.70, True, p=(0.02, 0.02, -0.12), sp=(12, 4, 16), ch=(8, 4, 22), he=(4, 0, 30), lp=(0.32, 0.18, 1.20), la=plate(-140, 0, 0)),
        K(0.86, sp=(12, 4, 14), ch=(8, 4, 18), lp=(0.33, 0.16, 1.22), la=plate(-145, 0, 0), ls=(0, 0.04, 0.07)),
        K(1.04, p=(0, -0.02, -0.12), pr=(8, 0, 0), sp=(12, 0, 0), ch=(9, 0, 0), ne=(0, 0, 2), he=(-22, 0, 4), lp=(0.47, -0.22, 0.80), la=plate(50, 0, -10), le=(0.9, 0.5, -0.1), ls=(0, 0, 0), rp=(-0.49, -0.22, 0.68)),
    ], contact=0.7)

    # stands wide, bends his back to the blast and holds on to the ear cups. Then it pushes him a step
    move("Powderman_Brace", 2.0, W_AIM, [
        K(0.18, p=(0, 0.02, -0.17), pr=(8, 0, 0), sp=(18, 0, 0), ch=(16, 0, 0), ne=(10, 0, 0), he=(12, 0, 0), fl=(0.25, -0.13, 0, 0, 22), fr=(-0.25, 0.08, 0, 0, -26),
          lp=(0.31, -0.24, 0.93), la=plate(170, 0, -30), le=(1, -0.1, 0.1), ls=(0, 0, 0.04), rp=(-0.40, -0.38, 0.46), ra=tool((0.0, -0.04, -1), (0, -1, 0)), re=(-0.9, 0.2, 0.3)),
        K(0.60, p=(0, 0.03, -0.20), sp=(23, 0, 0), ch=(20, 0, 0), he=(15, 0, 0), lp=(0.31, -0.27, 0.87)),
        K(1.02, p=(0, 0.03, -0.21), sp=(25, 0, 0), ch=(21, 0, 0), he=(16, 0, 0), lp=(0.31, -0.28, 0.86), la=plate(170, 0, -30), rp=(-0.40, -0.38, 0.455), fl=(0.25, -0.13, 0, 0, 22)),
        K(1.10, True, p=(0, 0.0, -0.17), pr=(10, 0, 0), sp=(22, 0, 0), ch=(18, 0, 0), he=(0, 0, 0)),
        K(1.24, p=(0, -0.12, -0.16), pr=(16, 0, 0), sp=(26, 0, 0), ch=(20, 0, 0), ne=(0, 0, 0), he=(-26, 0, 0), lp=(0.54, -0.30, 0.82), la=plate(60, 0, -30), le=(0.9, 0.3, 0), ls=(0, 0, 0), rp=(-0.52, -0.40, 0.64), ra=tool((-0.35, -0.80, -0.35)),
          fl=(0.22, -0.36, 0, 0, 14), fr=(-0.23, 0.10, 0, 30, -26)),
        K(1.56, p=(0, -0.06, -0.15), pr=(8, 0, -4), sp=(16, 0, 0), ch=(12, 0, -2), he=(-22, 0, 4), lp=(0.48, -0.30, 0.70), rp=(-0.50, -0.26, 0.62), fl=(0.21, -0.30, 0, 0, 12), fr=(-0.20, 0.10, 0.04, 16, -28)),
        K(1.80, p=(0, 0, -0.09), pr=(3, 0, -6), sp=(6, 0, -3), ch=(5, 0, -5), he=(-11, 0, 9), fl=(0.20, -0.18, 0.03, 6, 10), fr=(-0.20, 0.11, 0, 0, -30)),
    ], contact=1.1, tremble=[(0.3, 1.06, 0.9), (1.10, 1.4, 1.8)])

    roar("Powderman_Roar", 1.3, W_AIM,
         low=dict(lp=(0.40, -0.34, 0.60), la=plate(30, 0, -20), rp=(-0.42, -0.32, 0.62), ra=tool((-0.10, -0.80, -0.50))),
         wide=dict(lp=(0.64, -0.12, 1.02), la=plate(-120, 0, 40), le=(0.9, 0.2, -0.3), rp=(-0.60, -0.12, 1.06), ra=tool((-0.35, -0.05, 0.94), (0, 1, 0)), re=(-0.9, 0.2, -0.3)))
    # 65 and 30 %: the box into the ground, and he rears up with his fist on his chest
    move("Powderman_Rage", 1.5, W_AIM, [
        K(0.18, p=(0, 0.05, -0.02), pr=(-4, 0, 0), sp=(-8, 0, -4), ch=(-10, 0, -8), he=(6, 0, 6), rp=(-0.44, -0.08, 1.20), ra=tool((-0.05, 0.10, 1), (0, 1, 0)), re=(-0.9, -0.1, 0), rs=(0, 0, 0.06), lp=(0.50, -0.24, 0.80)),
        K(0.36, True, p=(-0.03, -0.05, -0.22), pr=(8, -3, 0), sp=(22, -5, 0), ch=(18, -5, 4), he=(-18, 0, 0), rp=(-0.36, -0.44, 0.46), ra=tool((0.0, -0.10, -1), (0, -1, 0)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.52, -0.18, 0.80),
          fl=(0.22, -0.20, 0, 0, 12)),
        K(0.50, p=(-0.03, -0.05, -0.225), sp=(23, -5, 0), ch=(19, -5, 4), rp=(-0.36, -0.44, 0.46), ra=tool((0.0, -0.10, -1), (0, -1, 0))),
        K(0.80, p=(0, 0.05, -0.01), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-17, 0, 0), he=(-14, 0, 0), rp=(-0.60, -0.14, 0.92), ra=tool((-0.70, -0.55, 0.30)), lp=(0.60, -0.16, 0.98), la=plate(-120, 0, 40), le=(0.9, 0.2, -0.3)),
        K(1.16, p=(0, 0.05, -0.015), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-17, 0, 0), rp=(-0.60, -0.13, 0.90), lp=(0.60, -0.15, 0.96), la=plate(-120, 0, 40), fl=(0.21, -0.16, 0, 0, 11)),
    ], contact=0.36, tremble=[(0.72, 1.22, 1.5)])

    hit("Powderman_Hit", W_AIM, dict(rp=(-0.58, -0.10, 0.80), ra=tool((-0.60, -0.70, 0.20)), lp=(0.56, -0.16, 0.82), la=plate(0, 0, 30)))

    # his own barrel: thrown on his knees, both hands down, and his ears ring
    down = dict(fl=(0.21, 0.20, 0.06, 66, 8), fr=(-0.21, 0.25, 0.06, 70, -10))
    prop = dict(rp=(-0.42, -0.42, 0.45), ra=tool((-0.02, 0.0, -1), (0, -1, 0)), re=(-0.9, 0.2, 0.3))
    shake = []
    for i in range(4):
        t = 0.85 + i * 0.56
        shake += [K(t, p=(0.01, 0.05, -0.22), sp=(25, 3, 0), ch=(22, 3, 0), ne=(10, 0, 0), he=(12, 0, 16 if i % 2 else -16), lp=(0.36, -0.30, 0.86) if i < 2 else (0.40, -0.40, 0.52)),
                  K(t + 0.28, sp=(18, 2, 0), ch=(13, 2, 0), ne=(6, 0, 0), he=(6, 0, 0))]
    move("Powderman_Stun", 4.0, W_AIM, [
        K(0.12, p=(0, -0.10, -0.03), pr=(10, 0, 0), sp=(-10, 0, 0), ch=(-14, 0, 0), ne=(6, 0, 0), he=(16, 0, 0), rp=(-0.60, -0.16, 0.92), ra=tool((-0.7, -0.4, 0.5)), lp=(0.60, -0.14, 0.94), la=plate(-60, 0, 40), fr=(-0.20, 0.16, 0.05, 30, -24)),
        K(0.50, True, p=(0, 0.02, -0.225), pr=(8, 0, 0), sp=(30, 3, 0), ch=(26, 3, 0), ne=(8, 0, 0), he=(4, 0, 0), lp=(0.38, -0.48, 0.36), la=plate(30, 0, 0), le=(0.9, 0.3, 0.3), **down, **prop),
        # the left hand goes up to the ringing ear
        K(0.80, lp=(0.36, -0.30, 0.86), la=plate(165, 0, -30), le=(1, 0.0, 0.0)),
    ] + shake + [
        K(1.80, lp=(0.36, -0.30, 0.84), la=plate(165, 0, -30), le=(1, 0.0, 0.0)),
        K(2.10, la=plate(30, 0, -10), le=(0.9, 0.3, 0.2)),
        K(3.24, sp=(12, 0, 0), ch=(10, 0, 0), ne=(2, 0, 0), he=(-16, 0, 4), lp=(0.40, -0.40, 0.52), la=plate(30, 0, -10), **down, **prop),
        K(3.56, p=(0, 0.02, -0.14), pr=(5, 0, -5), sp=(12, 0, -3), ch=(9, 0, -5), ne=(0, 0, 4), he=(-15, 0, 8), fl=(0.20, -0.16, 0, 0, 10), fr=(-0.20, 0.18, 0.05, 22, -28), rp=(-0.46, -0.32, 0.54), ra=tool((-0.10, -0.50, -0.85))),
        K(3.80, p=(0, 0.01, -0.09), fr=(-0.20, 0.13, 0, 4, -30), rp=(-0.49, -0.20, 0.63)),
    ], contact=0.5)

    # he sits down like a man after his shift, the box beside him, takes off the ear cups, and hears the falcons
    sit = dict(fl=(0.20, -0.40, 0, 0, 14), fr=(-0.21, -0.37, 0, 0, -16))
    rest = dict(rp=(-0.52, -0.12, 0.44), ra=tool((-0.02, 0.0, -1), (0, -1, 0)), re=(-0.9, 0.3, 0.3))
    move("Powderman_Death", 2.5, W_AIM, [
        K(0.12, p=(0, 0.07, -0.06), pr=(-4, 0, -6), sp=(-11, -3, -4), ch=(-14, -3, -6), he=(-6, 0, 4), rp=(-0.56, -0.14, 0.78), ra=tool((-0.5, -0.7, 0.1)), lp=(0.56, -0.18, 0.80), la=plate(0, 0, 20)),
        K(0.42, p=(0, 0.06, -0.12), pr=(3, 0, -2), sp=(10, 0, 0), ch=(9, 0, 0), ne=(2, 0, 0), he=(6, 0, 0), fl=(0.20, -0.20, 0.03, 0, 12), fr=(-0.21, -0.02, 0, 0, -20), rp=(-0.52, -0.16, 0.56), ra=tool((-0.05, -0.10, -1), (0, -1, 0)), lp=(0.46, -0.22, 0.60)),
        K(0.86, True, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(10, 0, 0), ch=(9, 0, 0), ne=(6, 0, 0), he=(12, 0, 0), lp=(0.44, -0.18, 0.40), la=plate(20, 0, 0), le=(0.9, 0.4, 0.2), **sit, **rest),
        K(0.94, p=(0, 0.14, -0.43), sp=(16, 0, 0), ch=(13, 0, 0), he=(16, 0, 0)),
        K(1.22, sp=(12, 0, 0), ch=(9, 0, 4), ne=(4, 0, 0), he=(10, 0, 0), lp=(0.30, -0.02, 0.78), la=plate(-170, 0, 0), le=(1, 0.0, 0.0), ls=(0, 0, 0.05), **rest),
        K(1.40, lp=(0.36, -0.12, 0.84), la=plate(60, 0, -20), ls=(0, 0, 0.05), le=(1, 0.0, 0.0)),
        K(1.72, sp=(13, 0, 0), ch=(10, 0, 0), ne=(6, 0, 0), he=(16, 0, -10), lp=(0.22, -0.36, 0.56), la=plate(30, 0, -20), ls=(0, 0, 0), le=(0.9, 0.3, 0.2)),
        # and up, where they circle
        K(2.20, sp=(4, 0, 0), ch=(0, 0, 4), ne=(-10, 0, 6), he=(-26, 0, 12)),
        K(2.50, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(3, 0, 0), ch=(-1, 0, 4), ne=(-10, 0, 6), he=(-28, 0, 14), lp=(0.22, -0.36, 0.55), la=plate(30, 0, -20), le=(0.9, 0.3, 0.2), **sit, **rest),
    ], back=False, ground=True)


# ---------------- The Bullnuss of Old Tungelheim: the iron nut on its chain right, the left hand grabs ----------------
# As broad as his door. The nut is as big as a man: it drags behind him, and every move starts with getting it going.

B_AIM = on(REST, p=(0, 0.01, -0.085), pr=(4, 0, -10), sp=(7, 0, -5), ch=(6, 0, -7), ne=(-2, 0, 8), he=(-10, 0, 14),
           fl=(0.22, -0.16, 0, 0, 12), fr=(-0.22, 0.12, 0, 0, -32),
           rp=(-0.56, 0.02, 0.64), ra=tool((-0.20, 0.80, -0.56)), re=(-0.9, 0.3, 0.1),
           lp=(0.46, -0.34, 0.76), la=plate(50, 0, -30), le=(0.9, 0.4, -0.2))
# leans on the nut like on the post of his door
B_IDLE = on(B_AIM, p=(-0.035, 0, -0.05), pr=(0, -3, 0), sp=(3, -1, 0), ch=(2, -1, 2), ne=(0, 0, 0), he=(-6, 0, 0),
            fl=(0.21, -0.03, 0, 0, 22), fr=(-0.19, 0.04, 0, 0, -20),
            rp=(-0.56, -0.20, 1.005), ra=tool((0.0, -0.02, -1), (0, -1, 0)), re=(-0.9, 0.3, -0.4), rs=(0, 0, 0.03),
            lp=(0.46, -0.06, 0.60), la=plate(0, 0, -20), le=(0.9, 0.6, 0.0))
B_CARRY = on(B_AIM, p=(0, 0, -0.08), pr=(5, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), ne=(-3, 0, 0), he=(-12, 0, 0),
             rp=(-0.56, 0.06, 0.635), ra=tool((-0.10, 0.84, -0.53)), lp=(0.47, -0.16, 0.62), la=plate(12, 0, -12), le=(0.9, 0.5, 0.0))
# head down, the horns first, the nut flies behind him
B_RUN = on(B_CARRY, p=(0, -0.03, -0.115), pr=(16, 0, 0), sp=(21, 0, 0), ch=(14, 0, 0), ne=(6, 0, 0), he=(-16, 0, 0),
           rp=(-0.54, 0.10, 0.66), ra=tool((-0.10, 0.92, -0.42)), lp=(0.46, -0.26, 0.66), la=plate(60, 0, -20))

# what is to be seen of his things (BullnussOutfit.cs, BullnussBoss.cs)
B_OUT = {"Bullnuss_Throw": (0.80, 9.0), "Bullnuss_Catch": (0.0, 1.45), "Bullnuss_Spin": (1.25, 5.25)}
B_SHUT = {"Bullnuss_Shell": (0.18, 5.62)}
B_LOST = {"Bullnuss_Burst": (1.00, 1.55)}
HELMET_OFF = 1.45


def bull_at(name, t):
    a, b = B_OUT.get(name, (9.0, 9.0))
    out = [] if a <= t < b else ["gun"]
    out.append("held" if name == "Bullnuss_Death" and t >= HELMET_OFF else "helmet")
    a, b = B_SHUT.get(name, (99.0, 99.0))
    shut = "shut" if a <= t < b else "shell"
    left, right = B_LOST.get(name, (99.0, 99.0))
    return out + [shut + "L"] * (t < left) + [shut + "R"] * (t < right)


def bullnuss():
    def stand(v, w):
        # a doorman at the end of a very long shift: weight on the nut, a look to the left, a look to the right
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.012 * s, 0, 0.007 * b)
        inc(v, "pr", 0, 1.4 * s, 0)
        inc(v, "sp", 1.6 * b, 1.2 * s, 0)
        inc(v, "ch", -3.0 * b, 0.8 * s, 1.5 * s)
        inc(v, "he", 1.6 * b, 0, 18 * math.sin(w - 0.9) + 4 * math.sin(2 * w))
        inc(v, "lp", 0.006 * s, 0, 0.012 * b)
        inc(v, "ls", 0, 0, 0.014 * b)
    loop("Bullnuss_Idle", 5.0, B_IDLE, stand)

    def ready(v, w):
        # snorts: the horns go down with every breath
        b, s = math.sin(w), math.sin(w + 0.9)
        inc(v, "p", 0.016 * s, 0, 0.012 * b)
        inc(v, "sp", 1.8 * b, 1.6 * s, 0)
        inc(v, "ch", -4.4 * b, 0, 1.4 * s)
        inc(v, "he", 3.4 * b, 0, -1.4 * s)
        inc(v, "rp", 0.004 * s, 0, 0.006 * b)
        inc(v, "lp", 0.012 * s, 0.008 * b, 0.020 * b)
        inc(v, "ls", 0, 0, 0.012 * b)
    loop("Bullnuss_Aim", 2.0, B_AIM, ready)

    walk("Bullnuss_Walk", B_CARRY, dict(fa=0.215, fb=-0.305, duty=0.52, lift=0.080, drop=0.080, bob=0.021, low=0.07, strike=-9.0, off=36.0,
                                        sway=0.055, roll=9.5, hips=9.0, chest=11.0, wide=0.185, toes=15, swing=dict(rp=0.02, lp=0.10)))
    walk("Bullnuss_Run", B_RUN, dict(fa=0.245, fb=-0.355, duty=0.243, lift=0.115, drop=0.095, bob=0.030, low=0.13, strike=-8.0, off=48.0,
                                     sway=0.024, roll=8.0, hips=11.0, chest=12.0, wide=0.165, toes=9, swing=dict(rp=0.02, lp=0.15)), frames=36)

    # a bull before the red cloth: the right foot tears up the floor twice, the horns come down
    move("Bullnuss_Warn", 0.9, B_AIM, [
        K(0.14, p=(0, 0.05, -0.08), sp=(-2, 0, -4), ch=(-4, 0, -6), ne=(4, 0, 4), he=(-14, 0, 8), fr=(-0.22, -0.04, 0.12, -10, -18), lp=(0.54, -0.22, 0.84), la=plate(20, 0, -40)),
        K(0.24, True, fr=(-0.22, -0.10, 0, 0, -16)),
        K(0.38, p=(0, 0.03, -0.13), pr=(10, 0, 0), sp=(16, 0, -6), ch=(13, 0, -8), ne=(8, 0, 4), he=(4, 0, 10), fr=(-0.22, 0.30, 0.01, 34, -18), lp=(0.50, -0.34, 0.66), la=plate(60, 0, -30)),
        K(0.50, p=(0, 0.05, -0.12), he=(-8, 0, -4), fr=(-0.22, 0.02, 0.10, 4, -18)),
        K(0.57, True, fr=(-0.22, -0.06, 0, 0, -16)),
        K(0.72, p=(0, 0.05, -0.145), pr=(13, 0, 0), sp=(20, 0, -3), ch=(16, 0, -4), ne=(10, 0, 0), he=(6, 0, 4), fr=(-0.22, 0.30, 0.01, 34, -18), lp=(0.50, -0.32, 0.62)),
        K(0.90, p=(0, 0.02, -0.14), pr=(14, 0, 0), sp=(20, 0, 0), ch=(15, 0, 0), ne=(8, 0, 0), he=(-10, 0, 0), fr=(-0.21, 0.20, 0.03, 20, -16)),
    ], contact=0.9, back=False)

    # into his own column: thrown back, down on one knee against the nut, the bell of the tower in his head
    knee = dict(fl=(0.23, -0.20, 0, 0, 14), fr=(-0.21, 0.24, 0.06, 70, -12))
    lean = dict(rp=(-0.50, -0.30, 1.035), ra=tool((0.0, -0.03, -1), (0, -1, 0)), re=(-0.9, 0.2, -0.3), rs=(0, -0.02, 0.05))
    sway = []
    for i in range(5):
        t = 0.875 * (i + 1)
        sway += [K(t, p=(0.02, 0.04, -0.215), sp=(20, 5, 0), ch=(16, 5, 0), ne=(8, 0, 0), he=(10, 9, 22), lp=(0.30, -0.24, 0.98), **lean),
                 K(t + 0.4375, p=(-0.03, 0.05, -0.225), sp=(25, -5, 0), ch=(20, -5, 0), ne=(12, 0, 0), he=(16, -9, -22), lp=(0.31, -0.27, 0.90))][:2 if i < 4 else 1]
    move("Bullnuss_Stun", 5.25, B_AIM, [
        K(0.06, True, p=(0, 0.06, -0.06), pr=(4, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), ne=(-14, 0, 0), he=(-24, 0, 0), lp=(0.62, -0.20, 0.96), la=plate(-40, 0, 40), rp=(-0.62, -0.02, 0.78), ra=tool((-0.60, 0.50, -0.50))),
        K(0.24, p=(0, 0.16, -0.05), pr=(-8, 0, 0), sp=(-16, 0, 0), ch=(-18, 0, 0), ne=(-6, 0, 0), he=(-12, 0, 8), fr=(-0.23, 0.34, 0.02, 14, -26), lp=(0.66, -0.06, 1.00), rp=(-0.62, -0.18, 0.92), ra=tool((-0.35, -0.30, -0.90))),
        K(0.55, p=(0, 0.04, -0.20), pr=(8, 0, 0), sp=(26, 0, 0), ch=(22, 0, 0), ne=(14, 0, 0), he=(18, 0, -6), la=plate(165, 0, -30), le=(1, 0.0, 0.0), ls=(0, 0, 0.03), **knee, **{**lean, "rp": (-0.50, -0.30, 1.035)}),
    ] + sway + [
        # shakes it off
        K(4.55, la=plate(165, 0, -30), le=(1, 0.0, 0.0), ls=(0, 0, 0.03), **knee),
        K(4.62, sp=(14, 0, 0), ch=(12, 0, 0), ne=(4, 0, 0), he=(-2, 0, -20)),
        K(4.76, he=(-6, 0, 20)),
        K(4.90, p=(0, 0.02, -0.14), pr=(5, 0, -5), sp=(12, 0, -3), ch=(9, 0, -5), he=(-10, 0, -4), fr=(-0.21, 0.18, 0.06, 26, -26), fl=(0.22, -0.18, 0, 0, 12), lp=(0.48, -0.32, 0.72), la=plate(60, 0, -30), rp=(-0.54, -0.16, 1.00), ra=tool((-0.15, 0.20, -1), (0, -1, 0))),
        K(5.08, p=(0, 0.01, -0.10), fr=(-0.22, 0.13, 0, 4, -32), rp=(-0.57, -0.04, 0.80), ra=tool((-0.25, 0.62, -0.72))),
    ], contact=0.06, tremble=[(0.06, 0.40, 2.0)])

    # gets it going behind him, once over the shoulder, and lets it go: the chain runs out of his fist
    move("Bullnuss_Throw", 1.9, B_AIM, [
        K(0.16, p=(0.02, -0.02, -0.13), pr=(6, 0, 6), sp=(12, 3, 6), ch=(10, 3, 8), he=(-14, 0, -6), rp=(-0.54, -0.18, 0.66), ra=tool((-0.35, -0.80, -0.35)), lp=(0.50, -0.28, 0.80)),
        K(0.40, p=(0.03, 0.10, -0.08), pr=(-4, 4, -22), sp=(-6, 4, -14), ch=(-8, 4, -24), ne=(2, 0, 18), he=(-2, 0, 32), rp=(-0.60, 0.12, 0.94), ra=tool((-0.55, 0.78, 0.10)), re=(-0.9, 0.3, 0.2), rs=(0, 0.02, 0.03),
          lp=(0.36, -0.46, 0.92), la=plate(85, 0, -10), fl=(0.22, -0.24, 0.08, 0, 10)),
        K(0.62, p=(0.02, 0.09, -0.06), sp=(-10, 3, -10), ch=(-12, 3, -18), rp=(-0.52, 0.08, 1.22), ra=tool((-0.15, 0.62, 0.72), (0, 0.8, -0.6)), rs=(0, 0, 0.07), fl=(0.22, -0.32, 0.05, -8, 10)),
        K(0.80, True, p=(0, -0.10, -0.15), pr=(12, 0, 14), sp=(20, -2, 10), ch=(16, -2, 22), ne=(-2, 0, -14), he=(-26, 0, -26), rp=(-0.22, -0.56, 0.86), ra=tool((0.05, -1, -0.10)), re=(-0.9, 0.0, 0.2), rs=(0, -0.05, 0),
          lp=(0.56, 0.02, 0.74), la=plate(-10, 0, 20), fl=(0.22, -0.34, 0, 0, 8), fr=(-0.22, 0.16, 0, 28, -26)),
        K(0.96, p=(0, -0.11, -0.17), sp=(23, -2, 10), ch=(18, -2, 26), rp=(-0.18, -0.58, 0.82), ra=tool((0.05, -1, -0.10))),
        # both hands on the chain
        K(1.30, p=(0, 0.02, -0.16), pr=(4, 0, 4), sp=(8, 0, 2), ch=(6, 0, 4), ne=(0, 0, -2), he=(-14, 0, -4), rp=(-0.20, -0.48, 0.80), ra=tool((0, -1, -0.05)), lp=(0.14, -0.40, 0.80), la=tool((0, -1, -0.05)), fl=(0.22, -0.30, 0, 0, 8), fr=(-0.22, 0.16, 0, 8, -28)),
        K(1.66, p=(0, 0.02, -0.13), rp=(-0.34, -0.34, 0.76), ra=tool((-0.05, -1, -0.05)), lp=(0.30, -0.38, 0.78), la=plate(60, 0, -20), fl=(0.22, -0.22, 0.03, 4, 10)),
    ], contact=0.8)

    # leans into it, tears it back, hand over hand, and stops it with his belly
    pull = []
    for i, t in enumerate((0.92, 1.22)):
        near, far = (0.10, -0.12, 0.82), (0.08, -0.52, 0.84)
        a, b = ((-0.12, -0.50, 0.84), (0.16, -0.16, 0.84)) if i == 0 else ((-0.20, -0.14, 0.82), (0.08, -0.50, 0.84))
        pull.append(K(t, sp=(-4, 0, 0), ch=(-4, 0, 10 if i == 0 else -10), he=(-4, 0, -8 if i == 0 else 8), rp=a, lp=b, ra=tool((0, -1, 0)), la=tool((0, -1, 0))))
    move("Bullnuss_Catch", 2.0, B_AIM, [
        K(0.18, p=(0, 0.04, -0.16), pr=(2, 0, 0), sp=(8, 0, 0), ch=(6, 0, 6), ne=(0, 0, 0), he=(-14, 0, -4), rp=(-0.14, -0.50, 0.80), ra=tool((0, -1, -0.05)), lp=(0.14, -0.44, 0.80), la=tool((0, -1, -0.05)), le=(0.9, 0.3, -0.1), fl=(0.22, -0.30, 0, 0, 8), fr=(-0.22, 0.18, 0, 6, -30)),
        K(0.50, p=(0, -0.02, -0.18), sp=(16, 0, 0), ch=(13, 0, 6), he=(-24, 0, -4), rp=(-0.13, -0.56, 0.78), lp=(0.14, -0.52, 0.78)),
        K(0.65, True, p=(0, 0.14, -0.15), pr=(-8, 0, 0), sp=(-10, 0, 0), ch=(-12, 0, -14), he=(2, 0, 10), rp=(-0.32, -0.16, 0.86), ra=tool((0, -1, 0)), lp=(0.18, -0.24, 0.88), la=tool((0, -1, 0)), fl=(0.22, -0.32, 0, -6, 8), fr=(-0.22, 0.24, 0, 0, -30)),
        K(0.74, p=(0, 0.15, -0.16), sp=(-12, 0, 0), ch=(-13, 0, -16)),
    ] + pull + [
        K(1.45, True, p=(0, 0.10, -0.16), pr=(-3, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), he=(-10, 0, 0), rp=(-0.24, -0.34, 0.80), ra=tool((0.10, -1, -0.10)), lp=(0.26, -0.50, 0.72), la=plate(70, 0, 0)),
        K(1.54, p=(0, 0.13, -0.17), pr=(-5, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), rp=(-0.26, -0.28, 0.79)),
        K(1.78, p=(0, 0.05, -0.12), pr=(2, 0, -6), sp=(6, 0, -3), ch=(5, 0, -5), he=(-10, 0, 10), rp=(-0.58, -0.10, 0.72), ra=tool((-0.80, -0.20, -0.45)), lp=(0.44, -0.40, 0.76), fl=(0.22, -0.22, 0.03, 4, 10), fr=(-0.22, 0.16, 0, 0, -32)),
    ], contact=0.65)

    # the hammer thrower: two swings to get it off the ground, then he only leans back and turns (the game turns him)
    turn_keys = []
    for i in range(9):
        t = 1.25 + i * 0.5
        a = i % 2 == 0
        turn_keys.append(K(min(t, 5.25), p=(0.03 if a else -0.03, 0.16, -0.16 if a else -0.135), pr=(-10, 3 if a else -3, 0), sp=(-10, 0, 0), ch=(-9, 0, 0), ne=(4, 0, 0), he=(6, 0, 6 if a else -6), rp=(-0.09, -0.42, 0.84), ra=tool((0, -1, 0.02)), lp=(0.07, -0.42, 0.86), la=tool((0, -1, 0.02)),
                           fl=(0.20, -0.16, 0.0 if a else 0.07, 0, 10), fr=(-0.20, -0.14, 0.07 if a else 0.0, 0, -10)))
    move("Bullnuss_Spin", 6.0, B_AIM, [
        K(0.28, p=(0.04, 0.0, -0.14), pr=(6, 4, 16), sp=(10, 4, 14), ch=(8, 4, 26), ne=(0, 0, -14), he=(-12, 0, -30), rp=(0.16, -0.42, 0.72), ra=tool((0.88, -0.45, -0.10)), re=(-0.8, -0.2, -0.3), lp=(0.34, -0.36, 0.76), la=tool((0.88, -0.45, -0.10))),
        K(0.62, p=(-0.03, 0.05, -0.12), pr=(0, -4, -20), sp=(2, -3, -16), ch=(0, -3, -28), ne=(0, 0, 18), he=(-6, 0, 34), rp=(-0.60, -0.06, 0.82), ra=tool((-0.90, 0.40, 0.06)), re=(-0.9, 0.3, 0.1), lp=(-0.10, -0.42, 0.80), la=tool((-0.9, 0.2, 0.0)), le=(0.9, -0.1, -0.3),
          fl=(0.21, -0.18, 0.05, 6, 8)),
        K(0.96, p=(0.04, 0.05, -0.13), pr=(-2, 4, 14), sp=(0, 3, 12), ch=(-2, 3, 24), ne=(0, 0, -12), he=(-8, 0, -26), rp=(0.10, -0.46, 0.84), ra=tool((0.75, -0.66, 0.05)), re=(-0.8, -0.2, -0.3), lp=(0.28, -0.42, 0.86), la=tool((0.75, -0.66, 0.05)), le=(0.9, 0.2, -0.1),
          fl=(0.21, -0.18, 0, 0, 10), fr=(-0.21, 0.0, 0.06, 8, -20)),
    ] + turn_keys + [
        # it does not want to stop
        K(5.45, p=(-0.05, 0.04, -0.15), pr=(2, -6, -10), sp=(8, -5, -10), ch=(6, -4, -16), he=(-4, 6, 10), rp=(-0.52, -0.26, 0.72), ra=tool((-0.86, -0.40, -0.35)), re=(-0.9, 0.3, 0.1), lp=(0.50, -0.30, 0.86), la=plate(20, 0, 30), le=(0.9, 0.4, -0.2),
          fl=(0.24, -0.12, 0.04, 6, 14), fr=(-0.24, 0.04, 0, 0, -28)),
        K(5.72, p=(0.03, 0.02, -0.12), pr=(4, 4, -8), sp=(8, 4, -5), ch=(6, 3, -8), he=(-8, -5, 14), rp=(-0.57, -0.04, 0.70), ra=tool((-0.50, 0.55, -0.62)), fl=(0.23, -0.15, 0, 0, 12), fr=(-0.23, 0.12, 0.03, 8, -32)),
    ], contact=1.25)

    # off the ground with the nut over his head, and down on it with all he weighs (the game carries him)
    move("Bullnuss_Pound", 2.8, B_AIM, [
        K(0.30, p=(0, 0.02, -0.225), pr=(14, 0, 0), sp=(26, 0, 0), ch=(20, 0, 0), he=(-34, 0, 0), rp=(-0.54, 0.06, 0.60), ra=tool((-0.20, 0.85, -0.40)), lp=(0.48, 0.02, 0.56), la=plate(-30, 0, 0), fl=(0.20, -0.12, 0, 0, 12), fr=(-0.20, 0.10, 0, 10, -16)),
        K(0.46, p=(0, 0.01, -0.21), pr=(14, 0, 0), sp=(26, 0, 0), ch=(20, 0, 0), he=(-36, 0, 0), fl=(0.20, -0.12, 0, 0, 12), fr=(-0.20, 0.10, 0, 10, -16)),
        K(0.62, p=(0, 0.0, 0.08), pr=(2, 0, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), he=(-4, 0, 0), rp=(-0.44, -0.20, 1.10), ra=tool((-0.10, -0.30, 0.95), (0, 1, 0)), re=(-0.9, 0.1, -0.2), rs=(0, 0, 0.05), lp=(0.44, -0.20, 1.08), la=plate(-150, 0, 10), fl=(0.18, 0.12, 0.12, 44, 8), fr=(-0.18, 0.16, 0.13, 50, -10)),
        K(1.05, p=(0, 0.04, 0.10), pr=(-8, 0, 0), sp=(-16, 0, 0), ch=(-15, 0, 0), he=(12, 0, 0), rp=(-0.24, -0.04, 1.30), ra=tool((0.10, 0.50, 0.86), (0, 1, 0)), re=(-0.9, -0.2, 0.1), rs=(0, 0, 0.08), lp=(0.24, -0.06, 1.28), la=plate(-170, 0, 0), le=(0.9, -0.2, 0.1), ls=(0, 0, 0.08),
          fl=(0.20, -0.08, 0.26, 34, 14), fr=(-0.20, -0.02, 0.24, 40, -14)),
        K(1.55, p=(0, 0.05, 0.10), pr=(-10, 0, 0), sp=(-20, 0, 0), ch=(-18, 0, 0), he=(18, 0, 0), rp=(-0.22, 0.04, 1.30), ra=tool((0.10, 0.72, 0.68), (0, 1, 0)), lp=(0.22, 0.02, 1.28), fl=(0.21, -0.14, 0.24, 24, 14), fr=(-0.21, 0.02, 0.22, 36, -14)),
        K(1.70, p=(0, -0.02, 0.02), pr=(2, 0, 0), sp=(2, 0, 0), ch=(2, 0, 0), he=(-8, 0, 0), rp=(-0.22, -0.44, 1.12), ra=tool((0.08, -0.62, 0.78), (0, 1, 0.5)), lp=(0.20, -0.42, 1.10), la=plate(130, 0, 0), fl=(0.23, -0.26, 0.10, -6, 12), fr=(-0.22, 0.10, 0.08, 26, -20)),
        K(1.80, True, p=(0, -0.08, -0.235), pr=(14, 0, 0), sp=(28, 0, 0), ch=(22, 0, 0), ne=(2, 0, 0), he=(-32, 0, 0), rp=(-0.20, -0.50, 0.56), ra=tool((0.10, -0.90, -0.42)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.20, -0.46, 0.60), la=plate(40, 0, 0), le=(0.9, 0.3, 0.4), ls=(0, 0, 0),
          fl=(0.25, -0.30, 0, 0, 14), fr=(-0.24, 0.16, 0, 24, -28)),
        K(1.90, p=(0, -0.08, -0.25), sp=(31, 0, 0), ch=(24, 0, 0), he=(-26, 0, 0)),
        K(2.30, p=(0, -0.06, -0.21), sp=(24, 0, 0), ch=(18, 0, 0), he=(-30, 0, 0), rp=(-0.22, -0.48, 0.57), ra=tool((0.08, -0.90, -0.42)), lp=(0.32, -0.42, 0.62), fl=(0.25, -0.30, 0, 0, 14), fr=(-0.24, 0.16, 0, 20, -28)),
        K(2.56, p=(0, 0.02, -0.12), pr=(5, 0, -6), sp=(10, 0, -4), ch=(8, 0, -6), he=(-14, 0, 12), rp=(-0.57, -0.18, 0.68), ra=tool((-0.75, -0.30, -0.50)), lp=(0.46, -0.36, 0.72), la=plate(50, 0, -20), fl=(0.23, -0.20, 0.04, 6, 12), fr=(-0.22, 0.13, 0, 4, -32)),
    ], contact=1.8, tremble=[(1.8, 2.05, 1.8)])

    # everything behind the shells: shoulder and forearm against the iron, one look past it now and then
    shut = dict(p=(0, 0.10, -0.15), pr=(8, 0, 0), sp=(10, 0, 0), ch=(8, 0, 10), ne=(4, 0, -4), he=(-24, 0, -6), lp=(0.14, -0.30, 0.86), la=plate(95, 0, -60), le=(0.9, 0.0, -0.4), rp=(-0.54, 0.06, 0.62), ra=tool((-0.14, 0.84, -0.52)), fl=(0.24, -0.16, 0, 0, 14), fr=(-0.23, 0.18, 0, 10, -30))
    push = []
    for i in range(1, 5):
        push += [K(0.5 + i - 0.45, p=(0.01, 0.115, -0.16), sp=(12, 0, 0), ch=(9, 0, 10), he=(-23, 0, -4), lp=(0.14, -0.30, 0.855)), K(0.5 + i, **shut)]
    move("Bullnuss_Shell", 6.0, B_AIM, [
        K(0.16, p=(0, 0.03, -0.07), sp=(-4, 0, 0), ch=(-8, 0, 0), he=(-4, 0, 4), lp=(0.62, -0.20, 0.98), la=plate(20, 0, 50)),
        K(0.40, p=(0, 0.07, -0.14), sp=(12, 0, 0), ch=(9, 0, 8), lp=(0.18, -0.32, 0.87), la=plate(95, 0, -60), le=(0.9, 0.0, -0.4)),
        K(0.50, True, **shut),
    ] + push + [
        K(5.40, p=(0.01, 0.115, -0.16), sp=(12, 0, 0), ch=(9, 0, 10), he=(-23, 0, -4), lp=(0.14, -0.30, 0.855)),
        # and open
        K(5.62, True, p=(0, 0.0, -0.07), pr=(0, 0, 0), sp=(-6, 0, 0), ch=(-10, 0, 0), ne=(0, 0, 0), he=(-10, 0, 4), lp=(0.62, -0.26, 0.90), la=plate(30, 0, 50), le=(0.9, 0.4, -0.2)),
        K(5.78, lp=(0.60, -0.28, 0.86)),
    ], contact=0.5)

    # the long swing at the bell, all the way round from behind
    move("Bullnuss_Bell", 1.5, B_AIM, [
        K(0.30, p=(-0.02, 0.06, -0.12), pr=(2, -3, -20), sp=(4, -3, -16), ch=(2, -3, -30), ne=(0, 0, 20), he=(-6, 0, 38), rp=(-0.52, 0.18, 0.78), ra=tool((-0.35, 0.92, -0.10)), re=(-0.9, 0.3, 0.2), lp=(-0.18, -0.38, 0.84), la=plate(60, 0, -70), le=(0.9, -0.2, -0.3)),
        K(0.62, p=(-0.02, 0.09, -0.10), pr=(-2, -3, -24), sp=(-2, -3, -18), ch=(-4, -3, -34), he=(-4, 0, 44), rp=(-0.52, 0.22, 0.88), ra=tool((-0.30, 0.94, 0.10)), rs=(0, 0.04, 0.02), lp=(-0.20, -0.36, 0.86), fl=(0.22, -0.26, 0.06, -4, 10)),
        K(0.76, p=(0, 0.02, -0.12), pr=(4, 0, -4), sp=(4, 0, -4), ch=(3, 0, -8), he=(-10, 0, 14), rp=(-0.62, -0.18, 0.86), ra=tool((-0.98, -0.10, 0.05)), lp=(0.20, -0.36, 0.84), la=plate(50, 0, -30), fl=(0.22, -0.34, 0.01, -4, 10)),
        K(0.90, True, p=(0.02, -0.08, -0.13), pr=(8, 2, 14), sp=(10, 2, 10), ch=(8, 2, 16), ne=(0, 0, -12), he=(-16, 0, -26), rp=(-0.24, -0.56, 0.84), ra=tool((0.04, -1, -0.04)), re=(-0.9, 0.0, 0.1), rs=(0, -0.04, 0), lp=(0.56, -0.04, 0.80), la=plate(0, 0, 20), le=(0.9, 0.4, -0.1),
          fl=(0.23, -0.34, 0, 0, 10), fr=(-0.22, 0.16, 0, 24, -28)),
        # it throws him back
        K(1.02, p=(0.01, 0.02, -0.12), sp=(2, 2, 6), ch=(-2, 2, 6), he=(-6, 0, -14), rp=(-0.34, -0.44, 0.86), ra=tool((-0.20, -0.98, 0.10))),
        K(1.26, p=(0, 0.03, -0.11), pr=(3, 0, -8), sp=(6, 0, -5), ch=(4, 0, -6), he=(-10, 0, 10), rp=(-0.60, -0.14, 0.72), ra=tool((-0.88, 0.05, -0.42)), re=(-0.9, 0.3, 0.1), lp=(0.50, -0.26, 0.78), la=plate(40, 0, -20), fl=(0.22, -0.22, 0.03, 6, 12), fr=(-0.22, 0.14, 0, 4, -32)),
    ], contact=0.9, tremble=[(0.9, 1.15, 1.6)])

    # a hand like a shovel: it comes from far behind, closes, lifts, and out they go
    move("Bullnuss_Grab", 2.3, B_AIM, [
        K(0.22, p=(0, 0.02, -0.09), sp=(2, 0, 4), ch=(0, 0, 8), he=(-8, 0, -4), lp=(0.44, -0.44, 0.94), la=plate(95, 0, -10), le=(0.9, 0.2, -0.2)),
        # one finger: not on the list
        K(0.38, lp=(0.40, -0.46, 0.96), he=(-8, 0, -14)),
        K(0.50, lp=(0.46, -0.44, 0.95), he=(-8, 0, 8)),
        K(0.80, p=(0.02, 0.10, -0.12), pr=(0, 2, 18), sp=(2, 3, 16), ch=(0, 3, 26), ne=(0, 0, -16), he=(-10, 0, -32), lp=(0.62, 0.10, 0.86), la=plate(30, 0, 60), le=(0.9, 0.4, 0.0), ls=(0, 0.03, 0.02), fl=(0.22, -0.26, 0.06, -4, 10)),
        K(1.00, True, p=(0, -0.12, -0.18), pr=(10, -2, -14), sp=(18, -3, -10), ch=(14, -3, -22), ne=(0, 0, 12), he=(-24, 0, 24), lp=(0.12, -0.64, 0.78), la=plate(85, 0, 0), le=(0.9, 0.1, 0.0), ls=(0, -0.06, 0),
          fl=(0.22, -0.36, 0, 0, 8), fr=(-0.22, 0.14, 0, 26, -28)),
        K(1.10, p=(0, -0.10, -0.17), lp=(0.14, -0.58, 0.82)),
        K(1.27, p=(0.01, 0.05, -0.08), pr=(-4, 2, 6), sp=(-8, 2, 6), ch=(-10, 2, 12), he=(-4, 0, -12), lp=(0.36, -0.22, 1.24), la=plate(170, 0, 0), le=(0.9, -0.2, 0.0), ls=(0, 0, 0.07), fl=(0.22, -0.36, 0, 0, 8), fr=(-0.22, 0.14, 0, 6, -30)),
        K(1.40, True, p=(0, -0.10, -0.12), pr=(8, 0, -12), sp=(16, -2, -8), ch=(13, -2, -20), he=(-24, 0, 20), lp=(0.20, -0.58, 1.02), la=plate(110, 0, 0), le=(0.9, 0.0, 0.0), ls=(0, -0.05, 0.03), fr=(-0.22, 0.14, 0, 24, -28)),
        K(1.54, sp=(20, -2, -8), ch=(16, -2, -24), lp=(0.08, -0.56, 0.72), la=plate(70, 0, 0), fl=(0.22, -0.36, 0, 0, 8)),
        # wipes his hand on the vest
        K(1.86, p=(0, 0, -0.09), pr=(2, 0, -8), sp=(2, 0, -4), ch=(0, 0, -4), he=(-12, 0, 10), lp=(0.18, -0.32, 0.72), la=plate(50, 0, -70), le=(0.9, 0.2, -0.3), ls=(0, 0, 0), fl=(0.22, -0.20, 0.02, 4, 10), fr=(-0.22, 0.12, 0, 0, -32)),
        K(2.04, lp=(0.22, -0.31, 0.62)),
    ], contact=1.0)

    # curls up until the straps creak, then one shoulder after the other: the iron flies
    move("Bullnuss_Burst", 2.3, B_AIM, [
        K(0.30, p=(0, 0.02, -0.17), pr=(6, 0, 0), sp=(18, 0, 0), ch=(16, 0, 0), ne=(6, 0, 0), he=(0, 0, 0), lp=(0.08, -0.34, 0.84), la=plate(95, 0, -80), le=(0.9, -0.1, -0.2), rp=(-0.50, -0.22, 0.66), ra=tool((-0.45, -0.72, -0.40)), fl=(0.25, -0.12, 0, 0, 20), fr=(-0.25, 0.08, 0, 0, -26)),
        K(0.84, p=(0, 0.02, -0.215), sp=(25, 0, 0), ch=(21, 0, 0), ne=(8, 0, 0), he=(4, 0, 0), lp=(0.04, -0.36, 0.80), rp=(-0.46, -0.30, 0.64)),
        K(1.00, True, p=(0.03, 0.03, -0.06), pr=(-3, -4, 0), sp=(-10, -6, 4), ch=(-13, -6, 12), ne=(-4, 0, -4), he=(-12, 6, -8), lp=(0.62, -0.14, 1.06), la=plate(-150, 0, 40), le=(0.9, 0.2, -0.3), ls=(0.02, 0, 0.05), rp=(-0.58, -0.10, 0.70), ra=tool((-0.70, -0.35, -0.50))),
        K(1.12, p=(0.03, 0.03, -0.07), sp=(-11, -6, 4), ch=(-14, -6, 13)),
        K(1.38, p=(0.0, 0.03, -0.14), sp=(6, 0, 0), ch=(4, 2, 0), he=(-10, 0, 0), lp=(0.60, -0.16, 0.98), rp=(-0.56, -0.20, 0.66), ra=tool((-0.65, -0.50, -0.45))),
        K(1.55, True, p=(-0.03, 0.03, -0.055), pr=(-3, 4, 0), sp=(-11, 6, -4), ch=(-14, 6, -12), ne=(-6, 0, 4), he=(-16, -6, 8), rp=(-0.66, -0.06, 0.96), ra=tool((-0.92, -0.10, -0.30)), re=(-0.9, 0.2, -0.2), rs=(-0.02, 0, 0.05), lp=(0.64, -0.12, 1.04), la=plate(-150, 0, 40)),
        K(1.90, p=(0, 0.04, -0.05), sp=(-12, 0, 0), ch=(-15, 0, 0), he=(-18, 0, 0), rp=(-0.66, -0.06, 0.92), lp=(0.64, -0.12, 1.00), fl=(0.25, -0.12, 0, 0, 20), fr=(-0.25, 0.08, 0, 0, -26)),
        K(2.12, p=(0, 0.02, -0.08), pr=(3, 0, -7), sp=(4, 0, -4), ch=(2, 0, -5), he=(-10, 0, 10), rp=(-0.60, -0.02, 0.72), ra=tool((-0.55, 0.50, -0.55)), lp=(0.52, -0.28, 0.82), la=plate(20, 0, -10), fl=(0.23, -0.16, 0.03, 4, 14), fr=(-0.22, 0.12, 0, 0, -32)),
    ], contact=1.0, tremble=[(0.40, 0.98, 1.4), (1.0, 1.2, 1.4), (1.55, 1.95, 1.8)])

    roar("Bullnuss_Roar", 1.3, B_AIM,
         low=dict(lp=(0.36, -0.36, 0.60), la=plate(40, 0, -30), rp=(-0.54, -0.04, 0.62), ra=tool((-0.25, 0.80, -0.52))),
         wide=dict(lp=(0.66, -0.14, 1.04), la=plate(-140, 0, 40), le=(0.9, 0.2, -0.3), rp=(-0.66, -0.06, 0.94), ra=tool((-0.88, 0.05, -0.42)), re=(-0.9, 0.2, -0.2)))
    # 65 and 30 %: the nut into his own floor, and then the horns go up
    move("Bullnuss_Rage", 1.5, B_AIM, [
        K(0.20, p=(0, 0.07, -0.03), pr=(-5, 0, 0), sp=(-10, 0, -4), ch=(-12, 0, -8), he=(6, 0, 6), rp=(-0.40, -0.06, 1.24), ra=tool((-0.05, 0.42, 0.90), (0, 1, 0)), re=(-0.9, -0.1, 0), rs=(0, 0, 0.07), lp=(0.50, -0.26, 0.86)),
        K(0.36, True, p=(-0.03, -0.06, -0.21), pr=(10, -3, 0), sp=(22, -5, 2), ch=(18, -5, 6), he=(-22, 0, 0), rp=(-0.36, -0.46, 0.62), ra=tool((-0.05, -0.84, -0.54)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.54, -0.16, 0.80),
          fl=(0.23, -0.24, 0, 0, 12)),
        K(0.48, p=(-0.03, -0.06, -0.22), sp=(24, -5, 2), ch=(19, -5, 6), rp=(-0.36, -0.46, 0.62), ra=tool((-0.05, -0.84, -0.54))),
        K(0.80, p=(0, 0.05, -0.02), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-17, 0, 0), ne=(-6, 0, 0), he=(-16, 0, 0), rp=(-0.64, -0.12, 0.88), ra=tool((-0.80, -0.42, -0.42)), lp=(0.66, -0.12, 1.06), la=plate(-140, 0, 40), le=(0.9, 0.2, -0.3)),
        K(1.16, p=(0, 0.05, -0.025), sp=(-15, 0, 0), ch=(-18, 0, 0), ne=(-6, 0, 0), he=(-18, 0, 0), rp=(-0.64, -0.10, 0.86), ra=tool((-0.85, -0.25, -0.46)), lp=(0.66, -0.12, 1.02), la=plate(-140, 0, 40), fl=(0.22, -0.18, 0, 0, 12)),
    ], contact=0.36, tremble=[(0.72, 1.22, 1.5)])

    hit("Bullnuss_Hit", B_AIM, dict(rp=(-0.62, 0.0, 0.74), ra=tool((-0.45, 0.70, -0.50)), lp=(0.58, -0.18, 0.88), la=plate(0, 0, 30)))

    # his knees give in, he sits down in his door, the nut beside him, and takes the helmet off by its last horn
    sit = dict(fl=(0.23, -0.40, 0, 0, 16), fr=(-0.23, -0.37, 0, 0, -18))
    rest = dict(rp=(-0.58, -0.10, 0.665), ra=tool((-0.30, 0.74, -0.58)), re=(-0.9, 0.3, 0.3))
    move("Bullnuss_Death", 2.5, B_AIM, [
        K(0.12, p=(0, 0.07, -0.07), pr=(-4, 0, -6), sp=(-12, -3, -4), ch=(-15, -3, -6), he=(-12, 0, 4), rp=(-0.62, 0.0, 0.78), ra=tool((-0.45, 0.70, -0.45)), lp=(0.58, -0.18, 0.88), la=plate(0, 0, 20)),
        K(0.42, p=(0, 0.06, -0.13), pr=(3, 0, -2), sp=(12, 0, 0), ch=(11, 0, 0), ne=(4, 0, 0), he=(8, 0, 0), fl=(0.22, -0.22, 0.03, 0, 14), fr=(-0.23, -0.02, 0, 0, -22), rp=(-0.58, -0.04, 0.66), ra=tool((-0.30, 0.74, -0.58)), lp=(0.48, -0.24, 0.66)),
        K(0.86, True, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), ne=(6, 0, 0), he=(10, 0, 0), lp=(0.48, -0.20, 0.44), la=plate(20, 0, 0), le=(0.9, 0.4, 0.2), **sit, **rest),
        K(0.94, p=(0, 0.14, -0.43), sp=(17, 0, 0), ch=(13, 0, 0), he=(14, 0, 0)),
        # the horn
        K(1.28, sp=(6, 0, 0), ch=(4, 0, 0), ne=(2, 0, 0), he=(0, 0, 0), lp=(0.335, 0.02, 0.905), la=plate(8, 0, 0), le=(1, 0.1, -0.2), ls=(0, 0, 0.05), **rest),
        K(1.45, sp=(6, 0, 0), ch=(4, 0, 0), ne=(2, 0, 0), he=(0, 0, 0), lp=(0.335, 0.02, 0.910), la=plate(8, 0, 0), le=(1, 0.1, -0.2), ls=(0, 0, 0.05)),
        K(1.68, he=(-4, 0, 0), lp=(0.44, -0.16, 1.02), la=plate(20, 0, -10), ls=(0, 0, 0.05)),
        K(2.05, sp=(12, 0, 0), ch=(9, 0, 2), ne=(8, 0, 4), he=(16, 0, 12), lp=(0.52, -0.38, 0.60), la=plate(0, 0, -20), ls=(0, 0, 0), le=(0.9, 0.3, 0.2)),
        # and a last look at whoever came through his door
        K(2.36, sp=(8, 0, 0), ch=(6, 0, 2), ne=(-2, 0, 2), he=(-14, 0, 2)),
        K(2.50, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(8, 0, 0), ch=(6, 0, 2), ne=(-3, 0, 2), he=(-16, 0, 0), lp=(0.52, -0.38, 0.595), la=plate(0, 0, -20), le=(0.9, 0.3, 0.2), **sit, **rest),
    ], back=False, ground=True)


# ---------------- Paulingo of Checkpoint Zero: a burning bottle right, from the second phase on one in each hand ----------------
# Light on his feet and never still: he plays for an audience. Everything he holds stands upright while the hand points forward.

X_AIM = on(REST, p=(0, 0.01, -0.075), pr=(3, 0, -12), sp=(6, 0, -6), ch=(5, 0, -8), ne=(-2, 0, 9), he=(-9, 0, 16),
           fl=(0.19, -0.14, 0, 0, 10), fr=(-0.20, 0.12, 0, 6, -32),
           rp=(-0.50, -0.20, 0.88), ra=tool((-0.30, -1, 0.05)), re=(-0.9, 0.4, -0.3),
           lp=(0.44, -0.30, 0.84), la=tool((0.30, -1, 0.05)), le=(0.9, 0.4, -0.3))
# waits for somebody to drink with
X_IDLE = on(X_AIM, p=(0.035, 0, -0.045), pr=(0, 4, 0), sp=(2, -2, 0), ch=(0, -2, -3), ne=(2, 0, 2), he=(-3, 4, 0),
            fl=(0.17, -0.02, 0, 0, 16), fr=(-0.21, -0.05, 0, 0, -26),
            rp=(-0.44, -0.26, 0.76), ra=tool((-0.15, -1, 0.0)), lp=(0.45, -0.06, 0.60), la=tool((0.10, -0.75, -0.65)))
X_CARRY = on(X_AIM, p=(0, 0, -0.07), pr=(4, 0, 0), sp=(8, 0, 0), ch=(6, 0, 0), ne=(-2, 0, 0), he=(-13, 0, 0),
             rp=(-0.48, -0.18, 0.79), ra=tool((-0.15, -1, 0.0)), lp=(0.47, -0.16, 0.74), la=tool((0.15, -1, 0.0)))
# the canister behind him, it pours
X_RUN = on(X_CARRY, p=(0, -0.03, -0.095), pr=(13, 0, 0), sp=(18, 0, 0), ch=(12, 0, 0), ne=(2, 0, 0), he=(-24, 0, 0),
           rp=(-0.50, 0.10, 0.72), ra=tool((-0.15, 0.98, -0.10)), re=(-0.9, 0.3, 0.1), lp=(0.45, -0.24, 0.80), la=plate(80, 0, -10))

# what he has in his hands (PaulingoOutfit.cs): name -> (thing, from, to); a bottle in the right hand where nothing else is said
X_HANDS = {"Paulingo_Throw": [("bottle", 0.0, 0.75), ("bottle", 1.12, 9.0)], "Paulingo_Fan": [("bottle", 0.0, 0.90), ("bottle", 1.32, 9.0)],
           "Paulingo_Fuse": [("bottle", 0.0, 0.50), ("bottle", 0.86, 9.0)], "Paulingo_Vanish": [("smoke", 0.0, 0.50)], "Paulingo_Sweep": [("sack", 0.0, 9.0)],
           "Paulingo_HoldUp": [("shotgun", 0.20, 2.25)], "Paulingo_Burst": [("bottle", 0.0, 0.90)], "Paulingo_Crate": [("crate", 0.12, 0.90)], "Paulingo_Run": [("canister", 0.0, 9.0)],
           "Paulingo_Stun": [("bottle", 3.62, 9.0)], "Paulingo_Rage": [("bottle", 0.0, 0.36), ("bottle", 1.22, 9.0)], "Paulingo_Death": [("bottle", 0.0, 0.40), ("mask", 1.42, 9.0)]}
MASK_OFF = 1.42
# the left hand has something else to do than to hold the second bottle, from the start until then
X_LEFT = {"Paulingo_Whistle": 9.0, "Paulingo_Fuse": 0.86, "Paulingo_Signal": 9.0, "Paulingo_Burst": 9.0, "Paulingo_Rage": 1.22, "Paulingo_Death": 9.0}


def hands_at(name, t):
    held = [k for k, a, b in X_HANDS.get(name, [("bottle", 0.0, 99.0)]) if a <= t < b]
    return held + ["second"] * ("bottle" in held and t >= X_LEFT.get(name, 0.0))


def paulingo():
    def stand(v, w):
        # weighs the bottle in his hand, looks over his shoulder for the police
        b, s = math.sin(w), math.sin(w + 1.1)
        inc(v, "p", 0.010 * s, 0, 0.006 * b)
        inc(v, "sp", 1.4 * b, 1.2 * s, 0)
        inc(v, "ch", -2.6 * b, 0.8 * s, 2.0 * s)
        inc(v, "he", 1.4 * b, 2 * s, 20 * math.sin(w - 0.9) + 6 * math.sin(2 * w))
        inc(v, "rp", 0, 0, 0.030 * max(0.0, math.sin(3 * w)) + 0.008 * b)
        inc(v, "lp", 0.006 * s, 0.006 * b, 0.010 * b)
    loop("Paulingo_Idle", 5.0, X_IDLE, stand)

    def ready(v, w):
        # bounces like a boxer, the flame dances with him
        b, s = math.sin(2 * w), math.sin(w)
        inc(v, "p", 0.024 * s, 0, 0.013 * b)
        inc(v, "pr", 0, 2.0 * s, 0)
        inc(v, "sp", 1.6 * b, 1.5 * s, 0)
        inc(v, "ch", -2.8 * b, 0, 2.4 * s)
        inc(v, "he", 1.8 * b, 0, -2.0 * s)
        inc(v, "rp", 0.012 * s, 0.010 * b, 0.022 * b)
        inc(v, "lp", 0.012 * s, 0.012 * s, 0.018 * b)
        v["fr"] = [v["fr"][0], v["fr"][1], 0, 6 + 5 * b, v["fr"][4]]
    loop("Paulingo_Aim", 1.6, X_AIM, ready)

    # a swagger, and a sprint that is all legs
    walk("Paulingo_Walk", X_CARRY, dict(fa=0.225, fb=-0.315, duty=0.54, lift=0.075, drop=0.070, bob=0.020, low=0.08, strike=-12.0, off=36.0,
                                        sway=0.036, roll=6.5, hips=11.0, chest=13.0, wide=0.140, toes=12, swing=dict(rp=0.07, lp=0.12)))
    walk("Paulingo_Run", X_RUN, dict(fa=0.245, fb=-0.355, duty=0.243, lift=0.130, drop=0.090, bob=0.032, low=0.13, strike=-6.0, off=50.0,
                                     sway=0.018, roll=6.0, hips=13.0, chest=13.0, wide=0.130, toes=6, swing=dict(rp=0.03, lp=0.17)), frames=36)

    # far out to the side with it, long enough to be shot, a kick with the front leg, and over the top
    move("Paulingo_Throw", 1.4, X_AIM, [
        K(0.12, p=(-0.01, 0.03, -0.11), sp=(9, 0, -8), ch=(8, 0, -12), rp=(-0.48, -0.10, 0.74), ra=tool((-0.50, -0.90, -0.10))),
        K(0.34, p=(-0.02, 0.08, -0.07), pr=(-3, -3, -22), sp=(-5, -4, -12), ch=(-7, -4, -24), ne=(2, 0, 16), he=(-4, 4, 34), rp=(-0.66, 0.06, 1.12), ra=tool((-0.80, 0.10, 0.30)), re=(-0.9, 0.3, -0.5), rs=(-0.01, 0, 0.03),
          lp=(0.34, -0.42, 1.00), la=tool((0.05, -1, 0.25)), fl=(0.19, -0.22, 0.05, 4, 10)),
        K(0.56, p=(-0.02, 0.10, -0.06), pr=(-4, -3, -25), sp=(-9, -4, -14), ch=(-10, -4, -28), ne=(2, 0, 18), he=(-4, 4, 40), rp=(-0.64, 0.12, 1.17), ra=tool((-0.70, 0.55, 0.40)), rs=(-0.01, 0, 0.05), lp=(0.30, -0.46, 1.02), fl=(0.19, -0.32, 0.09, -8, 8)),
        K(0.75, True, p=(0, -0.10, -0.11), pr=(9, 2, 12), sp=(16, 2, 10), ch=(13, 2, 22), ne=(-2, 0, -12), he=(-22, 0, -22), rp=(-0.24, -0.50, 1.02), ra=tool((0.02, -0.85, -0.50)), re=(-0.9, 0.0, 0.1), rs=(0, -0.05, 0),
          lp=(0.52, 0.02, 0.74), la=tool((0.40, -0.60, -0.50)), fl=(0.19, -0.33, 0, 0, 8), fr=(-0.19, 0.18, 0, 32, -26)),
        K(0.87, p=(0, -0.11, -0.13), sp=(21, 2, 10), ch=(17, 2, 26), rp=(-0.10, -0.46, 0.74), ra=tool((0.30, -0.70, -0.65))),
        # the next one from the belt
        K(1.08, p=(0, -0.02, -0.10), pr=(3, 0, -6), sp=(8, 0, -4), ch=(6, 0, -6), ne=(0, 0, 6), he=(-10, 0, 10), rp=(-0.40, -0.10, 0.62), ra=tool((-0.20, -1, -0.20)), rs=(0, 0, 0), lp=(0.44, -0.22, 0.80), fl=(0.19, -0.22, 0.02, 2, 9), fr=(-0.20, 0.14, 0, 12, -30)),
    ], contact=0.75, tremble=[(0.36, 0.56, 0.7)])

    # a round for the house: both arms wide like a waiter, down into the knees, and everything goes out at once
    move("Paulingo_Fan", 1.6, X_AIM, [
        K(0.18, p=(0, 0.02, -0.14), pr=(5, 0, 0), sp=(14, 0, 0), ch=(12, 0, 0), ne=(2, 0, 0), he=(-10, 0, 0), rp=(-0.26, -0.36, 0.72), ra=tool((0.20, -1, 0.0)), lp=(0.26, -0.38, 0.72), la=tool((-0.20, -1, 0.0)), fr=(-0.21, 0.08, 0, 0, -24)),
        K(0.44, p=(0, 0.06, -0.03), pr=(-5, 0, 0), sp=(-10, 0, 0), ch=(-13, 0, 0), ne=(-3, 0, 0), he=(-10, 0, 0), rp=(-0.66, 0.02, 1.10), ra=tool((-0.90, -0.30, 0.25)), re=(-0.9, 0.3, -0.5), rs=(0, 0, 0.03), lp=(0.66, 0.0, 1.10), la=tool((0.90, -0.30, 0.25)), le=(0.9, 0.3, -0.5), ls=(0, 0, 0.03)),
        K(0.70, p=(0, 0.09, -0.05), pr=(-6, 0, -4), sp=(-13, 0, -3), ch=(-15, 0, -5), ne=(-3, 0, 4), he=(-8, 0, 6), rp=(-0.63, 0.12, 1.12), ra=tool((-0.70, 0.45, 0.35)), lp=(0.64, 0.10, 1.12), la=tool((0.70, 0.45, 0.35)), fl=(0.20, -0.26, 0.07, -8, 10)),
        K(0.90, True, p=(0, -0.11, -0.15), pr=(10, 0, 0), sp=(20, 0, 0), ch=(16, 0, 4), ne=(0, 0, 0), he=(-26, 0, -2), rp=(-0.36, -0.52, 0.92), ra=tool((-0.10, -0.95, -0.30)), re=(-0.9, 0.0, 0.1), rs=(0, -0.05, 0), lp=(0.36, -0.52, 0.92), la=tool((0.10, -0.95, -0.30)), le=(0.9, 0.0, 0.1), ls=(0, -0.05, 0),
          fl=(0.20, -0.34, 0, 0, 10), fr=(-0.20, 0.16, 0, 30, -24)),
        K(1.03, p=(0, -0.12, -0.17), sp=(24, 0, 0), ch=(19, 0, 4), rp=(-0.52, -0.40, 0.70), ra=tool((-0.55, -0.80, -0.40)), lp=(0.52, -0.40, 0.70), la=tool((0.55, -0.80, -0.40))),
        K(1.28, p=(0, -0.02, -0.11), pr=(3, 0, -6), sp=(9, 0, -4), ch=(7, 0, -5), he=(-12, 0, 10), rp=(-0.41, -0.10, 0.62), ra=tool((-0.20, -1, -0.20)), rs=(0, 0, 0), lp=(0.41, -0.12, 0.62), la=tool((0.20, -1, -0.20)), ls=(0, 0, 0), fl=(0.19, -0.23, 0.02, 2, 10), fr=(-0.20, 0.13, 0, 10, -30)),
    ], contact=0.9, tremble=[(0.46, 0.72, 0.6)])

    # two fingers in the mouth, and the bottle calls them over
    move("Paulingo_Whistle", 1.5, X_AIM, [
        K(0.30, p=(0, 0.03, -0.09), pr=(1, 0, 0), sp=(3, 0, 0), ch=(4, 0, 4), ne=(3, 0, 0), he=(2, 0, 0), lp=(0.12, -0.32, 0.96), la=plate(150, 0, -30), le=(0.9, -0.1, -0.4), rp=(-0.56, -0.14, 0.96), ra=tool((-0.60, -0.80, 0.10))),
        K(0.56, p=(0, 0.05, -0.10), sp=(8, 0, 0), ch=(8, 0, 4), ne=(5, 0, 0), he=(8, 0, 0), lp=(0.11, -0.31, 0.93)),
        K(0.70, True, p=(0, 0.05, -0.02), pr=(-4, 0, 0), sp=(-8, 0, 0), ch=(-11, 0, 4), ne=(-4, 0, 0), he=(-10, 0, 0), lp=(0.11, -0.26, 1.03), la=plate(155, 0, -30), rp=(-0.62, -0.06, 1.16), ra=tool((-0.70, -0.40, 0.50)), re=(-0.9, 0.2, -0.5), rs=(0, 0, 0.05), fr=(-0.20, 0.10, 0, 14, -30)),
        K(0.98, p=(0, 0.05, -0.025), sp=(-9, 0, 0), ch=(-12, 0, 3), he=(-12, 0, 0), lp=(0.11, -0.26, 1.02), rp=(-0.60, -0.16, 1.15), ra=tool((-0.50, -0.70, 0.40))),
        # come on, come on
        K(1.14, rp=(-0.52, -0.32, 1.04), ra=tool((-0.10, -0.95, 0.0)), lp=(0.24, -0.38, 0.98), la=plate(120, 0, -20)),
        K(1.30, p=(0, 0.02, -0.06), sp=(3, 0, -4), ch=(2, 0, -5), he=(-8, 0, 10), rs=(0, 0, 0)),
    ], contact=0.7, tremble=[(0.7, 1.0, 1.0)])

    # brakes, looks back at the wet line and drops a light on it without looking
    move("Paulingo_Fuse", 1.1, X_AIM, [
        K(0.18, p=(0.02, 0.06, -0.12), pr=(-2, 0, -20), sp=(0, 0, -12), ch=(-2, 0, -20), ne=(0, 0, 12), he=(-4, 0, 30), rp=(-0.60, -0.02, 0.94), ra=tool((-0.90, -0.30, 0.10)), lp=(0.36, -0.40, 0.92), la=plate(60, 0, -10), fl=(0.20, -0.28, 0, -8, 8)),
        K(0.34, p=(0.01, 0.07, -0.10), rp=(-0.64, 0.05, 1.04), ra=tool((-0.80, 0.30, 0.35)), rs=(0, 0, 0.03)),
        K(0.50, True, p=(-0.03, 0.0, -0.20), pr=(10, -4, -6), sp=(18, -6, -4), ch=(14, -6, -6), he=(-14, 0, 6), rp=(-0.58, -0.30, 0.52), ra=tool((-0.45, -0.75, -0.45)), re=(-0.9, 0.3, 0.3), rs=(-0.02, -0.02, -0.03), lp=(0.54, 0.02, 0.90), la=plate(-10, 0, 30), fl=(0.21, -0.26, 0, 0, 10), fr=(-0.20, 0.16, 0, 20, -28)),
        K(0.62, p=(-0.03, 0.0, -0.21), sp=(20, -6, -4), rp=(-0.58, -0.28, 0.50)),
        K(0.86, p=(0, 0.01, -0.11), pr=(4, 0, -10), sp=(8, 0, -6), ch=(6, 0, -8), he=(-10, 0, 14), rp=(-0.42, -0.08, 0.62), ra=tool((-0.20, -1, -0.15)), rs=(0, 0, 0), lp=(0.46, -0.22, 0.80), la=tool((0.30, -1, 0)), fl=(0.19, -0.20, 0.02, 2, 10), fr=(-0.20, 0.13, 0, 10, -31)),
    ], contact=0.5)

    # a bow for the audience, the can bursts on the floor, gone
    move("Paulingo_Vanish", 0.9, X_AIM, [
        K(0.24, p=(0, 0.03, -0.02), pr=(-4, 0, 0), sp=(-9, 0, 0), ch=(-11, 0, 0), ne=(-2, 0, 0), he=(-4, 0, 0), rp=(-0.48, -0.10, 1.24), ra=tool((-0.10, -0.40, 0.85), (0, 1, 0)), re=(-0.9, 0.1, -0.2), rs=(0, 0, 0.06), lp=(0.62, -0.10, 0.96), la=plate(20, 0, 50)),
        K(0.36, rp=(-0.47, -0.06, 1.26)),
        K(0.50, True, p=(0, -0.05, -0.215), pr=(12, 0, 0), sp=(24, 0, 0), ch=(18, 0, 0), he=(-16, 0, 0), rp=(-0.26, -0.48, 0.54), ra=tool((0, -0.80, -0.55)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.30, -0.38, 0.92), la=plate(110, 0, -70), le=(0.9, 0.1, -0.3), fl=(0.20, -0.22, 0, 0, 12), fr=(-0.20, 0.14, 0, 24, -24)),
        # the arm in front of the face like a stage villain
        K(0.72, p=(0, 0.0, -0.20), sp=(22, 0, 0), ch=(17, 0, -10), he=(-10, 0, 10), rp=(-0.42, -0.24, 0.62), lp=(0.16, -0.36, 1.00), la=plate(100, 0, -85)),
    ], contact=0.5)

    # the sack weighs more than it should: gold. Both hands get it going from behind, it drags him round
    move("Paulingo_Sweep", 1.6, X_AIM, [
        K(0.22, p=(-0.02, 0.03, -0.15), pr=(6, 0, -14), sp=(12, -3, -10), ch=(9, -3, -18), ne=(0, 0, 12), he=(-10, 0, 26), rp=(-0.54, 0.02, 0.66), ra=tool((-0.50, 0.70, -0.45)), re=(-0.9, 0.3, 0.1), lp=(-0.02, -0.36, 0.76), la=plate(60, 0, -60), le=(0.9, -0.1, -0.3)),
        K(0.56, p=(-0.03, 0.09, -0.12), pr=(0, -4, -28), sp=(-2, -4, -16), ch=(-4, -4, -34), ne=(2, 0, 20), he=(-6, 4, 50), rp=(-0.54, 0.20, 0.86), ra=tool((-0.45, 0.88, 0.12)), rs=(0, 0.04, 0.02), lp=(-0.12, -0.36, 0.84), fl=(0.20, -0.26, 0.05, -4, 10)),
        K(0.68, p=(-0.01, 0.02, -0.13), pr=(4, 0, -8), sp=(6, 0, -6), ch=(4, 0, -10), he=(-12, 0, 18), rp=(-0.64, -0.16, 0.88), ra=tool((-0.98, -0.15, 0.05)), lp=(0.18, -0.36, 0.82), fl=(0.20, -0.33, 0.01, -4, 10)),
        K(0.80, True, p=(0.02, -0.08, -0.14), pr=(8, 3, 16), sp=(12, 3, 12), ch=(10, 3, 20), ne=(0, 0, -14), he=(-18, 0, -28), rp=(-0.26, -0.54, 0.86), ra=tool((0.02, -1, -0.02)), re=(-0.9, 0.0, 0.1), rs=(0, -0.04, 0), lp=(0.50, -0.04, 0.80), la=plate(0, 0, 20), le=(0.9, 0.4, -0.1), fr=(-0.20, 0.16, 0, 26, -28)),
        K(0.94, p=(0.05, -0.05, -0.14), pr=(4, 5, 30), sp=(8, 5, 18), ch=(6, 5, 36), he=(-14, 0, -34), rp=(0.18, -0.44, 0.86), ra=tool((0.92, -0.35, 0.0)), re=(-0.8, -0.3, -0.2), lp=(0.58, 0.06, 0.78)),
        # it goes on without him
        K(1.12, p=(0.06, 0.01, -0.15), pr=(5, 6, 24), sp=(12, 4, 14), ch=(9, 4, 26), he=(-10, -4, -20), rp=(0.10, -0.42, 0.66), ra=tool((0.75, 0.05, -0.70)), fl=(0.22, -0.30, 0, 0, 14), fr=(-0.18, 0.06, 0.05, 14, -20)),
        K(1.38, p=(0.01, 0.02, -0.11), pr=(4, 0, -6), sp=(8, 0, -4), ch=(6, 0, -6), he=(-10, 0, 12), rp=(-0.48, -0.16, 0.70), ra=tool((-0.35, -0.50, -0.80)), re=(-0.9, 0.4, -0.3), lp=(0.46, -0.24, 0.80), la=tool((0.30, -1, 0)), fl=(0.19, -0.18, 0.02, 4, 10), fr=(-0.20, 0.12, 0, 6, -32)),
    ], contact=0.8)

    # from under the hoodie; the free hand shows what he wants to see. One, and round once more, two
    def bang(t):
        return [K(t, True, rp=(-0.36, -0.46, 0.97), ra=tool((0.02, -1, -0.02)), p=(0, -0.02, -0.12), sp=(7, 0, 6), ch=(5, 0, 14)),
                K(t + 0.06, p=(0, 0.06, -0.10), sp=(-3, 0, 4), ch=(-6, 0, 6), he=(-2, 0, -12), rp=(-0.42, -0.32, 1.12), ra=tool((-0.05, -0.75, 0.62)), lp=(0.56, -0.18, 1.04)),
                K(t + 0.24, p=(0, 0.02, -0.11), sp=(3, 0, 5), ch=(1, 0, 10), rp=(-0.39, -0.40, 1.03), ra=tool((0.0, -0.96, 0.22)))]
    move("Paulingo_HoldUp", 2.4, X_AIM, [
        K(0.20, p=(0, 0.02, -0.10), sp=(8, 0, -4), ch=(6, 0, -10), rp=(-0.36, 0.02, 0.60), ra=tool((0.10, -0.60, -0.70)), lp=(0.48, -0.28, 0.90), la=plate(100, 0, 0)),
        K(0.46, True, p=(0, -0.02, -0.11), pr=(4, 0, 4), sp=(6, 0, 6), ch=(4, 0, 14), ne=(0, 0, -8), he=(-10, 0, -14), rp=(-0.36, -0.46, 0.98), ra=tool((0.02, -1, 0.0)), re=(-0.9, 0.2, -0.3), lp=(0.54, -0.22, 1.06), la=plate(165, 0, 10), le=(0.9, 0.2, -0.4), fl=(0.20, -0.24, 0, 0, 8), fr=(-0.20, 0.16, 0, 10, -30)),
        # up with them, up
        K(0.62, lp=(0.54, -0.24, 0.96), la=plate(150, 0, 10)), K(0.76, lp=(0.54, -0.20, 1.10), la=plate(170, 0, 10)), K(0.94, p=(0, -0.02, -0.12)),
    ] + bang(1.0) + [K(1.46, p=(0, -0.01, -0.12), sp=(7, 0, 6), ch=(5, 0, 14), he=(-10, 0, -14), rp=(-0.36, -0.46, 0.98), ra=tool((0.02, -1, 0.0)), lp=(0.52, -0.26, 0.98))] + bang(1.7) + [
        K(2.18, p=(0, 0.01, -0.09), pr=(3, 0, -8), sp=(7, 0, -4), ch=(5, 0, -8), ne=(-2, 0, 4), he=(-9, 0, 10), rp=(-0.38, -0.02, 0.64), ra=tool((0.05, -0.70, -0.60)), lp=(0.46, -0.28, 0.86), la=tool((0.30, -1, 0.05)), fl=(0.19, -0.17, 0.01, 2, 10), fr=(-0.20, 0.13, 0, 6, -32)),
    ], contact=1.0)

    # thumb and arm: that way. And now
    move("Paulingo_Signal", 1.4, X_AIM, [
        K(0.26, p=(-0.02, 0.03, -0.11), pr=(2, 0, -10), sp=(8, -2, -8), ch=(7, -2, -14), he=(-6, 0, 16), lp=(0.16, -0.38, 0.86), la=plate(90, 0, -50), le=(0.9, 0.0, -0.3), rp=(-0.50, -0.14, 0.78)),
        K(0.46, p=(-0.02, 0.04, -0.12), ch=(8, -2, -17), lp=(0.12, -0.38, 0.92)),
        K(0.60, True, p=(0.03, 0.02, -0.03), pr=(-3, 3, 8), sp=(-6, 4, 8), ch=(-9, 4, 16), ne=(-2, 0, -6), he=(-8, 0, 20), lp=(0.68, -0.06, 1.16), la=plate(130, 0, 70), le=(0.9, 0.2, -0.4), ls=(0.01, 0, 0.05), rp=(-0.58, -0.04, 0.86), ra=tool((-0.60, -0.70, 0.0)), fl=(0.21, -0.16, 0, 0, 24)),
        K(0.72, p=(0.03, 0.02, -0.04), lp=(0.69, -0.05, 1.12)),
        K(1.02, p=(0.03, 0.02, -0.04), sp=(-6, 4, 8), ch=(-9, 4, 14), he=(-8, 0, 10), lp=(0.68, -0.08, 1.14), la=plate(130, 0, 70), rp=(-0.58, -0.06, 0.88)),
        K(1.22, lp=(0.54, -0.22, 0.96), la=plate(90, 0, 20), ls=(0, 0, 0)),
    ], contact=0.6)

    # the last bottle is for himself
    move("Paulingo_Burst", 1.5, X_AIM, [
        K(0.24, p=(0, 0.03, -0.05), pr=(-3, 0, 0), sp=(-5, 0, 0), ch=(-7, 0, 0), ne=(-2, 0, 0), he=(-6, 0, 0), rp=(-0.46, -0.24, 1.14), ra=tool((-0.20, -0.95, 0.15)), re=(-0.9, 0.2, -0.4), lp=(0.54, -0.20, 0.82), la=plate(30, 0, 30)),
        # cheers
        K(0.44, rp=(-0.44, -0.30, 1.20), ra=tool((-0.10, -0.95, 0.10)), rs=(0, 0, 0.05), he=(-10, 0, 8)),
        K(0.72, p=(0, 0.04, -0.03), sp=(-9, 0, 0), ch=(-12, 0, 0), he=(-16, 0, 0), rp=(-0.26, -0.06, 1.38), ra=tool((0.30, -0.80, 0.0), (0.45, 0, -0.9)), re=(-0.9, 0, -0.1), rs=(0.02, 0, 0.09), lp=(0.58, -0.14, 0.90)),
        K(0.90, True, p=(0, 0.0, -0.17), pr=(6, 0, 0), sp=(18, 0, 0), ch=(16, 0, 0), ne=(6, 0, 0), he=(12, 0, 0), rp=(-0.22, -0.10, 1.18), ra=tool((0.40, -0.80, -0.10), (0.3, 0, -0.9)), rs=(0, 0, 0.05), lp=(0.36, -0.36, 0.80), la=plate(70, 0, -40)),
        # and up in flames
        K(1.06, True, p=(0, 0.04, -0.02), pr=(-5, 0, 0), sp=(-12, 0, 0), ch=(-15, 0, 0), ne=(-5, 0, 0), he=(-16, 0, 0), rp=(-0.66, -0.08, 1.02), ra=tool((-0.90, -0.30, -0.20)), re=(-0.9, 0.2, -0.2), rs=(0, 0, 0.03), lp=(0.66, -0.10, 1.02), la=plate(-140, 0, 40), le=(0.9, 0.2, -0.3), fl=(0.23, -0.14, 0, 0, 18), fr=(-0.23, 0.10, 0, 0, -28)),
        K(1.32, sp=(-13, 0, 0), ch=(-16, 0, 0), rp=(-0.66, -0.08, 1.00), lp=(0.66, -0.10, 1.00)),
    ], contact=0.9, tremble=[(1.06, 1.42, 2.0)])

    # the whole crate, out of the knees and straight up
    grip = dict(ra=tool((0, -1, 0)), la=tool((0, -1, 0)))
    move("Paulingo_Crate", 1.6, X_AIM, [
        K(0.26, p=(0, 0.02, -0.225), pr=(14, 0, 0), sp=(26, 0, 0), ch=(18, 0, 0), ne=(0, 0, 0), he=(-24, 0, 0), rp=(-0.264, -0.46, 0.44), re=(-0.9, 0.4, 0.2), lp=(0.264, -0.46, 0.44), le=(0.9, 0.4, 0.2), fl=(0.22, -0.16, 0, 0, 12), fr=(-0.22, 0.10, 0, 14, -20), **grip),
        K(0.50, p=(0, 0.05, -0.12), pr=(2, 0, 0), sp=(2, 0, 0), ch=(0, 0, 0), he=(-10, 0, 0), rp=(-0.264, -0.38, 0.84), lp=(0.264, -0.38, 0.84), **grip),
        K(0.70, p=(0, 0.04, -0.20), pr=(6, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), he=(-22, 0, 0), rp=(-0.264, -0.38, 0.74), lp=(0.264, -0.38, 0.74), **grip),
        K(0.90, True, p=(0, 0.02, 0.045), pr=(-3, 0, 0), sp=(-8, 0, 0), ch=(-9, 0, 0), ne=(-6, 0, 0), he=(-20, 0, 0), rp=(-0.264, -0.22, 1.32), re=(-0.9, 0.1, -0.2), rs=(0, 0, 0.07), lp=(0.264, -0.22, 1.32), le=(0.9, 0.1, -0.2), ls=(0, 0, 0.07), fl=(0.21, -0.14, 0.0, 34, 12), fr=(-0.21, 0.08, 0.0, 34, -18), **grip),
        K(1.04, p=(0, 0.02, 0.02), sp=(-9, 0, 0), ch=(-11, 0, 0), he=(-24, 0, 0), rp=(-0.42, -0.14, 1.28), ra=tool((-0.40, -0.40, 0.80)), lp=(0.42, -0.14, 1.28), la=tool((0.40, -0.40, 0.80)), fl=(0.21, -0.14, 0.0, 10, 12), fr=(-0.21, 0.08, 0.0, 16, -18)),
        K(1.32, p=(0, 0.02, -0.10), pr=(3, 0, -6), sp=(4, 0, -4), ch=(2, 0, -4), he=(-16, 0, 8), rs=(0, 0, 0), ls=(0, 0, 0), fl=(0.20, -0.14, 0, 0, 11), fr=(-0.20, 0.12, 0, 6, -28)),
    ], contact=0.9)

    # his own fire. He dances out of it, hits at his sleeves, and stands there bent over, smoking
    beat = []
    for i in range(6):
        t = 0.86 + 0.46 * i
        a = i % 2 == 0
        k = 1.0 if i < 3 else 0.6
        beat.append(K(t, p=(0.03 if a else -0.03, 0.02, -0.17 - 0.006 * i), pr=(6, 0, 0), sp=(22, 5 if a else -5, 0), ch=(17, 4 if a else -4, 14 * k if a else -14 * k), ne=(6, 0, 0), he=(6, 8 if a else -8, 16 if a else -16),
                      rp=(-0.02, -0.38, 0.80) if a else (-0.46, -0.30, 0.76), ra=tool((0.85, -0.45, -0.1)) if a else tool((-0.20, -1, 0)), lp=(0.44, -0.30, 0.80) if a else (0.04, -0.38, 0.78), la=tool((0.20, -1, 0)) if a else tool((-0.85, -0.45, -0.1)),
                      fl=(0.21, -0.14, 0.05 * k if a else 0, 4, 12), fr=(-0.21, 0.12, 0 if a else 0.05 * k, 6, -26)))
    move("Paulingo_Stun", 4.0, X_AIM, [
        K(0.06, True, p=(0, 0.06, -0.04), pr=(-4, 0, 0), sp=(-10, 0, 4), ch=(-13, 0, 8), ne=(-6, 0, 0), he=(-14, 0, -8), rp=(-0.66, -0.06, 1.04), ra=tool((-0.80, -0.20, 0.50)), re=(-0.9, 0.2, -0.2), lp=(0.64, -0.12, 1.00), la=plate(-140, 0, 40), le=(0.9, 0.2, -0.3)),
        K(0.26, p=(0.02, 0.09, -0.12), sp=(-4, 5, 0), ch=(-6, 5, -10), he=(-4, 6, 10), rp=(-0.64, -0.14, 1.12), ra=tool((-0.60, -0.40, 0.65)), lp=(0.60, -0.18, 0.92), fl=(0.22, -0.10, 0.10, 14, 14), fr=(-0.21, 0.18, 0, 4, -28)),
        K(0.52, p=(-0.03, 0.05, -0.13), sp=(8, -5, 0), ch=(6, -5, 8), he=(0, -6, -10), rp=(-0.58, -0.26, 0.98), lp=(0.56, -0.24, 0.96), fl=(0.22, -0.16, 0, 0, 12), fr=(-0.22, 0.10, 0.10, 14, -24)),
    ] + beat + [
        # coughs, straightens up, as if nothing had happened
        K(3.42, p=(0, 0.02, -0.18), sp=(24, 0, 0), ch=(20, 0, 0), ne=(8, 0, 0), he=(12, 0, 0), rp=(-0.36, -0.32, 0.60), ra=tool((-0.10, -0.90, -0.30)), lp=(0.10, -0.32, 0.92), la=plate(140, 0, -40), fl=(0.21, -0.14, 0, 0, 12), fr=(-0.21, 0.12, 0, 6, -28)),
        K(3.62, p=(0, 0.02, -0.12), sp=(12, 0, -3), ch=(10, 0, -4), ne=(2, 0, 4), he=(-4, 0, 8), rp=(-0.42, -0.10, 0.62), ra=tool((-0.20, -1, -0.10)), lp=(0.36, -0.34, 0.80), la=tool((0.10, -1, 0))),
    ], contact=0.06, tremble=[(0.06, 0.50, 2.2)])

    roar("Paulingo_Roar", 1.3, X_AIM,
         low=dict(lp=(0.34, -0.38, 0.70), la=tool((0, -1, 0)), rp=(-0.34, -0.38, 0.70), ra=tool((0, -1, 0))),
         wide=dict(lp=(0.66, -0.14, 1.06), la=tool((0.80, -0.50, 0.30)), le=(0.9, 0.2, -0.3), rp=(-0.66, -0.14, 1.08), ra=tool((-0.80, -0.50, 0.30)), re=(-0.9, 0.2, -0.3)))
    # 65 and 30 %: a bottle between his own feet, and he comes up out of the flames
    move("Paulingo_Rage", 1.5, X_AIM, [
        K(0.18, p=(0, 0.05, 0.0), pr=(-5, 0, 0), sp=(-11, 0, 0), ch=(-13, 0, -4), he=(0, 0, 0), rp=(-0.40, -0.08, 1.30), ra=tool((-0.10, -0.70, 0.50)), re=(-0.9, 0.1, -0.2), rs=(0, 0, 0.07), lp=(0.54, -0.18, 0.98), la=plate(40, 0, 30)),
        K(0.36, True, p=(0, -0.05, -0.215), pr=(12, 0, 0), sp=(25, 0, 0), ch=(19, 0, 0), he=(-10, 0, 0), rp=(-0.28, -0.46, 0.52), ra=tool((0, -0.80, -0.50)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.42, -0.30, 0.66), la=plate(60, 0, 0), fl=(0.22, -0.22, 0, 0, 12)),
        K(0.52, p=(0, -0.04, -0.22), sp=(28, 0, 0), ch=(22, 0, 0), ne=(8, 0, 0), he=(14, 0, 0), rp=(-0.34, -0.38, 0.56), lp=(0.36, -0.36, 0.60)),
        K(0.84, True, p=(0, 0.05, -0.01), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-17, 0, 0), ne=(-6, 0, 0), he=(-16, 0, 0), rp=(-0.66, -0.12, 1.08), ra=tool((-0.80, -0.30, 0.50)), re=(-0.9, 0.2, -0.3), lp=(0.66, -0.12, 1.08), la=tool((0.80, -0.30, 0.50)), le=(0.9, 0.2, -0.3)),
        K(1.18, p=(0, 0.05, -0.02), sp=(-15, 0, 0), ch=(-18, 0, 0), he=(-18, 0, 0), rp=(-0.66, -0.12, 1.05), lp=(0.66, -0.12, 1.05), fl=(0.21, -0.18, 0, 0, 12)),
    ], contact=0.36, tremble=[(0.52, 0.82, 1.2), (0.84, 1.24, 1.6)])

    hit("Paulingo_Hit", X_AIM, dict(rp=(-0.60, -0.04, 0.96), ra=tool((-0.60, -0.70, 0.30)), lp=(0.58, -0.18, 0.92), la=tool((0.50, -0.80, 0.20))))

    # the fire is out. He sits down like somebody who has walked for a very long time, and takes the mask off
    sit = dict(fl=(0.20, -0.42, 0, 0, 14), fr=(-0.21, -0.36, 0, 0, -20))
    move("Paulingo_Death", 2.5, X_AIM, [
        K(0.12, p=(0, 0.07, -0.07), pr=(-4, 0, -6), sp=(-12, -3, -4), ch=(-15, -3, -6), he=(-10, 0, 4), rp=(-0.60, -0.08, 0.98), ra=tool((-0.60, -0.70, 0.30)), lp=(0.58, -0.18, 0.92)),
        K(0.42, p=(0.01, 0.05, -0.14), pr=(4, 0, -2), sp=(16, 3, 0), ch=(14, 3, 0), ne=(5, 0, 0), he=(10, 0, 0), fl=(0.20, -0.22, 0.03, 0, 14), fr=(-0.21, -0.02, 0, 0, -22), rp=(-0.46, -0.18, 0.60), ra=tool((-0.10, -0.60, -0.70)), lp=(0.46, -0.20, 0.62), la=tool((0.10, -0.60, -0.70))),
        K(0.86, True, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(14, 0, 0), ch=(11, 0, 0), ne=(6, 0, 0), he=(10, 0, 0), rp=(-0.44, -0.10, 0.32), ra=tool((-0.20, -0.90, -0.30)), re=(-0.9, 0.4, 0.2), lp=(0.42, -0.18, 0.42), la=tool((0.10, -1, 0)), le=(0.9, 0.4, 0.2), **sit),
        K(0.94, p=(0, 0.14, -0.43), sp=(19, 0, 0), ch=(15, 0, 0), he=(14, 0, 0)),
        # the wool
        K(1.24, sp=(8, 0, 0), ch=(6, 0, 0), ne=(6, 0, 0), he=(8, 0, 0), lp=(0.18, -0.02, 0.80), la=tool((-0.10, -1, 0.0)), le=(1, 0.0, 0.1), ls=(0, 0, 0.05)),
        K(1.42, sp=(8, 0, 0), ch=(6, 0, 0), ne=(6, 0, 0), he=(8, 0, 0), lp=(0.18, -0.02, 0.81), la=tool((-0.10, -1, 0.0)), le=(1, 0.0, 0.1), ls=(0, 0, 0.05)),
        K(1.62, he=(-2, 0, 0), lp=(0.32, -0.22, 0.90), la=tool((0.0, -1, 0.10)), ls=(0, 0, 0.05)),
        K(2.02, sp=(16, 0, 0), ch=(12, 0, 4), ne=(8, 0, 4), he=(18, 0, 8), lp=(0.30, -0.42, 0.52), la=tool((-0.30, -1, 0.20)), ls=(0, 0, 0), le=(0.9, 0.3, 0.1)),
        # across there it would have been free
        K(2.36, sp=(8, 0, 0), ch=(5, 0, 2), ne=(-3, 0, 2), he=(-14, 0, 2)),
        K(2.50, p=(0, 0.14, -0.44), pr=(-4, 0, 0), sp=(8, 0, 0), ch=(5, 0, 2), ne=(-3, 0, 2), he=(-16, 0, 0), rp=(-0.44, -0.10, 0.325), lp=(0.30, -0.42, 0.515), la=tool((-0.30, -1, 0.20)), **sit),
    ], back=False, ground=True)


# ---------------- The Dschungelmungel of Rust Harbor: bare hands like hams, moves like the biggest animal of the forest, and is a cook ----------------

def fist(x=0.0, y=0.0):
    """A fist that hangs down, its knuckles pushed to x and y."""
    return tool((x, y, -1), (0, -1, 0))


def high(x=0.0, y=0.0):
    return tool((x, y, 1), (0, 1, 0))


M_AIM = on(REST, p=(0, 0, -0.115), pr=(8, 0, 0), sp=(13, 0, 0), ch=(9, 0, 0), ne=(-6, 0, 0), he=(-18, 0, 0),
           fl=(0.24, -0.08, 0, 0, 24), fr=(-0.24, 0.08, 0, 0, -28),
           rp=(-0.54, -0.28, 0.52), ra=fist(-0.15, -0.35), re=(-0.9, 0.4, 0.0), lp=(0.54, -0.30, 0.54), la=fist(0.15, -0.35), le=(0.9, 0.4, 0.0))
M_IDLE = on(M_AIM, p=(0.02, 0, -0.050), pr=(0, 2, 0), sp=(5, -1, 0), ch=(3, -1, 0), ne=(2, 0, 0), he=(-4, 0, 0), fl=(0.21, -0.03, 0, 0, 20), fr=(-0.21, 0.03, 0, 0, -22),
            rp=(-0.50, -0.10, 0.54), ra=fist(-0.05, -0.15), lp=(0.50, -0.10, 0.54), la=fist(0.05, -0.15))
M_CARRY = on(M_AIM, p=(0, 0, -0.085), pr=(6, 0, 0), sp=(11, 0, 0), ch=(8, 0, 0), he=(-16, 0, 0), rp=(-0.54, -0.18, 0.54), lp=(0.54, -0.18, 0.54))
# four feet
M_RUN = on(M_AIM, p=(0, 0.10, -0.115), pr=(34, 0, 0), sp=(26, 0, 0), ch=(12, 0, 0), ne=(-24, 0, 0), he=(-42, 0, 0), rp=(-0.34, -0.44, 0.12), ra=fist(0, -0.1), re=(-0.9, 0.5, 0.2), lp=(0.34, -0.44, 0.12), la=fist(0, -0.1), le=(0.9, 0.5, 0.2))
# arms over the head, on a liana
M_HANG = dict(rp=(-0.10, -0.10, 1.40), ra=high(0.05), re=(-0.9, -0.2, 0.0), rs=(0.03, 0, 0.09), lp=(0.12, -0.12, 1.28), la=high(-0.05), le=(0.9, -0.2, 0.0), ls=(-0.03, 0, 0.09))
FREE = dict(rs=(0, 0, 0), ls=(0, 0, 0))
MUNGEL_MASK_OFF = 1.42


def mungel_at(name, t):
    """What is in his hands (MungelOutfit.cs)."""
    if name == "Dschungelmungel_Throw":
        return ("gun",) if 0.16 <= t < 0.70 else ()
    return ("mask_held",) if name == "Dschungelmungel_Death" and t >= MUNGEL_MASK_OFF else ()


def dschungelmungel():
    def stand(v, w):
        # breathes like a bellows, listens to the parrot on his left shoulder
        b, s = math.sin(2 * w), math.sin(w)
        inc(v, "p", 0.022 * s, 0, 0.008 * b)
        inc(v, "pr", 0, 2.0 * s, 0)
        inc(v, "sp", 1.8 * b, 1.4 * s, 0)
        inc(v, "ch", -4.0 * b, 0, 2.0 * s)
        inc(v, "he", 2.0 * b, 6 * max(0.0, s), 16 * s)
        inc(v, "rp", 0.010 * s, 0, 0.014 * b)
        inc(v, "lp", 0.010 * s, 0, 0.014 * b)
        inc(v, "rs", 0, 0, 0.018 * b)
        inc(v, "ls", 0, 0, 0.018 * b)
    loop("Dschungelmungel_Idle", 4.4, M_IDLE, stand)

    def ready(v, w):
        # from one leg to the other, the fists almost on the ground
        b, s = math.sin(2 * w), math.sin(w)
        inc(v, "p", 0.045 * s, 0, 0.014 * b)
        inc(v, "pr", 0, 4.0 * s, 0)
        inc(v, "sp", 2.0 * b, 2.5 * s, 0)
        inc(v, "ch", -3.0 * b, 1.5 * s, 4.0 * s)
        inc(v, "he", 1.5 * b, -4.0 * s, -4.0 * s)
        inc(v, "rp", 0.020 * s, 0.020 * b, 0.040 * s)
        inc(v, "lp", 0.020 * s, -0.020 * b, -0.040 * s)
    loop("Dschungelmungel_Aim", 1.8, M_AIM, ready)

    walk("Dschungelmungel_Walk", M_CARRY, dict(fa=0.215, fb=-0.315, duty=0.53, lift=0.085, drop=0.085, bob=0.024, low=0.07, strike=-8.0, off=38.0,
                                               sway=0.060, roll=10.0, hips=9.0, chest=15.0, wide=0.180, toes=16, swing=dict(rp=0.13, lp=0.13)))

    # a gallop: the fists reach out and pull the ground under him, the feet land behind them
    G = dict(fa=0.10, fb=-0.40, duty=0.30, lift=0.13, strike=8.0, off=52.0)
    CYCLES["Dschungelmungel_Run"] = (G["fa"] - G["fb"]) / G["duty"]

    def gallop(v, w):
        u = w / (2 * math.pi)
        c, s = math.cos(w), math.sin(w)
        inc(v, "p", 0, 0.020 * s, 0.035 * math.cos(w - 0.9))
        inc(v, "pr", 9 * c, 0, 0)
        inc(v, "sp", -12 * c, 0, 0)
        inc(v, "ch", -5 * c, 0, 4 * s)
        inc(v, "he", 7 * c, 0, -3 * s)
        for ch, sx, off in (("fl", 1, 0.50), ("fr", -1, 0.60)):
            f, z, pitch = ca.foot_path(u + off, G)
            v[ch] = [sx * 0.20, 0.10 - f, z - ca.planted(0.0, pitch)[1], pitch, sx * 10]
        for ch, tw, sx, off in (("rp", "ra", -1, 0.0), ("lp", "la", 1, 0.10)):
            q = (u + off) % 1.0
            if q < G["duty"]:
                k = q / G["duty"]
                y, z = -0.62 + 0.50 * k, 0.075
            else:
                k = (q - G["duty"]) / (1 - G["duty"])
                y, z = -0.12 - 0.50 * (k * k * (3 - 2 * k)), 0.075 + 0.17 * math.sin(math.pi * k)
            v[ch] = [sx * 0.33, y, z]
            v[tw] = list(fist(0, -0.25 if y < -0.4 else 0.25 * (y + 0.4) * 3))
    loop("Dschungelmungel_Run", 0.6, M_RUN, gallop)

    # drums on his chest and paws the ground: here he comes
    def paw(v, w):
        s = math.sin(2 * w)
        inc(v, "p", 0.02 * math.sin(w), 0.02 * s, 0.012 * s)
        inc(v, "ch", 0, 0, 7 * math.sin(2 * w))
        inc(v, "he", 0, 0, -6 * math.sin(2 * w))
        for ch, sx, k in (("rp", -1, max(0.0, s)), ("lp", 1, max(0.0, -s))):
            v[ch] = [sx * (0.15 + 0.20 * k), -0.40 - 0.10 * k, 0.70 + 0.08 * k]
        u = (w / (2 * math.pi)) % 1.0
        k = math.sin(math.pi * min(1.0, u / 0.6)) if u < 0.6 else 0.0
        v["fr"] = [-0.22, 0.02 + 0.30 * (0.5 - 0.5 * math.cos(2 * math.pi * u)), 0.055 * k, 26 * (0.5 - 0.5 * math.cos(2 * math.pi * u)), -14]
    loop("Dschungelmungel_Warn", 0.9, on(M_AIM, p=(0, 0.02, -0.165), pr=(16, 0, 0), sp=(22, 0, 0), ch=(12, 0, 0), ne=(-12, 0, 0), he=(-34, 0, 0), fl=(0.24, -0.16, 0, 0, 16),
                                         ra=tool((0.92, 0.35, 0.1)), re=(-0.9, 0.2, 0.3), la=tool((-0.92, 0.35, 0.1)), le=(0.9, 0.2, 0.3)), paw)

    # nuts out of the net, both arms behind him, and all of them over the top
    move("Dschungelmungel_Throw", 1.5, M_AIM, [
        K(0.16, p=(0, 0.02, -0.17), pr=(12, 0, 0), sp=(20, 0, 0), ch=(14, 0, 0), he=(-26, 0, 0), rp=(-0.42, -0.02, 0.48), ra=fist(0.1, 0.1), lp=(0.42, -0.02, 0.48), la=fist(-0.1, 0.1)),
        K(0.42, p=(0, 0.07, -0.04), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-14, 0, 0), ne=(0, 0, 0), he=(4, 0, 0), rp=(-0.34, 0.04, 1.27), ra=high(0, 0.6), re=(-0.9, -0.2, 0.2), rs=(0, 0, 0.06), lp=(0.34, 0.04, 1.27), la=high(0, 0.6), le=(0.9, -0.2, 0.2), ls=(0, 0, 0.06),
          fl=(0.22, -0.24, 0.09, -6, 14)),
        K(0.56, p=(0, 0.09, -0.04), pr=(-8, 0, 0), sp=(-17, 0, 0), ch=(-17, 0, 0), he=(8, 0, 0), rp=(-0.32, 0.12, 1.26), lp=(0.32, 0.12, 1.26), fl=(0.22, -0.30, 0.12, -10, 12)),
        K(0.70, True, p=(0, -0.08, -0.15), pr=(14, 0, 0), sp=(22, 0, 0), ch=(18, 0, 0), ne=(-4, 0, 0), he=(-30, 0, 0), rp=(-0.26, -0.54, 0.98), ra=tool((0, -1, 0.1)), re=(-0.9, 0.1, 0.2), rs=(0, -0.05, 0), lp=(0.26, -0.54, 0.98), la=tool((0, -1, 0.1)), le=(0.9, 0.1, 0.2), ls=(0, -0.05, 0),
          fl=(0.23, -0.32, 0, 0, 14), fr=(-0.22, 0.16, 0, 26, -24)),
        K(0.84, p=(0, -0.10, -0.18), sp=(28, 0, 0), ch=(22, 0, 0), rp=(-0.32, -0.50, 0.52), ra=fist(0, -0.5), lp=(0.32, -0.50, 0.52), la=fist(0, -0.5)),
        K(1.16, p=(0, -0.02, -0.13), pr=(9, 0, 0), sp=(16, 0, 0), ch=(11, 0, 0), he=(-20, 0, 0), fl=(0.24, -0.18, 0.03, 4, 20), fr=(-0.24, 0.10, 0, 6, -28), re=(-0.9, 0.4, 0.0), le=(0.9, 0.4, 0.0), **FREE),
    ], contact=0.7, tremble=[(0.40, 0.58, 0.8)])

    # up into the lianas: leaves the ground at 0.35, holds one at 1.05, lets go of the tree at 2.25, stamps at 3.25 (MungelMath.Swing...)
    legs = lambda y, z, p=30: dict(fl=(0.15, y, z, p, 10), fr=(-0.15, y + 0.05, z + 0.03, p + 6, -10))
    move("Dschungelmungel_Swing", 4.0, M_AIM, [
        K(0.24, p=(0, 0.02, -0.23), pr=(16, 0, 0), sp=(28, 0, 0), ch=(18, 0, 0), he=(-40, 0, 0), rp=(-0.46, 0.06, 0.42), ra=fist(0, 0.4), lp=(0.46, 0.06, 0.42), la=fist(0, 0.4), fl=(0.22, -0.12, 0, 0, 16), fr=(-0.22, 0.10, 0, 12, -20)),
        K(0.40, p=(0, 0, 0.06), pr=(0, 0, 0), sp=(-8, 0, 0), ch=(-8, 0, 0), ne=(0, 0, 0), he=(-10, 0, 0), rp=(-0.30, -0.16, 1.34), ra=high(), lp=(0.30, -0.16, 1.34), la=high(), rs=(0, 0, 0.07), ls=(0, 0, 0.07), **legs(0.14, 0.10, 48)),
        K(0.78, p=(0, 0, 0.03), pr=(8, 0, 0), sp=(4, 0, 0), ch=(0, 0, 0), he=(-10, 0, 0), rp=(-0.26, -0.20, 1.32), lp=(0.26, -0.22, 1.30), **legs(-0.14, 0.24, 20)),
        K(1.05, True, p=(0, 0, 0.0), pr=(-6, 0, 0), sp=(-6, 0, 0), ch=(-4, 0, 0), ne=(0, 0, 0), he=(-6, 0, 0), **M_HANG, **legs(0.16, 0.12, 50)),
        K(1.30, pr=(-2, 4, 6), he=(-8, 0, 10), **legs(-0.04, 0.16, 36)),
        # one arm out: he enjoys this
        K(1.70, pr=(-4, -5, -8), sp=(-6, -4, 0), he=(-10, 0, -14), lp=(0.62, -0.16, 1.06), la=tool((0.9, -0.2, 0.4)), ls=(0, 0, 0.03), **legs(0.08, 0.14, 44)),
        K(2.10, pr=(12, 0, 0), sp=(10, 0, 0), ch=(4, 0, 0), he=(-20, 0, 0), lp=(0.12, -0.12, 1.28), la=high(-0.05), ls=(-0.03, 0, 0.09), **legs(0.22, 0.18, 56)),
        # feet first
        K(2.55, pr=(-22, 0, 0), sp=(-4, 0, 0), ch=(4, 0, 0), he=(6, 0, 0), fl=(0.16, -0.46, 0.34, -30, 8), fr=(-0.16, -0.42, 0.30, -30, -8)),
        K(2.95, pr=(-18, 0, 0), sp=(2, 0, 0), ch=(6, 0, 0), he=(0, 0, 0), fl=(0.18, -0.46, 0.30, -26, 10), fr=(-0.18, -0.42, 0.28, -26, -10), **M_HANG),
        K(3.10, p=(0, 0, 0.02), pr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), rp=(-0.36, -0.14, 1.26), ra=high(), lp=(0.36, -0.14, 1.26), la=high(), fl=(0.20, -0.26, 0.16, -6, 12), fr=(-0.20, 0.04, 0.16, 6, -16)),
        K(3.25, True, p=(0, -0.03, -0.235), pr=(16, 0, 0), sp=(28, 0, 0), ch=(20, 0, 0), ne=(-6, 0, 0), he=(-38, 0, 0), rp=(-0.36, -0.44, 0.14), ra=fist(0, -0.1), re=(-0.9, 0.3, 0.3), lp=(0.36, -0.44, 0.14), la=fist(0, -0.1), le=(0.9, 0.3, 0.3), rs=(0, -0.02, -0.02), ls=(0, -0.02, -0.02),
          fl=(0.26, -0.20, 0, 0, 20), fr=(-0.26, 0.08, 0, 10, -26)),
        K(3.36, p=(0, -0.03, -0.245), sp=(31, 0, 0), ch=(22, 0, 0)),
        K(3.62, p=(0, -0.02, -0.20), sp=(24, 0, 0), ch=(16, 0, 0), he=(-32, 0, 0), rp=(-0.40, -0.40, 0.24), lp=(0.40, -0.40, 0.24), **FREE),
    ], contact=3.25, tremble=[(3.25, 3.5, 2.0)])

    # four beats, every one with the whole body: 0.9, 1.45, 2.0, 2.55
    def drum(t, right):
        a, b = ("rp", "ra", "rs"), ("lp", "la", "ls")
        s = -1
        if not right:
            a, b, s = b, a, 1
        inward = tool((-s * 0.92, 0.35, 0.1))
        up = {a[0]: (s * 0.58, -0.16, 1.10), a[1]: tool((s * 0.55, -0.2, 0.8)), a[2]: (0, 0, 0.05), b[0]: (-s * 0.17, -0.33, 0.86)}
        down = {a[0]: (s * 0.15, -0.32, 0.88), a[1]: inward, a[2]: (0, 0, 0), b[0]: (-s * 0.46, -0.28, 0.98), b[1]: tool((s * -0.55, -0.3, 0.7))}
        return [K(t - 0.24, p=(s * -0.03, 0.05, -0.05), pr=(-4, s * -4, 0), sp=(-9, 0, 0), ch=(-11, 0, s * -12), ne=(-4, 0, 0), he=(-6, 0, s * 10), fl=(0.25, -0.08, 0.07 if not right else 0, 0, 22), fr=(-0.25, 0.08, 0.07 if right else 0, 0, -26), **up),
                K(t, True, p=(s * 0.02, 0.0, -0.15), pr=(6, 0, 0), sp=(6, 0, 0), ch=(3, 0, s * 8), he=(-20, 0, s * -6), fl=(0.25, -0.08, 0, 0, 22), fr=(-0.25, 0.08, 0, 0, -26), **down)]
    move("Dschungelmungel_Drum", 3.4, M_AIM, [
        K(0.36, p=(0, 0.05, -0.02), pr=(-6, 0, 0), sp=(-12, 0, 0), ch=(-14, 0, 0), ne=(-6, 0, 0), he=(-12, 0, 0), rp=(-0.66, -0.10, 1.04), ra=tool((-0.8, -0.2, 0.5)), re=(-0.9, 0.2, -0.2), lp=(0.66, -0.10, 1.04), la=tool((0.8, -0.2, 0.5)), le=(0.9, 0.2, -0.2)),
    ] + drum(0.9, True) + drum(1.45, False) + drum(2.0, True) + drum(2.55, False) + [
        K(2.86, p=(0, 0.04, -0.06), pr=(-2, 0, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), he=(-12, 0, 0), rp=(-0.62, -0.20, 0.90), ra=tool((-0.6, -0.5, 0.2)), lp=(0.62, -0.20, 0.90), la=tool((0.6, -0.5, 0.2)), **FREE),
    ], contact=0.9, tremble=[(0.9, 1.1, 1.2), (1.45, 1.65, 1.2), (2.0, 2.2, 1.2), (2.55, 2.8, 1.6)])

    # the fist into the ground up to the wrist, and he feels for something down there
    move("Dschungelmungel_Pound", 1.7, M_AIM, [
        K(0.30, p=(0.02, 0.05, -0.05), pr=(-4, 0, -12), sp=(-10, 0, -8), ch=(-12, 0, -16), ne=(0, 0, 6), he=(0, 0, 22), rp=(-0.50, 0.06, 1.22), ra=high(-0.3, 0.4), re=(-0.9, 0.1, 0.2), rs=(0, 0, 0.07), lp=(0.50, -0.34, 0.80), la=tool((0.2, -1, 0.1)), fl=(0.23, -0.18, 0.05, 0, 16)),
        K(0.68, p=(0.02, 0.09, -0.03), pr=(-7, 0, -16), sp=(-14, 0, -10), ch=(-15, 0, -20), he=(4, 0, 28), rp=(-0.46, 0.12, 1.25), lp=(0.46, -0.40, 0.84), fl=(0.23, -0.30, 0.13, -8, 12)),
        K(0.90, True, p=(0, -0.10, -0.235), pr=(20, 0, 6), sp=(32, 0, 6), ch=(24, 0, 10), ne=(-6, 0, -4), he=(-42, 0, -10), rp=(-0.12, -0.56, 0.05), ra=fist(0.1, -0.15), re=(-0.9, 0.2, 0.3), rs=(0, -0.05, -0.03), lp=(0.52, -0.16, 0.66), la=fist(0.4, -0.2), fl=(0.25, -0.32, 0, 0, 16), fr=(-0.24, 0.16, 0, 28, -24)),
        K(1.00, p=(0, -0.10, -0.245), sp=(35, 0, 6), rp=(-0.12, -0.56, 0.035)),
        K(1.28, p=(0, -0.09, -0.235), sp=(33, 0, 2), ch=(24, 0, 4), rp=(-0.10, -0.56, 0.045), fl=(0.25, -0.32, 0, 0, 16)),
        K(1.48, p=(0, 0, -0.16), pr=(11, 0, 0), sp=(17, 0, 0), ch=(12, 0, 0), he=(-22, 0, 0), rp=(-0.46, -0.36, 0.44), fl=(0.24, -0.18, 0.03, 4, 20), fr=(-0.24, 0.10, 0, 6, -28), **FREE),
    ], contact=0.9, tremble=[(0.92, 1.30, 1.6)])

    # peels out of the apron, a turn like a ball of the ship's cooks, whoops
    move("Dschungelmungel_Spin", 1.5, M_AIM, [
        K(0.18, p=(0, 0.02, -0.17), pr=(12, 0, 0), sp=(20, 0, 0), ch=(12, 0, 0), he=(-16, 0, 0), rp=(-0.16, -0.36, 0.52), ra=fist(0.3, 0), lp=(0.16, -0.38, 0.52), la=fist(-0.3, 0)),
        K(0.48, p=(-0.05, 0.02, -0.12), pr=(3, -4, -34), sp=(2, 0, -16), ch=(0, 0, -30), ne=(0, 0, 14), he=(-8, 0, 40), rp=(-0.58, 0.18, 0.92), ra=tool((-0.7, 0.7, 0)), lp=(0.16, -0.46, 0.88), la=tool((-0.7, -0.7, 0)), fl=(0.22, -0.16, 0, 24, -10), fr=(-0.24, 0.06, 0, 0, -44)),
        K(0.80, True, p=(0.05, -0.02, -0.12), pr=(3, 4, 40), sp=(4, 0, 18), ch=(0, 0, 34), ne=(0, 0, -14), he=(-10, 0, -44), rp=(-0.10, -0.56, 0.92), ra=tool((0.6, -0.8, 0.1)), rs=(0, -0.04, 0), lp=(0.60, 0.16, 0.94), la=tool((0.7, 0.7, 0)), fl=(0.24, -0.10, 0, 0, 50), fr=(-0.20, 0.10, 0.04, 34, 14)),
        K(0.94, p=(0.05, -0.02, -0.13), ch=(0, 0, 42), rp=(0.16, -0.48, 0.92), ra=tool((0.95, -0.3, 0.1)), lp=(0.54, 0.24, 0.92)),
        K(1.20, p=(0, 0, -0.10), pr=(5, 0, 8), sp=(8, 0, 4), ch=(6, 0, 8), he=(-14, 0, -8), rp=(-0.44, -0.36, 0.70), ra=tool((-0.2, -0.8, -0.5)), lp=(0.56, -0.18, 0.70), la=tool((0.4, -0.5, -0.7)), fl=(0.24, -0.09, 0.02, 0, 30), fr=(-0.24, 0.09, 0, 6, -18), **FREE),
    ], contact=0.8)

    # a vine out of the fist: far back, and round with the shoulders
    move("Dschungelmungel_Whip", 2.1, M_AIM, [
        K(0.36, p=(-0.04, 0.05, -0.11), pr=(0, -4, -22), sp=(0, -4, -14), ch=(-4, -4, -26), ne=(0, 0, 14), he=(-6, 0, 40), rp=(-0.60, 0.16, 0.92), ra=tool((-0.6, 0.8, 0.1)), re=(-0.9, 0.2, -0.1), lp=(0.34, -0.46, 0.84), la=tool((-0.1, -1, 0.1)), fl=(0.23, -0.18, 0.03, 0, 16)),
        # once round over the head
        K(0.68, p=(0, 0.05, -0.06), pr=(-3, 0, -10), sp=(-8, 0, -4), ch=(-10, 0, -6), he=(-2, 0, 14), rp=(-0.40, -0.18, 1.32), ra=high(0.3, -0.3), rs=(0, 0, 0.07), lp=(0.50, -0.34, 0.86)),
        K(1.02, p=(-0.05, 0.08, -0.10), pr=(-2, -5, -30), sp=(-6, -4, -18), ch=(-9, -4, -34), ne=(0, 0, 18), he=(-4, 0, 54), rp=(-0.56, 0.24, 1.02), ra=tool((-0.5, 0.85, 0.2)), rs=(0, 0.04, 0.02), lp=(0.28, -0.48, 0.90), fl=(0.23, -0.30, 0.08, -6, 12)),
        K(1.30, True, p=(0.04, -0.08, -0.16), pr=(10, 4, 26), sp=(16, 3, 14), ch=(10, 3, 28), ne=(0, 0, -12), he=(-24, 0, -36), rp=(-0.06, -0.58, 0.84), ra=tool((0.3, -0.95, -0.05)), re=(-0.9, 0.0, 0.1), rs=(0, -0.05, 0), lp=(0.58, 0.06, 0.70), la=fist(0.4, 0.3), fl=(0.25, -0.32, 0, 0, 24), fr=(-0.22, 0.16, 0, 30, -16)),
        K(1.42, p=(0.05, -0.08, -0.17), ch=(10, 3, 38), rp=(0.18, -0.48, 0.80), ra=tool((0.9, -0.4, -0.05))),
        # and pulls
        K(1.72, p=(0, 0.06, -0.14), pr=(0, 0, -6), sp=(4, 0, -4), ch=(0, 0, -8), he=(-14, 0, 12), rp=(-0.40, -0.14, 0.80), ra=tool((0.2, -0.9, 0.1)), re=(-0.9, 0.4, 0.0), lp=(0.36, -0.30, 0.80), la=tool((-0.2, -0.9, 0.1)), fl=(0.25, -0.24, 0, 0, 22), fr=(-0.24, 0.12, 0, 4, -26), **FREE),
    ], contact=1.3)

    # come here, my friend: a hug that lifts you off your feet, and he rocks you
    rock = [K(0.62 + 0.4 * i, p=(0.05 if i % 2 else -0.05, 0.04, -0.09 - 0.02 * (i % 2)), pr=(-2, 5 if i % 2 else -5, 0), sp=(-3, 4 if i % 2 else -4, 0), ch=(-4, 3 if i % 2 else -3, 0), he=(8, 10 if i % 2 else -10, 8 if i % 2 else -8),
              rp=(0.04, -0.46, 0.84), lp=(-0.02, -0.48, 0.74)) for i in range(5)]
    move("Dschungelmungel_Grab", 2.8, M_AIM, [
        K(0.14, p=(0, 0.02, -0.12), sp=(6, 0, 0), ch=(4, 0, 0), rp=(-0.62, -0.34, 0.84), ra=tool((-0.3, -1, 0)), lp=(0.62, -0.34, 0.80), la=tool((0.3, -1, 0))),
        K(0.30, True, p=(0, -0.02, -0.12), pr=(4, 0, 0), sp=(12, 0, 0), ch=(8, 0, 0), he=(-4, 0, 0), rp=(0.04, -0.46, 0.82), ra=tool((1, -0.1, 0.05)), re=(-0.9, 0.0, 0.1), rs=(0, -0.05, 0), lp=(-0.02, -0.48, 0.72), la=tool((-1, -0.1, 0.05)), le=(0.9, 0.0, 0.1), ls=(0, -0.05, 0)),
    ] + rock + [
        K(2.46, p=(0, 0.03, -0.08), pr=(0, 0, 0), sp=(-6, 0, 0), ch=(-8, 0, 0), he=(-6, 0, 0), rp=(-0.62, -0.26, 0.96), ra=tool((-0.6, -0.7, 0.2)), re=(-0.9, 0.2, -0.2), lp=(0.62, -0.26, 0.96), la=tool((0.6, -0.7, 0.2)), le=(0.9, 0.2, -0.2), **FREE),
    ], contact=0.3)

    # pulls the leaves over his head
    move("Dschungelmungel_Vanish", 0.9, M_AIM, [
        K(0.26, p=(0, 0.03, -0.02), pr=(-4, 0, 0), sp=(-10, 0, 0), ch=(-10, 0, 0), he=(-2, 0, 0), rp=(-0.58, -0.10, 1.18), ra=high(-0.4, 0), re=(-0.9, 0.1, 0.0), rs=(0, 0, 0.05), lp=(0.58, -0.10, 1.18), la=high(0.4, 0), le=(0.9, 0.1, 0.0), ls=(0, 0, 0.05)),
        K(0.60, True, p=(0, 0.0, -0.30), pr=(18, 0, 0), sp=(38, 0, 0), ch=(28, 0, 0), ne=(14, 0, 0), he=(26, 0, 0), rp=(-0.10, -0.38, 0.60), ra=tool((0.9, 0.2, 0.2)), re=(-0.9, 0.0, 0.3), lp=(0.10, -0.40, 0.66), la=tool((-0.9, 0.2, 0.2)), le=(0.9, 0.0, 0.3), fl=(0.24, -0.16, 0, 0, 20), fr=(-0.24, 0.12, 0, 16, -24), **FREE),
        K(0.72, p=(0, 0.0, -0.31), sp=(40, 0, 0)),
    ], contact=0.6)

    # up there he is the king: jumps with both fists on the flower, drums, and laughs at the sky
    def king(v, w):
        s = math.sin(2 * w)
        c = max(0.0, math.cos(w)) ** 0.7 - max(0.0, -math.cos(w)) ** 0.7
        inc(v, "p", 0, 0, 0.020 * abs(s))
        inc(v, "sp", 4 * abs(s), 0, 6 * c)
        inc(v, "ch", 0, 5 * c, 12 * c)
        inc(v, "he", -4 * abs(s), 0, -14 * c)
        v["rp"] = [-0.40 - 0.08 * max(0.0, c), -0.34 + 0.14 * max(0.0, c), 0.50 + 0.66 * max(0.0, c)]
        v["lp"] = [0.40 + 0.08 * max(0.0, -c), -0.34 + 0.14 * max(0.0, -c), 0.50 + 0.66 * max(0.0, -c)]
    loop("Dschungelmungel_King", 0.96, on(M_AIM, p=(0, 0.04, -0.20), pr=(4, 0, 0), sp=(6, 0, 0), ch=(4, 0, 0), ne=(-4, 0, 0), he=(-16, 0, 0), fl=(0.30, -0.18, 0, 0, 40), fr=(-0.30, -0.14, 0, 0, -40),
                                          ra=fist(0, -0.3), la=fist(0, -0.3)), king)

    # his own peel: both feet over his head, and then he lies there like a turtle. Between 0.6 and 4.1 everything repeats after
    # half a second, so a shorter rest leaves out some of it (MungelMath.SlipSkip)
    lie = dict(p=(0, 0.10, -0.33), pr=(-78, 0, 0), sp=(12, 0, 0), ch=(14, 0, 0), ne=(18, 0, 0), he=(24, 0, 0), re=(-0.9, 0.3, 0.1), le=(0.9, 0.3, 0.1))
    row = []
    for i in range(15):
        a = 1 if i % 2 else -1
        row.append(K(0.60 + 0.25 * i, he=(24, 6 * a, 10 * a), pr=(-78, 5 * a, 0), fl=(0.20, -0.34 - 0.08 * a, 0.40 + 0.09 * a, -60, 14), fr=(-0.20, -0.34 + 0.08 * a, 0.40 - 0.09 * a, -60, -14),
                     rp=(-0.62, 0.10 - 0.10 * a, 0.34 + 0.10 * a), ra=tool((-0.8, -0.3, 0.5)), lp=(0.62, 0.10 + 0.10 * a, 0.34 - 0.10 * a), la=tool((0.8, -0.3, 0.5)), **{k: v for k, v in lie.items() if k not in ("pr", "he")}))
    move("Dschungelmungel_Slip", 5.0, M_AIM, [
        K(0.14, p=(0, -0.02, 0.05), pr=(-30, 0, 0), sp=(-6, 0, 0), ch=(-6, 0, 0), ne=(6, 0, 0), he=(6, 0, 0), rp=(-0.62, -0.06, 1.02), ra=tool((-0.8, -0.2, 0.6)), lp=(0.62, -0.10, 1.06), la=tool((0.8, -0.2, 0.6)), fl=(0.20, -0.44, 0.34, -40, 12), fr=(-0.20, -0.34, 0.24, -30, -12)),
        K(0.35, True, rp=(-0.64, 0.0, 0.30), lp=(0.64, 0.0, 0.30), fl=(0.20, -0.36, 0.66, -80, 14), fr=(-0.20, -0.30, 0.60, -80, -14), **lie),
    ] + row + [
        K(4.38, p=(0, 0.08, -0.38), pr=(-20, 0, 0), sp=(20, 0, 0), ch=(16, 0, 0), ne=(4, 0, 0), he=(4, 0, 0), rp=(-0.52, 0.16, 0.12), ra=fist(-0.1, 0.2), lp=(0.52, 0.16, 0.12), la=fist(0.1, 0.2), fl=(0.25, -0.40, 0, 0, 16), fr=(-0.25, -0.30, 0, 0, -20)),
        K(4.68, p=(0, 0.02, -0.24), pr=(18, 0, 0), sp=(32, 0, 0), ch=(20, 0, 0), ne=(0, 0, 0), he=(-10, 0, 0), rp=(-0.40, -0.36, 0.26), ra=fist(), lp=(0.40, -0.36, 0.30), la=fist(), fl=(0.24, -0.14, 0.02, 2, 22), fr=(-0.24, 0.02, 0.03, 8, -26)),
    ], contact=0.35, ground=True, tremble=[(0.35, 0.58, 2.0)])

    # birds round his head: on one knee, the big head goes round and round
    dizzy = []
    for i in range(12):
        a = math.pi * 0.5 * i
        dizzy.append(K(0.56 + 0.30 * i, p=(0.030 * math.cos(a), 0.03, -0.235), sp=(18 + 5 * math.sin(a), 7 * math.cos(a), 0), ch=(12 + 4 * math.sin(a), 5 * math.cos(a), 0), ne=(8, 5 * math.cos(a), 0), he=(10 + 12 * math.sin(a), 16 * math.cos(a), 0),
                       rp=(-0.44 + 0.02 * math.cos(a), -0.26, 0.26), lp=(0.42 + 0.02 * math.cos(a), -0.30, 0.42), ra=fist(-0.1, -0.1), la=fist(0.1, -0.3)))
    move("Dschungelmungel_Stun", 5.0, M_AIM, [
        K(0.06, True, p=(0, 0.07, -0.06), pr=(-6, 0, 0), sp=(-14, 0, 4), ch=(-15, 0, 8), ne=(-6, 0, 0), he=(-12, 0, -8), rp=(-0.66, -0.06, 0.98), ra=tool((-0.8, -0.2, 0.5)), lp=(0.66, -0.10, 0.96), la=tool((0.8, -0.2, 0.5))),
        K(0.30, p=(0.03, 0.08, -0.14), pr=(2, 5, 0), sp=(2, 6, 0), ch=(0, 6, 0), he=(4, 12, 0), rp=(-0.62, -0.14, 0.78), ra=fist(-0.4, -0.2), lp=(0.60, -0.14, 0.86), la=fist(0.4, -0.2), fl=(0.25, -0.02, 0.05, 10, 24), fr=(-0.25, 0.14, 0, 6, -28)),
        K(0.52, pr=(10, 0, 0), fl=(0.25, -0.22, 0, 0, 20), fr=(-0.23, 0.20, 0, 44, -16)),
    ] + dizzy + [
        K(4.30, p=(0, 0.02, -0.17), pr=(9, 0, 0), sp=(16, 0, 0), ch=(10, 0, 0), ne=(0, 0, 0), he=(-4, 0, 0), rp=(-0.48, -0.26, 0.44), lp=(0.50, -0.28, 0.48), fl=(0.24, -0.16, 0, 0, 22), fr=(-0.24, 0.12, 0.02, 14, -26)),
        # shakes it off like a wet dog
        K(4.46, he=(-10, 0, 26), ch=(6, 0, -8)), K(4.60, he=(-10, 0, -26), ch=(6, 0, 8)), K(4.74, he=(-12, 0, 20), ch=(7, 0, -5)), K(4.88, he=(-16, 0, -8)),
    ], contact=0.06, tremble=[(0.06, 0.40, 2.0)])

    # Peanut! Come back! Both arms after him
    move("Dschungelmungel_Signal", 1.6, M_AIM, [
        K(0.24, p=(0, 0.04, -0.03), pr=(-4, 0, 0), sp=(-8, 0, 0), ch=(-10, 0, 0), ne=(-6, 0, 0), he=(-18, 0, 10), rp=(-0.56, -0.30, 1.04), ra=tool((-0.3, -0.8, 0.5)), re=(-0.9, 0.2, -0.3), lp=(0.50, -0.34, 1.16), la=tool((0.2, -0.7, 0.7)), le=(0.9, 0.2, -0.3), ls=(0, 0, 0.05)),
        K(0.50, he=(-22, 0, 24), lp=(0.44, -0.38, 1.10)), K(0.72, he=(-24, 0, 6), lp=(0.52, -0.30, 1.20)), K(0.94, he=(-24, 0, -14), lp=(0.44, -0.38, 1.12)),
        K(1.16, he=(-22, 0, -20), lp=(0.50, -0.32, 1.16), rp=(-0.58, -0.30, 0.98)),
        # shoulders down
        K(1.40, p=(0, 0.01, -0.11), pr=(4, 0, 0), sp=(12, 0, 0), ch=(10, 0, 0), ne=(4, 0, 0), he=(6, 0, 0), rp=(-0.52, -0.18, 0.54), ra=fist(), lp=(0.52, -0.18, 0.54), la=fist(), re=(-0.9, 0.4, 0.0), le=(0.9, 0.4, 0.0), **FREE),
    ], contact=0.24)

    roar("Dschungelmungel_Roar", 1.3, M_AIM,
         low=dict(rp=(-0.40, -0.40, 0.40), ra=fist(), lp=(0.40, -0.40, 0.40), la=fist()),
         wide=dict(rp=(-0.68, -0.10, 1.04), ra=tool((-0.8, -0.3, 0.5)), re=(-0.9, 0.2, -0.2), lp=(0.68, -0.10, 1.04), la=tool((0.8, -0.3, 0.5)), le=(0.9, 0.2, -0.2)))
    # the next phase: both fists into the ground, and what grows down there comes up through him
    move("Dschungelmungel_Rage", 1.5, M_AIM, [
        K(0.18, p=(0, 0.05, 0.0), pr=(-6, 0, 0), sp=(-14, 0, 0), ch=(-14, 0, 0), ne=(0, 0, 0), he=(4, 0, 0), rp=(-0.34, 0.0, 1.28), ra=high(0, 0.3), rs=(0, 0, 0.07), lp=(0.34, 0.0, 1.28), la=high(0, 0.3), ls=(0, 0, 0.07)),
        K(0.36, True, p=(0, -0.05, -0.245), pr=(18, 0, 0), sp=(32, 0, 0), ch=(22, 0, 0), ne=(4, 0, 0), he=(-8, 0, 0), rp=(-0.26, -0.48, 0.10), ra=fist(), re=(-0.9, 0.3, 0.3), lp=(0.26, -0.48, 0.10), la=fist(), le=(0.9, 0.3, 0.3), fl=(0.26, -0.20, 0, 0, 22), **FREE),
        K(0.60, p=(0, -0.04, -0.25), sp=(35, 0, 0), ch=(24, 0, 0), ne=(10, 0, 0), he=(16, 0, 0), rp=(-0.26, -0.48, 0.09), lp=(0.26, -0.48, 0.09)),
        K(0.90, True, p=(0, 0.05, 0.0), pr=(-7, 0, 0), sp=(-15, 0, 0), ch=(-18, 0, 0), ne=(-8, 0, 0), he=(-18, 0, 0), rp=(-0.68, -0.08, 1.08), ra=tool((-0.8, -0.2, 0.6)), re=(-0.9, 0.2, -0.2), lp=(0.68, -0.08, 1.08), la=tool((0.8, -0.2, 0.6)), le=(0.9, 0.2, -0.2)),
        K(1.22, p=(0, 0.05, -0.01), sp=(-16, 0, 0), ch=(-19, 0, 0), he=(-20, 0, 0), rp=(-0.68, -0.08, 1.05), lp=(0.68, -0.08, 1.05), fl=(0.25, -0.14, 0, 0, 24)),
    ], contact=0.36, tremble=[(0.40, 0.88, 1.4), (0.90, 1.28, 1.8)])

    hit("Dschungelmungel_Hit", M_AIM, dict(rp=(-0.62, -0.06, 0.80), ra=tool((-0.6, -0.4, -0.3)), lp=(0.62, -0.14, 0.78), la=tool((0.6, -0.5, -0.2))))

    # sits down like after a very long shift, takes the mask off and looks at the flowers: who waters them now?
    sit = dict(fl=(0.26, -0.44, 0, 0, 20), fr=(-0.26, -0.40, 0, 0, -24))
    move("Dschungelmungel_Death", 2.5, M_AIM, [
        K(0.12, p=(0, 0.07, -0.08), pr=(-4, 0, -4), sp=(-12, -3, -4), ch=(-15, -3, -6), ne=(0, 0, 0), he=(-10, 0, 4), rp=(-0.62, -0.08, 0.86), ra=tool((-0.6, -0.7, 0)), lp=(0.62, -0.14, 0.84), la=tool((0.6, -0.7, 0))),
        K(0.42, p=(0.01, 0.05, -0.17), pr=(6, 0, 0), sp=(16, 4, 0), ch=(13, 4, 0), ne=(5, 0, 0), he=(8, 6, 0), fl=(0.25, -0.24, 0.03, 0, 18), fr=(-0.25, -0.04, 0, 0, -24), rp=(-0.52, -0.14, 0.50), ra=fist(), lp=(0.52, -0.16, 0.50), la=fist()),
        K(0.86, True, p=(0, 0.14, -0.42), pr=(-4, 0, 0), sp=(12, 0, 0), ch=(9, 0, 0), ne=(4, 0, 0), he=(8, 0, 0), rp=(-0.50, -0.10, 0.22), ra=fist(-0.1, 0.1), re=(-0.9, 0.4, 0.2), lp=(0.48, -0.26, 0.36), la=fist(0, -0.6), le=(0.9, 0.4, 0.2), **sit),
        K(0.96, p=(0, 0.14, -0.41), sp=(17, 0, 0), ch=(13, 0, 0), he=(12, 0, 0)),
        K(1.24, sp=(8, 0, 0), ch=(6, 0, 0), ne=(4, 0, 0), he=(6, 0, 0), lp=(0.16, -0.24, 0.86), la=tool((-0.35, 0.1, 0.9), (0, 0.3, 0)), le=(1, 0.0, 0.0), ls=(0, 0, 0.05)),
        K(1.42, sp=(8, 0, 0), ch=(6, 0, 0), ne=(4, 0, 0), he=(6, 0, 0), lp=(0.16, -0.24, 0.87), la=tool((-0.35, 0.1, 0.9), (0, 0.3, 0)), le=(1, 0.0, 0.0), ls=(0, 0, 0.05)),
        K(1.62, he=(-4, 0, 0), lp=(0.32, -0.40, 0.84), la=tool((-0.1, -0.7, 0.6)), ls=(0, 0, 0.04)),
        K(2.02, sp=(12, 0, 0), ch=(9, 0, 4), ne=(8, 0, 4), he=(16, 0, 10), lp=(0.34, -0.46, 0.46), la=tool((-0.2, -1, 0.1)), ls=(0, 0, 0), le=(0.9, 0.3, 0.1)),
        # up at the flowers, and his head a little on one side for the parrot
        K(2.36, sp=(5, 0, 0), ch=(2, 0, 3), ne=(-3, 0, 4), he=(-12, 8, 12)),
        K(2.50, p=(0, 0.14, -0.42), pr=(-4, 0, 0), sp=(5, 0, 0), ch=(2, 0, 3), ne=(-3, 0, 4), he=(-13, 9, 13), rp=(-0.50, -0.10, 0.225), lp=(0.34, -0.46, 0.455), la=tool((-0.2, -1, 0.1)), **sit),
    ], back=False, ground=True)


def leap(name, base, wind, up, top, down, hit, stuck, free):
    """The jump over whatever hides the player (the way through the air is made by BossBase): the body of all of them, the
    hands of each. The times are those of Reaper_Leap."""
    move(name, 2.0, base, [
        K(0.36, p=(0, 0.02, -0.21), pr=(14, 0, 0), sp=(28, 0, 0), ch=(20, 0, 0), he=(-34, 0, 0), fl=(0.16, -0.12, 0, 0, 10), fr=(-0.16, 0.12, 0, 12, -12), **wind),
        K(0.56, p=(0, 0.0, 0.06), pr=(4, 0, 0), sp=(-2, 0, -4), ch=(-4, 0, -8), he=(0, 0, 8), fl=(0.16, 0.10, 0.12, 40, 8), fr=(-0.16, 0.16, 0.14, 50, -10), **up),
        K(0.86, p=(0, 0.02, 0.10), pr=(-4, 0, 0), sp=(-8, 0, -8), ch=(-9, 0, -12), he=(6, 0, 12), fl=(0.16, -0.12, 0.30, 26, 8), fr=(-0.16, 0.14, 0.24, 58, -10), **top),
        K(1.00, p=(0, -0.04, 0.02), pr=(4, 0, 0), sp=(6, 0, -2), ch=(4, 0, -4), he=(-10, 0, 4), fl=(0.17, -0.28, 0.12, -8, 6), fr=(-0.17, 0.12, 0.10, 30, -12), **down),
        K(1.10, True, p=(0, -0.06, -0.20), pr=(12, 0, 0), sp=(24, 0, 4), ch=(18, 0, 6), ne=(2, 0, 0), he=(-28, 0, -6), fl=(0.19, -0.30, 0, 0, 10), fr=(-0.18, 0.16, 0, 24, -22), **hit),
        K(1.18, p=(0, -0.06, -0.225), sp=(27, 0, 4), ch=(20, 0, 6), he=(-24, 0, -6)),
        K(1.46, p=(0, -0.02, -0.19), sp=(20, 0, 0), ch=(14, 0, -2), he=(-22, 0, 2), **stuck),
        K(1.72, p=(0, 0.03, -0.10), pr=(3, 0, -4), sp=(6, 0, -6), ch=(4, 0, -8), he=(-10, 0, 12), fl=(0.17, -0.20, 0.03, 6, 8), fr=(-0.17, 0.13, 0, 0, -24), **free),
    ], contact=1.1, tremble=[(1.10, 1.26, 1.4)])


leap("Switchman_Leap", S_AIM,
     wind=dict(rp=(-0.52, -0.02, 0.60), ra=tool((-0.45, 0.70, 0.20)), lp=(0.44, -0.30, 0.56)),
     up=dict(rp=(-0.57, -0.02, 0.98), ra=tool((-0.52, 0.55, 0.62), (-0.5, -0.8, 0)), re=(-0.9, 0.2, -0.3), lp=(0.56, -0.20, 0.96)),
     top=dict(rp=(-0.55, 0.02, 1.05), ra=tool((-0.35, 0.66, 0.62), (-0.5, -0.7, 0)), lp=(0.56, -0.24, 1.04)),
     down=dict(rp=(-0.46, -0.34, 0.96), ra=tool((-0.24, -0.62, 0.70)), lp=(0.54, -0.22, 0.90)),
     hit=dict(rp=(-0.34, -0.46, 0.60), ra=tool((-0.06, -0.94, -0.30)), re=(-0.8, 0.4, 0.0), lp=(0.56, -0.16, 0.76)),
     stuck=dict(rp=(-0.36, -0.45, 0.62), ra=tool((-0.08, -0.95, -0.24)), lp=(0.52, -0.20, 0.74)),
     free=dict(rp=(-0.48, -0.26, 0.74), ra=tool((-0.56, -0.20, 0.50)), lp=(0.42, -0.34, 0.82)))
leap("Poacher_Leap", P_AIM,
     wind=dict(rp=(-0.46, -0.14, 0.60), ra=tool((-0.10, -0.50, 0.84), (0.2, 0.9, 0)), tw=(0.29, 0.0), lp=(0.44, -0.28, 0.52), la=plate(), le=(0.8, 0.5, 0.0)),
     up=dict(rp=(-0.55, -0.06, 0.92), ra=tool((-0.16, 0.10, 0.98), (0, 0.9, 0)), re=(-0.8, 0.5, 0.0), tw=(0.29, 0.0), lp=(0.56, -0.20, 0.86)),
     top=dict(rp=(-0.53, 0.02, 1.00), ra=tool((-0.14, 0.34, 0.93), (0, 1, 0)), tw=(0.29, 0.0), lp=(0.55, -0.30, 0.92)),
     down=dict(rp=(-0.42, -0.36, 0.98), ra=tool((-0.24, 0.50, 0.83), (0, 1, 0.3)), tw=(0.29, 0.0), lp=(0.48, -0.30, 0.80)),
     hit=dict(rp=(-0.24, -0.50, 0.66), ra=tool((-0.24, 0.62, 0.75), (0, 0.6, 1)), re=(-0.9, 0.3, 0.2), tw=(0.29, 0.0), lp=(0.50, -0.30, 0.56)),
     stuck=dict(rp=(-0.26, -0.48, 0.66), ra=tool((-0.26, 0.58, 0.77), (0, 0.6, 1)), tw=(0.29, 0.0), lp=(0.48, -0.30, 0.58)),
     free=dict(rp=(-0.42, -0.24, 0.72), ra=tool((-0.10, -0.55, 0.82), (0.2, 0.9, 0)), tw=(0.29, 0.2), lp=(0.24, -0.38, 0.78)))

leap("Powderman_Leap", W_AIM,
     wind=dict(rp=(-0.48, -0.08, 0.60), ra=tool((-0.20, 0.10, -0.95), (0, -1, 0)), lp=(0.46, -0.10, 0.58), la=plate(-20, 0, 0)),
     up=dict(rp=(-0.50, -0.10, 1.10), ra=tool((-0.12, 0.10, 1), (0, 1, 0)), re=(-0.9, 0.1, -0.2), lp=(0.52, -0.16, 1.02), la=plate(-140, 0, 20)),
     top=dict(rp=(-0.36, -0.02, 1.26), ra=tool((0.05, 0.36, 0.93), (0, 1, 0)), rs=(0, 0, 0.07), lp=(0.38, -0.04, 1.23), la=plate(-170, 0, 0), le=(0.9, -0.2, 0.1), ls=(0, 0, 0.06)),
     down=dict(rp=(-0.28, -0.42, 1.10), ra=tool((0.05, -0.50, 0.85), (0, 1, 0.4)), lp=(0.32, -0.40, 1.04), la=plate(130, 0, 0)),
     hit=dict(rp=(-0.26, -0.54, 0.48), ra=tool((0.04, -0.28, -0.95), (0, -1, 0.3)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.30, -0.52, 0.54), la=plate(30, 0, 0), le=(0.9, 0.3, 0.4), ls=(0, 0, 0)),
     stuck=dict(rp=(-0.26, -0.52, 0.49), ra=tool((0.04, -0.28, -0.95), (0, -1, 0.3)), lp=(0.36, -0.46, 0.56)),
     free=dict(rp=(-0.46, -0.28, 0.66), ra=tool((-0.18, -0.88, -0.30)), lp=(0.44, -0.34, 0.68), la=plate(20, 0, -20)))

leap("Bullnuss_Leap", B_AIM,
     wind=dict(rp=(-0.55, 0.06, 0.60), ra=tool((-0.20, 0.85, -0.42)), lp=(0.48, -0.06, 0.58), la=plate(-20, 0, 0)),
     up=dict(rp=(-0.50, -0.10, 1.06), ra=tool((-0.20, -0.20, 0.95), (0, 1, 0)), re=(-0.9, 0.1, -0.2), lp=(0.54, -0.16, 1.02), la=plate(-140, 0, 20)),
     top=dict(rp=(-0.32, -0.02, 1.28), ra=tool((0.05, 0.50, 0.86), (0, 1, 0)), rs=(0, 0, 0.07), lp=(0.34, -0.04, 1.25), la=plate(-170, 0, 0), le=(0.9, -0.2, 0.1), ls=(0, 0, 0.06)),
     down=dict(rp=(-0.24, -0.42, 1.12), ra=tool((0.05, -0.60, 0.78), (0, 1, 0.4)), lp=(0.28, -0.40, 1.06), la=plate(130, 0, 0)),
     hit=dict(rp=(-0.22, -0.50, 0.58), ra=tool((0.08, -0.90, -0.42)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.26, -0.46, 0.60), la=plate(40, 0, 0), le=(0.9, 0.3, 0.4), ls=(0, 0, 0)),
     stuck=dict(rp=(-0.24, -0.48, 0.59), ra=tool((0.06, -0.90, -0.42)), lp=(0.34, -0.44, 0.62)),
     free=dict(rp=(-0.58, -0.16, 0.68), ra=tool((-0.78, -0.20, -0.48)), lp=(0.46, -0.34, 0.72), la=plate(50, 0, -20)))

leap("Paulingo_Leap", X_AIM,
     wind=dict(rp=(-0.50, 0.06, 0.62), ra=tool((-0.30, -0.60, -0.60)), lp=(0.48, 0.02, 0.62), la=tool((0.30, -0.60, -0.60))),
     up=dict(rp=(-0.60, -0.10, 1.06), ra=tool((-0.60, -0.40, 0.60)), re=(-0.9, 0.2, -0.3), lp=(0.58, -0.16, 1.04), la=tool((0.60, -0.40, 0.60))),
     top=dict(rp=(-0.60, 0.02, 1.16), ra=tool((-0.70, 0.10, 0.60)), rs=(0, 0, 0.05), lp=(0.62, -0.08, 1.08), la=tool((0.80, -0.20, 0.50))),
     down=dict(rp=(-0.50, -0.30, 1.04), ra=tool((-0.30, -0.80, 0.30)), lp=(0.56, -0.22, 0.96), la=tool((0.50, -0.70, 0.30))),
     hit=dict(rp=(-0.32, -0.48, 0.56), ra=tool((-0.10, -0.95, -0.15)), re=(-0.9, 0.3, 0.4), rs=(0, 0, 0), lp=(0.32, -0.46, 0.56), la=tool((0.10, -0.95, -0.15)), le=(0.9, 0.3, 0.4)),
     stuck=dict(rp=(-0.36, -0.42, 0.60), ra=tool((-0.10, -0.95, -0.10)), lp=(0.36, -0.42, 0.60), la=tool((0.10, -0.95, -0.10))),
     free=dict(rp=(-0.48, -0.24, 0.78), ra=tool((-0.25, -1, 0.0)), lp=(0.45, -0.32, 0.78), la=tool((0.25, -1, 0.0))))

leap("Dschungelmungel_Leap", M_AIM,
     wind=dict(rp=(-0.46, 0.06, 0.44), ra=fist(0, 0.4), lp=(0.46, 0.06, 0.44), la=fist(0, 0.4)),
     up=dict(rp=(-0.40, -0.12, 1.22), ra=high(-0.2), re=(-0.9, 0.0, 0.1), lp=(0.40, -0.12, 1.22), la=high(0.2), le=(0.9, 0.0, 0.1)),
     top=dict(rp=(-0.30, 0.04, 1.28), ra=high(0, 0.5), rs=(0, 0, 0.07), lp=(0.30, 0.04, 1.28), la=high(0, 0.5), ls=(0, 0, 0.07)),
     down=dict(rp=(-0.28, -0.40, 1.08), ra=tool((0, -0.8, 0.6)), lp=(0.28, -0.40, 1.08), la=tool((0, -0.8, 0.6))),
     hit=dict(rp=(-0.34, -0.50, 0.14), ra=fist(0, -0.1), re=(-0.9, 0.3, 0.3), rs=(0, 0, 0), lp=(0.34, -0.50, 0.14), la=fist(0, -0.1), le=(0.9, 0.3, 0.3), ls=(0, 0, 0)),
     stuck=dict(rp=(-0.36, -0.46, 0.20), ra=fist(0, -0.1), lp=(0.36, -0.46, 0.20), la=fist(0, -0.1)),
     free=dict(rp=(-0.50, -0.30, 0.46), ra=fist(-0.1, -0.3), lp=(0.50, -0.30, 0.46), la=fist(0.1, -0.3)))


foreman()
dynamo()
compactor()
reaper()
switchman()
poacher()
powderman()
bullnuss()
paulingo()
dschungelmungel()


def key_all(rig, only=None):
    """Keys every clip as an action (or the named ones). Returns their names."""
    ca.OVERREACH.clear()
    done = []
    for name, (seconds, pose) in CLIPS.items():
        if only and name not in only:
            continue
        act = ca.new_action(rig, name)
        rig.last = {}
        for i in range(round(seconds * ca.FPS) + 1):
            pose(rig, i / ca.FPS)
            rig.apply()
            rig.key(i)
        done.append(act.name)
    print("cycles (m):", {k: round(v, 4) for k, v in CYCLES.items()})
    print("overreach (m):", {k: round(v, 3) for k, v in ca.OVERREACH.items() if v > 0.02})
    return done
