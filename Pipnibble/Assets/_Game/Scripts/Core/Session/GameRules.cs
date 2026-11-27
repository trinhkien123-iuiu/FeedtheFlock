using System;

namespace WTF.Core.Session
{
    /// <summary>
    /// Thông số luật chơi (POCO). Giá trị thật lấy từ GameConfig (ScriptableObject) ở tầng Data.
    /// Giá trị mặc định suy ra từ video: 1 khối = 2 đơn vị hạt, ếch ăn 4 đơn vị, nồi 12, 3 cọc ngồi (SeatA/B/C trong scene).
    /// </summary>
    public sealed class GameRules
    {
        public int PotCapacity { get; }
        public int UnitsPerFood { get; }
        public int FrogAppetite { get; }
        public int SeatCount { get; }

        public GameRules(int potCapacity = 12, int unitsPerFood = 2, int frogAppetite = 4, int seatCount = 3)
        {
            if (potCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(potCapacity));
            if (unitsPerFood <= 0 || unitsPerFood > potCapacity) throw new ArgumentOutOfRangeException(nameof(unitsPerFood));
            if (frogAppetite <= 0) throw new ArgumentOutOfRangeException(nameof(frogAppetite));
            if (seatCount <= 0) throw new ArgumentOutOfRangeException(nameof(seatCount));
            PotCapacity = potCapacity;
            UnitsPerFood = unitsPerFood;
            FrogAppetite = frogAppetite;
            SeatCount = seatCount;
        }

        public static GameRules Default { get; } = new GameRules();
    }
}
