#!/usr/bin/env python3
"""Generate original, royalty-free brand art and tileable surface textures for Iron Horizon.

All artwork is generated deterministically with Python + Pillow; no third-party assets.
Run: python3 Tools/generate_brand_assets.py
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "IronHorizon", "Assets")
S = 4  # supersampling factor


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def vertical_gradient(size, top, bottom):
    w, h = size
    img = Image.new("RGB", (w, h))
    px = img.load()
    for y in range(h):
        c = lerp(top, bottom, y / max(1, h - 1))
        for x in range(w):
            px[x, y] = c
    return img


def draw_emblem(size, bg_top=(12, 20, 34), bg_bottom=(28, 42, 60), transparent=False):
    """Angular shield with mountain horizon, amber sun and tactical reticle."""
    w, h = size
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0) if transparent else (*bg_bottom, 255))
    d = ImageDraw.Draw(img)

    if not transparent:
        for y in range(h):
            c = lerp(bg_top, bg_bottom, y / max(1, h - 1))
            d.line([(0, y), (w, y)], fill=(*c, 255))

    # Shield outline (normalized coordinates)
    def pt(nx, ny):
        return (int(nx * w), int(ny * h))

    shield = [
        pt(0.50, 0.05), pt(0.88, 0.16), pt(0.85, 0.60),
        pt(0.71, 0.82), pt(0.50, 0.95), pt(0.29, 0.82),
        pt(0.15, 0.60), pt(0.12, 0.16),
    ]
    inner = [
        pt(0.50, 0.10), pt(0.82, 0.20), pt(0.80, 0.58),
        pt(0.67, 0.77), pt(0.50, 0.89), pt(0.33, 0.77),
        pt(0.20, 0.58), pt(0.18, 0.20),
    ]
    d.polygon(shield, fill=(232, 146, 44, 255), outline=(255, 206, 120, 255))
    d.polygon(inner, fill=(16, 27, 43, 255))

    # Everything inside the shield is clipped to its inner polygon.
    inner_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    idraw = ImageDraw.Draw(inner_layer)
    cx, cy = int(0.50 * w), int(0.44 * h)
    r = int(0.20 * w)
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((cx - r, cy - r, cx + r, cy + r), fill=(246, 168, 58, 255))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=max(2, int(w * 0.035))))
    inner_layer.alpha_composite(glow)
    idraw = ImageDraw.Draw(inner_layer)
    idraw.ellipse((cx - int(r * 0.72), cy - int(r * 0.72), cx + int(r * 0.72), cy + int(r * 0.72)),
                  fill=(248, 182, 78, 255))

    # Mountain ridges
    idraw.polygon([
        pt(0.20, 0.64), pt(0.34, 0.42), pt(0.43, 0.54),
        pt(0.53, 0.35), pt(0.66, 0.52), pt(0.76, 0.43), pt(0.80, 0.64),
    ], fill=(34, 50, 70, 255))
    idraw.polygon([
        pt(0.20, 0.64), pt(0.31, 0.53), pt(0.40, 0.61),
        pt(0.50, 0.48), pt(0.61, 0.60), pt(0.72, 0.52), pt(0.80, 0.64),
        pt(0.80, 0.90), pt(0.20, 0.90),
    ], fill=(12, 20, 33, 255))
    idraw.line([pt(0.22, 0.64), pt(0.78, 0.64)], fill=(255, 205, 110, 255),
               width=max(2, int(w * 0.012)))

    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).polygon(inner, fill=255)
    inner_layer.putalpha(Image.composite(inner_layer.getchannel("A"), Image.new("L", (w, h), 0), mask))
    img.alpha_composite(inner_layer)
    d = ImageDraw.Draw(img)

    # Reticle brackets
    bw = max(2, int(w * 0.010))
    rr = int(w * 0.12)
    for sx, sy in [(-1, -1), (1, -1), (-1, 1), (1, 1)]:
        x0 = cx + sx * rr
        y0 = cy + sy * rr
        d.line([(x0, y0), (x0 - sx * int(w * 0.045), y0)], fill=(255, 235, 190, 230), width=bw)
        d.line([(x0, y0), (x0, y0 - sy * int(w * 0.045))], fill=(255, 235, 190, 230), width=bw)
    d.ellipse((cx - 2, cy - 2, cx + 2, cy + 2), fill=(255, 235, 190, 255))
    return img


def save_icon(size, path):
    emblem = draw_emblem((size * S, size * S), transparent=False)
    emblem = emblem.resize((size, size), Image.LANCZOS)
    emblem.save(path, "PNG")
    print("wrote", path)


def make_logo(path):
    h = 460
    font_big = ImageFont.load_default(size=int(h * 0.28))
    font_sub = ImageFont.load_default(size=int(h * 0.10))
    font_tag = ImageFont.load_default(size=int(h * 0.068))
    title = "IRON HORIZON"
    tb = font_big.getbbox(title)
    x = int(h * 1.05)
    w = x + (tb[2] - tb[0]) + int(h * 0.10)
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    e = int(h * 0.92)
    emblem = draw_emblem((e, e), transparent=True)
    img.alpha_composite(emblem, (int(h * 0.04), int(h * 0.04)))

    d = ImageDraw.Draw(img)
    d.text((x + 5, int(h * 0.16) + 5), title, font=font_big, fill=(0, 0, 0, 180))
    d.text((x, int(h * 0.16)), title, font=font_big, fill=(246, 184, 88, 255))
    d.line([(x, int(h * 0.53)), (w - int(h * 0.06), int(h * 0.53))],
           fill=(232, 146, 44, 255), width=max(3, int(h * 0.012)))
    d.text((x + 2, int(h * 0.58)), "B A T T L E   R O Y A L E", font=font_sub, fill=(231, 238, 248, 255))
    d.text((x + 2, int(h * 0.76)), "50 SURVIVORS  /  3 MAPS  /  ONE BOOYAH", font=font_tag,
           fill=(170, 190, 212, 255))
    img.save(path, "PNG")
    print("wrote", path)


def make_splash(path):
    w, h = 1920, 1080
    img = vertical_gradient((w, h), (8, 14, 26), (36, 52, 70))
    d = ImageDraw.Draw(img, "RGBA")
    # Sky haze
    for i in range(18):
        y = int(h * 0.52) + i * 6
        a = int(90 * (1 - i / 18))
        d.line([(0, y), (w, y)], fill=(244, 158, 62, a), width=6)
    # Distant mountain silhouettes
    peaks = [(0, 700), (180, 560), (330, 650), (560, 470), (760, 620),
             (980, 440), (1180, 610), (1400, 500), (1640, 640), (1920, 520),
             (1920, 1080), (0, 1080)]
    d.polygon(peaks, fill=(22, 34, 50, 255))
    near = [(0, 840), (260, 720), (520, 820), (820, 690), (1120, 810),
            (1450, 700), (1720, 800), (1920, 730), (1920, 1080), (0, 1080)]
    d.polygon(near, fill=(11, 18, 30, 255))
    # Subtle tactical grid
    for x in range(0, w, 96):
        d.line([(x, 0), (x, h)], fill=(255, 255, 255, 10), width=1)
    for y in range(0, h, 96):
        d.line([(0, y), (w, y)], fill=(255, 255, 255, 10), width=1)

    logo = Image.open(os.path.join(os.path.dirname(path), "logo.png")).convert("RGBA")
    logo = logo.resize((900, 296), Image.LANCZOS)
    img.paste(logo, ((w - 900) // 2, (h - 296) // 2 - 40), logo)

    font = ImageFont.load_default(size=28)
    credit = "ARINA STUDIOS  •  ORIGINAL PRODUCTION"
    bb = d.textbbox((0, 0), credit, font=font)
    d.text(((w - (bb[2] - bb[0])) // 2, int(h * 0.82)), credit, font=font,
           fill=(200, 214, 230, 220))
    img.save(path, "PNG")
    print("wrote", path)


def tileable_noise(size, seed, octaves=4, base=8):
    """Simple periodic value noise (seamless tiling) in [0,1]."""
    rng = random.Random(seed)
    grids = []
    amp = 1.0
    total = 0.0
    for o in range(octaves):
        res = base * (2 ** o)
        g = [[rng.random() for _ in range(res)] for _ in range(res)]
        grids.append((res, g, amp))
        total += amp
        amp *= 0.5

    def sample(u, v, res, grid):
        x = u * res
        y = v * res
        x0 = int(x) % res
        y0 = int(y) % res
        x1 = (x0 + 1) % res
        y1 = (y0 + 1) % res
        fx = x - math.floor(x)
        fy = y - math.floor(y)
        fx = fx * fx * (3 - 2 * fx)
        fy = fy * fy * (3 - 2 * fy)
        a = grid[y0][x0] * (1 - fx) + grid[y0][x1] * fx
        b = grid[y1][x0] * (1 - fx) + grid[y1][x1] * fx
        return a * (1 - fy) + b * fy

    out = [[0.0] * size for _ in range(size)]
    for y in range(size):
        v = y / size
        for x in range(size):
            u = x / size
            val = sum(sample(u, v, res, g) * amp for res, g, amp in grids) / total
            out[y][x] = val
    return out


def make_surface(name, c1, c2, seed, speck=None, size=256, pattern=None):
    noise = tileable_noise(size, seed, octaves=4, base=8)
    rng = random.Random(seed + 991)
    img = Image.new("RGB", (size, size))
    px = img.load()
    for y in range(size):
        for x in range(size):
            t = noise[y][x]
            c = lerp(c1, c2, max(0.0, min(1.0, (t - 0.25) * 1.6)))
            if pattern == "road":
                # dashed center line and edge lines
                if 124 <= x <= 132 and (y // 32) % 2 == 0:
                    c = (226, 200, 96)
                elif x < 6 or x > size - 7:
                    c = (196, 198, 195)
            elif pattern == "brick":
                row = y // 32
                offset = 32 if row % 2 else 0
                if y % 32 < 3 or (x + offset) % 64 < 3:
                    c = (86, 78, 72)
            elif pattern == "wood":
                if (y + int(t * 10)) % 28 < 2:
                    c = lerp(c, (48, 32, 20), 0.6)
            elif pattern == "concrete":
                if (x % 64 < 2 or y % 64 < 2):
                    c = lerp(c, (70, 74, 78), 0.5)
            if speck and rng.random() < speck[0]:
                c = speck[1]
            px[x, y] = c
    path = os.path.join(ROOT, "Resources", "Textures", name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path, "PNG")
    print("wrote", path)


def main():
    brand = os.path.join(ROOT, "Resources", "UI")
    os.makedirs(brand, exist_ok=True)
    make_logo(os.path.join(brand, "logo.png"))
    make_splash(os.path.join(brand, "splash.png"))

    res = os.path.join(ROOT, "Plugins", "Android", "res")
    for folder, size in [("mdpi", 48), ("hdpi", 72), ("xhdpi", 96), ("xxhdpi", 144), ("xxxhdpi", 192)]:
        d = os.path.join(res, "mipmap-" + folder)
        os.makedirs(d, exist_ok=True)
        save_icon(size, os.path.join(d, "app_icon.png"))

    make_surface("grass", (58, 96, 48), (104, 142, 66), 11, speck=(0.01, (130, 156, 74)))
    make_surface("dirt", (98, 76, 52), (138, 108, 72), 22)
    make_surface("sand", (186, 158, 108), (222, 198, 146), 33)
    make_surface("snow", (206, 222, 236), (245, 249, 255), 44)
    make_surface("rock", (92, 96, 100), (138, 142, 146), 55)
    make_surface("road", (62, 65, 70), (84, 88, 94), 66, pattern="road")
    make_surface("concrete", (112, 116, 120), (152, 156, 160), 77, pattern="concrete")
    make_surface("brick", (138, 88, 68), (178, 120, 92), 88, pattern="brick")
    make_surface("wood", (108, 74, 46), (148, 108, 68), 99, pattern="wood")
    make_surface("metal", (72, 82, 92), (118, 128, 138), 110)
    make_surface("roof_red", (118, 48, 42), (166, 72, 58), 121)
    make_surface("roof_blue", (46, 68, 104), (76, 102, 142), 132)
    make_surface("foliage", (36, 74, 38), (74, 118, 54), 143)
    make_surface("camouflage", (62, 72, 50), (96, 102, 72), 154)
    make_surface("water", (38, 96, 130), (64, 144, 176), 165)


if __name__ == "__main__":
    main()
