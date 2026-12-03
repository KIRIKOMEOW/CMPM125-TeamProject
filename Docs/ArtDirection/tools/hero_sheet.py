"""Close-up sheet: Kestrel v2 (female) and the feather blades, at true pixel size scaled x5."""
import sys
import numpy as np
from PIL import Image
import sprites as S
from artkit import RGB, draw_text, draw_cjk, text_width

OUT = sys.argv[1]


def burst():
    a = S.feather('icon')
    b = a.flipped()
    for y in range(a.h):
        for x in range(a.w):
            if b.g[y][x] != '.' and a.g[y][x] in ('.', '0'):
                a.g[y][x] = b.g[y][x]
    return a


groups = [
    ('主角', [
        (S.kestrel(), 'V1', '上一版'),
        (S.kestrel_f(), 'KESTREL', '待机'),
        (S.kestrel_f('air'), 'HOVER', '大招悬停'),
    ]),
    ('羽刃', [
        (S.feather('flight'), 'FLIGHT', '飞行中'),
        (S.rotated(S.feather('flight'), 40), '', '任意角度'),
        (S.feather('stuck'), 'PLANTED', '插在地上'),
        (S.feather('icon'), 'HUD', '手中'),
        (S.feather('icon_off'), '', '已投出'),
        (burst(), 'ULT', '大招图标'),
    ]),
]
gap = 12
cols = []
for g, items in groups:
    for s, en, zh in items:
        cols.append((s, en, zh))
widths = [max(s.w, text_width(en) if en else 0, 12 * len(zh.replace(" ", "")) - 6 * zh.count(" ") + 4, 30) for s, en, zh in cols]
W = sum(widths) + gap * (len(cols) + 2) + 16
H = 92
a = np.zeros((H, W, 3), np.uint8)
a[...] = RGB['1']
floor = 50
a[floor:floor + 2, 6:W - 6] = RGB['2']
x = gap
gi = 0
for g, items in groups:
    draw_cjk(a, x, 4, g, RGB['k'])
    for s, en, zh in items:
        w = widths[gi]
        img = np.asarray(s.image())
        ox = x + (w - s.w) // 2
        oy = floor - s.h + 1
        m = img[..., 3] > 0
        a[oy:oy + s.h, ox:ox + s.w][m] = img[..., :3][m]
        if en:
            draw_text(a, x, floor + 8, en, RGB['7'])
        draw_cjk(a, x, floor + 18, zh, RGB['6'])
        x += w + gap
        gi += 1
    x += gap + 8
Image.fromarray(a).resize((W * 4, H * 4), Image.NEAREST).save(OUT)
print(OUT, W * 4, H * 4)
