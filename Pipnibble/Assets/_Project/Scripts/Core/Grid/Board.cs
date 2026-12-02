using System;
using System.Collections.Generic;

namespace WTF.Core.Grid
{
    /// <summary>Lưới ô: tường, giếng, vật. Chỉ giữ trạng thái chiếm chỗ, không chứa luật chơi.</summary>
    public sealed class Board
    {
        private readonly bool[] _blocked;
        private readonly BoardObject[] _occupant;
        private readonly Well[] _wellAt;
        private readonly List<Well> _wells;
        private readonly SortedDictionary<int, BoardObject> _objects;

        public int Width { get; }
        public int Height { get; }
        /// <summary>Hàng cửa ra: vật tới được hàng này là đi lên ống vào nồi.</summary>
        public int ExitRow => Height - 1;
        public IReadOnlyList<Well> Wells => _wells;
        public IReadOnlyList<Elevator> Elevators => _elevators;
        private readonly List<Elevator> _elevators = new List<Elevator>();
        /// <summary>Duyệt theo Id tăng dần để kết quả luôn tất định.</summary>
        public IEnumerable<BoardObject> Objects => _objects.Values;
        public int ObjectCount => _objects.Count;

        public Board(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width;
            Height = height;
            _blocked = new bool[width * height];
            _occupant = new BoardObject[width * height];
            _wellAt = new Well[width * height];
            _wells = new List<Well>();
            _objects = new SortedDictionary<int, BoardObject>();
        }

        private Board(Board src)
        {
            Width = src.Width;
            Height = src.Height;
            _blocked = (bool[])src._blocked.Clone();
            _occupant = new BoardObject[_blocked.Length];
            _wellAt = new Well[_blocked.Length];
            _wells = new List<Well>(src._wells.Count);
            _objects = new SortedDictionary<int, BoardObject>();
            foreach (var w in src._wells) AddWell(w.Clone());
            foreach (var e in src._elevators) _elevators.Add(e.Clone());
            foreach (var o in src._objects.Values) Place(o.Clone());
        }

        public Board Clone() => new Board(this);

        private int Index(GridPos p) => p.Y * Width + p.X;

        public bool IsInside(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;
        public bool IsBlocked(GridPos p) => !IsInside(p) || _blocked[Index(p)];
        public bool HasWell(GridPos p) => IsInside(p) && _wellAt[Index(p)] != null;
        public BoardObject GetAt(GridPos p) => IsInside(p) ? _occupant[Index(p)] : null;
        public bool TryGet(int id, out BoardObject obj) => _objects.TryGetValue(id, out obj);

        /// <summary>Ô đi qua được: trong lưới, không tường, không giếng, không có vật.</summary>
        public bool IsFree(GridPos p) =>
            IsInside(p) && !_blocked[Index(p)] && _wellAt[Index(p)] == null && _occupant[Index(p)] == null;

        public void SetBlocked(GridPos p, bool blocked = true)
        {
            if (!IsInside(p)) throw new ArgumentOutOfRangeException(nameof(p), p.ToString());
            _blocked[Index(p)] = blocked;
        }

        public void AddWell(Well well)
        {
            if (!IsInside(well.Position)) throw new ArgumentOutOfRangeException(nameof(well), well.Position.ToString());
            _wells.Add(well);
            _wellAt[Index(well.Position)] = well;
        }

        public void AddElevator(Elevator lift)
        {
            foreach (var cell in lift.Cells)
                if (!IsInside(cell)) throw new ArgumentOutOfRangeException(nameof(lift), cell.ToString());
            _elevators.Add(lift);
        }

        public void Place(BoardObject obj)
        {
            if (!IsFree(obj.Position)) throw new InvalidOperationException($"Ô {obj.Position} không trống để đặt {obj}");
            _occupant[Index(obj.Position)] = obj;
            _objects.Add(obj.Id, obj);
        }

        public void Remove(BoardObject obj)
        {
            if (!_objects.Remove(obj.Id)) throw new InvalidOperationException($"{obj} không nằm trên bàn");
            _occupant[Index(obj.Position)] = null;
        }
    }
}
