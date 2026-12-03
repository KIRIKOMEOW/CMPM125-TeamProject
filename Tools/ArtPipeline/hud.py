"""Draw the native UI sprites using the approved colours and a four-connected ink edge."""
import json
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/Art/Sprites48/HUD"
PALETTE = [bytes.fromhex(line) + b"\xff" for line in
           (ROOT / "Docs/ArtDirection/NightShift32.hex").read_text().splitlines()]
CLEAR = b"\x00" * 4

# Each letter is a flat colour. The blank margin carries the ink silhouette.
ICONS = {
    "heart": ([".rrr.rrr.", "rrrrrrrrr", "rhhrrrrrr", "rhrrrrrrr", ".rrrrrrr.", "..rrrrd..", "...rrd...", "....d...."], {"r": 28, "h": 29, "d": 27}),
    "feather": ([".........ss", ".......aahs", "......aahh.", ".....ddhh..", "...aaahh...", "..aaahh....", "..ddhh.....", ".aahh......", ".ahh.......", ".hh........", "ss........."], {"s":7,"h":19,"d":15,"a":17}),
    "recall": (["...aaa...a", ".aahhaa.aa", "aah...aaaa", "ah....aaaa", "ah...aaaaa", "aa........", "aa........", ".aa.....aa", "..aaaaaaa.", "....aaa..."], {"a":18,"h":19}),
    "hover": (["a....h....a", "ah...h...ha", ".ah.aha.ha.", ".ah.aha.ha.", "..h..h..h..", "a..h.h.h..a", ".ahh.h.hha.", "...hhhh....", ".....h.....", "....h.h...."], {"a":17,"h":19}),
    "coin": (["...aaa...", ".ahhhhaa.", "ahhaaaada", "ahaaahada", "ahaahhada", "ahhaaadda", ".aaaadda.", "...ddd..."], {"a":18,"h":19,"d":16}),
    "enemy": (["...nnn...", "..nnnnn..", ".nnnsnnn.", "nsnnnnnnn", "nrrnnnrrn", ".rrr.rrr.", ".nnnsnnn.", "..nsssn..", "...nnn..."], {"n":3,"s":4,"r":28}),
    "moon": (["....hhw..", "..hhw....", ".hww.....", "hww......", "hww......", "hwww.....", ".hwww...h", "..hwwwwww", "....hhhh."], {"h":6,"w":13}),
    "sun": ([".....h.....", ".a.......a.", "...aaaaa...", "..ahhhhha..", "..ahhahha..", "h.ahhaaah.h", "..ahhaaah..", "..aaahhaa..", "...aaaaa...", ".a.......a.", ".....h....."], {"a":18,"h":19}),
}

def write_png(path, rows):
    def chunk(kind, data):
        return (struct.pack(">I", len(data)) + kind + data
                + struct.pack(">I", zlib.crc32(kind + data)))
    height, width = len(rows), len(rows[0])
    scan = b"".join(b"\x00" + b"".join(row) for row in rows)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(scan, 9)) + chunk(b"IEND", b""))
    return [width, height]

def icon_rows(pattern, colours):
    body = {}
    x0 = (13 - max(map(len, pattern))) // 2
    y0 = (13 - len(pattern)) // 2
    for y, row in enumerate(pattern, y0):
        for x, char in enumerate(row, x0):
            if char in colours:
                body[x, y] = PALETTE[colours[char]]
    rows = [[CLEAR] * 13 for _ in range(13)]
    for x, y in body:
        for dx, dy in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            rows[y + dy][x + dx] = PALETTE[0]
    for (x, y), colour in body.items():
        rows[y][x] = colour
    return rows

def pip(width, light, fill):
    rows = [[PALETTE[0]] * width for _ in range(7)]
    for y in range(1, 6):
        rows[y][1:-1] = [PALETTE[light if y == 1 else fill]] * (width - 2)
    return rows

if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    assets = {name: icon_rows(*spec) for name, spec in ICONS.items()}
    assets.update({"pip_done": pip(14, 19, 18), "pip_current": pip(14, 20, 17),
                   "pip_todo": pip(14, 4, 2), "pip_boss": pip(14, 28, 26),
                   "pip_boss_on": pip(14, 29, 28),
                   "charge_on": pip(8, 19, 18), "charge_off": pip(8, 3, 2),
                   "health_fill": [[PALETTE[c]] * 2 for c in (29, 28, 28, 28, 28, 27)],
                   "recall_fill": [[PALETTE[c]] * 2 for c in (19, 18, 18, 18, 17)]})
    sizes = {}
    for name, rows in assets.items():
        key = "hud_" + name
        sizes[key] = write_png(OUTPUT / (key + ".png"), rows)
    (Path(__file__).with_name("hud.json")).write_text(json.dumps(sizes, indent=2) + "\n")
