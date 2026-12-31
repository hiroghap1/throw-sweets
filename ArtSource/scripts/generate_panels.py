"""HUD のパネル・ボタン・星を、ぷっくりした見た目で描く。

実行: python3 ArtSource/scripts/generate_panels.py [名前 ...]   （約 1 分。名前を書くとそれだけ）
出力: PoittoSweets/Assets/UI/Panels/
  ふち = 絞ったホイップクリーム、面 = いちごのグミ、中 = ステッチの入ったクッション、ボタン = つやのあるキャンディ。
  カード（CARDS）は、ふちのクリームが伸びないように大きさごとに 1 枚ずつ描く。
  大きさを変えるときは、ここと Phase1SceneSetup.cs の両方を直す（違っていると、組み立てのときにエラーが出る）。
  そのほか（SLICED）は、まん中を引き伸ばして使う（9-slice）。
どの絵も、落ちる影の分だけ、まわりに PAD の余白を持つ。
"""
import sys

import cv2
import numpy as np
from PIL import Image

from generate_ui_sprites import OUT_DIR, close_mark, music_mark, pause_mark, sound_mark, vibration_mark

OUT = OUT_DIR / "Panels"
SS = 2                                                                           # 描くときの倍率
SCALE = 1.2                                                                      # HUD の 1 目盛りを何画素で書き出すか（iPhone の表示に合わせる）
PAD = 24

# 名前: 幅、高さ、クリームの粒の半径、[中のクッションの x, 上端 y, 幅, 高さ]（x はカードの中央から）
CARDS = {
    "Pause": (680, 1120, 30, (0, 176, 588, 900)),
    "Result": (760, 1300, 30, (0, 176, 668, 1080)),
    "Intro": (760, 1400, 30, (0, 176, 668, 1180)),
    "Select": (900, 1500, 30, (0, 176, 808, 1280)),
    "Gift": (760, 1120, 30, (0, 176, 668, 900)),
    "HowTo": (860, 1500, 30, (0, 176, 768, 1280)),
    "Shop": (860, 1446, 30, (0, 176, 768, 1226)),
    "Story": (860, 1330, 30, (0, 176, 768, 1110)),
    "Mode": (860, 1430, 30, (0, 176, 768, 1210)),
    "Zukan": (860, 1600, 30, (0, 176, 768, 1380)),
    "Strip": (900, 178, 15, (0, 20, 856, 138)),
    "Order": (520, 210, 15, (0, 62, 478, 130)),
    "Next": (200, 245, 14, (0, 70, 162, 157)),
    "Throws": (200, 212, 14, (0, 56, 162, 138)),
    "Item": (136, 136, 12, (0, 16, 104, 104)),
    "Help": (292, 112, 13, (0, 18, 254, 76)),
}

CREAM = ((255, 254, 248), (255, 236, 214))
CUSHION = ((255, 253, 246), (255, 240, 224))
PINK = ((255, 170, 180), (246, 118, 136))
STRAWBERRY = ((250, 132, 146), (226, 74, 100))                                   # 見出しの帯の上でも目立つ、濃いピンク
GREEN = ((158, 224, 184), (92, 186, 138))
CARAMEL = ((255, 210, 144), (236, 158, 84))
GRAY = ((222, 208, 200), (180, 162, 154))
COCOA = ((186, 128, 100), (134, 80, 58))                                         # チョコの色
BLUE = ((160, 214, 244), (92, 168, 224))
ROSE = ((255, 236, 232), (255, 204, 206))                                        # うすいピンクのクッション
HONEY = ((255, 242, 212), (252, 214, 158))
GOLD = ((255, 236, 140), (255, 184, 50))
MILK = ((246, 232, 218), (222, 200, 182))
BROWN = (122, 70, 38)


