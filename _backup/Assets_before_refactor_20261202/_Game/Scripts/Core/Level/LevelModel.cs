using System;
using System.Collections.Generic;
using WTF.Core.Grid;

namespace WTF.Core.Level
{
    /// <summary>Vật đặt sẵn trên bàn khi bắt đầu level.</summary>
    public readonly struct ObjectPlacement
    {
        public readonly ObjectSpec Spec;
        public readonly GridPos Position;

        public ObjectPlacement(ObjectSpec spec, GridPos position)
        {
            Spec = spec;
            Position = position;
        }
    }

    /// <summary>Mô tả giếng trong dữ liệu level.</summary>
    public sealed class WellDefinition
    {
        public GridPos Position { get; }
        public GridPos SpawnDirection { get; }
        public IReadOnlyList<ObjectSpec> Queue { get; }

        public WellDefinition(GridPos position, GridPos spawnDirection, IReadOnlyList<ObjectSpec> queue)
        {
            Position = position;
            SpawnDirection = spawnDirection;
            Queue = queue ?? Array.Empty<ObjectSpec>();
        }
    }

    /// <summary>Mô tả thang máy trong dữ liệu level: sàn vuông và lượt vật chờ bên dưới (vị trí = ô trên bàn).</summary>
    public sealed class ElevatorDefinition
    {
        public GridPos Origin { get; }
        public int Size { get; }
        public IReadOnlyList<ObjectPlacement> Wave { get; }

        public ElevatorDefinition(GridPos origin, int size, IReadOnlyList<ObjectPlacement> wave)
        {
            if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            Origin = origin;
            Size = size;
            Wave = wave ?? Array.Empty<ObjectPlacement>();
        }
    }

    /// <summary>
    /// Dữ liệu level thuần (không phụ thuộc Unity). Tầng Data chuyển JSON/ScriptableObject sang đây.
    /// Bất biến: một khi tạo xong thì không đổi, nhiều ván chơi có thể dùng chung.
    /// </summary>
    public sealed class LevelModel
    {
        public string Name { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<GridPos> Blocked { get; }
        public IReadOnlyList<ObjectPlacement> Objects { get; }
        public IReadOnlyList<WellDefinition> Wells { get; }

        public IReadOnlyList<ElevatorDefinition> Elevators { get; }

        /// <summary>Màn đặc biệt: màu của các con ếch lần lượt RƠI xuống đĩa chờ (rỗng = màn thường).</summary>
        public IReadOnlyList<int> DropQueue { get; }

        public LevelModel(string name, int width, int height,
            IReadOnlyList<GridPos> blocked,
            IReadOnlyList<ObjectPlacement> objects,
            IReadOnlyList<WellDefinition> wells = null,
            IReadOnlyList<ElevatorDefinition> elevators = null,
            IReadOnlyList<int> dropQueue = null)
        {
            DropQueue = dropQueue ?? Array.Empty<int>();
            Elevators = elevators ?? Array.Empty<ElevatorDefinition>();
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Name = name ?? string.Empty;
            Width = width;
            Height = height;
            Blocked = blocked ?? Array.Empty<GridPos>();
            Objects = objects ?? Array.Empty<ObjectPlacement>();
            Wells = wells ?? Array.Empty<WellDefinition>();
        }

        /// <summary>Tổng số ếch của level (trên bàn + chờ trong giếng, thang máy, hàng chờ rơi).</summary>
        public int CountFrogs()
        {
            var n = DropQueue.Count;
            foreach (var o in Objects) if (o.Spec.Kind == ObjectKind.Frog) n++;
            foreach (var w in Wells)
                foreach (var s in w.Queue) if (s.Kind == ObjectKind.Frog) n++;
            foreach (var e in Elevators)
                foreach (var o in e.Wave) if (o.Spec.Kind == ObjectKind.Frog) n++;
            return n;
        }
    }
}
