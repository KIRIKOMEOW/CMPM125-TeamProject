"""Character and prop sprites for the Night Shift style previews.

Light comes from the upper left. Ramps: highlight -> base -> shadow -> ink outline.
Characters are drawn facing right; enemies are flipped when placed.
"""
from artkit import Spr


# ------------------------------------------------------------------ Kestrel
def kestrel():
    s = Spr(32, 32)
    # scarf tail streaming behind (drawn first, sits behind the body)
    s.hline(9, 13, 14, 'j'); s.hline(10, 11, 14, 'k')
    s.hline(7, 12, 15, 'j'); s.hline(7, 8, 15, 'i')
    s.hline(6, 9, 16, 'i'); s.px(6, 16, 'h')
    s.hline(5, 7, 17, 'h')
    # ponytail
    s.hline(8, 10, 9, '1'); s.px(9, 9, '3')
    s.hline(7, 10, 10, '1'); s.px(8, 10, '2')
    s.hline(8, 9, 11, '1')
    # hair under the cap
    s.rect(10, 8, 14, 12, '1'); s.hline(11, 13, 9, '2')
    # face
    s.rect(14, 9, 20, 12, 'q'); s.hline(14, 20, 9, 'p')
    s.px(21, 11, 'q'); s.px(21, 10, 'q')
    s.vline(14, 10, 12, 'p'); s.vline(15, 10, 11, 'p')
    s.px(19, 10, '0'); s.px(19, 11, '1')
    s.px(20, 12, 'p')
    s.hline(15, 19, 13, 'q'); s.px(15, 13, 'p')
    # cap dome
    for y, (x0, x1) in {3: (12, 17), 4: (11, 19), 5: (10, 20), 6: (10, 20), 7: (10, 21)}.items():
        s.hline(x0, x1, y, 'c')
    s.hline(13, 16, 3, 'd'); s.hline(12, 16, 4, 'd'); s.hline(12, 14, 5, 'd')
    s.px(10, 5, 'b'); s.hline(10, 11, 6, 'b'); s.hline(10, 12, 7, 'b')
    s.hline(10, 21, 8, 'b'); s.hline(10, 12, 8, 'a')
    s.px(19, 6, 'l'); s.px(19, 7, 'k')
    # brim, seen from above
    s.hline(20, 25, 8, 'c'); s.hline(21, 24, 8, 'd')
    s.hline(20, 25, 9, 'b')
    # scarf wrap
    s.hline(13, 14, 13, 'j'); s.px(20, 13, 'j')
    s.hline(13, 20, 14, 'j'); s.hline(15, 18, 14, 'k')
    s.hline(13, 20, 15, 'j'); s.px(13, 15, 'i'); s.hline(19, 20, 15, 'i')
    s.px(20, 16, 'h')
    # back arm
    s.vline(11, 16, 19, 'b'); s.px(11, 16, 'c')
    # jacket
    s.rect(12, 16, 20, 21, 'c')
    s.hline(14, 18, 16, 'd')
    s.vline(12, 16, 21, 'b'); s.vline(13, 18, 21, 'b'); s.vline(12, 19, 21, 'a')
    s.vline(18, 17, 21, 'b')
    s.hline(12, 20, 21, 'b')
    s.rect(14, 17, 15, 18, '2'); s.px(15, 17, 'X'); s.px(14, 16, '3')
    s.hline(13, 20, 19, '6'); s.hline(16, 18, 19, '7')
    # belt and blade holster
    s.hline(12, 20, 22, '1'); s.px(18, 22, 'k')
    s.rect(11, 22, 12, 25, '1'); s.px(11, 21, '6'); s.px(12, 21, '7')
    # front arm + flashlight
    s.hline(19, 22, 16, 'd'); s.hline(19, 23, 17, 'c'); s.hline(20, 23, 18, 'b')
    s.hline(24, 28, 16, '6'); s.hline(24, 28, 17, '4')
    s.vline(29, 15, 18, '5'); s.px(29, 15, '6')
    s.vline(30, 16, 17, 'M')
    s.rect(24, 17, 25, 18, 'q'); s.hline(24, 25, 18, 'p')
    # legs
    s.rect(13, 23, 15, 27, '2'); s.vline(15, 23, 26, '3')
    s.rect(17, 23, 20, 27, '3'); s.hline(19, 20, 23, '4'); s.hline(19, 20, 24, '4'); s.px(19, 25, '4')
    s.px(16, 23, '2')
    # boots
    s.rect(12, 28, 15, 29, '1'); s.hline(13, 15, 28, '2')
    s.rect(17, 28, 21, 29, '1'); s.hline(17, 20, 28, '3'); s.px(21, 28, '2')
    s.outline('0')
    return s


