"""カウンターの仕掛けの絵。ぷるぷるのプリン（ぶつけると小さくなる）、ゼンマイのねずみ（左右に走る）、はちみつ（お菓子が止まる）と、そこにいるハチ、
くるくる回るお皿と、そばにいるペンギン。

実行: python3 ArtSource/scripts/generate_obstacle_sprites.py [Pudding] [Mouse] [Bee] [Honey] [Penguin] [Plate]
出力: PoittoSweets/Assets/Textures/Sweets/Pudding.png, Mouse.png, Bee.png, Penguin.png   1024x1024、2x2 の表情（ふつう / 瞬き / びっくり / ギュッ）
      PoittoSweets/Assets/Textures/Sweets/Honey.png   512x512。カウンターに寝かせて貼る水たまり（真上から見た絵）
      PoittoSweets/Assets/Textures/Sweets/PlateTop.png, PlateStand.png, PlateGloss.png   512x512。回る絵 / 回らない台と影 / 回らないつや（真上から見た絵）
形を数式で定義してレイマーチで陰影を付け（カップケーキ・箱・猫と同じ方法）、顔はお菓子と同じ描き方で重ねる。
"""
import sys

import cv2
import numpy as np
from scipy.interpolate import CubicSpline

from generate_sweet_sprites import OUT, blush, draw, paint_eyes, to_cell

W, H, SS = 1000, 1120, 2
PITCH, BASE = np.radians(14), .88


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def smax(a, b, k):
    return -smin(-a, -b, k)


def ell(p, c, r):
    q = np.stack([(p[i] - c[i]) / r[i] for i in range(3)])
    k = np.sqrt((q ** 2).sum(0))
    g = np.sqrt(((q / np.float32(r)[:, None]) ** 2).sum(0))
    return k * (k - 1) / np.maximum(g, 1e-4)


def capsule(p, a, b, r):
    a, b = np.float32(a), np.float32(b)
    d = b - a
    t = np.clip(((p - a[:, None]) * d[:, None]).sum(0) / (d @ d), 0, 1)
    return np.sqrt(((p - a[:, None] - d[:, None] * t) ** 2).sum(0)) - r


def torus(x, y, z, big, small):
    """z 軸まわりの輪"""
    return np.hypot(np.hypot(x, y) - big, z) - small


# ---- プリン ----
def pudding(p):
    """0 = プリン, 1 = カラメル, 2 = クリーム, 3 = さくらんぼ, 4 = 軸"""
    x, y, z = p
    r = np.hypot(x, z)
    side = (r - (1.0 - .25 * np.clip(y / 1.12, -.1, 1.1))) * .96
    body = smax(smax(side, y - 1.10, .16), -y, .16)
    # カラメルは、ふちからたれる
    th = np.arctan2(z, x)
    drip = .84 - .085 * np.cos(6 * th + .5) - .045 * np.cos(9 * th + 2.1) + .05 * np.exp(-((th - np.pi / 2) / .6) ** 2)   # 顔の上は短め
    cap = smax(smax(side - .035, y - 1.145, .15), drip - y, .10)
    h = (y - 1.16) / .34
    swirl = np.abs(np.cos(3.5 * (th + 1.6 * h))) ** .8
    cream = smax(smax((r - .36 * np.sqrt(np.clip(1 - h * .92, .02, 1.1)) * (.86 + .16 * swirl)) * .6, y - 1.47, .05), 1.08 - y, .05)
    cherry = np.sqrt((x - .02) ** 2 + (y - 1.58) ** 2 + z ** 2) - .165
    stem = capsule(p, (.03, 1.70, 0), (.15, 1.95, 0), .020)
    return np.stack([body, cap, cream, cherry, stem])


