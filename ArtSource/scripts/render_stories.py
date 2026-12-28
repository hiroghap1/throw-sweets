"""お話（絵本）の場面を 3D で組んで描き出す。
実行: /Applications/Blender.app/Contents/MacOS/Blender -b -P ArtSource/scripts/render_stories.py -- <出力先> [場面,場面] [大きさ%]
そのあと generate_story_pictures.py で、ゲームに入れる大きさにする。
絵は幅 548 × 高さ 462 の座標。猫は y = 405 あたり（奥行き 3.4m）に立つので、そこは空けておく。
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from shop_kit import *  # noqa: E402,F403

FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../PoittoSweets/Assets/UI/Fonts/MPLUSRounded1c-ExtraBold.ttf")
CROP = 462.
GOLD = ("F2C76A", .28, .3)


def flower(loc, s, color, center="FFE27A", stem=None):
    x, y, z = loc
    m = mat(color, .7, sheen=.4)
    for j in range(5):
        a = j / 5 * math.tau
        ball((x + math.cos(a) * s * .62, y, z + math.sin(a) * s * .62), s * .55, m, (1, .45, 1), detail=2)
    ball((x, y - s * .22, z), s * .38, mat(center, .5), (1, .5, 1), detail=2)
    if stem:
        tube([(x, y + .01, z), (x, y + .01, z - stem)], s * .12, mat("7DBB6C", .6), smooth=False)


def tree(base, h, r, colors, seed, glow=0.):
    base = Vector(base)
    tube([base, base + Vector((.04 * h, 0, .4 * h)), base + Vector((-.02 * h, 0, .8 * h))], .06 * h, mat("9A6A4C", .8))
    for i, (dx, dy, dz, k) in enumerate(((0, 0, 1, 1), (-.7, .1, .78, .75), (.72, .1, .8, .76), (-.3, -.3, 1.3, .72), (.4, -.2, 1.26, .7))):
        puff(base + Vector((dx * r, dy * r, dz * h)), r * .62 * k, mat(colors[i % len(colors)], .95, sheen=.5, glow=glow, bump=.8, scale=12), 8, .85, seed + i)


def lamp_post(x, d, h, power):
    p = P(x, 0, d)
    iron = mat("4A4470", .4, .3)
    cylinder((p.x, d, 0), .11, .16, iron, .03)
    tube([(p.x, d, 0), (p.x, d, h)], .035, iron, smooth=False)
    cylinder((p.x, d, h), .10, .05, iron, .02)
    ball((p.x, d, h + .19), .16, mat("FFE3A4", .3, glow=9), (1, 1, 1.1))
    lathe([(.20, 0), (.12, .10), (0, .17)], iron, (p.x, d, h + .33))
    point((p.x, d - .3, h + .1), "FFCE86", power, .12)


# ---- 雨の夜の、お店のまえ ------------------------------------------------------

def street():
    world("1C2358", "4A509A", .75)
    g = random.Random(2)
    stone = ("8E90CC", "9C98D4", "8486C6", "A8A2DC")
    for j in range(24):                                                          # ぬれた石だたみ
        y = 1.6 + j * .27
        for i in range(24):
            x = (i - 12 + (j % 2) * .5) * .40
            box((x, y, -.04 + g.uniform(-.008, .008)), (.375, .245, .08), mat(g.choice(stone), .34, .25), .035)
    box((0, 5, -.075), (12, 9, .05), mat("6A6CAE", .5), 0)
    puddle = mat("7C86CC", .05, 1.)
    for x, y, r in ((130, 372, .50), (428, 436, .42), (330, 318, .55)):
        d = EYE * W / (SPAN * (y - HORIZON))
        q = P(x, y, d)
        ball((q.x, d, -.002), r, puddle, (1.3, .6, .012), detail=4)

    d = 7.6
    x0, x1 = P(92, 0, d).x, P(452, 0, d).x
    cx, w = (x0 + x1) / 2, x1 - x0
    wall, trim, wood = mat("F9D3CF", .7), mat("FFF6EC", .5, .1), mat("8E5D49", .5, .2)
    box((cx, d - .02, .22), (w + .06, .12, .44), mat("C98C86", .6), .02)
    box((cx, d - .35, .03), (w + .5, .9, .10), mat("8E8CC2", .25, .3), .03)       # 店の前の段
    # かざり窓
    wx0, wx1 = P(126, 0, d).x, P(302, 0, d).x
    mx, ww = (wx0 + wx1) / 2, wx1 - wx0
    for a, b, lo, hi in ((x0, wx0, 0, 3.4), (wx1, x1, 0, 3.4), (wx0, wx1, 0, .56), (wx0, wx1, 1.94, 3.4)):
        box(((a + b) / 2, d + .3, (lo + hi) / 2), (b - a, .6, hi - lo), wall, 0)
    box((mx, d + .55, 1.24), (ww, .02, 1.40), mat("FFD9A0", .9, glow=.85), 0)
    box((mx, d + .14, .60), (ww, .36, .05), mat("FFF1DC", .5), .01)
    box((mx, d + .26, 1.27), (ww - .02, .20, .03), mat("FFF1DC", .5), .01)
    point((mx - ww * .25, d + .05, 1.80), "FFD9A0", 7, .1)
    point((mx + ww * .25, d + .05, 1.80), "FFD9A0", 7, .1)
    for i in range(4):
        x = wx0 + ww * (i + .5) / 4
        if i % 2:
            z = stand((x, d + .10, .625), .17, .14, mat("FFFFFF", .2, .6))
            cake((x, d + .10, z), .40, CREAM, ("F48BA6", "8A5140")[i // 2], "E8323C", .5)
        else:
            z = stand((x, d + .10, .625), .19, .06, mat("FFFFFF", .2, .6))
            cake((x, d + .10, z), .52, CREAM, ("F48BA6", "F7A8BC")[i // 2], "E8323C", .55)
        for k in (-1, 1):
            cupcake((x + k * .14, d + .24, 1.287), .22, ("F7A8BC", "FFF3DC", "BFE3CE", "F7A8BC")[(i + k) % 4])
    for z in (.56, 1.94):
        box((mx, d - .04, z), (ww + .16, .12, .09), trim, .02)
    for i in range(4):
        box((wx0 + ww * i / 3, d - .04, 1.25), (.07 if i in (0, 3) else .045, .10, 1.42), trim, .015)
    for i in range(5):                                                           # 窓の下の花
        flower((wx0 + ww * (i + .5) / 5, d - .16, .50), .055, ("F48BA6", "FFFFFF", "FFD25A")[i % 3])
    box((mx, d - .12, .42), (ww, .14, .14), wood, .02)
    # とびら
    q = P(376, 0, d).x
    box((q, d - .02, 1.02), (.98, .10, 2.06), trim, .02)
    box((q, d - .06, .98), (.82, .10, 1.94), mat("7FBFA8", .45, .3), .02)
    cylinder((q, d - .10, 1.38), .27, .04, trim, .012, (math.pi / 2, 0, 0))
    cylinder((q, d - .13, 1.38), .22, .03, mat("FFD591", .6, glow=2.4), .01, (math.pi / 2, 0, 0))
    box((q, d - .115, .54), (.56, .02, .60), mat("6CAD96", .45, .3), .02)
    ball((q + .31, d - .16, .98), .045, mat(*GOLD, metal=.8))
    box((q, d - .14, 1.02 - .06), (.30, .02, .13), mat("FFF6EC", .5), .02)
    # 日よけ
    n, a0, a1 = 16, x0 + .06, x1 - .06
    for i in range(n):
        x = a0 + (a1 - a0) * (i + .5) / n
        m = mat("F58CA0" if i % 2 else "FFF6EC", .7, sheen=.2, glow=.05)
        o = box((x, d - .36, 2.26), ((a1 - a0) / n, .80, .035), m, .01, (math.radians(24), 0, 0))
        o = ball((x, d - .73, 2.06), (a1 - a0) / n / 2, m, (1, .12, 1.0))
    # かんばん
    box((cx, d - .06, 2.72), (2.1, .10, .36), mat("8E5D49", .5, .2), .06)
    text("Patisserie", (cx, d - .12, 2.70), .28, mat("FFF1D0", .5, glow=1.2), .006, FONT)
    # はちうえ
    for x, r, s in ((P(326, 0, d).x, .15, 3), (P(432, 0, d).x, .17, 5)):
        pot((x, d - .45, .08), r, .26, mat("E89C86", .6))
        puff((x, d - .45, .50), r * 1.5, mat("5FA57C", .9, bump=.6, scale=12), 8, .9, s)
        for i in range(7):
            a = i / 7 * math.tau
            flower((x + math.cos(a) * r * 1.1, d - .45 - r * 1.35, .52 + math.sin(a) * r * .9), .035, ("F9B4C6", "FFFFFF")[i % 2])
    # となりの家と、木
    for x, dd, ww2, c, lit in ((10, 8.6, 2.0, "5A5C9C", (0, 1)), (528, 8.4, 1.9, "66609E", (1,))):
        h = P(x, 0, dd).x
        box((h, dd + .3, 1.8), (ww2, .6, 3.6), mat(c, .8), .03)
        for i in range(2):
            on = i in lit
            box((h + (i - .5) * .8, dd - .02, 1.75), (.44, .05, .62), mat("FFCF8A" if on else "3D4180", .6, glow=1.6 if on else 0), .02)
            box((h + (i - .5) * .8, dd - .05, 1.75), (.03, .03, .62), mat("7E7DB8", .6), 0)
            box((h + (i - .5) * .8, dd - .05, 1.42), (.56, .10, .05), mat("7E7DB8", .6), .01)
    p = P(40, 0, 6.6)
    tree((p.x, 6.6, 0), 1.30, .62, ("5C9AA0", "6CA9A8", "528E98"), 4)
    lamp_post(496, 5.0, 1.72, 60)
    # 光
    area((mx, d - .5, 1.5), (mx, 3.0, 0), 1.6, "FFC27A", 70)
    area((q, d - .5, 1.4), (q, 4.0, 0), .5, "FFC27A", 16)
    area((-2.5, .5, 4.0), (0, 5, .6), 3.0, "9CA8FF", 230)
    area((2.0, 1.5, 3.2), (.4, 7.4, 1.6), 1.6, "FFD9C4", 60)
    return dict(exposure=.16, focus=6.8, fstop=2.8)


# ---- お店の台所 ----------------------------------------------------------------

def kitchen(t, heart_day=False):
    """heart_day = バレンタイン: 窓を広くあけて（子猫がのぞく）、ハートの飾りと、チョコ作りの道具を置く"""
    world(*(("8CCBF2", "FFF6E6", .9), ("B79CDC", "FFC79C", .8), ("141A48", "4A4C92", .5))[t])
    d = 5.6
    zt = 2.8
    # 床と壁
    for j in range(14):
        for i in range(18):
            box(((i - 8.5) * .42, 1.5 + j * .42 - .5, -.03), (.412, .412, .06), mat("FBEFDD" if (i + j) % 2 else "A9DCC6", .25, .4), .012)
    box((0, 4.5, -.05), (9, 8, .04), mat("E9DCCB", .7), 0)
    hole = (P(172 if heart_day else 196, 0, d).x, P(376 if heart_day else 352, 0, d).x, 1.30, 2.36)                          # 窓
    wall = mat("FFE6DF", .75)
    box(((-5 + hole[0]) / 2, d + .05, 1.6), (hole[0] + 5, .1, 3.4), wall, 0)
    box(((5 + hole[1]) / 2, d + .05, 1.6), (5 - hole[1], .1, 3.4), wall, 0)
    box(((hole[0] + hole[1]) / 2, d + .05, hole[2] / 2), (hole[1] - hole[0], .1, hole[2]), wall, 0)
    box(((hole[0] + hole[1]) / 2, d + .05, (hole[3] + 3.4) / 2), (hole[1] - hole[0], .1, 3.4 - hole[3]), wall, 0)
    for j in range(3):                                                           # 白いタイル
        for i in range(34):
            x = -4 + (i + (j % 2) * .5) * .24
            z = .98 + j * .115
            box((x, d - .005, z), (.232, .03, .107), mat(("FFFDF8", "FFF7EF")[(i + j) % 2], .15, .7), .012)
    # 窓の外
    if t == 0:
        for x, y, r in ((214, 60, 1.6), (300, 40, 1.9), (346, 76, 1.4)):
            puff(P(x, y, 40), r, mat("FFFFFF", .9, glow=.35), 8, .55, x, spread=1.5)
        for x, r, c in ((206, 5, "9AD48A"), (276, 6, "86C878"), (340, 5.4, "A6DC92")):
            q = P(x, 118, 34)
            ball((q.x, 34, q.z - r * .55), r, mat(c, .95), (1.2, 1, .7))
    elif t == 1:
        ball(P(300, 92, 60), 2.7, mat("FFE0A0", glow=4), detail=4)
        for x, r, c in ((206, 5, "B98A9C"), (276, 6, "A87A98"), (340, 5.4, "C498A0")):
            q = P(x, 124, 34)
            ball((q.x, 34, q.z - r * .55), r, mat(c, .95), (1.2, 1, .7))
    else:
        stars(46, 120, 190, 356, 10, 130, 9)
        ball(P(308, 54, 110), 4.2, mat("FFF0BE", glow=5), detail=4)
    white = mat("FFFDF8", .35, .3)
    mx = (hole[0] + hole[1]) / 2
    for z in (hole[2], hole[3]):
        box((mx, d - .02, z), (hole[1] - hole[0] + .16, .16, .07), white, .015)
    for x in (hole[0], hole[1]) if heart_day else (hole[0], mx, hole[1]):
        box((x, d - .02, (hole[2] + hole[3]) / 2), (.045 if x == mx else .07, .12, hole[3] - hole[2]), white, .012)
    if not heart_day:
        box((mx, d - .02, 1.86), (hole[1] - hole[0], .10, .035), white, .01)
    pink = mat("F9AFBE", .85, sheen=.4)
    curtain(hole[0] - .10, hole[0] + .42, hole[2] + .04, hole[3] + .10, d - .12, pink, 4, .03, (1.62, -1))
    curtain(hole[1] - .42, hole[1] + .10, hole[2] + .04, hole[3] + .10, d - .12, pink, 4, .03, (1.62, 1))
    curtain(hole[0] - .12, hole[1] + .12, hole[3] - .16, hole[3] + .12, d - .15, pink, 12, .025)
    if not heart_day:
        pot((mx + .36, d - .10, hole[2] + .035), .06, .10, mat("FFFFFF", .3, .4))
        puff((mx + .36, d - .10, hole[2] + .20), .085, mat("7CC07E", .9), 7, .9, 3)

    # 台（ミント色の戸だな）
    top = .90
    y = d - .32
    def cabinet(a, b, n):
        x0, x1 = P(a, 0, y - .3).x, P(b, 0, y - .3).x
        box(((x0 + x1) / 2, y, .44), (x1 - x0, .56, .84), mat("9AD6C0", .45, .2), .015)
        for i in range(n):
            x = x0 + (x1 - x0) * (i + .5) / n
            pw = (x1 - x0) / n
            box((x, y - .29, .40), (pw * .86, .03, .62), mat("B4E4D2", .45, .2), .015)
            box((x, y - .30, .40), (pw * .68, .03, .46), mat("9AD6C0", .45, .2), .012)
            box((x, y - .29, .78), (pw * .86, .03, .10), mat("B4E4D2", .45, .2), .012)
            ball((x, y - .325, .78), .020, mat(*GOLD, metal=.8))
        box(((x0 + x1) / 2, y - .02, top - .02), (x1 - x0 + .03, .64, .055), mat("EAC596", .35, .3), .016)
    cabinet(-60, 318, 5)
    cabinet(432, 620, 2)
    # オーブン
    x0, x1 = P(322, 0, y - .3).x, P(428, 0, y - .3).x
    ox, ow = (x0 + x1) / 2, x1 - x0
    box((ox, y - .01, .47), (ow, .60, .94), mat("F79CAE", .3, .6), .05)
    box((ox, y - .32, .42), (ow * .82, .03, .48), mat("FFF6EC", .3, .4), .04)
    box((ox, y - .335, .42), (ow * .66, .03, .34), mat("FFB45A", .3, .5, glow=(1.2, 1.8, .25)[t]), .03)
    tube([(ox - ow * .32, y - .37, .72), (ox + ow * .32, y - .37, .72)], .016, mat("FFF6EC", .2, .6), smooth=False)
    for i in range(4):
        cylinder((ox + (i - 1.5) * ow * .19, y - .31, .835), .032, .035, mat("FFF6EC", .3, .5), .008, (math.pi / 2, 0, 0))
    for k in (-1, 1):
        cylinder((ox + k * ow * .22, y, .94), .10, .02, mat("5B4A56", .5), .008)
    lathe([(0, 0), (.11, 0), (.125, .03), (.125, .15), (.115, .155), (0, .15)], mat("FFF6EC", .25, .6), (ox + ow * .22, y, .96))  # なべ
    ball((ox + ow * .22, y, 1.135), .022, mat("F79CAE", .3, .5))
    lathe([(.125, .15), (.06, .185), (0, .19)], mat("FFF6EC", .25, .6), (ox + ow * .22, y, .96))
    for k in (-1, 1):
        ball((ox + ow * .22 + k * .14, y, 1.06), .024, mat("F79CAE", .3, .5))
    # 台の上: ボウル、こむぎこ、たまご、めんぼう
    p = P(142, 0, y - .1)
    lathe([(0, 0), (.09, 0), (.19, .10), (.23, .20), (.215, .20), (.17, .10), (0, .03)], mat("FFC4CF", .25, .6), (p.x, y - .1, top + .008))
    if heart_day:                                                                # とかしたチョコ
        ball((p.x, y - .1, top + .195), .205, mat("6E3B26", .12, 1.), (1, 1, .42))
    else:
        swirl((p.x, y - .1, top + .14), .17, mat(CREAM, .4, .2))
    tube([(p.x + .05, y - .12, top + .20), (p.x + .26, y - .16, top + .46)], .014, mat("D9A066", .5), smooth=False)
    p = P(66, 0, y)
    lathe([(0, 0), (.14, .0), (.16, .10), (.145, .26), (.10, .30), (.13, .36), (.11, .36), (0, .33)], mat("FFF3E0", .9, bump=.3, scale=8), (p.x, y, top + .008), ripple=.05, waves=9)
    ball((p.x, y - .145, top + .16), .05, mat("F48BA6", .6), (1, .2, 1))
    p = P(212, 0, y - .12)
    for i, (dx, dy) in () if heart_day else enumerate(((-.08, 0), (.03, .03), (.0, -.07))):
        ball((p.x + dx, y - .12 + dy, top + .055), .046, mat(("FFF4E4", "F6D3B4")[i % 2], .4, .2), (1, 1, 1.25))
    if not heart_day:
        p = P(266, 0, y - .14)
        cylinder((p.x - .16, y - .14, top + .05), .042, .32, mat("E2B27C", .5), .012, (0, math.pi / 2, 0))
        for k in (-1, 1):
            ball((p.x + k * .20, y - .14, top + .05), .028, mat("C98F5C", .5), (1.5, 1, 1))
    p = P(472, 0, y - .1)
    z = stand((p.x, y - .1, top + .008), .20, .16, mat("FFFFFF", .2, .6))
    cake((p.x, y - .1, z), .34, CREAM, "F48BA6", "E8323C", .5)
    p = P(530, 0, y - .05)
    for i, c in enumerate(("F7A8BC", "BFE3CE", "FFE0A0")):
        macaron((p.x, y - .05, top + .01 + i * .085), .19, c)
    # たなと、びん
    for x, zz in ((92, 1.62), (92, 2.12), (462, 1.70), (462, 2.18)):
        q = P(x, 0, d - .15)
        box((q.x, d - .14, zz), (1.16, .24, .045), mat("EAC596", .4, .3), .012)
        for i in range(5):
            v = q.x - .44 + i * .22
            kind = (i * 3 + int(zz * 10) + x) % 4
            if kind == 0:
                cupcake((v, d - .15, zz + .022), .18, ("F7A8BC", "BFE3CE", "FFE0A0")[i % 3])
            elif kind == 1:
                cylinder((v, d - .15, zz + .022), .065, .17, mat(("FFC4CF", "FFE0A0", "BFE3CE")[i % 3], .2, .6), .02)
                cylinder((v, d - .15, zz + .19), .060, .035, mat("EAC596", .5), .01)
            elif kind == 2:
                cylinder((v, d - .15, zz + .022), .07, .12, mat("FFFDF8", .25, .6), .02)
                ball((v, d - .222, zz + .085), .028, mat("F48BA6", .5), (1, .2, 1))
            else:
                cylinder((v, d - .15, zz + .022), .055, .22, mat(("9AD6C0", "F9AFBE")[i % 2], .2, .6), .02)
    # つるした道具
    q0, q1 = P(382, 0, d - .1).x - .32, P(382, 0, d - .1).x + .28
    tube([(q0, d - .1, 1.62), (q1, d - .1, 1.62)], .011, mat(*GOLD, metal=.7), smooth=False)
    steel = mat("E9E4EA", .25, .4, metal=.5)
    for i in range(3):
        v = q0 + .10 + i * .20
        tube([(v, d - .12, 1.61), (v, d - .12, 1.40)], .010, steel, smooth=False)
        if i == 0:
            ball((v, d - .12, 1.36), .05, steel, (1, .7, 1))
        elif i == 1:
            for k in range(4):
                a = k * math.pi / 4
                tube([(v, d - .12, 1.40), (v + math.cos(a) * .045, d - .12 + math.sin(a) * .045, 1.33), (v, d - .12, 1.25)], .004, steel)
        else:
            box((v, d - .12, 1.35), (.07, .014, .11), mat("F79CAE", .4, .3), .012)
    if heart_day:                                                                # ハートの飾りと、型から出したチョコ
        shops = __import__("render_shops")
        cord = mat("FFF3E4", .6)
        for x0, x1, zz in ((-30, 176, 2.455), (372, 580, 2.455)):
            a, b = P(x0, 0, d - .22), P(x1, 0, d - .22)
            pt = lambda q: Vector((a.x + (b.x - a.x) * q, d - .22, zz - .085 * 4 * q * (1 - q)))
            tube([pt(i / 16) for i in range(17)], .007, cord)
            for i in range(7):
                q = pt((i + .5) / 7)
                shops.heart((q.x, q.y - .02, q.z - .085), .082, mat(("F2718B", "FFF3E4", "9A5C3C")[i % 3], .4, .5), .03, .025)
        for i in range(5):
            q = P(214 + i * 18, 0, y - .16)
            shops.heart((q.x, y - .16, top + .058), .062, mat(("6E3B26", "F48BA0", "9A5C3C")[i % 3], .16, 1.), .03, .025)
    # つりさげランプ
    for x in (150, 424):
        q = P(x, 52, 4.6)
        tube([q, q + Vector((0, 0, 2))], .008, mat("C98F5C", .5), smooth=False)
        lathe([(.17, 0), (.15, .05), (.07, .14), (.03, .18), (0, .18)], mat("F79CAE", .3, .5), q)
        ball(q - Vector((0, 0, .01)), .07, mat("FFE3A4", glow=(1.2, 4, 1.4)[t]))
        if t:
            point(q - Vector((0, .1, .12)), "FFC98A", (0, 14, 4)[t], .08)

    if t == 0:
        sun((-.45, -.75, -.62), "FFF0D2", 2.6, 5)
        area((1.4, .8, 2.8), (.2, 5.2, .9), 2.4, "FFEDE4", 78)
        area((-2.0, 1.0, 2.6), (-.4, 5.2, 1.0), 2.0, "FFF6EA", 52)
    elif t == 1:
        sun((-.25, -.85, -.40), "FFB07C", 2.8, 5)
        area((1.4, .8, 2.8), (.2, 5.2, .9), 2.4, "FFCBB0", 62)
        area((-2.0, 1.0, 2.6), (-.4, 5.2, 1.0), 2.0, "FFD9CC", 36)
    else:
        sun((-.30, -.80, -.52), "9DB2FF", 1.6, 4)
        area((1.4, .8, 2.8), (.2, 5.2, .9), 2.4, "8F9CFF", 34)
        area((-2.0, 1.0, 2.6), (-.4, 5.2, 1.0), 2.0, "A79CFF", 24)
        point((ox, y - .9, .5), "FFB066", 5, .1)
    return dict(exposure=(-.18, -.02, .25)[t], focus=5.0, fstop=3.2)


# ---- おかの上 ------------------------------------------------------------------

CLOUD, RAINBOW, DUSK, STARRY = range(4)


def hill(t):
    world(*(("4FA8EE", "E2F5FF", .95), ("7CC0F0", "FFF4EA", .95), ("8A78CC", "FFB692", .85), ("1A2260", "5E66B8", .95))[t])
    greens = (("A8DE74", "92D06A", "C0EA88"), ("A0DC7C", "8ACE74", "B8E890"), ("BCCB5E", "A8B854", "D4DA78"), ("6FA8AC", "5F98A4", "8CC4C0"))[t]
    # 手前のおか
    ball((0, 3.6, -9.0), 9.0, mat(greens[0], .95, mix=greens[1], scale=1.6, sheen=.4), (2.2, 1.0, 1.0), detail=6)
    top = lambda x, y: -9.0 + 9.0 * math.sqrt(max(0, 1 - (x / 19.8) ** 2 - ((y - 3.6) / 9.0) ** 2))
    g = random.Random(11)
    for i in range(420):                                                         # 草
        y = g.uniform(1.9, 8.2)
        x = g.uniform(-.42, .42) * SPAN * y * 1.25
        b = Vector((x, y, top(x, y) - .01))
        s = g.uniform(.05, .11) * (1 if y > 2.8 else .8)
        for k in (-1, 0, 1):
            leaf(b, b + Vector((k * s * .55, g.uniform(-.02, .02), s * (1.1 if k == 0 else .8))), s * .14, mat(greens[2 if (i + k) % 3 else 1], .8), .12)
    petals = (("FFFFFF", "FFB6C8", "FFD966"), ("FFFFFF", "FFC2D2", "C6B2F2"), ("FFE2CC", "FF9E9A", "FFD27A"), ("C8D2FF", "B7A6F2", "E4DCFF"))[t]
    for i in range(74):
        y = g.uniform(2.05, 7.6)
        x = g.uniform(-.44, .44) * SPAN * y
        sx, sy = x / (SPAN * y) * W + W / 2, 140 + (EYE - top(x, y)) / (SPAN * y) * W
        if 110 < sx < 438 and 330 < sy < 432:                                    # 猫の足もとは空けておく
            continue
        flower((x, y, top(x, y) + .10), .030, petals[i % 3], stem=.11)
    # 遠くのおか
    far = (("B6E59C", "9ED892", "A6DDB8"), ("A8DFA0", "94D098", "A4D9C0"), ("C99A84", "B4869A", "D8AC8C"), ("6494B0", "5884A8", "72A2B8"))[t]
    for i, (x, d, r, k) in enumerate(((70, 46, 13, 1.7), (430, 52, 15, 1.7), (250, 66, 15, 2.2), (530, 38, 9, 1.4), (-10, 36, 8, 1.4))):
        q = P(x, 0, d)
        ball((q.x, d, -8.4), r * .72, mat(far[i % 3], .95), (k, 1, .75), detail=5)
    for x, d, h in ((40, 32, 1.3), (62, 33, 1.0), (512, 32, 1.4), (120, 42, 1.4), (486, 34, 1.0)):
        q = P(x, 158, d)
        tree((q.x, d, q.z - 1.4), h * 1.5, h, ((("7CC87C", "93D68A"), ("7CC884", "93D696"), ("B98A62", "CFA06C"), ("5488A4", "6298B0"))[t]), int(x))
    # 遠くの小さなお店
    q = P(160, 160, 34)
    lit = (0, 0, 3, 7)[t]
    box(q + Vector((0, 0, .3)), (2.6, 1.8, 2.2), mat(("FFF3E6", "FFF3E6", "FFDCC4", "A9A8DA")[t], .7), .06)
    polygon([(-1.7, 0), (1.7, 0), (0, 1.5)], mat(("F58CA0", "F58CA0", "DE7488", "8566B4")[t], .6), 2.2, q + Vector((0, 1.1, 1.35)), bevel=.06)
    for k in (-1, 1):
        box(q + Vector((k * .65, -.92, .55)), (.55, .06, .62), mat("FFDF9A" if t > 1 else "9AD6E6", .4, glow=lit), .04)
    box(q + Vector((0, -.92, -.2)), (.5, .06, 1.1), mat("9A6240", .6), .03)

    cloud = mat(("FFFFFF", "FFFFFF", "FFD2C2", "6E78C4")[t], .95, glow=(.36, .30, .24, .05)[t])
    if t == CLOUD:                                                               # ケーキのかたちの雲
        c = P(274, 150, 70)
        rose = mat("FFC2D2", .95, glow=.36)
        for tier, (z, r, h) in enumerate(((1.6, 7.4, 3.5), (5.1, 5.1, 3.1), (8.2, 3.0, 2.7))):
            q = c + Vector((0, 0, z))
            lathe([(0, 0), (r * .90, 0), (r * .97, h * .12), (r, h * .4), (r * .97, h * .86), (r * .88, h), (0, h)], cloud, q)
            n = 20 - tier * 5
            lathe([(0, h * .62), (r * 1.03, h * .62), (r * 1.05, h * .84), (r * .96, h * 1.04), (0, h * 1.06)], rose, q)
            for i in range(n):                                                   # たれたクリームと、すそのもこもこ
                a = (i + .5) / n * math.tau
                e = Vector((math.cos(a), math.sin(a), 0))
                ball(q + e * r * .985 + Vector((0, 0, h * (.60 - (i * 37 % 10) * .018))), r * .135 + .10, rose, (1, 1, 1.5))
                ball(q + e * r * 1.02 + Vector((0, 0, h * .06)), r * .13 + .22, cloud, (1.1, 1, .9))
        lathe([(0, 0), (.9, .1), (1.3, .8), (1.1, 1.7), (.55, 2.5), (0, 2.8)], mat("FF90A8", .8, glow=.35), c + Vector((0, 0, 10.9)))
        puff(c + Vector((0, 0, .4)), 8.8, cloud, 13, .28, 5, spread=1.25)
        rest = ((70, 72, 70, 4.0), (480, 60, 74, 4.4), (120, 24, 80, 3.2), (430, 112, 80, 3.2))
    elif t == RAINBOW:
        q = P(274, 196, 80)
        for i, c in enumerate(("FF97A6", "FFC188", "FFEC96", "A4E4B2", "98C8F6", "C4A4F2")):
            r = 26.5 - i * 1.5
            tube([(q.x + math.cos(a) * r, 80, q.z + math.sin(a) * r) for a in (math.pi * k / 48 for k in range(49))], .78, mat(c, .9, glow=.62, alpha=.78))
        for k in (-1, 1):
            puff(P(274 + k * 212, 128, 72), 4.6, cloud, 10, .6, 8 + k, spread=1.4)
        rest = ((190, 44, 78, 2.6), (372, 84, 78, 2.4))
    elif t == DUSK:
        ball(P(372, 112, 170), 11, mat("FFE3A6", glow=5), detail=4)
        rest = ((90, 60, 70, 4.4), (232, 36, 76, 4.2), (330, 82, 70, 3.4), (478, 46, 74, 4.2))
    else:
        stars(110, 190, 0, 548, 0, 140, 6)
        for x, y, r in ((96, 40, 1.5), (208, 24, 1.1), (330, 60, 1.2), (160, 84, .9), (300, 16, .9)):
            q = P(x, y, 140)
            polygon(star_shape(r * 1.5), mat("FFF0BE", glow=5), .3, q, bevel=.12)
        ball(P(440, 54, 140), 7.0, mat("FFF0BE", glow=4), detail=4)
        rest = ((60, 116, 90, 4.2), (270, 126, 90, 4.6), (480, 118, 90, 4.4))
    for x, y, d, r in rest:
        puff(P(x, y, d), r, cloud, 9, .5, seed=int(x), spread=1.6)
    for o in bpy.context.scene.objects:                                          # 遠くの物と雲の影が、おかに浮いて見えないように
        if o.type in ("MESH", "CURVE") and o.location.y > 9:
            o.visible_shadow = False
    # 右手前の木
    p = P(548, 0, 4.6)
    tree((p.x + .1, 4.6, top(p.x, 4.6) - .1), 1.75, .92, ((("6EC072", "86D07E", "9ADB8A"), ("6EC07A", "86D08C", "9ADB9A"), ("B88654", "CE9C62", "DCAE70"), ("5488A8", "6096B2", "70A6BC"))[t]), 21)

    for o in bpy.context.scene.objects:
        if o.type in ("MESH", "CURVE") and o.location.y > 4 and o.location.z > .6:
            o.visible_shadow = False
    sun(((.35, .55, -.76), (.35, .6, -.72), (-.55, -.65, -.40), (-.3, .5, -.8))[t], ("FFF6DC", "FFF6E6", "FFB07E", "A9B6FF")[t], (3.2, 2.8, 2.6, 1.7)[t], 5)
    area((-1.6, .4, 3.2), (0, 4, .2), 2.6, ("FFF6E6", "FFF6EE", "FFD6BE", "C4C8FF")[t], (26, 26, 36, 60)[t])
    return dict(exposure=(-.22, -.18, -.04, .22)[t], focus=4.4, fstop=2.8)


# ---- パーティーの部屋 -----------------------------------------------------------

def party():
    world("FFD9DE", "FFF1E4", .8)
    d = 5.8
    for j in range(14):
        for i in range(18):
            box(((i - 8.5) * .42, 1.0 + j * .42, -.03), (.412, .412, .06), mat("FFF3E4" if (i + j) % 2 else "F9BFC8", .25, .4), .012)
    for i in range(44):
        box((-4.4 + i * .2, d + .05, 1.6), (.2, .1, 3.4), mat("FFDDE0" if i % 2 else "FFEFE8", .8), 0)
    box((0, d - .02, .42), (9, .06, .84), mat("FFF9F2", .5, .2), .01)
    for i in range(16):
        box((-4.2 + i * .56, d - .05, .42), (.46, .04, .62), mat("FFF1E8", .5, .2), .02)
    box((0, d - .05, .87), (9, .10, .07), mat("FFFDF8", .4, .3), .02)

    # 大きなテーブル
    y, top = 4.7, .76
    x0, x1 = P(62, 0, y).x, P(486, 0, y).x
    box(((x0 + x1) / 2, y, top - .03), (x1 - x0, .92, .06), mat("FFFFFF", .7), .025)
    curtain(x0 + .01, x1 - .01, .12, top - .03, y - .46, mat("FFFDFA", .85, sheen=.3), 20, .022)
    n = 22
    for i in range(n):                                                           # 布のふちのかざり
        x = x0 + (x1 - x0) * (i + .5) / n
        ball((x, y - .475, top - .10), (x1 - x0) / n * .56, mat("F9AFBE" if i % 2 else "FFD3DA", .8, sheen=.3), (1, .22, 1.1))
    # 3 だんの大きなケーキ
    c = Vector((0, y, stand((0, y, top), .74, .07, mat(*GOLD, metal=.7))))
    z = 0.
    for tier, (r, h, side, glaze) in enumerate(((.62, .34, CREAM, "F48BA6"), (.45, .30, "FFD9DF", "FFF6EA"), (.29, .27, CREAM, "F48BA6"))):
        cylinder(c + Vector((0, 0, z)), r, h, mat(side, .5), .05)
        gl = mat(glaze, .25, .6)
        cylinder(c + Vector((0, 0, z + h - .07)), r * 1.02, .085, gl, .035)
        m = 26 - tier * 6
        for i in range(m):
            a = i / m * math.tau
            ball(c + Vector((math.cos(a) * r * .995, math.sin(a) * r * .995, z + h - .085 - (i * 37 % 10) * .007)), r * .075 + .016, gl, (1, 1, 1.9), detail=2)
        k = 15 - tier * 3
        for i in range(k):                                                       # すそのクリームと、いちご
            a = i / k * math.tau
            v = c + Vector((math.cos(a) * (r + .035), math.sin(a) * (r + .035), z))
            swirl(v, .062, mat("FFFFFF", .4, .2))
        z += h
        nxt = (.45, .29, 0)[tier]
        ring = (r + nxt) / 2 if nxt else r * .62
        for i in range(12 - tier * 2):
            a = i / (12 - tier * 2) * math.tau
            v = c + Vector((math.cos(a) * ring, math.sin(a) * ring, z + .012))
            if i % 2:
                berry(v, .052)
            else:
                swirl(v, .055, mat("FFFFFF", .4, .2))
    for dx, dy in ((0, 0), (.09, .03), (-.09, .03), (.02, -.09)):
        berry(c + Vector((dx, dy, z + .01)), .085)
    # まわりのお菓子
    plate = mat("FFFFFF", .2, .6)
    for s in (-1, 1):
        zz = stand((s * 1.02, y, top), .21, .26, plate)
        for i in range(5):
            a = i / 5 * math.tau
            cupcake((s * 1.02 + math.cos(a) * .12, y + math.sin(a) * .12, zz), .17, ("F7A8BC", "BFE3CE", "FFE0A0", "FFF3DC", "D9C2F2")[i])
        zz = stand((s * 1.44, y - .08, top), .19, .12, plate)
        for i, (dx, dyy, dz) in enumerate(((-.09, 0, 0), (.09, 0, 0), (0, .09, 0), (0, -.02, .088), (0, -.02, .176))):
            macaron((s * 1.44 + dx, y - .08 + dyy, zz + dz), .19, ("BFE3CE", "F7A8BC", "FFE0A0", "D9C2F2", "F7A8BC")[i])
        glass_drink((s * .80, y - .30, top), .34, ("FF9EB4", "9AD8C0")[s > 0], "FFFFFF")
    # 旗と、あかり
    flags = ("F58CA0", "FFF6EC", "9AD6C0", "FFD98A", "C6B0F0")
    cord = mat("FFFFFF", .7)
    bunting(P(-20, 26, 5.4), P(274, 18, 5.4), .22, flags, cord, 9, .24)
    bunting(P(274, 18, 5.4), P(568, 26, 5.4), .22, flags, cord, 9, .24)
    a, b = P(-20, 92, 5.6), P(568, 92, 5.6)
    pts = [a.lerp(b, i / 40) - Vector((0, 0, .10 * abs(math.sin(i / 40 * math.pi * 4)))) for i in range(41)]
    tube(pts, .005, mat("E8C9A8", .6))
    for i in range(1, 40, 2):
        ball(pts[i] - Vector((0, .01, .03)), .030, mat(("FFE3A4", "FFD0D8")[i % 4 // 2], glow=5), detail=2)
    # ふうせん
    for s in (-1, 1):
        base = P(274 + s * 236, 0, 4.9)
        knot = Vector((base.x, 4.9, .60))
        for i, (dx, zz, r) in enumerate(((-.16, 1.62, .19), (.20, 1.74, .19), (.02, 2.06, .20), (-.26, 2.02, .17), (.32, 2.14, .17), (.02, 1.36, .17))):
            q = Vector((base.x + dx * 1.05, 4.9 + (i % 2) * .16, zz))
            ball(q, r, mat(("F58CA0", "FFD98A", "9AD6C0", "C6B0F0", "FFC4CF", "FFF6EC")[(i + (s > 0) * 2) % 6], .18, .7), (1, 1, 1.18), detail=4)
            ball(q - Vector((0, 0, r * 1.20)), r * .10, mat("FFFFFF", .5))
            tube([q - Vector((0, 0, r * 1.2)), q.lerp(knot, .5) + Vector((dx * .2, 0, 0)), knot], .004, cord)
    # プレゼントの箱
    for x, yy, s, c1, c2 in ((30, 3.9, .44, "F9AFBE", "FFFFFF"), (84, 4.15, .30, "9AD6C0", "FFF1C4"), (520, 3.9, .46, "C6B0F0", "FFE0A0"), (466, 4.15, .30, "FFD98A", "F58CA0")):
        q = P(x, 0, yy)
        box((q.x, yy, s * .42), (s, s, s * .84), mat(c1, .5, .2), .02)
        box((q.x, yy, s * .86), (s * 1.08, s * 1.08, s * .16), mat(c1, .5, .2), .02)
        for a, b in (((.18 * s, s * 1.10), None), ((s * 1.10, .18 * s), None)):
            box((q.x, yy, s * .475), (a[0], a[1], s * .955), mat(c2, .4, .4), .006)
        for k in (-1, 1):
            ball((q.x + k * s * .17, yy, s * 1.02), s * .16, mat(c2, .4, .4), (1.2, .7, .7), (0, k * .5, 0))
        ball((q.x, yy, s * 1.0), s * .08, mat(c2, .4, .4))
    area((-1.6, .8, 3.2), (0, 4.8, .9), 2.6, "FFF3E6", 105)
    area((1.8, 1.0, 2.8), (.4, 4.8, .9), 2.2, "FFE6EA", 72)
    area((0, 3.4, 3.4), (0, 4.8, .8), 1.2, "FFF0D8", 40)
    return dict(exposure=-.16, focus=4.6, fstop=3.2)


SCENES = {
    "Street": street,
    "Kitchen": lambda: kitchen(0), "KitchenEvening": lambda: kitchen(1), "KitchenNight": lambda: kitchen(2), "KitchenHeart": lambda: kitchen(1, True),
    "HillCloud": lambda: hill(CLOUD), "HillRainbow": lambda: hill(RAINBOW), "HillEvening": lambda: hill(DUSK), "HillNight": lambda: hill(STARRY),
    "Party": party,
}

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    names = args[1].split(",") if len(args) > 1 and args[1] else list(SCENES)
    percent = int(args[2]) if len(args) > 2 else 57                              # 57% で 1073 × 904
    for name in names:
        reset()
        opt = SCENES[name]()
        shoot(os.path.join(args[0], name + ".png"), percent, 192 if percent > 40 else 64, crop=CROP, **opt)
        print("[story]", name)
