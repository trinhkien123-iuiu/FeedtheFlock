namespace WTF.App
{
    /// <summary>
    /// Đếm combo "ếch ăn no nhảy đi liên tiếp": con sau nhảy đi trong vòng <see cref="Window"/> giây kể từ con trước
    /// thì combo tăng, quá lâu thì về 1. Thời gian truyền vào từ ngoài (không phụ thuộc Unity, dễ kiểm tra).
    /// </summary>
    public sealed class ComboCounter
    {
        private float _last = float.NegativeInfinity;

        public float Window { get; set; }
        public int Combo { get; private set; }

        public ComboCounter(float window) => Window = window;

        /// <summary>Ghi nhận một con ếch nhảy đi lúc <paramref name="time"/>; trả về combo hiện tại (≥ 1).</summary>
        public int Register(float time)
        {
            Combo = time - _last <= Window ? Combo + 1 : 1;
            _last = time;
            return Combo;
        }

        public void Reset()
        {
            Combo = 0;
            _last = float.NegativeInfinity;
        }
    }
}
