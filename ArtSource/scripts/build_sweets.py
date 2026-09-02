"""スイーツ 3D モデルの手続き生成スクリプト（Blender ヘッドレス実行用）。

実行例:
  /Applications/Blender.app/Contents/MacOS/Blender -b -P ArtSource/scripts/build_sweets.py

規約:
  - 直径 1 m・原点は中心で作成（Unity 側で SweetData.radius に応じて自動スケール）
  - 顔はモデルに含めない（Unity の SweetFace が顔クアッドを被せる）
  - .blend は ArtSource/Sweets/ へ、FBX は PoittoSweets/Assets/Models/Sweets/ へ出力
  - 色は sRGB(0-255) で指定し、Blender へはリニアに変換して渡す
    （Unity の FBX インポータがリニア→sRGB に戻すので、Unity 側で指定色そのままになる）
  - 1 モデル 1 メッシュ。パーツごとにマテリアルスロットを分ける（Unity 側で Model_<名前>.mat に同期）

形状の参照: image.png（モック）。500〜2,000 tris / 個。
"""
import math
import os
import random
import sys

import bmesh
import bpy

ART_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))  # ArtSource/
REPO_ROOT = os.path.dirname(ART_ROOT)
FBX_DIR = os.path.join(REPO_ROOT, "PoittoSweets", "Assets", "Models", "Sweets")
BLEND_DIR = os.path.join(ART_ROOT, "Sweets")
TEX_DIR = os.path.join(REPO_ROOT, "PoittoSweets", "Assets", "Textures")

TAU = math.tau


# ----------------------------------------------------------------------
# ユーティリティ
# ----------------------------------------------------------------------

def srgb(r, g, b):
    """sRGB 0-255 → リニア 0-1"""
    def to_lin(c):
        c /= 255.0
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    return (to_lin(r), to_lin(g), to_lin(b))


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block_list in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for block in list(block_list):
            if block.users == 0:
                block_list.remove(block)


def make_material(name, color, roughness=0.45, image_path=None):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if not mat.node_tree:
        mat.use_nodes = True  # Blender 5.0 では deprecated だがノードツリー生成に必要
    nt = mat.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf is None:
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
        out = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
        if out is None:
            out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    if image_path:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(image_path, check_existing=True)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