def pudding_color(part, p, N, view, key):
    x, y, z = p
    col = lambda q: np.float32(q)[:, None]
    k = np.clip(y / 1.0, 0, 1)
    custard = col([112, 200, 255]) * (1 - k) + col([150, 224, 255]) * k
    custard = custard + col([10, 26, 30]) * np.clip(1 - view, 0, 1) ** 1.5      # うすい所は光が透ける
    return [custard, col([22, 66, 150]) + col([26, 50, 70]) * np.clip(key, 0, 1), col([226, 242, 255]), col([70, 44, 226]), col([60, 128, 96])], [(.30, 22), (.75, 40), (.10, 20), (.85, 60), (.1, 10)]


# ---- ゼンマイのねずみ ----
TAIL = CubicSpline(range(5), [(.70, .44, -.45), (1.04, .36, -.42), (1.25, .56, -.38), (1.17, .86, -.34), (1.30, 1.06, -.32)])(np.linspace(0, 4, 19))


def mouse(p):
    """0 = からだ, 1 = 耳の内側, 2 = 鼻, 3 = ゼンマイ, 4 = 車輪, 5 = しっぽ, 6 = 車輪のまん中, 7 = おなか"""
    x, y, z = p
    m = np.stack([np.abs(x), y, z])
    body = ell(p, (0, .78, 0), (.92, .72, .80))
    ear = ell(m, (.70, 1.42, -.12), (.40, .40, .13))
    body = smin(body, ear, .10)
    inner = ell(m, (.70, 1.42, .02), (.275, .275, .055))
    nose = ell(p, (0, .77, .82), (.095, .075, .07))
    # ゼンマイ: 背中の上に立つ、ちょうちょ形の輪
    kx, ky, kz = m[0], y - 1.98, z + .20
    key = np.minimum(torus(kx - .20, ky, kz, .155, .055), capsule(p, (0, 1.35, -.20), (0, 1.98, -.20), .055))
    wx = m[0] - .60
    wheel = np.maximum(np.hypot(y - .20, z - .52) - .20, np.abs(wx) - .10)
    wheel = smax(np.hypot(wx, y - .20) - .215, np.abs(z - .60) - .07, .05)
    hub = ell(m, (.60, .20, .67), (.085, .085, .04))
    tail = np.full(x.shape, 9., np.float32)
    for a, b in zip(TAIL, TAIL[1:]):
        tail = np.minimum(tail, capsule(p, a, b, .055))
    belly = ell(p, (0, .50, .30), (.55, .42, .56))
    return np.stack([body, inner, nose, key, wheel, tail, hub, belly])


def mouse_color(part, p, N, view, key):
    x, y, z = p
    col = lambda q: np.float32(q)[:, None]
    k = np.clip((y - .1) / 1.3, 0, 1)
    fur = col([214, 190, 196]) * (1 - k) + col([240, 220, 224]) * k
    return [fur, col([190, 176, 255]), col([140, 112, 248]), col([84, 200, 255]), col([150, 128, 250]), col([186, 170, 250]), col([228, 244, 255]), col([240, 246, 255])], \
        [(.16, 18), (.10, 12), (.6, 40), (.75, 44), (.30, 26), (.25, 24), (.4, 40), (.1, 12)]


# ---- ハチ ----
def bee(p):
    """0 = からだ, 1 = 羽, 2 = 触角, 3 = 触角の先, 4 = 足"""
    x, y, z = p
    m = np.stack([np.abs(x), y, z])
    body = smin(ell(p, (0, .98, 0), (.78, .66, .68)), ell(p, (0, .46, -.04), (.62, .43, .54)), .20)
    c, s_ = np.cos(.55), np.sin(.55)                                            # 羽は外へひらく
    wx, wy = (m[0] - .98) * c - (y - 1.42) * s_, (m[0] - .98) * s_ + (y - 1.42) * c
    wing = ell(np.stack([wx, wy, z + .30]), (0, 0, 0), (.50, .31, .075))
    feeler = np.minimum(capsule(m, (.20, 1.55, .05), (.30, 1.82, .10), .035), capsule(m, (.30, 1.82, .10), (.44, 1.95, .14), .035))
    tip = np.sqrt((m[0] - .47) ** 2 + (y - 1.98) ** 2 + (z - .15) ** 2) - .095
    foot = ell(m, (.24, .07, .22), (.13, .10, .13))
    return np.stack([body, wing, feeler, tip, foot])


