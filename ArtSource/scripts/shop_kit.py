"""お店の 3D 模型の部品（Blender 用）。render_shops.py から使う。

絵の中の場所は、幅 548 の縮小版の座標（generate_backdrop_times.py と同じ）で指定できる: P(x, y, 奥行き m)
カメラは水平に向けて上下のずらし（シフト）だけで構図を決めるので、柱や棚の縦の線がまっすぐ立つ。
"""
import math
import random

import bmesh
import bpy
from mathutils import Matrix, Vector

W, H = 548., 899.74
SPAN = .8                                                                        # 奥行き 1m のところで、絵の幅に入る長さ
EYE = 1.32                                                                       # カメラの高さ
HORIZON = 140.                                                                   # 絵の中の目の高さ
rnd = random.Random(7)


def P(x, y, d):
    return Vector(((x - W / 2) / W * SPAN * d, d, EYE - (y - HORIZON) / W * SPAN * d))


def size(px, d):
    """絵の中の長さ → 奥行き d での長さ（m）"""
    return px / W * SPAN * d


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATS.clear()
    rnd.seed(7)


def srgb(c):
    if isinstance(c, str):
        c = tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


MATS = {}


def blank(name):
    """中身が空の材質に、基本の部品だけ入れる"""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    b, o = n.new("ShaderNodeBsdfPrincipled"), n.new("ShaderNodeOutputMaterial")
    l.new(b.outputs[0], o.inputs[0])
    return m, n, l, b, o


def mat(color, rough=.55, coat=0., glow=0., metal=0., alpha=1., sheen=0., bump=0., scale=40., glass=False, mix=None):
    key = (color, rough, coat, glow, metal, alpha, sheen, bump, scale, glass, mix)
    if key in MATS:
        return MATS[key]
    m, n, l, b, end = blank(str(color))
    rgba = (*srgb(color), 1)
    b.inputs["Base Color"].default_value = rgba
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Coat Roughness"].default_value = .12
    b.inputs["Sheen Weight"].default_value = sheen
    b.inputs["Alpha"].default_value = alpha
    if glow:
        b.inputs["Emission Color"].default_value = rgba
        b.inputs["Emission Strength"].default_value = glow
    if glass:                                                                    # ガラスは、うすい反射だけ
        t, g, mx = n.new("ShaderNodeBsdfTransparent"), n.new("ShaderNodeBsdfGlossy"), n.new("ShaderNodeMixShader")
        t.inputs[0].default_value = rgba
        g.inputs["Roughness"].default_value = .08
        f, k = n.new("ShaderNodeLayerWeight"), n.new("ShaderNodeMath")
        k.operation, k.inputs[1].default_value = "MULTIPLY", .30
        l.new(f.outputs["Facing"], k.inputs[0]), l.new(k.outputs[0], mx.inputs[0]), l.new(t.outputs[0], mx.inputs[1]), l.new(g.outputs[0], mx.inputs[2])
        l.new(mx.outputs[0], end.inputs[0])
    if bump or mix:
        tex = n.new("ShaderNodeTexNoise")
        tex.inputs["Scale"].default_value = scale
        tex.inputs["Detail"].default_value = 3
        co = n.new("ShaderNodeTexCoord")
        l.new(co.outputs["Object"], tex.inputs["Vector"])
        if bump:
            bp = n.new("ShaderNodeBump")
            bp.inputs["Strength"].default_value = bump
            l.new(tex.outputs[0], bp.inputs["Height"])
            l.new(bp.outputs[0], b.inputs["Normal"])
        if mix:
            r = n.new("ShaderNodeValToRGB")
            r.color_ramp.elements[0].position, r.color_ramp.elements[1].position = .38, .62
            r.color_ramp.elements[0].color, r.color_ramp.elements[1].color = rgba, (*srgb(mix), 1)
            l.new(tex.outputs[0], r.inputs[0]), l.new(r.outputs[0], b.inputs["Base Color"])
    MATS[key] = m
    return m


