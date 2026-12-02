using UnityEngine;
using WTF.Core.Level;

namespace WTF.Data.Levels
{
    /// <summary>
    /// Một level trong project. Tạo bằng menu <c>WTF/Levels/Import All</c> từ JSON gốc, sau đó chỉnh tay được trong Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "WTF/Level", fileName = "Level_000")]
    public sealed class LevelAsset : ScriptableObject
    {
        [SerializeField] private LevelJson _data = new LevelJson();

        public LevelJson Data => _data;
        public string LevelName => _data.levelName;

        public LevelModel ToModel() => LevelMapper.ToModel(_data);

        /// <summary>Chỉ Editor importer gọi.</summary>
        public void SetData(LevelJson data) => _data = data;
    }
}
