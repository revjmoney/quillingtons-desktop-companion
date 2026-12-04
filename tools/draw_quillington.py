# Draws Sir Nibsworth. Needs Python and Pillow. Only for changing the art: the PNGs are kept in the repo.
import os
import math
from PIL import Image, ImageDraw, ImageFont
S, W, H = 4, 118, 360          # the engine allows pictures up to 384
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "characters", "quillington")
LINE, GOLD, GL, GD = (30, 10, 16, 255), (222, 176, 66, 255), (255, 228, 142, 255), (140, 98, 24, 255)
COAT, COAT2, WHITE, BLUE, HAIR = (26, 28, 48, 255), (54, 58, 88, 255), (252, 248, 238, 255), (40, 62, 140, 255), (48, 26, 22, 255)


# The figure is designed on a 150 x 252 grid, then slimmed and stretched. Small round parts keep their shape.
SLIM = 0.68
ROWS = [(0, 5), (64, 104), (118, 166), (190, 262), (230, 342), (262, 374)]


def fy(y):
    for (a, A), (b, B) in zip(ROWS, ROWS[1:]):
        if y <= b: return A + (y - a) * (B - A) / (b - a)
    return ROWS[-1][1]


def fx(x): return 59 + (x - 72) * SLIM
def sc(a): return [(fy(v) if i % 2 else fx(v)) * S for i, v in enumerate(a)]


def box(a):
    x, y, rx, ry = fx((a[0] + a[2]) / 2), fy((a[1] + a[3]) / 2), (a[2] - a[0]) / 2 * .82, (a[3] - a[1]) / 2 * .95
    return [(x - rx) * S, (y - ry) * S, (x + rx) * S, (y + ry) * S]


