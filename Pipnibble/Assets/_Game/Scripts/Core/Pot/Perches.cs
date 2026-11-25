using System;
using System.Collections.Generic;

namespace WTF.Core.Pot
{
    /// <summary>Chim đã lên nồi, đang chờ / đang ăn. Giữ chỗ đậu tới khi no.</summary>
    public sealed class SeatedBird
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Appetite { get; }
        public int Perch { get; }
        public int Eaten { get; internal set; }
        /// <summary>Thứ tự lên nồi: chim lên trước được ăn trước.</summary>
        internal long Order { get; }

        public int Hunger => Appetite - Eaten;
        public bool IsFull => Eaten >= Appetite;

        internal SeatedBird(int objectId, int color, int appetite, int perch, long order, int eaten = 0)
        {
            ObjectId = objectId;
            Color = color;
            Appetite = appetite;
            Perch = perch;
            Order = order;
            Eaten = eaten;
        }

        internal SeatedBird Clone() => new SeatedBird(ObjectId, Color, Appetite, Perch, Order, Eaten);
    }

    /// <summary>Các cọc đậu trên mép nồi. Hết cọc thì không đưa thêm chim lên được.</summary>
    public sealed class Perches
    {
        private readonly SeatedBird[] _slots;
        private long _order;

        public int Count => _slots.Length;
        public int FreeCount
        {
            get
            {
                var n = 0;
                foreach (var s in _slots) if (s == null) n++;
                return n;
            }
        }

        public Perches(int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            _slots = new SeatedBird[count];
        }

        public SeatedBird this[int perch] => _slots[perch];

        /// <summary>Chim đang ngồi, theo thứ tự lên nồi.</summary>
        public List<SeatedBird> Occupied()
        {
            var list = new List<SeatedBird>(_slots.Length);
            foreach (var s in _slots) if (s != null) list.Add(s);
            list.Sort((a, b) => a.Order.CompareTo(b.Order));
            return list;
        }

        public bool TrySeat(int objectId, int color, int appetite, out SeatedBird seated)
        {
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) continue;
                seated = new SeatedBird(objectId, color, appetite, i, _order++);
                _slots[i] = seated;
                return true;
            }
            seated = null;
            return false;
        }

        public void Release(int perch)
        {
            if (_slots[perch] == null) throw new InvalidOperationException($"Cọc {perch} đang trống");
            _slots[perch] = null;
        }

        public Perches Clone()
        {
            var c = new Perches(_slots.Length) { _order = _order };
            for (var i = 0; i < _slots.Length; i++) c._slots[i] = _slots[i]?.Clone();
            return c;
        }
    }
}
