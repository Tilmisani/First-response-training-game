"""Create tileable original room material textures for the Built-in renderer."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageFilter

out = Path(__file__).resolve().parents[1] / "Assets/FirstResponse/Art/Surfaces"
out.mkdir(parents=True, exist_ok=True)
side = 256

for name, seed, pattern in [
    ("Terrazzo", 41, "fleck"),
    ("Oak", 53, "wood"),
    ("Rubber", 61, "rubber"),
    ("Stone", 73, "stone"),
    ("Textile", 81, "textile"),
    ("Ceramic", 91, "tile"),
]:
    rng = Random(seed)
    tile = Image.new("L", (side, side))
    tile.putdata([max(0, min(255, round(rng.gauss(222, 5)))) for _ in range(side**2)])
    draw = ImageDraw.Draw(tile)
    if pattern == "fleck":
        for _ in range(480):
            x, y = rng.randrange(side), rng.randrange(side)
            width, height = rng.randrange(1, 5), rng.randrange(1, 4)
            draw.polygon([(x, y), (x + width, y + 1), (x + width - 1, y + height), (x + 1, y + height + 1)], fill=rng.randrange(155, 242))
    elif pattern == "wood":
        for y in range(0, side, 2):
            draw.line([(0, y), (side, y)], fill=rng.randrange(173, 237))
        draw.line([(0, 0), (side, 0)], fill=139, width=2)
        draw.line([(0, 128), (side, 128)], fill=139, width=2)
    elif pattern == "rubber":
        for y in range(0, side, 4):
            for x in range(0, side, 4):
                draw.point((x, y), fill=194)
    elif pattern == "stone":
        tile = tile.filter(ImageFilter.GaussianBlur(.6))
    elif pattern == "textile":
        for y in range(0, side, 4):
            draw.line([(0, y), (side, y)], fill=190)
        for x in range(2, side, 4):
            draw.line([(x, 0), (x, side)], fill=209)
    else:
        draw.line([(0, 0), (side, 0)], fill=163, width=2)
        draw.line([(0, 128), (side, 128)], fill=163, width=2)
        draw.line([(0, 0), (0, side)], fill=163, width=2)
        draw.line([(128, 0), (128, side)], fill=163, width=2)
    tile.convert("RGB").save(out / f"{name}.png", optimize=True)
