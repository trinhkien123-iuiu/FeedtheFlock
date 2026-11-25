using System.Collections.Generic;
using UnityEngine;

namespace WTF.Data.Levels
{
    /// <summary>Danh sách level theo thứ tự chơi. Kéo-thả để đổi thứ tự trong Inspector.</summary>
    [CreateAssetMenu(menuName = "WTF/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<LevelAsset> _levels = new List<LevelAsset>();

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
