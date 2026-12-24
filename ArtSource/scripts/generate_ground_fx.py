"""カウンター上に描く影、発射ライン、弾道ガイドのテクスチャ。実行: python3 ArtSource/scripts/generate_ground_fx.py"""
from pathlib import Path

import cv2
import numpy as np

OUT = Path(__file__).resolve().parent.parent.parent / "PoittoSweets" / "Assets" / "Textures" / "Environment"


def rgba(rgb, a):
    rgb = np.broadcast_to(np.asarray(rgb, np.float32), a.shape + (3,))
    return np.dstack([rgb[..., ::-1], a * 255]).clip(0, 255).astype(np.uint8)


def make_shadow(n=256):
    """接地部だけ濃く、外へふわっと消える影"""
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    r = np.hypot(x, y)
    fade = np.clip((1 - r) / 0.55, 0, 1)
    fade = fade * fade * (3 - 2 * fade)
    cv2.imwrite(str(OUT / "SoftShadow.png"), rgba((112, 62, 34), fade * 0.74))


def make_line(h=128, w=8):
    """発射ライン: 芯 + 明るいハイライト + 淡い光（モックの断面を再現）"""
    v = np.abs(np.arange(h) / (h - 1) * 2 - 1)
    t = np.arange(h) / (h - 1)
    core = np.clip((0.30 - v) / 0.05, 0, 1)
    glow = np.exp(-(v / 0.48) ** 2) * 0.38 * np.clip((1 - v) / 0.3, 0, 1)
    hi = np.exp(-((t - 0.42) / 0.05) ** 2)
    rgb = np.array([252, 108, 98]) * (1 - hi[:, None] * 0.55) + np.array([255, 190, 180]) * hi[:, None] * 0.55
    a = np.maximum(core * 0.96, glow)
    cv2.imwrite(str(OUT / "LaunchLine.png"), rgba(np.repeat(rgb[:, None], w, 1), np.repeat(a[:, None], w, 1)))


def glow_profile(d, core, soft, spread):
    """白い芯と、ピンクのにじみ。d は芯の中心からの距離（0〜1）"""
    white = np.clip((core - d) / soft + .5, 0, 1)
    halo = np.exp(-(np.maximum(d - core, 0) / spread) ** 2) * 0.55 * np.clip((1 - d) / 0.25, 0, 1)
    a = np.maximum(white, halo)
    k = np.clip(white / np.maximum(a, 1e-4), 0, 1)[..., None]
    return np.array([255, 253, 248]) * k + np.array([255, 176, 160]) * (1 - k), a


def make_guide(n=128):
    """弾道ガイド: 丸い点と、着地リングの断面（縦方向）"""
    y, x = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    cv2.imwrite(str(OUT / "GuideGlow.png"), rgba(*glow_profile(np.hypot(x, y), 0.55, 0.08, 0.26)))
    d = np.repeat(np.abs(np.arange(n) / (n - 1) * 2 - 1)[:, None], 8, 1)
    cv2.imwrite(str(OUT / "GuideRing.png"), rgba(*glow_profile(d, 0.24, 0.12, 0.38)))


if __name__ == "__main__":
    make_guide()
    make_shadow()
    make_line()
