"""Draws the app icon: four pastel tiles (a ball, a star, a flower and the snake) on deep lavender.

Usage: python3 -I docs/branding/make_icon.py Assets/Branding docs/screenshots/app-icon.png
Writes icon-background.png, icon-foreground.png (the two Android adaptive layers) and
icon-legacy.png (both flattened, with rounded corners), and a preview picture of how launchers may crop it at the second path. Afterwards run the Unity
menu item Kraine Arcade / Apply App Icon if the file names changed.
"""
from PIL import Image, ImageDraw, ImageFilter
import math, sys

OUT = sys.argv[1]
PREVIEW = sys.argv[2]
N = 1024; SS = 2; M = N * SS
INK = (74, 62, 86, 255); PINK = (249, 160, 180, 255); LAV = (184, 170, 236, 255)
MINT = (160, 218, 196, 255); BUTTER = (246, 210, 108, 255); WHITE = (255, 255, 255, 255)

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)

def background():
    img = Image.new("RGBA", (M, M)); px = img.load()
    top, bottom = (124, 108, 170), (78, 66, 118)
    for y in range(M):
        c = lerp(top, bottom, y / M)
        for x in range(M): px[x, y] = c
    for cx, cy, r, col in ((140, 120, 380, LAV), (900, 900, 420, PINK), (930, 130, 260, MINT)):
        layer = Image.new("RGBA", (M, M), (0, 0, 0, 0))
        ImageDraw.Draw(layer).ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=col[:3] + (60,))
        img.alpha_composite(layer)
    return img

def foreground():
    img = Image.new("RGBA", (M, M), (0, 0, 0, 0))
    k = 0.72  # keeps everything inside the adaptive-icon safe circle
    def P(x, y): return ((512 + (x - 512) * k) * SS, (512 + (y - 512) * k) * SS)
    def B(x0, y0, x1, y1):
        a = P(x0, y0); b = P(x1, y1); return [a[0], a[1], b[0], b[1]]
    def C(cx, cy, r): return B(cx - r, cy - r, cx + r, cy + r)
    def star(d, cx, cy, r, fill):
        pts = []
        for i in range(8):
            a = math.pi / 4 * i - math.pi / 2; rad = r if i % 2 == 0 else r * 0.3
            pts.append(P(cx + math.cos(a) * rad, cy + math.sin(a) * rad))
        d.polygon(pts, fill=fill)
    cols = [PINK, MINT, BUTTER, LAV]
    pos = [(110, 110), (530, 110), (110, 530), (530, 530)]
    rad = 90 * k * SS
    sh = Image.new("RGBA", (M, M), (0, 0, 0, 0)); ds = ImageDraw.Draw(sh)
    for x, y in pos: ds.rounded_rectangle(B(x, y + 22, x + 384, y + 406), radius=rad, fill=(74, 62, 86, 80))
    img.alpha_composite(sh.filter(ImageFilter.GaussianBlur(12 * SS)))
    d = ImageDraw.Draw(img)
    for (x, y), c in zip(pos, cols): d.rounded_rectangle(B(x, y, x + 384, y + 384), radius=rad, fill=c)
    # Pink tile: a ball with a shine. Mint tile: a sparkle.
    d.ellipse(C(302, 302, 112), fill=lerp(PINK, WHITE, .38)); d.ellipse(C(268, 266, 28), fill=(255, 255, 255, 220))
    star(d, 722, 302, 122, WHITE)
    # Butter tile: a flower.
    for i in range(6):
        a = math.pi / 3 * i; d.ellipse(C(302 + math.cos(a) * 72, 722 + math.sin(a) * 72, 50), fill=WHITE)
    d.ellipse(C(302, 722, 44), fill=(246, 176, 96, 255))
    # Lavender tile: the snake, with a face.
    for i, (cx, cy) in enumerate(((628, 742), (708, 702), (790, 724), (846, 650))):
        d.ellipse(C(cx, cy, 50 - i * 3), fill=lerp(LAV, WHITE, .42 + i * .1))
    hx, hy = 846, 646
    for ex in (-26, 26): d.ellipse(C(hx + ex, hy - 8, 12), fill=INK)
    d.arc(B(hx - 28, hy - 6, hx + 28, hy + 34), start=20, end=160, fill=INK, width=int(7 * k * SS))
    return img

bg = background().resize((N, N), Image.LANCZOS)
fg = foreground().resize((N, N), Image.LANCZOS)
bg.convert("RGB").save(f"{OUT}/icon-background.png")
fg.save(f"{OUT}/icon-foreground.png")

def masked(img, shape, radius=0.0):
    m = Image.new("L", (N * 2, N * 2), 0)
    dm = ImageDraw.Draw(m)
    if shape == "circle": dm.ellipse([0, 0, N * 2 - 1, N * 2 - 1], fill=255)
    else: dm.rounded_rectangle([0, 0, N * 2 - 1, N * 2 - 1], radius=int(N * 2 * radius), fill=255)
    m = m.resize((N, N), Image.LANCZOS)
    out = Image.new("RGBA", (N, N), (0, 0, 0, 0)); out.paste(img, (0, 0), m)
    return out

# The two layers stacked, and the default icon (the whole picture with softly rounded corners).
flat = bg.copy(); flat.alpha_composite(fg)
masked(flat, "rect", 0.2).save(f"{OUT}/icon-legacy.png")
prev = Image.new("RGBA", (N * 3 + 80, N + 40), (255, 247, 232, 255))
for i, (shape, r) in enumerate((("rect", 0.2), ("circle", 0), ("rect", 0.3))):
    prev.alpha_composite(masked(flat, shape, r), (20 + i * (N + 20), 20))
prev.convert("RGB").resize((prev.width // 3, prev.height // 3), Image.LANCZOS).save(PREVIEW)
