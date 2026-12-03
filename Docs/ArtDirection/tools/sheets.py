"""Reference sheets for the art direction: characters, props, palette (+ .gpl/.hex)."""
import os
import sys
import numpy as np
from PIL import Image
from artkit import Spr, RGB, PALETTE, draw_text, draw_cjk, text_width
import sprites as S

OUT = sys.argv[1]
OLD = sys.argv[2]  # Assets/Art/Sprites
os.makedirs(OUT, exist_ok=True)
BG = RGB['1']
FLOOR = RGB['2']
LABEL = RGB['6']
DIM = RGB['5']


def canvas(w, h):
    a = np.zeros((h, w, 4), np.uint8)
    a[..., :3] = BG
    a[..., 3] = 255
    return a


def blit(a, img, x, y):
    src = np.asarray(img.convert('RGBA'))
    h, w = src.shape[:2]
    m = src[..., 3] > 0
    a[y:y + h, x:x + w][m] = src[m]


def save(a, name, scale):
    im = Image.fromarray(a, 'RGBA').convert('RGB')
    im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
    im.save(os.path.join(OUT, name))
    print(name, im.size)


# ----------------------------------------------------------------- characters
def characters():
    new = [
        (S.kestrel_f(), 'KESTREL', '主角', '32x32'),
        (S.rusher().flipped(), 'RUSHER', '突袭者', '32x32'),
        (S.guardbot().flipped(), 'GUARD BOT', '警卫机器人', '32x32'),
        (S.brute(), 'BRUTE', '重装者', '48x48'),
        (S.overseer(1), 'OVERSEER P1', 'BOSS 一阶段', '80x80'),
        (S.overseer(3), 'OVERSEER P3', 'BOSS 三阶段', '80x80'),
    ]
    old = ['kestrel', 'rusher', 'guardbot', 'brute']
    gap = 14
    colw = [max(s.w, text_width(n) + 2, 56) for s, n, _, _ in new]
    W = sum(colw) + gap * (len(new) + 1) + 26
    H = 300
    a = canvas(W, H)
    draw_cjk(a, 8, 6, '新方向', RGB['k'])
    draw_text(a, 50, 8, 'NEW', RGB['k'])
    floor_y = 108
    a[floor_y:floor_y + 3, 20:W - 6, :3] = FLOOR
    # height ruler
    for v in range(16, 81, 16):
        y = floor_y - v
        a[y, 16:22, :3] = RGB['3']
    draw_cjk(a, W - 120, 8, '刻度 = 16 像素', DIM)
    x = 26 + gap
    for (s, name, zh, size), cw in zip(new, colw):
        img = s.image()
        ox = x + (cw - s.w) // 2
        blit(a, img, ox, floor_y - s.h + 2)
        draw_text(a, x, floor_y + 8, name, RGB['7'])
        draw_cjk(a, x, floor_y + 18, zh, LABEL)
        draw_text(a, x, floor_y + 33, size, DIM)
        x += cw + gap
    # old row
    oy = 170
    draw_cjk(a, 8, oy, '现在', RGB['5'])
    draw_text(a, 36, oy + 2, 'NOW', RGB['5'])
    floor2 = oy + 72
    a[floor2:floor2 + 3, 20:W - 6, :3] = FLOOR
    x = 26 + gap
    for nm, cw in zip(old, colw):
        img = Image.open(os.path.join(OLD, nm + '.png')).convert('RGBA')
        ox = x + (cw - img.width) // 2
        blit(a, img, ox, floor2 - img.height + 2)
        draw_text(a, x, floor2 + 8, nm.upper(), DIM)
        x += cw + gap
    draw_cjk(a, x, floor2 - 30, '旧 Boss 由 Brute 放大 1.65 倍', DIM)
    draw_cjk(a, x, floor2 - 14, '像素会变得粗细不一', DIM)
    save(a, 'characters.png', 4)


# ----------------------------------------------------------------- props
def props():
    items = [
        (S.pallet_rack(3, 72), 'PALLET RACK', '货架', '72x98'),
        (S.server_rack(1), 'SERVER RACK', '机柜', '36x84'),
        (S.crate(), 'CRATE', '可推木箱', '32x36'),
        (S.barrel(), 'BARREL', '爆炸油桶', '24x32'),
        (S.traffic_cone(), 'CONE', '路锥', '14x18'),
        (S.medkit(), 'MEDKIT', '血包', '14x14'),
        (S.coin(), 'COIN', '金币', '10x10'),
        (S.blade(0), 'BLADE', '飞刃', '12x12'),
        (S.blade(1), '', '', ''),
        (S.bolt(), 'BOLT', '敌方子弹', '9x9'),
    ]
    gap = 12
    colw = [max(s.w, text_width(n) if n else 0, 40 if n else 12) for s, n, _, _ in items]
    W = sum(colw) + gap * (len(items) + 1)
    H = 160
    a = canvas(W, H)
    floor_y = 112
    a[floor_y:floor_y + 3, 4:W - 4, :3] = FLOOR
    x = gap
    for (s, name, zh, size), cw in zip(items, colw):
        ox = x + (cw - s.w) // 2
        blit(a, s.image(), ox, floor_y - s.h + 2)
        if name:
            draw_text(a, x, floor_y + 8, name, RGB['7'])
            draw_cjk(a, x, floor_y + 18, zh, LABEL)
            draw_text(a, x, floor_y + 33, size, DIM)
        x += cw + gap
    save(a, 'props.png', 4)


# ----------------------------------------------------------------- palette
def palette():
    ramps = []
    for key, hx, ramp, role in PALETTE:
        if not ramps or ramps[-1][0] != ramp:
            ramps.append((ramp, []))
        ramps[-1][1].append((key, hx))
    sw, sh = 44, 22
    W = 96 + sw * 9 + 8
    H = 10 + len(ramps) * (sh + 6) + 4
    a = canvas(W, H)
    zh = {'Ink': '墨色', 'Steel': '钢灰', 'Night blue': '夜蓝', 'Warm': '暖橙', 'Wood': '木与肤',
          'Danger': '危险红', 'Signal': '信号绿'}
    y = 8
    for ramp, cols in ramps:
        draw_text(a, 6, y + 2, ramp.upper(), RGB['7'])
        draw_cjk(a, 6, y + 10, zh[ramp], LABEL)
        x = 96
        for key, hx in cols:
            a[y - 1:y + sh + 1, x - 1:x + sw - 1, :3] = RGB['4']
            a[y:y + sh, x:x + sw - 2, :3] = RGB[key]
            lum = 0.3 * RGB[key][0] + 0.59 * RGB[key][1] + 0.11 * RGB[key][2]
            draw_text(a, x + 3, y + sh - 9, hx.upper(), RGB['0'] if lum > 120 else RGB['6'])
            x += sw
        y += sh + 6
    save(a, 'palette.png', 3)
    with open(os.path.join(OUT, 'NightShift32.gpl'), 'w', encoding='utf-8') as f:
        f.write('GIMP Palette\nName: Night Shift 32\nColumns: 8\n#\n')
        for key, hx, ramp, role in PALETTE:
            r, g, b = RGB[key]
            f.write(f'{r:3d} {g:3d} {b:3d}\t{ramp} {key} - {role}\n')
    with open(os.path.join(OUT, 'NightShift32.hex'), 'w', encoding='utf-8') as f:
        f.write('\n'.join(hx for _, hx, _, _ in PALETTE) + '\n')
    print('palette files written')


characters()
props()
palette()
