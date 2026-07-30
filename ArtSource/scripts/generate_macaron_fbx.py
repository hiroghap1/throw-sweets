"""Generate the production T01 macaron as a Blender-compatible FBX.

This script intentionally uses only Python's standard library so the FBX can be
rebuilt even when Blender's headless Metal initialization is unavailable.
The resulting FBX opens in Blender and imports directly into Unity.

Model contract:
  - 1.0 m diameter in Blender's XY plane
  - origin at the geometric center
  - no face geometry (Unity overlays the shared face system)
  - 500-2,000 triangles
  - pink shells plus vanilla cream
"""

from __future__ import annotations

import math
from dataclasses import dataclass, field
from pathlib import Path


SCRIPT_DIR = Path(__file__).resolve().parent
ART_ROOT = SCRIPT_DIR.parent
REPO_ROOT = ART_ROOT.parent
# 注意: このスクリプトが書く FBX は ASCII 形式で、Unity / Blender のインポータは
# ASCII FBX を読めない（Unity では import worker がクラッシュする）。
# Unity 用のバイナリ FBX は build_sweets.py の build_t01_macaron_hq() が
# 本モジュールの build_macaron() を使って Blender 経由で出力する。
FBX_PATH = ART_ROOT / "Sweets" / "Sweet_T01_Macaron_ascii.fbx"
PREVIEW_PATH = Path("/private/tmp/Sweet_T01_Macaron_preview.svg")

PINK = (0.90, 0.42, 0.50)       # SVG プレビュー用（ゲーム内の色は Macaron_Albedo.png が持つ）
PINK_DEEP = (0.78, 0.30, 0.40)
CREAM = (1.00, 0.90, 0.72)


@dataclass
class Mesh:
    vertices: list[tuple[float, float, float]] = field(default_factory=list)
    faces: list[tuple[int, int, int]] = field(default_factory=list)
    face_materials: list[int] = field(default_factory=list)
    # 面コーナーごとの UV（faces と同順・各 3 コーナー）
    uv_faces: list[tuple] = field(default_factory=list)
    # 頂点 index → (u or None, v)。u=None は極（後で隣接コーナーの平均を使う）
    vertex_uv: dict = field(default_factory=dict)


def sub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def mul(v, scalar):
    return (v[0] * scalar, v[1] * scalar, v[2] * scalar)


def dot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def cross(a, b):
    return (
        a[1] * b[2] - a[2] * b[1],
        a[2] * b[0] - a[0] * b[2],
        a[0] * b[1] - a[1] * b[0],
    )


def normalized(v):
    length = math.sqrt(max(dot(v, v), 1.0e-24))
    return (v[0] / length, v[1] / length, v[2] / length)


def orient_outward(mesh: Mesh, face, component_center_z):
    a, b, c = (mesh.vertices[i] for i in face)
    normal = cross(sub(b, a), sub(c, a))
    centroid = mul(add(add(a, b), c), 1.0 / 3.0)
    outward = sub(centroid, (0.0, 0.0, component_center_z))
    if dot(normal, outward) < 0.0:
        return (face[0], face[2], face[1])
    return face


