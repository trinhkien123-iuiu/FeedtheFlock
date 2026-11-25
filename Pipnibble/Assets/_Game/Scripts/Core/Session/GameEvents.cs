using System.Collections.Generic;
using WTF.Core.Grid;

namespace WTF.Core.Session
{
    /// <summary>Sự kiện Core trả về sau mỗi thao tác. Tầng Presentation diễn lại theo đúng thứ tự.</summary>
    public interface IGameEvent { }

    public enum GameState { Ready, Playing, Won, Lost }

    public enum RejectReason { None, GameOver, EmptyCell, Hidden, NoPath, PotFull, PerchesFull }

    public enum LoseReason { NoMoves, PotFull, PerchesFull }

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

    public sealed class SeedsAdded : IGameEvent
    {
        public int Color { get; }
        public int Units { get; }
        public int PotTotal { get; }
        public SeedsAdded(int color, int units, int potTotal) { Color = color; Units = units; PotTotal = potTotal; }
    }

    public sealed class BirdSeated : IGameEvent
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Perch { get; }
        public BirdSeated(int objectId, int color, int perch) { ObjectId = objectId; Color = color; Perch = perch; }
    }

    public sealed class BirdAte : IGameEvent
    {
        public int ObjectId { get; }
        public int Color { get; }
        public int Units { get; }
        public int Eaten { get; }
        public int Appetite { get; }
        public int PotTotal { get; }
        public BirdAte(int objectId, int color, int units, int eaten, int appetite, int potTotal)
        { ObjectId = objectId; Color = color; Units = units; Eaten = eaten; Appetite = appetite; PotTotal = potTotal; }
    }

    /// <summary>Chim ăn no, bay đi, nhả cọc đậu.</summary>
    public sealed class BirdLeft : IGameEvent
    {
        public int ObjectId { get; }
        public int Perch { get; }
        public int BirdsRemaining { get; }
        public BirdLeft(int objectId, int perch, int birdsRemaining) { ObjectId = objectId; Perch = perch; BirdsRemaining = birdsRemaining; }
    }

    public sealed class GameWon : IGameEvent { }

    public sealed class GameLost : IGameEvent
    {
        public LoseReason Reason { get; }
        public GameLost(LoseReason reason) { Reason = reason; }
    }
}
