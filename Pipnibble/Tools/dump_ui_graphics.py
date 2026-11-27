"""
Đọc dữ liệu UI GỐC (Image / TextMeshPro) từ bản build: script UI của bản rip bị "dummy" nên sprite, màu, chữ bị mất.
Script này đi theo cây GameObject có tên cho trước và in, cho từng đối tượng:
  - sprite mà component tham chiếu (dò mọi PPtr trong dữ liệu thô khớp với một Sprite),
  - màu Graphic (m_Color, ngay sau m_Material),
  - các chuỗi chữ (m_text của TMP),
  - Image.m_Type (Simple/Sliced/Tiled/Filled) và PPU multiplier khi đọc được.

Cách dùng:
  python -I Tools/dump_ui_graphics.py "<thư mục assets/bin/Data>" SettingsPanel FeaturePanel TutorialPanel
  python -I Tools/dump_ui_graphics.py "<Data>" --json out.json UI_Panel_Lobby UI_Panel_Shop …
    --json: ghi thêm dữ liệu máy đọc được, khoá theo đường dẫn "Root/Con#chỉ số anh em/…" để Editor áp vào prefab
    (menu WTF/Repair/Apply UI Dump).
"""
import json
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
    args = sys.argv[1:]
    json_out = None
    if "--json" in args:
        i = args.index("--json"); json_out = args[i + 1]; del args[i:i + 2]
    data_dir, roots = args[0], set(args[1:])
    dump = {}
    env = UnityPy.load(data_dir)

    sprites = {}       # (assets_file name, path_id) -> sprite name
    sprite_size = {}   # path_id -> (w, h)
    sprite_path = {}   # path_id -> đường dẫn Resources (vd. assets/resources/ui/lobby/bg.png): phân biệt sprite trùng tên
    # Resources trong bản build: danh sách nằm ở ResourceManager.m_Container (đường dẫn → PPtr)
    for o in env.objects:
        if o.type.name == "ResourceManager":
            try:
                for cpath, ptr in o.read_typetree()["m_Container"]:
                    sprite_path.setdefault(ptr["m_PathID"], cpath)
            except Exception as e:  # noqa
                print("ResourceManager:", e)
            break
    scripts = {}       # path_id -> class name
    gos = {}           # (file, path_id) -> obj
    for obj in env.objects:
        t = obj.type.name
        if t == "Sprite":
            sp = obj.read()
            sprites[obj.path_id] = sp.m_Name
            try:
                sprite_size[obj.path_id] = (int(round(sp.m_Rect.width)), int(round(sp.m_Rect.height)))
            except Exception:
                pass
        elif t == "MonoScript":
            s = obj.read()
            scripts[obj.path_id] = getattr(s, "m_ClassName", None) or getattr(s, "name", "")
        elif t == "GameObject":
            gos[(obj.assets_file.name, obj.path_id)] = obj

    def describe_mb(comp, rec=None):
        raw = comp.get_raw_data()
        script_id = struct.unpack_from("<q", raw, 20)[0]
        cls = scripts.get(script_id, "?")
        name, off = read_str(raw, 28)
        info = [cls]
        d = {"cls": cls, "enabled": raw[12] != 0 if len(raw) > 12 else True}  # m_GameObject PPtr(12) rồi m_Enabled
        if rec is not None: rec.append(d)
        if cls in ("Image", "RawImage", "TextMeshProUGUI", "TextMeshPro"):
            # m_Material PPtr(12) rồi m_Color(16)
            try:
                c = struct.unpack_from("<4f", raw, off + 12)
                info.append("color=(%.3f,%.3f,%.3f,%.3f)" % c)
                d["color"] = list(c)
            except struct.error:
                pass
        # dò PPtr trỏ tới sprite
        found = []
        found_ids = []
        for o in range(28, len(raw) - 12, 4):
            fid, pid = struct.unpack_from("<iq", raw, o)
            if 0 <= fid < 64 and pid in sprites and pid != 0:
                found.append(sprites[pid])
                found_ids.append(pid)
        if found:
            info.append("sprite=" + ",".join(dict.fromkeys(found)))
            d["sprite"] = found[0]
            if found_ids[0] in sprite_size:
                d["spriteSize"] = list(sprite_size[found_ids[0]])
            if found_ids[0] in sprite_path:
                d["spritePath"] = sprite_path[found_ids[0]]
            if cls == "Image":
                # ngay sau m_Sprite: m_Type int32
                for o in range(28, len(raw) - 16, 4):
                    fid, pid = struct.unpack_from("<iq", raw, o)
                    if pid in sprites and 0 <= fid < 64:
                        typ = struct.unpack_from("<i", raw, o + 12)[0]
                        tail = raw[o + 12:]
                        ppu = struct.unpack_from("<f", tail, len(tail) - 4)[0] if len(tail) >= 4 else None
                        info.append("type=%s ppuMul~%.2f" % ({0: "Simple", 1: "Sliced", 2: "Tiled", 3: "Filled"}.get(typ, typ), ppu))
                        d["type"] = typ
                        d["ppu"] = ppu
                        # m_PreserveAspect, m_FillCenter, m_FillMethod, m_FillAmount, m_FillClockwise, m_FillOrigin (sau m_Type)
                        try:
                            pa, fc, fm, fa, fcw, fo = struct.unpack_from("<BxxxBxxxifBxxxi", raw, o + 16)
                            d.update(preserve=bool(pa), fillCenter=bool(fc), fillMethod=fm, fillAmount=fa, fillClockwise=bool(fcw), fillOrigin=fo)
                        except struct.error:
                            pass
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
                d["text"] = texts[0]
            # cỡ chữ: m_fontSize == m_fontSizeBase đứng liền nhau, trong khoảng hợp lý
            for o2 in range(off, len(raw) - 8, 4):
                a, b = struct.unpack_from("<2f", raw, o2)
                if a == b and 6.0 <= a <= 300.0 and a == round(a, 2):
                    d["fontSize"] = a
                    info.append("size=%.1f" % a)
                    break
            # cỡ chữ: dò float 8..200 sau chuỗi đầu tiên
        return " ".join(info)

    def walk(go_obj, depth, path=None):
        go = go_obj.read()
        rec = []
        if path is not None:
            dump[path] = {"active": bool(go.m_IsActive), "comps": rec}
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
                comps.append(describe_mb(co, rec))
            elif tn not in ("CanvasRenderer",):
                comps.append(tn)
        print(line + "  {" + "; ".join(comps) + "}")
        if tr is not None:
            t = tr.read()
            for i, ch in enumerate(t.m_Children):
                try:
                    cgo = ch.deref().read().m_GameObject.deref()
                except Exception:
                    continue
                walk(cgo, depth + 1, None if path is None else "%s/%s#%d" % (path, cgo.read().m_Name, i))

    for key, obj in gos.items():
        try:
            if obj.read().m_Name in roots:
                print("=== %s (%s)" % (obj.read().m_Name, key[0]))
                walk(obj, 0, obj.read().m_Name)
        except Exception as e:  # noqa
            print("ERR", e)


    if json_out:
        with open(json_out, "w", encoding="utf-8") as fh:
            json.dump(dump, fh, ensure_ascii=False, indent=1)
        print("JSON:", json_out, len(dump), "đối tượng")


if __name__ == "__main__":
    main()
