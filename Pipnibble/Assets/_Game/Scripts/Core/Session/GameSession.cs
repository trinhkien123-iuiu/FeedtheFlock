using System;
using System.Collections.Generic;
using System.Text;
using WTF.Core.Features;
using WTF.Core.Grid;
using WTF.Core.Level;
using WTF.Core.Pot;

namespace WTF.Core.Session
{
    /// <summary>Góc nhìn chỉ đọc cho tầng hiển thị / UI.</summary>
    public interface IGameSessionReadOnly
    {
        GameState State { get; }
        Board Board { get; }
        SeedPot Pot { get; }
        Perches Perches { get; }
        GameRules Rules { get; }
        int BirdsRemaining { get; }
        int BirdsTotal { get; }
        bool CanTap(GridPos cell, out RejectReason reason);
        /// <summary>Ô có vật và vật đó đi được tới hàng cửa ra (bỏ qua sức chứa nồi/cọc). Dùng cho hiển thị: chim không có đường ra thì ngủ.</summary>
        bool HasExitPath(GridPos cell);
    }

    /// <summary>
    /// Một ván chơi. Nhận thao tác chạm, áp luật, trả về danh sách sự kiện để tầng hiển thị diễn lại.
    /// Hoàn toàn tất định, không phụ thuộc thời gian thực — test và bộ giải chạy trực tiếp trên lớp này.
    /// </summary>
    public sealed class GameSession : IGameSessionReadOnly
    {
        private static readonly IReadOnlyList<IBoardFeature> DefaultFeatures =
            new IBoardFeature[] { new WellSpawnFeature(), new CrateRevealFeature() };

        private readonly IReadOnlyList<IBoardFeature> _features;
        private readonly IPathFinder _pathFinder;
        private readonly List<GridPos> _pathBuffer = new List<GridPos>();
        private int _nextId;

        public GameState State { get; private set; }
        public Board Board { get; }
        public SeedPot Pot { get; }
        public Perches Perches { get; }
        public GameRules Rules { get; }
        public int BirdsRemaining { get; private set; }
        public int BirdsTotal { get; }
        public int TapCount { get; private set; }

        public GameSession(LevelModel level, GameRules rules = null,
            IPathFinder pathFinder = null, IReadOnlyList<IBoardFeature> features = null)
        {
            if (level == null) throw new ArgumentNullException(nameof(level));
            Rules = rules ?? GameRules.Default;
            _pathFinder = pathFinder ?? new PathFinder();
            _features = features ?? DefaultFeatures;

            Board = new Board(level.Width, level.Height);
            foreach (var p in level.Blocked) Board.SetBlocked(p);
            var wellId = 0;
            foreach (var w in level.Wells) Board.AddWell(new Well(wellId++, w.Position, w.SpawnDirection, w.Queue, w.BlocksCell));
            foreach (var o in level.Objects) Board.Place(new BoardObject(_nextId++, o.Spec, o.Position));

            Pot = new SeedPot(Rules.PotCapacity);
            Perches = new Perches(Rules.PerchCount);
            BirdsTotal = BirdsRemaining = level.CountBirds();
            State = GameState.Ready;
        }

        private GameSession(GameSession src)
        {
            _features = src._features;
            _pathFinder = new PathFinder();
            _nextId = src._nextId;
            State = src.State;
            Board = src.Board.Clone();
            Pot = src.Pot.Clone();
            Perches = src.Perches.Clone();
            Rules = src.Rules;
            BirdsRemaining = src.BirdsRemaining;
            BirdsTotal = src.BirdsTotal;
            TapCount = src.TapCount;
        }

        /// <summary>Bản sao độc lập (bộ giải / gợi ý dùng để thử nước đi).</summary>
        public GameSession Clone() => new GameSession(this);

        /// <summary>Bắt đầu ván: giếng nhả vật đầu tiên, hòm có đường ra thì lộ màu.</summary>
        public IReadOnlyList<IGameEvent> Start()
        {
            if (State != GameState.Ready) throw new InvalidOperationException("Ván đã bắt đầu");
            State = GameState.Playing;
            var events = new List<IGameEvent>();
            ResolveFeatures(events);
            CheckEnd(events);
            return events;
        }

        public bool CanTap(GridPos cell, out RejectReason reason)
        {
            reason = Validate(cell, out _, null);
            return reason == RejectReason.None;
        }

        public bool HasExitPath(GridPos cell) =>
            Board.GetAt(cell) != null && _pathFinder.TryFindExitPath(Board, cell, null);

