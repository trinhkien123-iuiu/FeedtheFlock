using System;
using System.Collections.Generic;

namespace WTF.Core.Pot
{
    /// <summary>Nồi hạt: giữ số đơn vị hạt theo màu, giới hạn bởi sức chứa (HUD hiện theo khối: n/6).</summary>
    public sealed class SeedPot
    {
        private readonly SortedDictionary<int, int> _units = new SortedDictionary<int, int>();

        public int Capacity { get; }
        public int Total { get; private set; }
        public int Free => Capacity - Total;
        public IEnumerable<KeyValuePair<int, int>> Contents => _units;

        public SeedPot(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
        }

        public bool CanAccept(int units) => units <= Free;

        public int UnitsOf(int color) => _units.TryGetValue(color, out var n) ? n : 0;

        public void Add(int color, int units)
        {
            if (units <= 0) throw new ArgumentOutOfRangeException(nameof(units));
            if (!CanAccept(units)) throw new InvalidOperationException($"Nồi không đủ chỗ: còn {Free}, cần {units}");
            _units[color] = UnitsOf(color) + units;
            Total += units;
        }

        /// <summary>Lấy tối đa <paramref name="max"/> đơn vị hạt màu <paramref name="color"/>. Trả về số thực lấy được.</summary>
        public int Take(int color, int max)
        {
            var have = UnitsOf(color);
            var take = Math.Min(have, max);
            if (take <= 0) return 0;
            if (have == take) _units.Remove(color);
            else _units[color] = have - take;
            Total -= take;
            return take;
        }

        /// <summary>Đổ sạch nồi (hồi sinh sau khi thua).</summary>
        public void Clear()
        {
            _units.Clear();
            Total = 0;
        }

        public SeedPot Clone()
        {
            var c = new SeedPot(Capacity);
            foreach (var kv in _units) c._units[kv.Key] = kv.Value;
            c.Total = Total;
            return c;
        }
    }
}
