"""Night Shift style frame: one 640x360 gameplay screen in the proposed art direction.

Pipeline: albedo (palette sprites) -> light map (ambient, zone lights, moon shaft,
occluded flashlight, banded + dithered) -> emissives -> bloom -> HUD -> x3 upscale.
"""
import sys
import math
import numpy as np
from PIL import Image, ImageFilter
from artkit import Spr, RGB, draw_text, draw_cjk, text_width
import sprites as S

W, H = 640, 360
CLEAN = False
FONT = "A"
VECTOR_TEXT = []
WALL_TOP = 24
WALL_BOTTOM = 88
rng = np.random.default_rng(11)


def C(k):
    return np.array(RGB[k], np.float32) / 255.0


albedo = np.zeros((H, W, 3), np.float32)
emis = np.zeros((H, W), bool)
anchor_y = np.tile(np.arange(H, dtype=np.float32)[:, None], (1, W))
tol = np.zeros((H, W), np.float32)
occ = np.zeros((H, W), bool)
light_scale = np.ones((H, W), np.float32)


# ----------------------------------------------------------------- floor
def build_floor():
    keys = np.full((H, W), '3', dtype='<U1')
    r = rng.random((H, W))
    keys[r < 0.035] = '2'
    keys[(r > 0.982)] = '4'
    # slab seams every 32 px, alternating strength
    for y in range(WALL_BOTTOM + 31, H, 32):
        keys[y, :] = '2'
    for x in range(31, W, 32):
        keys[WALL_BOTTOM:, x] = '2'
    # slab tone variation
    for sy in range(WALL_BOTTOM, H, 32):
        for sx in range(0, W, 32):
            if rng.random() < 0.25:
                blk = keys[sy:sy + 31, sx:sx + 31]
                m = rng.random(blk.shape) < 0.10
                blk[m] = '2'
    # cracks
    for _ in range(9):
        x, y = rng.integers(0, W), rng.integers(WALL_BOTTOM + 10, H)
        for _ in range(rng.integers(10, 26)):
            if 0 <= x < W and 0 <= y < H:
                keys[y, x] = '1'
            x += rng.integers(-1, 2) + 1
            y += rng.integers(-1, 2)
    # oil stains
    for (cx, cy, rx, ry) in ((210, 300, 16, 7), (520, 330, 22, 8), (80, 230, 12, 5), (320, 150, 10, 4)):
        yy, xx = np.ogrid[:H, :W]
        m = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1
        keys[m & (rng.random((H, W)) < 0.8)] = '2'
        m2 = ((xx - cx) / (rx * 0.6)) ** 2 + ((yy - cy) / (ry * 0.6)) ** 2 <= 1
        keys[m2] = '1'
    # server room raised floor (right side)
    for y in range(WALL_BOTTOM, 286):
        for x in range(484, W):
            tx, ty = (x - 484) % 24, (y - WALL_BOTTOM) % 24
            if tx == 0 or ty == 0:
                keys[y, x] = '4'
            elif tx == 23 or ty == 23:
                keys[y, x] = '1'
            elif tx % 4 == 2 and ty % 4 == 2:
                keys[y, x] = '1'
            else:
                keys[y, x] = '2'
    # yellow walkway line and the dashed centre line
    keys[200:202, 0:484] = 'k'
    for x in range(0, 484, 16):
        keys[292:294, x:x + 9] = 'k'
    keys[286:288, 484:W] = 'k'
    # hazard stripes in front of the roller door
    for y in range(WALL_BOTTOM + 1, WALL_BOTTOM + 18):
        for x in range(390, 472):
            keys[y, x] = 'k' if ((x + y) // 5) % 2 == 0 else '1'
    # painted direction arrow
    arrow = ["....##....", "...####...", "..######..", ".########.", "...####...",
             "...####...", "...####...", "...####..."]
    for j, row in enumerate(arrow):
        for i, c in enumerate(row):
            if c == '#':
                keys[214 + j, 214 + i] = '6'
    # tyre marks
    for t in range(140):
        x = 300 + t
        y = int(334 - 10 * math.sin(t / 30.0))
        if t % 3 != 0:
            keys[y, x] = '2'; keys[y + 6, x] = '2'
    for k in set(keys.flatten().tolist()):
        albedo[keys == k] = C(k)


# ----------------------------------------------------------------- back wall
def build_wall():
    T = WALL_TOP
    keys = np.full((WALL_BOTTOM + 1, W), '0', dtype='<U1')
    rib = ['4', '5', '4', '3', '3', '2']
    for x in range(W):
        keys[T + 6:T + 52, x] = rib[x % 6]
    keys[T:T + 5, :] = '2'
    keys[T + 5, :] = '3'
    keys[T + 22:T + 27, :] = 'c'
    keys[T + 22, :] = 'd'
    keys[T + 26, :] = 'b'
    for x in range(4, W, 10):
        keys[T + 24, x] = 'a'
    keys[T + 52:WALL_BOTTOM + 1, :] = '3'
    keys[T + 52, :] = '4'
    keys[WALL_BOTTOM - 1:WALL_BOTTOM + 1, :] = '1'
    keys[T + 10, 0:384] = '5'; keys[T + 11, 0:384] = '4'; keys[T + 12, 0:384] = '3'
    for x in range(20, 384, 40):
        keys[T + 9:T + 14, x:x + 2] = '2'
    keys[T + 6:WALL_BOTTOM + 1, 390:474] = '4'
    keys[T + 6:T + 12, 390:474] = '5'; keys[T + 6, 390:474] = '6'; keys[T + 11, 390:474] = '3'
    for y in range(T + 12, T + 40):
        keys[y, 396:468] = ['5', '4', '4', '3'][y % 4]
    keys[T + 40:WALL_BOTTOM + 1, 396:468] = '0'
    keys[T + 54:WALL_BOTTOM + 1, 396:468] = 'a'
    keys[T + 60:WALL_BOTTOM + 1, 396:468] = 'b'
    for y in range(T + 12, WALL_BOTTOM + 1):
        for x in list(range(390, 396)) + list(range(468, 474)):
            keys[y, x] = 'k' if ((x + y) // 3) % 2 == 0 else '1'
    D = T + 30
    keys[D:WALL_BOTTOM + 1, 332:362] = '1'
    keys[D:WALL_BOTTOM + 1, 332] = '4'; keys[D:WALL_BOTTOM + 1, 361] = '4'; keys[D, 332:362] = '4'
    keys[D + 4:WALL_BOTTOM - 1, 335:359] = '2'
    keys[D + 16, 354:357] = '6'
    keys[T + 19:T + 27, 336:358] = '0'
    keys[T + 20:T + 26, 337:357] = 'X'
    for j, row in enumerate(["..#.......", ".##.####..", "######..#.", ".##.####..", "..#......."]):
        for i, c in enumerate(row):
            if c == '#':
                keys[T + 20 + j, 341 + i] = 'w'
    keys[T + 28:T + 43, 296:312] = '4'; keys[T + 28, 296:312] = '5'; keys[T + 42, 296:312] = '2'
    keys[T + 30:T + 33, 308:310] = 'X'; keys[T + 36:T + 40, 299:305] = '3'; keys[T + 34, 299:303] = 'k'
    for lx in (70, 170, 270):
        keys[T + 13:T + 17, lx - 7:lx + 8] = '2'
        keys[T + 13, lx - 7:lx + 8] = '4'
        keys[T + 17, lx - 6:lx + 7] = 'M'
        keys[T + 16, lx - 5:lx + 6] = 'L'
        keys[T + 8:T + 13, lx] = '3'
    keys[T + 30:T + 50, 488:W] = '3'
    for x in range(490, W, 8):
        keys[T + 32:T + 48, x] = '2'
    keys[T + 47, 444] = 'L'; keys[T + 48:T + 54, 444] = '2'
    for k in set(keys.flatten().tolist()):
        m = keys == k
        base = k.lower() if k.isalpha() else k
        albedo[:WALL_BOTTOM + 1][m] = C(base)
        if k.isalpha() and k.isupper():
            emis[:WALL_BOTTOM + 1][m] = True
    tmp = (albedo[:WALL_BOTTOM + 1] * 255).astype(np.uint8)
    draw_text(tmp, 124, T + 31, 'B-07', RGB['6'])
    draw_text(tmp, 520, T + 36, 'SRV-2', RGB['e'])
    albedo[:WALL_BOTTOM + 1] = tmp.astype(np.float32) / 255.0


# ----------------------------------------------------------------- sprites
def shadow_ellipse(cx, cy, rx, ry, strength=0.45):
    yy, xx = np.ogrid[:H, :W]
    m = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1
    albedo[m] *= strength


objects = []
FEATHERS_PLANTED = [(470, 204), (488, 216), (548, 300), (300, 302)]


def place(spr, x, y, base=None, occlude=None, tolerance=14, lscale=1.0, shadow=None):
    objects.append(dict(spr=spr, x=x, y=y, base=base if base is not None else y + spr.h - 2,
                        occlude=occlude, tol=tolerance, lscale=lscale, shadow=shadow))


def paint(o):
    spr, x0, y0 = o['spr'], o['x'], o['y']
    rgb, a, e = spr.arrays()
    for j in range(spr.h):
        y = y0 + j
        if not 0 <= y < H:
            continue
        for i in range(spr.w):
            x = x0 + i
            if not (0 <= x < W and a[j, i]):
                continue
            albedo[y, x] = rgb[j, i]
            emis[y, x] = e[j, i]
            anchor_y[y, x] = o['base'] + 1
            tol[y, x] = o['tol']
            light_scale[y, x] = o['lscale']


def build_objects():
    place(S.pallet_rack(3, 72), 10, 89, occlude=(12, 171, 80, 187))
    place(S.pallet_rack(3, 72), 96, 89, occlude=(98, 171, 166, 187))
    for i in range(3):
        place(S.server_rack(i), 500 + i * 42, 86, occlude=(502 + i * 42, 156, 534 + i * 42, 170))
    place(S.crate(), 126, 222, occlude=(127, 244, 157, 257), shadow=(142, 258, 18, 4))
    place(S.crate(), 160, 228, occlude=(161, 250, 191, 263), shadow=(176, 264, 18, 4))
    place(S.crate(), 126, 198, base=258, occlude=None)
    place(S.barrel(), 362, 282, occlude=(364, 306, 384, 313), shadow=(374, 314, 12, 3))
    place(S.barrel(), 388, 292, occlude=(390, 316, 410, 323), shadow=(400, 324, 12, 3))
    place(S.traffic_cone(), 330, 318, shadow=(337, 335, 7, 2))
    place(S.medkit(), 222, 282, tolerance=4)
    if not CLEAN:
        for (cx, cy) in ((404, 246), (416, 254), (397, 258), (422, 242)):
            place(S.coin(), cx, cy, tolerance=4)
    if not CLEAN:
        place(S.kestrel_f(), 252, 214, shadow=(267, 245, 9, 3))
    place(S.rusher().flipped(), 430, 196, shadow=(446, 226, 8, 3))
    place(S.guardbot().flipped(), 514, 250, shadow=(529, 278, 9, 3))
    place(S.rusher().flipped(), 590, 296, shadow=(606, 326, 8, 3))
    place(S.brute(), 408, 42, base=92, lscale=0.6)
    place(S.rotated(S.feather('flight'), 200), 184, 236, base=264, tolerance=20)
    for (fx, fy) in ([] if CLEAN else FEATHERS_PLANTED):
        place(S.feather('stuck'), fx, fy, base=fy + 13, tolerance=4)
    fg = Spr(110, 30)
    fg.rect(0, 0, 109, 29, '1'); fg.hline(0, 109, 0, '2')
    for x in range(6, 104, 22):
        fg.rect(x, 3, x + 17, 29, 'n'); fg.hline(x, x + 17, 3, 'o')
    fg.rect(0, 0, 2, 29, 'c'); fg.rect(106, 0, 109, 29, 'c')
    place(fg, -4, 340, base=420, lscale=0.6)
    fg2 = Spr(90, 26)
    fg2.rect(0, 0, 89, 25, '2'); fg2.hline(0, 89, 0, '3')
    for x in range(4, 88, 12):
        fg2.vline(x, 2, 25, '1')
    place(fg2, 556, 344, base=420, lscale=0.6)

    for o in sorted(objects, key=lambda o: o['base']):
        if o['shadow']:
            shadow_ellipse(*o['shadow'])
    for o in sorted(objects, key=lambda o: o['base']):
        paint(o)
        if o['occlude']:
            x0, y0, x1, y1 = o['occlude']
            occ[y0:y1 + 1, x0:x1 + 1] = True


def build_fx():
    if CLEAN:
        return
    frng = np.random.default_rng(5)
    for t in range(0, 60):
        x = 290 + t
        y = round(230 - t * 0.17)
        if frng.random() < 0.35 and t < 40:
            continue
        k = 'h' if t < 18 else ('i' if t < 36 else ('j' if t < 50 else 'k'))
        albedo[y, x] = C(k); emis[y, x] = True
        if t > 24 and frng.random() < 0.5:
            dy = -1 if frng.random() < 0.5 else 1
            albedo[y + dy, x] = C('j' if t > 44 else 'i'); emis[y + dy, x] = True
    for (x, y) in ((300, 227), (311, 233), (322, 224), (334, 230)):
        albedo[y, x] = C('k'); emis[y, x] = True
    b = S.feather('flight')
    rgb, a, e = b.arrays()
    for j in range(b.h):
        for i in range(b.w):
            if a[j, i]:
                albedo[214 + j, 346 + i] = rgb[j, i]
                emis[214 + j, 346 + i] = True
    bolt = S.bolt()
    rgb, a, e = bolt.arrays()
    for j in range(bolt.h):
        for i in range(bolt.w):
            if a[j, i]:
                albedo[256 + j, 466 + i] = rgb[j, i]
                emis[256 + j, 466 + i] = e[j, i]
    for t in range(18):
        x, y = 476 + t, 260 + t // 6
        if t % 3 != 2:
            albedo[y, x] = C('t' if t > 8 else 'u'); emis[y, x] = True
    for (x, y) in ((446, 209), (448, 207), (444, 207), (446, 205), (450, 211), (442, 211), (446, 213)):
        albedo[y, x] = C('m'); emis[y, x] = True
    for (x, y) in ((452, 205), (440, 205), (452, 213)):
        albedo[y, x] = C('l'); emis[y, x] = True


# ----------------------------------------------------------------- lighting
BAYER = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16.0


def band(f, levels=5, dither=0.32):
    t = np.tile(BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W]
    q = np.floor(f * levels + (t - 0.5) * dither + 0.5) / levels
    return np.clip(q, 0, 1)


def point_light(cx, cy, radius, squish=1.35):
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    ay = np.where(anchor_y != yy, anchor_y, yy)
    d = np.sqrt((xx - cx) ** 2 + ((ay - cy) * squish) ** 2)
    f = np.clip(1 - d / radius, 0, 1) ** 1.6
    return f


def flashlight(ox, oy, tx, ty, half_angle_deg, rng_px):
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    ay = anchor_y
    dx, dy = xx - ox, (ay - oy) * 1.2
    dist = np.sqrt(dx * dx + dy * dy)
    aim = math.atan2((ty - oy) * 1.2, tx - ox)
    theta = np.arctan2(dy, dx)
    rel = np.angle(np.exp(1j * (theta - aim)))
    ha = math.radians(half_angle_deg)
    cone = np.clip((ha - np.abs(rel)) / (ha * 0.45), 0, 1)
    fade = np.clip(1 - dist / rng_px, 0, 1) ** 0.9
    # polar shadow map
    n = 900
    angs = np.linspace(aim - ha * 1.1, aim + ha * 1.1, n)
    hit = np.full(n, rng_px, np.float32)
    for i, a in enumerate(angs):
        ca, sa = math.cos(a), math.sin(a)
        for r in range(8, int(rng_px)):
            px = int(round(ox + r * ca))
            py = int(round(oy + r * sa / 1.2))
            if not (0 <= px < W and 0 <= py < H):
                break
            if occ[py, px]:
                hit[i] = r
                break
    idx = np.clip(((rel + aim) - angs[0]) / (angs[-1] - angs[0]) * (n - 1), 0, n - 1).astype(int)
    lit = dist <= hit[idx] + tol
    return cone * fade * lit, cone * fade * lit


def moon_shaft():
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    ay = anchor_y
    t = (ay - WALL_BOTTOM) / 160.0
    left = 396 - t * 70
    right = 468 - t * 50
    inside = (ay >= WALL_BOTTOM - 1) & (t <= 1) & (xx >= left) & (xx <= right)
    edge = np.clip(np.minimum(xx - left, right - xx) / 10.0, 0, 1)
    return inside * edge * np.clip(1 - t, 0, 1) ** 1.2


def light_scene():
    ambient = np.array([0.17, 0.20, 0.33], np.float32)
    L = np.broadcast_to(ambient, (H, W, 3)).copy()

    def add(f, color, intensity, levels=5):
        nonlocal L
        L += band(f, levels)[..., None] * (np.array(color, np.float32) * intensity)

    sodium = (1.0, 0.70, 0.36)
    for lx in (70, 170, 270):
        add(point_light(lx, 140, 168), sodium, 1.3)
        add(point_light(lx, WALL_TOP + 22, 50, squish=1.0), sodium, 1.0)
    for i in range(3):
        add(point_light(518 + i * 42, 176, 86), (0.30, 0.85, 0.95), 0.8)
        add(point_light(518 + i * 42, 120, 40, squish=1.0), (0.30, 0.85, 0.95), 0.35)
    add(point_light(347, WALL_TOP + 23, 40, squish=1.0), (0.3, 0.95, 0.55), 0.8)
    add(point_light(309, WALL_TOP + 31, 16, squish=1.0), (0.3, 0.95, 0.55), 0.4)
    add(moon_shaft(), (0.55, 0.70, 1.0), 0.9, levels=4)
    for (ex, ey, r) in ((441, 206, 14), (526, 259, 14), (603, 306, 16), (431, 56, 18)):
        add(point_light(ex, ey, r, squish=1.0), (1.0, 0.25, 0.30), 0.7, levels=3)
    add(point_light(472, 260, 22, squish=1.0), (1.0, 0.25, 0.30), 0.8, levels=3)
    for (fx, fy) in ([] if CLEAN else FEATHERS_PLANTED):
        add(point_light(fx + 4, fy + 12, 12, squish=1.0), (1.0, 0.55, 0.2), 0.55, levels=3)
    haze = np.zeros((H, W), np.float32)
    if not CLEAN:
        add(point_light(330, 224, 26, squish=1.0), (1.0, 0.55, 0.2), 0.5, levels=3)
        add(point_light(268, 242, 34), (1.0, 0.85, 0.65), 0.55, levels=3)
        beam, haze = flashlight(284, 240, 448, 218, 24, 290)
        L += band(beam, 7, 0.2)[..., None] * (np.array((1.25, 1.15, 0.92), np.float32) * 1.35)
    L *= light_scale[..., None]
    out = albedo * L
    out += haze[..., None] * np.array([0.10, 0.085, 0.06], np.float32)
    out[emis] = albedo[emis] * 1.1
    return out


def bloom(img):
    bright = np.clip(img - 0.72, 0, None) * 1.3
    bright[emis] += img[emis] * 0.55
    b8 = Image.fromarray((np.clip(bright, 0, 1) * 255).astype(np.uint8))
    up = b8.resize((W * 3, H * 3), Image.BILINEAR)
    g1 = np.asarray(up.filter(ImageFilter.GaussianBlur(9)), np.float32) / 255
    g2 = np.asarray(up.filter(ImageFilter.GaussianBlur(28)), np.float32) / 255
    return g1 * 0.9 + g2 * 0.8


# ----------------------------------------------------------------- HUD
def icon(rows, colors):
    s = Spr(len(rows[0]), len(rows))
    for j, row in enumerate(rows):
        for i, c in enumerate(row):
            if c != '.':
                s.px(i, j, colors.get(c, c))
    return s


HEART = icon([".##.##.", "#vv#uu#", "#vuuuu#", "#uuuut#", ".#uut#.", "..#t#..", "...#..."], {'#': '0'})
MOON = icon(["...###...", ".##qq#...", "#qqq#....", "#qqp#....", "#qqp#....", "#qqqp#...", ".#qqqq###", "..##qqqp#", "....####."], {'#': '0'})
SUN = icon(["....k....", ".k.###.k.", "..#lll#..", ".#lmmll#.", "k#lmlll#k", ".#llllk#.", "..#lkk#..", ".k.###.k.", "....k...."], {'#': '0'})
INTRUDER = icon(["..####..", ".#3333#.", "#333333#", "#3UV3U3#", "#3ttt33#", ".#3333#.", "..####.."], {'#': '0'})
RECALL = icon(["..###.#", ".#jjj#j", "#j#..jj", "#j#.jjj", "#j#....", ".#jjj#.", "..###.."], {'#': '0'})
BLADE_ON = icon([".....#7", "....#7#", "...#7#.", "..#7#..", "#j7#...", "#jj#...", ".##...."], {'#': '0'})
BLADE_OFF = icon([".....#4", "....#4#", "...#4#.", "..#4#..", "#24#...", "#22#...", ".##...."], {'#': '0'})


def blit_icon(img, spr, x, y):
    rgb, a, _ = spr.arrays()
    for j in range(spr.h):
        for i in range(spr.w):
            if a[j, i]:
                img[y + j, x + i] = (rgb[j, i] * 255).astype(np.uint8)


def T(img, x, y, s, color, outline=None):
    if FONT == "A":
        return draw_text(img, x, y, s, color, outline=outline)
    VECTOR_TEXT.append((x, y, s, color, 'latin'))
    return 0


def TC(img, x, y, s, color, outline=None):
    if FONT == "A":
        return draw_cjk(img, x, y - 1, s, color, outline=outline)
    VECTOR_TEXT.append((x, y, s, color, 'cjk'))
    return 0


def feather_burst():
    a = S.feather('icon')
    b = a.flipped()
    for y in range(a.h):
        for x in range(a.w):
            if b.g[y][x] != '.' and a.g[y][x] in ('.', '0'):
                a.g[y][x] = b.g[y][x]
    return a


def hud(img, lang='zh'):
    # soft top band so the HUD sits on darkness, no boxes
    for y in range(0, 22):
        img[y] = (img[y].astype(np.float32) * (0.6 + 0.4 * y / 22)).astype(np.uint8)
    ink = RGB['0']
    # top-left: health, blades, recall
    blit_icon(img, HEART, 10, 10)
    img[10:19, 21:119] = ink
    img[11:18, 22:118] = RGB['r']
    img[11:18, 22:96] = RGB['u']
    img[11:13, 22:96] = RGB['v']
    img[16:18, 22:96] = RGB['t']
    T(img, 123, 11, '78/100', RGB['7'], outline=ink)
    for i in range(5):
        blit_icon(img, S.feather('icon' if i < 3 else 'icon_off'), 20 + i * 10, 22)
    # bottom-left ability slots: recall (E) and the Hover ultimate (R, draft name)
    B0 = 326
    for y in range(B0 - 10, H):
        k = 0.55 + 0.45 * (1 - (y - (B0 - 10)) / (H - B0 + 10))
        img[y, :150] = (img[y, :150].astype(np.float32) * k).astype(np.uint8)
    blit_icon(img, RECALL, 12, B0)
    img[B0 + 1:B0 + 6, 23:57] = ink
    img[B0 + 2:B0 + 5, 24:56] = RGB['g']
    img[B0 + 2:B0 + 5, 24:45] = RGB['j']
    img[B0 + 2, 24:45] = RGB['k']
    if lang == 'zh':
        TC(img, 62, B0 - 1, 'E 回收', RGB['6'], outline=ink)
    else:
        T(img, 62, B0, 'E RECALL', RGB['6'], outline=ink)
    R0 = B0 + 14
    blit_icon(img, feather_burst(), 11, R0 - 1)
    for i in range(6):
        x = 23 + i * 6
        img[R0:R0 + 6, x:x + 5] = ink
        img[R0 + 1:R0 + 5, x + 1:x + 4] = RGB['k'] if i < 4 else RGB['2']
        if i < 4:
            img[R0 + 1, x + 1:x + 4] = RGB['l']
    if lang == 'zh':
        TC(img, 62, R0 - 1, 'R 悬停', RGB['6'], outline=ink)
    else:
        T(img, 62, R0, 'R HOVER', RGB['6'], outline=ink)
    # top-centre: night progress, wave
    cx = W // 2
    blit_icon(img, MOON, cx - 72, 9)
    blit_icon(img, SUN, cx + 63, 9)
    for i in range(10):
        x = cx - 60 + i * 12
        img[12:18, x:x + 10] = ink
        col = RGB['k'] if i < 6 else (RGB['j'] if i == 6 else RGB['2'])
        img[13:17, x + 1:x + 9] = col
        if i < 6:
            img[13, x + 1:x + 9] = RGB['l']
    if lang == 'zh':
        if FONT == "A":
            tmp = np.zeros_like(img)
            lw = draw_cjk(tmp, 0, 0, '第7波', RGB['k'])
            total = lw + 8 + text_width('1:42')
            draw_cjk(img, cx - total // 2, 22, '第7波', RGB['k'], outline=ink)
            draw_text(img, cx - total // 2 + lw + 8, 24, '1:42', RGB['6'], outline=ink)
        else:
            VECTOR_TEXT.append((cx, 23, ('第7波', '1:42'), (RGB['k'], RGB['6']), 'center'))
    else:
        if FONT == "A":
            draw_text(img, cx - 34, 24, 'WAVE 7', RGB['k'], outline=ink)
            draw_text(img, cx + 10, 24, '1:42', RGB['6'], outline=ink)
        else:
            VECTOR_TEXT.append((cx, 23, ('WAVE 7', '1:42'), (RGB['k'], RGB['6']), 'center'))
    # top-right: coins and intruders left
    coin = S.coin()
    blit_icon(img, coin, W - 58, 9)
    T(img, W - 46, 11, '247', RGB['l'], outline=ink)
    blit_icon(img, INTRUDER, W - 57, 22)
    T(img, W - 46, 23, '6', RGB['v'], outline=ink)
    # world-space feedback: damage number, crosshair
    T(img, 436, 180, '25', RGB['l'], outline=ink)
    reticle = icon(["...#m#...", "...#m#...", "...#.#...", "###...###", "mm.....mm", "###...###", "...#.#...", "...#m#...", "...#m#..."], {'#': '0'})
    blit_icon(img, reticle, 452, 194)
    return img


def render(lang='zh'):
    build_floor()
    build_wall()
    build_objects()
    build_fx()
    lit = light_scene()
    glow = bloom(lit)
    low = (np.clip(lit, 0, 1) * 255).astype(np.uint8)
    if CLEAN:
        return Image.fromarray(low), None
    low = hud(low.copy(), lang)
    up = np.asarray(Image.fromarray(low).resize((W * 3, H * 3), Image.NEAREST), np.float32) / 255
    # keep the HUD crisp: no bloom over the top band text area
    mask = np.ones((H * 3, W * 3, 1), np.float32)
    mask[:20 * 3] = 0.3
    out = up + glow * mask
    # vignette
    yy, xx = np.mgrid[:H * 3, :W * 3].astype(np.float32)
    v = ((xx / (W * 3) - 0.5) ** 2 * 1.1 + (yy / (H * 3) - 0.5) ** 2 * 1.4)
    out *= np.clip(1.08 - v * 0.9, 0.55, 1)[..., None]
    final = Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8))
    if VECTOR_TEXT:
        vector_text(final)
    return Image.fromarray(low), final


def vector_text(im):
    from PIL import ImageDraw, ImageFont
    d = ImageDraw.Draw(im)
    latin = ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf", 22)
    cjk = ImageFont.truetype("C:/Windows/Fonts/msyhbd.ttc", 24)
    ink = RGB['0']
    for x, y, s, color, kind in VECTOR_TEXT:
        if kind == 'center':
            (a, b), (ca, cb) = s, color
            # first part may be CJK
            fa = cjk if any(ord(ch) > 127 for ch in a) else latin
            wa, wb = fa.getlength(a), latin.getlength(b)
            gap = 22
            x0 = x * 3 - (wa + gap + wb) / 2
            d.text((x0, y * 3 - 4), a, font=fa, fill=ca, stroke_width=3, stroke_fill=ink)
            d.text((x0 + wa + gap, y * 3), b, font=latin, fill=cb, stroke_width=3, stroke_fill=ink)
            continue
        f = cjk if kind == 'cjk' else latin
        d.text((x * 3, y * 3 - (4 if kind == 'cjk' else 0)), s, font=f, fill=color, stroke_width=3, stroke_fill=ink)


if __name__ == '__main__':
    lang = sys.argv[2] if len(sys.argv) > 2 else 'zh'
    FONT = sys.argv[3] if len(sys.argv) > 3 else 'A'
    CLEAN = FONT == 'clean'
    low, final = render(lang)
    if CLEAN:
        low.save(sys.argv[1])
        print('clean plate', low.size)
    else:
        final.save(sys.argv[1])
        low.save(sys.argv[1].replace('.png', '_native640.png'))
        print('ok', final.size)
