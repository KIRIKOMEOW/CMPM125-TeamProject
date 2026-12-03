"""Make the itch key art from approved game pixels, and encode two real capture sequences."""
import argparse
import shutil
import subprocess
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Sprites48"
PAGE = ROOT / "Docs/Release/itch"
PAL = [tuple(bytes.fromhex(s)) for s in (ROOT / "Docs/ArtDirection/NightShift32.hex").read_text().split()]
INK, STEEL, AMBER, HONEY = PAL[0], PAL[3], PAL[17], PAL[19]
NEAREST = Image.Resampling.NEAREST

# Original condensed display alphabet, drawn directly on the cover's native pixel grid.
LETTERS = {
    "N": ["11001","11101","11101","11111","10111","10111","10011"],
    "I": ["111","010","010","010","010","010","111"],
    "G": ["01111","11000","11000","11011","11001","11001","01111"],
    "H": ["11001","11001","11001","11111","11001","11001","11001"],
    "T": ["11111","11111","00110","00110","00110","00110","00110"],
    "S": ["01111","11000","11000","01110","00011","00011","11110"],
    "F": ["11111","11000","11000","11110","11000","11000","11000"],
}


def icons():
    crop = Image.open(ART / "Characters/kestrel_idle.png").convert("RGBA").crop((6, 2, 34, 30))
    dest = ROOT / "Assets/Art/AppIcons"
    dest.mkdir(parents=True, exist_ok=True)
    for n in [16, 24, 32, 48, 64, 96, 128, 256]:
        crop.resize((n, n), NEAREST).save(dest / f"Kestrel-{n}.png")


def lettering(canvas, word, x, y, scale, light):
    cells = []
    for char in word:
        for row, strip in enumerate(LETTERS[char]):
            for col, bit in enumerate(strip):
                if bit == "1":
                    cells.append((x + col * scale, y + row * scale))
        x += (len(LETTERS[char][0]) + 1) * scale
    draw = ImageDraw.Draw(canvas)
    for dx, dy, color in [(2, 3, INK), (0, 0, light)]:
        for x, y in cells:
            draw.rectangle((x+dx, y+dy, x+dx+scale-1, y+dy+scale-1), fill=color)


def cover(screenshot):
    # The shelf crop sits behind the subject. Keep the HUD and the original player outside it.
    room = Image.open(screenshot).convert("RGB").crop((168, 182, 815, 792))
    room = np.asarray(room.resize((315, 250), NEAREST), dtype=float)
    y, x = np.mgrid[0:250, 0:315]
    # A separate hard-edged cone keeps the flyer legible at thumbnail sizes.
    cone = (x > 134) & (abs(y - (168 - .12*(x-134))) < (x-134)*.30)
    key = np.clip(1 - ((x-136)**2 / 160**2 + (y-166)**2 / 92**2), 0, 1)
    image = room * (.55 + .57*key[:, :, None]) + np.array([10, 8, 15])
    image += cone[:, :, None] * np.array([65, 58, 48]) * np.clip(1-(x-134)/230, 0, 1)[:, :, None]
    image *= np.clip(.40 + y/135, .40, 1.0)[:, :, None]
    # Ordered dithering gives the illumination a fixed pixel texture.
    bayer = np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]])
    image += (bayer[y % 4, x % 4] - 7.5)[:, :, None] * .82
    distances = ((image[:, :, None] - np.array(PAL))**2).sum(axis=3)
    canvas = Image.fromarray(np.array(PAL, dtype=np.uint8)[distances.argmin(axis=2)])
    draw = ImageDraw.Draw(canvas)
    for ex, ey in [(219,115), (267,134), (290,102), (55,140)]:
        for pupil in (ex, ex+6):
            draw.rectangle((pupil-1,ey,pupil+1,ey+1),fill=PAL[27])
            draw.point((pupil+1,ey),fill=PAL[29])
    draw.ellipse((62,216,139,225),fill=INK)
    def sprite(path, position, size, degrees=0):
        src = Image.open(ART / path).convert("RGBA")
        src = src.resize((src.width*size, src.height*size), NEAREST)
        if degrees:
            src = src.rotate(degrees, NEAREST, expand=True)
        canvas.paste(src, position, src)
    sprite("Characters/kestrel_idle.png",(34,92),3)
    sprite("Weapons/feather_flight.png",(173,155),1,9)
    sprite("Weapons/feather_flight.png",(227,140),2,12)
    lettering(canvas,"NIGHT",19,13,5,PAL[20])
    lettering(canvas,"SHIFT",19,55,5,HONEY)
    draw.line((20,99,145,99),fill=AMBER,width=2)
    for i in range(5):
        dx = 152 + 7*i
        draw.polygon([(dx,100),(dx+3,96),(dx+6,96),(dx+3,100)],fill=AMBER)
    PAGE.mkdir(parents=True, exist_ok=True)
    canvas.resize((630,500),NEAREST).save(PAGE / "cover.png")


def gallery(source):
    shots = PAGE / "screenshots"
    shots.mkdir(parents=True, exist_ok=True)
    for name, dest in [("storage","01-storage"),("server","02-server"),("loading","03-loading"),
                       ("boss_laser","04-overseer"),("hover_release","05-hover")]:
        path = source / (name + ".png")
        if Image.open(path).size != (1920,1080):
            raise ValueError(f"{path} must be a 1920 × 1080 player capture")
        shutil.copyfile(path, shots / (dest + ".png"))
    cover(source / "storage.png")


def films(source):
    dest = PAGE / "gifs"
    dest.mkdir(parents=True, exist_ok=True)
    for name in ["combo","hover"]:
        frames = sorted((source / name).glob("*.png"))
        if len(frames) != 120 or any(Image.open(f).size != (960,540) for f in frames):
            raise ValueError(f"{name} must contain 120 live 960 × 540 captures at 20 fps")
        path = dest / (name + ".gif")
        for colors in [160, 96, 64, 32]:
            graph = (f"split[a][b];[a]palettegen=max_colors={colors}:stats_mode=diff[p];"
                     "[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle")
            subprocess.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-framerate","20",
                            "-i",str(frames[0].parent / "%03d.png"),"-filter_complex",graph,
                            "-loop","0",str(path)], check=True)
            if path.stat().st_size <= 8_000_000:
                break
        else:
            raise ValueError(f"{name} exceeded the itch brief's size limit")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["icons", "gallery", "films", "cover"])
    parser.add_argument("source", type=Path, nargs="?")
    args = parser.parse_args()
    if args.mode == "icons":
        icons()
    elif args.source is None:
        parser.error("Supply the capture directory or cover source PNG")
    else:
        {"gallery":gallery, "films":films, "cover":cover}[args.mode](args.source)