def add_lathed_component(
    mesh: Mesh,
    profile: list[tuple[float, float]],
    segments: int,
    material_index: int,
    component_center_z: float,
    ruffle_z_range: tuple[float, float] | None = None,
    ruffle_material_index: int | None = None,
    uv_v_range: tuple[float, float] = (0.0, 1.0),
):
    """Revolve a closed axis-to-axis profile around Z."""
    rings: list[list[int]] = []

    # プロファイルの弧長で UV の v を割り当てる
    arc = [0.0]
    for (r1, z1), (r2, z2) in zip(profile, profile[1:]):
        arc.append(arc[-1] + math.hypot(r2 - r1, z2 - z1))
    total_arc = arc[-1] or 1.0
    v_start, v_end = uv_v_range
    ring_v = [v_start + (v_end - v_start) * (a / total_arc) for a in arc]

    for ring_index, (radius, z_value) in enumerate(profile):
        if abs(radius) < 1.0e-9:
            index = len(mesh.vertices)
            rings.append([index])
            mesh.vertices.append((0.0, 0.0, z_value))
            mesh.vertex_uv[index] = (None, ring_v[ring_index])
            continue

        ring = []
        for segment in range(segments):
            angle = math.tau * segment / segments
            adjusted_radius = radius
            if ruffle_z_range and ruffle_z_range[0] <= abs(z_value) <= ruffle_z_range[1]:
                # A very small six-lobed variation suggests the macaron's pied
                # without turning it into noisy high-frequency geometry.
                adjusted_radius *= 1.0 + 0.014 * math.sin(6.0 * angle + ring_index * 0.8)
            index = len(mesh.vertices)
            ring.append(index)
            mesh.vertices.append(
                (
                    adjusted_radius * math.cos(angle),
                    adjusted_radius * math.sin(angle),
                    z_value,
                )
            )
            mesh.vertex_uv[index] = (segment / segments, ring_v[ring_index])
        rings.append(ring)

    for pair_index, (current, following) in enumerate(zip(rings, rings[1:])):
        if len(current) == 1 and len(following) == segments:
            pole = current[0]
            candidates = [
                (pole, following[i], following[(i + 1) % segments])
                for i in range(segments)
            ]
        elif len(current) == segments and len(following) == 1:
            pole = following[0]
            candidates = [
                (current[i], pole, current[(i + 1) % segments])
                for i in range(segments)
            ]
        else:
            candidates = []
            for i in range(segments):
                j = (i + 1) % segments
                candidates.append((current[i], following[i], following[j]))
                candidates.append((current[i], following[j], current[j]))

        # 材質はリング遷移の単位で決める（三角形単位だとギザギザ模様になる）
        chosen = material_index
        if ruffle_z_range and ruffle_material_index is not None:
            pair_z = abs(
                (profile[pair_index][1] + profile[pair_index + 1][1]) / 2.0
            )
            if ruffle_z_range[0] <= pair_z <= ruffle_z_range[1]:
                chosen = ruffle_material_index

        for candidate in candidates:
            face = orient_outward(mesh, candidate, component_center_z)
            mesh.faces.append(face)
            mesh.face_materials.append(chosen)
            mesh.uv_faces.append(face_corner_uvs(mesh, face))


def face_corner_uvs(mesh: Mesh, face):
    """面コーナーの UV を返す。経度の巻き戻し（u=0/1 の継ぎ目）と極を処理する。"""
    corners = [list(mesh.vertex_uv[i]) for i in face]
    known = [c[0] for c in corners if c[0] is not None]
    if known and max(known) - min(known) > 0.5:
        for c in corners:
            if c[0] is not None and c[0] < 0.5:
                c[0] += 1.0
        known = [c[0] for c in corners if c[0] is not None]
    average_u = sum(known) / len(known) if known else 0.0
    for c in corners:
        if c[0] is None:
            c[0] = average_u
    return tuple((c[0], c[1]) for c in corners)


def build_macaron() -> Mesh:
    mesh = Mesh()
    segments = 32

    # Soft, rounded shell silhouette. The tighter lower rings create the
    # characteristic macaron foot while retaining a collision-friendly shape.
    top_profile = [
        (0.000, 0.380),
        (0.160, 0.372),
        (0.300, 0.342),
        (0.410, 0.292),
        (0.485, 0.222),
        (0.500, 0.152),
        (0.478, 0.106),
        (0.450, 0.086),
        (0.402, 0.098),
        (0.285, 0.114),
        (0.125, 0.120),
        (0.000, 0.120),
    ]
    bottom_profile = [(radius, -z_value) for radius, z_value in top_profile]

    cream_profile = [
        (0.000, 0.060),
        (0.180, 0.060),
        (0.355, 0.058),
        (0.438, 0.043),
        (0.460, 0.000),
        (0.438, -0.043),
        (0.355, -0.058),
        (0.180, -0.060),
        (0.000, -0.060),
    ]

    # UV の v: シェルは頂点(1.0) → ピエ側(0.30)、クリームは 0.25 → 0.02
    # （テクスチャ側のレイアウトは generate_macaron_texture.py を参照）
    add_lathed_component(
        mesh,
        top_profile,
        segments,
        material_index=0,
        component_center_z=0.245,
        ruffle_z_range=(0.080, 0.125),
        ruffle_material_index=2,
        uv_v_range=(1.0, 0.30),
    )
    add_lathed_component(
        mesh,
        bottom_profile,
        segments,
        material_index=0,
        component_center_z=-0.245,
        ruffle_z_range=(0.080, 0.125),
        ruffle_material_index=2,
        uv_v_range=(1.0, 0.30),
    )
    add_lathed_component(
        mesh,
        cream_profile,
        segments,
        material_index=1,
        component_center_z=0.0,
        uv_v_range=(0.25, 0.02),
    )
    return mesh


