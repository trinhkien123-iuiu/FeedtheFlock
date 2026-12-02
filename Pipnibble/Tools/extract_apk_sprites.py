"""
Trích sprite GỐC còn thiếu trong bản rip, đọc thẳng từ dữ liệu build (assets/bin/Data của APK đã giải nén).
Ghi PNG vào ArtSource/OriginalRip/WhatTheFlock/Texture2D/<tên>.png (KHÔNG ghi đè file đã có) và in viền 9-slice + PPU
để bước Editor (menu WTF/Repair/Import Extracted Sprites) đặt importer đúng như bản gốc.

Cách dùng:
  python -I Tools/extract_apk_sprites.py "<.../assets/bin/Data>" "Asset 29dodo" "Asset 30dodo" ...
Kết quả cũng ghi vào Tools/extracted_sprites.json (tên → border, ppu) cho bước Editor.
"""
import json
import os
import sys

import UnityPy

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DST = os.path.join(ROOT, "ArtSource", "OriginalRip", "WhatTheFlock", "Texture2D")
REPORT = os.path.join(ROOT, "Tools", "extracted_sprites.json")


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    data_dir, names = sys.argv[1], set(sys.argv[2:])
    env = UnityPy.load(data_dir)
    report = json.load(open(REPORT, encoding="utf-8")) if os.path.exists(REPORT) else {}
    for obj in env.objects:
        if obj.type.name != "Sprite":
            continue
        sp = obj.read()
        if sp.m_Name not in names:
            continue
        out = os.path.join(DST, sp.m_Name + ".png")
        b = sp.m_Border
        info = {"border": [b.x, b.y, b.z, b.w], "ppu": sp.m_PixelsToUnits}
        report[sp.m_Name] = info
        if os.path.exists(out):
            print("bỏ qua (đã có):", out)
            continue
        sp.image.save(out)
        print("đã ghi", out, info)
    json.dump(report, open(REPORT, "w", encoding="utf-8"), ensure_ascii=False, indent=2)


if __name__ == "__main__":
    main()
