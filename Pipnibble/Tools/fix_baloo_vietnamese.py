"""
Sửa lỗi trong font Baloo Bhai (bản rip): chữ "ạ" (U+1EA1) và "Ạ" (U+1EA0) bị vẽ dấu chấm ở TRÊN chữ (thành "ả") thay vì dưới chân.
Dời đường viền dấu chấm xuống đúng chỗ dấu chấm dưới của các chữ khác (ẹ, ọ…).

Chạy:  python -I Tools/fix_baloo_vietnamese.py
Bản gốc được lưu ở Tools/fonts/BalooBhai-Regular.original.ttf (chạy lại luôn bắt đầu từ bản gốc).
Sau khi chạy: trong Unity bấm chuột phải font asset "Baloo SDF" → làm mới atlas (hoặc chạy menu WTF/Fonts/Reset Baloo Atlas).
"""
import os
import shutil
import sys

sys.stdout.reconfigure(encoding="utf-8")

from fontTools.ttLib import TTFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FONT = os.path.join(ROOT, "Assets", "_Project", "Fonts", "BalooBhai-Regular.ttf")
BACKUP = os.path.join(ROOT, "Tools", "fonts", "BalooBhai-Regular.original.ttf")

DOT_BELOW_BOTTOM = -227   # đáy chấm dưới ở ẹ, ọ, ụ…


def main():
    os.makedirs(os.path.dirname(BACKUP), exist_ok=True)
    if not os.path.exists(BACKUP):
        shutil.copyfile(FONT, BACKUP)
    font = TTFont(BACKUP)
    glyf = font["glyf"]
    cmap = font.getBestCmap()
    for cp in (0x1EA1, 0x1EA0):
        name = cmap[cp]
        glyph = glyf[name]
        coords, ends, _ = glyph.getCoordinates(glyf)
        start = ends[-2] + 1                        # đường viền cuối cùng = dấu chấm
        dot = range(start, ends[-1] + 1)
        dy = DOT_BELOW_BOTTOM - min(coords[i][1] for i in dot)
        for i in dot:
            glyph.coordinates[i] = (glyph.coordinates[i][0], glyph.coordinates[i][1] + dy)
        glyph.recalcBounds(glyf)
        print(f"{name}: dời dấu chấm {dy} đơn vị")
    font.save(FONT)
    print("Đã ghi", FONT)


if __name__ == "__main__":
    main()
