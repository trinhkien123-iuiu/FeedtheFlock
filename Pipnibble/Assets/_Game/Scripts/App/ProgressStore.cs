using UnityEngine;

namespace WTF.App
{
    /// <summary>Lưu tiến trình (level đang chơi) bằng PlayerPrefs.</summary>
    public sealed class ProgressStore
    {
        private const string LevelKey = "wtf.level";
        private const string CoinsKey = "wtf.coins";

        /// <summary>Xu tặng lần đầu mở game.</summary>
        public const int StartCoins = 100;

        public int Coins => PlayerPrefs.GetInt(CoinsKey, StartCoins);

        /// <summary>Cộng xu, trả về số xu mới.</summary>
        public int AddCoins(int amount)
        {
            var coins = Mathf.Max(0, Coins + amount);
            PlayerPrefs.SetInt(CoinsKey, coins);
            PlayerPrefs.Save();
            return coins;
        }

        public int CurrentLevelIndex
        {
            get => PlayerPrefs.GetInt(LevelKey, 0);
            set { PlayerPrefs.SetInt(LevelKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
    }
}
