"""タイトルロゴ「ぽいっと！スイーツ」を描く。

実行: python3 ArtSource/scripts/generate_logo.py   （約 20 秒）
出力: PoittoSweets/Assets/UI/Logo.png（透明つき）
      PoittoSweets/Assets/UI/Icon/Launch.png（Android の起動画面。iPhone は Logo.png をそのまま使う）
      起動画面を変えたら、Unity で AppIcon.Apply を実行する

文字は M PLUS Rounded 1c を太らせて、スポンジにソースがかかったケーキのように塗る。
「ぽ」の丸と「！」の点はマカロン、「っ」の上のすき間からは猫がのぞく。
"""
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from generate_sweet_sprites import ROOT

ASSETS = ROOT / "PoittoSweets" / "Assets"
FONT = ASSETS / "UI" / "Fonts" / "MPLUSRounded1c-ExtraBold.ttf"
OUT = ASSETS / "UI" / "Logo.png"
SS = 2                                                                           # 描くときの倍率
W, H = 1800, 1100                                                                # 出来上がりの大きさ（余白は最後に切る）

BROWN, WHITE = (92, 46, 28), (255, 249, 238)
SPONGE = ((255, 240, 202), (250, 204, 138))                                      # 生地の上と下
BERRY = ((255, 142, 160), (236, 84, 112))                                        # いちごソース
CHOCO = ((190, 116, 74), (122, 66, 40))                                           # チョコソース
SPRINKLES = ((255, 158, 176), (255, 224, 120), (166, 226, 190), (255, 246, 230), (150, 200, 250))
# 文字、大きさ、中心 x、中心 y、傾き、ソース、ソースのかかる割合
LETTERS = [
    ("ほ", 430, 262, 420, -6, BERRY, .50),                                       # 「ぽ」の丸はマカロンを置くので、丸のない字を使う
    ("い", 390, 706, 402, 4, BERRY, .50),
    ("っ", 350, 1030, 462, -5, BERRY, .46),
    ("と", 410, 1338, 402, 6, BERRY, .50),
    ("！", 420, 1612, 380, 9, BERRY, .52),
    ("ス", 320, 436, 800, -5, CHOCO, .50),
    ("イ", 320, 754, 812, 3, CHOCO, .50),
    ("ー", 310, 1064, 800, -3, CHOCO, .50),
    ("ツ", 320, 1380, 796, 5, CHOCO, .50),
]
RING = (456, 226, 172)                                                           # 「ぽ」の丸の中心と幅


def soft(m, s):
    return cv2.GaussianBlur(m, (0, 0), s * SS)


