"""顔アトラス（2x2 セル）の生成。モックの「大きなつや目 + 頬紅 + 小さな笑顔」に合わせる。

実行: python3 ArtSource/scripts/generate_face_atlas.py
セル: 左上=通常 / 右上=瞬き / 左下=びっくり / 右下=ギュッ（SweetFace.CellOffset と対応）

座標系: スイーツの直径を 1.0 として顔パーツを配置し、顔クアッドのスケール QUAD で
セル座標へ変換する（Phase1SceneSetup の Face クアッドのスケールと一致させること）。
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

REPO_ROOT = Path(__file__).resolve().parent.parent.parent
OUT = REPO_ROOT / "PoittoSweets" / "Assets" / "Textures" / "FaceAtlas.png"

CELL = 512
SS = 4  # スーパーサンプリング
QUAD = 0.72  # 顔クアッドの直径比

EYE = (52, 34, 28, 255)
EYE_HL = (255, 255, 255, 255)
MOUTH = (74, 44, 36, 255)
BLUSH = (247, 140, 150, 200)


def cell_xy(dx, dy):
    """直径比の座標 → セル内ピクセル（スーパーサンプル）"""
    return ((0.5 + dx / QUAD) * CELL * SS, (0.5 + dy / QUAD) * CELL * SS)


def ellipse(d, cx, cy, rx, ry, fill):
    d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=fill)


def unit(v):
    return v * CELL * SS / QUAD


def draw_blush(d):
    for sx in (-1, 1):
        cx, cy = cell_xy(sx * 0.235, 0.075)
        ellipse(d, cx, cy, unit(0.052), unit(0.036), BLUSH)


def draw_open_eye(d, cx, cy, rx, ry):
    ellipse(d, cx, cy, rx, ry, EYE)
    ellipse(d, cx - rx * 0.30, cy - ry * 0.38, rx * 0.36, ry * 0.30, EYE_HL)
    ellipse(d, cx + rx * 0.38, cy + ry * 0.40, rx * 0.16, ry * 0.14, EYE_HL)


def draw_smile(d, cy=0.105, width=0.075, thick=0.017):
    cx, cy_ = cell_xy(0, cy)
    r = unit(width)
    bbox = [cx - r, cy_ - r * 1.2, cx + r, cy_ + r * 0.5]
    d.arc(bbox, start=20, end=160, fill=MOUTH, width=int(unit(thick)))


def normal(d):
    for sx in (-1, 1):
        cx, cy = cell_xy(sx * 0.155, 0.0)
        draw_open_eye(d, cx, cy, unit(0.048), unit(0.058))
    draw_smile(d)
    draw_blush(d)


def blink(d):
    # 笑い目（上向きの弧）
    for sx in (-1, 1):
        cx, cy = cell_xy(sx * 0.155, 0.005)
        r = unit(0.05)
        d.arc([cx - r, cy - r * 0.9, cx + r, cy + r * 0.9], start=200, end=340, fill=EYE, width=int(unit(0.02)))
    draw_smile(d)
    draw_blush(d)


def surprised(d):
    for sx in (-1, 1):
        cx, cy = cell_xy(sx * 0.155, 0.0)
        draw_open_eye(d, cx, cy, unit(0.056), unit(0.066))
    cx, cy = cell_xy(0, 0.115)
    ellipse(d, cx, cy, unit(0.032), unit(0.038), MOUTH)
    ellipse(d, cx, cy, unit(0.018), unit(0.024), (120, 60, 60, 255))
    draw_blush(d)


def squint(d):
    # > < 目
    w = int(unit(0.02))
    for sx in (-1, 1):
        cx, cy = cell_xy(sx * 0.155, 0.0)
        a = unit(0.045)
        tip = cx - sx * a * 0.25  # 先端は内側（>_<）
        d.line([(cx + sx * a, cy - a * 0.9), (tip, cy), (cx + sx * a, cy + a * 0.9)], fill=EYE, width=w, joint="curve")
    cx, cy = cell_xy(0, 0.11)
    r = unit(0.05)
    d.line([(cx - r, cy), (cx + r, cy)], fill=MOUTH, width=w)
    draw_blush(d)


def render_cell(fn):
    big = Image.new("RGBA", (CELL * SS, CELL * SS), (0, 0, 0, 0))
    fn(ImageDraw.Draw(big))
    return big.resize((CELL, CELL), Image.LANCZOS)


def main():
    atlas = Image.new("RGBA", (CELL * 2, CELL * 2), (0, 0, 0, 0))
    atlas.paste(render_cell(normal), (0, 0))
    atlas.paste(render_cell(blink), (CELL, 0))
    atlas.paste(render_cell(surprised), (0, CELL))
    atlas.paste(render_cell(squint), (CELL, CELL))
    # 透明部の RGB を近傍色で埋めてカットアウト縁の黒ずみを防ぐ
    rgb = atlas.convert("RGB").filter(ImageFilter.MaxFilter(5))
    a = atlas.getchannel("A")
    out = Image.merge("RGBA", (*rgb.split(), a))
    # 元の不透明部分は元色のまま
    out.paste(atlas, (0, 0), atlas)
    out.save(OUT)
    print(f"[face] {OUT}")


if __name__ == "__main__":
    main()
