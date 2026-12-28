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


# ---- もりの はちみつカフェ ----------------------------------------------------

HONEY, AMBER = "FFC23C", "F29A1E"


def log(a, b, r, m, cut):
    """丸太。切り口は明るい年輪"""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized()
    tube([a, b], r, m, smooth=False)
    for p, k in ((a, -1), (b, 1)):
        q = d.to_track_quat("Z", "Y").to_euler()
        cylinder(p + d * k * .001 - (d * .02 if k > 0 else Vector()), r * .99, .022, cut, .006, rot=q)
        for i in (.72, .42):
            c = [p + d * k * .024 + d.to_track_quat("Z", "Y") @ Vector((math.cos(j / 24 * math.tau) * r * i, math.sin(j / 24 * math.tau) * r * i, 0)) for j in range(24)]
            tube(c, r * .035, mat("B98352", .7), closed=True)


def honey_jar(loc, s, cloth="FF9C8A", glow=.25):
    """はちみつのびん。布のふたと、ひも"""
    x, y, z = loc
    lathe([(0, .02), (.36, .02), (.40, .08), (.41, .50), (.33, .60), (0, .60)], mat(HONEY, .12, .8, glow=glow, mix=AMBER, scale=3), loc, scale=s)
    lathe([(.0, 0), (.40, 0), (.44, .06), (.45, .52), (.36, .66), (.35, .74)], mat("FFF6DC", glass=True), loc, scale=s)
    lathe([(0, .92), (.24, .90), (.37, .82), (.38, .72), (.50, .62), (.52, .60), (.37, .70), (0, .72)], mat(cloth, .8, sheen=.4), loc, scale=s, ripple=.05, waves=11, steps=66)
    tube([(x + math.cos(i / 16 * math.tau) * .39 * s, y + math.sin(i / 16 * math.tau) * .39 * s, z + .73 * s) for i in range(16)], .022 * s, mat("FFF3DC", .7), closed=True)
    label = polygon([(math.cos(i / 6 * math.tau) * .20 * s, math.sin(i / 6 * math.tau) * .20 * s) for i in range(6)], mat("FFF8E8", .7), .03 * s, (x, y - .42 * s, z + .30 * s))
    ball((x, y - .46 * s, z + .30 * s), .07 * s, mat(AMBER, .4), (1, .3, 1.1), detail=2)
    return label


def skep(loc, s, t):
    """わらを巻いた、はちの巣のおうち"""
    x, y, z = loc
    prof = [(0, 0)]
    n = 7
    for i in range(n):                                                           # ふっくらした輪を積む
        r = .50 * math.sqrt(1 - (i / n) ** 2.4)
        for k in range(5):
            a = -math.pi / 2 + math.pi * k / 4
            prof.append((r + math.cos(a) * .055, (i + .5) * .135 + math.sin(a) * .066))
    prof.append((0, n * .135))
    lathe(prof, mat("F6BE4F", .65, sheen=.4, bump=.25, scale=30, glow=(.04, .10, .12)[t]), loc, scale=s)
    ball((x, y, z + n * .135 * s), .075 * s, mat("E8A23A", .6))
    ball((x, y - .53 * s, z + .26 * s), .15 * s, mat("6A3E22", .8), (1, .45, 1.1))
    if t:
        ball((x, y - .585 * s, z + .25 * s), .10 * s, mat("FFD27A", glow=(0, 3, 6)[t]), (1, .2, 1.1), detail=2)


def bee3(loc, s, turn=0.):
    """小さなハチ。turn = 向き（0 = 右向き）"""
    p, d = Vector(loc), Vector((math.cos(turn), math.sin(turn), 0))
    side = Vector((-d.y, d.x, 0))
    yellow, brown = mat("FFCF45", .5, sheen=.5), mat("6B442C", .5)
    ball(p, .5 * s, yellow, (1.25, 1, 1), (0, 0, turn))
    for k in (-.10, .28):
        lathe([(.44, -.06), (.505, -.03), (.505, .03), (.44, .06)], brown, p - d * k * s * 1.2, scale=s * (1 - abs(k) * .30), rot=(0, math.pi / 2, turn))
    for k in (-1, 1):
        ball(p + side * k * .22 * s + Vector((0, 0, .55 * s)) - d * .05 * s, .30 * s, mat("F6FBFF", .2, .5, alpha=.85), (.62, .25, 1.1), (k * -.5, -.25, turn), detail=2)
        ball(p + d * .52 * s + side * k * .20 * s + Vector((0, 0, .10 * s)), .07 * s, mat("33201A", .2, .6), detail=2)
        ball(p + d * .62 * s + side * k * .14 * s + Vector((0, 0, .60 * s)), .055 * s, brown, detail=2)


def sunflower(base, top, r, seed=0, face=(-.15, -1, .10)):
    """ひまわり"""
    g = random.Random(seed)
    base, top = Vector(base), Vector(top)
    mid = base.lerp(top, .5) + Vector((g.uniform(-.05, .05), 0, 0))
    green = mat("6DB55E", .6)
    tube([base, mid, top], r * .11, green)
    leaf(mid, mid + Vector((r * 1.3, -.03, r * .5)), r * .36, green, .2)
    leaf(mid - Vector((0, 0, r * .7)), mid + Vector((-r * 1.3, -.03, -r * .2)), r * .36, green, .2)
    q = Vector(face).to_track_quat("Z", "Y")
    n = 15
    for ring, (k, c) in enumerate(((1., "FFC22E"), (.86, "FFD75A"))):
        for i in range(n):
            a = (i + ring * .5) / n * math.tau
            d = q @ Vector((math.cos(a), math.sin(a), 0))
            turn = (q.to_matrix() @ Matrix.Rotation(a, 3, "Z")).to_euler()
            ball(top + d * r * .66 * k + (q @ Vector((0, 0, ring * .05 * r))), r * .36 * k, mat(c, .6, sheen=.3), (.95, .42, .16), turn, detail=2)
    ball(top + q @ Vector((0, 0, r * .06)), r * .42, mat("8A5430", .8, bump=.8, scale=60), (1, 1, .42), q.to_euler())


def bird(loc, s, color, belly="FFF6E6", look=-1):
    """まるい小鳥。look = 向き（-1 = 左）"""
    p = Vector(loc)
    m = mat(color, .7, sheen=.5)
    ball(p + Vector((0, 0, .5 * s)), .5 * s, m, (1.05, .92, .98))
    ball(p + Vector((look * .10 * s, -.17 * s, .40 * s)), .38 * s, mat(belly, .8, sheen=.4), (1, .9, .95))
    lathe([(.09, 0), (.05, .10), (0, .18)], mat("FFA63C", .4), p + Vector((look * .47 * s, -.14 * s, .56 * s)), scale=s, rot=(0, look * math.pi / 2, look * -.25))
    for k in (-.34, .02):
        ball(p + Vector((look * (.30 + k * .55) * s, (-.40 - .06 * (k > 0)) * s, .66 * s)), .065 * s, mat("33201A", .2, .7), detail=2)
    ball(p + Vector((-look * .30 * s, -.30 * s, .46 * s)), .25 * s, mat(color, .6, sheen=.5), (1.1, .5, .75), (0, look * .5, 0))
    ball(p + Vector((-look * .62 * s, .05 * s, .44 * s)), .22 * s, m, (1.3, .5, .32), (0, look * .45, 0))


def mushroom(loc, r, h, cap="F2645A"):
    """きのこのいす"""
    x, y, z = loc
    lathe([(0, 0), (r * .58, 0), (r * .60, .03), (r * .42, h * .35), (r * .40, h * .75), (0, h * .8)], mat("FFF1DC", .7, sheen=.3), loc)
    lathe([(r * .38, h * .70), (r * .96, h * .72), (r * 1.06, h * .78), (r * .98, h * .90), (r * .66, h * 1.03), (r * .28, h * 1.09), (0, h * 1.10)], mat(cap, .45, .35, sheen=.2), loc)
    g = random.Random(int(r * 1000))
    for a, k in ((-1.55, .80), (-2.35, .72), (-.75, .74), (-1.95, .40), (-1.1, .36), (-2.95, .86), (-.2, .88), (.9, .5), (2.2, .5)):
        zz = h * (1.09 - .30 * k ** 2.4)
        ball((x + math.cos(a) * r * k, y + math.sin(a) * r * k, z + zz), r * g.uniform(.13, .19), mat("FFF8EC", .6), (1, 1, .45), detail=2)


def pancakes(loc, s):
    """はちみつのかかったパンケーキ"""
    x, y, z = loc
    for i in range(3):
        dx = (i % 2 - .5) * .05 * s
        lathe([(0, 0), (.42, 0), (.48, .05), (.47, .11), (.42, .15), (0, .15)], mat("F0BC74", .6, mix="E0A050", scale=7), (x + dx, y, z + i * .145 * s), scale=s)
        lathe([(.44, .02), (.488, .05), (.483, .10), (.44, .13)], mat("FCE3B0", .7), (x + dx, y, z + i * .145 * s), scale=s)
    top = z + .435 * s
    amber = mat(HONEY, .08, 1., glow=.12, mix=AMBER, scale=4)
    lathe([(0, .035), (.28, .03), (.37, .01), (.38, -.01), (0, -.01)], amber, (x, y, top), scale=s, ripple=.10, waves=6, steps=60)
    for a, k in ((-1.9, .26), (-1.2, .34), (-.5, .20), (-2.7, .18)):
        px, py = x + math.cos(a) * .46 * s, y + math.sin(a) * .46 * s
        tube([(x + math.cos(a) * .34 * s, y + math.sin(a) * .34 * s, top + .01 * s), (px, py, top - .02 * s), (px, py, top - k * s)], .042 * s, amber)
        ball((px, py, top - k * s), .058 * s, amber, detail=2)
    box((x, y, top + .065 * s), (.17 * s, .17 * s, .08 * s), mat("FFF0A8", .3, .4), .02 * s, (0, 0, .4))