def bee_color(part, p, N, view, key):
    x, y, z = p
    col = lambda q: np.float32(q)[:, None]
    k = np.clip((y - .1) / 1.4, 0, 1)
    fur = col([70, 190, 255]) * (1 - k) + col([110, 218, 255]) * k
    wave = y + .10 * x * x                                                      # しま模様は、おなかに 2 本。まるみに沿って曲げる
    band = np.maximum(np.exp(-((wave - .50) / .085) ** 6), np.exp(-((wave - .20) / .075) ** 6))
    fur = fur * (1 - band) + col([52, 78, 122]) * band
    return [fur, col([255, 246, 236]), col([58, 82, 124]), col([90, 150, 250]), col([58, 82, 124])], [(.18, 18), (.55, 26), (.2, 20), (.6, 40), (.2, 20)]


# ---- ペンギン ----
def penguin(p):
    """0 = からだ, 1 = くちばし, 2 = 足, 3 = マフラー, 4 = ぼうし, 5 = ぽんぽんと、ぼうしのふち"""
    x, y, z = p
    m = np.stack([np.abs(x), y, z])
    body = smin(ell(p, (0, .98, 0), (.76, .68, .68)), ell(p, (0, .50, 0), (.74, .48, .66)), .18)
    c, s_ = np.cos(.75), np.sin(.75)                                            # つばさは、ぱたぱた開く
    wx, wy = (m[0] - .86) * c - (y - .66) * s_, (m[0] - .86) * s_ + (y - .66) * c
    body = smin(body, ell(np.stack([wx, wy, z]), (0, 0, 0), (.36, .17, .20)), .07)
    beak = ell(p, (0, .93, .70), (.135, .080, .13))
    foot = ell(m, (.30, .07, .34), (.22, .10, .24))
    neck = np.hypot(np.hypot(x / 1.08, z) - .64, y - .56 + .05 * z) - .105
    tail = smax(ell(p, (.34, .34, .62), (.13, .24, .09)), .14 - y, .04)
    scarf = np.minimum(neck, tail)
    cap = smax(ell(p, (0, 1.30, -.06), (.62, .50, .58)), 1.40 - y + .10 * z, .05)
    brim = np.hypot(np.hypot(x / 1.05, z + .06) - .55, y - 1.40 - .10 * z) - .080
    pom = np.sqrt(x ** 2 + (y - 1.88) ** 2 + (z + .06) ** 2) - .17
    return np.stack([body, beak, foot, scarf, cap, np.minimum(brim, pom)])


def penguin_color(part, p, N, view, key):
    x, y, z = p
    col = lambda q: np.float32(q)[:, None]
    k = np.clip((y - .1) / 1.4, 0, 1)
    coat = col([196, 140, 96]) * (1 - k) + col([222, 168, 120]) * k
    ax = np.abs(x)
    face = np.minimum(np.hypot((ax - .29) / .40, (y - 1.02) / .37), np.hypot(x / .50, (y - .80) / .30)) - 1   # ハート形の顔
    belly = np.hypot(x / .55, (y - .30) / .42) - 1
    white = np.clip(.5 - np.minimum(face, belly) * 14, 0, 1) * (z > 0)
    coat = coat * (1 - white) + col([250, 250, 255]) * white
    knit = .94 + .06 * np.sin(x * 46) * np.sin(y * 40)
    return [coat, col([70, 178, 255]), col([84, 180, 255]), col([124, 112, 246]) * knit, col([124, 112, 246]) * knit, col([246, 246, 255])], [(.18, 18), (.6, 36), (.35, 24), (.08, 10), (.08, 10), (.05, 10)]


