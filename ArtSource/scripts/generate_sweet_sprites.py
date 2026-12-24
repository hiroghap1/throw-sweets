"""お菓子の 2D スプライト（4 表情アトラス）を image.png から作る。

実行: python3 ArtSource/scripts/generate_sweet_sprites.py   （macOS。切り抜きに Vision を使う）

出力（PoittoSweets/Assets/Textures/Sweets/）: <名前>.png 1024x1024, 2x2 セル
  左上=通常 / 右上=瞬き / 左下=びっくり / 右下=ギュッ（SweetFace.CellOffset と同じ並び）
通常顔はモックの絵そのまま。他の表情は目と口だけを消して描き直す。
チョコのカップケーキだけはモックに顔が無いので、4 表情とも描き足す（paint）。
"""
import subprocess
import tempfile
from pathlib import Path

import cv2
import numpy as np
from scipy.interpolate import PchipInterpolator

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
OUT = ROOT / "PoittoSweets" / "Assets" / "Textures" / "Sweets"
UP = 4           # 作業倍率
CELL = 512
BODY = 0.92      # セル幅に対するお菓子の幅（quad 指定が無いとき。表示側の倍率は 1/BODY）
FOOT = 0.47      # quad 指定時: 当たり判定の中心から絵の底までの距離（直径比）
INK = (12, 14, 38)

# crop: モック画素。eyes / mouth: 作業倍率の画素 (cx, cy, rx, ry)
# quad: 背の高いお菓子用。絵を貼る板の大きさ（直径比。Phase1SceneSetup.SweetSprites の quad と一致させる）
# extra: 口の端や飾りの粒など、顔を描き直すときに一緒に消す場所
# width: 絵の幅（直径比） / trim: 輪郭を内側へ削る量（作業倍率の画素）
SPRITES = {
    "T01_Macaron_Pink": dict(crop=(345, 1265, 600, 1500), eyes=[(385, 531, 42, 47), (647, 531, 42, 47)], mouth=(516, 566, 45, 26),
                             cheeks=[(329, 584, 37, 25), (699, 584, 37, 25)], repair=True),
    "T01_Macaron_Mint": dict(crop=(690, 905, 880, 1065), eyes=[(283, 381, 34, 37), (486, 391, 34, 37)], mouth=(385, 416, 37, 22),
                             cheeks=[(239, 416, 29, 20), (523, 429, 29, 20)], repair=False),
    "T02_ChocoPuff": dict(crop=(640, 725, 835, 905), eyes=[(279, 484, 36, 40), (513, 506, 36, 40)], mouth=(394, 532, 40, 29),
                          cheeks=[(233, 525, 30, 22), (551, 554, 30, 22)], repair=False),
    "T03_Cupcake_Pink": dict(crop=(612, 395, 725, 510), eyes=[(151, 342, 19, 23), (263, 347, 19, 23)], mouth=(206, 362, 20, 12),
                             cheeks=[(131, 361, 15, 11), (285, 369, 15, 11)], repair=False, quad=1.6, width=0.95),
    "T03_Cupcake_Choco": dict(crop=(150, 480, 285, 645), eyes=[(188, 268, 23, 27), (318, 268, 23, 27)], mouth=(253, 286, 23, 14),
                              cheeks=[(156, 298, 20, 13), (350, 298, 20, 13)], repair=False, quad=1.6, width=0.95, paint=True,
                              extra=[(247, 249, 14, 18), (320, 243, 10, 10)]),
    "T04_RollCake_Choco": dict(crop=(90, 665, 325, 925), eyes=[(483, 777, 31, 35), (631, 748, 31, 35)], mouth=(561, 789, 30, 18),
                               cheeks=[(455, 820, 23, 17), (667, 782, 24, 17)], repair=False, quad=1.35, width=1.0, trim=13),
    "T04_RollCake_Pink": dict(crop=(615, 510, 805, 705), eyes=[(394, 571, 27, 31), (526, 555, 26, 31)], mouth=(462, 585, 25, 15),
                              cheeks=[(365, 605, 22, 14), (554, 584, 22, 14)], repair=False, quad=1.35, width=1.0),
    "T08_GrandCake": dict(crop=(315, 185, 630, 465), eyes=[(526, 614, 43, 48), (786, 614, 42, 48)], mouth=(657, 667, 47, 30),
                          cheeks=[(474, 670, 35, 24), (838, 670, 35, 24)], repair=False, quad=1.08, width=1.0,
                          extra=[(618, 646, 14, 14), (697, 646, 14, 14)]),
}