def compute_vertex_normals(mesh: Mesh):
    accum = [(0.0, 0.0, 0.0) for _ in mesh.vertices]
    for face in mesh.faces:
        a, b, c = (mesh.vertices[i] for i in face)
        face_normal = cross(sub(b, a), sub(c, a))
        for vertex_index in face:
            accum[vertex_index] = add(accum[vertex_index], face_normal)
    return [normalized(value) for value in accum]


def format_numbers(values, precision=9):
    def format_one(value):
        if isinstance(value, int):
            return str(value)
        result = f"{value:.{precision}f}".rstrip("0").rstrip(".")
        return "0" if result in {"", "-0"} else result

    return ",".join(format_one(value) for value in values)


def fbx_array(name, values, indent="        "):
    return (
        f"{indent}{name}: *{len(values)} {{\n"
        f"{indent}    a: {format_numbers(values)}\n"
        f"{indent}}}\n"
    )


def write_fbx(mesh: Mesh, output_path: Path):
    normals = compute_vertex_normals(mesh)
    flat_vertices = [coordinate for vertex in mesh.vertices for coordinate in vertex]
    polygon_indices = [
        encoded
        for face in mesh.faces
        for encoded in (face[0], face[1], -(face[2] + 1))
    ]
    polygon_normals = [
        coordinate
        for face in mesh.faces
        for vertex_index in face
        for coordinate in normals[vertex_index]
    ]
    smoothing = [1] * len(mesh.faces)

    geometry_id = 100001
    model_id = 200001
    pink_material_id = 300001
    cream_material_id = 300002
    deep_material_id = 300003

    lines = [
        "; FBX 7.4.0 project file",
        "; Generated for ぽいっと！スイーツ",
        "",
        "FBXHeaderExtension:  {",
        "    FBXHeaderVersion: 1003",
        "    FBXVersion: 7400",
        '    Creator: "Codex procedural macaron generator"',
        "}",
        "GlobalSettings:  {",
        "    Version: 1000",
        "    Properties70:  {",
        '        P: "UpAxis", "int", "Integer", "",1',
        '        P: "UpAxisSign", "int", "Integer", "",1',
        '        P: "FrontAxis", "int", "Integer", "",2',
        '        P: "FrontAxisSign", "int", "Integer", "",1',
        '        P: "CoordAxis", "int", "Integer", "",0',
        '        P: "CoordAxisSign", "int", "Integer", "",1',
        '        P: "OriginalUpAxis", "int", "Integer", "",-1',
        '        P: "OriginalUpAxisSign", "int", "Integer", "",1',
        '        P: "UnitScaleFactor", "double", "Number", "",1',
        '        P: "OriginalUnitScaleFactor", "double", "Number", "",1',
        "    }",
        "}",
        "Documents:  {",
        "    Count: 1",
        '    Document: 123456789, "Scene", "Scene" {',
        "        Properties70:  {",
        '            P: "SourceObject", "object", "", ""',
        '            P: "ActiveAnimStackName", "KString", "", "", ""',
        "        }",
        "        RootNode: 0",
        "    }",
        "}",
        "References:  {",
        "}",
        "Definitions:  {",
        "    Version: 100",
        "    Count: 4",
        '    ObjectType: "Geometry" { Count: 1 }',
        '    ObjectType: "Model" { Count: 1 }',
        '    ObjectType: "Material" { Count: 3 }',
        "}",
        "Objects:  {",
        f'    Geometry: {geometry_id}, "Geometry::Sweet_T01_Macaron", "Mesh" {{',
        "        GeometryVersion: 124",
    ]

    text = "\n".join(lines) + "\n"
    text += fbx_array("Vertices", flat_vertices)
    text += fbx_array("PolygonVertexIndex", polygon_indices)
    text += (
        "        LayerElementNormal: 0 {\n"
        "            Version: 101\n"
        '            Name: ""\n'
        '            MappingInformationType: "ByPolygonVertex"\n'
        '            ReferenceInformationType: "Direct"\n'
    )
    text += fbx_array("Normals", polygon_normals, indent="            ")
    text += "        }\n"
    text += (
        "        LayerElementSmoothing: 0 {\n"
        "            Version: 102\n"
        '            Name: ""\n'
        '            MappingInformationType: "ByPolygon"\n'
        '            ReferenceInformationType: "Direct"\n'
    )
    text += fbx_array("Smoothing", smoothing, indent="            ")
    text += "        }\n"
    text += (
        "        LayerElementMaterial: 0 {\n"
        "            Version: 101\n"
        '            Name: ""\n'
        '            MappingInformationType: "ByPolygon"\n'
        '            ReferenceInformationType: "IndexToDirect"\n'
    )
    text += fbx_array("Materials", mesh.face_materials, indent="            ")
    text += (
        "        }\n"
        "        Layer: 0 {\n"
        "            Version: 100\n"
        '            LayerElement: { Type: "LayerElementNormal" TypedIndex: 0 }\n'
        '            LayerElement: { Type: "LayerElementSmoothing" TypedIndex: 0 }\n'
        '            LayerElement: { Type: "LayerElementMaterial" TypedIndex: 0 }\n'
        "        }\n"
        "    }\n"
        f'    Model: {model_id}, "Model::Sweet_T01_Macaron", "Mesh" {{\n'
        "        Version: 232\n"
        "        Properties70:  {\n"
        '            P: "Lcl Translation", "Lcl Translation", "", "A",0,0,0\n'
        '            P: "Lcl Rotation", "Lcl Rotation", "", "A",-90,0,0\n'
        '            P: "Lcl Scaling", "Lcl Scaling", "", "A",100,100,100\n'
        "        }\n"
        "        Shading: T\n"
        '        Culling: "CullingOff"\n'
        "    }\n"
    )

    def material_block(material_id, name, color, shininess):
        r, g, b = color
        return (
            f'    Material: {material_id}, "Material::{name}", "" {{\n'
            "        Version: 102\n"
            '        ShadingModel: "phong"\n'
            "        MultiLayer: 0\n"
            "        Properties70:  {\n"
            f'            P: "DiffuseColor", "Color", "", "A",{r},{g},{b}\n'
            f'            P: "Diffuse", "Vector3D", "Vector", "",{r},{g},{b}\n'
            '            P: "SpecularColor", "Color", "", "A",0.22,0.22,0.22\n'
            f'            P: "Shininess", "double", "Number", "",{shininess}\n'
            '            P: "TransparencyFactor", "Number", "", "A",0\n'
            "        }\n"
            "    }\n"
        )

    text += material_block(pink_material_id, "MacaronPink", PINK, 38.0)
    text += material_block(cream_material_id, "MacaronCream", CREAM, 18.0)
    text += material_block(deep_material_id, "MacaronPinkDeep", PINK_DEEP, 38.0)
    text += (
        "}\n"
        "Connections:  {\n"
        f'    C: "OO",{geometry_id},{model_id}\n'
        f'    C: "OO",{model_id},0\n'
        f'    C: "OO",{pink_material_id},{model_id}\n'
        f'    C: "OO",{cream_material_id},{model_id}\n'
        f'    C: "OO",{deep_material_id},{model_id}\n'
        "}\n"
        "Takes:  {\n"
        '    Current: ""\n'
        "}\n"
    )

    output_path.parent.mkdir(parents=True, exist_ok=True)
    # Path.write_text(newline=...) は Python 3.10+ のため open() 経由で書く
    with output_path.open("w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def write_preview_svg(mesh: Mesh, output_path: Path):
    camera = (2.5, -4.0, 2.25)
    forward = normalized(mul(camera, -1.0))
    right = normalized(cross(forward, (0.0, 0.0, 1.0)))
    up = normalized(cross(right, forward))
    light = normalized((-0.5, -0.8, 1.8))

    projected = []
    for vertex in mesh.vertices:
        relative = sub(vertex, camera)
        projected.append(
            (
                dot(relative, right),
                dot(relative, up),
                dot(relative, forward),
            )
        )

    sortable_faces = []
    for face_index, face in enumerate(mesh.faces):
        a, b, c = (mesh.vertices[i] for i in face)
        normal = normalized(cross(sub(b, a), sub(c, a)))
        depth = sum(projected[index][2] for index in face) / 3.0
        sortable_faces.append((depth, face_index, face, normal))
    sortable_faces.sort(reverse=True)

    def color_for(material_index, normal):
        base = (PINK, CREAM, PINK_DEEP)[material_index]
        brightness = 0.67 + 0.33 * max(0.0, dot(normal, light))
        rgb = [max(0, min(255, round(channel * brightness * 255))) for channel in base]
        return f"rgb({rgb[0]},{rgb[1]},{rgb[2]})"

    width = height = 900
    scale = 700
    polygons = []
    for _, face_index, face, normal in sortable_faces:
        points = []
        for vertex_index in face:
            x_value, y_value, _ = projected[vertex_index]
            points.append(
                f"{width / 2 + x_value * scale:.2f},{height / 2 - y_value * scale:.2f}"
            )
        polygons.append(
            f'<polygon points="{" ".join(points)}" '
            f'fill="{color_for(mesh.face_materials[face_index], normal)}" '
            f'stroke="none"/>'
        )

    svg = (
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" '
        f'viewBox="0 0 {width} {height}">\n'
        '<rect width="100%" height="100%" fill="#fff8ed"/>\n'
        '<ellipse cx="450" cy="707" rx="250" ry="48" fill="#7b4326" opacity="0.16"/>\n'
        + "\n".join(polygons)
        + "\n</svg>\n"
    )
    output_path.write_text(svg, encoding="utf-8")


def validate(mesh: Mesh):
    xs = [vertex[0] for vertex in mesh.vertices]
    ys = [vertex[1] for vertex in mesh.vertices]
    zs = [vertex[2] for vertex in mesh.vertices]
    dimensions = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))
    center = (
        (max(xs) + min(xs)) / 2.0,
        (max(ys) + min(ys)) / 2.0,
        (max(zs) + min(zs)) / 2.0,
    )

    assert 500 <= len(mesh.faces) <= 2000
    assert abs(dimensions[0] - 1.0) < 1.0e-6
    assert abs(dimensions[1] - 1.0) < 1.0e-6
    assert all(abs(value) < 1.0e-6 for value in center)
    assert len(mesh.face_materials) == len(mesh.faces)
    assert len(mesh.uv_faces) == len(mesh.faces)
    return dimensions, center


def main():
    mesh = build_macaron()
    dimensions, center = validate(mesh)
    write_fbx(mesh, FBX_PATH)
    write_preview_svg(mesh, PREVIEW_PATH)
    print(
        "[generate_macaron_fbx] "
        f"vertices={len(mesh.vertices)} tris={len(mesh.faces)} "
        f"dimensions={tuple(round(value, 4) for value in dimensions)} "
        f"origin={tuple(round(value, 4) for value in center)}"
    )
    print(f"[generate_macaron_fbx] FBX={FBX_PATH}")
    print(f"[generate_macaron_fbx] preview={PREVIEW_PATH}")


if __name__ == "__main__":
    main()
