"""環境テクスチャの生成（背景 / 大理石 / 反射用環境マップ）。

実行: python3 ArtSource/scripts/generate_environment_textures.py

出力（PoittoSweets/Assets/Textures/Environment/）:
  Backdrop.png     : image.png（モック）から UI とお菓子を消した店内 + カウンター。カメラ正面のビルボードに貼る
  Marble_Albedo.png: タイル可能な暖色大理石（カウンター天面）
  StudioEnv.png    : 反射・環境光用の正距円筒図（暖色 + 右側の窓）。Unity 側で Cube として読み込む
"""
import sys
from pathlib import Path

import cv2
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.linalg import splu

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
MOCK = REPO_ROOT / "image.png"
OUT_DIR = REPO_ROOT / "PoittoSweets" / "Assets" / "Textures" / "Environment"


# カウンター天面の輪郭（モック画素）。Unity 側のカメラもこの遠近に合わせてある
def counter_edges(y):
    return 229 - 0.595 * (y - 390), 705 + 0.597 * (y - 390)


# 背景から消すもの（お菓子 + 影 / 弾道 / 着地リング / 発射ライン）。奥の大型ケーキは残す
ERASE = [
    (170, 400, 324, 530), (621, 396, 790, 520), (290, 475, 440, 585), (500, 480, 632, 590),
    (95, 488, 285, 660), (540, 513, 850, 745), (200, 583, 415, 745), (372, 545, 565, 645),
    (398, 620, 515, 1290), (0, 668, 345, 965), (430, 683, 640, 840), (555, 726, 850, 965),
    (585, 905, 941, 1125), (215, 1250, 660, 1600), (0, 1305, 941, 1392),
]
PAD_X, PAD_Y = 157, 194  # 横長（タブレット）/ 縦長（19.5:9）端末用の描き足し
BACKDROP_SCALE = 1.5


def harmonic_fill(img, mask):
    """mask 内を周囲の色からなめらかに補間する（ラプラス方程式。1/4 解像度で解く）"""
    h, w = img.shape[:2]
    sw, sh = w // 4, h // 4
    known = (mask == 0).astype(np.float32)
    # 境界のざらつきを拾わないよう、既知画素だけの平均で縮小する
    num = cv2.GaussianBlur(img * known[..., None], (0, 0), 5)
    den = cv2.GaussianBlur(known, (0, 0), 5)
    small = cv2.resize(num / np.maximum(den, 1e-4)[..., None], (sw, sh), interpolation=cv2.INTER_AREA)
    m = cv2.resize(mask, (sw, sh), interpolation=cv2.INTER_AREA) > 0
    idx = -np.ones((sh, sw), int)
    idx[m] = np.arange(m.sum())
    rows, cols, vals = [], [], []
    rhs = np.zeros((m.sum(), 3))
    for y, x in zip(*np.nonzero(m)):
        i, n = idx[y, x], 0
        for yy, xx in ((y - 1, x), (y + 1, x), (y, x - 1), (y, x + 1)):
            if not (0 <= yy < sh and 0 <= xx < sw):
                continue
            n += 1
            if m[yy, xx]:
                rows.append(i); cols.append(idx[yy, xx]); vals.append(-1.0)
            else:
                rhs[i] += small[yy, xx]
        rows.append(i); cols.append(i); vals.append(n)
    A = csr_matrix((vals, (rows, cols)), shape=(m.sum(),) * 2).tocsc()
    small[m] = splu(A).solve(rhs)
    return cv2.resize(small, (w, h), interpolation=cv2.INTER_CUBIC)


def blend(img, fill, mask, feather):
    a = cv2.GaussianBlur(mask, (0, 0), feather).astype(np.float32) / 255.0
    a = np.maximum(a, (mask > 0).astype(np.float32))[..., None]
    return img * (1 - a) + fill * a