def cut(crop, repair, tool, tmp, trim=7):
    x0, y0, x1, y1 = crop
    img = cv2.imread(str(ROOT / "image.png"))[y0:y1, x0:x1]
    img = cv2.resize(img, None, fx=UP, fy=UP, interpolation=cv2.INTER_LANCZOS4)
    src, dst = tmp / "c.png", tmp / "m.png"
    cv2.imwrite(str(src), img)
    subprocess.run([str(tool), str(src), str(dst)], check=True, stdout=subprocess.DEVNULL)
    mask = cv2.imread(str(dst), 0)
    if repair:  # 発射ラインと弾道ドットが重なっている部分の輪郭を、前後の輪郭からなめらかに引き直す
        cx, cy = 516, 480
        cnt = max(cv2.findContours((mask > 128).astype(np.uint8), cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)[0], key=len)[:, 0]
        x, y = cnt[:, 0], cnt[:, 1]
        ok = ~(((y > 245) & (y < 415) & (abs(x - cx) > 250)) | ((y < 120) & (abs(x - 540) < 95)))
        ang, rad = np.arctan2(y - cy, x - cx)[ok], np.hypot(x - cx, y - cy)[ok]
        order = np.argsort(ang)
        ang, rad = ang[order], rad[order]
        ang, rad = np.r_[ang - 2 * np.pi, ang, ang + 2 * np.pi], np.r_[rad, rad, rad]
        t = np.linspace(-np.pi, np.pi, 1440, endpoint=False)
        bins = np.array([np.median(rad[abs(ang - v) < 0.012]) if (abs(ang - v) < 0.012).any() else np.nan for v in t])
        good = ~np.isnan(bins)
        tt, bb = np.r_[t[good] - 2 * np.pi, t[good], t[good] + 2 * np.pi], np.tile(bins[good], 3)
        r = PchipInterpolator(tt, bb)(t)
        mask = np.zeros_like(mask)
        cv2.fillPoly(mask, [np.stack([cx + r * np.cos(t), cy + r * np.sin(t)], 1).round().astype(np.int32)], 255)
        glow = np.zeros_like(mask)
        cv2.ellipse(glow, (542, 62), (75, 42), 0, 0, 360, 255, -1)
        # ドットの光が乗った頂部は、すぐ下のシェルの色で塗り直す
        below = cv2.GaussianBlur(np.roll(img, -48, axis=0), (0, 0), 5).astype(np.float32)
        g = cv2.GaussianBlur(glow, (0, 0), 7)[..., None] / 255.0
        img = (img * (1 - g) + below * g).astype(np.uint8)
    # 背景色のにじみを避けて 1px（モック換算）ほど内側へ
    mask = cv2.erode(mask, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (trim, trim)))
    return img, cv2.GaussianBlur(mask, (0, 0), 1.6)


def erase_face(img, spec):
    m = np.zeros(img.shape[:2], np.uint8)
    cheeks = spec["cheeks"] if spec["eyes"] else []  # 目に接しているので一緒に消し、あとで描き戻す
    for cx, cy, rx, ry in spec["eyes"] + [spec["mouth"]] + cheeks + spec.get("extra", []):
        cv2.ellipse(m, (cx, cy), (rx + 5, ry + 5), 0, 0, 360, 255, -1)
    small = cv2.inpaint(cv2.resize(img, None, fx=.5, fy=.5, interpolation=cv2.INTER_AREA),
                        cv2.resize(m, None, fx=.5, fy=.5, interpolation=cv2.INTER_NEAREST), 5, cv2.INPAINT_TELEA)
    fill = cv2.GaussianBlur(cv2.resize(small, (img.shape[1], img.shape[0]), interpolation=cv2.INTER_CUBIC), (0, 0), 3)
    a = cv2.GaussianBlur(m, (0, 0), 2)[..., None] / 255.0
    out = img * (1 - a) + fill * a
    if cheeks:
        out = blush(out, cheeks)
    return out.astype(np.uint8)


def blush(img, cheeks):
    c = np.zeros(img.shape[:2], np.uint8)
    for cx, cy, rx, ry in cheeks:
        cv2.ellipse(c, (cx, cy), (rx - 1, ry - 1), 0, 0, 360, 255, -1)
    c = cv2.GaussianBlur(c, (0, 0), 3)[..., None] / 255.0 * 0.78
    return img * (1 - c) + np.array([88, 82, 238]) * c


def paint_eyes(img, spec):
    """モックの目（黒い楕円 + 左上寄りの白いハイライト + 下側の茶色い照り）を描く"""
    k = 4
    big = cv2.resize(img, None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC)
    for cx, cy, rx, ry in spec["eyes"]:
        cv2.ellipse(big, (cx * k, cy * k), (rx * k, ry * k), 0, 0, 360, (8, 10, 34), -1)
        cv2.ellipse(big, (cx * k, int((cy + ry * .45) * k)), (int(rx * .55 * k), int(ry * .32 * k)), 0, 0, 360, (16, 30, 66), -1)
        cv2.circle(big, (int((cx - rx * .22) * k), int((cy - ry * .38) * k)), int(rx * .34 * k), (250, 252, 255), -1)
    return cv2.GaussianBlur(cv2.resize(big, (img.shape[1], img.shape[0]), interpolation=cv2.INTER_AREA), (0, 0), .8)


