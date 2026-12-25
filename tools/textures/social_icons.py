"""Paints ui_clan, ui_friends, ui_chat (512, transparent) and cell 14 of the sign atlas.
python social_icons.py <repo> <out folder>"""
import importlib.util
import os
import sys

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import distance_transform_edt, gaussian_filter

sys.dont_write_bytecode = True
S, N = 3, 512
Z = S * N
LINE = (74, 28, 16)          # the red brown outline of the gift


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float)


def smooth(pts, k=14):
    """Closed curve through the points (Catmull-Rom); a point (x, y, 1) is a sharp corner."""
    n, out = len(pts), []
    for i in range(n):
        p0, p1, p2, p3 = (np.array(pts[(i + d) % n][:2], float) for d in (-1, 0, 1, 2))
        t1 = np.zeros(2) if len(pts[i]) > 2 else (p2 - p0) / 2
        t2 = np.zeros(2) if len(pts[(i + 1) % n]) > 2 else (p3 - p1) / 2
        if len(pts[i]) > 2 and len(pts[(i + 1) % n]) > 2:
            t1 = t2 = p2 - p1
        for j in range(k):
            t = j / k
            out.append(tuple((2 * t ** 3 - 3 * t ** 2 + 1) * p1 + (t ** 3 - 2 * t ** 2 + t) * t1 + (-2 * t ** 3 + 3 * t ** 2) * p2 + (t ** 3 - t ** 2) * t2))
    return out


def mask(draw):
    img = Image.new("L", (Z, Z))
    draw(ImageDraw.Draw(img))
    return np.asarray(img) > 127


def poly(pts):
    return mask(lambda d: d.polygon([(x * S, y * S) for x, y in pts], fill=255))


def shape(*pts):
    return poly(smooth(pts))


