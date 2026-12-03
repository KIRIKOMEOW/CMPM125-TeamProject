"""48px versions for the 960x540 / PPU 48 spec: Kestrel and the feather blade."""
from artkit import Spr


def kestrel48():
    s = Spr(48, 48)
    # --- scarf tail streaming behind (drawn first)
    for y, (x0, x1) in {21: (19, 23), 22: (15, 23), 23: (12, 22), 24: (11, 19), 25: (10, 15), 26: (9, 12)}.items():
        s.hline(x0, x1, y, 'j')
    s.hline(17, 21, 21, 'k'); s.hline(14, 18, 22, 'k'); s.px(15, 22, 'l')
    s.hline(12, 20, 24, 'i'); s.hline(10, 14, 25, 'i'); s.hline(9, 11, 26, 'h'); s.px(8, 27, 'h'); s.px(11, 27, 'h')
    # --- ponytail: narrower, separate strands
    s.ellipse(15.5, 8.5, 3.0, 2.2, '2')
    s.ellipse(13.2, 12, 2.5, 2.6, '2')
    s.ellipse(11.4, 16, 1.9, 2.6, '2')
    s.ellipse(10.2, 20, 1.3, 2.0, '2')
    s.px(9, 23, '2'); s.px(10, 22, '1')
    for (x, y) in ((14, 7), (15, 6), (12, 10), (11, 13), (10, 15), (9, 18)):
        s.px(x, y, 'b')
    s.px(13, 7, 'c'); s.px(11, 11, 'c')
    for (x, y) in ((17, 10), (15, 13), (13, 16), (12, 19), (11, 21)):
        s.px(x, y, '1')
    # --- head / hair cap
    s.ellipse(24, 12, 7, 6.5, '2')
    s.ellipse(22, 8.5, 4.2, 2.2, 'b'); s.hline(20, 23, 7, 'c'); s.px(19, 8, 'c')
    s.hline(18, 20, 15, '1'); s.vline(17, 11, 15, '1')
    # hair tie + kestrel feather clip
    s.rect(17, 7, 18, 9, 'j'); s.px(18, 9, 'i'); s.px(17, 7, 'k')
    s.line(16, 6, 14, 1, 'p'); s.line(15, 6, 13, 2, 'k'); s.line(17, 5, 15, 1, 'j')
    s.px(14, 4, 'h'); s.px(16, 3, 'i'); s.px(14, 0, 'l'); s.px(13, 1, 'l')
    # --- face (profile facing right)
    face = {13: (27, 30), 14: (25, 31), 15: (25, 32), 16: (25, 32), 17: (25, 31), 18: (26, 31), 19: (27, 30), 20: (28, 29)}
    for y, (x0, x1) in face.items():
        s.hline(x0, x1, y, 'q')
    s.hline(26, 30, 13, 'p'); s.hline(25, 27, 14, 'p'); s.vline(25, 15, 17, 'p'); s.px(26, 18, 'p'); s.px(27, 19, 'p')
    s.px(32, 17, 'p'); s.px(31, 18, 'p'); s.px(30, 18, 'h')
    s.px(28, 17, 'p')
    s.rect(29, 15, 30, 16, '0'); s.px(30, 16, 'd'); s.px(31, 14, '0'); s.px(28, 14, '1'); s.px(29, 14, '1')
    # bangs over the forehead
    s.rect(25, 9, 31, 12, '2'); s.hline(27, 30, 9, 'b')
    s.px(26, 13, '2'); s.px(28, 13, '2'); s.px(31, 13, '2'); s.px(31, 12, '1'); s.px(30, 13, '1')
    # side hair + ear with radio earpiece
    s.rect(22, 13, 24, 19, '2'); s.vline(22, 14, 19, '1'); s.px(23, 20, '2'); s.px(22, 20, '1')
    s.rect(24, 15, 25, 17, '4'); s.px(24, 15, '5'); s.px(25, 15, '6'); s.vline(25, 18, 19, '3')
    # --- neck + scarf wrap
    s.hline(27, 29, 21, 'p')
    for y, (x0, x1) in {21: (23, 26), 22: (23, 31), 23: (23, 31), 24: (24, 31)}.items():
        s.hline(x0, x1, y, 'j')
    s.px(30, 21, 'j'); s.hline(25, 29, 22, 'k'); s.px(27, 22, 'l')
    s.hline(23, 31, 24, 'i'); s.rect(30, 22, 31, 26, 'i'); s.px(31, 26, 'h'); s.px(30, 26, 'h'); s.px(31, 25, 'h')
    # --- back arm
    s.rect(21, 25, 22, 31, 'b'); s.vline(21, 27, 31, 'a'); s.px(21, 32, 'p'); s.px(22, 32, 'p')
    # --- jacket
    s.rect(22, 25, 30, 30, 'c'); s.rect(23, 31, 30, 33, 'c')
    s.hline(24, 28, 25, 'd'); s.hline(25, 27, 26, 'd')
    s.vline(22, 25, 30, 'b'); s.vline(23, 27, 33, 'b'); s.vline(22, 28, 30, 'a')
    s.vline(28, 26, 33, 'b'); s.px(29, 26, 'd')
    s.hline(22, 30, 29, '6'); s.hline(25, 28, 29, '7'); s.hline(22, 30, 30, '5')
    s.px(25, 27, 'l'); s.px(24, 27, 'k'); s.px(25, 28, 'k')
    s.hline(23, 30, 33, 'b')
    # belt
    s.hline(22, 30, 34, '1'); s.px(28, 34, 'k'); s.px(29, 34, 'l')
    # --- feather quiver on the back hip, feathers fanning out behind
    s.rect(16, 31, 20, 38, 'o'); s.vline(16, 31, 38, 'p'); s.vline(20, 32, 38, 'n'); s.hline(16, 20, 38, 'n')
    s.hline(16, 20, 33, '1'); s.px(18, 36, 'k')
    for (x0, y0, x1, y1) in ((18, 30, 12, 26), (19, 30, 15, 25), (17, 31, 11, 29)):
        s.line(x0, y0, x1, y1, 'j'); s.line(x0, y0 - 1, x1 + 1, y1 - 1, 'k')
        s.px(x1, y1, 'l')
    for (x, y) in ((14, 27), (17, 27), (13, 30)):
        s.px(x, y, 'h')
    s.line(20, 31, 22, 34, '1')
    # --- front arm + flashlight
    s.hline(29, 35, 25, 'd'); s.hline(29, 35, 26, 'c'); s.hline(29, 35, 27, 'c'); s.hline(30, 35, 28, 'b')
    s.vline(36, 26, 28, 'b')
    s.hline(37, 43, 25, '6'); s.hline(37, 43, 26, '5'); s.hline(37, 43, 27, '4')
    s.px(40, 26, '3'); s.px(42, 26, '3')
    s.vline(44, 24, 28, '5'); s.px(44, 24, '6'); s.vline(45, 24, 28, '4')
    s.vline(46, 25, 27, 'M')
    s.rect(37, 26, 38, 28, 'q'); s.px(37, 28, 'p'); s.px(38, 28, 'p'); s.px(39, 27, 'q')
    # --- legs
    s.rect(22, 35, 30, 36, 'a'); s.hline(26, 30, 35, 'b')
    s.rect(22, 37, 25, 40, 'a'); s.vline(25, 37, 40, 'b')
    s.rect(26, 37, 30, 40, 'b'); s.vline(29, 35, 39, 'c'); s.vline(30, 35, 38, 'c'); s.px(29, 38, 'd')
    # tall boots
    s.rect(21, 41, 25, 45, '1'); s.hline(21, 25, 41, '2'); s.px(23, 43, '3'); s.px(24, 42, '3')
    s.rect(26, 41, 31, 45, '1'); s.hline(26, 30, 41, '3'); s.px(31, 44, '2'); s.px(32, 45, '1'); s.px(32, 44, '2')
    s.hline(27, 29, 42, '2'); s.px(28, 43, '3')
    s.outline('0')
    return s


def feather48():
    """Flight feather at 48px density: 30x10, pointing right."""
    s = Spr(30, 10)
    profile = [1, 2, 3, 3, 4, 4, 4, 4, 4, 4, 3, 3, 3, 3, 2, 2, 2, 1, 1, 1, 1]
    for i, h in enumerate(profile):
        x = 4 + i
        for d in range(1, h + 1):
            bar = (x + d) % 5 == 0
            s.px(x, 4 - d, 'i' if bar else ('l' if d == 1 and 6 < x < 18 else 'k'))
            s.px(x, 4 + d, 'h' if bar else ('j' if d < 3 else 'i'))
    s.hline(1, 25, 4, '6'); s.hline(14, 25, 4, '7')
    s.hline(17, 25, 3, '7'); s.hline(21, 25, 2, '6')
    s.px(26, 4, '7'); s.px(27, 4, '7'); s.px(28, 4, '6'); s.px(26, 3, '6')
    for (x, y, k) in ((0, 1, 'k'), (1, 2, 'q'), (2, 1, 'l'), (0, 6, 'j'), (1, 6, 'k'), (2, 7, 'i'), (3, 2, 'k'), (3, 7, 'j')):
        s.px(x, y, k)
    s.outline('0')
    return s
