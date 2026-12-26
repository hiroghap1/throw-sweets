"""HUD 用の小さな絵（印、キラキラ、紙ふぶき、光の筋）を作る。パネルとボタンは generate_panels.py。

実行: python3 ArtSource/scripts/generate_ui_sprites.py
出力: PoittoSweets/Assets/UI/
  Swap.png        : 入れ替えの矢印（白）128x128
  Sparkle / Heart / Paper.png : お祝いのキラキラ・ハート・紙ふぶき（白。Unity 側で色を付ける）
  Rays.png        : 後ろで回る光の筋（白）512x512。Textures/Effects にも同じものを置く
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
OUT_DIR = REPO_ROOT / "PoittoSweets" / "Assets" / "UI"
SS = 4

CREAM = (253, 241, 226, 255)


def finish(img, size):
    return img.resize(size, Image.LANCZOS)


def pause_mark(d, s):
    bw, bh = s * 0.075, s * 0.30
    for cx in (s * 0.42, s * 0.58):
        d.rounded_rectangle([cx - bw / 2, s / 2 - bh / 2, cx + bw / 2, s / 2 + bh / 2], radius=bw / 2, fill=CREAM)


def close_mark(d, s):
    """×。線の端は丸い"""
    a, w = s * 0.125, s * 0.082
    for k in (-1, 1):
        ends = [(s / 2 - a, s / 2 - a * k), (s / 2 + a, s / 2 + a * k)]
        d.line(ends, width=round(w), fill=CREAM)
        for x, y in ends:
            d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=CREAM)


def music_mark(d, s):
    """つながった 2 つの音符"""
    p = lambda x, y: (s * x, s * y)
    for x, y in ((.385, .635), (.600, .590)):
        d.ellipse([*p(x - .068, y - .054), *p(x + .068, y + .054)], fill=CREAM)
        d.rectangle([*p(x + .030, y - .270), *p(x + .068, y)], fill=CREAM)
    d.polygon([p(.415, .345), p(.668, .292), p(.668, .388), p(.415, .441)], fill=CREAM)


def sound_mark(d, s):
    """スピーカーと、広がる音"""
    p = lambda x, y: (s * x, s * y)
    d.rounded_rectangle([*p(.295, .425), *p(.42, .575)], radius=s * .025, fill=CREAM)
    d.polygon([p(.37, .43), p(.50, .325), p(.50, .675), p(.37, .57)], fill=CREAM)
    for r in (.10, .185):
        d.arc([*p(.525 - r, .5 - r), *p(.525 + r, .5 + r)], -48, 48, fill=CREAM, width=round(s * .042))


def vibration_mark(d, s):
    """スマホと、両わきに広がるふるえ"""
    p = lambda x, y: (s * x, s * y)
    w = round(s * .042)
    d.rounded_rectangle([*p(.405, .325), *p(.595, .675)], radius=s * .040, fill=CREAM)
    for r in (.170, .250):
        for a in (0, 180):
            d.arc([*p(.5 - r, .5 - r), *p(.5 + r, .5 + r)], a - 34, a + 34, fill=CREAM, width=w)


def rounded(size, radius, fill, border=None, border_w=0):
    s = size * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([0, 0, s - 1, s - 1], radius=radius * SS, fill=border)
        bw = border_w * SS
        d.rounded_rectangle([bw, bw, s - 1 - bw, s - 1 - bw], radius=(radius - border_w) * SS, fill=fill)
    else:
        d.rounded_rectangle([0, 0, s - 1, s - 1], radius=radius * SS, fill=fill)
    return finish(img, (size, size))


def soften(mask, radius):
    """角を丸める（ぼかしてから、しきい値で切り直す）"""
    return mask.filter(ImageFilter.GaussianBlur(radius)).point(lambda v: max(0, min(255, (v - 118) * 12)))


def swap(size=128):
    """左右の矢印を上下に並べた、入れ替えの印"""
    s = size * SS
    m = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(m)
    for y, way in ((.34, 1), (.66, -1)):
        x0, x1 = (.14, .66) if way > 0 else (.86, .34)
        d.line([(s * x0, s * y), (s * x1, s * y)], fill=255, width=int(s * .13))
        d.ellipse([s * (x0 - .065), s * (y - .065), s * (x0 + .065), s * (y + .065)], fill=255)
        d.polygon([(s * (x1 + .24 * way), s * y), (s * x1, s * (y - .17)), (s * x1, s * (y + .17))], fill=255)
    return white(np.asarray(soften(m, s * .012).resize((size, size), Image.LANCZOS)) / 255)


def white(alpha):
    a = np.clip(alpha, 0, 1)
    img = np.full((*a.shape, 4), 255, np.uint8)
    img[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(img)


def grid(size):
    v = (np.arange(size) + .5) / size * 2 - 1
    return np.meshgrid(v, v)


def sparkle(size=128):
    """四方に伸びる光。中心ほど太い"""
    x, y = grid(size)
    x, y = abs(x), abs(y)
    body = np.clip((.94 - (x ** .52 + y ** .52)) * 7, 0, 1)
    glow = np.exp(-((x ** 2 + y ** 2) / .10)) * .55
    return white(np.maximum(body, glow) * np.clip((1 - np.maximum(x, y)) * 12, 0, 1))


def heart(size=128):
    s = size * SS
    m = Image.new("L", (s, s), 0)
    pts = []
    for i in range(200):
        t = i / 200 * 2 * math.pi
        px = 16 * math.sin(t) ** 3
        py = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((s / 2 + px * s * .027, s * .47 - py * s * .027))
    ImageDraw.Draw(m).polygon(pts, fill=255)
    m = soften(m, s * .02).resize((size, size), Image.LANCZOS)
    return white(np.asarray(m) / 255)


def rays(size=512, count=14):
    x, y = grid(size)
    d = np.hypot(x, y)
    a = np.arctan2(y, x)
    beam = np.clip((np.cos(a * count) + .15) * 3, 0, 1)
    fade = np.clip((1 - d) / .75, 0, 1) ** 1.3 * np.clip(d / .10, 0, 1)
    return white(beam * fade)


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    swap().save(OUT_DIR / "Swap.png")
    sparkle().save(OUT_DIR / "Sparkle.png")
    heart().save(OUT_DIR / "Heart.png")
    rounded(64, 12, (255, 255, 255, 255)).save(OUT_DIR / "Paper.png")
    rays().save(OUT_DIR / "Rays.png")
    rays().save(OUT_DIR.parent / "Textures" / "Effects" / "Rays.png")
    print(f"[ui] {OUT_DIR}")


if __name__ == "__main__":
    main()
