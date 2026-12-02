"""
Sửa tham chiếu shader trong ArtSource/OriginalRip/WhatTheFlock (chạy lại được, không sửa tay).

Bản rip chứa các shader URP "dummy" (chỉ còn khối Properties) trùng tên với shader thật của package URP
→ Shader.Find và material trỏ vào bản rỗng, hiện màu hồng. Tool này:
  1. đổi GUID của dummy thành GUID shader thật của package trong mọi .mat/.prefab/.unity/.asset của ArtSource/OriginalRip;
  2. xoá file dummy (.shader + .meta) để không còn trùng tên.

Shader Toony Colors Pro 2 KHÔNG nằm ở đây: nó được dịch lại từ GLSL gốc bằng Tools/ShaderRipper/glsl_to_unity.py --urp.

Cách dùng (Unity nên đóng hoặc chạy xong thì Refresh):
  python -I Tools/repair_original_shaders.py [--dry]
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORIG = os.path.join(ROOT, "ArtSource", "OriginalRip", "WhatTheFlock")
SHADER_DIR = os.path.join(ORIG, "Shader")

# file dummy trong bản rip → shader thật trong package URP
DUMMY_TO_PACKAGE = {
    "Universal Render Pipeline_Lit.shader": "Shaders/Lit.shader",
    "Universal Render Pipeline_Unlit.shader": "Shaders/Unlit.shader",
    "Universal Render Pipeline_Particles_Unlit.shader": "Shaders/Particles/ParticlesUnlit.shader",
    "Universal Render Pipeline_2D_Sprite-Unlit-Default.shader": "Shaders/2D/Sprite-Unlit-Default.shader",
}
TEXT_EXT = (".mat", ".prefab", ".unity", ".asset")


def guid_of(meta_path):
    m = re.search(r"guid: ([0-9a-f]{32})", open(meta_path, encoding="utf-8").read())
    return m.group(1) if m else None


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    dry = "--dry" in sys.argv
    urp = glob.glob(os.path.join(ROOT, "Library", "PackageCache", "com.unity.render-pipelines.universal@*"))
    if not urp:
        sys.exit("Không thấy package URP trong Library/PackageCache (mở project bằng Unity một lần trước).")
    urp = urp[0]

    remap = {}
    for dummy, pkg in DUMMY_TO_PACKAGE.items():
        meta = os.path.join(SHADER_DIR, dummy + ".meta")
        if not os.path.exists(meta):
            continue  # đã sửa từ lần chạy trước
        remap[guid_of(meta)] = (guid_of(os.path.join(urp, pkg + ".meta")), dummy)

    # TextMeshPro SSD: shader thật nằm trong TMP Essential Resources (Assets/TextMesh Pro, nhập từ package TMP)
    tmp_meta = os.path.join(ROOT, "Assets", "TextMesh Pro", "Shaders", "TMP_SDF SSD.shader.meta")
    dummy_tmp = "TextMeshPro_Distance Field SSD.shader"
    if os.path.exists(os.path.join(SHADER_DIR, dummy_tmp + ".meta")):
        if not os.path.exists(tmp_meta):
            sys.exit("Thiếu TMP Essential Resources (Window > TextMeshPro > Import TMP Essential Resources).")
        remap[guid_of(os.path.join(SHADER_DIR, dummy_tmp + ".meta"))] = (guid_of(tmp_meta), dummy_tmp)

    changed = 0
    for dirpath, _, files in os.walk(ORIG):
        for fn in files:
            if not fn.endswith(TEXT_EXT):
                continue
            path = os.path.join(dirpath, fn)
            text = open(path, encoding="utf-8", errors="surrogateescape").read()
            new = text
            for old, (pkg_guid, _) in remap.items():
                new = new.replace(f"guid: {old}", f"guid: {pkg_guid}")
            if new != text:
                changed += 1
                print(f"  sửa {os.path.relpath(path, ROOT)}")
                if not dry:
                    open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(new)

    for _, (_, dummy) in remap.items():
        print(f"  xoá dummy {dummy}")
        if not dry:
            os.remove(os.path.join(SHADER_DIR, dummy))
            os.remove(os.path.join(SHADER_DIR, dummy + ".meta"))
    print(f"Xong: {len(remap)} shader dummy, {changed} file được trỏ lại{' (chạy thử)' if dry else ''}.")


if __name__ == "__main__":
    main()
