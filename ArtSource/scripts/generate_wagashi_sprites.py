"""和菓子セットの 2D スプライト（4 表情アトラス）を作る。

実行: python3 ArtSource/scripts/generate_wagashi_sprites.py [名前 ...]   （先に render_wagashi.py）
出力: PoittoSweets/Assets/Textures/Sweets/Wagashi/<名前>.png   2x2 セル（generate_sweet_sprites.py と同じ並び・同じ顔の描き方）
      PoittoSweets/Assets/UI/Sets/Set_*.png   「自由に遊ぶ」のセット選びの絵
最後に出る quad と top を、Phase1SceneSetup の SetSprites に書く。
"""
import math
import sys

import cv2
import numpy as np

from generate_sweet_sprites import OUT, ROOT, blush, draw, paint_eyes, to_cell

SRC = ROOT / "ArtSource" / "Wagashi"
DST = OUT / "Wagashi"
CARDS = ROOT / "PoittoSweets" / "Assets" / "UI" / "Sets"
UNIT, BASE = 1000, .24      # render_wagashi.py と一致させる

# face: 顔のまん中（床の中心から、右・上へ。1 = お菓子の幅） / size: 顔の大きさ / cell: 1 表情の画素数 / center: 左右のまん中
SWEETS = {
    "T01_Konpeito": dict(face=(0, .36), size=1.12),
    "T02_Sakuramochi": dict(face=(0, .335), size=1.06),
    "T03_Uguisumochi": dict(face=(0, .225), size=1.06),
    "T04_Daifuku": dict(face=(0, .215), size=1.10, grin=True),
    "T05_Dorayaki": dict(face=(0, .33), size=1.06),
    "T06_Mizumanju": dict(face=(0, .30), size=1.0),
    "T07_Taiyaki": dict(face=(-.20, .34), size=1.0, grin=True, width=1.12, smooth=3, cell=1024),
    "T08_Dango": dict(face=(0, .535), size=.76, cell=1024),
    "T09_Nerikiri": dict(face=(0, .42), size=1.06, cell=1024),
    "T10_Anmitsu": dict(face=(0, .125), size=.94, cell=1024, grin=True),
    "T11_Kohaku": dict(face=(0, .225), size=.90, cell=1024, grin=True),
    "T00_Matcha": dict(face=(0, .155), size=1.0),
}


def face(spec, h, w):
    k = spec["size"] * UNIT
    cx, cy = w / 2 + spec["face"][0] * UNIT, h - (BASE + spec["face"][1]) * UNIT
    dot = lambda x, y, rx, ry: tuple(int(round(v)) for v in (cx + x * k, cy + y * k, rx * k, ry * k))
    return dict(eyes=[dot(s * .128, 0, .041, .046) for s in (-1, 1)], mouth=dot(0, .036, .044, .027), cheeks=[dot(s * .186, .054, .036, .025) for s in (-1, 1)])


def grade(img):
    """image.png から取った絵と並べて浮かないよう、色を少し濃く、暖かくする"""
    x = img.astype(np.float32) / 255
    grey = x @ np.float32([.114, .587, .299])
    x = grey[..., None] + (x - grey[..., None]) * 1.14
    x = np.clip(x, 0, 1) ** np.float32([1.22, 1.10, 1.0])                        # 暗いところほど、青を減らす
    return np.clip(x * np.float32([.975, .99, 1.0]) * 255, 0, 255).astype(np.uint8)


def grin(img, spec):
    """口をあけた笑顔（苺ケーキやシューと同じ）"""
    out = img.copy()
    x, y, w, h = spec["mouth"]
    k = 4
    big = cv2.resize(out[y - w * 2:y + w * 2, x - w * 2:x + w * 2], None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC)
    m, c = np.zeros(big.shape[:2], np.uint8), w * 2 * k
    cv2.ellipse(m, (c, c - int(h * .55 * k)), (int(w * .78 * k), int(h * 1.75 * k)), 0, 0, 180, 255, -1, cv2.LINE_AA)
    cv2.ellipse(m, (c, c - int(h * 1.55 * k)), (int(w * .95 * k), int(h * 1.35 * k)), 0, 0, 360, 0, -1, cv2.LINE_AA)      # 上のふちを、へこませる
    m = cv2.dilate(m, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (4 * k + 1, 4 * k + 1)))     # 角を丸く
    tongue = np.zeros_like(m)
    cv2.ellipse(tongue, (c, c + int(h * 1.05 * k)), (int(w * .52 * k), int(h * .85 * k)), 0, 0, 360, 255, -1, cv2.LINE_AA)
    a, b = m[..., None] / 255., np.minimum(tongue, cv2.erode(m, np.ones((5 * k, 5 * k), np.uint8)))[..., None] / 255.
    big = big * (1 - a) + np.array([22, 18, 66]) * a
    big = big * (1 - b) + np.array([92, 92, 232]) * b
    out[y - w * 2:y + w * 2, x - w * 2:x + w * 2] = cv2.resize(big, None, fx=1 / k, fy=1 / k, interpolation=cv2.INTER_AREA).clip(0, 255)
    return out


