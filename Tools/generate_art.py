#!/usr/bin/env python3
"""Generates original VOIDSTRIKE ROYALE branding art (icon, splash, logo).
Pure Pillow drawing - no third-party assets, safe to ship/redistribute."""
import os, math, random
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Art")
os.makedirs(OUT, exist_ok=True)
random.seed(17)

def font(sz, bold=True):
    try:
        return ImageFont.load_default(size=sz)
    except Exception:
        return ImageFont.load_default()

def vertical_gradient(w, h, top, mid, bot):
    img = Image.new("RGB", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):
        t = y / max(h - 1, 1)
        if t < 0.55:
            a = t / 0.55
            c = tuple(int(top[i] + (mid[i] - top[i]) * a) for i in range(3))
        else:
            a = (t - 0.55) / 0.45
            c = tuple(int(mid[i] + (bot[i] - mid[i]) * a) for i in range(3))
        d.line([(0, y), (w, y)], fill=c)
    return img

def sun_glow(img, cx, cy, r, color):
    glow = Image.new("RGB", img.size, (0, 0, 0))
    d = ImageDraw.Draw(glow)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=color)
    glow = glow.resize((img.width // 8, img.height // 8)).resize(img.size)
    from PIL import ImageChops
    return ImageChops.screen(img, glow.point(lambda v: v // 7))

def soldier(draw, cx, base_y, s, color):
    # stylised low-poly soldier silhouette holding rifle, side view
    u = s / 100.0
    # legs
    draw.polygon([(cx-8*u, base_y-2*u),(cx-2*u, base_y-2*u),(cx-5*u, base_y-42*u),(cx-12*u, base_y-40*u)], fill=color)
    draw.polygon([(cx+16*u, base_y-2*u),(cx+8*u, base_y-2*u),(cx+3*u, base_y-36*u),(cx+10*u, base_y-44*u)], fill=color)
    # torso (jacket)
    draw.polygon([(cx-13*u, base_y-40*u),(cx+11*u, base_y-42*u),(cx+8*u, base_y-72*u),(cx-9*u, base_y-70*u)], fill=color)
    # backpack
    draw.rectangle([cx-19*u, base_y-70*u, cx-11*u, base_y-46*u], fill=color)
    # head + helmet
    draw.ellipse([cx-7*u, base_y-88*u, cx+7*u, base_y-74*u], fill=color)
    draw.pieslice([cx-9*u, base_y-92*u, cx+9*u, base_y-76*u], 180, 360, fill=color)
    draw.rectangle([cx+4*u, base_y-84*u, cx+10*u, base_y-82*u], fill=color)
    # arms + rifle angled up-forward
    draw.polygon([(cx+6*u, base_y-70*u),(cx+24*u, base_y-56*u),(cx+20*u, base_y-50*u),(cx+4*u, base_y-64*u)], fill=color)
    draw.line([(cx+14*u, base_y-62*u),(cx+44*u, base_y-84*u)], fill=color, width=max(2,int(4*u)))
    draw.line([(cx+38*u, base_y-80*u),(cx+48*u, base_y-88*u)], fill=color, width=max(2,int(3*u)))

def crosshair(draw, cx, cy, r, color, w=6):
    draw.ellipse([cx-r, cy-r, cx+r, cy+r], outline=color, width=w)
    for (x1,y1,x2,y2) in [(cx-r-18,cy,cx-r+8,cy),(cx+r-8,cy,cx+r+18,cy),(cx,cy-r-18,cx,cy-r+8),(cx,cy+r-8,cx,cy+r+18)]:
        draw.line([(x1,y1),(x2,y2)], fill=color, width=w)
    draw.ellipse([cx-5, cy-5, cx+5, cy+5], fill=color)

def emblem(draw, cx, cy, r):
    # orange V chevron inside ring
    draw.ellipse([cx-r, cy-r, cx+r, cy+r], outline=(255,140,30), width=max(4, r//14))
    t = r * 0.62
    draw.polygon([(cx-t, cy-r*0.45),(cx, cy+r*0.62),(cx+t, cy-r*0.45),(cx+t*0.62, cy-r*0.42),(cx, cy+r*0.16),(cx-t*0.62, cy-r*0.42)], fill=(255,120,20))
    draw.polygon([(cx-t*0.82, cy-r*0.28),(cx, cy+r*0.34),(cx+t*0.82, cy-r*0.28),(cx+t*0.55, cy-r*0.24),(cx, cy-r*0.04),(cx-t*0.55, cy-r*0.24)], fill=(255,200,60))

# ---------- LAUNCHER ICON 1024 ----------
img = vertical_gradient(1024, 1024, (8,18,38), (28,52,96), (214,110,36))
img = sun_glow(img, 760, 250, 260, (255,150,40))
d = ImageDraw.Draw(img, "RGBA")
# distant mountains + clouds
for i in range(26):
    x, y = random.randint(0,1024), random.randint(40,300)
    d.ellipse([x, y, x+random.randint(90,240), y+random.randint(16,44)], fill=(255,255,255,20))
d.polygon([(0,760),(240,520),(430,700),(620,500),(820,700),(1024,560),(1024,1024),(0,1024)], fill=(12,26,44,235))
d.polygon([(0,880),(300,700),(560,860),(800,680),(1024,840),(1024,1024),(0,1024)], fill=(6,14,24,255))
emblem(d, 512, 330, 190)
soldier(d, 512, 980, 300, (4,8,14))
crosshair(d, 512, 330, 250, (255,255,255,120), 5)
f = font(92)
t = "VOIDSTRIKE"
bb = d.textbbox((0,0), t, font=f)
d.text(((1024-(bb[2]-bb[0]))//2, 770), t, font=f, fill=(255,255,255))
img.save(os.path.join(OUT, "launcher-icon.png"))
print("launcher-icon.png")

# ---------- SPLASH 1920x1080 ----------
img = vertical_gradient(1920, 1080, (10,20,44), (36,70,120), (225,120,38))
img = sun_glow(img, 1450, 260, 340, (255,160,50))
d = ImageDraw.Draw(img, "RGBA")
for i in range(40):
    x, y = random.randint(0,1920), random.randint(30,380)
    d.ellipse([x, y, x+random.randint(120,340), y+random.randint(18,52)], fill=(255,255,255,18))
# skyline / port silhouettes
d.polygon([(0,800),(360,560),(700,760),(1050,540),(1400,760),(1920,600),(1920,1080),(0,1080)], fill=(14,30,50,235))
d.rectangle([120,640,300,860], fill=(8,16,28)); d.rectangle([1500,620,1720,880], fill=(8,16,28))
d.rectangle([250,700,330,880], fill=(8,16,28))
d.rectangle([0,920,1920,1080], fill=(5,10,18))
# plane + paratrooper dots
d.polygon([(1420,240),(1560,215),(1580,232),(1445,258)], fill=(10,16,26))
for (x,y) in [(1250,330),(1180,430),(1310,470)]:
    d.pieslice([x-22,y-14,x+22,y+16], 180, 360, fill=(255,140,30))
    d.line([(x-20,y),(x,y+18)], fill=(240,240,240,200), width=3)
    d.line([(x+20,y),(x,y+18)], fill=(240,240,240,200), width=3)
    d.polygon([(x-5,y+16),(x+5,y+16),(x+3,y+36),(x-3,y+36)], fill=(15,20,28))
emblem(d, 430, 420, 210)
soldier(d, 430, 980, 380, (4,8,14))
crosshair(d, 1580, 420, 120, (255,255,255,150), 5)
f1, f2, f3 = font(150), font(56), font(40)
d.text((700, 330), "VOIDSTRIKE", font=f1, fill=(255,255,255))
d.text((706, 500), "ROYALE", font=font(92), fill=(255,170,40))
d.text((706, 640), "50 FIGHTERS  -  ONE SURVIVOR", font=f2, fill=(225,235,250))
d.text((706, 720), "Offline Battle Royale  -  3 Maps  -  Vehicles  -  Booyah Store", font=f3, fill=(180,198,224))
img.save(os.path.join(OUT, "splash.png"))
print("splash.png")

# ---------- LOGO (transparent, for README / lobby) ----------
img = Image.new("RGBA", (1400, 520), (0,0,0,0))
d = ImageDraw.Draw(img)
emblem(d, 240, 260, 200)
d.text((480, 140), "VOIDSTRIKE", font=font(120), fill=(255,255,255))
d.text((486, 285), "R O Y A L E", font=font(74), fill=(255,150,30))
d.text((488, 390), "BATTLE ROYALE", font=font(38), fill=(170,190,220))
img.save(os.path.join(OUT, "logo.png"))
print("logo.png  ->", OUT)
