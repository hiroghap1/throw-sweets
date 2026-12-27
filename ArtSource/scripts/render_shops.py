"""パティスリーの店内（テーブルとケーキの奥）を 3D で組んで描き出す。
実行: /Applications/Blender.app/Contents/MacOS/Blender -b -P ArtSource/scripts/render_shops.py -- <出力先> [店,店] [時間,時間] [大きさ%]
そのあと generate_shop_backdrops.py で、テーブルと奥のケーキを重ねて Backdrop にする。
"""
import math
import os
import random
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from shop_kit import *  # noqa: E402,F403

FONT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../PoittoSweets/Assets/UI/Fonts/")
DAY, EVENING, NIGHT = 0, 1, 2


def planks(y0, y1, z, colors, n=26, width=6.):
    """床板（奥へのびる）"""
    w = width / n
    for i in range(n):
        box(((i + .5) * w - width / 2, (y0 + y1) / 2, z - .02), (w - .006, y1 - y0, .04), mat(colors[i * 7 % len(colors)], .45, .15), .006)


# ---- うみべの カフェ ----------------------------------------------------------

def sea(t):
    white, blue, aqua, coral = "FBFDFF", "5DB4DE", "BFE6F2", "FF9C8A"
    lamp = (1.2, 7, 16)[t]
    world(*(("3E9FE8", "D8F2FC", .95), ("7F78C8", "FFB98C", .75), ("0E1848", "3A4C98", .55))[t])

    # 海と砂浜。海は水平線まで、手前は明るい水色
    water = mat(("58C4DE", "E79A8C", "24408C")[t], .12, .5, bump=.25, scale=2.2, mix=("8EE0EA", "F8BE9A", "35589F")[t])
    box((0, 108, -.9), (400, 180, .1), water, 0)
    box((0, 14, -.86), (60, 9, .1), mat(("FBE7C4", "F6C9A4", "7E88BE")[t], .9), 0)
    for i, y in enumerate((18.7, 19.6)):                                         # 波打ちぎわ
        tube([(x, y + math.sin(x * .9 + i) * .35, -.80) for x in range(-30, 31)], .10 - i * .03, mat("FFFFFF", .7, glow=(.3, .2, .1)[t]))
    # 雲
    cloud = mat(("FFFFFF", "FFD9C8", "7F8CCB")[t], .9, glow=(.35, .25, .08)[t])
    for x, y, d, r in ((120, 62, 60, 5), (228, 100, 70, 4.2), (330, 52, 60, 4.6), (415, 98, 75, 5.2), (500, 60, 60, 4.8), (40, 104, 75, 4)):
        puff(P(x, y, d), r, cloud, 9, .55, seed=int(x), spread=1.5)
    # 島と灯台
    green = mat(("7CC98A", "C79A7E", "3C5C8E")[t], .9)
    g = P(276, 142, 46)
    g.z = -.8
    ball(g, 3.0, green, (1.7, 1, .42))
    ball(g + Vector((3.4, 2, 0)), 2.2, green, (1.7, 1, .42))
    base = g + Vector((-.3, -1.0, 1.0))
    for i in range(5):
        cylinder(base + Vector((0, 0, i * .86)), .84 - i * .08, .88, mat("FF7F78" if i % 2 else white, .5, glow=(0, .05, .25)[t]), .02, top=.76 - i * .08)
    cylinder(base + Vector((0, 0, 4.3)), .66, .14, mat(white, .5), .04)
    cylinder(base + Vector((0, 0, 4.4)), .36, .62, mat("FFE9A8", .3, glow=(.6, 3, 14)[t]), .05)
    lathe([(.62, 0), (.4, .4), (0, .62)], mat("FF8C86", .5), base + Vector((0, 0, 5.02)), scale=.85)
    # ヨット
    for x, d, s, c in ((346, 34, 1.0, "FFFFFF"), (192, 44, 1.0, "FFD0C8")):
        b = P(x, 146, d)
        b.z = -.95
        lathe([(0, 0), (.6, .05), (1, .5), (.92, .5), (0, .4)], mat("FF9C8A", .4), b, scale=s, steps=32).scale = (1.5, .5, .8)
        polygon([(-.05, .5), (-.05, 3.4), (-1.5, .6)], mat(c, .8, glow=.2), .06, b, (0, 0, 0)).scale = (s,) * 3
        polygon([(.1, .5), (.1, 2.8), (1.2, .6)], mat("8ED2EE", .8, glow=.2), .06, b).scale = (s,) * 3

    if t == EVENING:
        ball(P(340, 146, 170), 11, mat("FFE2A8", glow=5), detail=4)
    if t == NIGHT:
        stars(90, 150)
        ball(P(236, 100, 140), 7, mat("FFF3CE", glow=6), detail=4)

    # 店: 床板、白い柱と窓わく（海は開けっぱなし）
    planks(1.7, 6.3, 0, ("F0DCC0", "EAD2B2", "F5E4CC"))
    w = mat(white, .45, .15)
    for x in (62, 214, 372):
        p = P(x, 0, 6.2)
        box((p.x, 6.2, 1.6), (.10, .12, 3.4), w, .015)
    for z in (2.02,):
        box((0, 6.2, z), (6, .10, .07), w, .012)
    box((0, 6.2, .96), (6, .20, .07), w, .015)
    box((0, 6.22, .48), (6, .06, .96), mat("E4F4FA", .6), .0)
    for i in range(44):                                                          # 腰かべの縦板
        box((-3 + i * .14, 6.18, .47), (.125, .04, .92), mat("D5EEF7", .55), .012)
    # 左の壁（棚とかんばん）
    a, b = P(-6, 0, 5.6).x, P(150, 0, 5.6).x
    box(((a + b) / 2, 5.6, 1.6), (b - a, .08, 3.4), mat("CDEAF4", .7), .01)
    for i in range(12):
        box((a + (b - a) * (i + .5) / 12, 5.55, 1.6), ((b - a) / 12 - .006, .03, 3.4), mat("D8F0F8", .6), .008)
    box((b, 5.58, 1.6), (.07, .14, 3.4), w, .015)

    # 奥の台
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat("9BD5EA", .5), .015)
    n = 6
    for i in range(n):
        x = c0 + (c1 - c0) * (i + .5) / n
        box((x, 4.94, .43), ((c1 - c0) / n * .84, .03, .70), mat("B4E2F2", .5), .012)
        box((x, 4.93, .43), ((c1 - c0) / n * .66, .03, .54), mat("9BD5EA", .5), .012)
        ball((x + (c1 - c0) / n * .24, 4.90, .52), .016, mat("F6D28A", .3, metal=.8))
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat("F3DDBB", .35, .3), .018)
    top = .913
    plate = mat("FFFFFF", .2, .6)
    p = P(186, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .22, plate)
    cake((p.x, 5.1, z), .32, "FFFFFF", "6CC4E8", "FFD25A", .42)
    p = P(338, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .17, plate)
    for dx, dy, c in ((-.10, 0, "8FD3EC"), (.10, 0, "FFB3A7"), (0, .08, "FFE08C"), (0, -.10, "FFFFFF")):
        macaron((p.x + dx, 5.1 + dy, z), .17, c)
    macaron((p.x, 5.1, z + .075), .17, "8FD3EC")
    p = P(362, 0, 5.05)
    glass_drink((p.x, 5.05, top), .34, "5CC6EE")
    p = P(214, 0, 5.05)
    glass_drink((p.x, 5.05, top), .30, "FFC247", "FF9C8A")

    # ショーケース
    colors = [("8FD3EC", "FFF3DC", "FF8C86"), ("FFFFFF", "BFE6F2", "FFD25A"), ("FFC2B5", "FFF3DC", "FFFFFF")]
    def fill(row, q, i):
        if row == 1:
            cupcake(q, .115, *colors[i % 3])
        elif i % 2:
            tart(q, .15, ("FFB03A", "FF7F6E")[i // 2 % 2])
        else:
            cake(q, .145, CREAM, ("7CCBEA", "FFB3A7")[i // 2 % 2], "FFD25A", .5)
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, "8FCDE6", "FFFFFF", "B4E2F2", fill, lamp * .8 + 1.2)
    for x, kind in ((60, 0), (88, 1), (112, 2), (140, 3)):
        p = P(x, 0, 4.42)
        if kind == 3:
            z = stand((p.x, 4.42, 1.198), .12, .10, plate)
            tart((p.x, 4.42, z), .22, "FFB03A")
        else:
            cupcake((p.x, 4.42, 1.2), .17, ("8FD3EC", "FFFFFF", "FFB3A7")[kind], "FFF3DC", ("FFD25A", "FF8C86", "FFFFFF")[kind])

    # 左の壁: 棚・浮き輪・かんばん
    board = P(166, 92, 5.4)
    for i, (x, y, h) in enumerate(((95, 118, 0), (95, 74, 0))):
        p = P(x, y, 5.42)
        box(p, (.62, .20, .035), mat("F3DDBB", .5), .01)
        for j, c in enumerate(("FFD98A", "8FD3EC", "FFB3A7", "BFE8D2")):
            q = p + Vector((-.22 + j * .145, 0, .018))
            cylinder(q, .05, .13, mat(c, .2, .5), .015)
            cylinder(q + Vector((0, 0, .13)), .044, .03, mat("F3DDBB", .6), .01)
    # かんばん（奥の窓の前につるす）
    p = P(146, 92, 5.0)
    s = polygon([(math.cos(i / 40 * math.tau) * .30, math.sin(i / 40 * math.tau) * .20) for i in range(40)], mat("FFFFFF", .5), .03, p)
    polygon([(math.cos(i / 40 * math.tau) * .275, math.sin(i / 40 * math.tau) * .175) for i in range(40)], mat("4BA7D6", .5), .035, p)
    text("Seaside", p + Vector((0, -.045, .055)), .13, mat("FFFFFF", .5, glow=.2), font=FONT + FONTFILE)
    text("Cafe", p + Vector((0, -.045, -.065)), .12, mat("FFE9A8", .5, glow=.2), font=FONT + FONTFILE)
    for x in (-.2, .2):
        tube([p + Vector((x, -.015, .14)), p + Vector((x, -.015, 1.2))], .008, mat("E8D3B0", .8), smooth=False)

    # 旗とあかり
    bunting(P(178, 50, 4.8), P(352, 56, 5.0), .16, ("FFFFFF", "6FBFE4", "FF9C8A", "FFE08C"), mat("FFFFFF", .8), 9, .17)
    bunting(P(352, 56, 5.0), P(520, 40, 4.6), .16, ("FF9C8A", "FFFFFF", "6FBFE4", "FFE08C"), mat("FFFFFF", .8), 9, .17)
    for x, y, d in ((322, 112, 4.8), (430, 96, 4.4)):
        p = P(x, y, d)
        tube([p, p + Vector((0, 0, 2))], .008, mat("E8D3B0", .8), smooth=False)
        ball(p, .095, mat("FFE2A6", .3, glow=lamp), detail=4)
        lathe([(.03, .12), (.10, .09), (.155, 0), (.15, -.03), (.145, 0), (.095, .08)], mat("F1D9AE", .7, bump=.3, scale=60), p + Vector((0, 0, .02)))
        point(p - Vector((0, .2, .12)), "FFD79A", (1, 9, 16)[t])

    # 右: しまのカーテン、鉢植え、丸テーブル
    q0, q1 = P(384, 0, 5.4).x, P(436, 0, 5.4).x
    stripes(curtain(q0, q1, .02, 3.2, 5.4, None, 4, .045, (1.05, -1)), "FFFFFF", "A9DDF0", 8)
    q0, q1 = P(512, 0, 5.0).x, P(580, 0, 5.0).x
    stripes(curtain(q0, q1, .02, 3.2, 5.0, None, 4, .05, (1.05, 1)), "FFFFFF", "A9DDF0", 8)
    p = P(418, 0, 4.5)
    pot((p.x, 4.5, 0), .19, .42, mat("FFFFFF", .35, .4))
    bush((p.x, 4.5, .36), .46, .85, ("6DBE7B", "58AC6C", "8BD08C"), 30, .055, 3)
    for i in range(7):                                                           # ハイビスカス
        g = random.Random(i)
        c = Vector((p.x + g.uniform(-.30, .30), 4.28 + g.uniform(-.08, .1), g.uniform(.70, 1.12)))
        col = mat(("FF8FA0", "FFB24D", "FFFFFF")[i % 3], .5, sheen=.4)
        for k in range(5):
            a = k / 5 * math.tau + i
            ball(c + Vector((math.cos(a) * .045, 0, math.sin(a) * .045)), .045, col, (1, .45, 1), detail=2)
        ball(c + Vector((0, -.03, 0)), .020, mat("FFE27A", .5), detail=2)
    p = P(482, 0, 3.7)
    round_table((p.x, 3.7, 0), .30, .74, "FFFFFF", "F3DDBB")
    glass_drink((p.x - .08, 3.62, .74), .42, "5CC6EE", "FF9C8A")
    z = stand((p.x + .14, 3.72, .74), .12, .06, plate)
    cake((p.x + .14, 3.72, z), .18, "FFF3DC", "FFFFFF", "FF9C8A", .4)
    p = P(436, 0, 3.3)
    stool((p.x, 3.3, 0), .15, .48, "7CC6E6", "FFFFFF")
    p = P(88, 0, 3.3)
    stool((p.x, 3.3, 0), .16, .62, "FF9C8A", "FFFFFF")
    # ひとで・貝がら（床の飾り）
    sun(((-.35, .55, -.75), (.55, -.8, -.40), (.4, .5, -.8))[t], ("FFF4DE", "FFA765", "9FB4FF")[t], (3.4, 3.0, .7)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF6EA", "FFE0CC", "FFE2C0")[t], (70, 58, 42)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("E8F6FF", "FFD9D0", "A9B8FF")[t], (36, 26, 18)[t])


# ---- さくらの ちゃや ----------------------------------------------------------

def dango(loc, s, tilt=0.):
    x, y, z = loc
    d = Vector((math.cos(tilt), 0, math.sin(tilt)))
    tube([Vector(loc) - d * .8 * s, Vector(loc) + d * .62 * s], .035 * s, mat("E3C28C", .6), smooth=False)
    for i, c in enumerate(("B7D98A", "FFFFFF", "FFB4C8")):
        ball(Vector(loc) + d * (i - 1) * .40 * s, .22 * s, mat(c, .35, .3))


def mochi(loc, s, color="FFB9CC", wrap=True):
    """さくらもち・だいふく"""
    x, y, z = loc
    ball((x, y, z + .20 * s), .30 * s, mat(color, .6, sheen=.5), (1.15, 1, .72))
    if wrap:
        leaf((x - .30 * s, y - .06 * s, z + .05 * s), (x + .30 * s, y - .16 * s, z + .16 * s), .17 * s, mat("6FA562", .5), .55)
    else:
        ball((x, y - .05 * s, z + .43 * s), .07 * s, mat("F48BA6", .5), (1, 1, .5))


def dorayaki(loc, s):
    m = mat("C98A4C", .5, mix="B87439", scale=6)
    lathe([(0, 0), (.36, .02), (.46, .10), (.44, .14), (0, .14)], m, loc, scale=s)
    cylinder(Vector(loc) + Vector((0, 0, .13 * s)), .41 * s, .06 * s, mat("6B3A30", .5), .02 * s)
    lathe([(0, .14), (.24, .12), (.42, .05), (.46, 0), (0, 0)], m, Vector(loc) + Vector((0, 0, .18 * s)), scale=s)


def lantern(p, r, color, t, tall=1.):
    """ちょうちん"""
    glow = (.35, 2.6, 5)[t]
    prof = [(r * .5, -r * tall), (r * .55, -r * tall)]
    n = 9
    for i in range(n * 2 + 1):
        a = -math.pi / 2 + math.pi * (i + 1) / (n * 2 + 2)
        prof.append((r * (.52 + .48 * math.cos(a)) * (1. if i % 2 else .965), math.sin(a) * r * tall))
    prof.append((r * .5, r * tall))
    lathe(prof, mat(color, .7, glow=glow), p)
    for k in (-1, 1):
        cylinder(Vector(p) + Vector((0, 0, k * r * tall - .02)), r * .52, .045, mat("5A3A30", .5), .01)
    tube([Vector(p) + Vector((0, 0, r * tall)), Vector(p) + Vector((0, 0, 2.4))], .006, mat("5A3A30", .7), smooth=False)
    if t:
        point(Vector(p) - Vector((0, r * 1.5, 0)), "FFB98A", (0, 5, 9)[t])


def blossom_tree(base, h, r, t, seed):
    """もこもこの桜の木"""
    base = Vector(base)
    bark = mat("8A5E4C", .8)
    tube([base, base + Vector((.05 * h, 0, .35 * h)), base + Vector((-.04 * h, 0, .7 * h))], .055 * h, bark)
    pinks = (("FFC4D6", "FFD9E4", "FBAFC6"), ("FFB3B8", "FFCDBE", "F79BAE"), ("F29CC4", "F9B9D6", "D884B8"))[t]
    g = random.Random(seed)
    for i, (dx, dy, dz, k) in enumerate(((0, 0, .95, 1), (-.75, .1, .72, .72), (.78, .1, .74, .74), (-.35, -.3, 1.25, .7), (.42, -.2, 1.22, .68), (.05, -.5, .72, .66))):
        q = base + Vector((dx * r, dy * r, dz * h + g.uniform(-.05, .05) * h))
        puff(q, r * .62 * k, mat(pinks[i % 3], .95, sheen=.6, glow=(.10, .10, .34)[t], bump=.8, scale=14), 8, .85, seed + i)
        scatter(q, r * .66 * k, mat(pinks[1], .8, glow=(.12, .10, .40)[t]), 160, r * .045, seed + i)


def sakura(t):
    wood, dark, pale = "C98F5C", "9A6240", "EBCB9E"
    world(*(("7CC4F0", "FFF0F2", .95), ("B9A0DC", "FFD9C0", .95), ("171A48", "5C4B92", .55))[t])
    grass = mat(("A8D886", "D7A878", "3E4F86")[t], .95, mix=("8FCB79", "C08F6E", "354578")[t], scale=1.5)
    box((0, 64, -.55), (300, 116, .1), grass, 0)
    # 遠くの山（雪のぼうし）と丘
    m = P(262, 140, 120)
    c = mat(("8FB2DC", "B889A8", "3C4684")[t], .9)
    lathe([(46, -4), (30, 4), (18, 10), (9.5, 16), (5.2, 19.4), (0, 19.7)], c, (m.x, 130, -2), steps=64).scale = (.62, .62, .50)
    lathe([(11.2, 14.9), (9.8, 16.3), (5.4, 19.7), (0, 20.1)], mat(("FFFFFF", "FFE0D8", "9AA4E0")[t], .9, glow=(.2, .15, .05)[t]), (m.x, 129.6, -2), steps=48, ripple=.06, waves=9).scale = (.62, .62, .50)
    for x, d, r in ((60, 80, 13), (176, 70, 8), (352, 72, 8), (480, 78, 14)):
        q = P(x, 140, d)
        ball((q.x, d, -3), r, mat(("9CCF8E", "C99A82", "3D4F88")[t], .95), (1.6, 1, .55))
    cloud = mat(("FFFFFF", "FFDCCB", "6E74BC")[t], .9, glow=(.35, .25, .05)[t])
    for x, y, d, r in ((150, 66, 90, 5), (372, 84, 90, 5.5), (460, 40, 80, 5)):
        puff(P(x, y, d), r, cloud, 8, .5, seed=int(x), spread=1.6)
    if t == EVENING:
        ball(P(250, 112, 170), 4.5, mat("FFE2B0", glow=5), detail=4)
    if t == NIGHT:
        stars(90, 150)
        ball(P(247, 108, 140), 3.2, mat("FFF3CE", glow=6), detail=4)
    # 池と赤い橋
    pond = P(272, 0, 17)
    ball((pond.x, 17, -.50), 4.6, mat(("8ED6EA", "F2B79C", "3A4C98")[t], .08, .5, bump=.1, scale=3), (1.5, .8, .02))
    red = mat("E8584C", .4, .3)
    for dy in (-.45, .45):
        arc = [(pond.x + 2.0 * math.cos(a), 15.5 + dy, -.6 + 1.05 * math.sin(a)) for a in (math.pi * (i / 16) for i in range(17))]
        tube(arc, .09, red)
        tube([(x, y, z + .55) for x, y, z in arc], .06, red)
        for x, y, z in arc[1:-1:2]:
            tube([(x, y, z), (x, y, z + .66)], .055, red, smooth=False)
            ball((x, y, z + .70), .085, mat("F6D28A", .4))
    box((pond.x, 15.5, .12), (2.6, .8, .10), red, .03)
    # 桜の木
    for x, d, h, r, s in ((190, 15, 2.0, 1.15, 1), (352, 13, 1.9, 1.15, 2), (440, 10, 2.0, 1.2, 3), (120, 14, 2.3, 1.8, 4), (520, 13, 2.4, 1.9, 5)):
        q = P(x, 0, d)
        blossom_tree((q.x, d, -.55), h, r, t, s)

    # 茶屋: 板の間、柱、はり
    planks(1.7, 6.3, 0, ("DDAE7C", "D3A06C", "E4BA8B"))
    w = mat(wood, .45, .2)
    for x in (62, 372):
        p = P(x, 0, 6.2)
        box((p.x, 6.2, 1.6), (.13, .13, 3.4), w, .02)
    box((0, 6.2, 2.06), (6, .12, .11), w, .02)
    box((0, 6.2, .90), (6, .16, .06), w, .015)
    for i in range(60):                                                          # 竹のさく
        cylinder((-3 + i * .1, 6.2, 0), .040, .90, mat(("CFE09A", "BFD488", "DCE8AE")[i % 3], .4, .3), .01)
    # 左のしょうじ
    a, b = P(-10, 0, 5.6).x, P(152, 0, 5.6).x
    paper = mat("FFF8EA", .9, glow=(.55, .9, 1.1)[t])
    box(((a + b) / 2, 5.62, 1.6), (b - a, .03, 3.4), paper, 0)
    for i in range(9):
        box((a + (b - a) * i / 8, 5.58, 1.6), (.030 if i % 4 else .07, .05, 3.4), w, .008)
    for i in range(12):
        box(((a + b) / 2, 5.58, .15 + i * .27), (b - a, .045, .026), w, .006)

    # 奥の台（木の格子）
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat(dark, .5), .015)
    box(((c0 + c1) / 2, 4.945, .43), (c1 - c0 - .06, .02, .72), mat("FBD3DC", .8), .005)
    for i in range(28):
        box((c0 + (c1 - c0) * (i + .5) / 28, 4.93, .43), (.026, .03, .76), w, .006)
    for z in (.10, .43, .77):
        box(((c0 + c1) / 2, 4.925, z), (c1 - c0, .035, .04), w, .008)
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat("DDAE7C", .35, .3), .018)
    top = .913
    lacquer, plate = mat("C8443E", .2, .7), mat("FFFFFF", .2, .6)
    p = P(186, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .20, lacquer)
    for dx, dy, dz in ((-.10, -.02, 0), (.10, -.02, 0), (0, .10, 0), (0, 0, .085)):
        mochi((p.x + dx, 5.1 + dy, z + dz), .24)
    p = P(336, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .16, lacquer)
    for i in range(4):
        dango((p.x + (i - 1.5) * .03, 4.98 + i * .07, z + .05 + i * .035), .23)
    p = P(216, 0, 5.0)                                                           # 湯のみと、きゅうす
    cylinder((p.x, 5.0, top), .055, .12, mat("8FC7B0", .3, .5), .015)
    p = P(362, 0, 5.05)
    lathe([(0, 0), (.08, .0), (.13, .07), (.12, .14), (.05, .18), (0, .18)], mat("5E8E7E", .3, .4), (p.x, 5.05, top))
    ball((p.x, 5.05, top + .20), .022, mat("F6D28A", .4))
    tube([(p.x - .10, 5.05, top + .07), (p.x - .19, 5.05, top + .15)], .018, mat("5E8E7E", .3, .4), smooth=False)

    # ショーケース
    def fill(row, q, i):
        if row == 1:
            (mochi if i % 3 else cupcake)(q, .19 if i % 3 else .115, *(() if i % 3 == 1 else ("FFFFFF", False) if i % 3 else ("FFC2D2", "E9F2D0", "8FC36F")))
        elif i % 3 == 0:
            dorayaki(q, .15)
        elif i % 3 == 1:
            cake(q, .145, "E3EFC4", "9CC76E", "FFB4C8", .5)
        else:
            macaron(q, .14, "FFB9CC")
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, dark, wood, wood, fill, (1.6, 4, 8)[t])
    for x, kind in ((58, 0), (88, 1), (118, 2), (144, 3)):
        p = P(x, 0, 4.42)
        if kind == 0:
            cylinder((p.x, 4.42, 1.2), .085, .19, mat("8FC36F", .3, .4), .02)
            cylinder((p.x, 4.42, 1.39), .080, .04, mat(dark, .4), .01)
        elif kind == 1:
            cylinder((p.x, 4.42, 1.2), .085, .15, mat("F6A5BB", .3, .4), .02)
            cylinder((p.x, 4.42, 1.35), .080, .04, mat(dark, .4), .01)
        elif kind == 2:
            z = stand((p.x, 4.42, 1.198), .12, .09, lacquer)
            for dx in (-.055, .055):
                mochi((p.x + dx, 4.42, z), .17, "FFFFFF" if dx > 0 else "FFB9CC", dx < 0)
        else:
            pot((p.x, 4.42, 1.198), .055, .11, plate)
            tube([(p.x, 4.42, 1.28), (p.x + .03, 4.42, 1.42), (p.x + .10, 4.40, 1.56)], .008, mat("8A5E4C", .8))
            for k in range(9):
                ball((p.x + .02 + k * .010 + (k % 3 - 1) * .035, 4.40, 1.38 + k * .021), .026, mat("FFC4D6", .8), (1, .6, 1), detail=2)

    # のれん
    x0, x1 = P(214, 0, 5.6).x, P(372, 0, 5.6).x
    n = 4
    for i, ch in enumerate("さくらや"):
        a = x0 + (x1 - x0) * i / n
        b = x0 + (x1 - x0) * (i + 1) / n - .02
        ztop, zbot = P(0, 40, 5.6).z, P(0, 92, 5.6).z
        curtain(a, b, zbot, ztop, 5.6, mat("F58CA8", .85, sheen=.3), 2, .012)
        text(ch, ((a + b) / 2, 5.57, zbot + .20), .24, mat("FFFFFF", .7, glow=.15), .003, FONT + FONTFILE)
    tube([(x0 - .1, 5.6, P(0, 40, 5.6).z), (x1 + .1, 5.6, P(0, 40, 5.6).z)], .022, mat(dark, .5), smooth=False)
    lantern(P(176, 104, 5.0), .125, "FFF1DC", t, 1.15)
    lantern(P(414, 100, 4.6), .125, "FF8E8E", t, 1.15)

    # 右: 赤い大きな傘と、えんだい
    p = P(486, 0, 4.7)
    hub = Vector((p.x, 4.7, 1.92))
    tube([(p.x, 4.7, 0), hub + Vector((0, 0, .10))], .026, mat(dark, .4), smooth=False)
    seg = 24
    prof = [(0, .08), (.25, .03), (.60, -.09), (.92, -.25), (.93, -.27), (.60, -.11), (.25, .01), (0, .05)]
    lathe(prof, mat("E4483F", .55, sheen=.2, glow=(.06, .06, .02)[t]), hub, steps=seg * 4, ripple=.012, waves=seg)
    lathe([(.76, -.150), (.86, -.205), (.86, -.200), (.76, -.145)], mat("FFF3E2", .6), hub, steps=seg * 4)
    ball(hub + Vector((0, 0, .11)), .045, mat("F6D28A", .4))
    p = P(478, 0, 3.9)
    box((p.x, 3.9, .44), (.95, .50, .07), mat("D9433C", .8, sheen=.4), .03)
    box((p.x, 3.655, .37), (.95, .02, .16), mat("D9433C", .8, sheen=.4), .008)
    for dx in (-.38, .38):
        box((p.x + dx, 3.9, .20), (.06, .40, .42), mat(dark, .5), .012)
    z = stand((p.x - .20, 3.84, .475), .13, .05, plate)
    for i in range(3):
        dango((p.x - .20, 3.78 + i * .06, z + .04 + i * .03), .20)
    cylinder((p.x + .12, 3.80, .475), .055, .11, mat("8FC7B0", .3, .5), .015)
    ball((p.x + .32, 3.9, .54), .13, mat("F7A8BC", .8, sheen=.5), (1.15, 1, .5))
    # 前に垂れる桜の枝
    pinks = (("FFC4D6", "FFDDE7", "FBAFC6"), ("FFB3B8", "FFCDBE", "F79BAE"), ("F4A6CB", "FBC4DC", "DE8EC0"))[t]
    for pts, s in ((((560, 40), (500, 62), (440, 66), (396, 84)), 11), (((-20, 30), (40, 58), (92, 62), (128, 80)), 12)):
        q = [P(x, y, 4.0) for x, y in pts]
        tube(q, .022, mat("8A5E4C", .8))
        g = random.Random(s)
        for i in range(46):
            k = g.uniform(0, 2.999)
            c = q[int(k)].lerp(q[int(k) + 1], k % 1) + Vector((g.uniform(-.10, .10), g.uniform(-.08, .08), g.uniform(-.16, .09)))
            col = mat(pinks[i % 3], .7, sheen=.4, glow=(.10, .10, .16)[t])
            a0 = g.uniform(0, 6)
            for j in range(5):
                a = a0 + j / 5 * math.tau
                ball(c + Vector((math.cos(a) * .028, 0, math.sin(a) * .028)), .027, col, (1, .4, 1), detail=2)
            ball(c + Vector((0, -.016, 0)), .012, mat("FFE27A", .5), detail=1)
    # まう花びら
    g = random.Random(5)
    for i in range(40):
        q = P(g.uniform(20, 530), g.uniform(60, 330), g.uniform(3.2, 7))
        ball(q, .022, mat(pinks[i % 3], .7, glow=(.2, .15, .1)[t]), (1, .3, .7), (g.uniform(0, 3), g.uniform(0, 3), 0), detail=1)
    p = P(420, 0, 3.4)
    stool((p.x, 3.4, 0), .16, .40, "F7A8BC", dark)
    p = P(88, 0, 3.3)
    stool((p.x, 3.3, 0), .16, .60, "E4574E", dark)

    sun(((-.35, .55, -.75), (-.65, -.7, -.42), (.4, .5, -.8))[t], ("FFF4DE", "FFC190", "A9B0FF")[t], (3.2, 2.2, .8)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF3E4", "FFEBDD", "FFDDB8")[t], (70, 66, 44)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("FFEFF2", "FFD9D0", "C9B0FF")[t], (36, 28, 18)[t])


# ---- ほしぞらの おしろ ---------------------------------------------------------

def tower(base, r, h, wall, roof, t, flag="FF9CC0"):
    base = Vector(base)
    m = mat(wall, .6, glow=(.05, .06, .30)[t])
    cylinder(base, r, h, m, .05)
    cylinder(base + Vector((0, 0, h - .1 * r)), r * 1.16, .32 * r, m, .05)
    for i in range(10):
        a = i / 10 * math.tau
        box(base + Vector((math.cos(a) * r * 1.02, math.sin(a) * r * 1.02, h + .30 * r)), (.28 * r, .28 * r, .26 * r), m, .03, (0, 0, a))
    lathe([(r * 1.12, 0), (r * .62, r * 1.0), (r * .25, r * 2.1), (0, r * 2.9)], mat(roof, .45, .3), base + Vector((0, 0, h + .16 * r)))
    top = base + Vector((0, 0, h + r * 3.0))
    tube([top - Vector((0, 0, .2 * r)), top + Vector((0, 0, .8 * r))], .05 * r, mat("F6D28A", .3, metal=.6), smooth=False)
    polygon([(0, 0), (.9 * r, .22 * r), (0, .5 * r)], mat(flag, .7), .03, top + Vector((0, 0, .25 * r)))
    for k in (.42, .72):
        q = base + Vector((0, -r, h * k))
        ball(q, r * .20, mat("FFDF8C" if t else "9C86D8", .4, glow=(0, 1.2, 1.6)[t]), (.8, .35, 1.5))


def castle(t):
    ivory, purple, gold = "FFFAFC", "9A78D6", mat("F2C76A", .28, .3, metal=.75)
    world(*(("8FB0F6", "FFE6F2", .95), ("7E62C8", "FFB4C6", .78), ("14123F", "6A4CA8", .58))[t])
    # 雲の海と、遠くの塔
    puffc = (("FFFFFF", "FFE3EF", "EFE3FF"), ("FFD0D0", "FFBFD0", "D9A8DC"), ("6A5FB4", "5B4FA6", "7F6CC4"))[t]
    g = random.Random(3)
    for i in range(26):
        x, d = -40 + i * 25, g.uniform(36, 64)
        puff(P(x + g.uniform(-8, 8), g.uniform(156, 176) + (60 - d) * .5, d), g.uniform(2.6, 4.2), mat(puffc[i % 3], .95, glow=(.22, .14, .05)[t]), 8, .55, i, spread=1.5)
    for x, y, d, r in ((210, 82, 90, 5), (346, 66, 90, 5.5), (420, 100, 80, 4.6)):
        puff(P(x, y, d), r, mat(puffc[1], .95, glow=(.3, .2, .05)[t]), 8, .5, seed=int(x), spread=1.6)
    wall, roof = (("FFF6EC", "F07FAE"), ("FFE2D2", "D2608F"), ("CFC2F6", "8A5FD0"))[t]
    for x, d, r, h in ((226, 30, .85, 2.6), (246, 31, 1.15, 3.9), (274, 33, 1.45, 5.0), (302, 31, 1.15, 3.7), (322, 30, .85, 2.5)):
        q = P(x, 0, d)
        tower((q.x, d, -.6), r, h, wall, roof if x != 274 else ("8E74E0", "8A5BC4", "6E52C8")[t], t)
    if t != NIGHT:                                                               # にじ
        q = P(274, 200, 80)
        for i, c in enumerate(("FF9CA8", "FFC58A", "FFEE9C", "A8E6B4", "9CCBF6", "C6A8F2")):
            r = 17.5 - i * .8
            tube([(q.x + math.cos(a) * r, 80, q.z + math.sin(a) * r) for a in (math.pi * k / 40 for k in range(41))], .42, mat(c, .9, glow=.5, alpha=.55))
    if t == NIGHT:
        stars(150, 150)
        ball(P(466, 118, 130), 3.6, mat("FFF0BE", glow=6), detail=4)

    # 床: 市松のタイル
    n = .42
    for i in range(-8, 8):
        for j in range(0, 12):
            box(((i + .5) * n, 1.6 + (j + .5) * n, -.02), (n - .006, n - .006, .04), mat("FFFFFF" if (i + j) % 2 else "D6C6F2", .16, .5), .006)
    # 壁とアーチの窓
    y = 6.2
    wallm = mat("FCEDF4", .7)
    zt = 3.3
    def arch(x0, x1, spring, floor=.92):
        """x0〜x1 の開口。上は半円"""
        c, r = (x0 + x1) / 2, (x1 - x0) / 2
        arc = [(c + math.cos(a) * r, spring + math.sin(a) * r) for a in (math.pi * k / 40 for k in range(41))]
        polygon([(x1, zt), (x1, spring)] + arc[1:-1] + [(x0, spring), (x0, zt)], wallm, .10, (0, y + .05, 0))
        rim = [(x1, y - .08, floor)] + [(px, y - .08, pz) for px, pz in arc] + [(x0, y - .08, floor)]
        tube(rim, .030, mat(ivory, .4, .3), smooth=False)
        tube([(px, py - .03, pz) for px, py, pz in rim], .012, gold, smooth=False)
        box((c, y, floor / 2), (x1 - x0, .10, floor), wallm, 0)
        box((c, y - .05, floor), (x1 - x0 + .1, .20, .05), mat(ivory, .4, .3), .015)
    xs = [P(v, 0, y).x for v in (150, 200, 348, 392, 500, 620)]
    box((xs[1] - 1.5, y, 1.65), (3.0, .10, 3.3), wallm, 0)
    box(((xs[2] + xs[3]) / 2, y, 1.65), (xs[3] - xs[2], .10, 3.3), wallm, 0)
    box(((xs[4] + xs[5]) / 2, y, 1.65), (xs[5] - xs[4], .10, 3.3), wallm, 0)
    arch(xs[1], xs[2], P(0, 112, y).z)
    arch(xs[3], xs[4], P(0, 108, y).z)
    for v in (174, 370):                                                         # 柱
        q = P(v, 0, 6.0)
        lathe([(0, 0), (.15, 0), (.15, .10), (.11, .14), (.095, .5), (.085, 1.9), (.11, 1.98), (.15, 2.06), (.15, 2.14), (0, 2.14)], mat(ivory, .35, .4), (q.x, 6.0, 0), ripple=.03, waves=14, steps=84)
        for z in (.14, 1.96):
            cylinder((q.x, 6.0, z), .118, .03, gold, .012)
    # 左の壁: 腰板・額・棚
    a, b = P(-10, 0, 5.7).x, P(160, 0, 5.7).x
    box(((a + b) / 2, 5.75, 1.65), (b - a, .06, 3.3), mat("F6DDEB", .7), .01)
    for i in range(16):
        box((a + (b - a) * (i + .5) / 16, 5.715, 1.65), ((b - a) / 32, .012, 3.3), mat("FDEFF6", .7), .003)
    tube([(b, 5.70, 0), (b, 5.70, 3.3)], .035, mat(ivory, .4, .3), smooth=False)
    for y0 in (74, 118):
        p = P(100, y0, 5.5)
        box(p, (.66, .20, .035), mat(ivory, .4, .3), .01)
        box(p + Vector((0, -.10, 0)), (.66, .012, .02), gold, .004)
        for j, c in enumerate(("F7A8D0", "B79AEC", "9CCBF6", "FFE08C")):
            q = p + Vector((-.24 + j * .16, 0, .018))
            if (j + (y0 > 100)) % 2:
                cylinder(q, .05, .12, mat(c, .2, .5), .015)
                cylinder(q + Vector((0, 0, .12)), .044, .03, gold, .01)
            else:
                for k in range(3):
                    macaron(q + Vector((0, 0, k * .062)), .14, ("F7A8D0", "C9B0F4", "FFFFFF")[(k + j) % 3])

    # 奥の台
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat("C9B4F0", .5), .015)
    n = 5
    for i in range(n):
        x = c0 + (c1 - c0) * (i + .5) / n
        box((x, 4.94, .43), ((c1 - c0) / n * .84, .03, .68), mat("E4D8FA", .5), .012)
        w = (c1 - c0) / n * .33
        tube([(x - w, 4.92, .15), (x + w, 4.92, .15), (x + w, 4.92, .71), (x - w, 4.92, .71)], .009, gold, closed=True, smooth=False)
        polygon(star_shape(.075), gold, .015, (x, 4.92, .43))
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat("FFFFFF", .2, .6), .018)
    box(((c0 + c1) / 2, 4.875, .865), (c1 - c0 + .06, .012, .018), gold, .004)
    top = .913
    plate = mat("FFFFFF", .2, .6)
    p = P(188, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .22, gold)
    cake((p.x, 5.1, z), .32, "F1E6FF", "B79AEC", "FFD25A", .36)
    p = P(334, 0, 5.1)                                                           # マカロンの塔
    z = stand((p.x, 5.1, top), .17, .12, gold)
    for ring, (r, k) in enumerate(((.115, 7), (.075, 5), (.0, 1))):
        for i in range(k):
            a = i / k * math.tau + ring
            macaron((p.x + math.cos(a) * r, 5.1 + math.sin(a) * r, z + ring * .075), .115, ("F7A8D0", "C9B0F4", "9CCBF6", "FFE08C")[(i + ring) % 4])
    for v, c in ((216, "B79AEC"), (362, "F7A8D0")):
        p = P(v, 0, 5.05)
        glass_drink((p.x, 5.05, top), .30, c, "FFFFFF")

    # ショーケース
    colors = [("C9B0F4", "FFF3DC", "FFD25A"), ("F7B6D6", "EFE3FF", "FFFFFF"), ("A9D2F8", "FFF3DC", "F48BA6")]
    def fill(row, q, i):
        if row == 1:
            cupcake(q, .115, *colors[i % 3])
        elif i % 2:
            tart(q, .15, ("7E6BD0", "F48BA6")[i // 2 % 2])
        else:
            cake(q, .145, "FFFFFF", ("B79AEC", "F7A8D0")[i // 2 % 2], "FFD25A", .5)
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, "BFA6EC", ivory, "D9C8F6", fill, (1.6, 4, 8)[t])
    tube([(P(-20, 0, 4.4).x, 4.10, .645), (P(160, 0, 4.4).x + .02, 4.10, .645)], .010, gold, smooth=False)
    for x, kind in ((60, 0), (88, 1), (114, 2), (142, 3)):
        p = P(x, 0, 4.42)
        if kind == 3:                                                            # ティアラ
            ball((p.x, 4.42, 1.24), .10, mat(purple, .8, sheen=.6), (1.2, 1, .5))
            for i in range(9):
                a = i / 9 * math.tau
                q = (p.x + math.cos(a) * .085, 4.42 + math.sin(a) * .085)
                lathe([(.022, 0), (.010, .05), (0, .09 + .03 * (i % 2))], gold, (*q, 1.29), steps=10)
                ball((*q, 1.39 + .03 * (i % 2)), .014, mat("FF8FB8" if i % 2 else "FFFFFF", .1, .8), detail=2)
            tube([(p.x + math.cos(i / 16 * math.tau) * .085, 4.42 + math.sin(i / 16 * math.tau) * .085, 1.295) for i in range(16)], .014, gold, closed=True)
        else:
            cupcake((p.x, 4.42, 1.2), .17, *colors[kind])

    # 星のかざりと、シャンデリア
    def garland(a, b, sag, n):
        a, b = Vector(a), Vector(b)
        pt = lambda k: a.lerp(b, k) - Vector((0, 0, sag * 4 * k * (1 - k)))
        tube([pt(i / 16) for i in range(17)], .005, gold)
        for i in range(n):
            q = pt((i + .5) / n)
            drop = .06 + .07 * (i % 3)
            tube([q, q - Vector((0, 0, drop))], .003, gold, smooth=False)
            m = mat("FFE39A", .3, glow=(.35, 1.4, 3.2)[t])
            if i % 4 == 3:
                moon(q - Vector((0, 0, drop + .06)), .065, m)
            else:
                polygon(star_shape(.075), m, .018, q - Vector((0, 0, drop + .06)), bevel=.004)
    garland(P(178, 54, 5.2), P(370, 54, 5.2), .15, 9)
    garland(P(370, 54, 5.2), P(560, 40, 4.6), .15, 8)
    for x, y0, d in ((322, 112, 4.8), (196, 112, 4.8), (436, 100, 4.5)):         # 三日月と星のランプ
        p = P(x, y0, d)
        tube([p + Vector((0, 0, .08)), p + Vector((0, 0, 2))], .006, gold, smooth=False)
        ball(p, .085, mat("FFE9B4", .3, glow=(1.2, 7, 15)[t]), detail=4)
        lathe([(.02, .13), (.09, .09), (.135, .01), (.13, .005), (.08, .075), (0, .11)], gold, p)
        point(p - Vector((0, .2, .12)), "FFD79A", (1, 8, 14)[t])

    # 右: びろうどのカーテン、丸テーブル、ばらの花
    velvet = mat(purple, .7, sheen=.8)
    q0, q1 = P(382, 0, 5.6).x, P(432, 0, 5.6).x
    curtain(q0, q1, .02, 3.2, 5.6, velvet, 5, .045, (1.10, -1))
    q0, q1 = P(484, 0, 5.2).x, P(590, 0, 5.2).x
    curtain(q0, q1, .02, 3.2, 5.2, velvet, 7, .05, (1.10, 1))
    p = P(394, 0, 5.52)
    for i in range(3):
        ball((p.x - .02 + i * .05, 5.50, 1.10), .035, gold, detail=2)
    p = P(420, 0, 4.5)
    pot((p.x, 4.5, 0), .18, .44, mat("FFFFFF", .3, .5))
    tube([(p.x + math.cos(i / 20 * math.tau) * .185, 4.5 + math.sin(i / 20 * math.tau) * .185, .40) for i in range(20)], .012, gold, closed=True)
    ball((p.x, 4.5, .74), .24, mat("4E9C74", .9), (1, .9, 1.05), detail=4)
    scatter((p.x, 4.5, .74), .26, mat("63B588", .6), 260, .055, 9, (1, .9, 1.05), 1, (1, .55, .25))
    g = random.Random(8)
    for i in range(46):                                                          # ばら
        a, e = g.uniform(math.pi * .98, math.pi * 2.02), g.uniform(-.5, 1.2)
        c = Vector((p.x + math.cos(a) * math.cos(e) * .29, 4.5 + math.sin(a) * math.cos(e) * .27, .74 + math.sin(e) * .30))
        col = ("F7A8D0", "FFFFFF", "C9B0F4")[i % 3]
        ball(c, .044, mat(col, .6, sheen=.4), (1, 1, .8), detail=2)
        for k in range(5):
            b = k / 5 * math.tau
            ball(c + Vector((math.cos(b) * .027, -.02, math.sin(b) * .027)), .027, mat(col, .6, sheen=.4), (1, .6, 1), detail=2)
    p = P(484, 0, 3.7)
    round_table((p.x, 3.7, 0), .30, .74, "FFFFFF", "F2C76A")
    lathe([(.0, .745), (.305, .745), (.325, .70), (.335, .52), (.33, .52), (.31, .70)], mat("EFE3FF", .8, sheen=.4), (p.x, 3.7, 0), ripple=.03, waves=16, steps=96)
    z = stand((p.x + .12, 3.68, .745), .13, .07, gold)
    cake((p.x + .12, 3.68, z), .19, "FFFFFF", "F7A8D0", "FFD25A", .4)
    q = Vector((p.x - .12, 3.66, .745))                                          # ろうそく
    lathe([(0, 0), (.06, 0), (.05, .02), (.012, .04), (.012, .16), (.035, .18), (.035, .20), (0, .20)], gold, q)
    cylinder(q + Vector((0, 0, .20)), .020, .13, mat("FFF8EC", .5), .005)
    ball(q + Vector((0, 0, .365)), .020, mat("FFD27A", glow=(4, 14, 26)[t]), (.8, .8, 1.7), detail=2)
    if t:
        point(q + Vector((0, -.1, .40)), "FFC987", (0, 3, 5)[t], .03)
    p = P(436, 0, 3.3)
    stool((p.x, 3.3, 0), .15, .48, purple, "F2C76A")
    p = P(88, 0, 3.3)
    stool((p.x, 3.3, 0), .16, .62, "F7A8D0", "F2C76A")

    sun(((-.35, .55, -.75), (-.55, -.75, -.42), (.4, .5, -.8))[t], ("FFF4EA", "FFA98A", "A9B0FF")[t], (3.0, 2.6, .8)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF3F4", "FFE0D8", "FFDCC4")[t], (66, 56, 44)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("F1E9FF", "FFD3E0", "B9A8FF")[t], (36, 28, 20)[t])


SHOPS = {"Sea": sea, "Sakura": sakura, "Castle": castle}
EXPOSURE = {("Sea", DAY): -.22, ("Castle", DAY): -.28}                            # 白っぽくなりすぎる昼を少し落とす
FONTFILE = next(f for f in os.listdir(FONT) if f.lower().endswith((".ttf", ".otf")))

if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]
    out = a[0]
    names = a[1].split(",") if len(a) > 1 and a[1] else list(SHOPS)
    times = [int(v) for v in a[2].split(",")] if len(a) > 2 and a[2] else [DAY, EVENING, NIGHT]
    percent = int(a[3]) if len(a) > 3 else 100
    for name in names:
        for t in times:
            reset()
            SHOPS[name](t)
            shoot(os.path.join(out, f"{name}_{('Day', 'Evening', 'Night')[t]}.png"), percent, 64 if percent < 60 else 192, EXPOSURE.get((name, t), 0))
