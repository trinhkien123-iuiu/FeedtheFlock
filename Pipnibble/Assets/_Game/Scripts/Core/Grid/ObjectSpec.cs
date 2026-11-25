namespace WTF.Core.Grid
{
    /// <summary>Khớp với <c>objectType</c> trong JSON gốc: 0 = chim, 1 = khối thức ăn.</summary>
    public enum ObjectKind
    {
        Bird = 0,
        Food = 1,
    }

    /// <summary>Mô tả bất biến của một vật chưa đặt lên bàn: loại, màu, có nằm trong hòm không.</summary>
    public readonly struct ObjectSpec
    {
        public readonly ObjectKind Kind;
        public readonly int Color;
        public readonly bool Hidden;

        public ObjectSpec(ObjectKind kind, int color, bool hidden = false)
        {
            Kind = kind;
            Color = color;
            Hidden = hidden;
        }

        public static ObjectSpec Bird(int color, bool hidden = false) => new ObjectSpec(ObjectKind.Bird, color, hidden);
        public static ObjectSpec Food(int color, bool hidden = false) => new ObjectSpec(ObjectKind.Food, color, hidden);

        public override string ToString() => $"{Kind}{Color}{(Hidden ? "?" : "")}";
    }
}
