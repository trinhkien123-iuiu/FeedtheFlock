using UnityEngine;

namespace WTF.Data.Config
{
    /// <summary>Màu theo <c>colorId</c> của level (0 đỏ, 1 xanh dương, 3 xanh lá…; sắc độ đo từ video Car Match cho dịu mắt). Chỉnh trong Inspector.</summary>
    [CreateAssetMenu(menuName = "WTF/Color Palette", fileName = "ColorPalette")]
    public sealed class ColorPalette : ScriptableObject
    {
        [SerializeField] private Color[] _colors =
        {
            new Color32(0xE4, 0x2C, 0x2C, 0xFF), // 0 đỏ
            new Color32(0x1C, 0x82, 0xE8, 0xFF), // 1 xanh dương
            new Color32(0xFB, 0xC6, 0x14, 0xFF), // 2 vàng
            new Color32(0x68, 0xB8, 0x1C, 0xFF), // 3 xanh lá
            new Color32(0x8A, 0x4C, 0xC8, 0xFF), // 4 tím
            new Color32(0xEE, 0x76, 0x1A, 0xFF), // 5 cam
            new Color32(0xE8, 0x5C, 0x98, 0xFF), // 6 hồng
            new Color32(0x18, 0xAE, 0xBC, 0xFF), // 7 lục lam
            new Color32(0x8C, 0x58, 0x34, 0xFF), // 8 nâu
        };

        [SerializeField] private Material _surfaceMaterial;
        [SerializeField] private Color[] _rimColors;
        [SerializeField] private Color[] _shadowTints;
        [SerializeField, Range(0f, 1f)] private float _rimStrength;

        public Material SurfaceMaterial => _surfaceMaterial;
        public float RimStrength => _rimStrength;

        public bool TryGetSurfaceColors(int colorId, out Color rim, out Color shadow)
        {
            rim = shadow = default;
            if (_rimColors == null || _shadowTints == null ||
                colorId < 0 || colorId >= _rimColors.Length || colorId >= _shadowTints.Length)
                return false;

            rim = _rimColors[colorId];
            shadow = _shadowTints[colorId];
            return true;
        }

        public Color Get(int colorId) =>
            _colors.Length == 0 ? Color.magenta : _colors[Mathf.Clamp(colorId, 0, _colors.Length - 1)];
    }
}
