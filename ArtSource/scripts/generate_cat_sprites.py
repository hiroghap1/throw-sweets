"""お客さんの猫（ミルク・キャラメル・クッキー・子猫のココア、それぞれ 6 表情）を描き起こす。

実行: python3 ArtSource/scripts/generate_cat_sprites.py [確認用の名前]   （約 3 分）
出力: PoittoSweets/Assets/Textures/Cats/Cat_<名前>.png 1536x1024, 3x2 セル
  上段 = 待っている / 瞬き / うれしい（バンザイ）   下段 = もぐもぐ / しょんぼり / わくわく（ほっぺに手）。CatView.Mood と同じ並び
形を数式で定義してレイマーチで陰影を付け（カップケーキと同じ方法）、その上に毛を 1 本ずつ描き、顔は 2D で重ねる。
表情ごとに、耳・手・首のかしげ方も変える。かわいく見せる決め手は「大きな頭、低い位置の大きな目、短い手足」。
"""
import sys

import cv2
import numpy as np
from scipy.interpolate import CubicSpline

from generate_sweet_sprites import INK, ROOT

OUT = ROOT / "PoittoSweets" / "Assets" / "Textures" / "Cats"
W, H, SS = 1100, 1100, 2
SCALE = 356                      # 1 が何画素か
PITCH = np.radians(6)
HAIR = 1.                        # 毛の太さの倍率
CENTER = (0., 0.)                # 画面の中央・足元に来る場所（ふだんは猫の足元。手を大きく描くときだけ動かす）
BASE = .945                      # 足元を画面のどの高さに置くか
CELL = 512
NECK = np.array([0, .70])        # 首をかしげる中心

# hand: 右手の先（左手は左右対称）、ear: 耳の先、tilt: 首のかしげ（度）
POSES = {
    "wait": dict(hand=(.235, .47, .57), ear=(.86, 2.46), tilt=0),
    "happy": dict(hand=(.98, .92, .70), ear=(.89, 2.45), tilt=5),
    "eat": dict(hand=(.25, .76, .96), ear=(.86, 2.46), tilt=0),
    "sad": dict(hand=(.215, .46, .57), ear=(1.22, 1.96), tilt=-5),
    "want": dict(hand=(.60, .76, .90), ear=(.84, 2.48), tilt=-6),
}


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


TAIL = CubicSpline(range(5), [(.30, .20, -.30), (.72, .17, -.24), (1.02, .36, -.16), (1.05, .60, -.10), (1.14, .78, -.06)])(np.linspace(0, 4, 25))


def rotate(x, y, deg):
    c, s = np.cos(np.radians(deg)), np.sin(np.radians(deg))
    return NECK[0] + (x - NECK[0]) * c - (y - NECK[1]) * s, NECK[1] + (x - NECK[0]) * s + (y - NECK[1]) * c


def headspace(p, pose):
    """かしげた頭を、まっすぐな頭の座標に戻す"""
    x, y = rotate(p[0], p[1], -pose["tilt"])
    return x, y, p[2]


def head(p, pose):
    x, y, z = headspace(p, pose)
    ax = np.abs(x)
    m = (ax, y, z)
    d = ell((x, y, z), (0, 1.44, .06), (1.06, .85, .84))
    d = smin(d, ell(m, (.53, 1.15, .26), (.52, .44, .52)), .24)                 # ふっくらほっぺ
    d = smin(d, ell((x, y, z), (0, 1.10, .80), (.24, .14, .16)), .18)           # 口もと
    return smin(d, cone(m, (*ear_base(pose), .02), (*pose["ear"], .02), .325, .085, 1.5), .14)


def ear_base(pose):
    return (.585, 1.98) if pose["ear"][1] > 2.1 else (.72, 1.86)


def body(p, pose):
    ax = np.abs(p[0])
    m = (ax, p[1], p[2])
    d = smin(ell(p, (0, .46, -.02), (.55, .50, .47)), ell(m, (.34, .22, .20), (.30, .22, .36)), .14)
    d = smin(d, ell(m, (.40, .205, .64), (.225, .225, .17)), .07)               # 足のうら
    near = p[0] > .1                                                             # しっぽは右側だけ計算する
    tail = np.full_like(p[0], 9)
    q = [v[near] for v in p]
    n = len(TAIL) - 1
    tail[near] = np.min([cone(q, a, b, .125 + .045 * i / n, .125 + .045 * (i + 1) / n) for i, (a, b) in enumerate(zip(TAIL, TAIL[1:]))], axis=0)
    return smin(d, tail, .07)


