"""
Đọc dữ liệu UI GỐC (Image / TextMeshPro) từ bản build: script UI của bản rip bị "dummy" nên sprite, màu, chữ bị mất.
Script này đi theo cây GameObject có tên cho trước và in, cho từng đối tượng:
  - sprite mà component tham chiếu (dò mọi PPtr trong dữ liệu thô khớp với một Sprite),
  - màu Graphic (m_Color, ngay sau m_Material),
  - các chuỗi chữ (m_text của TMP),
  - Image.m_Type (Simple/Sliced/Tiled/Filled) và PPU multiplier khi đọc được.

Cách dùng:
  python -I Tools/dump_ui_graphics.py "<thư mục assets/bin/Data>" SettingsPanel FeaturePanel TutorialPanel
"""
import struct
import sys

import UnityPy


def read_str(raw, off):
    n = struct.unpack_from("<i", raw, off)[0]
    if n < 0 or n > 4096 or off + 4 + n > len(raw):
        return None, off
    s = raw[off + 4: off + 4 + n]
    end = off + 4 + n
    end += (-end) % 4
    try:
        return s.decode("utf-8"), end
    except UnicodeDecodeError:
        return None, off


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    data_dir, roots = sys.argv[1], set(sys.argv[2:])
    env = UnityPy.load(data_dir)

    sprites = {}       # (assets_file name, path_id) -> sprite name
    scripts = {}       # path_id -> class name
    gos = {}           # (file, path_id) -> obj
    for obj in env.objects:
        t = obj.type.name
        if t == "Sprite":
            sprites[obj.path_id] = obj.read().m_Name
        elif t == "MonoScript":
            s = obj.read()
            scripts[obj.path_id] = getattr(s, "m_ClassName", None) or getattr(s, "name", "")
        elif t == "GameObject":
            gos[(obj.assets_file.name, obj.path_id)] = obj

    def describe_mb(comp):
        raw = comp.get_raw_data()
        script_id = struct.unpack_from("<q", raw, 20)[0]
        cls = scripts.get(script_id, "?")
        name, off = read_str(raw, 28)
        info = [cls]
        if cls in ("Image", "RawImage", "TextMeshProUGUI", "TextMeshPro"):
            # m_Material PPtr(12) rồi m_Color(16)
            try:
                c = struct.unpack_from("<4f", raw, off + 12)
                info.append("color=(%.3f,%.3f,%.3f,%.3f)" % c)
            except struct.error:
                pass
        # dò PPtr trỏ tới sprite
        found = []
        for o in range(28, len(raw) - 12, 4):
            fid, pid = struct.unpack_from("<iq", raw, o)
            if 0 <= fid < 64 and pid in sprites and pid != 0:
                found.append(sprites[pid])
        if found:
            info.append("sprite=" + ",".join(dict.fromkeys(found)))
            if cls == "Image":
                # ngay sau m_Sprite: m_Type int32
                for o in range(28, len(raw) - 16, 4):
                    fid, pid = struct.unpack_from("<iq", raw, o)
                    if pid in sprites and 0 <= fid < 64:
                        typ = struct.unpack_from("<i", raw, o + 12)[0]
                        tail = raw[o + 12:]
                        ppu = struct.unpack_from("<f", tail, len(tail) - 4)[0] if len(tail) >= 4 else None
                        info.append("type=%s ppuMul~%.2f" % ({0: "Simple", 1: "Sliced", 2: "Tiled", 3: "Filled"}.get(typ, typ), ppu))
                        break
        if cls.startswith("TextMeshPro"):
            texts = []
            o = off
            while o < len(raw) - 4:
                s, end = read_str(raw, o)
                if s and end > o and len(s) >= 1 and s.isprintable() and any(ch.isalpha() for ch in s):
                    texts.append(s)
                    o = end
                else:
                    o += 4
            if texts:
                info.append("text=" + " | ".join(repr(t) for t in texts[:4]))
            # cỡ chữ: dò float 8..200 sau chuỗi đầu tiên
        return " ".join(info)

    def walk(go_obj, depth):
        go = go_obj.read()
        line = "  " * depth + go.m_Name + ("" if go.m_IsActive else " [off]")
        comps = []
        tr = None
        for c in go.m_Components:
            ptr = c.component if hasattr(c, "component") else c
            try:
                co = ptr.deref()
            except Exception:
                continue
            tn = co.type.name
            if tn in ("RectTransform", "Transform"):
                tr = co
            elif tn == "MonoBehaviour":
                comps.append(describe_mb(co))
            elif tn not in ("CanvasRenderer",):
                comps.append(tn)
        print(line + "  {" + "; ".join(comps) + "}")
        if tr is not None:
            t = tr.read()
            for ch in t.m_Children:
                try:
                    cgo = ch.deref().read().m_GameObject.deref()
                except Exception:
                    continue
                walk(cgo, depth + 1)

    for key, obj in gos.items():
        try:
            if obj.read().m_Name in roots:
                print("=== %s (%s)" % (obj.read().m_Name, key[0]))
                walk(obj, 0)
        except Exception as e:  # noqa
            print("ERR", e)


if __name__ == "__main__":
    main()
