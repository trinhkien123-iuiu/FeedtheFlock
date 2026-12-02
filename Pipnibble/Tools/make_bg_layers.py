"""
Tách nền gốc `bg 1.png` (trời + mây + đồi) thành 2 lớp để mây trôi như bản gốc (đồi đứng yên):
  bg_sky.png     : trời + đồi, bỏ mây (thay bằng màu trời của đúng hàng đó)
  bg_clouds.png  : chỉ mây, nền trong suốt (alpha tính từ độ "trắng hơn trời"); ảnh gốc lặp liền mép ngang
                   nên lớp mây trôi lặp (wrap Repeat) không bị cụt
Màu mây giữ nguyên từ ảnh gốc (khử trộn alpha ngược), không vẽ mới.

Cách dùng:  python -I Tools/make_bg_layers.py
"""
import os

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "_Project", "Textures", "Environment", "Background", "bg 1.png")
OUT = os.path.join(ROOT, "Assets", "_Project", "Textures", "Environment", "Background")


def main():
    os.makedirs(OUT, exist_ok=True)
    img = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float32) / 255.0
    h, w, _ = img.shape
    r, g, b = img[..., 0], img[..., 1], img[..., 2]

    # vùng đồi: xanh lá trội hơn xanh dương; mây chỉ xét phía trên đỉnh đồi của từng cột
    green = (g > b + 0.06) & (g > r + 0.06)   # đồi: xanh lá trội rõ (mây trắng có r≈g≈b nên không lọt)
    hill_top = np.full(w, h)
    for x in range(w):
        ys = np.nonzero(green[:, x])[0]
        if len(ys):
            hill_top[x] = ys.min()
    above = np.arange(h)[:, None] < (hill_top[None, :] - 22)

    # màu trời từng hàng: lấy pixel "xanh nhất" (bão hoà cao) của hàng → không lẫn mây
    sat = b - np.minimum(r, g)
    sky = np.zeros((h, 3), np.float32)
    for y in range(h):
        row_ok = above[y]
        if row_ok.sum() < 10:
            sky[y] = sky[y - 1] if y else img[y].mean(axis=0)
            continue
        cand = img[y][row_ok]
        s = sat[y][row_ok]
        keep = s >= np.percentile(s, 60)
        sky[y] = np.median(cand[keep], axis=0)
    sky_img = np.repeat(sky[:, None, :], w, axis=1)

    # alpha mây: pixel = a*mây(≈trắng) + (1-a)*trời  → a ≈ |pixel-trời| / |trắng-trời|
    white = np.ones(3, np.float32)
    num = np.linalg.norm(img - sky_img, axis=2)
    den = np.linalg.norm(white - sky_img, axis=2) + 1e-4
    alpha = np.clip(num / den * 1.15, 0, 1)
    alpha[alpha < 0.06] = 0
    alpha[~above] = 0
    alpha[int(h * 0.70):] = 0   # dưới 70% chiều cao chỉ còn đồi + khe trời giữa các ngọn đồi, không có mây

    # Ảnh gốc lặp liền mép ngang (cột trái ≈ cột phải) → mây ở mép tự nối thành 1 đám khi wrap Repeat, giữ nguyên.

    # khử trộn: màu mây thật = (pixel - (1-a)*trời) / a
    a3 = alpha[..., None]
    cloud_rgb = np.where(a3 > 0.01, (img - (1 - a3) * sky_img) / np.maximum(a3, 0.01), 1.0)
    cloud = np.concatenate([np.clip(cloud_rgb, 0, 1), a3], axis=2)

    # trời không mây: chỗ trên đồi = màu trời của hàng (bỏ luôn cả mây dính mép vì đã trôi đi)
    sky_only = img.copy()
    any_cloud = (num / den > 0.05) & above
    sky_only[any_cloud] = sky_img[any_cloud]

    Image.fromarray((sky_only * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, "bg_sky.png"))
    Image.fromarray((cloud * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "bg_clouds.png"))
    print("OK", OUT, f"{w}x{h}")


if __name__ == "__main__":
    main()
