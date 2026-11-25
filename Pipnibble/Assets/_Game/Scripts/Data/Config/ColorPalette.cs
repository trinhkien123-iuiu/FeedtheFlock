using UnityEngine;

namespace WTF.Data.Config
{
    /// <summary>Màu theo <c>colorId</c> của level (0 đỏ, 1 xanh dương, 3 xanh lá… đo từ video). Chỉnh trong Inspector.</summary>
    [CreateAssetMenu(menuName = "WTF/Color Palette", fileName = "ColorPalette")]
    public sealed class ColorPalette : ScriptableObject
    {
        [SerializeField] private Color[] _colors =
        {
            new Color(0.93f, 0.22f, 0.18f), // 0 đỏ
            new Color(0.18f, 0.56f, 0.96f), // 1 xanh dương
            new Color(1.00f, 0.80f, 0.12f), // 2 vàng
            new Color(0.42f, 0.80f, 0.18f), // 3 xanh lá
            new Color(0.62f, 0.36f, 0.88f), // 4 tím
            new Color(1.00f, 0.52f, 0.12f), // 5 cam
            new Color(1.00f, 0.45f, 0.72f), // 6 hồng
            new Color(0.20f, 0.85f, 0.85f), // 7 lục lam
            new Color(0.55f, 0.36f, 0.22f), // 8 nâu
        };

        public Color Get(int colorId) =>
            _colors.Length == 0 ? Color.magenta : _colors[Mathf.Clamp(colorId, 0, _colors.Length - 1)];
    }
}