# ---- くるくるお皿 ----
def plate():
    """真上から見たお皿を 3 枚に分ける。模様（回る）、台と影（回らない）、つや（回らない）"""
    n = 1024
    v, u = np.mgrid[0:n, 0:n].astype(np.float32)
    x, y = (u - n / 2) / (n / 2), (n / 2 - v) / (n / 2)
    d, th = np.hypot(x, y), np.arctan2(y, x)
    px = 2 / n
    cover = lambda q: np.clip(.5 - q / px / 1.6, 0, 1)[..., None]
    lay = lambda base, c, a: base * (1 - a) + np.float32(c) * a
    waves = 20
    edge = .835 + .020 * np.abs(np.cos(waves / 2 * th))                                    # ふちはレース形
    rgb = np.ones((n, n, 3), np.float32) * np.float32([252, 250, 255])
    rgb = lay(rgb, [222, 206, 240], np.exp(-((d - edge) / .022) ** 2)[..., None] * .75)
    dots = np.hypot(d - .775, (np.mod(th + np.pi / waves, 2 * np.pi / waves) - np.pi / waves) * .775) - .021
    rgb = lay(rgb, [186, 160, 250], cover(dots))                                           # ふちに、ピンクのつぶ
    rgb = lay(rgb, [150, 206, 250], cover(np.abs(d - .715) - .014))                        # 金色の輪
    wedge = np.cos(6 * th)                                                                  # 12 枚のしま: ミント / クリーム
    aa = np.clip(.5 + wedge * np.maximum(d, .02) / 6 / px / 1.6, 0, 1)[..., None]
    stripe = np.float32([206, 236, 168]) * aa + np.float32([226, 246, 255]) * (1 - aa)
    stripe = stripe * (.93 + .07 * np.clip(d / .7, 0, 1))[..., None]
    rgb = np.where(cover(d - .70) > 0, lay(rgb, stripe, cover(d - .70)), rgb)

    def heart(cx, cy, size, turn):
        c, s_ = np.cos(turn), np.sin(turn)
        hx, hy = ((x - cx) * c + (y - cy) * s_) / size, (-(x - cx) * s_ + (y - cy) * c) / size
        hx, hy = np.abs(hx), hy + .52
        m = .5 * np.maximum(hx + hy, 0)
        q = np.where(hx + hy > 1, np.hypot(hx - .25, hy - .75) - .3536, np.minimum(np.hypot(hx, hy - 1), np.hypot(hx - m, hy - m)) * np.sign(hx - hy))
        return q * size
    for i in range(6):                                                                      # クリーム色のしまに、ハートを 1 つずつ
        a = (i + .5) * np.pi / 3
        rgb = lay(rgb, [150, 122, 250], cover(heart(.53 * np.cos(a), .53 * np.sin(a), .165, a - np.pi / 2) - .012))
    rgb = lay(rgb, [150, 206, 250], cover(d - .165))
    rgb = lay(rgb, [250, 250, 255], cover(d - .140))
    for i in range(5):                                                                      # まん中に花
        a = i * 2 * np.pi / 5
        rgb = lay(rgb, [170, 140, 250], cover(np.hypot(x - .060 * np.cos(a), y - .060 * np.sin(a)) - .046))
    rgb = lay(rgb, [120, 214, 255], cover(d - .032))
    save(np.dstack([np.clip(rgb, 0, 255), cover(d - edge)[..., 0] * 255]), "PlateTop")

    # 台: 同じ大きさの、こい色の円を下に重ねると、手前にだけ厚みが見える。まわりに、やわらかい影
    side = cover(d - .845)[..., 0]
    shade = np.clip((.985 - np.hypot(x, y + .03)) / .17, 0, 1) ** 1.6 * .40
    k = np.clip((x + 1) / 2, 0, 1)[..., None]
    body = np.float32([196, 150, 226]) * (1 - k) + np.float32([222, 186, 246]) * k
    a = side + shade * (1 - side)
    out = (body * side[..., None] + np.float32([84, 62, 120]) * (shade * (1 - side))[..., None]) / np.maximum(a, 1e-3)[..., None]
    save(np.dstack([out, a * 255]), "PlateStand")

    # つや: 右上からの光。奥のふちが明るく、手前はほんのり暗い
    inside = cover(d - .84)[..., 0]
    lit = (x * .5 + y * .86)
    rim = np.exp(-((d - .80) / .028) ** 2)
    gloss = .75 * rim * np.clip(lit * 1.3 - .25, 0, 1) + .55 * np.exp(-((d - .60) / .045) ** 4) * np.exp(-((th - 1.05) / .33) ** 4) + .45 * np.exp(-((d - .60) / .04) ** 4) * np.exp(-((th - 1.62) / .08) ** 4)
    dark = (.26 * rim + .10) * np.clip(-lit * 1.2 - .1, 0, 1)
    a = np.clip(gloss + dark, 0, 1)
    tint = (np.float32([255, 255, 255]) * gloss[..., None] + np.float32([120, 84, 150]) * dark[..., None]) / np.maximum(gloss + dark, 1e-3)[..., None]
    save(np.dstack([tint, a * inside * 255]), "PlateGloss")


