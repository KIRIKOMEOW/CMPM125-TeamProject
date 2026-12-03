"""Regenerate authored 48-PPU tile sheets, decals, light cookies and bilingual signage."""
import argparse
import math
import os
import random
import re
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Art/Sprites48/Environment"
OUT.mkdir(parents=True, exist_ok=True)
PALETTE = ["#" + line.strip() for line in (ROOT / "Docs/ArtDirection/NightShift32.hex").read_text().splitlines()]
LOCALIZATION = (ROOT / "Assets/Scripts/UI/Loc.cs").read_text(encoding="utf-8-sig")


def canvas(w, h, base=None):
    image = Image.new("RGBA", (w, h), PALETTE[base] if base is not None else (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.fontmode = "1"
    return image, draw


def save(image, name):
    image.save(OUT / (name + ".png"), optimize=True)


def english_stencils():
    # Share the original painted ground-label alphabet with the retired scene builder.
    source = (ROOT / "Assets/Scripts/Editor/PixelArt.cs").read_text(encoding="utf-8-sig")
    glyphs = {ch: re.findall(r'"([01]{5})"', rows)
              for ch, rows in re.findall(r"\['([A-Z])'\]\s*=\s*new\[\]\s*\{([^}]+)\}", source)}
    # DOCK and EXIT introduce letters absent from the four original English decals.
    glyphs["K"] = ("10001", "10010", "10100", "11000", "10100", "10010", "10001")
    glyphs["X"] = ("10001", "10001", "01010", "00100", "01010", "10001", "10001")
    return glyphs


def stencil_label(text, glyphs):
    advances = [4 if ch == " " else 6 for ch in text]
    mask = Image.new("1", (sum(advances)-1, 7))
    pen = ImageDraw.Draw(mask)
    x = 0
    for ch, advance in zip(text, advances):
        if ch != " ":
            for y, row in enumerate(glyphs[ch]):
                for dx, bit in enumerate(row):
                    if bit == "1":
                        pen.point((x+dx, y), fill=1)
        x += advance
    return mask


def painted_number(text):
    # The 0 and 1 are the exact rectangle strokes of PixelArt.FloorLabel, in top-down coordinates.
    strokes = {
        "0": ((0,0,2,11),(11,0,13,11),(0,0,13,2),(0,9,13,11)),
        "1": ((4,0,6,11),(0,0,6,2),(0,10,10,11)),
        "4": ((0,0,2,7),(0,5,11,7),(9,0,11,11)),
    }
    glyphs = []
    for digit in text:
        rects = strokes[digit]
        glyph = Image.new("1", (1+max(rect[2] for rect in rects), 12))
        pen = ImageDraw.Draw(glyph)
        for rect in rects:
            pen.rectangle(rect, fill=1)
        glyphs.append(glyph)
    # Original floor numbers leave six empty columns between their painted digits.
    mask = Image.new("1", (sum(g.width for g in glyphs)+6*(len(glyphs)-1), 12))
    x = 0
    for glyph in glyphs:
        mask.paste(glyph, (x,0))
        x += glyph.width+6
    return mask


def paste_centered(image, mask, center, color):
    x, y = center
    left, top = x-mask.width//2, y-mask.height//2
    image.paste(color, (left,top,left+mask.width,top+mask.height), mask)


def floor(name, base, kind):
    # Four independently weathered one-metre slabs share a seamless tile sheet.
    rng = random.Random(name)
    im, d = canvas(96, 96, base)
    for y in (0, 48):
        for x in (0, 48):
            d.rectangle((x, y, x + 47, y + 47), outline=PALETTE[2])
            d.line((x+1, y+1, x+46, y+1), fill=PALETTE[4])
            d.line((x+1, y+1, x+1, y+45), fill=PALETTE[4])
            if kind in ("server", "security"):
                for u in (4, 43):
                    for v in (4, 43):
                        d.line((x+u,y+v,x+u+1,y+v),fill=PALETTE[5])
                if kind == "server":
                    for u in range(9,41,4):
                        for v in range(10,38,4):
                            d.line((x+u,y+v,x+u+1,y+v),fill=PALETTE[2])
                elif (x+y)%96 == 48:
                    for v in range(12,36,4):
                        d.line((x+12,y+v,x+34,y+v-6),fill=PALETTE[2])
            for _ in range(23):
                a,b = rng.randrange(3,44),rng.randrange(3,44)
                d.point((x+a,y+b),fill=PALETTE[rng.choice([2,4])])
            if kind in ("dock","storage") and x == y:
                d.line([(x+3,y+37),(x+11,y+32),(x+14,y+32),(x+17,y+29)],fill=PALETTE[2])
    save(im, name)


def wall_front():
    im,d=canvas(384,97,3)
    d.rectangle((0,0,383,8),fill=PALETTE[2]); d.line((0,1,383,1),fill=PALETTE[5])
    for x in range(0,384,8):
        d.rectangle((x,10,x+2,72),fill=PALETTE[4]);d.line((x+3,10,x+3,72),fill=PALETTE[5])
    d.rectangle((0,38,383,46),fill=PALETTE[9]);d.line((0,38,383,38),fill=PALETTE[11])
    for x in range(3,384,16): d.point((x,42),fill=PALETTE[6])
    for y in (17,19,72,93,96): d.line((0,y,383,y),fill=PALETTE[5 if y in (17,72) else 1])
    for x in range(12,384,72): d.rectangle((x,16,x+2,21),fill=PALETTE[2])
    # Recessed roller shutter, kick plates, a separate service door and caged sodium lamp.
    d.rectangle((205,22,317,92),fill=PALETTE[0],outline=PALETTE[5])
    for y in range(28,78,4): d.rectangle((211,y,311,y+2),fill=PALETTE[4])
    for x in (205,313):
        for y in range(23,88,8): d.line((x,y+4,x+4,y), fill=PALETTE[18],width=2)
    d.rectangle((142,33,180,92),fill=PALETTE[2],outline=PALETTE[5]);d.rectangle((147,40,174,60),fill=PALETTE[8])
    d.line((172,70,176,70), fill=PALETTE[6]);d.rectangle((14,25,54,31),fill=PALETTE[1])
    d.rectangle((18,26,51,28),fill=PALETTE[19])
    paste_centered(im,painted_number("04"),(339,54),PALETTE[6])
    save(im,"wall_front")


def wall_top():
    top,d=canvas(48,48,2)
    d.rectangle((0,0,47,47),outline=PALETTE[3]);d.line((1,1,46,1),fill=PALETTE[5])
    for x in (4,43):
        for y in (4,43): d.point((x,y), fill=PALETTE[5])
    save(top,"wall_top")


def decals():
    im,d=canvas(24,24,2)
    for x in range(-24,48,12): d.polygon([(x,0),(x+5,0),(x-19,24),(x-24,24)],fill=PALETTE[18])
    save(im,"floor_hazard")
    im,d=canvas(38,58);d.polygon([(19,4),(31,19),(23,19),(23,45),(14,45),(14,19),(6,19)],fill=PALETTE[6]);save(im,"floor_arrow")
    im,d=canvas(103,240)
    d.rectangle((2,2,100,237),outline=PALETTE[23],width=2);save(im,"parking_outline")
    im,d=canvas(86,336)
    for y in range(3,331,8):
        x=int(15+10*math.sin(y/74))
        for dx in (0,47):
            d.line((x+dx,y+5,x+dx+6,y),fill=PALETTE[2],width=2)
    save(im,"tire_marks")
    im,d=canvas(96,96);rng=random.Random(632)
    for _ in range(23):
        x,y=rng.randrange(15,66),rng.randrange(33,58);d.ellipse((x,y,x+rng.randrange(5,23),y+rng.randrange(4,11)),fill=PALETTE[2])
    d.ellipse((32,45,66,52),fill=PALETTE[1]);save(im,"spill")
    im,d=canvas(288,288,3)
    for x in range(0,288,24):
        for y in range(0,288,24):
            d.line((x+4,y+7,x+12,y+3),fill=PALETTE[4]);d.line((x+14,y+17,x+20,y+20),fill=PALETTE[2])
    d.rectangle((3,3,284,284),outline=PALETTE[18],width=2);save(im,"service_pad")
    im,d=canvas(48,48);d.line((22,10,25,10),fill=PALETTE[23],width=2);save(im,"lane_dash")
    im,d=canvas(96,48);d.line([(5,30),(18,24),(29,24),(36,19),(43,20),(54,14),(63,13)],fill=PALETTE[2]);save(im,"crack")


def signs():
    im,_=canvas(116,38)
    paste_centered(im,painted_number("01"),(58,19),PALETTE[6])
    save(im,"floor_label")
    glyphs = english_stencils()
    # The regular UI face is index 1 in Windows' Microsoft YaHei collection.
    font_file = os.getenv("NIGHTSHIFT_YAHEI_TTC", str(Path(os.getenv("WINDIR", "C:/Windows")) / "Fonts/msyh.ttc"))
    chinese = ImageFont.truetype(font_file, 12, index=1)
    for name in ("storage","server","loading","security","exit"):
        labels=re.search(r'\["zone\.'+name+r'"\]\s*=\s*new\[\]\s*\{\s*"([^"]+)",\s*"([^"]+)"',LOCALIZATION)
        if not labels: raise ValueError("Missing Loc key zone."+name)
        for lang,label in zip(("en","zh"),labels.groups()):
            im,d=canvas(120 if name!="exit" else 38,24)
            if name=="exit": d.rectangle((0,0,37,23),fill=PALETTE[30],outline=PALETTE[1])
            color = PALETTE[31 if name=="exit" else 6]
            if lang == "en":
                paste_centered(im,stencil_label(label,glyphs),(im.width//2,12),color)
            else:
                d.text((im.width//2,12),label,font=chinese,anchor="mm",fill=color)
            save(im,"label_"+name+"_"+lang)


def world_details():
    for name, width, height in (("shadow",36,12),("shadow_big",60,18)):
        im,d=canvas(width,height)
        d.ellipse((0,0,width-1,height-1),fill=PALETTE[0])
        save(im,name)
    for name, size, col in (("contact_shadow",6,0),("pixel",3,7)):
        im,_=canvas(size,size,col)
        save(im,name)
    im,d=canvas(9,9)
    d.line([(2,1),(6,4),(2,7)],fill=PALETTE[18],width=2)
    save(im,"aim")
    im,d=canvas(24,24)
    d.ellipse((1,1,22,22),outline=PALETTE[7],width=2)
    save(im,"marker")


def cookie():
    im,d=canvas(192,192)
    matrix=((0,8,2,10),(12,4,14,6),(3,11,1,9),(15,7,13,5))
    ramps=(0,1,2,3,4,5,6,7,20)
    for y in range(192):
        for x in range(192):
            v=(1-math.hypot(x-95.5,y-95.5)/96)*8
            if v<=0: continue
            n=min(8,max(0,int(v+(matrix[y%4][x%4]/16)*0.72)))
            d.point((x,y),fill=PALETTE[ramps[n]])
    save(im,"pool_cookie")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--signs-only", action="store_true", help="Regenerate the 12 textures containing lettering")
    args = parser.parse_args()
    if not args.signs_only:
        for zone,base in (("storage",3),("server",9),("dock",4),("security",3)):
            floor(zone+"_floor",base,zone)
        floor("floor",3,"storage")
        world_details()
        wall_top()
        cookie()
        decals()
    wall_front()
    signs()

