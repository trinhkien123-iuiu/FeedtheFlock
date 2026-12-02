namespace WTF.Core.Grid
{
    /// <summary>Một vật đang nằm trên bàn. Id ổn định suốt ván để tầng hiển thị bám theo.</summary>
    public sealed class BoardObject
    {
        public int Id { get; }
        public ObjectKind Kind { get; }
        public int Color { get; }
        public GridPos Position { get; }
        /// <summary>Còn nằm trong hòm (chưa lộ màu).</summary>
        public bool Hidden { get; internal set; }

        public BoardObject(int id, ObjectSpec spec, GridPos position)
        {
            Id = id;
            Kind = spec.Kind;
            Color = spec.Color;
            Hidden = spec.Hidden;
            Position = position;
        }

        private BoardObject(BoardObject src)
        {
            Id = src.Id;
            Kind = src.Kind;
            Color = src.Color;
            Position = src.Position;
            Hidden = src.Hidden;
        }

        internal BoardObject Clone() => new BoardObject(this);

        public override string ToString() => $"#{Id} {Kind}{Color}{(Hidden ? "?" : "")}@{Position}";
    }
}
