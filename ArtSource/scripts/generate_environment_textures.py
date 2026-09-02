"""環境テクスチャの生成（背景 / 大理石 / 反射用環境マップ）。

実行: python3 ArtSource/scripts/generate_environment_textures.py

出力（PoittoSweets/Assets/Textures/Environment/）:
  Backdrop.png     : image.png（モック）から UI を消した店内背景。カメラ正面のビルボードに貼る
  Marble_Albedo.png: タイル可能な暖色大理石（カウンター天面）
  StudioEnv.png    : 反射・環境光用の正距円筒図（暖色 + 右側の窓）。Unity 側で Cube として読み込む
"""
from pathlib import Path

import cv2
import numpy as np

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
MOCK = REPO_ROOT / "image.png"
OUT_DIR = REPO_ROOT / "PoittoSweets" / "Assets" / "Textures" / "Environment"


def make_backdrop():
    img = cv2.imread(str(MOCK))  # BGR
    h, w = img.shape[:2]
    mask = np.zeros((h, w), np.uint8)
    # UI 要素（モックに焼き込まれている）を消す領域
    cv2.circle(mask, (80, 95), 62, 255, -1)                 # ポーズボタン
    cv2.rectangle(mask, (318, 40), (640, 150), 255, -1)     # スコア 1,280
    cv2.rectangle(mask, (735, 15), (925, 245), 255, -1)     # NEXT カード（影含む）
    inpainted = cv2.inpaint(img, mask, 7, cv2.INPAINT_TELEA)
    # 修復領域はぼかして周囲の被写界深度ボケに馴染ませる
    blurred = cv2.GaussianBlur(inpainted, (0, 0), 9)
    soft = cv2.GaussianBlur(mask, (0, 0), 6).astype(np.float32)[..., None] / 255.0
    out = inpainted.astype(np.float32) * (1 - soft) + blurred.astype(np.float32) * soft
    out = cv2.resize(out, (1080, 1920), interpolation=cv2.INTER_LANCZOS4)
    cv2.imwrite(str(OUT_DIR / "Backdrop.png"), np.clip(out, 0, 255).astype(np.uint8))
    print("[env] Backdrop.png")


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
    make_marble()
    make_env()
