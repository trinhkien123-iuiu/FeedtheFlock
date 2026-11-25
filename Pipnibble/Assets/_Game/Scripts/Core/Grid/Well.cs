using System.Collections.Generic;

namespace WTF.Core.Grid
{
    /// <summary>
    /// Nguồn nhả vật theo hàng đợi, nhả vào <see cref="SpawnCell"/> mỗi khi ô đó trống.
    /// Giếng (Well): chiếm ô của nó, nhả ra ô phía trước. Cột thang máy (Elevator): không chiếm ô, nhả ngay tại ô của nó.
    /// </summary>
    public sealed class Well
    {
        private readonly Queue<ObjectSpec> _queue;

        public int Id { get; }
        public GridPos Position { get; }
        public GridPos SpawnDirection { get; }
        public GridPos SpawnCell => Position + SpawnDirection;
        /// <summary>true = ô của giếng là vật cản (giếng); false = cột thang máy, vật đứng ngay trên ô.</summary>
        public bool BlocksCell { get; }
        public int Remaining => _queue.Count;
        public IEnumerable<ObjectSpec> Queue => _queue;

        public Well(int id, GridPos position, GridPos spawnDirection, IEnumerable<ObjectSpec> queue, bool blocksCell = true)
        {
            BlocksCell = blocksCell;
            Id = id;
            Position = position;
            SpawnDirection = spawnDirection;
            _queue = new Queue<ObjectSpec>(queue);
        }

        internal ObjectSpec Dequeue() => _queue.Dequeue();

        internal Well Clone() => new Well(Id, Position, SpawnDirection, _queue, BlocksCell);
    }
}
