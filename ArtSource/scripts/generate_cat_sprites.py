"""お客さんの猫（3 びき、それぞれ 6 表情）を描き起こす。

実行: python3 ArtSource/scripts/generate_cat_sprites.py
出力: PoittoSweets/Assets/Textures/Cats/Cat_<名前>.png 1536x1024, 3x2 セル
  上段 = 待っている / 瞬き / うれしい   下段 = もぐもぐ / しょんぼり / わくわく（CatView.Mood と同じ並び）
形を数式で定義してレイマーチで陰影を付け（カップケーキと同じ方法）、顔は 2D で重ねる。毛色は 3 びきで塗り分ける。
"""
import cv2
import numpy as np
from scipy.interpolate import CubicSpline

from generate_sweet_sprites import INK, ROOT, blush

OUT = ROOT / "PoittoSweets" / "Assets" / "Textures" / "Cats"
W, H, SS = 1100, 1100, 2
SCALE = 330                      # 1 が何画素か
PITCH = np.radians(8)
BASE = .925                      # 足元を画面のどの高さに置くか
CELL = 512


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def ell(p, c, r):
    q = [(p[i] - c[i]) / r[i] for i in range(3)]
    k = np.sqrt(q[0] ** 2 + q[1] ** 2 + q[2] ** 2)
    g = np.sqrt((q[0] / r[0]) ** 2 + (q[1] / r[1]) ** 2 + (q[2] / r[2]) ** 2)
    return k * (k - 1) / np.maximum(g, 1e-4)


def cone(p, a, b, ra, rb, flat=1.):
    """a から b へ太さが変わる、両端の丸い棒。flat > 1 で前後につぶす"""
    a, b = np.float32([a[0], a[1], a[2] * flat]), np.float32([b[0], b[1], b[2] * flat])
    L = float(np.linalg.norm(b - a))
    d = (b - a) / L
    q = (p[0] - a[0], p[1] - a[1], p[2] * flat - a[2])
    along = q[0] * d[0] + q[1] * d[1] + q[2] * d[2]
    off = np.sqrt(np.maximum(q[0] ** 2 + q[1] ** 2 + q[2] ** 2 - along ** 2, 0))
    n = (ra - rb) / L
    m = np.sqrt(1 - n * n)
    k = along * m - off * n
    out = np.where(k < 0, np.hypot(off, along) - ra, np.where(k > m * L, np.hypot(off, along - L) - rb, off * m + along * n - ra))
    return out / max(1, flat) ** .5


TAIL = CubicSpline(range(5), [(.45, .22, -.30), (.98, .20, -.22), (1.25, .54, -.12), (1.17, .92, -.08), (1.33, 1.20, -.06)])(np.linspace(0, 4, 15))


def fur(p):
    ax = np.abs(p[0])
    m = (ax, p[1], p[2])
    head = ell(p, (0, 1.62, .08), (1.08, .84, .84))
    head = smin(head, ell(m, (.52, 1.36, .30), (.52, .44, .48)), .22)          # ほっぺ
    head = smin(head, ell(p, (0, 1.36, .74), (.30, .19, .22)), .16)            # 口もと
    ear = cone(m, (.60, 2.06, .02), (.86, 2.58, .02), .37, .085, 1.55)
    head = smin(head, ear, .10)
    body = smin(ell(p, (0, .62, -.04), (.70, .66, .56)), ell(m, (.44, .27, .10), (.36, .28, .46)), .16)
    body = smin(body, ell(m, (.40, .11, .52), (.21, .13, .25)), .06)           # 後ろ足
    leg = smin(cone(m, (.24, .74, .44), (.20, .16, .60), .17, .145), ell(m, (.20, .12, .66), (.185, .135, .21)), .07)
    tail = np.min([cone(p, a, b, .15, .15) for a, b in zip(TAIL, TAIL[1:])], axis=0)
    body = smin(body, tail, .07)
    return np.minimum(smin(head, body, .05), smin(leg, body, .05))


def bow(p):
    ax = np.abs(p[0])
    m = (ax, p[1], p[2])
    y0, z0 = .925, .80
    wing = cone(m, (.10, y0, z0), (.33, y0 + .03, z0 - .06), .085, .185, 1.7)
    tailp = cone(m, (.07, y0 - .05, z0 - .02), (.20, y0 - .30, z0 - .05), .05, .095, 2.2)
    return np.minimum(np.minimum(wing, tailp), ell(p, (0, y0, z0 + .04), (.105, .11, .10)))


