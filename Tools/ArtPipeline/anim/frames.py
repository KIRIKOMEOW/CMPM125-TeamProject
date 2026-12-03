"""Native-grid animation poses for the approved Night Shift sprites.

Pixels carry both their palette index and the emissive bit through every transform.
All coordinates use the top-left corner of the locked source canvas.
"""

from pathlib import Path
import sys

import numpy as np
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from process import ASSETS, PALETTE, ROOT

ART = ROOT / "Assets/Art/Sprites48/Anim"
PREVIEW = ROOT / "Docs/ArtDirection/progress/anim"
LAYOUT = {
    "kestrel": {
        "idle": (4, 6),
        "run": (6, 12),
        "throw": (3, 18),
        "hurt": (2, 12),
        "death": (6, 10),
        "leap": (2, 12),
        "air": (2, 12),
        "land": (2, 12),
    },
    "rusher": {"run": (6, 12), "pounce": (2, 12), "death": (5, 12)},
    "guardbot": {"move": (4, 8), "scan": (2, 4), "fire": (2, 12), "death": (5, 12)},
    "brute": {"walk": (4, 6), "windup": (2, 10), "charge": (2, 12), "death": (6, 10)},
    **{f"overseer_p{i}": {"walk": (4, 6), "beam": (2, 12)} for i in (1, 2, 3)},
    "coin": {"spin": (4, 10)},
    "feather_planted": {"glint": (3, 12)},
    "server_rack": {"led": (3, 3)},
}
FALL_ANGLES = {"kestrel": (0, 12, 32, 59, 83, 90), "rusher": (0, 18, 48, 77, 90)}


def source_id(actor, action):
    if actor == "kestrel":
        return "kestrel_hover" if action == "air" else "kestrel_idle"
    return actor


def source(actor, action):
    path = ROOT / ASSETS[source_id(actor, action)]["output"]
    base = np.asarray(Image.open(path).convert("RGBA"))
    glow = np.asarray(Image.open(path.with_stem(path.stem + "_emissive")).convert("RGBA"))
    packed = np.zeros(base.shape[:2], np.uint8)
    for i, color in enumerate(PALETTE, 1):
        packed[(base[:, :, 3] == 255) & np.all(base[:, :, :3] == color, axis=2)] = i
    packed[glow[:, :, 3] == 255] += 64
    return packed


def rgba(layer, emissive=False):
    index = layer % 64
    image = np.zeros((*layer.shape, 4), dtype=np.uint8)
    visible = (layer >= 64) if emissive else (index > 0)
    image[visible, :3] = PALETTE[index[visible] - 1]
    image[visible, 3] = 255
    return Image.fromarray(image)


def overlay(dst, src, dx=0, dy=0):
    h, w = dst.shape
    ys, xs = np.nonzero(src)
    ty, tx = ys + dy, xs + dx
    valid = (tx >= 0) & (tx < w) & (ty >= 0) & (ty < h)
    dst[ty[valid], tx[valid]] = src[ys[valid], xs[valid]]


def band(a, mask):
    return np.where(mask, a, 0).astype(np.uint8)


def shift_limb(a, mask, dx, dy):
    r = band(a, ~mask)
    overlay(r, band(a, mask), dx, dy)
    return r


def flow_upper(a, bob=0, sway=0, aim=0, lean=0, hover=False):
    # Inverse nearest-neighbour warp moves whole pixel clusters. Motion tapers at the roots.
    y, x = np.indices(a.shape)
    waist = 34 if not hover else 36
    shoulder = np.clip((x - 25) / 9, 0, 1) * ((y >= 21) & (y <= 31))
    loose = np.clip((18 - x) / 8, 0, 1) * ((y >= 12) & (y <= 30))
    sy = np.rint(y - bob * np.clip((43 - y) / 9, 0, 1) - sway * loose - aim * shoulder).astype(int)
    sx = np.rint(x - lean * np.clip((waist - y) / 12, 0, 1)).astype(int)
    valid = (sy >= 0) & (sy < a.shape[0]) & (sx >= 0) & (sx < a.shape[1])
    out = np.zeros_like(a)
    out[valid] = a[sy[valid], sx[valid]]
    return out


