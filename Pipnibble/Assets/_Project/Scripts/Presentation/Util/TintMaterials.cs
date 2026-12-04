using System.Collections.Generic;
using UnityEngine;
using WTF.Data.Config;

namespace WTF.Presentation.Util
{
    /// <summary>
    /// Bản vật liệu đã nhuộm sẵn theo (vật liệu gốc, màu), dùng chung cho mọi vật cùng màu.
    /// Thay cho MaterialPropertyBlock: renderer có property block bị loại khỏi SRP Batcher → mỗi hạt/ếch một lệnh vẽ riêng (lag trên phone).
    /// </summary>
    public static class TintMaterials
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int ShadowTintId = Shader.PropertyToID("_ShadowTint");
        private static readonly int RimStrengthId = Shader.PropertyToID("_RimStrength");
        private static readonly Dictionary<(Material, Color32, ColorPalette, int), Material> Cache =
            new Dictionary<(Material, Color32, ColorPalette, int), Material>();
        // bản nhuộm → vật liệu gốc, để nhuộm lại một renderer đã nhuộm không chồng bản sao lên bản sao
        private static readonly Dictionary<Material, Material> Origin = new Dictionary<Material, Material>();

        private static Material Get(Material source, Color tint, ColorPalette palette, int colorId)
        {
            if (source == null) return null;
            if (Origin.TryGetValue(source, out var original)) source = original;
            var key = (source, (Color32)tint, palette, colorId);
            if (Cache.TryGetValue(key, out var mat) && mat != null) return mat;
            var surface = palette != null ? palette.SurfaceMaterial : null;
            mat = new Material(surface != null ? surface : source) { name = source.name + "_" + ColorUtility.ToHtmlStringRGB(tint) };
            if (surface != null && source.HasProperty(BaseMapId))
                mat.SetTexture(BaseMapId, source.GetTexture(BaseMapId));

            mat.SetColor(BaseColorId, tint);
            if (palette != null && mat.HasProperty(RimColorId) && palette.TryGetSurfaceColors(colorId, out var rim, out var shadow))
            {
                mat.SetColor(RimColorId, rim);
                mat.SetColor(ShadowTintId, shadow);
                mat.SetFloat(RimStrengthId, palette.RimStrength);
            }
            Cache[key] = mat;
            Origin[mat] = source;
            return mat;
        }

        /// <summary>Nhuộm cả renderer (mọi slot) hoặc chỉ slot <paramref name="slot"/>.</summary>
        public static void Apply(Renderer r, Color tint, int slot = -1, ColorPalette palette = null, int colorId = -1)
        {
            if (r == null) return;
            var mats = r.sharedMaterials;
            if (slot >= 0 && slot < mats.Length) mats[slot] = Get(mats[slot], tint, palette, colorId);
            else for (var i = 0; i < mats.Length; i++) mats[i] = Get(mats[i], tint, palette, colorId);
            r.sharedMaterials = mats;
        }
    }
}