def scene(p):
    return np.stack([fur(p), bow(p)])


def march():
    w, h = W * SS, H * SS
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    s = SCALE * SS
    sx, sy = (u - w / 2) / s, (h * BASE - v) / s
    c, n = np.cos(PITCH), np.sin(PITCH)
    d = np.array([0, -n, -c], np.float32)
    o = np.stack([sx, sy * c - 4 * d[1], -sy * n - 4 * d[2]]).reshape(3, -1)
    t = np.full(o.shape[1], 2.2, np.float32)
    live, hit = np.arange(o.shape[1]), np.zeros(o.shape[1], bool)
    for _ in range(130):
        dist = scene(o[:, live] + d[:, None] * t[live]).min(0)
        near = dist < .0014
        hit[live[near]] = True
        t[live] += np.where(near, 0, np.maximum(dist, .001) * .8)
        live = live[~near & (t[live] < 6)]
        if not len(live):
            break
    idx = np.where(hit)[0]
    p = o[:, idx] + d[:, None] * t[idx]
    e = .006
    g = np.stack([scene(p + e * a[:, None]).min(0) - scene(p - e * a[:, None]).min(0) for a in np.eye(3, dtype=np.float32)])
    return idx, p, scene(p).argmin(0), g / np.maximum(np.linalg.norm(g, axis=0), 1e-6), d


def step(v, a, b):
    """a で 0、b で 1 になる、なめらかな境目"""
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def stripes(p):
    """とら模様: おでこの 3 本、ほっぺの 2 本、しっぽの輪。1 = しま"""
    x, y, z = p
    ax = np.abs(x)
    s = np.zeros_like(x)
    front = step(z, .1, .3)
    for cx, half, low in ((0, .062, 1.93), (.235, .055, 1.99)):
        wid = half * np.clip((y - low) / .20, 0, 1)
        s = np.maximum(s, front * step(wid - np.abs(ax - cx - (y - 2.1) * .12), -.012, .012) * step(y, low, low + .03) * step(2.60 - y, 0, .1))
    for cy in (1.50, 1.29):
        wid = .048 * np.clip((ax - .76) / .16, 0, 1)
        s = np.maximum(s, step(wid - np.abs(y - cy - (ax - .8) * .20), -.012, .012) * step(y, .95, 1.05))
    tail = step(x, .82, .90) * step(1.10 - y, -.02, .02) * step(z, .25, .15)
    s = np.maximum(s, tail * step(np.cos(np.arctan2(y - .75, x - .55) * 9 + 1.0), .25, .55) * step(1.2 - y, 0, .05))
    side = step(ax, .50, .58) * step(1.0 - y, 0, .1) * step(x, .75, .70) * step(y, .30, .38)
    return np.maximum(s, side * step(np.cos(y * 19), .35, .65))


def coat(kind, p):
    """毛の色（BGR）"""
    x, y, z = p
    ax = np.abs(x)
    col = lambda c: np.float32(c)[:, None]
    mix = lambda a, b, k: a * (1 - k) + b * k
    white = col([232, 244, 255])
    # 口もと・おなか・足先の白
    muzzle = step(1 - np.sqrt((ax / .50) ** 2 + ((y - 1.33) / .25) ** 2), -.05, .06) * step(z, .3, .5)
    belly = step(1 - np.sqrt((x / .36) ** 2 + ((y - .62) / .48) ** 2), -.08, .10) * step(z, .2, .35)
    socks = step(.24 - y, -.03, .03) * step(z, .2, .3) * step(.75 - ax, 0, .05)
    tip = step(x, .95, 1.05) * step(y, 1.02, 1.08) * step(1.5 - y, 0, .1)
    patch = np.maximum.reduce([muzzle, belly, socks, tip])
    if kind == "Shiro":
        return mix(white, col([196, 222, 250]), .10 + .5 * tip)
    if kind == "Tora":
        return mix(mix(col([92, 172, 250]), col([44, 112, 222]), stripes(p)), white, patch)
    # はちわれ: 顔の下半分が白く、おでこで山形に分かれる
    split = step((1.60 + .42 * np.clip(1 - ax / .30, 0, 1)) - .10 * step(ax, .3, .9) - y, -.025, .025) * step(z, .0, .2) * step(y, .95, 1.0)
    return mix(col([150, 128, 116]), white, np.maximum(patch, split))


