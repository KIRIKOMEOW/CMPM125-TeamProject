"""Print the three saved session ImageGen prompts and rebuild their reference images."""

import json
from pathlib import Path

from PIL import Image
from frames import ROOT, ASSETS


def main():
    destination = ROOT / "ArtSource/raw/round2"
    destination.mkdir(parents=True, exist_ok=True)
    original = ROOT / ASSETS["kestrel_idle"]["output"]
    image = Image.open(original).convert("RGBA")
    large = image.resize((image.width * 10, image.height * 10), Image.Resampling.NEAREST)
    large.save(destination / "idle10x.png")
    strip = Image.new("RGB", (large.width * 4, large.height), "#ff00ff")
    for slot in range(4):
        strip.paste(large, (large.width * slot, 0), large)
    strip.save(destination / "reference-strip.png")
    prompts = json.loads(Path(__file__).with_name("trial_prompts.json").read_text(encoding="utf-8"))
    for record in prompts:
        path = original if record["trial"] == 1 else destination / record["reference"]
        print(f"Trial {record['trial']} | {path}\n{record['prompt']}\n")


if __name__ == "__main__":
    main()