def grow(m, r):
    """輪郭を r だけ外へ広げる（角は丸いまま）"""
    d = cv2.distanceTransform((m < .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) / SS
    return np.clip(r - d + .5, 0, 1).astype(np.float32)


def glyph(ch, size, cx, cy, tilt):
    """1 文字を、置く場所に描く"""
    font = ImageFont.truetype(str(FONT), size * SS)
    img = Image.new("L", (W * SS, H * SS))
    d = ImageDraw.Draw(img)
    x0, y0, x1, y1 = d.textbbox((0, 0), ch, font=font)
    d.text((cx * SS - (x0 + x1) / 2, cy * SS - (y0 + y1) / 2), ch, font=font, fill=255)
    img = img.rotate(tilt, Image.BICUBIC, center=(cx * SS, cy * SS))
    return np.asarray(img, np.float32) / 255


def without_dot(m):
    """「！」から点を切り離し、その中心と大きさを返す"""
    n, lab, stat, _ = cv2.connectedComponentsWithStats((m > .5).astype(np.uint8))
    dot = max(range(1, n), key=lambda i: stat[i, 1])
    x, y, w, h = stat[dot, :4] / SS
    return m * (cv2.dilate((lab == dot).astype(np.uint8), np.ones((5, 5))) == 0), (x + w / 2, y + h / 2, max(w, h))


def over(base, rgb, m):
    """base（色と不透明度）へ重ねる"""
    m = m[..., None]
    a = base[..., 3:] * (1 - m) + m
    base[..., :3] = (base[..., :3] * base[..., 3:] * (1 - m) + np.float32(rgb) * m) / np.maximum(a, 1e-4)
    base[..., 3:] = a


def ramp(pair, k):
    return np.float32(pair[0]) * (1 - k[..., None]) + np.float32(pair[1]) * k[..., None]


def sauce(m, share, seed):
    """上からかかったソースの範囲。下のふちは、しずくが不ぞろいに垂れる"""
    ys, xs = np.where(m > .5)
    top, bottom, left, right = ys.min(), ys.max(), xs.min(), xs.max()
    rng = np.random.default_rng(seed)
    x = np.arange(W * SS, dtype=np.float32)
    line = np.full_like(x, top + (bottom - top) * share)
    at = left - 10 * SS
    while at < right + 30 * SS:                                                   # しずくを左から順に並べる
        wide, long = rng.uniform(17, 25) * SS, rng.uniform(-6, 62) * SS
        u = np.clip(np.abs(x - at) / wide, 0, 1)
        line = np.maximum(line, top + (bottom - top) * share - 14 * SS + (long + 14 * SS) * np.sqrt(1 - u * u) * (u < 1))
        at += wide * rng.uniform(1.75, 2.2)
    y = np.arange(H * SS, dtype=np.float32)[:, None]
    area = (y < line[None]).astype(np.float32)
    area = soft(area, 5)
    return np.clip((area - .5) * 6 * SS + .5, 0, 1)


def puffy(m, radius):
    """ふっくらした面の向き（左上から光が当たる明るさと、つや）"""
    d = cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) / SS
    k = np.clip(d / radius, 0, 1)
    h = soft(np.sqrt(1 - (1 - k) ** 2) * radius * SS, 3)
    nx, ny = -cv2.Sobel(h, cv2.CV_32F, 1, 0, ksize=3) / 8, -cv2.Sobel(h, cv2.CV_32F, 0, 1, ksize=3) / 8
    n = np.sqrt(nx * nx + ny * ny + 1)
    light = (-.42 * nx - .62 * ny + .66) / n
    spec = np.clip((-.34 * nx - .56 * ny + .755) / n, 0, 1) ** 46
    return light, spec


def letter(base, m, colors, share, seed):
    ys = np.where(m.max(1) > .5)[0]
    k = np.clip((np.arange(H * SS) - ys[0]) / (ys[-1] - ys[0]), 0, 1).astype(np.float32)[:, None] * np.ones((1, W * SS), np.float32)
    light, spec = puffy(m, 26)
    body = ramp(SPONGE, k) * (.80 + .30 * light[..., None])
    s = sauce(m, share, seed) * m
    n, lab, stat, _ = cv2.connectedComponentsWithStats((s > .02).astype(np.uint8))
    for i in range(1, n):                                                         # ふちに少しだけ残ったかけらは消す
        if stat[i, 4] < 4200 * SS * SS:
            s = np.where(lab == i, 0, s)
    edge = np.clip(soft(np.roll(s, 5 * SS, 0), 5) - s, 0, 1)                       # ソースの厚みの影
    body *= 1 - .42 * edge[..., None] * np.float32((.55, .9, 1.))
    sl, sp = puffy(s, 17)
    glaze = ramp(colors, k * 1.3) * (.72 + .42 * sl[..., None])
    glaze += 255 * np.clip(sp * 1.0, 0, .92)[..., None]
    body = body * (1 - s[..., None]) + glaze * s[..., None]
    body += 60 * (spec * (1 - s))[..., None]
    over(base, np.clip(body, 0, 255), m)
    if colors is CHOCO:
        sprinkle(base, s, seed)


def sprinkle(base, s, seed):
    """チョコの上のカラースプレー。重ならないように、間をあけて散らす"""
    rng = np.random.default_rng(seed + 50)
    inner = cv2.distanceTransform((s > .5).astype(np.uint8), cv2.DIST_L2, cv2.DIST_MASK_PRECISE) / SS
    ys, xs = np.where(inner > 17)
    done = []
    for i in rng.permutation(len(xs))[:4000]:
        p = np.float32((xs[i], ys[i]))
        if any(np.hypot(*(p - q)) < 43 * SS for q in done):
            continue
        done.append(p)
        a = rng.uniform(0, np.pi)
        v = np.float32((np.cos(a), np.sin(a))) * 8.5 * SS
        color = np.float32(SPRINKLES[len(done) % len(SPRINKLES)])
        for rgb, thick, move in (((84, 40, 24), 12, 2.6), (color, 10, 0), (np.minimum(color + 40, 255), 4, -1.6)):
            m = np.zeros(s.shape, np.uint8)
            q = p + np.float32((move * .4, move)) * SS
            cv2.line(m, tuple(int(c * 16) for c in q - v), tuple(int(c * 16) for c in q + v), 255, thick * SS, cv2.LINE_AA, 4)
            over(base, rgb, m.astype(np.float32) / 255 * (.45 if move > 0 else 1))


