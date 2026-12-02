using System.Collections.Generic;
using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Features
{
    /// <summary>Thang máy trống hết mọi ô thì đưa cả lượt vật đang chờ lên cùng lúc.</summary>
    public sealed class ElevatorFeature : IBoardFeature
    {
        public bool Resolve(BoardContext ctx)
        {
            var changed = false;
            foreach (var lift in ctx.Board.Elevators)
            {
                if (lift.Done || !IsClear(ctx.Board, lift)) continue;
                var items = new List<ObjectSpawned>(lift.Wave.Count);
                foreach (var (spec, cell) in lift.Wave)
                {
                    var obj = new BoardObject(ctx.NextObjectId(), spec, cell);
                    ctx.Board.Place(obj);
                    items.Add(new ObjectSpawned(obj.Id, -1, cell, spec));
                }
                lift.Finish();
                ctx.Events.Add(new ElevatorRose(lift.Id, items));
                changed = true;
            }
            return changed;
        }

        private static bool IsClear(Board board, Elevator lift)
        {
            foreach (var cell in lift.Cells)
                if (!board.IsFree(cell)) return false;
            return true;
        }
    }
}
