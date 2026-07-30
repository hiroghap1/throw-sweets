"""マカロン用アルベドテクスチャ（512x512）を生成する。

UV レイアウト（generate_macaron_fbx.py と対応）:
  v 0.30-1.00 : シェル（下端 = ピエ側が深い色 → 頂部が明るいコーラル）
  v 0.00-0.27 : クリーム帯
横方向は均一で、アーモンド生地の粒状ノイズのみ乗せる。
"""
import math
import struct
import zlib
from pathlib import Path

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parent.parent
OUT_PATH = REPO_ROOT / "PoittoSweets" / "Assets" / "Textures" / "Macaron_Albedo.png"

W = H = 512

DEEP = (0.70, 0.27, 0.35)
CORAL = (0.91, 0.44, 0.51)
LIGHT = (0.97, 0.60, 0.64)
CREAM = (0.99, 0.90, 0.72)
CREAM_SHADE = (0.92, 0.80, 0.60)


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def hash01(x, y):
    n = (x * 374761393 + y * 668265263) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0


def pixel(x, y):
    v = 1.0 - y / (H - 1)
    if v <= 0.28:
        # クリーム帯（中央がわずかに明るい）
        t = min(1.0, v / 0.27 * 1.5)
        col = lerp(CREAM_SHADE, CREAM, t)
        noise = 1.0 + (hash01(x, y) - 0.5) * 0.02
    else:
        t = max(0.0, min(1.0, (v - 0.30) / 0.70))
        col = lerp(DEEP, CORAL, t / 0.45) if t < 0.45 else lerp(CORAL, LIGHT, (t - 0.45) / 0.55)
        # ピエ（シェル下部）の帯をわずかに濃くして陰影を出す
        band = math.exp(-(((t - 0.14) / 0.10) ** 2)) * 0.10
        col = tuple(c * (1.0 - band) for c in col)
        # アーモンド生地の粒状ノイズ
        noise = 1.0 + (hash01(x, y) - 0.5) * 0.055
    return tuple(max(0, min(255, round(c * noise * 255))) for c in col)


def chunk(tag, data):
    return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)


def main():
    raw = b"".join(
        b"\x00" + b"".join(struct.pack("3B", *pixel(x, y)) for x in range(W))
        for y in range(H)
    )
    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", struct.pack(">IIBBBBB", W, H, 8, 2, 0, 0, 0))
        + chunk(b"IDAT", zlib.compress(raw, 9))
        + chunk(b"IEND", b"")
    )
    OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    OUT_PATH.write_bytes(png)
    print(f"[macaron_texture] OK: {OUT_PATH} ({len(png)} bytes)")


if __name__ == "__main__":
    main()
