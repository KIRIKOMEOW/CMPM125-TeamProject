"""Validate every shipping sprite and detect missing manifest outputs."""
import argparse
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

from process import ASSETS, PALETTE, ROOT, TOOLS, emissive, neighbors

SPRITES = ROOT/"Assets/Art/Sprites48"
PALETTE_CODES = {int.from_bytes(bytes(rgb), "big") for rgb in PALETTE}


def specifications():
    specs = {}
    for item in ASSETS.values():
        base_path = ROOT/item["output"]
        specs[base_path] = item
        if item["emissive"]:
            specs[base_path.with_name(base_path.stem+"_emissive.png")] = item
    for folder in ("Environment", "HUD"):
        manifest = TOOLS/(folder.lower()+".json")
        if manifest.exists():
            for name, canvas in json.loads(manifest.read_text(encoding="utf-8")).items():
                specs[SPRITES/folder/(name+".png")] = {"canvas": canvas}
    return specs


def validate(path, specs):
    errors = []
    item = specs.get(path, {})
    if not path.is_file():
        return ["missing file"]
    with Image.open(path) as image:
        if "canvas" in item and tuple(item["canvas"]) != image.size:
            errors.append(f"requires {item['canvas']}, found {image.size}")
        rgba = np.array(image.convert("RGBA"))
    alpha = rgba[:, :, 3]
    if np.any((alpha != 0) & (alpha != 255)):
        errors.append("partially transparent pixel")
    solid = alpha == 255
    if not solid.any():
        errors.append("empty image")
    rgb = rgba[:, :, :3].astype(np.uint32)
    colors = ((rgb[:, :, 0] << 16) | (rgb[:, :, 1] << 8) | rgb[:, :, 2])[solid]
    unexpected = set(np.unique(colors).tolist()) - PALETTE_CODES
    if unexpected:
        errors.append(f"off-palette color #{min(unexpected):06x}")
    if "id" in item:
        if path.stem.endswith("_emissive"):
            base_path = ROOT/item["output"]
            if base_path.is_file():
                with Image.open(base_path) as base:
                    expected = np.asarray(emissive(base.convert("RGBA"), item))
                if not np.array_equal(expected, rgba):
                    errors.append("light mask disagrees with its base sprite")
        else:
            edge = solid & ~np.logical_and.reduce(neighbors(solid))
            if np.any(rgb[edge] != PALETTE[0]):
                errors.append("silhouette has a non-ink outside edge")
    elif not item:
        errors.append("sprite missing from asset manifest")
    return errors


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ids", nargs="*", help="Optional manifest IDs for checking a production batch")
    args = parser.parse_args()
    specs = specifications()
    if args.ids:
        unknown = set(args.ids)-ASSETS.keys()
        if unknown:
            parser.error("Unknown IDs: "+", ".join(sorted(unknown)))
        paths = [p for p,item in specs.items() if item.get("id") in args.ids]
    else:
        paths = sorted(set(SPRITES.rglob("*.png")) | set(specs))
    issues = [(path, error) for path in paths for error in validate(path, specs)]
    for path, error in issues:
        print(path.relative_to(ROOT), error, file=sys.stderr)
    if issues:
        sys.exit(1)
    print(f"ART_VALIDATE PASS ({len(paths)} PNGs)")