class MeshBuilder:
    """頂点・面・面ごとのマテリアル index・UV を貯めて Blender オブジェクトにする"""

    def __init__(self):
        self.verts = []
        self.faces = []
        self.face_mats = []
        self.face_uvs = []  # 面ごとの [(u,v), ...]（None = UV なし）

    def vert(self, co):
        self.verts.append(tuple(co))
        return len(self.verts) - 1

    def face(self, idx, mat, uv=None):
        self.faces.append(tuple(idx))
        self.face_mats.append(mat)
        self.face_uvs.append(uv)

    # --- 回転体 ---------------------------------------------------------
    def lathe(self, profile, segments, mat, radial=None, uv_v=None, center=(0.0, 0.0), phase=0.0):
        """profile: [(r, z), ...] を Z 軸まわりに回転。r=0 は極（1 頂点）。
        radial(angle, i, r, z) -> 半径倍率。uv_v: プロファイル点ごとの v（None なら UV なし）"""
        rings = []
        for i, (r, z) in enumerate(profile):
            if r < 1e-6:
                rings.append([self.vert((center[0], center[1], z))])
                continue
            ring = []
            for s in range(segments):
                ang = TAU * s / segments + phase
                rr = r * (radial(ang, i, r, z) if radial else 1.0)
                ring.append(self.vert((center[0] + rr * math.cos(ang), center[1] + rr * math.sin(ang), z)))
            rings.append(ring)
        for i in range(len(profile) - 1):
            a, b = rings[i], rings[i + 1]
            va = uv_v[i] if uv_v else None
            vb = uv_v[i + 1] if uv_v else None
            for s in range(segments):
                s2 = (s + 1) % segments
                u0, u1 = s / segments, (s + 1) / segments
                if len(a) == 1 and len(b) > 1:
                    uv = [((u0 + u1) / 2, va), (u0, vb), (u1, vb)] if uv_v else None
                    self.face((a[0], b[s], b[s2]), mat, uv)
                elif len(a) > 1 and len(b) == 1:
                    uv = [(u0, va), ((u0 + u1) / 2, vb), (u1, va)] if uv_v else None
                    self.face((a[s], b[0], a[s2]), mat, uv)
                elif len(a) > 1 and len(b) > 1:
                    uv = [(u0, va), (u0, vb), (u1, vb), (u1, va)] if uv_v else None
                    self.face((a[s], b[s], b[s2], a[s2]), mat, uv)
        return rings

    # --- 緯度経度球（半径関数つき）-----------------------------------------
    def sphere(self, radius, mat, segments=32, rings=16, scale=(1, 1, 1), center=(0, 0, 0), radius_fn=None):
        profile = []
        for i in range(rings + 1):
            t = i / rings
            th = math.pi * t
            profile.append((math.sin(th), math.cos(th)))  # (r, z) 単位球
        ring_ids = []
        for i, (r, z) in enumerate(profile):
            if i == 0 or i == rings:
                ring_ids.append([self.vert((center[0], center[1], center[2] + z * radius * scale[2]))])
                continue
            ring = []
            for s in range(segments):
                ang = TAU * s / segments
                k = radius_fn(ang, math.pi * i / rings) if radius_fn else 1.0
                ring.append(self.vert((
                    center[0] + r * math.cos(ang) * radius * scale[0] * k,
                    center[1] + r * math.sin(ang) * radius * scale[1] * k,
                    center[2] + z * radius * scale[2] * k,
                )))
            ring_ids.append(ring)
        for i in range(rings):
            a, b = ring_ids[i], ring_ids[i + 1]
            for s in range(segments):
                s2 = (s + 1) % segments
                if len(a) == 1:
                    self.face((a[0], b[s], b[s2]), mat)
                elif len(b) == 1:
                    self.face((a[s], b[0], a[s2]), mat)
                else:
                    self.face((a[s], b[s], b[s2], a[s2]), mat)

    # --- パス沿いのチューブ（両端を蓋で閉じる）-----------------------------
    def tube(self, points, radii, mat, ring_segments=10):
        n = len(points)
        tangents = []
        for i in range(n):
            p0 = points[max(i - 1, 0)]
            p1 = points[min(i + 1, n - 1)]
            t = _norm(_sub(p1, p0))
            tangents.append(t)
        # 平行移動フレーム
        ref = (0, 0, 1) if abs(tangents[0][2]) < 0.9 else (1, 0, 0)
        normal = _norm(_cross(tangents[0], ref))
        rings = []
        for i in range(n):
            if i > 0:
                normal = _norm(_sub(normal, _mul(tangents[i], _dot(normal, tangents[i]))))
            binorm = _cross(tangents[i], normal)
            ring = []
            for s in range(ring_segments):
                ang = TAU * s / ring_segments
                off = _add(_mul(normal, math.cos(ang) * radii[i]), _mul(binorm, math.sin(ang) * radii[i]))
                ring.append(self.vert(_add(points[i], off)))
            rings.append(ring)
        for i in range(n - 1):
            a, b = rings[i], rings[i + 1]
            for s in range(ring_segments):
                s2 = (s + 1) % ring_segments
                self.face((a[s], b[s], b[s2], a[s2]), mat)
        # 蓋
        c0 = self.vert(points[0])
        c1 = self.vert(points[-1])
        for s in range(ring_segments):
            s2 = (s + 1) % ring_segments
            self.face((c0, rings[0][s2], rings[0][s]), mat)
            self.face((c1, rings[-1][s], rings[-1][s2]), mat)

    # --- X 軸方向の円柱（両端は平面 UV の蓋）-----------------------------
    def cylinder_y(self, radius, length, segments, side_mat, cap_mat, radial=None, center=(0, 0, 0)):
        """Y 軸方向の円柱（Blender Y = Unity Z。断面がカメラ側を向く）"""
        xs = (-length / 2, length / 2)
        rings = []
        for x in xs:
            ring = []
            for s in range(segments):
                ang = TAU * s / segments
                rr = radius * (radial(ang) if radial else 1.0)
                ring.append(self.vert((center[0] + rr * math.cos(ang), center[1] + x, center[2] + rr * math.sin(ang))))
            rings.append(ring)
        a, b = rings
        for s in range(segments):
            s2 = (s + 1) % segments
            self.face((a[s], a[s2], b[s2], b[s]), side_mat)
        for k, ring in enumerate(rings):
            c = self.vert((center[0], center[1] + xs[k], center[2]))
            for s in range(segments):
                s2 = (s + 1) % segments
                v0, v1 = self.verts[ring[s]], self.verts[ring[s2]]
                def uv_of(v):
                    return (0.5 + (v[0] - center[0]) / (2 * radius), 0.5 + (v[2] - center[2]) / (2 * radius))
                if k == 0:
                    self.face((c, ring[s2], ring[s]), cap_mat, [(0.5, 0.5), uv_of(v1), uv_of(v0)])
                else:
                    self.face((c, ring[s], ring[s2]), cap_mat, [(0.5, 0.5), uv_of(v0), uv_of(v1)])

    # --- Blender オブジェクト化 --------------------------------------------
    def build(self, name, materials):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        mesh.validate()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        for m in materials:
            obj.data.materials.append(m)
        for poly, mi in zip(mesh.polygons, self.face_mats):
            poly.material_index = mi
            poly.use_smooth = True
        uv_layer = mesh.uv_layers.new(name="UVMap")
        for poly, uvs in zip(mesh.polygons, self.face_uvs):
            if uvs is None:
                continue
            for corner, loop_index in enumerate(poly.loop_indices):
                uv_layer.data[loop_index].uv = uvs[corner]
        # 法線を外向きに揃える
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
        print(f"[build_sweets] {name}: {len(mesh.vertices)} verts, {tris} tris")
        return obj


