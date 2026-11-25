using System;

namespace WTF.Core.Session
{
    /// <summary>
    /// Thông số luật chơi (POCO). Giá trị thật lấy từ GameConfig (ScriptableObject) ở tầng Data.
    /// Giá trị mặc định suy ra từ video: 1 khối = 2 đơn vị hạt, chim ăn 4 đơn vị, nồi 12, 3 cọc đậu (BirdSlotA/B/C trong scene gốc).
    /// </summary>
    public sealed class GameRules
    {
        public int PotCapacity { get; }
        public int UnitsPerFood { get; }
        public int BirdAppetite { get; }
        public int PerchCount { get; }

        public GameRules(int potCapacity = 12, int unitsPerFood = 2, int birdAppetite = 4, int perchCount = 3)
        {
            if (potCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(potCapacity));
            if (unitsPerFood <= 0 || unitsPerFood > potCapacity) throw new ArgumentOutOfRangeException(nameof(unitsPerFood));
            if (birdAppetite <= 0) throw new ArgumentOutOfRangeException(nameof(birdAppetite));
            if (perchCount <= 0) throw new ArgumentOutOfRangeException(nameof(perchCount));
            PotCapacity = potCapacity;
            UnitsPerFood = unitsPerFood;
            BirdAppetite = birdAppetite;
            PerchCount = perchCount;
        }

        public static GameRules Default { get; } = new GameRules();
    }
}