def arms(p, pose):
    ax = np.abs(p[0])
    m = (ax, p[1], p[2])
    h = pose["hand"]
    return smin(cone(m, (.33, .60, .20), h, .135, .145), ell(m, h, (.18, .165, .16)), .07)


def bow(p, c, size, turn=0.):
    x, y = p[0] - c[0], p[1] - c[1]
    k, s = np.cos(turn), np.sin(turn)
    x, y = (x * k + y * s) / size, (-x * s + y * k) / size
    m = (np.abs(x), y, (p[2] - c[2]) / size)
    wing = cone(m, (.09, 0, 0), (.27, .03, -.04), .085, .225, 1.6)
    return np.minimum(wing, ell(m, (0, 0, .05), (.115, .12, .11))) * size


def extra(p, pose, kind):
    """1 = リボン（または首輪）, 2 = 鈴"""
    none = np.full_like(p[0], 9)
    if kind == "Milk":                                                           # 耳もとのリボン
        q = headspace(p, pose)
        e = pose["ear"]
        return bow(q, (.60, 2.02, .50) if e[1] > 2.1 else (.66, 1.92, .54), .82, -.45), none
    if kind == "Caramel":                                                        # 首輪と鈴
        ring = np.hypot(np.hypot(p[0] / 1.08, p[2] - .02) - .455, (p[1] - .67) * .9) - .070
        return ring, ell(p, (0, .585, .62), (.135, .135, .125))
    if kind == "Cocoa":                                                          # もこもこのマフラー。はしは左へたらす
        a = np.arctan2(p[2], p[0])
        ring = np.hypot(np.hypot(p[0] / 1.12, p[2] - .03) - .455, (p[1] - .70) * .80) - .112 - .010 * np.cos(a * 22 + p[1] * 14)
        end = cone(p, (-.24, .62, .58), (-.33, .30, .70), .088, .118, 1.7) - .007 * np.cos(p[1] * 60)
        return smin(ring, end, .03), none
    return bow(p, (0, .66, .70), .86), none                                      # 蝶ネクタイ


def scene(p, pose, kind):
    if kind == "Paw":                                                            # アイテムの「ねこパンチ」。足のうらと同じ形の手
        none = np.full_like(p[0], 9)
        return np.stack([none, smin(ell(p, (.40, .205, .64), (.235, .230, .17)), cone(p, (.40, .10, .50), (.46, -3.2, .40), .13, .21), .08), none, none])
    b = body(p, pose)
    return np.stack([head(p, pose), smin(b, arms(p, pose), .045), *extra(p, pose, kind)])


def march(pose, kind):
    w, h = W * SS, H * SS
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    s = SCALE * SS
    sx, sy = (u - w / 2) / s + CENTER[0], (h * BASE - v) / s + CENTER[1]
    c, n = np.cos(PITCH), np.sin(PITCH)
    d = np.array([0, -n, -c], np.float32)
    o = np.stack([sx, sy * c - 4 * d[1], -sy * n - 4 * d[2]]).reshape(3, -1)
    t = np.full(o.shape[1], 2.3, np.float32)
    live, hit = np.arange(o.shape[1]), np.zeros(o.shape[1], bool)
    for _ in range(110):
        dist = scene(o[:, live] + d[:, None] * t[live], pose, kind).min(0)
        near = dist < .0016
        hit[live[near]] = True
        t[live] += np.where(near, 0, np.maximum(dist, .0012) * .82)
        live = live[~near & (t[live] < 5.6)]
        if not len(live):
            break
    idx = np.where(hit)[0]
    p = o[:, idx] + d[:, None] * t[idx]
    e = .006
    f = lambda q: scene(q, pose, kind).min(0)
    g = np.stack([f(p + e * a[:, None]) - f(p - e * a[:, None]) for a in np.eye(3, dtype=np.float32)])
    return idx, p, scene(p, pose, kind).argmin(0), g / np.maximum(np.linalg.norm(g, axis=0), 1e-6), d


