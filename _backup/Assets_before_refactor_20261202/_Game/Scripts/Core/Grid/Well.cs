using System.Collections.Generic;

namespace WTF.Core.Grid
{
    /// <summary>
    /// Giếng: chiếm ô của nó, nhả vật theo hàng đợi ra <see cref="SpawnCell"/> (ô phía trước) mỗi khi ô đó trống.
    /// </summary>
    public sealed class Well
    {
        private readonly Queue<ObjectSpec> _queue;

        public int Id { get; }
        public GridPos Position { get; }
        public GridPos SpawnDirection { get; }
        public GridPos SpawnCell => Position + SpawnDirection;
        public int Remaining => _queue.Count;
        public IEnumerable<ObjectSpec> Queue => _queue;

        public Well(int id, GridPos position, GridPos spawnDirection, IEnumerable<ObjectSpec> queue)
        {
            Id = id;
            Position = position;
            SpawnDirection = spawnDirection;
            _queue = new Queue<ObjectSpec>(queue);
        }

        internal ObjectSpec Dequeue() => _queue.Dequeue();

        internal Well Clone() => new Well(Id, Position, SpawnDirection, _queue);
    }
}