BOW = {"Shiro": (124, 100, 244), "Tora": (150, 196, 116), "Hachi": (92, 200, 252)}   # リボンの色（BGR）


def shade(kind, hit):
    idx, p, part, N, d = hit
    x, y, z = p
    unit = lambda v: np.array(v, float) / np.linalg.norm(v)
    light = lambda v: (N * unit(v)[:, None]).sum(0)
    key, fill, view = light([.55, .95, .75]), light([-.8, .3, .7]), (N * -d[:, None]).sum(0)
    half = unit([.55, .95, .75]) - d
    spec = lambda k: np.clip(light(half), 0, 1) ** k
    ao = np.ones(len(idx))
    for q, w in ((.06, .8), (.16, .7), (.34, .6)):
        ao -= w * np.clip(q - scene(p + N * q).min(0), 0, q) / q * .42
    ao = np.clip(ao, .42, 1)
    lit = .66 + .38 * np.clip((key + .5) / 1.5, 0, 1) + .11 * np.clip(fill, 0, 1)
    rim = np.clip(1 - view, 0, 1)

    base = coat(kind, p)
    # 耳の内側
    ax = np.abs(x)
    a, b = np.array([.635, 2.05]), np.array([.835, 2.45])
    t = np.clip(((ax - a[0]) * (b - a)[0] + (y - a[1]) * (b - a)[1]) / ((b - a) @ (b - a)), 0, 1)
    dist = np.hypot(ax - a[0] - t * (b - a)[0], y - a[1] - t * (b - a)[1])
    inner = step(.215 * (1 - t) + .045 * t - dist, -.02, .03) * step(z, .05, .12) * step(y, 2.05, 2.16)
    base = base * (1 - inner) + np.float32([176, 172, 255])[:, None] * inner
    rng = np.random.default_rng(4)
    nap = rng.normal(0, 1, len(idx)) * 3.0                                       # 細かな毛の粒
    c_fur = base * lit + 255 * (.05 * spec(10)) + np.float32([26, 34, 46])[:, None] * rim ** 2.2 + nap * (.4 + .6 * rim)
    c_bow = np.float32(BOW[kind])[:, None] * (lit * 1.02) + 255 * (.30 * spec(40) + .10 * spec(8))
    rgb = np.where(part == 0, c_fur, c_bow) * ao ** np.float32([1.05, .88, .56])[:, None]
    w, h = W * SS, H * SS
    img, mask = np.zeros((h * w, 3), np.float32), np.zeros(h * w, np.float32)
    img[idx], mask[idx] = rgb.T, 1
    img = cv2.resize(img.reshape(h, w, 3), (W, H), interpolation=cv2.INTER_AREA)
    mask = cv2.resize(mask.reshape(h, w), (W, H), interpolation=cv2.INTER_AREA)
    return np.clip(img / np.maximum(mask, 1e-3)[..., None], 0, 255), mask


def at(x, y, z=.86):
    return W / 2 + SCALE * x, H * BASE - SCALE * (y * np.cos(PITCH) - z * np.sin(PITCH))


K = 4  # 顔を描くときの倍率


