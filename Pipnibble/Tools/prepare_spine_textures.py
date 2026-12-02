"""
Chuẩn bị atlas Spine của FrogMatch cho project (Color Space = Linear).

Atlas gốc xuất kiểu premultiplied alpha (pma:true). Spine-unity khuyên dùng straight alpha khi ở Linear,
nên tool này đọc ảnh GỐC trong bản rip, chia ngược alpha, loang màu ra vùng trong suốt (tránh viền tối khi lọc
bilinear), rồi ghi ảnh + atlas (pma:false) vào ArtSource/OriginalRip/FrogMatch/Spine. Chạy lại được nhiều lần.

Import setting trong Unity (sRGB bật, NPOT = None, không nén) do menu "WTF/Repair/Fix Spine Textures" đặt.

Cách dùng:  python Tools/prepare_spine_textures.py
"""
import os
import re

import cv2
import numpy as np

SRC = r"D:/GitHub/FeedtheFlock/prototype/assets/FrogMatch/unity_export/ExportedProject/Assets/Resources/ui/spine"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DST = os.path.join(ROOT, "ArtSource", "OriginalRip", "FrogMatch", "Spine")
ITEMS = ["loading/frog2", "lobby/mogu"]
BLEED = 8


def read_png(path):
    return cv2.imdecode(np.fromfile(path, np.uint8), cv2.IMREAD_UNCHANGED)


def unpremultiply(img):
    rgb = img[:, :, :3].astype(np.float32)
    a = img[:, :, 3:4].astype(np.float32)
    out = np.where(a > 0, np.clip(rgb * 255.0 / np.maximum(a, 1.0), 0, 255), 0)
    # loang màu pixel đục sang pixel trong suốt lân cận (alpha giữ nguyên)
    known = (img[:, :, 3] > 0).astype(np.float32)
    for _ in range(BLEED):
        k3 = known[:, :, None]
        s = cv2.blur(out * k3, (3, 3))
        w = cv2.blur(known, (3, 3))
        grow = (known == 0) & (w > 0)
        out[grow] = s[grow] / w[grow][:, None]
        known[grow] = 1
    return np.dstack([out + 0.5, img[:, :, 3]]).astype(np.uint8)


def main():
    for item in ITEMS:
        folder, name = item.split("/")
        src = os.path.join(SRC, folder, name)
        dst = os.path.join(DST, folder, name)
        img = read_png(src + ".png")
        text = open(src + ".atlas.atlas", encoding="utf-8").read()
        assert re.search(r"^pma:true", text, re.M), "atlas không phải pma: " + item
        ok, buf = cv2.imencode(".png", unpremultiply(img))
        buf.tofile(dst + ".png")
        open(dst + ".atlas.txt", "w", encoding="utf-8", newline="").write(re.sub(r"^pma:true", "pma:false", text, flags=re.M))
        print(item, img.shape[1], "x", img.shape[0], "-> straight alpha")


if __name__ == "__main__":
    main()
