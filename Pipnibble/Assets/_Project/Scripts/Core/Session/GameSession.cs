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
        Seats Seats { get; }
        GameRules Rules { get; }
        int FrogsRemaining { get; }
        int FrogsTotal { get; }
        bool CanTap(GridPos cell, out RejectReason reason);
        /// <summary>Màn đặc biệt: hàng màu ếch sẽ rơi xuống (cả những con đã rơi). Rỗng = màn thường.</summary>
        IReadOnlyList<int> DropQueue { get; }
        /// <summary>Số ếch trong <see cref="DropQueue"/> đã rơi xuống.</summary>
        int Dropped { get; }
        /// <summary>Ô có vật và vật đó đi được tới hàng cửa ra (bỏ qua sức chứa nồi/cọc). Dùng cho hiển thị: ếch không có đường ra thì ngủ.</summary>
        bool HasExitPath(GridPos cell);
    }

    /// <summary>
    /// Một ván chơi. Nhận thao tác chạm, áp luật, trả về danh sách sự kiện để tầng hiển thị diễn lại.
    /// Hoàn toàn tất định, không phụ thuộc thời gian thực — test và bộ giải chạy trực tiếp trên lớp này.
    /// </summary>
    public sealed class GameSession : IGameSessionReadOnly
    {
        private static readonly IReadOnlyList<IBoardFeature> DefaultFeatures =
            new IBoardFeature[] { new WellSpawnFeature(), new ElevatorFeature(), new CrateRevealFeature() };

        private readonly IReadOnlyList<IBoardFeature> _features;
        private readonly IPathFinder _pathFinder;
        private readonly List<GridPos> _pathBuffer = new List<GridPos>();
        private int _nextId;

        public IReadOnlyList<int> DropQueue { get; }
        public int Dropped { get; private set; }

        public GameState State { get; private set; }
        public Board Board { get; }
        public SeedPot Pot { get; }
        public Seats Seats { get; }
        public GameRules Rules { get; }
        public int FrogsRemaining { get; private set; }
        public int FrogsTotal { get; }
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
            foreach (var w in level.Wells) Board.AddWell(new Well(wellId++, w.Position, w.SpawnDirection, w.Queue));
            var liftId = 0;
            foreach (var e in level.Elevators)
            {
                var wave = new List<(ObjectSpec, GridPos)>();
                foreach (var o in e.Wave) wave.Add((o.Spec, o.Position));
                Board.AddElevator(new Elevator(liftId++, e.Origin, e.Size, wave));
            }
            foreach (var o in level.Objects) Board.Place(new BoardObject(_nextId++, o.Spec, o.Position));

            Pot = new SeedPot(Rules.PotCapacity);
            Seats = new Seats(Rules.SeatCount);
            FrogsTotal = FrogsRemaining = level.CountFrogs();
            DropQueue = level.DropQueue;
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
            Seats = src.Seats.Clone();
            Rules = src.Rules;
            FrogsRemaining = src.FrogsRemaining;
            FrogsTotal = src.FrogsTotal;
            TapCount = src.TapCount;
            DropQueue = src.DropQueue;
            Dropped = src.Dropped;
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
            DropFrogs(events);
            CheckEnd(events);
            return events;
        }

        /// <summary>
        /// Hồi sinh sau khi thua: đổ sạch nồi rồi chơi tiếp. Ván vẫn có thể thua lại ngay (trả về GameLost).
        /// </summary>
        public IReadOnlyList<IGameEvent> Revive()
        {
            if (State != GameState.Lost) throw new InvalidOperationException("Chỉ hồi sinh được khi đã thua");
            Pot.Clear();
            State = GameState.Playing;
            var events = new List<IGameEvent>();
            CheckEnd(events);
            return events;
        }

        /// <summary>Kết thúc ván ngay (công cụ cheat): thắng hoặc thua kiểu "hết nước đi".</summary>
        public IReadOnlyList<IGameEvent> ForceEnd(bool win)
        {
            var events = new List<IGameEvent>();
            if (State != GameState.Playing) return events;
            if (win)
            {
                FrogsRemaining = 0;
                State = GameState.Won;
                events.Add(new GameWon());
            }
            else
            {
                State = GameState.Lost;
                events.Add(new GameLost(LoseReason.NoMoves));
            }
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
                Seats.TrySeat(obj.Id, obj.Color, Rules.FrogAppetite, out var seated);
                events.Add(new FrogSeated(obj.Id, obj.Color, seated.Seat));
            }

            ResolveFeeding(events);
            DropFrogs(events);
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
            if (obj.Kind == ObjectKind.Frog && Seats.FreeCount == 0) return RejectReason.SeatsFull;
            return RejectReason.None;
        }

        /// <summary>Ếch lên nồi trước được ăn trước; no thì nhảy đi và nhả cọc.</summary>
        private void ResolveFeeding(List<IGameEvent> events)
        {
            foreach (var frog in Seats.Occupied())
            {
                var took = Pot.Take(frog.Color, frog.Hunger);
                if (took > 0)
                {
                    frog.Eaten += took;
                    events.Add(new FrogAte(frog.ObjectId, frog.Color, took, frog.Eaten, frog.Appetite, Pot.Total));
                }
                if (!frog.IsFull) continue;
                Seats.Release(frog.Seat);
                FrogsRemaining--;
                events.Add(new FrogLeft(frog.ObjectId, frog.Seat, FrogsRemaining));
            }
        }

        /// <summary>
        /// Màn đặc biệt: cọc nào trống thì con kế tiếp trong hàng rơi xuống ngay, ăn luôn hạt đang chờ trong nồi (có thể
        /// no rồi đi, nhường chỗ cho con sau). Lặp tới khi hết cọc trống hoặc hết hàng.
        /// </summary>
        private void DropFrogs(List<IGameEvent> events)
        {
            while (Dropped < DropQueue.Count && Seats.FreeCount > 0)
            {
                var color = DropQueue[Dropped];
                var id = _nextId++;
                Seats.TrySeat(id, color, Rules.FrogAppetite, out var seated);
                events.Add(new FrogDropped(id, color, seated.Seat, Dropped));
                Dropped++;
                ResolveFeeding(events);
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
            if (FrogsRemaining <= 0)
            {
                State = GameState.Won;
                events.Add(new GameWon());
                return;
            }
            var canMove = LegalTaps(_tapBuffer).Count > 0;
            if (canMove && CanStillProgress()) return;

            State = GameState.Lost;
            var reason = Pot.Free < Rules.UnitsPerFood ? LoseReason.PotFull
                : Seats.FreeCount == 0 ? LoseReason.SeatsFull
                : LoseReason.NoMoves;
            events.Add(new GameLost(reason));
        }

        private readonly List<GridPos> _tapBuffer = new List<GridPos>();

        /// <summary>Số thế tối đa thử khi dò <see cref="CanStillProgress"/>; vượt thì coi như còn hy vọng.</summary>
        private const int DeadCheckLimit = 2000;

        /// <summary>
        /// Ván còn tiến được không: có chuỗi chạm khối (nồi còn chứa được; giếng / hòm diễn như thật) dẫn tới
        /// một con ếch lên được cọc, hoặc đưa được hạt cho con đang ngồi. Không có → chắc chắn thua,
        /// dù vẫn còn khối "chạm được" — không xử thua ngay thì người chơi thấy game bị tắc.
        /// </summary>
        private bool CanStillProgress()
        {
            var wanted = new HashSet<int>();
            foreach (var frog in Seats.Occupied()) wanted.Add(frog.Color);

            var visited = new HashSet<string>();
            var open = new Queue<GameSession>();
            open.Enqueue(this);
            var taps = new List<GridPos>();
            var ignored = new List<IGameEvent>();
            while (open.Count > 0)
            {
                var state = open.Dequeue();
                state.LegalTaps(taps); // ếch chỉ có trong danh sách khi còn cọc trống
                foreach (var cell in taps)
                {
                    var target = state.Board.GetAt(cell);
                    if (target.Kind == ObjectKind.Frog || wanted.Contains(target.Color)) return true;
                }
                foreach (var cell in taps)
                {
                    // khối không ai ăn: bỏ vào nồi cho thoáng đường rồi xét tiếp
                    var next = state.Clone();
                    var food = next.Board.GetAt(cell);
                    next.Board.Remove(food);
                    next.Pot.Add(food.Color, Rules.UnitsPerFood);
                    ignored.Clear();
                    next.ResolveFeatures(ignored);
                    if (!visited.Add(next.StateKey())) continue;
                    if (visited.Count > DeadCheckLimit) return true;
                    open.Enqueue(next);
                }
            }
            return false;
        }

        /// <summary>Khoá trạng thái (bộ giải dùng để nhớ trạng thái đã thử).</summary>
        public string StateKey()
        {
            var sb = new StringBuilder(256);
            sb.Append(Dropped).Append('#');
            foreach (var o in Board.Objects) sb.Append(o.Id).Append(o.Hidden ? '?' : ':').Append(o.Position.X).Append(',').Append(o.Position.Y).Append(';');
            sb.Append('|');
            foreach (var kv in Pot.Contents) sb.Append(kv.Key).Append('x').Append(kv.Value).Append(';');
            sb.Append('|');
            foreach (var b in Seats.Occupied()) sb.Append(b.Color).Append('e').Append(b.Eaten).Append(';');
            sb.Append('|');
            foreach (var w in Board.Wells) sb.Append(w.Remaining).Append(';');
            sb.Append('|');
            foreach (var e in Board.Elevators) sb.Append(e.Done ? '1' : '0');
            return sb.ToString();
        }
    }
}