def step(v, a, b):
    """a で 0、b で 1 になる、なめらかな境目"""
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def col(c):
    return np.float32(c)[:, None]


def mix(a, b, k):
    return a * (1 - k) + b * k


WHITE = col([236, 246, 255])


def coat_head(kind, q):
    x, y, z = q
    ax = np.abs(x)
    if kind == "Milk":
        return np.repeat(WHITE, len(x), 1)
    muzzle = step(1 - np.sqrt((ax / .52) ** 2 + ((y - 1.03) / .27) ** 2), -.05, .07) * step(z, .3, .5)
    if kind == "Caramel":
        s = np.zeros_like(x)
        for cx, half, low in ((0, .066, 1.86), (.25, .056, 1.93)):               # おでこの 3 本
            wid = half * np.clip((y - low) / .20, 0, 1)
            s = np.maximum(s, step(z, .1, .3) * step(wid - np.abs(ax - cx - (y - 2.05) * .12), -.014, .014) * step(2.30 - y, 0, .08) * step(wid, 0, .02))
        for cy in (1.42, 1.22):                                                  # ほっぺの 2 本
            wid = .050 * np.clip((ax - .84) / .13, 0, 1)
            s = np.maximum(s, step(wid - np.abs(y - cy - (ax - .87) * .15), -.014, .014) * step(wid, 0, .02))
        return mix(mix(col([104, 186, 255]), col([52, 128, 236]), s), WHITE, muzzle)
    if kind == "Cocoa":                                                          # ミルクチョコ色。おでこと耳はビターで、口もとと眉は白い
        dark = np.maximum(step(y, 1.98, 2.20), step(z, .1, .4) * step(1 - np.sqrt((x / (.10 + .16 * np.clip((y - 1.62) / .5, 0, 1))) ** 2 + ((y - 2.02) / .42) ** 2), -.05, .12))
        brow = step(1 - np.sqrt(((ax - .40) / .085) ** 2 + ((y - 1.60) / .055) ** 2), -.10, .20) * step(z, .3, .5)
        return mix(mix(col([94, 140, 202]), col([54, 84, 138]), dark), WHITE, np.maximum(muzzle, brow))
    split = step(1.36 + .46 * np.clip(1 - ax / .27, 0, 1) - .10 * step(ax, .3, 1.0) - y, -.03, .03) * step(z, -.1, .15)
    return mix(col([172, 144, 126]), WHITE, np.maximum(muzzle, split))


def coat_body(kind, p, hand):
    x, y, z = p
    ax = np.abs(x)
    if kind in ("Milk", "Paw"):
        return np.repeat(WHITE, len(x), 1)
    belly = step(1 - np.sqrt((x / .30) ** 2 + ((y - .46) / .36) ** 2), -.08, .10) * step(z, .2, .32)
    foot = step(1 - np.sqrt(((ax - .40) / .25) ** 2 + ((y - .205) / .25) ** 2), -.04, .04) * step(z, .58, .66)
    paw = step(.215 - np.sqrt((ax - hand[0]) ** 2 + (y - hand[1]) ** 2 + (z - hand[2]) ** 2), -.015, .02)
    tip = step(x, .92, .97) * step(y, .64, .70)
    patch = np.maximum.reduce([belly * step(z, .2, .3), foot, paw, tip])
    if kind == "Caramel":
        s = step(x, .68, .74) * step(np.cos(np.arctan2(y - .55, x - .56) * 8 + 1.2), .25, .55) * step(z, .25, .1)
        return mix(mix(col([104, 186, 255]), col([52, 128, 236]), s), WHITE, patch)
    if kind == "Cocoa":
        end = step(x, .84, .90) * step(y, .50, .60)                              # しっぽの先と、手足の先
        return mix(mix(col([94, 140, 202]), col([54, 84, 138]), end), WHITE, np.maximum.reduce([belly * step(z, .2, .3), foot, paw]))
    return mix(col([172, 144, 126]), WHITE, patch)


