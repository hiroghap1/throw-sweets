"""ピンクのカップケーキを高解像度で描き起こす（モックの絵は幅 80px しかなく、大きく映すとぼやけるため）。

実行: python3 ArtSource/scripts/generate_cupcake_sprite.py
形を数式で定義してレイマーチで陰影を付け、顔はほかのお菓子と同じ描き方で重ねる。
"""
import cv2
import numpy as np
from scipy.interpolate import PchipInterpolator

from generate_sweet_sprites import OUT, blush, draw, paint_eyes, to_cell

W, H, SS = 1000, 1120, 2          # 仕上がり画素と、描画時の倍率
SCALE = 420                       # カップの半径 1 が何画素か
PITCH = np.radians(12)            # 少し上から見下ろす
PLEATS, LOBES = 26, 10
BASE = .90                        # カップの底を画面のどの高さに置くか


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


CUP = PchipInterpolator([-.1, 0, .06, .16, .34, .58, .86, 1.1], [.50, .66, .765, .86, .955, 1.0, 1.0, 1.0])
CREAM = PchipInterpolator([-.2, 0, .08, .20, .34, .45, .53, .60, .70, .82, .92, 1.0, 1.2],
                          [.62, .74, .82, .845, .80, .68, .50, .375, .285, .19, .11, .03, .001])
CREAM_Y, CREAM_H = 1.20, .98


def pleat(x, z):
    """カップのひだ。顔のある正面は浅く、横へ回るほど深い"""
    th = np.arctan2(z, x)
    front = np.exp(-((th - np.pi / 2) / .62) ** 2)
    return np.cos(PLEATS * th), 1 - .80 * front


def cup(x, y, z):
    r = np.hypot(x, z)
    c, k = pleat(x, z)
    body = CUP(np.clip(y, -.1, 1.1)).astype(np.float32) + .017 * k * c * np.clip(y / .5, .1, 1)
    top = .90 + .022 * c * np.maximum(k, .5)
    return smax(smax((r - body) * .75, y - top, .03), -y, .10)


def smax(a, b, k):
    return -smin(-a, -b, k)


def dome(x, y, z):
    # つぶれた球の下側をふくらませ、カップのふちへぽってり乗せる
    r = np.hypot(x, z)
    q = np.sqrt((r / 1.015) ** 2 + ((y - .99) / np.where(y > .99, .36, .27)) ** 2)
    return (q - 1) * .26


def lobe(x, y, z):
    """ひだの山 1、谷 0。上へ行くほどねじれる"""
    h = (y - CREAM_Y) / CREAM_H
    phi = np.arctan2(z, x) + .55 * h + .95 * h ** 2
    return np.abs(np.cos(LOBES * phi / 2 + .5)) ** .85, h


def cream(x, y, z):
    l, h = lobe(x, y, z)
    r = np.hypot(x - .05 * np.clip(h, 0, 1) ** 2, z)
    depth = .20 - .06 * np.clip(h, 0, 1)
    R = CREAM(np.clip(h, -.2, 1.2)).astype(np.float32) * (1 - depth + (depth + .03) * l)
    return smax(smax((r - R) * .55, 1.14 - y, .08), y - CREAM_Y - .985 * CREAM_H, .03)


def scene(p):
    x, y, z = p
    return np.stack([cup(x, y, z), dome(x, y, z), cream(x, y, z)])