def forest_tree(base, h, r, t, seed, cone=False):
    """もこもこの木。cone = とんがった木"""
    base = Vector(base)
    greens = (("8CCB6E", "A8DB80", "73B862"), ("CDBF66", "EBCB78", "B8A85E"), ("4C8296", "5E97A4", "3F6E88"))[t]
    tube([base, base + Vector((0, 0, h * .8))], .05 * h, mat(("9A6A44", "8E5C42", "4A4468")[t], .8))
    if cone:
        for i in range(4):
            lathe([(r * (1 - i * .20), 0), (r * (.96 - i * .20), .05 * h), (r * .30 * (1 - i * .15), .34 * h), (0, .40 * h)], mat(greens[i % 2 * 2], .95, sheen=.5, bump=.6, scale=9), base + Vector((0, 0, h * (.28 + i * .22))), ripple=.05, waves=9, steps=54)
        return
    g = random.Random(seed)
    for i, (dx, dy, dz, k) in enumerate(((0, 0, .98, 1), (-.72, .1, .76, .74), (.74, .1, .78, .74), (-.30, -.3, 1.26, .72), (.40, -.2, 1.22, .70), (.05, -.5, .74, .66))):
        q = base + Vector((dx * r, dy * r, dz * h + g.uniform(-.05, .05) * h))
        puff(q, r * .62 * k, mat(greens[i % 3], .95, sheen=.6, glow=(0, .14, .22)[t], bump=.8, scale=12), 8, .85, seed + i)
        scatter(q, r * .66 * k, mat(greens[1], .8), 130, r * .05, seed + i)


