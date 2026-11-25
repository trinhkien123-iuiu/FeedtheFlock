using UnityEditor;
using UnityEngine;

namespace WTF.Editor
{
    /// <summary>
    /// Sửa asset gốc trong _Original bằng thao tác lặp lại được (KHÔNG sửa tay). Xem Docs/ARCHITECTURE.md mục "Tool sửa _Original".
    /// </summary>
    public static class OriginalAssetRepair
    {
        private const string MaterialFolder = "Assets/_Original/WhatTheFlock/Material";
        private const string UrpParticlesUnlit = "Universal Render Pipeline/Particles/Unlit";

        /// <summary>
        /// Material dùng shader Built-in "Particles/Standard Unlit" (bóng mờ HolderShadow, bụi, confetti…) không vẽ được trên URP.
        /// Chuyển sang URP Particles/Unlit, giữ texture/màu; tên có _ADD → cộng sáng, còn lại → trộn alpha.
        /// </summary>
        [MenuItem("WTF/Repair/Convert Built-in Particle Materials")]
        public static void ConvertBuiltinParticles()
        {
            var urp = Shader.Find(UrpParticlesUnlit);
            var count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null || m.shader.name != "Particles/Standard Unlit") continue;

                var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                var st = m.HasProperty("_MainTex") ? new Vector4(m.mainTextureScale.x, m.mainTextureScale.y, m.mainTextureOffset.x, m.mainTextureOffset.y) : new Vector4(1, 1, 0, 0);
                var col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                var additive = m.name.ToUpperInvariant().Contains("_ADD");

                m.shader = urp;
                m.SetTexture("_BaseMap", tex);
                m.SetVector("_BaseMap_ST", st);
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Surface", 1f);                  // Transparent
                m.SetFloat("_Blend", additive ? 2f : 0f);    // Additive : Alpha
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                EditorUtility.SetDirty(m);
                count++;
                Debug.Log($"[WTF] {path} → {UrpParticlesUnlit} ({(additive ? "cộng sáng" : "alpha")})");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[WTF] Đã chuyển {count} material particle Built-in sang URP.");
        }

        private const string ExtractedReport = "Tools/extracted_sprites.json";
        private const string TextureFolder = "Assets/_Original/WhatTheFlock/Texture2D";

        /// <summary>
        /// Sprite trích từ APK bằng Tools/extract_apk_sprites.py: đặt importer thành Sprite với viền 9-slice + PPU gốc
        /// (số đọc từ Tools/extracted_sprites.json do tool ghi).
        /// </summary>
        [MenuItem("WTF/Repair/Import Extracted Sprites")]
        public static void ImportExtractedSprites()
        {
            if (!System.IO.File.Exists(ExtractedReport)) { Debug.LogWarning("[WTF] Chưa có " + ExtractedReport); return; }
            var json = System.IO.File.ReadAllText(ExtractedReport);
            var entry = new System.Text.RegularExpressions.Regex(
                @"""(?<name>[^""]+)""\s*:\s*\{\s*""border""\s*:\s*\[(?<b>[^\]]*)\]\s*,\s*""ppu""\s*:\s*(?<ppu>[0-9.]+)");
            var count = 0;
            foreach (System.Text.RegularExpressions.Match m in entry.Matches(json))
            {
                var path = TextureFolder + "/" + m.Groups["name"].Value + ".png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                var b = m.Groups["b"].Value.Split(',');
                float F(string x) => float.Parse(x.Trim(), System.Globalization.CultureInfo.InvariantCulture);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = F(m.Groups["ppu"].Value);
                imp.spriteBorder = new Vector4(F(b[0]), F(b[1]), F(b[2]), F(b[3]));
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
                count++;
            }
            Debug.Log($"[WTF] Đã đặt importer cho {count} sprite trích từ APK.");
        }
    }
}
