"""お菓子の入った箱の絵。丸い窓から、中で眠っているお菓子が見える。

実行: python3 ArtSource/scripts/generate_box_sprites.py   （先に generate_sweet_sprites / generate_cake_sprites / generate_cupcake_sprite）
出力: PoittoSweets/Assets/Textures/Sweets/Box_T<中身のティア>.png 1024x512, 左 = ふつうの箱 / 右 = リボンつき（2 回で開く）
形を数式で定義してレイマーチで陰影を付ける（カップケーキ・猫と同じ方法）。
"""
import cv2
import numpy as np

from generate_sweet_sprites import OUT, to_cell

W, H, SS = 900, 1150, 2
SCALE, PITCH, BASE = 800, np.radians(17), .90
WINDOW = (0, .355, .255)          # 窓の中心 (x, y) と半径
QUAD = 1.6                        # Phase1SceneSetup.BoxQuad と一致させる


def rbox(p, c, half, r):
    q = np.stack([np.abs(p[i] - c[i]) - (half[i] - r) for i in range(3)])
    return np.sqrt((np.maximum(q, 0) ** 2).sum(0)) + np.minimum(q.max(0), 0) - r


def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def ellipsoid(p, c, r):
    q = np.stack([(p[i] - c[i]) / r[i] for i in range(3)])
    k = np.sqrt((q ** 2).sum(0))
    g = np.sqrt(((q / np.float32(r)[:, None]) ** 2).sum(0))
    return k * (k - 1) / np.maximum(g, 1e-4)


def scene(p, ribbon):
    """0 = 箱, 1 = ふた, 2 = 窓のふち, 3 = リボン"""
    x, y, z = p
    parts = [rbox(p, (0, .345, 0), (.455, .345, .36), .055), rbox(p, (0, .74, 0), (.50, .10, .405), .05)]
    ring = np.hypot(np.hypot(x - WINDOW[0], y - WINDOW[1]) - WINDOW[2] - .012, z - .365) - .034
    parts.append(ring)
    if ribbon:
        band = np.minimum(rbox(p, (0, .74, 0), (.085, .112, .417), .012), rbox(p, (0, .74, 0), (.512, .112, .085), .012))
        m = (np.abs(x), y, z)
        c, s = np.cos(.42), np.sin(.42)                                      # 輪を外側へ持ち上げる
        rx, ry = m[0] * c + (y - .86) * s, -m[0] * s + (y - .86) * c
        loop = np.hypot(np.hypot((rx - .20) / 1.35, ry) - .085, np.maximum(np.abs(z - .05) - .055, 0)) - .036
        band = smin(np.minimum(band, loop), ellipsoid(p, (0, .885, .06), (.078, .070, .085)), .02)
    else:
        band = ellipsoid(p, (0, .845, 0), (.001, .001, .001)) + 9
    parts.append(band)
    return np.stack(parts)


def render(ribbon):
    w, h = W * SS, H * SS
    v, u = np.mgrid[0:h, 0:w].astype(np.float32)
    s = SCALE * SS
    sx, sy = (u - w / 2) / s, (h * BASE - v) / s
    c, n = np.cos(PITCH), np.sin(PITCH)
    d = np.array([0, -n, -c], np.float32)
    o = np.stack([sx, sy * c - 3 * d[1], -sy * n - 3 * d[2]]).reshape(3, -1)
    t = np.full(o.shape[1], 1.6, np.float32)
    live, hit = np.arange(o.shape[1]), np.zeros(o.shape[1], bool)
    for _ in range(110):
        dist = scene(o[:, live] + d[:, None] * t[live], ribbon).min(0)
        near = dist < .0008
        hit[live[near]] = True
        t[live] += np.where(near, 0, np.maximum(dist, .0006) * .85)
        live = live[~near & (t[live] < 5)]
        if not len(live):
            break
    idx = np.where(hit)[0]
    p = o[:, idx] + d[:, None] * t[idx]
    part = scene(p, ribbon).argmin(0)
    e = .003
    f = lambda q: scene(q, ribbon).min(0)
    N = np.stack([f(p + e * a[:, None]) - f(p - e * a[:, None]) for a in np.eye(3, dtype=np.float32)])
    N /= np.maximum(np.linalg.norm(N, axis=0), 1e-6)
    x, y, z = p
    unit = lambda q: np.array(q, float) / np.linalg.norm(q)
    light = lambda q: (N * unit(q)[:, None]).sum(0)
    spec = lambda k: np.clip((N * unit(unit([.45, .95, .75]) - d)[:, None]).sum(0), 0, 1) ** k
    ao = np.ones(len(idx))
    for q, k in ((.03, .8), (.08, .7), (.18, .5)):
        ao -= k * np.clip(q - f(p + N * q), 0, q) / q * .42
    ao = np.clip(ao, .4, 1)
    lit = .62 + .42 * np.clip((light([.45, .95, .75]) + .4) / 1.4, 0, 1) + .08 * np.clip(light([-.8, .2, .7]), 0, 1)
    col = lambda q: np.float32(q)[:, None]
    # 箱: 水色に白い水玉。ふた: クリーム色
    gx, gy = (x + .455) / .13, y / .13
    odd = np.floor(gy) % 2 * .5
    dot = np.clip((.27 - np.hypot((gx + odd) % 1 - .5, gy % 1 - .5)) / .06, 0, 1) * (np.abs(N[2]) > .6)
    blue, cream, red, white = col([228, 196, 146]), col([224, 240, 255]), col([112, 88, 240]), col([246, 250, 255])
    c_box = blue * (1 - .75 * dot) + white * .75 * dot
    c_lid = col([214, 216, 255])
    rgb = np.choose(part[None], [c_box, c_lid, cream, red]) * lit * ao ** col([1.0, .85, .6])
    rgb = rgb + 255 * np.choose(part, [.05 * spec(12), .06 * spec(12), .20 * spec(30), .28 * spec(34)])
    img, mask = np.zeros((h * w, 3), np.float32), np.zeros(h * w, np.float32)
    img[idx], mask[idx] = rgb.T, 1
    img = cv2.resize(img.reshape(h, w, 3), (W, H), interpolation=cv2.INTER_AREA)
    mask = cv2.resize(mask.reshape(h, w), (W, H), interpolation=cv2.INTER_AREA)
    return np.clip(img / np.maximum(mask, 1e-3)[..., None], 0, 255), mask


