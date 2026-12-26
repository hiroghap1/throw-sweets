"""カウンターに敷くテーブルクロス（10 ステージごとに 1 種類）と、発射ラインのリボン。
実行: python3 ArtSource/scripts/generate_cloth.py [名前]

クロスは、奥の端（End）と、手前へくり返す部分（Tile）の 2 枚に分けて描く。
長さはワールドの単位（m）。Phase1SceneSetup.cs の Cloth* と合わせる。
"""
import sys

import cv2
import numpy as np

from generate_ground_fx import OUT, rgba

W = 4.6                                                                          # 幅
TILE = 2.3                                                                       # くり返す部分の長さ
END = 1.15                                                                       # 奥の端の長さ
PX = 2048 / W
LACE = .23                                                                       # レースの山 1 つの幅
CHECK = .23                                                                      # 格子の 1 マス

# 薄い色、濃い色、レース、縫い目、模様
CLOTHS = {
    "Pink": ((253, 226, 218), (243, 180, 182), (255, 250, 244), (255, 246, 240), "gingham"),
    "Mint": ((214, 236, 220), (150, 208, 184), (255, 251, 244), (250, 255, 250), "dots"),
    "Night": ((206, 200, 236), (150, 144, 208), (250, 246, 255), (246, 242, 255), "stars"),
}


def smooth(sdf, soft=1.):
    """中が負の距離（m）→ 0〜1。境目を 1 画素でなめらかに"""
    return np.clip(.5 - sdf * PX / soft, 0, 1)


def mix(a, b, k):
    return a * (1 - k[..., None]) + np.asarray(b, np.float32) * k[..., None]


def star(x, y, r):
    """角の丸い 5 つ角の星"""
    a = (np.arctan2(x, -y) + np.pi / 5) % (2 * np.pi / 5) - np.pi / 5
    d = np.hypot(x, y)
    px, py = np.abs(d * np.sin(a)), d * np.cos(a)
    ox, oy = 0., r                                                               # 外の角と、内の角を結ぶ線
    ix, iy = r * .52 * np.sin(np.pi / 5), r * .52 * np.cos(np.pi / 5)
    ex, ey = ix - ox, iy - oy
    t = np.clip(((px - ox) * ex + (py - oy) * ey) / (ex * ex + ey * ey), 0, 1)
    side = np.sign(ex * (py - oy) - ey * (px - ox))
    return np.hypot(px - ox - ex * t, py - oy - ey * t) * side - r * .16


def grid(x, y, pitch):
    """たがいちがいに並べたときの、いちばん近い中心からのずれ"""
    row = np.floor(y / pitch)
    ox = x + (row % 2) * pitch
    return (ox + pitch) % (2 * pitch) - pitch, y - (row + .5) * pitch


