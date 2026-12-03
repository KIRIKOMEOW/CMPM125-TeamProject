"""Tiny pixel-art toolkit for the Night Shift style previews.

Every sprite is a grid of palette keys. Upper-case letters (and '*') mark the
same colour as their lower-case key, but emissive: lighting does not darken
them and they feed the bloom pass.
"""
import numpy as np
from PIL import Image

PALETTE = [
    # key, hex, ramp, role
    ('0', '0b0a12', 'Ink', 'outline, deepest shadow'),
    ('1', '17151f', 'Ink', 'dark cloth, rubber'),
    ('2', '24222f', 'Ink', 'concrete shadow, pants'),
    ('3', '353548', 'Steel', 'concrete, hoodie'),
    ('4', '4c5068', 'Steel', 'steel mid'),
    ('5', '6e7690', 'Steel', 'steel light'),
    ('6', 'a0a8b8', 'Steel', 'plastic, reflective tape'),
    ('7', 'e6e9ee', 'Steel', 'specular, blade edge'),
    ('a', '13223a', 'Night blue', 'ambient shadow'),
    ('b', '1d3a5a', 'Night blue', 'uniform shadow'),
    ('c', '2c5a7c', 'Night blue', 'uniform base, rack uprights'),
    ('d', '4386a0', 'Night blue', 'uniform light'),
    ('e', '7cc8d4', 'Night blue', 'server glow, screens'),
    ('f', 'd8fbff', 'Night blue', 'screen highlight, moonlight'),
    ('g', '3a1d17', 'Warm', 'rust dark'),
    ('h', '7a2e1b', 'Warm', 'scarf shadow'),
    ('i', 'c24e22', 'Warm', 'rack beams, scarf'),
    ('j', 'ec7a2c', 'Warm', 'Kestrel orange, blade trail'),
    ('k', 'f7ad45', 'Warm', 'sodium lamp, hazard paint'),
    ('l', 'ffd97a', 'Warm', 'coin, highlight'),
    ('m', 'fff6dc', 'Warm', 'flashlight core'),
    ('n', '4a3226', 'Wood', 'pallet, cardboard dark'),
    ('o', '7d5636', 'Wood', 'cardboard'),
    ('p', 'b98157', 'Wood', 'cardboard light, skin shadow'),
    ('q', 'edc39a', 'Wood', 'skin, tape'),
    ('r', '2a0d1c', 'Danger', 'enemy dark'),
    ('s', '5e1430', 'Danger', 'enemy shadow'),
    ('t', 'a81f3c', 'Danger', 'barrel, crowbar'),
    ('u', 'ec3b4c', 'Danger', 'enemy eyes, alarm'),
    ('v', 'ff8f80', 'Danger', 'enemy glow core'),
    ('w', '1f6b4f', 'Signal', 'exit sign dark'),
    ('x', '4fd08a', 'Signal', 'exit sign, medkit, OK'),
]
HEX = {k: h for k, h, _, _ in PALETTE}
RGB = {k: tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) for k, h in HEX.items()}
EMISSIVE_ALIAS = {'*': '7'}


def resolve(key):
    """Return (palette key, emissive flag) for a grid cell."""
    if key in EMISSIVE_ALIAS:
        return EMISSIVE_ALIAS[key], True
    if key.isalpha() and key.isupper():
        return key.lower(), True
    return key, False


