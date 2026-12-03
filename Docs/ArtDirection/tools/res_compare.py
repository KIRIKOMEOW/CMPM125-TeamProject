"""32px @640x360 vs 48px @960x540 at the same on-screen size (1080p), plus a 48px close-up."""
import sys
import numpy as np
from PIL import Image
import sprites as S
import sprites48 as S48
from artkit import RGB, draw_cjk, draw_text

OUT = sys.argv[1]
BG = RGB['1']


def on_bg(spr, scale, pad):
    im = spr.image(scale)
    c = Image.new('RGB', (im.width + pad * 2, im.height + pad * 2), BG)
    c.paste(im, (pad, pad), im)
    return c


# same screen size: 32px x3 and 48px x2 are both 96px tall on a 1080p screen
a = on_bg(S.kestrel_f(), 3, 12)
b = on_bg(S48.kestrel48(), 2, 12)
fa = on_bg(S.feather('flight'), 3, 12)
fb = on_bg(S48.feather48(), 2, 12)
close = on_bg(S48.kestrel48(), 6, 18)
fclose = on_bg(S48.feather48(), 6, 18)

label_h = 44
col1 = max(a.width, fa.width, 200)
col2 = max(b.width, fb.width, 200)
W = 20 + col1 + 20 + col2 + 40 + close.width + 20
H = max(close.height + fclose.height + 20, a.height + fa.height + 40) + label_h + 10
sheet = Image.new('RGB', (W, H), BG)
x = 20
x2 = x + col1 + 20
x3 = x2 + col2 + 40
sheet.paste(a, (x, label_h)); sheet.paste(fa, (x, label_h + a.height + 10))
sheet.paste(b, (x2, label_h)); sheet.paste(fb, (x2, label_h + b.height + 10))
sheet.paste(close, (x3, label_h)); sheet.paste(fclose, (x3, label_h + close.height + 20))
arr = np.array(sheet)
for (lx, s, k) in ((x, '640x360  32px', '6'), (x2, '960x540  48px', 'k')):
    lab = np.zeros((16, 120, 3), np.uint8); lab[...] = BG
    draw_text(lab, 0, 4, s.upper(), RGB[k])
    big = np.array(Image.fromarray(lab).resize((240, 32), Image.NEAREST))
    arr[8:40, lx:lx + 240] = big
lab = np.zeros((16, 140, 3), np.uint8); lab[...] = BG
draw_cjk(lab, 0, 2, '48px 放大 6 倍看细节', RGB['6'])
arr[8:40, x3:x3 + 280] = np.array(Image.fromarray(lab).resize((280, 32), Image.NEAREST))
sheet = Image.fromarray(arr)
sheet.save(OUT)
print(OUT, sheet.size)
