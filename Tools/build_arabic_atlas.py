"""Rasterize the bundled Noto Sans Arabic glyphs with Pillow and fontTools."""
from pathlib import Path
import json

from PIL import Image, ImageDraw, ImageFont
from fontTools.ttLib import TTFont

resources = Path(__file__).resolve().parents[1] / "Assets/FirstResponse/Resources"
font_path = resources / "NotoSansArabic.ttf"
size = 60
font = ImageFont.truetype(str(font_path), size, layout_engine=ImageFont.Layout.BASIC)
cmap = TTFont(font_path).getBestCmap()
characters = set(range(32, 127)) | set(range(0x600, 0x700)) | set(range(0xFB50, 0xFEFF)) | set(range(0x2000, 0x2070)) | {0xB7}
atlas = Image.new("RGBA", (2048, 4096), (255, 255, 255, 0))
draw = ImageDraw.Draw(atlas)
glyphs = []
x = y = 2
row_height = 0
for code in sorted(characters & cmap.keys()):
    character = chr(code)
    left, top, right, bottom = font.getbbox(character, anchor="ls")
    width, height = right - left, bottom - top
    if x + width + 2 > atlas.width:
        x, y, row_height = 2, y + row_height + 3, 0
    if y + height + 2 >= atlas.height:
        raise ValueError("Font atlas is too small")
    if width and height:
        draw.text((x - left, y - top), character, font=font, fill=(255, 255, 255, 255), anchor="ls")
    glyphs.append(dict(code=code, x=x, y=y, w=width, h=height, left=left, top=top, advance=font.getlength(character)))
    x += width + 4
    row_height = max(row_height, height)

with (resources / "ArabicGlyphs.bytes").open("wb") as output:
    atlas.crop((0, 0, atlas.width, y + row_height + 3)).save(output, format="PNG")
(resources / "ArabicGlyphMetrics.json").write_text(json.dumps(dict(size=size, glyphs=glyphs), separators=(",", ":")), encoding="utf-8")

