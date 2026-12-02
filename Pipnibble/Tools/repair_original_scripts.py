"""
Khôi phục tham chiếu script của package (UI, TextMeshPro, URP…) trong ArtSource/OriginalRip/WhatTheFlock.

AssetRipper xuất kèm bản "dummy" của mọi script (cả script của package Unity) với GUID riêng, nằm trong
ExportedProject/Assets/Scripts/<Assembly>/… Chúng ta KHÔNG copy thư mục Scripts nên các component Image, Button,
TextMeshProUGUI, Volume… trong scene/prefab gốc bị "Missing Script". Tool này đổi GUID dummy → GUID script thật
của package (tra theo tên lớp + assembly), giữ nguyên toàn bộ dữ liệu serialize của component.

Script game riêng (Assembly-CSharp) không có bản thật → giữ nguyên (sẽ là Missing, code mới thay thế).

Cách dùng:
  python -I Tools/repair_original_scripts.py [--dry]
  python -I Tools/repair_original_scripts.py --orig ArtSource/OriginalRip/FrogMatch --export "<ExportedProject/Assets/Scripts>"
    (bản rip FrogMatch: thêm spine-unity, và lớp chữ riêng TextMeshProUGUIOverrideMaterial → TextMeshProUGUI)
"""
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ORIG = os.path.join(ROOT, "ArtSource", "OriginalRip", "WhatTheFlock")
EXPORT_SCRIPTS = r"D:/GitHub/FeedtheFlock/prototype/assets/what the flock/unity_export/ExportedProject/Assets/Scripts"
EDITOR_DATA = r"C:/Program Files/Unity/Hub/Editor/2022.3.62f3/Editor/Data"
TEXT_EXT = (".prefab", ".unity", ".asset", ".mat", ".controller")
SCRIPT_REF = re.compile(r"m_Script: \{fileID: (-?\d+), guid: ([0-9a-f]{32}), type: 3\}")

# assembly trong bản export → thư mục nguồn thật (package) để tìm script cùng tên lớp
# lớp riêng của game là bản kế thừa lớp package (dữ liệu y hệt) → trỏ về lớp package
ALIASES = {
    "Assembly-CSharp/TextMeshProUGUIOverrideMaterial": ("Unity.TextMeshPro", "TextMeshProUGUI"),
}

ASSEMBLY_SOURCES = {
    "spine-unity": ["{cache}/com.esotericsoftware.spine.spine-unity@*/Runtime"],
    "UnityEngine.UI": ["{builtin}/com.unity.ugui/Runtime"],
    "Unity.TextMeshPro": ["{cache}/com.unity.textmeshpro@*/Scripts/Runtime"],
    "Unity.RenderPipelines.Universal.Runtime": ["{cache}/com.unity.render-pipelines.universal@*/Runtime"],
    "Unity.RenderPipelines.Core.Runtime": ["{cache}/com.unity.render-pipelines.core@*/Runtime"],
}


def guid_of(meta_path):
    m = re.search(r"guid: ([0-9a-f]{32})", open(meta_path, encoding="utf-8").read())
    return m.group(1) if m else None


def class_index(folders):
    """{tên lớp: guid} của mọi file .cs trong các thư mục (tên file = tên lớp, quy ước Unity)."""
    out = {}
    for folder in folders:
        for root, _, files in os.walk(folder):
            for fn in files:
                if fn.endswith(".cs") and os.path.exists(os.path.join(root, fn + ".meta")):
                    out.setdefault(fn[:-3], guid_of(os.path.join(root, fn + ".meta")))
    return out


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    global ORIG, EXPORT_SCRIPTS
    args = sys.argv[1:]
    dry = "--dry" in args
    for flag in ("--orig", "--export"):
        if flag in args:
            i = args.index(flag)
            if flag == "--orig": ORIG = os.path.join(ROOT, args[i + 1])
            else: EXPORT_SCRIPTS = args[i + 1]
    cache = os.path.join(ROOT, "Library", "PackageCache")
    builtin = os.path.join(EDITOR_DATA, "Resources", "PackageManager", "BuiltInPackages")

    # 1. GUID dummy → (assembly, lớp)
    dummy = {}
    for root, _, files in os.walk(EXPORT_SCRIPTS):
        for fn in files:
            if fn.endswith(".cs.meta"):
                rel = os.path.relpath(os.path.join(root, fn), EXPORT_SCRIPTS).replace("\\", "/")
                dummy[guid_of(os.path.join(root, fn))] = (rel.split("/")[0], fn[:-len(".cs.meta")])

    # 2. lớp → GUID thật theo assembly
    real = {}
    for asm, patterns in ASSEMBLY_SOURCES.items():
        folders = []
        for p in patterns:
            folders += glob.glob(p.format(cache=cache, builtin=builtin))
        real[asm] = class_index(folders)

    remap, missing = {}, {}
    changed = 0
    for dirpath, _, files in os.walk(ORIG):
        for fn in files:
            if not fn.endswith(TEXT_EXT):
                continue
            path = os.path.join(dirpath, fn)
            text = open(path, encoding="utf-8", errors="surrogateescape").read()

            def repl(m):
                fid, g = m.group(1), m.group(2)
                if g not in dummy:
                    return m.group(0)
                asm, cls = dummy[g]
                asm, cls = ALIASES.get(f"{asm}/{cls}", (asm, cls))
                new_g = real.get(asm, {}).get(cls)
                if not new_g:
                    missing[f"{asm}/{cls}"] = missing.get(f"{asm}/{cls}", 0) + 1
                    return m.group(0)
                remap[f"{asm}/{cls}"] = new_g
                return f"m_Script: {{fileID: 11500000, guid: {new_g}, type: 3}}"

            new = SCRIPT_REF.sub(repl, text)
            if new != text:
                changed += 1
                if not dry:
                    open(path, "w", encoding="utf-8", errors="surrogateescape", newline="").write(new)

    print("Đã trỏ lại script package:")
    for k in sorted(remap):
        print(f"  {k} → {remap[k]}")
    print("Không có bản thật (script game, sẽ là Missing):")
    for k, n in sorted(missing.items(), key=lambda kv: -kv[1]):
        print(f"  {k} x{n}")
    print(f"Xong: {changed} file{' (chạy thử)' if dry else ''}.")


if __name__ == "__main__":
    main()
