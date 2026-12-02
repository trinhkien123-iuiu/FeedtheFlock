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

            // Thang máy: sàn size × size, vật đứng sẵn nằm trong "objects"; "queuedObjects" là MỘT lượt chờ bên dưới,
            // gridPosition = ô trong sàn (x cột, y hàng) — đối chiếu video level 14.
            var elevators = new List<ElevatorDefinition>();
            foreach (var e in json.elevators)
            {
                var origin = ToPos(e.gridPosition);
                var wave = e.queuedObjects
                    .Select(q => new ObjectPlacement(ToSpec(q), origin + ToPos(q.gridPosition)))
                    .ToList();
                elevators.Add(new ElevatorDefinition(origin, e.size, wave));
            }

            return new LevelModel(json.levelName, json.width, json.height, blocked, objects, wells, elevators,
                json.dropQueue != null && json.dropQueue.Count > 0 ? json.dropQueue.ToArray() : null);
        }

        public static GridPos ToPos(CellData c) => new GridPos(c.x, c.y);

        public static ObjectSpec ToSpec(ObjectData o) =>
            new ObjectSpec((ObjectKind)o.objectType, o.colorId, o.isHiddenInChest);
    }
}
