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

    /// <summary>Mô tả giếng (hoặc một cột thang máy, <see cref="BlocksCell"/> = false) trong dữ liệu level.</summary>
    public sealed class WellDefinition
    {
        public GridPos Position { get; }
        public GridPos SpawnDirection { get; }
        public IReadOnlyList<ObjectSpec> Queue { get; }
        public bool BlocksCell { get; }

        public WellDefinition(GridPos position, GridPos spawnDirection, IReadOnlyList<ObjectSpec> queue, bool blocksCell = true)
        {
            BlocksCell = blocksCell;
            Position = position;
            SpawnDirection = spawnDirection;
            Queue = queue ?? Array.Empty<ObjectSpec>();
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

        public LevelModel(string name, int width, int height,
            IReadOnlyList<GridPos> blocked,
            IReadOnlyList<ObjectPlacement> objects,
            IReadOnlyList<WellDefinition> wells = null)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            Name = name ?? string.Empty;
            Width = width;
            Height = height;
            Blocked = blocked ?? Array.Empty<GridPos>();
            Objects = objects ?? Array.Empty<ObjectPlacement>();
            Wells = wells ?? Array.Empty<WellDefinition>();
        }

        /// <summary>Tổng số chim của level (trên bàn + trong hàng đợi giếng).</summary>
        public int CountBirds()
        {
            var n = 0;
            foreach (var o in Objects) if (o.Spec.Kind == ObjectKind.Bird) n++;
            foreach (var w in Wells)
                foreach (var s in w.Queue) if (s.Kind == ObjectKind.Bird) n++;
            return n;
        }
    }
}
