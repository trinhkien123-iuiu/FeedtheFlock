"""Gom asset gốc (đã rip) cần cho các prefab/scene được chỉ định, kèm toàn bộ phụ thuộc theo GUID,
chép NGUYÊN VẸN (giữ .meta, giữ GUID) vào ArtSource/OriginalRip/WhatTheFlock/... của project Unity.

- Không chép script (game gốc là IL2CPP, script rip chỉ là lớp rỗng) -> component script sẽ là "Missing",
  được dọn ở bước Editor (OriginalAssetsCleaner) chứ không sửa file gốc.
- Không chép SDK/plugin rác (Voodoo, Facebook, GameAnalytics, DebugUI...).
Dùng: python -I Tools/collect_rip_assets.py [--dry] [--src <ExportedProject/Assets>] [--dst <thư mục trong Assets>] seed1 seed2 ...
      (seed là đường dẫn tương đối trong ExportedProject/Assets; mặc định src/dst là bản rip What The Flock)
      seed có thể là "@file.txt": mỗi dòng một seed.
"""
import os, re, sys, shutil, json
SRC = r"D:/GitHub/FeedtheFlock/prototype/assets/what the flock/unity_export/ExportedProject/Assets"
DST = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "ArtSource", "OriginalRip", "WhatTheFlock")
SKIP_DIRS = ("Scripts/", "VoodooPackages/", "Plugins/")
GUID_RE = re.compile(rb"guid: ([0-9a-f]{32})")
TEXT_EXT = (".prefab", ".unity", ".mat", ".asset", ".controller", ".anim", ".overrideController", ".mask", ".playable", ".shadergraph")

def build_index():
    idx = {}
    for root, _, files in os.walk(SRC):
        for f in files:
            if f.endswith(".meta"):
                p = os.path.join(root, f)
                with open(p, "rb") as fh:
                    m = re.search(rb"guid: ([0-9a-f]{32})", fh.read(400))
                if m: idx[m.group(1).decode()] = os.path.relpath(p[:-5], SRC).replace("\\", "/")
    return idx

def collect(seeds, idx):
    todo, seen = list(seeds), set()
    while todo:
        rel = todo.pop()
        if rel in seen or any(rel.startswith(s) for s in SKIP_DIRS): continue
        seen.add(rel)
        path = os.path.join(SRC, rel)
        if os.path.isdir(path) or not rel.endswith(TEXT_EXT): continue
        with open(path, "rb") as fh: data = fh.read()
        for g in set(GUID_RE.findall(data)):
            r = idx.get(g.decode())
            if r and r not in seen: todo.append(r)
    return sorted(seen)

if __name__ == "__main__":
    args = sys.argv[1:]; dry = "--dry" in args; args = [a for a in args if a != "--dry"]
    for flag in ("--src", "--dst"):
        if flag in args:
            i = args.index(flag); val = args[i + 1]; del args[i:i + 2]
            if flag == "--src": SRC = val
            else: DST = val if os.path.isabs(val) else os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), val)
    seeds = []
    for a in args:
        if a.startswith("@"):
            seeds += [l.strip() for l in open(a[1:], encoding="utf-8") if l.strip()]
        else:
            seeds.append(a)
    idx = build_index(); files = collect(seeds, idx)
    total = 0
    for rel in files:
        s = os.path.join(SRC, rel); d = os.path.join(DST, rel)
        if os.path.isdir(s): continue
        # Không ghi đè file đã có: shader trong ArtSource/OriginalRip được sinh lại bằng ShaderRipper (bản rip chỉ là dummy).
        if os.path.exists(d): continue
        total += os.path.getsize(s)
        if not dry:
            os.makedirs(os.path.dirname(d), exist_ok=True)
            shutil.copy2(s, d); shutil.copy2(s + ".meta", d + ".meta")
    by = {}
    for rel in files: by[rel.split("/")[0]] = by.get(rel.split("/")[0], 0) + 1
    print(json.dumps({"files": len(files), "MB": round(total/1e6, 1), "by_folder": by, "dry": dry}, ensure_ascii=False))
