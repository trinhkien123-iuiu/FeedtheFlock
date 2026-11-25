"""
Đọc dữ liệu THÔ của MonoBehaviour trong bản build gốc (script IL2CPP bị rỗng nên AssetRipper không xuất được field).
In ra các cụm 4 float trông giống màu (0..1) và mọi float/int/chuỗi, để dò thông số gốc (theme màu, timing animation…).

Cách dùng:
  python -I Tools/dump_monobehaviour.py "<thư mục assets/bin/Data>" EnvironmentChanger [BirdGameAnimationSettings ...]
"""
import struct
import sys

import UnityPy


def floats(raw):
    n = len(raw) // 4
    return list(struct.unpack("<%df" % n, raw[:n * 4]))


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    data_dir, names = sys.argv[1], set(sys.argv[2:])
    env = UnityPy.load(data_dir)
    scripts = {}
    for obj in env.objects:
        if obj.type.name == "MonoScript":
            s = obj.read()
            scripts[obj.path_id] = (getattr(s, "m_ClassName", None) or getattr(s, "name", ""), obj.assets_file.name)
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        raw = obj.get_raw_data()
        # m_Script là PPtr (fileID int32, pathID int64) nằm sau header MonoBehaviour: GameObject PPtr(12) + enabled(4) + script PPtr(12)
        try:
            script_path_id = struct.unpack_from("<q", raw, 12 + 4 + 4)[0]
        except struct.error:
            continue
        cls = scripts.get(script_path_id, ("?", ""))[0]
        if cls not in names:
            continue
        name_len = struct.unpack_from("<i", raw, 28)[0]
        start = 32 + ((name_len + 3) // 4) * 4
        body = raw[start:]
        print(f"=== {cls}  pathID={obj.path_id}  file={obj.assets_file.name}  body={len(body)} byte")
        fl = floats(body)
        ints = struct.unpack("<%di" % (len(body) // 4), body[:len(body) // 4 * 4])
        for i in range(len(fl)):
            f = fl[i]
            tag = ""
            if i + 3 < len(fl) and all(0.0 <= x <= 1.0 for x in fl[i:i + 4]) and fl[i + 3] in (0.0, 1.0):
                r, g, b, a = fl[i:i + 4]
                tag = f"   ← màu? #{int(r * 255):02X}{int(g * 255):02X}{int(b * 255):02X} a={a:g}"
            print(f"  [{i * 4:4d}] f={f: .6g}  i={ints[i]}{tag}")


if __name__ == "__main__":
    main()