# ------------------------------------------------------------------ Kestrel v2 (female, kestrel-feather motif)
def kestrel_f(pose='idle'):
    """Female night guard. Original design: high ponytail with an orange kestrel feather,
    radio earpiece, slim security jacket, orange scarf, feather quiver on the hip.
    pose: 'idle' (flashlight forward) or 'air' (arms out, legs tucked, for the hover ult)."""
    s = Spr(32, 32)
    # scarf tail streaming behind
    s.hline(10, 14, 14, 'j'); s.hline(11, 12, 14, 'k')
    s.hline(8, 13, 15, 'j'); s.hline(8, 9, 15, 'i')
    s.hline(7, 10, 16, 'i'); s.px(7, 16, 'h')
    # high ponytail sweeping back
    s.ellipse(10.5, 5.5, 2.4, 1.7, '2')
    s.ellipse(8, 8, 2.1, 2.2, '2')
    s.ellipse(6.6, 10.6, 1.5, 2.0, '2')
    s.px(6, 13, '2'); s.px(7, 12, '1'); s.px(5, 12, '1')
    s.hline(9, 11, 4, 'b'); s.px(8, 6, 'b'); s.px(7, 8, 'b'); s.px(6, 10, 'b')
    s.px(9, 9, '1'); s.px(7, 11, '1')
    # head: hair cap
    s.ellipse(16, 8, 4.6, 4.2, '2')
    s.hline(14, 18, 4, 'b'); s.hline(13, 15, 5, 'b'); s.px(17, 4, 'c')
    s.px(12, 8, '1'); s.px(12, 9, '1'); s.vline(13, 10, 12, '1')
    # orange hair tie + kestrel feather clip
    s.px(12, 5, 'j'); s.px(12, 6, 'i')
    s.px(11, 3, 'j'); s.px(10, 2, 'k'); s.px(9, 1, 'l'); s.px(10, 3, 'h'); s.px(11, 2, 'k')
    # face (profile facing right)
    s.hline(16, 20, 8, '2'); s.px(20, 8, 'b')
    s.hline(16, 20, 9, 'q'); s.px(16, 9, '2'); s.px(18, 9, '2')
    s.hline(15, 21, 10, 'q')
    s.hline(15, 20, 11, 'q')
    s.hline(16, 20, 12, 'q')
    s.hline(17, 19, 13, 'q'); s.px(17, 13, 'p')
    s.vline(15, 10, 11, 'p')
    s.px(19, 10, '0'); s.px(19, 11, '0'); s.px(18, 10, '1'); s.px(20, 9, '1')
    s.px(18, 12, 'p'); s.px(20, 12, 'p')
    # radio earpiece
    s.px(15, 10, '5'); s.px(15, 11, '4'); s.px(14, 11, '3')
    # scarf wrap
    s.hline(15, 16, 13, 'j'); s.px(20, 13, 'j')
    s.hline(15, 20, 14, 'j'); s.hline(16, 18, 14, 'k')
    s.hline(15, 20, 15, 'i'); s.px(16, 15, 'j'); s.px(20, 16, 'h')
    if pose == 'air':
        # arms flung out, legs tucked: the hover silhouette
        s.rect(15, 16, 19, 20, 'c'); s.hline(16, 18, 16, 'd'); s.vline(15, 16, 20, 'b')
        s.hline(15, 19, 18, '6'); s.hline(16, 18, 18, '7')
        s.line(14, 16, 9, 13, 'c'); s.line(14, 17, 9, 14, 'b'); s.px(8, 13, 'q')
        s.line(20, 16, 25, 13, 'd'); s.line(20, 17, 25, 14, 'c'); s.px(26, 13, 'q')
        s.hline(15, 19, 21, '1'); s.px(18, 21, 'k')
        s.rect(15, 22, 17, 24, 'a'); s.rect(18, 22, 20, 23, 'b'); s.rect(19, 24, 21, 25, '1'); s.rect(14, 25, 16, 26, '1')
        s.outline('0')
        return s
    # back arm
    s.vline(14, 16, 19, 'b')
    # slim jacket with waist
    s.rect(15, 16, 19, 19, 'c'); s.hline(16, 18, 16, 'd')
    s.rect(16, 20, 19, 21, 'c'); s.px(15, 20, 'b')
    s.vline(15, 16, 19, 'b'); s.vline(18, 17, 21, 'b')
    s.hline(15, 19, 18, '6'); s.hline(16, 18, 18, '7')
    # belt + feather quiver on the back hip
    s.hline(15, 19, 22, '1'); s.px(18, 22, 'k')
    s.rect(12, 19, 14, 23, 'n'); s.vline(12, 19, 23, 'o'); s.px(13, 19, 'o')
    s.px(11, 18, 'j'); s.px(10, 17, 'k'); s.px(12, 18, 'i'); s.px(12, 17, 'j'); s.px(11, 16, 'l')
    s.px(13, 18, 'h'); s.px(13, 17, 'i')
    # front arm + flashlight
    s.hline(19, 22, 16, 'd'); s.hline(19, 23, 17, 'c'); s.hline(20, 23, 18, 'b')
    s.hline(24, 28, 16, '6'); s.hline(24, 28, 17, '4')
    s.vline(29, 15, 18, '5'); s.px(29, 15, '6')
    s.vline(30, 16, 17, 'M')
    s.rect(24, 17, 25, 18, 'q'); s.hline(24, 25, 18, 'p')
    # slim legs, tall boots
    s.rect(15, 23, 16, 25, 'a'); s.px(16, 23, 'b')
    s.rect(18, 23, 19, 25, 'b'); s.px(19, 23, 'c'); s.px(19, 24, 'c')
    s.px(17, 23, 'a')
    s.rect(14, 26, 16, 29, '1'); s.hline(14, 16, 26, '2')
    s.rect(18, 26, 20, 29, '1'); s.hline(18, 20, 26, '3'); s.px(21, 29, '1'); s.px(20, 26, '2')
    s.outline('0')
    return s


