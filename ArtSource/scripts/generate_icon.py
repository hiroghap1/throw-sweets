"""アプリのアイコン（お菓子を抱えた猫）を描く。

実行: python3 ArtSource/scripts/generate_icon.py [案の名前]   （約 30 秒。省くと CHOICE）
      python3 ArtSource/scripts/generate_icon.py --all フォルダ   （全部の案を見比べる用に書き出す）
      このあと Unity で AppIcon.Apply を実行すると、アプリの設定に入る
出力: PoittoSweets/Assets/UI/Icon/
  Icon.png        1024x1024 透明なし。iPhone とストア用
  Icon_Front.png  432x432 猫とお菓子だけ。Android の手前の層（機種ごとに丸や角丸に切り抜かれるので、丸の中に収める）
  Icon_Back.png   432x432 背景だけ。Android の奥の層
猫は generate_cat_sprites.py の形をそのまま使い、アイコン用の姿勢で大きく描き直す。
"""
import sys

import cv2
import numpy as np

import generate_cat_sprites as cat
from generate_sweet_sprites import ROOT

OUT = ROOT / "PoittoSweets" / "Assets" / "UI" / "Icon"
SWEETS = ROOT / "PoittoSweets" / "Assets" / "Textures" / "Sweets"
SIZE = 1024
TOP = 2.50                                                                       # 耳の先の高さ
CHOICE = "cupcake"
LAYER, FIT = 432, .645                                                           # Android の層の大きさと、その中での絵の大きさ（見えるのは中央の 2/3 の丸）

# cat: 猫、mood: 表情、hand: 手、tilt: 首のかしげ、scale: 1 が何画素か、top: 耳の先の y、sweet: (絵, 幅, 中心 x, 上端 y)、back: 背景の中央と端の色（RGB）
PLANS = {
    "macaron": dict(cat="Milk", mood="want", hand=(.50, .44, .84), tilt=-3, scale=384, top=40, sweet=("T02_Macaron_Pink", 392, 512, 700), back=((255, 240, 218), (250, 146, 150))),
    "cupcake": dict(cat="Caramel", mood="want", hand=(.50, .55, .80), tilt=0, scale=330, top=118, cup=True, back=((255, 236, 226), (244, 130, 138))),
    "shortcake": dict(cat="Caramel", mood="happy", hand=(.60, .44, .84), tilt=3, scale=384, top=40, sweet=("T08_Shortcake", 440, 500, 716), back=((255, 246, 222), (134, 204, 178))),
}


def first(name):
    """4 表情の並びから、ふつうの顔の 1 枚を余白なしで取り出す"""
    m = cv2.imread(str(SWEETS / f"{name}.png"), cv2.IMREAD_UNCHANGED).astype(np.float32)
    h = m.shape[0] // 2
    m = m[:h, :h]
    ys, xs = np.where(m[..., 3] > 8)
    return m[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def over(base, img, mask):
    """base（色と透明度、0〜1 の不透明度）へ重ねる"""
    m = mask[..., None]
    a = base[..., 3:] * (1 - m) + m
    base[..., :3] = (base[..., :3] * base[..., 3:] * (1 - m) + img * m) / np.maximum(a, 1e-4)
    base[..., 3:] = a


def place(base, art, width, cx, top, shadow=0.):
    """art を幅 width にして、上端を top に合わせて置く。下にはみ出した分は切れる"""
    w, h = round(width), round(width * art.shape[0] / art.shape[1])
    pre = np.dstack([art[..., :3] * art[..., 3:] / 255, art[..., 3] / 255])
    pre = cv2.resize(pre, (w, h), interpolation=cv2.INTER_AREA if w < art.shape[1] else cv2.INTER_CUBIC)
    full = np.zeros((SIZE, SIZE, 4), np.float32)
    x, y = round(cx - w / 2), round(top)
    y0, y1 = max(0, y), min(SIZE, y + h)
    full[y0:y1, x:x + w] = pre[y0 - y:y1 - y]
    m = np.clip(full[..., 3], 0, 1)
    if shadow:
        s = cv2.GaussianBlur(m, (0, 0), 20) * shadow * (base[..., 3])
        over(base, np.full((SIZE, SIZE, 3), (96, 88, 170), np.float32), np.minimum(s, base[..., 3]) * (1 - m))
    over(base, np.clip(full[..., :3] / np.maximum(m, 1e-3)[..., None], 0, 255), m)


def draw_cat(plan):
    """猫の絵と、輪郭・いちばん手前に出す手"""
    pose = dict(hand=plan["hand"], ear=(.84, 2.48), tilt=plan["tilt"])
    cat.SCALE = plan["scale"]
    cat.W = cat.H = SIZE
    cat.BASE = (plan["top"] + cat.SCALE * TOP) / SIZE
    keep = {}
    march = cat.march

    def spy(*a):
        keep["r"] = march(*a)
        return keep["r"]

    cat.march = spy
    if plan.get("cup"):                                                          # カップに入っている: 体は描かず、ふちにかけた手だけ
        cat.body = lambda p, pose: np.full_like(p[0], 9)
        cat.arms = lambda p, pose: cat.ell((np.abs(p[0]), p[1], p[2]), pose["hand"], (.19, .17, .16))
    img, mask, front = cat.shade(plan["cat"], pose)
    cat.march = march
    idx, p, part = keep["r"][:3]
    paw = np.zeros(SIZE * SIZE * cat.SS ** 2, np.float32)
    h = pose["hand"]
    d = np.sqrt((np.abs(p[0]) - h[0]) ** 2 + (p[1] - h[1]) ** 2 + (p[2] - h[2]) ** 2)
    paw[idx] = (part == 1) & (d < .205) & ((cat.ell((np.abs(p[0]), p[1], p[2]), (.40, .205, .64), (.225, .225, .17)) > .02) | bool(plan.get("cup")))   # 足は入れない
    paw = cv2.GaussianBlur(cv2.resize(paw.reshape(SIZE * cat.SS, -1), (SIZE, SIZE), interpolation=cv2.INTER_AREA), (0, 0), 1.2)
    drawn = cat.face(img, plan["mood"], plan["cat"], pose)
    return drawn * (1 - front[..., None]) + img * front[..., None], mask, paw


def background(plan, zoom=1.):
    """真ん中が明るい地に、うすい光の筋。zoom は、まわりが切り取られる Android 用に模様を中央へ寄せる倍率"""
    v, u = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32)
    x, y = (u - 512) * zoom, (v - 512) * zoom + 42
    r = np.hypot(x, y) / 700
    a, b = (np.float32(c[::-1]) for c in plan["back"])
    k = cat.step(r, .28, 1.02)[..., None]
    img = a * (1 - k) + b * k
    ray = cat.step(np.cos(np.arctan2(y, x) * 14), -.12, .12) * cat.step(r, .25, .6)
    return np.clip(img + 255 * .13 * ray[..., None], 0, 255)