def build(name, spec):
    rgba = cv2.imread(str(SRC / f"{name}.png"), cv2.IMREAD_UNCHANGED)
    a = rgba[..., 3:].astype(np.float32) / 255
    img = grade(rgba[..., :3])
    spec = dict(spec, **face(spec, *a.shape[:2]))
    mask = cv2.GaussianBlur((a[..., 0] * 255).astype(np.uint8), (0, 0), .8)
    if spec.get("smooth"):                                                       # 形のふちのギザギザをならす
        mask = np.clip((cv2.GaussianBlur(mask, (0, 0), spec["smooth"]).astype(np.float32) - 128) * 2.2 + 128 - 40, 0, 255).astype(np.uint8)
    ys, xs = np.where(mask > 100)
    wide, tall = xs.max() - xs.min() + 1, ys.max() - ys.min() + 1
    spec["width"] = spec.get("width", 1.0)
    top = tall / wide * spec["width"] - .47
    spec["quad"] = max(1.04, spec["width"] + .04, math.ceil((max(top, .47) + .03) * 2 * 50) / 50)
    bare = blush(img, spec["cheeks"]).astype(np.uint8)
    opened = paint_eyes(bare, spec)
    still = dict(spec, eyes=[])
    faces = [grin(opened, spec) if spec.get("grin") else draw(opened, still, "smile"), draw(bare, spec, "blink"), draw(opened, still, "surprised"), draw(bare, spec, "squint")]
    c = [to_cell(f, mask, spec) for f in faces]
    cv2.imwrite(str(DST / f"{name}.png"), np.vstack([np.hstack(c[:2]), np.hstack(c[2:])]))
    print(f'{name:18} cell {spec.get("cell", 512):4}  quad {spec["quad"]:.2f}  top {spec["top"]:.2f}')


def card(name, files, w=640, h=320):
    """3 種類を並べた絵。左・右・まん中（手前）の順に重ねる"""
    base = np.zeros((h, w, 4), np.float32)
    for f, x, tall in zip(files, (.21, .79, .5), (.66, .66, .96)):
        m = cv2.imread(str(f), cv2.IMREAD_UNCHANGED)
        m = m[:m.shape[0] // 2, :m.shape[1] // 2]
        ys, xs = np.where(m[..., 3] > 100)
        m = m[ys.min():ys.max() + 1, xs.min():xs.max() + 1].astype(np.float32)
        k = min(h * tall / m.shape[0], w * tall * .47 / m.shape[1])
        m = cv2.resize(m, None, fx=k, fy=k, interpolation=cv2.INTER_AREA)
        y0, x0 = int(h * .98) - m.shape[0], int(w * x - m.shape[1] / 2)
        part = base[y0:y0 + m.shape[0], x0:x0 + m.shape[1]]
        a, b = m[..., 3:] / 255, part[..., 3:] / 255
        both = a + b * (1 - a)
        part[..., :3] = (m[..., :3] * a + part[..., :3] * b * (1 - a)) / np.maximum(both, 1e-3)
        part[..., 3:] = both * 255
    cv2.imwrite(str(CARDS / f"Set_{name}.png"), base.clip(0, 255).astype(np.uint8))


if __name__ == "__main__":
    DST.mkdir(parents=True, exist_ok=True)
    for name, spec in SWEETS.items():
        if len(sys.argv) < 2 or any(a in name for a in sys.argv[1:]):
            build(name, spec)
    CARDS.mkdir(parents=True, exist_ok=True)
    card("Basic", [OUT / f"{n}.png" for n in ("T03_ChocoPuff", "T02_Macaron_Pink", "T11_GrandCake")])
    card("Wagashi", [DST / f"{n}.png" for n in ("T05_Dorayaki", "T02_Sakuramochi", "T08_Dango")])
