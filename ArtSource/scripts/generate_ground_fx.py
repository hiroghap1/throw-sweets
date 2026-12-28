"""カウンター上に描く影、発射ライン、弾道ガイドと、合成のキラキラのテクスチャ。実行: python3 ArtSource/scripts/generate_ground_fx.py"""
from pathlib import Path

import cv2
import numpy as np

OUT = Path(__file__).resolve().parent.parent.parent / "PoittoSweets" / "Assets" / "Textures" / "Environment"


def rgba(rgb, a):
    rgb = np.broadcast_to(np.asarray(rgb, np.float32), a.shape + (3,))
    return np.dstack([rgb[..., ::-1], a * 255]).clip(0, 255).astype(np.uint8)


def make_shadow(n=256):
    """接地部だけ濃く、外へふわっと消える影"""
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    r = np.hypot(x, y)
    fade = np.clip((1 - r) / 0.55, 0, 1)
    fade = fade * fade * (3 - 2 * fade)
    cv2.imwrite(str(OUT / "SoftShadow.png"), rgba((112, 62, 34), fade * 0.74))


def make_line(h=128, w=8):
    """発射ライン: 芯 + 明るいハイライト + 淡い光（モックの断面を再現）"""
    v = np.abs(np.arange(h) / (h - 1) * 2 - 1)
    t = np.arange(h) / (h - 1)
    core = np.clip((0.30 - v) / 0.05, 0, 1)
    glow = np.exp(-(v / 0.48) ** 2) * 0.38 * np.clip((1 - v) / 0.3, 0, 1)
    hi = np.exp(-((t - 0.42) / 0.05) ** 2)
    rgb = np.array([252, 108, 98]) * (1 - hi[:, None] * 0.55) + np.array([255, 190, 180]) * hi[:, None] * 0.55
    a = np.maximum(core * 0.96, glow)
    cv2.imwrite(str(OUT / "LaunchLine.png"), rgba(np.repeat(rgb[:, None], w, 1), np.repeat(a[:, None], w, 1)))


def glow_profile(d, core, soft, spread):
    """白い芯と、ピンクのにじみ。d は芯の中心からの距離（0〜1）"""
    white = np.clip((core - d) / soft + .5, 0, 1)
    halo = np.exp(-(np.maximum(d - core, 0) / spread) ** 2) * 0.55 * np.clip((1 - d) / 0.25, 0, 1)
    a = np.maximum(white, halo)
    k = np.clip(white / np.maximum(a, 1e-4), 0, 1)[..., None]
    return np.array([255, 253, 248]) * k + np.array([255, 176, 160]) * (1 - k), a


def make_guide(n=128):
    """弾道ガイド: 丸い点と、着地リングの断面（縦方向）"""
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    cv2.imwrite(str(OUT / "GuideGlow.png"), rgba(*glow_profile(np.hypot(x, y), 0.55, 0.08, 0.26)))
    d = np.repeat(np.abs(np.arange(n) / (n - 1) * 2 - 1)[:, None], 8, 1)
    cv2.imwrite(str(OUT / "GuideRing.png"), rgba(*glow_profile(d, 0.24, 0.12, 0.38)))


