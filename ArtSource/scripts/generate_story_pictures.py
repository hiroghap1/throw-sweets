"""お話（絵本）の絵。render_stories.py の場面を、ゲームに入れる大きさにする。本だなの写真・額ぶち・チョコ文字のお皿も作る。
実行: python3 ArtSource/scripts/generate_story_pictures.py <描き出した場所>
"""
import sys
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2] / "PoittoSweets" / "Assets"
FONT = str(ROOT / "UI/Fonts/MPLUSRounded1c-ExtraBold.ttf")
SCENES = ("Street", "Kitchen", "KitchenEvening", "KitchenNight", "HillCloud", "HillRainbow", "HillEvening", "HillNight", "Party", "KitchenHeart")
SIZE = (1068, 900)                                                                # HUD の 712 × 600 の 1.5 倍
THUMB = (420, 296)
# 猫の色を場面の明るさに合わせる（StoryBook.cs の Tint と同じ）
TINT = {"Street": (.86, .86, 1), "KitchenNight": (.80, .80, .98), "HillNight": (.84, .88, 1), "KitchenEvening": (1, .93, .90), "KitchenHeart": (1, .94, .92), "HillEvening": (1, .92, .87)}
WAIT, BLINK, HAPPY, EAT, SAD, WANT = range(6)
CATS = ("Milk", "Caramel", "Cookie")
# 本だなの写真: 場面、[(猫, 表情, x, 大きさ)]、[(お菓子などの絵, 使う範囲, x, 大きさ, 高さの倍率)]。並びは Stories.All と同じ
SKY = {"HillCloud": .02, "HillRainbow": .02, "HillNight": .10}                       # 空を見せる場面は、上のほうを切り取る
COVERS = (
    ("Street", [(0, SAD, .50, .56)], []),
    ("Kitchen", [(0, SAD, .36, .56)], [("T10_WholeCake", None, .68, .34, .55)]),
    ("Street", [(0, HAPPY, .36, .56)], [("Mouse", (.5, 0, 1, .5), .69, .40, 1)]),
    ("HillCloud", [(1, WANT, .26, .46)], []),
    ("KitchenNight", [(1, WANT, .36, .56)], [("T09_DecorationCake", None, .69, .42, 1)]),
    ("HillEvening", [(1, HAPPY, .34, .54)], [("T11_GrandCake", None, .69, .54, 1)]),
    ("HillRainbow", [(2, WANT, .38, .46)], [("Rainbow_Macaron", None, .66, .23, 1)]),
    ("KitchenEvening", [(2, WANT, .50, .56)], []),
    ("HillNight", [(2, BLINK, .50, .48)], []),
    ("Party", [(0, HAPPY, .22, .46), (2, HAPPY, .78, .46), (1, HAPPY, .50, .50)], []),
    ("KitchenHeart", [(0, WANT, .22, .46), (2, WANT, .78, .46), (1, HAPPY, .50, .50)], []),
)


def scene(src, name):
    room = cv2.imread(str(Path(src) / f"{name}.png")).astype(np.float32) / 255
    h, w = room.shape[:2]
    if name == "Street":                                                         # 看板が途中で切れないよう、足もとを軸に少し寄る
        room = room[int(h * .07):, int(w * .035):int(w * .965)]
    if name == "HillEvening":                                                    # 夕日のあたる草の色へ（BGR）
        low = np.clip((np.linspace(0, 1, h)[:, None, None] - .69) / .04, 0, 1)
        room = np.clip(room, 0, 1) ** .86
        room = room * (1 - low + low * np.array((.66, 1.10, 1.02), np.float32))
    room = cv2.resize(room, SIZE, interpolation=cv2.INTER_AREA if room.shape[1] > SIZE[0] else cv2.INTER_CUBIC)
    glow = cv2.GaussianBlur(np.clip(room - .62, 0, 1), (0, 0), 14)                # 明るいところを、ふんわりにじませる
    room = 1 - (1 - np.clip(room, 0, 1)) * (1 - np.clip(glow * .42, 0, 1))
    return (np.clip(room, 0, 1) * 255 + .5).astype(np.uint8)


def sprite(path, box):
    im = Image.open(path).convert("RGBA")
    if box:
        im = im.crop(tuple(round(v * im.size[i % 2]) for i, v in enumerate(box)))
    return im.crop(im.getchannel("A").point(lambda v: 255 if v > 24 else 0).getbbox())


