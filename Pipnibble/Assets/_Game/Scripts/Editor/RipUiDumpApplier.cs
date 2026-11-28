using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace WTF.Editor
{
    /// <summary>
    /// Bản rip IL2CPP mất dữ liệu của mọi component UI (Image không sprite, chữ trống). Tools/dump_ui_graphics.py --json
    /// đọc lại dữ liệu thô từ bản build; bước này ÁP dữ liệu đó vào prefab đã copy (khung + RectTransform vẫn đúng):
    /// sprite / kiểu / màu / fill của Image, chữ + cỡ chữ của TMP, rồi gỡ script game bị thiếu.
    /// Khoá trong JSON: "Gốc/Tên#chỉ số anh em/…" — khớp đúng thứ tự con như trong bản build.
    /// </summary>
    public static class RipUiDumpApplier
    {
        private const string FrogMatchDump = "Tools/frogmatch_ui_dump.json";
        private const string FrogMatchRoot = "Assets/_Original/FrogMatch";
        private const string FontName = "Baloo SDF";

        [MenuItem("WTF/Repair/Apply UI Dump (FrogMatch)")]
        public static void ApplyFrogMatch() => Apply(FrogMatchDump, FrogMatchRoot);

        public static void Apply(string dumpPath, string root)
        {
            if (!File.Exists(dumpPath)) { Debug.LogWarning("[WTF] Chưa có " + dumpPath); return; }
            var dump = ParseDump(File.ReadAllText(dumpPath));

            var sprites = new Dictionary<string, Sprite>();
            // theo đường dẫn Resources (không phân biệt hoa thường): nhiều sprite trùng tên, vd. "bg" ở lobby và gameover
            var byPath = new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { root }))
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)))
                    if (o is Sprite s)
                    {
                        if (!sprites.ContainsKey(s.name)) sprites[s.name] = s;
                        var ap = AssetDatabase.GUIDToAssetPath(g);
                        var at = ap.IndexOf("/RipResources/", System.StringComparison.OrdinalIgnoreCase);
                        if (at >= 0) byPath[Path.ChangeExtension(ap.Substring(at + "/RipResources/".Length), null).Replace('\\', '/')] = s;
                    }
            TMP_FontAsset font = null;
            foreach (var g in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g));
                if (f != null && f.name == FontName) font = f;
            }
            if (font == null) Debug.LogWarning("[WTF] Không thấy font " + FontName);

            int prefabs = 0, images = 0, texts = 0, missingSprites = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var go = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var touched = false;
                    foreach (var kv in Walk(go.transform, go.name))
                    {
                        if (!dump.TryGetValue(kv.Key, out var comps)) continue;
                        var t = kv.Value;
                        foreach (var c in comps)
                        {
                            if (c.cls == "Image" && t.TryGetComponent<Image>(out var img))
                            {
                                if (c.sprite != null)
                                {
                                    Sprite sp = null;
                                    if (c.spritePath != null && byPath.TryGetValue(c.spritePath, out var exact)) sp = exact;
                                    else sprites.TryGetValue(c.sprite, out sp);
                                    if (sp != null) img.sprite = sp;
                                    else { missingSprites++; Debug.LogWarning($"[WTF] {path}: thiếu sprite '{c.sprite}' ({kv.Key})"); }
                                }
                                if (c.color != null) img.color = c.color.Value;
                                if (c.type >= 0) img.type = (Image.Type)c.type;
                                img.preserveAspect = c.preserve;
                                img.fillCenter = c.fillCenter;
                                img.fillMethod = (Image.FillMethod)Mathf.Clamp(c.fillMethod, 0, 4);
                                img.fillAmount = c.fillAmount;
                                img.fillClockwise = c.fillClockwise;
                                img.fillOrigin = c.fillOrigin;
                                if (c.ppu > 0.01f && c.ppu < 100f) img.pixelsPerUnitMultiplier = c.ppu;
                                img.enabled = c.enabled;
                                images++;
                                touched = true;
                            }
                            else if (c.cls.StartsWith("TextMeshPro") && t.TryGetComponent<TextMeshProUGUI>(out var tmp))
                            {
                                if (font != null) tmp.font = font;
                                tmp.text = c.text == null || c.text == "n" ? string.Empty : c.text;
                                if (c.fontSize > 0f) tmp.fontSize = c.fontSize;
                                tmp.alignment = TextAlignmentOptions.Center;
                                tmp.enableWordWrapping = false;
                                tmp.overflowMode = TextOverflowModes.Overflow;
                                tmp.raycastTarget = false;
                                tmp.enabled = c.enabled;
                                texts++;
                                touched = true;
                            }
                        }
                    }
                    var removed = 0;
                    foreach (var tr in go.GetComponentsInChildren<Transform>(true))
                        removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
                    if (touched || removed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(go, path);
                        prefabs++;
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(go); }
            }
            Debug.Log($"[WTF] Áp UI dump: {prefabs} prefab, {images} Image, {texts} chữ, thiếu {missingSprites} sprite.");
        }

        /// <summary>Đường dẫn "Gốc/Tên#i/…" của mọi object trong prefab (i = thứ tự anh em).</summary>
        private static IEnumerable<KeyValuePair<string, Transform>> Walk(Transform t, string path)
        {
            yield return new KeyValuePair<string, Transform>(path, t);
            for (var i = 0; i < t.childCount; i++)
            {
                var c = t.GetChild(i);
                foreach (var kv in Walk(c, $"{path}/{c.name}#{i}")) yield return kv;
            }
        }

        private sealed class Comp
        {
            public string cls = "";
            public bool enabled = true;
            public Color? color;
            public string sprite;
            public string spritePath;
            public int type = -1;
            public float ppu;
            public bool preserve, fillCenter = true, fillClockwise = true;
            public int fillMethod, fillOrigin;
            public float fillAmount = 1f;
            public string text;
            public float fontSize;
        }

        // ---------------------------------------------------------------- JSON tối giản (JsonUtility không đọc được dictionary)
        private static Dictionary<string, List<Comp>> ParseDump(string json)
        {
            var root = (Dictionary<string, object>)new MiniJson(json).Parse();
            var outp = new Dictionary<string, List<Comp>>();
            foreach (var kv in root)
            {
                var node = (Dictionary<string, object>)kv.Value;
                var list = new List<Comp>();
                foreach (Dictionary<string, object> d in (List<object>)node["comps"])
                {
                    var c = new Comp { cls = (string)d["cls"] };
                    if (d.TryGetValue("enabled", out var en)) c.enabled = (bool)en;
                    if (d.TryGetValue("color", out var col))
                    {
                        var a = (List<object>)col;
                        c.color = new Color(F(a[0]), F(a[1]), F(a[2]), F(a[3]));
                    }
                    if (d.TryGetValue("sprite", out var sp)) c.sprite = (string)sp;
                    if (d.TryGetValue("spritePath", out var spp)) c.spritePath = (string)spp;
                    if (d.TryGetValue("type", out var ty)) c.type = (int)F(ty);
                    if (d.TryGetValue("ppu", out var ppu)) c.ppu = F(ppu);
                    if (d.TryGetValue("preserve", out var pa)) c.preserve = (bool)pa;
                    if (d.TryGetValue("fillCenter", out var fc)) c.fillCenter = (bool)fc;
                    if (d.TryGetValue("fillMethod", out var fm)) c.fillMethod = (int)F(fm);
                    if (d.TryGetValue("fillAmount", out var fa)) c.fillAmount = F(fa);
                    if (d.TryGetValue("fillClockwise", out var fcw)) c.fillClockwise = (bool)fcw;
                    if (d.TryGetValue("fillOrigin", out var fo)) c.fillOrigin = (int)F(fo);
                    if (d.TryGetValue("text", out var tx)) c.text = (string)tx;
                    if (d.TryGetValue("fontSize", out var fs)) c.fontSize = F(fs);
                    list.Add(c);
                }
                outp[kv.Key] = list;
            }
            return outp;
        }

        private static float F(object o) => o is double d ? (float)d : o is long l ? l : 0f;

        private sealed class MiniJson
        {
            private readonly string _s;
            private int _i;
            public MiniJson(string s) { _s = s; }

            public object Parse()
            {
                Ws();
                var c = _s[_i];
                if (c == '{') return Obj();
                if (c == '[') return Arr();
                if (c == '"') return Str();
                if (c == 't') { _i += 4; return true; }
                if (c == 'f') { _i += 5; return false; }
                if (c == 'n') { _i += 4; return null; }
                return Num();
            }

            private void Ws() { while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++; }

            private Dictionary<string, object> Obj()
            {
                var d = new Dictionary<string, object>();
                _i++; Ws();
                if (_s[_i] == '}') { _i++; return d; }
                while (true)
                {
                    Ws(); var k = Str(); Ws(); _i++; // :
                    d[k] = Parse(); Ws();
                    if (_s[_i++] == '}') return d;
                }
            }

            private List<object> Arr()
            {
                var l = new List<object>();
                _i++; Ws();
                if (_s[_i] == ']') { _i++; return l; }
                while (true)
                {
                    l.Add(Parse()); Ws();
                    if (_s[_i++] == ']') return l;
                }
            }

            private string Str()
            {
                var sb = new System.Text.StringBuilder();
                _i++;
                while (_s[_i] != '"')
                {
                    var c = _s[_i++];
                    if (c == '\\')
                    {
                        var e = _s[_i++];
                        if (e == 'u') { sb.Append((char)System.Convert.ToInt32(_s.Substring(_i, 4), 16)); _i += 4; }
                        else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e);
                    }
                    else sb.Append(c);
                }
                _i++;
                return sb.ToString();
            }

            private object Num()
            {
                var st = _i;
                while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
                var t = _s.Substring(st, _i - st);
                if (t.IndexOf('.') < 0 && t.IndexOf('e') < 0 && t.IndexOf('E') < 0) return long.Parse(t);
                return double.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
