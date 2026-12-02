using UnityEngine;

namespace WTF.App
{
    /// <summary>Lưu tiến trình (level đang chơi) bằng PlayerPrefs.</summary>
    public sealed class ProgressStore
    {
        private const string LevelKey = "wtf.level";
        private const string CoinsKey = "wtf.coins";
        private const string SpecialKey = "wtf.special";
        private const string SpecialDoneKey = "wtf.specialDone3."; // đổi khoá khi xếp lại màn đặc biệt (cứ 3 level một màn)
        private const string MatchKey = "wtf.match";
        private const string ShownCoinsKey = "wtf.coins.shown";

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

        /// <summary>Số xu Home đã hiện lần trước (thấp hơn <see cref="Coins"/> thì diễn xu bay vào).</summary>
        public int ShownCoins
        {
            get => PlayerPrefs.GetInt(ShownCoinsKey, Coins);
            set { PlayerPrefs.SetInt(ShownCoinsKey, value); PlayerPrefs.Save(); }
        }

        /// <summary>Đang dở một màn (đã chạm ít nhất một lần, chưa thắng / thua). Thoát lúc này thì mất tim.</summary>
        public bool MatchOpen
        {
            get => PlayerPrefs.GetInt(MatchKey, 0) == 1;
            set { PlayerPrefs.SetInt(MatchKey, value ? 1 : 0); PlayerPrefs.Save(); }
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
