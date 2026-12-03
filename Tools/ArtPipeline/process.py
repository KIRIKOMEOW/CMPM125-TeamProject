"""Turn isolated source art into aligned 48-PPU PNGs and matching light masks."""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
TOOLS = ROOT / "Tools/ArtPipeline"
RAW = ROOT / "ArtSource/raw"
PROGRESS = ROOT / "Docs/ArtDirection/progress"
MANIFEST = json.loads((TOOLS / "assets.json").read_text(encoding="utf-8"))
ASSETS = {item["id"]: item for item in MANIFEST["assets"]}
PALETTE = np.array([list(bytes.fromhex(line.strip())) for line in
                    (ROOT / "Docs/ArtDirection/NightShift32.hex").read_text().splitlines() if line.strip()], dtype=np.uint8)


def oklab(rgb):
    rgb = np.asarray(rgb, dtype=np.float32) / 255
    linear = np.where(rgb <= 0.04045, rgb / 12.92, ((rgb + 0.055) / 1.055) ** 2.4)
    lms = linear @ np.array([[.4122214708, .5363325363, .0514459929],
                             [.2119034982, .6806995451, .1073969566],
                             [.0883024619, .2817188376, .6299787005]]).T
    return np.cbrt(lms) @ np.array([[.2104542553, .7936177850, -.0040720468],
                                    [1.9779984951, -2.4285922050, .4505937099],
                                    [.0259040371, .7827717662, -.8086757660]]).T