def pen(pose, eyes="open", mouth="smirk", tilt=0, pale=False, wave=False, step=0, legs=None, drop=0, save=True):
    """Draws him standing. legs: two pixel paths (hip, knee, foot) instead of plain legs. drop: lowers the body."""
    img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    low = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(low)
    red = (146, 108, 112, 255) if pale else (112, 16, 36, 255)
    dark = (116, 84, 88, 255) if pale else (74, 8, 24, 255)
    hi = (186, 150, 152, 255) if pale else (186, 62, 84, 255)
    c = 72

    def L(p, f, w): d.line(sc(p), fill=f, width=int(w * S), joint="curve")
    def P(p, f): d.polygon(sc(p), fill=f); L(p + p[:2], LINE, 1.6)
    def E(x, y, rx, ry, f, w=1.6): d.ellipse(box([x - rx, y - ry, x + rx, y + ry]), fill=f, outline=LINE, width=int(w * S))
    def R(x0, y0, x1, y1, r, f): d.rounded_rectangle(sc([x0, y0, x1, y1]), r * S, fill=f)
    def A(x0, y0, x1, y1, a, b, f, w): d.arc(box([x0, y0, x1, y1]), a, b, fill=f, width=int(w * S))

    # cane
    cx = 124
    L([cx, 148, cx + 2, 246], LINE, 5); L([cx, 148, cx + 2, 246], (58, 34, 22, 255), 2.6)
    E(cx, 144, 6, 6, GOLD); L([cx + 1, 238, cx + 2, 247], GOLD, 3)
    # long legs, pinstripes, spats
    for path in legs or []: leg(d, path)
    for x, o in ((c - 9, step), (c + 9, -step)) if legs is None else ():
        L([x, 196, x + o, 238], LINE, 7); L([x, 196, x + o, 237], (64, 64, 74, 255), 4); L([x, 198, x + o, 236], (112, 112, 124, 255), 1)
        d.pieslice(box([x + o - 8, 236, x + o + 14, 258]), 180, 360, fill=(20, 16, 20, 255), outline=LINE)
        P([x + o - 6, 232, x + o + 6, 232, x + o + 7, 243, x + o - 7, 243], WHITE)
        d.ellipse(box([x + o + 2, 236, x + o + 4, 238]), fill=LINE)
    d = ImageDraw.Draw(img)
    # coat tails, then the slim barrel
    P([c - 24, 156, c - 30, 222, c - 12, 208, c - 8, 168], COAT); P([c + 24, 156, c + 30, 222, c + 12, 208, c + 8, 168], COAT)
    P([c - 22, 70, c + 22, 70, c + 24, 150, c + 14, 202, c - 14, 202, c - 24, 150], red)
    d.polygon(sc([c + 12, 72, c + 21, 72, c + 22, 150, c + 13, 200, c + 8, 200]), fill=dark)
    R(c - 19, 98, c - 16, 116, 2, hi)
    # tailcoat, shirt, gold waistcoat, lapels
    P([c - 24, 124, c - 25, 152, c - 19, 182, c, 190, c + 19, 182, c + 25, 152, c + 24, 124], COAT)
    P([c - 10, 124, c + 10, 124, c + 3, 172, c - 3, 172], WHITE)
    P([c - 8, 146, c, 156, c + 8, 146, c + 5, 178, c, 184, c - 5, 178], GOLD)
    for y in (160, 168, 176): d.ellipse(box([c - 1.2, y, c + 1.2, y + 2.4]), fill=LINE)
    P([c - 12, 122, c - 23, 126, c - 21, 144, c - 4, 160], COAT2); P([c + 12, 122, c + 23, 126, c + 21, 144, c + 4, 160], COAT2)
    A(c - 24, 156, c - 2, 176, 10, 150, GOLD, 1.4)                                   # watch chain
    L([c - 17, 139, c - 15, 144], (46, 110, 60, 255), 1.4); E(c - 17, 136, 3.6, 3.6, (196, 40, 60, 255), 1)   # boutonniere
    # cravat and pin
    P([c, 124, c - 13, 118, c - 12, 131], BLUE); P([c, 124, c + 13, 118, c + 12, 131], BLUE)
    P([c - 5, 126, c + 5, 126, c + 8, 146, c, 150, c - 8, 146], BLUE); E(c, 132, 2.4, 2.4, GL, 1)
    # arms: one for the cane, one for rhetoric
    L([c + 24, 130, c + 42, 152, cx - 2, 144], LINE, 8); L([c + 24, 130, c + 42, 152, cx - 3, 144], COAT, 5.2)
    L([cx - 9, 146, cx - 4, 144], WHITE, 8); E(cx - 1, 143, 5, 5, WHITE)
    hx, hy, ex, ey = (16, 106, c - 48, 138) if wave else (32, 162, c - 44, 146)
    L([c - 24, 130, ex, ey, hx, hy], LINE, 8); L([c - 24, 130, ex, ey, hx, hy], COAT, 5.2)
    E(hx, hy, 5.5, 5.5, WHITE)
    if wave: L([hx, hy - 4, hx - 2, hy - 13], LINE, 4.6); L([hx, hy - 4, hx - 2, hy - 12], WHITE, 2.6)
    # the cap, worn as a tall hat
    P([c - 18, 12, c - 10, 5, c + 10, 5, c + 18, 12, c + 21, 68, c - 21, 68], red)
    d.polygon(sc([c + 10, 7, c + 17, 13, c + 20, 66, c + 10, 66]), fill=dark); R(c - 13, 14, c - 9, 52, 2, hi)
    E(c, 5, 8, 3.6, GOLD)
    L([c - 20, 56, c + 20, 56], LINE, 3.6); L([c - 20, 56, c + 20, 56], GOLD, 1.8)
    d.rounded_rectangle(sc([c - 28, 64, c + 28, 73]), 4 * S, fill=GOLD, outline=LINE, width=int(1.6 * S)); L([c - 23, 67, c + 10, 67], GL, 1.6)
    # clip and feather
    P([c + 23, 58, c + 32, 34, c + 46, 14, c + 46, 34, c + 36, 52], (246, 240, 226, 255)); L([c + 24, 57, c + 44, 18], GD, 1.2)
    L([c + 14, 9, c + 25, 16, c + 25, 52], LINE, 6); L([c + 14, 9, c + 25, 16, c + 25, 52], GOLD, 3.2); E(c + 25, 53, 3.6, 3.6, GOLD, 1.4)
    # eyes and brows
    for x in (c - 10, c + 10):
        if eyes == "shut": A(x - 6, 82, x + 6, 94, 20, 160, LINE, 2.2); continue
        E(x, 88, 6, 7, WHITE)
        d.ellipse(box([x - 1.5, 85, x + 4, 92]), fill=(36, 54, 96, 255)); d.ellipse(box([x + .4, 87, x + 2.8, 90.4]), fill=LINE)
        t = 0 if eyes == "droop" else 25
        d.chord(box([x - 6, 81, x + 6, 95]), 180 + t, 360 - t, fill=red, outline=LINE)
    L([c - 18, 78, c - 12, 76, c - 5, 79], LINE, 2.4); L([c + 5, 77, c + 11, 75, c + 18, 76], LINE, 2.4)
    # monocle
    d.ellipse(box([c + 1, 79, c + 20, 98]), outline=GOLD, width=int(2.2 * S)); L([c + 19, 93, c + 24, 106, c + 20, 124], GOLD, 1)
    A(c + 4, 82, c + 13, 91, 190, 260, WHITE, 1.4)
    # nib nose
    P([c - 5, 87, c + 5, 87, c + 4, 96, c, 107, c - 4, 96], GOLD); L([c, 96, c, 106], LINE, 1)
    d.ellipse(box([c - 1.5, 93, c + 1.5, 96]), fill=LINE); L([c - 2.6, 89, c - 2, 95], GL, 1)
    # curled mustache
    for k in (-1, 1):
        P([c, 106, c + k * 8, 105, c + k * 15, 109, c + k * 19, 104, c + k * 18, 111, c + k * 10, 113, c + k * 2, 110], HAIR)
        e = c + k * 18; A(e - 4, 99, e + 4, 108, 0, 300, HAIR, 1.8)
    if mouth == "open": E(c + 1, 115.5, 4.6, 3.8, (84, 10, 20, 255), 1.2)
    elif mouth == "flat": L([c - 4, 116, c + 5, 116], LINE, 1.6)
    else: A(c - 4, 109, c + 9, 118, 25, 110, LINE, 1.6)
    if pose == "sleep": d.ellipse(box([c + 30, 92, c + 50, 112]), fill=(90, 110, 180, 70), outline=(40, 50, 110, 255), width=int(1.4 * S))
    if not save: return img, low
    out = low.copy(); out.alpha_composite(img, (0, int(drop * S)) if drop >= 0 else (0, 0))
    if tilt: out = out.rotate(tilt, Image.BICUBIC, center=(W * S / 2, H * S))
    keep(out, pose)