def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def _add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def _mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def _norm(a):
    l = math.sqrt(max(_dot(a, a), 1e-12))
    return (a[0] / l, a[1] / l, a[2] / l)


def export(obj, name):
    os.makedirs(FBX_DIR, exist_ok=True)
    os.makedirs(BLEND_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND_DIR, f"{name}.blend"))
    bpy.ops.export_scene.fbx(filepath=os.path.join(FBX_DIR, f"{name}.fbx"), use_selection=False)
    print(f"[build_sweets] exported: {name}")


def smooth_noise(seed):
    """角度 2 変数の滑らかなノイズ（正弦の重ね合わせ）。-1..1 程度"""
    rng = random.Random(seed)
    terms = [(rng.randint(2, 5), rng.randint(1, 4), rng.uniform(0, TAU), rng.uniform(0, TAU), rng.uniform(0.4, 1.0))
             for _ in range(5)]
    def fn(a, b):
        return sum(w * math.sin(f * a + p) * math.sin(g * b + q) for f, g, p, q, w in terms) / 2.5
    return fn


# ----------------------------------------------------------------------
# T1 マカロン
# ----------------------------------------------------------------------

def build_t01_macaron():
    clear_scene()
    albedo = os.path.join(TEX_DIR, "Macaron_Albedo.png")
    body = make_material("MacaronBody", (1, 1, 1), roughness=0.4, image_path=albedo)
    mb = MeshBuilder()
    segments = 36

    # ぽってりした上シェル（頂部 → 外周 → ピエ → 裏面）。v はテクスチャの縦位置（1=頂部, 0.30=ピエ下端）
    top = [
        (0.000, 0.395, 1.00),
        (0.150, 0.390, 0.96),
        (0.290, 0.368, 0.90),
        (0.400, 0.325, 0.82),
        (0.470, 0.262, 0.72),
        (0.500, 0.195, 0.62),
        (0.497, 0.148, 0.54),
        (0.478, 0.118, 0.46),  # ピエ（ひだ帯）
        (0.455, 0.096, 0.38),
        (0.430, 0.086, 0.32),
        (0.300, 0.094, 0.31),
        (0.000, 0.100, 0.30),
    ]
    ripple = smooth_noise(11)

    def pied(ang, i, r, z):
        if 0.085 <= abs(z) <= 0.125:
            return 1.0 + 0.020 * math.sin(14 * ang) + 0.012 * ripple(ang * 3, z * 40)
        return 1.0

    prof = [(r, z) for r, z, _ in top]
    uvv = [v for _, _, v in top]
    mb.lathe(prof, segments, 0, radial=pied, uv_v=uvv)
    mb.lathe([(r, -z) for r, z in prof], segments, 0, radial=pied, uv_v=uvv, phase=0.05)

    # クリーム層（外周がわずかに膨らむ）。v 0.25 → 0.02
    cream = [(0.0, 0.082, 0.25), (0.30, 0.082, 0.22), (0.44, 0.070, 0.18), (0.462, 0.030, 0.14),
             (0.462, -0.030, 0.10), (0.44, -0.070, 0.06), (0.30, -0.082, 0.03), (0.0, -0.082, 0.02)]
    mb.lathe([(r, z) for r, z, _ in cream], segments, 0, uv_v=[v for _, _, v in cream])

    obj = mb.build("Sweet_T01_Macaron", [body])
    export(obj, "Sweet_T01_Macaron")


# ----------------------------------------------------------------------
# T2 チョコシュー
# ----------------------------------------------------------------------

