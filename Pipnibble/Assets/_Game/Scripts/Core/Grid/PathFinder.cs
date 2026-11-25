using System.Collections.Generic;

namespace WTF.Core.Grid
{
    public interface IPathFinder
    {
        /// <summary>
        /// true nếu vật ở <paramref name="start"/> đi tới được hàng cửa ra.
        /// Đường đi (gồm cả ô xuất phát) ghi vào <paramref name="pathOut"/> nếu khác null.
        /// </summary>
        bool TryFindExitPath(Board board, GridPos start, List<GridPos> pathOut);
    }

    /// <summary>Tìm đường ngắn nhất (BFS 4 hướng) từ một vật tới hàng cửa ra, chỉ đi qua ô trống.</summary>
    public sealed class PathFinder : IPathFinder
    {
        private readonly Queue<GridPos> _open = new Queue<GridPos>();
        private readonly Dictionary<GridPos, GridPos> _cameFrom = new Dictionary<GridPos, GridPos>();

        public bool TryFindExitPath(Board board, GridPos start, List<GridPos> pathOut)
        {
            pathOut?.Clear();
            if (start.Y == board.ExitRow)
            {
                pathOut?.Add(start);
                return true;
            }

            _open.Clear();
            _cameFrom.Clear();
            _open.Enqueue(start);
            _cameFrom[start] = start;

            while (_open.Count > 0)
            {
                var cur = _open.Dequeue();
                foreach (var d in GridPos.Directions)
                {
                    var next = cur + d;
                    if (_cameFrom.ContainsKey(next) || !board.IsFree(next)) continue;
                    _cameFrom[next] = cur;
                    if (next.Y == board.ExitRow)
                    {
                        if (pathOut != null) Reconstruct(start, next, pathOut);
                        return true;
                    }
                    _open.Enqueue(next);
                }
            }
            return false;
        }

        private void Reconstruct(GridPos start, GridPos end, List<GridPos> path)
        {
            for (var p = end; p != start; p = _cameFrom[p]) path.Add(p);
            path.Add(start);
            path.Reverse();
        }
    }
}
