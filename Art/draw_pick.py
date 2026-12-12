"""Render the Rebinding Mod Fret Pick, based on the Custom Songs icon by its contributors.

Run with Python 3.12 and Pillow 13. Pass an optional destination directory.
See the accompanying LICENSE for attribution and terms.
"""

from math import hypot
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter
import sys


SIZE = 256
SUPERSAMPLE = 12
CANVAS = (SIZE * SUPERSAMPLE,) * 2


def scale(value):
    return round(value * SUPERSAMPLE)


def points_px(points):
    return [(scale(x), scale(y)) for x, y in points]


def curve(start, segments):
    points = [start]
    x0, y0 = start
    for x1, y1, x2, y2, x3, y3 in segments:
        for index in range(1, 97):
            t = index / 96
            u = 1 - t
            points.append((u**3 * x0 + 3 * u**2 * t * x1 + 3 * u * t**2 * x2 + t**3 * x3,
                           u**3 * y0 + 3 * u**2 * t * y1 + 3 * u * t**2 * y2 + t**3 * y3))
        x0, y0 = x3, y3
    return points


def polygon_mask(points):
    mask = Image.new("L", CANVAS)
    ImageDraw.Draw(mask).polygon(points_px(points), fill=255)
    return mask


def gradient(stops):
    layer = Image.new("RGB", CANVAS)
    draw = ImageDraw.Draw(layer)
    for y in range(CANVAS[1]):
        position = y / (CANVAS[1] - 1)
        for (low, start), (high, end) in zip(stops, stops[1:]):
            if low <= position <= high:
                progress = (position - low) / (high - low)
                color = tuple(round(a + (b - a) * progress) for a, b in zip(start, end))
                draw.line((0, y, CANVAS[0], y), fill=color)
                break
    return layer


def radial_mask(cx, cy, radius_x, radius_y, opacity):
    field = Image.new("L", CANVAS)
    field.putdata([
        round(255 * opacity * max(0, 1 - hypot((x / SUPERSAMPLE - cx) / radius_x,
                                                (y / SUPERSAMPLE - cy) / radius_y)) ** 2)
        for y in range(CANVAS[1]) for x in range(CANVAS[0])
    ])
    return field


def color_fill(canvas, color, mask):
    canvas.paste(color, (0, 0), mask)


def stroke(layer, points, color, width):
    ImageDraw.Draw(layer).line(points_px(points), fill=color, width=scale(width), joint="curve")


def rounded(layer, bounds, radius, fill, outline=None, width=1):
    ImageDraw.Draw(layer).rounded_rectangle(tuple(map(scale, bounds)), radius=scale(radius), fill=fill,
                                             outline=outline, width=scale(width))


def make_pick():
    canvas = gradient(((0, (17, 34, 71)), (0.54, (12, 25, 51)), (1, (6, 15, 32))))
    color_fill(canvas, (56, 87, 141), radial_mask(116, 97, 163, 163, 0.61))
    pick = curve((128, 22), (
        (174, 22, 211, 33, 223, 52), (233, 66, 229, 89, 219, 114),
        (204, 152, 174, 200, 145, 224), (139, 229, 134, 233, 128, 233),
        (122, 233, 117, 229, 111, 224), (82, 200, 52, 152, 37, 114),
        (27, 89, 23, 66, 33, 52), (45, 33, 82, 22, 128, 22),
    ))
    shadow = polygon_mask([(x, y + 5) for x, y in pick]).filter(ImageFilter.GaussianBlur(scale(5)))
    color_fill(canvas, (5, 13, 26), shadow.point(lambda alpha: round(alpha * 0.8)))
    finish = gradient(((0, (255, 150, 49)), (0.56, (213, 69, 22)), (1, (127, 24, 19))))
    canvas.paste(finish, (0, 0), polygon_mask(pick))
    stroke(canvas, pick, "#ffbc79", 3)
    bevel = curve((44, 58), ((57, 39, 100, 31, 128, 31), (155, 31, 191, 37, 210, 51)))
    stroke(canvas, bevel, "#ffcf92", 1.5)
    marker_top = 170
    # The R and M use the same cap height and fret spacing as the CS pick.
    letter_mask = Image.new("L", canvas.size)
    bowl = curve((0, 0), (
        (0, 0, 23, 0, 27, 0), (45, 0, 56, 10.5, 56, 28),
        (56, 42, 49, 50.5, 38, 55), (38, 55, 60, 92, 60, 92),
    ))
    r = bowl + [(39.5, 92), (20.5, 57), (17.5, 57), (17.5, 92), (0, 92)]
    hole = curve((17.5, 17), (
        (17.5, 17, 26, 17, 27, 17), (34.5, 17, 38.5, 21, 38.5, 28),
        (38.5, 35.5, 34.5, 40, 27, 40), (26, 40, 17.5, 40, 17.5, 40),
    ))
    m = [(0, 92), (0, 0), (17, 0), (33, 37.5), (49, 0), (66, 0),
         (66, 92), (49, 92), (49, 39), (38, 65), (28, 65), (17, 39), (17, 92)]
    draw = ImageDraw.Draw(letter_mask)
    # Keep the outside corners clear of the two sloping edges at small sizes.
    def glyph(points, offset):
        return points_px([((x + offset) * 0.95, y) for x, y in points])

    draw.polygon(glyph(r, 0), fill=255)
    draw.polygon(glyph(hole, 0), fill=0)
    draw.polygon(glyph(m, 68), fill=255)
    ink = letter_mask.crop(letter_mask.getbbox())

    # Centre the ink between the bevel and the markers with space for the shadow.
    center_x = 128
    center_y = (44 + marker_top) / 2 - 1.5
    left = round(scale(center_x) - ink.width / 2)
    top = round(scale(center_y) - ink.height / 2)
    canvas.paste("#9c2810", (left, top + scale(2.6)), ink)
    canvas.paste("#ffffff", (left, top), ink)
    for index, tint in enumerate(("#71d7a2", "#ef727f", "#f4ce6b", "#7ecafa", "#f1a370")):
        left = 85.5 + index * 18.5
        rounded(canvas, (left, marker_top, left + 11, 176), 2.6, tint)
    return canvas


if __name__ == "__main__":
    destination = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parent
    destination.mkdir(parents=True, exist_ok=True)
    artwork = make_pick().resize((1024, 1024), Image.Resampling.LANCZOS)
    artwork.save(destination / "pick-1024.png", optimize=True)
    package_icon = artwork.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    package_icon.save(destination / "icon.png", optimize=True)
    artwork.save(destination / "StageTourRebinding.ico", format="ICO",
                 sizes=[(n, n) for n in (16, 24, 32, 48, 64, 96, 128, 256)])
