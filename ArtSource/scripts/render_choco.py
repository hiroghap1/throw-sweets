"""バレンタインの「チョコの箱」の絵を 3D で描き出す。
実行: /Applications/Blender.app/Contents/MacOS/Blender -b -P ArtSource/scripts/render_choco.py -- [名前,名前] [標本の数]   （全部で約 2 分）
出力: PoittoSweets/Assets/UI/Choco/
  Box.png          からの箱。横 3 × 縦 4 のくぼみに、紙カップが入っている
  Choco_0..11.png  くぼみに入る 12 粒（左上から、横に）
  Heart.png        お菓子を作るとたまる、ハートのチョコ
  Closed.png       リボンのかかったハートの箱（タイトルのボタン）
Box と Choco は同じ向き・同じ縮尺（1 マス = PITCH 画素）で描くので、くぼみの中央に重ねるだけでぴったり入る。
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mathutils.bvhtree import BVHTree  # noqa: E402
from render_shops import *  # noqa: E402,F403

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../PoittoSweets/Assets/UI/Choco")
PITCH = 230                                                                      # 1 マスの画素数
TILT = math.radians(24)                                                          # 真上から、どれだけ手前に傾けて見るか
COLS, ROWS = 3, 4
STEP = 1 / math.cos(TILT)                                                        # 縦のマス。傾けて見たときに、絵の上で正方形になる長さ
GOLD, WHITE, RED = "F4CC7C", "FFF3E2", "E2405C"


def flat(p, r, m, thick=None, bevel=None, turn=0.):
    """上を向いて寝たハート"""
    o = heart(p, r, m, thick, bevel)
    o.rotation_euler = (-math.pi / 2, 0, turn)
    return o


def drape(objects, points, color, r=.022, rough=.35):
    """上からたらしたチョコの線。物の表面にそわせ、外れたところで切る"""
    bpy.context.view_layer.update()
    trees = []
    for o in objects:
        me = o.data
        trees.append(BVHTree.FromPolygons([o.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]))
    m, run = mat(color, rough, .5), []
    def flush():
        if len(run) > 2:
            tube(list(run), r, m)
            for q in (run[0], run[-1]):
                ball(q, r * 1.05, m, detail=2)
        run.clear()
    for x, y in points:
        hits = [h[0] for h in (t.ray_cast(Vector((x, y, 4)), Vector((0, 0, -1))) for t in trees) if h[0]]
        top = max(hits, key=lambda h: h.z, default=None)
        if top is None or (run and abs(top.z - run[-1].z) > .10):
            flush()
        if top is not None:
            run.append(top + Vector((0, 0, r * .25)))
    flush()


def zigzag(w, h, n, tilt=.5, steps=26):
    """ななめに行ったり来たりする線"""
    pts = []
    for i in range(n):
        for k in range(steps):
            q = k / steps if i % 2 == 0 else 1 - k / steps
            x, y = (q - .5) * w, (.5 - (i + k / steps) / n) * h
            pts.append((x * math.cos(tilt) - y * math.sin(tilt), x * math.sin(tilt) + y * math.cos(tilt)))
    return pts


def dome(r, h, m, flat_=.0, z=0.):
    n = 14
    return lathe([(0, 0), (r * .92, 0), (r, .05)] + [(r * (flat_ + (1 - flat_) * math.cos(a)), .05 + h * math.sin(a)) for a in (i / n * math.pi / 2 for i in range(1, n + 1))] + [(0, .05 + h)], m, (0, 0, z), steps=64)


def disc(x, y, rx, ry, m, on, lift=.012, turn=0.):
    """表面にぺたっと貼った、ぷっくりした丸"""
    bpy.context.view_layer.update()
    t = BVHTree.FromPolygons([on.matrix_world @ v.co for v in on.data.vertices], [tuple(p.vertices) for p in on.data.polygons])
    hit, normal, *_ = t.ray_cast(Vector((x, y, 4)), Vector((0, 0, -1)))
    o = ball(hit + normal * lift, 1, m, (rx, ry, min(rx, ry) * .55))
    o.rotation_euler = (normal.to_track_quat("Z", "Y") @ Matrix.Rotation(turn, 4, "Z").to_quaternion()).to_euler()
    return o


def bonbon(i):
    """12 粒。1 段ごとに、だんだん豪華に"""
    if i == 0:                                                                   # ミルクのハート
        drape([flat((0, 0, .20), .43, glossy(MILK))], zigzag(1.1, .9, 7), "FFC2CE")
    elif i == 1:                                                                 # まるいトリュフ
        drape([dome(.40, .40, glossy(CHOCO))], zigzag(1., .9, 6, -.5), "FFF0DC")
    elif i == 2:                                                                 # 板チョコひとかけら
        box((0, 0, .15), (.70, .70, .30), glossy(DEEP), .07)
        box((0, 0, .30), (.50, .50, .07), glossy(CHOCO), .03)
        flat((0, 0, .345), .17, mat(ROSE, .3, .6), .02, .05)
    elif i == 3:                                                                 # ホワイトのトリュフ
        drape([dome(.40, .40, mat(WHITE, .22, .8))], zigzag(1., .9, 6), CHOCO)
    elif i == 4:                                                                 # いちごのハート
        flat((0, 0, .20), .43, mat("F2718B", .16, 1.))
        flat((0, 0, .36), .20, mat("FFE0E6", .3, .6), .02, .05)
    elif i == 5:                                                                 # しぼり出し
        lathe([(0, 0), (.36, 0), (.41, .07)] + [(.41 * (1 - k) ** .8 + .02, .08 + .46 * k) for k in (.12, .25, .38, .5, .62, .75, .88, 1.)] + [(0, .57)], glossy(MILK), (0, 0, 0), steps=96, ripple=.10, waves=8, twist=1.2)
        ball((0, 0, .57), .062, mat(GOLD, .25, .4, metal=.7))
    elif i == 6:                                                                 # アーモンドのせ
        d = dome(.41, .30, glossy(CHOCO), .25)
        nut = mat("D99A58", .5, .3, bump=.2, scale=14)
        ball((0, .0, .37), 1, nut, (.13, .23, .09), (0, 0, .5))
        drape([d], [(math.cos(a) * .30, math.sin(a) * .30) for a in (k / 40 * math.tau for k in range(41))], "FFE2C4", .018)
    elif i == 7:                                                                 # 肉球
        d = dome(.42, .27, mat("FFD7DE", .22, .8), .35)
        pad = mat("F2718B", .2, .9)
        disc(0, -.10, .165, .13, pad, d)
        for x, y, a in ((-.20, .07, .5), (-.075, .185, .15), (.075, .185, -.15), (.20, .07, -.5)):
            disc(x, y, .062, .080, pad, d, turn=a)
    elif i == 8:                                                                 # 金の粒のビターハート
        h = flat((0, 0, .20), .43, glossy(DEEP))
        g = random.Random(5)
        for _ in range(26):
            a, q = g.uniform(0, math.tau), g.uniform(0, .26)
            disc(math.cos(a) * q, .04 + math.sin(a) * q * .8, .020, .020, mat(GOLD, .25, .3, metal=.8), h, .004)
    elif i == 9:                                                                 # しぼり出しのばら
        m = mat("F48BA0", .30, .5)
        dome(.41, .10, glossy(CHOCO), .8)
        ball((0, 0, .20), .30, m, (1, 1, .75))
        for n, r, z, thick in ((5, .285, .20, .085), (5, .205, .31, .078), (4, .125, .40, .070), (2, .050, .46, .060)):
            for k in range(n):                                                   # 花びらは、外の 1 まいの内がわへもぐりこむ弧
                pts = []
                for v in range(13):
                    q = v / 12
                    a = (k + q * 1.45) / n * math.tau + z * 9
                    pts.append(Vector((math.cos(a) * (r + .035 - .07 * q), math.sin(a) * (r + .035 - .07 * q), z + .045 * math.sin(q * math.pi))))
                tube(pts, thick, m)
    elif i == 10:                                                                # 猫
        m = glossy(MILK)
        d = dome(.40, .30, m, .30)
        for s in (-1, 1):
            e = lathe([(0, 0), (.13, 0), (.125, .05), (.05, .17), (0, .20)], m, (s * .235, .275, .16), steps=32)
            e.rotation_euler = (-math.pi / 2 + .5, s * .30, 0)
            disc(s * .135, .035, .038, .048, mat("3A1C12", .2, 1.), d)
            disc(s * .235, -.075, .046, .030, mat("F7A0AE", .5), d, .004)
            for k in (0, 1):
                drape([d], [(s * (.225 + q * .15), -.01 - k * .06 - q * .02 * k) for q in (j / 8 for j in range(9))], "FFF0DC", .009)
        disc(0, -.045, .024, .018, mat("F2718B", .3, .6), d)
        drape([d], [(math.sin(a) * .04 + side * .04, -.095 - math.cos(a) * .022) for side in (-1, 1) for a in (j / 8 * math.pi - math.pi / 2 for j in range(9))], "3A1C12", .010)
    else:                                                                        # 最後の 1 粒: 王冠つきの、まっ赤なハート
        h = flat((0, 0, .22), .47, mat(RED, .10, 1.))
        drape([h], zigzag(1.2, 1., 6, .5), "FFE9EC", .018)
        crown, z = mat(GOLD, .2, .5, metal=.8), .44
        polygon([(-.17, 0), (-.20, .20), (-.09, .11), (0, .24), (.09, .11), (.20, .20), (.17, 0)], crown, .05, (0, -.02, z), (-math.pi / 2, 0, 0), .012)
        for x, y in ((-.20, .20), (0, .24), (.20, .20)):
            ball((x, -.02 + y, z + .025), .034, crown)
        ball((0, .06, z + .06), .034, mat("F2718B", .1, 1.))


def frame(w, h, thick, z0, z1, m, r=.16, bevel=.05):
    """角の丸い額ぶち。w, h = 外がわの大きさ"""
    def ring(w, h, r, n=10):
        return [(sx * (w / 2 - r) + r * math.cos(a0 + k / n * math.pi / 2), sy * (h / 2 - r) + r * math.sin(a0 + k / n * math.pi / 2))
                for sx, sy, a0 in ((1, 1, 0), (-1, 1, math.pi / 2), (-1, -1, math.pi), (1, -1, math.pi * 1.5)) for k in range(n + 1)]
    e = min(bevel, thick * .45)
    rows = [(0, z0), (0, z1 - e), (e * .3, z1 - e * .3), (e, z1), (thick - e, z1), (thick - e * .3, z1 - e * .3), (thick, z1 - e), (thick, z0)]
    vs, fs = [], []
    for d, z in rows:
        vs += [(x, y, z) for x, y in ring(w - 2 * d, h - 2 * d, max(.02, r - d))]
    n = len(vs) // len(rows)
    for j in range(len(rows)):
        for i in range(n):
            q = (j + 1) % len(rows)
            fs.append((j * n + i, j * n + (i + 1) % n, q * n + (i + 1) % n, q * n + i))
    me = bpy.data.meshes.new("f")
    me.from_pydata(vs, [], fs)
    return add(me, m)


def tray():
    """箱: 桃色の外がわに金のふち、中は 12 のくぼみ"""
    w, h = COLS + .30, ROWS * STEP + .30
    pink, inner = mat("F27C94", .35, .5), mat("FFE6DC", .7)
    frame(w + .30, h + .30, .15, -.26, .40, pink, .20, .06)
    frame(w + .20, h + .20, .05, .39, .425, mat(GOLD, .25, .4, metal=.8), .15, .015)
    box((0, 0, .0), (w + .02, h + .02, .04), mat("F9C9C4", .8), 0)
    for i in range(1, COLS):                                                     # しきり
        box((i - COLS / 2, 0, .13), (.045, h, .28), inner, .018)
    for j in range(1, ROWS):
        box((0, (j - ROWS / 2) * STEP, .13), (w, .045, .28), inner, .018)
    for i in range(COLS):
        for j in range(ROWS):                                                    # ひだのある紙カップ
            c = mat(("7A4630", "935A40")[(i + j) % 2], .75)
            x, y = i - (COLS - 1) / 2, (j - (ROWS - 1) / 2) * STEP
            lathe([(0, .03), (.35, .03), (.375, .05), (.455, .29), (.44, .29), (.36, .065), (0, .06)], c, (x, y, 0), steps=128, ripple=.045, waves=32)


def ribbon(on, a, b, width, m, lift=.03):
    """a から b へ、物の表面にそって渡したリボン。物からはみ出す所は切る"""
    bpy.context.view_layer.update()
    t = BVHTree.FromPolygons([on.matrix_world @ v.co for v in on.data.vertices], [tuple(p.vertices) for p in on.data.polygons])
    a, b = Vector(a), Vector(b)
    side = Vector((-(b - a).y, (b - a).x)).normalized() * width / 2
    vs, fs, n, wide = [], [], 240, 24
    at = {}
    for i in range(n + 1):
        for k in range(wide + 1):
            q = a.lerp(b, i / n) + side * (k / wide * 2 - 1)
            p = t.ray_cast(Vector((q.x, q.y, 4)), Vector((0, 0, -1)))[0]
            if p:
                at[i, k] = len(vs)
                vs.append(p + Vector((0, 0, lift * (1 - (k / wide * 2 - 1) ** 6))))
    for i in range(n):
        for k in range(wide):
            c = [(i, k), (i, k + 1), (i + 1, k + 1), (i + 1, k)]
            if all(q in at for q in c):
                fs.append([at[q] for q in c])
    me = bpy.data.meshes.new("r")
    me.from_pydata(vs, [], fs)
    return add(me, m)


def closed():
    """タイトルのボタン: リボンのかかったハートの箱"""
    lid, rib = mat("F2718B", .28, .7), mat("FFF3E4", .35, .5)
    flat((0, 0, 0), .98, mat("D94C6C", .35, .5), .30, .05)
    h = flat((0, 0, .26), 1.03, lid, .14, .10)
    ribbon(h, (0, -1.3), (0, 1.3), .24, rib)
    ribbon(h, (-1.3, .16), (1.3, .16), .24, rib)
    for s in (-1, 1):                                                            # ちょう結び
        for k in range(3):                                                       # 輪は、少しずつずらした 3 本で幅を出す
            loop = [Vector((s * (.08 + (.56 + k * .02) * math.sin(q)), .17 + (.30 + k * .03) * math.sin(q * 2) * .9 + .12 * math.sin(q), .50 + .05 * k + .16 * math.sin(q))) for q in (v / 16 * math.pi for v in range(17))]
            tube(loop, .072, rib)
        for k in range(3):
            tube([Vector((s * (.04 + k * .02), .10, .50)), Vector((s * (.18 + k * .05), -.18, .54)), Vector((s * (.30 + k * .07), -.44 + k * .05, .50))], .05, rib)
    ball((0, .17, .62), .15, rib, (1, .95, .8))


def picture(path, w, h, scale, samples):
    """真上から少し傾けた、遠近のない写真。w, h = 画素、scale = 1 単位の画素数"""
    s = bpy.context.scene
    cam = bpy.data.cameras.new("cam")
    o = bpy.data.objects.new("cam", cam)
    s.collection.objects.link(o)
    s.camera = o
    cam.type, cam.ortho_scale, cam.sensor_fit = "ORTHO", max(w, h) / scale, "AUTO"
    o.location, o.rotation_euler = (0, -20 * math.sin(TILT), 20 * math.cos(TILT)), (TILT, 0, 0)
    world("FFFFFF", "FFE6DC", .62)
    sun((.35, -.45, -1), "FFF6EC", 2.4, 14)
    area((-2.6, 2.6, 4.5), (0, 0, 0), 2.4, "FFFFFF", 190)                         # 左上のつや
    s.render.engine = "CYCLES"
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"
    p.get_devices()
    for d in p.devices:
        d.use = d.type == "METAL"
    c = s.cycles
    c.device, c.samples, c.use_denoising, c.max_bounces = "GPU", samples, True, 6
    s.render.film_transparent = True
    s.render.image_settings.color_mode = "RGBA"
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = w, h, 100
    s.view_settings.view_transform = "Khronos PBR Neutral"
    s.render.image_settings.file_format = "PNG"
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(OUT, exist_ok=True)
    names = a[0].split(",") if a and a[0] else ["Box", "Heart", "Closed"] + [f"Choco_{i}" for i in range(12)]
    n = int(a[1]) if len(a) > 1 else 160
    for name in names:
        reset()
        path = os.path.join(OUT, name + ".png")
        if name == "Box":
            tray()
            picture(path, int((COLS + .72) * PITCH), int((ROWS + .84) * PITCH), PITCH, n)
        elif name == "Heart":
            drape([flat((0, 0, .20), .44, glossy(MILK))], zigzag(.80, .74, 5), "FFC2CE", .032)
            picture(path, 256, 256, 250, n)
        elif name == "Closed":
            closed()
            picture(path, 384, 384, 165, n)
        else:
            bonbon(int(name.split("_")[1]))
            picture(path, 276, 276, PITCH, n)
