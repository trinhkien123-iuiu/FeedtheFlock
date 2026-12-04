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

        /// <summary>
        /// Số hiện cho người chơi của level thường số <paramref name="levelNumber"/> (1 = level đầu): màn đặc biệt
        /// cũng chiếm một số, nên các level đứng sau nó dịch lên.
        /// </summary>
        public int DisplayNumber(int levelNumber)
        {
            if (_levels.Count == 0 || levelNumber < 1) return levelNumber;
            var loop = (levelNumber - 1) / _levels.Count;
            var wrapped = (levelNumber - 1) % _levels.Count + 1;
            int perLoop = 0, before = 0;
            foreach (var s in _specials)
            {
                if (s.level == null) continue;
                perLoop++;
                if (s.afterLevel < wrapped) before++;
            }
            return levelNumber + loop * perLoop + before;
        }

        /// <summary>Số hiện của màn đặc biệt <paramref name="index"/>, khi level thường kế tiếp là <paramref name="nextLevelNumber"/>.</summary>
        public int SpecialDisplayNumber(int index, int nextLevelNumber)
        {
            if (index < 0 || index >= _specials.Count || _levels.Count == 0) return nextLevelNumber;
            var loop = Mathf.Max(0, nextLevelNumber - 2) / _levels.Count;
            return DisplayNumber(loop * _levels.Count + _specials[index].afterLevel) + 1;
        }

        /// <summary>Tổng số màn (thường + đặc biệt) trong một vòng danh sách — số Lv hiển thị lớn nhất của vòng đầu.</summary>
        public int DisplayCount
        {
            get
            {
                var n = _levels.Count;
                foreach (var s in _specials) if (s.level != null) n++;
                return n;
            }
        }

        /// <summary>
        /// Số Lv người chơi thấy → màn tương ứng (vòng đầu): level thường (<paramref name="levelIndex"/>, special = -1)
        /// hoặc màn đặc biệt (<paramref name="special"/>, levelIndex = chỉ số level thường kế tiếp).
        /// </summary>
        public bool ResolveDisplay(int display, out int levelIndex, out int special)
        {
            for (var i = 0; i < _specials.Count; i++)
            {
                if (_specials[i].level == null || SpecialDisplayNumber(i, _specials[i].afterLevel + 1) != display) continue;
                levelIndex = _specials[i].afterLevel;
                special = i;
                return true;
            }
            for (var n = 1; n <= _levels.Count; n++)
            {
                if (DisplayNumber(n) != display) continue;
                levelIndex = n - 1;
                special = -1;
                return true;
            }
            levelIndex = 0;
            special = -1;
            return false;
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
