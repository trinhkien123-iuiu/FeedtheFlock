using System.Collections.Generic;
using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Solver
{
    /// <summary>Kết quả tìm lời giải.</summary>
    public sealed class SolveResult
    {
        public bool Solved { get; }
        public IReadOnlyList<GridPos> Taps { get; }
        public int NodesVisited { get; }
        public bool HitLimit { get; }

        public SolveResult(bool solved, IReadOnlyList<GridPos> taps, int nodes, bool hitLimit)
        {
            Solved = solved;
            Taps = taps;
            NodesVisited = nodes;
            HitLimit = hitLimit;
        }
    }

    /// <summary>
    /// Bộ giải DFS có nhớ trạng thái. Dùng cho: kiểm tra level giải được (test), bot chơi tự động (PlayMode), gợi ý.
    /// Ưu tiên nước đi cho ếch ăn ngay để tìm ra lời giải nhanh.
    /// </summary>
    public sealed class LevelSolver
    {
        private readonly int _nodeLimit;
        private readonly HashSet<string> _dead = new HashSet<string>();
        private readonly List<GridPos> _path = new List<GridPos>();
        private int _nodes;

        public LevelSolver(int nodeLimit = 200_000) { _nodeLimit = nodeLimit; }

        public SolveResult Solve(GameSession session)
        {
            _dead.Clear();
            _path.Clear();
            _nodes = 0;
            var s = session.Clone();
            if (s.State == GameState.Ready) s.Start();
            var ok = Dfs(s);
            return new SolveResult(ok, new List<GridPos>(_path), _nodes, _nodes >= _nodeLimit);
        }

        private bool Dfs(GameSession s)
        {
            if (s.State == GameState.Won) return true;
            if (s.State != GameState.Playing || _nodes >= _nodeLimit) return false;
            if (!_dead.Add(s.StateKey())) return false;
            _nodes++;

            foreach (var tap in OrderedMoves(s))
            {
                var next = s.Clone();
                next.Tap(tap);
                _path.Add(tap);
                if (Dfs(next)) return true;
                _path.RemoveAt(_path.Count - 1);
            }
            return false;
        }

        /// <summary>Gợi ý một nước đi tốt (hoặc null nếu không giải được trong giới hạn).</summary>
        public GridPos? Hint(GameSession session)
        {
            var r = Solve(session);
            return r.Solved && r.Taps.Count > 0 ? r.Taps[0] : (GridPos?)null;
        }

        private static List<GridPos> OrderedMoves(GameSession s)
        {
            var moves = s.LegalTaps();
            moves.Sort((a, b) => Score(s, b).CompareTo(Score(s, a)));
            return moves;
        }

        private static int Score(GameSession s, GridPos cell)
        {
            var o = s.Board.GetAt(cell);
            if (o.Kind == ObjectKind.Frog)
                return s.Pot.UnitsOf(o.Color) > 0 ? 3 : 0;
            var drops = s.DropQueue.Count > 0;
            foreach (var b in s.Seats.Occupied())
                if (b.Color == o.Color && b.Hunger > s.Pot.UnitsOf(o.Color)) return drops ? 20 : 2;
            if (!drops) return 1;
            // màn ếch rơi: khối không ai ăn ngay thì ưu tiên màu của con sắp rơi
            for (var i = s.Dropped; i < s.DropQueue.Count && i < s.Dropped + 6; i++)
                if (s.DropQueue[i] == o.Color) return 10 - (i - s.Dropped);
            return 1;
        }
    }
}
