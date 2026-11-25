using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Features
{
    /// <summary>Giếng nhả vật kế tiếp trong hàng đợi ra ô phía trước khi ô đó trống.</summary>
    public sealed class WellSpawnFeature : IBoardFeature
    {
        public bool Resolve(BoardContext ctx)
        {
            var changed = false;
            foreach (var well in ctx.Board.Wells)
            {
                if (well.Remaining == 0 || !ctx.Board.IsFree(well.SpawnCell)) continue;
                var spec = well.Dequeue();
                var obj = new BoardObject(ctx.NextObjectId(), spec, well.SpawnCell);
                ctx.Board.Place(obj);
                ctx.Events.Add(new ObjectSpawned(obj.Id, well.Id, well.SpawnCell, spec));
                changed = true;
            }
            return changed;
        }
    }
}