def draw(img, spec, kind):
    out = img.copy()
    mx, my, mw, mh = spec["mouth"]
    th = max(7, int(mw * 0.21))
    def line(pts, width=th):
        cv2.polylines(out, [np.round(np.array(pts) * 16).astype(np.int32)], False, INK, width, cv2.LINE_AA, 4)
        for p in (pts[0], pts[-1]):
            cv2.circle(out, (round(p[0] * 16), round(p[1] * 16)), width * 8, INK, -1, cv2.LINE_AA, 4)
    def arc(cx, cy, rx, ry, a0, a1):
        t = np.radians(np.linspace(a0, a1, 32))
        line(np.stack([cx + rx * np.cos(t), cy + ry * np.sin(t)], 1).tolist())
    for i, (cx, cy, rx, ry) in enumerate(spec["eyes"]):
        if kind == "blink":
            arc(cx, cy + ry * .25, rx * .75, ry * .55, 200, 340)
        elif kind == "squint":
            d = 1 if i == 0 else -1
            line([(cx - d * rx * .6, cy - ry * .5), (cx + d * rx * .5, cy), (cx - d * rx * .6, cy + ry * .5)])
    if kind in ("blink", "smile"):
        arc(mx, my - mh * .4, mw * .62, mh * .75, 15, 165)
    elif kind == "squint":
        arc(mx, my + mh * .45, mw * .5, mh * .6, 200, 340)
    else:
        cv2.ellipse(out, (mx, my + 3), (int(mw * .42), int(mw * .52)), 0, 0, 360, INK, -1, cv2.LINE_AA)
        cv2.ellipse(out, (mx, my + 3 + int(mw * .16)), (int(mw * .24), int(mw * .24)), 0, 0, 360, (84, 92, 226), -1, cv2.LINE_AA)
    return out


def to_cell(img, mask, spec):
    x, y, w, h = cv2.boundingRect((mask > 100).astype(np.uint8))
    # 透明部分にも縁の色を広げ、縮小表示で背景色の縁取りが出ないようにする
    known = (mask > 200).astype(np.float32)
    acc, fill = known.copy(), img * known[..., None]
    col = fill.copy()
    for s in (3, 8, 20, 60):
        n, d = cv2.GaussianBlur(fill, (0, 0), s), cv2.GaussianBlur(known, (0, 0), s)
        hole = (acc < .5) & (d > .02)
        col[hole] = (n / np.maximum(d, 1e-4)[..., None])[hole]
        acc[hole] = 1
    quad = spec.get("quad")
    k = CELL * (spec["width"] / quad if quad else BODY) / w
    ty = CELL * (.5 + FOOT / quad) - k * (y + h) if quad else CELL / 2 - k * (y + h / 2)
    M = np.float32([[k, 0, CELL / 2 - k * (x + w / 2)], [0, k, ty]])
    if quad:
        top = (CELL / 2 - (k * y + ty)) / CELL * quad
        assert k * y + ty > 4, "絵がセルからはみ出している。quad を大きくする"
        spec["top"] = top
    # 縮小時のジャギー防止に、先に縮小率ぶんぼかす
    s = max(0.01, 0.4 / k)
    rgb = cv2.warpAffine(cv2.GaussianBlur(col.astype(np.float32), (0, 0), s), M, (CELL, CELL), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)
    a = cv2.warpAffine(cv2.GaussianBlur(mask.astype(np.float32), (0, 0), s), M, (CELL, CELL), flags=cv2.INTER_LINEAR)
    return np.dstack([np.clip(rgb, 0, 255), np.clip(a, 0, 255)]).astype(np.uint8)


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        tool = tmp / "mask"
        subprocess.run(["swiftc", str(HERE / "foreground_mask.swift"), "-o", str(tool)], check=True)
        for name, spec in SPRITES.items():
            img, mask = cut(spec["crop"], spec["repair"], tool, tmp, spec.get("trim", 7))
            print("[sprites]", name)
            if spec.get("paint"):
                bare = blush(erase_face(img, dict(spec, cheeks=[])), spec["cheeks"]).astype(np.uint8)
                open_eyes = paint_eyes(bare, spec)
                normal = draw(open_eyes, dict(spec, eyes=[]), "smile")
            else:
                bare = erase_face(img, spec)
                open_eyes = erase_face(img, dict(spec, eyes=[]))  # びっくり: 目はそのまま、口だけ「お」の形にする
                normal = img
            faces = [normal, draw(bare, spec, "blink"), draw(open_eyes, dict(spec, eyes=[]), "surprised"), draw(bare, spec, "squint")]
            c = [to_cell(f, mask, spec) for f in faces]
            if "top" in spec:
                print(f"  絵の上端 = {spec['top']:.2f}（直径比。SweetSprites の top には同じティアの最大値を書く）")
            atlas = np.vstack([np.hstack(c[:2]), np.hstack(c[2:])])
            cv2.imwrite(str(OUT / f"{name}.png"), atlas)
