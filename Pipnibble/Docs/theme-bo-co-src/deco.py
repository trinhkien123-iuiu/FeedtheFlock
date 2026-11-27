import math, random, os
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "deco")
os.makedirs(OUT, exist_ok=True)
S = 1024  # vẽ lớn rồi thu về 256


def layer():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def shadow(img, cx, cy, rx, ry, a=70):
    l = layer()
    ImageDraw.Draw(l).ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=(30, 95, 45, a))
    img.alpha_composite(l.filter(ImageFilter.GaussianBlur(22)))


def poly(img, pts, color):
    l = layer()
    ImageDraw.Draw(l).polygon(pts, fill=color)
    img.alpha_composite(l)


def blade(img, x, y, length, width, lean, color, light):
    left, right, mid = [], [], []
    for i in range(21):
        t = i / 20
        px = x + lean * t * t
        py = y - length * t
        w = width * (1 - t) ** 0.8
        left.append((px - w, py))
        right.append((px + w, py))
        mid.append((px, py))
    poly(img, left + right[::-1], color)
    poly(img, mid + right[::-1], light)


def tuft(seed):
    r = random.Random(seed)
    img = layer()
    shadow(img, 512, 720, 250, 70, 80)
    specs = [(-190, 250, -130), (150, 270, 120), (-100, 360, -60), (80, 390, 40), (-10, 460, -10), (-150, 190, -170), (190, 180, 150)]
    for i, (dx, ln, lean) in enumerate(specs):
        base = (64, 148, 66, 255) if i < 2 or i > 4 else (78, 165, 74, 255)
        lite = (112, 196, 90, 255) if i < 2 or i > 4 else (142, 216, 108, 255)
        blade(img, 512 + dx * 0.55, 725 + r.randint(-14, 14), ln + r.randint(-25, 25), 52, lean, base, lite)
    return img


def flower(img, cx, cy, rad, petal, petal_dark, core, n=8, rot=0):
    shadow(img, cx + 10, cy + rad * 0.55, rad * 0.95, rad * 0.55, 85)
    for k in range(n):
        a = rot + k * math.tau / n
        for col, s, off in ((petal_dark, 1.0, 10), (petal, 0.94, 0)):
            pts = []
            for i in range(40):
                t = i / 40 * math.tau
                u = rad * 0.55 + math.cos(t) * rad * 0.48 * s
                v = math.sin(t) * rad * 0.27 * s
                pts.append((cx + u * math.cos(a) - v * math.sin(a), cy + off + (u * math.sin(a) + v * math.cos(a)) * 0.86))
            poly(img, pts, col)
    d = ImageDraw.Draw(img)
    c = rad * 0.34
    d.ellipse((cx - c, cy - c * 0.86 + 6, cx + c, cy + c * 0.86 + 6), fill=(214, 132, 20, 255))
    d.ellipse((cx - c, cy - c * 0.86 - 6, cx + c, cy + c * 0.86 - 6), fill=core)
    d.ellipse((cx - c * 0.55, cy - c * 0.65, cx - c * 0.05, cy - c * 0.25), fill=(255, 243, 170, 255))


def leaf(img, cx, cy, ln, wd, a, color, light):
    pts, half = [], []
    for i in range(31):
        t = i / 30
        w = math.sin(math.pi * t) ** 0.85 * wd
        pts.append((t * ln, -w))
        half.append((t * ln, 0))
    full = pts + [(x, -y) for x, y in pts[::-1]]

    def tr(p):
        return [(cx + x * math.cos(a) - y * math.sin(a), cy + x * math.sin(a) + y * math.cos(a)) for x, y in p]
    poly(img, tr(full), color)
    poly(img, tr(pts + half[::-1]), light)


def daisies(seed):
    r = random.Random(seed)
    img = layer()
    shadow(img, 512, 590, 300, 150, 45)
    for a, x, y in ((2.7, 480, 600), (0.5, 560, 610), (-1.9, 520, 520), (1.8, 500, 640)):
        leaf(img, x, y, 270, 70, a + r.uniform(-0.2, 0.2), (66, 152, 68, 255), (92, 178, 80, 255))
    white, dark, gold = (255, 255, 250, 255), (206, 226, 214, 255), (255, 200, 40, 255)
    flower(img, 400, 440, 170, white, dark, gold, 9, 0.2)
    flower(img, 665, 560, 135, white, dark, gold, 8, 0.7)
    flower(img, 430, 690, 100, white, dark, gold, 8, 0.1)
    return img