        public IReadOnlyList<IGameEvent> Tap(GridPos cell)
        {
            var events = new List<IGameEvent>();
            var path = new List<GridPos>();
            var reason = Validate(cell, out var obj, path);
            if (reason != RejectReason.None)
            {
                events.Add(new TapRejected(cell, obj?.Id ?? -1, reason));
                return events;
            }

            TapCount++;
            Board.Remove(obj);
            events.Add(new ObjectExited(obj.Id, obj.Kind, obj.Color, path));

            if (obj.Kind == ObjectKind.Food)
            {
                Pot.Add(obj.Color, Rules.UnitsPerFood);
                events.Add(new SeedsAdded(obj.Color, Rules.UnitsPerFood, Pot.Total));
            }
            else
            {
                Perches.TrySeat(obj.Id, obj.Color, Rules.BirdAppetite, out var seated);
                events.Add(new BirdSeated(obj.Id, obj.Color, seated.Perch));
            }

            ResolveFeeding(events);
            ResolveFeatures(events);
            CheckEnd(events);
            return events;
        }

        /// <summary>Các ô chạm hợp lệ lúc này (theo thứ tự Id vật, tất định).</summary>
        public List<GridPos> LegalTaps(List<GridPos> result = null)
        {
            result ??= new List<GridPos>();
            result.Clear();
            if (State != GameState.Playing) return result;
            foreach (var o in Board.Objects)
                if (Validate(o.Position, out _, null) == RejectReason.None) result.Add(o.Position);
            return result;
        }

        private RejectReason Validate(GridPos cell, out BoardObject obj, List<GridPos> pathOut)
        {
            obj = Board.GetAt(cell);
            if (State != GameState.Playing) return RejectReason.GameOver;
            if (obj == null) return RejectReason.EmptyCell;
            if (obj.Hidden) return RejectReason.Hidden;
            if (!_pathFinder.TryFindExitPath(Board, cell, pathOut ?? _pathBuffer)) return RejectReason.NoPath;
            if (obj.Kind == ObjectKind.Food && !Pot.CanAccept(Rules.UnitsPerFood)) return RejectReason.PotFull;
            if (obj.Kind == ObjectKind.Bird && Perches.FreeCount == 0) return RejectReason.PerchesFull;
            return RejectReason.None;
        }

        /// <summary>Chim lên nồi trước được ăn trước; no thì bay đi và nhả cọc.</summary>
        private void ResolveFeeding(List<IGameEvent> events)
        {
            foreach (var bird in Perches.Occupied())
            {
                var took = Pot.Take(bird.Color, bird.Hunger);
                if (took > 0)
                {
                    bird.Eaten += took;
                    events.Add(new BirdAte(bird.ObjectId, bird.Color, took, bird.Eaten, bird.Appetite, Pot.Total));
                }
                if (!bird.IsFull) continue;
                Perches.Release(bird.Perch);
                BirdsRemaining--;
                events.Add(new BirdLeft(bird.ObjectId, bird.Perch, BirdsRemaining));
            }
        }

        private void ResolveFeatures(List<IGameEvent> events)
        {
            var ctx = new BoardContext(Board, _pathFinder, events, () => _nextId++);
            const int safety = 256;
            for (var i = 0; i < safety; i++)
            {
                var changed = false;
                foreach (var f in _features) changed |= f.Resolve(ctx);
                if (!changed) return;
            }
            throw new InvalidOperationException("Feature không ổn định sau 256 vòng");
        }

        private void CheckEnd(List<IGameEvent> events)
        {
            if (BirdsRemaining <= 0)
            {
                State = GameState.Won;
                events.Add(new GameWon());
                return;
            }
            if (LegalTaps(_tapBuffer).Count > 0) return;

            State = GameState.Lost;
            var reason = Pot.Free < Rules.UnitsPerFood ? LoseReason.PotFull
                : Perches.FreeCount == 0 ? LoseReason.PerchesFull
                : LoseReason.NoMoves;
            events.Add(new GameLost(reason));
        }

        private readonly List<GridPos> _tapBuffer = new List<GridPos>();

        /// <summary>Khoá trạng thái (bộ giải dùng để nhớ trạng thái đã thử).</summary>
        public string StateKey()
        {
            var sb = new StringBuilder(256);
            foreach (var o in Board.Objects) sb.Append(o.Id).Append(o.Hidden ? '?' : ':').Append(o.Position.X).Append(',').Append(o.Position.Y).Append(';');
            sb.Append('|');
            foreach (var kv in Pot.Contents) sb.Append(kv.Key).Append('x').Append(kv.Value).Append(';');
            sb.Append('|');
            foreach (var b in Perches.Occupied()) sb.Append(b.Color).Append('e').Append(b.Eaten).Append(';');
            sb.Append('|');
            foreach (var w in Board.Wells) sb.Append(w.Remaining).Append(';');
            return sb.ToString();
        }
    }
}