def add(mesh_or_curve, m, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1), smooth=True):
    o = bpy.data.objects.new("o", mesh_or_curve)
    o.location, o.rotation_euler, o.scale = loc, rot, scale
    bpy.context.scene.collection.objects.link(o)
    if m:
        o.data.materials.append(m)
    if smooth and hasattr(o.data, "polygons"):
        o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    return o


def mesh(build):
    bm = bmesh.new()
    build(bm)
    me = bpy.data.meshes.new("m")
    bm.to_mesh(me)
    bm.free()
    return me


def box(center, dims, m, bevel=.02, rot=(0, 0, 0)):
    def b(bm):
        bmesh.ops.create_cube(bm, size=1)
        bmesh.ops.scale(bm, vec=Vector(dims), verts=bm.verts)
        w = min(bevel, min(dims) * .48)
        if w > 0:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=w, segments=4, profile=.5, affect="EDGES")
    o = add(mesh(b), m, center, rot)
    return o


def lathe(profile, m, loc, steps=48, scale=1., rot=(0, 0, 0), ripple=0., waves=0, twist=0.):
    """輪郭（半径, 高さ）を回した形。ripple / waves でひだ"""
    vs, fs, n = [], [], len(profile)
    for j, (r, z) in enumerate(profile):
        for i in range(steps):
            a = i / steps * math.tau
            k = 1 + ripple * math.cos(a * waves + twist * j) if waves else 1
            vs.append((r * k * math.cos(a) * scale, r * k * math.sin(a) * scale, z * scale))
    for j in range(n - 1):
        for i in range(steps):
            fs.append((j * steps + i, j * steps + (i + 1) % steps, (j + 1) * steps + (i + 1) % steps, (j + 1) * steps + i))
    me = bpy.data.meshes.new("l")
    me.from_pydata(vs, [], fs)
    return add(me, m, loc, rot)


def cylinder(loc, r, h, m, bevel=.01, rot=(0, 0, 0), top=None):
    t = r if top is None else top
    b = min(bevel, h * .45, r * .45)
    return lathe([(0, 0), (r - b, 0), (r - b * .3, b * .3), (r, b), (t, h - b), (t - b * .3, h - b * .3), (t - b, h), (0, h)], m, loc, rot=rot)


def ball(loc, r, m, scale=(1, 1, 1), rot=(0, 0, 0), detail=3):
    return add(mesh(lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=r)), m, loc, rot, scale)


def tube(points, r, m, closed=False, smooth=True):
    c = bpy.data.curves.new("t", "CURVE")
    c.dimensions, c.bevel_depth, c.bevel_resolution = "3D", r, 4
    s = c.splines.new("NURBS" if smooth else "POLY")
    s.points.add(len(points) - 1)
    for p, q in zip(s.points, points):
        p.co = (*q, 1)
    if smooth:
        s.use_endpoint_u, s.order_u = True, 3
    s.use_cyclic_u = closed
    return add(c, m)


def polygon(points, m, thick=.02, loc=(0, 0, 0), rot=(0, 0, 0), bevel=0.):
    """xz 平面の形を、手前へ thick だけ押し出す"""
    def b(bm):
        f = bm.faces.new([bm.verts.new((x, 0, z)) for x, z in points])
        g = bmesh.ops.extrude_face_region(bm, geom=[f])
        bmesh.ops.translate(bm, vec=(0, -thick, 0), verts=[v for v in g["geom"] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if bevel:
            bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_length() > bevel * 2.5], offset=bevel, segments=2, affect="EDGES")
    return add(mesh(b), m, loc, rot, smooth=False)


def text(s, loc, h, m, depth=.004, font=None):
    c = bpy.data.curves.new("s", "FONT")
    c.body, c.size, c.extrude, c.align_x, c.align_y = s, h, depth, "CENTER", "CENTER"
    if font:
        c.font = bpy.data.fonts.load(font)
    return add(c, m, loc, (math.pi / 2, 0, 0))


