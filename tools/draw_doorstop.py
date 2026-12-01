# Draws the Doorstop. Needs Python and Pillow. Only for changing the art: the PNGs are kept in the repo.
import os
from PIL import Image, ImageDraw
S = 4
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "characters")


def new(w, h):
    i = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))
    return i, ImageDraw.Draw(i)


def sc(*a): return [x * S for x in a]


def save(i, w, h, who, pose, tilt=0):
    if tilt: i = i.rotate(tilt, Image.BICUBIC, center=(w * S / 2, h * S))
    i.resize((w, h), Image.LANCZOS).save(os.path.join(ROOT, who, pose + ".png"), optimize=True)


def stop(pose, eyes=True):
    W, H = 110, 64
    i, d = new(W, H); line = (40, 28, 16, 255)
    d.polygon(sc(6, 60, 104, 60, 104, 14), fill=(150, 104, 58, 255), outline=line); d.line(sc(6, 60, 104, 60, 104, 14, 6, 60), fill=line, width=2 * S, joint="curve")
    for x in (72, 90):
        if eyes: d.ellipse(sc(x - 4, 34, x + 4, 42), fill=(255, 252, 242, 255), outline=line, width=S); d.ellipse(sc(x - 1, 37, x + 2, 40), fill=line)
        else: d.line(sc(x - 4, 39, x + 4, 39), fill=line, width=2 * S)
    d.line(sc(76, 50, 88, 50), fill=line, width=2 * S)
    save(i, W, H, "doorstop", pose)


stop("idle"); stop("blink", False); stop("sleep", False)