def pads(p):
    """肉球: 大きいのが 1 つと、指が 3 つ"""
    x, y, z = p
    ax = np.abs(x) - .40
    k = 1 - np.sqrt((ax / .088) ** 2 + ((y - .165) / .068) ** 2)
    for tx, ty in ((-.098, .262), (0, .305), (.098, .262)):
        k = np.maximum(k, 1 - np.sqrt(((ax - tx) / .041) ** 2 + ((y - ty) / .046) ** 2))
    return step(k, -.04, .10) * step(z, .66, .72)


ACCENT = {"Paw": (0, 0, 0), "Milk": (142, 112, 250), "Caramel": (136, 186, 92), "Cookie": (84, 198, 255), "Cocoa": (150, 128, 246)}   # リボン・首輪（BGR）


def tangent(F, N):
    """F を面に沿わせて、長さ 1 にそろえる"""
    F = F - (F * N).sum(0) * N
    return F / np.maximum(np.linalg.norm(F, axis=0), 1e-4)


def flow(p, N, part, pose):
    """毛の流れる向きと長さ。顔は鼻から外へ、体は下へ、しっぽと手は先へ向かう。3 つ目は手足（最後に描く）"""
    x, y, z = headspace(p, pose)
    side = np.sign(x)
    ax = np.abs(x)
    F = np.stack([x, (y - 1.16) * .95, (z - .98) * .7])
    F[1] -= .30 * step(ax, .5, .95) * step(y, 1.75, 1.35)                        # ほっぺは少し下へ
    L = .055 + .095 * step(np.hypot(x / 1.0, (y - 1.18) / .85), .45, 1.05)
    L = L + .045 * step(ax, .72, 1.0) * step(np.abs(y - 1.18), .42, .12)          # ほっぺの毛
    top = step(np.hypot(x / .30, (z - .15) / .45), 1, .2) * step(y, 2.05, 2.22)  # 頭のてっぺんは、ふわっと立つ
    L = L + .090 * top
    b, e = np.array(ear_base(pose)), np.array(pose["ear"])
    ear = step((ax - b[0]) * (e - b)[0] + (y - b[1]) * (e - b)[1], .0, .10)
    F = F * (1 - ear) + np.stack([side * (e - b)[0], np.full_like(x, (e - b)[1]), np.zeros_like(x)]) * ear * 2
    L = L * (1 - ear) + .085 * ear
    fx, fy = rotate(F[0], F[1] + NECK[1], pose["tilt"])
    F, L_head = np.stack([fx, fy - NECK[1], F[2]]), L

    x, y, z = p
    side, ax = np.sign(x), np.abs(x)
    B = np.stack([x * .55, np.full_like(x, -1.), np.full_like(x, .15)])
    L = .100 + .110 * step(np.hypot(x / .36, (y - .58) / .24), 1, .3)             # 胸もとは長め
    tail = (x > .60) & (z < .06)
    if tail.any():
        q = p[:, tail]
        k = np.argmin(((q[:, None] - TAIL.T[:, :, None]) ** 2).sum(0), 0)
        B[:, tail] = np.gradient(TAIL, axis=0)[k].T * 6 + (q - TAIL[k].T) * 3
        L[tail] = .185
    foot = step(np.sqrt(((ax - .40) / .25) ** 2 + ((y - .205) / .25) ** 2), 1.05, .95) * step(z, .52, .60)
    B = B * (1 - foot) + np.stack([side * (ax - .40), y - .19, np.zeros_like(x)]) * 5 * foot
    L = L * (1 - foot) + .062 * foot
    h = np.array(pose["hand"])
    arm = step(arms(p, pose), .035, .012) * (1 - foot) * ~tail
    B = B * (1 - arm) + np.stack([side * (h[0] - .33), np.full_like(x, h[1] - .60), np.full_like(x, h[2] - .20)]) * 2.4 * arm
    L = L * (1 - arm) + .072 * arm
    is_head = part == 0
    return np.where(is_head, F, B), np.where(is_head, L_head, L), np.maximum(arm, foot) * ~is_head


