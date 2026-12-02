using UnityEngine;

namespace WTF.Data.Config
{
    /// <summary>
    /// Bộ icon cảm xúc theo màu ếch (cắt từ Art/IconMeme). Mỗi màu 6 hình theo thứ tự:
    /// 0 đắc ý · 1 hốt hoảng · 2 giận · 3 khóc · 4 nháy mắt · 5 thèm ăn.
    /// </summary>
    [CreateAssetMenu(menuName = "WTF/Emote Set", fileName = "EmoteSet")]
    public sealed class EmoteSet : ScriptableObject
    {
        public const int Moods = 6;

        [System.Serializable]
        public struct ColorFaces
        {
            [Tooltip("Id màu trong ColorPalette")]
            public int colorId;
            public Sprite[] faces;
        }

        [SerializeField] private ColorFaces[] _colors = System.Array.Empty<ColorFaces>();

        /// <summary>Hình của màu + cảm xúc; màu chưa có bộ hình → null (không hiện bong bóng).</summary>
        public Sprite Get(int colorId, int mood)
        {
            foreach (var c in _colors)
                if (c.colorId == colorId)
                    return c.faces != null && mood >= 0 && mood < c.faces.Length ? c.faces[mood] : null;
            return null;
        }

        public void Set(ColorFaces[] colors) => _colors = colors;
    }
}
