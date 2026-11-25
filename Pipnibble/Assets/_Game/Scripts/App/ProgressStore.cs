using UnityEngine;

namespace WTF.App
{
    /// <summary>Lưu tiến trình (level đang chơi) bằng PlayerPrefs.</summary>
    public sealed class ProgressStore
    {
        private const string LevelKey = "wtf.level";

        public int CurrentLevelIndex
        {
            get => PlayerPrefs.GetInt(LevelKey, 0);
            set { PlayerPrefs.SetInt(LevelKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
    }
}