def build_t02_choux():
    clear_scene()
    puff = make_material("ChouxPuff", srgb(232, 178, 98), roughness=0.6)
    choco = make_material("ChouxChoco", srgb(84, 44, 22), roughness=0.25)
    mb = MeshBuilder()

    # でこぼこのシュー生地（つぶれた球 + ノイズ）
    bump = smooth_noise(21)
    bump2 = smooth_noise(22)
    def puff_r(ang, th):
        return 1.0 + 0.028 * bump(ang, th * 2) + 0.018 * bump2(ang * 2, th * 3)
    mb.sphere(0.5, 0, segments=36, rings=18, scale=(1.0, 0.97, 0.70), center=(0, 0, -0.09), radius_fn=puff_r)

    # チョコがけ: 上の帽子。下端は 7 本の垂れで波打つ。頂部に小さなツノ
    drips = 7
    def drip_edge(ang):
        s = max(0.0, math.sin(drips * ang + 0.3))
        return s ** 1.6
    # プロファイル (r, z)。最後の 3 リングは z を角度で変える（垂れ）
    cap_profile = [
        (0.000, 0.47), (0.035, 0.43), (0.09, 0.40), (0.20, 0.37), (0.31, 0.33), (0.39, 0.28), (0.44, 0.22),
        (0.46, 0.16), (0.45, 0.10),
    ]
    rings = []
    seg = 42
    for i, (r, z) in enumerate(cap_profile):
        if r < 1e-6:
            rings.append([mb.vert((0, 0, z))])
            continue
        ring = []
        for s in range(seg):
            ang = TAU * s / seg
            zz = z
            if i >= 6:  # 垂れ: 下端ほど大きく
                depth = (i - 5) / 3.0
                zz = z - 0.13 * depth * drip_edge(ang)
            rr = r * (1.0 + 0.01 * math.sin(3 * ang + 1))
            ring.append(mb.vert((rr * math.cos(ang), rr * math.sin(ang), zz)))
        rings.append(ring)
    # 裏面を閉じる（生地に埋まる）
    under = [mb.vert((0, 0, 0.0))]
    rings.append(under)
    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        for s in range(seg):
            s2 = (s + 1) % seg
            if len(a) == 1:
                mb.face((a[0], b[s], b[s2]), 1)
            elif len(b) == 1:
                mb.face((a[s], b[0], a[s2]), 1)
            else:
                mb.face((a[s], b[s], b[s2], a[s2]), 1)

    obj = mb.build("Sweet_T02_ChocoPuff", [puff, choco])
    export(obj, "Sweet_T02_ChocoPuff")


# ----------------------------------------------------------------------
# T3 カップケーキ
# ----------------------------------------------------------------------

def build_t03_cupcake():
    clear_scene()
    cup = make_material("CupcakeCup", srgb(98, 54, 30), roughness=0.55)
    cake = make_material("CupcakeCake", srgb(128, 76, 44), roughness=0.7)
    whip = make_material("CupcakeWhip", srgb(252, 244, 226), roughness=0.5)
    chip = make_material("CupcakeChip", srgb(70, 36, 18), roughness=0.3)
    mb = MeshBuilder()

    # ひだ付きカップ（上広がり）。ひだは 18 山
    def pleat(ang, i, r, z):
        return 1.0 + 0.030 * math.cos(18 * ang)
    cup_prof = [(0.0, -0.50), (0.27, -0.50), (0.30, -0.47), (0.36, -0.28), (0.41, -0.09), (0.42, -0.06),
                (0.40, -0.05), (0.0, -0.05)]
    mb.lathe(cup_prof, 36, 0, radial=pleat)
    # 生地のドーム
    mb.lathe([(0.0, 0.02), (0.20, 0.01), (0.34, -0.02), (0.39, -0.06), (0.0, -0.07)], 36, 1)

    # 渦巻きホイップ: らせんパスに沿ったチューブ
    pts, rad = [], []
    steps = 44
    for k in range(steps + 1):
        t = k / steps
        ang = TAU * 2.35 * t + 0.6
        R = 0.30 * (1 - t) ** 0.85 + 0.015
        z = -0.02 + 0.50 * t ** 0.92
        pts.append((R * math.cos(ang), R * math.sin(ang), z))
        rad.append(0.105 * (1 - 0.55 * t) + 0.012)
    mb.tube(pts, rad, 2, ring_segments=9)
    # 中央を埋める芯（下側の空洞隠し）
    mb.lathe([(0.0, 0.12), (0.18, 0.10), (0.24, 0.02), (0.20, -0.04), (0.0, -0.05)], 20, 2)

    # チョコチップ（渦の表面に散らす）
    rng = random.Random(5)
    for _ in range(7):
        t = rng.uniform(0.08, 0.85)
        ang = TAU * 2.35 * t + 0.6
        R = 0.30 * (1 - t) ** 0.85 + 0.015
        z = -0.02 + 0.50 * t ** 0.92
        r_tube = 0.105 * (1 - 0.55 * t) + 0.012
        # 外向き + 上向きにチューブ半径分オフセット
        ox = math.cos(ang) * 0.75
        oy = math.sin(ang) * 0.75
        c = (R * math.cos(ang) + ox * r_tube, R * math.sin(ang) + oy * r_tube, z + r_tube * 0.6)
        mb.sphere(0.028, 3, segments=8, rings=5, center=c)

    obj = mb.build("Sweet_T03_Cupcake", [cup, cake, whip, chip])
    export(obj, "Sweet_T03_Cupcake")