# ------------------------------------------------------------------ feather blades
def feather(kind='flight'):
    """Kestrel feather blade. Rufous vane with dark bars (real kestrel tail pattern),
    a honed steel leading edge and point, pale quill.
    kind: 'flight' 18x7 pointing right, 'stuck' 9x15 planted in the floor, 'icon' 8x8 HUD,
          'icon_off' dimmed HUD icon."""
    if kind == 'flight':
        s = Spr(20, 7)
        profile = [1, 2, 2, 3, 3, 3, 3, 3, 2, 2, 2, 1, 1, 1]
        for i, h in enumerate(profile):
            x = 3 + i
            for d in range(1, h + 1):
                # barbs slant backwards, so bars run diagonally
                up_bar = (x + d) % 4 == 0
                lo_bar = (x + d) % 4 == 0
                s.px(x, 3 - d, 'i' if up_bar else ('l' if d == 1 and x > 5 else 'k'))
                s.px(x, 3 + d, 'h' if lo_bar else 'j')
        s.hline(1, 16, 3, '6'); s.hline(10, 16, 3, '7')
        s.hline(12, 16, 2, '7'); s.px(17, 3, '7'); s.px(18, 3, '6')
        s.px(1, 2, 'q'); s.px(0, 1, 'k'); s.px(1, 4, 'k'); s.px(0, 5, 'j'); s.px(2, 1, 'l'); s.px(2, 5, 'i')
        s.outline('0')
        return s
    if kind == 'stuck':
        s = Spr(9, 15)
        # planted point-down, slightly tilted, fluff up top
        for y in range(2, 11):
            h = 2 if y < 6 else 1
            s.hline(4 - h, 3, y, 'k' if y % 3 else 'h')
            s.hline(5, 4 + h, y, 'j' if y % 3 else 'h')
        s.vline(4, 1, 11, '6'); s.vline(4, 9, 12, '7'); s.px(4, 13, '*')
        s.px(2, 1, 'l'); s.px(6, 1, 'k'); s.px(4, 0, 'q')
        s.outline('0')
        return s
    if kind in ('icon', 'icon_off'):
        s = Spr(9, 9)
        on = kind == 'icon'
        pts = [(1, 7), (2, 6), (3, 5), (4, 4), (5, 3), (6, 2), (7, 1)]
        for i, (x, y) in enumerate(pts):
            s.px(x, y, ('7' if i > 4 else '6') if on else '4')
            s.px(x - 1, y, ('k' if i % 2 else 'h') if on else '3')
            s.px(x, y + 1, ('j' if i % 2 else 'h') if on else '2')
        s.outline('0')
        return s
    raise ValueError(kind)


