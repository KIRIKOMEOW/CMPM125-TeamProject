"""Assemble visual review boards from the development player's full-resolution PNGs."""
import argparse
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Docs/ArtDirection"
FINAL = ART / "final"
FONT_PATH = next((ROOT / "Assets/Fonts").rglob("*.ttf"))
INK = "#0B0A12"
WHITE = "#E6E9EE"
AMBER = "#F7AD45"


def label(image, xy, text, size=24, color=WHITE):
    draw = ImageDraw.Draw(image)
    draw.fontmode = "1"
    draw.text(xy, text, font=ImageFont.truetype(str(FONT_PATH), size), fill=color, anchor="lm")


def read(name):
    return Image.open(FINAL / (name + ".png")).convert("RGB")


def board(size):
    return Image.new("RGB", size, INK)


def compare_world():
    sheet = board((1920, 600))
    reference = Image.open(ART / "styleframe2_A_en.png")
    for x, name, image in ((0,"定稿示意帧",reference),(960,"Windows 开发包 · 仓储区",read("storage"))):
        label(sheet, (x+24, 30), name, color=AMBER)
        sheet.paste(image.resize((960,540), Image.Resampling.NEAREST),(x,60))
    sheet.save(FINAL / "comparison.png")
    sheet = board((1920, 1176))
    for i,(name, caption) in enumerate((("storage","仓储区"),("server","机房"),("loading","装卸区"),("security","安保区"))):
        x,y=(i%2)*960,(i//2)*588
        label(sheet,(x+20,y+24),caption,color=AMBER)
        sheet.paste(read(name).resize((960,540), Image.Resampling.NEAREST),(x,y+48))
    sheet.save(FINAL / "regions.png")


def compare_hover(log):
    pattern = r"ART_REVIEW VIEW (\w+) player=\(([\d.]+),([\d.]+)\)"
    subjects = {name:(float(x),float(y)) for name,x,y in re.findall(pattern,log)}
    sheet = board((1440,1908))
    label(sheet,(20,25),"定稿分镜",color=AMBER)
    label(sheet,(740,25),"Windows 开发包 · 角色周围原始像素",color=AMBER)
    reference = Image.open(ART/"ult_storyboard.png")
    for i,(name,title) in enumerate((("hover_leap","起跳"),("hover_air","悬停"),("hover_release","撒羽"),("hover_recall","回收"))):
        rx=(i%2)*732
        ry=(i//2)*462
        top=50+i*462
        sheet.paste(reference.crop((rx,ry,rx+720,ry+450)),(0,top))
        im=read(name)
        x,y=subjects[name]
        left = max(0, min(im.width-720, round(im.width*x)-(220 if i>=2 else 345)))
        upper = max(0, min(im.height-450, round(im.height*(1-y))-225))
        sheet.paste(im.crop((left,upper,left+720,upper+450)),(720,top))
        label(sheet,(740,top+26),title,color=AMBER)
    sheet.save(FINAL/"hover-comparison.png")


def hud_detail():
    sheet=board((1920,1080))
    # Original display pixels, cropped from both live languages and enlarged by exactly two.
    cuts=[((13,8,515,112),(22,54)),((750,6,1174,108),(1052,54)),
          ((1724,8,1920,122),(22,299)),((0,958,598,1080),(470,293))]
    for y,lang in ((0,"en"),(540,"zh")):
        im=read("hud_"+lang)
        label(sheet,(24,y+25), "HUD · ENGLISH" if lang=="en" else "HUD · 简体中文",color=AMBER)
        for region,(x,top) in cuts:
            detail=im.crop(region)
            sheet.paste(detail.resize((detail.width*2,detail.height*2),Image.Resampling.NEAREST),(x,y+top))
    sheet.save(FINAL/"hud-detail.png")


if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("log",type=Path,help="Log from the full Windows review with ART_REVIEW VIEW coordinates")
    args=parser.parse_args()
    compare_world()
    compare_hover(args.log.read_text(encoding="utf-8",errors="replace"))
    hud_detail()

