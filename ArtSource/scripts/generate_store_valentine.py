"""バレンタインの期間だけ、ストアに載せる画像を作る。
  python3 ArtSource/scripts/generate_store_valentine.py 画面写真のフォルダ
画面写真は、自動テストの -playtestOnly store / choco / partner が撮った 1080x1920 のもの。
出力: Store/google_valentine/ … 画面写真 8 枚、feature.png（1024x500）
      Store/google_valentine/event/ … Play Console の「プロモーション コンテンツ」用（1920x1080 と 1080x1080）。
      こちらは Google の決まりで、文字もロゴも入れない。大事なものは、下 20%・左右 10%・上 15% を除いた中に置く
"""
import os
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from generate_store import A, ROOT, fit, gradient, put, shot, tex

OUT = os.path.join(ROOT, 'Store', 'google_valentine')
PINK, MILK, ROSE = ((255, 206, 218), (255, 236, 230)), ((240, 214, 196), (255, 243, 232)), ((250, 190, 206), (255, 226, 226))

SHOTS = [
    ('store_play22', 'チョコのお菓子を\nぽいっと投げて', PINK, 'Sweets/T05_Cupcake_Choco'),
    ('store_make7_07', '作るたびに\nハートのチョコがたまる', MILK, 'Sweets/T07_RollCake_Choco'),
    ('store_box0', '12粒そろえて\nチョコの箱をいっぱいに', ROSE, '../UI/Choco/Closed'),
    ('store_night0', '箱がいっぱいになると\nショコラ工房が開く', ((226, 208, 240), (248, 232, 242)), ('Cats/Cat_Cookie', 2)),
    ('secret_4', '3匹がこっそり作る\nバレンタインのお話', PINK, 'Cats/Cat_Milk'),
    ('store_menu', '2月8日から14日は\nチョコ週間', MILK, 'Sweets/T03_ChocoPuff'),
    ('partner_eat1', '猫たちのおねだりを\n叶えよう', ((214, 240, 226), (244, 250, 236)), ('Cats/Cat_Caramel', 2)),
    ('store_honey3', 'お店の着せ替えも\nしかけもいっぱい', ((255, 234, 176), (255, 246, 222)), 'Sweets/Bee'),
]


def heart(size):
    """ハートの形（白黒の絵）"""
    n = 4
    t = np.linspace(0, 2 * np.pi, 120)
    x, y = 16 * np.sin(t) ** 3, 13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)
    k = size * n / 34
    m = Image.new('L', (size * n, size * n))
    ImageDraw.Draw(m).polygon([(size * n / 2 + a * k, size * n * .46 - b * k) for a, b in zip(x, y)], fill=255)
    return m.resize((size, size), Image.LANCZOS)