def save(img, name):
    cv2.imwrite(str(OUT / f"{name}.png"), np.clip(cv2.resize(img.astype(np.float32), (512, 512), interpolation=cv2.INTER_AREA), 0, 255).astype(np.uint8))
    print(f"[sprites] {name}")


# ---- はちみつの水たまり ----
def honey():
    """真上から見た水たまり。ふちが丸くもり上がった、とろりとした液体。画面では縦が半分ほどにつぶれて見える"""
    n = 1024
    v, u = np.mgrid[0:n, 0:n].astype(np.float32)
    x, y = (u - n / 2) / (n / 2), (n / 2 - v) / (n / 2)
    th = np.arctan2(y, x)
    edge = .74 + .055 * np.cos(3 * th + .6) + .045 * np.cos(5 * th + 2.0) + .022 * np.cos(8 * th + .9)
    d = np.hypot(x, y) - edge
    for cx, cy, r in ((-.86, -.42, .085), (.80, .60, .070), (.90, -.34, .045)):   # はねた しずく
        d = np.minimum(d, np.hypot(x - cx, y - cy) - r)
    a = np.clip(.5 - d * n / 2 / 2.5, 0, 1)
    inside = np.clip(-d, 0, None)
    h = np.sqrt(np.clip(1 - (1 - np.clip(inside / .17, 0, 1)) ** 2, 0, 1)) * .17   # ふちだけ丸い、平らな液体
    h = cv2.GaussianBlur(h, (0, 0), 7) + .012 * np.sin(5 * x + 3 * y) * np.clip(inside / .3, 0, 1)
    gy, gx = np.gradient(h, 2 / n)
    N = np.stack([-gx, gy, np.ones_like(h)])
    N /= np.linalg.norm(N, axis=0)
    unit = lambda q: np.array(q, float) / np.linalg.norm(q)
    light = lambda q: (N * unit(q)[:, None, None]).sum(0)
    deep = np.clip(inside / .42, 0, 1)[..., None]
    rgb = np.float32([44, 150, 246]) * (1 - deep) + np.float32([92, 206, 255]) * deep      # まん中ほど明るい黄色
    rgb = rgb * (.80 + .30 * np.clip(light([.4, .7, .7]), 0, 1))[..., None]
    rim = np.exp(-(inside / .022) ** 2)[..., None]
    rgb = rgb * (1 - .45 * rim) + np.float32([20, 98, 206]) * .45 * rim
    glow = np.clip(-light([.4, .7, 0]), 0, 1)[..., None]                                   # 光が抜けて、手前のふちが明るい
    rgb = rgb + (np.float32([150, 236, 255]) - rgb) * np.clip(glow * 1.3, 0, .8)
    gloss = np.clip(light([.42, .72, .62]), 0, 1) ** 60 + .8 * np.exp(-(((x + .24) / .22) ** 2 + ((y - .36) / .075) ** 2) ** 2) + .7 * np.exp(-(((x + .52) / .055) ** 2 + ((y - .22) / .05) ** 2) ** 2)
    rgb = rgb + (255 - rgb) * np.clip(gloss, 0, .92)[..., None]
    out = np.dstack([np.clip(rgb, 0, 255), a * 245])
    cv2.imwrite(str(OUT / "Honey.png"), cv2.resize(out, (512, 512), interpolation=cv2.INTER_AREA).astype(np.uint8))
    print("[sprites] Honey")


