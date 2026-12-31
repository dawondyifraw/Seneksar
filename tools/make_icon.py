#!/usr/bin/env python3
"""Build the Seneksar icon and hero artwork from a genuine Ethiopian Orthodox icon.

Source artwork:
  "Ethiopian - Triptych, Icon of the Virgin Mary", Detroit Institute of Arts (2002.3),
  public domain, via Wikimedia Commons. The central panel (Our Lady Mary with the
  Christ Child, archangels and saints) is used unaltered as the app's icon art.

The surrounding tile follows the "Midnight Aurora" theme: a deep indigo field with
soft periwinkle, rose and solar glows, and a clean periwinkle-to-amber gradient bezel
around the painting. No invented symbols — only geometry.
"""
from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "tools" / "art_src" / "triptych_full.jpg"
OUT = ROOT / "src" / "Seneksar" / "Assets" / "Images"
OUT.mkdir(parents=True, exist_ok=True)

# Central panel of the triptych holding the Virgin and Child with angels.
ART_CROP = (525, 45, 1437, 1175)

# ---------------------------------------------------------------------------
# 1. Hero / brand artwork: unaltered central panel.
# ---------------------------------------------------------------------------
src = Image.open(SRC).convert("RGB")
art = src.crop(ART_CROP)
art.save(OUT / "icon-art.png", optimize=True)

# ---------------------------------------------------------------------------
# 2. Application icon: the same icon set in a midnight tile with an aurora field
#    and a periwinkle-to-solar gradient bezel.
# ---------------------------------------------------------------------------
S = 2048
U = S / 1024.0


def p(x, y=None):
    if y is None:
        return (x[0] * U, x[1] * U)
    return (x * U, y * U)


def sc(v):
    return int(round(v * U))


def diagonal_gradient(size, top_left, bottom_right):
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    for y in range(h):
        for x in range(w):
            t = (x / max(1, w - 1) + y / max(1, h - 1)) / 2.0
            px[x, y] = tuple(int(top_left[i] + (bottom_right[i] - top_left[i]) * t) for i in range(3))
    return img


def radial_glow(size, center, radius, color, max_alpha):
    w, h = size
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    px = layer.load()
    cx, cy = center
    for y in range(max(0, cy - radius), min(h, cy + radius)):
        for x in range(max(0, cx - radius), min(w, cx + radius)):
            d = math.hypot(x - cx, y - cy) / radius
            if d < 1:
                a = int(max_alpha * (1 - d) ** 1.9)
                px[x, y] = (color[0], color[1], color[2], a)
    return layer


img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# Deep indigo field with cool aurora glows and a warm solar bloom.
bg_grad = diagonal_gradient((S, S), (22, 38, 82), (8, 13, 28))
bg = bg_grad.convert("RGBA")
bg = Image.alpha_composite(bg, radial_glow((S, S), (sc(250), sc(230)), sc(660), (124, 156, 255), 120))
bg = Image.alpha_composite(bg, radial_glow((S, S), (sc(830), sc(210)), sc(430), (255, 114, 133), 56))
bg = Image.alpha_composite(bg, radial_glow((S, S), (sc(800), sc(850)), sc(560), (245, 182, 76), 92))

mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([p(30, 30), p(994, 994)], radius=sc(222), fill=255)
img.paste(bg, (0, 0), mask)
d = ImageDraw.Draw(img)

# Quiet rim highlight so the tile reads on both light and dark taskbars.
d.rounded_rectangle([p(34, 34), p(990, 990)], radius=sc(218), outline=(72, 98, 168, 210), width=sc(6))
d.rounded_rectangle([p(46, 46), p(978, 978)], radius=sc(208), outline=(140, 166, 255, 46), width=sc(3))

# Artwork panel geometry.
art_x0, art_y0, art_x1, art_y1 = 172, 108, 852, 916
pad = 16
panel_w, panel_h = sc(art_x1 - art_x0), sc(art_y1 - art_y0)

# Gradient bezel: periwinkle (top-left) to solar amber (bottom-right).
ring_mask = Image.new("L", (S, S), 0)
rd = ImageDraw.Draw(ring_mask)
rd.rounded_rectangle([p(art_x0 - pad, art_y0 - pad), p(art_x1 + pad, art_y1 + pad)], radius=sc(58), fill=255)
rd.rounded_rectangle([p(art_x0 - 4, art_y0 - 4), p(art_x1 + 4, art_y1 + 4)], radius=sc(40), fill=0)
ring = diagonal_gradient((S, S), (146, 174, 255), (246, 184, 78)).convert("RGBA")
img.paste(ring, (0, 0), ring_mask)
d = ImageDraw.Draw(img)

# Soft dark keyline outside the bezel and a bright lip inside it.
d.rounded_rectangle([p(art_x0 - pad - 5, art_y0 - pad - 5), p(art_x1 + pad + 5, art_y1 + pad + 5)],
                    radius=sc(63), outline=(6, 10, 24, 200), width=sc(5))
d.rounded_rectangle([p(art_x0 - 2, art_y0 - 2), p(art_x1 + 2, art_y1 + 2)],
                    radius=sc(42), outline=(8, 13, 28, 235), width=sc(5))

# The painting itself, with rounded corners and a faint top inner shade.
panel = art.resize((panel_w, panel_h), Image.LANCZOS).convert("RGBA")
pmask = Image.new("L", (S, S), 0)
ImageDraw.Draw(pmask).rounded_rectangle(
    [p(art_x0, art_y0), p(art_x1, art_y1)], radius=sc(38), fill=255)
art_box = (sc(art_x0), sc(art_y0), sc(art_x1), sc(art_y1))
img.paste(panel, art_box, pmask.crop(art_box))

shade = Image.new("RGBA", (S, S), (0, 0, 0, 0))
sh = ImageDraw.Draw(shade)
sh.rectangle([p(art_x0, art_y0), p(art_x1, art_y0 + 40)], fill=(4, 8, 20, 70))
shade = shade.filter(ImageFilter.GaussianBlur(sc(12)))
shade.putalpha(Image.composite(shade.getchannel("A"), Image.new("L", (S, S), 0), pmask))
img = Image.alpha_composite(img, shade)

# ---------------------------------------------------------------------------
# Save
# ---------------------------------------------------------------------------
master = img.resize((512, 512), Image.LANCZOS)
master.save(OUT / "app-512.png")

icon_img = img.resize((256, 256), Image.LANCZOS)
sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (40, 40), (32, 32), (24, 24), (20, 20), (16, 16)]
icon_img.save(OUT / "app.ico", format="ICO", sizes=sizes)

# A clean 110x110 wizard bitmap on the midnight canvas colour for the installer.
wiz = Image.new("RGB", (220, 220), (10, 16, 32))
big = img.resize((196, 196), Image.LANCZOS)
wiz.paste(big, (12, 12), big)
wiz = wiz.resize((110, 110), Image.LANCZOS)
wiz.save(ROOT / "tools" / "wizard-small.bmp")

print("wrote", OUT / "app.ico", OUT / "app-512.png", OUT / "icon-art.png")
