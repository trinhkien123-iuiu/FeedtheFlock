using System.Collections.Generic;

namespace WTF.Core.Grid
{
    /// <summary>
    /// Thang máy: sàn vuông <see cref="Size"/> × <see cref="Size"/> ô có hai cánh cửa, vật đứng ngay trên sàn.
    /// Dọn trống HẾT các ô thì cửa mở và đưa cả lượt vật đang chờ bên dưới lên cùng lúc (một lượt), xong thang hết việc.
    /// </summary>
    public sealed class Elevator
    {
        private readonly List<(ObjectSpec Spec, GridPos Position)> _wave;

        public int Id { get; }
        /// <summary>Ô góc dưới-trái của sàn.</summary>
        public GridPos Origin { get; }
        public int Size { get; }
        /// <summary>Đã đưa lượt chờ lên.</summary>
        public bool Done { get; private set; }
        /// <summary>Vật đang chờ dưới sàn (vị trí = ô sẽ đứng).</summary>
        public IReadOnlyList<(ObjectSpec Spec, GridPos Position)> Wave => _wave;

        public Elevator(int id, GridPos origin, int size, IEnumerable<(ObjectSpec, GridPos)> wave)
        {
            Id = id;
            Origin = origin;
            Size = size;
            _wave = new List<(ObjectSpec, GridPos)>(wave);
            Done = _wave.Count == 0;
        }

        public IEnumerable<GridPos> Cells
        {
            get
            {
                for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                    yield return Origin + new GridPos(x, y);
            }
        }

        internal void Finish() => Done = true;

        internal Elevator Clone()
        {
            var c = new Elevator(Id, Origin, Size, _wave);
            c.Done = Done;
            return c;
        }
    }
}