def rotated(spr, angle_deg):
    """Nearest-neighbour rotation that stays inside the palette (emissive flags dropped)."""
    from PIL import Image
    from artkit import RGB
    im = spr.image().rotate(angle_deg, resample=Image.NEAREST, expand=True)
    inv = {v: k for k, v in RGB.items()}
    out = Spr(im.width, im.height)
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a > 0:
                out.g[y][x] = inv.get((r, g, b), '0')
    return out


# ------------------------------------------------------------------ Rusher
def rusher():
    s = Spr(32, 32)
    # back arm swinging behind
    s.rect(6, 15, 9, 18, '3'); s.hline(6, 9, 18, '2'); s.hline(6, 7, 19, '1')
    # hood
    s.ellipse(15, 10, 5.5, 4.5, '3')
    s.ellipse(13.5, 8.2, 4, 2.8, '4'); s.hline(12, 15, 6, '5'); s.px(11, 7, '5')
    for y in range(4, 16):
        for x in range(8, 12):
            if s.get(x, y) == '3':
                s.px(x, y, '2')
    s.ellipse(18.5, 11, 2.8, 2.6, '1')
    s.hline(19, 20, 13, '0')
    s.hline(12, 17, 10, '2')
    s.px(18, 10, 'U'); s.px(19, 10, 'V'); s.px(21, 10, 'U')
    s.hline(17, 21, 12, 't'); s.px(19, 12, 'u'); s.hline(18, 21, 13, 's')
    # hunched torso
    for y, (x0, x1) in {14: (10, 19), 15: (9, 20), 16: (9, 20), 17: (9, 20), 18: (9, 20),
                        19: (9, 20), 20: (10, 19), 21: (11, 18)}.items():
        s.hline(x0, x1, y, '3')
    s.rect(11, 14, 17, 16, '4'); s.hline(11, 15, 14, '5')
    s.vline(9, 15, 19, '2'); s.hline(10, 19, 20, '2'); s.hline(11, 18, 21, '2')
    s.hline(14, 18, 18, '2'); s.hline(14, 18, 19, '1')
    # front arm + crowbar
    s.hline(18, 23, 15, '5'); s.hline(18, 23, 16, '4'); s.hline(19, 23, 17, '3')
    s.line(22, 21, 26, 9, 't'); s.line(23, 21, 27, 9, 's')
    s.px(26, 8, 't'); s.px(27, 8, 'u'); s.px(28, 8, 't'); s.px(29, 9, 't')
    for (x, y) in ((25, 12), (25, 11), (26, 9), (24, 15), (24, 16)):
        s.px(x, y, 'u')
    s.rect(23, 16, 24, 17, '1')
    # legs mid-stride
    s.rect(10, 22, 12, 24, '2'); s.rect(8, 25, 10, 27, '2')
    s.hline(6, 9, 28, '1')
    s.rect(15, 22, 18, 23, '2'); s.hline(16, 18, 22, '3')
    s.rect(18, 24, 20, 27, '2'); s.vline(20, 24, 26, '3')
    s.hline(18, 22, 28, '1'); s.px(22, 28, '4')
    s.outline('0')
    return s


