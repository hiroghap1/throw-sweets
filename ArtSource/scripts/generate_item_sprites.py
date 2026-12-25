"""アイテムの絵。

実行: python3 ArtSource/scripts/generate_item_sprites.py   （先に generate_sweet_sprites。猫の手は generate_cat_sprites.py Paw）
出力: Assets/Textures/Sweets/Rainbow_Macaron.png  にじいろマカロン。ミントのマカロンの、生地の色だけを虹色に置き換える
      Assets/UI/Gift.png                          プレゼントの箱。窓の中に星が見える
"""
import cv2
import numpy as np

from generate_box_sprites import H, SCALE, W, WINDOW, at, render
from generate_sweet_sprites import OUT, ROOT

UI = ROOT / "PoittoSweets" / "Assets" / "UI"
RAINBOW = np.float32([(168, 128, 255), (120, 178, 255), (120, 232, 255), (150, 226, 150), (250, 200, 118), (246, 152, 196), (206, 136, 255)])   # BGR


def rainbow():
    atlas = cv2.imread(str(OUT / "T01_Macaron_Mint.png"), cv2.IMREAD_UNCHANGED).astype(np.float32)
    n = atlas.shape[0] // 2
    out = atlas.copy()
    for cy in range(2):
        for cx in range(2):
            c = atlas[cy * n:(cy + 1) * n, cx * n:(cx + 1) * n]
            hsv = cv2.cvtColor(c[..., :3].astype(np.uint8), cv2.COLOR_BGR2HSV).astype(np.float32)
            light = c[..., :3] @ np.float32([.114, .587, .299])
            red = ((hsv[..., 0] < 21) | (hsv[..., 0] > 150)) & (hsv[..., 1] > 55)
            keep = (red | (light < 84)).astype(np.uint8)                        # 顔とほっぺはそのまま残す
            ys, xs = np.where(c[..., 3] > 100)
            keep[round(ys.min() + .77 * np.ptp(ys)):] = 0                       # 下の段（クリームとふち）はすべて虹色に
            keep = cv2.morphologyEx(keep, cv2.MORPH_OPEN, np.ones((3, 3), np.uint8))
            keep = cv2.morphologyEx(keep, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (25, 25)))   # 目の中の光も残す
            green = 1 - cv2.GaussianBlur(cv2.dilate(keep, np.ones((3, 3), np.uint8)).astype(np.float32), (0, 0), 1.2)
            yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
            u = (xx - xs.min()) / (xs.max() - xs.min()) + .22 * (yy - ys.min()) / (ys.max() - ys.min())
            k = np.clip(u / 1.22, 0, .9999) * (len(RAINBOW) - 1)
            i = k.astype(int)
            t = (k - i)[..., None]
            color = RAINBOW[i] * (1 - t) + RAINBOW[i + 1] * t
            mean = np.median(light[(green > .8) & (c[..., 3] > 200)])
            tone = (light / mean)[..., None]
            painted = np.where(tone < 1, color * tone ** .8, color + (255 - color) * np.clip((tone - 1) * 1.9, 0, 1))
            m = green[..., None]
            out[cy * n:(cy + 1) * n, cx * n:(cx + 1) * n, :3] = c[..., :3] * (1 - m) + np.clip(painted, 0, 255) * m
    cv2.imwrite(str(OUT / "Rainbow_Macaron.png"), np.clip(out, 0, 255).astype(np.uint8))


def gift():
    img, mask = render(True)
    x, y = at(WINDOW[0], WINDOW[1], .36)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    rx, ry = WINDOW[2] * SCALE, WINDOW[2] * SCALE * np.cos(np.radians(17))
    k = np.clip((1 - np.hypot((xx - x) / rx, (yy - y) / ry)) * 40, 0, 1)[..., None]
    img = img * (1 - k) + np.float32([206, 226, 255]) * k
    star = cv2.imread(str(UI / "StarOn.png"), cv2.IMREAD_UNCHANGED).astype(np.float32)
    d = round(ry * 1.75)
    star = cv2.resize(star, (d, d), interpolation=cv2.INTER_AREA if d < star.shape[0] else cv2.INTER_CUBIC)
    spot = img[round(y - d / 2):round(y - d / 2) + d, round(x - d / 2):round(x - d / 2) + d]
    a = np.clip(star[..., 3:] / 255, 0, 1)
    spot[:] = spot * (1 - a) + star[..., :3] * a
    ys, xs = np.where(mask > .02)
    side = max(np.ptp(ys), np.ptp(xs)) + 24
    cy, cx = (ys.min() + ys.max()) // 2, (xs.min() + xs.max()) // 2
    rgba = np.dstack([np.clip(img, 0, 255), mask * 255]).astype(np.float32)
    rgba[..., :3] = np.where(mask[..., None] > .02, rgba[..., :3], 200)
    canvas = np.zeros((side, side, 4), np.float32)
    canvas[..., :3] = 200
    src = rgba[max(0, cy - side // 2):cy - side // 2 + side, max(0, cx - side // 2):cx - side // 2 + side]
    oy, ox = max(0, side // 2 - cy), max(0, side // 2 - cx)
    canvas[oy:oy + src.shape[0], ox:ox + src.shape[1]] = src
    cv2.imwrite(str(UI / "Gift.png"), cv2.resize(canvas, (256, 256), interpolation=cv2.INTER_AREA).astype(np.uint8))


if __name__ == "__main__":
    rainbow()
    gift()
    print("[items] ok")
