using System.Collections.Generic;
using WTF.Core.Grid;

namespace WTF.Core.Session
{
    /// <summary>Sự kiện Core trả về sau mỗi thao tác. Tầng Presentation diễn lại theo đúng thứ tự.</summary>
    public interface IGameEvent { }

    public enum GameState { Ready, Playing, Won, Lost }

    public enum RejectReason { None, GameOver, EmptyCell, Hidden, NoPath, PotFull, SeatsFull }

    public enum LoseReason { NoMoves, PotFull, SeatsFull }

    public sealed class TapRejected : IGameEvent
    {
        public GridPos Cell { get; }
        public int ObjectId { get; }
        public RejectReason Reason { get; }
        public TapRejected(GridPos cell, int objectId, RejectReason reason) { Cell = cell; ObjectId = objectId; Reason = reason; }
    }

    /// <summary>Vật rời bàn theo đường <see cref="Path"/> (ô đầu = chỗ đứng, ô cuối = hàng cửa ra).</summary>
    public sealed class ObjectExited : IGameEvent
    {
        public int ObjectId { get; }
        public ObjectKind Kind { get; }
        public int Color { get; }
        public IReadOnlyList<GridPos> Path { get; }
        public ObjectExited(int objectId, ObjectKind kind, int color, IReadOnlyList<GridPos> path)
        { ObjectId = objectId; Kind = kind; Color = color; Path = path; }
    }

    public sealed class ObjectRevealed : IGameEvent
    {
        public int ObjectId { get; }
        public ObjectRevealed(int objectId) { ObjectId = objectId; }
    }

    public sealed class ObjectSpawned : IGameEvent
    {
        public int ObjectId { get; }
        public int WellId { get; }
        public GridPos Cell { get; }
        public ObjectSpec Spec { get; }
        public ObjectSpawned(int objectId, int wellId, GridPos cell, ObjectSpec spec)
        { ObjectId = objectId; WellId = wellId; Cell = cell; Spec = spec; }
    }

    /// <summary>Thang máy trống hết: mở cửa đưa cả lượt vật chờ lên.</summary>
    public sealed class ElevatorRose : IGameEvent
    {
        public int ElevatorId { get; }
        public IReadOnlyList<ObjectSpawned> Objects { get; }
        public ElevatorRose(int elevatorId, IReadOnlyList<ObjectSpawned> objects) { ElevatorId = elevatorId; Objects = objects; }
    }

    public sealed class SeedsAdded : IGameEvent
    {
        public int Color { get; }
        public int Units { get; }
        public int PotTotal { get; }
        public SeedsAdded(int color, int units, int potTotal) { Color = color; Units = units; PotTotal = potTotal; }
    }

    public sealed class FrogSeated : IGameEvent
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Seat { get; }
        public FrogSeated(int objectId, int color, int seat) { ObjectId = objectId; Color = color; Seat = seat; }
    }

    /// <summary>Màn đặc biệt: một con ếch mới rơi xuống đĩa chờ.</summary>
    public sealed class FrogDropped : IGameEvent
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Seat { get; }
        /// <summary>Vị trí của con này trong hàng chờ rơi (0 = con đầu tiên).</summary>
        public int Index { get; }
        public FrogDropped(int objectId, int color, int seat, int index)
        { ObjectId = objectId; Color = color; Seat = seat; Index = index; }
    }

    public sealed class FrogAte : IGameEvent
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Units { get; }
        public int Eaten { get; }
        public int Appetite { get; }
        public int PotTotal { get; }
        public FrogAte(int objectId, int color, int units, int eaten, int appetite, int potTotal)
        { ObjectId = objectId; Color = color; Units = units; Eaten = eaten; Appetite = appetite; PotTotal = potTotal; }
    }

    /// <summary>Ếch ăn no, nhảy đi, nhả cọc ngồi.</summary>
    public sealed class FrogLeft : IGameEvent
    {
        public int ObjectId { get; }
        public int Seat { get; }
        public int FrogsRemaining { get; }
        public FrogLeft(int objectId, int seat, int frogsRemaining) { ObjectId = objectId; Seat = seat; FrogsRemaining = frogsRemaining; }
    }

    public sealed class GameWon : IGameEvent { }

    public sealed class GameLost : IGameEvent
    {
        public LoseReason Reason { get; }
        public GameLost(LoseReason reason) { Reason = reason; }
    }
}