def render(scene, color, scale, pales):
    w, h = W * SS, H * SS
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    s = scale * SS
    sx, sy = (u - w / 2) / s, (h * BASE - v) / s
    c, n = np.cos(PITCH), np.sin(PITCH)
    d = np.array([0, -n, -c], np.float32)
    o = np.stack([sx, sy * c - 3.4 * d[1], -sy * n - 3.4 * d[2]]).reshape(3, -1)
    t = np.zeros(o.shape[1], np.float32)
    live, hit = np.arange(o.shape[1]), np.zeros(o.shape[1], bool)
    for _ in range(150):
        dist = scene(o[:, live] + d[:, None] * t[live]).min(0)
        near = dist < .0012
        hit[live[near]] = True
        t[live] += np.where(near, 0, np.maximum(dist, .0008) * .85)
        live = live[~near & (t[live] < 6.4)]
        if not len(live):
            break
    idx = np.where(hit)[0]
    p = o[:, idx] + d[:, None] * t[idx]
    part = scene(p).argmin(0)
    e = .004
    N = np.stack([scene(p + e * a[:, None]).min(0) - scene(p - e * a[:, None]).min(0) for a in np.eye(3, dtype=np.float32)])
    N /= np.maximum(np.linalg.norm(N, axis=0), 1e-6)
    unit = lambda q: np.array(q, float) / np.linalg.norm(q)
    light = lambda q: (N * unit(q)[:, None]).sum(0)
    key, view = light([.45, .95, .75]), (N * -d[:, None]).sum(0)
    spec = lambda l, k: np.clip((N * unit(unit(l) - d)[:, None]).sum(0), 0, 1) ** k
    ao = np.ones(len(idx))
    for q, k in ((.05, .9), (.12, .7), (.26, .5)):
        ao -= k * np.clip(q - scene(p + N * q).min(0), 0, q) / q * .42
    ao = np.clip(ao, .35, 1)
    lit = .60 + .44 * np.clip((key + .45) / 1.45, 0, 1) + .08 * np.clip(light([-.8, .3, .7]), 0, 1)
    cols, gloss = color(part, p, N, view, key)
    pale = np.isin(part, pales)
    ao = np.where(pale, ao ** .5, ao)                                            # 白い所の影は、くすまないように弱める
    rgb = np.choose(part[None], [np.broadcast_to(q, p.shape) for q in cols]) * np.where(pale, np.maximum(lit, .84), lit) * ao ** np.float32([1.25, 1.0, .66])[:, None]
    shine = np.choose(part, [a * (spec([.45, .95, .75], k) + .45 * spec([-.7, .7, .6], k * 1.4)) for a, k in gloss])
    rgb = rgb + (255 - np.clip(rgb, 0, 255)) * np.clip(shine, 0, 1)
    img, mask = np.zeros((h * w, 3), np.float32), np.zeros(h * w, np.float32)
    img[idx], mask[idx] = rgb.T, 1
    img = cv2.resize(img.reshape(h, w, 3), (W, H), interpolation=cv2.INTER_AREA)
    mask = cv2.resize(mask.reshape(h, w), (W, H), interpolation=cv2.INTER_AREA)
    return np.clip(img / np.maximum(mask, 1e-3)[..., None], 0, 255).astype(np.uint8), (mask * 255).astype(np.uint8)


