"""Draws the weather icons of the raid window (Resources/Icons/weather_*.png): flat, cream, one accent, readable at 40 px.

Usage: python tools/ui_weather_icons.py [OUT_DIR]   (names: Raid/Weather/WeatherPlan.cs, WeatherText.Icon)
"""
import math
import os
import sys
from PIL import Image, ImageDraw

S, K = 128, 4
CREAM, GREY, BLUE, GOLD, WHITE = (240, 230, 212), (176, 184, 190), (134, 190, 226), (255, 200, 92), (232, 242, 250)


def cloud(d, y=0, color=CREAM, x=0, k=1.0):
    def at(a, b):
        return ((64 + (a - 64) * k + x) * K, (b + y) * K if k == 1 else (52 + (b - 52) * k + y) * K)
    for cx, cy, r in ((40, 56, 20), (64, 42, 26), (90, 55, 21)):
        a, b = at(cx - r, cy - r), at(cx + r, cy + r)
        d.ellipse((*a, *b), fill=color)
    d.rounded_rectangle((*at(20, 50), *at(111, 76)), 13 * K, fill=color)


def line(d, a, b, w, color):
    d.line((a[0] * K, a[1] * K, b[0] * K, b[1] * K), fill=color, width=int(w * K))
    for p in (a, b):
        d.ellipse(((p[0] - w / 2) * K, (p[1] - w / 2) * K, (p[0] + w / 2) * K, (p[1] + w / 2) * K), fill=color)


def sun(d, cx, cy, r, rays=True):
    d.ellipse(((cx - r) * K, (cy - r) * K, (cx + r) * K, (cy + r) * K), fill=GOLD)
    for i in range(8 if rays else 0):
        a = math.pi * i / 4
        line(d, (cx + math.cos(a) * r * 1.42, cy + math.sin(a) * r * 1.42), (cx + math.cos(a) * r * 1.85, cy + math.sin(a) * r * 1.85), 8, GOLD)


def flake(d, x, y, r):
    for i in range(3):
        a = math.pi * i / 3 + math.pi / 6
        line(d, (x - math.cos(a) * r, y - math.sin(a) * r), (x + math.cos(a) * r, y + math.sin(a) * r), 4.5, WHITE)


def strokes(d, xs, top, long, w=7):
    for i, x in enumerate(xs):
        y = top + (6 if i % 2 else 0)
        line(d, (x, y), (x - long * 0.35, y + long), w, BLUE)


def bolt(d):
    d.polygon([(x * K, y * K) for x, y in ((70, 74), (50, 100), (63, 100), (55, 124), (82, 93), (68, 93), (78, 74))], fill=GOLD)


def sunny(d): sun(d, 64, 64, 27)
def cloudy(d): cloud(d, 6, GREY, 14, 0.8); cloud(d, 20)
def drizzle(d): cloud(d, 4); strokes(d, (50, 84), 92, 14)
def rain(d): cloud(d); strokes(d, (38, 60, 82, 104), 88, 24)
def storm(d): cloud(d, 0, GREY); strokes(d, (36, 104), 88, 24); bolt(d)
def snow(d): cloud(d); flake(d, 38, 96, 9); flake(d, 66, 110, 9); flake(d, 94, 96, 9)
def blizzard(d): cloud(d, 0, GREY); flake(d, 34, 94, 9); flake(d, 62, 94, 9); flake(d, 90, 94, 9); flake(d, 48, 115, 9); flake(d, 76, 115, 9)


def fog(d):
    cloud(d, -4)
    for a, b, y in ((26, 102, 86), (16, 86, 101), (38, 110, 116)):
        line(d, (a, y), (b, y), 8, GREY)


def none(d):
    line(d, (22, 104), (64, 34), 9, GREY); line(d, (64, 34), (106, 104), 9, GREY); line(d, (22, 104), (106, 104), 9, GREY)
    d.pieslice((46 * K, 68 * K, 82 * K, 140 * K), 180, 360, fill=GREY)


out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/_Project/Resources/Icons")
for draw in (sunny, cloudy, drizzle, rain, storm, fog, snow, blizzard, none):
    im = Image.new("RGBA", (S * K, S * K), (240, 230, 212, 0))
    draw(ImageDraw.Draw(im))
    im.resize((S, S), Image.LANCZOS).save(os.path.join(out, f"weather_{draw.__name__}.png"))