class Canvas:
    """中央が原点、下向きが +y。長さは HUD の目盛り"""

    def __init__(self, w, h, scale=SCALE, pad=PAD):
        self.k = scale * SS
        self.size = (round((w + pad * 2) * scale), round((h + pad * 2) * scale))
        self.x, self.y = np.meshgrid((np.arange(self.size[0] * SS, dtype=np.float32) + .5) / self.k - w / 2 - pad,
                                     (np.arange(self.size[1] * SS, dtype=np.float32) + .5) / self.k - h / 2 - pad)
        self.px = np.zeros((*self.x.shape, 4), np.float32)

    def blur(self, m, s):
        return cv2.GaussianBlur(m, (0, 0), s * self.k)

    def cut(self, sdf):
        """距離（内側が負）を、なめらかなふちの範囲にする"""
        return np.clip(.5 - sdf * self.k / SS, 0, 1)

    def box(self, cx, cy, w, h, r):
        qx, qy = np.abs(self.x - cx) - w / 2 + r, np.abs(self.y - cy) - h / 2 + r
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r

    def over(self, rgb, m):
        m = np.clip(m, 0, 1)[..., None]
        a = self.px[..., 3:] * (1 - m) + m
        self.px[..., :3] = (self.px[..., :3] * self.px[..., 3:] * (1 - m) + np.float32(rgb) * m) / np.maximum(a, 1e-4)
        self.px[..., 3:] = a

    def shadow(self, m, drop=7., soft=7., alpha=.34, rgb=(110, 48, 44)):
        self.over(rgb, self.blur(np.roll(m, round(drop * self.k), 0), soft) * alpha)

    def puff(self, m, colors, radius, gloss=.5, depth=1.):
        """ふっくらした面。上が明るく、下のふちに照り返し。radius = ふちの丸みの幅"""
        ys = np.where(m.max(1) > .5)[0]
        t = np.clip((np.arange(m.shape[0]) - ys[0]) / max(1, ys[-1] - ys[0]), 0, 1).astype(np.float32)[:, None, None]
        base = np.float32(colors[0]) * (1 - t) + np.float32(colors[1]) * t
        d = cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) / self.k
        k = np.clip(d / radius, 0, 1)
        h = self.blur(np.sqrt(1 - (1 - k) ** 2) * radius * self.k, radius * .12)
        nx, ny = -cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3) / 8 * depth, -cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3) / 8 * depth
        n = np.sqrt(nx * nx + ny * ny + 1)
        light = (-.34 * nx - .60 * ny + .72) / n                                  # 左上からの光。平らな所で .72
        pale = np.float32(colors[0]).min() / 255                                  # 白っぽい面の影は、くすまないように弱める
        shade = np.clip((light - .72) * .55 * (1.5 - pale), -.26, .16)[..., None]
        warm = np.where(shade < 0, 1 + shade * np.float32((.42, 1.0, 1.02)), 1.)  # 影は黒ではなく、桃色へ寄せる
        img = base * warm + (255 - base) * np.maximum(shade, 0) * 2.6
        spec = np.clip((-.30 * nx - .56 * ny + .77) / n, 0, 1) ** 40
        img += (255 - img) * (spec * gloss * (k < 1))[..., None]
        bounce = np.clip((.62 * ny + .1) / n, 0, 1) ** 3 * np.exp(-((d - radius * .22) / (radius * .16)) ** 2)
        img += (255 - img) * (bounce * .34 * gloss)[..., None]
        self.over(np.clip(img, 0, 255), m)

    def shine(self, sdf, alpha, soft=1.2):
        """つやの白い帯"""
        self.over((255, 255, 255), self.blur(self.cut(sdf), soft) * alpha)

    def save(self, name):
        pre = np.dstack([self.px[..., :3] * self.px[..., 3:], self.px[..., 3]])
        pre = cv2.resize(pre, self.size, interpolation=cv2.INTER_AREA)
        a = pre[..., 3:]
        rgb = pre[..., :3] / np.maximum(a, 1e-3)
        rng = np.random.default_rng(1)
        rgb += rng.uniform(-.7, .7, a.shape)                                      # ゆるいグラデーションに段が見えないように
        Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 255]).round().astype(np.uint8)).save(OUT / f"{name}.png")
        print(name, *self.size)


