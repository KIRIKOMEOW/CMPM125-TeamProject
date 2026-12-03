"""Generate a four-candidate sheet and export its selected sprite and light mask."""
import argparse
import base64
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from urllib.parse import urlsplit, urlunsplit
from urllib.request import Request, urlopen

from PIL import Image

from process import ASSETS, MANIFEST, RAW, ROOT, process, write_json


def prompt_for(item):
    w, h = item["canvas"]
    text = [MANIFEST["style"].format(W=w, H=h), item["subject"], MANIFEST["sheet"]]
    if item.get("reference_asset"):
        text.append("The last reference is the approved sprite. Preserve its identity and exact proportions.")
    return "\n".join(text)


def references_for(item):
    refs = item["references"].copy()
    if item.get("reference_asset"):
        refs.append(ASSETS[item["reference_asset"]]["output"])
    return refs


def openai_sheet(prompt, refs, out):
    # Use the maintained Codex skill CLI for transport, mask formats and image editing.
    home = Path(os.getenv("CODEX_HOME", Path.home()/".codex"))
    cli = Path(os.getenv("NIGHTSHIFT_IMAGE_CLI", home/"skills/.system/imagegen/scripts/image_gen.py"))
    if not cli.is_file():
        raise SystemExit("Set NIGHTSHIFT_IMAGE_CLI to the bundled imagegen/scripts/image_gen.py")
    model = os.getenv("NIGHTSHIFT_OPENAI_IMAGE_MODEL", "gpt-image-2.6-sunburst")
    prompt += "\nUse a uniform pure #FF00FF background throughout every cell and gutter."
    command = [sys.executable, str(cli), "edit", "--model", model, "--quality", "high",
               "--size", "1024x1024", "--output-format", "png", "--no-augment", "--prompt", prompt,
               "--out", str(out)]
    for ref in refs:
        command.extend(["--image", str(ROOT/ref)])
    subprocess.run(command, check=True)
    return prompt, model, {"size":"1024x1024", "quality":"high", "output_format":"png", "layout":[2,2]}


def montage(refs):
    sheet = Image.new("RGB", (1024, 512*((len(refs)+1)//2)), "#17151f")
    for index, ref in enumerate(refs):
        image = Image.open(ROOT/ref).convert("RGBA")
        image.thumbnail((504,504), Image.Resampling.NEAREST)
        x = index%2*512 + (512-image.width)//2
        y = index//2*512 + (512-image.height)//2
        sheet.paste(image, (x,y), image)
    stream = io.BytesIO()
    sheet.save(stream, format="PNG")
    return "data:image/png;base64," + base64.b64encode(stream.getvalue()).decode("ascii")


def local_sheet(prompt, refs, out):
    endpoint = os.environ["NIGHTSHIFT_IMAGE_ENDPOINT"]
    url = urlsplit(endpoint)
    # For a service root, discover the actual POST route from its own OpenAPI document.
    if not url.path.strip("/") or url.path.endswith("openapi.json"):
        spec_url = endpoint if url.path.endswith("openapi.json") else endpoint.rstrip("/") + "/openapi.json"
        with urlopen(spec_url, timeout=15) as response:
            spec = json.load(response)
        routes = [p for p,methods in spec["paths"].items()
                  if "post" in methods and any(key in p for key in ("image_generation","images/generations"))]
        if len(routes) != 1:
            raise ValueError("Set NIGHTSHIFT_IMAGE_ENDPOINT to the exact documented image-generation POST URL")
        endpoint = urlunsplit((url.scheme, url.netloc, routes[0], "", ""))
    model = os.getenv("NIGHTSHIFT_LOCAL_IMAGE_MODEL", "image-01")
    prompt += "\nUse pure #FF00FF as the flat background throughout every cell and gutter."
    payload = {"model":model, "prompt":prompt, "aspect_ratio":"1:1", "response_format":"base64",
               "n":1, "subject_reference":[{"type":"character", "image_file":montage(refs)}]}
    headers = {"Content-Type":"application/json"}
    api_key = os.getenv("NIGHTSHIFT_LOCAL_IMAGE_KEY")
    if api_key:
        headers["Authorization"] = "Bearer " + api_key
    request = Request(endpoint, data=json.dumps(payload).encode(), headers=headers)
    with urlopen(request, timeout=600) as response:
        result = json.load(response)
    data = result["data"]
    encoded = data["image_base64"][0] if isinstance(data, dict) else data[0]["b64_json"]
    out.write_bytes(base64.b64decode(encoded.split(",")[-1], validate=True))
    return prompt, model, {"aspect_ratio":"1:1", "response_format":"base64", "layout":[2,2]}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ids", nargs="*", help="Asset IDs, in generation order. Defaults to all.")
    parser.add_argument("--provider", choices=("session","openai","local","auto"), default="auto")
    parser.add_argument("--sheet", type=Path, help="ImageGen sheet returned for a single session job")
    parser.add_argument("--candidate", type=int, choices=range(1,5), help="Selection override")
    args = parser.parse_args()
    ids = args.ids or list(ASSETS)
    if args.sheet and (len(ids) != 1 or args.provider != "session"):
        parser.error("--sheet requires --provider session and exactly one asset ID")
    provider = args.provider
    if provider == "auto":
        provider = "openai" if os.getenv("OPENAI_API_KEY") else "local" if os.getenv("NIGHTSHIFT_IMAGE_ENDPOINT") else "session"

    for name in ids:
        if name not in ASSETS:
            parser.error(f"Unknown asset {name}")
        item = ASSETS[name]
        refs = references_for(item)
        prompt = prompt_for(item)
        if provider == "session" and not args.sheet:
            print(json.dumps({"id":name, "tool":"image_gen.imagegen",
                              "arguments":{"prompt":prompt, "transparent_background":True,
                                           "referenced_image_paths":[str(ROOT/ref) for ref in refs]}},
                             ensure_ascii=False))
            continue
        directory = RAW/name
        directory.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=directory) as staging:
            sheet = Path(staging)/"sheet.png"
            if provider == "session":
                shutil.copyfile(args.sheet, sheet)
                model = "session image generation (provider version undisclosed)"
                parameters = {"transparent_background":True, "layout":[2,2]}
            elif provider == "openai":
                prompt, model, parameters = openai_sheet(prompt, refs, sheet)
            else:
                prompt, model, parameters = local_sheet(prompt, refs, sheet)
            with Image.open(sheet) as check:
                check.verify()
            sheet.replace(directory/"sheet.png")
            write_json(directory/"sheet.json", dict(prompt=prompt, model=model, parameters=parameters,
                                                   references=refs, seed=None))
        process(item, args.candidate or item.get("selected", 1))
        print(name, item["output"])


if __name__ == "__main__":
    main()

