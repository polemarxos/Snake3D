"""Generates the Meadow Snake app icon (low-poly snake coiled around an apple).

Writes Assets/Snake3D/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

S = 1024
SS = 3  # supersampling
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Snake3D", "Icon")


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def shade(c, k):
    return tuple(max(0, min(255, int(v * k))) for v in c[:3]) + (c[3],)


def background():
    img = Image.new("RGBA", (W, W))
    d = ImageDraw.Draw(img)
    top, bot = hexc("#AEE36B"), hexc("#2E8B3E")
    for y in range(W):
        t = y / W
        d.line([(0, y), (W, y)], fill=tuple(int(top[i] * (1 - t) + bot[i] * t) for i in range(3)) + (255,))
    # low-poly facets
    rnd = random.Random(4)
    step = W // 7
    pts = {}
    for gy in range(-1, 9):
        for gx in range(-1, 9):
            pts[(gx, gy)] = (gx * step + rnd.randint(-step // 3, step // 3), gy * step + rnd.randint(-step // 3, step // 3))
    for gy in range(-1, 8):
        for gx in range(-1, 8):
            a, b, c, e = pts[(gx, gy)], pts[(gx + 1, gy)], pts[(gx + 1, gy + 1)], pts[(gx, gy + 1)]
            for tri in ((a, b, c), (a, c, e)):
                k = rnd.uniform(-1, 1)
                col = (255, 255, 255, int(16 * k)) if k > 0 else (0, 40, 0, int(-22 * k))
                layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
                ImageDraw.Draw(layer).polygon(tri, fill=col)
                img = Image.alpha_composite(img, layer)
    return img


def poly(cx, cy, r, n, rot):
    return [(cx + r * math.cos(rot + i * 2 * math.pi / n), cy + r * math.sin(rot + i * 2 * math.pi / n)) for i in range(n)]


def gem(d, cx, cy, r, col, rot=0.0):
    """Low-poly ball: an octagon split into shaded facets, lit from the top-left."""
    n = 8
    p = poly(cx, cy, r, n, rot)
    for i in range(n):
        a, b = p[i], p[(i + 1) % n]
        mid = ((a[0] + b[0]) / 2 - cx, (a[1] + b[1]) / 2 - cy)
        light = (-mid[0] * 0.6 - mid[1] * 0.8) / r  # -1..1
        d.polygon([(cx, cy), a, b], fill=shade(col, 1.0 + 0.28 * light))
    # top highlight facet
    hp = poly(cx - r * 0.25, cy - r * 0.3, r * 0.38, 6, rot + 0.3)
    d.polygon(hp, fill=shade(col, 1.35))


def snake_layer():
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = W * 0.5, W * 0.56

    # shadow under everything
    sh = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([cx - W * 0.36, cy + W * 0.2, cx + W * 0.36, cy + W * 0.32], fill=(0, 30, 0, 90))
    img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(W * 0.02)))
    d = ImageDraw.Draw(img)

    # apple in the middle
    ar = W * 0.16
    acx, acy = cx, cy + W * 0.02
    gem(d, acx - ar * 0.32, acy, ar, hexc("#E53935"), 0.2)
    gem(d, acx + ar * 0.32, acy, ar, hexc("#E53935"), 0.6)
    d.polygon([(acx - ar * 0.06, acy - ar * 0.95), (acx + ar * 0.08, acy - ar * 0.95), (acx + ar * 0.18, acy - ar * 1.45), (acx + ar * 0.06, acy - ar * 1.45)], fill=hexc("#6D4C2F"))
    d.polygon([(acx + ar * 0.12, acy - ar * 1.2), (acx + ar * 0.75, acy - ar * 1.55), (acx + ar * 0.55, acy - ar * 1.05)], fill=hexc("#66BB6A"))
    d.polygon([(acx + ar * 0.12, acy - ar * 1.2), (acx + ar * 0.55, acy - ar * 1.05), (acx + ar * 0.3, acy - ar * 0.95)], fill=hexc("#43A047"))

    # snake body: spiral around the apple, tail -> head
    n = 46
    a0, a1 = math.radians(150), math.radians(150 + 330)
    segs = []
    for i in range(n):
        t = i / (n - 1)
        ang = a0 + (a1 - a0) * t
        rad = W * (0.33 - 0.03 * t)
        x = cx + math.cos(ang) * rad
        y = cy + math.sin(ang) * rad * 0.9
        r = W * (0.022 + 0.055 * min(1.0, t * 1.6))
        segs.append((x, y, r, ang))
    green_a, green_b = hexc("#5DBB3F"), hexc("#8FD94E")
    for i, (x, y, r, ang) in enumerate(segs):
        col = green_a if (i // 2) % 2 == 0 else green_b
        d.ellipse([x - r * 1.04, y - r * 1.04, x + r * 1.04, y + r * 1.04], fill=shade(col, 0.55))
        gem(d, x, y, r, col, ang)

    # head
    hx, hy, hr, ang = segs[-1]
    fx, fy = math.cos(ang + math.pi / 2), math.sin(ang + math.pi / 2)  # travel direction
    hx += fx * hr * 0.9
    hy += fy * hr * 0.9
    hr *= 1.45
    gem(d, hx, hy, hr * 1.02, shade(hexc("#4CAF50"), 0.6), 0)
    gem(d, hx, hy, hr, hexc("#66C84A"), 0.4)
    # tongue
    tx, ty = hx + fx * hr * 1.0, hy + fy * hr * 1.0
    ex, ey = hx + fx * hr * 1.75, hy + fy * hr * 1.75
    px, py = -fy, fx
    d.line([(tx, ty), (ex, ey)], fill=hexc("#E53950"), width=int(W * 0.012))
    for s in (-1, 1):
        d.line([(ex, ey), (ex + fx * hr * 0.3 + px * s * hr * 0.25, ey + fy * hr * 0.3 + py * s * hr * 0.25)], fill=hexc("#E53950"), width=int(W * 0.01))
    # eyes
    for s in (-1, 1):
        exx, eyy = hx + fx * hr * 0.25 + px * s * hr * 0.45, hy + fy * hr * 0.25 + py * s * hr * 0.45
        er = hr * 0.32
        d.ellipse([exx - er, eyy - er, exx + er, eyy + er], fill=(255, 255, 255, 255))
        pr = er * 0.58
        ox, oy = exx + fx * er * 0.3, eyy + fy * er * 0.3
        d.ellipse([ox - pr, oy - pr, ox + pr, oy + pr], fill=hexc("#151515"))
        d.ellipse([ox - pr * 0.75, oy - pr * 0.85, ox - pr * 0.15, oy - pr * 0.25], fill=(255, 255, 255, 255))
    return img


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = background()
    fg = snake_layer()

    full = Image.alpha_composite(bg, fg).resize((S, S), Image.LANCZOS)
    full.save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))

    # Adaptive foreground: art scaled into the 66% safe zone
    fgs = fg.resize((int(S * 0.7), int(S * 0.7)), Image.LANCZOS)
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    canvas.paste(fgs, ((S - fgs.width) // 2, (S - fgs.height) // 2), fgs)
    canvas.save(os.path.join(OUT, "icon_fg.png"))
    print("icons written to", os.path.abspath(OUT))


if __name__ == "__main__":
    main()