def fur(canvas, p, part, N, rgb, pose, kind, bare, tuft):
    """毛を奥から手前へ 1 本ずつ描く。canvas の 4 枚目は 0 = 何もない、128 = 頭と体、255 = 顔より手前（手とリボン）

    bare: 毛を生やさない場所（肉球）、tuft: 耳の中の白い毛
    """
    s, w, h = SCALE * SS, W * SS, H * SS
    c, n = np.cos(PITCH), np.sin(PITCH)
    rng = np.random.default_rng(11)
    F, L, arm = flow(p, N, part, pose)
    T = tangent(F, N)
    base = canvas.copy()
    near = np.minimum(*extra(p, pose, kind)) < .06                                # リボンのかげの濃い色が、毛先で外へ広がらないように
    pick = np.where((part < 2) & (rng.random(len(part)) < .017) & (bare < .05) & ~near)[0]
    pick = pick[np.argsort(p[1][pick] * n + p[2][pick] * c)]                      # 奥から
    m = len(pick)
    q, t, nn = p[:, pick], T[:, pick], N[:, pick]
    long = L[pick] * rng.uniform(.65, 1.35, m) * (1 + 1.1 * tuft[pick])
    side = np.cross(t.T, nn.T).T
    lean = rng.normal(0, .21, m)                                                  # 1 本ずつ少し向きを散らす
    t = t + side * lean
    lift = rng.uniform(.25, .60, m)
    curl = np.stack([np.zeros(m), np.full(m, -.22), np.zeros(m)])
    path = [q - nn * .006 + (t * k + nn * (lift * k * (1.25 - k * .7)) + curl * k * k) * long for k in (0., .35, .7, 1.)]
    XY = np.stack([np.stack([w / 2 + s * (a[0] - CENTER[0]), h * BASE - s * (a[1] * c - a[2] * n - CENTER[1])], 1) for a in path], 1)   # 本, 節, xy
    d = np.gradient(XY, axis=1)
    d /= np.maximum(np.linalg.norm(d, axis=2, keepdims=True), 1e-3)
    wide = (rng.uniform(.011, .023, m) * s * HAIR)[:, None] * np.array([.9, 1., .66, .06])
    off = np.stack([-d[..., 1], d[..., 0]], 2) * wide[..., None]
    quads = np.stack([XY[:, :-1] + off[:, :-1], XY[:, 1:] + off[:, 1:], XY[:, 1:] - off[:, 1:], XY[:, :-1] - off[:, :-1]], 2)
    quads = np.round(quads * 16).astype(np.int32)
    root = rgb[:, pick].T
    root = root * (1 - .75 * tuft[pick])[:, None] + np.float32([244, 246, 255]) * .97 * (.75 * tuft[pick])[:, None]
    tone = 1 + rng.normal(0, .028, m)
    shades = [np.clip(root * (tone * k)[:, None] + a, 0, 255) for k, a in ((.955, 0), (1.0, 2), (1.035, 6))]
    hand = arm[pick] > .5

    def restore(where):
        keep = np.zeros(h * w, bool)
        keep[IDX[where]] = True
        canvas.reshape(-1, 4)[keep] = base.reshape(-1, 4)[keep]

    for front in (False, True):
        for i in np.where(hand == front)[0]:
            for j in range(3):
                b, g, r = shades[j][i]
                cv2.fillConvexPoly(canvas, quads[i, j], (float(b), float(g), float(r), 255. if part[pick[i]] else 128.), cv2.LINE_8, 4)
        restore(bare > .35 if front else (part >= 2) | (arm > .5))                # リボンや鈴、手、肉球は毛の上に描き直す
    return canvas


