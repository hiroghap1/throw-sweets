"""ストアに載せる画像を作る。
  python3 ArtSource/scripts/generate_store.py 画面写真のフォルダ
画面写真は、自動テスト（Playtest.Run -playtestOut フォルダ）が撮った 1080x1920 のものをそのまま使う。絵は足さず、上に一言だけ添える。
出力: Store/google/ … 画面写真 8 枚（1080x1920）、フィーチャー グラフィック（1024x500）、アイコン（512x512）
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
A = os.path.join(ROOT, 'PoittoSweets', 'Assets')
OUT = os.path.join(ROOT, 'Store', 'google')
FONT = os.path.join(A, 'UI', 'Fonts', 'MPLUSRounded1c-ExtraBold.ttf')
BROWN, PINK, CREAM = (92, 52, 40), (238, 104, 136), (255, 250, 243)

# 画面写真の名前, 一言（2 行まで）, 背景の色（上, 下）, すみに置く絵
SHOTS = [
    ('play_end', '同じお菓子を\nぽいっと投げて', ((255, 214, 224), (255, 238, 226)), 'Sweets/T02_Macaron_Pink'),
    ('merge_7', 'くっつくと\nもっと大きなお菓子に', ((255, 226, 196), (255, 244, 226)), 'Sweets/T07_RollCake_Choco'),
    ('partner_eat1', '猫たちのおねだりを\n叶えよう', ((214, 240, 226), (244, 250, 236)), 'Cats/Cat_Milk'),
    ('honey_boost1', 'はちみつに、回るお皿\nしかけもいっぱい', ((255, 234, 176), (255, 246, 222)), 'Sweets/Bee'),
    ('shop10_play', 'お店が変わると\nテーブルも着せ替え', ((198, 230, 248), (236, 248, 252)), 'Sweets/T05_Cupcake_Choco'),
    ('shop_all', '星を集めて\n6つのお店をめぐろう', ((255, 214, 224), (255, 238, 226)), 'Cats/Cat_Cookie'),
    ('story0_5', 'お店に暮らす\n3匹の小さなお話', ((222, 214, 246), (246, 238, 250)), 'Cats/Cat_Caramel'),
    ('zukan_all', 'ぜんぶ見つけたら\nお菓子図鑑のできあがり', ((255, 226, 196), (255, 244, 226)), 'Sweets/T08_Shortcake'),
]


def tex(name, face=0):
    """絵を 1 つ読む。お菓子は 2x2、猫は 3x2 で表情が並んでいるので、face 番目だけを切り出す"""
    base = os.path.join(A, 'Textures', name + '.png')
    if not os.path.exists(base):  # 種類ごとのフォルダが違うものは探す
        for d, _, fs in os.walk(os.path.join(A, 'Textures')):
            if os.path.basename(name) + '.png' in fs:
                base = os.path.join(d, os.path.basename(name) + '.png')
    im = Image.open(base).convert('RGBA')
    if name != 'Backdrop' and not name.startswith('../'):  # ../UI/… は 1 枚だけの絵
        cols, rows = (3, 2) if 'Cats' in name else (2, 2)
        w, h = im.width // cols, im.height // rows
        x, y = face % cols * w, face // cols * h
        im = im.crop((x, y, x + w, y + h))
    return im.crop(im.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox())


def fit(im, w=None, h=None):
    k = w / im.width if w else h / im.height
    return im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)


def gradient(size, top, bottom):
    g = Image.new('RGB', (1, 256))
    g.putdata([tuple(round(a + (b - a) * y / 255) for a, b in zip(top, bottom)) for y in range(256)])
    return g.resize(size, Image.BICUBIC).convert('RGBA')


def dots(im, alpha=90, step=96, r=13):
    layer = Image.new('RGBA', im.size)
    d = ImageDraw.Draw(layer)
    for j, y in enumerate(range(0, im.height + step, step // 2)):
        for x in range(0, im.width + step, step):
            cx = x + (step // 2 if j % 2 else 0)
            d.ellipse((cx - r, y - r, cx + r, y + r), fill=(255, 255, 255, alpha))
    return Image.alpha_composite(im, layer)


def shadow(im, layer, pos, blur, dy, color=(150, 80, 80), k=0.38):
    a = Image.new('L', im.size)
    a.paste(layer.getchannel('A'), (pos[0], pos[1] + dy))
    a = a.filter(ImageFilter.GaussianBlur(blur)).point(lambda v: int(v * k))
    s = Image.new('RGBA', im.size, color + (0,))
    s.putalpha(a)
    return Image.alpha_composite(im, s)


def put(im, layer, pos, blur=14, dy=10, k=0.38):
    im = shadow(im, layer, pos, blur, dy, k=k)
    im.alpha_composite(layer, (max(pos[0], 0), max(pos[1], 0)), (max(-pos[0], 0), max(-pos[1], 0)))
    return im


def rounded(size, r):
    m = Image.new('L', (size[0] * 2, size[1] * 2))
    ImageDraw.Draw(m).rounded_rectangle((0, 0, size[0] * 2 - 1, size[1] * 2 - 1), r * 2, fill=255)
    return m.resize(size, Image.LANCZOS)


def words(im, text, cy, size, fill=BROWN, edge=12):
    f = ImageFont.truetype(FONT, size)
    lines = text.split('\n')
    lh = round(size * 1.34)
    layer = Image.new('RGBA', im.size)
    d = ImageDraw.Draw(layer)
    for i, line in enumerate(lines):
        y = cy + (i - (len(lines) - 1) / 2) * lh
        d.text((im.width / 2, y), line, font=f, fill=fill, anchor='mm', stroke_width=edge, stroke_fill=(255, 255, 255))
    for i, line in enumerate(lines):
        y = cy + (i - (len(lines) - 1) / 2) * lh
        d.text((im.width / 2, y), line, font=f, fill=fill, anchor='mm')
    return put(im, layer, (0, 0), 8, 6, 0.25)


def shot(src, i, name, text, colors, corner, pattern=dots, out=OUT):
    W, H = 1080, 1920
    im = pattern(gradient((W, H), *colors))
    screen = Image.open(os.path.join(src, name + '.png')).convert('RGBA')
    assert screen.size == (W, H), (name, screen.size)
    w = 844
    screen = fit(screen, w=w)
    screen.putalpha(rounded(screen.size, 44))
    b = 14
    card = Image.new('RGBA', (w + b * 2, screen.height + b * 2), (255, 255, 255, 255))
    card.putalpha(rounded(card.size, 56))
    card.alpha_composite(screen, (b, b))
    y = H - card.height - 40
    im = put(im, card, ((W - card.width) // 2, y), 26, 16)
    im = words(im, text, y // 2 + 6, 74)
    c = tex(*corner) if isinstance(corner, tuple) else tex(corner)  # 表情も選ぶときは (名前, 番号)
    c = fit(c, h=230) if 'Cats' in str(corner) else fit(c, w=210)
    im = put(im, c, (W - c.width - 14, H - c.height - 26) if i % 2 else (14, H - c.height - 26), 12, 8)
    im.convert('RGB').save(os.path.join(out, f'{i + 1:02d}_{name}.png'))


def feature():
    k = 2
    W, H = 1024 * k, 500 * k
    back = Image.open(os.path.join(A, 'Textures', 'Environment', 'Backdrop.png')) if os.path.exists(os.path.join(A, 'Textures', 'Environment', 'Backdrop.png')) else None
    if back is None:
        back = tex('Backdrop')
    back = fit(back.convert('RGBA'), w=W)
    top = round(back.height * .10)  # 棚とランプのあたり
    im = back.crop((0, top, W, top + H)).filter(ImageFilter.GaussianBlur(7))
    im = Image.alpha_composite(im, Image.new('RGBA', im.size, (255, 226, 226, 96)))
    # 手前のテーブルクロス
    table = Image.new('RGBA', (W, H))
    d = ImageDraw.Draw(table)
    ty, cell = int(H * .74), 64
    d.rectangle((0, ty, W, H), fill=(255, 236, 232, 255))
    stripes = Image.new('RGBA', (W, H))
    for x in range(0, W, cell * 2):
        ImageDraw.Draw(stripes).rectangle((x, ty, x + cell - 1, H), fill=(240, 140, 160, 92))
    table = Image.alpha_composite(table, stripes)
    stripes = Image.new('RGBA', (W, H))
    for y in range(ty, H, cell * 2):
        ImageDraw.Draw(stripes).rectangle((0, y, W, y + cell - 1), fill=(240, 140, 160, 92))
    table = Image.alpha_composite(table, stripes)
    im = put(im, table, (0, 0), 20, -10, 0.3)

    def stand(name, cx, base, h, face=0):  # 足もと（下の真ん中）で置く
        nonlocal im
        t = fit(tex(name, face), h=h * k)
        im = put(im, t, (round(cx * k - t.width / 2), round(base * k - t.height)), 16, 12, 0.42)

    stand('Sweets/T11_GrandCake', 152, 404, 220)
    stand('Sweets/T07_RollCake_Choco', 872, 398, 170)
    stand('Cats/Cat_Milk', 372, 462, 168)
    stand('Cats/Cat_Caramel', 512, 474, 168, 2)
    stand('Cats/Cat_Cookie', 652, 462, 168)
    stand('Sweets/T05_Cupcake_Choco', 262, 470, 112)
    stand('Sweets/T03_ChocoPuff', 762, 472, 96)
    stand('Sweets/T01_Macaron_Mint', 106, 474, 74)
    stand('Sweets/T02_Macaron_Pink', 924, 474, 74)
    logo = Image.open(os.path.join(A, 'UI', 'Logo.png')).convert('RGBA')
    logo = fit(logo.crop(logo.getbbox()), h=292 * k)
    im = put(im, logo, ((W - logo.width) // 2, 16 * k), 18, 12, 0.4)
    im.resize((1024, 500), Image.LANCZOS).convert('RGB').save(os.path.join(OUT, 'feature.png'))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for i, s in enumerate(SHOTS):
        shot(sys.argv[1], i, *s)
    feature()
    icon = Image.open(os.path.join(A, 'UI', 'Icon', 'Icon.png')).convert('RGBA').resize((512, 512), Image.LANCZOS)
    icon.save(os.path.join(OUT, 'icon.png'), optimize=True)
