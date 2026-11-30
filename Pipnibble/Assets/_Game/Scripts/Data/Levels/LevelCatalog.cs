using System.Collections.Generic;
using UnityEngine;

namespace WTF.Data.Levels
{
    /// <summary>Danh sách level theo thứ tự chơi. Kéo-thả để đổi thứ tự trong Inspector.</summary>
    [CreateAssetMenu(menuName = "WTF/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        /// <summary>Màn đặc biệt chen sau một level thường (không đổi số thứ tự các level).</summary>
        [System.Serializable]
        public struct Special
        {
            [Tooltip("Thắng level số này thì tới màn đặc biệt")]
            [Min(1)] public int afterLevel;
            public LevelAsset level;
        }

        [SerializeField] private List<LevelAsset> _levels = new List<LevelAsset>();
        [SerializeField] private List<Special> _specials = new List<Special>();

        public IReadOnlyList<Special> Specials => _specials;

        /// <summary>Chỉ số màn đặc biệt đứng sau level số <paramref name="levelNumber"/> (1 = level đầu); -1 = không có.</summary>
        public int SpecialAfter(int levelNumber)
        {
            if (_levels.Count == 0 || levelNumber < 1) return -1;
            var wrapped = (levelNumber - 1) % _levels.Count + 1; // chơi vòng lại thì màn đặc biệt cũng lặp theo
            for (var i = 0; i < _specials.Count; i++)
                if (_specials[i].afterLevel == wrapped && _specials[i].level != null) return i;
            return -1;
        }

        public LevelAsset GetSpecial(int index) =>
            index >= 0 && index < _specials.Count ? _specials[index].level : null;

        public IReadOnlyList<LevelAsset> Levels => _levels;
        public int Count => _levels.Count;

        /// <summary>Level theo chỉ số 0-based; hết danh sách thì quay vòng (giống game gốc chơi tiếp vô hạn).</summary>
        public LevelAsset Get(int index) => _levels.Count == 0 ? null : _levels[((index % _levels.Count) + _levels.Count) % _levels.Count];

        public void SetLevels(IEnumerable<LevelAsset> levels)
        {
            _levels.Clear();
            _levels.AddRange(levels);
        }
    }
}