def whiskers(img, at, scale):
    big = cv2.resize(img, None, fx=4, fy=4, interpolation=cv2.INTER_CUBIC)
    for s in (-1, 1):
        for y0, y1 in ((.80, .90), (.70, .72), (.60, .54)):                      # ほっぺの外側から
            a, b = at(s * .72, y0, .42), at(s * .90, y1, .26)
            cv2.line(big, (a[0] * 4, a[1] * 4), (b[0] * 4, b[1] * 4), (146, 116, 132), 16, cv2.LINE_AA)
    return cv2.resize(big, (img.shape[1], img.shape[0]), interpolation=cv2.INTER_AREA)


def make(name):
    scene, color, scale, pales = {"Pudding": (pudding, pudding_color, 420, (2,)), "Mouse": (mouse, mouse_color, 360, (0, 7)), "Bee": (bee, bee_color, 325, (0, 1)), "Penguin": (penguin, penguin_color, 350, (0, 5))}[name]
    img, mask = render(scene, color, scale, pales)

    def at(x, y, z):
        return round(W / 2 + scale * x), round(H * BASE - scale * (y * np.cos(PITCH) - z * np.sin(PITCH)))
    if name == "Pudding":
        front = lambda x, y: (*at(x, y, np.sqrt(max(0, (1 - .25 * y / 1.12) ** 2 - x * x))),)
        spec = dict(eyes=[(*front(-.32, .50), 50, 59), (*front(.32, .50), 50, 59)], mouth=(*front(0, .37), 48, 30),
                    cheeks=[(*front(-.54, .33), 42, 27), (*front(.54, .33), 42, 27)], quad=1.9, width=1.12, cell=512)
    elif name == "Bee":
        front = lambda x, y: (*at(x, y, .68 * np.sqrt(max(0, 1 - (x / .78) ** 2 - ((y - .98) / .66) ** 2))),)
        spec = dict(eyes=[(*front(-.29, 1.06), 48, 57), (*front(.29, 1.06), 48, 57)], mouth=(*front(0, .84), 38, 24),
                    cheeks=[(*front(-.48, .86), 35, 23), (*front(.48, .86), 35, 23)], quad=2.0, width=1.86, cell=512, center=W / 2)
    elif name == "Penguin":
        front = lambda x, y: (*at(x, y, .68 * np.sqrt(max(0, 1 - (x / .76) ** 2 - ((y - .98) / .68) ** 2))),)
        spec = dict(eyes=[(*front(-.29, 1.04), 46, 55), (*front(.29, 1.04), 46, 55)], mouth=(*front(0, .80), 30, 18),
                    cheeks=[(*front(-.47, .86), 35, 23), (*front(.47, .86), 35, 23)], quad=2.0, width=1.38, cell=512, center=W / 2)
    else:
        front = lambda x, y: (*at(x, y, .80 * np.sqrt(max(0, 1 - (x / .92) ** 2 - ((y - .78) / .72) ** 2))),)
        spec = dict(eyes=[(*front(-.33, .94), 52, 62), (*front(.33, .94), 52, 62)], mouth=(*front(0, .60), 42, 26),
                    cheeks=[(*front(-.54, .72), 40, 26), (*front(.54, .72), 40, 26)], quad=2.0, width=1.32, cell=512, center=W / 2)
        img = whiskers(img, at, scale)
    bare = blush(img, spec["cheeks"]).astype(np.uint8)
    eyes = paint_eyes(bare, spec)
    shut = dict(spec, eyes=[])
    c = [to_cell(f, mask, spec) for f in (draw(eyes, shut, "smile"), draw(bare, spec, "blink"), draw(eyes, shut, "surprised"), draw(bare, spec, "squint"))]
    cv2.imwrite(str(OUT / f"{name}.png"), np.vstack([np.hstack(c[:2]), np.hstack(c[2:])]))
    print(f"[sprites] {name}  絵の上端 = {spec['top']:.2f}")


if __name__ == "__main__":
    for name in sys.argv[1:] or ("Pudding", "Mouse", "Bee", "Honey", "Penguin", "Plate"):
        {"Honey": honey, "Plate": plate}.get(name, lambda: make(name))()