def hearts(im, alpha=105, step=120, size=40):
    """水玉のかわりに、ハートを散らした地"""
    a = Image.new('L', im.size)
    big, small = heart(size), heart(round(size * .6))
    for j, y in enumerate(range(-10, im.height + step, step // 2)):
        for x in range(0, im.width + step, step):
            m = small if j % 2 else big
            a.paste(m, (x + (step // 2 if j % 2 else 0) - m.width // 2, y - m.height // 2), m)
    layer = Image.new('RGBA', im.size, (255, 255, 255, 0))
    layer.putalpha(a.point(lambda v: v * alpha // 255))
    return Image.alpha_composite(im, layer)


def cloth(size, back, edge=26):
    """ショコラ工房のクロスを敷いた机。back より下が天板で、奥へいくほど細かく見える"""
    W, H = size
    tile = cv2.imread(os.path.join(A, 'Resources', 'Shops', 'ClothChoco_Tile.png'))[:, 170:1878]  # 両はしのレースを除く（柄の 5 くり返し分）
    flat = np.vstack([tile, tile])
    h, w = flat.shape[:2]
    mid, far, near = W / 2, W * .62, W * 1.02
    src = np.float32([[0, 0], [w, 0], [w, h * .62], [0, h * .62]])
    dst = np.float32([[mid - far, back], [mid + far, back], [mid + near, H], [mid - near, H]])
    top = cv2.warpPerspective(flat, cv2.getPerspectiveTransform(src, dst), (W, H), flags=cv2.INTER_AREA, borderMode=cv2.BORDER_REFLECT)
    im = Image.fromarray(top[:, :, ::-1]).convert('RGBA')
    m = Image.new('L', (W * 2, H * 2))
    d = ImageDraw.Draw(m)
    d.rectangle((0, back * 2, W * 2, H * 2), fill=255)
    im.putalpha(m.resize((W, H), Image.LANCZOS))
    # 奥のふちのレース
    lace = Image.new('RGBA', (W * 2, H * 2))
    d = ImageDraw.Draw(lace)
    r = edge
    for x in range(-r, W * 2 + r, round(r * 1.7)):
        d.ellipse((x - r, back * 2 - r, x + r, back * 2 + r), fill=(255, 252, 248, 255))
        d.ellipse((x - r * .34, back * 2 - r * .74, x + r * .34, back * 2 - r * .1), fill=(246, 206, 206, 255))
    d.rectangle((0, back * 2, W * 2, back * 2 + r * 1.15), fill=(255, 252, 248, 255))
    d.rectangle((0, back * 2 + r * .55, W * 2, back * 2 + r * .72), fill=(232, 150, 164, 255))
    return Image.alpha_composite(im, lace.resize((W, H), Image.LANCZOS))


def room(size, top, blur, zoom=1.):
    """ショコラ工房の店内。真ん中のハートの窓を中心に切り出す（看板の文字は、消してある）"""
    W, H = size
    r = Image.open(os.path.join(ROOT, 'ArtSource', 'Environment', 'ChocoRoom.png')).convert('RGBA')
    k = max(W / r.width, H / (r.height - top)) * zoom
    r = r.resize((round(r.width * k), round(r.height * k)), Image.LANCZOS)
    x = round(min(max(945 * k - W / 2, 0), r.width - W))
    r = r.crop((x, round(top * k), x + W, round(top * k) + H)).filter(ImageFilter.GaussianBlur(blur))
    return Image.alpha_composite(r, Image.new('RGBA', r.size, (255, 232, 234, 46)))


def full_box(w):
    """12 粒入ったチョコの箱。ゲームの画面と同じ置き方"""
    pitch, low = 230, 30  # render_choco.py の PITCH と、手前の側面のぶん
    box = Image.open(os.path.join(A, 'UI', 'Choco', 'Box.png')).convert('RGBA')
    for i in range(12):
        c = Image.open(os.path.join(A, 'UI', 'Choco', f'Choco_{i}.png')).convert('RGBA')
        x, y = box.width / 2 + (i % 3 - 1) * pitch, box.height / 2 - low + (i // 3 - 1.5) * pitch
        box.alpha_composite(c, (round(x - c.width / 2), round(y - c.height / 2)))
    return fit(box, w=w)


class Scene:
    def __init__(self, im, k):
        self.im, self.k = im, k

    def add(self, what, cx, base, h, turn=0., ground=True):
        """足もと（下の真ん中）で置く。足もとには、机に落ちる影"""
        k = self.k
        t = tex(*what) if isinstance(what, tuple) else tex(what) if isinstance(what, str) else what
        t = fit(t, h=round(h * k))
        if turn:
            t = t.rotate(turn, Image.BICUBIC, expand=True)
            t = t.crop(t.getbbox())
        x, y = round(cx * k - t.width / 2), round(base * k - t.height)
        if ground:
            s = Image.new('L', self.im.size)
            w, d = t.width * .46, max(t.width * .10, 6)
            ImageDraw.Draw(s).ellipse((cx * k - w, base * k - d * 1.35, cx * k + w, base * k + d * .65), fill=150)
            s = s.filter(ImageFilter.GaussianBlur(d * .45))
            dark = Image.new('RGBA', self.im.size, (128, 58, 62, 0))
            dark.putalpha(s)
            self.im = Image.alpha_composite(self.im, dark)
        self.im = put(self.im, t, (x, y), round(12 * k / 2), round(6 * k / 2), .30)


def sparkle(im, seed, n, area, sizes, color=(255, 255, 255)):
    """舞っているハート"""
    rng = np.random.default_rng(seed)
    pink = Image.open(os.path.join(A, 'Textures', 'Effects', 'Heart.png')).convert('RGBA')
    pink = pink.crop(pink.getbbox())
    for _ in range(n):
        s = int(rng.integers(*sizes))
        h = fit(pink, w=s).rotate(float(rng.uniform(-28, 28)), Image.BICUBIC, expand=True)
        h.putalpha(h.getchannel('A').point(lambda v, a=rng.uniform(.55, .95): int(v * a)))
        im.alpha_composite(h, (int(rng.uniform(area[0], area[2] - s)), int(rng.uniform(area[1], area[3] - s))))
    return im


def feature():
    k, W, H = 2, 2048, 1000
    im = room((W, H), 60, 6)
    im = put(im, cloth((W, H), 742), (0, 0), 20, -10, .28)
    im = sparkle(im, 5, 16, (40, 30, W - 40, 640), (34, 74))
    s = Scene(im, k)
    s.add('Sweets/T09_DecorationCake', 146, 412, 208)
    s.add(full_box(600), 880, 424, 224, -7)
    s.add('Cats/Cat_Milk', 372, 462, 168)
    s.add(('Cats/Cat_Caramel', 2), 512, 474, 168)
    s.add('Cats/Cat_Cookie', 652, 462, 168)
    s.add('Sweets/T05_Cupcake_Choco', 262, 474, 108)
    s.add('Sweets/T03_ChocoPuff', 764, 476, 92)
    s.add('../UI/Choco/Heart', 84, 478, 50, 8)
    s.add('../UI/Choco/Choco_10', 962, 482, 56)
    logo = Image.open(os.path.join(A, 'UI', 'Logo.png')).convert('RGBA')
    logo = fit(logo.crop(logo.getbbox()), h=292 * k)
    im = put(s.im, logo, ((W - logo.width) // 2, 16 * k), 18, 12, .4)
    im.resize((1024, 500), Image.LANCZOS).convert('RGB').save(os.path.join(OUT, 'feature.png'))


def event(size, name, place):
    """文字もロゴもない絵。猫 3 匹と、いっぱいになったチョコの箱"""
    k = 2
    W, H = size[0] * k, size[1] * k
    back, top, zoom, items = place
    im = room((W, H), top, 5, zoom)
    im = put(im, cloth((W, H), back * k, 40), (0, 0), 26, -12, .28)
    im = sparkle(im, 11, 18, (W * .06, H * .05, W * .94, H * .62), (50, 118))
    s = Scene(im, k)
    for it in items:
        s.add(*it)
    s.im.resize(size, Image.LANCZOS).convert('RGB').save(os.path.join(OUT, 'event', name))


if __name__ == '__main__':
    os.makedirs(os.path.join(OUT, 'event'), exist_ok=True)
    for i, s in enumerate(SHOTS):
        shot(sys.argv[1], i, *s, pattern=hearts, out=OUT)
    feature()
    box = full_box(700)
    event((1920, 1080), 'primary_1920x1080.png', (640, 0, 1., [
        ('Sweets/T09_DecorationCake', 400, 745, 330),
        ('Sweets/T07_RollCake_Choco', 1530, 745, 270),
        ('Cats/Cat_Milk', 650, 770, 400),
        ('Cats/Cat_Cookie', 1270, 770, 400),
        (('Cats/Cat_Caramel', 2), 960, 735, 420),
        (box, 960, 905, 300, 0),
        ('Sweets/T03_ChocoPuff', 480, 860, 165),
        ('Sweets/T05_Cupcake_Choco', 1440, 860, 195),
        ('../UI/Choco/Closed', 712, 880, 150, 6),
        ('../UI/Choco/Heart', 1208, 868, 100, -8),
    ]))
    event((1080, 1080), 'square_1080x1080.png', (660, 0, 1., [
        ('Cats/Cat_Milk', 244, 800, 345),
        ('Cats/Cat_Cookie', 846, 800, 345),
        (('Cats/Cat_Caramel', 2), 542, 755, 372),
        (box, 540, 935, 285, 0),
        ('Sweets/T03_ChocoPuff', 262, 915, 145),
        ('Sweets/T05_Cupcake_Choco', 826, 915, 172),
    ]))