# ------------------------------------------------------------------ Guard Bot
def guardbot():
    s = Spr(32, 32)
    s.vline(12, 2, 5, '4'); s.px(12, 1, 'U')
    s.ellipse(15.5, 8.5, 5.5, 4, '6')
    for y in range(4, 14):
        for x in range(9, 12):
            if s.get(x, y) == '6':
                s.px(x, y, '5')
    s.hline(10, 21, 12, '5')
    s.ellipse(14, 7, 3, 1.6, '7')
    s.hline(13, 21, 9, '1'); s.hline(13, 21, 10, '1')
    s.px(19, 9, 'U'); s.px(20, 9, 'V'); s.px(19, 10, 'U'); s.px(17, 9, 'u')
    s.hline(14, 17, 13, '3')
    # body
    s.rect(9, 16, 22, 23, '5')
    s.rect(10, 14, 21, 15, '6'); s.hline(11, 20, 14, '7')
    s.rect(9, 16, 10, 23, '4'); s.hline(9, 22, 23, '4')
    s.rect(12, 17, 19, 20, '4'); s.rect(13, 18, 18, 19, '3')
    s.rect(12, 17, 13, 18, 'd'); s.px(12, 17, 'e')
    s.px(16, 18, 't'); s.px(17, 19, 'U'); s.px(16, 19, 't'); s.px(18, 18, '2')
    for x in range(10, 22):
        s.px(x, 21, 'k' if (x // 2) % 2 == 0 else '1')
    s.px(21, 16, '6'); s.px(22, 16, '6')
    # taser arm
    s.hline(23, 26, 17, '5'); s.hline(23, 26, 18, '4')
    s.vline(27, 17, 18, '3'); s.px(28, 17, 'U')
    # wheel base
    s.rect(10, 24, 21, 26, '2'); s.hline(10, 21, 24, '3')
    s.ellipse(12.5, 27, 2.5, 2, '1'); s.px(12, 27, '4')
    s.ellipse(19.5, 27, 2.5, 2, '1'); s.px(19, 27, '4')
    s.outline('0')
    return s


# ------------------------------------------------------------------ Brute
def brute():
    s = Spr(48, 48)
    # left half only, mirrored below. Head sits low between huge shoulders.
    # torso: wide at the shoulders, narrowing to the waist
    for y in range(17, 33):
        s.hline(9 + (y - 17) // 4, 23, y, 'n')
    s.rect(13, 19, 19, 25, 'o'); s.hline(14, 18, 19, 'p')
    s.rect(21, 20, 23, 31, '2'); s.vline(20, 20, 31, 'o')
    s.hline(21, 23, 24, 'u'); s.hline(21, 23, 25, 't')
    # coat skirt
    for y in range(31, 37):
        s.hline(12 - (y - 31) // 2, 23, y, 'n')
    s.rect(9, 34, 23, 36, 'g')
    s.hline(13, 23, 30, '1'); s.hline(22, 23, 30, '6')
    # shoulder armour, higher than the head
    s.ellipse(13, 15, 8, 5.5, '4'); s.ellipse(11.5, 13, 5, 2.6, '5'); s.hline(9, 12, 11, '6')
    s.hline(6, 19, 19, '3'); s.hline(8, 17, 20, '2')
    s.hline(11, 15, 14, '3')
    # welding mask head
    s.rect(18, 10, 23, 19, '4'); s.hline(20, 23, 9, '4')
    s.rect(19, 10, 21, 12, '5'); s.px(20, 10, '6')
    s.vline(18, 12, 19, '3'); s.hline(19, 23, 19, '3')
    s.hline(19, 23, 14, '1'); s.hline(19, 23, 15, '1')
    s.hline(20, 23, 14, 'U'); s.px(23, 14, 'V')
    # arms hanging outside the torso
    s.rect(3, 20, 9, 29, 'n'); s.rect(4, 20, 6, 24, 'o'); s.vline(3, 21, 29, 'g')
    s.rect(2, 29, 8, 35, 'n'); s.vline(2, 29, 35, 'g'); s.hline(2, 8, 29, 'g')
    s.ellipse(5, 38, 4, 3.5, '2'); s.hline(3, 7, 36, '3'); s.px(3, 37, '3'); s.hline(4, 6, 41, '1')
    # legs and boots
    s.rect(14, 37, 20, 43, '2'); s.rect(15, 37, 16, 42, '3')
    s.rect(14, 39, 19, 40, '4'); s.hline(15, 18, 39, '5')
    s.rect(12, 43, 21, 46, '1'); s.hline(12, 21, 43, '2'); s.hline(14, 18, 45, '3')
    s.mirror_left_to_right()
    s.outline('0')
    return s


# ------------------------------------------------------------------ Security Overseer (boss)
def overseer(phase=1):
    s = Spr(80, 80)
    s.rect(38, 6, 39, 9, '4'); s.rect(38, 4, 39, 5, 'U'); s.px(39, 4, 'V')
    s.ellipse(39.5, 16, 12, 7, '4'); s.ellipse(35, 13, 6, 3, '5'); s.px(33, 12, '6')
    s.hline(28, 39, 21, '3'); s.hline(30, 39, 22, '3')
    # chassis
    s.rect(10, 22, 39, 48, '4')
    s.rect(10, 22, 39, 26, '5'); s.hline(11, 39, 22, '6')
    s.rect(10, 27, 13, 48, '3'); s.rect(10, 45, 39, 48, '3')
    s.hline(14, 39, 30, '2'); s.vline(24, 27, 44, '2')
    for y in range(42, 47):
        for x in range(14, 40):
            s.px(x, y, 'k' if ((x + y) // 3) % 2 == 0 else '1')
    for y in range(33, 39):
        s.hline(15, 22, y, '2' if y % 2 else '3')
    # shoulder searchlights
    s.ellipse(12, 20, 8, 6, '3'); s.ellipse(11, 17.5, 6, 2.5, '4')
    s.rect(16, 22, 20, 26, '3')
    if phase == 3:
        s.ellipse(12, 21, 5.5, 4, '2'); s.line(8, 19, 15, 23, '1'); s.px(12, 21, 'k')
    else:
        s.ellipse(12, 21, 5.5, 4, 'K'); s.ellipse(12, 21, 3.5, 2.5, 'L'); s.ellipse(12, 21, 1.5, 1, 'M')
    # cannon arms
    s.rect(2, 28, 9, 44, '4'); s.rect(3, 28, 5, 40, '5'); s.vline(9, 28, 44, '3')
    s.rect(3, 44, 8, 48, '2'); s.hline(5, 6, 47, 'U'); s.hline(5, 6, 46, 'u')
    # legs
    s.rect(18, 49, 25, 53, '4'); s.hline(19, 25, 49, '5')
    s.ellipse(17, 57, 4, 3, '5'); s.hline(14, 20, 59, '3')
    s.rect(12, 60, 18, 72, '3'); s.rect(13, 60, 14, 71, '4')
    s.line(22, 50, 18, 62, '6')
    s.rect(8, 72, 20, 76, '2'); s.hline(9, 19, 72, '3'); s.hline(9, 11, 76, '4'); s.hline(16, 18, 76, '4')
    s.mirror_left_to_right()
    # central eye (symmetric by construction)
    s.ellipse(39.5, 34, 8, 8, '1'); s.ellipse(39.5, 34, 6.5, 6.5, '2')
    s.ellipse(39.5, 34, 5, 5, 'U'); s.ellipse(39.5, 34, 2.5, 2.5, 'V'); s.px(37, 32, 'M')
    if phase == 3:
        for (x0, y0, x1, y1) in ((26, 24, 31, 31), (31, 31, 29, 37), (50, 25, 55, 29), (55, 29, 53, 40),
                                 (44, 40, 49, 46), (20, 38, 26, 41)):
            s.line(x0, y0, x1, y1, 'U')
        for (x, y) in ((25, 23), (32, 30), (56, 28), (48, 46), (19, 37)):
            s.px(x, y, 'L')
        s.rect(46, 31, 52, 36, '1'); s.rect(47, 32, 51, 35, 'U'); s.rect(48, 33, 50, 34, 'V')
    s.outline('0')
    return s


# ------------------------------------------------------------------ small items
def blade(frame=0):
    """12x12 throwing blade, 4 spin frames (0..3)."""
    s = Spr(12, 12)
    if frame % 2 == 0:
        s.line(1, 10, 9, 2, '6'); s.line(2, 10, 10, 2, '7'); s.line(2, 9, 9, 2, '7')
        s.rect(1, 9, 3, 10, 'j'); s.px(1, 10, 'i')
    else:
        s.hline(1, 10, 5, '7'); s.hline(2, 9, 6, '6'); s.hline(1, 3, 5, 'j'); s.hline(1, 3, 6, 'i')
    s.outline('0')
    return s


def coin():
    s = Spr(10, 10)
    s.ellipse(4.5, 4.5, 3.6, 3.6, 'k'); s.ellipse(4, 4, 2.2, 2.2, 'l'); s.px(3, 3, 'm')
    s.vline(5, 3, 6, 'k'); s.px(6, 6, 'i'); s.px(5, 7, 'i'); s.px(6, 7, 'i')
    s.outline('0')
    return s


def medkit():
    s = Spr(14, 14)
    s.rect(2, 4, 11, 11, '7'); s.rect(2, 4, 11, 5, '*'); s.rect(2, 10, 11, 11, '6')
    s.rect(6, 5, 7, 10, 'x'); s.rect(4, 7, 9, 8, 'x'); s.px(6, 5, 'X')
    s.hline(5, 8, 3, '4'); s.px(5, 2, '4'); s.px(8, 2, '4'); s.hline(5, 8, 2, '5')
    s.outline('0')
    return s


def bolt():
    s = Spr(9, 9)
    s.ellipse(4, 4, 3.2, 3.2, 'U'); s.ellipse(4, 4, 1.6, 1.6, 'V'); s.px(4, 4, 'M')
    s.outline('r')
    return s


def crate():
    """32x36 crate in 3/4 view: top face rows 0..9, front face rows 10..33."""
    s = Spr(32, 36)
    s.rect(1, 1, 30, 9, 'p')
    s.rect(1, 10, 30, 33, 'o')
    s.hline(1, 30, 10, 'p')
    for y in (4, 7):
        s.hline(2, 29, y, 'o')
    s.hline(2, 29, 1, 'q')
    for y in (11, 18, 25, 32):
        s.hline(1, 30, y, 'n')
    s.rect(1, 10, 3, 33, 'p'); s.rect(28, 10, 30, 33, 'n')
    s.line(4, 31, 27, 12, 'p'); s.line(5, 31, 27, 13, 'n')
    s.rect(13, 20, 19, 24, 'q'); s.hline(14, 18, 22, 'n'); s.px(14, 21, 'n')
    s.outline('0')
    return s


def barrel():
    """24x32 explosive barrel."""
    s = Spr(24, 32)
    s.rect(2, 6, 21, 28, 't')
    s.ellipse(11.5, 5, 9.6, 3.2, 'u'); s.ellipse(11.5, 5, 7.5, 2.0, 't'); s.px(15, 4, 's')
    s.rect(2, 6, 4, 28, 'u'); s.rect(19, 6, 21, 28, 's')
    s.vline(5, 7, 27, 'v')
    for y in (11, 22):
        s.hline(2, 21, y, 's'); s.hline(2, 21, y + 1, 'r')
    s.rect(7, 14, 16, 20, 'k'); s.rect(8, 15, 15, 19, '1')
    s.px(11, 15, 'k'); s.px(12, 15, 'k'); s.hline(10, 13, 16, 'k'); s.px(11, 17, 'k'); s.px(12, 17, 'k'); s.px(11, 18, 'k')
    s.ellipse(11.5, 28.5, 9.6, 2.2, 's')
    s.outline('0')
    return s


def pallet_rack(levels=3, width=72):
    """Pallet rack in 3/4 view: blue uprights, orange beams, boxes on each level."""
    h = 26 * levels + 20
    s = Spr(width, h)
    top = 10
    # top surface (boxes seen from above)
    s.rect(2, 2, width - 3, top, '3')
    for bx in range(4, width - 12, 16):
        s.rect(bx, 3, bx + 13, top - 1, 'p'); s.hline(bx, bx + 13, 3, 'q'); s.vline(bx + 6, 3, top - 1, 'q')
    # uprights
    for ux in (1, width - 4):
        s.rect(ux, 2, ux + 2, h - 2, 'c'); s.vline(ux, 2, h - 2, 'd'); s.vline(ux + 2, 2, h - 2, 'b')
        for yy in range(6, h - 4, 6):
            s.px(ux + 1, yy, 'a')
    # levels
    for L in range(levels):
        y0 = top + 1 + L * 26
        s.rect(4, y0, width - 5, y0 + 20, '1')
        # boxes
        bx = 6
        k = L * 7
        while bx < width - 14:
            bw = 12 + (k * 5) % 7
            bh = 12 + (k * 3) % 6
            if bx + bw > width - 6:
                break
            by = y0 + 20 - bh
            s.rect(bx, by, bx + bw, y0 + 19, 'o')
            s.hline(bx, bx + bw, by, 'p'); s.vline(bx, by, y0 + 19, 'p'); s.vline(bx + bw, by, y0 + 19, 'n')
            s.vline(bx + bw // 2, by, by + 4, 'q')
            if k % 3 == 0:
                s.rect(bx + 2, by + 5, bx + 6, by + 8, '7'); s.hline(bx + 3, bx + 5, by + 6, '4')
            bx += bw + 2
            k += 1
        # orange beam
        s.rect(1, y0 + 21, width - 2, y0 + 23, 'i'); s.hline(1, width - 2, y0 + 21, 'j'); s.hline(1, width - 2, y0 + 23, 'h')
    s.outline('0')
    return s


def server_rack(seed=0):
    s = Spr(36, 84)
    s.rect(1, 1, 34, 8, '3'); s.hline(2, 33, 1, '4')
    for x in range(4, 33, 4):
        s.vline(x, 3, 7, '2')
    s.rect(1, 9, 34, 82, '1')
    s.vline(1, 9, 82, '3'); s.vline(34, 9, 82, '0')
    s.rect(3, 11, 32, 80, '2')
    r = seed * 7 + 3
    for y in range(12, 79, 5):
        s.hline(4, 31, y, '1'); s.hline(4, 31, y + 1, '3')
        for x in range(6, 30, 3):
            r = (r * 1103515245 + 12345) & 0x7fffffff
            c = (r >> 8) % 11
            if c < 5:
                s.px(x, y + 3, 'E')
            elif c == 5:
                s.px(x, y + 3, 'X')
            elif c == 6:
                s.px(x, y + 3, 'K')
            else:
                s.px(x, y + 3, '1')
    s.rect(28, 40, 30, 46, '5')
    s.outline('0')
    return s


def pillar():
    s = Spr(20, 100)
    s.rect(3, 0, 16, 92, '4'); s.vline(4, 0, 92, '5'); s.vline(5, 0, 92, '6'); s.vline(15, 0, 92, '3'); s.vline(16, 0, 92, '2')
    for y in range(76, 92):
        for x in range(3, 17):
            if ((x + y) // 3) % 2 == 0:
                s.px(x, y, 'k')
            else:
                s.px(x, y, '1')
    s.rect(1, 92, 18, 96, '3'); s.hline(1, 18, 92, '5')
    s.outline('0')
    return s


def traffic_cone():
    s = Spr(14, 18)
    s.rect(1, 14, 12, 16, 'h'); s.hline(1, 12, 14, 'i')
    for y in range(2, 14):
        half = 1 + (y - 2) * 4 // 12
        s.hline(6 - half, 7 + half, y, 'j')
        s.px(6 - half, y, 'k')
    s.hline(4, 9, 7, '7'); s.hline(3, 10, 11, '7')
    s.outline('0')
    return s
