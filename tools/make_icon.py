"""python -I tools/make_icon.py
Draws release/icon.png (256x256) with code alone: a terminal screen with a list in headed sections, a knife on top."""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
K = 4
N = 256 * K
s = lambda *v: [x * K for x in v]
im = Image.new("RGB", (N, N), (13, 16, 20))
d = ImageDraw.Draw(im)
GREEN, DIM, ORANGE, METAL, DARK = (60, 230, 90), (30, 110, 50), (255, 106, 0), (170, 180, 190), (60, 66, 74)
# the terminal's screen
d.rectangle(s(24, 24, 232, 232), outline=DARK, width=8 * K)
d.rectangle(s(34, 34, 222, 222), fill=(8, 20, 10))
# three sections: a heading bar and short item lines under it
y = 50
for heading, rows in ((ORANGE, 2), (GREEN, 3), (GREEN, 2)):
    d.rectangle(s(50, y, 140, y + 12), fill=heading)
    y += 22
    for r in range(rows):
        d.rectangle(s(62, y, 62 + 110 - r * 18, y + 7), fill=DIM)
        y += 15
    y += 8
# a knife beside the first section
d.polygon([(160 * K, 74 * K), (210 * K, 48 * K), (204 * K, 62 * K), (168 * K, 80 * K)], fill=METAL)
d.line(s(150, 80, 166, 76), fill=ORANGE, width=8 * K)
os.makedirs(os.path.join(ROOT, "release"), exist_ok=True)
out = os.path.join(ROOT, "release", "icon.png")
im.resize((256, 256), Image.LANCZOS).save(out)
print("saved", out, os.path.getsize(out), "bytes")