def painted_leg(out, hip, knee, ankle, toe, colors, width):
    im = Image.fromarray(out)
    draw = ImageDraw.Draw(im)
    ink, cloth, light, boot = [c + 1 for c in colors]
    draw.line((hip, knee, ankle), fill=ink, width=width + 2, joint="curve")
    draw.line((hip, knee), fill=cloth, width=width, joint="curve")
    draw.line((hip, (knee[0], knee[1] - 1)), fill=light, width=max(1, width - 2))
    draw.line((knee, ankle), fill=boot, width=width)
    draw.line((ankle, toe), fill=ink, width=width + 1)
    draw.line((ankle, (toe[0] - 1, toe[1] - 1)), fill=boot, width=max(1, width - 1))
    out[:] = np.asarray(im)


# Each pair gives the far and near knee, ankle, toe. Contact, recoil and passing
# poses trade sides. One boot always meets the source baseline on grounded clips.
KESTREL_STRIDE = (
    (((19, 39), (15, 45), (19, 46)), ((30, 38), (33, 44), (37, 46))),
    (((19, 38), (13, 41), (16, 43)), ((28, 40), (28, 46), (32, 46))),
    (((23, 36), (17, 38), (19, 40)), ((24, 40), (22, 46), (26, 46))),
    (((29, 37), (32, 43), (36, 45)), ((20, 40), (15, 46), (19, 46))),
    (((27, 40), (27, 46), (30, 46)), ((19, 38), (12, 42), (16, 43))),
    (((23, 40), (22, 46), (25, 46)), ((29, 36), (23, 39), (26, 40))),
)
RUSHER_STRIDE = (
    None,
    (((9, 37), (3, 41), (2, 42)), ((22, 39), (24, 45), (28, 46))),
    (((15, 35), (10, 37), (7, 38)), ((18, 40), (16, 45), (20, 46))),
    (((22, 36), (26, 41), (30, 42)), ((12, 40), (7, 46), (11, 46))),
    (((20, 40), (21, 46), (24, 46)), ((9, 37), (3, 41), (2, 40))),
    (((12, 40), (8, 45), (12, 46)), ((23, 36), (25, 39), (28, 40))),
)


def stride(a, index, runner):
    rusher = runner == "rusher"
    if rusher and index == 0:
        return a.copy()
    y, x = np.indices(a.shape)
    out = np.zeros_like(a)
    parts = (RUSHER_STRIDE if rusher else KESTREL_STRIDE)[index]
    hips = ((15, 33), (17, 33)) if rusher else ((22, 33), (26, 33))
    for n, (knee, ankle, toe) in enumerate(parts):
        palette = (0, 2, 3 if n else 2, 1) if rusher else (0, 8, 9 if n else 3, 2 if n else 1)
        painted_leg(out, hips[n], knee, ankle, toe, palette, 5 if rusher else 4)
    pose = (0, -1, -1, 0, -1, 0)[index]
    if rusher:
        body = band(a, y <= 33)
        arm = (x >= 24) & (y >= 23)
        body = shift_limb(body, arm, (-1, 0, 1, 2, 0, -1)[index], (0, 1, 0, -1, 0, 1)[index])
        overlay(out, body, 0, pose)
    else:
        body = band(a, (y <= 33) | ((x < 21) & (y < 39)))
        overlay(out, flow_upper(body, pose, (1, -1, -2, -1, 1, 2)[index], (0, -1, -2, 0, 1, 1)[index]))
    return out