def shade(kind, pose):
    global IDX
    idx, p, part, N, d = IDX, *_ = march(pose, kind)
    unit = lambda v: np.array(v, float) / np.linalg.norm(v)
    light = lambda v: (N * unit(v)[:, None]).sum(0)
    key, fill, view = light([.50, .95, .80]), light([-.8, .3, .7]), (N * -d[:, None]).sum(0)
    half = unit([.50, .95, .80]) - d
    spec = lambda k: np.clip(light(half), 0, 1) ** k
    ao = np.ones(len(idx))
    for q, w in ((.05, .7), (.14, .7), (.30, .6)):
        ao -= w * np.clip(q - scene(p + N * q, pose, kind).min(0), 0, q) / q * .42
    ao = np.clip(ao, .5, 1)
    lit = .76 + .28 * np.clip((key + .5) / 1.5, 0, 1) + .09 * np.clip(fill, 0, 1)
    rim = np.clip(1 - view, 0, 1)

    q = headspace(p, pose)
    c_head = coat_head(kind, q)
    ax = np.abs(q[0])                                                            # 耳の内側
    e = np.array(pose["ear"])
    a0 = np.array(ear_base(pose)) + [.03, 0]
    b0 = a0 + (e - a0) * .82
    t = np.clip(((ax - a0[0]) * (b0 - a0)[0] + (q[1] - a0[1]) * (b0 - a0)[1]) / ((b0 - a0) @ (b0 - a0)), 0, 1)
    dist = np.hypot(ax - a0[0] - t * (b0 - a0)[0], q[1] - a0[1] - t * (b0 - a0)[1])
    root = 1.97 if e[1] > 2.1 else 1.74
    inner = step(.205 * (1 - t) + .045 * t - dist, -.03, .04) * step(q[2], .04, .12) * step(q[1] - root + (ax - .6) * .3, 0, .14)
    c_head = mix(c_head, col([192, 184, 255]), inner)
    c_body = mix(coat_body(kind, p, pose["hand"]), col([176, 158, 255]), pads(p))
    c_extra = np.repeat(col(ACCENT[kind]), len(idx), 1)
    bell = np.repeat(col([70, 196, 255]), len(idx), 1)
    slot = np.maximum(step(.018 - np.abs(p[1] - .553), -.006, .006) * step(np.abs(p[0]), .16, .12), step(.030 - np.hypot(p[0], p[1] - .533), -.006, .006))
    bell = mix(bell, col([28, 70, 120]), slot)
    soft = lambda c: c * lit + 255 * (.03 * spec(9)) + col([22, 26, 40]) * rim ** 2.0
    shiny = lambda c: c * lit * 1.02 + 255 * (.34 * spec(38) + .10 * spec(8))
    rgb = np.choose(part[None], [soft(c_head), soft(c_body), shiny(c_extra), shiny(bell)]) * ao ** col([.72, .60, .36])
    w, h = W * SS, H * SS
    canvas = np.zeros((h * w, 4), np.uint8)
    canvas[idx, :3] = np.clip(rgb.T, 0, 255)
    canvas[idx, 3] = np.where(part == 0, 128, 255)
    is_head = part == 0
    canvas = fur(canvas.reshape(h, w, 4), p, part, N, rgb, pose, kind, pads(p) * ~is_head, inner * is_head * step(t, .55, .20)).astype(np.float32)
    layer = canvas[..., 3]
    small = lambda a: cv2.resize(a, (W, H), interpolation=cv2.INTER_AREA)
    mask, front = small((layer > 0).astype(np.float32)), small((layer > 190).astype(np.float32))   # front = 顔の手前にある手とリボン（顔を描いたあとに重ね直す）
    img = small(canvas[..., :3] * (layer > 0)[..., None].astype(np.float32))
    return np.clip(img / np.maximum(mask, 1e-3)[..., None], 0, 255), mask, front


K = 4                                                                            # 顔を描くときの倍率
IRIS = {"Milk": ((196, 118, 52), (255, 206, 140)), "Caramel": ((30, 92, 176), (110, 190, 255)), "Cookie": ((84, 120, 40), (170, 220, 130)), "Cocoa": ((150, 70, 110), (246, 176, 214))}   # 目の下側の色と、照り