LAB = oklab(PALETTE)


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def split_sheet(sheet, directory):
    directory.mkdir(parents=True, exist_ok=True)
    provenance = json.loads(sheet.with_suffix(".json").read_text(encoding="utf-8"))
    with Image.open(sheet) as original:
        w, h = original.size
        for index in range(4):
            x, y = index % 2, index // 2
            box = (x*w//2, y*h//2, (x+1)*w//2, (y+1)*h//2)
            target = directory / f"candidate-{index+1}.png"
            original.crop(box).save(target)
            write_json(target.with_suffix(".json"), dict(provenance, source_sheet=sheet.name, crop=box))


def axis_period(rgba, axis):
    # Pixel-art magnification concentrates edges on the same grid lines.
    edges = np.abs(np.diff(rgba.astype(np.int16), axis=axis)).max(axis=2)
    weights = (edges > 40).sum(axis=1-axis).astype(float)
    if weights.sum() == 0:
        return 1, 0
    coords = np.arange(1, len(weights) + 1)
    for period in range(min(24, len(weights) // 12), 1, -1):
        scores = np.bincount(coords % period, weights=weights, minlength=period)
        phase = scores.argmax()
        if scores[phase] / scores.sum() > max(.48, 1/period + .33):
            return period, int(phase)
    return 1, 0


def downsample(source, size):
    rgba = np.asarray(source)
    px, start_x = axis_period(rgba, 1)
    py, start_y = axis_period(rgba, 0)
    if px > 1 and py > 1 and abs(px-py) <= 1:
        sample = rgba[(start_y+py//2) % py::py, (start_x+px//2) % px::px]
        return Image.fromarray(sample).resize(size, Image.Resampling.NEAREST)
    return source.resize(size, Image.Resampling.BOX)


def neighbors(mask):
    pad = np.pad(mask, 1)
    return [pad[:-2, 1:-1], pad[2:, 1:-1], pad[1:-1, :-2], pad[1:-1, 2:]]


def foreground(image):
    rgba = np.array(image.convert("RGBA"))
    red, green, blue = rgba[:, :, :3].transpose(2, 0, 1)
    magenta = (red > 190) & (green < 85) & (blue > 190)
    rgba[magenta | (rgba[:, :, 3] < 64)] = 0
    source = Image.fromarray(rgba)
    box = source.getchannel("A").getbbox()
    if not box:
        raise ValueError("Candidate contains no visible subject")
    return source.crop(box)


def convert(source, item):
    source = foreground(source)
    w, h = item["canvas"]
    max_w, max_h = w-2, h-2
    if item["id"] in ("kestrel_idle", "kestrel_hover", "rusher", "guardbot"):
        max_h = 41
    scale = min(max_w/source.width, max_h/source.height)
    size = (max(1,round(source.width*scale)), max(1,round(source.height*scale)))
    if item["id"] in ("loading_platform", "security_barrier", "cable_run"):
        size = (max_w, max_h)
    pixels = np.asarray(downsample(source, size))
    mask = pixels[:, :, 3] >= 128
    mask &= np.logical_or.reduce(neighbors(mask))
    if not mask.any():
        raise ValueError("Subject disappeared at the target size")
    # Map only the downsampled canvas, so memory use is independent of raw resolution.
    distances = np.sum((oklab(pixels[:, :, :3])[:, :, None, :] - LAB) ** 2, axis=-1)
    rgb = PALETTE[np.argmin(distances, axis=2)]
    base = np.zeros((h, w, 4), dtype=np.uint8)
    left = (w - size[0]) // 2
    if item["pivot"][1] == 0:
        feet_y = np.where(mask)[0].max()
        feet_x = np.where(mask[max(0, feet_y-1):feet_y+1])[1]
        left = int(np.clip(round(w/2 - np.median(feet_x)), 1, w-size[0]-1))
        top = h-size[1]-1
    else:
        top = (h-size[1])//2
    region = base[top:top+size[1], left:left+size[0]]
    region[mask, :3] = rgb[mask]
    region[mask, 3] = 255
    finish_details(base, item["id"])
    solid = base[:, :, 3] > 0
    outline = np.logical_or.reduce(neighbors(solid)) & ~solid
    base[outline] = [*PALETTE[0], 255]
    return Image.fromarray(base)


def finish_details(base, asset_id):
    # Small signal features can average away before palette quantization.
    rgb = base[:, :, :3]
    solid = base[:, :, 3] > 0
    interior = solid & np.logical_and.reduce(neighbors(solid))
    if asset_id.startswith("kestrel_"):
        y, x = np.where(interior & (rgb.max(axis=2) >= 100))
        lens = x == x.max()
        row = int(y[lens][len(y[lens])//2])
        rgb[row, x.max()] = PALETTE[20]
        if interior[row+1, x.max()]:
            rgb[row+1, x.max()] = PALETTE[20]
    elif asset_id == "rusher":
        # One surviving warm sample reads as a spark. Restore a narrow two-lens visor.
        eye = rgb[17:22, 22:36].astype(int)
        contrast = eye[:, :, 0] - eye[:, :, 1]
        dy, dx = np.unravel_index(contrast.argmax(), contrast.shape)
        row, column = dy+17, dx+22
        for x, color in ((column-1,28), (column,29), (column+2,28), (column+3,28)):
            if interior[row,x]:
                rgb[row,x] = PALETTE[color]
    elif asset_id == "medkit":
        green = interior & np.all(rgb == PALETTE[30], axis=2)
        rgb[green] = PALETTE[31]
    elif asset_id == "feather_planted":
        # Keep the generated vane; replace the model's concrete foot with a steel point.
        warm = solid & (rgb[:, :, 0].astype(int) > rgb[:, :, 2].astype(int)+32)
        last = np.where(warm)[0].max()
        axis = int(np.median(np.where(warm[max(0,last-2):last+1])[1]))
        base[last+1:] = 0
        for row in range(last+1, base.shape[0]-1):
            base[row, axis] = [*PALETTE[6], 255]
            if row < base.shape[0]-3:
                base[row, axis+1] = [*PALETTE[5], 255]
        base[-3, axis] = [*PALETTE[7], 255]


def emissive(base, item):
    if item["emissive"] == ["*"]:
        return base.copy()
    data = np.array(base)
    lit = np.zeros(data.shape[:2], bool)
    for color in item["emissive"]:
        lit |= np.all(data[:, :, :3] == list(bytes.fromhex(color)), axis=2)
    if item.get("emission_boxes"):
        region = np.zeros_like(lit)
        for x0, y0, x1, y1 in item["emission_boxes"]:
            region[y0:y1, x0:x1] = True
        lit &= region
    if item["id"].startswith("overseer_"):
        # Amber hazard tape shares the lamp colors. Only the shoulder optics emit amber.
        red = np.logical_or.reduce([np.all(data[:, :, :3] == PALETTE[i], axis=2) for i in (28,29)])
        warm_lamps = np.zeros_like(lit)
        warm_lamps[16:49] = True
        lit &= red | warm_lamps
    data[~lit] = 0
    return Image.fromarray(data)


def audition(item, images, choice):
    name = item["id"]
    scale = 6
    w, h = item["canvas"]
    panel = Image.new("RGB", (2*(w*scale+16), 2*(h*scale+34)), "#17151f")
    draw = ImageDraw.Draw(panel)
    for index, img in enumerate(images):
        x, y = 8 + index%2*(w*scale+16), 8 + index//2*(h*scale+34)
        big = img.resize((w*scale, h*scale), Image.Resampling.NEAREST)
        panel.paste(big, (x,y), big)
        draw.text((x,y+h*scale+2), f"{index+1}" + ("   SELECTED" if choice == index+1 else ""),
                  fill="#ffd97a" if choice == index+1 else "#a0a8b8")
    if name.startswith(("kestrel_", "feather_")):
        reference = Image.open(ROOT/"Docs/ArtDirection/resolution_48px.png").convert("RGB")
        comparison = Image.new("RGB", (panel.width+reference.width, max(panel.height,reference.height)), "#17151f")
        comparison.paste(reference,(0,0))
        comparison.paste(panel,(reference.width,0))
        panel = comparison
    folder = PROGRESS/"candidates"
    folder.mkdir(parents=True, exist_ok=True)
    panel.save(folder/f"{name}.png", optimize=True)


def process(item, choice=1):
    directory = RAW/item["id"]
    if (directory/"sheet.png").is_file():
        split_sheet(directory/"sheet.png", directory)
    sources = sorted(directory.glob("candidate-*.png"))
    if len(sources) != 4:
        raise ValueError(f"{item['id']} requires four candidates (found {len(sources)})")
    images = [convert(Image.open(path), item) for path in sources]
    base = images[choice-1]
    target = ROOT/item["output"]
    target.parent.mkdir(parents=True, exist_ok=True)
    base.save(target)
    if item["emissive"]:
        emissive(base, item).save(target.with_name(target.stem+"_emissive.png"))
    audition(item, images, choice)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ids", nargs="*", help="Defaults to all manifest entries")
    parser.add_argument("--candidate", type=int, choices=range(1,5), help="Override the approved candidate")
    args = parser.parse_args()
    for asset_id in args.ids or ASSETS:
        item = ASSETS[asset_id]
        process(item, args.candidate or item.get("selected", 1))
        print(asset_id)