def forest(t):
    wood, dark, pale, cut = "D29A62", "A56C42", "F1D3A2", "F6DCAE"
    world(*(("6FC3F0", "F4FBE8", 1.), ("C79BD0", "FFDDAE", .95), ("1C2C64", "5C7CBC", .75))[t])
    grass = mat(("A9DB78", "D9B870", "38597E")[t], .95, mix=("93CE6C", "C7A462", "31507A")[t], scale=1.2)
    box((0, 64, -.55), (300, 116, .1), grass, 0)
    for x, d, r in ((40, 90, 17), (190, 100, 14), (330, 90, 13), (500, 86, 18)):   # 遠くの丘
        q = P(x, 140, d)
        ball((q.x, d, -3), r, mat(("B4DF90", "D8B47C", "3F5F8C")[t], .95), (1.7, 1, .50))
    cloud = mat(("FFFFFF", "FFE0C8", "6E7CBC")[t], .9, glow=(.35, .25, .05)[t])
    for x, y, d, r in ((210, 70, 90, 5), (344, 52, 90, 5.5), (470, 74, 90, 5.5)):
        puff(P(x, y, d), r, cloud, 8, .5, seed=int(x), spread=1.6)
    if t == EVENING:
        ball(P(300, 104, 170), 5.5, mat("FFE6A8", glow=5), detail=4)
    if t == NIGHT:
        stars(90, 150)
        ball(P(466, 34, 140), 4.6, mat("FFF3CE", glow=6), detail=4)
        g = random.Random(5)
        for _ in range(34):                                                      # ほたる
            ball(P(g.uniform(176, 540), g.uniform(84, 176), g.uniform(8, 12)), g.uniform(.022, .042), mat("FFF08A", glow=26), detail=2)
    # 小道と、はちの巣のおうち
    path = mat(("F3DDB0", "EBC690", "6D7BA4")[t], .95)
    for i in range(9):
        q = P(268 + math.sin(i * .9) * 5, 0, 10 + i * 1.5)
        ball((q.x, 10 + i * 1.5, -.52), .55, path, (1.5, 1.2, .10), detail=2)
    q = P(272, 0, 19)
    skep((q.x, 19, -.5), 3.5, t)
    for x, d, h, r, k in ((204, 24, 3.2, 1.6, 1), (344, 25, 3.4, 1.7, 2), (176, 16, 2.6, 1.3, 3), (366, 17, 2.7, 1.35, 4), (440, 15, 2.8, 1.6, 5), (500, 13, 2.6, 1.5, 6), (410, 26, 4.0, 1.7, 7)):
        q = P(x, 0, d)
        forest_tree((q.x, d, -.55), h, r, t, k, k in (1, 7))
    for i in range(26):                                                          # 庭の花
        g = random.Random(i + 40)
        x, d = g.choice((g.uniform(180, 236), g.uniform(306, 372), g.uniform(420, 540))), g.uniform(9, 13)
        q = P(x, 0, d)
        ball((q.x, d, -.36), .13, mat(("FFFFFF", "FFD84A", "FF9CB4", "FFB24D")[i % 4], .7, glow=(.05, .05, .02)[t]), (1, 1, .7), detail=2)

    # 店: 床板、丸太の柱とはり
    planks(1.7, 6.3, 0, ("DDAE78", "D3A068", "E6BE8C"))
    w, c = mat(wood, .6, .1, bump=.25, scale=8, mix="C68B54"), mat(cut, .6)
    for x in (62, 214, 372):
        p = P(x, 0, 6.2)
        log((p.x, 6.2, 0), (p.x, 6.2, 3.3), .085, w, c)
    log((-3, 6.2, 2.08), (3, 6.2, 2.08), .075, w, c)
    log((-3, 6.2, .95), (3, 6.2, .95), .06, w, c)
    for i in range(3):
        log((-3, 6.24, .18 + i * .27), (3, 6.24, .18 + i * .27), .135, w, c)
    # 左の丸太のかべ
    a, b = P(-6, 0, 5.6).x, P(150, 0, 5.6).x
    box(((a + b) / 2, 5.66, 1.6), (b - a, .08, 3.4), mat(dark, .8), .01)
    for i in range(14):
        log((a - .2, 5.62, .10 + i * .235), (b + .05, 5.62, .10 + i * .235), .122, mat(("DDA76E", "D49B60", "E3B27C")[i % 3], .6, .1, bump=.25, scale=8), c)

    # 奥の台
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat("8DBB72", .6), .015)
    n = 6
    for i in range(n):
        x = c0 + (c1 - c0) * (i + .5) / n
        box((x, 4.94, .43), ((c1 - c0) / n * .84, .03, .70), mat("A5CF88", .6), .012)
        polygon([(math.cos(k / 6 * math.tau + math.pi / 6) * .10, math.sin(k / 6 * math.tau + math.pi / 6) * .10) for k in range(6)], mat("FFD262", .5), .02, (x, 4.925, .45))
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat(pale, .4, .3), .018)
    top = .913
    plate, stump = mat("FFFFFF", .2, .6), mat(wood, .7, bump=.3, scale=10)
    p = P(186, 0, 5.1)
    cylinder((p.x, 5.1, top), .19, .12, stump, .015)
    cylinder((p.x, 5.1, top + .118), .18, .008, c, .003)
    cake((p.x, 5.1, top + .126), .32, "FFF0CC", HONEY, "FFB03A", .42)
    p = P(338, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .14, plate)
    pancakes((p.x, 5.1, z), .32)
    honey_jar((P(214, 0, 5.05).x, 5.05, top), .24, "8DC86E")
    honey_jar((P(364, 0, 5.05).x, 5.05, top), .24, "FF9C8A")

    # ショーケース
    def fill(row, q, i):
        if row == 1:
            cupcake(q, .115, *(("FFD468", "FFF3DC", "F29A1E"), ("FFFFFF", "D7EBC0", "FFC23C"), ("B9DC92", "FFF3DC", "FFE08C"))[i % 3])
        elif i % 3 == 0:
            tart(q, .15, HONEY)
        elif i % 3 == 1:
            cake(q, .145, "FFF0CC", (HONEY, "A9D584")[i // 3 % 2], "FFB03A", .5)
        else:
            macaron(q, .14, ("FFD468", "B9DC92")[i // 3 % 2])
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, "93BF78", wood, "ABD28E", fill, (1.6, 4, 8)[t])
    p = P(66, 0, 4.42)
    skep((p.x, 4.42, 1.2), .30, t)
    for x, s, col in ((96, .30, "FF9C8A"), (120, .26, "8DC86E")):
        honey_jar((P(x, 0, 4.42).x, 4.42, 1.2), s, col, .35)
    p = P(146, 0, 4.42)
    z = stand((p.x, 4.42, 1.198), .12, .08, plate)
    tart((p.x, 4.42, z), .22, HONEY)

    # 左のかべ: 棚のびんと、かんばん
    for y in (118, 74):
        p = P(95, y, 5.42)
        box(p, (.66, .22, .04), mat(pale, .6), .012)
        for j in range(4):
            honey_jar(p + Vector((-.235 + j * .157, -.01, .02)), .155, ("FF9C8A", "8DC86E", "FFF0D0", "7CC0E0")[(j + y // 40) % 4], .4)
    p = P(146, 88, 5.0)
    hexa = lambda r: [(math.cos(k / 6 * math.tau) * r, math.sin(k / 6 * math.tau) * r * .88) for k in range(6)]
    polygon(hexa(.31), mat(dark, .6), .03, p, bevel=.01)
    polygon(hexa(.275), mat("FFC94A", .45, .3), .04, p, bevel=.01)
    text("はちみつ", p + Vector((0, -.05, .055)), .122, mat("6B3A18", .8), .001, FONT + FONTFILE)
    text("カフェ", p + Vector((0, -.05, -.085)), .122, mat("6B3A18", .8), .001, FONT + FONTFILE)
    for x in (-.14, .14):
        tube([p + Vector((x, -.015, .22)), p + Vector((x, -.015, 1.2))], .008, mat("E8D3B0", .8), smooth=False)
    for x, y, d, s, a in ((206, 104, 4.8, .085, 2.7), (398, 34, 4.4, .10, 3.6), (508, 88, 4.2, .085, 2.9), (240, 74, 5.0, .07, .3)):
        bee3(P(x, y, d), s, a)

    # はちの巣の形のランプと、葉のかざり
    vine = mat("7DB868", .7)
    def garland(a, b, sag, n):
        pt = lambda k: a.lerp(b, k) - Vector((0, 0, sag * 4 * k * (1 - k)))
        tube([pt(i / 16) for i in range(17)], .009, vine)
        g = random.Random(n)
        for i in range(n * 3):
            q = pt((i + .5) / n / 3)
            leaf(q, q + Vector((g.uniform(-.07, .07), -.02, g.uniform(-.13, -.05))), .032, mat(("8CCB6E", "73B862", "A8DB80")[i % 3], .6), .1)
            if i % 4 == 1:
                for k in range(5):
                    ball(q + Vector((math.cos(k / 5 * math.tau) * .026, -.05, math.sin(k / 5 * math.tau) * .026)), .026, mat(("FFFFFF", "FFD84A")[i // 4 % 2], .6), (1, .5, 1), detail=2)
                ball(q + Vector((0, -.065, 0)), .016, mat(("FFC23C", "F29A1E")[i // 4 % 2], .5), detail=2)
    garland(P(178, 46, 5.0), P(370, 46, 5.0), .16, 10)
    garland(P(370, 46, 5.0), P(560, 34, 4.5), .15, 10)
    for x, y, d in ((322, 112, 4.8), (436, 98, 4.4)):
        p = P(x, y, d)
        tube([p + Vector((0, 0, .10)), p + Vector((0, 0, 2))], .008, mat("E8D3B0", .8), smooth=False)
        lathe([(0, -.115), (.075, -.11), (.125, -.02), (.125, .03), (.075, .11), (0, .115)], mat("FFD268", .3, .3, glow=(.9, 5, 10)[t]), p, steps=6)
        for z, r in ((-.112, .078), (.0, .132), (.112, .078)):
            tube([p + Vector((math.cos(k / 6 * math.tau) * r, math.sin(k / 6 * math.tau) * r, z)) for k in range(7)], .010, mat(dark, .5), smooth=False)
        point(p - Vector((0, .22, .10)), "FFD084", (1, 9, 16)[t])

    # 右: 緑のカーテン、ひまわり、切り株のテーブル、枝の小鳥
    q0, q1 = P(386, 0, 5.4).x, P(430, 0, 5.4).x
    curtain(q0, q1, .02, 3.2, 5.4, mat("A9D88C", .85, sheen=.4), 4, .045, (1.05, -1))
    p = P(420, 0, 4.5)
    pot((p.x, 4.5, 0), .19, .42, mat("FFF3DC", .5, .3))
    for k in range(3):
        tube([(p.x + math.cos(i / 20 * math.tau) * .196, 4.5 + math.sin(i / 20 * math.tau) * .196, .18 + k * .06) for i in range(20)], .007, mat(HONEY, .5), closed=True)
    bush((p.x, 4.5, .36), .34, .50, ("6DB55E", "82C46C", "5CA552"), 22, .055, 3)
    for i, (dx, dz, r) in enumerate(((-.20, .98, .17), (.17, 1.10, .18), (-.02, .74, .15), (.32, .78, .14), (-.34, .70, .13))):
        sunflower((p.x + dx * .3, 4.46, .36), (p.x + dx, 4.30 - (dz < .9) * .08, dz), r, i)
    trunk = mat("A97850", .9, bump=.9, scale=14, mix="93643F")                    # 店の中までのびた木
    tube([Vector((P(552, 0, 4.9).x, 4.9, -.05)), Vector((P(546, 0, 4.9).x, 4.9, 1.0)), Vector((P(556, 0, 4.9).x, 4.9, 2.6))], .20, trunk)
    br = [Vector((P(548, 0, 4.9).x, 4.86, 1.30)), P(516, 128, 4.7), P(480, 132, 4.6), P(454, 122, 4.5)]
    tube(br, .035, trunk)
    for i in range(22):
        g = random.Random(i)
        k = g.uniform(.2, 2.95)
        q = br[int(k)].lerp(br[int(k) + 1], k % 1)
        leaf(q, q + Vector((g.uniform(-.14, .10), g.uniform(-.10, .02), g.uniform(-.13, .13))), .045, mat(("8CCB6E", "73B862", "A8DB80")[i % 3], .6), .15)
    bird(P(498, 128, 4.55), .20, "7CC4EC")
    bird(P(474, 129, 4.5), .17, "FFC94A", look=1)
    p = P(486, 0, 3.7)
    lathe([(0, 0), (.27, 0), (.24, .06), (.215, .30), (.23, .62), (.27, .70), (0, .70)], trunk, (p.x, 3.7, 0), ripple=.05, waves=9, steps=72)
    cylinder((p.x, 3.7, .69), .31, .05, mat(pale, .5, .2), .02)
    for k in (.10, .17, .24):
        tube([(p.x + math.cos(i / 24 * math.tau) * k, 3.7 + math.sin(i / 24 * math.tau) * k, .741) for i in range(24)], .0035, mat("C99A64", .7), closed=True)
    z = stand((p.x + .10, 3.70, .74), .15, .03, plate)
    pancakes((p.x + .10, 3.70, z), .26)
    honey_jar((p.x - .16, 3.62, .74), .24, "FF9C8A")
    p = P(436, 0, 3.3)
    mushroom((p.x, 3.3, 0), .17, .46)
    p = P(88, 0, 3.3)
    mushroom((p.x, 3.3, 0), .19, .60, "FFB03A")

    sun(((-.35, .55, -.75), (.50, -.80, -.42), (.4, .5, -.8))[t], ("FFF6DC", "FFB35E", "A4B8FF")[t], (3.3, 3.0, .75)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF8E8", "FFE4C4", "FFE0B4")[t], (68, 62, 62)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("F4FFE4", "FFE0B8", "C4D4FF")[t], (34, 30, 34)[t])


# ---- ゆきの おかしやさん -----------------------------------------------------

RED, ICE = "F0606C", "BFE2F4"


def candy_pole(x, y, z0, z1, r, turns):
    """赤と白の、しましまキャンディの柱"""
    cylinder((x, y, z0), r, z1 - z0, mat("FFFFFF", .25, .6), .004)
    n = int(turns * 16)
    tube([(x + math.cos(i / 16 * math.tau) * r * .90, y + math.sin(i / 16 * math.tau) * r * .90, z0 + (z1 - z0) * i / n) for i in range(n + 1)], r * .36, mat(RED, .25, .6))


def cane(base, h, r, turn=0.):
    """ステッキ形のキャンディ"""
    x, y, z = base
    k = h * .20
    pts = [Vector((x, y, z + h * .8 * i / 10)) for i in range(11)] + [Vector((x + (k - math.cos(a) * k) * math.cos(turn), y + (k - math.cos(a) * k) * math.sin(turn), z + h * .8 + math.sin(a) * k)) for a in (math.pi * i / 10 for i in range(1, 11))]
    tube(pts, r, mat("FFFFFF", .25, .6))
    for i in range(1, len(pts) - 1, 2):
        d = (pts[i + 1] - pts[i - 1]).normalized()
        o = add(mesh(lambda bm: bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=r * 1.06, radius2=r * 1.06, depth=h * .045)), mat(RED, .25, .6), pts[i], (d + Vector((.35, 0, 0))).to_track_quat("Z", "Y").to_euler())


def snow_pine(base, h, r, t, seed, snow=True, tiers=4):
    """雪をかぶった、もみの木"""
    x, y, z = base
    green = mat((("7CC2A4", "68B294"), ("8FAE94", "7E9E88"), ("3E6C8C", "355F80"))[t][seed % 2], .9)
    white = mat(("FFFFFF", "FFE6E4", "A9B8E8")[t], .9, glow=(.12, .06, 0)[t])
    cylinder((x, y, z), r * .16, h * .2, mat("A97850", .9))
    for i in range(tiers):
        k = 1 - i / tiers * .72
        z0, th = z + h * (.13 + i * .87 / tiers * .92), h * .87 / tiers * 1.45
        lathe([(0, 0), (r * k * .92, -.02 * h), (r * k, .02 * h), (r * k * .55, th * .5), (0, th)], green, (x, y, z0), ripple=.07, waves=9, steps=72, twist=.4)
        if snow:
            lathe([(r * k * .86, th * .13), (r * k * .80, th * .24), (r * k * .52, th * .56), (0, th * 1.05)], white, (x, y, z0), ripple=.13, waves=7, steps=84)


def snowman(base, s, t):
    x, y, z = base
    w = mat(("FFFFFF", "FFECE8", "B4C2EE")[t], .9, glow=(.10, .05, 0)[t])
    ball((x, y, z + .34 * s), .38 * s, w, (1, 1, .92), detail=4)
    ball((x, y, z + .86 * s), .27 * s, w, detail=4)
    for dx in (-.09, .09):
        ball((x + dx * s, y - .245 * s, z + .92 * s), .034 * s, mat("4A342E", .4), detail=2)
    lathe([(0, 0), (.040, 0), (.018, .10), (0, .17)], mat("FF9A3C", .6), (x, y - .25 * s, z + .84 * s), scale=s, rot=(math.pi / 2, 0, 0), steps=16)
    tube([(x + math.cos(i / 20 * math.tau) * .245 * s, y + math.sin(i / 20 * math.tau) * .245 * s, z + .665 * s) for i in range(20)], .055 * s, mat(RED, .85), closed=True)
    ball((x + .15 * s, y - .28 * s, z + .52 * s), .07 * s, mat(RED, .85), (.8, .5, 1.9))
    cylinder((x, y, z + 1.06 * s), .25 * s, .035 * s, mat("5B7FC4", .7), .01 * s)
    cylinder((x, y, z + 1.08 * s), .165 * s, .20 * s, mat("5B7FC4", .7), .02 * s)
    for k in (-1, 1):
        tube([(x + k * .34 * s, y, z + .46 * s), (x + k * .56 * s, y - .02, z + .70 * s)], .018 * s, mat("8A5F42", .9), smooth=False)


def sweet_house(base, s, t):
    """窓の外の、お菓子の家。クッキーのかべに、お砂糖の雪"""
    x, y, z = base
    cookie, ice = mat(("DD9C62", "D88E60", "9A7898")[t], .8, bump=.2, scale=9), mat(("FFFFFF", "FFEDEA", "BECBF2")[t], .7, glow=(.12, .06, .02)[t])
    w, d, h = 1.5 * s, 1.3 * s, 1.05 * s
    box((x, y, z + h / 2), (w, d, h), cookie, .04 * s)
    polygon([(-w / 2, 0), (w / 2, 0), (0, .95 * s)], cookie, d * .96, (x, y + d * .48, z + h - .01))
    for k in (-1, 1):                                                            # 屋根（厚い雪）
        a = math.atan2(.95 * s, w / 2)
        L = math.hypot(.95 * s, w / 2) + .30 * s
        c = Vector((x + k * (w / 4 + .06 * s), y, z + h + .42 * s))
        box(c, (L, d + .34 * s, .17 * s), ice, .08 * s, (0, k * a, 0))
    for i in range(9):                                                           # ふちから垂れたお砂糖と、キャンディ
        u = i / 8 * 2 - 1
        px, pz = x + u * (w / 2 + .14 * s), z + h + .93 * s - abs(u) * 1.10 * s
        ball((px, y - d / 2 - .14 * s, pz), .085 * s, ice, (1, .8, 1.35), detail=2)
        if i % 2:
            ball((px * 1. , y - d / 2 - .20 * s, pz + .02 * s), .060 * s, mat((RED, "FFD25A", "7CC8EC", "9AD88C")[i // 2 % 4], .25, .7), detail=2)
    pane = mat("FFE29A", glow=(1.2, 5, 11)[t])
    for dx in (-.44, .44):
        box((x + dx * s, y - d / 2 - .01, z + .58 * s), (.32 * s, .05, .34 * s), ice, .02)
        box((x + dx * s, y - d / 2 - .03, z + .58 * s), (.25 * s, .05, .27 * s), pane, .01)
        for q in ((.25, .02), (.02, .27)):
            box((x + dx * s, y - d / 2 - .06, z + .58 * s), (q[0] * s, .02, q[1] * s), ice, 0)
    ball((x, y - d / 2, z + h + .30 * s), .13 * s, pane, (1, .3, 1))
    box((x, y - d / 2 - .02, z + .33 * s), (.36 * s, .06, .66 * s), mat("8C5438", .6, .3), .04 * s)
    ball((x + .11 * s, y - d / 2 - .07, z + .32 * s), .03 * s, mat("FFD25A", .3, .5), detail=2)
    tube([(x + math.cos(i / 20 * math.tau) * .13 * s, y - d / 2 - .07, z + .50 * s + math.sin(i / 20 * math.tau) * .0) for i in range(2)], .01, ice)
    for k in (-1, 1):
        cane((x + k * .92 * s, y - d / 2 - .1 * s, z), 1.0 * s, .055 * s, 0 if k < 0 else math.pi)
    box((x + .46 * s, y + .1 * s, z + h + .92 * s), (.24 * s, .24 * s, .62 * s), mat(RED, .8), .02)
    box((x + .46 * s, y + .1 * s, z + h + 1.26 * s), (.32 * s, .32 * s, .12 * s), ice, .05 * s)


def snowflake(p, r, m, w=.010):
    """雪の結晶（xz 平面）"""
    p = Vector(p)
    for k in range(6):
        a = k / 6 * math.tau + math.pi / 6
        u, v = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        tube([p, p + u * r], w, m, smooth=False)
        for q, l in ((.52, .30), (.78, .20)):
            for sgn in (-1, 1):
                tube([p + u * r * q, p + u * r * (q + l * .7) + v * r * l * sgn], w * .85, m, smooth=False)


def snow_globe(loc, s, color=RED):
    x, y, z = loc
    lathe([(0, 0), (.34, 0), (.36, .03), (.30, .20), (.26, .22), (0, .22)], mat(color, .4, .5), loc, scale=s)
    ball((x, y, z + .30 * s), .25 * s, mat("FFFFFF", .8, glow=.2), (1, 1, .45), detail=3)
    lathe([(0, 0), (.13, 0), (.07, .14), (.10, .14), (.04, .27), (.06, .27), (0, .42)], mat("62B48C", .7), (x, y, z + .36 * s), scale=s, steps=24)
    ball((x, y, z + .50 * s), .32 * s, mat("EAF8FF", glass=True), detail=4)


def cocoa(loc, s, color="FFFFFF"):
    """ココア。マシュマロをうかべる"""
    x, y, z = loc
    m = mat(color, .3, .5)
    lathe([(0, 0), (.22, 0), (.27, .05), (.29, .40), (.26, .40), (.25, .34), (0, .34)], m, loc, scale=s)
    cylinder((x, y, z + .335 * s), .25 * s, .03 * s, mat("7A4A34", .3, .4), .004)
    tube([(x + (.27 + math.sin(a) * .15) * s, y, z + (.22 + math.cos(a) * .12) * s) for a in (math.pi * i / 8 for i in range(9))], .030 * s, m)
    for i, (dx, dy) in enumerate(((-.09, -.06), (.08, -.09), (.0, .08), (.11, .06))):
        cylinder((x + dx * s, y + dy * s, z + .35 * s), .062 * s, .075 * s, mat(("FFFFFF", "FFD5DE")[i % 2], .8), .02 * s)
    ball((x - .10 * s, y - .28 * s, z + .20 * s), .055 * s, mat(RED, .5), (1, .3, 1), detail=2)
    ball((x - .03 * s, y - .28 * s, z + .20 * s), .055 * s, mat(RED, .5), (1, .3, 1), detail=2)


def present(loc, s, color, ribbon="FFFFFF"):
    x, y, z = loc
    box((x, y, z + .5 * s), (s, s, s), mat(color, .6), .03 * s)
    r = mat(ribbon, .4, .3)
    box((x, y, z + .5 * s), (s * .2, s * 1.03, s * 1.03), r, .01 * s)
    box((x, y, z + .5 * s), (s * 1.03, s * .2, s * 1.03), r, .01 * s)
    for k in (-1, 1):
        ball((x + k * .2 * s, y, z + 1.12 * s), .19 * s, r, (1.2, .6, .7), (0, k * .5, 0))


def snow(t):
    white, wood = "FBFDFF", "D9A270"
    world(*(("7CC4F2", "F2FAFF", 1.), ("8E84D0", "FFC9C0", .85), ("141C52", "3F5AA8", .60))[t])
    ground = mat(("F6FBFF", "FFE2DC", "8C9EDC")[t], .95, mix=("E4F2FC", "F6CFD2", "7C90D2")[t], scale=.5)
    box((0, 64, -.55), (300, 116, .1), ground, 0)
    for x, d, r in ((60, 92, 17), (196, 100, 14), (336, 92, 14), (500, 88, 18)):   # 雪の丘
        q = P(x, 140, d)
        ball((q.x, d, -3), r, mat(("E9F5FD", "FBD3D2", "7084CC")[t], .95), (1.7, 1, .52), detail=4)
    for i, x in enumerate((168, 184, 214, 232, 318, 340, 362, 402, 420, 470, 492, 516, 538)):   # 遠くの森
        d = 46 + i * 7 % 18
        q = P(x, 0, d)
        snow_pine((q.x, d, -.3), 4.6 + i * 5 % 3, 1.7, t, i, tiers=3)
    if t == EVENING:
        ball(P(312, 92, 170), 6, mat("FFD9A0", glow=5), detail=4)
    if t == NIGHT:
        stars(120, 150, y1=110)
        for i, (c, h) in enumerate((("6FF0C4", 30), ("86C8FF", 24), ("C79BFF", 20))):   # オーロラ
            vs, fs, n = [], [], 60
            for j in range(n + 1):
                x, y0 = 120 + j * 8, 62 - i * 17 + math.sin(j * .16 + i * 1.3) * 13
                a, b = P(x, y0, 140 + i), P(x + 6, y0 - h - math.sin(j * .4) * 5, 140 + i)
                vs += [a, a.lerp(b, .35), b]
                if j:
                    k = j * 3
                    fs += [(k - 3, k - 2, k + 1, k), (k - 2, k - 1, k + 2, k + 1)]
            me = bpy.data.meshes.new("aurora")
            me.from_pydata([tuple(v) for v in vs], [], fs)
            add(me, mat(c, glow=1.3, alpha=.34))
        ball(P(476, 36, 140), 4.4, mat("FFF6DC", glow=6), detail=4)
    q = P(338, 0, 17)                                                            # 奥のケーキに隠れない、右の窓に
    sweet_house((q.x, 17, -.5), 1.22, t)
    for i in range(9):                                                           # 家までの小道
        q = P(332 + math.sin(i * .9) * 5, 0, 9 + i * .8)
        ball((q.x, 9 + i * .8, -.53), .42, mat(("D3E6F6", "EDBFC8", "6A7EC8")[t], .95), (1.5, 1.1, .10), detail=2)
    for x, d, h, r, k in ((190, 20, 3.4, 1.3, 1), (256, 22, 4.4, 1.6, 2), (162, 13, 2.6, 1.05, 3), (404, 17, 3.2, 1.2, 4), (512, 13, 2.8, 1.1, 5), (440, 21, 4.2, 1.5, 6)):
        q = P(x, 0, d)
        snow_pine((q.x, d, -.55), h, r, t, k)
    q = P(218, 0, 10.5)
    snowman((q.x, 10.5, -.5), 1.1, t)
    g = random.Random(8)
    flake = mat("FFFFFF", .9, glow=(.55, .4, .8)[t])
    for _ in range(120):                                                         # ふる雪
        d = g.uniform(7.2, 26)
        ball(P(g.uniform(150, 548), g.uniform(-6, 178), d), g.uniform(.016, .040) * d / 9, flake, detail=1)

    # 店: 床、白い窓わく、しましまの柱
    planks(1.7, 6.3, 0, ("E8C9A6", "DDB88E", "F0D8BA"))
    frame, sill = mat(white, .35, .4), mat("FFFFFF", .8, glow=(.05, .03, 0)[t])
    box((0, 6.2, 2.62), (6.4, .16, .14), frame, .02)
    box((0, 6.2, .90), (6.4, .20, .10), frame, .02)
    box((0, 6.24, .43), (6.4, .10, .86), mat("DCEFF9", .7), .01)
    for x in (248, 310, 436, 492):                                               # 細いさん
        box((P(x, 0, 6.2).x, 6.2, 1.75), (.045, .08, 1.72), frame, .012)
    box((0, 6.2, 2.02), (6.4, .07, .04), frame, .01)
    box((0, 6.2, 1.46), (6.4, .07, .04), frame, .01)
    for i in range(30):                                                          # 窓の下に積もった雪
        x = P(172 + i * 13, 0, 6.0).x
        ball((x, 6.12, .955), .115 + (i * 37 % 10) * .004, sill, (1.3, .7, .42), detail=2)
    for x in (186, 372):
        p = P(x, 0, 6.0)
        candy_pole(p.x, 6.0, 0, 2.7, .075, 13)
    # 左のかべ: 水色の板と、白い腰板
    a, b = P(-10, 0, 5.7).x, P(160, 0, 5.7).x
    box(((a + b) / 2, 5.75, 1.65), (b - a, .06, 3.3), mat("BFDFF0", .75), .01)
    for i in range(14):
        box((a + (b - a) * (i + .5) / 14, 5.715, 1.65), ((b - a) / 14 - .012, .02, 3.3), mat(("CBE6F5", "C2E0F1")[i % 2], .75), .006)
    p = P(163, 0, 5.62)
    candy_pole(p.x, 5.62, 0, 3.2, .055, 18)

    # 奥の台
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat("9FCDE6", .5), .015)
    n = 5
    for i in range(n):
        x = c0 + (c1 - c0) * (i + .5) / n
        box((x, 4.94, .43), ((c1 - c0) / n * .84, .03, .70), mat("C9E6F5", .5), .012)
        snowflake((x, 4.915, .44), .12, mat("FFFFFF", .4, .3), .009)
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat("FFFFFF", .25, .5), .018)
    top = .913
    plate = mat("FFFFFF", .2, .6)
    p = P(206, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .16, mat(RED, .3, .5))
    cake((p.x, 5.1, z), .32, "FFFFFF", "CFEAF8", RED, .42)
    p = P(338, 0, 5.1)                                                           # 雪だるまのマカロンの塔
    z = stand((p.x, 5.1, top), .17, .10, plate)
    for ring, (r, k) in enumerate(((.115, 7), (.075, 5), (.0, 1))):
        for i in range(k):
            v = i / k * math.tau + ring
            macaron((p.x + math.cos(v) * r, 5.1 + math.sin(v) * r, z + ring * .075), .115, ("FFFFFF", "BFE2F4", "F88C96")[(i + ring) % 3])
    snow_globe((P(238, 0, 5.05).x, 5.05, top), .26)
    present((P(306, 0, 5.0).x, 5.0, top), .11, "BFE2F4", RED)

    # ショーケース
    def fill(row, q, i):
        if row == 1:
            cupcake(q, .115, *(("FFFFFF", "F88C96", RED), ("CFEAF8", "FFFFFF", "FFFFFF"), ("F9B4BC", "DDF0FA", RED))[i % 3])
        elif i % 3 == 0:
            tart(q, .15, RED)
        elif i % 3 == 1:
            cake(q, .145, "FFFFFF", ("CFEAF8", "F88C96")[i // 3 % 2], RED, .5)
        else:
            macaron(q, .14, ("BFE2F4", "FFFFFF")[i // 3 % 2], "F88C96")
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, "8FC4E2", white, "BFE0F1", fill, (1.6, 4, 8)[t])
    for i in range(16):                                                          # ケースの上に積もった雪
        x = P(-16 + i * 12, 0, 4.2).x
        ball((x, 4.15, 1.195), .055 + (i * 53 % 10) * .003, sill, (1.3, .8, .5), detail=2)
    snow_globe((P(66, 0, 4.42).x, 4.42, 1.2), .40, "7CB4DC")
    present((P(104, 0, 4.42).x, 4.42, 1.2), .17, RED)
    present((P(126, 0, 4.40).x, 4.40, 1.2), .12, "FFE08C", RED)
    p = P(146, 0, 4.42)
    for k in range(3):
        cane((p.x + (k - 1) * .045, 4.42 + k * .01, 1.2), .17 + k * .02, .011, (math.pi, .6, 0)[k])

    # 左のかべ: 棚と、かんばん
    for y in (118, 74):
        p = P(95, y, 5.42)
        box(p, (.66, .22, .04), mat(white, .4, .3), .012)
        for i in range(7):
            ball(p + Vector((-.30 + i * .10, -.09, .012)), .034, sill, (1.5, .7, .6), detail=2)
        for j in range(4):
            q = p + Vector((-.235 + j * .157, -.01, .02))
            if (j + y // 40) % 3 == 0:
                snow_globe(q, .19, (RED, "7CB4DC")[j % 2])
            elif (j + y // 40) % 3 == 1:
                present(q, .11, ("9AD0C0", "F88C96", "BFE2F4", "FFE08C")[j], ("FFFFFF", "FFFFFF", RED, RED)[j])
            else:
                cocoa(q, .22, (RED, "FFFFFF")[j % 2])
    p = P(144, 88, 5.0)
    polygon([(math.cos(k / 40 * math.tau) * .33, math.sin(k / 40 * math.tau) * .27) for k in range(40)], mat(RED, .5, .3), .03, p, bevel=.008)
    polygon([(math.cos(k / 40 * math.tau) * .295, math.sin(k / 40 * math.tau) * .235) for k in range(40)], mat("FFFFFF", .5, .3), .04, p, bevel=.008)
    text("ゆきの", p + Vector((0, -.05, .062)), .115, mat("3F7FB4", .8), .001, FONT + FONTFILE)
    text("おかしや", p + Vector((0, -.05, -.070)), .115, mat(RED, .8), .001, FONT + FONTFILE)
    for i in range(9):
        v = math.pi * (.12 + .76 * i / 8)
        ball(p + Vector((math.cos(v) * .32, -.03, math.sin(v) * .265)), .055, sill, (1.2, .6, .7), detail=2)
    for x in (-.15, .15):
        tube([p + Vector((x, -.015, .22)), p + Vector((x, -.015, 1.2))], .008, mat("FFFFFF", .8), smooth=False)

    # もみの枝のかざり、赤い実、あかり
    def garland(a, b, sag, n):
        pt = lambda k: a.lerp(b, k) - Vector((0, 0, sag * 4 * k * (1 - k)))
        g = random.Random(n)
        for i in range(n * 9):
            q = pt((i + .5) / n / 9)
            leaf(q, q + Vector((g.uniform(-.09, .09), g.uniform(-.06, 0), g.uniform(-.10, .06))), .018, mat(("5FAE8C", "74BE9C", "519E7E")[i % 3], .7), .1)
        for i in range(n * 2):
            q = pt((i + .5) / n / 2) + Vector((0, -.06, -.03))
            if i % 2:
                ball(q, .030, mat("FFE7A8", glow=(2.5, 12, 26)[t]), detail=2)
            else:
                ball(q, .036, mat((RED, "FFFFFF")[i // 2 % 2], .25, .7), detail=3)
    garland(P(186, 44, 5.0), P(372, 44, 5.0), .16, 8)
    garland(P(372, 44, 5.0), P(560, 32, 4.5), .15, 8)
    for x, y, d in ((252, 96, 4.8), (412, 100, 4.6)):                            # 星のランプ
        p = P(x, y, d)
        tube([p + Vector((0, 0, .10)), p + Vector((0, 0, 2))], .008, mat("FFFFFF", .8), smooth=False)
        polygon(star_shape(.165, .55), mat("FFE08C", .3, .3, glow=(.9, 5, 10)[t]), .07, p + Vector((0, .035, 0)), bevel=.012)
        point(p - Vector((0, .22, .10)), "FFD69A", (1, 9, 16)[t])
    for x, y, d, r in ((214, 82, 4.8, .10), (330, 84, 4.6, .11), (520, 74, 4.3, .10), (290, 70, 4.9, .07)):   # つるした雪の結晶
        p = P(x, y, d)
        tube([p, p + Vector((0, 0, 1.6))], .003, mat("FFFFFF", .8), smooth=False)
        snowflake(p, r, mat("FFFFFF", .3, .5, glow=(.15, .1, .1)[t]), .010)

    # 右: 白いカーテン、かざったもみの木、ココアのテーブル
    curtain(P(386, 0, 5.4).x, P(424, 0, 5.4).x, .02, 3.2, 5.4, mat("F88C96", .85, sheen=.4), 4, .045, (1.05, -1))
    p = P(478, 0, 4.5)
    pot((p.x, 4.5, 0), .20, .34, mat(RED, .4, .4))
    snow_pine((p.x, 4.5, .20), 1.42, .46, DAY, 2, snow=False, tiers=4)
    g = random.Random(12)
    for i in range(34):
        k = g.uniform(.06, .86)
        v, r = g.uniform(math.pi * 1.02, math.pi * 1.98), (.46 * (1 - k * .80)) * 1.0
        q = Vector((p.x + math.cos(v) * r, 4.5 + math.sin(v) * r, .20 + .20 + k * 1.14))
        if i % 3 == 2:
            ball(q, .026, mat("FFE7A8", glow=(2.5, 12, 24)[t]), detail=2)
        else:
            ball(q, .044, mat((RED, "FFFFFF", "FFD25A", "7CC8EC")[i % 4], .25, .7), detail=3)
    polygon(star_shape(.12, .52), mat("FFD25A", .3, .4, glow=(.6, 2.5, 5)[t]), .04, (p.x, 4.48, 1.72), bevel=.008)
    present((P(436, 0, 4.1).x, 4.1, 0), .26, "9AD0C0")
    present((P(470, 0, 4.0).x, 4.0, 0), .22, "FFE08C", RED)
    p = P(534, 0, 3.6)
    round_table((p.x, 3.7, 0), .30, .74, white, "8FC4E2")
    cocoa((p.x - .13, 3.62, .74), .36, RED)
    z = stand((p.x + .12, 3.72, .74), .15, .05, plate)
    cake((p.x + .12, 3.72, z), .22, "FFFFFF", "CFEAF8", RED, .5)
    stool((P(446, 0, 3.3).x, 3.3, 0), .17, .50, "F88C96", wood)
    stool((P(88, 0, 3.3).x, 3.3, 0), .18, .56, "BFE2F4", wood)

    sun(((-.35, .55, -.75), (.50, -.80, -.42), (.4, .5, -.8))[t], ("FFFAF0", "FFB37E", "A4B8FF")[t], (2.7, 2.8, .75)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF6EC", "FFE0CC", "FFE0BC")[t], (62, 60, 62)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("EEF8FF", "FFDCC8", "C4D4FF")[t], (32, 30, 34)[t])


# ---- ショコラ工房 -------------------------------------------------------------

CHOCO, MILK, ROSE, DEEP = "6E3B26", "9A5C3C", "F48BA0", "4E2718"


def glossy(color=CHOCO):
    """つやつやのチョコ"""
    return mat(color, .16, 1.)


def heart_shape(r, n=56, soft=3):
    """ハートの輪郭（中心はまん中あたり）。r = 幅の半分。先とくぼみは、まわりとならして丸くする"""
    pts = []
    for i in range(n):
        a = i / n * math.tau
        pts.append((r * math.sin(a) ** 3, r * (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a)) / 16 + r * .10))
    run = [0]
    for i in range(n):                                                           # 等間隔に並べ直す
        run.append(run[-1] + math.dist(pts[i], pts[(i + 1) % n]))
    even, j = [], 0
    for i in range(n):
        v = run[-1] * i / n
        while run[j + 1] < v:
            j += 1
        k = (v - run[j]) / max(run[j + 1] - run[j], 1e-6)
        even.append(tuple(pts[j][q] * (1 - k) + pts[(j + 1) % n][q] * k for q in (0, 1)))
    for _ in range(soft):
        even = [tuple((even[i - 1][q] + even[i][q] * 2 + even[(i + 1) % n][q]) / 4 for q in (0, 1)) for i in range(n)]
    return even[::-1]


def heart(p, r, m, thick=None, bevel=None):
    """ぷっくりしたハート（xz 平面）。thick = 平らな厚み、bevel = ふくらみ"""
    t, puffy = r * .15 if thick is None else thick / 2, r * .32 if bevel is None else bevel
    out, vs, fs, rows = heart_shape(r), [], [], []
    n = len(out)
    for side in (-1, 1):
        for i in range(9):
            a = i / 8 * math.pi / 2
            k, y = math.sin(a), side * (t + puffy * math.cos(a))
            rows.append([(x * k, y, z * k + r * .02 * (1 - k)) for x, z in out])
    rows = rows[:9] + rows[9:][::-1]
    for row in rows:
        vs += row
    for j in range(len(rows) - 1):
        for i in range(n):
            fs.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    me = bpy.data.meshes.new("h")
    me.from_pydata(vs, [], fs)
    return add(me, m, p)


def wall_with_heart(x0, x1, z0, z1, y, center, r, m):
    """ハートの形に穴のあいた壁"""
    c = bpy.data.curves.new("w", "CURVE")
    c.dimensions, c.fill_mode, c.extrude = "2D", "BOTH", .06
    for pts in ([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], [(center[0] + a, center[1] + b) for a, b in heart_shape(r)]):
        s = c.splines.new("POLY")
        s.points.add(len(pts) - 1)
        for q, (x, z) in zip(s.points, pts):
            q.co = (x, z, 0, 1)
        s.use_cyclic_u = True
    return add(c, m, (0, y, 0), (math.pi / 2, 0, 0))


def blocks(x0, x1, z0, z1, y, cols, rows, color=CHOCO, gap=.012, depth=.05):
    """板チョコのマス"""
    w, h = (x1 - x0) / cols, (z1 - z0) / rows
    box(((x0 + x1) / 2, y + .01, (z0 + z1) / 2), (x1 - x0, .04, z1 - z0), glossy(DEEP if color == CHOCO else color), .006)
    for i in range(cols):
        for j in range(rows):
            box((x0 + w * (i + .5), y - depth * .3, z0 + h * (j + .5)), (w - gap, depth, h - gap), glossy(color), min(w, h) * .16)


def choco_bar(loc, s, paper=ROSE, color=CHOCO, lean=-.22):
    """包み紙から顔を出した板チョコ。棚に立てかける"""
    x, y, z = loc
    e = bpy.data.objects.new("e", None)
    bpy.context.scene.collection.objects.link(e)
    first = set(bpy.context.scene.collection.objects)
    w, h = .52 * s, 1. * s
    blocks(-w / 2, w / 2, h * .42, h, 0, 3, 3, color, .02 * s, .10 * s)
    foil = mat("FFE9B8", .3, .4, metal=.5)
    box((0, -.005 * s, h * .43), (w * 1.05, .125 * s, .10 * s), foil, .02 * s)
    box((0, -.01 * s, h * .21), (w * 1.09, .14 * s, h * .42), mat(paper, .5, .3), .03 * s)
    heart((0, -.085 * s, h * .22), .115 * s, mat("FFFFFF", .5, .3), .01 * s, .02 * s)
    for o in set(bpy.context.scene.collection.objects) - first:
        o.parent = e
    e.location, e.rotation_euler = (x, y, z), (lean, 0, 0)


def truffle(loc, s, color=CHOCO, line="FFD3DA"):
    """紙カップに入った、まるいチョコ"""
    x, y, z = loc
    lathe([(0, 0), (.36, 0), (.46, .30), (.42, .30), (0, .10)], mat("FFF1E2", .8), loc, scale=s, ripple=.05, waves=16, steps=80)
    ball((x, y, z + .42 * s), .40 * s, glossy(color), (1, 1, .86))
    for k in (-.5, 0, .5):
        pts = [Vector((x + math.sin(a) * .40 * s * math.cos(k * .8), y - .10 * s + k * .30 * s, z + .43 * s + math.cos(a) * .355 * s * math.cos(k * .8))) for a in (i / 8 * 2.2 - 1.1 for i in range(9))]
        tube(pts, .030 * s, mat(line, .4, .3))


def heart_box(loc, s, color=ROSE, turn=0.):
    """ふたを立てかけた、ハートの箱"""
    x, y, z = loc
    heart((x, y + .12 * s, z + .44 * s), .46 * s, mat(color, .4, .4), .07 * s, .035 * s)
    heart((x, y + .06 * s, z + .44 * s), .37 * s, mat("FFFFFF", .5, .3), .01 * s, .02 * s)
    heart((x, y + .04 * s, z + .44 * s), .26 * s, mat(color, .4, .4), .01 * s, .02 * s)
    for i in range(3):
        truffle((x + (i - 1) * .30 * s, y - .20 * s, z), .30 * s, (CHOCO, MILK, "FFF0DC")[i], ("FFD3DA", "FFFFFF", ROSE)[i])


def fountain(loc, s, t):
    """チョコの泉。3 段の皿から、幕のように流れ落ちる"""
    x, y, z = loc
    metal, choc = mat("F6D79A", .22, .4, metal=.7), mat(CHOCO, .10, 1., bump=.04, scale=9)
    cylinder((x, y, z), .40 * s, .10 * s, metal, .03 * s)
    lathe([(0, .10), (.62, .10), (.80, .20), (.84, .34), (.78, .34), (.74, .24), (0, .24)], metal, loc, scale=s, steps=72)
    cylinder((x, y, z + .20 * s), .755 * s, .09 * s, choc, .02 * s)
    cylinder((x, y, z + .2 * s), .10 * s, 1.75 * s, metal, .01)
    tiers = ((.60, .98), (.42, 1.52), (.24, 1.98))
    for i, (r, h) in enumerate(tiers):
        lathe([(0, h - .20), (r * .30, h - .19), (r * .75, h - .11), (r, h + .02), (r * 1.02, h + .05), (r * .94, h + .05), (0, h - .02)], metal, loc, scale=s, steps=72)
        cylinder((x, y, z + (h + .02) * s), r * .93 * s, .035 * s, choc, .01 * s)
        low = .28 if i == 0 else tiers[i - 1][1] + .05
        count = 13 - i * 3
        for k in range(count):                                                   # 皿のふちから、すじになって下の段まで落ちる
            a = (k + (i % 2) * .5) / count * math.tau
            thick = math.tau * r / count * (.20, .27, .17, .24)[k * 5 % 4]
            pts = [Vector((x + math.cos(a) * q * s, y + math.sin(a) * q * s, z + v * s)) for q, v in ((r * .80, h + .06), (r * .98, h + .075), (r * 1.06, h + .03), (r * 1.08, h - .10), (r * 1.09, (h + low) / 2), (r * 1.10, low))]
            tube(pts, thick * s, choc)
            ball(pts[-1], thick * 1.7 * s, choc, (1, 1, .4), detail=2)
            ball(pts[1], thick * 1.5 * s, choc, (1, 1, .5), detail=2)
    cylinder((x, y, z + 1.95 * s), .045 * s, .22 * s, metal, .01)
    heart((x, y, z + 2.32 * s), .15 * s, mat("F2C76A", .22, .4, metal=.6))


def drips(x0, x1, z, y, t, seed=0, long=.62):
    """天井からとろりとたれるチョコ。まとまりごとに長さを変え、つなぎ目は丸くえぐる"""
    g = random.Random(seed)
    m = mat(CHOCO, .12, 1.)
    vs, fs, n = [], [], int((x1 - x0) / .012)
    peaks, x = [], x0 - .1
    while x < x1 + .2:
        w = g.uniform(.085, .15)
        peaks.append((x + w, w, long * g.choice((.28, .45, .62, .80, 1.)) * g.uniform(.85, 1.1)))
        x += w * 2 + .035
    low = lambda x: max([.10] + [.10 + (L - w * .9) + w * .9 * math.sqrt(max(0, 1 - ((x - c) / w) ** 2)) if abs(x - c) < w * .985 else .10 + max(0, .05 - abs(abs(x - c) - w)) for c, w, L in peaks])
    rows = 14
    for i in range(n + 1):
        x = x0 + (x1 - x0) * i / n
        L = low(x)
        near = min(peaks, key=lambda p: abs(p[0] - x))
        round_ = math.sqrt(max(0, 1 - min(1, abs(x - near[0]) / near[1]) ** 2))
        for j in range(rows + 1):
            k = j / rows
            belly = .030 + .055 * round_ * (.55 + .75 * k ** 2) * math.sqrt(max(0, 1 - max(0, (k - .80) / .20) ** 2)) - (0 if k < 1 else .03)
            vs.append((x, y - belly, z + .35 - (L + .35) * k))
            if i and j:
                a = i * (rows + 1) + j
                fs.append((a - rows - 2, a - 1, a, a - rows - 1))
    me = bpy.data.meshes.new("drip")
    me.from_pydata(vs, [], fs)
    add(me, m)


def chocolat(t):
    cream, gold = "FFF6EC", mat("F2C76A", .28, .3, metal=.5)
    world(*(("86CBF4", "FFF1F2", 1.), ("A184CE", "FFC2B4", .85), ("1A1C56", "5A4C9C", .60))[t])
    # 窓の外: 丘と、ハートの形の木
    box((0, 64, -.55), (300, 116, .1), mat(("B9E2A0", "DDB08E", "4C5C92")[t], .95), 0)
    for x, d, r in ((180, 80, 15), (270, 92, 15), (360, 84, 15)):
        q = P(x, 140, d)
        ball((q.x, d, -4), r, mat(("C6E8AC", "E2B898", "56669E")[t], .95), (1.6, 1, .60), detail=4)
    cloud = mat(("FFFFFF", "FFDCD2", "7A7CC0")[t], .9, glow=(.35, .25, .05)[t])
    for x, y, d, r in ((236, 52, 80, 4.4), (322, 40, 90, 5), (296, 82, 90, 3.6))[:1 if t == NIGHT else 3]:
        puff(P(x, y, d), r, cloud, 9, .5, seed=int(x), spread=1.5)
    for x, y, d, r, c in ((226, 112, 20, .95, 0), (330, 108, 19, 1.0, 1), (306, 120, 27, 1.0, 2), (250, 121, 30, 1.0, 1)):
        q = P(x, y, d)
        tube([(q.x, d, -.6), (q.x, d, q.z)], .09, mat("A97850", .9), smooth=False)
        heart((q.x, d, q.z + r * .4), r, mat((("F8A2B6", "FF8AA2", "FFC0CC"), ("E07F92", "D06C86", "E79AA4"), ("A87CC0", "B884C0", "9478C4"))[t][c], .95, sheen=.5, bump=.5, scale=5, glow=(0, .06, .30)[t]), r * .4, r * .22)
    if t == EVENING:
        ball(P(306, 98, 170), 6, mat("FFDDA0", glow=5), detail=4)
    if t == NIGHT:
        stars(60, 150, 200, 360, 10, 120)
        ball(P(302, 74, 140), 3.8, mat("FFF3CE", glow=6), detail=4)

    # 店: 市松の床、ピンクの壁、板チョコの腰板
    for j in range(12):
        for i in range(17):
            box(((i - 8) * .40, 1.6 + j * .40, -.03), (.394, .394, .06), mat("FBE6D6" if (i + j) % 2 else "C98C68", .22, .5), .010)
    wall = mat("FFD5DC", .8)
    c = P(274, 95, 6.2)
    win = .69
    wall_with_heart(-3.4, 3.4, .9, 3.6, 6.2, (c.x, c.z), win, wall)
    for i in range(23):                                                          # うすいたてじま
        x = -3.4 + (i + .5) * .30
        if abs(x - c.x) > win + .10 and i % 2:
            box((x, 6.13, 2.2), (.15, .012, 2.7), mat("FFE4E8", .8), 0)
    ring = [Vector((c.x + a, 6.10, c.z + b)) for a, b in heart_shape(win * 1.03, 72)]
    tube(ring + ring[:1], .062, mat(cream, .3, .5), smooth=False)
    ring = [Vector((c.x + a, 6.05, c.z + b)) for a, b in heart_shape(win * 1.10, 72)]
    for i in range(0, 72, 3):
        ball(ring[i], .030, mat(CHOCO, .15, 1.), detail=2)
    box((c.x, 6.16, c.z - .02), (.035, .05, win * 1.75), mat(cream, .3, .5), .01)
    box((c.x, 6.16, c.z + .14), (win * 1.86, .05, .035), mat(cream, .3, .5), .01)
    blocks(-3.4, 3.4, .0, .96, 6.10, 22, 3)
    box((0, 6.08, .99), (6.8, .14, .07), mat(cream, .35, .4), .02)
    # 左の壁
    a, b = P(-10, 0, 5.7).x, P(160, 0, 5.7).x
    box(((a + b) / 2, 5.75, 2.2), (b - a, .06, 2.7), mat("FFCBD4", .8), .01)
    for i in range(0, 9, 2):
        box((a + (b - a) * (i + .5) / 9, 5.715, 2.2), ((b - a) / 9, .012, 2.7), mat("FFDCE1", .8), 0)
    blocks(a, b, .0, .96, 5.70, 7, 3)
    p = P(163, 0, 5.62)
    cylinder((p.x, 5.62, 0), .052, 3.4, mat(cream, .3, .5), .01)

    # 奥の台
    c0, c1 = P(150, 0, 5.2).x, P(372, 0, 5.2).x
    box(((c0 + c1) / 2, 5.2, .43), (c1 - c0, .50, .86), mat("E98FA2", .5), .015)
    n = 5
    for i in range(n):
        x = c0 + (c1 - c0) * (i + .5) / n
        box((x, 4.94, .43), ((c1 - c0) / n * .84, .03, .70), mat("F7B3C0", .5), .012)
        heart((x, 4.915, .45), .12, mat(cream, .4, .4), .01, .02)
    box(((c0 + c1) / 2, 5.18, .885), (c1 - c0 + .06, .60, .055), mat(cream, .25, .5), .018)
    top = .913
    plate = mat("FFFFFF", .2, .6)
    p = P(190, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .16, gold)
    cake((p.x, 5.1, z), .32, MILK, CHOCO, "E8323C", .42)
    p = P(346, 0, 5.1)
    z = stand((p.x, 5.1, top), .20, .10, plate)
    for ring_, (r, k) in enumerate(((.13, 7), (.075, 4), (.0, 1))):                # トリュフの塔
        for i in range(k):
            v = i / k * math.tau + ring_
            truffle((p.x + math.cos(v) * r, 5.1 + math.sin(v) * r, z + ring_ * .085), .125, (CHOCO, "FFF0DC", MILK)[(i + ring_) % 3], ("FFD3DA", ROSE, "FFFFFF")[(i + ring_) % 3])

    # ショーケース
    def fill(row, q, i):
        if row == 1:
            cupcake(q, .115, *((MILK, "FFD9DF", "E8323C"), (ROSE, MILK, CHOCO), ("FFF3DC", MILK, "F2C76A"))[i % 3])
        elif i % 3 == 0:
            truffle(q, .15, (CHOCO, MILK)[i // 3 % 2])
        elif i % 3 == 1:
            cake(q, .145, (MILK, CREAM)[i // 3 % 2], (CHOCO, "E98FA2")[i // 3 % 2], "E8323C", .5)
        else:
            macaron(q, .14, (MILK, "F7A8BC")[i // 3 % 2], (CREAM, CHOCO)[i // 3 % 2])
    display_case(P(-20, 0, 4.4).x, P(160, 0, 4.4).x, 4.4, .55, "7A4530", "F2C76A", "9A5C3C", fill, (1.6, 4, 8)[t])
    heart_box((P(66, 0, 4.42).x, 4.42, 1.2), .40)
    for x, s, col in ((100, .30, "E8505F"), (122, .26, "FFF3E4")):
        choco_bar((P(x, 0, 4.46).x, 4.44, 1.2), s, col)
    p = P(146, 0, 4.42)
    z = stand((p.x, 4.42, 1.198), .12, .08, plate)
    truffle((p.x, 4.42, z), .20, CHOCO)

    # 左の壁: 板チョコの棚と、かんばん
    for y in (118, 74):
        p = P(95, y, 5.42)
        box(p, (.66, .22, .04), mat(cream, .4, .3), .012)
        for j in range(4):
            q = p + Vector((-.235 + j * .157, .02, .02))
            choco_bar(q, .24, (ROSE, "FFF3E4", "E8505F", "BFE3CE")[(j + y // 40) % 4], (CHOCO, MILK, CHOCO, "FFF0DC")[(j * 3 + y // 40) % 4])
    p = P(145, 88, 5.0)
    heart(p + Vector((0, .02, 0)), .37, glossy(), .05, .03)
    heart(p + Vector((0, -.03, 0)), .315, mat("FFDDE3", .5, .3), .02, .015)
    # 上は日よけやカードに隠れるので、名前は下の行に 1 行で
    heart(p + Vector((0, -.060, .125)), .075, mat(ROSE, .3, .8), .02, .012)
    text("ショコラ", p + Vector((0, -.065, -.045)), .138, mat(CHOCO, .5), .001, FONT + FONTFILE)
    for x in (-.17, .17):
        tube([p + Vector((x, -.005, .26)), p + Vector((x, -.005, 1.2))], .008, mat("F2C76A", .4), smooth=False)

    # 天井からたれるチョコと、ハートのランプ、つるしたハート
    z = P(0, 8, 5.0).z
    drips(P(-10, 0, 5.0).x, P(566, 0, 5.0).x, z, 5.0, t, 5, .26)
    for x, y, d in ((214, 92, 4.8), (398, 96, 4.6)):
        p = P(x, y, d)
        tube([p + Vector((0, 0, .10)), p + Vector((0, 0, 2))], .008, mat(cream, .8), smooth=False)
        heart(p, .125, mat("FFC2A8", .3, .4, glow=(1.0, 5, 9)[t]), .05, .035)
        point(p - Vector((0, .24, .10)), "FFC49A", (1, 9, 16)[t])
    for x, y, d, r, col in ((188, 70, 4.7, .065, ROSE), (238, 54, 4.9, .060, "FFFFFF"), (318, 50, 4.9, .065, ROSE), (360, 74, 4.7, .070, "FFFFFF"), (428, 58, 4.6, .060, ROSE), (520, 62, 4.3, .070, "FFFFFF")):
        p = P(x, y, d)
        tube([p, p + Vector((0, 0, 1.6))], .003, mat("FFFFFF", .8), smooth=False)
        heart(p, r, mat(col, .3, .6, glow=(.08, .08, .06)[t]), .02, .02)

    # 右: 赤いカーテン、チョコの泉、いちごとマシュマロ
    curtain(P(386, 0, 5.6).x, P(420, 0, 5.6).x, .02, 3.2, 5.6, mat("F08A9C", .85, sheen=.4), 4, .045, (1.05, -1))
    for x, y in ((470, 118), (470, 74)):                                         # 右の壁の棚
        p = P(x, y, 5.95)
        box(p, (1.10, .22, .04), mat(cream, .4, .3), .012)
        for j in range(6):
            q = p + Vector((-.44 + j * .176, 0, .02))
            if j % 3 == 1:
                heart((q.x, q.y, q.z + .10), .085, mat((ROSE, "E8505F")[j // 3 % 2], .4, .5), .06, .02)
            else:
                choco_bar(q, .25, ("FFF3E4", ROSE, "BFE3CE", "E8505F")[(j + y // 40) % 4], (CHOCO, MILK)[j % 2])
    p = P(466, 0, 4.25)
    round_table((p.x, 4.25, 0), .52, .70, cream, "E98FA2")
    for i in range(20):                                                          # テーブルのふちのレース
        v = i / 20 * math.tau
        ball((p.x + math.cos(v) * .505, 4.25 + math.sin(v) * .505, .672), .085, mat("FFD3DA", .8), (1, 1, .55), detail=2)
    fountain((p.x, 4.25, .70), .46, t)
    q = P(534, 0, 3.6)
    round_table((q.x, 3.7, 0), .30, .74, "FFF6EC", CHOCO)
    z = stand((q.x + .04, 3.70, .74), .20, .05, plate)
    for i in range(6):                                                           # くしにさした、いちごとマシュマロ
        v = i / 6 * math.tau
        w = Vector((q.x + .04 + math.cos(v) * .11, 3.70 + math.sin(v) * .11, z))
        if i % 2:
            berry(w, .058)
        else:
            cylinder(w, .046, .075, mat(("FFFFFF", "FFD5DE")[i // 2 % 2], .8), .02)
        tube([w + Vector((0, 0, .08)), w + Vector((math.cos(v) * .03, math.sin(v) * .03, .24))], .006, mat("E2B27C", .6), smooth=False)
    stool((P(424, 0, 3.4).x, 3.4, 0), .17, .50, ROSE, MILK)
    stool((P(88, 0, 3.3).x, 3.3, 0), .18, .56, "FFD3DA", MILK)

    sun(((-.35, .55, -.75), (.50, -.80, -.42), (.4, .5, -.8))[t], ("FFF8EE", "FFB37E", "A4B8FF")[t], (2.8, 2.8, .75)[t], 5)
    area((-1.5, .6, 3.4), (0, 4.5, .9), 2.6, ("FFF6EC", "FFE0CC", "FFE0BC")[t], (74, 66, 68)[t])
    area((1.9, 1.0, 2.8), (.8, 4.5, .8), 2.0, ("FFF1EE", "FFDCC8", "E4CCFF")[t], (40, 34, 38)[t])


SHOPS = {"Sea": sea, "Sakura": sakura, "Castle": castle, "Forest": forest, "Snow": snow, "Choco": chocolat}
EXPOSURE = {("Sea", DAY): -.22, ("Castle", DAY): -.28, ("Forest", DAY): -.10, ("Snow", DAY): -.25}                            # 白っぽくなりすぎる昼を少し落とす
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
