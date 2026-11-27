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

        private const string ClipFolder = "Assets/_Original/WhatTheFlock/AnimationClip";

        /// <summary>
        /// Clip đổi sprite theo khung (vd. bàn tay hướng dẫn HandClickAnimation) bị bản rip nối nhầm vào một thuộc tính
        /// MonoBehaviour mang tên mã hoá ("script_0x…") thay vì <c>Image.m_Sprite</c> → Animator chạy mà hình đứng yên.
        /// Nối lại các đường khung sprite đó vào Image.m_Sprite (giữ nguyên khung, thời gian).
        /// </summary>
        [MenuItem("WTF/Repair/Fix Sprite Animation Bindings")]
        public static void FixSpriteAnimationBindings()
        {
            var count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { ClipFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) continue;
                foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    if (b.type != typeof(MonoBehaviour) || !b.propertyName.StartsWith("script_")) continue;
                    var keys = AnimationUtility.GetObjectReferenceCurve(clip, b);
                    if (keys.Length == 0 || !(keys[0].value is Sprite)) continue;
                    var fixedBinding = EditorCurveBinding.PPtrCurve(b.path, typeof(UnityEngine.UI.Image), "m_Sprite");
                    AnimationUtility.SetObjectReferenceCurve(clip, b, null);
                    AnimationUtility.SetObjectReferenceCurve(clip, fixedBinding, keys);
                    EditorUtility.SetDirty(clip);
                    count++;
                    Debug.Log($"[WTF] {path}: '{b.propertyName}' → Image.m_Sprite ({keys.Length} khung)");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[WTF] Đã nối lại {count} đường khung sprite vào Image.m_Sprite.");
        }

        private const string SpineFolder = "Assets/_Original/FrogMatch/Spine";
        /// <summary>Material SkeletonGraphic dùng cho atlas straight alpha (builder UI FrogMatch lấy đúng file này).</summary>
        public const string SpineGraphicMaterial = "Assets/_Game/Art/UI/FM_SkeletonGraphic_Straight.mat";

        /// <summary>
        /// Atlas Spine của FrogMatch (đã đổi sang straight alpha bằng Tools/prepare_spine_textures.py): đặt importer đúng cho Linear —
        /// sRGB bật, giữ đúng cỡ (NPOT = None; bị co về lũy thừa 2 là lệch ô cắt, vỡ viền), không nén; bật Straight Alpha trên material.
        /// </summary>
        [MenuItem("WTF/Repair/Fix Spine Textures")]
        public static void FixSpineTextures()
        {
            var count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpineFolder }))
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is TextureImporter imp)) continue;
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                imp.alphaSource = TextureImporterAlphaSource.FromInput;
                imp.alphaIsTransparency = true;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
                count++;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { SpineFolder }))
                SetStraight(AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid)));

            var ui = AssetDatabase.LoadAssetAtPath<Material>(SpineGraphicMaterial);
            if (ui == null)
            {
                foreach (var g in AssetDatabase.FindAssets("SkeletonGraphicDefault t:Material"))
                {
                    var src = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                    if (src == null || src.name != "SkeletonGraphicDefault") continue;
                    System.IO.Directory.CreateDirectory("Assets/_Game/Art/UI");
                    ui = new Material(src);
                    AssetDatabase.CreateAsset(ui, SpineGraphicMaterial);
                    break;
                }
            }
            SetStraight(ui);
            if (ui != null)
            {
                ui.SetFloat("_CanvasGroupCompatible", 1f);
                ui.EnableKeyword("_CANVAS_GROUP_COMPATIBLE");
                EditorUtility.SetDirty(ui);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[WTF] Đã sửa {count} texture Spine (sRGB, đúng cỡ, straight alpha).");
        }

        private static void SetStraight(Material m)
        {
            if (m == null) return;
            m.SetFloat("_StraightAlphaInput", 1f);
            m.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
            EditorUtility.SetDirty(m);
        }
    }
}
