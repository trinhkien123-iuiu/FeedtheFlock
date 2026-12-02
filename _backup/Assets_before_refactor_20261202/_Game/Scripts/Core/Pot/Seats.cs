using System;
using System.Collections.Generic;

namespace WTF.Core.Pot
{
    /// <summary>Ếch đã lên nồi, đang chờ / đang ăn. Giữ chỗ ngồi tới khi no.</summary>
    public sealed class SeatedFrog
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Appetite { get; }
        public int Seat { get; }
        public int Eaten { get; internal set; }
        /// <summary>Thứ tự lên nồi: ếch lên trước được ăn trước.</summary>
        internal long Order { get; }

        public int Hunger => Appetite - Eaten;
        public bool IsFull => Eaten >= Appetite;

        internal SeatedFrog(int objectId, int color, int appetite, int seat, long order, int eaten = 0)
        {
            ObjectId = objectId;
            Color = color;
            Appetite = appetite;
            Seat = seat;
            Order = order;
            Eaten = eaten;
        }

        internal SeatedFrog Clone() => new SeatedFrog(ObjectId, Color, Appetite, Seat, Order, Eaten);
    }

    /// <summary>Các cọc ngồi trên mép nồi. Hết cọc thì không đưa thêm ếch lên được.</summary>
    public sealed class Seats
    {
        private readonly SeatedFrog[] _slots;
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

        public Seats(int count)
        {
            if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
            _slots = new SeatedFrog[count];
        }

        public SeatedFrog this[int seat] => _slots[seat];

        /// <summary>Ếch đang ngồi, theo thứ tự lên nồi.</summary>
        public List<SeatedFrog> Occupied()
        {
            var list = new List<SeatedFrog>(_slots.Length);
            foreach (var s in _slots) if (s != null) list.Add(s);
            list.Sort((a, b) => a.Order.CompareTo(b.Order));
            return list;
        }

        public bool TrySeat(int objectId, int color, int appetite, out SeatedFrog seated)
        {
            for (var i = 0; i < _slots.Length; i++)
            {
                if (_slots[i] != null) continue;
                seated = new SeatedFrog(objectId, color, appetite, i, _order++);
                _slots[i] = seated;
                return true;
            }
            seated = null;
            return false;
        }

        public void Release(int seat)
        {
            if (_slots[seat] == null) throw new InvalidOperationException($"Cọc {seat} đang trống");
            _slots[seat] = null;
        }

        public Seats Clone()
        {
            var c = new Seats(_slots.Length) { _order = _order };
            for (var i = 0; i < _slots.Length; i++) c._slots[i] = _slots[i]?.Clone();
            return c;
        }
    }
}
