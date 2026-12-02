using System;
using System.Globalization;
using UnityEngine;
using WTF.Core.Meta;
using WTF.Data.Config;

namespace WTF.App
{
    /// <summary>Hệ tim lưu bằng PlayerPrefs, giờ lấy theo đồng hồ máy. Số tim tối đa / phút hồi chỉnh ở GameConfig.</summary>
    public sealed class LivesStore
    {
        private const string CountKey = "wtf.lives";
        private const string NextKey = "wtf.lives.next";
        private const string UnlimitedKey = "wtf.lives.unlimited";

        private readonly Lives _lives;

        public LivesStore(GameConfig config)
        {
            var max = config != null ? config.MaxLives : 5;
            var minutes = config != null ? config.LifeRegenMinutes : 30;
            var data = new LivesData
            {
                Count = PlayerPrefs.GetInt(CountKey, max),
                NextAt = Read(NextKey),
                UnlimitedUntil = Read(UnlimitedKey),
            };
            _lives = new Lives(max, minutes * 60L, data);
            _lives.Refresh(Now);
            Save();
        }

        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public int Count { get { _lives.Refresh(Now); return _lives.Count; } }
        public bool IsFull { get { _lives.Refresh(Now); return _lives.IsFull; } }
        public bool Unlimited => _lives.IsUnlimited(Now);
        public bool CanPlay => _lives.CanPlay(Now);

        /// <summary>Mất một tim; false = không mất (vô hạn / đã hết).</summary>
        public bool TryLose()
        {
            var lost = _lives.TryLose(Now);
            Save();
            return lost;
        }

        public void Refill()
        {
            _lives.Refill();
            Save();
        }

        public void AddUnlimitedHours(int hours)
        {
            _lives.AddUnlimited(Now, hours * 3600L);
            Save();
        }

        /// <summary>Dòng trạng thái cạnh tim: "Full", đếm ngược tới tim kế, hoặc thời gian vô hạn còn lại.</summary>
        public string StateText(string full = "Full")
        {
            _lives.Refresh(Now);
            if (_lives.IsUnlimited(Now)) return Clock(_lives.UnlimitedLeft(Now));
            return _lives.IsFull ? full : Clock(_lives.SecondsToNext(Now));
        }

        private static string Clock(long seconds)
        {
            var t = TimeSpan.FromSeconds(seconds);
            return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h{t.Minutes:00}" : $"{t.Minutes:00}:{t.Seconds:00}";
        }

        private void Save()
        {
            var d = _lives.Data;
            PlayerPrefs.SetInt(CountKey, d.Count);
            PlayerPrefs.SetString(NextKey, d.NextAt.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(UnlimitedKey, d.UnlimitedUntil.ToString(CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        private static long Read(string key) =>
            long.TryParse(PlayerPrefs.GetString(key, "0"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }
}