def make_effects(n=128):
    """合成のキラキラ: 角の丸い星、光の粒、広がる光の輪（色は Unity 側で付ける）"""
    fx = OUT.parent / "Effects"
    drifters(fx)
    fx.mkdir(exist_ok=True)
    k = 8
    t = np.radians(np.arange(10) * 36 - 90)
    r = np.where(np.arange(10) % 2 == 0, .62, .34) * n * k / 2
    star = np.zeros((n * k, n * k), np.uint8)
    pts = np.stack([n * k / 2 + r * np.cos(t), n * k / 2 + r * np.sin(t)], 1).round().astype(np.int32)
    cv2.fillPoly(star, [pts], 255)
    cv2.polylines(star, [pts], True, 255, int(n * k * .11), cv2.LINE_AA)  # 太い丸線で角を丸める
    star = cv2.resize(star, (n, n), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    halo = cv2.GaussianBlur(star, (0, 0), n * .05) * .45
    cv2.imwrite(str(fx / "Star.png"), rgba((255, 255, 255), np.maximum(star, halo)))
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    d = np.hypot(x, y)
    fade = np.clip((1 - d) / .2, 0, 1)
    cv2.imwrite(str(fx / "Glow.png"), rgba((255, 255, 255), np.maximum(np.clip((.45 - d) / .1 + .5, 0, 1), np.exp(-(d / .55) ** 2) * .6) * fade))
    cv2.imwrite(str(fx / "Flash.png"), rgba((255, 255, 255), (np.exp(-((d - .72) / .07) ** 2) * .9 + np.exp(-(d / .5) ** 2) * .35) * fade))


def drifters(fx):
    """お店の中をただようもの: 桜の花びらと、海辺のあわ、森の葉っぱ、雪の結晶、ショコラ工房のハート"""
    n = 128
    y, x = (np.mgrid[0:n, 0:n].astype(np.float32) + .5) / n * 2 - 1
    d = np.minimum(np.hypot(x / .52, (y - .12) / .80), 9)                          # 花びら: 細長い丸に、先の切れこみ
    a = np.clip((.95 - d) * 14, 0, 1) * np.clip((np.hypot(x / .9, (y + .84) / 1.0) - .24) * 14, 0, 1)
    k = np.clip((y + .8) / 1.6, 0, 1)[..., None]
    petal = np.array([255, 226, 236], np.float32) * (1 - k) + np.array([250, 158, 188], np.float32) * k
    cv2.imwrite(str(fx / "Petal.png"), rgba(petal, a))
    half = .50 * np.clip(1 - np.abs((y - .10) / .86) ** 2.2, 0, 1) ** .8           # 葉っぱ: 先のとがった丸に、まん中のすじ
    a = np.clip((half - np.abs(x)) * 30, 0, 1)
    leaf = np.array([196, 230, 132], np.float32) * (1 - k) + np.array([122, 190, 96], np.float32) * k
    leaf = leaf * (1 - .10 * (x > 0)[..., None])
    vein = np.maximum(np.exp(-(x / .035) ** 2), np.exp(-(((np.abs(x) * .8 + y) * 3.2 % 1 - .5) / .09) ** 2) * .5)[..., None]
    leaf = leaf + (np.array([236, 250, 200], np.float32) - leaf) * vein * .75
    cv2.imwrite(str(fx / "Leaf.png"), rgba(leaf, a))
    t = np.linspace(0, 2 * np.pi, 200)                                           # ハート: ぷっくりした桃色に、左上のつや
    pts = np.stack([n * 4 * (.5 + np.sin(t) ** 3 * .36), n * 4 * (.47 - (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 16 * .36)], 1).round().astype(np.int32)
    big = np.zeros((n * 4, n * 4), np.uint8)
    cv2.fillPoly(big, [pts], 255)
    cv2.polylines(big, [pts], True, 255, int(n * .36), cv2.LINE_AA)               # 太い線で角を丸める
    a = cv2.resize(big, (n, n), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    puff = np.clip(cv2.distanceTransform((a > .5).astype(np.uint8), cv2.DIST_L2, 5) / (n * .16), 0, 1)[..., None]
    pink = np.array([246, 118, 146], np.float32) * (1 - puff) + np.array([255, 170, 188], np.float32) * puff
    shine = np.exp(-(((x + .34) * .8 + (y + .36) * .6) / .20) ** 2 - ((-(x + .34) * .6 + (y + .36) * .8) / .09) ** 2)[..., None]
    cv2.imwrite(str(fx / "Heart.png"), rgba(pink + (255 - pink) * shine * .9, a))
    r, th = np.hypot(x, y), np.arctan2(y, x)                                      # 雪の結晶: 6 本の枝を 1 本に重ねて描く
    th = np.abs((th + np.pi / 6) % (np.pi / 3) - np.pi / 6)
    u, v = r * np.cos(th), r * np.sin(th)
    def arm(ax, ay, bx, by, w):
        t = np.clip(((u - ax) * (bx - ax) + (v - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
        return np.hypot(u - ax - (bx - ax) * t, v - ay - (by - ay) * t) - w
    f = np.minimum.reduce([arm(0, 0, .74, 0, .062), arm(.36, 0, .54, .20, .052), arm(.56, 0, .68, .13, .046), r - .15])
    a = np.maximum(np.clip(.5 - f * n / 2, 0, 1), np.exp(-(np.maximum(f, 0) / .10) ** 2) * .40) * np.clip((1 - r) * 10, 0, 1)
    cv2.imwrite(str(fx / "Snow.png"), rgba((255, 255, 255), a))
    r = np.hypot(x, y)
    rim = np.exp(-((r - .82) / .07) ** 2) * .85 + np.clip((.82 - r) * 30, 0, 1) * (.10 + .30 * np.clip(r / .82, 0, 1) ** 4)
    shine = np.exp(-(((x + .36) / .16) ** 2 + ((y + .40) / .11) ** 2)) + .5 * np.exp(-(((x - .42) / .10) ** 2 + ((y - .44) / .08) ** 2))
    a = np.clip(rim + shine, 0, 1) * np.clip((1 - r) * 12, 0, 1)
    bubble = np.array([206, 240, 255], np.float32) * (1 - np.clip(shine, 0, 1))[..., None] + 255 * np.clip(shine, 0, 1)[..., None]
    cv2.imwrite(str(fx / "Bubble.png"), rgba(bubble, a))


if __name__ == "__main__":
    make_effects()
    make_guide()
    make_shadow()
    make_line()