# ----------------------------------------------------------------------
# T4 ロールケーキ
# ----------------------------------------------------------------------

def build_t04_rollcake():
    clear_scene()
    end_tex = os.path.join(TEX_DIR, "RollEnd_Albedo.png")
    outer = make_material("RollOuter", srgb(104, 56, 28), roughness=0.5)
    end = make_material("RollEnd", (1, 1, 1), roughness=0.7, image_path=end_tex)
    whip = make_material("RollWhip", srgb(252, 244, 226), roughness=0.5)
    berry = make_material("RollBerry", srgb(226, 42, 48), roughness=0.3)
    leaf = make_material("RollLeaf", srgb(96, 150, 70), roughness=0.6)
    mb = MeshBuilder()

    R = 0.38
    # 本体（Y 軸方向 = Unity の奥行き。断面がカメラを向く）。表面はわずかに波打つ
    wob = smooth_noise(31)
    mb.cylinder_y(R, 0.88, 40, 0, 1, radial=lambda a: 1.0 + 0.008 * wob(a, 0.5), center=(0, 0, -0.12))

    # 上のホイップ（小さな 3 段の絞り）。全高が直径 1.0 に収まるサイズ
    top_z = -0.12 + R
    k = 0.55
    dollop = [(0.0, top_z + 0.30 * k), (0.05 * k, top_z + 0.29 * k), (0.09 * k, top_z + 0.25 * k), (0.06 * k, top_z + 0.215 * k),
              (0.13 * k, top_z + 0.19 * k), (0.16 * k, top_z + 0.14 * k), (0.12 * k, top_z + 0.105 * k), (0.19 * k, top_z + 0.08 * k),
              (0.21 * k, top_z + 0.03 * k), (0.17 * k, top_z - 0.01 * k), (0.0, top_z - 0.03)]
    def swirl(ang, i, r, z):
        return 1.0 + 0.06 * math.sin(5 * ang + z * 30)
    mb.lathe(dollop, 28, 2, radial=swirl, center=(0.0, 0.0))

    # いちご（ホイップの上）。丸みのある円錐 + 葉
    bz = top_z + 0.26 * k
    b = 0.62
    berry_prof = [(0.0, bz + 0.20 * b), (0.05 * b, bz + 0.185 * b), (0.09 * b, bz + 0.14 * b), (0.11 * b, bz + 0.08 * b),
                  (0.105 * b, bz + 0.02 * b), (0.08 * b, bz - 0.02 * b), (0.0, bz - 0.03 * b)]
    mb.lathe(berry_prof, 16, 3, center=(0.0, 0.0))
    mb.lathe([(0.0, bz + 0.215 * b), (0.13 * b, bz + 0.20 * b), (0.14 * b, bz + 0.19 * b), (0.0, bz + 0.18 * b)], 10, 4,
             radial=lambda a, i, r, z: 1.0 + 0.35 * max(0.0, math.cos(5 * a)), center=(0.0, 0.0))

    obj = mb.build("Sweet_T04_RollCake", [outer, end, whip, berry, leaf])
    export(obj, "Sweet_T04_RollCake")


if __name__ == "__main__":
    only = None
    if "--" in sys.argv:
        only = sys.argv[sys.argv.index("--") + 1:]
    builders = {
        "T01": build_t01_macaron,
        "T02": build_t02_choux,
        "T03": build_t03_cupcake,
        "T04": build_t04_rollcake,
    }
    for key, fn in builders.items():
        if only and key not in only:
            continue
        fn()
    print("[build_sweets] DONE")