def face(img, mood, kind, pose):
    def at(x, y, z=.86):
        x, y = rotate(x, y, pose["tilt"])
        return W / 2 + SCALE * x, H * BASE - SCALE * (y * np.cos(PITCH) - z * np.sin(PITCH))

    # ほんのり頬紅
    b = np.zeros((H, W), np.float32)
    for s in (-1, 1):
        cx, cy = at(s * .71, 1.045)
        cv2.ellipse(b, (round(cx), round(cy)), (round(SCALE * .163), round(SCALE * .104)), -pose["tilt"], 0, 360, 1, -1)
    b = cv2.GaussianBlur(b, (0, 0), SCALE * .0365)[..., None] * .74
    img = img * (1 - b) + np.float32([126, 112, 250]) * b
    big = cv2.resize(np.clip(img, 0, 255).astype(np.uint8), None, fx=K, fy=K, interpolation=cv2.INTER_CUBIC)
    P = lambda x, y: tuple(round(v * K) for v in at(x, y))
    U = lambda v: max(1, round(v * SCALE * K))

    def line(pts, width, color=INK):
        pts = np.array([P(*q) for q in pts], np.int32)
        cv2.polylines(big, [pts], False, color, U(width), cv2.LINE_AA)
        for q in (pts[0], pts[-1]):
            cv2.circle(big, tuple(map(int, q)), U(width) // 2, color, -1, cv2.LINE_AA)

    def curve(cx, cy, rx, ry, a0, a1, width=.034, color=INK):
        t = np.radians(np.linspace(a0, a1, 40))
        line(np.stack([cx + rx * np.cos(t), cy + ry * np.sin(t)], 1), width, color)

    def disc(x, y, rx, ry, color, turn=0):
        cv2.ellipse(big, P(x, y), (U(rx), U(ry)), turn - pose["tilt"], 0, 360, color, -1, cv2.LINE_AA)

    def eye(x, y, rx, ry):
        """上が黒く、下へ向かって色づく、つやつやの目"""
        disc(x, y, rx, ry, (10, 10, 30))
        cx, cy = P(x, y)
        r = max(U(rx), U(ry)) + 4
        yy, xx = np.mgrid[-r:r, -r:r].astype(np.float32)
        a = np.radians(pose["tilt"])
        u, v = (xx * np.cos(a) - yy * np.sin(a)) / U(rx), (xx * np.sin(a) + yy * np.cos(a)) / U(ry)
        inside = step(1 - np.hypot(u / .86, v / .88), 0, .08)
        k = (inside * step(v, -.10, .80))[..., None]
        deep, glow = np.float32(IRIS[kind][0]), np.float32(IRIS[kind][1])
        g = (step(1 - np.hypot(u / .62, (v - .52) / .34), 0, .9))[..., None]
        c = deep * (1 - g) + glow * g
        part = big[cy - r:cy + r, cx - r:cx + r]
        part[:] = (part * (1 - k) + c * k).astype(np.uint8)
        disc(x - rx * .27, y + ry * .40, rx * .40, ry * .34, (255, 255, 255))
        disc(x + rx * .36, y - ry * .26, rx * .19, ry * .17, (255, 255, 255))
        disc(x + rx * .40, y + ry * .50, rx * .11, ry * .10, (255, 250, 246))

    ex, ey = .435, 1.255
    for s in (-1, 1):
        x = s * ex
        if mood in ("wait", "sad", "want"):
            rx, ry = {"wait": (.190, .222), "sad": (.182, .204), "want": (.212, .244)}[mood]
            if kind == "Cocoa":                                                  # 子猫は目が大きい
                rx, ry = rx * 1.08, ry * 1.08
            eye(x, ey, rx, ry)
            if kind == "Milk":
                line([(x + s * rx * .80, ey + ry * .62), (x + s * (rx * 1.20), ey + ry * .84)], .026)  # まつげ
            if mood == "sad":
                curve(x - s * .01, ey + .185, .15, .10, 40 if s < 0 else 60, 120 if s < 0 else 140, .026, (60, 70, 110))
                for dx in (-.07, .06):
                    disc(x + dx, ey - ry * .86, .070, .040, (255, 240, 214))
                disc(x + s * .15, ey - .235, .046, .066, (255, 228, 186))
                disc(x + s * .138, ey - .222, .014, .020, (255, 255, 255))
        elif mood == "blink":
            curve(x, ey + .02, .165, .105, 200, 340, .036)
            if kind == "Milk":
                line([(x + s * .150, ey - .025), (x + s * .205, ey - .010)], .024)
        elif mood == "happy":
            curve(x, ey - .06, .170, .155, 18, 162, .042)
        else:
            curve(x, ey - .04, .150, .100, 18, 162, .038)

    ny, my = 1.085, 1.025
    if mood in ("happy", "want"):                                               # 開いた口
        w, h = (.128, .155) if mood == "happy" else (.082, .100)
        t = np.radians(np.linspace(180, 360, 40))
        pts = np.array([P(*q) for q in np.stack([w * np.cos(t), my - .008 + h * np.sin(t)], 1)], np.int32)
        hole = np.zeros(big.shape[:2], np.uint8)
        cv2.fillPoly(hole, [pts], 255, cv2.LINE_AA)
        inside = np.full_like(big, (62, 44, 150))
        cv2.ellipse(inside, P(0, my - .008 - h * .88), (U(w * .72), U(h * .48)), 0, 0, 360, (150, 138, 255), -1, cv2.LINE_AA)
        k = hole[..., None] / 255
        big[:] = (big * (1 - k) + inside * k).astype(np.uint8)
        if kind == "Caramel":                                                   # 八重歯
            cv2.fillPoly(big, [np.array([P(.030, my - .020), P(.078, my - .020), P(.056, my - .066)], np.int32)], (250, 252, 255), cv2.LINE_AA)
    if mood == "sad":
        curve(0, my - .085, .060, .046, 25, 155, .028)
    else:
        w = .055 if mood == "eat" else .066
        for s in (-1, 1):
            curve(s * w, my, w, .046, 180, 360, .028)
    if mood == "eat":
        for x, y, r in ((.185, .985, .026), (-.195, .995, .022), (.235, 1.045, .016)):
            disc(x, y, r, r, (88, 158, 236))                                     # 食べかす
    tri = np.array([P(-.040, ny + .016), P(.040, ny + .016), P(0, ny - .026)], np.int32)
    cv2.polylines(big, [tri], True, (136, 120, 250), U(.030), cv2.LINE_AA)
    cv2.fillPoly(big, [tri], (136, 120, 250), cv2.LINE_AA)
    disc(-.012, ny + .014, .014, .008, (224, 218, 255))
    for s in (-1, 1):                                                           # ひげ
        for dy, tilt in ((.055, .035), (-.030, -.015)):
            line([(s * .84, 1.10 + dy), (s * 1.10, 1.10 + dy + tilt)], .012, (128, 140, 176))
    return cv2.GaussianBlur(cv2.resize(big, (W, H), interpolation=cv2.INTER_AREA), (0, 0), .7)


def cell(img, mask, size=(CELL, CELL)):
    """やわらかい茶色の縁を付け（白い猫が明るい場所でも見えるように）、縁の色を透明部へ広げてから縮める"""
    wide = cv2.GaussianBlur(cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (13, 13))), (0, 0), 1.2)
    a = mask + (1 - mask) * wide * .38
    rgb = np.where(a[..., None] > 0, (img * mask[..., None] + np.float32([84, 104, 150]) * ((1 - mask) * wide * .38)[..., None]) / np.maximum(a, 1e-3)[..., None], np.float32([84, 104, 150]))
    return np.dstack([np.clip(cv2.resize(rgb.astype(np.float32), size, interpolation=cv2.INTER_AREA), 0, 255),
                      np.clip(cv2.resize(a, size, interpolation=cv2.INTER_AREA), 0, 1) * 255]).astype(np.uint8)


