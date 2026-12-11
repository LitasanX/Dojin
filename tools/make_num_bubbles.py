"""②-1 の数字の演出用のふきだし（仮の絵）を作る。線と塗りを別の PNG にする（線は描き込みのアニメーションに使う）。
上がった：ギザギザのピンク、下がった：もこもこの水色の雲。
使い方：python tools/make_num_bubbles.py Assets/Art/Temp（2026-12-08、Five の仮の絵。本番の絵は外部制作者さんに頼む）
"""
import math, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = sys.argv[1]
W, H = 360, 260          # 2倍の解像度で作る（Unity で 0.5 倍にして使う）
LINE = (40, 22, 20, 255)
random.seed(7)


def outline_of(mask, width):
    """塗りの形（mask）から、外側に width ピクセルの線を作る。"""
    grown = mask.filter(ImageFilter.MaxFilter(width * 2 + 1))
    inner = mask.filter(ImageFilter.MinFilter(3))
    return ImageChops.subtract(grown, inner)


def color_layer(mask, rgba):
    layer = Image.new("RGBA", mask.size, rgba)
    layer.putalpha(ImageChops.multiply(mask, Image.new("L", mask.size, rgba[3])))
    return layer


def heart(draw, cx, cy, s, width):
    pts = []
    for i in range(80):
        t = i / 80 * 2 * math.pi
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x * s, cy - y * s))
    draw.line(pts + [pts[0]], fill=LINE, width=width, joint="curve")


def save(fill, line, name, shape):
    fill.save(f"{OUT}/num_bubble_{name}_fill.png")
    line.save(f"{OUT}/num_bubble_{name}_line.png")
    # 形だけ（白、線の外側まで）。ドロップシャドウに使う（色はゲームの中で付ける）
    color_layer(shape.filter(ImageFilter.MaxFilter(7)), (255, 255, 255, 255)).save(f"{OUT}/num_bubble_{name}_shape.png")


# ---- 上がった：ギザギザ ----
cx, cy = W * 0.54, H * 0.54
pts = []
n = 13
for i in range(n * 2):
    a = i / (n * 2) * 2 * math.pi - math.pi / 2
    if i % 2 == 0:
        r = random.uniform(0.92, 1.05)
    else:
        r = random.uniform(0.62, 0.70)
    pts.append((cx + math.cos(a) * W * 0.40 * r, cy + math.sin(a) * H * 0.40 * r))
shape = Image.new("L", (W, H), 0)
ImageDraw.Draw(shape).polygon(pts, fill=255)
shadow = ImageChops.offset(shape, 10, 8)
fill = Image.new("RGBA", (W, H), (0, 0, 0, 0))
fill = Image.alpha_composite(fill, color_layer(shadow, (232, 150, 160, 255)))   # ずらした影（濃いピンク）
fill = Image.alpha_composite(fill, color_layer(shape, (250, 204, 208, 255)))    # 塗り（ピンク）
line = color_layer(outline_of(shape, 3), LINE)
# ハートは付けない（2026-12-08、Litasan）
save(fill, line, "up", shape)

# ---- 下がった：雲 ----
shape = Image.new("L", (W, H), 0)
d = ImageDraw.Draw(shape)
circles = [(0.30, 0.50, 0.17), (0.45, 0.33, 0.19), (0.64, 0.32, 0.18), (0.78, 0.48, 0.16),
           (0.66, 0.64, 0.17), (0.46, 0.66, 0.18), (0.30, 0.62, 0.14), (0.55, 0.50, 0.22)]
for x, y, r in circles:
    R = r * W * 0.62
    d.ellipse((x * W - R, y * H - R * 0.95, x * W + R, y * H + R * 0.95), fill=255)
# しっぽは付けない（2026-12-08、Litasan）
shape = shape.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))  # 円のすき間を埋める（中に線のごみが出ないように）
shadow = ImageChops.offset(shape, 8, 7)
fill = Image.new("RGBA", (W, H), (0, 0, 0, 0))
fill = Image.alpha_composite(fill, color_layer(outline_of(shadow, 2), (60, 90, 140, 255)))  # ずらした影の線（紺）
fill = Image.alpha_composite(fill, color_layer(shape, (200, 222, 238, 255)))               # 塗り（水色）
line = color_layer(outline_of(shape, 3), LINE)
save(fill, line, "down", shape)
print("ok")
