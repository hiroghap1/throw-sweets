"""店内の絵（Backdrop.png）から、夕方と夜を作る。実行: python3 ArtSource/scripts/generate_backdrop_times.py

奥のケーキは主役なので、どの時間でも明るいまま残す。
"""
from pathlib import Path

import cv2
import numpy as np

from generate_ground_fx import OUT

SRC = OUT / "Backdrop.png"
MASK = Path(__file__).resolve().parent.parent / "Environment" / "BackCake_mask.png"
MASK_AT = (584, 481)
K = 1882 / 548                                                                   # 下の座標は、幅 548 の縮小版で測ったもの


def field(shape):
    h, w = shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(np.float32) / K
    return x, y


def cake_mask(img):
    """奥のケーキと皿。マスクは、絵の MASK_AT から始まる範囲を切り出して foreground_mask.swift（macOS の切り抜き）で作ったもの"""
    part = cv2.imread(str(MASK), cv2.IMREAD_GRAYSCALE).astype(np.float32) / 255
    m = np.zeros(img.shape[:2], np.float32)
    x, y = MASK_AT
    m[y:y + part.shape[0], x:x + part.shape[1]] = part
    return m[..., None]


def glow(x, y, cx, cy, r):
    return np.exp(-((x - cx) ** 2 + (y - cy) ** 2) / (r * r))[..., None]


def window(img, x, y):
    """窓の外の明るいところ（0〜1）"""
    f = img.astype(np.float32) / 255
    bright = np.clip((f.min(2) - .52) / .25, 0, 1)
    area = np.clip((x - 372) / 14, 0, 1) * np.clip((238 - y) / 20, 0, 1)
    return cv2.GaussianBlur(bright * area, (0, 0), 3)[..., None]


def finish(name, img, cake, base):
    out = (np.clip(img * (1 - cake) + base * cake, 0, 1) * 255 + .5).astype(np.uint8)
    if name:
        cv2.imwrite(str(OUT / f"Backdrop_{name}.png"), out)
    cut_cake(name, out, cake)


# 奥のケーキだけの切り抜き（縮小版の座標で 左, 上, 右, 下）。クロスの上に重ねる。Phase1SceneSetup.cs の CakeRect と合わせる
CAKE = (196, 160, 354, 300)


def cut_cake(name, img, cake):
    """ケーキと皿と、皿の下の影"""
    l, t, r_, b = (round(v * K) for v in CAKE)
    m = cake[..., 0]
    y = (np.arange(m.shape[0], dtype=np.float32) / K)[:, None]
    low = np.where(y > 262, m, 0).astype(np.float32)                              # 皿のあたりだけが影を落とす
    shadow = cv2.GaussianBlur(np.roll(low, round(3.2 * K), 0), (0, 0), 3.0 * K) * .55
    a = np.clip(m + shadow * (1 - m), 0, 1)
    k = (m / np.maximum(a, 1e-4))[..., None]
    # 切り口の外側の画素に、まわりの色（白い机）が混ざらないよう、ケーキの色を外へ広げておく
    solid = (m > .92).astype(np.float32)[..., None]
    f, wide, fill = img.astype(np.float32), solid, img.astype(np.float32) * solid
    for _ in range(3):
        fill, wide = cv2.GaussianBlur(fill, (0, 0), 3), cv2.GaussianBlur(wide, (0, 0), 3)[..., None]
        edge = np.where(solid > 0, f, fill / np.maximum(wide, 1e-3))
        fill, wide = edge * np.minimum(wide * 50, 1), np.minimum(wide * 50, 1)
    rgb_ = edge * k + np.array([52, 62, 104], np.float32) * (1 - k)
    out = np.dstack([rgb_, a * 255])[t:b, l:r_]
    cv2.imwrite(str(OUT / f"BackCake{'_' + name if name else ''}.png"), np.clip(out + .5, 0, 255).astype(np.uint8))


def rgb(r, g, b):
    return np.array([b, g, r], np.float32) / 255


def main():
    src = cv2.imread(str(SRC))
    f = src.astype(np.float32) / 255
    x, y = field(src.shape)
    cake, win = cake_mask(src), window(src, x, y)
    lum = f.mean(2, keepdims=True)
    lamps = glow(x, y, 351, 130, 26) + .8 * glow(x, y, 351, 32, 30)
    case = glow(x, y, 104, 205, 70)

    finish("", f, cake, f)

    # 夕方: 窓はオレンジからピンクへ。室内は桃色がかる
    t = np.clip(y / 238, 0, 1)[..., None]
    sky = rgb(255, 150, 130) * (1 - t) + rgb(255, 206, 128) * t
    e = f * rgb(255, 214, 206) + (1 - lum) * rgb(70, 26, 60) * .30
    e = e * (1 - win * .85) + sky * win * .85
    e += glow(x, y, 440, 140, 120) * rgb(255, 130, 70) * .20 + lamps * rgb(255, 190, 110) * .28
    finish("Evening", e, cake, f * rgb(255, 238, 232))

    # 夜: 青むらさきに沈め、あかりだけ暖かく
    sky = rgb(38, 44, 104) * (1 - t) + rgb(92, 84, 160) * t
    n = f ** 1.10 * rgb(150, 138, 205) + (1 - lum) * rgb(30, 26, 80) * .35
    n = n * (1 - win) + sky * win
    rng = np.random.default_rng(3)
    for _ in range(26):                                                           # 窓の外の星
        sx, sy = rng.uniform(392, 500), rng.uniform(4, 170)
        r = rng.uniform(.7, 1.5)
        n += np.exp(-((x - sx) ** 2 + (y - sy) ** 2) / (r * r))[..., None] * win * rgb(255, 246, 214) * 1.1
    warm = np.clip(lamps * 1.25 + case * .55, 0, 1.4)
    n += f * warm * rgb(255, 196, 120) * .62 + lamps * rgb(255, 180, 96) * .34
    # 壁の電飾: 細いひもと、色つきの小さなあかり（奥のケーキより後ろ）
    colors = [rgb(255, 214, 130), rgb(255, 160, 176), rgb(170, 236, 206), rgb(188, 196, 255)]
    i = 0
    for x0, x1, y0, y1, sag in ((52, 208, 104, 112, 26), (208, 384, 112, 100, 28)):
        t = np.clip((x - x0) / (x1 - x0), 0, 1)
        cord = y0 + (y1 - y0) * t + sag * 4 * t * (1 - t)
        on = ((x >= x0) & (x < x1))[..., None]
        n = n * (1 - on * np.clip(1.1 - np.abs(y - cord) * 1.6, 0, 1)[..., None] * .55)
        for k in np.arange(.06, 1, .105):
            bx, by, c = x0 + (x1 - x0) * k, y0 + (y1 - y0) * k + sag * 4 * k * (1 - k) + 4.2, colors[i % 4]
            i += 1
            d = np.hypot((x - bx) * 1.18, y - by)[..., None]
            n = n * (1 - np.clip(3.1 - d, 0, 1)) + (c * .55 + .45) * np.clip(3.1 - d, 0, 1)
            n += c * (np.exp(-(d / 9) ** 2) * .34)
    finish("Night", n, cake, f * rgb(244, 232, 246))


if __name__ == "__main__":
    main()
