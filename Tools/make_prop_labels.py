"""Printed labels for the injury props modelled in injury_props.py (CC0, made for this project).

The brands are invented. The labels carry the details a first-aider would read: the snack's
peanut allergen warning, the sterile gauze swab size and the toothpaste's name.

Usage: python make_prop_labels.py <output folder>
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

FONTS = 'C:/Windows/Fonts/'


def font(size, bold=True):
    for name in (('arialbd.ttf', 'segoeuib.ttf') if bold else ('arial.ttf', 'segoeui.ttf')):
        try:
            return ImageFont.truetype(FONTS + name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def centred(draw, xy, text, f, fill):
    box = draw.textbbox((0, 0), text, font=f)
    draw.text((xy[0] - (box[2] - box[0]) / 2, xy[1] - (box[3] - box[1]) / 2 - box[1]), text, font=f, fill=fill)


def peanut(draw, cx, cy, s, angle):
    """A peanut in its shell: two overlapping lobes with a waist and a light net texture."""
    c, si = math.cos(angle), math.sin(angle)
    for k in (-1, 1):
        x, y = cx + c * k * s * .55, cy + si * k * s * .55
        draw.ellipse((x - s * .62, y - s * .55, x + s * .62, y + s * .55), fill=(214, 168, 104), outline=(150, 104, 52), width=3)
    for k in range(-3, 4):
        x, y = cx + c * k * s * .22, cy + si * k * s * .22
        draw.line((x - si * s * .4, y + c * s * .4, x + si * s * .4, y - c * s * .4), fill=(176, 128, 70), width=2)


def snack(folder):
    w, h = 1024, 512
    im = Image.new('RGB', (w, h), (196, 40, 32))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 150, w, 330), fill=(246, 206, 72))
    d.rectangle((0, 144, w, 150), fill=(255, 240, 200))
    d.rectangle((0, 330, w, 336), fill=(255, 240, 200))
    centred(d, (395, 92), 'PEANUT CRUNCH', font(92), (255, 246, 226))
    centred(d, (395, 240), 'peanut butter biscuits', font(64, False), (120, 30, 20))
    for i, (x, y, s, a) in enumerate(((820, 120, 62, .5), (900, 230, 54, -.4), (790, 300, 58, 1.2), (930, 380, 40, .2))):
        peanut(d, x, y, s, a)
    # Allergen panel, as on real packaging.
    d.rounded_rectangle((60, 360, 700, 480), 16, fill=(255, 255, 255))
    d.text((84, 372), 'ALLERGY ADVICE', font=font(34), fill=(30, 30, 30))
    d.text((84, 418), 'Contains: PEANUTS, wheat, milk', font=font(34, False), fill=(30, 30, 30))
    d.text((760, 440), '6 biscuits  150 g', font=font(30, False), fill=(255, 236, 214))
    im.save(os.path.join(folder, 'SnackLabel.png'))


def toothpaste(folder):
    w, h = 1024, 512
    im = Image.new('RGB', (w, h), (246, 248, 248))
    d = ImageDraw.Draw(im)
    # u runs along the tube (shoulder at the left), v round it: the front face is the middle band.
    for x in range(w):
        y = 150 + 26 * math.sin(x / w * 2 * math.pi * 1.5)
        d.line((x, 0, x, y), fill=(16, 132, 140))
        d.line((x, h - y, x, h), fill=(16, 132, 140))
    d.rectangle((0, 0, 70, h), fill=(16, 132, 140))
    centred(d, (470, 230), 'FRESH MINT', font(96), (12, 92, 104))
    centred(d, (470, 310), 'fluoride toothpaste  75 ml', font(40, False), (60, 70, 74))
    d.rectangle((900, 0, w, h), fill=(230, 236, 236))
    im.save(os.path.join(folder, 'ToothpasteLabel.png'))


def gauze(folder):
    w = h = 512
    im = Image.new('RGB', (w, h), (244, 246, 244))
    d = ImageDraw.Draw(im)
    d.rectangle((0, 0, w, 96), fill=(22, 128, 92))
    centred(d, (w / 2, 48), 'STERILE', font(60), (255, 255, 255))
    # First-aid cross (white on green) - not the protected red-cross emblem.
    d.rectangle((196, 128, 316, 248), fill=(22, 128, 92))
    d.rectangle((242, 144, 270, 232), fill=(255, 255, 255))
    d.rectangle((212, 174, 300, 202), fill=(255, 255, 255))
    centred(d, (w / 2, 296), 'Gauze swabs', font(52), (30, 40, 36))
    centred(d, (w / 2, 352), '10 cm x 10 cm  8-ply', font(36, False), (50, 60, 56))
    centred(d, (w / 2, 404), 'Single use  Do not reuse', font(30, False), (50, 60, 56))
    d.rectangle((150, 440, 362, 486), outline=(22, 128, 92), width=4)
    centred(d, (w / 2, 463), 'STERILE  EO', font(28), (22, 128, 92))
    im.save(os.path.join(folder, 'GauzePouchLabel.png'))


if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    snack(out)
    toothpaste(out)
    gauze(out)
    print('labels written')
