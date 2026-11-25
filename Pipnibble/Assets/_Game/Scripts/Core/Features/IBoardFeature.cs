using System.Collections.Generic;
using WTF.Core.Grid;
using WTF.Core.Session;

namespace WTF.Core.Features
{
    /// <summary>
    /// Một mechanic phản ứng khi bàn thay đổi (giếng nhả vật, hòm lộ màu…).
    /// Thêm mechanic mới = thêm một lớp implement interface này, KHÔNG sửa GameSession (Open/Closed).
    /// Lớp feature phải không giữ trạng thái riêng: mọi trạng thái nằm trên Board để Clone() đúng.
    /// </summary>
    public interface IBoardFeature
    {
        /// <summary>Áp dụng một lượt. Trả về true nếu đã thay đổi bàn (session sẽ gọi lại tới khi ổn định).</summary>
        bool Resolve(BoardContext context);
    }

    /// <summary>Những gì một feature được phép chạm vào.</summary>
    public sealed class BoardContext
    {
        private readonly System.Func<int> _nextId;

        public Board Board { get; }
        public IPathFinder PathFinder { get; }
        public List<IGameEvent> Events { get; }

        public BoardContext(Board board, IPathFinder pathFinder, List<IGameEvent> events, System.Func<int> nextId)
        {
            Board = board;
            PathFinder = pathFinder;
            Events = events;
            _nextId = nextId;
        }

        public int NextObjectId() => _nextId();
    }
}