def at(x, y, z):
    return W / 2 + SCALE * x, H * BASE - SCALE * (y * np.cos(PITCH) - z * np.sin(PITCH))


def fill_window(img, art):
    """窓の中: 暖かい色の奥に、眠っているお菓子"""
    cx, cy = at(WINDOW[0], WINDOW[1], .36)
    rx, ry = WINDOW[2] * SCALE, WINDOW[2] * SCALE * np.cos(PITCH)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    r = np.sqrt(((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2)
    k = np.clip((1 - r) * 40, 0, 1)[..., None]
    deep = np.clip((yy - cy) / ry * .5 + .5, 0, 1)[..., None]
    inside = np.float32([150, 196, 242]) * (1 - deep) + np.float32([190, 226, 255]) * deep
    n = art.shape[0] // 2
    face = art[:n, n:].astype(np.float32)                                    # 瞬き = 眠っている顔
    ys, xs = np.where(face[..., 3] > 60)
    face = face[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    size = 1.72 * ry / max(face.shape[:2])
    face = cv2.resize(face, None, fx=size, fy=size, interpolation=cv2.INTER_AREA)
    fh, fw = face.shape[:2]
    x0, y0 = round(cx - fw / 2), round(cy + ry * .90 - fh)
    a = face[..., 3:] / 255
    shadow = np.exp(-(((xx - cx) / (fw * .46)) ** 2 + ((yy - (y0 + fh - 8)) / (ry * .16)) ** 2))[..., None] * .35
    inside = inside * (1 - shadow) + np.float32([60, 96, 150]) * shadow
    spot = inside[y0:y0 + fh, x0:x0 + fw]
    spot[:] = spot * (1 - a) + face[..., :3] * a
    inside *= (1 - .28 * np.clip((r - .72) / .28, 0, 1) ** 1.5)[..., None]    # ふちの影
    u = ((xx - cx) + (yy - cy) * .9) / rx                                    # ガラスの照り
    glare = np.clip(1 - np.abs(u + .72) / .13, 0, 1) * .42 + np.clip(1 - np.abs(u + .44) / .045, 0, 1) * .30
    inside = inside + (255 - inside) * (np.clip(glare, 0, 1) * np.clip((.93 - r) * 8, 0, 1))[..., None]
    return img * (1 - k) + inside * k


if __name__ == "__main__":
    shells = [render(False), render(True)]
    for path in sorted(OUT.glob("T*.png"))[4:10]:                              # 中身に使うのは T5〜T10
        art = cv2.imread(str(path), cv2.IMREAD_UNCHANGED)
        cells = []
        for img, mask in shells:
            spec = dict(quad=QUAD, width=1.0, cell=512)
            cells.append(to_cell(np.clip(fill_window(img, art), 0, 255).astype(np.uint8), (mask * 255).astype(np.uint8), spec))
        cv2.imwrite(str(OUT / f"Box_{path.name[:3]}.png"), np.hstack(cells))
        print("[box]", path.name[:3], f"絵の上端 = {spec['top']:.2f}")
