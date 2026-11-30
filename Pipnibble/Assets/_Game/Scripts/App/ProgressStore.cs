using UnityEngine;

namespace WTF.App
{
    /// <summary>Lưu tiến trình (level đang chơi) bằng PlayerPrefs.</summary>
    public sealed class ProgressStore
    {
        private const string LevelKey = "wtf.level";
        private const string CoinsKey = "wtf.coins";
        private const string SpecialKey = "wtf.special";
        private const string SpecialDoneKey = "wtf.specialDone.";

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

        /// <summary>Màn đặc biệt đang chờ chơi (chỉ số trong danh sách màn đặc biệt), -1 = không có.</summary>
        public int PendingSpecial
        {
            get => PlayerPrefs.GetInt(SpecialKey, -1);
            set { PlayerPrefs.SetInt(SpecialKey, value); PlayerPrefs.Save(); }
        }

        public bool SpecialDone(int index) => PlayerPrefs.GetInt(SpecialDoneKey + index, 0) == 1;

        public void MarkSpecialDone(int index)
        {
            PlayerPrefs.SetInt(SpecialDoneKey + index, 1);
            PlayerPrefs.Save();
        }

        public int CurrentLevelIndex
        {
            get => PlayerPrefs.GetInt(LevelKey, 0);
            set { PlayerPrefs.SetInt(LevelKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }
    }
}
