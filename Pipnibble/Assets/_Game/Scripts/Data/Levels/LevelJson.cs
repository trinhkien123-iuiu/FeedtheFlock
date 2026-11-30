using System;
using System.Collections.Generic;

namespace WTF.Data.Levels
{
    // DTO khớp 1:1 với file Level_0xx.json của bản gốc (tên field giữ nguyên camelCase để JsonUtility đọc thẳng).
    // Cũng là dữ liệu được serialize trong LevelAsset nên chỉnh tay được trong Inspector.
#pragma warning disable IDE1006 // tên field theo JSON gốc

    [Serializable]
    public struct CellData
    {
        public int x;
        public int y;

        public CellData(int x, int y) { this.x = x; this.y = y; }
    }

    [Serializable]
    public class ObjectData
    {
        /// <summary>0 = ếch, 1 = khối thức ăn.</summary>
        public int objectType;
        public int colorId;
        public CellData gridPosition;
        public bool isHiddenInChest;
        public bool isLocked;
    }

    [Serializable]
    public class WellData
    {
        public CellData gridPosition;
        public CellData spawnDirection;
        public int capacity;
        public List<ObjectData> queuedObjects = new List<ObjectData>();
    }

    [Serializable]
    public class ElevatorData
    {
        /// <summary>Ô trái của thang máy; thang rộng <see cref="size"/> cột.</summary>
        public CellData gridPosition;
        public int size;
        /// <summary>gridPosition của từng vật: x = cột (0..size-1), y = thứ tự trong hàng đợi của cột đó.</summary>
        public List<ObjectData> queuedObjects = new List<ObjectData>();
    }

    [Serializable]
    public class LevelJson
    {
        public string levelName;
        public int levelIndex;
        public int width;
        public int height;
        public int playableWidth;
        public int playableHeight;
        public int baseWallLeft;
        public int baseWallRight;
        public int baseWallBottom;
        public float gridOffsetX;
        public float gridOffsetY;
        public List<CellData> blockedCells = new List<CellData>();
        public List<ObjectData> objects = new List<ObjectData>();
        public List<WellData> wells = new List<WellData>();
        public List<ElevatorData> elevators = new List<ElevatorData>();
        /// <summary>Màn đặc biệt: màu các con ếch lần lượt rơi xuống đĩa chờ (rỗng = màn thường).</summary>
        public List<int> dropQueue = new List<int>();
    }

#pragma warning restore IDE1006
}