MOODS = ("wait", "blink", "happy", "eat", "sad", "want")

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[1:] or ("Milk", "Caramel", "Cookie", "Cocoa", "Paw"):
        if name == "Paw":
            SCALE, CENTER, HAIR, H = 1120, (.41, -2.31), .42, 3300              # 画面の下から伸びてくるので、腕を長く
            img, mask, _ = shade("Paw", POSES["wait"])
            cv2.imwrite(str(ROOT / "PoittoSweets" / "Assets" / "UI" / "Paw.png"), cell(img, mask, (CELL, CELL * 3)))
            print("[cats] Paw")
            continue
        poses = {k: {**v, "ear": (v["ear"][0] * .97, v["ear"][1] - (.10 if v["ear"][1] > 2.1 else 0))} for k, v in POSES.items()} if name == "Cocoa" else POSES   # 子猫は耳が小さい
        shells = {k: shade(name, v) for k, v in poses.items()}
        c = []
        for m in MOODS:
            pose = "wait" if m == "blink" else m
            img, mask, front = shells[pose]
            drawn = face(img, m, name, poses[pose])
            c.append(cell(drawn * (1 - front[..., None]) + img * front[..., None], mask))
        cv2.imwrite(str(OUT / f"Cat_{name}.png"), np.vstack([np.hstack(c[:3]), np.hstack(c[3:])]))
        print("[cats]", name)