def ell(cx, cy, rx, ry=None):
    ry = ry or rx
    return mask(lambda d: d.ellipse(((cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S), fill=255))


def turn(pts, deg, c, at):
    a = np.radians(deg)
    return [((x - c[0]) * np.cos(a) - (y - c[1]) * np.sin(a) + at[0], (x - c[0]) * np.sin(a) + (y - c[1]) * np.cos(a) + at[1]) for x, y in pts]


rng = np.random.default_rng(4)


def strokes(angle_x, angle_y, seed):
    """Soft streaks like the brush marks on the gift."""
    n = np.random.default_rng(seed).normal(size=(Z // 4, Z // 4))
    n = gaussian_filter(n, (angle_y, angle_x))
    n = np.asarray(Image.fromarray(n.astype(np.float32)).resize((Z, Z), Image.BICUBIC))
    return n / (np.abs(n).max() + 1e-6)


STREAK = strokes(4, 26, 1) * 0.6 + strokes(16, 5, 2) * 0.4


class Canvas:
    def __init__(self):
        self.c = np.zeros((Z, Z, 3))
        self.a = np.zeros((Z, Z))

    def put(self, m, color, alpha=1.0):
        al = (m.astype(float) if m.dtype == bool else m) * alpha
        keep = self.a[..., None] * (1 - al[..., None])
        out = al + self.a * (1 - al)
        self.c = np.where(out[..., None] > 1e-6, (color * al[..., None] + self.c * keep) / np.maximum(out[..., None], 1e-6), 0)
        self.a = out

    def paint(self, m, base, dark, light, line=6.0, bevel=16, grad=0.5, streak=0.14, clip=None, rim=0.55):
        """Fill with a painted gradient (light from the top left), a lit edge and an outline of `line` pixels outside."""
        base, dark, light = rgb(base), rgb(dark), rgb(light)
        if clip is not None:
            m = m & clip
        if line:
            d = distance_transform_edt(~m)
            o = np.clip(line * S - d + 0.5, 0, 1)
            if clip is not None:
                o = o * clip
            self.put(o, np.array(LINE, float))
        ys, xs = np.nonzero(m)
        x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
        yy, xx = np.mgrid[0:Z, 0:Z]
        t = ((xx - x0) / max(x1 - x0, 1) * 0.4 + (yy - y0) / max(y1 - y0, 1) * 0.6 - 0.5) * 2 * grad
        # bevel: the slope of the blurred mask turns the edge to or from the light
        b = gaussian_filter(np.minimum(distance_transform_edt(m), bevel * S) / (bevel * S), S * bevel * 0.25)
        gy, gx = np.gradient(b)
        lit = (gx * 0.55 + gy * 0.85) * bevel * S * rim
        v = -t * 0.75 + lit + STREAK * streak * 2
        v = np.clip(v, -1, 1)[..., None]
        col = np.where(v > 0, base + (light - base) * v, base + (dark - base) * -v)
        self.put(m, col)

    def shadow(self, m, clip, dx=8, dy=12, blur=8, alpha=0.4):
        s = np.roll(m.astype(float), (dy * S, dx * S), (0, 1))
        self.put(gaussian_filter(s, blur * S) * clip, np.array([50, 10, 14], float), alpha)

    def glint(self, pts, w, alpha=0.75, clip=None, color="#FFF3D6"):
        c = smooth_open(pts)
        n = len(c)
        m = np.zeros((Z, Z), bool)
        img = Image.new("L", (Z, Z))
        d = ImageDraw.Draw(img)
        for i, (x, y) in enumerate(c):
            r = w / 2 * np.sin(np.pi * (0.06 + 0.88 * i / (n - 1)))
            d.ellipse(((x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S), fill=255)
        m = gaussian_filter(np.asarray(img) / 255.0, S * 0.7)
        self.put(m if clip is None else m * clip, rgb(color), alpha)

    def save(self, path):
        a = Image.fromarray((np.dstack([self.c * self.a[..., None], self.a * 255])).clip(0, 255).astype(np.uint8))
        # scale premultiplied, so no dark seam appears at the edge
        r = np.asarray(a.resize((N, N), Image.LANCZOS)).astype(float)
        al = r[..., 3:4]
        r[..., :3] = np.where(al > 0, r[..., :3] * 255 / np.maximum(al, 1), 0)
        Image.fromarray(r.round().clip(0, 255).astype(np.uint8)).save(path)


def smooth_open(pts, k=60):
    p = np.array(pts, float)
    t = np.linspace(0, 1, k)[:, None]
    if len(p) == 3:
        return (1 - t) ** 2 * p[0] + 2 * t * (1 - t) * p[1] + t ** 2 * p[2]
    return p[0] + (p[1] - p[0]) * t


def shield(k):
    """Outline around (256, 262), k = distance taken off all sides."""
    c = (256, 250)
    p = [(256, 20, 1), (330, 52), (400, 62), (462, 58, 1), (458, 200), (438, 300), (372, 412), (256, 492, 1)]
    p = p + [(512 - q[0],) + tuple(q[1:]) for q in p[-2:0:-1]]
    f = 1 - k / 215
    return [((q[0] - c[0]) * f + c[0], (q[1] - c[1]) * f + c[1]) + tuple(q[2:]) for q in p]


def clan(path):
    c = Canvas()
    outer, inner = shape(*shield(0)), shape(*shield(36))
    c.paint(outer, "#E0A33A", "#A2601D", "#FFE08A", line=7, bevel=13, grad=0.55)
    c.paint(inner, "#C8322E", "#7E1A22", "#EA5F4C", line=6, bevel=26, grad=0.65, streak=0.2)
    # right half in the shade, a ridge in the middle
    yy, xx = np.mgrid[0:Z, 0:Z] / S
    c.put(inner & (xx > 256), np.array([84, 12, 26], float), 0.24)
    c.glint([(108, 118), (104, 210), (128, 292)], 13, 0.55, inner, "#FFB9A0")
    # rivets
    for x, y in ((256, 40), (90, 76), (422, 76), (87, 214), (425, 214), (134, 372), (378, 372)):
        c.paint(ell(x, y, 7.5), "#FFD978", "#A2601D", "#FFF3C4", line=3, bevel=5)

    def haft(cx, deg):
        return poly(turn([(-13, -132), (13, -132), (15, 144), (-15, 144)], deg, (0, 0), cx))
    # wrench below, hammer on top
    at = (256, 252)
    wr = [(-17, 166), (-17, -70), (-54, -104), (-54, -170), (-22, -190), (-22, -138), (0, -124), (22, -138), (22, -190), (54, -170), (54, -104), (17, -70), (17, 166), (0, 176)]
    wr = [(a * 0.88, b * 0.88) for a, b in wr]
    wrench = poly(turn(wr, 42, (0, 0), at))
    c.shadow(wrench, inner)
    c.paint(wrench, "#B9C3CB", "#68737F", "#F2F7F8", line=6.5, bevel=11, grad=0.4)
    h = haft(at, -42)
    head = poly(turn([(-70, -158), (44, -158), (68, -140), (68, -106), (44, -92), (-70, -92)], -42, (0, 0), at))
    c.shadow(h | head, inner)
    c.paint(h, "#C98A48", "#84501F", "#F0BE7C", line=6.5, bevel=9, grad=0.3)
    c.paint(head, "#D9DEE0", "#7C8893", "#FFFFFF", line=6.5, bevel=12, grad=0.45)
    band = poly(turn([(-21, -158), (19, -158), (19, -92), (-21, -92)], -42, (0, 0), at))
    c.paint(band, "#E0A33A", "#A2601D", "#FFE08A", line=3, bevel=8, clip=head)
    c.save(path)


def person(c, x, y, s, coat, skin, hair, scarf, style):
    """Bust, (x, y) = chin, s = scale."""
    def P(*pts):
        return shape(*[((q[0] * s + x, q[1] * s + y) + tuple(q[2:])) for q in pts])
    body = P((-34, 22), (-92, 44), (-128, 92), (-140, 176, 1), (0, 196), (140, 176, 1), (128, 92), (92, 44), (34, 22))
    c.paint(body, *coat, line=7, bevel=20, grad=0.5, streak=0.2)
    # opening of the jacket and seams
    c.paint(P((-10, 40, 1), (10, 40, 1), (8, 194, 1), (-8, 194, 1)), coat[1], coat[1], coat[0], line=0, bevel=4, clip=body)
    for sx in (-1, 1):
        c.glint([(sx * 92 * s + x, 108 * s + y), (sx * 100 * s + x, 146 * s + y), (sx * 98 * s + x, 182 * s + y)], 7 * s, 0.65, body, "#%02X%02X%02X" % tuple(int(v * 0.55) for v in rgb(coat[1])))
    neck = P((-30, -24), (-30, 40), (0, 56), (30, 40), (30, -24))
    c.paint(neck, skin[1], skin[1], skin[0], line=6, bevel=9)
    c.paint(P((-58, 20), (-52, 52), (0, 74), (52, 52), (58, 20), (0, 40)), *scarf, line=6, bevel=11, grad=0.4)
    c.paint(P((14, 50), (44, 58), (52, 116, 1), (20, 124, 1)), *scarf, line=5, bevel=9, grad=0.4)
    for sx in (-1, 1):
        c.paint(ell(x + sx * 70 * s, y - 66 * s, 15 * s, 21 * s), *skin, line=6, bevel=8)
    face = P((-68, -116), (-70, -58), (-48, -6), (0, 16), (48, -6), (70, -58), (68, -116), (0, -152))
    c.paint(face, *skin, line=6.5, bevel=20, grad=0.45, streak=0.12)
    if style == "cap":     # knitted cap with a turn-up
        c.paint(P((-78, -96), (-74, -160), (-36, -204), (0, -212), (36, -204), (74, -160), (78, -96), (0, -110)), *hair, line=6.5, bevel=22, grad=0.55, streak=0.22)
        turnup = P((-84, -128), (-82, -86), (0, -98), (82, -86), (84, -128), (0, -142))
        c.paint(turnup, hair[0], hair[1], hair[2], line=6, bevel=10, grad=0.3)
        for i in range(-3, 4):
            c.glint([((i * 22) * s + x, (-134 + abs(i) * 3.4) * s + y), ((i * 22.6) * s + x, (-100 + abs(i) * 3) * s + y)], 5 * s, 0.6, turnup, hair[1])
    else:                  # hair with a side parting
        c.paint(P((-84, -62), (-88, -134), (-52, -190), (10, -200), (64, -176), (88, -124), (82, -62), (66, -84), (54, -122), (6, -112), (-34, -134), (-58, -112), (-68, -82)), *hair, line=6.5, bevel=20, grad=0.55, streak=0.25)
        c.glint([(-58 * s + x, -142 * s + y), (-30 * s + x, -178 * s + y), (18 * s + x, -178 * s + y)], 11 * s, 0.4, None, hair[2])
    for sx in (-1, 1):
        c.put(ell(x + sx * 28 * s, y - 62 * s, 7.5 * s, 11 * s), np.array(LINE, float))
    c.glint([(-20 * s + x, -24 * s + y), (0 * s + x, -12 * s + y), (22 * s + x, -26 * s + y)], 8 * s, 1.0, None, "#7A3524")


def friends(path):
    c = Canvas()
    person(c, 344, 218, 0.94, ("#3E86A8", "#1F4E70", "#7CC4DA"), ("#C98A5C", "#8E5434", "#E9B586"), ("#5A3320", "#2F1810", "#96603A"), ("#E8B548", "#A96C1E", "#FFE59A"), "hair")
    person(c, 182, 264, 1.1, ("#D9692C", "#8E3518", "#F6A35A"), ("#F0BE8E", "#BC7A4C", "#FFE0B8"), ("#6E8B45", "#3C5528", "#A9C46C"), ("#C8322E", "#7E1A22", "#EA5F4C"), "cap")
    c.save(path)


def chat(path):
    c = Canvas()

    def bubble(k):
        x0, y0, x1, y1, r = 34 + k, 54 + k, 478 - k, 372 - k, 92 - k * 0.6
        m = mask(lambda d: d.rounded_rectangle([v * S for v in (x0, y0, x1, y1)], r * S, fill=255))
        tail = shape((104 + k * 1.0, 330 - k, 1), (112 + k * 0.7, 400 - k), (78 + k * 1.4, 466 - k * 2.2, 1), (166, 440 - k * 1.4), (246 - k * 1.3, 350 - k, 1))
        return m | tail
    outer, inner = bubble(0), bubble(24)
    c.paint(outer, "#4DA3C7", "#1F5F8A", "#A5E4F2", line=8, bevel=20, grad=0.55, streak=0.12)
    c.paint(inner, "#5FB6D6", "#2E7BA6", "#A9E6F4", line=0, bevel=26, grad=0.6, streak=0.16, rim=0.2)
    c.glint([(74, 168), (82, 104), (150, 92)], 17, 0.85, outer, "#F4FFFF")
    c.glint([(172, 90), (190, 90)], 14, 0.85, outer, "#F4FFFF")
    for x in (150, 256, 362):
        dot = ell(x, 214, 33)
        c.shadow(dot, inner, 5, 9, 6, 0.35)
        c.paint(dot, "#FFF1CF", "#D9A867", "#FFFFFF", line=7, bevel=16, grad=0.5)
    c.save(path)


def sign_cell(repo, out):
    path = os.path.join(repo, "tools", "textures", "camp_signs.py")
    spec = importlib.util.spec_from_file_location("camp_signs", path)
    cs = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(cs)
    source = os.path.join(repo, "Assets", "_Project", "Resources", "Camp", "CampSigns.png")
    atlas = Image.open(source)
    atlas.load()
    # same drawing as signs 0-10: icon() looks into the icon folder, here it is the output folder
    cs.ICONS = out
    pic = cs.sign(cs.DEPARTURE, "ui_clan", None).resize((cs.CELL, cs.CELL), Image.LANCZOS)
    box = (14 % 4 * cs.CELL, 14 // 4 * cs.CELL)
    atlas.paste(pic, box)
    atlas.save(os.path.join(out, "CampSigns.png"))
    a, b = np.asarray(Image.open(source)), np.asarray(Image.open(os.path.join(out, "CampSigns.png")))
    assert a.shape == b.shape
    diff = (a != b).any(axis=2)
    ys, xs = np.nonzero(diff)
    inside = np.zeros_like(diff)
    inside[box[1]:box[1] + 256, box[0]:box[0] + 256] = True
    print("mode", Image.open(source).mode, "size", a.shape, "changed", diff.sum(), "x", xs.min(), xs.max(), "y", ys.min(), ys.max(), "| changed outside cell 14:", (diff & ~inside).sum(), "| cell 14 was empty:", not a[inside][:, 3].any())


if __name__ == "__main__":
    repo, out = sys.argv[1:3]
    clan(os.path.join(out, "ui_clan.png"))
    friends(os.path.join(out, "ui_friends.png"))
    chat(os.path.join(out, "ui_chat.png"))
    sign_cell(repo, out)