def face(img, mood):
    out = blush(img, [(*map(round, at(s * .66, 1.30)), 50, 32) for s in (-1, 1)]).astype(np.uint8)
    big = cv2.resize(out, None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC)
    P = lambda x, y: tuple(round(v * K) for v in at(x, y))
    U = lambda v: max(1, round(v * SCALE * K))

    def line(pts, width, color=INK):
        pts = np.array([P(*q) for q in pts], np.int32)
        cv2.polylines(big, [pts], False, color, U(width), cv2.LINE_AA)
        for q in (pts[0], pts[-1]):
            cv2.circle(big, tuple(map(int, q)), U(width) // 2, color, -1, cv2.LINE_AA)

    def curve(cx, cy, rx, ry, a0, a1, width=.036, color=INK):
        t = np.radians(np.linspace(a0, a1, 40))
        line(np.stack([cx + rx * np.cos(t), cy + ry * np.sin(t)], 1), width, color)

    def disc(x, y, rx, ry, color):
        cv2.ellipse(big, P(x, y), (U(rx), U(ry)), 0, 0, 360, color, -1, cv2.LINE_AA)

    ex, ey = .42, 1.53
    for s in (-1, 1):
        x = s * ex
        if mood in ("wait", "sad", "want"):
            rx, ry = {"wait": (.150, .176), "sad": (.142, .164), "want": (.170, .196)}[mood]
            disc(x, ey, rx, ry, (8, 10, 34))
            disc(x, ey - ry * .45, rx * .62, ry * .36, (22, 44, 92))
            disc(x - rx * .26, ey + ry * .38, rx * .36, rx * .36, (250, 252, 255))
            disc(x + rx * .34, ey - ry * .30, rx * .17, rx * .17, (236, 242, 255))
            if mood == "want":                                                  # きらきらの目
                disc(x + rx * .30, ey + ry * .10, rx * .13, rx * .13, (250, 252, 255))
                disc(x - rx * .30, ey - ry * .42, rx * .20, rx * .20, (250, 252, 255))
            if mood == "sad":
                line([(x - s * .13, ey + .225), (x + s * .13, ey + .150)][::-1], .034)
                disc(x + s * .02, ey - .150, .105, .040, (255, 236, 206))        # うるうる
                disc(x + s * .135, ey - .235, .040, .056, (255, 226, 186))
        elif mood == "blink":
            curve(x, ey + .03, .125, .085, 200, 340)
        elif mood == "happy":
            curve(x, ey - .05, .135, .125, 20, 160, .042)
        else:                                                                   # もぐもぐ
            curve(x, ey - .03, .120, .080, 20, 160, .038)

    ny, my = 1.405, 1.335
    if mood in ("happy", "want"):                                               # 開いた口
        w, h = (.150, .165) if mood == "happy" else (.105, .115)
        t = np.radians(np.linspace(180, 360, 40))
        pts = np.stack([w * np.cos(t), my - .012 + h * np.sin(t)], 1)
        cv2.fillPoly(big, [np.array([P(*q) for q in pts], np.int32)], (40, 34, 120), cv2.LINE_AA)
        disc(0, my - .012 - h * .62, w * .56, h * .30, (128, 122, 250))
    if mood == "sad":
        curve(0, my - .125, .085, .062, 25, 155, .032)
    elif mood == "eat":
        for s in (-1, 1):
            curve(s * .062, my - .010, .062, .046, 180, 360, .030)
        for x, y, r in ((.175, 1.262, .028), (-.190, 1.250, .023), (.245, 1.310, .018)):
            disc(x, y, r, r, (84, 150, 226))                                     # 食べかす
    else:
        for s in (-1, 1):
            curve(s * .078, my, .078, .056, 180, 360, .032)
    tri = np.array([P(-.055, ny + .022), P(.055, ny + .022), P(0, ny - .036)], np.int32)
    cv2.polylines(big, [tri], True, (124, 112, 246), U(.034), cv2.LINE_AA)
    cv2.fillPoly(big, [tri], (124, 112, 246), cv2.LINE_AA)
    disc(-.016, ny + .016, .018, .010, (214, 210, 255))
    for s in (-1, 1):                                                           # ひげ
        for dy, tilt in ((.035, .045), (-.045, -.02)):
            line([(s * .80, 1.40 + dy), (s * 1.16, 1.40 + dy + tilt)], .015, (96, 112, 150))
    return cv2.GaussianBlur(cv2.resize(big, (W, H), interpolation=cv2.INTER_AREA), (0, 0), .7)


def cell(img, mask):
    """縁の色を透明部へ広げてから縮める"""
    known = (mask > .98).astype(np.float32)
    col, acc = img.astype(np.float32) * known[..., None], known.copy()
    src = col.copy()
    for s in (3, 9, 30):
        n, d = cv2.GaussianBlur(src, (0, 0), s), cv2.GaussianBlur(known, (0, 0), s)
        hole = (acc < .5) & (d > .01)
        col[hole] = (n / np.maximum(d, 1e-4)[..., None])[hole]
        acc[hole] = 1
    rgb = cv2.resize(col, (CELL, CELL), interpolation=cv2.INTER_AREA)
    return np.dstack([np.clip(rgb, 0, 255), cv2.resize(mask, (CELL, CELL), interpolation=cv2.INTER_AREA) * 255]).astype(np.uint8)


MOODS = ("wait", "blink", "happy", "eat", "sad", "want")

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    hit = march()
    for kind in ("Shiro", "Tora", "Hachi"):
        img, mask = shade(kind, hit)
        c = [cell(face(img, m), mask) for m in MOODS]
        cv2.imwrite(str(OUT / f"Cat_{kind}.png"), np.vstack([np.hstack(c[:3]), np.hstack(c[3:])]))
        print("[cats]", kind)