def picture(name, cell=(0, 0), grid=(2, 2)):
    img = Image.open(ASSETS / "Textures" / name).convert("RGBA")
    w, h = img.width // grid[0], img.height // grid[1]
    img = img.crop((cell[0] * w, cell[1] * h, (cell[0] + 1) * w, (cell[1] + 1) * h))
    a = np.asarray(img)[..., 3]
    ys, xs = np.where(a > 8)
    return img.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))


def put(img, width, cx, cy, tilt=0.):
    """絵を、色と不透明度の 2 枚にして置く"""
    a = np.asarray(img, np.float32)
    pre = Image.fromarray(np.dstack([a[..., :3] * a[..., 3:] / 255, a[..., 3]]).astype(np.uint8))   # 透明部の色がにじまないように
    pre = pre.resize((round(width * SS), round(width * SS * img.height / img.width)), Image.LANCZOS).rotate(tilt, Image.BICUBIC, expand=True)
    full = Image.new("RGBA", (W * SS, H * SS))
    full.paste(pre, (round(cx * SS - pre.width / 2), round(cy * SS - pre.height / 2)))
    f = np.asarray(full, np.float32)
    m = f[..., 3] / 255
    return np.clip(f[..., :3] / np.maximum(m, 1e-3)[..., None], 0, 255), m


def main():
    masks = []
    for ch, size, cx, cy, tilt, *_ in LETTERS:
        m = glyph(ch, size, cx, cy, tilt)
        if ch == "！":
            m, dot = without_dot(m)
        masks.append(grow(m, 7))
    sweets = [put(picture("Sweets/T02_Macaron_Pink.png"), RING[2], RING[0], RING[1], 8),
              put(picture("Sweets/T01_Macaron_Mint.png"), dot[2] * 1.62, dot[0], dot[1] + 6, 8)]
    cat = put(picture("Cats/Cat_Caramel.png", (2, 0), (3, 2)), 290, 1030, 272, 3)

    text = np.max(masks, 0)
    solid = np.max([text] + [m for _, m in sweets], 0)
    base = np.zeros((H * SS, W * SS, 4), np.float32)
    rim = grow(np.maximum(solid, cat[1]), 30)
    over(base, (120, 52, 44), soft(np.roll(rim, 14 * SS, 0), 10) * .42)            # 落ちる影
    over(base, WHITE, rim)
    over(base, BROWN, grow(cat[1], 7))
    over(base, *cat)
    over(base, BROWN, grow(solid, 13))
    for i, (m, (ch, *_, colors, share)) in enumerate(zip(masks, LETTERS)):
        letter(base, m, colors, share, 11 + i)
    for s in sweets:
        over(base, *s)

    pre = np.dstack([base[..., :3] * base[..., 3:], base[..., 3]])
    pre = cv2.resize(pre, (W, H), interpolation=cv2.INTER_AREA)
    a = pre[..., 3:]
    out = np.dstack([pre[..., :3] / np.maximum(a, 1e-3), a * 255])
    ys, xs = np.where(a[..., 0] > .01)
    out = np.clip(out, 0, 255).astype(np.uint8)[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    Image.fromarray(out).save(OUT)
    print(OUT.name, out.shape[1], "x", out.shape[0])
    launch = Image.new("RGB", (1080, 2400), (255, 222, 219))                       # TitleView.LaunchColor と LaunchLogoWidth に合わせる
    logo = Image.open(OUT).resize((886, round(886 * out.shape[0] / out.shape[1])), Image.LANCZOS)
    launch.paste(logo, ((1080 - logo.width) // 2, (2400 - logo.height) // 2), logo)
    launch.save(ASSETS / "UI" / "Icon" / "Launch.png")


if __name__ == "__main__":
    main()
