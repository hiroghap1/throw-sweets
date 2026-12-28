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
    # お店ごとのクロス（夜は、同じ柄を落ちついた色で）
    "Sea": ((250, 253, 255), (132, 200, 232), (255, 255, 255), (255, 250, 244), "stripes"),
    "SeaNight": ((206, 216, 242), (112, 140, 206), (244, 246, 255), (246, 246, 255), "stripes"),
    "Sakura": ((255, 238, 240), (247, 176, 196), (255, 252, 246), (255, 250, 246), "petals"),
    "SakuraNight": ((222, 200, 228), (232, 150, 190), (250, 242, 250), (252, 244, 250), "petals"),
    "Castle": ((240, 230, 252), (196, 172, 236), (255, 252, 246), (255, 236, 186), "royal"),
    "CastleNight": ((196, 184, 232), (150, 126, 208), (246, 240, 255), (255, 232, 176), "royal"),
    "Forest": ((243, 249, 226), (166, 208, 136), (255, 253, 244), (255, 252, 236), "honeycomb"),   # はちみつの黄色が見えるよう、地は緑
    "ForestNight": ((196, 216, 214), (112, 154, 158), (244, 248, 246), (246, 250, 240), "honeycomb"),
    "Snow": ((204, 232, 246), (128, 186, 220), (255, 255, 255), (255, 250, 248), "snow"),
    "SnowNight": ((166, 184, 228), (104, 126, 196), (242, 246, 255), (244, 246, 255), "snow"),
    "Choco": ((255, 229, 229), (172, 108, 82), (255, 252, 246), (255, 240, 226), "hearts"),
    "ChocoNight": ((222, 196, 216), (134, 88, 104), (250, 242, 248), (250, 232, 236), "hearts"),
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
    elif kind == "stripes":                                                       # 縦じまと、ところどころに貝がら
        n = 11
        u = (x / W * n) % 1                                                      # 真ん中は白
        rgb = mix(rgb, dark, np.clip((.25 - np.abs(u - .5)) * W / n * PX / 1.5 + .5, 0, 1) * .68)
        row = np.floor((s + .25) / (TILE / 4))
        dx = (x + (row % 2 + 1) * W / n) % (2 * W / n) - W / n
        dy = s + .25 - (row + .5) * TILE / 4
        dy = -dy / 1.3 + .060                                                    # 扇を奥に向けて開く。斜めから見るとつぶれるので、少し縦長に
        r, a = np.hypot(dx, dy), np.arctan2(dx, dy)
        fan = np.where(np.abs(a) < .86, r - .112 - .009 * np.abs(np.cos(a * 6.4)), np.maximum(np.abs(dx) * .65 - dy * .76, r - .112))
        foot = np.hypot(np.maximum(np.abs(dx) - .018, 0), dy + .002) - .010       # つけ根
        k = smooth(np.minimum(fan, foot) - .004)
        rgb = mix(rgb, (255, 178, 166), k)
        ribs = np.clip(1 - np.abs((a / .30 + .5) % 1 - .5) * r / .008, 0, 1) * (r > .03) * (np.abs(a) < .80)
        rgb = mix(rgb, (255, 234, 226), k * ribs * .85)
    elif kind == "petals":                                                        # 桜の花と、ちる花びら
        def flower(dx, dy, r, turn):
            c, sn = np.cos(turn), np.sin(turn)
            dx, dy = dx * c - dy * sn, dx * sn + dy * c
            a = (np.arctan2(dx, -dy) + np.pi / 5) % (2 * np.pi / 5) - np.pi / 5
            d = np.hypot(dx, dy)
            px, py = d * np.sin(a), d * np.cos(a)
            petal = np.hypot(px / .40, (py - r * .56) / .56) - r * .92             # だ円の花びら
            notch = r * .16 - np.hypot(px, py - r * 1.10)                          # 先の切れこみ
            return np.maximum(petal * .45, notch), d
        dx, dy = grid(x, s - .13, TILE / 6)
        f, d = flower(dx, dy, .135, .25)
        k = smooth(f)
        rgb = mix(rgb, dark, k)
        rgb = mix(rgb, (255, 226, 236), k * np.exp(-(d / .06) ** 2) * .9)
        rgb = mix(rgb, (255, 214, 120), smooth(d - .018))
        ex, ey = grid(x + TILE / 6, s - .13, TILE / 6)
        c, sn = np.cos(.9), np.sin(.9)
        ux, uy = ex * c - ey * sn, ex * sn + ey * c
        rgb = mix(rgb, dark, smooth((np.hypot(ux / .58, uy) - .052) * .6) * .75)
    elif kind == "royal":                                                         # ひし形のキルトと、金の星
        p = TILE / 6
        u, v = (x + s) / p, (x - s) / p
        q = lambda t: np.abs(t - np.round(t)) * p / np.sqrt(2)
        odd = (np.floor(u) + np.floor(v)) % 2
        rgb = mix(rgb, dark, odd * .42)
        line = np.minimum(q(u), q(v))
        rgb = mix(rgb, (255, 252, 246), smooth(line - .006) * .85)
        cu, cv_ = np.round(u), np.round(v)
        dx, dy = (u - cu + v - cv_) * p / 2, (u - cu - v + cv_) * p / 2
        rgb = mix(rgb, (246, 208, 124), smooth(star(dx, dy, .072)) * (cu % 2 == 0))
    elif kind == "honeycomb":                                                     # 六角形のマスと、デイジーの花
        a, wide = TILE / 9, .80                                                   # 斜めから見るとつぶれるので、奥行きは長め
        u, v = x / (a * wide), (s + a * .5) / a
        best = None
        for shift in (0, 1):                                                      # 2 組の並びのうち、近いほうの中心
            cx = np.round(u / np.sqrt(3) - shift * .5) + shift * .5
            cy = np.round(v / 3 - shift * .5) + shift * .5
            dx, dy = u - cx * np.sqrt(3), v - cy * 3
            d = np.maximum(np.abs(dx), np.abs(dx) * .5 + np.abs(dy) * np.sqrt(3) / 2)
            if best is None:
                best = (d, dx, dy, cx, cy)
            else:
                k = d < best[0]
                best = tuple(np.where(k, p, q) for p, q in zip((d, dx, dy, cx, cy), best))
        d, dx, dy, cx, cy = best
        pick = (np.round(cx * 2) * 2 + np.round(cy * 2) % 6 * 3) % 7              # 奥行きは 3 段（= 6）で一周する
        gap = np.sqrt(3) / 2 - d                                                  # ふちまでの距離
        cell = np.clip((gap - .10) * a * PX / 2 + .5, 0, 1)
        rgb = mix(rgb, dark, (1 - cell) * .55 + cell * np.isin(pick, (1, 4)) * .38)
        rgb = mix(rgb, (255, 224, 130), cell * (pick == 3) * (.85 if "Night" not in name else .55))
        r0, th = np.hypot(dx, dy), np.arctan2(dy, dx)
        petal = np.clip((.34 + .13 * np.abs(np.cos(th * 4)) - r0) * a * PX / 2 + .5, 0, 1) * (pick == 0)
        rgb = mix(rgb, (255, 255, 252), petal)
        rgb = mix(rgb, (255, 200, 70), np.clip((.16 - r0) * a * PX / 2 + .5, 0, 1) * (pick == 0))
    elif kind == "snow":                                                          # 雪の結晶と、赤い実
        def flake(dx, dy, r):
            dy = dy / 1.3                                                         # 斜めから見るとつぶれるので、少し縦長に
            d, a = np.hypot(dx, dy), np.arctan2(dy, dx)
            a = np.abs((a + np.pi / 6) % (np.pi / 3) - np.pi / 6)                  # 6 本の枝を 1 本に重ねる
            u, v = d * np.cos(a), d * np.sin(a)
            seg = lambda ax, ay, bx, by, w: np.hypot(u - ax - (bx - ax) * np.clip(((u - ax) * (bx - ax) + (v - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1),
                                                     v - ay - (by - ay) * np.clip(((u - ax) * (bx - ax) + (v - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1)) - w
            w = r * .075
            return np.minimum.reduce([seg(0, 0, r, 0, w), seg(r * .48, 0, r * .72, r * .26, w * .9), seg(r * .74, 0, r * .90, r * .17, w * .8), d - r * .17])
        dx, dy = grid(x, s - .20, TILE / 6)
        big = flake(dx, dy, .150)
        rgb = mix(rgb, dark, np.exp(-(np.maximum(big, 0) / .020) ** 2) * .20)      # うすい影で、白を浮かせる
        rgb = mix(rgb, (255, 255, 255), smooth(big) * (.58 if "Night" in name else .78))   # お菓子より目立たないように
        ex, ey = grid(x + TILE / 6, s - .20, TILE / 6)
        ey = ey / 1.3
        berry = np.minimum.reduce([np.hypot(ex - px, ey - py) - .021 for px, py in ((-.024, .012), (.024, .012), (0, -.028))])
        rgb = mix(rgb, (240, 112, 124), smooth(berry) * .92)
        for px, py, sw, sh in ((-.062, -.020, .034, .015), (.062, -.020, .034, .015)):   # ひいらぎの葉
            rgb = mix(rgb, (112, 186, 154), smooth((np.hypot((ex - px) / sw, (ey - py) / sh) - 1) * sh) * .9)
    elif kind == "hearts":                                                        # チョコのハートと、小さなピンクのハート
        t = np.linspace(0, 2 * np.pi, 720, endpoint=False)                        # 輪郭を、中心からの向きごとの長さにしておく
        hx, hy = np.sin(t) ** 3, -(13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 16
        ang, rad = np.arctan2(hy, hx), np.hypot(hx, hy)
        order = np.argsort(ang)
        ring = np.interp(np.linspace(-np.pi, np.pi, 720, endpoint=False), ang[order], rad[order], period=2 * np.pi)
        ring = np.convolve(np.r_[ring[-24:], ring, ring[:24]], np.hanning(29) / np.hanning(29).sum(), "same")[24:-24]   # とがったところを丸く

        def love(dx, dy, r):
            dy = dy / 1.22                                                        # 斜めから見るとつぶれるので、少し縦長に
            a = np.arctan2(dy, dx)
            return np.hypot(dx, dy) - r * np.interp(a.ravel(), np.linspace(-np.pi, np.pi, 721), np.r_[ring, ring[0]]).reshape(a.shape)
        dx, dy = grid(x, s - .19, TILE / 6)
        big = love(dx, dy, .128)
        rgb = mix(rgb, dark, smooth(big) * (.66 if "Night" in name else .64))
        shine = np.hypot((dx + .050) / 1.0, (dy + .062) / 1.3) - .017             # つや
        rgb = mix(rgb, (255, 246, 240), smooth(shine) * .60)
        ex, ey = grid(x + TILE / 6, s - .19, TILE / 6)
        rgb = mix(rgb, (246, 150, 168), smooth(love(ex, ey, .070)) * .80)
        for px, py in ((-.115, 0), (.115, 0), (0, -.135), (0, .135)):               # まわりの小さな水玉
            rgb = mix(rgb, (246, 170, 184), smooth(np.hypot(ex - px, (ey - py) / 1.3) - .012) * .70)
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
        out = OUT if n in ("Pink", "Mint", "Night") else OUT.parents[1] / "Resources" / "Shops"
        out.mkdir(parents=True, exist_ok=True)
        cv2.imwrite(str(out / f"Cloth{n}_End.png"), draw(n, END, 0))
        cv2.imwrite(str(out / f"Cloth{n}_Tile.png"), draw(n, TILE, END))
        print(n)
    if not only or "Ribbon" in only:
        ribbon()