def keep(img, pose): img.resize((img.width // S, img.height // S), Image.LANCZOS).save(os.path.join(OUT, pose + ".png"), optimize=True)


def leg(d, path):
    """A trouser leg in pixels, hip to knee to foot, with a spat and a shoe."""
    q = [v * S for xy in path for v in xy]
    d.line(q, fill=LINE, width=7 * S, joint="curve"); d.line(q, fill=(64, 64, 74, 255), width=4 * S, joint="curve")
    d.line(q, fill=(112, 112, 124, 255), width=S, joint="curve")
    x, y = path[-1]
    d.pieslice([(x - 6) * S, (y - 7) * S, (x + 10) * S, (y + 7) * S], 180, 360, fill=(20, 16, 20, 255), outline=LINE)
    d.rounded_rectangle([(x - 5) * S, (y - 10) * S, (x + 5) * S, (y - 3) * S], 2 * S, fill=WHITE, outline=LINE, width=S)


# Lying and bending poses: parts are turned about a pivot (pixels, standing), then set on the floor.
LW, LH = 384, 300


def turn(img, deg, pivot):
    r = img.rotate(deg, Image.BICUBIC, expand=True)
    a, (cx, cy) = math.radians(deg), (img.width / 2, img.height / 2)
    x, y = pivot[0] * S - cx, pivot[1] * S - cy
    return r, (r.width / 2 + x * math.cos(a) + y * math.sin(a), r.height / 2 - x * math.sin(a) + y * math.cos(a))


def lay(parts, extra=None):
    """parts: (image, degrees, pivot). All pivots meet at one spot. Returns a large working picture."""
    work = Image.new("RGBA", (900 * S, 800 * S), (0, 0, 0, 0)); at = (450 * S, 400 * S)
    for img, deg, pivot in parts:
        r, (px, py) = turn(img, deg, pivot); work.alpha_composite(r, (int(at[0] - px), int(at[1] - py)))
    if extra: extra(ImageDraw.Draw(work), at)
    return work


def floor(names, works):
    """Puts a set of frames on the same floor and centre, so they do not jump between frames."""
    boxes = [w.getbbox() for w in works]
    l, b, rgt = min(x[0] for x in boxes), max(x[3] for x in boxes), max(x[2] for x in boxes)
    x0 = (l + rgt) // 2 - LW * S // 2
    for n, w in zip(names, works): keep(w.crop((x0, b - LH * S, x0 + LW * S, b)), n)


def at_turn(pivot, deg, p):
    a = math.radians(deg); x, y = (p[0] - pivot[0]) * S, (p[1] - pivot[1]) * S
    return x * math.cos(a) + y * math.sin(a), -x * math.sin(a) + y * math.cos(a)


pen("idle"); pen("blink", eyes="shut"); pen("talk", mouth="open", wave=True)
pen("walk1", tilt=2, step=6); pen("walk2", tilt=-2, step=-6)
pen("sleep", eyes="shut", mouth="flat", tilt=2); pen("dry", eyes="droop", mouth="flat", pale=True)

# Antics (2026-12-01). Hip and feet in standing pixels.
HIP, FEET, SHOULDER = (59, 274), (59, 358), (43, 182)
pen("jig1", mouth="open", legs=[[(53, 274), (53, 316), (53, 354)], [(65, 274), (86, 298), (100, 304)]])
pen("jig2", mouth="open", drop=4, legs=[[(65, 278), (65, 318), (65, 354)], [(53, 278), (38, 314), (18, 300)]])
pen("squat1", mouth="open", wave=True, drop=44, legs=[[(53, 318), (30, 336), (44, 354)], [(65, 318), (86, 338), (104, 350)]])
pen("squat2", mouth="open", wave=True, drop=44, legs=[[(65, 318), (88, 336), (74, 354)], [(53, 318), (32, 338), (14, 350)]])


def zzz(d, at):
    f = ImageFont.truetype("georgiab.ttf", 26 * S)
    for i, z in enumerate("zZZ"): d.text((at[0] - 330 * S + i * 26 * S, at[1] - 75 * S - i * 22 * S), z, font=f, fill=(40, 50, 110, 255))


b, l = pen("nap", eyes="shut", mouth="flat", save=False)
floor(["nap"], [lay([(l, 90, FEET), (b, 90, FEET)], zzz)])

b, l = pen("push", eyes="droop", mouth="flat", save=False)


def pushup(deg):
    def arm(d, at):
        sx, sy = at_turn(FEET, deg, SHOULDER); gx, gy = at_turn(FEET, deg, (45, 358))
        p = [at[0] + sx, at[1] + sy, at[0] + sx - 6 * S, at[1] + gy - 4 * S]
        d.line(p, fill=LINE, width=8 * S); d.line(p, fill=COAT, width=int(5.2 * S))
        d.ellipse([p[2] - 6 * S, p[3] - 5 * S, p[2] + 6 * S, p[3] + 5 * S], fill=WHITE, outline=LINE, width=S)
    return lay([(l, deg, FEET), (b, deg, FEET)], arm)


floor(["push1", "push2"], [pushup(72), pushup(84)])
b, l = pen("sit", eyes="droop", mouth="open", save=False)
b.paste((0, 0, 0, 0), (0, 296 * S, b.width, b.height))   # no coat tails through the floor when he sits up
floor(["sit1", "sit2"], [lay([(l, 90, HIP), (b, 90, HIP)]), lay([(l, 90, HIP), (b, 38, HIP)])])