def render():
    w, h = W * SS, H * SS
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    s = SCALE * SS
    sx, sy = (u - w / 2) / s, (h * BASE - v) / s
    c, n = np.cos(PITCH), np.sin(PITCH)
    # 平行投影。視線は前方かつ下向き
    d = np.array([0, -n, -c], np.float32)
    up = np.array([0, c, -n], np.float32)
    o = np.stack([sx, sy * up[1] - 3 * d[1], sy * up[2] - 3 * d[2]]).reshape(3, -1)
    t = np.zeros(o.shape[1], np.float32)
    live = np.arange(o.shape[1])
    hit = np.zeros(o.shape[1], bool)
    for _ in range(150):
        p = o[:, live] + d[:, None] * t[live]
        dist = scene(p).min(0)
        near = dist < .0012
        hit[live[near]] = True
        t[live] += np.where(near, 0, np.maximum(dist, .0008) * .85)
        live = live[~near & (t[live] < 6)]
        if not len(live):
            break
    idx = np.where(hit)[0]
    p = o[:, idx] + d[:, None] * t[idx]
    parts = scene(p)
    kind = parts.argmin(0)
    e = .004
    grad = np.stack([scene(p + e * a[:, None]).min(0) - scene(p - e * a[:, None]).min(0) for a in np.eye(3, dtype=np.float32)])
    N = grad / np.maximum(np.linalg.norm(grad, axis=0), 1e-6)
    x, y, z = p

    def light(v):
        v = np.array(v, float)
        return (N * (v / np.linalg.norm(v))[:, None]).sum(0)
    key, fill, view = light([.55, .95, .75]), light([-.8, .3, .7]), (N * -d[:, None]).sum(0)
    half = np.array([.55, .95, .75]) / np.linalg.norm([.55, .95, .75]) - d
    spec = lambda k: np.clip(light(half), 0, 1) ** k
    # 遮蔽: 面から少し離れた点がどれだけ物に近いか
    ao = np.ones(len(idx))
    for q, wgt in ((.05, .9), (.12, .7), (.26, .5)):
        ao -= wgt * np.clip(q - scene(p + N * q).min(0), 0, q) / q * .42
    ao = np.clip(ao, .25, 1)
    wrap = np.clip((key + .45) / 1.45, 0, 1)
    lit = .50 + .52 * wrap + .12 * np.clip(fill, 0, 1)

    mix = lambda a, b, k: np.float32(a)[:, None] * (1 - k) + np.float32(b)[:, None] * k     # BGR
    # カップ: こんがりした焼き色。ひだの谷と裾は濃く
    pc, pk = pleat(x, z)
    col = mix([30, 124, 234], [92, 188, 255], np.clip(.42 + .30 * pc * pk * np.clip(y / .6, .1, 1) + .26 * np.clip(y / .92, 0, 1), 0, 1))
    c_cup = col * (.16 + .92 * lit) + 255 * .09 * spec(14) + np.float32([10, 30, 40])[:, None] * np.clip(1 - view, 0, 1) ** 2
    # チョコ
    c_choc = mix([26, 56, 142], [54, 98, 198], np.clip(wrap, 0, 1)) * (.55 + .55 * lit) + 255 * (.14 * spec(8))
    for v, k, a in (([.80, .62, .55], 30, .62), ([-.80, .62, .55], 34, .55), ([-.38, .80, .75], 150, .45), ([.30, .85, .70], 220, .45)):   # 窓と照明の映り込み
        hv = np.array(v) / np.linalg.norm(v) - d
        c_choc = c_choc + np.float32([205, 220, 255])[:, None] * a * np.clip(light(hv), 0, 1) ** k
    # クリーム: 山は白く、谷へ向かって苺色
    l, hh = lobe(x, y, z)
    c_cream = mix([148, 150, 250], [222, 238, 255], np.clip(l ** 1.6 * 1.08 - .45 * np.clip(hh - .62, 0, 1) / .38, 0, 1)) * (.62 + .42 * lit) + 255 * .10 * spec(26)
    c_cream += np.float32([10, 14, 26])[:, None] * np.clip(1 - view, 0, 1) ** 2      # 縁が光を透かす
    rgb = np.choose(kind[None], [c_cup, c_choc, c_cream])
    shade = np.float32([1.35, 1.12, .72])[:, None]                                    # 影は暖色に沈める
    rgb = rgb * ao ** (shade * np.where(kind == 2, .62, 1))
    img = np.zeros((h * w, 3), np.float32)
    mask = np.zeros(h * w, np.float32)
    img[idx], mask[idx] = rgb.T, 1
    img, mask = img.reshape(h, w, 3), mask.reshape(h, w)
    img = cv2.resize(img, (W, H), interpolation=cv2.INTER_AREA)
    mask = cv2.resize(mask, (W, H), interpolation=cv2.INTER_AREA)
    img = img / np.maximum(mask, 1e-3)[..., None]
    return np.clip(img, 0, 255).astype(np.uint8), (mask * 255).astype(np.uint8)


if __name__ == "__main__":
    img, mask = render()
    def at(x, y):
        """カップ正面の点 (x, y) が絵のどこに来るか"""
        z = np.sqrt(1 - x * x)
        return round(W / 2 + SCALE * x), round(H * BASE - SCALE * (y * np.cos(PITCH) - z * np.sin(PITCH)))
    spec = dict(eyes=[(*at(-.38, .47), 50, 59), (*at(.26, .47), 50, 59)], mouth=(*at(-.06, .36), 48, 30),
                cheeks=[(*at(-.54, .30), 40, 27), (*at(.42, .30), 40, 27)], quad=1.6, width=.95, cell=1024)
    bare = blush(img, spec["cheeks"]).astype(np.uint8)
    eyes = paint_eyes(bare, spec)
    no_eyes = dict(spec, eyes=[])
    faces = [draw(eyes, no_eyes, "smile"), draw(bare, spec, "blink"), draw(eyes, no_eyes, "surprised"), draw(bare, spec, "squint")]
    c = [to_cell(f, mask, spec) for f in faces]
    cv2.imwrite(str(OUT / "T04_Cupcake_Pink.png"), np.vstack([np.hstack(c[:2]), np.hstack(c[2:])]))
    print(f"[sprites] T04_Cupcake_Pink  絵の上端 = {spec['top']:.2f}")