def cover(room, name, cats, props):
    w, h = THUMB[0] * 2, THUMB[1] * 2
    im = Image.fromarray(room[:, :, ::-1])
    cut = SIZE[0] * THUMB[1] / THUMB[0]
    top = SIZE[1] * SKY[name] if name in SKY else SIZE[1] * .985 - cut
    im = im.crop((0, int(top), SIZE[0], int(top + cut))).resize((w, h), Image.LANCZOS).convert("RGBA")
    tint = TINT.get(name, (1, 1, 1))
    items = [(sprite(ROOT / f"Textures/Cats/Cat_{CATS[c]}.png", (m % 3 / 3, m // 3 / 2, (m % 3 + 1) / 3, (m // 3 + 1) / 2)), x, s, 1) for c, m, x, s in cats]
    items += [(sprite(ROOT / f"Textures/Sweets/{n}.png", box or (0, 0, .5, .5)), x, s, tall) for n, box, x, s, tall in props]
    for art, x, s, tall in items:
        k = s * h * 1.18 / art.height
        art = art.resize((round(art.width * k * (1.25 if tall < 1 else 1)), round(art.height * k * tall)), Image.LANCZOS)
        r, g, b, a = art.split()
        art = Image.merge("RGBA", [c.point(lambda v, t=t: int(v * t)) for c, t in zip((r, g, b), tint)] + [a])
        foot = int(h * .93)
        shade = Image.new("L", im.size, 0)
        ImageDraw.Draw(shade).ellipse((x * w - art.width * .42, foot - 26, x * w + art.width * .42, foot + 16), fill=96)
        im.paste((60, 30, 50), (0, 0), shade.filter(ImageFilter.GaussianBlur(12)))
        im.alpha_composite(art, (int(x * w - art.width / 2), foot - art.height))
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle((8, 8, w - 9, h - 9), 46, fill=255)
    out = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    ImageDraw.Draw(out).rounded_rectangle((0, 0, w - 1, h - 1), 54, fill=(255, 255, 255, 255))
    out.paste(im, (0, 0), m)
    return out.resize(THUMB, Image.LANCZOS)


def frame():
    """絵のまわりの額ぶち。絵の四角い角をかくす（絵より外へ 10、内へ 14。HUD の目盛りの 1.5 倍で描く）"""
    k = 3.
    w, h, pad = (712 + 20) * k, (600 + 20) * k, 12 * k
    im = Image.new("RGBA", (int(w + pad * 2), int(h + pad * 2)), (214, 130, 130, 0))
    ring = Image.new("L", im.size, 0)
    d = ImageDraw.Draw(ring)
    d.rounded_rectangle((pad, pad, pad + w, pad + h), 32 * k, fill=255)
    d.rounded_rectangle((pad + 24 * k, pad + 24 * k, pad + w - 24 * k, pad + h - 24 * k), 28 * k, fill=0)
    soft = ring.filter(ImageFilter.GaussianBlur(5 * k)).point(lambda v: int(v * .42))
    shade = Image.new("RGBA", im.size, (150, 70, 80, 255))
    shade.putalpha(Image.fromarray(np.roll(np.array(soft), int(3 * k), 0)))
    im = Image.alpha_composite(im, shade)
    yy = np.linspace(0, 1, im.height)[:, None, None]
    body = Image.fromarray(np.uint8(np.broadcast_to(np.array((255, 254, 250)) * (1 - yy) + np.array((255, 238, 226)) * yy, (im.height, im.width, 3)))).convert("RGBA")
    body.putalpha(ring)
    im = Image.alpha_composite(im, body)
    d = ImageDraw.Draw(im)                                                       # ピンクのぬいめ
    x0, y0, x1, y1, r = pad + 11 * k, pad + 11 * k, pad + w - 11 * k, pad + h - 11 * k, 24 * k
    path = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        path += [(cx + r * np.cos(np.radians(a0 + a)), cy + r * np.sin(np.radians(a0 + a))) for a in range(0, 91, 6)]
    path.append(path[0])
    p = np.array(path)
    run = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))])
    step = run[-1] / round(run[-1] / (21 * k))
    at = lambda s: (np.interp(s, run, p[:, 0]), np.interp(s, run, p[:, 1]))
    for s in np.arange(0, run[-1] - 1, step):
        pts = [at(s + step * .58 * i / 4) for i in range(5)]
        d.line(pts, fill=(249, 172, 184, 255), width=int(2.6 * k), joint="curve")
        for q in (pts[0], pts[-1]):
            d.ellipse((q[0] - 1.3 * k, q[1] - 1.3 * k, q[0] + 1.3 * k, q[1] + 1.3 * k), fill=(249, 172, 184, 255))
    im.resize((im.width // 2, im.height // 2), Image.LANCZOS).save(ROOT / "UI/Stories/Frame.png")


def plate():
    """チョコで「いつも ありがとう」と書いたお皿（立てかけて見せる）"""
    n = 1200
    yy, xx = np.mgrid[0:n, 0:n] / n * 2 - 1
    r = np.hypot(xx, yy) / .94
    a = np.clip((1 - r) * 300, 0, 1)
    light = .975 + .025 * np.clip(-(xx + yy) * .7, -1, 1)
    rim = np.exp(-((r - .74) / .018) ** 2) * .10 + np.exp(-((r - .985) / .02) ** 2) * .10
    inner = np.where(r < .74, .985, 1.0)
    base = np.array((255, 252, 248.)) * ((light * inner - rim)[..., None])
    im = Image.fromarray(np.dstack([np.clip(base, 0, 255), a * 255]).astype(np.uint8))
    d = ImageDraw.Draw(im)
    for i in range(24):                                                          # ふちのピンクの水玉
        t = i / 24 * 2 * np.pi
        x, y = n / 2 + np.cos(t) * n * .405, n / 2 + np.sin(t) * n * .405
        d.ellipse((x - 17, y - 17, x + 17, y + 17), fill=(250, 176, 190, 255) if i % 2 else (255, 214, 140, 255))
    font = ImageFont.truetype(FONT, 158)
    ink = Image.new("L", (n, n), 0)
    di = ImageDraw.Draw(ink)
    for s, y in (("いつも", 440), ("ありがとう", 640)):
        di.text((n / 2, y), s, font=font, fill=255, anchor="mm", stroke_width=5, stroke_fill=255)
    di.polygon([(n / 2 + 34 * 16 * np.sin(t) ** 3 / 16 * 1.5, 820 - 34 * (13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) / 16 * 1.5) for t in np.linspace(0, 2 * np.pi, 80)], fill=255)
    ink = ink.rotate(5, Image.BICUBIC)
    h = cv2.GaussianBlur(np.array(ink).astype(np.float32) / 255, (0, 0), 7)
    gx, gy = cv2.Sobel(h, cv2.CV_32F, 1, 0), cv2.Sobel(h, cv2.CV_32F, 0, 1)
    shine = np.clip(-(gx + gy) * 1.4, -.35, 1)
    choco = np.clip(np.array((104, 56, 40.)) * (1 + shine[..., None] * .9) + np.clip(shine - .35, 0, 1)[..., None] * 150, 0, 255)
    shadow = Image.new("RGBA", (n, n), (120, 80, 70, 0))
    shadow.putalpha(Image.fromarray(np.uint8(np.clip(cv2.GaussianBlur(np.roll(np.array(ink), (8, 6), (0, 1)), (0, 0), 8) * .35, 0, 255))))
    im = Image.alpha_composite(im, shadow)
    im = Image.alpha_composite(im, Image.fromarray(np.dstack([choco, np.array(ink)]).astype(np.uint8)))
    out = im.resize((512, 512), Image.LANCZOS)
    v = np.array(out)
    v[v[..., 3] == 0, :3] = 250
    Image.fromarray(v).save(ROOT / "UI/Stories/Plate.png")


def small():
    """「次へ」の三角と、ながれ星の尾"""
    n = 384
    m = Image.new("L", (n, n), 0)
    c, r = np.array((n * .47, n * .5)), n * .20
    ImageDraw.Draw(m).polygon([tuple(c + r * np.array(v)) for v in ((-.62, -1), (1.1, 0), (-.62, 1))], fill=255)
    def grow(px):                                                                # 角を丸く太らせる
        d = cv2.distanceTransform(255 - np.array(m), cv2.DIST_L2, 5)
        return np.clip(px - d + .5, 0, 1)
    out, mid = grow(n * .155), grow(n * .105)
    yy = np.linspace(0, 1, n)[:, None, None]
    pink = np.array((255, 160, 174.)) * (1 - yy) + np.array((238, 104, 126.)) * yy
    body = np.array((255, 252, 246.)) * (1 - mid[..., None]) + pink * mid[..., None]
    gloss = cv2.GaussianBlur(np.roll(grow(n * .03), (-14, -8), (0, 1)).astype(np.float32), (0, 0), 7) * np.clip(1.15 - yy[..., 0] * 1.9, 0, 1)
    body = body + (255 - body) * (gloss * .55)[..., None]
    shade = cv2.GaussianBlur(np.roll(out, 9, 0).astype(np.float32), (0, 0), 9) * .35
    a = out + shade * (1 - out)
    rgb = (body * out[..., None] + np.array((170, 80, 90.)) * (shade * (1 - out))[..., None]) / np.maximum(a, 1e-3)[..., None]
    Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8)).resize((128, 128), Image.LANCZOS).save(ROOT / "UI/Stories/Arrow.png")
    w, h = 512, 48
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    u, v = (x - 24) / (w - 24), (y - h / 2 + .5) / (h / 2)
    tail = np.exp(-(v / np.maximum(.55 * (1 - np.clip(u, 0, 1)), .02)) ** 2) * np.clip(1 - u, 0, 1) ** 1.6 * (u >= 0)
    head = np.exp(-(((x - 24) / 11) ** 2 + ((y - h / 2 + .5) / 11) ** 2))
    a = np.clip(tail + head, 0, 1)
    Image.fromarray(np.dstack([np.full((h, w, 3), 255), a * 255]).astype(np.uint8)).save(ROOT / "UI/Stories/Shooting.png")


if __name__ == "__main__":
    (ROOT / "Resources/Stories").mkdir(parents=True, exist_ok=True)
    (ROOT / "UI/Stories").mkdir(parents=True, exist_ok=True)
    rooms = {n: scene(sys.argv[1], n) for n in SCENES}
    for n, room in rooms.items():
        cv2.imwrite(str(ROOT / f"Resources/Stories/{n}.png"), room)
    for i, (n, cats, props) in enumerate(COVERS):
        cover(rooms[n], n, cats, props).save(ROOT / f"UI/Stories/Story_{i}.png")
    frame()
    plate()
    small()
