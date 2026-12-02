using WTF.Core.Session;

namespace WTF.Core.Features
{
    /// <summary>
    /// Hòm (Surprise Chest): vật trong hòm lộ màu khi nó có đường ra cửa.
    /// ⚠ Luật suy từ video (level 4): hàng trên mở ra thì hòm ngay dưới bật nắp. Cần đối chiếu thêm.
    /// </summary>
    public sealed class CrateRevealFeature : IBoardFeature
    {
        public bool Resolve(BoardContext ctx)
        {
            var changed = false;
            foreach (var obj in ctx.Board.Objects)
            {
                if (!obj.Hidden || !ctx.PathFinder.TryFindExitPath(ctx.Board, obj.Position, null)) continue;
                obj.Hidden = false;
                ctx.Events.Add(new ObjectRevealed(obj.Id));
                changed = true;
            }
            return changed;
        }
    }
}
