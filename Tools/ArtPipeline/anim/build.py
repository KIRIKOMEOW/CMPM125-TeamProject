"""Export every clip and its 6× review GIF without changing a locked source."""

from PIL import Image, ImageDraw, ImageFont
import numpy as np

from frames import ART, PREVIEW, LAYOUT, PALETTE, layers


def sheet(images):
    w, h = images[0].size
    strip = Image.new("RGBA", (w * len(images), h))
    for i, image in enumerate(images):
        strip.paste(image, (w * i, 0))
    return strip


def review_frame(image, glow, emissive_only):
    if emissive_only:
        # Approximate the lit base in the dark so an unlit LED is readable in the GIF.
        arr = np.array(image)
        for color in PALETTE:
            match = np.all(np.asarray(image)[:, :, :3] == color, axis=2) & (arr[:, :, 3] == 255)
            distances = np.sum((PALETTE.astype(float) - color * 0.52) ** 2, axis=1)
            arr[match, :3] = PALETTE[distances.argmin()]
        image = Image.fromarray(arr)
        image.alpha_composite(glow)
    bg = Image.new("RGB", image.size, tuple(int(v) for v in PALETTE[3]))
    bg.paste(image, mask=image.getchannel("A"))
    return bg


def font(size):
    try:
        return ImageFont.truetype("consola.ttf", size)
    except OSError:
        return ImageFont.load_default(size=size)


def build():
    ART.mkdir(parents=True, exist_ok=True)
    PREVIEW.mkdir(parents=True, exist_ok=True)
    rows = []
    for actor, clips in LAYOUT.items():
        for action, (n, fps) in clips.items():
            name = f"{actor}_{action}"
            strips = {}
            frames = []
            for i in range(n):
                images, combined = layers(actor, action, i)
                for suffix, image in images.items():
                    strips.setdefault(suffix, []).append(image)
                frames.append(review_frame(combined, images["_emissive"], action in ("beam", "led")))
            for suffix, images in strips.items():
                sheet(images).save(ART / f"{name}{suffix}.png", optimize=True)
            size = frames[0].size
            enlarged = [im.resize((size[0] * 6, size[1] * 6), Image.Resampling.NEAREST) for im in frames]
            times = [
                round((i + 1) * 1000 / fps / 10) * 10 - round(i * 1000 / fps / 10) * 10 for i in range(n)
            ]
            if action == "glint":
                times[0] = 2000 - sum(times[1:])
            if action == "death":
                times[-1] += 1500
            enlarged[0].save(
                PREVIEW / f"{name}.gif",
                save_all=True,
                append_images=enlarged[1:],
                duration=times,
                loop=0,
                disposal=2,
                optimize=False,
            )
            speed = {"led": "2-4 fps", "glint": "2 s cycle"}.get(action, f"{fps} fps")
            rows.append((name, speed, frames))
    # At native / 2× scale the visual difference between adjacent poses stays legible.
    row_h = 155
    column_w = 750
    board = Image.new("RGB", (column_w * 2, 60 + ((len(rows) + 1) // 2) * row_h), "#17151f")
    d = ImageDraw.Draw(board)
    d.text((18, 14), "NIGHT SHIFT   /   MOTION SHEETS", font=font(26), fill="#ffd97a")
    split = (len(rows) + 1) // 2
    for j, (name, speed, frames) in enumerate(rows):
        x = 18 + (j // split) * column_w
        y = 60 + (j % split) * row_h
        d.text((x, y), f"{name}   /   {speed}", font=font(17), fill="#e6e9ee")
        w, h = frames[0].size
        k = max(1, min(3, 123 // h, (column_w - 45) // ((w + 3) * len(frames))))
        for i, frame in enumerate(frames):
            tile = frame.resize((w * k, h * k), Image.Resampling.NEAREST)
            board.paste(tile, (x + i * (w * k + 4), y + 26))
    board.save(PREVIEW / "overview.png", optimize=True)


if __name__ == "__main__":
    build()
