"""Sabotage icons in the style of the game's "commsdown" icon: a white ring and slash outlined in dark red, the symbol
of the sabotage on top (the slash goes behind it). Drawn at 8x, then brought down to 72x72 (the size of commsdown)."""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = sys.argv[1]
S = 8
SIZE = 72 * S
C = SIZE / 2
RED = (156, 36, 24, 255)
WHITE = (255, 255, 255, 255)
OUTLINE = 2 * S + 1  # dark red border around the white shapes


def mask():
    return Image.new("L", (SIZE, SIZE), 0)


def layer(shape):
    """The white shape with its dark red border."""
    border = shape.filter(ImageFilter.MaxFilter(2 * OUTLINE + 1))
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    out.paste(RED, (0, 0), border)
    out.paste(WHITE, (0, 0), shape)
    return out


def ring_and_slash():
    m = mask()
    d = ImageDraw.Draw(m)
    r_out, width = 33 * S, 7 * S
    d.ellipse((C - r_out, C - r_out, C + r_out, C + r_out), fill=255)
    r_in = r_out - width
    d.ellipse((C - r_in, C - r_in, C + r_in, C + r_in), fill=0)
    # Slash from top left to bottom right, inside the ring.
    a = math.radians(45)
    half = 6.5 * S / 2
    reach = r_in + width / 2  # into the ring: no border where they meet
    dx, dy = math.cos(a) * reach, math.sin(a) * reach
    nx, ny = -math.sin(a) * half, math.cos(a) * half
    d.polygon([(C - dx + nx, C - dy + ny), (C + dx + nx, C + dy + ny), (C + dx - nx, C + dy - ny), (C - dx - nx, C - dy - ny)], fill=255)
    return m


def bolt():
    m = mask()
    pts = [(3, -21), (-10, 3), (-2, 3), (-6, 22), (11, -4), (3, -4), (9, -21)]
    ImageDraw.Draw(m).polygon([(C + x * S, C + y * S) for x, y in pts], fill=255)
    return m


def radiation():
    m = mask()
    d = ImageDraw.Draw(m)
    r_c, r_in, r_out = 4.2 * S, 6.5 * S, 19 * S
    d.ellipse((C - r_c, C - r_c, C + r_c, C + r_c), fill=255)
    for start in (-120, 0, 120):  # PIL angles: clockwise from the right; one blade on top
        d.pieslice((C - r_out, C - r_out, C + r_out, C + r_out), start - 120, start - 60, fill=255)
        d.ellipse((C - r_in, C - r_in, C + r_in, C + r_in), fill=0)
    d.ellipse((C - r_c, C - r_c, C + r_c, C + r_c), fill=255)
    return m


def mushroom():
    m = mask()
    d = ImageDraw.Draw(m)
    # Cap: the top half of an ellipse, a flat bottom.
    w, h, top = 20 * S, 15 * S, C - 15 * S
    d.pieslice((C - w, top, C + w, top + 2 * h), 180, 360, fill=255)
    # Stem.
    sw, s_top, s_bottom = 6 * S, top + h - S, C + 17 * S
    d.rounded_rectangle((C - sw, s_top, C + sw, s_bottom), radius=3 * S, fill=255)
    return m


def mushroom_spots():
    """Dark red spots on the cap."""
    spots = mask()
    d = ImageDraw.Draw(spots)
    for x, y, r in ((-9, -6, 3.2), (4, -10, 3.6), (12, -3, 2.6), (-1, -2, 2.2)):
        d.ellipse((C + (x - r) * S, C + (y - r) * S, C + (x + r) * S, C + (y + r) * S), fill=255)
    return spots


def oxygen():
    m = mask()
    d = ImageDraw.Draw(m)
    # The O: a thick ring, drawn (the O of a font is too round or too thin at this size).
    ox, oy, rx, ry, t = C - 5 * S, C - 3 * S, 13 * S, 16 * S, 4 * S
    d.ellipse((ox - rx, oy - ry, ox + rx, oy + ry), fill=255)
    d.ellipse((ox - rx + t, oy - ry + t, ox + rx - t, oy + ry - t), fill=0)
    small = ImageFont.truetype("C:/Windows/Fonts/ariblk.ttf", 17 * S)
    d.text((C + 13 * S, C + 11 * S), "2", font=small, fill=255, anchor="mm")
    return m


def oxygen_hole():
    """The inside of the O, inside its border: see-through, the slash does not show through it."""
    m = mask()
    ox, oy, rx, ry, t = C - 5 * S, C - 3 * S, 11 * S, 14 * S, 5 * S
    ImageDraw.Draw(m).ellipse((ox - rx + t, oy - ry + t, ox + rx - t, oy + ry - t), fill=255)
    return m.filter(ImageFilter.MinFilter(2 * OUTLINE + 1))


def icon(name, symbol, extra=None, hole=None):
    out = layer(ring_and_slash())
    out.alpha_composite(layer(symbol))
    if extra is not None:
        out.paste(RED, (0, 0), extra)
    if hole is not None:
        out.paste((0, 0, 0, 0), (0, 0), hole)
    out = out.resize((72, 72), Image.LANCZOS)
    out.save(os.path.join(OUT, f"sabotage{name}.png"))
    return out


icons = {
    "Lights": icon("Lights", bolt()),
    "Reactor": icon("Reactor", radiation()),
    "Oxygen": icon("Oxygen", oxygen()),
    "Mushroom": icon("Mushroom", mushroom(), mushroom_spots()),
}

# Preview: the game's commsdown first, then ours, x4 on the dark background of the buttons.
comms = Image.open(os.path.join(OUT, "commsdown.png")).convert("RGBA")
row = [comms] + list(icons.values())
sheet = Image.new("RGBA", (len(row) * 300, 300), (45, 45, 45, 255))
for i, im in enumerate(row):
    sheet.alpha_composite(im.resize((288, 288), Image.NEAREST), (i * 300 + 6, 6))
sheet.save(os.path.join(OUT, "preview_x4.png"))
small = Image.new("RGBA", (len(row) * 80, 80), (45, 45, 45, 255))
for i, im in enumerate(row):
    small.alpha_composite(im, (i * 80 + 4, 4))
small.save(os.path.join(OUT, "preview_x1.png"))