def piping(c, w, h, r, corner):
    """角丸の四角に沿って並ぶ、丸いクリームの粒。粒の外側の端が w x h に収まる"""
    w, h = w - 2 * r, h - 2 * r
    corner -= r
    straight = [(w - 2 * corner), np.pi / 2 * corner, (h - 2 * corner), np.pi / 2 * corner] * 2
    total = sum(straight)
    n = round(total / (r * 1.5))
    sdf = np.full(c.x.shape, 1e3, np.float32)
    corners = [(w / 2 - corner, -h / 2 + corner, -90), (w / 2 - corner, h / 2 - corner, 0), (-w / 2 + corner, h / 2 - corner, 90), (-w / 2 + corner, -h / 2 + corner, 180)]
    for i in range(n):
        s = (i + .5) / n * total
        for j, long in enumerate(straight):
            if s <= long:
                break
            s -= long
        ox, oy, a0 = corners[(j // 2) if j % 2 else (j // 2 - 1) % 4]
        if j % 2:
            a = np.radians(a0 + s / long * 90)
            x, y = ox + corner * np.cos(a), oy + corner * np.sin(a)
        else:
            a = np.radians(a0 + 90 if j else a0 + 90)
            x, y = ox + corner * np.cos(a) - np.sin(a) * s, oy + corner * np.sin(a) + np.cos(a) * s
        px, py = int((x + c.x.shape[1] / c.k / 2) * c.k), int((y + c.x.shape[0] / c.k / 2) * c.k)
        q = int((r + 3) * c.k)
        ys, xs = slice(max(0, py - q), py + q), slice(max(0, px - q), px + q)
        sdf[ys, xs] = np.minimum(sdf[ys, xs], np.hypot(c.x[ys, xs] - x, c.y[ys, xs] - y) - r)
    return sdf


def stitches(c, cx, cy, w, h, r, color, long=13., gap=9., thick=2.6):
    """ふちの内側を回る縫い目"""
    d = c.box(cx, cy, w, h, r)
    band = np.clip((thick / 2 - np.abs(d)) * c.k / SS + .5, 0, 1)
    x, y = c.x - cx, c.y - cy
    flat = np.abs(x) > w / 2 - r
    side = np.abs(y) > h / 2 - r
    along = np.where(np.abs(d) > 1e9, 0, np.where(side & ~flat, x, y))
    corner = flat & side
    ang = np.arctan2(np.abs(y) - h / 2 + r, np.abs(x) - w / 2 + r) * r
    along = np.where(corner, ang, along)
    on = np.clip((long / 2 - np.abs((along + 1e4) % (long + gap) - (long + gap) / 2)) * c.k / SS + .5, 0, 1)
    c.over((255, 255, 255), np.roll(band * on, round(1.6 * c.k), 0) * .9)
    c.over(color, band * on * .85)


def card(name):
    w, h, r, (ix, iy, iw, ih) = CARDS[name]
    big = w > 400 and h > 400
    c = Canvas(w, h)
    corner = 74 if big else 40
    rim = c.cut(np.minimum(piping(c, w, h, r, corner), c.box(0, 0, w - 2 * r, h - 2 * r, corner - r)))
    c.shadow(rim, 10 if big else 5, 9 if big else 5)
    c.puff(rim, CREAM, r * .95, .5, 1.15)
    inset = r * 1.06
    bw, bh, br = w - 2 * inset, h - 2 * inset, corner - inset * .45
    body = c.cut(c.box(0, 0, bw, bh, br))
    c.shadow(body, 2, 3, .30, (196, 96, 84))
    c.puff(body, PINK, 30 if big else 15, .75)
    if big:                                                                       # 見出しの帯の、うすい水玉
        gx, gy = 46., 40.
        row = np.floor((c.y + h / 2) / gy)
        dx = (c.x + (row % 2) * gx / 2 + 1e4) % gx - gx / 2
        dy = (c.y + h / 2) % gy - gy / 2
        c.over((255, 255, 255), c.cut(np.hypot(dx, dy) - 6.5) * c.blur(c.cut(c.box(0, 0, bw - 44, bh - 44, br - 20)), 4) * .16)
    cy = -h / 2 + iy + ih / 2
    pr = 52 if big else 26 if min(iw, ih) > 110 else 24
    pillow = c.cut(c.box(ix, cy, iw, ih, pr))
    c.shadow(pillow, 3 if big else 1.5, 6 if big else 3, .55, (190, 60, 84))
    c.puff(pillow, CUSHION, 26 if big else 13, .35, .8)
    if big:
        stitches(c, ix, cy, iw - 36, ih - 36, pr - 18, (246, 178, 172))
    # つや: 左上の角に沿った帯と、ひとつぶ
    t = inset + (9 if big else 5)
    thick = 9 if big else 5
    top = -h / 2 + t + thick / 2
    c.shine(c.box(-w / 2 + inset + br * .9 + (62 if big else w * .12), top, 124 if big else w * .24, thick, thick / 2), .72)
    c.shine(np.hypot(c.x + w / 2 - inset - br * .9 - (142 if big else w * .29), c.y - top) - thick / 2, .72)
    c.save(name)


def button(name, colors):
    """キャンディのボタン。横にも縦にも伸ばせる（まん中は上下のグラデーションだけ）"""
    w, h, r = 220, 140, 66
    c = Canvas(w, h)
    lower = c.cut(c.box(0, 4, w, h - 8, r))
    c.shadow(lower, 7, 6, .36)
    dark = tuple(tuple(v * f for v, f in zip(colors[1], (.86, .76, .78))) for _ in range(2))
    c.over(dark[0], lower)                                                        # 下に見える厚み
    top = c.cut(c.box(0, -4, w, h - 14, r - 3))
    c.puff(top, colors, 40, .8)
    c.shine(c.box(0, -h / 2 + 20, w - 84, 15, 7.5), .55, 1.6)
    c.save(name)


def tile(name, colors, line):
    """小さなクッション。ステージの升目や、猫のことばの吹き出しに使う"""
    w, h, r = 200, 200, 44
    c = Canvas(w, h)
    m = c.cut(c.box(0, 0, w, h, r))
    c.shadow(m, 5, 5, .26, (180, 90, 80))
    c.puff(m, colors, 26, .7)
    c.over(line, np.clip(1.5 - np.abs(c.box(0, 0, w - 15, h - 15, r - 7.5)), 0, 1) * .55)
    c.save(name)


def puffs(name, dots, w, h, colors):
    """吹き出しのしっぽ。猫へ向かって小さくなる、もこもこの粒"""
    c = Canvas(w, h, pad=8)
    for x, y, r in dots:
        m = c.cut(np.hypot(c.x - x, c.y - y) - r)
        c.shadow(m, 3, 3, .28)
        c.puff(m, colors, r * .95, .5)
    c.save(name)


def round_button(name, mark, colors):
    size = 150
    c = Canvas(size, size, 1.5, 12)
    n, r = 14, 17
    sdf = np.hypot(c.x, c.y) - (size / 2 - r)
    for i in range(n):
        a = 2 * np.pi * (i + .5) / n
        sdf = np.minimum(sdf, np.hypot(c.x - (size / 2 - r) * np.cos(a), c.y - (size / 2 - r) * np.sin(a)) - r)
    rim = c.cut(sdf)
    c.shadow(rim, 5, 4)
    c.puff(rim, CREAM, r * .95, .5, 1.15)
    body = c.cut(np.hypot(c.x, c.y) - (size / 2 - 19))
    c.shadow(body, 1.5, 2.5, .3, (196, 96, 84))
    c.puff(body, colors, 30, .8)
    c.shine((np.hypot(c.x / 1.75, c.y + 33) - 9) * 1.1, .5, 2)
    # 印（白い絵を描いて、うすい影をつける）
    from PIL import ImageDraw
    img = Image.new("L", (c.x.shape[1],) * 2)

    class Pen:                                                                    # generate_ui_sprites の印は色つきで描くので、白だけにする
        def __init__(self, d): self.d = d
        def __getattr__(self, f): return lambda *a, **k: getattr(self.d, f)(*a, **{**k, "fill": 255})
    s = c.x.shape[1]
    mark(Pen(ImageDraw.Draw(img)), s)
    m = np.asarray(img, np.float32) / 255
    m = np.clip((c.blur(m, 1.3) - .5) * 5 + .5, 0, 1)                              # 角を丸める
    if colors is GRAY:                                                            # オフ: 斜線
        line = np.abs(c.x - c.y) / 1.4142
        far = np.maximum(np.abs(c.x + c.y) / 1.4142 - 36, 0)
        d = np.hypot(line, far)
        m = np.where(d < 9.5, 0, m)
        m = np.maximum(m, c.cut(d - 4.2))
    c.shadow(m, 2, 1.5, .5, tuple(v * .55 for v in colors[1]))
    c.over((255, 252, 244), m)
    c.save(name)


def info_mark(d, s):
    """このアプリについて の「i」"""
    d.ellipse((s * .447, s * .305, s * .553, s * .411), fill=255)
    d.rounded_rectangle((s * .454, s * .452, s * .546, s * .688), s * .046, fill=255)


def star(name, colors, edge, gloss):
    c = Canvas(192, 192, 1., 0)
    a = np.arctan2(c.x, -(c.y - 5)) / (2 * np.pi) * 5
    t = np.abs(a - np.round(a)) * 2 * np.pi / 5
    rad = np.hypot(c.x, c.y - 5)

    def shape(outer):
        inner, half = outer * .56, np.pi / 5
        ex, ey = outer - inner * np.cos(half), -inner * np.sin(half)
        px, py = rad * np.cos(t) - inner * np.cos(half), rad * np.sin(t) - inner * np.sin(half)
        side = (px * (0 - inner * np.sin(half)) - py * (outer - inner * np.cos(half))) / np.hypot(ex, ey)
        return np.clip((c.blur((side > 0).astype(np.float32), 4.6) - .5) * 9 + .5, 0, 1)
    probe = shape(94)
    if probe[probe.shape[0] // 2, probe.shape[1] // 2] < .5:
        raise SystemExit("星の向きが逆")
    c.over(edge, probe)
    c.puff(shape(80), colors, 30, gloss)
    if gloss > .5:
        c.shine(np.hypot((c.x + 20) / 1.5, c.y + 33) - 6, .8, 1.5)
    c.save(name)


def heart(name, colors, edge, gloss, paw=None):
    """ごきげんと、仲良しのハート。paw = 肉球の色（おたすけハート）"""
    c = Canvas(192, 192, 1., 0)

    def shape(size):
        t = np.linspace(0, 2 * np.pi, 400)                                        # ハートの曲線。下のとがりは blur で丸くなる
        x, y = 16 * np.sin(t) ** 3, -(13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t))
        pts = np.stack([x / 16 * size, (y - 2.6) / 16 * size * 1.04], 1) * c.k + c.x.shape[0] / 2
        m = np.zeros(c.x.shape, np.uint8)
        cv2.fillPoly(m, [np.int32(pts * 16)], 255, cv2.LINE_AA, 4)
        return np.clip((c.blur(m.astype(np.float32) / 255, 5.5) - .5) * 9 + .5, 0, 1)
    c.over(edge, shape(91))
    c.puff(shape(77), colors, 32, gloss)
    if gloss > .5:
        c.shine(np.hypot((c.x + 36) / 1.4, c.y + 36) - 7, .85, 1.5)
    if paw:
        x, y = c.x / .60, (c.y + 4) / .60
        pad = np.minimum.reduce([np.hypot(x / 1.10, y - 26) - 31, np.hypot(x + 21, y - 42) - 20, np.hypot(x - 21, y - 42) - 20])
        toes = np.minimum.reduce([np.hypot((x - a) / .82, y - b) - r for a, b, r in ((-52, -6, 18), (-21, -39, 20), (21, -39, 20), (52, -6, 18))])
        m = np.clip((c.blur((np.minimum(pad, toes) < 0).astype(np.float32), 2.) - .5) * 7 + .5, 0, 1)
        if gloss > .5:
            c.shadow(m, 2, 2, .35, (150, 20, 60))
        c.over(paw, m)
    c.save(name)


def check():
    c = Canvas(128, 128, 1., 0)
    c.puff(c.cut(np.hypot(c.x, c.y) - 62), CREAM, 14, .5)
    c.puff(c.cut(np.hypot(c.x, c.y) - 50), GREEN, 26, .8)
    img = np.zeros(c.x.shape, np.uint8)
    pts = np.int32([((x - .5) * 128 * SS + 128 * SS / 2, (y - .5) * 128 * SS + 128 * SS / 2) for x, y in ((.30, .52), (.44, .66), (.70, .37))])
    cv2.polylines(img, [pts], False, 255, 15 * SS, cv2.LINE_AA)
    m = img.astype(np.float32) / 255
    c.shadow(m, 2, 1.5, .4, (40, 110, 76))
    c.over((255, 252, 244), m)
    c.save("Check")


def movie():
    """「広告を見て つづける」のボタンにのせる、猫の耳がついたテレビ"""
    c = Canvas(128, 128, 1.4, 0)

    def soft(points, round_):
        img = np.zeros(c.x.shape, np.uint8)
        cv2.fillPoly(img, [np.int32([((x + 64) * c.k, (y + 64) * c.k) for x, y in points])], 255, cv2.LINE_AA)
        return np.clip((c.blur(img.astype(np.float32) / 255, round_) - .5) * 9 + .5, 0, 1)
    ears = np.maximum(soft(((-54, 4), (-46, -58), (-6, -20)), 4), soft(((54, 4), (46, -58), (6, -20)), 4))
    shell = np.maximum(ears, c.cut(c.box(0, 14, 116, 88, 30)))
    c.shadow(shell, 3, 3, .3, (40, 70, 110))
    c.puff(shell, CREAM, 18, .5)
    screen = c.cut(c.box(0, 14, 86, 60, 18))
    c.puff(screen, STRAWBERRY, 16, .7)
    play = soft(((-14, -6), (-14, 34), (22, 14)), 3.4)
    c.shadow(play, 2, 1.5, .4, (150, 30, 60))
    c.over((255, 252, 244), play)
    c.save("Movie")


def medal(name, colors, edge, ribbon, gloss=.9):
    """タイムアタックのメダル。クッキーのようにふちが波打つ丸に肉球、下にリボン"""
    c = Canvas(192, 192, 1.4, 0)

    def soft(points, round_=3.):
        img = np.zeros(c.x.shape, np.uint8)
        cv2.fillPoly(img, [np.int32([((x + 96) * c.k, (y + 96) * c.k) for x, y in points])], 255, cv2.LINE_AA)
        return np.clip((c.blur(img.astype(np.float32) / 255, round_) - .5) * 9 + .5, 0, 1)
    for side in (-1, 1):
        tail = soft([(side * x, y) for x, y in ((4, 30), (54, 16), (72, 84), (47, 74), (32, 93))])
        c.shadow(tail, 2, 2, .3)
        c.puff(tail, ribbon, 14, gloss * .7)
    x, y = c.x, c.y + 17
    rad, n = np.hypot(x, y), 13

    def cookie(grow):
        """丸いクリームの粒が並んだ、ふちのふっくらした丸"""
        sdf = rad - 62
        for i in range(n):
            a = 2 * np.pi * (i + .5) / n
            sdf = np.minimum(sdf, np.hypot(x - 59 * np.cos(a), y - 59 * np.sin(a)) - 17)
        return np.clip((c.blur(c.cut(sdf - grow), 1.6) - .5) * 5 + .5, 0, 1)
    rim = cookie(0)
    c.shadow(rim, 4, 4, .34)
    c.over(edge, rim)
    c.puff(cookie(-5), colors, 20, gloss)
    dish = c.cut(rad - 50)
    c.over(tuple(v * .86 for v in colors[1]), dish * .55)                          # まん中の、浅いくぼみ
    c.puff(c.cut(rad - 47), colors, 12, gloss * .4, .7)
    px, py = x / .44, (y + 3) / .44
    pad = np.minimum.reduce([np.hypot(px / 1.10, py - 26) - 31, np.hypot(px + 21, py - 42) - 20, np.hypot(px - 21, py - 42) - 20])
    toes = np.minimum.reduce([np.hypot((px - i) / .82, py - j) - r for i, j, r in ((-52, -6, 18), (-21, -39, 20), (21, -39, 20), (52, -6, 18))])
    paw = np.clip((c.blur((np.minimum(pad, toes) < 0).astype(np.float32), 1.6) - .5) * 7 + .5, 0, 1)
    c.over((255, 255, 255), np.roll(paw, round(2 * c.k), 0) * .6 * gloss)
    c.over(edge, paw * .82)
    if gloss > .5:
        c.shine(np.hypot((x + 34) / 1.6, y + 43) - 6, .85, 1.5)
    c.save(name)


def timer():
    """タイムアタックの、猫の耳がついた置き時計"""
    c = Canvas(192, 192, 1.4, 0)

    def soft(points, round_):
        img = np.zeros(c.x.shape, np.uint8)
        cv2.fillPoly(img, [np.int32([((x + 96) * c.k, (y + 96) * c.k) for x, y in points])], 255, cv2.LINE_AA)
        return np.clip((c.blur(img.astype(np.float32) / 255, round_) - .5) * 9 + .5, 0, 1)
    x, y = c.x, c.y - 8
    ears = np.maximum(soft(((-75, -14), (-64, -86), (-8, -54)), 5), soft(((75, -14), (64, -86), (8, -54)), 5))
    feet = np.maximum(c.cut(np.hypot((x + 42) / 1.25, y - 70) - 12), c.cut(np.hypot((x - 42) / 1.25, y - 70) - 12))
    c.puff(feet, CARAMEL, 10, .5)
    shell = np.maximum(ears, c.cut(np.hypot(x, y) - 76))
    c.shadow(shell, 4, 4, .32)
    c.puff(shell, STRAWBERRY, 24, .9)
    inner = np.maximum(soft(((-63, -34), (-58, -70), (-32, -54)), 4), soft(((63, -34), (58, -70), (32, -54)), 4))
    c.over((255, 206, 206), inner * .9)
    face = c.cut(np.hypot(x, y) - 57)
    c.shadow(face, -2, 2, .25, (150, 30, 60))
    c.puff(face, CREAM, 12, .4)
    part = np.clip(1 - np.maximum(np.maximum(-x, y), np.hypot(x, y) - 47), 0, 1)     # 12 時から 3 時まで。3 分ぶんのケーキのひと切れ
    c.over((255, 190, 178), part * .8)
    for i in range(12):
        a = np.pi / 6 * i
        c.over(BROWN, c.cut(np.hypot(x - 46 * np.sin(a), y + 46 * np.cos(a)) - (4.2 if i % 3 == 0 else 2.2)) * .8)

    def hand(angle, long, wide):
        a = np.radians(angle)
        along = np.clip(x * np.sin(a) - y * np.cos(a), 0, long)
        return c.cut(np.hypot(x - along * np.sin(a), y + along * np.cos(a)) - wide)
    hands = np.maximum(hand(0, 36, 4.6), hand(90, 27, 4.6))
    c.shadow(hands, 2, 1.5, .3)
    c.over(BROWN, hands)
    c.puff(c.cut(np.hypot(x, y) - 9), GOLD, 7, .7)
    c.shine(np.hypot((x + 36) / 1.7, y + 62) - 4.5, .8, 1.5)
    c.save("Timer")


def lock():
    """まだ開いていないタブにつける、ぷっくりした錠前"""
    c = Canvas(128, 128, 1., 0)
    ring = np.abs(np.where(c.y < -14, np.hypot(c.x, c.y + 14), np.abs(c.x)) - 25) - 8
    ring = np.maximum(ring, c.y - 18)
    c.puff(c.cut(ring), GRAY, 8, .5)
    body = c.cut(c.box(0, 24, 92, 70, 24))
    c.shadow(body, 3, 3, .3)
    c.puff(body, GOLD, 26, .8)
    hole = np.minimum(np.hypot(c.x, c.y - 18) - 9, c.box(0, 31, 8, 22, 4))
    c.over((150, 88, 44), c.cut(hole))
    c.save("Lock")


def palm():
    """お手本やアイテムに使う、肉球の手のひら。ねこパンチの長い手（generate_cat_sprites.py Paw）から丸く切り取る"""
    img = Image.open(OUT_DIR / "Paw.png").convert("RGBA").crop((61, 0, 441, 380))
    a = np.asarray(img, np.float32).copy()
    y, x = np.mgrid[0:380, 0:380].astype(np.float32)
    a[..., 3] *= np.clip((1 - np.hypot((x - 190) / 164, (y - 186) / 160)) * 9, 0, 1)
    Image.fromarray(a.astype(np.uint8)).save(OUT / "Palm.png")
    print("Palm 380 380")


def stamp():
    """ログインスタンプ。輪の中に肉球。インクのむらで、押した感じを出す"""
    c = Canvas(200, 200, 1.4, 4)
    ring = np.abs(np.hypot(c.x, c.y) - 88) - 6
    pad = np.minimum.reduce([np.hypot(c.x / 1.10, c.y - 26) - 31, np.hypot(c.x + 21, c.y - 42) - 20, np.hypot(c.x - 21, c.y - 42) - 20])
    toes = np.minimum.reduce([(np.hypot((c.x - x) / .82, c.y - y) - r) for x, y, r in ((-52, -6, 18), (-21, -39, 20), (21, -39, 20), (52, -6, 18))])
    m = c.blur((np.minimum(np.minimum(pad, toes), ring) < 0).astype(np.float32), 2.4)
    m = np.clip((m - .5) * 7 + .5, 0, 1)                                          # 角を丸める
    rng = np.random.default_rng(7)
    grain = c.blur(rng.standard_normal(c.x.shape).astype(np.float32), 1.3)
    cloud = c.blur(rng.standard_normal(c.x.shape).astype(np.float32), 13)
    ink = .90 + .05 * cloud / cloud.std() - .55 * np.clip(grain / grain.std() - 1.75, 0, 1)
    edge = np.clip(1 - c.blur(m, 3.5), 0, 1) * m                                  # ふちにインクがたまって濃い
    c.over((236, 84, 112), m * np.clip(ink, 0, .97))
    c.over((206, 48, 84), edge * .55 * m)
    c.save("Stamp")


def awning(name="Awning", stripe=((255, 158, 172), (250, 128, 148))):
    """タイトルの上に下がる、お店の日よけ。ふちはふっくらした半円"""
    n, wide, h = 11, 112, 560
    c = Canvas(n * wide, h, 1., 0)
    r = wide / 2
    for i in range(n):
        cx = (i - (n - 1) / 2) * wide
        bottom = h / 2 - 30
        m = c.cut(np.maximum(np.maximum(np.abs(c.x - cx) - r + .5, c.y - bottom + r), -1e3)) + c.cut(np.hypot(c.x - cx, c.y - bottom + r) - r + .5) * (c.y >= bottom - r)
        m = np.clip(m, 0, 1)
        c.shadow(m, 12, 9, .30)
    for i in range(n):
        cx = (i - (n - 1) / 2) * wide
        body = c.cut(np.abs(c.x - cx) - r + .5) * (c.y < bottom - r) + c.cut(np.hypot(c.x - cx, c.y - bottom + r) - r + .5) * (c.y >= bottom - r)
        c.puff(np.clip(body, 0, 1), stripe if i % 2 else ((255, 250, 240), (255, 238, 222)), 40, .55, .8)
        c.shine(c.box(cx - 26, bottom - 62, 9, 46, 4.5), .55, 1.5)
    c.save(name)


SLICED = {
    "ButtonPink": lambda: button("ButtonPink", ((255, 160, 174), (244, 98, 122))),
    "ButtonGreen": lambda: button("ButtonGreen", GREEN),
    "ButtonCaramel": lambda: button("ButtonCaramel", CARAMEL),
    "ButtonGray": lambda: button("ButtonGray", GRAY),
    "ButtonBlue": lambda: button("ButtonBlue", BLUE),
    "ButtonChoco": lambda: button("ButtonChoco", COCOA),
    "ButtonMilk": lambda: button("ButtonMilk", MILK),
    "TileRose": lambda: tile("TileRose", ROSE, (255, 255, 255)),
    "TileHoney": lambda: tile("TileHoney", HONEY, (255, 255, 255)),
}
OTHERS = {
    "Pause_Button": lambda: round_button("Pause_Button", pause_mark, PINK),
    "Close": lambda: round_button("Close", close_mark, STRAWBERRY),
    "Info": lambda: round_button("Info", info_mark, CARAMEL),
    "MusicOn": lambda: round_button("MusicOn", music_mark, PINK),
    "MusicOff": lambda: round_button("MusicOff", music_mark, GRAY),
    "SoundOn": lambda: round_button("SoundOn", sound_mark, PINK),
    "SoundOff": lambda: round_button("SoundOff", sound_mark, GRAY),
    "VibrationOn": lambda: round_button("VibrationOn", vibration_mark, PINK),
    "VibrationOff": lambda: round_button("VibrationOff", vibration_mark, GRAY),
    "StarOn": lambda: star("StarOn", GOLD, BROWN, .9),
    "StarOff": lambda: star("StarOff", MILK, (196, 168, 148), .3),
    "HeartOn": lambda: heart("HeartOn", ((255, 150, 168), (240, 78, 108)), (150, 46, 66), .9),
    "HeartOff": lambda: heart("HeartOff", MILK, (196, 168, 148), .3),
    "HelpOn": lambda: heart("HelpOn", ((255, 146, 160), (238, 66, 100)), (150, 46, 66), .9, (255, 248, 238)),
    "HelpOff": lambda: heart("HelpOff", MILK, (196, 168, 148), .3, (206, 182, 164)),
    "MedalGold": lambda: medal("MedalGold", GOLD, (168, 96, 26), STRAWBERRY),
    "MedalSilver": lambda: medal("MedalSilver", ((250, 252, 255), (184, 198, 218)), (104, 116, 142), BLUE),
    "MedalBronze": lambda: medal("MedalBronze", ((250, 196, 150), (204, 124, 76)), (122, 62, 34), GREEN),
    "MedalOff": lambda: medal("MedalOff", MILK, (196, 168, 148), MILK, .3),
    "Timer": timer,
    "Check": check,
    "Lock": lock,
    "Movie": movie,
    "Palm": palm,
    "Stamp": stamp,
    "Awning": awning,
    # お店ごとの日よけ（Resources/Shops。選んだお店の分だけを読みこむ）
    "AwningSea": lambda: awning("../../Resources/Shops/AwningSea", ((142, 210, 240), (92, 178, 224))),
    "AwningCastle": lambda: awning("../../Resources/Shops/AwningCastle", ((200, 176, 244), (164, 134, 226))),
    "AwningForest": lambda: awning("../../Resources/Shops/AwningForest", ((255, 218, 118), (250, 190, 74))),
    "AwningSnow": lambda: awning("../../Resources/Shops/AwningSnow", ((158, 220, 200), (104, 188, 164))),
    "AwningChoco": lambda: awning("../../Resources/Shops/AwningChoco", ((172, 112, 84), (126, 74, 52))),
    "BubbleTail": lambda: puffs("BubbleTail", ((16, -22, 21), (-16, 16, 14)), 80, 90, CREAM),
    "WishTail": lambda: puffs("WishTail", ((14, -8, 15), (-16, 8, 9)), 60, 50, ROSE),
}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    only = sys.argv[1:]
    for name in CARDS:
        if not only or name in only:
            card(name)
    for name, draw in {**SLICED, **OTHERS}.items():
        if not only or name in only:
            draw()


if __name__ == "__main__":
    main()
