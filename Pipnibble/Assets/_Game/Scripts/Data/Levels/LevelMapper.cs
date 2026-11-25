using System.Collections.Generic;
using System.Linq;
using WTF.Core.Grid;
using WTF.Core.Level;

namespace WTF.Data.Levels
{
    /// <summary>Chuyển DTO JSON → <see cref="LevelModel"/> thuần của Core.</summary>
    public static class LevelMapper
    {
        public static LevelModel ToModel(LevelJson json)
        {
            var blocked = json.blockedCells.Select(ToPos).ToList();
            var objects = json.objects.Select(o => new ObjectPlacement(ToSpec(o), ToPos(o.gridPosition))).ToList();

            var wells = new List<WellDefinition>();
            foreach (var w in json.wells)
                wells.Add(new WellDefinition(ToPos(w.gridPosition), ToPos(w.spawnDirection),
                    w.queuedObjects.Select(ToSpec).ToList()));

            // ⚠ Thang máy: mỗi cột là một hàng đợi nhả ngay tại ô của nó khi vật đang đứng trên đó rời đi.
            // Vật đứng sẵn trên thang nằm trong "objects"; queuedObjects là phần chờ phía dưới (y = thứ tự).
            foreach (var e in json.elevators)
            {
                for (var col = 0; col < e.size; col++)
                {
                    var queue = e.queuedObjects
                        .Where(q => q.gridPosition.x == col)
                        .OrderBy(q => q.gridPosition.y)
                        .Select(ToSpec)
                        .ToList();
                    var cell = new GridPos(e.gridPosition.x + col, e.gridPosition.y);
                    wells.Add(new WellDefinition(cell, new GridPos(0, 0), queue, blocksCell: false));
                }
            }

            return new LevelModel(json.levelName, json.width, json.height, blocked, objects, wells);
        }

        public static GridPos ToPos(CellData c) => new GridPos(c.x, c.y);

        public static ObjectSpec ToSpec(ObjectData o) =>
            new ObjectSpec((ObjectKind)o.objectType, o.colorId, o.isHiddenInChest);
    }
}
