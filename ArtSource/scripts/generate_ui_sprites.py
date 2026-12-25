"""HUD 用スプライト生成（モックのピンク丸ボタン / NEXT カード）。

実行: python3 ArtSource/scripts/generate_ui_sprites.py
出力: PoittoSweets/Assets/UI/
  PauseButton.png : ピンクの丸ボタン（|| 付き）256x256
  Music / Sound（On / Off）.png : 音楽と効果音のボタン。オフは灰色に斜線 256x256
  CardFrame.png   : 角丸カード（サーモンピンク + クリーム縁）。9-slice 用 128x128
  MenuButton.png  : メニュー用の丸ボタン（白。Unity 側で色を付ける）。9-slice 用 128x128
  CardInner.png   : 角丸の内側パネル（クリーム）。9-slice 用 128x128
  StarOn / StarOff.png : ステージの評価の星（獲得 / まだ）192x192
  Check.png       : 届け終わった注文のチェック 128x128
  Swap.png        : 入れ替えの矢印（白）128x128
  Sparkle / Heart / Paper.png : お祝いのキラキラ・ハート・紙ふぶき（白。Unity 側で色を付ける）
  BubbleTail.png  : 注文カードを猫の吹き出しにする、しっぽ（カードと同じピンクとクリームの縁）120x100
  WishTail.png    : 猫のことばの吹き出しのしっぽ（白。左向き）64x64
  Rays.png        : 後ろで回る光の筋（白）512x512。Textures/Effects にも同じものを置く
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
OUT_DIR = REPO_ROOT / "PoittoSweets" / "Assets" / "UI"
SS = 4

PINK = (240, 122, 122, 255)
PINK_LIGHT = (250, 160, 158, 255)
PINK_DARK = (214, 96, 100, 255)
CREAM = (253, 241, 226, 255)
CREAM_DEEP = (247, 226, 205, 255)
SHADOW = (120, 60, 50, 90)


def finish(img, size):
    return img.resize(size, Image.LANCZOS)


def pause_mark(d, s):
    bw, bh = s * 0.075, s * 0.30
    for cx in (s * 0.42, s * 0.58):
        d.rounded_rectangle([cx - bw / 2, s / 2 - bh / 2, cx + bw / 2, s / 2 + bh / 2], radius=bw / 2, fill=CREAM)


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


def round_button(name, mark, off=False, size=256):
    PINK, PINK_LIGHT = ((186, 166, 158, 255), (204, 187, 179, 255)) if off else (globals()["PINK"], globals()["PINK_LIGHT"])
    s = size * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    m = s * 0.06
    # 影
    sh = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([m, m + s * 0.03, s - m, s - m + s * 0.03], fill=SHADOW)
    sh = sh.filter(ImageFilter.GaussianBlur(s * 0.02))
    img.alpha_composite(sh)
    d.ellipse([m, m, s - m, s - m], fill=CREAM)                       # クリーム縁
    r = s * 0.085
    d.ellipse([m + r, m + r, s - m - r, s - m - r], fill=PINK)         # 本体
    # 上部ハイライト
    hl = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    ImageDraw.Draw(hl).ellipse([m + r * 1.6, m + r * 1.3, s - m - r * 1.6, s * 0.52], fill=PINK_LIGHT)
    hl = hl.filter(ImageFilter.GaussianBlur(s * 0.03))
    img.alpha_composite(hl)
    mark(d, s)
    if off:                                                            # 斜線。まわりを地の色で抜いて、印と重なっても見えるように
        for w, c in ((.105, PINK), (.048, CREAM)):
            d.line([(s * .30, s * .30), (s * .70, s * .70)], fill=c, width=round(s * w))
            for x in (.30, .70):
                d.ellipse([s * (x - w / 2), s * (x - w / 2), s * (x + w / 2), s * (x + w / 2)], fill=c)
    finish(img, (size, size)).save(OUT_DIR / f"{name}.png")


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


def star(fill, light, border, size=192):
    s = size * SS
    c = s / 2

    def shape(outer):
        m = Image.new("L", (s, s), 0)
        pts = []
        for i in range(10):
            r = outer * (1 if i % 2 == 0 else .56)
            a = -math.pi / 2 + i * math.pi / 5
            pts.append((c + r * math.cos(a), c * 1.04 + r * math.sin(a)))
        ImageDraw.Draw(m).polygon(pts, fill=255)
        return soften(m, s * .022)

    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    img.paste(Image.new("RGBA", (s, s), border), (0, 0), shape(s * .50))
    body = shape(s * .405)
    img.paste(Image.new("RGBA", (s, s), fill), (0, 0), body)
    if light:
        hl = Image.new("L", (s, s), 0)
        ImageDraw.Draw(hl).ellipse([s * .20, s * .10, s * .72, s * .50], fill=150)
        hl = hl.filter(ImageFilter.GaussianBlur(s * .05))
        img.paste(Image.new("RGBA", (s, s), light), (0, 0), Image.composite(hl, Image.new("L", (s, s), 0), body))
    return finish(img, (size, size))


def check(size=128):
    s = size * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse([0, 0, s - 1, s - 1], fill=CREAM)
    d.ellipse([s * .07, s * .07, s * .93, s * .93], fill=(120, 189, 148, 255))
    pts = [(s * .29, s * .52), (s * .44, s * .67), (s * .72, s * .36)]
    w = int(s * .12)
    d.line(pts, fill=CREAM, width=w, joint="curve")
    for x, y in pts:
        d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=CREAM)
    return finish(img, (size, size))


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


def curve_to(a, c, b, n=40):
    return [tuple((1 - t) ** 2 * np.array(a) + 2 * t * (1 - t) * np.array(c) + t * t * np.array(b)) for t in np.linspace(0, 1, n)]


def bubble_tail(w=120, h=100, rim=6):
    """上の辺をカードの下端に rim だけ重ねて使う。縁取りは左右だけ"""
    s = SS
    pts = curve_to((34, 0), (40, 52), (12, 88)) + curve_to((12, 88), (78, 66), (96, 0))
    m = Image.new("L", (w * s, h * s), 0)
    d = ImageDraw.Draw(m)
    p = [(x * s, y * s) for x, y in pts]
    outer = m.copy()
    od = ImageDraw.Draw(outer)
    od.polygon(p, fill=255)
    od.line(p, fill=255, width=2 * rim * s, joint="curve")
    d.polygon(p, fill=255)
    img = Image.new("RGBA", m.size, (0, 0, 0, 0))
    img.paste(Image.new("RGBA", m.size, CREAM), (0, 0), outer)
    img.paste(Image.new("RGBA", m.size, PINK), (0, 0), m)
    return finish(img, (w, h))


def wish_tail(size=64):
    s = SS
    pts = curve_to((64, 8), (34, 14), (2, 40)) + curve_to((2, 40), (36, 44), (64, 58))
    m = Image.new("L", (size * s, size * s), 0)
    ImageDraw.Draw(m).polygon([(x * s, y * s) for x, y in pts], fill=255)
    return white(np.asarray(m.resize((size, size), Image.LANCZOS)) / 255)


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
    round_button("PauseButton", pause_mark)
    for name, mark in (("Music", music_mark), ("Sound", sound_mark)):
        round_button(f"{name}On", mark)
        round_button(f"{name}Off", mark, off=True)
    rounded(128, 28, PINK, border=CREAM, border_w=6).save(OUT_DIR / "CardFrame.png")
    rounded(128, 62, (255, 255, 255, 255)).save(OUT_DIR / "MenuButton.png")
    rounded(128, 20, CREAM).save(OUT_DIR / "CardInner.png")
    star((255, 205, 84, 255), (255, 238, 170, 255), (122, 70, 38, 255)).save(OUT_DIR / "StarOn.png")
    star((226, 204, 184, 255), None, (190, 160, 138, 255)).save(OUT_DIR / "StarOff.png")
    check().save(OUT_DIR / "Check.png")
    swap().save(OUT_DIR / "Swap.png")
    sparkle().save(OUT_DIR / "Sparkle.png")
    heart().save(OUT_DIR / "Heart.png")
    rounded(64, 12, (255, 255, 255, 255)).save(OUT_DIR / "Paper.png")
    bubble_tail().save(OUT_DIR / "BubbleTail.png")
    wish_tail().save(OUT_DIR / "WishTail.png")
    rays().save(OUT_DIR / "Rays.png")
    rays().save(OUT_DIR.parent / "Textures" / "Effects" / "Rays.png")
    print(f"[ui] {OUT_DIR}")


if __name__ == "__main__":
    main()
