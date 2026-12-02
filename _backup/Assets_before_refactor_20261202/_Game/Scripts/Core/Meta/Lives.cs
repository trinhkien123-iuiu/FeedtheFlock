using System;

namespace WTF.Core.Meta
{
    /// <summary>Phần phải lưu của hệ tim. Thời điểm tính bằng giây Unix.</summary>
    public struct LivesData
    {
        public int Count;
        /// <summary>Lúc hồi thêm một tim (0 = đang đầy).</summary>
        public long NextAt;
        /// <summary>Tim vô hạn tới lúc này.</summary>
        public long UnlimitedUntil;
    }

    /// <summary>
    /// Luật tim (mạng): tối đa <see cref="Max"/> tim, mất một tim khi thua / bỏ màn đang chơi, tự hồi một tim sau mỗi
    /// <see cref="RegenSeconds"/> giây, có thể mua đầy hoặc được vô hạn một thời gian. Thuần C#, giờ truyền từ ngoài vào.
    /// </summary>
    public sealed class Lives
    {
        public int Max { get; }
        public long RegenSeconds { get; }
        public int Count { get; private set; }
        private long _nextAt;
        private long _unlimitedUntil;

        public Lives(int max, long regenSeconds, LivesData data)
        {
            Max = Math.Max(1, max);
            RegenSeconds = Math.Max(1L, regenSeconds);
            Count = Math.Max(0, Math.Min(Max, data.Count));
            _nextAt = data.NextAt;
            _unlimitedUntil = data.UnlimitedUntil;
        }

        /// <summary>Người chơi mới: đầy tim.</summary>
        public static LivesData Full(int max) => new LivesData { Count = max };

        public LivesData Data => new LivesData { Count = Count, NextAt = _nextAt, UnlimitedUntil = _unlimitedUntil };

        public bool IsFull => Count >= Max;

        /// <summary>Cộng các tim đã hồi tính tới <paramref name="now"/>.</summary>
        public void Refresh(long now)
        {
            if (IsFull) { _nextAt = 0; return; }
            // chưa hẹn giờ, hoặc đồng hồ máy bị chỉnh lùi: đếm lại từ bây giờ
            if (_nextAt <= 0 || _nextAt - now > RegenSeconds) _nextAt = now + RegenSeconds;
            while (!IsFull && now >= _nextAt)
            {
                Count++;
                _nextAt += RegenSeconds;
            }
            if (IsFull) _nextAt = 0;
        }

        public bool IsUnlimited(long now) => now < _unlimitedUntil;

        public bool CanPlay(long now)
        {
            Refresh(now);
            return IsUnlimited(now) || Count > 0;
        }

        /// <summary>Mất một tim. False = không mất gì (đang vô hạn hoặc đã hết sạch).</summary>
        public bool TryLose(long now)
        {
            Refresh(now);
            if (IsUnlimited(now) || Count <= 0) return false;
            if (IsFull) _nextAt = now + RegenSeconds;
            Count--;
            return true;
        }

        public void Refill()
        {
            Count = Max;
            _nextAt = 0;
        }

        /// <summary>Cộng thêm thời gian tim vô hạn (đang còn thì nối tiếp).</summary>
        public void AddUnlimited(long now, long seconds)
        {
            if (seconds <= 0) return;
            _unlimitedUntil = Math.Max(now, _unlimitedUntil) + seconds;
        }

        public long SecondsToNext(long now) => IsFull || _nextAt <= 0 ? 0 : Math.Max(0, _nextAt - now);

        public long UnlimitedLeft(long now) => Math.Max(0, _unlimitedUntil - now);
    }
}