def fallen(a, angle):
    if not angle:
        return a.copy()
    im = Image.fromarray(a).rotate(angle, resample=Image.Resampling.NEAREST, expand=True)
    sprite = im.crop(im.getbbox())
    h, w = a.shape
    # A falling figure remains on the same floor, centered about its original stance.
    out = Image.new("L", (w, h))
    out.paste(sprite, ((w - sprite.width) // 2, h - sprite.height))
    return np.asarray(out).copy()


def kestrel(a, action, i):
    if action == "run":
        return stride(a, i, "kestrel")
    if action == "death":
        return fallen(a, FALL_ANGLES["kestrel"][i])
    if action == "idle":
        return flow_upper(a, (0, -1, -1, 0)[i], (0, -1, 1, 1)[i])
    if action == "throw":
        # Wind back the forearm, release at full extension, follow through.
        y, x = np.indices(a.shape)
        body = flow_upper(a, (1, 0, 1)[i], (1, -2, -1)[i], (0, 0, 1)[i], (-1, 1, 0)[i])
        arm = (x >= 28) & (y >= 22) & (y <= 30)
        dx, dy = (-4, 4, 1)[i], (-2, -1, 1)[i]
        shoulder = Image.fromarray(band(body, ~arm))
        draw = ImageDraw.Draw(shoulder)
        joint = (29 + dx, 26 + dy)
        draw.line(((25, 26), joint), fill=1, width=6)
        draw.line(((25, 26), joint), fill=10, width=4)
        draw.line(((25, 25), (joint[0], joint[1] - 1)), fill=11, width=1)
        result = np.asarray(shoulder).copy()
        overlay(result, band(body, arm), dx, dy)
        # The free hand casts across the torch arm. Use the original cuff, glove
        # and skin ramp to carry the gesture even when the blade has left the hand.
        hand = Image.fromarray(result)
        draw = ImageDraw.Draw(hand)
        elbow, wrist = (((18, 27), (20, 22)), ((29, 25), (38, 22)), ((28, 30), (33, 29)))[i]
        draw.line(((23, 26), elbow, wrist), fill=1, width=5, joint="curve")
        draw.line(((23, 26), elbow, wrist), fill=10, width=3, joint="curve")
        draw.line(((23, 25), elbow), fill=11, width=1)
        px, py = wrist
        draw.line(((px - 1, py), (px + 1, py - 1)), fill=24, width=2)
        draw.point((px + 1, py - 1), fill=25)
        return np.asarray(hand).copy()
    if action == "hurt":
        return flow_upper(a, (2, 0)[i], (-2, 1)[i], (-2, 1)[i], (-2, 0)[i])
    if action == "air":
        return flow_upper(a, (0, -1)[i], (0, -2)[i], (0, 1)[i], hover=True)
    # Both transitional strips use the standing canvas; the runtime provides world-space loft.
    return flow_upper(
        a,
        (2, -2)[i] if action == "leap" else (2, 0)[i],
        (2, -2)[i] if action == "leap" else (-1, 0)[i],
        (1, -2)[i] if action == "leap" else (1, 0)[i],
    )


def rusher(a, action, i):
    if action == "run":
        return stride(a, i, "rusher")
    if action == "death":
        return fallen(a, FALL_ANGLES["rusher"][i])
    y, x = np.indices(a.shape)
    body = band(a, y < 34)
    # The hood and visor travel as a unit while the leading fist reaches forward.
    body = shift_limb(body, (x >= 26) & (y >= 24), 2 + i * 2, -1)
    result = band(a, y >= 32)
    overlay(result, body, 1 + i, 2 - i)
    return result


def guardbot(a, action, i):
    y, x = np.indices(a.shape)
    out = a.copy()
    if action == "move":
        # The original belt repeats every six pixels along the undisturbed endcaps.
        track = out[41:45, 15:34].copy()
        if i:
            out[41:45, 15:34] = a[41:45, 15 + (np.arange(track.shape[1]) + [0, 1, 3, 5][i]) % 6]
        return out
    if action == "scan":
        lens = (x >= 25) & (x <= 33) & (y >= 19) & (y <= 22)
        out[lens & (out > 0)] = 2
        col = (26, 31)[i]
        out[20:22, col : col + 2] = 64 + 29
        out[20, col + 1] = 64 + 30
        return out
    if action == "fire":
        gun = (x >= 37) & (y >= 26) & (y <= 35)
        out = shift_limb(out, gun, -4 if i == 0 else -1, 0)
        if i == 0:
            for px, py, c in [
                (44, 29, 18),
                (45, 30, 20),
                (46, 30, 19),
                (47, 30, 17),
                (45, 31, 18),
                (44, 32, 17),
            ]:
                out[py, px] = 65 + c
        return out
    if not i:
        return out
    # The tread remains on its mounting line. The dome detaches and drops in front of it.
    out = band(a, y >= 38)
    shell = band(a, (y >= 23) & (y < 38))
    overlay(out, shell, -min(i, 2), [0, 0, 2, 4, 6][i])
    dome = band(a, y < 24)
    if i >= 3:
        dome[dome >= 64] = 27
    overlay(out, dome, [0, -1, -2, -2, -2][i], [0, 1, 4, 8, 12][i])
    if i in (1, 2):
        for px, py in [(35, 16), (37, 14), (33, 12)] if i == 1 else [(37, 13), (39, 10), (34, 9)]:
            out[py, px] = 65 + 18
    return out


def brute(a, action, i):
    if action == "walk" and i == 0:
        return a.copy()
    y, x = np.indices(a.shape)
    # Keep the articulated knees separate from the hanging gauntlets at the same height.
    left = (x >= 15) & (x < 36) & (y >= 54)
    right = (x >= 36) & (x < 58) & (y >= 54)
    body = band(a, ~(left | right))
    if action == "death":
        if i == 0:
            return a.copy()
        out = band(a, left | right)
        # Fold both knees down while the upper armour retains its original proportions.
        rise = (0, 2, 5, 9, 14, 19)[i]
        for leg, mult in ((band(a, left), -1), (band(a, right), 1)):
            limb = Image.fromarray(leg[54:, :]).resize(
                (72, max(5, 18 - rise // 2)), Image.Resampling.NEAREST
            )
            small = np.zeros_like(a)
            small[72 - limb.height :] = np.asarray(limb)
            out[(left | right) & (np.sign(x - 35.5) == mult)] = 0
            overlay(out, small, mult * min(4, i))
        upper = Image.fromarray(body)
        # Compact the torso below the neck; keep the entire helmet and its signal unchanged.
        out2 = np.zeros_like(a)
        lower = upper.crop((0, 26, 72, 61)).resize((72, 35 - rise // 2), Image.Resampling.NEAREST)
        upper_body = np.zeros_like(a)
        upper_body[:26] = body[:26]
        upper_body[26 : 26 + lower.height] = np.asarray(lower)
        overlay(out2, out)
        overlay(out2, upper_body, -min(1, i), rise)
        return out2
    dx1, dx2, dy1, dy2, bob, lean = {
        "walk": [(0, 0, 0, 0, 0, 0), (-2, 2, -2, 0, 1, 0), (1, -1, 0, 0, 0, 0), (2, -2, 0, -2, 1, 0)],
        "windup": [(-1, 1, 0, 0, 1, -1), (-2, 2, 0, 0, 2, -1)],
        "charge": [(-3, 3, -2, 0, 1, 2), (3, -3, 0, -2, 2, 1)],
    }[action][i]
    out = np.zeros_like(a)
    overlay(out, band(a, left), dx1, dy1)
    overlay(out, band(a, right), dx2, dy2)
    if action in ("windup", "charge"):
        # Lift the forearms toward the visor in windup; drive the leading fist
        # forward in charge. The shoulder plates stay fixed to the torso.
        left_arm = (x < 18) & (y >= 28) & (y <= 60)
        right_arm = (x >= 55) & (y >= 28) & (y <= 60)
        folded = band(body, ~(left_arm | right_arm))
        for mask, direction in ((left_arm, 1), (right_arm, -1)):
            reach = (2 + i) if action == "windup" else (1 if direction == 1 else 3)
            lift = (-3 - i * 2) if action == "windup" else (-2 - i if direction == 1 else -5 + i)
            overlay(folded, band(body, mask), direction * reach, lift)
        body = folded
    overlay(out, body, lean, bob)
    return out


def overseer(a, i):
    # All phases use the same lower hull socket line, adjusted by its offset from the floor.
    y, x = np.indices(a.shape)
    # Outside this tapered contour lie the two lateral arm cannons, attached to the hull.
    low = y >= 77
    inner = (x >= np.maximum(7, 24 - (y - 77))) & (x < np.minimum(114, 98 + (y - 77)))
    legs = low & inner
    torso = band(a, ~legs)
    out_body = np.zeros_like(a)
    overlay(out_body, torso, 0, (0, 1, 0, 1)[i])
    out_legs = np.zeros_like(a)
    # The original front view hides the back pair in rest pose. Duplicate its stamped
    # shin profile behind the front pair, with a darker steel ramp for depth.
    for rear in (True, False):
        for side in (0, 1):
            leg = band(a, legs & ((x < 60) if side == 0 else (x >= 60)))
            if rear:
                native = leg.copy()
                for lo in (6, 5, 4, 3):
                    leg[native == lo + 1] = lo
            phase = i if side == 0 else (4 - i) % 4
            dx = ((0, 6, 8, -3) if rear else (0, -4, -2, 4))[phase]
            dy = ((0, -3, -1, 0) if rear else (0, 0, -3, -1))[phase]
            if side and not rear:
                dy = (0, -2, 0, 0)[i]
            # Rearward shins have their own motion; only one pair lifts at a time.
            if side:
                dx = -dx
            for row in range(77, a.shape[0]):
                t = min(1.0, (row - 77) / 15)
                ty = row + round(dy * t)
                if ty < 0 or ty >= a.shape[0]:
                    continue
                shift = round(dx * t)
                src = np.flatnonzero(leg[row])
                valid = (src + shift >= 0) & (src + shift < a.shape[1])
                out_legs[ty, src[valid] + shift] = leg[row, src[valid]]
    return out_body, out_legs


def beam(a, i):
    out = a.copy()
    if i:
        y, x = np.indices(a.shape)
        # Only the large central laser optic changes; hull marker lights stay steady.
        eye = (out >= 64) & (x > 45) & (x < 70) & (y > 37) & (y < 64)
        out[eye] = np.where(out[eye] % 64 == 30, 65 + 20, 65 + 29)
    return out


def prop(a, actor, i):
    out = a.copy()
    if actor == "coin":
        w = (15, 9, 3, 10)[i]
        if i:
            plate = Image.fromarray(a).resize((w, 15), Image.Resampling.NEAREST)
            if i == 3:
                plate = plate.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            out[:] = 0
            out[:, (15 - w) // 2 : (15 - w) // 2 + w] = np.asarray(plate)
            out[7, (15 - w) // 2 + w - 1] = 65 + 19
    elif actor == "feather_planted":
        if i:
            ys, xs = np.where(out >= 64)
            out[ys, xs] -= 64
            yy, xx = ys[0] - i, xs[0]
            out[yy, xx] = 65 + 7
            if i == 1:
                out[yy, xx + 1] = 65 + 6
    elif i:
        ys, xs = np.where(out >= 64)
        dim = (ys // 4 + xs // 3 + i) % 3 == 0
        out[ys[dim], xs[dim]] -= 64
    return out


def layers(actor, action, index):
    a = source(actor, action)
    if actor.startswith("overseer"):
        if action == "walk":
            hull, legs = overseer(a, index)
            whole = legs.copy()
            overlay(whole, hull)
            return {"": rgba(hull), "_legs": rgba(legs), "_emissive": rgba(whole, True)}, rgba(whole)
        state = beam(a, index)
        return {"_emissive": rgba(state, True)}, rgba(state)
    if actor == "server_rack":
        state = prop(a, actor, index)
        glow = rgba(state, True)
        return {"_emissive": glow}, rgba(state)
    if actor in ("kestrel", "rusher", "guardbot", "brute"):
        state = {"kestrel": kestrel, "rusher": rusher, "guardbot": guardbot, "brute": brute}[actor](
            a, action, index
        )
    else:
        state = prop(a, actor, index)
    return {"": rgba(state), "_emissive": rgba(state, True)}, rgba(state)
