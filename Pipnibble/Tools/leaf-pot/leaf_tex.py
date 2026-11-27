"""Ảnh cho bàn lá (theo bản dựng Photoshop): thân bàn có gân lá bên trái phía trước, mặt ghế lá sen.
UV thân: u = (góc + 180) / 360 (góc 0 = chính diện, +90 = bên phải), v = vị trí dọc theo mặt cắt.
Mặt cắt ngoài: v tuyến tính theo độ cao y trong khoảng [Y0, Y1] chiếm [0, V_LIP]."""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT, exist_ok=True)
Y0, Y1, V_LIP = -0.27, 2.10, 0.72

BOTTOM, MID, TOP = (38, 94, 46), (68, 142, 60), (86, 168, 70)
VEIN = (96, 200, 160)


def mix(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))


def bowl():
    W, H, S = 2048, 512, 2
    img = Image.new("RGB", (W * S, H * S))
    d = ImageDraw.Draw(img)
    for row in range(H * S):
        v = 1 - row / (H * S - 1)
        c = mix(BOTTOM, MID, v / 0.4) if v < 0.4 else mix(MID, TOP, min(1, (v - 0.4) / 0.35))
        # v của mặt cắt phần mép: điểm thứ k (6..18) nằm ở 0.72 + (k - 6) / 12 * 0.28
        face = min(1.0, max(0.0, (v - 0.80) / 0.03)) * min(1.0, max(0.0, (0.945 - v) / 0.012))
        c = mix(c, (96, 178, 74), face * 0.8)                  # mặt mép đều màu
        glow = max(0.0, 1 - abs(v - 0.84) / 0.022)             # gờ sáng ở cạnh ngoài mặt mép
        c = mix(c, (128, 210, 102), glow * 0.7)
        wall = min(1.0, max(0.0, (v - 0.95) / 0.012))          # thành trong khuất sáng
        c = mix(c, (36, 98, 48), wall)
        d.line((0, row, W * S, row), fill=c)

    def px(ang, y):
        u = (ang + 180) / 360
        v = (y - Y0) / (Y1 - Y0) * V_LIP
        return (u * W * S, (1 - v) * (H * S - 1))

    def vein(pts, width):
        """Đường cong Catmull-Rom qua các điểm (góc, y), thuôn nhọn hai đầu."""
        ext = [pts[0]] + pts + [pts[-1]]
        path = []
        for i in range(1, len(ext) - 2):
            p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
            for k in range(60):
                t = k / 60
                q = [0.5 * (2 * p1[j] + (p2[j] - p0[j]) * t + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * t * t
                            + (3 * p1[j] - p0[j] - 3 * p2[j] + p3[j]) * t * t * t) for j in (0, 1)]
                path.append(px(q[0], q[1]))
        path.append(px(*pts[-1]))
        n = len(path)
        # 1 đơn vị dọc ~ (H*S*V_LIP)/(Y1-Y0) điểm ảnh; ngang ~ W*S/(2*pi*r) điểm ảnh
        ry = width * H * S * V_LIP / (Y1 - Y0) / 2
        rx = width * W * S / (2 * math.pi * 3.3) / 2
        for i, (x, y) in enumerate(path):
            t = i / (n - 1)
            k = min(1.0, math.sin(math.pi * (0.06 + 0.88 * t)) * 1.35)
            d.ellipse((x - rx * k, y - ry * k, x + rx * k, y + ry * k), fill=VEIN)

    # gân lá: toạ độ UV đo bằng tia từ camera qua đúng điểm trên ảnh dựng (veins.json)
    import json
    for line in json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "veins.json"))):
        pts = [((u * 360) - 180, Y0 + v / V_LIP * (Y1 - Y0)) for u, v in line["uv"]]
        pts = [(a, min(y, Y1 - 0.12)) if i == 0 else (a, y) for i, (a, y) in enumerate(pts)]  # đầu gân không trèo lên mép
        vein(pts, line["width"])
    # bóng khuất trong khe sau múi cuộn cạnh hộp nghiền (góc ~60°), đậm dần xuống dưới
    shade = Image.new("L", (W * S, 1))
    for x in range(W * S):
        ang = x / (W * S) * 360 - 180
        shade.putpixel((x, 0), int(255 * 0.26 * math.exp(-((ang - 58) / 10.0) ** 2)))
    shade = shade.resize((W * S, H * S))
    img = Image.composite(Image.new("RGB", img.size, (16, 52, 40)), img, shade)
    img = img.filter(ImageFilter.GaussianBlur(1.2)).resize((W, H), Image.LANCZOS)
    img.save(os.path.join(OUT, "PotLeaf.png"))


def pad():
    S = 1024
    img = Image.new("RGB", (S, S), (84, 164, 68))
    d = ImageDraw.Draw(img)
    c = S / 2
    for i in range(80):  # sáng nhẹ ở giữa
        t = i / 79
        r = c * (1 - t * 0.85)
        d.ellipse((c - r, c - r, c + r, c + r), fill=mix((76, 152, 64), (94, 176, 74), t))
    R = c * 0.80
    for k in range(8):
        a = math.radians(k * 45 + 8)
        for i in range(200):
            t = i / 199
            w = 13 * (1 - t) + 3
            x, y = c + math.cos(a) * R * t, c + math.sin(a) * R * t
            d.ellipse((x - w, y - w, x + w, y + w), fill=(92, 190, 142))
    img.resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "PadLeaf.png"))


def floor():
    """Lòng bàn: v = 0 sát thành (tối) → 1 ở tâm (sáng hơn một chút)."""
    img = Image.new("RGB", (4, 256))
    d = ImageDraw.Draw(img)
    for row in range(256):
        v = 1 - row / 255
        d.line((0, row, 4, row), fill=mix((26, 50, 66), (42, 78, 98), min(1.0, v / 0.55)))
    img.save(os.path.join(OUT, "PotFloor.png"))


def step():
    """Bệ: v theo mặt cắt (0 chân thành → 1/6 đỉnh thành → 1/6..4/6 cạnh vát → 4/6..1 mặt trên)."""
    keys = [(0.0, (24, 52, 72)), (0.155, (40, 80, 104)), (0.30, (78, 130, 158)), (0.52, (96, 150, 176)),
            (0.69, (62, 108, 134)), (0.80, (48, 90, 116)), (1.0, (40, 78, 102))]
    img = Image.new("RGB", (4, 512))
    d = ImageDraw.Draw(img)
    for row in range(512):
        v = 1 - row / 511
        for (a, ca), (b, cb) in zip(keys, keys[1:]):
            if v <= b:
                d.line((0, row, 4, row), fill=mix(ca, cb, (v - a) / (b - a)))
                break
    img.save(os.path.join(OUT, "PotStep.png"))


bowl()
pad()
floor()
step()
print("ok", OUT)