def puff(loc, r, m, n=9, flat=.7, seed=0, detail=3, spread=1.):
    """もこもこ（雲・木・花のかたまり）"""
    g = random.Random(seed)
    loc = Vector(loc)
    ball(loc, r * .78, m, (1.15, 1, flat), detail=detail)
    for i in range(n):
        a, e = i / n * math.tau + g.uniform(-.3, .3), g.uniform(-.25, .75)
        q = Vector((math.cos(a) * math.cos(e) * 1.05 * spread, math.sin(a) * math.cos(e) * .7, math.sin(e) * flat))
        ball(loc + q * r * .72, r * g.uniform(.36, .56), m, (1, 1, flat ** .4), detail=detail)


def scatter(loc, r, m, n, s, seed=0, scale=(1, 1, .8), detail=1, squash=(1, 1, .5)):
    """かたまりの表面に小さな粒（花びら・葉）をまく"""
    g = random.Random(seed)
    me = mesh(lambda bm: bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1))
    for _ in range(n):
        v = Vector((g.gauss(0, 1), g.gauss(0, 1), g.gauss(0, 1))).normalized()
        q = Vector(loc) + Vector((v.x * scale[0], v.y * scale[1], v.z * scale[2])) * r * g.uniform(.86, 1.06)
        k = s * g.uniform(.6, 1.25)
        o = add(me.copy() if False else me, None, q, (g.uniform(0, 6), g.uniform(0, 6), g.uniform(0, 6)), tuple(k * v for v in squash))
        if not me.materials:
            me.materials.append(m)


# ---- お菓子 -----------------------------------------------------------------

CREAM = "FFF6EA"


def swirl(loc, r, m, turns=3):
    """しぼったクリーム"""
    lathe([(0, 0), (r, 0), (r * 1.02, r * .25), (r * .80, r * .48), (r * .82, r * .62), (r * .56, r * .86), (r * .56, r * .98), (r * .24, r * 1.25), (0, r * 1.45)],
          m, loc, ripple=.07, waves=7, twist=.5)


def berry(loc, r, color="E8323C"):
    lathe([(0, 0), (r * .8, r * .1), (r, r * .5), (r * .82, r * 1.1), (r * .4, r * 1.7), (0, r * 1.95)], mat(color, .28, .6), loc, steps=20)


def cupcake(loc, s, cream="F7A8BC", cup="F6D9C4", top="E8323C"):
    x, y, z = loc
    lathe([(0, 0), (.36, 0), (.40, .04), (.50, .52), (0, .52)], mat(cup, .7), loc, scale=s, ripple=.04, waves=16, steps=96)
    swirl((x, y, z + .5 * s), .52 * s, mat(cream, .4, .2))
    if top:
        ball((x, y, z + 1.27 * s), .13 * s, mat(top, .2, .8))


def tart(loc, s, fruit="F6B93B", crust="D9A066"):
    x, y, z = loc
    lathe([(0, 0), (.42, 0), (.52, .26), (.46, .28), (0, .24)], mat(crust, .7), loc, scale=s, ripple=.05, waves=14, steps=84)
    for i in range(6):
        a = i / 6 * math.tau
        ball((x + math.cos(a) * .27 * s, y + math.sin(a) * .27 * s, z + .34 * s), .15 * s, mat(fruit, .2, .8))
    ball((x, y, z + .42 * s), .16 * s, mat(fruit, .2, .8))


def macaron(loc, s, color="F7A8BC", fill=CREAM):
    x, y, z = loc
    m = mat(color, .5)
    dome = [(0, .20), (.30, .185), (.44, .12), (.50, .04), (.50, 0), (0, 0)]
    lathe([(0, 0), (.50, 0), (.50, .04), (.46, .12), (.46, .14), (0, .14)], m, (x, y, z), scale=s)
    cylinder((x, y, z + .13 * s), .45 * s, .10 * s, mat(fill, .5), .03 * s)
    lathe(dome, m, (x, y, z + .22 * s), scale=s)


