"""3D で描いた店内（render_shops.py）に、テーブルと奥のケーキを重ねて Backdrop にする。
実行: python3 ArtSource/scripts/generate_shop_backdrops.py <描き出した場所> [店,店]
"""
import sys
from pathlib import Path

import cv2
import numpy as np

from PIL import Image, ImageDraw

from generate_backdrop_times import K, SRC, cake_mask, field, rgb

RES = SRC.parents[2] / "Resources" / "Shops"                                      # 選んだお店の絵だけを読みこむ
TIMES = ("Day", "Evening", "Night")
# 奥のケーキの明るさは、generate_backdrop_times.py の夕方・夜とそろえる（BackCake*.png を上に重ねるため）
CAKE_TINT = (rgb(255, 255, 255), rgb(255, 238, 232), rgb(244, 232, 246))
# 机の色（昼・夕方・夜）
TABLE = {
    "Sea": (rgb(240, 247, 251), rgb(250, 222, 212), rgb(172, 176, 220)),
    "Sakura": (rgb(232, 194, 152), rgb(232, 172, 134), rgb(150, 122, 146)),
    "Castle": (rgb(246, 238, 252), rgb(250, 216, 226), rgb(178, 166, 224)),
    "Forest": (rgb(240, 212, 164), rgb(240, 190, 138), rgb(150, 142, 156)),
    "Snow": (rgb(244, 250, 253), rgb(252, 226, 220), rgb(170, 182, 226)),
    "Choco": (rgb(252, 238, 226), rgb(252, 216, 206), rgb(204, 174, 190)),
}


def table(x, y):
    """机の天板（絵の中の形）。中が正の距離"""
    left = lambda v: 170 - (v - 248) * .5855
    right = lambda v: 375 + (v - 248) * .5925
    n = 1 / np.hypot(1, .589)
    r = 7.                                                                       # 奥の角の丸み
    dx = np.minimum((x - left(y)) * n, (right(y) - x) * n) - r
    dy = (y - 248) - r
    return r - np.hypot(np.minimum(dx, 0), np.minimum(dy, 0)) + np.minimum(np.maximum(-dx, -dy) * 0, 0) + np.maximum(np.minimum(dx, dy), 0)


THUMB = (474, 324)                                                                # お店を選ぶ画面の写真（HUD の 316 x 216 の 1.5 倍）


def thumb(name, img):
    """お店の写真。角を丸くして、まわりに白いふち"""
    w = 420 * K
    x, y = 64 * K, 48 * K
    cut = Image.fromarray(img[int(y):int(y + w * THUMB[1] / THUMB[0]), int(x):int(x + w), ::-1]).resize((THUMB[0] * 2, THUMB[1] * 2), Image.LANCZOS)
    m = Image.new("L", cut.size, 0)
    ImageDraw.Draw(m).rounded_rectangle((8, 8, cut.width - 9, cut.height - 9), 52, fill=255)
    out = Image.new("RGBA", cut.size, (255, 255, 255, 0))
    ImageDraw.Draw(out).rounded_rectangle((0, 0, cut.width - 1, cut.height - 1), 60, fill=(255, 255, 255, 255))
    out.paste(cut, (0, 0), m)
    d = SRC.parents[2] / "UI" / "Shops"
    d.mkdir(parents=True, exist_ok=True)
    out.resize(THUMB, Image.LANCZOS).save(d / f"Shop_{name}.png")


def main(src, names):
    base = cv2.imread(str(SRC)).astype(np.float32) / 255
    x, y = field(base.shape)
    cake = cake_mask(base)
    d = table(x, y)
    k = np.clip(d * K / 1.5 + .5, 0, 1)[..., None]
    grain = base / np.maximum(cv2.GaussianBlur(base, (0, 0), 60), .05)            # いまの机の模様だけを使う
    inside = np.clip((d - 9) / 14, 0, 1)[..., None] * np.clip((y - 275) / 25, 0, 1)[..., None]  # 前の机のふちは写さない
    grain = 1 + (np.where(cake > .01, 1, np.clip(grain, .95, 1.05)) - 1) * inside * .7
    thumb("Strawberry", (base * 255).astype(np.uint8))
    for name in names:
        for i, time in enumerate(TIMES):
            f = Path(src) / f"{name}_{time}.png"
            if not f.exists():
                continue
            room = cv2.imread(str(f)).astype(np.float32) / 255
            if room.shape != base.shape:
                room = cv2.resize(room, base.shape[1::-1], interpolation=cv2.INTER_CUBIC)
            glow = cv2.GaussianBlur(np.clip(room - .62, 0, 1), (0, 0), 26)         # 明るいところを、ふんわりにじませる
            room = 1 - (1 - np.clip(room, 0, 1)) * (1 - np.clip(glow * .42, 0, 1))
            shade = cv2.GaussianBlur(k[..., 0], (0, 0), 16)[..., None] * (1 - k)   # 机のまわりを少し暗く
            room = room * (1 - shade * .30)
            tint = TABLE[name][i]
            light = 1.02 - .10 * np.clip((y - 248) / 600, 0, 1)[..., None]
            top = grain * tint * light
            edge = np.exp(-(np.maximum(d, 0) / 1.6) ** 2)[..., None]
            top = top + (1 - top) * edge * .55
            out = room * (1 - k) + top * k
            # 皿の下の影と、ケーキ
            low = np.where(y[..., None] > 262, cake, 0)[..., 0]
            shadow = cv2.GaussianBlur(np.roll(low, round(3.2 * K), 0), (0, 0), 3 * K)[..., None] * .4
            out = out * (1 - shadow * k)
            out = out * (1 - cake) + base * CAKE_TINT[i] * cake
            RES.mkdir(parents=True, exist_ok=True)
            cv2.imwrite(str(RES / f"{name}{'' if i == 0 else '_' + time}.png"), (np.clip(out, 0, 1) * 255 + .5).astype(np.uint8))
            if i == 0:
                thumb(name, (np.clip(out, 0, 1) * 255 + .5).astype(np.uint8))
            print(name, time)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2].split(",") if len(sys.argv) > 2 else list(TABLE))
