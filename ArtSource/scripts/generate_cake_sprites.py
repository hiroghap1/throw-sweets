"""モックに絵が無いケーキ（T8 ショート / T9 デコレーション / T10 ホール）を、モックの絵の部品から組み立てる。

実行: python3 ArtSource/scripts/generate_cake_sprites.py   （macOS。generate_sweet_sprites.py と同じ環境）

苺・絞りクリーム・ケーキの胴・顔は image.png の苺ケーキとロールケーキから切り出し、
ショートケーキの断面だけ描き起こす。出力形式は generate_sweet_sprites.py と同じ。
"""
import subprocess
import tempfile
from pathlib import Path

import cv2
import numpy as np

from generate_sweet_sprites import HERE, OUT, SPRITES, blush, cut, draw, erase_face, paint_eyes, to_cell


# ---- 重ね合わせの道具（層 = BGR と不透明度の組。float32） ----

def layer(img, mask):
    return img.astype(np.float32), mask.astype(np.float32) / 255


def paste(canvas, part, cx, bottom, width, flip=False, angle=0, shade=0.0):
    """部品を、底の中心が (cx, bottom)、幅が width になるように重ねる。shade > 0 で足元に影を落とす"""
    img, a = part
    ys, xs = np.where(a > .4)
    x0, x1, y1 = xs.min(), xs.max(), ys.max()
    s = width / (x1 - x0)
    M = cv2.getRotationMatrix2D(((x0 + x1) / 2, float(y1)), angle, s)
    if flip:
        M = M @ np.array([[-1, 0, x0 + x1], [0, 1, 0], [0, 0, 1]], np.float64)
    M[:, 2] += (cx - (x0 + x1) / 2, bottom - y1)
    h, w = canvas[1].shape
    pre = cv2.GaussianBlur(img, (0, 0), max(.01, .35 / s)) if s < 1 else img
    c = cv2.warpAffine(pre, M, (w, h), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    m = cv2.warpAffine(a, M, (w, h), flags=cv2.INTER_LINEAR)
    if shade:
        blob = cv2.GaussianBlur(np.roll(m, int(width * .05), 0), (0, 0), width * .06) * shade
        canvas[0][:] = canvas[0] * (1 - blob[..., None] * np.float32([.62, .55, .32]))
    canvas[0][:] = canvas[0] * (1 - m[..., None]) + np.clip(c, 0, 255) * m[..., None]
    canvas[1][:] = np.maximum(canvas[1], m)


def poly(shape, pts, blur=1.5):
    m = np.zeros(shape, np.uint8)
    cv2.fillPoly(m, [np.round(np.array(pts) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    return cv2.GaussianBlur(m, (0, 0), blur)


def smooth(pts, n=24):
    """閉じた点列を Catmull-Rom でなめらかにつなぐ"""
    p = np.array(pts, float)
    t = np.linspace(0, 1, n, endpoint=False)[:, None]
    out = []
    for i in range(len(p)):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (3 * b - a - 3 * c + d) * t ** 3))
    return np.vstack(out)


# ---- 苺ケーキ（作業倍率 1260x1120）から部品を取る ----

CX, BAND = 636, 762          # 胴の中心 x / オレンジの層の下端（中央）
LEFT, RIGHT = 216, 1056      # 胴の左右


def cake_parts(cake, mask, roll, roll_mask):
    sh = mask.shape
    berry = layer(cake, np.minimum(mask, poly(sh, smooth([(640, 57), (690, 85), (735, 150), (763, 215), (752, 262), (700, 268), (662, 246), (610, 275), (560, 272), (524, 225), (535, 170), (580, 95)]))))
    side = layer(cake, np.minimum(mask, poly(sh, smooth([(455, 87), (495, 108), (528, 150), (522, 205), (522, 240), (497, 246), (440, 272), (385, 235), (362, 208), (375, 150), (415, 100)]))))
    swirl = layer(cake, poly(sh, smooth([(661, 247), (678, 272), (716, 290), (745, 322), (750, 352), (728, 378), (694, 394), (655, 397), (612, 384), (584, 362), (580, 330), (604, 298), (644, 274)])))
    topping = layer(roll, np.minimum(roll_mask, poly(roll_mask.shape, smooth([(372, 46), (420, 80), (452, 138), (500, 132), (552, 170), (570, 225), (552, 280), (500, 288), (455, 284), (400, 296), (350, 290), (330, 318), (270, 326), (215, 300), (200, 250), (222, 190), (282, 160), (310, 85)]))))
    # クリームの裾に付いたロールケーキのピンクを外す（苺は残す）
    a = cv2.GaussianBlur(cv2.cvtColor(roll, cv2.COLOR_BGR2LAB)[..., 1].astype(np.float32), (0, 0), 2)
    yy = np.mgrid[0:a.shape[0], 0:a.shape[1]][0]
    trim = np.where(yy > 205, np.clip((150 - a) / 6, 0, 1), 1)
    return berry, side, swirl, (topping[0], topping[1] * trim.astype(np.float32))


def body(cake, mask, spec, glaze, height):
    """皿と飾りを外した胴だけのケーキ。glaze: 掛けチョコ等の色 (BGR)、height: オレンジの層より下の長さ"""
    h, w = mask.shape
    img = cake.astype(np.float32)
    # 胴の下のほうは左右の縁に飾りの苺がかかっているので、内側の色で埋める
    img[672:, :LEFT + 16] = img[672:, LEFT + 16:LEFT + 17]
    img[672:, RIGHT - 18:] = img[672:, RIGHT - 18:RIGHT - 17]
    x = np.arange(w)
    u = np.clip((x - CX) / ((RIGHT - LEFT) / 2), -1, 1)
    arc = np.sqrt(1 - u ** 2)
    seam = BAND - 34 + 42 * arc                       # 層の下端のカーブ
    y = np.mgrid[0:h, 0:w][0].astype(np.float32)
    row = np.stack([img[np.clip((seam + 5).astype(int), 0, h - 1), x, c] for c in range(3)], 1)
    row = cv2.GaussianBlur(row[None], (0, 0), 14)[0]
    t = np.clip((y - seam) / height, 0, 1)[..., None]
    cream = row[None] * (1 - .16 * t ** 2)
    k = np.clip((y - seam - 3) / 5, 0, 1)[..., None]
    img = img * (1 - k) + cream * k
    bottom = seam + height - 30 * (1 - arc)
    m = np.clip(bottom - y + .5, 0, 1) * 255
    side = np.zeros((h, w), np.float32)
    side[:, LEFT:RIGHT + 1] = 255
    top = (y < 672)
    m = np.minimum(m, np.where(top, mask, cv2.GaussianBlur(side, (0, 0), 1.5)))
    # 上の苺とクリームを外し、掛け物の上面を楕円で作る
    lid = np.zeros((h, w), np.uint8)
    cv2.ellipse(lid, (CX, 392), (434, 66), 0, 0, 360, 255, -1, cv2.LINE_AA)
    lid = cv2.GaussianBlur(lid, (0, 0), 1.5)
    m = np.where(y < 392, lid, m)
    flat = np.float32([128, 122, 236]) * (1.06 - .10 * np.clip((y - 326) / 130, 0, 1))[..., None]
    lk = (lid / 255 * np.clip((408 - y) / 8, 0, 1))[..., None]
    img = img * (1 - lk) + flat * lk
    # 掛け物の色替え: 明暗は残して色だけ移す（頬と口は除く）
    lab = cv2.cvtColor(np.clip(img, 0, 255).astype(np.uint8), cv2.COLOR_BGR2LAB).astype(np.float32)
    pink = np.clip((lab[..., 1] - 146) / 12, 0, 1)
    xx = np.broadcast_to(x, (h, w))
    rimlight = ((xx > 960) | (xx < 240)) & (y < 548)     # 縁の照り返しは薄いピンクなので広めに拾う
    pink = np.where(rimlight, np.clip((lab[..., 1] - 131) / 6, 0, 1), pink)
    pink[(y > 652) | ((np.abs(xx - CX) > 380) & (y > 565))] = 0
    keep = np.zeros((h, w), np.uint8)
    for cx, cy, rx, ry in spec["cheeks"] + spec["eyes"] + [spec["mouth"]]:
        cv2.ellipse(keep, (cx, cy), (rx + 9, ry + 9), 0, 0, 360, 255, -1)
    pink = cv2.GaussianBlur(pink * (1 - keep / 255.0), (0, 0), 1.2)[..., None]
    if glaze is not None:
        g, gain, spec_k = glaze
        light = (lab[..., 0] / 255 / .63)[..., None]
        shine = np.clip((lab[..., 0] - 188) / 55, 0, 1)[..., None] * spec_k
        col = np.float32(g) * np.clip(1 + (light - 1) * gain, 0, 1.6)
        img = img * (1 - pink) + (col * (1 - shine) + 250 * shine) * pink
    return np.clip(img, 0, 255), m.astype(np.float32) / 255


def shift(part, size, dx, dy, s=1.0):
    img, a = part
    M = np.float32([[s, 0, dx], [0, s, dy]])
    pre = cv2.GaussianBlur(img, (0, 0), .4 / s) if s < 1 else img
    return [cv2.warpAffine(pre, M, size, flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE).clip(0, 255),
            cv2.warpAffine(a, M, size, flags=cv2.INTER_LINEAR)]


def over(base, top):
    a = top[1][..., None]
    base[0][:] = base[0] * (1 - a) + top[0] * a
    base[1][:] = np.maximum(base[1], top[1])


def ring(canvas, part, cx, cy, rx, ry, n, width, a0, a1, shade=.5):
    """楕円に沿って部品を並べる。奥から手前の順に重ねる"""
    ang = np.radians(np.linspace(a0, a1, n))
    for a in sorted(ang, key=np.sin):
        depth = .86 + .14 * np.sin(a)
        paste(canvas, part, cx + rx * np.cos(a), cy + ry * np.sin(a), width * depth, flip=np.cos(a) < -.2, shade=shade)


def move(spec, dy, **kw):
    f = lambda l: [(x, y + dy, rx, ry) for x, y, rx, ry in l]
    return dict(spec, eyes=f(spec["eyes"]), cheeks=f(spec["cheeks"]), extra=f(spec.get("extra", [])), mouth=f([spec["mouth"]])[0], **kw)


def decoration(parts, cake, mask, spec):
    """T9: チョコがけの 2 段ケーキ"""
    berry, side, swirl, _ = parts
    dy = 330
    size = (1260, 1300)
    choco = ((38, 58, 112), 1.5, .85)
    low = body(cake, mask, spec, choco, 105)
    c = shift(low, size, 0, dy)
    clean = body(erase_cheeks(cake, spec), mask, spec, choco, 40)
    ring(c, swirl, CX, 408 + dy, 352, 50, 13, 158, 180, 360)
    brown = (np.float32([44, 70, 128]) * (swirl[0].mean(2, keepdims=True) / 205) ** 1.7, swirl[1])
    ring(c, brown, CX, 852 + dy, 388, 58, 13, 122, 2, 178)
    s = .60
    drop = dy + 440 - 800 * s
    over(c, shift(clean, size, CX * (1 - s), drop, s))
    ty = drop + 392 * s
    ring(c, swirl, CX, 420 + dy, 362, 52, 9, 160, 0, 180)
    ring(c, swirl, CX, ty + 8, 205, 26, 7, 104, 180, 360)
    paste(c, side, CX - 92, ty + 14, 126, shade=.4)
    paste(c, side, CX + 92, ty + 14, 126, flip=True, shade=.4)
    paste(c, berry, CX, ty + 22, 172, shade=.5)
    ring(c, swirl, CX, ty + 34, 208, 28, 6, 106, 8, 172)
    return c, move(spec, dy, quad=1.36, width=1.0)


def erase_cheeks(cake, spec):
    e = erase_face(cake, dict(spec, cheeks=[], extra=spec["extra"] + spec["cheeks"]))
    return e


def whole(parts, cake, mask, spec):
    """T10: 白いクリームに苺を山盛りにしたホールケーキ"""
    berry, side, swirl, _ = parts
    dy = 90
    size = (1260, 1120)
    white = ((228, 243, 255), .30, .5)
    c = shift(body(cake, mask, spec, white, 118), size, 0, dy)
    ring(c, swirl, CX, 392 + dy, 356, 48, 12, 160, 180, 360)
    y = 392 + dy
    for x, b, w, f in [(-250, -8, 190, 0), (-90, -30, 200, 1), (90, -30, 200, 0), (250, -8, 190, 1)]:
        paste(c, side, CX + x, y + b, w, flip=bool(f), shade=.45)
    for x, b, w, f in [(-120, -66, 205, 0), (120, -66, 205, 1)]:
        paste(c, side, CX + x, y + b, w, flip=bool(f), shade=.45)
    paste(c, berry, CX, y - 62, 232, shade=.5)
    for x, b, w, f in [(-176, 26, 200, 1), (0, 34, 220, 0), (176, 26, 200, 0)]:
        paste(c, berry if x == 0 else side, CX + x, y + b, w, flip=bool(f), shade=.5)
    ring(c, swirl, CX, y + 34, 366, 52, 9, 162, 0, 180)
    ring(c, swirl, CX, 872 + dy, 398, 62, 11, 150, 4, 176)
    return c, move(spec, dy, quad=1.12, width=1.0)


def shortcake(parts):
    """T8: 三角に切ったショートケーキ。断面を描き、上にロールケーキの苺とクリームをのせる"""
    w, h = 1100, 1120
    c = [np.zeros((h, w, 3), np.float32), np.zeros((h, w), np.float32)]
    rng = np.random.default_rng(5)
    tip, back = np.array([120, 560.]), np.array([905, 500.])
    H = 440
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u = (x - tip[0]) / (back[0] - tip[0])
    v = (y - (tip[1] + (back[1] - tip[1]) * u)) / H      # 断面の上から下へ 0〜1

    def blend(col, m):
        c[0][:] = c[0] * (1 - m[..., None]) + col * m[..., None]
        c[1][:] = np.maximum(c[1], m)

    # 外周のクリーム（右側の丸い面）と断面
    face = poly((h, w), smooth([(118, 575), (400, 540), (700, 517), (900, 502), (962, 520), (975, 620), (970, 860), (945, 935), (880, 950), (500, 978), (170, 1003), (124, 985), (114, 900), (112, 700)], 16)) / 255
    n1 = cv2.GaussianBlur(rng.standard_normal((h, w)).astype(np.float32), (0, 0), 2.2) * 5.5
    n2 = cv2.GaussianBlur(rng.standard_normal((h, w)).astype(np.float32), (0, 0), 7) * 14
    pits = np.clip(n1 - 1.0, 0, 1.2)
    sponge = np.float32([128, 200, 246]) + (n1 * 3 + n2 * 4 - pits * 26)[..., None] * np.float32([1, .85, .5])
    blend(sponge, face)
    wob = lambda f, a: (np.sin(x * f) + .6 * np.sin(x * f * 2.3 + 1)) * a
    cream = np.float32([214, 236, 253])
    band = lambda a, b, s=.012: np.clip((v - a) / s + .5, 0, 1) * np.clip((b - v) / s + .5, 0, 1)
    # 苺のクリーム層
    lay = band(.655 + wob(.021, .006), .835 + wob(.017, .006)) * face
    blend(np.broadcast_to(cream * .99, (h, w, 3)), lay)
    for i, uu in enumerate(np.linspace(.09, .90, 6)):
        px = tip[0] + uu * (back[0] - tip[0])
        py = tip[1] + (back[1] - tip[1]) * uu + .745 * H
        for (rx, ry), col in (((50, 31), (52, 44, 214)), ((38, 21), (96, 92, 240)), ((22, 9), (176, 190, 252))):
            m = np.zeros((h, w), np.uint8)
            cv2.ellipse(m, (int(px), int(py)), (rx, ry), -4 + (i % 3 - 1) * 5, 0, 360, 255, -1, cv2.LINE_AA)
            blend(np.broadcast_to(np.float32(col), (h, w, 3)), cv2.GaussianBlur(m, (0, 0), 2) / 255 * lay)
    # 断面の陰影: 層の境目と、左右・下の回り込み
    sh = np.exp(-((v - .665) / .018) ** 2) * .10 + np.exp(-((v - .85) / .02) ** 2) * .16 + np.clip((v - .86) / .2, 0, 1) * .16 + np.clip((.05 - u) / .05, 0, 1) * .10
    c[0][:] *= (1 - (sh * face)[..., None] * np.float32([1.2, 1, .55]))
    # 右の外周はクリームで覆う
    rim = np.clip((x - 893 - wob(.05, 0) - 5 * np.sin(y * .03)) / 5, 0, 1) * face
    r = np.clip((x - 893) / 82, 0, 1)
    blend(cream * (1.01 - .20 * r ** 2)[..., None], rim)
    # 上面と、断面へ垂れるクリーム
    top = smooth([(112, 566), (300, 470), (560, 376), (700, 350), (850, 372), (950, 440), (972, 510), (940, 548), (915, 612), (880, 588), (850, 556), (800, 570), (762, 640), (722, 628), (700, 574), (640, 572), (600, 606), (560, 598), (530, 580), (470, 586), (436, 660), (392, 668), (362, 604), (310, 592), (272, 626), (232, 622), (204, 600), (160, 622), (122, 606)], 14)
    tm = poly((h, w), top) / 255
    blob = cv2.GaussianBlur(np.roll(tm, 12, 0), (0, 0), 9) * face * (1 - tm)
    c[0][:] *= 1 - blob[..., None] * np.float32([.42, .32, .16])
    dist = cv2.distanceTransform((tm > .5).astype(np.uint8), cv2.DIST_L2, 5)
    edge = np.exp(-(dist / 15) ** 2)
    below = np.clip((y - (tip[1] + (back[1] - tip[1]) * u) + 14) / 40, 0, 1)     # 垂れた部分
    shade = 1.0 - .03 * below - .06 * edge * below - .02 * edge
    col = np.float32([222, 241, 255]) * shade[..., None] ** np.float32([1.6, 1.1, .7])
    hl = np.exp(-((dist - 20) / 6) ** 2) * below * .35
    blend(col * (1 - hl[..., None]) + 255 * hl[..., None], tm)
    paste(c, parts[3], 640, 560, 470, shade=.42)
    spec = dict(eyes=[(330, 734, 43, 49), (622, 714, 43, 49)], mouth=(476, 760, 47, 30),
                cheeks=[(262, 794, 38, 25), (692, 766, 38, 25)], quad=1.2, width=.98, paint=True)
    return c, spec


def save(name, canvas, spec):
    img, mask = canvas[0].clip(0, 255).astype(np.uint8), (canvas[1] * 255).astype(np.uint8)
    if spec.get("paint"):
        bare = blush(img, spec["cheeks"]).astype(np.uint8)
        open_eyes = paint_eyes(bare, spec)
        normal = draw(open_eyes, dict(spec, eyes=[]), "smile")
    else:
        bare, normal = erase_face(img, spec), img
        open_eyes = erase_face(img, dict(spec, eyes=[]))
    faces = [normal, draw(bare, spec, "blink"), draw(open_eyes, dict(spec, eyes=[]), "surprised"), draw(bare, spec, "squint")]
    c = [to_cell(f, mask, spec) for f in faces]
    cv2.imwrite(str(OUT / f"{name}.png"), np.vstack([np.hstack(c[:2]), np.hstack(c[2:])]))
    print(f"[sprites] {name}  絵の上端 = {spec['top']:.2f}（直径比。SweetSprites の top に書く）")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        tool = tmp / "mask"
        subprocess.run(["swiftc", str(HERE / "foreground_mask.swift"), "-o", str(tool)], check=True)
        spec = SPRITES["T11_GrandCake"]
        cake, mask = cut(spec["crop"], False, tool, tmp)
        roll, roll_mask = cut(SPRITES["T06_RollCake_Pink"]["crop"], False, tool, tmp)
        parts = cake_parts(cake, mask, roll, roll_mask)
        save("T08_Shortcake", *shortcake(parts))
        save("T09_DecorationCake", *decoration(parts, cake, mask, spec))
        save("T10_WholeCake", *whole(parts, cake, mask, spec))