def cake(loc, s, side=CREAM, glaze="F48BA6", top="E8323C", tall=.5, drip=True):
    x, y, z = loc
    cylinder(loc, .5 * s, tall * s, mat(side, .5), .05 * s)
    if drip:
        g = mat(glaze, .25, .6)
        cylinder((x, y, z + (tall - .10) * s), .515 * s, .13 * s, g, .05 * s)
        for i in range(14):
            a = i / 14 * math.tau
            ball((x + math.cos(a) * .495 * s, y + math.sin(a) * .495 * s, z + (tall - .10 - (i * 37 % 10) * .008) * s), .055 * s, g, (1, 1, 1.9), detail=2)
    for i in range(8):
        a = i / 8 * math.tau
        px, py = x + math.cos(a) * .36 * s, y + math.sin(a) * .36 * s
        swirl((px, py, z + (tall + .02) * s), .10 * s, mat(CREAM, .4, .2))
    if top:
        for dx, dy in ((0, 0), (.15, .04), (-.14, .06), (.02, -.15)):
            berry((x + dx * s, y + dy * s, z + (tall + .02) * s), .10 * s, top)


def stand(loc, r, h, m):
    """足つきのお皿。上の面の高さを返す"""
    x, y, z = loc
    lathe([(0, 0), (r * .5, 0), (r * .48, .012), (r * .12, .03), (r * .08, h * .5), (r * .12, h - .03), (r * .9, h - .015), (r, h - .008), (r, h + .006), (r * .92, h), (0, h)], m, loc)
    return z + h


def glass_drink(loc, s, color, straw="FFFFFF"):
    x, y, z = loc
    cylinder((x, y, z + .02 * s), .17 * s, .46 * s, mat(color, .1, .8, glow=.15), .02 * s, top=.21 * s)
    cylinder((x, y, z + .44 * s), .21 * s, .06 * s, mat("FFFFFF", .5), .02 * s)
    lathe([(.19, 0), (.24, .62), (.225, .62), (.18, .02)], mat("F4FCFF", glass=True), loc, scale=s)
    tube([(x, y, z + .3 * s), (x + .12 * s, y, z + .85 * s)], .022 * s, mat(straw, .5), smooth=False)
    ball((x - .14 * s, y, z + .60 * s), .12 * s, mat("FFD84A", .35), (1, .25, 1))


# ---- 店の部品 ---------------------------------------------------------------

def pot(loc, r, h, m, rim=True):
    lathe([(0, 0), (r * .72, 0), (r * .78, .02), (r, h - .04), (r * 1.07, h - .035), (r * 1.07, h), (r * .93, h), (r * .9, h - .04), (0, h - .04)], m, loc)


def leaf(base, tip, width, m, bend=.2):
    """根元から先へしなる葉"""
    base, tip = Vector(base), Vector(tip)
    d = tip - base
    up = Vector((0, 0, 1))
    side = d.cross(up)
    side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
    vs, fs, n = [], [], 10
    for i in range(n + 1):
        t = i / n
        c = base + d * t + up * (math.sin(t * math.pi) * bend * d.length)
        w = width * math.sin(min(t * 1.1 + .08, 1) * math.pi) ** .7
        vs += [c - side * w + up * w * .25, c, c + side * w + up * w * .25]
        if i:
            a = (i - 1) * 3
            fs += [(a, a + 1, a + 4, a + 3), (a + 1, a + 2, a + 5, a + 4)]
    me = bpy.data.meshes.new("leaf")
    me.from_pydata(vs, [], fs)
    return add(me, m)


