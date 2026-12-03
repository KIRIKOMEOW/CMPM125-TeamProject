"""Measure sRGB display luma on the middle 76% of each full-size review frame."""
import argparse
import csv
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
NAMES = ("storage", "server", "loading", "security", "boss_p1")
REF = ROOT / "Docs/ArtDirection"
DEFAULT = REF / "progress/lighting2"


def measure(path, full_size=True):
    with Image.open(path) as image:
        if full_size and image.size != (1920, 1080):
            raise ValueError(f"{path}: expected 1920 x 1080, got {image.size}")
        height = image.height
        rgb = np.asarray(image.convert("RGB").crop((0, int(.12*height), image.width, int(.88*height))))
    luma = (rgb @ np.array([.2126, .7152, .0722])) / 255
    return (100*(luma < .08).mean(), 100*(luma >= .35).mean(), float(np.percentile(luma, 99)))


def accepted(values):
    dark, bright, high = values
    return 40 <= dark <= 60 and 2 <= bright <= 8 and .50 <= high <= .80


def compare(output, folder, baseline):
    output.mkdir(parents=True, exist_ok=True)
    thumb = (480, 270)
    board = Image.new("RGB", (3*thumb[0], len(NAMES)*306), "#17151f")
    draw = ImageDraw.Draw(board)
    with (output/"measurements.csv").open("w", encoding="utf-8", newline="") as report:
        writer = csv.writer(report)
        writer.writerow(["region","source","dark_pct","midtone_pct","bright_pct","p99"])
        for row, name in enumerate(NAMES):
            for col, (label,path) in enumerate((("Style target",REF/"styleframe2_A_zh.png"),
                                                ("Before",baseline/f"{name}.png"),("After",folder/f"{name}.png"))):
                x,y=col*480,row*306
                with Image.open(path) as image:
                    board.paste(image.convert("RGB").resize(thumb, Image.Resampling.NEAREST),(x,y+24))
                dark, bright, high = measure(path,col!=0)
                if col:
                    writer.writerow([name,label,round(dark,3),round(100-dark-bright,3),round(bright,3),round(high,5)])
                draw.text((x+4,y+6),f"{name} | {label}   dark {dark:.1f}%   bright {bright:.1f}%   P99 {high:.3f}",fill="#e6e9ee")
    board.save(output/"comparison.png")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, nargs="?", default=DEFAULT)
    parser.add_argument("--compare",type=Path,help="Write a side-by-side board and CSV in this directory")
    args = parser.parse_args()
    failed = False
    for name in NAMES:
        values = measure(args.directory / f"{name}.png")
        print(f"{name:10} dark {values[0]:5.2f}% | bright {values[1]:5.2f}% | P99 {values[2]:.4f}  {'PASS' if accepted(values) else 'FAIL'}")
        failed |= not accepted(values)
    if args.compare:
        compare(args.compare, args.directory, REF/"final")
    raise SystemExit(int(failed))