def draw(name):
    plan = PLANS[name]
    img, mask, paw = draw_cat(plan)
    art = np.zeros((SIZE, SIZE, 4), np.float32)
    if plan.get("cup"):
        cup = first("T05_Cupcake_Choco")
        place(art, cup[round(cup.shape[0] * .56):], 640, 512, 676)                # 紙のカップ
    wide = cv2.GaussianBlur(cv2.dilate(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (17, 17))), (0, 0), 3)
    over(art, np.full_like(img, (92, 104, 176)), wide * .42)
    over(art, img, mask)
    if plan.get("cup"):                                                          # 頭の上のクリーム。下のチョコとの境目は明るさで切り分ける
        cream = first("T04_Cupcake_Pink")
        cream = cream[:round(cream.shape[0] * .50)]
        light = cat.step(cream[..., :3].min(2) * .5 + cream[..., :3].max(2) * .5, 96, 128)
        n, lab, stat, _ = cv2.connectedComponentsWithStats((light > .3).astype(np.uint8))
        keep = lab == 1 + stat[1:, 4].argmax()
        cream[..., 3] *= cv2.GaussianBlur(cv2.dilate(keep.astype(np.uint8), np.ones((3, 3))).astype(np.float32), (0, 0), 1) * light
        cream[..., 3] = np.where(cream[..., 3] < 20, 0, cream[..., 3])
        xs = np.where(cream[..., 3].max(0) > 0)[0]
        place(art, cream[:, xs[0]:xs[-1] + 1], 410, 512, 10, .55)
    if "sweet" in plan:
        sweet, width, cx, top = plan["sweet"]
        place(art, first(sweet), width, cx, top, .55)
        edge = cv2.GaussianBlur(paw, (0, 0), 9) * .5
        over(art, np.full_like(img, (80, 84, 160)), np.minimum(edge, art[..., 3]) * (1 - paw))
        over(art, img, paw * mask)
    back = background(plan)
    a = art[..., 3:]
    return np.clip(back * (1 - a) + art[..., :3] * a, 0, 255).astype(np.uint8), np.dstack([np.clip(art[..., :3], 0, 255), art[..., 3] * 255]).astype(np.uint8), background(plan, 1.5).astype(np.uint8)


def android(front, back):
    """Android の 2 つの層。手前と奥は別々に少し動くので、分けて渡す"""
    n = round(LAYER * FIT)
    pre = front.astype(np.float32)
    pre[..., :3] *= pre[..., 3:] / 255
    pre = cv2.resize(pre, (n, n), interpolation=cv2.INTER_AREA)
    pad = (LAYER - n) // 2
    layer = np.zeros((LAYER, LAYER, 4), np.float32)
    layer[pad:pad + n, pad:pad + n] = pre
    a = layer[..., 3:]
    art = np.dstack([np.clip(layer[..., :3] * 255 / np.maximum(a, 1), 0, 255), a])
    return art.astype(np.uint8), cv2.resize(back, (LAYER, LAYER), interpolation=cv2.INTER_AREA)


if __name__ == "__main__":
    if sys.argv[1:2] == ["--all"]:
        for name in PLANS:
            cv2.imwrite(f"{sys.argv[2]}/icon_{name}.png", draw(name)[0])
        sys.exit()
    full, front, back = draw(sys.argv[1] if len(sys.argv) > 1 else CHOICE)
    OUT.mkdir(parents=True, exist_ok=True)
    cv2.imwrite(str(OUT / "Icon.png"), full)
    for name, layer in zip(("Front", "Back"), android(front, back)):
        cv2.imwrite(str(OUT / f"Icon_{name}.png"), layer)
    print("[icon]", OUT)