def bush(loc, r, h, colors, n=26, width=.05, seed=1):
    """鉢植えの葉"""
    g = random.Random(seed)
    for i in range(n):
        a, k = g.uniform(0, math.tau), g.uniform(.25, 1)
        tip = Vector(loc) + Vector((math.cos(a) * r * k, math.sin(a) * r * k * .8, h * g.uniform(.45, 1) * (1.15 - k * .5)))
        leaf(loc, tip, width * g.uniform(.7, 1.2), mat(g.choice(colors), .5, .15), g.uniform(.1, .35))


def curtain(x0, x1, z0, z1, y, m, folds=7, depth=.05, gather=None):
    """ひだのあるカーテン。gather = (高さ, 寄せる側 -1/1) でしばる"""
    vs, fs, nx, nz = [], [], folds * 10, 24
    for j in range(nz + 1):
        z = z1 + (z0 - z1) * j / nz
        for i in range(nx + 1):
            t = i / nx
            w = 1.
            if gather:
                w = 1 - .55 * math.exp(-((z - gather[0]) / ((z1 - z0) * .22)) ** 2)
            cx = t if not gather else (t * w if gather[1] < 0 else 1 - (1 - t) * w)
            vs.append((x0 + (x1 - x0) * cx, y + math.sin(t * folds * math.tau) * depth, z))
            if i and j:
                a = j * (nx + 1) + i
                fs.append((a - nx - 2, a - nx - 1, a, a - 1))
    me = bpy.data.meshes.new("c")
    me.from_pydata(vs, [], fs)
    return add(me, m)


def stripes(o, a, b, count, axis="x"):
    """物の幅を count 等分した 2 色のしま"""
    m, n, l, shader, _ = blank("stripe")
    co, sep = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeSeparateXYZ")
    mul, frac, gt, mx = n.new("ShaderNodeMath"), n.new("ShaderNodeMath"), n.new("ShaderNodeMath"), n.new("ShaderNodeMix")
    mul.operation, frac.operation, gt.operation = "MULTIPLY", "FRACT", "GREATER_THAN"
    mul.inputs[1].default_value, gt.inputs[1].default_value = count / 2, .5
    mx.data_type = "RGBA"
    mx.inputs[6].default_value, mx.inputs[7].default_value = (*srgb(a), 1), (*srgb(b), 1)
    l.new(co.outputs["Generated"], sep.inputs[0])
    l.new(sep.outputs["XYZ".index(axis.upper())], mul.inputs[0]), l.new(mul.outputs[0], frac.inputs[0]), l.new(frac.outputs[0], gt.inputs[0])
    l.new(gt.outputs[0], mx.inputs[0]), l.new(mx.outputs[2], shader.inputs["Base Color"])
    shader.inputs["Roughness"].default_value = .8
    o.data.materials.clear()
    o.data.materials.append(m)
    return o


def display_case(x0, x1, y, depth, base, frame, trim, fill, light, base_h=.62, top_h=1.18):
    """ガラスのショーケース。fill(段, 場所) がお菓子を置く"""
    cx, w = (x0 + x1) / 2, x1 - x0
    box((cx, y, base_h / 2), (w, depth, base_h), mat(base, .5), .02)
    for i in range(3):                                                           # 扉のくぼみ
        pw = w / 3
        box((x0 + pw * (i + .5), y - depth / 2 - .004, base_h * .48), (pw * .78, .02, base_h * .66), mat(trim, .5), .015)
        box((x0 + pw * (i + .5), y - depth / 2 - .012, base_h * .48), (pw * .66, .02, base_h * .56), mat(base, .5), .015)
    box((cx, y, base_h + .02), (w + .05, depth + .06, .05), mat("FFF8F0", .3, .4), .02)
    z0, z1 = base_h + .045, top_h
    mid = (z0 + z1) / 2
    box((cx, y + depth / 2 - .01, mid), (w, .02, z1 - z0), mat("FFF4E2", .6), .003)
    shelf = mat("F2FBFF", .1, .6, alpha=.75)
    box((cx, y + .03, mid), (w - .04, depth - .12, .014), shelf, .004)
    m = mat(frame, .3, .4)
    box((cx, y + .02, z1), (w + .04, depth - .02, .035), m, .015)
    for x in (x0, x1):
        tube([(x, y - depth / 2 + .01, z0), (x, y - depth / 2 + .01, z1 - .16), (x, y - depth / 2 + .05, z1), (x, y + depth / 2, z1)], .014, m)
    glass = mat("F8FEFF", glass=True)
    box((cx, y - depth / 2 + .012, (z0 + z1) / 2 - .06), (w, .006, z1 - z0 - .14), glass, 0)
    for z in (z1 - .025, mid - .012):                                            # 中のあかり
        box((cx, y - depth / 2 + .08, z), (w - .06, .03, .010), mat("FFE7BC", glow=light), .003)
    n = max(3, int(w / .17))
    for row, z in enumerate((z0 + .005, mid + .01)):
        for back in (0, 1):
            for i in range(n):
                fill(row, (x0 + .09 + (w - .18) * i / (n - 1), y - .10 + back * .17, z), i + back * 2)