def draw(name, length, start):
    light, dark, lace, stitch, kind = CLOTHS[name]
    h = round(length * PX)
    s = start + (np.arange(h, dtype=np.float32) + .5)[:, None] / PX                # 奥の端からの距離
    x = ((np.arange(2048, dtype=np.float32) + .5) / PX - W / 2)[None, :]
    s, x = np.broadcast_arrays(s, x)
    rgb = np.broadcast_to(np.asarray(light, np.float32), s.shape + (3,)).copy()

    if kind == "gingham":
        soft = .012
        tri = lambda v: np.abs((v / CHECK) % 2 - 1)                                # 0〜1〜0
        band = lambda v: np.clip((tri(v) - .5) * CHECK / soft + .5, 0, 1)
        rgb = mix(rgb, dark, (band(x + CHECK / 2) + band(s)) * .5)
    elif kind == "dots":
        dx, dy = grid(x, s, TILE / 10)
        rgb = mix(rgb, dark, smooth(np.hypot(dx, dy) - .058) * .75)
    else:
        y = s + TILE / 12                                                          # 奥の端で、星が半分に切れないように
        dx, dy = grid(x, y, TILE / 6)
        rgb = mix(rgb, (255, 236, 176), smooth(star(dx, dy, .085)) * .92)
        ex, ey = grid(x + TILE / 6, y, TILE / 6)
        rgb = mix(rgb, dark, smooth(np.hypot(ex, ey) - .03) * .7)

    # 織り目と、ゆるやかな布のうねり
    weave = np.sin(x * 2 * np.pi * 2048 / W / 8) * np.sin(s * 2 * np.pi * 1024 / TILE / 8)
    wave = np.sin(x * 2 * np.pi * 2 / W + .7) * np.cos(s * 2 * np.pi / TILE) + .6 * np.sin(x * 2 * np.pi * 3 / W + 2 * np.pi * s / TILE)
    rgb *= (1 + weave * .012 + wave * .012)[..., None]

    # 布のふち（角は丸く）→ レースの山 → 落ちる影
    inset = LACE * .62
    def box(margin, r):
        dx = np.abs(x) - (W / 2 - margin - r)
        dy = margin + r - s
        return np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - r
    body = box(inset, .10)
    along_x = (x + W / 2) % LACE - LACE / 2
    along_s = s % LACE - LACE / 2
    side = np.hypot(np.abs(x) - (W / 2 - inset), along_s)
    top = np.hypot(s - inset, along_x)
    knot = np.minimum(side, top)
    scallop = knot - LACE * .53
    outer = np.minimum(scallop, body)

    dark_edge = np.asarray(dark, np.float32) * .86
    lace_rgb = np.broadcast_to(np.asarray(lace, np.float32), s.shape + (3,)).copy()
    lace_rgb = mix(lace_rgb, dark_edge, np.clip(1 - np.abs(scallop + .010) / .010, 0, 1) * .18)
    holes = smooth(np.abs(knot - LACE * .33) - .010) * (np.abs(np.arctan2(along_s, along_x)) >= 0)
    lace_rgb = mix(lace_rgb, dark_edge, smooth(knot - .030) * .55 + holes * .16)
    k = smooth(body)
    lace_rgb *= (1 - .10 * np.exp(-np.maximum(body, 0) / .02))[..., None]          # 布の下からのぞくところは、少し暗く
    out = lace_rgb * (1 - k[..., None]) + rgb * k[..., None]

    # ふちの折り返しと、縫い目
    out = mix(out, dark, smooth(np.abs(body + .035) - .035) * k * .55)
    t = np.where(s - inset < W / 2 - inset - np.abs(x), x, s)
    dash = np.clip((np.abs((t / (LACE / 4)) % 1 - .5) - .16) * 14, 0, 1)
    out = mix(out, stitch, smooth(np.abs(body + .095) - .008) * (1 - dash) * .95)

    a = smooth(outer)
    shadow = np.exp(-(np.maximum(outer, 0) / .035) ** 2) * .34
    alpha = np.maximum(a, shadow * (1 - a))
    out = out * a[..., None] + np.array([120, 74, 52], np.float32) * (1 - a[..., None])
    return rgba(out, alpha)


def ribbon():
    """発射ライン: ぷっくりしたリボンと、白い縫い目。横にくり返す"""
    h, w = 128, 128
    t = (np.arange(h) + .5)[:, None] / h * 2 - 1
    u = (np.arange(w) + .5)[None, :] / w
    t, u = np.broadcast_arrays(t, u)
    half = .56 + .035 * np.cos(u * 2 * np.pi * 4)                                  # ふちの小さな波
    body = np.clip((half - np.abs(t)) * h / 2 + .5, 0, 1)
    k = t / .56
    rgb = np.zeros((h, w, 3), np.float32) + np.array([250, 104, 122], np.float32)
    rgb = mix(rgb, (255, 176, 184), np.clip(np.exp(-((k + .38) / .26) ** 2), 0, 1) * .75)
    rgb = mix(rgb, (206, 58, 88), np.clip((k - .35) / .65, 0, 1) * .55)
    dash = np.clip((.27 - np.abs((u * 4) % 1 - .5)) * 32 + .5, 0, 1)
    for y in (-.66, .66):
        rgb = mix(rgb, (255, 244, 240), np.clip((.075 - np.abs(k - y)) * 22 + .5, 0, 1) * dash * .92)
    shadow = np.exp(-(np.maximum(np.abs(t - .07) - .5, 0) / .16) ** 2) * .42 * np.clip((1 - np.abs(t)) / .2, 0, 1)
    a = np.maximum(body, shadow * (1 - body))
    rgb = rgb * body[..., None] + np.array([150, 70, 60], np.float32) * (1 - body[..., None])
    cv2.imwrite(str(OUT / "LaunchLine.png"), rgba(rgb, a))


if __name__ == "__main__":
    only = sys.argv[1:]
    for n in CLOTHS:
        if only and n not in only:
            continue
        cv2.imwrite(str(OUT / f"Cloth{n}_End.png"), draw(n, END, 0))
        cv2.imwrite(str(OUT / f"Cloth{n}_Tile.png"), draw(n, TILE, END))
        print(n)
    if not only or "Ribbon" in only:
        ribbon()
