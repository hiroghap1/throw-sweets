"""HUD 用スプライト生成（モックのピンク丸ボタン / NEXT カード）。

実行: python3 ArtSource/scripts/generate_ui_sprites.py
出力: PoittoSweets/Assets/UI/
  PauseButton.png : ピンクの丸ボタン（|| 付き）256x256
  CardFrame.png   : 角丸カード（サーモンピンク + クリーム縁）。9-slice 用 128x128
  MenuButton.png  : メニュー用の丸ボタン（白。Unity 側で色を付ける）。9-slice 用 128x128
  CardInner.png   : 角丸の内側パネル（クリーム）。9-slice 用 128x128
  StarOn / StarOff.png : ステージの評価の星（獲得 / まだ）192x192
  Check.png       : 届け終わった注文のチェック 128x128
"""
import math
from pathlib import Path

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


def pause_button(size=256):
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
    # || バー
    bw, bh = s * 0.075, s * 0.30
    for cx in (s * 0.42, s * 0.58):
        d.rounded_rectangle([cx - bw / 2, s / 2 - bh / 2, cx + bw / 2, s / 2 + bh / 2], radius=bw / 2, fill=CREAM)
    finish(img, (size, size)).save(OUT_DIR / "PauseButton.png")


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


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    pause_button()
    rounded(128, 28, PINK, border=CREAM, border_w=6).save(OUT_DIR / "CardFrame.png")
    rounded(128, 62, (255, 255, 255, 255)).save(OUT_DIR / "MenuButton.png")
    rounded(128, 20, CREAM).save(OUT_DIR / "CardInner.png")
    star((255, 205, 84, 255), (255, 238, 170, 255), (122, 70, 38, 255)).save(OUT_DIR / "StarOn.png")
    star((226, 204, 184, 255), None, (190, 160, 138, 255)).save(OUT_DIR / "StarOff.png")
    check().save(OUT_DIR / "Check.png")
    print(f"[ui] {OUT_DIR}")


if __name__ == "__main__":
    main()
