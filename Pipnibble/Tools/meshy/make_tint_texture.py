"""
Texture ếch Meshy → texture "tô màu được": vùng thân xanh (kể cả đốm vàng nhạt) thành xám sáng giữ khối sáng tối,
alpha = 1 (shader nhân màu ếch vào); mắt, miệng, má, bụng vàng giữ màu gốc, alpha = 0.
Chạy: python -I Tools/meshy/make_tint_texture.py <map.png> <out.png> [size]
"""
import sys
import cv2
import numpy as np

src, out = sys.argv[1], sys.argv[2]
size = int(sys.argv[3]) if len(sys.argv) > 3 else 2048

bgr = cv2.imread(src, cv2.IMREAD_COLOR)
hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV)          # H 0..180, S, V 0..255
H, S, V = hsv[..., 0].astype(np.int32), hsv[..., 1].astype(np.int32), hsv[..., 2].astype(np.int32)
lum = (0.2126 * bgr[..., 2] + 0.7152 * bgr[..., 1] + 0.0722 * bgr[..., 0]).astype(np.float32)

green = (H >= 36) & (H <= 85) & (S >= 70) & (V >= 60)
yellowish = (H >= 18) & (H < 36) & (S >= 50) & (V >= 120)
# đốm vàng nhỏ nằm trong thân → tô theo thân; mảng vàng lớn (bụng, cằm) → giữ màu
n, lab, stats, _ = cv2.connectedComponentsWithStats(yellowish.astype(np.uint8), 8)
area_small = 0.0009 * bgr.shape[0] * bgr.shape[1]   # ~ 15000 px ở 4096²
spot = np.zeros_like(green)
small = np.where(stats[:, cv2.CC_STAT_AREA] < area_small)[0]
spot[np.isin(lab, small[small > 0])] = True
tint = green | spot

ref = np.percentile(lum[green], 92)
gray = np.clip(lum / ref, 0.0, 1.0)
gray[spot] = np.maximum(gray[spot], 0.97)          # đốm sáng hơn thân một chút

outimg = bgr.astype(np.float32) / 255.0
for c in range(3):
    outimg[..., c] = np.where(tint, gray, outimg[..., c])
alpha = tint.astype(np.float32)
# mép mặt nạ mềm 1-2 px để không răng cưa khi thu nhỏ
alpha = cv2.GaussianBlur(alpha, (3, 3), 0)
rgba = np.dstack([outimg, alpha])
rgba = cv2.resize(rgba, (size, size), interpolation=cv2.INTER_AREA)
cv2.imwrite(out, (np.clip(rgba, 0, 1) * 255).astype(np.uint8))
print("tint px", int(tint.sum()), "of", tint.size, "ref lum", float(ref), "spots comps", len(small) - 1)
