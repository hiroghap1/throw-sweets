"""カウンターの仕掛けの絵。ぷるぷるのプリン（ぶつけると小さくなる）と、ゼンマイのねずみ（左右に走る）。

実行: python3 ArtSource/scripts/generate_obstacle_sprites.py [Pudding] [Mouse]
出力: PoittoSweets/Assets/Textures/Sweets/Pudding.png, Mouse.png   1024x1024、2x2 の表情（ふつう / 瞬き / びっくり / ギュッ）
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
    scene, color, scale, pales = {"Pudding": (pudding, pudding_color, 420, (2,)), "Mouse": (mouse, mouse_color, 360, (0, 7))}[name]
    img, mask = render(scene, color, scale, pales)

    def at(x, y, z):
        return round(W / 2 + scale * x), round(H * BASE - scale * (y * np.cos(PITCH) - z * np.sin(PITCH)))
    if name == "Pudding":
        front = lambda x, y: (*at(x, y, np.sqrt(max(0, (1 - .25 * y / 1.12) ** 2 - x * x))),)
        spec = dict(eyes=[(*front(-.32, .50), 50, 59), (*front(.32, .50), 50, 59)], mouth=(*front(0, .37), 48, 30),
                    cheeks=[(*front(-.54, .33), 42, 27), (*front(.54, .33), 42, 27)], quad=1.9, width=1.12, cell=512)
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
    for name in sys.argv[1:] or ("Pudding", "Mouse"):
        make(name)