def make_backdrop():
    img = cv2.imread(str(MOCK)).astype(np.float32)  # BGR
    h, w = img.shape[:2]

    # --- 1. カウンター上のお菓子と弾道を消す ---
    mask = np.zeros((h, w), np.uint8)
    for x0, y0, x1, y1 in ERASE:
        mask[y0:y1, x0:x1] = 255
    ys, xs = np.mgrid[0:h, 0:w]
    left, right = counter_edges(ys)
    inside = np.minimum(xs - left, right - xs)
    keep = np.where(ys < 1200, np.clip((inside - 6) / 5, 0, 1), 1.0)[..., None]
    original = img.copy()
    mask[(xs < left + 9) & (ys < 1200)] = 0   # カウンターの縁のハイライトは残す
    mask[(xs > right - 9) & (ys < 1200)] = 0
    # カウンターの外の色（床や棚）が縁から混ざらないよう、外側も「未知」として解く
    outside = ((inside < 11) & (ys < 1200)) | (ys < 378)
    fill = harmonic_fill(img, np.where(outside, 255, mask).astype(np.uint8))
    # 大理石の質感: お菓子の無い範囲から細かい模様だけを取り出して重ねる
    patch = img[955:1300, 5:385]
    detail = patch - cv2.GaussianBlur(patch, (0, 0), 14)
    detail = np.concatenate([detail, detail[:, ::-1]], 1)
    detail = np.concatenate([detail, detail[::-1]], 0)
    reps = (h // detail.shape[0] + 1, w // detail.shape[1] + 1, 1)
    fill = fill + np.tile(detail, reps)[:h, :w]
    img = blend(img, fill, mask, 7)
    img = img * keep + original * (1 - keep)

    # --- 2. UI を消す（壁や柱は縦の模様なので、上下の画素を縦方向に補間） ---
    for x0, y0, x1, y1 in ((326, 48, 630, 164), (26, 40, 134, 150), (738, 30, 920, 244)):
        top = cv2.GaussianBlur(img[y0 - 8:y0], (0, 0), 2).mean(0)
        bottom = cv2.GaussianBlur(img[y1:y1 + 8], (0, 0), 2).mean(0)
        t = np.linspace(0, 1, y1 - y0)[:, None, None]
        layer = img.copy()
        layer[y0:y1] = top[None] * (1 - t) + bottom[None] * t
        m = np.zeros((h, w), np.uint8)
        m[y0:y1, x0:x1] = 255
        soft = cv2.GaussianBlur(m, (0, 0), 3).astype(np.float32)[..., None] / 255
        img = img * (1 - soft) + layer * soft

    # --- 3. 端末比率ちがいに備えて上下左右を描き足す（鏡像 + ぼかし） ---
    gy, gx = np.mgrid[-PAD_Y:h + PAD_Y, -PAD_X:w + PAD_X].astype(np.float32)
    mx = np.where(gx < 0, -gx, np.where(gx > w - 1, 2 * (w - 1) - gx, gx))
    my = np.where(gy < 0, -gy, np.where(gy > h - 1, 2 * (h - 1) - gy, gy))
    # 横の描き足し: カウンターの縁を画面外までまっすぐ延ばし、その上側は床や壁で埋める（鏡像だと V 字に折れる）
    def edge_y(x):
        return np.where(x < w / 2, 390 + (229 - x) / 0.595, 390 + (x - 705) / 0.597)
    side = (gx < 0) | (gx > w - 1)
    room = side & (gy < edge_y(gx))
    my = np.where(room, np.minimum(my, edge_y(mx) - 14), my).astype(np.float32)
    big = cv2.remap(img.astype(np.float32), mx.astype(np.float32), my, cv2.INTER_LINEAR)
    inner = np.zeros(big.shape[:2], np.float32)
    inner[PAD_Y:PAD_Y + h, PAD_X:PAD_X + w] = 1
    dist = cv2.distanceTransform((inner == 0).astype(np.uint8), cv2.DIST_L2, 5)
    a = np.clip(dist / 40, 0, 1)[..., None]
    big = big * (1 - a) + cv2.GaussianBlur(big, (0, 0), 14) * a

    out = cv2.resize(big, None, fx=BACKDROP_SCALE, fy=BACKDROP_SCALE, interpolation=cv2.INTER_LANCZOS4)
    cv2.imwrite(str(OUT_DIR / "Backdrop.png"), np.clip(out, 0, 255).astype(np.uint8))
    print("[env] Backdrop.png", out.shape)


def tileable_noise(size, cell, rng):
    """周期的な補間ノイズ（低解像度乱数を滑らかに拡大。端で折り返すのでタイル可能）"""
    n = size // cell
    coarse = rng.random((n, n)).astype(np.float32)
    big = np.tile(coarse, (3, 3))  # 3x3 に並べて拡大 → 中央を切り出すと継ぎ目が消える
    up = cv2.resize(big, (size * 3, size * 3), interpolation=cv2.INTER_CUBIC)
    return up[size:size * 2, size:size * 2]


def fbm(size, rng, octaves=(256, 128, 64, 32, 16), gains=(1.0, 0.5, 0.25, 0.125, 0.06)):
    acc = np.zeros((size, size), np.float32)
    for cell, gain in zip(octaves, gains):
        acc += (tileable_noise(size, cell, rng) - 0.5) * gain
    return acc / sum(gains)


def make_marble(size=1024):
    rng = np.random.default_rng(7)
    base = np.array([230, 205, 182], np.float32)   # クリーム（ライティングで暖色に寄る前提）
    warm = np.array([222, 189, 160], np.float32)   # 淡いベージュの雲模様
    vein = np.array([190, 160, 132], np.float32)   # 細い筋

    cloud = fbm(size, rng)
    cloud = (cloud - cloud.min()) / (cloud.max() - cloud.min())
    col = base[None, None] * (1 - cloud[..., None] * 0.55) + warm[None, None] * (cloud[..., None] * 0.55)

    # 筋: ドメインワープしたノイズのゼロ交差付近を細く抜く
    warp = fbm(size, rng, octaves=(128, 64, 32), gains=(1, 0.5, 0.25))
    ys, xs = np.mgrid[0:size, 0:size].astype(np.float32)
    field = np.sin((xs + warp * 380) * 2 * np.pi / size * 2 + (ys + warp * 260) * 2 * np.pi / size * 1) \
        + 0.6 * np.sin((ys - warp * 300) * 2 * np.pi / size * 3 + warp * 6)
    ridge = np.exp(-(field / 0.06) ** 2)
    ridge *= 0.5 + 0.5 * cloud  # 濃淡にムラ
    ridge = cv2.GaussianBlur(ridge, (0, 0), 1.2)
    col = col * (1 - ridge[..., None] * 0.30) + vein[None, None] * (ridge[..., None] * 0.30)

    grain = (rng.random((size, size)).astype(np.float32) - 0.5) * 4
    col = np.clip(col + grain[..., None], 0, 255).astype(np.uint8)
    cv2.imwrite(str(OUT_DIR / "Marble_Albedo.png"), cv2.cvtColor(col, cv2.COLOR_RGB2BGR))
    print("[env] Marble_Albedo.png")


def make_env(w=1024, h=512):
    """反射用の正距円筒マップ。上: 暖かい天井光、右: 大きな窓、下: 暗い木の床"""
    lon = (np.arange(w) / w - 0.5) * 2 * np.pi   # -pi..pi（0 が正面 +Z）
    lat = (0.5 - np.arange(h) / h) * np.pi        # +pi/2 (上) .. -pi/2 (下)
    LON, LAT = np.meshgrid(lon, lat)
    t = (np.sin(LAT) + 1) / 2                      # 0 下 .. 1 上
    ground = np.array([0.30, 0.20, 0.14])
    horizon = np.array([0.92, 0.80, 0.66])
    sky = np.array([1.05, 0.98, 0.90])
    lo = np.clip(t[..., None] / 0.5, 0, 1)
    hi = np.clip((t[..., None] - 0.5) / 0.5, 0, 1)
    img = np.where(t[..., None] < 0.5,
                   ground + (horizon - ground) * lo ** 0.6,
                   horizon + (sky - horizon) * hi ** 0.8)
    # 窓（右手前寄り、やや上）
    def blob(lon0, lat0, size, gain, color):
        d = np.arccos(np.clip(np.sin(LAT) * np.sin(lat0) + np.cos(LAT) * np.cos(lat0) * np.cos(LON - lon0), -1, 1))
        g = np.exp(-(d / size) ** 2) * gain
        return g[..., None] * np.array(color)
    img = img + blob(np.radians(75), np.radians(18), 0.55, 2.2, [1.0, 0.92, 0.80])   # 窓
    img = img + blob(np.radians(0), np.radians(80), 0.6, 0.8, [1.0, 0.95, 0.85])     # 天井のペンダントライト群
    img = img + blob(np.radians(-120), np.radians(10), 0.7, 0.35, [1.0, 0.85, 0.75]) # 左奥のショーケース照明
    img = np.clip(img, 0, 1) ** (1 / 2.2)  # sRGB 相当へ
    cv2.imwrite(str(OUT_DIR / "StudioEnv.png"), cv2.cvtColor((img * 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
    print("[env] StudioEnv.png")


if __name__ == "__main__":
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    make_backdrop()
    if "--backdrop-only" not in sys.argv:
        make_marble()
        make_env()