def round_table(loc, r, h, top, leg):
    x, y, z = loc
    cylinder((x, y, z + h - .05), r, .05, mat(top, .35, .4), .02)
    cylinder((x, y, z), .035, h, mat(leg, .4), .005)
    cylinder((x, y, z), r * .55, .03, mat(leg, .4), .012)


def stool(loc, r, h, seat, leg):
    x, y, z = loc
    cylinder((x, y, z + h - .07), r, .08, mat(seat, .6, sheen=.3), .035)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        tube([(x + math.cos(a) * r * .55, y + math.sin(a) * r * .55, z + h - .05), (x + math.cos(a) * r * .95, y + math.sin(a) * r * .95, z)], .018, mat(leg, .5), smooth=False)
    c = [(x + math.cos(i / 12 * math.tau) * r * .82, y + math.sin(i / 12 * math.tau) * r * .82, z + h * .32) for i in range(12)]
    tube(c, .012, mat(leg, .5), closed=True)


def bunting(a, b, sag, colors, m_cord, n=9, s=.13):
    a, b = Vector(a), Vector(b)
    pt = lambda t: a.lerp(b, t) - Vector((0, 0, sag * 4 * t * (1 - t)))
    tube([pt(i / 16) for i in range(17)], .006, m_cord)
    for i in range(n):
        p = pt((i + .5) / n)
        polygon([(-s * .5, 0), (s * .5, 0), (0, -s * 1.15)], mat(colors[i % len(colors)], .8), .008, p, (0, rnd.uniform(-.06, .06), 0))


def stars(n, d, x0=0, x1=548, y0=0, y1=150, seed=4):
    """遠くの空にちらばる星"""
    g = random.Random(seed)
    for _ in range(n):
        ball(P(g.uniform(x0, x1), g.uniform(y0, y1), d), size(g.uniform(.7, 1.9), d), mat(g.choice(("FFF6D8", "FFFFFF", "DDE6FF")), glow=g.uniform(6, 14)), detail=1)


def moon(p, r, m, crescent=True):
    """三日月"""
    n = 28
    out = [(math.cos(a) * r, math.sin(a) * r) for a in (math.radians(-60 + 300 * i / n - 90 - 60) for i in range(n + 1))]
    if not crescent:
        return ball(p, r, m, detail=4)
    a0, a1 = math.radians(70), math.radians(290)
    out = [(math.cos(a0 + (a1 - a0) * i / n) * r, math.sin(a0 + (a1 - a0) * i / n) * r) for i in range(n + 1)]
    c = r * .62
    b0 = math.atan2(out[-1][1], out[-1][0] - c)
    b1 = math.atan2(out[0][1], out[0][0] - c)
    k = math.hypot(out[0][0] - c, out[0][1])
    b0, b1 = b0 % math.tau, b1 % math.tau
    out += [(c + math.cos(b0 + (b1 - b0) * i / n) * k, math.sin(b0 + (b1 - b0) * i / n) * k) for i in range(1, n)]
    return polygon(out, m, r * .12, p, (0, math.radians(-25), 0))