class Spr:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.g = [['.'] * w for _ in range(h)]

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.g[y][x] = c

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return self.g[y][x]
        return '.'

    def rect(self, x0, y0, x1, y1, c):
        for y in range(min(y0, y1), max(y0, y1) + 1):
            for x in range(min(x0, x1), max(x0, x1) + 1):
                self.px(x, y, c)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    self.px(x, y, c)

    def line(self, x0, y0, x1, y1, c):
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.px(x0, y0, c)
            if x0 == x1 and y0 == y1:
                break
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def recolor(self, src, dst, region=None):
        x0, y0, x1, y1 = region or (0, 0, self.w - 1, self.h - 1)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if self.get(x, y) == src:
                    self.px(x, y, dst)

    def rows(self, x0, y0, rows):
        """Stamp ASCII rows; '.' leaves the pixel untouched."""
        for j, row in enumerate(rows):
            for i, c in enumerate(row):
                if c != '.':
                    self.px(x0 + i, y0 + j, c)

    def outline(self, c='0', diagonal=False):
        add = []
        for y in range(self.h):
            for x in range(self.w):
                if self.g[y][x] != '.':
                    continue
                nb = [(1, 0), (-1, 0), (0, 1), (0, -1)]
                if diagonal:
                    nb += [(1, 1), (-1, -1), (1, -1), (-1, 1)]
                if any(self.get(x + dx, y + dy) not in ('.', c) for dx, dy in nb):
                    add.append((x, y))
        for x, y in add:
            self.g[y][x] = c

    def flipped(self):
        s = Spr(self.w, self.h)
        s.g = [list(reversed(r)) for r in self.g]
        return s

    def mirror_left_to_right(self):
        """Copy the left half onto the right half (for symmetric front views)."""
        for y in range(self.h):
            for x in range(self.w // 2):
                self.g[y][self.w - 1 - x] = self.g[y][x]

    def arrays(self):
        """Return (rgb float array, alpha bool array, emissive bool array)."""
        rgb = np.zeros((self.h, self.w, 3), np.float32)
        alpha = np.zeros((self.h, self.w), bool)
        emis = np.zeros((self.h, self.w), bool)
        for y in range(self.h):
            for x in range(self.w):
                k = self.g[y][x]
                if k == '.':
                    continue
                base, e = resolve(k)
                rgb[y, x] = RGB[base]
                alpha[y, x] = True
                emis[y, x] = e
        return rgb / 255.0, alpha, emis

    def image(self, scale=1, bg=None):
        rgb, alpha, _ = self.arrays()
        a = np.dstack([rgb * 255, alpha[..., None] * 255]).astype(np.uint8)
        im = Image.fromarray(a, 'RGBA')
        if bg is not None:
            b = Image.new('RGBA', im.size, bg)
            b.alpha_composite(im)
            im = b
        if scale != 1:
            im = im.resize((self.w * scale, self.h * scale), Image.NEAREST)
        return im


# ---------------------------------------------------------------- 5x7 font
GLYPHS = {
    'A': ".###.|#...#|#...#|#####|#...#|#...#|#...#",
    'B': "####.|#...#|#...#|####.|#...#|#...#|####.",
    'C': ".###.|#...#|#....|#....|#....|#...#|.###.",
    'D': "####.|#...#|#...#|#...#|#...#|#...#|####.",
    'E': "#####|#....|#....|####.|#....|#....|#####",
    'F': "#####|#....|#....|####.|#....|#....|#....",
    'G': ".###.|#...#|#....|#.###|#...#|#...#|.####",
    'H': "#...#|#...#|#...#|#####|#...#|#...#|#...#",
    'I': ".###.|..#..|..#..|..#..|..#..|..#..|.###.",
    'J': "..###|...#.|...#.|...#.|...#.|#..#.|.##..",
    'K': "#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#",
    'L': "#....|#....|#....|#....|#....|#....|#####",
    'M': "#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#",
    'N': "#...#|#...#|##..#|#.#.#|#..##|#...#|#...#",
    'O': ".###.|#...#|#...#|#...#|#...#|#...#|.###.",
    'P': "####.|#...#|#...#|####.|#....|#....|#....",
    'Q': ".###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#",
    'R': "####.|#...#|#...#|####.|#.#..|#..#.|#...#",
    'S': ".####|#....|#....|.###.|....#|....#|####.",
    'T': "#####|..#..|..#..|..#..|..#..|..#..|..#..",
    'U': "#...#|#...#|#...#|#...#|#...#|#...#|.###.",
    'V': "#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
    'W': "#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.",
    'X': "#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
    'Y': "#...#|#...#|.#.#.|..#..|..#..|..#..|..#..",
    'Z': "#####|....#|...#.|..#..|.#...|#....|#####",
    '0': ".###.|#...#|#..##|#.#.#|##..#|#...#|.###.",
    '1': "..#..|.##..|..#..|..#..|..#..|..#..|.###.",
    '2': ".###.|#...#|....#|...#.|..#..|.#...|#####",
    '3': "####.|....#|....#|.###.|....#|....#|####.",
    '4': "...#.|..##.|.#.#.|#..#.|#####|...#.|...#.",
    '5': "#####|#....|####.|....#|....#|#...#|.###.",
    '6': ".###.|#....|#....|####.|#...#|#...#|.###.",
    '7': "#####|....#|...#.|..#..|.#...|.#...|.#...",
    '8': ".###.|#...#|#...#|.###.|#...#|#...#|.###.",
    '9': ".###.|#...#|#...#|.####|....#|....#|.###.",
    ':': ".....|..#..|..#..|.....|..#..|..#..|.....",
    '/': "....#|...#.|...#.|..#..|.#...|.#...|#....",
    '-': ".....|.....|.....|.###.|.....|.....|.....",
    '.': ".....|.....|.....|.....|.....|.##..|.##..",
    '!': "..#..|..#..|..#..|..#..|..#..|.....|..#..",
    'x': ".....|.....|#...#|.#.#.|..#..|.#.#.|#...#",
    '+': ".....|..#..|..#..|#####|..#..|..#..|.....",
    '%': "##..#|##..#|...#.|..#..|.#...|#..##|#..##",
}


def text_width(s, spacing=1):
    w = 0
    for ch in s:
        w += 3 if ch == ' ' else 5 + spacing
    return max(0, w - spacing)


def draw_text(img, x, y, s, color, outline=None, spacing=1):
    """Draw 5x7 text into a numpy uint8 RGB(A) array, optionally with a 1px outline."""
    def plot(px, py, col):
        if 0 <= py < img.shape[0] and 0 <= px < img.shape[1]:
            img[py, px, :3] = col
            if img.shape[2] == 4:
                img[py, px, 3] = 255
    cells = []
    cx = x
    for ch in s:
        if ch == ' ':
            cx += 3
            continue
        g = GLYPHS.get(ch, GLYPHS.get(ch.upper()))
        if g is None:
            cx += 6
            continue
        for j, row in enumerate(g.split('|')):
            for i, c in enumerate(row):
                if c == '#':
                    cells.append((cx + i, y + j))
        cx += 5 + spacing
    if outline is not None:
        s_cells = set(cells)
        for (px, py) in cells:
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
                if (px + dx, py + dy) not in s_cells:
                    plot(px + dx, py + dy, outline)
    for (px, py) in cells:
        plot(px, py, color)
    return cx - x


def draw_cjk(img, x, y, s, color, outline=None):
    """Draw Chinese with SimSun's 12px embedded bitmap (stand-in for a pixel CJK font)."""
    from PIL import ImageDraw, ImageFont
    font = ImageFont.truetype("C:/Windows/Fonts/simsun.ttc", 12)
    w = int(font.getlength(s)) + 4
    m = Image.new('L', (w, 16), 0)
    d = ImageDraw.Draw(m)
    d.fontmode = "1"
    d.text((1, 1), s, font=font, fill=255)
    mask = np.array(m) > 0
    ys, xs = np.nonzero(mask)
    def plot(px, py, col):
        if 0 <= py < img.shape[0] and 0 <= px < img.shape[1]:
            img[py, px, :3] = col
            if img.shape[2] == 4:
                img[py, px, 3] = 255
    if outline is not None:
        for py, px in zip(ys, xs):
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
                qx, qy = px + dx, py + dy
                if not (0 <= qy < mask.shape[0] and 0 <= qx < mask.shape[1] and mask[qy, qx]):
                    plot(x + qx - 1, y + qy - 1, outline)
    for py, px in zip(ys, xs):
        plot(x + px - 1, y + py - 1, color)
    return w - 4
