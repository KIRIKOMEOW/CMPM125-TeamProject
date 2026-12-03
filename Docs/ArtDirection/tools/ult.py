"""Storyboard for the draft ultimate "Hover" (悬停): leap, untargetable hover, feather fan, recall.
Panels are cropped from the clean lit plate (frame2.py ... clean) so they match the style frame."""
import math
import sys
import numpy as np
from PIL import Image, ImageFilter
import sprites as S
from artkit import RGB, draw_text, draw_cjk

plate = np.asarray(Image.open(sys.argv[1]).convert('RGB')).astype(np.float32) / 255
OUT = sys.argv[2]
X0, Y0, CW, CH = 300, 150, 240, 150
SCALE = 3
KX, KY = 40, 70            # Kestrel sprite top-left when standing
CX, CY = KX + 16, KY + 16  # her centre
FEET = (KX + 17, KY + 30)
RUSHER_FEET = (146, 76)
BOT_FEET = (229, 128)


def C(k):
    return np.array(RGB[k], np.float32) / 255


class Panel:
    def __init__(self):
        self.img = plate[Y0:Y0 + CH, X0:X0 + CW].copy()
        self.emis = np.zeros((CH, CW), bool)

    def light(self, cx, cy, r, color, k):
        yy, xx = np.mgrid[:CH, :CW].astype(np.float32)
        f = np.clip(1 - np.sqrt((xx - cx) ** 2 + ((yy - cy) * 1.3) ** 2) / r, 0, 1) ** 1.5
        f = np.floor(f * 4 + 0.5) / 4
        self.img += f[..., None] * np.array(color, np.float32) * k

    def shadow(self, cx, cy, rx, ry, k=0.45):
        yy, xx = np.ogrid[:CH, :CW]
        m = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1
        self.img[m] *= k

    def paste(self, spr, x, y, lit=0.8, glow=False):
        rgb, a, e = spr.arrays()
        for j in range(spr.h):
            for i in range(spr.w):
                px, py = x + i, y + j
                if a[j, i] and 0 <= px < CW and 0 <= py < CH:
                    em = e[j, i] or glow
                    self.img[py, px] = rgb[j, i] * (1.05 if em else lit)
                    self.emis[py, px] = em

    def dot(self, x, y, k, glow=True):
        if 0 <= x < CW and 0 <= y < CH:
            self.img[y, x] = C(k)
            self.emis[y, x] = glow

    def aura(self, spr, x, y, k='j'):
        """1px emissive rim just outside the sprite's outline (untargetable read)."""
        _, a, _ = spr.arrays()
        H, W = a.shape
        for j in range(-1, H + 1):
            for i in range(-1, W + 1):
                inside = 0 <= j < H and 0 <= i < W and a[j, i]
                if inside:
                    continue
                near = any(0 <= j + dj < H and 0 <= i + di < W and a[j + dj, i + di]
                           for dj, di in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if near and (i + j) % 2 == 0:
                    self.dot(x + i, y + j, k)

    def trail(self, x0, y0, x1, y1, keys=('h', 'i', 'j', 'k'), skip=3):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for t in range(n):
            if t % skip == skip - 1:
                continue
            x = round(x0 + (x1 - x0) * t / n)
            y = round(y0 + (y1 - y0) * t / n)
            self.dot(x, y, keys[min(len(keys) - 1, t * len(keys) // n)])

    def feather_at(self, cx, cy, ang_deg):
        f = S.rotated(S.feather('flight'), -ang_deg)
        self.paste(f, cx - f.w // 2, cy - f.h // 2, glow=True)

    def text(self, x, y, s, k='l'):
        buf = (np.clip(self.img, 0, 1) * 255).astype(np.uint8)
        draw_text(buf, x, y, s, RGB[k], outline=RGB['0'])
        changed = np.any(buf != (np.clip(self.img, 0, 1) * 255).astype(np.uint8), axis=2)
        self.img[changed] = buf[changed].astype(np.float32) / 255

    def label(self, s):
        buf = (np.clip(self.img, 0, 1) * 255).astype(np.uint8)
        draw_cjk(buf, 6, 5, s, RGB['k'], outline=RGB['0'])
        changed = np.any(buf != (np.clip(self.img, 0, 1) * 255).astype(np.uint8), axis=2)
        self.img[changed] = buf[changed].astype(np.float32) / 255

    def render(self):
        low = (np.clip(self.img, 0, 1) * 255).astype(np.uint8)
        up = np.asarray(Image.fromarray(low).resize((CW * SCALE, CH * SCALE), Image.NEAREST), np.float32) / 255
        src = np.zeros_like(self.img)
        src[self.emis] = self.img[self.emis]
        b = Image.fromarray((np.clip(src, 0, 1) * 255).astype(np.uint8)).resize((CW * SCALE, CH * SCALE), Image.BILINEAR)
        g = (np.asarray(b.filter(ImageFilter.GaussianBlur(7)), np.float32) * 0.9
             + np.asarray(b.filter(ImageFilter.GaussianBlur(20)), np.float32) * 0.7) / 255
        return Image.fromarray((np.clip(up + g, 0, 1) * 255).astype(np.uint8))


def bolt_with_trail(p, x, y, dx):
    b = S.bolt()
    p.paste(b, x, y, glow=True)
    for t in range(14):
        if t % 3 != 2:
            p.dot(x + 9 + t if dx < 0 else x - t, y + 4, 'u' if t < 6 else 't')


# 1 leap
p1 = Panel()
p1.light(CX, FEET[1], 40, (1.0, 0.6, 0.3), 0.10)
p1.shadow(FEET[0], FEET[1], 9, 3)
k = S.kestrel_f('air')
p1.paste(k, KX, KY - 6)
for i, x in enumerate(range(FEET[0] - 16, FEET[0] + 17, 2)):
    dy = int(round(4 * math.sqrt(max(0, 1 - ((x - FEET[0]) / 16) ** 2))))
    p1.dot(x, FEET[1] + dy, '6' if i % 2 else '5', glow=False)
    if i % 3 == 0:
        p1.dot(x, FEET[1] - dy, '5', glow=False)
for x in (FEET[0] - 6, FEET[0], FEET[0] + 6):
    for y in range(FEET[1] - 8, FEET[1] - 2, 2):
        p1.dot(x, y, '6', glow=False)
bolt_with_trail(p1, 104, 58, -1)
p1.label('1 起跳')

# 2 hover, untargetable
p2 = Panel()
p2.light(CX, KY - 4, 64, (1.0, 0.55, 0.2), 0.16)
p2.shadow(FEET[0], FEET[1], 5, 2, 0.6)
hy = KY - 22
p2.aura(k, KX, hy)
p2.paste(k, KX, hy, lit=0.95)
cx2, cy2 = CX, hy + 16
for n in range(8):
    a = -90 + n * 45
    r = 28
    p2.feather_at(int(cx2 + r * math.cos(math.radians(a))), int(cy2 + r * math.sin(math.radians(a)) * 0.8), a)
bolt_with_trail(p2, 14, cy2 - 2, -1)
p2.label('2 悬停 · 无法选中')

# 3 feather fan
p3 = Panel()
p3.light(CX, KY - 8, 50, (1.0, 0.55, 0.2), 0.18)
p3.shadow(FEET[0], FEET[1], 6, 2, 0.55)
hy3 = KY - 16
p3.paste(k, KX, hy3, lit=0.95)
ox, oy = CX + 6, hy3 + 18
targets = [(118, 58), (136, 70), (150, 84), (126, 96), (196, 104), (214, 120), (168, 122)]
for (tx, ty) in targets:
    ang = math.degrees(math.atan2(ty - oy, tx - ox))
    mx, my = int(ox + (tx - ox) * 0.8), int(oy + (ty - oy) * 0.8)
    p3.trail(ox, oy, mx, my)
    p3.feather_at(mx, my, ang)
for (x, y) in ((140, 56), (144, 54), (148, 58), (144, 60), (144, 52)):
    p3.dot(x, y, 'm')
p3.text(136, 32, '25')
p3.text(220, 86, '25')
p3.label('3 撒羽')

# 4 recall through enemies, root
p4 = Panel()
p4.light(CX, FEET[1] - 10, 44, (1.0, 0.6, 0.3), 0.14)
p4.shadow(FEET[0], FEET[1], 9, 3)
ks = S.kestrel_f()
p4.paste(ks, KX, KY)
planted = [(166, 64), (178, 84), (160, 98), (232, 112), (204, 136)]
home = (CX + 2, CY + 2)
for (sx, sy) in planted:
    ang = math.degrees(math.atan2(home[1] - sy, home[0] - sx))
    mx, my = int(sx + (home[0] - sx) * 0.45), int(sy + (home[1] - sy) * 0.45)
    p4.trail(sx, sy, mx, my, keys=('k', 'j', 'i', 'h'))
    p4.feather_at(mx, my, ang)
for t in range(0, 360, 20):
    x = int(RUSHER_FEET[0] + 10 * math.cos(math.radians(t)))
    y = int(RUSHER_FEET[1] + 3 * math.sin(math.radians(t)))
    p4.dot(x, y, 'e')
p4.light(RUSHER_FEET[0], RUSHER_FEET[1], 18, (0.3, 0.85, 0.95), 0.3)
for (x, y) in ((136, 50), (154, 46), (140, 40)):
    p4.dot(x, y, 'f')
p4.text(130, 22, '25 25 25', 'l')
p4.label('4 收回 · 三次命中定身')

tiles = [p.render() for p in (p1, p2, p3, p4)]
g = 12
tw, th = tiles[0].size
sheet = Image.new('RGB', (tw * 2 + g, th * 2 + g), RGB['0'])
for i, t in enumerate(tiles):
    sheet.paste(t, ((i % 2) * (tw + g), (i // 2) * (th + g)))
sheet.save(OUT)
print(OUT, sheet.size)
