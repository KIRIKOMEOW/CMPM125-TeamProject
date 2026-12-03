"""Audit native animation strips, registered emissive layers and Kestrel ImageGen trials."""

import argparse
from hashlib import sha256
import json
from pathlib import Path
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent / "anim"))
from frames import ART, PREVIEW, ROOT, ASSETS, LAYOUT, PALETTE, FALL_ANGLES, source_id
from process import convert

HEAD_LIMIT = 0.25
NOISE_LIMIT = 0.035
PALETTE_SET = {tuple(map(int, c)) for c in PALETTE}


def colors(array):
    return {tuple(c) for c in np.unique(array[array[:, :, 3] != 0, :3], axis=0)}


def head_difference(base, frame, action, angle=0):
    # Use the entire top 40% of the original opaque bounds, including background silhouette.
    h, w = base.shape[:2]
    im = Image.fromarray(base)
    x0, y0, x1, y1 = im.getbbox()
    end = y0 + round((y1 - y0) * 0.4)
    if angle:
        ref = im.rotate(angle, resample=Image.Resampling.NEAREST, expand=True)
        box = ref.getbbox()
        ref = ref.crop(box)
        mask = Image.new("L", (w, h))
        mask.paste(255, (x0, y0, x1, end))
        mask = mask.rotate(angle, resample=Image.Resampling.NEAREST, expand=True).crop(box)
        # Register by the rotated bounding box and floor line, independently of the drawn pixels.
        off = ((w - ref.width) // 2, h - ref.height)
        test = Image.new("RGBA", (w, h))
        test.paste(ref, off)
        region = Image.new("L", (w, h))
        region.paste(mask, off)
        a = np.array(test)
        m = (np.array(region) > 0) & ((a[:, :, 3] != 0) | (frame[:, :, 3] != 0))
        return np.mean(np.any(a[m] != frame[m], axis=1))
    # Out-of-frame samples stay transparent; allow a larger vertical travel for a collapsed torso.
    shifts = range(-2, 3) if action != "death" else range(-3, h // 3 + 2)
    b = base[y0:end]
    lowest = 1.0
    for dy in shifts:
        for dx in range(-2, 3):
            a = np.zeros_like(b)
            j0 = max(0, -dy - y0)
            j1 = min(end - y0, h - y0 - dy)
            k0 = max(0, -dx)
            k1 = min(w, w - dx)
            if j1 <= j0:
                continue
            a[j0:j1, k0:k1] = frame[y0 + dy + j0 : y0 + dy + j1, k0 + dx : k1 + dx]
            visible = (a[:, :, 3] > 0) | (b[:, :, 3] > 0)
            lowest = min(lowest, np.mean(np.any(a[visible] != b[visible], axis=1)))
    return lowest


def speckle(a, b, area=None):
    # A moving limb changes connected clusters. Count the changed pixels in disconnected
    # islands of at most two pixels, normalized by the combined foreground area.
    change = np.any(a != b, axis=2)
    seen = np.zeros(change.shape, bool)
    h, w = change.shape
    noise = 0
    for y, x in zip(*np.where(change)):
        if seen[y, x]:
            continue
        stack = [(y, x)]
        seen[y, x] = True
        count = 0
        while stack:
            yy, xx = stack.pop()
            count += 1
            for rr in range(max(0, yy - 1), min(h, yy + 2)):
                for cc in range(max(0, xx - 1), min(w, xx + 2)):
                    if change[rr, cc] and not seen[rr, cc]:
                        stack.append((rr, cc))
                        seen[rr, cc] = True
        if count <= 2:
            noise += count
    if area is None:
        area = np.count_nonzero((a[:, :, 3] > 0) | (b[:, :, 3] > 0))
    return noise / max(1, area)


def read_source(id, emissive=False):
    p = ROOT / ASSETS[id]["output"]
    if emissive:
        p = p.with_stem(p.stem + "_emissive")
    return Image.open(p).convert("RGBA")


def inspect(actor, action, count):
    id = source_id(actor, action)
    ref = read_source(id)
    base = np.asarray(ref)
    palette = colors(base)
    w, h = ref.size
    root = f"{actor}_{action}"
    paths = ["_emissive"] if action in ("led", "beam") else ["", "_emissive"]
    if actor.startswith("overseer") and action == "walk":
        paths += ["_legs"]
    strip = {}
    errors = []

    def require(condition, message):
        if not condition:
            errors.append(message)

    for suffix in paths:
        target = ART / f"{root}{suffix}.png"
        if not target.is_file():
            return {}, [f"missing {target.name}"]
        s = Image.open(target).convert("RGBA")
        if s.size != (count * w, h):
            return {}, [f"{suffix} has incorrect dimensions {s.size}"]
        strip[suffix] = [s.crop((i * w, 0, (i + 1) * w, h)) for i in range(count)]
        for i, im in enumerate(strip[suffix]):
            pix = np.asarray(im)
            require(np.isin(pix[:, :, 3], (0, 255)).all(), f"{suffix}:{i} partial alpha")
            require(colors(pix) <= PALETTE_SET, f"{suffix}:{i} non-palette color")
            require(len(colors(pix) - palette) <= 2, f"{suffix}:{i} extra colors")
    maximum_head = 0.0
    maximum_noise = 0.0
    maximum_extra = 0
    previous = []
    glows = []
    holds = []
    for i in range(count):
        body = strip.get("", [ref] * count)[i].copy()
        if "_legs" in strip:
            legs = strip["_legs"][i].copy()
            legs.alpha_composite(body)
            body = legs
        em = np.asarray(strip["_emissive"][i])
        pix = np.asarray(body)
        require(np.all((em[:, :, 3] == 0) | (pix[:, :, 3] == 255)), f"{i} floating emission")
        # Independent rack/beam clips replace the glow layer only. Compose before comparing.
        if action in ("led", "beam"):
            body.alpha_composite(strip["_emissive"][i])
        current = np.asarray(body)
        maximum_extra = max(maximum_extra, len(colors(current) - palette))
        require(maximum_extra <= 2, f"{i} combined frame extra colors")
        if actor in ("kestrel", "rusher", "guardbot", "brute") or actor.startswith("overseer"):
            angle = FALL_ANGLES.get(actor, ())[i] if action == "death" and actor in FALL_ANGLES else 0
            diff = head_difference(base, current, action, angle)
            maximum_head = max(maximum_head, diff)
            require(diff < HEAD_LIMIT, f"{i} head {diff:.3f}")
            if action not in ("death", "leap", "air", "land"):
                box = body.getbbox()
                require(box[3] == ref.getbbox()[3], f"{i} sole line {box[3]}")
                require(
                    abs((box[3] - box[1]) - (ref.getbbox()[3] - ref.getbbox()[1])) <= 2,
                    f"{i} silhouette height",
                )
        glows.append(em)
        previous.append(current)
        holds.append(sha256(current.tobytes() + em.tobytes()).digest())
    loop = action in {
        "idle",
        "run",
        "air",
        "pounce",
        "move",
        "scan",
        "walk",
        "windup",
        "charge",
        "beam",
        "spin",
        "glint",
        "led",
    }
    for i in range(0 if loop else 1, count):
        j = (i - 1) % count
        visible = np.count_nonzero((previous[i][:, :, 3] > 0) | (previous[j][:, :, 3] > 0))
        change = max(speckle(previous[j], previous[i], visible), speckle(glows[j], glows[i], visible))
        maximum_noise = max(maximum_noise, change)
        require(change <= NOISE_LIMIT, f"{j}->{i} isolated flicker {change:.3f}")
    require(len(set(holds)) == count, f"{len(set(holds))}/{count} unique displayed poses")
    if (actor, action) in (
        ("kestrel", "idle"),
        ("kestrel", "air"),
        ("rusher", "run"),
        ("guardbot", "move"),
        ("brute", "walk"),
        ("coin", "spin"),
        ("feather_planted", "glint"),
        ("server_rack", "led"),
    ) or actor.startswith("overseer"):
        require(np.array_equal(previous[0], base), "neutral pose must match the locked base")
    gif = Image.open(PREVIEW / f"{root}.gif")
    require(gif.size == (6 * w, 6 * h) and gif.n_frames == count, "incorrect GIF zoom or frame count")
    return {
        "frames": count,
        "max_head_error": round(maximum_head, 4),
        "max_speckle": round(maximum_noise, 4),
        "max_new_colors": maximum_extra,
    }, errors


def trial(index, folder):
    name = f"trial-{index}"
    path = folder / f"{name}.png"
    image = Image.open(path).convert("RGB")
    rgb = np.asarray(image)
    # The third output letterboxed the requested magenta canvas. Remove outside bars.
    magenta = (rgb[:, :, 0] > 190) & (rgb[:, :, 1] < 85) & (rgb[:, :, 2] > 190)
    rows = np.flatnonzero(magenta.mean(axis=1) > 0.12)
    image = image.crop((0, int(rows[0]), image.width, int(rows[-1]) + 1))
    w, h = image.size
    ref = np.asarray(read_source("kestrel_idle"))
    frames = [
        convert(image.crop((i * w // 4, 0, (i + 1) * w // 4, h)), ASSETS["kestrel_idle"])
        for i in range(4)
    ]
    diffs = [float(head_difference(ref, np.asarray(f), "idle")) for f in frames]
    board = Image.new("RGB", (5 * 48, 48), "#353548")
    for i, im in enumerate([Image.fromarray(ref)] + frames):
        board.paste(im, (i * 48, 0), im)
    dst = PREVIEW / "trials"
    dst.mkdir(parents=True, exist_ok=True)
    board.resize((board.width * 5, 240), Image.Resampling.NEAREST).save(dst / f"{name}-comparison.png")
    return {
        "source": path.name,
        "sha256": sha256(path.read_bytes()).hexdigest(),
        "head_error": [round(x, 4) for x in diffs],
        "head_pass": max(diffs) < HEAD_LIMIT,
    }


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument(
        "--trials", type=Path, help="Inspect the three original ImageGen PNGs in this folder"
    )
    args = ap.parse_args()
    if args.trials:
        rows = [trial(i, args.trials) for i in (1, 2, 3)]
        (PREVIEW / "trials/results.json").write_text(json.dumps(rows, indent=2) + "\n")
        for row in rows:
            print(row)
        return
    report = {}
    errors = []
    for actor, clips in LAYOUT.items():
        for action, (count, _) in clips.items():
            key = f"{actor}_{action}"
            row, issues = inspect(actor, action, count)
            report[key] = row
            errors += [f"{key} {msg}" for msg in issues]
    (PREVIEW / "checks.json").write_text(json.dumps(report, indent=2) + "\n")
    if errors:
        raise SystemExit("\n".join(errors))
    print(f"ANIM_CHECK PASS ({len(report)} clips, {sum(v['frames'] for v in report.values())} frames)")


if __name__ == "__main__":
    main()
