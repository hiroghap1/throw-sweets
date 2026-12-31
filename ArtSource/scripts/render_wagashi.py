"""和菓子セットのお菓子を 3D で描き出す（顔はまだ無い）。
実行: /Applications/Blender.app/Contents/MacOS/Blender -b -P ArtSource/scripts/render_wagashi.py -- [名前,名前] [標本の数] [大きさ%]
出力: ArtSource/Wagashi/<名前>.png（1 単位 = UNIT 画素、透明な背景）
そのあと generate_wagashi_sprites.py で 4 つの表情を描き入れ、Assets/Resources/Sets/Wagashi に置く。

どのお菓子も、幅がおよそ 1、床が z = 0。カメラは少し上から見る（いまのお菓子の絵と同じ見え方）。光は右上から。
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from shop_kit import *  # noqa: E402,F403

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Wagashi")
UNIT, WIDE, TALL = 1000, 1240, 1400                                              # generate_wagashi_sprites.py と一致させる
TILT = math.radians(20)                                                          # どれだけ上から見るか
BASE = .24                                                                       # 絵の下端から床まで
ANKO, GOLD = "7A3F48", "F4C766"


# ---- 材質 --------------------------------------------------------------------

def skin(color, rough=.45, coat=.25, sss=.35, bump=0., scale=40., mix=None, spots=(.38, .62), sheen=0., reach=.10):
    """中に光がしみる、やわらかい材質（もち・あん・ゼリー）"""
    m, n, l, b, _ = blank(str(color))
    b.inputs["Base Color"].default_value = (*srgb(color), 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Coat Roughness"].default_value = .18
    b.inputs["Sheen Weight"].default_value = sheen
    b.inputs["Subsurface Weight"].default_value = sss
    b.inputs["Subsurface Radius"].default_value = (1, .55, .40)
    b.inputs["Subsurface Scale"].default_value = reach
    if bump or mix:
        co, tex = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeTexNoise")
        tex.inputs["Scale"].default_value, tex.inputs["Detail"].default_value = scale, 4
        l.new(co.outputs["Object"], tex.inputs["Vector"])
        if bump:
            bp = n.new("ShaderNodeBump")
            bp.inputs["Strength"].default_value, bp.inputs["Distance"].default_value = bump, .02
            l.new(tex.outputs[0], bp.inputs["Height"]), l.new(bp.outputs[0], b.inputs["Normal"])
        if mix:
            r = n.new("ShaderNodeValToRGB")
            for e, p, c in zip(r.color_ramp.elements, spots, (color, mix)):
                e.position, e.color = p, (*srgb(c), 1)
            l.new(tex.outputs[0], r.inputs[0]), l.new(r.outputs[0], b.inputs["Base Color"])
    return m


def painted(rough=.5, coat=.2, sss=.2, bump=0., scale=40., sheen=0.):
    """頂点ごとの色（面の "Col"）で塗る材質"""
    m = skin("FFFFFF", rough, coat, sss, bump, scale, sheen=sheen, reach=.05)
    n, l = m.node_tree.nodes, m.node_tree.links
    a = n.new("ShaderNodeVertexColor")
    a.layer_name = "Col"
    l.new(a.outputs[0], next(q for q in n if q.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    return m


def jelly(color, clear=.80, edge=.35, rough=.06):
    """すきとおったゼリー。まん中ほど透け、ふちほど色が濃い"""
    m, n, l, b, end = blank(color)
    b.inputs["Base Color"].default_value = (*srgb(color), 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Coat Weight"].default_value, b.inputs["Coat Roughness"].default_value = 1., .04
    b.inputs["Emission Color"].default_value, b.inputs["Emission Strength"].default_value = (*srgb(color), 1), .25
    t, f, r, mx = n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeLayerWeight"), n.new("ShaderNodeMapRange"), n.new("ShaderNodeMixShader")
    f.inputs["Blend"].default_value = .45
    r.inputs["To Min"].default_value, r.inputs["To Max"].default_value = 1 - clear, 1 - edge
    l.new(f.outputs["Facing"], r.inputs["Value"]), l.new(r.outputs[0], mx.inputs[0])
    l.new(t.outputs[0], mx.inputs[1]), l.new(b.outputs[0], mx.inputs[2]), l.new(mx.outputs[0], end.inputs[0])
    return m


def lining(top, low, z0, z1):
    """手前からは見えず、奥の内がわだけが見える裏地。ゼリーの向こうがわの明るさに使う"""
    m, n, l, b, end = blank("lining")
    g, sep, r, ramp = n.new("ShaderNodeNewGeometry"), n.new("ShaderNodeSeparateXYZ"), n.new("ShaderNodeMapRange"), n.new("ShaderNodeValToRGB")
    e, t, mx = n.new("ShaderNodeEmission"), n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeMixShader")
    l.new(g.outputs["Position"], sep.inputs[0]), l.new(sep.outputs[2], r.inputs["Value"])
    r.inputs["From Min"].default_value, r.inputs["From Max"].default_value = z0, z1
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[1].color = (*srgb(low), 1), (*srgb(top), 1)
    l.new(r.outputs[0], ramp.inputs[0]), l.new(ramp.outputs[0], e.inputs[0])
    l.new(g.outputs["Backfacing"], mx.inputs[0]), l.new(t.outputs[0], mx.inputs[1]), l.new(e.outputs[0], mx.inputs[2]), l.new(mx.outputs[0], end.inputs[0])
    return m


def srgb_mix(a, b, k):
    a, b = np.array(srgb(a)), np.array(srgb(b))
    k = np.clip(np.asarray(k, float), 0, 1)[..., None]
    return a * (1 - k) + b * k


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ---- 形 ----------------------------------------------------------------------

def surface(V, m, closed_u=False, color=None):
    """格子 V[j, i] = (x, y, z) を面にする。color[j, i] = 頂点の色（リニア RGB）"""
    h, w, _ = V.shape
    q = np.arange(h * w).reshape(h, w)
    a, b, c, d = q[:-1, :-1], q[:-1, 1:], q[1:, 1:], q[1:, :-1]
    f = np.stack([a, b, c, d], -1).reshape(-1, 4)
    if closed_u:
        f = np.vstack([f, np.stack([q[:-1, -1], q[:-1, 0], q[1:, 0], q[1:, -1]], -1)])
    me = bpy.data.meshes.new("s")
    me.from_pydata(V.reshape(-1, 3).tolist(), [], f.tolist())
    if color is not None:
        layer = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        rgba = np.concatenate([color.reshape(-1, 3), np.ones((h * w, 1))], 1).astype(np.float32)
        layer.data.foreach_set("color", rgba.ravel())
    me.validate()
    return add(me, m)


def globe(fn, m, nu=256, nv=160, color=None, v0=-.5, v1=.5):
    """fn(方向の単位ベクトル (N, 3)) → 位置 (N, 3)。球をゆがめて作る"""
    u, v = np.meshgrid(np.arange(nu) / nu * math.tau, np.linspace(v0, v1, nv) * math.pi)
    d = np.stack([np.cos(v) * np.cos(u), np.cos(v) * np.sin(u), np.sin(v)], -1)
    p = fn(d)
    return surface(p, m, True, color(d, p) if color else None)


def rest(p, soft=.10, z=0.):
    """床に置いて、下を平たくつぶす"""
    q = p.copy()
    k = q[..., 2] - z
    q[..., 2] = z + np.where(k > soft, k, soft * np.exp(np.clip((k - soft) / soft, -30, 0)))
    return q


def bun(c, rx, ry, rz, m, flat=.35, soft=.06, power=2., color=None, nu=192, nv=112):
    """まんじゅう。c = 底の中心、rz = 高さ、flat = 下のつぶれ具合"""
    c = np.array(c, float)
    def f(d):
        k = (np.abs(d) ** power).sum(-1, keepdims=True) ** (-1 / power)
        p = d * k * np.array([rx, ry, rz / (2 - flat)])
        p[..., 2] += rz * (1 - flat) / (2 - flat)
        return rest(p, soft * rz) + c
    return globe(f, m, nu, nv, color)


def tree(*objects):
    bpy.context.view_layer.update()
    return [BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]) for o in objects]


def front(trees, x, z):
    """手前（-y）から見て、最初に当たる場所と面の向き"""
    hits = [h for h in (t.ray_cast(Vector((x, -5, z)), Vector((0, 1, 0))) for t in trees) if h[0]]
    h = min(hits, key=lambda h: h[0].y, default=None)
    return (h[0], h[1]) if h else (None, None)


def above(trees, x, y):
    hits = [h for h in (t.ray_cast(Vector((x, y, 5)), Vector((0, 0, -1))) for t in trees) if h[0]]
    h = max(hits, key=lambda h: h[0].z, default=None)
    return (h[0], h[1]) if h else (None, None)


def strawberry(loc, r, tall=1.35, rot=(0, 0, 0), leafy=False):
    """種のくぼみのある苺。loc = 底"""
    seeds = []
    n = 74
    for i in range(n):
        z = 1 - 2 * (i + .5) / n
        a = i * math.pi * (3 - math.sqrt(5))
        seeds.append((math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z))
    S = np.array(seeds)
    def shape(d):
        k = np.arccos(np.clip(d @ S.T, -1, 1)).min(-1)
        z = d[..., 2]
        w = (1 - .30 * np.clip(z, 0, 1) ** 1.3) * (1 - .10 * np.clip(-z, 0, 1) ** 2)
        s = r * (1 - .085 * np.exp(-(k / .085) ** 2))[..., None]
        p = d * s * np.stack([w, w, np.full_like(w, tall * .5 / .5)], -1)
        p[..., 2] = p[..., 2] * .5 * 1.05 + r * tall * .5
        return p
    red = srgb_mix("E3202F", "FF5A4A", 0)
    def col(d, p):
        k = np.clip((d[..., 2] + 1.05) / .35, 0, 1)
        return srgb_mix("F9A79A", "E0202E", k)
    o = globe(shape, painted(.22, .8, .15), 220, 160, col)
    o.location, o.rotation_euler = loc, rot
    seed = mat("F9D98A", .4, .4)
    for q in S:
        d = np.array([q])
        p = shape(d)[0]
        e = ball(p + q * r * .012, 1, seed, (r * .038, r * .038, r * .062), detail=1)
        e.rotation_euler = Vector(q).to_track_quat("Y", "Z").to_euler()
        e.parent = o
    if leafy:
        for i in range(7):
            a = i / 7 * math.tau
            leaf(Vector(loc) + Vector((0, 0, r * tall * 1.02)), Vector(loc) + Vector((math.cos(a) * r * .8, math.sin(a) * r * .8, r * tall * .98)), r * .2, mat("6FA84C", .5, .2), .3)
    return o


def blossom(p, r, m, core="FFD86B", normal=(0, -1, .35), n=5, turn=0., puff_=.30):
    """ぷっくりした小さな桜の花"""
    q = Vector(normal).to_track_quat("Z", "Y")
    for i in range(n):
        a = i / n * math.tau + turn
        off = q @ Vector((math.cos(a) * r * .55, math.sin(a) * r * .55, 0))
        o = ball(Vector(p) + off, 1, m, (r * .50, r * .40, r * puff_), detail=3)
        o.rotation_euler = (q @ Matrix.Rotation(a, 4, "Z").to_quaternion()).to_euler()
    ball(Vector(p) + q @ Vector((0, 0, r * .16)), r * .20, mat(core, .4, .3), detail=2)


# ---- お菓子 ------------------------------------------------------------------

def konpeito():
    """1 金平糖: つのの丸い、星のようなあめ"""
    n, g = 24, math.pi * (3 - math.sqrt(5))
    S = np.array([(math.sqrt(1 - z * z) * math.cos(i * g), math.sqrt(1 - z * z) * math.sin(i * g), z) for i in range(n) for z in [1 - 2 * (i + .5) / n]])
    def f(d):
        k = np.arccos(np.clip(d @ S.T, -1, 1))
        h = np.tanh(1.25 * np.exp(-(k / .225) ** 2).sum(-1)) / .85
        face = np.exp(-((d[..., 0] / .66) ** 2 + ((d[..., 2] - .02) / .46) ** 2)) * (d[..., 1] < 0)      # 顔のところは、なだらかに
        p = d * (.395 + .090 * h * (1 - .72 * face))[..., None] * np.array([1, 1, .94])
        p[..., 2] += .44
        return p
    def col(d, p):
        r = np.linalg.norm(p - np.array([0, 0, .44]), axis=-1)
        return srgb_mix("FFC93C", "FFF0A0", smoothstep(.40, .49, r))
    globe(f, painted(.20, 1., .5), 320, 220, col)


def sakuramochi():
    """2 桜もち: つぶつぶの桃色のおもちを、桜の葉でくるんだもの"""
    rx, ry, rz = .47, .40, .70
    m = skin("FF9DB4", .42, .35, .45, .75, 26, mix="FFC2D0", spots=(.35, .65))
    body = bun((0, 0, 0), rx, ry, rz, m, .30, .08, 2.15)
    # 葉: からだの表面より少し外に、葉の形の面を巻く。s = 葉の長さの向き（左右に回りこむ）、t = 幅の向き
    s, t = np.meshgrid(np.linspace(-1, 1, 240), np.linspace(-1, 1, 90))
    prof = np.clip(1 - np.abs(s) ** 2.3, 0, 1) ** .62
    saw = 1 - .055 * (np.abs(((s * 15) % 1) * 1.0 - .2) / .8) * (np.abs(t) > .75) * smoothstep(.75, 1, np.abs(t))
    az = s * 1.95 - math.pi / 2
    mid = -.02 + .16 * s ** 2 + .05 * s                                          # 両はしが持ち上がる
    el = mid * 1.0 - .34 + t * prof * saw * .52
    d = np.stack([np.cos(el) * np.cos(az), np.cos(el) * np.sin(az), np.sin(el)], -1)
    k = (np.abs(d) ** 2.15).sum(-1, keepdims=True) ** (-1 / 2.15)
    p = d * k * np.array([rx, ry, rz / 1.7])
    p[..., 2] += rz * .7 / 1.7
    side = np.abs(t)
    vein = np.exp(-(t / .035) ** 2) * .9 + np.exp(-((((s * 5.5 - side * 1.1 * np.sign(s)) % 1) - .5) / .075) ** 2) * .7 * smoothstep(.02, .12, side)
    lift = .020 + .016 * smoothstep(.6, 1, side) + .010 * np.sin(s * 9 + t * 2) * side - .010 * vein
    p = p + d * lift[..., None]
    p[..., 2] = np.maximum(p[..., 2], .004 + .004 * (1 - side))
    c = srgb_mix("5E8F45", "8DB865", np.clip(.35 + .5 * vein + .25 * np.sin(s * 4) * side, 0, 1))
    surface(p, painted(.42, .35, .12), False, c)
    trees = tree(body)
    q, nrm = above(trees, .02, .02)
    blossom(q + Vector((0, 0, .03)), .15, skin("FFE0E8", .5, .2, .5), "F2718B", (.05, -.62, .8), turn=.3)


def uguisumochi():
    """3 うぐいす餅: 両はしをつまんだ、青きな粉のおもち。紙のお皿にのせる"""
    def f(d):
        x = d[..., 0]
        pinch = np.clip(np.abs(x), 0, 1) ** 10
        k = (np.abs(d) ** 2.3).sum(-1) ** (-1 / 2.3)
        p = d * k[..., None] * np.array([.415, .36, .36])
        p[..., 0] += np.sign(x) * pinch * .055
        p[..., 1] *= 1 - .30 * pinch
        p[..., 2] = p[..., 2] * (1 - .25 * pinch) + .245 + pinch * .085
        return rest(p, .10, .022)
    m = skin("AEBB66", .95, 0, .22, .45, 70, mix="C9CF88", spots=(.36, .66), sheen=.45)
    body = globe(f, m)
    t = tree(body)[0]
    g = random.Random(4)
    for c, n in (("F1EDC4", 420), ("8C9F45", 120)):                              # きな粉の粒
        me = mesh(lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1))
        me.materials.append(mat(c, .95))
        for _ in range(n):
            v = Vector((g.gauss(0, 1), g.gauss(0, 1), abs(g.gauss(0, 1)) + .15)).normalized()
            hit = t.ray_cast(Vector((0, 0, .28)) + v * 2, -v)[0]
            if hit:
                add(me, None, hit, scale=(g.uniform(.0025, .006),) * 3)
    paper = mat("FFFDF8", .85)                                                   # 懐紙（ななめに重ねた 2 まい）
    for turn, z, c in ((.10, .004, "FFC9D4"), (-.06, .012, "FFFDF8")):
        box((0, -.02, z), (.76, .62, .008), mat(c, .85), .002, (0, 0, turn))
    for _ in range(40):                                                          # こぼれた粉
        a = g.uniform(math.pi * 1.05, math.pi * 1.95)
        q = g.uniform(.33, .37)
        ball((math.cos(a) * q, math.sin(a) * q * .84, .020), g.uniform(.005, .010), mat("BFC673", .95), detail=1)


def daifuku():
    """4 いちご大福: 切れ目から、苺が顔を出す"""
    white = skin("FFF7F2", .60, .10, .75, .10, 50, sheen=.35, reach=.14)
    def f(d):
        k = (np.abs(d) ** 2.2).sum(-1, keepdims=True) ** (-1 / 2.2)
        p = d * k * np.array([.49, .45, .335])
        z = d[..., 2]
        r = np.hypot(p[..., 0], p[..., 1] + .01)
        p[..., 2] += .265
        up = z > 0
        p[..., 2] += up * (.045 * np.exp(-((r - .285) / .055) ** 2) - .16 * smoothstep(.275, .215, r))
        return rest(p, .10)
    globe(f, white, 256, 260)
    bun((0, -.01, .47), .243, .238, .135, skin(ANKO, .45, .4, .1, .5, 26), .5)
    strawberry((0, -.01, .50), .225, 1.42, (.12, .05, 0))


def dorayaki():
    """5 どら焼き: 肉球の焼き印つき"""
    lean = Matrix.Rotation(math.radians(33), 4, "X")                             # 丸い面と焼き印が見えるよう、手前に傾ける
    parts = []
    def cake_(z, up, r=.49, h=.185):
        """片方の皮。up = 上の皮"""
        u, k = np.meshgrid(np.arange(256) / 256 * math.tau, np.linspace(0, 1, 90))
        a = k * math.pi * .5
        rad = r * np.where(k < .80, np.sin(k / .80 * math.pi / 2) ** .92, 1 - .06 * smoothstep(.80, 1, k))
        hh = np.where(k < .80, h * np.cos(k / .80 * math.pi / 2) ** .62, -.02 * smoothstep(.80, 1, k)) + .035
        wob = 1 + .010 * np.sin(u * 3 + z * 9) + .006 * np.sin(u * 7)
        V = np.stack([rad * wob * np.cos(u), rad * wob * np.sin(u), hh if up else -hh], -1)
        q = rad / r
        ring = smoothstep(.74, .90, q + .015 * np.sin(u * 5))
        brown = srgb_mix("B56A34", "D08A48", .5 + .5 * np.sin(u * 4 + q * 9) * np.sin(q * 14 + 1.3 * np.sin(u * 2)))
        gold = np.array(srgb("FFD08A"))
        c = brown * (1 - ring[..., None]) + gold * ring[..., None]
        o = surface(V if up else V[::-1], painted(.40, .35, .18, .16, 46), True, c if up else c[::-1])
        o.location = (0, 0, z)
        parts.append(o)
        return o
    top = cake_(.335, True)
    cake_(.250, False, .485, .150)
    fill = lathe([(0, 0), (.40, 0), (.455, .03), (.466, .055), (.455, .08), (.40, .11), (0, .11)], skin(ANKO, .35, .5, .1, .5, 24), (0, 0, .240), steps=128, ripple=.012, waves=9)
    parts += [fill, cylinder((0, 0, .235), .452, .02, mat("FFD08A", .5), .004)]
    trees = tree(top)
    brand = mat("7A3B1C", .55)
    def pad(x, y, rx, ry, turn=0.):
        """焼き印の丸。皮の上にそわせる"""
        a, k = np.meshgrid(np.arange(48) / 48 * math.tau, np.linspace(0, 1, 12))
        px, py = rx * k * np.cos(a), ry * k * np.sin(a)
        X, Y = x + px * math.cos(turn) - py * math.sin(turn), y + px * math.sin(turn) + py * math.cos(turn)
        V = np.zeros((*X.shape, 3))
        for j in np.ndindex(X.shape):
            V[j] = above(trees, X[j], Y[j])[0]
        V[..., 2] += .004 * (1 - k ** 6)
        parts.append(surface(V[::-1], brand, True))
    pad(0, .165, .090, .066)
    for x, y, a in ((-.130, .245, .5), (-.049, .295, .15), (.049, .295, -.15), (.130, .245, -.5)):
        pad(x, y, .036, .048, a)
    for o in parts:
        o.matrix_world = Matrix.Translation((0, .10, .20)) @ lean @ o.matrix_basis


def mizumanju():
    """6 水まんじゅう: すきとおった葛の中に、あんこ"""
    def f(d):
        p = d * np.array([.47, .44, .43])
        p[..., 2] += .37
        return rest(p, .07, .035)
    globe(f, jelly("A6DFF8", .95, .30))
    globe(lambda d: (f(d) - np.array([0, 0, .37])) * .985 + np.array([0, 0, .37]), lining("BDEBFF", "F2FCFF", .05, .75))
    globe(lambda d: rest(d * np.array([.31, .28, .235]) + np.array([0, .03, .29]), .05, .08), skin("E79BB4", .5, .2, .3, .2, 26))
    for x, y, z, r in ((-.30, -.20, .52, .020), (.33, -.16, .36, .016), (.24, -.22, .62, .014), (-.34, -.10, .28, .014)):   # あわ
        ball((x, y, z), r, jelly("FFFFFF"))
    # 笹の葉のお皿
    for a, b, w in (((-.52, -.04, .012), (.50, -.12, .012), .165),):
        s, t = np.meshgrid(np.linspace(0, 1, 120), np.linspace(-1, 1, 24))
        a, b = np.array(a), np.array(b)
        side = np.array([-(b - a)[1], (b - a)[0], 0]) / np.linalg.norm(b - a)
        wide = np.sin(np.clip(s * 1.02 + .02, 0, 1) * math.pi) ** .55 * 2.5
        V = a + (b - a) * s[..., None] + side * (t * wide * w)[..., None]
        V[..., 2] += .016 * np.abs(t) ** 2 + .05 * np.abs(s - .5) ** 3 * 8 * .6
        c = srgb_mix("5F9E57", "8CC47A", .35 + .30 * np.sin(t * 22) + .5 * np.exp(-(t / .05) ** 2))
        surface(V, painted(.38, .4, .1), False, c)


def taiyaki():
    """7 たい焼き: うろこの模様のついた、ぷっくりした鯛"""
    n, m = 520, 400
    X, Z = np.meshgrid(np.linspace(-.62, .62, n), np.linspace(-.48, .48, m))
    def ell(cx, cz, rx, rz, turn=0.):
        x, z = X - cx, Z - cz
        x, z = x * math.cos(turn) + z * math.sin(turn), -x * math.sin(turn) + z * math.cos(turn)
        k = np.hypot(x / rx, z / rz)
        return k * (k - 1) / np.maximum(np.hypot(x / rx ** 2, z / rz ** 2), 1e-4)
    def smin(a, b, k):
        h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
        return b * (1 - h) + a * h - k * h * (1 - h)
    body = ell(-.09, -.02, .435, .335)
    tail = smin(ell(.43, .165, .165, .095, .85), ell(.43, -.175, .165, .095, -.85), .06)
    stem = ell(.33, 0, .16, .13)
    fin = smin(ell(-.02, .31, .20, .085, -.10), ell(.13, .275, .12, .06, -.45), .05)
    low = smin(ell(-.14, -.335, .10, .055, .25), ell(.10, -.305, .085, .05, .35), .02)
    d = smin(smin(smin(body, stem, .10), tail, .05), smin(fin, low, .01), .035)
    inside = -d
    core = -smin(body, stem, .10)                                                # からだだけの厚み
    puffy = .235 * np.sqrt(np.clip(1 - (1 - np.clip(core / .30, 0, 1)) ** 2, 0, 1))
    fins = .060 * np.sqrt(np.clip(1 - (1 - np.clip(inside / .05, 0, 1)) ** 2, 0, 1))
    h = np.maximum(puffy, fins)
    # うろこ: 顔より後ろのからだに、半円をずらして並べる
    sz = .098
    col_ = np.floor(X / sz)
    zz = Z + (col_ % 2) * sz * .5
    fx, fz = (X / sz) % 1, ((zz / sz) % 1) - .5
    arc = np.abs(np.hypot(1 - fx - .10, fz * 1.02) - .62)
    on = smoothstep(.10, .20, X + .10 * np.cos(Z * 5)) * smoothstep(.02, .06, core) * smoothstep(.40, .33, X)
    scale_ = np.exp(-(arc / .085) ** 2) * on
    gill = np.exp(-((np.hypot(X + .30, Z * .92) - .385) / .016) ** 2) * (X > -.1) * smoothstep(.25, .19, np.abs(Z)) * smoothstep(.02, .06, core)
    # ひれの筋
    def ribs(cx, cz, k, part):
        a = np.arctan2(Z - cz, X - cx)
        return np.exp(-((((a * k) % 1) - .5) / .13) ** 2) * smoothstep(.0, .022, -part) * smoothstep(.035, -.01, core)
    rib = ribs(.25, 0, 5.2, tail) + ribs(0, -.05, 6.5, fin) + ribs(0, .1, 6.5, low)
    h = h - .020 * scale_ - .024 * gill - .018 * np.clip(rib, 0, 1)
    # 胸びれ
    pec = -ell(.10, -.115, .105, .058, -.35)
    h += .035 * np.sqrt(np.clip(pec / .05, 0, 1)) - .012 * np.exp(-((((Z + X * .35) * 30 % 1) - .5) / .16) ** 2) * smoothstep(.005, .02, pec)
    ear = np.clip((inside + .014) / .014, 0, 1)                                  # 型からはみ出した、うすい耳
    h = np.maximum(h, 0) + .016 * ear
    dark = np.clip(.25 + 1.0 * scale_ + 1.0 * gill + .8 * np.clip(rib, 0, 1), 0, 1)
    tone = smoothstep(.02, .24, h) * .55 + .18 * np.sin(X * 7 + 1) * np.sin(Z * 6)
    c = srgb_mix("FFD083", "EBA04A", np.clip(tone, 0, 1))
    c = c * (1 - .42 * dark[..., None] * np.array([.55, .85, 1.]))
    edge = smoothstep(.035, .0, inside)[..., None]
    c = c * (1 - edge) + np.array(srgb("B9692A")) * edge
    keep = d < .014
    back = Matrix.Translation((-.005, 0, .44)) @ Matrix.Rotation(math.radians(-10), 4, "X")
    for s in (-1, 1):
        V = np.stack([X, s * h, Z], -1)
        q = np.arange(n * m).reshape(m, n)
        f = np.stack([q[:-1, :-1], q[:-1, 1:], q[1:, 1:], q[1:, :-1]], -1)
        ok = keep[:-1, :-1] & keep[:-1, 1:] & keep[1:, 1:] & keep[1:, :-1]
        f = f[ok] if s < 0 else f[ok][:, ::-1]
        me = bpy.data.meshes.new("fish")
        me.from_pydata(V.reshape(-1, 3).tolist(), [], f.tolist())
        layer = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        layer.data.foreach_set("color", np.concatenate([c.reshape(-1, 3), np.ones((n * m, 1))], 1).astype(np.float32).ravel())
        o = add(me, painted(.42, .30, .15, .22, 34))
        o.matrix_world = back


def dango():
    """8 三色団子: 木の台に立てた 3 本"""
    r = .160
    colors = ("A5C673", "FFF9F4", "FF9FB8")
    wood = mat("E2B87C", .5, .3, mix="CF9E62", scale=9)
    def stick(x, y, lean, s, step, long):
        up = Vector((math.sin(lean), .0, math.cos(lean)))
        foot = Vector((x, y, .07))
        tube([foot, foot + up * (.10 + r * s * long)], .017, mat("D9AE70", .5), smooth=False)
        for i, c in enumerate(colors):
            q = foot + up * (.045 + r * s * (1 + i * step))
            o = globe(lambda d: d * r * s * np.array([1.04, 1.04, .965]), skin(c, .30, .55, .55, .10, 30))
            o.location, o.rotation_euler = q, (0, lean, 0)
    stick(-.185, .10, -.33, .95, 1.70, 5.6)
    stick(.185, .10, .33, .95, 1.70, 5.6)
    stick(0, -.10, 0, 1.28, 1.58, 4.95)
    # 台と、桜の花びら
    lathe([(0, 0), (.40, 0), (.44, .02), (.45, .055), (.43, .085), (.40, .095), (0, .095)], wood, (0, 0, 0), steps=96).scale = (1.04, .72, 1)
    pink = skin("FFC4D2", .5, .3, .5)
    blossom((-.32, -.23, .125), .085, pink, "FFE08A", (-.1, -.5, .85))
    blossom((.31, -.24, .125), .070, pink, "FFE08A", (.1, -.5, .85), turn=.5)


def nerikiri():
    """9 練り切り: 桜の花。まん中が白く、外へ桃色にぼかす"""
    a, k = np.meshgrid(np.arange(720) / 720 * math.tau, np.linspace(0, 1, 260))
    t = (a / math.tau * 5 + .5) % 1 - .5                                         # 花びらの中での位置（-.5〜.5）
    edge = .485 * (1 - .20 * np.abs(2 * t) ** 3.2 - .085 * np.exp(-(t / .055) ** 2))
    r = edge * np.where(k < .72, k / .72, 1.0)
    q = np.clip(k / .72, 0, 1)
    # 高さ: 外がわのふちを丸く落とし、花びらの間に谷、花びらのまん中に細い筋
    dome = .30 * (1 - q ** 5.) ** .5 + .03 * np.sin(q * math.pi)
    valley = np.exp(-((np.abs(t) - .5) / (.035 + .02 * q)) ** 2) * smoothstep(.42, .80, q) * .090
    line = np.exp(-(t / .030) ** 2) * smoothstep(.62, .78, q) * smoothstep(1.02, .9, q) * .030
    middle = np.exp(-(q / .15) ** 2) * .035
    z = np.where(k < .72, dome - valley - line - middle, 0)
    low = smoothstep(.72, 1, k)
    r = r * (1 + .035 * np.sin(low * math.pi)) * (1 - .16 * low ** 2)
    z = z - low * .20
    V = np.stack([r * np.sin(a), r * np.cos(a), z], -1)
    c = srgb_mix("FFF4F2", "F884A4", smoothstep(.22, 1.0, q) * (.86 + .14 * np.cos(t * math.tau)))
    c = c * (1 - .16 * (valley / .09 + line / .05).clip(0, 1)[..., None] * np.array([.1, 1, .7]))
    o = surface(V[::-1], painted(.52, .12, .45, .05, 60, sheen=.2), True, c[::-1])
    m = Matrix.Translation((0, 0, .455)) @ Matrix.Rotation(math.radians(56), 4, "X")
    o.matrix_world = m
    trees = tree(o)
    # まん中の、黄色いしべ
    yellow = skin("FFD257", .5, .2, .2)
    for i in range(15):
        b, s = i / 15 * math.tau, (.030, .062)[i % 2]
        p = m @ Vector((math.cos(b) * s, .215 + math.sin(b) * s * .9, .3))
        n = m.to_3x3() @ Vector((0, 0, 1))
        hit = trees[0].ray_cast(p + n, -n)[0]
        ball(hit + n * .004, .0125, yellow, detail=2)
    # 若葉
    s, t = np.meshgrid(np.linspace(0, 1, 80), np.linspace(-1, 1, 24))
    for side in (-1, 1):
        p0, p1 = np.array([side * .16, -.13, .012]), np.array([side * .50, -.20, .05])
        dirv = p1 - p0
        nrm = np.array([-dirv[1], dirv[0], 0]) / np.linalg.norm(dirv)
        w = .095 * np.sin(np.clip(s * .98 + .02, 0, 1) * math.pi) ** .7
        V = p0 + dirv * s[..., None] + nrm * (t * w)[..., None]
        V[..., 2] += .05 * np.sin(s * math.pi) + .025 * np.abs(t)
        c = srgb_mix("79B45A", "A9D584", .3 + .7 * np.exp(-(t / .07) ** 2) + .25 * np.sin((s * 12 - np.abs(t) * 2) * math.tau) * .5)
        surface(V if side > 0 else V[::-1], painted(.45, .3, .2), False, c)


def anmitsu():
    """10 あんみつ: 青磁のうつわに、アイス・白玉・寒天・果物をこんもり"""
    glaze = skin("BFE6D8", .16, .9, .12)
    lathe([(0, 0), (.22, 0), (.235, .012), (.225, .05), (.30, .075), (.41, .17), (.468, .32), (.487, .445), (.492, .46), (.480, .468), (.462, .455), (.44, .33), (.36, .20), (0, .14)], glaze, (0, 0, 0), steps=160)
    tube([(math.cos(i / 48 * math.tau) * .486, math.sin(i / 48 * math.tau) * .486, .462) for i in range(48)], .0105, mat(GOLD, .25, .4, metal=.7), closed=True)
    for i in range(9):                                                           # うつわの桜もよう（顔の横だけ）
        pass
    top = .43
    cylinder((0, 0, .30), .45, .13, skin("F3E3CF", .3, .4, .2), .02)
    kanten = jelly("FFFFFF", rough=.10)
    g = random.Random(11)
    for i in range(46):
        a, q = g.uniform(0, math.tau), math.sqrt(g.uniform(.10, 1)) * .40
        box((math.cos(a) * q, math.sin(a) * q, top + .035 + g.uniform(0, .05)), (.082, .082, .082), (kanten, skin("FFE3EA", .1, .8, .5))[i % 4 == 0], .012, (g.uniform(-.5, .5), g.uniform(-.5, .5), g.uniform(0, 3)))
    def scoop(x, y, z, r, color, mix, seed):
        rr = np.random.default_rng(seed)
        ph = rr.uniform(0, 6, 6)
        def f(d):
            w = .030 * np.sin(d[..., 0] * 9 + ph[0]) * np.sin(d[..., 2] * 11 + ph[1]) + .018 * np.sin(d[..., 1] * 17 + ph[2]) * np.sin(d[..., 2] * 23 + ph[3])
            skirt = np.exp(-((d[..., 2] + .55) / .16) ** 2) * (.16 + .07 * np.sin(np.arctan2(d[..., 1], d[..., 0]) * 9 + ph[4]))
            p = d * (r * (1 + w + skirt))[..., None]
            p[..., 2] = np.maximum(p[..., 2], -r * .62)
            return p + np.array([x, y, z])
        return globe(f, skin(color, .55, .15, .4, .4, 34, mix=mix))
    van = scoop(-.165, .10, top + .185, .200, "FFF2D2", "FFEBC0", 1)
    mat_ = scoop(.175, .12, top + .175, .190, "A5B868", "8FA552", 2)
    anko = skin(ANKO, .32, .6, .1, .8, 22)
    bun((.0, -.09, top + .03), .20, .17, .185, anko, .4)
    gg = random.Random(3)
    for _ in range(26):                                                          # つぶあん
        a, q = gg.uniform(0, math.tau), gg.uniform(0, .13)
        ball((math.cos(a) * q, -.09 + math.sin(a) * q * .85, top + .195 - q * q * 3.0), 1, anko, (.033, .024, .021), (gg.uniform(-.4, .4), gg.uniform(-.4, .4), gg.uniform(0, 3)), detail=2)
    # 黒みつ
    syrup, trees = mat("4A2316", .08, 1.), tree(van)
    for i in range(7):
        a = i / 7 * math.tau + .3
        pts = []
        for q in np.linspace(0, .165 + .02 * (i % 3), 12):
            h, nn = above(trees, -.165 + math.cos(a) * q, .10 + math.sin(a) * q)
            if h:
                pts.append(h + nn * .003)
        if len(pts) > 3:
            tube(pts, .021, syrup)
            ball(pts[-1], .027, syrup)
    ball(above(trees, -.165, .10)[0] - Vector((0, 0, .005)), 1, syrup, (.075, .075, .026))
    # さくらんぼ
    c = Vector((.0, -.02, top + .285))
    ball(c, .082, skin("E3203A", .10, 1., .15), (1, 1, .94))
    tube([c + Vector((0, 0, .06)), c + Vector((.02, 0, .15)), c + Vector((.08, .02, .235))], .0085, mat("7E9A3E", .5))
    # 白玉
    for x, y, z, col in ((-.335, -.16, .065, "FFFFFF"), (-.215, -.285, .055, "FFB9CB"), (.215, -.285, .055, "FFFFFF"), (.345, -.15, .070, "BBD494")):
        o = globe(lambda d: d * np.array([.088, .084, .070]), skin(col, .22, .7, .6))
        o.location = (x, y, top + z)
    # みかん
    fruit = skin("FF9A2E", .22, .7, .5, .25, 60, reach=.05)
    for x, y, z, a, t in ((-.075, -.335, .060, .15, .5), (.075, -.340, .060, -.2, .5), (.40, .03, .10, 1.4, .3), (-.40, .03, .10, 1.7, .3)):
        o = globe(lambda d: np.stack([d[..., 0] * .080, d[..., 1] * .036, d[..., 2] * .046 - .30 * (d[..., 0] * .080) ** 2 / .08], -1), fruit, 64, 40)
        o.location, o.rotation_euler = (x, y, top + z), (t, 0, a)
    # いちご
    strawberry((.265, -.055, top + .05), .092, 1.3, (.35, .35, 0))
    # うすい焼き菓子の扇
    wafer = mat("F0C27C", .6, mix="DDA050", scale=12)
    polygon([(0, 0), (-.085, .26), (-.03, .285), (.03, .285), (.085, .26)], wafer, .018, (.03, .27, top + .16), (0, .10, 0), .005)


def kohaku():
    """11 お祝いの紅白まんじゅう: 大きなおまんじゅうを重ね、赤いお盆に小さなおまんじゅうを並べる"""
    lacquer, gold = mat("C8313A", .14, 1.), mat(GOLD, .22, .5, metal=.75)
    lathe([(0, 0), (.30, 0), (.31, .03), (.28, .05), (.44, .062), (.485, .075), (.497, .105), (.485, .112), (.46, .088), (0, .088)], lacquer, (0, 0, 0), steps=160)
    tube([(math.cos(i / 64 * math.tau) * .493, math.sin(i / 64 * math.tau) * .493, .109) for i in range(64)], .0085, gold, closed=True)
    white, pink = skin("FFF6EF", .38, .35, .65, reach=.12), skin("FF9BB3", .36, .4, .55, reach=.10)
    z = .088
    def shade(top, low):
        return lambda d, p: srgb_mix(low, top, smoothstep(-.55, .35, d[..., 2]))
    body = bun((0, .035, z), .378, .360, .405, painted(.36, .4, .55), .30, .06, 2.25, shade("FFFAF5", "FBE2D6"))
    mid = bun((0, .035, z + .372), .262, .250, .255, painted(.34, .45, .5), .30, .06, 2.2, shade("FFA6BC", "F4829F"))
    cap = bun((0, .035, z + .600), .155, .150, .150, painted(.36, .4, .55), .30, .06, 2.2, shade("FFFAF5", "FBE2D6"))
    # 足もとの、小さな紅白まんじゅう
    n = 13
    for i in range(n):
        a = -math.pi / 2 + i / n * math.tau
        x, y = math.cos(a) * .418, .010 + math.sin(a) * .405
        bun((x, y, z), .096, .092, .118, (white, pink)[i % 2], .3, .08, 2.1, nu=72, nv=48)
        if i % 2 == 0:
            q = Vector((x, y, z + .118))
            ball(q, 1, skin("F4829F", .5, .2, .2), (.024, .024, .007), detail=2)
        else:
            blossom(Vector((x, y - .022, z + .116)), .036, skin("FFF3F0", .5, .2, .4), "FFD257", (0, -.35, .9))
    # 金と赤の水引（おまんじゅうの間に巻く）
    red = mat("E2405C", .3, .6)
    for k, (m, dz) in enumerate(((gold, 0), (red, .017), (gold, .034))):
        r = .262 + .006
        tube([(math.cos(i / 48 * math.tau) * r * 1.005, .035 + math.sin(i / 48 * math.tau) * r * .96, z + .455 + dz) for i in range(48)], .0095, m, closed=True)
    for s in (-1, 1):                                                            # 手前の結び目
        for k, m in enumerate((gold, red, gold)):
            w = .115 + k * .018
            tube([Vector((s * w * math.sin(q) * (1.0 + .10 * math.sin(q)), -.235 - .030 * math.sin(q), z + .472 + (.060 + k * .010) * math.sin(q * 2) * .9)) for q in (v / 14 * math.pi for v in range(15))], .0095, m)
            tube([Vector((s * .008, -.240, z + .470)), Vector((s * (.050 + k * .012), -.262, z + .425)), Vector((s * (.085 + k * .022), -.262, z + .372 + k * .012))], .0095, m)
    ball((0, -.248, z + .473), .025, gold)
    # いちばん上の桜
    blossom((0, .0, z + .775), .085, skin("FF8FAC", .4, .4, .4), "FFD257", (0, -.80, .60), turn=.31)


def matcha():
    """おまけ（12 番め）: お抹茶。ぜんぶ見つけると出てくる"""
    clay = painted(.40, .45, .1, .20, 26)
    a, k = np.meshgrid(np.arange(200) / 200 * math.tau, np.linspace(0, 1, 160))
    prof = [(0, .02), (.20, .02), (.205, 0), (.225, 0), (.23, .045), (.36, .075), (.445, .16), (.468, .30), (.462, .50), (.470, .600), (.455, .612), (.436, .600), (.430, .48), (.42, .30), (.32, .18), (0, .15)]
    pr = np.array(prof)
    run = np.r_[0, np.cumsum(np.hypot(*np.diff(pr, axis=0).T))]
    r, z = np.interp(k * run[-1], run, pr[:, 0]), np.interp(k * run[-1], run, pr[:, 1])
    w = 1 + .010 * np.sin(a * 2 + z * 9) + .006 * np.sin(a * 5)
    c = srgb_mix("E9C6A4", "FFF1E2", smoothstep(.22, .36, z + .035 * np.sin(a * 3 + .6) + .018 * np.sin(a * 7)))
    surface(np.stack([r * w * np.cos(a), r * w * np.sin(a), z + .004 * np.sin(a * 3) * (k > .3)], -1), clay, True, c)
    # お茶と泡
    q, b = np.meshgrid(np.linspace(1, 0, 60), np.arange(128) / 128 * math.tau, indexing="ij")
    V = np.stack([q * .438 * np.cos(b), q * .438 * np.sin(b), .535 + .030 * np.exp(-(q / .35) ** 2) + .006 * np.sin(q * 30 + b)], -1)
    surface(V, painted(.45, .3, .2, .6, 55), True, srgb_mix("93AE4C", "C3D08A", .5 + .5 * np.sin(q * 16 + b * 1.0)))
    g = random.Random(2)
    for _ in range(60):
        x, r_ = g.uniform(0, math.tau), g.uniform(.05, .41)
        ball((math.cos(x) * r_, math.sin(x) * r_, .548), g.uniform(.006, .016), skin("DDE3B4", .2, .8, .3), (1, 1, .6), detail=2)


SWEETS = {
    "T01_Konpeito": konpeito, "T02_Sakuramochi": sakuramochi, "T03_Uguisumochi": uguisumochi, "T04_Daifuku": daifuku, "T05_Dorayaki": dorayaki,
    "T06_Mizumanju": mizumanju, "T07_Taiyaki": taiyaki, "T08_Dango": dango, "T09_Nerikiri": nerikiri, "T10_Anmitsu": anmitsu, "T11_Kohaku": kohaku,
    "T00_Matcha": matcha,
}


def picture(path, samples, percent):
    s = bpy.context.scene
    cam = bpy.data.cameras.new("cam")
    o = bpy.data.objects.new("cam", cam)
    s.collection.objects.link(o)
    s.camera = o
    cam.type, cam.ortho_scale, cam.sensor_fit = "ORTHO", TALL / UNIT, "VERTICAL"
    look = Vector((0, math.sin(TILT), math.cos(TILT))) * (TALL / UNIT / 2 - BASE)          # 床の中心が、絵の下から BASE の高さに来る
    o.location = look + Vector((0, -math.cos(TILT), math.sin(TILT))) * 10
    o.rotation_euler = (math.pi / 2 - TILT, 0, 0)
    world("FFF6EC", "FFE0CC", .74)
    sun((-.55, .50, -1.), "FFF0DC", 2.75, 12)                                     # 右手前の上から
    area((1.5, -1.2, 2.6), (0, 0, .4), 1.1, "FFFFFF", 26)                         # 右上のつや
    area((-2.2, -1.6, 1.2), (0, 0, .4), 2.0, "FFE3D2", 16)                       # 左からのやわらかい照り返し
    s.render.engine = "CYCLES"
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"
    p.get_devices()
    for d in p.devices:
        d.use = d.type == "METAL"
    c = s.cycles
    c.device, c.samples, c.use_denoising, c.max_bounces, c.transmission_bounces = "GPU", samples, True, 10, 8
    s.render.film_transparent = True
    s.render.image_settings.color_mode = "RGBA"
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = WIDE, TALL, percent
    s.view_settings.view_transform = "Khronos PBR Neutral"
    s.render.image_settings.file_format = "PNG"
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    os.makedirs(OUT, exist_ok=True)
    want = a[0].split(",") if a and a[0] else list(SWEETS)
    for name, build in SWEETS.items():
        if name not in want and name[:3] not in want:
            continue
        reset()
        build()
        picture(os.path.join(OUT, name + ".png"), int(a[1]) if len(a) > 1 else 192, int(a[2]) if len(a) > 2 else 100)
        print("[wagashi]", name)
