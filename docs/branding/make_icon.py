from PIL import Image, ImageDraw, ImageFilter
import math, sys
OUT = sys.argv[1]
N = 1024; SS = 2; M = N * SS
INK = (74, 62, 86, 255); PINK = (249, 160, 180, 255); LAV = (184, 170, 236, 255); LAV_D = (150, 134, 214, 255)
MINT = (160, 218, 196, 255); BUTTER = (246, 210, 108, 255); WHITE = (255, 255, 255, 255)

def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

def background():
    img = Image.new("RGBA", (M, M))
    px = img.load()
    top, bottom = (196, 236, 226), (150, 204, 240)
    for y in range(M):
        for x in range(0, M):
            t = (y * 0.75 + x * 0.25) / M
            px[x, y] = lerp(top, bottom, t) + (255,)
    for cx, cy, r, a in ((200, 880, 420, 40), (900, 200, 300, 45), (860, 900, 220, 35)):
        layer = Image.new("RGBA", (M, M), (0, 0, 0, 0))
        ImageDraw.Draw(layer).ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=(255, 255, 255, a))
        img.alpha_composite(layer)
    return img

def star(d, cx, cy, r, fill):
    pts = []
    for i in range(8):
        a = math.pi / 4 * i - math.pi / 2
        rad = r if i % 2 == 0 else r * 0.3
        pts.append(((cx + math.cos(a) * rad) * SS, (cy + math.sin(a) * rad) * SS))
    d.polygon(pts, fill=fill)

def foreground():
    img = Image.new("RGBA", (M, M), (0, 0, 0, 0))
    sh = Image.new("RGBA", (M, M), (0, 0, 0, 0))
    k = 0.86  # keep everything inside the adaptive-icon safe circle
    def P(x, y): return ((512 + (x - 512) * k) * SS, (512 + (y - 512) * k) * SS)
    def box(x0, y0, x1, y1):
        a = P(x0, y0); b = P(x1, y1); return [a[0], a[1], b[0], b[1]]
    def circ(cx, cy, r):
        return box(cx - r, cy - r, cx + r, cy + r)
    dsh = ImageDraw.Draw(sh)
    d = ImageDraw.Draw(img)
    # Soft shadow under everything.
    dsh.rounded_rectangle(box(252, 690, 772, 820), radius=60 * SS, fill=(74, 62, 86, 70))
    dsh.ellipse(circ(512 + 14, 335 + 26, 160), fill=(74, 62, 86, 60))
    sh = sh.filter(ImageFilter.GaussianBlur(14 * SS))
    img.alpha_composite(sh)
    d = ImageDraw.Draw(img)
    # Base plate.
    d.rounded_rectangle(box(252, 640, 772, 790), radius=70 * SS, fill=LAV_D)
    d.rounded_rectangle(box(252, 620, 772, 770), radius=70 * SS, fill=LAV)
    d.rounded_rectangle(box(300, 636, 724, 676), radius=20 * SS, fill=(212, 202, 246, 255))
    # Buttons.
    for cx, col in ((372, MINT), (652, BUTTER)):
        d.ellipse(circ(cx, 724, 34), fill=lerp(col, INK, 0.25))
        d.ellipse(circ(cx, 716, 34), fill=col)
        d.ellipse(circ(cx - 9, 705, 9), fill=(255, 255, 255, 170))
    # Shaft.
    d.rounded_rectangle(box(480, 330, 544, 650), radius=32 * SS, fill=INK)
    d.ellipse(box(440, 600, 584, 672), fill=LAV_D)
    d.ellipse(box(448, 590, 576, 650), fill=(116, 100, 140, 255))
    # Ball with a face.
    d.ellipse(circ(512, 330, 168), fill=lerp(PINK, INK, 0.18))
    d.ellipse(circ(512, 320, 168), fill=PINK)
    d.ellipse(circ(440, 250, 40), fill=(255, 255, 255, 120))
    d.ellipse(box(425, 232, 465, 292), fill=(255, 255, 255, 230))
    for cx in (452, 572):
        d.ellipse(box(cx - 20, 305, cx + 20, 365), fill=INK)
        d.ellipse(box(cx - 8, 315, cx + 4, 331), fill=WHITE)
    d.arc(box(462, 340, 562, 410), start=20, end=160, fill=INK, width=int(14 * SS))
    d.ellipse(circ(406, 372, 20), fill=(240, 120, 150, 140))
    d.ellipse(circ(618, 372, 20), fill=(240, 120, 150, 140))
    # Sparkles.
    star(d, 512 + (740 - 512) * k, 512 + (210 - 512) * k, 46 * k, BUTTER)
    star(d, 512 + (300 - 512) * k, 512 + (380 - 512) * k - 120 * k, 32 * k, WHITE)
    return img

bg = background().resize((N, N), Image.LANCZOS)
fg = foreground().resize((N, N), Image.LANCZOS)
bg.convert("RGB").save(f"{OUT}/icon-background.png")
fg.save(f"{OUT}/icon-foreground.png")

square = bg.copy(); square.alpha_composite(fg)
# Legacy square icon with softly rounded corners, full art.
mask = Image.new("L", (N * 2, N * 2), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, N * 2 - 1, N * 2 - 1], radius=int(N * 2 * 0.2), fill=255)
mask = mask.resize((N, N), Image.LANCZOS)
legacy = Image.new("RGBA", (N, N), (0, 0, 0, 0)); legacy.paste(square, (0, 0), mask)
legacy.save(f"{OUT}/icon-legacy.png")
# Round icon.
cm = Image.new("L", (N * 2, N * 2), 0)
ImageDraw.Draw(cm).ellipse([0, 0, N * 2 - 1, N * 2 - 1], fill=255)
cm = cm.resize((N, N), Image.LANCZOS)
rnd = Image.new("RGBA", (N, N), (0, 0, 0, 0)); rnd.paste(square, (0, 0), cm)
rnd.save(f"{OUT}/icon-round.png")
# A preview with how launchers may crop it.
prev = Image.new("RGBA", (N * 3 + 80, N + 40), (255, 247, 232, 255))
prev.alpha_composite(legacy, (20, 20)); prev.alpha_composite(rnd, (N + 40, 20))
sq = bg.copy(); sq.alpha_composite(fg)
sqm = Image.new("L", (N * 2, N * 2), 0)
ImageDraw.Draw(sqm).rounded_rectangle([0, 0, N * 2 - 1, N * 2 - 1], radius=int(N * 2 * 0.3), fill=255)
sqm = sqm.resize((N, N), Image.LANCZOS)
squircle = Image.new("RGBA", (N, N), (0, 0, 0, 0)); squircle.paste(sq, (0, 0), sqm)
prev.alpha_composite(squircle, (N * 2 + 60, 20))
prev.convert("RGB").resize((prev.width // 3, prev.height // 3), Image.LANCZOS).save(f"{OUT}/preview.png")