def star_shape(r, inner=.52, n=5):
    return [(math.sin(i * math.pi / n) * (r if i % 2 == 0 else r * inner), math.cos(i * math.pi / n) * (r if i % 2 == 0 else r * inner)) for i in range(2 * n)]


# ---- 光と書き出し -----------------------------------------------------------

def world(top, horizon, strength):
    w = bpy.data.worlds.new("w")
    bpy.context.scene.world = w
    w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    n.clear()
    bg = n.new("ShaderNodeBackground")
    l.new(bg.outputs[0], n.new("ShaderNodeOutputWorld").inputs[0])
    co, sep, ramp = n.new("ShaderNodeTexCoord"), n.new("ShaderNodeSeparateXYZ"), n.new("ShaderNodeValToRGB")
    l.new(co.outputs["Generated"], sep.inputs[0]), l.new(sep.outputs[2], ramp.inputs[0])
    ramp.color_ramp.elements[0].color, ramp.color_ramp.elements[0].position = (*srgb(horizon), 1), 0
    ramp.color_ramp.elements[1].color, ramp.color_ramp.elements[1].position = (*srgb(top), 1), .22
    l.new(ramp.outputs[0], bg.inputs[0])
    bg.inputs[1].default_value = strength


def sun(direction, color, strength, soft=6):
    d = bpy.data.lights.new("sun", "SUN")
    d.energy, d.color, d.angle = strength, srgb(color), math.radians(soft)
    o = bpy.data.objects.new("sun", d)
    o.rotation_euler = Vector(direction).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.collection.objects.link(o)


def area(loc, target, s, color, power):
    d = bpy.data.lights.new("area", "AREA")
    d.energy, d.color, d.size = power, srgb(color), s
    o = bpy.data.objects.new("area", d)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    o.visible_camera = False
    bpy.context.scene.collection.objects.link(o)


def point(loc, color, power, r=.06):
    d = bpy.data.lights.new("point", "POINT")
    d.energy, d.color, d.shadow_soft_size = power, srgb(color), r
    o = bpy.data.objects.new("point", d)
    o.location = loc
    bpy.context.scene.collection.objects.link(o)


def shoot(path, percent=100, samples=192, exposure=0., focus=3.6, fstop=2., crop=None):
    """crop = 絵の上から、どこまで描くか（幅 548 の座標。お話の横長の絵に使う）"""
    s = bpy.context.scene
    if crop:
        s.render.use_border = s.render.use_crop_to_border = True
        s.render.border_min_y = 1 - crop / H
    cam = bpy.data.cameras.new("cam")
    o = bpy.data.objects.new("cam", cam)
    s.collection.objects.link(o)
    s.camera = o
    o.location, o.rotation_euler = (0, 0, EYE), (math.pi / 2, 0, 0)
    cam.sensor_fit, cam.sensor_width, cam.lens = "HORIZONTAL", 36, 36 / SPAN
    cam.shift_y = -(H / 2 - HORIZON) / W
    cam.clip_end = 500
    cam.dof.use_dof, cam.dof.focus_distance, cam.dof.aperture_fstop = True, focus, fstop
    s.render.engine = "CYCLES"
    p = bpy.context.preferences.addons["cycles"].preferences
    p.compute_device_type = "METAL"
    p.get_devices()
    for d in p.devices:
        d.use = d.type == "METAL"
    c = s.cycles
    c.device, c.samples, c.use_denoising, c.max_bounces = "GPU", samples, True, 8
    c.transparent_max_bounces, c.sample_clamp_indirect = 16, 6
    s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 1882, 3090, percent
    s.view_settings.view_transform = "Khronos PBR Neutral"
    s.view_settings.exposure = exposure
    s.render.image_settings.file_format = "PNG"
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