def blossom(seed):
    img = layer()
    shadow(img, 512, 580, 240, 110, 45)
    for a in (2.6, 0.4, 1.7):
        leaf(img, 512, 540, 280, 85, a, (66, 152, 68, 255), (96, 182, 82, 255))
    flower(img, 505, 480, 250, (255, 166, 197, 255), (222, 106, 150, 255), (255, 205, 55, 255), 5, -1.57)
    return img


def clover_leafs(img, cx, cy, rad, rot, base, lite):
    shadow(img, cx + 8, cy + rad * 0.5, rad * 0.9, rad * 0.5, 75)
    for k in range(3):
        a = rot + k * math.tau / 3
        for col, s, dy in ((base, 1.0, 9), (lite, 0.88, -3)):
            pts = []
            for i in range(60):
                t = i / 60 * math.tau
                # lá hình tim: đầu ngoài lõm
                u = rad * 0.52 + math.cos(t) * rad * 0.50 * s
                v = math.sin(t) * rad * 0.52 * s
                notch = max(0.0, math.cos(t)) ** 8 * rad * 0.2
                u -= notch
                if math.cos(t) < 0:
                    v *= 1 + 0.75 * math.cos(t)
                pts.append((cx + u * math.cos(a) - v * math.sin(a), cy + dy + (u * math.sin(a) + v * math.cos(a)) * 0.86))
            poly(img, pts, col)
        l = layer()
        ImageDraw.Draw(l).line((cx, cy, cx + math.cos(a) * rad * 0.62, cy + math.sin(a) * rad * 0.54), fill=(190, 240, 160, 210), width=9)
        img.alpha_composite(l)


def clovers(seed):
    r = random.Random(seed)
    img = layer()
    for x, y, rad in ((360, 420, 150), (640, 470, 185), (420, 650, 170), (700, 700, 105), (560, 300, 100)):
        clover_leafs(img, x + r.randint(-20, 20), y + r.randint(-20, 20), rad, r.uniform(0, 2), (58, 138, 66, 255), (134, 214, 102, 255))
    return img


def blob(seed, color, alpha):
    r = random.Random(seed)
    m = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(m)
    for _ in range(6):
        x, y, rx = 512 + r.randint(-150, 150), 512 + r.randint(-110, 110), r.randint(140, 230)
        d.ellipse((x - rx, y - rx * 0.75, x + rx, y + rx * 0.75), fill=alpha)
    m = m.filter(ImageFilter.GaussianBlur(55))
    img = Image.new("RGBA", (S, S), color + (0,))
    img.putalpha(m)
    return img


def specks(seed):
    img = layer()
    for x, y, rad in ((390, 430, 74), (620, 520, 60), (450, 660, 52)):
        flower(img, x, y, rad, (255, 252, 236, 255), (200, 222, 190, 255), (255, 202, 50, 255), 5, seed * 0.7)
    return img


for name, im in [("tuft1", tuft(1)), ("tuft2", tuft(5)), ("daisies", daisies(2)), ("blossom", blossom(1)), ("clover1", clovers(3)),
                 ("clover2", clovers(9)), ("blobLight", blob(4, (150, 222, 110), 165)), ("blobDark", blob(8, (60, 140, 72), 120)), ("specks", specks(1))]:
    im.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, name + ".png"))

sheet = Image.new("RGB", (5 * 260, 2 * 260), (101, 190, 98))
for i, n in enumerate(["tuft1", "tuft2", "daisies", "blossom", "clover1", "clover2", "blobLight", "blobDark", "specks"]):
    t = Image.open(os.path.join(OUT, n + ".png"))
    sheet.paste(t, ((i % 5) * 260, (i // 5) * 260), t)
sheet.save(os.path.join(OUT, "_sheet.png"))
print("ok")
