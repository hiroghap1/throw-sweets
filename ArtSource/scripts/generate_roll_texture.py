"""ロールケーキ断面（渦巻き）テクスチャの生成 → Assets/Textures/RollEnd_Albedo.png

実行: python3 ArtSource/scripts/generate_roll_texture.py
断面の平面 UV（u,v = 0..1 が直径）に貼る。外周 8% はチョコ被覆、内側はスポンジ + クリームの渦。
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
OUT = REPO_ROOT / "PoittoSweets" / "Assets" / "Textures" / "RollEnd_Albedo.png"

N = 512
CHOCO = np.array([96, 52, 26], np.float32)
SPONGE = np.array([176, 108, 62], np.float32)
CREAM = np.array([252, 242, 222], np.float32)


def main():
    ys, xs = np.mgrid[0:N, 0:N].astype(np.float32)
    x = (xs + 0.5) / N * 2 - 1
    y = (ys + 0.5) / N * 2 - 1
    r = np.sqrt(x * x + y * y)
    a = np.arctan2(y, x)
    # アルキメデス螺旋: 半径 r における螺旋位相
    turns = 2.6
    phase = (r * turns * 2 * math.pi - a) % (2 * math.pi)
    band = np.abs(phase - math.pi) / math.pi  # 0=渦の中心線 .. 1
    cream_w = 0.42
    cream = np.clip((cream_w - band) / 0.10 + 0.5, 0, 1)
    cream *= np.clip((0.90 - r) / 0.05, 0, 1)   # 外周付近は消す
    cream *= np.clip((r - 0.06) / 0.05, 0, 1)   # 中心は消す
    col = SPONGE[None, None] * (1 - cream[..., None]) + CREAM[None, None] * cream[..., None]
    # 中心の小さなクリーム
    core = np.clip((0.10 - r) / 0.03, 0, 1)
    col = col * (1 - core[..., None]) + CREAM[None, None] * core[..., None]
    # 外周のチョコ被覆
    shell = np.clip((r - 0.90) / 0.02, 0, 1)
    col = col * (1 - shell[..., None]) + CHOCO[None, None] * shell[..., None]
    # スポンジの粒感
    rng = np.random.default_rng(3)
    grain = (rng.random((N, N)).astype(np.float32) - 0.5) * 10 * (1 - cream) * (1 - shell)
    col = np.clip(col + grain[..., None], 0, 255).astype(np.uint8)
    Image.fromarray(col, "RGB").save(OUT)
    print(f"[roll] {OUT}")


if __name__ == "__main__":
    main()
